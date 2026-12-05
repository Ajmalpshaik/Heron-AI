#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   14
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The owner's answers on GitHub issue #923 ("rooms and doors"), part A, held
in the cards before a Revit is.

    python tests/test_rooms_and_doors_923.py

The owner, 2026-12-03: "accept every recommendation in the 'Recommendation
for Ajmal (Q3)' comment above, as written". Four rows:

  1. 5b-212. REPORT_DOOR_ROOM_LINKS gives the swing side and the From/To
     Room as two facts, and never calls a door flipped. Version 2 said
     "The door is very likely flipped; the geometry is the one to believe".
  2. 5b-1113 + 5b-1118. PLACE_ROOMS, rooms in every area of a level: a level
     with no plan view is refused by name BEFORE NewRooms2 (it threw); and a
     room the call just made that comes out with no area is not kept,
     counted in `notKept` - only ids NewRooms2 returned are deleted.
  3. 5b-213. FIND_UNTAGGED_ELEMENTS counts room, space and area tags - they
     are not IndependentTags - and declares the room-tag questions.
  4. 5b-214. RENUMBER_SEQUENTIAL owns a numbered series of room names,
     SET_PARAMETER_VALUES_BY_ID names given one by one: declared sentences.

Each card whose C# changed is DRAFT at a raised version, never PROVEN on a
proof of older code.

WHAT IT READS. The cards' C# as text - its string literals for what a reply
says - and the cards through heron_fragment, as the server reads them.

WHAT IT CANNOT SAY. Nothing about Revit. No door is read and no room is
placed here, so a pass moves no row and proves no card. The runs are
NEEDS-CHECKING Group RW (issue #1686).
"""

import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))

for stream in (sys.stdout, sys.stderr):
    try:
        stream.reconfigure(encoding="utf-8", errors="replace")
    except (AttributeError, ValueError):
        pass

import heron_fragment as HF                                    # noqa: E402

FRAGMENTS = os.path.join(ROOT, "brain", "fragments")
FAILURES = []


def check(condition, what):
    print("  %-5s %s" % ("ok" if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def read(*parts):
    with io.open(os.path.join(FRAGMENTS, *parts), "r", encoding="utf-8") as fh:
        return fh.read()


def code_of(folder):
    """The C# with every // comment taken out, so a comment that quotes the
    old wording is not read as what the code says."""
    text = read(folder, "impl", "any", "fragment.cs")
    return "\n".join(line.split("//", 1)[0] if not line.lstrip().startswith("#") else line
                     for line in text.split("\n"))


def literals(code):
    """Every C# string literal, joined - what a reply can say."""
    return " ".join(re.findall(r'"((?:[^"\\]|\\.)*)"', code))


def utterances(folder):
    return [str(u).strip().lower() for u in (HF.load(os.path.join(FRAGMENTS, folder)).data
                                             .get("utterances") or [])]


def provide(frag, name):
    for entry in frag.provides() or []:
        if isinstance(entry, dict) and entry.get("name") == name:
            return entry
    return None


def held_back(folder, at_least):
    """DRAFT at `at_least` or later, or PROVEN on a proof of THIS code."""
    frag = HF.load(os.path.join(FRAGMENTS, folder))
    version = int(frag.data.get("version") or 0)
    # proof_is_stale() reads a proof that covers the contract (row 5b-1153)
    # with the contract; a plain fingerprint() is impl/ alone.
    proved_now = not frag.proof_is_stale()
    check(version >= at_least
          and (frag.status == "DRAFT" or (frag.status == "PROVEN" and proved_now)),
          "%s: version %d or later, DRAFT or PROVEN on a proof of this code - "
          "never PROVEN on a proof its C# moved past (it reads %s, version %s)"
          % (folder, at_least, frag.status, version))
    return frag


def doors():
    print("1. REPORT_DOOR_ROOM_LINKS: two facts, never 'flipped' (row 5b-212)")
    code = code_of("report-door-room-links")
    said = literals(code).lower()
    check("flipped" not in said,
          "no reply calls a door flipped")
    check("the one to believe" not in said and "geometry says" not in said,
          "no reply names one setting the one to believe")
    check("swings from" in said and "to room" in said,
          "a door whose two settings differ is told with both: where it swings, "
          "and its From/To Room")
    purpose = str(HF.load(os.path.join(FRAGMENTS, "report-door-room-links"))
                  .data.get("purpose") or "").lower()
    check("flipped door is a modelling problem" not in purpose
          and "geometry wins" not in purpose,
          "the purpose no longer says the geometry wins or a flipped door is a problem")
    held_back("report-door-room-links", 3)


def rooms():
    print("2. PLACE_ROOMS: no plan view refused by name; a new unbounded room "
          "not kept (rows 5b-1113, 5b-1118)")
    code = code_of("place-rooms")
    asked = code.find("FindAssociatedPlanViewId(")
    placed = code.find("NewRooms2(level, phase)")
    check(asked >= 0 and placed > asked,
          "the level's plan view is asked for before NewRooms2 is called")
    refusal = code[asked:placed] if asked >= 0 and placed > asked else ""
    check("refused =" in refusal and "level.Name" in refusal and "Floor Plan" in refusal,
          "with none, the refusal names the level and says to make a floor plan of it")
    check(re.search(r"if \(fillRooms && unbounded\.Count > 0\)", code) is not None,
          "only rooms placed in every area of a level are dropped - never rooms at points")
    block = code[code.find("if (fillRooms && unbounded.Count > 0)"):]
    check("doc.Delete(id)" in block and "foreach (var id in unbounded)" in block,
          "the rooms dropped are the ids this call's NewRooms2 returned that have no area")
    check("every enclosed area on this level already has a room" in literals(block),
          "with none kept, the reply says every enclosed area already has a room")
    frag = held_back("place-rooms", 4)
    check((provide(frag, "notKept") or {}).get("role") == "accounting",
          "the card declares `notKept`, accounting - rooms it did not keep (D-52)")


def tags():
    print("3. FIND_UNTAGGED_ELEMENTS: room, space and area tags count (row 5b-213)")
    code = code_of("find-untagged-elements")
    for category, cls in (("OST_RoomTags", "RoomTag"), ("OST_MEPSpaceTags", "SpaceTag"),
                          ("OST_AreaTags", "AreaTag")):
        check(("BuiltInCategory.%s" % category) in code and ("as %s" % cls) in code,
              "%s collected in the view by category and read as %s" % (category, cls))
    check("TaggedLocalRoomId" in code,
          "a room tag is credited to its LOCAL room only - a linked room's tag is skipped")
    said = utterances("find-untagged-elements")
    for sentence in ("which rooms are not tagged", "are all the rooms tagged",
                     "is every room tagged", "which rooms have no tag"):
        check(sentence in said, "it declares %r" % sentence)
    held_back("find-untagged-elements", 2)


def naming():
    print("4. Who names rooms: a numbered series, or one by one (row 5b-214)")
    series = utterances("renumber-sequential")
    for sentence in ("name the rooms office 01 to office 14",
                     "set the room names to office 01 to office 14"):
        check(sentence in series, "RENUMBER_SEQUENTIAL declares %r" % sentence)
    one = utterances("set-parameter-values-by-id")
    check("give each room its own name, matched by its room number" in one,
          "SET_PARAMETER_VALUES_BY_ID declares naming rooms one by one, by Number")
    check(not any("office 01 to office 14" in u for u in one),
          "and not the numbered series, which is RENUMBER_SEQUENTIAL's")


def main():
    doors()
    rooms()
    tags()
    naming()
    print()
    if FAILURES:
        print("FAIL - %d check(s):" % len(FAILURES))
        for what in FAILURES:
            print("  - " + what)
        return 1
    print("PASS - the four #923 rows are held in the cards. Nothing here ran in Revit "
          "(NEEDS-CHECKING Group RW).")
    return 0


if __name__ == "__main__":
    sys.exit(main())
