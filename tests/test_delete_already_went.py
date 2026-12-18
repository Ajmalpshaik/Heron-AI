#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
DELETE_ELEMENTS never calls an element refused that went with an earlier one.

    python tests/test_delete_already_went.py

WHY THIS EXISTS
---------------
Row 5b-2263. On 2026-12-18, Revit 2024, Ajmal PS's purge of a test project
from the metric MEP template: FIND_PURGEABLE_ELEMENTS handed 258 on, the count
was met, 2,213 were deleted - and version 6 said Revit would not delete 47 of
them, each "Element elementId not found in this Document". Every one of the 47
was already in `deleted`: a family's own type, gone with the family asked for
before it. The delete loop still sent its own delete, which threw.

Version 7 steps over an id already in `deleted` before anything is tried, keeps
it in `alreadyWent`, and says so in `deletedByCategory`. This pins that.

WHAT IT CHECKS
  1. The card is DRAFT at version 7 (or PROVEN again on a proof of this code)
     and its contract provides alreadyWent.
  2. In the delete loop, before the trial and before the real delete, an id
     already in `deleted` goes to alreadyWent and is skipped - never refused.
  3. deletedByCategory says how many had already gone.
  4. The test plan has the case, and NEEDS-CHECKING QV9 is written.

Comments are removed before the C# is read.

WHAT IT CANNOT DO
Run it. NEEDS REAL REVIT - NEEDS-CHECKING Group QV, item QV9.
"""

import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

def proven_on_current_proof(slug):
    """PROVEN on a proof that still matches the card - read by Heron's own
    `proof_is_stale()`, which knows a proof signed from 2026-12-03 covers the
    contract as well as impl/ (row 5b-1153). A plain `fingerprint()` hashes
    impl/ alone and read every such proof stale."""
    try:
        sys.path.insert(0, os.path.join(ROOT, "brain"))
        import heron_fragment as _hf
        frag = _hf.load(os.path.join(ROOT, "brain", "fragments", slug))
        return frag.status == "PROVEN" and not frag.proof_is_stale()
    except Exception:                                   # noqa: BLE001 - reads as not proven
        return False

CARD = os.path.join(ROOT, "brain", "fragments", "delete-elements")

failures = []
passes = [0]


def check(ok, what):
    print("  %-5s %s" % ("ok" if ok else "FAIL", what))
    if ok:
        passes[0] += 1
    else:
        failures.append(what)


def read(*parts):
    with io.open(os.path.join(CARD, *parts), encoding="utf-8") as handle:
        return handle.read()


def code_of():
    """The card's C# with // and /* */ comments removed - strings kept."""
    text = read("impl", "any", "fragment.cs")
    out, i, n = [], 0, len(text)
    while i < n:
        c = text[i]
        if c == '"':
            j = i + 1
            while j < n and text[j] != '"':
                j += 2 if text[j] == "\\" else 1
            out.append(text[i:j + 1])
            i = j + 1
        elif text.startswith("//", i):
            j = text.find("\n", i)
            i = n if j < 0 else j
        elif text.startswith("/*", i):
            j = text.find("*/", i)
            i = n if j < 0 else j + 2
        else:
            out.append(c)
            i += 1
    return re.sub(r"\s+", " ", "".join(out))


print("1. The card: DRAFT at version 7, alreadyWent in its contract")
card = read("fragment.yaml")
status = re.search(r"^heron-status:\s*(\S+)", card, re.M)
version = re.search(r"^version:\s*(\d+)", card, re.M)
status = status.group(1) if status else None
version = int(version.group(1)) if version else None
check(version is not None and version >= 7 and (status == "DRAFT" or proven_on_current_proof("delete-elements")),
      "delete-elements is DRAFT at version 7 or later, or PROVEN again on a proof of this code (read %s %s)" % (status, version))
check(re.search(r"- name: alreadyWent\n(?:\s*#.*\n)*\s*role: accounting\n\s*type: IList<ElementId>", card) is not None,
      "the contract provides alreadyWent, an accounting list of ids")

print("2. The loop steps over one already gone - before the trial, never refused")
code = code_of()
loop_at = code.find("foreach (var id in deleteNow) {")
check(loop_at >= 0, "the delete loop is found")
loop = code[loop_at:] if loop_at >= 0 else ""
skip = re.search(r"foreach \(var id in deleteNow\) \{ if \(deleted\.Contains\(id\)\) \{ alreadyWent\.Add\(id\); continue; \}", code)
check(skip is not None,
      "the FIRST thing the loop does: an id already in deleted goes to alreadyWent and is skipped")
trial = loop.find("new SubTransaction(doc)")
real = loop.find("var went = doc.Delete(id);")
check(skip is not None and 0 < trial and 0 < real,
      "the skip comes before the trial and before the real delete")
check("var alreadyWent = new List<ElementId>();" in code, "alreadyWent is a list kept for the reply")
check(not re.search(r"alreadyWent[^;]*refused\.Add|refused\.Add\([^)]*\)[^;]*alreadyWent", code),
      "nothing in alreadyWent is also put in refused")

print("3. The sentence says how many had already gone")
check(re.search(r"alreadyWent\.Count > 0 \? \" \" \+ alreadyWent\.Count \+ \" of those asked for had already gone", code) is not None,
      "deletedByCategory names how many had already gone - deleted, not refused")

print("4. The test plan and the Revit check")
cases = read("tests", "cases.yaml")
check("VERSION 7" in cases and "alreadyWent" in cases, "cases.yaml has a version 7 case")
with io.open(os.path.join(ROOT, "docs", "needs-checking", "group-qv.md"), encoding="utf-8") as handle:
    qv = handle.read()
check("| **QV9** |" in qv and "5b-2263" in qv, "NEEDS-CHECKING Group QV has QV9 for the Revit run")

print()
print("%d passed, %d failed" % (passes[0], len(failures)))
sys.exit(1 if failures else 0)
