#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
MOVE_ELEMENTS moves a label, reads a text note back, and takes a 0.5 mm nudge.

    python tests/test_move_elements_labels_text.py

WHY IT EXISTS - FRAGMENT-ISSUES ROWS 5b-2311, 5b-2307, 5b-2308
---------------------------------------------------------------
On 2026-12-20, Revit 2024, in a title block family, version 9 of the card:

  5b-2311  refused a label (a TextElement with a label type, Category empty)
           as a mistyped id - NOTHING CHANGED, `notModelElements` [2904];
  5b-2307  answered every text note it moved "could not be read back";
  5b-2308  refused a 0.5 mm offset as zero, because one 1 mm value was both
           the zero refusal and the read-back tolerance.

What this checks, as text (comments removed), and as arithmetic:

  1. In a family document a TextElement with no category is let through like
     a form or a line - and only there, and nothing else is widened.
  2. `probe` reads TextElement.Coord before it asks for a Location.
  3. Three values where version 9 had one: a 0.01 mm floor for the refusal,
     a read-back tolerance of a tenth of the move (never over 1 mm), and the
     1 mm "arrived" test to a point, unchanged. The offset path compares with
     the read-back tolerance, the point path with the point tolerance.
  4. The read-back, worked in Python with the card's own numbers: a 0.5 mm
     move that arrived is `moved`, one that did not is `blocked`, 0.005 mm is
     refused, and a 200 mm move is read against 1 mm as before.
  5. The card: version at least 10, DRAFT (or PROVEN on a proof that saw
     version 10), and the three rows in tests/cases.yaml, positive and negative.

WHAT IT CANNOT DO
Run the fragment. That MoveElement moves a label, that a label's and a text
note's Coord change by exactly the offset, and what Category a label reads on
other releases are NEEDS REAL REVIT - NEEDS-CHECKING Group QS, QS16 to QS18.
"""

import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CARD_DIR = os.path.join(ROOT, "brain", "fragments", "move-elements")
IMPL = os.path.join(CARD_DIR, "impl", "any", "fragment.cs")
CARD = os.path.join(CARD_DIR, "fragment.yaml")
CASES = os.path.join(CARD_DIR, "tests", "cases.yaml")

MM_PER_FOOT = 304.8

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


def number(flat, name):
    """The value `var name = a / b;` gives, in feet, or None."""
    found = re.search(r"var %s = ([0-9.]+) / ([0-9.]+);" % re.escape(name), flat)
    return float(found.group(1)) / float(found.group(2)) if found else None


def classify(was, now, offset, tolerance):
    """The offset path's read-back, as the card writes it (one axis is enough)."""
    travelled = abs(now - was)
    if travelled < tolerance:
        return "blocked"
    if travelled > abs(offset) + tolerance:
        return "unverified"
    if abs(now - (was + offset)) > tolerance:
        return "partly"
    return "moved"


def main():
    flat = re.sub(r"\s+", " ", strip_comments(read(IMPL)))
    card = read(CARD)
    cases = read(CASES)

    print("1. a label in a family is not a mistyped id (row 5b-2311)")
    guard = re.search(r"else if \(element\.Category == null && !\(inFamily && \((.*?)\)\)\) "
                      r"notModelElements\.Add\(element\.Id\);", flat)
    check(guard is not None, "the no-category refusal is still there, with its family exception")
    kinds = sorted(k.strip() for k in (guard.group(1) if guard else "").split("||"))
    check(kinds == ["element is CurveElement", "element is GenericForm", "element is TextElement"],
          "the family exception is a form, a line or a TextElement - nothing else (found %s)" % kinds)
    check(re.search(r"if \(element is ElementType \|\| element is Family\) notModelElements\.Add", flat)
          is not None, "a type and a family are still refused in every document")

    print("2. a text note and a label are read back by their Coord (row 5b-2307)")
    probe = flat.find("Func<Element, XYZ> probe")
    text = re.search(r"var text = e as TextElement; if \(text != null\) \{ try \{ return text\.Coord; \} "
                     r"catch \{ return null; \} \}", flat)
    location = flat.find("e.Location as LocationPoint", probe)
    check(text is not None and probe >= 0 and probe < text.start() < location,
          "the probe reads TextElement.Coord, inside a try, before it asks for a Location")

    print("3. three values, where version 9 had one (row 5b-2308)")
    smallest = number(flat, "smallestMove")
    point = number(flat, "pointTolerance")
    check(smallest is not None and abs(smallest * MM_PER_FOOT - 0.01) < 1e-12,
          "the smallest move is 0.01 mm")
    check(point is not None and abs(point * MM_PER_FOOT - 1.0) < 1e-12,
          "to a point, arrived is still within 1 mm")
    check("var askedLength = offset == null ? 0.0 : offset.GetLength();" in flat
          and "var tolerance = Math.Min(pointTolerance, askedLength / 10.0);" in flat,
          "the read-back tolerance is a tenth of the move, never more than 1 mm")
    check("else if (askedLength < smallestMove) {" in flat,
          "a move is refused as zero only under the smallest move")
    check("else if (askedLength >= smallestMove) stop = \"An offset AND a point" in flat,
          "an offset of the smallest move or more, with a point, is two answers to where")
    check("The offset is zero - under 0.01 mm in every direction" in flat
          and "under a millimetre in every direction" not in flat,
          "the refusal says 0.01 mm, and still opens \"The offset is zero\" (QS10 quotes it)")
    check("if (shift.GetLength() < pointTolerance) continue;" in flat
          and "after.Point.DistanceTo(target) < pointTolerance" in flat,
          "to a point compares with the 1 mm point tolerance, unchanged")
    check("if (now.DistanceTo(was) < tolerance) blocked.Add(element.Id);" in flat
          and "else if (now.DistanceTo(was + offset) > tolerance) partly++;" in flat,
          "the offset path compares with the read-back tolerance")
    check(not re.search(r"offset\.GetLength\(\) (<|>=) tolerance", flat),
          "nothing still refuses or splits by the read-back tolerance")

    print("4. the read-back, worked with the card's own numbers")
    if smallest is None or point is None:
        check(False, "the values could not be read, so nothing was worked")
    else:
        def tol(mm):
            return min(point, (mm / MM_PER_FOOT) / 10.0)
        half = 0.5 / MM_PER_FOOT
        check(half >= smallest, "0.5 mm is not refused as zero (version 9 refused it)")
        check(0.25 / MM_PER_FOOT >= smallest, "0.25 mm is not refused as zero")
        check(0.005 / MM_PER_FOOT < smallest, "0.005 mm IS refused as zero - the floor did not go away")
        check(tol(0.5) < half, "the read-back tolerance for 0.5 mm is smaller than the move")
        check(classify(0.0, half, half, tol(0.5)) == "moved", "a 0.5 mm move that arrived is `moved`")
        check(classify(0.0, 0.0, half, tol(0.5)) == "blocked",
              "a 0.5 mm move that did not happen is `blocked`, never `moved`")
        check(classify(0.0, half / 2, half, tol(0.5)) == "partly", "half of a 0.5 mm move is `partly`")
        check(classify(0.0, half, half, point) == "blocked",
              "(why it changed: against version 9's 1 mm, a 0.5 mm move that ARRIVED reads `blocked`)")
        check(abs(tol(200.0) - point) < 1e-15 and abs(tol(10.0) - point) < 1e-15,
              "a move of 10 mm or more is read against 1 mm, as version 9 read it")

    print("5. the card follows the code")
    version = re.search(r"^version: (\d+)$", card, re.M)
    check(version is not None and int(version.group(1)) >= 10,
          "the card's version is at least 10 (found %s)" % (version.group(1) if version else "none"))
    status = re.search(r"^heron-status: (\w+)$", card, re.M)
    proved = re.search(r"^proof:\s*\n\s+date:\s*'?(\d{4}-\d{2}-\d{2})", card, re.M)
    check(status is not None and (status.group(1) == "DRAFT"
                                  or (status.group(1) == "PROVEN" and proved is not None
                                      and proved.group(1) >= "2026-12-20")),
          "the card is DRAFT, or PROVEN on a proof that saw version 10 (2026-12-20 or later)")
    positive, _, negative = cases.partition("\nnegative:")
    check(all(row in positive for row in ("5b-2311", "5b-2307", "5b-2308")),
          "cases.yaml's positive holds the label, the text note and the 0.25 mm nudge")
    check("0.005,0,0" in negative and "under 0.01" in negative and "5b-2311" in negative,
          "cases.yaml's negative: 0.005 mm refused, and no-category elements other than text still refused")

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
