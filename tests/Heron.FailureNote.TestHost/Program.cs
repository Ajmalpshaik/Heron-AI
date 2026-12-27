// Heron-Agent:  none
// Heron-Step:   7
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  test
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using System.Globalization;
using Heron.Bridge;
using Heron.Revit.Addin;

namespace Heron.FailureNote.TestHost
{
    /// <summary>
    /// The fragment write path's failure rule, checked without Revit.
    ///
    /// Until 2026-09-23 a fragment that wrote had NO failure handling: every
    /// warning and every error Revit posted at commit went to Revit's own
    /// handling, and for an error that handling offers resolutions - one of
    /// which can be to delete the elements involved. RevitFragment now reads
    /// what Revit posts and asks HeronFailureNote what to do. That judgement,
    /// and the sentence the modeller reads, are what this checks; whether
    /// Revit then does what it is told is the PC's to prove.
    ///
    /// THE SEVERITY NUMBERS BELOW ARE REVIT'S, read out of every release's
    /// RevitAPI.dll with `tools/api-surface --members FailureSeverity`:
    /// None=0, Warning=1, Error=2, DocumentCorruption=3, on all eight. The
    /// production call passes `(int)FailureSeverity.Warning` itself, so these
    /// are the values the checks have to be about, not a copy the code uses.
    ///
    /// AND THE COUNT'S WAY TO THE AUDIT LINE (FRAGMENT-ISSUES section 5b, row
    /// 159): the dismissed count leaves on the reply as `warnings`, and the
    /// dispatcher keeps it only through Json.ReadLong - linked here by source
    /// from Heron.Bridge, which never references Revit. Section 11.
    /// </summary>
    internal static class Program
    {
        private const int None = 0;
        private const int Warning = 1;
        private const int Error = 2;
        private const int DocumentCorruption = 3;

        private static int _checks;
        private static readonly List<string> Failures = new List<string>();

        private static void Check(bool condition, string what)
        {
            _checks++;
            Console.WriteLine((condition ? "  ok    " : "  FAIL  ") + what);
            if (!condition) Failures.Add(what);
        }

        private static List<HeronFailureNote.Posted> Batch(params HeronFailureNote.Posted[] posted)
        {
            return new List<HeronFailureNote.Posted>(posted);
        }

        private static HeronFailureNote.Posted Said(int severity, string text, int elements)
        {
            return new HeronFailureNote.Posted(severity, text, elements);
        }

        /// <summary>A failure that names its elements, as RevitFragment reads one (row 5b-1889).</summary>
        private static HeronFailureNote.Posted Named(int severity, string text, params string[] ids)
        {
            return new HeronFailureNote.Posted(severity, text, ids.Length, new List<string>(ids));
        }

        /// <summary>
        /// A fragment write's reply, in the shape RevitFragment writes it: a
        /// Report answer, then WithVerdict's fields spliced on before the
        /// closing brace. The fragment output named `warnings` is deliberate.
        /// </summary>
        private static string Reply(HeronFailureNote said)
        {
            var answer = Json.Ok(
                Json.Str("ran", "duct-offset"),
                Json.Str("document", "Project1"),
                "\"provides\":{" + Json.Str("warnings", "7") + "}",
                Json.Num("providesCount", 1));

            var listed = new List<string>();
            foreach (var one in said.Dismissed) listed.Add(HeronFailureNote.Listed(one));

            return answer.Substring(0, answer.Length - 1)
                 + "," + Json.Bool("applied", true)
                 + "," + Json.Bool("rolledBack", false)
                 + "," + Json.Num("warnings", said.DismissedCount)
                 + "," + Json.Arr("warningsDismissed", listed)
                 + "," + Json.Str("verdict", "Applied. " + said.DismissedSentence()) + "}";
        }

        private static string Shown(long? value)
        {
            return value.HasValue ? value.Value.ToString(CultureInfo.InvariantCulture) : "null";
        }

        private static HeronTableRows Csv(string text)
        {
            return HeronTableRows.Read("none", " C:/walls.csv ", path =>
            {
                Check(path == "C:/walls.csv", "the path is trimmed, as the tool trims it");
                return new System.IO.StringReader(text);
            });
        }

        /// <summary>
        /// Issues #2174 and #2175: the walls came in a CSV, which is a text, so
        /// the run counted as given nothing and the answer named no wall and no row.
        /// </summary>
        private static void NamedInATable()
        {
            Console.WriteLine();
            Console.WriteLine("13b. a table's elements are given too, each with its row (issues #2174, #2175)");
            var file = Csv("\uFEFFElementId,Unconnected Height,Comments\r\n901,3000,\r\n902,3000,\"two\nlines, and a \"\"quote\"\"\"\r\n"
                           + "\r\n ,,\r\n\"905\",2400,\r\n902,2500,x");
            Check(string.Join(",", file.Ids) == "901,902,905" && !file.More,
                  "each id once, in the file's order, the heading left out - " + string.Join(",", file.Ids));
            Check(file.RowOf("901") == "row 2 of the file" && file.RowOf("905") == "row 6 of the file"
                  && file.RowOf("902") == "rows 3, 7 of the file" && file.RowOf("71") == "" && file.RowOf(null) == "",
                  "a row is the spreadsheet's own number: the heading is row 1, an empty row counts, and a line end "
                  + "inside a cell does not - " + file.RowOf("901") + ", " + file.RowOf("902") + ", " + file.RowOf("905"));

            var note = new HeronFailureNote();
            note.RollsBack(null, Batch(new HeronFailureNote.Posted(Error, "Manually placed curtain grid lines are outside.", 2,
                new List<string> { "71", "72" }, null, new Dictionary<string, string> { { "71", "Curtain Wall Grids" } })), Warning);
            Check(string.Join(",", note.Unowned(file.Ids)) == "71,72",
                  "what Revit names that the run was not given is what is looked for");
            var says = note.GivenSentence(file.Ids, false, file.RowOf,
                new[] { "905" }, true,
                new Dictionary<string, string> { { "905", "Walls \"Curtain Wall 1\"" } });
            Check(says == "Of the 3 elements this run was given, what Revit names belongs to element id "
                          + "905 - Walls \"Curtain Wall 1\", row 6 of the file.",
                  "THE ISSUE'S OWN CASE: the wall and its row, where Revit named two grid lines - \"" + says + "\"");
            Check(note.GivenSentence(file.Ids, false, file.RowOf, new string[0])
                      .StartsWith("Revit does not say which of the 3 elements", StringComparison.Ordinal)
                  && note.GivenSentence(file.Ids, true, file.RowOf, new[] { "905" })
                      .StartsWith("Heron looked for the first 3 elements", StringComparison.Ordinal),
                  "with no owner found, or with more given than were looked at, it is not guessed");
            Check(note.GivenSentence(file.Ids, false, file.RowOf, new[] { "901", "905" }, false)
                      == "Of the 3 elements this run was given, some of what Revit names belongs to element ids "
                         + "901, row 2 of the file, 905, row 6 of the file.",
                  "two that own it are both named, and what is not accounted for is not claimed");

            var direct = new HeronFailureNote();
            direct.RollsBack(null, Batch(new HeronFailureNote.Posted(Error, "Too low.", 1,
                new List<string> { "902" }, null, null)), Warning);
            Check(direct.GivenSentence(file.Ids, false, file.RowOf)
                      == "Of the 3 elements this run was given, Revit names element id 902, rows 3, 7 of the file."
                  && direct.Unowned(file.Ids).Count == 0,
                  "one Revit names itself has its rows too, and nothing is looked for");

            Func<string, System.IO.TextReader> never = path => { throw new System.IO.IOException("held by Excel"); };
            var rows = HeronTableRows.Read("901|u|Mark|a|b;902|u|Mark|a|b%3Bc; ;901|u|Comments||x", "none", never);
            Check(string.Join(",", rows.Ids) == "901,902" && rows.RowOf("901") == "rows 1, 3 of the table",
                  "the same for rows sent as text - " + rows.RowOf("901"));
            Check(HeronTableRows.Read("key=Mark|in=Walls;A1|Comments|x", null, never).Ids.Count == 0,
                  "rows found by a value name no ids, and none is made up");
            Check(HeronTableRows.Read("none", "C:/gone.csv", never).Ids.Count == 0
                  && HeronTableRows.Read(null, " NONE ", never).Ids.Count == 0
                  && HeronTableRows.Read("901|u|a|b|c", "C:/walls.csv", never).Ids.Count == 0,
                  "a file that cannot be read, none, and both at once give nothing - and never throw");

            var many = new System.Text.StringBuilder("Id,Mark\n");
            for (var i = 0; i < 30000; i++) many.Append(i + 1000).Append(",x\n");
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var big = Csv(many.ToString());
            Check(big.More && big.Ids.Count == HeronTableRows.MostRows && clock.ElapsedMilliseconds < 2000,
                  "thirty thousand rows are read to " + big.Ids.Count + " and said to be more - "
                  + clock.ElapsedMilliseconds + " ms");
            var wide = Csv("Id,Mark\n901," + new string('x', HeronTableRows.MostText + 10) + "\n902,y");
            Check(wide.More && !wide.Ids.Contains("902"), "and so is a file with one enormous cell");
        }

        private static int Main()
        {
            Console.WriteLine("A fragment write never leaves a failure to Revit's own handling");
            Console.WriteLine();

            // 1. WARNINGS ONLY: dismissed, counted, and nothing refused.
            var note = new HeronFailureNote();
            var back = note.RollsBack(null, Batch(
                Said(Warning, "Duct is slightly off axis and may cause inaccuracies.", 1),
                Said(Warning, "Duct is slightly off axis and may cause inaccuracies.", 2),
                Said(Warning, "Elements have duplicate 'Mark' values.", 2)), Warning);
            Check(!back, "a batch of warnings only is KEPT - no rollback");
            Check(note.DismissedCount == 3, "all three are counted as dismissed (" + note.DismissedCount + ")");
            Check(note.RefusedCount == 0, "and nothing is refused");
            Check(note.Dismissed.Count == 2, "the same words twice are ONE entry, not two (" + note.Dismissed.Count + ")");
            Check(note.Dismissed[0].Times == 2 && note.Dismissed[0].Elements == 3,
                  "and that entry says 2 times, 3 elements - " + note.Dismissed[0].Times + " times, "
                  + note.Dismissed[0].Elements + " elements");

            var sentence = note.DismissedSentence();
            Check(sentence.StartsWith("Revit raised 3 warnings", StringComparison.Ordinal),
                  "the sentence says how many were raised: \"" + sentence + "\"");
            Check(sentence.Contains("\"Duct is slightly off axis and may cause inaccuracies.\" (2 times, 3 elements)"),
                  "it QUOTES what Revit said, with how often and how many elements");
            Check(sentence.Contains("\"Elements have duplicate 'Mark' values.\" (2 elements)"),
                  "and quotes the second kind too");
            Check(sentence.Contains("removes the message, not its cause"),
                  "and says a dismissed warning is still true about the model");
            Check(note.RefusedSentence() == "", "a run nothing was refused in adds no refusal words");

            // 2. AN ERROR AMONG WARNINGS: the whole batch rolls back, and NO
            // warning is dismissed - they are judged together, before any is
            // touched, which is the move path's order as well.
            note = new HeronFailureNote();
            back = note.RollsBack(null, Batch(
                Said(Warning, "Highlighted walls overlap.", 2),
                Said(Error, "Can't keep elements joined.", 2),
                Said(Warning, "Highlighted walls overlap.", 2)), Warning);
            Check(back, "one error among warnings ROLLS BACK");
            Check(note.DismissedCount == 0, "and dismisses NONE of the warnings beside it (" + note.DismissedCount + ")");
            Check(note.RefusedCount == 1 && note.Refused[0].Text == "Can't keep elements joined.",
                  "the error is what is recorded as refused");
            var refusal = note.RefusedSentence();
            Check(refusal == "Revit would not let it through: \"Can't keep elements joined.\" (2 elements).",
                  "the refusal quotes Revit's own words: \"" + refusal + "\"");
            Check(note.DismissedSentence() == "", "and there is nothing dismissed to report");

            // 3. EVERY SEVERITY THAT IS NOT A PLAIN WARNING ROLLS BACK -
            // including the one above Error that the move path once missed
            // (FRAGMENT-ISSUES 5b row 10), and values Revit has not got.
            foreach (var severity in new[] { DocumentCorruption, Error, None, 4, 99, -1 })
            {
                note = new HeronFailureNote();
                Check(note.RollsBack(null, Batch(Said(severity, "something", 0)), Warning),
                      "severity " + severity + " rolls back - only an exact Warning is ever dismissed");
                Check(note.DismissedCount == 0, "  and is never counted as dismissed");
            }

            // 4. NOTHING POSTED IS NOT A FAILURE.
            note = new HeronFailureNote();
            Check(!note.RollsBack(null, Batch(), Warning) && !note.RollsBack(null, null, Warning),
                  "an empty or missing batch keeps the transaction");
            Check(note.DismissedCount == 0 && note.RefusedCount == 0 && note.DismissedSentence() == "",
                  "and a clean run gains no words at all");

            // 5. THE STEP IS KEPT. A warning a setup step raised is not the
            // fragment's, and the reader must be able to tell them apart.
            note = new HeronFailureNote();
            note.RollsBack("create-line", Batch(Said(Warning, "Line is slightly off axis.", 1)), Warning);
            note.RollsBack(null, Batch(Said(Warning, "Line is slightly off axis.", 1)), Warning);
            Check(note.Dismissed.Count == 2, "the same words from a setup step and from the fragment are two entries");
            Check(note.DismissedSentence().Contains("(1 element, in setup step 'create-line')"),
                  "and the setup step is named in the sentence: \"" + note.DismissedSentence() + "\"");

            // 6. NOTHING IS DROPPED PAST THE QUOTE LIMIT. It is counted and
            // said to exist - the reply carries every one.
            note = new HeronFailureNote();
            var many = new List<HeronFailureNote.Posted>();
            for (var i = 1; i <= HeronFailureNote.Quoted + 3; i++)
                many.Add(Said(Warning, "Warning number " + i + ".", 0));
            note.RollsBack(null, many, Warning);
            sentence = note.DismissedSentence();
            Check(note.Dismissed.Count == HeronFailureNote.Quoted + 3,
                  "every distinct warning is kept for the reply (" + note.Dismissed.Count + ")");
            Check(sentence.Contains("\"Warning number " + HeronFailureNote.Quoted + ".\"")
                  && !sentence.Contains("\"Warning number " + (HeronFailureNote.Quoted + 1) + ".\""),
                  "the sentence quotes the first " + HeronFailureNote.Quoted + " and no more");
            Check(sentence.Contains("and 3 more kinds, listed with this answer"),
                  "and says how many it did not quote: \"" + sentence + "\"");

            // ...BUT WHAT STOPPED A JOB IS NEVER CUT SHORT. A refusal has no
            // list beside it to carry the rest, so every one is quoted.
            note = new HeronFailureNote();
            many = new List<HeronFailureNote.Posted>();
            for (var i = 1; i <= HeronFailureNote.Quoted + 3; i++)
                many.Add(Said(Error, "Error number " + i + ".", 0));
            note.RollsBack(null, many, Warning);
            refusal = note.RefusedSentence();
            Check(refusal.Contains("\"Error number " + (HeronFailureNote.Quoted + 3) + ".\"")
                  && !refusal.Contains("more kind"),
                  "every error that stopped the job is quoted, the last included");

            // 7. EMPTY WORDS ARE NOT QUOTED AS NOTHING.
            note = new HeronFailureNote();
            note.RollsBack(null, Batch(Said(Error, "  ", 0)), Warning);
            Check(note.RefusedSentence().Contains("(Revit gave no description)"),
                  "an error with no words says so, rather than quoting an empty string");

            // 8. A WARNING THAT COULD NOT BE DISMISSED is taken back out of the
            // dismissed count and recorded with what was refused - the caller
            // rolls the job back rather than leave it to Revit.
            note = new HeronFailureNote();
            note.RollsBack(null, Batch(Said(Warning, "Stubborn warning.", 1), Said(Warning, "Easy warning.", 0)), Warning);
            note.CouldNotDismiss(null, "Stubborn warning.", 1, "the failure has not been properly initialized");
            Check(note.DismissedCount == 1 && note.Dismissed.Count == 1 && note.Dismissed[0].Text == "Easy warning.",
                  "the stubborn warning is no longer counted as dismissed (" + note.DismissedCount + ")");
            Check(note.RefusedCount == 1 && note.RefusedSentence().Contains(
                      "a warning Heron could not dismiss: Stubborn warning. (the failure has not been properly initialized)"),
                  "and is reported as the reason for the rollback, with Revit's reason: \"" + note.RefusedSentence() + "\"");

            // 9. A LIST REVIT WOULD NOT HAND OVER is a rollback with a reason.
            note = new HeronFailureNote();
            note.Unreadable("setup one", "the accessor is inactive");
            Check(note.RefusedCount == 1 && note.RefusedSentence().Contains("could not be read (the accessor is inactive)"),
                  "an unreadable failure list is recorded, with why: \"" + note.RefusedSentence() + "\"");

            // 10. SINGULAR AND PLURAL, because "1 warnings" is how a reader
            // learns not to trust the rest of the sentence.
            note = new HeronFailureNote();
            note.RollsBack(null, Batch(Said(Warning, "Only one.", 0)), Warning);
            sentence = note.DismissedSentence();
            Check(sentence.StartsWith("Revit raised 1 warning while", StringComparison.Ordinal)
                  && sentence.Contains("dismissed it rather"),
                  "one warning reads as one: \"" + sentence + "\"");

            // 11. WHAT REVIT RAISED REACHES THE AUDIT LINE - FRAGMENT-ISSUES
            // section 5b row 159. The dispatcher reads `warnings` off the
            // reply with Json.ReadLong; ReadString answers null for a number,
            // which is why the trail never had it. The reply is built here by
            // the same writers, in the same order, as RevitFragment's
            // WithVerdict - including a fragment output that happens to be
            // called `warnings`, which is nested under `provides` and must not
            // be what the audit line reads.
            note = new HeronFailureNote();
            note.RollsBack(null, Batch(
                Said(Warning, "Duct is slightly off axis and may cause inaccuracies.", 1),
                Said(Warning, "Duct is slightly off axis and may cause inaccuracies.", 2),
                Said(Warning, "Elements have duplicate 'Mark' values.", 2)), Warning);
            var reply = Reply(note);
            Check(Json.ReadLong(reply, "warnings") == 3,
                  "the audit reader takes the reply's own warning count, 3 - got "
                  + Shown(Json.ReadLong(reply, "warnings")));
            Check(Json.ReadString(reply, "warnings") == null,
                  "which ReadString cannot: a number is not a string to it, the gap the row names");
            Check(Json.ReadLong(Reply(new HeronFailureNote()), "warnings") == 0,
                  "a clean write reads 0, a fact - not null");
            Check(Json.ReadLong(Json.Error("operation_failed", "Revit would not let it through."),
                                "warnings") == null,
                  "a refusal carries no count, and none is invented for it");
            Check(Json.ReadLong(Json.Ok(Json.Str("ran", "x")), "warnings") == null,
                  "nor is one for a reply that never had the field - a read");

            // The reader's own edges, so a count is never rounded, guessed or
            // found somewhere it is not.
            Check(Json.ReadLong("{\"warnings\": \"3\"}", "warnings") == null,
                  "a string that spells a number is not a number");
            foreach (var notWhole in new[] { "3.0", "3.5", "1e3", "+3", "-", "true", "null", "[3]", "{\"n\": 3}", "3 4" })
            {
                Check(Json.ReadLong("{\"warnings\": " + notWhole + "}", "warnings") == null,
                      "`" + notWhole + "` is not read as a whole number");
            }
            Check(Json.ReadLong("{\"warnings\": 9223372036854775808}", "warnings") == null,
                  "one past the largest long is refused, not wrapped");
            Check(Json.ReadLong("{" + Json.Num("warnings", long.MaxValue) + "}", "warnings") == long.MaxValue,
                  "the largest long Num writes reads back whole");
            Check(Json.ReadLong("{\"warnings\": -2}", "warnings") == -2,
                  "a minus sign is kept");
            Check(Json.ReadLong("{ \"a\" : [1, {\"warnings\": 5}] , \"warnings\" :\t4 }", "warnings") == 4,
                  "whitespace is stepped over, and a key nested in an earlier value is not a match");
            Check(Json.ReadLong("{\"a\": {\"warnings\": 5}}", "warnings") == null,
                  "a key found only inside a nested value is absent at the top");
            Check(Json.ReadLong("{\"warnings\": 1, \"warnings\": 2}", "warnings") == 1,
                  "the first match wins, as it does for ReadString");
            Check(Json.ReadLong("[{\"warnings\": 1}]", "warnings") == null
                  && Json.ReadLong("", "warnings") == null
                  && Json.ReadLong(null, "warnings") == null
                  && Json.ReadLong("{\"warnings\": 1}", null) == null,
                  "no object, no document or no key reads as null");

            // A REFUSAL AFTER A ROLLBACK SAYS WHETHER IT HELD - 5b row 1559,
            // 2026-11-20. Json.Error with fields, Json.HasKey and
            // Json.WithRollback: pure text, run here.
            var plain = Json.Error("fragment_threw", "It threw.");
            Check(Json.Error("fragment_threw", "It threw.", new string[0]) == plain,
                  "an error given no fields is the plain error, byte for byte");
            var carried = Json.Error("still_running", "Still going.",
                                     Json.Str("workflow", "wf-1"), null, "");
            Check(carried == "{\"ok\": false, \"error\": \"still_running\", \"message\": \"Still going.\", \"workflow\": \"wf-1\"}",
                  "an error carries its fields after the code and the message, and skips an empty one: " + carried);
            Check(Json.ReadString(carried, "workflow") == "wf-1"
                  && Json.ReadString(carried, "error") == "still_running",
                  "and every field reads back");

            var held = Json.WithRollback(plain, 1, true, true);
            Check(held == "{\"ok\": false, \"error\": \"fragment_threw\", \"message\": \"It threw.\", \"rolledBack\": true, \"rollbackReported\": true}",
                  "a refusal after a rollback that held says so in two fields: " + held);
            var notHeld = Json.WithRollback(plain, 2, false, true);
            Check(notHeld.EndsWith("\"rolledBack\": false, \"rollbackReported\": true}", StringComparison.Ordinal),
                  "one that did not hold says rolledBack false - it is never read as held");
            Check(Json.WithRollback(plain, 0, true, true) == plain,
                  "a job that asked for no rollback is unchanged");
            var answered = Json.Ok(Json.Num("moved", 3));
            Check(Json.WithRollback(answered, 1, false, false) == answered,
                  "an answer that is not a refusal is unchanged");
            var already = Json.Error("x", "y", Json.Bool("rolledBack", false));
            Check(Json.WithRollback(already, 1, true, true) == already,
                  "a refusal that already says is unchanged - its writer knew more than the tally");
            var spelled = Json.Error("x", "\"rolledBack\": true", Json.Str("inner", "{\"rolledBack\": true}"));
            Check(Json.WithRollback(spelled, 1, false, false).EndsWith("\"rolledBack\": false, \"rollbackReported\": false}", StringComparison.Ordinal),
                  "the key spelled inside a string is not the key");
            Check(Json.HasKey("{\"a\": {\"rolledBack\": true}, \"b\": 1}", "rolledBack") == false
                  && Json.HasKey("{\"a\": [1, 2], \"rolledBack\": null}", "rolledBack")
                  && !Json.HasKey("not json", "rolledBack") && !Json.HasKey(null, "a"),
                  "HasKey answers the outermost object only, and false for what does not parse");

            // A REFUSAL FROM A JOB THAT WORKS OUTSIDE THE MODEL SAYS WHAT
            // STANDS - 5b row 1933, 2026-11-21. Json.WithOutsideStands: pure
            // text, run here; RevitFragment.OutsideStood decides when to ask.
            const string mark = "What it did outside";
            const string stands = "What it did outside the model still stands.";
            var stopped = Json.Error("ran_too_long", "It ran too long. Heron rolled the whole job back.");
            var marked = Json.WithOutsideStands(stopped, false, stands, mark);
            Check(Json.ReadString(marked, "message") == "It ran too long. Heron rolled the whole job back. " + stands
                  && marked.EndsWith("\"outsideStands\": true}", StringComparison.Ordinal)
                  && !Json.HasKey(marked, "ranOutsideTheModel"),
                  "a refusal after a group's rollback says the outside work stands, in its message and in outsideStands: " + marked);
            Check(marked.StartsWith("{\"ok\": false, ", StringComparison.Ordinal)
                  && Json.ReadString(marked, "error") == "ran_too_long"
                  && Json.WithRollback(marked, 1, true, true).EndsWith("\"rolledBack\": true, \"rollbackReported\": true}", StringComparison.Ordinal),
                  "and it is still the add-in's own refusal, so the dispatcher still adds whether the rollback held");
            var noGroup = Json.WithOutsideStands(
                Json.Error("stopped_mid_run", "Stopped. What it did outside the model before it was stopped stands."),
                true, stands, mark);
            Check(Json.ReadString(noGroup, "message") == "Stopped. What it did outside the model before it was stopped stands."
                  && noGroup.EndsWith("\"outsideStands\": true, \"ranOutsideTheModel\": true}", StringComparison.Ordinal),
                  "a job with no group says so in ranOutsideTheModel, and a message that already says it is not said twice: " + noGroup);
            Check(Json.WithOutsideStands(answered, false, stands, mark) == answered,
                  "an answer that is not a refusal is unchanged - a verdict says it for itself");
            var told = Json.Error("x", "y", Json.Bool("outsideStands", false));
            Check(Json.WithOutsideStands(told, true, stands, mark) == told,
                  "a refusal that already says is unchanged - its writer knew more");
            var awkward = Json.WithOutsideStands(Json.Error("fragment_threw", "a \"quoted\" } brace"), false, stands, mark);
            Check(Json.ReadString(awkward, "message") == "a \"quoted\" } brace " + stands,
                  "a message with quotes and braces in it is kept whole: " + awkward);

            // A RUN RECORD STAMPED WITH ITS UNDO - 5b row 1163. Json.Set keeps
            // one top-level key, the latest, and every other field whole.
            var record = Json.Obj(Json.Num("record", 1), Json.Str("workflow", "wf-1"),
                                  "\"reply\": " + Json.Ok(Json.Str("verdictKind", "kept"),
                                                         Json.Str("note", "a } and a \"quote\"")));
            var undone = Json.Set(record, "undo", Json.Obj(Json.Str("state", "undone"), Json.Str("at", "T1")));
            Check(undone == record.Substring(0, record.Length - 1)
                            + ", \"undo\": {\"state\": \"undone\", \"at\": \"T1\"}}",
                  "a record is stamped at its end, every field kept whole: " + undone);
            var redone = Json.Set(undone, "undo", Json.Obj(Json.Str("state", "redone"), Json.Str("at", "T2")));
            Check(redone.Split(new[] { "\"undo\":" }, StringSplitOptions.None).Length == 2
                  && redone.EndsWith("\"undo\": {\"state\": \"redone\", \"at\": \"T2\"}}", StringComparison.Ordinal),
                  "stamped again, it holds the latest only - one undo key, not two: " + redone);
            Check(Json.ReadString(redone, "workflow") == "wf-1"
                  && Json.ReadString(Json.Set(redone, "x", "1"), "workflow") == "wf-1",
                  "and the fields before it still read back");
            Check(Json.Set("{}", "undo", "1") == "{\"undo\": 1}"
                  && Json.Set("not json", "undo", "1") == "not json"
                  && Json.Set("{\"a\": 1", "undo", "1") == "{\"a\": 1"
                  && Json.Set(record, "undo", null) == record,
                  "an empty object takes it, and what does not parse is returned unchanged");

            // 12. EACH WARNING NAMES ITS ELEMENTS - FRAGMENT-ISSUES row
            // 5b-1889, issue #1112. Seen 2026-11-19 on Revit 2020: "Line in
            // Sketch is slightly off axis" (4 elements) from three
            // CREATE_FAMILY_FORMS calls, counted and not tied to any form.
            note = new HeronFailureNote();
            note.RollsBack(null, Batch(Named(Warning, "Line in Sketch is slightly off axis and may cause inaccuracies.",
                                             "352621", "352622")), Warning);
            note.RollsBack(null, Batch(Named(Warning, "Line in Sketch is slightly off axis and may cause inaccuracies.",
                                             "352622", "352630")), Warning);
            var offAxis = note.Dismissed.Count == 1 ? note.Dismissed[0] : null;
            Check(offAxis != null && string.Join(",", offAxis.Ids.ToArray()) == "352621,352622,352630",
                  "a warning keeps each element it named ONCE, in the order first named - "
                  + (offAxis == null ? "no entry" : string.Join(",", offAxis.Ids.ToArray())));
            Check(offAxis != null && offAxis.Times == 2 && offAxis.Elements == 4,
                  "and its count is as before: 2 times, 4 elements, repeats included");
            sentence = note.DismissedSentence();
            Check(sentence.Contains("(2 times, 4 elements, element ids 352621, 352622, 352630)"),
                  "the sentence says WHICH elements: \"" + sentence + "\"");
            var entry = offAxis == null ? "" : HeronFailureNote.Listed(offAxis);
            Check(entry == "{\"text\": \"Line in Sketch is slightly off axis and may cause inaccuracies.\", "
                         + "\"times\": 2, \"elements\": 4, \"step\": null, "
                         + "\"elementIds\": [\"352621\", \"352622\", \"352630\"]}",
                  "and the reply's entry lists them as strings, as every Heron answer prints an id: " + entry);

            // ...and one id reads as one, a setup step still named after it.
            note = new HeronFailureNote();
            note.RollsBack("sketch", Batch(Named(Warning, "Line is slightly off axis.", "1001")), Warning);
            Check(note.DismissedSentence().Contains("(1 element, element id 1001, in setup step 'sketch')"),
                  "one id is \"element id\", and the setup step is still named: \"" + note.DismissedSentence() + "\"");

            // A WARNING WHOSE IDS COULD NOT BE READ reads exactly as before -
            // no empty list, no new words. Blank ids are not ids.
            note = new HeronFailureNote();
            note.RollsBack(null, Batch(Said(Warning, "Elements have duplicate 'Mark' values.", 2),
                                       Named(Warning, "Highlighted lines overlap.", " ", "")), Warning);
            Check(note.DismissedSentence().Contains("\"Elements have duplicate 'Mark' values.\" (2 elements)")
                  && !note.DismissedSentence().Contains("element id"),
                  "a warning with no ids read is quoted as before: \"" + note.DismissedSentence() + "\"");
            Check(HeronFailureNote.Listed(note.Dismissed[0]) == "{\"text\": \"Elements have duplicate 'Mark' values.\", "
                  + "\"times\": 1, \"elements\": 2, \"step\": null}"
                  && note.Dismissed.Count == 2 && note.Dismissed[1].Ids.Count == 0
                  && !HeronFailureNote.Listed(note.Dismissed[1]).Contains("elementIds"),
                  "and its reply entry carries no elementIds at all; blank ids are dropped");

            // MANY IDS: the sentence names the first few and counts the rest;
            // the reply lists more, and counts what it left out. None dropped.
            note = new HeronFailureNote();
            var lots = new List<string>();
            for (var i = 1; i <= HeronFailureNote.IdsListed + 7; i++) lots.Add((5000 + i).ToString(CultureInfo.InvariantCulture));
            note.RollsBack(null, Batch(Named(Warning, "Too many.", lots.ToArray())), Warning);
            var tooMany = note.Dismissed[0];
            sentence = note.DismissedSentence();
            Check(tooMany.Ids.Count == HeronFailureNote.IdsListed + 7,
                  "every id is kept (" + tooMany.Ids.Count + ")");
            Check(sentence.Contains("element ids 5001, 5002, 5003, 5004, 5005 and "
                                    + (HeronFailureNote.IdsListed + 7 - HeronFailureNote.IdsQuoted) + " more)"),
                  "the sentence names the first " + HeronFailureNote.IdsQuoted + " and counts the rest: \"" + sentence + "\"");
            entry = HeronFailureNote.Listed(tooMany);
            Check(entry.Contains("\"" + (5000 + HeronFailureNote.IdsListed) + "\"]")
                  && !entry.Contains("\"" + (5000 + HeronFailureNote.IdsListed + 1) + "\"")
                  && entry.EndsWith("\"elementIdsMore\": 7}", StringComparison.Ordinal),
                  "the reply lists the first " + HeronFailureNote.IdsListed + " and says 7 more: ..."
                  + entry.Substring(Math.Max(0, entry.Length - 60)));

            // WHAT STOPPED A JOB NAMES ITS ELEMENTS TOO, and a warning that
            // could not be dismissed takes its ids with it.
            note = new HeronFailureNote();
            note.RollsBack(null, Batch(Named(Error, "Can't keep elements joined.", "77", "78")), Warning);
            Check(note.RefusedSentence() == "Revit would not let it through: \"Can't keep elements joined.\" "
                                            + "(2 elements, element ids 77, 78).",
                  "a refusal names the elements Revit refused: \"" + note.RefusedSentence() + "\"");
            note = new HeronFailureNote();
            note.RollsBack(null, Batch(Named(Warning, "Stubborn warning.", "9"), Said(Warning, "Easy warning.", 0)), Warning);
            note.CouldNotDismiss(null, "Stubborn warning.", 1, new List<string> { "9" }, "not initialized");
            Check(note.DismissedCount == 1 && note.Dismissed.Count == 1
                  && note.RefusedSentence().Contains("(not initialized)\" (1 element, element id 9)"),
                  "a warning Heron could not dismiss takes its id to the refusal: \"" + note.RefusedSentence() + "\"");

            // THE REPLY BUILT FROM THEM still reads as section 11 says.
            note = new HeronFailureNote();
            note.RollsBack(null, Batch(Named(Warning, "Line is slightly off axis.", "1", "2")), Warning);
            reply = Reply(note);
            Check(Json.ReadLong(reply, "warnings") == 1
                  && reply.Contains("\"warningsDismissed\": [{\"text\": \"Line is slightly off axis.\", \"times\": 1, "
                                    + "\"elements\": 2, \"step\": null, \"elementIds\": [\"1\", \"2\"]}]"),
                  "the reply carries the ids inside warningsDismissed, and its count as before");

            // WHAT THE ELEMENTS ARE, AND WHICH ONE CAUSED IT (issue #2174). Seven
            // heights from a table were refused together, naming two bare ids.
            Console.WriteLine();
            Console.WriteLine("13. a refusal says what each element is, and which of those given it names");
            note = new HeronFailureNote();
            note.RollsBack(null, Batch(new HeronFailureNote.Posted(Error, "Constraints are not satisfied.", 2,
                new List<string> { "71", "72" }, new List<string> { "905" },
                new Dictionary<string, string> { { "71", "Grids \"A\"" }, { "905", "Walls \"Wall 1\"" } })), Warning);
            Check(note.RefusedSentence() == "Revit would not let it through: \"Constraints are not satisfied.\" "
                      + "(2 elements, element ids 71 - Grids \"A\", 72, Revit names beside it element id 905 - Walls \"Wall 1\").",
                  "each id with its category and name, and the ones Revit names beside them: \"" + note.RefusedSentence() + "\"");
            Check(note.GivenSentence(new[] { "901", "902", "905" })
                      == "Of the 3 elements this run was given, Revit names element id 905 - Walls \"Wall 1\".",
                  "the one the run was given is picked out: \"" + note.GivenSentence(new[] { "901", "902", "905" }) + "\"");
            Check(note.GivenSentence(new[] { "901", "902" })
                      == "Revit does not say which of the 2 elements this run was given caused it: "
                         + "run it again for a few at a time to find the one.",
                  "and when none of them is named it says that, and how to find it - never a guess");
            Check(note.GivenSentence(new[] { "901", "905" }, true)
                      == "Of the more than 2 elements this run was given, Revit names element id 905 - Walls \"Wall 1\"."
                  && note.GivenSentence(new[] { "901", "902" }, true).StartsWith(
                      "Heron looked for the first 2 elements this run was given", StringComparison.Ordinal)
                  && !note.GivenSentence(new[] { "901", "902" }, true).Contains("does not say"),
                  "a list too long to be compared whole never gives its cut length as the number, nor says "
                  + "Revit does not name one: \"" + note.GivenSentence(new[] { "901", "902" }, true) + "\"");
            var unread = new HeronFailureNote();
            unread.Unreadable(null, "the accessor is inactive");
            Check(unread.ListUnread && !note.ListUnread
                  && unread.GivenSentence(new[] { "901", "902" }).StartsWith(
                      "Heron could not read which elements Revit named", StringComparison.Ordinal),
                  "and when Heron could not read Revit's list, it does not say that Revit gave no name: \""
                  + unread.GivenSentence(new[] { "901", "902" }) + "\"");
            Check(note.GivenSentence(null) == "" && note.GivenSentence(new[] { "905" }) == ""
                  && new HeronFailureNote().GivenSentence(new[] { "1", "2" }) == "",
                  "nothing is added for a run given one element or none, or when nothing was refused");

            NamedInATable();

            // MANY THOUSANDS OF WARNINGS (row 5b-2344). Measured here, not
            // assumed: a list searched for each id grows with the square of it.
            Console.WriteLine();
            Console.WriteLine("14. a job of many thousands of warnings is noted in moments");
            var storm = new List<HeronFailureNote.Posted>();
            for (var i = 0; i < 40000; i++)
                storm.Add(Named(Warning, i % 2 == 0 ? "Elements overlap." : "Warning kind " + i,
                                (i * 2).ToString(CultureInfo.InvariantCulture),
                                (i * 2 + 1).ToString(CultureInfo.InvariantCulture)));
            note = new HeronFailureNote();
            var clock = System.Diagnostics.Stopwatch.StartNew();
            note.RollsBack(null, storm, Warning);
            clock.Stop();
            Check(note.DismissedCount == 40000 && note.Dismissed.Count == 20001
                  && note.Dismissed[0].Ids.Count == 40000,
                  "40,000 warnings of 20,001 kinds, every one counted and every id kept");
            Check(clock.ElapsedMilliseconds < 3000,
                  "in " + clock.ElapsedMilliseconds + " ms, under three seconds");

            // TWO ENTRIES THAT PRINT THE SAME (row 5b-2344): both are sent.
            Console.WriteLine();
            Console.WriteLine("15. two entries of one name are both sent, told apart");
            var taken = new HashSet<string>();
            Check(Json.FreshKey(taken, "Level 1", "11") == "Level 1"
                  && Json.FreshKey(taken, "Level 1", "12") == "Level 1 [id 12]"
                  && Json.FreshKey(taken, "Level 1", null) == "Level 1 (2)"
                  && Json.FreshKey(taken, "Level 1", null) == "Level 1 (3)"
                  && Json.FreshKey(taken, "Level 1", "12") == "Level 1 [id 12] (2)"
                  && Json.FreshKey(taken, "Level 2", "13") == "Level 2" && taken.Count == 6,
                  "the first keeps its name, the next is told by its id, or numbered: " + string.Join(", ", taken));

            Console.WriteLine();
            if (Failures.Count > 0)
            {
                Console.WriteLine("FAILED - " + Failures.Count + " of " + _checks);
                return 1;
            }
            Console.WriteLine("PASSED - " + _checks + " checks. Only a plain warning is ever dismissed,");
            Console.WriteLine("everything else rolls back, and what Revit said reaches the reader.");
            return 0;
        }
    }
}
