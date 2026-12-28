// NOT STANDALONE. Assumes `doc`, `view`, `elements`, `direction`, `offsetMm`,
// `withOverall` and `side` are in scope; leaves `created`, `measured`,
// `noFaces`, `findings`, `segmentsDisagree`, `noOpeningFaces`, `notAWall`,
// `sideUsed`, `notShown` and `refusal` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). One call is one undo entry.
//
// ONE DIMENSION STRING PER ELEMENT, through every face of it that faces one
// way - the layers of a wall in a plan or a section, the build-up of a floor
// or a roof in a section, the base, sill, head and top of a wall in an
// elevation, the grid lines of a curtain wall, and - `along` a wall in a plan
// - its ends and the jambs of every opening cut through it.
//
//   direction   "across"     - a wall's thickness, a floor's or roof's depth, a
//                              straight duct or tray square to its run (version 4)
//               "along"      - down a wall's length: ends and jambs
//               "horizontal" - the view's own left to right
//               "vertical"   - the view's own bottom to top
//               EMPTY means across.
//
// THE FACES ARE THE ELEMENT'S OWN SOLID FACES. A compound wall or floor is
// read as Revit gives its geometry; each planar face whose normal runs the
// asked way is a reference, and faces at one position count once. An opening
// cuts the wall, so its sill and head are faces of the wall - the elevation
// string comes from the wall, not from the window - and so are its jambs: the
// plan string along a wall is taken off the WALL, never off the door, whose
// own left and right references are planes with no position to order them by
// (an unordered set gives a scrambled string that still looks like a
// dimension). A curtain wall offers its grid lines instead, each crossing the
// asked direction.
//
// The string sits through the middle of the element, moved offsetMm sideways
// in the view (0 runs through the middle). A family instance is refused here:
// CREATE_DIMENSION strings those by their centre references.
//
// READ BACK: each string's segments are read from the dimension Revit made.
//
// VERSION 2 (2026-11-01) - DIMENSION_WALL_OPENINGS MERGED IN, AND WHAT IT HAD
// THAT THIS LACKED:
//
//   ROOMS ARE ACCEPTED FOR THEIR WALLS. "Dimension room 4's walls" is how the
//   job is asked; a room, space or area handed in resolves to the walls on its
//   boundary, each once.
//
//   `withOverall` - a second, overall string twice the offset out, from the
//   first face to the last. It needs an offset: at 0 it would sit on top of
//   the running string, so it is not drawn and the line says so.
//
//   THE SEGMENTS MUST ADD UP, AND THAT CHECK IS BUILT IN. A join notch or a
//   second solid can leave an extra face, and an extra face is an extra
//   segment that still reads as a valid dimension; references out of order
//   overlap. Every string's segments are summed and compared with the overall
//   dimension when one was drawn, and with the distance between its first and
//   last face otherwise - more than 1 mm apart and the element is named in
//   `segmentsDisagree`. That card checked only with the overall drawn; the
//   check on every string is the safer of the two.
//
//   `side` - which side of a WALL the strings go, `along` it in a plan:
//   right or left of the wall as drawn (its location line, start to end);
//   outside, away from the rooms (a room or space found 300 mm clear of one
//   face and not the other; with rooms on both sides or neither, an Exterior
//   wall type's own exterior face, any other wall the side farther from the
//   middle of the walls joined to it, and only on a tie the exterior face);
//   inside, the opposite. Left out ("keep") is this card's own placement,
//   unchanged. Named, only walls are dimensioned - anything else goes to
//   `notAWall` - and each wall's line in `sideUsed` says which side, in plan
//   words, and why. A side this does not know, a side with a direction other
//   than along, or a side in a view that is not a plan is refused WHOLE,
//   nothing drawn: a misspelt side drawing every string on a default side
//   looks like it worked.
//
//   `noOpeningFaces` - walls dimensioned along their run that offered fewer
//   than two faces, or whose run is not a straight line: a CURVED WALL has no
//   single direction to project faces onto, and is refused rather than strung
//   along the view's horizontal, which version 1 did. They are in `noFaces`
//   too.
//
//   A REFUSAL BY REVIT is caught per element, as version 1 did; the overall's
//   refusal costs the overall, never the running string.
//
// VERSION 3 (2026-12-28, row 5b-2700) - AN ELEMENT THIS VIEW DOES NOT SHOW GETS
// NO STRING. On Revit 2024, in a plan whose crop left the wall out, version 2
// drew its string, kept it and read it back, and nobody could see it. Now it is
// left out, named in `notShown`, and the rest are strung. `refusal` is handed
// back too: when not one string is drawn, for this or any other reason, it says
// why in an output of its own and not only in `measured`.
//
// VERSION 4 (2026-12-28, row 5b-2915) - ACROSS A DUCT IS SQUARE TO ITS RUN. Up and
// down, a floor's way, it ran into the view of every plan, so a duct, a pipe or a
// cable tray was refused there. Walls, floors and roofs are as version 3, and so
// is a run that goes into the view.
//
// VERSION 5 (2026-12-28, row 5b-3135) - OUTSIDE IS ASKED AT NINE POINTS. A partition
// meeting the wall at its middle hid the rooms, and the string was drawn inside. A
// side no room could tell is named in `findings`. An overall over two references is
// not drawn twice, and a wall measured to its own ends at a corner is said.

const double MmPerFoot = 304.8;
var created = new List<ElementId>();
var noFaces = new List<ElementId>();
var segmentsDisagree = new List<ElementId>();
var noOpeningFaces = new List<ElementId>();
var notAWall = new List<ElementId>();
var sideUsed = new List<string>();
var sideGuessed = new List<ElementId>();    // version 5
var atACorner = new List<ElementId>();      // version 5: strung along, and another wall is joined to an end
var lines = new List<string>();
var findings = new List<string>();
string refusal = null;

var way = (direction ?? "").Trim().ToLowerInvariant();
if (way == "") way = "across";

// "keep" is what a left-out side arrives as (the card's `absent: keep`); empty
// reads the same. Either is version 1's placement exactly.
var sideMode = (side ?? "").Trim().ToLowerInvariant();
if (sideMode == "keep") sideMode = "";
bool sideNamed = sideMode.Length > 0;

if (way != "across" && way != "along" && way != "horizontal" && way != "vertical")
    refusal = "\"" + direction + "\" is not across, along, horizontal or vertical. NOTHING WAS DRAWN.";
else if (view == null) refusal = "No view was given. NOTHING WAS DRAWN.";
else if (view is View3D || view.ViewType == ViewType.Schedule || view.ViewType == ViewType.DrawingSheet)
    refusal = "\"" + view.Name + "\" is not a plan, section, elevation or detail view - a dimension is drawn in one of those. NOTHING WAS DRAWN.";
else if (sideNamed && sideMode != "right" && sideMode != "left" && sideMode != "outside" && sideMode != "inside")
    refusal = "side \"" + side + "\" is not one this knows - leave it out, or say outside, inside, left or right. NOTHING WAS DRAWN.";
else if (sideNamed && way != "along")
    refusal = "side places the strings beside a wall dimensioned ALONG its run - with direction " + way + " there is no wall side to choose. Leave side out, or ask for along. NOTHING WAS DRAWN.";
else if (sideNamed && Math.Abs(view.ViewDirection.Normalize().DotProduct(XYZ.BasisZ)) < 0.99)
    refusal = "side places the strings beside a wall in a PLAN; \"" + view.Name + "\" is not one, so beside the wall points into the view. Leave side out here. NOTHING WAS DRAWN.";

var options = new Options();
options.ComputeReferences = true;
options.IncludeNonVisibleObjects = false;
options.DetailLevel = ViewDetailLevel.Fine;
var tolerance = 0.5 / MmPerFoot;

// WHAT THIS VIEW SHOWS (version 3), asked once. 1 it is shown, 0 it is not, -1
// it cannot be told - then the string is drawn and the answer says so. A
// stacked wall and a curtain wall are shown when a wall or a panel of theirs
// is; an element whose PARTS the view shows cannot be told.
var notShown = new List<ElementId>();
var shownNotTold = new List<string>();
HashSet<ElementId> listedHere = null;
var viewNotListed = false;
Func<Element, int> seenInView = lookedFor =>
{
    if (listedHere == null)
    {
        listedHere = new HashSet<ElementId>();
        try
        {
            listedHere.UnionWith(new FilteredElementCollector(doc, view.Id).WhereElementIsNotElementType().ToElementIds());
        }
        catch (Exception) { viewNotListed = true; }
    }
    if (viewNotListed || lookedFor.Document == null || !lookedFor.Document.Equals(doc)) return -1;
    if (listedHere.Contains(lookedFor.Id)) return 1;
    var piecesOfIt = new List<ElementId>();
    var asWall = lookedFor as Wall;
    if (asWall != null)
    {
        try { if (asWall.IsStackedWall) piecesOfIt.AddRange(asWall.GetStackedWallMemberIds()); } catch (Exception) { }
        try
        {
            if (asWall.CurtainGrid != null)
            {
                piecesOfIt.AddRange(asWall.CurtainGrid.GetPanelIds());
                piecesOfIt.AddRange(asWall.CurtainGrid.GetMullionIds());
            }
        }
        catch (Exception) { }
    }
    if (piecesOfIt.Any(pieceId => listedHere.Contains(pieceId))) return 1;
    try
    {
        if (PartUtils.HasAssociatedParts(doc, lookedFor.Id)
            && PartUtils.GetAssociatedParts(doc, lookedFor.Id, true, true).Any(partId => listedHere.Contains(partId))) return -1;
    }
    catch (Exception) { }
    return 0;
};

// ---- WHICH SIDE OF A WALL (version 2, from DIMENSION_WALL_OPENINGS) --------
// The phase rooms are looked for in: the view's own, so a demolished room in
// an earlier phase does not decide which side is outside.
Phase viewPhase = null;
if (refusal == null && sideNamed)
{
    try
    {
        var phaseParameter = view.get_Parameter(BuiltInParameter.VIEW_PHASE);
        if (phaseParameter != null) viewPhase = doc.GetElement(phaseParameter.AsElementId()) as Phase;
    }
    catch { viewPhase = null; }
}

Func<XYZ, bool> inARoom = point =>
{
    try
    {
        if (viewPhase != null)
            return doc.GetRoomAtPoint(point, viewPhase) != null
                || doc.GetSpaceAtPoint(point, viewPhase) != null;
        return doc.GetRoomAtPoint(point) != null || doc.GetSpaceAtPoint(point) != null;
    }
    catch { return false; }
};

// THE MIDDLE OF THE BUILDING A WALL BELONGS TO: the centre, in plan, of the
// walls reached from it through the joins at their ends. Not every wall on the
// level - a level can carry two buildings, and the middle of both can sit
// outside each. Only a wall joined to fewer than two others falls back to
// every wall on its level.
var middleFor = new Dictionary<ElementId, XYZ>();
Func<IEnumerable<Wall>, XYZ> centreOf = group =>
{
    double minX = double.MaxValue, minY = double.MaxValue;
    double maxX = double.MinValue, maxY = double.MinValue;
    foreach (var member in group)
    {
        var bounds = member.get_BoundingBox(null);
        if (bounds == null) continue;
        minX = Math.Min(minX, bounds.Min.X); minY = Math.Min(minY, bounds.Min.Y);
        maxX = Math.Max(maxX, bounds.Max.X); maxY = Math.Max(maxY, bounds.Max.Y);
    }
    return minX <= maxX ? new XYZ((minX + maxX) / 2, (minY + maxY) / 2, 0) : null;
};
Func<Wall, XYZ> buildingMiddle = forWall =>
{
    XYZ found;
    if (middleFor.TryGetValue(forWall.Id, out found)) return found;

    var joined = new Dictionary<ElementId, Wall> { { forWall.Id, forWall } };
    var toVisit = new Queue<Wall>();
    toVisit.Enqueue(forWall);
    while (toVisit.Count > 0)
    {
        var at = toVisit.Dequeue();
        var atCurve = at.Location as LocationCurve;
        if (atCurve == null) continue;
        for (int end = 0; end < 2; end++)
        {
            ElementArray atJoin = null;
            try { atJoin = atCurve.get_ElementsAtJoin(end); } catch { atJoin = null; }
            if (atJoin == null) continue;
            foreach (Element neighbour in atJoin)
            {
                var neighbourWall = neighbour as Wall;
                if (neighbourWall == null || joined.ContainsKey(neighbourWall.Id)) continue;
                joined[neighbourWall.Id] = neighbourWall;
                toVisit.Enqueue(neighbourWall);
            }
        }
    }

    if (joined.Count >= 3)
    {
        found = centreOf(joined.Values);
        foreach (var member in joined.Keys) middleFor[member] = found;
    }
    else
    {
        var onLevel = new List<Wall>();
        foreach (Wall other in new FilteredElementCollector(doc).OfClass(typeof(Wall)))
            if (other.LevelId == forWall.LevelId) onLevel.Add(other);
        found = centreOf(onLevel);
    }
    middleFor[forWall.Id] = found;
    return found;
};

// A direction in plan words, against the view's own up and right.
Func<XYZ, string> planWords = towards =>
{
    try
    {
        double up = towards.DotProduct(view.UpDirection);
        double right = towards.DotProduct(view.RightDirection);
        if (Math.Abs(up) >= Math.Abs(right)) return up >= 0 ? "above" : "below";
        return right >= 0 ? "right of" : "left of";
    }
    catch { return "to one side of"; }
};

// The side vector for a wall, and why - right of the wall as drawn is its
// location line's direction crossed with up.
Func<Wall, Line, KeyValuePair<XYZ, string>> wallSide = (wall, run) =>
{
    XYZ across = run.Direction.CrossProduct(XYZ.BasisZ).Normalize();
    string why = sideMode == "right" ? "right of the wall as drawn" : "left of the wall as drawn";
    if (sideMode == "left") across = across.Negate();
    if (sideMode == "outside" || sideMode == "inside")
    {
        // A point clear of each face, 300 mm above the wall's base - a WHOLE
        // width plus 300 mm from the location line, because that line can be a
        // face or a core edge, and half a width from a finish face lands a
        // probe inside a thick wall. NINE POINTS ALONG THE RUN (version 5): at
        // the middle alone, a partition meeting the wall there hid the rooms.
        XYZ middle = run.Evaluate(0.5, true);
        double clear = wall.Width + 300 / MmPerFoot;
        XYZ probeRight = middle + across * clear + XYZ.BasisZ * (300 / MmPerFoot);
        XYZ probeLeft = middle - across * clear + XYZ.BasisZ * (300 / MmPerFoot);
        const int places = 9;
        int onRight = 0, onLeft = 0;
        for (int place = 1; place <= places; place++)
        {
            XYZ along = run.Evaluate(place / (places + 1.0), true) - middle;
            if (inARoom(probeRight + along)) onRight++;
            if (inARoom(probeLeft + along)) onLeft++;
        }
        // A side has the rooms when it has them at twice as many points as the
        // other; an inside wall with a partition on one side has both.
        bool roomRight = onRight > 0 && onRight * 2 > onLeft;
        bool roomLeft = onLeft > 0 && onLeft * 2 > onRight;

        int outwardIsRight = 0;
        string how;
        bool exteriorByType = false;
        try { exteriorByType = wall.WallType.Function == WallFunction.Exterior; } catch { }
        if (roomRight != roomLeft)
        {
            outwardIsRight = roomRight ? -1 : 1;
            how = Math.Min(onRight, onLeft) == 0
                ? "a room on one side only - outside is the side without it"
                : "a room at " + Math.Max(onRight, onLeft) + " of " + places + " points along one side and at "
                    + Math.Min(onRight, onLeft) + " along the other - outside is the side with fewer";
        }
        else if (exteriorByType)
        {
            // AN OUTSIDE WALL BY ITS TYPE KEEPS REVIT'S OWN EXTERIOR FACE: on
            // an L, U or C plan the box's centre can fall in the courtyard.
            outwardIsRight = wall.Orientation.DotProduct(across) >= 0 ? 1 : -1;
            how = (roomRight ? "rooms on both sides" : "no room on either side")
                + ", an Exterior wall type - outside is its exterior face";
        }
        else
        {
            how = null;
            XYZ centre = buildingMiddle(wall);
            if (centre != null)
            {
                var flatRight = new XYZ(probeRight.X - centre.X, probeRight.Y - centre.Y, 0);
                var flatLeft = new XYZ(probeLeft.X - centre.X, probeLeft.Y - centre.Y, 0);
                double gap = flatRight.GetLength() - flatLeft.GetLength();
                if (Math.Abs(gap) > 1e-6)
                {
                    outwardIsRight = gap > 0 ? 1 : -1;
                    how = (roomRight ? "rooms on both sides" : "no room on either side")
                        + " - outside is the side farther from the middle of the walls joined to it";
                }
            }
            if (outwardIsRight == 0)
            {
                outwardIsRight = wall.Orientation.DotProduct(across) >= 0 ? 1 : -1;
                how = "nothing else told the sides apart - outside is its exterior face";
            }
        }

        // Version 5: no room told the sides apart, so the side is a guess.
        if (roomRight == roomLeft) sideGuessed.Add(wall.Id);

        bool wantRight = sideMode == "outside" ? outwardIsRight > 0 : outwardIsRight < 0;
        if (!wantRight) across = across.Negate();
        why = sideMode + ": " + how;
    }
    return new KeyValuePair<XYZ, string>(across, why);
};

// ---- WHAT WAS HANDED IN: rooms resolve to their walls (version 2) ----------
var targets = new List<Element>();
var seen = new HashSet<ElementId>();
if (refusal == null)
{
    foreach (var element in elements)
    {
        if (element == null) continue;
        var room = element as SpatialElement;
        if (room == null)
        {
            if (seen.Add(element.Id)) targets.Add(element);
            continue;
        }
        try
        {
            var loops = room.GetBoundarySegments(new SpatialElementBoundaryOptions());
            int bounded = 0;
            if (loops != null)
                foreach (var loop in loops)
                    foreach (var segment in loop)
                    {
                        var bounding = doc.GetElement(segment.ElementId) as Wall;
                        if (bounding == null) continue;
                        bounded++;
                        if (seen.Add(bounding.Id)) targets.Add(bounding);
                    }
            if (bounded == 0)
            {
                // Unplaced, or bounded only by separation lines: no wall to
                // dimension, said rather than dropped.
                notAWall.Add(room.Id);
                noFaces.Add(room.Id);
                lines.Add(room.Id + ": a room with no wall on its boundary to dimension.");
            }
        }
        catch { notAWall.Add(room.Id); noFaces.Add(room.Id); lines.Add(room.Id + ": its boundary could not be read."); }
    }
}

if (refusal == null)
{
    var normal = view.ViewDirection.Normalize();
    var offset = offsetMm / MmPerFoot;
    foreach (var element in targets)
    {
        var wall = element as Wall;
        if (sideNamed && wall == null)
        {
            // A side is a wall's; nothing else is strung when one is named.
            notAWall.Add(element.Id);
            noFaces.Add(element.Id);
            lines.Add(element.Id + ": not a wall - side places strings beside walls.");
            continue;
        }
        if (element is FamilyInstance)
        {
            noFaces.Add(element.Id);
            lines.Add(element.Id + ": a family instance - CREATE_DIMENSION places those, by its centre references.");
            continue;
        }

        // The direction, in the model.
        XYZ dir = null;
        Line wallRun = null;
        if (way == "horizontal") dir = view.RightDirection;
        else if (way == "vertical") dir = view.UpDirection;
        else if (way == "across")
        {
            dir = wall != null ? wall.Orientation : XYZ.BasisZ;
            // VERSION 4: a straight duct, pipe or tray is measured square to its
            // run, IN THE VIEW - its width in a plan, its depth in a section
            // along it. One that runs into the view has no such side, and keeps
            // up and down: the depth of a duct seen end on, and no riser in a plan.
            var alongIt = element is MEPCurve ? element.Location as LocationCurve : null;
            var straight = alongIt != null ? alongIt.Curve as Line : null;
            if (straight != null && Math.Abs(straight.Direction.DotProduct(normal)) < 0.99)
                dir = straight.Direction.CrossProduct(normal);
        }
        else
        {
            var located = element.Location as LocationCurve;
            var run = located != null ? located.Curve as Line : null;
            if (wall != null && run == null)
            {
                // A CURVED WALL has no single direction along it (version 2,
                // from DIMENSION_WALL_OPENINGS): refused, never strung along
                // the view's horizontal.
                noFaces.Add(element.Id);
                noOpeningFaces.Add(element.Id);
                lines.Add(element.Id + ": a curved wall - there is no one direction along it to put its faces in order.");
                continue;
            }
            wallRun = wall != null ? run : null;
            dir = run != null ? run.Direction : view.RightDirection;
        }
        dir = dir.Normalize();
        if (Math.Abs(dir.DotProduct(normal)) > 0.01)
        {
            noFaces.Add(element.Id);
            lines.Add(element.Id + ": the asked direction runs into the view, not across it - a wall's layers read in a plan or a section across the wall, a floor's in a section, a duct's width in a view it does not run into.");
            continue;
        }

        // Every reference, with where it sits along the direction.
        var stations = new List<KeyValuePair<double, Reference>>();
        var round = false;
        var curtain = wall != null ? wall.CurtainGrid : null;
        try
        {
            if (curtain != null)
            {
                var ids = new List<ElementId>(curtain.GetUGridLineIds());
                ids.AddRange(curtain.GetVGridLineIds());
                foreach (var id in ids)
                {
                    var gridLine = doc.GetElement(id) as CurtainGridLine;
                    var curve = gridLine != null ? gridLine.FullCurve as Line : null;
                    if (curve == null || Math.Abs(curve.Direction.DotProduct(dir)) > 0.01) continue;
                    stations.Add(new KeyValuePair<double, Reference>(curve.Evaluate(0.5, true).DotProduct(dir), new Reference(gridLine)));
                }
            }
            else
            {
                foreach (GeometryObject item in element.get_Geometry(options))
                {
                    var solid = item as Solid;
                    if (solid == null || solid.Faces.Size == 0) continue;
                    foreach (Face face in solid.Faces)
                    {
                        var planar = face as PlanarFace;
                        if (element is MEPCurve && face is CylindricalFace) round = true;
                        if (planar == null || face.Reference == null) continue;
                        if (Math.Abs(planar.FaceNormal.DotProduct(dir)) > 0.99)
                            stations.Add(new KeyValuePair<double, Reference>(planar.Origin.DotProduct(dir), face.Reference));
                    }
                }
            }
        }
        catch (Exception ex)
        {
            noFaces.Add(element.Id);
            if (wallRun != null) noOpeningFaces.Add(element.Id);
            lines.Add(element.Id + ": its geometry could not be read - " + ex.Message);
            continue;
        }

        var kept = new List<KeyValuePair<double, Reference>>();
        foreach (var station in stations.OrderBy(s => s.Key))
            if (kept.Count == 0 || station.Key - kept[kept.Count - 1].Key > tolerance) kept.Add(station);
        if (kept.Count < 2)
        {
            noFaces.Add(element.Id);
            if (wallRun != null) noOpeningFaces.Add(element.Id);
            lines.Add(element.Id + ": " + kept.Count + " face(s) facing that way - a string needs two."
                + (round ? " It is round, and a round side has no flat face to dimension to: tag its size." : ""));
            continue;
        }

        // DOES THIS VIEW SHOW IT (version 3) - asked of what can be strung,
        // before anything is drawn for it.
        var shownState = seenInView(element);
        if (shownState == 0)
        {
            notShown.Add(element.Id);
            noFaces.Add(element.Id);
            lines.Add(element.Id + ": not shown in '" + view.Name + "' - on another floor, cut away or hidden - so given no string there.");
            continue;
        }
        if (shownState < 0) shownNotTold.Add(element.Id.ToString());

        // The line: through the middle of the element, in the view's plane,
        // moved sideways by the offset - to the named side of a wall when one
        // was named (version 2), else square to the direction in the view.
        var box = element.get_BoundingBox(null);
        if (box == null) { noFaces.Add(element.Id); lines.Add(element.Id + ": no extent to place a string by."); continue; }
        var middle = (box.Min + box.Max) / 2.0;
        middle = middle - normal * (middle - view.Origin).DotProduct(normal);
        var sideways = normal.CrossProduct(dir).Normalize();
        string sideLine = null;
        if (sideNamed && wall != null && wallRun != null)
        {
            var chosen = wallSide(wall, wallRun);
            sideways = chosen.Key;
            sideLine = wall.Name + " " + wall.Id + ": " + planWords(sideways)
                     + " the wall on the view (" + chosen.Value + ")";
        }
        var through = middle + sideways * offset;
        var from = through + dir * (kept[0].Key - through.DotProduct(dir));
        var to = through + dir * (kept[kept.Count - 1].Key - through.DotProduct(dir));

        Dimension dimension = null;
        try
        {
            var references = new ReferenceArray();
            foreach (var station in kept) references.Append(station.Value);
            dimension = doc.Create.NewDimension(view, Line.CreateBound(from, to), references);
        }
        catch (Exception ex) { lines.Add(element.Id + ": Revit refused the string - " + ex.Message); }
        if (dimension == null)
        {
            noFaces.Add(element.Id);
            if (wallRun != null) noOpeningFaces.Add(element.Id);
            continue;
        }
        created.Add(dimension.Id);
        if (sideLine != null) sideUsed.Add(sideLine);
        if (wallRun != null && curtain == null)
        {
            var ends = element.Location as LocationCurve;
            var joinedAtAnEnd = false;
            for (int end = 0; end < 2 && !joinedAtAnEnd; end++)
            {
                try
                {
                    var there = ends.get_ElementsAtJoin(end);
                    if (there != null) foreach (Element other in there) if (other is Wall && other.Id != element.Id) joinedAtAnEnd = true;
                }
                catch (Exception) { }
            }
            if (joinedAtAnEnd) atACorner.Add(element.Id);
        }

        // THE OVERALL (version 2), twice the offset out, first face to last.
        Dimension overall = null;
        string overallNote = "";
        if (withOverall)
        {
            if (kept.Count == 2)
            {
                // Version 5: the same two faces again, the same number twice.
                overallNote = "; no overall - with two references the string is the overall";
            }
            else if (Math.Abs(offset) < 1e-9)
            {
                overallNote = "; no overall - at offset 0 it would sit on top of the running string";
            }
            else
            {
                try
                {
                    var ends = new ReferenceArray();
                    ends.Append(kept[0].Value);
                    ends.Append(kept[kept.Count - 1].Value);
                    overall = doc.Create.NewDimension(view,
                        Line.CreateBound(from + sideways * offset, to + sideways * offset), ends);
                }
                catch (Exception ex) { overallNote = "; Revit refused the overall - " + ex.Message; }
                if (overall != null) created.Add(overall.Id);
                else if (overallNote.Length == 0) overallNote = "; no overall was made, and Revit gave no reason";
            }
        }

        doc.Regenerate();
        var values = new List<string>();
        double summed = 0;
        try
        {
            if (dimension.Segments.Size > 0)
            {
                foreach (DimensionSegment segment in dimension.Segments)
                    if (segment.Value.HasValue)
                    {
                        summed += segment.Value.Value;
                        values.Add(Math.Round(segment.Value.Value * MmPerFoot).ToString());
                    }
            }
            else if (dimension.Value.HasValue)
            {
                // A MULTI-SEGMENT STRING HAS NO SINGLE VALUE; a two-reference
                // one does, and it is its own sum.
                summed = dimension.Value.Value;
                values.Add(Math.Round(dimension.Value.Value * MmPerFoot).ToString());
            }
        }
        catch { }

        // THE CHECK (version 2): the segments against the overall when one was
        // drawn, against the span from the first face to the last otherwise.
        double? overallValue = null;
        if (overall != null) { try { overallValue = overall.Value; } catch { overallValue = null; } }
        double? whole = overallValue.HasValue ? overallValue : kept[kept.Count - 1].Key - kept[0].Key;
        string checkNote = "";
        if (summed > 0 && Math.Abs(summed - whole.Value) > 1.0 / MmPerFoot)
        {
            segmentsDisagree.Add(element.Id);
            checkNote = "; THE SEGMENTS ADD UP TO " + Math.Round(summed * MmPerFoot) + " mm AGAINST "
                      + Math.Round(whole.Value * MmPerFoot) + " mm overall - check this string";
        }

        lines.Add(element.Id + " (" + (element.Category != null ? element.Category.Name : "element") + "): "
            + kept.Count + " references, " + string.Join(" + ", values) + " mm"
            + (overallValue.HasValue ? ", overall " + Math.Round(overallValue.Value * MmPerFoot) + " mm" : "")
            + overallNote + checkNote);
    }
    findings.Add(created.Count + " dimension string(s) drawn " + way + " in \"" + view.Name + "\" and read back; "
        + noFaces.Count + " element(s) offered no string"
        + (segmentsDisagree.Count > 0 ? "; " + segmentsDisagree.Count + " whose segments do not add up" : "")
        + (notShown.Count > 0 ? "; " + notShown.Count + " not shown in this view, the ids are in notShown" : "")
        + ".");
    if (sideGuessed.Count > 0)
        findings.Add("NO ROOM TOLD THE SIDES APART for wall(s) " + string.Join(", ", sideGuessed.Distinct()) + " - a room was asked "
            + "for at nine points along each side - so \"" + sideMode + "\" is a guess there; sideUsed says from what. Look at the "
            + "view, and say left or right where it is wrong.");
    if (atACorner.Count > 0)
        findings.Add("Wall(s) " + string.Join(", ", atACorner.Distinct()) + " meet another wall at an end, and each string runs "
            + "between the wall's OWN end faces: at a corner one wall goes through to the outside and the other stops at its "
            + "face. So a length here can be a wall thickness less than the outside of the building.");
    if (shownNotTold.Count > 0)
        findings.Add("It could NOT BE TOLD whether \"" + view.Name + "\" shows " + string.Join(", ", shownNotTold.Distinct())
            + " - shown as parts, or Revit would not list what the view shows. Look at the view: where the view does not "
            + "show it, nobody sees the string either.");
}

// NOT ONE STRING DRAWN IS A REFUSAL, whatever the reason (version 3). A curtain
// wall asked across has one face that way, and the call read NOTHING CHANGED.
var measured = string.Join(" | ", refusal == null ? lines : lines.Concat(new[] { refusal }));
findings.AddRange(lines);
if (refusal != null) findings.Add(refusal);
else if (created.Count == 0)
    refusal = (targets.Count > 0 && notShown.Count == targets.Count
            ? "None of the " + targets.Count + " element(s) given is shown in '" + view.Name + "'. A dimension there would "
                + "belong to that view and never be seen. Name the view that shows them."
            : lines.Count == 0 ? "No element was given to dimension."
            : "Not one string could be drawn in '" + view.Name + "'. " + string.Join(" ", lines.Take(5))
                + (lines.Count > 5 ? " And " + (lines.Count - 5) + " more, each with its reason in measured." : ""))
        + " NOTHING WAS DRAWN.";
