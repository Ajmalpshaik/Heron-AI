#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Three PROVEN cards widened on the owner's word in issue #919 keep what they
now promise - read in their contracts and their C#, with no Revit.

    python tests/test_widened_cards_919.py

WHY IT EXISTS - FRAGMENT-ISSUES ROWS 5b-1529, 5b-1532 AND 5b-1530
------------------------------------------------------------------
The owner accepted on 2026-12-03 (issue #919) the three widenings below. Each
was a promise a card's words or Revit's own API made and its code did not keep:

  * 5b-1529 - CREATE_FLOOR declared "make a structural floor on this level"
    and passed `false` for structural on the old route and called the
    four-argument Floor.Create, which has no flag, on the new one.
  * 5b-1532 - CREATE_PLAN_VIEW refused anything but a floor or ceiling plan;
    no fragment named the structural plan's view family.
  * 5b-1530 - SET_MEP_INSULATION refused every fitting, accessory and flex
    run, though RevitAPI.xml names a fitting or accessory as a host of both
    Create calls.

WHAT IT CHECKS - each goes red on the code before the change
  1. CREATE_FLOOR: an optional bool `structural` need, version 5 or later;
     the C# (comments removed) finds the seven-argument Floor.Create, passes
     `structural` to NewFloor where it passed `false`, reads
     FLOOR_PARAM_IS_STRUCTURAL back, and refuses structural for a non-floor
     type before anything is created.
  2. CREATE_PLAN_VIEW: version 2 or later; the C# names
     ViewFamily.StructuralPlan, asks "structur" before floor (a "structural
     plan" also says "plan"), and its refusals name a structural plan.
  3. SET_MEP_INSULATION: version 2 or later and a `findings` output; the C#
     names the four fitting and accessory categories and both flex classes,
     never casts a BuiltInCategory to a number, and an element that is
     neither side is still refused, with a finding.
  4. Each card whose C# moved is NOT PROVEN on the old proof: DRAFT with a
     `proof-held:`, or a proof whose fingerprint matches today's impl/.

WHAT IT CANNOT DO
Run any of them. That Revit ticks Structural, makes the structural plan and
insulates a fitting is NEEDS REAL REVIT - NEEDS-CHECKING Group RV.
"""

import io
import os
import re
import sys

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    sys.stderr.reconfigure(encoding="utf-8", errors="replace")

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))

try:
    import yaml                                                 # noqa: E402
except ImportError:
    print("COULD NOT RUN - PyYAML is not installed")
    sys.exit(3)

import heron_fragment as HF                                     # noqa: E402

FRAGMENTS = os.path.join(ROOT, "brain", "fragments")

failures = []


def check(ok, what):
    print(("  ok    " if ok else "  FAIL  ") + what)
    if not ok:
        failures.append(what)


def card(slug):
    with io.open(os.path.join(FRAGMENTS, slug, "fragment.yaml"), encoding="utf-8") as handle:
        return yaml.safe_load(handle)


def code(slug):
    """The C#, its // and /* */ comments removed - a comment that names a
    call is not the call. String literals are kept."""
    with io.open(os.path.join(FRAGMENTS, slug, "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
        text = handle.read()
    text = re.sub(r"/\*.*?\*/", "", text, flags=re.S)
    out = []
    for line in text.splitlines():
        # drop a // comment that is not inside a string literal
        quoted = False
        cut = len(line)
        for i, ch in enumerate(line):
            if ch == '"' and (i == 0 or line[i - 1] != "\\"):
                quoted = not quoted
            elif not quoted and line.startswith("//", i):
                cut = i
                break
        out.append(line[:cut])
    return "\n".join(out)


def need(data, name):
    for item in (data.get("contract") or {}).get("needs") or []:
        if item.get("name") == name:
            return item
    return None


def provide(data, name):
    for item in (data.get("contract") or {}).get("provides") or []:
        if item.get("name") == name:
            return item
    return None


def compact(text):
    return re.sub(r"\s+", "", text)


def not_proven_on_an_old_proof(slug):
    frag = HF.load(os.path.join(FRAGMENTS, slug))
    data = card(slug)
    if (data.get("heron-status") or "") != "PROVEN":
        return bool((data.get("proof-held") or "").strip())
    # Already PROVEN: the proof must be one whose fingerprint matches today's
    # impl/. can_promote(frag, "PROVEN") cannot say so - it answers "PROVEN is
    # not ahead of PROVEN" for every PROVEN card, so this check failed the first
    # card promoted onto its version 5 proof (create-floor, 2026-12-05).
    return bool(frag.proof) and not frag.proof_is_stale()


# --- 1. CREATE_FLOOR, row 5b-1529 ----------------------------------------------
print("CREATE_FLOOR - a structural floor (row 5b-1529)")
floor = card("create-floor")
floor_cs = compact(code("create-floor"))
structural = need(floor, "structural")
check(structural is not None and structural.get("type") == "bool" and structural.get("optional") is True,
      "an optional bool need named structural - absent binds false, version 4's floor")
check(int(floor.get("version") or 0) >= 5, "version 5 or later")
check("typeof(bool),typeof(Line),typeof(double)" in floor_cs,
      "the seven-argument Floor.Create (isStructural, slope arrow, slope) is looked up")
check("level.Id,true,null,0.0}" in floor_cs,
      "it is invoked with true, a null slope arrow (flat) and slope 0")
check("{arrayCurves,asFloor,level,structural}" in floor_cs
      and "{arrayCurves,asFloor,level,false}" not in floor_cs,
      "the pre-2022 NewFloor is handed `structural`, not `false`")
check("BuiltInParameter.FLOOR_PARAM_IS_STRUCTURAL" in floor_cs,
      "the Structural box is read back, never assumed")
refuse_at = floor_cs.find('structural&&kindWord!="floor"')
create_at = floor_cs.find("newStructural.Invoke")
check(0 <= refuse_at < create_at,
      "a ceiling or roof type asked for structural is refused before any creation call")
check(not_proven_on_an_old_proof("create-floor"),
      "not PROVEN on version 4's proof - DRAFT and held, or a proof that matches")

# --- 2. CREATE_PLAN_VIEW, row 5b-1532 ------------------------------------------
print("CREATE_PLAN_VIEW - a structural plan (row 5b-1532)")
plan = card("create-plan-view")
plan_cs = compact(code("create-plan-view"))
check(int(plan.get("version") or 0) >= 2, "version 2 or later")
check("ViewFamily.StructuralPlan" in plan_cs, "the structural plan's view family is named")
check('varwantStructural=kind.Contains("structur");' in plan_cs,
      "a kind saying 'structural' is recognised")
check("varwantFloor=!wantStructural&&" in plan_cs and "varwantCeiling=!wantStructural&&" in plan_cs,
      "structural is asked before floor and ceiling - 'structural plan' also says 'plan'")
check('"structuralplan"' in plan_cs and "orastructuralplan" in plan_cs,
      "the refusals name a structural plan - the missing type and the unknown kind")
check(not_proven_on_an_old_proof("create-plan-view"),
      "not PROVEN on version 1's proof - DRAFT and held, or a proof that matches")

# --- 3. SET_MEP_INSULATION, row 5b-1530 ----------------------------------------
print("SET_MEP_INSULATION - fittings, accessories and flex (row 5b-1530)")
insulation = card("set-mep-insulation")
insulation_cs = compact(code("set-mep-insulation"))
check(int(insulation.get("version") or 0) >= 2, "version 2 or later")
findings = provide(insulation, "findings")
check(findings is not None and findings.get("role") == "accounting",
      "a findings output, accounting - it describes the run (D-52)")
for category in ("OST_DuctFitting", "OST_DuctAccessory", "OST_PipeFitting", "OST_PipeAccessory"):
    check("BuiltInCategory." + category in insulation_cs, "the %s category is taken" % category)
check("elementisFlexDuct" in insulation_cs and "elementisFlexPipe" in insulation_cs,
      "a flex duct and a flex pipe are asked")
check(not re.search(r"\(int\)BuiltInCategory|\(long\)BuiltInCategory", insulation_cs),
      "no BuiltInCategory is cast to a number (2024's 64-bit ids)")
check("if(!isDuct&&!isPipe){refused.Add(element.Id);findings.Add(" in insulation_cs,
      "anything that is neither side is still refused by id, and now says why")
check(not_proven_on_an_old_proof("set-mep-insulation"),
      "not PROVEN on version 1's proof - DRAFT and held, or a proof that matches")

print("")
if failures:
    print("FAILED - %d check(s)" % len(failures))
    sys.exit(1)
print("All checks passed. None of this has run in Revit - NEEDS-CHECKING Group RV.")
sys.exit(0)
