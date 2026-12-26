// Heron-Agent:  HERON-MCP-AUT-006
// Heron-Step:   1
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  bridge
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Heron.Core;

namespace Heron.Bridge
{
    /// <summary>
    /// The named-pipe server that lives inside Revit.
    ///
    /// Design notes, from docs/25 and the field notes:
    ///
    ///   * SEVERAL pipe instances, never one - PipeInstances, 16 since row
    ///     458 (it was two). One is servicing the connected chat; another is
    ///     already waiting, which is what makes the next connection instant
    ///     instead of queued; and a displaced one finishing its answer holds
    ///     its own until the answer is written.
    ///
    ///   * A CHAT THAT CONNECTS TAKES THE PIPE, but not the right to use it.
    ///     The newest connection still displaces the older pipe - that part is
    ///     unchanged and proven - but from Step 6 the LEASE decides who may
    ///     actually send anything (HeronLease). A second chat is refused with
    ///     a message rather than silently cutting the first one off mid-job.
    ///     The old comment below described the whole behaviour; it now
    ///     describes only the transport half.
    ///
    ///   * THE NEWEST CONNECTION WINS. A chat that connects takes the session
    ///     immediately and the previous one is dropped, rather than being made
    ///     to wait for a timeout. That matches how the tool is actually used -
    ///     finish in one chat, move straight to the next - and it keeps the
    ///     "one chat, one Revit" rule of docs/25 true by construction rather
    ///     than by hoping. A dropped client reconnects on its next call.
    ///
    ///   * BUT NEVER IN THE MIDDLE OF AN ANSWER. A connection displaced while
    ///     Revit is still running its request keeps its pipe until the answer
    ///     is written, then closes. Until 2026-10-13 it was disposed on the
    ///     spot: the work carried on in Revit, the answer had nowhere to go,
    ///     and the chat was told "the answer was lost" about walls that were
    ///     standing in the model - which invites the repeat that doubles them.
    ///     FRAGMENT-ISSUES section 5b, row 458; docs/25 section 3.
    ///
    ///   * Local only by construction. A named pipe has no network surface,
    ///     the ACL restricts it to the current user, and a per-session token
    ///     means another process of that same user cannot reach Revit without
    ///     first reading the discovery file.
    ///
    ///   * Newline-delimited JSON. One request, one response, both on one
    ///     line. Simple to frame, simple to debug.
    ///
    /// STEP 1 SCOPE: this answers 'ping' and 'info'. It does not touch the
    /// Revit API at all - that is Step 2, and it needs an ExternalEvent
    /// because the API can only be called on Revit's own thread.
    /// </summary>
    public sealed class BridgeServer : IDisposable
    {
        /// <summary>
        /// " (process 1234, claude)" for the process at the client end of a
        /// connected pipe, or "" when that cannot be read - FRAGMENT-ISSUES 5b
        /// row 361: a reply was lost when something connected mid-call, and
        /// which process it was is what NEEDS-CHECKING CS6 has to name.
        ///
        /// Windows only, by Windows' own call for a named pipe's client; on any
        /// other system - the bridge's test host - and on any failure it says
        /// nothing rather than guess. A process that has already gone, or one
        /// this user may not read, is named by its id alone. Read only for the
        /// log line: nothing decides by it, and the token is still what admits
        /// a request.
        /// </summary>
        private static string WhoConnected(NamedPipeServerStream pipe)
        {
            try
            {
                if (pipe == null || Environment.OSVersion.Platform != PlatformID.Win32NT) return "";

                uint id;
                if (!GetNamedPipeClientProcessId(pipe.SafePipeHandle.DangerousGetHandle(), out id))
                    return "";

                var name = "";
                try
                {
                    using (var process = System.Diagnostics.Process.GetProcessById((int)id))
                        name = process.ProcessName;
                }
                catch (Exception)
                {
                    name = "";
                }
                return " (process " + id.ToString(CultureInfo.InvariantCulture)
                     + (string.IsNullOrEmpty(name) ? "" : ", " + name) + ")";
            }
            catch (Exception)
            {
                return "";
            }
        }

        [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetNamedPipeClientProcessId(IntPtr pipe, out uint clientProcessId);

        // THE LONGEST REQUEST HERON WILL READ ON ONE LINE, in characters.
        // Generous by design: a select-by-id request naming several thousand
        // elements is legitimate and nowhere near this. It is a backstop
        // against a line that never ends, not a budget anybody should be
        // tuning. See ReadBoundedLineAsync.
        private const int MaxRequestChars = 1024 * 1024;

        // THE LARGEST ANSWER HERON WRITES ON ONE LINE, in UTF-8 bytes -
        // FRAGMENT-ISSUES 5b row 1167. The client's REPLY_LIMIT_BYTES
        // (mcp/client/heron_bridge_client.py) is the same number, and
        // tests/test_bridge_roundtrip.py fails when the two differ. Until
        // 2026-11-20 this end had no limit: an answer of any size crossed to
        // the client before the client refused it, with only the size that
        // had arrived to say. A backstop, not a budget - the largest answer on
        // record is a 6.2 MB read (row 5b-489).
        internal const int MaxReplyBytes = 16 * 1024 * 1024;

        // NOT 1: preemption needs one instance servicing the current chat AND
        // a second already listening for the next one, at the same time.
        //
        // AND NOT 2 ANY MORE, because a displaced connection whose request is
        // still running in Revit now keeps its instance until the answer is
        // written (see Connection). While it finishes there are three: that
        // one, the newcomer, and the next listener. Each one finishing holds a
        // request Revit is working through one at a time, and one MCP server
        // sends one request at a time, so this is a ceiling on separate
        // processes talking to one Revit at the same instant - far above the
        // handful that ever do. FRAGMENT-ISSUES section 5b, row 458.
        private const int PipeInstances = 16;

        private const int DefaultIdleReleaseMinutes = 3;

        private readonly BridgeIdentity _identity;
        private readonly Action<string> _log;
        private readonly object _pipeLock = new object();
        private readonly TimeSpan _idleRelease;

        private CancellationTokenSource _cancellation;
        private Connection _active;                   // serving a connected chat, if any
        private NamedPipeServerStream _waitingPipe;   // listening for the next connect
        private Task _listenLoop;

        // Displaced while Revit was running their request: each is writing the
        // answer it owes and then closing. Kept only so Stop can still close
        // every pipe it owns.
        private readonly List<Connection> _finishing = new List<Connection>();

        private volatile bool _running;

        /// <summary>
        /// Handles one request and returns the response payload.
        /// Step 2 replaces this with a queue onto the Revit thread.
        /// </summary>
        public Func<string, string> RequestHandler { get; set; }

        public BridgeServer(BridgeIdentity identity, Action<string> log)
        {
            if (identity == null) throw new ArgumentNullException("identity");
            _identity = identity;
            _log = log ?? delegate { };

            var minutes = HeronConfig.Load()
                .GetInt("bridge.idleReleaseMinutes", DefaultIdleReleaseMinutes);
            if (minutes < 1) minutes = 1;
            _idleRelease = TimeSpan.FromMinutes(minutes);
        }

        public bool IsRunning { get { return _running; } }
        public BridgeIdentity Identity { get { return _identity; } }

        public void Start()
        {
            if (_running) return;

            NamedPipeServerStream first = null;
            try
            {
                first = CreatePipe();
                lock (_pipeLock) { _waitingPipe = first; }

                _identity.BeginSession();     // a fresh token; every older one dies here
                _identity.Publish();

                _cancellation = new CancellationTokenSource();
                _running = true;

                var token = _cancellation.Token;
                _listenLoop = Task.Run(() => ListenLoopAsync(first, token));
            }
            catch
            {
                // Roll all the way back. Without this, a failure to announce left
                // a pipe listening and unreachable while IsRunning stayed true -
                // so pressing Connect again answered "already connected" for a
                // bridge nobody could find, until Revit was restarted. The pipe
                // would leak too: the listen loop never took ownership of it.
                _running = false;
                _identity.EndSession();
                lock (_pipeLock)
                {
                    if (ReferenceEquals(_waitingPipe, first)) _waitingPipe = null;
                }
                Dispose(first);
                throw;
            }

            _log(string.Format(CultureInfo.InvariantCulture,
                "Bridge listening on {0}. Newest connection takes the pipe, the lease decides who " +
                "may use it; idle release after {1} minute(s).",
                _identity.PipeName, _idleRelease.TotalMinutes));
        }

        public void Stop()
        {
            if (!_running) return;
            _running = false;

            // The user pressed the button. Whatever chat was holding this
            // Revit is not holding it any more, and the next one should not
            // have to wait out a lease on a bridge that is no longer running.
            HeronLease.Clear();

            if (_cancellation != null) _cancellation.Cancel();

            // Disposing the pipes is what unblocks them - a pending
            // WaitForConnection and a pending read both fail immediately. It
            // replaces the older trick of connecting to our own pipe to nudge
            // a listener awake, which could not reach a thread already parked
            // inside a read.
            lock (_pipeLock)
            {
                if (_active != null) Dispose(_active.Pipe);
                Dispose(_waitingPipe);
                // The user pressed Stop: an answer still owed is not delivered,
                // exactly as before the finishing list existed.
                foreach (var finishing in _finishing) Dispose(finishing.Pipe);
                _finishing.Clear();
                _active = null;
                _waitingPipe = null;
            }

            var loop = _listenLoop;
            if (loop != null)
            {
                try { loop.Wait(2000); }
                catch (AggregateException) { }
            }
            _listenLoop = null;

            _identity.Unpublish();
            _identity.EndSession();

            if (_cancellation != null)
            {
                _cancellation.Dispose();
                _cancellation = null;
            }

            _log("Bridge stopped.");
        }

        private async Task ListenLoopAsync(NamedPipeServerStream firstWaiting, CancellationToken token)
        {
            var waiting = firstWaiting;

            while (!token.IsCancellationRequested)
            {
                try
                {
                    await waiting.WaitForConnectionAsync(token).ConfigureAwait(false);
                }
                catch
                {
                    if (token.IsCancellationRequested) break;

                    // One bad connection must not take the bridge down. Replace
                    // the instance and keep listening.
                    Dispose(waiting);
                    waiting = await CreateWaitingPipeAsync(token).ConfigureAwait(false);
                    if (waiting == null) break;
                    continue;
                }

                if (token.IsCancellationRequested) { Dispose(waiting); break; }

                // This client becomes the session now, displacing whoever held
                // it. A displaced connection that is only WAITING for its next
                // request is disposed here, which unblocks its pending read so
                // its handler exits on its own. One whose request Revit is
                // still running is left to write that answer and close itself.
                var accepted = new Connection(waiting);
                Connection displaced;
                lock (_pipeLock)
                {
                    displaced = _active;
                    _active = accepted;

                    // KNOWN AS FINISHING FROM THE MOMENT IT IS NO LONGER THE ACTIVE
                    // ONE, and taken off by its own continuation when it ends. Added
                    // after Displace had answered, it could be added once that
                    // continuation had already run - and then nothing took it off
                    // until the bridge stopped.
                    if (displaced != null) _finishing.Add(displaced);
                }
                if (displaced != null)
                {
                    // WHICH PROCESS CONNECTED - FRAGMENT-ISSUES 5b row 361. A reply
                    // was lost when a Revit window opened mid-call and something
                    // took the pipe, and what connected was never established
                    // (NEEDS-CHECKING CS6). The log now names it.
                    var who = WhoConnected(accepted.Pipe);
                    if (displaced.Displace())
                    {
                        Dispose(displaced.Pipe);
                        _log("A newer connection took the session" + who + ".");
                    }
                    else
                    {
                        _log("A newer connection took the session" + who + ". The one it " +
                             "displaced is waiting on Revit and will close once its answer is written.");
                    }
                }

                // THE NEXT INSTANCE STANDS BEFORE THIS ONE IS SERVED - row 5b-2293.
                // It used to be made after ServeAsync was started, and ServeAsync
                // can run a whole short connection to its end before it returns:
                // its requests already waiting, its answer written, its pipe
                // disposed on a pool thread. For that moment this bridge held no
                // instance at all. On Windows a client then finds no pipe and
                // tries again. Off Windows .NET's pipe is one listening socket
                // shared by every instance and closed with the last of them, so a
                // client that had already connected was cut off - Connection
                // reset by peer, or Broken pipe, on its first request. Seen on
                // the CI runners, about one run in five under load, right after
                // the over-long-line check. Made here, the next instance is
                // already listening whatever the served one does. When every
                // instance is in use, or it cannot be made for any other reason,
                // it is made after, by CreateWaitingPipeAsync as it always was -
                // which says why in the log and keeps trying - and the accepted
                // one is not kept waiting for it.
                NamedPipeServerStream next = null;
                try
                {
                    next = CreatePipe();
                    lock (_pipeLock) { _waitingPipe = next; }
                }
                catch (Exception)
                {
                    next = null;          // made below, where a failure is logged and retried
                }

                // Serve on its own task so the loop can stand the next instance
                // up immediately - a third chat preempts just as fast as this one.
                //
                // ON A THREAD THAT IS NOT THIS LOOP'S - row 5b-2293's last cause.
                // Called plainly, ServeAsync ran HERE up to its first real wait, and
                // a request already there when it started left nothing to wait for:
                // the whole job ran in this loop, and no newer chat was served, not
                // even with "in use by another chat", until Revit had finished it.
                // Where that job was itself waiting for the newer chat, as the
                // suite's is, both waited until the host's life ended - and that end
                // was the "Connection reset by peer" the CI runners showed.
                var served = accepted;
                var ignored = Task.Run(() => ServeAsync(served, token)).ContinueWith(delegate
                {
                    Dispose(served.Pipe);
                    lock (_pipeLock)
                    {
                        if (ReferenceEquals(_active, served)) _active = null;
                        _finishing.Remove(served);
                    }
                }, TaskScheduler.Default);
                GC.KeepAlive(ignored);

                waiting = next ?? await CreateWaitingPipeAsync(token).ConfigureAwait(false);
                if (waiting == null) break;
            }

            // THE LAST INSTANCE GOES WITH THE LOOP. Stop disposes the one it
            // can see; one made here in the same moment it never saw, and that
            // one went on listening under this bridge's name with nobody
            // behind it - so a chat that connected after Disconnect and Connect
            // could reach it and wait for an answer that never came.
            Dispose(waiting);
        }

        /// <summary>
        /// The next listening instance - and if every instance is held, a
        /// wait for one to come free FOR AS LONG AS THE BRIDGE RUNS.
        ///
        /// The ceiling (PipeInstances) can only be reached now that a displaced
        /// connection may hold its instance while Revit finishes its request;
        /// before row 458 the displaced pipe was always gone first. Reaching it
        /// used to end the listen loop - "Bridge stopped listening" while the
        /// ribbon still said connected - and a full house is temporary by
        /// nature: every one of those connections is waiting on a request that
        /// ends.
        ///
        /// IT NEVER GIVES UP WHILE THE BRIDGE RUNS (row 5b-1900). Until
        /// 2026-11-20 it gave up after a minute - 600 tries 100 ms apart - or
        /// at once on any other fault, and the listen loop ended with nothing
        /// clearing _running: IsRunning said true, the ribbon said connected,
        /// and every later connection failed to open until the bridge was
        /// toggled or Revit restarted. A request Revit takes longer than a
        /// minute over is ordinary, so a full house that outlives one is too.
        /// Now it tries every 100 ms for the first minute, then every second,
        /// and says so in the log once a minute; the first instance that comes
        /// free is listening again. Null means the bridge was stopped, and
        /// nothing else.
        /// </summary>
        private async Task<NamedPipeServerStream> CreateWaitingPipeAsync(CancellationToken token)
        {
            var since = DateTime.UtcNow;
            var nextNote = TimeSpan.FromMinutes(1);
            for (var attempt = 0; ; attempt++)
            {
                if (token.IsCancellationRequested) return null;
                try
                {
                    var created = CreatePipe();
                    lock (_pipeLock) { _waitingPipe = created; }
                    if (attempt > 0)
                        _log("A pipe instance came free; the bridge is listening again.");
                    return created;
                }
                catch (Exception ex)
                {
                    if (token.IsCancellationRequested) return null;
                    var waited = DateTime.UtcNow - since;
                    if (attempt == 0)
                        _log((ex is IOException
                                 ? "Every pipe instance is in use"
                                 : "The next pipe instance could not be made")
                             + "; trying again until one is: " + ex.Message);
                    else if (waited >= nextNote)
                    {
                        _log(string.Format(CultureInfo.InvariantCulture,
                            "Still no free pipe instance after {0:0} minute(s); still trying, " +
                            "and the bridge is still running: {1}",
                            waited.TotalMinutes, ex.Message));
                        nextNote += TimeSpan.FromMinutes(1);
                    }
                }

                var pause = DateTime.UtcNow - since < TimeSpan.FromMinutes(1) ? 100 : 1000;
                try { await Task.Delay(pause, token).ConfigureAwait(false); }
                catch (OperationCanceledException) { return null; }
            }
        }

        /// <summary>
        /// NO CONNECTION FROM ANOTHER COMPUTER - D-162. The allow rule names the
        /// current user, and the same user's account logged on OVER THE NETWORK
        /// carries that SID too: a named pipe is reachable over SMB while the
        /// Server service runs. Microsoft's guidance for a pipe meant to be used
        /// locally only is to deny NT AUTHORITY\NETWORK, which every network
        /// logon carries and no local one does. A deny rule is read before any
        /// allow, so this holds whatever the allow says.
        /// </summary>
        private static void DenyNetwork(PipeSecurity security)
        {
            security.AddAccessRule(new PipeAccessRule(
                new SecurityIdentifier(WellKnownSidType.NetworkSid, null),
                PipeAccessRights.FullControl,
                AccessControlType.Deny));
        }

        private NamedPipeServerStream CreatePipe()
        {
#if NET472 || NET48
            // Restrict the pipe to the current user. On .NET Framework the ACL
            // is supplied at construction.
            var security = new PipeSecurity();
            security.AddAccessRule(new PipeAccessRule(
                WindowsIdentity.GetCurrent().User,
                // CreateNewInstance is required as well as ReadWrite: without it
                // only the FIRST instance can be created, and every additional
                // one fails with "access denied". That is what makes the second
                // instance - the one that keeps a new connection instant -
                // possible at all.
                PipeAccessRights.ReadWrite | PipeAccessRights.CreateNewInstance,
                AccessControlType.Allow));
            DenyNetwork(security);

            return new NamedPipeServerStream(
                _identity.PipeName,
                PipeDirection.InOut,
                PipeInstances,
                PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous,
                4096, 4096,
                security);
#else
            // .NET 8+ (Revit 2025, 2026, 2027). THE SAME ACL, AND IT HAS TO BE
            // ASKED FOR HERE TOO - the comment that used to sit on these lines
            // said the default already restricted the pipe to the creating
            // user, and that was measured and found FALSE. Creating the pipe
            // with the arguments below and no PipeSecurity, then reading its
            // own ACL back on net8.0-windows, returns FIVE rules where the
            // Framework branch returns one:
            //
            //     Everyone                      Allow  Read, Synchronize
            //     NT AUTHORITY\ANONYMOUS LOGON  Allow  Read, Synchronize
            //     SYSTEM / Administrators / me  Allow  full
            //
            // Read is not Write, so no stranger could ever send a request and
            // the token still guards every command - but PipeInstances is more than one and
            // the newest connection takes the pipe, so anyone able to CONNECT
            // can displace the chat using Revit without sending a byte. The
            // Framework branch above was already right; this branch trusted a
            // default. FRAGMENT-ISSUES section 5b, row 23.
            //
            // NamedPipeServerStreamAcl.Create, not the constructor: .NET Core
            // has no NamedPipeServerStream constructor taking a PipeSecurity.
            // It needs no extra package on a `-windows` target framework, which
            // was checked by building it.
            //
            // ASKED FOR ON WINDOWS ONLY, AND THAT IS NOT A WEAKENING. An ACL is
            // a Windows object: constructing PipeSecurity anywhere else throws
            // PlatformNotSupportedException before a single rule is added, so
            // an unguarded call does not harden the pipe on Linux - it stops
            // the server starting at all. Revit is Windows-only and the add-in
            // never takes the other path. The one thing that does is
            // tests/Heron.Bridge.TestHost, which runs this very server with no
            // Revit and no Windows to prove the framing, the token check, the
            // newest-connection handover and the lease
            // (tests/test_bridge_roundtrip.py). It went red the day the ACL
            // arrived, on the exception above, and a suite that cannot start
            // the host proves nothing about any of them.
            //
            // What the other path gives up is the ACL and nothing else: on Unix
            // .NET backs a named pipe with a socket under the temp directory,
            // created with the process umask, and every request still has to
            // carry the per-session token. It is a test transport, not a
            // shipped one.
            if (OperatingSystem.IsWindows())
            {
                var security = new PipeSecurity();
                security.AddAccessRule(new PipeAccessRule(
                    WindowsIdentity.GetCurrent().User,
                    PipeAccessRights.ReadWrite | PipeAccessRights.CreateNewInstance,
                    AccessControlType.Allow));
                DenyNetwork(security);

                return NamedPipeServerStreamAcl.Create(
                    _identity.PipeName,
                    PipeDirection.InOut,
                    PipeInstances,
                    PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous,
                    4096, 4096,
                    security);
            }

            return new NamedPipeServerStream(
                _identity.PipeName,
                PipeDirection.InOut,
                PipeInstances,
                PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous,
                4096, 4096);
#endif
        }

        /// <summary>
        /// ONE LINE, WITH A CEILING ON IT.
        ///
        /// StreamReader.ReadLineAsync accumulates until it meets a newline,
        /// however far away that is - the 4096 handed to the constructor is
        /// the buffer, not a maximum. This read, and the parse after it, both
        /// run on UNAUTHENTICATED input: they have to, because the token is
        /// inside the line. The threat model answers the security half - the
        /// ACL keeps other people out, and a process already running as this
        /// user can do far worse than exhaust Revit's memory - so what a
        /// ceiling buys is robustness. A client that forgets the trailing
        /// newline, which the protocol requires, otherwise becomes unbounded
        /// growth inside Revit's process with nothing logged and no refusal,
        /// because the code is still waiting for a line that never ends.
        /// FRAGMENT-ISSUES section 5b, row 22.
        ///
        /// A character at a time, deliberately. The reader is buffered, so
        /// this is not a read syscall per character, and the alternative -
        /// chunked reads with leftovers carried between requests on one
        /// connection - is where a framing bug would live. Correct framing is
        /// worth more here than throughput on a local pipe.
        /// </summary>
        private static async Task<Line> ReadBoundedLineAsync(StreamReader reader)
        {
            var sb = new StringBuilder();
            var one = new char[1];

            while (true)
            {
                var got = await reader.ReadAsync(one, 0, 1).ConfigureAwait(false);

                // End of stream. A last line with no newline is still a line;
                // nothing at all means the client closed.
                if (got == 0) return new Line { Text = sb.Length == 0 ? null : sb.ToString() };

                var c = one[0];
                if (c == '\n') return new Line { Text = sb.ToString() };
                if (c == '\r') continue;                  // CRLF, or a stray CR
                if (sb.Length >= MaxRequestChars) return new Line { TooLong = true };
                sb.Append(c);
            }
        }

        /// <summary>What one read came back with: the line, or the refusal.</summary>
        private sealed class Line
        {
            public string Text;        // null when the client closed
            public bool TooLong;
        }

        /// <summary>
        /// One accepted pipe, and whether it is in the middle of an answer.
        ///
        /// The two threads that decide its fate - this connection's own
        /// handler, and the listen loop when a newer connection arrives - each
        /// move it with one compare-and-swap, so exactly one of two things
        /// happens and never both: it is displaced while waiting and closes at
        /// once, or it is displaced while answering and closes straight after
        /// the answer is written. A read finished in the same instant it is
        /// displaced is never dispatched: its pipe is already gone, so nothing
        /// is run that nobody can be told about.
        /// </summary>
        private sealed class Connection
        {
            private const int Waiting = 0;
            private const int Answering = 1;
            private const int DisplacedWaiting = 2;
            private const int DisplacedAnswering = 3;

            private int _state = Waiting;

            public Connection(NamedPipeServerStream pipe) { Pipe = pipe; }

            public NamedPipeServerStream Pipe { get; private set; }

            /// <summary>A request has been read. False: displaced, do not run it.</summary>
            public bool TryBeginAnswer()
            {
                return Interlocked.CompareExchange(ref _state, Answering, Waiting) == Waiting;
            }

            /// <summary>The answer is written. False: displaced meanwhile, close now.</summary>
            public bool TryEndAnswer()
            {
                return Interlocked.CompareExchange(ref _state, Waiting, Answering) == Answering;
            }

            /// <summary>A newer connection arrived. True: dispose it now.
            /// False: it is answering, and closes itself when it has.</summary>
            public bool Displace()
            {
                while (true)
                {
                    var now = Volatile.Read(ref _state);
                    var next = now == Waiting ? DisplacedWaiting
                             : now == Answering ? DisplacedAnswering
                             : now;
                    if (next == now) return now == DisplacedWaiting;
                    if (Interlocked.CompareExchange(ref _state, next, now) == now)
                        return next == DisplacedWaiting;
                }
            }
        }

        private async Task ServeAsync(Connection connection, CancellationToken token)
        {
            var pipe = connection.Pipe;
            try
            {
                var encoding = new UTF8Encoding(false);
                using (var reader = new StreamReader(pipe, encoding, false, 4096, true))
                using (var writer = new StreamWriter(pipe, encoding, 4096, true))
                {
                    writer.AutoFlush = true;

                    // The client holds one connection for a whole conversation
                    // rather than reconnecting per request, so read in a loop.
                    while (_running && !token.IsCancellationRequested)
                    {
                        var read = ReadBoundedLineAsync(reader);
                        var finished = await Task.WhenAny(read, Task.Delay(_idleRelease, token))
                                                 .ConfigureAwait(false);

                        // Secondary safety net only. Preemption above is what
                        // actually hands the session over; this just releases a
                        // connection nobody is using and nobody is waiting for.
                        if (!ReferenceEquals(finished, read)) return;

                        var request = await read.ConfigureAwait(false);

                        // PAST THE CEILING, AND THE CONNECTION GOES. Answering
                        // and carrying on would mean resynchronising on a
                        // newline this client has already shown it may never
                        // send. It reconnects for the next request, which is
                        // the same recovery preemption already relies on.
                        if (request.TooLong)
                        {
                            await writer.WriteLineAsync(Json.Error("request_too_long",
                                "That request was longer than Heron will read on one line. " +
                                "The protocol is one request per line, ending in a newline."))
                                .ConfigureAwait(false);
                            return;
                        }

                        var line = request.Text;
                        if (line == null) return;            // client closed
                        if (line.Length == 0) continue;

                        // Displaced in the instant the line arrived: the pipe
                        // is gone, so the request is not run at all.
                        if (!connection.TryBeginAnswer()) return;

                        string response;
                        try
                        {
                            response = Dispatch(line);
                        }
                        catch (Exception ex)
                        {
                            response = Json.Error("handler_failed", ex.Message);
                        }

                        // Never more than the client reads - 5b row 1167.
                        response = Bounded(response);

                        await writer.WriteLineAsync(response).ConfigureAwait(false);

                        // A newer connection took the session while Revit was
                        // working. The answer it was owed has now been written;
                        // the pipe goes, and the client reconnects next call.
                        if (!connection.TryEndAnswer()) return;
                    }
                }
            }
            catch (Exception)
            {
                // Preempted mid-read (the pipe was disposed by a newer
                // connection), cancelled, or a client that vanished. All three
                // mean the same thing here: stop serving this one.
            }
        }

        /// <summary>
        /// The answer, or - when it is larger than MaxReplyBytes - a refusal
        /// that knows the real size and names the run record that holds the
        /// whole answer, when the add-in wrote one. FRAGMENT-ISSUES 5b row
        /// 1167. Counted in UTF-8 bytes, which is what crosses to the client;
        /// a string short enough that it cannot reach the limit is not
        /// counted at all. Its words never say pipe: to an MEP modeller a pipe
        /// is in the model.
        /// </summary>
        internal static string Bounded(string response)
        {
            if (response == null || response.Length <= MaxReplyBytes / 3) return response;

            var bytes = Encoding.UTF8.GetByteCount(response);
            if (bytes <= MaxReplyBytes) return response;

            string run = null;
            try { run = Json.ReadString(response, "run"); } catch (Exception) { run = null; }

            var size = (bytes / (1024.0 * 1024.0)).ToString("0.0", CultureInfo.InvariantCulture);
            var limit = (MaxReplyBytes / (1024 * 1024)).ToString(CultureInfo.InvariantCulture);
            var message =
                "Revit finished the request, but its answer is " + size + " MB - more than the "
                + limit + " MB Heron passes back in one answer - so the answer was not sent. "
                + "If you asked for a change, it stands as Revit left it: look at the model "
                + "before asking again, and do not send it again. "
                + (string.IsNullOrEmpty(run)
                    ? "If you asked only to read, ask for less - fewer elements, or one view or "
                      + "one category at a time."
                    : "The whole answer is in Heron's run record " + run
                      + " - read it a page at a time with heron_run_record.");

            return Json.Error("reply_too_large", message,
                              Json.Num("replyBytes", bytes),
                              Json.Num("limitBytes", MaxReplyBytes),
                              string.IsNullOrEmpty(run) ? null : Json.Str("run", run));
        }

        private string Dispatch(string request)
        {
            // Authenticate before anything else, including before deciding the
            // operation is unknown - an unauthenticated caller learns nothing
            // about what this bridge can do.
            if (!_identity.TokenMatches(Json.ReadString(request, "token")))
            {
                return Json.Error("unauthorized",
                    "Missing or wrong token. Read it from this session's file in " +
                    BridgeIdentity.DiscoveryDirectory + ".");
            }

            var op = Json.ReadString(request, "op");

            // PING AND INFO NEED NO LEASE, and that exemption is the point of
            // the lease as much as the refusal is.
            //
            // docs/25: the picker's (free)/(in use) column has nothing
            // truthful to show without a lease - and it would have nothing to
            // show WITH one either, if merely looking took the Revit. Asking
            // "who has this?" must not be the act of claiming it.
            if (op == "ping")
            {
                return Json.Ok(Json.Bool("pong", true));
            }

            if (op == "info")
            {
                var holder = HeronLease.Holder;
                var switches = HeronPermissions.Switches();

                // THE FILE THIS REVIT READS ITS SETTINGS FROM (Q-70, decided
                // 2026-11-15). On a PC whose Claude app keeps its own copy of
                // the Heron folder there are two heron.config files under one
                // name, and the chat's copy is not the one this Revit reads.
                // So Revit names its own, and whether it was there, for the
                // settings that are still in it - Ask to Keep, the Companion,
                // the waiting times. NOT Changes, Admin or Publish: since
                // D-166 they are held in memory, below, and no file decides
                // them. Q-70 first read those three here from the file too;
                // D-166 removed that, and the switches below are the memory's.
                //
                // READ, NEVER WRITTEN. Nothing here saves, and nothing on a
                // request is read to choose what is said (Golden Rule 19).
                // Optional fields, like askToKeep beside them: an older
                // client ignores them, so the protocol version stands.
                var settingsFile = HeronConfig.FilePath;

                // AND WHO HOLDS THE MODEL IN FRONT (row 5b-1645, D-141). The
                // lease above is per Revit and per PERSON, so a chat was told
                // "(free)" while another of the owner's chats held the model in
                // front, and was refused on its next request. Looked at, never
                // claimed or renewed - the lease's own rule for this op. Said
                // only when the add-in has told this bridge how to ask; an
                // older add-in says nothing, as before. A fault asking says
                // nothing too: this answer must never fail for it.
                var hold = (BridgeModelHold)null;
                var holdOf = BridgeActiveModel.HoldOf;
                var activeKey = BridgeActiveModel.Key;
                if (holdOf != null && activeKey != null)
                {
                    try { hold = holdOf(activeKey, Json.ReadString(request, "conversation")); }
                    catch (Exception) { hold = null; }
                }

                return Json.Ok(
                    Json.Num("pid", _identity.ProcessId),
                    Json.Str("revitVersion", _identity.RevitVersion),
                    Json.Str("addinVersion", _identity.AddinVersion),
                    Json.Num("protocolVersion", BridgeIdentity.ProtocolVersion),
                    // The missing data. Before this, the only way to know that
                    // another chat was using a Revit was for a person to
                    // remember and say so.
                    Json.Bool("inUse", holder != null),
                    Json.Bool("mine", holder != null && holder == Json.ReadString(request, "client")),
                    Json.Num("leaseSecondsRemaining", (long)HeronLease.SecondsRemaining),
                    // WHETHER A JOB WAITS FOR THE MODELLER ON IT (row 5b-1838).
                    // While one does the lease cannot lapse, and the number
                    // above is only the least it can then last - so a session
                    // list read "~5 min left" for as long as a box stayed
                    // open. Said, claiming nothing; an older client ignores it.
                    Json.Bool("leaseWaitingForModeller", HeronLease.Waiting),
                    // The model in front, as the add-in last saw it on Revit's
                    // thread - a title only, read without the lease and without
                    // Revit (5b-1470 c). Null before any view was activated.
                    Json.Str("activeModel", BridgeActiveModel.Title),
                    // WHETHER THIS REVIT ASKS KEEP OR DISCARD before it keeps
                    // a change from a chat - the owner's Ask to Keep switch
                    // (D-126, D-138), through the one reader the executor
                    // decides by, which loads the settings on every call: a
                    // switch flipped mid-session is what the next info says.
                    // Until this, a chat learned which it was only afterwards,
                    // from the verdict, and could not tell the modeller
                    // beforehand whether Revit would ask.
                    //
                    // SAID, NEVER SET, AND NEVER DECIDED BY. Nothing on the
                    // wire may turn the question off (Golden Rule 19, D-126
                    // item 5): this file reads no such field off a request,
                    // and the executor reads the switch again for itself at
                    // the moment it keeps. It is the switch alone - not
                    // whether the modeller has kept "the rest of this job"
                    // (D-138), which lives in the add-in, and not the delete
                    // box, which Ask to Delete decides (D-142, D-197). An
                    // optional field, like activeModel: a client that does not
                    // know it ignores it, so the protocol version stands.
                    //
                    // NAMED FOR THE SWITCH AS REVIT SHOWS IT, not for its
                    // settings key: tests/test_keep_question.py fails the
                    // Python side on the bare name of that key anywhere in
                    // it, as a field that could be SENT to skip the question.
                    // This one is only ever answered.
                    Json.Bool("askToKeep", HeronPermissions.AsksBeforeKeeping()),
                    // AND WHETHER REVIT SHOWS ITS DELETE BOX AND A DRAFT'S
                    // KEEP OR DISCARD - the Ask to Delete switch (D-197), held
                    // in this Revit's memory, on at every start - and off again
                    // if the modeller left it off with Remember my switches on
                    // and pressed Heron (D-253). Said so a chat
                    // knows before a delete that Revit will NOT ask, and asks
                    // the modeller in words first (Article 7). Said, never
                    // set, never decided by - as askToKeep above. Optional.
                    Json.Bool("askToDelete", HeronPermissions.AsksInRevit()),
                    // Q-70: the file this Revit reads its settings from, and
                    // whether it was there - the settings D-166 left in it.
                    Json.Str("settingsFile", settingsFile),
                    Json.Bool("settingsFileFound", File.Exists(settingsFile)),
                    // CHANGES, ADMIN AND PUBLISH, AS THIS REVIT HOLDS THEM
                    // (D-166). Held in memory since 2026-11-16, not in
                    // heron.config, so a chat cannot learn them from the file
                    // any more - and on a PC whose Claude keeps a private copy
                    // of the settings folder it never could (Q-70). Said for
                    // the chat's health report to show, NEVER set from here:
                    // this file reads no such field off a request, and the
                    // gate looks at the switches again for itself. Optional
                    // fields, like askToKeep: a client that does not know them
                    // ignores them, so the protocol version stands.
                    Json.Bool("changes", switches.Changes),
                    Json.Bool("admin", switches.Admin),
                    Json.Bool("publish", switches.Publish),
                    // AND WHICH THE ADMINISTRATOR'S CEILING HOLDS OFF (D-166
                    // layer 3), so a chat can say "ask the PC's administrator"
                    // rather than "turn it on in Settings", which would not work.
                    Json.Bool("changesLocked", switches.ChangesLocked),
                    Json.Bool("adminLocked", switches.AdminLocked),
                    Json.Bool("publishLocked", switches.PublishLocked),
                    // AND THE HOLD ON THE MODEL IN FRONT (row 5b-1645), above.
                    // Optional fields, like askToKeep: absent when the add-in
                    // has not said how to ask (Json.Ok leaves out a null), and
                    // a client that does not know them ignores them, so the
                    // protocol version stands.
                    hold == null ? null : Json.Bool("activeModelHeld", hold.Held),
                    hold == null ? null : Json.Bool("activeModelMine", hold.Held && hold.Mine),
                    hold == null ? null : Json.Num("activeModelHoldSecondsRemaining",
                                                   hold.Held ? hold.SecondsRemaining : 0));
            }

            // HANDING IT BACK, WHICH IS THE HALF THAT WAS MISSING.
            //
            // The lease is claimed on every request and renewed for five
            // minutes each time, so a chat that has FINISHED still holds the
            // Revit for five minutes after its last command. Switching chats
            // meant waiting that out or reaching for the ribbon button. The
            // mechanism to give it up existed from the start and nothing ever
            // called it.
            //
            // THIS IS NOT THE OLD PROJECT'S TAKEOVER, AND THE DIFFERENCE IS
            // THE WHOLE POINT. There, a new chat preempted the old one
            // instantly - listed in that project's own spec under
            // "Limitations", and the reason its user had to police it by
            // saying "don't go to Revit, another session is running". Here the
            // chat that OWNS the session gives it up when its work is done.
            // Nobody is ever cut off mid-job, and HeronLease.Release refuses
            // anyone but the holder, so this can never become a way to take
            // another chat's Revit.
            //
            // BEFORE THE LEASE CLAIM, beside ping and info, because claiming
            // in order to release would renew the very thing being given up.
            // It touches no model and needs no Revit thread.
            //
            // AND THESE THREE ARE THE WHOLE OF WHAT IS ANSWERED HERE. Anything
            // answered in this file never reaches RequestHandler, so it never
            // reaches RevitOperations.Run and never reaches Gate - the one
            // place that checks an operation's declared risk, and whose own
            // justification is "for the sake of the operation nobody has
            // written yet". A fourth `if` beside these would inherit that
            // bypass for free. tests/test_tool_registry.py now names ping,
            // info and release as the allow-list and fails on a fourth, so
            // adding one is a conversation rather than an accident.
            // FRAGMENT-ISSUES section 5b, row 14.
            if (op == "release")
            {
                var who = Json.ReadString(request, "client");
                var released = HeronLease.Release(who);

                return Json.Ok(
                    Json.Bool("released", released),
                    // A caller that did not hold it is told so plainly rather
                    // than getting a bare false: "nothing to give back" and
                    // "somebody else has it" are different facts, and only one
                    // of them means waiting.
                    Json.Str("message", released
                        ? "Session handed back. Another chat can use this Revit now."
                        : (HeronLease.Holder == null
                            ? "Nothing to hand back - this Revit was not held."
                            : "Not yours to hand back: another chat holds this Revit.")));
            }

            // THE LEASE. One Revit is one door: a second chat is refused here
            // rather than taking the session and chopping whatever the first
            // was doing. Claiming also RENEWS, so an active chat never loses
            // its hold.
            var lease = HeronLease.Claim(Json.ReadString(request, "client"));
            if (!lease.Granted)
            {
                // THE NUMBERS TOO, under the names `info` uses for its own, so a
                // chat can say them its own way (issue #2182). Never the client id.
                return Json.Error("session_in_use", lease.Message,
                    Json.Num("leaseSecondsRemaining", (long)lease.SecondsRemaining),
                    Json.Num("leaseHeldSeconds", (long)lease.HeldSeconds),
                    Json.Num("leaseQuietSeconds", (long)lease.QuietSeconds),
                    Json.Bool("leaseWaitingForModeller", lease.Waiting));
            }

            var handler = RequestHandler;
            if (handler != null)
            {
                var answer = handler(request);

                // A CALL THE MODEL HOLD REFUSED NEVER RAN, SO IT KEEPS NO LEASE
                // IT ONLY JUST TOOK - row 5b-1662. The lease is claimed above,
                // before the add-in asks whether another conversation holds the
                // model (D-141), so a chat call refused "Nothing was sent to the
                // model" left this Revit leased to that chat for five minutes,
                // and the conversation holding the model was locked out of the
                // Revit by a call that never ran. A lease the caller already
                // held before this request is its own, and is kept.
                if (lease.Fresh && Json.ReadString(answer, "error") == "model_in_use")
                    HeronLease.Release(lease.Holder);
                return answer;
            }

            return Json.Error("unknown_op",
                "No handler for '" + (op ?? "(none)") + "'. This bridge supports ping and info " +
                "on its own; everything else needs the add-in's request handler.");
        }

        private static void Dispose(IDisposable resource)
        {
            if (resource == null) return;
            try { resource.Dispose(); }
            catch (IOException) { }
            catch (ObjectDisposedException) { }
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
