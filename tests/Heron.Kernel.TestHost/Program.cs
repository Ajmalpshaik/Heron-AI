// Heron-Agent:  none
// Heron-Step:   1
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  platform
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using Heron.Core;

namespace Heron.Kernel.TestHost
{
    /// <summary>
    /// RUNS the kernel classes that nothing had ever run.
    ///
    /// FRAGMENT-ISSUES section 5b, row 7: of the ten kernel classes, four
    /// were named by no test at all - HeronStop, HeronUnits, HeronIdentity
    /// and HeronAtomicWrite. Row 7 calls HeronUnits the one that matters,
    /// because row 3 is a units-guard defect and the proof for it had to be
    /// written in a throwaway console project for want of anywhere to put it.
    ///
    /// THIS CALLS THE CODE. Every other suite in this repository that tests
    /// C# reads the source as TEXT and checks a claim about it, which is the
    /// right tool for "does this file still say what it must" and the wrong
    /// one for "what does this function return for NaN". Both kinds are
    /// wanted; only one of them was here.
    ///
    /// No Revit, no Windows, no model. Every check below runs on a plain
    /// Linux container - which is also the honest limit: this says nothing
    /// about what Revit does with a value that gets past a guard.
    ///
    /// WHAT IT DELIBERATELY DOES NOT TOUCH:
    ///
    ///   HeronIdentity.InstallationId  reads, and on a first run WRITES, a
    ///     file in the user's own DATA folder. A test that creates something
    ///     in %APPDATA%\Heron on the owner's PC has changed his installation
    ///     to check it. The two functions that mint are covered instead.
    ///
    ///   HeronConfig.Load / Save       read and write the real heron.config.
    ///     GetBool is exercised through a config built in memory, which is
    ///     the part row 8 is about. The one check that needs a file runs only
    ///     where the data folder can be pointed at a scratch one.
    ///
    ///   HeronAudit, HeronLease, HeronOperationRegistry
    ///     already have suites that name them. Row 7 counted them; they are
    ///     not this host's job - with the two exceptions below.
    ///
    /// HeronLease's RULE is run here since 2026-11-16, in section 11, for the
    /// one question tests/test_bridge_roundtrip.py cannot answer through the
    /// pipe: that a lease held while a job waits for the modeller outlasts
    /// its lifetime (row 5b-1745). That takes minutes of real time, so it is
    /// asked of HeronLeaseState on a clock passed in - never of the one lease
    /// a process has, and never reading heron.config.
    ///
    /// HeronPermissions WAS on that list, and came off it on 2026-09-28 with
    /// D-106. Its suites read it as TEXT, which was enough while it had one
    /// switch; with three, and a rule about which combinations let which
    /// level through, the question is what Allows() RETURNS for each of the
    /// eight - and only running it answers that. Section 8 does, through the
    /// overloads that take a config built in memory, so the owner's own
    /// heron.config is never read or written to check it.
    ///
    /// HeronOperationRegistry is RUN here too since 2026-10-17, in section 9,
    /// for one question its text suites cannot answer: whether the show door
    /// and the temporary isolate really pass the gate with every switch off.
    /// That is the registry's level and section 8's rule together, and only
    /// running both says it. Section 12 (2026-11-16) runs the one sentence
    /// both of the add-in's refusals of an undeclared name read (row 5b-1742).
    /// </summary>
    internal static class Program
    {
        private static int _checks;
        private static readonly List<string> Failures = new List<string>();

        private static void Check(bool condition, string what)
        {
            _checks++;
            Console.WriteLine("  {0}  {1}", condition ? "ok  " : "FAIL", what);
            if (!condition) Failures.Add(what);
        }

        private static int Main()
        {
            Console.WriteLine("Heron kernel, run rather than read - no Revit, no Windows.");
            Console.WriteLine();

            Units();
            Paths();
            Runs();
            Identity();
            Stop();
            AtomicWrite();
            Append();
            Config();
            Permissions();
            ShowDoor();
            SourceScan();
            LeaseHeld();
            Undeclared();

            Console.WriteLine();
            if (Failures.Count > 0)
            {
                Console.WriteLine("FAILED  {0} of {1} check(s)", Failures.Count, _checks);
                foreach (var failure in Failures) Console.WriteLine("  - {0}", failure);
                return 1;
            }
            Console.WriteLine("PASS    {0} checks, and four kernel classes are no longer", _checks);
            Console.WriteLine("        named by nothing.");
            return 0;
        }

        // ------------------------------------------------------------------
        // HeronUnits - row 7 calls this the one that matters, because row 3
        // is about a caller that wrote the bound out by hand instead of
        // asking this.
        // ------------------------------------------------------------------
        private static void Units()
        {
            Console.WriteLine("1. HeronUnits - the guard two callers used to hand-roll");

            Check(!HeronUnits.IsUsableMillimetres(double.NaN),
                  "NaN is refused");
            Check(!HeronUnits.IsUsableMillimetres(double.PositiveInfinity)
                  && !HeronUnits.IsUsableMillimetres(double.NegativeInfinity),
                  "both infinities are refused");
            Check(HeronUnits.IsUsableMillimetres(0.0),
                  "zero is allowed through - a legitimate number and a "
                  + "meaningless move, refused where the operation can say why");
            Check(HeronUnits.IsUsableMillimetres(HeronUnits.MaxMillimetres)
                  && HeronUnits.IsUsableMillimetres(-HeronUnits.MaxMillimetres),
                  "the bound itself is usable, at both signs");
            Check(!HeronUnits.IsUsableMillimetres(HeronUnits.MaxMillimetres * 1.000001)
                  && !HeronUnits.IsUsableMillimetres(-HeronUnits.MaxMillimetres * 1.000001),
                  "past the bound is refused, at both signs");

            // THE SHAPE OF ROW 3, DEMONSTRATED RATHER THAN DESCRIBED. Two
            // sites tested `mm > Max || mm < -Max` beside the call instead of
            // asking the guard. Every comparison against NaN is false, so
            // that pair waves NaN through - and the next line converted it
            // and handed it to Revit. This is here so that anybody tempted to
            // write the bound out again can watch it fail.
            var handRolled = double.NaN > HeronUnits.MaxMillimetres
                             || double.NaN < -HeronUnits.MaxMillimetres;
            Check(handRolled == false,
                  "the hand-rolled pair `mm > Max || mm < -Max` says NaN is "
                  + "FINE - which is why the bound lives in one place");

            Check(double.IsNaN(HeronUnits.MillimetresToFeet(double.NaN)),
                  "and nothing downstream rescues it: MillimetresToFeet(NaN) "
                  + "is NaN");

            // The conversion itself, because a guard on a wrong number is not
            // worth much. 304.8 mm is exactly one foot.
            var foot = HeronUnits.MillimetresToFeet(304.8);
            Check(Math.Abs(foot - 1.0) < 1e-9,
                  "304.8 mm is one foot (" + foot.ToString("R", CultureInfo.InvariantCulture) + ")");
        }

        // ------------------------------------------------------------------
        // HeronPaths.IsSafeToDelete - row 1. The sibling-folder case had
        // never been run by anything.
        // ------------------------------------------------------------------
        private static void Paths()
        {
            Console.WriteLine();
            Console.WriteLine("2. HeronPaths.IsSafeToDelete - a folder NAMED like Heron's is not inside it");

            var derived = Path.GetFullPath(HeronPaths.Derived);
            var data = Path.GetFullPath(HeronPaths.Data);

            Check(HeronPaths.IsSafeToDelete(Path.Combine(derived, "logs")),
                  "something inside DERIVED is safe to delete");
            Check(HeronPaths.IsSafeToDelete(derived),
                  "DERIVED itself is safe to delete - docs/06 says the whole "
                  + "folder is rebuildable");
            Check(!HeronPaths.IsSafeToDelete(data)
                  && !HeronPaths.IsSafeToDelete(Path.Combine(data, "audit")),
                  "DATA and everything under it is the user's, and is refused");

            // ROW 1, VERBATIM. %LOCALAPPDATA%\HeronBackup\anything used to
            // start with %LOCALAPPDATA%\Heron as plain text and read as SAFE.
            foreach (var sibling in new[] { "Backup", "-old", ".bak", " backup" })
            {
                var stranger = derived + sibling;
                Check(!HeronPaths.IsSafeToDelete(stranger)
                      && !HeronPaths.IsSafeToDelete(Path.Combine(stranger, "anything")),
                      "'" + Path.GetFileName(stranger) + "' is a different folder, and is refused");
            }

            Check(!HeronPaths.IsSafeToDelete(null) && !HeronPaths.IsSafeToDelete(""),
                  "nothing is not a path, and is refused");
            var parent = Path.GetDirectoryName(derived);
            Check(parent != null && !HeronPaths.IsSafeToDelete(parent),
                  "the folder DERIVED sits in is refused - deleting it would "
                  + "take everything else with it");
            Check(!HeronPaths.IsSafeToDelete(Path.Combine(derived, "..", "..")),
                  "and a path that climbs back out with .. is refused, "
                  + "because the comparison is made after it is resolved");

            // D-135: the Companion's notes moved to the temporary folder, so a
            // chat inside a Microsoft Store Claude and this add-in name one
            // folder. Still DERIVED - a cleanup may take it - and the
            // temporary folder itself, which holds other programs' files, is not.
            var companion = Path.GetFullPath(HeronPaths.Companion);
            var temp = Path.GetFullPath(Path.GetTempPath());
            Check(string.Equals(companion,
                                Path.GetFullPath(Path.Combine(temp, "Heron", "companion")),
                                StringComparison.OrdinalIgnoreCase),
                  "the Companion's folder is <temp>\\Heron\\companion (" + companion + ")");
            Check(!companion.StartsWith(derived, StringComparison.OrdinalIgnoreCase),
                  "and not under %LOCALAPPDATA%\\Heron, which a Store Claude keeps a copy of");
            Check(HeronPaths.IsSafeToDelete(companion)
                  && HeronPaths.IsSafeToDelete(Path.Combine(companion, "chat-1.json")),
                  "it is DERIVED: safe to delete, and so is a note in it");
            Check(!HeronPaths.IsSafeToDelete(temp)
                  && !HeronPaths.IsSafeToDelete(Path.Combine(temp, "someone-elses.txt")),
                  "the temporary folder itself, and another program's file in it, are refused");

            RevitStyleTemp();
        }

        // ------------------------------------------------------------------
        // FRAGMENT-ISSUES 5b-1100 (D-136). Revit runs with a temporary folder
        // of its own - a GUID-named sub-folder of the user's, new at each
        // start, seen on the owner's laptop on 2026-10-18 as
        // Temp\63835622-bdd8-4d57-a4a9-19a6afb83cd6 - while every chat writes
        // its note in the user's. So the button read <GUID>\Heron\companion
        // and said no chat was running while four were.
        //
        // Planted here as Revit has it: TMP, TEMP and TMPDIR all naming such a
        // folder under a scratch folder that stands for the user's own, which
        // is deleted after. Path.GetTempPath() reads TMP on Windows and TMPDIR
        // elsewhere, so the plant reaches it on both. tests/test_data_home.py
        // section 6 plants the same on the chat's side.
        // ------------------------------------------------------------------
        private static void RevitStyleTemp()
        {
            const string revit = "63835622-bdd8-4d57-a4a9-19a6afb83cd6";
            var names = new[] { "TMP", "TEMP", "TMPDIR" };
            var saved = new Dictionary<string, string>();
            foreach (var name in names) saved[name] = Environment.GetEnvironmentVariable(name);
            var user = Path.Combine(Path.GetFullPath(Path.GetTempPath()),
                                    "heron-kernel-temp-" + Guid.NewGuid().ToString("N"));
            Func<string, string> companionIn = folder =>
            {
                foreach (var name in names) Environment.SetEnvironmentVariable(name, folder);
                return Path.GetFullPath(HeronPaths.Companion);
            };
            Func<string, string, bool> same = (a, b) => string.Equals(
                Path.GetFullPath(a).TrimEnd(Path.DirectorySeparatorChar),
                Path.GetFullPath(b).TrimEnd(Path.DirectorySeparatorChar),
                StringComparison.OrdinalIgnoreCase);
            var shared = Path.Combine(user, "Heron", "companion");
            try
            {
                Directory.CreateDirectory(user);
                var revitTemp = Path.Combine(user, revit);

                var got = companionIn(revitTemp);
                Check(same(Path.GetTempPath(), revitTemp),
                      "the plant took: Path.GetTempPath() names the Revit-style folder ("
                      + Path.GetTempPath() + ")");
                Check(same(got, shared),
                      "with a Revit-style temporary folder the Companion's folder is still the "
                      + "user's <temp>\\Heron\\companion, where every chat writes (" + got + ")");
                Check(same(HeronPaths.SharedDerived, Path.Combine(user, "Heron")),
                      "and SharedDerived is the user's <temp>\\Heron (" + HeronPaths.SharedDerived + ")");
                Check(HeronPaths.IsSafeToDelete(got) && !HeronPaths.IsSafeToDelete(revitTemp)
                      && !HeronPaths.IsSafeToDelete(user),
                      "still DERIVED and safe to delete - and Revit's own temporary folder, and the "
                      + "user's, are refused");

                got = companionIn(Path.Combine(user, revit.ToUpperInvariant()) + Path.DirectorySeparatorChar);
                Check(same(got, shared),
                      "in capitals and with a separator at its end, as GetTempPath gives it (" + got + ")");

                got = companionIn(Path.Combine(user, "0f8fad5b-d9cb-469f-a165-70867728950e", revit));
                Check(same(got, shared),
                      "every GUID-named level is stepped out of, so a PC whose own temporary folder "
                      + "is named like one still gives both sides one folder (" + got + ")");

                // THE NEGATIVE CASES: a temporary folder not named like Revit's
                // is used as it is, as D-135 had it. A Remote Desktop session's
                // numbered one is in every process's TMP in that session, the
                // chat's too, so stepping out of it would split the two again.
                foreach (var kept in new[] { "2", revit.Replace("-", ""), "{" + revit + "}",
                                             revit.Substring(0, 35) + "g", revit + "-old" })
                {
                    var folder = Path.Combine(user, kept);
                    got = companionIn(folder);
                    Check(same(got, Path.Combine(folder, "Heron", "companion")),
                          "a temporary folder named '" + kept + "' is used as it is (" + got + ")");
                }
            }
            finally
            {
                foreach (var name in names) Environment.SetEnvironmentVariable(name, saved[name]);
                try { Directory.Delete(user, true); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        // ------------------------------------------------------------------
        // HeronPaths.Runs and HeronRuns - the run records a fragment write
        // leaves for heron_run_record (FRAGMENT-ISSUES 5b-407). DERIVED, so a
        // cleanup may take them; never DATA, which no cleanup may reach.
        //
        // THE ONLY CHECKS HERE THAT WRITE UNDER DERIVED, and they write into
        // a scratch folder of their own inside it and delete it after. A
        // prune is guarded by IsSafeToDelete, and that guard answers yes only
        // under DERIVED - so a prune can only be shown deleting anything from
        // there. DERIVED is the folder docs/06 calls safe to delete at any
        // moment; nothing here touches DATA or the real runs folder's files.
        // ------------------------------------------------------------------
        private static void Runs()
        {
            Console.WriteLine();
            Console.WriteLine("2b. HeronPaths.Runs and HeronRuns - the run records, DERIVED and pruned");

            var derived = Path.GetFullPath(HeronPaths.Derived);
            var data = Path.GetFullPath(HeronPaths.Data);
            var runs = Path.GetFullPath(HeronPaths.Runs);

            Check(runs == Path.Combine(derived, "runs"),
                  "Runs is the `runs` folder under DERIVED - the one the bridge client "
                  + "names as RUNS_DIR (" + runs + ")");
            Check(!runs.StartsWith(data + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                  && runs != data,
                  "and is not under DATA, where the audit trail it is linked to lives");
            Check(Directory.Exists(runs), "the path manager makes it, as it makes the others");
            Check(HeronPaths.IsSafeToDelete(runs)
                  && HeronPaths.IsSafeToDelete(Path.Combine(runs, "wf-20261009-133432-0042-a1b2.json")),
                  "IsSafeToDelete says yes to it and to a record in it - a prune is allowed");

            Check(HeronRuns.IsRunId("wf-20261009-133432-0042-a1b2")
                  && HeronRuns.IsRunId(HeronIdentity.NewWorkflowId()),
                  "a workflow id, as HeronIdentity mints one, is a run id");
            var refused = new[] { null, "", "wf-", "../wf-1", "wf-1/../../x", "wf-1.json",
                                  "C:wf-1", "wf 1", "run-1", "wf-1\\x" };
            var allRefused = true;
            foreach (var id in refused)
            {
                if (HeronRuns.IsRunId(id) || HeronRuns.PathFor(runs, id) != null) allRefused = false;
            }
            Check(allRefused,
                  "and nothing that could be a path out of the folder is one - a separator, a "
                  + "dot, a drive, a space, another prefix");

            var scratch = Path.Combine(derived, "kernel-runs-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            try
            {
                const string id = "wf-20261009-133432-0042-a1b2";
                Check(HeronRuns.Write(scratch, id, "{\"record\": 1}"),
                      "a record is written, folder and all");
                var path = HeronRuns.PathFor(scratch, id);
                Check(path != null && File.ReadAllText(path) == "{\"record\": 1}"
                      && !File.Exists(path + ".tmp"),
                      "whole, through HeronAtomicWrite, with no .tmp left behind");
                Check(!HeronRuns.Write(scratch, "../escape", "{}")
                      && !File.Exists(Path.Combine(derived, "escape.json")),
                      "an id that is not a run id writes nothing and says so");
                Check(!HeronRuns.Write(scratch, "wf-empty", ""),
                      "and an empty record is not written at all");

                var now = new DateTime(2026, 10, 17, 12, 0, 0, DateTimeKind.Utc);
                var old = HeronRuns.PathFor(scratch, "wf-20260901-000000-0001-aaaa");
                var fresh = HeronRuns.PathFor(scratch, "wf-20261016-000000-0002-bbbb");
                var stranger = Path.Combine(scratch, "notes.json");
                var oddName = Path.Combine(scratch, "wf-..json");
                foreach (var one in new[] { old, fresh, stranger, oddName })
                {
                    File.WriteAllText(one, "{}");
                }
                File.SetLastWriteTimeUtc(old, now.AddDays(-30));
                File.SetLastWriteTimeUtc(fresh, now.AddDays(-1));
                File.SetLastWriteTimeUtc(stranger, now.AddDays(-30));
                File.SetLastWriteTimeUtc(oddName, now.AddDays(-30));
                File.SetLastWriteTimeUtc(path, now.AddDays(-30));

                Check(HeronRuns.Prune(scratch, 0, now) == 0 && File.Exists(old),
                      "retainDays below 1 prunes nothing - zero must not mean keep nothing");
                var deleted = HeronRuns.Prune(scratch, 14, now);
                Check(deleted == 2 && !File.Exists(old) && !File.Exists(path),
                      "a prune at 14 days deletes the two records older than that - found "
                      + deleted);
                Check(File.Exists(fresh), "and keeps the one written yesterday");
                Check(File.Exists(stranger) && File.Exists(oddName),
                      "and never touches a file that is not a record, however old");

                // OUTSIDE DERIVED, A PRUNE DELETES NOTHING - the guard, not the
                // name, decides. The temp folder stands in for anywhere that is
                // not Heron's own: DATA is not written to check it.
                var outside = Path.Combine(Path.GetTempPath(),
                                           "heron-runs-" + Guid.NewGuid().ToString("N").Substring(0, 8));
                try
                {
                    Check(HeronRuns.Write(outside, id, "{}"), "a record can be written anywhere it is told");
                    File.SetLastWriteTimeUtc(HeronRuns.PathFor(outside, id), now.AddDays(-30));
                    Check(HeronRuns.Prune(outside, 14, now) == 0
                          && File.Exists(HeronRuns.PathFor(outside, id)),
                          "but a prune outside DERIVED deletes nothing, because IsSafeToDelete says no");
                }
                finally
                {
                    try { Directory.Delete(outside, true); } catch (IOException) { }
                }
            }
            finally
            {
                try { Directory.Delete(scratch, true); } catch (IOException) { }
            }
        }

        // ------------------------------------------------------------------
        // HeronIdentity - row 6. One minter, and the property the format is
        // for.
        // ------------------------------------------------------------------
        private static void Identity()
        {
            Console.WriteLine();
            Console.WriteLine("3. HeronIdentity - the workflow id, and what its time prefix is FOR");

            var shape = new Regex(@"^wf-\d{8}-\d{6}-\d{4}-[0-9a-f]{4}$");
            var minted = new List<string>();
            for (var i = 0; i < 5; i++) minted.Add(HeronIdentity.NewWorkflowId());

            Check(minted.TrueForAll(id => shape.IsMatch(id)),
                  "every id has the documented shape wf-YYYYMMDD-HHMMSS-NNNN-xxxx "
                  + "(" + minted[0] + ")");
            Check(new List<string>(new HashSet<string>(minted)).Count == minted.Count,
                  "five in a row are five different ids");

            // THE ONE THING THE TIME PREFIX BUYS, which is why row 6 deleted
            // the other minter rather than keeping both: audit-YYYYMM.jsonl
            // can be sorted by workflow id and come out in the order the
            // requests arrived.
            var sorted = new List<string>(minted);
            sorted.Sort(StringComparer.Ordinal);
            Check(sorted.Equals(minted) || string.Join(",", sorted.ToArray())
                      == string.Join(",", minted.ToArray()),
                  "sorting them as text puts them back in the order they were "
                  + "minted - the property a bare GUID slice cannot give");

            var one = HeronIdentity.ForKnowledge("fragment", "count-elements");
            var two = HeronIdentity.ForKnowledge("fragment", "count-elements");
            Check(one == two && !string.IsNullOrEmpty(one),
                  "a knowledge id is derived from identity, so the same "
                  + "fragment gets the same id twice (" + one + ")");
            Check(one != HeronIdentity.ForKnowledge("fragment", "count-ducts"),
                  "and a different one does not");
        }

        // ------------------------------------------------------------------
        // HeronStop - row 2. The emergency stop, named by no test.
        // ------------------------------------------------------------------
        private static void Stop()
        {
            Console.WriteLine();
            Console.WriteLine("4. HeronStop - set by a person, cleared by a person");

            Check(!HeronStop.IsStopped, "starts clear");

            // D-129. The run clock reads the COUNT, not the flag, so a stop
            // asked while already stopped still reaches a running fragment,
            // and a read begun while stopped is not tripped by the old one.
            var asked = HeronStop.Requests;
            Check(HeronStop.Stop(), "Stop() reports that THIS call changed it");
            Check(HeronStop.Requests == asked + 1, "and the stop count moved by one");
            Check(!HeronStop.Stop(), "and a second Stop() reports that it did not");
            Check(HeronStop.Requests == asked + 2,
                  "while the count moves again - a second stop is still a stop asked for");
            Check(HeronStop.IsStopped, "stopped");

            // ROW 2. The message used to send the reader to "Heron AI >
            // Emergency Stop", a ribbon button removed on 2026-09-06 (D-46).
            // It names no button now, because the only thing that calls
            // Resume() is EmergencyStopCommand and that command has no ribbon
            // entry either - naming the Heron button instead would have been
            // the same defect with a newer name.
            Check(HeronStop.Message.IndexOf("Emergency Stop", StringComparison.OrdinalIgnoreCase) < 0,
                  "the refusal does not send anybody to a button that was removed");
            Check(HeronStop.Message.IndexOf("Ctrl+Z", StringComparison.Ordinal) >= 0,
                  "and it still says the one thing that helps: Ctrl+Z");
            Check(HeronStop.Message.IndexOf("Nothing was sent to Revit", StringComparison.Ordinal) >= 0,
                  "and says plainly that nothing was sent");

            // THE KILL SWITCH WAS BUILT ON 2026-10-17, SO THE WAY OUT IS
            // NAMED (D-129). HeronStop's own rule: whoever builds what sets
            // the flag owns this sentence, the same day. A restart is the one
            // thing that clears it - nothing over the bridge resumes.
            Check(HeronStop.Message.IndexOf("until Revit is restarted", StringComparison.Ordinal) >= 0,
                  "and it names the one way out there is: restarting Revit");
            Check(HeronStop.Message.EndsWith(HeronStop.StaysStopped, StringComparison.Ordinal),
                  "in the same words every other answer about a stop uses");
            Check(HeronStop.StaysStopped.IndexOf("Nothing was sent", StringComparison.OrdinalIgnoreCase) < 0,
                  "and that shared half claims nothing about this request - a job the run "
                  + "clock stopped part way DID reach Revit");

            Check(HeronStop.Resume(), "Resume() reports that THIS call changed it");
            Check(HeronStop.Requests == asked + 2, "and resuming leaves the stop count alone");
            Check(!HeronStop.Resume(), "and a second Resume() reports that it did not");
            Check(!HeronStop.IsStopped, "clear again, and left that way for whatever runs next");
        }

        // ------------------------------------------------------------------
        // HeronAtomicWrite - the class written BECAUSE two callers lost the
        // user's data, and named by no test.
        // ------------------------------------------------------------------
        private static void AtomicWrite()
        {
            Console.WriteLine();
            Console.WriteLine("5. HeronAtomicWrite - completely, or not at all");

            var folder = Path.Combine(Path.GetTempPath(),
                                      "heron-kernel-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            var file = Path.Combine(folder, "deeper", "thing.config");
            try
            {
                HeronAtomicWrite.WriteAllText(file, "first = 1\n");
                Check(File.Exists(file), "the first write creates the file");
                Check(File.ReadAllText(file) == "first = 1\n", "with the contents given");
                Check(Directory.Exists(Path.GetDirectoryName(file)),
                      "and the folder under it, which did not exist");

                HeronAtomicWrite.WriteAllText(file, "second = 2\n");
                Check(File.ReadAllText(file) == "second = 2\n", "the second write replaces it");
                Check(!File.Exists(file + ".tmp"),
                      "and leaves no .tmp behind - the backup argument is null "
                      + "so no third file survives");

                // NO BYTE ORDER MARK. Its own docstring is the claim: every
                // file written this way is read back by Python as well as by
                // C#, and a BOM turns the first key of a config file into one
                // nothing matches.
                var bytes = File.ReadAllBytes(file);
                Check(!(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF),
                      "UTF-8 with no byte order mark, so Python reads the first key");
            }
            finally
            {
                try { Directory.Delete(folder, true); } catch (IOException) { }
            }
        }

        // ------------------------------------------------------------------
        // HeronAppend - rows 5 and 19. The defect they record is a SECOND
        // PROCESS, which cannot be spawned from here - but the thing that
        // made the second process fatal can be reproduced exactly: a file
        // held open the way File.AppendAllText holds it.
        // ------------------------------------------------------------------
        private static void Append()
        {
            Console.WriteLine();
            Console.WriteLine("6. HeronAppend - a second writer is not a lost line");

            var folder = Path.Combine(Path.GetTempPath(),
                                      "heron-append-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(folder);
            var file = Path.Combine(folder, "audit-209901.jsonl");
            try
            {
                Check(HeronAppend.Line(file, "{\"first\": 1}"),
                      "the first line is written, and it says so");
                Check(File.ReadAllText(file).Trim() == "{\"first\": 1}",
                      "with the contents given, and a newline after it");

                // THE DEFECT, REPRODUCED - ON WINDOWS. File.AppendAllText
                // opens with FileShare.Read, so while one writer holds the
                // file NOBODY else may write, which is what a second Revit
                // is.
                //
                // AND IT IS A WINDOWS FACT, WHICH THIS FOUND BY TRYING IT.
                // Rows 5 and 19 measured the sharing violation on .NET, and
                // the measurement stands - on Windows, where FileShare is
                // enforced by the operating system. On Linux the same code
                // appends happily, because .NET's sharing flags are not
                // enforced between processes there. Revit is Windows-only so
                // the defect was real where it matters; saying WHERE it was
                // checked is the difference between a test and a claim.
                var onWindows = Environment.OSVersion.Platform == PlatformID.Win32NT;
                using (var theOldWay = new FileStream(file, FileMode.Append, FileAccess.Write,
                                                      FileShare.Read))
                {
                    var refused = false;
                    try { File.AppendAllText(file, "{\"lost\": true}" + Environment.NewLine); }
                    catch (IOException) { refused = true; }
                    if (onWindows)
                    {
                        Check(refused,
                              "a FileShare.Read holder refuses the next writer outright - "
                              + "which is the line that used to vanish");
                    }
                    else
                    {
                        Console.WriteLine("  n/a   the FileShare.Read refusal is a Windows "
                                          + "behaviour and cannot be reproduced here (it "
                                          + (refused ? "refused" : "did not refuse") + ")");
                    }
                    GC.KeepAlive(theOldWay);
                }

                // AND THE REPAIR. Held the new way, a second writer gets in.
                using (var other = new FileStream(file, FileMode.Append, FileAccess.Write,
                                                  FileShare.ReadWrite))
                {
                    Check(HeronAppend.Line(file, "{\"second\": 2}"),
                          "held open with FileShare.ReadWrite, the next writer gets in");
                    GC.KeepAlive(other);
                }

                // AND IT SAYS SO WHEN IT CANNOT. An honest false is what lets
                // HeronAudit report the hole rather than leaving one.
                Check(!HeronAppend.Line(Path.Combine(file, "under-a-file.log"), "nowhere"),
                      "a path that cannot be written answers false rather than throwing");
                Check(!HeronAppend.Line(null, "nowhere") && !HeronAppend.Line("", "nowhere"),
                      "and so does no path at all");

                // AND IT DOES NOT SLEEP THROUGH A FAILURE THAT CANNOT CLEAR.
                //
                // `Write` told the two apart in its comments from the first
                // day - "busy: worth another attempt" against "permissions:
                // retrying changes nothing" - and returned the same bare
                // `false` for both, so the retry loop spent 20 + 40 + 60 + 80
                // ms on a path that was never going to work, per line. A path
                // holding a NUL character is refused by the framework before
                // any I/O happens, so it is the one of those three this
                // machine can produce; the timing is what distinguishes "it
                // gave up" from "it tried five times".
                var refusedAt = DateTime.UtcNow;
                var gaveUp = HeronAppend.Line("bad\0path.log", "nowhere");
                var spent = (DateTime.UtcNow - refusedAt).TotalMilliseconds;
                Check(!gaveUp, "a path the framework refuses outright answers false");
                Check(spent < 100,
                      "and returns in " + (int)spent + " ms rather than sleeping "
                      + "through four backoffs for a failure that cannot clear");

                // NO TORN LINES. Ten threads, a hundred lines each: every one
                // of the thousand is whole and on its own line. The mutex is
                // what makes taking turns different from sharing the file.
                var beforeThreads = File.ReadAllLines(file).Length;
                var threads = new List<Thread>();
                for (var t = 0; t < 10; t++)
                {
                    var mine = t;
                    var thread = new Thread(delegate()
                    {
                        for (var i = 0; i < 100; i++)
                            HeronAppend.Line(file, "thread-" + mine + "-line-" + i);
                    });
                    threads.Add(thread);
                    thread.Start();
                }
                foreach (var thread in threads) thread.Join();

                var lines = File.ReadAllLines(file);
                var whole = 0;
                foreach (var line in lines)
                    if (line.StartsWith("thread-", StringComparison.Ordinal)
                        && line.Split('-').Length == 4) whole++;
                Check(whole == 1000,
                      "1000 lines from 10 threads arrive whole and separate (" + whole + ")");
                Check(lines.Length == beforeThreads + 1000,
                      "and nothing else was lost or duplicated - " + (beforeThreads + 1000)
                      + " lines in all (" + lines.Length + ")");
            }
            finally
            {
                try { Directory.Delete(folder, true); } catch (IOException) { }
            }
        }

        // ------------------------------------------------------------------
        // HeronConfig.GetBool - row 8.
        // ------------------------------------------------------------------
        private static void Config()
        {
            Console.WriteLine();
            Console.WriteLine("7. HeronConfig.GetBool - a value nobody can parse is a value nobody stated");

            // ui.activityBanner is the key that matters: it is the only one
            // read with a TRUE fallback, because a Revit frozen with no
            // explanation reads as a crash.
            const string Key = "ui.activityBanner";

            foreach (var yes in new[] { "true", "TRUE", "1", "yes", "on", " true " })
            {
                var config = new HeronConfig();
                config.Set(Key, yes);
                Check(config.GetBool(Key, false), "'" + yes + "' is true");
            }

            foreach (var no in new[] { "false", "FALSE", "0", "no", "off", " false " })
            {
                var config = new HeronConfig();
                config.Set(Key, no);
                Check(!config.GetBool(Key, true), "'" + no + "' is false");
            }

            // ROW 8. Each of these used to resolve to FALSE and silently turn
            // the banner off, with the word the user typed still sitting in
            // their own config file looking accepted.
            foreach (var nonsense in new[] { "enabled", "maybe", "oui", "2", "tru" })
            {
                var onByDefault = new HeronConfig();
                onByDefault.Set(Key, nonsense);
                Check(onByDefault.GetBool(Key, true),
                      "'" + nonsense + "' is not a word this understands, so the "
                      + "fallback stands (true)");

                var offByDefault = new HeronConfig();
                offByDefault.Set(Key, nonsense);
                Check(!offByDefault.GetBool(Key, false),
                      "'" + nonsense + "' with a false fallback stays false - the "
                      + "fallback is honoured in BOTH directions");
            }

            var empty = new HeronConfig();
            empty.Set(Key, "");
            Check(empty.GetBool(Key, true) && !empty.GetBool(Key, false),
                  "an empty value is the fallback, which it always was");

            // ITS SIBLING TEN LINES UP, which is where the rule came from.
            var ints = new HeronConfig();
            ints.Set("bridge.idleReleaseMinutes", "not a number");
            Check(ints.GetInt("bridge.idleReleaseMinutes", 42) == 42,
                  "GetInt already did this, and is what GetBool now matches");

            NeverSavesOverAFileItCouldNotRead();
        }

        /// <summary>
        /// Load() answers Defaults when the file is there and will not open, and
        /// a switch clicked at that moment used to Save() those defaults over
        /// every setting the user had.
        ///
        /// ONLY WHERE THE DATA FOLDER CAN BE POINTED ELSEWHERE - Linux and
        /// macOS, through XDG_CONFIG_HOME. On Windows the folder is the user's
        /// real one and this suite never writes there, so it says NOT RUN.
        /// </summary>
        private static void NeverSavesOverAFileItCouldNotRead()
        {
            const string Key = "ui.activityBanner";
            const string Variable = "XDG_CONFIG_HOME";
            if (Path.DirectorySeparatorChar != '/')
            {
                Console.WriteLine("  NOT RUN  a settings file that will not open - it needs a data "
                                  + "folder of its own, which Windows does not allow here");
                return;
            }

            var was = Environment.GetEnvironmentVariable(Variable);
            var scratch = Path.Combine(Path.GetTempPath(), "heron-config-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(scratch);
            try
            {
                Environment.SetEnvironmentVariable(Variable, scratch);
                var file = HeronConfig.FilePath;
                if (!file.StartsWith(scratch, StringComparison.Ordinal))
                {
                    Check(false, "the scratch data folder is in use - found: " + file);
                    return;
                }

                File.WriteAllText(file, "log.retainDays = 90\n");
                HeronConfig busy;
                using (new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                    busy = HeronConfig.Load();
                Check(busy.GetInt("log.retainDays", 0) == 14,
                      "a settings file another program holds: the defaults answer, nothing stops");

                var refused = false;
                try { busy.Set(Key, "false"); busy.Save(); }
                catch (IOException) { refused = true; }
                Check(refused && File.ReadAllText(file) == "log.retainDays = 90\n",
                      "and Save refuses to write those defaults over the user's own settings");

                var read = HeronConfig.Load();
                read.Set(Key, "false");
                read.Save();
                var again = HeronConfig.Load();
                Check(again.GetInt("log.retainDays", 0) == 90 && !again.GetBool(Key, true),
                      "once it opens, the switch is saved and every other setting is kept");
            }
            finally
            {
                Environment.SetEnvironmentVariable(Variable, was);
                try { Directory.Delete(scratch, true); } catch (IOException) { }
            }
        }

        // ------------------------------------------------------------------
        // HeronPermissions - D-106's three switches, every combination.
        // ------------------------------------------------------------------

        // A SNAPSHOT, NOT A SETTINGS FILE, SINCE D-166. The three switches were
        // lines in heron.config until 2026-11-16; now HeronPermissions holds
        // them in memory, and every combination is built with HeronSwitches.Of
        // without touching the ones this process holds.
        private static HeronSwitches Switches(bool changes, bool admin, bool publish)
        {
            return HeronSwitches.Of(changes, admin, publish);
        }

        private static string Said(bool changes, bool admin, bool publish)
        {
            return "Changes " + (changes ? "ON" : "off") + ", Admin " + (admin ? "ON" : "off")
                   + ", Publish " + (publish ? "ON" : "off");
        }

        private static void Permissions()
        {
            Console.WriteLine();
            Console.WriteLine("8. HeronPermissions - the three switches, every combination (D-106, D-166)");

            // THE THREE ARE NOT SETTINGS ANY MORE - D-166. Set() throws for a
            // key Defaults does not hold, and Load() adopts a file value only
            // for a key Defaults does hold - so a line in heron.config naming
            // one of them is ignored, which is the whole of layer 2's lock.
            // Until 2026-11-16 this asserted the opposite: that both were
            // declared, so that a line in the file WOULD be honoured.
            foreach (var key in new[] { HeronPermissions.WriteEnabledKey,
                                        HeronPermissions.AdminEnabledKey,
                                        HeronPermissions.PublishEnabledKey })
            {
                var undeclared = false;
                try { new HeronConfig().Set(key, "true"); }
                catch (ArgumentException) { undeclared = true; }
                Check(undeclared, key + " is NOT a setting: Set() refuses it, so Load() "
                                  + "ignores it in a file - D-166");
            }
            Check(HeronPermissions.AskBeforeKeepingKey == "write.askBeforeKeeping"
                  && !new HeronConfig().GetBool(HeronPermissions.AskBeforeKeepingKey, true),
                  "and Ask to Keep still is one, off by default - it lets nothing through");

            // HELD IN MEMORY, OFF WHEN THE PROCESS STARTS. This test host is a
            // fresh process, as Revit is when it starts.
            var atStart = HeronPermissions.Switches();
            Check(!atStart.Changes && !atStart.Admin && !atStart.Publish
                  && !HeronPermissions.Allows(HeronRisk.Modify),
                  "a fresh process holds all three OFF, and refuses Modify - D-166's reset "
                  + "at every Revit start");
            HeronPermissions.SetWriteEnabled(true);
            HeronPermissions.SetAdminEnabled(true);
            var turnedOn = HeronPermissions.Switches();
            var allowsNow = HeronPermissions.Allows(HeronRisk.Admin)
                            && !HeronPermissions.Allows(HeronRisk.Publish);
            HeronPermissions.SetWriteEnabled(false);
            HeronPermissions.SetAdminEnabled(false);
            Check(turnedOn.Changes && turnedOn.Admin && !turnedOn.Publish && allowsNow
                  && !HeronPermissions.WriteEnabled() && !HeronPermissions.AdminEnabled(),
                  "set in memory, the switches are what Allows() decides by, and set "
                  + "off they are off again - the snapshot taken between did not move");

            // THE ADMINISTRATOR'S CEILING - D-166 layer 3. Set here as the add-in
            // sets it from the registry; restored however this ends.
            var policyWas = HeronPermissions.Policy;
            try
            {
                HeronPermissions.Policy = () => HeronPolicy.Of(false, true, true);
                var taken = HeronPermissions.SetWriteEnabled(true);
                var held = HeronPermissions.Switches();
                var heldSaid = HeronPermissions.Explain(HeronRisk.Modify) ?? "";
                Check(!taken && !held.Changes && held.ChangesLocked && !held.AdminLocked
                      && !HeronPermissions.Allows(HeronRisk.Modify)
                      && HeronPermissions.Allows(HeronRisk.Execute),
                      "a ceiling holding Changes off: ON is not taken, Modify is refused, "
                      + "and reading still works");
                Check(heldSaid.Contains("held off on this PC by a Windows policy")
                      && heldSaid.Contains("only the PC's administrator can lift it")
                      && !heldSaid.Contains("heron.config"),
                      "and the refusal says who can lift it, not Settings and no file: \""
                      + heldSaid + "\"");

                HeronPermissions.Policy = () => HeronPolicy.NoCeiling;
                HeronPermissions.SetWriteEnabled(true);
                HeronPermissions.Policy = () => HeronPolicy.Of(false, true, true);
                var downOnce = HeronPermissions.Switches();
                HeronPermissions.Policy = () => HeronPolicy.NoCeiling;
                var liftedAgain = HeronPermissions.Switches();
                Check(!downOnce.Changes && !liftedAgain.Changes,
                      "a ceiling that comes down turns the switch off for good - lifting it "
                      + "again turns nothing on; only a press in Settings does");

                HeronPermissions.Policy = () => HeronPolicy.Of(true, false, true);
                HeronPermissions.SetWriteEnabled(true);
                var adminTaken = HeronPermissions.SetAdminEnabled(true);
                var adminSaidHeld = HeronPermissions.Explain(HeronRisk.Admin) ?? "";
                Check(!adminTaken && HeronPermissions.Allows(HeronRisk.Modify)
                      && !HeronPermissions.Allows(HeronRisk.Admin)
                      && adminSaidHeld.Contains("Admin switch is held off on this PC"),
                      "Admin alone held off: Changes still works, Admin is refused by name");

                HeronPermissions.Policy = () => { throw new InvalidOperationException("unreadable"); };
                var thrown = HeronPermissions.Switches();
                HeronPermissions.Policy = () => null;
                var nothing = HeronPermissions.Switches();
                Check(thrown.ChangesLocked && thrown.AdminLocked && thrown.PublishLocked
                      && nothing.ChangesLocked && !HeronPermissions.Allows(HeronRisk.Modify),
                      "a policy that throws or answers nothing holds all three off - it "
                      + "fails CLOSED");
            }
            finally
            {
                HeronPermissions.Policy = policyWas;
                HeronPermissions.SetWriteEnabled(false);
                HeronPermissions.SetAdminEnabled(false);
                HeronPermissions.SetPublishEnabled(false);
            }
            Check(!HeronPermissions.Switches().ChangesLocked,
                  "and with no ceiling set, nothing is held off - a PC with no policy key");

            var levels = new[]
            {
                HeronRisk.Read, HeronRisk.Analyze, HeronRisk.Suggest, HeronRisk.Execute,
                HeronRisk.Modify, HeronRisk.Publish, HeronRisk.Admin,
            };

            var mismatches = 0;
            foreach (var changes in new[] { false, true })
            foreach (var admin in new[] { false, true })
            foreach (var publish in new[] { false, true })
            {
                var config = Switches(changes, admin, publish);
                foreach (var level in levels)
                {
                    // THE RULE, written once here from D-106 rather than read
                    // back out of the code under test.
                    bool expected;
                    if (level <= HeronRisk.Execute) expected = true;
                    else if (level == HeronRisk.Modify) expected = changes;
                    else if (level == HeronRisk.Publish) expected = changes && publish;
                    else expected = changes && admin;

                    var allowed = HeronPermissions.Allows(level, config);
                    var why = HeronPermissions.Explain(level, config);
                    var by = HeronPermissions.RefusedBy(level, config);

                    var agrees = allowed == expected
                                 && (why == null) == allowed
                                 && (by == null) == allowed;
                    if (!agrees)
                    {
                        mismatches++;
                        Check(false, Said(changes, admin, publish) + ": " + level
                                     + " should be " + (expected ? "allowed" : "refused")
                                     + " - Allows " + allowed + ", Explain "
                                     + (why == null ? "null" : "a refusal")
                                     + ", RefusedBy " + (by ?? "null"));
                    }
                }
            }
            Check(mismatches == 0,
                  "all 8 combinations x 7 levels agree with D-106: reads always, Modify "
                  + "with Changes, Publish with Changes AND Publish, Admin with Changes AND "
                  + "Admin - and Explain and RefusedBy agree with Allows every time");

            // EACH SWITCH OFF -> REFUSED, BY NAME.
            var adminOff = Switches(true, false, true);
            var adminSaid = HeronPermissions.Explain(HeronRisk.Admin, adminOff) ?? "";
            Check(HeronPermissions.RefusedBy(HeronRisk.Admin, adminOff)
                  == HeronPermissions.AdminEnabledKey,
                  "Admin off, Changes on: refused by admin.enabled");
            Check(adminSaid.Contains("turns on Admin in Heron's Settings")
                  && adminSaid.Contains("Heron > AI Bridge > Settings"),
                  "and the refusal names the switch and where it is: \"" + adminSaid + "\"");
            Check(adminSaid.Contains("nothing was sent to Revit"),
                  "and says nothing was sent to Revit");
            Check(!adminSaid.Contains("heron.config") && !adminSaid.Contains(" = true")
                  && adminSaid.Contains("Only the modeller can"),
                  "and names NO file and no setting, and says only the modeller can - "
                  + "the AI reading it is not told how (D-166)");

            var publishOff = Switches(true, true, false);
            var publishSaid = HeronPermissions.Explain(HeronRisk.Publish, publishOff) ?? "";
            Check(HeronPermissions.RefusedBy(HeronRisk.Publish, publishOff)
                  == HeronPermissions.PublishEnabledKey,
                  "Publish off, Changes on: refused by publish.enabled");
            Check(publishSaid.Contains("turns on Publish in Heron's Settings")
                  && publishSaid.Contains("Heron > AI Bridge > Settings")
                  && publishSaid.Contains("nothing was sent to Revit"),
                  "and the refusal names Publish and where it is: \"" + publishSaid + "\"");

            // ON -> ALLOWED.
            var allOn = Switches(true, true, true);
            Check(HeronPermissions.Allows(HeronRisk.Admin, allOn)
                  && HeronPermissions.Explain(HeronRisk.Admin, allOn) == null,
                  "Admin on with Changes on: allowed, and nothing to explain");
            Check(HeronPermissions.Allows(HeronRisk.Publish, allOn)
                  && HeronPermissions.Explain(HeronRisk.Publish, allOn) == null,
                  "Publish on with Changes on: allowed, and nothing to explain");

            // THE TWO ARE INDEPENDENT OF EACH OTHER.
            var onlyAdmin = Switches(true, true, false);
            Check(HeronPermissions.Allows(HeronRisk.Admin, onlyAdmin)
                  && !HeronPermissions.Allows(HeronRisk.Publish, onlyAdmin),
                  "Admin on, Publish off: Admin allowed, Publish still refused");
            var onlyPublish = Switches(true, false, true);
            Check(HeronPermissions.Allows(HeronRisk.Publish, onlyPublish)
                  && !HeronPermissions.Allows(HeronRisk.Admin, onlyPublish),
                  "Publish on, Admin off: Publish allowed, Admin still refused");
            Check(HeronPermissions.Allows(HeronRisk.Modify, Switches(true, false, false)),
                  "and Modify needs neither - Changes alone, exactly as before D-106");

            // ADMIN OR PUBLISH ON WITH CHANGES OFF -> REFUSED, AND CHANGES IS NAMED.
            var changesOff = Switches(false, true, true);
            Check(!HeronPermissions.Allows(HeronRisk.Admin, changesOff)
                  && !HeronPermissions.Allows(HeronRisk.Publish, changesOff)
                  && !HeronPermissions.Allows(HeronRisk.Modify, changesOff),
                  "Admin and Publish ON with Changes off: Admin, Publish and Modify all refused");
            Check(HeronPermissions.RefusedBy(HeronRisk.Admin, changesOff)
                  == HeronPermissions.WriteEnabledKey
                  && HeronPermissions.RefusedBy(HeronRisk.Publish, changesOff)
                  == HeronPermissions.WriteEnabledKey,
                  "and what refused them is Changes - the switch that is actually off");
            var needsChanges = HeronPermissions.Explain(HeronRisk.Admin, changesOff) ?? "";
            Check(needsChanges.Contains("Admin is on, but Changes is off")
                  && needsChanges.Contains("turns on Changes in Heron's Settings")
                  && needsChanges.Contains("nothing was sent to Revit"),
                  "and the refusal says so in those words: \"" + needsChanges + "\"");

            // BOTH OFF: THE LEVEL'S OWN SWITCH IS NAMED, AND CHANGES WITH IT.
            var bothOff = Switches(false, false, false);
            var bothSaid = HeronPermissions.Explain(HeronRisk.Admin, bothOff) ?? "";
            Check(HeronPermissions.RefusedBy(HeronRisk.Admin, bothOff)
                  == HeronPermissions.AdminEnabledKey,
                  "everything off: an Admin request is refused by Admin, the switch it was about");
            Check(bothSaid.Contains("turns on both Changes and Admin")
                  && !bothSaid.Contains("heron.config"),
                  "and one refusal names BOTH switches, so one read gets both right - "
                  + "in Settings, never in a file");

            // MODIFY'S WORDS ARE UNCHANGED BY D-106.
            var modifySaid = HeronPermissions.Explain(HeronRisk.Modify, bothOff) ?? "";
            Check(modifySaid.StartsWith("Heron's ability to change the model is switched off",
                                        StringComparison.Ordinal)
                  && HeronPermissions.RefusedBy(HeronRisk.Modify, bothOff)
                  == HeronPermissions.WriteEnabledKey,
                  "Modify with Changes off is refused in the words it always was");
            Check(!modifySaid.Contains("heron.config") && !modifySaid.Contains(" = true")
                  && modifySaid.Contains("Heron > AI Bridge > Settings")
                  && modifySaid.Contains("A Revit always starts with it off"),
                  "except the way on: the modeller's, and off when Revit starts - D-166, D-253");

            // WHERE IN THE WINDOW - row 5b-2019: the modeller could not find
            // Changes in Settings, and the chat had to read the add-in's C#.
            Check(modifySaid.Contains("Changes at the top")
                  && modifySaid.Contains("reads OFF: press it")
                  && adminSaid.Contains("Changes at the top")
                  && needsChanges.Contains("Changes at the top"),
                  "every refusal says where the switch is inside Settings - row 5b-2019");

            // FAILS CLOSED.
            Check(!HeronPermissions.Allows(HeronRisk.Modify, null)
                  && !HeronPermissions.Allows(HeronRisk.Admin, null)
                  && HeronPermissions.Allows(HeronRisk.Execute, null),
                  "no snapshot at all refuses everything above Execute, and still reads");
            Check(!HeronPermissions.Allows((HeronRisk)7, allOn)
                  && HeronPermissions.RefusedBy((HeronRisk)7, allOn) == HeronPermissions.NoSwitch,
                  "a level above Admin - none exists yet - is refused with every switch on, "
                  + "and RefusedBy says no switch opens it rather than borrowing one");

            // THE ADMIN AND PUBLISH WORDS SAY WHAT KIND OF THING, IN PLAIN WORDS.
            var adminWhat = HeronPermissions.Explain(HeronRisk.Admin, Switches(true, false, false)) ?? "";
            var publishWhat = HeronPermissions.Explain(HeronRisk.Publish, Switches(true, false, false)) ?? "";
            Check(adminWhat.Contains("project") && adminWhat.Contains("parameter")
                  && adminWhat.Contains("workset"),
                  "Admin's refusal says what it covers - project parameters, worksets");
            Check(publishWhat.Contains("export") && publishWhat.Contains("save")
                  && publishWhat.Contains("sync with central"),
                  "Publish's refusal says what it covers - export, save, sync with central");
        }

        // ------------------------------------------------------------------
        // The show door and the temporary isolate - the registry's EXECUTE
        // operations through the gate's own rule, every combination.
        // ------------------------------------------------------------------

        /// <summary>
        /// "Show me / zoom to / isolate these" must work with Changes OFF,
        /// because it changes only what is shown. The add-in decides that from
        /// two facts: the level HeronOperationRegistry declares for the NAME,
        /// and HeronPermissions.ReadOnlyCeiling. Section 8 holds the levels;
        /// this holds the names to them, by running both - so a show operation
        /// re-declared at Modify, or the ceiling lowered under Execute, fails
        /// here rather than as "write_disabled" over somebody's selection.
        /// </summary>
        private static void ShowDoor()
        {
            Console.WriteLine();
            Console.WriteLine("9. The show door and the temporary isolate, through the gate - every combination");

            Check(HeronPermissions.ReadOnlyCeiling == HeronRisk.Execute,
                  "the read-only ceiling is Execute - \"changes what is shown, never what exists\"");

            var shows = new[] { "run_fragment_show", "isolate_temporary", "hide_temporary",
                                "reset_temporary", "select_by_category" };
            foreach (var op in shows)
            {
                var declared = HeronOperationRegistry.IsDeclared(op);
                Check(declared, op + " is declared in the tool registry");
                if (!declared) continue;
                Check(HeronOperationRegistry.RiskOf(op) == HeronRisk.Execute
                      && !HeronOperationRegistry.Writes(op),
                      op + " is Execute, and does not count as a write");
            }

            // EVERY SWITCH COMBINATION, EVERY DECLARED OPERATION. The rule is
            // written once here: at or below the ceiling, always; above it,
            // whatever section 8's rule says - so this only has to hold that
            // nothing at or below the ceiling is ever refused, and that the
            // write executor still is with Changes off.
            var wrong = 0;
            foreach (var changes in new[] { false, true })
            foreach (var admin in new[] { false, true })
            foreach (var publish in new[] { false, true })
            {
                var config = Switches(changes, admin, publish);
                foreach (var op in HeronOperationRegistry.Operations)
                {
                    var risk = HeronOperationRegistry.RiskOf(op);
                    if (risk > HeronPermissions.ReadOnlyCeiling) continue;
                    if (HeronPermissions.Allows(risk, config)
                        && HeronPermissions.RefusedBy(risk, config) == null) continue;
                    wrong++;
                    Check(false, Said(changes, admin, publish) + ": " + op + " (" + risk
                                 + ") was refused - it changes only what is shown");
                }
            }
            Check(wrong == 0,
                  "with every one of the 8 combinations, every operation at or below Execute - "
                  + "the show door, the temporary isolate and its reset among them - passes the gate");

            var allOff = Switches(false, false, false);
            foreach (var op in shows)
            {
                if (!HeronOperationRegistry.IsDeclared(op)) continue;
                Check(HeronPermissions.Allows(HeronOperationRegistry.RiskOf(op), allOff),
                      op + " runs with Changes, Admin and Publish all OFF");
            }
            Check(!HeronPermissions.Allows(HeronOperationRegistry.RiskOf("run_fragment_write"), allOff)
                  && HeronPermissions.RefusedBy(HeronOperationRegistry.RiskOf("run_fragment_write"),
                                                allOff) == HeronPermissions.WriteEnabledKey,
                  "while run_fragment_write is still refused with Changes off, by Changes - the "
                  + "same executor, one level up, and the switch still stands in front of it");
            // ASKED, NOT CALLED, on a registry that may not have the name:
            // RiskOf throws for an undeclared operation, and a throw here
            // would end the run instead of failing this one line.
            Check(HeronOperationRegistry.IsDeclared("run_fragment_show")
                  && HeronOperationRegistry.RiskOf("run_fragment_show")
                     > HeronOperationRegistry.RiskOf("run_fragment_read")
                  && HeronOperationRegistry.RiskOf("run_fragment_show")
                     < HeronOperationRegistry.RiskOf("run_fragment_write"),
                  "and run_fragment_show sits between the read door and the write door - above "
                  + "Analyze, below Modify");
        }

        // ------------------------------------------------------------------
        // HeronSourceScan - what a fragment opens, read before it runs. The
        // read and show paths refuse a fragment that opens a transaction of
        // its own, and so does any that declared noTransactionOpen (D-125).
        // ------------------------------------------------------------------
        private static void SourceScan()
        {
            Console.WriteLine();
            Console.WriteLine("10. A fragment that opens a transaction of its own is seen before it runs");

            Check(HeronSourceScan.OpensTransaction(
                      "using (var t = new Transaction(doc, \"x\")) { t.Start(); t.Commit(); }")
                  == "Transaction", "new Transaction(...) is seen");
            Check(HeronSourceScan.OpensTransaction("var g = new TransactionGroup(doc, \"g\");")
                  == "TransactionGroup", "a TransactionGroup is seen");
            Check(HeronSourceScan.OpensTransaction("var s = new  SubTransaction (doc);")
                  == "SubTransaction", "a SubTransaction is seen");
            Check(HeronSourceScan.OpensTransaction("Transaction t = new(doc, \"x\");")
                  == "Transaction", "and a target-typed new(...) is seen");

            Check(HeronSourceScan.OpensTransaction("using (var t = new DB.Transaction(doc, \"x\")) { }")
                  == "Transaction"
                  && HeronSourceScan.OpensTransaction(
                      "var g = new global::Vendor.Api.DB.TransactionGroup(doc, \"g\");") == "TransactionGroup",
                  "through an alias or a full name, however it is spelled");
            Check(HeronSourceScan.OpensTransaction("var r = new TransactionReport(doc); var n = new Transactions.Row();")
                  == null, "a class whose name only starts the same is not one");

            Check(HeronSourceScan.OpensTransaction(
                      "// IT CANNOT RUN INSIDE A TRANSACTION.\n// new Transaction(doc, \"x\")\nvar a = 1;")
                  == null, "a line comment naming one is not one");
            Check(HeronSourceScan.OpensTransaction("/* new Transaction(doc, \"x\") */ var a = 1;")
                  == null, "nor is a block comment");
            Check(HeronSourceScan.OpensTransaction(
                      "var s = \"new Transaction(doc)\"; var v = @\"new TransactionGroup(\"\"g\"\")\";"
                      + " var i = $\"{1} new SubTransaction(doc)\";")
                  == null, "nor a regular, verbatim or interpolated string");
            Check(HeronSourceScan.OpensTransaction(
                      "if (transaction.Commit() == TransactionStatus.Committed) { }") == null,
                  "and using one's status, or a variable named for one, is not opening one");
            Check(HeronSourceScan.OpensTransaction(null) == null
                  && HeronSourceScan.OpensTransaction("") == null, "no source opens nothing");

            var lines = "a // c\nb /* x\ny */ c\n\"s\ns\"";
            Check(HeronSourceScan.CodeOnly(lines).Split('\n').Length == lines.Split('\n').Length,
                  "blanking keeps every line where it was");

            // OVER THE LIBRARY: every fragment the read or show door may run -
            // declared READ, ANALYZE, SUGGEST or EXECUTE, and not one of D-112's
            // edit-mode fragments - opens none, so the refusal costs nothing
            // that works today. Found from this file up; skipped, and said, when
            // the host runs somewhere the library is not.
            var root = AppContext.BaseDirectory;
            while (root != null && !Directory.Exists(Path.Combine(root, "brain", "fragments")))
                root = Path.GetDirectoryName(root.TrimEnd(Path.DirectorySeparatorChar));
            if (root == null)
            {
                Console.WriteLine("  NOT RUN  the fragment library was not found from {0}",
                                  AppContext.BaseDirectory);
                return;
            }

            var risky = new Regex(@"^risk:\s*(READ|ANALYZE|SUGGEST|EXECUTE)\s*$", RegexOptions.Multiline);
            var looked = 0;
            var opening = new List<string>();
            foreach (var card in Directory.GetFiles(Path.Combine(root, "brain", "fragments"),
                                                    "fragment.yaml", SearchOption.AllDirectories))
            {
                var text = File.ReadAllText(card);
                if (!risky.IsMatch(text) || text.Contains("editScopeFailures")) continue;
                var impl = Path.Combine(Path.GetDirectoryName(card), "impl");
                if (!Directory.Exists(impl)) continue;
                foreach (var code in Directory.GetFiles(impl, "fragment.cs", SearchOption.AllDirectories))
                {
                    looked++;
                    var opens = HeronSourceScan.OpensTransaction(File.ReadAllText(code));
                    if (opens != null)
                        opening.Add(Path.GetFileName(Path.GetDirectoryName(card)) + " (" + opens + ")");
                }
            }
            Check(looked > 0 && opening.Count == 0,
                  "every one of the " + looked + " READ to EXECUTE fragment sources opens no "
                  + "transaction of its own" + (opening.Count == 0 ? "" : " - " + string.Join(", ", opening)));
        }

        // ------------------------------------------------------------------
        // HeronLease - held while a job waits for the modeller, row 5b-1745.
        // ------------------------------------------------------------------
        /// <summary>
        /// The bridge claims the lease as a request ARRIVES and nothing renewed
        /// it while the job ran, so a Keep or Discard box, the delete box or a
        /// pick left open past bridge.leaseMinutes let a chat with another
        /// client id take the Revit mid-wait. The add-in now holds the lease for
        /// the job's own client while it waits. This runs the RULE, on a clock
        /// of its own: HeronLeaseState, never the one lease this process has
        /// and never heron.config.
        ///
        /// By reflection, for the binding note host's reason: on the code before
        /// the row the rule has no clock to pass and no hold, and these fail as
        /// checks, not as a build error.
        /// </summary>
        private static void LeaseHeld()
        {
            Console.WriteLine();
            Console.WriteLine("11. HeronLease - held while a job waits for the modeller, and only then (row 5b-1745)");

            var type = typeof(HeronLease).Assembly.GetType("Heron.Core.HeronLeaseState");
            Check(type != null, "the lease's rule can be run on a clock passed in (HeronLeaseState)");
            var facadeHold = typeof(HeronLease).GetMethod("Hold", new[] { typeof(string) });
            var facadeEnd = typeof(HeronLease).GetMethod("EndHold", new[] { typeof(long) });
            Check(facadeHold != null && facadeEnd != null,
                  "and the add-in's one lease can be held and let go (HeronLease.Hold, EndHold)");
            if (facadeEnd != null)
            {
                Check(Equals(facadeEnd.Invoke(null, new object[] { 0L }), false),
                      "letting go of no hold changes nothing");
            }
            if (type == null) return;

            var claimRule = type.GetMethod("Claim", new[] { typeof(string), typeof(DateTime), typeof(TimeSpan) });
            var holderRule = type.GetMethod("Holder", new[] { typeof(DateTime) });
            var leftRule = type.GetMethod("SecondsRemaining", new[] { typeof(DateTime), typeof(TimeSpan) });
            var releaseRule = type.GetMethod("Release", new[] { typeof(string), typeof(DateTime) });
            var clearRule = type.GetMethod("Clear", Type.EmptyTypes);
            var holdRule = type.GetMethod("Hold", new[] { typeof(string), typeof(DateTime) });
            var endRule = type.GetMethod("EndHold", new[] { typeof(long), typeof(DateTime), typeof(TimeSpan) });
            Check(claimRule != null && holderRule != null && leftRule != null
                  && releaseRule != null && clearRule != null,
                  "it claims, names its holder, says the time left, releases and clears");
            Check(holdRule != null && endRule != null,
                  "and a job waiting for the modeller can hold it and end the hold");
            if (claimRule == null || holderRule == null || leftRule == null || releaseRule == null
                || clearRule == null || holdRule == null || endRule == null) return;

            // The installed numbers: a five-minute lease, and the longest the
            // dispatcher waits for a job that asked - busy 10 + operation 60 +
            // ask 300 seconds.
            var life = TimeSpan.FromMinutes(5);
            var longest = TimeSpan.FromSeconds(10 + 60 + 300);
            var t0 = new DateTime(2026, 11, 16, 9, 0, 0, DateTimeKind.Utc);
            Func<TimeSpan, DateTime> at = offset => t0 + offset;
            Func<double, TimeSpan> s = seconds => TimeSpan.FromSeconds(seconds);

            Func<object> fresh = () => Activator.CreateInstance(type);
            Func<object, string, DateTime, LeaseDecision> claim =
                (lease, who, when) => (LeaseDecision)claimRule.Invoke(lease, new object[] { who, when, life });
            Func<object, DateTime, string> holder =
                (lease, when) => (string)holderRule.Invoke(lease, new object[] { when });
            Func<object, DateTime, double> left =
                (lease, when) => (double)leftRule.Invoke(lease, new object[] { when, life });
            Func<object, string, DateTime, bool> release =
                (lease, who, when) => (bool)releaseRule.Invoke(lease, new object[] { who, when });
            Func<object, string, DateTime, long> hold =
                (lease, who, when) => (long)holdRule.Invoke(lease, new object[] { who, when });
            Func<object, long, DateTime, bool> end =
                (lease, ticket, when) => (bool)endRule.Invoke(lease, new object[] { ticket, when, life });

            // THE DEFECT'S SHAPE, with no hold: claimed as the request arrives,
            // lapsed five minutes later - while the dispatcher still waits.
            var plain = fresh();
            Check(claim(plain, "chat-a", t0).Granted && claim(plain, "chat-a", t0).Fresh == false,
                  "a lease claimed and renewed at once is granted, and the renewal is not fresh");
            Check(holder(plain, at(s(299))) == "chat-a" && holder(plain, at(life + s(1))) == null,
                  "with no hold it lapses a lifetime after it was claimed - inside the dispatcher's "
                  + longest.TotalSeconds + " s wait for a job that asked");
            var other = claim(plain, "chat-b", at(life + s(2)));
            Check(other.Granted && other.Fresh,
                  "and a chat with another client id then takes it - row 5b-1745 as it stood");

            // HELD FOR THE WAIT: claimed at t0, the box up at 70 s.
            var waited = fresh();
            claim(waited, "chat-a", t0);
            var ticket = hold(waited, "chat-a", at(s(70)));
            Check(ticket != 0, "a job of the holder's that waits for the modeller holds its lease");
            Check(holder(waited, at(longest)) == "chat-a",
                  "it is still the holder's at the end of the dispatcher's longest wait ("
                  + longest.TotalSeconds + " s), past the lease's own " + life.TotalSeconds + " s");
            var refused = claim(waited, "chat-b", at(longest));
            Check(!refused.Granted && refused.Holder == "chat-a",
                  "another chat is refused while it waits, not handed the Revit mid-wait");
            Check(refused.Message != null && refused.Message.StartsWith(
                      "This Revit is in use by another chat, so Heron has refused rather than taking it "
                      + "over mid-job. Nothing was sent to Revit.", StringComparison.Ordinal)
                  && refused.Message.Contains("waiting for an answer in Revit"),
                  "in the lease's own first sentence, and told the other chat's job waits for an "
                  + "answer in Revit - not a time that has already run out");
            Check(left(waited, at(longest)) == life.TotalSeconds,
                  "while held it says the least it can still last - a whole lifetime after the wait");
            Check(holder(waited, at(TimeSpan.FromHours(2))) == "chat-a",
                  "a box left open two hours holds it as long - Revit's thread can do nothing else then");

            var endedAt = at(TimeSpan.FromHours(2) + s(5));
            Check(end(waited, ticket, endedAt), "the job ends and the hold is let go");
            Check(Math.Abs(left(waited, endedAt) - life.TotalSeconds) < 0.001,
                  "and the lease's clock starts again from that moment, as a request starts it");
            Check(holder(waited, endedAt + life - s(1)) == "chat-a"
                  && holder(waited, endedAt + life + s(1)) == null,
                  "then it lapses a lifetime later, exactly as after any request");
            Check(!end(waited, ticket, endedAt + s(2)), "a hold already let go is let go once");

            // NEVER TAKES A LEASE.
            var free = fresh();
            Check(hold(free, "chat-a", t0) == 0 && holder(free, at(s(1))) == null,
                  "a hold on a free Revit holds nothing and takes nothing");
            Check(hold(free, null, t0) == 0 && hold(free, "", t0) == 0,
                  "and a job with no client id holds nothing - the Activity pane's carries none");
            claim(free, "chat-b", at(s(10)));
            Check(hold(free, "chat-a", at(s(20))) == 0,
                  "a job cannot hold another client's lease");
            Check(holder(free, at(s(10) + life + s(1))) == null,
                  "and that lease lapses on its own time, untouched");

            // THE HOLDER'S OWN REQUESTS RENEW IT AS EVER, AND DO NOT END THE HOLD.
            var renewing = fresh();
            claim(renewing, "chat-a", t0);
            var renewed = hold(renewing, "chat-a", at(s(5)));
            var again = claim(renewing, "chat-a", at(s(400)));
            Check(again.Granted && !again.Fresh,
                  "the holder's own request during the wait - a stop from a second pipe - is granted");
            Check(holder(renewing, at(s(400) + life + s(10))) == "chat-a",
                  "and does not end the hold: still the holder's past that request's own lifetime");
            end(renewing, renewed, at(s(1000)));
            Check(holder(renewing, at(s(1000) + life + s(1))) == null,
                  "until the job ends, and a lifetime after that it lapses");

            // RELEASED AND CLEARED EXACTLY AS TODAY - a hold ends with the lease.
            var released = fresh();
            claim(released, "chat-a", t0);
            var dropped = hold(released, "chat-a", at(s(10)));
            Check(release(released, "chat-a", at(s(20))) && holder(released, at(s(21))) == null,
                  "the holder's release still gives it up at once, a hold or not");
            var taker = claim(released, "chat-b", at(s(30)));
            Check(taker.Granted && taker.Fresh, "and another chat may take it then, as before");
            Check(!end(released, dropped, at(s(40))),
                  "the job's hold ends nothing once its lease was released");
            Check(holder(released, at(s(30) + life - s(1))) == "chat-b"
                  && holder(released, at(s(30) + life + s(1))) == null,
                  "and never lengthens the next holder's lease");
            claim(released, "chat-a", at(s(30) + life + s(2)));
            Check(!end(released, dropped, at(s(30) + life + s(3))),
                  "nor the same client's next lease, taken afresh");

            var cleared = fresh();
            claim(cleared, "chat-a", t0);
            var wiped = hold(cleared, "chat-a", at(s(10)));
            clearRule.Invoke(cleared, new object[0]);
            Check(holder(cleared, at(s(11))) == null,
                  "the ribbon's disconnect clears it at once, a hold included");
            Check(!end(cleared, wiped, at(s(12))) && holder(cleared, at(s(13))) == null,
                  "and the job's hold, ended afterwards, brings nothing back");

            // NOT HELD, THE REFUSAL IS THE ONE IT ALWAYS WAS.
            var ordinary = fresh();
            claim(ordinary, "chat-a", t0);
            var plainRefusal = claim(ordinary, "chat-b", at(s(60)));
            Check(!plainRefusal.Granted && plainRefusal.Message != null
                  && plainRefusal.Message.Contains("It frees up after about 4 minute(s) without activity there")
                  && !plainRefusal.Message.Contains("waiting for an answer"),
                  "with no job waiting, another chat's refusal says when it frees up, as it always did");

            // ISSUE #2182: AND WHICH CHAT, by what the lease knows and may say -
            // when it took this Revit and when it last asked. Never its id.
            claim(ordinary, "chat-a", at(s(200)));
            var told = claim(ordinary, "chat-b", at(s(290))).Message ?? "";
            Check(told.Contains("That chat took it 4 minutes ago and last used it 1 minute ago.")
                  && !told.Contains("chat-a"),
                  "and tells that chat from the others somebody has open, without its id: \"" + told + "\"");
            var boxed = fresh();
            claim(boxed, "chat-a", t0);
            hold(boxed, "chat-a", at(s(10)));
            var box = claim(boxed, "chat-b", at(s(130)));
            Check((box.Message ?? "").Contains("That chat took it 2 minutes ago and last used it 2 minutes ago. Its job "
                      + "is waiting for an answer in Revit") && box.Waiting && !claim(ordinary, "chat-b", at(s(291))).Waiting,
                  "while its job waits for an answer in Revit as well - and the reply says which of the two it is");
            var next = claim(ordinary, "chat-b", at(s(200) + life));
            var after = claim(ordinary, "chat-a", at(s(230) + life)).Message ?? "";
            Check(next.Granted && after.Contains("took it less than a minute ago"),
                  "and a new holder is counted from when IT took the Revit");
        }

        // ------------------------------------------------------------------
        // HeronOperationRegistry.Unknown - one sentence, two refusals, 5b-1742.
        // ------------------------------------------------------------------
        /// <summary>
        /// The add-in refuses an operation it does not declare twice over: the
        /// dispatcher on the pipe's thread, before the queue, and the gate on
        /// Revit's thread for any other door. Both read this one sentence, so a
        /// busy Revit and an idle one say it the same way. By reflection: on
        /// the code before the row there is no such sentence to ask for.
        /// </summary>
        private static void Undeclared()
        {
            Console.WriteLine();
            Console.WriteLine("12. An operation the add-in does not declare is refused in one set of words (row 5b-1742)");

            var unknown = typeof(HeronOperationRegistry).GetMethod("Unknown", new[] { typeof(string) });
            Check(unknown != null, "the tool registry writes the refusal itself (HeronOperationRegistry.Unknown)");
            if (unknown == null) return;

            var said = (string)unknown.Invoke(null, new object[] { "no_such_operation" });
            Check(said == "Heron has no operation called 'no_such_operation'. It has: "
                          + HeronOperationRegistry.Describe() + ".",
                  "it is the gate's sentence as it always read - the operation named, then every "
                  + "declared one");
            var missing = new List<string>();
            foreach (var op in HeronOperationRegistry.Operations)
                if (said == null || !said.Contains(op)) missing.Add(op);
            Check(missing.Count == 0, "every declared operation is named in it"
                                      + (missing.Count == 0 ? "" : " - not " + string.Join(", ", missing)));
            Check(((string)unknown.Invoke(null, new object[] { null })).Contains("'(none)'"),
                  "a request with no operation is named (none)");
            Check(!HeronOperationRegistry.IsDeclared("undo_last") && !HeronOperationRegistry.IsDeclared(null)
                  && !HeronOperationRegistry.IsDeclared(""),
                  "a name nobody declared - undo_last, retired - and none at all are undeclared, so the "
                  + "dispatcher refuses them before the queue");
            Check(HeronOperationRegistry.IsDeclared("stop_session") && HeronOperationRegistry.IsDeclared("undo_own")
                  && HeronOperationRegistry.IsDeclared("run_fragment_write"),
                  "while every name this add-in runs is declared, so its path is the one it always was");
        }
    }
}
