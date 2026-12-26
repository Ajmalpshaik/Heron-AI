// NOT STANDALONE. Assumes `doc`, `elements`, `upperLevel` and `limitOffset` are
// in scope; leaves `changed`, `alreadyRight`, `notSpatial`, `topBelowFloor`,
// `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). One batch, one undo.
//
// THE LEVEL AND THE OFFSET ARE SET TOGETHER, BECAUSE EITHER ALONE MOVES THE TOP.
// A room's top is its Upper Limit (a level) plus its Limit Offset. Change the
// level and keep the offset, and the top jumps by the distance between the two
// levels. On 2026-09-24, in Project1, one room's Upper Limit was moved to Level
// 2 by hand with its offset left at +3700 - its top went 3700 mm ABOVE Level 2,
// through the slab. So the caller names both, and the top they make is worked
// out before anything is written.
//
// NOTHING ELSE COULD SET THE LEVEL. WRITE_ELEMENT_PARAMETERS refuses a
// parameter that stores an element id, deliberately: "Level 2" as text is a
// name. Here the level arrives already resolved, by name and refused if two
// match, so the id written is the level the caller meant.
//
// ROOMS AND SPACES ALIKE, TOLD APART BY CATEGORY. Both carry the same Upper
// Limit and Limit Offset parameters. An Area is a spatial element too and has
// no such top, so it is named in `notSpatial` rather than written to.
//
// A TOP AT OR BELOW THE ROOM'S OWN FLOOR IS REFUSED, per room, before anything
// is written to it - the floor being its own level plus its base offset.
//
// EVERY ONE IS READ BACK after one regeneration. A room whose level or offset
// did not stick is named in `refused`, never counted.
//
// VERSION 2 (2026-12-26, issue #2121) - BOTH OR NEITHER. Version 1 set the
// level and then the offset with no look at what either Set answered, so an
// offset Revit would not take left the room on the new level with its OLD
// offset - the very jump the paragraph above is about - under an answer that
// said "refused". The pair is one SubTransaction per room now, rolled back when
// either is turned down, and a room whose values do not stick is given its old
// level and offset back. `findings` says why for each room. A room handed in
// twice is written and counted once.

// MILLIMETRES IN, FEET INSIDE (D-71). The add-in converts an XYZ at the
// boundary and cannot convert a bare double, so the conversion happens here,
// once, before the value is used for anything.
const double MillimetresPerFoot = 304.8;
limitOffset = limitOffset / MillimetresPerFoot;

var changed = 0;
var alreadyRight = new List<ElementId>();
var notSpatial = new List<ElementId>();
var topBelowFloor = new List<ElementId>();
var refused = new List<ElementId>();
var findings = new List<string>();
var pending = new List<Element>();

var roomsCategory = new ElementId(BuiltInCategory.OST_Rooms);
var spacesCategory = new ElementId(BuiltInCategory.OST_MEPSpaces);

if (upperLevel == null)
{
    findings.Add("No level was given for the top - name the level these should stop at");
}
else
{
    var top = upperLevel.ProjectElevation + limitOffset;
    var seen = new HashSet<ElementId>();
    var reasons = new List<string>();
    // What each room held before it was written, to put back if it must be.
    var before = new Dictionary<ElementId, Tuple<ElementId, double>>();

    foreach (var element in elements)
    {
        if (element == null) continue;
        if (!seen.Add(element.Id)) continue;

        var category = element.Category;
        if (category == null || (category.Id != roomsCategory && category.Id != spacesCategory))
        {
            notSpatial.Add(element.Id);
            continue;
        }

        var levelParameter = element.get_Parameter(BuiltInParameter.ROOM_UPPER_LEVEL);
        var offsetParameter = element.get_Parameter(BuiltInParameter.ROOM_UPPER_OFFSET);
        if (levelParameter == null || offsetParameter == null
            || levelParameter.IsReadOnly || offsetParameter.IsReadOnly)
        {
            refused.Add(element.Id);
            reasons.Add(string.Format("{0} has no Upper Limit and Limit Offset that can be written",
                element.Id));
            continue;
        }

        // The floor it stands on: its own level plus its base offset.
        Level baseLevel = null;
        try
        {
            baseLevel = doc.GetElement(element.get_Parameter(BuiltInParameter.ROOM_LEVEL_ID)
                                              .AsElementId()) as Level;
        }
        catch { }
        if (baseLevel == null)
        {
            refused.Add(element.Id);
            reasons.Add(string.Format("{0} has no level of its own, so where its floor is cannot be read",
                element.Id));
            continue;
        }

        double baseOffset = 0;
        try { baseOffset = element.get_Parameter(BuiltInParameter.ROOM_LOWER_OFFSET).AsDouble(); }
        catch { }

        if (top <= baseLevel.ProjectElevation + baseOffset + 1.0 / MillimetresPerFoot)
        {
            topBelowFloor.Add(element.Id);
            continue;
        }

        if (levelParameter.AsElementId() == upperLevel.Id
            && Math.Abs(offsetParameter.AsDouble() - limitOffset) < 1e-9)
        {
            alreadyRight.Add(element.Id);
            continue;
        }

        var held = Tuple.Create(levelParameter.AsElementId(), offsetParameter.AsDouble());
        string turnedDown = null;
        using (var pair = new SubTransaction(doc))
        {
            pair.Start();
            try
            {
                if (!levelParameter.Set(upperLevel.Id))
                    turnedDown = "Revit would not take the level";
                else if (!offsetParameter.Set(limitOffset))
                    turnedDown = "Revit would not take the offset";
            }
            catch (Exception ex) { turnedDown = "Revit refused: " + ex.Message; }

            if (turnedDown == null) pair.Commit();
            else pair.RollBack();
        }

        if (turnedDown == null)
        {
            before[element.Id] = held;
            pending.Add(element);
        }
        else
        {
            refused.Add(element.Id);
            reasons.Add(string.Format("{0} was left as it was - {1}", element.Id, turnedDown));
        }
    }

    if (pending.Count > 0)
    {
        doc.Regenerate();

        Func<Element, ElementId, double, bool> holds = (e, level, offset) =>
        {
            var levelNow = e.get_Parameter(BuiltInParameter.ROOM_UPPER_LEVEL);
            var offsetNow = e.get_Parameter(BuiltInParameter.ROOM_UPPER_OFFSET);
            return levelNow != null && offsetNow != null
                && levelNow.AsElementId() == level
                && Math.Abs(offsetNow.AsDouble() - offset) < 1e-9;
        };

        var unstuck = new List<Element>();
        foreach (var element in pending)
        {
            if (holds(element, upperLevel.Id, limitOffset)) changed++;
            else unstuck.Add(element);
        }

        // One that did not stick may still hold half of what was asked, so
        // both of its old values go back and it is read once more.
        if (unstuck.Count > 0)
        {
            foreach (var element in unstuck)
            {
                refused.Add(element.Id);
                try
                {
                    element.get_Parameter(BuiltInParameter.ROOM_UPPER_LEVEL).Set(before[element.Id].Item1);
                    element.get_Parameter(BuiltInParameter.ROOM_UPPER_OFFSET).Set(before[element.Id].Item2);
                }
                catch { }
            }
            doc.Regenerate();
            foreach (var element in unstuck)
            {
                var old = before[element.Id];
                reasons.Add(string.Format(holds(element, old.Item1, old.Item2)
                    ? "{0} did not keep the new top, so its old level and offset were put back"
                    : "{0} did not keep the new top AND ITS OLD ONE COULD NOT BE PUT BACK - look at "
                        + "its Upper Limit and Limit Offset, and Undo if they are wrong", element.Id));
            }
        }
    }

    findings.Add(string.Format(
        "{0} set to stop at '{1}' {2:+0;-0;0} mm, a top at {3:0} mm. {4} were already there, {5} are "
        + "not rooms or spaces, {6} would have had a top at or below their own floor and were left "
        + "alone, {7} refused",
        changed, upperLevel.Name, limitOffset * MillimetresPerFoot, top * MillimetresPerFoot,
        alreadyRight.Count, notSpatial.Count, topBelowFloor.Count, refused.Count));
    findings.AddRange(reasons);
}
