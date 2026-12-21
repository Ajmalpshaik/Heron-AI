#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   6
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
`validate` must not wait for Enter when nobody is at a keyboard.

    python tests/test_prompt_no_keyboard.py

On 2026-12-21 a `validate fit-mep-joints` run given no negative leg reached
the "press Enter" prompt in a chat's shell, where standard input is an open
pipe that never sends a line. It waited 10+ minutes after Revit had already
answered, and was read as the fragment hanging in Revit. `_prompt` now raises
EOFError at once when standard input is not a terminal - the same exception
the caller already treats as "skipped, NOT ESTABLISHED".
"""

import io
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(os.path.dirname(HERE), "mcp", "client"))

import heron_bridge_client as CLIENT  # noqa: E402

FAILURES = []


def check(ok, what):
    print(("  ok    " if ok else "  FAIL  ") + what)
    if not ok:
        FAILURES.append(what)


class Pipe(io.StringIO):
    """An open pipe: not a terminal, and reading it would block for ever."""

    def isatty(self):
        return False

    def readline(self, *args):
        raise AssertionError("_prompt read a pipe nobody writes to")

    read = readline


class Terminal(io.StringIO):
    def isatty(self):
        return True


def raises_eof(stdin):
    saved = sys.stdin
    sys.stdin = stdin
    try:
        CLIENT._prompt()
    except EOFError:
        return True
    except AssertionError:
        return False
    finally:
        sys.stdin = saved
    return False


def main():
    out = io.StringIO()
    saved_out = sys.stdout
    sys.stdout = out
    try:
        pipe = raises_eof(Pipe())
        closed = raises_eof(None)
    finally:
        sys.stdout = saved_out
    check(pipe, "a pipe that is not a terminal: EOFError at once, nothing read")
    check(closed, "no standard input at all: EOFError")
    check("--negative-set" in out.getvalue(),
          "it says how to give the negative leg instead")

    saved = sys.stdin
    sys.stdin = Terminal("typed\n")
    try:
        got = CLIENT._prompt()
    finally:
        sys.stdin = saved
    check(got == "typed", "a real terminal is still read as before")

    print()
    if FAILURES:
        print("FAILED - %d check(s)" % len(FAILURES))
        return 1
    print("PASSED - validate's prompt never waits on a pipe nobody writes to.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
