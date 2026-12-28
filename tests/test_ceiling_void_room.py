#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A device in the ceiling void counts as in the room below it - in all three
room cards that answer "is it in the room".

    python tests/test_ceiling_void_room.py

WHY IT EXISTS - FRAGMENT-ISSUES ROWS 5b-175, 5b-1857 AND 5b-2057
-----------------------------------------------------------------
Three cards answered that question two ways. NEEDS-CHECKING AJ5 (Revit 2024)
put one diffuser in the void above a room whose Upper Limit stops at the
ceiling: COUNT_BY_SPATIAL_CONTAINER counted it IN, FILTER_ELEMENTS_IN_ROOM and
CHECK_ROOM_MEP_COMPLETENESS left it OUT (row 5b-175). A space filter found 0 of
118 duct accessories where the count put 11 (row 5b-1857). And on Revit 2020's
MEP sample the count put 4 of 98 air terminals in a room where
ASSIGN_LOCATION_DATA wrote a room on 97 (row 5b-2057, issue #1457).

The owner answered on 2026-12-03 (issue #923, Q3; issue #1457): a ceiling-void
device counts as in the room below - plan position at the room's own height,
on its own storey. This suite holds the three cards to that one rule.

WHAT IT CHECKS, AS TEXT
  1. EACH CARD went back to DRAFT and its version was raised - its C# moved,
     so its proof no longer describes it (D-30) - and its test plan carries a
     ceiling-void case with a point-based device, positive and negative.
  2. THE PLAN TEST ASKS AT THE ROOM'S OWN HEIGHT. Each C# puts the element's
     X and Y to Revit's room (or space) test at the MID-HEIGHT of the room's
     own box - (Min.Z + Max.Z) / 2 - which is inside the room's volume whatever
     its base offset. Version 2 of the filter and the check asked only at the
     element's own point; version 3 of the count only at the room's location
     point.
  3. ON ITS OWN STOREY. The top is the larger of the next storey level up and
     the room's own top (Math.Max with the box's Max.Z), the levels read with
     Building Story; and in the filter and the check an element below the
     room's floor is never in it.
  4. THE ANSWER SAYS SO. The filter names what came in this way
     (`inCeilingVoid`, on the card and filled in the C#); the check and the
     count each add a findings line.

Comments are removed before the C# is read, so a rule described in words does
not count.

WHAT IT CANNOT DO
Run the fragments. Which of the count's two changes turns 4 of 98 into 97, and
whether a room's box spans its Upper Limit and Limit Offset in each release,
are NEEDS REAL REVIT - NEEDS-CHECKING Group SC.
"""

import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FRAGMENTS = os.path.join(ROOT, "brain", "fragments")

# card folder -> (capability, the version this rule arrived in)
CARDS = {
    "filter-elements-in-room": ("FILTER_ELEMENTS_IN_ROOM", 3),
    "check-room-mep-completeness": ("CHECK_ROOM_MEP_COMPLETENESS", 3),
    "count-by-spatial-container": ("COUNT_BY_SPATIAL_CONTAINER", 4),
}

failures = []
passes = [0]


def check(condition, label):
    if condition:
        passes[0] += 1
        print("  ok    %s" % label)
    else:
        failures.append(label)
        print("  FAIL  %s" % label)


def read(path):
    try:
        with open(path, encoding="utf-8") as handle:
            return handle.read()
    except OSError:
        return ""


def code_only(text):
    """The C# with its comments taken out; strings are kept."""
    out = []
    i = 0
    n = len(text)
    while i < n:
        if text.startswith("//", i):
            j = text.find("\n", i)
            i = n if j < 0 else j
        elif text.startswith("/*", i):
            j = text.find("*/", i + 2)
            i = n if j < 0 else j + 2
        elif text[i] == '"':
            j = i + 1
            while j < n and text[j] != '"':
                j += 2 if text[j] == "\\" else 1
            out.append(text[i:j + 1])
            i = j + 1
        else:
            out.append(text[i])
            i += 1
    return "".join(out)


def card_field(card, name):
    match = re.search(r"^%s:\s*(.+)$" % re.escape(name), card, re.M)
    return match.group(1).strip() if match else ""


MID_HEIGHT = re.compile(r"\(\s*([\w.]+?)\.Min\.Z\s*\+\s*\1\.Max\.Z\s*\)\s*/\s*2(\.0)?\b")
TOP_IS_LARGER = re.compile(r"Math\.Max\(\s*\w+\s*,\s*\w+\.Max\.Z\s*-\s*\w+\s*\)")


def the_card(folder, capability, version):
    print()
    print("%s - the card" % capability)
    card = read(os.path.join(FRAGMENTS, folder, "fragment.yaml"))
    check(card_field(card, "capability") == capability, "%s: its card is there" % folder)
    # Or PROVEN again: re-run and signed on 2026-12-03 or later, on the code as it now is.
    proved = re.search(r"^proof:\s*\n\s+date:\s*'?(\d{4}-\d{2}-\d{2})", card, re.M)
    check(card_field(card, "heron-status") == "DRAFT"
          or (card_field(card, "heron-status") == "PROVEN" and proved is not None
              and proved.group(1) >= "2026-12-03"),
          "%s: DRAFT - its C# moved, so its proof is stale (D-30) - or PROVEN on a proof of the "
          "new code" % folder)
    got = card_field(card, "version")
    # THE VERSION THE RULE ARRIVED IN, OR A LATER ONE. A later change to the
    # same card raises its version again (COUNT_BY_SPATIAL_CONTAINER version 5,
    # row 158, issue #954, merged on top of this rule's version 4); the rule's
    # own code is held by the_rule() and the card's own checks below, so an
    # older card - one from before the rule - still fails here.
    check(got is not None and got.isdigit() and int(got) >= version,
          "%s: version %s or later (found %r)" % (folder, version, got))

    cases = read(os.path.join(FRAGMENTS, folder, "tests", "cases.yaml"))
    halves = re.split(r"^negative:\s*$", cases, maxsplit=1, flags=re.M)
    positive = halves[0].lower()
    negative = halves[1].lower() if len(halves) > 1 else ""
    check("ceiling void" in positive and "air terminal" in positive,
          "%s: a positive case for an air terminal in the ceiling void" % folder)
    check("ceiling void" in negative or "below" in negative and "floor" in negative,
          "%s: a negative case the rule must leave out" % folder)
    return card


def the_rule(folder, capability, code):
    print()
    print("%s - the rule, in the C#" % capability)
    check(bool(code), "%s: impl/any/fragment.cs is there" % folder)
    check(bool(MID_HEIGHT.search(code)),
          "%s: the plan test asks at the mid-height of the room's own box" % folder)
    check("get_BoundingBox" in code, "%s: the room's own box is read" % folder)
    check(bool(TOP_IS_LARGER.search(code)),
          "%s: the storey top is the larger of the next storey and the room's own top" % folder)
    check("LEVEL_IS_BUILDING_STORY" in code, "%s: storeys are the levels with Building Story" % folder)


def the_filter(code, card):
    print()
    print("FILTER_ELEMENTS_IN_ROOM - below the floor never, and it says what came in")
    check(bool(re.search(r"tooLow\s*=\s*above\s*<\s*-\s*tolerance", code))
          and bool(re.search(r"if\s*\(inPlan && tooLow\)\s*underFloor\(\);\s*else if\s*\(inPlan && tooHigh\)[^;]*;\s*else if\s*\(inPlan\)\s*\{\s*within = true", code)),
          "an element below the room's floor is never in it")
    check("inCeilingVoid.Add(" in code, "inCeilingVoid is filled in the C#")
    check(bool(re.search(r"^\s*-\s*name:\s*inCeilingVoid\s*$", card, re.M)),
          "inCeilingVoid is on the card's contract")


def the_check(code):
    print()
    print("CHECK_ROOM_MEP_COMPLETENESS - one test for this model's rooms and a link's")
    check(bool(re.search(r"holds\(\s*room\s*,\s*point\s*\)", code)) and "placeOf(device)" in code,
          "this model's rooms count a device by the ceiling-void rule")
    check(bool(re.search(r"holds\(\s*room\s*,\s*local\s*\)", code)),
          "a linked room counts a device by the same rule")
    check(bool(re.search(r"tooLow\s*=\s*above\s*<\s*-\s*tolerance", code)) and code.count("return tooLow ? -2 : tooHigh ? -1 : 2;") == 2
          and "if (held <= 0) continue;" in code and "if (held > 0) { count++;" in code,
          "a device below the room's floor never counts")
    check("ceiling void" in code, "findings says how many came in from the ceiling void")


def the_count(code):
    print()
    print("COUNT_BY_SPATIAL_CONTAINER - the answer counts what came in from the void")
    check("aboveItsVolume++" in code, "elements taken above a container's volume are counted")
    check("ceiling void" in code, "findings says how many came in from the ceiling void")


def main():
    cards = {}
    codes = {}
    for folder, (capability, version) in CARDS.items():
        cards[folder] = the_card(folder, capability, version)
        codes[folder] = code_only(read(os.path.join(FRAGMENTS, folder, "impl", "any", "fragment.cs")))
        the_rule(folder, capability, codes[folder])
    the_filter(codes["filter-elements-in-room"], cards["filter-elements-in-room"])
    the_check(codes["check-room-mep-completeness"])
    the_count(codes["count-by-spatial-container"])

    print()
    if failures:
        print("FAILED - %d check(s), %d passed:" % (len(failures), passes[0]))
        for one in failures:
            print("  - %s" % one)
        return 1
    print("PASSED - %d checks. Written as text; how it behaves in Revit is NEEDS REAL REVIT "
          "(NEEDS-CHECKING Group SC)." % passes[0])
    return 0


if __name__ == "__main__":
    sys.exit(main())
