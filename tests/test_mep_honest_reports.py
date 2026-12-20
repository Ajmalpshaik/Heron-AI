#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
CREATE_MEP_RUNS version 5 names the MEP systems Revit removes as its joints
merge them, and REPORT_CONNECTORS version 6 grades an electrical connector as
one - on a circuit or not - never as a duct spigot. Held in the C# and the
cards, read as text.

    python tests/test_mep_honest_reports.py

WHY THIS EXISTS
---------------
Seen 2026-12-13 on Revit 2024 in a scratch test project for VAV families
(not a client job), run wf-20261213-181030-0523-433c:

  * FRAGMENT-ISSUES row 5b-2282. A VAV unit (936206) was placed and two ducts
    were drawn onto its two duct connectors with joinEnds true. The kept
    change said "2 deleted" - ids 936207 and 936208, with no category and no
    name - beside the add-in's line for a delete with Ask to Delete off.
    CREATE_MEP_RUNS deletes nothing; most likely (NOT CONFIRMED in Revit)
    those were the unit's own MEP systems, merged away by the joints.
  * Row 5b-2283. REPORT_CONNECTORS on the same unit said of its power
    connector "connector 3 [(size unreadable)]: NOTHING PLUGGED IN. No clash
    test and no connectivity walk will flag this" and counted it in
    `unconnectedSpigots`.

Nothing here runs Revit; the owner re-proves both cards on Revit. What this
holds is each rule the change makes, so that undoing any one reads FAIL -
every check below FAILS on the code before this change (measured 2026-12-18
on main d1103cb2).

WHAT IT HOLDS
-------------
  1. Both cards are DRAFT with their versions raised (5 and 6) - their C# moved.
  2. CREATE_MEP_RUNS notes the system on BOTH connectors before `ConnectTo`.
  3. After the joints, one regeneration, then each noted system no longer in
     the model goes into `systemsRemoved`, declared on the card.
  4. `summary` says Revit removed them, that a system is not anything drawn,
     and that this card deletes nothing.
  5. REPORT_CONNECTORS reads the circuit (an ElectricalSystem among the refs).
  6. An electrical connector with no physical partner is graded before the
     spigot sentence, counted in `electricalOffCircuit` (declared on the card)
     and never in `unconnectedSpigots`, with no size in its sentence.
  7. The summary line of `findings` says the electrical count beside the spigots.
"""

import os
import re
import sys

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    sys.stderr.reconfigure(encoding="utf-8", errors="replace")

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FRAG = os.path.join(ROOT, "brain", "fragments")
RUNS_CARD = os.path.join(FRAG, "create-mep-runs", "fragment.yaml")
RUNS_CS = os.path.join(FRAG, "create-mep-runs", "impl", "any", "fragment.cs")
CONN_CARD = os.path.join(FRAG, "report-connectors", "fragment.yaml")
CONN_CS = os.path.join(FRAG, "report-connectors", "impl", "any", "fragment.cs")

passes = [0]
failures = []


def check(ok, what):
    if ok:
        passes[0] += 1
        print("  PASS  " + what)
    else:
        failures.append(what)
        print("  FAIL  " + what)


def read(path):
    with open(path, encoding="utf-8") as handle:
        return handle.read()


def draft_at(card, least):
    """The card moved to `least` or later, and is DRAFT - or PROVEN, once a
    proof was signed ON that version (row 5b-2282's CREATE_MEP_RUNS v5 was,
    PR #2070, 2026-12-20). A PROVEN card is only ever signed against its
    current code, so a PROVEN at this version cannot be the old proof."""
    version = re.search(r"^version:\s*(\d+)\s*$", card, re.M)
    return (re.search(r"^heron-status:\s*(DRAFT|PROVEN)\s*$", card, re.M) is not None
            and version is not None and int(version.group(1)) >= least)


runs_card, runs_cs = read(RUNS_CARD), read(RUNS_CS)
conn_card, conn_cs = read(CONN_CARD), read(CONN_CS)

print("CREATE_MEP_RUNS v5 (row 5b-2282) and REPORT_CONNECTORS v6 (row 5b-2283)")

# 1.
check(draft_at(runs_card, 5), "1. CREATE_MEP_RUNS is at version 5 or later, DRAFT or proved on it")
check(draft_at(conn_card, 6), "1. REPORT_CONNECTORS is at version 6 or later, DRAFT or proved on it")

# 2.
connect = runs_cs.find("mine.ConnectTo(best);")
before = runs_cs[max(0, connect - 200):connect] if connect >= 0 else ""
check("watchSystem(mine);" in before and "watchSystem(best);" in before,
      "2. the system on both connectors is noted before the joint")
check("c.MEPSystem" in runs_cs and "system.Category" in runs_cs and "system.Name" in runs_cs,
      "2. it is noted by category, name and id")

# 3.
gone = runs_cs.find("if (watchedSystems.Count > 0)")
tail = runs_cs[gone:gone + 600] if gone >= 0 else ""
check(gone > connect >= 0 and "doc.Regenerate();" in tail and "systemsRemoved.Add(" in tail,
      "3. after the joints, one regeneration, then the systems gone are listed")
check(re.search(r"- name: systemsRemoved\s*\n\s*role: accounting", runs_card) is not None,
      "3. `systemsRemoved` is declared on the card")

# 4.
summary = runs_cs[runs_cs.find("summary = string.Format("):]
check("Revit removed" in summary and "not anything drawn" in summary
      and "this card deletes nothing" in summary,
      "4. `summary` says Revit removed them, not anything drawn, and the card deletes nothing")

# 5.
check("reference.Owner as ElectricalSystem;" in conn_cs,
      "5. the circuit is read from an ElectricalSystem among the refs")

# 6.
graded = conn_cs.find("if (electrical && partner == null)")
spigot = conn_cs.find("var spigot = describeMm(connector);", max(graded, 0))
block = conn_cs[graded:spigot] if 0 <= graded < spigot < conn_cs.find("NOTHING PLUGGED IN{4}") else ""
check(bool(block), "6. an electrical connector is graded before the spigot sentence")
check("electricalOffCircuit++;" in block and "unconnectedSpigots++" not in block
      and "continue;" in block,
      "6. it counts in `electricalOffCircuit`, never in `unconnectedSpigots`")
check("not on a circuit" in block and "describeMm" not in block and "spigot" in block,
      "6. its sentence says not on a circuit, gives no size, and says it is not a spigot")
check(re.search(r"- name: electricalOffCircuit\s*\n(\s*#.*\n)*\s*role: result", conn_card) is not None,
      "6. `electricalOffCircuit` is declared on the card")

# 7.
check("electrical connector(s) not on a circuit" in conn_cs,
      "7. the summary line of `findings` gives the electrical count")

print()
print("%d passed, %d failed" % (passes[0], len(failures)))
sys.exit(1 if failures else 0)
