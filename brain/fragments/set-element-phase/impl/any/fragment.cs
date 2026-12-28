// NOT STANDALONE. Assumes `doc`, `elements`, `phaseId` and `whichPhase` are in
// scope; leaves `changed`, `refused`, `readOnly`, `alreadySet` and `refusedWhy`
// behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16) and does not open one.
//
// CREATED OR DEMOLISHED IS ASKED FOR, NEVER INFERRED. The two live in different
// parameters and setting the wrong one is how existing work disappears from
// every view at once. A phase named "Existing" tells you nothing about which
// field the user meant - putting an element ON the existing phase and
// demolishing it IN the existing phase are opposite instructions.
//
// PHASE_CREATED AND PHASE_DEMOLISHED ARE ElementId PARAMETERS, not strings.
// Setting them from a phase's NAME would fail on any project whose phases are
// named in another language, or renamed - which is most of them.
//
// A READ-ONLY PHASE PARAMETER IS NORMAL AND IS NOT A FAILURE. Elements inside a
// group, elements hosted by something else, and elements in a linked model all
// take their phase from what owns them. They are recorded separately from
// `refused` because there is nothing to fix on them - fixing means changing the
// group or the host.
//
// AN ELEMENT ALREADY ON THE PHASE IS COUNTED, NOT WRITTEN. Writing the same
// value back marks the element as modified for worksharing, which shows up as
// a change somebody else has to reconcile for no reason.
//
// VERSION 2 (row 5b-2341) - ONE ELEMENT REVIT WILL NOT TAKE NO LONGER ENDS THE
// RUN, and every id in `refused` has its reason in `refusedWhy`. The phase is
// read back, so a write Revit took and did not keep is not counted.
//
// VERSION 3 (row 5b-2572) - A TAG HAS THE PARAMETER AND STANDS IN NO PHASE. Revit
// gives some kinds the phase parameter and will not write it, with no reason, so
// Element.HasPhases (every release) is asked first: whether this kind has phases of
// its own. A group's member has them, and still goes to `readOnly`.

var changed = new List<ElementId>();
var refused = new List<ElementId>();
var readOnly = new List<ElementId>();
var alreadySet = new List<ElementId>();
var refusedWhy = "";

// One sentence per reason, with the ids it is about.
var whyInOrder = new List<string>();
var whyIds = new Dictionary<string, List<string>>();
Action<Element, string> refuse = (element, why) =>
{
    refused.Add(element.Id);
    if (!whyIds.ContainsKey(why)) { whyIds[why] = new List<string>(); whyInOrder.Add(why); }
    whyIds[why].Add(element.Id.ToString());
};

var field = (whichPhase ?? "").Trim().ToLowerInvariant();

var wantDemolished = field.Contains("demolish") || field.Contains("demo");
var wantCreated = field.Contains("creat") || field.Contains("new") || field.Contains("built");

var phase = doc.GetElement(phaseId) as Phase;

if (phase == null || (!wantCreated && !wantDemolished) || (wantCreated && wantDemolished))
{
    // All of them together: the fault is in the request, not in any element,
    // and reporting each element individually sends somebody to look at the
    // elements.
    var wrong = phase == null
        ? "what was given as the phase is not a phase of this model, so NOTHING WAS CHANGED"
        : "\"" + whichPhase + "\" does not say one of created or demolished, so NOTHING WAS CHANGED - "
            + "they are opposite instructions and neither is guessed";
    foreach (var element in elements)
    {
        if (element != null) refuse(element, wrong);
    }
}
else
{
    var which = wantDemolished
        ? BuiltInParameter.PHASE_DEMOLISHED
        : BuiltInParameter.PHASE_CREATED;

    foreach (var element in elements)
    {
        if (element == null) continue;

        var parameter = element.get_Parameter(which);

        // No such parameter at all - a datum, an annotation, a view. Phases do
        // not apply to it, which is different from being unable to change it.
        if (parameter == null)
        {
            refuse(element, "it has no such phase - a grid, a level, a note or a view stands in no phase");
            continue;
        }

        var kind = element.Category == null ? "this kind of element" : element.Category.Name;
        if (!element.HasPhases())
        {
            refuse(element, kind + ": this kind has no phase of its own. A view shows it, or what it marks, by "
                + "the view's own phase and phase filter");
            continue;
        }

        if (parameter.IsReadOnly) { readOnly.Add(element.Id); continue; }

        if (parameter.AsElementId() == phaseId) { alreadySet.Add(element.Id); continue; }

        string notTaken = null;
        try
        {
            if (!parameter.Set(phaseId)) notTaken = kind + ": Revit would not take the phase and gave no reason";
            else if (parameter.AsElementId() != phaseId) notTaken = "Revit took the phase and it does not read back";
        }
        catch (Exception ex) { notTaken = "Revit refused - " + ex.Message; }

        if (notTaken == null) changed.Add(element.Id);
        else refuse(element, notTaken);
    }
}

foreach (var why in whyInOrder)
{
    var ids = whyIds[why];
    refusedWhy += (refusedWhy.Length == 0 ? "" : "  ||  ")
        + ids.Count + " element(s) [" + string.Join(", ", ids.Take(10))
        + (ids.Count > 10 ? " and " + (ids.Count - 10) + " more" : "") + "] - " + why;
}
