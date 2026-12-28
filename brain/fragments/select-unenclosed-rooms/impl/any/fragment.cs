// NOT STANDALONE. Assumes `doc`, `includeRooms`, `includeSpaces`,
// `includeAreas` and `includeLinks` are in scope, and leaves `elements`, `unplaced`, `unenclosed`,
// `roomsChecked`, `notRead`, `findings`, `linksSearched` and `linkedMatches` behind.
//
// VERSION 4 (2026-12-26, row 5b-2342, issue #2122) - NOT READ IS NOT A FAULT.
// An area Revit would not give was taken as 0, and a location it would not give
// as none, so such a room came back as never placed - and people delete those.
// It is in `notRead` now, never in `elements`, and `findings` says so.
//
// READ ONLY. Opens no transaction and needs none.
//
// COLLECTED BY CATEGORY, READ THROUGH THE BASE TYPE.
//
// Rooms and Spaces are two categories and one job: number, name, area and
// location are all declared on the type they share. Collecting by category and
// reading through that base means one pass covers both, and the fragment never
// has to name the category-specific classes.
//
// ZERO AREA IS TWO DIFFERENT FAULTS.
//
//   no location    NEVER PLACED. It exists in the schedule and is not in the
//                  model. Deleted, or placed
//   a location     NOT ENCLOSED. Placed where the boundaries do not close.
//                  A wall, a gap, or a room-bounding setting
//
// Both read as "zero area" in a schedule, and telling somebody to go looking
// for the walls around a room that was never placed wastes the afternoon that
// this fragment exists to save.
//
// AREAS TOO (version 3, 2026-10-13, the gap fill): `includeAreas` sweeps the
// areas of every area plan by the same two tests - an area is a spatial
// element like the other two. Absent, it reads false, and the sweep is what it
// always was. Linked areas are not read.
//
// REDUNDANT ROOMS ARE NOT DETECTED HERE. Two rooms in one enclosed region is a
// third fault, and Revit reports it as a warning - which is a better answer
// than anything that could be re-derived from geometry, and it already has a
// fragment.
//
// LINKS ARE READ ONLY WHEN ASKED FOR, AND THEY ARE COUNTED, NEVER SELECTED -
// D-59. Absent `includeLinks` means host only, which is what this did before
// and what its proof measured. When it is set, each loaded link is read with
// the same test and its matches are reported as TEXT in `linkedMatches`, one
// line per room found. They never enter `elements`, `unplaced` or
// `unenclosed`: those feed the next fragment in a chain as element ids, and
// the chain revives ids against the HOST document, so
// a linked id that happens to be in use in the host binds an unrelated element
// silently (FRAGMENT-ISSUES row 75, 2 of 1128 measured).
//
// NESTED LINKS ARE NOT READ, AND THE ANSWER COUNTS THEM - see
// SELECT_BY_CATEGORY_NAME, which carries the same rule.
//
// In a federated job the ROOMS ARE IN THE ARCHITECTURAL LINK, so this is the
// fragment that answers "none" most confidently on an MEP model when they are
// not read.

var elements = new List<Element>();
var unplaced = new List<ElementId>();
var unenclosed = new List<ElementId>();
var notRead = new List<ElementId>();     // version 4
var findings = new List<string>();       // version 4

var candidates = new List<SpatialElement>();

if (includeRooms)
{
    candidates.AddRange(new FilteredElementCollector(doc)
        .OfCategory(BuiltInCategory.OST_Rooms)
        .WhereElementIsNotElementType()
        .OfType<SpatialElement>());
}

if (includeSpaces)
{
    candidates.AddRange(new FilteredElementCollector(doc)
        .OfCategory(BuiltInCategory.OST_MEPSpaces)
        .WhereElementIsNotElementType()
        .OfType<SpatialElement>());
}

if (includeAreas)
{
    candidates.AddRange(new FilteredElementCollector(doc)
        .OfCategory(BuiltInCategory.OST_Areas)
        .WhereElementIsNotElementType()
        .OfType<SpatialElement>());
}

int roomsChecked = candidates.Count;

foreach (var spatial in candidates)
{
    if (spatial == null) continue;

    bool placed = false;
    try
    {
        if (spatial.Area > 0) continue;
        placed = spatial.Location != null;
    }
    catch (Exception) { notRead.Add(spatial.Id); continue; }

    if (placed) unenclosed.Add(spatial.Id); else unplaced.Add(spatial.Id);
    elements.Add(spatial);
}

if (notRead.Count > 0)
    findings.Add(string.Format("{0} of {1} checked were NOT READ - Revit would not give their area or their "
        + "place, so they are in neither list and may be at fault: {2}{3}", notRead.Count, roomsChecked,
        string.Join(", ", notRead.Take(20).Select(id => id.ToString()).ToArray()),
        notRead.Count > 20 ? " and " + (notRead.Count - 20) + " more" : ""));

// ---- D-59: which links, only when asked for --------------------------------

var linksSearched = 0;
var linkedMatches = new List<string>();
var linkedTotal = 0;
var nestedLinks = 0;
var linksRefused = 0;
var nestedNotRead = 0;
var linkBlocked = "";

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
        catch (Exception) { linksRefused++; continue; }
        if (linked == null) continue;

        linkTypes.Add(typeId);
        linkDocs.Add(linked);
        linkPlacements.Add(new List<RevitLinkInstance> { instance });

        try
        {
            nestedLinks += new FilteredElementCollector(linked)
                .OfClass(typeof(RevitLinkInstance)).GetElementCount();
        }
        catch (Exception) { nestedNotRead++; }
    }
}

for (var i = 0; i < linkDocs.Count; i++)
{
    var linked = linkDocs[i];
    var linkCandidates = new List<SpatialElement>();
    var linkStopped = false;

    try
    {
        if (includeRooms)
            linkCandidates.AddRange(new FilteredElementCollector(linked)
                .OfCategory(BuiltInCategory.OST_Rooms)
                .WhereElementIsNotElementType()
                .OfType<SpatialElement>());

        if (includeSpaces)
            linkCandidates.AddRange(new FilteredElementCollector(linked)
                .OfCategory(BuiltInCategory.OST_MEPSpaces)
                .WhereElementIsNotElementType()
                .OfType<SpatialElement>());
    }
    catch (Exception) { linkStopped = true; }

    var linkFaulty = 0;
    var linkNotRead = 0;
    var lines = new List<string>();

    foreach (var spatial in linkCandidates)
    {
        if (spatial == null) continue;

        bool placed = false;
        try
        {
            if (spatial.Area > 0) continue;
            placed = spatial.Location != null;
        }
        catch (Exception) { linkNotRead++; continue; }

        // Revit's own Name for a room has its number in it, so the number is not
        // printed beside it again (row 5b-2330).
        linkFaulty++;
        lines.Add(string.Format("  {0}: '{1}' - {2}", linked.Title, spatial.Name,
            placed ? "NOT ENCLOSED" : "NOT PLACED"));
    }

    linksSearched++;
    linkedTotal += linkFaulty;
    linkedMatches.Add(string.Format("{0}: {1} of {2} checked have no area{3}{4}", linked.Title,
        linkFaulty, linkCandidates.Count,
        linkNotRead > 0 ? string.Format("; {0} NOT READ - Revit would not give their area or their place",
            linkNotRead) : "",
        linkStopped ? "; Revit STOPPED giving them, so others in it were NOT checked" : ""));
    linkedMatches.AddRange(lines);
}

// THE ANSWER SAYS WHAT IT READ. Asked-and-found, asked-and-none-loaded and not
// asked read differently on purpose - D-59's own worked example.
if (!includeLinks)
    linkedMatches.Insert(0, "Host model only - links not read");
else if (linkBlocked.Length > 0)
    linkedMatches.Insert(0, linkBlocked);
else if (linksSearched == 0)
    linkedMatches.Insert(0, linksRefused > 0
        ? "Links asked for, NONE read - host only"
        : "Links asked for, NONE loaded - host only");
else
    linkedMatches.Insert(0, string.Format("{0} link(s) read: {1} match(es), NOT selected",
        linksSearched, linkedTotal));

if (includeLinks && nestedLinks > 0)
    linkedMatches.Add(string.Format("{0} link placement(s) nested inside those links were NOT "
        + "read", nestedLinks));

if (linksRefused > 0)
    linkedMatches.Add(string.Format("{0} link placement(s) would NOT give their model, so nothing in them "
        + "was checked", linksRefused));
if (nestedNotRead > 0)
    linkedMatches.Add(string.Format("{0} of those links would not say whether others are nested inside them",
        nestedNotRead));

if (linksSearched > 0)
    linkedMatches.Add("Linked elements are counted here, never selected - the next step would "
        + "look them up in this model and could bind the wrong element");
