#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   14
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
`revit_rooms` tells a redundant room from one that is not enclosed.

    python tests/test_rooms_states.py

Both have a location and zero area. Until 2026-12-21 the add-in's `list_rooms`
put both under "not enclosed", so a modeller was sent to find a gap in walls
that were sound, and an area that is not enclosed was in no count at all while
the answer could say every one was placed and enclosed.

WHAT IT READS. RevitRooms.cs as text, and the chat answer's words, `_rooms_said`
and `_groups_in_category` in mcp/server/heron_inventory.py, lifted out by their
source so the MCP SDK is not needed.

WHAT IT CANNOT SAY. Nothing about Revit. No room is read here, so a pass proves
no count: the run on a real model - one room not enclosed, two rooms in one
space, one area not enclosed - is owed.
"""

import ast
import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

for stream in (sys.stdout, sys.stderr):
    try:
        stream.reconfigure(encoding="utf-8", errors="replace")
    except (AttributeError, ValueError):
        pass

FAILURES = []


def check(condition, what):
    print("  %-5s %s" % ("ok" if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def read(*parts):
    with io.open(os.path.join(ROOT, *parts), "r", encoding="utf-8") as fh:
        return fh.read()


def lifted(*names):
    """The named functions of heron_inventory.py, run on their own."""
    tree = ast.parse(read("mcp", "server", "heron_inventory.py"))
    nodes = [n for n in tree.body if isinstance(n, ast.FunctionDef) and n.name in names]
    space = {}
    exec(compile(ast.Module(body=nodes, type_ignores=[]), "heron_inventory", "exec"), space)
    return [space.get(n) for n in names]


def addin():
    print("1. The add-in sorts the two by the boundary Revit gives")
    source = read("revit", "Heron.Revit.Addin", "RevitRooms.cs")
    code = "\n".join(line for line in source.splitlines() if not line.lstrip().startswith("//"))
    for field in ("roomsRedundant", "spacesRedundant", "areasRedundant", "areasNotEnclosed",
                  "noAreaNotSorted"):
        check('Json.Num("%s"' % field in code, "the reply carries %s" % field)
    check("GetBoundarySegments(options)" in code,
          "a placed room with no area is asked for its boundary")
    check(re.search(r"enclosed == null\)\s*{\s*tally\.NotSorted\+\+", code) is not None
          and re.search(r"enclosed\.Value\)\s*{\s*tally\.Redundant\+\+", code) is not None,
          "a boundary Revit does not give is counted apart, never as either")
    check('Describe(said, "area", areas)' in code, "the sentence covers areas too")


def answer():
    print("2. The chat answer")
    said, groups, _clip = lifted("_rooms_said", "_groups_in_category", "_clip")
    if said is None or groups is None or _clip is None:
        check(False, "heron_inventory.py has _rooms_said, _groups_in_category and _clip")
        return
    full = {"rooms": 10, "roomsUnplaced": 1, "roomsNotEnclosed": 2, "roomsRedundant": 3,
            "spaces": 0, "areas": 4, "areasUnplaced": 0, "areasNotEnclosed": 1,
            "areasRedundant": 0, "noAreaNotSorted": 0,
            "examples": [{"number": "101", "name": "Office", "state": "redundant"}]}
    text = said(full, "Tower")
    line = next((x for x in text.split("\n") if x.strip().startswith("rooms")), "")
    check(re.search(r"1 unplaced +2 not enclosed +3 redundant", line) is not None,
          "each state under its own name: %r" % line)
    line = next((x for x in text.split("\n") if x.strip().startswith("areas")), "")
    check("1 not enclosed" in line, "an area that is not enclosed is counted: %r" % line)
    check("no gap" in text and "older" not in text, "redundant is explained, and no older add-in blamed")
    old = {k: v for k, v in full.items() if "Redundant" not in k and k not in
           ("areasNotEnclosed", "noAreaNotSorted")}
    text = said(old, "Tower")
    check("older" in text and "0 redundant" not in text and "whether an area is enclosed" in text,
          "an add-in that sends no redundant count is said to be older, never printed as 0")
    text = said(dict(full, noAreaNotSorted=2), "Tower")
    check("2 more are placed" in text, "one Revit gave no area or boundary for is said")

    text = groups({"category": "Ducts", "examined": 5, "inAGroup": 0, "inAnAssembly": 2,
                   "mostPlacements": 0, "matched": 2, "elements": []}, "Tower")
    check("2 of the Ducts are in an assembly" in text,
          "elements in an assembly are said, not only searched for: %r" % text.split("\n")[1])


def main():
    addin()
    answer()
    print()
    if FAILURES:
        print("FAIL - %d check(s):" % len(FAILURES))
        for what in FAILURES:
            print("  - " + what)
        return 1
    print("PASS - the three states are told apart in the code. Nothing here ran in Revit.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
