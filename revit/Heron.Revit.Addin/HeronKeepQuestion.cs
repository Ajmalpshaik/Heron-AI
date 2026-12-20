// Heron-Agent:  none
// Heron-Step:   7
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System;
using System.Globalization;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// The words of Revit's Keep or Discard question, and D-60's highlight
    /// cap - D-126, which makes one question of two.
    ///
    /// ONE QUESTION, TWO DOORS. D-119 put a Keep or Discard box in front of a
    /// DRAFT fragment's one run on a live model ("apply": "ask"). D-126 puts
    /// the same box in front of every change a chat keeps through
    /// revit_change, while the owner's write.askBeforeKeeping is on. Either
    /// way the run has happened inside Heron's TransactionGroup, the changed
    /// elements are selected, isolated and zoomed to, and
    /// RevitFragment.AskTheModeller shows this file's words. Keep assimilates
    /// the group - one undo entry - and Discard rolls it back.
    ///
    /// THIS FILE NAMES NO AUTODESK TYPE, on purpose. The words and the cap
    /// are the half that can be wrong without Revit, so
    /// tests/Heron.KeepQuestion.TestHost links this file by source and checks
    /// them on any machine. Which dialog result keeps is RevitFragment's -
    /// only the Keep link, read there and checked by tests/test_try_once.py.
    /// Whether Revit then does what it is told is the PC's to prove
    /// (NEEDS-CHECKING Groups EM and ET).
    /// </summary>
    internal static class HeronKeepQuestion
    {
        /// <summary>
        /// D-60's cap: above this many elements in one set, the set is not
        /// selected or isolated, and the question says so rather than drawing
        /// a plausible part of it. Applied to each set on its own - added and
        /// changed - so a run that changed thousands can still show the few it
        /// added.
        ///
        /// D-60 calls 500 "the default of a setting". No setting reads it yet,
        /// so it is a constant here, and D-126 records that gap.
        /// </summary>
        public const int HighlightCap = 500;

        /// <summary>
        /// Is there anything to ask about? Not when Revit reported nothing
        /// added, changed or deleted - a run that opened a view (D-115) or a
        /// rename that matched nothing. The group holds no change, so Keep and
        /// Discard would leave the model the same, and a question with no
        /// difference between its answers is one a modeller learns to click
        /// through. A DRAFT's one run (D-119) is asked whatever it counted:
        /// its Keep is its proof's positive case.
        /// </summary>
        public static bool Asks(int added, int changed, int deleted)
        {
            return added > 0 || changed > 0 || deleted > 0;
        }

        /// <summary>Is a set of this size shown on screen? Empty shows nothing.</summary>
        public static bool Highlights(int count)
        {
            return count > 0 && count <= HighlightCap;
        }

        /// <summary>
        /// The room left round the change when the view is zoomed to it, in
        /// Revit's internal feet: a quarter of the larger side of the box
        /// round everything shown, and never less than 1000 mm. The owner's
        /// ask, 2026-10-18 - see the change "with a little space around it".
        ///
        /// THE MINIMUM IS WHAT MAKES ONE ELEMENT ZOOMABLE. A single pipe or a
        /// level is a box with no depth in a plan or an elevation, and a
        /// rectangle with no height is not one Revit can centre on. A size
        /// that is not a size - NaN, infinite, below zero - gives the minimum.
        /// </summary>
        /// <param name="width">The box's size along X, in feet.</param>
        /// <param name="depth">Along Y, in feet.</param>
        /// <param name="height">Along Z, in feet.</param>
        public static double ZoomMarginFeet(double width, double depth, double height)
        {
            var larger = 0.0;
            foreach (var side in new[] { width, depth, height })
            {
                if (!double.IsNaN(side) && !double.IsInfinity(side) && side > larger)
                    larger = side;
            }
            return Math.Max(larger * ZoomMarginShare, ZoomMarginMinimumMm / MmPerFoot);
        }

        /// <summary>A quarter of the larger side - ZoomMarginFeet.</summary>
        public const double ZoomMarginShare = 0.25;

        /// <summary>Never less than this much room, in millimetres - ZoomMarginFeet.</summary>
        public const double ZoomMarginMinimumMm = 1000;

        private const double MmPerFoot = 304.8;

        public const string Title = "Heron - keep this change?";
        public const string KeepLink = "Keep it";
        public const string DiscardLink = "Discard it";
        public const string DiscardNote = "Put the model back exactly as it was. Nothing is kept.";

        /// <summary>
        /// The question in one line. A DRAFT's one run says it has never been
        /// proved, because that is the reason it is being asked at all.
        /// </summary>
        public static string Headline(string name, bool neverProved)
        {
            return neverProved
                ? "'" + Named(name) + "' has never been proved. Keep what it did?"
                : "Keep what Heron just did?";
        }

        /// <summary>The Keep link's second line: what Ctrl+Z will be called.</summary>
        public static string KeepNote(string name)
        {
            return "I have checked it and it is right. It stays as one undo step, \"Heron: "
                 + Named(name) + "\".";
        }

        /// <summary>
        /// The dialog's body: what ran, what Revit counted, what is on screen,
        /// and what each answer does.
        /// </summary>
        /// <param name="name">The fragment, as the undo entry will name it.</param>
        /// <param name="model">The document's title.</param>
        /// <param name="added">Elements Revit reported added - all of them,
        /// views and types included, because a view made is a change too.</param>
        /// <param name="changed">Elements Revit reported changed, the same way.</param>
        /// <param name="deleted">Elements Revit reported deleted. Only counted -
        /// a deleted element cannot be shown.</param>
        /// <param name="onScreen">What OnScreen said is drawn.</param>
        /// <param name="sendsOut">Is the run a publish - one that may send
        /// something out of the model, an export, a save, a sync? What it sent
        /// while it ran Discard cannot take back.</param>
        /// <param name="neverProved">A DRAFT's one run (D-119)?</param>
        /// <param name="redrawn">Was the view redrawn after the change? When it
        /// was not, what is on screen may not show the change, and the box
        /// says so rather than invite a Keep on an old picture.</param>
        /// <param name="waitsForKeep">WaitsForKeep's sentence for the save the
        /// run asked Heron to make AFTER the box - or null when it asked for
        /// none. Said only for a publish, instead of "done already": that save
        /// has not happened, Keep makes it and Discard does not (D-171 point 5,
        /// row 5b-1824).</param>
        public static string Content(string name, string model, int added, int changed,
                                     int deleted, string onScreen, bool sendsOut,
                                     bool neverProved, bool redrawn, string waitsForKeep)
        {
            var text = "";
            if (neverProved)
            {
                text = redrawn
                    ? "Heron ran it once, for real, on this model, and the view now shows the "
                      + "result. Look at it before you choose.\n\n"
                    : "Heron ran it once, for real, on this model, but COULD NOT REDRAW THE VIEW - "
                      + "what you see may not show the change. Discard unless you can see it.\n\n";
            }

            text += "'" + Named(name) + "' ran in " + Named(model) + ". Revit counts "
                  + Count(added, "element") + " added, " + Count(changed, "element")
                  + " changed and " + Count(deleted, "element") + " deleted.";

            if (!string.IsNullOrEmpty(onScreen)) text += "\n\n" + onScreen;

            // A PUBLISH IS TOLD THE TRUTH FOR ITS OWN CASE (row 5b-1824). A save
            // the run asked Heron to make after this box has not happened yet,
            // so it is never called "done already"; anything else a publish
            // sends out - an export, a sync, another file's save - it sends
            // while it runs, before this box, and Discard cannot take that
            // back. SAVE_DOCUMENT writes nothing while it runs.
            if (sendsOut && !string.IsNullOrEmpty(waitsForKeep))
            {
                text += "\n\n" + waitsForKeep;
            }
            else if (sendsOut)
            {
                text += "\n\nWhat it sent out of the model - an exported file, a save, a sync - "
                      + "is done already, and Discard cannot take it back.";
            }

            text += "\n\nNothing is kept until you choose Keep. Discard, Esc or closing this "
                  + "window puts the model back as it was. You cannot move around the model "
                  + "while this is open: if this view does not show the change, Discard, open "
                  + "a view that does, and ask again.";
            return text;
        }

        /// <summary>
        /// What the run asked Heron to do once the box is answered - SAVE_DOCUMENT's
        /// save, made by the add-in AFTER the group (D-171): of the model Heron
        /// works in, or of another open document, whose window it may also close.
        /// The box is answered before any of it, so Keep makes it and Discard
        /// does not (D-171 point 5, row 5b-1824). Null when nothing waits.
        /// </summary>
        /// <param name="file">The file the save goes to, or whose window closes -
        /// spelt in full, as the run named it.</param>
        /// <param name="saves">Does Keep save it?</param>
        /// <param name="closes">Does Keep then close that document's window?</param>
        public static string WaitsForKeep(string file, bool saves, bool closes)
        {
            if (!saves && !closes) return null;
            var named = Named(file);
            if (!saves)
            {
                return "Keep keeps the change, then closes the window of " + named
                     + ", which has nothing unsaved. Discard - or Esc, or closing this box - "
                     + "closes nothing.";
            }
            return "NOTHING IS SAVED YET. Keep keeps the change, then saves " + named
                 + (closes ? " and closes its window" : "")
                 + ". A save cannot be undone. Discard - or Esc, or closing this box - saves "
                 + "nothing" + (closes ? " and closes nothing." : ".");
        }

        /// <summary>
        /// What the modeller is looking at, said rather than left to be
        /// guessed. A set above the cap says it was not drawn, and why - D-60:
        /// a preview that silently stopped highlighting would be a plausible
        /// zero drawn on the screen.
        /// </summary>
        /// <param name="added">Added elements that can be selected - not a type
        /// or a view. The cap is about these.</param>
        /// <param name="changed">Changed elements that can be selected.</param>
        /// <param name="inFront">Is the model the one in front? Nothing is
        /// selected or isolated in a model that is not.</param>
        /// <param name="addedShown">Were the added elements selected?</param>
        /// <param name="changedShown">Were the changed elements selected?</param>
        /// <param name="isolated">Was the selection also isolated in the active view?</param>
        /// <param name="zoomed">Was the active view zoomed to the selection?
        /// Said only when something is selected - with nothing selected there
        /// was nothing to zoom to.</param>
        public static string OnScreen(int added, int changed, bool inFront, bool addedShown,
                                      bool changedShown, bool isolated, bool zoomed)
        {
            if (!inFront)
            {
                return "This model is not the one in front, so nothing is selected or "
                     + "isolated on screen.";
            }

            if (added + changed == 0)
            {
                return "Nothing it added or changed can be shown on screen.";
            }

            var shown = "";
            if (addedShown && changedShown) shown = "The added and changed elements are";
            else if (addedShown) shown = "The added elements are";
            else if (changedShown) shown = "The changed elements are";

            var sentence = shown.Length == 0
                ? "Nothing is selected on screen."
                : shown + (isolated ? " selected and isolated in the active view."
                                    : " selected in the active view.");

            // WHY THE PICTURE MOVED, AND WHAT EACH ANSWER DOES TO IT. Keep
            // leaves the modeller looking at what they kept; every other way
            // out puts the camera back where they left it.
            if (zoomed && shown.Length > 0)
            {
                sentence += " The view is zoomed to them, with some room around. Keep leaves it "
                          + "there; Discard puts the view back where it was.";
            }

            if (added > HighlightCap)
                sentence += " " + TooMany(added, "added");
            if (changed > HighlightCap)
                sentence += " " + TooMany(changed, "changed");
            return sentence;
        }

        /// <summary>
        /// Kept without a question because Revit reported no change - said, so
        /// a question that did not appear is never read as one that was
        /// answered. If the run plainly did change something, this sentence is
        /// the sign that Revit's report did not reach Heron.
        /// </summary>
        public const string NothingToAskSentence =
            "Revit reported nothing added, changed or deleted in the model, so the modeller "
            + "was not asked.";

        /// <summary>The modeller pressed Discard - the reply's modellerAnswer.</summary>
        public const string AnswerDiscard = "discard";

        /// <summary>
        /// The box was closed with no link chosen - Esc, its X, or anything
        /// else that shut it - which discards.
        /// </summary>
        public const string AnswerClosed = "closed";

        /// <summary>
        /// The box could not be built or shown, so nobody was asked, and the
        /// change was rolled back - row 5b-1991.
        /// </summary>
        public const string AnswerNotShown = "not_shown";

        /// <summary>
        /// The verdict when a change was asked about and not kept: the
        /// modeller pressed Discard, the box was closed without an answer, or
        /// the box never appeared.
        ///
        /// ONLY A PRESSED DISCARD IS CALLED THE MODELLER'S CHOICE - row
        /// 5b-1991. On 2026-11-22 three of five changes sent back-to-back came
        /// back as "the modeller chose Discard" when the modeller had chosen
        /// Discard on none of them. A box closed with no link chosen, or one
        /// that could not be shown, is said as exactly that, so the chat asks
        /// rather than treats it as a decision.
        ///
        /// "NOTHING WAS KEPT" ONLY WHEN THE ROLLBACK HELD - Revit reported the
        /// group rolled back AND nothing the run added is still standing
        /// (RevitFragment.RollBackAndCheck) - for the reason WithVerdict gives:
        /// on 2026-09-09 a rollback did not hold while Heron said it had.
        /// Otherwise it says the model may still hold the change. And never
        /// "send it again with apply", which the plain rollback's verdict
        /// says: the modeller has just answered, or has to be asked.
        /// </summary>
        /// <param name="answer">AnswerDiscard, AnswerClosed or AnswerNotShown.
        /// Anything else is read as AnswerClosed - never as a pressed Discard.</param>
        public static string Discarded(string name, bool held, bool selectionRestored,
                                       string answer)
        {
            string how;
            string after;
            Ended(answer, out how, out after);

            if (!held)
            {
                return how + ", and the rollback could not be "
                     + "confirmed - Revit did not report the transaction group rolled back, or "
                     + "something the run added is still in the model - so "
                     + "THE MODEL MAY STILL HOLD what '" + Named(name) + "' did. Look at it in "
                     + "Revit before trusting anything here, and do not save until you have.";
            }

            return how + ", so NOTHING WAS KEPT: '" + Named(name)
                 + "' ran, Revit reported the transaction group rolled back, and there is no "
                 + "new undo entry. "
                 + (selectionRestored
                       ? "Their own selection was put back. "
                       : "Their own selection could not be put back. ")
                 + after;
        }

        /// <summary>
        /// The verdict when a change was asked about, not kept, and its rollback
        /// HELD - but the job did part of its work outside the transaction
        /// group: a Publish job's export or save, an Admin job's document
        /// opened, saved or closed, or what a job run with no transaction open
        /// did. `outside` names which, in RevitFragment's words ("a Publish
        /// job", "an Admin job", ...).
        ///
        /// NOT "NOTHING WAS KEPT" OF WORK A ROLLBACK CANNOT RETURN - FRAGMENT-
        /// ISSUES row 5b-1869, the owner's answer A on issue #1079
        /// (2026-11-26): say what row 5b-1594 says. Pressing Discard on an
        /// export rolls back what it changed in the model; the file it wrote is
        /// still written. So the reply says the rollback took back only the
        /// model's part, and that the outside part STILL STANDS. How the box
        /// ended is said exactly as Discarded says it (row 5b-1991), and a
        /// rollback that did not hold is Discarded's to say - it never reaches
        /// here.
        /// </summary>
        public static string DiscardedOutside(string name, string outside, bool selectionRestored,
                                              string answer)
        {
            string how;
            string after;
            Ended(answer, out how, out after);

            return how + ". A ROLLBACK CANNOT TAKE ALL OF THIS BACK: '" + Named(name)
                 + "' ran for real as " + Named(outside) + ", and Revit reported the "
                 + "transaction group rolled back, so what it changed inside the model was taken "
                 + "back and there is no new undo entry - but what it did outside the model - a "
                 + "file written, a document saved, opened or closed, a view or window changed - "
                 + "STILL STANDS, and no undo takes it back. "
                 + (selectionRestored
                       ? "Their own selection was put back. "
                       : "Their own selection could not be put back. ")
                 + after
                 + " Sent again, it would do the outside part a second time.";
        }

        /// <summary>
        /// How the box ended, in the words both Discard verdicts use, and what
        /// the chat does next. Only a pressed Discard is the modeller's choice
        /// (row 5b-1991); anything else is read as a box closed unanswered.
        /// </summary>
        private static void Ended(string answer, out string how, out string after)
        {
            if (answer == AnswerDiscard)
            {
                how = "The modeller chose Discard in Revit";
                after = "This was their decision, not a failure - send it again only if they ask.";
            }
            else if (answer == AnswerNotShown)
            {
                how = "The Keep or Discard box could not be shown in Revit, so the modeller was "
                    + "NOT asked and the change was not kept";
                after = "This was not the modeller's decision. Tell them the box did not appear, "
                      + "and send it again only if they ask.";
            }
            else
            {
                how = "The Keep or Discard box was closed without Keep or Discard being chosen "
                    + "(Esc, its close button, or something else shut it), which discards";
                after = "The modeller did not press Discard. Ask them whether they meant to "
                      + "discard it before sending it again.";
            }
        }

        /// <summary>
        /// D-121's refusal for a model that is not saved: the words of
        /// `ask_needs_saved_model`, which RevitFragment.AskRefusal returns
        /// before anything runs.
        ///
        /// IT NAMES WHEN THE FILE WAS WRITTEN - FRAGMENT-ISSUES row 5b-1999.
        /// On 2026-11-23 the owner pressed Ctrl+S, the file read "written
        /// 15:52", and this refusal still said "changes that are not saved";
        /// a second save let the run through. The refusal reads Revit's own
        /// Document.IsModified, and the code was traced: no Heron job between
        /// that save and this refusal opens a transaction or marks the model
        /// changed. So Revit marked the document changed after its save, and
        /// the modeller is told so, with the file's time beside it, so a
        /// second save reads as the fix rather than as Heron being wrong.
        ///
        /// `fileWritten` is the file's last-write time in local time, or null
        /// when there is no file to read (never saved, a cloud model, a file
        /// that cannot be read) - then the sentence says nothing about it
        /// rather than guess one.
        /// </summary>
        internal static string UnsavedRefusal(string title, bool neverSaved,
                                              DateTime? fileWritten, DateTime now)
        {
            var named = "\"" + Named(title) + "\"";
            string opening;
            if (neverSaved)
            {
                opening = named + " has never been saved";
            }
            else if (fileWritten.HasValue)
            {
                opening = named + " has changes that are not saved: Revit marked this document "
                        + "changed after its last save (file written "
                        + When(fileWritten.Value, now) + ")";
            }
            else
            {
                opening = named + " has changes that are not saved";
            }

            var text = opening
                + ", and a tool that has never been proved runs only on a saved model - so "
                + "if it froze Revit, reopening the model would lose nothing. Nothing was "
                + "run. Save the model, then ask again - or turn \"Save before unproven tools\" "
                + "off in Heron's Settings to stop this check until Revit restarts.";

            if (!neverSaved && fileWritten.HasValue)
            {
                text += " If you saved it just now and changed nothing since, Revit marked it "
                      + "changed again by itself - save it once more and ask again.";
            }
            return text;
        }

        /// <summary>
        /// D-247's one sentence, said in front of the verdict when an unproven
        /// tool ran on a model with unsaved work because the owner turned
        /// "Save before unproven tools" off in Heron's Settings. It names the
        /// cost D-121 guarded against, so the switch never reads as free.
        /// </summary>
        internal static string UnsavedRunNote(string title, bool neverSaved)
        {
            var named = "\"" + Named(title) + "\"";
            return (neverSaved ? named + " has never been saved" : named + " had unsaved changes")
                 + " when this unproven tool ran - \"Save before unproven tools\" is off in "
                 + "Heron's Settings. If a tool ever freezes Revit, work since the last save is lost.";
        }

        /// <summary>
        /// "15:52, 2 min ago" - the clock time a modeller compares with the
        /// file in Explorer, and how long ago. Another day's write carries its
        /// date. A time ahead of now (a clock moved) gives the time alone.
        /// </summary>
        internal static string When(DateTime written, DateTime now)
        {
            var clock = written.Date == now.Date
                ? written.ToString("HH:mm", CultureInfo.InvariantCulture)
                : written.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

            var ago = now - written;
            if (ago < TimeSpan.Zero) return clock;
            if (ago.TotalMinutes < 1) return clock + ", less than a minute ago";
            if (ago.TotalHours < 1)
                return clock + ", " + ((int)ago.TotalMinutes).ToString(CultureInfo.InvariantCulture)
                     + " min ago";
            if (ago.TotalDays < 1)
                return clock + ", " + ((int)ago.TotalHours).ToString(CultureInfo.InvariantCulture)
                     + " h ago";
            return clock;
        }

        private static string TooMany(int count, string which)
        {
            return count.ToString("N0", CultureInfo.InvariantCulture) + " " + which
                 + " elements are too many to highlight (more than "
                 + HighlightCap.ToString(CultureInfo.InvariantCulture)
                 + "), so they are not selected.";
        }

        private static string Count(int count, string noun)
        {
            if (count == 0) return "no " + noun + "s";
            return count.ToString("N0", CultureInfo.InvariantCulture) + " "
                 + noun + (count == 1 ? "" : "s");
        }

        private static string Named(string text)
        {
            return string.IsNullOrEmpty(text) ? "(unnamed)" : text;
        }
    }
}
