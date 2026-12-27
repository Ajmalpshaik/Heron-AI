#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Five cards written on 2026-12-21, none of them run in Revit.

    python tests/test_s21_new_cards.py

WHAT THIS CHECKS - as text, with comments removed; nothing here runs a card
  1. Every card: DRAFT with no proof, the risk it should have, only the releases
     that have its API, a printed refusal, positive and negative cases, a job
     file that sets a negative.
  2. SET_LINK_DISPLAY: Custom is refused on Revit 2024 and a view whose template
     holds the links is refused.
  3. EXPORT_MODEL_TO_GBXML: PUBLISH; a file already there is refused unless
     overwrite is asked for, BEFORE the export; it makes no folder and no energy
     model.
  4. SET_SHEET_COLLECTION: a blank name is not "none"; the collection is made
     only after the numbers were checked; an empty new one is rolled back.
  5. EDIT_PANEL_SCHEDULE: a slot in use is refused before anything is added; a
     move asks Revit first and is rolled back when another circuit shifted; a
     spare or space Revit locked is unlocked in the same step that removes or
     moves it, and a locked circuit is refused with the way to unlock it.
  6. REPORT_COPY_MONITORED: a READ that writes nothing; an element Revit would
     not answer for is not called "not monitored".

WHAT IT CANNOT DO
Run any of it in Revit. That is what the five job files are for.
"""

import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FRAG = os.path.join(ROOT, "brain", "fragments")
JOBS = os.path.join(ROOT, "tools", "jobs")
ALL = ["2020", "2021", "2022", "2023", "2024", "2025", "2026", "2027"]

CARDS = {
    "set-link-display": ("SET_LINK_DISPLAY", "MODIFY", ALL[4:]),
    "export-model-to-gbxml": ("EXPORT_MODEL_TO_GBXML", "PUBLISH", ALL),
    "set-sheet-collection": ("SET_SHEET_COLLECTION", "MODIFY", ALL[5:]),
    "edit-panel-schedule": ("EDIT_PANEL_SCHEDULE", "MODIFY", ALL),
    "report-copy-monitored": ("REPORT_COPY_MONITORED", "READ", ALL),
}

failures = []


def check(ok, what):
    print("  %-5s %s" % ("ok" if ok else "FAIL", what))
    if not ok:
        failures.append(what)


def read(*parts):
    with io.open(os.path.join(*parts), encoding="utf-8") as handle:
        return handle.read()


def code(card):
    text = re.sub(r"/\*.*?\*/", "", read(FRAG, card, "impl", "any", "fragment.cs"), flags=re.S)
    return "\n".join(re.sub(r"^\s*//.*$", "", line) for line in text.splitlines())


def before(text, first, second):
    """True when both are there and `first` comes first."""
    a, b = text.find(first), text.find(second)
    return a >= 0 and b >= 0 and a < b


def main():
    try:
        import yaml
    except ImportError:
        print("CANNOT RUN: PyYAML is not installed (pip install pyyaml).")
        return 3

    print("1. Every card")
    for name in sorted(CARDS):
        capability, risk, releases = CARDS[name]
        data = yaml.safe_load(read(FRAG, name, "fragment.yaml"))
        needs = data["contract"]["needs"]
        provides = data["contract"]["provides"]
        check(data["capability"] == capability and data["risk"] == risk,
              "%s is %s, %s" % (name, capability, risk))
        check(data["revit"] == releases, "%s claims only the releases that have its API" % name)
        # A run in Revit moves a card past DRAFT; until then it carries no proof.
        check(data["heron-status"] != "DRAFT" or not data.get("proof"),
              "%s: no proof is claimed while it is DRAFT" % name)
        if risk != "READ":
            check([p["name"] for p in provides if p.get("role") == "refusal"] == ["refused"],
                  "%s prints its refusal" % name)
        check(all("absent" in n for n in needs if n.get("optional") and n.get("source") == "request"),
              "%s: a value left out says what it means" % name)
        cases = yaml.safe_load(read(FRAG, name, "tests", "cases.yaml"))
        check(cases.get("positive") and cases.get("negative")
              and all(c.get("given") and c.get("expect") for c in cases["positive"] + cases["negative"]),
              "%s has positive and negative cases" % name)
        jobs = yaml.safe_load(read(JOBS, "%s-scratch-2026-12-21.yaml" % name))["jobs"]
        check(len(jobs) == 1 and jobs[0]["fragment"] == name and jobs[0].get("negative-set")
              and jobs[0]["negative-set"] != jobs[0]["set"]
              and jobs[0]["expect"] in [p["name"] for p in provides if p.get("role") == "result"],
              "%s has a job with a negative of its own, judged on a result" % name)

    print("2. SET_LINK_DISPLAY")
    text = code("set-link-display")
    check(re.search(r'#if REVIT2024\s+if \(go && mode == "custom"\)\s+stop\(', text) is not None,
          "Custom is refused on Revit 2024, where the API does not take it")
    check(before(text, "VIS_GRAPHICS_RVT_LINKS", ".SetLinkOverrides("),
          "the view template is asked before anything is written")

    print("3. EXPORT_MODEL_TO_GBXML")
    text = code("export-model-to-gbxml")
    check(before(text, "File.Exists(full) && !overwrite", "doc.Export("),
          "a file already there is refused, before the export")
    check("CreateDirectory" not in text and "File.Delete" not in text and "EnergyAnalysisDetailModel.Create" not in text,
          "it makes no folder and no energy model, and deletes no file")
    check("REVIT2027_OR_GREATER" in text, "Revit 2027 has its own call, without the option it dropped")

    print("4. SET_SHEET_COLLECTION")
    text = code("set-sheet-collection")
    check(before(text, "wanted.Length == 0", "SheetCollection.Create("), "a blank name is refused, never read as none")
    check(before(text, "taken.TryGetValue(", "SheetCollection.Create("),
          "the sheet numbers are checked before a collection is made")
    check(before(text, "SheetCollection.Create(", "if (sheetsMoved == 0)")
          and re.search(r"if \(sheetsMoved == 0\)\s+throw ", text) is not None,
          "a new collection nothing went into is rolled back")

    print("5. EDIT_PANEL_SCHEDULE")
    text = code("edit-panel-schedule")
    check(before(text, 'if (adding && before != "empty")', ".AddSpare("), "a slot in use is refused before a spare is added")
    check(before(text, "if (!adding && before != word)", ".RemoveSpare("), "only a spare is removed as a spare")
    check(before(text, ".CanMoveSlotTo(", ".MoveSlotTo("), "Revit is asked whether the move can be made, first")
    check(re.search(r"if \(shifted\.Count > 0\)\s+throw ", text) is not None,
          "a move that shifted another circuit is rolled back")
    # VERSION 2 (rows 5b-2424 and 5b-2425, Revit 2024 on 2026-12-27).
    removing = text[text.find("if (go && !locking)"):text.find('if (go && mode == "move")')]
    check(before(removing, "new SubTransaction(doc)", ".RemoveSpare(") and "setLock(" not in removing
          and "is locked in the schedule" not in removing,
          "a locked spare is removed as it stands, which Revit 2024 does, inside a step of its own")
    check(re.search(r"step\.RollBack\(\);\s*if \(stateOf\(slot\) != before[^;]*;\s*refused\.Add\(", removing) is not None,
          "a removal that failed is taken back and read again")
    moving = text[text.find('if (go && mode == "move")'):]
    check(before(moving, "wasLocked && !filler", "setLock(start, false)")
          and before(moving, "setLock(start, false)", ".MoveSlotTo(")
          and before(moving, ".MoveSlotTo(", "setLock(destination, true)"),
          "a locked circuit is refused; a locked spare is unlocked, moved and locked again")
    check('ask again with edit \\"unlock\\"' in moving, "a locked circuit's refusal says how to unlock it")
    # A symbol the add-in hands over: it has no REVIT2023_OR_GREATER (row 5b-2435).
    check(re.search(r"#if !\(REVIT2020 \|\| REVIT2021 \|\| REVIT2022\)[^#]*SetLockSlot\([^#]*#else", text) is not None
          and len(re.findall(r"\.SetLockSlot\(", text)) == 1,
          "the unlocking call is compiled only where Revit has it, 2023 and later")
    check("unnamed.Count" in text and "carry no Panel Name (ids " in text,
          "a panel with a schedule and a blank Panel Name is counted, with its id")
    check(re.search(r"try\s*\{\s*doc\.Regenerate\(\);\s*\}\s*catch \(Exception ex\)\s*\{\s*throw ", text) is not None,
          "a model that would not regenerate stops the whole call")

    print("6. REPORT_COPY_MONITORED")
    text = code("report-copy-monitored")
    check(not re.search(r"Transaction|\.Set\(|doc\.Delete|\.Create\(", text), "it writes nothing")
    check(re.search(r"catch \(Exception\) \{ unread\+\+; continue; \}", text) is not None,
          "an element Revit would not answer for is counted apart")

    print("")
    if failures:
        print("%d FAILED" % len(failures))
        return 1
    print("All of it holds. NONE OF THIS IS A RUN IN REVIT.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
