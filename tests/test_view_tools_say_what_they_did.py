#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The view tools do what they say, and say what they did not do. Without Revit.

    python tests/test_view_tools_say_what_they_did.py

WHY THIS EXISTS
---------------
Issues #2143, #2160, #2166 and #2184, and FRAGMENT-ISSUES rows 5b-2331,
5b-2334, 5b-2335, 5b-2338 and 5b-2341 (issues #2119 and #2121): twenty-one view
cards that hid more than was asked, refused what they could do, left half a
change behind, or said a thing that was not so. Each fix is one line or a few,
in C# no test host here can run.

WHAT IT CHECKS - as text, comments removed, one section a card. The help a
chat is given for a value is read through the brain's own reader, and the
direction key of FIND_OVERLAPPING_LINES is worked out again here with the step
its C# names, on lines that must meet and lines that must not.

WHAT IT CANNOT DO: say what Revit does. Those runs are in each card's
tests/cases.yaml, and every card whose C# moved is DRAFT until they are made.
"""

import io
import math
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))

import heron_fragment as HF  # noqa: E402

FRAGMENTS = os.path.join(ROOT, "brain", "fragments")
FAILED = []


def check(ok, said):
    print("  %-5s %s" % ("ok" if ok else "FAIL", said))
    if not ok:
        FAILED.append(said)


def card_path(slug):
    return os.path.join(FRAGMENTS, slug, "fragment.yaml")


def code(slug):
    """The C# without comments and without white space, so neither a sentence
    in a comment nor a line break decides a check."""
    path = os.path.join(FRAGMENTS, slug, "impl", "any", "fragment.cs")
    with io.open(path, encoding="utf-8") as handle:
        lines = handle.read().splitlines()
    kept = [line for line in lines if not line.lstrip().startswith("//")]
    text = re.sub(r"\s//[^\"\n]*$", "", "\n".join(kept), flags=re.M)
    return re.sub(r"\s+", "", text)


def in_order(text, *parts):
    """True when every part is there, each after the one before it."""
    at = 0
    for part in parts:
        found = text.find(part, at)
        if found < 0:
            return False
        at = found + len(part)
    return True


def data(slug):
    return HF.load(os.path.join(FRAGMENTS, slug)).data


def entry(slug, side, name):
    rows = ((data(slug).get("contract") or {}).get(side)) or []
    for row in rows:
        if isinstance(row, dict) and row.get("name") == name:
            return row
    return {}


# Each card whose C# moved, and the version that carries the move. PROVEN again
# only on a proof that fits the code; until then DRAFT, with the reason held.
MOVED = {
    "duplicate-views": 5, "report-category-overrides": 10,
    "report-view-filters": 12, "highlight-vs-rest": 2,
    "reset-view-graphics": 2, "set-category-visibility": 2,
    "set-view-workset-visibility": 3, "set-crop-box-settings": 2,
    "list-revision-clouds": 2, "find-overlapping-lines": 2,
    "create-wall-elevation": 2, "create-plan-view": 3,
    "dimension-views-by-rules": 2, "create-room-elevations": 4,
    "transfer-views-between-documents": 4, "create-assembly-views": 2,
    "export-views-to-fbx": 2, "refit-room-elevations": 3,
    "create-drafting-view": 2, "import-image": 2,
    "frame-elements-in-camera": 9,
}


def main():
    print("FIND_VIEWS - each value's help is its own (#2143)")
    notes = HF.need_notes(card_path("find-views"))
    check("Project Browser" in notes.get("viewType", ""),
          "viewType's help says how a view type is typed")
    named = notes.get("nameContains", "")
    check("CeilingPlan" not in named and "name" in named.lower(),
          "nameContains' help is about the name, not the view type")

    print("DUPLICATE_VIEWS - a rename is sent to a tool that is alive (#2166)")
    cs = code("duplicate-views")
    check("RENAME_ELEMENTS" not in cs and cs.count("EDIT_TEXT_VALUES") == 2,
          "both findings name EDIT_TEXT_VALUES, neither RENAME_ELEMENTS")
    check(in_order(cs, "nameTheTemplate=wantedName.Length>0&&templatesToCopy.Count==1"
                   "&&(plainViews.Count==0||!optionRecognised);",
                   "templatesToCopy.Clear();", "newSubTransaction(doc)", "CopyElements(", "named.Name=wantedName;",
                   "step.Commit();", "step.RollBack();"),
          "one template copied is named in the same job, or taken back (#2167)")

    print("The review of the new view tools (#2341)")
    for slug, rows, whole in (("find-views", "viewNames", "ordered"),
                              ("select-view-templates", "templateNames", "elements")):
        cs = code(slug)
        check("100" in cs and in_order(cs, "if(%s.Count>%s.Count)" % (whole, rows), "findings.Insert(0,"),
              "%s lists 100 names and says first how many more there are (#2148)" % slug)
    cs = code("rotate-view-crop")
    check(in_order(cs, "matchView!=null&&matchView.IsTemplate", "matchView!=null&&!isPlan(matchView)"),
          "a view template is not a view to match (#2191)")
    check(in_order(cs, "stoodThen=relatives.ToDictionary(", "RotateElement(", "turnedToo.Add(other)",
                   "elseif(unasked.Count>0)", "step.Commit();"),
          "a dependent view turns, and the views beside it are read before it is kept (#2191)")
    check(in_order(cs, "sothedrawingintheviewlooksturned", 'by<0?"clockwise":"anti-clockwise"',
                   'by<0?"anti-clockwise":"clockwise"', "step.Commit();"),
          "the answer says the drawing looks turned the other way than the crop (#2191)")
    check(in_order(cs, "if(drawnIn.Length>0)", "Itisacalloutin'{0}',anditsboxthereturnswithit", "wasNOTREAD")
          and "mayhaveturned" not in cs, "a callout's box turns with it, and it is said that the box was not read (5b-2813)")
    angle = HF.need_notes(card_path("rotate-view-crop")).get("angle", "")
    check("30 turns the crop anti-clockwise and the drawing looks turned clockwise" in angle
          and "-30 turns the crop clockwise and the drawing looks turned anti-clockwise" in angle,
          "and so does the note on `angle`, both ways round")
    cs = code("create-reference-view")
    check(in_order(cs, "arrowTurn(-stood.X,-stood.Y)", "newSubTransaction(doc)", "RotateElement(doc,marker.Id",
                   "rebuild();", "referencedView.ViewDirection.IsAlmostEqualTo(stood)", "turn.Commit();",
                   "turn.RollBack();", "step.Commit();"),
          "a reference elevation's mark is turned in a step of its own, and the elevation looked at after (#2220)")
    check("Herondoesnotchoose" not in cs and cs.count("NOTREAD:thearrowitself") == 2,
          "and the arrow, which cannot be read, is said to be looked at")
    turned = cs[cs.find("if(!parentView.UpDirection.IsAlmostEqualTo(XYZ.BasisY))"):]
    turned = turned[:turned.find("placed=string.Format(")]
    check("whichwaythearrowpointsisNOTKNOWN" in turned and "soitsarrowpoints" not in turned and "arrowpointsup" not in turned,
          "in a turned plan nothing is claimed of where the arrow points")
    check("plainWords(thrown.Message))" in cs and "thrown.Message.TrimEnd" not in cs,
          "Revit's refusal is passed on without the name of an argument")
    cs = code("apply-view-filter")
    check("elserefused=why;" in cs and "elserefused=failed;" in cs,
          "one filter refused on one view leaves its reason in refused (#2168)")
    check(in_order(cs, "followers.Add(onView);", "took.Add(", "foreach(varfollowerinfollowers)"),
          "a view that follows a template is spoken for after the template is done (#2168)")
    cs = code("convert-lines")
    check(in_order(cs, "!shown.Contains(line.Id)", "line.GetDependentElements(null)", "newSubTransaction(doc)"),
          "what the view does not show and what hangs on a line are found before the change (#2221)")
    check(code("displace-elements").count("staysBehind(") == 5,
          "each hosted part that does not go with its host is named (#2222)")
    boundary = entry("set-view-crop", "needs", "boundary")
    corners = entry("set-view-crop", "needs", "corners")
    check(HF.need_may_be_empty(boundary) and HF.need_may_be_absent(corners)
          and HF.need_source(corners) == "request" and corners["type"] == "IList<XYZ>",
          "SET_VIEW_CROP: a loop is handed on, a shape is typed as its corners, and either may be left out")
    check("typed as point" not in HF.need_notes(card_path("set-view-crop")).get("boundary", ""),
          "and the note on `boundary` does not say it can be typed")
    cs = code("set-view-crop")
    check(in_order(cs, "ring.RemoveAt(ring.Count-1)", "ring.Count<3", "loopCurves.Add(Line.CreateBound(",
                   "elseif(cornersWhy!=null)", "elseif(shapeAsked)", "view.CropBoxActive=true;"),
          "wrong corners are refused before the crop is touched")
    check(in_order(cs, "using(varshaping=newSubTransaction(view.Document))", "shaping.Start();", "view.CropBoxActive=true;",
                   "manager.SetCropShape(loop);", "if(applied)shaping.Commit();elseshaping.RollBack();", "view.CropBox=region;")
          and "view.CropBoxActive=cropWasOn" not in cs,
          "a refused shape is rolled back, so Revit counts nothing as changed")
    cs = code("displace-elements")
    check(in_order(cs, "hanging=id=>", "GetAdditionalElementsToDisplace(doc,view,id)",
                   "host.FindInserts(true,false,true,false)", "hostedOn(id)", ".Distinct()", "staysBehind="),
          "what hangs on an element is Revit's list, its inserts and what is hosted on it (#2222)")
    check(cs.count("OfClass(typeof(FamilyInstance))") == 1 and in_order(cs, "if(byHost==null)", "instance.Host"),
          "and the view's hosted families are read once")
    check("if(!(partisOpening)&&behind.Add(part.Id))" in cs, "an opening is part of its host and never named as left behind")
    check(in_order(cs, "varset=(DisplacementElement)doc.GetElement(pair.Key);", "loose.Where(id=>!cameWith.ContainsKey(id))",
                   "if(DisplacementElement.CanElementsBeDisplaced(view,together))", "together.Remove(id);", "loose=together;",
                   "DisplacementElement.Create(doc,loose,far,view,null)"),
          "a part Revit will not take along is named, and does not stop the elements asked for")

    print("REPORT_CATEGORY_OVERRIDES - a view template is read (#2184)")
    cs = code("report-category-overrides")
    check("drawsElements=view!=null&&!view.IsTemplate&&FilteredElementCollector"
          ".IsViewValidForElementIteration(doc,view.Id);" in cs,
          "Revit is asked whether the view draws elements")
    walks = [m.start() for m in re.finditer(
        re.escape("newFilteredElementCollector(doc,view.Id)"), cs)]
    guarded = [at for at in walks if "drawsElements" in cs[max(0, at - 60):at]]
    check(len(walks) == 2 and len(guarded) == 2,
          "and both walks of the view's elements wait for that answer")
    check(in_order(cs, "if(drawsElements)", "else", "get_AllowsVisibilityControl(view)",
                   "present[row.Id]=row.Name"),
          "of a template, every row of its Visibility/Graphics is looked at")
    check('elementOverrideList=!drawsElements?string.Format("Doesnotapply:' in cs,
          "and the part counted from drawn elements says it does not apply")

    check(in_order(cs, "notIncludedNote=slot=>", "if(!view.IsTemplate)return\"\";",
                   "view.GetNonControlledTemplateParameterIds()", "tabNOTincluded:",
                   "BuiltInParameter.VIS_GRAPHICS_ANNOTATION,BuiltInParameter.VIS_GRAPHICS_MODEL",
                   "varnote=notIncludedNote(slot);", "findings.Insert(1,note)"),
          "a template's tab with Include unticked is said to do nothing, beside the count")
    check(in_order(cs, "templateNote=slot=>", "if(view.IsTemplate){varown=notIncludedNote(slot);",
                   "view.ViewTemplateId==ElementId.InvalidElementId"),
          "and on that tab's own section")

    print("REPORT_VIEW_FILTERS and REPORT_CATEGORY_OVERRIDES - one name for the view (#2170)")
    for slug in ("report-view-filters", "report-category-overrides"):
        needs = dict((n["name"], n) for n in HF.load(os.path.join(FRAGMENTS, slug)).data["contract"]["needs"])
        check(all(needs.get(name, {}).get("optional") for name in ("view", "viewName")),
              "%s takes the view as `view` and as `viewName`" % slug)
        check(any(p["name"] == "refused" and p["type"] == "string"
                  for p in HF.load(os.path.join(FRAGMENTS, slug)).data["contract"]["provides"]),
              "%s can say REFUSED when no view was read" % slug)
    cs = code("report-view-filters")
    check(in_order(cs, "if(parts.Length==1||namesSomething(piece)){asked.Add(piece);continue;}", "if(asked.Count>0)",
                   "if(!anyViewFound)", "refused=", "findings.Clear();", "unusedFilters.Clear();"),
          "a name with a comma is tried whole first, and none found leaves only the refusal")

    check(in_order(cs, 'if(asked.Contains("*")&&detailWord!="brief")', "detail=briefleavesoutthecount",
                   "answersinaboutasecond", "if(uncountedForTime.Count>0)")
          and cs.count("answersinaboutasecond") == 1,
          "every view, not in brief, says once what the quick way is (5b-2815)")

    print("REPORT_VIEW_FILTERS - a filter that hides is not empty (#2160)")
    cs = code("report-view-filters")
    check("emptyOverride=visible&&s!=null&&isBlank(s);" in cs
          and cs.count("isBlank(s)") == 1 and cs.count("if(emptyOverride)") == 2,
          "EMPTY is said only while Visibility is on, in both places")
    check("if(!settings.IsSurfaceForegroundPatternVisible||" in cs,
          "an unticked pattern Visible is something set")
    check(cs.count("elseif(asSet!=null)") == 1
          and in_order(cs, "elseif(asSet!=null)", "foreach(varmemberIdinmembers)",
                       "categoryIds.Add(member.Category.Id)", "varcuttable="),
          "a saved set's members give the cut line their categories")

    print("HIGHLIGHT_VS_REST - nothing in view, nothing greyed (5b-2338)")
    cs = code("highlight-vs-rest")
    check(in_order(cs, "varanyInView=wanted.Any(id=>inViewIds.Contains(id));",
                   "if(anyInView)foreach(varelementininView)", "SetElementOverrides"),
          "the view is written only when one of the elements is in it")
    check("NOTHINGWASCHANGED" in cs and "isREPLACED" in cs,
          "it says nothing was changed, and that an earlier override is replaced")

    print("RESET_VIEW_GRAPHICS - sub-categories left are counted (5b-2338)")
    cs = code("reset-view-graphics")
    check(in_order(cs, "foreach(CategorysubCategoryincategory.SubCategories)",
                   "setsAnything(view.GetCategoryOverrides(subCategory.Id))",
                   "subsLeft.Add(", "stillOverriding.Add("),
          "each is read, and one that still carries an override is named")
    check(cs.count("SetCategoryOverrides(") == 1, "and none is cleared")
    check("if(setsAnything(filterOverride))colouring++;" in cs,
          "a filter's override is asked in every slot")

    print("SET_CATEGORY_VISIBILITY - compared with what was asked (5b-2338)")
    cs = code("set-category-visibility")
    check(in_order(cs, "varafter=view.GetCategoryHidden(category.Id);",
                   "if(after!=!visible)refused.Add(", "elseif(after!=was)changed++;",
                   "elsealreadyThatWay++;"),
          "a switch Revit did not hold is refused, never 'already that way'")

    print("SET_VIEW_WORKSET_VISIBILITY - one workset can be hidden (5b-2338)")
    cs = code("set-view-workset-visibility")
    state = entry("set-view-workset-visibility", "needs", "state")
    check(HF.need_may_be_absent(state) and HF.need_absent_text(state) == "visible"
          if state else False,
          "`state` may be left out, and is then visible - an old request still runs")
    check(in_order(cs, "if(!toHide&&!toShow)", "elseif(toHide&&hideAllOthers)",
                   "if(isWanted&&toHide)", "WorksetVisibility.Hidden", "hidden++;",
                   "elseif(isWanted)", "WorksetVisibility.Visible"),
          "hidden hides the ones named; an unknown word, and hiding all, are refused")

    print("SET_CROP_BOX_SETTINGS - done is not refused (5b-2338, 5b-2341)")
    cs = code("set-crop-box-settings")
    check("findings.Add(string.Format(\"'{0}':theannotationcropwasset" in cs
          and "refused.Add(string.Format(\"'{0}':theannotationcropwasset" not in cs,
          "an annotation crop that was set is told in findings")
    check(entry("set-crop-box-settings", "provides", "findings").get("role") == "accounting",
          "which the card promises, as accounting")
    check("if(!seenViews.Add(view.Id))continue;" in cs, "a view named twice counts once")

    print("LIST_REVISION_CLOUDS - its own advice is read back (5b-2338)")
    cs = code("list-revision-clouds")
    check("allViews.FindAll(v=>named(v,word))" in cs
          and "squash(word.Substring(0,colon))" in cs
          and "form==squash(v.ViewType.ToString())" in cs,
          "the type in front of a name is read with spaces and capitals ignored")
    check('Say\\"FloorPlan:"+word' not in cs and "hits[0].ViewType" in cs,
          "and the advice names the type of a view that was found")

    print("FIND_OVERLAPPING_LINES - an angle is not a length (5b-2338)")
    cs = code("find-overlapping-lines")
    step = re.search(r"constdoubleDirectionStep=([0-9.]+);", cs)
    check(step is not None and "snapped(dx,DirectionStep),snapped(dy,DirectionStep),"
          "snapped(offset,round)" in cs, "the direction has a step of its own")
    check("Math.Round(value/step)*step+0.0;" in cs, "and a minus zero loses its sign")
    angle_step = float(step.group(1)) if step else None

    def key(ax, ay, tolerance_mm):
        """The direction part of the C# key, at the step the C# names - or by
        the distance tolerance, as version 1 did it."""
        if ax < -1e-9 or (abs(ax) <= 1e-9 and ay < 0):
            ax, ay = -ax, -ay
        size = math.hypot(ax, ay)
        by = angle_step or max(tolerance_mm / 304.8, 1e-9)
        end = 0.0 if angle_step else -0.0
        return tuple("%.3f" % (round(v / size / by) * by + end) for v in (ax, ay))

    slight = math.radians(2.3)
    check(key(1, 0, 25) != key(math.cos(slight), math.sin(slight), 25),
          "at 25 mm, two lines 2.3 degrees apart are not one line")
    check(key(1.0, 0.0, 1) == key(-1.0, 0.0, 1),
          "a level line meets itself drawn the other way")
    check(key(3, 4, 1) == key(-3, -4, 1), "and so does a sloping one")

    check(in_order(cs, "varseen=newHashSet<ElementId>();", "foreach(varelementinelements)",
                   "!seen.Add(element.Id))continue;", "notStraight.Add(element.Id);"),
          "an arc handed in twice is listed once")

    print("CREATE_WALL_ELEVATION - the project's height (5b-2331)")
    cs = code("create-wall-elevation")
    check("planView.GenLevel.ProjectElevation:mid.Z" in cs
          and "GenLevel.Elevation" not in cs,
          "the marker stands at the level's project elevation")

    print("CREATE_PLAN_VIEW - an area or site plan is not a floor plan (5b-2334)")
    cs = code("create-plan-view")
    check(in_order(cs, "if(wantArea)", "CREATE_AREA_PLAN", "elseif(wantSite)",
                   "elseif(!wantCeiling&&!wantFloor&&!wantStructural)",
                   "ViewPlan.Create("),
          "both are refused before a plan is made, the first naming its tool")
    check('saysAKind=wantStructural||wantCeiling||kind.Contains("floor");' in cs,
          "a kind that also says floor, ceiling or structural is read as before")

    print("DIMENSION_VIEWS_BY_RULES - each list is copied first (5b-2335)")
    cs = code("dimension-views-by-rules")
    live = re.findall(r"foreach\(var\w+innewFilteredElementCollector\([^{;]*?"
                      r"(?:Type\(\)|<\w+>\(\))\)", cs)
    check(not live, "no loop walks Revit's live list (%d do)" % len(live))

    print("CREATE_ROOM_ELEVATIONS - no empty marker is left (5b-2341)")
    cs = code("create-room-elevations")
    check(in_order(cs, "elseif(slotCount<1)", "CreateElevationMarker("),
          "none asked for is refused before a marker is placed")
    check(in_order(cs, "making.Start();", "CreateElevationMarker(", "CreateElevation(",
                   "if(created.Count>0)making.Commit();", "making.RollBack();", "marker=null;"),
          "and a marker no view could be made on is taken back")
    check("try{maximum=created_marker.MaximumViewCount;}catch(Exceptionex){" in cs
          and "try{if(!created_marker.IsAvailableIndex(index))" in cs
          and cs.count(".MaximumViewCount") == 1 and cs.count(".IsAvailableIndex(") == 1,
          "whatever the marker throws is caught, so the attempt is always closed")

    print("TRANSFER_VIEWS_BETWEEN_DOCUMENTS - no empty view is left (5b-2341)")
    cs = code("transfer-views-between-documents")
    check("catch{}if(contents.Count>0)" not in cs and cs.count("moving.RollBack();") == 4
          and in_order(cs, "itscontentscouldnotberead",
                       "itscontentswererefused", "moving.Start();", "bringDrawn(view,landed,true)",
                       "moving.Commit();", "copied.Add(nameHere);"),
          "a view that comes without its contents is taken back, and said")

    print("CREATE_ASSEMBLY_VIEWS - a refusal has its reason (5b-2341)")
    cs = code("create-assembly-views")
    check(cs.count("catch(Exceptionex){notMade(") == 4,
          "a view, part list or takeoff not made is told in Revit's words")
    check(entry("create-assembly-views", "provides", "findings").get("role") == "accounting",
          "in findings, which the card promises")

    print("EXPORT_VIEWS_TO_FBX - Revit's own message (5b-2341)")
    cs = code("export-views-to-fbx")
    check("revitSaid=ex.Message;" in cs and "itsays:" in cs, "is in the refusal")

    print("REFIT_ROOM_ELEVATIONS - the far clip is read back (5b-2341)")
    cs = code("refit-room-elevations")
    check(in_order(cs, "doc.Regenerate();", "far.AsDouble()", "farclipNOTSET", "+farText)"),
          "and one that was not set is said")

    print("CREATE_DRAFTING_VIEW - a name is unique in its own type (5b-2341)")
    cs = code("create-drafting-view")
    check("existing.ViewType!=ViewType.DraftingView)continue;" in cs,
          "it is compared with the other drafting views only")
    check(in_order(cs, "making.Start();", "ViewDrafting.Create(", "view.Name=name;",
                   "making.Commit();", "making.RollBack();"),
          "and a name Revit refuses leaves no view behind")

    print("FOUR TOOLS THAT MAKE A VIEW - and say its name (5b-2708)")
    for card, name in (("create-plan-view", "findings"), ("create-drafting-view", "findings"),
                       ("create-3d-view", "findings"), ("create-room-elevations", "note")):
        cs = code(card)
        check(entry(card, "provides", name).get("role") != "result" and entry(card, "provides", name) != {}
              and ("v.Name" if name == "note" else "view.Name,view.Id") in cs,
              "%s: the new view by its name and id, in `%s`" % (card, name))

    print("IMPORT_IMAGE - kept last, so 'nothing' is true (5b-2341)")
    cs = code("import-image")
    check(in_order(cs, "placed.GetLocation(", "placed.DrawLayer", "sub.Commit()",
                   "imageInstanceId=placedId;", "catch(Exceptionex)"),
          "every read-back comes before the image is kept")

    print("FRAME_ELEMENTS_IN_CAMERA - a late refusal is taken back (5b-2341)")
    cs = code("frame-elements-in-camera")
    check(in_order(cs, "making.Start();", "CreatePerspective(", "camera.Name=name;",
                   "making.Commit();", "making.RollBack();", "NOTHINGWASMADE"),
          "a new view Revit would not name")
    turned = [m.start() for m in re.finditer(re.escape("camera.SetOrientation("), cs)]
    backs = len(re.findall(r"(?:turning|framing)\.RollBack\(\);refused=\"Revitrefusedthecamera", cs))
    check(len(turned) == 3 and backs == 3,
          "and a camera turned before the refusal, on all three roads (%d)" % backs)

    print("Each card whose C# moved says so")
    for slug, version in sorted(MOVED.items()):
        frag = HF.load(os.path.join(FRAGMENTS, slug))
        proven = frag.data.get("heron-status") == "PROVEN"
        check(int(frag.data.get("version") or 0) >= version
              and (not frag.proof_is_stale() if proven
                   else bool((frag.data.get("proof-held") or "").strip())),
              "%s: version %d or later, never PROVEN on an older proof" % (slug, version))

    print()
    if FAILED:
        print("%d check(s) FAILED:" % len(FAILED))
        for said in FAILED:
            print("  - " + said)
        return 1
    print("Every check passed.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
