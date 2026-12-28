// NOT STANDALONE. Assumes `doc`, `openings` and `includeLinks` are in scope;
// leaves `findings`, `stale`, `combined`, `unhosted`, `notFitting`, `fitNotRead`,
// `linksSearched` and `linkedMatches` behind.
//
// VERSION 4 (2026-12-28, row 5b-2971): OK MEANS THE RUN FITS. Version 3 said "OK -
// Ducts N through it" for a 450 x 300 hole and a duct that needs 1589 x 200 there,
// because it crosses on a slant: anything whose box met the hole's box was OK. Each
// run is now measured against the hole's own outline and place, as
// PROPOSE_MEP_OPENINGS measures it and with no allowance: fits, with the smallest
// gap left; TOO SMALL; TOUCHES THE EDGE; or beside the hole. A hole or a wall that
// does not read is said, never OK. `stale`, `combined` and `unhosted` mean what
// they meant, and flex duct and flex pipe are now among the services.
//
// READ ONLY. Opens no transaction and changes nothing, here or in any link.
//
// THE TWO KINDS OF "OPENING" ARE NOT THE SAME KIND OF ELEMENT, and this is the
// trap the fragment is built around:
//   * a cut void is a Revit `Opening`. It has NO SOLID - only a boundary and a
//     host. Asking it for geometry returns nothing usable.
//   * a placed sleeve is a FamilyInstance, which does have solids.
// The obvious way to gather openings returns mostly the FIRST kind, so an audit
// written for the second reports "no geometry" for every one: no crash, no
// error, and an audit that audited nothing. Both are handled, and each row says
// which route was used.
//
// THE EXTENT IS CROSS-CHECKED. An Opening's boundary and its bounding box must
// agree; where they do not, the row reads SUSPECT rather than being audited on
// geometry that may be in the wrong place. The boundary's coordinate space is
// not stated in the documentation, so it is verified rather than assumed.
//
// STRUCTURE IN A LINK IS SCANNED ONLY WHEN ASKED FOR - D-59. On a normal
// coordination job the walls and slabs are a link, so a clean UNHOSTED count
// with `includeLinks` absent has checked nothing. With it set, each opening's
// centre is looked for inside the linked walls, floors, roofs, ceilings and
// structural members, and what it sits in is reported as TEXT in
// `linkedMatches` - the element's type and its Fire Rating, which is the
// question a penetration through a linked wall actually asks. `stale`,
// `combined` and `unhosted` stay this model's own: they feed the next step, and
// the chain revives ids against the HOST document, so a linked id carried there
// binds an unrelated element silently (FRAGMENT-ISSUES row 75).
//
// "SITS INSIDE" IS A BOX TEST, IN THE LINK'S OWN SPACE. The opening's centre is
// taken into each placement's coordinates and tested against the linked
// element's bounding box. A wall running on the diagonal has a loose box, so a
// hole near a corner can name the neighbouring wall too - every candidate is
// listed rather than one picked. Each PLACEMENT of a link is tested, because a
// file placed twice is two sets of walls in this model.
//
// EVERY SERVICE THROUGH AN OPENING IS COUNTED (version 3, row 5b-2342). Version 2
// stopped at the seventh, so an opening with twelve through it read "7 services
// share it". Six are named, all are counted, and the rest are given as a number.
//
// NESTED LINKS ARE NOT READ, AND THE ANSWER COUNTS THEM - see
// FILTER_ELEMENTS_BY_CATEGORY, which carries the same rule. Only model elements
// are read from a link, never its views or sheets.

var findings = new List<string>();
var stale = new List<ElementId>();
var combined = new List<ElementId>();
var unhosted = new List<ElementId>();

// Version 4: openings a run does not fit through as it lies now, and openings whose
// size, place or wall could not be read - never counted as fitting.
var notFitting = new List<ElementId>();
var fitNotRead = new List<ElementId>();

// Version 4: flex duct and flex pipe too. A hole with only a flex run through it
// read STALE.
var SERVICE_CATEGORIES = new[] { BuiltInCategory.OST_PipeCurves, BuiltInCategory.OST_DuctCurves,
                                 BuiltInCategory.OST_CableTray, BuiltInCategory.OST_Conduit,
                                 BuiltInCategory.OST_FlexDuctCurves, BuiltInCategory.OST_FlexPipeCurves };

// ---- THE HOLE A RUN NEEDS: begin. THE SAME TEXT in PROPOSE_MEP_OPENINGS and
// AUDIT_MEP_OPENINGS, held so and run by tests/test_openings_on_a_slant.py. It
// names no Revit type: a point or a direction is three numbers.
//
// The hole is the shadow the run's own section throws on the host's face, along
// the run, from the face it goes in by to the one it comes out of. A duct 350
// wide at 19.8 degrees to a 200 wall needs 350/sin(19.8) + 200/tan(19.8) = 1589
// along the wall, not 350.
Func<double[], double[], double> dot3 = (p, q) => p[0] * q[0] + p[1] * q[1] + p[2] * q[2];
Func<double[], double, double[], double, double[]> mix3 = (p, byP, q, byQ) =>
    new[] { p[0] * byP + q[0] * byQ, p[1] * byP + q[1] * byQ, p[2] * byP + q[2] * byQ };
Func<double[], double[], double[]> cross3 = (p, q) =>
    new[] { p[1] * q[2] - p[2] * q[1], p[2] * q[0] - p[0] * q[2], p[0] * q[1] - p[1] * q[0] };
Func<double[], double[]> unit3 = p =>
{
    var length = Math.Sqrt(dot3(p, p));
    return length < 1e-9 ? null : new[] { p[0] / length, p[1] / length, p[2] / length };
};
// A line carried along the run `d` onto the face whose normal is `n`.
Func<double[], double[], double[], double[]> shadowOf = (x, d, n) => mix3(x, 1.0, d, -dot3(x, n) / dot3(d, n));
// The section's own two lines, its width and its height, square to the run. With
// no width line known: level, as Revit draws a duct nobody has turned.
Func<double[], double[], double[][]> sectionLines = (d, widthLine) =>
{
    var across = widthLine == null ? null : unit3(mix3(widthLine, 1.0, d, -dot3(widthLine, d)));
    if (across == null) across = unit3(cross3(new[] { 0.0, 0.0, 1.0 }, d));
    if (across == null) across = new[] { 1.0, 0.0, 0.0 };
    return new[] { across, cross3(d, across) };
};
// The hole's own two sides on the face. In a wall: level along it, and up it. In
// a slab or a roof: along `lead`, and square to that.
Func<double[], double[], double[], double[][]> holeLines = (n, up, lead) =>
{
    var first = Math.Abs(dot3(n, up)) < 0.70711 ? unit3(cross3(up, n)) : unit3(mix3(lead, 1.0, n, -dot3(lead, n)));
    if (first == null) first = unit3(mix3(new[] { 1.0, 0.0, 0.0 }, 1.0, n, -n[0]));
    return new[] { first, cross3(n, first) };
};
// How far the shadow lies along `m`, a line on the face: the lowest and the
// highest, over every place of the run given. A round run throws an ellipse.
Func<double[], double[], IList<double[]>, IList<double[]>, double[], double, double, bool, double[]> shadowSpan =
    (m, n, places, ways, widthLine, wide, high, isRound) =>
{
    var span = new[] { double.MaxValue, double.MinValue };
    for (var at = 0; at < places.Count; at++)
    {
        var d = ways[at];
        var pull = mix3(m, 1.0, n, -dot3(d, m) / dot3(d, n));
        var lines = sectionLines(d, widthLine);
        var reach = isRound ? wide / 2.0 * Math.Sqrt(dot3(pull, pull))
            : wide / 2.0 * Math.Abs(dot3(lines[0], pull)) + high / 2.0 * Math.Abs(dot3(lines[1], pull));
        var middle = dot3(places[at], m);
        span[0] = Math.Min(span[0], middle - reach);
        span[1] = Math.Max(span[1], middle + reach);
    }
    return span;
};
// ---- THE HOLE A RUN NEEDS: end

// ---- DOES IT FIT: begin. No Revit type here either; the same test runs it.
// The shadow's outline on the face, as points along the hole's two sides.
Func<double[][], double[], IList<double[]>, IList<double[]>, double[], double, double, bool, List<double[]>> shadowOutline =
    (sides, n, places, ways, widthLine, wide, high, isRound) =>
{
    var outline = new List<double[]>();
    for (var step = 0; step < 360; step++)
    {
        var turn = step * Math.PI / 180.0;
        var m = mix3(sides[0], Math.Cos(turn), sides[1], Math.Sin(turn));
        double[] best = null;
        for (var at = 0; at < places.Count; at++)
        {
            var d = ways[at];
            var pull = mix3(m, 1.0, n, -dot3(d, m) / dot3(d, n));
            var lines = sectionLines(d, widthLine);
            var rim = isRound ? mix3(unit3(pull), wide / 2.0, m, 0.0)
                : mix3(lines[0], dot3(lines[0], pull) < 0 ? -wide / 2.0 : wide / 2.0,
                       lines[1], dot3(lines[1], pull) < 0 ? -high / 2.0 : high / 2.0);
            var on = mix3(places[at], 1.0, shadowOf(rim, d, n), 1.0);
            if (best == null || dot3(on, m) > dot3(best, m)) best = on;
        }
        var point = new[] { dot3(best, sides[0]), dot3(best, sides[1]) };
        if (outline.Count == 0 || Math.Abs(outline[outline.Count - 1][0] - point[0])
            + Math.Abs(outline[outline.Count - 1][1] - point[1]) > 1e-7) outline.Add(point);
    }
    return outline;
};
Func<double[], IList<double[]>, bool> insideRing = (p, ring) =>
{
    var inside = false;
    for (int i = 0, j = ring.Count - 1; i < ring.Count; j = i++)
        if ((ring[i][1] > p[1]) != (ring[j][1] > p[1])
            && p[0] < (ring[j][0] - ring[i][0]) * (p[1] - ring[i][1]) / (ring[j][1] - ring[i][1]) + ring[i][0])
            inside = !inside;
    return inside;
};
Func<double[], IList<double[]>, double> awayFromRing = (p, ring) =>
{
    var least = double.MaxValue;
    for (int i = 0, j = ring.Count - 1; i < ring.Count; j = i++)
    {
        double x = ring[j][0], y = ring[j][1], dx = ring[i][0] - x, dy = ring[i][1] - y;
        var square = dx * dx + dy * dy;
        var along = square < 1e-18 ? 0.0 : Math.Max(0.0, Math.Min(1.0, ((p[0] - x) * dx + (p[1] - y) * dy) / square));
        x += along * dx - p[0];
        y += along * dy - p[1];
        least = Math.Min(least, Math.Sqrt(x * x + y * y));
    }
    return least;
};
// How far the shadow goes out past the hole, the least gap between the two
// outlines, and 1 when they share any ground at all. The hole's own edge is
// walked too: an inside corner of an L can stand in the run.
Func<IList<double[]>, IList<double[]>, double[]> outAndGap = (hole, shadow) =>
{
    var past = 0.0;
    var gap = double.MaxValue;
    var meet = 0.0;
    foreach (var p in shadow)
    {
        var away = awayFromRing(p, hole);
        gap = Math.Min(gap, away);
        if (insideRing(p, hole)) meet = 1.0; else past = Math.Max(past, away);
    }
    var round = 0.0;
    for (int i = 0, j = hole.Count - 1; i < hole.Count; j = i++)
        round += Math.Sqrt(Math.Pow(hole[i][0] - hole[j][0], 2) + Math.Pow(hole[i][1] - hole[j][1], 2));
    for (int i = 0, j = hole.Count - 1; i < hole.Count; j = i++)
    {
        double dx = hole[i][0] - hole[j][0], dy = hole[i][1] - hole[j][1];
        var pieces = Math.Max(1, (int)Math.Ceiling(100.0 * Math.Sqrt(dx * dx + dy * dy) / Math.Max(round, 1e-9)));
        for (var k = 0; k < pieces; k++)
        {
            var q = new[] { hole[j][0] + dx * k / pieces, hole[j][1] + dy * k / pieces };
            var away = awayFromRing(q, shadow);
            gap = Math.Min(gap, away);
            if (insideRing(q, shadow)) { meet = 1.0; past = Math.Max(past, away); }
        }
    }
    return new[] { past, gap, meet };
};
Func<IList<double[]>, double[]> ringExtent = ring => new[] { ring.Min(p => p[0]), ring.Max(p => p[0]),
    ring.Min(p => p[1]), ring.Max(p => p[1]) };
// "fits", "small" (it would not go through wherever the hole's middle were put) or
// "off" (big enough, and not where the run is), "beside" when they do not meet at
// all; then the gap left or how far out it goes, and the side it goes out by.
Func<IList<double[]>, IList<double[]>, double, Tuple<string, double, string>> verdictOf = (hole, shadow, slack) =>
{
    var found = outAndGap(hole, shadow);
    if (found[0] <= slack) return Tuple.Create("fits", found[1], "");
    if (found[2] < 0.5) return Tuple.Create("beside", found[1], "");
    var h = ringExtent(hole);
    var s = ringExtent(shadow);
    var small = s[1] - s[0] > h[1] - h[0] + slack || s[3] - s[2] > h[3] - h[2] + slack;
    var turns = new HashSet<int>();
    for (var i = 0; i < hole.Count; i++)
    {
        double[] a = hole[i], b = hole[(i + 1) % hole.Count], c = hole[(i + 2) % hole.Count];
        var bend = (b[0] - a[0]) * (c[1] - b[1]) - (b[1] - a[1]) * (c[0] - b[0]);
        if (Math.Abs(bend) > 1e-9) turns.Add(Math.Sign(bend));
    }
    if (!small && turns.Count == 1)
    {
        double byA = (h[0] + h[1] - s[0] - s[1]) / 2.0, byB = (h[2] + h[3] - s[2] - s[3]) / 2.0;
        small = outAndGap(hole, shadow.Select(p => new[] { p[0] + byA, p[1] + byB }).ToList())[0] > slack;
    }
    var past = new[] { h[0] - s[0], s[1] - h[1], h[2] - s[2], s[3] - h[3] };
    var most = past.Max();
    return Tuple.Create(small ? "small" : "off", found[0],
        most <= slack ? "edge" : past[3] == most ? "top" : past[2] == most ? "bottom" : "side");
};
// ---- DOES IT FIT: end

// ---- D-59: which links, only when asked for --------------------------------

var linksSearched = 0;
var linkedMatches = new List<string>();
var linkedTotal = 0;
var nestedLinks = 0;
var unhostedInLink = 0;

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

// What an opening can be cut through. Model elements only - never a view.
var LINKED_HOST_CATEGORIES = new List<BuiltInCategory> { BuiltInCategory.OST_Walls,
    BuiltInCategory.OST_Floors, BuiltInCategory.OST_Roofs, BuiltInCategory.OST_Ceilings,
    BuiltInCategory.OST_StructuralFraming, BuiltInCategory.OST_StructuralColumns };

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

// Every linked host element whose box holds this point, as text: the link, the
// category, 'Family: Type', its id IN THE LINK, and its Fire Rating.
Func<XYZ, List<string>> linkedHostsAt = point =>
{
    var hits = new List<string>();
    for (var i = 0; i < linkDocs.Count; i++)
    {
        var seen = new HashSet<ElementId>();
        foreach (var placement in linkPlacements[i])
        {
            try
            {
                var local = placement.GetTotalTransform().Inverse.OfPoint(point);
                foreach (var element in new FilteredElementCollector(linkDocs[i])
                             .WhereElementIsNotElementType()
                             .WherePasses(new ElementMulticategoryFilter(LINKED_HOST_CATEGORIES))
                             .WherePasses(new BoundingBoxContainsPointFilter(local)))
                {
                    if (element == null || !seen.Add(element.Id)) continue;
                    var typeName = "";
                    try
                    {
                        var type = linkDocs[i].GetElement(element.GetTypeId()) as ElementType;
                        if (type != null)
                            typeName = string.IsNullOrEmpty(type.FamilyName)
                                ? type.Name : type.FamilyName + ": " + type.Name;
                    }
                    catch (Exception) { }
                    hits.Add(string.Format("{0} - {1} '{2}' (id {3} in the link), Fire Rating {4}",
                        linkDocs[i].Title,
                        element.Category == null ? "element" : element.Category.Name,
                        typeName, element.Id, fireRatingOf(element)));
                }
            }
            catch (Exception) { }
        }
    }
    return hits;
};

var services = new List<KeyValuePair<Element, BoundingBoxXYZ>>();
foreach (var category in SERVICE_CATEGORIES)
{
    foreach (var element in new FilteredElementCollector(doc)
        .OfCategory(category).WhereElementIsNotElementType())
    {
        var box = element.get_BoundingBox(null);
        if (box != null) services.Add(new KeyValuePair<Element, BoundingBoxXYZ>(element, box));
    }
}

// ---- VERSION 4: WHAT A RUN NEEDS, AND WHAT THE HOLE IS ----------------------
const double mmPerFoot = 304.8;
const double fitSlack = 0.5 / mmPerFoot;   // half a millimetre is not a fault
Func<XYZ, double[]> numbersOf = p => new[] { p.X, p.Y, p.Z };
Func<double, string> needMm = feet => Math.Ceiling(Math.Round(feet * mmPerFoot, 3)).ToString();
Func<double, string> isMm = feet => Math.Round(feet * mmPerFoot).ToString();

// A run's size as PROPOSE_MEP_OPENINGS starts it: the outside diameter of a pipe
// or a conduit by its built-in parameter, a round duct's Diameter, else Width and
// Height; with twice its thickest insulation. {wide, high, round 1, insulation},
// or null when no size reads.
Func<MEPCurve, double[]> runSizeOf = c =>
{
    var wide = 0.0;
    var high = 0.0;
    var isRound = false;
    try { wide = c.Diameter; isRound = wide > 0; } catch { }
    if (isRound)
        foreach (var outer in new[] { BuiltInParameter.RBS_PIPE_OUTER_DIAMETER,
                                      BuiltInParameter.RBS_CONDUIT_OUTER_DIAM_PARAM })
        {
            var od = c.get_Parameter(outer);
            if (od != null && od.HasValue && od.StorageType == StorageType.Double && od.AsDouble() > 0)
            {
                wide = od.AsDouble();
                break;
            }
        }
    else
    {
        try { wide = c.Width; } catch { }
        try { high = c.Height; } catch { }
    }
    if (isRound) high = wide;
    if (wide <= 0 || high <= 0) return null;
    var wrap = 0.0;
    try
    {
        foreach (var id in InsulationLiningBase.GetInsulationIds(doc, c.Id))
        {
            var jacket = doc.GetElement(id) as InsulationLiningBase;
            if (jacket != null && jacket.Thickness > wrap) wrap = jacket.Thickness;
        }
    }
    catch { }   // a run that cannot carry insulation throws, and that is "none"
    return new[] { wide + 2.0 * wrap, high + 2.0 * wrap, isRound ? 1.0 : 0.0, wrap };
};

// Of these faces of a host, the one with an edge nearest this point - the hole's
// own edges are edges of the face it is cut in. Null when that one is not flat.
Func<Element, IList<Reference>, XYZ, PlanarFace> nearestFace = (host, references, to) =>
{
    Face best = null;
    var least = double.MaxValue;
    foreach (var reference in references)
    {
        var face = host.GetGeometryObjectFromReference(reference) as Face;
        if (face == null) continue;
        foreach (EdgeArray loop in face.EdgeLoops)
            foreach (Edge edge in loop)
                foreach (var point in edge.Tessellate())
                    if (point.DistanceTo(to) < least) { least = point.DistanceTo(to); best = face; }
    }
    return best as PlanarFace;
};

// A size by the names sleeve and void families use, on the instance and then its
// type: -1 when there is none, and why when two parameters share the name (never
// read then, D-54 s3).
Func<Element, string[], KeyValuePair<double, string>> sizeNamed = (element, names) =>
{
    foreach (var source in new[] { element, doc.GetElement(element.GetTypeId()) })
    {
        if (source == null) continue;
        foreach (var name in names)
        {
            var sharing = 0;
            try { sharing = source.GetParameters(name).Count; } catch (Exception) { }
            if (sharing > 1)
                return new KeyValuePair<double, string>(-1.0, sharing + " parameters share the name '" + name + "' its size is kept under - NOT READ");
            Parameter parameter = null;
            try { parameter = source.LookupParameter(name); } catch (Exception) { }
            if (parameter != null && parameter.HasValue && parameter.StorageType == StorageType.Double
                && parameter.AsDouble() > 0) return new KeyValuePair<double, string>(parameter.AsDouble(), null);
        }
    }
    return new KeyValuePair<double, string>(-1.0, null);
};

foreach (var opening in openings)
{
    if (opening == null || !opening.IsValidObject) continue;

    var asOpening = opening as Opening;
    var route = asOpening != null ? "cut void" : "placed family";

    var box = opening.get_BoundingBox(null);
    if (box == null)
    {
        findings.Add(string.Format("opening {0} ({1}): no readable extent - not audited",
            opening.Id, route));
        continue;
    }

    // A cut void's boundary is cross-checked against its box. See the header.
    var suspect = false;
    if (asOpening != null)
    {
        try
        {
            var rect = asOpening.BoundaryRect;
            if (rect != null && rect.Count >= 2)
            {
                var low = rect[0];
                var high = rect[1];
                var boundaryWidth = Math.Abs(high.X - low.X);
                var boxWidth = box.Max.X - box.Min.X;
                // An order-of-magnitude disagreement means the boundary is not
                // in the space this assumed.
                if (boundaryWidth > 0 && boxWidth > 0
                    && (boundaryWidth > boxWidth * 10 || boxWidth > boundaryWidth * 10))
                {
                    suspect = true;
                }
            }
        }
        catch { }
    }

    // Hosting. Answered against the HOST model only.
    var hosted = true;
    if (asOpening != null)
    {
        try { hosted = asOpening.Host != null; }
        catch { hosted = false; }
    }
    else
    {
        var instance = opening as FamilyInstance;
        if (instance != null)
        {
            try { hosted = instance.Host != null; }
            catch { hosted = false; }
        }
    }

    if (!hosted)
    {
        unhosted.Add(opening.Id);
    }

    // What it sits in, in the links. Text only - see the header.
    if (linkDocs.Count > 0)
    {
        var centre = (box.Min + box.Max) / 2.0;
        var inLinks = linkedHostsAt(centre);
        if (inLinks.Count > 0)
        {
            linkedTotal++;
            if (!hosted) unhostedInLink++;
            linkedMatches.Add(string.Format("opening {0}: inside {1}", opening.Id,
                string.Join("; ", inLinks)));
        }
        else
        {
            linkedMatches.Add(string.Format("opening {0}: inside nothing in any link{1}", opening.Id,
                hosted ? "" : " - and hosted by nothing here either"));
        }
    }

    // What passes through it.
    var through = new List<string>();   // the first six, by name
    var throughCount = 0;               // every one of them
    var throughRuns = new List<Element>();
    foreach (var pair in services)
    {
        var serviceBox = pair.Value;
        if (serviceBox.Max.X < box.Min.X || serviceBox.Min.X > box.Max.X) continue;
        if (serviceBox.Max.Y < box.Min.Y || serviceBox.Min.Y > box.Max.Y) continue;
        if (serviceBox.Max.Z < box.Min.Z || serviceBox.Min.Z > box.Max.Z) continue;
        throughCount++;
        throughRuns.Add(pair.Key);
        if (through.Count < 6)
        {
            through.Add(string.Format("{0} {1}",
                pair.Key.Category == null ? "service" : pair.Key.Category.Name, pair.Key.Id));
        }
    }

    // ---- VERSION 4: THE HOLE ITSELF - its two faces, its two sides, its outline -
    double[] face1 = null, face2 = null, normal1 = null, normal2 = null;
    double[][] sides = null;
    var rings = new List<List<double[]>>();   // points along `sides`, on the first face
    var holeWords = "";
    var hostWord = "host";
    var placeRead = true;
    var uprightOnly = false;
    var slopes = false;
    Func<string> readHole = () =>
    {
        var placed = opening as FamilyInstance;
        var middle = (box.Min + box.Max) / 2.0;
        var up = new[] { 0.0, 0.0, 1.0 };
        var isShaft = opening.Category != null
            && opening.Category.Id == new ElementId(BuiltInCategory.OST_ShaftOpening);
        if (isShaft)
        {
            hostWord = "shaft";
            normal1 = normal2 = up;
            face1 = numbersOf(box.Min);
            face2 = numbersOf(box.Max);
        }
        else
        {
            var host = asOpening != null ? asOpening.Host : placed != null ? placed.Host : null;
            var wall = host as Wall;
            if (host == null || !(host is Wall || host is Floor || host is RoofBase || host is Ceiling))
                return "the wall or slab it is in was not read" + (host == null ? "" : " - its host is "
                    + (host.Category == null ? "something else" : host.Category.Name));
            hostWord = wall != null ? "wall" : host is Floor ? "slab" : host is RoofBase ? "roof" : "ceiling";
            var compound = (HostObject)host;
            var near = nearestFace(host, wall != null ? HostObjectUtils.GetSideFaces(compound, ShellLayerType.Exterior)
                : HostObjectUtils.GetTopFaces(compound), middle);
            var far = nearestFace(host, wall != null ? HostObjectUtils.GetSideFaces(compound, ShellLayerType.Interior)
                : HostObjectUtils.GetBottomFaces(compound), middle);
            if (near == null || far == null) return "the " + hostWord + " is curved there, or its faces could not be read";
            normal1 = numbersOf(near.FaceNormal);
            normal2 = numbersOf(far.FaceNormal);
            face1 = numbersOf(near.Origin);
            face2 = numbersOf(far.Origin);
            if (Math.Abs(dot3(normal1, normal2)) < 0.98) return "the two faces of the " + hostWord + " are not opposite each other";
            if (wall != null && Math.Abs(normal1[2]) > 0.0002) return "the wall leans";
            slopes = wall == null && Math.Abs(normal1[2]) < 0.9998;
        }
        // Both normals point from the first face to the second.
        if (dot3(mix3(face2, 1.0, face1, -1.0), normal1) < 0) normal1 = mix3(normal1, -1.0, normal1, 0.0);
        if (dot3(normal1, normal2) < 0) normal2 = mix3(normal2, -1.0, normal2, 0.0);

        if (asOpening != null && asOpening.IsRectBoundary)
        {
            var corners = asOpening.BoundaryRect;
            if (corners == null || corners.Count < 2) return "its boundary could not be read";
            sides = holeLines(normal1, up, new[] { 1.0, 0.0, 0.0 });
            double[] p = numbersOf(corners[0]), q = numbersOf(corners[1]);
            double a0 = dot3(p, sides[0]), a1 = dot3(q, sides[0]), b0 = dot3(p, sides[1]), b1 = dot3(q, sides[1]);
            rings.Add(new List<double[]> { new[] { a0, b0 }, new[] { a1, b0 }, new[] { a1, b1 }, new[] { a0, b1 } });
            holeWords = isMm(Math.Abs(a1 - a0)) + " x " + isMm(Math.Abs(b1 - b0)) + " mm";
        }
        else if (asOpening != null)
        {
            if (asOpening.BoundaryCurves == null) return "its boundary could not be read";
            var loops = new List<List<XYZ>>();
            var closed = true;
            XYZ last = null;
            Line longest = null;
            foreach (Curve curve in asOpening.BoundaryCurves)
            {
                var points = curve is Line ? new List<XYZ> { curve.GetEndPoint(0), curve.GetEndPoint(1) }
                    : !curve.IsBound ? curve.Tessellate().ToList()
                    : Enumerable.Range(0, 91).Select(k => curve.Evaluate(k / 90.0, true)).ToList();
                if (curve is Line && (longest == null || curve.Length > longest.Length)) longest = (Line)curve;
                if (last != null && points[0].DistanceTo(last) > 0.003 && points[points.Count - 1].DistanceTo(last) <= 0.003)
                    points.Reverse();
                if (last == null || points[0].DistanceTo(last) > 0.003)
                {
                    if (last != null) closed = false;
                    loops.Add(new List<XYZ>());
                }
                loops[loops.Count - 1].AddRange(points.Take(points.Count - 1));
                last = points[points.Count - 1];
                if (last.DistanceTo(loops[loops.Count - 1][0]) <= 0.003) last = null;
            }
            if (!closed || last != null || loops.Count == 0) return "its sketch does not read as closed loops";
            sides = holeLines(normal1, up, longest == null ? new[] { 1.0, 0.0, 0.0 }
                : numbersOf(longest.GetEndPoint(1) - longest.GetEndPoint(0)));
            // In a slope the sketch may lie on a level plane: then the hole is cut upright.
            uprightOnly = slopes && loops.Any(l => l.Any(p =>
                Math.Abs(dot3(mix3(numbersOf(p), 1.0, face1, -1.0), normal1)) > 0.003));
            foreach (var loop in loops)
                rings.Add(loop.Select(p =>
                {
                    var on = numbersOf(p);
                    if (uprightOnly) on = mix3(on, 1.0, up, -dot3(mix3(on, 1.0, face1, -1.0), normal1) / normal1[2]);
                    return new[] { dot3(on, sides[0]), dot3(on, sides[1]) };
                }).ToList());
            holeWords = string.Join(" and ", rings.Select(ring =>
            {
                var e = ringExtent(ring);
                var centre = new[] { (e[0] + e[1]) / 2.0, (e[2] + e[3]) / 2.0 };
                var radii = ring.Select(p => Math.Sqrt(Math.Pow(p[0] - centre[0], 2) + Math.Pow(p[1] - centre[1], 2))).ToList();
                return ring.Count > 40 && radii.Max() - radii.Min() < 0.001
                    ? isMm(e[1] - e[0]) + " mm round" : isMm(e[1] - e[0]) + " x " + isMm(e[3] - e[2]) + " mm";
            }).ToArray());
        }
        else if (placed != null)
        {
            var boreNamed = sizeNamed(placed, new[] { "Diameter", "Sleeve Diameter", "Nominal Diameter", "Opening Diameter" });
            var bore = boreNamed.Key;
            var wideNamed = bore > 0 ? boreNamed : sizeNamed(placed, new[] { "Width", "Sleeve Width", "Opening Width" });
            var highNamed = bore > 0 ? boreNamed : sizeNamed(placed, new[] { "Height", "Sleeve Height", "Opening Height" });
            var shared = boreNamed.Value ?? wideNamed.Value ?? highNamed.Value;
            if (shared != null) return shared;
            double wide = wideNamed.Key, high = highNamed.Key;
            if (wide <= 0 || high <= 0) return "its family keeps no Diameter, and no Width with a Height";
            var level = holeLines(normal1, up, new[] { 1.0, 0.0, 0.0 });
            if (bore > 0) sides = level;
            else
            {
                var hand = unit3(mix3(numbersOf(placed.HandOrientation), 1.0, normal1,
                    -dot3(numbersOf(placed.HandOrientation), normal1)));
                if (hand == null || (hostWord == "wall" && Math.Abs(dot3(hand, level[0])) < 0.9998))
                    return "it is turned in the " + hostWord;
                sides = holeLines(normal1, up, hand);
            }
            // Its place is the middle of its box, and only when the box is the hole's
            // own size: a flange or a tag in the family moves it.
            Func<int, double> across = axis => bore > 0 ? bore
                : wide * Math.Abs(sides[0][axis]) + high * Math.Abs(sides[1][axis]);
            placeRead = !slopes && (hostWord == "wall" ? Math.Abs(box.Max.Z - box.Min.Z - high) < 0.02
                : Math.Abs(box.Max.X - box.Min.X - across(0)) < 0.02 && Math.Abs(box.Max.Y - box.Min.Y - across(1)) < 0.02);
            double a = dot3(numbersOf(middle), sides[0]), b = dot3(numbersOf(middle), sides[1]);
            rings.Add(bore > 0
                ? Enumerable.Range(0, 360).Select(k => new[] { a + bore / 2.0 * Math.Cos(k * Math.PI / 180.0),
                    b + bore / 2.0 * Math.Sin(k * Math.PI / 180.0) }).ToList()
                : new List<double[]> { new[] { a - wide / 2.0, b - high / 2.0 }, new[] { a + wide / 2.0, b - high / 2.0 },
                    new[] { a + wide / 2.0, b + high / 2.0 }, new[] { a - wide / 2.0, b + high / 2.0 } });
            holeWords = bore > 0 ? isMm(bore) + " mm round" : isMm(wide) + " x " + isMm(high) + " mm";
        }
        else return "it is neither a cut opening nor a placed family";
        return null;
    };
    string holeWhy;
    try { holeWhy = suspect ? "its boundary and its extent disagree" : readHole(); }
    catch (Exception ex) { holeWhy = "Revit would not give its outline (" + ex.Message.Trim() + ")"; }

    // One run against it: "fits", "bad", "unread" or "beside", what to say, the gap left.
    Func<Element, Tuple<string, string, double>> judge = service =>
    {
        if (holeWhy != null) return Tuple.Create("unread", holeWhy, 0.0);
        var c = service as MEPCurve;
        var size = c == null ? null : runSizeOf(c);
        var where = c == null ? null : c.Location as LocationCurve;
        if (size == null || where == null || where.Curve == null)
            return Tuple.Create("unread", "the run's own size or centre line could not be read", 0.0);

        // The run between the two faces, piece by piece: a straight run is one piece.
        var line = where.Curve;
        var points = line is Line ? new List<XYZ> { line.GetEndPoint(0), line.GetEndPoint(1) } : line.Tessellate().ToList();
        var places = new List<double[]>();
        var ways = new List<double[]>();
        for (var i = 0; i + 1 < points.Count; i++)
        {
            double[] from = numbersOf(points[i]), to = numbersOf(points[i + 1]);
            var way = unit3(mix3(to, 1.0, from, -1.0));
            if (way == null) continue;
            double low = 0.0, high = 1.0;
            foreach (var ends in new[] {
                new[] { dot3(mix3(from, 1.0, face1, -1.0), normal1), dot3(mix3(to, 1.0, face1, -1.0), normal1) },
                new[] { dot3(mix3(face2, 1.0, from, -1.0), normal2), dot3(mix3(face2, 1.0, to, -1.0), normal2) } })
            {
                if (ends[0] < 0 && ends[1] < 0) { high = -1.0; break; }
                if (ends[0] < 0) low = Math.Max(low, ends[0] / (ends[0] - ends[1]));
                if (ends[1] < 0) high = Math.Min(high, ends[0] / (ends[0] - ends[1]));
            }
            if ((high - low) * points[i].DistanceTo(points[i + 1]) < 0.0005) continue;
            places.Add(mix3(from, 1.0 - low, to, low));
            places.Add(mix3(from, 1.0 - high, to, high));
            ways.Add(way);
            ways.Add(way);
        }
        if (places.Count == 0)
            return Tuple.Create("beside", "only touches its box and does not cross the " + hostWord + " there", 0.0);
        var toFace = Math.Asin(Math.Min(1.0, ways.Min(w => Math.Min(Math.Abs(dot3(w, normal1)), Math.Abs(dot3(w, normal2))))))
            * 180.0 / Math.PI;
        if (toFace < 10.0 && hostWord == "shaft")
            return Tuple.Create("beside", "runs level in the shaft and does not go up it there", 0.0);
        if (toFace < 10.0)
            return Tuple.Create("unread", "the run is only " + Math.Round(toFace, 1) + " degrees off the face of the "
                + hostWord + ", almost along it", 0.0);

        double[] widthLine = null;
        if (size[2] < 0.5)
            try
            {
                foreach (Connector end in c.ConnectorManager.Connectors)
                    if (end.ConnectorType == ConnectorType.End) { widthLine = numbersOf(end.CoordinateSystem.BasisX); break; }
            }
            catch { }

        // A sloped roof or slab is cut either square to itself or upright, and an
        // Opening does not say which. Both are asked; when they differ, it is said.
        var cuts = slopes ? uprightOnly ? new[] { true } : new[] { false, true } : new[] { false };
        var answers = new List<Tuple<string, double, string>>();
        var needs = "";
        foreach (var upright in cuts)
        {
            var on = !upright ? places : places.Select(p => mix3(p, 1.0, new[] { 0.0, 0.0, 1.0 },
                -dot3(mix3(p, 1.0, face1, -1.0), normal1) / normal1[2])).ToList();
            var shadow = shadowOutline(sides, normal1, on, ways, widthLine, size[0], size[1], size[2] > 0.5);
            answers.Add(rings.Select(ring => verdictOf(ring, shadow, fitSlack))
                .OrderBy(v => v.Item1 == "fits" ? 0 : v.Item1 == "off" ? 1 : v.Item1 == "small" ? 2 : 3).First());
            if (needs.Length > 0) continue;
            var first = shadowSpan(sides[0], normal1, on, ways, widthLine, size[0], size[1], size[2] > 0.5);
            var second = shadowSpan(sides[1], normal1, on, ways, widthLine, size[0], size[1], size[2] > 0.5);
            needs = needMm(first[1] - first[0]) + " x " + needMm(second[1] - second[0]) + " mm where it crosses"
                + (size[3] > 0 ? ", with its " + isMm(size[3]) + " mm insulation" : "")
                + (toFace < 89.0 ? ", at " + Math.Round(toFace) + " degrees to the " + hostWord : "");
        }
        if (answers.Select(v => v.Item1 == "fits").Distinct().Count() > 1)
            return Tuple.Create("unread", "the " + hostWord + " slopes, and the run fits only if the hole is cut "
                + (cuts[answers.FindIndex(v => v.Item1 == "fits")] ? "upright" : "square to the slope"), 0.0);
        var answer = answers[0];
        if (answer.Item1 == "small")
            return Tuple.Create("bad", "TOO SMALL: needs " + needs + ", the hole is " + holeWords, 0.0);
        if (!placeRead)
            return Tuple.Create("unread", "the hole is " + holeWords + ", big enough for the " + needs
                + ", but where it sits could not be read from its family", 0.0);
        if (answer.Item1 == "fits") return Tuple.Create("fits", "", answer.Item2);
        if (answer.Item1 == "beside")
            return Tuple.Create("beside", "crosses the " + hostWord + " beside the hole, not through it", 0.0);
        return Tuple.Create("bad", "TOUCHES THE EDGE: needs " + needs + ", the hole is " + holeWords
            + ", and the run goes out " + needMm(answer.Item2) + " mm past "
            + (hostWord == "wall" && answer.Item3 != "side" && answer.Item3 != "edge" ? "its " + answer.Item3
                : answer.Item3 == "edge" ? "its edge" : "one side of it"), 0.0);
    };
    var judged = new List<KeyValuePair<Element, Tuple<string, string, double>>>();
    foreach (var service in throughRuns)
    {
        Tuple<string, string, double> said;
        try { said = judge(service); }
        catch (Exception ex) { said = Tuple.Create("unread", "Revit would not give the run's shape (" + ex.Message.Trim() + ")", 0.0); }
        judged.Add(new KeyValuePair<Element, Tuple<string, string, double>>(service, said));
    }
    if (judged.Any(j => j.Value.Item1 == "bad")) notFitting.Add(opening.Id);
    if (judged.Any(j => j.Value.Item1 == "unread")) fitNotRead.Add(opening.Id);
    Func<Element, string> named = e => (e.Category == null ? "service" : e.Category.Name) + " " + e.Id;

    var status = new List<string>();
    if (suspect) status.Add("SUSPECT GEOMETRY - its boundary and its extent disagree, so the rest of "
        + "this row is not trustworthy");
    if (!hosted) status.Add("UNHOSTED - it is not inside anything in the HOST model. If the structure "
        + "is a link, that is expected and this question has not really been asked");

    if (throughCount == 0)
    {
        stale.Add(opening.Id);
        status.Add("STALE - nothing runs through it any more. Either the run moved and the hole did "
            + "not, or it was never needed");
    }
    else if (throughCount > 1)
    {
        combined.Add(opening.Id);
        status.Add(string.Format("COMBINED - {0} services share it: {1}. Sometimes intended, and worth "
            + "confirming with the structural engineer", throughCount, string.Join(", ", through)
            + (throughCount > through.Count ? " and " + (throughCount - through.Count) + " more" : "")));
        // Version 4: each of them against the hole on its own.
        var fit = judged.Where(j => j.Value.Item1 == "fits").ToList();
        if (fit.Count > 0)
            status.Add(string.Format("{0} of them fit(s) through it, {1} mm left at the tightest. Whether they fit "
                + "beside each other is not measured", fit.Count, Math.Round(fit.Min(j => j.Value.Item3) * mmPerFoot)));
        foreach (var kind in new[] { "bad", "unread", "beside" })
        {
            var those = judged.Where(j => j.Value.Item1 == kind).ToList();
            foreach (var j in those.Take(6))
                status.Add(named(j.Key) + (kind == "unread" ? " SIZE NOT READ - " : " ") + j.Value.Item2);
            if (those.Count > 6) status.Add("and " + (those.Count - 6) + " more like that");
        }
    }
    else
    {
        // Version 4: OK is said only when the run fits.
        var only = judged[0].Value;
        status.Add(only.Item1 == "fits"
            ? "OK - " + through[0] + " through it, and it fits: " + Math.Round(only.Item3 * mmPerFoot)
                + " mm left at the smallest side"
            : only.Item1 == "bad" ? through[0] + " through it - " + only.Item2
            : only.Item1 == "beside" ? "NOT THROUGH IT - " + through[0] + " " + only.Item2
            : through[0] + " through it, SIZE NOT READ - " + only.Item2);
    }

    findings.Add(string.Format("opening {0} ({1}): {2}", opening.Id, route, string.Join("; ", status)));
}

findings.Insert(0, string.Format("{0} opening(s) audited against {1} service(s) in the host model: {2} "
    + "stale, {3} shared by more than one service, {4} unhosted, {6} with a run that does not fit as it "
    + "lies, {7} where the fit could not be read. {5}",
    openings.Count, services.Count, stale.Count, combined.Count, unhosted.Count,
    linksSearched > 0
        ? "STRUCTURE IN LINKS WAS READ - see linkedMatches"
        : "STRUCTURE IN LINKS WAS NOT SCANNED", notFitting.Count, fitNotRead.Count));

// THE ANSWER SAYS WHAT IT READ. Asked-and-found, asked-and-none-loaded and not
// asked read differently on purpose - D-59's own worked example.
if (!includeLinks)
    linkedMatches.Insert(0, "Host model only - links not read");
else if (linksSearched == 0)
    linkedMatches.Insert(0, "Links asked for, NONE loaded - host only");
else
    linkedMatches.Insert(0, string.Format("{0} link(s) read: {1} of {2} opening(s) sit inside a "
        + "linked wall, floor, roof, ceiling or structural member ({3} of the {4} unhosted here "
        + "among them), NOT selected", linksSearched, linkedTotal, openings.Count,
        unhostedInLink, unhosted.Count));

if (includeLinks && nestedLinks > 0)
    linkedMatches.Add(string.Format("{0} link placement(s) nested inside those links were NOT "
        + "read", nestedLinks));

if (linksSearched > 0)
    linkedMatches.Add("Linked elements are named here, never selected - the next step would "
        + "look them up in this model and could bind the wrong element");
