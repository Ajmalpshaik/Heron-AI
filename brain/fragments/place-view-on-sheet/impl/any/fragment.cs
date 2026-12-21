// NOT STANDALONE. Assumes `doc`, `sheetId`, `views`, `elements`, `at` and
// `oldViewId`, `splitInto` and `segment` are in scope; leaves `placed`,
// `refused`, `swapped`, `notDone`, `placedCount`, `distinctPositions`,
// `sheetProblem`, `layout` and `placedAt` behind.
//
// VERSION 6 (2026-12-21) - A PANEL SCHEDULE GOES ON A SHEET. It is neither a
// view with a viewport nor an ordinary schedule: it has a call of its own,
// PanelScheduleSheetInstance.Create, and its place is set after, by Origin.
// Version 5 asked Revit's viewport question of it and refused it with no
// reason, while CREATE_PANEL_SCHEDULES sends the modeller here for exactly
// this. Placed at the point, or its grid cell; read back in `placedAt`, with
// the box it covers, because the reference does not say which corner Origin
// is. A panel schedule TEMPLATE, and a split or segment asked of one, are
// refused by name, and so is the swap - on either side of it.
// AND EVERY REFUSAL SAYS WHY: a view Revit will not put on the sheet was only
// an id in `refused`; `notDone` now names it, and the sheet it is on already.
//
// VERSION 5 (2026-11-01, FRAGMENT-ISSUES row 5b-1367, NEEDS-CHECKING Group
// KK) - SPLIT A SCHEDULE AND PLACE ITS SEGMENTS, on the placing job only.
// Both new inputs are declared with the absent word "none", so every caller
// of version 4 is bound "none" twice and gets version 4 to the letter.
// Carried from PLACE_SCHEDULE_ON_SHEET's version 2, written the same day on a
// branch while that card was being merged here.
//
//   splitInto  "3"          split each schedule placed into that many
//                           segments - ViewSchedule.Split(int). ASSUMPTION
//                           the proof settles: the count of SEGMENTS, of
//                           equal height.
//              "200, 150"   split by heights in mm on paper, divided by 304.8
//                           - Split(IList<double>). ASSUMPTION: one height per
//                           segment, top first, in paper feet.
//              "none"       no split (version 4).
//              A schedule that is ALREADY split is refused a second split by
//              name, and nothing is placed for it.
//   segment    "2"          place that segment, 1 the TOP one - Revit counts
//                           from 0, and the read back says Revit's index too.
//              "all"        every segment, side by side: the first at the
//                           schedule's point (or grid cell), each next one to
//                           the right of the one before, by that one's width
//                           on the sheet (bounding box after a regenerate)
//                           plus 10 mm. ASSUMPTION: that box is its printed
//                           extent.
//              "none"       version 4's ScheduleSheetInstance.Create with no
//                           segment. ASSUMPTION: what that places for a
//                           schedule already split is not said by the
//                           reference - the read back names the segment.
//
// A VIEW IS NOT SPLIT: the two inputs touch schedules only; views in the same
// call are placed as version 4 places them. A split or a segment asked for
// with `oldViewId` - the swap - is refused whole: the swap places a schedule
// whole, as version 2 said.
//
// SPLIT, IsSplit, GetSegmentCount AND THE FIVE-ARGUMENT Create ARE IN THE
// REVIT 2022 REFERENCE AND LATER, NOT 2020 OR 2021 (Autodesk's notes give
// 2022.1). They are reached BY NAME at run time, so one body serves every
// release; on 2020 and 2021 a split or segment asked for refuses THAT
// SCHEDULE in plain words and places nothing for it - the whole schedule
// would not be what was asked. A SPLIT THAT DOES NOT COME OUT AS PLANNED
// THROWS, and the add-in rolls the whole call back.
//
// VERSION 4 (2026-11-01) - PLACE_SCHEDULE_ON_SHEET MERGED IN. THE PLACING JOB
// PLACES SCHEDULES TOO. A view goes on a sheet as a Viewport; a schedule goes
// on as a ScheduleSheetInstance, a different call - this card used to refuse
// schedules correctly with nothing to hand them to. Now a schedule in `views`
// or handed on in `elements` is placed by ScheduleSheetInstance.Create:
//
//   THE POINT IS A VIEWPORT'S CENTRE BUT A SCHEDULE'S TOP-LEFT CORNER. A
//   schedule hangs from its corner and grows down and to the right, so a
//   schedule placed where a viewport would be centred sits half off the
//   sheet if the point was meant as its centre. `layout` says which applied,
//   and `placedAt` reads each one back in millimetres - the corner for a
//   schedule, the centre for a viewport - from the instance, not the request.
//
//   ONE SHEET PER VIEW, MANY SHEETS PER SCHEDULE - REVIT'S RULE. A plan or a
//   section can be on one sheet; a schedule can be placed again and again, so
//   a schedule already on another sheet is NOT refused, where a view is. An
//   accidental double placement is possible for a schedule in a way it is not
//   for a drawing, which is why each placement is named by sheet.
//
//   A SCHEDULE TEMPLATE is refused by name - nothing to print - and Revit's
//   own refusal or a placement that made nothing is said in `notDone`.
//
// VERSION 3, REVIEW FIX OF 2026-11-01 - THE VIEWS MAY BE HANDED ON, as
// PLACE_VIEWS_ON_SHEET took them: `elements`, from FIND_VIEWS' unplaced or a
// selection, is used ONLY WHEN `views` NAMES NONE. An explicit `views` list
// always wins and `elements` is then not read at all, so a selection can
// never add a view the caller did not name. Of what is handed on, each
// element that is not a view is refused BY ID in `refused` and counted in
// `notDone`, and never placed. Both left empty is refused in `notDone`.
// `views` binds an empty list when left out - HeronBindingNote.AbsentValue's
// IList<View> case, added for this - and `elements` binds empty when nothing
// fills it (EmptyWhenAbsent).
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// TWO JOBS, ONE QUESTION - WHERE DOES THE VIEW GO. With no `oldViewId` this
// is the placing job, on the sheet `sheetId`: one view at the point `at`, or
// several laid out on a grid (version 3, below). With an `oldViewId` it is
// version 2's swap, unchanged but for the read-back of where each one landed:
// the one view in `views` goes where the old view sits, on every sheet the
// old view is on - or only on `sheetId` when one is named - and the old view
// comes off those sheets. The old view stays in the project; only its place
// on the sheet is taken.
//
// ASKED BEFORE ATTEMPTED. `CanAddViewToSheet` is Revit's own answer and it
// covers what would otherwise be exceptions - a view already on another sheet,
// a template, a schedule that needs a different call entirely. Asking turns
// each into a reported outcome and lets the other twenty-nine views place.
//
// A VIEW CAN BE ON ONLY ONE SHEET. That is the commonest refusal here and the
// fix is not in this fragment: duplicate the view and place the copy. Worth
// knowing before reading a batch that placed eleven of thirty. A legend and a
// schedule are the two that can be on many sheets.
//
// VERSION 3 (2026-11-01) - PLACE_VIEWS_ON_SHEET MERGED IN.
//
// SEVERAL VIEWS ARE LAID OUT ON A GRID, NEVER STACKED. Versions 1 and 2 put
// every viewport at the one point `at`, and PLACE_VIEWS_ON_SHEET was written
// because a job that did that reported "placed 3" over three viewports on one
// spot - a true count and an unusable sheet. The two rules were opposite and
// the safer is kept (the owner's answer, 2026-11-01): several views go on a
// grid across the sheet's outline, sized to the views that WILL place - each
// is asked first, so no refused view leaves a hole. A point given is used
// only when ONE view is placed; with several it is not used, and `layout`
// says so. Left out (0,0,0), one view goes to the sheet's centre.
//
// THE READ-BACK. `distinctPositions` counts the viewports this run made that
// sit in DIFFERENT places, read back from the model and rounded to the
// millimetre - placed 3 with distinctPositions 1 says out loud what otherwise
// only the drawing knows. Counted for the swap job as well, per sheet.
//
// THE SHEET. The binder finds `sheetId` by its number, capitals ignored, and
// refuses a number no sheet has before this runs. What this card still has to
// refuse is said in `sheetProblem`: no sheet named, a PLACEHOLDER sheet -
// FIND_SHEETS hands placeholders back on purpose, on the promise that the
// action refuses them by name - and an id that is not a sheet.

var placed = new List<ElementId>();
var refused = new List<ElementId>();
var swapped = new List<string>();
var notDone = new List<string>();
int placedCount = 0;
int distinctPositions = 0;
string sheetProblem = "";
string layout = "";
var placedAt = new List<string>();

// Where each viewport this run made now sits - sheet, then millimetres -
// filled from the model after each one is made.
var landedAt = new HashSet<string>();
Action<ElementId, XYZ> noteLanding = (onSheet, point) =>
{
    if (point == null) return;
    landedAt.Add(onSheet.ToString() + ":" + Math.Round(point.X * 304.8).ToString() + ","
                 + Math.Round(point.Y * 304.8).ToString());
};

// THE VIEWS TO WORK ON. Named ones win; only when none is named are the
// elements handed on read, and only their views are kept.
var chosen = new List<View>();
var namedAny = false;
if (views != null)
    foreach (var view in views)
        if (view != null) { chosen.Add(view); namedAny = true; }

if (!namedAny && elements != null)
{
    var notViews = new List<ElementId>();
    var seenIds = new HashSet<ElementId>();
    foreach (var element in elements)
    {
        if (element == null || !seenIds.Add(element.Id)) continue;
        var asView = element as View;
        if (asView != null) chosen.Add(asView);
        else notViews.Add(element.Id);
    }
    if (notViews.Count > 0)
    {
        refused.AddRange(notViews);
        notDone.Add(notViews.Count + " of the elements handed on are not views and were not placed - "
            + "ids " + string.Join(", ", notViews.Select(id => id.ToString()).ToArray())
            + ". Only views go on a sheet; name them in views, or hand on what FIND_VIEWS found unplaced.");
    }
}

bool noViews = chosen.Count == 0;
if (noViews)
    notDone.Add("No view was named and none was handed on, so nothing was done. Name the views, "
        + "or select them, or run FIND_VIEWS with placement unplaced first.");

bool replacing = oldViewId != null && oldViewId != ElementId.InvalidElementId;

// ---- VERSION 5: the split and the segment, read once ---------------------
var invariant = System.Globalization.CultureInfo.InvariantCulture;
var splitText = (splitInto ?? "").Trim();
var segmentText = (segment ?? "").Trim().ToLowerInvariant();
var wantSplitCount = 0;
var wantSplitHeights = new List<double>();   // feet
var wantSegment = 0;                        // 1-based; 0 none; -1 all
string askProblem = null;

if (splitText.Length > 0 && !string.Equals(splitText, "none", StringComparison.OrdinalIgnoreCase))
{
    var splitParts = splitText.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                              .Select(p => p.Trim().Replace("mm", "").Trim()).ToList();
    int count;
    if (splitParts.Count == 1 && int.TryParse(splitParts[0], System.Globalization.NumberStyles.None, invariant, out count))
    {
        if (count < 2) askProblem = "splitInto " + splitText + " - a split makes at least 2 segments";
        else wantSplitCount = count;
    }
    else
    {
        foreach (var part in splitParts)
        {
            double mm;
            if (!double.TryParse(part, System.Globalization.NumberStyles.Float, invariant, out mm) || mm <= 0)
            {
                askProblem = "splitInto '" + splitText + "' is not a number of segments ('3') or heights in mm "
                    + "with commas between ('200, 150')";
                break;
            }
            wantSplitHeights.Add(mm / 304.8);
        }
        if (askProblem == null && wantSplitHeights.Count < 2)
            askProblem = "splitInto '" + splitText + "' - give at least two heights, one per segment";
    }
}
if (segmentText.Length > 0 && segmentText != "none")
{
    int number;
    if (segmentText == "all" || segmentText == "every segment" || segmentText == "all segments") wantSegment = -1;
    else if (int.TryParse(segmentText, System.Globalization.NumberStyles.None, invariant, out number) && number >= 1)
        wantSegment = number;
    else askProblem = (askProblem == null ? "" : askProblem + "; ") + "segment '" + segment
        + "' is not a segment - give its number, 1 the top one, or 'all'";
}
var plannedSegments = wantSplitCount > 0 ? wantSplitCount : wantSplitHeights.Count;
if (askProblem == null && plannedSegments > 0 && wantSegment > plannedSegments)
    askProblem = "segment " + wantSegment + " was asked of a split into " + plannedSegments + " segments";
bool splitAsked = plannedSegments > 0 || wantSegment != 0 || askProblem != null;

// Reached by name: 2022 and later only.
var splitByCount = typeof(ViewSchedule).GetMethod("Split", new[] { typeof(int) });
var splitByHeights = typeof(ViewSchedule).GetMethod("Split", new[] { typeof(IList<double>) });
var isSplitCall = typeof(ViewSchedule).GetMethod("IsSplit", Type.EmptyTypes);
var segmentCountCall = typeof(ViewSchedule).GetMethod("GetSegmentCount", Type.EmptyTypes);
var createSegment = typeof(ScheduleSheetInstance).GetMethod("Create",
    new[] { typeof(Document), typeof(ElementId), typeof(ElementId), typeof(XYZ), typeof(int) });
var segmentIndexOf = typeof(ScheduleSheetInstance).GetProperty("SegmentIndex");
var canSplit = splitByCount != null && splitByHeights != null && isSplitCall != null
    && segmentCountCall != null && createSegment != null;
Func<Exception, string> revitSaid = failure =>
    ((failure is System.Reflection.TargetInvocationException && failure.InnerException != null)
        ? failure.InnerException : failure).Message.TrimEnd('.');

if (noViews)
{
    // Nothing to place or swap in; said above.
}
else if (replacing && splitAsked)
{
    // VERSION 5: the swap places a schedule whole.
    foreach (var view in chosen) refused.Add(view.Id);
    notDone.Add("splitInto and segment are for placing a schedule, not for putting one in another "
        + "view's place - the swap places a schedule whole. Nothing was changed.");
}
else if (!replacing)
{
    // THE PLACING JOB. `sheetId` may be left out since version 2, because
    // "every sheet the old view is on" needs no sheet named - but placing
    // still does.
    var target = sheetId == null || sheetId == ElementId.InvalidElementId
        ? null : doc.GetElement(sheetId) as ViewSheet;

    if (sheetId == null || sheetId == ElementId.InvalidElementId)
        sheetProblem = "No sheet was named, so nothing was placed. Name the sheet by its "
                     + "number - A101.";
    else if (target == null)
        sheetProblem = "What was named as the sheet is not a sheet in " + doc.Title
                     + ", so nothing was placed.";
    else if (target.IsPlaceholder)
        // VERSION 3, from PLACE_VIEWS_ON_SHEET: refused BY NAME, never failed
        // obscurely. A placeholder has no title block and cannot hold a view.
        sheetProblem = "Sheet " + target.SheetNumber + " is a placeholder and cannot hold a "
                     + "view, so nothing was placed.";

    if (sheetProblem.Length > 0)
    {
        foreach (var view in chosen)
            refused.Add(view.Id);
        notDone.Add(sheetProblem);
    }
    else
    {
        // ASK FIRST, for every view, and keep only the ones Revit will accept,
        // so the grid is sized to the views that will place and a refused one
        // leaves no hole (VERSION 3).
        var placeable = new List<View>();

        // VERSION 6: where a view Revit will not place already sits, looked up
        // once and only when something is refused.
        Dictionary<ElementId, string> sheetOfView = null;
        Func<View, string> whyNot = view =>
        {
            if (view.IsTemplate) return "it is a view TEMPLATE, and a template never goes on a sheet";
            if (view is ViewSheet) return "it is a sheet, and a sheet cannot go on a sheet";
            if (sheetOfView == null)
            {
                sheetOfView = new Dictionary<ElementId, string>();
                foreach (var port in new FilteredElementCollector(doc).OfClass(typeof(Viewport)).Cast<Viewport>())
                {
                    var on = doc.GetElement(port.SheetId) as ViewSheet;
                    if (on != null) sheetOfView[port.ViewId] = on.SheetNumber;
                }
            }
            string number;
            return sheetOfView.TryGetValue(view.Id, out number)
                ? "it is already on sheet " + number + ", and a view goes on one sheet only. Duplicate it "
                  + "and place the copy"
                : "Revit does not allow this view on a sheet, and gives no reason";
        };

        foreach (var view in chosen)
        {
            // VERSION 6: a panel schedule has its own call, so the viewport
            // question below is not its question either.
            var asPanel = view as PanelScheduleView;
            if (asPanel != null)
            {
                string whyPanel = null;
                if (asPanel.IsPanelScheduleTemplate() || view.IsTemplate)
                    whyPanel = "is a panel schedule TEMPLATE, not a panel's schedule, so it was not placed.";
                else if (splitAsked)
                    whyPanel = "is a panel schedule, and splitInto and segment are for an ordinary schedule. "
                        + "Nothing was placed for it - leave them out and it is placed whole.";
                if (whyPanel == null) placeable.Add(view);
                else
                {
                    refused.Add(view.Id);
                    notDone.Add("'" + view.Name + "' " + whyPanel);
                }
                continue;
            }

            // VERSION 4: A SCHEDULE GOES ON AS A ScheduleSheetInstance, not a
            // viewport, so CanAddViewToSheet - which answers no for every
            // schedule - is not its question. A schedule TEMPLATE has nothing
            // to print and is refused by name; any other schedule is placed,
            // even one already on another sheet or on this one - a schedule may
            // be on many sheets, which is Revit's rule, not this card's.
            var asSchedule = view as ViewSchedule;
            if (asSchedule != null)
            {
                if (asSchedule.IsTemplate)
                {
                    refused.Add(view.Id);
                    notDone.Add("'" + view.Name + "' is a schedule TEMPLATE, not a schedule - there "
                        + "is nothing to print, so it was not placed.");
                    continue;
                }
                // VERSION 5: a split or segment that cannot be done refuses
                // this schedule here, before the grid is sized, so it leaves
                // no hole.
                if (askProblem != null)
                {
                    refused.Add(view.Id);
                    notDone.Add("'" + view.Name + "' - " + askProblem + ". Nothing was split or placed for it.");
                    continue;
                }
                if (splitAsked && !canSplit)
                {
                    refused.Add(view.Id);
                    notDone.Add("'" + view.Name + "' - Revit 2020 and 2021 cannot split a schedule or place "
                        + "one segment of it: Split arrived at Revit 2022 (the reference packages carry it "
                        + "from 2022; Autodesk's notes give 2022.1). Nothing was placed for it - placing the "
                        + "whole schedule would not be what was asked.");
                    continue;
                }
                if (plannedSegments > 0)
                {
                    var alreadySplit = false;
                    var already = 1;
                    try
                    {
                        alreadySplit = (bool)isSplitCall.Invoke(asSchedule, null);
                        if (alreadySplit) already = (int)segmentCountCall.Invoke(asSchedule, null);
                    }
                    catch (Exception failure)
                    {
                        refused.Add(view.Id);
                        notDone.Add("'" + view.Name + "' - its segments could not be read: "
                            + revitSaid(failure) + ". Nothing was placed for it.");
                        continue;
                    }
                    if (alreadySplit)
                    {
                        refused.Add(view.Id);
                        notDone.Add("'" + view.Name + "' is already split into " + already + " segments, so "
                            + "it was not split again and nothing was placed. Merge its segments in Revit "
                            + "first, or leave splitInto out and name the segment to place.");
                        continue;
                    }
                }
                placeable.Add(view);
                continue;
            }

            if (!Viewport.CanAddViewToSheet(doc, sheetId, view.Id))
            {
                refused.Add(view.Id);
                notDone.Add("'" + view.Name + "' was not placed - " + whyNot(view) + ".");
                continue;
            }
            placeable.Add(view);
        }

        // WHERE EACH ONE GOES, decided before any is made. One view and a
        // point: the point. Otherwise a grid over the sheet's outline, cell
        // centres so nothing sits on the edge - one view and no point is the
        // one cell's centre, the middle of the sheet.
        bool pointGiven = at != null && !at.IsZeroLength();
        var slots = new List<XYZ>();
        if (placeable.Count == 1 && pointGiven)
        {
            slots.Add(at);
            layout = "1 view, at the point given.";
        }
        else if (placeable.Count > 0)
        {
            int columns = (int)Math.Ceiling(Math.Sqrt(placeable.Count));
            int rows = (int)Math.Ceiling(placeable.Count / (double)columns);

            var outline = target.Outline;
            double spanU = outline.Max.U - outline.Min.U;
            double spanV = outline.Max.V - outline.Min.V;
            double cellU = spanU / columns;
            double cellV = spanV / rows;

            for (int i = 0; i < placeable.Count; i++)
            {
                int column = i % columns;
                int row = i / columns;
                slots.Add(new XYZ(outline.Min.U + cellU * (column + 0.5),
                                  outline.Max.V - cellV * (row + 0.5), 0));
            }

            layout = placeable.Count == 1
                ? "1 view, at the centre of sheet " + target.SheetNumber + " - no point was given."
                : placeable.Count + " views on a grid of " + columns + " x " + rows
                  + " across sheet " + target.SheetNumber + "."
                  + (pointGiven ? " The point given was not used - a point places one view, "
                                  + "and several on one point would sit on top of each other."
                                : "");
        }

        // VERSION 4. Which point is which, said whenever a schedule is placed.
        if (placeable.Any(v => v is ViewSchedule))
            layout += " A schedule hangs from its TOP-LEFT corner, so its corner is at the "
                    + (placeable.Count == 1 && pointGiven ? "point" : "cell's centre")
                    + " and it grows down and to the right; a view's viewport is CENTRED on it.";
        if (placeable.Any(v => v is PanelScheduleView))
            layout += " A panel schedule is put with its own origin there - placedAt says what it covers.";

        for (int i = 0; i < placeable.Count; i++)
        {
            var view = placeable[i];

            // VERSION 6: a panel schedule. Made first, moved after - Create
            // takes no point - and one that cannot be moved does not stay
            // wherever Revit first put it.
            if (view is PanelScheduleView)
            {
                PanelScheduleSheetInstance panel = null;
                try
                {
                    panel = PanelScheduleSheetInstance.Create(doc, view.Id, target);
                    if (panel == null)
                    {
                        refused.Add(view.Id);
                        notDone.Add("'" + view.Name + "' on sheet " + target.SheetNumber
                            + " - Revit reported no error and placed nothing.");
                        continue;
                    }
                    panel.Origin = slots[i];
                }
                catch (Exception ex)
                {
                    var left = "";
                    if (panel != null)
                    {
                        try { doc.Delete(panel.Id); }
                        catch (Exception) { left = " It is STILL on the sheet, id " + panel.Id + "."; }
                    }
                    refused.Add(view.Id);
                    notDone.Add("'" + view.Name + "' on sheet " + target.SheetNumber + " - Revit refused: "
                        + revitSaid(ex) + "." + left);
                    continue;
                }

                placed.Add(panel.Id);
                XYZ origin = null;
                BoundingBoxXYZ covers = null;
                try
                {
                    doc.Regenerate();
                    origin = panel.Origin;
                    covers = panel.get_BoundingBox(target);
                }
                catch (Exception) { }
                noteLanding(sheetId, origin);
                placedAt.Add("'" + view.Name + "' on sheet " + target.SheetNumber
                    + (origin == null ? " - placed, and its position could not be read back"
                        : string.Format(" at {0:0.#} mm, {1:0.#} mm from the sheet origin - its own origin",
                            origin.X * 304.8, origin.Y * 304.8))
                    + (covers == null ? ""
                        : string.Format(", covering {0:0.#} to {1:0.#} mm across and {2:0.#} to {3:0.#} mm up",
                            covers.Min.X * 304.8, covers.Max.X * 304.8, covers.Min.Y * 304.8, covers.Max.Y * 304.8)));
                continue;
            }

            // VERSION 4, from PLACE_SCHEDULE_ON_SHEET. A schedule's point is its
            // instance's TOP-LEFT corner, read back from the instance itself -
            // the first guess is usually the centre, and a schedule placed by
            // its centre sits half off the sheet.
            if (view is ViewSchedule)
            {
                var schedule = (ViewSchedule)view;

                // ---- VERSION 5: split first, when asked -----------------
                var segmentCount = 1;
                var isSplitNow = false;
                var splitNote = "";
                if (canSplit && splitAsked)
                {
                    try
                    {
                        isSplitNow = (bool)isSplitCall.Invoke(schedule, null);
                        if (isSplitNow) segmentCount = (int)segmentCountCall.Invoke(schedule, null);
                    }
                    catch (Exception failure)
                    {
                        refused.Add(view.Id);
                        notDone.Add("'" + view.Name + "' - its segments could not be read: "
                            + revitSaid(failure) + ". Nothing was placed for it.");
                        continue;
                    }
                }
                if (plannedSegments > 0)
                {
                    try
                    {
                        if (wantSplitCount > 0) splitByCount.Invoke(schedule, new object[] { wantSplitCount });
                        else splitByHeights.Invoke(schedule, new object[] { wantSplitHeights });
                        segmentCount = (int)segmentCountCall.Invoke(schedule, null);
                    }
                    catch (Exception failure)
                    {
                        refused.Add(view.Id);
                        notDone.Add("'" + view.Name + "' - Revit refused to split it: " + revitSaid(failure)
                            + ". Nothing was placed for it.");
                        continue;
                    }
                    if (segmentCount != plannedSegments)
                        throw new InvalidOperationException(string.Format("'{0}' was split for {1} segments and "
                            + "Revit reports {2}. Nothing is kept - the whole change is rolled back", view.Name,
                            plannedSegments, segmentCount));
                    isSplitNow = true;
                    splitNote = string.Format(" (split into {0} segments)", segmentCount);
                }
                if (wantSegment > 0 && wantSegment > segmentCount)
                {
                    refused.Add(view.Id);
                    notDone.Add("'" + view.Name + "' has " + segmentCount + " segment(s), so segment "
                        + wantSegment + " does not exist. Nothing was placed for it.");
                    continue;
                }

                // Which segments go on the sheet: none named is version 4's call.
                var toPlace = new List<int>();            // Revit's 0-based index; -1 version 4
                if (wantSegment == 0 || !isSplitNow) toPlace.Add(-1);
                else if (wantSegment == -1) for (var k = 0; k < segmentCount; k++) toPlace.Add(k);
                else toPlace.Add(wantSegment - 1);
                if (wantSegment != 0 && !isSplitNow)
                    splitNote = string.Format(" (it is not split, so {0} is the whole schedule)",
                        wantSegment == -1 ? "every segment" : "segment " + wantSegment);

                var next = slots[i];
                foreach (var index in toPlace)
                {
                    var segmentWords = index < 0 ? "" : " segment " + (index + 1);
                    try
                    {
                        var instance = index < 0
                            ? ScheduleSheetInstance.Create(doc, sheetId, view.Id, next)
                            : createSegment.Invoke(null, new object[] { doc, sheetId, view.Id, next, index })
                                as ScheduleSheetInstance;
                        if (instance == null)
                        {
                            refused.Add(view.Id);
                            notDone.Add("'" + view.Name + "'" + segmentWords + " on sheet " + target.SheetNumber
                                + " - Revit reported no error and placed nothing.");
                            continue;
                        }
                        placed.Add(instance.Id);
                        XYZ corner = null;
                        try { corner = instance.Point; } catch (Exception) { }
                        noteLanding(sheetId, corner);

                        // VERSION 5: the segment it shows, read back.
                        var shows = "";
                        if (segmentIndexOf != null && isSplitNow)
                        {
                            try
                            {
                                var revitIndex = (int)segmentIndexOf.GetValue(instance, null);
                                shows = string.Format(", showing segment {0} (Revit's index {1})",
                                    revitIndex + 1, revitIndex);
                            }
                            catch (Exception) { shows = ", its segment could not be read back"; }
                        }
                        placedAt.Add(corner == null
                            ? "'" + view.Name + "'" + splitNote + " on sheet " + target.SheetNumber
                              + " - placed, and its position could not be read back" + shows
                            : string.Format("'{0}'{1} on sheet {2} at {3:0.#} mm, {4:0.#} mm from the sheet "
                              + "origin - its top-left corner{5}", view.Name, splitNote, target.SheetNumber,
                              corner.X * 304.8, corner.Y * 304.8, shows));

                        // The next segment to the right of this one, by its
                        // width on the sheet - read after a regenerate, since a
                        // new instance has no extent until then.
                        if (toPlace.Count > 1 && corner != null)
                        {
                            var width = 0.0;
                            try
                            {
                                doc.Regenerate();
                                var box = instance.get_BoundingBox(target);
                                if (box != null) width = box.Max.X - box.Min.X;
                            }
                            catch (Exception) { width = 0.0; }
                            if (width <= 0)
                                notDone.Add("'" + view.Name + "' - the width of the segment just placed could "
                                    + "not be read, so the next one is placed 10 mm to the right of its corner "
                                    + "and the two OVERLAP - move them apart on the sheet.");
                            next = new XYZ(corner.X + width + 10.0 / 304.8, corner.Y, 0.0);
                        }
                    }
                    catch (Exception ex)
                    {
                        // One schedule's problem, said in Revit's own words; let out,
                        // it would roll back the caller's work.
                        refused.Add(view.Id);
                        notDone.Add("'" + view.Name + "'" + segmentWords + " on sheet " + target.SheetNumber
                            + " - Revit refused: " + revitSaid(ex));
                    }
                }
                continue;
            }

            try
            {
                var viewport = Viewport.Create(doc, sheetId, view.Id, slots[i]);

                // A null back without an exception is the silent no-op shape this
                // repository has met on the move and parameter paths. Never counted.
                if (viewport == null)
                {
                    refused.Add(view.Id);
                    notDone.Add("'" + view.Name + "' on sheet " + target.SheetNumber
                        + " - Revit reported no error and placed nothing.");
                }
                else
                {
                    placed.Add(viewport.Id);
                    var centre = viewport.GetBoxCenter();
                    noteLanding(sheetId, centre);
                    // VERSION 4: where each one landed, read back, beside a
                    // schedule's corner - a viewport is placed by its CENTRE.
                    if (centre != null)
                        placedAt.Add(string.Format("'{0}' on sheet {1} at {2:0.#} mm, {3:0.#} mm "
                            + "from the sheet origin - its viewport's centre", view.Name,
                            target.SheetNumber, centre.X * 304.8, centre.Y * 304.8));
                }
            }
            catch (Exception ex)
            {
                // Accepted the question, refused the act. One view's problem,
                // and it must not cost the others - the transaction belongs to
                // the caller and letting this out would roll back their work.
                refused.Add(view.Id);
                notDone.Add("'" + view.Name + "' on sheet " + target.SheetNumber + " - Revit refused: "
                    + revitSaid(ex) + ".");
            }
        }
    }
}
else
{
    // VERSION 2: PUT THIS VIEW WHERE THAT ONE IS (FRAGMENT-ISSUES row 5b-540).
    //
    // A VIEWPORT'S VIEW IS NOT CHANGED, IT IS REPLACED. On 2020 to 2022 the
    // API has no setter for Viewport.ViewId; 2023 added one. One path for
    // every release - a new viewport at the old box centre, the old one
    // deleted - so a run on 2020 and a run on 2027 are the same run and are
    // read back the same way.
    //
    // A SCHEDULE IS NOT A VIEWPORT. It sits on a sheet as a
    // ScheduleSheetInstance and hangs from its top-left corner, so the old
    // instance's Point is where the new one goes - its box centre would move
    // the corner whenever the two schedules differ in size.
    //
    // ONE SHEET AT A TIME, ALL OR NOTHING. Each sheet is a SubTransaction: a
    // sheet where any step fails or the read-back disagrees is rolled back
    // whole, the old view stays exactly where it was, and the sheet is named
    // in notDone with the reason. Never silently skipped. The caller's one
    // transaction around the whole run is still one undo.
    //
    // `at` IS AN OFFSET HERE, in millimetres, from where the old view sat.
    // 0,0,0 - the job - is exactly there.
    var oldView = doc.GetElement(oldViewId) as View;
    var named = new List<View>(chosen);
    var newView = named.Count == 1 ? named[0] : null;

    string stop = null;
    if (oldView == null)
        stop = "What was named as the old view is not a view in " + doc.Title
             + ". Nothing was changed.";
    else if (named.Count != 1)
        stop = named.Count == 0
            ? "No new view was named to put where '" + oldView.Name + "' is. Nothing was changed."
            : named.Count + " new views were named, and one place holds one view. Name the one "
              + "to put where '" + oldView.Name + "' is. Nothing was changed.";
    else if (newView.Id == oldView.Id)
        stop = "The old and the new view are both '" + oldView.Name + "', so there is nothing "
             + "to replace. Nothing was changed.";
    else if (newView.IsTemplate)
        stop = "'" + newView.Name + "' is a view TEMPLATE, and a template never goes on a "
             + "sheet. Nothing was changed.";
    else if (newView is ViewSheet)
        stop = "'" + newView.Name + "' is a sheet, and a sheet cannot go on a sheet. Nothing "
             + "was changed.";
    else if (oldView is PanelScheduleView || newView is PanelScheduleView)
        // VERSION 6: said by name - it has no viewport, so it would otherwise
        // read as "not on any sheet".
        stop = "'" + (oldView is PanelScheduleView ? oldView : newView).Name + "' is a panel schedule, and "
             + "Heron does not swap one yet - place the new one and delete the old one from the sheet. "
             + "Nothing was changed.";
    else if ((oldView is ViewSchedule) != (newView is ViewSchedule))
        stop = "'" + oldView.Name + "' and '" + newView.Name + "' are not the same kind - one "
             + "is a schedule and the other is not, and a schedule sits on a sheet by its "
             + "corner where a view sits by its centre. Nothing was changed.";

    var isSchedule = oldView is ViewSchedule;
    if (stop == null && isSchedule)
    {
        var oldSchedule = (ViewSchedule)oldView;
        var newSchedule = (ViewSchedule)newView;
        if (oldSchedule.IsTitleblockRevisionSchedule || newSchedule.IsTitleblockRevisionSchedule)
            stop = "A title block's revision schedule belongs to the title block and moves "
                 + "with it - it is not swapped here. Nothing was changed.";
#if REVIT2020 || REVIT2021
#else
        // SPLIT SCHEDULES ARE NOT REBUILT. From 2022 a schedule can be split
        // into pieces, each its own instance with the same ScheduleId, and
        // putting the whole new schedule at every piece would show it twice.
        else if (oldSchedule.IsSplit())
            stop = "'" + oldView.Name + "' is split into " + oldSchedule.GetSegmentCount()
                 + " pieces on its sheet, and Heron does not rebuild the pieces. Merge it "
                 + "back into one, then run this again. Nothing was changed.";
        else if (newSchedule.IsSplit())
            stop = "'" + newView.Name + "' is split into " + newSchedule.GetSegmentCount()
                 + " pieces, and Heron places a schedule whole. Merge it back into one, then "
                 + "run this again. Nothing was changed.";
#endif
    }

    if (stop != null)
    {
        notDone.Add(stop);
    }
    else
    {
        // Where the OLD view sits, sheet by sheet, and where the NEW one sat
        // before this run began - read once, before anything changes.
        var oldOn = new Dictionary<ElementId, List<Element>>();
        var newWasOn = new HashSet<ElementId>();
        ViewSheet newFirstSheet = null;

        if (isSchedule)
        {
            foreach (var instance in new FilteredElementCollector(doc)
                                         .OfClass(typeof(ScheduleSheetInstance))
                                         .Cast<ScheduleSheetInstance>())
            {
                if (instance == null || instance.IsTitleblockRevisionSchedule) continue;
                if (instance.ScheduleId == oldView.Id)
                {
                    if (!oldOn.ContainsKey(instance.OwnerViewId))
                        oldOn[instance.OwnerViewId] = new List<Element>();
                    oldOn[instance.OwnerViewId].Add(instance);
                }
                else if (instance.ScheduleId == newView.Id)
                {
                    newWasOn.Add(instance.OwnerViewId);
                }
            }
        }
        else
        {
            foreach (var port in new FilteredElementCollector(doc)
                                     .OfClass(typeof(Viewport))
                                     .Cast<Viewport>())
            {
                if (port == null) continue;
                if (port.ViewId == oldView.Id)
                {
                    if (!oldOn.ContainsKey(port.SheetId))
                        oldOn[port.SheetId] = new List<Element>();
                    oldOn[port.SheetId].Add(port);
                }
                else if (port.ViewId == newView.Id)
                {
                    newWasOn.Add(port.SheetId);
                    if (newFirstSheet == null) newFirstSheet = doc.GetElement(port.SheetId) as ViewSheet;
                }
            }
        }

        var sheets = new List<ViewSheet>();
        foreach (var id in oldOn.Keys)
        {
            var sheet = doc.GetElement(id) as ViewSheet;
            if (sheet != null) sheets.Add(sheet);
        }
        sheets.Sort((a, b) => string.Compare(a.SheetNumber, b.SheetNumber,
                                             StringComparison.OrdinalIgnoreCase));

        bool oneSheet = sheetId != null && sheetId != ElementId.InvalidElementId;
        if (oneSheet)
        {
            var asked = doc.GetElement(sheetId) as ViewSheet;
            sheets = sheets.Where(s => s.Id == sheetId).ToList();
            if (sheets.Count == 0)
            {
                if (asked != null) refused.Add(asked.Id);
                notDone.Add("'" + oldView.Name + "' is not on sheet "
                          + (asked == null ? "(not a sheet)" : asked.SheetNumber)
                          + ", so there is nothing there to replace. Nothing was changed.");
            }
        }
        else if (sheets.Count == 0)
        {
            notDone.Add("'" + oldView.Name + "' is not on any sheet, so there is nowhere to put '"
                      + newView.Name + "'. Nothing was changed.");
        }

        var offset = at == null ? XYZ.Zero : new XYZ(at.X, at.Y, 0.0);

        foreach (var sheet in sheets)
        {
            string why = null;
            var lines = new List<string>();
            var made = new List<ElementId>();
            var madeAt = new List<XYZ>();

            if (newWasOn.Contains(sheet.Id))
                why = "'" + newView.Name + "' is already on this sheet, and putting it here again "
                    + "would show it twice. '" + oldView.Name + "' was left where it is - take one "
                    + "off by hand if the old one is no longer wanted";

            if (why == null)
            {
                using (var attempt = new SubTransaction(doc))
                {
                    attempt.Start();
                    try
                    {
                        foreach (var old in oldOn[sheet.Id])
                        {
                            var oldId = old.Id;
                            var typeId = old.GetTypeId();
                            bool wasPinned = old.Pinned;
                            Element fresh;
                            XYZ target;
                            string title = "";

                            // THE DETAIL NUMBER, when the old viewport has one. A
                            // callout or section head elsewhere points at "3 on
                            // A101", so a plan swapped in keeps the old number. It
                            // is unique on the sheet, so it is set once the old
                            // viewport is gone.
                            string detail = null;
                            if (!isSchedule)
                            {
                                var oldDetail = old.get_Parameter(BuiltInParameter.VIEWPORT_DETAIL_NUMBER);
                                if (oldDetail != null && oldDetail.HasValue) detail = oldDetail.AsString();
                            }

                            if (isSchedule)
                            {
                                var oldInstance = (ScheduleSheetInstance)old;
                                target = oldInstance.Point + offset;
                                var rotation = oldInstance.Rotation;

                                var instance = ScheduleSheetInstance.Create(doc, sheet.Id,
                                                                            newView.Id, target);
                                if (instance == null)
                                {
                                    why = "Revit reported no error and placed nothing";
                                    break;
                                }
                                if (instance.Rotation != rotation) instance.Rotation = rotation;
                                fresh = instance;
                            }
                            else
                            {
                                // ASKED PER PLACEMENT, NOT ONCE PER SHEET. An old legend
                                // can sit on one sheet twice, and the second place is
                                // where a view that may go on a sheet once is refused.
                                if (!Viewport.CanAddViewToSheet(doc, sheet.Id, newView.Id))
                                {
                                    var elsewhere = newFirstSheet != null && newFirstSheet.Id != sheet.Id
                                        ? " - it is on sheet " + newFirstSheet.SheetNumber
                                        : "";
                                    why = "Revit will not put '" + newView.Name + "' here" + elsewhere
                                        + ". Only a legend or a schedule can be on more than one "
                                        + "sheet; duplicate the view and name the copy";
                                    break;
                                }

                                var oldPort = (Viewport)old;
                                target = oldPort.GetBoxCenter() + offset;
                                var rotation = oldPort.Rotation;
#if REVIT2020 || REVIT2021
#else
                                var labelOffset = oldPort.LabelOffset;
#endif
                                var port = Viewport.Create(doc, sheet.Id, newView.Id, target);
                                if (port == null)
                                {
                                    why = "Revit reported no error and placed nothing";
                                    break;
                                }

                                // THE OLD VIEWPORT'S TYPE - title shown or not, its line.
                                if (typeId != null && typeId != ElementId.InvalidElementId
                                    && port.GetTypeId() != typeId)
                                    port.ChangeTypeId(typeId);
                                if (port.Rotation != rotation) port.Rotation = rotation;
#if REVIT2020 || REVIT2021
                                // The title's position cannot be reached before 2022:
                                // Revit draws it where it draws a new viewport's.
                                title = ", title where Revit draws a new one - 2020 and 2021 "
                                      + "cannot move it";
#else
                                // THE TITLE'S POSITION, where 2022 and later reach it.
                                // Its line LENGTH is left as Revit draws it for the new
                                // view, because the old one's was sized to the old name.
                                try
                                {
                                    port.LabelOffset = labelOffset;
                                    title = ", title position copied";
                                }
                                catch (Exception)
                                {
                                    title = ", title position NOT copied - Revit refused it";
                                }
#endif
                                // A type or a rotation can move the box. Put it back.
                                port.SetBoxCenter(target);
                                fresh = port;
                            }

                            doc.Delete(oldId);
                            doc.Regenerate();

                            // READ BACK. What the model holds now, not what was asked.
                            if (doc.GetElement(oldId) != null)
                            {
                                why = "the old one is still on the sheet after it was deleted";
                                break;
                            }

                            XYZ landed;
                            string typeWord;
                            if (isSchedule)
                            {
                                var instance = (ScheduleSheetInstance)fresh;
                                if (instance.ScheduleId != newView.Id || instance.OwnerViewId != sheet.Id)
                                {
                                    why = "the new schedule did not read back on this sheet";
                                    break;
                                }
                                landed = instance.Point;
                            }
                            else
                            {
                                var port = (Viewport)fresh;
                                if (port.ViewId != newView.Id || port.SheetId != sheet.Id)
                                {
                                    why = "the new viewport did not read back on this sheet";
                                    break;
                                }
                                landed = port.GetBoxCenter();
                            }

                            var nowType = fresh.GetTypeId();
                            var typeElement = nowType == null || nowType == ElementId.InvalidElementId
                                ? null : doc.GetElement(nowType);
                            if (!isSchedule && typeId != null && typeId != ElementId.InvalidElementId
                                && nowType != typeId)
                            {
                                why = "the new one did not keep the old viewport type";
                                break;
                            }
                            typeWord = isSchedule
                                ? "a schedule has no viewport type - its look is its own"
                                : typeElement == null ? "no viewport type"
                                : "viewport type '" + typeElement.Name + "' kept";

                            if (!string.IsNullOrEmpty(detail))
                            {
                                var newDetail = fresh.get_Parameter(BuiltInParameter.VIEWPORT_DETAIL_NUMBER);
                                if (newDetail != null && !newDetail.IsReadOnly && newDetail.AsString() != detail)
                                {
                                    try { newDetail.Set(detail); }
                                    catch (Exception) { }
                                }
                                var nowDetail = newDetail == null ? null : newDetail.AsString();
                                typeWord += nowDetail == detail
                                    ? ", detail number " + detail + " kept"
                                    : ", detail number " + (nowDetail ?? "(none)") + " - the old "
                                      + detail + " could not be kept";
                            }

                            // PINNED AS THE OLD ONE WAS, last, once it sits in place.
                            if (wasPinned && !fresh.Pinned)
                            {
                                try { fresh.Pinned = true; }
                                catch (Exception) { }
                            }
                            if (wasPinned)
                                typeWord += fresh.Pinned ? ", pinned as before" : ", NOT pinned - the old one was";

                            // In millimetres, on the sheet's plane. 0.1 mm is the
                            // tolerance: closer than that is the same place on paper.
                            double dx = (landed.X - target.X) * 304.8;
                            double dy = (landed.Y - target.Y) * 304.8;
                            double off = Math.Sqrt(dx * dx + dy * dy);
                            if (off > 0.1)
                            {
                                why = string.Format("the new one landed {0:0.0} mm from where the old "
                                    + "one was, and 0.1 mm is the most allowed", off);
                                break;
                            }

                            double movedX = (landed.X - (target.X - offset.X)) * 304.8;
                            double movedY = (landed.Y - (target.Y - offset.Y)) * 304.8;
                            double moved = Math.Sqrt(movedX * movedX + movedY * movedY);

                            made.Add(fresh.Id);
                            madeAt.Add(landed);
                            lines.Add(string.Format("Sheet {0}: '{1}' gone, '{2}' in its place - "
                                + "{3} {4:0.0} mm from the old one, {5}{6}",
                                sheet.SheetNumber, oldView.Name, newView.Name,
                                isSchedule ? "corner" : "centre", moved, typeWord, title));
                        }

                        // The old view must be off this sheet entirely now.
                        if (why == null)
                        {
                            int left = isSchedule
                                ? new FilteredElementCollector(doc).OfClass(typeof(ScheduleSheetInstance))
                                      .Cast<ScheduleSheetInstance>()
                                      .Count(i => i.ScheduleId == oldView.Id && i.OwnerViewId == sheet.Id
                                                  && !i.IsTitleblockRevisionSchedule)
                                : new FilteredElementCollector(doc).OfClass(typeof(Viewport))
                                      .Cast<Viewport>()
                                      .Count(p => p.ViewId == oldView.Id && p.SheetId == sheet.Id);
                            if (left > 0)
                                why = "'" + oldView.Name + "' is still on the sheet " + left
                                    + " time(s) after the swap";
                        }
                    }
                    catch (Exception failure)
                    {
                        // REVIT'S OWN WORDS. The sheet is rolled back below.
                        why = "Revit refused: " + failure.Message;
                    }

                    if (why == null) attempt.Commit();
                    else attempt.RollBack();
                }
            }

            if (why != null)
            {
                refused.Add(sheet.Id);
                notDone.Add("Sheet " + sheet.SheetNumber + ": " + why
                          + ". Nothing on this sheet was changed.");
            }
            else
            {
                placed.AddRange(made);
                swapped.AddRange(lines);
                foreach (var point in madeAt) noteLanding(sheet.Id, point);
                // A plan, section or drafting view is on a sheet now and can go
                // on no other - the next sheet's refusal names this one.
                if (newFirstSheet == null) newFirstSheet = sheet;
            }
        }
    }
}

// VERSION 3. The counts, from what the model holds - never from what was asked.
placedCount = placed.Count;
distinctPositions = landedAt.Count;
