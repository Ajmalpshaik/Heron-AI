// Heron-Agent:  none
// Heron-Step:   7
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System;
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

        /// <summary>Why a run is stopped before anything is asked about what it deleted.</summary>
        internal enum Stop
        {
            /// <summary>It is not: carry on with what was counted.</summary>
            None,

            /// <summary>Revit could not regenerate it - NotRegenerated.</summary>
            NotRegenerated,

            /// <summary>The model's own list was not read - NotListed.</summary>
            NotListed,
        }

        /// <summary>
        /// THE FIRST LOOK AT WHAT A RUN DELETED, before its commit, and its
        /// order is the rule: Revit removes some elements only when it
        /// regenerates, so it regenerates BEFORE anything is counted. A model
        /// it will not regenerate is not committed on trial, nor a second run
        /// that was promised it deletes only what was shown. One nobody will
        /// take back goes on to its commit, where Revit says why in its own
        /// words. Here, with Revit's two answers handed in, so the order is run
        /// by the test host and not only read in the source.
        /// </summary>
        /// <param name="regenerate">Regenerates: null when Revit did it, else its words.</param>
        /// <param name="countGone">How many views, types and families are gone now.</param>
        /// <param name="listed">Was the model listed before the run?</param>
        internal static Stop FirstLook(Func<string> regenerate, Func<int> countGone, bool listed,
                                       bool settled, bool confirmed, out int gone, out string unfinished)
        {
            unfinished = regenerate();
            gone = countGone();
            if (unfinished != null && (!settled || confirmed)) return Stop.NotRegenerated;
            return !listed && !settled ? Stop.NotListed : Stop.None;
        }

        /// <summary>
        /// A keep that deletes nothing that was in the model before the run:
        /// only what its own earlier steps made. The Delete box would have
        /// nothing to show, so it is refused - MadeHere.
        /// </summary>
        /// <param name="going">How many elements that were in the model are gone.</param>
        internal static bool OnlyMadeHere(bool keeping, int going)
        {
            return keeping && going == 0;
        }

        /// <summary>
        /// Must the run made again after Delete be compared with what was shown
        /// BEFORE its commit? Whenever it deletes a view, a type or a family -
        /// and whenever the first run was itself measured before its commit,
        /// even when this one has deleted no such thing yet: the box promised
        /// that anything else is stopped before anything goes, and a compare
        /// after the commit cannot keep that.
        /// </summary>
        internal static bool ComparedFirst(int gone, bool shownBeforeCommit)
        {
            return gone > 0 || shownBeforeCommit;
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
        /// Null when nothing more went. AN ID THAT WAS NOT IN THE LIST READ
        /// BEFORE THE RUN is said too, apart: until 2026-12-26 it was dropped
        /// without a word, while the box had promised the reply names what
        /// Revit deletes on top. What the run made and removed itself never
        /// reaches here - Revit's own count leaves it out (RevitChangedSet).
        /// </summary>
        /// <param name="shown">The ids the box listed.</param>
        /// <param name="now">The ids Revit counted deleted.</param>
        /// <param name="before">Every id in the model before the run; null when unread.</param>
        internal static string DeletedUnshown(ICollection<string> shown, IEnumerable<string> now,
                                              ICollection<string> before)
        {
            var more = NotIn(now, shown);
            var unlisted = before == null ? new List<string>() : NotIn(more, before);
            if (before != null) more.RemoveAll(id => !before.Contains(id));
            if (more.Count == 0 && unlisted.Count == 0) return null;

            var said = more.Count == 0 ? "" :
                "DELETED AND NOT SHOWN IN THE BOX: " + more.Count + " more "
                 + (more.Count == 1 ? "element (id " : "elements (ids ") + FirstOf(more)
                 + "). Revit deleted " + (more.Count == 1 ? "it" : "them") + " while it finished the "
                 + "change, after the modeller's Delete, and Ctrl+Z may not bring "
                 + (more.Count == 1 ? "it" : "them") + " back. Look at the model before you save it.";
            if (unlisted.Count == 0) return said;

            return said + (said.Length == 0 ? "" : " ")
                 + "Revit " + (said.Length == 0 ? "" : "also ") + "reported "
                 + (unlisted.Count == 1 ? "one id" : unlisted.Count + " ids") + " deleted that "
                 + (unlisted.Count == 1 ? "was" : "were") + " not in the list of the model Heron read "
                 + "before the change ("
                 + (unlisted.Count == 1 ? "id " : "ids ") + FirstOf(unlisted) + "), so Heron cannot say "
                 + "what " + (unlisted.Count == 1 ? "it was." : "they were.");
        }

        /// <summary>The first GoneNamed of them, and how many more.</summary>
        private static string FirstOf(List<string> ids)
        {
            return ids.Count <= HeronRollbackWitness.GoneNamed
                ? string.Join(", ", ids)
                : string.Join(", ", ids.GetRange(0, HeronRollbackWitness.GoneNamed))
                  + ", and " + (ids.Count - HeronRollbackWitness.GoneNamed) + " more";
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

        /// <summary>
        /// A model Revit upgraded as it opened it has no unsaved changes, and
        /// its file is still the old one (row 5b-2296). "NOTHING TO SAVE, its
        /// file already holds what is open" was said of it, which is not true.
        /// Heron does not save it unasked: the older Revit could not open it again.
        /// </summary>
        /// <param name="format">The release the file is in, as Revit reads it, or null.</param>
        internal static string OlderOnDisk(string title, string path, string format)
        {
            return "NOT SAVED, AND THE FILE IS STILL THE OLD ONE. '" + title + "' has no unsaved changes, but "
                 + "Revit upgraded it only in memory: its file at " + path + " is still in "
                 + (string.IsNullOrEmpty(format) ? "an older Revit release" : "the Revit " + format + " format")
                 + ". To keep it in this release, use File > Save As in Revit. Save under a new name if anyone "
                 + "still opens it in the older Revit, which cannot open the upgraded file.";
        }

        /// <summary>Beside it, when the run also asked for that window to be closed.</summary>
        internal static string LeftOpen(string title)
        {
            return "The window of '" + title + "' was left open, because what is open is not in its file. "
                 + "Close it by hand once you have saved it, or if you do not want the upgrade.";
        }

        /// <summary>
        /// THE UNDO RULE OF A KEPT JOB THAT ALSO WORKS OUTSIDE THE MODEL - an
        /// export, a save, a sync. "IF anything was written, all of it is ONE undo
        /// step" was said of one: it had written a file, and nothing in the model,
        /// so Ctrl+Z took back what the modeller did before it.
        /// </summary>
        /// <param name="counted">Did Revit's own report of the job arrive, read whole?</param>
        /// <param name="changed">How many elements it counted.</param>
        /// <param name="sendsOut">A Publish job: it may sync, which empties the undo list.</param>
        internal static string UndoRuleOutside(bool counted, int changed, bool sendsOut)
        {
            const string never = " A file it wrote, a save or a sync is never taken back by Ctrl+Z.";
            if (!counted)
                return "Revit did not tell Heron whether this job changed anything in the model, so look at "
                     + "Revit's Undo list before you press Ctrl+Z." + never;
            if (changed == 0)
                return "Revit counted nothing changed in the model, so there is no new undo entry and Ctrl+Z "
                     + "would undo whatever you did before this." + never;
            return "What it changed IN THE MODEL is one undo step"
                 + (sendsOut ? ", unless it also synchronised: a sync empties Revit's Undo list" : "") + "." + never;
        }

        /// <summary>
        /// WHAT CTRL+Z IS WORTH after a change, for the sentences of the save
        /// that follows it (RevitFragmentSave). Until 2026-12-26 a save said
        /// "one Ctrl+Z undoes it" of a run that changed nothing - so Ctrl+Z
        /// would have taken what the modeller did before it - and of one that
        /// deleted a view, which Ctrl+Z may not bring back (row 5b-2266).
        /// </summary>
        internal sealed class After
        {
            private readonly bool _counted;
            private readonly bool _mayNotUndo;
            private readonly int _changed;

            /// <param name="kept">Did Revit report the change kept?</param>
            /// <param name="counted">Did Revit's own report of it arrive, and was it read whole?</param>
            /// <param name="changed">How many elements that report counted.</param>
            /// <param name="mayNotUndo">Did it delete a view, a type or a family?</param>
            internal After(bool kept, bool counted, int changed, bool mayNotUndo)
            {
                Kept = kept;
                _counted = counted;
                _changed = changed;
                _mayNotUndo = mayNotUndo;
            }

            internal bool Kept { get; private set; }

            private bool Nothing { get { return _counted && _changed == 0; } }

            /// <summary>What happened to the change itself, said beside a save not done.</summary>
            internal string Itself()
            {
                if (!Kept) return "The change itself was rolled back, as a preview is.";
                if (_mayNotUndo) return "The change itself was kept, " + MayNotUndo;
                if (Nothing)
                    return "This run changed nothing in the model, so there is nothing to undo: do not "
                         + "press Ctrl+Z for it.";
                if (!_counted)
                    return "Revit did not tell Heron whether this run changed anything in the model, so look "
                         + "at Revit's Undo list before you press Ctrl+Z.";
                return "The change itself was kept - one Ctrl+Z in Revit undoes it.";
            }

            /// <summary>
            /// That a save which was done cannot be undone, and what Ctrl+Z does
            /// beside it. The one that offers Ctrl+Z keeps the words an add-in had
            /// before 2026-12-26: an older chat side takes exactly those out when
            /// the reply does not show the run on Revit's undo list
            /// (heron_write.NOT_SHOWN_TO_UNDO).
            /// </summary>
            internal string SaveCannotBeUndone()
            {
                if (Kept && !Nothing && !_mayNotUndo && _counted)
                    return "A SAVE CANNOT BE UNDONE: Ctrl+Z takes back the change, never the save.";
                const string never = "A SAVE CANNOT BE UNDONE.";
                if (!Kept || Nothing) return never;
                return never + (_mayNotUndo
                    ? " Ctrl+Z never takes back the save. The change itself was kept, " + MayNotUndo
                    : " Ctrl+Z never takes back a save.");
            }
        }

        /// <summary>The refusal for Next.CannotDiscard; the rollback's account follows it.</summary>
        /// <param name="held">Did the rollback hold? Only then was nothing deleted.</param>
        internal static string CannotDiscard(string name, bool held = true)
        {
            return "'" + name + "' deletes a view, a type or a family, and this tool's result is shown "
                 + "first with Keep or Discard. Revit may not be able to bring those back once the change "
                 + "is made, so Discard could not be promised. " + (held ? "Nothing was deleted. " : "")
                 + "Delete them in Revit "
                 + "by hand, or turn Ask to Delete off in Heron's Settings if you agree to it being kept "
                 + "without that box.";
        }
    }
}
