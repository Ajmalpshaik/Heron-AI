// Heron-Agent:  none
// Heron-Step:   7
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  test
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using Heron.Revit.Addin;

namespace Heron.CloseQuestion.TestHost
{
    /// <summary>
    /// D-230's close-without-saving, checked without Revit: which model may be
    /// asked about at all, which answer closes, and the words the modeller and
    /// the chat read. Whether Revit then closes the model is NEEDS-CHECKING
    /// Group SK's.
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

        private const string Chat = "3f2a9c1e0b7d4e6f8a5c2b1d0e9f8a7b";
        private const string Other = "9b8a7f6e5d4c3b2a1f0e9d8c7b6a5f4e";
        private const string Made = @"C:\Users\me\AppData\Local\Temp\heron-work\rw\RW_Test.rfa";

        private static HeronCloseQuestion.Facts Good()
        {
            return new HeronCloseQuestion.Facts
            {
                Named = "RW_Test", Matches = 1, Title = "RW_Test", Path = Made,
                MadeHere = true, OpenTitles = "Villa, RW_Test",
            };
        }

        private static string Code(HeronCloseQuestion.Facts facts)
        {
            var refused = HeronCloseQuestion.Refusal(facts);
            return refused == null ? null : refused.Item1;
        }

        private static string Said(HeronCloseQuestion.Facts facts)
        {
            var refused = HeronCloseQuestion.Refusal(facts);
            return refused == null ? "" : refused.Item2;
        }

        private static int Main()
        {
            Console.WriteLine("1. the record of what Heron made, per chat");
            HeronMadeModels.Clear();
            Check(!HeronMadeModels.MadeHere(Chat, Made), "nothing is made until a job records it");
            HeronMadeModels.Record(Chat, Made);
            Check(HeronMadeModels.MadeHere(Chat, Made), "a file the chat's job made is made here");
            Check(HeronMadeModels.MadeHere(Chat, Made.ToUpperInvariant()), "the same file in other case is the same file");
            Check(HeronMadeModels.MadeHere(Chat, "  \"" + Made + "\" "), "and quoted, with spaces round it");
            Check(!HeronMadeModels.MadeHere(Other, Made), "ANOTHER CHAT did not make it - refused");
            Check(HeronMadeModels.MadeByAnotherChat(Other, Made), "and the refusal can say it was made in another chat");
            Check(!HeronMadeModels.MadeHere(Chat, @"C:\Users\me\Documents\Villa.rvt"), "a file nobody recorded is not made here");
            Check(!HeronMadeModels.MadeHere(Chat, ""), "an empty path is never made here");
            Check(!HeronMadeModels.MadeHere("", Made) && !HeronMadeModels.MadeHere(null, Made), "nor by an empty chat");

            var oneRequest = HeronConversation.ChatOf(null);
            HeronMadeModels.Record(oneRequest, @"C:\t\one.rfa");
            Check(!HeronMadeModels.MadeHere(oneRequest, @"C:\t\one.rfa"),
                  "a chat of one request holds no record - nothing after its one request can name it");

            HeronMadeModels.Forget(Made);
            Check(!HeronMadeModels.MadeHere(Chat, Made),
                  "a Save As of anything else onto the file takes it off the record");
            HeronMadeModels.Record(Chat, Made);
            HeronMadeModels.Record(Other, Made);
            Check(HeronMadeModels.MadeHere(Other, Made) && !HeronMadeModels.MadeHere(Chat, Made),
                  "made again in a later chat, it is that chat's");
            HeronMadeModels.Clear();
            Check(HeronMadeModels.Count == 0, "and Revit closing forgets it all - held in memory only");

            Console.WriteLine();
            Console.WriteLine("2. what is refused before any box (the negative cases)");
            Check(Code(Good()) == null, "a test model this chat made, behind the window in front, may be asked about");

            var notMade = Good(); notMade.MadeHere = false;
            Check(Code(notMade) == HeronCloseQuestion.NotMadeHere, "a model Heron did not make is refused");
            Check(Said(notMade).StartsWith("NOTHING CLOSED.") && Said(notMade).Contains("may be your own work"),
                  "and the modeller is told nothing was closed, and why");
            var neverSaved = Good(); neverSaved.MadeHere = false; neverSaved.Path = "";
            Check(Code(neverSaved) == HeronCloseQuestion.NotMadeHere && Said(neverSaved).Contains("never been saved"),
                  "a model never saved is not a test model Heron made");
            var elsewhere = Good(); elsewhere.MadeHere = false; elsewhere.MadeInAnotherChat = true;
            Check(Said(elsewhere).Contains("ANOTHER chat"), "one made in another chat says so");

            var front = Good(); front.InFront = true;
            Check(Code(front) == HeronCloseQuestion.InFront, "the window in front is refused, even one Heron made");
            Check(Said(front).Contains("Revit lets no tool close that one"), "because Revit lets no tool close it");
            var frontNotMade = Good(); frontNotMade.InFront = true; frontNotMade.MadeHere = false;
            Check(Code(frontNotMade) == HeronCloseQuestion.InFront, "the window in front is said first");

            var aimed = Good(); aimed.HeronWorksIn = true;
            Check(Code(aimed) == HeronCloseQuestion.HeronWorksIn, "the model the request is aimed at is refused");
            var linked = Good(); linked.Linked = true;
            Check(Code(linked) == HeronCloseQuestion.Linked, "a linked model is refused");
            var shared = Good(); shared.Workshared = true;
            Check(Code(shared) == HeronCloseQuestion.Workshared, "a workshared model is refused");
            var none = Good(); none.Matches = 0;
            Check(Code(none) == HeronCloseQuestion.NotFound && Said(none).Contains("Villa, RW_Test"),
                  "nothing open by that name is refused, listing what is open");
            Check(Code(null) == HeronCloseQuestion.NotFound, "and no facts at all are refused, never asked");
            var two = Good(); two.Matches = 2;
            Check(Code(two) == HeronCloseQuestion.TwoNamed && Said(two).Contains("full file path"),
                  "two models answering to the name are refused - name it by its file");

            Console.WriteLine();
            Console.WriteLine("3. which answer closes");
            Check(HeronCloseQuestion.Closes(HeronCloseQuestion.Closed), "only Close without saving closes");
            Check(!HeronCloseQuestion.Closes(HeronCloseQuestion.KeepOpen), "Keep it open closes nothing");
            Check(!HeronCloseQuestion.Closes(HeronCloseQuestion.BoxClosed), "Esc or the close button closes nothing");
            Check(!HeronCloseQuestion.Closes(HeronCloseQuestion.TooLate), "an answer after Heron stopped waiting closes nothing");
            Check(!HeronCloseQuestion.Closes(HeronCloseQuestion.TimedOut), "a box that closed by itself closes nothing");
            Check(!HeronCloseQuestion.Closes(null) && !HeronCloseQuestion.Closes("CLOSE"), "nor anything else");
            Check(HeronCloseQuestion.Late(TimeSpan.FromSeconds(240), TimeSpan.FromSeconds(240)),
                  "an answer at the very moment time runs out is late - the safe side");
            Check(!HeronCloseQuestion.Late(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(240))
                  && !HeronCloseQuestion.Late(TimeSpan.FromHours(1), null),
                  "in time, or with no deadline known, it is not late");

            Console.WriteLine();
            Console.WriteLine("4. the box's words");
            Check(HeronCloseQuestion.BoxTitle("RW_Test") == "Close 'RW_Test' without saving?", "the title names the model");
            Check(HeronCloseQuestion.CloseLink == "Close without saving" && HeronCloseQuestion.KeepOpenLink == "Keep it open",
                  "the two links say what they do");
            var body = HeronCloseQuestion.Content("close that test project, don't save it", "RW_Test", Made, true, "14:32");
            Check(body.Contains("\"close that test project, don't save it\""), "it quotes the chat's own words");
            Check(body.Contains("test model Heron made in this chat") && body.Contains(Made), "it says what the model is, and where its file is");
            Check(body.Contains("UNSAVED CHANGES") && body.Contains("not Undo, not Discard"),
                  "unsaved changes are named, and that nothing brings them back");
            Check(body.Contains("file on disk is not deleted or changed"), "the file on disk is not touched");
            Check(body.Contains("At 14:32 this box closes by itself, closing nothing"), "and by when to answer");
            var clean = HeronCloseQuestion.Content(null, "RW_Test", Made, false, null);
            Check(clean.Contains("no unsaved changes") && !clean.Contains("chat asked") && !clean.Contains("closes by itself"),
                  "a model with nothing unsaved says so; no words, no deadline, nothing invented");
            Check(HeronCloseQuestion.IsTheBox("#32770", "Close 'RW_Test' without saving?", "RW_Test")
                  && HeronCloseQuestion.IsTheBox("#32770", "Heron AI - Close 'RW_Test' without saving?", "RW_Test"),
                  "the closer finds the box by its title, with Revit's add-in name in front or not");
            Check(!HeronCloseQuestion.IsTheBox("#32770", "Close 'Villa' without saving?", "RW_Test")
                  && !HeronCloseQuestion.IsTheBox("RevitWindow", "Close 'RW_Test' without saving?", "RW_Test")
                  && !HeronCloseQuestion.IsTheBox("#32770", "Delete 16 elements?", "RW_Test"),
                  "and never another model's box, another window class, or the Delete box");

            Console.WriteLine();
            Console.WriteLine("5. what the chat is told");
            Check(HeronCloseQuestion.Asking("RW_Test", HeronCloseQuestion.Closed).Contains("pressed CLOSE WITHOUT SAVING"),
                  "a close says the modeller pressed it");
            foreach (var no in new[] { HeronCloseQuestion.KeepOpen, HeronCloseQuestion.BoxClosed,
                                       HeronCloseQuestion.TooLate, HeronCloseQuestion.TimedOut })
            {
                Check(HeronCloseQuestion.Asking("RW_Test", no).EndsWith("NOTHING WAS CLOSED."),
                      "'" + no + "' tells the chat NOTHING WAS CLOSED");
            }

            Console.WriteLine();
            if (Failures.Count > 0)
            {
                Console.WriteLine("FAILED  " + Failures.Count + " of " + _checks + " check(s)");
                return 1;
            }
            Console.WriteLine("PASS    " + _checks + " check(s)");
            return 0;
        }
    }
}
