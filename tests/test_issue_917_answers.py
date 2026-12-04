#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   7
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The owner's answers on issue #917, held in the three cards' C#. Runs without
Revit.

    python tests/test_issue_917_answers.py

WHAT HAPPENED
-------------
On 2026-12-03 Ajmal PS accepted every recommendation of the "Q2" comment on
issue #917. Five of them change a card:

  row 5b-1126  MOVE_ELEMENTS moved a Revit link 5000 mm and answered "moved 0,
               unverified 1" - a link's place is its transform, not its
               Location. Read a link or an import back by its transform.
  row 5b-1828  MOVE_ELEMENTS moved an elevation marker and could not read it
               back. Read the marker's box in a plan view.
  row 5b-1800  MOVE_ELEMENTS to a point called a tag "positioned by a curve".
               Name the tag and point to MOVE_ANNOTATION.
  row 5b-2026  MOVE_ANNOTATION moved 61 pieces of furniture. Refuse a model
               element and name MOVE_ELEMENTS.
  row 5b-211   PLACE_FAMILY_INSTANCES put a door in free-standing at a point
               on a wall and reported success. Refuse a wall-hosted family and
               name PLACE_HOSTED_FAMILY.

WHAT THIS HOLDS
---------------
Each answer is in the card's C# (comments and strings blanked where the claim
is about code), the card's version moved, a card whose C# moved is DRAFT, a new
output is declared in the contract, and the card's cases hold the case that
fails on the old code.

WHAT THIS DOES NOT PROVE: that Revit gives a link's transform, a marker's plan
box or a family's Host setting as expected, or that any sentence appears in a
real run. That is NEEDS-CHECKING Group QS (QS12 to QS14), RY and RX.
"""

import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CARDS = os.path.join(ROOT, "brain", "fragments")

FAILURES = []


def check(condition, what):
    print("  %s  %s" % ("ok  " if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def read(*parts):
    try:
        return io.open(os.path.join(CARDS, *parts), encoding="utf-8").read()
    except (IOError, OSError):
        return ""


def code(text):
    """C# with comments and string literals blanked."""
    text = re.sub(r"/\*.*?\*/", " ", text, flags=re.S)
    text = re.sub(r'@"(?:[^"]|"")*"', '""', text)
    text = re.sub(r'"(?:\\.|[^"\\\n])*"', '""', text)
    return re.sub(r"//[^\n]*", "", text)


def version_of(yaml_text):
    found = re.search(r"^version:\s*(\d+)\s*$", yaml_text, re.M)
    return int(found.group(1)) if found else -1


def status_of(yaml_text):
    found = re.search(r"^heron-status:\s*(\S+)\s*$", yaml_text, re.M)
    return found.group(1) if found else ""


def draft_or_proven_again(yaml_text):
    """DRAFT, or PROVEN again on a proof signed on 2026-12-03 or later - the
    night run that re-ran these cards on the code as it now is."""
    if status_of(yaml_text) == "DRAFT":
        return True
    proved = re.search(r"^proof:\s*\n\s+date:\s*'?(\d{4}-\d{2}-\d{2})", yaml_text, re.M)
    return (status_of(yaml_text) == "PROVEN" and proved is not None
            and proved.group(1) >= "2026-12-03")


def provides(yaml_text, name):
    return re.search(r"^\s+- name:\s*%s\s*$" % re.escape(name), yaml_text, re.M) is not None


def move_elements():
    print("MOVE_ELEMENTS - rows 5b-1126, 5b-1828, 5b-1800")
    source = read("move-elements", "impl", "any", "fragment.cs")
    yaml_text = read("move-elements", "fragment.yaml")
    cases = read("move-elements", "tests", "cases.yaml")
    bare = code(source)
    check(bool(source), "the card's C# is there")

    probe = bare.find("Func<Element, XYZ> probe")
    location = bare.find("e.Location as LocationPoint", probe)
    link = re.search(r"if\s*\(\s*e\s+is\s+RevitLinkInstance\s*\|\|\s*e\s+is\s+ImportInstance\s*\)", bare)
    check(link is not None and probe >= 0 and probe < link.start() < location,
          "5b-1126: the probe takes a link or an import before it asks for a Location")
    check(re.search(r"\(\s*\(\s*Instance\s*\)\s*e\s*\)\s*\.\s*GetTotalTransform\(\)\s*\.\s*Origin", bare)
          is not None,
          "5b-1126: and reads it by its total transform's origin")

    marker = re.search(r"var\s+marker\s*=\s*e\s+as\s+ElevationMarker\s*;", bare)
    check(marker is not None and probe < marker.start() < location,
          "5b-1828: the probe takes an elevation marker before it asks for a Location")
    check(re.search(r"OfClass\(\s*typeof\(\s*ViewPlan\s*\)\s*\)", bare) is not None
          and re.search(r"marker\s*\.\s*get_BoundingBox\(\s*plan\s*\)", bare) is not None
          and "IsTemplate" in bare,
          "5b-1828: it is read by its box in a plan view, never a template")
    check(re.search(r"markerViews\s*\.\s*TryGetValue\(", bare) is not None
          and re.search(r"markerViews\s*\[\s*marker\.Id\s*\]\s*=", bare) is not None,
          "5b-1828: the plan is chosen once per marker, so before and after are read in one view")

    tag_branch = re.search(r"else\s+if\s*\(\s*element\s+is\s+IndependentTag\s*\|\|\s*element\s+is\s+"
                           r"SpatialElementTag\s*\)\s*tagsNotMoved\.Add\(", bare)
    curve_branch = re.search(r"else\s+noLocationPoint\.Add\(\s*element\.Id\s*\)", bare)
    check(tag_branch is not None and curve_branch is not None
          and tag_branch.start() < curve_branch.start(),
          "5b-1800: to a point, a tag goes to tagsNotMoved before anything falls to noLocationPoint")
    check("MOVE_ANNOTATION puts a tag at a point" in source,
          "5b-1800: the finding names MOVE_ANNOTATION as the card that puts a tag at a point")
    check(provides(yaml_text, "tagsNotMoved"), "5b-1800: tagsNotMoved is declared in the contract")

    check(version_of(yaml_text) >= 7, "the card is version 7 or later: its C# moved")
    # Version 7 is of 2026-12-03; a proof dated that day or later saw it.
    proved = re.search(r"^proof:\s*\n\s+date:\s*'?(\d{4}-\d{2}-\d{2})", yaml_text, re.M)
    check(status_of(yaml_text) == "DRAFT"
          or (status_of(yaml_text) == "PROVEN" and proved is not None
              and proved.group(1) >= "2026-12-03"),
          "the card is DRAFT, or PROVEN on a proof that saw version 7 (2026-12-03 or later)")
    check("5b-1126" in cases and "5b-1828" in cases and "5b-1800" in cases,
          "the card's cases hold the three version-7 cases")


def move_annotation():
    print("MOVE_ANNOTATION - row 5b-2026")
    source = read("move-annotation", "impl", "any", "fragment.cs")
    yaml_text = read("move-annotation", "fragment.yaml")
    cases = read("move-annotation", "tests", "cases.yaml")
    bare = code(source)
    check(bool(source), "the card's C# is there")

    check(re.search(r"element\.Category\.CategoryType\s*==\s*CategoryType\.Model\s*\)\s*"
                    r"modelElements\.Add\(", bare) is not None,
          "an element in a model category is gathered as a model element")
    check(re.search(r"element\.ViewSpecific", bare) is not None,
          "an element drawn in one view (a detail item) is not counted as one")
    refusal = re.search(r"else\s+if\s*\(\s*modelElements\.Count\s*>\s*0\s*\)", bare)
    first_move = bare.find("putAt(element, target)")
    check(refusal is not None and first_move > refusal.start(),
          "the refusal comes before anything is moved")
    check("MOVE_ELEMENTS moves a model element" in source and "NOTHING WAS MOVED" in source,
          "the refusal names MOVE_ELEMENTS and says nothing was moved")
    check(provides(yaml_text, "modelElements"), "modelElements is declared in the contract")
    check(version_of(yaml_text) >= 4, "the card is version 4 or later: its C# moved")
    check(draft_or_proven_again(yaml_text),
          "the card is DRAFT: its PROVEN v3 proof no longer describes it - or PROVEN again on version 4")
    check("modelElements" in cases and "furniture" in cases.lower(),
          "the card's cases hold furniture as the negative case")


def place_family_instances():
    print("PLACE_FAMILY_INSTANCES - row 5b-211")
    source = read("place-family-instances", "impl", "any", "fragment.cs")
    yaml_text = read("place-family-instances", "fragment.yaml")
    cases = read("place-family-instances", "tests", "cases.yaml")
    bare = code(source)
    check(bool(source), "the card's C# is there")

    check(re.search(r"get_Parameter\(\s*BuiltInParameter\.FAMILY_HOSTING_BEHAVIOR\s*\)", bare) is not None,
          "the family's Host setting is read")
    wall = re.search(r"wallHostKind\s*==\s*FamilyPlacementType\.OneLevelBasedHosted\s*&&\s*"
                     r"wallHostSetting\s*==\s*\(int\)\s*FamilyHostingBehavior\.Wall", bare)
    check(wall is not None, "a family read as hosted with its Host setting Wall is what is refused")
    guard = re.search(r"if\s*\(\s*refused\s*==\s*null\s*&&\s*!nestedHere\s*&&\s*symbol\.Family\s*!=\s*null\s*\)",
                      bare)
    check(guard is not None and wall is not None and guard.start() < wall.start(),
          "only in a project - a nested placement in a family is left as it was")
    placing = bare.find("NewFamilyInstance")
    check(wall is not None and 0 <= wall.start() < placing,
          "the refusal is judged before any NewFamilyInstance call")
    check("wall-hosted family" in source and "PLACE_HOSTED_FAMILY instead" in source
          and "Nothing was placed" in source,
          "the refusal names PLACE_HOSTED_FAMILY and says nothing was placed")
    check(version_of(yaml_text) >= 9, "the card is version 9 or later: its C# moved")
    check(draft_or_proven_again(yaml_text),
          "the card is DRAFT: its PROVEN v8 proof no longer describes it - or PROVEN again on version 9")
    check("5b-211" in cases and "M_Single-Flush" in cases,
          "the card's cases hold the door at a wall point as the negative case")


def main():
    move_elements()
    print()
    move_annotation()
    print()
    place_family_instances()
    print()
    if FAILURES:
        print("FAILED - %d check(s)" % len(FAILURES))
        return 1
    print("PASSED - the owner's answers on issue #917 are in the three cards' C#.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
