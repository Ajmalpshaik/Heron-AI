// NOT STANDALONE. Assumes `doc` and `elements` are in scope, and leaves
// `upperLimits`, `limitOffsetsMm`, `gapsMm`, `reachesSlab`, `stopsShort`,
// `throughSlab`, `noSlabAbove`, `unplaced`, `notSpatial`, `topNotRead`,
// `slabNotRead` and `findings` behind.
//
// READ ONLY. Opens no transaction and needs none. SET_ROOM_LIMITS is the write
// that moves a room's top; this only says where each one is.
//
// WHERE A ROOM STOPS AT THE TOP is two parameters read together - its Upper
// Limit, a level, and its Limit Offset from that level - measured from the
// floor it stands on, its own level plus its Base Offset. The same four
// built-in parameters SET_ROOM_LIMITS writes and reads back.
//
// THE SLAB ABOVE is found at the room's own location point: a vertical line
// from 10 mm above the room's floor, 30 m up, is cut with the solids of every
// floor and roof of THIS model whose box it passes through, and the lowest
// entry point is the underside of the slab over that point. Exact for a sloped
// slab and an L-shaped one, because it is the slab's solid and not its box.
// Its costs, stated: one point per room, so a room whose location point has
// been left outside it, or a slab with a hole over that point, answers for the
// point; and a slab in a LINKED model is not read - a room with only a linked
// slab over it is named in `noSlabAbove`, which says so.
//
// FOUR ANSWERS, NEVER AVERAGED. Within 5 mm of the underside: reaches it.
// Below it by more: stops short, with the gap. Above it by more: set through
// the slab, with how far. Nothing over the point in this model: no slab above.
// Every distance is said in millimetres above the room's own floor.
//
// A READ THAT FAILED IS NONE OF THE FOUR (version 2). A limit or an offset Revit
// would not give was taken as 0, and a slab it would not give as no slab at all.
// Now the room goes in `topNotRead` or `slabNotRead`, by name; and where a slab
// was found but another over the point could not be read, the line says a lower
// one may be missing.

const double MillimetresPerFoot = 304.8;
const double Tolerance = 5.0 / MillimetresPerFoot;
const double StartAbove = 10.0 / MillimetresPerFoot;
const double SearchHeight = 30000.0 / MillimetresPerFoot;
const double Reach = 0.05;

var upperLimits = new Dictionary<ElementId, string>();
var limitOffsetsMm = new Dictionary<ElementId, double>();
var gapsMm = new Dictionary<ElementId, double>();
var reachesSlab = new List<ElementId>();
var stopsShort = new List<ElementId>();
var throughSlab = new List<ElementId>();
var noSlabAbove = new List<ElementId>();
var unplaced = new List<ElementId>();
var notSpatial = new List<ElementId>();
var topNotRead = new List<ElementId>();
var slabNotRead = new List<ElementId>();
var findings = new List<string>();
var lines = new List<string>();

var roomsCategory = new ElementId(BuiltInCategory.OST_Rooms);
var spacesCategory = new ElementId(BuiltInCategory.OST_MEPSpaces);
var slabCategories = new List<BuiltInCategory> { BuiltInCategory.OST_Floors, BuiltInCategory.OST_Roofs };
var geometryOptions = new Options { ComputeReferences = false, DetailLevel = ViewDetailLevel.Fine };
var cutOptions = new SolidCurveIntersectionOptions { ResultType = SolidCurveIntersectionMode.CurveSegmentsInside };

foreach (var element in elements ?? new List<Element>())
{
    if (element == null) continue;

    var category = element.Category;
    if (category == null || (category.Id != roomsCategory && category.Id != spacesCategory))
    {
        notSpatial.Add(element.Id);
        continue;
    }

    // Revit's own Name for a room is its name AND its number, so the name is
    // read from its parameter - or the number is said twice.
    var number = element.get_Parameter(BuiltInParameter.ROOM_NUMBER);
    var nameOnly = element.get_Parameter(BuiltInParameter.ROOM_NAME);
    var label = element.Name;
    if (nameOnly != null && !string.IsNullOrEmpty(nameOnly.AsString()))
        label = ((number == null ? "" : number.AsString() ?? "") + " " + nameOnly.AsString()).Trim();

    var spatial = element as SpatialElement;
    var located = element.Location as LocationPoint;
    if (spatial == null || located == null || spatial.Area <= 0)
    {
        unplaced.Add(element.Id);
        lines.Add(string.Format("{0} (id {1}): not placed, or not enclosed - it has no area, so it has no top to read",
            label, element.Id));
        continue;
    }

    Level baseLevel = null;
    Level upperLevel = null;
    double baseOffset = 0;
    double limitOffset = 0;
    var unread = new List<string>();
    try { baseLevel = doc.GetElement(element.get_Parameter(BuiltInParameter.ROOM_LEVEL_ID).AsElementId()) as Level; }
    catch { }
    if (baseLevel == null) unread.Add("level");
    try { upperLevel = doc.GetElement(element.get_Parameter(BuiltInParameter.ROOM_UPPER_LEVEL).AsElementId()) as Level; }
    catch { unread.Add("Upper Limit"); }
    try { baseOffset = element.get_Parameter(BuiltInParameter.ROOM_LOWER_OFFSET).AsDouble(); }
    catch { unread.Add("Base Offset"); }
    try { limitOffset = element.get_Parameter(BuiltInParameter.ROOM_UPPER_OFFSET).AsDouble(); }
    catch { unread.Add("Limit Offset"); }

    if (unread.Count > 0)
    {
        topNotRead.Add(element.Id);
        lines.Add(string.Format("{0} (id {1}): its {2} could not be read, so its top could not be worked out",
            label, element.Id, string.Join(" and its ", unread.ToArray())));
        continue;
    }

    // An Upper Limit left empty measures from the room's own level, as the
    // Properties palette shows it.
    var topLevel = upperLevel ?? baseLevel;
    var floorZ = baseLevel.ProjectElevation + baseOffset;
    var top = topLevel.ProjectElevation + limitOffset;
    upperLimits[element.Id] = topLevel.Name;
    limitOffsetsMm[element.Id] = Math.Round(limitOffset * MillimetresPerFoot, 1);

    // The slab over the room's location point.
    var x = located.Point.X;
    var y = located.Point.Y;
    var start = floorZ + StartAbove;
    var end = floorZ + SearchHeight;
    double underside = double.MaxValue;
    Element slab = null;
    // What of the slabs over this point would not be read, and Revit's words
    // for the first.
    var slabsFailed = 0;
    var slabWhy = "";
    try
    {
        var box = new Outline(new XYZ(x - Reach, y - Reach, start), new XYZ(x + Reach, y + Reach, end));
        var candidates = new FilteredElementCollector(doc)
            .WherePasses(new ElementMulticategoryFilter(slabCategories))
            .WhereElementIsNotElementType()
            .WherePasses(new BoundingBoxIntersectsFilter(box));
        var upward = Line.CreateBound(new XYZ(x, y, start), new XYZ(x, y, end));

        foreach (var candidate in candidates)
        {
            var failedHere = "";
            try
            {
            var pending = new Stack<GeometryElement>();
            var geometry = candidate.get_Geometry(geometryOptions);
            if (geometry != null) pending.Push(geometry);
            while (pending.Count > 0)
            {
                foreach (GeometryObject piece in pending.Pop())
                {
                    var solid = piece as Solid;
                    if (solid != null && solid.Volume > 0)
                    {
                        SolidCurveIntersection cut = null;
                        try { cut = solid.IntersectWithCurve(upward, cutOptions); }
                        catch (Exception ex) { failedHere = ex.Message; }
                        if (cut == null) continue;
                        for (var i = 0; i < cut.SegmentCount; i++)
                        {
                            var segment = cut.GetCurveSegment(i);
                            var entry = Math.Min(segment.GetEndPoint(0).Z, segment.GetEndPoint(1).Z);
                            // A segment that begins where the line begins is a slab the
                            // room's floor sits inside - not one over it.
                            if (entry <= start + 1e-6) continue;
                            if (entry < underside)
                            {
                                underside = entry;
                                slab = candidate;
                            }
                        }
                        continue;
                    }
                    var instance = piece as GeometryInstance;
                    if (instance != null)
                    {
                        var inner = instance.GetInstanceGeometry();
                        if (inner != null) pending.Push(inner);
                    }
                }
            }
            }
            catch (Exception ex) { failedHere = ex.Message; }
            if (failedHere.Length > 0)
            {
                slabsFailed++;
                if (slabWhy.Length == 0) slabWhy = string.Format("id {0}: {1}", candidate.Id, failedHere);
            }
        }
    }
    catch (Exception ex)
    {
        slabsFailed++;
        if (slabWhy.Length == 0) slabWhy = ex.Message;
    }

    var limitText = string.Format("{0} {1:+0;-0;0} mm, a top {2:0} mm above its floor",
        topLevel.Name, limitOffset * MillimetresPerFoot, (top - floorZ) * MillimetresPerFoot);

    if (slab == null && slabsFailed > 0)
    {
        slabNotRead.Add(element.Id);
        lines.Add(string.Format("{0} (id {1}): Upper Limit {2}; the slab above it COULD NOT BE READ ({3}) - "
            + "this is not a room with no slab over it", label, element.Id, limitText, slabWhy));
        continue;
    }

    if (slab == null)
    {
        noSlabAbove.Add(element.Id);
        lines.Add(string.Format("{0} (id {1}): Upper Limit {2}; no floor or roof of this model over it "
            + "within 30 m - a slab in a linked model is not read", label, element.Id, limitText));
        continue;
    }

    var gap = underside - top;
    gapsMm[element.Id] = Math.Round(gap * MillimetresPerFoot, 1);
    var slabText = string.Format("{0} '{1}' (id {2}), its underside {3:0} mm above the floor",
        slab.Category != null ? slab.Category.Name : "slab", slab.Name, slab.Id,
        (underside - floorZ) * MillimetresPerFoot);
    if (slabsFailed > 0)
        slabText += string.Format(" - {0} other floor or roof over it could not be read ({1}), so a lower one "
            + "may be missing here", slabsFailed, slabWhy);

    if (Math.Abs(gap) <= Tolerance)
    {
        reachesSlab.Add(element.Id);
        lines.Add(string.Format("{0} (id {1}): Upper Limit {2} - REACHES the underside of {3}",
            label, element.Id, limitText, slabText));
    }
    else if (gap > 0)
    {
        stopsShort.Add(element.Id);
        lines.Add(string.Format("{0} (id {1}): Upper Limit {2} - STOPS {3:0} mm SHORT of {4}",
            label, element.Id, limitText, gap * MillimetresPerFoot, slabText));
    }
    else
    {
        throughSlab.Add(element.Id);
        lines.Add(string.Format("{0} (id {1}): Upper Limit {2} - SET {3:0} mm ABOVE the underside of {4}",
            label, element.Id, limitText, -gap * MillimetresPerFoot, slabText));
    }
}

findings.Add(string.Format(
    "{0} rooms or spaces read: {1} reach the underside of the slab above (within 5 mm), {2} stop short of it, "
    + "{3} are set above it, {4} have no floor or roof of this model over them, {5} are not placed or not "
    + "enclosed, {6} are not rooms or spaces{7}. Nothing was changed",
    reachesSlab.Count + stopsShort.Count + throughSlab.Count + noSlabAbove.Count + unplaced.Count
        + topNotRead.Count + slabNotRead.Count,
    reachesSlab.Count, stopsShort.Count, throughSlab.Count, noSlabAbove.Count, unplaced.Count, notSpatial.Count,
    topNotRead.Count + slabNotRead.Count == 0 ? "" : string.Format(
        ", {0} have a level, limit or offset that could not be read, {1} have a slab above that could not be read",
        topNotRead.Count, slabNotRead.Count)));
findings.AddRange(lines);
