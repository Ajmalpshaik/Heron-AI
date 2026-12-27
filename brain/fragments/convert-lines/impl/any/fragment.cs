// NOT STANDALONE. Assumes `doc`, `elements`, `convertTo` and `view` are in scope;
// leaves `newLines`, `removed`, `report`, `leftOut` and `refused` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// THE ORIGINALS GO. Revit makes a new line and deletes the old one, so every id
// changes, and whatever hung on the old line would go with it. A line with a
// dimension, a tag or anything else somebody drew on it is therefore left out
// and named, never converted quietly.
//
// A MODEL LINE THE NAMED VIEW DOES NOT SHOW IS LEFT OUT TOO. By hand Revit
// converts what is picked in the view in front, so it is always something seen
// there. Converted unseen, the line would vanish from the views that show it and
// turn up in one that never did. Left out rather than asked for: nobody has a
// use for that, and the answer names the line and why.
//
// ONLY PLAIN LINES. Room, area and space separation lines, reference lines,
// symbolic lines, insulation and the lines of a sketch are curves in Revit too,
// and turning one of those into a detail line would open a room or break a floor.
// Asked by Revit's own kind AND by the Lines category, both.
//
// MODEL TO DETAIL goes into the view named. A line that does not lie flat to
// that view is drawn as the view sees it - shorter, or an arc as an ellipse -
// and is counted in the answer; one seen end-on would be a point, so it is left
// out. DETAIL TO MODEL happens in the view each line is drawn in, on that view's
// work plane, which Revit needs to be parallel to the view.
//
// ALL OR NOTHING, once the ones that cannot be converted are set aside: the whole
// conversion is one sub-transaction, and a new line missing takes it all back.

var newLines = new List<ElementId>();
var removed = new List<ElementId>();
var report = new List<string>();
var leftOut = new List<string>();
var refused = "";

var wanted = (convertTo ?? "").Trim().ToLowerInvariant();
if (wanted.EndsWith(" lines")) wanted = wanted.Substring(0, wanted.Length - " lines".Length).Trim();
else if (wanted.EndsWith(" line")) wanted = wanted.Substring(0, wanted.Length - " line".Length).Trim();
var toDetail = wanted == "detail";

var noDetailHere = new HashSet<ViewType> { ViewType.ThreeD, ViewType.Schedule, ViewType.PanelSchedule,
    ViewType.ColumnSchedule, ViewType.Walkthrough, ViewType.Rendering };
var noModelHere = new HashSet<ViewType> { ViewType.DraftingView, ViewType.Legend, ViewType.DrawingSheet };
Func<XYZ, XYZ, bool> sameWay = (a, b) => a.CrossProduct(b).GetLength() < 1e-6;

if (doc.IsFamilyDocument)
    refused = "This is a family. Revit converts lines in a project only.";
else if (wanted != "detail" && wanted != "model")
    refused = string.Format("'{0}' is not a kind of line to convert to. Say detail or model.", convertTo);
else if (elements == null || !elements.Any(e => e != null))
    refused = "No line was handed in, so nothing was converted.";
else if (toDetail && view == null)
    refused = "Say the view the detail lines go in - a detail line belongs to one view.";
else if (toDetail && (view.IsTemplate || noDetailHere.Contains(view.ViewType)))
    refused = string.Format("'{0}' takes no detail lines ({1}).", view.Name,
        view.IsTemplate ? "a view template" : view.ViewType.ToString());
else if (toDetail && !FilteredElementCollector.IsViewValidForElementIteration(doc, view.Id))
    refused = string.Format("Revit cannot say which lines '{0}' shows, so none was converted into it.", view.Name);

// ---- which of them are plain lines that can go ------------------------------

var byView = new Dictionary<ElementId, List<CurveElement>>();
var notFlat = 0;
if (refused.Length == 0)
{
    // What the view named shows, as Revit lists it.
    var shown = toDetail ? new HashSet<ElementId>(new FilteredElementCollector(doc, view.Id)
        .OfClass(typeof(CurveElement)).ToElementIds()) : new HashSet<ElementId>();
    var chosen = new List<CurveElement>();
    var slanted = new HashSet<ElementId>();
    var linesCategory = new ElementId(BuiltInCategory.OST_Lines);
    var wantedKind = toDetail ? CurveElementType.ModelCurve : CurveElementType.DetailCurve;
    var hangsOn = new LogicalOrFilter(new ElementClassFilter(typeof(Dimension)), new ElementClassFilter(typeof(IndependentTag)));
    var seen = new HashSet<ElementId>();
    foreach (var element in elements)
    {
        if (element == null) continue;
        // Its id is of ITS model: here it would name some other element.
        if (element.Document == null || !element.Document.Equals(doc))
        {
            leftOut.Add("an element is inside a linked model");
            continue;
        }
        if (!seen.Add(element.Id)) continue;
        var line = element as CurveElement;
        var label = "id " + element.Id;
        if (line == null) { leftOut.Add(label + " is not a line"); continue; }
        if (line.CurveElementType != wantedKind || line.Category == null || line.Category.Id != linesCategory)
        {
            leftOut.Add(string.Format("{0} is not a plain {1} line - it is {2}", label, toDetail ? "model" : "detail",
                line.CurveElementType == (toDetail ? CurveElementType.DetailCurve : CurveElementType.ModelCurve)
                    && line.Category != null && line.Category.Id == linesCategory
                    ? "a " + (toDetail ? "detail" : "model") + " line already"
                    : "a " + (line.Category == null ? line.CurveElementType.ToString() : line.Category.Name) + " line"));
            continue;
        }
        if (line.GroupId != null && line.GroupId != ElementId.InvalidElementId)
        {
            leftOut.Add(label + " is in a group - edit the group and convert it there");
            continue;
        }
        if (line.Pinned) { leftOut.Add(label + " is pinned"); continue; }
        if (doc.IsWorkshared)
        {
            string holder;
            if (WorksharingUtils.GetCheckoutStatus(doc, line.Id, out holder) == CheckoutStatus.OwnedByOtherUser)
            {
                leftOut.Add(label + " is borrowed by " + holder);
                continue;
            }
        }
        var hanging = line.GetDependentElements(hangsOn).Count(id => id != line.Id);
        if (hanging > 0)
        {
            leftOut.Add(string.Format("{0} has {1} dimension(s) or tag(s) on it, which would go with it", label, hanging));
            continue;
        }
        if (toDetail && !shown.Contains(line.Id))
        {
            leftOut.Add(string.Format("{0} is not seen in '{1}' - hidden, cropped out or on another level. Converting it "
                + "would take it from the views that show it and put it in one that did not", label, view.Name));
            continue;
        }

        var into = toDetail ? view : doc.GetElement(line.OwnerViewId) as View;
        if (into == null) { leftOut.Add(label + " belongs to no view Heron can find"); continue; }
        var curve = line.GeometryCurve;
        if (toDetail)
        {
            var straightLine = curve as Line;
            if (straightLine != null && sameWay(straightLine.Direction, into.ViewDirection))
            {
                leftOut.Add(string.Format("{0} is seen end-on in '{1}', so it would be a point", label, into.Name));
                continue;
            }
            var flat = straightLine != null
                ? Math.Abs(straightLine.Direction.DotProduct(into.ViewDirection)) < 1e-6
                : line.SketchPlane != null && sameWay(line.SketchPlane.GetPlane().Normal, into.ViewDirection);
            if (!flat) slanted.Add(line.Id);
        }
        else if (noModelHere.Contains(into.ViewType))
        {
            leftOut.Add(string.Format("{0} is in '{1}' ({2}), which shows no model", label, into.Name, into.ViewType));
            continue;
        }
        else if (into.SketchPlane == null || !sameWay(into.SketchPlane.GetPlane().Normal, into.ViewDirection))
        {
            leftOut.Add(string.Format("{0} is in '{1}', whose work plane is {2}. Set one parallel to the view first, "
                + "with SET_VIEW_WORK_PLANE", label, into.Name,
                into.SketchPlane == null ? "not set" : "not parallel to the view"));
            continue;
        }

        chosen.Add(line);
    }

    // WHAT ELSE HANGS ON A LINE IS FOUND HERE, BEFORE ANYTHING IS CHANGED, and
    // that line is left out by name - the same rule as for a dimension or a tag.
    // Another line of this call does not count: it is converted too. Taking one
    // line out can make it count for another, so the rest are asked again.
    // An element with no category is Revit's own, drawn by nobody: it does not
    // hold a line back, and it is named afterwards if it went.
    for (var again = true; again;)
    {
        again = false;
        foreach (var line in chosen.ToList())
        {
            var others = line.GetDependentElements(null).Where(id => id != line.Id && !chosen.Any(c => c.Id == id))
                .Select(id => doc.GetElement(id)).Where(e => e != null && !(e is SketchPlane) && e.Category != null).ToList();
            if (others.Count == 0) continue;
            leftOut.Add(string.Format("id {0} has something else hanging on it, which would go with it: {1}", line.Id,
                string.Join(", ", others.GroupBy(e => e.Category.Name).OrderBy(g => g.Key)
                    .Select(g => g.Count() + " " + g.Key))));
            chosen.Remove(line);
            again = true;
        }
    }

    foreach (var line in chosen)
    {
        var intoId = toDetail ? view.Id : line.OwnerViewId;
        List<CurveElement> list;
        if (!byView.TryGetValue(intoId, out list)) byView[intoId] = list = new List<CurveElement>();
        list.Add(line);
        if (slanted.Contains(line.Id)) notFlat++;
    }
    if (byView.Count == 0) refused = "No line was converted. " + string.Join(". ", leftOut) + ".";
}

// ---- converted, counted and read back ---------------------------------------

if (refused.Length == 0)
{
    Func<IEnumerable<CurveElement>, string> styles = lines => string.Join(", ", lines
        .GroupBy(l => l.LineStyle == null ? "no style" : l.LineStyle.Name).OrderBy(g => g.Key)
        .Select(g => g.Count() + " " + g.Key));

    // After a failed rebuild the model may not even be read: the whole call stops.
    var rebuildFailed = false;
    using (var step = new SubTransaction(doc))
    {
        step.Start();
        try
        {
            foreach (var pair in byView)
            {
                var into = doc.GetElement(pair.Key) as View;
                var oldIds = pair.Value.Select(l => l.Id).ToList();
                var oldStyles = styles(pair.Value);
                // What else belongs to the old lines, by name, while it can be
                // read. A line's own work plane is not something anybody drew.
                var near = new Dictionary<ElementId, string>();
                foreach (var id in pair.Value.SelectMany(l => l.GetDependentElements(null)))
                {
                    var one = doc.GetElement(id);
                    if (one == null || one is SketchPlane || oldIds.Contains(id)) continue;
                    near[id] = one.Category == null ? one.GetType().Name : one.Category.Name;
                }
                var fresh = new List<CurveElement>();
                if (toDetail)
                {
                    var given = new ModelCurveArray();
                    foreach (var line in pair.Value) given.Append((ModelCurve)line);
                    var got = doc.ConvertModelToDetailCurves(into, given);
                    if (got != null) foreach (DetailCurve line in got) fresh.Add(line);
                }
                else
                {
                    var given = new DetailCurveArray();
                    foreach (var line in pair.Value) given.Append((DetailCurve)line);
                    var got = doc.ConvertDetailToModelCurves(into, given);
                    if (got != null) foreach (ModelCurve line in got) fresh.Add(line);
                }
                try { doc.Regenerate(); }
                catch (Exception) { rebuildFailed = true; throw; }

                var stillThere = oldIds.Count(id => doc.GetElement(id) != null);
                if (fresh.Count != oldIds.Count || stillThere > 0)
                    throw new InvalidOperationException(string.Format("in '{0}' {1} line(s) went in, {2} came out and {3} "
                        + "of the old ones are still there", into.Name, oldIds.Count, fresh.Count, stillThere));
                newLines.AddRange(fresh.Select(l => l.Id));
                removed.AddRange(oldIds);

                var newStyles = styles(fresh);
                report.Add(string.Format("'{0}': {1} {2} line(s) made, the {1} {3} line(s) they came from are gone. "
                    + "Line styles: {4}{5}", into.Name, fresh.Count, toDetail ? "detail" : "model",
                    toDetail ? "model" : "detail", newStyles,
                    newStyles == oldStyles ? " - as before" : " - they were " + oldStyles));
                report.Add(toDetail ? string.Format("The old lines are gone from EVERY view that showed them, 3D views "
                    + "too. The new ones are in '{0}' only", into.Name)
                    : string.Format("The old lines were in '{0}' only. The new ones are in the model, so other views may "
                        + "show them too", into.Name));
                var lost = near.Where(n => doc.GetElement(n.Key) == null).ToList();
                if (lost.Count > 0)
                    report.Add(string.Format("WENT WITH THE OLD LINES in '{0}': {1} other element(s) - {2}. One Undo "
                        + "brings all of it back", into.Name, lost.Count, string.Join(", ", lost.GroupBy(n => n.Value)
                            .OrderBy(g => g.Key).Select(g => g.Count() + " " + g.Key))));
            }
            step.Commit();
            if (notFlat > 0)
                report.Add(string.Format("{0} line(s) did not lie flat to the view, so they are drawn as the view sees "
                    + "them - not at their real length", notFlat));
        }
        catch (Exception thrown)
        {
            if (rebuildFailed)
                throw new InvalidOperationException("Revit could not rebuild the model after the lines were converted, so "
                    + "the whole call was stopped and no line is converted.", thrown);
            if (step.GetStatus() == TransactionStatus.Started) step.RollBack();
            newLines.Clear();
            removed.Clear();
            report.Clear();
            refused = "Revit did not convert them: " + thrown.Message.TrimEnd('.') + ". Nothing was changed.";
        }
    }
}
