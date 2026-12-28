// NOT STANDALONE. Assumes `doc` and `elements` are in scope, and leaves
// `maximized`, `lengthsAfter`, `unchanged`, `hiddenByViewExtent`, `notADatum`,
// `notMaximized`, `refused` and `findings` behind.
//
// VERSION 2 (2026-12-28, row 5b-2692) - a wall handed in said nothing at all.
// `refused` is now the SENTENCE why nothing was done, empty when a datum was
// stretched or already reached the extent; the ids Revit would not maximize,
// which `refused` held before, are `notMaximized`.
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
var notDatumNames = new List<string>();
var revitSaid = "";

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

    double before = lengthOf(datum);

    try { datum.Maximize3DExtents(); }
    catch (Exception ex) { notMaximized.Add(datum.Id); revitSaid = ex.Message; continue; }

    double after = lengthOf(datum);
    lengthsAfter[datum.Id] = after;

    // A grid that was already at the extent is not a change. Counting it would
    // report every grid maximized on a set where nothing moved.
    if (datum is Grid && Math.Abs(after - before) < 1e-6) unchanged.Add(datum.Id);
    else maximized++;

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

var others = notDatumNames.Count == 0 ? "" : string.Format("{0} element(s) given are not a grid or a level: "
    + "{1}{2}", notDatumNames.Count, string.Join(", ", notDatumNames.Take(10)),
    notDatumNames.Count > 10 ? ", ..." : "");
var would = notMaximized.Count == 0 ? "" : string.Format("Revit would not maximize {0} datum(s): {1}",
    notMaximized.Count, revitSaid);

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
    if (would.Length > 0) findings.Add(would);
    if (others.Length > 0) findings.Add(others);
}
