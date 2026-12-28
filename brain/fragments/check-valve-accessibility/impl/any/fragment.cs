// NOT STANDALONE. Assumes `doc`, `accessories`, `envelope`, `maxReachHeight`
// and `includeLinks` are in scope; leaves `findings`, `obstructed`,
// `needAccessPanel`, `outOfReach`, `linksSearched` and `linkedMatches` behind.
//
// READ ONLY. Opens no transaction and needs none. `envelope` and
// `maxReachHeight` arrive in MILLIMETRES and are divided below.
//
// VERSION 4 (2026-12-27, row 5b-2512) - ONLY WHAT IS NEAR THE VALVE IS OPENED.
// 126 valves in a model of 18,246 elements ran past the 50 second limit with no
// answer, 0.46 seconds each: for every valve Revit was asked about the solid of
// every element in the model. The boxes are compared first now.
//
// VERSION 5 (2026-12-28, rows 5b-2900 and 5b-2901) - THE CEILING BELOW THE VALVE IS
// WHAT HIDES IT. The ray went UP, so a valve at 3000 over a ceiling at 2700 read
// "none over it" and one standing in the open room below it was sent for a panel.
// And a valve with no level of its own had no height at all; it is measured from
// the nearest level at or below it now, and the line says which.
//
// THREE SEPARATE QUESTIONS, EACH ANSWERED SEPARATELY, because each has a
// different fix:
//   ROOM    - something inside the operating envelope. Move the obstruction.
//   CEILING - it sits above a ceiling, so it needs an ACCESS PANEL. A drawing
//             item, not a modelling one, and the thing most often forgotten.
//   HEIGHT  - out of reach from the floor. Platform, chain wheel, or relocate.
// A valve can pass one and fail another, so all three are reported per valve.
//
// THE VALVE'S OWN PIPE IS NOT IN ITS WAY, AND NEITHER IS THAT PIPE'S INSULATION
// (version 3, 2026-12-21). Insulation is an element of its own, so leaving the
// joined pipe out did not leave out what is wrapped round it. One on another
// run is an obstruction like anything else.
//
// ABOVE A CEILING IS NOT A FAULT. Most valves live in the ceiling void. The
// finding is that each NEEDS A PANEL, and that list goes to the architect. A
// check that cries wolf about every valve gets switched off by lunchtime.
//
// THE CEILING IS LOOKED FOR STRAIGHT DOWN FROM THE MIDDLE OF THE VALVE, in the
// ceilings, floors and roofs themselves and in no view. A floor or a roof met
// first ends the search. One whose shape cannot be read is SAID, never passed as
// "none". The distance is to the ceiling's underside, the height it is known by.
//
// HEIGHT IS ABOVE THE ACCESSORY'S OWN LEVEL, using ProjectElevation. A level has
// two heights and only one is in the same space as a point in the model. A
// raised floor makes the real reach shorter than this number.
//
// THE ARCHITECTURE IS USUALLY A LINK, AND IT IS READ ONLY WHEN ASKED FOR - D-59.
// With `includeLinks` set, the ROOM and CEILING questions are asked of every
// loaded link too: the operating envelope is carried into each placement and
// tested against that link's elements (rooms, spaces and areas are space, not
// obstructions), and the same vertical line goes through its ceilings, floors
// and roofs. Each accessory the links answer for gets a line in `linkedMatches`
// - the linked obstruction or ceiling, with its type, id IN THE LINK and Fire
// Rating. `obstructed`, `needAccessPanel` and `outOfReach` name this model's
// elements only - the linked verdict is TEXT, so nothing from a link reaches the
// next step (FRAGMENT-ISSUES row 75). A FLOOR IS A FLOOR WHEREVER IT IS MODELLED:
// with the links read, a linked slab between a valve and a ceiling of this model
// ends the search too, and the other way round. NESTED LINKS ARE NOT READ, AND
// THE ANSWER COUNTS THEM. Only model elements are read from a link, never its
// views or sheets.

// MILLIMETRES IN, FEET INSIDE (D-71). Every length a caller types is
// millimetres. The add-in converts an XYZ at the boundary and cannot convert a
// bare double - nothing in a contract says which doubles are lengths - so the
// conversion belongs here, once, before the value is used for anything.
const double MillimetresPerFoot = 304.8;
maxReachHeight = maxReachHeight / MillimetresPerFoot;

// AND `envelope` IS THE OTHER LENGTH, which the first pass of this block
// missed. It is added to and subtracted from `centre`, an XYZ in Revit's own
// units, to build the operating zone - so an unconverted 500 meant 500 FEET
// and put a 152-metre box around every valve. Everything within reach of a
// building would have read as an obstruction, and the check that exists to
// find crowded valves would have condemned all of them.
envelope = envelope / MillimetresPerFoot;

// ---- D-59: which links, only when asked for --------------------------------

var linksSearched = 0;
var linkedMatches = new List<string>();
var linkedTotal = 0;
var nestedLinks = 0;

// One entry per link FILE, keyed by link type - a file placed twice is one
// model placed twice, and counting placements would report a job with four
// links as having nine. LIST_LINKED_MODELS' rule, as REPORT_AREAS applies it.
var linkTypes = new List<ElementId>();
var linkDocs = new List<Document>();
var linkPlacements = new List<List<RevitLinkInstance>>();

if (includeLinks)
{
    foreach (var instance in new FilteredElementCollector(doc)
        .OfClass(typeof(RevitLinkInstance)).Cast<RevitLinkInstance>())
    {
        if (instance == null) continue;

        var typeId = instance.GetTypeId();
        if (typeId == null || typeId == ElementId.InvalidElementId) continue;

        var known = linkTypes.IndexOf(typeId);
        if (known >= 0) { linkPlacements[known].Add(instance); continue; }

        // LOADED IS ESTABLISHED BY ASKING FOR THE DOCUMENT, never by a status.
        Document linked = null;
        try { linked = instance.GetLinkDocument(); }
        catch (Exception) { linked = null; }
        if (linked == null) continue;

        linkTypes.Add(typeId);
        linkDocs.Add(linked);
        linkPlacements.Add(new List<RevitLinkInstance> { instance });

        try
        {
            nestedLinks += new FilteredElementCollector(linked)
                .OfClass(typeof(RevitLinkInstance)).GetElementCount();
        }
        catch (Exception) { }
    }
    linksSearched = linkDocs.Count;
}


// Fire Rating by the name Revit's own walls, floors and doors carry it under,
// on the element first and then its type. Read as the palette shows it. A
// family that calls it something else reads "not set" - said, never guessed.
// TWO PARAMETERS BY THAT NAME where the lookup lands - a shared or project
// "Fire Rating" bound beside the built-in one - read "NOT READ" with the
// count, never either value: asked by name, Revit returns "the first one
// encountered", which its own reference says "is determined at random"
// (D-54 s3, FRAGMENT-ISSUES 5b-203). The guard check-sleeve-size carries.
Func<Element, string> fireRatingOf = element =>
{
    Element type = null;
    try { type = element.Document.GetElement(element.GetTypeId()); } catch (Exception) { }
    foreach (var source in new[] { element, type })
    {
        if (source == null) continue;
        // Two by this name where the lookup lands: said, never read (5b-203).
        var sharing = 0;
        try { sharing = source.GetParameters("Fire Rating").Count; } catch (Exception) { }
        if (sharing > 1) return "NOT READ - " + sharing + " parameters share that name";
        Parameter parameter = null;
        try { parameter = source.LookupParameter("Fire Rating"); } catch (Exception) { }
        if (parameter == null || !parameter.HasValue) continue;
        string text = null;
        try
        {
            text = parameter.StorageType == StorageType.String
                ? parameter.AsString() : parameter.AsValueString();
        }
        catch (Exception) { }
        if (!string.IsNullOrEmpty(text)) return text;
    }
    return "not set";
};

// A linked element as text: the category, 'Family: Type', its id IN THE LINK
// (never this model's), and its Fire Rating.
Func<Document, Element, string> describeLinked = (linked, element) =>
{
    var typeName = "";
    try
    {
        var type = linked.GetElement(element.GetTypeId()) as ElementType;
        if (type != null)
            typeName = string.IsNullOrEmpty(type.FamilyName)
                ? type.Name : type.FamilyName + ": " + type.Name;
    }
    catch (Exception) { }
    return string.Format("{0} '{1}' (id {2} in the link), Fire Rating {3}",
        element.Category == null ? "element" : element.Category.Name,
        typeName, element.Id, fireRatingOf(element));
};

// VERSION 4: WHAT STANDS INSIDE A ZONE, THE QUICK QUESTION FIRST. Revit opens the
// geometry of every element it is asked about here, so the ones whose box is
// nowhere near the zone are put aside before that. 30 mm to spare all round, and
// a zone whose box cannot be read is asked without it, as before.
Func<Document, Solid, FilteredElementCollector> insideOf = (model, solid) =>
{
    XYZ low = null, high = null;
    foreach (Edge edge in solid.Edges)
    {
        foreach (var p in edge.Tessellate())
        {
            low = low == null ? p : new XYZ(Math.Min(low.X, p.X), Math.Min(low.Y, p.Y), Math.Min(low.Z, p.Z));
            high = high == null ? p : new XYZ(Math.Max(high.X, p.X), Math.Max(high.Y, p.Y), Math.Max(high.Z, p.Z));
        }
    }
    var spare = new XYZ(0.1, 0.1, 0.1);
    var near = new FilteredElementCollector(model).WhereElementIsNotElementType();
    if (low != null)
        near = near.WherePasses(new BoundingBoxIntersectsFilter(new Outline(low - spare, high + spare)));
    return near.WherePasses(new ElementIntersectsSolidFilter(solid));
};

var linkBlocked = "";
var linkBlockedCount = 0;
var linkPanelCount = 0;
var notObstructions = new List<ElementId> { new ElementId(BuiltInCategory.OST_Rooms),
    new ElementId(BuiltInCategory.OST_MEPSpaces), new ElementId(BuiltInCategory.OST_Areas) };

var findings = new List<string>();
var obstructed = new List<ElementId>();
var needAccessPanel = new List<ElementId>();
var outOfReach = new List<ElementId>();

// ---- THE CEILING ON A VERTICAL LINE: begin. Word for word the same in
// CHECK_VALVE_ACCESSIBILITY and CHECK_CEILING_COORDINATION; change both.
//
// NO VIEW IS ASKED. A ray in a 3D view meets only what that view shows, and on
// Revit 2024 three views of one model met no ceiling where eleven others did. The
// ceilings, floors and roofs themselves are cut by a vertical line instead: the
// boxes first, and the shape of one only when a line passes through its box.
// ---- RUN ALONE: begin
// `things` is one line each: {1 a ceiling, 0 a floor or a roof; 1 in a link, 0 in
// this model; the underside of its box; the top of its box}. `cutAt` gives the
// pieces of one on the line, {underside, top} each: none where the line misses it,
// null where its shape could not be read - and that one goes in `unread`. A floor
// or a roof met first, here or in a link, ends the search: a ceiling past it is
// another storey's. Answers {the ceiling here or -1, its underside, the ceiling in
// a link or -1, its underside}, the first met going that way from `z`.
Func<double, bool, IList<double[]>, Func<int, IList<double[]>>, IList<int>, double[]> firstCeiling =
    (z, down, things, cutAt, unread) =>
{
    const double hair = 0.0003;
    var none = double.NegativeInfinity;
    var start = down ? z : -z;
    Func<int, double> boxNear = i => Math.Min(start, down ? things[i][3] : -things[i][2]);
    Func<int, double> boxFar = i => down ? things[i][2] : -things[i][3];
    var ahead = Enumerable.Range(0, things.Count).Where(i => boxFar(i) <= start + hair)
        .OrderByDescending(i => boxNear(i)).ToList();
    var wanted = new[] { ahead.Any(i => things[i][0] > 0.5 && things[i][1] < 0.5),
                         ahead.Any(i => things[i][0] > 0.5 && things[i][1] > 0.5) };
    var met = new[] { none, none };
    var which = new[] { -1, -1 };
    var under = new[] { 0.0, 0.0 };
    var stop = none;
    if (wanted[0] || wanted[1])
    {
        foreach (var i in ahead)
        {
            var open = Enumerable.Range(0, 2).Where(k => wanted[k]).Select(k => met[k]).Min();
            if (boxNear(i) < Math.Max(stop, open) - hair) break;
            var pieces = cutAt(i);
            if (pieces == null) { unread.Add(i); continue; }
            var isCeiling = things[i][0] > 0.5;
            var where = things[i][1] > 0.5 ? 1 : 0;
            foreach (var piece in pieces)
            {
                var far = down ? piece[0] : -piece[1];
                if (isCeiling ? far > start + hair : far > start - hair) continue;
                var at = Math.Min(start, down ? piece[1] : -piece[0]);
                if (!isCeiling) stop = Math.Max(stop, at);
                else if (at > met[where]) { met[where] = at; which[where] = i; under[where] = piece[0]; }
            }
        }
    }
    for (var k = 0; k < 2; k++) if (which[k] >= 0 && met[k] < stop - hair) which[k] = -1;
    return new[] { which[0], under[0], which[1], under[1] };
};
// ---- RUN ALONE: end

// From a point, down or up: the ceiling of this model and its underside, the
// ceiling of a link and its underside in this model's height, and what stands on
// that line and could not be read. An element of a design option meets that option.
Func<XYZ, bool, Element, Tuple<Element, double, Element, double, string>> ceilingFrom = null;
var hostCeilings = 0;
var passedOver = "";
{
    var bodies = new List<Element>();
    var boxes = new List<BoundingBoxXYZ>();
    var kinds = new List<double>();
    var placed = new List<Transform>();
    var options = new List<string>();
    var shapes = new Dictionary<string, List<Solid>>();
    var past = 0;
    var linksNotRead = 0;
    var three = new ElementMulticategoryFilter(new List<BuiltInCategory> {
        BuiltInCategory.OST_Ceilings, BuiltInCategory.OST_Floors, BuiltInCategory.OST_Roofs });
    var ceilingCategory = new ElementId(BuiltInCategory.OST_Ceilings);

    Action<Document, IList<Transform>> gather = (model, at) =>
    {
        foreach (var one in new FilteredElementCollector(model).WherePasses(three).WhereElementIsNotElementType())
        {
            var box = one.get_BoundingBox(null);
            if (box == null || one.Category == null) continue;
            var isCeiling = one.Category.Id == ceilingCategory;
            var gone = false;
            try { gone = one.DemolishedPhaseId != ElementId.InvalidElementId; } catch (Exception) { }
            if (gone) { past++; continue; }
            var option = one.DesignOption == null || one.DesignOption.IsPrimary ? "" : one.DesignOption.Id.ToString();
            if (option.Length > 0) past++;
            if (option.Length > 0 && at != null) continue;
            if (isCeiling && at == null) hostCeilings++;
            foreach (var transform in at ?? new List<Transform> { null })
            {
                bodies.Add(one); boxes.Add(box); kinds.Add(isCeiling ? 1 : 0); placed.Add(transform); options.Add(option);
            }
        }
    };
    gather(doc, null);
    for (var i = 0; i < linkDocs.Count; i++)
    {
        try { gather(linkDocs[i], linkPlacements[i].Select(each => each.GetTotalTransform()).ToList()); }
        catch (Exception) { linksNotRead++; }
    }
    if (past > 0) passedOver = past + " ceiling(s), floor(s) or roof(s) were passed over: demolished, or in a design "
        + "option that is not the primary one";
    if (linksNotRead > 0) passedOver += (passedOver.Length > 0 ? ". " : "") + "The ceilings and floors of "
        + linksNotRead + " link(s) could NOT be read";

    // The solids of one element, null when Revit gave no shape at all.
    Func<int, List<Solid>> shapeOf = i =>
    {
        var key = (placed[i] == null ? "" : bodies[i].Document.Title + "|" + bodies[i].Document.PathName + "|") + bodies[i].Id;
        List<Solid> held;
        if (shapes.TryGetValue(key, out held)) return held;
        try
        {
            var geometry = bodies[i].get_Geometry(new Options());
            var waiting = new Queue<GeometryObject>(geometry == null ? new List<GeometryObject>() : geometry.ToList());
            held = new List<Solid>();
            while (waiting.Count > 0)
            {
                var part = waiting.Dequeue();
                var solid = part as Solid;
                if (solid != null && solid.Faces.Size > 0) held.Add(solid);
                var inside = part as GeometryInstance;
                if (inside != null) foreach (var each in inside.GetInstanceGeometry()) waiting.Enqueue(each);
            }
            if (held.Count == 0) held = null;
        }
        catch (Exception) { held = null; }
        shapes[key] = held;
        return held;
    };

    // Its pieces on the vertical line through a point of its own model. A closed
    // solid is cut; a ceiling with no thickness is an open shell, which Revit will
    // not cut, so its faces are met one by one.
    Func<int, XYZ, IList<double[]>> piecesOf = (i, p) =>
    {
        var solids = shapeOf(i);
        if (solids == null) return null;
        var pieces = new List<double[]>();
        try
        {
            var line = Line.CreateBound(new XYZ(p.X, p.Y, boxes[i].Min.Z - 1), new XYZ(p.X, p.Y, boxes[i].Max.Z + 1));
            foreach (var solid in solids)
            {
                var cut = false;
                if (solid.Volume > 1e-9)
                {
                    try
                    {
                        var inside = solid.IntersectWithCurve(line, new SolidCurveIntersectionOptions());
                        for (var s = 0; s < inside.SegmentCount; s++)
                        {
                            var ends = new[] { inside.GetCurveSegment(s).GetEndPoint(0).Z, inside.GetCurveSegment(s).GetEndPoint(1).Z };
                            pieces.Add(new[] { ends.Min(), ends.Max() });
                        }
                        cut = true;
                    }
                    catch (Exception) { }
                }
                if (cut) continue;
                var crossed = new List<double>();
                foreach (Face face in solid.Faces)
                {
                    IntersectionResultArray hits;
                    if (face.Intersect(line, out hits) != SetComparisonResult.Overlap || hits == null) continue;
                    foreach (IntersectionResult hit in hits) if (hit.XYZPoint != null) crossed.Add(hit.XYZPoint.Z);
                }
                if (crossed.Count > 0) pieces.Add(new[] { crossed.Min(), crossed.Max() });
            }
        }
        catch (Exception) { return null; }
        // Layers that touch are one body: its underside is the lowest one's.
        var joined = new List<double[]>();
        foreach (var piece in pieces.OrderBy(each => each[0]))
        {
            if (joined.Count > 0 && piece[0] <= joined[joined.Count - 1][1] + 0.0003)
                joined[joined.Count - 1][1] = Math.Max(joined[joined.Count - 1][1], piece[1]);
            else joined.Add(new[] { piece[0], piece[1] });
        }
        return joined;
    };

    ceilingFrom = (point, down, who) =>
    {
        var mine = who == null || who.DesignOption == null ? "" : who.DesignOption.Id.ToString();
        var over = new List<int>();
        var places = new List<XYZ>();
        var lifts = new List<double>();
        var things = new List<double[]>();
        for (var i = 0; i < bodies.Count; i++)
        {
            if (options[i].Length > 0 && options[i] != mine) continue;
            var p = placed[i] == null ? point : placed[i].Inverse.OfPoint(point);
            var box = boxes[i];
            if (p.X < box.Min.X || p.X > box.Max.X || p.Y < box.Min.Y || p.Y > box.Max.Y) continue;
            var lift = point.Z - p.Z;
            over.Add(i); places.Add(p); lifts.Add(lift);
            things.Add(new[] { kinds[i], placed[i] == null ? 0 : 1, box.Min.Z + lift, box.Max.Z + lift });
        }
        var unread = new List<int>();
        var found = firstCeiling(point.Z, down, things, t =>
        {
            var pieces = piecesOf(over[t], places[t]);
            return pieces == null ? null : pieces.Select(one => new[] { one[0] + lifts[t], one[1] + lifts[t] }).ToList();
        }, unread);
        return Tuple.Create(found[0] < 0 ? null : bodies[over[(int)found[0]]], found[1],
            found[2] < 0 ? null : bodies[over[(int)found[2]]], found[3],
            unread.Count == 0 ? "" : "the shape of " + string.Join(", ", unread.Take(3).Select(t =>
                bodies[over[t]].Category.Name + " id " + bodies[over[t]].Id + (placed[over[t]] == null ? "" : " in a link")).ToArray())
                + (unread.Count > 3 ? " and " + (unread.Count - 3) + " more" : "") + " on that line could NOT be read");
    };
}
// ---- THE CEILING ON A VERTICAL LINE: end.

if (hostCeilings == 0)
{
    findings.Add("no ceilings in the HOST model. If the architecture is a LINK, the ceiling question "
        + "has checked nothing and every valve below will read as not needing a panel");
}
if (passedOver.Length > 0) findings.Add(passedOver);

// ---- RUN ALONE: begin
// VERSION 5: the level a height is measured from when the valve has none: the
// nearest at or below it. -1 when every level is above it.
Func<double, IList<double>, int> levelUnder = (z, heights) =>
{
    var best = -1;
    for (var i = 0; i < heights.Count; i++)
        if (heights[i] <= z + 0.0003 && (best < 0 || heights[i] > heights[best])) best = i;
    return best;
};
// ---- RUN ALONE: end
Func<double, Level> nearestLevel = null;
{
    var levels = new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<Level>().ToList();
    var heights = levels.Select(each => each.ProjectElevation).ToList();
    nearestLevel = z => { var at = levelUnder(z, heights); return at < 0 ? null : levels[at]; };
}

foreach (var accessory in accessories)
{
    if (accessory == null || !accessory.IsValidObject) continue;

    var box = accessory.get_BoundingBox(null);
    if (box == null)
    {
        findings.Add(string.Format("{0} (id {1}): no readable geometry - not checked",
            accessory.Name, accessory.Id));
        continue;
    }

    var centre = (box.Min + box.Max) / 2.0;
    var verdicts = new List<string>();

    // ---- ROOM: a plain box round the accessory. An indication, not a swept
    // volume of a hand and a lever - see the header.
    var ignore = new HashSet<ElementId>();
    ignore.Add(accessory.Id);
    var instance = accessory as FamilyInstance;
    if (instance != null)
    {
        try { foreach (var id in instance.GetSubComponentIds()) ignore.Add(id); }
        catch { }
        try
        {
            var manager = instance.MEPModel == null ? null : instance.MEPModel.ConnectorManager;
            if (manager != null)
            {
                foreach (Connector connector in manager.Connectors)
                {
                    foreach (Connector other in connector.AllRefs)
                    {
                        if (other.Owner != null) ignore.Add(other.Owner.Id);
                    }
                }
            }
        }
        catch { }
    }

    Solid zone = null;
    try
    {
        var low = centre - new XYZ(envelope, envelope, envelope);
        var high = centre + new XYZ(envelope, envelope, envelope);
        var loop = CurveLoop.Create(new List<Curve>
        {
            Line.CreateBound(new XYZ(low.X, low.Y, low.Z), new XYZ(high.X, low.Y, low.Z)),
            Line.CreateBound(new XYZ(high.X, low.Y, low.Z), new XYZ(high.X, high.Y, low.Z)),
            Line.CreateBound(new XYZ(high.X, high.Y, low.Z), new XYZ(low.X, high.Y, low.Z)),
            Line.CreateBound(new XYZ(low.X, high.Y, low.Z), new XYZ(low.X, low.Y, low.Z))
        });
        zone = GeometryCreationUtilities.CreateExtrusionGeometry(
            new List<CurveLoop> { loop }, XYZ.BasisZ, high.Z - low.Z);
    }
    catch { }

    if (zone == null)
    {
        verdicts.Add("ROOM: could not build the envelope");
    }
    else
    {
        var intruders = new List<string>();
        var moreIntruders = 0;
        foreach (var found in insideOf(doc, zone))
        {
            if (ignore.Contains(found.Id) || found.Category == null) continue;
            var wrap = found as InsulationLiningBase;
            if (wrap != null && ignore.Contains(wrap.HostElementId)) continue;
            if (intruders.Count < 6) intruders.Add(found.Category.Name + " " + found.Id);
            else moreIntruders++;
        }

        if (intruders.Count == 0)
        {
            verdicts.Add("ROOM: clear");
        }
        else
        {
            obstructed.Add(accessory.Id);
            verdicts.Add("ROOM: BLOCKED by " + string.Join(", ", intruders)
                + (moreIntruders > 0 ? " and " + moreIntruders + " more" : ""));
        }
    }

    // ---- CEILING: straight down, before any floor or roof. Not a fault - a panel
    // needed. VERSION 5: what hides a valve is the ceiling BELOW it.
    Tuple<Element, double, Element, double, string> below = null;
    try
    {
        below = ceilingFrom(centre, true, accessory);
        var notSure = below.Item5.Length == 0 ? "" : ". NOT SURE: " + below.Item5;
        if (below.Item1 == null)
        {
            verdicts.Add("CEILING: none below it" + notSure);
        }
        else
        {
            needAccessPanel.Add(accessory.Id);
            var type = doc.GetElement(below.Item1.GetTypeId());
            verdicts.Add(string.Format("CEILING: {0:0} mm below it, {1} id {2} - NEEDS AN ACCESS PANEL{3}",
                (centre.Z - below.Item2) * 304.8, type == null ? below.Item1.Name : type.Name, below.Item1.Id, notSure));
        }
    }
    catch (Exception ex)
    {
        verdicts.Add("CEILING: could not be asked - " + ex.Message);
    }

    // ---- THE LINKS: the same two questions. Text only - see the header.
    if (linkDocs.Count > 0)
    {
        var linkSays = new List<string>();
        if (zone != null)
        {
            var linkIntruders = new List<string>();
            for (var i = 0; i < linkDocs.Count; i++)
            {
                var seen = new HashSet<ElementId>();
                foreach (var placement in linkPlacements[i])
                {
                    try
                    {
                        var moved = SolidUtils.CreateTransformed(zone, placement.GetTotalTransform().Inverse);
                        foreach (var found in insideOf(linkDocs[i], moved))
                        {
                            if (found.Category == null || notObstructions.Contains(found.Category.Id)) continue;
                            if (!seen.Add(found.Id)) continue;
                            if (linkIntruders.Count < 6)
                                linkIntruders.Add(linkDocs[i].Title + " - " + describeLinked(linkDocs[i], found));
                        }
                    }
                    catch (Exception) { }
                }
            }
            if (linkIntruders.Count > 0)
            {
                linkBlockedCount++;
                linkSays.Add("ROOM: BLOCKED by " + string.Join("; ", linkIntruders));
            }
        }
        // The same line went through the links. As before, a line of its own only
        // when the ceiling met first is a link's.
        if (below != null && below.Item3 != null && (below.Item1 == null || below.Item4 > below.Item2))
        {
            linkPanelCount++;
            linkSays.Add(string.Format("CEILING: {0:0} mm below it, {1} - NEEDS AN ACCESS PANEL",
                (centre.Z - below.Item4) * 304.8,
                below.Item3.Document.Title + " - " + describeLinked(below.Item3.Document, below.Item3)));
        }
        if (linkSays.Count > 0)
            linkedMatches.Add(string.Format("  {0} (id {1}) - {2}", accessory.Name, accessory.Id,
                string.Join("  |  ", linkSays)));
    }

    // ---- HEIGHT above its own level. VERSION 5: with none of its own, above the
    // nearest level at or below it, and the line says so.
    var levelId = accessory.LevelId;
    var level = levelId == ElementId.InvalidElementId ? null : doc.GetElement(levelId) as Level;
    var borrowed = "";
    if (level == null)
    {
        level = nearestLevel(centre.Z);
        borrowed = " (it has no level of its own - this is the nearest level at or below it)";
    }
    if (level == null)
    {
        verdicts.Add("HEIGHT: NOT MEASURED - it has no level of its own and no level stands at or below it");
    }
    else
    {
        var above = centre.Z - level.ProjectElevation;
        if (above > maxReachHeight)
        {
            outOfReach.Add(accessory.Id);
            verdicts.Add(string.Format("HEIGHT: {0:0} mm above {1}{2} - OUT OF REACH. Needs a platform, a "
                + "chain wheel, or relocating", above * 304.8, level.Name, borrowed));
        }
        else
        {
            verdicts.Add(string.Format("HEIGHT: {0:0} mm above {1}{2} - reachable", above * 304.8, level.Name, borrowed));
        }
    }

    findings.Add(string.Format("{0} (id {1}) - {2}", accessory.Name, accessory.Id,
        string.Join("  |  ", verdicts)));
}

findings.Insert(0, string.Format("{0} accessory(ies): {1} obstructed, {2} above a ceiling and needing an "
    + "access panel, {3} out of reach. {4}",
    accessories.Count, obstructed.Count, needAccessPanel.Count, outOfReach.Count,
    linkDocs.Count > 0
        ? "LINKED models were read too - see linkedMatches"
        : "LINKED models were NOT scanned - if the architecture is a link, the ceiling and room "
            + "questions have not seen it"));

if (linkDocs.Count > 0)
    linkedMatches.Insert(0, string.Format("{0} accessory(ies) blocked by something in a link, {1} above a "
        + "linked ceiling and needing an access panel", linkBlockedCount, linkPanelCount));
linkedTotal = linkBlockedCount + linkPanelCount;

// THE ANSWER SAYS WHAT IT READ. Asked-and-found, asked-and-none-loaded and not
// asked read differently on purpose - D-59's own worked example.
if (!includeLinks)
    linkedMatches.Insert(0, "Host model only - links not read");
else if (linkBlocked.Length > 0)
    linkedMatches.Insert(0, linkBlocked);
else if (linksSearched == 0)
    linkedMatches.Insert(0, "Links asked for, NONE loaded - host only");
else
    linkedMatches.Insert(0, string.Format("{0} link(s) read: {1} linked finding(s), NOT selected",
        linksSearched, linkedTotal));

if (includeLinks && nestedLinks > 0)
    linkedMatches.Add(string.Format("{0} link placement(s) nested inside those links were NOT "
        + "read", nestedLinks));

if (linksSearched > 0)
    linkedMatches.Add("What a link holds is reported here as text only - nothing from a link "
        + "is carried to the next step, which would look it up in this model");
