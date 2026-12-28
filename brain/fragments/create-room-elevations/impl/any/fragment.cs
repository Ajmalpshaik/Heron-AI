// NOT STANDALONE. Assumes `doc`, `planView`, `origin`, `slotCount`, `scale` and
// `viewTypeName` are in scope; leaves `marker`, `created`, `note` and
// `refused` behind.
//
// VERSION 4 (2026-12-26, row 5b-2341, issue #2121) - NO MARKER IS LEFT WITH
// NOTHING ON IT. Asked for no elevations, version 3 placed the marker and left
// it empty; and when Revit refused every slot the empty marker stayed too. None
// asked is refused before anything is placed, and the marker and its views are
// made in one SubTransaction, taken back when not one view was made.
//
// VERSION 3 (2026-12-04, row 5b-2169, issue #1771) - TWO THINGS THE CARD
// NEVER ASKED. On Revit 2024 (Snowdon Towers, L2) a point outside every
// room made an elevation all the same, and the first Elevation view type
// found was taken - on that model its marker holds 1 view, so 4 asked gave 1.
// Now (1) the point is looked up in the plan's level, in the plan's phase:
// in no room and no space, nothing is made and the refusal says why; (2)
// `viewTypeName` names the Elevation view type, and left out the card takes
// one whose name says Interior before the first one, and says which it took.
//
// VERSION 2 (2026-12-03, row 120, the owner's answer on issue #912): the
// sentence saying how many elevations were made and which way they face is a
// NOTE, not a refusal - a run that worked must not read as refused
// (Article 27). Its words are unchanged.
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). The origin is internal FEET.
//
// AN INTERIOR ELEVATION IS A MARKER WITH SLOTS, not a section. A section is a
// line and a depth cutting through the model; nothing about it produces the
// four-arrow symbol a drawing set expects.
//
// THE SLOTS ARE NOT ROTATED TO FACE THE WALLS. In a room square to the project
// axes that is right; in a rotated room the views look at corners. The marker
// is an ordinary element and rotating it afterwards turns its views with it -
// said in the report because it is invisible until the sheet is laid out.
//
// THE VIEW FAMILY TYPE IS FOUND BY WALKING ViewFamilyType AND COMPARING
// ViewFamily. An id typed in differs per template, and the wrong one gives a
// puzzling failure at creation rather than a clear one here.

Element marker = null;
var created = new List<Element>();
string note = null;
var refused = new List<string>();

// VERSION 3: every Elevation view type, then the one named - or, with none
// named, the first whose name says Interior, else the first.
var elevationTypes = new List<ViewFamilyType>();
foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(ViewFamilyType)))
{
    var candidate = element as ViewFamilyType;
    if (candidate != null && candidate.ViewFamily == ViewFamily.Elevation) elevationTypes.Add(candidate);
}
var typeWord = (viewTypeName ?? "").Trim();
var typeNamed = typeWord.Length > 0 && !string.Equals(typeWord, "none", StringComparison.OrdinalIgnoreCase);
ViewFamilyType elevationType = null;
foreach (var candidate in elevationTypes)
{
    if (typeNamed ? string.Equals(candidate.Name, typeWord, StringComparison.OrdinalIgnoreCase)
                  : candidate.Name.IndexOf("interior", StringComparison.OrdinalIgnoreCase) >= 0)
    {
        elevationType = candidate;
        break;
    }
}
if (elevationType == null && !typeNamed && elevationTypes.Count > 0) elevationType = elevationTypes[0];
var typeNames = string.Join(", ", elevationTypes.Select(t => "'" + t.Name + "'").ToArray());

if (elevationTypes.Count == 0)
{
    refused.Add("this project has no Elevation view family type, so no elevation can be created. It is "
        + "a template setting, not a modelling problem");
}
else if (elevationType == null)
{
    refused.Add(string.Format("no Elevation view type here is called '{0}', so nothing was made. This "
        + "project's Elevation view types: {1}", typeWord, typeNames));
}
else if (planView == null || !(planView is ViewPlan))
{
    refused.Add("the marker has to go in a PLAN view - a floor plan or a ceiling plan. The elevations "
        + "inherit its phase, which is why it is asked for rather than guessed");
}
else if (slotCount < 1)
{
    refused.Add(string.Format("{0} elevations asked for, so nothing was made - give how many, 1 or more", slotCount));
}
else if (planView.IsTemplate)
{
    refused.Add(string.Format("'{0}' is a view TEMPLATE, not a plan anything can be placed in", planView.Name));
}
else
{
// VERSION 3: IS THE POINT IN A ROOM? Looked up a foot above the plan's own
// level - the origin's height is not where the room is - in the plan's
// phase, so a room demolished in an earlier phase does not count.
Phase planPhase = null;
try
{
    var phaseParameter = planView.get_Parameter(BuiltInParameter.VIEW_PHASE);
    if (phaseParameter != null) planPhase = doc.GetElement(phaseParameter.AsElementId()) as Phase;
}
catch (Exception) { planPhase = null; }   // then the project's LAST phase - what the one-argument lookup reads
var planLevel = ((ViewPlan)planView).GenLevel;
var lookAt = new XYZ(origin.X, origin.Y, planLevel != null ? planLevel.ProjectElevation + 1.0 : origin.Z);
string insideOf = null;
string lookupFailed = null;
try
{
    var room = planPhase != null ? doc.GetRoomAtPoint(lookAt, planPhase) : doc.GetRoomAtPoint(lookAt);
    if (room != null) insideOf = "room '" + room.Name + "'";
    else
    {
        var space = planPhase != null ? doc.GetSpaceAtPoint(lookAt, planPhase) : doc.GetSpaceAtPoint(lookAt);
        if (space != null) insideOf = "space '" + space.Name + "'";
    }
}
catch (Exception ex) { lookupFailed = ex.Message; }

if (lookupFailed != null)
{
    refused.Add(string.Format("could not tell whether the point is in a room - {0}. Nothing was made", lookupFailed));
}
else if (insideOf == null)
{
    refused.Add(string.Format("the point {0:0}, {1:0} mm is inside no room and no space on '{2}'{3}, so nothing "
        + "was made - an interior elevation looks at a room's walls from inside it. Give a point inside the "
        + "room; its own location point is one. Only this model's rooms and spaces are looked at, never a "
        + "linked model's: where the rooms are in a link, make spaces from them first", origin.X * 304.8,
        origin.Y * 304.8, planView.Name,
        planPhase != null ? " in the phase '" + planPhase.Name + "'" : ""));
}
else
{
    ElevationMarker created_marker = null;
    var making = new SubTransaction(doc);
    making.Start();
    try
    {
        created_marker = ElevationMarker.CreateElevationMarker(doc, elevationType.Id, origin, scale);
        marker = created_marker;
    }
    catch (Exception ex)
    {
        refused.Add(string.Format("could not place the elevation marker - {0}", ex.Message));
    }

    if (created_marker != null)
    {
        // Every call to Revit from here to the end of `making` is in a try, so
        // it is always closed.
        var wanted = slotCount;
        var maximum = slotCount;
        try { maximum = created_marker.MaximumViewCount; }
        catch (Exception ex)
        {
            refused.Add(string.Format("the marker would not say how many views it holds - {0}", ex.Message));
            wanted = 0;
        }
        if (wanted > maximum)
        {
            refused.Add(string.Format("{0} elevations asked for; this marker holds {1}. Making {1}. The marker "
                + "comes from the view type '{2}' - this project's Elevation view types: {3}; name another "
                + "with viewTypeName", wanted, maximum, elevationType.Name, typeNames));
            wanted = maximum;
        }

        for (var index = 0; index < wanted; index++)
        {
            try
            {
                if (!created_marker.IsAvailableIndex(index))
                {
                    refused.Add(string.Format("slot {0} is already taken", index));
                    continue;
                }
                var view = created_marker.CreateElevation(doc, planView.Id, index);
                if (view != null) created.Add(view);
            }
            catch (Exception ex)
            {
                refused.Add(string.Format("slot {0} - {1}", index, ex.Message));
            }
        }

        if (created.Count > 0)
        {
            note = string.Format("{0} elevation(s) made, pointing in the marker's DEFAULT "
                + "directions. They are not turned to face the walls - if this room is rotated, rotate "
                + "the marker and the views follow. In the {1}, view type '{2}'", created.Count,
                insideOf, elevationType.Name)
                // VERSION 5 (row 5b-2708): each view by its name, or nobody finds it.
                + ". They are " + string.Join(", ", created.Select(v => "'" + v.Name + "' (id " + v.Id + ")").ToArray())
                + ", scale 1:" + ((View)created[0]).Scale;
        }
    }

    // VERSION 4: an empty marker is not kept.
    if (created.Count > 0) making.Commit();
    else
    {
        making.RollBack();
        if (created_marker != null)
            refused.Add("not one elevation could be made, so the marker was taken back too. Nothing was made");
        marker = null;
    }
}
}
