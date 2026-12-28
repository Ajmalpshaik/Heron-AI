// NOT STANDALONE. Assumes `doc`, `symbol`, `pointsMm`, `ray`, `view3D`,
// `facing` and `searchLinks` are in scope; leaves `created`, `placed`,
// `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). One call is one undo entry.
//
// PLACE_FAMILY_INSTANCES CANNOT DO THIS. That one places at a point on a level,
// so a diffuser sits at a height that looks right and knows nothing about the
// ceiling. Placed here it is HOSTED: it moves with its host and dies with it.
//
// VERSION 2 (2026-10-13, the gap fill) FINDS THE FACE ITSELF. Version 1 took
// Revit face references, which no request can carry, so nothing could run it.
// Here each point looks along `ray` - up to the ceiling above, down to the
// floor, sideways to a wall - and the first face it meets in `view3D` hosts the
// family there:
//
//   pointsMm     "x,y,z; ..." in millimetres - where to look from
//   ray          "up", "down", "north", "south", "east", "west", or "x,y,z";
//                EMPTY means up
//   view3D       a 3D view, not a template - Revit finds faces only through
//                one, and an element hidden in it is not found (version 3: when
//                a point finds none, the answer says what the view does not show;
//                when it finds one past a hidden ceiling, floor, roof or wall,
//                nothing is placed there and the hidden one is named)
//   facing       "x,y,z" the way the family's own X should point along the
//                face; EMPTY takes the project's X on a ceiling or floor and
//                straight up on a wall
//   searchLinks  true looks in loaded links as well - the ceiling is usually
//                in the architect's model
//
// A FACE IN A LINK HOSTS TOO. Version 1 refused it on a belief that was never
// measured; Revit's own Place on Face takes a linked face, and the reference
// Revit hands back for a hit in a link is one this model can use. If the link
// is unloaded later the instance stays, unhosted - Revit's behaviour, said in
// the findings. Whether this Revit takes it is what row DS of the register
// measures.
//
// THE PLACEMENT TYPE IS CHECKED FIRST: the face overload needs a work-plane
// based family and throws an unreadable error for any other.
//
// THE HOST IS VERIFIED AFTER PLACING, NOT ASSUMED. An instance that came back
// unhosted is the exact failure this exists to prevent, and it looks completely
// correct on screen.

const double MmPerFoot = 304.8;
var created = new List<FamilyInstance>();
var refused = new List<string>();
var findings = new List<string>();
var placed = 0;
string stop = null;

// ---- RUN ALONE: begin
// VERSION 3: does the straight way between two points pass through a box? Its low
// and its high corner; touching it counts. The quick question before a shape is read.
Func<double[], double[], double[], double[], bool> crosses = (from, to, low, high) =>
{
    var enter = 0.0;
    var leave = 1.0;
    for (var i = 0; i < 3; i++)
    {
        var way = to[i] - from[i];
        if (Math.Abs(way) < 1e-9)
        {
            if (from[i] < low[i] - 0.001 || from[i] > high[i] + 0.001) return false;
            continue;
        }
        var a = (low[i] - 0.001 - from[i]) / way;
        var b = (high[i] + 0.001 - from[i]) / way;
        enter = Math.Max(enter, Math.Min(a, b));
        leave = Math.Min(leave, Math.Max(a, b));
    }
    return enter <= leave;
};
// ---- RUN ALONE: end

var culture = System.Globalization.CultureInfo.InvariantCulture;
var numberStyle = System.Globalization.NumberStyles.Float;
Func<string, XYZ> readXyz = text =>
{
    var parts = (text ?? "").Split(',');
    double x, y, z;
    if (parts.Length != 3 || !double.TryParse(parts[0].Trim(), numberStyle, culture, out x)
        || !double.TryParse(parts[1].Trim(), numberStyle, culture, out y)
        || !double.TryParse(parts[2].Trim(), numberStyle, culture, out z)) return null;
    return new XYZ(x, y, z);
};

var points = new List<XYZ>();
foreach (var chunk in (pointsMm ?? "").Split(';'))
{
    if (chunk.Trim() == "") continue;
    var p = readXyz(chunk);
    if (p == null) { points = null; break; }
    points.Add(p / MmPerFoot);
}

var rayText = (ray ?? "").Trim().ToLowerInvariant();
XYZ look = rayText == "" || rayText == "up" ? XYZ.BasisZ : rayText == "down" ? -XYZ.BasisZ
    : rayText == "north" ? XYZ.BasisY : rayText == "south" ? -XYZ.BasisY
    : rayText == "east" ? XYZ.BasisX : rayText == "west" ? -XYZ.BasisX : readXyz(rayText);
XYZ along = (facing ?? "").Trim() == "" ? null : readXyz(facing);

if (symbol == null || !symbol.IsValidObject) stop = "No family type was given.";
else if (symbol.Family == null || symbol.Family.FamilyPlacementType != FamilyPlacementType.WorkPlaneBased)
    stop = "\"" + symbol.Name + "\" is not a face-based family - its placement type is "
        + (symbol.Family == null ? "unknown" : symbol.Family.FamilyPlacementType.ToString())
        + ", and placing on a face needs a work-plane-based one. PLACE_FAMILY_INSTANCES places a level-based family; "
        + "PLACE_HOSTED_FAMILY puts a wall-, floor- or ceiling-hosted one into its host.";
else if (points == null || points.Count == 0) stop = "No points were given - x,y,z in millimetres, separated by semicolons.";
else if (look == null || look.GetLength() < 1e-9) stop = "\"" + ray + "\" is not up, down, north, south, east, west or x,y,z.";
else if ((facing ?? "").Trim() != "" && (along == null || along.GetLength() < 1e-9)) stop = "\"" + facing + "\" is not x,y,z.";
else if (view3D == null || view3D.IsTemplate) stop = "A 3D view that is not a template is needed - Revit finds faces through one.";

if (stop != null) { refused.Add(stop); findings.Add(stop + " NOTHING WAS PLACED."); }
else
{
    look = look.Normalize();
    if (!symbol.IsActive)
    {
        // An unactivated type places nothing and reports no error.
        symbol.Activate();
        doc.Regenerate();
        findings.Add("\"" + symbol.Name + "\" was not activated in this project and has been.");
    }

    var finder = new ReferenceIntersector(view3D);
    finder.TargetType = FindReferenceTarget.Face;
    finder.FindReferencesInRevitLinks = searchLinks;
    var refDirection = along != null ? along.Normalize() : Math.Abs(look.Z) > 0.7 ? XYZ.BasisX : XYZ.BasisZ;
    var linked = 0;
    var missed = 0;
    var notRead = new HashSet<string>();
    var limited = view3D.IsSectionBoxActive || view3D.CropBoxActive;

    // VERSION 3 (row 5b-2904): A FACE FOUND MAY STAND BEHIND ONE THE VIEW HIDES. With
    // ceilings hidden a ray went past a 2700 ceiling and the family was hosted on the
    // roof. So the ceilings, floors, roofs and walls this view does not list - all of
    // them, where its section box or crop is on - and those of the links, when they
    // are searched, are met on the same line. {the element, its box, its link's place}
    var unseen = new List<Tuple<Element, BoundingBoxXYZ, Transform>>();
    {
        var four = new ElementMulticategoryFilter(new List<BuiltInCategory> {
            BuiltInCategory.OST_Ceilings, BuiltInCategory.OST_Floors, BuiltInCategory.OST_Roofs, BuiltInCategory.OST_Walls });
        Action<Document, Transform, HashSet<ElementId>> gather = (model, place, listed) =>
        {
            foreach (var one in new FilteredElementCollector(model).WherePasses(four).WhereElementIsNotElementType())
            {
                if (listed != null && listed.Contains(one.Id) || one.DesignOption != null && !one.DesignOption.IsPrimary) continue;
                try { if (one.DemolishedPhaseId != ElementId.InvalidElementId) continue; } catch (Exception) { }
                var box = one.get_BoundingBox(null);
                if (box != null) unseen.Add(Tuple.Create(one, box, place));
            }
        };
        gather(doc, null, limited ? null : new HashSet<ElementId>(
            new FilteredElementCollector(doc, view3D.Id).WherePasses(four).WhereElementIsNotElementType().ToElementIds()));
        if (searchLinks)
            foreach (var link in new FilteredElementCollector(doc).OfClass(typeof(RevitLinkInstance)).Cast<RevitLinkInstance>())
            {
                try { if (link.GetLinkDocument() != null) gather(link.GetLinkDocument(), link.GetTotalTransform(), null); }
                catch (Exception) { notRead.Add("link \"" + link.Name + "\""); }
            }
    }
    // How far off, in feet, the line first meets this one's own faces; -1, not at all.
    Func<Element, XYZ, XYZ, double> metAt = (one, a, b) =>
    {
        var nearest = -1.0;
        var line = Line.CreateBound(a, b);
        var shapes = new List<GeometryObject>();
        var whole = one.get_Geometry(new Options());
        if (whole != null) shapes.AddRange(whole);
        for (var s = 0; s < shapes.Count; s++)
        {
            var inner = shapes[s] as GeometryInstance;
            if (inner != null) { shapes.AddRange(inner.GetInstanceGeometry()); continue; }
            var solid = shapes[s] as Solid;
            if (solid == null) continue;
            foreach (Face side in solid.Faces)
            {
                IntersectionResultArray crossed;
                if (side.Intersect(line, out crossed) != SetComparisonResult.Overlap || crossed == null) continue;
                foreach (IntersectionResult cross in crossed)
                {
                    var off = cross.XYZPoint == null ? -1.0 : cross.XYZPoint.DistanceTo(a);
                    if (off > 1 / MmPerFoot && (nearest < 0 || off < nearest)) nearest = off;
                }
            }
        }
        return nearest;
    };

    for (var i = 0; i < points.Count; i++)
    {
        var from = points[i];
        var label = "point " + (i + 1) + " (" + Math.Round(from.X * MmPerFoot) + ", " + Math.Round(from.Y * MmPerFoot)
            + ", " + Math.Round(from.Z * MmPerFoot) + ")";
        ReferenceWithContext hit = null;
        try { hit = finder.FindNearest(from, look); }
        catch (Exception ex) { refused.Add(label + " - Revit could not look: " + ex.Message); continue; }
        if (hit == null) { missed++; refused.Add(label + " - no face that way in \"" + view3D.Name + "\""); continue; }

        var face = hit.GetReference();
        var at = face.GlobalPoint ?? from + look * hit.Proximity;
        var inLink = doc.GetElement(face.ElementId) as RevitLinkInstance;

        // Nearer than the face found by more than a millimetre, and not met: hidden.
        var reach = at.DistanceTo(from);
        Tuple<Element, BoundingBoxXYZ, Transform> before = null;
        var beforeAt = reach - 1 / MmPerFoot;
        if (reach > 3 / MmPerFoot)
            foreach (var one in unseen)
            {
                if (one.Item3 == null && one.Item1.Id == face.ElementId) continue;
                var a = one.Item3 == null ? from : one.Item3.Inverse.OfPoint(from);
                var b = one.Item3 == null ? at : one.Item3.Inverse.OfPoint(at);
                if (!crosses(new[] { a.X, a.Y, a.Z }, new[] { b.X, b.Y, b.Z },
                    new[] { one.Item2.Min.X, one.Item2.Min.Y, one.Item2.Min.Z },
                    new[] { one.Item2.Max.X, one.Item2.Max.Y, one.Item2.Max.Z })) continue;
                try
                {
                    var off = metAt(one.Item1, a, b);
                    if (off >= 0 && off < beforeAt) { before = one; beforeAt = off; }
                }
                catch (Exception) { notRead.Add(one.Item1.Category.Name + " id " + one.Item1.Id + (one.Item3 == null ? "" : " in a link")); }
            }
        if (before != null)
        {
            refused.Add(label + " - " + before.Item1.Category.Name + " \"" + before.Item1.Name + "\" (id " + before.Item1.Id
                + (before.Item3 == null ? "" : " in link \"" + before.Item1.Document.Title + "\"") + ") stands nearer, "
                + Math.Round(beforeAt * MmPerFoot) + " mm off, and \"" + view3D.Name + "\" does not show it there; the face found is "
                + Math.Round(reach * MmPerFoot) + " mm off, behind it. Show it, or give a 3D view that does");
            continue;
        }
        try
        {
            var instance = doc.Create.NewFamilyInstance(face, at, refDirection, symbol);
            if (instance == null) { refused.Add(label + " - Revit returned nothing and raised nothing"); continue; }
            doc.Regenerate();
            if (instance.Host == null)
            {
                refused.Add(label + " - placed but came back with NO HOST (id " + instance.Id + ")");
                continue;
            }
            created.Add(instance);
            placed++;
            if (inLink != null) linked++;
        }
        catch (Exception ex)
        {
            refused.Add(label + " - Revit refused the face" + (inLink != null ? " in link \"" + inLink.Name + "\"" : "") + ": " + ex.Message);
        }
    }

    findings.Add("Placed " + placed + " of " + points.Count + " instance(s) of \"" + symbol.Name + "\", each read back as hosted"
        + (linked > 0 ? "; " + linked + " on a face in a linked model - unloading that link leaves them unhosted" : "") + ".");

    // VERSION 3 (row 5b-2904): "no face that way" is only what the view shows.
    if (missed > 0)
    {
        var kinds = new List<ElementFilter> { new ElementMulticategoryFilter(new List<BuiltInCategory> {
            BuiltInCategory.OST_Ceilings, BuiltInCategory.OST_Floors, BuiltInCategory.OST_Roofs, BuiltInCategory.OST_Walls }) };
        if (searchLinks) kinds.Add(new ElementClassFilter(typeof(RevitLinkInstance)));
        ElementFilter surfaces = kinds.Count == 1 ? kinds[0] : new LogicalOrFilter(kinds);
        var all = new FilteredElementCollector(doc).WherePasses(surfaces).WhereElementIsNotElementType().GetElementCount();
        var shown = new FilteredElementCollector(doc, view3D.Id).WherePasses(surfaces).WhereElementIsNotElementType().GetElementCount();
        if (shown < all || view3D.IsPerspective || limited)
            findings.Add("NOT SURE there is no face at " + missed + " point(s): \"" + view3D.Name + "\""
                + (view3D.IsPerspective ? " is a PERSPECTIVE view, in which nothing is found, and" : "") + " shows " + shown + " of the "
                + all + " ceilings, floors, roofs, walls" + (searchLinks ? " and links" : "") + " of this model"
                + (view3D.IsSectionBoxActive ? ", with its section box ON" : "")
                + (view3D.CropBoxActive ? ", with its crop ON, and a ray outside the crop meets nothing" : "")
                + ". Show the face there, or give a 3D view that does, and ask again.");
    }
    if (notRead.Count > 0)
        findings.Add("NOT LOOKED AT for something nearer that the view hides, could not be read: "
            + string.Join(", ", notRead.Take(5).ToArray()) + (notRead.Count > 5 ? " and " + (notRead.Count - 5) + " more" : "") + ".");
}

if (stop == null && refused.Count > 0) findings.Add(refused.Count + " point(s) placed nothing: " + string.Join("; ", refused.ToArray()));
