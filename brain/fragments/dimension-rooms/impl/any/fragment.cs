// NOT STANDALONE. Assumes `doc`, `view`, `elements`, `measureTo` and
// `offsetMm` are in scope, and leaves `created`, `values`, `disagreed`,
// `notRectangular`, `noReference`, `notARoom`, `notShown`, `problem` and
// `refusedWhy` behind.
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
bool knownMode = wantCentre || wantOutside || mode == "inside" || mode == "finish" || mode == "";
if (!knownMode) problem = "\"" + measureTo + "\" is not inside, outside or centre, so NOTHING WAS DIMENSIONED.";

double offset = offsetMm * MmToFeet;
var boundaryOptions = new SpatialElementBoundaryOptions();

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

// The reference this mode wants, on one wall, judged against a point on the
// boundary segment that wall produced.
Func<Wall, XYZ, Reference> referenceFor = (wall, near) =>
{
    if (wantCentre)
    {
        try { return new Reference(wall); } catch { return null; }
    }

    Reference best = null;
    double bestDistance = wantOutside ? -1.0 : double.MaxValue;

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
            try
            {
                var hit = face.Project(near);
                if (hit == null) continue;
                if (wantOutside ? hit.Distance > bestDistance : hit.Distance < bestDistance)
                {
                    bestDistance = hit.Distance;
                    best = candidate;
                }
            }
            catch { }
        }
    }
    return best;
};

// How far past the room boundary this mode measures, on ONE side, in feet.
// Each wall's own thickness, so opposite walls of different types still give
// an honest expected number.
Func<Wall, double> beyond = wall =>
{
    if (wall == null || !(wantCentre || wantOutside)) return 0;
    try { return wantCentre ? wall.Width / 2.0 : wall.Width; } catch { return 0; }
};

foreach (var element in elements)
{
    if (!knownMode) break;
    var room = element as Room;
    if (room == null)
    {
        if (element != null) notARoom.Add(element.Id);
        continue;
    }

    double area = 0;
    try { area = room.Area; } catch { }
    if (area <= 0) { notARoom.Add(room.Id); continue; }

    IList<IList<BoundarySegment>> loops = null;
    try { loops = room.GetBoundarySegments(boundaryOptions); } catch { }
    if (loops == null || loops.Count == 0) { noReference.Add(room.Id); continue; }

    // A room with more than four segments in its outer loop is not a plain
    // rectangle. It is still dimensioned - its overall extent is an honest
    // answer - but it is named, because the overall size of an L is not what
    // somebody dimensioning each leg would draw.
    if (loops[0].Count != 4) notRectangular.Add(room.Id);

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

    Action noneThere = () => { if (!noReference.Contains(room.Id)) noReference.Add(room.Id); };

    Func<BoundarySegment, Wall> wallOf = segment =>
    {
        if (segment == null) return null;
        try { return doc.GetElement(segment.ElementId) as Wall; } catch { return null; }
    };

    Func<BoundarySegment, XYZ> midpointOf = segment =>
    {
        if (segment == null) return null;
        try
        {
            var curve = segment.GetCurve();
            return curve == null ? null : curve.Evaluate(0.5, true);
        }
        catch { return null; }
    };

    // One dimension: two opposite walls, a line drawn outside the room in the
    // direction being measured.
    Action<BoundarySegment, BoundarySegment, bool> drawOne = (first, second, alongX) =>
    {
        var wallOne = wallOf(first);
        var wallTwo = wallOf(second);
        if (wallOne == null || wallTwo == null) { noneThere(); return; }

        // VERSION 3: a dimension to a wall this view does not show would belong
        // to the view and never be seen. Both are asked, so both are named.
        var oneShown = viewShows(wallOne);
        var twoShown = viewShows(wallTwo);
        if (!oneShown || !twoShown)
        {
            noneThere();
            if (!roomsNotShown.Contains(room.Id)) roomsNotShown.Add(room.Id);
            return;
        }

        var referenceOne = referenceFor(wallOne, midpointOf(first));
        var referenceTwo = referenceFor(wallTwo, midpointOf(second));
        if (referenceOne == null || referenceTwo == null) { noneThere(); return; }

        double extent = alongX ? (maxX - minX) : (maxY - minY);
        double expected = extent + beyond(wallOne) + beyond(wallTwo);

        // The string sits clear of what is being MEASURED, so an outside
        // dimension is pushed out by the wall as well and the visible gap
        // stays what was asked for.
        double push = offset + (wantOutside ? Math.Max(beyond(wallOne), beyond(wallTwo)) : 0);

        XYZ from, to;
        if (alongX)
        {
            double lineY = minY - push;
            from = new XYZ(minX, lineY, z);
            to = new XYZ(maxX, lineY, z);
        }
        else
        {
            double lineX = minX - push;
            from = new XYZ(lineX, minY, z);
            to = new XYZ(lineX, maxY, z);
        }

        if (from.DistanceTo(to) < 1e-9) { noneThere(); return; }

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
        }

        if (dimension == null) { noneThere(); return; }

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

    if (lowInX != null && highInX != null && lowInX != highInX) drawOne(lowInX, highInX, true);
    if (lowInY != null && highInY != null && lowInY != highInY) drawOne(lowInY, highInY, false);
}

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
