#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Dimensions, tags in a stack, title blocks and three view tools say what they did.

    python tests/test_dimensions_and_title_blocks_say_so.py

WHY IT EXISTS - rows 5b-2700 to 5b-2707, all seen on Revit 2024 on 2026-12-28.
A dimension was drawn in a plan that does not show its walls; two walls such a
plan does not show were called runs without a centreline; four tags lay on each other and nothing
was said; a title block was deleted where Revit would have changed it; a section
was made and never named; a preset missed its silhouettes; display settings were
"copied" and nothing moved; one layer of bars was told under two names.

WHAT IT CHECKS
  1. THE WORD, by the server's own rule read out of heron_server_core: a reply of
     the shape each card leaves is REFUSED, or KEPT, on the card's real contract.
  2. THE CODE, as text with the comments out: the line each repair turns on, and
     that it comes before the step that changes.
  3. THE STACK'S ARITHMETIC, worked out here on boxes of made-up sizes.
  4. NOBODY IS STILL PROVEN on the proof of older code.

WHAT IT CANNOT DO
Run a card. What Revit does with any of these is NEEDS REAL REVIT - Group VB.

A second folder of the same shape may be named, to see it fail on older code:
    python tests/test_dimensions_and_title_blocks_say_so.py <folder>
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


def outputs(name):
    return [out.get("name") for out in load(name).provides() if isinstance(out, dict)]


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
    """The outcome word for a card's reply when nothing came of the call, `over`
    on top - and only an output the card declares is taken from `over`."""
    provides = load(name).provides()
    values = {out["name"]: nothing_of(out.get("type"))
              for out in provides if isinstance(out, dict) and out.get("name")}
    values.update((key, said) for key, said in over.items() if key in values)
    return KEPT_NOTHING({"changes": UNSEEN, "provides": values}, provides) or "KEPT"


def version_is(name, least):
    card = load(name)
    check(int(card.data.get("version") or 0) >= least, "%s is version %d or later" % (name, least))
    check(card.status != "PROVEN" or not card.proof_is_stale(), "%s is not PROVEN on the proof of older code" % name)


LISTED = "new FilteredElementCollector(doc, view.Id).WhereElementIsNotElementType()"
WHY = "Not shown in 'A plan': wall 1, wall 2 - on another floor, cut away or hidden."


def a_dimension_nobody_can_see():
    print("1. What the view does not show takes no dimension (row 5b-2700)")
    # (card, version, where one the view does not show is held, the first line that draws)
    for name, least, held, drawn in (
            ("create-linear-dimension", 6, "notShown.Add(lookedAt.Id); notShownSaid.Add(saidSo);", "NewDimension("),
            ("create-angular-dimension", 3, "notShown.Add(lookedAt.Id); notShownSaid.Add(saidSo);", "AngularDimension.Create("),
            ("create-radial-dimension", 3, "notShown.Add(arcId); problem =", "RadialDimension.Create("),
            ("create-arc-length-dimension", 2, "notShown.Add(target.Id); viewProblem =", "ArcLengthDimension.Create("),
            ("create-dimension", 6, "notShown.Add(lookedFor.Id); refused.Add(lookedFor.Id); return false;", "NewDimension("),
            ("dimension-element-faces", 3, "notShown.Add(element.Id); noFaces.Add(element.Id);", "NewDimension("),
            ("dimension-rooms", 3, "if (!notShown.Contains(askedWall.Id)) notShown.Add(askedWall.Id); return false;",
             "NewDimension(")):
        text = code(name)
        check(in_order(text, LISTED, held), "%s: the view is asked, and one it does not show is held" % name)
        check(in_order(text, held, drawn), "%s: before anything is drawn" % name)
        check("notShown" in outputs(name), "%s: it is held in notShown" % name)
        check(tight("NOT BE TOLD") in text, "%s: where the view cannot say, the answer says so" % name)
        version_is(name, least)
    for name in ("create-linear-dimension", "create-angular-dimension", "create-radial-dimension",
                 "create-arc-length-dimension"):
        check(word(name, refused=WHY, notShown="2 item(s) [1, 2]") == "REFUSED", "%s: such a reply reads REFUSED" % name)
    check(word("create-dimension", refused="2 item(s) [1, 2]", notShown="2 item(s) [1, 2]", problem=WHY) == "REFUSED",
          "create-dimension: such a reply reads REFUSED")
    check(word("dimension-element-faces", refusal=WHY, noFaces="1 item(s) [1]", notShown="1 item(s) [1]") == "REFUSED",
          "dimension-element-faces: such a reply reads REFUSED, from an output of its own")
    check(word("dimension-element-faces", created="1 item(s) [9]", noFaces="1 item(s) [1]", notShown="1 item(s) [1]") == "KEPT",
          "dimension-element-faces: one of two strung reads KEPT")
    # Seen on Revit 2024: a curtain wall asked across has one face that way, no
    # string was drawn, `refusal` was empty and the reply read NOTHING CHANGED.
    text = code("dimension-element-faces")
    check(in_order(text, "findings.AddRange(lines);", "else if (created.Count == 0)", "refusal =",
                   'string.Join(" ", lines.Take(5))'),
          "dimension-element-faces: not one string drawn is a refusal, with each element's reason in it")
    check(tight("created.Count == 0 && notShown.Count > 0") not in text,
          "dimension-element-faces: and not only when the view does not show one")
    check(word("dimension-element-faces", refusal=WHY, noFaces="1 item(s) [1]") == "REFUSED",
          "dimension-element-faces: an element that is shown and offers no string reads REFUSED")
    check(word("dimension-rooms", problem=WHY, refusedWhy=WHY, noReference="1 item(s) [1]", notShown="2 item(s) [1, 2]") == "REFUSED",
          "dimension-rooms: such a reply reads REFUSED")
    check(word("dimension-rooms", created="1 item(s) [9]", refusedWhy=WHY, notShown="1 item(s) [2]") == "KEPT",
          "dimension-rooms: one direction drawn reads KEPT")


def never_refused_where_it_is_seen():
    print("2. What the view does show, in another form, is not refused (row 5b-2700)")
    for name in ("create-linear-dimension", "create-angular-dimension", "dimension-element-faces", "dimension-rooms"):
        text = code(name)
        check(tight(".IsStackedWall)") in text and tight("CurtainGrid.GetPanelIds()") in text
              and tight("PartUtils.GetAssociatedParts(") in text,
              "%s: a stacked wall, a curtain wall and a wall shown as parts are looked for" % name)
    text = code("create-linear-dimension")
    check(in_order(text, "if (viaLink != null) { shownNotTold.Add(", "return true;", "var seen = seenInView(lookedAt);"),
          "create-linear-dimension: an element of a linked model is not judged by this view's ids")
    for name in ("create-linear-dimension", "create-angular-dimension"):
        check(tight("if (lookedFor is ReferencePlane && !planesListed)") in code(name),
              "%s: a view that lists no reference plane is not read as hiding one" % name)


def why_there_is_no_face():
    print("2b. An element with no face says why (rows 5b-3096 and 5b-3097)")
    text = code("create-linear-dimension")
    check(in_order(text, "anySolid = true;", "if (best == null)", "ViewDetailLevel.Coarse", "draws it as one line",
                   '(isDuct ? "Medium or Fine" : "Fine")'),
          "a duct or a pipe drawn as one line names the detail level that has faces")
    check(in_order(text, "!anySolid && asInstance != null", "has no solid at all in", "family ", "itPublishes(publishedBy(asInstance))"),
          "a family with no solid names its own references")
    check(tight("has no flat face toward the ") in text, "and where neither is so, the old sentence stands")
    check("problems.Distinct()" in text, "one reason for two faces of one element is said once")
    version_is("create-linear-dimension", 7)


def how_two_are_parted():
    for name in ("create-linear-dimension", "create-angular-dimension"):
        check(tight("In between, a bar | parts") in code(name), "%s: a list that did not split is told what parts it" % name)


def walls_are_said_as_walls():
    print("3. Two walls are told they are walls, and what measures them (row 5b-2701)")
    text = code("create-dimension")
    check(in_order(text, "foreach (var element in runElements)", "if (!viewShows(element)) continue;",
                   "element.get_Geometry(options)"),
          "create-dimension: a wall is asked about the view as a run is, before its geometry is read")
    check(tight("a wall has no centreline") not in text,
          "create-dimension: it is not said that a wall has no centreline - where the view shows it, a straight one has")
    check(in_order(text, "var wallsWithoutLine = noCentreline.OfType<Wall>()", "wall(s) gave no centreline in this view",
                   'CREATE_LINEAR_DIMENSION measures from wall to wall - between=\\"wall " + wallsLeft[0] + " exterior | wall "'),
          "create-dimension: the walls' own ids are in the call it names")
    check("DIMENSION_ELEMENT_FACES" in text, "create-dimension: and the tool for the layers of one wall")
    check(tight("hand them in on their own with") not in text,
          "create-dimension: walls are no longer sent to the route for equipment")
    check(tight(".IsStackedWall)") in text and tight("CurtainGrid.GetPanelIds()") in text,
          "create-dimension: a stacked wall and a curtain wall are looked for in their pieces")
    check(word("create-dimension", refused="2 item(s) [1, 2]", problem="2 wall(s) gave no centreline in this view") == "REFUSED",
          "create-dimension: such a reply reads REFUSED")


def paper_gap(boxes, scale=100.0):
    """The rule of STACK_TAGS on (above, below, left, right) in paper mm."""
    most = 0.0
    for i in range(len(boxes)):
        for j in range(i + 1, len(boxes)):
            first, second = boxes[i], boxes[j]
            if first[3] <= -second[2] or second[3] <= -first[2]:
                continue
            most = max(most, max(0.0, first[1] + second[0]) / (j - i))
    return math.ceil(most * 10 + 1e-6) / 10


def tags_on_each_other():
    print("4. Tags in a stack that touch are said, with the gap that clears them (row 5b-2702)")
    text = code("stack-tags")
    check(in_order(text, "above[3] <= -below[2] || below[3] <= -above[2] ? 0.0 : Math.Max(0.0, above[1] + below[0])",
                   "Math.Ceiling(feet / MmToFeet / scale * 10 + 1e-6) / 10",
                   "needsBetween(first, second) / (j - i)"),
          "stack-tags: the arithmetic below is the card's")
    same = (3.25, 3.25, 10.0, 10.0)
    check(paper_gap([same] * 4) == 6.6, "four boxes 6.5 mm high clear at 6.6 mm from head to head, not at 5")
    check(paper_gap([(2, 2, 9, 9), (6, 6, 9, 9), (2, 2, 9, 9)]) == 8.1, "one tall tag sets the gap for its neighbours")
    check(paper_gap([(3, 3, 0, 9), (3, 3, -9, 20)]) == 0.1, "two that stand side by side need none")
    check(in_order(text, "trial.Start();", "elementTag.HasLeader = false;", "doc.Regenerate();",
                   "one.get_BoundingBox(view)", "trial.RollBack();"),
          "stack-tags: the box is read without the leader, and nothing of that is kept")
    # A stand-in model cannot show what Revit did here on 2026-12-28: the tags
    # moved but the view went on showing them at the old place. A trial that is
    # rolled back over a move not yet regenerated leaves the drawing stale. The
    # ORDER is what is read.
    check(tight("doc.Regenerate(); using (var trial = new SubTransaction(doc)) { trial.Start();") in text,
          "stack-tags: what was moved is regenerated just before the sub-transaction that is rolled back")
    check(in_order(text, "headBoxes = measureHeads(placedColumns.SelectMany(c => c));", "var standsAt = headOf(tag);",
                   "stacked--;", "refused.Add(tag.Id)", "do NOT stand there when read again"),
          "stack-tags: every head is read once more after that, and one that is not there is not counted")
    check(in_order(text, "do NOT stand there when read again", "tag(s) parked -"),
          "stack-tags: and how many were parked is said after it")
    check(tight("if (gapWorkedOut && !edges) gap = gapThatClears(movable") in text,
          "stack-tags: the edges road's gap is not worked out again from an empty list")
    check(tight("double gap = gapWorkedOut ? 0 : gapMm * MmToFeet * scale;") in text,
          "stack-tags: a gap that is given does what it always did")
    gap = [need for need in load("stack-tags").data["contract"]["needs"] if need.get("name") == "gapMm"][0]
    check(gap.get("optional") is True and str(gap.get("absent")) == "NaN",
          "stack-tags: gapMm may be left out")
    check("overlapping" in outputs("stack-tags"), "stack-tags: the ones that touch are held in overlapping")
    check(word("stack-tags", problem="No gapMm was given", refused="2 item(s) [1, 2]") == "REFUSED",
          "stack-tags: a call that moved nothing reads REFUSED")
    check(word("stack-tags", stacked="4", overlapping="4 item(s) [1, 2, 3, 4]") == "KEPT",
          "stack-tags: four stacked that touch reads KEPT")
    check(in_order(text, "refused.Add(id); whyNot.Add(", 'saidWhy = "NOT moved: "', "if (stacked == 0 && problem.Length == 0) problem = saidWhy;"),
          "stack-tags: each tag not moved says why, and none moved is a refusal (row 5b-2509)")
    check("catch { refused.Add(tag.Id)" not in text, "stack-tags: and Revit's own words are not dropped")
    version_is("stack-tags", 4)


def the_title_block_stays():
    print("5. A title block is changed where it stands (row 5b-2703)")
    text = code("set-sheet-title-block")
    check(in_order(text, "onThisSheet.IsValidType(symbol.Id)", "onThisSheet.ChangeTypeId(symbol.Id)",
                   "if (whyNot == null) trial.Commit(); else trial.RollBack();", "continue;",
                   "doc.Delete(oldId)", "NewFamilyInstance(XYZ.Zero, symbol, sheet)",
                   "if (placeRefused == null) trial.Commit(); else trial.RollBack();"),
          "set-sheet-title-block: the type change is tried first, delete and place second, each undone if it fails")
    check(in_order(text, "if (!sameFamily) held = valuesOn(onThisSheet);", "onThisSheet.ChangeTypeId(symbol.Id)",
                   "the new title block has no parameter for"),
          "set-sheet-title-block: the values are read before the change, and the ones with no place are named")
    check(in_order(text, "stoodThere = standingOn(sheet);", "onThisSheet.ChangeTypeId(symbol.Id)", "gone from the sheet"),
          "set-sheet-title-block: what went from the sheet is counted, not taken as nothing")
    check(in_order(text, "placedSchedule.IsTitleblockRevisionSchedule ? InsideTheBlock", "s.Value != InsideTheBlock",
                   "the old title block's own revision schedule"),
          "set-sheet-title-block: a revision schedule inside the title block's family is not said as one lost")
    check(word("set-sheet-title-block", familyChanged="1 item(s) [sheet 1: 'A' changed to 'B' in place]") == "KEPT",
          "set-sheet-title-block: a family changed in place reads KEPT")
    check(word("set-sheet-title-block", refused="1 item(s) [sheet 1: no]") == "REFUSED",
          "set-sheet-title-block: a sheet refused reads REFUSED")
    check("familyChanged" in outputs("set-sheet-title-block"),
          "set-sheet-title-block: which road a sheet went is an output of its own")
    version_is("set-sheet-title-block", 3)


def the_section_by_name():
    print("6. A new section is named, or the reason there is none (row 5b-2704)")
    text = code("create-section-view")
    check(in_order(text, "if (sectionType == null) refused =", "ViewSection.CreateSection(",
                   'findings.Add("Section \'" + created.Name + "\' made, id " + created.Id + ", scale 1:" + created.Scale'),
          "create-section-view: name, id and scale are said; no section type is said")
    check(in_order(text, "otherWays.Add(element.Id)", "Only the direction of"),
          "create-section-view: that only the first direction was used is said")
    check(word("create-section-view", refused="This project has no section view type") == "REFUSED",
          "create-section-view: none made reads REFUSED")
    check(word("create-section-view", created="ViewSection") == "KEPT", "create-section-view: one made reads KEPT")
    version_is("create-section-view", 2)


def silhouettes_on_a_new_view():
    print("7. A preset gives a view its silhouette line style (row 5b-2705)")
    text = code("apply-visual-preset")
    check(in_order(text, "if (!(doc.GetElement(model.SilhouetteEdgesGStyleId) is GraphicsStyle))",
                   'sub.Name == "<Wide Lines>"', "model.SilhouetteEdgesGStyleId = wideLines.Id;",
                   "view.SetViewDisplayModel(model)"),
          "apply-visual-preset: before the display change is sent")
    said = "had no silhouette line style, and Revit takes no display change without one - "
    with io.open(os.path.join(FRAGMENTS, "apply-visual-preset", "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
        one = handle.read()
    with io.open(os.path.join(FRAGMENTS, "set-graphic-display-options", "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
        other = handle.read()
    check(said in one and said in other, "apply-visual-preset: in the words of SET_GRAPHIC_DISPLAY_OPTIONS")
    version_is("apply-visual-preset", 7)


def display_settings_that_move():
    print("8. Copied display settings are the ones a template holds (row 5b-2706)")
    text = code("copy-graphic-display-options")
    for part in ("MODEL", "SHADOWS", "SKETCHY_LINES", "LIGHTING", "SS_INTENSITY", "PHOTO_EXPOSURE", "BACKGROUND", "FOG"):
        check("BuiltInParameter.GRAPHIC_DISPLAY_OPTIONS_%s)" % part in text,
              "copy-graphic-display-options: %s is one of them" % part)
    check(in_order(text, "if (viewsCopied + viewsPartly.Count == 0)", "refused =", "took anything from"),
          "copy-graphic-display-options: none that took anything is refused")
    check(in_order(text, "is the source itself - name another view", "No view named can take", "skipped.Take(10)"),
          "copy-graphic-display-options: a view named as its own target is told that it is the source")
    check(word("copy-graphic-display-options", refused="Not one of the 1 view(s) took anything",
               readBack="From 'A' to 0 of 1 view(s)", sunCopied="1") == "REFUSED",
          "copy-graphic-display-options: such a reply reads REFUSED")
    check(word("copy-graphic-display-options", viewsPartly="1 item(s) ['B' took ONLY THE SUN]", sunCopied="1") == "KEPT",
          "copy-graphic-display-options: the sun alone reads KEPT and is said")
    version_is("copy-graphic-display-options", 2)


def one_name_for_one_layer():
    print("9. A layer of bars has one name (row 5b-2707)")
    text = code("report-host-rebar")
    check(in_order(text, "var wallHost = host is Wall", "(wallHost ? layers.Skip(4) : layers.Take(4)).ToList()",
                   "foreach (var layer in itsLayers)"),
          "report-host-rebar: the wall's four names for a wall, the floor's four for the rest")
    with io.open(os.path.join(FRAGMENTS, "report-host-rebar", "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
        order = re.findall(r"\{ BuiltInParameter\.REBAR_SYSTEM_ACTIVE_([A-Z]+)_DIR_", handle.read())
    check(order == ["TOP", "TOP", "BOTTOM", "BOTTOM", "FRONT", "FRONT", "BACK", "BACK"],
          "report-host-rebar: and the table is in that order: %s" % ", ".join(order))
    version_is("report-host-rebar", 2)


a_dimension_nobody_can_see()
never_refused_where_it_is_seen()
why_there_is_no_face()
how_two_are_parted()
walls_are_said_as_walls()
tags_on_each_other()
the_title_block_stays()
the_section_by_name()
silhouettes_on_a_new_view()
display_settings_that_move()
one_name_for_one_layer()

print()
if failures:
    print("%d check(s) FAILED:" % len(failures))
    for failure in failures:
        print("  - " + failure)
    sys.exit(1)
print("All checks passed.")
