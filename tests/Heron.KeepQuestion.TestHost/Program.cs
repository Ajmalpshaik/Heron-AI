// Heron-Agent:  none
// Heron-Step:   7
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  test
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using System.Linq;
using Heron.Revit.Addin;

namespace Heron.KeepQuestion.TestHost
{
    /// <summary>
    /// The words of Revit's Keep or Discard box, and D-60's cap - D-126 -
    /// checked without Revit.
    ///
    /// ONE BOX, TWO DOORS: a DRAFT's one run (D-119) and a keep from a chat
    /// (D-126). Two things can be wrong here with no Revit anywhere near, and
    /// each would cost a modeller something real:
    ///
    ///   * D-60'S CAP. Above 500 in one set, nothing of that set is drawn and
    ///     the box says why - each set on its own.
    ///   * THE WORDS. What ran, what Revit counted, what is on screen, that
    ///     nothing is kept until Keep, and - for a DRAFT - that it has never
    ///     been proved and whether the view was redrawn. And the chat's
    ///     sentence for a Discard says NOTHING WAS KEPT only when Revit
    ///     reported the rollback.
    ///
    /// WHICH RESULT KEEPS IS NOT HERE. It is RevitFragment.AskTheModeller's -
    /// only the Keep link - read there as text by tests/test_try_once.py and
    /// tests/test_keep_question.py.
    /// </summary>
    internal static class Program
    {
        private static int _checks;
        private static readonly List<string> Failures = new List<string>();

        private static void Check(bool condition, string what)
        {
            _checks++;
            Console.WriteLine((condition ? "  ok    " : "  FAIL  ") + what);
            if (!condition) Failures.Add(what);
        }

        /// <summary>
        /// Row 5b-2376: the chat was told NOTHING IS DELETED while a delete the
        /// modeller had said yes to was still being kept.
        /// </summary>
        private static void WhatACallerIsTold()
        {
            Console.WriteLine("0. what a caller that stops waiting is told (row 5b-2376)");
            var wait = new HeronPersonWait();
            Check(wait.Now == HeronPersonWait.Reply.StillRunning, "a job nobody was asked about is still running");

            wait.DeleteBoxUp();
            Check(wait.Now == HeronPersonWait.Reply.DeleteBox, "the delete box is up");
            wait.Answered(true);
            Check(wait.Now == HeronPersonWait.Reply.DeleteAnswered,
                  "Delete pressed in time: a yes being carried out - the box is no longer open");
            wait.KeepBoxUp();
            Check(wait.Now == HeronPersonWait.Reply.KeepBox,
                  "and a Keep or Discard box after that Delete is the box that is open");
            wait.Answered(true);
            Check(wait.Now == HeronPersonWait.Reply.KeepAnswered, "Keep pressed: that yes is being carried out");

            foreach (var up in new Action<HeronPersonWait>[]
                     { w => w.DeleteBoxUp(), w => w.CloseBoxUp(), w => w.KeepBoxUp() })
            {
                var no = new HeronPersonWait();
                up(no);
                no.Answered(false);
                Check(no.Now == HeronPersonWait.Reply.StillRunning,
                      "a box answered no, too late or not at all leaves a job that is still running");
            }

            var close = new HeronPersonWait();
            close.CloseBoxUp();
            Check(close.Now == HeronPersonWait.Reply.CloseBox, "the close box is up");
            close.Answered(true);
            Check(close.Now == HeronPersonWait.Reply.CloseAnswered,
                  "Close without saving pressed in time: a yes being carried out");

            var click = new HeronPersonWait();
            click.ClickAwaited();
            Check(click.Now == HeronPersonWait.Reply.Click, "Revit's pick is waited for");
            click.KeepBoxUp();
            Check(click.Now == HeronPersonWait.Reply.KeepBox, "and a box after it is what is open");
            var none = new HeronPersonWait();
            none.Answered(true);
            Check(none.Now == HeronPersonWait.Reply.StillRunning, "a yes with no box up is no box's yes");

            foreach (HeronPersonWait.Reply reply in Enum.GetValues(typeof(HeronPersonWait.Reply)))
            {
                var said = HeronPersonWait.Words(reply, "60");
                if (reply == HeronPersonWait.Reply.Click || reply == HeronPersonWait.Reply.KeepBox)
                {
                    Check(said == null, reply + ": its words are the dispatcher's");
                    continue;
                }
                Check(!string.IsNullOrEmpty(said), reply + ": has words");
                Check((said.IndexOf("NOTHING IS DELETED", StringComparison.OrdinalIgnoreCase) >= 0)
                          == (reply == HeronPersonWait.Reply.DeleteBox),
                      reply + ": nothing is deleted is said of an open delete box and of nothing else");
                Check((said.IndexOf("NOTHING IS CLOSED", StringComparison.OrdinalIgnoreCase) >= 0)
                          == (reply == HeronPersonWait.Reply.CloseBox),
                      reply + ": nothing is closed is said of an open close box and of nothing else");
                var yes = reply == HeronPersonWait.Reply.DeleteAnswered
                       || reply == HeronPersonWait.Reply.CloseAnswered
                       || reply == HeronPersonWait.Reply.KeepAnswered;
                Check(said.Contains("NOT KNOWN YET whether") == yes,
                      reply + ": a yes being carried out says how it ended is not known - never that it is done");
                if (yes || reply == HeronPersonWait.Reply.StillRunning)
                    Check(said.IndexOf("do not repeat the request", StringComparison.OrdinalIgnoreCase) >= 0
                              && !said.Contains("ask again"),
                          reply + ": it is not to be asked again");
            }
            Check(HeronPersonWait.Words(HeronPersonWait.Reply.StillRunning, "60")
                      == "Revit started the request but has not finished within 60 seconds. "
                       + "It is still working; do not repeat the request.",
                  "a job with no box says what it always said");
            Console.WriteLine();
        }

        /// <summary>
        /// Two waits that were over and still told as open. A pick that has
        /// ended is not a click waited for; and a change sent while a press is
        /// being carried out was told that Revit is showing a box. Asked by
        /// REFLECTION, so this host builds on the code as it stood and each
        /// check there FAILS rather than the build crashing (heron-ship 2a).
        /// </summary>
        private static void WhatASecondChangeIsTold()
        {
            Console.WriteLine("0b. a pick that is over, and what a second change is told");
            var flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance
                      | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
            var over = typeof(HeronPersonWait).GetMethod("ClickOver", flags);
            Check(over != null, "HeronPersonWait can be told that the pick is over");
            if (over != null)
            {
                var click = new HeronPersonWait();
                click.ClickAwaited();
                over.Invoke(click, null);
                Check(click.Now == HeronPersonWait.Reply.StillRunning,
                      "once the pick is over, the job is one that is still running");
                Check((HeronPersonWait.Words(click.Now, "60") ?? "").StartsWith("Revit started the request but has not finished"),
                      "and a caller that stops waiting is told so in the ordinary words");
                foreach (var up in new Action<HeronPersonWait>[]
                         { w => w.DeleteBoxUp(), w => w.CloseBoxUp(), w => w.KeepBoxUp(),
                           w => { w.KeepBoxUp(); w.Answered(true); } })
                {
                    var other = new HeronPersonWait();
                    up(other);
                    var was = other.Now;
                    over.Invoke(other, null);
                    Check(other.Now == was, was + ": the end of a pick closes no box and undoes no yes");
                }
            }

            var busy = typeof(HeronPersonWait).GetMethod("Busy", flags);
            Check(busy != null, "HeronPersonWait has the words for a change sent meanwhile");
            if (busy != null)
            {
                foreach (HeronPersonWait.Reply reply in Enum.GetValues(typeof(HeronPersonWait.Reply)))
                {
                    var said = (string)busy.Invoke(null, new object[] { reply }) ?? "";
                    var open = reply == HeronPersonWait.Reply.Click || reply == HeronPersonWait.Reply.KeepBox
                            || reply == HeronPersonWait.Reply.DeleteBox || reply == HeronPersonWait.Reply.CloseBox;
                    Check(said.Contains("NOT sent") && said.Contains("nothing of it ran"),
                          reply + ": the second change is said not to have been sent");
                    Check(said.Contains("showing you a box") == open && said.Contains("Answer that box") == open,
                          reply + ": a box is named, and to be answered, only while one is open");
                    var press = reply == HeronPersonWait.Reply.DeleteAnswered ? "Delete"
                              : reply == HeronPersonWait.Reply.CloseAnswered ? "Close without saving"
                              : reply == HeronPersonWait.Reply.KeepAnswered ? "Keep" : null;
                    Check(said.Contains("still carrying out your last answer") == (press != null)
                              && (press == null || said.Contains("(" + press + ")")),
                          reply + ": a yes being carried out is said as that, by the press it was");
                }
            }
            Console.WriteLine();
        }

        private static int Main()
        {
            WhatACallerIsTold();
            WhatASecondChangeIsTold();
            Console.WriteLine("1. one box, two doors");
            Check(HeronKeepQuestion.Title.Length > 0, "it has a title");
            Check(HeronKeepQuestion.Headline("CREATE_LEVEL", false) == "Keep what Heron just did?",
                  "a keep from a chat asks plainly");
            // "HAS NEVER BEEN PROVED" UNTIL 2026-12-22 (row 5b-2302): a try is
            // asked whatever the tool's status (D-249), so a PROVEN one was
            // called unproven. The whole line is pinned, so neither can return.
            Check(HeronKeepQuestion.Headline("NEW_TOOL", true)
                      == "'NEW_TOOL' is being tried once. Keep what it did?",
                  "a tool being tried once says so - the reason it is asked at all - and never "
                  + "that it was never proved");
            Check(HeronKeepQuestion.KeepLink == "Keep it" && HeronKeepQuestion.DiscardLink == "Discard it",
                  "the two links say Keep it and Discard it");
            Check(HeronKeepQuestion.KeepNote("CREATE_LEVEL").Contains("\"Heron: CREATE_LEVEL\""),
                  "Keep names the undo entry it will make, as Revit will list it");
            Check(HeronKeepQuestion.DiscardNote.Contains("Nothing is kept"),
                  "Discard says nothing is kept");

            Console.WriteLine();
            Console.WriteLine("2. D-60's cap of 500, each set on its own");
            Check(HeronKeepQuestion.HighlightCap == 500, "the cap is D-60's 500");
            Check(!HeronKeepQuestion.Highlights(0), "an empty set draws nothing");
            Check(HeronKeepQuestion.Highlights(1), "one is drawn");
            Check(HeronKeepQuestion.Highlights(500), "500 is drawn - the cap is inclusive");
            Check(!HeronKeepQuestion.Highlights(501), "501 is not");
            Check(!HeronKeepQuestion.Highlights(-3), "a count below zero draws nothing");

            var perSet = HeronKeepQuestion.OnScreen(4, 4120, true, true, false, true, false);
            Check(perSet.Contains("The added elements are selected and isolated"),
                  "4 added are still shown when 4,120 changed are too many");
            Check(perSet.Contains("4,120 changed elements are too many to highlight (more than 500)"),
                  "and the set left out says how many and why");
            Check(!perSet.Contains("added elements are too many"),
                  "and the set that fits is not called too many");

            var both = HeronKeepQuestion.OnScreen(900, 700, true, false, false, false, false);
            Check(both.Contains("Nothing is selected on screen.")
                  && both.Contains("900 added") && both.Contains("700 changed"),
                  "two sets over the cap: nothing drawn, and both are named");

            Console.WriteLine();
            Console.WriteLine("3. whether a keep from a chat is asked at all");
            Check(!HeronKeepQuestion.Asks(0, 0, 0),
                  "Revit counted nothing - nothing to keep or discard, so no question");
            Check(HeronKeepQuestion.Asks(1, 0, 0) && HeronKeepQuestion.Asks(0, 1, 0)
                  && HeronKeepQuestion.Asks(0, 0, 1),
                  "an add, a change or a delete each asks");
            Check(HeronKeepQuestion.NothingToAskSentence.Contains("not asked"),
                  "and a run kept without the question says it was not asked");

            Console.WriteLine();
            Console.WriteLine("4. the box's words");
            var said = HeronKeepQuestion.Content("CREATE_LEVEL", "Project1", 1, 2, 0,
                HeronKeepQuestion.OnScreen(1, 2, true, true, true, true, false), false, false, true, null);
            Check(said.Contains("'CREATE_LEVEL' ran in Project1"), "it names what ran, and where");
            Check(said.Contains("1 element added, 2 elements changed and no elements deleted"),
                  "it gives Revit's counts, singular and plural right");
            Check(said.Contains("The added and changed elements are selected and isolated in the active view."),
                  "it says what is on screen");
            Check(said.Contains("Nothing is kept until you choose Keep")
                  && said.Contains("Discard, Esc or closing this window puts the model back"),
                  "and that nothing is kept until Keep - Esc and the close button included");
            Check(said.Contains("You cannot move around the model while this is open"),
                  "and that the box is modal, so a view that does not show the change means Discard");
            Check(!said.Contains("Discard cannot take it back") && !said.Contains("REDRAW")
                  && !said.Contains("ran it once"),
                  "a keep from a chat warns about neither an export nor a DRAFT's redraw");

            var tried = HeronKeepQuestion.Content("NEW_TOOL", "Project1", 1, 0, 0,
                HeronKeepQuestion.OnScreen(1, 0, true, true, false, true, false), false, true, true, null);
            Check(tried.StartsWith("Heron ran it once, for real, on this model, and the view now shows the result."),
                  "a DRAFT's one run says it ran once, for real, and the view shows the result");
            var unseen = HeronKeepQuestion.Content("NEW_TOOL", "Project1", 1, 0, 0,
                HeronKeepQuestion.OnScreen(1, 0, true, true, false, true, false), false, true, false, null);
            Check(unseen.Contains("COULD NOT REDRAW THE VIEW") && unseen.Contains("Discard unless you can see it"),
                  "and when the view could not be redrawn it says so, rather than invite a Keep on an old picture");

            var publish = HeronKeepQuestion.Content("EXPORT_VIEWS_TO_DWG", "Project1", 0, 1, 0,
                HeronKeepQuestion.OnScreen(0, 1, true, false, true, false, false), true, false, true,
                null);
            Check(publish.Contains("is done already, and Discard cannot take it back"),
                  "a publish that asked Heron to save nothing after the box says what it sent "
                  + "out - an export, a save, a sync made while it ran - is not undone by Discard");
            Check(publish.Contains("The changed elements are selected in the active view."),
                  "selected and not isolated is said as just selected");

            // ROW 5b-1824: A SAVE THAT WAITS FOR KEEP IS NOT "DONE ALREADY".
            // SAVE_DOCUMENT asks the add-in to save after the group - the
            // model Heron works in, or another open document and its window -
            // and the box is answered before that save (D-171 point 5).
            var hub = @"C:\work\HeronNest_Hub.rfa";
            var saveAndClose = HeronKeepQuestion.WaitsForKeep(hub, true, true);
            var waiting = HeronKeepQuestion.Content("SAVE_DOCUMENT", "HeronNest_Car", 1, 0, 0,
                HeronKeepQuestion.OnScreen(1, 0, true, true, false, true, false), true, false, true,
                saveAndClose);
            Check(!waiting.Contains("done already") && !waiting.Contains("cannot take it back"),
                  "a publish whose save waits for Keep never says its save is done already");
            Check(waiting.Contains("NOTHING IS SAVED YET")
                  && waiting.Contains("Keep keeps the change, then saves " + hub
                                      + " and closes its window"),
                  "it says nothing is saved yet, and that Keep saves that file and closes its window");
            Check(waiting.Contains("A save cannot be undone") && waiting.Contains("saves nothing"),
                  "and that a save cannot be undone, and Discard saves nothing");
            Check(waiting.Contains("Nothing is kept until you choose Keep"),
                  "and the box's own last paragraph is still there");

            var own = HeronKeepQuestion.WaitsForKeep(@"C:\jobs\Project1.rvt", true, false);
            Check(own != null && own.Contains("then saves C:\\jobs\\Project1.rvt")
                  && !own.Contains("window"),
                  "the model Heron works in: Keep saves its file, and no window is named");
            var closeOnly = HeronKeepQuestion.WaitsForKeep(hub, false, true);
            Check(closeOnly != null && closeOnly.Contains("then closes the window of " + hub)
                  && !closeOnly.Contains("saves " + hub) && closeOnly.Contains("closes nothing"),
                  "a document with nothing unsaved: Keep closes its window, saving nothing, and "
                  + "Discard closes nothing");
            Check(HeronKeepQuestion.WaitsForKeep(hub, false, false) == null,
                  "nothing waits for Keep - nothing is said, and the box says what a publish "
                  + "sent out");
            var chatKeep = HeronKeepQuestion.Content("CREATE_LEVEL", "Project1", 1, 0, 0,
                HeronKeepQuestion.OnScreen(1, 0, true, true, false, true, false), false, false, true,
                saveAndClose);
            Check(!chatKeep.Contains("NOTHING IS SAVED YET") && !chatKeep.Contains("done already"),
                  "a keep that is not a publish says nothing about a save - only a publish saves");
            Check(HeronKeepQuestion.Content("SAVE_DOCUMENT", null, 0, 0, 0, null, true, false, true,
                      HeronKeepQuestion.WaitsForKeep(null, true, false)).Contains("saves (unnamed)"),
                  "a save with no file name still reads as a sentence");

            var behind = HeronKeepQuestion.OnScreen(3, 0, false, false, false, false, false);
            Check(behind.Contains("not the one in front"),
                  "a model that is not in front is not drawn on, and the box says so");
            Check(HeronKeepQuestion.OnScreen(0, 0, true, false, false, false, false)
                      .Contains("Nothing it added or changed can be shown"),
                  "a run that only made views or types says nothing can be shown");
            Check(HeronKeepQuestion.Content(null, null, 0, 0, 1, null, false, false, true, null)
                      .Contains("'(unnamed)' ran in (unnamed)"),
                  "no name and no model still reads as a sentence");

            foreach (var text in new[] { said, tried, publish, waiting, own ?? "", closeOnly ?? "",
                                          behind, HeronKeepQuestion.DiscardNote })
            {
                Check(!text.Contains("Exception") && !text.Contains("TransactionGroup")
                      && !text.Contains("TaskDialog") && !text.Contains("null"),
                      "no developer word reaches the modeller: \"" + Short(text) + "\"");
            }

            Console.WriteLine();
            Console.WriteLine("5. what the chat is told after a Discard");
            var gone = HeronKeepQuestion.Discarded("CREATE_LEVEL", true, true,
                                                   HeronKeepQuestion.AnswerDiscard);
            Check(gone.Contains("NOTHING WAS KEPT") && gone.Contains("no new undo entry"),
                  "a Discard Revit rolled back says nothing was kept and no undo entry was made");
            Check(gone.Contains("selection was put back"), "and that their selection is back");
            Check(gone.Contains("not a failure") && gone.Contains("only if they ask")
                  && !gone.Contains("with apply"),
                  "and that it is their decision, never to be sent again on its own (Article 25)");
            Check(HeronKeepQuestion.Discarded("CREATE_LEVEL", true, false,
                                              HeronKeepQuestion.AnswerDiscard)
                      .Contains("could not be put back"),
                  "a selection that could not be restored is said, not hidden");

            var unsure = HeronKeepQuestion.Discarded("CREATE_LEVEL", false, true,
                                                     HeronKeepQuestion.AnswerDiscard);
            Check(unsure.Contains("MAY STILL HOLD") && !unsure.Contains("NOTHING WAS KEPT"),
                  "a Discard Revit did not report rolled back never claims nothing was kept");

            // ROW 5b-1991: ONLY A PRESSED DISCARD IS THE MODELLER'S CHOICE.
            Check(gone.Contains("The modeller chose Discard"),
                  "a pressed Discard is called the modeller's choice");
            foreach (var other in new[] { HeronKeepQuestion.AnswerClosed,
                                          HeronKeepQuestion.AnswerNotShown, null, "" })
            {
                foreach (var held in new[] { true, false })
                {
                    var told = HeronKeepQuestion.Discarded("CREATE_LEVEL", held, true, other);
                    Check(!told.Contains("chose Discard") && !told.Contains("their decision, not"),
                          "a box ended by '" + (other ?? "null") + "' (held " + held + ") is never "
                          + "called the modeller's Discard - row 5b-1991");
                    Check(held ? told.Contains("NOTHING WAS KEPT") && !told.Contains("MAY STILL HOLD")
                               : told.Contains("MAY STILL HOLD") && !told.Contains("NOTHING WAS KEPT"),
                          "and it says whether the rollback held, as a Discard does");
                }
            }
            var closed = HeronKeepQuestion.Discarded("CREATE_LEVEL", true, true,
                                                     HeronKeepQuestion.AnswerClosed);
            Check(closed.Contains("closed without Keep or Discard being chosen")
                  && closed.Contains("did not press Discard") && closed.Contains("Ask them"),
                  "a box closed with no link chosen says so, and the chat asks before sending again");
            var notShown = HeronKeepQuestion.Discarded("CREATE_LEVEL", true, true,
                                                       HeronKeepQuestion.AnswerNotShown);
            Check(notShown.Contains("could not be shown") && notShown.Contains("NOT asked")
                  && notShown.Contains("not the modeller's decision"),
                  "a box that never appeared says nobody was asked");
            Check(HeronKeepQuestion.AnswerDiscard == "discard"
                  && HeronKeepQuestion.AnswerClosed == "closed"
                  && HeronKeepQuestion.AnswerNotShown == "not_shown",
                  "the answer words are the ones the reply and the Python side read");

            // ROW 5b-1869, the owner's answer A on issue #1079 (2026-11-26): a
            // Discard of a job that did part of its work outside the group - an
            // export written, a document opened - is never "NOTHING WAS KEPT".
            Console.WriteLine();
            Console.WriteLine("5b. a Discard of a Publish, Admin or no-transaction job - row 5b-1869");
            var export = HeronKeepQuestion.DiscardedOutside("EXPORT_FAMILIES", "a Publish job",
                                                            true, HeronKeepQuestion.AnswerDiscard);
            Check(!export.Contains("NOTHING WAS KEPT"),
                  "a Discard on an export never says NOTHING WAS KEPT - the file is still written");
            Check(export.Contains("A ROLLBACK CANNOT TAKE ALL OF THIS BACK")
                  && export.Contains("as a Publish job") && export.Contains("STILL STANDS")
                  && export.Contains("no undo takes it back"),
                  "it says a rollback cannot take it all back, names the job, and that its "
                  + "outside work still stands - row 5b-1594's words");
            Check(export.Contains("taken back") && export.Contains("no new undo entry"),
                  "and that the model's part was taken back with no new undo entry");
            Check(export.StartsWith("The modeller chose Discard in Revit")
                  && export.Contains("their decision, not a failure")
                  && export.Contains("only if they ask")
                  && export.Contains("outside part a second time") && !export.Contains("with apply"),
                  "a pressed Discard is still their choice, never sent again unasked - and a "
                  + "second run would do the outside part again");
            Check(export.Contains("selection was put back")
                  && HeronKeepQuestion.DiscardedOutside("OPEN_VIEW", "an Admin job", false,
                                                        HeronKeepQuestion.AnswerDiscard)
                         .Contains("could not be put back"),
                  "and whether their selection is back, as every Discard says");
            foreach (var other in new[] { HeronKeepQuestion.AnswerClosed,
                                          HeronKeepQuestion.AnswerNotShown, null })
            {
                var told = HeronKeepQuestion.DiscardedOutside("OPEN_VIEW", "an Admin job", true, other);
                Check(!told.Contains("chose Discard") && !told.Contains("NOTHING WAS KEPT")
                      && told.Contains("STILL STANDS"),
                      "a box ended by '" + (other ?? "null") + "' is never called the modeller's "
                      + "Discard, and its outside work still stands - rows 5b-1991, 5b-1869");
            }
            // THE NEGATIVE CASE: a Discard of an ordinary model change still
            // says NOTHING WAS KEPT - the new words are only for outside work.
            Check(gone.Contains("NOTHING WAS KEPT") && !gone.Contains("STILL STANDS")
                  && !gone.Contains("CANNOT TAKE"),
                  "a Discard of an ordinary change still says NOTHING WAS KEPT, and nothing "
                  + "about outside work");

            Console.WriteLine();
            Console.WriteLine("6. the view zoomed to the change - the owner's ask, 2026-10-18");
            var zoomed = HeronKeepQuestion.OnScreen(1, 2, true, true, true, true, true);
            Check(zoomed.Contains("The view is zoomed to them, with some room around."),
                  "a zoomed view says so, so the modeller knows why the picture moved");
            Check(zoomed.Contains("Keep leaves it there; Discard puts the view back where it was."),
                  "and what each answer does to the view: Keep stays, Discard puts it back");
            Check(HeronKeepQuestion.Content("CREATE_LEVEL", "Project1", 1, 2, 0, zoomed, false, false, true, null)
                      .Contains("zoomed to them"),
                  "and the box's body carries it");
            Check(!HeronKeepQuestion.OnScreen(1, 2, true, true, true, true, false).Contains("zoom"),
                  "a view that was not zoomed never claims it was");
            Check(!HeronKeepQuestion.OnScreen(900, 700, true, false, false, false, true).Contains("zoom"),
                  "nothing selected is never called zoomed to - there is nothing to be zoomed to");
            Check(!HeronKeepQuestion.OnScreen(3, 0, false, false, false, false, true).Contains("zoom"),
                  "nor is a model that is not in front");
            Check(HeronKeepQuestion.OnScreen(1, 0, true, true, false, false, true)
                      .StartsWith("The added elements are selected in the active view. The view is zoomed"),
                  "selected but not isolated can still be zoomed to, and says both");

            const double feet = 304.8;
            Check(Math.Abs(HeronKeepQuestion.ZoomMarginFeet(0, 0, 0) - 1000 / feet) < 1e-9,
                  "a point-sized change still gets 1000 mm of room - a rectangle Revit can centre on");
            Check(Math.Abs(HeronKeepQuestion.ZoomMarginFeet(20000 / feet, 3000 / feet, 500 / feet)
                           - 5000 / feet) < 1e-9,
                  "a 20 m run gets a quarter of its larger side - 5000 mm - round it");
            Check(Math.Abs(HeronKeepQuestion.ZoomMarginFeet(2000 / feet, 1000 / feet, 0) - 1000 / feet) < 1e-9,
                  "a quarter below 1000 mm is lifted to the 1000 mm minimum");
            Check(Math.Abs(HeronKeepQuestion.ZoomMarginFeet(1000 / feet, 12000 / feet, 0) - 3000 / feet) < 1e-9,
                  "the larger side decides, whichever side it is");
            Check(Math.Abs(HeronKeepQuestion.ZoomMarginFeet(double.NaN, -4, double.PositiveInfinity)
                           - 1000 / feet) < 1e-9,
                  "a size that is not a size gives the minimum, never NaN or infinity");

            Grant();
            DeleteBox();

            Console.WriteLine();
            if (Failures.Count > 0)
            {
                Console.WriteLine("FAILED - " + Failures.Count + " of " + _checks);
                return 1;
            }
            Console.WriteLine("PASSED - " + _checks + " checks. One box for both doors, the cap holds per");
            Console.WriteLine("set, and every sentence says what happened and what comes next.");
            return 0;
        }

        /// <summary>
        /// D-138: one Keep per job - the owner's "OK, OK, OK, OK", 2026-10-18.
        /// Every rule of the grant with the clock in the test's hand: who holds
        /// it, on which model, for how long, what it never covers, and what
        /// ends it. A fresh HeronKeepGrant each time, never Session.
        /// </summary>
        private static void Grant()
        {
            var t0 = new DateTime(2026, 10, 18, 9, 0, 0, DateTimeKind.Utc);
            var local = new DateTime(2026, 10, 18, 12, 5, 0, DateTimeKind.Local);
            const string chat = "a1b2c3d4e5f6";
            const string model = "guid|C:\\Jobs\\Tower.rvt|Tower";
            string at;

            Console.WriteLine();
            Console.WriteLine("7. one Keep per job (D-138): given only by the third link, and held by one chat on one model");
            var none = new HeronKeepGrant();
            Check(none.Decide(chat, model, false, t0, out at) == HeronKeepGrant.NoGrant && at == null,
                  "with nothing granted, every change is asked, as D-126 always did");
            Check(!none.Active(t0) && none.GrantedAt == null, "and nothing is shown as held");

            var g = new HeronKeepGrant();
            Check(!g.Give("", model, t0, local) && !g.Active(t0),
                  "a request with no chat id is given nothing - the next chat could not be told apart");
            Check(!g.Give(chat, "", t0, local) && !g.Active(t0),
                  "nor a model with no key");
            Check(!HeronKeepGrant.CanHold(null, model) && !HeronKeepGrant.CanHold(chat, null)
                  && HeronKeepGrant.CanHold(chat, model),
                  "so the third link is offered only when the chat and the model can be named");

            // D-141: an older client sends no conversation, and its request
            // is a chat of one request - nothing to hold a grant for.
            var oneRequest = HeronConversation.ChatOf(null);
            Check(!HeronKeepGrant.CanHold(oneRequest, model)
                  && !HeronKeepGrant.CanHold(HeronConversation.ChatOf(""), model),
                  "a request with no conversation is a chat of one request, and the third link "
                  + "is not offered to it (D-141)");
            Check(!g.Give(oneRequest, model, t0, local) && !g.Active(t0),
                  "and it is given nothing even if asked");
            Check(g.Give(chat, model, t0, local) && g.Active(t0), "given, it is held");
            Check(g.GrantedAt == "12:05", "and the time it was given is the PC's own HH:MM - 12:05");

            Check(g.Decide(chat, model, false, t0.AddMinutes(2), out at) == HeronKeepGrant.Covered
                  && at == "12:05",
                  "the same chat's next change to the same model is kept with no box, under the 12:05 grant");
            Check(g.Decide(chat, model, false, t0.AddMinutes(11), out at) == HeronKeepGrant.Covered,
                  "each change kept under it restarts the ten minutes - 9 after the last one, still covered");
            Check(g.Decide(chat, model, false, t0.AddMinutes(21), out at) == HeronKeepGrant.Covered,
                  "exactly ten minutes after the last change is still inside");

            Console.WriteLine();
            Console.WriteLine("8. still asked every time, grant or not: a publish and a DRAFT's one run");
            Check(g.Decide(chat, model, true, t0.AddMinutes(22), out at) == HeronKeepGrant.AlwaysAsked,
                  "a publish or a DRAFT's one run from the same chat is asked");
            Check(g.Active(t0.AddMinutes(22)) && g.Decide(chat, model, false, t0.AddMinutes(23), out at)
                      == HeronKeepGrant.Covered,
                  "and the grant stands for the change after it");
            var publish = HeronKeepGrant.WhyAskedAgain(HeronKeepGrant.AlwaysAsked, "12:05", true);
            Check(publish.Contains("12:05") && publish.Contains("an export, a save or a sync is always asked"),
                  "the box says why it is up for a publish, naming the grant's time");
            Check(HeronKeepGrant.WhyAskedAgain(HeronKeepGrant.AlwaysAsked, "12:05", false)
                      .Contains("a tool being tried once is always asked"),
                  "and for a tool being tried once");
            Check(HeronKeepGrant.WhyAskedAgain(HeronKeepGrant.NoGrant, null, false) == null
                  && HeronKeepGrant.WhyAskedAgain(HeronKeepGrant.Covered, "12:05", false) == null,
                  "with no grant in play the box says nothing about one");

            Console.WriteLine();
            Console.WriteLine("9. what ends it - and then the next change is asked");
            var idle = new HeronKeepGrant();
            idle.Give(chat, model, t0, local);
            Check(idle.Active(t0.AddMinutes(10)) && !idle.Active(t0.AddMinutes(10).AddSeconds(1)),
                  "ten minutes with no change and it is no longer shown as held");
            Check(idle.Decide(chat, model, false, t0.AddMinutes(10).AddSeconds(1), out at)
                      == HeronKeepGrant.EndedIdle && at == "12:05",
                  "the next change after that ends it, naming the grant it ended");
            Check(idle.Decide(chat, model, false, t0.AddMinutes(11), out at) == HeronKeepGrant.NoGrant,
                  "and every change after is asked again");
            Check(HeronKeepGrant.WhyAskedAgain(HeronKeepGrant.EndedIdle, "12:05", false)
                      .Contains("10 minutes passed with no change"),
                  "the box says it ended because ten minutes passed");

            var other = new HeronKeepGrant();
            other.Give(chat, model, t0, local);
            Check(other.Decide("ffffffffffff", model, false, t0.AddMinutes(1), out at)
                      == HeronKeepGrant.EndedOtherChat,
                  "another chat is asked - and its asking ends the grant");
            Check(other.Decide(chat, model, false, t0.AddMinutes(2), out at) == HeronKeepGrant.NoGrant,
                  "so the first chat is asked again too");

            var moved = new HeronKeepGrant();
            moved.Give(chat, model, t0, local);
            Check(moved.Decide(chat, "guid|C:\\Jobs\\Podium.rvt|Podium", false, t0.AddMinutes(1), out at)
                      == HeronKeepGrant.EndedOtherModel,
                  "the same chat on another model is asked, and that ends the grant");
            Check(moved.Decide(chat, model, true, t0.AddMinutes(2), out at) == HeronKeepGrant.NoGrant,
                  "and a publish after that is asked as it always was");

            var back = new HeronKeepGrant();
            back.Give(chat, model, t0, local);
            Check(back.Decide(chat, model, false, t0.AddMinutes(-1), out at) == HeronKeepGrant.EndedIdle,
                  "a PC clock put back ends it - a clock nobody can trust is answered by asking");

            var off = new HeronKeepGrant();
            off.Give(chat, model, t0, local);
            Check(off.HeldFor(model) && !off.HeldFor("guid|C:\\Jobs\\Podium.rvt|Podium") && !off.HeldFor(null),
                  "a closing model is matched by its own key, and only its own");
            Check(off.End() == "12:05" && !off.Active(t0) && off.GrantedAt == null,
                  "End - the switch turned off, its model closed - ends it and says which grant it was");
            Check(off.End() == null, "and ending nothing says so, so nothing is logged twice");
            Check(off.Decide(chat, model, false, t0.AddMinutes(1), out at) == HeronKeepGrant.NoGrant,
                  "the change after is asked");
            Check(HeronKeepGrant.Ends(HeronKeepGrant.EndedIdle) && HeronKeepGrant.Ends(HeronKeepGrant.EndedOtherChat)
                  && HeronKeepGrant.Ends(HeronKeepGrant.EndedOtherModel)
                  && !HeronKeepGrant.Ends(HeronKeepGrant.Covered) && !HeronKeepGrant.Ends(HeronKeepGrant.AlwaysAsked)
                  && !HeronKeepGrant.Ends(HeronKeepGrant.NoGrant),
                  "only the three ending answers count as ended");
            foreach (var why in new[] { HeronKeepGrant.EndedIdle, HeronKeepGrant.EndedOtherChat,
                                        HeronKeepGrant.EndedOtherModel, HeronKeepGrant.EndedSwitch,
                                        HeronKeepGrant.EndedClosed })
            {
                Check(HeronKeepGrant.EndedLine(why, "12:05").Contains("12:05")
                      && !HeronKeepGrant.Reason(why).Contains("no reason"),
                      "the log says why '" + why + "' ended the 12:05 grant");
            }

            var again = new HeronKeepGrant();
            again.Give(chat, model, t0, local);
            again.Give("ffffffffffff", model, t0.AddMinutes(1), local.AddMinutes(1));
            Check(again.Decide(chat, model, false, t0.AddMinutes(2), out at) == HeronKeepGrant.EndedOtherChat,
                  "a grant given again replaces the one before - one grant per Revit, never two");

            Console.WriteLine();
            Console.WriteLine("10. the words: the third link, the reply, and the box's Keep still says its undo step");
            Check(HeronKeepGrant.KeepRestLink == "Keep, and keep the rest of this job without asking",
                  "the third link says what it does in the modeller's words");
            var note = HeronKeepGrant.KeepRestNote("CREATE_EXTRUSION");
            Check(note.Contains("\"Heron: CREATE_EXTRUSION\"") && note.Contains("10 minutes")
                  && note.Contains("its own undo step")
                  && note.Contains("An export, a save or a sync, and a tool being tried once, are still asked"),
                  "its second line: this undo step, ten minutes, each its own undo step, and what is still asked");
            // D-249: a tool's status asks nothing, so an unproven tool run the
            // ordinary way IS kept under the grant - row 5b-2302.
            Check(!note.Contains("proved") && !HeronKeepGrant.ChoseKeepRest().Contains("proved")
                  && HeronKeepGrant.ChoseKeepRest().Contains("a tool being tried once, are still asked"),
                  "and no line says an unproven tool is always asked - its status asks nothing (D-249)");
            var kept = HeronKeepGrant.KeptSentence("12:05");
            Check(kept.Contains("WITHOUT ASKING") && kept.Contains("12:05")
                  && kept.Contains(HeronKeepGrant.KeepRestLink),
                  "a change kept under it says so in the reply - without asking, under the grant given at 12:05");
            Check(HeronKeepGrant.ChoseKeepRest().Contains("KEEP THE REST OF THIS JOB WITHOUT ASKING"),
                  "and the reply to the click itself says what was chosen");
            Check(HeronKeepGrant.IdleLimit == TimeSpan.FromMinutes(10), "ten minutes, as asked");
        }

        /// <summary>
        /// D-142: the delete box - the owner's "this many elements are going to
        /// be deleted - can we delete or not?", 2026-10-18. Its words, the
        /// grouping by category with what goes along, and the same-set rule a
        /// second run is kept by. Which dialog result deletes is
        /// RevitFragmentDelete's, read as text by tests/test_delete_box.py.
        /// </summary>
        private static void DeleteBox()
        {
            Console.WriteLine();
            Console.WriteLine("11. the delete box: its title, its two answers, and the model named");
            Check(HeronDeleteQuestion.Title(7) == "Delete 7 elements?",
                  "the title is the owner's own words - Delete 7 elements?");
            Check(HeronDeleteQuestion.Title(1) == "Delete 1 element?"
                  && HeronDeleteQuestion.Title(1200) == "Delete 1,200 elements?",
                  "one element, and a thousand-separated count");
            Check(HeronDeleteQuestion.Headline(7, "Tower-A") == "Delete 7 elements from Tower-A?",
                  "the large line names the model");
            Check(HeronDeleteQuestion.DeleteLink == "Delete" && HeronDeleteQuestion.DontDeleteLink == "Don't delete",
                  "the two answers are Delete and Don't delete - and no third");
            Check(HeronDeleteQuestion.DeleteNote("delete-elements").Contains("\"Heron: delete-elements\"")
                  && HeronDeleteQuestion.DeleteNote("delete-elements").Contains("nothing is deleted"),
                  "Delete names its undo step, and that a different second run deletes nothing");
            var later = HeronDeleteQuestion.DeleteNote("delete-elements", true);
            Check(!later.Contains("nothing is deleted") && later.Contains("stopped before anything goes")
                  && later.Contains("while it finishes") && later.Contains("stays deleted")
                  && later.Contains("the reply names it") && later.Contains("Ctrl+Z may NOT"),
                  "for a view, a type or a family it promises only what is true: \"" + later + "\"");
            var after = HeronDeleteQuestion.DeleteNote("delete-elements", true, true);
            Check(!after.Contains("stopped before anything goes") && after.Contains("Ctrl+Z may NOT")
                  && after.Contains("Heron takes it back, but Revit may not bring everything back"),
                  "and when the list was read only after the change was made, not even that: \"" + after + "\"");
            Check(HeronDeleteQuestion.DontDeleteNote.Contains("Nothing is deleted"),
                  "Don't delete says nothing is deleted");

            Console.WriteLine();
            Console.WriteLine("12. grouped by category, with what goes along with them");
            var wall = new List<HeronDeleteQuestion.Going>
            {
                new HeronDeleteQuestion.Going("101", "Walls", null),
                new HeronDeleteQuestion.Going("102", "Walls", null),
                new HeronDeleteQuestion.Going("201", "Doors", "Walls"),
                new HeronDeleteQuestion.Going("202", "Doors", "Walls"),
                new HeronDeleteQuestion.Going("203", "Doors", "Walls"),
                new HeronDeleteQuestion.Going("301", null, "Walls"),
                new HeronDeleteQuestion.Going("401", "Doors", null),
            };
            var lines = HeronDeleteQuestion.Lines(wall);
            Check(lines.Count == 4, "four lines: walls, the door asked for, doors with the walls, Revit's own");
            Check(lines.Count > 1 && lines[0].Trim() == "Walls  2" && lines[1].Trim() == "Doors  1",
                  "what goes in its own right comes first, the largest first");
            Check(lines.Exists(l => l.Trim() == "Doors  3  (goes with the Walls)"),
                  "doors Revit removes with their wall say so - (goes with the Walls)");
            Check(lines.Exists(l => l.Trim() == "(no category)  1  (goes with the Walls)"),
                  "an element with no category is listed and counted, never dropped");

            var many = new List<HeronDeleteQuestion.Going>();
            for (var i = 0; i < 20; i++)
                many.Add(new HeronDeleteQuestion.Going(i.ToString(), "Category " + i, null));
            var capped = HeronDeleteQuestion.Lines(many);
            Check(capped.Count == HeronDeleteQuestion.LinesShown + 1
                  && capped[capped.Count - 1].Contains("and 8 elements more, in 8 other groups"),
                  "above twelve groups the rest are counted in one line, never dropped");

            var content = HeronDeleteQuestion.Content("delete these", "delete-elements", "Tower-A", wall,
                true, 0, 4, HeronDeleteQuestion.OnScreen(7, 6, true, true, true), "14:32");
            Check(content.Contains("The chat asked: \"delete these\", in Tower-A."),
                  "the box quotes the chat's words and names the model");
            Check(content.Contains("Revit counts 7 elements that would go"),
                  "and says the whole count, what goes along included");
            Check(content.Contains("also adds 0 elements and changes 4 elements"),
                  "and what else the same change does");
            Check(content.Contains("Don't delete, Esc or closing this window deletes nothing")
                  && content.Contains("Answer by 14:32: after that nothing is deleted, whatever you press"),
                  "and that every way out but Delete, and a late Delete, deletes nothing");
            var noWords = HeronDeleteQuestion.Content(null, "delete-elements", "Tower-A", wall, false, 0, 0,
                "", null);
            Check(noWords.Contains("The chat asked for 'delete-elements'") && !noWords.Contains("Answer by")
                  && noWords.Contains("was not worked out"),
                  "no words names the capability; no deadline says none; goes-with not read says so");

            Console.WriteLine();
            Console.WriteLine("13. on screen, said - and their selection comes back whatever they choose");
            Check(HeronDeleteQuestion.OnScreen(7, 6, true, true, true).Contains("The 6 elements that can be shown are selected")
                  && HeronDeleteQuestion.OnScreen(7, 6, true, true, true).Contains("The other 1 are"),
                  "six of seven shown, and the seventh said");
            Check(HeronDeleteQuestion.OnScreen(7, 7, true, true, false).StartsWith("They are selected")
                  && HeronDeleteQuestion.OnScreen(7, 7, true, true, false).Contains("come back whatever you choose"),
                  "all shown, and the selection and view come back");
            Check(HeronDeleteQuestion.OnScreen(7, 7, false, false, false).Contains("not the one in front"),
                  "a model not in front selects nothing, and says so");
            Check(HeronDeleteQuestion.OnScreen(900, 900, true, false, false).Contains("too many to select (more than 500)"),
                  "above D-60's 500 nothing is selected, and it says why");
            Check(HeronDeleteQuestion.OnScreen(3, 0, true, false, false).Contains("None of them can be shown"),
                  "a filter or a type cannot be shown, and it says so");
            Check(HeronDeleteQuestion.Ids(wall).StartsWith("Element ids: 101, 102, 201"),
                  "the ids are in the box's more half");

            // ROW 5b-1831: a preview that would delete names each one, not only a count.
            var two = new List<string>
            {
                HeronDeleteQuestion.OneNamed("Structural Columns", "450mm", "122477"),
                HeronDeleteQuestion.OneNamed(null, null, "9"),
            };
            Check(two[0] == "Structural Columns \"450mm\" (id 122477)" && two[1] == HeronDeleteQuestion.NoCategory + " (id 9)",
                  "row 5b-1831: one element is named by category, name and id; no name, no quotes");
            var aheadSays = HeronDeleteQuestion.Ahead(2, "2 Structural Columns", 0, true, HeronDeleteQuestion.AheadNamed(two));
            Check(aheadSays.Contains("They are: Structural Columns \"450mm\" (id 122477); (no category) (id 9).")
                  && HeronDeleteQuestion.Ahead(2, "2 Structural Columns", 0, true) == HeronDeleteQuestion.Ahead(2, "2 Structural Columns", 0, true, ""),
                  "row 5b-1831: the preview's sentence says which elements, and reads as before with none named");
            var fifty = Enumerable.Range(1, 50).Select(n => HeronDeleteQuestion.OneNamed("Walls", null, n.ToString())).ToList();
            Check(HeronDeleteQuestion.AheadNamed(fifty).EndsWith("; and 10 elements more")
                  && HeronDeleteQuestion.AheadNamed(new List<string>()) == "",
                  "row 5b-1831: above the box's id cap the rest are counted, never dropped");

            Console.WriteLine();
            Console.WriteLine("14. the same-set rule: the second run is kept only if it deletes what was shown");
            Check(HeronDeleteQuestion.Differs(new[] { "1", "2", "3" }, new[] { "3", "2", "1" }) == null,
                  "the same ids in another order are the same set");
            var fewer = HeronDeleteQuestion.Differs(new[] { "1", "2", "3" }, new[] { "1", "2" });
            Check(fewer != null && fewer.Missing == 1 && fewer.Extra == 0,
                  "one shown and not deleted the second time differs");
            var more = HeronDeleteQuestion.Differs(new[] { "1", "2" }, new[] { "1", "2", "9" });
            Check(more != null && more.Extra == 1 && more.Now == 3,
                  "one deleted the second time and never shown differs");
            Check(HeronDeleteQuestion.Differs(new[] { "1" }, new string[0]) != null,
                  "a second run that deletes nothing differs from one that deleted");
            Check(HeronDeleteQuestion.SetChanged("delete-elements", more, "R.").Contains("NOTHING WAS DELETED"),
                  "and the refusal says nothing was deleted");

            // A ROLLBACK THAT DID NOT HOLD: the account after these says so, and
            // until 2026-12-26 the sentence before it said nothing was deleted.
            const string left = "Revit did NOT confirm the rollback.";
            foreach (var pair in new[]
            {
                new[] { HeronDeleteQuestion.SetChanged("x", more, left, false), "NOTHING WAS DELETED" },
                new[] { HeronDeleteQuestion.SetChanged("x", more, left, false), "rolled back too" },
                new[] { HeronDeleteQuestion.NotMeasured("x", left, false), "NOTHING WAS KEPT" },
                new[] { HeronDeleteQuestion.NotMeasured("x", left, false), "Nothing is deleted" },
                new[] { HeronDeleteQuestion.InPublish("x", left, false), "NOTHING WAS KEPT" },
                new[] { HeronDeleteQuestion.LinkDeleted("x", 1, left, false), "was rolled back" },
            })
            {
                Check(!pair[0].Contains(pair[1]) && pair[0].Contains(HeronDeleteQuestion.TakenBackInDoubt)
                      && pair[0].Contains(left),
                      "a refusal whose rollback did not hold never says \"" + pair[1] + "\"");
            }
            Check(HeronDeleteQuestion.NotMeasured("x", "R.").Contains("NOTHING WAS KEPT")
                  && HeronDeleteQuestion.InPublish("x", "R.").Contains("NOTHING WAS KEPT")
                  && HeronDeleteQuestion.LinkDeleted("x", 2, "R.").Contains("2 Revit link types or placements")
                  && HeronDeleteQuestion.LinkDeleted("x", 2, "R.").Contains("The change was rolled back."),
                  "and one that held reads as it did");

            Console.WriteLine();
            Console.WriteLine("15. no answer in time deletes nothing, and the chat is told what was chosen");
            Check(!HeronDeleteQuestion.Late(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(240)),
                  "a Delete in ten seconds of four minutes is in time");
            Check(HeronDeleteQuestion.Late(TimeSpan.FromSeconds(240), TimeSpan.FromSeconds(240)),
                  "a Delete at the very moment the time is up is late - the safe side");
            Check(!HeronDeleteQuestion.Late(TimeSpan.FromHours(1), null),
                  "with no deadline known, a Delete is never called late");
            var yes = HeronDeleteQuestion.Asking(7, 6, HeronDeleteQuestion.Deleted);
            Check(yes.Contains("whether to delete 7 elements") && yes.Contains("6 of them selected on screen")
                  && yes.EndsWith("pressed DELETE."),
                  "the reply says the modeller was asked, how many were shown, and Delete");
            Check(HeronDeleteQuestion.Asking(7, 0, HeronDeleteQuestion.DontDelete).Contains("pressed DON'T DELETE")
                  && HeronDeleteQuestion.Asking(7, 0, HeronDeleteQuestion.Closed).Contains("closed the box, which deletes nothing")
                  && HeronDeleteQuestion.Asking(7, 0, HeronDeleteQuestion.TooLate).Contains("which deletes nothing"),
                  "and Don't delete, a closed box and a late Delete each in their own words");
            var no = HeronDeleteQuestion.Declined(HeronDeleteQuestion.Asking(7, 6, HeronDeleteQuestion.DontDelete),
                                                  "delete-elements", "Revit confirmed the rollback.", true);
            Check(no.Contains("NOTHING WAS DELETED") && no.Contains("send it again only if they ask")
                  && no.Contains("Their own selection was put back"),
                  "a no says nothing was deleted, never to retry, and that their selection is back");

            DeleteBoxNamesAndCloses();
            UnsavedRefusalNamesTheFile();
            DeleteBoxListsRevitsOwnApart();
            DeleteBoxSaysWhatIsPinned();
        }

        /// <summary>
        /// D-250: no model is refused as unsaved any more, so the refusal's
        /// words (5b-1999's UnsavedRefusal and its When) went with the
        /// "Save before unproven tools" switch. Asked by REFLECTION, so this
        /// host still builds on the code as it stood (heron-ship 2a).
        /// </summary>
        private static void UnsavedRefusalNamesTheFile()
        {
            Console.WriteLine();
            Console.WriteLine("17. no model is refused as unsaved, so the refusal's words are gone (D-250)");
            var flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic
                      | System.Reflection.BindingFlags.Public;
            Check(typeof(HeronKeepQuestion).GetMethod("UnsavedRefusal", flags) == null,
                  "HeronKeepQuestion.UnsavedRefusal is gone");
            Check(typeof(HeronKeepQuestion).GetMethod("When", flags) == null,
                  "and so is When, which only it used");
        }

        /// <summary>
        /// FRAGMENT-ISSUES 5b-1700, issue #853 item C1: a box that listed 16
        /// elements as "(no category)" and nothing else, and stayed open after
        /// its deadline so every later request was refused as busy. Asked by
        /// REFLECTION, so this host still builds on the code as it stood and
        /// each check there FAILS rather than the build crashing (heron-ship 2a).
        /// </summary>
        private static void DeleteBoxNamesAndCloses()
        {
            Console.WriteLine();
            Console.WriteLine("16. an element with no category is named by its kind, and the box closes at its deadline");
            var type = typeof(HeronDeleteQuestion);
            var without = type.GetMethod("WithoutCategory");
            var isTheBox = type.GetMethod("IsTheBox");
            var closeAfter = type.GetMethod("CloseAfter");
            var timedOut = type.GetField("TimedOut");
            Check(without != null && isTheBox != null && closeAfter != null && timedOut != null,
                  "HeronDeleteQuestion has WithoutCategory, IsTheBox, CloseAfter and TimedOut");

            if (without != null)
            {
                var named = (string)without.Invoke(null, new object[] { "SketchPlane" });
                Check(named == HeronDeleteQuestion.NoCategory + " SketchPlane",
                      "no category, kind SketchPlane - listed as \"(no category) SketchPlane\": " + named);
                Check((string)without.Invoke(null, new object[] { null }) == HeronDeleteQuestion.NoCategory
                      && (string)without.Invoke(null, new object[] { "  " }) == HeronDeleteQuestion.NoCategory,
                      "a kind that cannot be read is the old word alone");
                var mixed = new List<HeronDeleteQuestion.Going>
                {
                    new HeronDeleteQuestion.Going("1", named, null),
                    new HeronDeleteQuestion.Going("2", named, null),
                    new HeronDeleteQuestion.Going("3", (string)without.Invoke(null, new object[] { "Sketch" }), null),
                };
                var lines = HeronDeleteQuestion.Lines(mixed);
                Check(lines.Count == 2 && lines[0].Contains("(no category) SketchPlane  2")
                      && lines[1].Contains("(no category) Sketch  1"),
                      "two kinds with no category are two lines, each counted: " + string.Join(" / ", lines));
            }

            if (isTheBox != null)
            {
                Func<string, string, int, bool> box = (c, t, n) => (bool)isTheBox.Invoke(null, new object[] { c, t, n });
                Check(box("#32770", "Delete 16 elements?", 16), "the box is the task dialog with its own title");
                Check(box("#32770", "Heron AI - Delete 16 elements?", 16),
                      "and with the add-in's name Revit puts in front (row 5b-1748, Revit 2024 NY2)");
                Check(!box("#32770", "Heron AI - Delete 15 elements?", 16) && !box("#32770", "Heron AI Delete 16 elements?", 16),
                      "a prefixed title of another count, or one with no ' - ', is not the box");
                Check(!box("#32770", "Delete 15 elements?", 16) && !box("#32770", "Delete 16 elements? ", 16),
                      "another count, or a title only like it, is not the box");
                Check(!box("RevitWindow", "Delete 16 elements?", 16), "nor is a window of another class");
            }

            if (closeAfter != null)
            {
                Func<TimeSpan?, TimeSpan?> after = w => (TimeSpan?)closeAfter.Invoke(null, new object[] { w });
                Check(after(TimeSpan.FromSeconds(240)) == TimeSpan.FromSeconds(240),
                      "it closes when the time to answer runs out - no sooner, no later");
                Check(after(null) == null && after(TimeSpan.Zero) == null && after(TimeSpan.FromSeconds(-1)) == null,
                      "with no deadline known, or none left, it never closes by itself");
            }

            if (timedOut != null)
            {
                var asked = HeronDeleteQuestion.Asking(16, 0, (string)timedOut.GetValue(null));
                Check(asked.Contains("closed by itself") && asked.Contains("deletes nothing"),
                      "the chat is told the box closed by itself and nothing was deleted: " + Short(asked));
            }

            var content = HeronDeleteQuestion.Content("change these doors", "change-element-type", "villa 2",
                new List<HeronDeleteQuestion.Going> { new HeronDeleteQuestion.Going("1", null, null) },
                true, 0, 4, "", "14:32");
            Check(content.Contains("At 14:32 this box closes by itself, deleting nothing"),
                  "and the box says it will close by itself, and when");
        }

        /// <summary>
        /// D-228, rows 5b-1579 and 5b-1700 (issue #910, the owner's answer of
        /// 2026-12-03): Revit's own Automatic Sketch Dimensions, and a kind
        /// with no category the same run deleted and made again, are listed
        /// on lines of their own - still counted in N, still asked. Asked by
        /// REFLECTION, so this host builds on the code as it stood and each
        /// check there FAILS rather than the build crashing (heron-ship 2a).
        /// </summary>
        private static void DeleteBoxListsRevitsOwnApart()
        {
            Console.WriteLine();
            Console.WriteLine("18. Revit's own - automatic sketch dimensions, what it remakes - on lines of their own, still counted");
            var type = typeof(HeronDeleteQuestion);
            var own = type.GetMethod("RevitsOwn");
            var automaticField = type.GetField("OwnAutomatic");
            var remadeField = type.GetField("OwnRemade");
            var make = typeof(HeronDeleteQuestion.Going).GetConstructor(
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic
                | System.Reflection.BindingFlags.Public,
                null, new[] { typeof(string), typeof(string), typeof(string), typeof(string) }, null);
            Check(own != null && automaticField != null && remadeField != null && make != null,
                  "HeronDeleteQuestion has RevitsOwn, OwnAutomatic, OwnRemade and a Going that carries it");
            if (own == null || automaticField == null || remadeField == null || make == null) return;

            var automatic = (string)automaticField.GetValue(null);
            var remade = (string)remadeField.GetValue(null);
            Func<string, bool, ICollection<string>, string> ask =
                (listed, dim, kinds) => (string)own.Invoke(null, new object[] { listed, dim, kinds });
            var sketch = HeronDeleteQuestion.WithoutCategory("Sketch");
            var plane = HeronDeleteQuestion.WithoutCategory("SketchPlane");
            var made = new List<string> { sketch, plane, "Walls" };

            Check(ask("Automatic Sketch Dimensions", true, null) == automatic,
                  "an automatic sketch dimension is Revit's own");
            Check(ask(sketch, false, made) == remade && ask(plane, false, made) == remade,
                  "a sketch and a sketch plane the same run made again are remade");
            Check(ask(sketch, false, new List<string> { plane }) == null && ask(sketch, false, null) == null,
                  "a sketch the run did not make again, or when that was not read, is listed as any other");
            Check(ask("Walls", false, made) == null,
                  "a WALL deleted and a wall made is never called remade - only a kind with no category is");

            Func<string, string, string, string, HeronDeleteQuestion.Going> going =
                (id, cat, with, why) => (HeronDeleteQuestion.Going)make.Invoke(new object[] { id, cat, with, why });
            var rows = new List<HeronDeleteQuestion.Going>
            {
                going("1", "Walls", null, null),
                going("2", "Automatic Sketch Dimensions", null, automatic),
                going("3", "Automatic Sketch Dimensions", null, automatic),
                going("4", sketch, null, remade),
                going("5", plane, null, remade),
                going("6", "Automatic Sketch Dimensions", "Walls", automatic),
            };
            var lines = HeronDeleteQuestion.Lines(rows);
            var all = string.Join(" / ", lines);
            Check(lines.Count == 4 && lines[0].Contains("Walls  1"),
                  "the modeller's own come first, then Revit's own: " + all);
            Check(lines.Any(l => l.Contains("Automatic Sketch Dimensions  2  - Revit's own")),
                  "the automatic sketch dimensions are a line of their own, counted, saying they are Revit's own");
            Check(lines.Any(l => l.Contains("Revit remakes these in the same run: (no category) Sketch 1, (no category) SketchPlane 1")),
                  "what Revit remakes is one line naming each kind and its count");
            Check(lines.Any(l => l.Contains("Automatic Sketch Dimensions  1  (goes with the Walls)")),
                  "one that goes WITH another keeps its goes-with line");
            var content = HeronDeleteQuestion.Content("lock these lines", "lock-family-lines-to-planes", "Arrow",
                rows, true, 0, 0, "", "14:32");
            Check(HeronDeleteQuestion.Title(rows.Count) == "Delete 6 elements?" && content.Contains("Revit counts 6 elements"),
                  "N still counts every one of them - D-142 unchanged, no hidden exception");
        }

        /// <summary>
        /// Row 5b-2359, issue #2249: Revit 2020 to 2025 deletes a pinned
        /// element with no warning, and the box said nothing of a pin. Asked by
        /// REFLECTION, so this host builds on the code as it stood and each
        /// check there FAILS rather than the build crashing (heron-ship 2a).
        /// </summary>
        private static void DeleteBoxSaysWhatIsPinned()
        {
            Console.WriteLine();
            Console.WriteLine("19. what is pinned is said in the delete box, and nothing else about it changes (row 5b-2359)");
            var make = typeof(HeronDeleteQuestion.Going).GetConstructor(
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic
                | System.Reflection.BindingFlags.Public, null,
                new[] { typeof(string), typeof(string), typeof(string), typeof(string), typeof(bool?) }, null);
            Check(make != null, "a row of the delete box carries whether the element is pinned");
            if (make == null) return;
            Func<string, string, string, bool?, HeronDeleteQuestion.Going> going =
                (id, cat, with, pin) => (HeronDeleteQuestion.Going)make.Invoke(new object[] { id, cat, with, null, pin });
            Func<IList<HeronDeleteQuestion.Going>, string> content = rows =>
                HeronDeleteQuestion.Content("delete these", "delete-elements", "Tower-A", rows, true, 0, 0, "", "14:32");

            var plain = new List<HeronDeleteQuestion.Going>
                { going("101", "Walls", null, false), going("201", "Doors", "Walls", false) };
            Check(content(plain).IndexOf("pin", StringComparison.OrdinalIgnoreCase) < 0
                  && HeronDeleteQuestion.Ids(plain) == "Element ids: 101, 201",
                  "nothing pinned: not a word about pins, in the box or in the id list");
            Check(content(new List<HeronDeleteQuestion.Going> { new HeronDeleteQuestion.Going("101", "Walls", null),
                                                               new HeronDeleteQuestion.Going("201", "Doors", "Walls") })
                  == content(plain), "and the box is word for word what it was");

            var some = new List<HeronDeleteQuestion.Going>
                { going("201", "Doors", "Walls", true), going("101", "Walls", null, true),
                  going("102", "Walls", null, false), going("301", null, null, null) };
            var said = content(some);
            Check(said.Contains("2 of these are pinned: Walls (id 101), Doors (id 201)."),
                  "two pinned: counted and named, the ones deleted in their own right first");
            Check(said.Contains("Whether 1 of these is pinned could not be read: (no category) (id 301)."),
                  "and one whose pin could not be read is said, never guessed");
            Check(HeronDeleteQuestion.Ids(some) == "Element ids: 201 (pinned), 101 (pinned), 102, 301 (pin not read)",
                  "each is marked in the id list: " + HeronDeleteQuestion.Ids(some));
            Check(said.Contains("Revit counts 4 elements that would go")
                  && string.Join("|", HeronDeleteQuestion.Lines(some))
                     == string.Join("|", HeronDeleteQuestion.Lines(some.Select(g =>
                            new HeronDeleteQuestion.Going(g.Id, g.Category, g.GoesWith)).ToList())),
                  "what it counts, and every line of the list, is unchanged by a pin");
            Check(content(new List<HeronDeleteQuestion.Going> { going("101", "Walls", null, true), going("102", "Walls", null, false) })
                      .Contains("1 of these is pinned: Walls (id 101)."), "one is said as one");

            var many = Enumerable.Range(1, 200).Select(n => going((1000000 + n).ToString(), "Walls", null, true)).ToList();
            var long_ = content(many);
            var line = long_.Split('\n').First(l => l.Contains("pinned"));
            Check(line.StartsWith("200 of these are pinned: ") && line.EndsWith(" and 190 more.")
                  && line.Split(new[] { "(id " }, StringSplitOptions.None).Length - 1 == 10,
                  "200 pinned: ten by name and the rest counted");
            Check(line.Length < 300 && long_.Length < 900,
                  "so the box stays short enough to read (" + line.Length + " and " + long_.Length + " letters)");
        }

        private static string Short(string text)
        {
            var one = text.Replace("\n", " ");
            return one.Length <= 48 ? one : one.Substring(0, 48) + "...";
        }
    }
}
