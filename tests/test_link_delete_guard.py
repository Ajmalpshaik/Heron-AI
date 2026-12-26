#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   7
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A Revit link is not deleted from a chat until OS13 passes - row 5b-1904.

    python tests/test_link_delete_guard.py

THE OWNER'S ANSWER (issue #1103, 2026-12-03)
--------------------------------------------
"Refuse it until OS13 passes. Remove links yourself in Manage Links
meanwhile." Heron rolls back to preview, to measure a delete and on Discard,
and whether a rollback loads a deleted link again is not known.

WHAT THIS HOLDS
---------------
  1. THE WIRING, read as text - the run path calls the Revit API, so it is the
     owner's PC that runs it. `RevitFragment.Run` lists the model's links
     before anything runs, refuses DELETE_ELEMENTS handed one before its code
     runs (the group rolled back, as a late bind's refusal is), and after a run
     rolls back and refuses any card Revit counted deleting a link - before the
     delete box, so D-142 and D-126 never see it.
  2. WHICH RUNS: a run that would keep, from any door, and every run the
     server sends (its `requestId`, D-161) - so the proving client's dry run,
     OS13's own measurement, is left to run.
  3. THE WORDS: nothing deleted, remove it in Manage Links, OS13 named; after
     a run, that the rollback may not have loaded the link again.
  4. THE CLASSIFICATION: refused before running is a clean refusal; rolled
     back after running is a look at the model, never "as it was".

Seen to FAIL on the add-in as it stood: nothing listed links or refused one.

WHAT IT CANNOT DO
-----------------
Run in Revit. The refusal on a real link, and a plain duct still deleted, is
owed as NEEDS-CHECKING Group OS, OS17.
"""

import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ADDIN = os.path.join(ROOT, "revit", "Heron.Revit.Addin")
sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))

import heron_failure as fa                                    # noqa: E402

try:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
except AttributeError:
    pass

FAILURES = []


def check(condition, what):
    print("  %s  %s" % ("ok  " if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def read(name):
    try:
        return io.open(os.path.join(ADDIN, name), encoding="utf-8").read()
    except (IOError, OSError):
        return ""


def body_of(code, header):
    """The braces-balanced body that follows `header`, or '' when absent."""
    at = code.find(header)
    if at < 0:
        return ""
    start = code.find("{", at)
    depth = 0
    for i in range(start, len(code)):
        if code[i] == "{":
            depth += 1
        elif code[i] == "}":
            depth -= 1
            if depth == 0:
                return code[start:i + 1]
    return ""


def section_1():
    print("1. the run path lists links, refuses before, and refuses after")
    run = read("RevitFragment.cs")
    check(re.search(r"var\s+linksBefore\s*=\s*LinkIds\(\s*target\s*\)", run) is not None,
          "the model's links are listed before the run")
    listed = run.find("var linksBefore")
    again = run.find("runAgain:")
    check(0 <= listed < again, "once, outside D-142's second run")
    before = re.search(r"var\s+linkRefused\s*=\s*LinkDeleteBefore\(\s*name\s*,\s*request\s*,"
                       r"\s*apply\s*\|\|\s*asking\s*,\s*globals\.__heron\.Values\s*,"
                       r"\s*linksBefore\s*\)", run)
    check(before is not None, "DELETE_ELEMENTS handed a link is asked about after the bind")
    script = run.find("threw = RunScript(script, globals, name, out state);",
                      before.start() if before else 0)
    check(before is not None and script > before.start()
          and "runAgain:" not in run[before.start():script],
          "and before the card's code runs, in the same group")
    tail = run[before.end():before.end() + 600] if before else ""
    check("RollBackAndCheck(group, target, watch)" in tail,
          "a refusal rolls the group back - setup steps may have written")
    after = run.find("LinksDeleted(changed.DeletedIds, linksBefore)")
    gate = run.find("var deleteRefused = DeleteGate(")
    check(0 <= after < gate,
          "a run Revit counted deleting a link is caught before the delete box")
    check("return LinkDeletedRefusal(" in run[after:gate] and
          "RollBackAndCheck(group, target, watch)" in run[after:gate],
          "rolled back and refused there")

    links = read("RevitFragmentLinks.cs")
    check("typeof(RevitLinkType)" in links and "typeof(RevitLinkInstance)" in links,
          "both a link's type and its placement count as the link")
    lister = body_of(links, "static HashSet<string> LinkIds(")
    check("return null;" in lister,
          "a model whose links cannot be listed is not read as having none")


def section_2():
    print("2. which runs the guard covers")
    links = read("RevitFragmentLinks.cs")
    covers = body_of(links, "static bool LinkGuardCovers(")
    check(re.search(r"keeping\s*\|\|", covers) is not None,
          "a run that would keep, from any door")
    check('"requestId"' in covers,
          "and every run the server sends (D-161's requestId)")
    first = body_of(links, "static string LinkDeleteBefore(")
    check("DeleteCard" in first and "LinkGuardCovers(request, keeping)" in first,
          "the before-look is the delete card's, on a covered run")
    check('DeleteCard = "delete-elements"' in links,
          "the delete card is named by its folder, as the request names it")


def section_3():
    print("3. the words")
    links = read("RevitFragmentLinks.cs")
    check("Nothing was deleted. Remove a link yourself in Manage Links." in links,
          "refused before: nothing deleted, and where to remove it")
    check("OS13" in links and "5b-1904" in links, "and the check that lifts it is named")
    # The words after the run are HeronDeleteQuestion.LinkDeleted's, run by
    # tests/Heron.KeepQuestion.TestHost - "rolled back" only when it held.
    check("HeronDeleteQuestion.LinkDeleted(" in links and "after.Held" in links,
          "refused after: told whether the rollback held")
    check("open Manage Links and check it is still" in read("HeronDeleteQuestion.cs"),
          "rolled back after: the modeller is told to look")
    dispatcher = read("RevitDispatcher.cs")
    check('case "link_delete_refused":' in dispatcher
          and 'case "link_delete_rolled_back":' in dispatcher,
          "the activity pane has a short line for each")


def section_4():
    print("4. the classification")
    refused = fa.analyse({"ok": False, "error": "link_delete_refused", "message": "x"},
                         writes=True)
    check(refused.outcome == fa.REFUSED and refused.touched_the_model is False
          and not refused.may_retry,
          "refused before running: nothing touched, not retried (%s)" % refused.outcome)
    rolled = fa.analyse({"ok": False, "error": "link_delete_rolled_back", "message": "x"},
                        writes=True)
    check(rolled.next_step == fa.LOOK_AT_THE_MODEL and rolled.touched_the_model is not False,
          "rolled back after running: look at the model, never 'as it was' (%s)"
          % rolled.next_step)


def main():
    for section in (section_1, section_2, section_3, section_4):
        section()
        print("")
    if FAILURES:
        print("%d failure(s):" % len(FAILURES))
        for failure in FAILURES:
            print("  - %s" % failure)
        return 1
    print("A Revit link is refused, not deleted, from a chat until OS13 passes.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
