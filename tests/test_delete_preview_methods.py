#!/usr/bin/env python3
# Heron-Agent:  HERON-SKL-VAL-004
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A job method that deletes asks its yes on REVIT'S OWN COUNT - open question
Q-105, answered (a) by the owner on 2026-12-03; row 5b-2061, issue #1463.

    python tests/test_delete_preview_methods.py

WHAT HAPPENED
-------------
On 2026-11-26, Revit 2020, a scratch copy of the MEP sample: the job methods
asked the yes on REPORT_ELEMENT_DEPENDENCIES' `goesTotal` - 78 for the
model's 78 rooms - and Revit's own delete took 81. DELETE_ELEMENTS'
`expectedCount` check stopped it, so nothing went wrong, but the first yes
named a wrong count and had to be asked again. The report is a read and may
not open a transaction (D-115), so it cannot count what a delete really
takes. The owner chose (a): every method that deletes tries the delete first
as a dry run through revit_change - Revit deletes, Heron reads what went,
Revit puts it back - and asks the yes on that count.

WHAT THIS HOLDS, for every method whose needs include DELETE_ELEMENTS
---------------------------------------------------------------------
  1. Its steps run DELETE_ELEMENTS with dry_run=true, and every dry run names
     an expect_from - a dry run never acts on what is selected in the window.
  2. The real delete's expectedCount is the dry run's count.
  3. The dry run comes before the first expectedCount the steps give.
  4. No step still builds expectedCount, or the count asked on, from
     `goesTotal`.
  5. In a method served in stages, the stage that gives the delete its
     expectedCount holds the dry run too, so a chat reading one stage sees
     both.
And each check can fail: the old steps' own sentences, planted, are caught.

WHAT IT DOES NOT PROVE
----------------------
That the dry run is put back with no Keep or Discard box and no Delete box,
on every release, and counts what the real delete takes. That needs a Revit:
NEEDS-CHECKING Group QT, QT7.
"""

import os
import re
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))
sys.path.insert(0, os.path.join(ROOT, "tests", "support"))
import scratch_audit                                            # noqa: E402

# This run's audit lines go to a scratch folder, never the owner's real
# trail (FRAGMENT-ISSUES row 5b-1070).
scratch_audit.plant()

FAILURES = []

DRY_RUN = "dry_run=true"
# The real delete's count is the dry run's - said "the dry run's" in a
# method's own steps, or "that count" right after the dry run it points to.
COUNT_FROM_DRY_RUN = re.compile(r"expectedCount=\s*(?:the dry run's|that count)")
# What the steps said before Q-105: the count given, or asked on, was the
# dependency report's.
COUNT_FROM_REPORT = re.compile(
    r"expectedCount=?\s*(?:that\s+)?`?goesTotal"
    r"|`?goesTotal`?[^.]{0,80}\bis the count"
    r"|`?goesTotal`?, the number Revit's Delete box"
    r"|yes to, REPORT_ELEMENT_DEPENDENCIES' `?goesTotal")


def check(condition, what):
    print("  %-5s %s" % ("ok" if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def served(skill):
    """What heron_method serves of a method - its purpose and preconditions -
    with its line breaks folded, as test_skills.py reads it."""
    return " ".join(("%s %s" % (skill.purpose, " ".join(
        str(p) for p in skill.preconditions()))).split())


def faults(text):
    """Why one method's text breaks Q-105's rule - [] when it keeps it."""
    found = []
    if DRY_RUN not in text:
        found.append("no dry run of the delete")
    for at in [m.start() for m in re.finditer(re.escape(DRY_RUN), text)]:
        if "expect_from" not in text[max(0, at - 200):at + 200]:
            found.append("a dry run with no expect_from beside it")
            break
    if not COUNT_FROM_DRY_RUN.search(text):
        found.append("no expectedCount taken from the dry run")
    first_count = text.find("expectedCount=")
    if DRY_RUN in text and 0 <= first_count < text.find(DRY_RUN):
        found.append("an expectedCount given before the dry run")
    stale = COUNT_FROM_REPORT.search(text)
    if stale:
        found.append("the count still from goesTotal: \"%s\"" % stale.group(0))
    return found


def stage_faults(skill):
    """A stage that gives the delete its count without the dry run in it."""
    found = []
    for part in skill.parts():
        text = " ".join(part["text"].split())
        if COUNT_FROM_DRY_RUN.search(text) and DRY_RUN not in text:
            found.append("stage %s" % part.get("stage"))
    return found


def main():
    home = tempfile.mkdtemp(prefix="heron-delete-preview-")
    os.environ["HERON_KNOWLEDGE"] = home
    import heron_skill as SKILL

    skills, problems = SKILL.load_all()
    check(not problems, "every method loads%s"
          % ("" if not problems else ": " + problems[0]))
    deleting = sorted((s for s in skills.values()
                       if "DELETE_ELEMENTS" in s.needs()), key=lambda s: s.id)
    check(len(deleting) >= 4, "the methods that delete are found (%d: %s)"
          % (len(deleting), ", ".join(s.id for s in deleting)))

    print()
    print("1. Every method that deletes asks its yes on Revit's own count")
    for skill in deleting:
        wrong = faults(served(skill)) + stage_faults(skill)
        check(not wrong, "%s tries the delete first and sends its count%s"
              % (skill.id, "" if not wrong else " - " + "; ".join(wrong)))

    print()
    print("2. AND IT CAN FAIL - the old steps, planted, are caught")
    # builders-work-layout's step 8 as it read before Q-105.
    old_builders = (
        "8. BEFORE ANYTHING IS DELETED. -> REPORT_ELEMENT_DEPENDENCIES (DRAFT) "
        "on exactly what will go; then name to the modeller every tag and "
        "dimension that goes with it, and the count (`goesTotal`), and wait "
        "for their yes. -> Then DELETE_ELEMENTS (PROVEN) with expectedCount= "
        "that `goesTotal` and expect_from naming the select that found them.")
    check(faults(old_builders), "builders-work-layout's old step 8 is caught (%s)"
          % "; ".join(faults(old_builders)))
    # health-audit-cleanup's step 7 as it read before Q-105.
    old_audit = (
        "-> All of them: step 3 again, then DELETE_ELEMENTS (PROVEN) through "
        "revit_change with expect_from=\"find-duplicate-elements\". The "
        "`goesTotal` read above, on all the extras, is the count. * Give "
        "DELETE_ELEMENTS `expectedCount` - the number the modeller said yes "
        "to, REPORT_ELEMENT_DEPENDENCIES' `goesTotal` for the elements.")
    check(faults(old_audit), "health-audit-cleanup's old step 7 is caught (%s)"
          % "; ".join(faults(old_audit)))
    # A dry run sent with nothing to act on - it would try the window's
    # selection.
    no_chain = ("3. DELETE_ELEMENTS through revit_change with dry_run=true. "
                + "x" * 220 + " 5. DELETE_ELEMENTS with expectedCount= the "
                "dry run's `deleted` count and expect_from=\"find\".")
    check("a dry run with no expect_from beside it" in faults(no_chain),
          "a dry run with no expect_from is caught")
    # The real delete given its count before any dry run.
    early = ("4. DELETE_ELEMENTS with expectedCount= that count and "
             "expect_from=\"find\". 5. DELETE_ELEMENTS with dry_run=true and "
             "expect_from=\"find\".")
    check("an expectedCount given before the dry run" in faults(early),
          "a count given before the dry run is caught")

    print()
    if FAILURES:
        print("FAILED - %d check(s):" % len(FAILURES))
        for line in FAILURES:
            print("  %s" % line)
        return 1
    print("PASSED - every method that deletes tries the delete first and asks")
    print("on Revit's own count (Q-105). Whether Revit puts the dry run back")
    print("with no box is NEEDS-CHECKING QT7 - it needs a Revit.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
