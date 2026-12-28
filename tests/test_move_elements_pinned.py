#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
MOVE_ELEMENTS asks whether an element is pinned BEFORE it moves it.

    python tests/test_move_elements_pinned.py

WHY IT EXISTS - FRAGMENT-ISSUES ROW 5b-2166, ISSUE #1766
---------------------------------------------------------
On 2026-12-03, Revit 2020, a pinned Revit link handed to MOVE_ELEMENTS with an
offset made Revit refuse the whole job at commit - "Can't move pinned
element." - and Heron rolled every element back. The card counted an element
`blocked` only when MoveElement threw, and for a pin it does not.

What this checks, as text (comments removed):

  1. A pin test exists, reads Element.Pinned, and survives a throw.
  2. BOTH move paths - by an offset and to a point - ask it before
     ElementTransformUtils.MoveElement, and a pinned element goes to `pinned`
     and `blocked` and is not moved.
  3. The family block gives a pinned element no lock, plane or group reason.
  4. One finding names the pinned ids, says the rest moved, and gives the way
     to unpin (Modify > Unpin, SET_PIN_STATE).
  5. A member of a group, which Revit 2024 reads as pinned, is named as being in
     its group and never as pinned (version 12).
  6. The card: version at least 9, `pinned` declared `role: refusal`, and the
     pinned negative in tests/cases.yaml.

WHAT IT CANNOT DO
Run the fragment. That Revit reports Pinned on a link, that the other
elements then move, and a pin SAVED in a model are NEEDS REAL REVIT -
NEEDS-CHECKING Group QS, QS12's pinned leg.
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


SKIP = r"if \(isPinned\(element\)\) \{ pinned\.Add\(element\.Id\); blocked\.Add\(element\.Id\); continue; \}"


def main():
    flat = re.sub(r"\s+", " ", strip_comments(read(IMPL)))
    card = read(CARD)
    cases = read(CASES)

    print("1. the pin test")
    test = re.search(r"Func<Element, bool> isPinned = element => \{(.*?)\};", flat)
    check(test is not None, "an isPinned test is declared")
    body = test.group(1) if test else ""
    check("element.Pinned" in body, "it reads Element.Pinned")
    check(re.search(r"catch \(Exception\) \{ return false; \}", body) is not None,
          "an element that throws on Pinned is tried as before, not lost")
    check("var pinned = new List<ElementId>();" in flat, "`pinned` is a list of ids")

    print("2. both move paths ask it before moving")
    offset_loop = re.search(r"var attempted = new List<Element>\(\); foreach \(var element in elements\) "
                            r"\{ (.*?)ElementTransformUtils\.MoveElement\(doc, element\.Id, offset\);", flat)
    check(offset_loop is not None and re.search(SKIP, offset_loop.group(1)) is not None,
          "by an offset: a pinned element is skipped into `pinned` and `blocked` before MoveElement")
    point_loop = re.search(r"var shift = target - from;(.*?)ElementTransformUtils\.MoveElement\(doc, element\.Id, "
                           r"shift\);", flat)
    check(point_loop is not None and re.search(SKIP, point_loop.group(1)) is not None,
          "to a point: a pinned element is skipped into `pinned` and `blocked` before MoveElement")

    print("3. the family block leaves a pinned element to its own finding")
    start = flat.find("if (doc.IsFamilyDocument && blocked.Count > 0)")
    family = flat[start:] if start >= 0 else ""
    check(re.search(r"foreach \(var id in blocked\) \{ if \(pinned\.Contains\(id\)\) continue; "
                    r"var member = doc\.GetElement\(id\);", family) is not None,
          "the group gathering passes over a pinned id")
    check(re.search(r"if \(form == null\) continue; if \(pinned\.Contains\(id\)\) continue;", family) is not None,
          "the sketch-plane test passes over a pinned id")

    print("4. the finding")
    finding = re.search(r"if \(pinned\.Count > 0\) \{(.*?)\} if \(stop != null\) refused = stop;", flat)
    check(finding is not None, "a finding is added when anything is pinned, after every other")
    text = finding.group(1) if finding else ""
    check("PINNED and were not moved" in text and "(id {1}{2})" in text, "it names the pinned ids")
    check("The others were moved as " in text, "it says the rest were moved")
    check("Modify > Unpin" in text and "SET_PIN_STATE" in text, "it gives the way to unpin")

    print("5. a member of a group is not called pinned (version 12)")
    held = (r"if \(isHeldByItsGroup\(element\)\) \{ heldInGroup\.Add\(element\.Id\); blocked\.Add\(element\.Id\); "
            r"continue; \} " + SKIP)
    for path, name in ((offset_loop, "by an offset"), (point_loop, "to a point")):
        check(path is not None and re.search(held, path.group(1)) is not None,
              "%s: the group is asked before the pin, and it goes to `heldInGroup`" % name)
    check("element.GroupId" in flat[flat.find("isHeldByItsGroup ="):flat.find("isHeldByItsGroup =") + 200],
          "it is the element's own group that is asked")
    check(re.search(r"if \(heldInGroup\.Count > 0 .*?IN A GROUP and were not moved.*?UNGROUP_ELEMENTS", flat) is not None,
          "the answer says it is in a group, and what to do")
    check(re.search(r"- name: heldInGroup\n(?:\s*#.*\n)*\s*role: refusal\n\s*type: IList<ElementId>", card) is not None,
          "`heldInGroup` is declared role: refusal, IList<ElementId>")

    print("6. the card follows the code")
    version = re.search(r"^version: (\d+)$", card, re.M)
    check(version is not None and int(version.group(1)) >= 9,
          "the card's version is at least 9 (found %s)" % (version.group(1) if version else "none"))
    check(re.search(r"- name: pinned\n(?:\s*#.*\n)*\s*role: refusal\n\s*type: IList<ElementId>", card) is not None,
          "`pinned` is declared role: refusal, IList<ElementId>")
    negative = cases.split("\nnegative:", 1)[1] if "\nnegative:" in cases else ""
    check("row 5b-2166" in negative and "PINNED" in negative and "NOT\n      refused as a whole" in negative,
          "cases.yaml's negative: the pinned link reported, the rest moved, the job not refused")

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
