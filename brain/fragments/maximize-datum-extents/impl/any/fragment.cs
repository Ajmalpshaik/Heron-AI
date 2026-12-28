// NOT STANDALONE. Assumes `doc` and `elements` are in scope, and leaves
// `maximized`, `lengthsAfter`, `unchanged`, `hiddenByViewExtent`, `notADatum`,
// `notMaximized`, `refused` and `findings` behind.
//
// VERSION 2 (2026-12-28, row 5b-2692) - a wall handed in said nothing at all.
// `refused` is now the SENTENCE why nothing was done, empty when a datum was
// stretched or already reached the extent; the ids Revit would not maximize,
// which `refused` held before, are `notMaximized`.
//
// VERSION 3 (2026-12-28, rows 5b-2696 and 5b-2509) - A DATUM ALREADY AT THE EXTENT IS NOT
// A CHANGE. The asking is made in a step of its own; when every datum reads as it did
// before, that step is rolled back and the answer is NOTHING CHANGED. A level counted as
// stretched whatever it did: it is compared now where an elevation or a section shows it.
// Each datum Revit would not maximize has its own reason, not only the last one's.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). A grid set, one undo.
//
// THE MEASURE-IT-YOURSELF ROUTE IS A TRAP TWICE OVER.
//
// Setting a grid's curve is refused with "the curve is unbound or not
// coincident with the original" - and it is refused when the grid is handed
// back its own curve, untouched. So that message is not about your geometry,
// and there is no version of the maths that satisfies it. Revit's own maximize
// call is the one that works.
//
// And a whole-model bounding box is not the building: sheets carry a nominal
// box in model space and cameras sit outside, so grids extended to it come out
// half as long again as anything real. Nothing here measures the model.
//
// LENGTH IS READ THROUGH THE GRID TYPE, NOT THE DATUM TYPE.
//
// Only a grid has a curve. A level is a horizontal plane and has none, so
// asking the shared type for one does not fail at runtime - it fails to
// COMPILE, which is how a fragment that was verified against a real model can
// still stop building on every release.

int maximized = 0;
var lengthsAfter = new Dictionary<ElementId, double>();
var unchanged = new List<ElementId>();
var hiddenByViewExtent = new List<ElementId>();
var notADatum = new List<ElementId>();
var notMaximized = new List<ElementId>();
var refused = "";
var findings = new List<string>();

{   // VERSION 3: what follows is working, in feet, and is not left for the answer to print.
var notDatumNames = new List<string>();

Func<DatumPlane, double> lengthOf = datum =>
{
    var grid = datum as Grid;
    if (grid == null) return 0;
    try
    {
        var curve = grid.Curve;
        return curve != null && curve.IsBound ? curve.Length : 0;
    }
    catch { return 0; }
};

// The views that can override an end. Templates cannot show anything, so they
// are left out; a view with no id-bearing crop still answers the question.
var views = new FilteredElementCollector(doc)
    .OfClass(typeof(View))
    .Cast<View>()
    .Where(v => !v.IsTemplate)
    .ToList();

// VERSION 3: where a datum reaches, read the ways Revit gives it: a grid's own line, and
// its model extent in each elevation and section that shows it - a grid can be too short
// in HEIGHT with its line at full length, and a level shows nowhere else.
var upright = views.Where(v => v.ViewType == ViewType.Elevation || v.ViewType == ViewType.Section).ToList();
Func<XYZ, string> at = p => p.X.ToString("F6") + "," + p.Y.ToString("F6") + "," + p.Z.ToString("F6");
Func<DatumPlane, KeyValuePair<int, string>> reachOf = datum =>
{
    var parts = new List<string>();
    var seenIn = 0;
    var grid = datum as Grid;
    if (grid != null)
    {
        try { if (grid.Curve != null && grid.Curve.IsBound) parts.Add(at(grid.Curve.GetEndPoint(0)) + ";" + at(grid.Curve.GetEndPoint(1))); }
        catch { }
    }
    foreach (var view in upright)
    {
        try
        {
            foreach (var curve in datum.GetCurvesInView(DatumExtentType.Model, view))
            {
                if (curve == null || !curve.IsBound) continue;
                parts.Add(view.Id + ":" + at(curve.GetEndPoint(0)) + ";" + at(curve.GetEndPoint(1)));
                seenIn++;
            }
        }
        catch { }   // this view does not show it
    }
    return new KeyValuePair<int, string>(seenIn, string.Join("|", parts));
};

var asked = new List<DatumPlane>();
var reachBefore = new Dictionary<ElementId, string>();
var notChecked = new List<string>();
var whyNot = new List<string>();
using (var attempt = new SubTransaction(doc))
{
attempt.Start();
foreach (var element in elements)
{
    var datum = element as DatumPlane;
    if (datum == null || !(datum is Grid || datum is Level))
    {
        if (element != null)
        {
            notADatum.Add(element.Id);
            notDatumNames.Add((element.Category == null ? element.GetType().Name : element.Category.Name)
                + " " + element.Id);
        }
        continue;
    }

    if (reachBefore.ContainsKey(datum.Id)) continue;   // handed in twice
    reachBefore[datum.Id] = reachOf(datum).Value;

    try { datum.Maximize3DExtents(); }
    catch (Exception ex)
    {
        notMaximized.Add(datum.Id);
        whyNot.Add("id " + datum.Id + " - " + (ex.Message ?? "").Split('\n')[0].Trim().TrimEnd('.'));
        continue;
    }
    asked.Add(datum);
}
if (asked.Count > 0) doc.Regenerate();

foreach (var datum in asked)
{
    double after = lengthOf(datum);
    lengthsAfter[datum.Id] = after;
    var reach = reachOf(datum);

    // A datum that was already at the extent is not a change. Counting it would
    // report every grid maximized on a set where nothing moved.
    if (reach.Value != reachBefore[datum.Id]) maximized++;
    else if (reach.Key > 0) unchanged.Add(datum.Id);
    else
    {
        // No elevation or section shows it, so its height - and all of a level - was not seen.
        notChecked.Add(datum.Id.ToString());
        if (datum is Grid) unchanged.Add(datum.Id); else maximized++;
    }

    // Where an end was dragged short in a view, that view keeps its own
    // extent and the change will not appear there. That is the report anybody
    // looking at that view needs, because on screen this looks like nothing
    // happened.
    bool overridden = false;
    foreach (var view in views)
    {
        try
        {
            if (datum.GetDatumExtentTypeInView(DatumEnds.End0, view) == DatumExtentType.ViewSpecific ||
                datum.GetDatumExtentTypeInView(DatumEnds.End1, view) == DatumExtentType.ViewSpecific)
            {
                overridden = true;
                break;
            }
        }
        catch { }
    }
    if (overridden) hiddenByViewExtent.Add(datum.Id);
}
// Every one already there: the asking is taken back, so Revit counts no change.
if (maximized == 0 && notChecked.Count == 0) attempt.RollBack();
else attempt.Commit();
}

var others = notDatumNames.Count == 0 ? "" : string.Format("{0} element(s) given are not a grid or a level: "
    + "{1}{2}", notDatumNames.Count, string.Join(", ", notDatumNames.Take(10)),
    notDatumNames.Count > 10 ? ", ..." : "");
var would = notMaximized.Count == 0 ? "" : string.Format("Revit would not maximize {0} datum(s): {1}",
    notMaximized.Count, string.Join("; ", whyNot.Take(10)) + (whyNot.Count > 10 ? "; and " + (whyNot.Count - 10) + " more" : ""));

if (maximized == 0 && unchanged.Count == 0)
{
    refused = would.Length > 0 ? "Nothing was changed. " + would + (others.Length > 0 ? ". " + others : "")
        : others.Length > 0 ? "Nothing was changed - select grids or levels. " + others
        : "Nothing was changed: no grid or level was handed in";
    findings.Add(refused);
}
else
{
    findings.Add(string.Format("{0} datum(s) stretched to the model's extent{1}", maximized,
        unchanged.Count > 0 ? string.Format("; {0} already reached it", unchanged.Count) : ""));
    if (notChecked.Count > 0) findings.Add(string.Format("{0} datum(s) show in no elevation or section, so whether "
        + "their height, or a level's own extent, changed was NOT READ: id {1}{2}", notChecked.Count,
        string.Join(", ", notChecked.Take(10)), notChecked.Count > 10 ? ", ..." : ""));
    if (would.Length > 0) findings.Add(would);
    if (others.Length > 0) findings.Add(others);
}
}
