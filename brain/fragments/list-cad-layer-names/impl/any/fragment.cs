// NOT STANDALONE. Assumes `doc` and `cadName` are in scope; leaves `layers`,
// `layerCount`, `cadFiles`, `skippedImports` and `findings` behind.
//
// READ ONLY. Opens no transaction and needs none.
//
// WHICH LAYERS EACH CAD FILE IN THIS MODEL HOLDS - linked or imported. Revit
// keeps a placed DWG, DXF or DGN as a category named after the file, and each
// of the file's layers as a subcategory of it: the rows Visibility/Graphics >
// Imported Categories shows under the file. That list is read here, once per
// file however many times the file is placed. Nothing is drawn, traced or
// changed - turning a layer into Revit lines is EXTRACT_CAD_CURVES' job, and
// that is a change (row 158, issue #954: its survey answered this question at
// the risk of a change, so a question was handed a write).
//
// THE NAMES ARE THE FILE'S OWN, case included. They are what a layer list
// typed back to Revit has to match.
//
// cadName narrows it to one file by its name or the start of it; empty reads
// every CAD file placed in this model.
//
// AN IMPORT WHOSE CATEGORY REVIT WILL NOT GIVE is counted in
// `skippedImports`, never read as a file with no layers (D-64).

var lines = new List<string>();
var layerCount = 0;
var cadFiles = 0;
var skippedImports = 0;
var findings = new List<string>();

var wanted = (cadName ?? "").Trim();
var placedAtAll = 0;
var allNames = new List<string>();

// One entry per file category, in the order first met.
var fileCategories = new List<Category>();
var placedCount = new List<int>();
var linkedCount = new List<int>();
var viewOnlyCount = new List<int>();

foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(ImportInstance)))
{
    var import = element as ImportInstance;
    if (import == null) continue;
    placedAtAll++;

    Category category = null;
    try { category = import.Category; } catch (Exception) { category = null; }
    if (category == null || string.IsNullOrEmpty(category.Name))
    {
        skippedImports++;
        continue;
    }
    if (!allNames.Contains(category.Name)) allNames.Add(category.Name);
    if (wanted != "" && !category.Name.StartsWith(wanted, StringComparison.OrdinalIgnoreCase)) continue;

    var at = -1;
    for (var i = 0; i < fileCategories.Count; i++)
        if (fileCategories[i].Id == category.Id) { at = i; break; }
    if (at < 0)
    {
        fileCategories.Add(category);
        placedCount.Add(0);
        linkedCount.Add(0);
        viewOnlyCount.Add(0);
        at = fileCategories.Count - 1;
    }
    placedCount[at]++;
    try { if (import.IsLinked) linkedCount[at]++; } catch (Exception) { }
    try { if (import.ViewSpecific) viewOnlyCount[at]++; } catch (Exception) { }
}

for (var i = 0; i < fileCategories.Count; i++)
{
    var file = fileCategories[i];
    var names = new List<string>();
    var unreadableLayers = false;
    try
    {
        if (file.SubCategories != null)
        {
            foreach (Category sub in file.SubCategories)
            {
                if (sub != null && !string.IsNullOrEmpty(sub.Name)) names.Add(sub.Name);
            }
        }
    }
    catch (Exception) { unreadableLayers = true; }
    names.Sort(StringComparer.Ordinal);

    string how;
    if (linkedCount[i] == placedCount[i]) how = "linked";
    else if (linkedCount[i] == 0) how = "imported";
    else how = "linked " + linkedCount[i] + ", imported " + (placedCount[i] - linkedCount[i]);
    var where = viewOnlyCount[i] == placedCount[i] ? ", current view only"
        : viewOnlyCount[i] == 0 ? "" : ", " + viewOnlyCount[i] + " in one view only";

    string list;
    if (unreadableLayers) list = "its layers could not be read";
    else if (names.Count == 0) list = "no layers";
    else list = names.Count + " layer(s): " + string.Join(", ", names.ToArray());

    lines.Add(string.Format("{0} ({1}, placed {2} time(s){3}) - {4}",
        file.Name, how, placedCount[i], where, list));
    layerCount += names.Count;
    if (unreadableLayers) skippedImports++;
}
cadFiles = fileCategories.Count;
var layers = string.Join("\n", lines.ToArray());

if (placedAtAll == 0)
{
    findings.Add("This model holds no CAD file, linked or imported, so there are no layers to list. "
        + "Insert > Link CAD or Import CAD places one.");
}
else if (cadFiles == 0 && wanted != "")
{
    findings.Add(string.Format("No CAD file called or starting with '{0}' is placed in this model. "
        + "The CAD files placed are: {1}", wanted,
        allNames.Count == 0 ? "(none Revit would name)" : string.Join(", ", allNames.ToArray())));
}
else
{
    findings.Add(string.Format("{0} CAD file(s), {1} layer(s) between them. Layer names are exactly as the "
        + "file spells them, case included.", cadFiles, layerCount));
}
if (skippedImports > 0)
{
    findings.Add(string.Format("{0} placed CAD file(s) or layer list(s) Revit would not give were passed over - "
        + "not counted as having no layers.", skippedImports));
}
