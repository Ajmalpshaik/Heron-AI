// NOT STANDALONE. Assumes `doc`, `elements`, `wallType`, `faces` and
// `locationLine` are in scope; leaves `created`, `createdIds`, `skipped`,
// `report`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). One call is one undo entry.
//
// WALL BY FACE on conceptual masses - Massing & Site > Wall by Face - one
// wall on each face chosen, of the wall type named.
//
// A curtain system type is refused by name - CREATE_CURTAIN_SYSTEM makes
// Curtain System by Face - and so is a floor or roof type: Floor by Face and
// Roof by Face have no API on any release, and REPORT_MASSES' outlines with
// CREATE_FLOOR are the route for a slab.
//
//   faces          sides (empty) - every face that does not face straight
//                  up or down; vertical - upright faces only, to within one
//                  degree
//   locationLine   finish face exterior (empty), finish face interior, wall
//                  centerline, core centerline, core exterior, core
//                  interior. Empty puts the wall's OUTSIDE face on the mass
//                  face - Heron's default, said in the answer, not Revit's.
//
// THE FACE REFERENCES COME FROM THE FAMILY'S OWN GEOMETRY -
// GeometryInstance.GetSymbolGeometry() with no transform, the only geometry
// RevitAPI.xml's remarks call "suitable for creating new Revit elements
// referencing the original element". The instance's transform turns the
// normals into the model's directions and touches nothing else. Solids the
// mass returns directly, not inside an instance, are used as they come.
//
// A FACE ALREADY CARRYING A WALL BY FACE, of any type, is skipped and the wall
// named, rather than given a second skin on top (version 2, row 5b-2743). It
// is read from where the walls STAND: version 1 asked GetJoinedElementIds, and
// on Revit 2024 that named none of them, so a second run doubled the walls. A
// wall is a wall by face when Revit's class says so - which its help keeps for
// faces that are not vertical - or its own "Related to Mass" does. Bare faces
// of the same mass still get their walls, and a wall drawn by hand is not one.
//
// READ BACK: every wall made is read again - its type and its area; one
// that does not read back fails the call and nothing is kept.

var created = 0;
var createdIds = new List<ElementId>();
var skipped = 0;
var refused = "";
var lines = new List<string>();
var findings = new List<string>();
var problems = new List<string>();

// The type, by "Family : Type" or by its type name.
var wantedName = (wallType ?? "").Trim();
Func<ElementType, bool> named = t =>
    string.Equals(t.Name, wantedName, StringComparison.OrdinalIgnoreCase)
    || string.Equals(t.FamilyName + " : " + t.Name, wantedName, StringComparison.OrdinalIgnoreCase)
    || string.Equals(t.FamilyName + ": " + t.Name, wantedName, StringComparison.OrdinalIgnoreCase);
var wallTypes = new FilteredElementCollector(doc).OfClass(typeof(WallType)).Cast<WallType>().Where(t => named(t)).ToList();
var otherTypes = new FilteredElementCollector(doc).WhereElementIsElementType().Cast<Element>()
    .Where(t => (t is FloorType || t is RoofType || t is CurtainSystemType) && named((ElementType)t)).ToList();
WallType type = null;
if (wantedName == "") problems.Add("No wall type was given.");
else if (wallTypes.Count == 0 && otherTypes.Any(t => t is CurtainSystemType))
    problems.Add("\"" + wantedName + "\" is a curtain system type - CREATE_CURTAIN_SYSTEM makes Curtain System by Face.");
else if (wallTypes.Count == 0 && otherTypes.Count > 0)
    problems.Add("\"" + wantedName + "\" is a floor or roof type. Floor by Face and Roof by Face have no API on any release - for a slab on a mass floor, REPORT_MASSES with withOutlines gives the outline CREATE_FLOOR takes; Roof by Face is done by hand.");
else if (wallTypes.Count == 0)
    problems.Add("No wall type is named \"" + wantedName + "\". Wall types: "
        + string.Join(", ", new FilteredElementCollector(doc).OfClass(typeof(WallType)).Cast<ElementType>().Select(t => t.Name).Take(15)) + ".");
else if (wallTypes.Count > 1)
    problems.Add("\"" + wantedName + "\" names " + wallTypes.Count + " wall types - write it as \"Family : Type\".");
else
{
    type = wallTypes[0];
    if (!FaceWall.IsWallTypeValidForFaceWall(doc, type.Id))
        problems.Add("\"" + type.Name + "\" (" + type.Kind + ") cannot be a wall by face - Revit's own check refuses it. A curtain wall on a mass is a curtain system - CREATE_CURTAIN_SYSTEM.");
}

// Which faces.
var kind = (faces ?? "").Trim().ToLowerInvariant();
if (kind == "") kind = "sides";
if (kind != "sides" && kind != "vertical")
    problems.Add("faces is sides or vertical - not \"" + faces + "\".");
Func<XYZ, bool> faceWanted = n =>
    (kind == "sides" && Math.Abs(n.Z) < 0.999) || (kind == "vertical" && Math.Abs(n.Z) < 0.0175);

// Where the wall sits on the face.
var line = WallLocationLine.FinishFaceExterior;
var lineText = (locationLine ?? "").Trim().ToLowerInvariant().Replace(":", "").Replace("-", " ");
if (lineText == "" || lineText == "finish face exterior") line = WallLocationLine.FinishFaceExterior;
else if (lineText == "finish face interior") line = WallLocationLine.FinishFaceInterior;
else if (lineText == "wall centerline" || lineText == "wall centreline") line = WallLocationLine.WallCenterline;
else if (lineText == "core centerline" || lineText == "core centreline") line = WallLocationLine.CoreCenterline;
else if (lineText == "core exterior" || lineText == "core face exterior") line = WallLocationLine.CoreExterior;
else if (lineText == "core interior" || lineText == "core face interior") line = WallLocationLine.CoreInterior;
else problems.Add("locationLine \"" + locationLine + "\" is not one of finish face exterior, finish face interior, wall centerline, core centerline, core exterior, core interior.");

var massCategory = new ElementId(BuiltInCategory.OST_Mass);
var massList = new List<FamilyInstance>();
foreach (var element in elements ?? new List<Element>())
{
    if (element == null) continue;
    var instance = element as FamilyInstance;
    if (instance == null || element.Category == null || element.Category.Id != massCategory) problems.Add(element.Id + " is not a mass.");
    else massList.Add(instance);
}
if (massList.Count == 0 && problems.Count == 0) problems.Add("No mass was given - select the masses, or hand on REPORT_MASSES' elements.");

// A mass's faces with their references, from the family's own geometry.
var options = new Options();
options.ComputeReferences = true;
options.DetailLevel = ViewDetailLevel.Fine;
Func<Face, Transform, XYZ> normalOf = (f, t) =>
{
    XYZ n;
    var flat = f as PlanarFace;
    if (flat != null) n = flat.FaceNormal;
    else
    {
        var box = f.GetBoundingBox();
        n = f.ComputeNormal((box.Min + box.Max) / 2);
    }
    return t == null ? n : t.OfVector(n);
};
Func<FamilyInstance, List<Tuple<Reference, XYZ, Face, Transform>>> facesOf = mass =>
{
    var found = new List<Tuple<Reference, XYZ, Face, Transform>>();
    Action<GeometryElement, Transform> take = (g, t) =>
    {
        if (g == null) return;
        foreach (var obj in g)
        {
            var solid = obj as Solid;
            if (solid == null || solid.Volume <= 1e-9) continue;
            foreach (Face face in solid.Faces)
                if (face.Reference != null) found.Add(Tuple.Create(face.Reference, normalOf(face, t), face, t));
        }
    };
    var top = mass.get_Geometry(options);
    take(top, null);
    if (top != null)
        foreach (var obj in top)
        {
            var nested = obj as GeometryInstance;
            if (nested != null) take(nested.GetSymbolGeometry(), nested.Transform);
        }
    return found;
};

// ---- the walls by face standing already, read once, before anything is made ----
const double Millimetre = 1.0 / 304.8;
Func<Element, bool> isByFace = w =>
{
    if (w is FaceWall) return true;
    try
    {
        var related = w.get_Parameter(BuiltInParameter.RELATED_TO_MASS);
        return related != null && related.AsInteger() == 1;
    }
    catch (Exception) { return false; }
};
Func<BoundingBoxXYZ, BoundingBoxXYZ, bool> overlaps = (a, b) => a != null && b != null
    && a.Min.X <= b.Max.X + Millimetre && b.Min.X <= a.Max.X + Millimetre
    && a.Min.Y <= b.Max.Y + Millimetre && b.Min.Y <= a.Max.Y + Millimetre
    && a.Min.Z <= b.Max.Z + Millimetre && b.Min.Z <= a.Max.Z + Millimetre;
var standing = problems.Count > 0 ? new List<Element>()
    : new FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_Walls).WhereElementIsNotElementType()
        .Cast<Element>().Where(w => isByFace(w)).ToList();

// A wall's two skins: its large faces. Its ends and its top are left out - the
// end of the wall next door lies on this mass face too, and is not a wall on it.
Func<Element, List<Face>> skinsOf = w =>
{
    var all = new List<Face>();
    try
    {
        var shape = w.get_Geometry(new Options { DetailLevel = ViewDetailLevel.Fine });
        if (shape != null)
            foreach (var obj in shape)
            {
                var solid = obj as Solid;
                if (solid != null && solid.Volume > 1e-9) foreach (Face face in solid.Faces) all.Add(face);
            }
    }
    catch (Exception) { all.Clear(); }
    if (all.Count == 0) return all;
    var largest = all.Max(f => f.Area);
    return all.Where(f => f.Area >= largest / 2).ToList();
};
// Points spread over a face, in the model's own coordinates.
Func<Face, Transform, List<XYZ>> pointsOn = (face, placed) =>
{
    var points = new List<XYZ>();
    try
    {
        var box = face.GetBoundingBox();
        for (var i = 0; i < 9; i++)
            for (var j = 0; j < 9; j++)
            {
                var uv = new UV(box.Min.U + (box.Max.U - box.Min.U) * (i + 0.5) / 9, box.Min.V + (box.Max.V - box.Min.V) * (j + 0.5) / 9);
                if (!face.IsInside(uv)) continue;
                var point = face.Evaluate(uv);
                points.Add(placed == null ? point : placed.OfPoint(point));
            }
    }
    catch (Exception) { points.Clear(); }
    return points;
};
// A wall is on a mass face when half of that face or more has the wall's skin on
// it to 5 mm, or lies inside the wall's thickness - a wall placed by its centre
// line. A door cut through the wall does not hide it.
Func<List<XYZ>, List<Face>, double, bool> carries = (points, skins, width) =>
{
    if (points.Count == 0 || skins.Count == 0) return false;
    var on = 0;
    foreach (var point in points)
    {
        var away = new List<double>();
        foreach (var skin in skins)
        {
            try { var hit = skin.Project(point); if (hit != null) away.Add(hit.Distance); } catch (Exception) { }
        }
        away.Sort();
        if (away.Count > 0 && away[0] <= 5 * Millimetre) on++;
        else if (away.Count > 1 && width > 0 && away[0] + away[1] <= width + 10 * Millimetre) on++;
    }
    return on * 2 >= points.Count;
};
Func<Element, double> widthOf = w =>
{
    try { var own = doc.GetElement(w.GetTypeId()) as WallType; return own == null ? 0 : own.Width; } catch (Exception) { return 0; }
};
Func<Element, string> typeOf = w =>
{
    try { var own = doc.GetElement(w.GetTypeId()); return own == null ? "" : " \"" + own.Name + "\""; } catch (Exception) { return ""; }
};

// A mass that carries walls of the type asked on every face is as asked already:
// nothing to do, which is no refusal.
var soAlready = false;
if (problems.Count == 0)
{
    var step = new SubTransaction(doc);
    step.Start();
    try
    {
    foreach (var mass in massList)
    {
        var candidates = facesOf(mass).Where(c => faceWanted(c.Item2)).ToList();

        // What is on it already, face by face.
        var outline = mass.get_BoundingBox(null);
        var near = standing.Where(w => overlaps(outline, w.get_BoundingBox(null)))
            .Select(w => Tuple.Create(w, skinsOf(w), widthOf(w))).ToList();
        var unread = near.Where(w => w.Item2.Count == 0).Select(w => w.Item1.Id.ToString()).ToList();
        var carrying = new List<string>();
        var otherType = false;
        var bare = new List<Tuple<Reference, XYZ, Face, Transform>>();
        foreach (var c in candidates)
        {
            var points = near.Count == 0 ? new List<XYZ>() : pointsOn(c.Item3, c.Item4);
            var wallThere = near.FirstOrDefault(w => carries(points, w.Item2, w.Item3));
            if (wallThere == null) bare.Add(c);
            else
            {
                carrying.Add("wall " + wallThere.Item1.Id + typeOf(wallThere.Item1));
                if (wallThere.Item1.GetTypeId() != type.Id) otherType = true;
            }
        }
        var carriedNote = carrying.Count == 0 ? "" : carrying.Count + " face(s) already carry a wall by face - "
            + string.Join(", ", carrying.Distinct().Take(20)) + (carrying.Distinct().Count() > 20 ? " and more" : "");
        if (unread.Count > 0)
            lines.Add("mass " + mass.Id + ": which face wall(s) by face " + string.Join(", ", unread.Take(20))
                + " stand on could not be read - check that no face now has two.");
        if (carrying.Count > 0 && bare.Count == 0)
        {
            skipped++;
            if (!otherType) soAlready = true;
            lines.Add("mass " + mass.Id + ": skipped - " + carriedNote
                + ". Delete them first, or use Update to Face after changing the mass.");
            continue;
        }
        candidates = bare;
        var valid = candidates.Where(c => FaceWall.IsValidFaceReferenceForFaceWall(doc, c.Item1)).ToList();
        var made = 0;
        foreach (var c in valid)
        {
            try
            {
                var wall = FaceWall.Create(doc, type.Id, line, c.Item1);
                if (wall != null) { createdIds.Add(wall.Id); made++; }
            }
            catch (Exception ex) { problems.Add("mass " + mass.Id + ": Revit refused a wall on a face it had accepted - " + ex.Message); }
        }
        var notTaken = candidates.Count - valid.Count;
        if (made == 0)
        {
            skipped++;
            lines.Add("mass " + mass.Id + ": nothing made - " + candidates.Count + " face(s) facing " + kind
                + ", none that Revit's own check takes for a wall" + (carriedNote == "" ? "" : "; " + carriedNote) + ".");
        }
        else
            lines.Add("mass " + mass.Id + ": " + made + " wall(s) by face, " + type.Name + ", location line " + line
                + (notTaken > 0 ? "; " + notTaken + " face(s) Revit's own check refused for a wall" : "")
                + (carriedNote == "" ? "" : "; " + carriedNote + ", left as they are") + ".");
    }

    // Read back, all or nothing.
    doc.Regenerate();
    foreach (var id in createdIds)
    {
        var element = doc.GetElement(id);
        if (element == null) { problems.Add("wall " + id + " is not in the model after it was made."); continue; }
        var area = element.get_Parameter(BuiltInParameter.HOST_AREA_COMPUTED);
        if (element.GetTypeId() != type.Id) problems.Add("wall " + id + " reads another type.");
        else if (area == null || area.AsDouble() <= 0) problems.Add("wall " + id + " has no area.");
    }
    if (problems.Count > 0 || createdIds.Count == 0) { step.RollBack(); createdIds.Clear(); }
    else step.Commit();
    }
    catch (Exception)
    {
        if (step.HasStarted() && !step.HasEnded()) step.RollBack();
        throw;
    }
    created = createdIds.Count;
}

var report = string.Join(" | ", lines);
if (problems.Count > 0)
{
    refused = "NOTHING WAS MADE: " + string.Join(" ", problems.Take(5)) + (problems.Count > 5 ? " And " + (problems.Count - 5) + " more." : "");
    findings.Add("NOTHING WAS MADE: " + string.Join(" ", problems));
    findings.AddRange(lines);
}
else if (created == 0)
{
    if (!soAlready) refused = "NOTHING WAS MADE: " + string.Join(" ", lines.Take(5)) + (lines.Count > 5 ? " And " + (lines.Count - 5) + " more." : "");
    findings.Add("NOTHING WAS MADE.");
    findings.AddRange(lines);
}
else
{
    findings.Add(created + " wall(s) by face made and read back; " + skipped + " mass(es) skipped."
        + ((locationLine ?? "").Trim() == "" ? " Location line Finish Face: Exterior - the wall's outside face is on the mass face; that is Heron's default." : ""));
    findings.AddRange(lines);
    findings.Add("They are tied to the mass's faces: after the mass changes, select them and use Update to Face. The mass itself stays in the model.");
}
