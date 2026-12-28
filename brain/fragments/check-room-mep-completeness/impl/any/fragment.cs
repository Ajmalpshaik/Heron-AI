// NOT STANDALONE. Assumes `doc`, `elements`, `devices`, `ruleRoomNames`,
// `ruleCategories`, `ruleMinimums` and `includeLinks` are in scope; leaves
// `findings`, `shortRooms`, `unbounded`, `noRule`, `noPoint`, `linksSearched` and
// `linkedMatches` behind.
//
// READ ONLY. Opens no transaction and needs none.
//
// A DEVICE IS IN A ROOM BY REVIT'S OWN BOUNDARY TEST. A bounding box would
// claim a device standing in the notch of an L-shaped room, and that is exactly
// the room somebody is checking.
//
// A DEVICE IS PLACED BY ITS INSERTION POINT, or by the middle of its line, so one in
// the ceiling void above the room still counts. That is what is wanted for a diffuser, and it is said
// rather than left to be discovered.
//
// VERSION 3 (2026-12-03, row 5b-175, issue #923): AND NOW THE CODE DOES WHAT
// THAT SENTENCE SAYS - the owner's rule, accepted on issue #923 (Q3): a device
// in the ceiling void counts as in the room below, by plan position at the
// room's own height, on its own storey. Version 2 asked Revit's volume test at
// the insertion point, so above a room whose Upper Limit stops at the ceiling
// the diffuser was not counted and the room read as short of it (NEEDS-CHECKING
// AJ5, Revit 2024). Now a device the volume test leaves out still counts when
// it is in plan of the room - asked at the mid-height of the room's own box,
// then at its location point's height - and sits at or above the room's floor
// and below the top of its storey: the larger of the next storey level up
// (Building Story ticked; every level where none is) and the room's own top.
// A room with no storey level above has no top there. Below the floor never
// counts. The same test is put to a linked room, with the link's own levels.
// findings says how many devices were counted this way.
//
// VERSION 4 (2026-12-28, row 5b-2886): THE HEIGHT THE ROOM WAS GIVEN COUNTS. A ceiling
// cuts the room's box, and a second level just above its own cuts its storey, so a
// device above that ceiling was not counted in a room whose own height reaches it. The
// top is now the largest of three: the storey, the box, and the room's own Unbounded
// Height from its own base. AND A ROOM WITH ENOUGH SAYS HOW MANY IT HOLDS. Only a room
// that was short did, and the count of everything handed in could be taken for it.
//
// VERSION 5 (2026-12-28, row 5b-3056): A LEVEL LOWER THAN HALF THE ROOM'S OWN HEIGHT IS
// NOT THE STOREY ABOVE IT, the rule FILTER_ELEMENTS_IN_ROOM version 7 and
// COUNT_BY_SPATIAL_CONTAINER version 10 keep in the same words. A level 19 mm above a
// room's own ended its storey, and a device over the room's own height was not counted.
// `findings` names the level taken, the ones passed by, and how many devices stand
// above it. A model without such a level answers as before.
//
// AND A DEVICE ALONG A LINE COUNTS (row 5b-3085). Only a device with a point was looked
// at, so "Ducts, 2" read 0 of 2 in a room two ducts run through, with no word of it
// (Revit 2024). Each device stands where the other two room cards put it: its point, else
// the middle of its line, else the middle of its extent. A run through three rooms counts
// in the one its middle is in. One with none of them is in `noPoint`, and is named.
//
// ROOMS WITH NO AREA ARE EXCLUDED AND COUNTED, NEVER FAILED. An unenclosed room
// has no boundary, every test against it returns false, and it would report as
// missing everything - dozens of false failures burying the real ones.
//
// A ROOM MATCHING NO RULE IS COUNTED AND LISTED. Rules match on the room's NAME,
// so a naming mismatch must never come back as a clean result.
//
// SEVERAL RULES CAN APPLY TO ONE ROOM AND ALL OF THEM DO. "Every room needs a
// detector" and "every toilet needs extract" are both true of a toilet.
//
// THE TOTAL FOUND PER CATEGORY IS PRINTED FIRST. A category with zero found
// anywhere means the devices are in a LINKED model, not that every room is
// missing them - and without this line that reads as a catastrophic result.

var findings = new List<string>();
var shortRooms = new List<ElementId>();
var unbounded = new List<ElementId>();
var noRule = new List<ElementId>();
var noPoint = new List<ElementId>();

// WHERE AN ELEMENT STANDS (row 5b-3085), the same in COUNT_BY_SPATIAL_CONTAINER,
// FILTER_ELEMENTS_IN_ROOM and CHECK_ROOM_MEP_COMPLETENESS: its point; else the middle
// of its line, or the centre of a full circle; else the middle of its extent, which
// Item2 says. Item1 null: no place at all.
Func<Element, Tuple<XYZ, bool>> standsAt = element =>
{
    var atPoint = element.Location as LocationPoint;
    if (atPoint != null && atPoint.Point != null) return Tuple.Create(atPoint.Point, false);
    var atCurve = element.Location as LocationCurve;
    if (atCurve != null && atCurve.Curve != null)
    {
        if (atCurve.Curve.IsBound) return Tuple.Create(atCurve.Curve.Evaluate(0.5, true), false);
        if (atCurve.Curve is Arc) return Tuple.Create(((Arc)atCurve.Curve).Center, false);
        if (atCurve.Curve is Ellipse) return Tuple.Create(((Ellipse)atCurve.Curve).Center, false);
    }
    BoundingBoxXYZ extent = null;
    try { extent = element.get_BoundingBox(null); } catch (Exception) { extent = null; }
    return Tuple.Create(extent == null ? null : (extent.Min + extent.Max) * 0.5, extent != null);
};
// Each device's place, worked out once and not once for every room.
Func<Element, XYZ> placeOf = null;
{
    var places = new Dictionary<ElementId, XYZ>();
    placeOf = device =>
    {
        XYZ at;
        if (!places.TryGetValue(device.Id, out at)) places[device.Id] = at = standsAt(device).Item1;
        return at;
    };
}

var ruleCount = Math.Min(ruleRoomNames.Count, Math.Min(ruleCategories.Count, ruleMinimums.Count));

// VERSION 3: IS THIS POINT IN THIS ROOM - 1 inside its volume, 2 in its
// ceiling void (in plan of it, at or above its floor, below the top of its
// storey), 0 neither. The point is in the room's own document's coordinates.
var tolerance = 1.0 / 304.8;
Func<Room, Tuple<BoundingBoxXYZ, double, bool, double, string>> shapeOf = null;
// VERSION 5: where a level too low to be the storey above was passed by, in words.
Func<List<string>> storeysPassedBy = null;
// The tables these keep stay in this block; at the top of the script they were printed.
{
var storeyLevels = new Dictionary<Document, List<Tuple<double, string>>>();
var roomShape = new Dictionary<Document, Dictionary<ElementId, Tuple<BoundingBoxXYZ, double, bool, double, string>>>();
var passedBy = new Dictionary<string, int>();
storeysPassedBy = () => passedBy.Select(each => each.Key + ". So for " + each.Value + " room(s)").ToList();
shapeOf = forRoom =>
{
    Dictionary<ElementId, Tuple<BoundingBoxXYZ, double, bool, double, string>> inDoc;
    if (!roomShape.TryGetValue(forRoom.Document, out inDoc))
    {
        inDoc = new Dictionary<ElementId, Tuple<BoundingBoxXYZ, double, bool, double, string>>();
        roomShape[forRoom.Document] = inDoc;
    }
    Tuple<BoundingBoxXYZ, double, bool, double, string> shape;
    if (inDoc.TryGetValue(forRoom.Id, out shape)) return shape;

    BoundingBoxXYZ box = null;
    try { box = forRoom.get_BoundingBox(null); } catch (Exception) { box = null; }
    var floorZ = box != null ? box.Min.Z : 0.0;
    var floorKnown = box != null;
    try
    {
        var roomAt = forRoom.Location as LocationPoint;
        if (roomAt != null && roomAt.Point != null) { floorZ = roomAt.Point.Z; floorKnown = true; }
    }
    catch (Exception) { }
    var top = -1.0;   // a height above floorZ; -1: no top
    var said = "";    // which level that is
    try
    {
        var ownLevel = forRoom.Level;
        if (ownLevel != null)
        {
            List<Tuple<double, string>> levels;
            if (!storeyLevels.TryGetValue(forRoom.Document, out levels))
            {
                var every = new List<Tuple<double, string>>();
                var storeys = new List<Tuple<double, string>>();
                foreach (var level in new FilteredElementCollector(forRoom.Document).OfClass(typeof(Level)).Cast<Level>())
                {
                    var here = Tuple.Create(level.ProjectElevation, level.Name);
                    every.Add(here);
                    Parameter flag = null;
                    try { flag = level.get_Parameter(BuiltInParameter.LEVEL_IS_BUILDING_STORY); } catch (Exception) { flag = null; }
                    if (flag != null && flag.HasValue && flag.AsInteger() == 1) storeys.Add(here);
                }
                levels = storeys.Count > 0 ? storeys : every;
                storeyLevels[forRoom.Document] = levels;
            }
            var at = ownLevel.ProjectElevation;
            // The height the room itself was given, above its level: its own numbers, or its
            // box where Revit gives none. 0 where neither can be read, and no level is passed by.
            var ownTop = box != null ? box.Max.Z - at : 0.0;
            try { if (forRoom.UnboundedHeight > 0) ownTop = forRoom.BaseOffset + forRoom.UnboundedHeight; }
            catch (Exception) { }
            // VERSION 5: a level lower than half that height is not the storey above.
            var over = levels.Where(e => e.Item1 > at + tolerance).OrderBy(e => e.Item1).ToList();
            var tooLow = over.Where(e => e.Item1 - at < ownTop / 2.0).ToList();
            var next = over.FirstOrDefault(e => e.Item1 - at >= ownTop / 2.0);
            if (next != null)
            {
                top = next.Item1 - at;
                if (box != null) top = Math.Max(top, box.Max.Z - floorZ);
                // VERSION 4: and the top of the height the room itself was given.
                top = Math.Max(top, at + ownTop - floorZ);
            }
            said = next == null ? "No storey level stands above the level '" + ownLevel.Name + "'"
                : string.Format("The storey above the level '{0}' is taken as the level '{1}', {2:0} mm up", ownLevel.Name,
                    next.Item2, 304.8 * (next.Item1 - at));
            if (tooLow.Count > 0)
            {
                var how = said + ". Lower than half the room's own height, so not the storey above: "
                    + string.Join(", ", tooLow.Select(e => string.Format("'{0}' ({1:0} mm up)", e.Item2, 304.8 * (e.Item1 - at))));
                int soFar;
                passedBy.TryGetValue(how, out soFar);
                passedBy[how] = soFar + 1;
            }
        }
    }
    catch (Exception) { top = -1.0; said = ""; }
    shape = Tuple.Create(box, floorZ, floorKnown, top, said);
    inDoc[forRoom.Id] = shape;
    return shape;
};
}
// VERSION 5: the devices over a room and above its storey, with which level that ends
// at - told at the end for the ones no room counted.
var countedInRoom = new HashSet<ElementId>();
Action<ElementId, string> standsAbove = null;
Func<List<string>> abovesFound = null;
{
    var tops = new Dictionary<ElementId, string>();
    // No words: under the room's floor. Told once, above a storey before under a floor.
    standsAbove = (id, words) => { if (!tops.ContainsKey(id) || tops[id].Length == 0) tops[id] = words; };
    abovesFound = () => tops.Where(each => !countedInRoom.Contains(each.Key)).GroupBy(each => each.Value)
        .Select(each => each.Key.Length == 0
            ? each.Count() + " device(s) are in plan only of a room, below the room's floor, and are counted in none of the rooms checked"
            : each.Count() + " device(s) stand over a room and ABOVE its storey, and are counted in none of the "
                + "rooms checked for their height alone. " + each.Key).ToList();
}
Func<Room, XYZ, int> holds = (forRoom, at) =>
{
    try { if (forRoom.IsPointInRoom(at)) return 1; } catch (Exception) { return 0; }
    var shape = shapeOf(forRoom);
    if (!shape.Item3) return 0;
    var above = at.Z - shape.Item2;
    // VERSION 5: in plan of the room and at or above the top of its storey is -1, below its
    // floor -2, neither counted, as before. Asked only inside the room's box in plan, so a
    // tall building costs no more.
    var tooLow = above < -tolerance;
    var tooHigh = shape.Item4 >= 0 && above >= shape.Item4 - tolerance;
    if ((tooHigh || tooLow) && (shape.Item1 == null || at.X < shape.Item1.Min.X - tolerance || at.X > shape.Item1.Max.X + tolerance
        || at.Y < shape.Item1.Min.Y - tolerance || at.Y > shape.Item1.Max.Y + tolerance)) return 0;
    try
    {
        if (shape.Item1 != null
            && forRoom.IsPointInRoom(new XYZ(at.X, at.Y, (shape.Item1.Min.Z + shape.Item1.Max.Z) / 2.0))) return tooLow ? -2 : tooHigh ? -1 : 2;
        if (forRoom.IsPointInRoom(new XYZ(at.X, at.Y, shape.Item2))) return tooLow ? -2 : tooHigh ? -1 : 2;
    }
    catch (Exception) { }
    return 0;
};
// VERSION 3: the devices counted in a room from its ceiling void.
var countedFromVoid = new HashSet<ElementId>();

if (ruleCount == 0)
{
    findings.Add("No rules were given, and there is no default set worth applying - what a room needs "
        + "depends on the project, the discipline and the authority");
}
else
{
    // What was actually found, by category. See the header - this line is what
    // tells a link problem apart from a modelling one.
    var foundByCategory = new Dictionary<string, int>();
    foreach (var device in devices)
    {
        if (device == null || device.Category == null) continue;
        var name = device.Category.Name;
        if (!foundByCategory.ContainsKey(name)) foundByCategory[name] = 0;
        foundByCategory[name] = foundByCategory[name] + 1;
        if (ruleCategories.Take(ruleCount).Contains(name) && placeOf(device) == null) noPoint.Add(device.Id);
    }

    for (var r = 0; r < ruleCount; r++)
    {
        var category = ruleCategories[r];
        var found = foundByCategory.ContainsKey(category) ? foundByCategory[category] : 0;
        findings.Add(string.Format("'{0}': {1} handed in, whether in a room or not{2}",
            category, found,
            found == 0 ? "  <- ZERO ANYWHERE. They are probably in a LINKED model, in which case every "
                + "room below will read as missing them and none of it means anything" : ""));
    }

    if (noPoint.Count > 0)
        findings.Add(string.Format("{0} device(s) have no point, no line and no extent, so which room they are in is "
            + "NOT KNOWN and they are counted in none: id {1}{2}", noPoint.Count, string.Join(", ", noPoint.Take(20)),
            noPoint.Count > 20 ? " and " + (noPoint.Count - 20) + " more" : ""));

    var roomsWithEnough = 0;
    foreach (var element in elements)
    {
        if (element == null) continue;

        var room = element as Room;
        if (room == null) { noRule.Add(element.Id); continue; }

        if (room.Area <= 0) { unbounded.Add(room.Id); continue; }

        var roomName = (room.Name ?? "");
        var matched = 0;
        var missing = new List<string>();
        var holding = new List<string>();   // version 4: what the room has, for each rule

        for (var r = 0; r < ruleCount; r++)
        {
            var wants = ruleRoomNames[r] ?? "";
            if (wants.Length > 0
                && roomName.IndexOf(wants, StringComparison.OrdinalIgnoreCase) < 0) continue;

            matched++;

            var category = ruleCategories[r];
            var minimum = ruleMinimums[r];
            var count = 0;

            foreach (var device in devices)
            {
                if (device == null || device.Category == null) continue;
                if (device.Category.Name != category) continue;

                var point = placeOf(device);
                if (point == null) continue;   // named in `noPoint`

                // Revit's own boundary test, not a box - and, version 3, the
                // ceiling void above the room.
                var held = holds(room, point);
                if (held > 0) { count++; countedInRoom.Add(device.Id); }
                if (held == 2) countedFromVoid.Add(device.Id);
                if (held < 0) standsAbove(device.Id, held == -1 ? shapeOf(room).Item5 : "");
            }

            holding.Add(string.Format("{0} ({1} of {2})", category, count, minimum));
            if (count < minimum) missing.Add(holding[holding.Count - 1]);
        }

        if (matched == 0) { noRule.Add(room.Id); continue; }

        if (missing.Count > 0)
        {
            shortRooms.Add(room.Id);
            findings.Add(string.Format("{0}  - short of: {1}", roomName, string.Join(", ", missing)));
        }
        // VERSION 4: a room with enough says how many are IN IT - 20 rooms, then a count.
        else if (++roomsWithEnough <= 20)
            findings.Add(string.Format("{0}  - has: {1}", roomName, string.Join(", ", holding)));
    }
    if (roomsWithEnough > 20)
        findings.Add(string.Format("{0} more room(s) have what the rules ask for", roomsWithEnough - 20));

    findings.Add(string.Format(
        "{0} room(s) short of what the rules ask for. {1} had no area and could not be checked at all, "
        + "{2} matched no rule - and a room matching no rule is a NAMING mismatch, not a pass",
        shortRooms.Count, unbounded.Count, noRule.Count));
}

// ---- D-59: the same rules, over each link's rooms --------------------------

// ---- D-59: which links, only when asked for --------------------------------

var linksSearched = 0;
var linkedMatches = new List<string>();
var linkedTotal = 0;
var nestedLinks = 0;

// One entry per link FILE, keyed by link type - a file placed twice is one
// model placed twice, and counting placements would report a job with four
// links as having nine. LIST_LINKED_MODELS' rule, as REPORT_AREAS applies it.
var linkTypes = new List<ElementId>();
var linkDocs = new List<Document>();
var linkPlacements = new List<List<RevitLinkInstance>>();

if (includeLinks)
{
    foreach (var instance in new FilteredElementCollector(doc)
        .OfClass(typeof(RevitLinkInstance)).Cast<RevitLinkInstance>())
    {
        if (instance == null) continue;

        var typeId = instance.GetTypeId();
        if (typeId == null || typeId == ElementId.InvalidElementId) continue;

        var known = linkTypes.IndexOf(typeId);
        if (known >= 0) { linkPlacements[known].Add(instance); continue; }

        // LOADED IS ESTABLISHED BY ASKING FOR THE DOCUMENT, never by a status.
        Document linked = null;
        try { linked = instance.GetLinkDocument(); }
        catch (Exception) { linked = null; }
        if (linked == null) continue;

        linkTypes.Add(typeId);
        linkDocs.Add(linked);
        linkPlacements.Add(new List<RevitLinkInstance> { instance });

        try
        {
            nestedLinks += new FilteredElementCollector(linked)
                .OfClass(typeof(RevitLinkInstance)).GetElementCount();
        }
        catch (Exception) { }
    }
}

var linkBlocked = "";

if (ruleCount == 0 && linkDocs.Count > 0)
    linkBlocked = "Links NOT read: no rules were given - see findings";

for (var i = 0; i < linkDocs.Count && ruleCount > 0; i++)
{
    var linked = linkDocs[i];
    var summaryAt = linkedMatches.Count;
    var linkShort = 0;
    var linkUnbounded = 0;
    var linkNoRule = 0;
    var linkChecked = 0;

    // Each device's point in each placement's own coordinates, worked out once
    // per link rather than once per room.
    var localPoints = new List<KeyValuePair<string, List<XYZ>>>();
    var localIds = new List<ElementId>();
    foreach (var device in devices)
    {
        if (device == null || device.Category == null) continue;
        var point = placeOf(device);
        if (point == null) continue;   // named in `noPoint`
        var here = new List<XYZ>();
        foreach (var placement in linkPlacements[i])
        {
            try { here.Add(placement.GetTotalTransform().Inverse.OfPoint(point)); }
            catch (Exception) { }
        }
        localPoints.Add(new KeyValuePair<string, List<XYZ>>(device.Category.Name, here));
        localIds.Add(device.Id);
    }

    IList<Element> linkRooms = new List<Element>();
    try
    {
        linkRooms = new FilteredElementCollector(linked)
            .OfCategory(BuiltInCategory.OST_Rooms).WhereElementIsNotElementType().ToElements();
    }
    catch (Exception) { }

    foreach (var element in linkRooms)
    {
        var room = element as Room;
        if (room == null) continue;
        if (room.Area <= 0) { linkUnbounded++; continue; }

        var roomName = room.Name ?? "";
        var matched = 0;
        var missing = new List<string>();
        for (var r = 0; r < ruleCount; r++)
        {
            var wants = ruleRoomNames[r] ?? "";
            if (wants.Length > 0 && roomName.IndexOf(wants, StringComparison.OrdinalIgnoreCase) < 0) continue;
            matched++;

            var count = 0;
            for (var d = 0; d < localPoints.Count; d++)
            {
                var entry = localPoints[d];
                if (entry.Key != ruleCategories[r]) continue;
                foreach (var local in entry.Value)
                {
                    // VERSION 3: the volume, then the ceiling void, in the link.
                    var held = holds(room, local);
                    if (held < 0) standsAbove(localIds[d], held == -1 ? shapeOf(room).Item5 : "");
                    if (held <= 0) continue;
                    count++;
                    countedInRoom.Add(localIds[d]);
                    if (held == 2) countedFromVoid.Add(localIds[d]);
                    break;
                }
            }
            if (count < ruleMinimums[r])
                missing.Add(string.Format("{0} ({1} of {2})", ruleCategories[r], count, ruleMinimums[r]));
        }

        if (matched == 0) { linkNoRule++; continue; }
        linkChecked++;
        if (missing.Count == 0) continue;
        linkShort++;
        linkedMatches.Add(string.Format("  {0} - room '{1}' (id {2} in the link) - short of: {3}",
            linked.Title, roomName, room.Id, string.Join(", ", missing)));
    }

    linksSearched++;
    linkedTotal += linkShort;
    linkedMatches.Insert(summaryAt, string.Format("{0}: {1} of {2} room(s) checked are short; {3} had no "
        + "area, {4} matched no rule - a NAMING mismatch, not a pass", linked.Title, linkShort,
        linkChecked, linkUnbounded, linkNoRule));
}

// VERSION 3: how many devices were counted in a room from its ceiling void.
if (countedFromVoid.Count > 0)
    findings.Add(string.Format("{0} device(s) sat above a room's volume - in the ceiling void - and were counted "
        + "in the room below them, on its storey (version 3, row 5b-175)", countedFromVoid.Count));
// VERSION 5: which level each storey was taken to end at, where that left one out, and
// where a nearer level was passed by. Four of each, and how many more.
foreach (var lines in new[] { abovesFound(), storeysPassedBy() })
{
    findings.AddRange(lines.Take(4));
    if (lines.Count > 4) findings.Add("and " + (lines.Count - 4) + " more level(s) read the same way");
}

// THE ANSWER SAYS WHAT IT READ. Asked-and-found, asked-and-none-loaded and not
// asked read differently on purpose - D-59's own worked example.
if (!includeLinks)
    linkedMatches.Insert(0, "Host model only - links not read");
else if (linkBlocked.Length > 0)
    linkedMatches.Insert(0, linkBlocked);
else if (linksSearched == 0)
    linkedMatches.Insert(0, "Links asked for, NONE loaded - host only");
else
    linkedMatches.Insert(0, string.Format("{0} link(s) read: {1} linked room(s) short of what the rules ask for, NOT selected",
        linksSearched, linkedTotal));

if (includeLinks && nestedLinks > 0)
    linkedMatches.Add(string.Format("{0} link placement(s) nested inside those links were NOT "
        + "read", nestedLinks));

if (linksSearched > 0)
    linkedMatches.Add("What a link holds is reported here as text only - nothing from a link "
        + "is carried to the next step, which would look it up in this model");
