// NOT STANDALONE. Assumes `room` and `elements` are in scope; leaves
// `elements`, `outside`, `noPoint`, `doorsAndWindows`, `inCeilingVoid`,
// `aboveStorey` (version 7) and `findings` behind.
//
// READ ONLY. Opens no transaction and needs none.
//
// REVIT'S OWN POINT-IN-ROOM TEST, NOT A BOUNDING BOX. A room is a VOLUME
// following its boundary, and an L-shaped room's bounding box covers ground
// that is not in the room. A box test therefore puts the neighbouring room's
// diffuser into this room's schedule - quietly, and it looks right until
// somebody counts on site.
//
// ONE POINT PER ELEMENT, AND THAT IS A REAL LIMIT. A point-based element uses
// its point; a curve-based one uses its MIDPOINT; one with neither the middle of its
// extent (version 7). A duct crossing three rooms
// belongs to whichever contains its midpoint. Deciding how much of a run must
// be inside to count is a question about the JOB - a takeoff wants length per
// room, a terminal count wants the point - so this reports the point test and
// leaves that judgement to the caller rather than inventing a rule.
//
// THE ROOM'S LEVEL IS NOT USED AS A FILTER. A room has a height, so services
// above the ceiling are genuinely inside it, and filtering by level would drop
// exactly the elements somebody is asking about.
//
// VERSION 3 (2026-12-03, rows 5b-175 and 5b-1857, issue #923): AN ELEMENT IN
// THE CEILING VOID IS IN THE ROOM BELOW IT - the owner's rule, accepted on
// issue #923 (Q3): plan position at the room's own height, on its own storey.
// Version 2 asked Revit's volume test at the element's own point, so a
// diffuser above a room whose Upper Limit stops at the ceiling was OUTSIDE it
// (NEEDS-CHECKING AJ5, Revit 2024), and a space filter found 0 of 118 duct
// accessories where COUNT_BY_SPATIAL_CONTAINER put 11 (row 5b-1857). Now an
// element the volume test leaves out is still in the room when it is in plan
// of it - asked at the mid-height of the room's own box, then at its location
// point's height - and sits at or above the room's floor and below the top of
// its storey: the larger of the next storey level up (Building Story ticked;
// every level where none is) and the room's own top. A room with no storey
// level above has no top there, as in COUNT_BY_SPATIAL_CONTAINER. Below the
// floor is never in it. `inCeilingVoid` names what came in this way. Doors
// and windows in a wall keep version 2's From Room and To Room.
//
// THE NARROWED SET REPLACES `elements`, which is the pipeline's currency.
//
// VERSION 2 (2026-11-20, row 5b-1485): A DOOR OR WINDOW IN A WALL IS JUDGED BY
// ITS FROM ROOM AND TO ROOM, NOT BY ITS POINT. Its point sits in the wall, on
// the room's boundary, so the point test put all 13 windows of a Revit 2024
// room "outside" it. A door or window (a family instance of Doors or Windows
// hosted in a wall) now counts as in the room when either its From Room or its
// To Room is that room, asked in the ROOM'S OWN PHASE (its Phase property,
// ROOM_PHASE_ID) - this card names no phase of its own, and the point test
// always asked the room itself - and `doorsAndWindows` says which side,
// "window W12 (id 351204): its To Room". Where that cannot be asked - a
// Space, since From Room and To Room name rooms, not spaces; a room whose
// phase cannot be read; a room in another model; a From and To Revit will not
// give - the door or window keeps the point test, and its line says why.
// Every other element keeps the point test.
//
// VERSION 4 (2026-12-26, row 5b-2342, issue #2122): a full circle has no middle
// to its line and version 3 stopped on it, so one such element lost the whole
// answer; it is placed by its centre now. And an element whose ceiling-void test
// Revit refuses is in `noPoint` - not known - never `outside`. The same where
// the room's own floor, level or storey would not read: version 3 then took the
// storey to have no top, and elements of the storeys above came in. `findings`
// says it, and says of a room that is not placed why everything is outside.
//
// VERSION 5 (2026-12-27, row 5b-2526): it says why of a room that is PLACED and
// has no area too. Version 4 put all 9 elements outside a room that was not
// enclosed with no word of it (Revit 2024). What is inside and outside is as
// version 4 had it.
//
// VERSION 6 (2026-12-28, row 5b-2886): THE HEIGHT THE ROOM WAS GIVEN COUNTS. A ceiling
// cuts the room's box, and a second level just above its own cuts its storey, so a
// device above that ceiling was outside a room whose own height reaches it. The top is
// now the largest of three: the storey, the box, and the room's or space's own
// Unbounded Height from its own base.
//
// VERSION 7 (2026-12-28, row 5b-3056): A LEVEL LOWER THAN HALF THE ROOM'S OWN HEIGHT IS
// NOT THE STOREY ABOVE IT. One 19 mm above the room's own level was taken as that, so
// the storey ended at the room's own height and a device over it was `outside` with no
// word. The next level that is at least half as high up as the room itself is taken
// now, `findings` names it and the ones passed by, and `aboveStorey` names what stands
// over the room and above that top. A model without such a level answers as before.
// AND ONE PLACE FOR ONE ELEMENT IN THE THREE ROOM CARDS (row 5b-3085): an element with
// no point and no line is where the middle of its extent is, in the room or outside, as
// COUNT_BY_SPATIAL_CONTAINER counts it, and `findings` says how many. All of them were
// in `noPoint`; only one with no extent either is there now. The room's own floor slab
// hangs under its level, so it is outside, and what is in plan of the room and below
// its floor is counted in `findings`.

var inside = new List<Element>();
var outside = new List<ElementId>();
var noPoint = new List<ElementId>();
// VERSION 2: each door and window in a wall, and how it was judged.
var doorsAndWindows = new List<string>();

// ROOM OR SPACE, the same as READ_ROOM_GEOMETRY. An MEP model carries Spaces
// where the architectural model carries Rooms, and a fragment that handled only
// one would answer nothing on half the jobs it is asked about. Each has its own
// containment test and they are not interchangeable.
var asRoom = room as Room;
var asSpace = room as Space;

// VERSION 2: THE ROOM'S OWN PHASE, the one a door's From Room and To Room are
// asked in. Null when it cannot be read; those doors keep the point test.
Phase roomPhase = null;
if (asRoom != null)
{
    try
    {
        var phaseParameter = asRoom.get_Parameter(BuiltInParameter.ROOM_PHASE_ID);
        var phaseId = phaseParameter == null ? null : phaseParameter.AsElementId();
        if (phaseId != null && phaseId != ElementId.InvalidElementId)
            roomPhase = asRoom.Document.GetElement(phaseId) as Phase;
    }
    catch (Exception) { roomPhase = null; }
}

// VERSION 3: THE ROOM'S OWN BOX, FLOOR AND STOREY TOP, read once. The floor is
// its location point's height; the top of its storey is the larger of the next
// storey level up and the box's top, -1 when no storey level is above it.
var inCeilingVoid = new List<ElementId>();
var tolerance = 1.0 / 304.8;
// VERSION 4: what of these Revit would not give. With one missing, the floor or
// the top of the storey is not known, and "no top" would take in the storeys
// above - so what the room's own volume leaves out is NOT KNOWN, not outside.
var findings = new List<string>();
var voidNotRead = new List<string>();
BoundingBoxXYZ roomBox = null;
try { roomBox = room.get_BoundingBox(null); }
catch (Exception) { roomBox = null; voidNotRead.Add("extent"); }
double floorZ = roomBox != null ? roomBox.Min.Z : 0.0;
var floorKnown = roomBox != null;
try
{
    var roomAt = room.Location as LocationPoint;
    if (roomAt != null && roomAt.Point != null) { floorZ = roomAt.Point.Z; floorKnown = true; }
}
catch (Exception) { voidNotRead.Add("floor height"); }
if (!floorKnown && voidNotRead.Count == 0)
    findings.Add("This room or space is NOT PLACED - it has no extent and no location - so nothing can be in it: "
        + "every element with a point is outside for that reason, and one with no point is in `noPoint`.");
// VERSION 5: PLACED, AND REVIT GIVES IT NO AREA. With no closed boundary round
// it the room is not enclosed; with one, another room already fills it. An area
// Revit would not give is not an area of nought, and is not said to be.
var noArea = false;
try { noArea = room.Area <= 0.0; }
catch (Exception) { noArea = false; }
if (floorKnown && noArea)
{
    var closedLoops = 0;
    try
    {
        var around = room.GetBoundarySegments(new SpatialElementBoundaryOptions());
        closedLoops = around == null ? 0 : around.Count;
    }
    catch (Exception) { closedLoops = -1; }
    findings.Add(closedLoops <= 0
        ? "This room or space is NOT ENCLOSED - it is placed, and nothing closes round it"
            + (closedLoops < 0 ? " (or another room already fills the same walls: Revit would not give its boundary)" : "")
            + " - so Revit gives it no area and no volume, and nothing can be in it: every element with a point is "
            + "outside for that reason. Look at the walls round it: a gap between two of them, a wall with Room "
            + "Bounding off, or a room separation line that is missing or stops short."
        : "This room or space has NO AREA although a boundary closes round it. That is what Revit calls REDUNDANT: "
            + "another room already fills the same walls. Nothing can be in this one, so every element with a point is "
            + "outside for that reason. Ask about the other room, or delete or move this one.");
}
double storeyTop = -1.0;      // a height above floorZ; -1: no top
// VERSION 7: which level that top is, in words - always where a nearer one was passed
// by, else only when asked. And what stands over the room and above that top.
Func<bool, string> storeyWords = asked => "";
var aboveStorey = new List<ElementId>();
try
{
    var ownLevel = room.Level;
    if (ownLevel == null && floorKnown) voidNotRead.Add("level");
    if (ownLevel != null)
    {
        var every = new List<Tuple<double, string>>();
        var storeys = new List<Tuple<double, string>>();
        foreach (var level in new FilteredElementCollector(room.Document).OfClass(typeof(Level)).Cast<Level>())
        {
            var here = Tuple.Create(level.ProjectElevation, level.Name);
            every.Add(here);
            // One level's tick refused leaves the storey unknown: the catch below.
            var flag = level.get_Parameter(BuiltInParameter.LEVEL_IS_BUILDING_STORY);
            if (flag != null && flag.HasValue && flag.AsInteger() == 1) storeys.Add(here);
        }
        var at = ownLevel.ProjectElevation;
        // The height the room itself was given, above its level: its own numbers, or its
        // box where Revit gives none. 0 where neither can be read, and no level is passed by.
        var ownTop = roomBox != null ? roomBox.Max.Z - at : 0.0;
        try
        {
            var ownRoom = room as Room;
            var ownSpace = room as Space;
            var ownHeight = ownRoom != null ? ownRoom.UnboundedHeight : ownSpace != null ? ownSpace.UnboundedHeight : 0.0;
            if (ownHeight > 0) ownTop = (ownRoom != null ? ownRoom.BaseOffset : ownSpace.BaseOffset) + ownHeight;
        }
        catch (Exception) { }
        // VERSION 7: a level lower than half that height is not the storey above.
        var above = (storeys.Count > 0 ? storeys : every).Where(e => e.Item1 > at + tolerance).OrderBy(e => e.Item1).ToList();
        var tooLow = above.Where(e => e.Item1 - at < ownTop / 2.0).ToList();
        var next = above.FirstOrDefault(e => e.Item1 - at >= ownTop / 2.0);
        if (next != null)
        {
            storeyTop = next.Item1 - at;
            if (roomBox != null) storeyTop = Math.Max(storeyTop, roomBox.Max.Z - floorZ);
            // VERSION 6: and the top of the height the room itself was given.
            storeyTop = Math.Max(storeyTop, at + ownTop - floorZ);
        }
        var said = (next == null
                ? "No storey level stands above the level '" + ownLevel.Name + "', so nothing over this room is too high for it"
                : string.Format("The storey above the level '{0}' is taken as the level '{1}', {2:0} mm up",
                        ownLevel.Name, next.Item2, 304.8 * (next.Item1 - at))
                    + (storeyTop > next.Item1 - at + tolerance
                        ? string.Format(", and this room itself reaches {0:0} mm over its floor", 304.8 * storeyTop) : ""))
            + (tooLow.Count == 0 ? "" : ". Lower than half the room's own height, so not the storey above: "
                + string.Join(", ", tooLow.Select(e => string.Format("'{0}' ({1:0} mm up)", e.Item2, 304.8 * (e.Item1 - at)))));
        storeyWords = asked => asked || tooLow.Count > 0 ? said : "";
    }
}
catch (Exception) { storeyTop = -1.0; storeyWords = asked => ""; voidNotRead.Add("storey levels"); }
var leftUnknown = 0;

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
// How many were judged by the middle of their extent, and how many lie under the room's
// floor - counted in a block of their own, for a counter at the top of the script is printed.
Action<bool> byExtent = null;
Action underFloor = null;
Func<List<string>> judgedSo = null;
{
    var under = 0;
    var extentIn = 0;
    var extentOut = 0;
    byExtent = isIn => { if (isIn) extentIn++; else extentOut++; };
    underFloor = () => under++;
    judgedSo = () =>
    {
        var lines = new List<string>();
        if (under > 0)
            lines.Add(string.Format("{0} element(s) are in plan only of this room, below the room's floor: they are in "
                + "`outside`.", under));
        if (extentIn + extentOut > 0)
            lines.Add(string.Format("{0} element(s) have no point and no line of their own - a floor, a ceiling - and are "
                + "judged by the middle of their extent: {1} in the room, {2} outside.", extentIn + extentOut, extentIn, extentOut));
        return lines;
    };
}

var doorsCategory = new ElementId(BuiltInCategory.OST_Doors);
var windowsCategory = new ElementId(BuiltInCategory.OST_Windows);

foreach (var element in elements)
{
    if (element == null) continue;

    // VERSION 2: A DOOR OR WINDOW IN A WALL - by its From Room and To Room.
    var opening = element as FamilyInstance;
    string openingLabel = null;
    try
    {
        if (opening != null && opening.Category != null && opening.Host is Wall
            && (opening.Category.Id == doorsCategory || opening.Category.Id == windowsCategory))
        {
            var markParameter = opening.get_Parameter(BuiltInParameter.ALL_MODEL_MARK);
            var mark = markParameter == null ? "" : (markParameter.AsString() ?? "").Trim();
            openingLabel = (opening.Category.Id == doorsCategory ? "door " : "window ")
                + (mark.Length > 0 ? mark + " (id " + opening.Id + ")" : "id " + opening.Id + " (no Mark)");
        }
    }
    catch (Exception) { openingLabel = null; }

    string byPointBecause = null;
    if (openingLabel != null)
    {
        if (asRoom == null)
            byPointBecause = "From Room and To Room name rooms, not spaces";
        else if (roomPhase == null)
            byPointBecause = "the room's phase could not be read";
        else if (!asRoom.Document.Equals(opening.Document))
            byPointBecause = "the room is in another model";
        else
        {
            Room fromRoom = null;
            Room toRoom = null;
            var asked = false;
            try
            {
                fromRoom = opening.get_FromRoom(roomPhase);
                toRoom = opening.get_ToRoom(roomPhase);
                asked = true;
            }
            catch (Exception) { asked = false; }
            if (!asked)
                byPointBecause = "Revit would not give its From Room and To Room";
            else
            {
                var fromHere = fromRoom != null && fromRoom.Id == asRoom.Id;
                var toHere = toRoom != null && toRoom.Id == asRoom.Id;
                if (fromHere || toHere)
                {
                    inside.Add(element);
                    doorsAndWindows.Add(openingLabel + ": its " + (fromHere && toHere ? "From Room and its To Room"
                        : fromHere ? "From Room" : "To Room"));
                }
                else
                {
                    outside.Add(element.Id);
                    doorsAndWindows.Add(openingLabel + ": neither its From Room nor its To Room is this room");
                }
                continue;
            }
        }
    }

    var stands = standsAt(element);
    var point = stands.Item1;

    if (point == null || (asRoom == null && asSpace == null))
    {
        // Nothing to test with. Named rather than assumed outside - assuming
        // would drop it from a schedule with no trace, which is the failure
        // that only shows up when somebody counts on site.
        noPoint.Add(element.Id);
        continue;
    }

    bool within;
    try
    {
        within = asRoom != null
            ? asRoom.IsPointInRoom(point)
            : asSpace.IsPointInSpace(point);
    }
    catch (Exception)
    {
        noPoint.Add(element.Id);
        continue;
    }

    // VERSION 4: the storey is not known, so neither is the void above the room.
    if (!within && voidNotRead.Count > 0)
    {
        noPoint.Add(element.Id);
        leftUnknown++;
        continue;
    }

    // VERSION 3: IN THE CEILING VOID OF THIS ROOM - in plan of it, at or above
    // its floor and below the top of its storey.
    if (!within && floorKnown)
    {
        var above = point.Z - floorZ;
        // VERSION 7: one over the room and too high for its storey is outside as before,
        // and is named as that in `aboveStorey`.
        var tooHigh = storeyTop >= 0 && above >= storeyTop - tolerance;
        // And one under its floor, as the room's own floor slab is, is outside and counted -
        // asked only inside the room's box in plan, for a set may be a whole building.
        var tooLow = above < -tolerance;
        if (!tooLow || roomBox != null && point.X >= roomBox.Min.X - tolerance && point.X <= roomBox.Max.X + tolerance
            && point.Y >= roomBox.Min.Y - tolerance && point.Y <= roomBox.Max.Y + tolerance)
        {
            var inPlan = false;
            try
            {
                if (roomBox != null)
                {
                    var atMid = new XYZ(point.X, point.Y, (roomBox.Min.Z + roomBox.Max.Z) / 2.0);
                    inPlan = asRoom != null ? asRoom.IsPointInRoom(atMid) : asSpace.IsPointInSpace(atMid);
                }
                if (!inPlan)
                {
                    var atFloor = new XYZ(point.X, point.Y, floorZ);
                    inPlan = asRoom != null ? asRoom.IsPointInRoom(atFloor) : asSpace.IsPointInSpace(atFloor);
                }
            }
            catch (Exception) { if (tooHigh || tooLow) inPlan = false; else { noPoint.Add(element.Id); continue; } }
            if (inPlan && tooLow) underFloor();
            else if (inPlan && tooHigh) aboveStorey.Add(element.Id);
            else if (inPlan)
            {
                within = true;
                inCeilingVoid.Add(element.Id);
            }
        }
    }

    // One with an extent alone - a floor, a ceiling - is where its middle is, in or out, as
    // in the other two room cards, and `findings` says how many were judged that way.
    if (stands.Item2) byExtent(within);
    if (within) inside.Add(element);
    else outside.Add(element.Id);
    if (byPointBecause != null)
        doorsAndWindows.Add(openingLabel + ": judged by its point, " + (within ? "inside" : "outside") + " - "
            + byPointBecause);
}

if (leftUnknown > 0)
    findings.Add(string.Format("Revit would NOT give this room's {0}, so where its storey ends is not known. "
        + "{1} element(s) outside the room's own volume may be in the ceiling void above it: they are in `noPoint`, "
        + "neither inside nor outside.", string.Join(" and ", voidNotRead.ToArray()), leftUnknown));
// VERSION 7: which level the storey was taken to end at, wherever that decided something.
if (storeyWords(inCeilingVoid.Count + aboveStorey.Count > 0).Length > 0)
    findings.Add(storeyWords(true) + ".");
if (aboveStorey.Count > 0)
    findings.Add(string.Format("{0} element(s) stand over this room and ABOVE its storey: they are in `outside` for "
        + "their height alone, and named in `aboveStorey`.", aboveStorey.Count));
findings.AddRange(judgedSo());

elements = inside;
