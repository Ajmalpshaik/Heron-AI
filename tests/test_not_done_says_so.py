#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
What a tool did not do is told as not done, and with its real reason.

    python tests/test_not_done_says_so.py

WHY IT EXISTS - rows 5b-2570 to 5b-2573, 5b-2576, 5b-2577 and 5b-2544, most seen on Revit 2024
on 2026-12-28. Cropping was turned on in a drafting view, which has none; a floor
asked for with half a point read NOTHING CHANGED; a tag was refused a phase with
no reason.

WHAT IT CHECKS
  1. THE WORD, by the server's own rule read out of heron_server_core: a reply of
     the shape each card leaves is REFUSED, on the card's real contract.
  2. THE CODE, as text with the comments out: the line each repair turns on, and
     that it comes before the step that changes.
  3. NOBODY IS STILL PROVEN on the proof of older code.

WHAT IT CANNOT DO
Run a card. What Revit does with any of these is NEEDS REAL REVIT - Group UU.

A second folder of the same shape may be named, to see it fail on older code:
    python tests/test_not_done_says_so.py <folder>
"""

import ast
import io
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


def load(name):
    return HF.load(os.path.join(FRAGMENTS, name), root=BASE)


def code(name):
    """The C# with neither comments nor white space."""
    with io.open(os.path.join(FRAGMENTS, name, "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
        text = handle.read()
    text = re.sub(r"(?m)^\s*//.*$", "", text)
    text = re.sub(r"(?m)\s//(?![^\n]*\").*$", "", text)
    return re.sub(r"\s+", "", text)


def tight(said):
    return re.sub(r"\s+", "", said)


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


def reply(name, **over):
    """What a card leaves when nothing came of the call, `over` on top - and only
    an output the card declares is taken from `over`, as the server does."""
    values = {out["name"]: nothing_of(out.get("type"))
              for out in load(name).provides() if isinstance(out, dict) and out.get("name")}
    values.update((key, said) for key, said in over.items() if key in values)
    return {"changes": UNSEEN, "provides": values}


def word(name, **over):
    return KEPT_NOTHING(reply(name, **over), load(name).provides()) or "KEPT"


def version_is(name, least):
    card = load(name)
    check(int(card.data.get("version") or 0) >= least, "%s is version %d or later" % (name, least))
    check(card.status != "PROVEN" or not card.proof_is_stale(), "%s is not PROVEN on the proof of older code" % name)


def no_crop_of_its_own():
    print("1. A view with no crop of its own is refused (row 5b-2570)")
    kinds = "view.ViewType == ViewType.DraftingView || view.ViewType == ViewType.Legend"
    absent = ("view.get_Parameter(BuiltInParameter.VIEWER_CROP_REGION) == null",
              "&& view.get_Parameter(BuiltInParameter.VIEWER_CROP_REGION_VISIBLE) == null",
              "&& view.get_Parameter(BuiltInParameter.VIEWER_ANNOTATION_CROP_ACTIVE) == null")
    text = code("set-crop-box-settings")
    check(in_order(text, kinds, *(absent + ("if (noCropOfItsOwn) { refused.Add(", "continue; }",
                                            "view.CropBoxActive =", "view.CropBoxVisible ="))),
          "set-crop-box-settings: before the first flag is set, and the other views still done")
    check(word("set-crop-box-settings", refused="1 item(s) ['Detail 1' (DraftingView) ...]") == "REFUSED",
          "set-crop-box-settings: a drafting view alone reads REFUSED")
    text = code("set-view-crop")
    check(in_order(text, kinds, *(absent + ("|| !view.CanBePrinted || noCropOfItsOwn) { viewRefused = true;",
                                            "else if (shapeAsked)", "view.CropBoxActive = true;",
                                            "view.CropBox = region;"))),
          "set-view-crop: before either road, the shape and the rectangle")
    check(word("set-view-crop", viewRefused="true", refused="1 item(s) ['Detail 1' (DraftingView) ...]") == "REFUSED",
          "set-view-crop: a drafting view reads REFUSED")
    version_is("set-crop-box-settings", 3)
    version_is("set-view-crop", 5)


def a_no_reads_refused():
    """Row 5b-2571. The reason was made and no output the server reads held it."""
    print("2. A call that did nothing, with a reason, reads REFUSED (row 5b-2571)")
    why = "A reason in words."
    # (card, its outputs as such a call leaves them, version, what fills the text)
    for name, left, least, filled in (
            ("create-floor", dict(problem=why, findings="1 item(s) [%s]" % why), 7,
             "problem = created == ElementId.InvalidElementId ? string.Join"),
            ("add-datum-leaders", dict(refusal=why, report=why, findings="1 item(s) [%s]" % why), 3,
             "if (refusal == null && added == 0 && alreadyHad == 0 && tried.Count == 0 && lines.Count > 0) refusal ="),
            ("offset-part-faces", dict(refusal=why, report=why, findings="1 item(s) [%s]" % why), 3,
             "if (refusal == null && offsetCount == 0 && notKept == 0 && lines.Count > 0) refusal ="),
            ("create-pipe-segment", dict(problem=why, alreadyThere="Copper", findings="1 item(s) [%s]" % why), 3,
             "if (createdId == null && problem.Length == 0) problem ="),
            ("set-routing-preference", dict(problem=why, typesTouched="1", findings="1 item(s) [%s]" % why), 5,
             "if (rulesChanged == 0 && alreadyCorrect.Count == 0) {"),
            ("place-hosted-family", dict(problem=why, noWall="1 item(s) [%s]" % why), 8,
             "if (placed.Count == 0 && alreadyThere.Count == 0) {"),
            ("remove-schedule-fields", dict(refused=why, notPresent="1 item(s) [Widht]"), 3,
             "if (refused == null && removed == 0 && hidden == 0 && notPresent.Count + refusedInUse.Count > 0) { refused ="),
            ("set-schedule-filters", dict(refused="1 item(s) [%s]" % why, notPresent="1 item(s) [%s]" % why), 4,
             "if (filtered == 0 && refused.Count == 0 && afterLines.Count == 0 && !rulesLost) { refused.AddRange(notPresent);"),
            ("disallow-join", dict(refused="1 item(s) [12]", unsupported="1 item(s) [12]", refusedWhy=why), 5,
             "if (changed == 0 && refused.Count == 0) refused.AddRange(unsupported);")):
        check(word(name, **left) == "REFUSED", "%s: such a reply reads %s" % (name, word(name, **left)))
        check(tight(filled) in code(name), "%s: the reason is filled where nothing was done" % name)
        version_is(name, least)


def no_phase_of_its_own():
    print("3. A kind with no phase of its own is told as that (row 5b-2572)")
    text = code("set-element-phase")
    check(in_order(text, "if (!element.HasPhases())", "this kind has no phase of its own", "continue;",
                   "if (parameter.IsReadOnly)", "parameter.Set(phaseId)"),
          "set-element-phase: asked of the element before anything is written")
    check(tight('kind + ": Revit would not take the phase and gave no reason"') in text,
          "set-element-phase: and what Revit still turns away with no reason is named by its category")
    version_is("set-element-phase", 3)


def a_space_by_the_id_revit_shows():
    print("4. A Space is found by the id Revit shows (row 5b-2573)")
    text = code("report-sprinkler-layout-spaces")
    check(in_order(text, "asked.Split(';', ',')", "if (!key.All(char.IsDigit)) found = doc.GetElement(key);",
                   "long.TryParse(key,", "int.TryParse(key,", "found = doc.GetElement(new ElementId(number));"),
          "report-sprinkler-layout-spaces: digits are an element id, on every release, and a UniqueId reads as before")
    check(in_order(text, "if (found == null)", "No Space or Room in this model has the id",
                   "else if (!(found is Space || found is Room))", "is not a Space or a Room", "else takeRoom(found);"),
          "report-sprinkler-layout-spaces: an element of another kind is said to be there, and what it is")
    version_is("report-sprinkler-layout-spaces", 3)


def what_the_view_does_not_show():
    print("5. What the view does not show takes no mark (row 5b-2544)")
    shown = "new FilteredElementCollector(doc, view.Id).WhereElementIsNotElementType().ToElementIds()"
    # (card, version, what the view is asked, where one is left, the first line that makes a mark)
    for name, least, asked, left, made in (
            ("tag-material-or-multi-category", 2, shown,
             "if (!isShown(element)) { notShown.Add(element.Id); continue; }", "IndependentTag.Create("),
            ("add-spot-elevations", 2, shown,
             "if (!isShown(element)) { notShown.Add(element.Id); continue; }", "NewSpotElevation("),
            ("add-spot-coordinates", 2, shown, "if (!isShown(element)) { notShown.Add(element.Id);",
             "if (!isShown(host)) { notShown.Add(host.Id);"),
            ("place-stair-tread-numbers", 2, shown.replace("view.Id", "target.Id"),
             "if (!multistorey && !inView.Contains(run.Id) && (stair == null || !inView.Contains(stair.Id)))"
             " { notShown.Add(run.Id);", "NumberSystem.Create("),
            ("place-span-direction-symbols", 3, shown,
             "if (!inView.Contains(floor.Id)) { notShown.Add(floor.Id);", "SpanDirectionSymbol.Create("),
            ("tag-areas", 2, "new FilteredElementCollector(doc, view.Id).OfCategory(BuiltInCategory.OST_Areas)",
             "if (area.IsHidden(view) || (areasInView.Count > 0 && !areasInView.Contains(area.Id)))"
             " { notShown.Add(area.Id); continue; }", "NewAreaTag(")):
        text = code(name)
        check(in_order(text, asked, left, made), "%s: the view is asked once, and one it does not show is left" % name)
        check("notShown" in [out.get("name") for out in load(name).provides()], "%s: it is held in notShown" % name)
        listed = "refused" in reply(name)["provides"] and str(reply(name)["provides"].get("refused")).startswith("0 item")
        why = "None of the 2 element(s) given is shown."
        check(tight("refused.Add(string.Format(\"None of the" if listed else "refused = \"None of the") in text
              or tight("refused = string.Format(\"None of the") in text,
              "%s: none shown is refused in the tool's own words" % name)
        check(word(name, refused="1 item(s) [%s]" % why if listed else why, notShown="2 item(s) [1, 2]") == "REFUSED",
              "%s: such a reply reads REFUSED" % name)
        version_is(name, least)
    check(in_order(code("add-spot-elevations"), "!element.Document.Equals(doc) || inView.Contains(element.Id)) return true;"),
          "add-spot-elevations: an element of another model is not judged by this view's ids")
    for name in ("tag-material-or-multi-category", "tag-areas"):
        check(in_order(code(name), "notShown.Add(", "tagSymbol.Activate()"),
              "%s: a refused call does not activate the tag type" % name)


def what_revit_makes_is_no_loss():
    print("6. Revit's own sketch dimensions are not told as lost (row 5b-2576)")
    text = code("edit-floor-boundary")
    check(in_order(text, "automatic = new ElementId(BuiltInCategory.OST_WeakDims);", "host.GetDependentElements(null)",
                   "if (one.Category.Id == automatic || one.Category.Name == \"Automatic Sketch Dimensions\") continue;",
                   "if (one is Dimension || one.OwnerViewId != ElementId.InvalidElementId) notes.Add(id);"),
          "edit-floor-boundary: they are left out before a real dimension or tag is noted")
    version_is("edit-floor-boundary", 3)


def a_hidden_column_is_no_change():
    print("7. A column that was hidden already is no change (row 5b-2577)")
    left = dict(alreadyHidden="1 item(s) ['Mark' on 'Doors']")
    check("alreadyHidden" in [out.get("name") for out in load("remove-schedule-fields").provides()],
          "remove-schedule-fields: it is held in alreadyHidden")
    check(word("remove-schedule-fields", **left) == "NOTHING CHANGED",
          "remove-schedule-fields: such a reply reads %s" % word("remove-schedule-fields", **left))
    version_is("remove-schedule-fields", 4)


no_crop_of_its_own()
a_no_reads_refused()
no_phase_of_its_own()
a_space_by_the_id_revit_shows()
what_the_view_does_not_show()
what_revit_makes_is_no_loss()
a_hidden_column_is_no_change()

print()
if failures:
    print("%d check(s) FAILED:" % len(failures))
    for failure in failures:
        print("  - " + failure)
    sys.exit(1)
print("All checks passed.")
