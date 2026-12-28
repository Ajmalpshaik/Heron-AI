// NOT STANDALONE. Assumes `doc`, `elements`, `containerKind` and `includeLinks`
// are in scope; leaves `findings`, `groupNames`, `groupCounts`, `placed`,
// `unplaced`, `linksSearched`, `linkedMatches`, `elementContainers` and
// `refused` behind.
//
// READ ONLY. Opens no transaction and needs none.
//
// GROUP_AND_COUNT CANNOT DO THIS. It groups on a parameter, and most MEP
// elements have NO Room or Space parameter at all - a duct does not know which
// room it passes through. Asking through a lookup returns one large group of
// blanks and looks like an answer.
//
// PHASE IS NOT OFFERED HERE ON PURPOSE. "Count by phase created" looks like the
// same question; phase IS an ordinary parameter, so GROUP_AND_COUNT already does
// it, faster and exactly.
//
// THE TEST POINT TAKES THE CONTAINER'S Z, NOT THE ELEMENT'S. A room answers its
// containment test at its own level, and a diffuser sits at ceiling height - so
// testing the element's own Z reports everything as in no room.
//
// VERSION 3 (2026-11-20, row 5b-1858, issue #1060): ON STOREYS STACKED OVER ONE
// ANOTHER, THE ELEMENT'S OWN STOREY. That test is a test IN PLAN, so a space on
// Level 2 also said yes to a damper on Level 1 directly below it, and version 2
// took the FIRST container that said yes, in element-id order. Now every
// container is asked - ASSIGN_LOCATION_DATA version 3's rule: one is taken
// when the element is INSIDE it (Revit's test at the element's own point), or
// in plan of it and on its storey - not below its floor, not at or above the
// next STOREY level up (Building Story ticked; with none ticked, every level).
// Inside beats on-its-storey; between two on their storey, the one whose floor
// is nearest below. A container with no storey level above it has no top. (One
// with no storey level below it had no bottom either, until version 9.) Two
// equally good are counted in the first, as version 2 did, and findings counts
// them. An element in plan only of another storey's containers is counted in
// none, and findings counts those.
// The host's containers are still asked first; a link's only where none of the
// host's was taken.
//
// VERSION 4 (2026-12-03, row 5b-2057, issue #1457): A DEVICE IN THE CEILING
// VOID IS COUNTED IN THE ROOM BELOW IT - the owner's rule, accepted on issue
// #923 (row 5b-175, Q3) and #1457: plan position at the room's own height, on
// its own storey. On a scratch copy of Revit 2020's MEP sample this put 4 of
// 98 Level 1 air terminals in a room, where ASSIGN_LOCATION_DATA wrote a room
// on 97 and both agreed for spaces. The in-plan test asked only at the
// element's own point and at the container's location-point height; it now
// also asks at the MID-HEIGHT of the container's own box, first, as
// ASSIGN_LOCATION_DATA does - a height that is inside the room's volume
// whatever its base offset. And the top of its storey is the larger of the
// next storey level up and the container's own top (its Upper Limit and Limit
// Offset), as ASSIGN_LOCATION_DATA's is. Which of the two gave 4 against 97 was
// not run; the owed Revit run says. findings counts the elements taken in plan
// above a container's volume. Every other rule is version 3's.
//
// VERSION 5 (2026-12-03, row 158, issue #954, the owner's choice (a)): EACH
// ELEMENT WITH ITS ROOM. The sweep already finds each element's room, space or
// zone and only counted them, so "which room is each device in" had no read
// and was declared on ASSIGN_LOCATION_DATA, which WRITES the answer down
// (D-86). `elementContainers` now lists each element handed in - category,
// name, id - with the group it was counted in, the same group the counts
// use, so the two never disagree. The first 500 elements; past that one line
// says how many more and that the counts still hold them all. Nothing else
// changed: the same test, the same groups, the same counts.
//
// VERSION 6 (2026-12-21): THE ZONES OF REVIT 2026 AND 2027 ARE READ TOO. From
// 2026 an HVAC zone can be a system-zone - a GenericZone holding a list of
// spaces - and 2027 makes no other kind. Version 5 asked only Space.Zone, the
// older one. When that names no zone, or only the project's Default zone, the
// system-zones of the space's own model are asked which of them holds it. A
// space Space.Zone does place is answered as before. All of it is reached by
// name, so one source compiles on every release and does nothing before 2026.
// Whether 2027's Space.Zone also names such a zone has not been seen in Revit.
//
// VERSION 7 (row 5b-2505): THE DEFAULT ZONE IS NO ZONE. Version 6 counted an
// element whose space was never given a zone as in zone "Default" and as
// placed, where REPORT_HVAC_ZONES says of the same spaces that they are in no
// zone of their own. Both now say that, and such an element is in `unplaced`.
// Rooms and spaces are counted exactly as before.
//
// VERSION 9 (2026-12-28, row 5b-2886): THE HEIGHT A ROOM WAS GIVEN COUNTS. A ceiling
// cuts the box of a room, and a second level just above its own cuts its storey, so
// a device above that ceiling was in no room although the room's own height reaches
// it. The top is now the largest of three: the storey, the box, and the room's or
// space's own Unbounded Height from its own base. AND BELOW THE FLOOR IS OUT ON THE
// LOWEST STOREY TOO. Seen on Revit 2024: an air terminal 300 mm under the floor of a
// room on the lowest level was counted in it, where FILTER_ELEMENTS_IN_ROOM and
// ASSIGN_LOCATION_DATA leave it out. A floor slab, whose middle is under the room's
// floor, is now in no room there either, as it always was on the storeys above.
//
// VERSION 10 (2026-12-28, row 5b-3056): A LEVEL LOWER THAN HALF THE ROOM'S OWN HEIGHT IS
// NOT THE STOREY ABOVE IT, the rule FILTER_ELEMENTS_IN_ROOM version 7 and
// CHECK_ROOM_MEP_COMPLETENESS version 5 keep in the same words. A level 19 mm above a
// room's own ended its storey, and a device over the room's own height was in none.
// `findings` names the level taken, the ones passed by, and how many stand above it. A
// model without such a level is counted as before. AND AN ELEMENT ALONG A LINE STANDS AT
// THE MIDDLE OF THE LINE (row 5b-3085), as in those two cards; the middle of its extent,
// which this card took, is the same place for a straight run and not for a bent one.
//
// VERSION 3: A ROOM'S NAME IS ITS NAME PARAMETER. Revit's `Name` of a room or
// space already carries its number, so version 2's label read "Room 1 1"
// (its own proof). The label is ROOM_NAME and the number, as
// ASSIGN_LOCATION_DATA reads them. And with includeLinks, a link that is NOT
// LOADED is named in linkedMatches - version 2 skipped it without a word.
//
// A ZONE IS ONE HOP FURTHER: the containing space is found first, then that
// space's zone. "No space" and "the space has no zone" are two different
// failures for two different people, so they are two groups.
//
// AN UNPLACED OR UNENCLOSED CONTAINER IS SKIPPED, NOT ASKED. Its test cannot
// mean anything, and asking it is how an element gets filed under a room that is
// not on the drawing.
//
// LINKED ROOMS AND SPACES ARE CONTAINERS ONLY WHEN ASKED FOR - D-59. This is
// the fragment a federated job needs most: the ducts are in this model and the
// ROOMS ARE IN THE ARCHITECTURAL LINK, so host-only answers "in no room" for
// every one of them. Absent `includeLinks` means host only, which is what this
// did before and what its proof measured.
//
// When it is set, each loaded link's placed and enclosed rooms (or spaces) are
// asked AFTER the host's own, so a host container still wins where both
// answer. The element's point is moved into the link through each placement's
// inverse transform, and the container's own Z is then taken there, as for a
// host container. A linked group is named "<link> :: <room>", so two models
// with a room of the same name stay two groups. The ELEMENTS are still only
// the host's own, handed in as before - nothing from a link is selected or
// carried (FRAGMENT-ISSUES row 75).
//
// NESTED LINKS ARE NOT READ, AND THE ANSWER COUNTS THEM - see
// FILTER_ELEMENTS_BY_CATEGORY, which carries the same rule.

var findings = new List<string>();
var groupNames = new List<string>();
var groupCounts = new List<int>();
var placed = 0;
var unplaced = 0;
var refused = "";
// VERSION 5: one line per element handed in, with the group it was counted in.
var elementContainers = new List<string>();
var listedLimit = 500;
var notListed = 0;

var kind = (containerKind ?? "").Trim().ToLower();

var rooms = new List<Room>();
var spaces = new List<Space>();
var skippedContainers = 0;

// ---- D-59: which links, only when asked for --------------------------------

var linksSearched = 0;
var linkedMatches = new List<string>();
var linkedTotal = 0;
var nestedLinks = 0;
var linkBlocked = "";

// One entry per link FILE, keyed by link type - a file placed twice is one
// model placed twice, and counting placements would report a job with four
// links as having nine. LIST_LINKED_MODELS' rule, as REPORT_AREAS applies it.
var linkTypes = new List<ElementId>();
var linkDocs = new List<Document>();
var linkPlacements = new List<List<RevitLinkInstance>>();
var notLoaded = new List<string>();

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
        if (linked == null)
        {
            // VERSION 3: named, never skipped silently (row 5b-1858 (4)).
            var unloadedName = "";
            try { var linkType = doc.GetElement(typeId); unloadedName = linkType == null ? instance.Name : linkType.Name; }
            catch (Exception) { unloadedName = instance.Name; }
            if (!notLoaded.Contains(unloadedName)) notLoaded.Add(unloadedName);
            continue;
        }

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

// Containers from the links: the element, the transform INTO its link, and
// the link's name - one row per placement, because a file placed twice
// occupies two places.
var linkedRooms = new List<Room>();
var linkedRoomsTo = new List<Transform>();
var linkedRoomsFrom = new List<string>();
var linkedSpaces = new List<Space>();
var linkedSpacesTo = new List<Transform>();
var linkedSpacesFrom = new List<string>();
var linkedSkipped = 0;
var linkedLanded = 0;

if (kind == "room")
{
    foreach (var element in new FilteredElementCollector(doc)
        .OfCategory(BuiltInCategory.OST_Rooms).WhereElementIsNotElementType())
    {
        var room = element as Room;
        if (room == null) continue;
        // Area is inherited from SpatialElement. Zero means unplaced or
        // unenclosed, and such a room's containment test means nothing.
        if (room.Area <= 0.0) { skippedContainers++; continue; }
        rooms.Add(room);
    }
}
else if (kind == "space" || kind == "zone")
{
    foreach (var element in new FilteredElementCollector(doc)
        .OfCategory(BuiltInCategory.OST_MEPSpaces).WhereElementIsNotElementType())
    {
        var space = element as Space;
        if (space == null) continue;
        if (space.Area <= 0.0) { skippedContainers++; continue; }
        spaces.Add(space);
    }
}

// An unknown container kind reads nothing anywhere - the findings say why -
// so no link is claimed as read.
if (kind != "room" && kind != "space" && kind != "zone" && linkDocs.Count > 0)
    linkBlocked = "Links NOT read: no container kind to look for - see findings";

for (var i = 0; i < linkDocs.Count && linkBlocked.Length == 0; i++)
{
    var linked = linkDocs[i];
    var usable = 0;

    var inLink = new List<SpatialElement>();
    try
    {
        if (kind == "room")
        {
            foreach (var element in new FilteredElementCollector(linked)
                .OfCategory(BuiltInCategory.OST_Rooms).WhereElementIsNotElementType())
            {
                var room = element as Room;
                if (room == null) continue;
                if (room.Area <= 0.0) { linkedSkipped++; continue; }
                inLink.Add(room);
            }
        }
        else if (kind == "space" || kind == "zone")
        {
            foreach (var element in new FilteredElementCollector(linked)
                .OfCategory(BuiltInCategory.OST_MEPSpaces).WhereElementIsNotElementType())
            {
                var space = element as Space;
                if (space == null) continue;
                if (space.Area <= 0.0) { linkedSkipped++; continue; }
                inLink.Add(space);
            }
        }
    }
    catch (Exception) { }

    foreach (var placement in linkPlacements[i])
    {
        Transform toLink = null;
        try { toLink = placement.GetTotalTransform().Inverse; }
        catch (Exception) { toLink = null; }
        if (toLink == null) continue;

        foreach (var container in inLink)
        {
            var room = container as Room;
            var space = container as Space;
            if (room != null)
            {
                linkedRooms.Add(room); linkedRoomsTo.Add(toLink); linkedRoomsFrom.Add(linked.Title);
            }
            else if (space != null)
            {
                linkedSpaces.Add(space); linkedSpacesTo.Add(toLink); linkedSpacesFrom.Add(linked.Title);
            }
        }
    }

    usable = inLink.Count;
    linksSearched++;
    linkedMatches.Add(string.Format("{0}: {1} placed and enclosed {2}(s) asked", linked.Title,
        usable, kind == "room" ? "room" : "space"));
}

if (linkedSkipped > 0)
    linkedMatches.Add(string.Format("{0} linked {1}(s) are UNPLACED or UNENCLOSED and were not asked",
        linkedSkipped, kind == "room" ? "room" : "space"));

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

// VERSION 3: a room's or space's label - its Name PARAMETER and its number.
Func<SpatialElement, string> labelOf = container =>
{
    var shownName = "";
    try
    {
        var p = container.get_Parameter(BuiltInParameter.ROOM_NAME);
        shownName = p == null ? "" : (p.AsString() ?? "");
    }
    catch (Exception) { shownName = ""; }
    var shownNumber = "";
    try { shownNumber = container.Number ?? ""; } catch (Exception) { }
    return (shownName + " " + shownNumber).Trim();
};

// VERSION 3: THE STOREY each container's floor sits on, in its own document.
// The levels with Building Story ticked - every level where none is - and for
// a container the height to the next one up. A DIFFERENCE of two elevations, so
// it means the same in a link.
var tolerance = 1.0 / 304.8;
Func<Document, List<Tuple<double, string>>> storeyElevationsIn = inDoc =>
{
    var every = new List<Tuple<double, string>>();
    var storeys = new List<Tuple<double, string>>();
    try
    {
        foreach (var level in new FilteredElementCollector(inDoc).OfClass(typeof(Level)).Cast<Level>())
        {
            var here = Tuple.Create(level.ProjectElevation, level.Name);
            every.Add(here);
            Parameter flag = null;
            try { flag = level.get_Parameter(BuiltInParameter.LEVEL_IS_BUILDING_STORY); } catch (Exception) { flag = null; }
            if (flag != null && flag.HasValue && flag.AsInteger() == 1) storeys.Add(here);
        }
    }
    catch (Exception) { }
    return storeys.Count > 0 ? storeys : every;
};
// VERSION 7: A WORKING TABLE LIVES INSIDE A BLOCK, HERE AND TWICE BELOW. Left at
// the top of the script it was printed in the answer.
// Height up to the storey above (-1: none), and which level that is in words - for
// one container. VERSION 10: a level lower than half the container's own height above
// its level is passed by; `storeysPassedBy` says where that was so.
Func<SpatialElement, Tuple<double, string>> storeyOf = null;
Func<List<string>> storeysPassedBy = null;
// And the elements counted in none because they stand above a storey, by the level it ends at.
Action<string> standsAbove = null;
Func<List<string>> abovesFound = null;
{
var tops = new Dictionary<string, int>();
standsAbove = words =>
{
    if (words.Length == 0) return;
    int soFar;
    tops.TryGetValue(words, out soFar);
    tops[words] = soFar + 1;
};
abovesFound = () => tops.Select(each => string.Format("{0} element(s) stand over a {1} and ABOVE its storey, and are "
    + "counted in none for their height alone. {2}", each.Value, kind == "room" ? "room" : "space", each.Key)).ToList();
var storeyCache = new Dictionary<Document, List<Tuple<double, string>>>();
var storeyFound = new Dictionary<Document, Dictionary<ElementId, Tuple<double, string>>>();
var passedBy = new Dictionary<string, int>();
storeysPassedBy = () => passedBy.Select(each => each.Key + ". So for " + each.Value + " "
    + (kind == "room" ? "room" : "space") + "(s)").ToList();
storeyOf = container =>
{
    Dictionary<ElementId, Tuple<double, string>> inDoc;
    if (!storeyFound.TryGetValue(container.Document, out inDoc))
    {
        inDoc = new Dictionary<ElementId, Tuple<double, string>>();
        storeyFound[container.Document] = inDoc;
    }
    Tuple<double, string> known;
    if (inDoc.TryGetValue(container.Id, out known)) return known;

    Level own = null;
    try { own = container.Level; } catch (Exception) { own = null; }
    if (own == null) return inDoc[container.Id] = Tuple.Create(-1.0, "");
    List<Tuple<double, string>> levels;
    if (!storeyCache.TryGetValue(container.Document, out levels))
    {
        levels = storeyElevationsIn(container.Document);
        storeyCache[container.Document] = levels;
    }
    var at = own.ProjectElevation;
    // The height the container itself was given, above its level: its own numbers, or its
    // box where Revit gives none. 0 where neither can be read, and no level is passed by.
    var ownTop = 0.0;
    try
    {
        var asRoom = container as Room;
        var asSpace = container as Space;
        var ownHeight = asRoom != null ? asRoom.UnboundedHeight : asSpace != null ? asSpace.UnboundedHeight : 0.0;
        if (ownHeight > 0) ownTop = (asRoom != null ? asRoom.BaseOffset : asSpace.BaseOffset) + ownHeight;
        else
        {
            var itsBox = container.get_BoundingBox(null);
            if (itsBox != null) ownTop = itsBox.Max.Z - at;
        }
    }
    catch (Exception) { ownTop = 0.0; }
    var over = levels.Where(e => e.Item1 > at + tolerance).OrderBy(e => e.Item1).ToList();
    var tooLow = over.Where(e => e.Item1 - at < ownTop / 2.0).ToList();
    var next = over.FirstOrDefault(e => e.Item1 - at >= ownTop / 2.0);
    var said = next == null ? "No storey level stands above the level '" + own.Name + "'"
        : string.Format("The storey above the level '{0}' is taken as the level '{1}', {2:0} mm up", own.Name, next.Item2,
            304.8 * (next.Item1 - at));
    if (tooLow.Count > 0)
    {
        var how = said + string.Format(". Lower than half the {0}'s own height, so not the storey above: ", kind == "room" ? "room" : "space")
            + string.Join(", ", tooLow.Select(e => string.Format("'{0}' ({1:0} mm up)", e.Item2, 304.8 * (e.Item1 - at))));
        int soFar;
        passedBy.TryGetValue(how, out soFar);
        passedBy[how] = soFar + 1;
    }
    return inDoc[container.Id] = Tuple.Create(next == null ? -1.0 : next.Item1 - at, said);
};
}

var tiesTakenFirst = 0;
var otherStoreyOnly = 0;
// VERSION 4: elements taken in plan of a container while above its volume -
// in the ceiling void of the room below.
var aboveItsVolume = 0;

// VERSION 4: each container's own box, in its own document - read once.
Func<SpatialElement, BoundingBoxXYZ> boxOf = null;
{
var boxCache = new Dictionary<Document, Dictionary<ElementId, BoundingBoxXYZ>>();
boxOf = container =>
{
    Dictionary<ElementId, BoundingBoxXYZ> inDoc;
    if (!boxCache.TryGetValue(container.Document, out inDoc))
    {
        inDoc = new Dictionary<ElementId, BoundingBoxXYZ>();
        boxCache[container.Document] = inDoc;
    }
    BoundingBoxXYZ box;
    if (!inDoc.TryGetValue(container.Id, out box))
    {
        try { box = container.get_BoundingBox(null); } catch (Exception) { box = null; }
        inDoc[container.Id] = box;
    }
    return box;
};
}

// The container for one point among a list of them, each with the transform
// INTO its document (null for this model's own): -1 when none is taken.
// otherStorey is set when one was in plan of it and turned down for its height, and
// aboveIt (version 10) holds, for one ABOVE a storey, which level that storey ends at.
Func<XYZ, List<SpatialElement>, List<Transform>, Tuple<int, bool, string>> chooseAmong = (point, containers, intoDocs) =>
{
    var best = -1;
    var bestRank = 9;
    var bestGap = double.MaxValue;
    var tie = false;
    var otherStorey = false;
    var aboveIt = "";
    for (var c = 0; c < containers.Count; c++)
    {
        var container = containers[c];
        var local = intoDocs == null || intoDocs[c] == null ? point : intoDocs[c].OfPoint(point);
        var asRoom = container as Room;
        var asSpace = container as Space;
        if (asRoom == null && asSpace == null) continue;
        var at = container.Location as LocationPoint;
        var floorZ = at != null && at.Point != null ? at.Point.Z : local.Z;
        var box = boxOf(container);

        bool inside, inPlan;
        try
        {
            inside = asRoom != null ? asRoom.IsPointInRoom(local) : asSpace.IsPointInSpace(local);
            inPlan = inside;
            // VERSION 4: in plan at the mid-height of the container's own box
            // first - inside its volume whatever its base offset.
            if (!inPlan && box != null)
            {
                var atMid = new XYZ(local.X, local.Y, (box.Min.Z + box.Max.Z) / 2.0);
                inPlan = asRoom != null ? asRoom.IsPointInRoom(atMid) : asSpace.IsPointInSpace(atMid);
            }
            if (!inPlan)
            {
                var atFloor = new XYZ(local.X, local.Y, floorZ);
                inPlan = asRoom != null ? asRoom.IsPointInRoom(atFloor) : asSpace.IsPointInSpace(atFloor);
            }
        }
        catch (Exception) { continue; }
        if (!inPlan) continue;

        var rank = 0;
        var gap = 0.0;
        if (!inside)
        {
            var storey = storeyOf(container);
            var above = local.Z - floorZ;
            // Below its floor - version 9: on the lowest storey too, as in the other cards.
            if (above < -tolerance) { otherStorey = true; continue; }
            // VERSION 4: the top of its storey is the larger of the next storey
            // level up and the container's own top.
            var top = storey.Item1;
            if (top >= 0 && box != null) top = Math.Max(top, box.Max.Z - floorZ);
            // VERSION 9: and the top of the height the container itself was given.
            if (top >= 0)
            {
                try
                {
                    var ownHeight = asRoom != null ? asRoom.UnboundedHeight : asSpace.UnboundedHeight;
                    var ownLevel = container.Level;
                    if (ownHeight > 0 && ownLevel != null)
                        top = Math.Max(top, ownLevel.ProjectElevation
                            + (asRoom != null ? asRoom.BaseOffset : asSpace.BaseOffset) + ownHeight - floorZ);
                }
                catch (Exception) { }
            }
            if (top >= 0 && above >= top - tolerance) { otherStorey = true; aboveIt = storey.Item2; continue; } // above its storey
            rank = 1;
            gap = Math.Abs(above);
        }
        if (rank < bestRank || (rank == bestRank && gap < bestGap - tolerance))
        {
            best = c; bestRank = rank; bestGap = gap; tie = false;
        }
        else if (rank == bestRank && Math.Abs(gap - bestGap) <= tolerance) tie = true;
    }
    if (best >= 0 && tie) tiesTakenFirst++;
    if (best >= 0 && bestRank == 1) aboveItsVolume++;
    return Tuple.Create(best, otherStorey, aboveIt);
};

// VERSION 6: the system-zones holding each space, one map per model, built the
// first time a space with no older zone is met.
Func<Space, List<string>> systemZonesOf = null;
{
var systemZonesIn = new Dictionary<Document, Dictionary<ElementId, List<string>>>();
systemZonesOf = space =>
{
    Dictionary<ElementId, List<string>> bySpace;
    if (!systemZonesIn.TryGetValue(space.Document, out bySpace))
    {
        bySpace = new Dictionary<ElementId, List<string>>();
        systemZonesIn[space.Document] = bySpace;
        var zoneClass = typeof(Element).Assembly.GetType(typeof(Element).Namespace + ".Analysis.GenericZone");
        var readSpaces = zoneClass == null ? null : zoneClass.GetMethod("GetSpaceIds", Type.EmptyTypes);
        var readDomain = zoneClass == null ? null : zoneClass.GetMethod("GetDomainData", Type.EmptyTypes);
        if (readSpaces != null && readDomain != null)
        {
            var found = new List<Element>();
            try { found = new FilteredElementCollector(space.Document).OfClass(zoneClass).ToElements().ToList(); }
            catch (Exception) { }
            foreach (var each in found)
            {
                // An electrical load area is a GenericZone as well, and one
                // drawn as a sketch holds no list of spaces and throws.
                try
                {
                    var domain = readDomain.Invoke(each, null);
                    if (domain == null || domain.GetType().Name != "SystemZoneData") continue;
                    foreach (var id in (IEnumerable<ElementId>)readSpaces.Invoke(each, null))
                    {
                        if (!bySpace.ContainsKey(id)) bySpace[id] = new List<string>();
                        if (!bySpace[id].Contains(each.Name)) bySpace[id].Add(each.Name);
                    }
                }
                catch (Exception) { }
            }
        }
    }
    List<string> names;
    return bySpace.TryGetValue(space.Id, out names) ? names : new List<string>();
};
}

Func<Element, string> groupFor = element =>
{
    var point = standsAt(element).Item1;
    if (point == null) return "(no location Revit can read)";

    if (kind == "room")
    {
        var inHost = chooseAmong(point, rooms.Cast<SpatialElement>().ToList(), null);
        if (inHost.Item1 >= 0) return labelOf(rooms[inHost.Item1]);

        // The links' rooms, only where none of the host's was taken.
        var fromLink = chooseAmong(point, linkedRooms.Cast<SpatialElement>().ToList(), linkedRoomsTo);
        if (fromLink.Item1 >= 0)
        {
            linkedLanded++;
            return linkedRoomsFrom[fromLink.Item1] + " :: " + labelOf(linkedRooms[fromLink.Item1]);
        }
        // Told once: above a storey, or else under a floor.
        var aboveRoom = inHost.Item3.Length > 0 ? inHost.Item3 : fromLink.Item3;
        if ((inHost.Item2 || fromLink.Item2) && aboveRoom.Length == 0) otherStoreyOnly++;
        standsAbove(aboveRoom);
        return "(in no room)";
    }

    Space containing = null;
    var containingFrom = "";
    var hostSpace = chooseAmong(point, spaces.Cast<SpatialElement>().ToList(), null);
    var turnedDown = hostSpace.Item2;
    var aboveSpace = hostSpace.Item3;
    if (hostSpace.Item1 >= 0) containing = spaces[hostSpace.Item1];
    else
    {
        // The links' spaces, only where none of the host's was taken.
        var linkedSpace = chooseAmong(point, linkedSpaces.Cast<SpatialElement>().ToList(), linkedSpacesTo);
        turnedDown = turnedDown || linkedSpace.Item2;
        if (aboveSpace.Length == 0) aboveSpace = linkedSpace.Item3;
        if (linkedSpace.Item1 >= 0)
        {
            containing = linkedSpaces[linkedSpace.Item1];
            containingFrom = linkedSpacesFrom[linkedSpace.Item1] + " :: ";
            linkedLanded++;
        }
    }
    if (containing == null && turnedDown && aboveSpace.Length == 0) otherStoreyOnly++;
    if (containing == null) standsAbove(aboveSpace);

    if (kind == "space")
    {
        return containing != null
            ? containingFrom + labelOf(containing)
            : "(in no space)";
    }

    // "zone" - and the two ways it can miss are different jobs for different
    // people, so they are different groups.
    if (containing == null) return "(in no space, so no zone either)";
    var zone = containing.Zone;
    var isDefault = false;
    if (zone != null)
    {
        // Gone from 2027's Zone, so read by name.
        var defaultFlag = zone.GetType().GetProperty("IsDefaultZone");
        try { isDefault = defaultFlag != null && (bool)defaultFlag.GetValue(zone, null); } catch (Exception) { }
    }
    if (zone == null || isDefault)
    {
        var newer = systemZonesOf(containing);
        if (newer.Count > 0)
            return containingFrom + string.Join(" + ", newer.OrderBy(each => each, StringComparer.Ordinal).ToArray());
    }
    // VERSION 7: the Default zone is where Revit keeps every space nobody gave a
    // zone, so it is no zone - REPORT_HVAC_ZONES' words, and counted in `unplaced`.
    if (isDefault) return "(in no zone of their own - the Default zone)";
    return zone != null ? containingFrom + zone.Name : "(the space it is in has no zone)";
};

if (kind != "room" && kind != "space" && kind != "zone")
{
    // VERSION 8 (row 5b-2592): a refusal, in `refused` as text, so the answer's
    // first line reads REFUSED and never "0 counted".
    refused = "'" + (containerKind ?? "") + "' is not something this counts by, so NOTHING was counted. "
        + "Give room, space or zone";
    findings.Add(refused);
}
else if (elements == null || elements.Count == 0)
{
    findings.Add("No elements were handed in, so there is nothing to count. That is not a model with "
        + "no elements in any " + kind);
}
else if ((kind == "room" && rooms.Count + linkedRooms.Count == 0)
         || (kind != "room" && spaces.Count + linkedSpaces.Count == 0))
{
    findings.Add("This model has no placed and enclosed " + (kind == "room" ? "room" : "space")
        + " at all" + (skippedContainers > 0
            ? " - " + skippedContainers + " were found but are unplaced or unenclosed, so their "
                + "containment test means nothing"
            : "")
        + ". EVERY element would report as being in none, and that says nothing about the elements");
}
else
{
    var index = new Dictionary<string, int>();

    foreach (var element in elements)
    {
        if (element == null || !element.IsValidObject) continue;

        var group = groupFor(element);
        var known = 0;
        if (index.TryGetValue(group, out known))
        {
            groupCounts[known] = groupCounts[known] + 1;
        }
        else
        {
            index[group] = groupNames.Count;
            groupNames.Add(group);
            groupCounts.Add(1);
        }

        if (group.StartsWith("(")) unplaced++; else placed++;

        // VERSION 5: the element named as a modeller sees it, and its group.
        if (elementContainers.Count < listedLimit)
        {
            var categoryName = "";
            try { categoryName = element.Category == null ? "" : element.Category.Name; } catch (Exception) { }
            var elementName = "";
            try { elementName = element.Name ?? ""; } catch (Exception) { }
            elementContainers.Add(string.Format("{0}{1} (id {2}): {3}",
                categoryName.Length > 0 ? categoryName + " - " : "", elementName,
                element.Id.ToString(), group));
        }
        else notListed++;
    }

    if (notListed > 0)
        elementContainers.Add(string.Format("{0} more element(s) not listed here - the first {1} are; "
            + "the counts above still hold every one", notListed, listedLimit));

    // Largest group first, by a plain selection pass over the two lists together
    // - which keeps them honestly in step at these sizes.
    var taken = new List<bool>();
    for (var i = 0; i < groupNames.Count; i++) taken.Add(false);

    while (true)
    {
        var best = -1;
        for (var i = 0; i < groupNames.Count; i++)
        {
            if (taken[i]) continue;
            if (best < 0 || groupCounts[i] > groupCounts[best]) best = i;
        }
        if (best < 0) break;
        taken[best] = true;
        findings.Add(string.Format("  {0,-46} {1}", groupNames[best], groupCounts[best]));
    }
}

if (otherStoreyOnly > 0)
    findings.Add(string.Format("{0} element(s) were in plan only of a {1} on ANOTHER STOREY - below its "
        + "floor - and are counted in none: a {1} is taken only for an element inside it or on its "
        + "own storey (version 3, row 5b-1858)", otherStoreyOnly, kind == "room" ? "room" : "space"));
// VERSION 10: which level each storey was taken to end at, where that left one out, and
// where a nearer level was passed by. Four of each, and how many more.
foreach (var lines in new[] { abovesFound(), storeysPassedBy() })
{
    findings.AddRange(lines.Take(4));
    if (lines.Count > 4) findings.Add("and " + (lines.Count - 4) + " more level(s) read the same way");
}
if (aboveItsVolume > 0)
    findings.Add(string.Format("{0} element(s) sat above their {1}'s volume - in the ceiling void - and were counted "
        + "in the {1} below them, on its storey (version 4, row 5b-2057)", aboveItsVolume,
        kind == "room" ? "room" : "space"));
if (tiesTakenFirst > 0)
    findings.Add(string.Format("{0} element(s) were equally in two {1}s - overlapping ones - and were counted in "
        + "the first", tiesTakenFirst, kind == "room" ? "room" : "space"));

if (skippedContainers > 0)
{
    findings.Add(string.Format("{0} {1}(s) in this model are UNPLACED or UNENCLOSED and were not asked. "
        + "Anything actually sitting in one of those reports as being in none, and a model full of them "
        + "is the real finding here",
        skippedContainers, kind == "room" ? "room" : "space"));
}

if (refused.Length == 0) findings.Insert(0, string.Format("{0} element(s) counted by {1}: {2} landed in one, {3} did not. "
    + "Containment is tested GEOMETRICALLY - in plan at the container's own height, then on the element's "
    + "own storey (version 3) - these elements carry no "
    + "{1} parameter to group by, which is why a parameter lookup returns one large group of blanks",
    placed + unplaced, kind, placed, unplaced));

linkedTotal = linkedLanded;

// THE ANSWER SAYS WHAT IT READ. Asked-and-found, asked-and-none-loaded and not
// asked read differently on purpose - D-59's own worked example.
if (!includeLinks)
    linkedMatches.Insert(0, "Host model only - links not read");
else if (linkBlocked.Length > 0)
    linkedMatches.Insert(0, linkBlocked);
else if (linksSearched == 0)
    linkedMatches.Insert(0, "Links asked for, NONE loaded - host only");
else
    linkedMatches.Insert(0, string.Format("{0} link(s) read: {1} element(s) landed in a linked "
        + "container", linksSearched, linkedTotal));

if (includeLinks && notLoaded.Count > 0)
    linkedMatches.Add(string.Format("{0} link(s) NOT LOADED, so their rooms and spaces were NOT asked: {1} - "
        + "an element in one of those is counted in none", notLoaded.Count, string.Join(", ", notLoaded)));

if (includeLinks && nestedLinks > 0)
    linkedMatches.Add(string.Format("{0} link placement(s) nested inside those links were NOT "
        + "read", nestedLinks));

if (linksSearched > 0)
    linkedMatches.Add("Linked rooms and spaces are used only as containers - every element "
        + "counted is this model's own, handed in as before");
