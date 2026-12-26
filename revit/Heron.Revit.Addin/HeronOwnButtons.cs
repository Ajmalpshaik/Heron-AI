// Heron-Agent:  none
// Heron-Step:   14
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System;
using System.Text.RegularExpressions;
using Heron.Core;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// HERON'S OWN BUTTONS ARE A PERSON'S TO PRESS, NEVER A JOB'S (issue
    /// #2254). HeronRunGuard asks this of every piece of a job's C#.
    ///
    /// NAMES NO REVIT TYPE and nothing of Heron's but the source reader, so
    /// tests/Heron.StackGuard.TestHost links it by source beside the guard it
    /// reads, and tests/Heron.RunGuard.TestHost asks it without one.
    /// </summary>
    internal static class HeronOwnButtons
    {
        /// <summary>
        /// The check HeronStackGuard puts round a ribbon command's name, and
        /// its mark for the word where it is not Revit's call. Written here
        /// too because Heron.Scripting links that file and no other;
        /// tests/Heron.StackGuard.TestHost runs the two together.
        /// </summary>
        internal const string CheckedName =
            "((global::System.Func<string, string>)(heronName => heronName != null"
            + " && heronName.IndexOf(\"Heron\", global::System.StringComparison.OrdinalIgnoreCase) >= 0"
            + " ? throw new global::System.InvalidOperationException(\"This tool would press one of"
            + " Heron's own ribbon buttons, and only a person presses those.\")"
            + " { Data = { [\"Heron.ToolRefusal\"] = true } } : heronName))(";

        internal const string OwnMark = "/*Heron: not Revit's*/";

        // The one call that finds a ribbon button's command by its name; that
        // name when it is written there in plain characters, no escape, no `$`,
        // nothing joined to it; or the check, when the guard put it there.
        // LookupPostableCommandId is another word - it finds Revit's own
        // commands from a fixed list, and is not touched.
        private static readonly Regex FindsCommand = new Regex(
            @"\bLookupCommandId\b(?:\s*\(\s*@?""(?<name>[A-Za-z0-9_%.,:;&/()\- ]+)""\s*\)"
            + @"|(?<checked>\s*\(\s*(?:\w+\s*:\s*)?" + Regex.Escape(CheckedName) + "))?",
            RegexOptions.CultureInvariant);

        // Heron's own classes, called by name: `Heron.Revit...`, `global::Heron`,
        // or a `using X = Heron;` that would let the rest be written without it.
        private static readonly Regex NamesHeron = new Regex(
            @"\bHeron\s*(?:\.\s*(?:Revit|Core|Bridge)\b|;)|\bglobal\s*::\s*@?Heron\b",
            RegexOptions.CultureInvariant);

        /// <summary>
        /// Why this C# may not run because it would press one of Heron's own
        /// buttons, or null when it would not (issue #2254).
        ///
        /// WHAT IT KEEPS. The Heron button and Settings are the modeller's own
        /// hand: what they turn on and bring back is given to a press and to
        /// nothing else (Golden Rule 19, D-253). Revit lets code post a ribbon
        /// button's command, UIApplication.PostCommand, and the button cannot
        /// tell that from a press. Until this, a chat's job could post it; the
        /// press then brought nothing back in that Revit (D-253 item 3), and
        /// still pressed the button.
        ///
        /// ASKED OF THE C# BEFORE ANY OF IT RUNS, and at every level, Publish
        /// and Admin too: no level of work needs Heron's own button, and a
        /// posted command runs after the job has ended, when nothing is armed.
        ///
        /// A NAME NOBODY CAN READ YET IS CHECKED WHEN IT IS USED. A tool may
        /// keep the name of one of Revit's buttons, or of another add-in's, in
        /// a variable, or put it together, and that tool runs: HeronStackGuard
        /// puts every such name through a check that stops the tool only if
        /// the name is Heron's. `guarded` is what that guard makes of the C#,
        /// asked for only when the call is in it, and this reads the check
        /// there. REFUSED WITHOUT RUNNING is what has no check round it: C#
        /// the guard could not rewrite, and the call named in a string or in
        /// `nameof`, which is how it is reached by reflection.
        ///
        /// Heron's own command classes are public because Revit needs them to
        /// be, so C# that names Heron's namespace is refused with it.
        ///
        /// WHAT IT DOES NOT SEE is a tool out to hide: Heron's classes named in
        /// a string and reached by reflection, or the call's own name put
        /// together out of pieces. D-253's own rule stands behind it.
        /// </summary>
        internal static string PressesHeron(string code, Func<string, string> guarded)
        {
            if (string.IsNullOrEmpty(code)) return null;

            if (HeronSourceScan.WithoutComments(code).Contains("LookupCommandId"))
            {
                foreach (Match found in FindsCommand.Matches(HeronSourceScan.WithoutComments(code)))
                    if (found.Groups["name"].Value.IndexOf("Heron", StringComparison.OrdinalIgnoreCase) >= 0)
                        return "would press one of Heron's own ribbon buttons, and only a person presses those";

                // Written by the tool itself, neither would say anything.
                var made = code.Contains(OwnMark) || code.Contains(CheckedName) ? code : guarded(code);
                var ours = !ReferenceEquals(made, code);
                foreach (Match found in FindsCommand.Matches(HeronSourceScan.WithoutComments(made)))
                {
                    if (found.Groups["name"].Success) continue;
                    if (ours && found.Groups["checked"].Success) continue;
                    if (ours && string.CompareOrdinal(made, found.Index + found.Length, OwnMark, 0, OwnMark.Length) == 0)
                        continue;
                    return "names LookupCommandId, which finds a ribbon button, where Heron cannot check "
                         + "which button it is. Call it as RevitCommandId.LookupCommandId(name), outside any "
                         + "string and outside nameof, and Heron checks the name as the tool runs";
                }
            }

            return NamesHeron.IsMatch(HeronSourceScan.CodeOnly(code))
                ? "uses Heron's own classes, which hold its buttons and its switches, and only a "
                  + "person works those"
                : null;
        }
    }
}
