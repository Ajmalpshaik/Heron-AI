// NOT STANDALONE. Assumes `doc`, `profiles`, `depthMm`, `path`, `axis`,
// `angleDegrees` and `solid` are in scope; leaves `formId`, `built`,
// `notAFamily`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16) and does not open one.
//
// A FORM ON LINES - in an adaptive component, a pattern-based panel or a mass,
// the Family Editor's Create Form. Built on curves that run through the
// family's points, the form follows the points: the flat glass of a panel that
// fits every cell, an adaptive fin, a lofted canopy, a two-point beam. The
// classic forms - extrusion, blend, revolve, sweep - are the other Family
// Editor's, and are not made in these families; this is the one these have.
//
// WHAT IS MADE FOLLOWS FROM WHAT IS GIVEN, so no kind is asked:
//   ONE closed profile, no depth, no path  -> a flat SURFACE filling it (a cap);
//   ONE closed profile and a depth         -> an EXTRUSION that far along its normal;
//   TWO OR MORE profiles, no path          -> a LOFT through them in the order given;
//   a PATH and one profile                 -> a SWEEP of the profile along it;
//   a PATH and two or more profiles        -> a SWEPT BLEND along it;
//   an AXIS and one profile                -> a REVOLVE about it, a full turn
//                                             or the angle given.
// A profile is curve ids, commas between - the ids DRAW_FAMILY_POINT_CURVES
// gives back - and profiles have `|` between them; a path is curve ids too.
//
// WHICH SIDE A DEPTH GOES IS A RULE, NOT THE ORDER THE LINES WERE DRAWN IN: the
// profile's normal is taken from its curves chained end to end, then turned so
// that the axis it faces most is positive - up for a profile lying flat, +Y or
// +X for an upright one. A negative depth goes the other way.
//
// VERSION 3 (2026-12-04) - rows 5b-1363 and 5b-1365: the refusal in a classic
// family names CREATE_FAMILY_FORMS, the live tool for its forms; it named
// CREATE_FAMILY_EXTRUSION and CREATE_FAMILY_SWEEP, retired into it on
// 2026-11-01. Words only.
//
// READ BACK, ALL OR NOTHING: the form, its profile count and what it encloses
// - a solid's volume or a surface's area - are read again; a form that holds no
// geometry fails the call, and the host rolls the whole call back.

var findings = new List<string>();
var formId = "";
var built = "";
var notAFamily = false;
string refused = null;

var invariant = System.Globalization.CultureInfo.InvariantCulture;
Func<double, string> mm = feet => Math.Round(feet * 304.8, 1).ToString(invariant);
var halfMillimetre = 0.5 / 304.8;

var problems = new List<string>();
// Each profile's curves, and the path's.
var groups = new List<List<CurveElement>>();
var route = new List<CurveElement>();
CurveElement pivot = null;
var turn = 2 * Math.PI;
double depth = 0;
var hasDepth = false;
XYZ normal = null;

Func<string, List<CurveElement>> curvesOf = text =>
{
    var found = new List<CurveElement>();
    foreach (var token in text.Split(new[] { ',', ' ', '\t', ';' }, StringSplitOptions.RemoveEmptyEntries))
    {
        // BY EITHER ID (version 4, row 5b-2793): a line's UniqueId, or the plain
        // number Revit shows and Heron's run record prints, compared with what
        // each element's id prints - so no id is built from a number.
        Element named = null;
        try { named = doc.GetElement(token); } catch (Exception) { }
        if (named == null)
            named = new FilteredElementCollector(doc).WhereElementIsNotElementType().FirstOrDefault(e => e.Id.ToString() == token);
        var curve = named as CurveElement;
        if (curve == null || curve.GeometryCurve == null || curve.GeometryCurve.Reference == null)
        {
            problems.Add(named == null
                ? "\"" + token + "\" is not the id of anything in this family - a line is named by its element number or its "
                    + "unique id."
                : "\"" + token + "\" is " + (named.Category == null ? "an element" : named.Category.Name) + " " + named.Id
                    + ", not a line that a form can be built on.");
            continue;
        }
        found.Add(curve);
    }
    return found;
};

// A PROFILE CLOSES when every end meets another end - or when it is one closed
// circle or ellipse, which has no ends at all.
Func<List<CurveElement>, bool> closes = group =>
{
    if (group.Count == 1 && !group[0].GeometryCurve.IsBound) return true;
    if (group.Any(c => !c.GeometryCurve.IsBound)) return false;
    var ends = new List<XYZ>();
    foreach (var c in group)
    {
        ends.Add(c.GeometryCurve.GetEndPoint(0));
        ends.Add(c.GeometryCurve.GetEndPoint(1));
    }
    if (group.Count == 1) return ends[0].DistanceTo(ends[1]) < halfMillimetre;
    return ends.All(e => ends.Count(o => o.DistanceTo(e) < halfMillimetre) >= 2);
};

// THE PROFILE'S POINTS IN ORDER ROUND IT: each curve's tessellation, the next
// curve the one whose end meets the last, turned round where it was drawn the
// other way. Null when the curves do not chain.
Func<List<CurveElement>, List<XYZ>> ringOf = group =>
{
    var left = group.Select(c => c.GeometryCurve).ToList();
    var ring = new List<XYZ>(left[0].Tessellate());
    left.RemoveAt(0);
    while (left.Count > 0)
    {
        var end = ring[ring.Count - 1];
        var next = -1;
        var turned = false;
        for (var i = 0; i < left.Count && next < 0; i++)
        {
            if (left[i].GetEndPoint(0).DistanceTo(end) < halfMillimetre) next = i;
            else if (left[i].GetEndPoint(1).DistanceTo(end) < halfMillimetre) { next = i; turned = true; }
        }
        if (next < 0) return null;
        var points = new List<XYZ>(left[next].Tessellate());
        if (turned) points.Reverse();
        ring.AddRange(points.Skip(1));
        left.RemoveAt(next);
    }
    return ring;
};

if (!doc.IsFamilyDocument)
{
    notAFamily = true;
    refused = "The document in front, \"" + doc.Title + "\", is a project, not a family open in the Family Editor. "
        + "A form on lines is made inside an adaptive or pattern-based family - open it first.";
}
else
{
    // ONLY THE CONCEPTUAL FAMILIES MAKE THESE FORMS - the same three flags
    // PLACE_ADAPTIVE_POINTS reads.
    var family = doc.OwnerFamily;
    var conceptual = false;
    var adaptive = false;
    var panel = false;
    try { conceptual = family != null && family.IsConceptualMassFamily; } catch (Exception) { }
    try { adaptive = family != null && AdaptiveComponentFamilyUtils.IsAdaptiveComponentFamily(family); } catch (Exception) { }
    // A curtain-panel family counts only WITH reference points - the pattern-based
    // kind; a classic curtain wall panel holds none (the rule REPORT_FAMILY_TEMPLATE
    // reads, since the flag alone is not trusted to tell the two apart).
    try
    {
        panel = family != null && family.IsCurtainPanelFamily
            && new FilteredElementCollector(doc).OfClass(typeof(ReferencePoint)).GetElementCount() > 0;
    }
    catch (Exception) { }
    if (!conceptual && !adaptive && !panel)
        problems.Add("This family is not an adaptive component, a pattern-based panel or a mass, which are the families "
            + "that make forms on lines. A classic family's forms - extrusion, blend, revolve, sweep - are "
            + "CREATE_FAMILY_FORMS' (REPORT_FAMILY_TEMPLATE says which this is).");

    var said = (depthMm ?? "").Trim();
    if (said.Length > 0)
    {
        double value;
        if (!double.TryParse(said, System.Globalization.NumberStyles.Float, invariant, out value)
            || double.IsNaN(value) || double.IsInfinity(value))
            problems.Add("\"" + said + "\" is not a depth in millimetres - a number, or empty for a surface, a loft or a "
                + "sweep.");
        else if (Math.Abs(value) >= 0.5) { depth = value / 304.8; hasDepth = true; }
        // Only empty or 0 means a surface; a thinner depth is refused, never
        // quietly made into one.
        else if (value != 0)
            problems.Add("\"" + said + "\" mm is thinner than Heron extrudes - give 0.5 mm or more, or 0 or empty for "
                + "a surface.");
    }

    var texts = (profiles ?? "").Split('|').Select(t => t.Trim()).Where(t => t.Length > 0).ToList();
    if (texts.Count == 0)
        problems.Add("No profiles were given - curve ids, commas between, `|` between profiles.");
    foreach (var text in texts)
    {
        var group = curvesOf(text);
        if (group.Count > 0) groups.Add(group);
    }
    if ((path ?? "").Trim().Length > 0) route = curvesOf(path);
    var sweeping = route.Count > 0;

    // A REVOLVE: one straight line to turn about, and the angle - a full turn
    // when none is given.
    if ((axis ?? "").Trim().Length > 0)
    {
        var lines = curvesOf(axis);
        if (lines.Count != 1 || !(lines[0].GeometryCurve is Line))
            problems.Add("The axis is ONE straight line's id - \"" + axis.Trim() + "\" is not.");
        else pivot = lines[0];
        var angleText = (angleDegrees ?? "").Trim();
        double angle;
        if (angleText.Length > 0)
        {
            if (!double.TryParse(angleText, System.Globalization.NumberStyles.Float, invariant, out angle)
                || double.IsNaN(angle) || angle <= 0 || angle > 360)
                problems.Add("\"" + angleText + "\" is not an angle of a revolve - degrees, more than 0 and up to 360.");
            else turn = angle * Math.PI / 180;
        }
        if (sweeping || hasDepth)
            problems.Add("An axis was given with a " + (sweeping ? "path" : "depth") + " - an axis makes a revolve; give "
                + "one of the three.");
        if (groups.Count != 1)
            problems.Add("A revolve turns ONE profile about its axis; " + groups.Count + " were given.");
        if (pivot != null && groups.Any(g => g.Any(c => c.Id == pivot.Id)))
            problems.Add("The axis is also in the profile - a revolve's axis is a line of its own.");
    }
    else if ((angleDegrees ?? "").Trim().Length > 0)
        problems.Add("An angle was given without an axis - the angle belongs to a revolve.");
    var revolving = pivot != null;

    if (sweeping && hasDepth)
        problems.Add("A depth and a path were both given. A path makes a sweep along it; a depth pushes one profile "
            + "straight - give one.");
    if (sweeping && groups.Count > 1 && route.Count > 1)
        problems.Add("A swept blend of " + groups.Count + " profiles needs a path of ONE curve - Revit's own rule for "
            + "it; this path has " + route.Count + ".");
    if (sweeping && route.Any(c => groups.Any(g => g.Any(p => p.Id == c.Id))))
        problems.Add("A curve is in the path and in a profile - a sweep's path and its profile are different lines.");
    if (!sweeping && !revolving && groups.Count == 1 && !closes(groups[0]))
        problems.Add("The profile does not close - a surface or an extrusion needs every end to meet another. Draw "
            + "the missing side, or give two profiles for a loft.");
    if (!sweeping && groups.Count > 1 && hasDepth)
        problems.Add("A depth was given with " + groups.Count + " profiles. Two or more profiles make a loft through "
            + "them; a depth goes with one profile.");
    if (!sweeping && !revolving && groups.Count == 1 && !hasDepth && !solid)
        problems.Add("A void needs a volume - a flat surface cannot cut. Give a depth to extrude it, a path to sweep "
            + "it or an axis to revolve it.");

    // THE NORMAL OF A PROFILE TO BE PUSHED - from its curves in order, by
    // Newell's method, or a closed circle's or ellipse's own. Refused by name
    // when it encloses nothing or is not flat.
    if (problems.Count == 0 && !sweeping && groups.Count == 1 && hasDepth)
    {
        var only = groups[0];
        List<XYZ> ring = null;
        if (only.Count == 1 && !only[0].GeometryCurve.IsBound)
        {
            var arc = only[0].GeometryCurve as Arc;
            var ellipse = only[0].GeometryCurve as Ellipse;
            normal = arc != null ? arc.Normal : ellipse != null ? ellipse.Normal : null;
            if (normal == null)
                problems.Add("The profile is a closed curve of a kind whose plane is not read here - draw it as two "
                    + "arcs or as lines.");
        }
        else
        {
            ring = ringOf(only);
            if (ring == null) problems.Add("The profile's curves do not run end to end.");
            else
            {
                double nx = 0, ny = 0, nz = 0;
                for (var i = 0; i < ring.Count; i++)
                {
                    var p = ring[i];
                    var q = ring[(i + 1) % ring.Count];
                    nx += (p.Y - q.Y) * (p.Z + q.Z);
                    ny += (p.Z - q.Z) * (p.X + q.X);
                    nz += (p.X - q.X) * (p.Y + q.Y);
                }
                var size = Math.Sqrt(nx * nx + ny * ny + nz * nz);
                if (size < 1e-9)
                    problems.Add("The profile encloses no area, so it has no direction to be pushed in.");
                else
                {
                    normal = new XYZ(nx / size, ny / size, nz / size);
                    var origin = ring[0];
                    if (ring.Any(p => Math.Abs((p - origin).DotProduct(normal)) > halfMillimetre))
                    {
                        problems.Add("The profile is not flat - its points leave its own plane by more than half a "
                            + "millimetre - so it cannot be pushed straight. Make a surface or a loft instead.");
                        normal = null;
                    }
                }
            }
        }
        // The axis it faces most is positive: up for a profile lying flat.
        if (normal != null)
        {
            var biggest = Math.Abs(normal.X) >= Math.Abs(normal.Y) && Math.Abs(normal.X) >= Math.Abs(normal.Z) ? normal.X
                : Math.Abs(normal.Y) >= Math.Abs(normal.Z) ? normal.Y : normal.Z;
            if (biggest < 0) normal = normal.Negate();
        }
    }

    if (problems.Count > 0) refused = "Nothing was made. " + string.Join(" ", problems.Distinct());
}

// ---------------------------------------------------------------------------
// MAKE THE FORM, THEN READ IT BACK
// ---------------------------------------------------------------------------

if (refused == null)
{
    Func<List<CurveElement>, ReferenceArray> referencesOf = group =>
    {
        var array = new ReferenceArray();
        foreach (var c in group) array.Append(c.GeometryCurve.Reference);
        return array;
    };

    var kind = pivot != null ? "revolve" : route.Count > 0 ? (groups.Count > 1 ? "swept blend" : "sweep")
        : groups.Count > 1 ? "loft" : hasDepth ? "extrusion" : "surface";

    // WHY A LOFT WAS REFUSED - row 5b-2021. Revit's own word is a bare "Cannot
    // create loft form". These are read from the profiles ONLY AFTER Revit has
    // said no, so a loft Revit makes today is never refused for them - Revit
    // lofts four sides to five, and through a corner on a straight line, often
    // enough that refusing them first would block lofts that work. What is
    // looked for: different numbers of sides, two straight sides on one line, a
    // profile open where the others close, a profile not flat, two profiles in
    // one plane. A reading that itself fails says nothing, and never hides
    // Revit's own message.
    Func<string> loftCauses = () =>
    {
        try
        {
            var causes = new List<string>();
            var sides = groups.Select(g => g.Count).ToList();
            if (sides.Distinct().Count() > 1)
                causes.Add("the profiles have different numbers of sides - " + string.Join(", ", sides)
                    + ", in the order given");

            var closed = groups.Select(g => closes(g)).ToList();
            if (closed.Any(c => c) && closed.Any(c => !c))
                causes.Add("profile " + string.Join(" and ", Enumerable.Range(0, groups.Count).Where(k => !closed[k])
                    .Select(k => (k + 1).ToString(invariant))) + " does not close while the others do");

            var planes = new List<Tuple<int, XYZ, XYZ>>();
            for (var k = 0; k < groups.Count; k++)
            {
                var name = "profile " + (k + 1).ToString(invariant);
                var lines = groups[k].Select(c => c.GeometryCurve as Line).Where(l => l != null).ToList();
                var bends = new List<string>();
                for (var i = 0; i < lines.Count; i++)
                    for (var j = i + 1; j < lines.Count; j++)
                    {
                        XYZ meet = null;
                        foreach (var a in new[] { lines[i].GetEndPoint(0), lines[i].GetEndPoint(1) })
                            foreach (var b in new[] { lines[j].GetEndPoint(0), lines[j].GetEndPoint(1) })
                                if (meet == null && a.DistanceTo(b) < halfMillimetre) meet = a;
                        if (meet != null && lines[i].Direction.CrossProduct(lines[j].Direction).GetLength() < 1e-6)
                            bends.Add("(" + mm(meet.X) + ", " + mm(meet.Y) + ", " + mm(meet.Z) + ")");
                    }
                if (bends.Count > 0)
                    causes.Add(name + " has two straight sides on one line, meeting at " + string.Join(" and ", bends)
                        + " mm - a corner that does not turn; draw those sides as one line");

                if (!closed[k]) continue;
                var ring = groups[k].Count == 1 ? null : ringOf(groups[k]);
                if (groups[k].Count > 1 && ring == null)
                {
                    causes.Add(name + "'s curves do not run end to end");
                    continue;
                }
                if (ring == null) continue;
                double nx = 0, ny = 0, nz = 0;
                for (var i = 0; i < ring.Count; i++)
                {
                    var p = ring[i];
                    var q = ring[(i + 1) % ring.Count];
                    nx += (p.Y - q.Y) * (p.Z + q.Z);
                    ny += (p.Z - q.Z) * (p.X + q.X);
                    nz += (p.X - q.X) * (p.Y + q.Y);
                }
                var size = Math.Sqrt(nx * nx + ny * ny + nz * nz);
                if (size < 1e-9)
                {
                    causes.Add(name + " encloses no area");
                    continue;
                }
                var facing = new XYZ(nx / size, ny / size, nz / size);
                if (ring.Any(p => Math.Abs((p - ring[0]).DotProduct(facing)) > halfMillimetre))
                {
                    causes.Add(name + " is not flat");
                    continue;
                }
                planes.Add(Tuple.Create(k, facing, ring[0]));
            }
            for (var i = 0; i < planes.Count; i++)
                for (var j = i + 1; j < planes.Count; j++)
                    if (planes[i].Item2.CrossProduct(planes[j].Item2).GetLength() < 1e-6
                        && Math.Abs((planes[j].Item3 - planes[i].Item3).DotProduct(planes[i].Item2)) < halfMillimetre)
                        causes.Add("profiles " + (planes[i].Item1 + 1).ToString(invariant) + " and "
                            + (planes[j].Item1 + 1).ToString(invariant) + " lie in one plane - a loft goes from one "
                            + "plane to the next");

            return causes.Count > 0
                ? " In these profiles: " + string.Join("; ", causes) + ". Those are what Revit's loft most often "
                    + "refuses - change them and try again."
                : " Nothing a loft usually refuses was found in the profiles (their sides counted, a corner on a "
                    + "straight line, open and closed, flat, one plane each) - loft two profiles at a time to find the "
                    + "pair Revit refuses.";
        }
        catch (Exception)
        {
            return "";
        }
    };
    Form form = null;
    // A revolve can come back as more than one form, by Revit's own remark.
    var made = new List<Form>();
    try
    {
        if (pivot != null)
        {
            var forms = doc.FamilyCreate.NewRevolveForms(solid, referencesOf(groups[0]), pivot.GeometryCurve.Reference,
                0, turn);
            if (forms != null) foreach (Form f in forms) made.Add(f);
            form = made.FirstOrDefault();
        }
        else if (route.Count > 0)
        {
            var all = new ReferenceArrayArray();
            foreach (var g in groups) all.Append(referencesOf(g));
            form = doc.FamilyCreate.NewSweptBlendForm(solid, referencesOf(route), all);
        }
        else if (kind == "loft")
        {
            var all = new ReferenceArrayArray();
            foreach (var g in groups) all.Append(referencesOf(g));
            form = doc.FamilyCreate.NewLoftForm(solid, all);
        }
        else if (kind == "surface")
            form = doc.FamilyCreate.NewFormByCap(solid, referencesOf(groups[0]));
        else
            form = doc.FamilyCreate.NewExtrusionForm(solid, referencesOf(groups[0]), normal.Multiply(depth));
    }
    catch (Exception ex)
    {
        throw new InvalidOperationException("Revit would not make the " + kind + ": " + ex.Message
            + (route.Count > 0 ? " Revit's rule for a sweep: the path lies in one plane, and each profile's plane meets "
                + "the path square to it." : "")
            + (kind == "loft" ? loftCauses() : "")
            + " The call failed, and Heron rolls the whole call back.");
    }
    if (form == null)
        throw new InvalidOperationException("Revit made no " + kind + ". The call failed, and Heron rolls the whole call "
            + "back.");
    if (made.Count == 0) made.Add(form);

    doc.Regenerate();

    var volume = 0.0;
    var area = 0.0;
    foreach (var each in made)
    {
        var geometry = each.get_Geometry(new Options());
        if (geometry == null) continue;
        foreach (GeometryObject piece in geometry)
        {
            var body = piece as Solid;
            if (body == null) continue;
            if (body.Volume > 0) volume += body.Volume;
            foreach (Face face in body.Faces) area += face.Area;
        }
    }
    if (area <= 0)
        throw new InvalidOperationException("The " + kind + " was made and holds no geometry to measure. The call failed, "
            + "and Heron rolls the whole call back.");

    // The extent of EVERY form made - a revolve may return several.
    XYZ low = null, high = null;
    foreach (var each in made)
    {
        var box = each.get_BoundingBox(null);
        if (box == null) continue;
        low = low == null ? box.Min
            : new XYZ(Math.Min(low.X, box.Min.X), Math.Min(low.Y, box.Min.Y), Math.Min(low.Z, box.Min.Z));
        high = high == null ? box.Max
            : new XYZ(Math.Max(high.X, box.Max.X), Math.Max(high.Y, box.Max.Y), Math.Max(high.Z, box.Max.Z));
    }
    formId = string.Join(",", made.Select(f => f.UniqueId));
    built = (solid ? "Solid" : "Void") + " " + kind + " " + formId + " on " + groups.Count + " profile(s) of "
        + groups.Sum(g => g.Count) + " curve(s)"
        + (route.Count > 0 ? " along a path of " + route.Count + " curve(s)" : "")
        + (pivot != null ? " about the line " + pivot.UniqueId + ", " + Math.Round(turn * 180 / Math.PI, 1).ToString(invariant)
            + "°" + (made.Count > 1 ? " - Revit made " + made.Count + " forms" : "") : "")
        + (kind == "extrusion" ? ", " + mm(Math.Abs(depth)) + " mm deep toward (" + Math.Round(normal.X * Math.Sign(depth), 3)
            .ToString(invariant) + ", " + Math.Round(normal.Y * Math.Sign(depth), 3).ToString(invariant) + ", "
            + Math.Round(normal.Z * Math.Sign(depth), 3).ToString(invariant) + ")" : "")
        + (low == null ? "" : ", X " + mm(low.X) + " to " + mm(high.X) + ", Y " + mm(low.Y) + " to "
            + mm(high.Y) + ", Z " + mm(low.Z) + " to " + mm(high.Z) + " mm")
        + (volume > 0 ? "; volume " + Math.Round(volume * 28.316846592, 3).ToString(invariant) + " L"
            : "; surface area " + Math.Round(area * 0.09290304, 4).ToString(invariant) + " m2")
        + ". Read back.";
    findings.Add(built);
    findings.Add("Built on curves that run through the family's points, the form follows the points when the family "
        + "is placed - flex it by moving a point in the Family Editor before trusting it.");
}

if (refused != null) findings.Add(refused);
