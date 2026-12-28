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
//
// VERSION 4 (rows 5b-3010 and 5b-3011) - A DEMOLITION IS TAKEN BACK, AND THE
// ORDER OF THE PHASES IS LOOKED AT FIRST.
//   - `whichPhase` "not demolished" sets Phase Demolished to None. It takes no
//     phase, so `phaseId` may be left out. These words are read BEFORE
//     "demolished", which they hold: version 3 read "not demolished" as
//     demolished and would have done the opposite. With a phase beside them, or
//     with "created", the request says two things and is refused.
//   - Revit will not have a thing demolished before it was created. On Revit 2024
//     Set answered false and version 3 said Revit "gave no reason"; the API help
//     says the model may also fail to rebuild afterwards. So the two phases are
//     compared in the order of Document.Phases before anything is written. The
//     SAME phase for both is allowed by Revit (a temporary thing), so it is
//     asked for, and only a no from Revit is reported.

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

// Version 4: "not demolished", "no longer demolished", "undo the demolition",
// "none" - said with a no in front, so asked before "demolish" is looked for.
var wantNotDemolished = field == "none";
{
    var no = new[] { "not", "never", "no", "none", "undo", "un", "isn't", "isnt", "aren't", "arent" };
    var words = field.Split(new[] { ' ', '-', ':', ',', '.', ';', '_' }, StringSplitOptions.RemoveEmptyEntries);
    if (field.Contains("undemo") || (field.Contains("demo") && words.Any(word => no.Contains(word)))) wantNotDemolished = true;
}
var wantDemolished = !wantNotDemolished && field.Contains("demo");
var wantCreated = field.Contains("creat") || field.Contains("new") || field.Contains("built");

var phase = doc.GetElement(phaseId) as Phase;

string wrong = null;
if (wantNotDemolished && wantCreated)
    wrong = "\"" + whichPhase + "\" says two things, created and not demolished, so NOTHING WAS CHANGED - ask for them one at a time";
else if (wantNotDemolished && phase != null)
    wrong = "\"" + whichPhase + "\" sets Phase Demolished to None and takes no phase, and '" + phase.Name + "' was given as well, so "
        + "NOTHING WAS CHANGED. Leave the phase out to take the demolition back, or say demolished to demolish in '" + phase.Name + "'";
else if (wantNotDemolished) { }
else if (wantCreated == wantDemolished)
    wrong = "\"" + whichPhase + "\" does not say one of created, demolished or not demolished, so NOTHING WAS CHANGED - "
        + "they are opposite instructions and none is guessed";
else if (phaseId == null || phaseId == ElementId.InvalidElementId)
    wrong = "no phase was given, so NOTHING WAS CHANGED. Say which phase they are " + (wantDemolished
        ? "demolished in - or say not demolished, with no phase, to take a demolition back" : "created in");
else if (phase == null)
    wrong = "what was given as the phase is not a phase of this model, so NOTHING WAS CHANGED";

if (wrong != null)
{
    // All of them together: the fault is in the request, not in any element,
    // and reporting each element individually sends somebody to look at the
    // elements.
    foreach (var element in elements)
    {
        if (element != null) refuse(element, wrong);
    }
}
else
{
    var which = wantCreated
        ? BuiltInParameter.PHASE_CREATED
        : BuiltInParameter.PHASE_DEMOLISHED;

    // Version 4: the phases in Revit's own order, earliest first.
    var inOrder = new List<ElementId>();
    foreach (Phase one in doc.Phases) if (one != null) inOrder.Add(one.Id);
    Func<ElementId, string> named = id =>
    {
        var one = doc.GetElement(id) as Phase;
        return one == null ? "a phase that is gone" : "'" + one.Name + "'";
    };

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

        string notTaken = null;
        if (wantNotDemolished)
        {
            // Version 4: Phase Demolished to None. The property is what Revit's own
            // help says takes "no phase"; the parameter does not say it does.
            try
            {
                if (element.DemolishedPhaseId == ElementId.InvalidElementId) { alreadySet.Add(element.Id); continue; }
                element.DemolishedPhaseId = ElementId.InvalidElementId;
                if (element.DemolishedPhaseId != ElementId.InvalidElementId)
                    notTaken = "Revit took the demolition back and it still reads as demolished in " + named(element.DemolishedPhaseId);
            }
            catch (Exception ex) { notTaken = "Revit refused - " + ex.Message; }

            if (notTaken == null) changed.Add(element.Id);
            else refuse(element, notTaken);
            continue;
        }

        if (parameter.AsElementId() == phaseId) { alreadySet.Add(element.Id); continue; }

        // Version 4: the other phase of the two, and whether they would be in order.
        // One that is not in the list, or not there, is left for Revit to judge.
        ElementId other = null;
        try { other = wantDemolished ? element.CreatedPhaseId : element.DemolishedPhaseId; } catch { }
        int askedAt = inOrder.IndexOf(phaseId), otherAt = other == null ? -1 : inOrder.IndexOf(other);
        bool bothKnown = askedAt >= 0 && otherAt >= 0;
        if (bothKnown && wantDemolished && askedAt < otherAt)
        {
            refuse(element, "it was created in " + named(other) + ", which comes after " + named(phaseId)
                + ", so it cannot be demolished in " + named(phaseId));
            continue;
        }
        if (bothKnown && wantCreated && askedAt > otherAt)
        {
            refuse(element, "it is demolished in " + named(other) + ", which comes before " + named(phaseId)
                + ", so it cannot be created in " + named(phaseId) + ". Take the demolition back first (not demolished), or "
                + "demolish it in a later phase");
            continue;
        }

        try
        {
            if (!parameter.Set(phaseId))
                notTaken = bothKnown && askedAt == otherAt
                    ? "it is " + (wantDemolished ? "created" : "demolished") + " in " + named(phaseId)
                        + " too, and Revit would not take the same phase for both"
                    : kind + ": Revit would not take the phase and gave no reason";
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
