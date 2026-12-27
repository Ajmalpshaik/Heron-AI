#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Four cards that said no the wrong way: one left its half-made component in the
model, one threw where it should have refused, and two settings cards wrote the
old value back where they should have rolled back. Held in their C#, read as text.

    python tests/test_refused_leaves_nothing.py

WHY THIS EXISTS
---------------
Row 5b-2341: PLACE_ADAPTIVE_COMPONENTS made an instance, then set its points;
a point Revit would not take left the instance in the model, uncounted. And
SELECT_BY_PARAMETER_VALUE threw on a matchMode it does not know, which Heron
counts as a tool that crashed. Row 5b-2530: SET_ENERGY_SETTINGS and
SET_MECHANICAL_SETTINGS, refused on the second setting, wrote the first one's old
value over it - a second change to Revit - and the reply read KEPT above
"NOTHING WAS CHANGED".

IT READS THE ORDER OF WORDS IN THE C#, AND NOTHING MORE. No Revit runs here, so
no check here says that a component is really taken back or that a refusal is
really answered: only a run in Revit does, and each card is DRAFT until it is
run. Every check but the last FAILS on the code before it.
"""

import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

failures = []


def check(ok, what):
    print("  %-5s %s" % ("ok" if ok else "FAIL", what))
    if not ok:
        failures.append(what)


def card(name, *parts):
    with open(os.path.join(ROOT, "brain", "fragments", name, *parts), encoding="utf-8") as handle:
        return handle.read()


def code(name):
    """The card's C# with every // comment out, so a rule written in a comment
    cannot stand in for the code that keeps it."""
    return "\n".join(line.split("//", 1)[0] for line in
                     card(name, "impl", "any", "fragment.cs").splitlines())


def in_order(text, *parts):
    """Every part is there, each after the one before it."""
    at = 0
    for part in parts:
        found = text.find(part, at)
        if found < 0:
            return False
        at = found + len(part)
    return True


print("PLACE_ADAPTIVE_COMPONENTS - an instance Revit refuses is taken back alone")
cs = code("place-adaptive-components")
# Since version 3 the groups that cannot be placed are left out first, so the
# loop that places runs over the numbers of the good ones.
loop = cs[cs.find("foreach (var at in good)"):cs.find("foreach (var pair in placedHere)")]
check(in_order(loop, "new SubTransaction(doc)", ".Start()", "CreateAdaptiveComponentInstance(",
               ".Position = group[i]", ".Commit()", "placedHere.Add(", "catch (Exception ex)", ".RollBack()",
               "ex.Message"),
      "made, its points set and committed as one step; a throw rolls that step back and gives the reason")
check(in_order(loop, "var number = at + 1;", "var group = groups[at];", '"group " + number'), "and the line says which group it was")

print("SELECT_BY_PARAMETER_VALUE - what it cannot match is refused, never thrown")
cs = code("select-by-parameter-value")
check(not re.search(r"\bthrow\b", cs), "no throw is left in it")
check(len(re.findall(r"^\s*refused = ", cs, re.M)) == 8, "each of the eight reasons is put in `refused`")
check("NOTHING was scanned" not in cs[cs.find("findings.Add(refused);"):],
      "and no other branch says that nothing was scanned with `refused` left empty")
check(in_order(cs, "if (refused.Length > 0)", "findings.Add(refused);", "else",
               "new FilteredElementCollector(doc).WhereElementIsNotElementType()"),
      "a refusal is said in findings and nothing is scanned after it")
check(in_order(cs, "if (includeLinks && refused.Length > 0)", "linkBlocked =", "else if (includeLinks)"),
      "no link is read either, and the answer does not say none was loaded")
check(re.search(r"- name: refused\n(?:\s*#.*\n)*\s*role: refusal\n\s*type: string",
                card("select-by-parameter-value", "fragment.yaml")) is not None,
      "`refused` is declared a refusal, so a reply prints it every time and a checklist reads it")
said = re.search(r"is not a way of matching.*?;", card("select-by-parameter-value", "impl", "any", "fragment.cs"),
                 re.S)
modes = ("contains", "equals", "exact", "is", "begins", "ends", "notcontains", "notequals",
         "gt", "gte", "lt", "lte", "between", "eq", "ne")
check(said is not None and all(re.search(r"\b%s\b" % m, said.group(0)) for m in modes),
      "an unknown mode is told every mode there is")

print("\nA settings card rolls a refused call back whole (row 5b-2530)")
for name, write in (("set-energy-settings", "p.Item4(p.Item2)"), ("set-mechanical-settings", "p.Item5(p.Item3)"),
                    ("set-structural-settings", "p.Item4(ss)"), ("set-reinforcement-settings", "p.Item4(rs)")):
    cs = code(name)
    check(in_order(cs, "new SubTransaction(doc)", "attempt.Start();", "foreach (var p in plans)", write,
                   "if (refused != null || written.Count == 0) attempt.RollBack();", "else attempt.Commit();"),
          "%s writes inside a step of its own, and rolls it back when Revit refuses one" % name)
    check("Enumerable.Reverse(written)" not in cs, "    and never writes an old value back over a new one")

print()
if failures:
    print("FAILED - %d check(s)" % len(failures))
    sys.exit(1)
print("PASSED - a refusal leaves nothing behind and is an answer, not a crash. Not run in Revit.")
