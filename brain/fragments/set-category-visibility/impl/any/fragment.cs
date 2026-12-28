// NOT STANDALONE. Assumes `view`, `categories` and `visible` are in scope;
// leaves `changed`, `notControllable` and `refused` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// THIS IS NOT HIDING ELEMENTS, AND THE DIFFERENCE MATTERS.
//
// Hiding elements affects the ones it was given. This affects the CATEGORY in
// this view - every instance of it, including every one modelled after today.
// It is saved into the view, it survives closing the model, and it prints.
//
// Somebody who asked to "hide those three ducts" and got the duct category
// switched off will not notice until a duct they draw next week fails to
// appear. That failure has a long delay on it, which is what makes it worth a
// paragraph here.
//
// ASK WHETHER THE CATEGORY CAN BE CONTROLLED AT ALL. Some cannot, in some
// views, and `get_AllowsVisibilityControl` is Revit answering for itself rather
// than this fragment keeping a list that would go stale. Reported by NAME,
// because "three categories could not be changed" is not something a person can
// act on and "Rebar, Structural Connections" is.
//
// A VIEW TEMPLATE IS THE COMMON REFUSAL. When one controls visibility for this
// view, the setting is not the view's to change and Revit says so. It is caught
// and reported rather than thrown, because "that view has a template" is an
// answer, and a stack trace is not.

// VERSION 2 (2026-12-26, row 5b-2338, issue #2121) - THE READ-BACK IS COMPARED
// WITH WHAT WAS ASKED. Version 1 compared it with what was there before, so a
// category Revit took the switch for and did not hold counted as "already that
// way" - the one answer that says there is nothing to look into. It is refused
// by name now.
//
// VERSION 4 (2026-12-28, row 5b-2871) - THE TEMPLATE IS BLAMED ONLY WHEN IT HOLDS
// THE SETTING. Version 3 called any template the view follows "the usual reason",
// which was a guess: a template may leave Visibility/Graphics to the view. Its own
// Include box for that tab is read now, and where it cannot be, that is said.

var changed = 0;
var alreadyThatWay = 0;
var notControllable = new List<string>();
var refused = new List<string>();

// What the view's template has to do with a category it would not switch: which tab of
// Visibility/Graphics the category is on, and whether the template includes that tab.
// A sub-category is on its parent's. An imported drawing's, which has no built-in id,
// is not one this can place, so nothing is claimed of it. Empty with no template.
Func<Category, string> aboutTemplate = category =>
{
    View template = null;
    try { template = view.Document.GetElement(view.ViewTemplateId) as View; } catch (Exception) { }
    if (template == null) return "";
    var said = ". The view follows view template '" + template.Name + "'";
    try
    {
        var top = category.Parent ?? category;
        var builtIn = top.Id.ToString().StartsWith("-");
        var tab = !builtIn ? "" : top.CategoryType == CategoryType.Model ? "Model"
            : top.CategoryType == CategoryType.Annotation ? "Annotation"
            : top.CategoryType == CategoryType.AnalyticalModel ? "Analytical Model" : "";
        var slot = new ElementId(tab == "Model" ? BuiltInParameter.VIS_GRAPHICS_MODEL
            : tab == "Annotation" ? BuiltInParameter.VIS_GRAPHICS_ANNOTATION : BuiltInParameter.VIS_GRAPHICS_ANALYTICAL_MODEL);
        if (tab.Length > 0 && template.GetNonControlledTemplateParameterIds().Contains(slot))
            return said + ", but the template leaves V/G Overrides " + tab + " to the view, so it is not the reason";
        if (tab.Length > 0 && template.GetTemplateParameterIds().Contains(slot))
            return said + ", and the template holds V/G Overrides " + tab + ": switch it in the template, or untick that row's "
                + "Include box there";
    }
    catch (Exception) { }
    return said + "; whether the template holds this setting was not read";
};

foreach (var category in categories)
{
    if (category == null) continue;

    if (!category.get_AllowsVisibilityControl(view))
    {
        notControllable.Add(category.Name);
        continue;
    }

    try
    {
        // Revit's own call is phrased as HIDDEN, and this fragment is phrased
        // as VISIBLE, because that is how the question is asked out loud.
        //
        // READ FIRST, WRITE, READ BACK - and `changed` used to be `changed++`
        // straight after the Set, which counted the CALL rather than the
        // change. Asked to hide a category already hidden it answered
        // `changed 1`, and a caller checking whether their instruction did
        // anything was told yes when nothing moved. Measured 2026-09-13 on
        // `test projject`: Walls hidden in '{3D}', then hidden again, changed 1.
        // Same shape as FRAGMENT-ISSUES row 20, where `hidden = ids.Count`.
        //
        // A category that was already the way it was asked for is NOT a
        // failure, so it is named rather than dropped - the sibling fragments
        // all do this: set-element-phase has alreadySet, apply-view-template
        // has alreadyOnIt, change-element-type has alreadyThatType.
        var was = view.GetCategoryHidden(category.Id);
        view.SetCategoryHidden(category.Id, !visible);

        var after = view.GetCategoryHidden(category.Id);
        if (after != !visible)
            refused.Add(category.Name + " - Revit took the switch and did not hold it; it is still "
                + (after ? "hidden" : "shown"));
        else if (after != was) changed++;
        else alreadyThatWay++;
    }
    catch (Exception failure)
    {
        // VERSION 3 (2026-12-28, row 5b-2509): the template is NAMED, with Revit's
        // own words - version 2 gave the category's name and no reason. VERSION 4
        // (row 5b-2871): and it is given as the reason only when it is one, below.
        refused.Add(category.Name + " - Revit would not switch it in view '" + view.Name + "': "
            + (failure.Message ?? "").Split('\n')[0].Trim().TrimEnd('.') + aboutTemplate(category));
    }
}
