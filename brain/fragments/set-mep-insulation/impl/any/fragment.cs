// NOT STANDALONE. Assumes `doc`, `elements`, `insulationTypeId` and
// `thicknessMm` are in scope; leaves `insulated`, `replaced`, `refused` and
// `findings` behind.
//
// VERSION 2 (2026-12-03, FRAGMENT-ISSUES row 5b-1530, issue #919, on the
// owner's yes) - FITTINGS, ACCESSORIES AND FLEX TOO. A duct fitting, duct
// accessory or flex duct takes duct insulation; a pipe fitting, pipe
// accessory or flex pipe takes pipe insulation. A fitting or an accessory is
// told by its CATEGORY, never by its family's name. RevitAPI.xml names a
// "duct, fitting or accessory" (and a pipe, fitting or accessory) as the
// host the two Create calls take; a FLEX run is not named there, so it is
// asked and Revit's own answer kept: a flex run Revit will not insulate is
// in `refused`, and `findings` says why in Revit's words. Anything else -
// equipment, a wall - is refused by name as in version 1. A duct or a pipe
// runs as version 1, statement for statement.
//
// VERSION 3 (2026-12-21) - A RUN REVIT REFUSES KEEPS THE INSULATION IT HAD. The
// old came off before the new was asked for, so a refusal left the run bare.
// Off and on are now one step, undone together, and `findings` says it is kept.
//
// VERSION 4 (row 5b-2508) - THE TYPE'S KIND IS LOOKED AT BEFORE ANYTHING IS
// WRITTEN. A pipe insulation type on 31 flex ducts was asked of Revit 31 times
// and refused 31 times in Revit's own code words. An element whose side the
// type does not fit is now never asked: it is in `refused`, one sentence names
// the type, its kind and the types the project has for that side, and the
// elements the type does fit are insulated as before.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// EXISTING INSULATION IS REMOVED FIRST. Revit accepts a second layer on an
// already-insulated duct without complaint, and the run then occupies a size
// nobody drew and no clash check knows about. Removing first makes the outcome
// the same whether the element was bare or already wrapped, which is what
// somebody re-running this on a mixed selection expects.
//
// DUCT AND PIPE ARE DIFFERENT TYPES, ONE SELECTION. A modeller selects a run
// and does not sort it by discipline first, so both are handled and anything
// that is neither is refused BY NAME rather than skipped.
//
// MILLIMETRES TO FEET IS ARITHMETIC (D-20): 1 ft = 304.8 mm exactly. Nothing
// for 2021's unit rewrite to reach.
//
// THE COUNT IS TAKEN FROM WHAT EXISTS AFTERWARDS, never from the input list.
// `Create` returning an object is not evidence the insulation is on the
// element at the thickness asked for - the same reason the parameter path
// reads back after Revit returns TRUE.

var insulated = 0;
var replaced = 0;
var refused = new List<ElementId>();
// VERSION 2: why each refused element was refused, and what was insulated
// besides ducts and pipes - so a fitting left bare is never invisible.
var findings = new List<string>();

// VERSION 2: the four categories that take insulation besides a duct or a
// pipe, found as Category objects so no BuiltInCategory is cast to a number
// (2024's 64-bit ids).
Func<BuiltInCategory, ElementId> categoryId = bic =>
{
    var category = Category.GetCategory(doc, bic);
    return category == null ? ElementId.InvalidElementId : category.Id;
};
var ductFitting = categoryId(BuiltInCategory.OST_DuctFitting);
var ductAccessory = categoryId(BuiltInCategory.OST_DuctAccessory);
var pipeFitting = categoryId(BuiltInCategory.OST_PipeFitting);
var pipeAccessory = categoryId(BuiltInCategory.OST_PipeAccessory);
var fittingsInsulated = 0;
var accessoriesInsulated = 0;
var flexInsulated = 0;

const double MillimetresPerFoot = 304.8;
var thickness = thicknessMm / MillimetresPerFoot;

// VERSION 4: which side the type is for, read once from what it IS. Inside a
// block to the end, so what this works with is not printed in the answer.
{
var typeGiven = insulationTypeId == null ? null : doc.GetElement(insulationTypeId);
var typeFitsDucts = typeGiven is DuctInsulationType;
var typeFitsPipes = typeGiven is PipeInsulationType;
var ductSideLeft = 0;
var pipeSideLeft = 0;

foreach (var element in elements)
{
    if (element == null) continue;

    // Short names on purpose. The harness supplies the Mechanical and Plumbing
    // usings, and a FULLY-QUALIFIED type name inside brain/ breaks the adapter
    // boundary (docs/16 s4) - which check-structure.py catches, and did.
    //
    // It matches on TEXT, so the sentence above cannot spell the namespace it
    // is warning about without failing the check itself. Left as prose rather
    // than teaching the checker to parse comments: a blunt rule that catches
    // its own explanation costs one rewording, and comment-aware parsing costs
    // a parser that can be wrong.
    var categoryOf = element.Category == null ? ElementId.InvalidElementId : element.Category.Id;
    var isFitting = categoryOf != ElementId.InvalidElementId
        && (categoryOf == ductFitting || categoryOf == pipeFitting);
    var isAccessory = categoryOf != ElementId.InvalidElementId
        && (categoryOf == ductAccessory || categoryOf == pipeAccessory);
    var isFlex = element is FlexDuct || element is FlexPipe;

    // VERSION 2: duct insulation on a duct, a duct fitting or accessory, or
    // a flex duct; pipe insulation on the pipe side of each.
    var isDuct = element is Duct || element is FlexDuct
        || (categoryOf != ElementId.InvalidElementId
            && (categoryOf == ductFitting || categoryOf == ductAccessory));
    var isPipe = element is Pipe || element is FlexPipe
        || (categoryOf != ElementId.InvalidElementId
            && (categoryOf == pipeFitting || categoryOf == pipeAccessory));

    if (!isDuct && !isPipe)
    {
        // A piece of equipment, a wall - anything that is not a duct, a pipe,
        // their fittings, accessories or flex. Named rather than skipped -
        // "it did not insulate" is invisible otherwise.
        refused.Add(element.Id);
        findings.Add(string.Format("{0} ({1}) refused - insulation goes on a duct, a pipe, their fittings, "
            + "accessories or flex runs, and this is none of them", element.Id,
            element.Category == null ? "no category" : element.Category.Name));
        continue;
    }

    // VERSION 4: the wrong side's type is never asked of Revit. Counted here,
    // said once after the loop.
    if (isDuct ? !typeFitsDucts : !typeFitsPipes)
    {
        refused.Add(element.Id);
        if (isDuct) ductSideLeft++; else pipeSideLeft++;
        continue;
    }

    // VERSION 3: THE OLD INSULATION COMES OFF AND THE NEW GOES ON TOGETHER, OR
    // NEITHER. The old was deleted before Revit was asked for the new, so an
    // insulated duct whose new insulation Revit refused was left BARE, and the
    // answer said only "refused".
    var hadInsulation = false;
    ICollection<ElementId> now = null;
    string revitSaid = null;
    using (var swap = new SubTransaction(doc))
    {
        swap.Start();
        try
        {
            var existing = InsulationLiningBase.GetInsulationIds(doc, element.Id);
            hadInsulation = existing != null && existing.Count > 0;
            if (hadInsulation) doc.Delete(existing);

            if (isDuct) DuctInsulation.Create(doc, element.Id, insulationTypeId, thickness);
            else PipeInsulation.Create(doc, element.Id, insulationTypeId, thickness);

            // READ BACK from the element, not from the call's return value.
            now = InsulationLiningBase.GetInsulationIds(doc, element.Id);
        }
        catch (Exception ex)
        {
            revitSaid = ex.Message;
        }
        if (revitSaid == null && now != null && now.Count > 0) swap.Commit();
        else swap.RollBack();
    }
    var keptOld = hadInsulation ? " - the insulation it had is kept" : "";

    if (revitSaid != null)
    {
        refused.Add(element.Id);
        // VERSION 2: Revit's own reason, so a refused fitting or flex run
        // says why - a flex run Revit does not insulate, say.
        findings.Add(string.Format("{0} ({1}) refused by Revit: {2}{3}", element.Id,
            element.Category == null ? "no category" : element.Category.Name, revitSaid, keptOld));
        continue;
    }

    if (now != null && now.Count > 0)
    {
        insulated++;
        if (hadInsulation) replaced++;
        if (isFitting) fittingsInsulated++;
        else if (isAccessory) accessoriesInsulated++;
        else if (isFlex) flexInsulated++;
    }
    else
    {
        refused.Add(element.Id);
        findings.Add(string.Format("{0} ({1}): Revit took the call but no insulation is on it afterwards{2}",
            element.Id, element.Category == null ? "no category" : element.Category.Name, keptOld));
    }
}

// VERSION 4: ONE SENTENCE FOR EACH SIDE THE TYPE DOES NOT FIT, with the types
// that would.
Func<bool, string> typesFor = forDucts =>
{
    var names = new FilteredElementCollector(doc)
        .OfClass(forDucts ? typeof(DuctInsulationType) : typeof(PipeInsulationType))
        .Select(t => t.Name).Distinct().OrderBy(n => n).ToList();
    var side = forDucts ? "Duct" : "Pipe";
    if (names.Count == 0)
        return string.Format("and this project has no {0} Insulation type at all - make or load one first", side);
    return string.Format("{0}s take one of: {1}{2}", side.ToLowerInvariant(), string.Join(", ", names.Take(20)),
        names.Count > 20 ? string.Format(" and {0} more", names.Count - 20) : "");
};
var typeSaid = typeGiven == null
    ? "The insulation type given is not in this model"
    : string.Format("'{0}' is {1}", typeGiven.Name, typeFitsDucts ? "a Duct Insulation type"
        : typeFitsPipes ? "a Pipe Insulation type"
        : "not an insulation type (" + (typeGiven.Category == null ? typeGiven.GetType().Name : typeGiven.Category.Name) + ")");
if (pipeSideLeft > 0)
    findings.Insert(0, string.Format("{0}; {1}. {2} pipe(s), pipe fitting(s), pipe accessory(ies) or flex pipe(s) were "
        + "left as they are", typeSaid, typesFor(false), pipeSideLeft));
if (ductSideLeft > 0)
    findings.Insert(0, string.Format("{0}; {1}. {2} duct(s), duct fitting(s), duct accessory(ies) or flex duct(s) were "
        + "left as they are", typeSaid, typesFor(true), ductSideLeft));

if (fittingsInsulated + accessoriesInsulated + flexInsulated > 0)
    findings.Insert(0, string.Format("Of the {0} insulated: {1} fitting(s), {2} accessory(ies), {3} flex run(s) - "
        + "the rest ducts and pipes", insulated, fittingsInsulated, accessoriesInsulated, flexInsulated));
}
