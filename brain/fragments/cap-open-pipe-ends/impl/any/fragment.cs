// NOT STANDALONE. Assumes `doc`, `elements` and `capTypeId` are in scope;
// leaves `capped`, `endsCapped`, `capsPlaced`, `stillOpen`, `alreadyClosed`,
// `notPipes`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16) and does not open one.
//
// VERSION 2 (2026-12-28, FRAGMENT-ISSUES row 5b-2646) - THE CAP ASKED FOR IS THE
// CAP PLACED. Seen on Revit 2024: an elbow type given as the cap was taken with no
// word, and Revit placed a cap of its own. The third value of PlaceCapOnOpenEnds is
// a PIPE type, "used to override the pipe type" in Revit's own reference - never a
// cap's - so no cap type given to it was ever used. Now Revit places the cap its
// routing preferences name, the cap is then changed to the type asked for and read
// back, a type that is not a pipe cap is refused before anything, and the answer
// says which type stands at each end.
//
// THE SET IT IS GIVEN IS THE DECISION. An open end is very often deliberate - a
// riser waiting for the level above, a leg left for the contractor - and
// capping every one makes a model LOOK finished while hiding the gaps that are
// real. FIND_DEAD_ENDS does the sorting; this does the writing and nothing
// else.
//
// REVIT PLACES THE CAP ITSELF. PlaceCapOnOpenEnds finds the fitting, sizes it,
// works out which way the connector faces and joins it. By hand that is a
// family lookup, a direction calculation and an instance per end.
//
// ENDS ARE COUNTED, NOT PIPES. A pipe open at both ends takes two caps, so a
// count of pipes understates the work by half on exactly the runs worth
// looking at. Counting the open End connectors before and after is the only
// way to get that number, and it doubles as the read-back.
//
// A PIPE STILL OPEN AFTER THE CALL IS NAMED. The call can return without
// raising and leave the end as it was - a routing preference with no cap in it
// does exactly that - and a count taken from "we called it" reports that pipe
// as terminated.
//
// ONE PIPE IS DONE WHOLE OR NOT AT ALL: each has a SubTransaction, so a cap that
// would not become the type asked for goes back with its pipe.

var capped = new List<ElementId>();
var stillOpen = new List<ElementId>();
var alreadyClosed = new List<ElementId>();
var notPipes = new List<ElementId>();
var findings = new List<string>();
var endsCapped = 0;
var capsPlaced = new Dictionary<ElementId, string>();
string refused = null;

// WHAT A PIPE CAP IS: a pipe fitting whose family says its part type is Cap.
Func<FamilySymbol, bool> isCap = type =>
{
    if (type == null || type.Category == null || type.Family == null) return false;
    if (type.Category.Id != new ElementId(BuiltInCategory.OST_PipeFitting)) return false;
    var part = type.Family.get_Parameter(BuiltInParameter.FAMILY_CONTENT_PART_TYPE);
    return part != null && part.AsInteger() == (int)PartType.Cap;
};

FamilySymbol capAsked = null;
if (capTypeId != null && capTypeId != ElementId.InvalidElementId)
{
    var given = doc.GetElement(capTypeId);
    capAsked = given as FamilySymbol;
    if (!isCap(capAsked))
    {
        var caps = new FilteredElementCollector(doc).OfClass(typeof(FamilySymbol)).Cast<FamilySymbol>()
            .Where(isCap).Select(type => "\"" + type.FamilyName + ": " + type.Name + "\"").ToList();
        refused = "\"" + (capAsked != null ? capAsked.FamilyName + ": " + capAsked.Name
                          : given != null ? given.Name : "id " + capTypeId)
            + "\" is not a pipe cap - its family's part type is not Cap - so nothing was placed. "
            + (caps.Count == 0
                ? "This project holds no pipe cap at all; load one first."
                : "The pipe caps in this project: " + string.Join(", ", caps.Take(8))
                    + (caps.Count > 8 ? " and " + (caps.Count - 8) + " more" : "")
                    + ". Leave the cap out and Revit takes the one in the pipe's routing preferences.");
        capAsked = null;
    }
}

// Open END connectors only. A pipe also carries connectors that are not ends,
// and counting those would report work that was never possible. Null when they
// could not be read - unreadable is not zero open ends.
Func<Pipe, List<int>> openEndsOf = pipe =>
{
    try
    {
        var manager = pipe.ConnectorManager;
        if (manager == null) return null;
        return manager.Connectors.Cast<Connector>()
            .Where(end => end != null && end.ConnectorType == ConnectorType.End && !end.IsConnected)
            .Select(end => end.Id).ToList();
    }
    catch { return null; }
};

// The fittings now standing at the ends that were open.
Func<Pipe, List<int>, List<FamilyInstance>> fittingsAt = (pipe, ends) =>
    pipe.ConnectorManager.Connectors.Cast<Connector>()
        .Where(end => ends.Contains(end.Id) && end.IsConnected)
        .SelectMany(end => end.AllRefs.Cast<Connector>())
        .Select(other => other.Owner as FamilyInstance)
        .Where(owner => owner != null)
        .GroupBy(owner => owner.Id).Select(group => group.First()).ToList();

if (refused == null)
{
    foreach (var element in elements)
    {
        if (element == null) continue;

        var pipe = element as Pipe;
        if (pipe == null)
        {
            // Ducts land here, and there is no duct equivalent of this call. Named
            // rather than dropped, so a set that was mostly duct is visible as such.
            notPipes.Add(element.Id);
            continue;
        }

        var openBefore = openEndsOf(pipe);
        if (openBefore == null)
        {
            stillOpen.Add(pipe.Id);
            findings.Add(pipe.Id + ": its connectors could not be read, so nothing was attempted. "
                + "Unreadable is not the same as closed.");
            continue;
        }
        if (openBefore.Count == 0)
        {
            alreadyClosed.Add(pipe.Id);
            continue;
        }

        var making = new SubTransaction(doc);
        making.Start();
        string why = null;
        try
        {
            // The pipe's own type, so its own routing preferences.
            PlumbingUtils.PlaceCapOnOpenEnds(doc, pipe.Id, ElementId.InvalidElementId);
        }
        catch (Exception failure)
        {
            why = failure.Message + " A pipe type whose routing preferences name no cap fails here"
                + (capAsked == null ? "" : ", even when a cap type is given, because Revit places its own first")
                + "; REPORT_ROUTING_PREFERENCES is where the missing entry shows.";
        }
        // Outside the try: a regeneration that fails stops the whole call.
        if (why == null) doc.Regenerate();

        // The ends still open once Revit has placed its own, so that a cap which
        // comes off when it is changed is seen, and never left loose in the model.
        var openOnRevitsOwn = why == null ? openEndsOf(pipe) : null;

        if (why == null && capAsked != null)
        {
            try
            {
                foreach (var cap in fittingsAt(pipe, openBefore))
                    if (cap.GetTypeId() != capAsked.Id) cap.ChangeTypeId(capAsked.Id);
            }
            catch (Exception failure)
            {
                why = "Revit placed its own cap and would not change it to \"" + capAsked.FamilyName + ": "
                    + capAsked.Name + "\" - " + failure.Message;
            }
            if (why == null) doc.Regenerate();
        }

        // READ BACK: which ends are closed, and by what.
        var openAfter = why == null ? openEndsOf(pipe) : null;
        if (why == null && (openAfter == null || openOnRevitsOwn == null))
            why = "the cap was placed but the connectors could not be read again, so whether it took is unknown.";
        if (why == null && openAfter.Any(end => !openOnRevitsOwn.Contains(end)))
            why = "the cap came off the pipe when it was changed to \"" + capAsked.FamilyName + ": " + capAsked.Name
                + "\".";
        var standing = why == null ? fittingsAt(pipe, openBefore) : new List<FamilyInstance>();
        if (why == null && capAsked != null && standing.Any(cap => cap.GetTypeId() != capAsked.Id))
            why = "the cap did not become \"" + capAsked.FamilyName + ": " + capAsked.Name + "\" when read back.";

        if (why != null)
        {
            making.RollBack();
            stillOpen.Add(pipe.Id);
            findings.Add(pipe.Id + ": not capped, and left as it was - " + why);
            continue;
        }
        making.Commit();

        var closedHere = openBefore.Count - openAfter.Count;
        if (closedHere > 0)
        {
            endsCapped += closedHere;
            capped.Add(pipe.Id);
        }
        foreach (var cap in standing) capsPlaced[cap.Id] = cap.Symbol.FamilyName + ": " + cap.Symbol.Name;
        if (openAfter.Count > 0) stillOpen.Add(pipe.Id);
    }

    findings.Add("Capped " + endsCapped + " end(s) on " + capped.Count + " pipe(s). The number that "
        + "matters is ends: a pipe open at both ends takes two caps.");

    foreach (var type in capsPlaced.Values.GroupBy(each => each))
        findings.Add("Placed " + type.Count() + " of \"" + type.Key + "\""
            + (capAsked == null ? ", the cap Revit takes for the pipe." : ", the type asked for."));

    if (stillOpen.Count > 0)
    {
        findings.Add(stillOpen.Count + " pipe(s) still read open. That is the read-back, not the "
            + "call - a cap that was not placed leaves no error behind it.");
    }

    if (notPipes.Count > 0)
    {
        findings.Add(notPipes.Count + " element(s) in the set are not pipes and were not touched. "
            + "There is no equivalent call that caps a duct; a duct cap is drawn as part of the run.");
    }
}
