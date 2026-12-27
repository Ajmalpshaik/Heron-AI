#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The tools that make and edit building elements: a right count, a real reason
for a refusal, and never half a change.

    python tests/test_building_tools_say_why.py

WHY IT EXISTS - issues #2121 (row 5b-2341), #2158, #2172, #2186 and the
create-toposolid part of row 5b-2331.

WHAT IT CHECKS, AS TEXT (comments removed first, so a rule only described in
words does not count): the one line in each fragment.cs that the fix turns on,
that the old line is gone, that a new output is in the card's contract, and
that a card whose C# moved is not still called proven on the old proof unless
the proof's fingerprint has been written again. The bearing pattern of
CREATE_PROPERTY_LINE is taken out of the C# and RUN.

WHAT IT CANNOT DO
Run a fragment. What Revit does with any of these is NEEDS REAL REVIT.
"""

import os
import re
import sys

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
# A second folder of the same shape may be named, to see these checks fail on
# older code:  python tests/test_building_tools_say_why.py <folder>
BASE = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else ROOT
FRAGMENTS = os.path.join(BASE, "brain", "fragments")

failures = []
passes = [0]


def check(ok, what):
    print("  %-5s %s" % ("ok" if ok else "FAIL", what))
    if ok:
        passes[0] += 1
    else:
        failures.append(what)


def read(*parts):
    with open(os.path.join(FRAGMENTS, *parts), encoding="utf-8") as handle:
        return handle.read()


def code(name):
    """The C# with its comments out and its spacing flattened."""
    text = read(name, "impl", "any", "fragment.cs")
    text = re.sub(r"(?m)^\s*//.*$", "", text)
    text = re.sub(r"(?m)\s+//\s.*$", "", text)
    return re.sub(r"\s+", " ", text)


def card(name):
    return read(name, "fragment.yaml")


# name: (version, [must be in the code], [must NOT be in the code], [new outputs])
RULES = {
    "create-toposolid": (2, ["level.ProjectElevation"], ["level.Elevation"], []),
    "create-wall": (4, ["catch (Exception notBuilt)", "notBuilt.Message"],
                    ["catch { refused++; }"], []),
    "place-line-based-family": (2, ["catch (Exception notPlaced)", "notPlaced.Message"], ["PLACE_STRUCTURAL_FAMILY"], []),
    "cope-framing": (2, ["Revit gives it no box", "Revit would not cope it", "it does not read back"],
                     ["if (box == null) continue;"], []),
    "merge-parts": (2, ["testFailed = ex.Message", "made no merged part", "!parts.Contains(element.Id)"], [], []),
    "offset-part-faces": (2, ["ex.Message"], [], []),
    "paint-faces": (2, ["ex.Message", "IsPainted"], [], []),
    "disallow-join": (2, ["knownEnd", "refusedWhy"], [], ["refusedWhy"]),
    "attach-walls": (2, ["RemoveAttachment(id, location); attempt.Commit();",
                         "attempt.RollBack(); throw;", "Nothing was taken off this wall"],
                     ["RemoveAttachment(id)"], []),
    "create-property-line": (3, [], [], []),
    # What each does with a refused value is RUN in tests/test_railing_all_or_nothing.py.
    "set-railing-type": (5, ["new SubTransaction(doc)", "attempt.RollBack()", "attempt.Commit()"],
                         ["Anything set before the refusal"], []),
    "edit-railing": (3, ["new SubTransaction(doc)", "attempt.RollBack()", "attempt.Commit()"],
                     ["+ (wrong.Count > 0 ?"], []),
    "edit-curtain-grid-segments": (2, ["if (!already(existingHit))", "if (!already(skippedHit))",
                                       "!curtainWalls.Any(w => w.Id == asWall.Id)"], [], []),
    "create-from-room-boundaries": (4, ["if (!seen.Add(room.Id)) continue;"], [], []),
    "place-path-reinforcement": (2, ["faceParameter.Set(wasFace)", "IT COULD NOT BE REMOVED"], [], []),
    "snap-to-grid": (2, ["problem = string.Format("], [], ["problem"]),
    "change-element-type": (4, ["replacedBy = element.ChangeTypeId(wantedTypeId)",
                                "doc.GetElement(replacedBy)", "if (!element.IsValidObject) { alreadyGone++; continue; }"],
                            ["if (element.GetTypeId() == wantedTypeId) changed++;"], []),
    "set-element-level": (5, ["BuiltInParameter.LEVEL_PARAM", "FLOOR_HEIGHTABOVELEVEL_PARAM",
                              ".ProjectElevation", "refusedWhy",
                              "(shownElevationOf(columnBase.AsElementId())",
                              "(shownElevationOf(columnTop.AsElementId())"],
                          ["newLevel.Elevation", "oldLevel.Elevation", "newTop.Elevation"], ["refusedWhy"]),
    "place-hosted-family": (6, ["the wall there is CURVED"], [], []),
    "flip-elements": (5, ["nothingAsked", "NOTHING WAS CHANGED"], [], ["problem"]),
    "mirror-elements": (3, ["notMirrored.Add(", "notChecked.Add(",
                            # row 5b-2375: said beside `degenerate`, which stays.
                            'degenerate = true; findings.Add("NOTHING WAS MIRRORED. The mirror line needs two '
                            'different points'], ["mirrored = ids.Count"],
                        ["notMirrored", "notChecked", "findings"]),
    "replace-material": (4, ["layersChanged += took;", "sameMaterial", "!seen.Add(element.Id)) continue;"], ["layersChanged += touched;"], []),
    "set-element-phase": (2, ["refusedWhy", "ex.Message"], [], ["refusedWhy"]),
    "add-datum-leaders": (2, ["no bubble shown at either end"], [], []),
    "dimension-rooms": (2, ["knownMode", "mode == \"finish\"", "refusedWhy +="], [], ["problem", "refusedWhy"]),
}

for name in sorted(RULES):
    version, wanted, unwanted, outputs = RULES[name]
    print(name)
    text, yaml = code(name), card(name)
    for line in wanted:
        check(line in text, "%s: the code has  %s" % (name, line))
    for line in unwanted:
        check(line not in text, "%s: the code no longer has  %s" % (name, line))
    provides = yaml.partition("\n  provides:")[2].partition("\nproof")[0]
    for output in outputs:
        check("- name: %s\n" % output in provides, "%s: the card provides %s" % (name, output))
    found = re.search(r"(?m)^version: (\d+)$", yaml)
    check(found and int(found.group(1)) >= version, "%s: version %d or later" % (name, version))
    check("version %d (" % version in read(name, "tests", "cases.yaml").lower(),
          "%s: tests/cases.yaml has version %d's case" % (name, version))

print("no card is still called proven on the proof of older code")
sys.path.insert(0, os.path.join(ROOT, "brain"))
import heron_fragment  # noqa: E402

for name in sorted(RULES):
    # The folder's own root: a fingerprint takes in the file's path below it.
    frag = heron_fragment.load(os.path.join(FRAGMENTS, name), root=BASE)
    stale = frag.proof_is_stale()
    check(frag.status != "PROVEN" or not stale,
          "%s is %s and its proof is of %s code" % (name, frag.status, "older" if stale else "this"))

print("set-element-level: the elevation Revit shows is for words, never for a sum")
check(code("set-element-level").count("level.Elevation") == 1,
      "Level.Elevation is read once, in shownElevationOf")

print("flip-elements: hand and facing may be left out")
for needed in ("flipHand", "flipFacing"):
    block = card("flip-elements").partition("- name: %s\n" % needed)[2].partition("- name:")[0]
    check("optional: true" in block, "%s is optional" % needed)

print("create-property-line: the bearings it reads")
pattern = re.search(r'"(\^\(\[NS\]\).*?\$)"', read("create-property-line", "impl", "any", "fragment.cs"))
check(pattern is not None, "the bearing pattern is found in the C#")
if pattern:
    # The C# string's own escapes undone. Python and .NET write the condition
    # "if group 3 was read" the same way.
    bearing = re.compile(re.sub(r"\\u([0-9A-Fa-f]{4})", lambda m: chr(int(m.group(1), 16)),
                                pattern.group(1).replace('\\"', '"').replace("\\\\", "\\")))
    for typed, parts in (
            ("N45\u00b030'E", ("N", "45", "30", None, "E")),
            ("N45d30mE", ("N", "45", "30", None, "E")),
            ("N45\u00b0E", ("N", "45", None, None, "E")),
            ("N45E", ("N", "45", None, None, "E")),
            ("S 12.5 W", ("S", "12.5", None, None, "W")),
            ("N45-30-15E", ("N", "45", "30", "15", "E")),
            ("N45\u00b030'15\"E", ("N", "45", "30", "15", "E")),
            ("N 45 30 15 E", ("N", "45", "30", "15", "E")),
            ("N45d30m15sE", ("N", "45", "30", "15", "E")),
            # Read before the fix whatever the mark says, so read still.
            ("N45\"E", ("N", "45", None, None, "E")),
            ("N45-30\"E", ("N", "45", "30", None, "E"))):
        got = bearing.match(typed)
        check(got is not None and got.groups() == parts, "%s is read as %s" % (typed, parts))
    for typed in ("N45d30'15'E", "N45d30'15mE", "N45d30'15dE", "N45d30dE",
                  "N45'E", "45E", "N45X", "E45N"):
        check(bearing.match(typed) is None, "%s is refused" % typed)

print("")
if failures:
    print("%d FAILED of %d:" % (len(failures), len(failures) + passes[0]))
    for what in failures:
        print("  - " + what)
    sys.exit(1)
print("all %d checks pass" % passes[0])
