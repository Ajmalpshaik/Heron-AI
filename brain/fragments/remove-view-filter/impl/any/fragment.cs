// NOT STANDALONE. Assumes `doc`, `view`, `filterNames` and `deleteFromProject`
// are in scope; leaves `removed`, `deleted` and `refused` behind.
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// TAKING A FILTER OFF ONE VIEW AND DELETING IT ARE COMPLETELY DIFFERENT IN
// REACH. Off one view, it stays in the project and on every other view using
// it. Deleted, it goes from EVERY view at once. So deleting is a separate flag,
// off by default.
//
// BEFORE DELETING, THE OTHER-VIEW COUNT IS REPORTED. A filter on one view is a
// leftover; a filter on twenty is somebody's standard.
//
// VERSION 2 (2026-12-21) - TWO THINGS:
//   A VIEW TEMPLATE THAT HOLDS THE FILTER COUNTS. Version 1 counted only the
//   other views, so a filter kept in a template that no view follows yet was
//   deleted from the project, and out of the template, without a word. A
//   template is now counted and named with the views, and the filter is kept.
//   A TEMPLATE THAT DOES NOT INCLUDE FILTERS DOES NOT OWN THEM. A view may
//   follow a template whose V/G Overrides Filters is unticked; its filters are
//   then its own, and are removed. Version 1 refused every view with a template.
//
// A FILTER NOT ON THE VIEW IS NOT AN ERROR - it is the state somebody wanted.
// Re-running a tidy-up has to be safe.
//
// A VIEW GOVERNED BY A TEMPLATE OWNS NO FILTERS OF ITS OWN. Removing one there
// does nothing whatever, so those views are NAMED rather than counted as done.

var removed = 0;
var deleted = 0;
var refused = new List<string>();

var ownedByTemplate = !view.IsTemplate && view.ViewTemplateId != ElementId.InvalidElementId;
if (ownedByTemplate)
{
    // VERSION 2: asked OF THE TEMPLATE, as REORDER_VIEW_FILTERS asks. One that
    // cannot be read is taken to own them, and nothing is written.
    try
    {
        var follows = doc.GetElement(view.ViewTemplateId) as View;
        if (follows != null && new HashSet<ElementId>(follows.GetNonControlledTemplateParameterIds())
                .Contains(new ElementId(BuiltInParameter.VIS_GRAPHICS_FILTERS)))
            ownedByTemplate = false;
    }
    catch (Exception) { ownedByTemplate = true; }
}

if (ownedByTemplate)
{
    var template = doc.GetElement(view.ViewTemplateId);
    refused.Add(string.Format("'{0}' is governed by template '{1}', which owns its filters. Removing "
        + "one here does NOTHING - change the template instead", view.Name,
        template == null ? "(unnamed)" : template.Name));
}
else
{
    ICollection<ElementId> onView = null;
    try { onView = view.GetFilters(); }
    catch
    {
        refused.Add(string.Format("'{0}' ({1}) cannot carry filters at all", view.Name, view.ViewType));
    }

    if (onView != null)
    {
        // Every view and every view template, for the "what else uses it"
        // count (version 2: version 1 left the templates out).
        var allViews = new List<View>();
        foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(View)))
        {
            var candidate = element as View;
            if (candidate != null) allViews.Add(candidate);
        }

        foreach (var wanted in filterNames)
        {
            if (string.IsNullOrEmpty(wanted)) continue;

            Element filter = null;
            foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(FilterElement)))
            {
                if (string.Equals(element.Name, wanted, StringComparison.OrdinalIgnoreCase))
                {
                    filter = element;
                    break;
                }
            }

            if (filter == null)
            {
                refused.Add(string.Format("no filter called '{0}' in this project", wanted));
                continue;
            }

            // Count the other views BEFORE removing - afterwards the number has
            // already changed.
            var elsewhere = 0;
            var inTemplates = new List<string>();
            foreach (var candidate in allViews)
            {
                if (candidate.Id == view.Id) continue;
                try
                {
                    if (!candidate.IsFilterApplied(filter.Id)) continue;
                    elsewhere++;
                    if (candidate.IsTemplate) inTemplates.Add("'" + candidate.Name + "'");
                }
                catch { }
            }

            if (onView.Contains(filter.Id))
            {
                try
                {
                    view.RemoveFilter(filter.Id);
                    removed++;
                }
                catch (Exception ex)
                {
                    refused.Add(string.Format("'{0}' could not be removed from the view - {1}",
                        wanted, ex.Message));
                    continue;
                }
            }
            else
            {
                refused.Add(string.Format("'{0}' was not on this view - nothing to remove, which is "
                    + "the state you asked for", wanted));
            }

            if (deleteFromProject)
            {
                if (elsewhere > 0)
                {
                    refused.Add(string.Format("'{0}' is used on {1} OTHER view(s){2} and was NOT deleted. "
                        + "Deleting it would change all of them at once; take it off those first if it "
                        + "really has to leave the project", wanted, elsewhere,
                        inTemplates.Count == 0 ? "" : " - view template(s) " + string.Join(", ", inTemplates)
                            + " among them"));
                }
                else
                {
                    try
                    {
                        doc.Delete(filter.Id);
                        deleted++;
                    }
                    catch (Exception ex)
                    {
                        refused.Add(string.Format("'{0}' could not be deleted - {1}", wanted, ex.Message));
                    }
                }
            }
            else if (elsewhere > 0)
            {
                refused.Add(string.Format("'{0}' is still on {1} other view(s){2} and still in the project",
                    wanted, elsewhere, inTemplates.Count == 0 ? ""
                        : ", view template(s) " + string.Join(", ", inTemplates) + " among them,"));
            }
        }
    }
}
