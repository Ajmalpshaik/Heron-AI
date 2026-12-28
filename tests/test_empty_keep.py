#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   7
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A keep that changed nothing leaves nothing in Revit's undo list (D-160).

    python tests/test_empty_keep.py

WHY THIS EXISTS
---------------
A change asked to KEEP that Revit counted no element added, changed or
deleted in was assimilated anyway - an empty "Heron: <name>" entry in the
modeller's undo list. Row 117 named the hazard: told to press Ctrl+Z for a
change that did nothing, a modeller undoes whatever they did BEFORE it. The
add-in now rolls such a keep back and says so.

TWO HALVES
----------
  THE WIRING    RevitFragment.Run turns the keep into a rollback only when
                Revit's report was WITNESSED, counted ZERO (setup steps
                included) and the job is not a publish - before Assimilate;
                the verdict has its own kind and sentence. Read as TEXT, with
                comments and strings removed, as test_change_report does.
  THE SERVER    the new kind is ROLLED BACK in the activity list and in the
                run record's words, and the outcome line says there was nothing
                to keep (row 5b-2833) - run here on the real modules.

Whether Revit raises the events where a real empty run needs them is the
PC's, NEEDS-CHECKING Group NW.

MEASURED AGAINST THE CODE AS IT STOOD: every check below fails, no traceback.
"""

import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))

import heron_tools as SERVER_TOOLS                               # noqa: E402
import test_failure_note as NOTE                                # noqa: E402

EXECUTOR = os.path.join(ROOT, "revit", "Heron.Revit.Addin", "RevitFragment.cs")
FAILURES = []


def check(condition, what):
    print("  %-5s %s" % ("ok" if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def wiring():
    raw = NOTE.read(EXECUTOR) or ""
    code = NOTE.code_only(raw)
    run = NOTE.body_of(code, "public static string Run(UIApplication app, string request, bool writing")
    print("1. a keep Revit counted nothing in is rolled back, not kept")
    rule = re.search(r"if\s*\(\s*apply\s*&&\s*!sendsOut\s*&&\s*described\s*!=\s*null\s*&&\s*"
                     r"described\.Witnessed\s*&&\s*described\.Total\s*==\s*0\s*\)\s*\{\s*"
                     r"apply\s*=\s*false;\s*keptNothing\s*=\s*true;", run)
    check(rule is not None,
          "only when asked to keep, not a publish, Revit's report WITNESSED and its total - setup "
          "steps included - ZERO")
    at = rule.start() if rule else -1
    keep = run.find("if (apply) keptNote = KeepAndWatch(")
    described = run.find("described = changed.Describe();")
    check(0 <= described < at < keep,
          "decided after the report is read and before Assimilate, so nothing empty is kept")
    check("answered == null && !keptNothing && rolledBack != null && rolledBack.Held" in run
          and "answered == null && !keptNothing ? HeronReadBack.DryRun" in run,
          "and it is not passed off as a dry run's read-back")
    # The argument after `described` is row 5b-1594's outsideTheGroup (2026-11-20).
    check(re.search(r"WithVerdict\([^;]*keptNothing,\s*described\s*(,\s*\w+\s*)*\)", run)
          is not None,
          "the verdict is told")
    verdict = NOTE.body_of(code, "string WithVerdict(")
    check(re.search(r"else\s+if\s*\(\s*held\s*&&\s*keptNothing\s*\)\s*\{\s*verdict\s*=\s*"
                    r"NothingChangedSentence\(name\);", verdict) is not None,
          "and has its own sentence when the rollback held - never the plain rollback's "
          "'send it again with apply'")
    sentence = raw[raw.find("string NothingChangedSentence("):raw.find("string WithVerdict(")]
    sentence = re.sub(r'"\s*\+\s*"', "", sentence)    # the string's pieces, joined
    check("NO new entry in Revit's undo list" in sentence
          and "Ctrl+Z would undo whatever was done before this" in sentence,
          "which says there is no undo entry, and what Ctrl+Z would do instead")
    check('kind = "unchanged";' in raw, "under its own kind, 'unchanged'")

    # ROW 5b-2152: OPEN_VIEW (noTransactionOpen) kept on Revit 2020 said "was
    # KEPT" - it commits no transaction, so the WITNESSED rule above never saw it.
    print("\n1b. a no-transaction job that committed nothing is the empty keep too (5b-2152)")
    outside = re.search(r"else\s+if\s*\(\s*described\s*!=\s*null\s*&&\s*"
                        r"described\.NothingCommittedOutside\(\s*apply\s*,\s*sendsOut\s*,\s*"
                        r"wantsNoTransaction\s*,\s*bindAfterSetup\s*\)\s*\)\s*\{\s*"
                        r"apply\s*=\s*false;\s*keptNothing\s*=\s*true;", run)
    check(outside is not None,
          "a keep of a noTransactionOpen job with no setup step and no change event is rolled "
          "back as D-160's empty keep, not kept")
    check(outside is not None and at < outside.start() < keep,
          "decided beside the witnessed rule, before Assimilate")
    check(re.search(r"else\s+if\s*\(\s*held\s*&&\s*keptNothing\s*&&\s*outsideTheGroup\s*!=\s*null"
                    r"\s*\)\s*\{\s*verdict\s*=\s*NothingChangedOutsideSentence\(", verdict)
          is not None,
          "so its verdict is row 5b-1869's: nothing changed in the model, the view opened "
          "still stands")
    report = NOTE.code_only(NOTE.read(os.path.join(ROOT, "revit", "Heron.Revit.Addin",
                                                   "HeronChangeReport.cs")) or "")
    rule = NOTE.body_of(report, "bool NothingCommittedOutside(") or ""
    check(re.search(r"keeping\s*&&\s*!sendsOut\s*&&\s*noTransactionOpen\s*&&\s*!setupRan\s*&&"
                    r"\s*Events\s*==\s*0\s*&&\s*Unreadable\s*==\s*0", rule) is not None,
          "and the rule is the change report's own - never a publish, never after a setup step, "
          "only with no event and none unreadable (run in Heron.ChangeReport.TestHost)")


def its_own_words(core, names, reply):
    """ROW 5b-2833: the outcome line said "send it again only once what stopped it
    is fixed", and nothing had stopped it. The words are the core's, and the door
    that prints the line of a change passes them."""
    says = re.search(r'\nROLLED_BACK_NOTHING_TO_KEEP = \((.*?)\)\n', core, re.S)
    start = core.find("\ndef _nothing_to_keep(")
    check(says is not None and start >= 0, "the core has words of its own for this ending")
    if says is None or start < 0:
        return
    exec(says.group(0), names)
    exec(compile(core[start:core.index("\ndef ", start + 5)], "heron_server_core.py", "exec"), names)
    words, told = names["ROLLED_BACK_NOTHING_TO_KEEP"], names["_nothing_to_keep"]
    check("nothing to keep" in words and "nothing again" in words and "stopped" not in words,
          "which say there was nothing to keep, never that something stopped it")
    check(told(reply) == words, "an empty keep whose rollback held is given them")
    for what, other in (("the rollback did not hold", dict(reply, rolledBack=False)),
                        ("the modeller pressed Discard", dict(reply, verdictKind="discarded")),
                        ("it was a plain rollback", dict(reply, verdictKind="rolledBack")),
                        ("something outside the model stands", dict(reply, outsideStands=True)),
                        ("it was kept", dict(reply, verdictKind="kept", applied=True, rolledBack=False))):
        check(told(other) is None, "and not where %s" % what)
    door = SERVER_TOOLS.server_text()
    check("    _outcome(ended, says=_nothing_to_keep(reply))\n" in door,
          "and revit_change's last line passes them")


def server():
    print("\n2. the server reads 'unchanged' as rolled back")
    # heron_server_core imports the MCP SDK, which CI does not install, so
    # _change_outcome is LIFTED from its source and run - it names nothing
    # but its three words.
    core = io.open(os.path.join(ROOT, "mcp", "server", "heron_server_core.py"),
                   encoding="utf-8").read()
    start = core.find("\ndef _change_outcome(")
    check(start >= 0, "heron_server_core has _change_outcome")
    if start >= 0:
        names = {"KEPT": "KEPT", "ROLLED_BACK": "ROLLED BACK", "UNKNOWN": "OUTCOME UNKNOWN"}
        exec(compile(core[start:core.index("\ndef ", start + 5)], "heron_server_core.py", "exec"),
             names)
        outcome = names["_change_outcome"]
        reply = {"ok": True, "verdictKind": "unchanged", "applied": False, "rolledBack": True}
        check(outcome(reply) == "ROLLED BACK",
              "the activity list says ROLLED BACK - found %r" % outcome(reply))
        check(outcome(dict(reply, rolledBack=False)) == "OUTCOME UNKNOWN",
              "and not when the rollback did not hold")
        its_own_words(core, names, reply)
    try:
        import heron_run_records as RUNS
    except Exception as why:                         # noqa: BLE001 - one clean failure
        check(False, "heron_run_records imports: %s" % why)
        return
    reply = {"ok": True, "verdictKind": "unchanged", "applied": False, "rolledBack": True}
    check(RUNS._ended(reply) == "nothing changed, nothing kept - no undo entry",
          "the run record says nothing changed and no undo entry - found %r" % RUNS._ended(reply))


def main():
    wiring()
    server()
    print()
    if FAILURES:
        print("FAILED  %d check(s)" % len(FAILURES))
        for line in FAILURES:
            print("  - %s" % line)
        return 1
    print("PASS    a keep that changed nothing leaves nothing in the undo list")
    return 0


if __name__ == "__main__":
    sys.exit(main())
