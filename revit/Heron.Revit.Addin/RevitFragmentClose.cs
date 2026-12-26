// Heron-Agent:  HERON-REVIT-CMP-021
// Heron-Step:   7
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Heron.Bridge;
using Heron.Core;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// The close of a test model WITHOUT SAVING IT, done by the add-in after
    /// the run - D-230, the owner's answer on issue #1063, 2026-12-03: "Yes,
    /// but narrow: close-without-saving only for a test model Heron made in
    /// this chat (a scratch project or family), named by you, never the
    /// window in front - and asked first in Revit's own box, like the delete
    /// box (D-142)."
    ///
    /// HOW IT IS REACHED. CLOSE_TEST_MODEL declares the ambient need
    /// `closeWithoutSaving` and `noGroupOpen` (D-192): its run opens nothing in
    /// the model it is aimed at, finds the model the chat named and hands its
    /// name to the add-in. Nothing is closed by asking. Once the run is over,
    /// measured and clean, CloseAfterTheRun decides here - never the card.
    ///
    /// THE ORDER, EVERY TIME:
    ///   1. Found again by the name the chat gave - its full path or its
    ///      title - among what is open now.
    ///   2. Refused before any box (HeronCloseQuestion.Refusal): not open, two
    ///      answering to the name, linked, the window in front, the model this
    ///      request is aimed at, not made by this chat (HeronMadeModels),
    ///      workshared.
    ///   3. Asked in Revit's box, inside HeronDialogWatch.HeronAsks() so the
    ///      job's dialog watch never answers it, with a closer armed for its
    ///      deadline. Keep it open is the default; Esc, the close button, a
    ///      late answer and a box that closed by itself all close nothing.
    ///   4. On "Close without saving", asked again of the model as it is now -
    ///      still open, still not in front, still made here - and the
    ///      switches read again (Article 13). Then Document.Close(false), and
    ///      the close READ BACK: nothing open at that file any more.
    ///
    /// The reply's `close` block says what was done, and `closeAsking` the
    /// sentence the chat prints first.
    ///
    /// NOT RUN IN REVIT. Whether Revit closes a model behind the one in front
    /// from an ExternalEvent this way, and what dialogs that raises, is
    /// NEEDS-CHECKING Group SK, with its negative cases.
    /// </summary>
    internal static partial class RevitFragment
    {
        /// <summary>Where a run's ask is kept beside the delegate - '#' is never in a need's name.</summary>
        private const string CloseAskKey = "closeWithoutSaving#asked";

        /// <summary>One close per run: the box and the block each speak for one model.</summary>
        private const string TwoCloses = "This run asked Heron to close two models, and Heron closes "
            + "one model per run - ask for each in a run of its own. Nothing was closed.";

        /// <summary>What a run asked for through `closeWithoutSaving`: the model's name, as given.</summary>
        private sealed class CloseAsk
        {
            internal string Named { get; private set; }

            internal bool Asked
            {
                get { return Named != null; }
            }

            /// <summary>A fresh ask, kept in `heron` beside the need, and the delegate the card is handed.</summary>
            internal static Action<string> Bind(IDictionary<string, object> heron)
            {
                var ask = new CloseAsk();
                heron[CloseAskKey] = ask;
                return ask.Take;
            }

            internal static CloseAsk Of(IDictionary<string, object> heron)
            {
                object found;
                if (heron == null || !heron.TryGetValue(CloseAskKey, out found)) return null;
                return found as CloseAsk;
            }

            private void Take(string named)
            {
                var given = (named ?? "").Trim().Trim('"').Trim();
                if (given.Length == 0) return;
                // Thrown inside the card, so the run stops and nothing is closed.
                if (Named != null && !string.Equals(Named, given, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException(TwoCloses);
                Named = given;
            }
        }

        /// <summary>
        /// The reply with a `close` block when the card asked for a close - and
        /// the close done when the modeller pressed "Close without saving" in
        /// time. The reply unchanged when nothing was asked. Called once, by
        /// Run, after a clean D-192 run with no group open - before
        /// OutsideVerdict adds its words, which say nothing about the close.
        /// </summary>
        private static string CloseAfterTheRun(string reply, IDictionary<string, object> heron,
                                               UIApplication app, Document target, string request,
                                               string chat, HeronRisk risk)
        {
            var ask = CloseAsk.Of(heron);
            if (ask == null || !ask.Asked) return reply;
            if (string.IsNullOrEmpty(reply) || !reply.EndsWith("}", StringComparison.Ordinal))
                return reply;

            Document model;
            var facts = FactsOf(app, target, ask.Named, chat, out model);
            var refused = HeronCloseQuestion.Refusal(facts);
            if (refused != null)
                return WithClose(reply, CloseBlock(facts, false, null, refused.Item1, refused.Item2), null);

            var window = RevitDispatcher.TimeToAnswer();
            if (window.HasValue && window.Value <= TimeSpan.Zero)
            {
                var late = HeronCloseQuestion.Asking(facts.Title, HeronCloseQuestion.TooLate);
                return WithClose(reply, CloseBlock(facts, false, HeronCloseQuestion.TooLate, null, late),
                                 late);
            }

            var unsaved = true;
            try { unsaved = model.IsModified; } catch (Exception) { unsaved = true; }
            var answer = AskToClose(facts, unsaved, Json.ReadString(request, "chatWords"), window);
            var asking = HeronCloseQuestion.Asking(facts.Title, answer);
            HeronApplication.Log("Close box: '" + facts.Title + "' - the modeller answered " + answer + ".");

            if (!HeronCloseQuestion.Closes(answer))
                return WithClose(reply, CloseBlock(facts, false, answer, null, asking), asking);

            // ASKED AGAIN NOW - the box can be up for minutes. The same model,
            // by identity, still open, still not in front, still made here.
            Document now;
            var again = FactsOf(app, target, ask.Named, chat, out now);
            var stillRefused = HeronCloseQuestion.Refusal(again);
            if (stillRefused == null && (now == null || !now.Equals(model)))
                stillRefused = Tuple.Create(HeronCloseQuestion.NotFound, "NOTHING CLOSED. The model "
                    + "answering to '" + ask.Named + "' is not the one you were asked about.");
            if (stillRefused != null)
                return WithClose(reply, CloseBlock(facts, false, answer, stillRefused.Item1,
                                                   asking + " " + stillRefused.Item2), asking);

            // ARTICLE 13: the switches again, as the close begins.
            var off = HeronRunPolicy.Withdrawn(risk, HeronPermissions.Switches(), HeronStop.IsStopped);
            if (off != null)
            {
                var withdrawn = asking + " NOTHING CLOSED: " + off + ".";
                return WithClose(reply, CloseBlock(facts, false, answer, "withdrawn", withdrawn), asking);
            }

            var said = asking;
            var closed = false;
            try
            {
                closed = model.Close(false);
                if (!closed) said += " Revit did not close it - another add-in may have stopped it.";
            }
            catch (Exception ex)
            {
                closed = false;
                said += " Revit would not close it: " + ex.Message;
            }

            // READ BACK, not assumed: nothing open at that file any more.
            if (closed)
            {
                closed = OpenAtPath(app, facts.Path) == null;
                said += closed
                    ? " '" + facts.Title + "' IS CLOSED, and its unsaved changes are gone. Its file at "
                      + facts.Path + " is as it was last saved."
                    : " Revit said it closed, but '" + facts.Title + "' is still open.";
            }
            else
            {
                said += " NOTHING WAS CLOSED - '" + facts.Title + "' is open as it was.";
            }
            if (closed) HeronMadeModels.Forget(facts.Path);

            return WithClose(reply, CloseBlock(facts, closed, answer, null, said), said);
        }

        /// <summary>
        /// Shows the box and returns the modeller's answer. Only the close
        /// link, in time, is HeronCloseQuestion.Closed.
        /// </summary>
        private static string AskToClose(HeronCloseQuestion.Facts facts, bool unsaved,
                                         string chatWords, TimeSpan? window)
        {
            var answerBy = window.HasValue
                ? DateTime.Now.Add(window.Value).ToString("HH:mm", CultureInfo.InvariantCulture)
                : null;

            RevitDispatcher.AwaitingCloseAnswer();

            var result = TaskDialogResult.Cancel;
            var closedByItself = false;
            var clock = Stopwatch.StartNew();
            try
            {
                var box = new TaskDialog(HeronCloseQuestion.BoxTitle(facts.Title))
                {
                    MainInstruction = HeronCloseQuestion.Headline(facts.Title),
                    MainContent = HeronCloseQuestion.Content(chatWords, facts.Title, facts.Path,
                                                             unsaved, answerBy),
                    AllowCancellation = true,
                    CommonButtons = TaskDialogCommonButtons.None,
                };
                box.AddCommandLink(TaskDialogCommandLinkId.CommandLink1,
                    HeronCloseQuestion.CloseLink, HeronCloseQuestion.CloseNote(unsaved));
                box.AddCommandLink(TaskDialogCommandLinkId.CommandLink2,
                    HeronCloseQuestion.KeepOpenLink, HeronCloseQuestion.KeepOpenNote);

                // KEEP IT OPEN IS THE DEFAULT, set once both links exist.
                box.DefaultButton = TaskDialogResult.CommandLink2;

                var title = facts.Title;
                using (var closer = BoxCloser.Start(HeronDeleteQuestion.CloseAfter(window),
                           (kind, text) => HeronCloseQuestion.IsTheBox(kind, text, title)))
                using (HeronDialogWatch.HeronAsks())
                {
                    result = box.Show();
                    closedByItself = closer != null && closer.Closed;
                }
            }
            catch (Exception ex)
            {
                // A box that could not be built or shown is not a yes.
                HeronApplication.Log("The close box could not be built or shown: " + ex.Message);
                result = TaskDialogResult.Cancel;
            }
            clock.Stop();

            var answer = result == TaskDialogResult.CommandLink1
                ? (HeronCloseQuestion.Late(clock.Elapsed, window)
                    ? HeronCloseQuestion.TooLate
                    : HeronCloseQuestion.Closed)
                : result == TaskDialogResult.CommandLink2
                    ? HeronCloseQuestion.KeepOpen
                    : closedByItself
                        ? HeronCloseQuestion.TimedOut
                        : HeronCloseQuestion.BoxClosed;

            // The box is gone, whatever was pressed (row 5b-2376).
            RevitDispatcher.ModellerAnswered(HeronCloseQuestion.Closes(answer));
            return answer;
        }

        /// <summary>
        /// What is true now of the model the chat named: found by its full
        /// path, or else by its exact title (ignoring case), among every open
        /// document - linked ones included, so a link is refused by name.
        /// </summary>
        private static HeronCloseQuestion.Facts FactsOf(UIApplication app, Document target,
                                                        string named, string chat, out Document model)
        {
            model = null;
            var facts = new HeronCloseQuestion.Facts { Named = named };
            var titles = new List<string>();
            var byPath = new List<Document>();
            var byTitle = new List<Document>();
            try
            {
                foreach (Document open in app.Application.Documents)
                {
                    if (open == null) continue;
                    var title = TitleOf(open);
                    var linked = true;
                    try { linked = open.IsLinked; } catch (Exception) { linked = true; }
                    if (!linked) titles.Add(title);
                    var path = PathOf(open);
                    if (path.Length > 0 && SamePath(path, named)) byPath.Add(open);
                    else if (string.Equals(title, named, StringComparison.OrdinalIgnoreCase)) byTitle.Add(open);
                }
            }
            catch (Exception) { }

            var found = byPath.Count > 0 ? byPath : byTitle;
            facts.OpenTitles = titles.Count == 0 ? "(none)" : string.Join(", ", titles);
            facts.Matches = found.Count;
            if (found.Count != 1) return facts;

            model = found[0];
            facts.Title = TitleOf(model);
            facts.Path = PathOf(model);
            try { facts.Linked = model.IsLinked; } catch (Exception) { facts.Linked = true; }
            try { facts.Workshared = model.IsWorkshared; } catch (Exception) { facts.Workshared = true; }
            try
            {
                var active = app.ActiveUIDocument;
                facts.InFront = active != null && active.Document != null && active.Document.Equals(model);
            }
            catch (Exception) { facts.InFront = true; }
            try { facts.HeronWorksIn = target != null && target.Equals(model); }
            catch (Exception) { facts.HeronWorksIn = true; }
            facts.MadeHere = HeronMadeModels.MadeHere(chat, facts.Path);
            facts.MadeInAnotherChat = HeronMadeModels.MadeByAnotherChat(chat, facts.Path);
            return facts;
        }

        /// <summary>The open, unlinked document saved at `path`, or null.</summary>
        private static Document OpenAtPath(UIApplication app, string path)
        {
            if (app == null || string.IsNullOrEmpty(path)) return null;
            try
            {
                foreach (Document open in app.Application.Documents)
                {
                    if (open == null || open.IsLinked) continue;
                    if (SamePath(PathOf(open), path)) return open;
                }
            }
            catch (Exception) { }
            return null;
        }

        /// <summary>The `close` block.</summary>
        private static string CloseBlock(HeronCloseQuestion.Facts facts, bool closed, string answer,
                                         string refused, string said)
        {
            return Json.Obj(Json.Bool("asked", true),
                Json.Str("named", facts.Named),
                Json.Str("document", facts.Title),
                Json.Str("documentPath", string.IsNullOrEmpty(facts.Path) ? null : facts.Path),
                Json.Bool("closed", closed),
                Json.Str("answer", answer),
                Json.Str("refused", refused),
                Json.Str("said", said));
        }

        /// <summary>The reply with the `close` block, and `closeAsking` when the modeller was asked.</summary>
        private static string WithClose(string reply, string block, string asking)
        {
            return reply.Substring(0, reply.Length - 1) + ",\"close\":" + block
                 + (asking == null ? "" : "," + Json.Str("closeAsking", asking)) + "}";
        }
    }
}
