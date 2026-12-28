// Heron-Agent:  none
// Heron-Step:   7
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Heron.Bridge;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// How Heron answers a Revit dialog that opens while one of its jobs is
    /// running - the table, with nothing Revit-shaped in it.
    ///
    /// WHY THERE IS AN ANSWER AT ALL. A modal dialog opened inside a job stops
    /// the job: Revit waits for a click, the job waits for Revit, and the chat
    /// waits for the job. FRAGMENT-ISSUES section 5b row 300, measured
    /// 2026-10-03 on Revit 2024: LOAD_FAMILY given a family saved in a later
    /// release opened Revit's own "saved in a later version" dialog, and the
    /// chat read unknown_outcome, then revit_busy, then still_running for over
    /// 90 seconds until somebody closed it by hand. HeronDialogWatch answers
    /// it instead, from this table.
    ///
    /// WHY THE ANSWER IS ALWAYS "NO" UNLESS A ROW SAYS OTHERWISE. A dialog is
    /// Revit asking the person a question, and the person is not there - only
    /// a job is. Answering OK or Yes would decide the change on the owner's
    /// behalf (Article 7): "Duplicate Types" during a view transfer is exactly
    /// that question, and an automatic OK would choose whose types win - which
    /// is why its row came only with the owner's answer (D-228). So a
    /// dialog no row names is answered Cancel, or Close if Revit will not take
    /// Cancel, and the run FAILS - the job's transaction group is rolled back
    /// and the modeller is told what Revit asked, in Revit's words.
    ///
    /// A ROW NEEDS A DIALOGID REVIT REALLY REPORTED and a run that showed the
    /// answer is right: the ids are not published, and a guessed id is a row
    /// that never matches - or worse, matches something else. Every dialog met
    /// is recorded on the reply with its id, so the rows come from real runs
    /// (NEEDS-CHECKING group EL). The table held none until D-228: "Duplicate
    /// Types", whose id a Revit 2020 run reported (row 5b-2075) and whose
    /// answer - this project's types - the owner gave on issue #910.
    ///
    /// THE NUMBERS ARE REVIT'S. TaskDialogResult is None=0, Ok=1, Cancel=2,
    /// Retry=4, Yes=6, No=7, Close=8, CommandLink1..4=1001..1004 on all eight
    /// releases - read with `tools/api-surface --members TaskDialogResult`,
    /// not from memory - and a message box answers with the same Windows
    /// result codes.
    /// </summary>
    internal static class HeronDialogRule
    {
        internal const int Ok = 1;
        internal const int Cancel = 2;
        internal const int Retry = 4;
        internal const int Yes = 6;
        internal const int No = 7;
        internal const int Close = 8;

        /// <summary>One row: the answers to try, in order, and what follows.</summary>
        internal sealed class Answer
        {
            /// <summary>Tried in order until Revit accepts one.</summary>
            internal readonly int[] Codes;

            /// <summary>Whether meeting this dialog stops the job and rolls it back.</summary>
            internal readonly bool FailsRun;

            /// <summary>
            /// The run that showed this answer is right - model, release,
            /// date. Null only for the default, which needs none because it
            /// decides nothing.
            /// </summary>
            internal readonly string Evidence;

            internal Answer(int[] codes, bool failsRun, string evidence)
            {
                Codes = codes ?? new int[0];
                FailsRun = failsRun;
                Evidence = evidence;
            }
        }

        /// <summary>
        /// A dialog no row names: Cancel, then Close, and the job fails.
        ///
        /// NOT No. "No" is not a refusal everywhere - "Save changes? No"
        /// throws work away. Cancel and Close are the only two answers that
        /// mean "do not do what you were about to do" on every dialog.
        /// </summary>
        internal static readonly Answer Unknown = new Answer(new[] { Cancel, Close }, true, null);

        /// <summary>
        /// Revit's "Duplicate Types" box in a copy between projects - the
        /// DialogId a real run reported (row 5b-2075).
        /// </summary>
        internal const string DuplicateTypes = "Dialog_Revit_PasteSimilarSymbolsPaste";

        /// <summary>
        /// Rows keyed by Revit's DialogId, compared exactly. A row is added
        /// only with a DialogId a real run reported - see the class summary.
        /// Problem() says what a row must carry, and the test host holds every
        /// row here to it.
        ///
        /// ONE ROW, D-228 (the owner's answer on issue #910, 2026-12-03, rows
        /// 5b-1429 and 5b-2075): Duplicate Types is answered OK - "use this
        /// project's types", the box's one answer other than Cancel - and the
        /// copy goes on to Keep or Discard. It is the same standing answer the
        /// ambient need `duplicateTypes` gives a card that passes it to its
        /// CopyPasteOptions; this row gives it to a copy that does not - the
        /// PROVEN copy tools, whose code is not changed. If Revit will not
        /// take OK, nothing is answered and the job stops as before.
        /// </summary>
        private static readonly Dictionary<string, Answer> Rows =
            new Dictionary<string, Answer>(StringComparer.Ordinal)
            {
                {
                    DuplicateTypes,
                    new Answer(new[] { Ok }, false,
                        "DialogId reported 2026-11-27 on Revit 2020 (build 20191106_1200), "
                        + "INSERT_VIEWS_FROM_FILE into 'Night Rig 1126' from 'Night OU21.rvt' "
                        + "(row 5b-2075); the answer, this project's types, is the owner's - "
                        + "issue #910, 2026-12-03, D-228. OK itself not yet run in Revit "
                        + "(NEEDS-CHECKING Group SF, SF7)")
                },
            };

        /// <summary>The answer for one DialogId. Never null.</summary>
        internal static Answer For(string dialogId)
        {
            Answer row;
            if (!string.IsNullOrEmpty(dialogId) && Rows.TryGetValue(dialogId, out row) && row != null)
                return row;
            return Unknown;
        }

        /// <summary>Every row, for the test host to check.</summary>
        internal static IEnumerable<KeyValuePair<string, Answer>> All
        {
            get { return Rows; }
        }

        /// <summary>
        /// Cancel and Close: the two answers that decline. Everything else -
        /// Ok, Yes, Retry, No, a command link - picks something.
        /// </summary>
        internal static bool Declines(int code)
        {
            return code == Cancel || code == Close;
        }

        /// <summary>
        /// What is wrong with a row, or null when it may stand.
        ///
        /// A row that declines and fails the run is the default with a name,
        /// and is always allowed. A row that picks an answer, or that lets the
        /// job carry on, is a decision made for the owner - so it must name
        /// the run that showed it is right.
        /// </summary>
        internal static string Problem(string dialogId, Answer row)
        {
            if (string.IsNullOrEmpty(dialogId)) return "a row with no DialogId can never match";
            if (row == null) return "row '" + dialogId + "' has no answer";
            if (row.Codes.Length == 0) return "row '" + dialogId + "' tries no answer at all";

            var decides = !row.FailsRun;
            foreach (var code in row.Codes)
                if (!Declines(code)) decides = true;

            if (decides && string.IsNullOrEmpty(row.Evidence))
            {
                return "row '" + dialogId + "' answers for the owner - it picks an answer or lets "
                     + "the job go on - and names no run that showed that is right";
            }
            return null;
        }

        /// <summary>
        /// The word a caller sends to leave a dialog to the default - declined,
        /// and the job stops. What a card's `absent:` says for such a need.
        /// </summary>
        internal const string CallerLeavesIt = "none";

        /// <summary>
        /// A dialog whose answer is the CALLER's to give, for one job (D-145).
        ///
        /// NOT A ROW OF THE TABLE ABOVE. A row answers every job the same way,
        /// for the owner, and so needs a run that showed the answer is right.
        /// This is a question with two right answers, and which one is wanted
        /// is the caller's - "rename the views as well?" - so the caller says
        /// it, in a request value a card declares with `dialog:` beside it.
        /// Heron picks nothing: no word, no answer, and the default stands.
        ///
        /// CLOSED, AND EACH ENTRY NAMES WHERE ITS ID WAS SEEN. A card cannot
        /// name a dialog that is not here - the run is refused before it
        /// starts - so no fragment can declare its way past the decline.
        /// </summary>
        internal sealed class CallerChoice
        {
            /// <summary>The words a caller may send, lower case, each with Revit's answer.</summary>
            internal readonly IDictionary<string, int> Words;

            /// <summary>The run in which Revit reported this DialogId.</summary>
            internal readonly string Evidence;

            internal CallerChoice(IDictionary<string, int> words, string evidence)
            {
                Words = words ?? new Dictionary<string, int>();
                Evidence = evidence;
            }
        }

        private static readonly Dictionary<string, CallerChoice> CallerChoices =
            new Dictionary<string, CallerChoice>(StringComparer.Ordinal)
            {
                // "Would you like to rename corresponding views?" - raised when
                // a level's name is written. Yes renames the plan and ceiling
                // views that carry the old name; No renames the level alone.
                // Left to the default it is declined and the job is rolled back.
                {
                    "TaskDialog_Confirm_Level_Rename",
                    new CallerChoice(
                        new Dictionary<string, int>(StringComparer.Ordinal) { { "yes", Yes }, { "no", No } },
                        "Kerala house design, Revit 2020, 2026-10-19 - SET_PARAMETER_VALUES_BY_ID "
                        + "renaming Level 1 to Ground Floor met it and was rolled back (FRAGMENT-ISSUES 5b-1221)")
                },
            };

        /// <summary>Every dialog a caller may answer, for the test host to check.</summary>
        internal static IEnumerable<KeyValuePair<string, CallerChoice>> CallerChoicesAll
        {
            get { return CallerChoices; }
        }

        /// <summary>
        /// Revit's answer for the word a caller sent for one dialog: 0 when the
        /// caller left it (`none`, or nothing), so the default stands. A
        /// dialog no entry names, or a word it does not take, sets problem
        /// and returns 0 - the caller's run is then refused before it starts.
        /// </summary>
        internal static int CallerAnswer(string dialogId, string word, out string problem)
        {
            problem = null;
            CallerChoice choice;
            if (string.IsNullOrEmpty(dialogId) || !CallerChoices.TryGetValue(dialogId, out choice) || choice == null)
            {
                problem = "the card names dialog '" + (dialogId ?? "") + "', which is not one a caller may "
                        + "answer - Heron declines it, and this card needs fixing (D-145)";
                return 0;
            }

            var said = (word ?? "").Trim().ToLowerInvariant();
            if (said.Length == 0 || said == CallerLeavesIt) return 0;

            int code;
            if (choice.Words.TryGetValue(said, out code)) return code;

            var words = new List<string>(choice.Words.Keys);
            words.Sort(StringComparer.Ordinal);
            problem = "'" + (word ?? "").Trim() + "' is not an answer to it - say "
                    + string.Join(" or ", words.ToArray()) + ", or leave it out";
            return 0;
        }
    }

    /// <summary>
    /// Every Revit dialog one job met, and what Heron answered - the record
    /// and the sentences, proved without Revit by
    /// tests/Heron.DialogNote.TestHost.
    ///
    /// HeronFailureNote's shape, for the same reason: this file names no
    /// Autodesk type, so the test host links it BY SOURCE and there is one
    /// copy of what the reply says. HeronDialogWatch reads the dialog, asks
    /// HeronDialogRule, and records the result here.
    /// </summary>
    internal sealed class HeronDialogNote
    {
        /// <summary>
        /// What the job that met a refused dialog left behind - each a
        /// different sentence, because each is a different thing to do next.
        /// </summary>
        internal enum Outcome
        {
            /// <summary>
            /// A fragment read: no transaction was open, and RevitFragment
            /// counted the model before and after it and found it unchanged.
            /// Only reached after that count - FRAGMENT-ISSUES row 5b-350 is a
            /// read that reported Revit's refusal and still left an element.
            /// </summary>
            ReadOnly,

            /// <summary>
            /// A job below MODIFY that nothing counted - one of Heron's own
            /// operations, turned into the refusal by Attach. It is not one
            /// that changes the model, and that is all that can be said: the
            /// sentence says so rather than claim a measurement (row 5b-350).
            /// </summary>
            ReadUncounted,

            /// <summary>Revit reported the group rolled back.</summary>
            RolledBack,
            /// <summary>
            /// D-192: an Admin or Publish job that works only outside the model
            /// it was aimed at, run with no group open there. RevitFragment
            /// counted that model before and after it and found it unchanged;
            /// what the job did outside it before the dialog stands, and no
            /// rollback takes it back.
            /// </summary>
            OutsideOnly,

            /// <summary>The rollback was asked for and Revit did not report it.</summary>
            RollbackUnconfirmed,

            /// <summary>
            /// The job wrote and nothing rolled it back - a write path that
            /// does not check the watch. None does today; the dispatcher says
            /// this rather than claim an undo nobody asked for.
            /// </summary>
            NotUndone,
        }

        /// <summary>One dialog, as Revit showed it and as Heron answered it.</summary>
        internal sealed class Met
        {
            internal string Id;         // Revit's DialogId; "" when it gave none
            internal string Kind;       // task dialog, message box, dialog
            internal string Message;    // Revit's words, one line; "" when the kind has none
            internal string Posted;     // for one with no words: what Revit posted last before it; else ""
            internal int Answer;        // the code Revit accepted; 0 when it accepted none
            internal bool FailsRun;
        }

        /// <summary>
        /// How much of Revit's message one entry keeps. A dialog can carry a
        /// whole report, and the reply is one line on a pipe.
        /// </summary>
        internal const int MessageLimit = 400;

        private readonly List<Met> _met = new List<Met>();

        internal IList<Met> Dialogs { get { return _met.AsReadOnly(); } }

        /// <summary>Every dialog met while the job was armed.</summary>
        internal int Count { get { return _met.Count; } }

        /// <summary>Every dialog Revit let Heron answer.</summary>
        internal int Answered { get; private set; }

        /// <summary>
        /// Whether the job must stop: a dialog whose row fails the run, or
        /// one Revit would not let Heron answer at all - that one is still on
        /// screen, and a job that carried on would be reporting around it.
        /// </summary>
        internal bool Refused { get; private set; }

        /// <summary>How many of the messages Revit posted a dialog without words is given.</summary>
        internal const int PostedSaid = 5;

        private string _posted = "";

        /// <summary>
        /// What Revit posted at the transaction it is ending now, each already
        /// "the error ..." or "the warning ...". ONLY THE LAST ONE IS KEPT, and
        /// an empty list forgets the one before: words from an earlier step
        /// are not what a later box is about. MORE says Revit had others.
        /// </summary>
        internal void Heard(IEnumerable<string> posted, bool more)
        {
            var kept = new List<string>();
            if (posted != null)
            {
                foreach (var one in posted)
                {
                    var words = Words(one);
                    if (words.Length == 0 || kept.Contains(words)) continue;
                    if (kept.Count == PostedSaid) { more = true; break; }
                    kept.Add(words);
                }
            }
            _posted = string.Join(", ", kept.ToArray()) + (kept.Count > 0 && more ? " and more" : "");
        }

        /// <summary>
        /// Record one dialog. `answer` is the code Revit ACCEPTED - 0 when it
        /// took none of them.
        /// </summary>
        internal void Add(string id, string kind, string message, int answer, bool failsRun)
        {
            var met = new Met
            {
                Id = id ?? "",
                Kind = string.IsNullOrEmpty(kind) ? "dialog" : kind,
                Message = Words(message),
                Answer = answer,
                FailsRun = failsRun,
            };
            met.Posted = met.Message.Length == 0 ? _posted : "";
            _posted = "";
            _met.Add(met);
            if (answer != 0) Answered++;
            if (failsRun || answer == 0) Refused = true;
        }

        /// <summary>The name of an answer code, for a person to read.</summary>
        internal static string AnswerName(int code)
        {
            switch (code)
            {
                case 0: return "none - Revit would not take an answer";
                case HeronDialogRule.Ok: return "OK";
                case HeronDialogRule.Cancel: return "Cancel";
                case HeronDialogRule.Retry: return "Retry";
                case HeronDialogRule.Yes: return "Yes";
                case HeronDialogRule.No: return "No";
                case HeronDialogRule.Close: return "Close";
            }
            return "code " + code.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// The dialogs that stopped the job, in Revit's words, every one.
        /// Empty when none did.
        /// </summary>
        internal string RefusedSentence()
        {
            var stopped = new List<Met>();
            foreach (var met in _met)
                if (met.FailsRun || met.Answer == 0) stopped.Add(met);
            if (stopped.Count == 0) return "";

            var parts = new List<string>(stopped.Count);
            foreach (var met in stopped)
            {
                var text = new StringBuilder();
                // NOT "WITH NO TEXT" (issue #2203): Revit hands over the words of a task
                // dialog and a message box alone. A warning window had words the
                // modeller could read, and the reply said it had none.
                //
                // AND WHAT REVIT POSTED JUST BEFORE IT, when it posted anything
                // (row 5b-2363): it may be the same words, and is said as no more
                // than that - Revit does not say what the box is showing, and
                // these can be an earlier step's.
                text.Append(met.Message.Length > 0
                    ? "\"" + met.Message + "\""
                    : "a " + met.Kind + " whose words Revit did not give Heron, "
                      + (met.Posted.Length == 0
                            ? "so they are not known here"
                            : "but Revit posted this before it, which may be what it said: " + met.Posted));
                text.Append(" (").Append(met.Kind);
                text.Append(met.Id.Length == 0 ? ", no id" : ", id " + met.Id);
                text.Append(met.Answer == 0
                    ? ", which Revit would not let Heron close - it is still open in Revit"
                    : ", answered " + AnswerName(met.Answer));
                text.Append(')');
                parts.Add(text.ToString());
            }

            var one = stopped.Count == 1;
            return "Revit showed " + (one ? "a dialog" : stopped.Count.ToString(CultureInfo.InvariantCulture) + " dialogs")
                 + " while this ran, and Heron would not answer " + (one ? "it" : "them")
                 + " for you: " + string.Join("; ", parts.ToArray()) + ".";
        }

        /// <summary>
        /// The refusal for a job a dialog stopped, as the error the reply
        /// carries. `job` names it - "'load-family'", or "This job".
        /// </summary>
        internal string Refusal(string job, Outcome outcome)
        {
            var told = (string.IsNullOrEmpty(job) ? "This job" : job) + " stopped. " + RefusedSentence();

            switch (outcome)
            {
                case Outcome.ReadOnly:
                    // NOT "ONLY READS": opening a model, showing a view and
                    // selecting come this way too, and they stand (row 5b-2296).
                    told += " This job does not change the model, and Heron counted the model before "
                          + "and after it, so nothing in the model was changed. A model it had opened, "
                          + "or a view or a selection it had shown, stays as it is.";
                    break;
                case Outcome.ReadUncounted:
                    told += " This job is not one that changes the model, so nothing in it should "
                          + "have changed - Heron did not count the model around it, so that is "
                          + "not measured.";
                    break;
                case Outcome.RolledBack:
                    told += " The whole job was rolled back, so the model is exactly as it was.";
                    break;
                case Outcome.OutsideOnly:
                    told += " This job works only outside the model it was aimed at, and Heron "
                          + "counted that model before and after it, so nothing in it was changed. "
                          + "What it did outside the model before the dialog - a file written, a "
                          + "document made or opened - stands.";
                    break;
                case Outcome.RollbackUnconfirmed:
                    told += " Heron asked Revit to roll the job back and Revit did not report that "
                          + "it had, so THE MODEL MAY STILL HOLD PART OF THIS CHANGE. Check it before "
                          + "saving.";
                    break;
                default:
                    told += " The job had already finished and nothing undid it, so WHATEVER IT DID "
                          + "MAY STILL BE IN THE MODEL. Check it before saving. To take it back, open "
                          + "Revit's Undo list first and undo it only if this job is at the top: "
                          + "otherwise Undo takes back your own earlier work. If that does not bring "
                          + "everything back, you can close the model without saving, but then "
                          + "everything you have not saved since the last save is lost too.";
                    break;
            }

            told += " If the dialog needs an answer, do this step in Revit yourself, where you can "
                  + "give it.";

            // Each code spelled out in its own call: tests/test_failure_analysis.py
            // finds the codes the add-in can produce by reading Json.Error calls,
            // and holds mcp/server/heron_failure.py to every one.
            return outcome == Outcome.ReadOnly || outcome == Outcome.ReadUncounted
                || outcome == Outcome.RolledBack || outcome == Outcome.OutsideOnly
                ? Json.Error("dialog_refused", told)
                : Json.Error("dialog_unconfirmed", told);
        }

        /// <summary>How many of the tool's own values the sentence below names.</summary>
        internal const int ValuesSaid = 12;

        /// <summary>
        /// The refusal, with WHAT THE TOOL ITSELF HAD READ after it - row
        /// 5b-2296. A declined dialog replaced the whole answer: opening a model
        /// Revit asked a question about answered "stopped" and nothing else,
        /// though the tool had seen the model open. The dialog comes first and
        /// it stays a refusal; the rest is said to be perhaps only part, because
        /// the tool ran on past a question nobody answered.
        ///
        /// In the message, which every chat side prints, and whole as
        /// `cardAnswer`, for one that reads it. Never under the names an answer
        /// uses, so a stopped job's values are never taken for one.
        /// </summary>
        /// <param name="refusal">Refusal's own reply.</param>
        /// <param name="answer">The tool's answer as Report writes it, or null.</param>
        /// <param name="values">Its plain values by name, or null.</param>
        /// <param name="threw">What the tool threw, or null.</param>
        internal static string WithCardAnswer(string refusal, string answer,
                                              IList<KeyValuePair<string, string>> values, string threw)
        {
            var code = Json.ReadString(refusal, "error");
            var message = Json.ReadString(refusal, "message");
            if (code == null || message == null || Json.Error(code, message) != refusal) return refusal;

            var read = new List<string>();
            if (values != null)
                for (var i = 0; i < values.Count && i < ValuesSaid; i++)
                    read.Add(values[i].Key + ": " + Words(values[i].Value));
            if (read.Count > 0)
            {
                message += " WHAT THE TOOL ITSELF HAD READ, which may be only part of its answer - "
                    + string.Join("; ", read)
                    + (values.Count > read.Count
                        ? "; and " + (values.Count - read.Count).ToString(CultureInfo.InvariantCulture) + " more" : "")
                    + ".";
            }
            if (!string.IsNullOrEmpty(threw)) message += " The tool then ended with: " + threw;
            return Json.Error(code, message, string.IsNullOrEmpty(answer) ? null : "\"cardAnswer\": " + answer);
        }

        /// <summary>
        /// The reply as it leaves Revit, with the dialogs the job met on it.
        ///
        /// NOTHING IS ADDED WHEN NONE WAS MET, so every reply from a job no
        /// dialog interrupted reads exactly as it did. A reply that came back
        /// a SUCCESS from a job a dialog stopped - a path that does not check
        /// the watch - is turned into the refusal here: a job below MODIFY is
        /// said not to change the model, never measured to (a fragment read
        /// makes its own refusal after the count, so it is never this one),
        /// and a write is told plainly that nothing undid it.
        /// </summary>
        internal static string Attach(string response, HeronDialogNote note, bool writes)
        {
            if (note == null || note.Count == 0) return response;
            if (string.IsNullOrEmpty(response) || !response.EndsWith("}", StringComparison.Ordinal))
                return response;

            if (note.Refused && Json.ReadString(response, "error") == null)
                response = note.Refusal("This job", writes ? Outcome.NotUndone : Outcome.ReadUncounted);

            var listed = new List<string>(note.Count);
            foreach (var met in note._met)
            {
                listed.Add(Json.Obj(Json.Str("id", met.Id),
                                    Json.Str("kind", met.Kind),
                                    Json.Str("message", met.Message),
                                    Json.Str("postedBefore", met.Posted),
                                    Json.Str("answer", AnswerName(met.Answer)),
                                    Json.Bool("stoppedTheJob", met.FailsRun || met.Answer == 0)));
            }

            return response.Substring(0, response.Length - 1)
                 + ", " + Json.Num("dialogsAnswered", note.Answered)
                 + ", " + Json.Arr("dialogs", listed) + "}";
        }

        /// <summary>
        /// Revit's words as one bounded line: control characters dropped,
        /// every run of white space one space.
        /// </summary>
        private static string Words(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";

            var kept = new StringBuilder(Math.Min(text.Length, MessageLimit + 1));
            var space = false;
            foreach (var c in text)
            {
                if (char.IsWhiteSpace(c)) { space = kept.Length > 0; continue; }
                if (char.IsControl(c)) continue;
                if (space) { kept.Append(' '); space = false; }
                if (kept.Length >= MessageLimit) { kept.Append('…'); break; }
                kept.Append(c);
            }
            return kept.ToString();
        }
    }
}
