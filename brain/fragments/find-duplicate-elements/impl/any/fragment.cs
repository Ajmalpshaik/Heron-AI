// NOT STANDALONE. Assumes `doc`, `elements` and `toleranceMm` are in scope;
// leaves `elements` narrowed to the EXTRAS, plus `findings`, `noPoint` and
// `notCompared`.
//
// READ ONLY. Opens no transaction, needs none, and deletes nothing. The split
// between finding and deleting is deliberate - see the routing table.
//
// MILLIMETRES TO FEET BY ARITHMETIC (D-20).
//
// ONE OF EACH CLUSTER IS KEPT, and the rest are handed on. That is what makes
// the result safe to pass to DELETE_ELEMENTS: acting on every member of a
// cluster removes the real element along with its copy, and the drawing loses a
// diffuser that was supposed to be there. So a cluster of three yields two.
//
// SAME TYPE AND SAME PLACE, BOTH REQUIRED. Two different diffuser types at one
// point is a design clash - a real coordination problem - and putting it in
// this list files it under "things to bulk delete".
//
// AND THE SAME THING (version 2). One type and one middle point are not enough:
// two pipes crossing at their middles share both, and so do a long and a short
// one, two rings of different radius about one centre, and the title blocks of
// two sheets. Version 1 called each of those a duplicate, and a duplicate is
// what somebody deletes next. So the line is compared - both ends, either way
// round, and its shape - with the size, the turn, the flips, the level, host,
// phase, design option, view, line style and system. What differs is said in
// `findings` and left out of `elements`; what Revit will not give is in
// `notCompared` and left out too.
//
// GROUPED ON A ROUNDED CELL, NOT ALL AGAINST ALL. Comparing every element
// with every other is fine for fifty and unusable for five thousand, which is
// the size a whole-floor check actually is. Only what shares a cell of the
// tolerance's size, or the next one, is compared.
//
// AND THE NEIGHBOURING CELLS ARE CHECKED TOO, because rounding alone misses the
// pair this fragment most needs to catch: two elements 1 mm apart that fall
// either side of a cell boundary land in different cells and are reported as
// unique. Twenty-seven cells per element is still one pass.
//
// A CURVE-BASED ELEMENT IS PLACED BY ITS MIDPOINT. Two identical ducts on top
// of each other share a midpoint; two ducts merely meeting end to end do not,
// which is right - they are a run, not a duplicate.
//
// VERSION 2 (2026-12-26, row 5b-2342, issue #2122) - THE MIDDLE OF THE CURVE,
// NOT OF ITS TWO ENDS. Version 1 took the point half-way between the ends: a
// full circle has none, so one stopped the whole check, and the two halves of
// a ring share that point, so they read as duplicates of each other. A full
// circle or ellipse is placed by its centre; a closed curve of another kind
// goes to `noPoint`.

var tolerance = toleranceMm / 304.8;

var findings = new List<string>();
var noPoint = new List<ElementId>();
var notCompared = new List<ElementId>();

// ---- RULE BEGIN - numbers only, no Revit in it. tests/test_duplicate_rule.py
// takes these lines out of this file and RUNS them, so keep both marks.

// The centre of a ring and a point its radius away on either side of it. A
// circle is that along its axis, so centre, radius and tilt are all in three
// points; an ellipse is that along each of its two axes.
Func<double[], double, double[][]> acrossCentre = (axis, radius) => new[]
{
    new[] { -axis[0] * radius, -axis[1] * radius, -axis[2] * radius },
    new[] { 0.0, 0.0, 0.0 },
    new[] { axis[0] * radius, axis[1] * radius, axis[2] * radius },
};

// "" when two elements of one type are the same thing, else what tells them
// apart. Item1 is words that must be equal, "level|311"; Item2 is measured from
// the element's own point: `path` the line it is drawn on, `across` what lies
// square to it - each may run either way round - `turn` the way it is turned,
// `facing`, `section` and `box`.
Func<Tuple<string[], Dictionary<string, double[][]>>, Tuple<string[], Dictionary<string, double[][]>>, double, string>
    tellsApart = (one, other, within) =>
{
    if (one.Item1.Length != other.Item1.Length) return "another kind of element";
    for (var f = 0; f < one.Item1.Length; f++)
        if (!string.Equals(one.Item1[f], other.Item1[f], StringComparison.Ordinal))
            return "another " + one.Item1[f].Split('|')[0];

    Func<string, bool, double, double, bool> near = (part, backwards, sign, by) =>
    {
        var here = one.Item2[part];
        var there = other.Item2[part];
        if (here.Length != there.Length) return false;
        for (var i = 0; i < here.Length; i++)
        {
            var against = there[backwards ? there.Length - 1 - i : i];
            var sum = 0.0;
            for (var k = 0; k < 3; k++) sum += Math.Pow(here[i][k] - sign * against[k], 2);
            if (Math.Sqrt(sum) > by) return false;
        }
        return true;
    };

    // Drawn the other way, a line runs backwards and what sits on it is turned
    // half round. One point has no other way.
    var sameWay = near("path", false, 1.0, within);
    var otherWay = one.Item2["path"].Length > 1 && near("path", true, 1.0, within);
    if (!sameWay && !otherWay) return "another length, direction or shape";
    if (!near("across", false, 1.0, within) && !near("across", true, 1.0, within))
        return "another shape, or rolled about its own line";
    if (!(sameWay && near("turn", false, 1.0, 0.002)) && !(otherWay && near("turn", false, -1.0, 0.002)))
        return "turned another way";
    if (!near("facing", false, 1.0, 0.002)) return "facing another way";
    if (!near("section", false, 1.0, 0.1 / 304.8)) return "another duct or pipe size";
    if (!near("box", false, 1.0, within)) return "another size";
    return "";
};

// The groups, as places in the list: the first of each is kept. EVERY element
// is asked against every later one of its kind within reach, not only against
// the first of its cell - version 1 did that, and a pair beside an unrelated
// third was missed. The cells keep it from asking everything about everything.
Func<IList<string>, IList<double[]>, double, Func<int, int, string>, List<List<int>>> grouped =
    (kinds, places, within, compared) =>
{
    // Guarded: a zero tolerance would put every point in one cell.
    var reach = within > 1e-9 ? within : 1e-9;
    Func<int, int, long> cellOf = (i, k) => (long)Math.Floor(places[i][k] / reach);
    var cells = new Dictionary<string, List<int>>();
    for (var i = 0; i < places.Count; i++)
    {
        var at = kinds[i] + "/" + cellOf(i, 0) + "/" + cellOf(i, 1) + "/" + cellOf(i, 2);
        List<int> held;
        if (!cells.TryGetValue(at, out held)) cells[at] = held = new List<int>();
        held.Add(i);
    }

    var groups = new List<List<int>>();
    var taken = new bool[places.Count];
    for (var i = 0; i < places.Count; i++)
    {
        if (taken[i]) continue;
        var group = new List<int> { i };
        for (long dx = -1; dx <= 1; dx++)
        for (long dy = -1; dy <= 1; dy++)
        for (long dz = -1; dz <= 1; dz++)
        {
            List<int> held;
            if (!cells.TryGetValue(kinds[i] + "/" + (cellOf(i, 0) + dx) + "/" + (cellOf(i, 1) + dy)
                + "/" + (cellOf(i, 2) + dz), out held)) continue;
            foreach (var j in held)
            {
                if (j <= i || taken[j]) continue;
                var sum = 0.0;
                for (var k = 0; k < 3; k++) sum += Math.Pow(places[i][k] - places[j][k], 2);
                if (Math.Sqrt(sum) > reach || compared(i, j).Length > 0) continue;
                taken[j] = true;
                group.Add(j);
            }
        }
        if (group.Count > 1) groups.Add(group);
    }
    return groups;
};
// ---- RULE END

var candidates = new List<Element>();
var kindOf = new List<string>();
var placeOf = new List<double[]>();
var handedIn = new HashSet<ElementId>();

foreach (var element in elements)
{
    if (element == null || !handedIn.Add(element.Id)) continue;

    XYZ point = null;
    try
    {
        var asPoint = element.Location as LocationPoint;
        if (asPoint != null) point = asPoint.Point;
        else
        {
            var asCurve = element.Location as LocationCurve;
            if (asCurve != null && asCurve.Curve != null)
            {
                var curve = asCurve.Curve;
                if (curve.IsBound) point = curve.Evaluate(0.5, true);
                else if (curve is Arc) point = ((Arc)curve).Center;
                else if (curve is Ellipse) point = ((Ellipse)curve).Center;
            }
        }
    }
    catch (Exception) { point = null; }

    // No location at all - a datum, a floor, a view-owned element. It cannot be
    // in the same PLACE as anything, so it is recorded rather than silently
    // dropped from a count somebody reconciles.
    if (point == null) { noPoint.Add(element.Id); continue; }

    candidates.Add(element);
    // The category beside the type: a room, a space and a line all have no type.
    kindOf.Add(element.GetTypeId() + "|" + (element.Category == null ? "none" : element.Category.Id.ToString()));
    placeOf.Add(new[] { point.X, point.Y, point.Z });
}

// WHAT MAKES AN ELEMENT THAT ELEMENT, beside its type and its point. Asked only
// of one with another beside it. Anything Revit will not give throws, and the
// element is then NOT COMPARED - never taken for the same.
Func<int, Tuple<string[], Dictionary<string, double[][]>>> readOne = index =>
{
    var element = candidates[index];
    var at = new XYZ(placeOf[index][0], placeOf[index][1], placeOf[index][2]);
    Func<XYZ, double[]> direction = v => new[] { v.X, v.Y, v.Z };
    Func<XYZ, double[]> fromHere = p => direction(p - at);

    // One view's detail line is not another view's, nor one sheet's title block
    // another's; a wall taken down is not the new one in its place.
    var words = new List<string>
    {
        "view|" + element.OwnerViewId,
        "level|" + element.LevelId,
        "phase|" + element.CreatedPhaseId + "/" + element.DemolishedPhaseId,
        "design option|" + (element.DesignOption == null ? "none" : element.DesignOption.Id.ToString()),
    };
    var parts = new Dictionary<string, double[][]>
    {
        { "path", new[] { new[] { 0.0, 0.0, 0.0 } } },
        { "across", new double[0][] }, { "turn", new double[0][] }, { "facing", new double[0][] },
        { "section", new double[0][] },
    };

    // A room or space keeps its phase in a parameter of its own, and an area
    // belongs to a scheme: the room of another phase, or the area of another
    // scheme, stands at the very same point.
    if (element is SpatialElement)
    {
        var roomPhase = element.get_Parameter(BuiltInParameter.ROOM_PHASE);
        words.Add("phase|" + (roomPhase == null ? "none" : roomPhase.AsElementId().ToString()));
        var area = element as Area;
        words.Add("area scheme|" + (area == null ? "none" : area.AreaScheme.Id.ToString()));
    }

    // Two notes, or two tags, may fill one box and say another thing.
    var note = element as TextElement;
    if (note != null) words.Add("text|" + note.Text);
    if (element is IndependentTag || element is SpatialElementTag)
        throw new InvalidOperationException("it is a tag, and what it tags is not compared");

    var alongCurve = element.Location as LocationCurve;
    if (alongCurve != null)
    {
        var curve = alongCurve.Curve;
        words.Add("kind of line|" + curve.GetType().Name + (curve.IsBound ? "" : " closed"));
        if (!curve.IsBound && curve is Arc)
            parts["path"] = acrossCentre(direction(((Arc)curve).Normal), ((Arc)curve).Radius);
        else if (!curve.IsBound)
        {
            var ring = (Ellipse)curve;
            var longFirst = ring.RadiusX >= ring.RadiusY;
            parts["path"] = acrossCentre(direction(longFirst ? ring.XDirection : ring.YDirection),
                Math.Max(ring.RadiusX, ring.RadiusY));
            parts["across"] = acrossCentre(direction(longFirst ? ring.YDirection : ring.XDirection),
                Math.Min(ring.RadiusX, ring.RadiusY));
        }
        else
        {
            // Both ends and points between. Four spans settle a line, an arc
            // and an ellipse; a spline takes eight for each of its points.
            var spans = 4;
            if (curve is NurbSpline) spans = 8 * ((NurbSpline)curve).CtrlPoints.Count;
            else if (curve is HermiteSpline) spans = 8 * ((HermiteSpline)curve).ControlPoints.Count;
            else if (!(curve is Line) && !(curve is Arc) && !(curve is Ellipse))
                throw new InvalidOperationException("its line is a " + curve.GetType().Name);
            parts["path"] = Enumerable.Range(0, spans + 1)
                .Select(s => fromHere(curve.Evaluate((double)s / spans, true))).ToArray();
        }
    }

    var instance = element as Instance;
    if (instance != null)
    {
        var turned = instance.GetTotalTransform();
        parts["turn"] = new[] { direction(turned.BasisX), direction(turned.BasisY) };
        parts["facing"] = new[] { direction(turned.BasisZ) };
    }
    else if (alongCurve == null && !(element is SpatialElement))
    {
        // Revit refuses this for a group and a model text: not compared.
        var angle = ((LocationPoint)element.Location).Rotation;
        parts["turn"] = new[] { new[] { Math.Cos(angle), Math.Sin(angle), 0.0 } };
    }

    var family = element as FamilyInstance;
    if (family != null)
    {
        words.Add("host|" + (family.Host == null ? "none" : family.Host.Id.ToString()));
        words.Add("flip|" + family.HandFlipped + family.FacingFlipped + family.Mirrored);
    }

    var drawn = element as CurveElement;
    if (drawn != null) words.Add("line style|" + (drawn.LineStyle == null ? "none" : drawn.LineStyle.Id.ToString()));

    // A wall of one layer is the same whichever side is its outside.
    var wall = element as Wall;
    if (wall != null)
    {
        var layers = wall.WallType.GetCompoundStructure();
        if (layers == null || layers.LayerCount > 1) parts["facing"] = new[] { direction(wall.Orientation) };
    }

    var run = element as MEPCurve;
    if (run != null)
    {
        words.Add("level|" + (run.ReferenceLevel == null ? "none" : run.ReferenceLevel.Id.ToString()));
        foreach (var systemParameter in new[] { BuiltInParameter.RBS_DUCT_SYSTEM_TYPE_PARAM,
                                                BuiltInParameter.RBS_PIPING_SYSTEM_TYPE_PARAM })
        {
            var system = run.get_Parameter(systemParameter);
            words.Add("system|" + (system == null ? "none" : system.AsElementId().ToString()));
        }

        var sizes = new[] { BuiltInParameter.RBS_CURVE_WIDTH_PARAM, BuiltInParameter.RBS_CURVE_HEIGHT_PARAM,
            BuiltInParameter.RBS_CURVE_DIAMETER_PARAM, BuiltInParameter.RBS_PIPE_DIAMETER_PARAM,
            BuiltInParameter.RBS_CONDUIT_DIAMETER_PARAM, BuiltInParameter.RBS_CABLETRAY_WIDTH_PARAM,
            BuiltInParameter.RBS_CABLETRAY_HEIGHT_PARAM }
            .Select(p => run.get_Parameter(p)).Select(p => p == null || !p.HasValue ? -1.0 : p.AsDouble()).ToList();
        parts["section"] = sizes.Select(s => new[] { s, 0.0, 0.0 }).ToArray();

        // The way a duct or tray is rolled about its own line - two rolled 45
        // degrees to either side fill the same box.
        Connector end = null;
        foreach (Connector each in run.ConnectorManager.Connectors)
            if (each.ConnectorType == ConnectorType.End && each.Shape != ConnectorProfileType.Round
                && (end == null || each.Id < end.Id)) end = each;
        if (end != null) parts["across"] = acrossCentre(direction(end.CoordinateSystem.BasisX), sizes.Max() / 2.0);
    }

    // The room it takes up: a wall's height - its plan follows what it is
    // joined to, and a copy may be joined otherwise - and a family's own size.
    var ownView = element.OwnerViewId == ElementId.InvalidElementId ? null : doc.GetElement(element.OwnerViewId) as View;
    var box = element.get_BoundingBox(ownView);
    if (box == null) throw new InvalidOperationException("Revit gives no extent for it");
    parts["box"] = wall != null
        ? new[] { new[] { 0.0, 0.0, box.Min.Z - at.Z }, new[] { 0.0, 0.0, box.Max.Z - at.Z } }
        : new[] { fromHere(box.Min), fromHere(box.Max) };
    return Tuple.Create(words.ToArray(), parts);
};

var readSoFar = new Dictionary<int, Tuple<string[], Dictionary<string, double[][]>>>();
var whyNotCompared = new List<string>();
Func<int, Tuple<string[], Dictionary<string, double[][]>>> readOnce = index =>
{
    Tuple<string[], Dictionary<string, double[][]>> known;
    if (readSoFar.TryGetValue(index, out known)) return known;
    try { known = readOne(index); }
    catch (Exception ex)
    {
        known = null;
        notCompared.Add(candidates[index].Id);
        whyNotCompared.Add(candidates[index].Id + " (" + ex.Message.Trim() + ")");
    }
    readSoFar[index] = known;
    return known;
};

// THE TOLERANCE IS FOR THE PLACE. The thing itself is the same within 1 mm or
// not at all, so a wide tolerance never makes a short pipe a copy of a long one.
var shapeWithin = Math.Min(Math.Max(tolerance, 0.0), 1.0 / 304.8) + 1e-6;
var samePlaceOnly = 0;
var samePlaceLines = new List<string>();
var clustersFound = grouped(kindOf, placeOf, tolerance, (i, j) =>
{
    var one = readOnce(i);
    var other = readOnce(j);
    if (one == null || other == null) return "not compared";
    var why = tellsApart(one, other, shapeWithin);
    if (why.Length > 0)
    {
        samePlaceOnly++;
        if (samePlaceLines.Count < 20)
            samePlaceLines.Add(candidates[i].Id + " and " + candidates[j].Id + " (" + why + ")");
    }
    return why;
});

var extras = new List<Element>();
var clusters = clustersFound.Count;
foreach (var cluster in clustersFound)
{
    var kept = candidates[cluster[0]];
    extras.AddRange(cluster.Skip(1).Select(i => candidates[i]));
    var type = doc.GetElement(kept.GetTypeId());

    findings.Add(string.Format(
        "{0} x{1} at the same point - {2} extra",
        type == null ? kept.Name : type.Name,
        cluster.Count,
        cluster.Count - 1));
}

if (samePlaceOnly > 0)
    findings.Add(string.Format("{0} pair(s) of one type stand at one point and are NOT the same thing, so they are not "
        + "in this list: id {1}{2}", samePlaceOnly, string.Join("; id ", samePlaceLines.ToArray()),
        samePlaceOnly > samePlaceLines.Count ? "; and " + (samePlaceOnly - samePlaceLines.Count) + " more" : ""));
if (notCompared.Count > 0)
    findings.Add(string.Format("{0} element(s) share a point with another of their type and were NOT COMPARED, so "
        + "they are not in this list - look at them in Revit: id {1}{2}", notCompared.Count,
        string.Join("; id ", whyNotCompared.Take(20).ToArray()),
        notCompared.Count > 20 ? "; and " + (notCompared.Count - 20) + " more" : ""));
if (clusters > 0)
    findings.Add("Their Mark, comments and other typed values were not compared - look before deleting.");

if (clusters > 0)
{
    findings.Add(string.Format(
        "{0} cluster(s), {1} extra element(s). ONE of each cluster is kept and is NOT "
        + "in this list - deleting everything found here would remove the real element "
        + "along with its copy", clusters, extras.Count));
}

elements = extras;
