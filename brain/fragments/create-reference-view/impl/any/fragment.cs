// NOT STANDALONE. Assumes `doc`, `kind`, `parentView`, `referencedView`, `start`
// and `end` are in scope; leaves `created`, `placed` and `refused` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// A REFERENCE MARK MAKES NO NEW VIEW. It is the section, callout or elevation
// drawn with "Reference Other View" ticked: a mark that opens a view already
// there. CREATE_SECTION_VIEW, CREATE_CALLOUT and the elevation cards make a view.
//
// REVIT HANDS NOTHING BACK for two of the three, so what was made is found by
// asking the parent view for its reference marks before and after. Exactly one
// new one, opening the view named, is success. Anything else is taken back - an
// elevation's marker with it, because a marker with nothing on it is a circle on
// a drawing that opens nothing.
//
// WHAT CAN POINT AT WHAT is Revit's own table, read from its API reference and
// asked here first, so a refusal is in plain words. For an ELEVATION its
// reference gives no table - only that some views "cannot be referenced by
// elevations" - so Revit is asked, its own sentence is passed on, and the
// marker is taken back with the rest.

var created = new List<ElementId>();
var placed = "";
var refused = "";

var typedKind = (kind ?? "").Trim().ToLowerInvariant();
if (typedKind.StartsWith("reference ")) typedKind = typedKind.Substring("reference ".Length).Trim();

// "x,y" or "x,y,z" in millimetres, as every other point is typed.
Func<string, XYZ> pointFrom = text =>
{
    var numbers = new List<double>();
    foreach (var part in (text ?? "").Split(','))
    {
        double value;
        if (!double.TryParse(part.Trim(), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out value)
            || double.IsNaN(value) || double.IsInfinity(value)) return null;
        numbers.Add(value / 304.8);
    }
    return numbers.Count == 2 ? new XYZ(numbers[0], numbers[1], 0)
        : numbers.Count == 3 ? new XYZ(numbers[0], numbers[1], numbers[2]) : null;
};
Func<View, bool> isPlan = v => v.ViewType == ViewType.FloorPlan || v.ViewType == ViewType.CeilingPlan
    || v.ViewType == ViewType.EngineeringPlan;
Func<View, bool> isDrafting = v => v.ViewType == ViewType.DraftingView;

var from = pointFrom(start);
var to = pointFrom(end);

if (doc.IsFamilyDocument)
    refused = "This is a family. A reference mark goes in a project.";
else if (typedKind != "section" && typedKind != "callout" && typedKind != "elevation")
    refused = string.Format("'{0}' is not a kind of reference mark. Say section, callout or elevation.", kind);
else if (parentView == null || referencedView == null)
    refused = "Say the view the mark goes in and the view it opens.";
else if (parentView.IsTemplate || referencedView.IsTemplate)
    refused = string.Format("'{0}' is a view template. A mark goes in a view and opens a view.",
        parentView.IsTemplate ? parentView.Name : referencedView.Name);
else if (parentView.Id == referencedView.Id)
    refused = "The mark cannot open the view it is drawn in.";
else if (from == null)
    refused = string.Format("start is '{0}'. Type a point in millimetres, such as 12000,4500 or 12000,4500,0.", start);
else if (typedKind != "elevation" && to == null)
    refused = string.Format("end is '{0}'. A {1} needs a second point in millimetres - {2}.", end, typedKind,
        typedKind == "section" ? "the section line's tail" : "the callout's opposite corner");
else if (typedKind == "elevation")
{
    if (!isPlan(parentView))
        refused = string.Format("An elevation mark goes in a floor, ceiling or structural plan, and '{0}' is a {1}.",
            parentView.Name, parentView.ViewType);
}
else
{
    var parentTakes = isPlan(parentView) || isDrafting(parentView) || parentView.ViewType == ViewType.Section
        || parentView.ViewType == ViewType.Elevation || parentView.ViewType == ViewType.Detail;
    var across = parentView.ViewDirection.Normalize();
    var line = to - from;
    // How long the mark is as seen in the view, and on the paper.
    var seen = (line - line.DotProduct(across) * across).GetLength() * 304.8;
    var scale = Math.Max(1, parentView.Scale);
    if (!parentTakes)
        refused = string.Format("Revit takes no reference {0} in a {1} ('{2}'). It takes one in a floor, ceiling or "
            + "structural plan, a section, an elevation, a detail or a drafting view.", typedKind,
            parentView.ViewType, parentView.Name);
    else if (seen < 1.0)
        refused = string.Format("The two points are the same place in '{0}'.", parentView.Name);
    // Metres typed for millimetres: a mark nobody could see on the sheet. At
    // 1:1 a mark of a few millimetres is real and passes.
    else if (seen / scale < 1.0)
        refused = string.Format(System.Globalization.CultureInfo.InvariantCulture, "The two points are {0:0.#} mm apart, "
            + "which at 1:{1} is less than 1 mm on the sheet. Points are typed in millimetres: 12 metres is 12000.",
            seen, scale);
    else if (typedKind == "section")
    {
        if (!isDrafting(referencedView) && referencedView.ViewType != ViewType.Section
            && referencedView.ViewType != ViewType.Detail)
            refused = string.Format("A reference section opens a section, a detail or a drafting view, and '{0}' is a "
                + "{1}.", referencedView.Name, referencedView.ViewType);
    }
    else if (!isDrafting(referencedView))
    {
        var fits = isPlan(referencedView) ? isPlan(parentView)
            : referencedView.ViewType == ViewType.Elevation
                ? parentView.ViewType == ViewType.Elevation || isDrafting(parentView)
            : referencedView.ViewType == ViewType.Section
                ? parentView.ViewType == ViewType.Section || isDrafting(parentView)
            : referencedView.ViewType == ViewType.Detail
                && (!isPlan(parentView) || Math.Abs(referencedView.ViewDirection.Z) > 0.999);
        if (!fits)
            refused = string.Format("A callout in '{0}' ({1}) cannot open '{2}' ({3}). A plan opens plans and flat "
                + "details, a section opens sections and details, an elevation opens elevations and details, and any "
                + "of them opens a drafting view.", parentView.Name, parentView.ViewType, referencedView.Name,
                referencedView.ViewType);
        else if (!referencedView.CropBoxActive)
            refused = string.Format("'{0}' has its crop off, and a callout opens only a cropped view. Turn its Crop "
                + "View on first.", referencedView.Name);
    }
}

string holder = null;
if (refused.Length == 0 && doc.IsWorkshared
    && WorksharingUtils.GetCheckoutStatus(doc, parentView.Id, out holder) == CheckoutStatus.OwnedByOtherUser)
    refused = string.Format("'{0}' is borrowed by {1}, so no mark was drawn in it.", parentView.Name, holder);

if (refused.Length == 0)
{
    Func<HashSet<ElementId>> marks = () => new HashSet<ElementId>(typedKind == "section"
        ? parentView.GetReferenceSections()
        : typedKind == "callout" ? parentView.GetReferenceCallouts() : parentView.GetReferenceElevations());

    // After a failed rebuild the model may not even be read: the whole call stops.
    var rebuildFailed = false;
    Action rebuild = () =>
    {
        try { doc.Regenerate(); }
        catch (Exception) { rebuildFailed = true; throw; }
    };

    using (var step = new SubTransaction(doc))
    {
        step.Start();
        try
        {
            var before = marks();
            ElevationMarker marker = null;
            var slot = -1;
            if (typedKind == "section")
                ViewSection.CreateReferenceSection(doc, parentView.Id, referencedView.Id, from, to);
            else if (typedKind == "callout")
                ViewSection.CreateReferenceCallout(doc, parentView.Id, referencedView.Id, from, to);
            else
            {
                // The type of the view it opens when that is an elevation, else
                // the project's own default elevation type.
                var ownType = doc.GetElement(referencedView.GetTypeId()) as ViewFamilyType;
                var typeId = ownType != null && ownType.ViewFamily == ViewFamily.Elevation ? ownType.Id
                    : doc.GetDefaultElementTypeId(ElementTypeGroup.ViewTypeElevation);
                if (doc.GetElement(typeId) == null)
                {
                    var any = new FilteredElementCollector(doc).OfClass(typeof(ViewFamilyType)).Cast<ViewFamilyType>()
                        .FirstOrDefault(t => t.ViewFamily == ViewFamily.Elevation);
                    if (any == null) throw new InvalidOperationException("this project has no elevation type");
                    typeId = any.Id;
                }
                marker = ElevationMarker.CreateReferenceElevationMarker(doc, typeId, from, parentView.Id);
                rebuild();
                for (var at = 0; at < marker.MaximumViewCount && slot < 0; at++) if (marker.IsAvailableIndex(at)) slot = at;
                if (slot < 0) throw new InvalidOperationException("the new elevation mark has no free side");
                marker.CreateReferenceElevation(doc, slot, referencedView.Id);
            }
            rebuild();

            // ---- which one is new, and what does it open -----------------------
            // One entry for each mark, holding every id Revit gives that mark.
            var fresh = marks().Where(id => !before.Contains(id)).Select(id => new List<ElementId> { id }).ToList();
            if (marker != null)
            {
                // An elevation is seen two ways: in the plan's list, and on the
                // side of the marker just made. The marker's own id and the id on
                // that side are ONE mark. So is the only new one in the list when
                // the marker holds one view - another id for the same thing.
                var own = new List<ElementId> { marker.Id };
                var onMarker = marker.GetViewId(slot);
                if (onMarker != null && onMarker != ElementId.InvalidElementId) own.Insert(0, onMarker);
                var same = fresh.Where(ids => own.Contains(ids[0])).ToList();
                if (same.Count == 0 && fresh.Count == 1 && marker.CurrentViewCount == 1) same = fresh.ToList();
                foreach (var one in same) fresh.Remove(one);
                fresh.Insert(0, same.SelectMany(ids => ids).Concat(own).Distinct().ToList());
            }
            var opens = new List<ElementId>();
            var notRead = new List<string>();
            foreach (var ids in fresh)
            {
                var right = false;
                var other = false;
                foreach (var id in ids)
                {
                    // The side of a marker may answer with the opened view itself.
                    if (id == referencedView.Id) { right = true; continue; }
                    try
                    {
                        var opened = ReferenceableViewUtils.GetReferencedViewId(doc, id);
                        if (opened == referencedView.Id) right = true;
                        else if (opened != null && opened != ElementId.InvalidElementId) other = true;
                    }
                    catch (Exception) { }   // no id of this mark answered: named just below, never passed over
                }
                if (right && !other) opens.Add(ids.FirstOrDefault(id => id != referencedView.Id) ?? ids[0]);
                else if (!right && !other) notRead.Add("id " + ids[0]);
            }
            if (opens.Count != 1)
                refused = string.Format("Revit left {0} new mark(s) in '{1}' that open '{2}' where one was asked for, so "
                    + "nothing was kept.{3}", opens.Count, parentView.Name, referencedView.Name, notRead.Count == 0 ? ""
                        : " What " + notRead.Count + " more new mark(s) open could not be read.");
            else
            {
                placed = string.Format("A reference {0} in '{1}' (id {2}) opens '{3}' - read back.{4}{5}", typedKind,
                    parentView.Name, opens[0], referencedView.Name, marker == null ? ""
                        : string.Format(System.Globalization.CultureInfo.InvariantCulture, " Its elevation mark is id {0}, "
                            + "at {1:0.#}, {2:0.#} mm. Heron does not choose which way the arrow points - turn the mark "
                            + "if it points the wrong way.", marker.Id, from.X * 304.8, from.Y * 304.8),
                    notRead.Count == 0 ? "" : " NOT READ: what these new elements open - " + string.Join(", ", notRead)
                        + ". Look at them.");
                step.Commit();
                created.Add(opens[0]);
            }
        }
        catch (Exception thrown)
        {
            if (rebuildFailed)
                throw new InvalidOperationException("Revit could not rebuild the model after the reference mark was drawn, "
                    + "so the whole call was stopped and no mark is kept.", thrown);
            refused = string.Format("Revit would not make the reference {0} in '{1}': {2}. Nothing was kept.", typedKind,
                parentView.Name, thrown.Message.TrimEnd('.'));
        }
        if (refused.Length > 0 && step.GetStatus() == TransactionStatus.Started) step.RollBack();
    }
}
