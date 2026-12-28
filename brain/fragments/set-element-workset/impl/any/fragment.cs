// NOT STANDALONE. Assumes `elements` and `worksetId` are in scope; leaves
// `moved`, `alreadyThere`, `refused` and `refusedWhy` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// VERSION 2 (2026-12-28, row 5b-2509) - EACH REFUSED ELEMENT SAYS WHY, in
// `refusedWhy`: the model is not workshared, somebody holds the element and who,
// or Revit's own words. Version 1 gave the ids alone, so a model with no worksets
// and a colleague's element read the same. What is moved is unchanged.
//
// A WORKSET ID IS AN INT, NOT AN ElementId. `ELEM_PARTITION_PARAM` is an
// integer parameter and `WorksetId` is its own type - it was untouched by
// 2024's move of ElementId to 64 bits. The int here is deliberate; changing it
// to an ElementId to "match the rest of the library" would be wrong.
//
// READ FIRST, WRITE, READ BACK. Three reasons, and they are different:
//
//   before   an element already on the target workset would be counted as
//            moved. "Moved 200" when 190 were already there is the
//            asked-for/happened failure again
//   write    the parameter is read-only on an element owned by another user,
//            and on a model that is not workshared at all
//   after    Set returning true is not evidence the value stored - this
//            repository has already been caught by exactly that on the
//            parameter path, where Revit returned TRUE and snapped the value

var moved = 0;
var alreadyThere = 0;
var refused = new List<ElementId>();
var refusedWhy = new List<string>();

// Grouped by the reason, so forty elements refused for one thing are one line.
var reasons = new Dictionary<string, List<ElementId>>();
Action<ElementId, string> refuse = (id, said) =>
{
    refused.Add(id);
    if (!reasons.ContainsKey(said)) reasons[said] = new List<ElementId>();
    reasons[said].Add(id);
};

// Who holds it, "" when nobody else does or Revit does not say.
Func<Element, string> heldBy = element =>
{
    try
    {
        string owner;
        if (WorksharingUtils.GetCheckoutStatus(element.Document, element.Id, out owner) == CheckoutStatus.OwnedByOtherUser)
            return string.IsNullOrEmpty(owner) ? "another user" : owner;
    }
    catch (Exception) { }
    return "";
};

foreach (var element in elements)
{
    if (element == null) continue;

    var parameter = element.get_Parameter(BuiltInParameter.ELEM_PARTITION_PARAM);
    if (parameter == null || parameter.StorageType != StorageType.Integer)
    {
        // No workset parameter at all - a model that is not workshared, or an
        // element kind that carries none. Named, never silently skipped.
        refuse(element.Id, element.Document.IsWorkshared
            ? "Revit gives it no workset of its own (" + (element.Category == null ? "no category" : element.Category.Name) + ")"
            : "this model is not workshared, so it has no worksets");
        continue;
    }

    if (parameter.AsInteger() == worksetId)
    {
        alreadyThere++;
        continue;
    }

    if (parameter.IsReadOnly)
    {
        // The usual cause is another user owning the element. That is worth
        // knowing BEFORE the batch - REPORT_ELEMENT_OWNERSHIP is the fragment
        // that says so, and this one can only report the refusal it hits.
        var holder = heldBy(element);
        refuse(element.Id, !element.Document.IsWorkshared ? "this model is not workshared, so it has no worksets"
            : holder.Length > 0 ? holder + " holds it in the shared model - they relinquish it first"
            : "Revit holds its workset read-only" + (element.GroupId != ElementId.InvalidElementId ? ", and it is in a group" : ""));
        continue;
    }

    try
    {
        parameter.Set(worksetId);
    }
    catch (Exception failure)
    {
        var holder = heldBy(element);
        refuse(element.Id, (holder.Length > 0 ? holder + " holds it in the shared model - " : "")
            + "Revit refused it: " + (failure.Message ?? "").Split('\n')[0].Trim().TrimEnd('.'));
        continue;
    }

    if (parameter.AsInteger() == worksetId) moved++;
    else refuse(element.Id, "Revit took the workset and the element is not on it when it is read back");
}

foreach (var reason in reasons.Take(10))
    refusedWhy.Add(string.Format("{0} element(s) not moved - {1}: id {2}{3}", reason.Value.Count, reason.Key,
        string.Join(", ", reason.Value.Take(10)),
        reason.Value.Count > 10 ? " and " + (reason.Value.Count - 10) + " more" : ""));
if (reasons.Count > 10)
    refusedWhy.Add(string.Format("and {0} more element(s), for {1} other reason(s)",
        reasons.Skip(10).Sum(r => r.Value.Count), reasons.Count - 10));
