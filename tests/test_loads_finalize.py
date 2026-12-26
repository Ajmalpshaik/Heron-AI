# -*- coding: utf-8 -*-
# Heron-Agent:  HERON-MEP-HVD-001
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Finalize, the server's own code, run against a stand-in Revit - docs/44 s12.8
and FRAGMENT-ISSUES 5b-335.

    python tests/test_loads_finalize.py

WHAT IT PROVES
  _loads_finalize hands the diffusers over by category with NO level - one
  placed with no level parameter is on none, and on 2026-10-06 none of three
  was handed over - and lets the file of ids pick which are written; puts
  every diffuser not written down to the reason SET_AIR_TERMINAL_FLOW gave,
  never to a list of maybes; looks for the Spaces schedule before making it,
  so a second Finalize says it is there instead of letting Revit refuse a
  second one of that name - and still makes it when the schedules cannot be
  read; and counts the undo entries it made.

  D-195 (accepted 2026-12-03, row 5b-314): the Space values, the schedule
  when it is made, the air terminals handed over and the diffusers' flows go
  as ONE request - the first three as steps of the diffuser write - so Revit's
  undo list gains ONE entry. The Space step requires its `applied`, so a
  stale row refuses the whole request and no diffuser is written. Seen to
  FAIL on the server as it stood: two calls, two entries.

  A DISCARD IN REVIT WROTE NOTHING, and Finalize, the Sprinkler Layout's
  Place and the element table's Apply all say so. The add-in answers `ok` to
  a run the modeller then discarded (D-126), with the counts of a change it
  no longer holds; until 2026-12-21 all three read `ok` alone and told the
  modeller the loads were written and the heads placed.

WHAT IT DOES NOT PROVE
  That Revit does any of it. The stand-in answers the way the add-in's
  replies read on 2026-10-06; the proof is Group CC on a real model.

EXITS 3 when the MCP server will not import here (no MCP SDK) - NOT RUN,
which is not a pass. Every check below runs where it does import.
"""

from __future__ import print_function

import copy as _copy
import json
import os
import shutil
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
for part in (("mcp", "client"), ("mcp", "server"), ("brain",), ("tests",)):
    sys.path.insert(0, os.path.join(ROOT, *part))

sys.path.insert(0, os.path.join(ROOT, "tests", "support"))
import heron_failure as FAILURE                                 # noqa: E402
import scratch_audit                                            # noqa: E402

# This run's audit lines go to a scratch folder, never the owner's real
# trail (FRAGMENT-ISSUES row 5b-1070).
scratch_audit.plant()

FAILURES = []


def check(condition, what):
    print("  %s %s" % ("ok  " if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def building():
    """One office with two diffusers in it, calculated and confirmed."""
    import heron_building_loads as B
    import heron_takeoff as T
    from test_takeoff import ROOM
    from test_building_loads import PROJECT, OFFICE
    d = _copy.deepcopy(ROOM)
    d["spaces"][0]["terminals"] = ["501", "502"]
    t = T.read(json.dumps(d))
    return t, json.dumps(d), B.confirm(B.run(t, PROJECT, {"Office": OFFICE}), t, "test")


class StandIn(object):
    """The add-in, as Finalize meets it through _through: one answer per capability. The
    take-off read again after the write holds what was written."""

    def __init__(self, server, takeoff_json, written_json, flows, schedules):
        self.calls = []
        self.reads = [takeoff_json, written_json]
        self.answers = {
            "REPORT_SPACE_ENVELOPE": {"ok": True, "provides": {"takeoffJson": takeoff_json}},
            "FILTER_ELEMENTS_BY_CATEGORY": {"ok": True,
                                            "provides": {"elements": "2 item(s) [a, b]"}},
            # With Revit's own count, which is what says it is on the undo list.
            "SET_AIR_TERMINAL_FLOW": {"ok": True, "provides": flows,
                                      "changes": {"events": 1, "unreadable": 0,
                                                  "witnessed": True, "total": 3}},
            # The read-back of the diffusers' airflow per Space. The server
            # asked REPORT_SPACE_AIRFLOW until it was merged into
            # READ_SPACE_LOADS on 2026-11-01.
            "READ_SPACE_LOADS": {"ok": True, "provides": {}},
            "CREATE_SCHEDULE": {"ok": True, "provides": {"created": "1 item(s) [id 9]"}},
        }
        self.table_applies = 0
        self.refuse_stale = False
        self.also = {}
        server._through = self.through
        self.outcome_of = server._failure_outcome

        def apply_table(rows, identity=None):
            self.table_applies += 1
            return "Wrote the Space values.", {"applied": True}
        self.table = getattr(server, "_heron_real_apply_table", server._apply_table)
        server._heron_real_apply_table = self.table
        server._apply_table = apply_table
        server._moved_since = lambda identity: None
        server._schedule_names = lambda: schedules

    def through(self, tool, reply_out=None, origin="chat", steps=None):
        def call(capability, values="", expect_from=""):
            self.calls.append((capability, values, expect_from, list(steps or [])))
            reply = self.answers.get(capability, {"ok": False, "error": "not_stood_in"})
            if steps and self.refuse_stale:
                # The add-in's answer when the Space step's `applied` is false.
                reply = {"ok": False, "error": "setup_refused",
                         "message": "The step 'set-parameter-values-by-id' did not do its "
                                    "work ('applied' is false)"}
            if capability == "REPORT_SPACE_ENVELOPE":
                read = self.reads[min(len(self.ran(capability)) - 1, 1)]
                reply = {"ok": True, "provides": {"takeoffJson": read}}
            if capability in self.also:
                reply = (dict(reply, **self.also[capability])
                         if self.also[capability] is not None else None)
            if reply_out is not None:
                reply_out["reply"] = reply
                # HOW IT ENDED, as revit_change's own body says it of a failure.
                failure = FAILURE.analyse(reply, writes=True)
                if failure is not None:
                    reply_out["how"] = self.outcome_of(failure)
            return "%s answered" % capability
        return call

    def ran(self, capability):
        return [c for c in self.calls if c[0] == capability]


#: What the add-in adds to an `ok` reply when the modeller pressed Discard and
#: the rollback held (RevitFragment.WithAnswer, WithVerdict).
DISCARDED = {"asked": True, "kept": False, "applied": False, "rolledBack": True,
             "verdictKind": "discarded"}


def finalize(server, flows, schedules, stale=False, also=None):
    import heron_building_loads as B
    t, raw, result = building()
    written = json.loads(raw)
    written["spaces"][0]["current"] = dict((field, new) for _sid, _uid, field, _was, new
                                           in B.finalize_rows(t, result))
    revit = StandIn(server, raw, json.dumps(written), flows, schedules)
    revit.refuse_stale = stale
    revit.also = dict(also or {})
    return revit, server._loads_finalize(t, result, ("t", "", "1"))


def lost(server):
    """The answer never came, or came while Revit was still at it."""
    print()
    print("An answer that never came is not 'nothing was written'")
    for name, reply in (("lost", None),
                        ("still running", {"ok": False, "error": "still_running",
                                           "message": "Revit is still working."}),
                        ("a rollback not confirmed", {"ok": False, "error": "fragment_threw",
                                                      "message": "It threw.",
                                                      "rolledBack": False})):
        revit, got = finalize(server, {"changed": "2"}, ["Other"],
                              also={"SET_AIR_TERMINAL_FLOW": reply})
        said = got.get("said") or ""
        check(got.get("ok") is False and said.startswith("Heron cannot say whether")
              and "Nothing was written" not in said and "undo list" in said
              and "finalized" not in got,
              "%s: Finalize says it cannot say, and where to look - %r" % (name, said[:60]))
    revit, got = finalize(server, {"changed": "2"}, ["Other"], also={
        "SET_AIR_TERMINAL_FLOW": {"ok": False, "error": "fragment_threw",
                                  "message": "It threw.", "rolledBack": True}})
    check((got.get("said") or "").startswith("Nothing was written"),
          "and a rollback that held still says nothing was written")
    revit, got = finalize(server, {"changed": "2"}, None, also={"CREATE_SCHEDULE": None})
    said = got.get("said") or ""
    check(got.get("ok") and "cannot say whether the schedule" in said
          and "was not made" not in said,
          "the schedule asked for on its own, its answer lost, is not said to be not made")


def discarded(server):
    """The modeller pressed Discard in Revit - at each of the three panels."""
    print()
    print("Discarded in Revit: nothing was written, and nothing says it was (D-126)")
    revit, got = finalize(server, {"changed": "2"}, [],
                          also={"SET_AIR_TERMINAL_FLOW": DISCARDED})
    said = got.get("said") or ""
    check(got.get("ok") is False and said.startswith("Nothing was written"),
          "Finalize says nothing was written - found ok=%r, %r" % (got.get("ok"), said[:60]))
    check("undo list" not in said and "Made the schedule" not in said
          and "Diffusers:" not in said and "finalized" not in got,
          "and claims no undo entry, no schedule and no diffuser")
    revit, got = finalize(server, {"changed": "2"}, [], also={
        "SET_AIR_TERMINAL_FLOW": dict(DISCARDED, rolledBack=False)})
    said = got.get("said") or ""
    check(got.get("ok") is False and "Nothing was written" not in said
          and "look at the Spaces in Revit" in said,
          "a Discard whose rollback Revit did not confirm sends them to look instead")
    revit, got = finalize(server, {"changed": "2"}, None, also={"CREATE_SCHEDULE": DISCARDED})
    said = got.get("said") or ""
    check(got.get("ok") and "Made the schedule" not in said and "was not made" in said
          and "is a second" not in said,
          "the schedule asked for on its own and discarded is not said to be made")
    revit, got = finalize(server, {"changed": "0"}, ["Space Schedule Heron"], also={
        "SET_AIR_TERMINAL_FLOW": {"verdictKind": "unchanged", "rolledBack": True}})
    check("One new entry" not in (got.get("said") or "")
          and "no new entry" in (got.get("said") or ""),
          "and a Finalize Revit counted no change in promises no undo entry (D-160)")

    import heron_sprinkler_layout as LAYOUT
    kept = (LAYOUT.plan, LAYOUT.changed, server._read_layout_rooms, LAYOUT.read_back)
    LAYOUT.plan = lambda result, level: {"rooms": ["u1"], "symbol": "F: T", "level": level,
                                         "points": "0,0,0", "count": 4}
    LAYOUT.changed = lambda *a: []
    LAYOUT.read_back = lambda *a: {"text": "4 of 4 heads found.", "rooms": []}
    server._read_layout_rooms = lambda keys: ({}, None)
    try:
        for also, ok, words in (({}, True, "Placed on level L1"),
                                (DISCARDED, False, "Nothing was placed"),
                                (dict(DISCARDED, rolledBack=False), False,
                                 "look at the level in Revit")):
            revit.answers["PLACE_FAMILY_INSTANCES"] = dict(
                {"ok": True, "provides": {"placed": "4", "failed": "0"}}, **also)
            got = server._sprinkler_layout_place({}, {}, {}, "L1", None)
            check(got.get("ok") is ok and words in got.get("said", "")
                  and ("placed" in got) is ok,
                  "Place: %r - %r" % (words, (got.get("said") or "")[:70]))
    finally:
        LAYOUT.plan, LAYOUT.changed, server._read_layout_rooms, LAYOUT.read_back = kept

    revit.answers["SET_PARAMETER_VALUES_BY_ID"] = {"ok": True, "provides": {"resultJson": json.dumps(
        {"applied": True, "readBack": [{"id": 1, "name": "Mark", "value": "new"}]})}}
    rows = [("1", "u", "Mark", "old", "new", "")]
    _text, result = revit.table(rows)
    check(result.get("applied") is True, "the table's Apply, kept, is applied")
    revit.also = {"SET_PARAMETER_VALUES_BY_ID": DISCARDED}
    _text, result = revit.table(rows)
    check(result.get("applied") is False and not result.get("readBack"),
          "and discarded, is not - so the page keeps the values Revit holds")


def steps_of(call):
    return [step[0] for step in call[3]]


def main():
    home = tempfile.mkdtemp(prefix="heron-finalize-")
    had = os.environ.get("HERON_KNOWLEDGE")
    os.environ["HERON_KNOWLEDGE"] = home
    try:
        try:
            import heron_mcp_server as server
        except BaseException as absent:             # noqa: BLE001 - an install, not a defect
            print("Finalize against a stand-in Revit")
            print("  NOT RUN - the MCP server will not import here: %s: %s"
                  % (type(absent).__name__, absent))
            print("  This proves nothing either way. Install the SDK: pip install --user mcp")
            return 3
        import heron_building_loads as B

        print("Finalize hands the diffusers over with no level (5b-335)")
        revit, got = finalize(server, {"changed": "2", "alreadyThatFlow": "0 item(s)"},
                              [B.SCHEDULE_NAME])
        flow = revit.ran("SET_AIR_TERMINAL_FLOW")
        steps = flow[0][3] if flow else []
        handed = [step for step in steps if step[0] == "FILTER_ELEMENTS_BY_CATEGORY"]
        check(got.get("ok") and handed and handed[0][1] == "category=Air Terminals"
              + chr(10) + "levelId=none",
              "the air terminals are asked for by category with no level")
        check(len(flow) == 1 and steps_of(flow[0]) == ["SET_PARAMETER_VALUES_BY_ID",
                                                        "FILTER_ELEMENTS_BY_CATEGORY"],
              "and written in ONE request: the Space values, then the air terminals, as "
              "steps of the diffuser write (D-195) - %r" % (steps_of(flow[0]) if flow else None))
        space = [step for step in steps if step[0] == "SET_PARAMETER_VALUES_BY_ID"]
        check(space and space[0][1].startswith("rows=") and space[0][2] == "applied",
              "the Space step carries its rows and requires its own `applied`")
        check(revit.table_applies == 0 and len(revit.calls) == len(
              [c for c in revit.calls if c[0] != "SET_PARAMETER_VALUES_BY_ID"]),
              "the Space values are not sent as a change of their own")
        said = got.get("said") or ""
        check("Diffusers: 2 of 2 written" in said
              and "each read back through its connector" in said,
              "it says both diffusers were written, from the fragment's own count")
        check("Read back from Revit: 3 of 3 values hold what was written" in said,
              "and the Space values are read back from the take-off read again")

        print()
        print("A second Finalize finds the schedule already there")
        check(not revit.ran("CREATE_SCHEDULE"),
              "the schedule already in the model is not asked for again")
        check("is already in the model" in said
              and "One new entry in Revit's undo list, holding the Space values and the "
              "diffusers" in said, "it says the schedule is there, and counts ONE undo entry")

        _revit, got = finalize(server, {"changed": "2"}, [B.SCHEDULE_NAME],
                               also={"SET_AIR_TERMINAL_FLOW": {"changes": None}})
        said = got.get("said") or ""
        check("One new entry in Revit's undo list" not in said
              and "look there before pressing Ctrl+Z" in said,
              "an answer with no change report claims no undo entry")

        print()
        print("Each diffuser not written, with the reason Revit gave")
        revit, got = finalize(server, {"changed": "1", "noFlowParameter": "1 item(s) [502]",
                                       "rowsUnmatched": "0"}, ["Space Schedule"])
        said = got.get("said") or ""
        check("Diffusers: 1 of 2 written" in said and "(502)" in said
              and "no parameter" in said,
              "the one not written is named, with its family's flow tied to no parameter")
        check("sit on a level" not in said and "already held that flow, sit" not in said,
              "never the old list of maybes")
        flow = revit.ran("SET_AIR_TERMINAL_FLOW")
        check(not revit.ran("CREATE_SCHEDULE") and flow
              and "CREATE_SCHEDULE" in steps_of(flow[0]) and "Made the schedule" in said,
              "with no such schedule in the model, the schedule is made - as a step of the "
              "same request")
        check("One new entry in Revit's undo list, holding the Space values, the schedule "
              "and the diffusers" in said, "still ONE undo entry")

        print()
        print("When the model's schedules cannot be read")
        revit, got = finalize(server, {"changed": "2"}, None)
        flow = revit.ran("SET_AIR_TERMINAL_FLOW")
        check(len(revit.ran("CREATE_SCHEDULE")) == 1 and flow
              and "CREATE_SCHEDULE" not in steps_of(flow[0]),
              "the schedule is still asked for, on its own after - tried blind it could "
              "refuse, and as a step take the Space values back with it")
        check("the schedule, made on its own after, is a second" in (got.get("said") or ""),
              "and the answer says it is a second undo entry")

        print()
        print("A stale Space row refuses the whole request (D-195's negative)")
        revit, got = finalize(server, {"changed": "2"}, ["Space Schedule"], stale=True)
        said = got.get("said") or ""
        check(not got.get("ok") and said.startswith("Nothing was written"),
              "Finalize says nothing was written")
        check(len(revit.ran("SET_AIR_TERMINAL_FLOW")) == 1
              and not revit.ran("CREATE_SCHEDULE") and revit.table_applies == 0,
              "one request was sent, and nothing was sent after it")
        check("Read back" not in said and "Diffusers:" not in said,
              "and no diffuser or read-back is reported as if written")

        lost(server)
        discarded(server)
    finally:
        if had is None:
            os.environ.pop("HERON_KNOWLEDGE", None)
        else:
            os.environ["HERON_KNOWLEDGE"] = had
        shutil.rmtree(home, ignore_errors=True)

    print()
    if FAILURES:
        print("FAILED - %d" % len(FAILURES))
        for line in FAILURES:
            print("  - %s" % line)
        return 1
    print("PASSED - Finalize hands the diffusers over with no level, says why one was not "
          "written, and makes the schedule once.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
