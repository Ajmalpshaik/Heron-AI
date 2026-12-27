// NOT STANDALONE. Assumes `doc`, `elements`, `width`, `height` and `diameter`
// are in scope; leaves `sized`, `snapped`, `notApplicable`, `refused` and
// `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// ===========================================================================
// A TRUE RETURN VALUE IS NOT EVIDENCE THAT THE SIZE WAS WRITTEN.
// ===========================================================================
//
// Revit snaps a size to the nearest one the type's size table carries. The set
// returns TRUE, nothing throws, and a run asked for 77 comes out 80. A fragment
// that trusts the return value reports a clean success over a different number,
// and the model and the answer disagree from then on.
//
// THE CHECK USES THE SNAP'S OWN TIMING:
//
//   * immediately after the set, the parameter still reports WHAT WAS ASKED FOR
//   * the snap happens at REGENERATION, not at the set
//
// So read the internal double straight after the set, regenerate once, read it
// again, and compare. Two numbers from the same API in the same units - no
// string parsing, no display units, no rounding tolerance.
//
// THIS LOGIC HAS A SECOND HOME, DELIBERATELY, AND THEY MUST STAY IN STEP.
// WRITE_ELEMENT_PARAMETERS carries the same before/after check for a parameter
// named by the user. This fragment cannot delegate to it: that one finds a
// parameter by NAME, which is the display name and therefore the language
// Revit is running in, and "Width" finds nothing on a French install. Sizes are
// reached by BuiltInParameter here for exactly that reason. Two homes for one
// lesson is a cost; a size that silently does nothing in another language is a
// bigger one.
//
// ZERO MEANS "LEAVE IT ALONE", not "set it to zero". Setting a duct width to
// zero is refused by Revit anyway, and treating 0 as a request would make it
// impossible to set a diameter without also stating a width.
//
// A SIZE THAT DOES NOT APPLY TO THE SHAPE IS NOT A FAILURE. Width and height do
// not exist on round duct, diameter does not exist on rectangular. A mixed list
// is a normal thing to be handed, so those are named separately from a genuine
// refusal.

// MILLIMETRES IN, FEET INSIDE (D-71). Every length a caller types is
// millimetres. The add-in converts an XYZ at the boundary and cannot convert a
// bare double - nothing in a contract says which doubles are lengths - so the
// conversion belongs here, once, before the value is used for anything.
const double MillimetresPerFoot = 304.8;
width = width / MillimetresPerFoot;
height = height / MillimetresPerFoot;
diameter = diameter / MillimetresPerFoot;

var sized = 0;
var snapped = new List<ElementId>();
var notApplicable = new List<ElementId>();
var refused = new List<ElementId>();

// Integer storage reads through AsInteger and returns 0 from AsDouble. Sizes
// are doubles, but the read is written once and used on both sides of the
// regeneration so the two comparisons cannot drift apart.
Func<Parameter, double> numericValue = p =>
    p.StorageType == StorageType.Integer ? (double)p.AsInteger() : p.AsDouble();

// Accepted by the set, and therefore not yet believed. Three parallel lists,
// because the parameter is looked up again after the regeneration rather than
// held across it.
var pending = new List<Element>();
var pendingParam = new List<BuiltInParameter>();
var pendingAsked = new List<double>();
var pendingName = new List<string>();

// VERSION 2 (2026-12-21, row 5b-2235, issue #1994).
//
// A PIPE'S DIAMETER IS NOT A DUCT'S. Revit keeps a round duct's diameter in
// RBS_CURVE_DIAMETER_PARAM, a pipe's in RBS_PIPE_DIAMETER_PARAM and a conduit's
// in RBS_CONDUIT_DIAMETER_PARAM, and a cable tray has a width and a height of
// its own. Version 1 asked every run for the duct's, so a DN25 steel pipe came
// back "not applicable" and was never resized - its proof was on ducts alone.
var widthParams = new[] { BuiltInParameter.RBS_CURVE_WIDTH_PARAM, BuiltInParameter.RBS_CABLETRAY_WIDTH_PARAM };
var heightParams = new[] { BuiltInParameter.RBS_CURVE_HEIGHT_PARAM, BuiltInParameter.RBS_CABLETRAY_HEIGHT_PARAM };
var diameterParams = new[] { BuiltInParameter.RBS_CURVE_DIAMETER_PARAM, BuiltInParameter.RBS_PIPE_DIAMETER_PARAM,
    BuiltInParameter.RBS_CONDUIT_DIAMETER_PARAM };

// Why a run did not take the size, and what each snapped one became.
var findings = new List<string>();
var alreadyThatSize = 0;
Func<double, string> mm = feet => Math.Round(feet * MillimetresPerFoot, 1)
    .ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
Func<Element, string> label = e => (e.Category == null ? "element" : e.Category.Name) + " " + e.Id;

// VERSION 3 (2026-12-27, row 5b-2409, issue #2330).
//
// A PIPE IS ASKED ITS SEGMENT FIRST. Revit 2024 took 47 mm on a copper pipe
// whose segment lists no 47, kept it through the regeneration with no wall
// thickness, and versions 1 and 2 answered `sized 1` - the read-back below
// agrees with a size Revit KEEPS, listed or not. Now the size is looked up
// before the write: in the pipe's own segment and in every segment its pipe
// type's routing rules name, because Revit may change the segment with the
// size. In none of them - the pipe is left as it is, refused by name. In one -
// it is written, and the segment the pipe has AFTERWARDS is asked again: one
// that does not list the size either has the old diameter put back.
//
// ONE REFUSED, THE OTHERS SET - true for a run refused here. An error Revit
// posts itself when the job is kept takes every run back with it.
//
// Only a pipe has such a list to ask. A duct, a cable tray and a conduit go on
// as in version 2, and a pipe whose list cannot be read is written and said.
Func<Element, List<PipeSegment>> segmentsOf = e =>
{
    var found = new List<PipeSegment>();
    var pipe = e as Pipe;
    if (pipe == null) return found;
    try { if (pipe.PipeSegment != null) found.Add(pipe.PipeSegment); }
    catch (Exception) { }
    try
    {
        var manager = pipe.PipeType == null ? null : pipe.PipeType.RoutingPreferenceManager;
        var rules = manager == null ? 0 : manager.GetNumberOfRules(RoutingPreferenceRuleGroupType.Segments);
        for (var i = 0; i < rules; i++)
        {
            var rule = manager.GetRule(RoutingPreferenceRuleGroupType.Segments, i);
            var segment = rule == null ? null : doc.GetElement(rule.MEPPartId) as PipeSegment;
            if (segment != null && !found.Any(have => have != null && have.Id == segment.Id)) found.Add(segment);
        }
    }
    // A null: there is a segment here that could not be read.
    catch (Exception) { found.Add(null); }
    return found;
};
// Read once for each segment: 400 pipes share a handful. Null - not readable.
var sizesRead = new Dictionary<ElementId, List<double>>();
Func<PipeSegment, List<double>> sizesOf = segment =>
{
    List<double> sizes;
    if (sizesRead.TryGetValue(segment.Id, out sizes)) return sizes;
    try
    {
        sizes = new List<double>();
        foreach (MEPSize size in segment.GetSizes()) sizes.Add(size.NominalDiameter);
        sizes.Sort();
        if (sizes.Count == 0) sizes = null;
    }
    catch (Exception) { sizes = null; }
    sizesRead[segment.Id] = sizes;
    return sizes;
};
// ---- RUN ALONE: begin
Func<List<double>, double, bool> lists = (sizes, asked) =>
    sizes.Any(size => Math.Abs(size - asked) * MillimetresPerFoot < 0.05);
// ---- RUN ALONE: end
// "'Copper - L' has no 47 mm size - its nearest are 38.1 and 50.8 mm"
Func<PipeSegment, double, string> hasNo = (segment, asked) =>
{
    var sizes = sizesOf(segment);
    var near = new List<string>();
    if (sizes.Any(size => size < asked)) near.Add(mm(sizes.Last(size => size < asked)));
    if (sizes.Any(size => size > asked)) near.Add(mm(sizes.First(size => size > asked)));
    return "'" + segment.Name + "' has no " + mm(asked) + " mm size - its nearest "
        + (near.Count == 1 ? "is " : "are ") + string.Join(" and ", near) + " mm";
};

// For a pipe: whether its segment's size list has the size asked for.
Func<Element, double, string> segmentSays = (e, asked) =>
{
    var pipe = e as Pipe;
    if (pipe == null) return "";
    try
    {
        var segment = pipe.PipeSegment;
        if (segment == null || sizesOf(segment) == null || lists(sizesOf(segment), asked)) return "";
        return " - its pipe segment " + hasNo(segment, asked);
    }
    catch (Exception) { return ""; }
};
// What a diameter was before it was written, so one that ends on a segment
// without the size can be put back.
var pendingWas = new List<double>();
var sizeNotChecked = new List<string>();
var ownerNotRead = new List<string>();

// VERSION 3: UNDER 1 mm IS METRES TYPED FOR MILLIMETRES. No run is that small,
// so 0.4 is a 400 mm duct asked for in the wrong unit, and nothing is touched.
// ---- RUN ALONE: begin
var tooSmall = new[] { width, height, diameter }.Where(v => v > 0 && v * MillimetresPerFoot < 1).ToList();
// ---- RUN ALONE: end
if (tooSmall.Count > 0)
{
    foreach (var element in elements) if (element != null) refused.Add(element.Id);
    findings.Add("Nothing was changed - " + (tooSmall[0] * MillimetresPerFoot).ToString("0.####",
        System.Globalization.CultureInfo.InvariantCulture) + " mm is no duct or pipe size. Sizes are in millimetres: 0.4 m is 400.");
}

// VERSION 3: WHAT A RUN IS JOINED TO, at its ends and along it, counted before
// and after, so a join the new size cost is named. -1 - could not be counted.
Func<Element, int> joinsOf = e =>
{
    try
    {
        var curve = e as MEPCurve;
        if (curve == null || curve.ConnectorManager == null) return -1;
        var joined = 0;
        foreach (Connector connector in curve.ConnectorManager.Connectors)
            if ((connector.ConnectorType == ConnectorType.End || connector.ConnectorType == ConnectorType.Curve)
                && connector.IsConnected) joined++;
        return joined;
    }
    catch (Exception) { return -1; }
};
var joinsBefore = new Dictionary<ElementId, int>();
foreach (var element in elements)
    if (element != null && tooSmall.Count == 0) joinsBefore[element.Id] = joinsOf(element);

foreach (var element in tooSmall.Count > 0 ? new List<Element>() : elements)
{
    if (element == null) continue;

    // VERSION 3: a run another user has borrowed is left out before the write.
    // An error Revit posts for it at the end would take every run back.
    if (doc.IsWorkshared)
    {
        string borrower = null;
        try
        {
            string owner;
            if (WorksharingUtils.GetCheckoutStatus(doc, element.Id, out owner) == CheckoutStatus.OwnedByOtherUser)
                borrower = string.IsNullOrEmpty(owner) ? "another user" : owner;
        }
        catch (Exception) { ownerNotRead.Add(label(element)); }
        if (borrower != null)
        {
            if (!refused.Contains(element.Id)) refused.Add(element.Id);
            findings.Add(label(element) + ": left as it was - it is borrowed by " + borrower
                + ". They relinquish it, then ask again");
            continue;
        }
    }

    // VERSION 2: each size with the parameters that can hold it.
    var wanted = new List<Tuple<string, BuiltInParameter[], double>>();
    if (width > 0) wanted.Add(Tuple.Create("width", widthParams, width));
    if (height > 0) wanted.Add(Tuple.Create("height", heightParams, height));
    if (diameter > 0) wanted.Add(Tuple.Create("diameter", diameterParams, diameter));

    var touched = false;
    var missed = new List<string>();
    var allAlready = true;

    foreach (var request in wanted)
    {
        // The one this kind of run carries - a writable one before a read-only.
        Parameter parameter = null;
        var held = BuiltInParameter.INVALID;
        foreach (var candidate in request.Item2)
        {
            var found = element.get_Parameter(candidate);
            if (found == null) continue;
            if (parameter != null && (found.IsReadOnly || !parameter.IsReadOnly)) continue;
            parameter = found;
            held = candidate;
        }

        if (parameter == null || parameter.IsReadOnly)
        {
            // The shape does not carry this size. Noted per ELEMENT below, not
            // per parameter, so a round duct in a rectangular batch is reported
            // once rather than twice.
            missed.Add(parameter == null
                ? "it has no " + request.Item1 + " to set"
                : "its " + request.Item1 + " is read-only");
            continue;
        }

        touched = true;
        var was = numericValue(parameter);
        if (Math.Abs(was - request.Item3) > 1e-9) allAlready = false;

        // VERSION 3: a pipe size no segment of its pipe type lists is not
        // written at all.
        if (element is Pipe && request.Item1 == "diameter")
        {
            var segments = segmentsOf(element);
            var readable = segments.Where(segment => segment != null && sizesOf(segment) != null).ToList();
            var listed = readable.Any(segment => lists(sizesOf(segment), request.Item3));
            // Not read is not "not listed": it is written, and said.
            if (!listed && (readable.Count == 0 || readable.Count < segments.Count))
                sizeNotChecked.Add(label(element));
            else if (!listed)
            {
                if (!refused.Contains(element.Id)) refused.Add(element.Id);
                findings.Add(label(element) + ": diameter " + mm(request.Item3) + " mm not set, it stays " + mm(was)
                    + " mm - its pipe segment " + hasNo(readable[0], request.Item3)
                    + (readable.Count == 1 ? "" : ". Nor has " + string.Join(", nor ",
                        readable.Skip(1).Select(segment => "'" + segment.Name + "'"))
                        + ", the other segments of its pipe type")
                    + ". Ask for a size it lists, or add this one to the segment first");
                continue;
            }
        }

        string why = null;
        try { if (!parameter.Set(request.Item3)) why = "Revit would not take it"; }
        catch (Exception failure) { why = "Revit refused it - " + failure.Message; }
        if (why != null)
        {
            if (!refused.Contains(element.Id)) refused.Add(element.Id);
            findings.Add(label(element) + ": " + request.Item1 + " " + mm(request.Item3) + " mm not set, it stays "
                + mm(was) + " mm: " + why + segmentSays(element, request.Item3));
            continue;
        }

        // Read BEFORE the regeneration: this is the value Revit took, and it is
        // the only moment it is available.
        pending.Add(element);
        pendingParam.Add(held);
        pendingAsked.Add(numericValue(parameter));
        pendingName.Add(request.Item1);
        pendingWas.Add(was);
    }

    if (!touched && missed.Count > 0)
    {
        notApplicable.Add(element.Id);
        findings.Add(label(element) + ": not applicable - " + string.Join(", and ", missed));
    }
    else if (touched && allAlready && !refused.Contains(element.Id)) alreadyThatSize++;
}

if (pending.Count > 0)
{
    // ONE regeneration for the whole batch. The snap is applied to everything
    // pending, and regenerating inside the loop turns a 400-element resize into
    // 400 model updates.
    doc.Regenerate();

    // An element with both a width and a height appears twice, so a snap on
    // either must not count the element as sized. Collected first, decided after.
    var snappedIds = new List<ElementId>();
    var okIds = new List<ElementId>();

    // VERSION 3: a pipe that kept the size on a segment that does not list it -
    // a rule of its type does, and Revit did not go over to that one. The old
    // diameter goes back, all of them before one more regeneration.
    var putBack = new List<int>();
    var putBackWhy = new List<string>();
    for (var i = 0; i < pending.Count; i++)
    {
        var pipe = pending[i] as Pipe;
        if (pipe == null || pendingName[i] != "diameter") continue;
        var held = pipe.get_Parameter(pendingParam[i]);
        if (held == null) continue;
        var kept = numericValue(held);
        var says = segmentSays(pipe, kept);
        if (says == "") continue;
        string trouble = null;
        try { if (!held.Set(pendingWas[i])) trouble = "Revit would not take the old size back"; }
        catch (Exception failure) { trouble = "Revit refused the old size - " + failure.Message; }
        putBack.Add(i);
        putBackWhy.Add(says + (trouble == null ? "" : ". " + trouble));
    }
    if (putBack.Count > 0) doc.Regenerate();
    for (var k = 0; k < putBack.Count; k++)
    {
        var i = putBack[k];
        var held = pending[i].get_Parameter(pendingParam[i]);
        if (!refused.Contains(pending[i].Id)) refused.Add(pending[i].Id);
        findings.Add(label(pending[i]) + ": diameter " + mm(pendingAsked[i]) + " mm was asked and Revit left the pipe on a "
            + "segment without it" + putBackWhy[k] + ". It "
            + (held == null ? "could not be read back" : "holds " + mm(numericValue(held)) + " mm now, and held "
                + mm(pendingWas[i]) + " mm before"));
    }

    for (var i = 0; i < pending.Count; i++)
    {
        if (putBack.Contains(i)) continue;
        var parameter = pending[i].get_Parameter(pendingParam[i]);

        if (parameter == null)
        {
            // The check could not be run. Not counted as sized, and not assumed
            // away - silence about a check that did not happen is how an
            // unproven claim becomes a believed one.
            if (!snappedIds.Contains(pending[i].Id)) snappedIds.Add(pending[i].Id);
            findings.Add(label(pending[i]) + ": its " + pendingName[i] + " could not be read back after the write");
            continue;
        }

        var stored = numericValue(parameter);
        var want = pendingAsked[i];

        // Both sides came from the same API in the same internal units, so the
        // only tolerance needed is for floating point itself.
        if (Math.Abs(stored - want) <= Math.Abs(want) * 1e-9 + 1e-12)
        {
            if (!okIds.Contains(pending[i].Id)) okIds.Add(pending[i].Id);
        }
        else
        {
            if (!snappedIds.Contains(pending[i].Id)) snappedIds.Add(pending[i].Id);
            findings.Add(label(pending[i]) + ": " + pendingName[i] + " " + mm(want) + " mm was asked and Revit holds "
                + mm(stored) + " mm" + segmentSays(pending[i], want));
        }
    }

    foreach (var id in snappedIds) snapped.Add(id);
    foreach (var id in okIds)
    {
        // A width that landed and a height that snapped is a SNAPPED element,
        // not a sized one. The element is only sized if nothing about it moved.
        // Nor is it when Revit refused the other size of the two.
        if (!snappedIds.Contains(id) && !refused.Contains(id)) sized++;
    }

    // VERSION 3: the neighbours. Read after the last regeneration.
    var joinsNotRead = 0;
    foreach (var element in pending.GroupBy(e => e.Id).Select(g => g.First()))
    {
        int before;
        if (!joinsBefore.TryGetValue(element.Id, out before)) before = -1;
        var after = joinsOf(element);
        if (before < 0 || after < 0) joinsNotRead++;
        else if (after < before)
            findings.Add(label(element) + ": CAME APART - it was joined at " + before + " place(s) and is at " + after
                + " now. Look at its ends and its taps, or undo");
    }
    if (joinsNotRead > 0)
        findings.Add("Whether " + joinsNotRead + " of the runs are still joined to their neighbours could not be read");
}
if (ownerNotRead.Count > 0)
    findings.Add("Whether another user has it borrowed could not be read for " + ownerNotRead.Count + " run(s): "
        + string.Join(", ", ownerNotRead.Take(10)) + (ownerNotRead.Count > 10 ? " and " + (ownerNotRead.Count - 10) + " more" : ""));
if (sizeNotChecked.Count > 0)
    findings.Add(sizeNotChecked.Count + " pipe(s) were set without being checked against a segment, because their size "
        + "list could not be read: " + string.Join(", ", sizeNotChecked.Take(10))
        + (sizeNotChecked.Count > 10 ? " and " + (sizeNotChecked.Count - 10) + " more" : ""));
if (alreadyThatSize > 0)
    findings.Add(alreadyThatSize + " of the runs given were already that size, so nothing changed on them.");
