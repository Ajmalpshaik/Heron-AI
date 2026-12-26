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
        /// uncommitted; otherwise the refusal, given the rollback's account -
        /// the caller rolls back first. `gone` is how many views, types and
        /// families the run deleted: 0 and nothing else is looked at.
        /// </summary>
        private static Func<string, string> TrialGate(Document target, string name, HeronRisk risk,
                                                      string request, bool keeping, bool asking,
                                                      bool deleteBox, ConfirmedDelete confirmed,
                                                      IList<ElementId> definitions,
                                                      Dictionary<string, ElementId> before,
                                                      HashSet<string> links, RevitChangedSet changed,
                                                      out int gone, out bool takeBack)
        {
            takeBack = false;
            var settled = HeronTrial.Settled(keeping, asking, deleteBox, confirmed != null);

            // WHAT FOLLOWS FROM THE CHANGE, done now rather than at the commit,
            // and BEFORE anything is counted: Revit removes some elements only
            // when it regenerates. A model it will not regenerate is not
            // committed on trial. One nobody will take back goes on to its
            // commit, where Revit says why in its own words.
            var unfinished = Regenerated(target);
            gone = CountGone(target, definitions);
            if (unfinished != null && (!settled || confirmed != null))
                return account => Json.Error("operation_failed",
                    HeronTrial.NotRegenerated(RevitDispatcher.Clean(name), unfinished) + " " + account);
            if ((definitions == null || before == null) && !settled)
                return account => Json.Error("delete_not_measured",
                    HeronTrial.NotListed(RevitDispatcher.Clean(name)) + " " + account);
            if (gone == 0) return null;

            var next = HeronTrial.Decide(gone, keeping, asking, deleteBox, confirmed != null);
            if (next == HeronTrial.Next.CannotDiscard)
                return account => Json.Error("delete_cannot_discard",
                    HeronTrial.CannotDiscard(RevitDispatcher.Clean(name)) + " " + account);

            // THE SWITCHES, before the commit as well as after it: a run no
            // longer allowed must not be committed to find that out.
            var off = keeping && next == HeronTrial.Next.Commit ? WhyNotKept(name, risk) : null;
            if (off != null)
                return account => Json.Error("permission_withdrawn", string.Concat(off, " ", account));

            var now = ModelIds(target);
            if (now == null || before == null)
                return account => Json.Error("delete_not_measured",
                    HeronTrial.NotListed(RevitDispatcher.Clean(name)) + " " + account);

            var going = HeronTrial.NotIn(before.Keys, now.Keys);
            if (LinkGuardCovers(request, keeping))
            {
                var linked = going.Count(id => links != null && links.Contains(id));
                if (linked > 0) return account => LinkDeletedRefusal(name, linked, account);
            }

            if (next == HeronTrial.Next.Commit)
            {
                if (confirmed == null) return null;

                // D-142's SECOND RUN, compared here and not after the commit -
                // the first run's list was read this way too.
                var how = HeronDeleteQuestion.Differs(confirmed.Ids, going);
                if (how != null)
                    return account => confirmed.OnReply(Json.Error("delete_set_changed",
                        HeronDeleteQuestion.SetChanged(name, how, account)));
                confirmed.Settled = true;
                return null;
            }

            // ONLY WHAT AN EARLIER STEP OF THIS RUN MADE: none of it was in the
            // model, so there is nothing to show in the Delete box.
            if (keeping && going.Count == 0)
                return account => Json.Error("delete_not_measured",
                    HeronTrial.MadeHere(RevitDispatcher.Clean(name)) + " " + account);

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
