// Heron-Agent:  none
// Heron-Step:   18
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  test
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;
using Heron.Installer;

namespace Heron.Installer.TestHost
{
    /// <summary>
    /// The installer's audit line - R-27, Q-PE-15, the owner's answer of
    /// 2026-12-03 (WN-52, issue #1011): one line per product put in, updated
    /// or taken out, written to the audit log by path, without Heron.Core.
    ///
    /// WHAT THIS PROVES: each line is one JSON object in HeronAudit's shape -
    /// at, workflow, op, ok - with the product, its version and the release;
    /// a product already there reads "update", a removal "remove", a failed
    /// deploy "ok": false; the lines go into audit-YYYYMM.jsonl in the folder
    /// given, appended, never replacing what is there; and a folder that could
    /// not be found or written says so in the report while the install stays
    /// done. All in one temporary folder of its own, deleted after.
    ///
    /// WHAT IT CANNOT PROVE: that Get-HeronFolder resolves the Audit entry to
    /// %APPDATA%\Heron\audit on a real PC, or that the window shows the note.
    /// Those need Windows - NEEDS-CHECKING Group AF.
    /// </summary>
    internal static class AuditChecks
    {
        private sealed class NoRevitOpen : IRevitEnvironment
        {
            public IReadOnlyList<string> InstalledReleases() { return new[] { "2024", "2025" }; }
            public string AddinsFolder(string release) { return "/fake/Addins/" + release; }
            public IReadOnlyList<RunningRevit> RunningRevits() { return new RunningRevit[0]; }
        }

        private sealed class Deployer : IProductDeployer
        {
            private readonly string _failing;
            public Deployer(string failing) { _failing = failing; }

            public DeployOutcome Deploy(HeronProduct product, string release)
            {
                return product.Id + "@" + release == _failing
                    ? DeployOutcome.Failed("'" + product.Name + "' did not go in.")
                    : DeployOutcome.Ok("'" + product.Name + "' installed for Revit " + release + ".");
            }

            public DeployOutcome Remove(HeronProduct product, string release)
            {
                return DeployOutcome.Ok("'" + product.Name + "' removed from Revit " + release + ".");
            }
        }

        private sealed class There : IInstalledProducts
        {
            private readonly List<string> _pairs;
            public There(params string[] pairs) { _pairs = new List<string>(pairs); }
            public bool IsInstalled(HeronProduct product, string release)
            {
                return product != null && _pairs.Contains(product.Id + "@" + release);
            }
        }

        private const string Manifest = @"{
          ""products"": [
            { ""id"": ""tab-a"", ""name"": ""Tab A"", ""description"": ""d"", ""tab"": ""Tab A"",
              ""addin"": null, ""assembly"": null, ""addInId"": null, ""folder"": null,
              ""revit"": [""2024"",""2025""], ""requires"": [], ""version"": ""0.4.0"",
              ""partOf"": null, ""state"": ""SHIPPED"" },
            { ""id"": ""piece-one"", ""name"": ""Piece One"", ""description"": ""d"", ""tab"": ""Tab A"",
              ""addin"": ""One.addin"", ""assembly"": ""One.dll"", ""folder"": ""One"",
              ""addInId"": ""11111111-1111-1111-1111-111111111111"",
              ""revit"": [""2024"",""2025""], ""requires"": [], ""version"": ""0.4.0"",
              ""partOf"": ""tab-a"", ""state"": ""SHIPPED"" },
            { ""id"": ""piece-two"", ""name"": ""Piece Two"", ""description"": ""d"", ""tab"": ""Tab A"",
              ""addin"": ""Two.addin"", ""assembly"": ""Two.dll"", ""folder"": ""Two"",
              ""addInId"": ""22222222-2222-2222-2222-222222222222"",
              ""revit"": [""2024"",""2025""], ""requires"": [], ""version"": ""0.4.1"",
              ""partOf"": ""tab-a"", ""state"": ""SHIPPED"" }
          ]
        }";

        private static List<JsonElement> Lines(string file)
        {
            var found = new List<JsonElement>();
            foreach (var line in File.ReadAllLines(file))
            {
                if (line.Trim().Length == 0) continue;
                using (var doc = JsonDocument.Parse(line)) found.Add(doc.RootElement.Clone());
            }
            return found;
        }

        private static string Text(JsonElement e, string name)
        {
            JsonElement v;
            return e.TryGetProperty(name, out v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
        }

        /// <summary>
        /// The installer waits for the lock HeronAppend takes - row 5b-2346. The
        /// name is worked out here on its own, from HeronAppend's own words -
        /// FNV-1a, 64 bit, over the path in capitals - so a change to either
        /// side's name fails here and not on a PC with a Revit writing.
        /// </summary>
        private static void Turns(Action<bool, string> check, string folder, DateTime now,
                                  Func<InstallReport> one)
        {
            var sub = Path.Combine(folder, "turns");
            var file = InstallAudit.FileIn(sub, now);
            var report = one();

            var hash = 14695981039346656037UL;
            foreach (var c in file.ToUpperInvariant())
                unchecked
                {
                    hash = (hash ^ (byte)(c & 0xFF)) * 1099511628211UL;
                    hash = (hash ^ (byte)(c >> 8)) * 1099511628211UL;
                }
            using (var gate = new Mutex(false, "Global\\Heron.Append." + hash.ToString("x16")))
            {
                gate.WaitOne();
                var writer = new Thread(delegate () { new InstallAudit(sub, null).Record(report, now); });
                writer.Start();
                var wrote = writer.Join(400);
                var early = File.Exists(file) && new FileInfo(file).Length > 0;
                gate.ReleaseMutex();
                writer.Join();
                check(!wrote && !early,
                      "while an add-in holds the log's lock, the installer waits its turn");
                check(File.Exists(file) && Lines(file).Count == 1 && report.AuditNote == null,
                      "and writes its line when the lock is let go");
            }

            // BUSY FOR A MOMENT, held as another program may hold it: tried
            // again, not lost.
            var busy = one();
            using (var held = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var writer = new Thread(delegate () { new InstallAudit(sub, null).Record(busy, now); });
                writer.Start();
                Thread.Sleep(30);
                held.Dispose();
                writer.Join();
            }
            check(Lines(file).Count == 2 && busy.AuditNote == null,
                  "a log another program holds for a moment is tried again, and the line is not lost");
        }

        internal static void Run(Action<bool, string> check, Func<string, string[], bool> names)
        {
            Console.WriteLine();
            Console.WriteLine("R-27, WN-52 - ONE AUDIT LINE PER PRODUCT, BY PATH, WITHOUT HERON.CORE");

            var manifest = ProductManifest.Parse(Manifest);
            var folder = Path.Combine(Path.GetTempPath(), "heron-audit-" + Guid.NewGuid().ToString("N"));
            try
            {
                // An install of piece-one on 2024 (already there - an update)
                // and 2025 (new), and piece-two on 2024 failing.
                var engine = new InstallEngine(new NoRevitOpen(), new Deployer("piece-two@2024"));
                engine.Pause = delegate { };
                engine.AlreadyThere = new There("piece-one@2024");
                engine.Audit = new InstallAudit(folder, null);
                var report = engine.Install(manifest, new[] { "piece-one", "piece-two" }, new[] { "2024", "2025" });

                var now = DateTime.UtcNow;
                var file = InstallAudit.FileIn(folder, now);
                check(Path.GetFileName(file) == "audit-" + now.ToString("yyyyMM") + ".jsonl",
                      "the month's file is audit-YYYYMM.jsonl, HeronAudit's own naming");
                check(File.Exists(file), "the lines went into that file, in the folder given");
                var lines = File.Exists(file) ? Lines(file) : new List<JsonElement>();
                check(lines.Count == report.Results.Count && lines.Count == 4,
                      "one line per product per release - four results, four lines");
                check(report.AuditNote == null, "and nothing was lost, so the report has no audit note");

                var allShaped = lines.Count > 0;
                foreach (var l in lines)
                {
                    JsonElement ok;
                    allShaped &= Text(l, "at") != null && Text(l, "workflow") == "" && Text(l, "op") != null
                                 && l.TryGetProperty("ok", out ok)
                                 && (ok.ValueKind == JsonValueKind.True || ok.ValueKind == JsonValueKind.False)
                                 && Text(l, "product") != null && Text(l, "version") != null
                                 && Text(l, "release") != null && Text(l, "source") == "installer";
                }
                check(allShaped, "each line is one JSON object in HeronAudit's shape - at, workflow, op, ok - "
                                 + "with source, product, version and release as text");

                Func<string, string, JsonElement?> lineFor = (product, release) =>
                {
                    foreach (var l in lines)
                        if (Text(l, "product") == product && Text(l, "release") == release) return l;
                    return null;
                };
                var updated = lineFor("piece-one", "2024");
                var fresh = lineFor("piece-one", "2025");
                var failed = lineFor("piece-two", "2024");
                check(updated.HasValue && Text(updated.Value, "op") == "update",
                      "a product that was already there for the release is written as an UPDATE");
                check(fresh.HasValue && Text(fresh.Value, "op") == "install",
                      "one that was not is written as an INSTALL");
                check(fresh.HasValue && Text(fresh.Value, "version") == "0.4.0"
                      && failed.HasValue && Text(failed.Value, "version") == "0.4.1",
                      "each line carries ITS product's version from the product list");
                check(failed.HasValue && failed.Value.GetProperty("ok").ValueKind == JsonValueKind.False,
                      "a product that did not go in is written ok: false - the log never claims it");
                check(fresh.HasValue && fresh.Value.GetProperty("ok").ValueKind == JsonValueKind.True,
                      "and one that did, ok: true");

                Turns(check, folder, now, delegate ()
                {
                    var quiet = new InstallEngine(new NoRevitOpen(), new Deployer(null));
                    quiet.Pause = delegate { };
                    return quiet.Install(manifest, new[] { "piece-one" }, new[] { "2025" });
                });

                // A REMOVAL, into the same file: appended, never replacing.
                var screen = InstallerScreen.Build(manifest, new[] { "2024" }, null, new There("piece-one@2024"), null);
                var removing = new InstallEngine(new NoRevitOpen(), new Deployer(null));
                removing.Pause = delegate { };
                removing.Audit = new InstallAudit(folder, null);
                var gone = removing.Apply(manifest, new string[0], new[] { "2024" }, screen.ToRemove(new string[0]));
                var after = Lines(file);
                check(gone.Removed == 1 && after.Count == lines.Count + 1,
                      "a removal adds its line to the same file - appended, the four before it kept");
                check(after.Count > 0 && Text(after[after.Count - 1], "op") == "remove",
                      "and it is written as a REMOVE");

                // A RUN WITH NOTHING TO DO WRITES NOTHING.
                var idle = new InstallEngine(new NoRevitOpen(), new Deployer(null));
                idle.Audit = new InstallAudit(folder, null);
                idle.Install(manifest, new string[0], new[] { "2024" });
                check(Lines(file).Count == after.Count, "a run that did nothing writes no line");

                // NO FOLDER: said, never silent - and the install is still done.
                var lost = new InstallEngine(new NoRevitOpen(), new Deployer(null));
                lost.Pause = delegate { };
                lost.Audit = new InstallAudit(null, "Heron's folder list has no folder called 'Audit'");
                var lostReport = lost.Install(manifest, new[] { "piece-one" }, new[] { "2024" });
                check(lostReport.Installed == 1 && lostReport.Failed == 0,
                      "an audit folder that could not be found never fails the install");
                check(lostReport.AuditNote != null && names(lostReport.AuditNote, new[] { "1 line", "audit", "'Audit'" }),
                      "and the report says one audit line was lost, and why");

                // A FOLDER THAT IS A FILE: the write fails, and is said.
                var blocker = Path.Combine(folder, "not-a-folder");
                File.WriteAllText(blocker, "x");
                var blocked = new InstallEngine(new NoRevitOpen(), new Deployer(null));
                blocked.Pause = delegate { };
                blocked.Audit = new InstallAudit(blocker, null);
                var blockedReport = blocked.Install(manifest, new[] { "piece-one" }, new[] { "2025" });
                check(blockedReport.Installed == 1 && blockedReport.AuditNote != null,
                      "a log that cannot be written is said in the report, and the install still stands");

                // NO AUDIT ASKED FOR: nothing written, nothing said.
                var none = new InstallEngine(new NoRevitOpen(), new Deployer(null));
                none.Pause = delegate { };
                var noneReport = none.Install(manifest, new[] { "piece-one" }, new[] { "2025" });
                check(noneReport.AuditNote == null, "an engine given no audit writes nothing and says nothing");

                // AN EMPTY RESULT still writes a line a reader can parse.
                var odd = new InstallResult();
                check(InstallAudit.Line(odd, now).StartsWith("{") && JsonDocument.Parse(InstallAudit.Line(odd, now)) != null,
                      "an empty result still writes one line that parses");
            }
            finally
            {
                try { Directory.Delete(folder, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        }
    }
}
