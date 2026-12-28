// NOT STANDALONE. Assumes `doc`, `view3d`, `elements`, `points`,
// `directions`, `maxDistance` and `includeLinks` are in scope, and leaves
// `hits`, `nothingHit`, `noOrigin`, `linksSearched`, `linkedMatches`,
// `blocked`, `clear`, `notChecked` and `findings` behind.
//
// VERSION 4 (2026-12-21) - AN ELEMENT'S OWN BODY NEVER HIDES WHAT IS BEHIND IT.
// The ray starts inside the element. Versions 1 to 3 asked only for the NEAREST
// thing on it and dropped the answer when that was the element's own face - so
// the slab 200 mm above was never looked for and the duct went in `nothingHit`,
// "nothing there". Everything along the ray is read now, the element itself and
// its own insulation or lining are passed over, and the nearest of the rest is
// the answer; the linked ray the same. A distance is said in mm, like every
// other line here, where the element's own lines said feet.
//
// VERSION 3 (2026-11-01) - CHECK_OBSTRUCTIONS MERGED IN, on the owner's
// instruction ("make sure there is no duplicate tools"). Its job - is anything
// in the way of THESE POINTS, before anything is placed there - on the same
// rays:
//
//   BARE POINTS AS A START. `points` (each "x,y,z" in mm, converted by the
//   add-in) are probed in every one of `directions`; `elements` may be left
//   out for them. A point with something within `maxDistance` in any
//   direction is in `blocked`, one with nothing that near in `clear` - a hit
//   further away is clear FOR THIS QUESTION, the distance decides - and one
//   that could not be tested (no point, no usable direction, a view that
//   cannot cast) is counted in `notChecked`, NEVER called clear. `findings`
//   names what blocks each point and how far away.
//
//   A VIEW TEMPLATE, OR NO VIEW, CASTS NOTHING. ReferenceIntersector throws on
//   a template, and version 2 had no guard. Now nothing is attempted: every
//   point is notChecked, `clear` stays EMPTY, no element is probed and none is
//   put in `nothingHit`, and a finding says so.
//
//   THE OPPOSITE RULE, AND THE SAFER ONE KEPT: CHECK_OBSTRUCTIONS ALWAYS
//   looked into linked models. Here a link is read ONLY WHEN `includeLinks` IS
//   SET (D-59) - the modeller decides, job by job - and a point's answer says
//   in words when links were not read, because a beam in the structural link
//   does not block a point that was tested against this model alone.
//
// READ ONLY. Opens no transaction and needs none.
//
// THE BIGGEST TRAP: A RAY SEES ONLY WHAT THE 3D VIEW SHOWS.
//
// Ray casting runs inside a 3D view and obeys it completely - hidden
// categories, section boxes, view filters, closed worksets. A view with walls
// switched off reports a clear path with a wall standing in it, silently.
// Proven in a real model: same element, same direction, 0 neighbours in one
// view and 4 in another. That is why the view is a request input and the first
// thing to check when a result looks impossibly empty.
//
// THE DISTANCE IS FROM THE ELEMENT'S POINT, NOT ITS FACE.
//
// The ray starts at the insertion point, inside the element, so a 600 mm deep
// unit reports about 300 mm less clearance than a tape would. Reading it as
// face to face is how a clearance passes on paper and fails on site.
//
// ONE RAY PER DIRECTION MISSES WHAT IS BESIDE A LARGE ELEMENT.
//
// It sees only what is directly in line with the centre: a pipe passing the
// corner of an air handling unit is invisible to it.
//
// LINKS ARE PROBED ONLY WHEN ASKED FOR - D-59. The first ray keeps
// FindReferencesInRevitLinks off, so `hits` and `nothingHit` are exactly what
// the proof measured. With `includeLinks` set, each direction is cast a second
// time with it on, and where the nearest thing within reach is in a LINK - the
// architect's wall, the structural beam - it gets a line in `linkedMatches`
// with the linked element's type, id IN THE LINK, Fire Rating and distance.
// Where something in this model is nearer, the host answer already has it and
// no linked line is written. Nothing from a link enters `hits` (FRAGMENT-ISSUES
// row 75). THE SAME VIEW RULE HOLDS: a link hidden in the view is not seen.
// NESTED LINKS ARE NOT READ, AND THE ANSWER COUNTS THEM. Only model elements
// are read from a link, never its views or sheets.

// MILLIMETRES IN, FEET INSIDE (D-71). Every length a caller types is
// millimetres. The add-in converts an XYZ at the boundary and cannot convert a
// bare double - nothing in a contract says which doubles are lengths - so the
// conversion belongs here, once, before the value is used for anything.
const double MillimetresPerFoot = 304.8;
maxDistance = maxDistance / MillimetresPerFoot;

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
// VERSION 3: a view template, or no view, casts nothing - see the header.
var viewUsable = view3d != null && !view3d.IsTemplate;
ReferenceIntersector linkIntersector = null;
if (linkDocs.Count > 0 && viewUsable)
{
    linkIntersector = new ReferenceIntersector(view3d);
    linkIntersector.FindReferencesInRevitLinks = true;
    linkIntersector.TargetType = FindReferenceTarget.Element;
}

var hits = new Dictionary<ElementId, IList<string>>();
var nothingHit = new List<ElementId>();
var noOrigin = new List<ElementId>();
// VERSION 3, from CHECK_OBSTRUCTIONS.
var blocked = new List<XYZ>();
var clear = new List<XYZ>();
var notChecked = 0;
var findings = new List<string>();

ReferenceIntersector intersector = null;
if (viewUsable)
{
    intersector = new ReferenceIntersector(view3d);
    intersector.FindReferencesInRevitLinks = false;
    intersector.TargetType = FindReferenceTarget.Element;
}

// VERSION 4: the nearest thing on a ray that is not the element it starts in.
// Null when there is none. The element's own insulation or lining is its body
// too - a duct is not blocked by what it is wrapped in.
Func<ReferenceIntersector, XYZ, XYZ, ElementId, ReferenceWithContext> nearestOther = (rays, from, unit, own) =>
{
    ReferenceWithContext nearestHit = null;
    var along = rays.Find(from, unit);
    if (along == null) return null;
    foreach (var hit in along)
    {
        var reference = hit == null ? null : hit.GetReference();
        if (reference == null || reference.ElementId == ElementId.InvalidElementId) continue;
        if (reference.ElementId == own) continue;
        if (nearestHit != null && hit.Proximity >= nearestHit.Proximity) continue;
        var wrap = doc.GetElement(reference.ElementId) as InsulationLiningBase;
        if (wrap != null && wrap.HostElementId == own) continue;
        nearestHit = hit;
    }
    return nearestHit;
};

var elementCount = 0;
foreach (var element in elements ?? new List<Element>()) if (element != null) elementCount++;

foreach (var element in viewUsable ? (elements ?? new List<Element>()) : new List<Element>())
{
    if (element == null) continue;

    // Where the ray starts: the element's own point, or the middle of its box
    // when it has no point. Both are inside the element, which is why its own
    // faces have to be dropped below.
    XYZ origin = null;
    var point = element.Location as LocationPoint;
    if (point != null) { try { origin = point.Point; } catch { } }

    if (origin == null)
    {
        try
        {
            var box = element.get_BoundingBox(null);
            if (box != null) origin = (box.Min + box.Max) / 2.0;
        }
        catch { }
    }

    if (origin == null) { noOrigin.Add(element.Id); continue; }

    var found = new List<string>();

    foreach (var direction in directions)
    {
        if (direction == null || direction.GetLength() < 1e-9) continue;
        var unit = direction.Normalize();

        // THE LINKED RAY - see the header. Written only when a link is nearest.
        if (linkIntersector != null)
        {
            try
            {
                var linkNearest = nearestOther(linkIntersector, origin, unit, element.Id);
                var linkReference = linkNearest == null ? null : linkNearest.GetReference();
                if (linkReference != null && linkNearest.Proximity <= maxDistance
                    && linkReference.LinkedElementId != ElementId.InvalidElementId)
                {
                    var placement = doc.GetElement(linkReference.ElementId) as RevitLinkInstance;
                    Document linked = null;
                    try { linked = placement == null ? null : placement.GetLinkDocument(); } catch { }
                    var linkedElement = linked == null ? null : linked.GetElement(linkReference.LinkedElementId);
                    linkedTotal++;
                    linkedMatches.Add(string.Format("  id {0}: ({1:0.##}, {2:0.##}, {3:0.##}) hits {4} at "
                        + "{5:0} mm from the element's own point", element.Id, unit.X, unit.Y, unit.Z,
                        linkedElement == null ? "a linked element"
                            : linked.Title + " - " + describeLinked(linked, linkedElement),
                        linkNearest.Proximity * MillimetresPerFoot));
                }
            }
            catch { }
        }

        ReferenceWithContext nearest = null;
        try { nearest = nearestOther(intersector, origin, unit, element.Id); }
        catch { continue; }

        if (nearest == null) continue;

        double distance = nearest.Proximity;
        if (distance > maxDistance) continue;

        ElementId hitId = ElementId.InvalidElementId;
        try
        {
            var reference = nearest.GetReference();
            if (reference != null) hitId = reference.ElementId;
        }
        catch { }

        // Its own geometry was passed over above.
        if (hitId == ElementId.InvalidElementId) continue;

        var hitElement = doc.GetElement(hitId);
        string what = "(unknown)";
        if (hitElement != null)
        {
            string name = "";
            string category = "";
            try { name = hitElement.Name ?? ""; } catch { }
            try { if (hitElement.Category != null) category = hitElement.Category.Name ?? ""; } catch { }
            what = (category.Length > 0 ? category + " " : "") + name + " (" + hitId.ToString() + ")";
        }

        found.Add("(" + unit.X.ToString("0.##") + ", " + unit.Y.ToString("0.##") + ", " +
                  unit.Z.ToString("0.##") + ") hits " + what +
                  " at " + (distance * MillimetresPerFoot).ToString("0") + " mm from the element's own point");
    }

    if (found.Count > 0) hits[element.Id] = found;
    else nothingHit.Add(element.Id);
}

// ---- version 3: bare points, from CHECK_OBSTRUCTIONS -----------------------

var pointList = points ?? new List<XYZ>();
var usableDirections = new List<XYZ>();
foreach (var direction in directions ?? new List<XYZ>())
    if (direction != null && direction.GetLength() >= 1e-9) usableDirections.Add(direction.Normalize());

Func<XYZ, string> mmText = p => string.Format("({0:0}, {1:0}, {2:0}) mm",
    p.X * MillimetresPerFoot, p.Y * MillimetresPerFoot, p.Z * MillimetresPerFoot);
var blockedLines = new List<string>();

foreach (var point in pointList)
{
    // A point that was never tested is NOT a clear point.
    if (point == null || !viewUsable || usableDirections.Count == 0) { notChecked++; continue; }

    var inTheWay = new List<string>();
    var tested = false;
    foreach (var unit in usableDirections)
    {
        // THIS MODEL.
        try
        {
            var nearest = intersector.FindNearest(point, unit);
            tested = true;
            if (nearest != null && nearest.Proximity <= maxDistance)
            {
                Element hitElement = null;
                try
                {
                    var reference = nearest.GetReference();
                    if (reference != null) hitElement = doc.GetElement(reference.ElementId);
                }
                catch { }
                string what = "something";
                if (hitElement != null)
                {
                    string name = "", category = "";
                    try { name = hitElement.Name ?? ""; } catch { }
                    try { if (hitElement.Category != null) category = hitElement.Category.Name ?? ""; } catch { }
                    what = (category.Length > 0 ? category + " " : "") + name + " (" + hitElement.Id.ToString() + ")";
                }
                inTheWay.Add(string.Format("({0:0.##}, {1:0.##}, {2:0.##}) {3} at {4:0} mm", unit.X, unit.Y,
                    unit.Z, what, nearest.Proximity * MillimetresPerFoot));
            }
        }
        catch { }

        // THE LINKS - only when asked for (D-59), never always as
        // CHECK_OBSTRUCTIONS did.
        if (linkIntersector != null)
        {
            try
            {
                var linkNearest = linkIntersector.FindNearest(point, unit);
                var linkReference = linkNearest == null ? null : linkNearest.GetReference();
                if (linkReference != null && linkNearest.Proximity <= maxDistance
                    && linkReference.LinkedElementId != ElementId.InvalidElementId)
                {
                    var placement = doc.GetElement(linkReference.ElementId) as RevitLinkInstance;
                    Document linked = null;
                    try { linked = placement == null ? null : placement.GetLinkDocument(); } catch { }
                    var linkedElement = linked == null ? null : linked.GetElement(linkReference.LinkedElementId);
                    inTheWay.Add(string.Format("({0:0.##}, {1:0.##}, {2:0.##}) {3} at {4:0} mm", unit.X, unit.Y,
                        unit.Z, linkedElement == null ? "a linked element"
                            : linked.Title + " - " + describeLinked(linked, linkedElement),
                        linkNearest.Proximity * MillimetresPerFoot));
                }
            }
            catch { }
        }
    }

    if (!tested) { notChecked++; continue; }
    if (inTheWay.Count > 0)
    {
        blocked.Add(point);
        if (blockedLines.Count < 50)
            blockedLines.Add("  " + mmText(point) + " BLOCKED: " + string.Join("; ", inTheWay.ToArray()));
    }
    else clear.Add(point);
}

if (!viewUsable)
    findings.Add(string.Format("NOTHING WAS PROBED - {0}. A ray is cast in a real 3D view; {1} point(s) "
        + "are counted NOT CHECKED and none is called clear, and the {2} element(s) were not probed",
        view3d == null ? "no 3D view was given" : "'" + view3d.Name + "' is a view TEMPLATE",
        pointList.Count, elementCount));
else if (pointList.Count == 0 && elementCount == 0)
    findings.Add("Nothing was given to probe - no element and no point");

// VERSION 5 (row 5b-2904): an element that met nothing gets the same words as a point.
if (viewUsable && nothingHit.Count > 0)
    findings.Add(string.Format("{0} element(s) met nothing in '{1}'. A ray sees only what this view shows{2}: a category "
        + "hidden there, or what lies outside its section box or its crop{3}, is passed by, so this is NOT proof that nothing is there",
        nothingHit.Count, view3d.Name, view3d.IsPerspective ? ", and in a PERSPECTIVE view like this one it meets nothing at all" : "",
        view3d.IsSectionBoxActive && view3d.CropBoxActive ? " (both are ON)"
            : view3d.IsSectionBoxActive ? " (the section box is ON)" : view3d.CropBoxActive ? " (the crop is ON)" : ""));

if (viewUsable && pointList.Count > 0)
{
    findings.Add(string.Format("{0} point(s) probed in '{1}', {2} direction(s), within {3:0} mm: {4} "
        + "BLOCKED, {5} clear, {6} NOT CHECKED. A ray sees only what this view shows{7}",
        pointList.Count, view3d.Name, usableDirections.Count, maxDistance * MillimetresPerFoot,
        blocked.Count, clear.Count, notChecked,
        includeLinks ? "" : " - and LINKS WERE NOT READ: a beam in a linked model does not block a point "
            + "here. Set includeLinks to look into them"));
    findings.AddRange(blockedLines);
    if (blocked.Count > blockedLines.Count)
        findings.Add(string.Format("  the first {0} are named; {1} more are blocked", blockedLines.Count,
            blocked.Count - blockedLines.Count));
}

if (linkDocs.Count > 0 && view3d == null)
    linkBlocked = "Links NOT read: no 3D view was given to cast the rays in";
else if (linkDocs.Count > 0 && !viewUsable)
    linkBlocked = "Links NOT read: a view template cannot cast rays";

// THE ANSWER SAYS WHAT IT READ. Asked-and-found, asked-and-none-loaded and not
// asked read differently on purpose - D-59's own worked example.
if (!includeLinks)
    linkedMatches.Insert(0, "Host model only - links not read");
else if (linkBlocked.Length > 0)
    linkedMatches.Insert(0, linkBlocked);
else if (linksSearched == 0)
    linkedMatches.Insert(0, "Links asked for, NONE loaded - host only");
else
    linkedMatches.Insert(0, string.Format("{0} link(s) read: {1} direction(s) where a linked element is the nearest thing in reach, NOT selected",
        linksSearched, linkedTotal));

if (includeLinks && nestedLinks > 0)
    linkedMatches.Add(string.Format("{0} link placement(s) nested inside those links were NOT "
        + "read", nestedLinks));

if (linksSearched > 0)
    linkedMatches.Add("What a link holds is reported here as text only - nothing from a link "
        + "is carried to the next step, which would look it up in this model");
