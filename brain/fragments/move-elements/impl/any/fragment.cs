// NOT STANDALONE. Assumes `doc`, `elements`, `offset`, `toPoint` and
// `stackOnOnePoint` are in scope, and leaves `moved`, `partly`, `blocked`,
// `unverified`, `movedIds`, `notAtPoint`, `noLocationPoint`,
// `notModelElements`, `tagsNotMoved`, `textNotMoved`, `pinned`, `heldInGroup`
// `refused` and `findings` behind.
//
// VERSION 15 (2026-12-28, row 5b-2880) - ONLY A GROUP MEMBER IS A REFUSAL HERE TOO.
// Seen on Revit 2024: handed one wall in a group, this named the group under NOTHING
// CHANGED, where ROTATE_ELEMENTS said REFUSED of the same wall. `refused` says it when
// nothing moved and what was handed in is held by a group, pinned, or refused by
// Revit - and when the asking itself is turned down: no offset, a mistyped id, no
// point. What moves is unchanged.
// AND A HEIGHT THAT WAS NOT CHANGED IS SAID. Seen on Revit 2024: a wall asked up 100
// "did not move", with no reason. A wall stands on its level and its Base Offset lifts
// it, so a wall is now read by the two, and one that kept its height is named with the
// offsets to set - REFUSED when that was the whole move, and said beside the part that
// was done when it was asked across and up. The offsets are not written here: doors,
// windows and what is joined to the wall do not all follow them.
//
// VERSION 12 (2026-12-27) - A MEMBER OF A GROUP WAS CALLED PINNED. Revit 2024
// reads Pinned as true on a wall and on a floor in a group, so version 11 sent
// the modeller to unpin what is not pinned. The group is asked first; such an
// element is in `heldInGroup`, not in `pinned`. What moves is unchanged.
//
// VERSION 13 (2026-12-27) - ROW 5b-2445. WHEN NOTHING MOVED, NOTHING IS KEPT. A
// desk that cannot leave its level was asked up 40 mm: Revit took the move,
// moved nothing and threw nothing, but counted the desk as changed, so an answer
// of "0 moved, 1 did not move" opened KEPT. The moves are made in a step of
// their own; when not one element left its place, that step is rolled back and
// the answer says so. When one did move, all is as before.
//
// VERSION 11 (2026-12-21) - ROW 5b-2312 (issue #2085). TO A POINT, TEXT IS NAMED
// AS TEXT. A text note or a label was counted in `noLocationPoint` and called
// "positioned by a curve, or a family form", which it is not, and no tool was
// named. It is now in `textNotMoved`, with MOVE_ANNOTATION, the card that puts
// a text note at a point; a label no card puts at a point yet, and the answer
// says so and that an offset moves it. What moves is unchanged.
//
// VERSION 10 (2026-12-20) - THREE GAPS MET IN A TITLE BLOCK FAMILY, Revit 2024:
//   ROW 5b-2311: a LABEL (a TextElement with a label type, no category) was
//   refused as a mistyped id. In a family a TextElement is now let through
//   like a form or a line; the no-category refusal is otherwise unchanged.
//   ROW 5b-2307: every TEXT NOTE moved came back "could not be read back".
//   `probe` now reads a text note's or a label's position, TextElement.Coord.
//   ROW 5b-2308: an offset under 1 mm was refused as zero - one 1 mm value did
//   four jobs. Now a move is refused only under `smallestMove` (0.01 mm), and
//   the read-back compares with `tolerance`, a tenth of the move and never
//   more than 1 mm, so a 0.5 mm nudge is checked against 0.05 mm. To a point
//   still arrives within 1 mm (`pointTolerance`), as before.
//
// VERSION 9 (2026-12-04) - ROW 5b-2166 (issue #1766), Revit 2020. ONE PINNED
// ELEMENT TOOK THE WHOLE MOVE DOWN. A pinned Revit link handed in with an
// offset was moved by MoveElement without a throw, and Revit refused it only
// when the job was committed - "Can't move pinned element." - so Heron
// rolled every element back. Each element is now asked whether it is pinned
// BEFORE it is moved: a pinned one is not moved, it is in `blocked` and in
// `pinned`, and named in one sentence with the way to unpin it; the rest
// still move. By an offset; and to a point for an element that has a
// location point - a link has none, so at a point it is in `noLocationPoint`
// as before and never tried.
//
// VERSION 8 (2026-12-03) - ROW 5b-2150 (issue #1727), Revit 2020. In a
// family, two extrusions inside a model group did not move 100 mm sideways,
// and version 6 blamed a lock to a reference plane - nothing was locked; the
// same move on a copy saved before the group was made moved both. In a family,
// a blocked element that is a member of a model group is now named with its
// group (id and name) and told to ungroup it or move the whole group, IN
// PLACE OF the lock or sketch-plane reason. What moves is unchanged.
//
// VERSION 7 (2026-12-03) - THREE ANSWERS OF THE OWNER'S ON ISSUE #917, each a
// read or a name, none a change to what moves:
//   ROW 5b-1126: a Revit link or an import moved by an offset is read back by
//   its transform's origin. Its Location says nothing, so version 6 moved a
//   link 5000 mm and answered "moved 0, unverified 1" - and a modeller told
//   "moved 0" moves it again.
//   ROW 5b-1828: an elevation marker is read back by its box in a plan view
//   it shows in - the first plan, not a template, where Revit gives it a box,
//   chosen before the move and used again after. It has no location and no
//   box in the model, so version 6 called every one "could not be read back".
//   Whether Revit gives the marker a box in a plan is NEEDS REAL REVIT.
//   ROW 5b-1800: to a point, a tag is named in `tagsNotMoved` with
//   MOVE_ANNOTATION, the card that puts a tag at a point by its head - never
//   counted in `noLocationPoint` and called "positioned by a curve". One tool
//   for each job: annotation to MOVE_ANNOTATION, model elements here.
//
// VERSION 6 (2026-12-01) - ROW 5b-2054 (issue #1445), Revit 2020. In a family,
// free extrusions sketched on Ref. Level moved sideways but not up, and the
// answer said only "2 did not move". A family form that did not move now gets
// a finding with the likely reason - held to the plane it is sketched on, or
// locked to a reference plane - and the next step: its own start and end in
// Properties, or a move of that plane. Said as LIKELY: the Revit rule is not
// confirmed. What moves is unchanged; making this card do the lift itself is
// the owner's question (docs/OPEN-QUESTIONS.md), not built.
//
// VERSION 5 (2026-11-26) - ROW 5b-2069 (issue #1479), Revit 2020. Six
// sprinklers handed in with offset 0,0,0 came back `moved 6` and "6 moved the
// whole offset" while `movedIds` was empty - version 4 counted every element
// as moved when asked to move it by nothing. A zero offset with no point is
// now REFUSED before anything is attempted, in a plain sentence, moved 0 -
// the rule the add-in's own move already keeps ("Moving something by zero
// would change nothing") and ROTATE_ELEMENTS keeps for a zero turn.
//
// VERSION 4 (2026-11-26) - ROW 5b-2046, a family on Revit 2020. Version 3's
// no-category refusal caught every FORM in a family document - an extrusion
// or blend in the Family Editor can have no category of its own - so a fan
// body could not be lifted at all. In a family document a GenericForm or a
// CurveElement (model or symbolic line) is now accepted though it has no
// category. Types and families are refused everywhere, as before. A form has
// no location point or curve, so it is read before and after by its model box.
//
// VERSION 3 (2026-11-16) - TWO FIELD DEFECTS FROM ISSUE #853, villa 2,
// Revit 2024:
//
//   A TYPE, A FAMILY OR AN ELEMENT WITH NO CATEGORY IS REFUSED BEFORE
//   ANYTHING MOVES (row 5b-1707). The add-in binds a typed id against types
//   and non-types alike, so `1609101` typed for `1594101` bound a
//   `(no category)` "Bench" and version 2 "moved" it into `unverified`. Such
//   a thing is never what "move these" means - it has no place in the model
//   to move from - so one of them in the list is a wrong id, and the whole
//   call stops with its id named in `notModelElements`. Refused in THIS card,
//   not in the binder: the binder serves every card that takes typed ids, and
//   some take types on purpose.
//
//   A TAG IS READ BY ITS HEAD (row 5b-1733). A tag has no Location and an
//   annotation has no model box, so every tag moved by version 2 came back
//   "could not be read back". `probe` now reads `TagHeadPosition` first for
//   an IndependentTag or a room, space or area tag (SpatialElementTag), so a
//   moved tag is checked like any other element.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). `offset` is in internal FEET,
// converted by the add-in; `toPoint` is MILLIMETRES, converted below (D-71).
//
// VERSION 2 (2026-11-01) - MOVE_ELEMENTS_TO_POINT MERGED IN. As well as by an
// offset, an element can now be put AT A POINT: `toPoint` "x,y,z" in
// millimetres, and each element's offset is worked out from ITS OWN location
// point, here, where the element is already in hand - so the subtraction
// cannot go stale between two calls. What that card had, and its two rules
// made safer:
//
//   AN ELEMENT POSITIONED BY A CURVE IS COUNTED, NOT MOVED. A wall, a duct, a
//   line has no single point - its start, end and middle are three answers -
//   so it is named in `noLocationPoint` rather than moved by a number nobody
//   chose.
//
//   SEVERAL ELEMENTS TO ONE POINT IS REFUSED UNLESS THE CALLER SAYS SO.
//   Putting two elements at one coordinate stacks them - a duplicate that
//   looks right on screen and schedules twice. More than one element with a
//   location point and `stackOnOnePoint` not true refuses the call before
//   anything moves. MOVE_ELEMENTS_TO_POINT moved them all and said nothing.
//
//   REGENERATE BEFORE READING BACK. MOVE_ELEMENTS_TO_POINT read each position
//   straight after the move; this card's own rule - positions do not update
//   until the document regenerates - is the safer one, and holds here too.
//   One that is not within a millimetre of the point is in `notAtPoint`.
//
// An offset and a point together are refused: two answers to "where to".
//
// WHY THIS FRAGMENT IS MOSTLY A COMPARISON.
//
// Revit's move call RETURNS NORMALLY AND MOVES NOTHING when an element cannot
// be moved. No exception, no return value, no warning. The case that actually
// reaches here is a member of a GROUP: it is not pinned, so every filter that
// looks for pinning lets it through, and then it silently stays put.
//
// Counting "it did not throw" as "it moved" reports a clean success for
// elements that have not shifted a millimetre. That was found by running the
// code against a real model, not by reading it - which is the point, because
// reading it looks fine.
//
// So the only evidence used here is the position itself, read before and read
// again after. FOUR outcomes, kept apart because a user needs a different
// answer to each:
//
//   moved       it is where it was asked to be
//   partly      it moved, but not the whole way - held by a host or an
//               attachment. Legitimate, and NOT a failure
//   blocked     it did not move at all, and Revit reported no error
//   unverified  its position could not be read either side, so this fragment
//               will not claim either way
//
// `blocked` and `unverified` carry IDS rather than counts. "Three did not move"
// is a fact nobody can act on; the ids are what a person selects in Revit to go
// and look at.
//
// WHAT MOVED IS NEVER ROLLED BACK HERE. A blocked element is a fact to report, and
// undoing the ones that DID move because one did not would be its own surprise.
// Whether the whole operation should fail is the caller's decision, made with
// these four numbers in front of it.

// VERSION 7 (row 5b-1828): the plan view an elevation marker is read in,
// chosen once for each marker before the move and kept for the read after,
// so both readings are taken in the same view.
var markerViews = new Dictionary<ElementId, View>();
Func<ElevationMarker, XYZ> markerAt = marker =>
{
    View chosen;
    if (!markerViews.TryGetValue(marker.Id, out chosen))
    {
        chosen = null;
        foreach (var plan in new FilteredElementCollector(doc).OfClass(typeof(ViewPlan)).Cast<ViewPlan>())
        {
            if (plan == null || plan.IsTemplate) continue;
            BoundingBoxXYZ seen = null;
            try { seen = marker.get_BoundingBox(plan); } catch { seen = null; }
            if (seen != null) { chosen = plan; break; }
        }
        markerViews[marker.Id] = chosen;
    }
    if (chosen == null) return null;
    try
    {
        var box = marker.get_BoundingBox(chosen);
        return box == null ? null : (box.Min + box.Max) * 0.5;
    }
    catch { return null; }
};

// VERSION 15 (row 5b-2880): where a wall stands - its base level and its Base Offset.
// Null for anything that is not a wall, or when Revit will not say.
Func<Element, double?> wallFoot = e =>
{
    if (!(e is Wall)) return null;
    try
    {
        var level = doc.GetElement(e.get_Parameter(BuiltInParameter.WALL_BASE_CONSTRAINT).AsElementId()) as Level;
        return level == null ? (double?)null
            : level.ProjectElevation + e.get_Parameter(BuiltInParameter.WALL_BASE_OFFSET).AsDouble();
    }
    catch (Exception) { return null; }
};

Func<Element, XYZ> probe = e =>
{
    if (e == null) return null;

    // VERSION 3 (row 5b-1733): a tag's position is its HEAD - it has no
    // Location, and an annotation has no box outside its own view.
    var independentTag = e as IndependentTag;
    if (independentTag != null) { try { return independentTag.TagHeadPosition; } catch { return null; } }
    var spatialTag = e as SpatialElementTag;
    if (spatialTag != null) { try { return spatialTag.TagHeadPosition; } catch { return null; } }

    // VERSION 10 (row 5b-2307): a text note's or a label's position is its
    // Coord - it has no LocationPoint, and no box outside its own view, so
    // version 9 called every text note moved "could not be read back".
    var text = e as TextElement;
    if (text != null) { try { return text.Coord; } catch { return null; } }

    // VERSION 7 (row 5b-1126): a Revit link or an import is placed by its
    // TRANSFORM - its Location says nothing, so a link moved 5000 mm read back
    // as "could not be read" and the answer said moved 0. Its origin is read
    // before and after like any other position.
    if (e is RevitLinkInstance || e is ImportInstance)
    {
        try { return ((Instance)e).GetTotalTransform().Origin; } catch { return null; }
    }

    // VERSION 7 (row 5b-1828): an elevation marker has no location and no box
    // in the model; it is read by its box in a plan view it shows in.
    var marker = e as ElevationMarker;
    if (marker != null) return markerAt(marker);

    var point = e.Location as LocationPoint;
    if (point != null) return point.Point;

    // A duct or pipe keeps its position as a curve. The midpoint is stable
    // under a translation, which is all this is used for.
    var curve = e.Location as LocationCurve;
    if (curve != null && curve.Curve != null)
    {
        var middle = curve.Curve.Evaluate(0.5, true);
        var foot = wallFoot(e);   // VERSION 15: a wall's line does not say how high it stands
        return foot == null ? middle : new XYZ(middle.X, middle.Y, foot.Value);
    }

    try
    {
        var box = e.get_BoundingBox(null);
        if (box != null) return (box.Min + box.Max) * 0.5;
    }
    catch
    {
        // An element with no geometry in the current view. Not knowing where
        // something is is an ordinary outcome, and it is reported as one.
    }
    return null;
};

// VERSION 10 (row 5b-2308): THREE VALUES, WHERE VERSION 9 HAD ONE.
// Version 9's one value - a millimetre - refused every offset under 1 mm as
// zero, and a title block needs 0.25 to 0.5 mm nudges. Lowering only the
// refusal would have called a 0.5 mm move that worked `blocked`, so:
//   smallestMove    0.01 mm - an offset shorter than this is refused as zero.
//                   No decision sets a floor; the add-in's own move takes
//                   0.001 mm, and 0.01 mm is still far above coordinate noise.
//   tolerance       the read-back of a move by an offset: a tenth of the move,
//                   never more than 1 mm - so a move of 10 mm or more is read
//                   exactly as version 9 read it, and a 0.5 mm move against
//                   0.05 mm, always smaller than the move itself.
//   pointTolerance  to a point, "arrived" is still within 1 mm - unchanged.
var smallestMove = 0.01 / 304.8;
var pointTolerance = 1.0 / 304.8;
var askedLength = offset == null ? 0.0 : offset.GetLength();
var tolerance = Math.Min(pointTolerance, askedLength / 10.0);

// VERSION 13 (row 5b-2445): under this, an element has not left its place.
var stoodStill = 1e-6;
var leftPlaces = 0;
var nothingLeft = false;
const string NothingKept = "Nothing moved, so nothing was kept - the model is as it was";

var moved = 0;
var partly = 0;
var blocked = new List<ElementId>();
var unverified = new List<ElementId>();
// VERSION 2, from MOVE_ELEMENTS_TO_POINT.
var movedIds = new List<ElementId>();
var notAtPoint = new List<ElementId>();
var noLocationPoint = new List<ElementId>();
var findings = new List<string>();
var refused = "";   // VERSION 15: why not one was moved, when they were turned down
// VERSION 14 (row 5b-2811): AN ERROR FROM REVIT IS NOT PROOF THAT IT DID NOT MOVE.
// Revit 2024 raises one from another call and moves the thing all the same (row
// 5b-2185), so one that raised an error is read back like the rest.
Action<ElementId, Exception> noteError;   // Revit raised this on it
Func<ElementId, bool, bool> readAfterError;   // it raised one, and it left its place or did not
Action sayErrors;
{
    var raised = new Dictionary<ElementId, string>();
    var went = new List<string>();
    var stayed = new List<string>();
    noteError = (id, ex) => raised[id] = (ex.Message ?? "").Split('\n')[0].Trim().TrimEnd('.');
    readAfterError = (id, left) =>
    {
        if (!raised.ContainsKey(id)) return false;
        (left ? went : stayed).Add("id " + id + ": " + raised[id]);
        return true;
    };
    Func<List<string>, string> firstTen = all => string.Join("; ", all.Take(10))
        + (all.Count > 10 ? "; and " + (all.Count - 10) + " more" : "");
    sayErrors = () =>
    {
        if (stayed.Count > 0) refused = "Revit would not move " + stayed.Count + " (" + firstTen(stayed) + ")";
        if (went.Count > 0)
            findings.Add("Revit raised an error on " + went.Count + " and moved it all the same, read back - " + firstTen(went));
        if (stayed.Count > 0)
            findings.Add("Revit would not move " + stayed.Count + ", read back where it was - " + firstTen(stayed));
    };
}
// VERSION 3 (row 5b-1707). What was handed in that is not an element of the
// model - a type, a family, or anything with no category.
var notModelElements = new List<ElementId>();
// VERSION 7 (row 5b-1800), to a point: the tags handed in. A tag has no
// location point - it is put at a point by its head, which MOVE_ANNOTATION
// does - so it is named here, never moved, and never called a curve.
var tagsNotMoved = new List<ElementId>();
// VERSION 11 (row 5b-2312), to a point: the text notes and labels handed in.
// Given and not moved; the finding names the tool for each.
var textNotMoved = new List<ElementId>();
var labelsNotMoved = 0;
// VERSION 9 (row 5b-2166): pinned elements, never moved. Asked before the
// move, because Revit refuses a pinned element only at commit, after this
// script has finished, and that refusal rolls back every other element too.
var pinned = new List<ElementId>();
Func<Element, bool> isPinned = element =>
{
    if (element == null) return false;
    try { return element.Pinned; }
    catch (Exception) { return false; }   // an element that cannot say is tried as before
};
// VERSION 12: pinned only because a group holds it. One in a group that does not
// read as pinned is tried, as before.
var heldInGroup = new List<ElementId>();
Func<Element, bool> isHeldByItsGroup = element =>
    isPinned(element) && element.GroupId != null && !element.GroupId.Equals(ElementId.InvalidElementId);
// VERSION 4 (row 5b-2046): IN A FAMILY DOCUMENT A FORM OR A LINE IS AN
// ELEMENT TO MOVE, EVEN WITH NO CATEGORY. In the Family Editor an extrusion,
// blend, sweep, revolution or swept blend (a GenericForm) can read Category
// null, and version 3 refused all 31 forms of a fan body as mistyped ids
// (Revit 2020, 2026-11-26). A form or a model or symbolic line (a
// CurveElement) is let through there and nowhere else; a type and a family
// are still refused in every document, and any other element with no
// category is still a wrong id.
// VERSION 10 (row 5b-2311): a LABEL too. In a title block family on Revit
// 2024 a label - a TextElement with a label type - read Category empty and was
// refused as a mistyped id; MoveElement moves it like a text note. A
// TextElement is let through in a family document only, like a form or a
// line; a sketch or a sketch plane with no category is still refused (QS6).
var inFamily = doc.IsFamilyDocument;
foreach (var element in elements)
{
    if (element == null) continue;
    if (element is ElementType || element is Family)
        notModelElements.Add(element.Id);
    else if (element.Category == null
             && !(inFamily && (element is GenericForm || element is CurveElement || element is TextElement)))
        notModelElements.Add(element.Id);
}

// THE POINT, IF ONE WAS ASKED FOR - three real numbers in millimetres inside
// 100 km, the add-in's own bound for a point, to feet.
var pointWord = (toPoint ?? "").Trim();
var toAPoint = pointWord.Length > 0 && !string.Equals(pointWord, "none", StringComparison.OrdinalIgnoreCase);
XYZ target = null;
string stop = null;
if (notModelElements.Count > 0)
{
    var named = notModelElements.Take(10).Select(id => id.ToString()).ToArray();
    stop = string.Format("{0} of the {1} element(s) handed in are not elements of the model - a type, a family "
        + "or something with no category (id {2}{3}) - so an id is probably mistyped. Nothing was moved. Check "
        + "the ids, or select the elements in Revit and ask again", notModelElements.Count, elements.Count,
        string.Join(", ", named), notModelElements.Count > named.Length ? ", ..." : "");
}
else if (toAPoint)
{
    var parts = pointWord.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
    var values = new double[3];
    var ok = parts.Length == 3;
    for (var i = 0; ok && i < 3; i++)
    {
        ok = double.TryParse(parts[i].Trim(), System.Globalization.NumberStyles.Float,
                             System.Globalization.CultureInfo.InvariantCulture, out values[i])
             && !double.IsNaN(values[i]) && !double.IsInfinity(values[i]) && Math.Abs(values[i]) <= 100000000.0;
    }
    if (!ok)
        stop = "\"" + pointWord + "\" is not a point - three numbers in MILLIMETRES, \"12400, 8600, 3000\". "
            + "Nothing was moved";
    else if (askedLength >= smallestMove)
        stop = "An offset AND a point were both given - two answers to where. Give the point to put the "
            + "elements AT it, or the offset to shift them BY it. Nothing was moved";
    else
        target = new XYZ(values[0] / 304.8, values[1] / 304.8, values[2] / 304.8);
}
else if (askedLength < smallestMove)
{
    // VERSION 5 (row 5b-2069): a move by nothing is refused, never counted.
    // VERSION 10 (row 5b-2308): "nothing" is under 0.01 mm, no longer under
    // a millimetre - a 0.5 mm nudge is a move.
    stop = "The offset is zero - under 0.01 mm in every direction - so there is nothing to move. "
        + "Nothing was moved. Say how far and which way (\"0,0,200\" is 200 mm up), or give the point to put "
        + "the elements at";
}

if (notModelElements.Count > 0)
{
    // VERSION 3 (row 5b-1707): refused before anything moved.
    findings.Add(stop);
}
else if (stop != null && !toAPoint)
{
    // VERSION 5 (row 5b-2069): a zero offset, refused before anything moved.
    findings.Add(stop);
}
else if (stop != null || toAPoint)
{
    // ------------------------------------------------------------------
    // VERSION 2: TO A POINT.
    // ------------------------------------------------------------------
    var placed = new List<Element>();
    if (stop == null)
    {
        foreach (var element in elements)
        {
            if (element == null) continue;
            if (element.Location is LocationPoint) placed.Add(element);
            else if (element is IndependentTag || element is SpatialElementTag) tagsNotMoved.Add(element.Id);
            else if (element is TextElement)
            {
                textNotMoved.Add(element.Id);
                if (!(element is TextNote)) labelsNotMoved++;
            }
            else noLocationPoint.Add(element.Id);
        }
        if (placed.Count > 1 && !stackOnOnePoint)
            stop = string.Format("{0} elements would all be put at ONE point, stacked on each other - a "
                + "duplicate that looks right on screen and schedules twice. Say stackOnOnePoint true if "
                + "that is meant, or move them by an offset instead. Nothing was moved", placed.Count);
    }

    if (stop != null)
    {
        findings.Add(stop);
        noLocationPoint.Clear();
        tagsNotMoved.Clear();
        textNotMoved.Clear();
    }
    else
    {
        var shifted = new List<Element>();
        var startedAt = new Dictionary<ElementId, XYZ>();
        // VERSION 13: a step of its own, kept only when something left its place.
        using (var attempt = new SubTransaction(doc))
        {
        attempt.Start();
        foreach (var element in placed)
        {
            var from = ((LocationPoint)element.Location).Point;
            var shift = target - from;
            if (shift.GetLength() < pointTolerance) continue;   // already there - read back below
            // VERSION 9 (row 5b-2166): a pinned element is not moved.
            if (isHeldByItsGroup(element)) { heldInGroup.Add(element.Id); blocked.Add(element.Id); continue; }
            if (isPinned(element)) { pinned.Add(element.Id); blocked.Add(element.Id); continue; }
            shifted.Add(element);
            startedAt[element.Id] = from;
            try { ElementTransformUtils.MoveElement(doc, element.Id, shift); }
            catch (Exception ex) { noteError(element.Id, ex); }
        }

        // Positions do not update until the document regenerates.
        doc.Regenerate();

        var leftItsPlace = false;
        foreach (var element in shifted)
        {
            var here = element.Location as LocationPoint;
            if (here == null || here.Point.DistanceTo(startedAt[element.Id]) > stoodStill)
            {
                leftItsPlace = true;
                readAfterError(element.Id, true);
            }
            // Revit refused the move outright - and it reads back where it was.
            else if (readAfterError(element.Id, false)) blocked.Add(element.Id);
        }
        if (shifted.Count > 0 && !leftItsPlace) { attempt.RollBack(); nothingLeft = true; }
        else attempt.Commit();
        }

        foreach (var element in placed)
        {
            var after = element.Location as LocationPoint;
            if (after != null && after.Point.DistanceTo(target) < pointTolerance)
            {
                moved++;
                movedIds.Add(element.Id);
            }
            else notAtPoint.Add(element.Id);
        }

        findings.Add(string.Format(
            "{0} are now at the point, {1} did not arrive ({2} of them Revit would not move at all - a "
            + "constraint, a group or a pin holds them), {3} have no location point - positioned by a curve, "
            + "or a family form, which has no location at all - and have no single answer to this",
            moved, notAtPoint.Count, blocked.Count, noLocationPoint.Count));
        if (nothingLeft) findings.Add(NothingKept);
        sayErrors();
        // VERSION 7 (row 5b-1800): a tag is named as a tag, with the card
        // that puts one at a point.
        if (tagsNotMoved.Count > 0)
        {
            var shownTags = tagsNotMoved.Take(10).Select(id => id.ToString()).ToArray();
            findings.Add(string.Format("{0} tag(s) were not moved (id {1}{2}) - a tag has no location point; it is "
                + "put at a point by its head. MOVE_ANNOTATION puts a tag at a point", tagsNotMoved.Count,
                string.Join(", ", shownTags), tagsNotMoved.Count > shownTags.Length ? ", ..." : ""));
        }
        // VERSION 11 (row 5b-2312): text is named as text, never as a curve.
        if (textNotMoved.Count > 0)
        {
            var shownText = textNotMoved.Take(10).Select(id => id.ToString()).ToArray();
            var notes = textNotMoved.Count - labelsNotMoved;
            findings.Add(string.Format("{0} text note(s) and {1} label(s) were not moved (id {2}{3}) - text has no "
                + "location point.{4}{5}", notes, labelsNotMoved, string.Join(", ", shownText),
                textNotMoved.Count > shownText.Length ? ", ..." : "",
                notes > 0 ? " MOVE_ANNOTATION puts a text note at a point." : "",
                labelsNotMoved > 0 ? " No tool puts a label at a point yet - move it by an offset here." : ""));
        }
    }
}
else
{
var before = new Dictionary<ElementId, XYZ>();
foreach (var element in elements)
{
    var at = probe(element);
    if (at != null) before[element.Id] = at;
}

var overshot = 0;
// VERSION 15: the part of the offset that goes up or down, and what kept its height.
Action<Element, XYZ, XYZ> noteHeight;   // the element, where it was, where it is
Func<string> wallsThatStayed;           // for `refused`: empty when there is none
{
    var wallsLeft = new List<string>();
    var othersLeft = new List<ElementId>();
    Func<double, string> millimetres = feet => Math.Round(feet * 304.8, 1)
        .ToString(System.Globalization.CultureInfo.InvariantCulture) + " mm";
    noteHeight = (element, was, now) =>
    {
        var rose = now.Z - was.Z;
        var across = new XYZ(now.X - was.X - offset.X, now.Y - was.Y - offset.Y, 0).GetLength();
        // Only where Revit did the rest of the move and left the height alone.
        if (Math.Abs(offset.Z) < smallestMove || Math.Abs(rose) > stoodStill || across > tolerance) return;
        if (!(element is Wall)) { othersLeft.Add(element.Id); return; }
        var line = "id " + element.Id;
        try
        {
            var baseOffset = element.get_Parameter(BuiltInParameter.WALL_BASE_OFFSET).AsDouble();
            line += ": Base Offset " + millimetres(baseOffset) + " to " + millimetres(baseOffset + offset.Z);
            var top = doc.GetElement(element.get_Parameter(BuiltInParameter.WALL_HEIGHT_TYPE).AsElementId());
            var topOffset = element.get_Parameter(BuiltInParameter.WALL_TOP_OFFSET).AsDouble();
            if (top != null)
                line += ", and Top Offset " + millimetres(topOffset) + " to " + millimetres(topOffset + offset.Z)
                    + " (its top is tied to '" + top.Name + "')";
        }
        catch (Exception) { }   // the offsets would not read: the wall is still named
        wallsLeft.Add(line);
    };
    wallsThatStayed = () =>
    {
        if (othersLeft.Count > 0 && !inFamily)
            findings.Add(string.Format("{0} kept their HEIGHT (id {1}{2}): the {3} up or down was not done. The level, host "
                + "or work plane of each most likely holds it - look for an offset in its Properties", othersLeft.Count,
                string.Join(", ", othersLeft.Take(10)), othersLeft.Count > 10 ? ", ..." : "", millimetres(Math.Abs(offset.Z))));
        if (wallsLeft.Count == 0) return "";
        findings.Add(string.Format("{0} wall(s) kept their HEIGHT: the {1} up or down was not done. A wall stands on its "
            + "level, and its Base Offset lifts or lowers it. To do it, set {2}{3}. WRITE_ELEMENT_PARAMETERS sets them, or "
            + "do it in Properties", wallsLeft.Count, millimetres(Math.Abs(offset.Z)), string.Join("; ", wallsLeft.Take(10)),
            wallsLeft.Count > 10 ? "; and " + (wallsLeft.Count - 10) + " more" : ""));
        return wallsLeft.Count + " wall(s) whose height is the Base Offset";
    };
}
// VERSION 13: a step of its own, kept only when something left its place.
using (var attempt = new SubTransaction(doc))
{
attempt.Start();
var attempted = new List<Element>();
foreach (var element in elements)
{
    // VERSION 9 (row 5b-2166): a pinned element is not moved.
    if (isHeldByItsGroup(element)) { heldInGroup.Add(element.Id); blocked.Add(element.Id); continue; }
    if (isPinned(element)) { pinned.Add(element.Id); blocked.Add(element.Id); continue; }
    attempted.Add(element);
    // Some hosted and system elements refuse to be moved at all, and that IS an
    // exception, unlike the silent case above. It is read back like the rest.
    try { ElementTransformUtils.MoveElement(doc, element.Id, offset); }
    catch (Exception ex) { noteError(element.Id, ex); }
}

// Positions do not update until the document regenerates, so a comparison
// before this would measure each element against itself and pass every time.
doc.Regenerate();

// A zero offset never reaches here - it is refused above (version 5, row
// 5b-2069). Version 4 counted every element as moved when asked for zero, so
// `moved` said 6 while `movedIds` was empty.
foreach (var element in attempted)
{
    XYZ was;
    var now = probe(element);
    if (now == null || !before.TryGetValue(element.Id, out was))
    {
        unverified.Add(element.Id);
        continue;
    }

    if (now.DistanceTo(was) > stoodStill) leftPlaces++;
    if (!readAfterError(element.Id, now.DistanceTo(was) > stoodStill)) noteHeight(element, was, now);
    if (now.DistanceTo(was) < tolerance) blocked.Add(element.Id);
    // VERSION 3: FURTHER than asked is not "part of it". A tag handed in with
    // its own element can travel with that element AND by itself - the move
    // is real and its end is not the one asked for, so it is not confirmed.
    else if (now.DistanceTo(was) > offset.GetLength() + tolerance) { unverified.Add(element.Id); overshot++; }
    else if (now.DistanceTo(was + offset) > tolerance) partly++;
    else { moved++; movedIds.Add(element.Id); }
}

// One whose position could not be read may have moved, so it is kept.
if (attempted.Count > 0 && leftPlaces == 0 && unverified.Count == 0) { attempt.RollBack(); nothingLeft = true; }
else attempt.Commit();
}

findings.Add(string.Format("{0} moved the whole offset, {1} part of it, {2} did not move, {3} could not "
    + "be read back", moved, partly, blocked.Count, unverified.Count - overshot));
if (nothingLeft) findings.Add(NothingKept);
sayErrors();
{
    var walls = wallsThatStayed();
    if (walls.Length > 0) refused = walls + (refused.Length > 0 ? "; " + refused : "");
}
// VERSION 4: in a family the usual cause is not a tag but a CONSTRAINT -
// two forms locked to one reference plane, so moving the first carried the
// second before it was moved itself.
if (overshot > 0 && doc.IsFamilyDocument)
    findings.Add(string.Format("{0} moved FURTHER than the offset - in a family, usually a form or line "
        + "carried by a constraint it shares with another one handed in (both locked to one reference "
        + "plane), then moved again itself. Each is in `unverified`; move the reference plane they are "
        + "locked to instead, or unlock them and move them again", overshot));
else if (overshot > 0)
    findings.Add(string.Format("{0} moved FURTHER than the offset - usually a tag handed in with the element "
        + "it tags, which carried it as well. Each is in `unverified`; move the elements without their "
        + "tags, or the tags alone with MOVE_ANNOTATION", overshot));

// VERSION 6 (row 5b-2054, issue #1445): IN A FAMILY, A FORM THAT DID NOT MOVE
// IS GIVEN A REASON AND A NEXT STEP. On Revit 2020 two free extrusions
// sketched on Ref. Level moved 100 mm sideways and not at all 100 mm up, and
// boxes locked to reference planes did not go up either; version 5 said only
// "2 did not move". The Revit rule is not confirmed, so the reason is said as
// LIKELY. Nothing here changes what moves - the forms stay `blocked`.
if (doc.IsFamilyDocument && blocked.Count > 0)
{
    var offPlane = new List<ElementId>();     // the offset leaves the plane it is sketched on
    var onPlane = new List<ElementId>();      // the offset stays on that plane
    var planeUnknown = new List<ElementId>(); // a sweep, or a sketch that could not be read
    // VERSION 8 (row 5b-2150, issue #1727): a member of a model group, by the
    // group that holds it. Revit leaves a group member where it is and throws
    // nothing, so version 7 sent it to the plane test and blamed a lock.
    var inGroup = new Dictionary<ElementId, List<ElementId>>();
    var groupOrder = new List<ElementId>();
    var grouped = new HashSet<ElementId>();
    foreach (var id in blocked)
    {
        if (pinned.Contains(id)) continue;   // VERSION 9: said as pinned below
        var member = doc.GetElement(id);
        if (member == null || member.GroupId == null || member.GroupId.Equals(ElementId.InvalidElementId)) continue;
        List<ElementId> members;
        if (!inGroup.TryGetValue(member.GroupId, out members))
        {
            members = new List<ElementId>();
            inGroup[member.GroupId] = members;
            groupOrder.Add(member.GroupId);
        }
        members.Add(id);
        grouped.Add(id);
    }
    foreach (var id in blocked)
    {
        if (grouped.Contains(id)) continue;
        var form = doc.GetElement(id) as GenericForm;
        if (form == null) continue;
        if (pinned.Contains(id)) continue;   // VERSION 9: said as pinned below
        XYZ normal = null;
        try
        {
            // An extrusion's or a revolve's sketch, a blend's base - as
            // ARRAY_FAMILY_FORMS reads them. A sweep's path may be picked
            // rather than sketched, so it is not guessed at.
            var sketch = form is Extrusion ? ((Extrusion)form).Sketch
                : form is Revolution ? ((Revolution)form).Sketch
                : form is Blend ? ((Blend)form).BottomSketch : null;
            if (sketch != null && sketch.SketchPlane != null) normal = sketch.SketchPlane.GetPlane().Normal;
        }
        catch (Exception)
        {
            // A sketch that cannot be read is not a reason to stop the answer;
            // the form is named without the plane test.
            normal = null;
        }
        if (normal == null) planeUnknown.Add(id);
        else if (Math.Abs(offset.DotProduct(normal)) >= tolerance) offPlane.Add(id);
        else onPlane.Add(id);
    }

    Func<List<ElementId>, string> idList = ids =>
    {
        var shown = ids.Take(10).Select(i => i.ToString()).ToArray();
        return string.Join(", ", shown) + (ids.Count > shown.Length ? ", ..." : "");
    };
    if (offPlane.Count > 0)
        findings.Add(string.Format("{0} family form(s) did not move (id {1}). The offset leaves the plane each "
            + "one is sketched on, and in a family a form is most likely held to that plane - a move along it "
            + "works, a move off it does nothing here. To lift or lower one, change its own start and end "
            + "(an extrusion's Extrusion Start and Extrusion End in Properties), or move the reference plane or "
            + "level it is sketched on or locked to", offPlane.Count, idList(offPlane)));
    if (onPlane.Count > 0)
        findings.Add(string.Format("{0} family form(s) did not move although the offset stays on the plane "
            + "each one is sketched on (id {1}) - most likely held by a lock to a reference plane or by a "
            + "labelled dimension. Move the reference plane it is locked to, or unlock it and move it again",
            onPlane.Count, idList(onPlane)));
    if (planeUnknown.Count > 0)
        findings.Add(string.Format("{0} family form(s) did not move (id {1}) - most likely held to the plane "
            + "it is drawn on or to a reference plane it is locked to. Move that plane, or change the form's "
            + "own extents in Properties", planeUnknown.Count, idList(planeUnknown)));
    // VERSION 8 (row 5b-2150): one finding for each group, said as a fact -
    // GroupId is read, not guessed - and given in place of the plane reasons.
    foreach (var groupId in groupOrder)
    {
        var members = inGroup[groupId];
        var group = doc.GetElement(groupId) as Group;
        string groupName = null;
        try { groupName = group != null && group.GroupType != null ? group.GroupType.Name : null; }
        catch (Exception) { groupName = null; }
        if (string.IsNullOrEmpty(groupName) && group != null) groupName = group.Name;
        findings.Add(string.Format("{0} element(s) did not move (id {1}) - each is inside the model group "
            + "{2}(id {3}), and Revit does not move a member of a group on its own. Ungroup them "
            + "(UNGROUP_ELEMENTS) and move them again, or move the whole group instead",
            members.Count, idList(members), string.IsNullOrEmpty(groupName) ? "" : "'" + groupName + "' ",
            groupId));
    }
}
}

// VERSION 12: what a group holds, by id. In a family and by an offset the finding
// above names each group already.
if (heldInGroup.Count > 0 && (toAPoint || !doc.IsFamilyDocument))
{
    var shownHeld = heldInGroup.Take(10).Select(id => id.ToString()).ToArray();
    var holders = heldInGroup.Select(id => doc.GetElement(id).GroupId.ToString()).Distinct().ToArray();
    findings.Add(string.Format("{0} element(s) are IN A GROUP and were not moved (id {1}{2}; the group: id {3}) - "
        + "Revit does not move a member of a group on its own. Move the whole group, move them in Edit Group, or "
        + "ungroup them (UNGROUP_ELEMENTS) and move them again", heldInGroup.Count, string.Join(", ", shownHeld),
        heldInGroup.Count > shownHeld.Length ? ", ..." : "", string.Join(", ", holders.Take(5))
        + (holders.Length > 5 ? ", ..." : "")));
}

// VERSION 9 (row 5b-2166): the pinned elements, by id, with the way to unpin
// them - in a project and in a family, by an offset and to a point.
if (pinned.Count > 0)
{
    var shownPinned = pinned.Take(10).Select(id => id.ToString()).ToArray();
    findings.Add(string.Format("{0} element(s) are PINNED and were not moved (id {1}{2}) - Revit will not move "
        + "a pinned element, and one tried would have stopped the whole move. The others were moved as "
        + "reported. Unpin them (Modify > Unpin, or SET_PIN_STATE) and move them again, if they are meant to "
        + "move", pinned.Count, string.Join(", ", shownPinned), pinned.Count > shownPinned.Length ? ", ..." : ""));
}

// VERSION 15 (row 5b-2880): nothing moved and some were turned down - held by a
// group, pinned, or refused by Revit - is a refusal, as ROTATE_ELEMENTS has it. One
// Revit took and did not move is not: that is still nothing changed.
if (stop != null) refused = stop;
else if (moved == 0 && partly == 0 && unverified.Count == 0
    && (nothingLeft || notAtPoint.All(id => blocked.Contains(id))))
{
    if (pinned.Count > 0) refused = pinned.Count + " pinned" + (refused.Length > 0 ? "; " + refused : "");
    if (heldInGroup.Count > 0) refused = heldInGroup.Count + " held by a group" + (refused.Length > 0 ? "; " + refused : "");
    if (refused.Length > 0) refused = "Nothing was moved: " + refused + ". What to do is in the findings";
}
else refused = "";
