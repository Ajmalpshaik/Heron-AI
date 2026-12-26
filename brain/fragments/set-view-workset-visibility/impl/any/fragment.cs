// NOT STANDALONE. Assumes `doc`, `view`, `visibleWorksetNames`,
// `hideAllOthers` and `state` are in scope; leaves `shown`, `hidden`, `notFound` and
// `refused` behind.
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// THERE IS NO SINGLE "WHICH WORKSETS DOES THIS VIEW SHOW" PROPERTY. A phase is
// one settable property on the view; workset visibility is one setting per
// workset per view. That is why this loops rather than assigns, and it is why
// somebody looking for one call concludes it cannot be done.
//
// A WORKSET HAS THREE STATES IN A VIEW, NOT TWO: Visible, Hidden, and Use
// Global Setting - which defers to the workset's own default and is usually
// visible. Turning the wanted ones on WITHOUT pushing the rest to Hidden leaves
// them on global, the view still shows everything, and it reads as the call
// having done nothing. hideAllOthers is what closes that.
//
// VERSION 2 (2026-12-21): WITH hideAllOthers ON AND NO NAMED WORKSET IN THE
// MODEL, NOTHING IS HIDDEN. Version 1 pushed every workset to Hidden before it
// looked at whether a name had matched, so one mistyped name emptied the view.
//
// VERSION 3 (2026-12-26, row 5b-2338, issue #2121): `state` - THE NAMED
// WORKSETS CAN BE HIDDEN. "Hide the architect workset on this plan" could only
// be done by naming every other workset, and leaving one out hid it too. `state`
// hidden pushes the named ones to Hidden and touches no other. Left out it is
// `visible`, and everything below is version 2's.
//
// ON A MODEL THAT IS NOT WORKSHARED there are no user worksets to set. Reported,
// not thrown - the question does not apply rather than the view being wrong.

var shown = 0;
var hidden = 0;
var notFound = new List<string>();
var refused = new List<string>();

var stateWord = (state ?? "").Trim().ToLowerInvariant();
var toHide = stateWord == "hidden" || stateWord == "hide" || stateWord == "off";
var toShow = stateWord == "" || stateWord == "visible" || stateWord == "show" || stateWord == "on";

if (!toHide && !toShow)
{
    refused.Add(string.Format("state '{0}' is neither visible nor hidden. Nothing was changed", state));
}
else if (toHide && hideAllOthers)
{
    refused.Add("state hidden AND hideAllOthers would hide every workset. Set hideAllOthers false to hide only the "
        + "ones named. Nothing was changed");
}
else if (!doc.IsWorkshared)
{
    refused.Add("this model is not workshared - it has no user worksets, so there is nothing to "
        + "turn on or off. Nothing was changed");
}
else if (view.IsTemplate)
{
    refused.Add(string.Format("'{0}' is a view TEMPLATE. Set the worksets on a real view, then save "
        + "that view as the template", view.Name));
}
else
{
    var wanted = new List<string>();
    foreach (var name in visibleWorksetNames)
    {
        if (!string.IsNullOrEmpty(name)) wanted.Add(name);
    }

    var worksets = new FilteredWorksetCollector(doc).OfKind(WorksetKind.UserWorkset).ToWorksets();
    var matched = new List<string>();

    // VERSION 2: does any name asked for exist here? Asked BEFORE anything is
    // written, because with hideAllOthers every workset that is not wanted is
    // hidden - and when none is wanted that is the whole model.
    var anyWanted = false;
    foreach (var workset in worksets)
    {
        foreach (var name in wanted)
        {
            if (string.Equals(workset.Name, name, StringComparison.OrdinalIgnoreCase)) { anyWanted = true; break; }
        }
        if (anyWanted) break;
    }

    var wouldHideAll = hideAllOthers && !anyWanted;
    if (wouldHideAll)
    {
        refused.Add(string.Format("{0}, so hiding all the others would have hidden every workset in '{1}'. "
            + "Nothing was changed",
            wanted.Count == 0 ? "no workset was named" : "none of the worksets named is in this model", view.Name));
    }

    foreach (var workset in worksets)
    {
        if (wouldHideAll) break;

        var isWanted = false;
        foreach (var name in wanted)
        {
            if (string.Equals(workset.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                isWanted = true;
                matched.Add(name);
                break;
            }
        }

        try
        {
            if (isWanted && toHide)
            {
                view.SetWorksetVisibility(workset.Id, WorksetVisibility.Hidden);
                hidden++;
            }
            else if (isWanted)
            {
                view.SetWorksetVisibility(workset.Id, WorksetVisibility.Visible);
                shown++;
            }
            else if (hideAllOthers)
            {
                view.SetWorksetVisibility(workset.Id, WorksetVisibility.Hidden);
                hidden++;
            }
        }
        catch (Exception ex)
        {
            refused.Add(string.Format("workset '{0}': {1}", workset.Name, ex.Message));
        }
    }

    // A name that matched nothing is the difference between a view showing one
    // workset and a view showing none, so it is named rather than counted.
    foreach (var name in wanted)
    {
        var found = false;
        foreach (var hit in matched)
        {
            if (string.Equals(hit, name, StringComparison.OrdinalIgnoreCase)) { found = true; break; }
        }
        if (!found) notFound.Add(name);
    }

    if (notFound.Count > 0)
    {
        var available = new List<string>();
        foreach (var workset in worksets) available.Add(workset.Name);
        refused.Add(string.Format("no workset named {0}. This model has: {1}",
            string.Join(", ", notFound), string.Join(", ", available)));
    }

    if (!hideAllOthers && shown > 0)
    {
        refused.Add("the other worksets were left on Use Global Setting, which is usually VISIBLE - "
            + "the view may look unchanged. Set hideAllOthers to close that");
    }
}
