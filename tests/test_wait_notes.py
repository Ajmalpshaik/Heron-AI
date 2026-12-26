#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   14
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The bridge client says the wait goes on - and never at the answer's cost.

    python tests/test_wait_notes.py

Runs without Revit, without the MCP SDK and on any system: the pipe is a
stand-in, and everything above it is the client's own Bridge.request and
_read_line.

WHAT IT HOLDS (docs/04 section 7.1). A caller that passes `on_wait` is called
every WAIT_NOTE_S while the answer is awaited, with the seconds waited, and
never once the answer or the deadline has come. A callback that raises is
dropped for the rest of that read, and the read still returns the answer. A
caller that passes none waits exactly as before. And nothing about the wait
goes down the pipe: one request is one line, as it was - a heartbeat would be
a protocol change, PROTOCOL_VERSION and all.

AND THE LIMIT ENDS THE WAIT (issue #2152), on a REAL Windows pipe whose far end
reads the request and never answers - a Revit that froze. A stand-in object
cannot show this one: what held the chat was Windows, where closing a pipe
another thread is reading waits for that read. Run in a child process with a
clock of its own, so a wait that never ends fails here instead of hanging the
suite. Off Windows that part is NOT RUN and says so; the rest runs.

The server's half - that a host which sent a progressToken is told, and one
that sent none is not - is tests/test_mcp_stdio.py's, over real stdio.
"""

import json
import os
import subprocess
import sys
import threading
import time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))
import heron_bridge_client as bridge                          # noqa: E402

FAILURES = []

# Short, so the suite takes about a second. The client reads the name when it
# waits, so setting it here is the same loop at another pace.
EVERY_S = 0.05
REPLY = {"ok": True, "document": "stand-in"}


def check(condition, what):
    print("  %-5s %s" % ("ok" if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


class Pipe(object):
    """A pipe whose Revit answers after `seconds`, or never when None."""

    def __init__(self, seconds):
        self.seconds = seconds
        self.sent = []
        self.answered_at = None
        self._closed = threading.Event()

    def write(self, data):
        self.sent.append(data)
        return len(data)

    def read(self, _size):
        if self.seconds is None:
            self._closed.wait(5)
            return b""
        time.sleep(self.seconds)
        self.answered_at = time.time()
        return (json.dumps(REPLY) + "\n").encode("utf-8")

    def close(self):
        self._closed.set()


class StandIn(bridge.Bridge):
    """The client's own Bridge, with only the pipe replaced."""

    def __init__(self, pipe):
        super(StandIn, self).__init__(
            {"pid": 4242, "pipeName": "heron-wait-notes", "revitVersion": "2024",
             "protocolVersion": bridge.PROTOCOL_VERSION, "token": "stand-in"}, None)
        self.pipe = pipe

    def _connect(self, timeout):
        return self.pipe


# What a frozen Revit is made of: a real pipe, served by this same child, that
# takes the request (or does not even do that) and lets go long after the
# limit. Nothing of Revit's is opened: the name is the child's own.
LIMIT_S = 1.5
LETS_GO_S = 20.0
FROZEN = r"""
import json, os, sys, threading, time, _winapi
sys.path.insert(0, sys.argv[1])
import heron_bridge_client as bridge
takes, idempotent, limit, lets_go = (sys.argv[2] == "takes", sys.argv[3] == "read",
                                     float(sys.argv[4]), float(sys.argv[5]))
name = "heron-frozen-stand-in-%d" % os.getpid()
taken = []
def serve():
    while True:
        end = _winapi.CreateNamedPipe("\\\\.\\pipe\\" + name, 3, 0, 255, 4096, 4096, 0, 0)
        ready.set()
        try:
            _winapi.ConnectNamedPipe(end, False)
        except OSError:
            pass
        threading.Thread(target=hold, args=(end,), daemon=True).start()
def hold(end):
    if takes:
        got = b""
        while not got.endswith(b"\n"):
            got += _winapi.ReadFile(end, 65536)[0]
        taken.append(len(got))
    time.sleep(lets_go)
    _winapi.CloseHandle(end)
ready = threading.Event()
threading.Thread(target=serve, daemon=True).start()
ready.wait(5)
session = bridge.Bridge({"pid": None, "pipeName": name, "token": "stand-in"}, None)
started = time.time()
reply = session.request("run_fragment", timeout=5.0, response_timeout=limit,
                        op_args={"source": "x" * 40000}, idempotent=idempotent)
print(json.dumps({"took": time.time() - started, "reply": reply, "sent": len(taken)}))
"""


def frozen(takes, kind):
    """What one request to a frozen Revit came to, or None when the child had
    to be stopped: {"took", "reply", "sent"} and how long the child lived."""
    began = time.time()
    try:
        done = subprocess.run(
            [sys.executable, "-c", FROZEN, os.path.join(ROOT, "mcp", "client"),
             "takes" if takes else "does-not-take", kind, str(LIMIT_S), str(LETS_GO_S)],
            stdout=subprocess.PIPE, stderr=subprocess.PIPE, timeout=4 * LETS_GO_S)
    except subprocess.TimeoutExpired:
        return None, time.time() - began
    try:
        return json.loads(done.stdout.decode("utf-8")), time.time() - began
    except ValueError:
        print(done.stderr.decode("utf-8", "replace")[-600:])
        return None, time.time() - began


def a_frozen_revit():
    print()
    print("  a Revit that froze - a real pipe, and the limit ends the wait (issue #2152)")
    if os.name != "nt":
        print("  NOT RUN off Windows: it is Windows that makes the close wait for the read")
        return
    # Half the time the pipe is held is far above any slow PC and far below
    # the wait the fault made.
    soon = LETS_GO_S / 2
    for takes, kind, what in ((True, "change", "a change Revit took and never answered"),
                              (True, "read", "a read Revit took and never answered"),
                              (False, "change", "a request Revit never even took")):
        got, lived = frozen(takes, kind)
        took = got["took"] if got else lived
        reply = (got or {}).get("reply") or {}
        said = reply.get("message") or ""
        check(got is not None and LIMIT_S * 0.9 <= took < soon,
              "%s: it came back at its limit of %.1f s, not when Revit let go at %d (%.1f s)"
              % (what, LIMIT_S, LETS_GO_S, took))
        check(reply.get("error") == ("unknown_outcome" if kind == "change" else "answer_lost"),
              "as %s" % reply.get("error"))
        check("has not answered in 2 seconds" in said and "Look at Revit" in said
              and "pipe" not in said.lower(),
              "saying Revit has not answered, and to look at Revit: %s" % said[:110])
        if kind == "change":
            check("Check the model before trying again" in said,
                  "and to check the model before trying a change again")
        if takes:
            check((got or {}).get("sent") == 1, "sent once, never again: %s" % (got or {}).get("sent"))


class Drops(Pipe):
    """Takes the request, and lets the connection go after `seconds`."""

    def read(self, _size):
        time.sleep(self.seconds)
        return b""


def heard():
    calls = []

    def on_wait(waited):
        calls.append((time.time(), waited))
    return calls, on_wait


def main():
    print("The bridge client, waiting on a Revit that takes its time")
    interval = getattr(bridge, "WAIT_NOTE_S", None)
    check(interval is not None,
          "the client has an interval for saying the wait goes on (WAIT_NOTE_S = %s)" % interval)
    takes = getattr(bridge.Bridge.request, "__code__", None)
    check(takes is not None and "on_wait" in takes.co_varnames[:takes.co_argcount],
          "Bridge.request takes on_wait")
    if FAILURES:
        # Asked before it is called (heron-ship 2a): an old client would raise
        # TypeError below, and one traceback would replace every check.
        print()
        print("FAILED - %d check(s), and the rest cannot be asked of this client." % len(FAILURES))
        return 1
    bridge.WAIT_NOTE_S = EVERY_S

    print()
    print("  a caller that asked to be told")
    pipe = Pipe(12 * EVERY_S)
    calls, on_wait = heard()
    reply = StandIn(pipe).request("run_fragment_read", response_timeout=5.0, on_wait=on_wait)
    check(reply == REPLY, "the answer arrives, unchanged: %s" % reply)
    least = 12 // 2
    check(least <= len(calls) <= 12,
          "it is told every WAIT_NOTE_S while it waits: %d calls in 12 intervals" % len(calls))
    waited = [w for _, w in calls]
    check(bool(waited) and all(b > a for a, b in zip(waited, waited[1:])),
          "with the seconds waited, rising: %s" % ["%.2f" % w for w in waited])
    check(bool(calls) and pipe.answered_at is not None
          and all(at <= pipe.answered_at + EVERY_S for at, _ in calls),
          "and never after the answer")
    check(len(pipe.sent) == 1 and pipe.sent[0].count(b"\n") == 1,
          "one request is one line down the pipe, as before - the wait sends nothing")
    sent = json.loads(pipe.sent[0].decode("utf-8")) if pipe.sent else {}
    check(not any("wait" in key.lower() for key in sent),
          "and the request carries nothing about it: %s" % sorted(sent))

    print()
    print("  a callback that fails")
    pipe = Pipe(8 * EVERY_S)
    tries = []

    def broken(waited):
        tries.append(waited)
        raise RuntimeError("the host went away")
    reply = StandIn(pipe).request("run_fragment_read", response_timeout=5.0, on_wait=broken)
    check(reply == REPLY, "costs the read nothing: the answer still arrives")
    check(len(tries) == 1, "and is dropped after its first fault, not called again: %d call(s)"
          % len(tries))

    print()
    print("  a caller that did not ask")
    pipe = Pipe(4 * EVERY_S)
    reply = StandIn(pipe).request("run_fragment_read", response_timeout=5.0)
    check(reply == REPLY, "waits exactly as before, and gets the answer")

    print()
    print("  a Revit that never answers")
    pipe = Pipe(None)
    calls, on_wait = heard()
    deadline = 10 * EVERY_S
    started = time.time()
    # idempotent=False: one attempt, so the deadline is one read's.
    reply = StandIn(pipe).request("run_fragment_write", response_timeout=deadline,
                                  idempotent=False, on_wait=on_wait)
    took = time.time() - started
    check(isinstance(reply, dict) and reply.get("error") == "unknown_outcome",
          "the deadline still decides, and a lost write is still unknown_outcome: %s"
          % (reply or {}).get("error"))
    check(took < deadline + 1.0, "it gives up at the deadline, not later (%.2f s of %.2f)"
          % (took, deadline))
    check(all(at <= started + deadline + EVERY_S for at, _ in calls),
          "and is never told the wait goes on past the deadline (%d calls)" % len(calls))

    print()
    print("  a read that hits the limit")
    pipe = Pipe(None)
    started = time.time()
    reply = StandIn(pipe).request("run_fragment_read", response_timeout=deadline)
    took = time.time() - started
    check(len(pipe.sent) == 1 and took < deadline + 1.0,
          "is not sent again to wait the whole limit twice more: sent %d time(s), %.2f s of %.2f"
          % (len(pipe.sent), took, deadline))
    check(isinstance(reply, dict) and reply.get("error") == "answer_lost",
          "and is still answer_lost, which may be asked again: %s" % (reply or {}).get("error"))

    print()
    print("  what a request that does more than read is told (review of PR #2236)")
    for op, says in (("run_fragment_read", "It only reads"),
                     ("isolate_temporary", "what a view shows for now"),
                     ("hide_temporary", "what a view shows for now"),
                     ("reset_temporary", "what a view shows for now"),
                     ("select_by_category", "what is selected in Revit"),
                     ("release_models", "frees models this chat was holding"),
                     ("release", "this chat's hold on that Revit"),
                     ("stop_session", "stops Heron in that Revit"),
                     ("run_fragment_show", "may have changed what Revit has on screen")):
        pipe = Pipe(None)
        reply = StandIn(pipe).request(op, response_timeout=2 * EVERY_S) or {}
        late = reply.get("message") or ""
        lost = Drops(0.0)
        gone = (StandIn(lost).request(op, response_timeout=5.0) or {}).get("message") or ""
        for how, said in (("no answer in time", late), ("the answer lost", gone)):
            check(says in said and "asked again" in said
                  and ("only reads" in said) is (op == "run_fragment_read"),
                  "%s, %s: it is told what it does - %r" % (op, how, said[-150:]))
        check(reply.get("error") == "answer_lost" and len(pipe.sent) == 1
              and len(lost.sent) == bridge.RETRY_ATTEMPTS,
              "and its code and what is sent again are as they were")

    print()
    print("  a read whose connection drops late")

    limit = 1.0
    pipe = Drops(0.7)
    started = time.time()
    reply = StandIn(pipe).request("run_fragment_read", response_timeout=limit)
    took = time.time() - started
    check(len(pipe.sent) == 2 and took < limit + 0.3,
          "is sent again for what is left of the limit, not for a new one: sent %d time(s), "
          "%.2f s of %.2f" % (len(pipe.sent), took, limit))
    check(isinstance(reply, dict) and reply.get("error") == "answer_lost",
          "and is answer_lost: %s" % (reply or {}).get("error"))
    pipe = Drops(0.0)
    reply = StandIn(pipe).request("run_fragment_read", response_timeout=5.0)
    check(len(pipe.sent) == bridge.RETRY_ATTEMPTS,
          "one that drops at once is still tried %d times: %d"
          % (bridge.RETRY_ATTEMPTS, len(pipe.sent)))
    pipe = Drops(0.0)
    reply = StandIn(pipe).request("run_fragment_write", response_timeout=5.0, idempotent=False)
    check(len(pipe.sent) == 1 and (reply or {}).get("error") == "unknown_outcome",
          "and a change that drops is never sent again: sent %d time(s), %s"
          % (len(pipe.sent), (reply or {}).get("error")))

    a_frozen_revit()

    print()
    if FAILURES:
        print("FAILED - %d check(s):" % len(FAILURES))
        for line in FAILURES:
            print("  %s" % line)
        return 1
    print("PASSED - the client says the wait goes on, never past the answer or")
    print("the deadline, never at the answer's cost, and sends Revit nothing more.")
    print("That a HOST is told is tests/test_mcp_stdio.py's; that Claude Code shows")
    print("it is NEEDS-CHECKING EJ1.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
