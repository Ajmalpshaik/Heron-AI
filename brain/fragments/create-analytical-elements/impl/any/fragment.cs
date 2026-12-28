// NOT STANDALONE. Assumes `doc`, `elements`, `kind`, `points`, `level` and
// `type` are in scope, and leaves `created`, `createdIds`, `report`, `refused`,
// `leftOut` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION and never opens one (Golden Rule 16).
//
// WHAT IT DOES. Analyze > Analytical Model. With beams, columns, walls or floors
// handed in and no points, each gets its analytical element, tied to it. With
// points, or for a link, it draws ONE analytical element tied to nothing -
//
//   member  a line between exactly two points       AnalyticalMember.Create
//   panel   a closed outline through three or more  AnalyticalPanel.Create
//           corners, the last joined back to the first
//   link    between exactly two analytical nodes    AnalyticalLink.Create
//           selected, of a link type named
//
// - and reads it back from the model: its id, a member's ends or a panel's
// corners in millimetres, a link's ends and its two nodes.
//
// POINTS ARRIVE IN FEET. They are typed "x,y,z; x,y,z" in millimetres and the
// add-in converts them (RevitFragment.ManyPoints); they are reported back in
// millimetres (/ 304.8 the other way, D-20).
//
// NEVER GUESSED (D-33). A level is used only when named, and then every
// point's height is measured up from it; a name that is not a level is refused
// with every level's name. A link's type is named - left out, refused with
// every analytical link type's name.
//
// NEVER DELETES OR CHANGES AN ELEMENT ALREADY THERE, physical or analytical.
// The two nodes a link joins are read, never moved.
//
// RELEASES: 2023-2027, the card's claim (tools/api-surface --members,
// 2026-11-02). AnalyticalMember and AnalyticalPanel do not exist on 2020 to
// 2022, so this is never compiled or run there - Heron refuses the card on
// those releases by name.
//
// AN ElementId IS COMPARED WITH ==, NEVER READ AS A NUMBER.

var created = 0;
var createdIds = new List<ElementId>();
var report = "";
var refused = new List<string>();
var leftOut = new List<string>();
var findings = new List<string>();

var invariant = System.Globalization.CultureInfo.InvariantCulture;
Func<double, string> mm = feet => Math.Round(feet * 304.8, 0).ToString("0", invariant);
Func<XYZ, string> pt = p => p == null ? "?" : "(" + mm(p.X) + ", " + mm(p.Y) + ", " + mm(p.Z) + ") mm";
Func<string, string> quoted = n => "\"" + (n ?? "") + "\"";
Func<Element, string> describe = e => e == null ? "?" : (e.Category == null ? "" : e.Category.Name + " ") + quoted(e.Name) + " (" + e.Id + ")";
var ok = true;

// ---- Kind ----------------------------------------------------------------------
var k = (kind ?? "").Trim().ToLowerInvariant();
if (k == "analytical member" || k == "line" || k == "stick") k = "member";
if (k == "analytical panel" || k == "surface") k = "panel";
if (k == "analytical link") k = "link";
var isMember = k == "member";
var isPanel = k == "panel";
var isLink = k == "link";
// FROM THE ELEMENTS THEMSELVES (version 2): no points typed, and beams, columns,
// walls or floors handed in. Points typed are drawn as version 1 drew them, and
// what is selected is then not read.
var fromElements = !isLink && !(points ?? new List<XYZ>()).Any(p => p != null) && (elements ?? new List<Element>()).Any(e => e != null);
if (k.Length == 0 && !fromElements)
{
    refused.Add("Nothing says what to draw. Select the beams, columns, walls or floors and ask again, or type the points and "
        + "say member (two points) or panel (three or more corners). Nothing was drawn.");
    ok = false;
}
else if (k.Length > 0 && !isMember && !isPanel && !isLink)
{
    refused.Add(quoted(kind) + " is not a kind of analytical element Heron draws - member, panel or link. Nothing was drawn.");
    ok = false;
}

// `absent: none` arrives as the text "none" when left out (FRAGMENT-ISSUES row 5b-1432).
var levelName = (level ?? "").Trim();
if (levelName.ToLowerInvariant() == "none") levelName = "";
var typeName = (type ?? "").Trim();
if (typeName.ToLowerInvariant() == "none") typeName = "";

var given = (points ?? new List<XYZ>()).Where(p => p != null).ToList();
var picked = (elements ?? new List<Element>()).Where(e => e != null).ToList();

// ---- Level, when named ---------------------------------------------------------------
var levels = new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<Level>()
    .OrderBy(l => l.ProjectElevation).ToList();
Level onLevel = null;
if (ok && levelName.Length > 0)
{
    if (isLink)
    {
        refused.Add("A link joins two analytical nodes where they are, so a level means nothing to it - leave the level out. Nothing was drawn.");
        ok = false;
    }
    else if (fromElements)
    {
        refused.Add("An element's analytical element is drawn where the element stands, so a level means nothing to it - leave the level out. Nothing was drawn.");
        ok = false;
    }
    else
    {
        onLevel = levels.FirstOrDefault(l => string.Equals(l.Name, levelName, StringComparison.OrdinalIgnoreCase));
        if (onLevel == null)
        {
            refused.Add("There is no level called " + quoted(levelName) + ". The levels are: "
                + (levels.Count == 0 ? "(none)" : string.Join(", ", levels.Select(l => quoted(l.Name) + " at " + mm(l.ProjectElevation) + " mm")))
                + ". Nothing was drawn.");
            ok = false;
        }
    }
}
if (ok && typeName.Length > 0 && !isLink)
{
    refused.Add("A type is only read for a link; an analytical " + (k.Length == 0 ? "element" : k) + " is drawn with Revit's own settings, which "
        + "its Properties show afterwards. Leave the type out. Nothing was drawn.");
    ok = false;
}

var lift = onLevel == null ? 0.0 : onLevel.ProjectElevation;
var at = given.Select(p => new XYZ(p.X, p.Y, p.Z + lift)).ToList();

// ---- Draw from the elements, and tie each in the same change ------------------------------
// Beam or brace: its location line. Column: its insertion point, from its base level and
// offset to its top level and offset; a slanted one, its own line. Wall: the middle of its
// thickness, its outline or edited profile. Floor or foundation slab: its sketch, on its
// top face. EACH ELEMENT IS ONE STEP: drawn, tied, read back, or taken back whole and
// named. A tie alone is a change Revit does not count, so Heron cannot keep one; drawn
// and tied together, the drawing is counted and the tie stays with it (row 5b-3151).
var within = 1.0 / 304.8;
if (ok && fromElements)
{
    var ties = AnalyticalToPhysicalAssociationManager.GetAnalyticalToPhysicalAssociationManager(doc);
    if (ties == null)
    {
        refused.Add("Revit gave no analytical-to-physical association manager for this model. Nothing was drawn.");
        ok = false;
    }
    Func<Element, BuiltInParameter, double?> number = (e, id) => { var p = e.get_Parameter(id); return p == null || p.StorageType != StorageType.Double ? (double?)null : p.AsDouble(); };
    Func<Element, BuiltInParameter, BuiltInParameter, double?> heightOf = (e, levelId, offsetId) =>
    {
        var p = e.get_Parameter(levelId);
        var on = p == null || p.StorageType != StorageType.ElementId ? null : doc.GetElement(p.AsElementId()) as Level;
        return on == null ? (double?)null : on.ProjectElevation + (number(e, offsetId) ?? 0.0);
    };
    Func<Element, BuiltInParameter, bool> yes = (e, id) => { var p = e.get_Parameter(id); return p != null && p.StorageType == StorageType.Integer && p.AsInteger() == 1; };
    // The corners a drawn element must read back, and what an untied one already there reads.
    Func<Element, List<XYZ>> cornersOf = e =>
    {
        try
        {
            if (e is AnalyticalMember) { var c = ((AnalyticalMember)e).GetCurve(); return new List<XYZ> { c.GetEndPoint(0), c.GetEndPoint(1) }; }
            if (e is AnalyticalPanel) return ((AnalyticalPanel)e).GetOuterContour().Select(c => c.GetEndPoint(0)).ToList();
        }
        catch (Exception) { }
        return new List<XYZ>();
    };
    Func<List<XYZ>, List<XYZ>, bool> sameCorners = (x, y) => x.Count > 0 && x.Count == y.Count
        && x.All(p => y.Any(q => q.DistanceTo(p) <= within)) && y.All(p => x.Any(q => q.DistanceTo(p) <= within));
    var loose = new List<KeyValuePair<ElementId, List<XYZ>>>();
    if (ok)
        foreach (var there in new FilteredElementCollector(doc).OfClass(typeof(AnalyticalMember)).ToElements()
            .Concat(new FilteredElementCollector(doc).OfClass(typeof(AnalyticalPanel)).ToElements()))
            if (!ties.HasAssociation(there.Id)) loose.Add(new KeyValuePair<ElementId, List<XYZ>>(there.Id, cornersOf(there)));

    // A flat outline as numbers along u and v: its area, and whether a point is inside.
    Func<IEnumerable<Curve>, XYZ, XYZ, List<double[]>> flat = (curves, u, v) =>
        curves.SelectMany(c => { var t = c.Tessellate(); return t.Take(t.Count - 1); }).Select(p => new[] { p.DotProduct(u), p.DotProduct(v) }).ToList();
    Func<List<double[]>, double> areaOf = p => Math.Abs(Enumerable.Range(0, p.Count).Sum(i => p[i][0] * p[(i + 1) % p.Count][1] - p[(i + 1) % p.Count][0] * p[i][1])) / 2;
    Func<double[], List<double[]>, bool> inside = (q, p) =>
    {
        var isIn = false;
        for (int i = 0, j = p.Count - 1; i < p.Count; j = i++)
            if ((p[i][1] > q[1]) != (p[j][1] > q[1]) && q[0] < (p[j][0] - p[i][0]) * (q[1] - p[i][1]) / (p[j][1] - p[i][1]) + p[i][0]) isIn = !isIn;
        return isIn;
    };

    var doneIds = new List<ElementId>();
    foreach (var e in picked)
    {
        if (!ok) break;
        if (doneIds.Contains(e.Id)) continue;
        doneIds.Add(e.Id);
        var what = describe(e);
        var why = "";                               // why it is left out, in one sentence
        var notes = new List<string>();             // what is drawn and not quite as the body stands
        Curve along = null;                         // a member's line, or a curved wall's
        var height = 0.0;                           // a curved wall's
        var outlines = new List<List<Curve>>();     // a panel's outline, then its holes
        var expected = new List<XYZ>();
        var isMemberHere = false;
        ElementId sectionId = null, materialId = null;
        var thick = 0.0;
        var role = AnalyticalStructuralRole.Unset;

        try
        {
            if (AnalyticalToPhysicalAssociationManager.IsAnalyticalElement(doc, e.Id)) why = "it is an analytical element itself; select the beam, column, wall or floor";
            else if (ties.HasAssociation(e.Id)) why = "it has its analytical element already (" + ties.GetAssociatedElementId(e.Id) + ")";
            else if (doc.IsWorkshared)
            {
                string owner;
                if (WorksharingUtils.GetCheckoutStatus(doc, e.Id, out owner) == CheckoutStatus.OwnedByOtherUser) why = "it is borrowed by another user (" + owner + ")";
            }

            var piece = e as FamilyInstance;
            var wall = e as Wall;
            var slab = e as Floor;
            if (why != "") { }
            else if (piece != null && (piece.StructuralType == StructuralType.Beam || piece.StructuralType == StructuralType.Brace
                || piece.StructuralType == StructuralType.Column || (e.Category != null && e.Category.Id == new ElementId(BuiltInCategory.OST_Columns))))
            {
                isMemberHere = true;
                var isBeam = piece.StructuralType == StructuralType.Beam || piece.StructuralType == StructuralType.Brace;
                role = piece.StructuralType == StructuralType.Beam ? AnalyticalStructuralRole.StructuralRoleBeam
                    : isBeam ? AnalyticalStructuralRole.StructuralRoleMember : AnalyticalStructuralRole.StructuralRoleColumn;
                if (isBeam || piece.StructuralType == StructuralType.Column) sectionId = piece.GetTypeId();
                materialId = piece.StructuralMaterialId;
                var onCurve = piece.Location as LocationCurve;
                var onPoint = piece.Location as LocationPoint;
                if (onCurve != null) along = onCurve.Curve;
                else if (!isBeam && onPoint != null)
                {
                    var from = heightOf(e, BuiltInParameter.FAMILY_BASE_LEVEL_PARAM, BuiltInParameter.FAMILY_BASE_LEVEL_OFFSET_PARAM);
                    var to = heightOf(e, BuiltInParameter.FAMILY_TOP_LEVEL_PARAM, BuiltInParameter.FAMILY_TOP_LEVEL_OFFSET_PARAM);
                    if (from == null || to == null) why = "its base or top level does not read";
                    else if (to.Value - from.Value <= within) why = "its top (" + mm(to.Value) + " mm) is not above its base (" + mm(from.Value) + " mm)";
                    else along = Line.CreateBound(new XYZ(onPoint.Point.X, onPoint.Point.Y, from.Value), new XYZ(onPoint.Point.X, onPoint.Point.Y, to.Value));
                    for (var end = 0; end < 2 && why == ""; end++)
                        if (ColumnAttachment.GetColumnAttachment(piece, end) != null)
                            notes.Add("its " + (end == 0 ? "base" : "top") + " is attached, and the line stops at its level and offset, not where it is attached");
                }
                else why = "it has no line to draw on";
                if (why == "" && !AnalyticalMember.IsValidCurve(along)) why = "Revit takes a line, an arc or an ellipse for an analytical member, and this one runs on another curve";
                if (why == "") expected = new List<XYZ> { along.GetEndPoint(0), along.GetEndPoint(1) };
            }
            else if (wall != null)
            {
                role = AnalyticalStructuralRole.StructuralRoleWall;
                var centre = wall.Location as LocationCurve;
                var section = wall.get_Parameter(BuiltInParameter.WALL_CROSS_SECTION);
                var from = heightOf(e, BuiltInParameter.WALL_BASE_CONSTRAINT, BuiltInParameter.WALL_BASE_OFFSET);
                var tall = number(e, BuiltInParameter.WALL_USER_HEIGHT_PARAM);
                if (wall.WallType == null || wall.WallType.Kind != WallKind.Basic) why = "it is a curtain or stacked wall, which has no one middle to draw on; type a panel's corners instead";
                else if (section != null && section.AsInteger() != (int)WallCrossSection.Vertical) why = "it is slanted or tapered; type a panel's corners instead";
                else if (yes(e, BuiltInParameter.WALL_TOP_IS_ATTACHED) || yes(e, BuiltInParameter.WALL_BOTTOM_IS_ATTACHED)) why = "its top or base is attached, so its outline is not its own; detach it, or type a panel's corners instead";
                else if (centre == null || centre.Curve == null || from == null || tall == null || tall.Value <= within) why = "its line, base or height does not read";
                else
                {
                    thick = wall.Width;
                    var layers = wall.WallType.GetCompoundStructure();
                    if (layers != null && layers.StructuralMaterialIndex >= 0) materialId = layers.GetMaterialId(layers.StructuralMaterialIndex);
                    var line0 = centre.Curve as Line;
                    var arc0 = centre.Curve as Arc;
                    var sides = new[] { ShellLayerType.Exterior, ShellLayerType.Interior }.Select(side => HostObjectUtils.GetSideFaces(wall, side)
                        .Select(r => wall.GetGeometryObjectFromReference(r)).OfType<Face>().FirstOrDefault()).ToList();
                    var profile = wall.SketchId == ElementId.InvalidElementId ? null : doc.GetElement(wall.SketchId) as Sketch;
                    if (line0 != null)
                    {
                        // The middle is measured from its two faces: which line of the wall Revit
                        // hands out was not seen, and the faces answer it either way.
                        var o = wall.Orientation;
                        var faces = sides.OfType<PlanarFace>().ToList();
                        var shift = 0.0;
                        if (faces.Count == 2) shift = faces.Average(f => (f.Origin - line0.GetEndPoint(0)).DotProduct(o));
                        else notes.Add("its two faces do not read, so the panel stands on its location line, not surely the middle of its thickness");
                        var p0 = line0.GetEndPoint(0) + o * shift;
                        var p1 = line0.GetEndPoint(1) + o * shift;
                        if (profile != null)
                            foreach (CurveArray loop in profile.Profile)
                                outlines.Add(loop.Cast<Curve>().Select(c => c.CreateTransformed(Transform.CreateTranslation(o * (p0 - c.GetEndPoint(0)).DotProduct(o)))).ToList());
                        else
                        {
                            var q = new[] { new XYZ(p0.X, p0.Y, from.Value), new XYZ(p1.X, p1.Y, from.Value),
                                new XYZ(p1.X, p1.Y, from.Value + tall.Value), new XYZ(p0.X, p0.Y, from.Value + tall.Value) };
                            outlines.Add(Enumerable.Range(0, 4).Select(i => (Curve)Line.CreateBound(q[i], q[(i + 1) % 4])).ToList());
                        }
                    }
                    else if (arc0 != null && profile == null)
                    {
                        var round = sides.OfType<Face>().Select(f => f.GetSurface() as CylindricalSurface).Where(s => s != null).ToList();
                        var grow = round.Count == 2 ? round.Average(s => s.Radius) / arc0.Radius : 1.0;
                        if (round.Count != 2) notes.Add("its two faces do not read, so the panel stands on its location line, not surely the middle of its thickness");
                        Func<XYZ, XYZ> moved = p => { var q = arc0.Center + (p - arc0.Center) * grow; return new XYZ(q.X, q.Y, from.Value); };
                        along = Arc.Create(moved(arc0.GetEndPoint(0)), moved(arc0.GetEndPoint(1)), moved(arc0.Evaluate(0.5, true)));
                        height = tall.Value;
                        expected = new[] { along.GetEndPoint(0), along.GetEndPoint(1) }.SelectMany(p => new[] { p, p + XYZ.BasisZ * height }).ToList();
                    }
                    else why = "it is curved with an edited profile, or runs on another curve than a line or an arc; type a panel's corners instead";
                    var holes = wall.FindInserts(true, false, false, false).Count;
                    if (holes > 0) notes.Add(holes + " door, window or opening in it is not cut out of the panel");
                }
            }
            else if (slab != null)
            {
                role = AnalyticalStructuralRole.StructuralRoleFloor;
                thick = number(e, BuiltInParameter.FLOOR_ATTR_THICKNESS_PARAM) ?? 0.0;
                var layers = slab.FloorType == null ? null : slab.FloorType.GetCompoundStructure();
                if (layers != null && layers.StructuralMaterialIndex >= 0) materialId = layers.GetMaterialId(layers.StructuralMaterialIndex);
                var sketch = doc.GetElement(slab.SketchId) as Sketch;
                var tops = HostObjectUtils.GetTopFaces(slab).Select(r => slab.GetGeometryObjectFromReference(r)).ToList();
                var top = tops.OfType<PlanarFace>().FirstOrDefault();
                if (sketch == null) why = "its sketch does not read";
                else if (top == null || tops.Any(f => !(f is PlanarFace) || Math.Abs((((PlanarFace)f).Origin - top.Origin).DotProduct(top.FaceNormal)) > within
                    || !((PlanarFace)f).FaceNormal.IsAlmostEqualTo(top.FaceNormal))) why = "its top is not one flat face, as after Modify Sub Elements; type a panel's corners for each flat part";
                else
                {
                    // Straight up or down onto the plane of the top face.
                    Func<XYZ, double> up = p => (top.Origin - p).DotProduct(top.FaceNormal) / top.FaceNormal.Z;
                    var level0 = Math.Abs(top.FaceNormal.Z) > 1 - 1e-9;
                    foreach (CurveArray loop in sketch.Profile)
                    {
                        var on = new List<Curve>();
                        foreach (Curve c in loop)
                            if (level0) on.Add(c.CreateTransformed(Transform.CreateTranslation(XYZ.BasisZ * up(c.GetEndPoint(0)))));
                            else if (c is Line) on.Add(Line.CreateBound(c.GetEndPoint(0) + XYZ.BasisZ * up(c.GetEndPoint(0)), c.GetEndPoint(1) + XYZ.BasisZ * up(c.GetEndPoint(1))));
                            else why = "it slopes and its outline has a curve; type a panel's corners instead";
                        outlines.Add(on);
                    }
                    var holes = slab.FindInserts(true, false, false, false).Count;
                    if (holes > 0) notes.Add(holes + " opening in it, drawn apart from its sketch, is not cut out of the panel");
                }
            }
            else why = "Heron draws a beam, a brace, a column, a wall, a floor or a foundation slab, and this is none of them"
                + (e is BeamSystem || e is Truss ? "; select its beams" : "; type the points instead");

            if (why == "" && !isMemberHere && along == null)
            {
                var u = wall != null ? wall.Orientation.CrossProduct(XYZ.BasisZ) : XYZ.BasisX;
                var v = wall != null ? XYZ.BasisZ : XYZ.BasisY;
                outlines = outlines.Where(l => l.Count > 0).OrderByDescending(l => areaOf(flat(l, u, v))).ToList();
                if (outlines.Count == 0) why = "its outline does not read";
                else
                {
                    var outer = flat(outlines[0], u, v);
                    if (outlines.Skip(1).Any(l => !inside(flat(l, u, v)[0], outer))) why = "it is drawn as more than one separate area, and one panel is one area; draw it as an element for each";
                    else expected = outlines[0].Select(c => c.GetEndPoint(0)).ToList();
                }
            }
            if (why == "" && isMember && !isMemberHere) why = "it makes a panel, and member was asked";
            if (why == "" && isPanel && isMemberHere) why = "it makes a member, and panel was asked";
            if (why == "")
            {
                var there = loose.Where(l => sameCorners(l.Value, expected)).Select(l => l.Key).FirstOrDefault();
                if (there != null) why = "analytical element " + there + ", tied to nothing, stands on the same line or outline already, and a second would "
                    + "double it; delete that one and ask again, or tie the two in Revit with Associate";
            }
        }
        catch (Exception ex) { why = "its line or outline would not read: " + ex.Message; }
        if (why != "") { leftOut.Add(what + ": " + why); continue; }

        Element drawn = null;
        var broken = "";
        using (var step = new SubTransaction(doc))
        {
            step.Start();
            try
            {
                if (isMemberHere) drawn = AnalyticalMember.Create(doc, along);
                else if (along != null) drawn = AnalyticalPanel.Create(doc, along, XYZ.BasisZ * height);
                else drawn = AnalyticalPanel.Create(doc, CurveLoop.Create(outlines[0]));

                // Its section, material, thickness and role, as the element's own. One Revit
                // will not take is named, and the drawing stays.
                var one = (AnalyticalElement)drawn;
                Action<string, Action> give = (name, set) => { try { set(); } catch (Exception ex) { notes.Add("its " + name + " was not taken over: " + ex.Message); } };
                if (isMemberHere && sectionId != null) give("section type", () => ((AnalyticalMember)one).SectionTypeId = sectionId);
                if (materialId != null && materialId != ElementId.InvalidElementId) give("material", () => one.MaterialId = materialId);
                if (!isMemberHere && thick > 0) give("thickness", () => ((AnalyticalPanel)one).Thickness = thick);
                give("structural role", () => one.StructuralRole = role);

                try { doc.Regenerate(); } catch (Exception ex) { broken = ex.Message; }
                if (broken == "")
                {
                    foreach (var hole in outlines.Skip(1)) AnalyticalOpening.Create(doc, CurveLoop.Create(hole), drawn.Id);
                    // Revit ties one by itself where Assisted Association is on.
                    if (!ties.HasAssociation(drawn.Id)) ties.AddAssociation(drawn.Id, e.Id);
                    try { doc.Regenerate(); } catch (Exception ex) { broken = ex.Message; }
                }
                if (broken == "")
                {
                    if (ties.GetAssociatedElementId(e.Id) != drawn.Id) why = "Revit drew it and did not tie it to the element";
                    else if (!sameCorners(cornersOf(drawn), expected)) why = "Revit drew it on another line or outline than the element's (" + string.Join("; ", cornersOf(drawn).Select(pt)) + ")";
                }
            }
            catch (Exception ex) { why = "Revit would not draw or tie it: " + ex.Message; }
            if (broken == "" && why == "") step.Commit(); else step.RollBack();
        }
        // A model Revit could not rebuild is not one to go on in.
        if (broken != "") throw new InvalidOperationException("Revit could not rebuild the model after the analytical element of " + what + ": " + broken + " Everything this call drew is taken back.");
        if (why != "") { leftOut.Add(what + ": " + why + ". It was taken back"); continue; }

        created++;
        createdIds.Add(drawn.Id);
        loose.Add(new KeyValuePair<ElementId, List<XYZ>>(drawn.Id, expected));
        findings.Add("Drew analytical " + (isMemberHere ? "member " : "panel ") + drawn.Id + " for " + what + ", tied to it: "
            + (isMemberHere ? "from " + pt(expected[0]) + " to " + pt(expected[1]) : expected.Count + " corners " + string.Join("; ", expected.Select(pt))
                + (outlines.Count > 1 ? ", " + (outlines.Count - 1) + " hole(s)" : "")) + "."
            + (notes.Count == 0 ? "" : " Note: " + string.Join("; ", notes) + "."));
    }
    if (created > 0) report = created + " analytical element(s) drawn and tied to their elements - read back from the model" + (leftOut.Count > 0 ? "; " + leftOut.Count + " left out" : "");
    if (leftOut.Count > 0) findings.Add("Left out, " + leftOut.Count + ": " + string.Join(". ", leftOut) + ".");
    if (ok && created == 0) refused.Add("Nothing was drawn. " + string.Join(". ", leftOut) + ".");
}

// ---- Draw from points --------------------------------------------------------------------
Element made = null;
if (fromElements) { }
else if (ok && isMember)
{
    if (at.Count != 2)
    {
        refused.Add("An analytical member is drawn between exactly two points; " + at.Count + " were given"
            + (at.Count == 0 ? "" : " (" + string.Join("; ", at.Select(pt)) + ")") + ". Type them as \"x,y,z; x,y,z\" in mm. Nothing was drawn.");
        ok = false;
    }
    else
    {
        Line line = null;
        try { line = Line.CreateBound(at[0], at[1]); }
        catch (Exception ex) { refused.Add("Revit cannot make a line from " + pt(at[0]) + " to " + pt(at[1]) + ": " + ex.Message + " Nothing was drawn."); ok = false; }
        if (ok && !AnalyticalMember.IsValidCurve(line))
        {
            refused.Add("Revit says a line from " + pt(at[0]) + " to " + pt(at[1]) + " cannot be an analytical member. Nothing was drawn.");
            ok = false;
        }
        if (ok)
        {
            try { made = AnalyticalMember.Create(doc, line); }
            catch (Exception ex) { refused.Add("Revit would not draw the analytical member: " + ex.Message + " Nothing was drawn."); ok = false; }
        }
    }
}
else if (ok && isPanel)
{
    if (at.Count < 3)
    {
        refused.Add("An analytical panel needs three or more corners; " + at.Count + " were given. Type them as "
            + "\"x,y,z; x,y,z; x,y,z\" in mm, in order round the outline. Nothing was drawn.");
        ok = false;
    }
    // METRES TYPED FOR MILLIMETRES (row 5b-2651, the limit of EDIT_FLOOR_BOUNDARY): only how
    // far the whole of it reaches, any way it stands.
    else if (at.Max(p => p.X) - at.Min(p => p.X) < 299.99 / 304.8 && at.Max(p => p.Y) - at.Min(p => p.Y) < 299.99 / 304.8
        && at.Max(p => p.Z) - at.Min(p => p.Z) < 299.99 / 304.8)
    {
        refused.Add("The whole outline is under 300 mm every way: " + string.Join("; ", at.Select(pt))
            + ". It looks like METRES, and a point is in MILLIMETRES - 6 m is 6000. Nothing was drawn.");
        ok = false;
    }
    else
    {
        CurveLoop outline = new CurveLoop();
        try
        {
            for (var i = 0; i < at.Count; i++) outline.Append(Line.CreateBound(at[i], at[(i + 1) % at.Count]));
        }
        catch (Exception ex)
        {
            refused.Add("Revit cannot close an outline through " + string.Join("; ", at.Select(pt)) + ": " + ex.Message
                + " - two corners may be the same, or the outline crosses itself. Nothing was drawn.");
            ok = false;
        }
        if (ok)
        {
            try { made = AnalyticalPanel.Create(doc, outline); }
            catch (Exception ex)
            {
                refused.Add("Revit would not draw an analytical panel through " + string.Join("; ", at.Select(pt)) + ": "
                    + ex.Message + " - the corners must lie in one flat plane. Nothing was drawn.");
                ok = false;
            }
        }
    }
}
else if (ok && isLink)
{
    var hubs = picked.Where(e => { try { return AnalyticalLink.IsValidHub(doc, e.Id); } catch { return false; } }).ToList();
    var linkTypes = new FilteredElementCollector(doc).OfClass(typeof(AnalyticalLinkType)).Cast<AnalyticalLinkType>()
        .OrderBy(t => t.Name).ToList();
    var linkType = typeName.Length == 0 ? null
        : linkTypes.FirstOrDefault(t => string.Equals(t.Name, typeName, StringComparison.OrdinalIgnoreCase));
    if (hubs.Count != 2 || picked.Count != 2)
    {
        refused.Add("A link joins exactly two analytical nodes, selected. " + picked.Count + " element(s) were selected"
            + (picked.Count == 0 ? "" : " (" + string.Join(", ", picked.Select(describe)) + ")") + ", " + hubs.Count
            + " of them an analytical node Revit can link. Select the two nodes and ask again. Nothing was drawn.");
        ok = false;
    }
    else if (linkType == null)
    {
        refused.Add((typeName.Length == 0 ? "No analytical link type was named" : "There is no analytical link type called " + quoted(typeName))
            + " - it is never guessed. The types are: "
            + (linkTypes.Count == 0 ? "(none)" : string.Join(", ", linkTypes.Select(t => quoted(t.Name)))) + ". Nothing was drawn.");
        ok = false;
    }
    else
    {
        try { made = AnalyticalLink.Create(doc, linkType.Id, hubs[0].Id, hubs[1].Id); }
        catch (Exception ex) { refused.Add("Revit would not link " + describe(hubs[0]) + " and " + describe(hubs[1]) + ": " + ex.Message + " Nothing was drawn."); ok = false; }
    }
}

// ---- Read it back ---------------------------------------------------------------------
if (made != null)
{
    try { doc.Regenerate(); } catch { }
    created = 1;
    createdIds.Add(made.Id);
    var line = "";
    if (made is AnalyticalMember)
    {
        Curve c = null;
        try { c = ((AnalyticalMember)made).GetCurve(); } catch { }
        line = "analytical member " + made.Id + (c == null ? ", its line not read back"
            : " from " + pt(c.GetEndPoint(0)) + " to " + pt(c.GetEndPoint(1)) + ", " + mm(c.Length) + " mm long");
    }
    else if (made is AnalyticalPanel)
    {
        var corners = new List<string>();
        try { foreach (Curve c in ((AnalyticalPanel)made).GetOuterContour()) corners.Add(pt(c.GetEndPoint(0))); } catch { }
        line = "analytical panel " + made.Id + (corners.Count == 0 ? ", its outline not read back"
            : " with " + corners.Count + " corners " + string.Join("; ", corners));
    }
    else if (made is AnalyticalLink)
    {
        var link = (AnalyticalLink)made;
        line = "analytical link " + made.Id + " from " + pt(link.Start) + " to " + pt(link.End)
            + ", nodes " + link.StartHubId + " and " + link.EndHubId + ", type " + quoted(typeName);
    }
    if (onLevel != null) line += ", heights measured from " + quoted(onLevel.Name) + " at " + mm(onLevel.ProjectElevation) + " mm";
    report = line + " - read back from the model";
    findings.Add("Drew " + line + ". It is tied to no physical element. To have one drawn and tied to a beam, column, wall or floor, select that element and leave the points out.");
}
if (created == 0) findings.Add("No analytical element was drawn - the model is as it was.");
