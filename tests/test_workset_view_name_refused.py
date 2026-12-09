#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
CREATE_WORKSET_3D_VIEWS takes out a new 3D view whose name Revit refused, and
reports its workset once, as not made (version 2) - held in the C# and the
card, read as text.

    python tests/test_workset_view_name_refused.py

WHY THIS EXISTS
---------------
FRAGMENT-ISSUES row 5b-2187, found by reading the code, not seen in Revit.
Version 1 made the view first and named it second. When Revit refused the
name, the catch put the name in `alreadyExisted` and fell through: the view
stayed in the model under Revit's default name, its workset visibility was
set, and the workset went into `created` too - listed both as already there
and as made.

Nothing here runs Revit; the owner proves the card on Revit (NEEDS-CHECKING).
What this holds is each rule the change makes, so that undoing any one reads
FAIL - every check below fails on version 1 (measured 2026-12-09).

WHAT IT HOLDS
-------------
  1. The card is DRAFT at version 2 or later, and its contract provides
     `notMade` as accounting.
  2. A refused name is no longer added to `alreadyExisted`.
  3. A refused name deletes the view just made, and the loop moves on
     (`continue`) before the visibility is set or `created` is written.
  4. The refusal lands in `notMade` with Revit's reason, and a view that could
     not be taken out again is said with the name it is kept under.
  5. A 3D view Revit would not make is said in `notMade`, not dropped silently.
  6. The card's cases carry a negative case for a refused prefix.
"""

import os
import re
import sys

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    sys.stderr.reconfigure(encoding="utf-8", errors="replace")

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
HOME = os.path.join(ROOT, "brain", "fragments", "create-workset-3d-views")
CARD = os.path.join(HOME, "fragment.yaml")
CS = os.path.join(HOME, "impl", "any", "fragment.cs")
CASES = os.path.join(HOME, "tests", "cases.yaml")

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


def code_only(text):
    """The C# with // comments and string contents removed, so a word in a
    comment or a message cannot satisfy a check meant for code."""
    text = re.sub(r'"(?:\\.|[^"\\])*"', '""', text)
    return re.sub(r"//[^\n]*", "", text)


card, cases = read(CARD), read(CASES)
cs = code_only(read(CS))
raw = read(CS)

print("CREATE_WORKSET_3D_VIEWS version 2 - a refused view name (row 5b-2187)")

# 1. The card.
version = re.search(r"^version:\s*(\d+)\s*$", card, re.M)
check(re.search(r"^heron-status:\s*DRAFT\s*$", card, re.M) is not None
      and version is not None and int(version.group(1)) >= 2,
      "1. the card is DRAFT at version 2 or later - its C# moved")
check(re.search(r"- name: notMade\n(?:\s*#[^\n]*\n)*\s*role: accounting\n\s*type: IList<string>",
                card) is not None,
      "1. the contract provides `notMade` as accounting, IList<string>")
check("var notMade = new List<string>();" in cs,
      "1. the C# leaves `notMade` behind")

# The block that sets the name, up to the visibility loop.
start = cs.find("view.Name = name;")
end = cs.find("foreach (var other in worksets)", start)
naming = cs[start:end] if 0 <= start < end else ""

# 2. Never `alreadyExisted` for a refused name.
check(bool(naming) and "alreadyExisted.Add" not in naming,
      "2. a refused name is not added to `alreadyExisted`")

# 3. Deleted, and the loop moves on before visibility and `created`.
check("doc.Delete(view.Id);" in naming,
      "3. the view whose name was refused is deleted in the same change")
check(bool(naming) and naming.rstrip().endswith("}")
      and re.search(r"continue;\s*\}\s*$", naming) is not None,
      "3. the refused workset moves on before visibility is set or `created` is written")

# 4. What `notMade` says.
check(naming.count("notMade.Add(") >= 2,
      "4. both the removed view and a view that could not be removed are in `notMade`")
check("Revit would not name a view" in raw and "It is still in the model as" in raw,
      "4. the words give Revit's refusal, and the name a view kept by force is under")

# 5. A view Revit would not make is not dropped silently.
make = cs[cs.find("View3D.CreateIsometric"):start] if start >= 0 else ""
check(make.count("notMade.Add(") >= 2,
      "5. a 3D view Revit would not make - thrown or null - is in `notMade`")

# 6. The negative case.
check("namePrefix Revit refuses" in cases and "5b-2187" in cases,
      "6. the card's cases carry a negative case for a refused prefix")

print()
print("%d passed, %d failed" % (passes[0], len(failures)))
sys.exit(1 if failures else 0)
