// NOT STANDALONE. Assumes `doc`, `cadName` and `layerNames` are in scope;
// leaves `layers`, `layerCount`, `segments`, `segmentCount`, `cadFiles`,
// `skippedImports` and `findings` behind.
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
//
// VERSION 2 (row 5b-2132, issue #954): with `layerNames` given, the line
// segments on those layers are listed too - each one's file, layer and two
// ends in millimetres where it sits in this model, the first 200. The same
// walk EXTRACT_CAD_CURVES' listOnly mode makes, here inside a read, so the
// request to read them is not handed a write. Layer names match exactly, case
// included - a CAD layer is whatever the other office typed. Polylines count
// as their straight pieces; arcs by their two ends; splines and ellipses are
// counted and never approximated. A placed file is walked once per placement:
// the same file placed twice is two sets of lines in two places.
//
// VERSION 3 (2026-12-21) - A FULL CIRCLE HAS NO ENDS. Version 2 asked every
// arc for its two ends and Revit throws on a circle, so one CAD circle on a
// layer named ended the read. A circle is now listed by its centre and radius.
// Blocks are counted and said: what is inside one is not read here, so a layer
// drawn only in blocks no longer reads as an empty layer with no reason given.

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
var matchedImports = new List<ImportInstance>();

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
    matchedImports.Add(import);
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

// VERSION 2: the line segments on the layers named.
var wantedLayers = new List<string>();
if (layerNames != null)
{
    foreach (var name in layerNames)
    {
        var trimmed = (name ?? "").Trim();
        if (trimmed.Length == 0) continue;
        if (string.Equals(trimmed, "none", StringComparison.OrdinalIgnoreCase)) continue;
        if (!wantedLayers.Contains(trimmed)) wantedLayers.Add(trimmed);
    }
}
var segmentLines = new List<string>();
var segmentCount = 0;
var layersSeen = new List<string>();
var curvedSkipped = 0;
var unreadableGeometry = 0;
var blocksNotRead = 0;   // VERSION 3
var invariant = System.Globalization.CultureInfo.InvariantCulture;
Func<XYZ, string> mm = p => "(" + Math.Round(p.X * 304.8).ToString(invariant) + ", "
    + Math.Round(p.Y * 304.8).ToString(invariant) + ", " + Math.Round(p.Z * 304.8).ToString(invariant) + ")";

if (wantedLayers.Count > 0)
{
    foreach (var import in matchedImports)
    {
        GeometryElement geometry = null;
        try { geometry = import.get_Geometry(new Options()); } catch (Exception) { geometry = null; }
        if (geometry == null) { unreadableGeometry++; continue; }
        var fileName = import.Category != null ? import.Category.Name : "(unnamed CAD file)";

        foreach (GeometryObject top in geometry)
        {
            var nested = top as GeometryInstance;
            if (nested == null) continue;

            // GetInstanceGeometry, not GetSymbolGeometry: the placement is
            // applied, so the ends are where the linework sits in this model.
            foreach (GeometryObject item in nested.GetInstanceGeometry())
            {
                if (item is GeometryInstance) { blocksNotRead++; continue; }

                var style = doc.GetElement(item.GraphicsStyleId) as GraphicsStyle;
                if (style == null || style.GraphicsStyleCategory == null) continue;
                var layer = style.GraphicsStyleCategory.Name;
                if (!wantedLayers.Contains(layer)) continue;
                if (!layersSeen.Contains(layer)) layersSeen.Add(layer);

                var ends = new List<XYZ[]>();
                if (item is Line || item is Arc)
                {
                    var curve = (Curve)item;
                    var circle = curve.IsBound ? null : curve as Arc;
                    if (circle != null)
                    {
                        segmentCount++;
                        if (segmentLines.Count < 200)
                            segmentLines.Add(fileName + " | " + layer + ": circle, centre " + mm(circle.Center)
                                + ", radius " + Math.Round(circle.Radius * 304.8).ToString(invariant));
                        continue;
                    }
                    if (!curve.IsBound) { curvedSkipped++; continue; }
                    ends.Add(new[] { curve.GetEndPoint(0), curve.GetEndPoint(1) });
                }
                else if (item is PolyLine)
                {
                    var points = ((PolyLine)item).GetCoordinates();
                    for (var k = 0; k < points.Count - 1; k++)
                        if (points[k].DistanceTo(points[k + 1]) > 1e-6)
                            ends.Add(new[] { points[k], points[k + 1] });
                }
                else if (item is Curve)
                {
                    curvedSkipped++;   // spline or ellipse - counted, never approximated
                    continue;
                }

                foreach (var pair in ends)
                {
                    segmentCount++;
                    if (segmentLines.Count < 200)
                        segmentLines.Add(fileName + " | " + layer + ": " + mm(pair[0]) + " to " + mm(pair[1]));
                }
            }
        }
    }
}
var segments = string.Join("\n", segmentLines.ToArray());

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
if (wantedLayers.Count > 0 && cadFiles > 0)
{
    findings.Add(string.Format("{0} line segment(s) on the layer(s) named, ends in millimetres in this model's "
        + "coordinates{1}. Nothing was drawn or changed.", segmentCount,
        segmentCount > segmentLines.Count ? " - the first " + segmentLines.Count + " listed" : ""));
    foreach (var name in wantedLayers)
    {
        if (!layersSeen.Contains(name))
            findings.Add(string.Format("No line on a layer called '{0}' in the CAD file(s) read. Layer names "
                + "match exactly, case included - take one from the layer list above.", name));
    }
    if (curvedSkipped > 0)
        findings.Add(string.Format("{0} spline, ellipse or endless line object(s) on those layers were counted and not listed - "
            + "they have no straight ends to give.", curvedSkipped));
    if (blocksNotRead > 0)
        findings.Add(string.Format("{0} block(s) in the drawing were NOT read, so what is drawn inside them is in "
            + "none of these counts. Explode them in the CAD file if that linework is wanted.", blocksNotRead));
    if (unreadableGeometry > 0)
        findings.Add(string.Format("{0} placed CAD file(s) whose linework Revit would not give were passed over - "
            + "not counted as having no lines.", unreadableGeometry));
}
if (skippedImports > 0)
{
    findings.Add(string.Format("{0} placed CAD file(s) or layer list(s) Revit would not give were passed over - "
        + "not counted as having no layers.", skippedImports));
}
