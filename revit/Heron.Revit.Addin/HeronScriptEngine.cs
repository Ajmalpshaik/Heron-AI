// Heron-Agent:  HERON-REVIT-CMP-021
// Heron-Step:   7
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Scripting;
using Microsoft.CodeAnalysis.Scripting;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// Everything Heron asks of the C# compiler, and the one file besides
    /// HeronStackGuard that names a Roslyn type. Reached ONLY through
    /// HeronScriptHost - read that file first.
    ///
    /// WHY IT IS ITS OWN FILE, AND ON A .NET REVIT ITS OWN ASSEMBLY - row
    /// 5b-575. On Revit 2025 and later every add-in shares Revit's default load
    /// context, and an assembly name is loaded there ONCE, by whichever add-in
    /// asks first. On the owner's laptop, 2026-10-17, another add-in had loaded
    /// Microsoft.CodeAnalysis 4.14 before Heron; Heron's 4.8 C# layer then
    /// bound to that core and every fragment compile threw TypeLoadException
    /// ("Method 'CommonGetSemanticModel' ... does not have an implementation").
    /// So on those releases this file and the guard are built into
    /// Heron.Scripting.dll, which HeronScriptHost loads into a load context of
    /// Heron's own, where Microsoft.CodeAnalysis means the copy beside Heron.
    /// On 2020 to 2024 they are built into the add-in exactly as before.
    ///
    /// EVERY MEMBER TAKES AND RETURNS ONLY THE RUNTIME'S OWN TYPES - string,
    /// object, Type, Assembly, IList, Func. Those are the same types in every
    /// load context, so the add-in can hold what comes back without naming
    /// Roslyn. A compiled script is handed out as `object` and only ever
    /// handed back here. Add a member with a Roslyn type in its signature and
    /// the add-in can no longer call it on a .NET Revit.
    ///
    /// NOTHING HERE DECIDES ANYTHING. Which references, which imports, what
    /// counts as a refusal and how it is worded all stay in RevitFragment;
    /// this is the same five calls it made before, moved behind a door.
    /// </summary>
    internal static class HeronScriptEngine
    {
        /// <summary>The script options for these references and imports.</summary>
        internal static object Options(Assembly[] references, string[] imports)
        {
            return ScriptOptions.Default
                .WithReferences(references)
                .WithImports(imports);
        }

        /// <summary>
        /// Compile once. Returns the compiled script, or null with every
        /// error-severity diagnostic added to `errors` in the compiler's words.
        /// </summary>
        internal static object Compile(string source, object options, Type globals,
                                       IList<string> errors)
        {
            var script = CSharpScript.Create<object>(source, (ScriptOptions)options, globals);

            foreach (var diagnostic in script.Compile())
            {
                if (diagnostic.Severity == DiagnosticSeverity.Error)
                    errors.Add(diagnostic.ToString());
            }

            return errors.Count == 0 ? new Ready(script) : null;
        }

        /// <summary>Emit what Compile checked, without running it - the warm-up's second half.</summary>
        internal static void Emit(object compiled)
        {
            ((Ready)compiled).Emit();
        }

        /// <summary>
        /// Run a compiled script against its globals. Returns every variable it
        /// left, by name, in the order it declared them; each value is read when
        /// its getter is called, as ScriptState read it. What the script throws
        /// is thrown on, unwrapped - RevitFragment.RunScript reports it.
        /// </summary>
        internal static IList<KeyValuePair<string, Func<object>>> Run(object compiled, object globals)
        {
            return ((Ready)compiled).Run(globals);
        }

        /// <summary>
        /// One compiled script, kept for the Revit session - and what of it is
        /// kept is the point (row 5b-1110, issue #932).
        ///
        /// A Script HOLDS ITS WHOLE COMPILATION: the syntax tree and everything
        /// the compiler read of Revit's API to bind it. Measured 2026-12-26 with
        /// six tools of the library against Revit's reference assemblies: about
        /// 75 MB each on .NET Framework and 180 MB each on .NET 8, for as long
        /// as the Script is held, and 1 or 2 MB once it is not. Building the
        /// references once instead changed nothing. None of it is needed to run:
        /// a script runs through the one method it was compiled into.
        ///
        /// SO, ONCE EMITTED, THAT METHOD IS KEPT AND THE SCRIPT IS LET GO. The
        /// method is asked of Roslyn by a name it does not publish, because the
        /// delegate it does publish (CreateDelegate) hands back no variables -
        /// and they are how a tool answers. When this compiler has no such
        /// method, or it is not the one expected, the Script is kept and run
        /// exactly as before: the memory is then held as it was, nothing else
        /// differs, and KeptWhole says so once. Heron ships its own compiler,
        /// so that is another
        /// add-in's on Revit 2020 to 2024 - row 5b-575.
        /// </summary>
        private sealed class Ready
        {
            private Script<object> _script;
            private Func<object[], Task<object>> _entry;

            internal Ready(Script<object> script) { _script = script; }

            internal void Emit()
            {
                if (_entry != null) return;
                _script.CreateDelegate();
                string why;
                _entry = EntryOf(_script, out why);
                if (_entry != null) _script = null;
                else Interlocked.CompareExchange(ref _whyKept, why, null);
            }

            internal IList<KeyValuePair<string, Func<object>>> Run(object globals)
            {
                Emit();
                return _entry != null ? RunEntry(_entry, globals) : RunHeld(_script, globals);
            }
        }

        /// <summary>
        /// The name Roslyn gives that method. A field and not a constant only so
        /// that a test can ask for one no compiler has, and run what follows.
        /// </summary>
        private static string _executor = "GetExecutor";

        // Why the first script of this session was kept whole - null while none was.
        private static string _whyKept;
        private static int _whyKeptSaid;

        /// <summary>
        /// One line for the add-in's log when a script was kept whole, ONCE in a
        /// Revit session: null when none was, and null ever after it was handed
        /// out. A string, so it crosses HeronScriptHost's door on a .NET Revit,
        /// where this class is in a load context of its own and cannot see the
        /// add-in's log - the add-in asks for it (RevitFragment.SayIfKeptWhole).
        /// </summary>
        internal static string KeptWhole()
        {
            var why = Volatile.Read(ref _whyKept);
            if (why == null || Interlocked.Exchange(ref _whyKeptSaid, 1) != 0) return null;
            return "Heron keeps every tool it compiles whole in memory in this Revit session, about "
                 + "75 to 180 MB each, because " + why + ". The tools run the same. Compiler: "
                 + Compiler() + " - row 5b-1110.";
        }

        /// <summary>The method an emitted script runs through, or null when it cannot be had.</summary>
        internal static Func<object[], Task<object>> EntryOf(object script)
        {
            string why;
            return EntryOf(script, out why);
        }

        /// <summary>The same, with the reason in `why` when there is none - one line, and null otherwise.</summary>
        private static Func<object[], Task<object>> EntryOf(object script, out string why)
        {
            why = null;
            try
            {
                var asked = script.GetType().GetMethod(_executor,
                    BindingFlags.Instance | BindingFlags.NonPublic, null,
                    new[] { typeof(CancellationToken) }, null);
                if (asked == null)
                {
                    why = "this C# compiler has no method named " + _executor;
                    return null;
                }
                var given = asked.Invoke(script, new object[] { CancellationToken.None });
                var entry = given as Func<object[], Task<object>>;

                // A static method of the script's own class, or it holds
                // something and is not what RunEntry was written for.
                if (entry != null && entry.Target == null && entry.Method.Name == "<Factory>") return entry;
                why = "this C# compiler's " + _executor + " did not hand back the method Heron expects";
                return null;
            }
            catch (Exception failure)
            {
                var inner = failure is TargetInvocationException && failure.InnerException != null
                    ? failure.InnerException : failure;
                why = "this C# compiler's " + _executor + " could not be asked: "
                    + (inner.Message ?? "").Replace("\r", " ").Replace("\n", " ");
                return null;
            }
        }

        /// <summary>
        /// What Roslyn's own RunAsync does for a script with none before it:
        /// the globals go in the first slot, the script puts itself in the
        /// second, and its variables are its public fields. Held to RunHeld,
        /// value for value, by tests/Heron.StackGuard.TestHost.
        /// </summary>
        private static IList<KeyValuePair<string, Func<object>>> RunEntry(
            Func<object[], Task<object>> entry, object globals)
        {
            var slots = new[] { globals, null };
            entry(slots).GetAwaiter().GetResult();

            var ran = slots[1];
            if (ran == null)
                throw new InvalidOperationException("the script ran, and what it left could not be read");

            var left = new List<KeyValuePair<string, Func<object>>>();
            foreach (var field in ran.GetType().GetTypeInfo().DeclaredFields)
            {
                if (!field.IsPublic || !(char.IsLetterOrDigit(field.Name[0]) || field.Name[0] == '_')) continue;
                var held = field;
                left.Add(new KeyValuePair<string, Func<object>>(held.Name, () => held.GetValue(ran)));
            }
            return left;
        }

        /// <summary>The same run through the Script itself, as every run was until row 5b-1110.</summary>
        internal static IList<KeyValuePair<string, Func<object>>> RunHeld(object script, object globals)
        {
            var state = ((Script<object>)script).RunAsync(globals).GetAwaiter().GetResult();

            var left = new List<KeyValuePair<string, Func<object>>>();
            foreach (var variable in state.Variables)
            {
                var held = variable;
                left.Add(new KeyValuePair<string, Func<object>>(held.Name, () => held.Value));
            }
            return left;
        }

        /// <summary>HeronStackGuard.Apply - it parses with Roslyn, so it lives on this side of the door.</summary>
        internal static string Guard(string source)
        {
            return HeronStackGuard.Apply(source);
        }

        /// <summary>
        /// Which C# compiler this is and where it was loaded from - for the
        /// warm-up's log line, which is how a run in Revit shows row 5b-575 is
        /// repaired without opening a debugger.
        /// </summary>
        internal static string Compiler()
        {
            var csharp = typeof(CSharpCompilation).Assembly;
            return "Microsoft.CodeAnalysis.CSharp " + csharp.GetName().Version + " from " + csharp.Location;
        }
    }
}
