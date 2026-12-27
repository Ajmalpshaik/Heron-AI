// NOT STANDALONE. Assumes `doc` is in scope; leaves `organization`,
// `hiddenByFilter`, `unresolvedItems` and `findings` behind.
//
// VERSION 2 (2026-11-24, D-64, row 5b-1909, work-note item WN-7 of issue
// #1005) - A VIEW OR SHEET WHOSE PLACE IN THE BROWSER WILL NOT READ IS
// COUNTED. Version 1 read a filter test that threw as "shown", and passed over
// one whose folders would not read without a word, so "Every view and sheet
// shows in the Project Browser" could be said of views it never read.
// `unresolvedItems` carries the count every time, in neither the hidden nor
// the shown count; the sentence naming it is added only when it is above 0, so
// every other answer reads as version 1's.
//
// VERSION 3 (2026-12-21) - THE PARAMETER PATH ON REVIT 2026 AND LATER, AND THE
// SORT PARAMETER BY NAME. From 2026 Revit marks FolderItemInfo.ElementId and
// BrowserOrganization.SortingParameterId for removal and gives a PATH instead:
// parameter ids to follow - each one but the last points at another element,
// and the last is the one grouped or sorted by. 2026 and later follow the path;
// 2020 to 2025 read the one id as before. And the sort parameter is looked for
// on every item, not on the first alone: the first view may not carry it, and
// then version 2 printed "sorted by (parameter -1005166)".
//
// VERSION 4 (2026-12-27, row 5b-2439) - A PARAMETER'S NUMBER IS NEVER PRINTED FOR
// ITS NAME. "folders Discipline or (parameter -1005163)" came of one item that
// carries the parameter and one that does not.
//
// READ ONLY. Opens no transaction and needs none.
//
// HOW THE PROJECT BROWSER IS ORGANISED, for views and for sheets: the
// organisation in use, the parameters its folders group by (in order, outer
// first), what it sorts by and which way, and how many views and sheets its
// filter hides from the browser altogether.
//
// THE GROUPING IS READ OFF REAL ITEMS. The API gives no list of an
// organisation's grouping rules; it gives, for one view or sheet, the folders
// it sits in. So the folder path of every view is read, and the parameter of
// each folder level is named from the item's own parameters - matched by id,
// never built from a number.
//
// A VIEW THE FILTER HIDES IS THE FINDING: it exists, it may be on a sheet, and
// nobody can find it in the browser.

var lines = new List<string>();
var findings = new List<string>();
var hiddenByFilter = 0;
// VERSION 2 (D-64): views and sheets whose filter test or folders would not read.
var unresolvedItems = 0;

// "" when the item does not carry it.
Func<Element, ElementId, string> parameterName = (item, id) =>
{
    try
    {
        foreach (Parameter p in item.Parameters)
            if (p.Id == id) return p.Definition == null ? "" : p.Definition.Name;
    }
    catch { }
    return "";
};

// VERSION 4: a parameter NO item carries - a project or shared one is named by
// its own element, a built-in by Revit's label for it. "" when Revit gives no
// name; its number is never printed for one. Asked last, and only then: a label
// can differ from the name an item gives, and both would read as two folders.
Func<ElementId, string> nameWithoutItem = id =>
{
    try
    {
        var own = doc.GetElement(id) as ParameterElement;
        if (own != null) return own.Name ?? "";
    }
    catch { }
    try
    {
#if REVIT2024_OR_GREATER
        return LabelUtils.GetLabelFor((BuiltInParameter)id.Value) ?? "";
#else
        return LabelUtils.GetLabelFor((BuiltInParameter)id.IntegerValue) ?? "";
#endif
    }
    catch { }
    return "";
};
var noName = "(a parameter Revit gives no name for)";

// VERSION 3: a path of parameter ids, followed from the item. "" when the item
// does not lead to the last one.
Func<Element, IList<ElementId>, string> pathName = (item, path) =>
{
    if (path == null || path.Count == 0) return "";
    var at = item;
    var through = new List<string>();
    for (var i = 0; i + 1 < path.Count; i++)
    {
        Parameter reference = null;
        foreach (Parameter p in at.Parameters) if (p.Id == path[i]) { reference = p; break; }
        if (reference == null || reference.StorageType != StorageType.ElementId) return "";
        through.Add(reference.Definition == null ? "(unnamed)" : reference.Definition.Name);
        var next = doc.GetElement(reference.AsElementId());
        if (next == null) return "";
        at = next;
    }
    var last = parameterName(at, path[path.Count - 1]);
    return through.Count == 0 || last == "" ? last : last + " (through " + string.Join(", ", through) + ")";
};

// The parameter one folder level groups by, and the one an organisation sorts by.
Func<FolderItemInfo, IList<ElementId>> folderPath = folder =>
{
#if REVIT2026_OR_GREATER
    return folder.GetGroupingParameterIdPath();
#else
    return new List<ElementId> { folder.ElementId };
#endif
};
Func<BrowserOrganization, IList<ElementId>> sortPath = organization =>
{
#if REVIT2026_OR_GREATER
    return organization.GetSortingParameterIdPath();
#else
    return organization.SortingParameterId == ElementId.InvalidElementId
        ? new List<ElementId>() : new List<ElementId> { organization.SortingParameterId };
#endif
};

Action<BrowserOrganization, IEnumerable<Element>, string> describe = (organization, items, kind) =>
{
    if (organization == null)
    {
        lines.Add(kind + ": no browser organisation could be read.");
        return;
    }
    // VERSION 4: each level's parameters by id, and one name for each - the first
    // an item gives.
    var levels = new List<List<string>>();
    var named = new Dictionary<string, string>();
    var lastId = new Dictionary<string, ElementId>();
    var hidden = 0;
    var read = 0;
    foreach (var item in items)
    {
        bool shown = true;
        try { shown = organization.AreFiltersSatisfied(item.Id); } catch { unresolvedItems++; continue; }
        if (!shown) { hidden++; continue; }
        IList<FolderItemInfo> path = null;
        try { path = organization.GetFolderItems(item.Id); } catch { }
        if (path == null) { unresolvedItems++; continue; }
        read++;
        for (var i = 0; i < path.Count; i++)
        {
            if (i >= levels.Count) levels.Add(new List<string>());
            try
            {
                var ids = folderPath(path[i]);
                if (ids == null || ids.Count == 0) continue;
                var key = string.Join("/", ids.Select(id => id.ToString()));
                if (!levels[i].Contains(key)) levels[i].Add(key);
                if (named.ContainsKey(key)) continue;
                lastId[key] = ids[ids.Count - 1];
                var name = pathName(item, ids);
                if (name.Length > 0) named[key] = name;
            }
            catch { }
        }
    }
    foreach (var key in lastId.Keys)
        if (!named.ContainsKey(key)) named[key] = nameWithoutItem(lastId[key]);
    Func<List<string>, string> levelName = keys =>
    {
        var names = keys.Where(key => named.ContainsKey(key) && named[key].Length > 0)
            .Select(key => named[key]).Distinct().ToList();
        return names.Count == 0 ? noName : string.Join(" or ", names);
    };
    hiddenByFilter += hidden;

    var sortBy = "(none)";
    try
    {
        var sorting = sortPath(organization);
        if (sorting != null && sorting.Count > 0 && sorting[sorting.Count - 1] != ElementId.InvalidElementId)
        {
            // VERSION 3: the first item that names it, not the first item.
            sortBy = "";
            foreach (var item in items)
            {
                var name = pathName(item, sorting);
                if (name.Length == 0) continue;
                sortBy = name;
                break;
            }
            if (sortBy == "") sortBy = nameWithoutItem(sorting[sorting.Count - 1]);
        }
    }
    catch { }
    if (sortBy == "") sortBy = noName;
    var order = "";
    try { order = organization.SortingOrder.ToString(); } catch { }

    lines.Add(kind + ": organised by \"" + organization.Name + "\" | folders "
        + (levels.Count == 0 ? "(none - a flat list)" : string.Join(" > ", levels.Select(levelName)))
        + " | sorted by " + sortBy + (order == "" ? "" : " " + order)
        + " | " + hidden + " hidden by its filter, " + read + " shown");
};

var views = new List<Element>();
foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(View)))
{
    var v = element as View;
    if (v == null || v.IsTemplate || v is ViewSheet) continue;
    if (v.ViewType == ViewType.ProjectBrowser || v.ViewType == ViewType.SystemBrowser || v.ViewType == ViewType.Internal) continue;
    views.Add(v);
}
var sheets = new List<Element>();
foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(ViewSheet))) sheets.Add(element);

BrowserOrganization forViews = null, forSheets = null;
try { forViews = BrowserOrganization.GetCurrentBrowserOrganizationForViews(doc); } catch { }
try { forSheets = BrowserOrganization.GetCurrentBrowserOrganizationForSheets(doc); } catch { }
describe(forViews, views, "Views");
describe(forSheets, sheets, "Sheets");

var organization = string.Join("\n", lines);
// VERSION 2 (D-64): "every view and sheet shows" only when every one was read.
findings.Add(hiddenByFilter == 0 && unresolvedItems == 0
    ? "Every view and sheet shows in the Project Browser."
    : hiddenByFilter == 0
    ? "No view or sheet that was read is hidden from the Project Browser by its organisation's filter."
    : hiddenByFilter + " view(s) or sheet(s) are hidden from the Project Browser by its organisation's filter.");
// VERSION 2 (D-64): said only when a view or sheet was passed over.
if (unresolvedItems > 0)
    findings.Add(unresolvedItems + " view(s) or sheet(s) would not say whether the organisation's filter hides "
        + "them, or which folder they sit in, so they are in neither the hidden nor the shown count.");
