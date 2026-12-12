// NOT STANDALONE. Assumes `doc`, `startMm`, `angleDegrees`, `lengthMm`,
// `startPlanes`, `anglePlane`, `angleParameter` and `lengthParameter` are in
// scope; leaves `lineId`, `workPlanes`, `labelled`, `notAFamily`, `refused`
// and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16) and does not open one, so the
// line, its two locks and its labels are ONE entry in the Family Editor's
// undo list.
//
// A REFERENCE LINE TURNED BY AN ANGLE PARAMETER - what Revit's own pipe
// fittings are built on. An elbow's second end must turn through any angle,
// exactly 90 degrees included. An ANGLED REFERENCE PLANE through the origin
// could not: once its angle reached 90 it lay ON "Center (Front/Back)" and
// Revit would not turn it off again (2026-12-12, Revit 2024, the owner's
// threaded elbow - FLEX_FAMILY 90 -> 60 refused). A reference line keeps its
// start pinned where two planes cross and turns about it; measured the same
// day on a copy of that elbow (NEEDS-CHECKING Group SW, rolled back): drawn at
// 90, labelled from "Center (Front/Back)", it flexed 90 -> 60 -> 45 -> 22.5
// -> 11.25 -> 90 with its start fixed and its length kept, and an extrusion
// sketched on its END plane and a pipe connector on that extrusion's end face
// turned with it every time, the connector exactly on the line's end.
//
// HOW IT IS MADE, each step read back before the next:
//   1. A model line in the floor plan, from the start along the angle asked,
//      changed to a reference line (ModelCurve.ChangeToReferenceLine).
//   2. Its START end ALIGNED AND LOCKED to each of the two planes named in
//      startPlanes - the end point's own reference, so only the point is held
//      and the line is free to turn about it.
//   3. An ANGULAR dimension from anglePlane to the line, LABELLED with
//      angleParameter.
//   4. With lengthParameter, an aligned dimension end to end, LABELLED.
// REVIT REGENERATES AFTER EVERY STEP. Measured in the same probe: with the
// locks and the angle dimension made before any regeneration, the label
// TURNED THE LINE ROUND to point the other way (drawn to Y 100, read back at
// Y -100) on two runs of three; regenerated after each step it never did. So
// the line is read after every step and a line Revit moved fails the call,
// named, with nothing kept.
//
// THE PARAMETERS MUST ALREADY HOLD WHAT THE LINE IS - the angle it makes with
// anglePlane and its length - as LABEL_FAMILY_DIMENSION asks: a label moves
// the geometry to the parameter's value, so a difference is refused with both
// numbers before anything is made. ONE LABEL PER PARAMETER: a parameter that
// already labels a dimension is refused.
//
// A LINE LYING ALONG anglePlane IS REFUSED. An angle from a plane the line
// lies on is zero, and that is the very trap the angled plane fell into.
// Measure it from the plane that crosses it - for an elbow's end at 90, from
// "Center (Front/Back)".
//
// ITS FOUR WORK PLANES ARE HANDED ON BY NAME: "Reference Line <id> Start",
// "... End" - square to the line at each end - "... Flat", the horizontal
// plane through it, and "... Upright", the vertical plane along it. Revit
// gives them no API of their own; they are reached through the line's
// written references (`<id>:<n>:SURFACE`), each read by making a sketch
// plane on it inside a SubTransaction that is rolled back, and told apart by
// where they lie and which way they face - never by their number, which no
// document promises. All four must be found, or the call fails.
// CREATE_FAMILY_FORMS takes those names as its workPlane.
//
// NOTHING ELSE MAY MOVE: every form of the family is measured before and
// after, and one that moved fails the call, named.

var findings = new List<string>();
var lineId = "";
var workPlanes = new List<string>();
var labelled = new List<string>();
var notAFamily = false;
string refused = null;

var flags = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static;
var revitAssembly = typeof(Document).Assembly;
var dbNamespace = typeof(Document).Namespace;
var invariant = System.Globalization.CultureInfo.InvariantCulture;
Func<double, string> mm = feet => Math.Round(feet * 304.8, 2).ToString(invariant);
Func<double, string> plain = value => Math.Round(value, 2).ToString(invariant);
Func<XYZ, string> at = p => "X " + mm(p.X) + ", Y " + mm(p.Y) + ", Z " + mm(p.Z) + " mm";
Func<XYZ, string> way = d => "(" + Math.Round(d.X, 3).ToString(invariant) + ", " + Math.Round(d.Y, 3).ToString(invariant)
    + ", " + Math.Round(d.Z, 3).ToString(invariant) + ")";
// A hundredth of a millimetre: how exactly the line must lie where it was drawn.
var fine = 0.01 / 304.8;
var degree = Math.PI / 180.0;

Func<string, string> unlessNone = text =>
{
    var typed = (text ?? "").Trim();
    return string.Equals(typed, "none", StringComparison.OrdinalIgnoreCase) ? "" : typed;
};

Func<ReferencePlane, string> ownName = rp =>
{
    var named = rp.get_Parameter(BuiltInParameter.DATUM_TEXT);
    var text = named == null ? null : named.AsString();
    return string.IsNullOrEmpty(text) ? "" : text;
};

// A parameter's kind, read the way its own release allows - SpecTypeId
// through GetDataType from 2022, the ParameterType enum before - as
// LABEL_FAMILY_DIMENSION reads it.
Func<object, object, bool> sameKind = (first, second) =>
{
    if (first == null || second == null) return false;
    var nameEquals = first.GetType().GetMethod("NameEquals", new[] { second.GetType() });
    if (nameEquals != null)
    {
        try { return (bool)nameEquals.Invoke(first, new[] { second }); }
        catch (Exception) { }
    }
    return first.Equals(second);
};
Func<FamilyParameter, string, bool> isKind = (p, kind) =>
{
    try
    {
        var definition = p.Definition;
        var getDataType = definition.GetType().GetMethod("GetDataType", System.Type.EmptyTypes);
        if (getDataType != null)
        {
            var spec = getDataType.Invoke(definition, null);
            var owner = revitAssembly.GetType(dbNamespace + ".SpecTypeId");
            var property = owner == null ? null : owner.GetProperty(kind, flags);
            var wanted = property == null ? null : property.GetValue(null);
            return sameKind(spec, wanted);
        }
        var old = definition.GetType().GetProperty("ParameterType");
        var value = old == null ? null : old.GetValue(definition);
        return value != null && value.ToString() == kind;
    }
    catch (Exception)
    {
        return false;
    }
};

// THE LINE'S FOUR WORK PLANES, found by where they lie: (word, reference,
// plane). Each written reference is tried by making a sketch plane on it in a
// SubTransaction that is rolled back, so reading leaves nothing behind.
Func<CurveElement, List<Tuple<string, Reference, Plane>>> planesOf = referenceLine =>
{
    var found = new List<Tuple<string, Reference, Plane>>();
    var curve = referenceLine.GeometryCurve;
    var first = curve.GetEndPoint(0);
    var last = curve.GetEndPoint(1);
    var runs = (last - first).Normalize();
    for (var index = 0; index <= 40; index++)
    {
        Reference candidate;
        try { candidate = Reference.ParseFromStableRepresentation(doc, referenceLine.UniqueId + ":" + index + ":SURFACE"); }
        catch (Exception) { continue; }
        if (candidate == null) continue;
        Plane surface = null;
        using (var trial = new SubTransaction(doc))
        {
            trial.Start();
            try { surface = SketchPlane.Create(doc, candidate).GetPlane(); }
            catch (Exception) { surface = null; }
            trial.RollBack();
        }
        if (surface == null) continue;
        var normal = surface.Normal;
        string word = null;
        if (Math.Abs(normal.Z) > 0.9999) word = "Flat";
        else if (Math.Abs(normal.DotProduct(runs)) < 0.0001 && Math.Abs(normal.Z) < 0.0001) word = "Upright";
        else if (Math.Abs(normal.DotProduct(runs)) > 0.9999)
        {
            if (Math.Abs((surface.Origin - first).DotProduct(runs)) < fine) word = "Start";
            else if (Math.Abs((surface.Origin - last).DotProduct(runs)) < fine) word = "End";
        }
        if (word != null && !found.Any(f => f.Item1 == word)) found.Add(Tuple.Create(word, candidate, surface));
    }
    return found;
};

// ---- what was asked ---------------------------------------------------------

var problems = new List<string>();
ViewPlan plan = null;
var namedStart = new List<ReferencePlane>();
ReferencePlane angleFrom = null;
FamilyParameter angleLabel = null;
FamilyParameter lengthLabel = null;
XYZ start = null;
XYZ end = null;
XYZ direction = null;
XYZ measuredFrom = null;
var angleHeld = 0.0;

if (!doc.IsFamilyDocument)
{
    notAFamily = true;
    refused = "The document in front is a project, not a family open in the Family Editor. A reference line is part "
        + "of a family's skeleton - open the family first.";
}
else
{
    // The floor plan the line is drawn and dimensioned in: the one whose level
    // is nearest the family's origin height - "Ref. Level" in a pipe fitting.
    plan = new FilteredElementCollector(doc).OfClass(typeof(ViewPlan)).Cast<ViewPlan>()
        .Where(v => !v.IsTemplate && v.ViewType == ViewType.FloorPlan && v.GenLevel != null)
        .OrderBy(v => Math.Abs(v.GenLevel.Elevation)).ThenBy(v => v.Name).FirstOrDefault();
    if (plan == null)
        problems.Add("This family has no floor plan to draw a reference line in - its template has no level with a "
            + "plan. A reference line turned by an angle is drawn in plan.");

    // THE START, "X,Y" in millimetres - the origin when left out.
    var startText = unlessNone(startMm);
    var startX = 0.0;
    var startY = 0.0;
    if (startText.Length > 0)
    {
        var parts = startText.Split(',').Select(s => s.Trim()).ToList();
        if (parts.Count != 2
            || !double.TryParse(parts[0], System.Globalization.NumberStyles.Float, invariant, out startX)
            || !double.TryParse(parts[1], System.Globalization.NumberStyles.Float, invariant, out startY))
            problems.Add("startMm \"" + startText + "\" is not a point - give the start as \"X,Y\" in millimetres, "
                + "\"0,0\" for the family's origin.");
    }
    var height = plan == null ? 0.0 : plan.GenLevel.Elevation;
    start = new XYZ(startX / 304.8, startY / 304.8, height);

    if (double.IsNaN(angleDegrees) || double.IsInfinity(angleDegrees))
        problems.Add("angleDegrees is not a number - give the way the line runs in plan, in degrees from the "
            + "left-right line towards the back: 90 runs straight to the back.");
    var shortest = doc.Application.ShortCurveTolerance;
    if (double.IsNaN(lengthMm) || lengthMm / 304.8 < shortest * 4)
        problems.Add("The line would be " + plain(lengthMm) + " mm long - give lengthMm, the line's length, at least "
            + mm(shortest * 4) + " mm.");
    if (problems.Count == 0)
    {
        direction = new XYZ(Math.Cos(angleDegrees * degree), Math.Sin(angleDegrees * degree), 0).Normalize();
        end = start + direction * (lengthMm / 304.8);
    }

    var allPlanes = new FilteredElementCollector(doc).OfClass(typeof(ReferencePlane)).Cast<ReferencePlane>().ToList();
    Func<string, string, ReferencePlane> planeNamed = (wanted, role) =>
    {
        var matches = allPlanes.Where(rp => string.Equals(ownName(rp), wanted, StringComparison.OrdinalIgnoreCase)).ToList();
        if (matches.Count == 1) return matches[0];
        if (matches.Count == 0)
            problems.Add("No reference plane is called \"" + wanted + "\" (" + role + "). This family has "
                + string.Join(", ", allPlanes.Select(ownName).Where(n => n.Length > 0).Distinct().OrderBy(n => n).Take(20))
                + ".");
        else problems.Add("\"" + wanted + "\" names " + matches.Count + " reference planes - rename one first.");
        return null;
    };
    Func<ReferencePlane, bool> upright = rp => Math.Abs(rp.Normal.Z) < 1e-6;
    Func<ReferencePlane, double> offStart = rp => Math.Abs(rp.Normal.DotProduct(start - rp.GetPlane().Origin));

    // THE TWO PLANES THE START IS LOCKED TO - upright, crossing, through it.
    var startNames = (startPlanes ?? new List<string>()).Select(n => (n ?? "").Trim()).Where(n => n.Length > 0).ToList();
    if (startNames.Count != 2)
        problems.Add("startPlanes names " + startNames.Count + " plane(s). Give exactly two upright planes that cross at "
            + "the start - \"Center (Left/Right), Center (Front/Back)\" for the family's origin - so the start is held "
            + "where they meet and the line turns about it.");
    else
    {
        foreach (var name in startNames)
        {
            var rp = planeNamed(name, "in startPlanes");
            if (rp == null) continue;
            if (!upright(rp))
                problems.Add("\"" + name + "\" is not upright - a reference line drawn in plan is held at its start by "
                    + "planes that stand up.");
            else if (offStart(rp) > fine)
                problems.Add("The start (" + at(start) + ") is " + mm(offStart(rp)) + " mm off \"" + name + "\". A lock "
                    + "never moves what it locks - give startMm a point on both planes.");
            else namedStart.Add(rp);
        }
        if (namedStart.Count == 2 && Math.Abs(namedStart[0].Normal.CrossProduct(namedStart[1].Normal).Z) < Math.Sin(degree))
            problems.Add("\"" + startNames[0] + "\" and \"" + startNames[1] + "\" are parallel, so they do not cross at "
                + "one point - name two planes that cross at the start.");
    }

    // THE PLANE THE ANGLE IS MEASURED FROM - upright, through the start, and
    // never one the line lies along.
    var angleName = unlessNone(anglePlane);
    if (angleName.Length == 0)
        problems.Add("No anglePlane was named - the upright plane through the start that the angle is measured from, "
            + "\"Center (Front/Back)\" for an elbow's end.");
    else
    {
        angleFrom = planeNamed(angleName, "the anglePlane");
        if (angleFrom != null && !upright(angleFrom))
        {
            problems.Add("\"" + angleName + "\" is not upright - the angle in plan is measured from a plane that stands up.");
            angleFrom = null;
        }
        else if (angleFrom != null && offStart(angleFrom) > fine)
        {
            problems.Add("The start is " + mm(offStart(angleFrom)) + " mm off \"" + angleName + "\". The angle is "
                + "measured where the line meets its plane, so the plane must pass through the start.");
            angleFrom = null;
        }
    }

    // THE PARAMETERS: the right kind, holding what the line is, labelling
    // nothing yet.
    var fm = doc.FamilyManager;
    var labelledAlready = new Dictionary<ElementId, string>();
    foreach (var dimension in new FilteredElementCollector(doc).OfClass(typeof(Dimension)).Cast<Dimension>())
    {
        FamilyParameter label = null;
        try { label = dimension.FamilyLabel; } catch (Exception) { }
        if (label != null && !labelledAlready.ContainsKey(label.Id)) labelledAlready[label.Id] = dimension.Id.ToString();
    }
    Func<string, FamilyParameter> parameterNamed = wanted =>
    {
        foreach (FamilyParameter p in fm.Parameters)
            if (string.Equals(p.Definition.Name, wanted, StringComparison.OrdinalIgnoreCase)) return p;
        return null;
    };
    if (fm.CurrentType == null)
        problems.Add("This family has no type yet, so no parameter holds a value to check. Add a type in Family Types "
            + "first.");

    var angleName2 = unlessNone(angleParameter);
    if (angleName2.Length == 0)
        problems.Add("No angleParameter was named - the Angle parameter that turns the line (\"Angle\" in a pipe fitting).");
    else
    {
        angleLabel = parameterNamed(angleName2);
        if (angleLabel == null)
            problems.Add("No family parameter is called \"" + angleName2 + "\". Make it first - an Angle parameter "
                + "(CREATE_FAMILY_PARAMETER) holding the angle the line makes.");
        else if (!isKind(angleLabel, "Angle"))
        {
            problems.Add("\"" + angleName2 + "\" is not an Angle parameter, so it cannot label an angle.");
            angleLabel = null;
        }
        else if (labelledAlready.ContainsKey(angleLabel.Id))
        {
            problems.Add("\"" + angleName2 + "\" already labels a dimension (id " + labelledAlready[angleLabel.Id] + "). "
                + "Two dimensions driving one parameter fight at the first flex - one label per parameter.");
            angleLabel = null;
        }
    }

    var lengthName = unlessNone(lengthParameter);
    if (lengthName.Length > 0)
    {
        lengthLabel = parameterNamed(lengthName);
        if (lengthLabel == null)
            problems.Add("No family parameter is called \"" + lengthName + "\". Make it first - a Length parameter "
                + "holding the line's length - or leave lengthParameter out to keep the length fixed.");
        else if (!isKind(lengthLabel, "Length"))
        {
            problems.Add("\"" + lengthName + "\" is not a Length parameter, so it cannot label the line's length.");
            lengthLabel = null;
        }
        else if (labelledAlready.ContainsKey(lengthLabel.Id))
        {
            problems.Add("\"" + lengthName + "\" already labels a dimension (id " + labelledAlready[lengthLabel.Id] + ") - "
                + "one label per parameter.");
            lengthLabel = null;
        }
        else if (angleLabel != null && lengthLabel.Id == angleLabel.Id)
            problems.Add("angleParameter and lengthParameter name the same parameter.");
    }

    // THE ANGLE THE LINE MAKES WITH ITS PLANE, and which side of the plane's
    // line it is measured from: the side whose angle the parameter holds.
    if (problems.Count == 0 && fm.CurrentType != null && angleLabel != null && angleFrom != null && direction != null)
    {
        var alongPlane = new XYZ(-angleFrom.Normal.Y, angleFrom.Normal.X, 0).Normalize();
        var between = Math.Acos(Math.Max(-1.0, Math.Min(1.0, alongPlane.DotProduct(direction)))) / degree;
        if (between < 1.0 || between > 179.0)
            problems.Add("The line runs along \"" + angleName + "\" (" + plain(Math.Min(between, 180 - between))
                + " degrees off it). An angle measured from a plane the line lies on is zero, and Revit will not turn "
                + "a line off a plane it lies on - measure the angle from the plane that CROSSES the line.");
        else
        {
            var holds = fm.CurrentType.AsDouble(angleLabel);
            angleHeld = holds.HasValue ? holds.Value / degree : double.NaN;
            var onThisSide = Math.Abs(angleHeld - between) < 0.01;
            var onOtherSide = Math.Abs(angleHeld - (180.0 - between)) < 0.01;
            // A TIE - the line square to the plane, both sides 90 degrees, and the
            // common case: an elbow's end is built at 90. Which side the angle is
            // measured from decides which way the line turns when the parameter
            // drops - to 60 one side, to 120 the other - and the plane's own normal,
            // which the template set and nobody sees, must not choose it (review of
            // row 5b-2256). The angle is measured from the plane's +X side, or its
            // +Y side for a plane running along Y; said in `labelled`.
            if (onThisSide && onOtherSide)
            {
                var plusX = Math.Abs(alongPlane.X) > 1e-6 ? alongPlane.X > 0 : alongPlane.Y > 0;
                measuredFrom = plusX ? alongPlane : alongPlane.Negate();
            }
            else if (onThisSide) measuredFrom = alongPlane;
            else if (onOtherSide) measuredFrom = alongPlane.Negate();
            else
                problems.Add("The line makes " + plain(between) + " degrees with \"" + angleName + "\" (or "
                    + plain(180 - between) + " on the other side) and \"" + angleName2 + "\" holds "
                    + plain(angleHeld) + " degrees in type \"" + fm.CurrentType.Name + "\". Labelling now would TURN the "
                    + "line to that value - set the parameter to the angle first, or draw the line at its value.");
        }
    }
    if (problems.Count == 0 && fm.CurrentType != null && lengthLabel != null)
    {
        var holds = fm.CurrentType.AsDouble(lengthLabel);
        var length = holds.HasValue ? holds.Value : double.NaN;
        if (!(Math.Abs(length - lengthMm / 304.8) < fine))
            problems.Add("The line is " + plain(lengthMm) + " mm long and \"" + lengthName + "\" holds " + mm(length)
                + " mm in type \"" + fm.CurrentType.Name + "\". Labelling now would STRETCH the line to that value - "
                + "give lengthMm the parameter's value.");
    }

    if (problems.Count > 0) refused = "Nothing was made. " + string.Join(" ", problems);
}

// ---- the line, its locks and labels, read back after every step ------------

if (refused == null)
{
    // Every form's extent before, to see that nothing else moved.
    Func<Dictionary<ElementId, BoundingBoxXYZ>> extents = () =>
    {
        var boxes = new Dictionary<ElementId, BoundingBoxXYZ>();
        foreach (var form in new FilteredElementCollector(doc).OfClass(typeof(GenericForm)).Cast<GenericForm>())
        {
            var box = form.get_BoundingBox(null);
            if (box != null) boxes[form.Id] = box;
        }
        return boxes;
    };
    var before = extents();

    ModelCurve made;
    try
    {
        var level = SketchPlane.Create(doc, plan.GenLevel.Id);
        made = doc.FamilyCreate.NewModelCurve(Line.CreateBound(start, end), level);
        made.ChangeToReferenceLine();
        doc.Regenerate();
    }
    catch (Exception ex)
    {
        throw new InvalidOperationException("Revit would not draw the reference line from " + at(start) + " to " + at(end)
            + ": " + ex.Message + " NOTHING from this call was kept.");
    }
    if (!made.IsReferenceLine)
        throw new InvalidOperationException("The line was drawn but Revit did not make it a reference line. NOTHING from "
            + "this call was kept.");
    lineId = made.UniqueId;

    // THE LINE IS WHERE IT WAS DRAWN, after every step - or the call fails.
    Action<string> stillThere = step =>
    {
        var now = ((CurveElement)doc.GetElement(made.Id)).GeometryCurve;
        if (now.GetEndPoint(0).DistanceTo(start) > fine || now.GetEndPoint(1).DistanceTo(end) > fine)
            throw new InvalidOperationException("Revit moved the reference line " + step + ": drawn from " + at(start)
                + " to " + at(end) + ", it now runs from " + at(now.GetEndPoint(0)) + " to " + at(now.GetEndPoint(1))
                + ". NOTHING from this call was kept.");
    };

    // The line's own references, read from its geometry in the plan.
    Curve seen = null;
    var geometry = made.get_Geometry(new Options { ComputeReferences = true, IncludeNonVisibleObjects = true, View = plan });
    if (geometry != null)
        foreach (GeometryObject piece in geometry)
            if (piece is Line && ((Line)piece).Reference != null) seen = (Curve)piece;
    var lineReference = seen == null ? null : seen.Reference;
    var startReference = seen == null ? null : seen.GetEndPointReference(0);
    var endReference = seen == null ? null : seen.GetEndPointReference(1);
    if (lineReference == null || startReference == null || endReference == null)
        throw new InvalidOperationException("Revit gave no reference to the reference line"
            + (lineReference == null ? "" : startReference == null ? "'s start" : "'s end") + " in \"" + plan.Name
            + "\", so it cannot be locked or dimensioned. NOTHING from this call was kept.");

    // THE START, LOCKED to the two planes - the end point alone.
    foreach (var rp in namedStart)
    {
        Dimension alignment;
        try { alignment = doc.FamilyCreate.NewAlignment(plan, rp.GetReference(), startReference); }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Revit would not lock the reference line's start to \"" + ownName(rp)
                + "\": " + ex.Message + " NOTHING from this call was kept.");
        }
        doc.Regenerate();
        if (alignment == null || !alignment.IsLocked)
            throw new InvalidOperationException("The reference line's start was aligned to \"" + ownName(rp) + "\" but "
                + "the lock reads back open. NOTHING from this call was kept.");
        stillThere("when its start was locked to \"" + ownName(rp) + "\"");
        labelled.Add("start locked to \"" + ownName(rp) + "\"");
    }

    // THE ANGLE: an angular dimension from the plane to the line, on an arc
    // between them on the side the parameter holds, then its label.
    var radius = Math.Max(5.0 / 304.8, Math.Min(lengthMm / 304.8 * 0.4, 300.0 / 304.8));
    Dimension angleDimension;
    try
    {
        var arc = Arc.Create(start + measuredFrom * radius, start + direction * radius,
            start + (measuredFrom + direction).Normalize() * radius);
        angleDimension = doc.FamilyCreate.NewAngularDimension(plan, arc, angleFrom.GetReference(), lineReference);
        doc.Regenerate();
        stillThere("when the angle from \"" + ownName(angleFrom) + "\" was dimensioned");
        angleDimension.FamilyLabel = angleLabel;
        doc.Regenerate();
    }
    catch (InvalidOperationException) { throw; }
    catch (Exception ex)
    {
        throw new InvalidOperationException("Revit refused the angle between \"" + ownName(angleFrom) + "\" and the "
            + "reference line: " + ex.Message + " NOTHING from this call was kept.");
    }
    stillThere("when the angle was labelled \"" + angleLabel.Definition.Name + "\"");
    var angleRead = angleDimension.Value.HasValue ? angleDimension.Value.Value / degree : double.NaN;
    if (angleDimension.FamilyLabel == null || angleDimension.FamilyLabel.Id != angleLabel.Id
            || !(Math.Abs(angleRead - angleHeld) < 0.01))
        throw new InvalidOperationException("The angle dimension reads back " + plain(angleRead) + " degrees labelled "
            + (angleDimension.FamilyLabel == null ? "by nothing" : "\"" + angleDimension.FamilyLabel.Definition.Name + "\"")
            + ", not " + plain(angleHeld) + " labelled \"" + angleLabel.Definition.Name + "\". NOTHING from this call "
            + "was kept.");
    var fromSide = Math.Abs(measuredFrom.X) > 1e-6 ? (measuredFrom.X > 0 ? "+X" : "-X") : (measuredFrom.Y > 0 ? "+Y" : "-Y");
    labelled.Add("angle " + plain(angleHeld) + " degrees from \"" + ownName(angleFrom) + "\", measured from its "
        + fromSide + " side - a smaller value turns the line toward " + fromSide + ", labelled \""
        + angleLabel.Definition.Name + "\"");

    // THE LENGTH, when asked: an aligned dimension end to end beside the line.
    if (lengthLabel != null)
    {
        var aside = XYZ.BasisZ.CrossProduct(direction).Normalize() * Math.Max(10.0 / 304.8, lengthMm / 304.8 * 0.2);
        Dimension lengthDimension;
        try
        {
            var ends = new ReferenceArray();
            ends.Append(startReference);
            ends.Append(endReference);
            lengthDimension = doc.FamilyCreate.NewDimension(plan, Line.CreateBound(start + aside, end + aside), ends);
            doc.Regenerate();
            stillThere("when its length was dimensioned");
            lengthDimension.FamilyLabel = lengthLabel;
            doc.Regenerate();
        }
        catch (InvalidOperationException) { throw; }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Revit refused the reference line's length dimension: " + ex.Message
                + " NOTHING from this call was kept.");
        }
        stillThere("when its length was labelled \"" + lengthLabel.Definition.Name + "\"");
        var lengthRead = lengthDimension.Value.HasValue ? lengthDimension.Value.Value : double.NaN;
        if (lengthDimension.FamilyLabel == null || lengthDimension.FamilyLabel.Id != lengthLabel.Id
                || !(Math.Abs(lengthRead - lengthMm / 304.8) < fine))
            throw new InvalidOperationException("The length dimension reads back " + mm(lengthRead) + " mm, not "
                + plain(lengthMm) + " mm labelled \"" + lengthLabel.Definition.Name + "\". NOTHING from this call was kept.");
        labelled.Add("length " + plain(lengthMm) + " mm labelled \"" + lengthLabel.Definition.Name + "\"");
    }

    // NOTHING ELSE MOVED.
    var after = extents();
    foreach (var pair in before)
    {
        BoundingBoxXYZ now;
        if (!after.TryGetValue(pair.Key, out now))
            throw new InvalidOperationException("Making the reference line took away a form of the family (id "
                + pair.Key + "). NOTHING from this call was kept.");
        if (now.Min.DistanceTo(pair.Value.Min) > fine || now.Max.DistanceTo(pair.Value.Max) > fine)
            throw new InvalidOperationException("Making the reference line moved a form of the family (id " + pair.Key
                + "): it spanned " + at(pair.Value.Min) + " to " + at(pair.Value.Max) + " and now " + at(now.Min) + " to "
                + at(now.Max) + ". NOTHING from this call was kept.");
    }

    // ITS FOUR WORK PLANES, by name.
    var planes = planesOf((CurveElement)doc.GetElement(made.Id));
    var words = new[] { "Start", "End", "Flat", "Upright" };
    var missing = words.Where(w => !planes.Any(p => p.Item1 == w)).ToList();
    if (missing.Count > 0)
        throw new InvalidOperationException("Revit gave " + planes.Count + " of the reference line's four work planes - "
            + "not its " + string.Join(", ", missing) + " plane - on Revit " + doc.Application.VersionNumber + ", so a form "
            + "cannot be sketched on it by name. NOTHING from this call was kept.");
    foreach (var word in words)
    {
        var p = planes.First(q => q.Item1 == word);
        workPlanes.Add("Reference Line " + lineId + " " + word + " - facing " + way(p.Item3.Normal) + ", through "
            + at(p.Item3.Origin));
    }

    findings.Add("Made a reference line from " + at(start) + " to " + at(end) + " in \"" + plan.Name + "\": "
        + string.Join("; ", labelled) + ". Each step was read back with the line where it was drawn, and no form of the "
        + "family moved.");
    findings.Add("Its work planes, by the names CREATE_FAMILY_FORMS takes as workPlane: \"Reference Line " + lineId
        + " End\" (square to the line at its far end), \"... Start\", \"... Flat\" and \"... Upright\". A form sketched "
        + "on the End plane turns with the line when \"" + angleLabel.Definition.Name + "\" changes; build it while the "
        + "angle is square (" + plain(angleHeld) + " degrees now), because a profile is written in the model's own "
        + "coordinates.");
    findings.Add("Labelled is not yet proved to FOLLOW: change \"" + angleLabel.Definition.Name + "\""
        + (lengthLabel == null ? "" : " and \"" + lengthLabel.Definition.Name + "\"")
        + " in Family Types and read the line and every form back (REPORT_FAMILY_FORMS).");
}
else
{
    findings.Add(refused);
}
