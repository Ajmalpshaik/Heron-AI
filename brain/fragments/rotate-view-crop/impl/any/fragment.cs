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
// A DEPENDENT VIEW IS TURNED LIKE ANY OTHER. Whether its primary and its sister
// views then turn with it - or a primary's dependents with the primary - is
// written nowhere in Revit's reference. On Revit 2024 each turned alone; no other
// release has been run. So each of them is asked which way it stands before and
// after. One that turned and was not handed in takes the step back, and it is
// named; what is said of the others was read.
//
// WHERE EACH VIEW SHOULD END IS WORKED OUT BEFORE THE FIRST TURN, and a primary
// goes before its dependents. If a dependent did go round with its primary, it is
// then only brought to its own place, never turned by the angle twice.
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
else if (matchView != null && matchView.IsTemplate)
    refused = string.Format("'{0}' is a view template, and a template stands no way of its own. Name a plan to match. "
        + "Nothing was turned.", matchView.Name);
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

// The views that belong together with one: its primary, and every dependent of
// that primary or of its own.
Func<View, List<View>> relativesOf = v =>
{
    var primary = doc.GetElement(v.GetPrimaryViewId()) as View;
    var top = primary ?? v;
    return new[] { top }.Concat(top.GetDependentViewIds().Select(id => doc.GetElement(id) as View))
        .Where(other => other != null && other.Id != v.Id).ToList();
};
// Null when Revit will not say. It is then said to be not read, never unchanged.
Func<View, double?> readStand = v =>
{
    try { return standsAt(v); }
    catch (Exception) { return null; }
};

if (refused.Length == 0)
{
    var done = new HashSet<ElementId>();
    // Those that will be turned, with where each stood and where each should end.
    var toTurn = new List<View>();
    var stood = new Dictionary<ElementId, double>();
    var target = new Dictionary<ElementId, double>();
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
        stood[planView.Id] = standsAt(planView);
        target[planView.Id] = straight ? 0.0 : matchView != null ? standsAt(matchView)
            : within(stood[planView.Id] + turn);
        toTurn.Add(planView);
    }

    // Primaries first: a dependent handed in too is brought to its own place after.
    var finished = new HashSet<ElementId>();
    foreach (var planView in toTurn.OrderBy(v => v.GetPrimaryViewId() == ElementId.InvalidElementId ? 0 : 1).ToList())
    {
        finished.Add(planView.Id);
        var label = "'" + planView.Name + "'";
        var before = standsAt(planView);
        var by = within(target[planView.Id] - before);
        if (Math.Abs(by) < 0.01)
        {
            if (Math.Abs(within(before - stood[planView.Id])) > 0.01)
            {
                rotated++;
                rotatedViews.Add(planView.Id);
                report.Add(string.Format("{0}: turned together with its primary view, from {1} to {2}, read back", label,
                    degrees(stood[planView.Id]), degrees(before)));
            }
            else report.Add(string.Format("{0} already stands at {1} - nothing to turn", label, degrees(before)));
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
                var relatives = relativesOf(planView);
                var stoodThen = relatives.ToDictionary(v => v.Id, v => readStand(v));
                // The tags, dimensions and text of this view, and of the views
                // that belong with it: none may be lost.
                var drawnHere = new[] { planView }.Concat(relatives).SelectMany(v => new FilteredElementCollector(doc)
                    .WherePasses(new ElementOwnerViewFilter(v.Id)).ToElementIds()).Distinct().ToList();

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
                    // Which of the views that belong with it turned too. One handed
                    // in and still to come is brought to its own place next; one
                    // already done, or never handed in, must stand as it did.
                    var notRead = new List<string>();
                    var turnedToo = new List<View>();
                    foreach (var other in relatives)
                    {
                        var now = readStand(other);
                        if (now == null || stoodThen[other.Id] == null) notRead.Add("'" + other.Name + "'");
                        else if (Math.Abs(within(now.Value - stoodThen[other.Id].Value)) > 0.01) turnedToo.Add(other);
                    }
                    var unasked = turnedToo.Where(v => !target.ContainsKey(v.Id)).Select(v => "'" + v.Name + "'").ToList();
                    var moved = turnedToo.Where(v => finished.Contains(v.Id)).Select(v => "'" + v.Name + "'").ToList();
                    if (Math.Abs(within(after - before - by)) > 0.01)
                        why = string.Format("Revit left it at {0} where {1} was asked", degrees(after),
                            degrees(within(before + by)));
                    else if (unasked.Count > 0)
                        why = string.Format("turning it turned {0} too, which belong(s) with it - to turn them all, name "
                            + "every one of them in the same call", string.Join(", ", unasked));
                    else if (moved.Count > 0)
                        why = string.Format("turning it would also turn {0}, which this call had finished with",
                            string.Join(", ", moved));
                    else if (lost > 0)
                        why = string.Format("turning it would lose {0} thing(s) drawn in the view, such as a tag or a "
                            + "dimension", lost);
                    else
                    {
                        var line = string.Format("{0}: crop region turned by {1}, from {2} to {3}, read back", label,
                            degrees(by), degrees(before), degrees(after));
                        // VERSION 2: a crop turned one way shows the drawing turned
                        // the other way, seen on Revit 2024.
                        line += string.Format(". {0} is {1}, so the drawing in the view looks turned {2} {3}",
                            by < 0 ? "A minus angle" : "A plus angle", by < 0 ? "clockwise" : "anti-clockwise",
                            degrees(Math.Abs(by)), by < 0 ? "anti-clockwise" : "clockwise");
                        // 'straight' is square to the project's X. The view's own
                        // Orientation (Project North, True North) is said beside it.
                        var north = planView.get_Parameter(BuiltInParameter.PLAN_VIEW_NORTH);
                        if (straight && north != null && !string.IsNullOrEmpty(north.AsValueString()))
                            line += string.Format(". Its Orientation reads '{0}'", north.AsValueString());
                        // Its primary, sister and dependent views, each as read.
                        var asBefore = relatives.Count - turnedToo.Count - notRead.Count;
                        if (asBefore > 0)
                            line += string.Format(". {0} view(s) that belong with it - its primary or dependent views - "
                                + "stand as before, read back", asBefore);
                        if (turnedToo.Count > 0)
                            line += string.Format(". Turned with it, and asked for too: {0}", string.Join(", ",
                                turnedToo.Select(v => "'" + v.Name + "'")));
                        if (notRead.Count > 0)
                            line += string.Format(". NOT READ: how {0} stand(s) now - look at it",
                                string.Join(", ", notRead));
                        // A callout is a view with a box drawn in another view, and
                        // that box turns with it: seen on Revit 2024 (row 5b-2813).
                        // It is not read here, so the answer sends the reader to it.
                        var parentName = planView.get_Parameter(BuiltInParameter.SECTION_PARENT_VIEW_NAME);
                        var drawnIn = parentName == null ? "" : parentName.AsString() ?? parentName.AsValueString() ?? "";
                        if (drawnIn.Length > 0)
                            line += string.Format(". It is a callout in '{0}', and its box there turns with it (seen on "
                                + "Revit 2024). That box was NOT READ - look at it in '{0}'", drawnIn);
                        var sheet = planView.get_Parameter(BuiltInParameter.VIEWPORT_SHEET_NUMBER);
                        if (sheet != null && !string.IsNullOrEmpty(sheet.AsString()))
                            line += string.Format(". It is on sheet {0} - look at how it sits there now",
                                sheet.AsString());
                        var words = drawnHere.Select(id => doc.GetElement(id))
                            .Count(e => e is TextNote || e is IndependentTag || e is SpatialElementTag);
                        if (words > 0)
                            line += string.Format(". {0} text note(s) and tag(s) are drawn in it{1} - look at how they "
                                + "read and where they sit now", words, relatives.Count == 0 ? ""
                                    : " or in the views that belong with it");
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
                // One that had gone round with its primary goes back to there.
                leftOut.Add(label + ": " + why.TrimEnd('.') + (Math.Abs(within(before - stood[planView.Id])) > 0.01
                    ? ". Only its own step was put back: it stands where turning its primary view left it"
                    : ". It was put back as it was"));
            }
        }
    }

    // One handed in that went round with its primary and could not then be brought
    // to its own place. Its own step was put back; the primary's was not.
    foreach (var planView in toTurn.Where(v => !rotatedViews.Contains(v.Id)))
    {
        var now = standsAt(planView);
        if (Math.Abs(within(now - stood[planView.Id])) > 0.01)
            report.Add(string.Format("NOT AS ASKED: '{0}' turned together with its primary view, from {1} to {2}, and "
                + "could not then be brought to {3}. One Undo takes the whole call back", planView.Name,
                degrees(stood[planView.Id]), degrees(now), degrees(target[planView.Id])));
    }

    if (rotated == 0 && report.Count == 0)
        refused = "No view was turned. " + string.Join(". ", leftOut) + ".";
}
