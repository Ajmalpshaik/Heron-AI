// NOT STANDALONE. Assumes `doc` and `elements` are in scope; leaves `coped`,
// `copedIds`, `alreadyCoped`, `runsThrough`, `refused`, `report` and `findings`
// behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). One call is one undo entry.
//
// THE COPING CUT WHERE A BEAM MEETS A COLUMN OR ANOTHER BEAM - Revit's own
// Cope tool, for many beams at once. Each beam handed in is coped by every
// structural column and every other structural framing member whose box it
// runs into; the beam is the one cut, never the column.
//
// A cut already there is counted, not made twice. READ BACK: each beam's coping
// list is read again, and only a cutter now on it counts.
//
// VERSION 2 (row 5b-2341): a beam with no box, a cope Revit turned down and one
// that did not read back were passed over in silence. Each has a line now.
//
// VERSION 3 (row 5b-2574): THE BEAM THAT ENDS ON ANOTHER IS THE ONE CUT. With a main
// beam and its secondaries handed in together, version 2 cut the secondaries by the
// main and the main by every secondary. Which is which is read in plan from the two
// centre lines: one of them stops at the other, and the other runs on past it on
// both sides. The one that runs on is not cut there, and is named. Where the lines do
// not settle it - a corner, a crossing, two in one line, a post, a beam with no
// centre line - each is cut by the other, as version 2 did. A beam that meets
// nothing is named too, and a call that cut nothing says why in `refused`.

var coped = 0;
var copedIds = new List<ElementId>();
var alreadyCoped = 0;
var runsThrough = new List<ElementId>();
var refused = "";
var lines = new List<string>();
var findings = new List<string>();

var framingCategory = new ElementId(BuiltInCategory.OST_StructuralFraming);
var columnCategory = new ElementId(BuiltInCategory.OST_StructuralColumns);

// ---- RUN WITHOUT REVIT: begin (tests/test_cope_framing_rule.py compiles the text
// between these markers, as it is.) A centre line is its points in plan, in feet.
//
// The place on a line nearest to a point: how far away it is, how far it is from the
// nearer end of the line, the line's direction there, and how far off the point stands
// square to it. Direction 0,0 is a line with no length in plan.
Func<List<double[]>, double[], double[]> nearestOn = (line, p) =>
{
    double[] best = null;
    for (var i = 1; i < line.Count; i++)
    {
        var dx = line[i][0] - line[i - 1][0];
        var dy = line[i][1] - line[i - 1][1];
        var length = Math.Sqrt(dx * dx + dy * dy);
        if (length < 1e-9) continue;
        dx /= length;
        dy /= length;
        var along = Math.Max(0, Math.Min(length, (p[0] - line[i - 1][0]) * dx + (p[1] - line[i - 1][1]) * dy));
        var qx = line[i - 1][0] + along * dx;
        var qy = line[i - 1][1] + along * dy;
        var away = Math.Sqrt((p[0] - qx) * (p[0] - qx) + (p[1] - qy) * (p[1] - qy));
        if (best != null && away >= best[0]) continue;
        var toEnd = new[] { line[0], line[line.Count - 1] }
            .Min(e => Math.Sqrt((e[0] - qx) * (e[0] - qx) + (e[1] - qy) * (e[1] - qy)));
        best = new[] { away, toEnd, dx, dy, Math.Abs((p[0] - line[i][0]) * dy - (p[1] - line[i][1]) * dx) };
    }
    return best ?? new[] { double.MaxValue, 0.0, 0.0, 0.0, 0.0 };
};

// Whether beam X stops at beam Y while Y runs on: an end of X is within Y's own half
// width of Y's line, or 50 mm more for a gap at the connection; Y goes on past X's
// body both ways; and the two are at 10 degrees or more to each other.
Func<List<double[]>, double, List<double[]>, double, bool> endsOn = (x, halfX, y, halfY) =>
{
    foreach (var pair in new[] { new[] { x[0], x[1] }, new[] { x[x.Count - 1], x[x.Count - 2] } })
    {
        var place = nearestOn(y, pair[0]);
        if (place[0] > halfY + 50 / 304.8 || place[1] <= halfX + 1 / 304.8) continue;
        var dx = pair[1][0] - pair[0][0];
        var dy = pair[1][1] - pair[0][1];
        var length = Math.Sqrt(dx * dx + dy * dy);
        if (length > 1e-9 && Math.Abs(dx * place[3] - dy * place[2]) / length > Math.Sin(10 * Math.PI / 180)) return true;
    }
    return false;
};
// ---- RUN WITHOUT REVIT: end

// Each framing member's centre line in plan - null when it has none - and half its
// width there: the furthest its own solid stands off that line. 0 when no solid can
// be read, which leaves the rule above to settle less, never more.
var planLines = new Dictionary<ElementId, List<double[]>>();
var halfWidths = new Dictionary<ElementId, double>();
Action<Element> measure = e =>
{
    if (planLines.ContainsKey(e.Id)) return;
    var at = e.Location as LocationCurve;
    var line = at == null || at.Curve == null ? null : at.Curve.Tessellate().Select(p => new[] { p.X, p.Y }).ToList();
    planLines[e.Id] = line == null || line.Count < 2 ? null : line;
    halfWidths[e.Id] = 0;
    if (planLines[e.Id] == null) return;
    var shape = e.get_Geometry(new Options { DetailLevel = ViewDetailLevel.Fine });
    if (shape == null) return;
    var solids = shape.OfType<Solid>()
        .Concat(shape.OfType<GeometryInstance>().SelectMany(g => g.GetInstanceGeometry().OfType<Solid>())).ToList();
    foreach (var solid in solids)
        foreach (Edge edge in solid.Edges)
            foreach (var p in edge.Tessellate())
                halfWidths[e.Id] = Math.Max(halfWidths[e.Id], nearestOn(line, new[] { p.X, p.Y })[4]);
};

// Whether `through` runs on where `other` ends on it, and not the other way as well.
Func<Element, Element, bool> onlyEndsOn = (other, through) =>
{
    measure(other);
    measure(through);
    if (planLines[other.Id] == null || planLines[through.Id] == null) return false;
    return endsOn(planLines[other.Id], halfWidths[other.Id], planLines[through.Id], halfWidths[through.Id])
        && !endsOn(planLines[through.Id], halfWidths[through.Id], planLines[other.Id], halfWidths[other.Id]);
};

foreach (var element in elements)
{
    var beam = element as FamilyInstance;
    if (beam == null || beam.Category == null || beam.Category.Id != framingCategory)
    {
        if (element != null) lines.Add(element.Id + ": not structural framing.");
        continue;
    }
    var box = beam.get_BoundingBox(null);
    if (box == null) { lines.Add("beam " + beam.Id + ": Revit gives it no box in the model, so what it meets could not be found."); continue; }
    var filter = new BoundingBoxIntersectsFilter(new Outline(box.Min, box.Max));
    var before = new HashSet<ElementId>(beam.GetCopingIds());
    var asked = new List<ElementId>();
    var endHere = new List<ElementId>();
    var meets = 0;
    foreach (var candidate in new FilteredElementCollector(doc).WherePasses(filter).OfClass(typeof(FamilyInstance)))
    {
        if (candidate.Id == beam.Id || candidate.Category == null) continue;
        if (candidate.Category.Id != columnCategory && candidate.Category.Id != framingCategory) continue;
        meets++;
        if (before.Contains(candidate.Id)) { alreadyCoped++; continue; }
        if (candidate.Category.Id == framingCategory && onlyEndsOn(candidate, beam)) { endHere.Add(candidate.Id); continue; }
        try
        {
            if (beam.AddCoping((FamilyInstance)candidate)) asked.Add(candidate.Id);
            else lines.Add("beam " + beam.Id + " by " + candidate.Id + ": Revit would not cope it - it gave no reason.");
        }
        catch (Exception ex) { lines.Add("beam " + beam.Id + " by " + candidate.Id + ": Revit refused - " + ex.Message); }
    }
    doc.Regenerate();
    var after = new HashSet<ElementId>(beam.GetCopingIds());
    var took = asked.Count(id => after.Contains(id));
    coped += took;
    foreach (var id in asked)
        if (!after.Contains(id)) lines.Add("beam " + beam.Id + " by " + id + ": Revit took the cope and it does not read back, so it is not counted.");
    if (took > 0)
    {
        copedIds.Add(beam.Id);
        lines.Add("beam " + beam.Id + ": coped by " + took + " member(s).");
    }
    if (endHere.Count > 0)
    {
        runsThrough.Add(beam.Id);
        lines.Add("beam " + beam.Id + ": runs through where " + endHere.Count + " beam(s) end on it, so it was not cut by them - they are "
            + "the ones to cope: " + string.Join(", ", endHere.Take(10)) + (endHere.Count > 10 ? " and " + (endHere.Count - 10) + " more" : "") + ".");
    }
    if (meets == 0) lines.Add("beam " + beam.Id + ": meets no structural column and no other beam, so there is nothing to cope it by.");
}

var report = string.Join(" | ", lines);
findings.Add(coped + " coping cut(s) made and read back on " + copedIds.Count + " beam(s); " + alreadyCoped + " already there.");
if (coped == 0 && alreadyCoped == 0)
    refused = "No beam was coped. " + (lines.Count == 0 ? "No element was given."
        : string.Join(" ", lines.Take(3)) + (lines.Count > 3 ? " And " + (lines.Count - 3) + " more, in report." : ""));
findings.AddRange(lines);
