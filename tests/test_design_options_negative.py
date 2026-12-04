#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
REPORT_DESIGN_OPTIONS can come back EMPTY in its D-30 negative.

    python tests/test_design_options_negative.py

WHY IT EXISTS - FRAGMENT-ISSUES ROW 5b-2167, ISSUE #1767
---------------------------------------------------------
On 2026-12-03, Revit 2024, the card answered rightly on both legs - six
options on Snowdon Towers, none on a scratch project - and still could not be
signed: `activeOption` was declared `role: result` and is ALWAYS filled
("Main Model" whenever no option is being edited), so the project with no
options read as content. Version 3 declares it `role: accounting`.

What this checks, with no Revit:

  1. The contract: `optionCount` is the card's only result, `activeOption` is
     accounting, and the version is above 2.
  2. The C# still starts `activeOption` at "Main Model" - the reason it is
     accounting - and `optionCount` is the options' count.
  3. The judge (heron_validate.looks_empty), reading the two legs exactly as
     that night's run record carries them, calls the negative EMPTY and the
     positive found.

That Revit answers this way again is NEEDS-CHECKING check QH1, still owed.
"""

import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))
sys.path.insert(0, os.path.join(ROOT, "tests", "support"))
import scratch_audit                                            # noqa: E402

scratch_audit.plant()

import heron_fragment as HF                                     # noqa: E402
import heron_validate as HV                                     # noqa: E402

FOLDER = os.path.join(ROOT, "brain", "fragments", "report-design-options")

failures = []


def check(ok, what):
    print(("  ok    " if ok else "  FAIL  ") + what)
    if not ok:
        failures.append(what)


def code_of(folder):
    """The fragment's C# with // and /* */ comments removed, so a rule
    described in words does not count."""
    with io.open(os.path.join(folder, "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
        text = handle.read()
    text = re.sub(r"/\*.*?\*/", "", text, flags=re.S)
    return "\n".join(re.sub(r"//.*$", "", line) for line in text.splitlines())


# ---------------------------------------------------------------------------
print("1. REPORT_DESIGN_OPTIONS's contract")
frag = HF.load(FOLDER)
provides = dict((d.get("name"), d) for d in (frag.provides() or [])
                if isinstance(d, dict) and d.get("name"))
check((provides.get("optionCount") or {}).get("role") == "result",
      "`optionCount` is `role: result`")
check((provides.get("activeOption") or {}).get("role") == "accounting",
      "`activeOption` - always filled - is `role: accounting` (row 5b-2167)")
results = sorted(n for n, d in provides.items() if d.get("role") == "result")
check(results == ["optionCount"], "`optionCount` is its only result (got %s)" % results)
try:
    version = int(frag.data.get("version"))
except (TypeError, ValueError):
    version = 0
check(version >= 3, "the card's version is above 2 (got %s)" % frag.data.get("version"))

# ---------------------------------------------------------------------------
print("2. The C# behind it")
code = code_of(FOLDER)
check(re.search(r"var\s+activeOption\s*=\s*\"Main Model\"\s*;", code) is not None,
      "`activeOption` starts at \"Main Model\" - filled whether or not anything is found")
check(re.search(r"var\s+optionCount\s*=\s*options\.Count\s*;", code) is not None,
      "`optionCount` is the count of design options collected")

# ---------------------------------------------------------------------------
print("3. The judge reads row 5b-2167's negative as EMPTY, its positive as found")
# Both legs as the run record of 2026-12-03 carries them (Revit 2024, session
# 14440): `options` and `activeId` are there too, though the contract does not
# declare them.
negative = {"ok": True, "provides": {
    "activeId": "(null)",
    "activeOption": "Main Model",
    "findings": "1 item(s) [this project has NO design options. Everything is in the Mai...]",
    "optionCount": "0",
    "options": "0 item(s)",
    "unresolvedElements": "0"}}
positive = {"ok": True, "provides": {
    "activeId": "(null)",
    "activeOption": "Main Model",
    "findings": "8 item(s) [6 design option(s). Currently editing: Main Model. Elements ...]",
    "optionCount": "6",
    "options": "6 item(s) [Twisty Trellis  <primary>, Simple Dome, ...]",
    "unresolvedElements": "0"}}
roles, names = HV.contract_of(frag)
strings = HV.string_results(frag)
check("activeOption" not in (strings or []),
      "`activeOption` is not read as a text result")
check(HV.looks_empty(negative, roles, names, strings),
      "the negative - a project with no design options - reads as nothing found")
check(not HV.looks_empty(positive, roles, names, strings),
      "the positive - six options - reads as something found")

print()
if failures:
    print("%d check(s) failed." % len(failures))
    sys.exit(1)
print("Every check passed. The card has not run in Revit since: NEEDS-CHECKING QH1.")
