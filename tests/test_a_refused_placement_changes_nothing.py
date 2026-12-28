#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A placing tool that places nothing changes nothing, and two reports give their
units. Without Revit.

    python tests/test_a_refused_placement_changes_nothing.py

WHY THIS EXISTS
---------------
FRAGMENT-ISSUES rows 5b-2461, 5b-2480 and 5b-2482 to 5b-2486, measured on
Revit 2024 on 2026-12-27. A family type is only usable once it is activated, and
activating it is a change. Several cards did it before the checks that can turn
the request away, so a call that placed nothing still said it had changed the
project. One left a sheet of mesh in the slab it had just refused; one laid a
second floor on the first; two reports gave Revit's own numbers with no unit.

WHAT IT CHECKS - as text, comments and white space removed: that the check that
can refuse comes before the step that changes. The unit factors are worked out
again here from the length of a foot.

WHAT IT CANNOT DO: say what Revit does. Those runs are in each card's
tests/cases.yaml, and every card named here is DRAFT until they are made.
"""

import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FRAGMENTS = os.path.join(ROOT, "brain", "fragments")
FAILED = []


def check(ok, said):
    print("  %-5s %s" % ("ok" if ok else "FAIL", said))
    if not ok:
        FAILED.append(said)


def code(slug):
    """The C# with neither comments nor white space."""
    with io.open(os.path.join(FRAGMENTS, slug, "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
        text = handle.read()
    text = re.sub(r"(?m)^\s*//.*$", "", text)
    text = re.sub(r"(?m)\s//(?![^\n]*\").*$", "", text)
    return re.sub(r"\s+", "", text)


def in_order(text, *needles):
    """Every needle is there, each after the one before it."""
    at = 0
    for needle in needles:
        found = text.find(needle, at)
        if found < 0:
            return False
        at = found + len(needle)
    return True


def number(text, name):
    """The constant `name`, worked out, or None where the card has none."""
    found = re.search(r"constdouble%s=([0-9./]+);" % name, text)
    if not found:
        return None
    top, _, under = found.group(1).partition("/")
    return float(top) / float(under or 1)


print("the type is activated after the last check that can leave the request alone (5b-2486)")
# card, the last refusal it can make itself, the placing call
for slug, last_check, places in [
        ("place-flow-arrows", "tooVertical.Add(", "NewFamilyInstance(point,arrow,"),
        ("place-span-direction-symbols", None, None),
        ("place-reinforcement-symbols", "if(box==null)", "varhead=(box.Min+box.Max)/2.0;varsymbol="),
        ("place-hosted-family", "NewFamilyInstance(onLine,symbol,", "NewFamilyInstance(spot,symbol,")]:
    text = code(slug)
    if slug == "place-span-direction-symbols":
        check(in_order(text, "notStructural.Add(", "otherLevel.Add(", "symbol.Activate();", "SpanDirectionSymbol.Create("),
              slug + ": after the floors that are left alone, before the symbol is made")
    elif slug == "place-hosted-family":
        ready = "if(!symbol.IsActive){symbol.Activate();doc.Regenerate();}try{made=doc.Create."
        check(text.count("symbol.Activate();") == 2 and ready + last_check in text and ready + places in text,
              slug + ": right before each of its two placing calls, and nowhere else")
    elif slug == "place-reinforcement-symbols":
        check(in_order(text, last_check, places, "symbol.Activate();") and text.count("symbol.Activate();") == 1,
              slug + ": after a host with no extent is left alone")
    else:
        check(text.count("arrow.Activate();") == 1 and in_order(text, last_check, "arrow.Activate();", places),
              slug + ": after the runs that take no arrow, before the arrow")
check("straightrun(s)havenoflowdirection" in code("place-flow-arrows"), "place-flow-arrows: a run with no flow direction is said in words")

print("place-flow-arrows, one end that knows (5b-2487)")
text = code("place-flow-arrows")
check("if(waysIn+waysOut==1)" in text
      and in_order(text, "if(waysIn==1)to=ends[1-knownEnd];", "elsefrom=ends[1-knownEnd];", "NewFamilyInstance("),
      "one end that says In or Out gives the way to the other end")
check("ends.Count==2&&flowing>1e-9&&branchesSay&&enough" in text,
      "only where it carries a flow, and the branches between agree")
check(in_order(text, "if(isEnd){endFlows[endFlows.Count-1]=amount;", "elseif(goesIn)branchesIn+=amount;"),
      "a branch off the side never gives the way")
check(in_order(text, "if(waysIn>1||waysOut>1){endsDisagree++;noDirection.Add(element.Id);continue;}", "arrow.Activate();")
      and "bothendssayingIn,orbothsayingOut" in text, "both ends the same: no arrow, and said as its own reason")

print("place-flow-arrows, never doubled (5b-2489)")
check(in_order(text, "there.OwnerViewId!=view.Id", "there.Symbol.Id!=arrow.Id", "standing.Add(at);", "foreach(varelementinelements)"),
      "the arrows of this type the view holds are read before any is placed")
check(in_order(text, "if(first>=0){", "alreadyThere++;continue;}", "arrow.Activate();", "NewFamilyInstance(point,arrow,"),
      "one already at the point is left before anything is changed")
check(in_order(text, "if(facing.Count>0){blocked.Add(", "continue;}", "arrow.Activate();", "pointsAgainst.Add(standingIds[k]);")
      and "arealreadythere" in text, "one that points against the flow is named, never covered")
look = text[text.find("for(intk=0;k<standing.Count;k++)"):text.find("if(first>=0)")]
check("if(agrees<0)facing.Add(k);" in look and "break;" not in look,
      "every arrow at the point is looked at, so a right one never hides a turned one")
check("doubled.Add(standingIds[k])" in look, "the repeats are named")

print("place-flow-arrows, only what the view shows (5b-2490)")
check(in_order(text, "newFilteredElementCollector(doc,view.Id)", "foreach(varelementinelements)",
               "if(!listed.Contains(element.Id)){notShown.Add(element.Id);continue;}", "arrow.Activate();"),
      "a run the view does not show is left out before anything is changed")
check(in_order(text, "if(shown==0&&notShown.Count>0)refused=", "elseif(notShown.Count>0)findings.Add(notShown.Count+"),
      "none shown is refused; some not shown is one counted finding")
check(in_order(text, "placed++;", "right.Add(standing.Count);", "standing.Add(point);", "standingWays.Add(flat);",
               "standingIds.Add(instance.Id);"), "an arrow just placed counts as standing for the next run")
check("varcrowded=newHashSet<int>();" in text and "if(here>1)crowded.Add(lowest);" in look
      and "crowded.Count+" in text and "place(s)inthisviewholdmorethanonearrow" in text,
      "a place with more than one arrow is counted once, however many runs pass it")
check("if(!right.Contains(k))pointsAgainst.Add(standingIds[k]);" in text,
      "an arrow right for one run is not called wrong for the run over it that goes the other way")
check("!asked.Add(element.Id)" in text, "a run given twice is taken once")
text = code("place-accessory-on-run")
ready = "if(!accessorySymbol.IsActive){accessorySymbol.Activate();doc.Regenerate();}"
check(text.count("accessorySymbol.Activate();") == 2
      and ready + "varsample=doc.Create.NewFamilyInstance(" in text
      and in_order(text, "BreakCurve(", ready + "FamilyInstanceaccessory=null;"),
      "place-accessory-on-run: inside the trial that is taken back, and inside the step that places it")

print("place-adaptive-components (5b-2484)")
text = code("place-adaptive-components")
check(in_order(text, "good.Add(i);", "all.Start();", "familyType.Activate();"),
      "no group is good, nothing is activated")
check("if(good.Count>0&&placedHere.Count==0)all.RollBack();" in text, "no component placed, everything is taken back")
check("together.Count==count*(count-1)/2" in text, "a group in one place is refused by name")

print("place-line-based-family (5b-2483)")
text = code("place-line-based-family")
check(in_order(text, "elseif(!framing&&!alongLine&&!inView)refused=", "all.Start();", "symbol.Activate();"),
      "a family that is not placed along a line is refused before anything is changed")
check("if(placed.Count==0)all.RollBack();elseall.Commit();" in text, "nothing placed, everything is taken back")
check("NewFamilyInstance(curve,symbol,level,StructuralType.NonStructural)" in text, "a family that is not structural is placed as one")

print("place-fabric-sheet (5b-2482)")
text = code("place-fabric-sheet")
check(in_order(text, "varstep=newSubTransaction(doc);step.Start();", "FabricSheet.Create(",
               "if(failure!=null||twin.Length>0)step.RollBack();elsestep.Commit();"),
      "a sheet refused after it was made is taken back")
check("if(regenerating)thrownew" in text, "a model Revit cannot work out again stops the call")
check("doc.Regenerate();" in text.partition("made=FabricSheet.Create(")[2].partition("made.PlaceInHost(")[0],
      "the model is worked out again before the new sheet is placed - a host that never held one refuses it otherwise")

print("create-from-room-boundaries (5b-2461)")
text = code("create-from-room-boundaries")
check(in_order(text, "if(!evenIfThere)", "alreadyThere[room.Id]=standing.Id;", "continue;"),
      "a room that holds one of the type at that height is left, with its id")

print("report-duct-weight (5b-2485)")
text = code("report-duct-weight")
check("weights[element.Id]=Math.Round(kilos,3);" in text and "totalKg" in text and "kginall" in text,
      "kilograms, rounded, with a total")

print("report-mep-pressure-drop (5b-2480, 5b-2432)")
text = code("report-mep-pressure-drop")
foot = 0.3048
for name, right, unit in [("PaPerRevitPressure", 1 / foot, "Pa from kg/(ft.s2)"),
                          ("PaPerMetrePerRevitFriction", 1 / foot ** 2, "Pa/m from kg/(ft2.s2)"),
                          ("LitresPerCubicFoot", foot ** 3 * 1000, "L/s from ft3/s"),
                          ("MetresPerFoot", foot, "m/s from ft/s")]:
    has = number(text, name)
    check(has is not None and abs(has - right) < 1e-6 * right, "%s: %s" % (unit, has))
check("NOSYSTEM'SNAMEHOLDS" in text, "a name no system has is said")
# Since version 6 the systems with no critical path are left out of the long lists, so
# each list is filtered first and then put in order: the lines of the answer, and the
# totals. tests/test_phases_and_losses_run.py runs the C# and reads the order itself.
check("losses.Where(l=>l.Item4==null).OrderByDescending(l=>l.Item1))findings.AddRange" in text,
      "the highest total comes first in the answer")
check("noPath.Count<=NoPathOneByOne).OrderByDescending(l=>l.Item1).Select(l=>l.Item2)" in text,
      "the highest total comes first in criticalPathTotals")

print("report-view-filters (issue #2195)")
text = code("report-view-filters")
check(in_order(text, "if(everyView&&brief)return", "Environment.TickCount-countingSince)<CountingMs"),
      "every view in brief is not counted, and counting stops by the clock")

print()
if FAILED:
    print("%d CHECK(S) FAILED" % len(FAILED))
    sys.exit(1)
print("all checks pass")
