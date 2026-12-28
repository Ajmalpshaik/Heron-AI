# -*- coding: utf-8 -*-
# Heron-Agent:  HERON-MEP-HVD-001
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The building runner (docs/44 section 5): every Space through the unchanged
room engine, then zones and the building - and the values that go back into
Revit.

    python tests/test_building_loads.py

WHAT IT PROVES
  A one-room building gives exactly what the engine gives called by hand; the
  block load is the largest hourly sum, below the sum of peaks when an east
  and a west office peak at different hours; one bad Space does not stop the
  building; a profile value that is not a number or out of range refuses its
  Space and nothing is calculated for it; an override changes one Space only;
  what is asked is exactly what is missing, project first; every input
  carries its source; the answer says it is not HAP; a run is kept and read
  back; Finalize writes three fields per calculated Space in the project's own
  units and refuses a unit it does not know.

WHAT IT DOES NOT PROVE
  That any load is right for a building - that is an engineer's comparison
  with an hourly program on the same inputs (docs/44 section 10).
"""

from __future__ import print_function

import copy as _copy
import io
import json
import os
import shutil
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))
sys.path.insert(0, os.path.join(ROOT, "tests"))

import heron_building_loads as B                              # noqa: E402
import heron_hvac as H                                        # noqa: E402
import heron_takeoff as T                                     # noqa: E402
from test_takeoff import ROOM, copy, raises, run_all          # noqa: E402
sys.path.insert(0, os.path.join(ROOT, "tests", "support"))
import scratch_audit                                            # noqa: E402

# This run's audit lines go to a scratch folder, never the owner's real
# trail (FRAGMENT-ISSUES row 5b-1070).
scratch_audit.plant()

PROJECT = {"design_weather": "doha-0.4", "room_dry_bulb_c": 24, "room_rh_pct": 50,
           "supply_dry_bulb_c": 13, "ground_reflectance": 0.2,
           "outside_surface_coefficient_w_m2k": 17,
           # Asked since 2026-12-03 (row 5b-331, the owner's answer on issue #922): the
           # inside film added to Revit's layer-only U. ASHRAE's still-air vertical figure.
           "inside_surface_coefficient_w_m2k": 8.29, "heating_outdoor_dry_bulb_c": 10,
           "heating_room_dry_bulb_c": 21, "unconditioned_temp_c": 35,
           "heating_unconditioned_temp_c": 18, "ground_temp_c": 25, "altitude_m": 10}
OFFICE = {"people_per_m2": 0.1, "sensible_w_each": 75, "latent_w_each": 55,
          "lighting_w_per_m2": 10, "equipment_w_per_m2": 15, "infiltration_ach": 0.3,
          "outdoor_air_ls_per_person": 2.5, "outdoor_air_ls_per_m2": 0.3}


class knowledge_folder(object):
    """HERON_KNOWLEDGE pointed at a fresh folder, and put back after."""

    def __enter__(self):
        self.path = tempfile.mkdtemp(prefix="heron-loads-")
        self.was = os.environ.get("HERON_KNOWLEDGE")
        os.environ["HERON_KNOWLEDGE"] = self.path
        return self.path

    def __exit__(self, *exc):
        if self.was is None:
            os.environ.pop("HERON_KNOWLEDGE", None)
        else:
            os.environ["HERON_KNOWLEDGE"] = self.was
        shutil.rmtree(self.path, ignore_errors=True)
        return False


def two_offices(second_normal):
    d = copy()
    other = _copy.deepcopy(d["spaces"][0])
    other.update(id=2, unique_id="u2", number="2", name="Office 02")
    other["faces"][0]["normal"] = second_normal
    d["spaces"].append(other)
    return d


def bad_second_office():
    d = two_offices([-1.0, 0.0, 0.0])
    d["types"]["bare"] = {"name": "Generic", "category": "Walls", "u_w_m2k": None,
                          "shgc": None, "absorptance": None}
    d["spaces"][1]["faces"][0]["type"] = "bare"
    return d


def test_profile_key_strips_the_number():
    assert B.profile_key({"space_type": None, "name": "Office 01"}) == "Office"
    assert B.profile_key({"space_type": "Classroom", "name": "Room 4"}) == "Classroom"
    assert B.profile_key({"space_type": None, "name": ""}) == "(unnamed)"


def test_a_spaces_own_number_comes_off_whole():
    # Row 5b-2591, seen on Revit 2024: "Office P1" was asked about as "Office P" Spaces
    # and "Office L1-01" and "Office L2-01" were two kinds, each asked the same questions.
    for name, number, kind in (("Office P1", "P1", "Office"), ("Office L1-01", "L1-01", "Office"),
                               ("Office L2-01", "L2-01", "Office"), ("Office S1; S2", "S1; S2", "Office"),
                               ("Plant Room 2 101", "101", "Plant Room 2"), ("P1", "P1", "(unnamed)"),
                               ("101", "101", "(unnamed)"),
                               # no number, or not at the end of the name: the digits, as ever
                               ("Office 01", None, "Office"), ("Plant Room 2", "", "Plant Room"),
                               ("Office P1", "P7", "Office P"), ("Office-101", "101", "Office")):
        said = B.profile_key({"name": name, "number": number})
        assert said == kind, (name, number, said)
    assert B.profile_key({"space_type": "Classroom", "name": "Room P1", "number": "P1"}) == "Classroom"


def _numbered(one, two):
    d = two_offices([0.0, 1.0, 0.0])
    for space, number in zip(d["spaces"], (one, two)):
        space.update(number=number, name="Office %s" % number, space_type=None)
    return d


def test_two_numbered_offices_are_asked_about_once_and_old_answers_are_found():
    t = T.read(_numbered("P1", "P2"))
    asked = [n["for"] for n in B.needs(t, PROJECT, {}) if n["for"] != "project"]
    assert set(asked) == {"Office"} and len(asked) == len(B.PROFILE_KEYS), asked
    # answers saved under the old name are found, asked for again by nobody, and used
    for held, key in (({"Office P": OFFICE}, "Office P"), ({"Office": OFFICE}, "Office"),
                      ({"Office P": {}, "Office": OFFICE}, "Office"),
                      ({"Office P": OFFICE, "Office": OFFICE}, "Office")):
        assert not [n for n in B.needs(t, PROJECT, held) if n["for"] != "project"], held
        rows = B.run(t, PROJECT, held)["spaces"]
        assert [r["profile"] for r in rows] == [key, key], (held, rows)
        assert [r["status"] for r in rows] == ["ok", "ok"], rows


def test_needs_asks_for_what_is_missing_and_nothing_else():
    t = T.read(ROOM)
    project = dict(PROJECT)
    del project["room_dry_bulb_c"]
    assert [a["input"] for a in B.needs(t, project, {"Office": OFFICE})] == ["room_dry_bulb_c"]


def test_needs_asks_per_profile():
    t = T.read(ROOM)
    office = dict(OFFICE)
    del office["lighting_w_per_m2"]
    asked = B.needs(t, PROJECT, {"Office": office})
    assert [(a["input"], a["for"]) for a in asked] == [("lighting_w_per_m2", "Office")]


def test_needs_offers_a_standard_and_never_fills_it_in():
    asked = {a["input"]: a for a in B.needs(T.read(ROOM), {}, {})}
    assert "Doha" in (asked["design_weather"]["offer"] or "")
    assert "people_heat_gain" in (asked["sensible_w_each"]["offer"] or "")
    r = B.run(T.read(ROOM), {}, {})
    assert r["spaces"][0]["status"] == "missing" and r["building"]["block_w"] == 0


def test_one_room_building_equals_the_engine_called_by_hand():
    t = T.read(ROOM)
    r = B.run(t, PROJECT, {"Office": OFFICE})
    s = r["spaces"][0]
    assert s["status"] == "ok", s["why"]
    by_hand = H.run("monthly_load", B.monthly_inputs(t, t.spaces[0], PROJECT, OFFICE))
    assert not by_hand["ignored"], by_hand["ignored"]
    assert abs(s["cooling"]["peak"]["total_w"] - by_hand["data"]["peak"]["total_w"]) < 1e-6
    assert abs(r["building"]["block_w"] - s["cooling"]["peak"]["total_w"]) < 1e-6
    heat = H.run("heating_load", B.heating_inputs(t, t.spaces[0], PROJECT, OFFICE))
    assert not heat["ignored"], heat["ignored"]
    assert abs(s["heating"]["loss_w"] - heat["data"]["loss_w"]) < 1e-6


def test_block_load_is_the_largest_hourly_sum_not_the_sum_of_peaks():
    r = B.run(T.read(two_offices([1.0, 0.0, 0.0])), PROJECT, {"Office": OFFICE})
    peaks = sum(s["cooling"]["peak"]["total_w"] for s in r["spaces"])
    assert abs(r["building"]["sum_of_peaks_w"] - peaks) < 1e-6
    assert r["building"]["block_w"] < peaks          # east and west peak at different hours
    assert r["building"]["block_month"] and r["building"]["block_hour"]
    assert [z["name"] for z in r["zones"]] == ["Z1"]


def test_one_bad_space_does_not_stop_the_building():
    r = B.run(T.read(bad_second_office()), PROJECT, {"Office": OFFICE})
    assert [s["status"] for s in r["spaces"]] == ["ok", "refused"]
    assert "Generic" in " ".join(r["spaces"][1]["why"])
    assert r["building"]["block_w"] > 0


def test_unplaced_space_is_left_out_not_calculated_as_zero():
    d = two_offices([1.0, 0.0, 0.0])
    d["spaces"][1].update(placed=False, area_m2=0.0, faces=[])
    r = B.run(T.read(d), PROJECT, {"Office": OFFICE})
    assert [s["status"] for s in r["spaces"]] == ["ok", "left out"]
    assert r["spaces"][1]["cooling"] is None


def test_profile_values_are_range_checked():
    t = T.read(ROOM)
    for bad in ("ten", -5, 900, True):
        r = B.run(t, PROJECT, {"Office": dict(OFFICE, lighting_w_per_m2=bad)})
        assert r["spaces"][0]["status"] == "refused", bad
        assert "lighting_w_per_m2" in " ".join(r["spaces"][0]["why"])
        assert r["building"]["block_w"] == 0


def test_override_changes_one_space_only():
    t = T.read(two_offices([-1.0, 0.0, 0.0]))
    r = B.run(t, PROJECT, {"Office": OFFICE}, overrides={2: {"equipment_w_per_m2": 40}})
    a, b = r["spaces"]
    assert b["cooling"]["peak"]["total_w"] > a["cooling"]["peak"]["total_w"]


def test_every_input_carries_a_source_label():
    project = dict(PROJECT, ground_reflectance={"value": 0.2,
                                                "source": "standard:ASHRAE 2017 example"})
    r = B.run(T.read(ROOM), project, {"Office": OFFICE})
    labels = [v["source"] for v in r["inputs"]["project"].values()]
    labels += [v["source"] for p in r["inputs"]["profiles"].values() for v in p.values()]
    assert labels and all(x in ("model", "instruction", "assumption") or x.startswith("standard:")
                          for x in labels)
    assert r["inputs"]["project"]["ground_reflectance"]["source"].startswith("standard:")
    assert r["spaces"][0]["status"] == "ok"


def test_the_answer_says_it_is_not_hap():
    r = B.run(T.read(ROOM), PROJECT, {"Office": OFFICE})
    assert H.NOT_HAP in r["notes"] and H.STEADY_HOURS in r["notes"]


def test_save_and_load_round_trip():
    with knowledge_folder() as tmp:
        r = B.run(T.read(ROOM), PROJECT, {"Office": OFFICE})
        path = B.save("project-a", r)
        assert path.startswith(tmp) and B.load("project-a")["run_id"] == r["run_id"]
        assert B.load("project-b") is None
        again = B.run(T.read(ROOM), PROJECT, {"Office": dict(OFFICE, equipment_w_per_m2=30)})
        again["run_id"] = r["run_id"]                    # the same second: neither is lost
        B.save("project-a", again)
        assert len(B.runs("project-a")) == 2
        assert B.load("project-a", "../" + r["run_id"]) is None


def test_finalize_writes_the_three_fields_for_each_ok_space():
    t = T.read(ROOM)
    r = B.run(t, PROJECT, {"Office": OFFICE})
    rows = B.finalize_rows(t, B.confirm(r, t))
    assert [x[2] for x in rows] == ["Design Cooling Load", "Design Heating Load",
                                   "Specified Supply Airflow"]
    assert rows[0][:2] == ["1", "u1"] and rows[0][3] == "0.00 W"
    assert rows[0][4] == "%.0f W" % r["spaces"][0]["cooling"]["peak"]["total_w"]


def test_finalize_converts_to_project_units():
    d = copy()
    d["units"] = {"power": "Btu/h", "airflow": "CFM"}
    t = T.read(d)
    r = B.run(t, PROJECT, {"Office": OFFICE})
    rows = {x[2]: x[4] for x in B.finalize_rows(t, B.confirm(r, t))}
    w = r["spaces"][0]["cooling"]["peak"]["total_w"]
    assert rows["Design Cooling Load"] == "%.0f Btu/h" % (w * 3.412141633)
    assert rows["Specified Supply Airflow"] == "%.0f CFM" % (r["spaces"][0]["supply_ls"] * 2.118880003)


def test_refused_space_is_never_written():
    t = T.read(bad_second_office())
    rows = B.finalize_rows(t, B.confirm(B.run(t, PROJECT, {"Office": OFFICE}), t))
    assert {x[0] for x in rows} == {"1"}


def test_unknown_unit_refuses_finalize():
    d = copy()
    d["units"] = {"power": "kcal/h", "airflow": "L/s"}
    t = T.read(d)
    r = B.run(t, PROJECT, {"Office": OFFICE})
    try:
        B.finalize_rows(t, B.confirm(r, t))
        refused = ""
    except ValueError as why:
        refused = str(why)
    assert "kcal/h" in refused


def test_finalize_refuses_a_takeoff_nobody_confirmed():
    t = T.read(ROOM)
    r = B.run(t, PROJECT, {"Office": OFFICE})
    try:
        B.finalize_rows(t, r)
        said = ""
    except ValueError as why:
        said = str(why)
    assert "not been confirmed" in said
    assert B.finalize_rows(t, B.confirm(r, t))


def test_a_confirmation_holds_for_that_takeoff_only():
    t = T.read(ROOM)
    r = B.confirm(B.run(t, PROJECT, {"Office": OFFICE}), t)
    assert B.confirmed(r, t)
    moved = copy()
    moved["spaces"][0]["faces"][0]["area_m2"] = 14.0               # the model changed
    assert not B.confirmed(r, T.read(moved))


# --- the review's findings, each reproduced before it was fixed --------------

def test_review_c1_a_face_nobody_can_see_beyond_is_asked_per_element():
    d = two_offices([1.0, 0.0, 0.0])
    for s in d["spaces"]:
        s["faces"][1]["beyond"] = "unknown"                     # both share element 12
    t = T.read(d)
    asked = [a for a in B.needs(t, PROJECT, {"Office": OFFICE}) if a["input"].startswith("beyond:")]
    assert [a["input"] for a in asked] == ["beyond:12"], asked
    assert "outside" in asked[0]["unit"] and "ground" in asked[0]["unit"]
    r = B.run(t, PROJECT, {"Office": OFFICE})
    assert [s["status"] for s in r["spaces"]] == ["missing", "missing"]
    answered = dict(PROJECT, **{"beyond:12": "outside"})
    assert not B.needs(t, answered, {"Office": OFFICE})
    r = B.run(t, answered, {"Office": OFFICE})
    assert [s["status"] for s in r["spaces"]] == ["ok", "ok"]
    bad = B.run(t, dict(PROJECT, **{"beyond:12": "sky"}), {"Office": OFFICE})
    assert bad["spaces"][0]["status"] == "refused" and "beyond:12" in " ".join(bad["spaces"][0]["why"])


def test_review_i2_heating_has_its_own_unconditioned_temperature():
    d = copy()
    d["spaces"][0]["faces"][0]["beyond"] = "unconditioned"      # a wall to a store
    t = T.read(d)
    hot = dict(PROJECT, unconditioned_temp_c=45, heating_unconditioned_temp_c=15)
    r = B.run(t, hot, {"Office": OFFICE})
    s = r["spaces"][0]
    assert s["status"] == "ok", s["why"]
    store = [c for c in s["heating"]["components"] if c["name"].startswith("Ext wall")]
    assert store and store[0]["w"] > 0                          # 21 C inside, 15 C beyond: a loss
    without = dict(PROJECT)
    del without["heating_unconditioned_temp_c"]
    assert "heating_unconditioned_temp_c" in [a["input"] for a in B.needs(t, without, {})]


def door_building():
    d = copy()
    d["types"]["dr"] = {"name": "Single Flush: 900", "category": "Doors", "u_w_m2k": 2.0,
                        "shgc": None, "absorptance": None}
    d["spaces"][0]["faces"][0]["openings"].append(
        {"element": 30, "kind": "door", "type": "dr", "area_m2": 1.89})
    return d


def test_review_i3_an_outside_door_with_no_absorptance_is_asked_once():
    t = T.read(door_building())
    asked = [a["input"] for a in B.needs(t, PROJECT, {"Office": OFFICE})]
    assert asked == ["door_absorptance"], asked
    r = B.run(t, dict(PROJECT, door_absorptance=0.6), {"Office": OFFICE})
    assert r["spaces"][0]["status"] == "ok", r["spaces"][0]["why"]
    assert any(c["name"] == "Single Flush: 900 (30)" for c in r["spaces"][0]["cooling"]["components"])


def test_a_roof_hatch_with_no_absorptance_is_asked_as_a_door_is():
    d = copy()
    d["types"]["ht"] = {"name": "Roof Hatch: 900", "category": "Doors", "u_w_m2k": 3.0,
                        "shgc": None, "absorptance": None}
    roof = [f for f in d["spaces"][0]["faces"] if f["side"] == "top"][0]
    roof["openings"] = [{"element": 31, "kind": "door", "type": "ht", "area_m2": 0.81}]
    t = T.read(d)
    assert [a["input"] for a in B.needs(t, PROJECT, {"Office": OFFICE})] == ["door_absorptance"]
    space = B.run(t, dict(PROJECT, door_absorptance=0.6), {"Office": OFFICE})["spaces"][0]
    assert space["status"] == "ok", space["why"]
    assert any(c["name"] == "Roof Hatch: 900 (31)" for c in space["cooling"]["components"])


def test_review_i1_the_coil_block_carries_the_outdoor_air():
    r = B.run(T.read(ROOM), PROJECT, {"Office": OFFICE})
    b = r["building"]
    assert b["coil_block_w"] > b["block_w"] > 0
    none = B.run(T.read(ROOM), PROJECT, {"Office": dict(OFFICE, outdoor_air_ls_per_person=0,
                                                          outdoor_air_ls_per_m2=0)})
    assert none["spaces"][0]["status"] == "ok", none["spaces"][0]["why"]
    assert abs(none["building"]["coil_block_w"] - none["building"]["block_w"]) < 1e-6
    assert "plant is sized to" not in B.summary_text(r)


def test_review_i8_project_values_are_range_checked_too():
    t = T.read(ROOM)
    for key, bad in (("outside_surface_coefficient_w_m2k", "ten"),
                     ("outside_surface_coefficient_w_m2k", 1000),
                     ("room_rh_pct", 0.5), ("room_dry_bulb_c", -5)):
        r = B.run(t, dict(PROJECT, **{key: bad}), {"Office": OFFICE})      # never raises
        assert r["spaces"][0]["status"] == "refused", (key, bad)
        assert key in " ".join(r["spaces"][0]["why"]), r["spaces"][0]["why"]
        assert r["building"]["block_w"] == 0


def test_review_i7_a_site_far_from_the_weather_station_is_a_fail():
    d = copy()
    d["site"].update(latitude_deg=42.36, longitude_deg=-71.06, named="Boston, MA")
    r = B.run(T.read(d), PROJECT, {"Office": OFFICE})
    assert any(f["level"] == "FAIL" and "km" in f["text"] and "Boston" in f["text"] for f in r["qa"])
    assert r["spaces"][0]["status"] == "refused"
    ok = B.run(T.read(ROOM), PROJECT, {"Office": OFFICE})
    assert any("Doha" in f["text"] and f["level"] == "INFO" for f in ok["qa"])
    assert ok["site"]["latitude_deg"] == 25.28


def test_review_i11_a_space_can_have_its_own_set_point():
    t = T.read(two_offices([-1.0, 0.0, 0.0]))
    r = B.run(t, PROJECT, {"Office": OFFICE}, overrides={2: {"room_dry_bulb_c": 21}})
    a, b = r["spaces"]
    assert b["cooling"]["peak"]["total_w"] > a["cooling"]["peak"]["total_w"]


def test_review_i11_a_kept_run_keeps_its_takeoff_and_not_its_hours():
    with knowledge_folder():
        t = T.read(ROOM)
        r = B.run(t, PROJECT, {"Office": OFFICE})
        path = B.save("project-a", r, takeoff=t)
        kept = json.load(io.open(path, encoding="utf-8"))
        assert "hours" not in kept["spaces"][0]["cooling"]
        back = B.load_takeoff("project-a", kept["takeoff_fingerprint"])
        assert back is not None and B.fingerprint(back) == B.fingerprint(t)


def test_review_i9_the_fingerprint_ignores_what_finalize_writes():
    t = T.read(ROOM)
    written = copy()
    written["spaces"][0]["current"]["Design Cooling Load"] = "2021 W"
    written["findings"] = ["something said differently"]
    assert B.fingerprint(T.read(written)) == B.fingerprint(t)
    moved = copy()
    moved["spaces"][0]["faces"][0]["area_m2"] = 14.0
    assert B.fingerprint(T.read(moved)) != B.fingerprint(t)


# --- the second review's findings, each reproduced before it was fixed -------

def test_review2_n3_a_floor_open_below_or_over_an_unconditioned_space_is_not_ground():
    def floor_answered(word):
        d = copy()
        d["spaces"][0]["faces"].append(
            {"element": 40, "type": "r", "side": "bottom", "normal": [0.0, 0.0, -1.0],
             "area_m2": 20.0, "beyond": "unknown", "beyond_space": None, "openings": []})
        t = T.read(d)
        return B.run(t, dict(PROJECT, **{"beyond:40": word}), {"Office": OFFICE})["spaces"][0]
    ground, outside, store = (floor_answered(w) for w in ("ground", "outside", "unconditioned"))
    assert ground["status"] == outside["status"] == store["status"] == "ok"
    # Open below: conduction to the outdoor air, hour by hour - more cooling than
    # the ground, which carries none.
    assert outside["cooling"]["peak"]["total_w"] > ground["cooling"]["peak"]["total_w"]
    # Over a store: the unconditioned temperatures, cooling and heating.
    assert store["cooling"]["peak"]["total_w"] > ground["cooling"]["peak"]["total_w"]
    heat = dict((c["name"], c["w"]) for c in store["heating"]["components"])
    # heating_unconditioned 18 C. Since 2026-12-03 (row 5b-331, the owner's answer on issue
    # #922) the type's layer-only U 0.3 has the inside film added on BOTH sides, the
    # space beyond being unconditioned air: by hand, 1 / (1/0.3 + 2/8.29) = 0.27975 W/m2.K,
    # so 20 m2 x 0.27975 x 3 K = 16.785 W, where it was 20 x 0.3 x 3 = 18 W.
    by_hand = 20.0 * (1.0 / (1.0 / 0.3 + 2.0 / 8.29)) * (21 - 18)
    assert abs(heat["Roof (40)"] - by_hand) < 1e-3, (heat["Roof (40)"], by_hand)


def _office_101_shaped():
    """The ROOM take-off with a partition to an unconditioned store added, at Office 101's
    100 mm blockwork by its layers - Revit's U 8.78 (NEEDS-CHECKING Group CC)."""
    d = copy()
    d["types"]["p"] = {"name": "Blockwork 100", "category": "Walls", "u_w_m2k": 8.78,
                       "shgc": None, "absorptance": 0.7}
    d["spaces"][0]["faces"].append(
        {"element": 13, "type": "p", "side": "wall", "normal": [0.0, 1.0, 0.0],
         "area_m2": 10.0, "beyond": "unconditioned", "beyond_space": None, "openings": []})
    return d


def test_5b331_the_air_films_are_added_to_revits_layer_only_u():
    # FRAGMENT-ISSUES 5b-331, the owner's answer on issue #922 (2026-12-03): "add inside
    # and outside air films (ASHRAE U-values include them)". With the hand check's own
    # inside film, R 0.12 (hi = 1/0.12), and ho 17:
    #   partition, inside film both sides: 1 / (1/8.78 + 0.24)          = 2.826 -> 2.83,
    #       the figure Group CC's hand check of Office 101 gave (Revit's 8.78 before);
    #   outside wall: 1 / (1/0.5 + 0.12 + 1/17)                         = 0.45896;
    #   roof:         1 / (1/0.3 + 0.12 + 1/17)                         = 0.28473;
    #   the window's 2.8 is a product's whole U and is taken as given.
    t = T.read(_office_101_shaped())
    project = dict(PROJECT, inside_surface_coefficient_w_m2k=1 / 0.12)
    i = B.monthly_inputs(t, t.spaces[0], project, OFFICE)
    part = dict((r["name"], r["u_w_m2k"]) for r in i["partitions"])
    walls = dict((r["name"], r["u_w_m2k"]) for r in i["walls"])
    roofs = dict((r["name"], r["u_w_m2k"]) for r in i["roofs"])
    windows = dict((r["name"], r["u_w_m2k"]) for r in i["windows"])
    assert abs(part["Blockwork 100 (13)"] - 1 / (1 / 8.78 + 0.24)) < 1e-5, part
    assert round(part["Blockwork 100 (13)"], 2) == 2.83, part
    assert abs(walls["Ext wall (10)"] - 1 / (1 / 0.5 + 0.12 + 1 / 17.0)) < 1e-5, walls
    assert abs(roofs["Roof (12)"] - 1 / (1 / 0.3 + 0.12 + 1 / 17.0)) < 1e-5, roofs
    assert windows["Window 1200 (11)"] == 2.8, windows
    # Heating takes the same U-values, and a floor on the ground the inside film only.
    h = B.heating_inputs(t, t.spaces[0], project, OFFICE)
    heat = dict((r["name"], r["u_w_m2k"]) for r in h["surfaces"])
    assert heat["Blockwork 100 (13)"] == part["Blockwork 100 (13)"], heat
    # And the run says so.
    r = B.run(t, project, {"Office": OFFICE})
    assert r["spaces"][0]["status"] == "ok", r["spaces"][0]["why"]
    assert B.FILMS_NOTE in r["notes"]


def test_5b331_the_inside_film_is_asked_never_assumed():
    # D-33: the inside coefficient is a value Heron asks for, with ASHRAE's table offered.
    project = dict(PROJECT)
    del project["inside_surface_coefficient_w_m2k"]
    asked = dict((a["input"], a) for a in B.needs(T.read(copy()), project, {"Office": OFFICE}))
    assert "inside_surface_coefficient_w_m2k" in asked, sorted(asked)
    assert "surface_films" in (asked["inside_surface_coefficient_w_m2k"]["offer"] or "")
    r = B.run(T.read(copy()), project, {"Office": OFFICE})
    assert r["spaces"][0]["status"] == "missing" and r["building"]["block_w"] == 0


def test_5b331_people_are_kept_as_the_fraction_the_density_gives():
    # FRAGMENT-ISSUES 5b-331: Office 101's 27.035 m2 at 0.05 people a m2 is 1.35175
    # people - in the gains and in the outdoor air, never rounded to 1. By hand:
    #   people 0.05 x 27.035 = 1.35175; outdoor air 1.35175 x 2.5 + 27.035 x 0.3 = 11.490 L/s
    #   (rounded to 1 person it was 2.5 + 8.1105 = 10.6105 L/s).
    d = copy()
    d["spaces"][0]["area_m2"] = 27.035
    t = T.read(d)
    office = dict(OFFICE, people_per_m2=0.05)
    i = B.monthly_inputs(t, t.spaces[0], PROJECT, office)
    assert abs(i["people"]["count"] - 1.35175) < 1e-9, i["people"]
    assert abs(i["outdoor_air_ls"] - (1.35175 * 2.5 + 27.035 * 0.3)) < 1e-9, i["outdoor_air_ls"]
    r = B.run(t, PROJECT, {"Office": office})
    s = r["spaces"][0]
    assert s["status"] == "ok", s["why"]
    assert abs(s["air"]["people"] - 1.35175) < 1e-9, s["air"]


def test_review2_n2_an_override_cleared_on_the_page_is_cleared():
    brain = _brain()
    with knowledge_folder():
        t = json.dumps(two_offices([-1.0, 0.0, 0.0]))
        base = brain.building_loads(t, {"project": PROJECT, "profiles": {"Office": OFFICE}},
                                    project="project-a")
        bumped = brain.building_loads(t, {"overrides": {"2": {"equipment_w_per_m2": 40}}},
                                      project="project-a")
        cleared = brain.building_loads(t, {"overrides": {"2": {"equipment_w_per_m2": None}}},
                                       project="project-a")
        total = lambda got: got["result"]["spaces"][1]["cooling"]["peak"]["total_w"]
        assert total(bumped) > total(base)
        assert abs(total(cleared) - total(base)) < 1e-6, (total(cleared), total(base))
        assert "2" not in (cleared["inputs"]["overrides"] or {})


def test_review2_n1_the_page_shows_the_checks_the_run_used():
    brain = _brain()
    d = copy()
    d["site"].update(latitude_deg=42.36, longitude_deg=-71.06, named="Boston, MA")
    d["spaces"][0]["faces"][1]["beyond"] = "unknown"
    got = brain.building_loads(json.dumps(d), {"project": dict(PROJECT, **{"beyond:12": "outside"}),
                                               "profiles": {"Office": OFFICE}}, save=False)
    texts = " ".join(f["text"] for f in got["qa"])
    assert "km from" in texts and "the sun is worked out for" in texts, texts
    assert "Heron asks" not in texts                                # 12 was answered
    asked = brain.building_loads(json.dumps(d), {"project": PROJECT}, save=False)
    assert any("the sun is worked out for" in f["text"] for f in asked["qa"])


def test_review2_m2_changing_an_answer_takes_the_confirmation_away():
    d = copy()
    d["spaces"][0]["faces"][1]["beyond"] = "unknown"
    t = T.read(d)
    r = B.confirm(B.run(t, dict(PROJECT, **{"beyond:12": "outside"}), {"Office": OFFICE}), t)
    assert B.confirmed(r, t)
    other = B.run(t, dict(PROJECT, **{"beyond:12": "conditioned"}), {"Office": OFFICE})
    other["geometry_confirmed"] = dict(r["geometry_confirmed"])     # carried over by mistake
    assert not B.confirmed(other, t)


def test_review2_m12_a_wrong_answer_word_is_said_when_asked_again():
    d = copy()
    d["spaces"][0]["faces"][1]["beyond"] = "unknown"
    asked = [a for a in B.needs(T.read(d), dict(PROJECT, **{"beyond:12": "sky"}), {"Office": OFFICE})
             if a["input"] == "beyond:12"]
    assert asked and "'sky'" in asked[0]["why"], asked


def test_5b332_a_table_of_answers_is_read_and_kept():
    # FRAGMENT-ISSUES 5b-332: project["beyond"] = {element: word}, the shape
    # answers() promises beside "beyond:<element>" keys, was dropped by _value(),
    # which took the table for one labelled value - both questions came back.
    d = copy()
    d["spaces"][0]["faces"][1]["beyond"] = "unknown"           # the roof, element 12
    t = T.read(d)
    table = dict(PROJECT, beyond={"12": "outside"})
    labelled = dict(PROJECT, beyond={"value": {"12": "outside"}, "source": "instruction"})
    assert B.answers(table) == {"12": "outside"} == B.answers(labelled)
    assert not [a for a in B.needs(t, table, {"Office": OFFICE})
                if a["input"].startswith("beyond:")]
    r = B.run(t, table, {"Office": OFFICE})
    assert r["spaces"][0]["status"] == "ok", r["spaces"][0]["why"]
    # Kept with the run as the page's own keys: the sheet prints it, the next
    # call remembers it, and the confirmation covers it as the same answer.
    keyed = B.run(t, dict(PROJECT, **{"beyond:12": "outside"}), {"Office": OFFICE})
    assert B.answers(r["inputs"]["project"]) == {"12": "outside"}
    assert B.answers_key(r) == B.answers_key(keyed)
    bad = B.run(t, dict(PROJECT, beyond={"12": "sky"}), {"Office": OFFICE})
    assert bad["spaces"][0]["status"] == "refused"
    assert "beyond:12" in " ".join(bad["spaces"][0]["why"]), bad["spaces"][0]["why"]


def test_5b333_the_chat_answer_names_every_space_not_calculated():
    # FRAGMENT-ISSUES 5b-333 (2): the chat answer said "refused: 3" and listed
    # the three commonest refusal LINES - two for one Space, one for another -
    # so the third refused Space was never named.
    d = copy()
    for n in range(2, 6):
        other = _copy.deepcopy(d["spaces"][0])
        other.update(id=n, unique_id="u%d" % n, number=str(n), name="Office 0%d" % n)
        other["faces"][0]["openings"][0]["area_m2"] = 14.0      # larger than its 13.5 m2 face
        d["spaces"].append(other)
    d["spaces"][1]["faces"][1]["openings"] = [{"element": 99, "kind": "skylight", "type": "g",
                                               "area_m2": 25.0}]   # a second reason, Office 02
    r = B.run(T.read(d), PROJECT, {"Office": OFFICE})
    said = B.summary_text(r)
    assert "refused: 4;" in said, said
    for name in ("2 Office 02", "3 Office 03", "4 Office 04", "5 Office 05"):
        assert name in said, (name, said)
    assert "Office 01" not in said                                 # calculated: on the page
    assert "openings of 25.00 m2 are larger than the 20.00 m2 face" in said, said   # both reasons


def _renamed(d, number, name):
    d["spaces"][0].update(number=number, name=name)
    return d


def test_the_number_is_printed_once_beside_revits_own_name():
    # Revit's own Name of a Space ends with its number, and the read keeps it
    # so: "101 Plant Room 2 101" is what every line said until 2026-12-26.
    # the take-off's own lines, and the element nobody found anything beyond
    unplaced = _renamed(copy(), "101", "Plant Room 2 101")
    unplaced["spaces"][0]["placed"] = False
    said = " ".join(f["text"] for f in T.qa(T.read(unplaced)))
    assert "Space 101 Plant Room 2 is not placed" in said, said
    open_end = _renamed(copy(), "101", "Plant Room 2 101")
    open_end["spaces"][0]["faces"][1]["beyond"] = "unknown"
    asked = T.unknowns(T.read(open_end))
    assert [e["spaces"] for e in asked.values()] == [["101 Plant Room 2"]], asked
    # the summary: the name once, and its own "Space ...: " still taken off
    refused = _renamed(copy(), "101", "Plant Room 2 101")
    refused["spaces"][0]["faces"][0]["openings"][0]["area_m2"] = 14.0
    said = B.summary_text(B.run(T.read(refused), PROJECT, {"Office": OFFICE}))
    line = [w for w in said.splitlines() if w.startswith("Refused - ")]
    assert line and line[0].startswith("Refused - 101 Plant Room 2: "), said
    assert "Plant Room 2 101" not in said and line[0].count("101") == 1, line
    # what was written, read back, and an air system's Spaces
    back = B.read_back([("1", "u1", "Design Cooling Load", "0.00 W", "0.00 W")],
                       _renamed(copy(), "101", "Plant Room 2 101"))
    assert back[0]["space"] == "101 Plant Room 2", back
    import heron_loads_systems as S
    assert S._label({"id": 1, "number": "101", "name": "Plant Room 2 101"}) == "101 Plant Room 2"
    assert S._label({"id": 7, "number": "", "name": ""}) == "7"
    assert T.space_label({"number": "101", "name": "Plant Room 2 101"}) == "101 Plant Room 2"
    assert T.space_label({"number": "1", "name": "Office 01"}) == "1 Office 01"
    assert T.space_label({"number": "101", "name": "101"}) == "101"
    assert T.space_label({"number": "", "name": "Store"}) == "Store"
    assert T.space_label({"number": None, "name": None}) == ""
    # AND NOBODY'S SAVED PROFILE MOVES: the key is read from Revit's own name
    assert B.profile_key({"name": "Plant Room 2 101", "number": "101"}) == "Plant Room 2"


def test_the_number_is_printed_once_in_the_sheet_the_3d_view_and_the_sprinklers():
    # Row 5b-2364: the places that still wrote the number and the name side by
    # side. The CSVs keep the two columns as Revit has them - nothing is joined
    # there.
    import heron_loads_report as R
    import heron_loads_view as V
    import heron_sprinkler_layout as L
    import heron_sprinkler_spacing as S
    twice = "101 Plant Room 2 101"
    ran = B.run(T.read(_renamed(copy(), "101", "Plant Room 2 101")), PROJECT, {"Office": OFFICE})
    assert ran["spaces"][0]["status"] == "ok", ran["spaces"][0]
    page = R.html(ran)
    assert twice not in page and page.count("101 Plant Room 2<") >= 2, page.count("101 Plant Room 2")
    refused = _renamed(copy(), "101", "Plant Room 2 101")
    refused["spaces"][0]["faces"][0]["openings"][0]["area_m2"] = 14.0
    page = R.html(B.run(T.read(refused), PROJECT, {"Office": OFFICE}))
    assert "refused" in page and twice not in page and "101 Plant Room 2" in page
    def air(number, name):
        return "".join(R._air_systems({"systems": [
            {"name": "AHU 1", "status": "ok", "grouped_by": "zone", "figures": [], "air": [],
             "ventilation": [], "spaces": [{"number": number, "name": name}]}]}))
    page = air("101", "Plant Room 2 101")
    assert twice not in page and "101 Plant Room 2" in page, page
    # a name holding HTML's own characters is still written as text
    assert "1 &lt;b&gt;" in air("1", "<b> 1")
    # the 3D view names a Space the same way
    drawn = json.dumps(V.build(T.read(_renamed(copy(), "101", "Plant Room 2 101"))))
    assert "101 Plant Room 2" in drawn and twice not in drawn
    # the sprinkler layout and the spacing check, and a Space with neither
    office = {"id": "u1", "number": "101", "name": "Plant Room 2 101"}
    assert L.rooms({"spaces": [office]})[0]["label"] == "101 Plant Room 2"
    assert S.label(office) == "101 Plant Room 2"
    assert L.rooms({"spaces": [{"id": "u7"}]})[0]["label"] == "u7" == S.label({"id": "u7"})


def test_the_companion_page_names_a_space_by_the_same_rule():
    """`spaceLabel` in companion.js is space_label's rule, run on the same Spaces -
    in node, or not at all: a rule only read is not a rule checked."""
    import subprocess
    with io.open(os.path.join(ROOT, "mcp", "companion", "static", "companion.js"),
                 encoding="utf-8") as f:
        script = f.read()
    assert '(s.number || "") + " "' not in script, "a line still joins the two itself"
    assert script.count("spaceLabel(s)") >= 3, "the page's lines ask spaceLabel"
    node = shutil.which("node")
    if not node:
        print("  NOT CHECKED: node is not on this machine, so spaceLabel was not run")
        return
    rule = script[script.index("function spaceLabel(s) {"):]
    rule = rule[:rule.index(chr(10) + "}") + 2]
    asked = [{"number": "101", "name": "Plant Room 2 101"}, {"number": "1", "name": "Office 01"},
             {"number": "101", "name": "101"}, {"number": "", "name": "Store"},
             {"number": None, "name": None}, {"number": " 7 ", "name": " Hall 7 "},
             {"number": "101", "name": "101 Lobby"}, {}]
    ran = subprocess.run([node, "-e", rule + chr(10) + "console.log(JSON.stringify(%s.map(spaceLabel)))"
                          % json.dumps(asked)], capture_output=True, timeout=60)
    assert ran.returncode == 0, ran.stderr.decode("utf-8", "replace")
    assert json.loads(ran.stdout.decode("utf-8")) == [T.space_label(s) for s in asked]


# --- the seam and the tool (Task 5) - through heron_brain, which needs no MCP SDK

def _brain():
    sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))
    import heron_brain
    return heron_brain


def _files(folder):
    return [os.path.join(d, f) for d, _s, fs in os.walk(folder) for f in fs]


def test_seam_calculates_and_keeps_the_run():
    brain = _brain()
    with knowledge_folder() as tmp:
        got = brain.building_loads(json.dumps(ROOM),
                                   json.dumps({"project": PROJECT, "profiles": {"Office": OFFICE}}),
                                   project="project-a", project_name="t")
        assert not got["asked"] and got["result"]["spaces"][0]["status"] == "ok"
        assert "Spaces calculated: 1;" in got["said"] and " kW (" in got["said"]
        assert "Office 01" not in got["said"]                  # never the rows
        assert H.NOT_HAP in got["said"] and "compliant" not in got["said"].lower()
        assert got["saved"] and got["saved"].startswith(tmp)
        # AND THE PAGE'S OWN WORDS (2026-12-22): one short line, for the modeller.
        page = got["page"]
        assert page.startswith("1 Space calculated.") and " kW" in page, page
        assert "\n" not in page and len(page) < 300 and "D-33" not in page, page
        assert "Give them as inputs" not in page and "engineer approves" in page, page


def test_seam_asks_and_calculates_nothing():
    brain = _brain()
    with knowledge_folder() as tmp:
        project = dict(PROJECT)
        del project["room_dry_bulb_c"]
        got = brain.building_loads(json.dumps(ROOM),
                                   {"project": project, "profiles": {"Office": OFFICE}},
                                   project="project-a")
        assert [a["input"] for a in got["asked"]] == ["room_dry_bulb_c"]
        assert got["result"] is None and "Nothing was calculated" in got["said"]
        assert got["page"] == "Nothing was calculated - 1 value is still needed, listed on this page."
        assert not [f for f in _files(tmp) if f.endswith(".json") and ".loads" in f]


def test_seam_remembers_the_last_answers():
    brain = _brain()
    with knowledge_folder():
        brain.building_loads(json.dumps(ROOM), {"project": PROJECT,
                                                "profiles": {"Office": OFFICE}},
                             project="project-a")
        again = brain.building_loads(json.dumps(ROOM), {}, project="project-a")
        assert not again["asked"] and again["result"]["spaces"][0]["status"] == "ok"


def test_seam_5b332_a_later_table_changes_only_its_own_answers():
    # Through the tool's own path: a table given in one call is kept per
    # element, so a later table that answers one element again replaces that
    # answer and leaves the other - never the whole table for the new one.
    brain = _brain()
    d = copy()
    d["spaces"][0]["faces"][0]["beyond"] = "unknown"           # the wall, element 10
    d["spaces"][0]["faces"][1]["beyond"] = "unknown"           # the roof, element 12
    with knowledge_folder():
        first = brain.building_loads(json.dumps(d), {
            "project": dict(PROJECT, beyond={"10": "outside", "12": "outside"}),
            "profiles": {"Office": OFFICE}}, project="project-a")
        assert not first["asked"], first["asked"]
        assert first["result"]["spaces"][0]["status"] == "ok"
        again = brain.building_loads(json.dumps(d), {"project": {"beyond": {"12": "conditioned"}}},
                                     project="project-a")
        assert not again["asked"], again["asked"]
        assert B.answers(again["result"]["inputs"]["project"]) == {"10": "outside",
                                                                   "12": "conditioned"}


def test_seam_5b333_a_run_is_kept_only_while_keep_says_so():
    # FRAGMENT-ISSUES 5b-333 (1): a Recalculate overtaken by a fresh read of the
    # model saved its run AFTER the fresh one - so the newest run kept was a
    # building no longer there. The Companion hands the brain `keep`, which
    # saves only while the page still holds the take-off the run came from.
    brain = _brain()
    inputs = {"project": PROJECT, "profiles": {"Office": OFFICE}}
    with knowledge_folder():
        try:
            gone = brain.building_loads(json.dumps(ROOM), inputs, project="project-a",
                                        keep=lambda save: (False, None))
        except TypeError as no_keep:                        # the old seam takes no keep
            gone = {"saved": "", "said": "no keep: %s" % no_keep}
        assert gone["saved"] is None and "NOT KEPT" in gone["said"], gone["said"]
        assert "NOT KEPT" in gone["page"], gone["page"]
        assert not B.runs("project-a")
        kept = brain.building_loads(json.dumps(ROOM), inputs, project="project-a",
                                    keep=lambda save: (True, save()))
        assert kept["saved"] and len(B.runs("project-a")) == 1


def test_seam_refuses_an_unreadable_takeoff():
    got = _brain().building_loads("not json", {})
    assert got["result"] is None and "Nothing was calculated" in got["said"]


def test_the_building_total_carries_the_air_and_the_load_per_square_metre():
    # The page's summary row (2026-10-04) shows these; the page adds nothing up
    # itself (mcp/companion README rule 4), so the brain does.
    r = B.run(bad_second_office(), PROJECT, {"Office": OFFICE})
    ok = [s for s in r["spaces"] if s["status"] == "ok"]
    b = r["building"]
    assert b["spaces"] == 2 and b["calculated"] == 1 == len(ok)
    assert abs(b["supply_ls"] - ok[0]["supply_ls"]) < 1e-9
    assert abs(b["outdoor_air_ls"] - ok[0]["outdoor_air_ls"]) < 1e-9
    assert abs(b["calculated_area_m2"] - ok[0]["area_m2"]) < 1e-9
    assert abs(b["block_w_per_m2"] - b["block_w"] / ok[0]["area_m2"]) < 1e-9
    nothing = B._block([])
    assert nothing["calculated"] == 0 and nothing["block_w_per_m2"] is None


def _confirmed_rows():
    t = T.read(ROOM)
    r = B.confirm(B.run(t, PROJECT, {"Office": OFFICE}), t, "test")
    return t, B.finalize_rows(t, r)


def test_read_back_matches_what_finalize_wrote():
    # The first real Finalize (Project2, 2026-10-05) wrote the Spaces right, but
    # its read-back asked for them by typed ids, which the add-in refuses - so
    # the read-back is the take-off read again, compared value by value.
    t, rows = _confirmed_rows()
    fresh = copy()
    fresh["spaces"][0]["current"] = {field: new for _sid, _uid, field, _was, new in rows}
    back = B.read_back(rows, fresh)
    assert len(back) == len(rows) == 3 and all(b["ok"] for b in back)
    assert back[0]["space"] and back[0]["written"] == rows[0][4]


def test_read_back_allows_revits_rounding_and_says_what_does_not_match():
    t, rows = _confirmed_rows()
    fresh = copy()
    written = {field: new for _sid, _uid, field, _was, new in rows}
    shown = dict(written)
    # Revit prints its own rounding - "238 L/s" for 237.6 - and thousands grouped.
    cool = B._number_in(written["Design Cooling Load"])
    shown["Design Cooling Load"] = "{:,.0f} W".format(cool)
    shown["Design Heating Load"] = "1 W"                           # an edit made in Revit
    fresh["spaces"][0]["current"] = shown
    back = {b["parameter"]: b for b in B.read_back(rows, fresh)}
    assert back["Design Cooling Load"]["ok"]
    assert not back["Design Heating Load"]["ok"] and back["Design Heating Load"]["reads"] == "1 W"
    fresh["spaces"][0]["current"] = {}
    assert not any(b["ok"] for b in B.read_back(rows, fresh))     # nothing readable is no match
    assert B._number_in("3.300,5 W") == 3300.5 and B._number_in("238,0 L/s") == 238.0
    assert B._number_in("") is None and B._number_in(None) is None


def test_read_back_in_kw_never_passes_a_lost_load():
    # The tolerance was one whole unit shown: on a project in kW a room's whole
    # load, so 0.85 kW written and 0.00 kW read was "ok" (2026-12-21).
    fresh = copy()
    sid = fresh["spaces"][0]["id"]
    field = "Design Cooling Load"
    def ok(written, reads):
        fresh["spaces"][0]["current"] = {field: reads}
        return B.read_back([(sid, "u", field, "", written)], fresh)[0]["ok"]
    assert not ok("0.85 kW", "0.00 kW") and not ok("1.40 kW", "0.90 kW")
    assert ok("0.85 kW", "0.850 kW") and ok("3300 W", "3 300 W") and ok("237.6 L/s", "238 L/s")
    assert ok("3.30 kW", "3.3 kW") and not ok("850 W", "0.85 W")


def test_supply_air_is_sized_at_the_most_sensible_hour():
    # Infiltration moves the largest TOTAL to a humid month while the most
    # sensible heat stays in another - the airflow follows the sensible.
    office = dict(OFFICE, infiltration_ach=1)
    row = B.run(copy(), PROJECT, {"Office": office})["spaces"][0]
    hours, peak = row["cooling"]["hours"], row["cooling"]["peak"]
    most = max(h["sensible_w"] for h in hours)
    assert most > peak["sensible_w"] + 1.0, "this case must have two different hours"
    one = B.HVAC.run("supply_airflow", {
        "sensible_load_w": most, "supply_dry_bulb_c": PROJECT["supply_dry_bulb_c"],
        "room_dry_bulb_c": PROJECT["room_dry_bulb_c"], "room_rh_pct": PROJECT["room_rh_pct"],
        "altitude_m": PROJECT["altitude_m"]})
    assert abs(row["supply_ls"] - one["data"]["supply_ls"]) < 0.01


def test_finalize_makes_the_schedule_of_what_it_wrote():
    # Ajmal, 2026-10-05: Finalize also makes the Spaces schedule - named the way
    # the calculation is named, with every value Finalize writes.
    assert B.SCHEDULE_NAME == "HVAC Load Calculation - Spaces"
    assert B.SCHEDULE_FIELDS[:2] == ("Number", "Name")
    assert all(f in B.SCHEDULE_FIELDS for f in B.FINALIZE_FIELDS)


def test_5b335_finalize_says_the_true_reason_a_diffuser_was_not_written():
    # FRAGMENT-ISSUES 5b-335: the filter handed over none of the three diffusers
    # (rowsUnmatched 3) and the page said they "sit on a level no calculated
    # Space is on, or their family's flow is not tied to its connector" - a
    # list of maybes, and the wrong one first. Each reason is now the one
    # SET_AIR_TERMINAL_FLOW gave, as the add-in reports it.
    said = getattr(B, "diffusers_said", None)
    assert said is not None, "the brain has no diffusers_said"
    written, lines = said({"changed": "0", "rowsUnmatched": "3", "alreadyThatFlow": "0 item(s)",
                           "noFlowParameter": "0 item(s)", "refused": "0 item(s)",
                           "notATerminal": "0 item(s)", "builtInDisagrees": "0 item(s)",
                           "badRows": "0"}, 3)
    text = " ".join(lines)
    assert written == 0 and "0 of 3" in text, text
    assert "3 were not among the air terminals" in text, text
    assert "family" not in text and "level" not in text, text
    written, lines = said({"changed": "1", "noFlowParameter": "2 item(s) [352700, 352701]",
                           "alreadyThatFlow": "0 item(s)", "rowsUnmatched": "0"}, 3)
    text = " ".join(lines)
    assert written == 1 and "1 of 3" in text and "352700, 352701" in text, text
    assert "no parameter" in text and "were not among" not in text, text
    written, lines = said({"changed": "3", "alreadyThatFlow": "0 item(s)"}, 3)
    assert written == 3 and lines == ["Diffusers: 3 of 3 written with their Space's share of "
                                      "the supply air, each read back through its connector."], lines


def test_5b335_a_second_finalize_finds_the_schedule_already_there():
    # The second Finalize's schedule step threw - Revit refuses a second
    # schedule of that name - where docs/44 s12.8 says it is said to be there.
    made = getattr(B, "schedule_made", None)
    assert made is not None, "the brain has no schedule_made"
    assert made(["Space Schedule", "HVAC Load Calculation - Spaces"])
    assert made([" hvac load calculation - spaces "])           # as Revit compares view names
    assert not made(["HVAC Load Calculation - Spaces 2", "Space Schedule"]) and not made([])


def _calculated(brain):
    return brain.building_loads(json.dumps(ROOM), {"project": PROJECT,
                                                   "profiles": {"Office": OFFICE}},
                                project="project-a", save=False)


def test_report_goes_to_the_folder_the_modeller_chose_and_is_remembered():
    # Ajmal, 2026-10-04: "I can give the location" - the sheet goes where he
    # says, straight into that folder, and that folder is offered next time.
    brain = _brain()
    with knowledge_folder():
        got = _calculated(brain)
        assert got.get("report_folder") is None             # nothing chosen yet
        chosen = tempfile.mkdtemp(prefix="heron-report-")
        try:
            wrote = brain.loads_report(got["takeoff"], got["result"], folder=chosen,
                                       project="project-a", project_name="t")
            assert wrote["ok"] and wrote["folder"] == chosen
            assert os.path.dirname(wrote["html"]) == chosen and os.path.isfile(wrote["html"])
            assert B.report_folder("project-a") == chosen
            assert _calculated(brain)["report_folder"] == chosen
            again = brain.loads_report(got["takeoff"], got["result"], project="project-a")
            assert again["ok"] and again["folder"] == chosen
            # The note that remembers the folder is not a run.
            assert all(r["run_id"] for r in B.runs("project-a"))
        finally:
            shutil.rmtree(chosen, ignore_errors=True)


def test_a_report_folder_that_is_not_there_is_refused_and_nothing_is_written():
    brain = _brain()
    with knowledge_folder():
        got = _calculated(brain)
        missing = os.path.join(tempfile.mkdtemp(prefix="heron-report-"), "not-there")
        said = brain.loads_report(got["takeoff"], got["result"], folder=missing,
                                  project="project-a")
        assert said["ok"] is False and "not a folder" in said["said"]
        assert not os.path.exists(missing) and B.report_folder("project-a") is None
        relative = brain.loads_report(got["takeoff"], got["result"], folder="reports",
                                      project="project-a")
        assert relative["ok"] is False and B.report_folder("project-a") is None
        assert raises(ValueError, B.set_report_folder, "project-a", "reports")


def test_a_remembered_folder_that_was_removed_falls_back_to_the_usual_place():
    brain = _brain()
    with knowledge_folder() as tmp:
        got = _calculated(brain)
        chosen = tempfile.mkdtemp(prefix="heron-report-")
        B.set_report_folder("project-a", chosen)
        shutil.rmtree(chosen)
        wrote = brain.loads_report(got["takeoff"], got["result"], project="project-a")
        assert wrote["ok"] and wrote["folder"] != chosen and wrote["folder"].startswith(tmp)


def test_tool_reads_the_envelope_checks_the_pin_and_tells_only_totals():
    sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))
    import heron_tools as TOOLS
    server = TOOLS.server_text()
    body = server[server.index("def revit_building_loads("):]
    body = body[:body.index(chr(10) + "@server.tool()")]
    assert '_through(revit_read, reply_out=out)(' in body
    # D-59: links are read only when the modeller asks - absent means host only.
    assert '"REPORT_SPACE_ENVELOPE", "includeLinks=true" if include_links else ""' in body
    assert "include_links: bool = False" in body
    assert body.index("if pinned.check(reply):") < body.index("brain.building_loads(")
    assert "LOADS_PANEL.open(document, answer, _pin_identity())" in body
    assert "revit_change" not in body and "_change(" not in body
    assert TOOLS.TOOLS.get("revit_building_loads") == (TOOLS.ANALYZE, "run_fragment_read")


if __name__ == "__main__":
    sys.exit(run_all(sys.modules[__name__]))
