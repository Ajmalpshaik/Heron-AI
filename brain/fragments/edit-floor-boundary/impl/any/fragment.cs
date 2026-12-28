// NOT STANDALONE. Assumes `doc`, `editScopeFailures`, `elements`, `elementId`,
// `outline` and `holes` are in scope; leaves `changed`, `changedElement`,
// `report`, `refused` and `findings` behind.
//
// RUNS WITH NO TRANSACTION OPEN, INSIDE HERON'S GROUP (D-112), as
// SHAPE_WALL_TOPS_TO_ROOF does and for its reason: a sketch is edited only in a
// SketchEditScope, which "can only be started when there is no transaction
// active" (RevitAPI.xml, SketchEditScope.Start). So the card declares the ambient
// `editScopeFailures` need and hands it to every transaction and scope here.
// Lengths are internal FEET inside; what is typed and said is MILLIMETRES.
//
// WHAT IT DOES, in the element's OWN sketch: an edge that did not change is not
// touched, a straight edge that has a new place is MOVED there and stays the same
// line, and only the rest is deleted or drawn new. The element is never made
// again, so its id, type, level and height are its own.
//
// VERSION 4 (row 5b-2576) deletes a line only where it must: a dimension on a
// deleted line made Revit put the whole job back. Moving was seen to work on
// Revit 2024, on a square floor with one side moved; the rest is NOT RUN there.
// An ARC that changed is still deleted and drawn: moving one was never tried.
//
// WHAT IS REFUSED BEFORE ANY LINE IS TOUCHED: an outline that crosses itself; a
// floor that slopes or has shape points, because its slope hangs on the lines
// that would go; a door, light or opening on it that the new outline would leave
// standing on nothing; and a dimension on an edge that would go or turn.
//
// AFTER REVIT HAS CLOSED THE SKETCH everything is read back: the outline, the
// type, the level, the height, and every element that hung on it. Wrong there is
// THROWN, so Heron's group puts the whole call back - EXTEND_ROOF_TO_ROOF's way.
//
// SEEN IN PART on a floor (versions 1 and 3, Revit 2024), never on a ceiling. The
// way into the sketch is proved on a wall's profile (SHAPE_WALL_TOPS_TO_ROOF).

const double MillimetresPerFoot = 304.8;
const double SquareMetresPerSquareFoot = 0.09290304;

var changed = 0;
var changedElement = ElementId.InvalidElementId;
var report = "";
var refused = "";
var findings = new List<string>();

// ---- RUN ALONE: begin (tests/test_wall_floor_room_tools.py)
var invariant = System.Globalization.CultureInfo.InvariantCulture;
var outlineWhy = "";
Func<string, bool> notSaid = text => string.IsNullOrWhiteSpace(text);
// "x,y" - or "x,y,z", its height not used - in millimetres; null and why if not.
Func<string, double[]> pointOf = text =>
{
    var at = new List<double>();
    foreach (var part in (text ?? "").Split(','))
    {
        double value;
        if (!double.TryParse(part.Trim(), System.Globalization.NumberStyles.Float, invariant, out value)
            || double.IsNaN(value) || Math.Abs(value) > 100000000.0) break;
        at.Add(value);
    }
    if (at.Count == (text ?? "").Split(',').Length && (at.Count == 2 || at.Count == 3)) return new[] { at[0], at[1] };
    outlineWhy = "\"" + (text ?? "").Trim() + "\" is not a point - two numbers in MILLIMETRES with a comma between, like 6000,2500";
    return null;
};
Func<double, double, double, double, double> apart = (ax, ay, bx, by) => Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
// The circle through three points: { centre x, centre y, radius, angle at the
// first, how far round to the last, going through the middle one }.
Func<double[], double[]> circleOf = e =>
{
    var ux = e[3] - e[1]; var uy = e[4] - e[2];
    var vx = e[5] - e[1]; var vy = e[6] - e[2];
    var d = 2 * (ux * vy - uy * vx);
    if (Math.Abs(d) < 1e-6 * (apart(0, 0, ux, uy) * apart(0, 0, vx, vy) + 1e-9)) return null;
    var u = ux * ux + uy * uy;
    var v = vx * vx + vy * vy;
    var cx = e[1] + (vy * u - uy * v) / d;
    var cy = e[2] + (ux * v - vx * u) / d;
    var from = Math.Atan2(e[2] - cy, e[1] - cx);
    var to = Math.Atan2(e[6] - cy, e[5] - cx) - from;
    // d is positive when the three points turn anticlockwise.
    if (d > 0 && to < 0) to += 2 * Math.PI;
    if (d < 0 && to > 0) to -= 2 * Math.PI;
    return new[] { cx, cy, apart(cx, cy, e[1], e[2]), from, to };
};
// ONE LOOP: corners with ";" between, "arc MX,MY X,Y" for a curved edge, or
// "circle CX,CY R" alone. Its edges: { 0, x, y, x, y } or { 1, x, y, mx, my, x, y }.
Func<string, List<double[]>> loopOf = text =>
{
    var pieces = (text ?? "").Split(';').Select(p => System.Text.RegularExpressions.Regex.Replace(p.Trim(), @"\s*,\s*", ","))
        .Where(p => p.Length > 0).ToList();
    var edges = new List<double[]>();
    if (pieces.Count == 1 && pieces[0].StartsWith("circle", StringComparison.OrdinalIgnoreCase))
    {
        var words = pieces[0].Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        var centre = words.Length == 3 ? pointOf(words[1]) : null;
        double radius;
        if (centre == null || !double.TryParse(words[2], System.Globalization.NumberStyles.Float, invariant, out radius) || !(radius >= 1 && radius < 1e8))
        {
            outlineWhy = "\"" + pieces[0] + "\" is not a circle written \"circle CX,CY R\", in MILLIMETRES";
            return null;
        }
        edges.Add(new[] { 1, centre[0] + radius, centre[1], centre[0], centre[1] + radius, centre[0] - radius, centre[1] });
        edges.Add(new[] { 1, centre[0] - radius, centre[1], centre[0], centre[1] - radius, centre[0] + radius, centre[1] });
        return edges;
    }
    double[] first = null;
    double[] last = null;
    foreach (var piece in pieces)
    {
        var words = piece.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        var isArc = string.Equals(words[0], "arc", StringComparison.OrdinalIgnoreCase);
        if (isArc && (words.Length != 3 || last == null))
        {
            outlineWhy = "\"" + piece + "\" is not an arc written \"arc MX,MY X,Y\" after a corner - a point the edge passes "
                + "through, then where it ends, in MILLIMETRES";
            return null;
        }
        var through = isArc ? pointOf(words[1]) : null;
        if (isArc && through == null) return null;
        var next = pointOf(isArc ? words[2] : piece);
        if (next == null) return null;
        if (last == null) first = next;
        else edges.Add(isArc ? new[] { 1, last[0], last[1], through[0], through[1], next[0], next[1] }
                             : new[] { 0, last[0], last[1], next[0], next[1] });
        last = next;
    }
    // It closes itself, unless its last point is already on its first.
    if (first != null && edges.Count > 0 && apart(last[0], last[1], first[0], first[1]) > 1)
        edges.Add(new[] { 0, last[0], last[1], first[0], first[1] });
    else if (edges.Count > 0) { var e = edges[edges.Count - 1]; e[e.Length - 2] = first[0]; e[e.Length - 1] = first[1]; }
    if (edges.Count < 2 || (edges.Count == 2 && edges.All(e => e[0] == 0)))
    {
        outlineWhy = "An outline needs three corners or more, with semicolons between - \"0,0; 6000,0; 6000,4000; 0,4000\" in MILLIMETRES";
        return null;
    }
    foreach (var e in edges)
        if (apart(e[1], e[2], e[e.Length - 2], e[e.Length - 1]) < 1 || (e[0] == 1 && circleOf(e) == null))
        {
            outlineWhy = "The edge from " + e[1].ToString("0.#", invariant) + "," + e[2].ToString("0.#", invariant) + " to "
                + e[e.Length - 2].ToString("0.#", invariant) + "," + e[e.Length - 1].ToString("0.#", invariant)
                + (e[0] == 1 ? " is not an arc - its three points are in a line, or two are the same place"
                             : " has no length - under 1 mm, and a point is in MILLIMETRES");
            return null;
        }
    return edges;
};
// The loop as corners, a curved edge as 48 short straights.
Func<List<double[]>, List<double[]>> cornersOf = edges =>
{
    var at = new List<double[]>();
    foreach (var e in edges)
    {
        if (e[0] == 0) { at.Add(new[] { e[1], e[2] }); continue; }
        var c = circleOf(e);
        for (var k = 0; k < 48; k++)
            at.Add(new[] { c[0] + c[2] * Math.Cos(c[3] + c[4] * k / 48), c[1] + c[2] * Math.Sin(c[3] + c[4] * k / 48) });
    }
    return at;
};
Func<List<double[]>, double> areaOf = at =>
{
    var twice = 0.0;
    for (var i = 0; i < at.Count; i++)
        twice += at[i][0] * at[(i + 1) % at.Count][1] - at[(i + 1) % at.Count][0] * at[i][1];
    return Math.Abs(twice) / 2;
};
Func<double[], List<double[]>, bool> isInside = (p, at) =>
{
    var inside = false;
    for (int i = 0, j = at.Count - 1; i < at.Count; j = i++)
        if (at[i][1] > p[1] != at[j][1] > p[1]
            && p[0] < (at[j][0] - at[i][0]) * (p[1] - at[i][1]) / (at[j][1] - at[i][1]) + at[i][0]) inside = !inside;
    return inside;
};
// How near two straight pieces come; 0 when they cross.
Func<double[], double[], double[], double[], double> nearest = (a, b, c, d) =>
{
    Func<double[], double[], double[], double> side = (p, q, r) => (q[0] - p[0]) * (r[1] - p[1]) - (q[1] - p[1]) * (r[0] - p[0]);
    if (side(a, b, c) * side(a, b, d) < 0 && side(c, d, a) * side(c, d, b) < 0) return 0;
    Func<double[], double[], double[], double> off = (p, q, r) =>
    {
        var run = (q[0] - p[0]) * (q[0] - p[0]) + (q[1] - p[1]) * (q[1] - p[1]);
        var t = run <= 0 ? 0 : Math.Max(0, Math.Min(1, ((r[0] - p[0]) * (q[0] - p[0]) + (r[1] - p[1]) * (q[1] - p[1])) / run));
        return apart(p[0] + t * (q[0] - p[0]), p[1] + t * (q[1] - p[1]), r[0], r[1]);
    };
    return Math.Min(Math.Min(off(a, b, c), off(a, b, d)), Math.Min(off(c, d, a), off(c, d, b)));
};
// Whether two loops touch or cross - or one does with itself, when it is both.
Func<List<double[]>, List<double[]>, bool> touches = (one, two) =>
{
    var same = ReferenceEquals(one, two);
    for (var i = 0; i < one.Count; i++)
        for (var j = same ? i + 1 : 0; j < two.Count; j++)
        {
            var a = one[i]; var b = one[(i + 1) % one.Count];
            var c = two[j]; var d = two[(j + 1) % two.Count];
            if (same && (j == i + 1 || (i == 0 && j == one.Count - 1)))
            {
                // Neighbours share a corner: wrong only when one doubles back on the other.
                var corner = j == i + 1 ? b : a;
                var p = j == i + 1 ? a : b;
                var q = j == i + 1 ? d : c;
                var cross = (p[0] - corner[0]) * (q[1] - corner[1]) - (p[1] - corner[1]) * (q[0] - corner[0]);
                var along = (p[0] - corner[0]) * (q[0] - corner[0]) + (p[1] - corner[1]) * (q[1] - corner[1]);
                if (along > 0 && Math.Abs(cross) < 1e-6 * along) return true;
                continue;
            }
            if (nearest(a, b, c, d) < 0.5) return true;
        }
    return false;
};
// METRES TYPED FOR MILLIMETRES: 6,4 makes a floor 6 mm by 4. Only how far the
// WHOLE of it reaches is looked at - a 50 mm notch or chamfer is a real edge. ""
// when it is large enough.
Func<List<double[]>, List<List<double[]>>, string> sizeWhy = (outer, inner) =>
{
    Func<List<double[]>, double[]> across = at => new[] { at.Max(p => p[0]) - at.Min(p => p[0]), at.Max(p => p[1]) - at.Min(p => p[1]) };
    Func<double[], string> said = size => size[0].ToString("0.#", invariant) + " x " + size[1].ToString("0.#", invariant) + " mm";
    // A circle worked out from its points is a hair under its own diameter.
    const double Hair = 0.01;
    var whole = across(outer);
    // BOTH ways: a threshold of 150 by 900 is a real floor.
    if (whole.Max() < 300 - Hair)
        return "The whole outline is only " + said(whole) + ". It looks like METRES, and a point is in MILLIMETRES - 6 m is 6000";
    for (var i = 0; i < inner.Count; i++)
        if (across(inner[i]).Min() < 10 - Hair)
            return "Hole " + (i + 1) + " is only " + said(across(inner[i])) + ". A point is in MILLIMETRES - 3 m is 3000";
    return "";
};
// What is wrong with an outline and its holes together, or "".
Func<List<double[]>, List<List<double[]>>, string> setWhy = (outer, inner) =>
{
    if (touches(outer, outer)) return "The outline crosses or touches itself";
    for (var i = 0; i < inner.Count; i++)
    {
        if (touches(inner[i], inner[i])) return "Hole " + (i + 1) + " crosses or touches itself";
        if (touches(outer, inner[i]) || !isInside(inner[i][0], outer)) return "Hole " + (i + 1) + " is not wholly inside the outline";
        for (var j = 0; j < i; j++)
            if (touches(inner[i], inner[j]) || isInside(inner[i][0], inner[j]) || isInside(inner[j][0], inner[i]))
                return "Holes " + (j + 1) + " and " + (i + 1) + " meet";
    }
    return "";
};
// VERSION 4 (row 5b-2576): WHICH OLD EDGE BECOMES WHICH NEW ONE. An edge here is
// { 0, x, y, x, y }, { 1, x, y, mx, my, x, y }, or 2 and 3 for a curve this card
// never draws, which is never matched.
Func<double[], double[]> turnedRound = e => e[0] == 1 ? new[] { 1, e[5], e[6], e[3], e[4], e[1], e[2] } : new[] { e[0], e[3], e[4], e[1], e[2] };
Func<double[], double[]> startOf = e => new[] { e[1], e[2] };
Func<double[], double[]> endOf = e => new[] { e[e.Length - 2], e[e.Length - 1] };
Func<double[], double[]> middleOf = e =>
{
    var c = e[0] == 1 ? circleOf(e) : null;
    if (c != null) return new[] { c[0] + c[2] * Math.Cos(c[3] + c[4] / 2), c[1] + c[2] * Math.Sin(c[3] + c[4] / 2) };
    return e[0] == 1 ? new[] { e[3], e[4] } : new[] { (e[1] + e[3]) / 2, (e[2] + e[4]) / 2 };
};
Func<double[], double[], double> gap = (p, q) => apart(p[0], p[1], q[0], q[1]);
// The same edge drawn the same way round. Closer than Revit's own join, so an
// edge left alone still meets the one drawn beside it.
Func<double[], double[], bool> sameEdge = (one, two) => one[0] == two[0] && one[0] < 2 && gap(startOf(one), startOf(two)) < 0.05
    && gap(endOf(one), endOf(two)) < 0.05 && gap(middleOf(one), middleOf(two)) < 0.05;
Func<double[], double[], bool> sameDirection = (one, two) =>
    Math.Abs((one[3] - one[1]) * (two[4] - two[2]) - (one[4] - one[2]) * (two[3] - two[1]))
        < 1e-4 * gap(startOf(one), endOf(one)) * gap(startOf(two), endOf(two));
// Revit does not promise that a loop's curves all run one way round: which of
// them run against it.
Func<List<double[]>, bool[]> againstOf = loop =>
{
    var against = new bool[loop.Count];
    if (loop.Count < 2) return against;
    Func<double[], double[], double> toEdge = (p, e) => Math.Min(gap(p, startOf(e)), gap(p, endOf(e)));
    against[0] = toEdge(startOf(loop[0]), loop[1]) < toEdge(endOf(loop[0]), loop[1]) - 0.001;
    var last = against[0] ? startOf(loop[0]) : endOf(loop[0]);
    for (var i = 1; i < loop.Count; i++)
    {
        against[i] = gap(last, endOf(loop[i])) < gap(last, startOf(loop[i])) - 0.001;
        last = against[i] ? startOf(loop[i]) : endOf(loop[i]);
    }
    return against;
};
// For every new edge the old one that becomes it: i + 1, or -(i + 1) when the new
// loop runs the other way round, or 0 for none. Every starting corner and both ways
// round are tried and the order is kept, never the nearest edge alone. What counts,
// first to last: an edge a dimension measures to (held) keeps its line and its
// direction; an edge that did not change is left alone; as many lines as can be are
// kept; the least movement. Only a straight edge becomes another straight edge, and
// not one that something is fixed to (stuck). `score` takes the rank and the movement.
Func<List<double[]>, List<double[]>, bool[], bool[], double[], int[]> matchEdges = (old, now, held, stuck, score) =>
{
    var n = old.Count;
    var m = now.Count;
    var best = new int[m];
    score[0] = -1;
    foreach (var back in new[] { false, true })
    {
        var run = back ? Enumerable.Reverse(now).Select(turnedRound).ToList() : now;
        var rank = new int[n, m];
        var move = new double[n, m];
        for (var i = 0; i < n; i++)
            for (var j = 0; j < m; j++)
            {
                if (sameEdge(old[i], run[j])) { rank[i, j] = 1001 + (held[i] ? 1000000 : 0); continue; }
                if (old[i][0] != 0 || run[j][0] != 0 || stuck[i]) continue;
                rank[i, j] = 1 + (held[i] && sameDirection(old[i], run[j]) ? 1000000 : 0);
                move[i, j] = gap(startOf(old[i]), startOf(run[j])) + gap(endOf(old[i]), endOf(run[j]));
            }
        // An outline of some hundreds of edges: only the start that leaves most alone.
        var starts = Enumerable.Range(0, m);
        if ((double)n * m * m > 3e7)
            starts = starts.OrderByDescending(r => Enumerable.Range(0, n).Count(i => rank[i, (i + r) % m] > 1000)).Take(1).ToList();
        foreach (var r in starts)
        {
            var ranks = new int[n + 1, m + 1];
            var moves = new double[n + 1, m + 1];
            for (var i = 1; i <= n; i++)
                for (var j = 1; j <= m; j++)
                {
                    var a = ranks[i - 1, j];
                    var b = moves[i - 1, j];
                    if (ranks[i, j - 1] > a || (ranks[i, j - 1] == a && moves[i, j - 1] < b)) { a = ranks[i, j - 1]; b = moves[i, j - 1]; }
                    var q = (j - 1 + r) % m;
                    var c = ranks[i - 1, j - 1] + rank[i - 1, q];
                    var d = moves[i - 1, j - 1] + move[i - 1, q];
                    if (rank[i - 1, q] > 0 && (c > a || (c == a && d < b))) { a = c; b = d; }
                    ranks[i, j] = a;
                    moves[i, j] = b;
                }
            if (ranks[n, m] < score[0] || (ranks[n, m] == score[0] && moves[n, m] >= score[1] - 0.001)) continue;
            score[0] = ranks[n, m];
            score[1] = moves[n, m];
            best = new int[m];
            for (int i = n, j = m; i > 0 && j > 0;)
            {
                if (ranks[i, j] == ranks[i - 1, j] && moves[i, j] == moves[i - 1, j]) { i--; continue; }
                if (ranks[i, j] == ranks[i, j - 1] && moves[i, j] == moves[i, j - 1]) { j--; continue; }
                var q = (j - 1 + r) % m;
                best[back ? m - 1 - q : q] = back ? -i : i;
                i--;
                j--;
            }
        }
    }
    return best;
};
// ---- RUN ALONE: end

Func<double, string> metres = squareFeet => Math.Round(squareFeet * SquareMetresPerSquareFoot, 2).ToString("0.##", invariant);
Func<XYZ, double[]> flat = p => new[] { p.X * MillimetresPerFoot, p.Y * MillimetresPerFoot };
var within = 1.0 / MillimetresPerFoot;

// The same curve, whichever way round it is drawn.
Func<Curve, Curve, bool> sameCurve = (one, two) =>
{
    if (one.IsBound != two.IsBound) return false;
    if (!one.IsBound)
    {
        var a = one as Arc;
        var b = two as Arc;
        return a != null && b != null && a.Center.DistanceTo(b.Center) < within && Math.Abs(a.Radius - b.Radius) < within;
    }
    var straight = one.GetEndPoint(0).DistanceTo(two.GetEndPoint(0)) < within && one.GetEndPoint(1).DistanceTo(two.GetEndPoint(1)) < within;
    var turned = one.GetEndPoint(0).DistanceTo(two.GetEndPoint(1)) < within && one.GetEndPoint(1).DistanceTo(two.GetEndPoint(0)) < within;
    return (straight || turned) && one.Evaluate(0.5, true).DistanceTo(two.Evaluate(0.5, true)) < within;
};
Func<CurveArray, List<Curve>> curvesOf = loop => { var all = new List<Curve>(); foreach (Curve c in loop) all.Add(c); return all; };
Func<List<Curve>, List<double[]>> drawnCorners = loop =>
{
    // Revit does not promise that a loop's curves all run the same way round.
    var at = new List<double[]>();
    for (var i = 0; i < loop.Count; i++)
    {
        var points = loop[i].Tessellate().ToList();
        if (loop.Count > 1)
        {
            var next = loop[(i + 1) % loop.Count];
            var last = points[points.Count - 1];
            if (Math.Min(last.DistanceTo(next.GetEndPoint(0)), last.DistanceTo(next.GetEndPoint(1))) > within) points.Reverse();
        }
        at.AddRange(points.Take(points.Count - 1).Select(flat));
    }
    return at;
};
Action<Transaction> discipline = t =>
{
    var options = t.GetFailureHandlingOptions();
    options.SetFailuresPreprocessor(editScopeFailures);
    options.SetClearAfterRollback(true);
    t.SetFailureHandlingOptions(options);
};
Func<string> revitSaid = () =>
{
    var text = editScopeFailures == null ? null : editScopeFailures.ToString();
    return text != null && text.StartsWith("Revit would not let it through", StringComparison.Ordinal) ? " - " + text : "";
};

// ---------------------------------------------------------------------------
// THE REQUEST, AND THE ONE ELEMENT.
// ---------------------------------------------------------------------------
var outer = new List<double[]>();
var inner = new List<List<double[]>>();
var holesSaid = notSaid(holes) ? "keep" : holes.Trim();
var keepHoles = string.Equals(holesSaid, "keep", StringComparison.OrdinalIgnoreCase);
if ((outline ?? "").Contains("|"))
    outlineWhy = "`outline` is one loop, the outer edge. Holes go in `holes`, with | between them";
else outer = loopOf(outline) ?? outer;
if (outlineWhy == "" && !keepHoles && !string.Equals(holesSaid, "none", StringComparison.OrdinalIgnoreCase))
    foreach (var text in holesSaid.Split('|').Where(t => t.Trim().Length > 0))
    {
        var loop = loopOf(text);
        if (loop == null) break;
        inner.Add(loop);
    }
if (outlineWhy == "") outlineWhy = sizeWhy(cornersOf(outer), inner.Select(cornersOf).ToList());
if (outlineWhy == "") outlineWhy = setWhy(cornersOf(outer), inner.Select(cornersOf).ToList());
refused = outlineWhy;

Element host = null;
if (refused == "")
{
    if (!notSaid(elementId))
    {
        var id = elementId.Trim();
        // As TEXT, against each element's own id (D-05).
        foreach (var candidate in new FilteredElementCollector(doc).WhereElementIsNotElementType())
            if (candidate.Id.ToString() == id) { host = candidate; break; }
        if (host == null) refused = "No element with the id \"" + id + "\" is in this model. One inside a link is changed in its own model";
    }
    else
    {
        var given = (elements ?? new List<Element>()).Where(e => e != null).ToList();
        if (given.Count == 1) host = given[0];
        else
            refused = given.Count == 0 ? "No floor or ceiling was given. Select one, or type its id (elementId)"
                : given.Count + " elements were given. An outline belongs to one floor or ceiling, so give one";
    }
}

var floor = host as Floor;
var ceiling = host as Ceiling;
var label = host == null ? "" : (floor != null ? "Floor " : ceiling != null ? "Ceiling " : "Element ") + host.Id + " \"" + host.Name + "\"";
Sketch sketch = null;
if (refused == "")
{
    if (floor == null && ceiling == null)
        refused = label + " is " + (host.Category == null ? "not a floor or a ceiling" : "in " + host.Category.Name + ", not a floor or a ceiling")
            + ". A roof, a wall's profile or a stair's landing has a sketch of its own kind; use Edit Boundary or Edit Profile in Revit";
    // THE GROUP IS ASKED FIRST: Revit reads what is in a group as pinned too (Revit
    // 2024), and unpinning it would not have helped.
    else if (host.GroupId != ElementId.InvalidElementId) refused = label + " is in a group. Change it in Edit Group";
    else if (host.Pinned) refused = label + " is pinned. Unpin it and ask again";
    else if (host.DesignOption != null && host.DesignOption.Id != DesignOption.GetActiveDesignOptionId(doc))
        refused = label + " is in the design option \"" + host.DesignOption.Name + "\", which is not the one being edited";
    else if (doc.IsWorkshared)
    {
        string owner;
        if (WorksharingUtils.GetCheckoutStatus(doc, host.Id, out owner) == CheckoutStatus.OwnedByOtherUser)
            refused = label + " is held by " + (string.IsNullOrEmpty(owner) ? "another user" : owner) + " in this shared model";
    }
}
if (refused == "")
{
    sketch = doc.GetElement(floor != null ? floor.SketchId : ceiling.SketchId) as Sketch;
    if (sketch == null) refused = label + " has no sketch to edit";
    else if (Math.Abs(sketch.SketchPlane.GetPlane().Normal.Z) < 0.99999) refused = label + "'s sketch does not lie flat, so an outline in plan does not fit it";
    else
    {
        // A slope arrow, a sloping edge and shape points all show here, whichever made them.
        // Not HostObjectUtils: it throws for a host without a layered structure, which a
        // basic ceiling may be. A face that is neither level nor upright is a slope.
        var faces = 0;
        var slopes = false;
        var shape = host.get_Geometry(new Options());
        if (shape != null)
            foreach (var solid in shape.OfType<Solid>())
                foreach (Face face in solid.Faces)
                {
                    faces++;
                    var plane = face as PlanarFace;
                    var round = face as CylindricalFace;
                    if (plane != null) slopes |= Math.Abs(plane.FaceNormal.Z) > 0.00001 && Math.Abs(plane.FaceNormal.Z) < 0.99999;
                    // An upright curved edge runs straight up; anything else curved is no flat slab.
                    else if (round != null) slopes |= Math.Abs(round.Axis.Normalize().Z) < 0.99999;
                    else slopes |= !(face is RuledFace && ((RuledFace)face).IsExtruded);
                }
        if (faces == 0) refused = label + "'s shape could not be read, so whether it is flat is not known. Edit its boundary in Revit";
        else if (slopes)
            refused = label + " slopes or has shape points, and its slope hangs on the lines that would be replaced. Edit its boundary in Revit";
    }
}

// ---------------------------------------------------------------------------
// ITS OWN SKETCH: WHICH LINES GO, WHICH STAY, AND WHAT HANGS ON THE ELEMENT.
// ---------------------------------------------------------------------------
var wanted = new List<Curve>();
// Every edge of the outline and the holes it has, each the way its loop runs; the
// sketch line it is; what it becomes, or null when it goes; and whether it is the
// very same edge, which is not touched.
var oldEdges = new List<double[]>();
var lines = new List<CurveElement>();
var becomes = new List<double[]>();
var untouched = new List<bool>();
var going = new List<ElementId>();
var drawnNew = new List<double[]>();
var measured = new Dictionary<ElementId, List<int[]>>();
var unread = new List<ElementId>();
var expected = new List<Curve>();
var oldLines = new List<Curve>();
var hanging = new Dictionary<ElementId, XYZ>();
var dependants = new Dictionary<ElementId, string>();
var notes = new HashSet<ElementId>();
var keptHoles = 0;
Func<Element, string> nameOf = e => (e.Category == null ? "element" : e.Category.Name) + " \"" + e.Name + "\" (id " + e.Id + ")";
var z = refused == "" ? sketch.SketchPlane.GetPlane().Origin.Z : 0;
Func<double, double, XYZ> at = (x, y) => new XYZ(x / MillimetresPerFoot, y / MillimetresPerFoot, z);
// Arc.Create takes the point it passes through LAST.
Func<double[], Curve> drawnAs = e => e[0] == 0 ? (Curve)Line.CreateBound(at(e[1], e[2]), at(e[3], e[4]))
                                               : Arc.Create(at(e[1], e[2]), at(e[5], e[6]), at(e[3], e[4]));
Func<Curve, double[]> edgeOf = c =>
{
    if (!c.IsBound) { var middle = c is Arc ? flat(((Arc)c).Center) : new[] { 0.0, 0.0 }; return new[] { 3, middle[0], middle[1], middle[0], middle[1] }; }
    var a = flat(c.GetEndPoint(0));
    var b = flat(c.GetEndPoint(1));
    if (!(c is Arc)) return new[] { c is Line ? 0 : 2, a[0], a[1], b[0], b[1] };
    var through = flat(c.Evaluate(0.5, true));
    return new[] { 1, a[0], a[1], through[0], through[1], b[0], b[1] };
};
if (refused == "")
{
    wanted.AddRange(new[] { outer }.Concat(inner).SelectMany(l => l).Select(drawnAs));
    expected.AddRange(wanted);

    var loops = new List<List<Curve>>();
    foreach (CurveArray loop in sketch.Profile) loops.Add(curvesOf(loop));
    oldLines.AddRange(loops.SelectMany(l => l));
    loops = loops.OrderByDescending(l => areaOf(drawnCorners(l))).ToList();
    var oldOuter = loops.Count == 0 ? new List<double[]>() : drawnCorners(loops[0]);
    if (loops.Count == 0) refused = label + "'s sketch holds no closed outline";
    else if (loops.Skip(1).Any(l => !isInside(drawnCorners(l)[0], oldOuter)))
        refused = label + " is drawn as more than one separate area. Edit its boundary in Revit";

    var newOuter = cornersOf(outer);
    var newInner = inner.Select(cornersOf).ToList();
    if (refused == "" && keepHoles)
    {
        foreach (var hole in loops.Skip(1)) { newInner.Add(drawnCorners(hole)); expected.AddRange(hole); keptHoles++; }
        var why = keptHoles == 0 ? "" : setWhy(newOuter, newInner);
        if (why != "") refused = "With the " + keptHoles + " hole(s) it has now: " + why.Substring(0, 1).ToLowerInvariant() + why.Substring(1)
            + ". Give the holes too (holes), or holes none to fill them";
    }

    if (refused == "")
    {
        var replaced = keepHoles ? loops[0] : loops.SelectMany(l => l).ToList();
        var own = sketch.GetAllElements().Select(id => doc.GetElement(id)).OfType<CurveElement>().ToList();
        foreach (var loop in loops)
        {
            var raw = loop.Select(edgeOf).ToList();
            var against = againstOf(raw);
            for (var i = 0; i < raw.Count; i++)
            {
                var drawn = own.FirstOrDefault(c => sameCurve(c.GeometryCurve, loop[i]) && !lines.Contains(c));
                if (drawn == null && refused == "" && (!keepHoles || ReferenceEquals(loop, loops[0])))
                    refused = "One line of " + label + "'s outline could not be found in its sketch, so it was not touched";
                lines.Add(drawn);
                oldEdges.Add(against[i] ? turnedRound(raw[i]) : raw[i]);
                becomes.Add(keepHoles && !ReferenceEquals(loop, loops[0]) ? oldEdges[oldEdges.Count - 1] : null);
                untouched.Add(becomes[becomes.Count - 1] != null);
            }
        }
        if (refused == "" && replaced.Count == wanted.Count && wanted.All(w => replaced.Any(r => sameCurve(r, w))))
        {
            report = label + " already has this outline. Nothing to change";
            findings.Add(report);
        }
    }

    if (refused == "" && report == "")
    {
        var outside = new List<string>();
        Func<XYZ, bool> dropped = p => isInside(flat(p), oldOuter) && (!isInside(flat(p), newOuter) || newInner.Any(h => isInside(flat(p), h)));
        foreach (FamilyInstance instance in new FilteredElementCollector(doc).OfClass(typeof(FamilyInstance)))
        {
            if (instance.Host == null || instance.Host.Id != host.Id) continue;
            var point = instance.Location as LocationPoint;
            hanging[instance.Id] = point == null ? null : point.Point;
            if (point != null && dropped(point.Point)) outside.Add(nameOf(instance));
        }
        foreach (Opening opening in new FilteredElementCollector(doc).OfClass(typeof(Opening)))
        {
            if (opening.Host == null || opening.Host.Id != host.Id) continue;
            hanging[opening.Id] = null;
            var points = opening.IsRectBoundary ? opening.BoundaryRect.ToList() : curvesOf(opening.BoundaryCurves).SelectMany(c => c.Tessellate()).ToList();
            if (points.Any(dropped)) outside.Add(nameOf(opening));
        }
        if (outside.Count > 0)
            refused = "The new outline leaves " + outside.Count + " element(s) that hang on " + label + " outside it: "
                + string.Join("; ", outside.Take(4)) + (outside.Count > 4 ? " and " + (outside.Count - 4) + " more" : "") + ". Move them first";

        // Everything else that goes when it goes: slab edges, dimensions, tags.
        // VERSION 3 (row 5b-2576): not Revit's own Automatic Sketch Dimensions, which it
        // makes and removes with the sketch. By id, or by its English name (D-228).
        var automatic = new ElementId(BuiltInCategory.OST_WeakDims);
        foreach (var id in host.GetDependentElements(null))
        {
            var one = doc.GetElement(id);
            if (one == null || id == host.Id || one.Category == null || one is Sketch || one is SketchPlane || one is CurveElement) continue;
            if (one.Category.Id == automatic || one.Category.Name == "Automatic Sketch Dimensions") continue;
            // Notes on the drawing, and dimensions inside the sketch itself.
            if (one is Dimension || one.OwnerViewId != ElementId.InvalidElementId) notes.Add(id);
            else if (one.Category.CategoryType == CategoryType.Model) dependants[id] = nameOf(one);
        }

        // VERSION 4 (row 5b-2576): WHAT MEASURES TO WHICH EDGE. Version 3 deleted every
        // old line; a dimension on one of them then made Revit ask in a box nobody can
        // answer, and the whole job was put back (Revit 2024). GetDependentElements gives
        // what goes when the floor goes, which is not promised to be what measures to it,
        // so every dimension is asked for its own references.
        Func<double[], int[]> edgeAt = p =>
        {
            var found = -1;
            var nearestYet = 1.0;
            for (var i = 0; i < oldEdges.Count; i++)
            {
                var e = oldEdges[i];
                var circle = e[0] == 1 ? circleOf(e) : null;
                var off = circle != null ? Math.Abs(apart(circle[0], circle[1], p[0], p[1]) - circle[2]) : nearest(startOf(e), endOf(e), p, p);
                if (off < nearestYet) { nearestYet = off; found = i; }
            }
            return found < 0 ? new int[0] : new[] { found };
        };
        Func<double[], int[]> cornerAt = p => Enumerable.Range(0, oldEdges.Count)
            .Where(i => gap(startOf(oldEdges[i]), p) < 1 || gap(endOf(oldEdges[i]), p) < 1).ToArray();
        // The edge a reference measures to; two for a corner; none for something else -
        // a level face, an opening's edge, another element. Null when it could not be read.
        Func<Reference, int[]> measuresTo = reference =>
        {
            var line = lines.FindIndex(l => l != null && l.Id == reference.ElementId);
            if (line >= 0) return new[] { line };
            if (reference.ElementId != host.Id) return new int[0];
            var part = host.GetGeometryObjectFromReference(reference);
            var point = part as Point;
            if (point != null) return cornerAt(flat(point.Coord));
            var edge = part as Edge;
            if (edge != null)
            {
                var curve = edge.AsCurve();
                if (curve is Line && gap(flat(curve.GetEndPoint(0)), flat(curve.GetEndPoint(1))) < 1) return cornerAt(flat(curve.GetEndPoint(0)));
                return edgeAt(flat(curve.Evaluate(0.5, true)));
            }
            var face = part as Face;
            if (face == null) return null;
            if (face is PlanarFace && Math.Abs(((PlanarFace)face).FaceNormal.Z) > 0.99999) return new int[0];
            var box = face.GetBoundingBox();
            return edgeAt(flat(face.Evaluate((box.Min + box.Max) * 0.5)));
        };
        var constraints = new ElementId(BuiltInCategory.OST_Constraints);
        var held = new bool[oldEdges.Count];
        var stuck = new bool[oldEdges.Count];
        foreach (Dimension dimension in new FilteredElementCollector(doc).OfClass(typeof(Dimension)))
        {
            if (dimension.Category != null && (dimension.Category.Id == automatic || dimension.Category.Name == "Automatic Sketch Dimensions")) continue;
            var ends = new List<int[]>();
            var wholly = true;
            var onHost = notes.Contains(dimension.Id);
            try
            {
                foreach (Reference reference in dimension.References)
                {
                    onHost |= reference.ElementId == host.Id;
                    var end = measuresTo(reference);
                    wholly &= end != null;
                    ends.Add(end ?? new int[0]);
                }
            }
            catch (Exception) { wholly = false; }
            var constraint = dimension.Category != null && dimension.Category.Id == constraints;
            foreach (var i in ends.SelectMany(e => e)) { if (constraint) stuck[i] = true; else held[i] = true; }
            if (constraint) continue;
            if (ends.Any(e => e.Length > 0)) { measured[dimension.Id] = ends; notes.Add(dimension.Id); }
            if (!wholly && onHost) unread.Add(dimension.Id);
        }

        // WHICH OLD EDGE BECOMES WHICH NEW ONE, loop by loop: the outline, then each new
        // hole with the old hole that suits it best.
        var newLoops = new[] { outer }.Concat(inner).ToList();
        var left = new List<int>();
        for (var i = 1; i < (keepHoles ? 1 : loops.Count); i++) left.Add(i);
        var toDo = Enumerable.Range(1, newLoops.Count - 1).ToList();
        Func<int, int, double[], int[]> matchLoops = (o, w, score) =>
        {
            var from = loops.Take(o).Sum(l => l.Count);
            return matchEdges(oldEdges.GetRange(from, loops[o].Count), newLoops[w], held.Skip(from).Take(loops[o].Count).ToArray(),
                stuck.Skip(from).Take(loops[o].Count).ToArray(), score);
        };
        Action<int, int> takeLoop = (o, w) =>
        {
            var from = o < 0 ? 0 : loops.Take(o).Sum(l => l.Count);
            var match = o < 0 ? new int[newLoops[w].Count] : matchLoops(o, w, new double[2]);
            var now = newLoops[w].Select(e => (double[])e.Clone()).ToList();
            Func<int, int> old = k => from + Math.Abs(match[k]) - 1;
            Func<int, bool> asWas = k => match[k] != 0 && sameEdge(oldEdges[old(k)], match[k] > 0 ? now[k] : turnedRound(now[k]));
            var same = Enumerable.Range(0, now.Count).Select(asWas).ToList();
            // What is drawn beside an edge that stays starts on that edge's own end.
            for (var k = 0; k < now.Count; k++) if (same[k]) now[k] = match[k] > 0 ? oldEdges[old(k)] : turnedRound(oldEdges[old(k)]);
            for (var k = 0; k < now.Count; k++)
            {
                if (same[k]) continue;
                var before = (k + now.Count - 1) % now.Count;
                var next = (k + 1) % now.Count;
                if (same[before]) { now[k][1] = endOf(now[before])[0]; now[k][2] = endOf(now[before])[1]; }
                if (same[next]) { now[k][now[k].Length - 2] = now[next][1]; now[k][now[k].Length - 1] = now[next][2]; }
            }
            for (var k = 0; k < now.Count; k++)
            {
                if (match[k] == 0) { drawnNew.Add(now[k]); continue; }
                becomes[old(k)] = match[k] > 0 ? now[k] : turnedRound(now[k]);
                untouched[old(k)] = same[k];
            }
        };
        takeLoop(0, 0);
        while (toDo.Count > 0)
        {
            var o = -1;
            var w = toDo[0];
            var bestScore = new[] { -1.0, 0.0 };
            foreach (var one in left)
                foreach (var other in toDo)
                {
                    var score = new double[2];
                    matchLoops(one, other, score);
                    if (score[0] > bestScore[0] || (score[0] == bestScore[0] && score[1] < bestScore[1])) { bestScore = score; o = one; w = other; }
                }
            takeLoop(o, w);
            left.Remove(o);
            toDo.Remove(w);
        }
        for (var i = 0; i < oldEdges.Count; i++) if (becomes[i] == null) going.Add(lines[i].Id);

        // A DIMENSION THAT WOULD NOT SURVIVE IT IS SAID NOW, never met as Revit's box.
        var breaks = new List<ElementId>();
        var locked = new List<ElementId>();
        // How far an edge moves sideways; a corner has no one answer.
        Func<int[], double> aside = e =>
        {
            if (e.Length != 1) return 0;
            var was = oldEdges[e[0]];
            var now = becomes[e[0]];
            if (was[0] != 0) return 0;
            var run = gap(startOf(was), endOf(was));
            var x = (was[3] - was[1]) / run;
            var y = (was[4] - was[2]) / run;
            // Opposite edges run opposite ways round the loop, and are measured one way.
            var sign = x > 0.0001 || (Math.Abs(x) <= 0.0001 && y > 0) ? 1 : -1;
            return sign * (x * (now[2] - was[2]) - y * (now[1] - was[1]));
        };
        Func<int[], double> cornerOpens = e =>
        {
            // The two edges of a corner still have to meet, each with the end it met with.
            var p = gap(endOf(oldEdges[e[0]]), startOf(oldEdges[e[1]])) < 1 || gap(endOf(oldEdges[e[0]]), endOf(oldEdges[e[1]])) < 1
                ? endOf(becomes[e[0]]) : startOf(becomes[e[0]]);
            return Math.Min(gap(p, startOf(becomes[e[1]])), gap(p, endOf(becomes[e[1]])));
        };
        foreach (var pair in measured)
        {
            var dimension = (Dimension)doc.GetElement(pair.Key);
            var isAngle = false;
            var isLocked = false;
            try { isAngle = dimension.DimensionShape == DimensionShape.Angular; } catch (Exception) { }
            try { isLocked = dimension.IsLocked; } catch (Exception) { }
            if (pair.Value.Any(e => e.Any(i => becomes[i] == null))
                || (!isAngle && pair.Value.Any(e => e.Length == 1 && !untouched[e[0]] && !sameDirection(oldEdges[e[0]], becomes[e[0]])))
                || pair.Value.Any(e => e.Length == 2 && cornerOpens(e) > 0.1)) breaks.Add(pair.Key);
            else if (isLocked && pair.Value.Select(aside).Max() - pair.Value.Select(aside).Min() > 0.1) locked.Add(pair.Key);
        }
        Func<List<ElementId>, string> ids = all => string.Join(", ", all.Take(20)) + (all.Count > 20 ? " and " + (all.Count - 20) + " more" : "");
        if (refused == "" && breaks.Count > 0)
            refused = label + ": " + breaks.Count + " dimension(s) measure to an edge or a corner this outline takes away, turns or draws anew: id " + ids(breaks)
                + ". Revit asks about that in a box no one can answer here, and puts everything back. Delete them first and dimension it again after, or "
                + "give an outline with the same number of edges, where those edges keep their direction";
        else if (refused == "" && locked.Count > 0)
            refused = label + ": " + locked.Count + " LOCKED dimension(s) hold edges this outline moves apart: id " + ids(locked) + ". Unlock them first";
        else if (refused == "" && unread.Count > 0
            && Enumerable.Range(0, oldEdges.Count).Any(i => becomes[i] == null || (!untouched[i] && !sameDirection(oldEdges[i], becomes[i]))))
            refused = label + ": what " + unread.Count + " dimension(s) on it measure to could not be read, and this outline takes away or turns "
                + "some of its edges: id " + ids(unread) + ". Open the view they are in and ask again, or delete them first";
    }
}

// ---------------------------------------------------------------------------
// THE CHANGE.
// ---------------------------------------------------------------------------
if (refused == "" && report == "")
{
    var heightId = floor != null ? BuiltInParameter.FLOOR_HEIGHTABOVELEVEL_PARAM : BuiltInParameter.CEILING_HEIGHTABOVELEVEL_PARAM;
    Func<Element, BuiltInParameter, double> valueOf = (e, id) => { var p = e.get_Parameter(id); return p == null ? 0 : p.AsDouble(); };
    // WHICH WAY A STRUCTURAL FLOOR SPANS hangs on the sketch it is losing lines of.
    // Degrees, or null: Revit throws for a floor that is not structural.
    Func<Element, double?> spanOf = e =>
    {
        var slab = e as Floor;
        if (slab == null) return null;
        try { return slab.SpanDirectionAngle * 180 / Math.PI; }
        catch (Exception) { return null; }
    };
    var spanBefore = spanOf(host);
    var areaBefore = valueOf(host, BuiltInParameter.HOST_AREA_COMPUTED);
    var heightBefore = valueOf(host, heightId);
    var typeBefore = host.GetTypeId();
    var levelBefore = host.LevelId;
    var sketchId = sketch.Id;
    var hostId = host.Id;

    var redrawn = new HashSet<int>();
    var moveSaid = "";
    Func<int, CurveElement> lineOf = i => (CurveElement)doc.GetElement(lines[i].Id);
    string failed = null;
    using (var scope = new SketchEditScope(doc, "Heron: change the outline"))
    {
        if (!scope.IsPermitted)
            failed = "Revit will not open a sketch at this moment - another edit mode is active, or a transaction is open around this fragment (D-112)";
        else if (!scope.IsSketchEditingSupported(sketchId))
            failed = "Revit does not let an add-in edit this one's sketch. Use Edit Boundary";
        else
        {
            try
            {
                scope.Start(sketchId);
                using (var draw = new Transaction(doc, "Heron: draw the new outline"))
                {
                    draw.Start();
                    discipline(draw);
                    try
                    {
                        var editing = (Sketch)doc.GetElement(sketchId);
                        if (going.Count > 0) doc.Delete(going);
                        // An edge that has a new place keeps its own line, MOVED there: a
                        // dimension on it stays (Revit 2024). Out at an angle first, then in:
                        // Revit says nothing and does nothing when a line is given a new curve
                        // along the way it already runs. Each keeps its own direction.
                        Action<int> put = i =>
                        {
                            var own = lineOf(i);
                            var e = gap(startOf(edgeOf(own.GeometryCurve)), startOf(oldEdges[i])) > gap(endOf(edgeOf(own.GeometryCurve)), startOf(oldEdges[i]))
                                ? turnedRound(becomes[i]) : becomes[i];
                            var run = gap(startOf(e), endOf(e));
                            own.SetGeometryCurve(Line.CreateBound(at(e[1] - (e[4] - e[2]) / run * 150, e[2] + (e[3] - e[1]) / run * 150), at(e[3], e[4])), true);
                            own.SetGeometryCurve(drawnAs(e), true);
                        };
                        Func<int, bool> stands = i =>
                        {
                            var now = edgeOf(lineOf(i).GeometryCurve);
                            return sameEdge(now, becomes[i]) || sameEdge(turnedRound(now), becomes[i]);
                        };
                        var kept = Enumerable.Range(0, oldEdges.Count).Where(i => becomes[i] != null && lines[i] != null && oldEdges[i][0] < 2).ToList();
                        foreach (var i in kept.Where(i => !untouched[i]))
                            try { put(i); } catch (Exception notMoved) { moveSaid = notMoved.Message; }
                        // Moving one line can pull on the next one: what is off is put again once.
                        foreach (var i in kept.Where(i => oldEdges[i][0] == 0 && !stands(i)).ToList())
                            try { put(i); } catch (Exception notMoved) { moveSaid = notMoved.Message; }
                        foreach (var i in kept.Where(i => !stands(i)).ToList())
                        {
                            // Still off: drawn new, as every edge was before - unless a dimension holds it.
                            if (measured.Any(pair => pair.Value.Any(e => e.Contains(i))))
                                throw new InvalidOperationException("an edge a dimension measures to would not move to its new place"
                                    + (moveSaid == "" ? "" : " (" + moveSaid + ")") + ". Delete the dimension first");
                            doc.Delete(lines[i].Id);
                            drawnNew.Add(becomes[i]);
                            redrawn.Add(i);
                        }
                        foreach (var e in drawnNew) doc.Create.NewModelCurve(drawnAs(e), editing.SketchPlane);
                    }
                    catch (Exception notDrawn)
                    {
                        failed = "Revit refused the new outline - " + notDrawn.Message;
                    }
                    if (failed != null) draw.RollBack();
                    else if (draw.Commit() != TransactionStatus.Committed) failed = "Revit would not keep the new outline" + revitSaid();
                }
                if (failed == null) scope.Commit(editScopeFailures);
            }
            catch (Exception notEdited)
            {
                if (failed == null) failed = "Revit would not finish the sketch - " + notEdited.Message + revitSaid();
            }
            if (scope.IsActive) scope.Cancel();
        }
    }

    if (failed != null) refused = label + ": " + failed;
    else
    {
        // ---- READ BACK. Wrong here is thrown, and the whole call is put back. ----
        var wrong = new List<string>();
        var stillOld = false;
        var after = doc.GetElement(hostId);
        var afterSketch = after == null ? null
            : doc.GetElement(after is Floor ? ((Floor)after).SketchId : ((Ceiling)after).SketchId) as Sketch;
        if (after == null) wrong.Add("the element itself is gone");
        else if (afterSketch == null) wrong.Add("its sketch could not be read again");
        else
        {
            var held = new List<Curve>();
            foreach (CurveArray loop in afterSketch.Profile) held.AddRange(curvesOf(loop));
            var missing = expected.Count(e => !held.Any(h => sameCurve(h, e)));
            // SketchEditScope.Commit hands nothing back: a sketch Revit rolled back
            // without an exception shows only here, as the outline it always had.
            stillOld = missing > 0 && held.Count == oldLines.Count && oldLines.All(o => held.Any(h => sameCurve(h, o)));
            if (!stillOld && (missing > 0 || held.Count != expected.Count))
                wrong.Add(string.Format("its outline reads {0} line(s), {1} of the {2} asked for not among them" + revitSaid(),
                    held.Count, missing, expected.Count));
            if (after.GetTypeId() != typeBefore) wrong.Add("its type changed");
            if (after.LevelId != levelBefore || Math.Abs(valueOf(after, heightId) - heightBefore) > within) wrong.Add("its level or height changed");
            foreach (var pair in hanging)
            {
                var one = doc.GetElement(pair.Key);
                var instance = one as FamilyInstance;
                var place = instance == null ? null : instance.Location as LocationPoint;
                if (one == null) wrong.Add("the element with id " + pair.Key + " that hung on it is gone");
                else if (instance != null && (instance.Host == null || instance.Host.Id != hostId)) wrong.Add(nameOf(one) + " no longer hangs on it");
                else if (pair.Value != null && place != null && place.Point.DistanceTo(pair.Value) > within) wrong.Add(nameOf(one) + " moved");
            }
            foreach (var pair in dependants)
                if (!hanging.ContainsKey(pair.Key) && doc.GetElement(pair.Key) == null) wrong.Add(pair.Value + ", which belonged to it, is gone");
        }
        if (wrong.Count > 0)
            throw new InvalidOperationException(label + " did not come out as asked: " + string.Join("; ", wrong.Take(4))
                + (wrong.Count > 4 ? "; and " + (wrong.Count - 4) + " more" : "") + " - so NOTHING from this call was kept");

        if (stillOld) refused = label + " still has the outline it had - Revit closed the sketch without keeping the new one" + revitSaid();
        else
        {
            changed = 1;
            changedElement = hostId;
            var lost = notes.Where(id => doc.GetElement(id) == null).ToList();
            var unplaced = hanging.Count(pair => pair.Value == null);
            report = string.Format("{0}: its outline now has {1} edge(s){2}, read back. Area {3} m2 before and {4} m2 now. Same id, type, "
                + "level and height; {5} element(s) that hang on it still do{6}", label, outer.Count,
                keptHoles + inner.Count == 0 ? " and no hole" : " and " + (keptHoles > 0 ? keptHoles + " hole(s) as they were" : inner.Count + " new hole(s)"), metres(areaBefore), metres(valueOf(after, BuiltInParameter.HOST_AREA_COMPUTED)), hanging.Count,
                unplaced == 0 ? "" : ", and the place of " + unplaced + " of them has no point to read, so whether those moved was not checked");
            findings.Add(report);
            if (lost.Count > 0)
                findings.Add(lost.Count + " dimension(s), constraint(s) or tag(s) on its old lines went with them: id " + string.Join(", ", lost.Take(20)));
            var spanNow = spanOf(after);
            if (spanBefore.HasValue && !spanNow.HasValue)
                findings.Add("ITS SPAN DIRECTION could not be read again. It was " + spanBefore.Value.ToString("0.0", invariant) + " degrees - check it");
            // 360 degrees round is the same way.
            else if (spanBefore.HasValue && Math.Abs(Math.IEEERemainder(spanNow.Value - spanBefore.Value, 360)) > 0.1)
                findings.Add("ITS SPAN DIRECTION CHANGED, from " + spanBefore.Value.ToString("0.0", invariant) + " to "
                    + spanNow.Value.ToString("0.0", invariant) + " degrees. Set it again if the slab has to span as before");
            // Said of the edges it is true of, and of no other.
            var leftAlone = Enumerable.Range(0, oldEdges.Count).Count(i => untouched[i] && !redrawn.Contains(i));
            var movedNow = Enumerable.Range(0, oldEdges.Count).Count(i => becomes[i] != null && !untouched[i] && !redrawn.Contains(i));
            findings.Add(string.Format("Of its edges, holes and all: {0} not touched, {1} moved and still the same line(s), {2} drawn new, and {3} old line(s) taken out",
                leftAlone, movedNow, drawnNew.Count, going.Count + redrawn.Count));
            if (drawnNew.Count > 0)
                findings.Add("The " + drawnNew.Count + " edge(s) drawn new are plain lines. Where an old edge there followed a wall (Pick Walls) the new one does not: "
                    + "move that wall and the edge stays");
            if (movedNow > 0)
                findings.Add("Whether a MOVED edge that followed a wall (Pick Walls) still follows it was not read. Check it if this one was drawn that way");
            var stillThere = measured.Keys.Where(id => !lost.Contains(id)).ToList();
            if (stillThere.Count > 0)
                findings.Add(stillThere.Count + " dimension(s) that measure to its edges are still there: id " + string.Join(", ", stillThere.Take(20)));
            var unsure = unread.Where(id => !lost.Contains(id)).ToList();
            if (unsure.Count > 0)
                findings.Add("What " + unsure.Count + " dimension(s) on it measure to could not be read - check them: id " + string.Join(", ", unsure.Take(20)));
        }
    }
}
if (refused != "")
{
    refused += ". Nothing was changed";
    findings.Add(refused);
}
