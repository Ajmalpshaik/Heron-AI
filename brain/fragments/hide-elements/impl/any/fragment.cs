// NOT STANDALONE. Assumes `view`, `elements` and `permanent` are in scope;
// leaves `hidden`, `cannotHide`, `viewRefused`, `refusedWhy` and `problem` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// VERSION 2 (2026-12-28, row 5b-2509) - WHAT IS NOT HIDDEN SAYS WHY, in
// `refusedWhy`, and `problem` says it where NOTHING was hidden. Version 1 gave
// `viewRefused True`, or ids, and no reason. What is hidden is unchanged.
//
// THE TWO MODES ARE NOT DEGREES OF THE SAME THING.
//
//   temporary   a look at something. Revit's Reset Temporary Hide/Isolate
//               clears it, closing the model clears it, and nothing is written
//               into the view
//   permanent   SAVED INTO THE VIEW. It survives closing the model, it appears
//               on the printed sheet, and the next person to open that view
//               finds something missing with no way of knowing why
//
// The second is a change to a drawing. It is not inferred from anything - not
// from how many elements there are, not from which view it is. The flag is an
// input, and the caller is expected to have been told which one was meant.
//
// NOT EVERY ELEMENT CAN BE HIDDEN. Revit refuses some outright, and asking
// `CanBeHidden` first turns that into a reported outcome rather than an
// exception that abandons a batch of two hundred at the eleventh.
//
// AN EMPTY LIST IS NOT AN ERROR HERE, unlike isolating. Hiding nothing leaves
// the view exactly as it was, which is harmless - where isolating nothing
// produces a blank view that looks like a broken tool.

var hidden = 0;
var cannotHide = new List<ElementId>();
var viewRefused = false;
var refusedWhy = new List<string>();
var problem = "";               // filled ONLY where nothing was hidden
const string isAlready = "it is hidden in this view already";

// Grouped by the reason, so forty elements refused for one thing are one line.
var reasons = new Dictionary<string, List<ElementId>>();
Action<ElementId, string> refuse = (id, said) =>
{
    cannotHide.Add(id);
    if (!reasons.ContainsKey(said)) reasons[said] = new List<ElementId>();
    reasons[said].Add(id);
};

// A temporary hide needs the view to support temporary modes. A permanent one
// does not - it is an ordinary view setting - so the check applies to the
// temporary path only.
//
if (view == null || (!permanent && !view.CanUseTemporaryVisibilityModes()))
{
    viewRefused = true;
    problem = view == null ? "no view was given, so nothing was hidden"
        : string.Format("'{0}' is a view of the kind {1}, which takes no temporary hide. Nothing was hidden",
            view.Name, view.ViewType);
}
else
{
    // ON A SHEET, ONLY WHAT BELONGS TO THE SHEET CAN BE HIDDEN - AND THE
    // ELEMENT IS REJECTED, NOT THE VIEW.
    //
    // Neither existing test catches a sheet: `CanUseTemporaryVisibilityModes()`
    // answers TRUE for one, and `CanBeHidden(sheet)` answers true for model
    // elements that are not on it - so nothing refused, and `hidden` below
    // counted the request. Measured 2026-09-13 on `Cover Sheet` of
    // `Snowdon-scratch_ajmal.al`: handed 191 ducts living in another view, this
    // returned `hidden 191`, `viewRefused false`, `cannotHide 0`. Nothing was
    // hidden and nothing could be - a duct is not on a sheet, the viewport is.
    // FRAGMENT-ISSUES rows 20, 24 and 123.
    //
    // REFUSING THE WHOLE SHEET WAS THE FIRST REPAIR AND IT WAS TOO BROAD.
    // Caught by Codex on PR #191: a text note, a revision cloud or a title
    // block placed ON the sheet is genuinely hideable there, and "hide it on
    // this drawing" is a real request. What the measurement establishes is only
    // that OFF-SHEET elements must not be counted, so that is what is rejected.
    //
    // `OwnerViewId` is the discriminator and it is exact rather than clever: an
    // element drawn on a view carries that view's id, and a MODEL element -
    // every duct, wall and pipe - carries `InvalidElementId`, which can never
    // equal the sheet's. It costs one comparison and needs no geometry.
    var onASheet = view is ViewSheet;

    // What the view hides FOR NOW counts on the temporary road only: hiding it for
    // good is still a change, and is done.
    var hidesForNow = false;
    try { hidesForNow = !permanent && view.IsInTemporaryViewMode(TemporaryViewMode.TemporaryHideIsolate); }
    catch (Exception) { }

    var ids = new List<ElementId>();
    foreach (var element in elements)
    {
        if (element == null) continue;

        if (onASheet && element.OwnerViewId != view.Id)
        {
            refuse(element.Id, "it is not drawn on this sheet - it is hidden in the view that shows it");
            continue;
        }

        // HIDDEN ALREADY IS ASKED FIRST. `CanBeHidden` answers TRUE for an element
        // that is hidden already, so asked after it this was never reached: the
        // same hide twice read KEPT both times (Revit 2024, 2026-12-28).
        var already = false;
        try { already = element.IsHidden(view); } catch (Exception) { }
        if (!already && hidesForNow)
        {
            try { already = !view.IsElementVisibleInTemporaryViewMode(TemporaryViewMode.TemporaryHideIsolate, element.Id); }
            catch (Exception) { }
        }
        if (already)
        {
            refuse(element.Id, isAlready);
            continue;
        }

        if (!element.CanBeHidden(view))
        {
            refuse(element.Id, "Revit does not let it be hidden in this view ("
                + (element.Category == null ? "no category" : element.Category.Name) + ")");
            continue;
        }
        ids.Add(element.Id);
    }

    if (ids.Count > 0)
    {
        if (permanent) view.HideElements(ids);
        else view.HideElementsTemporary(ids);
        hidden = ids.Count;
    }

    foreach (var reason in reasons.Take(10))
        refusedWhy.Add(string.Format("{0} element(s) not hidden - {1}: id {2}{3}", reason.Value.Count, reason.Key,
            string.Join(", ", reason.Value.Take(10)),
            reason.Value.Count > 10 ? " and " + (reason.Value.Count - 10) + " more" : ""));
    if (reasons.Count > 10)
        refusedWhy.Add(string.Format("and {0} more element(s), for {1} other reason(s)",
            reasons.Skip(10).Sum(r => r.Value.Count), reasons.Count - 10));
    // HIDDEN ALREADY IS NOT A NO: every one hidden already is nothing to change.
    var hiddenAlready = reasons.ContainsKey(isAlready) ? reasons[isAlready].Count : 0;
    if (hidden == 0 && cannotHide.Count > hiddenAlready)
        problem = string.Format("Nothing was hidden in '{0}' - not one of the {1} element(s) handed in can be hidden "
            + "there, and refusedWhy says why", view.Name, cannotHide.Count);
}
