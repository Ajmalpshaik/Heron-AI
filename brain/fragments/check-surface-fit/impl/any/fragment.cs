// NOT STANDALONE. Assumes `doc`, `elements`, `direction`, `maxDistance`,
// `evenness` and `includeLinks` are in scope; leaves `findings`,
// `unsafeToMove`, `clean`, `linksSearched` and `linkedMatches` behind.
//
// READ ONLY. Opens no transaction and needs none. `maxDistance` and
// `evenness` arrive in MILLIMETRES and are divided below.
//
// A SINGLE CENTRE RAY IS RIGHT IN THE MIDDLE OF A LARGE FLAT SURFACE AND LIES
// AT THE EDGES - and edges are where the mistakes are. Same arithmetic, five
// sample points, and four named ways one ray gets it wrong:
//   STRADDLING  - corners hit DIFFERENT elements: it spans an edge
//   OVERHANGING - some corners hit nothing: it hangs off
//   UNEVEN      - same element, different distances
//   SLOPED      - the surface is not square to the ray, so nothing sits flush
//
// IT IS THE CHECK BEFORE A BATCH MOVE. A move that includes a straddling unit
// puts it in the wrong place confidently.
//
// REPORTS BY EXCEPTION. Ray count is cheap; output is not. A clean run over
// thousands should print a summary line and nothing else.
//
// LINKED MODELS ARE HIT ONLY WHEN ASKED FOR - D-59. Without `includeLinks`,
// if the ceilings and slabs are a link, everything reports as finding nothing,
// which looks exactly like a real finding. With it set, the same five rays are
// cast again with Revit's own FindReferencesInRevitLinks, and every element
// whose rays land on a LINKED surface gets its own verdict in `linkedMatches` -
// the same four names, and the linked element's type, id IN THE LINK and Fire
// Rating. `unsafeToMove` and `clean` stay this model's answer, exactly as the
// proof measured: `unsafeToMove` feeds the move, and the linked verdict is TEXT
// so nothing from a link reaches the next step (FRAGMENT-ISSUES row 75). THE
// RAY SEES A LINK ONLY WHERE THE 3D VIEW SHOWS IT, and the answer names the
// view. NESTED LINKS ARE NOT READ, AND THE ANSWER COUNTS THEM. Only model
// elements are read from a link, never its views or sheets.

// THE ELEMENT'S OWN BODY IS NOT WHAT IT SITS ON (version 3, 2026-12-21). The rays
// start inside it, so its own underside is the first thing in their way - and
// one element at one height is exactly what "sits flat" looks like. The nearest
// hit that is not the element, nor a family nested in it, is judged instead, as
// MOVE_TO_RAY_HIT and PROBE_AROUND_ELEMENTS already do.
//
// FLAT IS NOT NEAR (version 4, 2026-12-27, row 5b-2446). Three units buried in a
// slab read "3 sit flat": a ray that starts inside a solid does not meet that
// solid, so all five went on to the ground 3.5 m below, at one distance. Two
// things are said now that were not:
//   WHAT, AND HOW FAR - what the unit is against, and how far its own underside
//   is from it (its top, when the rays go up). The rays start at its middle, so
//   the way out of its own box is taken off. The flat ones are counted as
//   touching or standing off, and the farthest is named.
//   INSIDE - its middle is inside another element of this model. That is looked
//   for in the elements whose box holds the point, by asking each solid, and
//   only among those the 3D view of the rays shows. It is not flat and not safe
//   to move. A link is not looked in, and the answer says so.
//
// MILLIMETRES IN, FEET INSIDE (D-71). Every length a caller types is
// millimetres. The add-in converts an XYZ at the boundary and cannot convert a
// bare double - nothing in a contract says which doubles are lengths - so the
// conversion belongs here, once, before the value is used for anything.
const double MillimetresPerFoot = 304.8;
maxDistance = maxDistance / MillimetresPerFoot;

// AND `evenness` IS A LENGTH TOO, which the first pass of this block missed.
// It is compared against `spread`, and `spread` is the difference between two
// ReferenceIntersector distances - Revit's own units, feet. So an unconverted
// `evenness` of 5 meant FIVE FEET, a flatness tolerance 304.8x looser than the
// 5 mm the caller typed, and a surface a metre and a half out of true reported
// as sitting flush. The giveaway was in this file the whole time: the message
// it prints does `spread * 304.8` to turn the same number into millimetres.
evenness = evenness / MillimetresPerFoot;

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
var linkFlat = 0;
var linkNot = 0;

var findings = new List<string>();
var unsafeToMove = new List<ElementId>();
var clean = 0;

// ---- RUN ALONE: begin
// How far a ray goes before it is out of the box it starts in: from, along, and
// the box's low and high corner. Feet in, feet out.
Func<double[], double[], double[], double[], double> wayOut = (from, along, low, high) =>
{
    var nearest = double.MaxValue;
    for (var i = 0; i < 3; i++)
    {
        if (Math.Abs(along[i]) < 1e-9) continue;
        nearest = Math.Min(nearest, ((along[i] > 0 ? high[i] : low[i]) - from[i]) / along[i]);
    }
    return nearest == double.MaxValue ? 0.0 : Math.Max(0.0, nearest);
};
// "its underside is 3500 mm above Floors 'Slab' (id 12)". `up` is the ray's Z.
Func<double, double, double, string, string> howFar = (up, gapMm, touchMm, what) =>
{
    var down = up < -0.999;
    var side = down ? "its underside" : up > 0.999 ? "its top" : "the side of its box facing that way";
    if (Math.Abs(gapMm) <= touchMm) return side + " is against " + what;
    var far = Math.Abs(gapMm).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " mm ";
    if (gapMm < 0) return side + " reaches " + far + "into " + what;
    return side + " is " + far + (down ? "above " : up > 0.999 ? "below " : "from ") + what;
};
// VERSION 5: which 3D view the rays are cast in. One line a view, {1 perspective,
// 1 a section box or a crop is on}; `showsOf` counts how many of the `near` surfaces
// it shows. The first plain view that shows them all is taken and the search ends;
// else the one that shows the most, a section box or a crop after none and a
// perspective view, in which a ray meets nothing, last. Answers {the view, how many}.
Func<IList<double[]>, Func<int, int>, int, Func<bool>, int[]> pickView = (views, showsOf, near, timeUp) =>
{
    var best = -1;
    var most = -1;
    foreach (var i in Enumerable.Range(0, views.Count).OrderBy(at => views[at][0] * 2 + views[at][1]))
    {
        if (best >= 0 && timeUp()) break;
        var shows = views[i][0] > 0.5 ? 0 : showsOf(i);
        if (shows > most) { best = i; most = shows; }
        if (most >= near) break;
    }
    return new[] { best, Math.Max(most, 0) };
};
// Is every one of `points` inside a crop? All in the view's own axes, where a crop
// is a rectangle across the view: {x, y} against its low and its high corner.
Func<IList<double[]>, double[], double[], bool> cropHolds = (points, low, high) =>
    points.All(p => p[0] >= low[0] && p[0] <= high[0] && p[1] >= low[1] && p[1] <= high[1]);
// ---- RUN ALONE: end

// VERSION 5 (row 5b-2903): A RAY MEETS ONLY WHAT ITS VIEW SHOWS, and the first 3D
// view of the model may show none of it. The ceilings, floors, roofs, walls and
// foundations the rays could reach - and the links, when asked for - are looked for
// in each view first. What the view taken does not show is said, and an element
// whose rays met nothing is then NOT SURE, never "nothing there".
//
// A CROP IS WORSE THAN A HIDDEN CATEGORY: Revit lists what stands outside it as
// shown in the view, and a ray cast there meets nothing (seen on Revit 2024). So a
// cropped view shows nothing here unless its crop holds every element checked.
View3D rayView = null;
var viewSays = "";
{
    var views = new FilteredElementCollector(doc).OfClass(typeof(View3D)).Cast<View3D>()
        .Where(each => !each.IsTemplate).ToList();
    var front = doc.ActiveView == null ? ElementId.InvalidElementId : doc.ActiveView.Id;
    views = views.OrderBy(each => each.Id == front ? 0 : 1).ToList();
    if (views.Count > 0)
    {
        var surfaces = new ElementMulticategoryFilter(new List<BuiltInCategory> { BuiltInCategory.OST_Ceilings,
            BuiltInCategory.OST_Floors, BuiltInCategory.OST_Roofs, BuiltInCategory.OST_Walls,
            BuiltInCategory.OST_StructuralFoundation });
        var checkedIds = new HashSet<ElementId>();
        var ways = new List<Outline>();
        var starts = new List<XYZ>();
        var far = direction.Normalize().Multiply(maxDistance);
        foreach (var element in elements)
        {
            if (element == null || !element.IsValidObject) continue;
            checkedIds.Add(element.Id);
            var box = element.get_BoundingBox(null);
            if (box == null) continue;
            foreach (var x in new[] { box.Min.X, box.Max.X })
                foreach (var y in new[] { box.Min.Y, box.Max.Y })
                    foreach (var z in new[] { box.Min.Z, box.Max.Z }) starts.Add(new XYZ(x, y, z));
            ways.Add(new Outline(
                new XYZ(box.Min.X + Math.Min(0, far.X), box.Min.Y + Math.Min(0, far.Y), box.Min.Z + Math.Min(0, far.Z)),
                new XYZ(box.Max.X + Math.Max(0, far.X), box.Max.Y + Math.Max(0, far.Y), box.Max.Z + Math.Max(0, far.Z))));
        }
        var near = new HashSet<ElementId>();
        foreach (var surface in new FilteredElementCollector(doc).WherePasses(surfaces).WhereElementIsNotElementType())
        {
            if (checkedIds.Contains(surface.Id) || surface.DesignOption != null && !surface.DesignOption.IsPrimary) continue;
            try { if (surface.DemolishedPhaseId != ElementId.InvalidElementId) continue; } catch (Exception) { }
            var box = surface.get_BoundingBox(null);
            if (box == null) continue;
            var body = new Outline(box.Min, box.Max);
            if (ways.Any(way => way.Intersects(body, 0.0))) near.Add(surface.Id);
        }
        foreach (var placement in linkPlacements.SelectMany(each => each)) near.Add(placement.Id);

        var looked = new Dictionary<int, HashSet<ElementId>>();
        var lookFor = new LogicalOrFilter(surfaces, new ElementClassFilter(typeof(RevitLinkInstance)));
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var late = false;
        Func<View3D, bool> cropMisses = view =>
        {
            if (!view.CropBoxActive) return false;
            try
            {
                var crop = view.CropBox;
                var across = crop.Transform.Inverse;
                return !cropHolds(starts.Select(p => across.OfPoint(p)).Select(p => new[] { p.X, p.Y }).ToList(),
                    new[] { crop.Min.X, crop.Min.Y }, new[] { crop.Max.X, crop.Max.Y });
            }
            catch (Exception) { return true; }
        };
        var taken = pickView(views.Select(each => new[] { each.IsPerspective ? 1.0 : 0.0, each.IsSectionBoxActive || each.CropBoxActive ? 1.0 : 0.0 }).ToList(),
            i =>
            {
                try { looked[i] = new HashSet<ElementId>(new FilteredElementCollector(doc, views[i].Id).WherePasses(lookFor).ToElementIds()); }
                catch (Exception) { looked[i] = new HashSet<ElementId>(); }
                return cropMisses(views[i]) ? 0 : near.Count(id => looked[i].Contains(id));
            },
            near.Count, () => late = clock.ElapsedMilliseconds > 15000);
        rayView = views[taken[0]];
        var unseen = near.Where(id => !looked.ContainsKey(taken[0]) || !looked[taken[0]].Contains(id)).ToList();
        if (rayView.IsPerspective) viewSays += " It is a PERSPECTIVE view, and a ray meets nothing in one.";
        if (unseen.Count > 0)
            viewSays += string.Format(" It does NOT show {0} of the {1} ceilings, floors, roofs, walls, foundations{2} the rays could "
                + "reach (id {3}{4}), so a ray passes those by. Show them there and ask again.", unseen.Count, near.Count,
                linkDocs.Count > 0 ? " and links" : "", string.Join(", ", unseen.Take(5).Select(id => id.ToString()).ToArray()),
                unseen.Count > 5 ? " and " + (unseen.Count - 5) + " more" : "");
        if (rayView.IsSectionBoxActive) viewSays += " Its section box is ON, so nothing outside it is met.";
        if (rayView.CropBoxActive) viewSays += " Its crop is ON, so a ray outside it meets nothing"
            + (cropMisses(rayView) ? ", and not every element checked stands inside it." : ".");
        if (late) viewSays += " Not every 3D view was looked at: that stopped after 15 seconds.";
    }
}

if (rayView == null)
{
    findings.Add("no 3D view in this model, so no ray could be cast and NOTHING was checked. That is "
        + "not the same as every element passing");
}
else
{
    // THE TWO-ARGUMENT CONSTRUCTOR DOES NOT EXIST ON ANY RELEASE HERE. This
    // read `new ReferenceIntersector(FindReferenceTarget.Element, rayView)`
    // until 2026-09-05, and failed to compile on all EIGHT - it is not a
    // version split, it is a signature Revit has never shipped. The
    // filter-first overload is the one that exists, so a filter has to be
    // given; an inverted ElementIsElementTypeFilter passes every placed
    // instance and no types, which is what "anything behind it" means.
    var intersector = new ReferenceIntersector(
        new ElementIsElementTypeFilter(true), FindReferenceTarget.Element, rayView);
    var unit = direction.Normalize();

    // The same rays through the links as they are placed. See the header.
    ReferenceIntersector linkIntersector = null;
    if (linkDocs.Count > 0)
    {
        linkIntersector = new ReferenceIntersector(
            new ElementIsElementTypeFilter(true), FindReferenceTarget.Element, rayView);
        linkIntersector.FindReferencesInRevitLinks = true;
    }

    // The nearest thing in the way that is not in `own` - see the header.
    Func<ReferenceIntersector, XYZ, HashSet<ElementId>, ReferenceWithContext> nearestOther =
        (rays, point, own) =>
    {
        ReferenceWithContext best = null;
        IList<ReferenceWithContext> all = null;
        try { all = rays.Find(point, unit); } catch { }
        if (all == null) return null;
        foreach (var hit in all)
        {
            if (hit == null || (best != null && hit.Proximity >= best.Proximity)) continue;
            Reference reference = null;
            try { reference = hit.GetReference(); } catch { }
            if (reference == null || own.Contains(reference.ElementId)) continue;
            best = hit;
        }
        return best;
    };

    // VERSION 4. A surface as text: its category, its name and its id.
    Func<ElementId, string> named = id =>
    {
        var surface = doc.GetElement(id);
        return surface == null ? "something that could not be read" : string.Format("{0} '{1}' (id {2})",
            surface.Category == null ? "element" : surface.Category.Name, surface.Name, id);
    };

    // VERSION 4. What the 3D view shows, read once and only when it is needed.
    HashSet<ElementId> shown = null;
    Func<ElementId, bool> isShown = id =>
    {
        if (shown == null)
            shown = new HashSet<ElementId>(new FilteredElementCollector(doc, rayView.Id)
                .WhereElementIsNotElementType().ToElementIds());
        return shown.Contains(id);
    };

    // Whether a point is inside one of these solids: a 10 mm line through it, cut
    // by each. A solid Revit cannot cut throws, and is counted by the caller.
    Func<GeometryElement, XYZ, bool> holdsPoint = (geometry, point) =>
    {
        var pieces = new Stack<GeometryObject>();
        foreach (var piece in geometry) pieces.Push(piece);
        var half = 5.0 / MillimetresPerFoot;
        while (pieces.Count > 0)
        {
            var piece = pieces.Pop();
            var nested = piece as GeometryInstance;
            if (nested != null)
            {
                var inside = nested.GetInstanceGeometry();
                if (inside != null) foreach (var part in inside) pieces.Push(part);
                continue;
            }
            var solid = piece as Solid;
            if (solid == null || solid.Faces.Size == 0 || solid.Volume <= 0) continue;
            var line = Line.CreateBound(point.Subtract(unit.Multiply(half)), point.Add(unit.Multiply(half)));
            var cut = solid.IntersectWithCurve(line, new SolidCurveIntersectionOptions
                { ResultType = SolidCurveIntersectionMode.CurveSegmentsInside });
            for (var s = 0; cut != null && s < cut.SegmentCount; s++)
            {
                var piecewise = cut.GetCurveSegment(s);
                var start = (piecewise.GetEndPoint(0) - point).DotProduct(unit);
                var end = (piecewise.GetEndPoint(1) - point).DotProduct(unit);
                if (Math.Min(start, end) < -half * 0.2 && Math.Max(start, end) > half * 0.2) return true;
            }
        }
        return false;
    };

    // VERSION 4. The element of this model the point is inside, or null. What
    // could not be asked is counted, never read as "not inside".
    var insideNotRead = new HashSet<ElementId>();
    Func<XYZ, HashSet<ElementId>, ElementId> insideOf = (point, own) =>
    {
        IList<Element> around;
        try
        {
            around = new FilteredElementCollector(doc).WhereElementIsNotElementType()
                .WherePasses(new BoundingBoxContainsPointFilter(point)).ToElements();
        }
        catch (Exception) { foreach (var id in own) insideNotRead.Add(id); return null; }
        foreach (var other in around)
        {
            if (other == null || own.Contains(other.Id) || other.Category == null) continue;
            if (other is SpatialElement || other is RevitLinkInstance || other is ImportInstance
                || other is InsulationLiningBase) continue;
            try
            {
                var geometry = other.get_Geometry(new Options());
                if (geometry != null && holdsPoint(geometry, point) && isShown(other.Id)) return other.Id;
            }
            catch (Exception) { foreach (var id in own) insideNotRead.Add(id); }
        }
        return null;
    };

    // VERSION 4. The flat ones, by how near they are.
    var touchMm = Math.Max(evenness * MillimetresPerFoot, 1.0);
    var touching = 0;
    var standingOff = 0;
    var reachingIn = 0;
    var farthestMm = 0.0;
    var farthest = "";

    foreach (var element in elements)
    {
        if (element == null || !element.IsValidObject) continue;

        var own = new HashSet<ElementId> { element.Id };
        var placedFamily = element as FamilyInstance;
        if (placedFamily != null)
        {
            try { foreach (var id in placedFamily.GetSubComponentIds()) own.Add(id); }
            catch { }
        }

        var box = element.get_BoundingBox(null);
        if (box == null)
        {
            findings.Add(string.Format("{0} (id {1}): no readable extent - not checked",
                element.Name, element.Id));
            continue;
        }

        // Five sample points across the footprint: centre and four corners,
        // pulled in slightly so a corner exactly on an edge does not decide the
        // verdict by a rounding error.
        var centre = (box.Min + box.Max) / 2.0;
        var insetX = (box.Max.X - box.Min.X) * 0.45;
        var insetY = (box.Max.Y - box.Min.Y) * 0.45;

        var samples = new List<XYZ>
        {
            centre,
            new XYZ(centre.X - insetX, centre.Y - insetY, centre.Z),
            new XYZ(centre.X + insetX, centre.Y - insetY, centre.Z),
            new XYZ(centre.X + insetX, centre.Y + insetY, centre.Z),
            new XYZ(centre.X - insetX, centre.Y + insetY, centre.Z)
        };

        // VERSION 4: from the surface back to the unit's own side, not its middle.
        Func<XYZ, double, double> gapMmOf = (point, proximity) => (proximity - wayOut(
            new[] { point.X, point.Y, point.Z }, new[] { unit.X, unit.Y, unit.Z },
            new[] { box.Min.X, box.Min.Y, box.Min.Z }, new[] { box.Max.X, box.Max.Y, box.Max.Z }))
            * MillimetresPerFoot;

        // THE LINKED VERDICT, from the same five points. Counted only when at
        // least one ray lands on a linked element - text, never a result.
        if (linkIntersector != null)
        {
            var linkHits = new List<string>();
            var linkDistances = new List<double>();
            var linkMissed = 0;
            var linkedAny = false;
            string firstLinked = null;
            var firstLinkedGap = 0.0;
            foreach (var point in samples)
            {
                var found = nearestOther(linkIntersector, point, own);
                if (found == null || found.Proximity > maxDistance) { linkMissed++; continue; }
                Reference reference = null;
                try { reference = found.GetReference(); } catch { }
                if (reference == null) { linkMissed++; continue; }
                linkHits.Add(reference.ElementId + ":" + reference.LinkedElementId);
                linkDistances.Add(found.Proximity);
                if (reference.LinkedElementId != ElementId.InvalidElementId)
                {
                    linkedAny = true;
                    if (firstLinked == null)
                    {
                        var placement = doc.GetElement(reference.ElementId) as RevitLinkInstance;
                        Document linked = null;
                        try { linked = placement == null ? null : placement.GetLinkDocument(); } catch { }
                        var surface = linked == null ? null : linked.GetElement(reference.LinkedElementId);
                        firstLinkedGap = gapMmOf(point, found.Proximity);
                        firstLinked = surface == null ? "a linked element"
                            : linked.Title + " - " + describeLinked(linked, surface);
                    }
                }
            }
            if (linkedAny)
            {
                var linkVerdicts = new List<string>();
                if (linkMissed > 0) linkVerdicts.Add(string.Format("OVERHANGING - {0} of {1} sample points "
                    + "hit nothing", linkMissed, samples.Count));
                var linkDistinct = new HashSet<string>(linkHits);
                if (linkDistinct.Count > 1) linkVerdicts.Add(string.Format("STRADDLING - the corners land on "
                    + "{0} different elements", linkDistinct.Count));
                if (linkDistances.Count > 1)
                {
                    var spread = linkDistances.Max() - linkDistances.Min();
                    if (spread > evenness) linkVerdicts.Add(string.Format("UNEVEN - {0:0.#} mm further away "
                        + "at one corner than another", spread * 304.8));
                }
                if (linkVerdicts.Count == 0) linkFlat++; else linkNot++;
                linkedMatches.Add(string.Format("  {0} (id {1}): against {2} - {3}; {4}", element.Name,
                    element.Id, firstLinked,
                    linkVerdicts.Count == 0 ? "sits flat" : string.Join("; ", linkVerdicts),
                    howFar(unit.Z, firstLinkedGap, touchMm, "it")));
            }
        }

        var hitIds = new List<ElementId>();
        var distances = new List<double>();
        var missed = 0;
        // VERSION 4: the nearest surface under the five points, and how far.
        var nearestId = ElementId.InvalidElementId;
        var nearestMm = double.MaxValue;

        foreach (var point in samples)
        {
            var found = nearestOther(intersector, point, own);
            if (found == null || found.Proximity > maxDistance) { missed++; continue; }

            var reference = found.GetReference();
            if (reference != null) hitIds.Add(reference.ElementId);
            distances.Add(found.Proximity);
            var gap = gapMmOf(point, found.Proximity);
            if (gap < nearestMm)
            {
                nearestMm = gap;
                nearestId = reference == null ? ElementId.InvalidElementId : reference.ElementId;
            }
        }

        var verdicts = new List<string>();

        // VERSION 4: INSIDE before anything else - what the rays met is then not
        // what the unit is in. One that stands on its surface is not asked.
        var within = missed == 0 && Math.Abs(nearestMm) <= touchMm ? null : insideOf(centre, own);
        if (within != null)
        {
            findings.Add(string.Format("{0} (id {1}): INSIDE - its middle is inside {2}, so what the rays met beyond "
                + "it{3} is not what it sits against", element.Name, element.Id, named(within),
                missed == samples.Count ? " (nothing)" : " (" + named(nearestId) + ", "
                    + nearestMm.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " mm off)"));
            unsafeToMove.Add(element.Id);
            continue;
        }

        if (missed == samples.Count)
        {
            findings.Add(string.Format(viewSays.Length == 0
                ? "{0} (id {1}): NOTHING within reach in that direction. A unit already INSIDE "
                    + "its surface reads this way too when that surface is in a link, or is one this check cannot ask"
                : "{0} (id {1}): NOT SURE - the rays met nothing within reach, and the 3D view '{2}' does not show "
                    + "everything they could meet. The first line says what", element.Name, element.Id, rayView.Name));
            unsafeToMove.Add(element.Id);
            continue;
        }

        if (missed > 0) verdicts.Add(string.Format("OVERHANGING - {0} of {1} sample points hit nothing{2}",
            missed, samples.Count, viewSays.Length == 0 ? "" : " the 3D view shows"));

        // Different elements under different corners: it spans an edge.
        var distinct = new List<ElementId>();
        foreach (var id in hitIds)
        {
            var seen = false;
            foreach (var known in distinct) { if (known == id) { seen = true; break; } }
            if (!seen) distinct.Add(id);
        }
        if (distinct.Count > 1)
        {
            verdicts.Add(string.Format("STRADDLING - the corners land on {0} different elements",
                distinct.Count));
        }

        if (distances.Count > 1)
        {
            var lowest = distances[0];
            var highest = distances[0];
            foreach (var value in distances)
            {
                if (value < lowest) lowest = value;
                if (value > highest) highest = value;
            }
            var spread = highest - lowest;
            if (spread > evenness)
            {
                // One surface at different distances across the footprint is
                // either a slope or a step; both mean it cannot sit flush.
                verdicts.Add(string.Format("{0} - the surface is {1:0.#} mm further away at one corner "
                    + "than another", distinct.Count == 1 ? "SLOPED or UNEVEN" : "UNEVEN",
                    spread * 304.8));
            }
        }

        var against = howFar(unit.Z, nearestMm, touchMm, named(nearestId));
        if (verdicts.Count == 0)
        {
            clean++;
            if (Math.Abs(nearestMm) <= touchMm) touching++;
            else if (nearestMm < 0) reachingIn++;
            else standingOff++;
            if (farthest == "" || Math.Abs(nearestMm) > farthestMm)
            {
                farthestMm = Math.Abs(nearestMm);
                farthest = string.Format("{0} (id {1}): {2}", element.Name, element.Id, against);
            }
        }
        else
        {
            unsafeToMove.Add(element.Id);
            findings.Add(string.Format("{0} (id {1}): {2}. At the nearest point {3}", element.Name, element.Id,
                string.Join("; ", verdicts), against));
        }
    }

    if (insideNotRead.Count > 0)
        findings.Add(string.Format("Whether {0} element(s) are INSIDE something could not be asked of every solid "
            + "around them (id {1}{2})", insideNotRead.Count,
            string.Join(", ", insideNotRead.Take(10).Select(id => id.ToString()).ToArray()),
            insideNotRead.Count > 10 ? ", ..." : ""));
    // Flat says the surface is even, never that the unit is on it.
    var nearness = clean == 0 ? "" : string.Format(" Of the {0}, {1} touch what they are against (within {2:0.#} mm), {3} "
        + "stand off it{4}. {5} - {6}.", clean, touching, touchMm, standingOff,
        reachingIn > 0 ? " and " + reachingIn + " reach into it" : "",
        clean == 1 ? "It is" : farthestMm <= touchMm ? "One of them" : "The farthest", farthest);
    findings.Insert(0, string.Format("{0} element(s): {1} sit flat, {2} do NOT and should not be moved "
        + "automatically.{4} Reported BY EXCEPTION - anything not listed is clean. Seen in the 3D view '{5}'.{6} {3}",
        elements.Count, clean, unsafeToMove.Count,
        linkDocs.Count > 0
            ? "LINKED models were hit too - see linkedMatches"
            : "LINKED models were not hit, so if the ceilings and slabs are a link this has checked nothing",
        nearness, rayView.Name, viewSays));
}

if (linkDocs.Count > 0 && rayView == null)
    linkBlocked = "Links NOT read: there is no 3D view to cast the rays in - see findings";
else if (linkDocs.Count > 0)
    linkedMatches.Insert(0, string.Format("Rays cast in the 3D view '{0}': {1} element(s) sit flat "
        + "against a linked surface, {2} do not. An element whose rays reach nothing linked has no line. "
        + "A link hidden in that view is not seen.{3}", rayView.Name, linkFlat, linkNot, viewSays));
linkedTotal = linkFlat + linkNot;

// THE ANSWER SAYS WHAT IT READ. Asked-and-found, asked-and-none-loaded and not
// asked read differently on purpose - D-59's own worked example.
if (!includeLinks)
    linkedMatches.Insert(0, "Host model only - links not read");
else if (linkBlocked.Length > 0)
    linkedMatches.Insert(0, linkBlocked);
else if (linksSearched == 0)
    linkedMatches.Insert(0, "Links asked for, NONE loaded - host only");
else
    linkedMatches.Insert(0, string.Format("{0} link(s) read: {1} element(s) against a linked surface, NOT selected",
        linksSearched, linkedTotal));

if (includeLinks && nestedLinks > 0)
    linkedMatches.Add(string.Format("{0} link placement(s) nested inside those links were NOT "
        + "read", nestedLinks));

if (linksSearched > 0 && rayView != null)
    linkedMatches.Add("Whether a unit is already INSIDE a linked surface is not looked at - its rays pass that surface by");
if (linksSearched > 0)
    linkedMatches.Add("What a link holds is reported here as text only - nothing from a link "
        + "is carried to the next step, which would look it up in this model");
