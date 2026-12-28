#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
FLEX_FAMILY's last line fits what it found, also when nothing is labelled.

    python tests/test_flex_nothing_labelled.py

Exits 0 on a pass, 1 on a failure.

WHY THIS EXISTS
---------------
FRAGMENT-ISSUES row 5b-2533. Revit 2024, 2026-12-28: a revolve whose end angle is
linked to a parameter, and no labelled dimension. The solid followed, no trial was
marked, and the last line was "NOT EVERYTHING HELD - see the trials marked NOT HELD".

IT READS THE C# AS TEXT. No Revit runs here, so it says which sentence belongs to
which answer, and not that Revit gives that answer.
"""

import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CS = os.path.join(ROOT, "brain", "fragments", "flex-family", "impl", "any", "fragment.cs")
failures = []


def check(ok, what):
    print("  [%s] %s" % ("ok" if ok else "FAIL", what))
    if not ok:
        failures.append(what)


def main():
    print("FLEX_FAMILY: a family with nothing labelled (row 5b-2533)")
    with open(CS, encoding="utf-8") as handle:
        code = re.sub(r"//[^\n]*", "", handle.read())

    check("allHeld = every && start.Item5 > 0;" in code,
          "allHeld stays false when no size could be compared")

    last = re.search(r"else findings\.Add\(allHeld\s*\?(.*?)\n\s*: every\s*\?(.*?)\n\s*: (\"NOT EVERYTHING HELD.*?)\);",
                     code, re.S)
    check(last is not None, "the last line has three answers: all held, nothing to compare, not all held")
    if last is None:
        return
    held, nothing, missed = last.groups()
    check("Every labelled dimension" in held, "all held is said only when a labelled size was read")
    check("NO SIZE COULD BE COMPARED" in nothing, "nothing labelled is said first in its own answer")
    check("NOT HELD" not in nothing and "NOT EVERYTHING" not in nothing,
          "    and it does not send the modeller to a mark that is not there")
    check("did move" in nothing and "modeller's" in nothing,
          "    and it says that the solids moved, and who compares the sizes")
    check("see the trials marked NOT HELD" in missed, "a trial that is marked still has the old answer")
    check(re.search(r"now\.Item5 == 0 && !formsMoved && !nestedMoved\)\s*misses\.Add", code) is not None,
          "nothing labelled and nothing moved is still a miss, so \"did move\" is true where it is said")


main()
print()
if failures:
    print("FAILED - %d check(s)" % len(failures))
    sys.exit(1)
print("PASSED - the last line fits the answer. Not run in Revit.")
