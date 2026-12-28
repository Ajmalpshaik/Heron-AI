#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Everyday tools say what they really did.

    python tests/test_everyday_tools_say_what_they_did.py

WHY IT EXISTS - rows 5b-2640 to 5b-2648, seen on Revit 2024 on 2026-12-28. A spacing
that fits exactly placed one too few; a shaft that cut was told as one that took
nothing; two ducts half a metre apart in height were told as meeting; an elbow was
taken as a pipe cap; two materials of one name were told as none.

WHAT IT CHECKS
  1. THE WORD, by the server's own rule read out of heron_server_core: a reply of the
     shape each card leaves is REFUSED, or is not, on the card's real contract.
  2. THE CODE, as text with the comments out: the line each repair turns on, and that
     it comes before the step that changes.
  3. THE COUNT ALONG A RUN, worked out here with the card's own sum.
  4. NOBODY IS STILL PROVEN on the proof of older code.

WHAT IT CANNOT DO
Run a card. tests/test_levels_and_copied_values_run.py runs three of them against a
stand-in. What Revit does with any of these is NEEDS REAL REVIT - Group UY.

A second folder of the same shape may be named, to see it fail on older code:
    python tests/test_everyday_tools_say_what_they_did.py <folder>
"""

import ast
import io
import math
import os
import re
import sys

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
BASE = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else ROOT
FRAGMENTS = os.path.join(BASE, "brain", "fragments")
sys.path.insert(0, os.path.join(ROOT, "brain"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))

import heron_fragment as HF                                       # noqa: E402

failures = []


def check(ok, what):
    print("  %-5s %s" % ("ok" if ok else "FAIL", what))
    if not ok:
        failures.append(what)


def the_rule():
    """`kept_nothing`, READ out of heron_server_core and not imported: that file
    needs the MCP SDK, which CI's sweep does not install."""
    path = os.path.join(ROOT, "mcp", "server", "heron_server_core.py")
    with io.open(path, encoding="utf-8") as handle:
        tree = ast.parse(handle.read())
    wanted = ("NOTHING_CHANGED", "REFUSED", "kept_nothing", "_by_its_results",
              "_refused_beside_its_state", "_own_no")
    body = [node for node in tree.body
            if getattr(node, "name", None) in wanted
            or (isinstance(node, ast.Assign)
                and any(getattr(one, "id", None) in wanted for one in node.targets))]
    names = {"os": os, "sys": sys}
    exec(compile(ast.Module(body=body, type_ignores=[]), path, "exec"), names)
    return names["kept_nothing"]


KEPT_NOTHING = the_rule()
UNSEEN = {"events": 0, "unreadable": 0, "witnessed": False, "total": 0}
WHY = "A reason in words."


def load(name):
    return HF.load(os.path.join(FRAGMENTS, name), root=BASE)


def tight(said):
    return re.sub(r"\s+", "", said)


def code(name):
    """The C# with neither comments nor white space."""
    with io.open(os.path.join(FRAGMENTS, name, "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
        text = handle.read()
    text = re.sub(r"(?m)^\s*//.*$", "", text)
    text = re.sub(r"(?m)\s//(?![^\n]*\").*$", "", text)
    return tight(text)


def in_order(text, *needles):
    """Every needle is there, each after the one before it."""
    at = 0
    for needle in needles:
        found = text.find(tight(needle), at)
        if found < 0:
            return False
        at = found + len(tight(needle))
    return True


def nothing_of(kind):
    kind = str(kind or "").strip().lower()
    if kind.startswith(("ilist", "icollection", "list")):
        return "0 item(s)"
    if kind.startswith("idictionary"):
        return "0 entry(ies)"
    if kind in ("int", "long", "double"):
        return "0"
    return "false" if kind == "bool" else "" if kind == "string" else "(null)"


def word(name, **over):
    """What the server calls a reply in which nothing came of the call, `over` on
    top - and only an output the card declares is taken from `over`."""
    provides = load(name).provides()
    values = {out["name"]: nothing_of(out.get("type"))
              for out in provides if isinstance(out, dict) and out.get("name")}
    values.update((key, said) for key, said in over.items() if key in values)
    return KEPT_NOTHING({"changes": UNSEEN, "provides": values}, provides) or "KEPT"


def version_is(name, least):
    card = load(name)
    check(int(card.data.get("version") or 0) >= least, "%s is version %d or later" % (name, least))
    check(card.status != "PROVEN" or not card.proof_is_stale(), "%s is not PROVEN on the proof of older code" % name)


def along_a_run():
    print("1. Pieces along a run (rows 5b-2640, 5b-2641)")
    text = code("distribute-along-run")
    check(in_order(text, "const double HairMm = 0.01;", "Math.Floor((usableMm + HairMm) / spacingMm)",
                   "leftoverMm = usableMm - intervals * spacingMm;", "if (leftoverMm < HairMm) leftoverMm = 0.0;"),
          "the count allows a hair, and a hair is no leftover")

    def count(usable, spacing):
        """The card's own sum, on a length as Revit keeps it: feet, and back."""
        usable = usable / 304.8 * 304.8 - 1e-9
        gaps = int(math.floor((usable + 0.01) / spacing))
        left = usable - gaps * spacing
        return gaps + 1, 0.0 if left < 0.01 else round(left, 1)

    check(count(6000, 1500) == (5, 0.0) and count(7300, 2000) == (4, 1300.0) and count(5999, 1500) == (4, 1499.0),
          "6000 at 1500 is five with nothing over; 7300 at 2000 is four with 1300 over")
    check(in_order(text, "making.Start();", "NewFamilyInstance(", "INSTANCE_ELEVATION_PARAM", "height.Set(",
                   "standsAt(i)", "if (stands[i].DistanceTo(stands[j])", "else if (onOneSpot > 0) { refused =",
                   "making.Commit();", "placed.Add(instance.Id)"),
          "the height is written, read back, and several on one spot is refused before anything is kept")
    check(in_order(text, "catch (Exception ex) { placed.Clear();", "!making.HasEnded()) making.RollBack();"),
          "a failure half way really takes the pieces back")
    check(word("distribute-along-run", refused=WHY) == "REFUSED", "nothing placed, with a reason, reads REFUSED")
    check(in_order(text, "instance.Location as LocationPoint", "at == null ? bodyOf(instance) : at.Point"),
          "where one stands is its location point, and its transform only where it has none")
    version_is("distribute-along-run", 3)


def a_shaft():
    print("2. A shaft says what it cut (row 5b-2642)")
    text = code("create-shaft-opening")
    check(tight("took nothing") not in text and in_order(text, "HOST_AREA_COMPUTED", "readUnchanged.Add(", "CUT NOT CONFIRMED"),
          "a slab that reads the same is a cut not confirmed, never one that took nothing")
    check(in_order(text, "cross", "on one line", "NewOpening("), "crossed corners are told as crossed, before the area is asked")
    check(in_order(text, "It looks like METRES, and a corner is in MILLIMETRES", "NewOpening("),
          "a shaft of a few millimetres is refused before it is made")
    check(in_order(text, "cutting.Start();", "making.Start();", "SetFailuresPreprocessor(editScopeFailures)", "NewOpening(",
                   "making.Commit()", "after[id] = measured(doc.GetElement(id))", "cutting.Assimilate()", "cutting.RollBack()"),
          "the slabs are read after the commit, inside a group that can still take it back")
    needs = [need.get("name") for need in load("create-shaft-opening").needs()]
    check("editScopeFailures" in needs, "so the card says that it opens its own transaction")
    check(in_order(text, "is under the shaft, not in it: its top is on the base level", "reached.Add(element.Id)"),
          "a slab whose top is on the base level is under the shaft, and not in its reach")
    version_is("create-shaft-opening", 3)


def a_corner():
    print("3. Two runs at two heights do not meet (row 5b-2643)")
    text = code("trim-extend-elements")
    check(in_order(text, "elements[0] is MEPCurve && elements[1] is MEPCurve", "if (apart && bothRuns) { refused =",
                   "locationA.Curve ="), "refused before either one is moved")
    check(in_order(text, "THEY DO NOT TOUCH"), "and for walls and lines the gap is said")
    check("infeet" not in text.lower(), "the corner is said in millimetres")
    check(word("trim-extend-elements", refused=WHY) == "REFUSED", "such a reply reads REFUSED")
    version_is("trim-extend-elements", 2)


def a_taken_name():
    print("4. A view name already used (row 5b-2644)")
    for name, make, kind, least in (
            ("create-callout", "ViewSection.CreateCallout(", "each.ViewType == parentView.ViewType && each.Name == name", 2),
            ("create-plan-view", "ViewPlan.Create(", "each.ViewType == sameKind && each.Name == name", 4)):
        text = code(name)
        check(in_order(text, kind, "holder.ViewType, holder.Id", make), "%s: refused naming that view, before one is made" % name)
        check(in_order(text, "making.Start();", make, "view.Name = name;", "making.Commit();", "created = view.Id;",
                       "catch (Exception ex)", "making.RollBack();"),
              "%s: anything else Revit will not take puts the view back" % name)
        check(word(name, refused=WHY) == "REFUSED", "%s: such a reply reads REFUSED" % name)
        version_is(name, least)
    check(in_order(code("create-callout"), "DotProduct(parentView.UpDirection)", "12 metres is 12000", "CreateCallout("),
          "create-callout: corners in metres are refused, measured in the view's own directions")


def two_of_one_name():
    print("5. Two materials of one name (row 5b-2645)")
    for name, least in (("set-element-material", 3), ("set-compound-layer-width", 4), ("set-object-style", 2)):
        text = code(name)
        check("andnoneexactly" not in text and tight("are named exactly") in text and "MaterialClass" in text,
              "%s: they are told as two of one name, with what tells them apart" % name)
        check(re.search(r"\.Id\.ToString\(\)==(asked|materialAsked|materialText)", text) is not None,
              "%s: and the id of one is an answer" % name)
        version_is(name, least)
    text = code("select-by-material")
    check(in_order(text, "targets.Add(candidate);", "targets.Any(each => each.Id == id)", "linkTargets.Add(candidate);"),
          "select-by-material: every material of the name is looked for, in links too")
    check(in_order(text, "if (targets.Count == 0)", "each.Id.ToString() == wanted", "wanted = targets[0].Name", "No material is called"),
          "select-by-material: the id of one is an answer when no name is, and its name is looked for in the links (row 5b-2906)")
    check(in_order(text, 'refused = "No material was named', "refused = string.Format(", "if (refused.Length > 0) findings.Add(refused);",
                   'if (namedInLinks > 0) refused = "";') and "from.Take(20)" in text,
          "select-by-material: a name that is nowhere is refused, with at most 20 names; one a link holds is not")
    version_is("select-by-material", 7)


def a_cap():
    print("6. The cap asked for is the cap placed (row 5b-2646)")
    text = code("cap-open-pipe-ends")
    check(in_order(text, "OST_PipeFitting", "(int)PartType.Cap", "is not a pipe cap", "PlaceCapOnOpenEnds("),
          "a type that is not a pipe cap is refused before anything")
    check(in_order(text, "PlaceCapOnOpenEnds(doc, pipe.Id, ElementId.InvalidElementId)", "ChangeTypeId(capAsked.Id)",
                   "cap.GetTypeId() != capAsked.Id", "making.Commit();", "capsPlaced[cap.Id] ="),
          "Revit's cap is changed to the one asked for and read back before it is kept")
    check(in_order(text, "openOnRevitsOwn = why == null ? openEndsOf(pipe) : null;", "ChangeTypeId(capAsked.Id)",
                   "openAfter.Any(end => !openOnRevitsOwn.Contains(end))", "making.RollBack();", "making.Commit();"),
          "a cap that comes off when it is changed is taken back, never left loose")
    given = [need for need in load("cap-open-pipe-ends").needs() if need.get("name") == "capTypeId"][0]
    check(given.get("optional") is True and str(given.get("absent")) == "none", "the cap can be left out")
    check(word("cap-open-pipe-ends", refused=WHY) == "REFUSED", "such a reply reads REFUSED")
    version_is("cap-open-pipe-ends", 2)


def a_check_only():
    print("8. A check that wrote nothing (row 5b-2655)")
    name = "set-compound-layer-width"
    read = {"wasMm": "200", "wasLayer": WHY, "buildUp": WHY}
    check(word(name, differences=WHY, **read) == "NOTHING CHANGED", "a check that found a difference reads NOTHING CHANGED")
    check(word(name, matches="true", **read) == "NOTHING CHANGED", "so does one that matched, and a plain read")
    check(word(name, refused=WHY, wasMm="200", wasLayer=WHY) == "REFUSED", "a change Revit refused reads REFUSED")
    check(word(name, applied="true", layersChanged="1", **read) == "KEPT", "a real change reads KEPT")
    check(in_order(code(name), "if (stuck.Count == 0)", "layersChanged = 1;"), "and it is counted once it is read back")
    version_is(name, 5)


def levels_and_values():
    print("7. Levels, and copied values (rows 5b-2647, 5b-2648)")
    check(word("copy-parameter-value", refused=WHY, typeMismatch="true", notCopied="1 item(s) [1]") == "REFUSED",
          "copy-parameter-value: two kinds that do not match read REFUSED")
    check(word("copy-parameter-value", sourceEmpty="2 item(s) [1, 2]") == "NOTHING CHANGED",
          "copy-parameter-value: an empty source reads NOTHING CHANGED")
    check(word("create-levels", refused=WHY, skipped="2 item(s) [%s]" % WHY, noViewsMade="true") == "REFUSED",
          "create-levels: every level skipped reads REFUSED")
    version_is("copy-parameter-value", 3)
    version_is("create-levels", 4)


along_a_run()
a_shaft()
a_corner()
a_taken_name()
two_of_one_name()
a_cap()
levels_and_values()
a_check_only()

print()
if failures:
    print("%d check(s) FAILED:" % len(failures))
    for failure in failures:
        print("  - " + failure)
    sys.exit(1)
print("All checks passed.")
