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

// For a pipe: whether its segment's size list has the size asked for.
Func<Element, double, string> segmentSays = (e, asked) =>
{
    var pipe = e as Pipe;
    if (pipe == null) return "";
    try
    {
        var segment = pipe.PipeSegment;
        if (segment == null) return "";
        foreach (MEPSize size in segment.GetSizes())
            if (Math.Abs(size.NominalDiameter - asked) * MillimetresPerFoot < 0.05) return "";
        return " - its pipe segment '" + segment.Name + "' has no " + mm(asked) + " mm size";
    }
    catch (Exception) { return ""; }
};

foreach (var element in elements)
{
    if (element == null) continue;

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
}
if (alreadyThatSize > 0)
    findings.Add(alreadyThatSize + " of the runs given were already that size, so nothing changed on them.");
