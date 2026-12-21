#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
ADD_FAMILY_CONNECTOR refuses, not throws, where a sound family asks for
something Revit or Heron will not do.

    python tests/test_connector_refusals.py

WHY THIS EXISTS
---------------
Row 5b-2052 (GitHub issue #1434). Version 9 made a port that will not fit
come back through `refused` (row 5b-2051), but three other cases in the same
stretch still THREW after rolling back, so they reached the host as
`fragment_threw` - and a thrown negative is not a proof's negative (D-30):

  (a) Revit refusing the Create...Connector call on the chosen face,
  (b) a face with two openings round the connector's centre,
  (c) a ring not centred on its opening.

The ties to the size parameters ran AFTER the SubTransaction committed and
threw too, with the connector already made. Version 11 makes all of them
refusals inside the SubTransaction: rolled back, nothing kept, the words in
`refused`. This pins that, so undoing it turns this red.

WHAT IT CHECKS
  1. The card is live and at version 11 or later: version 11 brought the
     refusals (PROVEN 2026-12-10, PR #1990). Version 12 changed the C# again
     - ids by number, and a warning about a face that is not round - so it is
     DRAFT until proved again. Whether a status is earned is the proof gate's
     question, not this test's; checks 2 to 6 read the C# that is there now.
  2. Cases (a), (b) and (c) set `refused`; none of them throws.
  3. The ties run inside the SubTransaction, before it commits, and a tie
     Revit will not make sets `refused` rather than throwing.
  4. A refusal rolls the SubTransaction back and empties `sizedBy`.
  5. What would mean Revit misbehaved still throws: no connector and no
     reason, and a size read back wrong.
  6. The test plan has a negative for each case.

Comments are removed before the C# is read, so a rule described in words does
not count.

WHAT IT CANNOT DO
Run it. Whether Revit really refuses each case this way, and whether the tie
case can be reached at all, is NEEDS REAL REVIT - NEEDS-CHECKING Group QP.
"""

import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CARD = os.path.join(ROOT, "brain", "fragments", "add-family-connector")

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


print("1. The card: live, at version 11 or later")
card = read("fragment.yaml")
status = re.search(r"^heron-status:\s*(\S+)", card, re.M)
version = re.search(r"^version:\s*(\d+)", card, re.M)
status = status.group(1) if status else None
version = int(version.group(1)) if version else None
check(status in ("PROVEN", "DRAFT") and version is not None and version >= 11,
      "add-family-connector is live at version 11 or later (read %s %s)" % (status, version))

code = code_of()
throws = re.findall(r"throw new \w+\((.*?)\);", code)

print("2. Revit's refusal, two openings and an off-centre ring are refusals")
for words, name in (("Revit refused the ", "(a) Revit's own refusal of the connector"),
                    ("round the connector's centre, so which one is the port", "(b) two openings round the centre"),
                    ("off the centre of the ring face's opening", "(c) a ring not round its opening")):
    check(not any(words in t for t in throws), "%s is not thrown" % name)
    check(re.search(r"refused = [^;]*" + re.escape(words), code) is not None,
          "%s is set in refused" % name)

print("3. The ties run inside the SubTransaction and refuse")
commit = code.find("trial.Commit()")
first_tie = code.find("tie(BuiltInParameter.CONNECTOR_DIAMETER")
check(commit > 0 and 0 < first_tie < commit,
      "the first tie comes before the SubTransaction commits")
for words in ("cannot be tied to", "Revit would not tie"):
    check(not any(words in t for t in throws), "\"%s\" is not thrown" % words)
check(re.search(r"Func<BuiltInParameter, FamilyParameter, string, string> tie", code) is not None,
      "tie gives back its refusal instead of throwing")

print("4. A refusal rolls back and keeps nothing")
roll = re.search(r"if \(refused == null\) trial\.Commit\(\); else \{ trial\.RollBack\(\); (.*?)\}", code)
check(roll is not None, "a refusal rolls the SubTransaction back")
check(roll is not None and "sizedBy.Clear()" in roll.group(1),
      "sizedBy is emptied when nothing was kept")

print("5. What would mean Revit misbehaved still throws")
check(any("and gave no reason" in t for t in throws), "no connector and no reason still throws")
check(any("The connector's diameter reads" in t for t in throws), "a diameter read back wrong still throws")
check(any("where its parameters size a port" in t for t in throws), "a width or height read back wrong still throws")

print("6. The test plan has a negative for each case")
cases = read("tests", "cases.yaml")
neg = re.sub(r"\s+", " ", cases[cases.find("\nnegative:"):]) if "\nnegative:" in cases else ""
check("5b-2052" in neg, "cases.yaml's negatives name row 5b-2052")
for words in ("Revit refused the", "openings round the connector's centre",
              "off the centre of the ring face's opening", "would not tie"):
    check(words in neg, "a negative expects \"%s\"" % words)

print()
print("%d passed, %d failed" % (passes[0], len(failures)))
sys.exit(1 if failures else 0)
