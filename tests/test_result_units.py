#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A card says what unit a number result is in, and the reply converts it to mm,
m2 or m3 in one place - row 5b-1158, the owner's answer on issue #912,
2026-12-03.

    python tests/test_result_units.py

WHAT IT HOLDS
  1. THE CARD CHECKER KNOWS `unit:` - a unit it does not know, or one on a
     need, is a problem; a known one on a provide is not.
  2. ONE PLACE CONVERTS. feet to mm, square feet to m2, cubic feet to m3, each
     labelled with Revit's own figure beside it; a metric unit is labelled and
     never converted; a value that is not a number, and every output with no
     unit, is left exactly as it came; a dictionary's entries are converted
     one by one.
  3. THE CARDS READ FOR IT DECLARE IT - read-room-geometry's area and height,
     read-ceiling-grid's spacings, report-level-elevations' elevations, and
     every length, area, volume and angle the second pass read in its C# -
     and the brain reads them back.
  4. ALL THREE DOORS CONVERT: each hands the card's units to _provides_lines,
     which converts through _in_units.
  5. THE SWEEP RUNS, as a report, and counts every number result.
"""

import io
import os
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))

import heron_fragment as HF                                       # noqa: E402
import heron_fragment_values as VALUES                            # noqa: E402

FAILURES = []


def check(condition, what):
    print("  %s  %s" % ("ok  " if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def contract(provide_unit=None, need_unit=None):
    need = {"name": "doc", "type": "Document"}
    if need_unit:
        need["unit"] = need_unit
    provide = {"name": "area", "type": "double", "role": "result"}
    if provide_unit:
        provide["unit"] = provide_unit
    return {"needs": [need], "provides": [provide]}


def problems_of(data):
    """What heron_fragment's contract check says of one contract."""
    side = getattr(HF, "_check_contract_side", None)
    if side is None:
        return ["no contract check"]
    problems = []
    side("needs", data["needs"], problems, "sample")
    side("provides", data["provides"], problems, "sample")
    return problems


def card_checker():
    print("1. The card checker knows unit:")
    check(isinstance(getattr(HF, "UNITS", None), dict), "heron_fragment names its units")
    check(not [p for p in problems_of(contract("square feet")) if "unit" in p],
          "a known unit on a provide is no problem")
    check([p for p in problems_of(contract("acres")) if "unit" in p],
          "an unknown unit on a provide is one")
    check([p for p in problems_of(contract(need_unit="feet")) if "unit" in p],
          "and a unit on a need is one")


def one_place():
    print("2. One place converts")
    convert = getattr(VALUES, "_in_units", None)
    check(convert is not None, "heron_fragment_values has _in_units")
    if convert is None:
        return
    units = {
        "area": ("square feet", "m²", 0.09290304),
        "height": ("feet", "mm", 304.8),
        "volume": ("cubic feet", "m³", 0.028316846592),
        "lengthMm": ("mm", "mm", None),
        "levels": ("feet", "mm", 304.8),
    }
    provides = {"area": "403.000806001612", "height": "8", "volume": "100",
                "lengthMm": "1200", "unbounded": "False", "levels": "2 entry(ies)",
                "count": "5"}
    entries = {"levels": {"311": "13.1233595800525", "312": "(null)"},
               "other": {"1": "13.1233595800525"}}
    shown, sent = convert(provides, entries, units)
    check(shown["area"].startswith("37.44 m²") and "403.000806001612" in shown["area"],
          "square feet to m2, Revit's figure kept beside it: %s" % shown["area"])
    check(shown["height"].startswith("2438.4 mm"), "feet to mm: %s" % shown["height"])
    check(shown["volume"].startswith("2.832 m³"), "cubic feet to m3: %s" % shown["volume"])
    check(shown["lengthMm"] == "1200 mm", "a metric unit is labelled, never converted")
    check(shown["unbounded"] == "False" and shown["count"] == "5",
          "an output with no unit is left exactly as it came")
    check(shown["levels"] == "2 entry(ies)", "a count line is not a number")
    check(sent["levels"]["311"].startswith("4000 mm") and sent["levels"]["312"] == "(null)",
          "a dictionary's entries are converted one by one, and not-a-number left")
    check(sent["other"]["1"] == "13.1233595800525",
          "an undeclared dictionary is left alone")
    check(provides["area"] == "403.000806001612",
          "and the reply it was handed is not changed in place")
    same, untouched = convert(provides, entries, {})
    check(same is provides and untouched is entries, "no units, nothing done")


def cards_declare():
    print("3. The cards read for it declare it")
    try:
        import heron_brain as BRAIN
    except Exception as exc:                                # noqa: BLE001
        check(False, "heron_brain imports: %s" % exc)
        return
    reader = getattr(BRAIN, "result_units", None)
    check(reader is not None, "the brain reads a card's units")
    if reader is None:
        return
    want = {"read-room-geometry": {"area": "square feet", "height": "feet"},
            "read-ceiling-grid": {"spacingX": "feet", "spacingY": "feet"},
            "report-level-elevations": {"elevations": "feet",
                                        "projectElevations": "feet",
                                        "worstDifference": "feet"},
            # The second pass, 2026-12-03: every number whose unit its C#
            # shows, read one by one (row 5b-1158's "Left").
            "create-levels": {"elevationOf": "feet"},
            "dimension-rooms": {"values": "feet"},
            "maximize-datum-extents": {"lengthsAfter": "feet"},
            "measure-ceiling-height": {"mainHeight": "feet", "heights": "feet"},
            "measure-fitting-area": {"fittingAreas": "square feet",
                                     "grossAreas": "square feet"},
            "measure-perimeter": {"perimeterOf": "mm"},
            "measure-room-dimensions": {"lengths": "feet", "widths": "feet",
                                        "rotations": "degrees",
                                        "areas": "square feet",
                                        "volumes": "cubic feet"},
            "measure-run-quantities": {"lengths": "feet", "areas": "square feet",
                                       "quantitiesMm": "mm", "quantitiesM2": "m2"},
            "report-coverage": {"areaEach": "square feet",
                                "areaTotal": "square feet",
                                "nearestNeighbour": "feet"},
            "report-duct-weight": {"sheetAreas": "square feet", "weights": "kg",
                                   "totalKg": "kg"},
            "report-floor-span-direction": {"spans": "degrees"},
            "report-material-takeoff": {"areas": "square feet",
                                        "volumes": "cubic feet"},
            "report-room-space-data": {"lengths": "feet", "widths": "feet",
                                       "rotations": "degrees",
                                       "areas": "square feet",
                                       "volumes": "cubic feet"},
            "set-view-crop": {"worstGap": "feet"},
            "set-view-crop-to-shape": {"worstGap": "feet"}}
    for folder, names in sorted(want.items()):
        got = dict((name, unit[0]) for name, unit in reader(folder).items())
        check(got == names, "%s declares %s (%s)" % (folder, names, got))
    check(reader("no-such-card") == {}, "a card that cannot be read declares nothing")


def three_doors():
    print("4. All three doors convert through it")
    import heron_tools as SERVER_TOOLS
    text = SERVER_TOOLS.server_text()
    for door in ("revit_change", "revit_read", "revit_show"):
        start = text.find("def %s(" % door)
        end = text.find("\n@server.tool()", start + 1)
        body = text[start:end if end > 0 else len(text)]
        check(start >= 0 and "brain.result_units(folder)" in body,
              "%s hands the card's units to _provides_lines" % door)
    values = io.open(os.path.join(ROOT, "mcp", "server", "heron_fragment_values.py"),
                     encoding="utf-8").read()
    start = values.find("def _provides_lines(")
    check(start >= 0 and "_in_units(provides, entries, units)" in values[start:start + 9000],
          "and _provides_lines converts through _in_units, the one place")


def sweep():
    print("5. The sweep runs, as a report")
    proc = subprocess.run([sys.executable, os.path.join(ROOT, "tools",
                                                        "sweep-result-units.py")],
                          stdout=subprocess.PIPE, stderr=subprocess.PIPE, cwd=ROOT,
                          universal_newlines=True, encoding="utf-8")
    check(proc.returncode == 0 and proc.stdout.startswith("NUMBER RESULTS"),
          "it exits 0 and counts the number results (%s)"
          % (proc.stdout.splitlines() or [proc.stderr])[0])


def main():
    for test in (card_checker, one_place, cards_declare, three_doors, sweep):
        try:
            test()
        except Exception as exc:                            # noqa: BLE001
            check(False, "%s could not run: %s: %s" % (test.__name__,
                                                       type(exc).__name__, exc))
        print()
    if FAILURES:
        print("%d failure(s):" % len(FAILURES))
        for failure in FAILURES:
            print("  - %s" % failure)
        return 1
    print("A number with a declared unit reaches the chat in mm, m2 or m3, labelled.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
