#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
MOVE_ELEMENTS, in a family: a form that did not move because it is inside a
model group is told so - never sent to unlock a reference plane.

    python tests/test_move_elements_group.py

WHY IT EXISTS - FRAGMENT-ISSUES ROW 5b-2150 (issue #1727)
---------------------------------------------------------
On 2026-12-03, on Revit 2020, two extrusions inside a model group in a family
did not move 100 mm sideways, and version 6 of
brain/fragments/move-elements/impl/any/fragment.cs said they were most likely
held by a lock to a reference plane. Nothing was locked: on a copy saved
before the group was made the same move moved both. Version 6 sorted each
blocked form only by the plane it is sketched on; `GroupId` was read nowhere.

WHAT IT CHECKS, AS TEXT (comments removed first, so a rule only described in
words does not count)
  1. THE GROUP IS READ: in the family block, each blocked element's GroupId is
     compared with InvalidElementId and the member gathered under its group.
  2. A GROUP MEMBER SKIPS THE PLANE TEST: the loop that sorts forms by their
     sketch plane passes over a grouped id, so no lock or sketch-plane
     finding is given for it.
  3. THE FINDING NAMES THE GROUP AND THE WAY OUT: one finding per group, with
     the group's name and id, UNGROUP_ELEMENTS and "move the whole group".
  4. THE CARD FOLLOWS THE CODE: version at least 8, and tests/cases.yaml has
     the grouped negative case with no lock wording.

WHAT IT CANNOT DO
Run the fragment. That Revit reports GroupId on a form inside a family's model
group, the reply's wording on a real family, and the ungrouped positive are
NEEDS REAL REVIT - NEEDS-CHECKING Group QS, QS15. A green run here means the
rule is written, not that it has been seen to work.
"""

import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CARD_DIR = os.path.join(ROOT, "brain", "fragments", "move-elements")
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
    code = strip_comments(read(IMPL))
    flat = re.sub(r"\s+", " ", code)
    card = read(CARD)
    cases = read(CASES)

    start = flat.find("if (doc.IsFamilyDocument && blocked.Count > 0)")
    family = flat[start:] if start >= 0 else ""
    check(start >= 0, "the family block for blocked elements is there")

    print("1. the group is read")
    check(re.search(r"\.GroupId\.Equals\(ElementId\.InvalidElementId\)\) continue;", family)
          is not None, "each blocked element's GroupId is compared with InvalidElementId")
    check(re.search(r"inGroup\[member\.GroupId\] = members", family) is not None
          and "grouped.Add(id)" in family,
          "a member is gathered under its group and remembered as grouped")

    print("2. a group member skips the plane test")
    plane_loop = re.search(r"foreach \(var id in blocked\) \{ if \(grouped\.Contains\(id\)\) continue; "
                           r"var form = doc\.GetElement\(id\) as GenericForm;", family)
    check(plane_loop is not None, "the sketch-plane loop passes over a grouped id first")

    print("3. the finding names the group and the way out")
    group_finding = re.search(r"foreach \(var groupId in groupOrder\) \{(.*?)findings\.Add\((.*?)\);",
                              family)
    check(group_finding is not None, "one finding is added for each group")
    if group_finding:
        text = group_finding.group(1) + group_finding.group(2)
        check("as Group" in text and "GroupType.Name" in text, "the group is read for its name")
        check("inside the model group" in text and "(id {3})" in text,
              "the finding says inside the model group, with its id")
        check("UNGROUP_ELEMENTS" in text and "move the whole group" in text,
              "the finding gives UNGROUP_ELEMENTS and moving the whole group")
        check("reference plane" not in text and "lock" not in text,
              "the group finding says nothing of a lock or a reference plane")

    print("4. the card follows the code")
    version = re.search(r"^version: (\d+)$", card, re.M)
    check(version is not None and int(version.group(1)) >= 8,
          "the card's version is at least 8 (found %s)" % (version.group(1) if version else "none"))
    negative = cases.split("\nnegative:", 1)[1] if "\nnegative:" in cases else ""
    check("members of one model group" in negative and "NO \"lock to a" in negative,
          "cases.yaml's negative: a grouped form gets the group finding, no lock wording")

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
