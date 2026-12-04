// Heron-Agent:  none
// Heron-Step:   7
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// The rule and the words of Revit's "Close without saving?" box - D-230,
    /// the owner's answer on issue #1063 (2026-12-03): close-without-saving
    /// ONLY for a test model Heron made in this chat, named by the modeller,
    /// never the window in front, and asked first in Revit's own box, like
    /// D-142's Delete box.
    ///
    /// WHY THE BOX AND NOT KEEP OR DISCARD. A closed model is gone from Revit:
    /// no Undo and no Discard brings its unsaved changes back. So the
    /// question comes BEFORE the close, every time - Ask to Keep on or off,
    /// Ask to Delete on or off, never under D-138's grant - and only the
    /// modeller's click on "Close without saving" closes anything. Esc, the
    /// close button, "Keep it open", an answer after the deadline and a box
    /// that closed by itself all close nothing.
    ///
    /// WHAT IS REFUSED BEFORE ANY BOX, in this order (Refusal): nothing open
    /// by that name; two open models answering to it; a linked model; the
    /// window in front (Revit lets no tool close it); the model this request
    /// is aimed at; a model this chat did not make (HeronMadeModels -
    /// including every model the modeller opened, and one Heron made in
    /// another chat or before Revit last started); a workshared model.
    ///
    /// THIS FILE NAMES NO AUTODESK TYPE, like HeronDeleteQuestion, so
    /// tests/Heron.CloseQuestion.TestHost checks the rule and the words on any
    /// machine. Whether Revit then does what it is told is NEEDS-CHECKING
    /// Group SK's.
    /// </summary>
    internal static class HeronCloseQuestion
    {
        /// <summary>The two links. The safe one is the default.</summary>
        public const string CloseLink = "Close without saving";
        public const string KeepOpenLink = "Keep it open";

        public const string KeepOpenNote = "Nothing is closed. The model stays open exactly as it is.";

        /// <summary>The modeller's answers, as the reply's `close.answer` carries them.</summary>
        public const string Closed = "close";
        public const string KeepOpen = "keep_open";
        public const string BoxClosed = "box_closed";
        public const string TooLate = "late";
        public const string TimedOut = "timed_out";

        /// <summary>Why nothing was asked, as the reply's `close.refused` carries it.</summary>
        public const string NotFound = "not_found";
        public const string TwoNamed = "two_named";
        public const string Linked = "linked";
        public const string InFront = "in_front";
        public const string HeronWorksIn = "heron_works_in";
        public const string NotMadeHere = "not_made_here";
        public const string Workshared = "workshared";

        /// <summary>The window class every Windows task dialog has.</summary>
        public const string DialogClass = "#32770";

        /// <summary>What the add-in found about the model the chat named.</summary>
        internal sealed class Facts
        {
            /// <summary>What the chat typed - a title or a full path.</summary>
            public string Named;
            /// <summary>How many open models answer to it: 0, 1, or more.</summary>
            public int Matches;
            public string Title;
            /// <summary>Its file, or "" for a model never saved.</summary>
            public string Path;
            public bool Linked;
            public bool InFront;
            public bool HeronWorksIn;
            public bool MadeHere;
            public bool MadeInAnotherChat;
            public bool Workshared;
            /// <summary>What is open now, for a refusal that found nothing.</summary>
            public string OpenTitles;
        }

        /// <summary>
        /// The reason nothing may be asked, as (code, sentence), or null when
        /// the box may be shown. Every sentence ends saying nothing was closed.
        /// </summary>
        public static Tuple<string, string> Refusal(Facts f)
        {
            if (f == null || f.Matches <= 0)
            {
                return Tuple.Create(NotFound, "NOTHING CLOSED. No model open in this Revit is named '"
                    + Named(f == null ? null : f.Named) + "' or saved at that path. Open: "
                    + Named(f == null ? null : f.OpenTitles) + ".");
            }
            var title = Named(f.Title);
            if (f.Matches > 1)
            {
                return Tuple.Create(TwoNamed, "NOTHING CLOSED. More than one open model answers to '"
                    + Named(f.Named) + "'. Name it by its full file path instead.");
            }
            if (f.Linked)
            {
                return Tuple.Create(Linked, "NOTHING CLOSED. '" + title + "' is a linked model - it "
                    + "belongs to the project it is linked into, and Heron never closes it.");
            }
            if (f.InFront)
            {
                return Tuple.Create(InFront, "NOTHING CLOSED. '" + title + "' is the window in front, "
                    + "and Revit lets no tool close that one. Close it by hand, or bring another "
                    + "model to the front and ask again.");
            }
            if (f.HeronWorksIn)
            {
                return Tuple.Create(HeronWorksIn, "NOTHING CLOSED. '" + title + "' is the model this "
                    + "request was aimed at, and Heron never closes the model it is working in. "
                    + "Aim the request at the model in front and ask again.");
            }
            if (!f.MadeHere)
            {
                string why;
                if (string.IsNullOrEmpty(f.Path))
                    why = "it has never been saved, so it is not a test model Heron made and saved";
                else if (f.MadeInAnotherChat)
                    why = "Heron made it in ANOTHER chat - only the chat that made a test model may "
                        + "close it";
                else
                    why = "Heron did not make it in this chat since Revit last started - it may be "
                        + "your own work";
                return Tuple.Create(NotMadeHere, "NOTHING CLOSED. Heron closes without saving only a "
                    + "test model it made in this chat, and '" + title + "' is not one: " + why
                    + ". Close it yourself in Revit if you mean to.");
            }
            if (f.Workshared)
            {
                return Tuple.Create(Workshared, "NOTHING CLOSED. '" + title + "' is workshared, and "
                    + "closing a workshared model is the modeller's to do in Revit.");
            }
            return null;
        }

        /// <summary>The window's title.</summary>
        public static string BoxTitle(string title)
        {
            return "Close '" + Named(title) + "' without saving?";
        }

        /// <summary>The one large line.</summary>
        public static string Headline(string title)
        {
            return "Close '" + Named(title) + "' without saving it?";
        }

        /// <summary>
        /// The box's body: the chat's own words, what the model is, what is
        /// lost, what is not, and by when to answer.
        /// </summary>
        public static string Content(string chatWords, string title, string path, bool unsaved,
                                     string answerBy)
        {
            var text = "";
            if (!string.IsNullOrEmpty(chatWords))
                text += "The chat asked: \"" + chatWords.Trim() + "\"\n\n";
            text += "'" + Named(title) + "' is a test model Heron made in this chat, saved at "
                  + Named(path) + ".\n\n";
            text += unsaved
                ? "IT HAS UNSAVED CHANGES. They are lost when it closes, and nothing brings them "
                  + "back - not Undo, not Discard.\n\n"
                : "It has no unsaved changes: its file holds what is open.\n\n";
            text += "The file on disk is not deleted or changed.";
            if (!string.IsNullOrEmpty(answerBy))
                text += "\n\nAt " + answerBy + " this box closes by itself, closing nothing.";
            return text;
        }

        /// <summary>The note under the close link.</summary>
        public static string CloseNote(bool unsaved)
        {
            return unsaved
                ? "Close its window now and lose its unsaved changes. The file stays as it was last saved."
                : "Close its window now. The file stays as it was last saved.";
        }

        /// <summary>
        /// Is this window the box? Its class and its exact title - or Revit's
        /// own add-in name put in front, "Heron AI - Close ...", as it does for
        /// the Delete box (row 5b-1748).
        /// </summary>
        public static bool IsTheBox(string windowClass, string windowTitle, string title)
        {
            if (!string.Equals(windowClass, DialogClass, StringComparison.Ordinal) || windowTitle == null)
                return false;
            var own = BoxTitle(title);
            return string.Equals(windowTitle, own, StringComparison.Ordinal)
                || windowTitle.EndsWith(" - " + own, StringComparison.Ordinal);
        }

        /// <summary>
        /// Too late to close anything: an answer at the very moment the time
        /// runs out is late - the safe side. No deadline known, never late.
        /// </summary>
        public static bool Late(TimeSpan elapsed, TimeSpan? window)
        {
            return window.HasValue && elapsed >= window.Value;
        }

        /// <summary>Only the close link, in time, closes. Everything else is no.</summary>
        public static bool Closes(string answer)
        {
            return string.Equals(answer, Closed, StringComparison.Ordinal);
        }

        /// <summary>What the chat is told about the box, whatever was pressed.</summary>
        public static string Asking(string title, string answer)
        {
            var asked = "The modeller was asked in Revit whether to close '" + Named(title)
                      + "' without saving, and ";
            switch (answer)
            {
                case Closed:
                    return asked + "pressed CLOSE WITHOUT SAVING.";
                case KeepOpen:
                    return asked + "pressed KEEP IT OPEN. NOTHING WAS CLOSED.";
                case TooLate:
                    return asked + "answered after Heron had stopped waiting. NOTHING WAS CLOSED.";
                case TimedOut:
                    return asked + "did not answer in time, so the box closed by itself. NOTHING "
                         + "WAS CLOSED.";
                default:
                    return asked + "closed the box. NOTHING WAS CLOSED.";
            }
        }

        private static string Named(string text)
        {
            return string.IsNullOrEmpty(text) ? "(unnamed)" : text;
        }
    }
}
