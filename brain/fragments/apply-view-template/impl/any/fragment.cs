// NOT STANDALONE. Assumes `views` and `templateId` are in scope; leaves
// `applied`, `alreadyOnIt`, `refused` and `refusedWhy` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// VERSION 2 (2026-12-28, row 5b-2509) - EACH REFUSED VIEW SAYS WHY, in
// `refusedWhy`: the views with one reason on one line, in Revit's own words where
// Revit refused. Version 1 gave the ids alone. What is applied is unchanged.
//
// WHAT THIS DOES TO WORK THAT IS ALREADY ON THE VIEW. A template locks every
// setting it controls. Hand-applied graphic overrides are not deleted - they
// are OVERRULED, and become invisible and uneditable, which reads exactly like
// somebody's work having been lost. The grayout job is the case in this
// library: grey a background by category, then apply a template that controls
// V/G, and the grayout is gone with nothing reported by either call.
//
// A TEMPLATE CANNOT BE APPLIED TO A TEMPLATE, and some view kinds refuse
// outright. Each view is set individually so a refusal is recorded and stepped
// over rather than abandoning the rest of the batch.
//
// READ BEFORE AND AFTER. Before, so a view already on that template is not
// counted as changed. After, because assigning the property throws nothing when
// it does not take - the same silent no-op this repository has met on the move
// and parameter paths.

var applied = 0;
var alreadyOnIt = 0;
var refused = new List<ElementId>();
var refusedWhy = new List<string>();

// Grouped by the reason, so forty views refused for one thing are one line.
var reasons = new Dictionary<string, List<ElementId>>();
Action<ElementId, string> refuse = (id, said) =>
{
    refused.Add(id);
    if (!reasons.ContainsKey(said)) reasons[said] = new List<ElementId>();
    reasons[said].Add(id);
};

foreach (var view in views)
{
    if (view == null) continue;

    if (view.IsTemplate)
    {
        refuse(view.Id, "a view template itself, and a template is not applied to a template");
        continue;
    }

    if (view.ViewTemplateId == templateId)
    {
        alreadyOnIt++;
        continue;
    }

    try
    {
        view.ViewTemplateId = templateId;
    }
    catch (Exception failure)
    {
        var fits = true;
        try { fits = view.IsValidViewTemplate(templateId); } catch (Exception) { }
        refuse(view.Id, (fits ? "" : "this template is not one that a view of the kind " + view.ViewType
            + " can take - ") + "Revit refused it: " + (failure.Message ?? "").Split('\n')[0].Trim().TrimEnd('.'));
        continue;
    }

    if (view.ViewTemplateId == templateId) applied++;
    else refuse(view.Id, "Revit took the template and the view does not have it when it is read back");
}

foreach (var reason in reasons.Take(10))
    refusedWhy.Add(string.Format("{0} view(s) not given the template - {1}: id {2}{3}", reason.Value.Count, reason.Key,
        string.Join(", ", reason.Value.Take(10)),
        reason.Value.Count > 10 ? " and " + (reason.Value.Count - 10) + " more" : ""));
if (reasons.Count > 10)
    refusedWhy.Add(string.Format("and {0} more view(s), for {1} other reason(s)",
        reasons.Skip(10).Sum(r => r.Value.Count), reasons.Count - 10));
