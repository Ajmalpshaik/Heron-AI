#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
WRITE_ELEMENT_PARAMETERS reads a TEXT write back after the one regeneration
(version 9), and the reply of a kept change with Ask to Delete off no longer
says Revit's deletions were made "on the chat's word" - held in the C# and
the card, read as text.

    python tests/test_text_write_read_back.py

WHY THIS EXISTS
---------------
FRAGMENT-ISSUES row 5b-2186. Measured 2026-12-07 on Revit 2020, a real job
model, run wf-20261207-082205-0053-4ce3: the text "60" written to 'UNIT' on 5
title blocks came back `written 0` with all 5 in `snapped`, while
READ_ELEMENT_TABLE afterwards showed all 5 at 60. Version 8 read text back on
the same Parameter handle straight after the set. The same reply said "45
elements were deleted on the chat's word" - Revit regenerating the revision
schedules inside the title blocks (45 deleted, 42 added), nothing the chat
asked to delete.

Nothing here runs Revit; the owner re-proves the card on Revit. What this
holds is each rule the change makes, so that undoing any one reads FAIL - and
every check below but the last FAILS on the code before this change (13 of 14,
measured 2026-12-07); the last guards the opening words PR4 reads, unchanged.

WHAT IT HOLDS
-------------
  1. The card is DRAFT at version 9 or later - its C# moved.
  2. A text write is no longer counted before the regeneration: no
     `AsString() == value` straight after the set.
  3. A text write joins `pendingText`, and is read back after `doc.Regenerate()`.
  4. Every read-back fetches the element again by its id (`readBack`), for
     text, numbers and references alike.
  5. A `snapped` element says what Revit holds instead, and `unverified` says it
     could not be read back - in `findings`.
  6. The reply's sentence for deletions with Ask to Delete off says the count
     is Revit's, never "on the chat's word".
"""

import os
import re
import sys

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    sys.stderr.reconfigure(encoding="utf-8", errors="replace")

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CARD = os.path.join(ROOT, "brain", "fragments", "write-element-parameters", "fragment.yaml")
CS = os.path.join(ROOT, "brain", "fragments", "write-element-parameters", "impl", "any", "fragment.cs")
GATE = os.path.join(ROOT, "revit", "Heron.Revit.Addin", "RevitFragmentDelete.cs")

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


card, cs, gate = read(CARD), read(CS), read(GATE)

print("WRITE_ELEMENT_PARAMETERS version 9 and the Ask to Delete sentence (row 5b-2186)")

# 1. The card went back to DRAFT with its version raised.
version = re.search(r"^version:\s*(\d+)\s*$", card, re.M)
check(re.search(r"^heron-status:\s*DRAFT\s*$", card, re.M) is not None
      and version is not None and int(version.group(1)) >= 9,
      "1. the card is DRAFT at version 9 or later - its C# moved")

# 2 and 3. Text waits for the regeneration.
regen = cs.find("doc.Regenerate();")
check(re.search(r"if \(parameter\.AsString\(\) == value\) written\+\+;", cs) is None,
      "2. text is not counted written straight after the set")
check(re.search(r"if \(!numeric\)\s*\{[^}]*pendingText\.Add\(element\.Id\);", cs) is not None,
      "3. a text write joins `pendingText`")
text_loop = cs.find("foreach (var id in pendingText)")
check(0 <= regen < text_loop,
      "3. `pendingText` is read back after the one regeneration")
check(re.search(r"pending\.Count > 0 \|\| pendingReference\.Count > 0 \|\| pendingText\.Count > 0", cs)
      is not None,
      "3. a batch of text alone still runs the regeneration")

# 4. Every read-back fetches the element again by its id.
check("Func<ElementId, Parameter> readBack = id =>" in cs and "doc.GetElement(id)" in cs
      and "IsValidObject" in cs[cs.find("Func<ElementId, Parameter> readBack"):],
      "4. `readBack` fetches the element again by its id and checks it is valid")
after = cs[regen:] if regen >= 0 else ""
check("readBack(id)" in after and "readBack(pendingReference[i].Id)" in after
      and "readBack(pending[i].Id)" in after,
      "4. text, references and numbers are all read back through it")
check("parameterOn(pending[i])" not in after and "parameterOn(pendingReference[i])" not in after,
      "4. no read-back asks the Element handle held across the regeneration")

# 5. What `snapped` and `unverified` say.
check(after.count("noteHeld(parameter)") >= 3,
      "5. every `snapped` path notes what Revit holds instead")
check("written, but Revit holds" in cs and "they are in `snapped`" in cs,
      "5. `findings` names the value Revit holds for a `snapped` element")
check("could not be read back after Revit" in cs and "NOT counted as written" in cs,
      "5. `findings` says an `unverified` element was not counted as written")

# 6. The delete sentence.
start = gate.find("private static string WithDeleteUnasked(")
body = gate[start:gate.find("\n        }\n", start)] if start >= 0 else ""
check(bool(body) and "on the chat's word" not in body,
      "6. the sentence no longer says Revit's deletions were made on the chat's word")
check("Revit's own count" in body and "rebuild elements by itself" in body,
      "6. it says the count is Revit's and that Revit rebuilds elements itself")
check("Revit did not ask before deleting: Ask to Delete is off" in body,
      "6. it still opens with what NEEDS-CHECKING PR4 reads first")

print()
print("%d passed, %d failed" % (passes[0], len(failures)))
sys.exit(1 if failures else 0)
