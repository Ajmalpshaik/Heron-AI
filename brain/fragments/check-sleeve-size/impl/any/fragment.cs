// NOT STANDALONE. Assumes `doc`, `sleeves`, `annularClearance`, `maxOversize`
// and `includeLinks` are in scope; leaves `findings`, `undersized`, `orphaned`,
// `unreadable`, `combined`, `linksSearched` and `linkedMatches` behind.
//
// VERSION 3 (2026-11-26, row 5b-1879 item 1, issue #1088): EVERY SERVICE
// THROUGH A SLEEVE IS CHECKED, not only the first the box test found. Each is
// judged on its own - its size, its own insulation, the annular gap - and the
// sleeve is undersized when any one does not fit. A sleeve with two or more
// through it is listed in `combined` and said COMBINED; whether they fit
// together side by side is not measured, so oversize is not judged for it.
// The owner kept this card and AUDIT_MEP_OPENINGS apart ("Keep two",
// 2026-11-26): size here, place there.
//
// VERSION 4 (2026-12-04, row 5b-2162, issue #1756): A SERVICE'S SIZE IS READ BY REVIT'S BUILT-IN PARAMETERS, never
// by name. A built-in parameter's name is the one Revit's own screens show, in
// Revit's own language, so asked as "Outside Diameter", "Diameter" and "Width"
// a Revit in another language found none of them and the size came from the
// service's box - not the width of a sloped run. The order is the one the
// names were tried in: the outside diameter of a pipe or conduit, then the
// run's own Diameter, then its Width - PROPOSE_MEP_OPENINGS version 4's rule,
// so the two cards start a pipe from the same size in any language (a conduit
// is read at its outside diameter here and at its Diameter there - an older
// difference, row 5b-2171, issue #1790, not changed here). A
// built-in is one parameter, so the same-name guard below has nothing to
// guard for a service; it still guards every sleeve name and Fire Rating.
//
// VERSION 5 (2026-12-28, row 5b-2972): A SERVICE THAT CROSSES ITS SLEEVE ON A
// SLANT NEEDS MORE. A pipe of 150 at 30 degrees off the line of a 200 long
// sleeve needs 150/cos(30) + 200 x tan(30) = 289, and version 4 passed a 200
// sleeve for it. Over 1 degree the size is taken across the sleeve and carried
// down its length, then the clearance is added, as PROPOSE_MEP_OPENINGS sizes a
// hole. Up to 1 degree, and in a sleeve laid along its pipe, the numbers are
// version 4's. A sleeve on a straight wall points square through it; any other
// is taken along whichever of its own three lines is nearest the service, so one
// that lies more than 45 degrees off reads too kindly - the angle taken is said.
// One size is judged, as before: for a sleeve read by its Width, across that.
//
// AND ITS SIZE IS READ FROM ITS TYPE TOO (row 5b-2978). Version 4 asked only the
// placed sleeve, and most makers' families keep the size on the type, so they
// came back unreadable. For each name the placed one is asked first, then its type,
// and the row says "Width on its type". One with no size by any of the names is
// told with the lengths it does have.
//
// VERSION 6 (2026-12-28, row 5b-2978): every name is asked of the placed sleeve before
// any is asked of its type, so what stands in the model is never judged by a type's
// Diameter that the family does not draw.
//
// READ ONLY. Opens no transaction and needs none. Sizes are internal FEET.
//
// THE SERVICE IS FOUND BY GEOMETRY, NOT BY A PARAMETER. A sleeve family almost
// never records what goes through it - that link is stored nowhere - so the
// pairing is made by asking which service occupies the same space.
//
// A SLEEVE WITH NOTHING THROUGH IT IS A FINDING. It is an orphan left by a run
// that moved, or a run moved and the hole did not. Omitting it makes both
// invisible.
//
// REQUIRED = SERVICE SIZE + 2 x INSULATION + 2 x ANNULAR CLEARANCE. Insulation
// is read from the real insulation element rather than assumed: a 50 mm jacket
// turns a comfortable sleeve into a tight one.
//
// SLEEVE SIZE IS READ BY PARAMETER NAME AND FAMILIES DO NOT AGREE ON NAMES. The
// usual ones are tried and the one that answered is NAMED per row, so a family
// calling it something else reads as unreadable rather than as passing.
//
// A NAME TWO PARAMETERS SHARE IS NOT READ. A shared or project parameter can be
// bound beside a family's own one of the same name, and asked by name Revit
// then returns "the first one encountered", which its own reference says "is
// determined at random". So every name - a sleeve size, a linked wall's Fire
// Rating - is counted before it is read (a service's size is read by its
// built-in parameters since version 4), and where the
// lookup would land on two the sleeve is unreadable, or the rating NOT READ,
// with the name said. Never the next name in the list instead: that would be
// choosing (D-54 s3, FRAGMENT-ISSUES 5b-203).
//
// WHAT THE SLEEVE GOES THROUGH IS READ FROM THE LINKS ONLY WHEN ASKED FOR -
// D-59. On a coordination job the wall or slab a sleeve crosses is usually the
// architect's or the structural engineer's, in a link, and its Fire Rating
// decides the fire-stopping - which is why an oversized sleeve matters. With
// `includeLinks` set, each sleeve's centre is looked for inside the linked
// walls, floors, roofs, ceilings and structural members, in each placement's
// own coordinates, and what it sits in is reported as TEXT in `linkedMatches`.
// `undersized` and `orphaned` stay this model's own: the chain revives ids
// against the HOST document, so a linked id carried there binds an unrelated
// element silently (FRAGMENT-ISSUES row 75). "Sits inside" is a box test, so a
// sleeve near a corner can name both walls - every candidate is listed.
// NESTED LINKS ARE NOT READ, AND THE ANSWER COUNTS THEM. Only model elements
// are read from a link, never its views or sheets.

// MILLIMETRES IN, FEET INSIDE (D-71). Every length a caller types is
// millimetres. The add-in converts an XYZ at the boundary and cannot convert a
// bare double - nothing in a contract says which doubles are lengths - so the
// conversion belongs here, once, before the value is used for anything.
const double MillimetresPerFoot = 304.8;
annularClearance = annularClearance / MillimetresPerFoot;
maxOversize = maxOversize / MillimetresPerFoot;

var findings = new List<string>();
var undersized = new List<ElementId>();
var orphaned = new List<ElementId>();
var unreadable = 0;
// Version 3: sleeves with two or more services through them, each judged on its own.
var combined = new List<ElementId>();

var SIZE_NAMES = new[] { "Diameter", "Sleeve Diameter", "Nominal Diameter", "Opening Diameter",
                         "Width", "Sleeve Width", "Opening Width", "Height", "Sleeve Height" };
var SERVICE_CATEGORIES = new[] { BuiltInCategory.OST_PipeCurves, BuiltInCategory.OST_DuctCurves,
                                 BuiltInCategory.OST_CableTray, BuiltInCategory.OST_Conduit };

Func<Element, string, double> readNamed = (element, name) =>
{
    var parameter = element.LookupParameter(name);
    if (parameter == null || !parameter.HasValue || parameter.StorageType != StorageType.Double) return -1;
    return parameter.AsDouble();
};

// Two parameters by this name on this element - asked BEFORE readNamed, so a
// shared name is never read at all. See the header.
Func<Element, string, bool> nameIsShared = (element, name) =>
    element.GetParameters(name).Count > 1;

// The lengths over 0 an element holds, "Depth 200 mm, ...", by name, 8 at most.
// A length is anything Revit can show in millimetres, so a pipe size is one too.
Func<Element, string> lengthsOf = element =>
{
    var held = new List<string>();
    foreach (Parameter parameter in element.Parameters)
    {
        try
        {
            if (parameter.StorageType != StorageType.Double || !parameter.HasValue || parameter.AsDouble() <= 0) continue;
#if REVIT2020
            var isLength = UnitUtils.GetValidDisplayUnits(parameter.Definition.UnitType).Contains(DisplayUnitType.DUT_MILLIMETERS);
#elif REVIT2021
            var isLength = UnitUtils.GetValidUnits(parameter.Definition.GetSpecTypeId()).Contains(UnitTypeId.Millimeters);
#else
            var isLength = UnitUtils.GetValidUnits(parameter.Definition.GetDataType()).Contains(UnitTypeId.Millimeters);
#endif
            if (isLength) held.Add(string.Format("{0} {1:0.#} mm", parameter.Definition.Name, parameter.AsDouble() * 304.8));
        }
        catch (Exception) { }     // a plain number has no units and throws: not a length
    }
    held.Sort(StringComparer.OrdinalIgnoreCase);
    return string.Join(", ", held.Take(8)) + (held.Count > 8 ? " and " + (held.Count - 8) + " more" : "");
};

// A service's size, in feet, by Revit's built-in parameters (row 5b-2162) -
// -1 when none reads. See the header for the order.
Func<Element, double> serviceSizeOf = element =>
{
    foreach (var outside in new[] { BuiltInParameter.RBS_PIPE_OUTER_DIAMETER,
                                    BuiltInParameter.RBS_CONDUIT_OUTER_DIAM_PARAM })
    {
        var parameter = element.get_Parameter(outside);
        if (parameter != null && parameter.HasValue && parameter.StorageType == StorageType.Double
            && parameter.AsDouble() > 0)
            return parameter.AsDouble();
    }
    var run = element as MEPCurve;
    if (run == null) return -1;
    // Diameter THROWS for a rectangular run and Width for a round one; the
    // throw means "not this shape", and the next is tried.
    try { if (run.Diameter > 0) return run.Diameter; }
    catch (Exception) { }
    try { if (run.Width > 0) return run.Width; }
    catch (Exception) { }
    return -1;
};

// VERSION 5: how much this service, `size` across with its insulation, takes up
// across the sleeve, how many degrees off the sleeve's line it runs, and how long the
// sleeve was taken - its box along that line, trim and all, not the wall. Null when
// it runs along it, or when either way cannot be read - then nothing is added.
Func<Element, Element, BoundingBoxXYZ, double, string, double, double[]> slantOf =
    (sleeve, service, sleeveBox, sleeveSize, sizeName, size) =>
{
    try
    {
        var placed = sleeve as FamilyInstance;
        var run = service as MEPCurve;
        var line = run == null ? null : (run.Location as LocationCurve).Curve as Line;
        if (placed == null || line == null) return null;
        var way = (line.GetEndPoint(1) - line.GetEndPoint(0)).Normalize();

        var wall = placed.Host as Wall;
        var straight = wall != null && (wall.Location as LocationCurve) != null
            && (wall.Location as LocationCurve).Curve is Line;
        var own = new[] { placed.HandOrientation, placed.FacingOrientation,
            placed.HandOrientation.CrossProduct(placed.FacingOrientation) };
        var axis = straight ? wall.Orientation.Normalize()
            : own.OrderByDescending(a => Math.Abs(a.DotProduct(way))).First().Normalize();
        var square = Math.Abs(axis.DotProduct(way));
        var degrees = Math.Acos(Math.Min(1.0, square)) * 180.0 / Math.PI;
        if (degrees <= 1.0 || square < 0.05) return null;

        // How long the sleeve is along its line, from its box.
        var box = sleeveBox.Max - sleeveBox.Min;
        var sides = new[] { new[] { box.X, axis.X }, new[] { box.Y, axis.Y }, new[] { box.Z, axis.Z } }
            .OrderByDescending(s => Math.Abs(s[1])).First();
        var length = Math.Max(0.0, (sides[0] - sleeveSize * Math.Sqrt(Math.Max(0.0, 1.0 - sides[1] * sides[1])))
            / Math.Abs(sides[1]));

        // Across the sleeve: where the service leans to, or along its Width.
        var lean = way - axis * way.DotProduct(axis);
        var across = lean;
        if (sizeName.Contains("Width") || sizeName.Contains("Height"))
        {
            var up = XYZ.BasisZ - axis * axis.Z;
            var level = up.GetLength() > 0.7 ? axis.CrossProduct(up)
                : own.Select(a => a - axis * a.DotProduct(axis)).OrderByDescending(a => a.GetLength()).First();
            across = sizeName.Contains("Height") && up.GetLength() > 0.7 ? up : level;
        }
        across = across.Normalize();
        var slope = way.DotProduct(across) / way.DotProduct(axis);
        var pull = across - axis * slope;
        var reach = size * pull.GetLength();
        var wide = 0.0;
        var high = 0.0;
        try { wide = run.Width; high = run.Height; } catch (Exception) { }
        if (wide > 0 && high > 0)
        {
            // A rectangular run: its width lies along its end connector's X, else level.
            XYZ width = null;
            foreach (Connector end in run.ConnectorManager.Connectors)
                if (end.ConnectorType == ConnectorType.End) { width = end.CoordinateSystem.BasisX; break; }
            if (width == null) width = Math.Abs(way.Z) > 0.999 ? XYZ.BasisX : XYZ.BasisZ.CrossProduct(way).Normalize();
            reach = size * Math.Abs(width.DotProduct(pull))
                + (high + size - wide) * Math.Abs(way.CrossProduct(width).DotProduct(pull));
        }
        return new[] { reach + length * Math.Abs(slope), degrees, length };
    }
    catch (Exception) { return null; }
};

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

// What an opening can be cut through. Model elements only - never a view.
var LINKED_HOST_CATEGORIES = new List<BuiltInCategory> { BuiltInCategory.OST_Walls,
    BuiltInCategory.OST_Floors, BuiltInCategory.OST_Roofs, BuiltInCategory.OST_Ceilings,
    BuiltInCategory.OST_StructuralFraming, BuiltInCategory.OST_StructuralColumns };

// Fire Rating by the name Revit's own walls, floors and doors carry it under,
// on the element first and then its type. Read as the palette shows it. A
// family that calls it something else reads "not set" - said, never guessed.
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

// The services, collected once. Doing it per sleeve is the same query run
// hundreds of times.
var services = new List<Element>();
foreach (var category in SERVICE_CATEGORIES)
{
    foreach (var element in new FilteredElementCollector(doc)
        .OfCategory(category).WhereElementIsNotElementType())
    {
        services.Add(element);
    }
}

foreach (var sleeve in sleeves)
{
    if (sleeve == null || !sleeve.IsValidObject) continue;

    var sleeveBox = sleeve.get_BoundingBox(null);
    if (sleeveBox == null)
    {
        unreadable++;
        findings.Add(string.Format("sleeve {0}: no readable geometry - not checked", sleeve.Id));
        continue;
    }

    // What it passes through, in the links. Text only - see the header.
    if (linkDocs.Count > 0)
    {
        var inLinks = linkedHostsAt((sleeveBox.Min + sleeveBox.Max) / 2.0);
        if (inLinks.Count > 0) linkedTotal++;
        linkedMatches.Add(inLinks.Count > 0
            ? string.Format("sleeve {0}: through {1}", sleeve.Id, string.Join("; ", inLinks))
            : string.Format("sleeve {0}: inside nothing in any link", sleeve.Id));
    }

    // Which services pass through. The box test is the whole test here and it
    // is stated rather than dressed up: a sleeve is a short element and a
    // service crossing its box is, in practice, through it. A service running
    // past in the next bay shares no box with a sleeve this small.
    // VERSION 3 (row 5b-1879 item 1): EVERY service through it, not the first.
    // Version 2 stopped at the first the box test found (`through = service;
    // break;`), so a sleeve two pipes pass through was judged against one of
    // them without a word.
    var throughAll = new List<Element>();
    foreach (var service in services)
    {
        var serviceBox = service.get_BoundingBox(null);
        if (serviceBox == null) continue;
        if (serviceBox.Max.X < sleeveBox.Min.X || serviceBox.Min.X > sleeveBox.Max.X) continue;
        if (serviceBox.Max.Y < sleeveBox.Min.Y || serviceBox.Min.Y > sleeveBox.Max.Y) continue;
        if (serviceBox.Max.Z < sleeveBox.Min.Z || serviceBox.Min.Z > sleeveBox.Max.Z) continue;
        throughAll.Add(service);
    }

    if (throughAll.Count == 0)
    {
        orphaned.Add(sleeve.Id);
        findings.Add(string.Format("sleeve {0}: NOTHING passes through it. Either an orphan left when a "
            + "run moved, or the run moved and the hole did not", sleeve.Id));
        continue;
    }

    // The sleeve's own size, by whichever name its family used: every name on the
    // placed one first, and only then its type (row 5b-2978). Version 5 went name by
    // name, so a type's Diameter came before the Width of the one that is placed.
    var sleeveSize = -1.0;
    var sizeNameUsed = "";
    var sizeNameShared = "";
    var sizeFrom = "";
    var sleeveType = doc.GetElement(sleeve.GetTypeId());
    foreach (var source in new[] { sleeve, sleeveType })
    {
        if (source == null) continue;
        var place = source == sleeve ? "" : " on its type";
        foreach (var name in SIZE_NAMES)
        {
            if (nameIsShared(source, name)) { sizeNameShared = name + "'" + place; break; }
            var value = readNamed(source, name);
            if (value > 0) { sleeveSize = value; sizeNameUsed = name; sizeFrom = place; break; }
        }
        if (sleeveSize > 0 || sizeNameShared.Length > 0) break;
    }

    if (sizeNameShared.Length > 0)
    {
        unreadable++;
        findings.Add(string.Format("sleeve {0}: TWO OR MORE parameters are named '{1} - asked by name, "
            + "Revit picks one of them at random, so its size was NOT read and it is not checked. Select "
            + "it and look in Properties, or in Edit Type, to see both", sleeve.Id, sizeNameShared));
        continue;
    }

    if (sleeveSize <= 0)
    {
        unreadable++;
        // What it does have, so the modeller sees which one is its size.
        var onIt = lengthsOf(sleeve);
        var onType = sleeveType == null ? "" : lengthsOf(sleeveType);
        findings.Add(string.Format("sleeve {0}: no size parameter this recognises, so it is NOT CHECKED - not a "
            + "pass. Tried {1}. The lengths it has: {2}", sleeve.Id, string.Join(", ", SIZE_NAMES),
            onIt.Length + onType.Length == 0 ? "none, on it or on its type"
                : (onIt.Length > 0 ? onIt : "none") + " on it; " + (onType.Length > 0 ? onType : "none") + " on its type"));
        continue;
    }

    // VERSION 3: TWO OR MORE THROUGH ONE SLEEVE ARE EACH JUDGED ON THEIR OWN, and
    // the sleeve is undersized when any one of them does not fit. Whether they
    // fit TOGETHER, side by side, depends on how they are laid out in the hole
    // and is not measured, so oversize is not judged for such a sleeve - and it
    // is said, never passed in silence. AUDIT_MEP_OPENINGS calls it COMBINED.
    var several = throughAll.Count > 1;
    if (several)
    {
        combined.Add(sleeve.Id);
        var named = new List<string>();
        foreach (var t in throughAll)
            named.Add(string.Format("{0} {1}", t.Category == null ? "service" : t.Category.Name, t.Id));
        findings.Add(string.Format("sleeve {0}: COMBINED - {1} services pass through it ({2}). Each is "
            + "checked on its own below; whether they fit together side by side is NOT measured, and "
            + "oversize is not judged", sleeve.Id, throughAll.Count, string.Join(", ", named)));
    }

    var sleeveUndersized = false;
    foreach (var through in throughAll)
    {
        // The service's size, by its built-in parameters - see the header -
        // and its real insulation.
        var serviceSize = serviceSizeOf(through);

        if (serviceSize <= 0)
        {
            var serviceBox = through.get_BoundingBox(null);
            if (serviceBox != null)
            {
                var dx = serviceBox.Max.X - serviceBox.Min.X;
                var dy = serviceBox.Max.Y - serviceBox.Min.Y;
                var dz = serviceBox.Max.Z - serviceBox.Min.Z;
                // The two SMALLEST extents are the cross-section; the largest is the
                // run's length and is not a size.
                var sorted = new List<double> { dx, dy, dz };
                sorted.Sort();
                serviceSize = sorted[1];
            }
        }

        var insulation = 0.0;
        try
        {
            var insulationIds = InsulationLiningBase.GetInsulationIds(doc, through.Id);
            foreach (var id in insulationIds)
            {
                var wrap = doc.GetElement(id) as InsulationLiningBase;
                if (wrap != null && wrap.Thickness > insulation) insulation = wrap.Thickness;
            }
        }
        catch { }   // an element that cannot carry a wrap throws, and that IS the filter

        // Version 5: more than its own size when it crosses the sleeve on a slant.
        var slant = slantOf(sleeve, through, sleeveBox, sleeveSize, sizeNameUsed, serviceSize + (2 * insulation));
        var required = (slant == null ? serviceSize + (2 * insulation) : slant[0]) + (2 * annularClearance);
        var slack = sleeveSize - required;

        var describe = string.Format("sleeve {0} ({1} = {2:0.#} mm) round {3}{4} {5:0.#} mm{6}{8}: needs {7:0.#} mm",
            sleeve.Id, sizeNameUsed + sizeFrom, sleeveSize * 304.8,
            through.Category == null ? "service" : through.Category.Name,
            several ? " " + through.Id : "",
            serviceSize * 304.8,
            insulation > 0 ? string.Format(" + {0:0.#} mm insulation", insulation * 304.8) : " (no insulation)",
            required * 304.8,
            slant == null ? "" : string.Format(", {0:0} degrees off the sleeve's own line over {1:0.#} mm of sleeve",
                slant[1], slant[2] * 304.8));

        if (slack < 0)
        {
            sleeveUndersized = true;
            findings.Add(describe + string.Format("  - UNDERSIZED by {0:0.#} mm", -slack * 304.8));
        }
        else if (!several && slack > maxOversize)
        {
            findings.Add(describe + string.Format("  - OVERSIZED by {0:0.#} mm. Costs fire-stopping and "
                + "gets queried on site", slack * 304.8));
        }
        else
        {
            findings.Add(describe + string.Format("  - ok, {0:0.#} mm spare", slack * 304.8));
        }
    }

    if (sleeveUndersized) undersized.Add(sleeve.Id);
}

findings.Insert(0, string.Format("{0} sleeve(s) checked: {1} undersized, {2} with nothing through them, "
    + "{3} unreadable, {4} with more than one service through them", sleeves.Count, undersized.Count,
    orphaned.Count, unreadable, combined.Count));

// THE ANSWER SAYS WHAT IT READ. Asked-and-found, asked-and-none-loaded and not
// asked read differently on purpose - D-59's own worked example.
if (!includeLinks)
    linkedMatches.Insert(0, "Host model only - links not read");
else if (linksSearched == 0)
    linkedMatches.Insert(0, "Links asked for, NONE loaded - host only");
else
    linkedMatches.Insert(0, string.Format("{0} link(s) read: {1} of {2} sleeve(s) pass through a "
        + "linked wall, floor, roof, ceiling or structural member, NOT selected",
        linksSearched, linkedTotal, sleeves.Count));

if (includeLinks && nestedLinks > 0)
    linkedMatches.Add(string.Format("{0} link placement(s) nested inside those links were NOT "
        + "read", nestedLinks));

if (linksSearched > 0)
    linkedMatches.Add("Linked elements are named here, never selected - the next step would "
        + "look them up in this model and could bind the wrong element");
