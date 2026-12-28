// NOT STANDALONE. Assumes `doc`, `elements`, `at` and `runs` are in scope; leaves
// `created`, `eachNew`, `leftOut`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). Revit keeps lengths in feet; what
// is typed and what is said are MILLIMETRES from the project's internal origin.
//
// REVIT'S CREATE SIMILAR, AT A PLACE THAT IS TYPED. One element is given; each new
// one has its type and its instance settings. TWO WAYS, because one cannot do both:
//
//   a copy       CopyElement by the distance from the original to the place. Revit
//                carries every setting itself. For a family standing on its own, a
//                family on a face or in a floor, a ceiling or a roof - only on the
//                SAME host - a wall, a duct, a pipe, a tray, a conduit, a beam.
//   a new door   a family in a WALL is placed afresh in the wall that is at the
//                place, which may be another wall, and the settings are written on
//                it one by one. A copy cannot change its wall.
//
// A WALL IS COPIED WITH ITS DOORS AND WINDOWS, and CopyElement does not name them.
// A similar wall is a wall and no doors. So whatever hangs on a copy and was not in
// the model before it is taken out again, inside the same step, and counted - from a
// wall, a beam, a run or a family alike.
//
// THE HEIGHT IS NEVER CHANGED: the new one is on the original's level, at its
// height. Another height typed is refused, never ignored.
//
// EVERY NEW ONE IS READ BACK - type, place, host, and every setting that can be
// written - and one that did not come out as asked is taken back alone, in a
// sub-transaction of its own. TWO THINGS STOP THEM ALL: a rebuild that fails, which
// is thrown past the catch that leaves one out, because Revit's reference says a
// model whose Regenerate failed must not even be read; and an error Revit posts
// when the job is kept, which comes after this has ended.

const double MillimetresPerFoot = 304.8;

var created = new List<ElementId>();
var eachNew = "";
var leftOut = "";
var refused = "";
var findings = new List<string>();

// ---- RUN ALONE: begin (tests/test_similar_and_rebar_tools.py)
// Read back within this of where it was asked is there.
const double WithinMm = 1.0;
// Two of one type nearer than this are one on top of the other - or a list of
// places typed in metres: 0,0 and 2.4,0 are 2.4 mm apart.
const double ApartMm = 10.0;
// A run shorter than this is metres typed for millimetres.
const double ShortestRunMm = 25.0;
var invariant = System.Globalization.CultureInfo.InvariantCulture;
Func<string, bool> notSaid = text =>
    string.IsNullOrWhiteSpace(text) || string.Equals(text.Trim(), "none", StringComparison.OrdinalIgnoreCase);
Func<string, double?> number = text =>
{
    double value;
    if (!double.TryParse((text ?? "").Trim(), System.Globalization.NumberStyles.Float, invariant, out value)) return null;
    // 100 km, the bound Heron's own points have.
    return double.IsNaN(value) || double.IsInfinity(value) || Math.Abs(value) > 100000000.0 ? (double?)null : value;
};
// "x,y" or "x,y,z" in millimetres. A height left out, or typed 0, is NaN: not said.
Func<string, double[]> pointOf = text =>
{
    var parts = (text ?? "").Split(',').Select(p => number(p)).ToList();
    if ((parts.Count != 2 && parts.Count != 3) || parts.Any(p => !p.HasValue)) return null;
    return new[] { parts[0].Value, parts[1].Value,
        parts.Count == 3 && parts[2].Value != 0 ? parts[2].Value : double.NaN };
};
// Places with ; between them. null when one of them is not a point.
Func<string, List<double[]>> placesOf = text =>
{
    var places = (text ?? "").Split(';').Where(p => p.Trim().Length > 0).Select(p => pointOf(p)).ToList();
    return places.Count == 0 || places.Any(p => p == null) ? null : places;
};
// Runs with | between them, two points each. null when one is not two points.
Func<string, List<double[][]>> runsOf = text =>
{
    var lines = (text ?? "").Split('|').Where(p => p.Trim().Length > 0).Select(p => placesOf(p)).ToList();
    return lines.Count == 0 || lines.Any(l => l == null || l.Count != 2)
        ? null : lines.Select(l => new[] { l[0], l[1] }).ToList();
};
Func<double[], double[], double> apart = (a, b) =>
    Math.Sqrt((a[0] - b[0]) * (a[0] - b[0]) + (a[1] - b[1]) * (a[1] - b[1]));
Func<double[], string> spot = p => "(" + p[0].ToString("0.#", invariant) + ", " + p[1].ToString("0.#", invariant) + ")";
// What is wrong with the list of places, or "". `here` is where the original is.
Func<List<double[]>, double[], string> placesProblem = (places, here) =>
{
    for (var i = 0; i < places.Count; i++)
    {
        if (!double.IsNaN(places[i][2]) && Math.Abs(places[i][2] - here[2]) > WithinMm)
            return "A height of " + places[i][2].ToString("0.#", invariant) + " mm was given and the original stands at "
                + here[2].ToString("0.#", invariant) + " mm. A similar one keeps the original's level and height - leave the "
                + "height out. COPY_ELEMENTS copies onto other levels, and MOVE_ELEMENTS moves the new one after";
        if (apart(places[i], here) < ApartMm)
            return "The place " + spot(places[i]) + " mm is where the original already stands";
        for (var k = 0; k < i; k++)
            if (apart(places[i], places[k]) < ApartMm)
                return "The places " + spot(places[k]) + " and " + spot(places[i]) + " are " + apart(places[i], places[k])
                    .ToString("0.#", invariant) + " mm apart, so one would stand on the other. Places are in MILLIMETRES - "
                    + "2400, not 2.4";
    }
    return "";
};
Func<List<double[][]>, double, string> runsProblem = (lines, height) =>
{
    for (var i = 0; i < lines.Count; i++)
    {
        var line = lines[i];
        foreach (var end in line)
            if (!double.IsNaN(end[2]) && Math.Abs(end[2] - height) > WithinMm)
                return "A height of " + end[2].ToString("0.#", invariant) + " mm was given and the original runs at "
                    + height.ToString("0.#", invariant) + " mm. A similar one keeps the original's level and height - leave "
                    + "the height out";
        if (apart(line[0], line[1]) < ShortestRunMm)
            return "The run from " + spot(line[0]) + " to " + spot(line[1]) + " is " + apart(line[0], line[1])
                .ToString("0.#", invariant) + " mm long. Points are in MILLIMETRES - 6000, not 6";
        for (var k = 0; k < i; k++)
            if ((apart(line[0], lines[k][0]) < ApartMm && apart(line[1], lines[k][1]) < ApartMm)
                || (apart(line[0], lines[k][1]) < ApartMm && apart(line[1], lines[k][0]) < ApartMm))
                return "The run from " + spot(line[0]) + " to " + spot(line[1]) + " was given twice";
    }
    return "";
};
// ---- RUN ALONE: end

Func<XYZ, double[]> inMm = p => new[] { p.X * MillimetresPerFoot, p.Y * MillimetresPerFoot, p.Z * MillimetresPerFoot };
Func<Element, string> nameOf = e =>
{
    var type = doc.GetElement(e.GetTypeId()) as ElementType;
    var family = type == null ? "" : type.FamilyName;
    return (e.Category == null ? e.GetType().Name : e.Category.Name) + " '" + (string.IsNullOrEmpty(family) ? "" : family + ": ")
        + (type == null ? e.Name : type.Name) + "' (id " + e.Id + ")";
};
Func<Element, Curve> curveOf = e =>
{
    var along = e.Location as LocationCurve;
    return along == null ? null : along.Curve;
};

// ---------------------------------------------------------------------------
// THE ORIGINAL: exactly one, of a kind a place can be typed for.
// ---------------------------------------------------------------------------
var given = (elements ?? new List<Element>()).Where(e => e != null).ToList();
Element original = given.Count == 1 ? given[0] : null;
var instance = original as FamilyInstance;
var wallGiven = original as Wall;
var kind = "";                    // "point", "line" or "in a wall"
Curve line = null;
XYZ stands = null;                // where the original is measured from

if (doc.IsFamilyDocument)
    refused = "This is a family. Create Similar here is for a project; in a family COPY_ELEMENTS copies by a distance";
else if (original == null)
    refused = given.Count == 0
        ? "No element was given. Select the ONE element the new ones are to be like"
        : given.Count + " elements were given. Select the ONE element the new ones are to be like";
else if (!original.Document.Equals(doc))
    refused = "That element is in a linked model. COPY_ELEMENTS_BETWEEN_DOCUMENTS brings it into this model first";
else if (original is ElementType)
    refused = "'" + original.Name + "' is a type and not an element in the model. Select one that is placed";
else if (original.ViewSpecific)
    refused = nameOf(original) + " is drawn in one view only. PLACE_DETAIL_COMPONENTS places detail items, and the text, tag "
        + "and dimension tools make their own";
else if (original.DesignOption != null && original.DesignOption.Id != DesignOption.GetActiveDesignOptionId(doc))
    refused = nameOf(original) + " is in the design option '" + original.DesignOption.Name + "', which is not the one being "
        + "edited. Make that option active in Revit first";
else if (original is Panel || original is Mullion)
    refused = nameOf(original) + " belongs to its curtain wall and has no place of its own. SET_CURTAIN_PANEL_TYPE changes panels";
else if (instance != null && instance.SuperComponent != null)
    refused = nameOf(original) + " is a part inside " + nameOf(instance.SuperComponent) + ". Select that one";
else if (instance != null && instance.Symbol.Family.IsInPlace)
    refused = nameOf(original) + " is an in-place family, made for one place. COPY_ELEMENTS copies it by a distance";
else if (instance != null && AdaptiveComponentInstanceUtils.IsAdaptiveComponentInstance(instance))
    refused = nameOf(original) + " is an adaptive component, placed by several points. PLACE_ADAPTIVE_COMPONENTS places one";
else if (wallGiven != null && wallGiven.IsStackedWallMember)
    refused = nameOf(original) + " is one part of a stacked wall. Select the stacked wall (id " + wallGiven.StackedWallOwnerId + ")";
else if (original is InsulationLiningBase)
    refused = nameOf(original) + " is on another element and has no place of its own. SET_MEP_INSULATION puts insulation on";
else
{
    line = curveOf(original);
    var point = original.Location as LocationPoint;
    if (instance != null && instance.Host is Wall && instance.HostFace == null && point != null
        && instance.Symbol.Family.FamilyPlacementType == FamilyPlacementType.OneLevelBasedHosted)
    {
        kind = "in a wall";
        stands = point.Point;
    }
    else if (instance != null && point != null)
    {
        kind = "point";
        stands = point.Point;
    }
    else if ((instance != null || wallGiven != null || original is MEPCurve) && line != null && line.IsBound)
    {
        kind = "line";
        stands = line.GetEndPoint(0);
    }
    else if (original is Floor || original is Ceiling || original is RoofBase)
        refused = nameOf(original) + " is drawn by its outline, not put at a place. CREATE_FLOOR draws a new one of that type "
            + "along an outline, and COPY_ELEMENTS copies this one by a distance";
    else if (original is Group)
        refused = nameOf(original) + " is a group. PLACE_MODEL_GROUPS places another one of its type";
    else if (original is SpatialElement)
        refused = nameOf(original) + " is a room, a space or an area and has no type. PLACE_ROOMS places more of them";
    else
        refused = nameOf(original) + " is not a kind this makes another of: it makes families, walls, ducts, pipes, cable trays, "
            + "conduits and beams. COPY_ELEMENTS copies anything by a distance";
}

// ---------------------------------------------------------------------------
// THE PLACES, READ WHOLE BEFORE ANYTHING IS MADE.
// ---------------------------------------------------------------------------
List<double[]> places = null;
List<double[][]> lines = null;
if (refused.Length == 0)
{
    var lineWords = kind == "line" ? ", or runs=\"0,0; 6000,0\" for a new start and end" : "";
    if (notSaid(at) && notSaid(runs))
        refused = "Where the new one goes was not said. Give the place in millimetres - at=\"12000,5000\", or several with a "
            + "semicolon between" + lineWords + ". PICK_ON_SCREEN lets you click a point and gives its numbers";
    else if (!notSaid(at) && !notSaid(runs))
        refused = "Both places (at) and new starts and ends (runs) were given. Give one of them";
    else if (!notSaid(at))
    {
        places = placesOf(at);
        if (places == null)
            refused = "\"" + at.Trim() + "\" is not a list of places - \"x,y\" in MILLIMETRES, with a semicolon between two places";
        else refused = placesProblem(places, inMm(stands));
    }
    else if (kind != "line")
        refused = nameOf(original) + " is placed at a point, not drawn from one point to another. Give the place in at=\"x,y\"";
    else
    {
        lines = runsOf(runs);
        var level = line as Line;
        if (lines == null)
            refused = "\"" + runs.Trim() + "\" is not a list of runs - \"0,0; 6000,0\" in MILLIMETRES, two points each, with a | "
                + "between two runs";
        else if (level == null)
            refused = nameOf(original) + " is curved. Give at=\"x,y\" for the same curve starting there; a new curve is drawn by "
                + "the tool that draws the walls or the runs";
        else if (Math.Abs(level.Direction.Z) > 1e-6)
            refused = nameOf(original) + " slopes or stands up, so two points on a plan do not say the new one. Give at=\"x,y\" for "
                + "one with the same slope and length starting there";
        else if (instance != null && instance.Host != null && !(instance.Host is Level))
            refused = nameOf(original) + " is on " + nameOf(instance.Host) + ", and a new start and end could leave it. Give "
                + "at=\"x,y\" for one of the same length on the same host";
        else if (wallGiven != null && original.GetDependentElements(new ElementClassFilter(typeof(Sketch))).Count > 0)
            refused = nameOf(original) + " has an edited profile, which fits its own length only. Give at=\"x,y\" for one of the same "
                + "shape and length";
        else refused = runsProblem(lines, inMm(stands)[2]);
    }
}
if (refused.Length == 0 && doc.IsWorkshared && kind == "point" && instance.Host != null)
{
    string owner;
    if (WorksharingUtils.GetCheckoutStatus(doc, instance.Host.Id, out owner) == CheckoutStatus.OwnedByOtherUser)
        refused = nameOf(instance.Host) + ", which holds the original, is being edited by " + owner + ". Ask them to relinquish it";
}

// ---------------------------------------------------------------------------
// WHAT IS COMPARED, AND WHAT IS NOT. A Mark names one element, so it is told and
// never judged; the workset is Revit's active one; the type is checked by itself.
// ---------------------------------------------------------------------------
var ownWords = new HashSet<BuiltInParameter> {
    BuiltInParameter.ALL_MODEL_MARK, BuiltInParameter.ELEM_PARTITION_PARAM, BuiltInParameter.IFC_GUID,
    BuiltInParameter.PHASE_DEMOLISHED, BuiltInParameter.ELEM_TYPE_PARAM, BuiltInParameter.ELEM_FAMILY_PARAM,
    BuiltInParameter.ELEM_FAMILY_AND_TYPE_PARAM, BuiltInParameter.SYMBOL_ID_PARAM, BuiltInParameter.FAMILY_LEVEL_PARAM };
Func<Parameter, bool> isSetting = p =>
{
    var inside = p.Definition as InternalDefinition;
    return p.StorageType != StorageType.None && !p.IsReadOnly && (inside == null || !ownWords.Contains(inside.BuiltInParameter));
};
Func<Parameter, Parameter, bool> sameValue = (a, b) =>
{
    if (a.StorageType != b.StorageType) return false;
    switch (a.StorageType)
    {
        case StorageType.Double: return Math.Abs(a.AsDouble() - b.AsDouble()) < 1e-6;
        case StorageType.Integer: return a.AsInteger() == b.AsInteger();
        case StorageType.String: return (a.AsString() ?? "") == (b.AsString() ?? "");
        default: return a.AsElementId() == b.AsElementId();
    }
};
// { settings alike, names of the ones that are not }
Func<Element, Tuple<int, List<string>>> compared = made =>
{
    var alike = 0;
    var unlike = new List<string>();
    foreach (Parameter was in original.Parameters)
    {
        if (!isSetting(was)) continue;
        var now = made.get_Parameter(was.Definition);
        if (now != null && sameValue(was, now)) alike++;
        else unlike.Add(was.Definition.Name);
    }
    return Tuple.Create(alike, unlike.Distinct().OrderBy(n => n, StringComparer.Ordinal).ToList());
};

// ONE OF THIS TYPE THAT STANDS THERE ALREADY, so that asking twice stacks nothing.
// IN A WALL both are measured on the wall's own line, because a wall whose location
// line is a face gives a point there and the door another across its thickness.
Func<XYZ, Wall, XYZ> onLineOf = (p, wall) =>
{
    var on = wall == null ? null : curveOf(wall).Project(new XYZ(p.X, p.Y, curveOf(wall).GetEndPoint(0).Z));
    return on == null ? p : new XYZ(on.XYZPoint.X, on.XYZPoint.Y, p.Z);
};
// A door in a stacked wall may name the one part it stands in as its host. The wall a
// modeller sees is the whole one, and what stands in it is what stands in any part.
Func<Element, ElementId> wholeWall = host =>
{
    var part = host as Wall;
    return host == null ? ElementId.InvalidElementId : part != null && part.IsStackedWallMember ? part.StackedWallOwnerId : host.Id;
};
Func<Wall, List<ElementId>> insertsOf = wall =>
{
    var parts = new List<Wall> { wall };
    if (wall.IsStackedWall) parts.AddRange(wall.GetStackedWallMemberIds().Select(id => doc.GetElement(id)).OfType<Wall>());
    return parts.SelectMany(p => p.FindInserts(true, false, true, true)).Distinct().ToList();
};
Func<XYZ, XYZ, Wall, Element> alreadyThere = (first, last, wall) =>
{
    var near = ApartMm / MillimetresPerFoot;
    if (original.Category == null) return null;
    foreach (var other in new FilteredElementCollector(doc).OfCategoryId(original.Category.Id).WhereElementIsNotElementType())
    {
        if (other.GetTypeId() != original.GetTypeId()) continue;
        if (last == null)
        {
            var spotThere = other.Location as LocationPoint;
            if (spotThere == null) continue;
            if (wall != null && (!(other is FamilyInstance) || wholeWall(((FamilyInstance)other).Host) != wall.Id)) continue;
            if (onLineOf(spotThere.Point, wall).DistanceTo(first) < near) return other;
            continue;
        }
        var curve = curveOf(other);
        if (curve == null || !curve.IsBound) continue;
        var a = curve.GetEndPoint(0);
        var b = curve.GetEndPoint(1);
        if ((a.DistanceTo(first) < near && b.DistanceTo(last) < near) || (a.DistanceTo(last) < near && b.DistanceTo(first) < near))
            return other;
    }
    return null;
};

// ---- a family on a face, or in a floor, a ceiling or a roof -----------------------
// The place must still be on that host. "" when it is; words when it is not; and
// `notChecked` is said when the face could not be read - in a linked model.
var notChecked = "";
Func<XYZ, XYZ, string> offHost = (place, shift) =>
{
    var host = instance == null ? null : instance.Host;
    if (host == null || host is Level || host is Wall && instance.HostFace == null) return "";
    var plane = host as ReferencePlane;
    if (plane != null)
        return Math.Abs(shift.DotProduct(plane.Normal)) > WithinMm / MillimetresPerFoot
            ? "it is off the plane '" + plane.Name + "' the original is on" : "";
    var faces = new List<Face>();
    try
    {
        if (instance.HostFace != null)
        {
            if (host is HostObject) faces.Add(host.GetGeometryObjectFromReference(instance.HostFace) as Face);
        }
        else if (host is HostObject)
        {
            var references = host is Ceiling ? HostObjectUtils.GetBottomFaces((HostObject)host) : HostObjectUtils.GetTopFaces((HostObject)host);
            foreach (var reference in references) faces.Add(host.GetGeometryObjectFromReference(reference) as Face);
        }
    }
    catch (Exception) { faces.Clear(); }
    faces.RemoveAll(f => f == null);
    if (faces.Count == 0)
    {
        notChecked = "The face the original is on could not be read, so look whether each new one is still on it";
        return "";
    }
    foreach (var face in faces)
    {
        var flat = face as PlanarFace;
        if (flat == null || Math.Abs(shift.DotProduct(flat.FaceNormal)) > WithinMm / MillimetresPerFoot) continue;
        if (flat.Project(place) != null) return "";
    }
    return "it is not on the same flat face of " + nameOf(host) + ". PLACE_HOSTED_FAMILY and PLACE_FAMILY_ON_FACE put this type "
        + "on another host";
};

// ---- a door, a window or anything else in a wall ------------------------------------
Func<Element, double?> widthOf = e =>
{
    var own = e.get_Parameter(BuiltInParameter.FAMILY_WIDTH_PARAM);
    if (own == null || own.StorageType != StorageType.Double || own.AsDouble() <= 0)
    {
        var type = doc.GetElement(e.GetTypeId());
        own = type == null ? null : type.get_Parameter(BuiltInParameter.FAMILY_WIDTH_PARAM);
    }
    return own != null && own.StorageType == StorageType.Double && own.AsDouble() > 0 ? own.AsDouble() : (double?)null;
};
Func<Element, double[]> bandOf = e =>
{
    var box = e.get_BoundingBox(null);
    return box == null ? null : new[] { box.Min.Z, box.Max.Z };
};
// The wall at a place: { wall, the point on its line }, or why there is none.
var wallProblem = "";
Func<double[], Tuple<Wall, XYZ>> wallAt = place =>
{
    wallProblem = "";
    var found = new List<Tuple<Wall, XYZ>>();
    var nearest = new List<Tuple<Wall, XYZ>>();
    var band = bandOf(original);
    var middle = band == null ? stands.Z : (band[0] + band[1]) / 2;
    foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(Wall)))
    {
        var wall = (Wall)element;
        var curve = curveOf(wall);
        if (curve == null || !curve.IsBound || wall.IsStackedWallMember) continue;
        if (wall.WallType == null || wall.WallType.Kind == WallKind.Curtain) continue;
        var high = bandOf(wall);
        if (high == null || middle < high[0] || middle > high[1]) continue;
        var on = curve.Project(new XYZ(place[0] / MillimetresPerFoot, place[1] / MillimetresPerFoot, curve.GetEndPoint(0).Z));
        if (wall.DesignOption != null && wall.DesignOption.Id != DesignOption.GetActiveDesignOptionId(doc)) continue;
        // ITS WHOLE THICKNESS FROM ITS LINE, because that line may be one of its faces;
        // of several, the one whose line is within half of it.
        double thick;
        try { thick = wall.Width; } catch (Exception) { thick = 0; }
        if (on == null || on.Distance > thick + WithinMm / MillimetresPerFoot) continue;
        found.Add(Tuple.Create(wall, on.XYZPoint));
        if (on.Distance <= thick / 2 + WithinMm / MillimetresPerFoot) nearest.Add(found.Last());
    }
    if (nearest.Count > 0) found = nearest;
    var same = found.FirstOrDefault(f => f.Item1.Id == wholeWall(instance.Host));
    if (same != null) return same;
    if (found.Count == 1) return found[0];
    wallProblem = found.Count == 0
        ? "no wall stands there at the height of the original (a curtain wall takes a panel, not a door of this kind)"
        : found.Count + " walls stand there (ids " + string.Join(", ", found.Select(f => f.Item1.Id.ToString()))
            + "), so which one is not guessed";
    return null;
};

// ---------------------------------------------------------------------------
// ONE NEW ONE AT A TIME.
// ---------------------------------------------------------------------------
// WHAT RIDES ALONG WITH A COPY: doors, windows, openings, a wall inside a wall, a
// fixture on a face, the bars in it. The ids CopyElement gives back name the copy
// alone - its doors were not among them (Revit 2024, 2026-12-27, Group UJ) - so the
// model is read before and after, and what is new came with it.
Func<List<Element>> riders = () => new FilteredElementCollector(doc).WhereElementIsNotElementType()
    .WherePasses(new ElementMulticlassFilter(new List<Type> { typeof(FamilyInstance), typeof(Opening), typeof(Wall),
        typeof(Rebar), typeof(RebarContainer), typeof(AreaReinforcement), typeof(PathReinforcement), typeof(FabricArea),
        typeof(FabricSheet) })).ToList();
Func<Element, HashSet<ElementId>, List<Element>> cameWith = (made, before) =>
{
    var curtain = made is Wall && ((Wall)made).WallType != null && ((Wall)made).WallType.Kind == WallKind.Curtain;
    // ITS OWN PARTS STAY: a nested family, a stacked wall's layers, the panels of a
    // curtain wall.
    var came = riders().Where(e =>
    {
        if (e.Id == made.Id || before.Contains(e.Id)) return false;
        var family = e as FamilyInstance;
        if (family != null)
            return family.SuperComponent == null
                && !(curtain && (family is Panel || family is Mullion || family.Host != null && family.Host.Id == made.Id));
        var wall = e as Wall;
        if (wall != null) return !wall.IsStackedWallMember && !curtain;
        var sheet = e as FabricSheet;
        return sheet == null || sheet.FabricAreaOwnerId == ElementId.InvalidElementId;
    }).ToList();
    // What hangs on another one of them goes when that one goes.
    var ids = new HashSet<ElementId>(came.Select(e => e.Id));
    return came.Where(e => !(e is FamilyInstance) || ((FamilyInstance)e).Host == null
        || !ids.Contains(((FamilyInstance)e).Host.Id)).ToList();
};
// Sweeps and reveals put on a wall by hand. The ones its type draws are its own.
Func<List<ElementId>> sweepsNow = () => wallGiven == null ? new List<ElementId>()
    : new FilteredElementCollector(doc).OfClass(typeof(WallSweep)).Cast<WallSweep>()
        .Where(s => { var info = s.GetWallSweepInfo(); return info == null || !info.IsFixed; }).Select(s => s.Id).ToList();
// The connectors something can be joined to; one that is only logical has no joint.
Func<Element, List<Connector>> endsOf = e =>
{
    var run = e as MEPCurve;
    var family = e as FamilyInstance;
    var manager = run != null ? run.ConnectorManager : family != null && family.MEPModel != null ? family.MEPModel.ConnectorManager : null;
    return manager == null ? new List<Connector>()
        : manager.Connectors.Cast<Connector>().Where(c => (c.ConnectorType & ConnectorType.Physical) != 0).ToList();
};
// { insulations, linings } on it.
Func<Element, Tuple<int, int>> skinsOf = e =>
{
    try
    {
        return Tuple.Create(InsulationLiningBase.GetInsulationIds(doc, e.Id).Count, InsulationLiningBase.GetLiningIds(doc, e.Id).Count);
    }
    catch (Exception) { return Tuple.Create(0, 0); }
};
var told = new List<string>();
var left = new List<string>();
var rebuildFailed = false;
Action rebuild = () =>
{
    try { doc.Regenerate(); }
    catch (Exception) { rebuildFailed = true; throw; }
};
var takenOut = 0;
var stripsCame = 0;
var unjoined = 0;
var unlikeNames = new HashSet<string>();
var markSame = 0;
// ---- KEEPS ITS SYSTEM: begin (tests/test_copies_keep_their_system.py)
// VERSION 2 (2026-12-28, row 5b-2976). Revit leaves a pipe copied without what it was
// joined to on System Type "Undefined", with no System Name; so did an insulated duct.
// The new one is given the original's again: 1 and the words when it took it, -1 and the
// words when it did not, 0 when there was nothing to do.
var systemBack = 0;
var systemLost = 0;
Func<Element, Parameter> systemOf = run => run is Pipe || run is FlexPipe ? run.get_Parameter(BuiltInParameter.RBS_PIPING_SYSTEM_TYPE_PARAM)
    : run is Duct || run is FlexDuct ? run.get_Parameter(BuiltInParameter.RBS_DUCT_SYSTEM_TYPE_PARAM) : null;
Func<Element, KeyValuePair<int, string>> keepSystem = made =>
{
    Parameter was = systemOf(original), now = systemOf(made);
    if (was == null || now == null || was.AsElementId() == ElementId.InvalidElementId || now.AsElementId() == was.AsElementId())
        return new KeyValuePair<int, string>(0, "");
    var name = "'" + doc.GetElement(was.AsElementId()).Name + "'";
    // Joined to something that was here before, it takes that one's system, and setting it
    // would set the other too.
    var on = ((MEPCurve)made).ConnectorManager.Connectors.Cast<Connector>().SelectMany(c => c.AllRefs.Cast<Connector>())
        .Where(c => (c.ConnectorType & ConnectorType.Physical) != 0 && c.Owner != null && c.Owner.Id != made.Id
            && !(c.Owner is MEPSystem) && !(c.Owner is InsulationLiningBase)).Select(c => c.Owner.Id).FirstOrDefault();
    if (on != null)
        return new KeyValuePair<int, string>(-1, "ITS SYSTEM TYPE IS NOT " + name + " as on the original: it is joined to id " + on
            + ", which was here before, and was left on that one's");
    var why = "";
    try
    {
        if (made is Pipe) ((Pipe)made).SetSystemType(was.AsElementId());
        else if (made is Duct) ((Duct)made).SetSystemType(was.AsElementId());
        else if (now.IsReadOnly) why = "its System Type cannot be written";
        else now.Set(was.AsElementId());
    }
    catch (Exception ex) { why = ex.Message; }
    rebuild();
    now = systemOf(made);
    return now != null && now.AsElementId() == was.AsElementId()
        ? new KeyValuePair<int, string>(1, "its system, lost in Revit's copy, set back to " + name)
        : new KeyValuePair<int, string>(-1, "ITS SYSTEM TYPE IS NOT " + name + " as on the original, and Revit did not take it back"
            + (why.Length > 0 ? " (" + why + ")" : ""));
};
// ---- KEEPS ITS SYSTEM: end
var count = refused.Length > 0 ? 0 : (places != null ? places.Count : lines.Count);

for (var i = 0; i < count; i++)
{
    var label = places != null ? spot(places[i]) + " mm" : spot(lines[i][0]) + " to " + spot(lines[i][1]) + " mm";
    using (var step = new SubTransaction(doc))
    {
        try
        {
            // Where it is to stand, and what stands there now.
            XYZ first, last = null, shift = null;
            Tuple<Wall, XYZ> into = null;
            if (kind == "in a wall")
            {
                into = wallAt(places[i]);
                if (into == null) { left.Add(label + ": " + wallProblem); continue; }
                first = new XYZ(into.Item2.X, into.Item2.Y, stands.Z);
            }
            else if (places != null)
            {
                first = new XYZ(places[i][0] / MillimetresPerFoot, places[i][1] / MillimetresPerFoot, stands.Z);
                shift = first - stands;
                if (kind == "line") last = line.GetEndPoint(1) + shift;
            }
            else
            {
                first = new XYZ(lines[i][0][0] / MillimetresPerFoot, lines[i][0][1] / MillimetresPerFoot, stands.Z);
                last = new XYZ(lines[i][1][0] / MillimetresPerFoot, lines[i][1][1] / MillimetresPerFoot, stands.Z);
            }
            var there = alreadyThere(first, last, into == null ? null : into.Item1);
            if (there != null) { left.Add(label + ": one of this type is there already (id " + there.Id + ")"); continue; }

            Element made = null;
            var said = new List<string>();
            var outOfThis = 0;
            var stripsBefore = new HashSet<ElementId>(sweepsNow());
            step.Start();

            if (kind == "in a wall")
            {
                var wall = into.Item1;
                string owner;
                if (doc.IsWorkshared && WorksharingUtils.GetCheckoutStatus(doc, wall.Id, out owner) == CheckoutStatus.OwnedByOtherUser)
                    throw new InvalidOperationException("the wall there is being edited by " + owner);
                var width = widthOf(original);
                var curve = curveOf(wall);
                if (width.HasValue && Math.Min(first.DistanceTo(new XYZ(curve.GetEndPoint(0).X, curve.GetEndPoint(0).Y, first.Z)),
                        first.DistanceTo(new XYZ(curve.GetEndPoint(1).X, curve.GetEndPoint(1).Y, first.Z))) < width.Value / 2)
                    throw new InvalidOperationException("it is " + (width.Value * MillimetresPerFoot).ToString("0", invariant)
                        + " mm wide and would reach past the end of the wall");
                var level = doc.GetElement(original.LevelId) as Level;
                if (level == null) throw new InvalidOperationException("the original's level could not be read");
                var fresh = doc.Create.NewFamilyInstance(new XYZ(first.X, first.Y, level.ProjectElevation), instance.Symbol, wall, level,
                    StructuralType.NonStructural);
                if (fresh == null) throw new InvalidOperationException("Revit placed nothing");
                made = fresh;
                rebuild();
                // THE SETTINGS, ONE BY ONE. What Revit will not take is in `compared`.
                foreach (Parameter was in original.Parameters)
                {
                    if (!isSetting(was) || !was.HasValue) continue;
                    var now = made.get_Parameter(was.Definition);
                    if (now == null || now.IsReadOnly || sameValue(was, now)) continue;
                    try
                    {
                        if (was.StorageType == StorageType.Double) now.Set(was.AsDouble());
                        else if (was.StorageType == StorageType.Integer) now.Set(was.AsInteger());
                        else if (was.StorageType == StorageType.String) now.Set(was.AsString());
                        else now.Set(was.AsElementId());
                    }
                    catch (Exception) { }
                }
                rebuild();
                if (fresh.HandFlipped != instance.HandFlipped && fresh.CanFlipHand) fresh.flipHand();
                if (fresh.FacingFlipped != instance.FacingFlipped && fresh.CanFlipFacing) fresh.flipFacing();
                rebuild();
                var holder = fresh.Host as Wall;
                if (wholeWall(holder) != wall.Id)
                    throw new InvalidOperationException("Revit did not put it in the wall there (id " + wall.Id + ")");
                if (fresh.HandFlipped != instance.HandFlipped || fresh.FacingFlipped != instance.FacingFlipped)
                    said.Add("IT DOES NOT OPEN THE SAME WAY as the original, and Revit would not turn it");
                // ANOTHER OPENING IN THE SAME PLACE: side by side along the wall, by their
                // widths, both measured on the wall's own line, and at the same height.
                var mine = bandOf(fresh);
                foreach (var id in insertsOf(wall))
                {
                    if (id == fresh.Id) continue;
                    var other = doc.GetElement(id) as FamilyInstance;
                    var otherAt = other == null ? null : other.Location as LocationPoint;
                    var otherWidth = other == null ? null : widthOf(other);
                    var its = other == null ? null : bandOf(other);
                    if (otherAt == null || !width.HasValue || !otherWidth.HasValue || mine == null || its == null)
                    {
                        said.Add("whether it is clear of id " + id + " in the same wall could not be measured");
                        continue;
                    }
                    var between = apart(inMm(first), inMm(onLineOf(otherAt.Point, wall))) / MillimetresPerFoot;
                    if (between < (width.Value + otherWidth.Value) / 2 - WithinMm / MillimetresPerFoot
                        && mine[0] < its[1] - WithinMm / MillimetresPerFoot && its[0] < mine[1] - WithinMm / MillimetresPerFoot)
                        throw new InvalidOperationException("it would stand in " + nameOf(other) + " in the same wall");
                }
                said.Add("in wall id " + wall.Id + (wall.Id == wholeWall(instance.Host) ? ", the original's own wall" : ""));
            }
            else
            {
                if (places != null && kind == "point")
                {
                    var why = offHost(first, shift);
                    if (why.Length > 0) throw new InvalidOperationException(why);
                }
                // A RUN WITH NEW ENDS IS COPIED A KILOMETRE ASIDE AND THEN GIVEN ITS LINE:
                // a copy made on its original joins to it, and Revit was seen to refuse to
                // keep such a join (COPY_ELEMENTS, 2026-10-14).
                var by = places != null ? shift : new XYZ(1000000.0 / MillimetresPerFoot, 0, 0);
                var before = new HashSet<ElementId>(riders().Select(e => e.Id));
                var ids = ElementTransformUtils.CopyElement(doc, original.Id, by);
                rebuild();
                made = ids.Select(id => doc.GetElement(id)).FirstOrDefault(e => e != null && e.GetTypeId() == original.GetTypeId()
                    && e.GetType() == original.GetType() && (!(e is FamilyInstance) || ((FamilyInstance)e).SuperComponent == null));
                if (made == null) throw new InvalidOperationException("Revit copied nothing");
                // ONLY WHAT CAME WITH THIS COPY is taken out, never a thing that was there.
                var extra = cameWith(made, before);
                if (extra.Count > 0)
                {
                    doc.Delete(extra.Select(e => e.Id).ToList());
                    rebuild();
                    var still = cameWith(made, before);
                    if (still.Count > 0)
                        throw new InvalidOperationException("Revit copied " + string.Join(", ", still.Take(5).Select(nameOf))
                            + " with it and would not take " + (still.Count == 1 ? "it" : "them") + " out again");
                    outOfThis = extra.Count;
                    said.Add(extra.Count + " hosted element(s) that Revit copied with it taken out again");
                }
                if (lines != null)
                {
                    // A PINNED COPY takes no new line. It is pinned again after it.
                    var wasPinned = made.Pinned;
                    if (wasPinned) made.Pinned = false;
                    ((LocationCurve)made.Location).Curve = Line.CreateBound(first, last);
                    rebuild();
                    if (wasPinned)
                    {
                        try { made.Pinned = true; } catch (Exception) { }
                    }
                }
                if (instance != null && instance.Host != null && !(instance.Host is Level))
                {
                    var host = ((FamilyInstance)made).Host;
                    if (host == null || host.Id != instance.Host.Id)
                        throw new InvalidOperationException("off " + nameOf(instance.Host) + " it loses its host. PLACE_HOSTED_FAMILY "
                            + "and PLACE_FAMILY_ON_FACE put this type on another host");
                }
            }

            // READ BACK: the type and the place.
            if (made.GetTypeId() != original.GetTypeId()) throw new InvalidOperationException("Revit gave it another type");
            var near = WithinMm / MillimetresPerFoot;
            if (last == null)
            {
                var spotNow = made.Location as LocationPoint;
                if (spotNow == null || apart(inMm(onLineOf(spotNow.Point, into == null ? null : into.Item1)), inMm(first)) > WithinMm
                    || Math.Abs(spotNow.Point.Z - first.Z) > near)
                    throw new InvalidOperationException("Revit put it at " + (spotNow == null ? "no place"
                        : spot(inMm(spotNow.Point)) + " mm, height " + inMm(spotNow.Point)[2].ToString("0.#", invariant) + " mm"));
            }
            else
            {
                var curveNow = curveOf(made);
                if (curveNow == null || !curveNow.IsBound
                    || !((curveNow.GetEndPoint(0).DistanceTo(first) < near && curveNow.GetEndPoint(1).DistanceTo(last) < near)
                        || (curveNow.GetEndPoint(0).DistanceTo(last) < near && curveNow.GetEndPoint(1).DistanceTo(first) < near)))
                    throw new InvalidOperationException("Revit put it " + (curveNow == null || !curveNow.IsBound ? "on no line"
                        : "from " + spot(inMm(curveNow.GetEndPoint(0))) + " to " + spot(inMm(curveNow.GetEndPoint(1))) + " mm"));
            }

            // THE SETTINGS, and what does not travel.
            var system = keepSystem(made);
            if (system.Key != 0) said.Add(system.Value);
            var settings = compared(made);
            foreach (var name in settings.Item2) unlikeNames.Add(name);
            said.Add(settings.Item1 + " settings the same" + (settings.Item2.Count == 0 ? ""
                : ", NOT THE SAME: " + string.Join(", ", settings.Item2)));
            var markWas = original.get_Parameter(BuiltInParameter.ALL_MODEL_MARK);
            var markNow = made.get_Parameter(BuiltInParameter.ALL_MODEL_MARK);
            if (markWas != null && markNow != null && !string.IsNullOrEmpty(markNow.AsString())
                && markNow.AsString() == markWas.AsString()) markSame++;
            if (doc.IsWorkshared && doc.GetWorksetId(made.Id) != doc.GetWorksetId(original.Id))
                said.Add("on workset '" + doc.GetWorksetTable().GetWorkset(doc.GetWorksetId(made.Id)).Name + "', the original is on '"
                    + doc.GetWorksetTable().GetWorkset(doc.GetWorksetId(original.Id)).Name + "'");
            // THE NEIGHBOURS at its new place: what Revit joined it to, and what of the
            // same kind it stands in.
            var wallMade = made as Wall;
            var wallLine = wallMade == null ? null : wallMade.Location as LocationCurve;
            if (wallLine != null)
            {
                var joined = new HashSet<string>();
                foreach (var end in new[] { 0, 1 })
                    foreach (Element other in wallLine.get_ElementsAtJoin(end))
                        if (other.Id != made.Id) joined.Add(other.Id.ToString());
                if (joined.Count > 0) said.Add("Revit joined its ends to id " + string.Join(", ", joined));
            }
            var room = made is FamilyInstance && kind == "point" ? made.get_BoundingBox(null) : null;
            var skin = ApartMm / MillimetresPerFoot;
            if (room != null && made.Category != null && room.Max.X - room.Min.X > 2 * skin && room.Max.Y - room.Min.Y > 2 * skin
                && room.Max.Z - room.Min.Z > 2 * skin)
            {
                var inner = new Outline(room.Min + new XYZ(skin, skin, skin), room.Max - new XYZ(skin, skin, skin));
                var inIt = new FilteredElementCollector(doc).OfCategoryId(made.Category.Id).WhereElementIsNotElementType()
                    .WherePasses(new BoundingBoxIntersectsFilter(inner)).Where(e => e.Id != made.Id
                        && (!(e is FamilyInstance) || ((FamilyInstance)e).SuperComponent == null)).ToList();
                if (inIt.Count > 0)
                    said.Add("ITS BOX OVERLAPS id " + string.Join(", ", inIt.Take(5).Select(e => e.Id.ToString())) + " of the same category");
            }
            if (made.Pinned) said.Add("pinned, as the original");
            else if (original.Pinned) said.Add("NOT PINNED, and the original is");
            // WHAT CAME WITH IT AND STAYS, read off the new one.
            // In a try of its own: a new one that is right is never put back for a note about it.
            var skins = skinsOf(made);
            if (skins.Item1 + skins.Item2 > 0)
                said.Add("with " + (skins.Item1 > 0 ? "insulation" : "") + (skins.Item1 > 0 && skins.Item2 > 0 ? " and " : "")
                    + (skins.Item2 > 0 ? "lining" : "") + " that came with it");
            var stripsOfThis = 0;
            var open = false;
            try
            {
                var strips = sweepsNow().Where(id => !stripsBefore.Contains(id)).ToList();
                stripsOfThis = strips.Count;
                if (strips.Count > 0)
                    said.Add(strips.Count + " wall sweep(s) or reveal(s) came with it, id " + string.Join(", ", strips.Take(5)));
                var ends = endsOf(made);
                if (ends.Count > 0)
                {
                    var on = ends.Where(e => e.IsConnected).ToList();
                    var to = on.SelectMany(e => e.AllRefs.Cast<Connector>()).Select(r => r.Owner).Where(o => o != null && o.Id != made.Id
                        && !(o is MEPSystem) && !(o is InsulationLiningBase)).Select(o => o.Id.ToString()).Distinct().ToList();
                    open = on.Count == 0;
                    said.Add(open ? "NOT CONNECTED, " + ends.Count + " open connector(s)"
                        : on.Count + " of " + ends.Count + " connector(s) connected" + (to.Count > 0 ? " to id " + string.Join(", ", to) : ""));
                }
            }
            catch (Exception ex) { said.Add("its connectors or wall sweeps could not be read (" + ex.Message + ")"); }
            var optionNow = made.DesignOption == null ? "" : made.DesignOption.Name;
            var optionWas = original.DesignOption == null ? "" : original.DesignOption.Name;
            if (optionNow != optionWas)
                said.Add("in " + (optionNow.Length == 0 ? "the main model" : "the design option '" + optionNow + "'"));
            if (original.GroupId != ElementId.InvalidElementId && made.GroupId == ElementId.InvalidElementId)
                said.Add("not in the original's group");

            step.Commit();
            created.Add(made.Id);
            takenOut += outOfThis;
            stripsCame += stripsOfThis;
            if (open) unjoined++;
            if (system.Key > 0) systemBack++;
            if (system.Key < 0) systemLost++;
            // HOW FAR FROM THE ORIGINAL is said each time: one place typed in metres is a
            // real place, and only this number shows it.
            told.Add("id " + made.Id + " at " + label + ", " + apart(inMm(first), inMm(stands)).ToString("0", invariant)
                + " mm from the original: " + string.Join("; ", said));
        }
        catch (Exception ex)
        {
            if (rebuildFailed)
                throw new InvalidOperationException("Revit could not rebuild the model with the new one at " + label + ": " + ex.Message
                    + " Nothing was kept, not even the ones before it.");
            if (step.HasStarted() && !step.HasEnded()) step.RollBack();
            left.Add(label + ": " + ex.Message);
        }
    }
}

// ---------------------------------------------------------------------------
eachNew = string.Join("\n", told);
leftOut = string.Join("\n", left);
if (refused.Length > 0)
{
    refused += ". Nothing was made.";
    findings.Add(refused);
}
else
{
    findings.Add(created.Count + " of " + count + " made like " + nameOf(original) + ", each read back.");
    if (left.Count > 0) findings.Add(left.Count + " LEFT OUT, each with its reason in leftOut.");
    if (unlikeNames.Count > 0)
        findings.Add("Not the same as on the original: " + string.Join(", ", unlikeNames.OrderBy(n => n, StringComparer.Ordinal)) + ".");
    if (systemBack > 0)
        findings.Add(systemBack + " new one(s) had lost their system in Revit's copy and were set back to the original's System Type.");
    if (systemLost > 0)
        findings.Add(systemLost + " new one(s) are NOT on the original's System Type - why is in eachNew.");
    if (markSame > 0)
        findings.Add(markSame + " new one(s) carry the original's Mark. Heron leaves a Mark as Revit gives it - give them their own.");
    if (takenOut > 0)
        findings.Add(takenOut + " door(s), window(s), opening(s) or other hosted element(s) that Revit copied with it were taken out again.");
    if (notChecked.Length > 0) findings.Add(notChecked + ".");

    // WHAT THE ORIGINAL HAS: what came along with it, and what did not.
    if (created.Count > 0)
    {
        if (unjoined > 0)
            findings.Add(unjoined + " new one(s) are NOT CONNECTED to anything - a place says nothing about what to join.");
        var skinsWere = skinsOf(original);
        if (skinsWere.Item1 + skinsWere.Item2 > 0)
        {
            var bare = created.Count(id =>
            {
                var skinsNow = skinsOf(doc.GetElement(id));
                return skinsWere.Item1 > 0 && skinsNow.Item1 == 0 || skinsWere.Item2 > 0 && skinsNow.Item2 == 0;
            });
            if (bare < created.Count)
                findings.Add("The insulation or lining of the original came along with " + (created.Count - bare) + " new one(s).");
            if (bare > 0)
                findings.Add(bare + " new one(s) do not have all the insulation or lining of the original. SET_MEP_INSULATION puts it on.");
        }
        if (stripsCame > 0)
            findings.Add(stripsCame + " wall sweep(s) or reveal(s) put on the original by hand came along. Delete them if they are not wanted.");
        foreach (var end in new[] { BuiltInParameter.WALL_TOP_IS_ATTACHED, BuiltInParameter.WALL_BOTTOM_IS_ATTACHED })
        {
            var attached = wallGiven == null ? null : wallGiven.get_Parameter(end);
            if (attached == null || attached.AsInteger() != 1) continue;
            var free = created.Count(id =>
            {
                var now = doc.GetElement(id).get_Parameter(end);
                return now == null || now.AsInteger() != 1;
            });
            if (free > 0) findings.Add("The original's " + (end == BuiltInParameter.WALL_TOP_IS_ATTACHED ? "top" : "base")
                + " is attached to another element and " + free + " new wall(s) are not. ATTACH_WALLS attaches them.");
        }
    }
}
