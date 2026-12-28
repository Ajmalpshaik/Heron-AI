#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   7
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A picture's longest side is the width asked, and a family's frame is its parts.

    python tests/test_picture_fit.py

WHY THIS EXISTS
---------------
FRAGMENT-ISSUES row 5b-1890, issue #1112 (from field report #1051, item A5,
Revit 2020, 2026-11-19). revit_view_image of a rod hanger about 760 x 140 mm,
pictured as its View 1, came back 1000 x 5159 px: the export fitted the width
asked and let the height follow the view. And with `elements=` the frame
zoomed out to a context slab crossing the section box, so the small parts
could not be shown close up.

TWO HALVES, AND ONE OF THEM CANNOT BE RUN HERE
-----------------------------------------------
  THE RULES     when a picture is taken again fitted on its height, and which
                element reaches out of the section box - HeronPicture.cs,
                which names no Autodesk type and is linked by source into
                tests/Heron.Picture.TestHost. Built and RUN here.
  THE WIRING    that RevitCapture exports once fitted on its width, asks the
                rule, and only then exports again fitted on its height,
                inside the run guard's door and before the group's rollback;
                that a family's elements picture hides what reaches out, and
                a project's does not; and that the reply carries what the
                server reads. That half calls the Revit API, so it is read
                as TEXT.

Neither half proves Revit then does what it is told. That is the PC's,
NEEDS-CHECKING Group PM.

ROW 5b-2099, issue #1553 (Revit 2020, 2026-11-29), added three more: a
family's temporary view drawn at a scale fitted to its frame, so its edges are
not a building's line weight blown up; a region (`around`) of an elevation or a
section, so a family's Front is framed on its forms; and `side`, the side the
elements' temporary 3D view looks from. Their rules - which scale, which
words, which direction - are HeronPicture's and run in the host; their wiring
is read here; NEEDS-CHECKING Group RQ is their run in Revit.

ROW 5b-2610, issue #2208 (Revit 2024, 2026-12-28): in a family View.HideElements
throws nothing and hides nothing, and the reply named as hidden what was drawn.
Which of the ids are truly gone is HeronPicture.Judge's and runs in the host;
that a family hides temporarily and a project as before is read here;
NEEDS-CHECKING Group UW is the run in Revit.

MEASURED AGAINST THE CODE AS IT STOOD: with RevitCapture.cs from before the
change and no HeronPicture.cs, every wiring check fails and the host does not
build - and this suite says so and exits 1 rather than raising.

IT EXITS 3 WHEN .NET IS ABSENT AND THE WIRING PASSED, and that is NOT a pass:
the rules were not run.
"""

import io
import os
import re
import subprocess
import sys

for _stream in (sys.stdout, sys.stderr):
    try:
        _stream.reconfigure(encoding="utf-8", errors="replace")
    except (AttributeError, ValueError):
        pass  # already unicode-safe, or redirected to something that cannot

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

# The comment-and-string stripper, the brace walker and the framework picker
# test_failure_note.py already proved - imported, not copied.
import test_failure_note as NOTE                                # noqa: E402

ADDIN = os.path.join(ROOT, "revit", "Heron.Revit.Addin")
CAPTURE = os.path.join(ADDIN, "RevitCapture.cs")
PICTURE = os.path.join(ADDIN, "HeronPicture.cs")
PINNED = os.path.join(ADDIN, "RevitPinnedModel.cs")
HOST = os.path.join(ROOT, "tests", "Heron.Picture.TestHost")
COULD_NOT_RUN = 3

FAILURES = []


def check(condition, what):
    print("  %-5s %s" % ("ok" if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def wiring():
    raw = NOTE.read(CAPTURE) or ""
    check(bool(raw), "RevitCapture.cs is there to read")
    code = NOTE.code_only(raw)

    print("\n1. a tall picture is taken again fitted on its height")
    exported = NOTE.body_of(code, "static string Exported(")
    check(bool(exported), "the export is there")
    first = exported.find("ExportOnce(")
    sized = exported.find("HeronPicture.Size(")
    tall = exported.find("HeronPicture.TooTall(")
    again = exported.find("ExportOnce(", first + 1) if first >= 0 else -1
    check(0 <= first < sized < tall < again,
          "it exports once, reads the picture's size, asks the rule, and only then "
          "exports again")
    check(re.search(r"ExportOnce\([^;]*FitDirectionType\.Horizontal\s*\)", exported) is not None
          and re.search(r"ExportOnce\([^;]*FitDirectionType\.Vertical\s*\)", exported) is not None,
          "the first fitted on its width, the second on its height")
    check(re.search(r"var\s+again\s*=\s*ExportOnce\(", exported) is not None
          and re.search(r"if\s*\(\s*again\s*!=\s*null\s*\)\s*\{[^}]*picture\s*=\s*again\s*;"
                        r"[^}]*fittedOn\s*=", exported) is not None,
          "the picture is replaced, and said fitted on its height, only when the second "
          "export wrote one")
    rolled = exported.find("RollBackAndCheck(")
    check(again >= 0 and 0 <= again < rolled,
          "and both exports are made before the group is rolled back")
    once = NOTE.body_of(code, "static byte[] ExportOnce(")
    door = once.find("HeronRunGuard.HeronExports()")
    check(0 <= door < once.find("ExportImage("),
          "every export goes through the run guard's door for Heron's own exports")
    check(re.search(r"options\.FitDirection\s*=\s*fit\s*;", once) is not None
          and re.search(r"options\.PixelSize\s*=\s*size\s*;", once) is not None,
          "and is fitted the way it is asked, to the size asked")
    check("FitDirectionType.Horizontal;" not in exported.replace(" ", ""),
          "no export in Exported sets the width fit on its own any more")

    print("\n2. in a family, what reaches out of the box is hidden; in a project, not")
    elements = NOTE.body_of(code, "static string OfElements(")
    family = re.search(r"if\s*\(\s*!doc\.IsFamilyDocument\s*\)\s*\{[^}]*HideCoversAbove\([^}]*\}"
                       r"\s*else\s*\{([^}]*)\}", elements)
    branch = family.group(1) if family else ""
    check("reaching = ReachingOut(" in branch and code.count("ReachingOut(") == 2,
          "what reaches out is looked for in a family's branch only; a project keeps "
          "HideCoversAbove")
    check(re.search(r"Exported\([^;]*crossing\s*:\s*crossing\s*\)", elements) is not None,
          "and what it hid is handed to the reply")
    reach = NOTE.body_of(code, "static Dictionary<string, string> ReachingOut(")
    check(bool(reach), "ReachingOut is there")
    check(re.search(r"framed\.Exists\(", reach) is not None
          and re.search(r"is\s+ConnectorElement", reach) is not None,
          "it never takes an element asked for, and leaves connectors to Connectors")
    check(re.search(r"CategoryType\s*!=\s*CategoryType\.Model", reach) is not None,
          "it passes over every category that is not a model one")
    check("HeronPicture.ReachesOut(" in reach and "CanBeHidden(view)" in reach,
          "HeronPicture decides what reaches out, and only what Revit can hide is hidden")
    hide = NOTE.body_of(code, "static List<ElementId> Hide(")
    check(re.search(r"try\s*\{\s*call\(ids\);[^}]*\}\s*catch", hide) is not None
          and re.search(r"foreach[^}]*try\s*\{\s*call\(new List<ElementId> \{ id \}\);"
                        r"[^}]*\}\s*catch", hide) is not None,
          "and a hide Revit refuses costs that one element, never the rest or the picture")

    print("\n2a. row 5b-2610: a family hides temporarily, and only what is gone is said to be hidden")
    in_family = NOTE.body_of(code, "static void HideInFamily(")
    at = [in_family.find(step) for step in
          ("Hide(ids, view.HideElementsTemporary);", "doc.Regenerate();", "Shown(doc, view)",
           "Hide(rest, view.HideElements);")]
    check(-1 not in at and at == sorted(at)
          and "doc.Regenerate();" in in_family[at[-1]:],
          "the temporary hide first, the view drawn again and read, the lasting hide only for "
          "what is still listed")
    order = [branch.find(step) for step in
             ("before = Shown(doc, view);", "reaching = ReachingOut(", "connectors = Connectors(",
              "HideInFamily(doc, view, ids);")]
    check(-1 not in order and order == sorted(order),
          "what the view lists is read before anything is hidden, and all of it is hidden in one go")
    settled = elements.find("HeronPicture.Settled(reaching, connectors, before,")
    check(0 <= elements.find("transaction.Commit()") < settled < elements.find("return Exported(")
          and re.search(r"if \(before != null\)\s*crossing = HeronPicture\.Settled\([^;]*"
                        r"Shown\(doc, view\), notes\);", elements) is not None,
          "and what is said of it is read off the committed view, before it is exported")
    apart = NOTE.body_of(code, "static List<string> Connectors(")
    check("OfClass(typeof(ConnectorElement))" in apart and "asked.Contains(connector.Id)" in apart
          and "Connectors(doc, view, inFrame, ids)" in branch,
          "every connector not asked for goes with it, and one that was asked for stays")
    check(".HideElements" not in NOTE.body_of(code, "static void Prepare("),
          "and none is hidden where the reply would not hear of it")
    keep = NOTE.body_of(code, "static void KeepToCrop(")
    project = re.search(r"if \(!doc\.IsFamilyDocument\)\s*\{([^{}]*)\}", keep)
    check(project is not None and "Hide(able, copy.HideElements)" in project.group(1)
          and "tell();" in project.group(1) and "return;" in project.group(1)
          and "Temporary" not in keep and "Regenerate" not in keep,
          "a project's region is hidden and told as it was, with no second look")
    after = keep[project.end():] if project else ""
    lands = after.find("past.AfterCommit = () =>")
    check(0 <= after.find("Connectors(doc, copy, askedIds, able)")
          < after.find("HideInFamily(doc, copy, able);") < lands
          < after.find("Shown(doc, copy)") < after.find("tell();"),
          "a family's region hides its connectors on the copy too, and tells once it is committed")
    way = NOTE.body_of(code, "static string OfRegion(")
    check(0 <= way.find("transaction.Commit()") < way.find("past.AfterCommit()")
          < way.find("return Exported("),
          "which is asked after the commit and before the export")
    check(len(re.findall(r"\.HideElementsTemporary\b", code)) == 1
          and len(re.findall(r"\.HideElements\b", code)) == 4
          and "ConvertTemporaryHideIsolateToPermanent" not in code
          and len(re.findall(r"\.IsHidden\(", code)) == 1
          and ".IsHidden(" in NOTE.body_of(code, "static List<Element> Reaching3D("),
          "and nothing else in the file hides an element, or asks IsHidden, which a temporary "
          "hide never sets, of anything but what the modeller hid")

    check(re.search(r"Margin\(Math\.Max\([^;]*doc\.IsFamilyDocument\)", elements) is not None
          and "Margin(span, doc.IsFamilyDocument)" in NOTE.body_of(code, "static string OfRegion(")
          and "HeronPicture.MarginMm(" in code,
          "the space round the frame is HeronPicture's, and less in a family (issue #2208)")

    print("\n2b. row 5b-2245: an id that names no element is skipped and named")
    for name in ("OfElements", "OfRegion"):
        way = NOTE.body_of(raw, "static string %s(" % name)
        at = way.find('"no_such_elements"')
        gate = way.rfind("if (", 0, at) if at >= 0 else -1
        check(gate >= 0 and way[gate:].startswith("if (framed.Count == 0)"),
              "%s refuses only when no id names an element" % name)
        check("Skipped(missing, left);" in way, "and %s names each id it skipped" % name)
    skipped = NOTE.body_of(raw, "static void Skipped(")
    check("left.Add(id +" in skipped and "was skipped" in skipped,
          "a skipped id goes into what the reply says was left out")

    print("\n2b'. row 5b-2428: a tag Revit gives no box is framed by its head and what it tags")
    way = NOTE.body_of(code, "static string OfRegion(")
    asked_box = way.find("element.get_BoundingBox(view)")
    placed = way.find("TagPlace(doc, view, element, ref low, ref high, out place)")
    check(0 <= asked_box < placed < way.find("if (why != null)", placed)
          and "past.Also.Add(place)" in way[placed:] and "asked.Add(element)" in way[placed:],
          "only when Revit gives no box, and the reply says what the picture is round")
    head = NOTE.body_of(code, "static bool TagPlace(")
    check(head.count("TagHeadPosition") == 2 and "if (head == null) return false;" in head
          and "is RevitLinkInstance || !doc.Equals(host.Document)) continue;" in head,
          "a tag, or a room, space or area tag, by its head; never the whole of a linked model")
    tagged = NOTE.body_of(raw, "static List<Element> Tagged(")
    check('"GetTaggedLocalElementIds"' in tagged and '"GetTaggedLocalElement"' in tagged,
          "and what it tags is asked by the member each release has")

    print("\n2c. issues #2169 and #2209: nothing drawn past the crop stretches a region")
    region = NOTE.body_of(code, "static string OfRegion(")
    cropped = region.find("CropTo(copy,")
    drawn = region.find("doc.Regenerate();", cropped)
    keeps = region.find("KeepToCrop(doc, copy, asked, past);")
    commits = region.find("transaction.Commit()")
    check(0 <= cropped < drawn < keeps < region.find("doc.Regenerate();", keeps) < commits,
          "the copy is cropped, drawn, kept to the crop, and drawn again")
    check(re.search(r"try\s*\{\s*KeepToCrop\([^}]*\}\s*catch \(Exception ex\)\s*\{\s*past\.Said\.Add\(",
                    region) is not None,
          "a throw there costs the tidying and is said, never the picture")
    kept = NOTE.body_of(code, "static void KeepToCrop(")
    check("Shorten(plane, copy," in kept and "HeronPicture.BoxReach(cropLow, cropHigh" in kept
          and "Hide(able, copy.HideElements)" in kept and "SetCategoryHidden" not in kept,
          "each grid, level and note is judged by itself, and no category goes whole")
    check(re.search(r"Reach\.Inside\)\s*\{\s*past\.Whole\.Add\(plane\);\s*"
                    r"Put\(past\.Inside, element\);\s*continue;", kept) is not None,
          "one that lies wholly inside the region is left alone")
    check(re.search(r"if \(!plane\.CanBeVisibleInView\(copy\)\) continue;", kept) is not None
          and re.search(r"if \(reach != HeronPicture\.Reach\.Unknown\)\s*\{[^}]*crossing\)\.Add\([^}]*"
                        r"continue;\s*\}\s*\}", kept) is not None,
          "one that is no straight line is judged by its box, and never said to cross unmeasured")
    short = NOTE.body_of(code, "Reach Shorten(")
    check("HeronPicture.Clip(" in NOTE.body_of(code, "Reach ReachOf(") and "ReachOf(" in short and "SetCurveInView(DatumExtentType.ViewSpecific, copy," in short
          and "SetCurveInView(DatumExtentType.Model" not in short,
          "one that crosses is shortened in this view alone, never in the model")
    check("asked.Exists(" in kept and "past.NoBox" in kept and "past.Still" in kept
          and "past.Crossing" in kept,
          "what was asked for stays; what is not drawn, would not go or has no size is noted")
    # NOT ONE DATUM OF A SHARED MODEL: every call that writes to one stands
    # after the rule, in one of two methods, and nowhere else in the file.
    bubbles = NOTE.body_of(code, "static void HideBubbles(")
    writers = r"\.(?:SetDatumExtentType|SetCurveInView|HideBubbleInView|ShowBubbleInView|SetVerticalExtents|" \
              r"Maximize3DExtents|SetLeader|AddLeader|PropagateToViews)\("
    for name, body, rule in (("Shorten", short, "if (!past.DatumsMayBeWritten) return reach;"),
                             ("HideBubbles", bubbles, "if (!past.DatumsMayBeWritten) return;")):
        first = re.search(writers, body)
        check(first is not None and 0 <= body.find(rule) < first.start(),
              "%s writes to no grid or level of a shared model" % name)
    check(len(re.findall(writers, code)) == len(re.findall(writers, short + bubbles)) == 3,
          "and nothing else in the file writes to one")
    check("base(Workshared(doc))" in code and "return doc.IsWorkshared;" in code,
          "and whether it is shared is asked of the model")
    notes_code = NOTE.read(os.path.join(ROOT, "revit", "Heron.Revit.Addin", "HeronRegionNotes.cs")) or ""
    said = NOTE.body_of(notes_code, "List<string> Sentences(")
    check("Crossing this region and not drawn: " in said and "HeronPicture.Counted(Crossing)" in said,
          "a grid that crosses and is not drawn is named in the reply")
    again = NOTE.body_of(code, "static byte[] KeptToRegion(")
    shape = again.find("HeronPicture.SameShape(")
    check(0 <= shape < again.find("ClearLinked(") and re.search(
              r"catch \(Exception ex\)\s*\{\s*past\.SecondFailed = ex\.Message;", again) is not None,
          "grids go by category only when the picture came back stretched, and a throw there "
          "keeps the first picture")
    check(re.search(r"if \(again != null\)\s*\{\s*past\.SecondIsSent\(\);\s*return again;", again) is not None
          and re.search(r"if \(past != null\) past\.SecondIsSent\(\);", exported) is not None
          and code.count("SecondIsSent()") == 2 and "past.Later(" in NOTE.body_of(code, "static bool ClearLinked("),
          "what the second go hid is said only of a picture taken after it")
    for name, body in (("KeepToCrop", kept), ("Shorten", short)):
        check(bool(body) and "uiDoc" not in body and re.search(r"\bview\b", body) is None,
              "%s is given the copy alone, never the view in front" % name)
    check(re.search(r"else if \(past != null\) picture = KeptToRegion\(", exported) is not None
          and "past: past" in region and "past:" not in elements
          and code.count("past: past") == 1,
          "and only a region's picture, which is of the copy, is tidied that way")

    print("\n2c'. row 5b-3110: a 3D view's picture is its crop's or its section box's, not a speck")
    whole = NOTE.body_of(code, "static byte[] Tidied3D(")
    check(re.search(r"else if \(mode == \"\" && view is View3D\)\s*picture = Tidied3D\(", exported) is not None
          and 0 <= exported.find("ExportOnce(") < exported.find("Tidied3D(") < exported.find("HeronPicture.Size("),
          "a named 3D view goes through Tidied3D, after its first export and before its size is read")
    check(0 <= whole.find("HeronPicture.SameShape(picture,") < whole.find("LeavingOut(")
          < whole.find("ExportOnce(") < whole.find("HeronPictureCut.Cut("),
          "one that has its crop's shape is left as it is; else what reaches out is left out of a "
          "copy, that is pictured, and only then is a picture cut")
    check(whole.count("ExportOnce(") == 1 and "HeronDrawnPart.Bigger(" in whole,
          "one more export at most, at a size the rule caps")
    check(re.search(r"if \(!mayCopy\)", whole) is not None and "HeronStop.IsStopped" in exported,
          "with Heron stopped, or in a file that cannot be written, no copy is made")
    leaving = NOTE.body_of(code, "static View3D LeavingOut(")
    check("IsTemporaryHideIsolateActive()" in whole
          and 0 <= leaving.find("view.Duplicate(") < leaving.find("Reaching3D(") < leaving.find("Hide(able, copy.HideElements)")
          < leaving.find("transaction.Commit()"),
          "the copy is made, judged and hidden in one transaction, and a view under a temporary "
          "hide is never copied, as its copy would show more")
    reaching = NOTE.body_of(code, "static List<Element> Reaching3D(")
    check("HeronPicture.BoxReach(" in reaching and "HeronPicture.ReachesOut(" in reaching
          and "SetCurveInView" not in reaching and "Shorten(" not in reaching,
          "HeronPicture decides what reaches out of a crop or a section box, and in a 3D view "
          "nothing is shortened")
    drawn_past = re.search(r"DrawnPast =\s*\{([^}]*)\}", code)
    check(drawn_past is not None and all("OST_" + name in drawn_past.group(1) for name in
                                         ("VolumeOfInterest", "Levels", "Grids")),
          "scope boxes, seen to stretch a picture, are among what is looked for, with levels and grids")
    wide = reaching.find("new FilteredElementCollector(doc)")
    check(wide >= 0 and "DrawnPast" in reaching and "copy.GetCategoryHidden(" in reaching
          and "element.IsHidden(copy)" in reaching,
          "and in the whole model, as a view with a section box does not list what stands outside it; "
          "one the view does not show is passed over")
    check(re.search(r"foreach \(var past in DrawnPast\)[^;]*;[^;]*SwitchedOff\(copy, past\)", leaving) is not None,
          "one Revit will not hide by itself goes with its category, as was seen to work")
    check("OST_VolumeOfInterest" in NOTE.body_of(code, "static void Put("), "and a scope box is told by its name")
    check("notes.AddRange(" in whole and "HeronDrawnPart.Words(" in whole,
          "and what was done is told in the reply's own notes")

    print("\n2d. the modeller's own view is never set: every write is on what Heron made")
    owned = {"OfRegion": "copy", "OfView": None, "KeepToCrop": "copy", "ClearLinked": "copy", "CropTo": "copy",
             "LeavingOut": "copy", "Tidied3D": None, "SwitchedOff": "copy"}
    writes = (r"\b(\w+)\.(?:CropBox|CropBoxActive|Scale|ViewTemplateId|DetailLevel|DisplayStyle)"
              r"\s*=[^=]|\b(\w+)\.(?:HideElements\w*|UnhideElements|SetCategoryHidden|IsolateElements\w*|"
              r"DisableTemporaryViewMode)\b")
    returns = {"CropTo": "void", "KeepToCrop": "void", "ClearLinked": "bool", "LeavingOut": "View3D",
               "Tidied3D": "byte[]", "SwitchedOff": "bool"}
    for name, made in sorted(owned.items()):
        body = NOTE.body_of(code, "static %s %s(" % (returns.get(name, "string"), name))
        on = set(a or b for a, b in re.findall(writes, body))
        check(bool(body) and on <= {made}, "%s sets nothing on the view in front %s"
              % (name, sorted(on - {made}) or ""))
    check(re.search(r"\bActiveView\s*=[^=]|SetElementIds|RequestViewChange|ShowElements", code) is None,
          "no picture moves the active view or the selection")
    for name in ("OfRegion", "OfElements"):
        way = NOTE.body_of(code, "static string %s(" % name)
        threw = way.rfind("catch (Exception ex)")
        check(threw >= 0 and "RollBackAndCheck(group, doc, watch)" in way[threw:]
              and "using (var group = new TransactionGroup(" in way,
              "%s rolls its group back when something throws" % name)
    check(re.search(r"finally\s*\{[^}]*RollBackAndCheck\(group, doc, watch\)", exported) is not None,
          "and so does the export, on every path")

    print("\n3. the reply carries what the server reads")
    for key in ("keptToRegion", "placesUnsure", "pictureNotes", "pictureWidth", "pictureHeight", "fittedOn", "refitFailed", "hiddenCrossing"):
        check('"%s"' % key in raw, "the reply writes `%s`" % key)

    print("\n4. row 5b-2099: a fitted scale in a family, a framed elevation, a side")
    # The request's names and the refusals' codes are strings, which code_only
    # blanks - so these read the method as written.
    capture = NOTE.body_of(raw, "static string Capture(")
    check(re.search(r'Json\.ReadString\(request,\s*"side"\)', capture) is not None
          and "HeronPicture.SideKey(" in capture,
          "the request's `side` is read and written the one way by HeronPicture")
    refuse_alone = capture.find('"side_without_elements"')
    refuse_word = capture.find('"bad_side"')
    first_branch = capture.find("OfRegion(")
    check(0 <= refuse_alone < first_branch and 0 <= refuse_word < first_branch,
          "a side with no ids, and a word that is not a side, are refused before anything "
          "is made")
    check(re.search(r"OfElements\(doc,\s*idText,\s*width,\s*clamped,\s*side\)", capture)
          is not None, "and the side goes to the elements way only")

    made = elements.find("View3D.CreateIsometric(")
    turn = elements.find("LookFrom(view, section, side)")
    fit = elements.find("FitScale(view,")
    regen = elements.find("doc.Regenerate()", made)
    check(0 <= made < turn < regen and 0 <= made < fit < regen,
          "the temporary 3D view is turned and given its scale before Revit draws it")
    check(re.search(r"if\s*\(\s*side\.Length\s*>\s*0\s*\)\s*LookFrom\(", elements) is not None,
          "it is turned only when a side was asked - Revit's own isometric otherwise")
    check(re.search(r"if\s*\(\s*doc\.IsFamilyDocument\s*\)\s*fitScale\s*=\s*FitScale\(view,",
                    elements) is not None,
          "and given a fitted scale in a family only - a project keeps today's picture")
    look = NOTE.body_of(code, "static void LookFrom(")
    check("HeronPicture.SideView(" in look and "SetOrientation(" in look
          and re.search(r"catch\s*\(Autodesk\.Revit\.Exceptions\.ApplicationException\s+ex\)"
                        r"\s*\{\s*throw\s+new\s+InvalidOperationException\(", look) is not None,
          "LookFrom turns the view by HeronPicture's numbers, and a side Revit refuses "
          "ends the picture, said - never a picture from another side")
    scale = NOTE.body_of(code, "static int FitScale(")
    check("HeronPicture.FitScale(" in scale and "MmPerFoot" in scale
          and re.search(r"catch\s*\(Autodesk\.Revit\.Exceptions\.ApplicationException\)\s*\{\s*return\s+0;",
                        scale) is not None,
          "FitScale asks HeronPicture in mm, and a scale Revit refuses costs the scale, "
          "never the picture")

    region = NOTE.body_of(code, "static string OfRegion(")
    check(re.search(r"plan\s*\|\|\s*view\s+is\s+ViewSection", region) is not None,
          "a region is taken of a plan, an elevation or a section")
    check(re.search(r"if\s*\(\s*corners\s*!=\s*null\s*&&\s*!plan\s*\)", region) is not None,
          "a box in mm is refused for anything but a plan")
    crop = region.find("CropTo(copy,")
    fitted = region.find("FitScale(copy,")
    check(0 <= crop < fitted
          and re.search(r"if\s*\(\s*doc\.IsFamilyDocument\s*\)\s*\{[^}]*FitScale\(copy,", region)
          is not None,
          "a region's copy is given a fitted scale after its crop, in a family only")
    cropto = NOTE.body_of(code, "static void CropTo(")
    check(re.search(r"foreach\s*\(var\s+z\s+in\s+new\[\]\s*\{\s*low\.Z,\s*high\.Z\s*\}\)", cropto)
          is not None,
          "the crop takes in all eight corners, so an elevation's crop holds the height")
    for key in ("fitScale", "side"):
        check('"%s"' % key in raw, "the reply writes `%s`" % key)

    print("\n4b. a picture follows the pinned model, never the window in front (Constitution 12b)")
    pin_at = capture.find("RevitPinnedModel.NotInFront(app, request,")
    expect_at = capture.find("RevitPinnedModel.OtherProject(app, doc, request,")
    branch_at = capture.find("OfRegion(")
    check(0 <= pin_at < expect_at < branch_at,
          "Capture asks which model the request names BEFORE the project-key guard and "
          "before any picture is made")
    check(re.search(r"if\s*\(\s*pinRefusal\s*!=\s*null\s*\)\s*return\s+pinRefusal\s*;", capture)
          is not None, "and a refusal ends the call there")
    # ONE HELPER, for the picture and for every list since row 5b-2389.
    pinned = NOTE.read(PINNED) or ""
    refusal = NOTE.body_of(pinned, "static string Refused(")
    check(bool(refusal), "RevitPinnedModel is there")
    check(re.search(r'Json\.ReadString\(request,\s*"document"\)', refusal) is not None
          and re.search(r'Json\.ReadString\(request,\s*"documentPath"\)', refusal) is not None,
          "it reads the request's `document` and `documentPath`, the keys a write is aimed by")
    rule_text = NOTE.body_of(NOTE.read(PICTURE) or "", "static string Refusal(")
    check("HeronPicture.Refusal(" in refusal and "HeronPicture.BehindSentence)" in capture
          and "Pinned(title, path, open, out found, id)" in rule_text
          and '"document_not_in_front"' in rule_text and '"no_such_document"' in rule_text
          and '"ambiguous_document"' in rule_text,
          "HeronPicture decides where the pinned model stands; behind, missing and "
          "ambiguous are each refused with a code the server already knows")
    check("IsLinked" in refusal, "a link is never taken for the pinned model")

    note = NOTE.read(PICTURE)
    check(note is not None, "HeronPicture.cs is there")
    check(note is not None and "Autodesk" not in NOTE.code_only(note),
          "and names no Autodesk type, so a host can link it without Revit")


def rule():
    print("\n5. the rules themselves, built and run without Revit")
    tfm = NOTE._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND")
        print("  a runtime can run. Linux: apt-get install -y dotnet-sdk-10.0")
        return COULD_NOT_RUN

    out_dir = "bin/x64/Debug-%s/" % tfm
    built = subprocess.run(
        ["dotnet", "build", HOST, "-p:RevitVersion=2024", "-p:HeronTfm=%s" % tfm,
         "-p:OutputPath=%s" % out_dir, "--nologo", "-v", "q"],
        stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    if built.returncode != 0:
        check(False, "the host builds for %s" % tfm)
        for line in (built.stdout or b"").decode("utf-8", "replace").splitlines()[-20:]:
            print("    %s" % line)
        return 1

    dll = os.path.join(HOST, out_dir, "Heron.Picture.TestHost.dll")
    ran = subprocess.run(["dotnet", dll], stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    for line in (ran.stdout or b"").decode("utf-8", "replace").splitlines():
        print("  " + line)
    check(ran.returncode == 0, "the host's own checks pass (exit %d)" % ran.returncode)
    return 0


def main():
    wiring()
    host = rule()

    print()
    if FAILURES:
        print("FAILED  %d check(s)" % len(FAILURES))
        for line in FAILURES:
            print("  - %s" % line)
        return 1
    if host == COULD_NOT_RUN:
        print("COULD NOT RUN - the wiring passed and the rules were not run. Exit 3,")
        print("which is NOT a pass.")
        return COULD_NOT_RUN
    print("PASS    a picture's longest side is the width asked, and a family's frame is its parts")
    return 0


if __name__ == "__main__":
    sys.exit(main())
