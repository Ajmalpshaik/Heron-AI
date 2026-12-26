// Heron-Agent:  none
// Heron-Step:   6
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  test
// See docs/29-metadata-standard.md

using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Heron.Core;

namespace Heron.SwitchMemory.TestHost
{
    /// <summary>
    /// One Revit, as far as the switches are concerned. It is started, does
    /// the steps on its command line in order, says what its switches are after
    /// each, and ends.
    ///
    ///     host SEAL FILE STEP STEP ...
    ///
    /// SEAL is "windows" - the one Heron uses - or "test", a stand-in with the
    /// same promises (a changed byte, or another purpose, does not open) for a
    /// machine that is not Windows. The steps are in Step below.
    /// </summary>
    internal static class Program
    {
        private static HeronSwitchMemory _memory;
        private static IHeronSeal _seal;
        private static string _file;

        private static int Main(string[] args)
        {
            Console.OutputEncoding = new UTF8Encoding(false);
            try
            {
                _seal = args[0] == "windows" ? (IHeronSeal)new HeronUserSeal() : new TestSeal();
                _file = args[1];
                _memory = new HeronSwitchMemory(_file, _seal);
                foreach (var step in args.Skip(2)) Console.WriteLine(step + " | " + Step(step));
                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine("THREW | " + ex);
                return 1;
            }
        }

        private static string Step(string step)
        {
            var word = step.Split(':')[0];
            var rest = step.Length > word.Length ? step.Substring(word.Length + 1) : "";
            switch (word)
            {
                // What Revit's own start gives, and what is held now.
                case "held":
                    var now = HeronPermissions.Remembered();
                    return Say(now);
                case "saved":
                    var look = _memory.Look();
                    return look.State + (look.Switches == null ? "" : " " + Say(look.Switches));

                // The modeller's presses in Heron's Settings, as Commands.cs makes them.
                case "press":
                    var before = HeronPermissions.Remembered();
                    foreach (var one in rest.Split(','))
                    {
                        var on = one.EndsWith("+", StringComparison.Ordinal);
                        switch (one.TrimEnd('+', '-'))
                        {
                            case "changes": HeronPermissions.SetWriteEnabled(on); break;
                            case "admin": HeronPermissions.SetAdminEnabled(on); break;
                            case "publish": HeronPermissions.SetPublishEnabled(on); break;
                            case "delete": HeronPermissions.SetAsksInRevit(on); break;
                            default: throw new ArgumentException(one);
                        }
                    }
                    return _memory.Changed(before, HeronPermissions.Remembered()) ?? "-";

                // The saved file goes, as another Revit forgets it: without a turn.
                case "wipe":
                    if (File.Exists(_file)) File.Delete(_file);
                    return "-";

                // A file saved before D-254, spelled here in full: its nine lines
                // and the words it is sealed for. The memory's own are not asked,
                // so a letter changed there is a file that no longer opens.
                case "old":
                    Directory.CreateDirectory(Path.GetDirectoryName(_file));
                    File.WriteAllBytes(_file, _seal.Close(
                        Encoding.UTF8.GetBytes(string.Join("\n", new[]
                        {
                            "heron-switches", "version=1", "pc=" + Environment.MachineName,
                            "user=" + Environment.UserDomainName + "\\" + Environment.UserName,
                            "place=" + Path.GetFullPath(_file).ToUpperInvariant(),
                            "changes=on", "admin=on", "publish=on", "askToDelete=off",
                        })),
                        Encoding.UTF8.GetBytes(
                            "Heron AI - the switches a modeller asked Heron to remember (D-253)")));
                    return "-";

                // The press on the ribbon that connects Heron.
                case "connect":
                    var back = _memory.BringBack();
                    return (back.Said ?? "-") + " | " + (back.Problem ?? "-");

                case "ceiling":
                    if (rest == "unreadable")
                    {
                        HeronPermissions.Policy = () => HeronPolicy.Unreadable;
                        return "could not be read";
                    }
                    HeronPermissions.Policy = () => HeronPolicy.Of(
                        rest.IndexOf('c') < 0, rest.IndexOf('a') < 0, rest.IndexOf('p') < 0);
                    return "holds off " + (rest.Length == 0 ? "nothing" : rest);

                // A request from a chat asks the gate, on another thread; then Revit is idle.
                case "gate":
                    var asked = new Thread(() => HeronPermissions.Switches());
                    asked.Start();
                    asked.Join();
                    return "-";
                case "idle":
                    return _memory.SaveOwed() ?? "-";

                // Heron's Settings opens, and asks whether there is a word nobody has seen.
                case "unsaid":
                    return _memory.Unsaid() ?? "-";

                // HeronRunGuard.Arm, as it says each job is about to run.
                case "job":
                    HeronPermissions.ChatRan(rest);
                    return "-";

                // What Bridge Status and the button's hover text say.
                case "now":
                    return HeronPermissions.NowSentence() ?? "-";

                // A file made as Heron makes one, with one thing about it wrong.
                case "forge":
                    var cut = rest.IndexOf('=') < 0 ? new[] { rest, "" } : rest.Split(new[] { '=' }, 2);
                    var wrong = new WrongSeal(_seal, cut[0], cut[1]);
                    if (File.Exists(_file)) File.Delete(_file);
                    return new HeronSwitchMemory(_file, wrong).Changed(
                        HeronRememberedSwitches.Of(false, false, false, true),
                        HeronRememberedSwitches.Of(true, true, true, false)) ?? "-";
                case "break":
                    var bytes = File.ReadAllBytes(_file);
                    if (rest == "short") Array.Resize(ref bytes, bytes.Length / 2);
                    else if (rest == "empty") bytes = new byte[0];
                    else if (rest == "words") bytes = Encoding.UTF8.GetBytes("changes=on\nadmin=on\npublish=on\n");
                    else bytes[bytes.Length / 2] ^= 0x40;
                    File.WriteAllBytes(_file, bytes);
                    return "-";

                // Another program has it open for one step, and lets nobody in;
                // "unread" lets nobody read it and does let it be deleted;
                // "kept" lets it be read and neither replaced nor deleted.
                case "locked":
                case "unread":
                case "kept":
                    using (new FileStream(_file, FileMode.Open, FileAccess.Read,
                                          word == "locked" ? FileShare.None
                                          : word == "unread" ? FileShare.Delete : FileShare.Read))
                        return Step(rest.Replace('/', ':'));

                // Another Revit has the turn, and keeps it, for one step.
                case "busy":
                    return Busy(rest.Replace('/', ':'));

                // Another Revit has it open to read, as Look does, while this one saves.
                case "read":
                    var old = File.ReadAllBytes(_file);
                    using (var open = new FileStream(_file, FileMode.Open, FileAccess.Read,
                                                     FileShare.ReadWrite | FileShare.Delete, 1))   // no buffer
                    {
                        var first = open.ReadByte();
                        var pressed = Step(rest.Replace('/', ':'));
                        var got = new MemoryStream();
                        got.WriteByte((byte)first);
                        open.CopyTo(got);
                        return pressed + " | " + (got.ToArray().SequenceEqual(old) ? "read whole" : "read torn");
                    }

                // One Revit saves a press, and between its read and its write another
                // forgets the file without waiting for a turn.
                case "overtaken":
                    var steady = HeronPermissions.Remembered();
                    var gone = new MeanwhileSeal(_seal, () => File.Delete(_file));
                    return new HeronSwitchMemory(_file, gone).Changed(
                        steady, HeronRememberedSwitches.Of(steady.Changes, !steady.Admin, steady.Publish,
                                                           steady.AsksToDelete)) ?? "-";

                // One Revit saves a press of Admin, and at the moment between its read
                // and its write another saves a press of Publish.
                case "between":
                    var quiet = HeronRememberedSwitches.Of(true, false, false, true);
                    string theirs = null;
                    var other = new Thread(() => theirs = _memory.Changed(
                        quiet, HeronRememberedSwitches.Of(true, false, true, true)));
                    var meanwhile = new MeanwhileSeal(_seal, () => { other.Start(); other.Join(400); });
                    var ours = new HeronSwitchMemory(_file, meanwhile).Changed(
                        quiet, HeronRememberedSwitches.Of(true, true, false, true));
                    other.Join();
                    return (ours ?? "-") + " | " + (theirs ?? "-");

                // Two Revits at once: many presses, and somebody reading.
                case "many":
                    return Many(int.Parse(rest));
                case "watch":
                    return Watch(int.Parse(rest));
                case "exists":
                    return File.Exists(_file) ? "yes" : "no";
                case "folder":
                    var folder = Path.GetDirectoryName(_file);
                    return !Directory.Exists(folder) ? "none"
                        : string.Join(",", Directory.GetFiles(folder).Select(Path.GetFileName).OrderBy(n => n));
                default:
                    throw new ArgumentException("no such step: " + step);
            }
        }

        private static string Busy(string step)
        {
            // The lock's own name, taken out of the memory, so that this holds
            // the one it waits for and not one spelled again here.
            var gate = typeof(HeronSwitchMemory).GetMethod(
                "Gate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var held = new ManualResetEvent(false);
            var over = new ManualResetEvent(false);
            var other = new Thread(() =>
            {
                using (var theirs = (Mutex)gate.Invoke(_memory, null))
                {
                    theirs.WaitOne();
                    held.Set();
                    over.WaitOne();
                    theirs.ReleaseMutex();
                }
            });
            other.Start();
            held.WaitOne();
            var clock = Stopwatch.StartNew();
            try { return Step(step) + " | " + (clock.ElapsedMilliseconds > 1000 ? "waited" : "at once"); }
            finally { over.Set(); other.Join(); }
        }

        private static string Many(int times)
        {
            var said = 0;
            for (var i = 0; i < times; i++)
            {
                var before = HeronPermissions.Remembered();
                HeronPermissions.SetAdminEnabled(!before.Admin);
                if (_memory.Changed(before, HeronPermissions.Remembered()) != null) said++;
            }
            return "problems " + said;
        }

        private static string Watch(int milliseconds)
        {
            var clock = Stopwatch.StartNew();
            var looks = 0;
            var half = 0;
            while (clock.ElapsedMilliseconds < milliseconds)
            {
                looks++;
                var state = _memory.Look().State;
                if (state == HeronMemoryState.Damaged || state == HeronMemoryState.Elsewhere
                    || state == HeronMemoryState.OtherVersion) half++;
                Thread.Sleep(1);
            }
            return looks > 0 && half == 0 ? "never half" : "half " + half + " of " + looks;
        }

        private static string Say(HeronRememberedSwitches s)
        {
            return "changes=" + (s.Changes ? "on" : "off") + " admin=" + (s.Admin ? "on" : "off")
                   + " publish=" + (s.Publish ? "on" : "off") + " askToDelete=" + (s.AsksToDelete ? "on" : "off");
        }

        /// <summary>
        /// Heron's own seal, with one thing changed on the way in: a word of
        /// what is sealed ("version=2" writes version=2), or - "purpose" - what
        /// it is sealed for.
        /// </summary>
        private sealed class WrongSeal : IHeronSeal
        {
            private readonly IHeronSeal _real;
            private readonly string _name;
            private readonly string _value;

            internal WrongSeal(IHeronSeal real, string name, string value)
            {
                _real = real;
                _name = name;
                _value = value;
            }

            public byte[] Close(byte[] plain, byte[] purpose)
            {
                if (_name == "purpose") return _real.Close(plain, Encoding.UTF8.GetBytes("something else of Heron's"));
                var lines = Encoding.UTF8.GetString(plain).Split('\n').ToList();
                if (_name == "extra") lines.Add("another=on");
                else if (_name == "heading") lines[0] = _value;
                else
                {
                    var at = lines.FindIndex(l => l.StartsWith(_name + "=", StringComparison.Ordinal));
                    if (at < 0) throw new ArgumentException("nothing named " + _name + " is sealed");
                    lines[at] = _name + "=" + _value;
                }
                return _real.Close(Encoding.UTF8.GetBytes(string.Join("\n", lines)), purpose);
            }

            public HeronSealAnswer Open(byte[] closed, byte[] purpose, out byte[] plain)
            {
                return _real.Open(closed, purpose, out plain);
            }
        }

        /// <summary>The real seal, with something else happening just before it closes.</summary>
        private sealed class MeanwhileSeal : IHeronSeal
        {
            private readonly IHeronSeal _real;
            private readonly Action _first;

            internal MeanwhileSeal(IHeronSeal real, Action first)
            {
                _real = real;
                _first = first;
            }

            public byte[] Close(byte[] plain, byte[] purpose)
            {
                _first();
                return _real.Close(plain, purpose);
            }

            public HeronSealAnswer Open(byte[] closed, byte[] purpose, out byte[] plain)
            {
                return _real.Open(closed, purpose, out plain);
            }
        }

        /// <summary>Not a secret - a stand-in that refuses what the real one refuses.</summary>
        private sealed class TestSeal : IHeronSeal
        {
            public byte[] Close(byte[] plain, byte[] purpose)
            {
                return Check(plain, purpose).Concat(plain.Select(b => (byte)(b ^ 0x5A))).ToArray();
            }

            public HeronSealAnswer Open(byte[] closed, byte[] purpose, out byte[] plain)
            {
                plain = null;
                if (closed.Length < 33) return HeronSealAnswer.Refused;
                var open = closed.Skip(32).Select(b => (byte)(b ^ 0x5A)).ToArray();
                if (!Check(open, purpose).SequenceEqual(closed.Take(32))) return HeronSealAnswer.Refused;
                plain = open;
                return HeronSealAnswer.Opened;
            }

            private static byte[] Check(byte[] plain, byte[] purpose)
            {
                using (var sha = SHA256.Create()) return sha.ComputeHash(purpose.Concat(plain).ToArray());
            }
        }
    }
}
