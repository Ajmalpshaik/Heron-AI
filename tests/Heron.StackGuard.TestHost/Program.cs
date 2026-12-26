// Heron-Agent:  none
// Heron-Step:   14
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Scripting;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Scripting;
using Heron.Core;
using Heron.Revit.Addin;

namespace Heron.StackGuard.TestHost
{
    /// <summary>Stands in for Revit's class of the same name, and writes down what it was asked for.</summary>
    public sealed class RevitCommandId
    {
        internal static readonly List<string> Asked = new List<string>();

        public static RevitCommandId LookupCommandId(string name)
        {
            Asked.Add(name ?? "(null)");
            return new RevitCommandId();
        }
    }

    /// <summary>
    /// Runs HeronStackGuard over the WHOLE fragment library and checks the
    /// three things that decide whether it is safe to deploy.
    ///
    /// It is deliberately not a unit test over invented snippets. The guard's
    /// risk is not that it mishandles a case somebody thought of - it is that
    /// it changes the meaning of one of 372 real fragments that work today.
    /// So the input is the library itself.
    ///
    /// SINCE 2026-10-17 IT ALSO HOLDS THE RUN CLOCK (D-129): over the library,
    /// that every loop and every body asks the clock and that the rewrite adds
    /// nothing but its two calls and the braces a one-statement loop body
    /// needs; and then, with invented snippets after all, because the claim
    /// is about a script that will not stop, that a guarded runaway IS stopped
    /// within its deadline - caught or not - and that a stop asked for while
    /// it runs stops it too.
    /// </summary>
    internal static class Program
    {
        private const string GuardCall = "EnsureSufficientExecutionStack";

        // The exact statements HeronStackGuard injects, as it writes them.
        private const string GuardStatement =
            "global::System.Runtime.CompilerServices.RuntimeHelpers.EnsureSufficientExecutionStack();";
        private const string ClockStatement = "global::Heron.Revit.Addin.HeronRunClock.Check();";

        // What it puts after a tool's own refusal (issue #2266), so the token
        // comparison can take that out too. Built from HeronToolRefusal.Key:
        // a guard writing any other key fails here and in Refusals().
        private static readonly string RefusalMark =
            "{ Data = { [\"" + HeronToolRefusal.Key + "\"] = true } }";

        private static int _checks;
        private static readonly List<string> Failures = new List<string>();

        private static void Check(bool condition, string what)
        {
            _checks++;
            if (!condition) Failures.Add(what);
        }

        private static string RepoRoot()
        {
            // Walk up from the binary until the library is underneath. Not
            // built from a constant, because the output folder depth changes
            // with the target framework.
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                if (Directory.Exists(Path.Combine(dir.FullName, "brain", "fragments")))
                    return dir.FullName;
                dir = dir.Parent;
            }
            throw new DirectoryNotFoundException(
                "Could not find brain/fragments above " + AppContext.BaseDirectory);
        }

        private static int Main(string[] args)
        {
            string root;
            try { root = RepoRoot(); }
            catch (Exception failure)
            {
                Console.WriteLine("FAILED before it began: " + failure.Message);
                return 1;
            }

            var library = Path.Combine(root, "brain", "fragments");
            var sources = Directory
                .GetFiles(library, "fragment.cs", SearchOption.AllDirectories)
                .OrderBy(p => p, StringComparer.Ordinal)
                .ToList();

            // A SEPARATE QUESTION, ASKED SEPARATELY, so the guard's own run
            // below - and tests/test_stack_guard.py, which reads it - is
            // exactly what it was.
            if (args != null && args.Contains("--symbols"))
                return Symbols(sources);

            Console.WriteLine("Heron stack guard, against the real library");
            Console.WriteLine(new string('=', 62));
            Console.WriteLine();
            Console.WriteLine("  fragments found: " + sources.Count);
            Console.WriteLine();

            if (sources.Count == 0)
            {
                // A sweep that finds nothing must never report success. The
                // repository has been bitten by a pattern that could not see
                // what was there; this is the same failure wearing a different
                // hat.
                Console.WriteLine("FAILED: no fragment.cs found under " + library);
                return 1;
            }

            var guardedCount = 0;
            var loopCount = 0;
            var loopFragments = 0;
            var options = new CSharpParseOptions(kind: SourceCodeKind.Script);

            foreach (var path in sources)
            {
                var name = Path.GetFileName(Path.GetDirectoryName(
                    Path.GetDirectoryName(Path.GetDirectoryName(path))) ?? path);
                var source = File.ReadAllText(path);
                var guarded = HeronStackGuard.Apply(source);

                // 1. LINE NUMBERS SURVIVE. Compile() tells the reader to
                //    subtract a prologue offset to find the line in
                //    fragment.cs, so a rewriter that adds a line makes every
                //    error message point one line wrong - and only for
                //    fragments that happen to contain a lambda, which is the
                //    worst kind of inconsistency to debug.
                Check(CountLines(source) == CountLines(guarded),
                      name + ": line count changed ("
                      + CountLines(source) + " -> " + CountLines(guarded) + ")");

                // 2. IT STILL PARSES, and introduces no diagnostic the
                //    original did not already have. Compared as a SET
                //    difference rather than a count, for the reason
                //    gates.yml already compares failing suites that way: a
                //    total hides a new problem arriving beside a fixed one.
                var before = Diagnostics(source, options);
                var after = Diagnostics(guarded, options);
                var added = after.Except(before).ToList();
                Check(added.Count == 0,
                      name + ": rewriting introduced " + added.Count
                      + " diagnostic(s): " + string.Join("; ", added.Take(2)));

                // 3. WHERE THERE IS A BLOCK-BODIED LAMBDA, THE GUARD IS IN
                //    IT. This is the check that would have caught taking the
                //    original idea unexamined - its rewriter skips lambdas,
                //    and lambdas are the only shape a fragment has.
                if (HasBlockBodiedAnonymousFunction(source, options))
                {
                    guardedCount++;
                    Check(guarded.Contains(GuardCall),
                          name + ": has a block-bodied lambda and was NOT guarded");
                }

                // 4. EVERY LOOP IS CHECKED (D-129). Read off the guarded tree
                //    rather than the rewriter, so a loop shape the rewriter
                //    forgot is found here: each loop's body is a block whose
                //    FIRST statement is the clock's check, and each body the
                //    stack guard enters carries it straight after the guard.
                var loops = Loops(source, options).Count;
                if (loops > 0) loopFragments++;
                loopCount += loops;
                var guardedTree = CSharpSyntaxTree.ParseText(guarded, options).GetRoot();
                var unasked = Loops(guardedTree)
                    .Where(body => !StartsWith(body, ClockStatement, 0))
                    .ToList();
                Check(unasked.Count == 0,
                      name + ": " + unasked.Count + " loop(s) do not ask the clock first - at "
                      + string.Join(", ", unasked.Take(3).Select(Where)));
                Check(Loops(guardedTree).Count == loops,
                      name + ": the rewrite changed how many loops there are");
                var bare = Bodies(guardedTree)
                    .Where(body => !(StartsWith(body, GuardStatement, 0)
                                     && StartsWith(body, ClockStatement, 1)))
                    .ToList();
                Check(bare.Count == 0,
                      name + ": " + bare.Count + " lambda or method body(ies) do not ask the "
                      + "clock on entry - at " + string.Join(", ", bare.Take(3).Select(Where)));

                // 5. AND IT ADDS NOTHING ELSE. With its two statements taken
                //    out, the guarded code is the original token for token,
                //    plus one pair of braces for each loop whose body was one
                //    statement. So nothing a fragment wrote can mean anything
                //    different - the only new code is the two calls - which
                //    is what a compile gate that never sees the rewrite has
                //    to be able to lean on (D-28; see D-129's limits).
                string drift;
                var braces = AddedBraces(source, guarded, options, out drift);
                var oneStatement = Loops(source, options).Count(body => !(body is BlockSyntax));
                Check(drift == null,
                      name + ": the rewrite changed the fragment's own code - " + drift);
                Check(drift != null || braces == 2 * oneStatement,
                      name + ": expected one pair of braces for each of " + oneStatement
                      + " one-statement loop body(ies), found " + braces + " brace(s)");
            }

            Console.WriteLine("  fragments with a block-bodied lambda: " + guardedCount);
            Console.WriteLine("  loops found: " + loopCount + ", in " + loopFragments
                              + " fragments - every one asks the clock");
            Console.WriteLine("  checks run: " + _checks);
            Console.WriteLine();

            // The clock must be reached by the library too, for the reason
            // the guard must: correct and never fired protects nothing.
            Check(loopCount > 0,
                  "NOT ONE loop was found in the library, so 'every loop is checked' "
                  + "checked nothing. Check the shapes Loops() reads.");

            RunClock();
            Console.WriteLine();
            KeptScripts();
            Console.WriteLine();

            Refusals(sources);
            Console.WriteLine();

            Presses();
            Console.WriteLine();

            References();
            Imports();
            Console.WriteLine();

            // The guard must actually be reached by the library as it stands.
            // A rewriter that is correct and never fires protects nothing, and
            // would pass every check above.
            Check(guardedCount > 0,
                  "NOT ONE fragment was guarded - the rewriter never fires, so it "
                  + "protects nothing. Check the shapes it visits.");

            if (Failures.Count == 0)
            {
                Console.WriteLine("PASSED - " + _checks + " checks, "
                                  + sources.Count + " fragments, "
                                  + guardedCount + " carrying a guard, "
                                  + loopCount + " loops asking the clock.");
                Console.WriteLine();
                Console.WriteLine("What this does NOT say: that a guarded fragment "
                                  + "survives runaway recursion in front of Revit,");
                Console.WriteLine("or that a runaway loop there is stopped and rolled back "
                                  + "while Revit stays responsive.");
                Console.WriteLine("Those need a model and are NEEDS-CHECKING's to hold "
                                  + "(J9, and Group EZ).");
                return 0;
            }

            Console.WriteLine("FAILED - " + Failures.Count + " of " + _checks + ":");
            foreach (var failure in Failures.Take(25))
                Console.WriteLine("  " + failure);
            if (Failures.Count > 25)
                Console.WriteLine("  ... and " + (Failures.Count - 25) + " more");
            return 1;
        }

        /// <summary>
        /// The release symbols a fragment is compiled with, for the release
        /// THIS host was built for (FRAGMENT-ISSUES row 5b-181).
        ///
        /// Two lines are for tests/test_fragment_symbols.py to read, and it
        /// holds them against Directory.Build.props and the library:
        ///   defined: what HeronFragmentSymbols read back from this build
        ///   changed: the fragments Roslyn now reads differently on this
        ///            release than it did with no symbols
        /// Everything else is checked here and reported the way the guard's
        /// run reports - a FAIL line each, and exit 1 if any.
        /// </summary>
        private static int Symbols(List<string> sources)
        {
            Console.WriteLine("Heron fragment release symbols, for the release this host was built for");
            Console.WriteLine(new string('=', 62));
            Console.WriteLine();

            var defined = HeronFragmentSymbols.Defined;
            var header = HeronFragmentSymbols.Header;
            Console.WriteLine("defined: " + string.Join(";", defined));

            // 1. ONE RELEASE. A build defines REVIT<year> for the release it
            //    is for and no other; none means the helper missed this
            //    release, two means it read a symbol it should not have.
            var years = defined.Where(s => Regex.IsMatch(s, "^REVIT[0-9]{4}$")).ToList();
            Check(years.Count == 1,
                  "exactly one REVIT<year> symbol is defined - got " + years.Count
                  + " (" + string.Join(", ", years) + ")");
            var release = years.Count > 0 ? years[0] : "REVIT0000";

            // 2. THE HEADER IS ONE #define EACH AND THEN #line 1, and nothing
            //    else - anything more is text Roslyn compiles as the fragment.
            var expected = string.Concat(defined.Select(s => "#define " + s + "\n"))
                           + (defined.Count > 0 ? "#line 1\n" : "");
            Check(header == expected,
                  "the header is one #define per symbol and then #line 1 - got "
                  + header.Replace("\n", "\\n"));

            // 3. THE ROW'S OWN CLAIM, RUN RATHER THAN READ: a one-line #if
            //    script answers differently with the header and without. The
            //    "without" half is what every fragment got before this fix.
            foreach (var symbol in defined)
            {
                var probe = "#if " + symbol + "\ntrue\n#else\nfalse\n#endif\n";
                var withSymbols = Evaluate(HeronFragmentSymbols.Prepend(probe));
                var withoutSymbols = Evaluate(probe);
                Check(withSymbols == true,
                      "`#if " + symbol + "` is TRUE in a script given the header - got "
                      + Said(withSymbols));
                Check(withoutSymbols == false,
                      "`#if " + symbol + "` is false in a script given nothing, which is "
                      + "the add-in before this fix - got " + Said(withoutSymbols));
            }

            // And it does not over-define: another release's symbol stays
            // false with the header in front.
            var other = release == "REVIT2020" ? "REVIT2021" : "REVIT2020";
            var otherProbe = "#if " + other + "\ntrue\n#else\nfalse\n#endif\n";
            Check(Evaluate(HeronFragmentSymbols.Prepend(otherProbe)) == false,
                  "`#if " + other + "` stays false on a build for " + release);

            // 4. LINE NUMBERS DO NOT MOVE. The same semantic error, with a
            //    stand-in for the generated prologue in front, reads the same
            //    character for character - directly, and through the guard as
            //    Compile() does it.
            var broken = "var a = 1;\nvar b = 2;\n  var c = nope + a;\n";
            var plainErrors = Errors(broken);
            var headedErrors = Errors(HeronFragmentSymbols.Prepend(broken));
            var guardedErrors = Errors(HeronStackGuard.Apply(HeronFragmentSymbols.Prepend(broken)));
            Check(plainErrors.Count == 1 && plainErrors[0].StartsWith("(3,11)", StringComparison.Ordinal),
                  "the stand-in error is reported at (3,11) with no header - got "
                  + string.Join(" | ", plainErrors));
            Check(plainErrors.SequenceEqual(headedErrors),
                  "the header moves no reported position - with it: "
                  + string.Join(" | ", headedErrors));
            Check(plainErrors.SequenceEqual(guardedErrors),
                  "nor does the guard on top of it - got " + string.Join(" | ", guardedErrors));

            // 5. THE GUARD READS THE BRANCH THAT IS COMPILED. A block lambda
            //    on this release's side of an #if, nothing on the other. With
            //    the header in front of the guard it is guarded; without, the
            //    guard reads the #else and leaves the compiled lambda bare.
            var branchy = "#if " + release + "\n"
                          + "System.Func<int, int> f = x => { return x + 1; };\n"
                          + "#else\n"
                          + "int f = 0;\n"
                          + "#endif\n";
            var guardedBranch = HeronStackGuard.Apply(HeronFragmentSymbols.Prepend(branchy));
            Check(guardedBranch.Contains(GuardCall),
                  "the guard reaches a lambda that only this release's branch holds");
            Check(Errors(guardedBranch).Count == 0,
                  "and the guarded script compiles - got "
                  + string.Join(" | ", Errors(guardedBranch)));
            Check(!HeronStackGuard.Apply(branchy).Contains(GuardCall),
                  "given NO header the guard misses it - which is why the header goes "
                  + "in front of the guard and not only in front of Roslyn");

            // 6. THE LIBRARY, AS THE ADD-IN NOW READS IT. Every fragment keeps
            //    the header intact through the guard, gains no line and no
            //    parse diagnostic, and those whose compiled code changes on
            //    this release are named.
            Check(sources.Count > 0, "fragments were found to read at all");
            var options = new CSharpParseOptions(kind: SourceCodeKind.Script);
            var changed = new List<string>();
            foreach (var path in sources)
            {
                var name = Path.GetFileName(Path.GetDirectoryName(
                    Path.GetDirectoryName(Path.GetDirectoryName(path))) ?? path);
                var source = File.ReadAllText(path);
                var headed = HeronFragmentSymbols.Prepend(source);
                var guarded = HeronStackGuard.Apply(headed);

                Check(guarded.StartsWith(header, StringComparison.Ordinal),
                      name + ": the guard kept the header intact");
                Check(CountLines(guarded) == CountLines(headed),
                      name + ": the guard changed the line count with the header in front ("
                      + CountLines(headed) + " -> " + CountLines(guarded) + ")");
                var added = Diagnostics(guarded, options)
                    .Except(Diagnostics(headed, options)).ToList();
                Check(added.Count == 0,
                      name + ": rewriting with the header introduced " + added.Count
                      + " diagnostic(s): " + string.Join("; ", added.Take(2)));

                if (Tokens(headed, options) != Tokens(source, options))
                    changed.Add(name);
            }

            Console.WriteLine("changed: " + string.Join(";", changed));
            Console.WriteLine("  fragments read: " + sources.Count);
            Console.WriteLine("  checks run: " + _checks);
            Console.WriteLine();

            if (Failures.Count == 0)
            {
                Console.WriteLine("PASSED - " + _checks + " checks for " + release + ", "
                                  + changed.Count + " fragment(s) compile a different branch "
                                  + "than they did with no symbols.");
                Console.WriteLine();
                Console.WriteLine("What this does NOT say: that the branch now compiled works "
                                  + "in front of that Revit.");
                Console.WriteLine("That needs the release itself, and a model.");
                return 0;
            }

            Console.WriteLine("FAILED - " + Failures.Count + " of " + _checks + ":");
            foreach (var failure in Failures.Take(25))
                Console.WriteLine("  " + failure);
            if (Failures.Count > 25)
                Console.WriteLine("  ... and " + (Failures.Count - 25) + " more");
            return 1;
        }

        /// <summary>
        /// A script's bool answer, or null when it would not compile or run -
        /// so a broken probe is one FAIL line, never a traceback that ends the
        /// run.
        /// </summary>
        private static bool? Evaluate(string code)
        {
            try
            {
                return CSharpScript.EvaluateAsync<bool>(code).GetAwaiter().GetResult();
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static string Said(bool? value)
        {
            return value == null ? "no answer (it did not compile or run)" : value.ToString();
        }

        /// <summary>
        /// The compiler errors, as RevitFragment.Compile words them, with the
        /// add-in's own references - see Referencing.
        /// </summary>
        private static List<string> Errors(string code)
        {
            return CSharpScript.Create<object>(code, Referencing()).Compile()
                .Where(d => d.Severity == DiagnosticSeverity.Error)
                .Select(d => d.ToString())
                .ToList();
        }

        /// <summary>
        /// THE ADD-IN'S OWN REFERENCE LIST, HeronFragmentReferences, made into
        /// options by the add-in's own HeronScriptEngine.Options - not a list
        /// kept here (FRAGMENT-ISSUES row 5b-1000). HeronRunClock is linked
        /// into this host, so the list's run clock entry is this host's
        /// assembly here and the add-in's in Revit. Left out: the Revit API,
        /// there being none here, and the add-in's imports, which name Revit
        /// namespaces - System stands in for them.
        /// </summary>
        private static ScriptOptions Referencing()
        {
            return Referencing(HeronFragmentReferences.With());
        }

        private static ScriptOptions Referencing(Assembly[] references)
        {
            return (ScriptOptions)HeronScriptEngine.Options(references, new[] { "System", "System.Linq" });
        }

        // ------------------------------------------------------------------
        // The add-in's own references (FRAGMENT-ISSUES row 5b-1000). A guarded
        // script compiled the way RevitFragment compiles one - the add-in's
        // list, HeronScriptEngine.Compile, a globals type in the same assembly
        // as the run clock - must compile. Taken out of the list, the run
        // clock's assembly must be missed with CS0400, which is what every
        // fragment did in Revit: that half is this test seeing the defect.
        // ------------------------------------------------------------------

        private const string ReferenceProbe =
            "int total = 0;\n" +
            "for (int i = 0; i < 3; i++) total += i;\n" +
            "System.Func<int, int> twice = x => { return x * 2; };\n";

        private static void References()
        {
            Console.WriteLine("The add-in's own references, as RevitFragment.BuildOptions gives them");

            var guarded = HeronStackGuard.Apply(ReferenceProbe);
            Check(guarded.Contains(ClockStatement), "the guard put the clock into the reference probe");

            var list = HeronFragmentReferences.With();
            var clock = typeof(HeronRunClock).Assembly;
            var withoutClock = list.Where(a => a != clock).ToArray();

            var with = CompiledAsTheAddIn(guarded, list);
            Check(with.Count == 0,
                  "a guarded script compiles with the add-in's references - got "
                  + string.Join(" | ", with));
            Console.WriteLine("  " + Outcome(with) + "  a guarded script, with the add-in's list");

            var without = CompiledAsTheAddIn(guarded, withoutClock);
            Check(without.Any(e => e.Contains("error CS0400") && e.Contains("'Heron'")),
                  "without the run clock's assembly the guarded script fails with CS0400 on "
                  + "'Heron', as every fragment did in Revit - got " + Outcome(without));
            Console.WriteLine("  " + Outcome(without) + "  the same, with the run clock's assembly "
                              + "taken out - as in Revit before row 5b-1000");

            var unguarded = CompiledAsTheAddIn(ReferenceProbe, withoutClock);
            Check(unguarded.Count == 0,
                  "and unguarded it compiles without it, so it is the clock's check that needs "
                  + "the entry - got " + string.Join(" | ", unguarded));
            Console.WriteLine("  " + Outcome(unguarded) + "  the same unguarded, without it");
        }

        // ------------------------------------------------------------------
        // The imports a script is compiled with (row 5b-2352). This host's own
        // assembly stands in for the Revit API: it has public types in one
        // namespace and none in another, as an API without an update has.
        // ------------------------------------------------------------------

        private static void Imports()
        {
            Console.WriteLine("The imports, asked of the assembly that is loaded");
            var api = typeof(Program).Assembly;
            var always = new[] { "System", "System.Linq" };
            const string there = "Heron.StandIn.Present", hidden = "Heron.StandIn.OnlyInternal",
                         missing = "Heron.StandIn.NotThere";
            var asked = new[] { there, hidden, missing };

            var given = HeronNamespaces.With(always, asked, api);
            Check(given.SequenceEqual(new[] { "System", "System.Linq", there }),
                  "a part with a public type is imported, one without is left out - got "
                  + string.Join(", ", given));
            Check(HeronNamespaces.With(always, asked, null).SequenceEqual(always),
                  "with no assembly to ask, what is always there is still imported");

            const string ordinary = "int three = new[] { 1, 2, 3 }.Count();";
            var references = HeronFragmentReferences.With();
            Check(CompiledWith(ordinary, references, given).Count == 0,
                  "an ordinary tool compiles on an API without that part - got "
                  + string.Join(" | ", CompiledWith(ordinary, references, given)));
            Check(CompiledWith("var part = new PartOfTheApi();", references, given).Count == 0,
                  "and a tool that names a part that is there compiles");
            var broken = CompiledWith(ordinary, references, always.Concat(asked).ToArray());
            Check(broken.Any(e => e.Contains("CS0234") || e.Contains("CS0246")),
                  "imported all the same, the missing part fails that ordinary tool - got "
                  + string.Join(" | ", broken));
            Console.WriteLine("  " + Outcome(broken) + "  the same tool, with a part imported that is not there");
        }

        // ------------------------------------------------------------------
        // A tool's own refusal, told from a fault (issue #2266). Each script
        // is guarded, compiled and run by the engine the add-in uses, and
        // what it throws is asked of HeronToolRefusal, as RunScript asks it.
        // ------------------------------------------------------------------

        private static void Refusals(List<string> sources)
        {
            Console.WriteLine("A tool's own refusal, told from a fault");

            const string own = "\"600 mm is too far.\"";
            Refuses("a plain refusal", "throw new InvalidOperationException(" + own + ");");
            Refuses("one written with the type's full name",
                    "throw new global::System.InvalidOperationException(" + own + ");");
            Refuses("one inside a lambda, a loop and an if",
                    "Action<int> check = mm => { foreach (var x in new[] { mm }) if (x > 10) "
                    + "throw new InvalidOperationException(" + own + "); }; check(600);");
            Refuses("one written after ??",
                    "string name = null; var used = name ?? throw new InvalidOperationException(" + own + ");");
            Refuses("one the tool lets through its own catch",
                    "try { throw new InvalidOperationException(" + own + "); } "
                    + "catch (InvalidOperationException) { throw; }");
            Refuses("one in a tool that catches something else, somewhere else",
                    "var skipped = 0; try { int.Parse(\"x\"); } catch (Exception) { skipped++; } "
                    + "throw new InvalidOperationException(" + own + ");");

            Refuses("one whose words a helper made",
                    "Func<string> much = () => \"600 mm\"; throw new InvalidOperationException(much() + \" is too far.\");");

            // BEFORE ANYTHING CAN HAVE BEEN CAUGHT (row 5b-2374): the list of
            // what is wrong with the typed values, which a catch further down
            // fills too.
            const string broken = "string s = null; ";
            const string listed = "var wrong = new System.Collections.Generic.List<string>(); ";
            const string typed = "wrong.Add(" + own + "); ";
            const string stops = "if (wrong.Count > 0) throw new InvalidOperationException(string.Join(\", \", wrong)); ";
            const string keeps = "try { var n = s.Length; } catch (Exception ex) { wrong.Add(ex.Message); } ";
            Refuses("one that stands before the catch that fills its list too",
                    broken + listed + typed + stops + keeps);
            Refuses("the same, in a tool that keeps a helper with that catch for later",
                    broken + listed + typed + stops + "Action read = () => { " + keeps + "}; read();");
            Refuses("one inside the try, over a name its own catch sets",
                    "string why = null; try { if (why == null) throw new InvalidOperationException(" + own + "); } "
                    + "catch (InvalidOperationException ex) { why = ex.Message; throw; }");
            Faults("the same list, with the catch before the stop", broken + listed + keeps + stops);
            Faults("the stop first, in a loop that comes round to it after the catch",
                   broken + listed + "for (var i = 0; i < 2; i++) { " + stops + keeps + "}");
            Faults("the stop first, and a goto back to it",
                   broken + listed + "{ again: " + stops + keeps + "goto again; }");
            Faults("the catch further down, in a method called before the stop",
                   broken + listed + "read(); " + stops + "void read() { " + keeps + "}");
            Faults("the stop further up, in a helper called after the catch",
                   broken + listed + "Action stop = () => { " + stops + "}; " + keeps + "stop();");
            Faults("the stop in the finally of a try that caught it",
                   broken + listed + "try { var n = s.Length; } catch (Exception ex) { wrong.Add(ex.Message); } "
                   + "finally { " + stops + "}");

            // .NET'S OWN, of the same type and of others.
            Faults("First() of an empty list, which .NET throws as InvalidOperationException",
                   "var one = new int[0].First();");
            Faults("a list changed while it is read, the same type again",
                   "var all = new System.Collections.Generic.List<int> { 1, 2 }; foreach (var x in all) all.Add(x);");
            Faults("the same, let through by the tool's own catch",
                   "try { new int[0].First(); } catch (InvalidOperationException) { throw; }");
            Faults("the same, thrown again by name",
                   "try { new int[0].First(); } catch (Exception ex) { throw ex; }");
            Faults("a null reference", "string s = null; var n = s.Length;");
            Faults("another type the tool throws", "throw new ArgumentException(" + own + ");");
            Faults("one with no words", "throw new InvalidOperationException(\" \");");

            // A CRASH THE TOOL CAUGHT AND THREW ITS OWN SENTENCE OVER.
            const string crash = "string s = null; ";
            Faults("a null reference put in the tool's own words inside its catch", crash
                   + "try { var n = s.Length; } catch (Exception ex) { "
                   + "throw new InvalidOperationException(\"Revit refused it: \" + ex.Message); }");
            Faults("the same, with nothing of it in the words", crash
                   + "try { var n = s.Length; } catch (Exception) { throw new InvalidOperationException(" + own + "); }");
            Faults("the same, wrapped with the crash inside", crash
                   + "try { var n = s.Length; } catch (Exception ex) { throw new InvalidOperationException(" + own + ", ex); }");
            Faults("its message kept, passed on and thrown later", crash
                   + "string why = null; try { var n = s.Length; } catch (Exception ex) { why = ex.Message; } "
                   + "var said = \"It failed: \" + why; throw new InvalidOperationException(said);");
            Faults("its message put in a list", crash
                   + "var all = new System.Collections.Generic.List<string>(); "
                   + "try { var n = s.Length; } catch (Exception ex) { all.Add(ex.Message); } "
                   + "throw new InvalidOperationException(string.Join(\", \", all));");
            Faults("a flag the catch set, asked further down", crash
                   + "var broke = false; try { var n = s.Length; } catch (Exception) { broke = true; } "
                   + "if (broke) throw new InvalidOperationException(" + own + ");");
            Faults("the same flag, under another name", crash
                   + "var broke = false; try { var n = s.Length; } catch (Exception) { broke = true; } "
                   + "var stop = broke; if (stop) throw new InvalidOperationException(" + own + ");");
            Faults("the same flag, asked with ?:", crash
                   + "var broke = false; try { var n = s.Length; } catch (Exception) { broke = true; } "
                   + "var x = broke ? throw new InvalidOperationException(" + own + ") : 1;");
            Faults("a name the catch emptied, asked with ??", crash
                   + "string found = \"a\"; try { var n = s.Length; } catch (Exception) { found = null; } "
                   + "var x = found ?? throw new InvalidOperationException(" + own + ");");
            Faults("what is left when the good answer has returned", crash
                   + "Action go = () => { var fine = true; try { var n = s.Length; } catch (Exception) { fine = false; } "
                   + "if (fine) return; throw new InvalidOperationException(" + own + "); }; go();");
            Faults("a helper the catch calls", crash
                   + "Action stop = () => { throw new InvalidOperationException(" + own + "); }; "
                   + "try { var n = s.Length; } catch (Exception) { stop(); }");
            Faults("a helper of that helper", crash
                   + "Action stop = () => { throw new InvalidOperationException(" + own + "); }; "
                   + "Action tidy = () => { stop(); }; "
                   + "try { var n = s.Length; } catch (Exception) { tidy(); }");
            Faults("a helper handed the crash", crash
                   + "string kept = null; Action<string> note = m => { kept = m; }; "
                   + "try { var n = s.Length; } catch (Exception ex) { note(ex.Message); } "
                   + "throw new InvalidOperationException(kept);");

            Faults("a helper that hands the crash's words back", crash
                   + "Func<string> read = () => { try { return s.Length.ToString(); } catch (Exception ex) { return ex.Message; } }; "
                   + "throw new InvalidOperationException(\"It reads \" + read());");
            Faults("the same, under another name and asked first", crash
                   + "Func<string> read = () => { try { var n = s.Length; return null; } catch (Exception ex) { return ex.Message; } }; "
                   + "var said = read(); if (said != null) throw new InvalidOperationException(" + own + ");");
            Faults("the same, through a second helper", crash
                   + "string read() { try { return s.Length.ToString(); } catch (Exception ex) { return \"no: \" + ex.Message; } } "
                   + "string told() => read(); throw new InvalidOperationException(told());");
            Faults("the same, the second helper written first and the first one's name used already", crash
                   + "string told() => read(); string read() { try { return s.Length.ToString(); } "
                   + "catch (Exception ex) { var read = ex.Message; return read; } } "
                   + "throw new InvalidOperationException(told());");

            // UNGUARDED, IT IS A FAULT: what the guard could not rewrite is
            // never called a refusal.
            string words;
            Check(Thrown("throw new InvalidOperationException(" + own + ");", false, out words) && words == null,
                  "a refusal the guard never saw reads as a fault");

            // AND IN THE LIBRARY, or all of the above proved a rule no tool meets.
            var options = new CSharpParseOptions(kind: SourceCodeKind.Script);
            int marked = 0, thrown = 0, tools = 0;
            foreach (var path in sources)
            {
                var source = File.ReadAllText(path);
                thrown += CSharpSyntaxTree.ParseText(source, options).GetRoot().DescendantNodes()
                    .OfType<ObjectCreationExpressionSyntax>()
                    .Count(n => n.Type.ToString() == "InvalidOperationException");
                var here = Regex.Matches(HeronStackGuard.Apply(source), Regex.Escape(RefusalMark)).Count;
                marked += here;
                if (here > 0) tools++;
            }
            Check(marked > 0 && marked <= thrown,
                  "the library's own refusals are marked - " + marked + " of " + thrown);
            Console.WriteLine("  " + marked + " of the library's " + thrown + " throws are marked as refusals, in "
                              + tools + " tools; the rest stay faults");
        }

        // ------------------------------------------------------------------
        // Heron's own ribbon button, posted by a tool (issue #2254). The two
        // halves together, as RevitFragment puts them: HeronOwnButtons reads
        // what the guard made and refuses what it could not check, and what
        // it lets through is RUN, on a stand-in for Revit's class.
        // ------------------------------------------------------------------

        private const string HeronsButton = "CustomCtrl_%CustomCtrl_%Heron%AI Bridge%HeronConnect";

        private static void Presses()
        {
            Console.WriteLine("A ribbon command's name, checked as the tool uses it");
            const string revits = "var id = \"ID_VIEW_ZOOM_FIT\"; ";
            const string herons = "var id = \"" + HeronsButton + "\"; ";

            Finds("Revit's own, written in the call", "RevitCommandId.LookupCommandId(\"ID_VIEW_ZOOM_FIT\");", "ID_VIEW_ZOOM_FIT");
            Finds("Revit's own, kept in a variable", revits + "RevitCommandId.LookupCommandId(id);", "ID_VIEW_ZOOM_FIT");
            Finds("another add-in's, joined together",
                  "var tab = \"Other Tab\"; RevitCommandId.LookupCommandId(\"CustomCtrl_%CustomCtrl_%\" + tab + \"%Tools%Go\");",
                  "CustomCtrl_%CustomCtrl_%Other Tab%Tools%Go");
            Finds("another add-in's, put in a sentence",
                  "var tab = \"Other Tab\"; RevitCommandId.LookupCommandId($\"CustomCtrl_%CustomCtrl_%{tab}%Tools%Go\");",
                  "CustomCtrl_%CustomCtrl_%Other Tab%Tools%Go");
            Finds("the argument by its name, over three lines, with a remark",
                  revits + "RevitCommandId . LookupCommandId(\n    name: id // the button\n);", "ID_VIEW_ZOOM_FIT");
            Finds("no name at all, which Revit answers itself", "string id = null; RevitCommandId.LookupCommandId(id);", "(null)");
            Finds("the call handed to Select", "var all = new[] { \"ID_A\", \"ID_B\" }.Select(RevitCommandId.LookupCommandId).ToList();", "ID_A, ID_B");
            Finds("the call kept and used later", revits + "Func<string, RevitCommandId> f = RevitCommandId.LookupCommandId; f(id);", "ID_VIEW_ZOOM_FIT");
            Finds("the call kept with var", revits + "var f = RevitCommandId.LookupCommandId; f(id);", "ID_VIEW_ZOOM_FIT");
            Finds("the call kept as another kind", revits + "Converter<string, RevitCommandId> f = RevitCommandId.LookupCommandId; f(id);", "ID_VIEW_ZOOM_FIT");
            Finds("the call inside a sentence", revits + "var said = $\"{RevitCommandId.LookupCommandId(id)}\";", "ID_VIEW_ZOOM_FIT");
            Finds("the class under another name", "using R = Heron.StackGuard.TestHost.RevitCommandId; " + revits + "R.LookupCommandId(id);", "ID_VIEW_ZOOM_FIT");
            Finds("a helper of the tool's own with the same name",
                  revits + "RevitCommandId LookupCommandId(string n) { return RevitCommandId.LookupCommandId(n); } LookupCommandId(id);", "ID_VIEW_ZOOM_FIT");
            Finds("one that takes a number", "int LookupCommandId(int n) { return n; } var seven = LookupCommandId(7);", "");
            Finds("the branch another release would take",
                  revits + "\n#if NOT_THIS_ONE\nRevitCommandId.LookupCommandId(other);\n#else\nRevitCommandId.LookupCommandId(id);\n#endif\n", "ID_VIEW_ZOOM_FIT");
            Finds("a remark that names it", "// RevitCommandId.LookupCommandId(x)\nvar a = 1; /* LookupCommandId */", "");

            Stops("Heron's, kept in a variable", herons + "RevitCommandId.LookupCommandId(id);");
            Stops("Heron's, in small letters", herons + "RevitCommandId.LookupCommandId(id.ToLowerInvariant());");
            Stops("Heron's, in two pieces", "RevitCommandId.LookupCommandId(\"CustomCtrl_%CustomCtrl_%Her\" + \"on%AI Bridge%HeronConnect\");");
            Stops("Heron's, put in a sentence", "var tab = \"Heron\"; RevitCommandId.LookupCommandId($\"CustomCtrl_%CustomCtrl_%{tab}%AI Bridge%HeronConnect\");");
            Stops("Heron's, with a letter written as a code", "RevitCommandId.LookupCommandId(\"CustomCtrl_%\\u0048eron%x\");");
            Stops("Heron's, through Select", herons + "var all = new[] { id }.Select(RevitCommandId.LookupCommandId).ToList();");
            Stops("Heron's, through a call kept for later", herons + "Func<string, RevitCommandId> f = RevitCommandId.LookupCommandId; f(id);");
            Stops("Heron's, inside a sentence", herons + "var said = $\"{RevitCommandId.LookupCommandId(id)}\";");
            Stops("Heron's, with the class under another name", "using R = Heron.StackGuard.TestHost.RevitCommandId; " + herons + "R.LookupCommandId(id);");
            Stops("Heron's, with the class not named", "using static Heron.StackGuard.TestHost.RevitCommandId; " + herons + "LookupCommandId(id);");
            Stops("Heron's, through a helper of the tool's own",
                  herons + "RevitCommandId LookupCommandId(string n) { return RevitCommandId.LookupCommandId(n); } LookupCommandId(id);");
            Stops("Heron's, with the class not named and the name declared elsewhere",
                  "using static Heron.StackGuard.TestHost.RevitCommandId; " + herons
                  + "Action a = () => { var x = new { LookupCommandId = 1 }; }; LookupCommandId(id);");
            Stops("Heron's, with the call's own name written in codes", herons + "RevitCommandId.Lookup\\u0043ommandId(id);");

            NotRun("Heron's, written in the call", "RevitCommandId.LookupCommandId(\"" + HeronsButton + "\");");
            NotRun("the call reached by its name", "typeof(RevitCommandId).GetMethod(\"LookupCommandId\").Invoke(null, new object[] { \"x\" });");
            NotRun("the same through nameof", "typeof(RevitCommandId).GetMethod(nameof(RevitCommandId.LookupCommandId));");
            NotRun("the same, with the guard's own remark written in",
                   "typeof(RevitCommandId).GetMethod(nameof(RevitCommandId.LookupCommandId" + HeronOwnButtons.OwnMark + "));");

            // WHAT THE GUARD COULD NOT REWRITE is not taken on trust.
            Check(HeronOwnButtons.PressesHeron("RevitCommandId.LookupCommandId(id);", code => code) != null,
                  "a name nobody checked is refused when the guard did not rewrite the tool");
            const string lines = "var a = 1;\nvar c = RevitCommandId.LookupCommandId(\n  a > 0\n    ? \"x\"\n    : \"y\");\nvar d = 2;";
            Check(CountLines(HeronStackGuard.Apply(lines)) == CountLines(lines)
                  && HeronStackGuard.Apply(lines).EndsWith("\nvar d = 2;", StringComparison.Ordinal),
                  "and the check moves no line");
            string drift;
            AddedBraces(lines, HeronStackGuard.Apply(lines), new CSharpParseOptions(kind: SourceCodeKind.Script), out drift);
            Check(drift == null, "and adds nothing but itself, so a library tool may make the call - " + drift);
        }

        private static string Asked(string code)
        {
            return HeronOwnButtons.PressesHeron(code, HeronStackGuard.Apply);
        }

        private static string Found(string code, out bool threw, out string words)
        {
            RevitCommandId.Asked.Clear();
            threw = Thrown(code.StartsWith("using ", StringComparison.Ordinal)
                           ? "using Heron.StackGuard.TestHost; " + code
                           : "using Heron.StackGuard.TestHost;\n" + code, true, out words);
            return string.Join(", ", RevitCommandId.Asked);
        }

        private static void Finds(string what, string code, string names)
        {
            var why = Asked(code);
            bool threw;
            string words;
            var found = Found(code, out threw, out words);
            Check(why == null && !threw && found == names,
                  "runs: " + what + " - " + (why ?? (threw ? "it threw " + words : "it asked for " + found)));
        }

        private static void Stops(string what, string code)
        {
            var why = Asked(code);
            bool threw;
            string words;
            var found = Found(code, out threw, out words);
            Check(why == null && threw && words != null && words.Contains("only a person presses") && found == "",
                  "stopped as it runs, in words: " + what + " - "
                  + (why ?? (!threw ? "it asked for " + found : words ?? "it read as a fault")));
        }

        private static void NotRun(string what, string code)
        {
            Check(Asked(code) != null, "refused without running: " + what);
        }

        private static void Refuses(string what, string code)
        {
            string words;
            var threw = Thrown(code, true, out words);
            Check(threw && words == "600 mm is too far.",
                  what + " reads as the tool's own refusal, in its own words - "
                  + (!threw ? "nothing was thrown" : words ?? "it read as a fault"));
        }

        private static void Faults(string what, string code)
        {
            string words;
            var threw = Thrown(code, true, out words);
            Check(threw && words == null,
                  what + " stays a fault - " + (!threw ? "nothing was thrown" : "it read as a refusal: " + words));
        }

        /// <summary>Whether the script threw, and the words HeronToolRefusal reads off it.</summary>
        private static bool Thrown(string code, bool guarded, out string words)
        {
            words = null;
            var errors = new List<string>();
            var script = HeronScriptEngine.Compile(guarded ? HeronStackGuard.Apply(code) : code, Referencing(
                HeronFragmentReferences.With()), typeof(StandInGlobals), errors);
            Check(script != null, "the script compiles: " + code + " - " + string.Join(" | ", errors));
            if (script == null) return false;
            try { HeronScriptEngine.Run(script, new StandInGlobals()); }
            catch (Exception failure)
            {
                words = HeronToolRefusal.Words(failure);
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------------
        // What is kept of a compiled script (row 5b-1110). Heron keeps every
        // one for the Revit session, and a Roslyn Script holds its whole
        // compilation - 75 to 180 MB each against Revit's API.
        // ------------------------------------------------------------------

        private static void KeptScripts()
        {
            Console.WriteLine("A compiled script is kept without its compilation, and answers the same (5b-1110)");

            foreach (var code in new[]
            {
                "var a = 1; string b = null; var c = new System.Collections.Generic.List<string> { \"x\" }; bool d = c.Count == 1;",
                "var done = \"early\"; int never = 7; if (done.Length > 0) return done; never = 8;",
                "int n = 0; foreach (var x in new[] { 1, 2, 3 }) { n += x; } Func<int> later = () => n; n = 9;",
                "int Twice(int v) { return v * 2; } class Row { public int Id = 4; } var t = Twice(new Row().Id); const int k = 3;",
                "var (left, right) = (1, \"two\"); object _own = left; var @event = 5; dynamic any = 6;",
                "using (var held = new System.IO.MemoryStream()) { held.WriteByte(1); } var after = true; { var inner = 1; }",
                "return 5;",
            })
            {
                var references = HeronFragmentReferences.With();
                var kept = HeronScriptEngine.Compile(code, Referencing(references), typeof(StandInGlobals), new List<string>());
                var whole = CSharpScript.Create<object>(code, (ScriptOptions)Referencing(references), typeof(StandInGlobals));
                Check(kept != null, "compiles: " + code);
                if (kept == null) continue;
                Check(HeronScriptEngine.EntryOf(whole) != null, "this compiler's own method is found, so nothing falls back");
                var expected = Said(HeronScriptEngine.RunHeld(whole, new StandInGlobals()));
                var got = Said(HeronScriptEngine.Run(kept, new StandInGlobals()));
                Check(got == expected, "leaves the same variables, in the same order: " + got
                                       + (got == expected ? "" : " - and not " + expected));
                Check(Said(HeronScriptEngine.Run(kept, new StandInGlobals())) == expected, "and the same when it is run again");
            }

            // ONE COMPILE, GIVEN OR NOT: the line an optional input is bound by.
            const string list = "System.Collections.Generic.List<int>";
            var needs = HeronBindingNote.Line("bool", "on", "false") + HeronBindingNote.Line("string", "view", "null")
                      + HeronBindingNote.Line(list, "many", "new " + list + "()") + HeronBindingNote.Line("int", "must", null);
            var asked = HeronScriptEngine.Compile(needs + "var n = many.Count;",
                Referencing(HeronFragmentReferences.With()), typeof(StandInGlobals), new List<string>());
            Check(asked != null, "the generated lines compile: " + needs);
            if (asked != null)
            {
                var values = new StandInGlobals();
                values.__heron["must"] = 5;
                Check(Said(HeronScriptEngine.Run(asked, values)).EndsWith("on=False;view=null;many=" + new List<int>() + ";must=5;n=0;",
                                                                          StringComparison.Ordinal),
                      "an input left out is what its card says it is then - " + Said(HeronScriptEngine.Run(asked, values)));
                values.__heron["on"] = true;
                values.__heron["view"] = "Level 1";
                values.__heron["many"] = new List<int> { 1, 2 };
                Check(Said(HeronScriptEngine.Run(asked, values)).EndsWith("on=True;view=Level 1;many=" + new List<int>() + ";must=5;n=2;",
                                                                          StringComparison.Ordinal),
                      "and the SAME compiled script takes them when they are given - " + Said(HeronScriptEngine.Run(asked, values)));
                values.__heron["view"] = null;
                Check(Said(HeronScriptEngine.Run(asked, values)).Contains("view=null;"), "a given nothing is nothing");
            }

            object compiled;
            var script = LetGo(out compiled);
            for (var i = 0; i < 3; i++) { GC.Collect(); GC.WaitForPendingFinalizers(); }
            Check(!script.IsAlive, "once it has run, the compilation is let go while the script is still held");
            Check(Said(HeronScriptEngine.Run(compiled, new StandInGlobals())) == "n=1;twice=System.Func`1[System.Int32];",
                  "and it still runs");

            Console.WriteLine("  seven shapes of script compared with Roslyn's own run of them");
            Check(HeronScriptEngine.EntryOf(new object()) == null, "a compiler without that method gives none, and never throws");
            KeptWholeIsSaid();
        }

        /// <summary>
        /// The fallback itself, RUN: a compiler without the method keeps the
        /// whole script, answers the same, and says so once. Asked by
        /// REFLECTION, so this host builds on the code as it stood and each
        /// check there FAILS rather than the build crashing (heron-ship 2a).
        /// </summary>
        private static void KeptWholeIsSaid()
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
            var asked = typeof(HeronScriptEngine).GetField("_executor", flags);
            var said = typeof(HeronScriptEngine).GetMethod("KeptWhole", flags);
            Check(asked != null && said != null, "the engine can say that a script was kept whole");
            if (asked == null || said == null) return;
            Check(said.Invoke(null, null) == null, "with Heron's own compiler there is nothing to say");

            var real = asked.GetValue(null);
            asked.SetValue(null, "NoSuchMethod");
            try
            {
                Func<string> run = () => Said(HeronScriptEngine.Run(HeronScriptEngine.Compile("int n = 3; var s = \"x\";",
                    Referencing(HeronFragmentReferences.With()), typeof(StandInGlobals), new List<string>()), new StandInGlobals()));
                Check(run() == "n=3;s=x;", "a compiler without the method still runs a tool, with the same answer");
                Check(run() == "n=3;s=x;", "and the next one");
                var words = said.Invoke(null, null) as string;
                Check(words != null && words.Contains("no method named NoSuchMethod") && words.Contains("Microsoft.CodeAnalysis.CSharp")
                      && words.IndexOf('\n') < 0, "it is said in one line, with the reason and the compiler: " + words);
                Check(said.Invoke(null, null) == null, "and once only, however many tools are kept whole");
            }
            finally { asked.SetValue(null, real); }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static WeakReference LetGo(out object compiled)
        {
            compiled = HeronScriptEngine.Compile("int n = 1; Func<int> twice = () => n * 2;",
                Referencing(HeronFragmentReferences.With()), typeof(StandInGlobals), new List<string>());
            var held = compiled.GetType().GetField("_script", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(compiled);
            var compilation = new WeakReference(((Script<object>)held).GetCompilation());
            HeronScriptEngine.Run(compiled, new StandInGlobals());
            return compilation;
        }

        private static string Said(IList<KeyValuePair<string, Func<object>>> left)
        {
            return string.Concat(left.Select(v => v.Key + "=" + (v.Value() ?? "null") + ";"));
        }

        private static List<string> CompiledWith(string code, Assembly[] references, string[] imports)
        {
            var errors = new List<string>();
            HeronScriptEngine.Compile(code, HeronScriptEngine.Options(references, imports),
                                      typeof(StandInGlobals), errors);
            return errors;
        }

        private static List<string> CompiledAsTheAddIn(string code, Assembly[] references)
        {
            var errors = new List<string>();
            HeronScriptEngine.Compile(code, Referencing(references), typeof(StandInGlobals), errors);
            return errors;
        }

        private static string Outcome(List<string> errors)
        {
            if (errors.Count == 0) return "compiles";
            var code = Regex.Match(errors[0], "CS[0-9]{4}");
            return code.Success ? code.Value + "  " : "fails   ";
        }

        // ------------------------------------------------------------------
        // The run clock, run (D-129). Revit-free: the scripts below are
        // guarded exactly as RevitFragment guards a fragment and run through
        // CSharpScript with the clock begun and watched exactly as RunScript
        // runs one - on a 200 ms deadline instead of fifty seconds.
        // ------------------------------------------------------------------

        private static readonly TimeSpan Deadline = TimeSpan.FromMilliseconds(200);

        // How late "within the deadline" may be. A guarded loop checks on
        // every pass, so the stop lands a few microseconds after the
        // deadline on an idle machine; the rest is for a busy CI runner.
        private static readonly TimeSpan Slack = TimeSpan.FromMilliseconds(800);

        // A runaway that the clock FAILED to stop is still a runaway, so
        // every script runs on a background thread given this long, and one
        // still going is a FAIL line rather than a host that never exits.
        private static readonly TimeSpan GiveUp = TimeSpan.FromSeconds(15);

        private sealed class Ran
        {
            public bool Finished;
            public bool Threw;
            public string Message;
            public bool Tripped;
            public bool ByPerson;
            public string Why;
            public TimeSpan Took;
        }

        private static void RunClock()
        {
            Console.WriteLine("The run clock, run against guarded runaway scripts ("
                              + Deadline.TotalMilliseconds + " ms deadline)");

            // THE TWO THE TASK NAMES: the plain runaway, and the one that
            // catches Exception - which is most of the library's shape.
            var plain = Run("while (true) { }", Deadline, null);
            Stops("a guarded while(true){} throws", plain, true);

            var caught = Run("try { while (true) { } } catch (Exception) { }", Deadline, null);
            Stops("a guarded try{while(true){}}catch(Exception){} returns normally, swallowing "
                  + "the throw - and the clock still says it tripped, which is what RevitFragment "
                  + "asks after the script", caught, false);

            // STICKY: catching the first throw and looping on is caught at the
            // outer loop's own check, outside the try.
            var again = Run("while (true) { try { while (true) { } } catch (Exception) { } }",
                            Deadline, null);
            Stops("a runaway that catches the stop and loops on is stopped by its outer "
                  + "loop's own check", again, true);

            // A ONE-STATEMENT BODY, which the guard wraps in braces.
            var single = Run("long n = 0; for (;;) n++;", Deadline, null);
            Stops("a one-statement loop body is checked once it has braces", single, true);

            var each = Run("var xs = new int[] { 1 }; while (true) foreach (var x in xs) { }",
                           Deadline, null);
            Stops("so is a foreach inside a loop with no braces of its own", each, true);

            // RECURSION THAT NEVER RUNS OUT OF STACK but never ends either:
            // depth 40, two calls each, 2^40 calls. No loop anywhere - only
            // the lambda's entry check can stop it.
            var calls = Run("Action<int> f = null; "
                            + "f = n => { if (n > 40) return; f(n + 1); f(n + 1); }; f(0);",
                            Deadline, null);
            Stops("recursion with no loop is stopped at the lambda's entry check", calls, true);

            // THE STOP, asked from another thread while the job runs - the
            // shape of `stop` arriving on a bridge listener thread. A long
            // deadline, so only the stop can be what ends it.
            HeronStop.Resume();
            var stopped = Run("while (true) { }", TimeSpan.FromSeconds(10),
                              () => { Thread.Sleep(50); HeronStop.Stop(); });
            Check(stopped.Finished && stopped.Tripped && stopped.ByPerson,
                  "a stop asked from another thread mid-run trips the clock as a STOP");
            Check(stopped.Finished && stopped.Took < TimeSpan.FromMilliseconds(50) + Slack,
                  "and it lands at the next check, not at the deadline - took "
                  + Ms(stopped.Took));
            Say("stop asked mid-run", stopped);

            // A READ BEGUN WHILE STOPPED IS NOT TRIPPED BY THAT STOP. The gate
            // lets reads through while stopped; only a stop asked during the
            // job is the clock's.
            var reading = Run("long n = 0; for (var i = 0; i < 1000; i++) { n += i; }",
                              Deadline, null);
            Check(reading.Finished && !reading.Threw && !reading.Tripped,
                  "a short job begun while Heron is ALREADY stopped runs to the end - "
                  + (reading.Message ?? "it did"));
            HeronStop.Resume();

            // PAUSED WHILE A PERSON IS ASKED. Twice the deadline spent paused,
            // and the job still finishes; the same wait unpaused trips it.
            var paused = Run("using (global::Heron.Revit.Addin.HeronRunClock.Pause()) "
                             + "{ System.Threading.Thread.Sleep(400); } "
                             + "for (var i = 0; i < 3; i++) { }",
                             Deadline, null);
            Check(paused.Finished && !paused.Threw && !paused.Tripped,
                  "time spent in Pause() is not the job's: 400 ms paused on a 200 ms "
                  + "deadline, and it finishes - " + (paused.Message ?? "it did"));
            var unpaused = Run("System.Threading.Thread.Sleep(400); "
                               + "for (var i = 0; i < 3; i++) { }",
                               Deadline, null);
            Check(unpaused.Finished && unpaused.Tripped,
                  "while the same wait NOT paused trips at the next check after it");

            // ONLY FRAGMENT CODE IS TIMED. After the script, a check - from a
            // lazy sequence the add-in reads afterwards - never throws.
            string afterwards = null;
            using (HeronRunClock.Begin(TimeSpan.FromMilliseconds(1)))
            {
                Thread.Sleep(20);
                try { HeronRunClock.Check(); }
                catch (Exception failure) { afterwards = failure.Message; }
            }
            Check(afterwards == null,
                  "a check outside Watch() never throws, deadline or not - got "
                  + (afterwards ?? "nothing"));
            string idle = null;
            try { HeronRunClock.Check(); }
            catch (Exception failure) { idle = failure.Message; }
            Check(idle == null && !HeronRunClock.Tripped,
                  "and with no job at all a check returns, and nothing is left tripped");

            // THE MARGIN, so the clock's answer beats the dispatcher's wait.
            Check(HeronRunClock.BudgetFor(TimeSpan.FromSeconds(60)) == TimeSpan.FromSeconds(50),
                  "60 s waited gives a job 50 s - a sixth kept back for the rollback and the answer");
            Check(HeronRunClock.BudgetFor(TimeSpan.FromSeconds(6)) == TimeSpan.FromSeconds(4),
                  "6 s gives 4 s - at least two seconds kept back");
            Check(HeronRunClock.BudgetFor(TimeSpan.FromSeconds(1)) == TimeSpan.FromMilliseconds(500),
                  "1 s gives half - never more than half kept back");
            Check(HeronRunClock.BudgetFor(TimeSpan.FromSeconds(600)) == TimeSpan.FromSeconds(500),
                  "600 s gives 500 s");
        }

        private static void Stops(string what, Ran ran, bool throws)
        {
            Check(ran.Finished, what + " - it did not stop within " + GiveUp.TotalSeconds + " s");
            if (!ran.Finished) return;
            Check(ran.Tripped && !ran.ByPerson, what + " - the clock tripped, on time");
            Check(ran.Threw == throws,
                  what + " - " + (throws ? "expected it to throw" : "expected it to return")
                  + ", it " + (ran.Threw ? "threw: " + ran.Message : "returned"));
            Check(ran.Took >= Deadline - TimeSpan.FromMilliseconds(5),
                  what + " - and not before the deadline: took " + Ms(ran.Took));
            Check(ran.Took < Deadline + Slack,
                  what + " - within the deadline: took " + Ms(ran.Took));
            Check(!ran.Threw || ran.Message.StartsWith("Heron stopped this job", StringComparison.Ordinal),
                  what + " - and the throw says who stopped it: " + ran.Message);
            Check(ran.Why != null && ran.Why.Contains("0.2 seconds"),
                  what + " - and the reason names the time it was given: " + ran.Why);
            Say(what, ran);
        }

        private static void Say(string what, Ran ran)
        {
            Console.WriteLine("  " + (ran.Finished ? Ms(ran.Took) : "never stopped") + "  " + what);
        }

        private static string Ms(TimeSpan span)
        {
            return ((int)span.TotalMilliseconds) + " ms";
        }

        /// <summary>
        /// Guard the script, compile it, then run it on the clock - Begin for
        /// the job, Watch around the script - on a background thread, with
        /// `meanwhile` started beside it when given.
        /// </summary>
        private static Ran Run(string code, TimeSpan budget, Action meanwhile)
        {
            var ran = new Ran();
            var guarded = HeronStackGuard.Apply(code);
            Check(guarded.Contains(ClockStatement), "the guard put the clock into: " + code);

            var script = CSharpScript.Create<object>(guarded, Referencing());
            var errors = script.Compile().Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
            Check(errors.Count == 0, "the guarded script compiles - " + string.Join("; ", errors));
            if (errors.Count > 0) return ran;
            script.CreateDelegate();   // emitted now, so the clock times the run alone

            var worker = new Thread(() =>
            {
                var clock = Stopwatch.StartNew();
                using (HeronRunClock.Begin(budget))
                {
                    try
                    {
                        using (HeronRunClock.Watch())
                        {
                            script.RunAsync().GetAwaiter().GetResult();
                        }
                    }
                    catch (Exception failure)
                    {
                        ran.Threw = true;
                        ran.Message = failure.Message;
                    }
                    ran.Took = clock.Elapsed;
                    ran.Tripped = HeronRunClock.Tripped;
                    ran.ByPerson = HeronRunClock.StoppedByPerson;
                    ran.Why = HeronRunClock.Why;
                }
            });
            worker.IsBackground = true;
            worker.Start();

            Thread helper = null;
            if (meanwhile != null)
            {
                helper = new Thread(() => meanwhile());
                helper.IsBackground = true;
                helper.Start();
            }

            ran.Finished = worker.Join(GiveUp);
            if (helper != null) helper.Join(GiveUp);
            return ran;
        }

        // ------------------------------------------------------------------
        // Reading the guarded tree back.
        // ------------------------------------------------------------------

        private static List<StatementSyntax> Loops(string text, CSharpParseOptions options)
        {
            return Loops(CSharpSyntaxTree.ParseText(text, options).GetRoot());
        }

        /// <summary>The body of every loop, of every kind the guard visits.</summary>
        private static List<StatementSyntax> Loops(SyntaxNode root)
        {
            var bodies = new List<StatementSyntax>();
            foreach (var node in root.DescendantNodes())
            {
                var forLoop = node as ForStatementSyntax;
                if (forLoop != null) { bodies.Add(forLoop.Statement); continue; }
                var each = node as CommonForEachStatementSyntax;
                if (each != null) { bodies.Add(each.Statement); continue; }
                var whileLoop = node as WhileStatementSyntax;
                if (whileLoop != null) { bodies.Add(whileLoop.Statement); continue; }
                var doLoop = node as DoStatementSyntax;
                if (doLoop != null) bodies.Add(doLoop.Statement);
            }
            return bodies;
        }

        /// <summary>Every body the stack guard enters, of every kind it visits.</summary>
        private static List<StatementSyntax> Bodies(SyntaxNode root)
        {
            var bodies = new List<StatementSyntax>();
            foreach (var node in root.DescendantNodes())
            {
                var lambda = node as AnonymousFunctionExpressionSyntax;
                if (lambda != null && lambda.Block != null) { bodies.Add(lambda.Block); continue; }
                var local = node as LocalFunctionStatementSyntax;
                if (local != null && local.Body != null) { bodies.Add(local.Body); continue; }
                var method = node as MethodDeclarationSyntax;
                if (method != null && method.Body != null) bodies.Add(method.Body);
            }
            return bodies;
        }

        private static bool StartsWith(StatementSyntax body, string statement, int index)
        {
            var block = body as BlockSyntax;
            return block != null
                && block.Statements.Count > index
                && block.Statements[index].ToString() == statement;
        }

        private static string Where(SyntaxNode node)
        {
            return "line " + (node.GetLocation().GetLineSpan().StartLinePosition.Line + 1);
        }

        /// <summary>
        /// How many braces the rewrite added, or null drift when it changed
        /// nothing else. The guard's two statements are taken out of the
        /// guarded tokens first; what is left must be the original's tokens
        /// in order, with only `{` and `}` between them.
        /// </summary>
        private static int AddedBraces(string original, string guarded,
                                       CSharpParseOptions options, out string drift)
        {
            drift = null;
            var before = TokenList(original, options);
            var after = TokenList(guarded, options);
            var injected = new[]
            {
                TokenList(GuardStatement, options),
                TokenList(ClockStatement, options),
                TokenList(RefusalMark, options),
            };
            // The check on a ribbon command's name opens a bracket, closed
            // after the name (issue #2254).
            var checks = TokenList(HeronOwnButtons.CheckedName, options);
            var closers = 0;

            var kept = new List<string>();
            for (var j = 0; j < after.Count;)
            {
                if (Matches(after, j, checks)) { j += checks.Count; closers++; continue; }
                var run = injected.FirstOrDefault(seq => seq.Count > 0 && Matches(after, j, seq));
                if (run != null) { j += run.Count; continue; }
                kept.Add(after[j]);
                j++;
            }

            var braces = 0;
            var i = 0;
            foreach (var token in kept)
            {
                if (i < before.Count && token == before[i]) { i++; continue; }
                if (token == "{" || token == "}") { braces++; continue; }
                if (token == ")" && closers > 0) { closers--; continue; }
                drift = "'" + token + "' where the original has '"
                      + (i < before.Count ? before[i] : "(end)") + "'";
                return braces;
            }
            if (i != before.Count)
                drift = "the original's '" + before[i] + "' and what follows it are missing";
            return braces;
        }

        private static bool Matches(List<string> tokens, int at, List<string> run)
        {
            if (at + run.Count > tokens.Count) return false;
            for (var k = 0; k < run.Count; k++)
                if (tokens[at + k] != run[k]) return false;
            return true;
        }

        private static List<string> TokenList(string text, CSharpParseOptions options)
        {
            return CSharpSyntaxTree.ParseText(text, options).GetRoot()
                .DescendantTokens()
                .Where(t => t.Text.Length > 0)
                .Select(t => t.Text)
                .ToList();
        }

        /// <summary>
        /// The code a parser would compile: every token, and no trivia - so a
        /// #define, a #line and the text of an inactive #if branch are all
        /// left out, and two texts that compile the same code agree.
        /// </summary>
        private static string Tokens(string text, CSharpParseOptions options)
        {
            return string.Join(" ", CSharpSyntaxTree.ParseText(text, options)
                .GetRoot().DescendantTokens().Select(t => t.Text));
        }

        private static int CountLines(string text)
        {
            return text.Split('\n').Length;
        }

        private static List<string> Diagnostics(string text, CSharpParseOptions options)
        {
            return CSharpSyntaxTree.ParseText(text, options)
                .GetDiagnostics()
                .Select(d => d.Id + " " + d.GetMessage())
                .ToList();
        }

        private static bool HasBlockBodiedAnonymousFunction(
            string text, CSharpParseOptions options)
        {
            var root = CSharpSyntaxTree.ParseText(text, options).GetRoot();
            return root.DescendantNodes().Any(node =>
            {
                var lambda = node as Microsoft.CodeAnalysis.CSharp.Syntax.AnonymousFunctionExpressionSyntax;
                return lambda != null && lambda.Block != null;
            });
        }
    }

    /// <summary>
    /// The stand-in for HeronFragmentGlobals in the reference probe: a globals
    /// type in the SAME assembly as the run clock, as the real one is in the
    /// add-in. So the CS0400 the probe meets without the list's entry is the
    /// one Revit met, and shows the globals type does not make the run
    /// clock's assembly visible. Public and top level for HeronRunClock's
    /// reason: a script can reach nothing else.
    /// </summary>
    public sealed class StandInGlobals
    {
        /// <summary>The values a run is given, by name, as HeronFragmentGlobals holds them.</summary>
        public IDictionary<string, object> __heron = new Dictionary<string, object>();
    }
}

// Two parts of a stand-in API, for Imports above.
namespace Heron.StandIn.Present
{
    public sealed class PartOfTheApi { }
}

namespace Heron.StandIn.OnlyInternal
{
    internal sealed class NotPublic { }
}
