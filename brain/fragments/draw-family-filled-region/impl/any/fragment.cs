// NOT STANDALONE. Assumes `doc`, `workPlane`, `shapes` and `regionType` are in
// scope; leaves `regionId`, `drawn`, `notAFamily`, `refused` and `findings`
// behind.
//
// VERSION 2 (2026-11-01) - CREATE_FILLED_REGION MERGED IN, on the owner's
// instruction ("make sure there is no duplicate tools"). One tool for a filled
// or masking region, in a PROJECT'S VIEW as well as inside the family being
// edited. What that card had that this lacked:
//
//   A PROJECT VIEW. In a project, `workPlane` names the view to draw in, as
//   the Project Browser shows it or written "FloorPlan: Level 1" - a plan, a
//   section, an elevation, a detail, a drafting view, a legend or a sheet. A
//   view that takes no annotation - a 3D view, a schedule - is refused with
//   the reason rather than letting Revit throw something obscure, and a
//   template is refused too.
//
//   IT EXISTS IN ONE VIEW AND NOWHERE ELSE, and the answer says so every
//   time: a filled region is ANNOTATION - in no other view, not in the model,
//   in no schedule. Right for a markup, wrong for anybody who thinks they have
//   modelled something.
//
//   A VIEW AT AN ANGLE - a section cut off the grid - is taken too, in a
//   project: its shapes are read in millimetres along the view's RIGHT and UP,
//   from the point of its plane over the project origin, and the answer says
//   so. CREATE_FILLED_REGION took points in any view's plane; a view square to
//   the grid still reads model coordinates, as a family's view does.
//
//   Its boundary - XYZ points in internal feet, closed back to the first - is
//   this card's shape language in millimetres here; the masking region,
//   arriving at 2024, works in a project the same way. `notAFamily` now says
//   which kind of document was drawn in, and is no longer a refusal.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16) and does not open one.
//
// A FILLED OR MASKING REGION INSIDE A FAMILY - the solid patch of a detail
// item's cut steel, the hatched insulation of a line-based detail, the white
// mask a symbol hides what is under it with, the solid fill of a plan symbol in
// a model family. The Family Editor's Filled Region and Masking Region.
//
// TWO KINDS OF FAMILY, TWO CALLS, AND THE RELEASE DECIDES WHAT EXISTS:
//   a 2D family - a detail item, an annotation, a profile, a title block - draws
//   in its VIEW, by the view's name, on every release 2020 to 2027;
//   a 3D model family draws on a level or a named reference plane, and Revit
//   has a call for that only from 2023;
//   a MASKING region has a call of its own only from 2024, both kinds.
// Each is found on the running Revit by its own signature; a release without
// it is refused by name, never imitated.
//
// THE SAME SHAPE LANGUAGE AS THE FORM TOOLS, millimetres in the plane's own
// two model coordinates - X,Y on a level, a horizontal plane or a plan view.
// Closed loops only, `|` between them: "circle CX,CY R", "rect X1,Y1 X2,Y2",
// "polygon CX,CY R N", or corners "X,Y; X,Y; arc MX,MY X,Y" closed back to the
// first. A loop inside another is a hole; Revit decides by where they lie.
//
// THE TYPE IS NAMED - "Solid Black", or the family's own name for a hatch - or
// "masking". A name the family does not hold is refused with the ones it does.
//
// READ BACK, ALL OR NOTHING: the region, its loops, its type and whether it is
// masking are read again; one that does not read as asked fails the call, and
// the host rolls the whole call back.

// VERSION 3 (2026-12-20, FRAGMENT-ISSUES 5b-2313) - A SMALL ARC IS AN ARC.
// Measured 2026-12-20 on Revit 2024, a title block family's "Sheet" view: the
// loop "1060,100; arc 1060.5,100.5 1061,100; arc 1060.5,99.5 1060,100" - two
// semicircles of radius 0.5 mm, 1.57 mm long each - and "circle 1070,100 0.4"
// were refused as "not an arc", because version 2 refused an arc whenever ANY
// TWO of its three points were closer than Revit's shortest curve (0.78 mm).
// That is not Revit's rule. Revit's Arc.Create(end0, end1, pointOnArc) says it
// refuses: two of the points coincident, "cannot create an arc" (the three in
// a line), and a curve shorter than ShortCurveTolerance (the RevitAPI XML,
// 2020 and 2024 alike). So an arc is refused here when its LENGTH is under
// Revit's shortest curve, two of its points are within Revit's vertex
// tolerance (Application.VertexTolerance - "two points within this distance
// are considered coincident"), or its middle point is within that tolerance
// of the line through its ends. A straight side keeps version 2's rule. The
// "encloses no area" test is measured against the vertex tolerance too, so a
// loop a millimetre across is not refused for being small. And a curve Revit
// still will not make is CAUGHT, before anything is drawn: the loop and
// Revit's own words come back in `refused`, never a half-drawn region. See
// "THE ARC RULE" below.

// VERSION 5 (2026-12-26, FRAGMENT-ISSUES 5b-2360) - A LAST CORNER TAKEN TO THE
// FIRST IS SAID. A loop whose last corner lies within Revit's shortest curve of
// the first was closed onto it without a word, an arc before it drawn otherwise
// than written. The same shape is drawn; the answer and any refusal now say it,
// with where it was written and how far. Nothing is said within the vertex
// tolerance, where Revit itself reads the two points as one.

var findings = new List<string>();
var regionId = "";
var drawn = "";
var notAFamily = false;
string refused = null;

// ---- RUN WITHOUT REVIT: begin (tests/test_region_small_arcs.py compiles the
// text between these markers, as it is, with no Revit type in it.)
var invariant = System.Globalization.CultureInfo.InvariantCulture;
Func<double, string> mm = feet => Math.Round(feet * 304.8, 2).ToString(invariant);
Func<double, string> plain = value => Math.Round(value, 2).ToString(invariant);
Func<string, string> squash = text =>
    new string((text ?? "").ToLowerInvariant().Where(c => char.IsLetterOrDigit(c)).ToArray());
// ---- RUN WITHOUT REVIT: end

// Which world axis a direction lies along: 0 X, 1 Y, 2 Z, -1 none of them.
Func<XYZ, int> axisOf = n =>
    n == null ? -1 : Math.Abs(n.X) > 0.9999 ? 0 : Math.Abs(n.Y) > 0.9999 ? 1 : Math.Abs(n.Z) > 0.9999 ? 2 : -1;
Func<XYZ, int, double> along = (point, index) => index == 0 ? point.X : index == 1 ? point.Y : point.Z;
// The two model coordinates a shape is written in, per axis the plane faces.
var inPlane = new[] { new[] { 1, 2 }, new[] { 0, 2 }, new[] { 0, 1 } };


Func<ReferencePlane, string> ownName = rp =>
{
    var named = rp.get_Parameter(BuiltInParameter.DATUM_TEXT);
    var text = named == null ? null : named.AsString();
    return string.IsNullOrEmpty(text) ? "" : text;
};

// Revit's own shortest curve, in millimetres - a segment shorter is refused by
// Revit with a message nobody can place, so it is refused here by name.
var shortest = doc.Application.ShortCurveTolerance * 304.8;
// VERSION 3: Revit's vertex tolerance, in millimetres - "two points within
// this distance are considered coincident" (the RevitAPI XML). About 0.16 mm;
// read from the running Revit, never typed.
var vertex = doc.Application.VertexTolerance * 304.8;

// ---- RUN WITHOUT REVIT: begin
Func<string, double?> number = text =>
{
    double value;
    if (!double.TryParse((text ?? "").Trim(), System.Globalization.NumberStyles.Float, invariant, out value))
        return null;
    if (double.IsNaN(value) || double.IsInfinity(value)) return null;
    return value;
};

Func<string, double[]> pair = text =>
{
    var parts = (text ?? "").Split(',');
    if (parts.Length != 2) return null;
    var first = number(parts[0]);
    var second = number(parts[1]);
    return first.HasValue && second.HasValue ? new[] { first.Value, second.Value } : null;
};

var problems = new List<string>();

// THE ARC RULE (version 3, row 5b-2313). Revit's Arc.Create(end0, end1,
// pointOnArc) refuses an arc whose points coincide, one it "cannot create" -
// the three in a line - and one shorter than its shortest curve. Those three,
// in that order, and nothing stricter: a semicircle of radius 0.5 mm is 1.57
// mm long, and Revit draws it.
//
// VERSION 4 (2026-12-26, row 5b-2339, issue #2121): "in a line" is measured as
// version 2 measured it. Version 3 asked how far the middle point lies off the
// line, so a very flat arc - 1 m across, 0.1 mm high - that version 2 drew was
// refused. tests/test_small_arcs_shapes.py holds this text alike in every card
// with it.
//
// The arc's LENGTH, in millimetres, from its three points - the radius of the
// one circle through them times the angle swept from the start, through the
// middle point, to the end. NaN when no circle passes through them.
Func<double[], double> arcLength = s =>
{
    var bx = s[3] - s[1]; var by = s[4] - s[2];
    var cx = s[5] - s[1]; var cy = s[6] - s[2];
    var d = 2 * (bx * cy - by * cx);
    if (Math.Abs(d) < 1e-12) return double.NaN;
    var b2 = bx * bx + by * by;
    var c2 = cx * cx + cy * cy;
    var ox = (cy * b2 - by * c2) / d;
    var oy = (bx * c2 - cx * b2) / d;
    var radius = Math.Sqrt(ox * ox + oy * oy);
    Func<double, double> turn = t =>
    {
        t = t % (2 * Math.PI);
        return t < 0 ? t + 2 * Math.PI : t;
    };
    var start = Math.Atan2(-oy, -ox);
    var toEnd = turn(Math.Atan2(cy - oy, cx - ox) - start);
    var toMiddle = turn(Math.Atan2(by - oy, bx - ox) - start);
    return radius * (toMiddle < toEnd ? toEnd : 2 * Math.PI - toEnd);
};

// Why Revit would refuse this arc, in plain words - or null when it would not.
Func<double[], string> arcRefusal = s =>
{
    Func<double, double, double, double, double> apart = (x0, y0, x1, y1) =>
        Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
    var startToMiddle = apart(s[1], s[2], s[3], s[4]);
    var middleToEnd = apart(s[3], s[4], s[5], s[6]);
    var startToEnd = apart(s[1], s[2], s[5], s[6]);
    if (startToMiddle < vertex || middleToEnd < vertex || startToEnd < vertex)
        return "two of its three points are closer together than Revit's vertex tolerance, " + plain(vertex)
            + " mm, so Revit reads them as one point";
    var crossing = Math.Abs((s[3] - s[1]) * (s[6] - s[2]) - (s[4] - s[2]) * (s[5] - s[1]));
    var length = arcLength(s);
    if (crossing < 1e-6 * startToMiddle * startToEnd || double.IsNaN(length))
        return "its three points are in a line, so it is a straight line, not an arc";
    if (length < shortest)
        return "it is " + plain(length) + " mm long, shorter than Revit's shortest curve, " + plain(shortest) + " mm";
    return null;
};

// CLOSED BACK TO THE FIRST CORNER - by a straight side when the last corner is not
// already there, by taking it there when it is nearer than Revit's shortest line,
// which no side can span. That moves the end of the last piece, so it is SAID, in
// the answer and in any refusal that follows from it: back come the words, or "".
// The words are CREATE_FAMILY_FREEFORM_SOLID version 3's (row 5b-2360).
Func<List<double[]>, double[], double[], string> closeLoop = (pieces, at, first) =>
{
    var gap = Math.Sqrt((at[0] - first[0]) * (at[0] - first[0]) + (at[1] - first[1]) * (at[1] - first[1]));
    if (gap >= shortest) { pieces.Add(new[] { 0.0, at[0], at[1], 0, 0, first[0], first[1] }); return ""; }
    if (pieces.Count == 0) return "";
    pieces[pieces.Count - 1][5] = first[0];
    pieces[pieces.Count - 1][6] = first[1];
    if (gap <= vertex) return "";
    return " Its last end was written at " + at[0].ToString("0.###", invariant) + "," + at[1].ToString("0.###", invariant)
        + ", " + gap.ToString("0.###", invariant) + " mm from the first corner - too near for a side between them, Revit's "
        + "shortest being " + plain(shortest) + " mm - so it was taken to the first corner.";
};
// Each end taken to its first corner, named, for the answer.
var movedEnds = new List<string>();

// ONE LOOP, as segments {kind, u0, v0, um, vm, u1, v1} in millimetres - kind 0
// a straight line, 1 an arc through (um, vm). Null, with the reason added to
// `problems`, when the text is not a closed loop.
Func<string, string, List<double[]>> loopOf = (text, where) =>
{
    var said = System.Text.RegularExpressions.Regex.Replace((text ?? "").Trim(), @"\s*,\s*", ",");
    var words = said.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
    var head = words.Length == 0 ? "" : words[0].ToLowerInvariant();
    var segments = new List<double[]>();
    var closed = "";

    if (head == "circle")
    {
        var centre = words.Length == 3 ? pair(words[1]) : null;
        var radius = words.Length == 3 ? number(words[2]) : null;
        if (centre == null || !radius.HasValue || radius.Value <= 0)
        {
            problems.Add(where + " is not a circle written \"circle CX,CY R\" - its centre, then its radius in "
                + "millimetres, as in \"circle 0,0 150\". It reads \"" + said + "\".");
            return null;
        }
        var r = radius.Value;
        // TWO HALVES, NEVER ONE CLOSED CURVE. A blend and a swept blend refuse a
        // loop of one curve outright, and an extrusion splits it in two anyway.
        segments.Add(new[] { 1.0, centre[0] + r, centre[1], centre[0], centre[1] + r, centre[0] - r, centre[1] });
        segments.Add(new[] { 1.0, centre[0] - r, centre[1], centre[0], centre[1] - r, centre[0] + r, centre[1] });
    }
    else if (head == "rect")
    {
        var a = words.Length == 3 ? pair(words[1]) : null;
        var b = words.Length == 3 ? pair(words[2]) : null;
        if (a == null || b == null)
        {
            problems.Add(where + " is not a rectangle written \"rect X1,Y1 X2,Y2\" - two opposite corners, as in "
                + "\"rect -300,-200 300,200\". It reads \"" + said + "\".");
            return null;
        }
        segments.Add(new[] { 0.0, a[0], a[1], 0, 0, b[0], a[1] });
        segments.Add(new[] { 0.0, b[0], a[1], 0, 0, b[0], b[1] });
        segments.Add(new[] { 0.0, b[0], b[1], 0, 0, a[0], b[1] });
        segments.Add(new[] { 0.0, a[0], b[1], 0, 0, a[0], a[1] });
    }
    else if (head == "polygon")
    {
        var centre = words.Length == 4 ? pair(words[1]) : null;
        var radius = words.Length == 4 ? number(words[2]) : null;
        var sides = words.Length == 4 ? number(words[3]) : null;
        if (centre == null || !radius.HasValue || radius.Value <= 0 || !sides.HasValue
            || sides.Value != Math.Floor(sides.Value) || sides.Value < 3 || sides.Value > 64)
        {
            problems.Add(where + " is not a regular polygon written \"polygon CX,CY R N\" - its centre, the radius "
                + "to a corner and 3 to 64 sides, as in \"polygon 0,0 100 6\". It reads \"" + said + "\".");
            return null;
        }
        var n = (int)sides.Value;
        for (var k = 0; k < n; k++)
        {
            var a0 = 2 * Math.PI * k / n;
            var a1 = 2 * Math.PI * (k + 1) / n;
            segments.Add(new[] { 0.0,
                centre[0] + radius.Value * Math.Cos(a0), centre[1] + radius.Value * Math.Sin(a0), 0, 0,
                centre[0] + radius.Value * Math.Cos(a1), centre[1] + radius.Value * Math.Sin(a1) });
        }
    }
    else
    {
        var items = said.Split(';').Select(s => s.Trim()).Where(s => s.Length > 0).ToList();
        var first = items.Count == 0 ? null : pair(items[0]);
        if (first == null)
        {
            problems.Add(where + " does not start with a corner \"X,Y\". A loop is \"circle ...\", \"rect ...\", "
                + "\"polygon ...\" or corners with semicolons between, as in \"0,0; 600,0; 600,300; 0,300\". It "
                + "reads \"" + said + "\".");
            return null;
        }
        var at = first;
        foreach (var item in items.Skip(1))
        {
            var parts = item.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length > 0 && parts[0].ToLowerInvariant() == "arc")
            {
                var through = parts.Length == 3 ? pair(parts[1]) : null;
                var end = parts.Length == 3 ? pair(parts[2]) : null;
                if (through == null || end == null)
                {
                    problems.Add(where + ": \"" + item + "\" is not an arc written \"arc MX,MY X,Y\" - a point "
                        + "the arc passes through, then where it ends.");
                    return null;
                }
                segments.Add(new[] { 1.0, at[0], at[1], through[0], through[1], end[0], end[1] });
                at = end;
            }
            else
            {
                var next = parts.Length == 1 ? pair(parts[0]) : null;
                if (next == null)
                {
                    problems.Add(where + ": \"" + item + "\" is neither a corner \"X,Y\" nor an arc \"arc MX,MY X,Y\".");
                    return null;
                }
                segments.Add(new[] { 0.0, at[0], at[1], 0, 0, next[0], next[1] });
                at = next;
            }
        }
        closed = closeLoop(segments, at, first);
    }

    if (segments.Count < 2 || (segments.Count < 3 && segments.All(s => s[0] == 0.0)))
    {
        problems.Add(where + " has " + segments.Count + " side(s) - a closed loop needs at least three straight "
            + "sides, or an arc and one more side." + closed);
        return null;
    }

    foreach (var s in segments)
    {
        var chord = Math.Sqrt(Math.Pow(s[5] - s[1], 2) + Math.Pow(s[6] - s[2], 2));
        if (s[0] == 0.0 && chord < shortest)
        {
            problems.Add(where + " has a side from " + plain(s[1]) + "," + plain(s[2]) + " to " + plain(s[5]) + ","
                + plain(s[6]) + " shorter than Revit's shortest line, " + plain(shortest) + " mm." + closed);
            return null;
        }
        if (s[0] == 1.0)
        {
            // VERSION 3: Revit's own three reasons, and nothing stricter.
            var why = arcRefusal(s);
            if (why != null)
            {
                problems.Add(where + " has an arc from " + plain(s[1]) + "," + plain(s[2]) + " through "
                    + plain(s[3]) + "," + plain(s[4]) + " to " + plain(s[5]) + "," + plain(s[6]) + " that Revit "
                    + "would not draw - " + why + "." + closed);
                return null;
            }
        }
    }

    // A LOOP WITH NO AREA - every corner on one line - is refused here rather
    // than by Revit. The corners and each arc's middle point are enough to tell.
    var ring = new List<double[]>();
    foreach (var s in segments)
    {
        ring.Add(new[] { s[1], s[2] });
        if (s[0] == 1.0) ring.Add(new[] { s[3], s[4] });
    }
    var area = 0.0;
    for (var i = 0; i < ring.Count; i++)
    {
        var p = ring[i];
        var q = ring[(i + 1) % ring.Count];
        area += p[0] * q[1] - q[0] * p[1];
    }
    // VERSION 3: "no area" means its corners are no farther off one line than
    // Revit's vertex tolerance - the area under the loop's widest span times
    // that tolerance - OR under version 2's square of the shortest curve,
    // whichever is SMALLER, so nothing version 2 drew is refused now. Version
    // 2's square alone, 0.61 mm2, refused a loop of two 0.5 mm semicircles
    // (0.5 mm2 through its four points); the span rule alone would refuse a
    // long thin wedge version 2 drew ("0,0; 5,0; 2.5,0.3", 0.75 mm2).
    var span = 0.0;
    foreach (var p in ring)
        foreach (var q in ring)
            span = Math.Max(span, Math.Sqrt((q[0] - p[0]) * (q[0] - p[0]) + (q[1] - p[1]) * (q[1] - p[1])));
    if (Math.Abs(area) / 2 < Math.Min(vertex * span, shortest * shortest))
    {
        // VERSION 6 (row 5b-2650): halves that cancel are not corners on one line.
        var onOneLine = ring.All(cornerA => ring.All(cornerB => Math.Abs((cornerA[0] - ring[0][0]) * (cornerB[1] - ring[0][1])
            - (cornerA[1] - ring[0][1]) * (cornerB[0] - ring[0][0])) / 2 < Math.Min(vertex * span, shortest * shortest)));
        problems.Add(where + " encloses no area - " + (onOneLine ? "its corners lie on one line."
            : "its sides cross or run back over each other, so one half cancels the other. Give the corners in order "
                + "round the shape.") + closed);
        return null;
    }
    if (closed.Length > 0) movedEnds.Add(where + ":" + closed);
    return segments;
};
// ---- RUN WITHOUT REVIT: end


// ---- the family, the place, the shapes, the type ----------------------------

var family = doc.IsFamilyDocument ? doc.OwnerFamily : null;
var category = family == null ? null : family.FamilyCategory;
Func<BuiltInCategory, bool> isCategory = bic => category != null && category.Id == new ElementId(bic);
var twoD = false;
try
{
    twoD = category != null && (category.CategoryType == CategoryType.Annotation
        || isCategory(BuiltInCategory.OST_DetailComponents) || isCategory(BuiltInCategory.OST_ProfileFamilies)
        || isCategory(BuiltInCategory.OST_TitleBlocks));
}
catch (Exception) { twoD = false; }

var masking = squash(regionType) == "masking" || squash(regionType) == "maskingregion";
View view = null;
Tuple<Element, int, double, string> plane = null;
FilledRegionType fillType = null;
var loops = new List<List<double[]>>();
System.Reflection.MethodInfo call = null;

// VERSION 2: A PROJECT'S VIEW TOO (from CREATE_FILLED_REGION). A project draws
// in a view, as a 2D family does.
notAFamily = !doc.IsFamilyDocument;
var inProject = notAFamily;
if (inProject) twoD = true;
{
    var said = (workPlane ?? "").Trim();
    if (twoD)
    {
        // A 2D FAMILY - OR A PROJECT - DRAWS IN A VIEW, named as the Project
        // Browser shows it, or "FloorPlan: Level 1" where two views share it.
        var views = new FilteredElementCollector(doc).OfClass(typeof(View)).Cast<View>().Where(v => !v.IsTemplate).ToList();
        var found = views.Where(v => string.Equals(v.Name, said, StringComparison.OrdinalIgnoreCase)
            || string.Equals(v.ViewType + ": " + v.Name, said, StringComparison.OrdinalIgnoreCase)).ToList();
        var whose = inProject ? "This project's views include" : "This family's views";
        // THE VIEWS THAT TAKE ANNOTATION (version 2, from CREATE_FILLED_REGION).
        Func<View, bool> takesAnnotation = candidate =>
        {
            var kind = candidate.ViewType;
            return kind == ViewType.FloorPlan || kind == ViewType.CeilingPlan || kind == ViewType.EngineeringPlan
                || kind == ViewType.AreaPlan || kind == ViewType.Section || kind == ViewType.Elevation
                || kind == ViewType.Detail || kind == ViewType.DraftingView || kind == ViewType.Legend
                || kind == ViewType.DrawingSheet;
        };
        if (said.Length == 0) problems.Add("No view was named. " + (inProject ? "Name the project view" : "This is a 2D "
            + "family - name the view") + " to draw in: " + string.Join(", ", views.Select(v => v.Name).Take(10)) + ".");
        else if (found.Count != 1)
            problems.Add((found.Count == 0 ? "No view is called \"" : "More than one view is called \"") + said + "\""
                + (found.Count == 0 ? "" : " - write it \"FloorPlan: " + said + "\" with its kind") + ". " + whose + ": "
                + (views.Count == 0 ? "none" : string.Join(", ", views.Select(v => v.Name).Take(10))) + ".");
        else if (inProject && !takesAnnotation(found[0]))
            problems.Add("'" + found[0].Name + "' (" + found[0].ViewType + ") takes no annotation - a filled region lives in "
                + "a plan, a section, an elevation, a detail, a drafting view, a legend or a sheet.");
        else if (!inProject && axisOf(found[0].ViewDirection) < 0)
            problems.Add("The view \"" + said + "\" looks at an angle; a shape here is written in model coordinates.");
        else view = found[0];
    }
    else
    {
        // A 3D FAMILY DRAWS ON A LEVEL OR A NAMED REFERENCE PLANE.
        var datums = new List<Tuple<Element, int, double, string>>();
        foreach (var rp in new FilteredElementCollector(doc).OfClass(typeof(ReferencePlane)).Cast<ReferencePlane>())
        {
            var name = ownName(rp);
            if (name.Length == 0) continue;
            var at = axisOf(rp.Normal);
            datums.Add(Tuple.Create((Element)rp, at, at < 0 ? 0.0 : along(rp.GetPlane().Origin, at), name));
        }
        foreach (var level in new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<Level>())
            datums.Add(Tuple.Create((Element)level, 2, level.Elevation, level.Name));
        var found = datums.Where(d => string.Equals(d.Item4, said, StringComparison.OrdinalIgnoreCase)).ToList();
        if (said.Length == 0) problems.Add("No work plane was named - a level or a named reference plane.");
        else if (found.Count == 0)
            problems.Add("No reference plane or level is called \"" + said + "\". This family has "
                + (datums.Count == 0 ? "no named ones."
                    : string.Join(", ", datums.Select(d => d.Item4).Distinct().OrderBy(n => n).Take(20)) + "."));
        else if (found.Count > 1) problems.Add("\"" + said + "\" names " + found.Count + " planes - rename one first.");
        else if (found[0].Item2 < 0)
            problems.Add("\"" + said + "\" is at an angle. Revit draws a region only on a plane facing left-right, "
                + "front-back or up.");
        else plane = found[0];
    }

    var texts = (shapes ?? "").Split('|').Select(p => p.Trim()).Where(p => p.Length > 0).ToList();
    if (texts.Count == 0) problems.Add("No shapes were given - closed loops, \"rect -300,-50 300,50\".");
    for (var i = 0; i < texts.Count; i++)
    {
        if (texts[i].ToLowerInvariant().StartsWith("path"))
        {
            problems.Add("Loop " + (i + 1) + " is an open path. A region is closed loops only.");
            continue;
        }
        var loop = loopOf(texts[i], texts.Count == 1 ? "The shape" : "Loop " + (i + 1));
        if (loop != null) loops.Add(loop);
    }

    // THE CALL THIS RELEASE HAS, by its own signature.
    var curveLoops = typeof(IList<CurveLoop>);
    if (masking)
        call = typeof(FilledRegion).GetMethod("CreateMaskingRegion",
            new[] { typeof(Document), twoD ? typeof(ElementId) : typeof(SketchPlane), curveLoops });
    else
    {
        var name = (regionType ?? "").Trim();
        var kinds = new FilteredElementCollector(doc).OfClass(typeof(FilledRegionType)).Cast<FilledRegionType>().ToList();
        fillType = kinds.FirstOrDefault(k => string.Equals(k.Name, name, StringComparison.OrdinalIgnoreCase));
        if (name.Length == 0 || fillType == null)
            problems.Add((name.Length == 0 ? "No region type was named." : "No filled region type is called \"" + name
                + "\" in this " + (inProject ? "project." : "family.")) + " It holds: " + (kinds.Count == 0 ? "none"
                : string.Join(", ", kinds.Select(k => k.Name).OrderBy(n => n).Take(20))) + " - or name \"masking\".");
        call = typeof(FilledRegion).GetMethod("Create",
            new[] { typeof(Document), typeof(ElementId), twoD ? typeof(ElementId) : typeof(SketchPlane), curveLoops });
    }
    // A filled region in a 3D family needs the 2023 call; a masking region the
    // 2024 one. Which is missing decides what to offer instead.
    var filledIn3D = twoD || typeof(FilledRegion).GetMethod("Create",
        new[] { typeof(Document), typeof(ElementId), typeof(SketchPlane), curveLoops }) != null;
    if (call == null && masking && filledIn3D)
        problems.Add("This Revit has no call to draw a masking region - it arrived in Revit 2024. Name a filled region "
            + "type whose Masking box is ticked instead, which hides what is behind it the same way, or draw it by "
            + "hand with Masking Region.");
    else if (call == null)
        problems.Add("This Revit has no call to draw a " + (masking ? "masking or a " : "") + "filled region in a 3D "
            + "model family - the filled region arrived in Revit 2023, the masking region in 2024. Draw the symbol's "
            + "outline with DRAW_FAMILY_SYMBOLIC_LINES, or nest a detail item.");

    if (problems.Count > 0) refused = "Nothing was drawn. " + string.Join(" ", problems);
}

// ---------------------------------------------------------------------------
// DRAW, THEN READ THE REGION BACK
// ---------------------------------------------------------------------------

// THE CURVES ARE MADE FIRST, AND A CURVE REVIT WILL NOT MAKE IS A REFUSAL
// (version 3, row 5b-2313). Line.CreateBound, Arc.Create and CurveLoop.Append
// throw when Revit will not take a curve - and they run BEFORE anything is
// drawn, so the loop and Revit's own words go into `refused`, with nothing
// half-drawn, in case Revit refuses one the rule above let through.
var boundaries = new List<CurveLoop>();
var angled = false;
if (refused == null)
{
    // A PROJECT VIEW AT AN ANGLE (version 2): read along its right and up, from
    // the point of its plane over the project origin.
    angled = twoD && axisOf(view.ViewDirection) < 0;
    var axis = angled ? 2 : twoD ? axisOf(view.ViewDirection) : plane.Item2;
    var at = angled ? 0.0 : twoD ? along(view.Origin, axis) : plane.Item3;
    var u = inPlane[axis][0];
    var v = inPlane[axis][1];
    var overOrigin = angled ? view.ViewDirection * view.Origin.DotProduct(view.ViewDirection) : XYZ.Zero;
    Func<double, double, XYZ> onPlane = (first, second) =>
    {
        if (angled)
            return overOrigin + view.RightDirection * (first / 304.8) + view.UpDirection * (second / 304.8);
        var xyz = new double[3];
        xyz[axis] = at;
        xyz[u] = first / 304.8;
        xyz[v] = second / 304.8;
        return new XYZ(xyz[0], xyz[1], xyz[2]);
    };

    for (var loopIndex = 0; loopIndex < loops.Count && refused == null; loopIndex++)
    {
        var ring = new CurveLoop();
        foreach (var s in loops[loopIndex])
        {
            var a = onPlane(s[1], s[2]);
            var b = onPlane(s[5], s[6]);
            try
            {
                ring.Append(s[0] == 0.0 ? (Curve)Line.CreateBound(a, b) : Arc.Create(a, b, onPlane(s[3], s[4])));
            }
            catch (Exception ex)
            {
                refused = "Nothing was drawn. " + (loops.Count == 1 ? "The shape" : "Loop " + (loopIndex + 1)) + " has "
                    + (s[0] == 0.0
                        ? "a side from " + plain(s[1]) + "," + plain(s[2]) + " to " + plain(s[5]) + "," + plain(s[6])
                        : "an arc from " + plain(s[1]) + "," + plain(s[2]) + " through " + plain(s[3]) + ","
                          + plain(s[4]) + " to " + plain(s[5]) + "," + plain(s[6]))
                    + " that Revit would not make: " + ex.Message;
                break;
            }
        }
        boundaries.Add(ring);
    }
}

if (refused == null)
{
    object where;
    var placeName = twoD ? "the view \"" + view.Name + "\"" : "\"" + plane.Item4 + "\"";
    if (twoD) where = view.Id;
    else
    {
        try { where = SketchPlane.Create(doc, plane.Item1.Id); }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Revit would not make a sketch plane on \"" + plane.Item4 + "\": "
                + ex.Message + " The call failed, and Heron rolls the whole call back.");
        }
    }

    FilledRegion region;
    try
    {
        var arguments = masking
            ? new object[] { doc, where, (IList<CurveLoop>)boundaries }
            : new object[] { doc, fillType.Id, where, (IList<CurveLoop>)boundaries };
        region = call.Invoke(null, arguments) as FilledRegion;
    }
    catch (System.Reflection.TargetInvocationException ex)
    {
        throw new InvalidOperationException("Revit refused the " + (masking ? "masking" : "filled") + " region on "
            + placeName + ": " + (ex.InnerException == null ? ex.Message : ex.InnerException.Message)
            + " The call failed, and Heron rolls the whole call back.");
    }
    if (region == null)
        throw new InvalidOperationException("Revit made no region on " + placeName + ". The call failed, and Heron "
            + "rolls the whole call back.");

    doc.Regenerate();

    // READ BACK: the loops, masking or not, and the type.
    var readLoops = region.GetBoundaries();
    if (readLoops == null || readLoops.Count != boundaries.Count)
        throw new InvalidOperationException("The region reads " + (readLoops == null ? 0 : readLoops.Count)
            + " loop(s), not the " + boundaries.Count + " drawn. The call failed, and Heron rolls the whole call back.");
    if (region.IsMasking != masking && (masking || !fillType.IsMasking))
        throw new InvalidOperationException("The region reads " + (region.IsMasking ? "masking" : "filled")
            + ", not what was asked. The call failed, and Heron rolls the whole call back.");
    if (!masking && region.GetTypeId() != fillType.Id)
        throw new InvalidOperationException("The region reads a different type from \"" + fillType.Name + "\". The "
            + "call failed, and Heron rolls the whole call back.");

    var length = readLoops.Sum(l => l.GetExactLength());
    regionId = region.UniqueId;
    drawn = (region.IsMasking ? "A masking" : "A filled") + " region" + (masking ? "" : " of type \"" + fillType.Name
        + "\"") + " on " + placeName + ": " + readLoops.Count + " loop(s), " + mm(length) + " mm of boundary - read "
        + "back.";
    findings.Add(drawn);
    if (movedEnds.Count > 0) findings.Add(string.Join("  ||  ", movedEnds));
    if (!twoD)
        findings.Add("In a 3D family the region shows in views parallel to \"" + plane.Item4 + "\" - a plan, for one "
            + "on a level - and never in 3D, like a symbolic line.");
    if (inProject)
    {
        // VERSION 2, from CREATE_FILLED_REGION - said every time.
        findings.Add("It is ANNOTATION: it is in no other view, not in the model, and in no schedule - a markup, not a "
            + "thing. A floor or a slab is CREATE_FLOOR.");
        if (angled)
            findings.Add("The view looks at an angle, so the shapes were read in millimetres along its right and up, from "
                + "the point of its plane over the project origin.");
    }
    else
        findings.Add("Its boundary lines take Revit's thin lines. A region only some types show is linked to a Yes/No "
            + "parameter by the button beside Visible in its Properties.");
}

if (refused != null) findings.Add(refused);
