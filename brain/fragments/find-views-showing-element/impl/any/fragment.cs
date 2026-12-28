// NOT STANDALONE. Assumes `doc`, `elements` and `timeLimitSeconds` are in scope;
// leaves `inViews`, `onSheets`, `nowhere`, `viewsNotRead`, `viewsNotAsked` and
// `findings` behind.
//
// VERSION 4 (2026-12-28, FRAGMENT-ISSUES row 5b-2819) - THE VIEWS ARE SAID BY NAME.
// Version 3 answered for one floor with 35 ids and not one view's name. `findings`
// has a line for each element: its views by name and kind, the ones on a sheet
// first, and its sheets by number and name. A long list is cut and the rest
// counted. Its own working lists are inside braces, which keeps them out of the
// reply.
//
// VERSION 3 (2026-12-27, FRAGMENT-ISSUES row 5b-2524) - IT STOPS ITSELF IN TIME,
// AND ASKS FEWER VIEWS. Revit draws a view the first time it is asked what is in
// it, and that is the whole cost: 29.8 s on one of its own samples, 0.4 s when
// asked again (Revit 2024). Heron stops a read at 50 seconds and it hands back
// NOTHING, which is what a real project got. So:
//   - the clock is looked at between views, and once `timeLimitSeconds` has
//     passed no further view is asked. Those left are in `viewsNotAsked` and
//     named in `findings`. The first view is always asked.
//   - the views on a sheet are asked FIRST: that is the answer that matters, so
//     it is the one a short answer is most likely to have whole.
//   - a sheet, a legend and a drafting view show nothing of the model itself, so
//     they are asked only when something wanted could be on one: anything that
//     belongs to a view, or is not of a model category. A model thing on a sheet
//     is there through a view, and that view is asked.
//   - a legend can be on many sheets, and every one is given. Version 2 kept
//     the first.
// 35 seconds, not 50: Heron's 50 are counted from before the script is compiled
// (up to 8 s, the first time), and the view being asked when the time passes
// still has to answer. Environment.TickCount, not Stopwatch, for the reason
// written in REPORT_MODEL_GEOMETRY.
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
// viewports are read once and mapped view -> sheets, so the sheet answer costs
// nothing extra.

// The clock starts first, so the limit counts everything this read does. Milliseconds
// since then, unchecked so TickCount's wrap cannot turn it negative. The braces keep
// the clock's own number out of the reply.
Func<long> elapsedMs;
{
    var started = Environment.TickCount;
    elapsedMs = () => (long)unchecked((uint)(Environment.TickCount - started));
}
const int FewestSeconds = 5;
const int MostSeconds = 3600;
if (timeLimitSeconds < FewestSeconds || timeLimitSeconds > MostSeconds)
    throw new InvalidOperationException(string.Format("timeLimitSeconds {0} is outside {1} to {2} seconds, so "
        + "NOTHING was read. Left out it is 35. More than about 40 is of use only when Heron's own wait, "
        + "revit.operationTimeoutSeconds in heron.config, was made longer than 60",
        timeLimitSeconds, FewestSeconds, MostSeconds));

var inViews = new Dictionary<ElementId, ICollection<ElementId>>();
var onSheets = new Dictionary<ElementId, ICollection<ElementId>>();
var nowhere = new List<ElementId>();
var viewsNotRead = new List<ElementId>();
var viewsNotAsked = new List<ElementId>();
var findings = new List<string>();

// The braces keep the working lists out of the reply (version 4).
{
    var notReadNames = new List<string>();

    var wanted = new HashSet<ElementId>();
    // Could any of them be on a sheet, a legend or a drafting view itself? Only when
    // not sure of the opposite.
    var modelOnly = true;
    foreach (var element in elements)
    {
        if (element == null) continue;
        wanted.Add(element.Id);
        var category = element.Category;
        if (category == null || category.CategoryType != CategoryType.Model || element is Viewport
            || element.OwnerViewId == null || element.OwnerViewId != ElementId.InvalidElementId) modelOnly = false;
    }

    // view -> its sheets, read once.
    var sheetsOf = new Dictionary<ElementId, List<ElementId>>();
    foreach (var viewport in new FilteredElementCollector(doc)
                 .OfClass(typeof(Viewport)).Cast<Viewport>())
    {
        if (!sheetsOf.ContainsKey(viewport.ViewId)) sheetsOf[viewport.ViewId] = new List<ElementId>();
        sheetsOf[viewport.ViewId].Add(viewport.SheetId);
    }

    var toAsk = new List<View>();
    foreach (var view in new FilteredElementCollector(doc)
                 .OfClass(typeof(View)).Cast<View>())
    {
        if (view.IsTemplate) continue;
        if (!view.CanBePrinted) continue;
        if (modelOnly && (view.ViewType == ViewType.DrawingSheet || view.ViewType == ViewType.Legend
            || view.ViewType == ViewType.DraftingView)) continue;
        toAsk.Add(view);
    }

    // What each view was found to show, kept until the end so the answer lists the
    // views in the order it always has, whichever was asked first.
    var shows = new Dictionary<ElementId, List<ElementId>>();
    var asked = 0;
    foreach (var view in toAsk.Where(v => sheetsOf.ContainsKey(v.Id))
                 .Concat(toAsk.Where(v => !sheetsOf.ContainsKey(v.Id))).ToList())
    {
        // VERSION 3: OUT OF TIME, asked before a view is drawn and never part way.
        if (viewsNotAsked.Count > 0 || (asked > 0 && elapsedMs() >= timeLimitSeconds * 1000L))
        {
            viewsNotAsked.Add(view.Id);
            continue;
        }
        asked++;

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

        var here = new List<ElementId>();
        foreach (var id in contains)
        {
            if (wanted.Contains(id)) here.Add(id);
        }
        if (here.Count > 0) shows[view.Id] = here;
    }

    foreach (var view in toAsk)
    {
        if (!shows.ContainsKey(view.Id)) continue;
        foreach (var id in shows[view.Id])
        {
            if (!inViews.ContainsKey(id)) inViews[id] = new List<ElementId>();
            inViews[id].Add(view.Id);

            if (!sheetsOf.ContainsKey(view.Id)) continue;
            if (!onSheets.ContainsKey(id)) onSheets[id] = new List<ElementId>();
            foreach (var sheet in sheetsOf[view.Id])
            {
                if (!onSheets[id].Contains(sheet)) onSheets[id].Add(sheet);
            }
        }
    }

    foreach (var id in wanted)
    {
        if (!inViews.ContainsKey(id)) nowhere.Add(id);
    }

    if (viewsNotAsked.Count > 0)
    {
        var leftOnSheets = viewsNotAsked.Count(id => sheetsOf.ContainsKey(id));
        var leftNames = viewsNotAsked.Take(200).Select(id => doc.GetElement(id)).Where(v => v != null)
            .Select(v => "'" + v.Name + "'").ToArray();
        findings.Add(string.Format("STOPPED at {0} s: {1} of the {2} views were NOT ASKED, so an element may be shown in "
            + "them too, and {3}. Ask the same again: a view Revit has drawn once answers at once, so the next answer goes "
            + "further. Not asked: {4}{5}", timeLimitSeconds, viewsNotAsked.Count, toAsk.Count,
            leftOnSheets == 0 ? "none of those is on a sheet - every view on a sheet was asked"
                : leftOnSheets + " of those are ON A SHEET, so `onSheets` may be short as well",
            string.Join(", ", leftNames),
            viewsNotAsked.Count > 200 ? " and " + (viewsNotAsked.Count - 200) + " more, by id in `viewsNotAsked`" : ""));
    }
    if (viewsNotRead.Count > 0)
        findings.Add(viewsNotRead.Count + " view(s) would NOT say what they show: "
            + string.Join(", ", notReadNames.Take(20).ToArray())
            + (viewsNotRead.Count > 20 ? " and " + (viewsNotRead.Count - 20) + " more" : "")
            + ". An element may be shown there too - look at them before you change or delete it.");
    if (viewsNotRead.Count > 0 || viewsNotAsked.Count > 0)
    {
        // Not in `nowhere`: that is the list somebody deletes from.
        if (nowhere.Count > 0)
            findings.Add(nowhere.Count + " element(s) are in no view that WAS read - that is not \"shown nowhere\", so "
                + "they are not in `nowhere`: "
                + string.Join(", ", nowhere.Take(50).Select(id => id.ToString()).ToArray())
                + (nowhere.Count > 50 ? " and " + (nowhere.Count - 50) + " more" : "") + ".");
        nowhere.Clear();
    }

    // VERSION 4 (row 5b-2819): each element's views and sheets by name. For a few
    // elements the lists are long; for many, each is kept short.
    const int MostElements = 20;
    var mostNames = inViews.Count > 3 ? 6 : 25;
    // LIST_VIEWS_ON_SHEET's words for each kind.
    Func<ViewType, string> kindOf = type =>
    {
        switch (type)
        {
            case ViewType.FloorPlan: return "Floor Plan";
            case ViewType.CeilingPlan: return "Reflected Ceiling Plan";
            case ViewType.EngineeringPlan: return "Structural Plan";
            case ViewType.AreaPlan: return "Area Plan";
            case ViewType.Detail: return "Detail View";
            case ViewType.ThreeD: return "3D View";
            case ViewType.DraftingView: return "Drafting View";
            case ViewType.DrawingSheet: return "Sheet";
            default: return type.ToString();
        }
    };
    Func<List<string>, string> upTo = names => string.Join(", ", names.Take(mostNames).ToArray())
        + (names.Count > mostNames ? " and " + (names.Count - mostNames) + " more" : "");
    var viewNamed = toAsk.ToDictionary(v => v.Id, v => "'" + v.Name + "' (" + kindOf(v.ViewType) + ")");
    foreach (var id in wanted.Where(one => inViews.ContainsKey(one)).Take(MostElements))
    {
        var element = doc.GetElement(id);
        var category = element == null || element.Category == null ? "Element" : element.Category.Name;
        var named = element == null || string.IsNullOrEmpty(element.Name) ? "" : " '" + element.Name + "'";
        // The views on a sheet first: they are the ones somebody will receive.
        var views = inViews[id].OrderBy(v => sheetsOf.ContainsKey(v) ? 0 : 1).Select(v => viewNamed[v]).ToList();
        var sheets = !onSheets.ContainsKey(id) ? new List<string>() : onSheets[id].Select(s =>
        {
            var sheet = doc.GetElement(s) as ViewSheet;
            return sheet == null ? "id " + s : sheet.SheetNumber + " '" + sheet.Name + "'";
        }).OrderBy(s => s, StringComparer.Ordinal).ToList();
        findings.Add(category + named + " (id " + id + "): "
            + (sheets.Count == 0 ? "on no sheet" : "on " + sheets.Count + " sheet(s): " + upTo(sheets))
            + ". In " + views.Count + " view(s): " + upTo(views) + ".");
    }
    if (inViews.Count > MostElements)
        findings.Add((inViews.Count - MostElements) + " more element(s) are shown in a view and are not named here. Ask for "
            + "fewer at a time to have the names.");
    if (nowhere.Count > 0)
        findings.Add(nowhere.Count + " element(s) are shown in no view that prints: "
            + string.Join(", ", nowhere.Take(50).Select(id => id.ToString()).ToArray())
            + (nowhere.Count > 50 ? " and " + (nowhere.Count - 50) + " more" : "") + ".");
}
