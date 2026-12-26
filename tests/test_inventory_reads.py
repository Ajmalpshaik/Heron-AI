#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   4
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Who owns what, which families are there and what is spare are counted right.

    python tests/test_inventory_reads.py

FRAGMENT-ISSUES row 5b-2344. Three answers of the add-in could mislead:

  worksets  ownership was read from the FIRST 250 elements, the oldest ones,
            so "nobody else owns anything" was said of a model whose newest
            work was all checked out;
  families  two families of one name in two categories were one row, and a
            type another type names - a stair's run, a duct type's elbow -
            was counted as used by nothing;
  phases    told the modeller that its code had never run in Revit, long
            after it had.

THE RULES ARE RUN, THE WIRING IS READ. HeronReadRules.cs names no Autodesk
type, so tests/Heron.Picture.TestHost builds it from source and runs it. That
RevitWorksets and RevitFamilies ask it, and keep every name the server reads,
is read as text: they call the Revit API and cannot run here. Whether Revit
then answers right is a PC's to say.

Exit 3 when there is no .NET and the wiring passed. That is NOT a pass.
"""

import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import test_failure_note as NOTE                                # noqa: E402
import test_picture_fit as HOST                                 # noqa: E402

ADDIN = os.path.join(ROOT, "revit", "Heron.Revit.Addin")
SERVER = os.path.join(ROOT, "mcp", "server", "heron_inventory.py")
check = HOST.check


def source(name):
    return NOTE.read(os.path.join(ADDIN, name)) or ""


def read_by_server(tool):
    """The field names one tool of the server reads off a reply."""
    body = re.search(r"def %s\(.*?(?=\n@server\.tool|\ndef |\Z)" % tool, NOTE.read(SERVER) or "", re.S)
    return set(re.findall(r'(?:reply|one|row|owner|workset)(?:\.get\(|\[)"(\w+)"',
                          body.group(0) if body else ""))


def wiring():
    print("\n1. ownership is read all over the model, and the answer says how much of it")
    raw = source("RevitWorksets.cs")
    code = NOTE.code_only(raw)
    check(re.search(r"HeronReadRules\.Evenly\(placedIds\.Count,\s*OwnershipSample\)", code)
          is not None and "sampleIds.Count < OwnershipSample" not in code,
          "the places asked are spread over every element, not the first ones")
    check(re.search(r'Json\.Num\("ownershipSampled",\s*sampled\.Length\)', raw) is not None,
          "and the number given is the number asked")
    check("this does not say nobody has" in raw and "theirs == 0 && sampled < placed" in code,
          "nobody in the sample is said as that, never as nobody")

    print("\n2. a family is its category and its name, and a type another type names is not spare")
    raw = source("RevitFamilies.cs")
    code = NOTE.code_only(raw)
    check("HeronReadRules.FamilyKey(category, familyName)" in code
          and "families.TryGetValue(familyKey," in code and "families[familyKey] =" in code,
          "a row is one category's family")
    check("HeronReadRules.Unused(placed, named.Contains(type.UniqueId))" in code,
          "a type is unused only when nothing is placed and no type names it")
    named = NOTE.body_of(code, "static HashSet<string> NamedByOtherTypes(")
    check("type.Parameters" in named and "RoutingPreferenceManager" in named
          and "MEPPartId" in named,
          "a type is named in another's parameters or in its routing")
    check(named.count("catch (Autodesk.Revit.Exceptions.ApplicationException)") == 3,
          "and one Revit will not read costs that one, never the answer")

    print("\n3. nothing the server reads is gone")
    for tool, name in (("revit_worksets", "RevitWorksets.cs"),
                       ("revit_families", "RevitFamilies.cs"),
                       ("revit_groups", "RevitGroups.cs"),
                       ("revit_phases", "RevitPhases.cs")):
        wanted = read_by_server(tool)
        sent = set(re.findall(r'Json\.\w+\("(\w+)"', source(name)))
        # What every reply carries, written by the bridge and not by the file.
        lost = sorted(wanted - sent - {"ok", "error", "message", "code"})
        check(len(wanted) > 3 and not lost, "%s: all %d fields are still sent %s"
              % (tool, len(wanted), lost or ""))

    print("\n4. no answer says the code never ran in Revit")
    for name in ("RevitGroups.cs", "RevitWorksets.cs", "RevitFamilies.cs", "RevitPhases.cs"):
        raw = source(name)
        check(bool(raw) and "never run against Revit" not in raw
              and "= NEVER RUN =" not in raw,
              "%s says what has been run, and what has not" % name)


def main():
    wiring()
    host = HOST.rule()
    print()
    if HOST.FAILURES:
        print("FAILED  %d check(s)" % len(HOST.FAILURES))
        for line in HOST.FAILURES:
            print("  - %s" % line)
        return 1
    if host == HOST.COULD_NOT_RUN:
        print("COULD NOT RUN - the wiring passed and the rules were not run. Exit 3,")
        print("which is NOT a pass.")
        return HOST.COULD_NOT_RUN
    print("PASS    owners, families and types are counted over the whole model")
    return 0


if __name__ == "__main__":
    sys.exit(main())
