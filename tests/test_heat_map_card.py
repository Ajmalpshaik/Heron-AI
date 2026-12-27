#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The heat map keeps what was measured on Revit 2024 on 2026-12-27 (row 5b-2463).

    python tests/test_heat_map_card.py

Each of these was wrong once in Revit and showed no error in the code:
  1. red was the LOWEST value and blue the highest - Revit's own default colours;
  2. a face read before the result is registered, or read with the view set, is
     dead when it is painted, and a duct's is refused by its reference;
  3. a dry run left its colours in the view, and lost a map it cleared.

WHAT IT CANNOT DO: see a picture. It reads the card's code with its comments
taken out. The runs are in NEEDS-CHECKING group UN.
"""

import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CARD = os.path.join(ROOT, "brain", "fragments", "show-analysis-heatmap")
FAILURES = []


def check(ok, what):
    print("  %-5s %s" % ("ok" if ok else "FAIL", what))
    if not ok:
        FAILURES.append(what)


def read(*parts):
    with io.open(os.path.join(CARD, *parts), encoding="utf-8") as handle:
        return handle.read()


def colour(code, setting):
    """The three numbers of the colour `setting` is given, through its name."""
    given = re.search(r"\.%s = (\w+);" % setting, code)
    made = given and re.search(r"var %s = new Color\((\d+), (\d+), (\d+)\);" % given.group(1), code)
    return tuple(int(n) for n in made.groups()) if made else None


def main():
    code = "\n".join(line.split("//", 1)[0] for line in read("impl", "any", "fragment.cs").splitlines())

    print("1. The colours")
    low, high = colour(code, "MinColor"), colour(code, "MaxColor")
    check(low == (0, 0, 255), "the lowest value is blue (%s)" % (low,))
    check(high == (255, 0, 0), "the highest value is red (%s)" % (high,))
    check("same(its.MinColor, lowest) && same(its.MaxColor, highest)" in code,
          "a display style already in the project is used only when it has those two")
    check("Blue is the lowest and red the highest." in code, "and the reply says which is which")

    print("2. The faces")
    registered = code.find("manager.RegisterResult(")
    check(0 < registered < code.find("solidsOf(element, false)"),
          "the faces that are painted are read after the result is registered")
    check("if (asTheViewDrawsIt) options.View = view;" in code, "and without the view")
    added = re.findall(r"AddSpatialFieldPrimitive\(([^)]*)\)", code)
    check(added == ["piece.Item1, piece.Item2"],
          "a face goes in by itself, never by its reference (%s)" % added)

    print("3. The dry run")
    line = re.search(r'^no-dry-run: "(.+)"$', read("fragment.yaml"), re.M)
    check(line is not None and "earlierMap=clear" in line.group(1),
          "the card refuses one, and says what to do instead")

    if FAILURES:
        print("\n%d failure(s)." % len(FAILURES))
        return 1
    print("\nAll of it holds. NONE OF THIS IS A RUN IN REVIT.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
