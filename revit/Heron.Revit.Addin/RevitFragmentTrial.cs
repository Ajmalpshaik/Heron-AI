// Heron-Agent:  HERON-REVIT-CMP-021
// Heron-Step:   7
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Heron.Bridge;
using Heron.Core;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// RevitFragment.Run's half of HeronTrial - row 5b-2354: what is in the
    /// model, by id, and the last look at a run BEFORE its transaction is
    /// committed. HeronTrial.cs has the reasons and the rule.
    /// </summary>
    internal static partial class RevitFragment
    {
        /// <summary>
        /// Every element in the model, types included, by id as text - what the
        /// rollback check compares before a job and after its rollback. The two
        /// collectors ReadFootprint counts with, kept as ids: a count cannot
        /// see one element gone and another come. Null when it could not be
        /// read, and a rollback is then never called held.
        /// </summary>
        internal static Dictionary<string, ElementId> ModelIds(Document doc)
        {
            try
            {
                var ids = new Dictionary<string, ElementId>(StringComparer.Ordinal);
                foreach (var id in new FilteredElementCollector(doc)
                                       .WhereElementIsNotElementType().ToElementIds())
                    ids[id.ToString()] = id;
                foreach (var id in new FilteredElementCollector(doc)
                                       .WhereElementIsElementType().ToElementIds())
                    ids[id.ToString()] = id;
                return ids;
            }
            catch (Exception ex)
            {
                HeronApplication.Log("Could not list the model's elements: " + ex.Message);
                return null;
            }
        }

        /// <summary>The longest Heron reads names before a job whose script deletes, in milliseconds.</summary>
        internal const int NamesBudget = 300;

        /// <summary>And before any other change, where only what Revit takes away by itself can go.</summary>
        internal const int NamesBudgetNoDelete = 50;

        /// <summary>
        /// WHAT EACH ELEMENT IS CALLED, read before a change, so one it deletes
        /// can be named afterwards (issues #2175, #2031) - Revit says only an id,
        /// and by then there is nothing left to read.
        ///
        /// ON A CLOCK, NOT TO THE END. Naming an element means fetching it, which
        /// listing its id does not, and a large model holds hundreds of
        /// thousands: every change would wait on it. So the elements the tool was
        /// given or the modeller selected come first, with what hangs on them, and
        /// for most changes that is all. Only a job whose script `deletes` goes on:
        /// the types and families, which are few and which a purge takes, then the
        /// rest of the model, until the time is up. What was not reached is said
        /// to be not known (HeronChangeReport.DeletedSays). Never throws.
        /// </summary>
        private static Dictionary<string, HeronChangeReport.Was> NamesBefore(Document doc,
                                                                             IEnumerable<ElementId> first,
                                                                             bool deletes)
        {
            var names = new Dictionary<string, HeronChangeReport.Was>(StringComparer.Ordinal);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var most = deletes ? NamesBudget : NamesBudgetNoDelete;
            try
            {
                foreach (var id in first ?? new ElementId[0])
                {
                    if (clock.ElapsedMilliseconds > most) return names;
                    if (id == null) continue;
                    var given = doc.GetElement(id);
                    if (given == null) continue;
                    AddName(names, doc, id);
                    if (CarriesTheModel(given)) continue;
                    try
                    {
                        foreach (var hung in given.GetDependentElements(null))
                        {
                            if (clock.ElapsedMilliseconds > most) return names;
                            AddName(names, doc, hung);
                        }
                    }
                    catch (Exception) { }             // an element Revit will not answer that for
                }
                if (!deletes) return names;
                foreach (var all in new[]
                         {
                             new FilteredElementCollector(doc).WhereElementIsElementType(),
                             new FilteredElementCollector(doc).OfClass(typeof(Family)),
                             new FilteredElementCollector(doc).WhereElementIsNotElementType(),
                         })
                {
                    foreach (var one in all)
                    {
                        if (clock.ElapsedMilliseconds > most) return names;
                        AddName(names, doc, one.Id);
                    }
                }
            }
            catch (Exception ex)
            {
                HeronApplication.Log("Could not read the model's names before a change: " + ex.Message);
            }
            return names;
        }

        /// <summary>
        /// The elements this run's table names - HeronTableRows. Only for a card
        /// that declares both `rows` and `csvPath`: elsewhere a csvPath may be a
        /// file the tool writes, or one with no ids in it. Never null.
        /// </summary>
        private static HeronTableRows NamedInTable(IEnumerable<Dictionary<string, string>> needs,
                                                   IDictionary<string, string> supplied)
        {
            string rows = null, path = null;
            var both = 0;
            foreach (var need in needs ?? new Dictionary<string, string>[0])
            {
                string name, type, source;
                if (!Fields(need, out name, out type, out source) || source != "request") continue;
                if (name == "rows") both |= 1;
                if (name == "csvPath") both |= 2;
            }
            if (both == 3 && supplied != null)
            {
                supplied.TryGetValue("rows", out rows);
                supplied.TryGetValue("csvPath", out path);
            }
            // As File.ReadAllText opens it, which is what the tool calls.
            return HeronTableRows.Read(rows, path, file => new System.IO.StreamReader(file));
        }

        /// <summary>
        /// The ones of these ids that are in the model. Looked up in the list of
        /// the model's own ids, so no id is made from a number and a cell that is
        /// not one is passed over.
        /// </summary>
        private static IEnumerable<ElementId> IdsInModel(IEnumerable<string> ids,
                                                      IDictionary<string, ElementId> model)
        {
            if (model == null) yield break;
            foreach (var text in ids)
            {
                ElementId id;
                if (model.TryGetValue(text, out id)) yield return id;
            }
        }

        /// <summary>The given elements that what Revit named belongs to, and what they are.</summary>
        private sealed class Owners
        {
            internal readonly List<string> Ids = new List<string>();
            /// <summary>Does everything Revit named belong to one of them?</summary>
            internal bool All;
            internal readonly Dictionary<string, string> Names = new Dictionary<string, string>(StringComparer.Ordinal);
        }

        /// <summary>The longest Heron looks for them, in milliseconds. Only after a refusal.</summary>
        internal const int OwnersBudget = 500;

        /// <summary>
        /// WHOSE THE NAMED ELEMENTS ARE (issue #2174). Seven walls were given and
        /// Revit named two curtain grid lines, which are nobody's to a reader.
        /// Each given element is asked for its dependents, and a wall for its
        /// curtain grid's lines. Every one is asked, because two can own the same
        /// thing; when the time runs out first, none is named - one found so far
        /// may not be the one. Never throws.
        /// </summary>
        private static Owners OwnersOf(Document doc, List<string> named, IEnumerable<string> given,
                                       IDictionary<string, ElementId> model)
        {
            var found = new Owners();
            if (named.Count == 0) return found;
            try
            {
                var texts = new HashSet<string>(named, StringComparer.Ordinal);
                var clock = System.Diagnostics.Stopwatch.StartNew();
                var owned = new HashSet<string>(StringComparer.Ordinal);
                foreach (var id in IdsInModel(given, model))
                {
                    if (clock.ElapsedMilliseconds > OwnersBudget) return new Owners();
                    var one = doc.GetElement(id);
                    if (one == null || CarriesTheModel(one)) continue;
                    var hangs = new List<ElementId>();
                    try { hangs.AddRange(one.GetDependentElements(null)); }
                    catch (Exception) { }             // an element Revit will not answer that for
                    try
                    {
                        var wall = one as Wall;
                        var grid = wall == null ? null : wall.CurtainGrid;
                        if (grid != null)
                        {
                            hangs.AddRange(grid.GetUGridLineIds());
                            hangs.AddRange(grid.GetVGridLineIds());
                        }
                    }
                    catch (Exception) { }
                    var its = hangs.Select(hung => hung.ToString()).Where(texts.Contains).ToList();
                    if (its.Count == 0) continue;
                    owned.UnionWith(its);
                    var called = NameOf(doc, id);
                    found.Ids.Add(id.ToString());
                    found.Names[id.ToString()] = RevitDispatcher.Clean(ListedAs(doc, id)
                        + (string.IsNullOrEmpty(called) ? "" : " \"" + called + "\""));
                }
                found.All = owned.Count == texts.Count;
            }
            catch (Exception ex)
            {
                HeronApplication.Log("Could not look for what Revit's refusal names: " + ex.Message);
                return new Owners();
            }
            return found;
        }

        /// <summary>
        /// One whose dependents can be most of a model - a level, a view, a type,
        /// a family, a phase, a material. Revit answers that in one call the clock
        /// cannot stop, so it is not asked.
        /// </summary>
        private static bool CarriesTheModel(Element given)
        {
            return given is Level || given is View || given is ElementType || given is Family
                || given is Phase || given is Material;
        }

        /// <summary>
        /// A name in a model is text anybody could have typed, so it is made one
        /// short line, as a refusal's names are. A type is said to be one: its
        /// name is also the name of every element placed from it.
        /// </summary>
        private static void AddName(IDictionary<string, HeronChangeReport.Was> names, Document doc, ElementId id)
        {
            var key = id.ToString();
            if (names.ContainsKey(key)) return;
            names[key] = new HeronChangeReport.Was(
                RevitDispatcher.Clean(ListedAs(doc, id)) + (doc.GetElement(id) is ElementType ? " (type)" : ""),
                RevitDispatcher.Clean(NameOf(doc, id)));
        }

        /// <summary>
        /// The views - templates, schedules, sheets and legends are views to
        /// Revit - types and families in the model, read before the run. Null
        /// when they could not be listed.
        /// </summary>
        private static List<ElementId> Definitions(Document doc)
        {
            try
            {
                var ids = new List<ElementId>(new FilteredElementCollector(doc)
                                                  .WhereElementIsElementType().ToElementIds());
                ids.AddRange(new FilteredElementCollector(doc).OfClass(typeof(View)).ToElementIds());
                ids.AddRange(new FilteredElementCollector(doc).OfClass(typeof(Family)).ToElementIds());
                return ids;
            }
            catch (Exception ex)
            {
                HeronApplication.Log("Could not list the model's views, types and families: " + ex.Message);
                return null;
            }
        }

        /// <summary>What was listed before, and what a step has made since. Null when either is.</summary>
        private static List<ElementId> Both(IList<ElementId> before, IList<ElementId> now)
        {
            return before == null || now == null ? null : before.Union(now).ToList();
        }

        /// <summary>How many of them are not in the model now. 0 when they were never listed.</summary>
        private static int CountGone(Document doc, IList<ElementId> definitions)
        {
            return definitions == null ? 0 : definitions.Count(id => !InModel(doc, id));
        }

        /// <summary>For an arrangement step that may be taken back: any gone, or nobody can say.</summary>
        private static bool AnyGone(Document doc, IList<ElementId> definitions)
        {
            return definitions == null || definitions.Any(id => !InModel(doc, id));
        }

        /// <summary>
        /// Regenerate inside the open transaction. Null when Revit did it,
        /// otherwise its words for why not. Never throws: the caller holds a
        /// transaction and a group, and closes both.
        /// </summary>
        private static string Regenerated(Document doc)
        {
            try
            {
                doc.Regenerate();
                return null;
            }
            catch (Exception ex)
            {
                HeronApplication.Log("Could not regenerate before a commit: " + ex.Message);
                return string.IsNullOrEmpty(ex.Message) ? ex.GetType().Name : ex.Message;
            }
        }

        /// <summary>
        /// The last look before the run's transaction is committed. Null to
        /// carry on, with `takeBack` saying whether it is taken back
        /// uncommitted; otherwise the refusal, given what the rollback left -
        /// the caller rolls back first, and "nothing was deleted" is said only
        /// when that held. `gone` is how many views, types and
        /// families the run deleted: 0 and nothing else is looked at.
        /// </summary>
        private static Func<HeronRollbackWitness.Outcome, string> TrialGate(
            Document target, string name, HeronRisk risk, string request, bool keeping, bool asking,
            bool deleteBox, ConfirmedDelete confirmed, IList<ElementId> definitions,
            Dictionary<string, ElementId> before, HashSet<string> links, RevitChangedSet changed,
            out int gone, out bool takeBack)
        {
            takeBack = false;
            var settled = HeronTrial.Settled(keeping, asking, deleteBox, confirmed != null);

            // WHAT FOLLOWS FROM THE CHANGE, done now rather than at the commit,
            // and BEFORE anything is counted - HeronTrial.FirstLook's order.
            string unfinished;
            var stop = HeronTrial.FirstLook(() => Regenerated(target), () => CountGone(target, definitions),
                                            definitions != null && before != null,
                                            settled, confirmed != null, out gone, out unfinished);
            if (stop == HeronTrial.Stop.NotRegenerated)
                return after => Json.Error("operation_failed",
                    HeronTrial.NotRegenerated(RevitDispatcher.Clean(name), unfinished) + " " + after.Account(),
                    RefusedByRevit);
            if (stop == HeronTrial.Stop.NotListed)
                return after => Json.Error("delete_not_measured",
                    HeronTrial.NotListed(RevitDispatcher.Clean(name)) + " " + after.Account());

            // A SECOND RUN whose first was measured before its commit is
            // compared here even when it has deleted no view, type or family:
            // the box said anything else is stopped before anything goes.
            if (!HeronTrial.ComparedFirst(gone, confirmed != null && confirmed.BeforeCommit)) return null;

            var next = HeronTrial.Decide(gone, keeping, asking, deleteBox, confirmed != null);
            if (next == HeronTrial.Next.CannotDiscard)
                return after => Json.Error("delete_cannot_discard",
                    HeronTrial.CannotDiscard(RevitDispatcher.Clean(name), after.Held) + " " + after.Account());

            // THE SWITCHES, before the commit as well as after it: a run no
            // longer allowed must not be committed to find that out.
            var off = keeping && next == HeronTrial.Next.Commit ? WhyNotKept(name, risk) : null;
            if (off != null)
                return after => Json.Error("permission_withdrawn", string.Concat(off, " ", after.Account()));

            var now = ModelIds(target);
            if (now == null || before == null)
                return after => Json.Error("delete_not_measured",
                    HeronTrial.NotListed(RevitDispatcher.Clean(name)) + " " + after.Account());

            var going = HeronTrial.NotIn(before.Keys, now.Keys);
            if (LinkGuardCovers(request, keeping))
            {
                var linked = going.Count(id => links != null && links.Contains(id));
                if (linked > 0) return after => LinkDeletedRefusal(name, linked, after);
            }

            if (next == HeronTrial.Next.Commit)
            {
                if (confirmed == null) return null;

                // D-142's SECOND RUN, compared here and not after the commit -
                // the first run's list was read this way too.
                var how = HeronDeleteQuestion.Differs(confirmed.Ids, going);
                if (how != null)
                    return after => confirmed.OnReply(Json.Error("delete_set_changed",
                        HeronDeleteQuestion.SetChanged(name, how, after.Account(), after.Held)));
                confirmed.Settled = gone > 0;
                return null;
            }

            // ONLY WHAT AN EARLIER STEP OF THIS RUN MADE: none of it was in the
            // model, so there is nothing to show in the Delete box.
            if (HeronTrial.OnlyMadeHere(keeping, going.Count))
                return after => Json.Error("delete_not_measured",
                    HeronTrial.MadeHere(RevitDispatcher.Clean(name)) + " " + after.Account());

            takeBack = true;
            changed.Tried(going.Select(id => before[id]).ToList(),
                          HeronTrial.NotIn(now.Keys, before.Keys).Select(id => now[id]).ToList());
            // Read now, while what it made is still there (5b-1700, D-228).
            changed.MadeAgain = KindsMadeAgain(target, changed.Added);
            HeronApplication.Log("Trial: '" + RevitDispatcher.Clean(name) + "' deletes " + gone
                + " view(s), type(s) or famil(ies) - taken back before its commit (row 5b-2354).");
            return null;
        }
    }
}
