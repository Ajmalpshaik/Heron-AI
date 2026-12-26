// Heron-Agent:  HERON-KRN-PRM-003
// Heron-Step:   6
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  platform
// See docs/29-metadata-standard.md

using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Heron.Core
{
    /// <summary>
    /// What Changes, Admin, Publish and Ask to Delete say at one moment - the
    /// four switches Revit forgets when it closes, and the four "Remember my
    /// switches" keeps (D-253). Immutable, like HeronSwitches.
    /// </summary>
    public sealed class HeronRememberedSwitches
    {
        private HeronRememberedSwitches(bool changes, bool admin, bool publish, bool asksToDelete)
        {
            Changes = changes;
            Admin = admin;
            Publish = publish;
            AsksToDelete = asksToDelete;
        }

        public bool Changes { get; private set; }
        public bool Admin { get; private set; }
        public bool Publish { get; private set; }

        /// <summary>Ask to Delete, whose safe side is ON - the other way round from the three.</summary>
        public bool AsksToDelete { get; private set; }

        public static HeronRememberedSwitches Of(bool changes, bool admin, bool publish, bool asksToDelete)
        {
            return new HeronRememberedSwitches(changes, admin, publish, asksToDelete);
        }

        /// <summary>
        /// This one, with every switch that MOVED between two looks set to
        /// where it moved to. The others keep what is saved.
        ///
        /// ONLY WHAT WAS PRESSED IS WRITTEN, because the window can be open in
        /// a Revit whose saved switches have not come back yet: it shows Admin
        /// OFF there while the file says ON, and pressing Changes in it must
        /// not quietly write the other three away.
        /// </summary>
        internal HeronRememberedSwitches Moved(HeronRememberedSwitches before, HeronRememberedSwitches after)
        {
            return Of(before.Changes == after.Changes ? Changes : after.Changes,
                      before.Admin == after.Admin ? Admin : after.Admin,
                      before.Publish == after.Publish ? Publish : after.Publish,
                      before.AsksToDelete == after.AsksToDelete ? AsksToDelete : after.AsksToDelete);
        }

        internal bool Same(HeronRememberedSwitches other)
        {
            return other != null && Changes == other.Changes && Admin == other.Admin
                   && Publish == other.Publish && AsksToDelete == other.AsksToDelete;
        }
    }

    /// <summary>What a seal answered when it was asked to open something.</summary>
    public enum HeronSealAnswer
    {
        /// <summary>Opened, and it is what was sealed, byte for byte.</summary>
        Opened,

        /// <summary>It will never open here: damaged, made for something else, or another user's.</summary>
        Refused,

        /// <summary>Windows could not answer just now. The file may be perfectly good.</summary>
        NotAvailable,
    }

    /// <summary>
    /// Closes and opens a few bytes for ONE purpose. An interface so that a
    /// test can run the rules above it on a machine with no Windows; Heron
    /// itself uses HeronUserSeal and nothing else.
    /// </summary>
    public interface IHeronSeal
    {
        /// <summary>The sealed bytes, or null when it could not be done.</summary>
        byte[] Close(byte[] plain, byte[] purpose);

        /// <summary>Opens what Close made with the same purpose.</summary>
        HeronSealAnswer Open(byte[] closed, byte[] purpose, out byte[] plain);
    }

    /// <summary>
    /// The seal Heron uses: Windows' own data protection (DPAPI), for the
    /// signed-in Windows user.
    ///
    /// CALLED DIRECTLY, NOT THROUGH A PACKAGE. .NET Framework has this in
    /// System.Security and .NET 8 and 10 in a NuGet package, so the managed
    /// name is a different reference on each release Heron builds for - and
    /// this kernel references nothing. crypt32.dll has been in every Windows
    /// Revit has ever run on, and the call is the same four lines on net472,
    /// net48, net8.0-windows and net10.0-windows.
    ///
    /// WHAT IT GIVES: no other Windows user can open it, a changed byte does
    /// not open, and what was sealed for another purpose does not open.
    /// WHAT IT DOES NOT: a program running as the modeller can ask Windows the
    /// same question. D-253 says so, and the owner was told.
    /// </summary>
    public sealed class HeronUserSeal : IHeronSeal
    {
        // CRYPTPROTECT_UI_FORBIDDEN: never a Windows box over Revit.
        private const int NoWindow = 0x1;

        [StructLayout(LayoutKind.Sequential)]
        private struct Blob
        {
            public int Length;
            public IntPtr Bytes;
        }

        [DllImport("crypt32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CryptProtectData(
            ref Blob plain, string about, ref Blob purpose, IntPtr reserved,
            IntPtr prompt, int flags, ref Blob closed);

        [DllImport("crypt32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CryptUnprotectData(
            ref Blob closed, IntPtr about, ref Blob purpose, IntPtr reserved,
            IntPtr prompt, int flags, ref Blob plain);

        [DllImport("kernel32.dll")]
        private static extern IntPtr LocalFree(IntPtr handle);

        public byte[] Close(byte[] plain, byte[] purpose)
        {
            byte[] closed;
            int error;
            return Call(true, plain, purpose, out closed, out error) ? closed : null;
        }

        public HeronSealAnswer Open(byte[] closed, byte[] purpose, out byte[] plain)
        {
            int error;
            if (Call(false, closed, purpose, out plain, out error)) return HeronSealAnswer.Opened;
            return NeverOpens(error) ? HeronSealAnswer.Refused : HeronSealAnswer.NotAvailable;
        }

        /// <summary>
        /// The answers that mean THIS FILE, not this moment: the data is not
        /// valid, the key it was made with is not this user's, or the bytes
        /// are not a sealed file at all. Anything else - a service that did not
        /// answer, no memory - may be different in a minute, so the file is
        /// not called bad for it.
        /// </summary>
        private static bool NeverOpens(int error)
        {
            const int InvalidData = 13;                          // ERROR_INVALID_DATA
            const int InvalidParameter = 87;                     // ERROR_INVALID_PARAMETER
            const int BadData = unchecked((int)0x80090005);      // NTE_BAD_DATA
            const int BadKeyState = unchecked((int)0x8009000B);  // NTE_BAD_KEY_STATE
            return error == InvalidData || error == InvalidParameter
                   || error == BadData || error == BadKeyState;
        }

        private static bool Call(bool close, byte[] from, byte[] purpose, out byte[] to, out int error)
        {
            to = null;
            error = 0;
            if (from == null || from.Length == 0 || purpose == null || purpose.Length == 0) return false;

            var fromHandle = default(GCHandle);
            var purposeHandle = default(GCHandle);
            var made = new Blob();
            try
            {
                fromHandle = GCHandle.Alloc(from, GCHandleType.Pinned);
                purposeHandle = GCHandle.Alloc(purpose, GCHandleType.Pinned);
                var source = new Blob { Length = from.Length, Bytes = fromHandle.AddrOfPinnedObject() };
                var reason = new Blob { Length = purpose.Length, Bytes = purposeHandle.AddrOfPinnedObject() };

                var done = close
                    ? CryptProtectData(ref source, null, ref reason, IntPtr.Zero, IntPtr.Zero, NoWindow, ref made)
                    : CryptUnprotectData(ref source, IntPtr.Zero, ref reason, IntPtr.Zero, IntPtr.Zero, NoWindow, ref made);
                if (!done)
                {
                    error = Marshal.GetLastWin32Error();
                    return false;
                }
                to = new byte[made.Length];
                Marshal.Copy(made.Bytes, to, 0, made.Length);
                return true;
            }
            catch (DllNotFoundException)
            {
                // Not Windows. Nothing is remembered there, and nothing breaks.
                return false;
            }
            catch (EntryPointNotFoundException) { return false; }
            finally
            {
                if (made.Bytes != IntPtr.Zero) LocalFree(made.Bytes);
                if (fromHandle.IsAllocated) fromHandle.Free();
                if (purposeHandle.IsAllocated) purposeHandle.Free();
            }
        }
    }

    /// <summary>What was found where the saved switches would be.</summary>
    public enum HeronMemoryState
    {
        /// <summary>No file: Remember my switches is off. The default, and silent.</summary>
        Nothing,

        /// <summary>A file this user's Heron saved on this PC, whole.</summary>
        Kept,

        /// <summary>Damaged, or not a file Heron sealed for this.</summary>
        Damaged,

        /// <summary>Opened, and it was saved for another PC, user or place.</summary>
        Elsewhere,

        /// <summary>Opened, and another version of Heron wrote it.</summary>
        OtherVersion,

        /// <summary>Windows would not let it be read just now.</summary>
        NotReadable,
    }

    /// <summary>One look at the saved switches. Switches is null unless State is Kept.</summary>
    public sealed class HeronMemoryRead
    {
        internal HeronMemoryRead(HeronMemoryState state, HeronRememberedSwitches switches)
        {
            State = state;
            Switches = state == HeronMemoryState.Kept ? switches : null;
        }

        public HeronMemoryState State { get; private set; }
        public HeronRememberedSwitches Switches { get; private set; }
    }

    /// <summary>What a press of the Heron button brought back, in words. Either may be null.</summary>
    public sealed class HeronBroughtBack
    {
        internal HeronBroughtBack(string said, string problem)
        {
            Said = said;
            Problem = problem;
        }

        /// <summary>Which switches came back, and which one an administrator holds off.</summary>
        public string Said { get; private set; }

        /// <summary>Why nothing could be brought back - said once, never for a missing file.</summary>
        public string Problem { get; private set; }
    }

    /// <summary>
    /// REMEMBER MY SWITCHES - D-253. Keeps the four switches Revit forgets, in
    /// one file sealed for this Windows user, and gives them back when the
    /// modeller presses the Heron button.
    ///
    /// OFF UNTIL THE MODELLER TURNS IT ON in Heron's Settings. There is no
    /// setting for it anywhere: IT IS ON WHILE ITS FILE IS THERE AND OPENS. So
    /// no line in heron.config can turn it on, and taking the file away turns
    /// it off - which is the safe side.
    ///
    /// WHAT IT CHANGES IN D-166 AND D-197, for a modeller who turned it on:
    /// each Revit still starts with Changes, Admin and Publish off and Ask to
    /// Delete on; the press on the ribbon that connects Heron puts them back as
    /// they were left. Never the start of Revit, never bridge.autoConnect,
    /// never the bridge, a chat, a saved command or a file that changed -
    /// BringBack has one caller, ConnectCommand, and a test counts it.
    ///
    /// WHAT THE FILE IS BOUND TO: this Windows user (the seal), this purpose
    /// (the seal's), this layout (the version line), and the PC and place it
    /// was saved for. A copy from anywhere else is not used.
    ///
    /// WHAT THIS DOES NOT STOP: a program running as the modeller, written for
    /// the purpose, can ask Windows to seal a file as Heron does, or put an
    /// earlier copy of this same file back. It still needs the modeller's press
    /// to take effect, the press says which switches came back, and an
    /// administrator's policy still wins. D-253 records that the owner was told.
    ///
    /// NOTHING HERE THROWS. A fault costs the memory, never the connection.
    /// </summary>
    public sealed class HeronSwitchMemory
    {
        /// <summary>The one layout this build writes and reads.</summary>
        public const int Version = 1;

        private const string Heading = "heron-switches";
        private const int MostBytes = 64 * 1024;
        private const int Attempts = 6;
        private const int PauseMs = 25;
        private const int MutexWaitMs = 2000;

        private static readonly byte[] Purpose =
            Encoding.UTF8.GetBytes("Heron AI - the switches a modeller asked Heron to remember (D-253)");

        // Said once in this Revit - a reason that can go away by itself leaves
        // the file where it is, and must not be told again at every press.
        private static int _told;

        private readonly string _path;
        private readonly IHeronSeal _seal;

        /// <summary>For a test: any file, any seal. Heron itself uses OnThisPc.</summary>
        public HeronSwitchMemory(string path, IHeronSeal seal)
        {
            if (string.IsNullOrEmpty(path)) throw new ArgumentException("A path is needed.", "path");
            if (seal == null) throw new ArgumentNullException("seal");
            _path = Path.GetFullPath(path);
            _seal = seal;
        }

        /// <summary>The memory Heron uses: the path manager's file, Windows' own seal.</summary>
        public static HeronSwitchMemory OnThisPc()
        {
            return new HeronSwitchMemory(HeronPaths.RememberedSwitches, new HeronUserSeal());
        }

        /// <summary>Whether Remember my switches is on, read fresh. See the class.</summary>
        public bool IsOn { get { return Look().State == HeronMemoryState.Kept; } }

        /// <summary>What is saved now.</summary>
        public HeronMemoryRead Look()
        {
            byte[] closed;
            try
            {
                if (!File.Exists(_path)) return Found(HeronMemoryState.Nothing);
                closed = ReadAll();
            }
            catch (FileNotFoundException) { return Found(HeronMemoryState.Nothing); }
            catch (DirectoryNotFoundException) { return Found(HeronMemoryState.Nothing); }
            catch (IOException) { return Found(HeronMemoryState.NotReadable); }
            catch (UnauthorizedAccessException) { return Found(HeronMemoryState.NotReadable); }

            if (closed == null || closed.Length == 0) return Found(HeronMemoryState.Damaged);

            byte[] plain;
            var answer = _seal.Open(closed, Purpose, out plain);
            if (answer == HeronSealAnswer.NotAvailable) return Found(HeronMemoryState.NotReadable);
            if (answer != HeronSealAnswer.Opened || plain == null) return Found(HeronMemoryState.Damaged);
            return Read(Encoding.UTF8.GetString(plain));
        }

        /// <summary>
        /// Turns Remember my switches on, by saving what the four say now.
        /// Null when it is on; otherwise why it is not, for the window to show.
        /// </summary>
        public string TurnOn(HeronRememberedSwitches now)
        {
            if (now == null) throw new ArgumentNullException("now");
            string why = null;
            var held = Alone(delegate { why = Write(now); });
            if (held && why == null) return null;
            return "Heron could not save your switches, so Remember my switches is still off. "
                   + (held ? why : Busy);
        }

        /// <summary>
        /// Turns Remember my switches off: the saved file goes, now. Null when
        /// it is gone; otherwise why it is still there.
        /// </summary>
        public string TurnOff()
        {
            string why = null;
            var held = Alone(delegate { why = Remove(); });
            if (held && why == null) return null;
            return "Heron could not remove your saved switches, so Remember my switches is still on "
                   + "and they come back when you connect Heron. " + (held ? why : Busy);
        }

        /// <summary>
        /// After a press in Heron's Settings: saves whichever of the four
        /// moved. Null when there was nothing to do or it was saved; otherwise
        /// the sentence for the window.
        ///
        /// A SAVE THAT FAILS FORGETS. Left alone, the old file would bring
        /// back a switch the modeller has just turned off. So it is removed,
        /// and he is told.
        /// </summary>
        public string Changed(HeronRememberedSwitches before, HeronRememberedSwitches after)
        {
            if (before == null || after == null || before.Same(after)) return null;

            string said = null;
            var held = Alone(delegate
            {
                var saved = Look();
                if (saved.State == HeronMemoryState.NotReadable)
                {
                    said = "This change was not saved for next time: Windows would not let Heron read "
                           + "your saved switches just now. They are as they were - press the switch "
                           + "again, or turn Remember my switches off.";
                    return;
                }
                if (saved.State != HeronMemoryState.Kept) return;   // it is off

                var next = saved.Switches.Moved(before, after);
                if (next.Same(saved.Switches)) return;
                var why = Write(next);
                if (why == null) return;
                said = Remove() == null
                    ? "This change could not be saved for next time, so Heron forgot your saved "
                      + "switches and Remember my switches is off. " + why
                    : "This change could not be saved for next time, and the switches saved before "
                      + "it are still there. " + why;
            });
            return held ? said : "This change was not saved for next time. " + Busy;
        }

        /// <summary>
        /// Gives the saved switches back to this Revit.
        ///
        /// ONE CALLER: ConnectCommand, after the modeller's own press on the
        /// ribbon connected Heron. See the class.
        ///
        /// A switch an administrator holds off does not come back, and is
        /// saved as off from now on - D-166's rule that lifting a policy turns
        /// nothing on by itself.
        /// </summary>
        public HeronBroughtBack BringBack()
        {
            var saved = Look();
            switch (saved.State)
            {
                case HeronMemoryState.Nothing:
                    return new HeronBroughtBack(null, null);
                case HeronMemoryState.Kept:
                    break;
                default:
                    return new HeronBroughtBack(null, Problem(saved.State));
            }

            var back = HeronPermissions.BringBack(saved.Switches);
            if (back.Held.Count > 0)
            {
                Alone(delegate
                {
                    var now = Look();
                    if (now.State != HeronMemoryState.Kept) return;
                    Write(HeronRememberedSwitches.Of(
                        now.Switches.Changes && !back.Held.Contains("Changes"),
                        now.Switches.Admin && !back.Held.Contains("Admin"),
                        now.Switches.Publish && !back.Held.Contains("Publish"),
                        now.Switches.AsksToDelete));
                });
            }
            return new HeronBroughtBack(back.Sentence(), null);
        }

        /// <summary>
        /// Why nothing came back - once. A file that can never be used is
        /// removed, so the next Revit does not say it again; one that another
        /// Heron wrote, or that Windows would not open just now, is left, and
        /// said once in this Revit.
        /// </summary>
        private string Problem(HeronMemoryState state)
        {
            string why;
            if (state == HeronMemoryState.Damaged || state == HeronMemoryState.Elsewhere)
            {
                Alone(delegate { Remove(); });
                why = state == HeronMemoryState.Damaged
                    ? "The saved file is damaged, or Heron did not make it for you."
                    : "The saved file was made for another PC, user or folder.";
                why += " Remember my switches is off now. To use it again, set your switches in "
                       + "Heron's Settings and turn it on.";
            }
            else
            {
                if (Interlocked.Exchange(ref _told, 1) == 1) return null;
                why = state == HeronMemoryState.OtherVersion
                    ? "They were saved by another version of Heron, and that file is left as it is. "
                      + "Set your switches in Heron's Settings."
                    : "Windows would not let Heron read the saved file just now, and it is left as it "
                      + "is. Disconnect Heron and connect it again, or set your switches in Heron's Settings.";
            }
            return "Heron is connected, but it could not bring your saved switches back, so it turned "
                   + "nothing on. Changes, Admin and Publish start off and Ask to Delete starts on. " + why;
        }

        private const string Busy =
            "Another Revit was using the saved file - try again in a moment.";

        private static HeronMemoryRead Found(HeronMemoryState state)
        {
            return new HeronMemoryRead(state, null);
        }

        // ------------------------------------------------------------------
        // What is inside the seal. Plain lines in one order; a line more, a
        // line less or a word this does not know is not guessed at.
        // ------------------------------------------------------------------

        private string Text(HeronRememberedSwitches switches)
        {
            return string.Join("\n", new[]
            {
                Heading,
                "version=" + Version.ToString(CultureInfo.InvariantCulture),
                "pc=" + Pc,
                "user=" + User,
                "place=" + Place,
                "changes=" + OnOff(switches.Changes),
                "admin=" + OnOff(switches.Admin),
                "publish=" + OnOff(switches.Publish),
                "askToDelete=" + OnOff(switches.AsksToDelete),
            });
        }

        private HeronMemoryRead Read(string text)
        {
            var lines = text.Split('\n');
            if (lines.Length < 2 || lines[0] != Heading
                || !lines[1].StartsWith("version=", StringComparison.Ordinal))
                return Found(HeronMemoryState.Damaged);

            // The version BEFORE the rest: a later Heron may lay the rest out
            // differently, and that is another version, not damage.
            if (lines[1] != "version=" + Version.ToString(CultureInfo.InvariantCulture))
                return Found(HeronMemoryState.OtherVersion);
            if (lines.Length != 9) return Found(HeronMemoryState.Damaged);

            if (lines[2] != "pc=" + Pc || lines[3] != "user=" + User || lines[4] != "place=" + Place)
                return Found(HeronMemoryState.Elsewhere);

            bool changes, admin, publish, asks;
            if (!Value(lines[5], "changes", out changes) || !Value(lines[6], "admin", out admin)
                || !Value(lines[7], "publish", out publish) || !Value(lines[8], "askToDelete", out asks))
                return Found(HeronMemoryState.Damaged);

            return new HeronMemoryRead(HeronMemoryState.Kept,
                                       HeronRememberedSwitches.Of(changes, admin, publish, asks));
        }

        private static string OnOff(bool on) { return on ? "on" : "off"; }

        private static bool Value(string line, string name, out bool on)
        {
            on = line == name + "=on";
            return on || line == name + "=off";
        }

        private static string Pc { get { return OneLine(Environment.MachineName); } }

        private static string User
        {
            get { return OneLine(Environment.UserDomainName + "\\" + Environment.UserName); }
        }

        private string Place { get { return OneLine(_path.ToUpperInvariant()); } }

        private static string OneLine(string text)
        {
            return (text ?? "").Replace('\r', ' ').Replace('\n', ' ');
        }

        // ------------------------------------------------------------------
        // The file. Two Revits may hold the Settings window open at once: the
        // last press wins, and nobody ever reads half a file.
        // ------------------------------------------------------------------

        private byte[] ReadAll()
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    using (var stream = new FileStream(_path, FileMode.Open, FileAccess.Read,
                                                       FileShare.ReadWrite | FileShare.Delete))
                    {
                        if (stream.Length > MostBytes) return null;
                        var bytes = new byte[(int)stream.Length];
                        var have = 0;
                        while (have < bytes.Length)
                        {
                            var got = stream.Read(bytes, have, bytes.Length - have);
                            if (got <= 0) break;
                            have += got;
                        }
                        return have == bytes.Length ? bytes : null;
                    }
                }
                catch (FileNotFoundException) { throw; }
                catch (DirectoryNotFoundException) { throw; }
                catch (IOException)
                {
                    if (attempt >= Attempts) throw;
                    Thread.Sleep(PauseMs);
                }
            }
        }

        /// <summary>Written beside, then put in place. Null when it is there; otherwise why not.</summary>
        private string Write(HeronRememberedSwitches switches)
        {
            var closed = _seal.Close(Encoding.UTF8.GetBytes(Text(switches)), Purpose);
            if (closed == null || closed.Length == 0)
                return "Windows could not seal them for you.";

            // A NAME OF ITS OWN, so two writers never share one half-made file
            // even where the lock below could not be taken in one name.
            var beside = _path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                var folder = Path.GetDirectoryName(_path);
                if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
                using (var stream = new FileStream(beside, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.Write(closed, 0, closed.Length);
                    stream.Flush(true);
                }
                for (var attempt = 1; ; attempt++)
                {
                    try
                    {
                        if (File.Exists(_path)) File.Replace(beside, _path, null);
                        else File.Move(beside, _path);
                        return null;
                    }
                    catch (IOException)
                    {
                        if (attempt >= Attempts) throw;
                    }
                    catch (UnauthorizedAccessException)
                    {
                        if (attempt >= Attempts) throw;
                    }
                    Thread.Sleep(PauseMs);
                }
            }
            catch (IOException ex) { return "Windows said: " + ex.Message; }
            catch (UnauthorizedAccessException ex) { return "Windows said: " + ex.Message; }
            finally { Discard(beside); }
        }

        /// <summary>Takes the saved file away, and any half-made one beside it. Null when gone.</summary>
        private string Remove()
        {
            try
            {
                var folder = Path.GetDirectoryName(_path);
                if (!string.IsNullOrEmpty(folder) && Directory.Exists(folder))
                {
                    foreach (var left in Directory.GetFiles(folder, Path.GetFileName(_path) + ".*.tmp"))
                        Discard(left);
                }
                for (var attempt = 1; ; attempt++)
                {
                    try
                    {
                        if (File.Exists(_path)) File.Delete(_path);
                        return null;
                    }
                    catch (DirectoryNotFoundException) { return null; }
                    catch (IOException)
                    {
                        if (attempt >= Attempts) throw;
                    }
                    catch (UnauthorizedAccessException)
                    {
                        if (attempt >= Attempts) throw;
                    }
                    Thread.Sleep(PauseMs);
                }
            }
            catch (IOException ex) { return "Windows said: " + ex.Message; }
            catch (UnauthorizedAccessException ex) { return "Windows said: " + ex.Message; }
        }

        private static void Discard(string file)
        {
            try { if (File.Exists(file)) File.Delete(file); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        /// <summary>
        /// Runs <paramref name="work"/> while no other Revit is doing the same
        /// to this file. FALSE, with nothing done, when the turn did not come.
        ///
        /// A READ AND ITS WRITE ARE ONE TURN: without it, one Revit could read
        /// the file, another turn Remember off, and the first write it back.
        /// The same named lock as HeronAppend's, for the same reason.
        /// </summary>
        private bool Alone(Action work)
        {
            Mutex gate = null;
            var held = false;
            try
            {
                gate = Gate();
                try { held = gate.WaitOne(MutexWaitMs, false); }
                catch (AbandonedMutexException) { held = true; }   // that Revit is gone; the turn is ours
                if (!held) return false;
                work();
                return true;
            }
            catch (UnauthorizedAccessException) { return false; }
            catch (WaitHandleCannotBeOpenedException) { return false; }
            catch (IOException) { return false; }
            finally
            {
                if (gate != null)
                {
                    if (held)
                    {
                        try { gate.ReleaseMutex(); } catch (ApplicationException) { }
                    }
                    gate.Close();
                }
            }
        }

        private Mutex Gate()
        {
            var name = "Heron.Switches." + Mark(Place);
            try { return new Mutex(false, "Global\\" + name); }
            catch (UnauthorizedAccessException) { return new Mutex(false, name); }
            catch (IOException) { return new Mutex(false, name); }
        }

        /// <summary>FNV-1a, 64-bit: a short, stable name for a path. Nothing here is a secret.</summary>
        private static string Mark(string text)
        {
            unchecked
            {
                var hash = 14695981039346656037UL;
                foreach (var c in text)
                {
                    hash ^= c;
                    hash *= 1099511628211UL;
                }
                return hash.ToString("x16", CultureInfo.InvariantCulture);
            }
        }
    }
}
