#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   14
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A ceiling that only touches a room at its edge is not that room's ceiling.

    python -m pytest tests/test_measure_ceiling_touch.py::test_touching_ceiling_is_not_a_rooms_main_ceiling

WHY IT EXISTS - FRAGMENT-ISSUES ROW 5b-2361, ISSUE #2251
--------------------------------------------------------
MEASURE_CEILING_HEIGHT counted a ceiling whose plan box overlapped a room's
edge by under 0.5% in `over`, and let it become `best` when nothing else lay
over the room. A room with no ceiling of its own was then reported with its
neighbour's ceiling as `mainCeiling` and that ceiling's height as `mainHeight`.
Version 4's touch guard protected `heights` and `coverage` only.

WHAT IT CHECKS, AS TEXT (read off the C#, comments removed first)
  1. The host loop leaves a touching ceiling out of `over` and `best`: a
     `continue` on the touch test comes before `over.Add` and before the
     `best` assignment.
  2. The linked loop does the same: a touching linked ceiling is skipped
     before it is counted in `over` or taken as `best`.
  3. The card went back to DRAFT with its version raised, because its C# moved
     (D-30), and its test plan carries a case for the touching room.

WHAT IT CANNOT DO
Compile the C# or run it against a model. No Revit or .NET is available to
this check. Whether the answer is right on a real model is NEEDS REAL REVIT.
"""

import re
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
FRAGMENT = ROOT / "brain" / "fragments" / "measure-ceiling-height"
CS = FRAGMENT / "impl" / "any" / "fragment.cs"
CARD = FRAGMENT / "fragment.yaml"
CASES = FRAGMENT / "tests" / "cases.yaml"


def _strip_comments(text):
    """Remove /* */ and // comments so a rule described in words does not count."""
    text = re.sub(r"/\*.*?\*/", "", text, flags=re.S)
    return re.sub(r"//[^\n]*", "", text)


def _between(text, start, end):
    i = text.index(start)
    j = text.index(end, i)
    return text[i:j]


def test_touching_ceiling_is_not_a_rooms_main_ceiling():
    code = _strip_comments(CS.read_text(encoding="utf-8"))

    # 1. Host loop: the touch guard comes before `over` and `best` are touched.
    host = _between(code, "foreach (var pair in boxOf)", "if (over.Count == 0)")
    touch_at = host.index("var touchesOnly = covered < 0.5;")
    touch_block_end = host.index("continue;", touch_at)
    assert touch_block_end > touch_at, "host touch branch must leave the loop with continue"
    touch_block = host[touch_at:touch_block_end]
    assert "touchesOnly" in touch_block and "if (touchesOnly)" in host, (
        "host must branch on touchesOnly before counting the ceiling")
    assert host.index("if (touchesOnly)") < host.index("over.Add(pair.Key)"), (
        "a touching ceiling must not reach over.Add")
    assert host.index("if (touchesOnly)") < host.index("if (overlap > bestOverlap)"), (
        "a touching ceiling must not become best")
    assert "mainCeiling[element.Id] = best;" in code

    # 2. Linked loop: the touch guard skips the ceiling before over++ and best.
    linked = _between(code, "foreach (var element in linkDocs.Count > 0", "if (!includeLinks)")
    guard = linked.index("coveredLinked < 0.5")
    assert "continue;" in linked[guard:linked.index("\n", guard)], (
        "a touching linked ceiling must continue out of the loop")
    assert guard < linked.index("over++;"), "a touching linked ceiling must not be counted in over"
    assert guard < linked.index("if (wide * deep > bestOverlap)"), (
        "a touching linked ceiling must not become best")

    # 3. The card: back to DRAFT, version raised past 4, and a case for it.
    card = CARD.read_text(encoding="utf-8")
    assert re.search(r"^heron-status: DRAFT$", card, flags=re.M)
    m = re.search(r"^version: (\d+)$", card, flags=re.M)
    assert m and int(m.group(1)) >= 5, "version must be raised for the C# change"
    cases = CASES.read_text(encoding="utf-8")
    assert "5b-2361" in cases and "only touches" in cases, (
        "the test plan must carry a touching-room case")


if __name__ == "__main__":
    test_touching_ceiling_is_not_a_rooms_main_ceiling()
    print("PASS test_touching_ceiling_is_not_a_rooms_main_ceiling")
