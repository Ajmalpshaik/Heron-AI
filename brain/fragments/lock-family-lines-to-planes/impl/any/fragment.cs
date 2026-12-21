// NOT STANDALONE. Assumes `doc`, `uidoc`, `lines` and `planes` are in scope;
// leaves `locked`, `ends`, `notAFamily`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16) and does not open one.
//
// VERSION 4 (2026-12-21, row 5b-2278, issue #2029) - NAMED BY EITHER ID. The
// element is found by the number Revit's Select by ID and Heron's own reads
// print, or by its long unique id. Until now only the unique id was read, so a
// plain number named nothing. What is locked, and how, is unchanged.
//
// ALIGN AND LOCK a family's 2D LINES to named reference planes, so they stretch
// when a labelled dimension moves the planes: detail lines and symbolic lines
// already drawn, and the boundary lines of a filled region's sketch. Two kinds
// of lock, both what a modeller does by hand with Align and the padlock:
//
//   ALONG - a straight line lying ON a plane named is locked along it, as
//   DRAW_FAMILY_DETAIL_LINES does for the lines it draws, here for lines
//   already there;
//   AT AN END - a line's END lying on a plane that CROSSES the line is locked
//   to it, so the end goes where the plane goes. That is what makes a slanted
//   line - an arrow head's edge - follow two planes it touches only at its ends.
//
// WRITTEN 2026-11-11 for a detail item's flow arrow (row 5b-1493): tail at the
// origin pointing +X, shaft to the head base, a solid triangular head - the
// head base and tip planes labelled from Length. Nothing before this card locked
// a line's END, and nothing reached a filled region's sketch.
//
// A FILLED REGION'S SKETCH: its lines are joined at their corners, so each
// corner is locked ONCE per plane - and not at all to a plane another line of
// the same sketch through that corner is already locked along. A corner locked
// twice to one plane is a constraint said twice, which Revit may refuse.
// Detail and symbolic lines are separate elements: every end is locked on its
// own. Whether Revit keeps a region's corners joined when one line moves is
// NEEDS-CHECKING NC, not a promise.
//
// HOW THE REFERENCES ARE REACHED - with no sketch-editing scope (SketchEditScope
// refuses a family document), as LOCK_FORM_SKETCH_TO_PLANES reaches a sweep's
// path line, PROVED on Revit 2020 on 2026-11-10: a curve's own reference for an
// ALONG lock; for an END, Curve.GetEndPointReference, written down at once and
// read back at lock time, after the locks before it regenerated the family. An
// END reference aligned to a plane has never been run anywhere in Heron - only a
// circle's centre point has (LOCK_FORM_SKETCH_TO_PLANES NA2). NEEDS-CHECKING NC1
// is that question.
//
// LOCKED ONLY WHERE IT ALREADY LIES. A plane named that nothing lies along and
// nothing ends on refuses the whole call, naming the nearest ends and how far
// off - a lock never moves what it locks. The tolerance is the one measured for
// faces (row 5b-372), not yet for lines.
//
// IN THE LINE'S OWN VIEW - a detail line's or a region's owner view; a symbolic
// line has none, so the plan or elevation looking straight at it. The plane
// named must be seen edge on there.
//
// VERSION 3 (2026-11-12, row 5b-1576) - AN ARC'S CENTRE TOO. An arc - or a
// whole circle - drawn as a detail or symbolic line whose CENTRE lies on a plane
// named is locked there by its centre (CurveElement.CenterPointReference, the
// way LOCK_FORM_SKETCH_TO_PLANES locks a form's circle, PROVED 2026-11-10), so a
// symbol's circle stays on its planes when a size moves them - with
// LABEL_FAMILY_RADIUS labelling its size. A centre mark Revit hides gives no
// centre reference; it is switched on first and said. A whole circle - a closed
// curve, with no ends - is taken now for its centre alone; an ellipse is still
// refused. The gap table's row 3e (docs/work-notes/investigations/
// 2026-11-11-family-2d-capabilities.md).
//
// ALL OR NOTHING, READ BACK. Every lock reads back locked; every line's ends
// read back where they were. Any refusal from Revit fails the call with nothing
// kept. Locked is not yet proved to FOLLOW: change the length parameter and run
// this again - every lock said as already there, and the ends read back where
// the planes now are.

var findings = new List<string>();
var locked = new List<string>();
var ends = "";
var notAFamily = false;
string refused = null;

var invariant = System.Globalization.CultureInfo.InvariantCulture;
Func<double, string> mm = feet => Math.Round(feet * 304.8, 2).ToString(invariant);
Func<double, string> fineMm = feet => Math.Round(feet * 304.8, 4).ToString(invariant);
var halfMillimetre = 0.5 / 304.8;
// The largest gap Revit was measured to accept for a FACE (row 5b-372).
var exactly = 3e-7 / 304.8;
var square = 1e-6;

Func<XYZ, string> at = p => "(" + mm(p.X) + ", " + mm(p.Y) + (Math.Abs(p.Z) < halfMillimetre ? "" : ", " + mm(p.Z)) + ") mm";

Func<ReferencePlane, string> ownName = rp =>
{
    var named = rp.get_Parameter(BuiltInParameter.DATUM_TEXT);
    var text = named == null ? null : named.AsString();
    return string.IsNullOrEmpty(text) ? "" : text;
};

Func<Plane, XYZ, double> off = (plane, point) => plane.Normal.DotProduct(point - plane.Origin);

// (element, reference, plane, name) for every named reference plane and every level.
var datums = new List<Tuple<Element, Reference, Plane, string>>();
// One line to lock: (what to call it, its view, the curve as read, the drawn
// line, the sketch it belongs to or null).
var pieces = new List<Tuple<string, View, Curve, CurveElement, Sketch>>();
// One lock: (plane, view, what it is, the reference's written form, the drawn
// line, the end - -1 for ALONG - and the drawn lines through that corner).
var jobs = new List<Tuple<Tuple<Element, Reference, Plane, string>, View, string, string, CurveElement, int, List<ElementId>>>();
var problems = new List<string>();
var wantedPlanes = new List<Tuple<Element, Reference, Plane, string>>();
var targets = new List<Element>();
var freeEnds = 0;
// VERSION 3: centre marks switched on to reach a centre.
var centreMarks = 0;
var freeCorners = new List<Tuple<ElementId, XYZ>>();

if (!doc.IsFamilyDocument)
{
    notAFamily = true;
    refused = "The document in front is a project, not a family open in the Family Editor. A family's lines are locked "
        + "to its planes inside the family - open it first.";
}
else
{
    foreach (var rp in new FilteredElementCollector(doc).OfClass(typeof(ReferencePlane)).Cast<ReferencePlane>())
    {
        var name = ownName(rp);
        if (name.Length == 0) continue;
        datums.Add(Tuple.Create((Element)rp, rp.GetReference(), rp.GetPlane(), name));
    }
    foreach (var level in new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<Level>())
        datums.Add(Tuple.Create((Element)level, level.GetPlaneReference(),
            Plane.CreateByNormalAndOrigin(XYZ.BasisZ, new XYZ(0, 0, level.Elevation)), level.Name));

    // Every line that belongs to a FORM'S or a REGION'S sketch, so "all" never
    // takes a sketch's line for a loose detail line - and only those sketches.
    // VERSION 2 (row 5b-1495): a Detail Item family keeps a Sketch of its own
    // on "Ref. Level", owned by no form or region, whose profile lists EVERY
    // loose detail line drawn there. Reading every Sketch in the family took
    // the shaft for a form's sketch line and refused the whole call (Group NC,
    // Revit 2020, 2026-11-11 - sketch 401 listed the shaft and the control).
    // So a sketch counts only when a form names it (as LOCK_FORM_SKETCH_TO_PLANES
    // reaches it) or a filled region has it as a dependent.
    var inSketch = new HashSet<ElementId>();
    var inFormSketch = new HashSet<ElementId>();
    Func<Func<Sketch>, Sketch> readSketch = get => { try { return get(); } catch (Exception) { return null; } };
    Action<Sketch, bool> collect = (sketch, ofForm) =>
    {
        if (sketch == null) return;
        try
        {
            foreach (CurveArray loop in sketch.Profile)
                foreach (Curve curve in loop)
                    if (curve.Reference != null)
                    {
                        inSketch.Add(curve.Reference.ElementId);
                        if (ofForm) inFormSketch.Add(curve.Reference.ElementId);
                    }
        }
        catch (Exception) { }
    };
    foreach (var form in new FilteredElementCollector(doc).OfClass(typeof(GenericForm)).ToElements())
    {
        if (form is Extrusion) collect(readSketch(() => ((Extrusion)form).Sketch), true);
        else if (form is Revolution) collect(readSketch(() => ((Revolution)form).Sketch), true);
        else if (form is Sweep) collect(readSketch(() => ((Sweep)form).PathSketch), true);
        else if (form is SweptBlend) collect(readSketch(() => ((SweptBlend)form).PathSketch), true);
        else if (form is Blend)
        {
            collect(readSketch(() => ((Blend)form).BottomSketch), true);
            collect(readSketch(() => ((Blend)form).TopSketch), true);
        }
    }
    foreach (var filled in new FilteredElementCollector(doc).OfClass(typeof(FilledRegion)).ToElements())
    {
        try
        {
            foreach (var sid in filled.GetDependentElements(new ElementClassFilter(typeof(Sketch))))
                collect(doc.GetElement(sid) as Sketch, false);
        }
        catch (Exception) { }
    }

    Func<Element, bool> isLoose = e => (e is DetailCurve || e is SymbolicCurve) && !inSketch.Contains(e.Id);

    var said = (lines ?? "").Trim();
    if (string.Equals(said, "selected", StringComparison.OrdinalIgnoreCase)
        || string.Equals(said, "selection", StringComparison.OrdinalIgnoreCase))
    {
        if (uidoc == null || uidoc.Document == null || !uidoc.Document.Equals(doc))
            problems.Add("\"selected\" means what is selected in this family's window, and this family is not the "
                + "window in front. Bring it to the front, or name the lines by their ids.");
        else
        {
            var ids = uidoc.Selection.GetElementIds().ToList();
            if (ids.Count == 0) problems.Add("Nothing is selected. Select the lines and filled regions to lock.");
            targets.AddRange(ids.Select(id => doc.GetElement(id)).Where(e => e != null));
        }
    }
    else if (string.Equals(said, "all", StringComparison.OrdinalIgnoreCase))
    {
        targets.AddRange(new FilteredElementCollector(doc).OfClass(typeof(CurveElement)).Cast<Element>().Where(isLoose));
        targets.AddRange(new FilteredElementCollector(doc).OfClass(typeof(FilledRegion)).Cast<Element>());
        if (targets.Count == 0) problems.Add("This family has no detail line, symbolic line or filled region to lock.");
    }
    else if (said.Length == 0) problems.Add("No lines were named - give their ids, \"selected\" or \"all\".");
    else
    {
        // VERSION 4 (row 5b-2278, issue #2029): AN ELEMENT BY EITHER ID - the number
        // Revit's Select by ID and Heron's reads print, or the long unique id. The
        // number is built the way each release's ElementId takes it.
        Func<string, Element> elementById = text =>
        {
            try
            {
                if (!text.All(char.IsDigit)) return doc.GetElement(text);
#if REVIT2024_OR_GREATER
                long number;
                if (long.TryParse(text, System.Globalization.NumberStyles.None,
                        System.Globalization.CultureInfo.InvariantCulture, out number))
                    return doc.GetElement(new ElementId(number));
#else
                int number;
                if (int.TryParse(text, System.Globalization.NumberStyles.None,
                        System.Globalization.CultureInfo.InvariantCulture, out number))
                    return doc.GetElement(new ElementId(number));
#endif
            }
            catch (Exception) { }
            return null;
        };
        foreach (var id in said.Split(',').Select(s => s.Trim()).Where(s => s.Length > 0).Distinct())
        {
            var e = elementById(id);
            if (e == null) problems.Add("No element in this family has the id \"" + id + "\". Name a line by the id Revit "
                + "prints for it (a number such as 9659268) or by its unique id - the tool that drew it gives one back.");
            // The same line named both ways is one line.
            else if (!targets.Any(t => t.Id == e.Id)) targets.Add(e);
        }
    }

    var views = new FilteredElementCollector(doc).OfClass(typeof(View)).Cast<View>()
        .Where(v => !v.IsTemplate && (v.ViewType == ViewType.FloorPlan || v.ViewType == ViewType.CeilingPlan
            || v.ViewType == ViewType.Elevation || v.ViewType == ViewType.Section || v.ViewType == ViewType.Detail
            || v.ViewType == ViewType.DraftingView))
        .ToList();
    // The view looking straight at a plane: a floor plan first, then an elevation.
    Func<XYZ, View> viewFacing = normal => views
        .Where(v => Math.Abs(Math.Abs(v.ViewDirection.DotProduct(normal)) - 1) < square)
        .OrderBy(v => v.ViewType == ViewType.FloorPlan ? 0 : v.ViewType == ViewType.Elevation ? 1 : 2)
        .FirstOrDefault();
    Func<Element, View> ownView = e =>
        e.OwnerViewId == null || e.OwnerViewId == ElementId.InvalidElementId ? null : doc.GetElement(e.OwnerViewId) as View;

    var regions = 0;
    foreach (var e in targets.Distinct())
    {
        var region = e as FilledRegion;
        var curveElement = e as CurveElement;
        if (region != null)
        {
            regions++;
            Sketch sketch = null;
            try
            {
                var sketchId = region.GetDependentElements(new ElementClassFilter(typeof(Sketch))).FirstOrDefault();
                sketch = sketchId == null ? null : doc.GetElement(sketchId) as Sketch;
            }
            catch (Exception) { sketch = null; }
            if (sketch == null)
            {
                problems.Add("Revit gives no sketch back for the filled region " + e.UniqueId + ", so its edges cannot be "
                    + "locked. Lock them by hand in Edit Boundary.");
                continue;
            }
            var view = ownView(region) ?? viewFacing(sketch.SketchPlane.GetPlane().Normal);
            var edge = 0;
            foreach (CurveArray loop in sketch.Profile)
                foreach (Curve curve in loop)
                {
                    edge++;
                    var drawn = curve.Reference == null ? null : doc.GetElement(curve.Reference) as CurveElement;
                    if (drawn == null)
                        problems.Add("Revit gives no line for edge " + edge + " of the filled region " + e.UniqueId
                            + ", so it cannot be locked.");
                    else pieces.Add(Tuple.Create("the region's edge from " + at(curve.GetEndPoint(0)) + " to "
                        + at(curve.GetEndPoint(1)), view, curve, drawn, sketch));
                }
        }
        else if (curveElement != null && isLoose(curveElement))
        {
            var curve = curveElement.GeometryCurve;
            var view = ownView(curveElement);
            if (view == null && curveElement.SketchPlane != null) view = viewFacing(curveElement.SketchPlane.GetPlane().Normal);
            var kind = curveElement is SymbolicCurve ? "symbolic line" : "detail line";
            if (curve == null || (!curve.IsBound && !(curve is Arc)))
                problems.Add("The " + kind + " " + e.UniqueId + " is a closed curve that is not a circle - an ellipse "
                    + "or a spline - and only lines, arcs and circles are locked here.");
            else if (!curve.IsBound)
                // VERSION 3: a whole circle, locked by its centre alone.
                pieces.Add(Tuple.Create("the " + kind + " circle centred at " + at(((Arc)curve).Center) + " (radius "
                    + mm(((Arc)curve).Radius) + " mm)", view, curve, curveElement, (Sketch)null));
            else pieces.Add(Tuple.Create("the " + kind + " from " + at(curve.GetEndPoint(0)) + " to "
                + at(curve.GetEndPoint(1)), view, curve, curveElement, (Sketch)null));
        }
        else if (curveElement != null)
        {
            // A sketch line: a filled region's edge, or a form's.
            var owner = new FilteredElementCollector(doc).OfClass(typeof(FilledRegion)).Cast<FilledRegion>()
                .FirstOrDefault(r =>
                {
                    try
                    {
                        var sid = r.GetDependentElements(new ElementClassFilter(typeof(Sketch))).FirstOrDefault();
                        var sk = sid == null ? null : doc.GetElement(sid) as Sketch;
                        if (sk == null) return false;
                        foreach (CurveArray loop in sk.Profile)
                            foreach (Curve c in loop)
                                if (c.Reference != null && c.Reference.ElementId == curveElement.Id) return true;
                        return false;
                    }
                    catch (Exception) { return false; }
                });
            problems.Add(owner != null
                ? "The line " + e.UniqueId + " is an edge of the filled region " + owner.UniqueId + ". Name the filled "
                    + "region instead - its edges are locked together, a corner once."
                : inFormSketch.Contains(curveElement.Id)
                ? "The line " + e.UniqueId + " belongs to a form's sketch. A form's sketch is locked with "
                    + "LOCK_FORM_SKETCH_TO_PLANES."
                : "The line " + e.UniqueId + " is a model line, not a detail line or a symbolic line - only 2D lines "
                    + "and filled regions are locked here.");
        }
        else
            problems.Add("\"" + (e.Name ?? e.UniqueId) + "\" is not a detail line, a symbolic line or a filled region. "
                + (e is GenericForm ? "A form is locked with LOCK_FORM_TO_PLANES or LOCK_FORM_SKETCH_TO_PLANES."
                    : e is FamilyInstance ? "A nested family is locked with LOCK_NESTED_FAMILY_TO_PLANES." : ""));
    }
    foreach (var piece in pieces.Where(p => p.Item2 == null).Select(p => p.Item1).Distinct().Take(3))
        problems.Add("No view looks straight at " + piece + ", where it would be locked. Make a plan or elevation "
            + "facing it first.");

    var names = (planes ?? new List<string>()).Select(n => (n ?? "").Trim()).Where(n => n.Length > 0)
        .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    if (names.Count == 0) problems.Add("No plane was named to lock the lines to.");
    foreach (var name in names)
    {
        var found = datums.Where(d => string.Equals(d.Item4, name, StringComparison.OrdinalIgnoreCase)).ToList();
        if (found.Count == 0)
            problems.Add("No reference plane or level is called \"" + name + "\". This family has "
                + (datums.Count == 0 ? "no named ones."
                    : string.Join(", ", datums.Select(d => d.Item4).Distinct().OrderBy(n => n).Take(20)) + "."));
        else if (found.Count > 1) problems.Add("\"" + name + "\" names " + found.Count + " planes - rename one first.");
        else wantedPlanes.Add(found[0]);
    }

    // ONE PLANE PER PLACE - DRAW_FAMILY_DETAIL_LINES' rule. Where planes named
    // coincide - a template's centre plane under an edge plane - the one that
    // does not define the origin is the one a size moves, so the line follows it
    // alone. Two such planes are ambiguous and refused, never both locked: a
    // label moving one apart would leave the line held by both, and the family
    // would not flex.
    Func<Element, bool> fixedOrigin = e =>
    {
        var origin = e.get_Parameter(BuiltInParameter.DATUM_PLANE_DEFINES_ORIGIN);
        return origin != null && origin.StorageType == StorageType.Integer && origin.AsInteger() == 1;
    };
    var placed = new List<Tuple<Element, Reference, Plane, string>>();
    var seen = new HashSet<ElementId>();
    foreach (var p in wantedPlanes)
    {
        if (seen.Contains(p.Item1.Id)) continue;
        var together = wantedPlanes.Where(q => Math.Abs(Math.Abs(q.Item3.Normal.DotProduct(p.Item3.Normal)) - 1) < square
            && Math.Abs(off(p.Item3, q.Item3.Origin)) < exactly).ToList();
        foreach (var q in together) seen.Add(q.Item1.Id);
        if (together.Count == 1) { placed.Add(p); continue; }
        var movable = together.Where(q => !fixedOrigin(q.Item1)).ToList();
        if (movable.Count != 1)
            problems.Add(string.Join(" and ", together.Select(q => "\"" + q.Item4 + "\"")) + " coincide, and nothing "
                + "says which a line on them should follow - both locked, a label moving one apart would leave the line "
                + "held by both. Name only one of them, or move one apart first.");
        else
        {
            placed.Add(movable[0]);
            findings.Add(string.Join(", ", together.Where(q => q.Item1.Id != movable[0].Item1.Id).Select(q => "\"" + q.Item4 + "\""))
                + " coincide with \"" + movable[0].Item4 + "\" and define the origin - only \"" + movable[0].Item4
                + "\" is locked to.");
        }
    }
    wantedPlanes = placed;

    Func<Curve, int, string> writtenEnd = (curve, i) =>
    {
        try
        {
            var r = curve.GetEndPointReference(i);
            return r == null ? null : r.ConvertToStableRepresentation(doc);
        }
        catch (Exception) { return null; }
    };
    Func<Curve, string> writtenLine = curve =>
    {
        try { return curve.Reference == null ? null : curve.Reference.ConvertToStableRepresentation(doc); }
        catch (Exception) { return null; }
    };

    if (problems.Count == 0)
    {
        // ALONG first, so a region's corner on a line already locked along a
        // plane is not locked to that plane a second time.
        // (sketch id, corner, plane id) already held.
        var held = new List<Tuple<ElementId, XYZ, ElementId>>();
        Func<Sketch, XYZ, Element, bool> isHeld = (sk, point, plane) =>
            held.Any(h => h.Item1 == sk.Id && h.Item3 == plane.Id && h.Item2.IsAlmostEqualTo(point, halfMillimetre));

        var planeHits = wantedPlanes.ToDictionary(p => p.Item4, p => false);
        var planeSquare = wantedPlanes.ToDictionary(p => p.Item4, p => false);
        var near = wantedPlanes.ToDictionary(p => p.Item4, p => new List<Tuple<double, string>>());
        // A line in a view where the plane is NOT seen edge on, though the line
        // touches the plane - it cannot be locked there, and leaving it free
        // while the rest is locked would answer for less than was asked.
        var unseen = wantedPlanes.ToDictionary(p => p.Item4, p => new List<string>());

        foreach (var p in wantedPlanes)
            foreach (var piece in pieces)
            {
                if (Math.Abs(p.Item3.Normal.DotProduct(piece.Item2.ViewDirection)) > square)
                {
                    var touches = piece.Item3.IsBound
                        && (Math.Abs(off(p.Item3, piece.Item3.GetEndPoint(0))) < exactly
                            || Math.Abs(off(p.Item3, piece.Item3.GetEndPoint(1))) < exactly);
                    var centreOn = piece.Item3 is Arc && Math.Abs(off(p.Item3, ((Arc)piece.Item3).Center)) < exactly;
                    if (touches || centreOn)
                        unseen[p.Item4].Add(piece.Item1 + " (in " + piece.Item2.Name + ")");
                    continue;
                }
                planeSquare[p.Item4] = true;
                var line = piece.Item3 as Line;
                if (line == null || Math.Abs(line.Direction.DotProduct(p.Item3.Normal)) > square) continue;
                var gap = Math.Max(Math.Abs(off(p.Item3, line.GetEndPoint(0))), Math.Abs(off(p.Item3, line.GetEndPoint(1))));
                if (gap >= exactly) continue;
                planeHits[p.Item4] = true;
                var written = writtenLine(piece.Item3);
                if (written == null)
                {
                    problems.Add("Revit gives no reference for " + piece.Item1 + ", so it cannot be locked along \""
                        + p.Item4 + "\".");
                    continue;
                }
                jobs.Add(Tuple.Create(p, piece.Item2, piece.Item1 + " along", written, piece.Item4, -1,
                    new List<ElementId> { piece.Item4.Id }));
                if (piece.Item5 != null)
                {
                    held.Add(Tuple.Create(piece.Item5.Id, line.GetEndPoint(0), p.Item1.Id));
                    held.Add(Tuple.Create(piece.Item5.Id, line.GetEndPoint(1), p.Item1.Id));
                }
            }

        foreach (var piece in pieces)
            for (var i = 0; i < 2 && piece.Item3.IsBound; i++)
            {
                var point = piece.Item3.GetEndPoint(i);
                var onAny = false;
                foreach (var p in wantedPlanes)
                {
                    if (Math.Abs(p.Item3.Normal.DotProduct(piece.Item2.ViewDirection)) > square) continue;
                    var gap = Math.Abs(off(p.Item3, point));
                    var line = piece.Item3 as Line;
                    var along = line != null && Math.Abs(line.Direction.DotProduct(p.Item3.Normal)) <= square;
                    if (gap >= exactly)
                    {
                        if (!along) near[p.Item4].Add(Tuple.Create(gap, "an end of " + piece.Item1 + " " + fineMm(gap)
                            + " mm off" + (gap < halfMillimetre ? " (closer than half a millimetre - a formula's remainder?)" : "")));
                        continue;
                    }
                    onAny = true;
                    // A line lying along the plane is locked ALONG it above,
                    // never at its ends.
                    if (along) continue;
                    planeHits[p.Item4] = true;
                    if (piece.Item5 != null && isHeld(piece.Item5, point, p.Item1)) continue;
                    var written = writtenEnd(piece.Item3, i);
                    if (written == null)
                    {
                        problems.Add("Revit gives no reference for the end " + at(point) + " of " + piece.Item1
                            + ", so it cannot be locked to \"" + p.Item4 + "\".");
                        continue;
                    }
                    // Every drawn line of the same sketch through this corner -
                    // a lock already on any of them holds the corner.
                    var through = piece.Item5 == null ? new List<ElementId> { piece.Item4.Id }
                        : pieces.Where(q => q.Item5 != null && q.Item5.Id == piece.Item5.Id
                                && (q.Item3.GetEndPoint(0).IsAlmostEqualTo(point, halfMillimetre)
                                    || q.Item3.GetEndPoint(1).IsAlmostEqualTo(point, halfMillimetre)))
                            .Select(q => q.Item4.Id).Distinct().ToList();
                    jobs.Add(Tuple.Create(p, piece.Item2, (piece.Item5 == null ? "the end " + at(point) + " of " + piece.Item1
                        : "the region's corner " + at(point)), written, piece.Item4, i, through));
                    if (piece.Item5 != null) held.Add(Tuple.Create(piece.Item5.Id, point, p.Item1.Id));
                }
                // A region's corner is two edges' ends: counted once.
                if (!onAny && (piece.Item5 == null || !freeCorners.Any(c => c.Item1 == piece.Item5.Id
                        && c.Item2.IsAlmostEqualTo(point, halfMillimetre))))
                {
                    freeEnds++;
                    if (piece.Item5 != null) freeCorners.Add(Tuple.Create(piece.Item5.Id, point));
                }
            }

        // VERSION 3: AN ARC'S OR A CIRCLE'S CENTRE on a plane named, locked once.
        foreach (var piece in pieces.Where(q => q.Item3 is Arc && q.Item5 == null))
        {
            var arc = (Arc)piece.Item3;
            foreach (var p in wantedPlanes)
            {
                if (Math.Abs(p.Item3.Normal.DotProduct(piece.Item2.ViewDirection)) > square) continue;
                var gap = Math.Abs(off(p.Item3, arc.Center));
                if (gap >= exactly)
                {
                    near[p.Item4].Add(Tuple.Create(gap, "the centre of " + piece.Item1 + " " + fineMm(gap) + " mm off"));
                    continue;
                }
                planeHits[p.Item4] = true;
                Reference centre = null;
                try { centre = piece.Item4.CenterPointReference; } catch (Exception) { centre = null; }
                if (centre == null)
                {
                    // A hidden centre mark gives no centre reference: switched on.
                    var mark = piece.Item4.get_Parameter(BuiltInParameter.ARC_CENTER_MARK);
                    if (mark != null && !mark.IsReadOnly && mark.AsInteger() == 0 && mark.Set(1))
                    {
                        doc.Regenerate();
                        centreMarks++;
                        try { centre = piece.Item4.CenterPointReference; } catch (Exception) { centre = null; }
                    }
                }
                string writtenCentre = null;
                try { writtenCentre = centre == null ? null : centre.ConvertToStableRepresentation(doc); }
                catch (Exception) { writtenCentre = null; }
                if (writtenCentre == null)
                {
                    problems.Add("Revit gives no centre reference for " + piece.Item1 + ", so its centre cannot be locked "
                        + "to \"" + p.Item4 + "\" - tick Center Mark Visible in its Properties and ask again.");
                    continue;
                }
                jobs.Add(Tuple.Create(p, piece.Item2, "the centre of " + piece.Item1, writtenCentre, piece.Item4, -2,
                    new List<ElementId> { piece.Item4.Id }));
            }
        }

        foreach (var p in wantedPlanes)
        {
            if (!planeSquare[p.Item4])
                problems.Add("\"" + p.Item4 + "\" is not seen edge on in the view the lines are in, so nothing drawn "
                    + "there can be aligned to it.");
            else if (unseen[p.Item4].Count > 0)
                problems.Add("\"" + p.Item4 + "\" touches " + string.Join("; ", unseen[p.Item4].Distinct().Take(4))
                    + ", but is not seen edge on in that view, so it cannot be locked there - and the rest is not locked "
                    + "without it. Lock the lines of each view in a call of their own, or leave \"" + p.Item4 + "\" out.");
            else if (!planeHits[p.Item4])
                problems.Add("Nothing lies along \"" + p.Item4 + "\" and nothing ends on it. " + (near[p.Item4].Count == 0
                    ? "No line end comes near it." : "Nearest: " + string.Join("; ", near[p.Item4].OrderBy(n => n.Item1)
                        .Select(n => n.Item2).Distinct().Take(6)) + ".")
                    + " A lock never moves what it locks - move the plane, or the line, onto the other first.");
        }
        if (problems.Count == 0 && jobs.Count == 0)
            problems.Add("Everything on the planes named is already held by another lock in its sketch - nothing to lock.");
    }
    if (problems.Count > 0) refused = "Nothing was locked. " + string.Join(" ", problems);
    else if (regions > 0)
        findings.Add("A filled region's corners are locked once per plane: its lines are joined there, so the corner "
            + "carries both. Whether Revit keeps them joined as one line moves is not yet proved.");
}

if (refused == null)
{
    // A LOCK ALREADY THERE is said and skipped: Revit refuses a second
    // alignment of the same two (LABEL_FAMILY_RADIUS met it on a re-run), and one
    // refusal would roll back the new locks with it. An END lock and an ALONG
    // lock of one line to one plane cannot both be asked - a line along a plane
    // is never locked at its ends to it - so the plane and the line say which.
    // Only locks made BEFORE this call count: an ARC with both ends on one
    // crossing plane asks two locks of the same arc to the same plane, and the
    // first, made here, must not stand in for the second. (An arc that had one
    // end locked by hand before and not the other is still taken as locked -
    // the plane and the arc do not say which end; said in row 5b-1493.)
    var earlier = new HashSet<ElementId>(new FilteredElementCollector(doc).OfClass(typeof(Dimension)).ToElementIds());
    Func<ElementId, List<ElementId>, bool> alreadyLocked = (planeId, curveIds) =>
        new FilteredElementCollector(doc).OfClass(typeof(Dimension)).Cast<Dimension>().Any(d =>
        {
            try
            {
                if (!earlier.Contains(d.Id) || !d.IsLocked) return false;
                var ids = d.References.Cast<Reference>().Select(r => r.ElementId).ToList();
                return ids.Contains(planeId) && curveIds.Any(ids.Contains);
            }
            catch (Exception) { return false; }
        });
    var skipped = new List<string>();

    // Every line's ends before, to read back after.
    // A whole circle (version 3) has no ends: its centre stands for both.
    Func<Curve, int, XYZ> endOrCentre = (c, i) => c.IsBound ? c.GetEndPoint(i) : ((Arc)c).Center;
    var before = pieces.Select(p => Tuple.Create(p.Item1, p.Item4, endOrCentre(p.Item3, 0), endOrCentre(p.Item3, 1))).ToList();

    foreach (var job in jobs)
    {
        var p = job.Item1;
        if (alreadyLocked(p.Item1.Id, job.Item7))
        {
            skipped.Add(job.Item3 + " to \"" + p.Item4 + "\"");
            continue;
        }
        Reference reference = null;
        try { reference = Reference.ParseFromStableRepresentation(doc, job.Item4); } catch (Exception) { reference = null; }
        if (reference == null)
            throw new InvalidOperationException("Revit no longer reads back " + job.Item3 + "'s reference after the locks "
                + "before it. NOTHING from this call was kept.");

        Dimension alignment = null;
        try { alignment = doc.FamilyCreate.NewAlignment(job.Item2, p.Item2, reference); }
        catch (Exception first)
        {
            // Asked again with the reference read straight off the drawn line,
            // the other of the two ways to hold it.
            Reference again = null;
            try
            {
                var curve = job.Item5.GeometryCurve;
                again = job.Item6 == -2 ? job.Item5.CenterPointReference
                    : curve == null ? null : job.Item6 < 0 ? curve.Reference : curve.GetEndPointReference(job.Item6);
            }
            catch (Exception) { again = null; }
            if (again == null)
                throw new InvalidOperationException("Revit would not lock " + job.Item3 + " to \"" + p.Item4 + "\", in "
                    + job.Item2.Name + ": " + first.Message + " NOTHING from this call was kept.");
            try { alignment = doc.FamilyCreate.NewAlignment(job.Item2, p.Item2, again); }
            catch (Exception second)
            {
                throw new InvalidOperationException("Revit would not lock " + job.Item3 + " to \"" + p.Item4 + "\", in "
                    + job.Item2.Name + ": " + first.Message + " (and again with the reference read off the drawn line: "
                    + second.Message + ") NOTHING from this call was kept.");
            }
            findings.Add("Revit took " + job.Item3 + " only with the reference read off the drawn line, not from its "
                + "written form.");
        }
        if (alignment == null)
            throw new InvalidOperationException("Revit made no alignment for " + job.Item3 + " to \"" + p.Item4
                + "\". NOTHING from this call was kept.");
        if (!alignment.IsLocked) alignment.IsLocked = true;
        doc.Regenerate();
        if (!alignment.IsValidObject)
            throw new InvalidOperationException("Revit removed the alignment of " + job.Item3 + " to \"" + p.Item4
                + "\" when the family regenerated - it could not hold it. NOTHING from this call was kept.");
        if (!alignment.IsLocked)
            throw new InvalidOperationException("The alignment of " + job.Item3 + " to \"" + p.Item4 + "\" reads back "
                + "unlocked. NOTHING from this call was kept.");
        locked.Add(job.Item3 + " to \"" + p.Item4 + "\" (in " + job.Item2.Name + ")");
    }

    // READ BACK: every line still there, its ends where they were.
    var report = new List<string>();
    foreach (var b in before)
    {
        if (!b.Item2.IsValidObject)
            throw new InvalidOperationException("Locking removed " + b.Item1 + ". NOTHING from this call was kept.");
        var curve = b.Item2.GeometryCurve;
        if (curve == null)
            throw new InvalidOperationException(b.Item1 + " has no curve to read back after the locks. NOTHING from this "
                + "call was kept.");
        var a = endOrCentre(curve, 0);
        var z = endOrCentre(curve, 1);
        var same = (a.IsAlmostEqualTo(b.Item3, halfMillimetre) && z.IsAlmostEqualTo(b.Item4, halfMillimetre))
            || (a.IsAlmostEqualTo(b.Item4, halfMillimetre) && z.IsAlmostEqualTo(b.Item3, halfMillimetre));
        if (!same)
            throw new InvalidOperationException("Locking moved " + b.Item1 + ": it now runs " + at(a) + " to " + at(z)
                + ". A lock never moves what it locks. NOTHING from this call was kept.");
        report.Add(at(a) + " to " + at(z));
    }
    ends = string.Join("; ", report.Distinct());

    if (locked.Count == 0 && skipped.Count > 0)
        findings.Add("Every lock asked for was already there - nothing new was made.");
    findings.Add("Locked " + locked.Count + " line(s) and end(s)" + (locked.Count == 0 ? "." : ": "
        + string.Join("; ", locked) + "."));
    if (skipped.Count > 0)
        findings.Add("Already locked, left as it was: " + string.Join("; ", skipped) + ".");
    if (centreMarks > 0)
        findings.Add("Center Mark Visible was switched on for " + centreMarks + " arc(s) - Revit gives no centre to lock "
            + "while the mark is hidden. Untick it in Properties afterwards if it should not show.");
    if (freeEnds > 0)
        findings.Add(freeEnds + " line end(s) lie on none of the planes named. Each stays where it is when the planes "
            + "move, unless the line through it is locked along a plane, or a region's corner carries it.");
    findings.Add("Read back - every line runs: " + ends + ".");
    findings.Add("Locked is not yet PROVED to follow the planes. Change the length in Family Types and run this again: "
        + "every lock is said as already there, and the ends read back where the planes now are.");
}

if (refused != null) findings.Add(refused);
