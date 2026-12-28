// NOT STANDALONE. Assumes `doc`, `devices`, `tolerance` and `includeLinks` are
// in scope; leaves `findings`, `outOfPlane`, `noCeilingAbove`, `linksSearched`
// and `linkedMatches` behind.
//
// READ ONLY. Opens no transaction and needs none. Distances are internal FEET.
//
// THE FAULT THIS CATCHES IS INVISIBLE IN PLAN. A diffuser 40 mm above the
// ceiling and one exactly in it look identical from above. It shows up as a site
// query, or on a section nobody cut.
//
// VERSION 3 (2026-12-28, row 5b-2902) - THE CEILINGS THEMSELVES, AND NO VIEW. The
// ray was cast in the first 3D view of the model and met only what that view
// showed, so a diffuser exactly in a 2700 ceiling read "NO CEILING above it". A
// vertical line cuts the ceilings, floors and roofs themselves now, up and down.
//
// THE CEILING IS THE ONE WHOSE UNDERSIDE IS NEAREST ON THE LINE THROUGH THE
// INSERTION POINT, before any floor or roof. A device placed unhosted is not
// "hosted by" the ceiling in any readable way, and a room cannot tell you its
// own ceiling. A device standing over the ceiling is ABOVE it and out of plane;
// it used to read as having none. A shape that cannot be read is SAID.
//
// "NO CEILING ABOVE" IS A FINDING, NOT AN ERROR - an open soffit is fine.
// Counted separately, because a missing ceiling and a misplaced device look the
// same in every other check.
//
// THE LINE GOES THROUGH THE INSERTION POINT. For a family whose insertion point
// is off its own centre, or over a hole in the ceiling, the line can miss the
// ceiling beside it, so a large NO CEILING count in an area known to have one is
// usually that. Said in the report rather than left to read as real faults.
//
// THE CEILINGS ARE USUALLY THE ARCHITECT'S, IN A LINK, AND THEY ARE READ ONLY
// WHEN ASKED FOR - D-59. With `includeLinks` set, the same line goes through the
// ceilings, floors and roofs of each link as it is placed, and every device whose
// nearest ceiling is a LINKED one gets a line in `linkedMatches`: the gap, the
// verdict against the same tolerance, and the ceiling's type and id IN THE LINK.
// `outOfPlane` and `noCeilingAbove` are about this model's ceilings only - the
// linked verdict is TEXT, so nothing from a link reaches the next step
// (FRAGMENT-ISSUES row 75). A linked slab between a device and a ceiling of this
// model ends the search too. NESTED LINKS ARE NOT READ, AND THE ANSWER COUNTS
// THEM. Only model elements are read from a link, never its views or sheets.

// MILLIMETRES IN, FEET INSIDE (D-71). Every length a caller types is
// millimetres. The add-in converts an XYZ at the boundary and cannot convert a
// bare double - nothing in a contract says which doubles are lengths - so the
// conversion belongs here, once, before the value is used for anything.
const double MillimetresPerFoot = 304.8;
tolerance = tolerance / MillimetresPerFoot;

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

var linkBlocked = "";
var linkAt = 0;
var linkOff = 0;
var linkNone = 0;

var findings = new List<string>();
var outOfPlane = new List<ElementId>();
var noCeilingAbove = new List<ElementId>();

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
    findings.Add("no ceilings in the HOST model. If the architecture is a LINK, every device below "
        + "will read as having no ceiling above it and none of that is a real finding");
}
if (passedOver.Length > 0) findings.Add(passedOver);

// ---- RUN ALONE: begin
// VERSION 3: of the ceiling met going up and the one met going down - {there is
// one: 1 or 0, its underside} each - the one whose underside is nearer. Answers
// {there is one, how far the device stands ABOVE that underside: minus is below}.
Func<double, double[], double[], double[]> nearerCeiling = (z, up, down) =>
{
    if (up[0] < 0.5 && down[0] < 0.5) return new[] { 0.0, 0.0 };
    if (down[0] < 0.5) return new[] { 1, z - up[1] };
    if (up[0] < 0.5) return new[] { 1, z - down[1] };
    return new[] { 1, Math.Abs(z - up[1]) <= Math.Abs(z - down[1]) ? z - up[1] : z - down[1] };
};
// ---- RUN ALONE: end

foreach (var device in devices)
{
    if (device == null || !device.IsValidObject) continue;

    XYZ point = null;
    var location = device.Location as LocationPoint;
    if (location != null) point = location.Point;
    if (point == null)
    {
        var box = device.get_BoundingBox(null);
        if (box != null) point = (box.Min + box.Max) / 2.0;
    }
    if (point == null)
    {
        findings.Add(string.Format("{0} (id {1}): no readable position - not checked",
            device.Name, device.Id));
        continue;
    }

    Tuple<Element, double, Element, double, string> over = null, beneath = null;
    try { over = ceilingFrom(point, false, device); beneath = ceilingFrom(point, true, device); }
    catch (Exception ex)
    {
        findings.Add(string.Format("{0} (id {1}): NOT CHECKED - the ceilings could not be read: {2}",
            device.Name, device.Id, ex.Message));
        continue;
    }
    var here = nearerCeiling(point.Z, new[] { over.Item1 == null ? 0 : 1, over.Item2 },
        new[] { beneath.Item1 == null ? 0 : 1, beneath.Item2 });
    var linkedOne = nearerCeiling(point.Z, new[] { over.Item3 == null ? 0 : 1, over.Item4 },
        new[] { beneath.Item3 == null ? 0 : 1, beneath.Item4 });
    var unsure = string.Join(", and ", new[] { over.Item5, beneath.Item5 }.Where(said => said.Length > 0).Distinct().ToArray());
    var notSure = unsure.Length == 0 ? "" : ". NOT SURE: " + unsure;

    // The linked ceiling, if the nearest one is in a link. Text only.
    if (linkDocs.Count > 0 && here[0] < 0.5 && linkedOne[0] < 0.5) linkNone++;
    if (linkedOne[0] > 0.5 && (here[0] < 0.5 || Math.Abs(linkedOne[1]) < Math.Abs(here[1])))
    {
        var ceiling = over.Item3 != null && (beneath.Item3 == null
            || Math.Abs(point.Z - over.Item4) <= Math.Abs(point.Z - beneath.Item4)) ? over.Item3 : beneath.Item3;
        var atCeiling = Math.Abs(linkedOne[1]) <= tolerance;
        if (atCeiling) linkAt++; else linkOff++;
        linkedMatches.Add(string.Format("  {0} (id {1}): {2:0.#} mm {3} {4} - {5}",
            device.Name, device.Id, Math.Abs(linkedOne[1]) * 304.8, linkedOne[1] > 0 ? "above" : "below",
            ceiling.Document.Title + " - " + describeLinked(ceiling.Document, ceiling),
            atCeiling ? "AT the ceiling" : string.Format("past the {0:0.#} mm allowed", tolerance * 304.8)));
    }

    if (here[0] < 0.5)
    {
        noCeilingAbove.Add(device.Id);
        findings.Add(string.Format("{0} (id {1}): NO CEILING above it, nor under it. Fine in an open soffit; "
            + "otherwise the device is in the wrong place or the ceiling is missing{2}",
            device.Name, device.Id, notSure));
        continue;
    }

    var gap = Math.Abs(here[1]);
    var side = here[1] > 0 ? "above" : "below";
    if (gap <= tolerance)
    {
        findings.Add(string.Format("{0} (id {1}): AT the ceiling, {2:0.#} mm {3} it{4}",
            device.Name, device.Id, gap * 304.8, side, notSure));
    }
    else
    {
        outOfPlane.Add(device.Id);
        findings.Add(string.Format("{0} (id {1}): {2:0.#} mm {3} the ceiling - past the {4:0.#} mm "
            + "allowed. Invisible in plan; it shows up on site{5}",
            device.Name, device.Id, gap * 304.8, side.ToUpperInvariant(), tolerance * 304.8, notSure));
    }
}

findings.Insert(0, string.Format("{0} device(s) checked against {1} host-model ceiling(s): {2} out "
    + "of plane, {3} with no ceiling above. A large NO CEILING count where you know there is one "
    + "usually means the family's insertion point sits off its own centre, or over a hole in the ceiling, "
    + "and the line missed - check one in a section before believing it",
    devices.Count, hostCeilings, outOfPlane.Count, noCeilingAbove.Count));

if (linkDocs.Count > 0)
    linkedMatches.Insert(0, string.Format("{0} device(s) AT a linked ceiling, {1} past the allowance below "
        + "or above one, {2} with no ceiling in this model or any link read", linkAt, linkOff, linkNone));
linkedTotal = linkAt + linkOff;

// THE ANSWER SAYS WHAT IT READ. Asked-and-found, asked-and-none-loaded and not
// asked read differently on purpose - D-59's own worked example.
if (!includeLinks)
    linkedMatches.Insert(0, "Host model only - links not read");
else if (linkBlocked.Length > 0)
    linkedMatches.Insert(0, linkBlocked);
else if (linksSearched == 0)
    linkedMatches.Insert(0, "Links asked for, NONE loaded - host only");
else
    linkedMatches.Insert(0, string.Format("{0} link(s) read: {1} device(s) nearest to a linked ceiling, NOT selected",
        linksSearched, linkedTotal));

if (includeLinks && nestedLinks > 0)
    linkedMatches.Add(string.Format("{0} link placement(s) nested inside those links were NOT "
        + "read", nestedLinks));

if (linksSearched > 0)
    linkedMatches.Add("What a link holds is reported here as text only - nothing from a link "
        + "is carried to the next step, which would look it up in this model");
