// NOT STANDALONE. Assumes `doc`, `view`, `elements`, `arrowFamilyName`,
// `arrowTypeName` and `spacingMm` are in scope, and leaves `placed`,
// `alreadyThere`, `pointsAgainst`, `doubled`, `notShown`, `noDirection`,
// `tooVertical`, `notPlaced`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). A view of arrows, one undo.
//
// THE CURVE DOES NOT KNOW WHICH WAY THE AIR GOES.
//
// A duct's location curve runs whichever way somebody drew it. The connectors
// know: one is an inlet and one an outlet, and the arrow runs from the first
// to the second; one end that knows and carries a flow is enough (version 4).
// Using the curve puts half a drawing's arrows backwards with nothing to warn
// anybody - and once printed, an arrow is read as fact.
//
// A RUN THAT WILL NOT SAY GETS NOTHING.
//
// Ductwork modelled without a system carries no direction on its connectors.
// Naming those runs is the honest answer; an arrow chosen from the geometry
// looks exactly like one that was known.
//
// VERSION 2 (2026-12-21) - NO ARROW LEFT POINTING THE WRONG WAY, AND NONE LOST
// IN SILENCE:
//   an arrow Revit places but will not turn is DELETED again - version 1 left
//   it lying along the sheet and counted it, a wrong arrow that reads as fact;
//   a placement Revit refuses, and a run too short for even one arrow, are
//   named in `notPlaced` with why - version 1 said nothing;
//   the direction is read between the run's two ENDS. A duct with branches
//   taken off its side carries a connector for each, out at the duct's edge,
//   and version 1 could draw the arrow towards one of those, off the run.
//
// ROTATE ABOUT THE VIEW'S OWN AXIS.
//
// The symbol is placed in the view and turned to line up with the run. The
// axis is the view's direction, not world Z - about Z it is right in a plain
// plan and wrong in every section and elevation, which is the kind of error
// that only shows up on one sheet.
//
// AN INACTIVE SYMBOL THROWS ON THE FIRST PLACEMENT.
//
// The classic first-use-in-a-session failure, and it looks like the family is
// wrong rather than unactivated.

const double MmToFeet = 1.0 / 304.8;

int placed = 0;
int alreadyThere = 0;
var pointsAgainst = new List<ElementId>();
var doubled = new List<ElementId>();
var notShown = new List<ElementId>();
var noDirection = new List<ElementId>();
var tooVertical = new List<ElementId>();
string refused = "";
string notPlaced = "";
var why = new List<string>();
// VERSION 3: what was left alone, and what the modeller does about it, in words.
var findings = new List<string>();

double spacing = spacingMm * MmToFeet;

FamilySymbol arrow = null;
foreach (var element in new FilteredElementCollector(doc)
             .OfClass(typeof(FamilySymbol)))
{
    var symbol = element as FamilySymbol;
    if (symbol == null) continue;
    string family = "";
    string type = "";
    try { family = symbol.FamilyName ?? ""; } catch { }
    try { type = symbol.Name ?? ""; } catch { }

    if (string.Equals(family, (arrowFamilyName ?? "").Trim(), StringComparison.OrdinalIgnoreCase) &&
        string.Equals(type, (arrowTypeName ?? "").Trim(), StringComparison.OrdinalIgnoreCase))
    {
        arrow = symbol;
        break;
    }
}

if (arrow == null)
{
    refused = "No symbol '" + arrowFamilyName + " : " + arrowTypeName + "' is loaded. This fragment " +
              "places an arrow family that is already in the project and loads nothing - the arrow is a " +
              "drawing-office standard, not something to invent here.";
}
else if (spacing <= 0)
{
    refused = "A spacing of zero or less would place arrows for ever, or none at all.";
}

// WHAT THE VIEW SHOWS, asked of the view itself.
var listed = new HashSet<ElementId>();
if (refused.Length == 0)
{
    try
    {
        using (var inView = new FilteredElementCollector(doc, view.Id))
            foreach (var id in inView.WhereElementIsNotElementType().ToElementIds()) listed.Add(id);
    }
    catch (Exception ex)
    {
        refused = "Revit would not say what '" + view.Name + "' shows, so nothing was placed: " + ex.Message;
    }
}

if (refused.Length == 0)
{
    int notARun = 0, endsDisagree = 0, oneEndOnly = 0;

    // The arrows of this type this view already holds: where, and which way.
    var standing = new List<XYZ>();
    var standingWays = new List<XYZ>();
    var standingIds = new List<ElementId>();
    foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(FamilyInstance)))
    {
        var there = element as FamilyInstance;
        if (there == null || there.OwnerViewId != view.Id) continue;
        try
        {
            if (there.Symbol == null || there.Symbol.Id != arrow.Id) continue;
            var spot = there.Location as LocationPoint;
            if (spot == null) continue;
            var at = spot.Point;
            var way = there.GetTransform().BasisX;
            standing.Add(at);
            standingWays.Add(way);
            standingIds.Add(there.Id);
        }
        catch { }
    }
    int stoodBefore = standing.Count;
    // By place in that list: the arrows a run asked for agrees with, those one
    // points against, and the places that hold more than one.
    var right = new HashSet<int>();
    var against = new HashSet<int>();
    var crowded = new HashSet<int>();
    var blocked = new List<KeyValuePair<ElementId, int>>();
    int shared = 0, shown = 0;

    var asked = new HashSet<ElementId>();
    foreach (var element in elements)
    {
        if (element == null || !asked.Add(element.Id)) continue;

        var location = element.Location as LocationCurve;
        Line run = location != null ? location.Curve as Line : null;
        if (run == null || !(element is MEPCurve)) { notARun++; noDirection.Add(element.Id); continue; }

        // VERSION 7: a run of another level, or cut away or hidden here, has
        // nothing in this view for an arrow to lie on.
        if (!listed.Contains(element.Id)) { notShown.Add(element.Id); continue; }
        shown++;

        // Which way the flow goes, from the connectors.
        XYZ from = null, to = null;
        var ends = new List<XYZ>();
        var endFlows = new List<double>();
        int waysIn = 0, waysOut = 0, knownEnd = -1;
        // The branches off its side: how much they take out and bring in, and
        // whether every one of them says which.
        double branchesOut = 0, branchesIn = 0;
        bool branchesSay = true;
        ConnectorManager manager = null;
        var curve = element as MEPCurve;
        if (curve != null) { try { manager = curve.ConnectorManager; } catch { } }

        if (manager != null)
        {
            ConnectorSet set = null;
            try { set = manager.Connectors; } catch { }
            if (set != null)
            {
                foreach (Connector connector in set)
                {
                    if (connector == null) continue;
                    // The run's own ends give the way, never a branch off its side.
                    bool isEnd = false;
                    try { isEnd = connector.ConnectorType == ConnectorType.End; } catch { }
                    if (isEnd)
                    {
                        try { ends.Add(connector.Origin); endFlows.Add(0); } catch { continue; }
                    }
                    bool goesIn = false, goesOut = false;
                    try
                    {
                        goesIn = connector.Direction == FlowDirectionType.In;
                        goesOut = connector.Direction == FlowDirectionType.Out;
                    }
                    catch { }
                    double amount = 0;
                    try { amount = Math.Abs(connector.Flow); } catch { }
                    if (isEnd)
                    {
                        endFlows[endFlows.Count - 1] = amount;
                        if (goesIn) { from = connector.Origin; waysIn++; knownEnd = ends.Count - 1; }
                        if (goesOut) { to = connector.Origin; waysOut++; knownEnd = ends.Count - 1; }
                    }
                    else if (goesIn) branchesIn += amount;
                    else if (goesOut) branchesOut += amount;
                    else branchesSay = false;
                }
            }
        }

        if (waysIn > 1 || waysOut > 1) { endsDisagree++; noDirection.Add(element.Id); continue; }

        // VERSION 4 (2026-12-27, row 5b-2487): ONE END THAT KNOWS IS ENOUGH. What
        // comes in at one end goes out at the other, so an end that carries a flow
        // and says In or Out gives the way, though the other end is open or says
        // nothing. With branches between, it holds only while they take no more
        // than came in (or, the other way about, bring no more than goes out) - past
        // that the far end is feeding too, and an arrow would be a guess.
        if (waysIn + waysOut == 1)
        {
            double flowing = endFlows[knownEnd];
            bool enough = waysIn == 1
                ? branchesIn == 0 && branchesOut <= flowing * 1.001
                : branchesOut == 0 && branchesIn <= flowing * 1.001;
            if (ends.Count == 2 && flowing > 1e-9 && branchesSay && enough)
            {
                if (waysIn == 1) to = ends[1 - knownEnd];
                else from = ends[1 - knownEnd];
            }
            else if (flowing > 1e-9)
            {
                oneEndOnly++;
                noDirection.Add(element.Id);
                continue;
            }
        }

        if (from == null || to == null) { noDirection.Add(element.Id); continue; }

        var flow = to - from;
        if (flow.GetLength() < 1e-9) { noDirection.Add(element.Id); continue; }
        flow = flow.Normalize();

        // Flat in the view's plane. A run pointing at the reader has almost
        // nothing left after this, and an arrow drawn from it is nonsense.
        var flat = flow - view.ViewDirection.Multiply(flow.DotProduct(view.ViewDirection));
        if (flat.GetLength() < 0.2) { tooVertical.Add(element.Id); continue; }
        flat = flat.Normalize();

        double length = run.Length;
        double angle = Math.Atan2(flat.DotProduct(view.UpDirection), flat.DotProduct(view.RightDirection));

        if (length <= spacing / 2.0)
        {
            why.Add(element.Id + ": " + Math.Round(length / MmToFeet) + " mm long, too short for an arrow at "
                + "this spacing");
            continue;
        }
        int refusedHere = 0;
        string lastReason = "";

        // Start half a spacing in, so an arrow does not sit on a fitting.
        for (double along = spacing / 2.0; along < length; along += spacing)
        {
            XYZ point;
            try { point = run.Evaluate(along / length, true); }
            catch (Exception ex) { refusedHere++; lastReason = ex.Message; break; }

            // NEVER DOUBLED (version 5, row 5b-2489): an arrow of this type already
            // at this point, seen in the view, is left as it was - and said on its
            // own when it points against the flow. One lying across belongs to
            // another run that passes here, so this run still gets its own.
            // Every arrow at the point is looked at (version 6), so one that points
            // against is named though a right one lies on it.
            // One this call has just placed counts as well (version 7): two runs one
            // above the other have one place in the view, so one arrow.
            int first = -1, lowest = -1;
            var facing = new List<int>();
            int here = 0;
            for (int k = 0; k < standing.Count; k++)
            {
                var apart = standing[k] - point;
                apart = apart - view.ViewDirection.Multiply(apart.DotProduct(view.ViewDirection));
                if (apart.GetLength() > 5.0 * MmToFeet) continue;
                double agrees = standingWays[k].DotProduct(flat);
                if (Math.Abs(agrees) <= 0.99) continue;
                here++;
                if (lowest < 0) lowest = k;
                if (agrees < 0) facing.Add(k);
                else if (first < 0) first = k;
                else
                {
                    right.Add(k);
                    if (!doubled.Contains(standingIds[k])) doubled.Add(standingIds[k]);
                }
            }
            // A PLACE IS COUNTED ONCE, however many runs pass over it.
            if (here > 1) crowded.Add(lowest);
            foreach (int k in facing) against.Add(k);
            if (first >= 0)
            {
                if (!right.Add(first)) shared++;
                else if (first < stoodBefore) alreadyThere++;
                continue;
            }
            if (facing.Count > 0) { blocked.Add(new KeyValuePair<ElementId, int>(element.Id, facing[0])); continue; }

            // VERSION 3 (2026-12-27, row 5b-2486): the type is made ready here, once a
            // place is found that takes an arrow. Version 2 did it first, so a call
            // with none still changed the project. A failure here stops the call.
            if (!arrow.IsActive) { arrow.Activate(); doc.Regenerate(); }

            FamilyInstance instance = null;
            try { instance = doc.Create.NewFamilyInstance(point, arrow, view); }
            catch (Exception ex) { refusedHere++; lastReason = ex.Message; continue; }
            if (instance == null) { refusedHere++; lastReason = "Revit returned no arrow"; continue; }

            if (Math.Abs(angle) > 1e-9)
            {
                try
                {
                    var axis = Line.CreateBound(point, point + view.ViewDirection);
                    ElementTransformUtils.RotateElement(doc, instance.Id, axis, angle);
                }
                catch (Exception ex)
                {
                    // Lying across the view it would show a direction nobody
                    // checked, so it does not stay.
                    refusedHere++;
                    lastReason = "Revit would not turn the arrow - " + ex.Message;
                    try { doc.Delete(instance.Id); }
                    catch { lastReason += " - and it is STILL on the drawing, id " + instance.Id; }
                    continue;
                }
            }

            placed++;
            right.Add(standing.Count);
            standing.Add(point);
            standingWays.Add(flat);
            standingIds.Add(instance.Id);
        }
        if (refusedHere > 0)
            why.Add(element.Id + ": " + refusedHere + " arrow(s) not placed - " + lastReason);
    }

    // VERSION 8 (2026-12-28, row 5b-2459): THE TURN IS READ, NOT TAKEN AS MADE. Each
    // arrow placed is looked at after one regeneration; one that does not point with
    // the flow is deleted again and named, as one Revit refuses to turn is.
    if (placed > 0) doc.Regenerate();
    int notTurned = 0;
    for (int k = stoodBefore; k < standing.Count; k++)
    {
        double agrees = double.NaN;
        try { agrees = ((FamilyInstance)doc.GetElement(standingIds[k])).GetTransform().BasisX.Normalize().DotProduct(standingWays[k]); }
        catch (Exception) { }
        if (agrees > 0.999) continue;
        placed--;
        notTurned++;
        right.Remove(k);
        try { doc.Delete(standingIds[k]); }
        catch (Exception) { why.Add("arrow " + standingIds[k] + " points the wrong way and is STILL on the drawing - delete it"); }
    }
    if (notTurned > 0)
        why.Add(notTurned + " arrow(s) read back pointing another way than the flow, though Revit took the turn, and were "
            + "taken off again - look at the arrow family: its symbol must be free to turn in the view");
    // Against the flow of every run asked for that passes there. An arrow that is
    // right for one of them is not wrong, only not this other run's.
    foreach (int k in against.OrderBy(k => k)) if (!right.Contains(k)) pointsAgainst.Add(standingIds[k]);
    var opposite = blocked.Where(one => right.Contains(one.Value)).Select(one => one.Key).ToList();

    if (shown == 0 && notShown.Count > 0)
        refused = "None of the " + notShown.Count + " run(s) given is shown in '" + view.Name + "', so nothing was placed. An "
            + "arrow belongs to one view: name the view that shows them, or give the runs this view shows.";
    else if (notShown.Count > 0)
        findings.Add(notShown.Count + " run(s) are not shown in '" + view.Name + "', so they take no arrow there. The ids are in "
            + "notShown.");
    if (shared > 0)
        findings.Add(shared + " point(s) lie over or under a run that goes the same way and has its arrow there, so that one "
            + "arrow stands for both.");
    if (opposite.Count > 0)
        findings.Add(opposite.Count + " point(s) lie over or under a run that goes the OTHER way and has its arrow there, so no "
            + "second one was laid on it: two arrows on each other read as one. Runs " + string.Join(", ",
                opposite.Distinct().Take(10).Select(id => id.ToString())) + (opposite.Distinct().Count() > 10
                ? " and more" : "") + ". A section shows both.");
    if (alreadyThere > 0)
        findings.Add(alreadyThere + " arrow(s) of this type are already there, at the same point in this view and pointing the "
            + "same way, so no second one was laid on them.");
    if (pointsAgainst.Count > 0)
        findings.Add(pointsAgainst.Count + " arrow(s) of this type are already there but point AGAINST the flow as Revit has it "
            + "now. They were left as they were: each is wrong, or belongs to a run above or below this one. Check them, "
            + "delete the wrong ones and run this again. The ids are in pointsAgainst.");
    if (crowded.Count > 0)
        findings.Add(crowded.Count + " place(s) in this view hold more than one arrow of this type, one on the other."
            + (doubled.Count > 0 ? " " + doubled.Count + " of the arrows only repeat another that points the same way; "
                + "their ids are in doubled, to delete." : ""));
    if (notARun > 0)
        findings.Add(notARun + " element(s) are not a straight duct, pipe, conduit or tray, so they take no flow arrow.");
    if (endsDisagree > 0)
        findings.Add(endsDisagree + " straight run(s) have both ends saying In, or both saying Out, so the flow meets or parts "
            + "inside them and no arrow was drawn. The ids are in noDirection.");
    if (oneEndOnly > 0)
        findings.Add(oneEndOnly + " straight run(s) know the way at one end only, and the branches between do not settle the "
            + "other, so no arrow was drawn. The ids are in noDirection.");
    int noFlowKnown = noDirection.Count - notARun - endsDisagree - oneEndOnly;
    if (noFlowKnown > 0)
        findings.Add(noFlowKnown + " straight run(s) have no flow direction in Revit, so no arrow was "
            + "drawn - which way it points would be a guess. Revit knows it once the run is connected, in one system, to "
            + "the terminals or equipment that give and take the flow. The ids are in noDirection.");
    if (tooVertical.Count > 0)
        findings.Add(tooVertical.Count + " run(s) go straight towards or away from the reader in this view, so they take no arrow.");
    // VERSION 9 (row 5b-2812): the turn is read back, the drawing in the family is not.
    if (placed > 0)
        findings.Add("'" + arrowFamilyName + "' has to be drawn pointing RIGHT in its family: each arrow is turned from there, "
            + "and Heron cannot see which way it is drawn. Look at one arrow. If it lies across its run, turn the drawing in "
            + "the family.");
    if (why.Count > 0)
        notPlaced = string.Join("; ", why.Take(20)) + (why.Count > 20 ? "; and " + (why.Count - 20) + " more run(s)" : "");
}
