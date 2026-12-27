// NOT STANDALONE. Assumes `doc`, `views`, `angle` and `matchView` are in scope;
// leaves `rotated`, `rotatedViews`, `report`, `leftOut` and `refused` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// WHY AN ELEMENT IS TURNED, AND NOT THE CROP BOX. `View.CropBox` can be set, but
// Revit takes only its size from what is given and ignores its rotation. What
// turns a plan by hand - click the crop region, Rotate - is an ELEMENT: the crop
// region itself. Revit's API names no call that hands it over, so it is LOOKED
// FOR, two ways, and used only when exactly one element answers:
//
//   1. the element other than the view whose own "Id" value is this view's id;
//   2. else, what the view shows with its crop region visible and does not show
//      with it hidden.
//
// THE VIEW IS ASKED AFTERWARDS. `View.RightDirection` is which way the view's own
// right-hand side points in the model. It must have turned by the angle asked,
// or everything done to that view is taken back and it is named. So the wrong
// element can never be left turned, whatever the search found.
//
// PLANS ONLY. A section or an elevation looks along its own mark: turn the mark.
// A 3D view is turned by its camera. Neither is named a tool here: no card has
// been seen to do either.

var rotated = 0;
var rotatedViews = new List<ElementId>();
var report = new List<string>();
var leftOut = new List<string>();
var refused = "";

Func<double, string> degrees = value => Math.Round(value, 2)
    .ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + " degrees";

// The angle a plan stands at: from the project's X to the view's right-hand
// side, anti-clockwise as seen from above, -180 to 180.
Func<View, double> standsAt = v => Math.Atan2(v.RightDirection.Y, v.RightDirection.X) * 180.0 / Math.PI;
// The same angle brought between -180 and 180.
Func<double, double> within = value =>
{
    var turned = value % 360.0;
    if (turned > 180.0) turned -= 360.0;
    if (turned <= -180.0) turned += 360.0;
    return turned;
};
Func<View, bool> isPlan = v => v != null && (v.ViewType == ViewType.FloorPlan || v.ViewType == ViewType.CeilingPlan
    || v.ViewType == ViewType.EngineeringPlan || v.ViewType == ViewType.AreaPlan);

// ---- what was asked, read before anything is touched ------------------------

var typedAngle = (angle ?? "").Trim().Replace("\u00B0", "").Trim();
if (typedAngle.EndsWith("degrees", StringComparison.OrdinalIgnoreCase))
    typedAngle = typedAngle.Substring(0, typedAngle.Length - "degrees".Length).Trim();
var straight = string.Equals(typedAngle, "straight", StringComparison.OrdinalIgnoreCase);
var turn = 0.0;

if (views == null || views.Count == 0)
    refused = "No view was named, so nothing was turned.";
else if (typedAngle.Length == 0 && matchView == null)
    refused = "Say how far to turn the view - an angle in degrees, anti-clockwise, such as 30 or -30 - or 'straight' "
        + "to put it back, or a view to match. Nothing was turned.";
else if (typedAngle.Length > 0 && matchView != null)
    refused = "Say an angle or a view to match, not both. Nothing was turned.";
else if (matchView != null && !isPlan(matchView))
    refused = string.Format("'{0}' is not a plan ({1}), so there is no plan rotation to match. Nothing was turned.",
        matchView.Name, matchView.ViewType);
else if (matchView == null && !straight
         && (!double.TryParse(typedAngle, System.Globalization.NumberStyles.Float,
                 System.Globalization.CultureInfo.InvariantCulture, out turn)
             || double.IsNaN(turn) || double.IsInfinity(turn)))
    refused = string.Format("'{0}' is not an angle. Type degrees, such as 30 or -22.5, or 'straight'. Nothing was "
        + "turned.", angle);
else if (matchView == null && !straight && Math.Abs(within(turn)) < 0.01)
    refused = string.Format("{0} turns nothing. Type 'straight' to put a turned plan back.", degrees(turn));

// Elements a view shows, by id - for the second way of finding the crop region.
Func<View, HashSet<ElementId>> shownIn = v =>
    new HashSet<ElementId>(new FilteredElementCollector(doc, v.Id).ToElementIds());

// A FAILED REBUILD STOPS THE WHOLE CALL. Revit's reference: after one the model
// may not even be read, so the next plan is never tried.
var rebuildFailed = false;
Action rebuild = () =>
{
    try { doc.Regenerate(); }
    catch (Exception) { rebuildFailed = true; throw; }
};

if (refused.Length == 0)
{
    var done = new HashSet<ElementId>();
    foreach (var planView in views)
    {
        if (planView == null || !done.Add(planView.Id)) continue;
        var label = "'" + planView.Name + "'";

        // ---- the ones left alone, each said ---------------------------------
        if (planView.IsTemplate) { leftOut.Add(label + " is a view template - it has no crop region of its own"); continue; }
        if (!isPlan(planView))
        {
            leftOut.Add(string.Format("{0} is not a plan ({1}). {2}", label, planView.ViewType,
                planView.ViewType == ViewType.Section || planView.ViewType == ViewType.Elevation
                    || planView.ViewType == ViewType.Detail
                    ? "It looks along its own mark: turn the mark instead, in a plan that shows it"
                    : planView.ViewType == ViewType.ThreeD ? "A 3D view is turned by its camera, not by its crop"
                    : "It has no crop region that turns"));
            continue;
        }
        var primaryId = planView.GetPrimaryViewId();
        if (primaryId != null && primaryId != ElementId.InvalidElementId)
        {
            var primary = doc.GetElement(primaryId);
            leftOut.Add(string.Format("{0} is a dependent view and stands as its primary view does - turn '{1}'", label,
                primary == null ? "its primary view" : primary.Name));
            continue;
        }
        var scopeSlot = planView.get_Parameter(BuiltInParameter.VIEWER_VOLUME_OF_INTEREST_CROP);
        var scopeBox = scopeSlot == null ? null : doc.GetElement(scopeSlot.AsElementId());
        if (scopeBox != null)
        {
            leftOut.Add(string.Format("{0} takes its crop from the scope box '{1}'. Turn the scope box, or set the "
                + "view's Scope Box to None first", label, scopeBox.Name));
            continue;
        }
        if (doc.IsWorkshared)
        {
            string holder;
            if (WorksharingUtils.GetCheckoutStatus(doc, planView.Id, out holder) == CheckoutStatus.OwnedByOtherUser)
            {
                leftOut.Add(string.Format("{0} is borrowed by {1}", label, holder));
                continue;
            }
        }
        var before = standsAt(planView);
        var by = straight ? within(-before) : matchView != null ? within(standsAt(matchView) - before) : within(turn);
        if (Math.Abs(by) < 0.01)
        {
            report.Add(string.Format("{0} already stands at {1} - nothing to turn", label, degrees(before)));
            continue;
        }

        // ---- turned, read back, and taken back if it is not what was asked --
        using (var step = new SubTransaction(doc))
        {
            step.Start();
            var why = "";
            try
            {
                var wasActive = planView.CropBoxActive;
                var wasVisible = planView.CropBoxVisible;
                // The tags, dimensions and text of this view: none may be lost.
                var drawnHere = new FilteredElementCollector(doc).WherePasses(new ElementOwnerViewFilter(planView.Id))
                    .ToElementIds();

                var sameId = new ElementParameterFilter(ParameterFilterRuleFactory.CreateEqualsRule(
                    new ElementId(BuiltInParameter.ID_PARAM), planView.Id));
                var found = new FilteredElementCollector(doc).WhereElementIsNotElementType().WherePasses(sameId)
                    .Where(e => e.Id != planView.Id && !(e is View)).Select(e => e.Id).ToList();
                if (found.Count != 1)
                {
                    planView.CropBoxVisible = false;
                    rebuild();
                    var without = shownIn(planView);
                    planView.CropBoxActive = true;
                    planView.CropBoxVisible = true;
                    rebuild();
                    found = shownIn(planView).Where(id => !without.Contains(id)).ToList();
                }

                if (found.Count != 1)
                    why = "its crop region could not be told apart (" + found.Count + " elements answered)";
                else
                {
                    var box = planView.CropBox;
                    var middle = box.Transform.OfPoint((box.Min + box.Max) / 2.0);
                    ElementTransformUtils.RotateElement(doc, found[0], Line.CreateUnbound(middle, XYZ.BasisZ),
                        by * Math.PI / 180.0);
                    if (planView.CropBoxActive != wasActive) planView.CropBoxActive = wasActive;
                    if (planView.CropBoxVisible != wasVisible) planView.CropBoxVisible = wasVisible;
                    rebuild();

                    var after = standsAt(planView);
                    var lost = drawnHere.Count(id => doc.GetElement(id) == null);
                    if (Math.Abs(within(after - before - by)) > 0.01)
                        why = string.Format("Revit left it at {0} where {1} was asked", degrees(after),
                            degrees(within(before + by)));
                    else if (lost > 0)
                        why = string.Format("turning it would lose {0} thing(s) drawn in the view, such as a tag or a "
                            + "dimension", lost);
                    else
                    {
                        var line = string.Format("{0}: crop region turned by {1}, from {2} to {3}, read back", label,
                            degrees(by), degrees(before), degrees(after));
                        // 'straight' is square to the project's X. The view's own
                        // Orientation (Project North, True North) is said beside it.
                        var north = planView.get_Parameter(BuiltInParameter.PLAN_VIEW_NORTH);
                        if (straight && north != null && !string.IsNullOrEmpty(north.AsValueString()))
                            line += string.Format(". Its Orientation reads '{0}'", north.AsValueString());
                        var dependents = planView.GetDependentViewIds();
                        if (dependents != null && dependents.Count > 0)
                            line += string.Format(". It has {0} dependent view(s), which stand as it does: {1}",
                                dependents.Count, string.Join(", ", dependents.Select(id => doc.GetElement(id))
                                    .Where(e => e != null).Select(e => "'" + e.Name + "'")));
                        var sheet = planView.get_Parameter(BuiltInParameter.VIEWPORT_SHEET_NUMBER);
                        if (sheet != null && !string.IsNullOrEmpty(sheet.AsString()))
                            line += string.Format(". It is on sheet {0} - look at how it sits there now",
                                sheet.AsString());
                        var words = drawnHere.Select(id => doc.GetElement(id))
                            .Count(e => e is TextNote || e is IndependentTag || e is SpatialElementTag);
                        if (words > 0)
                            line += string.Format(". {0} text note(s) and tag(s) are drawn in it - look at how they read "
                                + "and where they sit now", words);
                        // Kept only now, when everything the answer says is read.
                        step.Commit();
                        rotated++;
                        rotatedViews.Add(planView.Id);
                        report.Add(line);
                    }
                }
            }
            catch (Exception thrown)
            {
                if (rebuildFailed)
                    throw new InvalidOperationException("Revit could not rebuild the model while " + label
                        + " was turned, so the whole call was stopped and no plan is turned.", thrown);
                why = "Revit would not turn it: " + thrown.Message;
            }
            if (why.Length > 0)
            {
                if (step.GetStatus() == TransactionStatus.Started) step.RollBack();
                leftOut.Add(label + ": " + why.TrimEnd('.') + ". It was put back as it was");
            }
        }
    }

    if (rotated == 0 && report.Count == 0)
        refused = "No view was turned. " + string.Join(". ", leftOut) + ".";
}
