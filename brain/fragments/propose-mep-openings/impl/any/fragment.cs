// NOT STANDALONE. Assumes `doc`, `elements`, `hosts`, `allowanceMm` and
// `includeLinks` are in scope; leaves `proposals`, `hostIds`, `runIds`,
// `unmeasured`, `openedAlready`, `findings`, `linksSearched` and `linkedMatches`
// behind.
//
// VERSION 7 (2026-12-28, row 5b-2970): THE HOLE IS SIZED FOR THE SLANT THE RUN
// CROSSES ON. Version 6 gave every crossing the size of a square one: a duct
// 350 x 200 at 19.8 degrees to a 200 wall was proposed 450 x 300 with 50 each
// side, and it needs 1689 x 300. The size is now the shadow of the run's own
// section on the host's face, carried through the thickness (THE HOLE A RUN
// NEEDS, below), for a slant in plan, a fall, a climb, a riser that leans, a
// sloped roof or slab, a run turned about its own line, and a flex run. A square
// crossing keeps version 6's numbers. The allowance is still added last, on the
// face. NOT WORKED OUT, and said on the line: a curved wall, a run in by one
// face and out by one that does not face it, and a run with both ends inside the
// host - each keeps the size of a square crossing. Under 10 degrees to the face
// a hole would be a slot: no size is given, and `unmeasured` says why.
//
// VERSION 6 (2026-12-09, row 5b-2179, issue #1828): A PROPOSED HOLE SIZE IS
// ROUNDED UP TO THE WHOLE MILLIMETRE (upMm), where version 5 rounded to the
// nearest. A 2-inch conduit (60.3 mm) with 25 each side needs 110.3, was
// printed 110, and a sleeve cut at 110 read UNDERSIZED by 0.3 in
// CHECK_SLEEVE_SIZE. Rounding up, it is printed 111. Centres and the
// through-thickness are positions, not sizes to cut, and stay rounded.
//
// VERSION 5 (2026-12-04, row 5b-2171, issue #1790): A CONDUIT'S HOLE IS SIZED
// FROM ITS OUTSIDE DIAMETER TOO, read by the conduit's own built-in
// (RBS_CONDUIT_OUTER_DIAM_PARAM) after a pipe's. A conduit's `Diameter` is
// its trade size, and CHECK_SLEEVE_SIZE starts a conduit from its outside
// diameter, so a hole proposed here could read UNDERSIZED there. A duct has
// neither built-in and keeps `Diameter`.
//
// VERSION 4 (2026-12-03, row 5b-2055, issue #1452): A PIPE'S HOLE IS SIZED
// FROM ITS OUTSIDE DIAMETER, the size CHECK_SLEEVE_SIZE reads first - one rule
// for the two cards. Version 3 took `MEPCurve.Diameter` alone; where that is the
// pipe's nominal size, a DN100 steel pipe was sized at 100 mm here and at its
// outside diameter there, and the hole proposed with the same gap read
// UNDERSIZED by the difference. The pipe's own Outside Diameter is read by its
// built-in parameter, never by name, so a shared parameter of that name or a
// Revit in another language cannot change it. Where a run has none - a duct, and
// until version 5 a conduit - or it reads nothing, `Diameter` is used as before,
// and each proposal says which it was.
//
// VERSION 3 (2026-11-26, row 5b-1879 item 2, issue #1088, D-208): THE HOLE IS
// SIZED ROUND THE INSULATION WHEN THE RUN CARRIES SOME, AND ONLY THEN. Each pipe
// and duct is first asked whether it carries insulation - Revit's own list of
// the wraps on it, the way CHECK_SLEEVE_SIZE asks - and when it does, twice the
// thickest wrap is added to each side of the size before the allowance; when it
// does not, nothing is added and the proposal says "(no insulation)". Version 2
// had no insulation term at all, so a hole proposed for a lagged pipe read
// UNDERSIZED when CHECK_SLEEVE_SIZE ran with the same gap. Lining is not
// counted - it is inside the duct. Tray and conduit carry no insulation, and
// asking throws for them: that throw IS the answer "none".
//
// NO TRANSACTION, and it needs none. IT CREATES NOTHING - cutting holes in
// somebody's structure is not a side effect of looking for them.
//
// IT MEASURES THE REAL INTERSECTION, NOT A BOUNDING BOX. A duct crossing a wall
// at an angle needs a bigger hole than its own width, and a bounding-box answer
// is right only for a perpendicular crossing.
//
// THE WALLS AND SLABS ARE USUALLY IN A LINK, AND THEY ARE READ ONLY WHEN ASKED
// FOR - D-59. With `includeLinks` set, each service's centre line is carried
// into each placement of every loaded link and intersected with that link's
// walls, floors, roofs, ceilings and structural members - the same real
// intersection, never a box - and every crossing is proposed as TEXT in
// `linkedMatches`: the linked host's type, its id IN THE LINK and its Fire
// Rating, the hole size, the depth through it and its centre in THIS model's
// coordinates. `proposals`, `hostIds` and `runIds` stay this model's own:
// `hostIds` feeds the step that cuts, and the chain revives ids against the
// HOST document, so a linked id carried there binds an unrelated element
// silently (FRAGMENT-ISSUES row 75). A hole in a linked wall is cut in THAT
// model, by whoever owns it. With links read, an empty `hosts` is not a
// refusal - the hosts are expected to be in the links. Only a linked element
// near the service's own box is opened, so a large link is not read solid by
// solid. NESTED LINKS ARE NOT READ, AND THE ANSWER COUNTS THEM. Only model
// elements are read from a link, never its views or sheets.

var proposals = new List<string>();
var hostIds = new List<ElementId>();
var runIds = new List<ElementId>();
var unmeasured = new List<string>();
// Version 7: runs through a hole that is there already - nothing is proposed there.
var openedAlready = new List<string>();
var findings = new List<string>();

var mmPerFoot = 304.8;

// VERSION 3: the thickest insulation wrap on this run, in feet - 0 when it
// carries none. Asked BEFORE anything is added (the owner's words, D-208).
// GetInsulationIds throws for an element that cannot carry insulation, and the
// catch is what reads that as none - CHECK_SLEEVE_SIZE's rule.
var insulatedRuns = new HashSet<ElementId>();
Func<Element, double> insulationOf = run =>
{
    var thickest = 0.0;
    try
    {
        var wraps = InsulationLiningBase.GetInsulationIds(doc, run.Id);
        if (wraps != null)
        {
            foreach (var wrapId in wraps)
            {
                var wrap = doc.GetElement(wrapId) as InsulationLiningBase;
                if (wrap != null && wrap.Thickness > thickest) thickest = wrap.Thickness;
            }
        }
    }
    catch { }
    if (thickest > 0) insulatedRuns.Add(run.Id);
    return thickest;
};
// VERSION 4: a round run's size, in feet - its Outside Diameter where it has
// one, else `Diameter`; 0 when neither reads. `outside` says which.
// Diameter THROWS for a rectangular run, and that throw means "not round".
// VERSION 5 (row 5b-2171): a CONDUIT's outside diameter too, by its own
// built-in, after a pipe's - a conduit's `Diameter` is its trade size, and
// CHECK_SLEEVE_SIZE starts a conduit from its outside diameter.
Func<MEPCurve, KeyValuePair<double, bool>> roundSizeOf = c =>
{
    var d = 0.0;
    try { d = c.Diameter; } catch { return new KeyValuePair<double, bool>(0, false); }
    if (d <= 0) return new KeyValuePair<double, bool>(0, false);
    foreach (var outer in new[] { BuiltInParameter.RBS_PIPE_OUTER_DIAMETER,
                                  BuiltInParameter.RBS_CONDUIT_OUTER_DIAM_PARAM })
    {
        try
        {
            var od = c.get_Parameter(outer);
            if (od != null && od.HasValue && od.StorageType == StorageType.Double && od.AsDouble() > 0)
                return new KeyValuePair<double, bool>(od.AsDouble(), true);
        }
        catch { }
    }
    return new KeyValuePair<double, bool>(d, false);
};
// VERSION 6 (row 5b-2179, issue #1828): a proposed hole size is rounded UP
// to the whole millimetre, never to the nearest - a hole is cut at the size
// printed, and a 110.3 printed as 110 is a hole CHECK_SLEEVE_SIZE then calls
// UNDERSIZED. The size is first trimmed to a thousandth of a millimetre, so
// the feet-to-millimetre float (400 coming back as 400.00000000000006) does
// not push an exact size up by one.
Func<double, double> upMm = mm => Math.Ceiling(Math.Round(mm, 3));
Func<bool, bool, string> roundWords = (round, outside) => !round ? ""
    : outside ? " (round service at its outside diameter, squared off)" : " (round service, squared off)";
Func<double, string> insulationWords = feet => feet > 0
    ? string.Format(" + {0:0} mm insulation", feet * 304.8) : " (no insulation)";

// ---- THE HOLE A RUN NEEDS: begin. THE SAME TEXT in PROPOSE_MEP_OPENINGS and
// AUDIT_MEP_OPENINGS, held so and run by tests/test_openings_on_a_slant.py. It
// names no Revit type: a point or a direction is three numbers.
//
// The hole is the shadow the run's own section throws on the host's face, along
// the run, from the face it goes in by to the one it comes out of. A duct 350
// wide at 19.8 degrees to a 200 wall needs 350/sin(19.8) + 200/tan(19.8) = 1589
// along the wall, not 350.
Func<double[], double[], double> dot3 = (p, q) => p[0] * q[0] + p[1] * q[1] + p[2] * q[2];
Func<double[], double, double[], double, double[]> mix3 = (p, byP, q, byQ) =>
    new[] { p[0] * byP + q[0] * byQ, p[1] * byP + q[1] * byQ, p[2] * byP + q[2] * byQ };
Func<double[], double[], double[]> cross3 = (p, q) =>
    new[] { p[1] * q[2] - p[2] * q[1], p[2] * q[0] - p[0] * q[2], p[0] * q[1] - p[1] * q[0] };
Func<double[], double[]> unit3 = p =>
{
    var length = Math.Sqrt(dot3(p, p));
    return length < 1e-9 ? null : new[] { p[0] / length, p[1] / length, p[2] / length };
};
// A line carried along the run `d` onto the face whose normal is `n`.
Func<double[], double[], double[], double[]> shadowOf = (x, d, n) => mix3(x, 1.0, d, -dot3(x, n) / dot3(d, n));
// The section's own two lines, its width and its height, square to the run. With
// no width line known: level, as Revit draws a duct nobody has turned.
Func<double[], double[], double[][]> sectionLines = (d, widthLine) =>
{
    var across = widthLine == null ? null : unit3(mix3(widthLine, 1.0, d, -dot3(widthLine, d)));
    if (across == null) across = unit3(cross3(new[] { 0.0, 0.0, 1.0 }, d));
    if (across == null) across = new[] { 1.0, 0.0, 0.0 };
    return new[] { across, cross3(d, across) };
};
// The hole's own two sides on the face. In a wall: level along it, and up it. In
// a slab or a roof: along `lead`, and square to that.
Func<double[], double[], double[], double[][]> holeLines = (n, up, lead) =>
{
    var first = Math.Abs(dot3(n, up)) < 0.70711 ? unit3(cross3(up, n)) : unit3(mix3(lead, 1.0, n, -dot3(lead, n)));
    if (first == null) first = unit3(mix3(new[] { 1.0, 0.0, 0.0 }, 1.0, n, -n[0]));
    return new[] { first, cross3(n, first) };
};
// How far the shadow lies along `m`, a line on the face: the lowest and the
// highest, over every place of the run given. A round run throws an ellipse.
Func<double[], double[], IList<double[]>, IList<double[]>, double[], double, double, bool, double[]> shadowSpan =
    (m, n, places, ways, widthLine, wide, high, isRound) =>
{
    var span = new[] { double.MaxValue, double.MinValue };
    for (var at = 0; at < places.Count; at++)
    {
        var d = ways[at];
        var pull = mix3(m, 1.0, n, -dot3(d, m) / dot3(d, n));
        var lines = sectionLines(d, widthLine);
        var reach = isRound ? wide / 2.0 * Math.Sqrt(dot3(pull, pull))
            : wide / 2.0 * Math.Abs(dot3(lines[0], pull)) + high / 2.0 * Math.Abs(dot3(lines[1], pull));
        var middle = dot3(places[at], m);
        span[0] = Math.Min(span[0], middle - reach);
        span[1] = Math.Max(span[1], middle + reach);
    }
    return span;
};
// ---- THE HOLE A RUN NEEDS: end

// VERSION 7: WHERE A RUN GOES IN AND COMES OUT, and the hole it needs there.
Func<XYZ, double[]> numbersOf = p => new[] { p.X, p.Y, p.Z };
Func<Element, string> hostWordOf = h => h is Wall ? "wall" : h is Floor ? "slab"
    : h is RoofBase ? "roof" : h is Ceiling ? "ceiling" : "host";
Func<MEPCurve, string> runWordOf = c =>
{
    if (c.Category == null) return "run";
    foreach (var pair in new[] {
        new KeyValuePair<BuiltInCategory, string>(BuiltInCategory.OST_DuctCurves, "duct"),
        new KeyValuePair<BuiltInCategory, string>(BuiltInCategory.OST_FlexDuctCurves, "duct"),
        new KeyValuePair<BuiltInCategory, string>(BuiltInCategory.OST_PipeCurves, "pipe"),
        new KeyValuePair<BuiltInCategory, string>(BuiltInCategory.OST_FlexPipeCurves, "pipe"),
        new KeyValuePair<BuiltInCategory, string>(BuiltInCategory.OST_CableTray, "tray"),
        new KeyValuePair<BuiltInCategory, string>(BuiltInCategory.OST_Conduit, "conduit") })
        if (c.Category.Id == new ElementId(pair.Key)) return pair.Value;
    return "run";
};
// Which way the run's WIDTH lies: its end connector's own X. Null when it cannot
// be read, and then the section is taken level, as Revit draws one nobody turned.
Func<MEPCurve, XYZ> widthLineOf = c =>
{
    try
    {
        foreach (Connector end in c.ConnectorManager.Connectors)
            if (end.ConnectorType == ConnectorType.End) return end.CoordinateSystem.BasisX;
    }
    catch { }
    return null;
};
var intersectOptions = new SolidCurveIntersectionOptions();
// Each stretch of the run inside this solid: where it goes in, where it comes
// out, its direction at each, and its length. Null when Revit could not say.
// A FLEX RUN'S CURVE Revit may refuse to cut a solid with: then its own short
// straight pieces are taken, and pieces that meet are one stretch.
Func<Solid, Curve, List<Tuple<XYZ, XYZ, XYZ, XYZ, double>>> stretchesOf = (solid, line) =>
{
    Func<Curve, List<Tuple<XYZ, XYZ, XYZ, XYZ, double>>> cut = one =>
    {
        var got = new List<Tuple<XYZ, XYZ, XYZ, XYZ, double>>();
        SolidCurveIntersection crossing = null;
        try { crossing = solid.IntersectWithCurve(one, intersectOptions); }
        catch { return null; }
        if (crossing == null) return got;
        for (var i = 0; i < crossing.SegmentCount; i++)
        {
            Curve segment = null;
            try { segment = crossing.GetCurveSegment(i); } catch { continue; }
            if (segment == null) continue;
            var from = segment.GetEndPoint(0);
            var to = segment.GetEndPoint(1);
            var goesIn = to - from;
            var comesOut = goesIn;
            if (!(segment is Line))
            {
                try
                {
                    goesIn = segment.ComputeDerivatives(0, true).BasisX;
                    comesOut = segment.ComputeDerivatives(1, true).BasisX;
                }
                catch { goesIn = to - from; comesOut = goesIn; }
            }
            got.Add(Tuple.Create(from, to, goesIn.Normalize(), comesOut.Normalize(), segment.Length));
        }
        return got;
    };
    var whole = cut(line);
    if (whole != null || line is Line) return whole;
    var joined = new List<Tuple<XYZ, XYZ, XYZ, XYZ, double>>();
    var points = line.Tessellate();
    for (var i = 0; i + 1 < points.Count; i++)
    {
        Line piece = null;
        try { piece = Line.CreateBound(points[i], points[i + 1]); } catch { continue; }
        var parts = cut(piece);
        if (parts == null) return null;
        foreach (var part in parts)
        {
            var last = joined.Count == 0 ? null : joined[joined.Count - 1];
            if (last != null && last.Item2.DistanceTo(part.Item1) < 0.01)
                joined[joined.Count - 1] = Tuple.Create(last.Item1, part.Item2, last.Item3, part.Item4,
                    last.Item5 + part.Item5);
            else joined.Add(part);
        }
    }
    return joined;
};
// The face of the solid this point is on: its normal there, and whether it is
// flat. On an edge, the one the run crosses most squarely. Null when on none.
Func<Solid, XYZ, XYZ, KeyValuePair<XYZ, bool>> faceAt = (solid, point, way) =>
{
    XYZ best = null;
    var flat = false;
    foreach (Face face in solid.Faces)
    {
        try
        {
            var on = face.Project(point);
            if (on == null || on.Distance > 0.004) continue;
            var normal = face.ComputeNormal(on.UVPoint);
            if (best != null && Math.Abs(best.DotProduct(way)) >= Math.Abs(normal.DotProduct(way))) continue;
            best = normal;
            flat = face is PlanarFace;
        }
        catch { }
    }
    return new KeyValuePair<XYZ, bool>(best, flat);
};
// The hole for one stretch, before the allowance: its two sizes in feet, its
// middle in THIS model, what to say beside it, and why there is no size (null
// when there is one). `toHere` carries a linked host's coordinates into this model.
Func<Element, Solid, Tuple<XYZ, XYZ, XYZ, XYZ, double>, MEPCurve, double, double, bool, Transform,
    Tuple<double, double, XYZ, string, string>> holeFor = (host, solid, stretch, c, wide, high, isRound, toHere) =>
{
    var degrees = 180.0 / Math.PI;
    var middle = (stretch.Item1 + stretch.Item2) * 0.5;
    var hostWord = hostWordOf(host);
    var runWord = runWordOf(c);
    Func<string, Tuple<double, double, XYZ, string, string>> asSquare = words =>
        Tuple.Create(wide, high, toHere.OfPoint(middle), words, (string)null);
    const string only = ", SIZED FOR A SQUARE CROSSING ONLY: ";

    var chord = (stretch.Item2 - stretch.Item1).Normalize();
    var goesIn = faceAt(solid, stretch.Item1, stretch.Item3);
    var comesOut = faceAt(solid, stretch.Item2, stretch.Item4);
    if (goesIn.Key == null && comesOut.Key == null)
        return asSquare(only + "this piece starts and ends inside the " + hostWord + ", so no slant is worked out");
    // A run that ends inside the host has one face, and the hole goes as far as it does.
    var one = goesIn.Key ?? comesOut.Key;
    var other = comesOut.Key ?? goesIn.Key;
    var flat = (goesIn.Key == null || goesIn.Value) && (comesOut.Key == null || comesOut.Value);
    var ways = new List<XYZ> { stretch.Item3, stretch.Item4, chord };
    var squareness = Math.Min(ways.Min(w => Math.Abs(w.DotProduct(one))), ways.Min(w => Math.Abs(w.DotProduct(other))));
    var toFace = Math.Asin(Math.Min(1.0, squareness)) * degrees;
    if (!flat)
        return toFace > 89.0 ? asSquare("") : asSquare(only + "the " + hostWord + " is curved there and the "
            + runWord + " crosses it at " + Math.Round(toFace) + " degrees - work this hole out by hand");
    if (Math.Abs(one.DotProduct(other)) < 0.98)
        return asSquare(only + "the " + runWord + " goes in by one face of the " + hostWord
            + " and comes out by one that does not face it");
    if (toFace < 10.0)
        return Tuple.Create(0.0, 0.0, (XYZ)null, "", "the " + runWord + " is only " + Math.Round(toFace, 1)
            + " degrees off the face of the " + hostWord + ", almost along it - a hole for it would be a long slot, "
            + "so no size is given. Move the run, or settle that crossing by hand");

    var n = numbersOf(Math.Abs(one.DotProduct(chord)) <= Math.Abs(other.DotProduct(chord)) ? one : other);
    var d = numbersOf(chord);
    var up = numbersOf(toHere.Inverse.OfVector(XYZ.BasisZ));
    var readWidth = widthLineOf(c);
    var widthLine = isRound || readWidth == null ? null : numbersOf(toHere.Inverse.OfVector(readWidth));
    // Which way the hole lies in a slab: along the run's width, or along the lean of a round one.
    var lean = mix3(d, 1.0, n, -dot3(d, n));
    var lead = !isRound ? shadowOf(sectionLines(d, widthLine)[0], d, n)
        : Math.Sqrt(dot3(lean, lean)) > 0.002 ? lean : numbersOf(toHere.Inverse.OfVector(XYZ.BasisX));
    var sides = holeLines(n, up, lead);

    // Under 0.02 degrees it is a square crossing drawn by hand, and gives a square
    // crossing's numbers: a tenth of a millimetre would be rounded up to one.
    const double hair = 0.00035;
    var depth = Math.Abs(dot3(numbersOf(stretch.Item2 - stretch.Item1), n));
    var slopes = sides.Select(side => dot3(d, side) / dot3(d, n)).Select(s => Math.Abs(s) < hair ? 0.0 : s).ToArray();
    var places = new List<double[]>();
    var directions = new List<double[]>();
    if (stretch.Item3.IsAlmostEqualTo(stretch.Item4))
    {
        d = mix3(n, 1.0, mix3(sides[0], slopes[0], sides[1], slopes[1]), 1.0);
        places.Add(mix3(d, -depth / 2.0, d, 0.0));
        places.Add(mix3(d, depth / 2.0, d, 0.0));
        d = unit3(d);
        directions.Add(d);
        directions.Add(d);
        if (widthLine != null)
        {
            // Level within a hair is level: the line square to the run and to that side.
            var drawn = sectionLines(d, widthLine)[0];
            if (Math.Abs(dot3(drawn, sides[1])) < hair) widthLine = cross3(sides[1], d);
            else if (Math.Abs(dot3(drawn, sides[0])) < hair) widthLine = cross3(sides[0], d);
        }
    }
    else
    {
        places.Add(numbersOf(stretch.Item1 - middle));
        places.Add(numbersOf(stretch.Item2 - middle));
        directions.Add(numbersOf(stretch.Item3));
        directions.Add(numbersOf(stretch.Item4));
    }
    var first = shadowSpan(sides[0], n, places, directions, widthLine, wide, high, isRound);
    var second = shadowSpan(sides[1], n, places, directions, widthLine, wide, high, isRound);
    var offset = mix3(sides[0], (first[0] + first[1]) / 2.0, sides[1], (second[0] + second[1]) / 2.0);
    var centre = toHere.OfPoint(middle + new XYZ(offset[0], offset[1], offset[2]));

    var said = "";
    var inWall = Math.Abs(dot3(n, up)) < 0.70711;
    if (toFace < 89.0)
    {
        var longer = Math.Abs(slopes[0]) > 0.0175;
        var taller = Math.Abs(slopes[1]) > 0.0175;
        said += ", crosses at " + Math.Round(toFace) + " degrees to the " + hostWord + ", so the hole is "
            + (!inWall ? "bigger than the " + runWord
                : longer && taller ? "longer and taller than the " + runWord
                : taller ? "taller than the " + runWord + " is high" : "longer than the " + runWord + " is wide");
    }
    if (!isRound && inWall)
    {
        var turned = Math.Asin(Math.Min(1.0, Math.Abs(dot3(sectionLines(d, widthLine)[0], sides[1])))) * degrees;
        if (turned > 1.0) said += ", the " + runWord + " is turned " + Math.Round(turned) + " degrees about its own line";
    }
    if (!inWall && Math.Abs((first[1] - first[0]) - (second[1] - second[0])) * mmPerFoot > 0.5)
    {
        var along = toHere.OfVector(new XYZ(sides[0][0], sides[0][1], sides[0][2]));
        var bearing = ((Math.Atan2(along.Y, along.X) * degrees % 180.0) + 180.0) % 180.0;
        said += ", its first side " + (bearing < 1.0 || bearing > 179.0 ? "along the model's X"
            : Math.Abs(bearing - 90.0) < 1.0 ? "along the model's Y"
            : Math.Round(bearing) + " degrees from the model's X");
    }
    return Tuple.Create(first[1] - first[0], second[1] - second[0], centre, said, (string)null);
};

// VERSION 7: WHICH HOSTS A RUN MEETS AT ALL, seen on Revit 2024, 2026-12-28. With
// all the walls of a model given, walls hundreds of metres off were listed as "could
// not work out where they cross". A host is ruled out by its box first.
Func<Curve, IList<XYZ>> pointsOf = line => line is Line
    ? (IList<XYZ>)new List<XYZ> { line.GetEndPoint(0), line.GetEndPoint(1) } : line.Tessellate();
// Does the piece from here to there go through this box, grown by so many feet?
Func<XYZ, XYZ, BoundingBoxXYZ, double, bool> meetsBox = (from, to, box, grown) =>
{
    double low = 0.0, high = 1.0;
    var start = numbersOf(from);
    var go = numbersOf(to - from);
    var least = numbersOf(box.Min);
    var most = numbersOf(box.Max);
    for (var i = 0; i < 3; i++)
    {
        var near = least[i] - grown - start[i];
        var far = most[i] + grown - start[i];
        if (Math.Abs(go[i]) < 1e-9) { if (near > 0 || far < 0) return false; continue; }
        low = Math.Max(low, Math.Min(near / go[i], far / go[i]));
        high = Math.Min(high, Math.Max(near / go[i], far / go[i]));
    }
    return low <= high;
};
Func<IList<XYZ>, BoundingBoxXYZ, double, bool> lineMeets = (points, box, grown) =>
    Enumerable.Range(1, points.Count - 1).Any(i => meetsBox(points[i - 1], points[i], box, grown));

// VERSION 7: A RUN THROUGH A HOLE THAT IS THERE ALREADY meets no material, and the
// answer was "0 opening(s) proposed" and not a word. Both big faces of the host must
// be crossed (on a curved one, the opening's box from end to end), then the opening
// is named, else the hole drawn in the host's own outline is said. Null when neither.
var insertsKnown = new Dictionary<string, List<Element>>();
Func<Document, Element, string, List<Element>> insertsOf = (model, host, key) =>
{
    List<Element> got;
    if (insertsKnown.TryGetValue(key, out got)) return got;
    var ids = new HashSet<ElementId>();
    try
    {
        foreach (Opening one in new FilteredElementCollector(model).OfClass(typeof(Opening)))
            if (one.Host == null || one.Host.Id == host.Id) ids.Add(one.Id);
    }
    catch { }
    try { if (host is HostObject) ids.UnionWith(((HostObject)host).FindInserts(true, false, true, true)); } catch { }
    try { ids.UnionWith(InstanceVoidCutUtils.GetCuttingVoidInstances(host)); } catch { }
    got = ids.Select(model.GetElement).Where(e => e != null).ToList();
    insertsKnown[key] = got;
    return got;
};
Func<Document, Element, string, IList<Solid>, IList<XYZ>, string> openAlready = (model, host, key, solids, points) =>
{
    try
    {
        var faces = solids.SelectMany(s => s.Faces.Cast<Face>()).OrderByDescending(f => f.Area).ToList();
        if (faces.Count == 0) return null;
        var one = faces[0] as PlanarFace;
        var other = one == null ? null : faces.OfType<PlanarFace>()
            .FirstOrDefault(f => f.FaceNormal.DotProduct(one.FaceNormal) < -0.9999);
        if (one != null && other == null) return null;
        Func<PlanarFace, XYZ> crossed = face =>
        {
            for (var i = 1; i < points.Count; i++)
            {
                var before = (points[i - 1] - face.Origin).DotProduct(face.FaceNormal);
                var after = (points[i] - face.Origin).DotProduct(face.FaceNormal);
                if (before * after < 0) return points[i - 1] + (points[i] - points[i - 1]) * (before / (before - after));
            }
            return null;
        };
        var from = one == null ? points[0] : crossed(one);
        var to = one == null ? points[points.Count - 1] : crossed(other);
        if (from == null || to == null) return null;
        var middle = (from + to) * 0.5;
        Element opening = null;
        var nearest = double.MaxValue;
        foreach (var insert in insertsOf(model, host, key))
        {
            var box = insert.get_BoundingBox(null);
            if (box == null || !(one == null ? lineMeets(points, box, 0.0) : meetsBox(from, to, box, 0.01))) continue;
            // On a curved host: right through the opening, not ending in it.
            if (one == null && (meetsBox(from, from, box, 0.0) || meetsBox(to, to, box, 0.0))) continue;
            var away = one == null ? 0.0 : ((box.Min + box.Max) * 0.5).DistanceTo(middle);
            if (away >= nearest) continue;
            nearest = away;
            opening = insert;
        }
        if (opening != null)
        {
            var kind = opening.Category == null ? null : opening.Category.Id;
            var word = kind == new ElementId(BuiltInCategory.OST_Doors) ? "door "
                : kind == new ElementId(BuiltInCategory.OST_Windows) ? "window "
                : opening is Wall ? "the wall set in it, " : "opening ";
            return word + opening.Id;
        }
        if (one == null) return null;
        // Inside an inner loop of the face: in a hole, not on the material.
        var side = unit3(cross3(numbersOf(one.FaceNormal), Math.Abs(one.FaceNormal.Z) > 0.9 ? new[] { 1.0, 0.0, 0.0 } : new[] { 0.0, 0.0, 1.0 }));
        var up = cross3(numbersOf(one.FaceNormal), side);
        double x = dot3(numbersOf(from), side), y = dot3(numbersOf(from), up);
        var inside = 0;
        foreach (EdgeArray loop in one.EdgeLoops)
        {
            var hits = 0;
            foreach (Edge edge in loop)
            {
                var along = edge.Tessellate();
                for (var i = 1; i < along.Count; i++)
                {
                    double x1 = dot3(numbersOf(along[i - 1]), side), y1 = dot3(numbersOf(along[i - 1]), up);
                    double x2 = dot3(numbersOf(along[i]), side), y2 = dot3(numbersOf(along[i]), up);
                    if ((y1 > y) != (y2 > y) && x < x1 + (y - y1) / (y2 - y1) * (x2 - x1)) hits++;
                }
            }
            if (hits % 2 == 1) inside++;
        }
        return inside > 0 && inside % 2 == 0 ? "" : null;
    }
    catch { return null; }
};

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
    linksSearched = linkDocs.Count;
}


// Fire Rating by the name Revit's own walls, floors and doors carry it under,
// on the element first and then its type. Read as the palette shows it. A
// family that calls it something else reads "not set" - said, never guessed.
// TWO PARAMETERS BY THAT NAME where the lookup lands - a shared or project
// "Fire Rating" bound beside the built-in one - read "NOT READ" with the
// count, never either value: asked by name, Revit returns "the first one
// encountered", which its own reference says "is determined at random"
// (D-54 s3, FRAGMENT-ISSUES 5b-203). The guard check-sleeve-size carries.
Func<Element, string> fireRatingOf = element =>
{
    Element type = null;
    try { type = element.Document.GetElement(element.GetTypeId()); } catch (Exception) { }
    foreach (var source in new[] { element, type })
    {
        if (source == null) continue;
        // Two by this name where the lookup lands: said, never read (5b-203).
        var sharing = 0;
        try { sharing = source.GetParameters("Fire Rating").Count; } catch (Exception) { }
        if (sharing > 1) return "NOT READ - " + sharing + " parameters share that name";
        Parameter parameter = null;
        try { parameter = source.LookupParameter("Fire Rating"); } catch (Exception) { }
        if (parameter == null || !parameter.HasValue) continue;
        string text = null;
        try
        {
            text = parameter.StorageType == StorageType.String
                ? parameter.AsString() : parameter.AsValueString();
        }
        catch (Exception) { }
        if (!string.IsNullOrEmpty(text)) return text;
    }
    return "not set";
};

// A linked element as text: the category, 'Family: Type', its id IN THE LINK
// (never this model's), and its Fire Rating.
Func<Document, Element, string> describeLinked = (linked, element) =>
{
    var typeName = "";
    try
    {
        var type = linked.GetElement(element.GetTypeId()) as ElementType;
        if (type != null)
            typeName = string.IsNullOrEmpty(type.FamilyName)
                ? type.Name : type.FamilyName + ": " + type.Name;
    }
    catch (Exception) { }
    return string.Format("{0} '{1}' (id {2} in the link), Fire Rating {3}",
        element.Category == null ? "element" : element.Category.Name,
        typeName, element.Id, fireRatingOf(element));
};

var linkBlocked = "";
var hostCount = hosts == null ? 0 : hosts.Count;

if (allowanceMm < 0)
{
    findings.Add("A negative allowance makes no sense, so NOTHING WAS PROPOSED.");
    if (linkDocs.Count > 0) linkBlocked = "Links NOT read: nothing was proposed - see findings";
}
else if (elements == null || elements.Count == 0 || (hostCount == 0 && !includeLinks))
{
    findings.Add("Both services and hosts are needed, and at least one list was empty. "
        + "NOTHING WAS PROPOSED.");
    if (linkDocs.Count > 0) linkBlocked = "Links NOT read: nothing was proposed - see findings";
}
else
{
    var options = new Options();
    options.ComputeReferences = false;
    options.DetailLevel = ViewDetailLevel.Fine;

    // HOST GEOMETRY IS EXTRACTED ONCE, NOT ONCE PER RUN. It used to sit inside
    // the loop below, which reads correctly and is unusable: 200 services
    // against 50 walls asked Revit for the same 50 solids 200 times over.
    // Geometry extraction is among the most expensive calls in the API, so that
    // is not a slow fragment, it is one that looks like a hang on a real model.
    // VERSION 7: and only for a host whose box some run goes through.
    var given = (hosts ?? new List<Element>()).Where(h => h != null && h.IsValidObject).ToList();
    var hostBoxes = given.Select(h => { try { return h.get_BoundingBox(null); } catch { return null; } }).ToList();
    var hostSolids = new Dictionary<int, List<Solid>>();
    Func<int, List<Solid>> solidsOf = which =>
    {
        List<Solid> got;
        if (hostSolids.TryGetValue(which, out got)) return got;
        got = new List<Solid>();
        hostSolids[which] = got;
        var host = given[which];

        GeometryElement hostGeometry = null;
        try { hostGeometry = host.get_Geometry(options); } catch { }

        if (hostGeometry == null)
        {
            unmeasured.Add(host.Id + " has no geometry this could read");
            return got;
        }

        foreach (GeometryObject shape in hostGeometry)
        {
            var hostSolid = shape as Solid;
            if (hostSolid != null && hostSolid.Volume > 0) got.Add(hostSolid);
        }
        // A host none of whose solids is read was passed over in silence.
        if (got.Count == 0)
            unmeasured.Add(host.Id + " shows no solid of its own here (a curtain wall, or a placed family nothing "
                + "cuts), so no run was checked against it");
        return got;
    };

    foreach (var run in elements)
    {
        if (run == null || !run.IsValidObject) continue;

        var curve = run as MEPCurve;
        if (curve == null)
        {
            unmeasured.Add(run.Id + " is not a duct, pipe, tray or conduit - it has no centre "
                + "line to intersect");
            continue;
        }

        var location = curve.Location as LocationCurve;
        if (location == null || location.Curve == null)
        {
            unmeasured.Add(curve.Id + " has no centre line");
            continue;
        }

        // Width, Height and Diameter THROW for the wrong profile rather than
        // returning zero, so each is asked for inside its own guard.
        var widthFt = 0.0;
        var heightFt = 0.0;
        var round = false;

        // Versions 4 and 5: a pipe or a conduit by its outside diameter - see roundSizeOf.
        var roundSize = roundSizeOf(curve);
        var outside = roundSize.Value;
        if (roundSize.Key > 0) { widthFt = roundSize.Key; heightFt = roundSize.Key; round = true; }

        if (!round)
        {
            try { widthFt = curve.Width; } catch { }
            try { heightFt = curve.Height; } catch { }
        }

        if (widthFt <= 0 && heightFt <= 0)
        {
            unmeasured.Add(curve.Id + " has no size this could read, so no hole size can be "
                + "proposed for it");
            continue;
        }

        // Version 3: its insulation, only when it carries some.
        var insulationFt = insulationOf(curve);

        var points = pointsOf(location.Curve);
        for (var which = 0; which < given.Count; which++)
        {
            var host = given[which];
            // 30 mm to spare. A host with no box is looked at.
            if (hostBoxes[which] != null && !lineMeets(points, hostBoxes[which], 0.1)) continue;
            var solids = solidsOf(which);

            var metOrUnread = false;
            foreach (var solid in solids)
            {
                var stretches = stretchesOf(solid, location.Curve);
                if (stretches == null)
                {
                    metOrUnread = true;
                    unmeasured.Add("service " + curve.Id + " and host " + host.Id + ": Revit could not work out "
                        + "where they cross");
                    continue;
                }
                if (stretches.Count > 0) metOrUnread = true;

                // A RUN THROUGH TWO WALLS IS TWO OPENINGS, and a run that
                // re-enters the same solid is two as well. Each segment is its
                // own hole because that is how many have to be cut.
                foreach (var stretch in stretches)
                {
                    // Version 7: sized for the slant, with the insulation in it.
                    var hole = holeFor(host, solid, stretch, curve, widthFt + 2.0 * insulationFt,
                        heightFt + 2.0 * insulationFt, round, Transform.Identity);
                    if (hole.Item5 != null)
                    {
                        unmeasured.Add("service " + curve.Id + " through host " + host.Id + ": " + hole.Item5);
                        continue;
                    }

                    var throughMm = stretch.Item5 * mmPerFoot;
                    var midpoint = hole.Item3;
                    var holeWidthMm = hole.Item1 * mmPerFoot + allowanceMm * 2.0;
                    var holeHeightMm = hole.Item2 * mmPerFoot + allowanceMm * 2.0;

                    proposals.Add("host " + host.Id + " - service " + curve.Id
                        + " - opening " + upMm(holeWidthMm) + " x " + upMm(holeHeightMm)
                        + " mm" + roundWords(round, outside)
                        + insulationWords(insulationFt)
                        + hole.Item4
                        + ", passing through " + Math.Round(throughMm) + " mm of host"
                        + ", centred at " + Math.Round(midpoint.X * mmPerFoot) + ", "
                        + Math.Round(midpoint.Y * mmPerFoot) + ", "
                        + Math.Round(midpoint.Z * mmPerFoot) + " mm");

                    hostIds.Add(host.Id);
                    runIds.Add(curve.Id);
                }
            }
            if (metOrUnread || solids.Count == 0) continue;
            var there = openAlready(doc, host, "here:" + host.Id, solids, points);
            if (there == null) continue;
            openedAlready.Add("service " + curve.Id + " goes through " + (there == ""
                ? "a hole in the outline of " + hostWordOf(host) + " " + host.Id + ", which is no opening of its own: "
                    + "nothing is proposed there - measure whether it fits"
                : there + " already in " + hostWordOf(host) + " " + host.Id + ": nothing is proposed there - "
                    + (there.StartsWith("opening") ? "AUDIT_MEP_OPENINGS says whether it fits" : "look at it")));
        }
    }

    // ---- D-59: the same crossings, in each link ------------------------------

    var linkCategories = new List<BuiltInCategory> { BuiltInCategory.OST_Walls,
        BuiltInCategory.OST_Floors, BuiltInCategory.OST_Roofs, BuiltInCategory.OST_Ceilings,
        BuiltInCategory.OST_StructuralFraming, BuiltInCategory.OST_StructuralColumns };

    // One link element's solids, read once however many services cross it.
    var linkSolids = new Dictionary<string, List<Solid>>();

    for (var i = 0; i < linkDocs.Count; i++)
    {
        var linked = linkDocs[i];
        var linkCount = 0;
        var summaryAt = linkedMatches.Count;
        foreach (var placement in linkPlacements[i])
        {
            Transform placed = null;
            try { placed = placement.GetTotalTransform(); } catch (Exception) { }
            if (placed == null) continue;
            var inverse = placed.Inverse;

            foreach (var run in elements)
            {
                var curve = run as MEPCurve;
                if (curve == null || !curve.IsValidObject) continue;
                var location = curve.Location as LocationCurve;
                if (location == null || location.Curve == null) continue;

                // The same size rules as above.
                var widthFt = 0.0;
                var heightFt = 0.0;
                var round = false;
                var roundSize = roundSizeOf(curve);
                var outside = roundSize.Value;
                if (roundSize.Key > 0) { widthFt = roundSize.Key; heightFt = roundSize.Key; round = true; }
                if (!round)
                {
                    try { widthFt = curve.Width; } catch { }
                    try { heightFt = curve.Height; } catch { }
                }
                if (widthFt <= 0 && heightFt <= 0) continue;
                var insulationFt = insulationOf(curve);

                Curve local = null;
                try { local = location.Curve.CreateTransformed(inverse); } catch (Exception) { }
                if (local == null) continue;

                var low = local.GetEndPoint(0);
                var high = local.GetEndPoint(1);
                var outline = new Outline(
                    new XYZ(Math.Min(low.X, high.X), Math.Min(low.Y, high.Y), Math.Min(low.Z, high.Z)),
                    new XYZ(Math.Max(low.X, high.X), Math.Max(low.Y, high.Y), Math.Max(low.Z, high.Z)));

                IList<Element> near = null;
                try
                {
                    near = new FilteredElementCollector(linked)
                        .WhereElementIsNotElementType()
                        .WherePasses(new ElementMulticategoryFilter(linkCategories))
                        .WherePasses(new BoundingBoxIntersectsFilter(outline, 0.01))
                        .ToElements();
                }
                catch (Exception) { near = new List<Element>(); }

                foreach (var host in near)
                {
                    var key = i + ":" + host.Id;
                    List<Solid> solids;
                    if (!linkSolids.TryGetValue(key, out solids))
                    {
                        solids = new List<Solid>();
                        GeometryElement geometry = null;
                        try { geometry = host.get_Geometry(options); } catch { }
                        if (geometry != null)
                            foreach (GeometryObject shape in geometry)
                            {
                                var solid = shape as Solid;
                                if (solid != null && solid.Volume > 0) solids.Add(solid);
                            }
                        linkSolids[key] = solids;
                    }

                    var metOrUnread = false;
                    foreach (var solid in solids)
                    {
                        var stretches = stretchesOf(solid, local);
                        if (stretches == null || stretches.Count > 0) metOrUnread = true;
                        if (stretches == null)
                        {
                            unmeasured.Add("service " + curve.Id + " and " + describeLinked(linked, host) + " of "
                                + linked.Title + ": Revit could not work out where they cross");
                            continue;
                        }

                        foreach (var stretch in stretches)
                        {
                            // Version 7: the same sizing, its centre back in THIS model.
                            var hole = holeFor(host, solid, stretch, curve, widthFt + 2.0 * insulationFt,
                                heightFt + 2.0 * insulationFt, round, placed);
                            if (hole.Item5 != null)
                            {
                                unmeasured.Add("service " + curve.Id + " through " + describeLinked(linked, host)
                                    + " of " + linked.Title + ": " + hole.Item5);
                                continue;
                            }

                            var midpoint = hole.Item3;
                            var holeWidthMm = hole.Item1 * mmPerFoot + allowanceMm * 2.0;
                            var holeHeightMm = hole.Item2 * mmPerFoot + allowanceMm * 2.0;
                            linkCount++;
                            linkedMatches.Add(string.Format("  {0} - {1} - service {2} - opening {3} x {4} "
                                + "mm{5}{10}{11}, through {6} mm, centred at {7}, {8}, {9} mm in this model",
                                linked.Title, describeLinked(linked, host), curve.Id,
                                upMm(holeWidthMm), upMm(holeHeightMm),
                                roundWords(round, outside),
                                Math.Round(stretch.Item5 * mmPerFoot),
                                Math.Round(midpoint.X * mmPerFoot), Math.Round(midpoint.Y * mmPerFoot),
                                Math.Round(midpoint.Z * mmPerFoot), insulationWords(insulationFt), hole.Item4));
                        }
                    }
                    var there = metOrUnread || solids.Count == 0 ? null : openAlready(linked, host, key, solids, pointsOf(local));
                    if (there != null)
                        linkedMatches.Add("  " + linked.Title + " - " + describeLinked(linked, host) + " - service " + curve.Id
                            + " goes through " + (there == "" ? "a hole in its outline" : there + " (its id in the link)")
                            + " already: nothing is proposed there - check there whether it fits");
                }
            }
        }
        linkedTotal += linkCount;
        linkedMatches.Insert(summaryAt, string.Format("{0}: {1} opening(s) proposed through its walls, "
            + "floors, roofs, ceilings and structure", linked.Title, linkCount));
    }

    findings.Add(proposals.Count + " opening(s) proposed across " + elements.Count + " service(s) "
        + "and " + hostCount + " host(s), each sized from the service plus " + allowanceMm
        + " mm all round.");

    if (openedAlready.Count > 0)
        findings.Add(openedAlready.Count + " crossing(s) already have a hole: " + string.Join("; ", openedAlready) + ".");

    // Version 3: which runs had insulation added - said, so a hole with none
    // added is never read as one that was checked for it and forgotten.
    findings.Add(insulatedRuns.Count + " of the services carry insulation in the model, and their "
        + "holes are sized round it (twice the thickest wrap, before the allowance); the rest carry "
        + "none and nothing was added for them. Lining is not counted - it is inside the duct.");

    findings.Add("NOTHING WAS CREATED. This is a proposal to read and argue with. Cutting the "
        + "holes is a separate operation somebody has to approve.");
}

if (unmeasured.Count > 0)
{
    findings.Add(unmeasured.Count + " item(s) could not be measured and are NOT in the proposals: "
        + string.Join("; ", unmeasured.ToArray())
        + ". They are reported apart, because a hole schedule that silently omits what it could not "
        + "read is one that gets built from.");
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
    linkedMatches.Insert(0, string.Format("{0} link(s) read: {1} opening(s) proposed through linked hosts, NOT selected",
        linksSearched, linkedTotal));

if (includeLinks && nestedLinks > 0)
    linkedMatches.Add(string.Format("{0} link placement(s) nested inside those links were NOT "
        + "read", nestedLinks));

if (linksSearched > 0)
    linkedMatches.Add("What a link holds is reported here as text only - nothing from a link "
        + "is carried to the next step, which would look it up in this model");
