#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Four cards written on 2026-12-22 and one widened, none of them run in Revit.

    python tests/test_s23_new_cards.py

WHAT THIS CHECKS - as text, with comments removed; nothing here runs a card
  1. Every new card: DRAFT with no proof, the risk it should have, a printed
     refusal, positive and negative cases, a job file that sets a negative.
  2. EXPORT_VIEWS_TO_CAD_FORMAT: a format an older Revit has not got is refused
     by name; files already there are refused before the first export; it makes
     no folder and deletes no file.
  3. EXPORT_FABRICATION_TO_PCF: the same two rules on the file.
  4. EDIT_ASSEMBLY_MEMBERS: every member out is refused before anything moves,
     Revit is asked first, and a change that did not take is rolled back.
  5. CHECK_FABRICATION_CONNECTIONS: a READ that never calls Revit's check that
     writes warnings, and never checks the whole model instead of a selection.
  6. LINK_FILES version 4: a Navisworks model is refused in words where Revit has
     no way to link one, and is never gathered from a folder.

WHAT IT CANNOT DO
Run any of it in Revit. That is what the job files are for.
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
    "export-views-to-cad-format": ("EXPORT_VIEWS_TO_CAD_FORMAT", "PUBLISH"),
    "export-fabrication-to-pcf": ("EXPORT_FABRICATION_TO_PCF", "PUBLISH"),
    "edit-assembly-members": ("EDIT_ASSEMBLY_MEMBERS", "MODIFY"),
    "check-fabrication-connections": ("CHECK_FABRICATION_CONNECTIONS", "READ"),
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

    print("1. Every new card")
    for name in sorted(CARDS):
        capability, risk = CARDS[name]
        data = yaml.safe_load(read(FRAG, name, "fragment.yaml"))
        needs = data["contract"]["needs"]
        provides = data["contract"]["provides"]
        check(data["capability"] == capability and data["risk"] == risk,
              "%s is %s, %s" % (name, capability, risk))
        check(data["revit"] == ALL, "%s claims 2020 to 2027" % name)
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
        jobs = yaml.safe_load(read(JOBS, "%s-scratch-2026-12-22.yaml" % name))["jobs"]
        check(len(jobs) == 1 and jobs[0]["fragment"] == name and jobs[0].get("negative-set")
              and jobs[0]["negative-set"] != jobs[0]["set"]
              and jobs[0]["expect"] in [p["name"] for p in provides if p.get("role") == "result"],
              "%s has a job with a negative of its own, judged on a result" % name)

    print("2. EXPORT_VIEWS_TO_CAD_FORMAT")
    text = code("export-views-to-cad-format")
    check(re.search(r'#if !REVIT2025_OR_GREATER\s+else if \(kind == "step"\)\s+refused = ', text) is not None,
          "STEP is refused by name before Revit 2025")
    check(re.search(r'#if REVIT2020 \|\| REVIT2021\s+else if \(kind == "obj"\)\s+refused = ', text) is not None,
          "OBJ is refused by name before Revit 2022")
    check(re.search(r'#if REVIT2020\s+else if \(kind == "stl"\)\s+refused = ', text) is not None,
          "STL is refused by name on Revit 2020")
    check(before(text, "standing.Count > 0 && !overwrite", "doc.Export("),
          "files already there are refused, before the first export")
    check("CreateDirectory" not in text and "File.Delete" not in text, "it makes no folder and deletes no file")

    print("3. EXPORT_FABRICATION_TO_PCF")
    text = code("export-fabrication-to-pcf")
    check(before(text, "File.Exists(full) && !overwrite", "FabricationUtils.ExportToPCF("),
          "a file already there is refused, before the export")
    check("CreateDirectory" not in text and "File.Delete" not in text, "it makes no folder and deletes no file")

    print("4. EDIT_ASSEMBLY_MEMBERS")
    text = code("edit-assembly-members")
    check(before(text, "!adding && ids.Count == before.Count", ".RemoveMemberIds("),
          "taking every member out is refused, before anything moves")
    check(before(text, ".CanRemoveElementsFromAssembly(", ".RemoveMemberIds(")
          and before(text, ".AreElementsValidForAssembly(doc, ids", ".AddMemberIds("),
          "Revit is asked first, both ways")
    check(re.search(r"if \(wrong\.Count > 0\)\s+throw ", text) is not None,
          "a change that did not take is rolled back")

    print("5. CHECK_FABRICATION_CONNECTIONS")
    text = code("check-fabrication-connections")
    check(not re.search(r"Transaction|\.Set\(|doc\.Delete|\.Create\(|CheckConnections|PostReviewable", text),
          "it writes nothing and posts no warning")
    check("ValidateConnectionsForAllFabricationParts(false)" in text, "Revit's own check is asked to move no straight")
    check(before(text, "notFabrication.Add(", "if (handedIn == 0)"),
          "the whole model is read only when nothing was handed in")
    check("jointsChecked == 0 ?" in text and text.count("NOTHING WAS CHECKED") == 2,
          "nothing looked at is never a clean answer")

    print("6. LINK_FILES, a Navisworks model")
    text = code("link-files")
    check(before(text, "if (coordination == null)\n            {", '"LinkCoordinationModelFromLocalPath"')
          and "Insert > Coordination Model" in text,
          "a Revit with no way to link one says so, before anything is made")
    gathers = re.search(r'if \((ext == "\.rvt"[^)]*)\) files\.Add', text)
    check(gathers is not None and ".nw" not in gathers.group(1), "a folder still gathers no Navisworks file")
    jobs = yaml.safe_load(read(JOBS, "link-files-nwc-scratch-2026-12-22.yaml"))["jobs"]
    check(len(jobs) == 1 and jobs[0]["fragment"] == "link-files" and jobs[0]["negative-set"] != jobs[0]["set"],
          "its job has a negative of its own")

    print("")
    if failures:
        print("%d FAILED" % len(failures))
        return 1
    print("All of it holds. NONE OF THIS IS A RUN IN REVIT.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
