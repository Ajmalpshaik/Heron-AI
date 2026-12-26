// NOT STANDALONE. Assumes `doc` and `elements` are in scope; leaves `inViews`,
// `onSheets`, `nowhere`, `viewsNotRead` and `findings` behind.
//
// VERSION 2 (2026-12-26, row 5b-2342, issue #2122) - A VIEW THAT WOULD NOT
// ANSWER IS SAID. Version 1 passed over it in silence, so an element shown only
// there came back in `nowhere`, which is the safe-to-delete answer. The view is
// now in `viewsNotRead`, and `findings` says the answer may be short.
//
// READ ONLY. Opens no transaction and needs none.
//
// ONE COLLECTOR PASS PER VIEW, AND THERE IS NO CHEAPER TRUE ANSWER. Revit
// keeps no reverse index from element to view, so the only way to know is to
// ask each view what it contains. The cost is real and it is the reason this
// is a deliberate check rather than something to call in a loop.
//
// EVERY VIEW IS ASKED ONCE and the answer reused for all the elements, rather
// than a pass per element per view. That is the difference between a check
// somebody runs and one they abandon.
//
// TEMPLATES AND UNPRINTABLE VIEWS ARE SKIPPED. A template contains nothing and
// a schedule or legend is not where an element is "shown" in the sense the
// question means.
//
// THE SHEET ANSWER IS THE ONE THAT MATTERS. A view nobody placed can be
// changed freely; a view on a sheet is a drawing somebody will receive. The
// viewports are read once and mapped view -> sheet, so the sheet answer costs
// nothing extra.

var inViews = new Dictionary<ElementId, ICollection<ElementId>>();
var onSheets = new Dictionary<ElementId, ICollection<ElementId>>();
var nowhere = new List<ElementId>();
var viewsNotRead = new List<ElementId>();
var findings = new List<string>();
var notReadNames = new List<string>();

var wanted = new HashSet<ElementId>();
foreach (var element in elements)
{
    if (element != null) wanted.Add(element.Id);
}

// view -> sheet, read once.
var sheetOf = new Dictionary<ElementId, ElementId>();
foreach (var viewport in new FilteredElementCollector(doc)
             .OfClass(typeof(Viewport)).Cast<Viewport>())
{
    if (!sheetOf.ContainsKey(viewport.ViewId)) sheetOf[viewport.ViewId] = viewport.SheetId;
}

foreach (var view in new FilteredElementCollector(doc)
             .OfClass(typeof(View)).Cast<View>())
{
    if (view.IsTemplate) continue;
    if (!view.CanBePrinted) continue;

    ICollection<ElementId> contains;
    try
    {
        // A view that draws no elements - Revit's own answer to that - shows
        // none, and is not one that would not answer.
        if (!FilteredElementCollector.IsViewValidForElementIteration(doc, view.Id)) continue;
        contains = new FilteredElementCollector(doc, view.Id).ToElementIds();
    }
    catch (Exception)
    {
        // Some views refuse a collector. Skipped rather than abandoning the
        // whole sweep - and said, because the answer is incomplete by it.
        viewsNotRead.Add(view.Id);
        notReadNames.Add("'" + view.Name + "' (" + view.ViewType + ", id " + view.Id + ")");
        continue;
    }

    foreach (var id in contains)
    {
        if (!wanted.Contains(id)) continue;

        if (!inViews.ContainsKey(id)) inViews[id] = new List<ElementId>();
        inViews[id].Add(view.Id);

        ElementId sheet;
        if (!sheetOf.TryGetValue(view.Id, out sheet)) continue;

        if (!onSheets.ContainsKey(id)) onSheets[id] = new List<ElementId>();
        if (!onSheets[id].Contains(sheet)) onSheets[id].Add(sheet);
    }
}

foreach (var id in wanted)
{
    if (!inViews.ContainsKey(id)) nowhere.Add(id);
}

if (viewsNotRead.Count > 0)
{
    findings.Add(viewsNotRead.Count + " view(s) would NOT say what they show: "
        + string.Join(", ", notReadNames.Take(20).ToArray())
        + (viewsNotRead.Count > 20 ? " and " + (viewsNotRead.Count - 20) + " more" : "")
        + ". An element may be shown there too - look at them before you change or delete it.");
    // Not in `nowhere`: that is the list somebody deletes from.
    if (nowhere.Count > 0)
        findings.Add(nowhere.Count + " element(s) are in no view that WAS read - that is not \"shown nowhere\", so "
            + "they are not in `nowhere`: "
            + string.Join(", ", nowhere.Take(50).Select(id => id.ToString()).ToArray())
            + (nowhere.Count > 50 ? " and " + (nowhere.Count - 50) + " more" : "") + ".");
    nowhere.Clear();
}
