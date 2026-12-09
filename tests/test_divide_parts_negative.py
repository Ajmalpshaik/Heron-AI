#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
DIVIDE_PARTS can come back EMPTY in its own best D-30 negative.

    python tests/test_divide_parts_negative.py

WHY IT EXISTS - FRAGMENT-ISSUES ROW 5b-2184, ISSUE #1844
---------------------------------------------------------
On 2026-12-05, Revit 2024, version 3 answered a level above every wall
rightly - "no part was cut ... NOTHING WAS DIVIDED.", `divided` 0 - and the
leg still could not be the proof's negative: `partCountAfter` was declared
`role: result`, and it counts the 4 parts the walls carried BEFORE the run, so
the proof check read 4 as something found. Version 4 declares it
`role: accounting`, like `partCountBefore`.

What this checks, with no Revit:

  1. The contract: `divided` is the card's only result, `partCountBefore` and
     `partCountAfter` are accounting, and the version is above 3.
  2. The C# still counts `partCountAfter` over every part the source elements
     carry - the reason it is accounting - and `divided` only from parts whose
     element gained parts.
  3. The judge (heron_validate.looks_empty), reading the two legs as the
     2026-12-05 run carried them, calls the no-part-cut negative EMPTY and the
     positive found.

That Revit answers this way again is NEEDS-CHECKING check DQ3e, still owed.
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

FOLDER = os.path.join(ROOT, "brain", "fragments", "divide-parts")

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
print("1. DIVIDE_PARTS's contract")
frag = HF.load(FOLDER)
provides = dict((d.get("name"), d) for d in (frag.provides() or [])
                if isinstance(d, dict) and d.get("name"))
check((provides.get("divided") or {}).get("role") == "result",
      "`divided` is `role: result`")
check((provides.get("partCountBefore") or {}).get("role") == "accounting",
      "`partCountBefore` is `role: accounting`")
check((provides.get("partCountAfter") or {}).get("role") == "accounting",
      "`partCountAfter` - parts there before the run included - is `role: accounting` (row 5b-2184)")
results = sorted(n for n, d in provides.items() if d.get("role") == "result")
check(results == ["divided"], "`divided` is its only result (got %s)" % results)
try:
    version = int(frag.data.get("version"))
except (TypeError, ValueError):
    version = 0
check(version >= 4, "the card's version is above 3 (got %s)" % frag.data.get("version"))

# ---------------------------------------------------------------------------
print("2. The C# behind it")
code = code_of(FOLDER)
check(re.search(r"partCountAfter\s*\+=\s*PartUtils\.GetAssociatedParts\(doc,\s*s,", code) is not None,
      "`partCountAfter` counts every part the source elements carry, old ones included")
check(re.search(r"if\s*\(cut\)\s*divided\+\+", code) is not None,
      "`divided` counts only parts whose element gained parts")

# ---------------------------------------------------------------------------
print("3. The judge reads row 5b-2184's negative as EMPTY, its positive as found")
# Both legs as the 2026-12-05 run carried them (Revit 2024, session 14992,
# "S1205 Blank"): `cutters`, `lines`, `parts` and `refusal` are there too,
# though the contract does not declare them.
refused = ("Revit made the division but no part was cut - no element named here carries "
           "more parts than before (4), so the datum(s) named cross none of these parts. "
           "The division and its work plane were taken back. NOTHING WAS DIVIDED.")
negative = {"ok": True, "provides": {
    "cutters": "1 item(s) [1594152]",
    "divided": "0",
    "findings": "0 item(s)",
    "lines": "1 item(s) [Revit made the division but no part was cut - no element n...]",
    "partCountAfter": "4",
    "partCountBefore": "4",
    "parts": "4 item(s) [1594157, 1594158, 1594159, ...]",
    "refusal": refused,
    "report": refused}}
positive = {"ok": True, "provides": {
    "cutters": "1 item(s) [1594152]",
    "divided": "4",
    "findings": "1 item(s) [4 of 4 part(s) divided at 1 datum(s); their elements carried...]",
    "lines": "0 item(s)",
    "partCountAfter": "9",
    "partCountBefore": "4",
    "parts": "4 item(s) [1594157, 1594158, 1594159, ...]",
    "refusal": "(null)",
    "report": ""}}
roles, names = HV.contract_of(frag)
strings = HV.string_results(frag)
check("partCountAfter" not in (strings or []),
      "`partCountAfter` is not read as a text result")
check(HV.looks_empty(negative, roles, names, strings),
      "the negative - a level above every wall, no part cut - reads as nothing found")
check(not HV.looks_empty(positive, roles, names, strings),
      "the positive - 4 of 4 parts divided - reads as something found")

print()
if failures:
    print("%d check(s) failed." % len(failures))
    sys.exit(1)
print("Every check passed. The card has not run in Revit since: NEEDS-CHECKING DQ3e.")
