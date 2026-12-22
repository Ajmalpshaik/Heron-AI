# -*- coding: utf-8 -*-
# Heron-Agent:  HERON-MEP-FPD-002
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A sprinkler layout for the rooms the modeller chose (docs/47).

    python tests/test_sprinkler_layout.py

WHAT IT PROVES
  The read is taken whole and refused when it is not format 1; which heads are
  in a room is decided in plan, so a head at the ceiling above a room's upper
  limit is still in it; a room with heads, with separation lines or with no
  outline is shown and not laid out; every answer is asked before anything is
  laid out - the ceiling height and the angle the model offers are never used
  until given; the heads' height is the level's project elevation + the
  ceiling - the deflector, said; a face-based type is refused for placing;
  Apply's plan is one level, `Family: Type` exactly, points in mm; a room
  whose outline or heads moved since the preview is named; the read-back finds
  the heads placed, says how far each is from where it was sent, and runs the
  spacing check on every head really in the room; answers carry between calls
  and a blank clears one. The chat's summary carries WHY each answer is asked -
  a hosted type says it is hosted, and with no level-based type loaded the
  family to load is named; `spaces` takes UniqueIds with ; or commas between
  and refuses element ids by name, before Revit is asked (row 5b-1316).

WHAT IT DOES NOT PROVE
  That a real model is read as format 1 says, or where Revit puts a head sent
  at a z - that is NEEDS-CHECKING group CG. That the family named to load is
  level-based on the modeller's install - NEEDS-CHECKING group IQ.
"""

from __future__ import print_function

import copy
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))
sys.path.insert(0, os.path.join(ROOT, "tests"))

import heron_sprinkler_layout as L                            # noqa: E402
import test_sprinkler_takeoff as NET                          # noqa: E402

STD = "NFPA 13-2022"
LIGHT = {"max_spacing_m": 4.6, "max_area_m2": 20.9, "max_wall_distance_m": 2.3,
         "min_wall_distance_m": 0.1}
TYPE = "Sprinkler - Pendent: K80"


def _m(points):
    return [[x / 1000.0, y / 1000.0] for x, y in points]


def read(heads_in_store=True, separation=0):
    """An L-shaped office on a level at 4 m, a store with one head, a lobby with a separation
    line - and a level-based and a face-based sprinkler type."""
    office = [(0, 0), (10000, 0), (10000, 4000), (6000, 4000), (6000, 10000), (0, 10000)]
    store = [(20000, 0), (24000, 0), (24000, 3000), (20000, 3000)]
    lobby = [(30000, 0), (36000, 0), (36000, 6000), (30000, 6000)]
    return {
        "format": 1, "document": "Test", "asked": "*", "heads_read": True,
        "spaces": [
            {"id": "u-office", "element_id": "11", "kind": "space", "number": "201",
             "name": "Office", "level": "L2", "level_elevation_m": 4.0,
             "level_project_elevation_m": 4.0, "area_m2": 76.0, "location": [3.0, 3.0],
             "outline": _m(office), "holes": [], "separation_edges": separation,
             "ceilings": [{"id": "91", "type": "Grid 600", "height_m": 2.7}],
             # A head at the ceiling, above a Space topped at 2.4 m, but outside
             # the office in plan - in the store's extent only.
             "sprinklers": []},
            {"id": "u-store", "element_id": "12", "kind": "room", "number": "202",
             "name": "Store", "level": "L2", "level_elevation_m": 4.0,
             "level_project_elevation_m": 4.0, "area_m2": 12.0, "location": [22.0, 1.5],
             "outline": _m(store), "holes": [], "separation_edges": 0, "ceilings": [],
             "sprinklers": ([{"id": "501", "type": TYPE, "x": 22.0, "y": 1.5, "z": 6.6,
                              "offset_m": 2.6}] if heads_in_store else [])},
            {"id": "u-lobby", "element_id": "13", "kind": "space", "number": "203",
             "name": "Lobby", "level": "L2", "level_elevation_m": 4.0,
             "level_project_elevation_m": 4.0, "area_m2": 36.0, "location": [33.0, 3.0],
             "outline": _m(lobby), "holes": [], "separation_edges": 1, "ceilings": [],
             "sprinklers": []}],
        "sprinkler_types": [
            {"name": TYPE, "family": "Sprinkler - Pendent", "type": "K80",
             "placement": "OneLevelBased", "k": "K-Factor = 80"},
            {"name": "Sprinkler - Hosted: K80", "family": "Sprinkler - Hosted",
             "type": "K80", "placement": "WorkPlaneBased", "k": None}],
        "findings": []}


def answers(**room):
    office = dict({"hazard": "light", "ceiling_mm": 2700, "angle_deg": 0}, **room)
    return {"standards": {"sprinkler_standard": STD},
            "job": {"type": TYPE, "deflector_mm": 50},
            "limits": {"light": dict(LIGHT)},
            "rooms": {"u-office": office}}


def test_a_ceiling_height_typed_in_metres_is_refused():
    # 2026-12-22: 3 for 3 m put the heads below the level, with no refusal.
    for typed in (3, 2.7, 50):
        office = [r for r in L.preview(read(), answers(ceiling_mm=typed))["rooms"]
                  if r["key"] == "u-office"][0]
        assert office["status"] == "refused" and "millimetres" in office["why"], office
        assert not office.get("points"), office
    kept = [r for r in L.preview(read(), answers())["rooms"] if r["key"] == "u-office"][0]
    assert kept["status"] == "ok", kept


def test_the_read_is_format_one():
    try:
        L.read({"format": 2, "spaces": []})
    except L.LayoutError:
        pass
    else:
        raise AssertionError("a read of another format was taken")
    assert L.read(read())["format"] == 1


def test_heads_are_found_in_plan():
    rooms = dict((r["key"], r) for r in L.rooms(read()))
    store = rooms["u-store"]
    assert [h["id"] for h in store["heads"]] == ["501"]
    assert store["problem"] and "already has 1 sprinkler" in store["problem"]
    assert rooms["u-lobby"]["problem"] and "separation lines" in rooms["u-lobby"]["problem"]
    assert rooms["u-office"]["problem"] is None and rooms["u-office"]["heads"] == []


def test_heads_that_could_not_be_read_are_not_none():
    blind = read()
    blind["heads_read"] = False
    got = L.preview(blind, answers())
    assert all(r["status"] == "skipped" for r in got["rooms"]), [r["status"] for r in got["rooms"]]
    assert got["status"] != "ok" and "could not be read" in got["rooms"][0]["why"]
    assert L.changed(read(), blind, ["u-office"]), "an unreadable re-read refuses Apply"


def test_everything_is_asked_and_nothing_offered_is_used():
    got = L.preview(read(), {})
    office = [r for r in got["rooms"] if r["key"] == "u-office"][0]
    asked = set(a["input"] for a in office["asked"])
    assert {"rooms.u-office.hazard", "rooms.u-office.ceiling_mm",
            "rooms.u-office.angle_deg"} <= asked
    assert office["status"] == "asked" and office["count"] == 0
    assert office["angle_offer_deg"] == 0.0 and office["ceilings"][0]["height_mm"] == 2700.0
    jobs = set(a["input"] for a in got["asked"])
    assert {"job.type", "job.deflector_mm"} <= jobs and got["status"] == "asked"
    no_limits = L.preview(read(), dict(answers(), limits={}))
    office = [r for r in no_limits["rooms"] if r["key"] == "u-office"][0]
    lim = [a for a in office["asked"] if a["input"].startswith("limits.light hazard.")]
    assert len(lim) == 4 and all(a["offer"] for a in lim
                                 if a["input"].endswith("max_spacing_m"))


def test_the_office_is_laid_out_and_the_others_are_not():
    got = L.preview(read(), answers())
    by = dict((r["key"], r) for r in got["rooms"])
    office = by["u-office"]
    assert office["status"] == "ok" and office["count"] > 0, (office["status"], office["why"])
    assert all(p["z_mm"] == 4000 + 2700 - 50 for p in office["points"])
    assert office["measured"]["columns"][:3] == ["sprinkler", "S m", "L m"]
    assert len(office["measured"]["rows"]) == office["count"] and office["checks"]
    assert "4000 mm + ceiling 2700 mm - deflector 50 mm" in office["z_from"]
    assert by["u-store"]["status"] == "skipped" and by["u-lobby"]["status"] == "skipped"
    assert got["status"] == "ok" and got["levels"]["L2"]["heads"] == office["count"]
    assert "ready to place" in L.summary_text(got)
    assert got["inputs"]["rooms"]["u-office"]["hazard"] == "light hazard"
    assert list(got["inputs"]["limits"]) == ["light hazard"], "the page shows the class it offers"


def test_a_face_based_type_is_not_placed():
    given = answers()
    given["job"]["type"] = "Sprinkler - Hosted: K80"
    got = L.preview(read(), given)
    assert got["status"] == "asked"
    assert any("needs a face" in a["why"] for a in got["asked"] if a["input"] == "job.type")


def test_the_summary_says_why_a_hosted_type_is_asked():
    # Row 5b-1316, as seen on Revit 2020: every type loaded is a "- Hosted" one, the
    # chat named one, and the summary said only "Still to answer: job.type".
    data = read()
    data["sprinkler_types"] = [
        {"name": "M_Sprinkler - Pendent - Hosted: 15mm Pendent", "family":
         "M_Sprinkler - Pendent - Hosted", "type": "15mm Pendent",
         "placement": "WorkPlaneBased", "k": None},
        {"name": "M_Sprinkler - Upright - Hosted: 15mm Upright", "family":
         "M_Sprinkler - Upright - Hosted", "type": "15mm Upright",
         "placement": "WorkPlaneBased", "k": None}]
    given = answers()
    given["job"]["type"] = "M_Sprinkler - Pendent - Hosted: 15mm Pendent"
    got = L.preview(data, given)
    said = L.summary_text(got)
    assert got["status"] == "asked"
    assert ("job.type - M_Sprinkler - Pendent - Hosted: 15mm Pendent is a WorkPlaneBased "
            "family - it needs a face") in said, said
    assert "None of the 2 sprinkler type(s) loaded is level-based" in said, said
    assert L.LEVEL_BASED_FAMILY in said and "M_Sprinkler - Pendent.rfa" in said, said
    # Asked with no type given, the same: what is loaded and what to load.
    given["job"].pop("type")
    said = L.summary_text(L.preview(data, given))
    assert "job.type - the sprinkler type to place - a level-based one. None of the 2" in said
    # With no sprinkler type loaded at all, that is said.
    data["sprinkler_types"] = []
    said = L.summary_text(L.preview(data, given))
    assert "No sprinkler type is loaded in this model" in said and L.LEVEL_BASED_FAMILY in said


def test_the_summary_names_the_level_based_types_loaded():
    given = answers()
    given["job"].pop("type")
    said = L.summary_text(L.preview(read(), given))
    assert ("job.type - the sprinkler type to place - a level-based one. Level-based type(s) "
            "loaded: Sprinkler - Pendent: K80") in said, said
    assert "Sprinkler - Hosted" not in said.split("Level-based type(s) loaded:")[1]
    # Every question once, each with its why - a deflector left out says what it is.
    given["job"].pop("deflector_mm")
    said = L.summary_text(L.preview(read(), given))
    assert said.count("job.type") == 1 and "job.deflector_mm - how far below the ceiling" in said


def test_spaces_take_unique_ids_and_refuse_element_ids():
    assert L.spaces_asked("") == "*" and L.spaces_asked(" * ") == "*" and L.spaces_asked(None) == "*"
    a = "4ac1827e-89cc-4dd6-9110-78912bf81d6b-0005ce5e"
    b = "fdad9ed8-b84e-4f19-a6f9-b6c394d5425a-0005cfbe"
    assert L.spaces_asked(a) == a
    both = "%s;%s" % (a, b)
    assert L.spaces_asked(both) == both
    assert L.spaces_asked("%s, %s" % (a, b)) == both
    assert L.spaces_asked(a + chr(10) + b) == both
    # As seen on Revit 2020: four element ids, refused before Revit is asked, each named.
    try:
        L.spaces_asked("918810, 918812, 918814, 918816")
    except L.LayoutError as why:
        said = str(why)
        assert "918810, 918812, 918814, 918816 are Revit's element ids" in said, said
        assert "UniqueIds" in said and "`spaces` empty" in said, said
    else:
        raise AssertionError("element ids were sent to a read that matches UniqueIds only")
    try:
        L.spaces_asked("%s, 918810" % a)
    except L.LayoutError as why:
        assert "918810 is Revit's element id" in str(why), str(why)
    else:
        raise AssertionError("an element id among UniqueIds was sent")


def test_the_chat_tool_checks_spaces_before_revit_is_asked():
    sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))
    import heron_tools as TOOLS
    source = TOOLS.server_text()
    body = source.split("def revit_sprinkler_layout(", 1)[1].split("@server.tool()", 1)[0]
    check = body.index("LAYOUT.spaces_asked(spaces)")
    sent = body.index('"REPORT_SPRINKLER_LAYOUT_SPACES", "spaces=" + rooms_asked')
    assert check < sent, "the rooms are checked before the read is sent, and the checked list is sent"
    assert "UniqueIds" in body.split('"""')[1], "the description says what `spaces` takes"


def test_apply_sends_one_level_by_name_and_value():
    got = L.preview(read(), answers())
    sent = L.plan(got, "L2")
    assert sent["symbol"] == "Sprinkler - Pendent: K80" and ": " in sent["symbol"]
    assert sent["level"] == "L2" and sent["rooms"] == ["u-office"]
    first = sent["points"].split("; ")[0].split(",")
    assert len(first) == 3 and float(first[2]) == 6650.0
    assert sent["count"] == len(sent["sent"]) == got["levels"]["L2"]["heads"]
    try:
        L.plan(got, "L9")
    except L.LayoutError:
        pass
    else:
        raise AssertionError("a level with nothing passed was planned")


def test_overlapping_rooms_are_not_placed_twice():
    data = read()
    twin = copy.deepcopy(data["spaces"][0])
    twin.update(id="u-office-room", kind="room", number="201R")
    data["spaces"].append(twin)
    given = answers()
    given["rooms"]["u-office-room"] = dict(given["rooms"]["u-office"])
    got = L.preview(data, given)
    assert [r["status"] for r in got["rooms"] if r["key"].startswith("u-office")] == ["ok", "ok"]
    try:
        L.plan(got, "L2")
    except L.LayoutError as why:
        assert "overlap" in str(why)
    else:
        raise AssertionError("a Room and a Space over the same floor were both placed")


def test_a_moved_room_is_named():
    before = read()
    after = copy.deepcopy(before)
    assert L.changed(before, after, ["u-office"]) == []
    after["spaces"][0]["ceilings"][0]["height_m"] = 2.8
    assert "Office" in L.changed(before, after, ["u-office"])[0]
    after = copy.deepcopy(before)
    after["spaces"][0]["sprinklers"].append({"id": "777", "type": TYPE, "x": 2.0, "y": 2.0,
                                             "z": 6.65, "offset_m": 2.65})
    assert L.changed(before, after, ["u-office"]), "a head added since the preview is a change"
    after["spaces"] = after["spaces"][1:]
    assert "no longer in the model" in L.changed(before, after, ["u-office"])[0]


def test_the_read_back_finds_and_checks_the_heads():
    before = read()
    got = L.preview(before, answers())
    sent = L.plan(got, "L2")
    after = copy.deepcopy(before)
    after["spaces"][0]["sprinklers"] = [
        {"id": str(900 + k), "type": TYPE, "x": s["x_mm"] / 1000.0, "y": s["y_mm"] / 1000.0,
         "z": s["z_mm"] / 1000.0, "offset_m": 2.65} for k, s in enumerate(sent["sent"])]
    back = L.read_back(before, after, sent, got, answers())
    office = back["rooms"][0]
    assert back["placed"] == back["sent"] == sent["count"]
    assert office["worst_plan_mm"] < 1.0 and office["worst_z_mm"] < 1.0
    assert office["spacing"]["verdict"] == "OK", office["spacing"]["verdict"]
    # The level counted twice: every head 4 m too high - said, with Revit's undo named.
    high = copy.deepcopy(after)
    for h in high["spaces"][0]["sprinklers"]:
        h["z"] += 4.0
    back = L.read_back(before, high, sent, got, answers())
    assert "CHECK: the height is not the one asked" in back["text"] and "undo" in back["text"]


def test_answers_carry_and_a_blank_clears():
    kept = answers()
    now = {"rooms": {"u-office": {"ceiling_mm": ""}}, "job": {"deflector_mm": 75}}
    got = L.carried(kept, now)
    assert "ceiling_mm" not in got["rooms"]["u-office"]
    assert got["rooms"]["u-office"]["hazard"] == "light"
    assert got["job"]["deflector_mm"] == 75 and got["job"]["type"] == TYPE
    assert L.normalise({"rooms": "not a map"})["rooms"] == {}


if __name__ == "__main__":
    sys.exit(NET.run_all(sys.modules[__name__]))
