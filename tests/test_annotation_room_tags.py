#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   14
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
`revit_annotation` counts room, space and area tags - row 5b-2141, issue #1687.

    python tests/test_annotation_room_tags.py

Room, space and area tags are SpatialElementTags, not IndependentTags. Until
this row the add-in's `list_annotation` counted `tags` and `tagsWithNoHost`
over IndependentTag only, so a plan whose only tags were room tags answered
"0 tag(s)" and an orphaned room tag was never found.

WHAT IT READS. RevitAnnotation.cs as text, and the chat answer's tag words,
`_annotation_tags` in mcp/server/heron_inventory.py, lifted out by its source
so the MCP SDK is not needed.

WHAT IT CANNOT SAY. Nothing about Revit. No tag is read here, so a pass proves
no count - the run is owed in NEEDS-CHECKING (Group named on row 5b-2141).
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


def code_only(source):
    """C# with its comment lines taken out, so a comment cannot pass a check."""
    source = re.sub(r"/\*.*?\*/", "", source, flags=re.S)
    return "\n".join(line for line in source.splitlines()
                     if not line.lstrip().startswith("//"))


def addin():
    print("1. The add-in counts room, space and area tags")
    code = code_only(read("revit", "Heron.Revit.Addin", "RevitAnnotation.cs"))
    check("OfClass(typeof(SpatialElementTag))" in code,
          "collects SpatialElementTag - the class room, space and area tags share")
    for kind in ("RoomTag", "SpaceTag", "AreaTag"):
        check(re.search(r"is\s+[\w.]*\b%s\b" % kind, code) is not None,
              "sorts out the %s" % kind)
    for field in ("roomTags", "spaceTags", "areaTags", "tagsAll", "tagsCounted"):
        check('Json.%s("%s"' % ("Str" if field == "tagsCounted" else "Num", field) in code,
              "the reply carries %s" % field)
    check(re.search(r"IsOrphan\(\s*SpatialElementTag\b", code) is not None
          and re.search(r"IsOrphan\(spatialTag\)\)\s*orphanTags\+\+", code) is not None,
          "an orphaned room, space or area tag counts in tagsWithNoHost")
    check(re.search(r"Reads\(dimensions,\s*overridden,\s*allTags", code) is not None,
          "the reads sentence counts every tag, not element tags alone")


def tag_words():
    source = read("mcp", "server", "heron_inventory.py")
    tree = ast.parse(source)
    node = next((n for n in tree.body
                 if isinstance(n, ast.FunctionDef) and n.name == "_annotation_tags"), None)
    if node is None:
        check(False, "heron_inventory.py has _annotation_tags")
        return None
    space = {}
    exec(compile(ast.Module(body=[node], type_ignores=[]), "heron_inventory", "exec"), space)
    return space["_annotation_tags"]


def answer():
    print("2. The chat answer says which tags it counted")
    words = tag_words()
    if words is None:
        return
    new = words({"tags": 3, "roomTags": 12, "spaceTags": 0, "areaTags": 2,
                 "tagsAll": 17})
    check(new.startswith("17 tag(s)"), "the total is every tag: %r" % new)
    check("3 element" in new and "12 room" in new and "2 area" in new,
          "and each kind is named")
    rooms_only = words({"tags": 0, "roomTags": 5, "spaceTags": 0, "areaTags": 0,
                        "tagsAll": 5})
    check(not rooms_only.startswith("0 "),
          "a plan with only room tags does not answer 0: %r" % rooms_only)
    old = words({"tags": 9})
    check("not counted" in old and "older" in old,
          "an older add-in's count is named as element tags only: %r" % old)


def main():
    addin()
    answer()
    print()
    if FAILURES:
        print("FAIL - %d check(s):" % len(FAILURES))
        for what in FAILURES:
            print("  - " + what)
        return 1
    print("PASS - room, space and area tags are counted in the code. Nothing here "
          "ran in Revit.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
