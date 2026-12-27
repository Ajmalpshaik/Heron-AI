#!/usr/bin/env python3
# Heron-Agent:  HERON-DEV-INT-012
# Heron-Step:   1
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

# THIS SUITE OWNS HERON-DEV-INT-012, DECIDED BY THE OWNER ON 2026-09-18,
# in a sitting that ran from the 17th and crossed midnight while he answered.
#
# The row is "runs integration tests against a MOCKED REVIT BOUNDARY", and that
# is exactly what this is: tests/Heron.Bridge.TestHost runs the bridge with no
# Revit at all - pipe naming, discovery, framing, ping - because Heron.Bridge
# deliberately carries no Revit reference. docs/13 section 3 describes the
# approach; this has been it since the first commit.
#
# WHY IT WAITED, AND IT WAS NOT FOR WANT OF A FILE. D-75 put it plainly:
# "its candidates fit the row exactly and are both layer `test`. Claiming one
# makes a third agent claimed by nothing but a suite, which
# test_contract_reference.py shows rather than drops on purpose. Allowed,
# awkward, and the owner's call."
#
# So the awkwardness is real and is now ACCEPTED rather than removed. Writing a
# third file in brain/ or tools/ to dodge it would have been the agent
# explosion HERON-AHR-WFP-015 exists to refuse - a new file whose only job is
# to be a tidier place for a claim.
#
# What that costs: test_contract_reference.py will report this agent among the
# ones built without a contract, under layer `test`. That report is right to
# say so and the number is not a defect.

"""
Step 1 acceptance test - the pipe round trip, plus Step 6's lease.

Runs WITH NO REVIT. That is the whole point of it, and Step 6 made it more
valuable: the lease lives in the Kernel and knows nothing about models, so
this file verifies it without Revit ever being opened.

Starts the Revit-free bridge host, connects to it, and checks that ping comes
back. Proves the transport without Revit, without the discovery directory, and
without any cross-process filesystem assumptions.

ON A PC WITH REVIT OPEN, LEAVE IT TO CI (row 5b-2396). On Windows each host
announces itself in Heron's own folder for as long as it runs, so a chat open
there sees one more Revit 2024 for a while. The file is taken away after.

    dotnet build tests/Heron.Bridge.TestHost -p:RevitVersion=2024
    python tests/test_bridge_roundtrip.py

TWO PLATFORMS, ONE SET OF CHECKS
--------------------------------
It used to print SKIP anywhere but Windows. It no longer does, because the
thing being tested is not Windows-specific: .NET implements NamedPipeServerStream
on Unix as a socket in the temp directory, so the same compiled bridge answers
the same protocol there. Only the two lines that OPEN the connection differ.

That is why this is one file with a transport shim rather than a second copy
for POSIX. Every assertion below runs on both, and a copy would have started
drifting the first time one of them was edited - this repository has been bitten
by two-lists-of-the-same-thing more than once.

BE HONEST ABOUT WHICH RUN YOU HAVE. A POSIX run proves the framing, the JSON
parser, the token check, the newest-connection-wins handover, the toggle cycle
and ALL of the lease - every one of which is plain C# with no operating system
in it. It does NOT prove the Windows named pipe itself: its naming, its
security descriptor, or the CreateNewInstance flag in note 2 of HANDOVER
section 4. Revit runs on Windows, so a POSIX pass is a strong signal and is
never the final word - A4 in NEEDS-CHECKING.md means the WINDOWS run.

Exit 0 = the bridge works. Exit 3 = the host binary has not been built, so
nothing was checked - that is NOT a pass, and the line above says what to run.
This is the "Prove it" line for Step 1 in docs/27-build-order.md, in a form
that can run in CI on a machine with no Revit installed.
"""

import json
import os
import re
import socket
import shutil
import subprocess
import sys
import tempfile
import threading
import time

WINDOWS = os.name == "nt"

# The repository's fourth state - see tests/README.md. Not a pass, not a
# failure: the suite could not run, and says so rather than guessing.
COULD_NOT_RUN = 3

REVIT_VERSION = "2024"
HOST_LIFETIME_S = "45"
CONNECT_TIMEOUT_S = 10.0

HOST_PROJECT = os.path.join("tests", "Heron.Bridge.TestHost")

# TWO OUTPUT DIRECTORIES, ON PURPOSE.
#
# Revit 2020-2024 mean net472/net48, whose build output is an .exe that only
# Windows can run. Off Windows the same sources are built for net8.0 instead,
# which produces a .dll the installed runtime launches.
#
# They cannot share a directory. Directory.Build.props writes every build to
# bin/x64/<Configuration>/<RevitVersion>/, which keeps the eight Revit releases
# apart but NOT the two platforms: a POSIX build of 2024 and a Windows build of
# 2024 would both claim bin/x64/Debug/2024. `tools/check-compile.py` builds this
# project once per Revit version, so whichever ran last would win. That is not
# hypothetical: it happened the first time the two were run in one sitting, and
# this file went from 32 passes to "not found". The POSIX host therefore gets
# its own folder, via the explicit -p:OutputPath in BUILD_HINT below, and the
# two never meet.
#
# THE VERSION SEGMENT IS NOT OPTIONAL - fixed 2026-09-22.
#
# _WIN_DIR read bin/x64/Debug, flat, from before OutputPath grew its
# $(RevitVersion) segment. Every build after that change landed in
# bin/x64/<Configuration>/2024 while this file kept launching whatever was left
# in the flat folder - a Heron.Bridge.dll from 2026-09-16, predating the
# request-too-long ceiling. The two checks covering that ceiling went red, and
# rebuilding could not clear them in EITHER configuration, because neither
# Debug nor Release writes where this was looking. It read as a transport
# defect for two sessions. A path that names the configuration but not the
# version is half a path.
#
# THE POSIX TARGET FRAMEWORK IS DETECTED, NOT HARDWIRED - fixed 2026-09-02.
#
# It said net8.0. That was true of the machine it was written on and false of
# the next one: this container ships the .NET 10 SDK and NO .NET 8 runtime, so
# the project BUILT and the host would not START -
#
#   You must install or update .NET to run this application.
#   Framework: 'Microsoft.NETCore.App', version '8.0.0'
#
# and the suite reported "not found" for four sessions running, which reads as a
# missing build rather than a missing runtime. A pinned framework in a test that
# exists to run on whatever machine is in front of it is a machine-specific
# assumption written down as a constant.
#
# `dotnet --list-runtimes` is the only thing that knows, so it is asked.
def _posix_tfm():
    """The newest Microsoft.NETCore.App the machine can actually run.

    Returns e.g. "net10.0". Falls back to net8.0 - the previous hardcoded
    value - when the question cannot be answered, so a machine where dotnet
    behaves unexpectedly is no worse off than before this was written.
    """
    try:
        out = subprocess.check_output(["dotnet", "--list-runtimes"],
                                      stderr=subprocess.STDOUT).decode("utf-8", "replace")
    except Exception:                                   # noqa: BLE001
        return "net8.0"

    majors = []
    for line in out.splitlines():
        if not line.startswith("Microsoft.NETCore.App "):
            continue
        version = line.split()[1]
        head = version.split(".")[0]
        if head.isdigit():
            majors.append(int(head))

    return "net%d.0" % max(majors) if majors else "net8.0"


POSIX_TFM = _posix_tfm()

_WIN_DIR = os.path.join(HOST_PROJECT, "bin", "x64", "Debug", REVIT_VERSION)
_POSIX_DIR = os.path.join(HOST_PROJECT, "bin", "x64", "Debug-%s" % POSIX_TFM)

HOST_EXE = os.path.join(_WIN_DIR, "Heron.Bridge.TestHost.exe")
HOST_DLL = os.path.join(_POSIX_DIR, "Heron.Bridge.TestHost.dll")

# The exact command that produces the binary this file needs, so a failure
# says what to run rather than what is missing.
BUILD_HINT = (
    "dotnet build %s -p:RevitVersion=%s" % (HOST_PROJECT, REVIT_VERSION)
    if WINDOWS else
    "dotnet build %s -p:RevitVersion=%s -p:HeronTfm=%s -p:OutputPath=bin/x64/Debug-%s/"
    % (HOST_PROJECT, REVIT_VERSION, POSIX_TFM, POSIX_TFM))


def host_binary():
    """Where the built host is, and whether it is there at all."""
    return HOST_EXE if WINDOWS else HOST_DLL


def host_command(*args):
    """How to start the host: directly on Windows, through the runtime elsewhere."""
    if WINDOWS:
        return [HOST_EXE] + list(args)
    return ["dotnet", HOST_DLL] + list(args)


def _pipe_endpoint(pipe_name):
    """
    Where the server is listening, in this operating system's terms.

    On Windows a named pipe is a path under \\\\.\\pipe. On Unix, .NET has no
    named pipes to use, so NamedPipeServerStream is a socket named
    CoreFxPipe_<name> in the temp directory. Both are the SAME C# object;
    only the address differs, which is why one shim is enough.
    """
    if WINDOWS:
        return "\\\\.\\pipe\\" + pipe_name
    return os.path.join(os.environ.get("TMPDIR", "/tmp"), "CoreFxPipe_" + pipe_name)


def _open_endpoint(path):
    """One connection, as a file-like object with read/write/close."""
    if WINDOWS:
        return open(path, "r+b", buffering=0)
    sock = socket.socket(socket.AF_UNIX, socket.SOCK_STREAM)
    try:
        sock.connect(path)
    except OSError:
        sock.close()
        raise
    # buffering=0 so a read of one byte is one byte, exactly as the Windows
    # handle behaves - the framing checks below read a byte at a time on
    # purpose, to prove the bridge terminates its own lines.
    return sock.makefile("rwb", buffering=0)


def connect(pipe_name, timeout=CONNECT_TIMEOUT_S):
    """Open the connection, retrying until the server is listening."""
    path = _pipe_endpoint(pipe_name)
    deadline = time.time() + timeout
    last = None
    while time.time() < deadline:
        try:
            return _open_endpoint(path)
        except OSError as exc:
            last = exc
            time.sleep(0.1)
    raise RuntimeError("could not open %s within %.0fs: %s" % (path, timeout, last))


TOKEN = None      # this session's secret, read from the host's own output


def send_raw(handle, text):
    """Send an exact line. Needed for requests a dict cannot express."""
    handle.write((text + "\n").encode("utf-8"))
    line = b""
    while not line.endswith(b"\n"):
        chunk = handle.read(1)
        if not chunk:
            raise RuntimeError("pipe closed before a full response arrived")
        line += chunk
    return json.loads(line.decode("utf-8").strip())


# This test's own chat identity. Step 6 added the lease (HeronLease): a request
# for anything except ping and info must say WHICH chat it is from, or it is
# refused as anonymous. Without this every non-exempt call in this file started
# failing with session_in_use - found by reading, since this file cannot run on
# the machine it was edited on.
CLIENT = "roundtrip-a"
OTHER_CLIENT = "roundtrip-b"


def call(handle, op, client=CLIENT, conversation=None, fields=None):
    body = dict(fields or {}, op=op, token=TOKEN)
    if client is not None:
        body["client"] = client
    if conversation is not None:
        body["conversation"] = conversation
    handle.write((json.dumps(body) + "\n").encode("utf-8"))
    line = b""
    while not line.endswith(b"\n"):
        chunk = handle.read(1)
        if not chunk:
            raise RuntimeError("pipe closed before a full response arrived")
        line += chunk
    return json.loads(line.decode("utf-8").strip())


# WHERE THE HOSTS ANNOUNCE THEMSELVES - row 5b-2396. A bridge writes
# <process id>.json in a folder of Heron's, and a chat open on this PC reads that
# folder to find Revit. ON LINUX .NET takes it from XDG_DATA_HOME, so every host
# here is given a scratch one. ON WINDOWS it is the user's own whatever the
# environment says, and nothing in the bridge lets a caller name another folder -
# rightly, since what could move it for a test could move it for anybody. There
# the file is in the live folder while a host runs, and _end takes it away again:
# a host stopped by terminate() never reaches its own Unpublish.
SCRATCH = tempfile.mkdtemp(prefix="heron-roundtrip-home-")
ANNOUNCED = {}            # process id -> the file that host said it wrote


def host_env(**extra):
    """This process's environment, with the announcement folder a scratch one."""
    env = dict(os.environ, **extra)
    if not WINDOWS:
        env["XDG_DATA_HOME"] = SCRATCH
    return env


def _announced(proc, line):
    """Keep the file this host says it announced itself in."""
    m = re.search(r"Announced\s+(\S.*\.json)\s*$", line)
    if m:
        ANNOUNCED[proc.pid] = m.group(1)
    return proc.pid in ANNOUNCED


def _end(proc, failures=None):
    """Stop a host this suite started, and take away the file it announced.

    ONLY ITS OWN: the name is the process id of a host started here, and that
    process has ended."""
    proc.terminate()
    try:
        proc.wait(timeout=5)
    except Exception:
        proc.kill()
        proc.wait()
    path = ANNOUNCED.pop(proc.pid, None)
    if path is None or os.path.basename(path) != "%d.json" % proc.pid:
        return
    try:
        os.remove(path)
    except OSError:
        pass
    if failures is None:
        return
    scratch = path.startswith(SCRATCH + os.sep)
    if os.path.exists(path):
        failures.append("the host's announcement was left behind: %s" % path)
    elif sys.platform.startswith("linux") and not scratch:
        failures.append("the host announced itself outside the scratch folder: %s" % path)
    else:
        print("  PASS  its announcement is gone from %s" % (
            "the scratch folder" if scratch else "Heron's own folder"))


def _started(*args, **popen):
    """A host, with the pipe name and token it printed - (proc, pipe, token)."""
    popen.setdefault("env", host_env())
    proc = subprocess.Popen(
        host_command(*args), stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
        universal_newlines=True, bufsize=1, **popen)
    pipe_name, token, announced = None, None, False
    deadline = time.time() + 25
    while time.time() < deadline and not (pipe_name and token and announced):
        line = proc.stdout.readline()
        if not line:
            break
        m = re.search(r"Pipe\s+(heron\.\S+)", line)
        if m:
            pipe_name = m.group(1)
        t = re.search(r"Token\s+(\S+)", line)
        if t:
            token = t.group(1)
        announced = _announced(proc, line)
    return proc, pipe_name, token


def _read_answer(handle):
    """The one line a request sent by hand is answered with, or None at end of stream."""
    line = b""
    while not line.endswith(b"\n"):
        chunk = handle.read(1)
        if not chunk:
            break
        line += chunk
    return json.loads(line.decode("utf-8").strip()) if line.strip() else None


class HostLines(object):
    """
    What the host prints once its pipe and token are read, kept on a thread
    of its own so the suite can WAIT FOR A LINE rather than sleep and hope.

    ROW 5b-2293. Two checks below send a job the host spends a while on, then
    connect a newer chat while it runs. They used to wait a fixed 0.4 s and
    0.5 s first. On a loaded CI runner the job had sometimes not started by
    then: chat B was refused as if no job waited, or the older connection had
    not been read yet and was dropped as idle. The host now says when the job
    has started (`test_wait: working`, `test_awaiting_modeller: holding`), and
    the suite waits for that - the same checks, made at the moment they are
    about, however slow the machine.
    """

    def __init__(self, stream):
        self._lines = []
        self._seen = threading.Condition()
        reader = threading.Thread(target=self._read, args=(stream,))
        reader.daemon = True
        reader.start()

    def _read(self, stream):
        for line in iter(stream.readline, ""):
            with self._seen:
                self._lines.append(line.rstrip())
                self._seen.notify_all()

    def mark(self):
        """How many lines so far - pass it to wait_for to look only after it."""
        with self._seen:
            return len(self._lines)

    def wait_for(self, text, since, timeout=15.0):
        """True once a line after `since` holds `text`; False after `timeout`."""
        deadline = time.time() + timeout
        with self._seen:
            while True:
                if any(text in line for line in self._lines[since:]):
                    return True
                left = deadline - time.time()
                if left <= 0:
                    return False
                self._seen.wait(left)


def reply_limits_agree(failures):
    """The bridge's limit on an answer is the client's - 5b row 1167. Read from
    both files, so a change to either alone fails here."""
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    with open(os.path.join(root, "revit", "Heron.Bridge", "BridgeServer.cs"),
              encoding="utf-8") as fh:
        server = fh.read()
    with open(os.path.join(root, "mcp", "client", "heron_bridge_client.py"),
              encoding="utf-8") as fh:
        client = fh.read()
    cs = re.search(r"const int MaxReplyBytes = ([0-9 *]+);", server)
    py = re.search(r"^REPLY_LIMIT_BYTES = ([0-9 *]+)$", client, re.M)

    def value(found):
        if not found:
            return None
        total = 1
        for part in found.group(1).split("*"):
            total *= int(part.strip())
        return total

    if cs is None:
        failures.append("the bridge names no limit on an answer (MaxReplyBytes)")
    elif value(cs) != value(py):
        failures.append("the bridge's limit on an answer (%s) is not the client's (%s)"
                        % (value(cs), value(py)))
    else:
        print("  PASS  the bridge and the client hold one limit on an answer: %d bytes"
              % value(cs))
    return value(cs) or 16 * 1024 * 1024


def too_large_is_refused(pipe_name, failures):
    """An answer over the limit is refused whole by the bridge, with its size and
    the run record that holds it - never sent for the client to refuse. 5b row
    1167. Seen to FAIL on BridgeServer.cs as it stood: the padding was sent."""
    limit = reply_limits_agree(failures)
    big = connect(pipe_name, timeout=3.0)
    try:
        big.write((json.dumps({"op": "test_big", "bytes": str(limit + 1024),
                               "run": "wf-20261120-120000-0001-abcd",
                               "token": TOKEN, "client": CLIENT}) + "\n").encode("utf-8"))
        line = b""
        while not line.endswith(b"\n") and len(line) <= limit + 4096:
            chunk = big.read(65536 if len(line) > 1024 else 1)
            if not chunk:
                break
            line += chunk
        if len(line) > 1024 * 1024:
            failures.append("an answer over the limit crossed whole: %d bytes" % len(line))
            return
        answer = json.loads(line.decode("utf-8").strip()) if line.strip() else None
        said = (answer or {}).get("message") or ""
        if (answer and answer.get("error") == "reply_too_large"
                and answer.get("replyBytes", 0) > limit
                and answer.get("limitBytes") == limit
                and answer.get("run") == "wf-20261120-120000-0001-abcd"
                and "heron_run_record" in said and "pipe" not in said.lower()):
            print("  PASS  an answer over the limit is refused by the bridge, with its size "
                  "and its run record")
        else:
            failures.append("an answer over the limit was not refused as reply_too_large "
                            "with its size and run record: %r" % (answer,))
    finally:
        big.close()


def lease_held_while_waiting(pipe_name, host, failures):
    """
    A JOB WAITING FOR THE MODELLER HOLDS ITS CHAT'S LEASE - row 5b-1745.

    The bridge claims the lease as a request ARRIVES, and nothing renewed it
    while the job ran, so a Keep or Discard box, the delete box or a pick left
    open past `bridge.leaseMinutes` let a chat with another client id take
    this Revit mid-wait. The add-in now holds the lease for the job's own
    client while it waits (RevitDispatcher.AwaitingModeller), and its clock
    starts again when the job ends. `test_awaiting_modeller` is the host's
    stand-in for that job, as `test_wait` is for Revit working.

    WHAT THIS CANNOT WAIT FOR: the lease outlasting its own lifetime - five
    minutes as installed. tests/Heron.Kernel.TestHost runs that, section 11, on
    a clock of its own. This holds the half only the pipe can show: the one
    lease this host's bridge has, held and let go through HeronLease, and the
    other chat told why.
    """
    import shutil
    import tempfile

    print("A job waiting for the modeller holds its chat's lease (row 5b-1745):")
    # THE MODELLER ANSWERS WHEN THIS FILE IS MADE - row 5b-2293. A fixed 3 s
    # job ran out before chat B's request was looked at on a busy runner, 2
    # runs in 150; the job now waits until chat B has been checked. Never
    # under 3 s, all the same: the clock check below needs a wait long enough
    # that a clock counted from BEFORE it would show.
    scratch = tempfile.mkdtemp(prefix="heron-roundtrip-answer-")
    answered = os.path.join(scratch, "answered")
    waiting = connect(pipe_name, timeout=3.0)
    try:
        call(waiting, "no_such_operation", client=CLIENT)       # chat A holds it, renewed now
        before = call(waiting, "info", client=CLIENT).get("leaseSecondsRemaining")
        mark = host.mark()
        # 120 s is a ceiling only, past this host's own 45 s life: the
        # suite makes the file in every case, below or in `finally`.
        waiting.write((json.dumps({"op": "test_awaiting_modeller", "ms": "120000",
                                   "until": answered, "token": TOKEN,
                                   "client": CLIENT}) + "\n").encode("utf-8"))
        # The stand-in job is waiting once the host says so - row 5b-2293.
        if not host.wait_for("test_awaiting_modeller: holding", mark):
            failures.append("the host never said its job waiting for the modeller had started")
        holding_since = time.time()
        other = connect(pipe_name, timeout=3.0)
        try:
            reply = call(other, "no_such_operation", client=OTHER_CLIENT)
            message = reply.get("message") or ""
            if (reply.get("error") == "session_in_use"
                    and "waiting for an answer in Revit" in message):
                print("  PASS  chat B is refused while chat A's job waits, and told it waits "
                      "for an answer in Revit")
            else:
                failures.append("while chat A's job waited for the modeller, chat B got %r" % reply)

            time.sleep(max(0.0, 3.0 - (time.time() - holding_since)))
            open(answered, "w").close()          # the modeller answers
            answer = _read_answer(waiting)
            if answer and answer.get("ok") and answer.get("held") is True:
                print("  PASS  the waiting job held chat A's lease")
            else:
                failures.append("the job waiting for the modeller held no lease: %r" % answer)

            after = call(other, "info", client=CLIENT)
            remaining = after.get("leaseSecondsRemaining")
            if (after.get("inUse") is True and after.get("mine") is True
                    and isinstance(before, int) and isinstance(remaining, int)
                    and remaining >= before - 1):
                print("  PASS  and once it ends the lease is chat A's still, its clock started "
                      "again from the end of the wait (%ss left, %ss before it)"
                      % (remaining, before))
            else:
                failures.append("after the wait the lease said inUse=%r mine=%r with %r s left, "
                                "against %r s before a 3 s wait - counted from before it"
                                % (after.get("inUse"), after.get("mine"), remaining, before))

            reply = call(other, "no_such_operation", client=OTHER_CLIENT)
            message = reply.get("message") or ""
            if (reply.get("error") == "session_in_use" and "It frees up after about" in message
                    and "waiting for an answer" not in message):
                print("  PASS  the hold ended with the job: chat B's refusal reads as it always did")
            else:
                failures.append("after the job ended chat B got %r" % reply)
        finally:
            other.close()
    finally:
        if not os.path.exists(answered):
            open(answered, "w").close()          # never leave the stand-in job waiting
        waiting.close()
        shutil.rmtree(scratch, ignore_errors=True)


def a_long_job_never_holds_the_door(failures):
    """
    A NEWER CHAT IS SERVED WHILE A JOB RUNS, HOWEVER FAST THAT JOB'S REQUEST
    CAME - row 5b-2293, its last cause.

    The bridge served each connection from its own listening loop, up to the
    first moment it had to wait. A request already there when the serving
    began left nothing to wait for, so the whole job ran in that loop and
    nobody else was served until it ended. In the check above the job was
    waiting for chat B and chat B for the job, until the host's own life ran
    out and its socket went: "Connection reset by peer", 2 runs in 1,389 on
    the CI runners, each 45 s long.

    HOW IT IS MADE TO HAPPEN: connections are queued with their requests
    already written, so the bridge comes to each late. Tried several times,
    because which of them it finds ready is the machine's to say. No clock is
    judged but one generous wait: the newer chat must be answered BEFORE the
    job is let go, which on the old code never came.
    """
    import shutil
    import tempfile

    print("A long job never keeps a newer chat waiting to be served (row 5b-2293):")
    scratch = tempfile.mkdtemp(prefix="heron-roundtrip-door-")
    proc, pipe_name, token = _started(REVIT_VERSION, "150")
    tries, held = 25, 0
    try:
        if not pipe_name or not token:
            failures.append("the host for the long-job check never reported its pipe")
            return
        host = HostLines(proc.stdout)
        ping = (json.dumps({"op": "ping", "token": token}) + "\n").encode("utf-8")
        for turn in range(tries):
            let_go = os.path.join(scratch, "answered-%d" % turn)
            mark = host.mark()
            opened, answers = [], []
            try:
                for _ in range(3):
                    quick = connect(pipe_name)
                    opened.append(quick)
                    try:
                        quick.write(ping)
                    except OSError:
                        pass                    # already displaced by the next: not the point here
                job = connect(pipe_name)
                opened.append(job)
                job.write((json.dumps({"op": "test_awaiting_modeller", "ms": "60000",
                                       "until": let_go, "token": token,
                                       "client": CLIENT}) + "\n").encode("utf-8"))
                if not host.wait_for("test_awaiting_modeller: holding", mark):
                    failures.append("the host never said the long job had started")
                    return

                def newer():
                    try:
                        chat = connect(pipe_name)
                        opened.append(chat)
                        chat.write(ping)
                        answers.append(_read_answer(chat))
                    except Exception as exc:                # noqa: BLE001 - said below
                        answers.append("%s: %s" % (type(exc).__name__, exc))

                asking = threading.Thread(target=newer)
                asking.daemon = True
                asking.start()
                asking.join(6.0)
                served = bool(answers) and isinstance(answers[0], dict) and answers[0].get("ok")
                open(let_go, "w").close()                   # only now may the job end
                asking.join(10.0)
                if not served:
                    held += 1
                    break
            finally:
                if not os.path.exists(let_go):
                    open(let_go, "w").close()
                for one in opened:
                    try:
                        one.close()
                    except OSError:
                        pass
        if held:
            failures.append("while a long job ran, a newer chat was not served until it ended "
                            "(try %d of %d)" % (turn + 1, tries))
        else:
            print("  PASS  the newer chat was answered before the job ended, %d times of %d"
                  % (tries, tries))
    finally:
        _end(proc, failures)
        shutil.rmtree(scratch, ignore_errors=True)


def the_model_a_request_names(handle, failures):
    """
    ROW 5b-2389, issue #2297: a list is read from the model the request names,
    and a selection is refused before anything is selected when that model is
    not in front. The host has two files called Tower open, the backup in front,
    and decides by the add-in's own rule, HeronPicture.Refusal.
    """
    mine = {"document": "Tower", "documentPath": "C:\\jobs\\Tower.rvt"}
    front = "C:\\backup\\Tower.rvt"

    def said(ok, what, reply):
        if ok:
            print("  PASS  %s" % what)
        else:
            failures.append("%s: %r" % (what, reply))

    reply = call(handle, "test_pinned_read", fields=mine)
    said(reply.get("ok") and reply.get("documentPath") == mine["documentPath"]
         and reply.get("wasActiveDocument") is False,
         "a list is read from the pinned model while another file of its name is in front", reply)
    reply = call(handle, "test_pinned_select", fields=mine)
    said(reply.get("error") == "document_not_in_front"
         and "NOTHING was selected" in (reply.get("message") or "")
         and "to the front in Revit" in (reply.get("message") or ""),
         "a selection there is refused, and says to bring that model to the front", reply)
    # A CHAT OF THE LAST VERSION NAMES NO MODEL, and gets the one in front.
    reply = call(handle, "test_pinned_read", fields={"expectProject": "template-id"})
    said(reply.get("ok") and reply.get("documentPath") == front and reply.get("selectedIn") == "",
         "the refused selection touched nothing, and a request naming no model gets the front one",
         reply)
    reply = call(handle, "test_pinned_read",
                 fields={"document": "Tower", "documentPath": "C:\\closed\\Tower.rvt"})
    said(reply.get("error") == "no_such_document"
         and "NOTHING was read" in (reply.get("message") or ""),
         "a pinned model that is closed is refused, never swapped for one of its name", reply)
    reply = call(handle, "test_pinned_read", fields={"document": "Draft"})
    said(reply.get("error") == "ambiguous_document",
         "two never-saved models of one name are refused, never picked between", reply)
    reply = call(handle, "test_pinned_select", fields={"document": "Tower", "documentPath": front})
    said(reply.get("ok") and reply.get("selectedIn") == front,
         "and a selection in the model that is in front is made", reply)


def ask_to_keep_said(failures):
    """
    `info` says what the owner's Ask to Keep switch is, read at the moment of
    the call (added 2026-11-12, tests/test_ask_to_keep_health.py has the rest).
    And, since 2026-11-16 (Q-70), the settings file the add-in reads and
    whether it was there - and, since D-166, Changes, Admin and Publish as it
    holds them in memory, which a switch line written into that file under the
    same running host does NOT move (tests/test_config_and_health.py has the
    rest).

    A HOST OF ITS OWN, WITH A SETTINGS FOLDER OF ITS OWN. The switch is a line
    in the settings file the kernel finds through the operating system's
    application-data folder, and this check has to WRITE that line. On Linux
    .NET takes that folder from XDG_CONFIG_HOME, so the host is started with
    it pointing at a scratch folder and nobody's real settings are touched.

    NOT RUN ANYWHERE ELSE, AND SAID. On Windows that folder is the user's own
    %APPDATA% whatever the environment says, so the only file there is to
    flip is the owner's real one - and a suite never writes that. What a real
    Revit says with the real switch is NEEDS-CHECKING Group NP.
    """
    import shutil
    import tempfile

    print()
    print("Ask to Keep, said by info (no Revit)...")
    if not sys.platform.startswith("linux"):
        print("  NOTE  NOT RUN here: the switch can only be flipped in the user's own")
        print("        settings file on this system, and a suite never writes that.")
        print("        Group NP in NEEDS-CHECKING.md is the run on a real Revit.")
        return

    home = tempfile.mkdtemp(prefix="heron-roundtrip-settings-")
    settings = os.path.join(home, "Heron", "config", "heron.config")
    proc, handle = None, None
    try:
        proc, pipe_name, token = _started(
            REVIT_VERSION, HOST_LIFETIME_S, env=host_env(XDG_CONFIG_HOME=home))
        if not pipe_name or not token:
            failures.append("ask to keep: the host never reported a pipe name and token")
            return
        globals()["TOKEN"] = token          # this host minted its own
        handle = connect(pipe_name)

        def said(value):
            """What info says once the settings file holds `value` (None: no file)."""
            if value is not None:
                if not os.path.isdir(os.path.dirname(settings)):
                    os.makedirs(os.path.dirname(settings))
                with open(settings, "w") as fh:
                    fh.write("write.askBeforeKeeping = %s\n" % value)
            reply = call(handle, "info")
            # `missing` rather than None, so a field that is not there reads
            # differently from one that is there and null.
            return reply.get("askToKeep", "missing") if reply.get("ok") else reply

        # AND THE FILE IT READS, AND ITS SWITCHES (Q-70, D-166, 2026-11-16):
        # the path the add-in read, whether it was there, and Changes, Admin
        # and Publish as it holds them - all three off in a fresh host, which
        # is a Revit that has just started - before any file exists.
        def held(reply):
            return dict((k, reply.get(k)) for k in ("changes", "admin", "publish"))

        blank = call(handle, "info")
        off = {"changes": False, "admin": False, "publish": False}
        if (blank.get("settingsFile") == settings and blank.get("settingsFileFound") is False
                and held(blank) == off and "switches" not in blank):
            print("  PASS  no settings file: info names the file it would read, says it "
                  "is not there, and every switch off")
        else:
            failures.append("settings: with no file info said file=%r found=%r switches=%r"
                            % (blank.get("settingsFile"), blank.get("settingsFileFound"),
                               held(blank)))

        first = said(None)
        if first is False:
            print("  PASS  no settings file: info says false - off, the default")
        else:
            failures.append("ask to keep: with no settings file info said %r, not false" % (first,))

        # THE SAME HOST, THE SAME CONNECTION, and only the file has changed:
        # what comes back is read at the moment of the call or it is not.
        on = said("true")
        if on is True:
            print("  PASS  switched on while the bridge runs: the next info says true")
        else:
            failures.append("ask to keep: switched on mid-session, info said %r, not true" % (on,))

        again = said("false")
        if again is False:
            print("  PASS  switched off again: the next info says false")
        else:
            failures.append("ask to keep: switched off mid-session, info said %r, not false"
                            % (again,))

        # THE SWITCHES, WRITTEN INTO THE FILE UNDER THE SAME RUNNING HOST -
        # AND NOT MOVED BY IT (D-166). Until the merge that brought D-166 in,
        # this flipped Changes and Admin on through the file and held that
        # the next info said so; since D-166 the three are held in memory and
        # a line naming one is ignored, so what is held is the opposite: the
        # file is found and named, and every switch is still off.
        def switches_said(text):
            with open(settings, "w") as fh:
                fh.write(text)
            reply = call(handle, "info")
            return (reply.get("settingsFile"), reply.get("settingsFileFound"), held(reply))

        on = switches_said("write.enabled = true\nadmin.enabled = on\npublish.enabled = yes\n")
        if on == (settings, True, off):
            print("  PASS  Changes, Admin and Publish written ON into the file while the bridge "
                  "runs: the next info names the file and says all three still off (D-166)")
        else:
            failures.append("settings: a file turning the switches on moved info: %r" % (on,))

        # Asking is still not claiming: three infos later nobody holds it.
        lease = call(handle, "info")
        if lease.get("inUse") is False:
            print("  PASS  and asking claimed nothing - the Revit is still free")
        else:
            failures.append("ask to keep: info left the lease held: %r" % lease)
    except Exception as exc:
        failures.append("ask to keep: %s: %s" % (type(exc).__name__, exc))
    finally:
        if handle:
            try:
                handle.close()
            except OSError:
                pass
        if proc is not None:
            _end(proc, failures)
        shutil.rmtree(home, ignore_errors=True)


def main():
    if not os.path.exists(host_binary()):
        # EXIT 3, NOT 1, AND THE DIFFERENCE IS THE WHOLE OF FRAGMENT-ISSUES
        # ROW 162. A missing host binary is a build step nobody took, not a
        # claim about the code - and while this path returned 1,
        # tools/check-gaps.py had to silence the suite BY NAME to stop the
        # sweep reporting a FAIL for it. A silenced suite prints nothing at
        # all, so "every test passes" quietly meant one fewer than there are.
        # Saying "could not run" out loud is what lets the sweep name it.
        print("COULD NOT RUN - %s not found." % host_binary())
        print("      Build it first: %s" % BUILD_HINT)
        print("      This is exit 3, which is NOT a pass: nothing was checked.")
        return COULD_NOT_RUN

    if WINDOWS:
        print("Starting the bridge host (no Revit)...")
    else:
        print("Starting the bridge host (no Revit, no Windows)...")
        print("  NOTE  this proves the protocol and the lease, NOT the Windows")
        print("        named pipe itself. A4 still means the Windows run.")
    proc = subprocess.Popen(
        host_command(REVIT_VERSION, HOST_LIFETIME_S), env=host_env(),
        stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
        universal_newlines=True, bufsize=1)

    failures = []
    handle = None
    try:
        # Read the pipe name from the host itself rather than from the
        # discovery file - this test is about the transport, not discovery.
        pipe_name = None
        # Keep what the host actually said. Without this the failure below
        # reports the SYMPTOM - no pipe name - for every possible cause, and
        # the commonest cause on a fresh machine is not a bridge fault at all
        # (see the runtime note under the failure).
        said = []
        deadline = time.time() + 20
        while time.time() < deadline:
            line = proc.stdout.readline()
            if not line:
                break
            if len(said) < 40:          # enough to diagnose, not a transcript
                said.append(line.rstrip())
            m = re.search(r"Pipe\s+(heron\.\S+)", line)
            if m:
                pipe_name = m.group(1)
            t = re.search(r"Token\s+(\S+)", line)
            if t:
                globals()["TOKEN"] = t.group(1)
            if _announced(proc, line) and pipe_name and TOKEN:
                break
        if not pipe_name:
            print("FAIL  host never reported a pipe name")
            # The host is built for net8.0 on purpose. A machine carrying only
            # the .NET 10 SDK - which is exactly what docs/30 tells you to
            # install, because it is the one that compiles all eight releases -
            # has no 8.0 runtime, so the host cannot start at all. That is the
            # environment, not the bridge, and saying so here saves the reader
            # debugging a transport that never ran.
            blob = "\n".join(said)
            if "must install or update .NET" in blob or "Microsoft.NETCore.App" in blob:
                print("      The host could not START: no .NET 8 runtime on this machine.")
                print("      It compiled fine - nothing here is evidence about the bridge.")
                print("      Either:  apt-get install -y dotnet-runtime-8.0")
                print("      or:      DOTNET_ROLL_FORWARD=Major python tests/test_bridge_roundtrip.py")
            elif said:
                print("      The host said, before giving up:")
                for said_line in said[:8]:
                    print("        | %s" % said_line)
            else:
                print("      The host said nothing at all.")
            return 1
        print("  pipe: %s" % pipe_name)
        host = HostLines(proc.stdout)         # from here on the host's lines are read for us

        handle = connect(pipe_name)
        print("  connected")

        # --- ping ---
        started = time.time()
        reply = call(handle, "ping")
        elapsed_ms = (time.time() - started) * 1000.0
        if reply.get("ok") and reply.get("pong") is True:
            print("  PASS  ping -> pong  (%.1f ms)" % elapsed_ms)
        else:
            failures.append("ping returned %r" % reply)

        # --- info ---
        reply = call(handle, "info")
        if reply.get("ok") and str(reply.get("revitVersion")) == REVIT_VERSION:
            print("  PASS  info -> Revit %s, protocol %s"
                  % (reply.get("revitVersion"), reply.get("protocolVersion")))
        else:
            failures.append("info returned %r" % reply)

        # A FREE LEASE, OBSERVED WHILE IT IS STILL FREE.
        #
        # This has to happen here and nowhere later. ping and info are the only
        # exempt operations, so this is the last moment in the file at which
        # nothing has claimed the Revit - the very next check sends an unknown
        # op, and BridgeServer claims the lease for anything that is not ping
        # or info, an unknown op included.
        #
        # It used to sit further down, in the lease section, where it read
        # nicely and was false: chat A had already taken the lease by then and
        # info correctly said so. Nothing was wrong with the bridge. The check
        # was simply asserted from reading rather than from running, and this
        # file could not run on the machine it was written on.
        if reply.get("inUse") is False and reply.get("mine") is False:
            print("  PASS  nothing has claimed it yet")
        else:
            failures.append("info said inUse=%r mine=%r before anyone claimed it"
                            % (reply.get("inUse"), reply.get("mine")))

        # --- unknown op must fail cleanly, not crash the bridge ---
        reply = call(handle, "no_such_operation")
        if reply.get("ok") is False and reply.get("error") == "unknown_op":
            print("  PASS  unknown op -> clean refusal, connection still open")
        else:
            failures.append("unknown op returned %r" % reply)

        # --- the bridge survives that and still answers ---
        reply = call(handle, "ping")
        if reply.get("ok"):
            print("  PASS  still responsive after a bad request")
        else:
            failures.append("bridge stopped responding after a bad request")

        # --- the request parser reads keys, it does not search for them ---
        # Every one of these would have fooled the substring search this
        # replaced, and every one becomes reachable at Step 2, when a
        # request starts carrying arguments.
        parser_cases = [
            ('{"args": {"op": "no_such_operation"}, "op": "ping"}',
             "a nested op is not the real op"),
            ('{"note": "the op is ping", "op": "ping"}',
             "a key name inside a value is not a key"),
            ('{"op": "ping", "trailing": "no_such_operation"}',
             "a later value is not mistaken for the op"),
            ('{ "op" : "ping" }',
             "whitespace around the key and the colon"),
            ('{"path": "C:\\\\Temp\\\\a b.rvt", "op": "ping"}',
             "escaped backslashes in an earlier value"),
            ('{"depth": {"a": {"b": [1, 2, {"op": "no_such_operation"}]}}, "op": "ping"}',
             "an op buried inside nested arrays and objects"),
        ]
        for raw, why in parser_cases:
            # Token appended LAST on purpose: the parser has to walk the whole
            # object, nested structures included, before it even authenticates.
            reply = send_raw(handle, raw[:-1] + ', "token": "%s"}' % TOKEN)
            if reply.get("ok") and reply.get("pong") is True:
                print("  PASS  parser: %s" % why)
            else:
                failures.append("parser case (%s) on %s returned %r" % (why, raw, reply))

        # --- malformed input is refused, and the bridge stays up ---
        reply = send_raw(handle, '{"op": ')
        if reply.get("ok") is False:
            print("  PASS  malformed JSON -> clean refusal")
        else:
            failures.append("malformed JSON returned %r" % reply)

        if not call(handle, "ping").get("ok"):
            failures.append("bridge stopped responding after malformed JSON")

        # --- a line that never ends is refused, and the connection goes ---
        #
        # FRAGMENT-ISSUES section 5b, row 22. ReadLineAsync accumulates until
        # it meets a newline, however far away that is, and it runs BEFORE the
        # token is checked because the token is inside the line. The ceiling
        # is what stops a client that forgot its trailing newline becoming
        # unbounded growth inside Revit's process. This sends more than the
        # ceiling with NO newline at all - the shape the protocol forbids.
        #
        # ITS OWN CONNECTION, because the refusal costs the connection: the
        # rest of that line is still unread, and resynchronising on a newline
        # the client has already shown it may never send is not recovery.
        flood = connect(pipe_name)
        try:
            flood.write(b'{"op": "ping", "junk": "' + b"x" * (1024 * 1024 + 64))
            flood.flush()
            line = b""
            while not line.endswith(b"\n"):
                chunk = flood.read(1)
                if not chunk:
                    break
                line += chunk
            reply = json.loads(line.decode("utf-8").strip()) if line else {}
            if reply.get("error") == "request_too_long":
                print("  PASS  a line past the ceiling -> refused, not accumulated")
            else:
                failures.append("an unbounded line returned %r" % reply)
        finally:
            try:
                flood.close()
            except (IOError, OSError):
                pass

        # AND THE SESSION RECONNECTS, which is also the recovery this refusal
        # relies on. Opening the flood connection displaced the first one -
        # newest connection wins, proved further down - so the check that the
        # bridge is still serving has to be made on a fresh connection, not
        # on a handle the flood already took the pipe from.
        #
        # THIS RECONNECT IS WHERE ROW 5b-2293 WAS SEEN, about one run in five
        # on a loaded Linux runner: Connection reset by peer, or Broken pipe,
        # on the first request. The bridge, not this file - it could hold no
        # listening instance for a moment after the flood's connection ended,
        # and off Windows that cut off a client already connected. Fixed in
        # BridgeServer.ListenLoopAsync; nothing here was loosened for it.
        try:
            handle.close()
        except (IOError, OSError):
            pass
        handle = connect(pipe_name)
        if not call(handle, "ping").get("ok"):
            failures.append("bridge stopped responding after an over-long line")
        else:
            print("  PASS  and the bridge is still serving the next connection")

        # --- a wrong token is refused before anything else ---
        reply = send_raw(handle, '{"op": "ping", "token": "not-the-token"}')
        if reply.get("ok") is False and reply.get("error") == "unauthorized":
            print("  PASS  wrong token -> refused")
        else:
            failures.append("wrong token returned %r" % reply)

        reply = send_raw(handle, '{"op": "ping"}')
        if reply.get("ok") is False and reply.get("error") == "unauthorized":
            print("  PASS  no token -> refused")
        else:
            failures.append("missing token returned %r" % reply)

        # ------------------------------------------------------------------
        # THE LEASE (Step 6, D-22). One Revit is one door.
        #
        # All of this runs on Windows with NO REVIT, because the lease lives in
        # the Kernel and knows nothing about models. That matters: it moves
        # verifying the lease out of "needs Revit" and into "needs Windows",
        # which is a much shorter wait.
        # ------------------------------------------------------------------
        print("The lease:")

        # ping and info are EXEMPT. Asking who holds a Revit must never be the
        # act of claiming it, or an honest (free)/(in use) list is impossible.
        reply = call(handle, "ping", client=None)
        if reply.get("ok") and reply.get("pong") is True:
            print("  PASS  ping needs no lease - looking is not claiming")
        else:
            failures.append("anonymous ping returned %r" % reply)

        reply = call(handle, "info", client=None)
        if reply.get("ok") and "inUse" in reply:
            print("  PASS  info needs no lease, and reports who holds it")
        else:
            failures.append("anonymous info returned %r" % reply)

        # By now chat A holds it - the unknown-op probe further up claimed it,
        # because claiming is what the bridge does for every operation that is
        # not exempt. So the honest check here is not that the lease is free,
        # it is that an ANONYMOUS caller is told the truth about it: taken, and
        # not yours. A stranger has to be able to see that without claiming it,
        # or the picker's (in use) column cannot exist.
        if reply.get("inUse") is True and reply.get("mine") is False:
            print("  PASS  a stranger is told it is taken, and that it is not theirs")
        else:
            failures.append("anonymous info said inUse=%r mine=%r while chat A held it"
                            % (reply.get("inUse"), reply.get("mine")))

        # An anonymous request for real work is refused: without an identity
        # that survives reconnection there is no way to tell "the same chat
        # coming back" from "a second chat arriving".
        reply = call(handle, "no_such_operation", client=None)
        if reply.get("ok") is False and reply.get("error") == "session_in_use":
            print("  PASS  anonymous work -> refused, cannot be told apart from a second chat")
        else:
            failures.append("anonymous non-exempt op returned %r" % reply)

        # Chat A claims it by doing anything.
        reply = call(handle, "no_such_operation", client=CLIENT)
        if reply.get("ok") is False and reply.get("error") == "unknown_op":
            print("  PASS  chat A claims the lease and gets a real answer")
        else:
            failures.append("first client's request returned %r" % reply)

        reply = call(handle, "info", client=CLIENT)
        if reply.get("inUse") is True and reply.get("mine") is True:
            print("  PASS  info now reports it held, and held by THIS chat")
        else:
            failures.append("info after claiming returned %r" % reply)

        # Chat B is refused rather than taking it over mid-job.
        reply = call(handle, "no_such_operation", client=OTHER_CLIENT)
        if reply.get("ok") is False and reply.get("error") == "session_in_use":
            print("  PASS  chat B refused - not allowed to take it over")
        else:
            failures.append("second client's request returned %r" % reply)

        if "another chat" in (reply.get("message") or ""):
            print("  PASS  and the refusal says what is happening, in words")
        else:
            failures.append("refusal message was %r" % reply.get("message"))

        # ISSUE #2182: and which chat, and for how long - never its id.
        if ("That chat took it" in (reply.get("message") or "")
                and isinstance(reply.get("leaseHeldSeconds"), int)
                and isinstance(reply.get("leaseQuietSeconds"), int)
                and 0 < reply.get("leaseSecondsRemaining", 0) <= 300
                and reply.get("leaseWaitingForModeller") is False
                and CLIENT not in json.dumps(reply)):
            print("  PASS  with when that chat took it, when it last used it and what is left - not its id")
        else:
            failures.append("the refusal does not tell which chat holds it: %r" % reply)

        # But chat B can still LOOK, and is told it is not theirs.
        reply = call(handle, "info", client=OTHER_CLIENT)
        if reply.get("inUse") is True and reply.get("mine") is False:
            print("  PASS  chat B can see it is taken, and that it is not theirs")
        else:
            failures.append("info for the second client returned %r" % reply)

        # --- AND WHO HOLDS THE MODEL IN FRONT (row 5b-1645, D-141) ---
        # The lease is per person, so it cannot say another of the owner's
        # chats holds the model; `info` says that too now, from the add-in's
        # hold - looked at, never claimed. This host stands in for the add-in:
        # the model in front is held by "holding-chat".
        held = call(handle, "info", client=OTHER_CLIENT, conversation="holding-chat")
        other = call(handle, "info", client=OTHER_CLIENT, conversation="another-chat")
        if (held.get("activeModelHeld") is True and held.get("activeModelMine") is True
                and held.get("activeModelHoldSecondsRemaining") == 90):
            print("  PASS  info says the model in front is held, by THIS chat, and for how long")
        else:
            failures.append("info for the holding chat returned %r" % held)
        if other.get("activeModelHeld") is True and other.get("activeModelMine") is False:
            print("  PASS  and to another chat, held - and not theirs")
        else:
            failures.append("info for another chat returned %r" % other)

        # Chat A still works. It never lost its hold.
        reply = call(handle, "ping", client=CLIENT)
        if reply.get("ok"):
            print("  PASS  chat A was never cut off")
        else:
            failures.append("first client stopped working: %r" % reply)

        the_model_a_request_names(handle, failures)

        # --- A CALL THE MODEL HOLD REFUSES GIVES BACK A LEASE IT ONLY JUST TOOK ---
        # Row 5b-1662: the lease is claimed when a request arrives and the model
        # hold (D-141) is asked after it, so a chat call refused "Model ... is in
        # use by another chat. Nothing was sent to the model" still left the
        # Revit leased to that chat for five minutes - and the conversation that
        # held the model was locked out of the Revit by a call that never ran.
        # test_model_in_use is this host's stand-in for that refusal.
        call(handle, "release", client=CLIENT)
        reply = call(handle, "test_model_in_use", client=OTHER_CLIENT)
        if reply.get("ok") is False and reply.get("error") == "model_in_use":
            print("  PASS  the host's model hold refuses chat B, as the add-in's does")
        else:
            failures.append("test_model_in_use returned %r" % reply)
        reply = call(handle, "info", client=CLIENT)
        if reply.get("inUse") is False:
            print("  PASS  and the lease chat B took for that call is given back")
        else:
            failures.append("a call the model hold refused kept the lease: inUse=%r mine=%r"
                            % (reply.get("inUse"), reply.get("mine")))
        reply = call(handle, "no_such_operation", client=CLIENT)
        if reply.get("ok") is False and reply.get("error") == "unknown_op":
            print("  PASS  so chat A gets the Revit at once, not five minutes later")
        else:
            failures.append("chat A after chat B's refused call returned %r" % reply)
        # A lease the caller ALREADY held is its own, and a refusal does not take it.
        call(handle, "test_model_in_use", client=CLIENT)
        reply = call(handle, "no_such_operation", client=OTHER_CLIENT)
        if reply.get("ok") is False and reply.get("error") == "session_in_use":
            print("  PASS  a lease held before the refused call is kept")
        else:
            failures.append("a renewed lease was dropped by a model-hold refusal: %r" % reply)

        # An unauthenticated caller must not even learn which operations exist.
        reply = send_raw(handle, '{"op": "no_such_operation", "token": "wrong"}')
        if reply.get("error") == "unauthorized":
            print("  PASS  unknown op with a bad token -> unauthorized, not unknown_op")
        else:
            failures.append("bad token leaked the op verdict: %r" % reply)

        # --- a SECOND connection takes the session: newest wins ---
        second = connect(pipe_name, timeout=3.0)
        try:
            if call(second, "ping").get("ok"):
                print("  PASS  second connection served immediately")
            else:
                failures.append("second connection was not served")

            # The first connection should now be gone - dropped, not queued.
            try:
                stale = call(handle, "ping")
                failures.append("the older connection still answered: %r" % stale)
            except Exception:
                print("  PASS  the older connection was dropped, not left waiting")

            # And a third preempts the second just as fast.
            third = connect(pipe_name, timeout=3.0)
            try:
                if call(third, "ping").get("ok"):
                    print("  PASS  a third connection preempts just as fast")
                else:
                    failures.append("third connection was not served")
            finally:
                third.close()
        finally:
            second.close()

        # --- BUT NEVER IN THE MIDDLE OF AN ANSWER (FRAGMENT-ISSUES 5b-458) ---
        # A newer connection used to dispose the older pipe while Revit was
        # still running its request: the work went on, the answer had nowhere
        # to go, and on 2026-10-13 a chat was told "the answer was lost" about
        # curtain walls that were standing in the model. test_wait is the
        # host's stand-in for that work.
        owed = connect(pipe_name, timeout=3.0)
        try:
            mark = host.mark()
            owed.write((json.dumps({"op": "test_wait", "ms": "1500", "token": TOKEN,
                                    "client": CLIENT}) + "\n").encode("utf-8"))
            # The stand-in Revit is working once the host says so - row 5b-2293.
            if not host.wait_for("test_wait: working", mark):
                failures.append("the host never said it had started the request it owes")
            newer = connect(pipe_name, timeout=3.0)
            try:
                if call(newer, "ping").get("ok"):
                    print("  PASS  a newer connection is served while an answer is owed")
                else:
                    failures.append("the newer connection was not served")
            finally:
                newer.close()
            line = b""
            while not line.endswith(b"\n"):
                chunk = owed.read(1)
                if not chunk:
                    break
                line += chunk
            answer = json.loads(line.decode("utf-8").strip()) if line.strip() else None
            if answer and answer.get("ok") and answer.get("waitedMs") == 1500:
                print("  PASS  the displaced connection still gets the answer it was owed")
            else:
                failures.append("the answer owed to the displaced connection was lost: %r"
                                % (answer if answer is not None else "end of stream"))
            # And then it goes, exactly as an idle displaced one does.
            try:
                stale = call(owed, "ping")
                failures.append("the displaced connection kept serving after its answer: %r"
                                % stale)
            except Exception:
                print("  PASS  and only then is it dropped")
        finally:
            owed.close()

        lease_held_while_waiting(pipe_name, host, failures)
        too_large_is_refused(pipe_name, failures)

    except Exception as exc:
        # WHERE, NOT ONLY WHAT: "Connection reset by peer" alone named none of
        # the forty checks, and the cause was looked for in the wrong one.
        import traceback
        where = [step for step in traceback.extract_tb(exc.__traceback__)
                 if os.path.basename(step[0]) == os.path.basename(__file__)]
        failures.append("%s: %s (at line %s)" % (
            type(exc).__name__, exc, ", ".join(str(step[1]) for step in where) or "not known"))
    finally:
        if handle:
            try:
                handle.close()
            except OSError:
                pass
        _end(proc, failures)

    # --- the ribbon toggle: connect, disconnect, connect again ---
    # Stop() clears the listener threads and removes the discovery file, so
    # the second Start() has to rebuild both. That is what the button does on
    # every second press, and nothing else here covers it.
    print()
    print("Toggling the bridge off and on (no Revit)...")
    cycled = subprocess.Popen(
        host_command(REVIT_VERSION, HOST_LIFETIME_S, "cycle"), env=host_env(),
        stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
        universal_newlines=True, bufsize=1)
    handle2 = None
    try:
        pipe2, token2, seen = None, None, []
        deadline = time.time() + 25
        while time.time() < deadline:
            line = cycled.stdout.readline()
            if not line:
                break
            if line.strip().startswith("cycle:"):
                seen.append(line.strip())
                print("  " + line.strip())
            m = re.search(r"Pipe\s+(heron\.\S+)", line)
            if m:
                pipe2 = m.group(1)
            t = re.search(r"Token\s+(\S+)", line)
            if t:
                token2 = t.group(1)
            if _announced(cycled, line) and pipe2 and token2:
                break
    
        if len(seen) != 3:
            failures.append("toggle cycle did not report all three states: %r" % seen)
        else:
            if "running=True" not in seen[0] or "announced=True" not in seen[0]:
                failures.append("after connect, expected running and announced: %s" % seen[0])
            if "running=False" not in seen[1] or "announced=False" not in seen[1]:
                failures.append("after disconnect, expected stopped and unannounced: %s" % seen[1])
            if "running=True" not in seen[2] or "announced=True" not in seen[2]:
                failures.append("after reconnect, expected running and announced: %s" % seen[2])
            else:
                print("  PASS  disconnect stops it and withdraws the announcement")
    
        if not pipe2:
            failures.append("cycled host never reported a pipe name")
        else:
            globals()["TOKEN"] = token2   # this host minted its own
            handle2 = connect(pipe2, timeout=10.0)
            if call(handle2, "ping").get("ok"):
                print("  PASS  answers again after being toggled off and back on")
            else:
                failures.append("no reply after the toggle cycle")
    except Exception as exc:
        failures.append("toggle cycle: %s: %s" % (type(exc).__name__, exc))
    finally:
        if handle2:
            try:
                handle2.close()
            except OSError:
                pass
        _end(cycled, failures)

    a_long_job_never_holds_the_door(failures)
    print()
    ask_to_keep_said(failures)

    print()
    if failures:
        print("FAILED")
        for f in failures:
            print("  - %s" % f)
        return 1

    print("Step 1 PASSED - the bridge works, without Revit.")
    return 0


if __name__ == "__main__":
    try:
        code = main()
    finally:
        shutil.rmtree(SCRATCH, ignore_errors=True)
    sys.exit(code)
