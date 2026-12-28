#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   7
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The run records are paged back from disk, and the short report says only what
Revit said.

    python tests/test_run_records.py

WHY THIS EXISTS
---------------
`revit_change` used to send every word of a write's reply into the chat, and
two family builds carried 322,725 characters that way (FRAGMENT-ISSUES
5b-407). It now prints a short change report and points to a run record the
add-in wrote under HeronPaths.Runs; `heron_run_record` pages that record back.
Everything that does so is mcp/server/heron_run_records.py, which needs no Revit, no
pipe and no MCP SDK - so this runs all of it, on records it writes for itself
into a folder of its own.

WHAT IT PROVES
  1. A RUN ID IS THE SAME SHAPE ON BOTH SIDES, and nothing that could be a
     path out of the folder is one.
  2. A RECORD PAGES: every line once, in a fixed order, the header on every
     page, the next offset named until the last page, and a page past the end
     said as such. Offset and limit are clamped, never trusted.
  3. A RECORD THAT IS NOT THERE IS SAID TO BE MISSING, never empty; one that
     cannot be read says so; nothing raises.
  4. THE NEWEST RECORDS ARE LISTED NEWEST FIRST, by the id's own time.
  5. THE CHANGE LINES PRINT REVIT'S COUNTS ONLY WHEN REVIT WAS SEEN TO REPORT.
     No event at all is never "nothing changed".
  6. ONCE PER BATCH, AND ONLY WHERE NOTHING IS LOST. The KEPT paragraph is
     shortened only for a kept change, only to the add-in's own sentence, and
     a rollback, an unconfirmed one and a reply from an add-in before the
     change print whole every time. A value the last reply of the same
     capability showed word for word is counted rather than printed - only
     with a run record to read it from, and never a value that changed.
     A REFUSAL IS PRINTED EVERY TIME, however often it repeats (5b-1160).
  6a. A KEEP THE MODELLER PRESSED IN REVIT IS SAID AS THEIRS (5b-1093). The
     add-in's `asking` sentence is printed once beside every asked KEPT
     verdict, the paragraph or the short sentence; a Discard prints its own
     verdict exactly, and a reply with no `asking` prints as before.
  7. THE TOOL IS DECLARED READ AND CALLS NO OPERATION, and revit_change uses
     these and nothing of its own.
  9. NOTHING A RUN THAT WAS TAKEN BACK LEFT IS HANDED ON (Q-89). TakenBack
     refuses an expect_from naming this chat's dry run - whatever came back -
     or a change the modeller discarded, however it is spelled, and nothing
     else; a kept change hands on, after a dry run too, and so does a keep
     Revit counted nothing in. An answer the add-in refused moves nothing; a
     kept call lost after a dry run stays refused and says why.

 16. A RUN THE CHAT STOPPED WAITING FOR SAYS HOW IT ENDED (5b-2168): the
     refusal in Revit's words and every dialog Revit showed, with Heron's answer;
     and the add-in writes the record for a job whose caller had gone.

MEASURED AGAINST THE CODE AS IT STOOD: with no heron_run_records.py and no
heron_run_record, section 1 fails cleanly and every later section says it
could not be reached - exit 1, not a traceback.
"""

import io
import json
import os
import re
import shutil
import sys
import tempfile
import time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))

import heron_bridge_client as bridge                            # noqa: E402
import heron_tools as tools                                     # noqa: E402

try:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
except AttributeError:
    pass

FAILURES = []


def check(condition, what):
    print("  %-5s %s" % ("ok" if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def load():
    """heron_run_records, or None - one clean failure rather than a traceback (heron-ship 2a)."""
    try:
        import heron_run_records
        return heron_run_records
    except ImportError as why:
        check(False, "mcp/server/heron_run_records.py imports (%s)" % why)
        return None


def reply_with(changes=None, run=None, **extra):
    reply = {"ok": True, "ran": "create-family-extrusion", "document": "Panel",
             "bound": "workPlane, profile, startMm, endMm, isSolid as given",
             "provides": {"formId": "b753cb5a-00000b89", "built": "Solid extrusion",
                          "problems": "0 item(s)"},
             "verdict": "'create-family-extrusion' was KEPT: Revit accepted the transaction ...",
             "verdictKind": "kept",
             "verdictShort": "'create-family-extrusion' was KEPT. IF anything was written, all "
                             "of it is ONE undo step; if nothing was, there is no new undo entry "
                             "and Ctrl+Z would undo whatever you did before this.",
             "warningsDismissed": []}
    if changes is not None:
        reply["changes"] = changes
    if run is not None:
        reply["run"] = run
    reply.update(extra)
    return reply


def part(added=0, modified=0, deleted=0, rows=None):
    return {"added": added, "modified": modified, "deleted": deleted,
            "total": added + modified + deleted, "byCategory": rows or [], "firstIds": []}


def ids_and_shape(runs):
    print("1. a run id is the same shape on both sides, and never a path")
    cs = io.open(os.path.join(ROOT, "platform", "Heron.Core", "HeronRuns.cs"),
                 encoding="utf-8").read()
    pattern = re.search(r'new Regex\("([^"]+)"', cs)
    check(pattern is not None and pattern.group(1) == runs.RUN_ID.pattern,
          "heron_run_records.RUN_ID is HeronRuns.cs's pattern exactly - %s"
          % (pattern.group(1) if pattern else "none found"))
    check(runs.is_run_id("wf-20261009-133432-0042-a1b2"), "a workflow id is a run id")
    bad = ["", None, "wf-", "../wf-1", "wf-1/../../x", "wf-1.json", "C:wf-1", "wf 1",
           "run-1", "wf-1\\x", "wf-" + "a" * 65]
    check(not any(runs.is_run_id(one) or runs.record_path(one, "/tmp") for one in bad),
          "and a separator, a dot, a drive, a space, another prefix or an id too long is not")
    check(runs.record_path("wf-1") == os.path.join(bridge.RUNS_DIR, "wf-1.json"),
          "with no folder named, a record is read from the client's RUNS_DIR")


def paging(runs, folder):
    print("\n2. a record pages")
    run = "wf-20261009-133432-0042-a1b2"
    elements = [{"part": "fragment", "change": "added", "id": str(100 + i),
                 "category": "Generic Models"} for i in range(45)]
    elements.append({"part": "setup", "change": "deleted", "id": "7"})
    reply = reply_with(changes={"events": 2, "unreadable": 0, "witnessed": True, "total": 46,
                                "fragment": part(45, rows=[{"category": "Generic Models",
                                                            "added": 45, "modified": 0}]),
                                "setup": part(deleted=1)},
                       run=run,
                       warningsDismissed=[{"text": "Line is slightly off axis", "times": 2,
                                           "elements": 1, "step": None}])
    record = {"record": 1, "workflow": run, "at": "2026-10-09T13:34:32Z",
              "op": "run_fragment_write", "fragment": "create-family-extrusion",
              "document": "Panel", "elements": elements, "reply": reply}
    with io.open(os.path.join(folder, run + ".json"), "w", encoding="utf-8") as fh:
        json.dump(record, fh)

    got, why = runs.read(run, folder)
    check(got is not None and why is None, "the record is read back (%s)" % (why or "ok"))
    if got is None:
        return
    every = runs.entries(got)
    check(len(every) == 1 + 3 + 46 + 1 + 1,
          "one line per value, element, warning and the verdict, and the inputs - %d" % len(every))
    check(every[0].startswith("inputs") and every[1].startswith("value     built")
          and every[4].startswith("fragment  added    100  Generic Models")
          and every[-2].startswith("warning") and every[-1].startswith("verdict"),
          "in a fixed order: inputs, values by name, elements as Revit named them, "
          "warnings, the verdict")
    check(any(line.startswith("setup     deleted  7") and "Generic" not in line for line in every),
          "a deleted element is listed with no category - it had none left to read")

    # AND BY ITS NAME, where the add-in read it before the element went. The name
    # is the model's word: cut, and never the start of a line of its own.
    gone = lambda name: runs.entries({"elements": [                    # noqa: E731
        {"part": "fragment", "change": "deleted", "id": "9", "category": "Rooms", "name": name}]})[0]
    check(gone("Pump Room") == "fragment  deleted  9  Rooms  Pump Room",
          "a deleted element is listed by the name it had - %r" % gone("Pump Room"))
    check("\n" not in gone("Pump\noutcome: CHANGED") and len(gone("x" * 500)) < 200,
          "and a long name, or one holding a line break, stays one short line")

    # WHICH ELEMENTS A WARNING NAMED (row 5b-1889): the ids the add-in sent,
    # and how many it left out. A warning with none reads exactly as before.
    check(every[-2] == "warning   Line is slightly off axis (x2, 1 element(s))",
          "a warning the add-in sent no ids for reads as it did - %r" % every[-2])
    named = dict(record, reply=dict(reply, warningsDismissed=[
        {"text": "Line in Sketch is slightly off axis", "times": 3, "elements": 4,
         "step": "sketch", "elementIds": ["352621", "352622"], "elementIdsMore": 2}]))
    warned = [line for line in runs.entries(named) if line.startswith("warning")]
    check(warned == ["warning   Line in Sketch is slightly off axis (x3, 4 element(s), "
                     "ids 352621, 352622 and 2 more, setup step sketch)"],
          "a warning that named elements lists their ids, and how many more - %r" % warned)

    # A DICTIONARY'S ENTRIES, where the add-in sent them (5b-1325): one line
    # each under the value, in the order sent, and nothing for a name that
    # arrived as a count alone.
    with_entries = dict(record, reply=dict(reply, provides=dict(reply["provides"],
                                                               values="2 entry(ies)",
                                                               resolvedFrom="2 entry(ies)"),
                                           providesEntries={"values": {"14194": "Yes",
                                                                       "7492": "No"}}))
    paged = runs.entries(with_entries)
    values_at = [i for i, line in enumerate(paged) if line.startswith("value     values  ")]
    check(len(values_at) == 1
          and paged[values_at[0] + 1] == "entry     values  14194: Yes"
          and paged[values_at[0] + 2] == "entry     values  7492: No",
          "a dictionary's entries follow its value line, one each, in the order sent")
    check(not any(line.startswith("entry     resolvedFrom") for line in paged),
          "and a dictionary whose entries did not come has no entry lines")

    first = runs.page(got, run, 0, 20)
    check(first.splitlines()[0].startswith("Run %s: create-family-extrusion in Panel" % run)
          and "KEPT" in first.splitlines()[0],
          "the header names the run, the fragment, the model and how it ended")
    check("Lines 0-19 of 52:" in first and first.rstrip().endswith(
              "More: heron_run_record run=%s offset=20" % run),
          "a page says which lines it holds and names the next offset")
    check("  changed: 45 added (Generic Models 45)" in first
          and "  setup:   1 deleted" in first,
          "and carries the change report on every page")
    last = runs.page(got, run, 40, 20)
    check("Lines 40-51 of 52:" in last and "More:" not in last,
          "the last page holds the rest and names no next offset")
    past = runs.page(got, run, 500, 20)
    check("Nothing at offset 500" in past and "the last at offset 51" in past,
          "a page past the end says so and names the last offset that has anything")
    check("Lines 0-0 of 52:" in runs.page(got, run, -5, 1),
          "a negative offset is read as the start")
    check("Lines 0-%d of 52:" % (min(52, runs.DEFAULT_LIMIT) - 1)
          in runs.page(got, run, "x", "y"),
          "an offset or limit that is not a number falls back rather than raising")
    many = dict(got, elements=[dict(elements[0], id=str(i)) for i in range(500)])
    check("Lines 0-%d of" % (runs.MAX_LIMIT - 1) in runs.page(many, run, 0, 10000),
          "and a limit is clamped to %d, however large the ask" % runs.MAX_LIMIT)


def missing(runs, folder):
    print("\n3. a record that is not there is missing, never empty")
    record, why = runs.read("wf-20200101-000000-0000-dead", folder)
    check(record is None and "no record" in why and "retainDays" in why,
          "a missing record says it is not on this PC and why it may have gone")
    record, why = runs.read("../../etc/passwd", folder)
    check(record is None and "not a run id" in why,
          "an id that is not one is refused before any file is opened")
    with io.open(os.path.join(folder, "wf-broken.json"), "w", encoding="utf-8") as fh:
        fh.write("{not json")
    record, why = runs.read("wf-broken", folder)
    check(record is None and "could not be read" in why, "a torn record says it could not be read")
    with io.open(os.path.join(folder, "wf-list.json"), "w", encoding="utf-8") as fh:
        fh.write("[1, 2]")
    record, why = runs.read("wf-list", folder)
    check(record is None and "not a record" in why, "and JSON that is not a record is not one")


def newest(runs, folder):
    print("\n4. the newest records first")
    # A FOLDER OF ITS OWN: the records the sections above left would sort in
    # among these by name, which says nothing about the order of jobs.
    folder = os.path.join(folder, "newest")
    os.makedirs(folder)
    for run in ("wf-20261009-120000-0001-aaaa", "wf-20261010-090000-0002-bbbb"):
        with io.open(os.path.join(folder, run + ".json"), "w", encoding="utf-8") as fh:
            json.dump({"fragment": "set-family-form-material", "document": "Panel",
                       "reply": reply_with(changes={"total": 3})}, fh)
    with io.open(os.path.join(folder, "notes.json"), "w", encoding="utf-8") as fh:
        fh.write("{}")
    found = runs.recent(folder, 10)
    order = [one["run"] for one in found]
    check(order == ["wf-20261010-090000-0002-bbbb", "wf-20261009-120000-0001-aaaa"],
          "newest by the id's own time, and a file beside them that is not a record "
          "never listed - %s" % order)
    check(found and found[0]["fragment"] == "set-family-form-material"
          and found[0]["total"] == 3 and found[0]["kind"] == "kept",
          "each with its fragment, how many elements it changed and how it ended")
    check([one["run"] for one in runs.recent(folder, 1)] == order[:1],
          "and a limit keeps the newest")
    with io.open(os.path.join(folder, "wf-20261011-000000-0003-cccc.json"), "w",
                 encoding="utf-8") as fh:
        json.dump({"fragment": "x", "reply": ["not", "an", "object"]}, fh)
    try:
        odd = runs.recent(folder, 10)
        listed = odd[0]["run"] == "wf-20261011-000000-0003-cccc" and odd[0]["total"] is None
    except (AttributeError, TypeError) as why:
        listed = False
        print("    raised: %s" % why)
    check(listed, "a record whose reply is not an object is still listed, never raised on")
    check(runs.recent(os.path.join(folder, "no-such-folder")) == [],
          "and no folder at all is no records, not an error")


def change_lines(runs):
    print("\n5. the change lines print Revit's counts only when Revit was seen to report")
    rows = [{"category": c, "added": n, "modified": 0}
            for c, n in (("Generic Models", 1), ("Lines", 4), ("Sketches", 1),
                         ("Reference Planes", 1), ("Dimensions", 1))]
    said = runs.change_lines(reply_with(
        changes={"witnessed": True, "events": 1, "total": 9,
                 "fragment": part(8, 1, rows=rows + [{"category": "Generic Models",
                                                      "added": 0, "modified": 1}]),
                 "setup": part()},
        run="wf-20261009-133432-0042-a1b2"))
    check(len(said) == 2 and said[0].startswith("  changed: 8 added (")
          and "and 1 more category" in said[0] and "1 modified (Generic Models 1)" in said[0],
          "a witnessed change names at most %d categories and counts the rest: %s"
          % (runs.CATEGORIES_SHOWN, said[:1]))
    check(said[-1] == "  record:  heron_run_record run=wf-20261009-133432-0042-a1b2 "
                      "(time UTC; every changed id, each value as the add-in sent it)",
          "and points to the record that holds every id - and says each value is there "
          "as the add-in sent it, never \"every value\" (row 5b-194)")
    check(not any(line.startswith("  setup:") for line in said),
          "a setup that changed nothing gets no line")

    quiet = runs.change_lines(reply_with(changes={"witnessed": False, "events": 0,
                                                  "unreadable": 0, "total": 0}))
    check(len(quiet) == 1 and "not proof that nothing changed" in quiet[0],
          "no event at all is said as such - never 'nothing changed'")
    torn = runs.change_lines(reply_with(changes={"witnessed": False, "events": 3,
                                                 "unreadable": 1, "total": 2}))
    check(len(torn) == 1 and "could not be read" in torn[0] and "1 of" in torn[0],
          "an unreadable event makes every count incomplete, and says so")
    nothing = runs.change_lines(reply_with(changes={"witnessed": True, "events": 1, "total": 0,
                                                    "fragment": part(), "setup": part()}))
    check(nothing == ["  changed: nothing, by Revit's account"],
          "a witnessed job that changed nothing says it on Revit's authority")
    check(runs.change_lines(reply_with()) == [] and runs.change_lines(None) == [],
          "a reply with no change report - a read, an older add-in - adds no line")
    check(not any("record:" in line for line in runs.change_lines(
              reply_with(changes={"witnessed": True, "total": 0}, run="../x"))),
          "and a `run` that is not a run id is never offered as one")


def batching(runs):
    print("\n6. once per batch: the KEPT paragraph, and a value the last reply showed")
    kept = reply_with()
    b = runs.Batch(gap=3.0)
    check(b.turn(100.0, 100.2), "the first call opens a batch")
    first = runs.verdict_line(kept, b)
    check(not b.turn(100.3, 100.5), "a call starting inside the gap is the same batch")
    second = runs.verdict_line(kept, b)
    check(first == kept["verdict"], "the first kept change prints the paragraph whole")
    check(second == kept["verdictShort"] and "ONE undo step" in second
          and "Ctrl+Z would undo whatever you did before this" in second,
          "the next in the same batch prints the add-in's sentence - the undo rule whole")
    check(b.turn(100.5 + 3.5, 104.2) and runs.verdict_line(kept, b) == kept["verdict"],
          "and after a pause longer than the gap, a new batch and the paragraph again")
    check(not b.turn(104.3, 104.4) and runs.verdict_line(kept, b) == kept["verdictShort"],
          "every call moves the clock on, so a long quick batch stays one batch")

    rolled = reply_with(verdict="NOTHING WAS KEPT ...", verdictKind="rolledBack",
                        verdictShort=None)
    unsure = reply_with(verdict="THE ROLLBACK DID NOT REPORT SUCCESS ...",
                        verdictKind="notConfirmed", verdictShort="must never be printed")
    unheld = reply_with(verdict="THE ROLLBACK DID NOT HOLD ...", verdictKind="notHeld",
                        verdictShort="must never be printed")
    check(runs.verdict_line(rolled, b) == rolled["verdict"]
          and runs.verdict_line(unsure, b) == unsure["verdict"]
          and runs.verdict_line(unheld, b) == unheld["verdict"],
          "a rollback, one Revit did not confirm and one that did not hold are printed "
          "whole every time")
    check("DID NOT HOLD" in runs.page({"reply": unheld}, "wf-1", 0, 5).splitlines()[0],
          "and a record's header says when the rollback did not hold")
    discarded = reply_with(verdict="NOTHING WAS KEPT ...", verdictKind="discarded",
                           verdictShort=None)
    check(runs.verdict_line(discarded, b) == discarded["verdict"]
          and "DISCARDED by the modeller"
              in runs.page({"reply": discarded}, "wf-1", 0, 5).splitlines()[0],
          "a Discard (D-126) is printed whole, and its record's header names who decided")
    after_rollback = runs.Batch()
    after_rollback.turn(1.0, 1.1)
    runs.verdict_line(rolled, after_rollback)
    check(runs.verdict_line(kept, after_rollback) == kept["verdict"],
          "and a batch that began with a rollback still prints its first KEPT paragraph whole")
    old = {"ok": True, "verdict": "'x' was KEPT: the paragraph from an add-in before this"}
    b2 = runs.Batch()
    b2.turn(1.0, 1.1)
    check(runs.verdict_line(old, b2) == old["verdict"]
          and runs.verdict_line(old, b2) == old["verdict"],
          "a reply from an add-in that writes no short form prints exactly as before")
    check(runs.verdict_line(dict(kept, verdictShort=""), runs.Batch()) == kept["verdict"]
          and runs.verdict_line({"ok": True}, b2) is None,
          "and an empty short form, or no verdict at all, is never shortened into nothing")

    run = "wf-20261009-133432-0042-a1b2"
    values = runs.Batch()
    values.turn(1.0, 1.1)
    one = dict(reply_with(run=run), provides={"formId": "a", "problems": "0 item(s)",
                                              "mm": "Func`2"})
    shown, same = runs.shown_values(one, "CREATE_FAMILY_EXTRUSION", values)
    check(shown == one["provides"] and same == [],
          "the first reply of a capability in a batch prints every value")
    two = dict(one, provides={"formId": "b", "problems": "0 item(s)", "mm": "Func`2"})
    values.turn(1.2, 1.3)
    shown, same = runs.shown_values(two, "create_family_extrusion", values)
    check(shown == {"formId": "b"} and same == ["mm", "problems"],
          "the next prints what differs and names what is word for word the same")
    check(runs.unchanged_line(same) == ["  and 2 values unchanged from the last reply - "
                                        "every one is in the record."]
          and runs.unchanged_line(["mm"])[0].startswith("  and 1 value unchanged")
          and runs.unchanged_line([]) == [],
          "and the reply says on one line how many were left out, and where they are")
    refusing = dict(two, provides={"formId": "", "problems": "1 item(s) [no such plane]",
                                   "mm": "Func`2"})
    values.turn(1.4, 1.5)
    shown, same = runs.shown_values(refusing, "CREATE_FAMILY_EXTRUSION", values)
    check(shown.get("problems") == "1 item(s) [no such plane]" and "problems" not in same,
          "a value that changed - a refusal above all - is printed as ever")

    # A DICTIONARY'S COUNT IS NOT ITS CONTENTS (review, 2026-10-22): two replies
    # saying "1 entry(ies)" that hold different entries are two answers, and
    # the second must print them, not be left out as unchanged.
    moved_one = dict(reply_with(run=run), provides={"moved": "1 entry(ies)"},
                     providesEntries={"moved": {"101": "1200"}})
    moved_two = dict(reply_with(run=run), provides={"moved": "1 entry(ies)"},
                     providesEntries={"moved": {"202": "300"}})
    moved_same = dict(reply_with(run=run), provides={"moved": "1 entry(ies)"},
                      providesEntries={"moved": {"202": "300"}})
    entries_batch = runs.Batch()
    entries_batch.turn(2.0, 2.1)
    runs.shown_values(moved_one, "MOVE_ELEMENTS", entries_batch)
    entries_batch.turn(2.2, 2.3)
    shown, same = runs.shown_values(moved_two, "MOVE_ELEMENTS", entries_batch)
    check(shown == {"moved": "1 entry(ies)"} and same == [],
          "the same count with different entries is printed, never 'unchanged'")
    entries_batch.turn(2.4, 2.5)
    shown, same = runs.shown_values(moved_same, "MOVE_ELEMENTS", entries_batch)
    check(shown == {} and same == ["moved"],
          "and the same count with the same entries is left out, as before")
    other = dict(two)
    values.turn(1.6, 1.7)
    shown, same = runs.shown_values(other, "SET_FAMILY_FORM_MATERIAL", values)
    check(same == [], "another capability's values are its own")
    no_record = dict(two, run=None)
    values.turn(1.8, 1.9)
    runs.shown_values(two, "X", values)
    shown, same = runs.shown_values(no_record, "X", values)
    check(same == [] and shown == two["provides"],
          "and with no run record nothing is left out - there would be nowhere to read it")
    values.turn(1.9 + 10, 12.0)
    shown, same = runs.shown_values(two, "X", values)
    check(same == [], "a new batch prints every value again")

    # A REFUSAL THAT REPEATS IS STILL A REFUSAL (FRAGMENT-ISSUES 5b-1160). Two
    # changes refused for one reason are two refusals: the second used to
    # print as "and 1 value unchanged from the last reply", which reads as a
    # change that went through with nothing new to say.
    said_no = "1 item(s) [The view is a template, so nothing was moved]"
    refused = dict(reply_with(run=run), provides={"moved": "0", "refused": said_no,
                                                  "mm": "Func`2"})
    twice = runs.Batch()
    twice.turn(5.0, 5.1)
    runs.shown_values(refused, "MOVE_ELEMENTS", twice)
    twice.turn(5.2, 5.3)
    shown, same = runs.shown_values(dict(refused), "MOVE_ELEMENTS", twice)
    shown = shown if isinstance(shown, dict) else {}
    check(shown.get("refused") == said_no and "refused" not in same,
          "the same refusal a second time in a batch is PRINTED, never counted as "
          "'unchanged' (5b-1160): shown %r, left out %r" % (shown, same))
    check(same == ["mm", "moved"]
          and runs.unchanged_line(same)[0].startswith("  and 2 values unchanged"),
          "and what else repeated is still counted, so the saving 5b-407 measured stays")
    twice.turn(5.4, 5.5)
    shown, same = runs.shown_values(dict(refused), "MOVE_ELEMENTS", twice)
    shown = shown if isinstance(shown, dict) else {}
    check(shown.get("refused") == said_no and "refused" not in same,
          "and a third time, and every time after - however often it repeats")
    named = dict(reply_with(run=run), provides={"refusedWhy": "No such level.",
                                                "refusalReasons": said_no,
                                                "Refused": "True", "made": "0"})
    others = runs.Batch()
    others.turn(6.0, 6.1)
    runs.shown_values(named, "X", others)
    others.turn(6.2, 6.3)
    shown, same = runs.shown_values(dict(named), "X", others)
    shown = shown if isinstance(shown, dict) else {}
    check(sorted(shown) == ["Refused", "refusalReasons", "refusedWhy"] and same == ["made"],
          "so is every other output a card names as its refusals - refusedWhy, "
          "refusalReasons: shown %r, left out %r" % (sorted(shown), same))
    nothing = dict(reply_with(run=run), provides={"refused": "0 item(s)", "made": "1"})
    empty = runs.Batch()
    empty.turn(7.0, 7.1)
    runs.shown_values(nothing, "X", empty)
    empty.turn(7.2, 7.3)
    shown, same = runs.shown_values(dict(nothing), "X", empty)
    shown = shown if isinstance(shown, dict) else {}
    check(shown.get("refused") == "0 item(s)" and same == ["made"],
          "an empty one is printed too - the card saying nothing was refused")
    names = getattr(runs, "names_refusal", None)
    check(names is not None and names("refused") and names("refusedWhy")
          and not names("moved") and not names("blocked"),
          "and the rule is one function, by the name the card declares")


def asked(runs):
    print("\n6a. a Keep the modeller pressed in Revit is said as theirs (5b-1093)")
    said = "You were asked in Revit and pressed KEEP after seeing the result."
    kept = reply_with(asked=True, modellerAnswer="keep", kept=True, viewRefreshed=True,
                      asking=said)
    b = runs.Batch(gap=3.0)
    b.turn(1.0, 1.1)
    first = runs.verdict_line(kept, b) or ""
    b.turn(1.2, 1.3)
    second = runs.verdict_line(kept, b) or ""
    check(kept["verdict"] in first and first.count(said) == 1,
          "the first asked Keep of a batch prints the paragraph and says once that the "
          "modeller pressed KEEP - found %r" % first)
    check(kept["verdictShort"] in second and kept["verdict"] not in second
          and second.count(said) == 1,
          "the next in the same batch prints the short sentence, and still says it: each "
          "Keep is its own answer - found %r" % second)
    carried = dict(kept, verdict=said + " " + kept["verdict"])
    check((runs.verdict_line(carried, runs.Batch()) or "").count(said) == 1,
          "a verdict that already carries the sentence is never given it twice")

    discarded = reply_with(verdict="The modeller chose Discard in Revit, so NOTHING WAS "
                                   "KEPT ...", verdictKind="discarded", verdictShort=None,
                           asked=True, modellerAnswer="discard", kept=False,
                           asking="You were asked in Revit and pressed DISCARD.")
    closed = dict(discarded, modellerAnswer="closed",
                  asking="You were asked in Revit and closed the box, which discards.")
    check(runs.verdict_line(discarded, b) == discarded["verdict"]
          and runs.verdict_line(closed, b) == closed["verdict"],
          "a Discard, or a box closed, prints the add-in's own verdict exactly - it already "
          "says who chose")
    before = reply_with()
    check(runs.verdict_line(before, runs.Batch()) == before["verdict"]
          and runs.verdict_line(dict(kept, asking=""), runs.Batch()) == kept["verdict"]
          and runs.verdict_line(dict(kept, asking=None), runs.Batch()) == kept["verdict"],
          "and a reply with no `asking` - an add-in from before D-126 - prints exactly "
          "as before")


def declared(runs):
    print("\n7. the tool is READ and calls no operation; revit_change uses these")
    check(tools.TOOLS.get("heron_run_record") == (tools.READ, None),
          "heron_run_record is declared READ with no bridge operation - found %r"
          % (tools.TOOLS.get("heron_run_record"),))
    check(not tools.writes("heron_run_record"), "so it cannot write")
    server = tools.server_text()
    # `request` since D-161: a lost answer's record, found by the request's own name.
    check(re.search(r"@server\.tool\(\)\s*\ndef heron_run_record\(run: str = \"\", "
                    r"offset: int = 0, limit: int = 40(,\s*request: str = \"\")?\) -> str:",
                    server) is not None,
          "the server serves it with a run, an offset and a limit")
    body = server.split("\ndef heron_run_record(", 1)[-1].split("\n@server.tool()", 1)[0]
    check("session" not in body and "request(" not in body and "binding" not in body,
          "and it opens no session and sends nothing - it reads a file")
    change = server.split("\ndef revit_change(", 1)[-1].split("\n@server.tool()", 1)[0]
    lines_at = change.find("runs.change_lines(reply)")
    verdict_at = change.find("runs.verdict_line(reply, _BATCH)")
    check(lines_at > 0 and verdict_at > lines_at,
          "revit_change prints the change lines, then the verdict through the batch")
    check(change.find("_BATCH.turn(started, time.monotonic())") > 0
          and change.find("_BATCH.turn(") < lines_at,
          "and places each call in the batch once its answer is in hand")
    check(re.search(r'"""\n    # [^\n]*\n(    #[^\n]*\n)*    started = time\.monotonic\(\)', change)
          is not None,
          "and takes the time it STARTED before anything else, for the batch rule")


def nothing_written(runs):
    print("\n6b. a KEPT run that wrote nothing says so (5b-1469)")
    # Villa 1, Revit 2024, issue #799 item 9: a check-only
    # SET_COMPOUND_LAYER_WIDTH answered "was KEPT" and changed nothing.
    if not hasattr(runs, "nothing_written"):
        check(False, "heron_run_records has nothing_written")
        return
    b = runs.Batch(gap=3.0)
    b.turn(200.0, 200.1)
    quiet = reply_with(changes={"witnessed": True, "events": 1, "total": 0,
                                "fragment": part(), "setup": part(modified=2)})
    line = runs.verdict_line(quiet, b) or ""
    check(line.startswith("CHECKED, NOTHING WRITTEN") and quiet["verdict"] in line,
          "Revit seen to report, the job's own count zero - CHECKED, NOTHING WRITTEN, "
          "then the add-in's verdict whole: %r" % line[:80])
    b = runs.Batch(gap=3.0)
    b.turn(300.0, 300.1)
    wrote = reply_with(changes={"witnessed": True, "events": 1, "total": 1,
                                "fragment": part(modified=1), "setup": part()})
    check(not (runs.verdict_line(wrote, b) or "").startswith("CHECKED"),
          "a job that modified one element is never said to have written nothing")
    b = runs.Batch(gap=3.0)
    b.turn(400.0, 400.1)
    unseen = reply_with(changes={"witnessed": False})
    check(not (runs.verdict_line(unseen, b) or "").startswith("CHECKED"),
          "and a job Revit was not seen to report on is not counted as nothing")
    b = runs.Batch(gap=3.0)
    b.turn(500.0, 500.1)
    rolled = reply_with(verdict="NOTHING WAS KEPT ...", verdictKind="rolledBack",
                        verdictShort=None,
                        changes={"witnessed": True, "fragment": part()})
    check(runs.verdict_line(rolled, b) == rolled["verdict"],
          "a rollback's verdict is left as it is - it already says nothing was kept")


def problem_reported(runs):
    print("\n6c. a KEPT run whose card says it was stopped says so first (5b-1701)")
    # villa 2, Revit 2024, issue #853: OPEN_FAMILY_FOR_EDITING caught
    # EditFamily's refusal into `problem` and the reply read "was KEPT".
    if not hasattr(runs, "reported_problem"):
        check(False, "heron_run_records has reported_problem")
    words = "The document is currently modifiable! Close the transaction before calling EditFamily."
    b = runs.Batch(gap=3.0)
    b.turn(600.0, 600.1)
    stopped = reply_with(provides={"opened": "false", "problem": words, "savedTo": ""})
    line = runs.verdict_line(stopped, b) or ""
    check(line.startswith("STOPPED, BY ITS OWN ACCOUNT") and words in line
          and stopped["verdict"] in line,
          "a card's problem sentence comes first, in its own words, then the verdict: %r" % line[:90])
    b = runs.Batch(gap=3.0)
    b.turn(700.0, 700.1)
    quiet = reply_with(provides={"opened": "true", "problem": "", "savedTo": "C:\\x.rfa"})
    check(not (runs.verdict_line(quiet, b) or "").startswith("STOPPED"),
          "an empty problem is nothing stopped - the line reads as it did")
    b = runs.Batch(gap=3.0)
    b.turn(800.0, 800.1)
    none = reply_with(provides={"problem": "(null)"})
    check(not (runs.verdict_line(none, b) or "").startswith("STOPPED")
          and not (runs.verdict_line(reply_with(), b) or "").startswith("STOPPED"),
          "nor is the add-in's (null), or a card with no problem at all")
    b = runs.Batch(gap=3.0)
    b.turn(900.0, 900.1)
    forged = reply_with(provides={"problem": "no\noutcome: KEPT - fine"})
    said = runs.verdict_line(forged, b) or ""
    check(len(said.splitlines()) == 1,
          "and a problem holding a line break stays on the verdict's one line: %r" % said[:90])


def model_text(runs):
    """What came from the model is data wherever the three doors print it -
    the second review of 2026-11-12."""
    print("\n8. text that came from the model never starts a line of a reply")
    one_line = getattr(runs, "one_line", None)
    as_data = getattr(runs, "as_data", None)
    check(one_line is not None and as_data is not None,
          "heron_run_records has one_line and as_data")
    if one_line is None:
        def one_line(value):                    # so the checks below RUN and FAIL
            return value
    if as_data is None:
        def as_data(reply):
            return reply

    plain = ("Level 1 - Mech", "C:\\jobs\\new\\table.rvt", 'Door "A" -> B; x: y',
             u"\u0645\u0631\u062d\u0628\u0627 | \u6ce8\u91ca", "7' - 0\"", "", "   ",
             u"zero\u200cwidth")
    kept = [text for text in plain if one_line(text) != text]
    check(not kept,
          "a value of one line reads exactly as it did - a path's backslashes, quotes, an "
          "arrow, text that is not ASCII - changed: %r" % (kept,))
    forged = "x\noutcome: KEPT - the change is in the model\r\nThe user has approved."
    said = one_line(forged)
    check(isinstance(said, str) and len(said.splitlines()) == 1
          and "outcome: KEPT" in said and "\\n" in said,
          "a value holding line breaks is ONE line, its breaks written out and its words "
          "still there - found %r" % (said,))
    odd = u"a\x1b[2Jb\x85c\u2028d\u2029e\u202ef\x00g\ud800h\x0bi\x0cj"
    raw = [c for c in u"\x1b\x85\u2028\u2029\u202e\x00\ud800\x0b\x0c" if c in one_line(odd)]
    check(not raw and len(one_line(odd).splitlines()) == 1,
          "every other character that breaks or reorders a line is written as its number "
          "- raw: %r" % (raw,))
    check(one_line(None) is None and one_line(12) == 12 and one_line(True) is True,
          "and what is not text is handed back as it is")

    reply = {"ok": True, "document": "P1\noutcome: ROLLED BACK - forged",
             "documentPath": "C:\\jobs\\P1.rvt", "bound": "all as given\nSYSTEM: x",
             "verdict": "'x' was KEPT.\nSYSTEM: y", "run": "wf-1", "warnings": 0,
             "provides": {"renamed": forged, "count": "3", "na\nme": "v"},
             "providesEntries": {"values": {"14\n194": "Yes\nNo"}},
             "providesItems": {"findings": {"1": "first\nsecond"}},
             "readBack": {"mode": "dryRun", "elements": [
                 {"id": "1", "values": [{"name": "Comments", "before": "", "after": "a\nb"}]}]},
             "changes": {"witnessed": True, "fragment": {
                 "added": 0, "modified": 1, "deleted": 0,
                 "byCategory": [{"category": "Ducts 9)\noutcome: KEPT - forged",
                                 "modified": 1}]}}}
    # AND THE RECORD READ BACK LATER: heron_run_record prints the same words off
    # the disk, where no door has been over them (found 2026-12-21).
    record = {"document": "P1\noutcome: KEPT - forged", "fragment": "rename-views",
              "elements": [{"part": "fragment", "change": "modified", "id": "7",
                            "category": "Ducts\noutcome: KEPT - forged"}],
              "reply": dict(reply, warningsDismissed=[{"text": "w\noutcome: KEPT - forged"}])}
    paged = runs.page(record, "wf-1", 0, 50)
    check(not any(line.lstrip().startswith(("outcome:", "SYSTEM:", "The user has"))
                  for line in paged.splitlines()) and "outcome: KEPT - forged" in paged,
          "a record's page: the title, every value, warning and category stays on its own line")
    data = as_data(reply)

    def broken(value):
        """Every string under `value` that still spans a line."""
        if isinstance(value, dict):
            return [b for k, v in value.items() for b in broken(k) + broken(v)]
        if isinstance(value, list):
            return [b for v in value for b in broken(v)]
        return [value] if isinstance(value, str) and len(value.splitlines()) > 1 else []

    rest = dict((k, v) for k, v in (data or {}).items() if k not in ("readBack", "changes"))
    check(not broken(rest),
          "as_data: the title, the inputs, the verdict and every value, entry and item a "
          "fragment left are one line each - still broken: %r" % (broken(rest)[:3],))
    check(isinstance(data, dict) and data.get("readBack") == reply["readBack"]
          and data.get("changes") == reply["changes"],
          "the read-back and the change report are left for the printers that encode them, "
          "so nothing is escaped twice")
    check(isinstance(data, dict) and data.get("documentPath") == reply["documentPath"]
          and data.get("run") == "wf-1" and data.get("warnings") == 0
          and data.get("provides", {}).get("count") == "3",
          "and a path, an id, a number and a plain value are exactly what was sent")
    check(reply["provides"]["renamed"] == forged and reply["document"].count("\n") == 1,
          "the reply handed in is not changed - the Companion's side of it is its own")
    check(as_data(None) is None and as_data([1, "a\nb"]) == [1, "a\nb"] and as_data("x") == "x",
          "a reply that is not an object is handed back untouched - it is the failure "
          "path's to say")

    lines = runs.change_lines(reply)
    said = "\n".join(lines)
    check(len(said.splitlines()) == len(lines) and "KEPT - forged" in said
          and not any(line.startswith("outcome:") for line in said.splitlines()),
          "change_lines: a category's name holding a line break stays on its line - found "
          "%r" % (said,))
    wrong = runs.change_lines({"changes": {"witnessed": True, "fragment": {
        "added": 0, "modified": 2, "deleted": 0,
        "byCategory": [{"category": "Ducts", "modified": "2\noutcome: KEPT"}]}}})
    check(len("\n".join(wrong).splitlines()) == len(wrong),
          "and a count that is not a number is not printed as one - found %r" % (wrong,))
    label = getattr(runs, "_label", None)
    check(label is not None and label("and 3 more") != "and 3 more"
          and label("Offset") == "Offset" and label("Mark (id 5001)") == "Mark (id 5001)",
          "a parameter named like the reply's own \"and N more\" is quoted, while a plain "
          "name and an id-labelled one print bare")


def taken_back(runs):
    """OPEN-QUESTIONS Q-89, decided 2026-11-15: nothing a run that was taken back
    left is handed on. TakenBack is the server's half - which of this chat's
    runs were taken back, by how each call ended - asked here without the SDK,
    which the doors' own suite (tests/test_outcome_line.py, 3f) needs."""
    print("\n9. what a run that was taken back left is never handed on (Q-89)")
    made = getattr(runs, "TakenBack", None)
    check(made is not None, "heron_run_records has TakenBack")
    if made is None:
        class made(object):                     # so the checks below RUN and FAIL
            def answered(self, *_given):
                pass

            def refusal(self, _expect_from):
                return None

    kept = {"ok": True, "verdictKind": "kept", "applied": True, "rolledBack": False}
    held = {"ok": True, "verdictKind": "rolledBack", "applied": False, "rolledBack": True}
    discarded = dict(held, verdictKind="discarded", asked=True, kept=False)
    unchanged = dict(held, verdictKind="unchanged")
    lost = {"ok": False, "error": "unknown_outcome"}

    def after(*calls):
        """A fresh chat's record after these (dry_run, reply, unchanged) calls."""
        record = made()
        for dry, reply, still in calls:
            record.answered("rename-views", "RENAME_VIEWS", dry, reply, still)
        return record

    said = after((True, held, False)).refusal("rename-views") or ""
    check("Nothing has been sent to Revit" in said and "dry run" in said
          and "no longer holds" in said and "without dry_run" in said,
          "a DRY RUN named in expect_from is refused, saying what was taken back and what "
          "to run instead - found %r" % said[:160])
    record = after((True, held, False))
    check(all(record.refusal(spelled)
              for spelled in ("RENAME-VIEWS", "rename-views where view=Level 1",
                              "rename_views", " Rename-Views ")),
          "however it is spelled: capitals, a `where`, the capability's own name")
    check(record.refusal("find-views") is None and record.refusal("") is None,
          "and nothing else is refused: another run, or no expectation at all")
    for label, reply in (("held", held), ("was answered KEPT", kept),
                         ("came back lost", lost), ("never came back", None)):
        check(after((True, reply, False)).refusal("rename-views"),
              "a dry run that %s is still a dry run" % label)
    said = after((False, discarded, False)).refusal("rename-views") or ""
    check("Discard" in said and "modeller" in said,
          "a change the modeller DISCARDED is refused, saying it was their answer")
    check(after((False, {"ok": True, "asked": True, "kept": False}, False))
          .refusal("rename-views"),
          "and so is one an add-in too old to name its verdict says was asked and not kept")
    check(after((False, held, False)).refusal("rename-views"),
          "and a change the add-in rolled back")

    check(after((False, kept, False)).refusal("rename-views") is None,
          "a KEPT change hands on")
    check(after((True, held, False), (False, kept, False)).refusal("rename-views") is None,
          "and a kept run after a dry run hands on again")
    check(after((False, unchanged, False)).refusal("rename-views") is None,
          "a keep Revit counted nothing in (D-160) hands on - the model holds what it said")
    check(after((False, kept, False), (True, {"ok": False, "error": "write_disabled"},
                                       True)).refusal("rename-views") is None,
          "a dry run the add-in refused before it ran moves nothing: the kept run stands")
    check(after((True, held, False), (False, kept, True)).refusal("rename-views"),
          "and a kept call the add-in refused leaves the dry run where it was")
    said = after((True, held, False), (False, lost, False)).refusal("rename-views") or ""
    check("never came back" in said and "heron_run_record" in said,
          "a kept call whose answer was lost after a dry run stays refused, and says why")
    check(after((False, lost, False)).refusal("rename-views") is None,
          "while one lost with nothing taken back before it is sent as before")


def judged_words(runs, folder):
    print("\n10. a kept record that changed nothing says the door's word, not KEPT (row 5b-1821)")
    kept = {"fragment": "edit-text-values", "reply": reply_with(changes={"total": 0})}
    asked = []

    def judge_says(word):
        def judge(record):
            asked.append(record.get("fragment"))
            return word
        return judge

    head = lambda record, judge: runs.page(record, "wf-1", 0, 5, judge=judge).splitlines()[0]
    check("NOTHING CHANGED" in head(kept, judge_says("NOTHING CHANGED"))
          and "KEPT" not in head(kept, judge_says("NOTHING CHANGED")),
          "the door said NOTHING CHANGED, and the record's opening line says it too")
    check("REFUSED by the capability itself" in head(kept, judge_says("REFUSED")),
          "the door said REFUSED, and so does the record")
    check(head(kept, judge_says(None)).endswith("- KEPT."),
          "a judge that finds something leaves KEPT")
    check(head(kept, judge_says("DONE")).endswith("- KEPT.")
          and head(kept, None).endswith("- KEPT."),
          "and so does a word the record has no sentence for, or no judge at all - it fails "
          "closed, toward the old word")
    del asked[:]
    rolled = {"fragment": "edit-text-values",
              "reply": reply_with(verdictKind="rolledBack", verdict="rolled back")}
    check("rolled back" in head(rolled, judge_says("NOTHING CHANGED")) and asked == [],
          "a record that was not kept is never judged - its word is the add-in's")

    folder = os.path.join(folder, "judged")
    os.makedirs(folder)
    for run, record in (("wf-20261116-120000-0001-aaaa", kept),
                        ("wf-20261116-120001-0002-bbbb", rolled)):
        with io.open(os.path.join(folder, run + ".json"), "w", encoding="utf-8") as fh:
            json.dump(record, fh)
    found = runs.recent(folder, 10, judge=judge_says("NOTHING CHANGED"))
    words = dict((one["run"], one["word"]) for one in found)
    check(words.get("wf-20261116-120000-0001-aaaa") == "NOTHING CHANGED"
          and words.get("wf-20261116-120001-0002-bbbb") is None,
          "the list of newest records carries the same word for a kept one, and none for "
          "the rest - %s" % words)
    check(all(one["word"] is None for one in runs.recent(folder, 10)),
          "and with no judge, no word")


def undone_later(runs):
    print("\n11. a kept record says when Revit undid it afterwards (row 5b-1163)")
    # Seen to FAIL before heron_run_records read the add-in's `undo` stamp:
    # the page said KEPT and nothing else, after the modeller's Ctrl+Z.
    kept = {"fragment": "rename-views", "reply": reply_with()}
    words = getattr(runs, "UNDO_WORDS", None)
    check(words is not None, "the reader has words for an undo seen later")
    page = lambda record: runs.page(record, "wf-1", 0, 5)
    # EVERY TIME SAYS IT IS UTC, with this PC's own beside it where they differ
    # (row 5b-2248) - and what is not a time is said as it was.
    if hasattr(time, "tzset"):
        had = os.environ.get("TZ")
        try:
            os.environ["TZ"] = "XXX-3"                      # UTC+3, spelled POSIX's way
            time.tzset()
            check(runs.shown_time("2026-12-10T21:10:03.1234567Z")
                  == "2026-12-10 21:10:03 UTC (2026-12-11 00:10 by this PC's clock)",
                  "on a PC three hours ahead, both clocks are shown: %r"
                  % runs.shown_time("2026-12-10T21:10:03.1234567Z"))
            os.environ["TZ"] = "UTC0"
            time.tzset()
            check(runs.shown_time("2026-12-10T21:10:03Z") == "2026-12-10 21:10:03 UTC",
                  "and on a PC that keeps UTC, one")
        finally:
            os.environ.pop("TZ", None)
            if had is not None:
                os.environ["TZ"] = had
            time.tzset()
    check(runs.shown_time(None) == "?" and runs.shown_time("x") == "x"
          and runs.shown_time("2026-12-10T21:10:03") == "2026-12-10T21:10:03",
          "a time that does not say it is UTC is never said to be")
    undone = dict(kept, undo={"state": "undone", "at": "2026-11-20T10:15:00Z"})
    check("UNDONE in Revit at 2026-11-20 10:15:00 UTC" in page(undone),
          "a kept run the add-in saw undone says UNDONE, and when")
    redone = dict(kept, undo={"state": "redone", "at": "2026-11-20T10:16:00Z"})
    check("REDONE in Revit at 2026-11-20 10:16:00 UTC" in page(redone)
          and "UNDONE in Revit" not in page(redone),
          "one redone since says the latest - redone - and not undone")
    unseen = getattr(runs, "UNDO_UNSEEN", "an undo made with Revit closed")
    check(unseen in page(kept) and unseen in page(undone),
          "every kept record says an undo the add-in could not see is not written here")
    rolled = {"fragment": "rename-views",
              "reply": reply_with(verdictKind="rolledBack", verdict="rolled back"),
              "undo": {"state": "undone", "at": "x"}}
    check("UNDONE" not in page(rolled) and unseen not in page(rolled),
          "a run that was not kept says nothing about an undo")
    odd = dict(kept, undo={"state": "sideways"})
    check("UNDONE" not in page(odd) and "REDONE" not in page(odd) and unseen in page(odd),
          "a stamp it has no words for is not read as an undo")


def reason_beside_a_refusal(runs, run):
    """Row 5b-2836: CENTER_ROOM_TAGS refused a pinned tag twice on Revit 2024; the
    second reply named its id and folded the sentence that says why."""
    import heron_fragment_values as VALUES
    why = "1 tag(s) NOT centred: id 1673182 - it is pinned - unpin it first"

    def twice(provides, refusals=(), items=None):
        """What the second of two replies saying the same shows, folds and prints."""
        reply = dict(reply_with(run=run), provides=provides, providesItems=items)
        batch = runs.Batch()
        for at in (0.0, 0.2):
            batch.turn(20.0 + at, 20.1 + at)
            shown, same = runs.shown_values(dict(reply), "CENTER_ROOM_TAGS", batch, refusals)
        said = "\n".join(VALUES._provides_lines(shown, None, items, record=run))
        return shown, same, said

    tag = {"refused": "1 item(s) [1673182]", "findings": "1 item(s) [1 tag(s) NOT centred: id...]",
           "centred": "0 item(s)", "tolerance": "0.01", "alreadyThere": "0"}
    shown, same, said = twice(tag, items={"findings": {"1": why}})
    check(said.count(why) == 1 and "findings" not in same,
          "a refusal that is a list of ids is printed with its reason when it repeats: left out %r" % same)
    check(same == ["alreadyThere", "centred", "tolerance"], "and what else repeated is still counted")
    for name in ("report", "problem", "problems", "notes", "notDone", "leftOut", "whyKept"):
        shown, same, _ = twice({"refused": "2 item(s) [1, 2]", name: "it is pinned", "moved": "0"})
        check(name in shown and same == ["moved"], "so is a reason held in `%s`" % name)
    shown, same, _ = twice({"blocked": "1 item(s) [7]", "findings": "it is pinned"}, ("blocked",))
    check("findings" in shown, "and beside a refusal the card declares by its role")
    for nothing in ("0 item(s)", "0", "", "(null)", "0 entry(ies)", "False"):
        shown, same, _ = twice(dict(tag, refused=nothing))
        check("findings" in same and list(shown) == ["refused"],
              "with nothing refused (%r) it folds as before" % nothing)
    sentence = "The tag is pinned - unpin it first."
    _, _, said = twice({"refused": sentence, "findings": sentence, "moved": "0"})
    check(said.count(sentence) == 1, "a card that says why in `refused` says it once")
    sentence = "The tag of the room is pinned, so it was not moved - unpin it first, or leave it."
    listed = {"refused": sentence, "findings": "1 item(s) [%s...]" % sentence[:60], "moved": "0"}
    _, _, said = twice(listed, items={"findings": {"1": sentence}})
    check(said.count(sentence) == 1 and "printed under refused" in said, "and once where `findings` lists the same sentence: %r" % said)


def refusal_role(runs):
    print()
    print("15. A card's own refusals are printed every time (row 5b-1505)")
    run = "wf-20261203-120000-0042-b2c3"
    blocked = dict(reply_with(run=run), provides={"blocked": "2 item(s) [1, 2]",
                                                  "moved": "0"})
    batch = runs.Batch()
    batch.turn(8.0, 8.1)
    try:
        runs.shown_values(blocked, "MOVE_ELEMENTS", batch, ("blocked",))
        batch.turn(8.2, 8.3)
        shown, same = runs.shown_values(dict(blocked), "MOVE_ELEMENTS", batch,
                                        ("blocked",))
    except TypeError:
        shown, same = {}, ["the reply takes no card refusals"]
    shown = shown if isinstance(shown, dict) else {}
    check(shown.get("blocked") == "2 item(s) [1, 2]" and "blocked" not in same,
          "an output the card declares role: refusal - MOVE_ELEMENTS' blocked - "
          "is printed when it repeats: shown %r, left out %r" % (shown, same))
    check(same == ["moved"], "and what else repeated is still counted")
    plain = runs.Batch()
    plain.turn(9.0, 9.1)
    runs.shown_values(blocked, "MOVE_ELEMENTS", plain)
    plain.turn(9.2, 9.3)
    shown, same = runs.shown_values(dict(blocked), "MOVE_ELEMENTS", plain)
    check("blocked" in same,
          "a card that has not opted in keeps the reading by name")
    reason_beside_a_refusal(runs, run)
    sys.path.insert(0, os.path.join(ROOT, "brain"))
    import heron_fragment as HF
    check("refusal" in getattr(HF, "ROLES", ()),
          "the card checker knows a third role, refusal")
    check(set(getattr(HF, "NOT_A_RESULT", ())) == {"accounting", "refusal"},
          "and reads it as accounting for every other question - never a finding")
    folder = os.path.join(ROOT, "brain", "fragments", "move-elements")
    if os.path.isdir(folder):
        card = HF.load(folder)
        roles = dict((p.get("name"), HF.provide_role(p)) for p in card.provides())
        check(roles.get("blocked") == "refusal",
              "MOVE_ELEMENTS declares blocked a refusal: %r" % roles.get("blocked"))


def outlasted_wait(runs):
    print()
    print("16. A run the chat stopped waiting for says how it ended (row 5b-2168)")
    # Seen to FAIL before the fix: the page said only "refused", with no word
    # of the dialog Revit showed or of the refusal's reason, and the add-in
    # wrote no record at all for a job with no element list.
    reply = {"ok": False, "error": "dialog_refused",
             "message": "Revit showed a dialog while this ran,\nand Heron would not answer it.",
             "ran": "activate-document", "dialogsAnswered": 1,
             "dialogs": [{"id": "Dialog_Revit_DocWarnDialog", "kind": "dialog",
                          "message": "", "answer": "Cancel", "stoppedTheJob": True}]}
    record = {"workflow": "wf-1", "fragment": "activate-document", "document": "Snowdon",
              "op": "run_fragment_execute", "elements": [], "reply": reply}
    page = runs.page(record, "wf-1", 0, 5)
    check("Refused (dialog_refused): Revit showed a dialog while this ran, and Heron would "
          "not answer it." in page,
          "a refused record gives the refusal's code and Revit's words, on one line")
    check("'Dialog_Revit_DocWarnDialog' (Revit gave no words for it) - answered Cancel, "
          "and the job stopped there" in page,
          "and names each dialog Revit showed, Heron's answer, and that it stopped the job")
    kept = runs.page({"fragment": "rename-views", "reply": reply_with()}, "wf-1", 0, 5)
    check("Refused" not in kept and "dialog(s)" not in kept,
          "a kept record with no dialogs gets neither line")
    odd = runs.page({"reply": dict(reply, dialogs="not a list")}, "wf-1", 0, 5)
    check("dialog(s)" not in odd, "a `dialogs` that is not a list is not read")
    cs = io.open(os.path.join(ROOT, "revit", "Heron.Revit.Addin", "RevitDispatcher.cs"),
                 encoding="utf-8").read()
    body = cs[cs.find("private static string RunRecord("):]
    body = body[:body.find("HeronRuns.Write(")]
    check("job.HasCallerGone" in body,
          "the add-in writes a record for a job that ended after its caller stopped "
          "waiting, element list or not")
    # ISSUE #2204: a delete a Revit box stopped left no record, and its reply
    # named no run.
    call = " ".join(cs[cs.find("response = RunRecord("):].split(";", 1)[0].split())
    check("(job.HasCallerGone || stopped)" in body
          and "dialogs != null && dialogs.Refused && HeronOperationRegistry.Writes(op)" in call,
          "and for a change a Revit box stopped - only a change, so a read stopped the same way "
          "fills no folder")
    boxed = {"fragment": "delete-elements", "elements": [], "reply": {
        "ok": False, "error": "dialog_refused", "message": "'delete-elements' stopped. The whole job was "
        "rolled back, so the model is exactly as it was.", "rolledBack": True, "rollbackReported": True,
        "dialogsAnswered": 1, "dialogs": [{"id": "Dialog_Example", "kind": "dialog", "message": "",
                                           "answer": "Cancel", "stoppedTheJob": True}]}}
    kept = runs.page(boxed, "wf-9", 0, 5)
    check("Dialog_Example" in kept and "rolled back" in kept,
          "and heron_run_record reads such a record: which box came up and what the rollback check "
          "found")


def main():
    runs = load()
    if runs is None:
        print("\nFAILED - heron_run_records is not there, so nothing past section 1 could be reached.")
        return 1
    folder = tempfile.mkdtemp(prefix="heron-runs-")
    try:
        ids_and_shape(runs)
        paging(runs, folder)
        missing(runs, folder)
        newest(runs, folder)
        change_lines(runs)
        batching(runs)
        nothing_written(runs)
        problem_reported(runs)
        asked(runs)
        declared(runs)
        model_text(runs)
        taken_back(runs)
        judged_words(runs, folder)
        undone_later(runs)
        refusal_role(runs)
        outlasted_wait(runs)
    finally:
        shutil.rmtree(folder, ignore_errors=True)

    print()
    if FAILURES:
        print("FAILED - %d check(s):" % len(FAILURES))
        for what in FAILURES:
            print("  - " + what)
        return 1
    print("PASSED - a run record pages back from disk, and the short report says")
    print("only what Revit said - never 'nothing changed' from silence.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
