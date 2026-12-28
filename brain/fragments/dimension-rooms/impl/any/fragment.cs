// NOT STANDALONE. Assumes `doc`, `view`, `elements`, `measureTo`, `offsetMm`
// and `stringSide` are in scope, and leaves `created`, `values`, `disagreed`,
// `notRectangular`, `noReference`, `notARoom`, `notShown`, `problem`,
// `refusedWhy` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). A plan of rooms, one undo.
//
// WHICH FACE BOUNDS THE ROOM IS A DISTANCE QUESTION, NOT A NAMING ONE.
//
// A wall offers its faces as interior and exterior LAYERS, and which of those
// happens to bound this room depends on which direction the wall was drawn in.
// Choosing by the name is right about half the time and silent when it is
// wrong. The face NEAREST the room's own boundary is the one bounding it; the
// FARTHEST is the outer one. Distance is the only test that does not depend on
// how somebody drew the wall.
//
// THE CENTRE MODE DIMENSIONS TO THE WALL ITSELF.
//
// A reference to the wall element resolves to its LOCATION LINE, which is the
// geometric middle only while the wall type's location line is set to its
// centre. A type set to a finish face measures to that face instead and looks
// entirely correct. That is what the read-back below catches: the expected
// size is computed independently from the boundary extent plus each wall's own
// thickness, so an offset location line shows up as a disagreement rather than
// as a plausible wrong number on a drawing.
//
// THE STRING'S POSITION AND THE MEASUREMENT ARE INDEPENDENT.
//
// `offsetMm` moves where the dimension is DRAWN. It does not change what is
// measured. Drawing an outside measurement inside the room is legal, and on a
// crowded plan it is sometimes what is wanted.
//
// VERSION 2 (row 5b-2341) - A WORD IT DOES NOT KNOW IS REFUSED. Anything that was
// not centre or outside was measured inside, so "centreline" drew clear sizes
// that looked right. "finish" and nothing at all still mean inside. A dimension
// Revit would not make now gives Revit's reason, and a room is named once in
// `noReference`, not once per direction.
//
// VERSION 3 (2026-12-28, row 5b-2700) - A WALL THIS VIEW DOES NOT SHOW IS NOT
// DIMENSIONED TO. The room's other direction is still drawn; the walls are in
// `notShown`, the room in `noReference`, and `refusedWhy` says it. When not one
// dimension could be drawn, `problem` says it too.
//
// VERSION 4 (2026-12-28, row 5b-2930) - A DOOR IN THE MIDDLE OF A WALL NO LONGER
// LOSES ITS DIMENSION, and `findings` names every room and direction that has
// none, with its wall and why.
//
// VERSION 5 (2026-12-28, row 5b-3012) - WHAT IS NOT A ROOM IS SAID. Sixteen pipes
// handed in by mistake left everything empty and read NOTHING CHANGED with no word.
// With no room at all `problem` says what was handed in, by category and count; with
// rooms among them the rooms are dimensioned and the last line of `findings` names
// the rest.
//
// VERSION 6 (2026-12-28, row 5b-3136) - NOT THROUGH THE ROOM NEXT DOOR. The string
// was always drawn outside, so between two rooms it stood in the neighbour. Where
// another room lies under it, it is now drawn inside this one and `findings` says
// so; `stringSide` says inside or outside. A room that is not a rectangle has its
// sentence, and one whose side is only cut in two is not named.

const double MmToFeet = 1.0 / 304.8;

var created = new List<ElementId>();
var values = new Dictionary<ElementId, double>();
var disagreed = new List<ElementId>();
var notRectangular = new List<ElementId>();
var noReference = new List<ElementId>();
var notARoom = new List<ElementId>();

string mode = (measureTo ?? "").Trim().ToLowerInvariant();
bool wantCentre = mode == "centre" || mode == "center";
bool wantOutside = mode == "outside";
string problem = null;
var refusedWhy = "";
var findings = new List<string>();
bool knownMode = wantCentre || wantOutside || mode == "inside" || mode == "finish" || mode == "";
if (!knownMode) problem = "\"" + measureTo + "\" is not inside, outside or centre, so NOTHING WAS DIMENSIONED.";

double offset = offsetMm * MmToFeet;
var boundaryOptions = new SpatialElementBoundaryOptions();

// VERSION 6: where the string is drawn. Left out, outside the room as always -
// unless another room lies there, and then inside this one.
var stringWord = (stringSide ?? "").Trim().ToLowerInvariant();
bool stringNamed = stringWord != "" && stringWord != "keep";
bool stringInside = stringWord == "inside";
if (problem == null && stringNamed && !stringInside && stringWord != "outside")
{
    problem = "stringSide \"" + stringSide + "\" is not inside or outside, so NOTHING WAS DIMENSIONED. It says where the string is "
        + "DRAWN; what is measured is measureTo. Leave it out, and the string goes outside the room, or inside where another room is there.";
    knownMode = false;
}
var drawnInside = new List<ElementId>();
var drawnInsideFor = new List<ElementId>();
Phase roomsPhase = null;
try
{
    var phaseOfView = view.get_Parameter(BuiltInParameter.VIEW_PHASE);
    if (phaseOfView != null) roomsPhase = doc.GetElement(phaseOfView.AsElementId()) as Phase;
}
catch { roomsPhase = null; }
// The first OTHER room that a line runs through, asked at nine places along it.
Func<XYZ, XYZ, ElementId, ElementId> roomOn = (start, end, own) =>
{
    for (int place = 1; place < 10; place++)
    {
        try
        {
            var spot = start + (end - start) * (place / 10.0) + new XYZ(0, 0, 300 * MmToFeet);
            var there = roomsPhase != null ? doc.GetRoomAtPoint(spot, roomsPhase) : doc.GetRoomAtPoint(spot);
            if (there != null && there.Id != own) return there.Id;
        }
        catch { }
    }
    return null;
};

// WHAT THIS VIEW SHOWS (version 3), asked once, of the WALLS and never of the
// room: a view can leave rooms out of what it lists and still draw their
// walls. A stacked wall and a curtain wall are shown when a wall or a panel of
// theirs is, a wall shown as parts is shown, and a view that would not list
// what it shows is not read as hiding anything.
var notShown = new List<ElementId>();
var roomsNotShown = new List<ElementId>();
var viewNotListed = false;
HashSet<ElementId> listedHere = null;
Func<Wall, bool> viewShows = askedWall =>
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
    if (viewNotListed || listedHere.Contains(askedWall.Id)) return true;
    var piecesOfIt = new List<ElementId>();
    try { if (askedWall.IsStackedWall) piecesOfIt.AddRange(askedWall.GetStackedWallMemberIds()); } catch (Exception) { }
    try
    {
        if (askedWall.CurtainGrid != null)
        {
            piecesOfIt.AddRange(askedWall.CurtainGrid.GetPanelIds());
            piecesOfIt.AddRange(askedWall.CurtainGrid.GetMullionIds());
        }
    }
    catch (Exception) { }
    try
    {
        if (PartUtils.HasAssociatedParts(doc, askedWall.Id))
            piecesOfIt.AddRange(PartUtils.GetAssociatedParts(doc, askedWall.Id, true, true));
    }
    catch (Exception) { }
    if (piecesOfIt.Any(pieceId => listedHere.Contains(pieceId))) return true;
    if (!notShown.Contains(askedWall.Id)) notShown.Add(askedWall.Id);
    return false;
};

// The reference this mode wants, on one wall, judged against the boundary
// segment that wall produced.
//
// VERSION 4: `Project` answers NOTHING where the face has a hole, so a door in the
// middle of the wall made both its faces disappear and the wall was given up. Every
// face is now also judged by how far its PLANE stands from the segment, which no
// opening changes; a curved face is asked at several places along the segment and
// at several heights. The face met at the middle of the segment is still taken
// wherever it is the right one, so a wall with no opening answers as before.
Func<Wall, Curve, Reference> referenceFor = (wall, along) =>
{
    if (wantCentre)
    {
        try { return new Reference(wall); } catch { return null; }
    }

    var places = new List<XYZ>();
    if (along != null)
    {
        var heights = new List<double> { 0, 300 * MmToFeet, 1200 * MmToFeet, 2400 * MmToFeet };
        try
        {
            var box = wall.get_BoundingBox(null);
            if (box != null) heights.Add(box.Max.Z - 50 * MmToFeet - along.GetEndPoint(0).Z);
        }
        catch { }
        foreach (var height in heights)
            foreach (var part in new[] { 0.5, 0.25, 0.75, 0.1, 0.9, 0.02, 0.98 })
            {
                try
                {
                    var spot = along.Evaluate(part, true);
                    places.Add(new XYZ(spot.X, spot.Y, spot.Z + height));
                }
                catch { }
            }
    }
    if (places.Count == 0) return null;

    Reference met = null, stands = null;
    double metDistance = wantOutside ? -1.0 : double.MaxValue;
    double standsDistance = metDistance;

    foreach (var layer in new[] { ShellLayerType.Exterior, ShellLayerType.Interior })
    {
        IList<Reference> faces = null;
        try { faces = HostObjectUtils.GetSideFaces(wall, layer); } catch { continue; }
        if (faces == null) continue;

        foreach (var candidate in faces)
        {
            Face face = null;
            try { face = wall.GetGeometryObjectFromReference(candidate) as Face; } catch { }
            if (face == null) continue;
            Func<XYZ, double> away = place =>
            {
                try { var hit = face.Project(place); return hit == null ? -1.0 : hit.Distance; } catch { return -1.0; }
            };

            double atMiddle = away(places[0]);
            if (atMiddle >= 0 && (wantOutside ? atMiddle > metDistance : atMiddle < metDistance))
            {
                metDistance = atMiddle;
                met = candidate;
            }

            double anywhere = -1.0;
            var flat = face as PlanarFace;
            if (flat != null) anywhere = Math.Abs((places[0] - flat.Origin).DotProduct(flat.FaceNormal));
            else
                foreach (var place in places)
                {
                    double one = away(place);
                    if (one >= 0 && (anywhere < 0 || one < anywhere)) anywhere = one;
                }
            if (anywhere >= 0 && (wantOutside ? anywhere > standsDistance : anywhere < standsDistance))
            {
                standsDistance = anywhere;
                stands = candidate;
            }
        }
    }
    if (met == null || stands == null) return met ?? stands;
    // A hole in ONE of the two faces - a niche - leaves the wrong one to be met.
    bool wrongOne = wantOutside ? metDistance < standsDistance / 2.0 : metDistance > standsDistance + MmToFeet;
    return wrongOne ? stands : met;
};

// How far past the room boundary this mode measures, on ONE side, in feet.
// Each wall's own thickness, so opposite walls of different types still give
// an honest expected number.
Func<Wall, double> beyond = wall =>
{
    if (wall == null || !(wantCentre || wantOutside)) return 0;
    try { return wantCentre ? wall.Width / 2.0 : wall.Width; } catch { return 0; }
};

// Version 5: what was handed in that is no room - "16 Pipes and 2 Walls".
var notRooms = "";
if (knownMode)
{
    var others = elements.Where(one => one != null && !(one is Room))
        .GroupBy(one => { try { return one.Category == null ? "element(s) of no category" : one.Category.Name; } catch { return "element(s) of no category"; } })
        .OrderByDescending(kind => kind.Count()).ThenBy(kind => kind.Key, StringComparer.Ordinal)
        .Select(kind => kind.Count() + " " + kind.Key).ToList();
    notRooms = others.Count < 2 ? string.Join("", others)
        : string.Join(", ", others.Take(others.Count - 1)) + " and " + others[others.Count - 1];
    if (!elements.Any(one => one is Room))
        problem = (notRooms == "" ? "Nothing" : notRooms) + " and no room was handed in, so NOTHING WAS DIMENSIONED. "
            + "This puts the sizes of ROOMS on a plan; select the rooms themselves.";
}

foreach (var element in elements)
{
    if (!knownMode) break;
    var room = element as Room;
    if (room == null)
    {
        if (element != null) notARoom.Add(element.Id);
        continue;
    }

    var roomSaid = "room " + room.Id;
    try { if (!string.IsNullOrEmpty(room.Name)) roomSaid = "room '" + room.Name + "' (" + room.Id + ")"; } catch { }

    double area = 0;
    try { area = room.Area; } catch { }
    if (area <= 0)
    {
        notARoom.Add(room.Id);
        findings.Add(roomSaid + ": it has no area - not placed, or its walls do not close round it.");
        continue;
    }

    IList<IList<BoundarySegment>> loops = null;
    try { loops = room.GetBoundarySegments(boundaryOptions); } catch { }
    if (loops == null || loops.Count == 0)
    {
        noReference.Add(room.Id);
        findings.Add(roomSaid + ": Revit gives no boundary for it.");
        continue;
    }

    // The extreme segments in each direction. A segment running along X bounds
    // the room in Y and vice versa, which is why the pairs are crossed.
    BoundarySegment lowInY = null, highInY = null, lowInX = null, highInX = null;
    double minY = double.MaxValue, maxY = double.MinValue;
    double minX = double.MaxValue, maxX = double.MinValue;
    double z = 0;
    bool haveZ = false;

    foreach (var segment in loops[0])
    {
        Curve curve = null;
        try { curve = segment.GetCurve(); } catch { }
        if (curve == null) continue;

        XYZ start = curve.GetEndPoint(0);
        XYZ end = curve.GetEndPoint(1);
        if (!haveZ) { z = start.Z; haveZ = true; }

        XYZ direction = (end - start);
        if (direction.GetLength() < 1e-9) continue;
        direction = direction.Normalize();

        double middleX = (start.X + end.X) / 2.0;
        double middleY = (start.Y + end.Y) / 2.0;

        if (Math.Abs(direction.X) > Math.Abs(direction.Y))
        {
            // runs along X, so it bounds the room in Y
            if (middleY < minY) { minY = middleY; lowInY = segment; }
            if (middleY > maxY) { maxY = middleY; highInY = segment; }
        }
        else
        {
            if (middleX < minX) { minX = middleX; lowInX = segment; }
            if (middleX > maxX) { maxX = middleX; highInX = segment; }
        }
    }

    // A room with more than four segments in its outer loop is not a plain
    // rectangle. It is still dimensioned - its overall extent is an honest
    // answer - but it is named, because the overall size of an L is not what
    // somebody dimensioning each leg would draw. VERSION 6: a wall cut in two by
    // one that meets it from outside gives two segments on ONE side, and the
    // room is a rectangle still.
    if (loops[0].Count != 4)
    {
        Func<BoundarySegment, bool> onASide = segment =>
        {
            try
            {
                var curve = segment.GetCurve();
                if (!(curve is Line)) return false;
                XYZ one = curve.GetEndPoint(0), two = curve.GetEndPoint(1);
                Func<double, double, double, bool> both = (p, q, side) =>
                    Math.Abs(p - side) < MmToFeet && Math.Abs(q - side) < MmToFeet;
                return both(one.X, two.X, minX) || both(one.X, two.X, maxX) || both(one.Y, two.Y, minY) || both(one.Y, two.Y, maxY);
            }
            catch { return false; }
        };
        if (!loops[0].All(onASide)) notRectangular.Add(room.Id);
    }

    Action noneThere = () => { if (!noReference.Contains(room.Id)) noReference.Add(room.Id); };

    Func<BoundarySegment, Wall> wallOf = segment =>
    {
        if (segment == null) return null;
        try { return doc.GetElement(segment.ElementId) as Wall; } catch { return null; }
    };

    Func<BoundarySegment, Curve> curveOf = segment =>
    {
        try { return segment == null ? null : segment.GetCurve(); } catch { return null; }
    };

    // VERSION 4: a direction that is not dimensioned is said, with its side, the
    // wall there and the reason.
    Action<bool, string> missing = (alongX, why) =>
    {
        noneThere();
        findings.Add(roomSaid + ", " + (alongX ? "left to right" : "bottom to top") + ": " + why + ".");
    };
    Func<bool, bool, string> sideOf = (alongX, isFirst) =>
        alongX ? (isFirst ? "the left" : "the right") : (isFirst ? "the bottom" : "the top");
    Func<Wall, string> wallSaid = wall =>
    {
        try { return "wall " + wall.Id + " ('" + wall.Name + "')"; } catch { return "wall " + wall.Id; }
    };
    // What stands on that side when it is not a wall of this model.
    Func<BoundarySegment, string> insteadOf = segment =>
    {
        try
        {
            var there = doc.GetElement(segment.ElementId);
            if (there == null) return "nothing of this model";
            if (there is RevitLinkInstance) return "a wall of the linked model '" + there.Name + "', and only walls of this model are dimensioned to";
            return (there.Category == null ? "an element" : there.Category.Name) + " " + there.Id + ", which is no wall and has no wall face";
        }
        catch { return "something Revit would not name"; }
    };

    // One dimension: two opposite walls, a line drawn outside the room in the
    // direction being measured.
    Action<BoundarySegment, BoundarySegment, bool> drawOne = (first, second, alongX) =>
    {
        var wallOne = wallOf(first);
        var wallTwo = wallOf(second);
        if (wallOne == null || wallTwo == null)
        {
            var not = new List<string>();
            if (wallOne == null) not.Add("on " + sideOf(alongX, true) + " stands " + insteadOf(first));
            if (wallTwo == null) not.Add("on " + sideOf(alongX, false) + " stands " + insteadOf(second));
            missing(alongX, string.Join("; ", not));
            return;
        }

        // VERSION 3: a dimension to a wall this view does not show would belong
        // to the view and never be seen. Both are asked, so both are named.
        var oneShown = viewShows(wallOne);
        var twoShown = viewShows(wallTwo);
        if (!oneShown || !twoShown)
        {
            missing(alongX, string.Join(" and ", new[] { oneShown ? null : wallSaid(wallOne), twoShown ? null : wallSaid(wallTwo) }
                .Where(one => one != null)) + " not shown in this view");
            if (!roomsNotShown.Contains(room.Id)) roomsNotShown.Add(room.Id);
            return;
        }

        var referenceOne = referenceFor(wallOne, curveOf(first));
        var referenceTwo = referenceFor(wallTwo, curveOf(second));
        if (referenceOne == null || referenceTwo == null)
        {
            var not = new List<string>();
            if (referenceOne == null) not.Add(wallSaid(wallOne) + " on " + sideOf(alongX, true));
            if (referenceTwo == null) not.Add(wallSaid(wallTwo) + " on " + sideOf(alongX, false));
            missing(alongX, "Revit gives no face to dimension to on " + string.Join(" and ", not)
                + " - a curtain wall has none. `measureTo` centre goes to the wall itself");
            return;
        }

        double extent = alongX ? (maxX - minX) : (maxY - minY);
        double expected = extent + beyond(wallOne) + beyond(wallTwo);

        // The string sits clear of what is being MEASURED, so an outside
        // dimension is pushed out by the wall as well and the visible gap
        // stays what was asked for.
        double push = offset + (wantOutside ? Math.Max(beyond(wallOne), beyond(wallTwo)) : 0);

        // VERSION 6: which side of the room's edge the string goes. Inside it is
        // the offset in from the edge, and never past the middle of the room.
        double across = alongX ? (maxY - minY) : (maxX - minX);
        double inward = Math.Min(Math.Abs(offset), across / 2.0);
        Func<double, KeyValuePair<XYZ, XYZ>> lineAt = shift => alongX
            ? new KeyValuePair<XYZ, XYZ>(new XYZ(minX, minY + shift, z), new XYZ(maxX, minY + shift, z))
            : new KeyValuePair<XYZ, XYZ>(new XYZ(minX + shift, minY, z), new XYZ(minX + shift, maxY, z));
        var line = lineAt(stringInside ? inward : -push);
        if (!stringNamed && offset > 0)
        {
            var next = roomOn(line.Key, line.Value, room.Id);
            if (next != null)
            {
                line = lineAt(inward);
                if (!drawnInside.Contains(room.Id)) drawnInside.Add(room.Id);
                if (!drawnInsideFor.Contains(next)) drawnInsideFor.Add(next);
            }
        }
        XYZ from = line.Key, to = line.Value;

        if (from.DistanceTo(to) < 1e-9) { missing(alongX, "its two sides are in one place, so there is no size"); return; }

        var revitSaid = "Revit made no dimension and gave no reason";
        Dimension dimension = null;
        try
        {
            var references = new ReferenceArray();
            references.Append(referenceOne);
            references.Append(referenceTwo);
            dimension = doc.Create.NewDimension(view, Line.CreateBound(from, to), references);
        }
        catch (Exception ex)
        {
            refusedWhy += (refusedWhy == "" ? "" : "  ||  ") + room.Id + ": Revit would not dimension it - " + ex.Message;
            revitSaid = "Revit would not dimension it - " + ex.Message.TrimEnd('.', ' ', '\r', '\n');
        }

        if (dimension == null)
        {
            missing(alongX, "between " + wallSaid(wallOne) + " and " + wallSaid(wallTwo) + " " + revitSaid);
            return;
        }

        created.Add(dimension.Id);

        // Read back what Revit actually measured, and compare it against the
        // number worked out from the boundary and the wall thicknesses. Two
        // mechanisms agreeing is the only evidence worth having here.
        double? measured = null;
        try { measured = dimension.Value; } catch { }

        if (measured.HasValue)
        {
            values[dimension.Id] = measured.Value;
            if (Math.Abs(measured.Value - expected) > MmToFeet && !disagreed.Contains(room.Id))
                disagreed.Add(room.Id);
        }
    };

    const string noPair = "it has no two sides facing each other that way";
    if (lowInX != null && highInX != null && lowInX != highInX) drawOne(lowInX, highInX, true);
    else missing(true, noPair);
    if (lowInY != null && highInY != null && lowInY != highInY) drawOne(lowInY, highInY, false);
    else missing(false, noPair);
}

if (findings.Count > 0)
    findings.Insert(0, created.Count + " dimension(s) made, and " + findings.Count
        + " room(s) or direction(s) NOT dimensioned, each named here with why.");
if (drawnInside.Count > 0)
    findings.Add("Drawn INSIDE room(s) " + string.Join(", ", drawnInside) + ": outside, the string would have run through room(s) "
        + string.Join(", ", drawnInsideFor) + ". Say stringSide outside to have it there.");
if (notRectangular.Count > 0)
    findings.Add("Room(s) " + string.Join(", ", notRectangular) + " are not plain rectangles, so a size here is the whole extent "
        + "from one far side to the other, and not the length of each leg.");
if (notRooms != "" && problem == null)
    findings.Add("Left out, not a room: " + notRooms + ".");

if (roomsNotShown.Count > 0)
{
    var saidNotShown = "Wall(s) " + string.Join(", ", notShown) + " of room(s) " + string.Join(", ", roomsNotShown)
        + " not shown in '" + view.Name + "' - on another floor, cut away or hidden. A dimension there would belong to that "
        + "view and never be seen. Name the view that shows them.";
    refusedWhy += (refusedWhy == "" ? "" : "  ||  ") + saidNotShown;
    if (created.Count == 0) problem = saidNotShown + " NOTHING WAS DIMENSIONED.";
}
if (viewNotListed)
    refusedWhy += (refusedWhy == "" ? "" : "  ||  ") + "It could NOT BE TOLD what '" + view.Name
        + "' shows - Revit would not list it. Look at the view.";
