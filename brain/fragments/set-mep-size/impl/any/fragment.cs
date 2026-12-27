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
var alreadyIds = new List<ElementId>();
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
// THE SEGMENT'S OWN SIZE IS WRITTEN, never the number typed: 9.5 is the 9.525
// the segment lists, and 9.5 on the pipe would be a size of nobody's. Then the
// segment the pipe has AFTERWARDS is asked again. When one does not list the
// size, the whole write is rolled back and made again without that pipe - Revit
// takes its own work back, fittings included, which writing the old number
// would not.
//
// ONE REFUSED, THE OTHERS SET - true for a run refused here. An error Revit
// posts itself when the job is kept takes every run back with it.
//
// A pipe whose list cannot be read is written and said - as is a flexible pipe,
// which has no segment.
//
// VERSION 4 (2026-12-27, rows 5b-2456 and 5b-2457).
//
// A CONDUIT IS ASKED ITS STANDARD FIRST, as a pipe its segment. Revit 2024 kept
// 40 mm on a conduit whose standard has no 40 trade size - outside diameter 40
// too - and version 3 answered `sized 1`. The conduit type names its standard
// and Conduit Settings holds that standard's sizes, so the size is looked up
// before the write: not there, refused, with the nearest named.
//
// A CABLE TRAY IS NOT REFUSED, and that is Revit's own shape rather than a gap:
// Cable Tray Settings > Size is ONE list of single numbers for every tray, with
// no type or standard to it, a list to pick widths and heights from. A duct's
// list is the same kind. Both go on as in version 2. VERSION 5: a tray that then
// holds a size not in that list is said, with the nearest two.
//
// A SIZE THE RUN HOLDS ALREADY IS NOT WRITTEN AGAIN. Written, it was counted in
// `sized`, and the reply read KEPT over a finding that said nothing changed.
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
// Three places, so a size printed here - 9.525 - can be typed back and matches.
Func<double, string> mm = feet => Math.Round(feet * MillimetresPerFoot, 3)
    .ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
// The size the list holds for the one asked - the nearest within 0.05 mm - or
// zero when it holds none.
Func<List<double>, double, double> listedSize = (sizes, asked) =>
    sizes.Where(size => Math.Abs(size - asked) * MillimetresPerFoot < 0.05)
        .OrderBy(size => Math.Abs(size - asked)).FirstOrDefault();
Func<List<double>, double, bool> lists = (sizes, asked) => listedSize(sizes, asked) > 0;
// "'Copper - L' has no 47 mm size - its nearest are 38.1 and 50.8 mm". The list
// is smallest first.
Func<string, List<double>, double, string> hasNoSize = (name, sizes, asked) =>
{
    var near = new List<string>();
    if (sizes.Any(size => size < asked)) near.Add(mm(sizes.Last(size => size < asked)));
    if (sizes.Any(size => size > asked)) near.Add(mm(sizes.First(size => size > asked)));
    return "'" + name + "' has no " + mm(asked) + " mm size - its nearest "
        + (near.Count == 1 ? "is " : "are ") + string.Join(" and ", near) + " mm";
};
// VERSION 5: one sentence on the cable trays that hold a size, or none where the
// project's list has it. `sizes` null - the list was not read.
Func<List<double>, double, string, List<string>, string> traySays = (sizes, asked, name, trays) =>
{
    if (trays.Count == 0 || (sizes != null && lists(sizes, asked))) return "";
    var who = string.Join(", ", trays.Take(10)) + (trays.Count > 10 ? " and " + (trays.Count - 10) + " more" : "");
    return sizes == null
        ? "Whether " + mm(asked) + " mm is one of the project's cable tray sizes could not be read, so the " + name + " of "
            + trays.Count + " cable tray(s) was not checked against them: " + who
        : trays.Count + " cable tray(s) have a " + name + " of " + mm(asked) + " mm, which Revit keeps, but "
            + hasNoSize("Cable Tray Settings > Size", sizes, asked) + ": " + who;
};
// VERSION 5, row 5b-2529: one sentence on the runs that had a flow before the
// resize and have none after it, or none. Each run: its id, its flow before, its
// flow now. Under nought is a flow that could not be read, and nothing is said.
Func<List<Tuple<string, double, double>>, string> flowSays = runs =>
{
    var lost = runs.Where(one => one.Item2 > 1e-9 && one.Item3 >= 0.0 && one.Item3 <= 1e-9).Select(one => one.Item1).ToList();
    return lost.Count == 0 ? "" : "NO FLOW SINCE THE RESIZE: right after it, Revit gives no flow for " + lost.Count
        + " of these runs that had one before: " + string.Join(", ", lost.Take(10))
        + (lost.Count > 10 ? " and " + (lost.Count - 10) + " more" : "")
        + ". Read their flow again before anything is sized from it - where there is still none, check the system";
};
// ---- RUN ALONE: end
// A duct's or a pipe's flow as Revit holds it, or -1 where it has no such number.
Func<Element, double> flowOf = e =>
{
    try
    {
        foreach (var which in new[] { BuiltInParameter.RBS_DUCT_FLOW_PARAM, BuiltInParameter.RBS_PIPE_FLOW_PARAM })
        {
            var holds = e.get_Parameter(which);
            if (holds != null && holds.StorageType == StorageType.Double) return holds.HasValue ? holds.AsDouble() : 0.0;
        }
    }
    catch (Exception) { }
    return -1.0;
};
Func<PipeSegment, double, string> hasNo = (segment, asked) => hasNoSize(segment.Name, sizesOf(segment), asked);

// VERSION 4. The standard a conduit's type is set to, by name, or null - not read.
Func<Element, string> standardOf = e =>
{
    try
    {
        var type = doc.GetElement(e.GetTypeId());
        var holds = type == null ? null : type.get_Parameter(BuiltInParameter.CONDUIT_STANDARD_TYPE_PARAM);
        var named = holds == null ? "" : (holds.AsValueString() ?? "");
        return named.Length == 0 ? null : named;
    }
    catch (Exception) { return null; }
};
// Every size of that standard, a hidden one too, smallest first. Read once for
// each standard. Null - not readable.
var standardsRead = new Dictionary<string, List<double>>(StringComparer.OrdinalIgnoreCase);
Func<string, List<double>> standardSizes = named =>
{
    List<double> sizes;
    if (standardsRead.TryGetValue(named, out sizes)) return sizes;
    try
    {
        foreach (var pair in ConduitSizeSettings.GetConduitSizeSettings(doc))
        {
            if (!string.Equals(pair.Key ?? "", named, StringComparison.OrdinalIgnoreCase) || pair.Value == null) continue;
            sizes = new List<double>();
            foreach (ConduitSize size in pair.Value) sizes.Add(size.NominalDiameter);
            sizes.Sort();
            if (sizes.Count == 0) sizes = null;
            break;
        }
    }
    catch (Exception) { sizes = null; }
    standardsRead[named] = sizes;
    return sizes;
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
// What is to be written, decided before anything is: the run, the parameter,
// the size, its name, and what it holds now.
var plan = new List<Tuple<Element, BuiltInParameter, double, string, double>>();
var sizeNotChecked = new List<string>();
var flexNotChecked = new List<string>();
var standardNotChecked = new List<string>();
// "9.5 mm is the segment's own 9.525 mm" - once for each size.
var written = new List<string>();
var ownerNotRead = new List<string>();
// VERSION 5: every cable tray and the size asked of it.
var trayAsked = new List<Tuple<Element, BuiltInParameter, double, string>>();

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
        var toWrite = request.Item3;

        // VERSION 3: a pipe size no segment of its pipe type lists is not
        // written at all.
        // Written with no list looked at: named only when it IS written.
        List<string> notChecked = element is FlexPipe && request.Item1 == "diameter" ? flexNotChecked : null;
        if (element is Pipe && request.Item1 == "diameter")
        {
            var segments = segmentsOf(element);
            var readable = segments.Where(segment => segment != null && sizesOf(segment) != null).ToList();
            // The pipe's own segment is the first.
            var holder = readable.FirstOrDefault(segment => lists(sizesOf(segment), request.Item3));
            if (holder != null)
            {
                toWrite = listedSize(sizesOf(holder), request.Item3);
                if (mm(toWrite) != mm(request.Item3))
                {
                    var said = mm(request.Item3) + " mm is the " + mm(toWrite) + " mm of '" + holder.Name + "', so that is the size Revit was given";
                    if (!written.Contains(said)) written.Add(said);
                }
            }
            // Not read is not "not listed": it is written, and said.
            else if (readable.Count == 0 || readable.Count < segments.Count)
                notChecked = sizeNotChecked;
            else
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

        // VERSION 4: a conduit size its standard does not list is not written.
        if (element is Conduit && request.Item1 == "diameter")
        {
            var named = standardOf(element);
            var sizes = named == null ? null : standardSizes(named);
            if (sizes == null) notChecked = standardNotChecked;
            else if (lists(sizes, request.Item3))
            {
                toWrite = listedSize(sizes, request.Item3);
                if (mm(toWrite) != mm(request.Item3))
                {
                    var said = mm(request.Item3) + " mm is the " + mm(toWrite) + " mm of '" + named + "', so that is the size Revit was given";
                    if (!written.Contains(said)) written.Add(said);
                }
            }
            else
            {
                if (!refused.Contains(element.Id)) refused.Add(element.Id);
                findings.Add(label(element) + ": diameter " + mm(request.Item3) + " mm not set, it stays " + mm(was)
                    + " mm - its conduit standard " + hasNoSize(named, sizes, request.Item3)
                    + ". Ask for a trade size it lists, or add this one to the standard first");
                continue;
            }
        }

        // VERSION 5: a tray's size is written as asked, and looked up at the end.
        if (element is CableTray) trayAsked.Add(Tuple.Create(element, held, request.Item3, request.Item1));

        // VERSION 4: what it holds already is not written again - unless its own
        // segment does not list it, which the write below settles.
        if (Math.Abs(was - toWrite) <= 1e-9 && (request.Item1 != "diameter" || segmentSays(element, toWrite) == "")) continue;
        allAlready = false;
        if (notChecked != null) notChecked.Add(label(element));
        plan.Add(Tuple.Create(element, held, toWrite, request.Item1, was));
    }

    if (!touched && missed.Count > 0)
    {
        notApplicable.Add(element.Id);
        findings.Add(label(element) + ": not applicable - " + string.Join(", and ", missed));
    }
    else if (touched && allAlready) alreadyIds.Add(element.Id);
}

// VERSION 3: WRITTEN IN A STEP OF ITS OWN, ROLLED BACK WHEN IT WENT WRONG. A
// pipe Revit left on a segment that does not list the size - a rule of its type
// does, and Revit did not go over to that one - is taken out of the plan, and
// the rest is written again. Each round leaves out at least one, so it ends.
var flowsBefore = plan.GroupBy(step => step.Item1.Id)
    .Select(same => Tuple.Create(same.First().Item1, flowOf(same.First().Item1))).ToList();
var takenBack = new Dictionary<int, string>();
for (var again = plan.Count > 0; again;)
{
    again = false;
    pending.Clear();
    pendingParam.Clear();
    pendingAsked.Clear();
    pendingName.Clear();
    var pendingStep = new List<int>();
    var notTaken = new List<Tuple<ElementId, string>>();
    using (var attempt = new SubTransaction(doc))
    {
        attempt.Start();
        for (var n = 0; n < plan.Count; n++)
        {
            if (takenBack.ContainsKey(n)) continue;
            var step = plan[n];
            var parameter = step.Item1.get_Parameter(step.Item2);
            string why = null;
            try { if (parameter == null || !parameter.Set(step.Item3)) why = "Revit would not take it"; }
            catch (Exception failure) { why = "Revit refused it - " + failure.Message; }
            if (why != null)
            {
                notTaken.Add(Tuple.Create(step.Item1.Id, label(step.Item1) + ": " + step.Item4 + " " + mm(step.Item3)
                    + " mm not set, it stays " + mm(step.Item5) + " mm: " + why + segmentSays(step.Item1, step.Item3)));
                continue;
            }

            // Read BEFORE the regeneration: this is the value Revit took, and it is
            // the only moment it is available.
            pending.Add(step.Item1);
            pendingParam.Add(step.Item2);
            pendingAsked.Add(numericValue(parameter));
            pendingName.Add(step.Item4);
            pendingStep.Add(n);
        }

        // ONE regeneration for the whole batch. The snap is applied to everything
        // pending, and regenerating inside the loop turns a 400-element resize into
        // 400 model updates.
        if (pending.Count > 0) doc.Regenerate();

        for (var i = 0; i < pending.Count; i++)
        {
            var pipe = pending[i] as Pipe;
            if (pipe == null || pendingName[i] != "diameter") continue;
            var holds = pipe.get_Parameter(pendingParam[i]);
            var says = holds == null ? "" : segmentSays(pipe, numericValue(holds));
            if (says == "") continue;
            takenBack[pendingStep[i]] = says;
            again = true;
        }
        if (again) attempt.RollBack();
        else attempt.Commit();
    }
    if (again) continue;
    foreach (var one in notTaken)
    {
        if (!refused.Contains(one.Item1)) refused.Add(one.Item1);
        findings.Add(one.Item2);
    }
}
foreach (var n in takenBack.Keys.OrderBy(key => key))
{
    var step = plan[n];
    var holds = step.Item1.get_Parameter(step.Item2);
    if (!refused.Contains(step.Item1.Id)) refused.Add(step.Item1.Id);
    findings.Add(label(step.Item1) + ": diameter " + mm(step.Item3) + " mm was asked and Revit left the pipe on a segment "
        + "without it" + takenBack[n] + ". That was rolled back - it "
        + (holds == null ? "could not be read back" : "holds " + mm(numericValue(holds)) + " mm, as before"));
}
foreach (var said in written) findings.Add(said);
alreadyThatSize = alreadyIds.Count(id => !refused.Contains(id));

if (pending.Count > 0)
{
    // An element with both a width and a height appears twice, so a snap on
    // either must not count the element as sized. Collected first, decided after.
    var snappedIds = new List<ElementId>();
    var okIds = new List<ElementId>();

    for (var i = 0; i < pending.Count; i++)
    {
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

    // VERSION 5 (row 5b-2529): THE FLOW. Revit 2024 left whole duct systems with no
    // flow after a resize, every joint still closed. Read after the last
    // regeneration; what Revit does as the job is kept comes later and is not seen.
    var flowLost = flowSays(flowsBefore.Select(one => Tuple.Create(one.Item1.Id.ToString(), one.Item2, flowOf(one.Item1))).ToList());
    if (flowLost != "") findings.Add(flowLost);
}
if (ownerNotRead.Count > 0)
    findings.Add("Whether another user has it borrowed could not be read for " + ownerNotRead.Count + " run(s): "
        + string.Join(", ", ownerNotRead.Take(10)) + (ownerNotRead.Count > 10 ? " and " + (ownerNotRead.Count - 10) + " more" : ""));
if (sizeNotChecked.Count > 0)
    findings.Add(sizeNotChecked.Count + " pipe(s) were set without being checked against a segment, because their size "
        + "list could not be read: " + string.Join(", ", sizeNotChecked.Take(10))
        + (sizeNotChecked.Count > 10 ? " and " + (sizeNotChecked.Count - 10) + " more" : ""));
if (flexNotChecked.Count > 0)
    findings.Add(flexNotChecked.Count + " flexible pipe(s) were given the size with no list to check it against - a flexible pipe has "
        + "no pipe segment: " + string.Join(", ", flexNotChecked.Take(10))
        + (flexNotChecked.Count > 10 ? " and " + (flexNotChecked.Count - 10) + " more" : ""));
if (standardNotChecked.Count > 0)
    findings.Add(standardNotChecked.Count + " conduit(s) were set without being checked against a list of trade sizes, because "
        + "their conduit standard could not be read: " + string.Join(", ", standardNotChecked.Take(10))
        + (standardNotChecked.Count > 10 ? " and " + (standardNotChecked.Count - 10) + " more" : ""));
// VERSION 5 (2026-12-27, row 5b-2525): A TRAY SIZE THE PROJECT DOES NOT LIST IS
// SAID. Revit 2024 kept 310 and 320 mm, neither in its list, and version 4 said
// nothing. Read off the trays as they are NOW, so one Revit refused or changed is
// not named here - its own line above has it - and one that had it already is.
if (trayAsked.Count > 0)
{
    List<double> traySizes = null;
    try
    {
        traySizes = new List<double>();
        foreach (MEPSize size in CableTraySizes.GetCableTraySizes(doc)) traySizes.Add(size.NominalDiameter);
        traySizes.Sort();
        if (traySizes.Count == 0) traySizes = null;
    }
    catch (Exception) { traySizes = null; }
    foreach (var same in trayAsked.GroupBy(one => one.Item4 + mm(one.Item3)))
    {
        var holding = new List<string>();
        foreach (var one in same)
        {
            var holds = one.Item1.get_Parameter(one.Item2);
            if (holds != null && Math.Abs(numericValue(holds) - one.Item3) * MillimetresPerFoot < 0.05)
                holding.Add(one.Item1.Id.ToString());
        }
        var says = traySays(traySizes, same.First().Item3, same.First().Item4, holding);
        if (says != "") findings.Add(says);
    }
}
if (alreadyThatSize > 0)
    findings.Add(alreadyThatSize + " of the runs given were already that size, so nothing changed on them.");
