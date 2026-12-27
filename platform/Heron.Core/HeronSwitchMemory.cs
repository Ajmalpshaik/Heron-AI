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
    /// four switches Revit forgets when it closes, and the four Heron keeps
    /// (D-253, D-254). Immutable, like HeronSwitches.
    ///
    /// INTERNAL, LIKE EVERYTHING IN THIS FILE: the C# of a tool runs in the same
    /// Revit, and what the kernel shows to everybody is shown to it. The add-in
    /// is let in by name in Heron.Core.csproj.
    /// </summary>
    internal sealed class HeronRememberedSwitches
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

        /// <summary>What every Revit starts with, D-166 and D-197: all four on their safe side.</summary>
        internal static readonly HeronRememberedSwitches AtStart = Of(false, false, false, true);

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
            return other != null && Risky() == other.Risky();
        }

        /// <summary>The ones on their risky side: Changes, Admin or Publish on, Ask to Delete off.</summary>
        internal HeronSwitchSet Risky()
        {
            return (Changes ? HeronSwitchSet.Changes : HeronSwitchSet.None)
                   | (Admin ? HeronSwitchSet.Admin : HeronSwitchSet.None)
                   | (Publish ? HeronSwitchSet.Publish : HeronSwitchSet.None)
                   | (AsksToDelete ? HeronSwitchSet.None : HeronSwitchSet.AskToDelete);
        }

        /// <summary>This one, with these switches on their safe side.</summary>
        internal HeronRememberedSwitches Safe(HeronSwitchSet these)
        {
            return Of(Changes && (these & HeronSwitchSet.Changes) == 0,
                      Admin && (these & HeronSwitchSet.Admin) == 0,
                      Publish && (these & HeronSwitchSet.Publish) == 0,
                      AsksToDelete || (these & HeronSwitchSet.AskToDelete) != 0);
        }
    }

    /// <summary>What a seal answered when it was asked to open something.</summary>
    internal enum HeronSealAnswer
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
    internal interface IHeronSeal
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
    internal sealed class HeronUserSeal : IHeronSeal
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
    internal enum HeronMemoryState
    {
        /// <summary>No file: nobody has pressed a switch here yet, or it was forgotten. Silent.</summary>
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
    internal sealed class HeronMemoryRead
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
    internal sealed class HeronBroughtBack
    {
        internal HeronBroughtBack(string said, string problem)
        {
            Said = said;
            Problem = problem;
        }

        /// <summary>For the log: what HeronPermissions.NowSentence said after the press.</summary>
        public string Said { get; private set; }

        /// <summary>
        /// Why nothing could be brought back - said once, never for a missing
        /// file - or that a switch held off could not be saved as off.
        /// </summary>
        public string Problem { get; private set; }
    }

    /// <summary>
    /// THE SWITCHES HERON KEEPS - D-253, and since D-254 for everybody. Keeps
    /// the four switches Revit forgets, in one file sealed for this Windows
    /// user, and gives them back when the modeller presses the Heron button.
    ///
    /// NOTHING TO TURN ON. The modeller's own press of one of the four in
    /// Heron's Settings makes the file, and nothing else does: not Revit's
    /// start, not an idle moment, not a policy. Somebody who never presses one
    /// has no file, and nothing is different for him.
    ///
    /// A PRESS WRITES ONLY WHAT WAS PRESSED. With no file it starts from
    /// AtStart, where every Revit starts, and moves that one switch - never
    /// from all that this Revit holds.
    ///
    /// WHAT IT CHANGES IN D-166 AND D-197: each Revit still starts with
    /// Changes, Admin and Publish off and Ask to Delete on; the press on the
    /// ribbon that connects Heron puts them back as they were left. Never the
    /// start of Revit, never bridge.autoConnect, never the bridge, a chat, a
    /// saved command or a file that changed - BringBack has one caller,
    /// ConnectCommand, and a test counts it. And not even that press once a
    /// chat has had something run in that Revit (HeronPermissions.ChatRan),
    /// because code can post the button's command.
    ///
    /// TOWARDS THE SAFE SIDE IS NEVER LOST. A switch turned to its safe side,
    /// or held off by a ceiling, is owed to the file (HeronPermissions.OwedSafe)
    /// until the file has it: when it cannot be saved the file is forgotten,
    /// and when not even that can be done the modeller is told what can come
    /// back, and Heron tries again while that Revit is open.
    ///
    /// ONE FILE FOR EVERY REVIT of this user on this PC, whichever release.
    ///
    /// WHAT THE FILE IS BOUND TO: this Windows user (the seal), this purpose
    /// (the seal's), this layout (the version line), and the PC and place it
    /// was saved for. A copy from anywhere else is not used.
    ///
    /// WHAT THIS DOES NOT STOP: a program running as the modeller, written for
    /// the purpose, can ask Windows to seal a file as Heron does, or put an
    /// earlier copy of this same file back. It still needs the modeller's press
    /// to take effect, the press says which switches came back, and an
    /// administrator's policy still wins. D-253 records that the owner was told,
    /// and D-254 that it is now so for everybody. docs/guide/safety.md says it.
    ///
    /// NOTHING HERE THROWS. A fault costs the memory, never the connection.
    /// </summary>
    internal sealed class HeronSwitchMemory
    {
        /// <summary>The one layout this build writes and reads.</summary>
        internal const int Version = 1;

        private const string Heading = "heron-switches";
        private const int MostBytes = 64 * 1024;
        private const int Attempts = 6;
        private const int PauseMs = 25;
        private const int TurnWaitMs = 2000;

        // NOT A LETTER OF THIS MAY CHANGE, nor Version, nor the lines Text writes:
        // a file is sealed for these exact words, and every one saved before
        // would read as damaged. The words are older than D-254 and stay so.
        private static readonly byte[] Purpose =
            Encoding.UTF8.GetBytes("Heron AI - the switches a modeller asked Heron to remember (D-253)");

        // Said once in this Revit - a reason that can go away by itself leaves
        // the file where it is, and must not be told again at every press.
        private static int _told;

        // A FORGET NOBODY SAW: made while Revit was idle, or closing. It leaves
        // an empty file beside where the saved one was, so that Settings says it
        // once - in the next Revit too. NOTHING IS EVER READ FROM IT: the words
        // are Heron's own, whoever put it there. _unsaid is for a folder in
        // which even that could not be made.
        private const string WordEnds = ".forgotten";
        private static volatile bool _unsaid;
        private bool _forgot;

        private readonly string _path;
        private readonly IHeronSeal _seal;

        /// <summary>For a test: any file, any seal. Heron itself uses OnThisPc.</summary>
        internal HeronSwitchMemory(string path, IHeronSeal seal)
        {
            if (string.IsNullOrEmpty(path)) throw new ArgumentException("A path is needed.", "path");
            if (seal == null) throw new ArgumentNullException("seal");
            _path = Path.GetFullPath(path);
            _seal = seal;
        }

        /// <summary>The memory Heron uses: the path manager's file, Windows' own seal.</summary>
        internal static HeronSwitchMemory OnThisPc()
        {
            return new HeronSwitchMemory(HeronPaths.RememberedSwitches, new HeronUserSeal());
        }

        /// <summary>
        /// Whether the file is there: TRUE, FALSE, or null when Windows would
        /// not say. File.Exists answers "no" to a folder it may not look into,
        /// and "no" is the one answer that must be sure.
        /// </summary>
        private bool? There()
        {
            if (File.Exists(_path)) return true;
            try
            {
                File.GetAttributes(_path);
                return true;
            }
            catch (FileNotFoundException) { return false; }
            catch (DirectoryNotFoundException) { return false; }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        /// <summary>What is saved now.</summary>
        internal HeronMemoryRead Look()
        {
            byte[] closed;
            try
            {
                if (There() == false) return Found(HeronMemoryState.Nothing);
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
        /// After a press in Heron's Settings: saves whichever of the four
        /// moved. Null when there was nothing to do or it was saved; otherwise
        /// the sentence for the window.
        ///
        /// ONLY SettingsCommand CALLS IT, after the modeller's own press, and it
        /// is the one thing that makes the file (D-254). Nothing moved and
        /// nothing owed - he said no to the question - is nothing to save.
        /// </summary>
        internal string Changed(HeronRememberedSwitches before, HeronRememberedSwitches after)
        {
            if (before == null || after == null) return null;
            HeronPermissions.OweSafe(before.Risky() & ~after.Risky(), after.Risky() & ~before.Risky());
            if (before.Same(after) && HeronPermissions.OwedSafe == HeronSwitchSet.None) return null;
            return Save(before, after, TurnWaitMs);
        }

        /// <summary>
        /// Gives the file the safe side it is still owed - a ceiling that was
        /// seen, or a press that could not be saved. Null when nothing is owed
        /// any more; otherwise the sentence that says what can come back.
        ///
        /// ON REVIT'S THREAD, and with no wait for a turn: it is asked while
        /// Revit is idle, and asked again later when it did not go.
        /// </summary>
        internal string SaveOwed()
        {
            if (HeronPermissions.OwedSafe == HeronSwitchSet.None) return null;
            _forgot = false;
            var said = Save(null, null, 0);

            // No window is open to say it in, so a word is left for Settings.
            if (_forgot)
            {
                try { File.WriteAllBytes(_path + WordEnds, new byte[0]); }
                catch (IOException) { _unsaid = true; }
                catch (UnauthorizedAccessException) { _unsaid = true; }
            }
            return said;
        }

        /// <summary>
        /// That what was saved was forgotten while nobody could see it, for
        /// Heron's Settings to say as it opens. ONCE: asking takes the word
        /// away. Null when there is none, or when a press was saved since.
        /// </summary>
        internal string Unsaid()
        {
            var word = _path + WordEnds;
            if (!_unsaid && !File.Exists(word)) return null;
            _unsaid = false;
            Discard(word);
            return There() != false ? null
                : "Heron forgot your saved switches, because it could not save one of them while Heron's "
                  + "Settings was closed. " + SavedAtAPress + "Heron's log says why.";
        }

        /// <summary>
        /// One turn at the file: the press, and with it whatever is owed.
        ///
        /// NO PRESS AND NO FILE IS NOTHING TO DO, and no turn is waited for. A
        /// press takes its turn even so: another Revit may be making the file.
        /// </summary>
        private string Save(HeronRememberedSwitches before, HeronRememberedSwitches after, int waitMs)
        {
            var owed = HeronPermissions.OwedSafe;
            if (before == null && There() == false)
            {
                HeronPermissions.PaidSafe(owed);
                return null;
            }

            string said = null;
            if (Alone(waitMs, delegate { said = SaveInTurn(before, after, owed); })) return said;
            if (owed == HeronSwitchSet.None) return NotSaved + AsBefore + Busy;
            return waitMs == 0 ? Left(owed, Busy) : ForgetInstead(owed, Busy);
        }

        private string SaveInTurn(HeronRememberedSwitches before, HeronRememberedSwitches after,
                                  HeronSwitchSet owed)
        {
            var saved = Look();
            string why, then = "";
            switch (saved.State)
            {
                case HeronMemoryState.Kept:
                    var next = before == null ? saved.Switches : saved.Switches.Moved(before, after);
                    next = next.Safe(owed);
                    why = next.Same(saved.Switches) ? null : Write(next, true);
                    if (why == null)
                    {
                        // Forgotten by another Revit in between, which takes no
                        // turn: Write put nothing back, and the press is not lost.
                        if (There() == false) return SaveAnew(before, after, owed);
                        HeronPermissions.PaidSafe(owed);
                        return null;
                    }
                    break;
                case HeronMemoryState.NotReadable:
                    why = "Windows would not let Heron read what it saved before.";
                    then = " If this goes on, " + StartFresh;
                    break;
                case HeronMemoryState.OtherVersion:
                    why = "Another version of Heron saved the last ones.";
                    then = " That Heron can still use them. To have this one keep your switches, " + StartFresh;
                    break;
                default:
                    return SaveAnew(before, after, owed);
            }
            return owed == HeronSwitchSet.None ? NotSaved + AsBefore + why + then : ForgetInstead(owed, why);
        }

        /// <summary>
        /// Nothing is there, or nothing that can ever give a switch back: the
        /// press alone is saved, over where every Revit starts (D-254). Without
        /// a press, or when that leaves nothing to bring back, no file is made,
        /// and whatever was owed is paid: there is nothing to come back.
        /// </summary>
        private string SaveAnew(HeronRememberedSwitches before, HeronRememberedSwitches after, HeronSwitchSet owed)
        {
            HeronPermissions.PaidSafe(owed);
            if (before == null) return null;
            var first = HeronRememberedSwitches.AtStart.Moved(before, after).Safe(owed);
            if (first.Same(HeronRememberedSwitches.AtStart)) return null;
            var why = Write(first, false);
            return why == null ? null : NotSaved + why;
        }

        /// <summary>
        /// The safe side could not be saved, so what was saved goes: left
        /// alone, it would bring back a switch the modeller has turned off, or
        /// one his administrator holds off.
        /// </summary>
        private string ForgetInstead(HeronSwitchSet owed, string why)
        {
            var still = Remove();
            if (still != null) return Left(owed, why + " " + still);
            _forgot = true;
            HeronPermissions.PaidSafe(HeronSwitchSet.All);
            return "Heron could not save this for next time, so it forgot your saved switches. "
                   + SavedAtAPress + why;
        }

        /// <summary>Neither saved nor forgotten: what can still come back, and what to do then.</summary>
        private static string Left(HeronSwitchSet owed, string why)
        {
            var on = owed & ~HeronSwitchSet.AskToDelete;
            var can = on == HeronSwitchSet.None ? "" : HeronPermissions.Names(on) + " can come back on";
            if ((owed & HeronSwitchSet.AskToDelete) != 0)
                can += (can.Length == 0 ? "" : ", and ") + "Ask to Delete can go off again";
            return "Heron could not save this for next time, and could not remove what it saved before. So "
                   + can + " in the next Revit you connect by pressing Heron. Heron tries again by itself while "
                   + "this Revit is open. If that still happens, set your switches again in Heron's Settings "
                   + "there. " + why;
        }

        private const string NotSaved = "This change was not saved for next time. ";
        private const string AsBefore = "What was saved before is as it was. ";
        private const string SavedAtAPress = "Each one is saved again the next time you press it in Heron's Settings. ";

        // TRUE BECAUSE OF ForgetInstead: a switch turned to its safe side, over a
        // file that cannot be written, takes that file away.
        private const string StartFresh =
            "turn this switch back: Heron then forgets what was saved, and your next press starts fresh.";

        /// <summary>
        /// Gives the saved switches back to this Revit.
        ///
        /// ONE CALLER: ConnectCommand, after the modeller's own press on the
        /// ribbon connected Heron. See the class.
        ///
        /// A switch an administrator holds off does not come back, and is
        /// saved as off from now on - D-166's rule that lifting a policy turns
        /// nothing on by itself. One held off by a policy nobody could read is
        /// not saved: that says nothing about what is allowed.
        /// </summary>
        internal HeronBroughtBack BringBack()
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

            var something = HeronPermissions.BringBack(saved.Switches);
            var notSaved = HeronPermissions.OwedSafe == HeronSwitchSet.None
                ? null : Save(null, null, TurnWaitMs);
            return new HeronBroughtBack(something ? HeronPermissions.NowSentence() : null, notSaved);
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
                why = state == HeronMemoryState.Damaged
                    ? "The saved file is damaged, or Heron did not make it for you."
                    : "The saved file was made for another PC, user or folder.";
                var still = Forget();
                why += " Set your switches again in Heron's Settings: each one is saved as you press it."
                       + (still == null ? "" : " Heron could not remove that file, so you will hear this "
                                               + "again until it can. " + still);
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

        private const string Busy = "Another Revit was using the saved file.";

        /// <summary>
        /// Takes the file away, in turn if a turn comes and without one if it
        /// does not: a Revit half through a save never puts back a file that
        /// has gone (Write). Null when it is gone.
        /// </summary>
        private string Forget()
        {
            string why = null;
            if (!Alone(TurnWaitMs, delegate { why = Remove(); })) why = Remove();
            if (why == null) HeronPermissions.PaidSafe(HeronSwitchSet.All);
            return why;
        }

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

        /// <summary>
        /// Written beside, then put in place. Null when it is there; otherwise
        /// why not.
        ///
        /// OVER A FILE THAT IS THERE, unless SaveAnew asks: a save that finds it
        /// gone was overtaken by another Revit forgetting it, and must not bring
        /// back what was forgotten. That is no fault, so null.
        /// </summary>
        private string Write(HeronRememberedSwitches switches, bool onlyOverOneThere)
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
                        if (onlyOverOneThere || File.Exists(_path)) File.Replace(beside, _path, null);
                        else File.Move(beside, _path);
                        return null;
                    }
                    catch (FileNotFoundException)
                    {
                        if (onlyOverOneThere && There() == false) return null;
                        if (attempt >= Attempts) throw;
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

        /// <summary>
        /// Takes the saved file away, and any half-made one beside it. Null
        /// when it was LOOKED FOR AFTERWARDS and is gone; otherwise why not.
        /// </summary>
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
            }
            catch (IOException) { }                      // the file itself is what matters
            catch (UnauthorizedAccessException) { }
            try
            {
                for (var attempt = 1; ; attempt++)
                {
                    try
                    {
                        File.Delete(_path);
                        if (There() == false) return null;
                        if (attempt >= Attempts) return "Windows would not say that the saved file is gone.";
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
        /// the file, another save its press, and the first write over it.
        /// The same named lock as HeronAppend's, for the same reason.
        /// </summary>
        private bool Alone(int waitMs, Action work)
        {
            Mutex gate = null;
            var held = false;
            try
            {
                gate = Gate();
                try { held = gate.WaitOne(waitMs, false); }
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
