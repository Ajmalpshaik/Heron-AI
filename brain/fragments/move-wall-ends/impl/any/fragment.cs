// NOT STANDALONE. Assumes `doc`, `elements`, `wallIds`, `whichEnd`, `toPoint`,
// `newLength`, `boundary` and `turn` are in scope; leaves `moved`, `movedWalls`,
// `eachWall`, `leftOut`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). Revit keeps lengths in feet; what
// is typed and what is said are MILLIMETRES, in plan, from the project's internal
// origin - as CREATE_WALL takes its points.
//
// ONE END OF A WALL MOVES AND THE OTHER STAYS. The wall's own location curve is
// written, so it keeps its id, type, height, doors and windows. Where the end
// goes is said ONE way: a point, a length, or a boundary the wall is trimmed or
// extended to.
//
// WRITING THE CURVE IS NOT PROOF IT TOOK (TRIM_EXTEND_ELEMENTS measured a write
// that did nothing and raised nothing). So after Revit has rebuilt the wall, both
// its ends are read again, every door, window and opening in it is looked for at
// the distance from the end that stayed, and the walls round it are checked not
// to have been dragged along. Any of them wrong and that wall is put back.
//
// THE WALLS ROUND IT are not only the ones at its two ends: LocationCurve's
// ElementsAtJoin says nothing of a partition that ends in its MIDDLE, of the
// wall it is trimmed to, or of one at the place it goes to. So every wall near
// its old and its new line is written down first. One that moved puts it back;
// one that only lost its join is named.
//
// EACH WALL HAS A SUB-TRANSACTION OF ITS OWN: one left out never stops the rest.
// TWO THINGS DO STOP THEM ALL. A REBUILD THAT FAILS is thrown past the catch
// that leaves one wall out, because Revit's reference says a model whose
// Regenerate failed must not even be read. And AN ERROR REVIT POSTS WHEN THE
// JOB IS KEPT comes after this has ended, and takes every wall back.
//
// VERSION 2 - what Revit 2024 did on 2026-12-27 (Group UF in NEEDS-CHECKING):
//   A partition that ended on the piece cut off made Revit refuse the WHOLE call
//   when it was kept, "Can't keep elements joined". So such a wall is found before
//   the change and left out, and the rest is done.
//   A joined end was left at its corner. The answer now names what holds it.
//   A wall swung round had its door 500 further on. A door is held by the number
//   of its place on the wall's line, and a wall whose START was moved before has
//   a line that starts at 500, not at 0. The swung line keeps the number at the
//   end that stays (keepsItsNumber). A move ALONG the line kept its door as it is.
//   A wall in a group reads as pinned too, so the group is asked first.
//
// WHAT IS NOT KNOWN WITHOUT REVIT, and is NEEDS-CHECKING's: whether Revit takes
// those numbers as given, and what it does with a partition on a wall that swings.
// Everything is read back, so the answer is a wall left out and never a moved door.

const double MillimetresPerFoot = 304.8;
// Read back within this of where it was asked is there.
const double PlacedWithinMm = 1.0;
// Shorter than this is a number typed in another unit: 4 meant as metres.
const double ShortestMm = 100.0;
// Longer than this is the same slip the other way, or two lines nearly parallel.
const double LongestMm = 1000000.0;

var moved = 0;
var movedWalls = new List<ElementId>();
var eachWall = "";
var leftOut = "";
var refused = "";
var findings = new List<string>();

// ---- RUN ALONE: begin (tests/test_wall_floor_room_tools.py)
var invariant = System.Globalization.CultureInfo.InvariantCulture;
Func<string, bool> notSaid = text =>
    string.IsNullOrWhiteSpace(text) || string.Equals(text.Trim(), "none", StringComparison.OrdinalIgnoreCase);
Func<string, double?> number = text =>
{
    double value;
    if (!double.TryParse((text ?? "").Trim(), System.Globalization.NumberStyles.Float, invariant, out value)) return null;
    return double.IsNaN(value) || double.IsInfinity(value) || Math.Abs(value) > 100000000.0 ? (double?)null : value;
};
// "x,y" or "x,y,z" - only the plan position is used. null when it is not a point.
Func<string, double[]> pointOf = text =>
{
    var parts = (text ?? "").Split(',').Select(p => number(p)).ToList();
    return (parts.Count == 2 || parts.Count == 3) && parts.All(p => p.HasValue)
        ? new[] { parts[0].Value, parts[1].Value } : null;
};
// "4000" is the new length, "+500" longer by, "-300" shorter by. null: not a length.
Func<string, double, double?> lengthAsked = (text, now) =>
{
    var said = (text ?? "").Trim();
    var value = number(said);
    if (!value.HasValue) return null;
    return said[0] == '+' || said[0] == '-' ? now + value.Value : value.Value;
};

// A PATH IN PLAN, lengths all in one unit.
//   straight  { 0, x, y, across x, across y, length }
//   arc       { 1, centre x, centre y, radius, angle at its start, +1 or -1, length }
Func<double[], double> lengthOf = path => path[path.Length - 1];
Func<double[], double> roundOf = path => path[0] == 0 ? 0 : 2 * Math.PI * path[3];
Func<double[], double, double[]> placeAt = (path, along) => path[0] == 0
    ? new[] { path[1] + path[3] * along, path[2] + path[4] * along }
    : new[] { path[1] + path[3] * Math.Cos(path[4] + path[5] * along / path[3]),
              path[2] + path[3] * Math.Sin(path[4] + path[5] * along / path[3]) };
// { how far along from its start, how far off it }. Round an arc, before its
// start is below 0 and past its end is above its length, whichever is nearer.
Func<double[], double, double, double[]> stationOf = (path, x, y) =>
{
    if (path[0] == 0)
    {
        var dx = x - path[1];
        var dy = y - path[2];
        return new[] { dx * path[3] + dy * path[4], Math.Abs(dx * path[4] - dy * path[3]) };
    }
    var fromCentre = Math.Sqrt((x - path[1]) * (x - path[1]) + (y - path[2]) * (y - path[2]));
    var swept = path[5] * (Math.Atan2(y - path[2], x - path[1]) - path[4]);
    swept = swept % (2 * Math.PI);
    if (swept < 0) swept += 2 * Math.PI;
    var along = swept * path[3];
    if (along > path[6] && 2 * Math.PI * path[3] - along < along - path[6]) along -= 2 * Math.PI * path[3];
    return new[] { along, Math.Abs(fromCentre - path[3]) };
};
// Every place the wall's own line, carried on past both ends, meets the boundary:
// { along the wall, along the boundary }. A straight boundary is carried on too;
// an arc is met only where it is drawn.
Func<double[], double[], List<double[]>> crossings = (path, edge) =>
{
    var at = new List<double[]>();
    if (path[0] == 0 && edge[0] == 0)
    {
        var turnBetween = path[3] * edge[4] - path[4] * edge[3];
        if (Math.Abs(turnBetween) > 1e-9)
            at.Add(placeAt(path, ((edge[1] - path[1]) * edge[4] - (edge[2] - path[2]) * edge[3]) / turnBetween));
    }
    else if (path[0] == 0 || edge[0] == 0)
    {
        var line = path[0] == 0 ? path : edge;
        var arc = path[0] == 0 ? edge : path;
        var nearest = (arc[1] - line[1]) * line[3] + (arc[2] - line[2]) * line[4];
        var off = Math.Abs((arc[1] - line[1]) * line[4] - (arc[2] - line[2]) * line[3]);
        if (off <= arc[3])
        {
            var half = Math.Sqrt(arc[3] * arc[3] - off * off);
            at.Add(placeAt(line, nearest - half));
            if (half > 1e-9) at.Add(placeAt(line, nearest + half));
        }
    }
    else
    {
        var dx = edge[1] - path[1];
        var dy = edge[2] - path[2];
        var apart = Math.Sqrt(dx * dx + dy * dy);
        if (apart > 1e-9 && apart <= path[3] + edge[3] && apart >= Math.Abs(path[3] - edge[3]))
        {
            var towards = (path[3] * path[3] - edge[3] * edge[3] + apart * apart) / (2 * apart);
            var half = Math.Sqrt(Math.Max(0, path[3] * path[3] - towards * towards));
            var mx = path[1] + dx * towards / apart;
            var my = path[2] + dy * towards / apart;
            at.Add(new[] { mx - dy * half / apart, my + dx * half / apart });
            if (half > 1e-9) at.Add(new[] { mx + dy * half / apart, my - dx * half / apart });
        }
    }
    return at.Select(p => new[] { stationOf(path, p[0], p[1])[0], stationOf(edge, p[0], p[1])[0] })
        .Where(s => edge[0] == 0 || (s[1] > -1e-6 && s[1] < edge[6] + 1e-6)).ToList();
};
// WHICH END GOES WHERE: { 0 the start or 1 the end, along the wall }, the shortest
// move. { -1, along } when it is as near to one end as to the other; null when no
// place leaves any wall. Round an arc a place is reached from either side.
Func<double[], IEnumerable<double>, string, double, double[]> endFor = (path, places, which, least) =>
{
    double[] best = null;
    var shortest = double.MaxValue;
    var length = lengthOf(path);
    foreach (var place in places)
    {
        var along = place;
        var end = which == "start" ? 0 : which == "end" ? 1 : Math.Abs(along) <= Math.Abs(along - length) ? 0 : 1;
        if (end == 0 && along > length - least && path[0] == 1) along -= roundOf(path);
        if (end == 1 && along < least && path[0] == 1) along += roundOf(path);
        if (end == 0 ? along > length - least : along < least) continue;
        var move = end == 0 ? Math.Abs(along) : Math.Abs(along - length);
        if (move >= shortest) continue;
        shortest = move;
        best = which == "nearest" && Math.Abs(Math.Abs(along) - Math.Abs(along - length)) < least / 100
            ? new[] { -1.0, along } : new[] { (double)end, along };
    }
    return best;
};
// HOW FAR A PLACE IS FROM A WALL, measured past its ends too: 0 on its line.
Func<double[], double, double, double> farFrom = (path, x, y) =>
{
    var station = stationOf(path, x, y);
    var past = Math.Max(0, Math.Max(-station[0], station[0] - lengthOf(path)));
    return Math.Sqrt(past * past + station[1] * station[1]);
};
// Whether a wall that ended at x, y on this one is left standing free by the
// change: further from it now, by more than half of its own thickness.
Func<double[], double[], double, double, double, bool> standsFree = (was, now, x, y, half) =>
    farFrom(now, x, y) > farFrom(was, x, y) + half;
// The way a straight wall runs, 0 to 360 degrees from X, and how far it swung.
Func<double[], double> bearingOf = path => (Math.Atan2(path[4], path[3]) * 180 / Math.PI + 360) % 360;
Func<double[], double[], double> swungBy = (was, now) =>
{
    var apart = Math.Abs(bearingOf(now) - bearingOf(was));
    return Math.Min(apart, 360 - apart);
};
// THE PATH A WALL WILL FOLLOW, from its start to its end as before. `end` is the
// one that moves, to `along`; or a straight wall swings round to `turnedTo`.
Func<double[], int, double, double[], double[]> pathAfter = (path, end, along, turnedTo) =>
{
    var length = lengthOf(path);
    if (turnedTo != null)
    {
        var stays = placeAt(path, end == 0 ? length : 0);
        var from = end == 0 ? turnedTo : stays;
        var to = end == 0 ? stays : turnedTo;
        var run = Math.Sqrt((to[0] - from[0]) * (to[0] - from[0]) + (to[1] - from[1]) * (to[1] - from[1]));
        return new[] { 0, from[0], from[1], (to[0] - from[0]) / run, (to[1] - from[1]) / run, run };
    }
    var left = end == 0 ? length - along : along;
    if (path[0] == 1)
        return new[] { 1, path[1], path[2], path[3], path[4] + (end == 0 ? path[5] * along / path[3] : 0), path[5], left };
    var first = placeAt(path, end == 0 ? along : 0);
    return new[] { 0, first[0], first[1], path[3], path[4], left };
};
// WHICH WALLS END ON THE PIECE THAT GOES. met: where each one ended on this wall,
// and how far off still counts as on it. Not the ones joined at the end that
// moves: Revit holds that end at their corner, and that is said after the change.
Func<double[], double[], IDictionary<string, double[]>, ICollection<string>, List<string>> endsOnWhatGoes =
    (was, after, met, atItsEnd) => met.Where(pair => !atItsEnd.Contains(pair.Key)
        && standsFree(was, after, pair.Value[0], pair.Value[1], pair.Value[2])).Select(pair => pair.Key).ToList();
// THE SAME NUMBER AT THE END THAT STAYS. A line gives each place on it a number,
// and Revit holds a door by that number. { origin x, y, across x, y, the number at
// its start, at its end } of a line that follows `path` and has, at the end that
// stays, the number that end had: `atStart` or `atEnd`.
Func<double[], int, double, double, double[]> keepsItsNumber = (path, end, atStart, atEnd) =>
{
    var from = end == 0 ? atEnd - lengthOf(path) : atStart;
    return new[] { path[1] - path[3] * from, path[2] - path[4] * from, path[3], path[4], from, from + lengthOf(path) };
};
// ---- RUN ALONE: end

Func<double, string> mm = feet => Math.Round(feet * MillimetresPerFoot, 1).ToString("0.#", invariant);
Func<double[], string> spot = p => "(" + mm(p[0]) + ", " + mm(p[1]) + ")";
var within = PlacedWithinMm / MillimetresPerFoot;
var least = ShortestMm / MillimetresPerFoot;

// A curve as a path in plan, or null when it is neither straight nor a level arc.
Func<Curve, double[]> pathOf = curve =>
{
    var straight = curve as Line;
    if (straight != null && straight.IsBound)
    {
        var a = straight.GetEndPoint(0);
        var b = straight.GetEndPoint(1);
        var run = Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y));
        return run < 1e-6 ? null : new[] { 0, a.X, a.Y, (b.X - a.X) / run, (b.Y - a.Y) / run, run };
    }
    var arc = curve as Arc;
    if (arc == null || Math.Abs(arc.Normal.Z) < 0.99999) return null;
    if (!arc.IsBound) return new[] { 1, arc.Center.X, arc.Center.Y, arc.Radius, 0, 1, 2 * Math.PI * arc.Radius };
    var from = arc.GetEndPoint(0);
    var path = new[] { 1, arc.Center.X, arc.Center.Y, arc.Radius,
        Math.Atan2(from.Y - arc.Center.Y, from.X - arc.Center.X), 1, arc.Length };
    var middle = arc.Evaluate(0.5, true);
    var said = placeAt(path, arc.Length / 2);
    if (Math.Abs(said[0] - middle.X) + Math.Abs(said[1] - middle.Y) > within) path[5] = -1;
    return path;
};
Func<double[], double[], double, Curve> curveOf = (first, last, z) =>
    Line.CreateBound(new XYZ(first[0], first[1], z), new XYZ(last[0], last[1], z));

// ---------------------------------------------------------------------------
// THE REQUEST, READ WHOLE BEFORE ANY WALL IS TOUCHED.
// ---------------------------------------------------------------------------
var saidWays = new[] { toPoint, newLength, boundary }.Count(text => !notSaid(text));
var end0or1 = notSaid(whichEnd) ? "" : whichEnd.Trim().ToLowerInvariant();
if (saidWays == 0)
    refused = "Where the end goes was not said. Give one of: a point \"x,y\" in millimetres (toPoint); a length in "
        + "millimetres, or +500 or -300 for longer or shorter by (newLength); or what to trim or extend to (boundary)";
else if (saidWays > 1)
    refused = "Where the end goes was said more than one way. Give a point, a length or a boundary - one of them";
else if (end0or1 != "" && end0or1 != "start" && end0or1 != "end" && end0or1 != "nearest")
    refused = "\"" + whichEnd.Trim() + "\" is not an end. Say start - the end the wall was drawn from - end, or nearest";
else if (!notSaid(newLength) && end0or1 == "nearest")
    refused = "A length has no nearest end. Say which end moves: start or end. Left out, the end moves and the start stays";

double[] aim = null;
if (refused.Length == 0 && !notSaid(toPoint))
{
    aim = pointOf(toPoint);
    if (aim == null)
        refused = "\"" + toPoint.Trim() + "\" is not one point - two numbers in MILLIMETRES with a comma between, like 6000,2500";
    else aim = new[] { aim[0] / MillimetresPerFoot, aim[1] / MillimetresPerFoot };
}
if (refused.Length == 0 && !notSaid(newLength) && !number(newLength).HasValue)
    refused = "\"" + newLength.Trim() + "\" is not a length. Digits only, in MILLIMETRES - 4000 - or +500 or -300";

// THE BOUNDARY: two points, a grid or a reference plane by name, or one id.
double[] edge = null;
var edgeName = "";
Element edgeElement = null;
if (refused.Length == 0 && !notSaid(boundary))
{
    var said = boundary.Trim();
    if (said.Contains(";"))
    {
        var two = said.Split(';').Where(p => p.Trim().Length > 0).Select(p => pointOf(p)).ToList();
        if (two.Count != 2 || two.Any(p => p == null))
            refused = "\"" + said + "\" is not a line of two points - \"0,5000; 8000,5000\" in MILLIMETRES";
        else
        {
            var run = Math.Sqrt(Math.Pow(two[1][0] - two[0][0], 2) + Math.Pow(two[1][1] - two[0][1], 2));
            if (run < 1) refused = "The two points of the boundary are the same place, so they give no line";
            else
                edge = new[] { 0, two[0][0] / MillimetresPerFoot, two[0][1] / MillimetresPerFoot,
                    (two[1][0] - two[0][0]) / run, (two[1][1] - two[0][1]) / run, run / MillimetresPerFoot };
            edgeName = "the line " + said;
        }
    }
    else
    {
        var isGrid = said.StartsWith("grid ", StringComparison.OrdinalIgnoreCase);
        var isPlane = said.StartsWith("plane ", StringComparison.OrdinalIgnoreCase);
        if (isGrid || isPlane)
        {
            var name = said.Substring(isGrid ? 5 : 6).Trim();
            var named = new FilteredElementCollector(doc).OfClass(isGrid ? typeof(Grid) : typeof(ReferencePlane))
                .Where(e => string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase)).ToList();
            if (named.Count == 1) edgeElement = named[0];
            else
                refused = string.Format("{0} {1} in this model {2} called \"{3}\"{4}", named.Count == 0 ? "No" : named.Count.ToString(),
                    isGrid ? "grid" : "reference plane", named.Count > 1 ? "are" : "is", name,
                    named.Count > 1 ? " - give the id of the one meant" : "");
        }
        else if (said.All(c => c >= '0' && c <= '9'))
        {
            // As TEXT, against each element's own id (D-05).
            foreach (var candidate in new FilteredElementCollector(doc).WhereElementIsNotElementType())
                if (candidate.Id.ToString() == said) { edgeElement = candidate; break; }
            if (edgeElement == null)
                refused = "No element with the id " + said + " is in this model. For a grid write \"grid " + said
                    + "\"; for a line in a linked model give two points on it";
        }
        else
            refused = "\"" + said + "\" is not a boundary. Give an element's id, \"grid B\", \"plane \" and its name, or two "
                + "points \"0,5000; 8000,5000\" in MILLIMETRES";
    }
    if (refused.Length == 0 && edgeElement != null)
    {
        Curve drawn = null;
        var asPlane = edgeElement as ReferencePlane;
        if (asPlane != null)
        {
            if (Math.Abs(asPlane.Normal.Z) < 1e-6) drawn = Line.CreateBound(asPlane.BubbleEnd, asPlane.FreeEnd);
        }
        else if (edgeElement is Grid) drawn = ((Grid)edgeElement).Curve;
        else if (edgeElement is CurveElement) drawn = ((CurveElement)edgeElement).GeometryCurve;
        else if (edgeElement.Location is LocationCurve) drawn = ((LocationCurve)edgeElement.Location).Curve;
        edge = drawn == null ? null : pathOf(drawn);
        edgeName = (edgeElement.Category == null ? "element" : edgeElement.Category.Name) + " \"" + edgeElement.Name
            + "\" (id " + edgeElement.Id + ")";
        if (edge == null)
            refused = edgeName + " has no one straight line or level arc in plan to trim or extend to. Give a wall, a grid, "
                + "a drawn line, a vertical reference plane, or two points";
    }
}

// THE WALLS: the ones typed by id when any are, else what was handed in.
var walls = new List<Element>();
if (refused.Length == 0)
{
    if (!notSaid(wallIds))
    {
        var typed = wallIds.Split(new[] { ',', ';', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries).Distinct().ToList();
        var bad = typed.Where(id => !id.All(c => c >= '0' && c <= '9')).ToList();
        if (bad.Count > 0)
            refused = "\"" + bad[0] + "\" is not an element id - digits only, with commas between";
        else
        {
            var wanted = new HashSet<string>(typed);
            foreach (var candidate in new FilteredElementCollector(doc).OfClass(typeof(Wall)))
                if (wanted.Contains(candidate.Id.ToString())) walls.Add(candidate);
            var missing = typed.Where(id => !walls.Any(w => w.Id.ToString() == id)).ToList();
            if (missing.Count > 0)
                refused = "No wall in this model has the id " + string.Join(", ", missing)
                    + ". A wall inside a link is changed in its own model";
        }
    }
    else
    {
        foreach (var element in elements ?? new List<Element>())
            if (element != null && !walls.Any(w => w.Id == element.Id)) walls.Add(element);
        if (walls.Count == 0) refused = "No wall was given. Select the walls, or type their ids (wallIds)";
    }
}
if (refused.Length > 0) refused += ". Nothing was changed";

// ---------------------------------------------------------------------------
// WALL BY WALL.
// ---------------------------------------------------------------------------
var lines = new List<string>();
var outs = new List<string>();
var rebuildFailed = false;
if (refused.Length == 0)
{
    // What Revit says is joined at one end of a line, this wall itself left out.
    Func<LocationCurve, int, ElementId, List<ElementId>> joinedAt = (line, e, self) =>
    {
        var ids = new List<ElementId>();
        var joined = line.get_ElementsAtJoin(e);
        if (joined != null)
            foreach (Element other in joined)
                if (other != null && other.Id != self) ids.Add(other.Id);
        return ids;
    };
    // WHAT HANGS ON A WALL WITHOUT CUTTING IT - a switch, a basin, a cabinet.
    // FindInserts gives what is set IN a wall, so these are looked up by host.
    var hungOn = new Dictionary<ElementId, List<ElementId>>();
    foreach (FamilyInstance instance in new FilteredElementCollector(doc).OfClass(typeof(FamilyInstance)))
    {
        if (!(instance.Host is Wall)) continue;
        List<ElementId> hung;
        if (!hungOn.TryGetValue(instance.Host.Id, out hung)) hungOn[instance.Host.Id] = hung = new List<ElementId>();
        hung.Add(instance.Id);
    }
    foreach (var element in walls)
    {
        var wall = element as Wall;
        var label = (wall == null ? (element.Category == null ? "element" : element.Category.Name) : "wall")
            + " " + element.Id + " \"" + element.Name + "\"";
        string why = null;

        // ---- WHAT THIS WALL IS ----
        LocationCurve location = null;
        double[] path = null;
        if (wall == null)
            why = "it is not a wall. TRIM_EXTEND_ELEMENTS brings two ducts, pipes or lines to one corner";
        else if (wall.IsStackedWallMember)
            why = "it is one part of the stacked wall " + wall.StackedWallOwnerId + ", and a stacked wall is not done here. Drag its end in Revit";
        // Revit's reference does not say whether FindInserts and the joins of a
        // stacked wall give what belongs to its parts, so a loss could go unsaid.
        else if (wall.IsStackedWall)
            why = "it is a stacked wall, and the doors in its parts and the walls joined to them are not seen here. Drag its end in Revit";
        // The group first: Revit reads what is in a group as pinned too.
        else if (wall.GroupId != ElementId.InvalidElementId) why = "it is in a group. Change it in Edit Group";
        else if (wall.Pinned) why = "it is pinned. Unpin it and ask again";
        else if (wall.DesignOption != null && wall.DesignOption.Id != DesignOption.GetActiveDesignOptionId(doc))
            why = "it is in the design option \"" + wall.DesignOption.Name + "\", which is not the one being edited";
        else if (edgeElement != null && edgeElement.Id == wall.Id) why = "it is the boundary itself";
        if (why == null && doc.IsWorkshared)
        {
            string owner;
            if (WorksharingUtils.GetCheckoutStatus(doc, wall.Id, out owner) == CheckoutStatus.OwnedByOtherUser)
                why = "it is held by " + (string.IsNullOrEmpty(owner) ? "another user" : owner) + " in this shared model";
        }
        if (why == null)
        {
            location = wall.Location as LocationCurve;
            path = location == null ? null : pathOf(location.Curve);
            if (path == null) why = "it does not follow a straight line or an arc, so its end cannot be moved along it";
            // Its grid lines, panels and curtain doors change with its length, and nothing
            // below reads them back - so it is said, and not done half seen.
            else if (wall.CurtainGrid != null)
                why = "it is a curtain wall, whose grid lines, panels and doors change with its length and are not checked here. Drag its end in Revit";
            else if (wall.GetDependentElements(new ElementClassFilter(typeof(Sketch))).Count > 0)
                why = "its profile was edited, so its sketch decides its ends and not its line. Use Edit Profile";
        }
        if (why != null) { outs.Add(label + ": " + why); continue; }

        // ---- WHERE ITS END GOES ----
        var length = lengthOf(path);
        var end = 1;
        var along = length;
        double[] turnedTo = null;
        var edgeNote = "";
        if (!notSaid(newLength))
        {
            var asked = lengthAsked(newLength, length * MillimetresPerFoot).Value;
            if (asked < ShortestMm || asked > LongestMm)
                why = string.Format("it is {0} mm long and would be {1} mm. This makes a wall of {2} mm to {3} m; lengths are "
                    + "MILLIMETRES, so 4 m is 4000", mm(length), Math.Round(asked, 1).ToString("0.#", invariant),
                    ShortestMm, LongestMm / 1000);
            else
            {
                end = end0or1 == "start" ? 0 : 1;
                along = end == 0 ? length - asked / MillimetresPerFoot : asked / MillimetresPerFoot;
            }
        }
        else
        {
            var which = end0or1 == "" ? "nearest" : end0or1;
            double[] goes = null;
            if (aim != null)
            {
                var station = stationOf(path, aim[0], aim[1]);
                if (station[1] > within && !turn)
                {
                    var on = placeAt(path, station[0]);
                    why = string.Format("the point is {0} mm off its line. The nearest point on its line is {1}{2}", mm(station[1]),
                        spot(on), path[0] == 0 ? "; to swing the wall round to the point asked for, say so (turn true)" : "");
                }
                else if (station[1] > within && path[0] == 1)
                    why = "the point is " + mm(station[1]) + " mm off its arc, and only a straight wall can be swung round to a point";
                else if (station[1] > within)
                {
                    // SWUNG ROUND: the end that stays, then straight to the point.
                    var first = placeAt(path, 0);
                    var last = placeAt(path, length);
                    var toFirst = Math.Sqrt(Math.Pow(aim[0] - first[0], 2) + Math.Pow(aim[1] - first[1], 2));
                    var toLast = Math.Sqrt(Math.Pow(aim[0] - last[0], 2) + Math.Pow(aim[1] - last[1], 2));
                    end = which == "start" ? 0 : which == "end" ? 1 : toFirst <= toLast ? 0 : 1;
                    if (which == "nearest" && Math.Abs(toFirst - toLast) < within)
                        why = "the point is as near to one end as to the other. Say which end moves: start or end";
                    else if ((end == 0 ? toLast : toFirst) < least)
                        why = "the point is on the end that stays, so no wall would be left";
                    else turnedTo = aim;
                }
                else goes = endFor(path, new[] { station[0] }, which, least);
            }
            else
            {
                var met = crossings(path, edge);
                if (met.Count == 0)
                    why = "its line never meets " + edgeName;
                else goes = endFor(path, met.Select(m => m[0]), which, least);
                if (goes != null && edge[0] == 0)
                {
                    var onEdge = met.OrderBy(m => Math.Abs(m[0] - goes[1])).First()[1];
                    if (onEdge < -within || onEdge > edge[5] + within)
                        edgeNote = "; it meets that line " + mm(onEdge < 0 ? -onEdge : onEdge - edge[5]) + " mm past its end";
                }
            }
            if (why == null && turnedTo == null)
            {
                if (goes == null) why = "no wall would be left between there and the end that stays";
                else if (goes[0] < 0) why = "that place is as near to one end as to the other. Say which end moves: start or end";
                else { end = (int)goes[0]; along = goes[1]; }
            }
        }

        // ---- ITS LINE AS IT WILL BE ----
        var stays = placeAt(path, end == 0 ? length : 0);
        var was = placeAt(path, end == 0 ? 0 : length);
        var goesTo = turnedTo ?? placeAt(path, along);
        var newRun = turnedTo != null
            ? Math.Sqrt(Math.Pow(goesTo[0] - stays[0], 2) + Math.Pow(goesTo[1] - stays[1], 2))
            : end == 0 ? length - along : along;
        if (why == null && path[0] == 1 && newRun > roundOf(path) - least)
            why = "it would run all the way round its circle";
        if (why == null && (newRun * MillimetresPerFoot > LongestMm))
            why = "it would be " + mm(newRun) + " mm long, more than this makes a wall";
        if (why == null && turnedTo == null && Math.Abs(goesTo[0] - was[0]) + Math.Abs(goesTo[1] - was[1]) < within / 2)
        {
            lines.Add(label + ": its " + (end == 0 ? "start" : "end") + " is already there. Nothing to change");
            continue;
        }

        // ---- WHAT IS IN IT: doors, windows, openings, walls set in it ----
        // Each by how far it is from the end that stays: {from, to, middle}.
        Func<Element, double[], bool, double[]> reachOf = (insert, onPath, fromStart) =>
        {
            var points = new List<XYZ>();
            var half = 0.0;
            var opening = insert as Opening;
            var at = insert.Location as LocationPoint;
            var on = insert.Location as LocationCurve;
            if (opening != null && opening.IsRectBoundary) points.AddRange(opening.BoundaryRect);
            else if (at != null)
            {
                points.Add(at.Point);
                var instance = insert as FamilyInstance;
                if (instance != null && instance.Symbol != null)
                    foreach (var id in new[] { BuiltInParameter.DOOR_WIDTH, BuiltInParameter.WINDOW_WIDTH, BuiltInParameter.FAMILY_WIDTH_PARAM })
                    {
                        var width = instance.Symbol.get_Parameter(id) ?? instance.get_Parameter(id);
                        if (width != null && width.StorageType == StorageType.Double) half = Math.Max(half, width.AsDouble() / 2);
                    }
            }
            else if (on != null && on.Curve.IsBound) { points.Add(on.Curve.GetEndPoint(0)); points.Add(on.Curve.GetEndPoint(1)); }
            if (points.Count == 0) return null;
            var stations = points.Select(p => stationOf(onPath, p.X, p.Y)[0])
                .Select(s => fromStart ? s : lengthOf(onPath) - s).ToList();
            return new[] { stations.Min() - half, stations.Max() + half, (stations.Min() + stations.Max()) / 2 };
        };
        var inserts = new Dictionary<ElementId, double[]>();
        if (why == null)
        {
            var inTheWay = new List<string>();
            var hangs = hungOn.ContainsKey(wall.Id) ? hungOn[wall.Id] : new List<ElementId>();
            foreach (var id in wall.FindInserts(true, false, true, true).Concat(hangs).Distinct())
            {
                var insert = doc.GetElement(id);
                var reach = insert == null ? null : reachOf(insert, path, end == 1);
                inserts[id] = reach;
                if (reach != null && newRun < length && reach[1] > newRun + within)
                    inTheWay.Add((insert.Category == null ? "" : insert.Category.Name + " ") + "\"" + insert.Name + "\" (id " + id
                        + "), which reaches " + mm(reach[1]) + " mm from the end that stays");
            }
            if (inTheWay.Count > 0)
                why = "at " + mm(newRun) + " mm long it would lose " + string.Join("; ", inTheWay.Take(4))
                    + (inTheWay.Count > 4 ? " and " + (inTheWay.Count - 4) + " more" : "");
        }
        if (why != null) { outs.Add(label + ": " + why); continue; }

        // ---- THE WALLS ROUND IT, which must not move ----
        // neighbours: where each one is. metAt: where one of them ENDS on this
        // wall, wherever along it that is, and half of its own thickness.
        var neighbours = new Dictionary<ElementId, XYZ[]>();
        var metAt = new Dictionary<ElementId, double[]>();
        var heldBefore = new HashSet<ElementId>();
        var notRead = new HashSet<ElementId>();
        Action<Element> watch = other =>
        {
            if (other == null || other.Id == wall.Id || neighbours.ContainsKey(other.Id)) return;
            var its = other.Location as LocationCurve;
            if (its == null || !its.Curve.IsBound) { notRead.Add(other.Id); return; }
            neighbours[other.Id] = new[] { its.Curve.GetEndPoint(0), its.Curve.GetEndPoint(1) };
            for (var e = 0; e < 2; e++)
                if (joinedAt(its, e, other.Id).Contains(wall.Id))
                {
                    heldBefore.Add(other.Id);
                    // A curtain wall may have no thickness to give; then its line alone counts.
                    var half = 0.0;
                    try { if (other is Wall) half = ((Wall)other).Width / 2; } catch (Exception) { half = 0; }
                    metAt[other.Id] = new[] { neighbours[other.Id][e].X, neighbours[other.Id][e].Y, half };
                }
        };
        for (var e = 0; e < 2; e++)
            foreach (var id in joinedAt(location, e, wall.Id)) { heldBefore.Add(id); watch(doc.GetElement(id)); }
        if (edgeElement is Wall) watch(edgeElement);
        // Every other wall within a metre of its box, old and new together.
        var round = new FilteredElementCollector(doc).OfClass(typeof(Wall));
        var box = wall.get_BoundingBox(null);
        if (box != null)
        {
            var from = Math.Min(0, along);
            var over = Enumerable.Range(0, 17).Select(k => placeAt(path, from + (Math.Max(length, along) - from) * k / 16)).ToList();
            over.Add(goesTo);
            var aside = 1000.0 / MillimetresPerFoot;
            round = round.WherePasses(new BoundingBoxIntersectsFilter(new Outline(
                new XYZ(Math.Min(box.Min.X, over.Min(p => p[0])) - aside, Math.Min(box.Min.Y, over.Min(p => p[1])) - aside, box.Min.Z - aside),
                new XYZ(Math.Max(box.Max.X, over.Max(p => p[0])) + aside, Math.Max(box.Max.Y, over.Max(p => p[1])) + aside, box.Max.Z + aside))));
        }
        foreach (var other in round.ToList()) watch(other);

        // ---- WHAT HOLDS THE END THAT MOVES, AND WHAT ENDS ON THE PIECE THAT GOES ----
        var heldThere = joinedAt(location, end, wall.Id).Distinct().ToList();
        var after = pathAfter(path, end, along, turnedTo);
        var onWhatGoes = endsOnWhatGoes(path, after, metAt.ToDictionary(pair => pair.Key.ToString(),
            pair => new[] { pair.Value[0], pair.Value[1], pair.Value[2] + within }), heldThere.Select(id => id.ToString()).ToList());
        if (onWhatGoes.Count > 0)
        {
            outs.Add(label + ": " + string.Join(", ", onWhatGoes.Select(id => "the wall " + id)) + (onWhatGoes.Count == 1 ? " ends" : " end")
                + (turnedTo == null ? " on the piece that would be cut off" : " on it, and it would swing away from there")
                + ". Revit does not keep a wall joined to nothing, and takes the whole call back. Move or shorten "
                + (onWhatGoes.Count == 1 ? "that wall" : "those walls") + " first, or let the end that meets this one go with "
                + "DISALLOW_JOIN (allowJoin false), then ask again. Nothing was changed on this wall");
            continue;
        }

        // Dimensions and tags that belong to it, to say which went.
        var notes = wall.GetDependentElements(null).Where(id =>
        {
            var one = doc.GetElement(id);
            return one is Dimension || (one != null && one.OwnerViewId != ElementId.InvalidElementId);
        }).ToList();
        var unseen = new HashSet<ElementId>(inserts.Where(pair => pair.Value == null).Select(pair => pair.Key));

        // ---- THE CHANGE, AND THE READ-BACK ----
        double[] newPath = null;
        using (var step = new SubTransaction(doc))
        {
            step.Start();
            try
            {
                var z = location.Curve.GetEndPoint(0).Z;
                Curve fresh;
                if (turnedTo != null)
                {
                    // Its numbers, not only its two ends: see keepsItsNumber.
                    var kept = keepsItsNumber(after, end, location.Curve.GetEndParameter(0), location.Curve.GetEndParameter(1));
                    fresh = Line.CreateUnbound(new XYZ(kept[0], kept[1], z), new XYZ(kept[2], kept[3], 0));
                    fresh.MakeBound(kept[4], kept[5]);
                }
                else if (path[0] == 0)
                    fresh = end == 0 ? curveOf(goesTo, stays, z) : curveOf(stays, goesTo, z);
                else
                {
                    var middle = placeAt(path, end == 0 ? (along + length) / 2 : along / 2);
                    var first = end == 0 ? goesTo : stays;
                    var last = end == 0 ? stays : goesTo;
                    fresh = Arc.Create(new XYZ(first[0], first[1], z), new XYZ(last[0], last[1], z), new XYZ(middle[0], middle[1], z));
                }
                location.Curve = fresh;
                try { doc.Regenerate(); }
                catch (Exception notRebuilt)
                {
                    rebuildFailed = true;
                    throw new InvalidOperationException("Revit could not rebuild the model with " + label + " changed - "
                        + notRebuilt.Message + ". A model that did not rebuild must not be read again, so nothing this call did "
                        + "is kept, on any wall");
                }

                var now = wall.Location as LocationCurve;
                newPath = now == null ? null : pathOf(now.Curve);
                if (newPath == null) why = "Revit gives no line for it after the change";
                else
                {
                    var stayed = placeAt(newPath, end == 0 ? lengthOf(newPath) : 0);
                    var landed = placeAt(newPath, end == 0 ? 0 : lengthOf(newPath));
                    if (Math.Abs(stayed[0] - stays[0]) > within || Math.Abs(stayed[1] - stays[1]) > within)
                        why = "the end that had to stay came out at " + spot(stayed) + " and not " + spot(stays);
                    else if (Math.Abs(landed[0] - goesTo[0]) > within || Math.Abs(landed[1] - goesTo[1]) > within)
                        why = "Revit left its end at " + spot(landed) + " and not " + spot(goesTo)
                            + (heldThere.Count == 0 ? "" : ". It is joined there to " + string.Join(", ", heldThere.Select(id => id.ToString()))
                                + ", and Revit holds a joined end. Let that join go first with DISALLOW_JOIN (allowJoin false, whichEnd "
                                + (end == 0 ? "start" : "end") + ") on this wall, then ask again");
                    else if (Math.Abs(lengthOf(newPath) - newRun) > within)
                        why = "it reads " + mm(lengthOf(newPath)) + " mm long and not " + mm(newRun);
                }
                if (why == null)
                    foreach (var pair in inserts)
                    {
                        var insert = doc.GetElement(pair.Key);
                        if (insert == null) { why = "the element with id " + pair.Key + " in or on it was lost"; break; }
                        var reach = pair.Value == null ? null : reachOf(insert, newPath, end == 1);
                        if (reach == null) unseen.Add(pair.Key);
                        if (reach != null && Math.Abs(reach[2] - pair.Value[2]) > within)
                        {
                            why = "\"" + insert.Name + "\" (id " + pair.Key + ") in it moved from " + mm(pair.Value[2]) + " to "
                                + mm(reach[2]) + " mm from the end that stays";
                            break;
                        }
                    }
                if (why == null)
                    foreach (var pair in neighbours)
                    {
                        var other = doc.GetElement(pair.Key);
                        var its = other == null ? null : other.Location as LocationCurve;
                        if (its == null || !its.Curve.IsBound || its.Curve.GetEndPoint(0).DistanceTo(pair.Value[0]) > within
                            || its.Curve.GetEndPoint(1).DistanceTo(pair.Value[1]) > within)
                        {
                            why = (heldBefore.Contains(pair.Key) ? "the wall joined to it, id " : "a wall beside it, id ") + pair.Key
                                + ", moved with it";
                            break;
                        }
                    }
                if (why == null && step.Commit() != TransactionStatus.Committed) why = "Revit would not keep the change";
            }
            // Not for a rebuild that failed: that one leaves through here, the step is
            // taken back as it goes, and Heron takes back the rest.
            catch (Exception failed) when (!rebuildFailed && failed.GetType().Name != "RegenerationFailedException")
            {
                why = "Revit would not do it - " + failed.Message;
            }
            if (why != null && step.HasStarted() && !step.HasEnded()) step.RollBack();
        }
        if (why != null)
        {
            outs.Add(label + ": " + why + ". It was put back as it was");
            continue;
        }

        moved++;
        movedWalls.Add(wall.Id);
        // WHAT HOLDS IT NOW, read off both sides of each join. One whose join went, or
        // that stands free of the wall now, is named.
        var line = (LocationCurve)wall.Location;
        var atEnd = joinedAt(line, end, wall.Id);
        var heldNow = new HashSet<ElementId>(atEnd.Concat(joinedAt(line, 1 - end, wall.Id)));
        foreach (var id in neighbours.Keys)
        {
            var its = (LocationCurve)doc.GetElement(id).Location;
            if (joinedAt(its, 0, id).Contains(wall.Id) || joinedAt(its, 1, id).Contains(wall.Id)) heldNow.Add(id);
        }
        var letGo = heldBefore.Where(id => !heldNow.Contains(id) || (metAt.ContainsKey(id)
            && standsFree(path, newPath, metAt[id][0], metAt[id][1], metAt[id][2] + within))).ToList();
        var gained = heldNow.Where(id => !heldBefore.Contains(id) && !atEnd.Contains(id)).ToList();
        var goneNotes = notes.Count(id => doc.GetElement(id) == null);
        var seen = inserts.Count - unseen.Count;
        Func<string, IEnumerable<ElementId>, string> named = (words, ids) =>
            ids.Any() ? ", " + words + " " + string.Join(", ", ids.Select(id => id.ToString())) : "";
        lines.Add(string.Format("{0}: its {1} went from {2} to {3}, {4} mm long before and {5} now{6}{7}{8}", label,
            end == 0 ? "start" : "end", spot(was), spot(goesTo), mm(length), mm(newRun), edgeNote,
            turnedTo == null || swungBy(path, newPath) < 0.1 ? "" : string.Format(invariant, ", swung round from {0:0.0} to {1:0.0} degrees",
                bearingOf(path), bearingOf(newPath)),
            seen == 0 ? "" : ", " + seen + " door(s), window(s), opening(s) and things hung on it where they were")
            + named("NOT CHECKED, their place could not be read:", unseen)
            + named("joined there to", atEnd) + named("and now also to", gained)
            + named("NO LONGER JOINED to the wall(s)", letGo)
            + named("the wall(s) joined to it that have no line to read:", notRead.Where(id => heldBefore.Contains(id)))
            + (goneNotes == 0 ? "" : ", " + goneNotes + " dimension(s) or tag(s) of it went with the change"));
    }

    eachWall = string.Join(" || ", lines);
    leftOut = string.Join(" || ", outs);
    if (moved == 0 && lines.Count == 0)
        refused = "No wall was changed - " + leftOut;
    findings.Add(string.Format("{0} wall end(s) moved and read back, {1} already there, {2} left out{3}", moved,
        lines.Count - moved, outs.Count, edgeName.Length == 0 ? "" : ". Boundary: " + edgeName + ", at its own line in plan"));
    if (moved > 0 && walls.Count > 1)
        findings.Add("If Revit shows an error when this is kept, every wall of this call goes back, not only the one it names");
    findings.AddRange(lines);
    findings.AddRange(outs.Select(text => "LEFT OUT - " + text));
}
else findings.Add(refused);
