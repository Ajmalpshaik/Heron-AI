// Heron-Agent:  HERON-INS-ENV-002, HERON-INS-RVT-003
// Heron-Step:   18
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  platform
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using Microsoft.Win32.SafeHandles;

namespace Heron.Installer
{
    /// <summary>
    /// The one way this assembly starts another program.
    ///
    /// Both of the first adapters shell out to PowerShell rather than doing the work
    /// themselves, and that is R-31 rather than laziness. The two rules they
    /// need - which Revit is installed and open, and how to copy a product
    /// into the Addins folder - are already written and proven in
    /// tools\HeronRevit.ps1 and tools\deploy-addin.ps1. A second copy of
    /// either is two rules, and two rules is one that goes stale.
    ///
    /// NOT RUNNABLE WHERE HERON IS DEVELOPED, which is Linux with no
    /// PowerShell. Everything the engine DECIDES is tested against fakes;
    /// what these DO has run only on the owner's machines, first on
    /// 2026-09-21. platform/README.md lists the runs and the rows still owed.
    ///
    /// TWO MORE SINCE 2026-10-17, at the end of this file, for the one-step
    /// install: ProcessProgramRunner runs Python for PythonSetup, through the
    /// same Start below, and WindowsClaudeAppLook reads, never writes, what
    /// ClaudeAppCopy needs. Both ran on the owner's laptop that day - Group EP.
    /// </summary>
    internal static class PowerShellRunner
    {
        /// <summary>
        /// Windows PowerShell 5.1, which is on every Windows since 2016.
        ///
        /// Not `pwsh`: PowerShell 7 is an optional install, and the target
        /// user is a BIM modeller on a locked-down contractor laptop who
        /// cannot add one. Heron's own scripts are written to run on 5.1 for
        /// the same reason - tools\check-structure.py even fails a .ps1 that
        /// 5.1 would misread, because 5.1 is the one that has to work.
        /// </summary>
        private const string Shell = "powershell.exe";

        internal sealed class Result
        {
            public int ExitCode;

            /// <summary>
            /// What the script said on BOTH streams, for a sentence to a
            /// person. Never parse this - see StandardOutput.
            /// </summary>
            public string Output;

            /// <summary>
            /// The standard output stream ALONE.
            ///
            /// KEPT APART BECAUSE ONE BUFFER CANNOT SERVE BOTH READERS.
            /// DeployScriptDeployer wants the transcript, the way the user
            /// would have seen it. PowerShellRevitEnvironment.Look() parses
            /// its answer as JSON, and a single line on standard error -
            /// which deploy-addin.ps1 guarantees on any failure, because it
            /// sets $ErrorActionPreference = "Stop" - lands in the middle of
            /// that JSON and makes it unreadable. The window then says no
            /// Revit was found on a PC that has three.
            /// </summary>
            public string StandardOutput;

            public bool Started;

            /// <summary>Stopped at its ceiling rather than finishing.</summary>
            public bool TimedOut;
        }

        /// <summary>
        /// One question asked with -Command, whose answer Heron reads - a path
        /// or JSON. UTF-8 AT BOTH ENDS: Windows PowerShell writes redirected
        /// output in the console's old code page, so an Addins folder under a
        /// user name outside ASCII came back damaged and Heron read as
        /// installed nowhere. The command asks for UTF-8 with no mark in front,
        /// which would break the JSON, and the streams are read as UTF-8 to
        /// match - ProcessProgramRunner's rule for Python. A console that
        /// refuses keeps its page, and an ASCII answer reads the same in both.
        ///
        /// ONLY HERE. A script run with -File writes in the console's page, so
        /// Run below reads it as it always has. Not run on Windows yet.
        /// </summary>
        internal static Result Ask(string command, int timeoutSeconds)
        {
            return Run(new[]
            {
                "-Command",
                "try { [Console]::OutputEncoding = New-Object System.Text.UTF8Encoding $false } catch { }; "
                + command
            }, timeoutSeconds, new UTF8Encoding(false));
        }

        internal static Result Run(IEnumerable<string> arguments, int timeoutSeconds)
        {
            return Run(arguments, timeoutSeconds, null);
        }

        /// <param name="reads">What both streams are read as, or null for the
        /// console's own page.</param>
        private static Result Run(IEnumerable<string> arguments, int timeoutSeconds, Encoding reads)
        {
            var start = new ProcessStartInfo
            {
                FileName = Shell,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };

            if (reads != null)
            {
                start.StandardOutputEncoding = reads;
                start.StandardErrorEncoding = reads;
            }

            // -NoProfile so a user's own profile cannot change what Heron's
            // scripts see. -ExecutionPolicy Bypass because the script being
            // run is Heron's own, shipped beside this assembly; it does not
            // widen what anything else may run, and nothing downloaded is
            // executed to decide what to install (R-13, Golden Rule 19).
            //
            // AND SINCE D-96 THAT SECOND FLAG IS LOAD-BEARING, NOT A
            // CONVENIENCE. AA9 was run on a real machine on 2026-09-21: a
            // Heron downloaded as a zip carries ZoneId=3 on all 2130 files,
            // and PowerShell at the Windows default of RemoteSigned refuses
            // an unsigned downloaded script BEFORE its first line runs - so
            // deploy-addin.ps1 cannot clear its own mark. Signing was
            // considered and refused (a yearly certificate that silently
            // breaks every install the day it lapses). The ruling was that
            // the installer is the only supported route for a downloaded
            // copy, which makes THIS LINE the thing that makes that route
            // work. Remove it and every downloaded install breaks, on every
            // machine left at the Windows default.
            //
            // tests/test_deploy_script.py holds it, because nothing else
            // did and the ruling is one day old. Row 5b-96.
            start.ArgumentList.Add("-NoProfile");
            start.ArgumentList.Add("-NonInteractive");
            start.ArgumentList.Add("-ExecutionPolicy");
            start.ArgumentList.Add("Bypass");
            foreach (var a in arguments) start.ArgumentList.Add(a);

            return Start(start, timeoutSeconds);
        }

        /// <summary>
        /// Start a prepared process, read both streams at once, wait with a
        /// ceiling. Shared with ProcessProgramRunner, which runs Python - one
        /// reading of the two streams, because the deadlock described below is
        /// a property of pipes and not of PowerShell (R-31).
        /// </summary>
        internal static Result Start(ProcessStartInfo start, int timeoutSeconds)
        {
            var result = new Result();
            var outText = new StringBuilder();
            var errText = new StringBuilder();

            // ONE LOCK FOR BOTH BUFFERS. The readers append on thread-pool
            // threads, and on the ceiling path below the text is read while a
            // reader may still be appending - StringBuilder is not safe for
            // that, and pip at fifteen minutes or heron-ready at thirty is a
            // ceiling that can be met mid-line (review of #558).
            var gate = new object();

            try
            {
                using (var process = Process.Start(start))
                {
                    if (process == null) return result;
                    result.Started = true;

                    // BOTH STREAMS ARE READ AT ONCE, AND THAT IS NOT A STYLE
                    // CHOICE. Reading one to the end and then the other
                    // deadlocks: a pipe holds a few kilobytes, and a child
                    // that fills the one nobody is reading blocks there and
                    // never closes the other, so the read never returns.
                    //
                    // The timeout below does NOT save it, because the thread
                    // is stuck inside the read and has not reached the wait.
                    // MEASURED on 2026-09-21, same pattern, same runtime:
                    // 8 KB on standard error returned in 0.0s; 200 KB never
                    // returned at all and a 10-second ceiling never fired.
                    // See FRAGMENT-ISSUES row 5b-78.
                    //
                    // deploy-addin.ps1 is the caller that reaches it: 578
                    // lines, $ErrorActionPreference = "Stop", and a Revit
                    // that refuses a file produces a PowerShell error record
                    // on standard error while Write-Host is still filling
                    // standard output. That is an installer window hung with
                    // no ceiling, on the one path where something went wrong.
                    process.OutputDataReceived += delegate (object s, DataReceivedEventArgs e)
                    {
                        if (e.Data != null) lock (gate) outText.AppendLine(e.Data);
                    };
                    process.ErrorDataReceived += delegate (object s, DataReceivedEventArgs e)
                    {
                        if (e.Data != null) lock (gate) errText.AppendLine(e.Data);
                    };
                    process.BeginOutputReadLine();
                    process.BeginErrorReadLine();

                    if (!process.WaitForExit(Math.Max(1, timeoutSeconds) * 1000))
                    {
                        try { process.Kill(true); } catch { /* already gone */ }
                        result.ExitCode = -1;
                        result.TimedOut = true;
                        lock (gate)
                        {
                            result.StandardOutput = outText.ToString();
                            result.Output = Both(outText, errText) + "\nIt did not finish in time.";
                        }
                        return result;
                    }

                    // THE SECOND WAIT IS REQUIRED, not belt and braces. The
                    // one that takes a timeout returns as soon as the process
                    // is gone, which can be before the reader has handed over
                    // the last of what it read; the one that takes none waits
                    // for the streams as well. Without it the tail of the
                    // answer goes missing at random - and a JSON answer with
                    // its tail missing does not parse.
                    process.WaitForExit();

                    result.ExitCode = process.ExitCode;
                }
            }
            catch (Exception e)
            {
                // Started stays false. The caller turns that into a sentence
                // about Windows rather than about a process.
                result.Output = e.Message;
                return result;
            }

            lock (gate)
            {
                result.StandardOutput = outText.ToString();
                result.Output = Both(outText, errText);
            }
            return result;
        }

        private static string Both(StringBuilder outText, StringBuilder errText)
        {
            return outText.ToString() + errText.ToString();
        }
    }

    /// <summary>
    /// Asks tools\HeronRevit.ps1 which Revit is installed and which is open.
    ///
    /// Needs Windows - see PowerShellRunner for where it has run.
    /// </summary>
    public sealed class PowerShellRevitEnvironment : IRevitEnvironment, ILeftBehind
    {
        private readonly string _repoRoot;

        public PowerShellRevitEnvironment(string repoRoot)
        {
            if (string.IsNullOrEmpty(repoRoot)) throw new ArgumentNullException("repoRoot");
            _repoRoot = repoRoot;
        }

        public IReadOnlyList<string> InstalledReleases()
        {
            var answer = Standing();
            return answer == null ? new string[0] : answer.Installed;
        }

        public string AddinsFolder(string release)
        {
            if (string.IsNullOrEmpty(release)) return null;

            var answer = Standing();
            if (answer == null || answer.Addins == null) return null;

            string folder;
            return answer.Addins.TryGetValue(release, out folder) ? folder : null;
        }

        /// <summary>Whether an unfinished removal left something - the script's answer, row 5b-2387.</summary>
        public bool IsLeftBehind(HeronProduct product, string release)
        {
            var answer = Standing();
            return product != null && !string.IsNullOrEmpty(release) && answer != null
                   && answer.Left.Contains(product.Id + "@" + release);
        }

        public IReadOnlyList<RunningRevit> RunningRevits()
        {
            // FRESH, EVERY TIME. See Standing() above - this is what the
            // engine's wait loops on.
            var answer = Look();

            // COULD NOT ASK IS NOT "NOTHING IS OPEN". If the question failed,
            // reporting an empty list would let an install proceed over a
            // running Revit and half-update it. One entry with an unknown
            // release blocks everything, which is what the engine does with
            // a release it cannot read.
            if (answer == null)
                return new[] { new RunningRevit { Release = null, ProcessId = 0 } };

            return answer.Running;
        }

        /// <summary>
        /// Why nothing could be found out about this PC's Revits, or null when
        /// it was. AN EMPTY LIST FROM InstalledReleases IS NOT "NO REVIT" WHILE
        /// THIS HOLDS A SENTENCE: until 2026-12-22 it read so, and
        /// heron-install --uninstall said Heron was not installed for any
        /// Revit, exit 0, with the add-ins still there.
        /// </summary>
        public string CouldNotLook
        {
            get { return Standing() != null ? null : _whyNot; }
        }

        /// <summary>
        /// CouldNotLook, or a Revit that is installed whose add-ins folder was
        /// not found out - InstalledProductsOnDisk reads that as "not
        /// installed", which is right for a tick box and is not a thing an
        /// uninstall may say. Null when every folder was found.
        /// </summary>
        public string CouldNotLookForHeron
        {
            get
            {
                if (CouldNotLook != null) return CouldNotLook;

                var without = new List<string>();
                foreach (var release in Standing().Installed)
                    if (string.IsNullOrEmpty(AddinsFolder(release))) without.Add(release);
                return without.Count == 0 ? null
                    : "Heron could not find out where Revit " + string.Join(", ", without.ToArray())
                      + " keeps its add-ins, so it cannot tell whether Heron is there.";
            }
        }

        private string _whyNot;

        private sealed class Answer
        {
            public string[] Installed = new string[0];
            public RunningRevit[] Running = new RunningRevit[0];
            public Dictionary<string, string> Addins = new Dictionary<string, string>(StringComparer.Ordinal);
            public HashSet<string> Left = new HashSet<string>(StringComparer.Ordinal);
        }

        /// <summary>
        /// WHAT DOES NOT CHANGE WHILE THE WINDOW IS OPEN, asked once.
        ///
        /// Which Revits are installed, and where each one's add-ins go. Every
        /// row of the product list wants the second of those, and starting a
        /// PowerShell process per row would make the window take seconds to
        /// appear on a machine with three Revits.
        ///
        /// WHAT IS OPEN RIGHT NOW IS NEVER REMEMBERED. It is the one thing
        /// that changes by the second, and it is the thing the engine loops
        /// on: R-38a says the install carries on by itself once the user
        /// closes Revit, and a cached "still open" would wait for ever while
        /// the user stared at a closed Revit. RunningRevits() below looks
        /// every single time, and that is the reason.
        /// </summary>
        private Answer _standing;

        private Answer Standing()
        {
            if (_standing == null) _standing = Look(true);
            return _standing;
        }

        private Answer Look(bool standing = false)
        {
            var script = Path.Combine(_repoRoot, "tools", "HeronRevit.ps1");

            // Dot-source the real thing and hand back its answer as JSON. No
            // second implementation of either question - that is the whole
            // point of this class.
            // ONE CALL FOR ALL THREE QUESTIONS. Starting PowerShell costs
            // the best part of a second, and a window that asks three times
            // is a window that takes three seconds to appear.
            //
            // The Addins folder is asked for HERE rather than built in C#:
            // this assembly may not resolve a special folder, and that script
            // has to know the path anyway. See IRevitEnvironment.AddinsFolder.
            //
            // GUARDED ONE RELEASE AT A TIME since 2026-11-16 (Q-58). The
            // script reads the folder from platform\heron-folders.json and
            // stops when that file is missing; unguarded, that one stop sank
            // the whole answer, and a lost answer reads as "no Revit here" and
            // as a Revit of unknown release being open, which blocks every
            // install for the wrong reason. Caught, the folder is not found
            // out - null, which reads as not installed - and the deploy itself
            // then stops with the list's own sentence, before changing anything.
            //
            // WHAT AN UNFINISHED REMOVAL LEFT is asked only the once, with the
            // rest that stands still: it reads the files it finds, and the wait
            // for Revit asks this question every second. Not found out reads as
            // nothing left, which is what every uninstall assumed before.
            _whyNot = null;
            var leftovers = standing
                ? "foreach ($r in $found) { try { foreach ($p in @(Get-HeronLeftoverProduct -RevitVersion $r)) { $left += ($p + '@' + $r) } } catch { } }; "
                : "";
            var command =
                ". '" + script.Replace("'", "''") + "'; " +
                "$found = @(Get-InstalledRevit); " +
                "$where = @{}; " +
                "foreach ($r in $found) { try { $where[$r] = (Get-RevitAddinsFolder -RevitVersion $r) } catch { } }; " +
                "$left = @(); " + leftovers +
                "@{ installed = $found; running = @(Get-RunningRevit); addins = $where; left = $left } " +
                "| ConvertTo-Json -Depth 4 -Compress";

            var run = PowerShellRunner.Ask(command, 60);
            if (!run.Started || run.ExitCode != 0)
            {
                var said = (run.Output ?? "").Trim();
                _whyNot = "Heron could not find out which Revit is on this PC: Windows PowerShell "
                        + (!run.Started ? "would not start."
                           : run.TimedOut ? "did not answer in time."
                           : "stopped before it answered.")
                        + (said.Length == 0 || run.TimedOut ? "" : " (" + said + ")");
                return null;
            }

            try
            {
                using (var doc = JsonDocument.Parse(run.StandardOutput))
                {
                    var answer = new Answer();

                    JsonElement installed;
                    if (doc.RootElement.TryGetProperty("installed", out installed))
                        answer.Installed = Releases(installed);

                    JsonElement running;
                    if (doc.RootElement.TryGetProperty("running", out running))
                        answer.Running = Runners(running);

                    JsonElement addins;
                    if (doc.RootElement.TryGetProperty("addins", out addins)
                        && addins.ValueKind == JsonValueKind.Object)
                    {
                        foreach (var entry in addins.EnumerateObject())
                            if (entry.Value.ValueKind == JsonValueKind.String)
                                answer.Addins[entry.Name] = entry.Value.GetString();
                    }

                    JsonElement left;
                    if (doc.RootElement.TryGetProperty("left", out left))
                        foreach (var one in Releases(left)) answer.Left.Add(one);

                    return answer;
                }
            }
            catch (JsonException)
            {
                _whyNot = "Heron could not find out which Revit is on this PC: Windows "
                        + "PowerShell's answer could not be read.";
                return null;
            }
        }

        private static string[] Releases(JsonElement e)
        {
            var list = new List<string>();
            if (e.ValueKind == JsonValueKind.String) { list.Add(e.GetString()); return list.ToArray(); }
            if (e.ValueKind != JsonValueKind.Array) return new string[0];
            foreach (var item in e.EnumerateArray())
                if (item.ValueKind == JsonValueKind.String) list.Add(item.GetString());
            return list.ToArray();
        }

        private static RunningRevit[] Runners(JsonElement e)
        {
            var list = new List<RunningRevit>();
            if (e.ValueKind == JsonValueKind.Object) { list.Add(One(e)); return list.ToArray(); }
            if (e.ValueKind != JsonValueKind.Array) return new RunningRevit[0];
            foreach (var item in e.EnumerateArray())
                if (item.ValueKind == JsonValueKind.Object) list.Add(One(item));
            return list.ToArray();
        }

        private static RunningRevit One(JsonElement e)
        {
            var revit = new RunningRevit();

            JsonElement version;
            if (e.TryGetProperty("Version", out version) && version.ValueKind == JsonValueKind.String)
                revit.Release = version.GetString();

            JsonElement pid;
            if (e.TryGetProperty("ProcessId", out pid) && pid.ValueKind == JsonValueKind.Number)
                revit.ProcessId = pid.GetInt32();

            return revit;
        }
    }

    /// <summary>
    /// One of Heron's folders from the list HeronPaths writes,
    /// platform\heron-folders.json, as tools\HeronRevit.ps1's Get-HeronFolder
    /// resolves it - for the folders this assembly may not build (Q-58).
    ///
    /// THE AUDIT FOLDER IS THE ONE ASKED FOR (WN-52, 2026-12-03): the
    /// installer writes its lines into HeronPaths.Audit by path, and the path
    /// comes from here, never from a special folder resolved in this assembly
    /// (tools/check-structure.py refuses that).
    ///
    /// Needs Windows - see PowerShellRunner; NEEDS-CHECKING Group AF.
    /// </summary>
    public static class HeronFolderList
    {
        /// <summary>
        /// The folder named in the list, or null with `why` in plain words.
        /// </summary>
        public static string Find(string repoRoot, string name, out string why)
        {
            why = null;
            if (string.IsNullOrEmpty(repoRoot) || string.IsNullOrEmpty(name))
            {
                why = "no Heron folder or no folder name was given";
                return null;
            }

            var script = Path.Combine(repoRoot, "tools", "HeronRevit.ps1");
            var command =
                ". '" + script.Replace("'", "''") + "'; " +
                "Get-HeronFolder -Name '" + name.Replace("'", "''") + "'";

            var run = PowerShellRunner.Ask(command, 60);
            if (!run.Started)
            {
                why = "PowerShell could not be started";
                return null;
            }
            if (run.TimedOut || run.ExitCode != 0)
            {
                var said = (run.Output ?? "").Trim();
                why = said.Length > 0 ? said : "Heron's folder list could not say where it is";
                return null;
            }

            var found = (run.StandardOutput ?? "").Trim();
            if (found.Length == 0 || !Path.IsPathRooted(found))
            {
                why = "Heron's folder list gave no full path for '" + name + "'";
                return null;
            }
            return found;
        }

        /// <summary>The audit log's writer, with the folder found - or the reason it was not.</summary>
        public static InstallAudit Audit(string repoRoot)
        {
            string why;
            var folder = Find(repoRoot, InstallAudit.FolderName, out why);
            return new InstallAudit(folder, why);
        }
    }

    /// <summary>
    /// Whether a product's files are where Revit looks, for one release.
    ///
    /// R-2 wants the window to show each product's REAL state rather than a
    /// remembered one: a folder deleted by hand, or a Revit uninstalled, must
    /// read as not installed the next time this window opens. So it is a look
    /// at the disk and never a record Heron kept.
    ///
    /// IT DOES NOT BUILD THE PATH. HeronPaths.RevitAddins does, because
    /// platform/README.md rule 3 says nothing else may - and this file tried
    /// to on 2026-09-21 and tools/check-structure.py refused it, which is the
    /// rule working rather than a rule being quoted. The folder reaches here
    /// through IRevitEnvironment.AddinsFolder, which asks tools\HeronRevit.ps1,
    /// which reads platform\heron-folders.json - the list HeronPaths writes
    /// for the scripts (Q-58, decided 2026-11-15; built 2026-11-16).
    /// HeronPaths.RevitAddins was named here before it existed: until then
    /// the scripts spelled the folder themselves.
    ///
    /// The path is built from APPDATA, which resolves anywhere. That it is the
    /// folder Revit really scans was seen on the owner's PC, 2026-09-21 - row
    /// AB4 in docs/needs-checking/group-ab.md.
    /// </summary>
    public sealed class InstalledProductsOnDisk : IInstalledProducts
    {
        private readonly IRevitEnvironment _revit;

        public InstalledProductsOnDisk(IRevitEnvironment revit)
        {
            if (revit == null) throw new ArgumentNullException("revit");
            _revit = revit;
        }

        public bool IsInstalled(HeronProduct product, string release)
        {
            if (product == null || string.IsNullOrEmpty(product.Folder)) return false;
            if (string.IsNullOrEmpty(product.Assembly)) return false;
            if (string.IsNullOrEmpty(release)) return false;

            // BOTH, not either. A manifest with no folder beside it is a Revit
            // that finds nothing; a folder with no manifest is a folder Revit
            // never looks in. Reporting Installed for half of that sends
            // somebody hunting for a tab that was never going to appear.
            // NOT BUILT HERE. Asked for, and a folder that could not be
            // found out reads as not installed rather than as a guess.
            var addins = _revit.AddinsFolder(release);
            if (string.IsNullOrEmpty(addins)) return false;
            var manifest = Path.Combine(addins, product.Addin ?? "");
            var assembly = Path.Combine(addins, product.Folder, product.Assembly);

            return File.Exists(manifest) && File.Exists(assembly);
        }
    }

    /// <summary>
    /// Whether a product has a build on this PC for a release, asked before
    /// the window offers the release at all.
    ///
    /// WHY THIS EXISTS. Until 2026-09-21 every Revit found on the machine
    /// could be ticked whether or not anything had been built for it, and the
    /// only way to find out was to press Install and read the refusal. The
    /// owner hit that five times in one evening. R-10 says a row that cannot
    /// be installed is greyed WITH THE REASON; this is what lets the release
    /// row obey it.
    ///
    /// IT LOOKS WHERE THE DEPLOY SCRIPT LOOKS, deliberately and to the letter.
    /// tools\deploy-addin.ps1 searches revit\&lt;project&gt;\bin for the product's
    /// assembly, keeps the paths carrying the configuration, and then the ones
    /// carrying the release as a whole folder. So does this. A window that
    /// looked somewhere else would grey a release the script would have
    /// installed happily - a worse defect than the one being fixed, because it
    /// would be wrong in the direction of refusing work that was possible.
    ///
    /// IT NEVER BUILDS ANYTHING and never starts a process. It is a directory
    /// read per product, cached for as long as the window is open: a machine
    /// with three Revits and one product asks the disk once.
    ///
    /// The path arithmetic is plain
    /// System.IO and runs anywhere, and tests\Heron.Installer.TestHost drives
    /// it against a real temporary folder; whether the folder it names is the
    /// one MSBuild really wrote to on the owner's PC is owed there.
    /// </summary>
    public sealed class BuildsOnDisk : IProductBuilds
    {
        private readonly string _repoRoot;
        private readonly string _configuration;

        /// <summary>
        /// Every path under one project's bin holding that project's assembly,
        /// read once. The window asks per release, and asking the disk eight
        /// times for one answer is how a window comes to take a second to open.
        /// </summary>
        private readonly Dictionary<string, List<string>> _found =
            new Dictionary<string, List<string>>(StringComparer.Ordinal);

        /// <summary>What Windows said about a project's bin it would not let this read.</summary>
        private readonly Dictionary<string, string> _unread =
            new Dictionary<string, string>(StringComparer.Ordinal);

        public BuildsOnDisk(string repoRoot, string configuration)
        {
            if (string.IsNullOrEmpty(repoRoot)) throw new ArgumentNullException("repoRoot");
            _repoRoot = repoRoot;
            _configuration = string.IsNullOrEmpty(configuration) ? "Release" : configuration;
        }

        public bool HasBuild(HeronProduct product, string release)
        {
            var project = ProjectOf(product);
            if (project == null || string.IsNullOrEmpty(release)) return false;

            foreach (var path in Builds(project, product.Assembly))
            {
                // THE CONFIGURATION AS A SUBSTRING AND THE RELEASE AS A WHOLE
                // FOLDER, which is what the script's two -like patterns mean.
                // Without the separators "2020" also matches a folder called
                // "2020-old", and neither -like nor IndexOf has a word
                // boundary of its own.
                if (path.IndexOf(_configuration, StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (IsAFolderInThePath(path, release)) return true;
            }

            return false;
        }

        public string CouldNotRead(HeronProduct product)
        {
            var project = ProjectOf(product);
            if (project == null) return null;

            string why;
            Builds(project, product.Assembly);
            return _unread.TryGetValue(project, out why) ? why : null;
        }

        public string BuildCommand(HeronProduct product, string release)
        {
            var project = ProjectOf(product);
            if (project == null || string.IsNullOrEmpty(release)) return null;

            // THE SAME COMMAND THE DEPLOY SCRIPT PRINTS when it refuses, and
            // it is spelled the way a Windows reader will retype it. Two
            // sentences telling a modeller to run two different commands for
            // one problem is how a person stops believing either.
            return "dotnet build revit\\" + project + "\\" + project + ".csproj" +
                   " -c " + _configuration +
                   " -p:RevitVersion=" + release;
        }

        /// <summary>
        /// The project folder, derived from the assembly name by dropping
        /// .dll - which is how tools\deploy-addin.ps1 derives it, and the
        /// only reason this file may know it at all without naming a product.
        /// </summary>
        private static string ProjectOf(HeronProduct product)
        {
            if (product == null || string.IsNullOrEmpty(product.Assembly)) return null;

            var assembly = product.Assembly;
            return assembly.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)
                ? assembly.Substring(0, assembly.Length - 4)
                : assembly;
        }

        private List<string> Builds(string project, string assembly)
        {
            List<string> cached;
            if (_found.TryGetValue(project, out cached)) return cached;

            var found = new List<string>();
            try
            {
                var bin = Path.Combine(_repoRoot, "revit", project, "bin");
                if (Directory.Exists(bin))
                    found.AddRange(Directory.GetFiles(bin, assembly, SearchOption.AllDirectories));
            }
            catch (Exception ex)
            {
                // COULD NOT LOOK IS NOT "THERE IS NOTHING". A folder this
                // account may not read, or a path Windows thinks is too long,
                // gives an empty list, and HasBuild answers no from it as it
                // always has - so which files an install uses does not move.
                // WHY is kept and said by CouldNotRead: until 2026-12-26 the
                // window said "Nothing has been built" here (row 5b-2346).
                found.Clear();
                _unread[project] = "Windows said: " + ex.Message;
            }

            _found[project] = found;
            return found;
        }

        /// <summary>
        /// `name` appears in `path` as a whole folder, under either
        /// separator. Windows writes one and the machine this was developed
        /// on writes the other, and the test host runs on the second.
        /// </summary>
        private static bool IsAFolderInThePath(string path, string name)
        {
            if (string.IsNullOrEmpty(path)) return false;

            foreach (var part in path.Split('\\', '/'))
                if (string.Equals(part, name, StringComparison.Ordinal)) return true;
            return false;
        }
    }

    /// <summary>
    /// Drives tools\deploy-addin.ps1 for one product and one release.
    ///
    /// EVERY RULE ABOUT COPYING LIVES IN THAT SCRIPT and none of them is
    /// repeated here: the runtime check that refuses a 2027 build for Revit
    /// 2024, the backup that rollback restores, the resources folder, the
    /// deps.json that .NET 8 and .NET 10 fail without, the verify-what-was-
    /// written step. Each was found by something going wrong once.
    ///
    /// Needs Windows - see PowerShellRunner for where it has run.
    /// </summary>
    public sealed class DeployScriptDeployer : IProductDeployer
    {
        private readonly string _repoRoot;
        private readonly string _configuration;
        private readonly IProductFiles _files;

        public DeployScriptDeployer(string repoRoot) : this(repoRoot, "Release", null) { }

        public DeployScriptDeployer(string repoRoot, string configuration)
            : this(repoRoot, configuration, null)
        {
        }

        /// <param name="files">
        /// Where the built files come from, or null to let the script find a
        /// build on this PC as it always has.
        ///
        /// THE ONLY DIFFERENCE BETWEEN THE TWO ROUTES IS THIS ARGUMENT. A
        /// build made here and a verified download are the same thing by the
        /// time they reach the script, which keeps one copy rule rather than
        /// two - R-31. Everything the script guards, it still guards: the
        /// runtime check reads the assembly in whichever folder it was given,
        /// so a downloaded 2024 asset named for 2020 is refused exactly as a
        /// local 2024 build would be. A download is not trusted for having
        /// been downloaded.
        /// </param>
        public DeployScriptDeployer(string repoRoot, string configuration, IProductFiles files)
        {
            if (string.IsNullOrEmpty(repoRoot)) throw new ArgumentNullException("repoRoot");
            _repoRoot = repoRoot;
            _configuration = string.IsNullOrEmpty(configuration) ? "Release" : configuration;
            _files = files;
        }

        /// <summary>
        /// Which build this deploys - Release unless a caller said otherwise.
        ///
        /// READ RATHER THAN REPEATED, and that is the whole reason it is
        /// public. BuildsOnDisk greys a release the window has no build for,
        /// and it has to look in the SAME configuration this deploys from or
        /// the two disagree: a window greying Release while the deploy reads
        /// Debug tells a modeller to build something that is already built.
        /// Nine correct Debug builds sitting in a folder the window never
        /// opens cost a full round trip on 2026-09-21 - the hardcoded
        /// "Release" above is exactly what was missed, and a second copy of
        /// that word somewhere else is how it gets missed again.
        /// </summary>
        public string Configuration { get { return _configuration; } }

        public DeployOutcome Deploy(HeronProduct product, string release)
        {
            if (product == null) throw new ArgumentNullException("product");

            var script = Path.Combine(_repoRoot, "tools", "deploy-addin.ps1");
            if (!File.Exists(script))
            {
                return DeployOutcome.Failed(
                    "'" + product.Name + "' could not be installed: the deploy script " +
                    "is missing from " + script + ". The Heron files are incomplete - " +
                    "fetch them again.");
            }

            // FETCHED BEFORE REVIT IS TOUCHED. The engine has already waited
            // for Revit to close by this point, and a download that fails
            // here changes nothing - the script is not started at all.
            var arguments = new List<string>
            {
                "-File", script,
                "-RevitVersion", release,
                "-Product", product.Id,
                "-Configuration", _configuration,
            };

            if (_files != null)
            {
                string why;
                var folder = _files.Folder(product, release, out why);
                if (folder == null)
                {
                    // THE SOURCE'S OWN SENTENCE, unchanged. It already names
                    // the cause - offline, blocked, missing from the release,
                    // did not arrive whole - and wrapping it in "could not be
                    // installed" would bury the half worth reading.
                    return DeployOutcome.Failed(
                        "'" + product.Name + "' was not installed for Revit " + release +
                        ". " + (why ?? "The files could not be obtained."));
                }

                arguments.Add("-FromFolder");
                arguments.Add(folder);
            }

            var run = PowerShellRunner.Run(arguments, 600);

            if (!run.Started)
            {
                return DeployOutcome.Failed(
                    "'" + product.Name + "' could not be installed: Windows PowerShell " +
                    "would not start. Heron installs by running a PowerShell script, so " +
                    "it cannot continue. (" + run.Output + ")");
            }

            if (run.ExitCode != 0)
            {
                return DeployOutcome.Failed(
                    "'" + product.Name + "' was not installed for Revit " + release +
                    ". " + LastMeaningfulLine(run.Output));
            }

            return DeployOutcome.Ok(
                "'" + product.Name + "' installed for Revit " + release + ".");
        }

        public DeployOutcome Remove(HeronProduct product, string release)
        {
            if (product == null) throw new ArgumentNullException("product");

            var script = Path.Combine(_repoRoot, "tools", "deploy-addin.ps1");
            if (!File.Exists(script))
            {
                return DeployOutcome.Failed(
                    "'" + product.Name + "' could not be removed: the deploy script " +
                    "is missing from " + script + ". Nothing was changed.");
            }

            // NOTHING IS DOWNLOADED TO DELETE SOMETHING. -Remove needs no
            // build and no asset - it reads the product list for the folder
            // name and takes that folder out. Fetching first would make an
            // uninstall depend on a network, which is the one operation a
            // user reaches for when things are already going wrong.
            var run = PowerShellRunner.Run(new[]
            {
                "-File", script,
                "-RevitVersion", release,
                "-Product", product.Id,
                "-Remove",
            }, 600);

            if (!run.Started)
            {
                return DeployOutcome.Failed(
                    "'" + product.Name + "' could not be removed: Windows PowerShell " +
                    "would not start. Nothing was changed. (" + run.Output + ")");
            }

            if (run.ExitCode != 0)
            {
                return DeployOutcome.Failed(
                    "'" + product.Name + "' was not removed from Revit " + release +
                    ". " + LastMeaningfulLine(run.Output));
            }

            var done = DeployOutcome.Ok(
                "'" + product.Name + "' removed from Revit " + release +
                ". Restart Revit to unload it.");
            done.LeftInPlace = LeftInPlace(run.Output);
            if (done.LeftInPlace != null) done.Message += " " + done.LeftInPlace;
            return done;
        }

        /// <summary>
        /// The script's line naming what it found in Heron's folder that is not
        /// Heron's and left there, or null - row 5b-2387. Public for the tests.
        /// </summary>
        public static string LeftInPlace(string output)
        {
            return LineStarting(output, "Left in place, not Heron's:");
        }

        private static string LineStarting(string output, string first)
        {
            foreach (var line in (output ?? "").Replace("\r", "").Split('\n'))
                if (line.StartsWith(first, StringComparison.Ordinal)) return line.Trim();
            return null;
        }

        /// <summary>
        /// The script's own last complaint, which is the sentence written for
        /// a person. Handing back the whole transcript would bury it.
        ///
        /// IN PLAIN WORDS SINCE 2026-11-08 - the owner's word ("do it what
        /// ever balance") after the window answered his Install with three
        /// lines that were each only a `dotnet build` command. The script's
        /// refusals END with the command to run, so the last line was the
        /// command and never the reason. Now: the refusals a person meets
        /// from this window are said in a sentence of their own (PlainReason),
        /// and any other refusal gives its explaining line, never the command
        /// under it. The script itself is unchanged - a developer running it
        /// still sees the whole message and the command.
        /// </summary>
        private static string LastMeaningfulLine(string output)
        {
            return PlainReason(output);
        }

        /// <summary>
        /// Why the deploy script refused, in a sentence for a modeller. Public
        /// so tests/Heron.Installer.TestHost can ask it without a PowerShell.
        /// </summary>
        public static string PlainReason(string output)
        {
            const string NoReason = "It stopped without saying why.";
            if (string.IsNullOrEmpty(output)) return NoReason;

            // THE ONES THIS WINDOW MEETS, matched on the script's own words
            // (tools/deploy-addin.ps1), so a reworded refusal falls through
            // to its own explaining line below rather than to a wrong one.
            if (output.Contains("is older than the code beside it"))
                return "The copy of Heron built on this PC is older than Heron's code, " +
                       "so it was not used. Build it again, then press Install.";
            if (output.Contains("so there is nothing to install for that release") ||
                output.Contains("has been built, but not in") ||
                output.Contains("Build for this release first"))
                return "Heron has not been built for this Revit on this PC yet. " +
                       "Build it, then press Install.";
            if (output.Contains("Close it and run this again"))
                return "That Revit is open. Close it, then press Install again.";

            // THE SCRIPT SAYS WHY IT STOPPED on one line of its own - an
            // unfinished removal since row 5b-2387, every refusal since row
            // 5b-2393. The error under it is folded at the width of a window,
            // so its last line is only the end of a sentence. What follows is
            // for a script from before that.
            const string NotFinished = "Not finished: ";
            var stopped = LineStarting(output, NotFinished);
            if (stopped != null) return stopped.Substring(NotFinished.Length);

            var lines = output.Replace("\r", "").Split('\n');
            for (var i = lines.Length - 1; i >= 0; i--)
            {
                var line = lines[i].Trim();
                if (line.Length == 0) continue;
                if (line.StartsWith("at ", StringComparison.Ordinal)) continue;
                if (line.StartsWith("+", StringComparison.Ordinal)) continue;
                // PowerShell's own "At C:\...\deploy-addin.ps1:513 char:9".
                if (line.StartsWith("At ", StringComparison.Ordinal) &&
                    line.Contains(" char:")) continue;
                // A COMMAND TO RUN IS NOT A REASON - the line above it is.
                if (line.StartsWith("dotnet ", StringComparison.Ordinal)) continue;
                if (line.StartsWith(".\\tools\\", StringComparison.Ordinal)) continue;
                return line;
            }

            return NoReason;
        }
    }

    /// <summary>
    /// Runs Python for PythonSetup - the plain command, in the Heron folder.
    ///
    /// THE SAME READING OF THE TWO STREAMS AS POWERSHELL, through
    /// PowerShellRunner.Start: pip prints a great deal on standard output
    /// while its warnings go to standard error, which is the shape that
    /// deadlocked a one-stream read (row 5b-78).
    ///
    /// UTF-8 BOTH WAYS. Python on a cp1252 console turns a character it cannot
    /// print into an exception; PYTHONIOENCODING asks it for UTF-8, and the
    /// streams are read as UTF-8 to match.
    ///
    /// STARTED ON A WINDOWS CI RUNNER by tests/Heron.Installer.TestHost
    /// (.github/workflows/windows.yml), on `dotnet` and on `cmd`. Never yet
    /// run on pip or heron-ready there - NEEDS-CHECKING Group EP.
    /// </summary>
    public sealed class ProcessProgramRunner : IProgramRunner
    {
        public ProgramRun Run(string program, IReadOnlyList<string> arguments, string folder, int timeoutSeconds)
        {
            var start = new ProcessStartInfo
            {
                FileName = program,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
            };
            if (!string.IsNullOrEmpty(folder)) start.WorkingDirectory = folder;
            start.Environment["PYTHONIOENCODING"] = "utf-8";
            if (arguments != null)
                foreach (var a in arguments) start.ArgumentList.Add(a);

            var run = PowerShellRunner.Start(start, timeoutSeconds);
            return new ProgramRun
            {
                Started = run.Started,
                ExitCode = run.ExitCode,
                Output = run.Output,
                TimedOut = run.TimedOut,
            };
        }
    }

    /// <summary>
    /// What ClaudeAppCopy needs to see, on Windows.
    ///
    /// NOT A HERON PATH, AND THAT IS WHY IT IS ALLOWED TO READ APPDATA HERE.
    /// platform/README.md rule 3 gives HeronPaths every path Heron owns, and
    /// this assembly cannot reference Heron.Core at all (its csproj says why).
    /// What is read here is where WINDOWS keeps another app's sandbox, and the
    /// two variables are read exactly as tools/heron-ready.py reads them for
    /// the same test. Nothing is ever written to any of it.
    ///
    /// SameEntry asks Windows for each path's volume and file index - the same
    /// identity Python's os.path.samefile compares on Windows - with a handle
    /// opened for attributes only, which needs no right to read the folder.
    ///
    /// SameEntry IS RUN ON A WINDOWS CI RUNNER by tests/Heron.Installer.TestHost
    /// (.github/workflows/windows.yml): a folder and a junction to it true, two
    /// folders false, a missing path null. The refusal it leads to was seen from
    /// inside a Store-built Claude on the owner's laptop, 2026-10-17 - row EP4.
    /// </summary>
    public sealed class WindowsClaudeAppLook : IClaudeAppLook
    {
        public string Roaming { get { return Environment.GetEnvironmentVariable("APPDATA"); } }

        public string Local { get { return Environment.GetEnvironmentVariable("LOCALAPPDATA"); } }

        public IReadOnlyList<string> Copies()
        {
            var found = new List<string>();
            var local = Local;
            if (string.IsNullOrEmpty(local)) return found;

            var packages = Path.Combine(local, "Packages");
            try
            {
                if (!Directory.Exists(packages)) return found;
                foreach (var app in Directory.GetDirectories(packages, ClaudeAppCopy.PackagePattern))
                {
                    var cache = Path.Combine(app, "LocalCache");
                    if (Directory.Exists(cache)) found.Add(cache);
                }
            }
            // A FOLDER THIS USER MAY NOT LIST IS "NO COPY SEEN", and the
            // install goes ahead - see ClaudeAppCopy on which mistake is worse.
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            found.Sort(StringComparer.OrdinalIgnoreCase);
            return found;
        }

        public IReadOnlyList<string> Names(string folder)
        {
            var names = new List<string>();
            try
            {
                if (!Directory.Exists(folder)) return names;
                foreach (var entry in Directory.GetFileSystemEntries(folder))
                    names.Add(Path.GetFileName(entry));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return names;
        }

        public bool? SameEntry(string first, string second)
        {
            if (!OperatingSystem.IsWindows()) return null;

            uint volumeA, volumeB;
            ulong indexA, indexB;
            if (!Identity(first, out volumeA, out indexA) || !Identity(second, out volumeB, out indexB))
                return null;

            // The volume and the file index, compared whole - the pair
            // os.path.samefile compares on Windows.
            return volumeA == volumeB && indexA == indexB;
        }

        private static bool Identity(string path, out uint volume, out ulong index)
        {
            volume = 0;
            index = 0;
            using (var handle = CreateFileW(path, FileReadAttributes, ShareAll, IntPtr.Zero,
                                            OpenExisting, BackupSemantics, IntPtr.Zero))
            {
                if (handle.IsInvalid) return false;

                FileInformation info;
                if (!GetFileInformationByHandle(handle, out info)) return false;

                volume = info.VolumeSerialNumber;
                index = ((ulong)info.FileIndexHigh << 32) | info.FileIndexLow;
                return true;
            }
        }

        private const uint FileReadAttributes = 0x80;
        private const uint ShareAll = 0x1 | 0x2 | 0x4;
        private const uint OpenExisting = 3;
        private const uint BackupSemantics = 0x02000000;

        [StructLayout(LayoutKind.Sequential)]
        private struct FileInformation
        {
            public uint FileAttributes;
            public System.Runtime.InteropServices.ComTypes.FILETIME CreationTime;
            public System.Runtime.InteropServices.ComTypes.FILETIME LastAccessTime;
            public System.Runtime.InteropServices.ComTypes.FILETIME LastWriteTime;
            public uint VolumeSerialNumber;
            public uint FileSizeHigh;
            public uint FileSizeLow;
            public uint NumberOfLinks;
            public uint FileIndexHigh;
            public uint FileIndexLow;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern SafeFileHandle CreateFileW(string name, uint access, uint share,
                                                         IntPtr security, uint disposition,
                                                         uint flags, IntPtr template);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetFileInformationByHandle(SafeFileHandle handle, out FileInformation info);
    }
}
