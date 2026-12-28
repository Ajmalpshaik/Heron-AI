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
using Autodesk.Revit.UI;
using Heron.Bridge;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// A Revit link is never deleted from a chat - not yet. FRAGMENT-ISSUES
    /// row 5b-1904, the owner's answer on issue #1103 (2026-12-03): "refuse
    /// it until OS13 passes. Remove links yourself in Manage Links meanwhile."
    ///
    /// WHY. Heron rolls a change back to preview it (D-155), to measure a
    /// delete before it asks (D-142) and on Discard (D-126), and each says the
    /// model is as it was. For a deleted link TYPE that is not known: another
    /// platform records that deleting one unloads its document and a rollback
    /// does not load it again. NEEDS-CHECKING Group OS, OS13, finds out. Until
    /// it passes, a promise Heron cannot keep is not made - Article 7 asks for
    /// care on anything touching a link.
    ///
    /// TWO LOOKS, both before anything is kept:
    ///
    ///   BEFORE THE RUN   DELETE_ELEMENTS handed a link type or a link
    ///                    placement is refused before its code runs - so the
    ///                    delete whose rollback is in doubt never happens.
    ///                    It is the card routing sends "remove the link
    ///                    completely" to, and the one the row names.
    ///   AFTER THE RUN    any other card whose run Revit counted deleting a
    ///                    link type or placement - by Revit's count, as D-142
    ///                    counts, never a card's flag - is rolled back and
    ///                    refused, and the reply says the link may not have
    ///                    come back and where to look.
    ///
    /// WHICH RUNS. A run that would KEEP - `apply`, or a DRAFT's one run - from
    /// any door, and EVERY run the server sends: a chat's or the Companion's
    /// `revit_change`, dry run included, which is the only sender of
    /// `requestId` (D-161). The proving client sends none, so OS13's own dry
    /// run - the measurement that lifts this guard - can still be made, on the
    /// Snowdon copy, with the owner's yes.
    ///
    /// LIFTED when OS13 shows Revit's rollback brings a deleted link back: a
    /// decision of its own, then this file goes - all but PickedInLinks, which
    /// only reads what is picked inside a link, for BindNeeds (row 5b-2612).
    /// </summary>
    internal static partial class RevitFragment
    {
        /// <summary>
        /// How many elements are picked inside each linked model, by the
        /// link's name - row 5b-2612. Selection.GetReferences arrived at Revit
        /// 2023; before it NOTASKED is true when the model has a link at all,
        /// since the pick might then be in one, and never in a model without.
        /// Read only to be said: nothing is bound from it. An element picked by
        /// two of its faces is one. RevitWrite's move asks it too (row 5b-2613).
        /// </summary>
        internal static IDictionary<string, int> PickedInLinks(UIDocument uidoc, Document doc,
                                                              out bool notAsked)
        {
            var found = new Dictionary<string, int>(StringComparer.Ordinal);
            notAsked = false;
            try
            {
                // BY NAME, as ZOOM_TO_LINKED_ELEMENTS reaches SetReferences, so
                // one code stands on every release and check-api-surface stays clean.
                var ask = uidoc.Selection.GetType().GetMethod("GetReferences", Type.EmptyTypes);
                if (ask == null)
                {
                    notAsked = new FilteredElementCollector(doc).OfClass(typeof(RevitLinkInstance)).Any();
                    return found;
                }

                var seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (var reference in (IEnumerable<Reference>)ask.Invoke(uidoc.Selection, null))
                {
                    if (reference == null || reference.LinkedElementId == ElementId.InvalidElementId) continue;
                    if (!seen.Add(reference.ElementId + "/" + reference.LinkedElementId)) continue;

                    var link = doc.GetElement(reference.ElementId) as RevitLinkInstance;
                    var linked = link == null ? null : link.GetLinkDocument();
                    var name = linked != null ? linked.Title
                             : link != null ? link.Name : "a linked model";
                    int count;
                    found[name] = found.TryGetValue(name, out count) ? count + 1 : 1;
                }
            }
            catch (Exception)
            {
                // Not known is not none: the words must not say that nothing is picked.
                notAsked = true;
                found.Clear();
            }
            return found;
        }

        /// <summary>The one card a link removal is routed to (row 5b-1904).</summary>
        private const string DeleteCard = "delete-elements";

        /// <summary>
        /// Every link type and link placement in the model, by id - read once,
        /// before the run. Empty for a model with no links, and then neither
        /// look costs anything more.
        /// </summary>
        internal static HashSet<string> LinkIds(Document doc)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            if (doc == null) return ids;
            try
            {
                foreach (var id in new FilteredElementCollector(doc).OfClass(typeof(RevitLinkType))
                                                                     .ToElementIds())
                    ids.Add(id.ToString());
                foreach (var id in new FilteredElementCollector(doc).OfClass(typeof(RevitLinkInstance))
                                                                     .ToElementIds())
                    ids.Add(id.ToString());
            }
            catch (Exception ex)
            {
                // NOT READ IS NOT "NO LINKS" for the card that deletes: it is
                // refused below by its own words rather than run blind.
                HeronApplication.Log("Could not list the model's links: " + ex.Message);
                return null;
            }
            return ids;
        }

        /// <summary>
        /// Whether this run is one the guard covers: it would keep, or the
        /// server sent it (a chat or the Companion - D-161's requestId).
        /// </summary>
        internal static bool LinkGuardCovers(string request, bool keeping)
        {
            return keeping || !string.IsNullOrEmpty(Json.ReadString(request, "requestId"));
        }

        /// <summary>
        /// Before the run: DELETE_ELEMENTS handed a link type or placement.
        /// Null to carry on; otherwise the refusal - nothing of the card has
        /// run. `links` null means the links could not be listed.
        /// </summary>
        internal static string LinkDeleteBefore(string name, string request, bool keeping,
                                                IEnumerable<object> bound, HashSet<string> links)
        {
            if (!string.Equals(name, DeleteCard, StringComparison.OrdinalIgnoreCase)) return null;
            if (!LinkGuardCovers(request, keeping)) return null;

            if (links == null)
            {
                return Json.Error("link_delete_refused",
                    "Heron could not list this model's Revit links, so it cannot be sure '" +
                    RevitDispatcher.Clean(name) + "' would not delete one - and it does not delete " +
                    "a link from a chat yet. Nothing was deleted. Remove a link yourself in " +
                    "Manage Links.");
            }
            if (links.Count == 0) return null;

            var handed = RevitReadBack.HandedTo(bound, null, int.MaxValue)
                                      .Select(id => id.ToString())
                                      .Where(links.Contains)
                                      .ToList();
            if (handed.Count == 0) return null;

            return Json.Error("link_delete_refused",
                "Heron does not delete a Revit link from a chat yet: '" + RevitDispatcher.Clean(name) +
                "' was handed " + handed.Count + " link type" + (handed.Count == 1 ? "" : "s") +
                " or placement" + (handed.Count == 1 ? "" : "s") + " (id " +
                string.Join(", ", handed.Take(10)) + (handed.Count > 10 ? ", ..." : "") +
                "). Nothing was deleted. Remove a link yourself in Manage Links. Whether " +
                "Revit's Discard brings a deleted link back is not checked yet (NEEDS-CHECKING " +
                "OS13, row 5b-1904); until it is, Heron refuses.");
        }

        /// <summary>
        /// After the run, before anything is kept: the ids Revit counted
        /// deleted that were links. Empty when none.
        /// </summary>
        internal static List<string> LinksDeleted(ICollection<ElementId> deleted, HashSet<string> links)
        {
            if (deleted == null || links == null || links.Count == 0) return new List<string>();
            return deleted.Select(id => id.ToString()).Where(links.Contains).ToList();
        }

        /// <summary>
        /// The words for a run that deleted a link and was rolled back - said
        /// plainly, because whether the rollback reloaded it is the very thing
        /// not known.
        /// </summary>
        internal static string LinkDeletedRefusal(string name, int count,
                                                  HeronRollbackWitness.Outcome after)
        {
            return Json.Error("link_delete_rolled_back",
                HeronDeleteQuestion.LinkDeleted(RevitDispatcher.Clean(name), count,
                                                after.Account(), after.Held));
        }
    }
}
