// NOT STANDALONE. Assumes `doc`, `inViewOnly` and `includeLinks` are in scope,
// and leaves `elements`, `byKind`, `found`, `linksSearched` and
// `linkedMatches` behind.
//
// READ ONLY. Opens no transaction and needs none.
//
// VERSION 4 (2026-12-21) - THREE KINDS IT NEVER LOOKED FOR. Revit gives a
// rectangular opening in a CURVED wall a category of its own, apart from the
// one in a straight wall, and has one each for a ceiling and for structural
// framing. Until now none of the three was read and none was named in the
// answer, so "select the wall openings" in a building with curved walls came
// back short and looked complete. A toposolid's opening (Revit 2024 on) is a
// hole in the ground, not in the building, and is still not one of these.
//
// OPENINGS ARE NOT ONE CATEGORY.
//
// A shaft cutting several levels, a hole in a slab, a rectangular opening in a
// wall and one in a roof are four different categories with four different
// names. Asking for the obvious one returns a fraction of what is there and
// looks like a complete answer, which is the failure this exists to avoid.
//
// AN OPENING CUT BY A FAMILY IS NOT ONE OF THESE.
//
// The hole a door or a window makes belongs to that family and is in none of
// these categories. That is correct - it is the door's hole - but "show me
// every hole" means both to a person, so it is said rather than left to be
// discovered.
//
// LINKS ARE READ ONLY WHEN ASKED FOR, AND THEY ARE COUNTED, NEVER SELECTED -
// D-59. Absent `includeLinks` means host only, which is what this did before
// (it has never been proved). When it is set, each loaded link is read with
// the same test and its matches are reported as TEXT in `linkedMatches`, one
// line per link. They never enter `elements` or
// `byKind`: those feed the next fragment in a chain, and the chain revives ids against the HOST document, so
// a linked id that happens to be in use in the host binds an unrelated element
// silently (FRAGMENT-ISSUES row 75, 2 of 1128 measured).
//
// NESTED LINKS ARE NOT READ, AND THE ANSWER COUNTS THEM - see
// FILTER_ELEMENTS_BY_CATEGORY, which carries the same rule.
//
// FOR MEP COORDINATION THE OPENINGS ARE USUALLY IN A LINK - the shafts and
// slab holes are the architect's and the structural engineer's - so this is
// one of the fragments host-only answers most confidently wrong.
//
// A VIEW IS READ THROUGH EACH PLACEMENT, AND ONLY FROM 2023 - see
// FILTER_ELEMENTS_BY_CATEGORY, which carries the same rule. On 2020-2022 the
// answer says the links were not read, never the whole link as the view.

var elements = new List<Element>();
var byKind = new Dictionary<string, int>();

// ASKED FOR, NOT KEPT AS A LIST: what a script leaves at its top is shown in the
// answer, and a list of these printed Revit's code names there (version 5).
Func<List<BuiltInCategory>> openingCategories = () => new List<BuiltInCategory>
{
    BuiltInCategory.OST_ShaftOpening,
    BuiltInCategory.OST_FloorOpening,
    BuiltInCategory.OST_SWallRectOpening,
    BuiltInCategory.OST_ArcWallRectOpening,
    BuiltInCategory.OST_RoofOpening,
    BuiltInCategory.OST_CeilingOpening,
    BuiltInCategory.OST_ColumnOpening,
    BuiltInCategory.OST_StructuralFramingOpening,
};

// VERSION 5 (row 5b-2598, issue #2433): EVERY KIND IN PLAIN WORDS. Revit hands back no
// category for some of these until the model has one, and the code's own name for it
// stood in the answer. Revit's word is used where it has one, and ours where not -
// and an element is counted under its KIND, so one kind never has two lines.
Func<BuiltInCategory, string> plainKind = category =>
    category == BuiltInCategory.OST_ShaftOpening ? "Shaft openings"
    : category == BuiltInCategory.OST_FloorOpening ? "Floor openings"
    : category == BuiltInCategory.OST_SWallRectOpening ? "Openings in straight walls"
    : category == BuiltInCategory.OST_ArcWallRectOpening ? "Openings in curved walls"
    : category == BuiltInCategory.OST_RoofOpening ? "Roof openings"
    : category == BuiltInCategory.OST_CeilingOpening ? "Ceiling openings"
    : category == BuiltInCategory.OST_ColumnOpening ? "Column openings"
    : "Openings in beams and braces";
// The names by category id are kept inside the block: at the top they were a list in
// the answer, "-2000996: Shaft Openings", seen on Revit 2024 on 2026-12-28 (UV14).
Action<BuiltInCategory, string> nameKind = null;
Func<Category, bool> isKind = null;
Func<Category, string> kindOf = null;
{
    var names = new Dictionary<string, string>();
    nameKind = (category, name) => { names[new ElementId(category).ToString()] = name; };
    isKind = category => names.ContainsKey(category.Id.ToString());
    kindOf = category => category == null ? "(no category)"
        : isKind(category) ? names[category.Id.ToString()] : category.Name ?? "(no category)";
}

// Every category starts at zero, so a kind with none is still in the report -
// no shafts at all is a finding on a building with risers in it.
foreach (var category in openingCategories())
{
    string name = null;
    try
    {
        var definition = Category.GetCategory(doc, category);
        name = definition == null ? null : definition.Name;
    }
    catch (Exception) { }
    // Two kinds Revit calls the same would be one line: ours tells them apart.
    if (string.IsNullOrEmpty(name) || name.StartsWith("OST_") || byKind.ContainsKey(name))
        name = plainKind(category);
    nameKind(category, name);
    byKind[name] = 0;
}

var collector = inViewOnly != null
    ? new FilteredElementCollector(doc, inViewOnly.Id)
    : new FilteredElementCollector(doc);

foreach (var element in collector
             .WhereElementIsNotElementType()
             .WherePasses(new ElementMulticategoryFilter(openingCategories())))
{
    if (element == null) continue;
    elements.Add(element);

    string name = "(no category)";
    try { name = kindOf(element.Category); } catch { }
    if (byKind.ContainsKey(name)) byKind[name] = byKind[name] + 1;
    else byKind[name] = 1;
}

int found = elements.Count;

// ---- D-59: which links, only when asked for --------------------------------

var linksSearched = 0;
var linkedMatches = new List<string>();
var linkedTotal = 0;
var nestedLinks = 0;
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
}

// Revit 2023 and later only - see the header. Null on 2020-2022.
var linkThroughView = inViewOnly == null ? null
    : typeof(FilteredElementCollector).GetConstructor(
        new[] { typeof(Document), typeof(ElementId), typeof(ElementId) });

// Every element one link shows, once however many placements show it: the
// whole document without a view, each placement through the view with one.
// Null when a view was asked for and this Revit cannot read a link through
// one. `unreadPlacements` counts placements the view could not read.
var unreadPlacements = 0;
Func<int, List<Element>> linkedElementsOf = i =>
{
    var gathered = new List<Element>();
    if (inViewOnly == null)
    {
        try
        {
            foreach (var element in new FilteredElementCollector(linkDocs[i])
                         .WhereElementIsNotElementType())
                if (element != null) gathered.Add(element);
        }
        catch (Exception) { }
        return gathered;
    }
    if (linkThroughView == null) return null;

    var seen = new HashSet<ElementId>();
    foreach (var placement in linkPlacements[i])
    {
        try
        {
            var through = linkThroughView.Invoke(
                new object[] { doc, inViewOnly.Id, placement.Id }) as FilteredElementCollector;
            if (through == null) { unreadPlacements++; continue; }
            foreach (var element in through.WhereElementIsNotElementType())
                if (element != null && seen.Add(element.Id)) gathered.Add(element);
        }
        catch (Exception) { unreadPlacements++; }
    }
    return gathered;
};

if (linkDocs.Count > 0 && inViewOnly != null && linkThroughView == null)
    linkBlocked = "Links NOT read: this Revit cannot read a link through a view "
        + "(2023 and later can) - ask without the view";

for (var i = 0; i < linkDocs.Count && linkBlocked.Length == 0; i++)
{
    var linked = linkDocs[i];
    unreadPlacements = 0;
    var inLink = linkedElementsOf(i) ?? new List<Element>();

    var linkByKind = new Dictionary<string, int>();
    var count = 0;
    foreach (var element in inLink)
    {
        Category category = null;
        try { category = element.Category; } catch (Exception) { }
        if (category == null) continue;

        if (!isKind(category)) continue;

        count++;
        var name = kindOf(category);
        linkByKind[name] = linkByKind.ContainsKey(name) ? linkByKind[name] + 1 : 1;
    }

    var parts = new List<string>();
    foreach (var entry in linkByKind) parts.Add(entry.Key + " " + entry.Value);

    linksSearched++;
    linkedTotal += count;
    linkedMatches.Add(string.Format("{0}: {1}{2}{3}", linked.Title, count,
        parts.Count > 0 ? " (" + string.Join(", ", parts.ToArray()) + ")" : "",
        unreadPlacements > 0
            ? string.Format(" ({0} placement(s) could not be read through this view)", unreadPlacements)
            : ""));
}

// THE ANSWER SAYS WHAT IT READ. Asked-and-found, asked-and-none-loaded and not
// asked read differently on purpose - D-59's own worked example.
if (!includeLinks)
    linkedMatches.Insert(0, "Host model only - links not read");
else if (linkBlocked.Length > 0)
    linkedMatches.Insert(0, linkBlocked);
else if (linksSearched == 0)
    linkedMatches.Insert(0, "Links asked for, NONE loaded - host only");
else
    linkedMatches.Insert(0, string.Format("{0} link(s) read: {1} match(es), NOT selected",
        linksSearched, linkedTotal));

if (includeLinks && nestedLinks > 0)
    linkedMatches.Add(string.Format("{0} link placement(s) nested inside those links were NOT "
        + "read", nestedLinks));

if (linksSearched > 0)
    linkedMatches.Add("Linked elements are counted here, never selected - the next step would "
        + "look them up in this model and could bind the wrong element");
