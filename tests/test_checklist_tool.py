# -*- coding: utf-8 -*-
# Heron-Agent:  HERON-QA-BIM-011
# Heron-Step:   18
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The chat's `heron_checklist` tool, through the real fragment contracts (docs/50).

    python tests/test_checklist_tool.py

WHAT IT PROVES
  1. It is declared at revit_read's own level and operation - ANALYZE,
     run_fragment_read - because its run reads the model through that door.
  2. A checklist is saved through the real fragment cards: a typo in a value,
     a rule on an output the card does not declare and a capability that
     changes the model are each refused by name; HERON'S STARTER passes every
     check against today's cards, so the example cannot rot unseen.
  3. A run goes through revit_read's own body to a stand-in Revit - one
     run_fragment_read per check, never a write - and reads PASS and FAIL off
     the reply, with the failing ids; with no Revit it sends nothing and every
     check is NOT RUN.
  4. list, show and delete work, and an unknown action is named.

It needs the MCP SDK and exits 3 without it - NOT a pass. The store, the rule
and the run against a stand-in server, which need nothing, are
tests/test_checklists.py.
"""

from __future__ import print_function

import json
import os
import re
import shutil
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))
sys.path.insert(0, os.path.join(ROOT, "tests", "support"))
import scratch_audit                                            # noqa: E402

# This run's audit lines go to a scratch folder, never the owner's real
# trail (FRAGMENT-ISSUES row 5b-1070).
scratch_audit.plant()

FAILURES = []


def check(condition, what):
    print("  %-5s %s" % ("ok" if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


class StandIn(object):
    """A Revit that answers every read from one reply and remembers each ask."""

    revit_version = "2024"
    pid = 4242

    def __init__(self, reply):
        self.reply, self.asked = reply, []

    def request(self, op, op_args=None, **_ignored):
        self.asked.append((op, dict(op_args or {})))
        return self.reply

    def close(self):
        pass


def reply_with(**provides):
    base = {"notLoaded": "0 item(s)", "unloaded": "0 item(s)", "unresolved": "0 item(s)", "unplaced": "0 item(s)",
            "unenclosed": "0 item(s)", "elements": "0 item(s)"}
    base.update(provides)
    return {"ok": True, "document": "Project1", "documentPath": "C:/jobs/Project1.rvt",
            "projectKey": "key-1", "wasActiveDocument": True, "provides": base,
            "providesCount": len(base), "elementsCounted": 1234}


def tool(home):
    print("the MCP tool")
    os.environ["HERON_DATA"] = home
    import heron_mcp_server as S
    import heron_tools as T
    check(T.TOOLS.get("heron_checklist") == (T.ANALYZE, "run_fragment_read"),
          "declared at revit_read's own level and operation")
    body = getattr(S.heron_checklist, "__wrapped__", S.heron_checklist)

    said = body("save", name="Typo", checks=json.dumps([
        {"sentence": "every room is placed", "capability": "SELECT_UNENCLOSED_ROOMS",
         "values": "includeRooms=true\nincludeSpacs=false", "rule": "unplaced == 0"}]))
    check("'includeSpacs' is not a value SELECT_UNENCLOSED_ROOMS takes" in said
          and "cannot run without a value for 'includeSpaces'" in said,
          "a typo in a value is refused by name, with the value it cannot run without")
    said = body("save", name="Wrong output", checks=json.dumps([
        {"sentence": "links loaded", "capability": "LIST_LINKED_MODELS", "rule": "unloaded == 0"}]))
    check("'unloaded' is not something LIST_LINKED_MODELS leaves behind - it leaves:" in said
          and "notLoaded" in said, "a rule on an output the card does not declare names what it does")
    said = body("save", name="Delete", checks=json.dumps([
        {"sentence": "delete the duplicates", "capability": "DELETE_ELEMENTS", "rule": "deleted == 0"}]))
    check("a check may only read" in said and "Not saved" in said,
          "a capability that changes the model is never a check")
    said = body("save", name="Dict values", checks=json.dumps([
        {"sentence": "every room is placed", "capability": "SELECT_UNENCLOSED_ROOMS",
         "values": {"includeRooms": True, "includeSpaces": "false"}, "rule": "unplaced == 0",
         "ids": "unplaced"}]))
    check(said.startswith("Saved 'Dict values'"), "values as a name -> value set are saved - %r" % said[:160])
    check(body("delete", name="Dict values").startswith("Deleted"), "and deleted")
    for bad in ([{"sentence": "x", "capability": "LIST_LINKED_MODELS", "values": 5, "rule": "notLoaded == 0"}],
                [{"sentence": "x", "capability": "LIST_LINKED_MODELS", "values": ["a"], "rule": "notLoaded == 0"}],
                [{"sentence": 4, "capability": ["x"], "rule": "notLoaded == 0"}], ["x"]):
        said = body("save", name="Bad shape", checks=json.dumps(bad))
        check("Nothing was saved" in said or said.startswith("Not saved"),
              "a bad shape is refused in a sentence, never a tool error - %r" % said[:120])
    said = body("save", name="Bad json", checks="[{")
    check("JSON list" in said and "Nothing was saved" in said, "checks that are not JSON save nothing")
    check("starter" in body("list"), "with nothing saved, the list offers the starter")

    said = body("starter", name="Before issue")
    check(said.startswith("Saved 'Before issue'"),
          "Heron's starter passes every check against today's cards - %r" % said[:300])
    check("Before issue - 5 check(s)" in body("list"), "it is listed with its checks")
    shown = body("show", name="before issue")
    check("REPORT_EXTERNAL_REFERENCES, unloaded == 0" in shown and "includeRooms=true" in shown,
          "show gives each check's capability, rule and values")

    real = S.binding.resolve
    try:
        revit = StandIn(reply_with(unenclosed="2 item(s) [311, 312]"))
        S.binding.resolve = lambda: revit
        S.pinned.forget()
        said = body("run", name="Before issue")
        ops = [a[0] for a in revit.asked if a[0].startswith("run_fragment")]
        check(ops and set(ops) == {"run_fragment_read"} and len(ops) == 5,
              "the run is five run_fragment_read requests, never a write - found %r" % ops)
        check(re.search(r"FAIL\s+no room is left unenclosed", said) is not None
              and "311, 312" in said and said.count("PASS") == 4,
              "four PASS and the failing check with its ids, read off the reply")
        check("4 meet the value checked, 1 do not, 0 could not decide - data missing, 0 not run" in said
              and "Project1" in said and "Coverage: 5 of 5 check(s) decided, 0 with no data, 0 not run." in said,
              "the counts and the coverage, on the model it read")
        check("first kept run of this checklist on this model" in said,
              "the first run on a model says there is nothing to compare with yet")
        again = body("run", name="Before issue")
        check("Since the last run on Project1" in again and "0 new, 0 fixed, 1 still open" in again
              and "STILL OPEN" in again,
              "the next run says what changed since the last one on the same model")
        check(not re.search(r"\b(compliant|clean|healthy)\b", said, re.I), "and never a verdict")

        panel = S._companion_module().CHECKLIST_PANEL
        check(panel.begin("page") is None, "a page run holds the one run")
        revit.asked[:] = []
        said = body("run", name="Before issue")
        check(said.startswith("Not run: a checklist is already running from the Companion page")
              and not revit.asked, "a chat run while a page run goes is refused in words, nothing sent")
        panel.end()

        S.pinned.forget()
        revit.reply = reply_with(unloaded="9 item(s) [21, 22, 23, ...]")
        rows = S._run_checklist(S.brain.checklists().find("Before issue"))["rows"]
        check(rows[0]["state"] == "fail" and rows[0]["select"] == "" and "3 of the 9" in rows[0]["why"],
              "a list of more than three ids: no Select in Revit, and why")
        # D-158: each check that names its ids output asks for that list whole,
        # and an add-in that sends it lets Select in Revit take every id.
        reads = [a[1] for a in revit.asked if a[0] == "run_fragment_read"]
        # A check with no ids output is saved with "" - it names nothing.
        wanted = [c.get("ids") or None for c in S.brain.checklists().find("Before issue")["checks"]]
        check([r.get("sendIds") for r in reads] == wanted and wanted[0] == "unloaded",
              "each check's read names its own ids output in sendIds, and one with none names "
              "nothing - found %r, wanted %r" % ([r.get("sendIds") for r in reads], wanted))
        S.pinned.forget()
        revit.reply = dict(reply_with(unloaded="9 item(s) [21, 22, 23, ...]"),
                           providesIds={"unloaded": {"total": 9,
                                                      "ids": [str(21 + i) for i in range(9)]}})
        rows = S._run_checklist(S.brain.checklists().find("Before issue"))["rows"]
        check(rows[0]["state"] == "fail" and rows[0]["select"] == "Select in Revit"
              and len(rows[0]["ids"]) == 9 and rows[0]["ids"][-1] == "29",
              "with every id sent, Select in Revit is offered for all nine")
        said = body("save", name="Kinds", checks=json.dumps([
            {"sentence": "no external reference at all", "capability": "REPORT_EXTERNAL_REFERENCES",
             "rule": "kinds == 0", "ids": "kinds"}]))
        check(said.startswith("Saved 'Kinds'"), "a dictionary keyed by id is an ids output")
        S.pinned.forget()
        revit.reply = dict(reply_with(kinds="2 entry(ies)"),
                           providesEntries={"kinds": {"501": "Revit link", "502": "CAD"}})
        rows = S._run_checklist(S.brain.checklists().find("Kinds"))["rows"]
        check(rows[0]["state"] == "fail" and rows[0]["select"] == "Select in Revit"
              and sorted(rows[0]["ids"]) == ["501", "502"],
              "a dictionary keyed by id arrives whole: Select in Revit is offered")

        # A CHECK WHOSE TOOL SAID NO ITSELF (row 5b-2373): revit_read calls it
        # REFUSED, and the row still says NO DATA with the tool's own reason -
        # it ran, so never "was not run".
        said = body("save", name="Datums", checks=json.dumps([
            {"sentence": "grids match the link", "capability": "CHECK_DATUMS_AGAINST_LINK",
             "rule": "failures == 0"}]))
        check(said.startswith("Saved 'Datums'"), "a datums list is saved - %r" % said[:120])
        S.pinned.forget()
        revit.reply = reply_with(failures="0", failingIds="0 item(s)", elements="0 item(s)",
                                 refused="This model has no Revit links, so there is nothing to "
                                         "check its grids and levels against.")
        rows = S._run_checklist(S.brain.checklists().find("Datums"))["rows"]
        check(rows[0]["state"] == "missing" and "declined: This model has no Revit links"
              in rows[0]["why"],
              "a check whose tool said no is NO DATA with its reason - found %r, %r"
              % (rows[0]["state"], rows[0]["why"][:120]))

        # THE REVIEW OF #866 (rows 5b-1614, 5b-1620), through the server.
        # A missing total beside the ids is never complete: no Select.
        S.pinned.forget()
        revit.reply = dict(reply_with(unloaded="9 item(s) [21, 22, 23, ...]"),
                           providesIds={"unloaded": {"ids": ["21", "22"]}})
        rows = S._run_checklist(S.brain.checklists().find("Before issue"))["rows"]
        check(rows[0]["state"] == "fail" and rows[0]["select"] == "" and rows[0]["ids"] == [],
              "ids sent with no total offer no Select in Revit - found %r" % rows[0]["select"])
        # The same saved model after Revit was closed and opened again: the
        # process id is new, the path is not - so it is compared.
        said = body("save", name="Restart", checks=json.dumps([
            {"sentence": "every linked file is loaded", "capability": "REPORT_EXTERNAL_REFERENCES",
             "rule": "unloaded == 0", "ids": "unloaded"}]))
        check(said.startswith("Saved 'Restart'"), "a one-check list is saved - %r" % said[:120])
        real_pid = S.binding._pid
        try:
            S.binding._pid = 4242
            S.pinned.forget()
            revit.reply = reply_with(unloaded="2 item(s) [21, 22]")
            body("run", name="Restart")
            S.binding._pid = 9999
            S.pinned.forget()
            revit.reply = reply_with(unloaded="0 item(s)")
            said = body("run", name="Restart")
            check("Since the last run on Project1" in said and "1 fixed" in said and "[FIXED]" in said,
                  "the same model after Revit restarted is compared by its path - found %r"
                  % said.splitlines()[0][-160:])
            # A model never saved: no path, never compared, told to save.
            unsaved = dict(reply_with(unloaded="0 item(s)"), document="Project2", documentPath="")
            S.pinned.forget()
            revit.reply = unsaved
            body("run", name="Restart")
            S.pinned.forget()
            said = body("run", name="Restart")
            check("Save the model so runs can be compared" in said and "Since the last run" not in said
                  and "[NOT COMPARED]" in said,
                  "a model with no path is never compared, and the reply says to save it - found %r"
                  % said.splitlines()[0][-200:])
        finally:
            S.binding._pid = real_pid
        check(body("delete", name="Restart").startswith("Deleted"), "and deleted")

        def gone():
            raise S.NotBound("No Revit is connected to this chat.")
        S.binding.resolve = gone
        S.pinned.forget()
        revit.asked[:] = []
        said = body("run", name="Before issue")
        check(not revit.asked
              and "0 meet the value checked, 0 do not, 0 could not decide - data missing, 5 not run" in said
              and "Coverage: 0 of 5 check(s) decided, 0 with no data, 5 not run." in said
              and "A check not run is not a pass" in said,
              "with no Revit nothing is sent, and every check is NOT RUN - never a pass")
    finally:
        S.binding.resolve = real
        S.pinned.forget()

    check(body("delete", name="Before issue").startswith("Deleted"), "it is deleted when asked")
    check("not 'explode'" in body("explode"), "an unknown action is named")


def main():
    try:
        import mcp  # noqa: F401
    except ImportError:
        print("NOT RUN - the MCP SDK is not installed")
        return 3
    home = tempfile.mkdtemp(prefix="heron-checklist-tool-")
    kept = dict((k, os.environ.get(k)) for k in ("HERON_DATA", "HERON_KNOWLEDGE"))
    os.environ["HERON_KNOWLEDGE"] = os.path.join(home, "knowledge")
    import heron_bridge_client as bridge
    real_discovery = bridge.DISCOVERY_DIR
    bridge.DISCOVERY_DIR = os.path.join(home, "bridges")
    os.makedirs(bridge.DISCOVERY_DIR)
    try:
        tool(os.path.join(home, "data"))
    finally:
        bridge.DISCOVERY_DIR = real_discovery
        for key, value in kept.items():
            if value is None:
                os.environ.pop(key, None)
            else:
                os.environ[key] = value
        shutil.rmtree(home, ignore_errors=True)
    print()
    if FAILURES:
        print("FAILED  %d check(s)" % len(FAILURES))
        for line in FAILURES:
            print("  - %s" % line)
        return 1
    print("PASS    heron_checklist saves through the real contracts and runs through revit_read only")
    return 0


if __name__ == "__main__":
    sys.exit(main())
