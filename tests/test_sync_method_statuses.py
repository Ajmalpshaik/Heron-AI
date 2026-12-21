# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
tools/sync-method-statuses.py - the status word a method types, and its card.

    python tests/test_sync_method_statuses.py

WHAT IT PROVES
  1. Both ways of being wrong are found - PROVEN typed on a DRAFT card, DRAFT
     typed on a PROVEN one - in every form the methods write a status in, and
     only in the two parts a chat is served.
  2. --write changes the status word and not one other byte, CRLF included,
     and a second run finds nothing.
  3. A report changes no file and exits 0 whatever it finds: a (DRAFT) on a
     card since signed fails nothing (D-237 item 2).

It asserts nothing about how many statuses in brain/skills are behind their
card today: signing a card must never turn a test red.
"""

import contextlib
import importlib.util
import io
import os
import shutil
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FAILURES = []


def check(condition, what):
    print("  %-5s %s" % ("ok" if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def load_tool():
    path = os.path.join(ROOT, "tools", "sync-method-statuses.py")
    spec = importlib.util.spec_from_file_location("sync_method_statuses", path)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


CARDS = {"MAKE_PIPE": "PROVEN", "READ_PIPE": "DRAFT", "CUT_PIPE": "PROVEN"}

METHOD = u"""heron-status: DRAFT
# MAKE_PIPE (DRAFT) - a comment, which is history.
id: a-job
purpose: |
  1. First. -> MAKE_PIPE (DRAFT, Admin) then READ_PIPE (DRAFT, a read).
  2. Next. -> READ_PIPE
     (PROVEN), and MAKE_PIPE's `rows` (DRAFT).
  3. Both (MAKE_PIPE, CUT_PIPE, each DRAFT); one (MAKE_PIPE, DRAFT, Publish).
  4. -> CUT_PIPE (DRAFT since 2026-12-18, Group TI owed).
  5. -> GONE_PIPE (PROVEN).  A DRAFT capability runs as a PROVEN one does.

preconditions:
  - MAKE_PIPE (DRAFT) has run
needs:
  - MAKE_PIPE
note: >
  On the day it was written MAKE_PIPE (DRAFT) was not proved.
"""


def main():
    tool = load_tool()

    print("1. What is found")
    wrong = tool.compare(METHOD, CARDS)
    said = [(w["line"], w["names"], w["said"], w["now"]) for w in wrong]
    check(said == [
        (5, ["MAKE_PIPE"], "DRAFT", "PROVEN"),
        (7, ["READ_PIPE"], "PROVEN", "DRAFT"),
        (7, ["MAKE_PIPE"], "DRAFT", "PROVEN"),
        (8, ["MAKE_PIPE", "CUT_PIPE"], "DRAFT", "PROVEN"),
        (8, ["MAKE_PIPE"], "DRAFT", "PROVEN"),
        (9, ["CUT_PIPE"], "DRAFT", "PROVEN"),
        (10, ["GONE_PIPE"], "PROVEN", None),
        (13, ["MAKE_PIPE"], "DRAFT", "PROVEN")],
        "every form, both directions, purpose and preconditions only - %s"
        % said)
    check([w["line"] for w in wrong if not w["plain"]] == [9],
          "only the bracket that dates its status is sent to a person")

    print()
    print("2. What is written")
    fixed = tool.corrected(METHOD, wrong)
    check(len(tool.compare(fixed, CARDS)) == 1
          and "GONE_PIPE (PROVEN)" in fixed,
          "a second look finds only the capability no live card provides, and "
          "that is left as it was")
    check("MAKE_PIPE (PROVEN, Admin)" in fixed
          and "READ_PIPE\n     (DRAFT), and" in fixed
          and "CUT_PIPE (PROVEN since 2026-12-18, Group TI owed)" in fixed,
          "the rest of the bracket and the line breaks stay")
    check(fixed.replace("PROVEN", "DRAFT") == METHOD.replace("PROVEN", "DRAFT"),
          "nothing but status words differs")
    check("# MAKE_PIPE (DRAFT) - a comment" in fixed
          and "written MAKE_PIPE (DRAFT) was" in fixed,
          "a comment and the note keep what was true on their day")

    print()
    print("3. The command")
    room = tempfile.mkdtemp(prefix="heron-sync-")
    real = tool.card_statuses
    tool.card_statuses = lambda cards=None: dict(CARDS)
    try:
        path = os.path.join(room, "a-job.yaml")
        crlf = METHOD.replace("\n", "\r\n").encode("utf-8")
        with io.open(path, "wb") as handle:
            handle.write(crlf)

        def run(*argv):
            with contextlib.redirect_stdout(io.StringIO()) as out:
                code = tool.main(["--skills", room] + list(argv))
            with io.open(path, "rb") as handle:
                return code, out.getvalue(), handle.read()

        code, out, held = run()
        check(code == 0 and held == crlf and "nothing was changed" in out,
              "a report exits 0 with statuses behind their card, and changes "
              "no byte")
        code, out, held = run("--write")
        check(code == 0 and held == fixed.replace("\n", "\r\n").encode("utf-8"),
              "--write corrects the words and keeps CRLF")
        code, out, again = run("--write")
        check(code == 0 and again == held and "0 are behind" in out,
              "and a second --write has nothing to do")
        with io.open(path, "wb") as handle:
            handle.write(b"purpose: \xff\xfe")
        with contextlib.redirect_stdout(io.StringIO()):
            code = tool.main(["--skills", room])
        check(code == 2, "a method that cannot be read exits 2, never 0")
    finally:
        tool.card_statuses = real
        shutil.rmtree(room, ignore_errors=True)

    print()
    print("4. The real library is readable by it")
    statuses = tool.card_statuses()
    check(len(statuses) > 100
          and not set(statuses.values()).intersection(tool.RETIRED),
          "a status for each live card's capability, no retired card among them")

    print()
    if FAILURES:
        print("FAILED - %d check(s):" % len(FAILURES))
        for line in FAILURES:
            print("  %s" % line)
        return 1
    print("PASSED - the typed statuses can be put right from the cards, and "
          "nothing else moves.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
