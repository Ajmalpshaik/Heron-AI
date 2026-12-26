// Heron-Agent:  none
// Heron-Step:   7
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System.Collections.Generic;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// Whether a run that deleted a view, a type or a family may be committed,
    /// when it may still have to be taken back - FRAGMENT-ISSUES row 5b-2354.
    ///
    /// WHY. A dry run is the change run for real: committed, then its
    /// transaction group rolled back (D-55, D-155). Revit cannot undo some
    /// deletes - its own box says so for a view: "You cannot undo or redo the
    /// view deletion" - and at that commit it empties its undo list, groups
    /// still open included. The rollback that follows has nothing left to take
    /// back, and still answers "rolled back". On 2026-12-23 a dry run said so
    /// with 106 elements gone.
    ///
    /// SO IT IS TAKEN BACK BEFORE THE COMMIT, where a transaction's own
    /// rollback still holds. What went is read off the model itself, because
    /// Revit reports a change only when it is committed.
    ///
    /// WHICH DELETES IS NOT FULLY KNOWN. Views always, and a purge of types and
    /// families once, while other purges of the same kinds did not. So these
    /// three are never committed on trial, and HeronRollbackWitness compares
    /// the whole model after EVERY rollback for whatever this does not name.
    ///
    /// Names no Autodesk type: tests/Heron.RollbackWitness.TestHost runs it.
    /// </summary>
    internal static class HeronTrial
    {
        internal enum Next
        {
            /// <summary>Commit it, as every run is.</summary>
            Commit,

            /// <summary>Take it back uncommitted, and report it as a trial.</summary>
            TakeBack,

            /// <summary>Refuse: it would be asked Keep or Discard, and Discard could not work.</summary>
            CannotDiscard,
        }

        /// <param name="gone">How many views, types and families the run deleted.</param>
        /// <param name="keeping">Sent to keep, or a DRAFT's one run.</param>
        /// <param name="asking">A DRAFT's one run, which D-119 asks Keep or Discard.</param>
        /// <param name="deleteBox">Does the Delete box ask first? See DeleteBox.</param>
        /// <param name="confirmed">Is this the second run, after Delete was pressed?</param>
        internal static Next Decide(int gone, bool keeping, bool asking, bool deleteBox, bool confirmed)
        {
            if (gone <= 0 || Settled(keeping, asking, deleteBox, confirmed)) return Next.Commit;
            return keeping && asking ? Next.CannotDiscard : Next.TakeBack;
        }

        /// <summary>
        /// Is nobody left to ask, so that what this run commits stays? Anything
        /// else may still be taken back.
        /// </summary>
        internal static bool Settled(bool keeping, bool asking, bool deleteBox, bool confirmed)
        {
            return keeping && (!deleteBox || (confirmed && !asking));
        }

        /// <summary>
        /// What Revit deleted at the commit of a confirmed run that the box did
        /// not list - it matched the box before the commit. Kept, because a
        /// rollback after that commit may bring nothing back, so it is named
        /// plainly instead. By id: it is gone, and nothing else of it was read.
        /// Null when nothing more went. An element the run made itself was not
        /// in the model, so it is not one of them.
        /// </summary>
        /// <param name="shown">The ids the box listed.</param>
        /// <param name="now">The ids Revit counted deleted.</param>
        /// <param name="before">Every id in the model before the run; null when unread.</param>
        internal static string DeletedUnshown(ICollection<string> shown, IEnumerable<string> now,
                                              ICollection<string> before)
        {
            var more = NotIn(now, shown);
            if (before != null) more.RemoveAll(id => !before.Contains(id));
            if (more.Count == 0) return null;

            var named = more.Count > HeronRollbackWitness.GoneNamed
                ? more.GetRange(0, HeronRollbackWitness.GoneNamed) : more;
            return "DELETED AND NOT SHOWN IN THE BOX: " + more.Count + " more "
                 + (more.Count == 1 ? "element (id " : "elements (ids ") + string.Join(", ", named)
                 + (more.Count > named.Count ? ", and " + (more.Count - named.Count) + " more" : "")
                 + "). Revit deleted " + (more.Count == 1 ? "it" : "them") + " while it finished the "
                 + "change, after the modeller's Delete, and Ctrl+Z may not bring "
                 + (more.Count == 1 ? "it" : "them") + " back. Look at the model before you save it.";
        }

        /// <summary>An arrangement step that deletes one, in a run that may be taken back.</summary>
        internal const string StepCannotBeTried =
            "it deletes a view, a type or a family, which Revit may not be able to bring back, so it "
            + "cannot be tried as part of a run that may still be taken back - send that delete by itself";

        /// <summary>The model's own list could not be read, so nothing can be tried safely.</summary>
        internal static string NotListed(string name)
        {
            return "Heron could not list what is in this model, so it could not tell whether '" + name
                 + "' deletes something Revit cannot bring back. It was taken back before it was finished.";
        }

        /// <summary>Revit could not regenerate the change, so what it deletes is not known.</summary>
        internal static string NotRegenerated(string name, string why)
        {
            return "Revit could not work out the whole result of '" + name + "' (it said: " + why
                 + "), so Heron could not tell whether that deletes something Revit cannot bring back. "
                 + "It was taken back before it was finished.";
        }

        /// <summary>A keep that deletes nothing but what the steps before it made.</summary>
        internal static string MadeHere(string name)
        {
            return "'" + name + "' deletes a view, a type or a family that an earlier step of this request "
                 + "made. It is not in the model yet, so the Delete box could not show it, and Revit may "
                 + "not be able to bring it back once that is finished. Send the earlier steps first, and "
                 + "this one on its own.";
        }

        /// <summary>
        /// Whether such a run is asked in the Delete box: with Ask to Delete on,
        /// and with Ask to Keep on alone - its Keep or Discard box comes after
        /// the commit, too late for Discard, so the question is asked before.
        /// </summary>
        internal static bool DeleteBox(bool asksToDelete, bool asksToKeep)
        {
            return asksToDelete || asksToKeep;
        }

        /// <summary>Every id in `these` that is not in `those`.</summary>
        internal static List<string> NotIn(IEnumerable<string> these, ICollection<string> those)
        {
            var missing = new List<string>();
            foreach (var id in these)
                if (!those.Contains(id)) missing.Add(id);
            return missing;
        }

        /// <summary>What a trial taken back before its commit did not see.</summary>
        internal const string NotFinished =
            "It deletes a view, a type or a family, which Revit may not be able to bring back once the "
            + "change is finished, so Heron took it back before finishing it. What it had deleted and "
            + "added by then is counted, and Revit can delete or add more while it finishes a change. "
            + "Elements it only changes are not counted, and a warning Revit gives while finishing was "
            + "not seen.";

        /// <summary>Said of a KEPT run of this kind, beside the undo rule.</summary>
        internal const string MayNotUndo =
            "BUT IT DELETED A VIEW, A TYPE OR A FAMILY, and Revit can empty its Undo list when it does "
            + "that - so Ctrl+Z may not bring this back.";

        /// <summary>The refusal for Next.CannotDiscard; the rollback's account follows it.</summary>
        internal static string CannotDiscard(string name)
        {
            return "'" + name + "' deletes a view, a type or a family, and this tool's result is shown "
                 + "first with Keep or Discard. Revit may not be able to bring those back once the change "
                 + "is made, so Discard could not be promised. Nothing was deleted. Delete them in Revit "
                 + "by hand, or turn Ask to Delete off in Heron's Settings if you agree to it being kept "
                 + "without that box.";
        }
    }
}
