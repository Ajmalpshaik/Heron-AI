#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
CREATE_ROOM_ELEVATIONS looks for a room before it makes anything, and does not
take the first Elevation view type unasked.

    python tests/test_room_elevations_room_check.py

WHY IT EXISTS - FRAGMENT-ISSUES ROW 5b-2169, ISSUE #1771
---------------------------------------------------------
On 2026-12-03, Revit 2024, Snowdon Towers L2: a point at 200000, 200000 -
outside every room - made an elevation all the same, and the first Elevation
view type found was taken; its marker held 1 view, so 4 asked gave 1.

What this checks, as text (comments removed):

  1. The room lookup: GetRoomAtPoint, then GetSpaceAtPoint, in the plan's
     phase (VIEW_PHASE), at the plan's level (GenLevel.ProjectElevation).
  2. ElevationMarker.CreateElevationMarker is reached only after a room or a
     space was found; outside both, a refusal says so and nothing is made.
  3. The view type: `viewTypeName` matched by name, a name that matches none
     refused with the names there are, and with none named a type whose name
     says Interior taken before the first.
  4. The card: version at least 3, `viewTypeName` an optional request input,
     and both new negatives in tests/cases.yaml.

WHAT IT CANNOT DO
Run the fragment. That Revit finds the room at that height, which type a
template's interior marker comes from and how many views it holds are NEEDS
REAL REVIT - NEEDS-CHECKING Group SG, SG2.
"""

import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CARD_DIR = os.path.join(ROOT, "brain", "fragments", "create-room-elevations")
IMPL = os.path.join(CARD_DIR, "impl", "any", "fragment.cs")
CARD = os.path.join(CARD_DIR, "fragment.yaml")
CASES = os.path.join(CARD_DIR, "tests", "cases.yaml")

failures = []
passes = [0]


def check(ok, what):
    print("  %-5s %s" % ("ok" if ok else "FAIL", what))
    if ok:
        passes[0] += 1
    else:
        failures.append(what)


def strip_comments(code):
    """C# without // and /* */ comments; string literals are kept whole."""
    out, i, n = [], 0, len(code)
    while i < n:
        c = code[i]
        if c == '"':
            j = i + 1
            while j < n and code[j] != '"':
                j += 2 if code[j] == "\\" else 1
            out.append(code[i:j + 1])
            i = j + 1
        elif code.startswith("//", i):
            j = code.find("\n", i)
            i = n if j < 0 else j
        elif code.startswith("/*", i):
            j = code.find("*/", i + 2)
            i = n if j < 0 else j + 2
        else:
            out.append(c)
            i += 1
    return "".join(out)


def read(path):
    with open(path, encoding="utf-8") as handle:
        return handle.read()


def main():
    flat = re.sub(r"\s+", " ", strip_comments(read(IMPL)))
    card = read(CARD)
    cases = read(CASES)

    print("1. the room lookup")
    check("get_Parameter(BuiltInParameter.VIEW_PHASE)" in flat, "the plan's phase is read")
    check("GenLevel" in flat and "ProjectElevation" in flat, "the point is looked up at the plan's level")
    check(re.search(r"doc\.GetRoomAtPoint\(lookAt, planPhase\)", flat) is not None,
          "a room is looked for in that phase")
    check(re.search(r"doc\.GetSpaceAtPoint\(lookAt, planPhase\)", flat) is not None,
          "a space is looked for when no room is found")

    print("2. nothing is made outside a room")
    at_lookup = flat.find("GetRoomAtPoint")
    at_marker = flat.find("ElevationMarker.CreateElevationMarker")
    check(at_lookup != -1 and at_marker != -1 and at_lookup < at_marker,
          "the room is looked for before the marker is made")
    branch = re.search(r"else if \(insideOf == null\) \{(.*?)\} else \{ ElevationMarker created_marker", flat)
    check(branch is not None, "the marker is made only in the branch where a room or space was found")
    check(branch is not None and "inside no room and no space" in branch.group(1)
          and "nothing" in branch.group(1), "outside both, the refusal says so and that nothing was made")

    print("3. the view type")
    check(re.search(r"string\.Equals\(candidate\.Name, typeWord, StringComparison\.OrdinalIgnoreCase\)", flat)
          is not None, "viewTypeName is matched by name")
    check(re.search(r"candidate\.Name\.IndexOf\(\"interior\", StringComparison\.OrdinalIgnoreCase\) >= 0", flat)
          is not None, "with none named, a type whose name says Interior is looked for")
    check(re.search(r"if \(elevationType == null && !typeNamed && elevationTypes\.Count > 0\) "
                    r"elevationType = elevationTypes\[0\];", flat) is not None,
          "else the first - never the first when a name was given and missed")
    missed = re.search(r"else if \(elevationType == null\) \{(.*?)\} else if \(planView == null", flat)
    check(missed is not None and "typeNames" in missed.group(1),
          "a name that matches none is refused with the names there are")

    print("4. the card follows the code")
    version = re.search(r"^version: (\d+)$", card, re.M)
    check(version is not None and int(version.group(1)) >= 3,
          "the card's version is at least 3 (found %s)" % (version.group(1) if version else "none"))
    check(re.search(r"- name: viewTypeName\n\s*type: string\n\s*source: request\n\s*optional: true\n"
                    r"\s*absent: none", card) is not None,
          "viewTypeName is an optional request input, absent none")
    negative = cases.split("\nnegative:", 1)[1] if "\nnegative:" in cases else ""
    check("inside no room and no space" in negative and "No Such Type" in negative,
          "cases.yaml's negatives: the point outside every room, and a type name that matches none")

    print()
    if failures:
        print("FAIL - %d of %d checks" % (len(failures), len(failures) + passes[0]))
        for what in failures:
            print("  - " + what)
        return 1
    print("PASS - %d checks" % passes[0])
    return 0


if __name__ == "__main__":
    sys.exit(main())
