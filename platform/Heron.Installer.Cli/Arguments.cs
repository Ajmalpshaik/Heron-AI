// Heron-Agent:  HERON-INS-ORC-001
// Heron-Step:   18
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  platform
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;

namespace Heron.Installer.Cli
{
    /// <summary>
    /// What was typed on the command line, and whether it can be acted on.
    ///
    /// PURE, AND SEPARATE FROM Program FOR ONE REASON: a command line is the
    /// untrusted input on this door, exactly as a pasted URL is on route 1,
    /// and reading it has to be testable on a machine with no Revit and no
    /// Windows. Everything in here is string handling. It opens nothing,
    /// reads no file and decides nothing about installing.
    ///
    /// IT NEVER GUESSES WHAT A WRONG LINE MEANT. An unknown flag is refused
    /// by name rather than ignored, because a flag that is silently dropped
    /// is one whose absence the caller cannot see - and the caller here is
    /// often an AI, which will read the exit code and believe it.
    /// </summary>
    public sealed class Arguments
    {
        private static readonly string[] Empty = new string[0];

        /// <summary>--help, -h, or nothing usable to do.</summary>
        public bool WantsHelp { get; private set; }

        /// <summary>
        /// Route 1 - what the user named to install from. Null when they
        /// named nothing, which is not the same as naming something empty.
        ///
        /// UNJUDGED. This is the raw text; InstallSource decides whether
        /// Heron will touch it. Nothing in here inspects it.
        /// </summary>
        public string Source { get; private set; }

        /// <summary>Route 2 - a folder of Heron's files already on this PC.</summary>
        public string FromFolder { get; private set; }

        /// <summary>
        /// Which products, or empty for every one the screen offers.
        ///
        /// EMPTY MEANS EVERYTHING OFFERED, not everything in the manifest.
        /// What may be offered is InstallerScreen's answer and stays so.
        /// </summary>
        public IReadOnlyList<string> Products { get; private set; }

        /// <summary>
        /// Which Revit releases, or empty for every one found on this PC.
        /// </summary>
        public IReadOnlyList<string> Releases { get; private set; }

        /// <summary>Say what would happen and do nothing.</summary>
        public bool ListOnly { get; private set; }

        /// <summary>
        /// Do not check online whether a newer release exists.
        ///
        /// R-54 has the check happen on an ordinary run, because somebody who
        /// downloaded days ago would otherwise never hear about an update.
        /// This turns it off for the cases where asking is wrong rather than
        /// merely slow: a machine that must touch no network at all, and a
        /// scripted install that should behave the same every time.
        /// </summary>
        public bool NoCheck { get; private set; }

        /// <summary>
        /// Leave Heron's Python side alone - install the add-in and nothing
        /// else.
        ///
        /// The one-step install sets up the Python packages, the knowledge
        /// store and the heron-ready check after the add-in, when a product
        /// that talks to a chat went in (PythonSetup). This is the way out for
        /// a PC whose Python is managed by somebody else, and for a machine
        /// with no internet and no packages yet, where pip could only fail.
        /// </summary>
        public bool NoPython { get; private set; }

        /// <summary>
        /// Take EVERY Heron product off EVERY Revit release it is on - D-167.
        ///
        /// ALL OF IT OR NOTHING, never a selection. This door's rule is that it
        /// never removes (Program's class comment): a product left out of
        /// --products was not unticked, it was not mentioned. A Windows
        /// Uninstall, though, means exactly one thing - all of it - and that is
        /// the only removal this flag can ask for. So it refuses every flag that
        /// would choose. With --list it prints what would go, in the screen's
        /// own words, and changes nothing - the Setup's uninstaller shows that
        /// sentence before anything is removed.
        /// </summary>
        public bool Uninstall { get; private set; }

        /// <summary>
        /// With --uninstall: look for an open Revit once and stop, exit 3,
        /// instead of waiting for it - row 5b-2386. The Setup's uninstaller runs
        /// this door hidden, so it asks the person itself and runs it again; a
        /// wait nobody can see looks like a program that hangs.
        /// </summary>
        public bool NoWait { get; private set; }

        /// <summary>
        /// Add Heron to Claude Code for this user, and do nothing else - D-167.
        /// Never with an install on the same line: the Setup asks it as its own
        /// question, after the install, and it is refused while Claude is open.
        /// </summary>
        public bool AddToClaude { get; private set; }

        /// <summary>
        /// Say whether Claude has to be closed before an uninstall, and do
        /// nothing else - row 5b-2378. Exit 3 when it does, 0 when it is not in
        /// the way. The Setup's uninstaller asks it before anything goes.
        /// </summary>
        public bool CheckClaude { get; private set; }

        /// <summary>
        /// The Heron folder an update is about to replace, or null - row
        /// 5b-2385. Says whether Claude has to be closed before that and does
        /// nothing else: 3 when it does, 0 when it is not in the way.
        ///
        /// IT TAKES THE FOLDER, where --check-claude means the one this program
        /// is in. The Setup asks from the heron-install it carries, unpacked to
        /// a temporary folder: the one already installed may be a version from
        /// before this question was thought of.
        /// </summary>
        public string BeforeUpdate { get; private set; }

        /// <summary>
        /// Why the line cannot be acted on, or null when it can.
        ///
        /// Plain English, and it says what to do next - docs/14. "Error" is
        /// never one of the words.
        /// </summary>
        public string Problem { get; private set; }

        private Arguments()
        {
            Products = Empty;
            Releases = Empty;
        }

        public static Arguments Read(string[] args)
        {
            var read = new Arguments();
            if (args == null || args.Length == 0) return read;

            var products = new List<string>();
            var releases = new List<string>();

            for (var i = 0; i < args.Length; i++)
            {
                var flag = args[i];
                switch (flag)
                {
                    case "--help":
                    case "-h":
                        read.WantsHelp = true;
                        break;

                    case "--list":
                        read.ListOnly = true;
                        break;

                    case "--no-check":
                        read.NoCheck = true;
                        break;

                    case "--no-python":
                        read.NoPython = true;
                        break;

                    case "--uninstall":
                        read.Uninstall = true;
                        break;

                    case "--no-wait":
                        read.NoWait = true;
                        break;

                    case "--before-update":
                        read.BeforeUpdate = Value(args, ref i, flag, read);
                        break;

                    case "--add-to-claude":
                        read.AddToClaude = true;
                        break;

                    case "--check-claude":
                        read.CheckClaude = true;
                        break;

                    case "--source":
                        read.Source = Value(args, ref i, flag, read);
                        break;

                    case "--from":
                        read.FromFolder = Value(args, ref i, flag, read);
                        break;

                    case "--products":
                        Split(Value(args, ref i, flag, read), products);
                        break;

                    case "--releases":
                        Split(Value(args, ref i, flag, read), releases);
                        break;

                    default:
                        // NAMED, NOT JUST REFUSED. A caller who typed
                        // --sources reads "--sources" back and fixes it; one
                        // who reads "bad arguments" tries the same line again.
                        if (read.Problem == null)
                        {
                            read.Problem = "'" + Shorten(flag) + "' is not something " +
                                           "heron-install understands." + Environment.NewLine +
                                           Environment.NewLine + Usage();
                        }
                        break;
                }

                if (read.Problem != null) break;
            }

            read.Products = products;
            read.Releases = releases;

            // TWO DOORS AT ONCE IS NOT A PREFERENCE TO RESOLVE. Downloading a
            // release and using files already on the PC are different routes
            // with different rules, and picking one for the caller would mean
            // installing something other than what they asked for.
            if (read.Problem == null && read.Source != null && read.FromFolder != null)
            {
                read.Problem = "--source and --from ask for two different things at once: " +
                               "one downloads Heron's published release, the other uses files " +
                               "already on this PC. Name one.";
            }

            // --uninstall CHOOSES NOTHING, and a line that tries to choose is
            // refused rather than half-honoured - see Uninstall.
            if (read.Problem == null && read.Uninstall &&
                (read.Source != null || read.FromFolder != null || products.Count > 0 ||
                 releases.Count > 0 || read.AddToClaude || read.NoPython))
            {
                read.Problem = "--uninstall takes every Heron product off every Revit it is on, so it " +
                               "cannot be given --source, --from, --products, --releases, --no-python " +
                               "or --add-to-claude. Use it alone, or with --list to see what would go.";
            }

            if (read.Problem == null && read.AddToClaude &&
                (read.Source != null || read.FromFolder != null || products.Count > 0 ||
                 releases.Count > 0 || read.NoPython || read.ListOnly))
            {
                read.Problem = "--add-to-claude adds Heron to Claude Code and installs nothing, so it " +
                               "is used alone. Install first, then run heron-install --add-to-claude.";
            }

            if (read.Problem == null && read.NoWait && !read.Uninstall)
            {
                read.Problem = "--no-wait goes with --uninstall: it stops when Revit is open instead of " +
                               "waiting for it to be closed. An install always waits.";
            }

            if (read.Problem == null && read.BeforeUpdate != null && args.Length > 2)
            {
                read.Problem = "--before-update only says whether Claude must be closed before the Heron " +
                               "in that folder is updated, so it is used alone.";
            }

            // IT ONLY LOOKS, so anything beside it would be ignored - and a line
            // that is half-ignored is one whose exit code means nothing.
            if (read.Problem == null && read.CheckClaude && args.Length > 1)
            {
                read.Problem = "--check-claude only says whether Claude must be closed before Heron is " +
                               "uninstalled, so it is used alone.";
            }

            return read;
        }

        /// <summary>
        /// The value after a flag, or a refusal saying which flag went bare.
        ///
        /// A FLAG FOLLOWED BY ANOTHER FLAG IS A MISSING VALUE, not a value
        /// that happens to start with two dashes. "--source --list" is
        /// somebody who forgot the address, and swallowing --list as the
        /// address would send that text to InstallSource to be refused with
        /// a sentence about web addresses that explains nothing.
        /// </summary>
        private static string Value(string[] args, ref int i, string flag, Arguments read)
        {
            if (i + 1 >= args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal))
            {
                if (read.Problem == null)
                    read.Problem = flag + " needs something after it." +
                                   Environment.NewLine + Environment.NewLine + Usage();
                return null;
            }

            i++;
            return args[i];
        }

        /// <summary>
        /// A comma-separated list, with the blanks dropped.
        ///
        /// "2020,,2024" and "2020, 2024" are both somebody listing two
        /// releases. An empty entry is not a release named "", so it is
        /// dropped rather than passed on to be reported as not found.
        /// </summary>
        private static void Split(string text, List<string> into)
        {
            if (string.IsNullOrEmpty(text)) return;
            foreach (var part in text.Split(','))
            {
                var one = part.Trim();
                if (one.Length > 0 && !into.Contains(one)) into.Add(one);
            }
        }

        private static string Shorten(string text)
        {
            var one = text.Trim().Replace("\r", " ").Replace("\n", " ");
            return one.Length <= 60 ? one : one.Substring(0, 57) + "...";
        }

        /// <summary>
        /// What this accepts, written for somebody who models buildings.
        ///
        /// THE EXIT CODES ARE PART OF IT, because the caller is often an AI
        /// and a code it has to guess at is a code it will guess wrong.
        /// </summary>
        public static string Usage()
        {
            var n = Environment.NewLine;
            return
                "heron-install - install Heron into the Revit releases on this PC." + n +
                n +
                "  heron-install" + n +
                "      Install everything, for every Revit found. Uses what is built" + n +
                "      here if anything is; otherwise fetches Heron's own release." + n +
                n +
                "  heron-install --source <address>" + n +
                "      Install from a named release. Heron checks the address first" + n +
                "      and refuses anything that is not its own published release." + n +
                n +
                "  heron-install --from <folder>" + n +
                "      Install from Heron's files already on this PC, with no" + n +
                "      internet." + n +
                n +
                "  --products <a,b>    Only these. Default: everything offered." + n +
                "  --releases <a,b>    Only these Revit releases. Default: all found." + n +
                "  --list              Say what would happen and change nothing." + n +
                "  --no-check          Do not check online whether a newer version exists." + n +
                "  --no-python         Install the add-in only. Leave Heron's Python packages," + n +
                "                      knowledge store and heron-ready check for later." + n +
                "  --uninstall         Take EVERY Heron product off EVERY Revit it is on, and" + n +
                "                      Heron's entry out of Claude Code. Nothing can be left out;" + n +
                "                      with --list it says what would go and changes nothing." + n +
                "  --no-wait           With --uninstall: stop when Revit is open, exit 3, instead" + n +
                "                      of waiting for it to be closed." + n +
                "  --add-to-claude     Add Heron to Claude Code for your user, so /mcp lists it" + n +
                "                      in any folder. Installs nothing. Close Claude first." + n +
                "  --check-claude      Say whether Claude must be closed before an uninstall, and" + n +
                "                      change nothing: 3 when it must, 0 when it need not." + n +
                "  --before-update <folder>" + n +
                "                      Say whether Claude must be closed before the Heron in that" + n +
                "                      folder is updated, and change nothing: 3 or 0, the same." + n +
                "  --help              This." + n +
                n +
                "Close Revit before installing. If it is open, heron-install says which" + n +
                "one and waits for it." + n +
                n +
                "After the add-in, when a product that talks to a chat went in, it also" + n +
                "sets up Heron's Python side for your user: the pinned packages in" + n +
                "requirements-lock.txt (no administrator rights), the knowledge store, and" + n +
                "a final heron-ready check. It needs Python 3." + PythonSetup.OldestMinor + " to 3." + PythonSetup.NewestMinor + " on the plain" + n +
                "command `python`; it never installs Python itself." + n +
                n +
                "Run it from your own terminal, never from inside the Claude app's shell:" + n +
                "the Microsoft Store Claude keeps a private copy of AppData that Revit" + n +
                "never looks in, so heron-install refuses to run there." + n +
                n +
                "With internet it also says whether a newer version is published. It only" + n +
                "reads the version to do that - it never downloads Heron again to find out," + n +
                "and it never updates anything by itself." + n +
                n +
                "It installs, and it never removes one product on its own - use the" + n +
                "installer window for that, where unticking is something a person did on" + n +
                "purpose. The one removal it does is everything, with --uninstall - what a" + n +
                "Windows Uninstall means." + n +
                n +
                "When it finishes:" + n +
                "  0  did what was asked" + n +
                "  1  refused before touching anything" + n +
                "  2  ran, and something failed - the lines above say which, the Python" + n +
                "     side included" + n +
                "  3  could not run: Revit stayed open. Nothing was changed.";
        }
    }
}
