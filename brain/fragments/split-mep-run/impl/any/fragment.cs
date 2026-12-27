// NOT STANDALONE. Assumes `doc`, `elements` and `distanceMm` are in scope;
// leaves `created`, `refused`, `notMepCurve` and `findings` behind.
//
// VERSION 3 (row 5b-2502): EVERY RUN NOT SPLIT HAS A SENTENCE. Versions 1 and 2
// put the id in `refused` and nothing else, so a distance longer than the run
// read REFUSED with a number and no reason. `findings` now says why, in the
// modeller's millimetres, with the run's own length - and Revit's own words
// when Revit declined. A break Revit THROWS on is caught for that run alone,
// where it used to stop the whole call.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16) and does not open one.
//
// MILLIMETRES TO FEET BY ARITHMETIC (D-20).
//
// TWO UTILITIES, ONE JOB, AND NO SHARED BASE THAT DOES IT. Duct and Pipe both
// derive from MEPCurve and MEPCurve has no break of its own; the break lives on
// MechanicalUtils for ducts and PlumbingUtils for pipes, with identical
// signatures and no common ancestor. So the type test is not defensiveness -
// it is the only way to reach either call. Cable tray and conduit derive from
// MEPCurve too and have NO break at all, which is why they are named as
// unsupported rather than attempted.
//
// THE POINT IS EVALUATED ON THE CURVE, NOT INTERPOLATED BETWEEN ITS ENDS.
// Evaluate(t, true) walks the curve's own parameterisation, so it is right for
// a curved run as well as a straight one. Splitting the straight line between
// the endpoints of a bend would put the break off the duct entirely, and Revit
// would take the nearest point on the run instead - a break that silently
// lands somewhere other than where it was asked for.
//
// A BREAK AT AN END IS NOT A BREAK. Asking for zero, or for the full length,
// produces one zero-length segment; those are refused rather than made,
// because a zero-length duct is an element that passes every check and cannot
// be selected on screen.

var distance = distanceMm / 304.8;

var created = new List<ElementId>();
var halvesJoined = new List<ElementId>();
var halvesLeftOpen = new List<ElementId>();

// The connectors of one element nearest a point - the ends either side of the
// cut. Written once because both halves are asked the same question.
Func<Element, XYZ, List<Connector>> connectorsNear = (element2, where) =>
{
    var found = new List<Connector>();
    var curve2 = element2 as MEPCurve;
    if (curve2 == null) return found;
    ConnectorManager manager = null;
    try { manager = curve2.ConnectorManager; } catch { }
    if (manager == null) return found;
    ConnectorSet set = null;
    try { set = manager.Connectors; } catch { }
    if (set == null) return found;
    foreach (Connector connector in set) if (connector != null) found.Add(connector);
    return found;
};
var refused = new List<ElementId>();
var notMepCurve = new List<ElementId>();
var findings = new List<string>();

// Feet to the millimetres the modeller typed, to a tenth.
Func<double, string> asMm = feet => Math.Round(feet * 304.8, 1).ToString(System.Globalization.CultureInfo.InvariantCulture);

foreach (var element in elements)
{
    if (element == null) continue;

    var isDuct = element is Duct;
    var isPipe = element is Pipe;

    // Cable tray and conduit land here, and so does everything else. They are
    // MEPCurves that Revit gives no break for, so this is the honest place for
    // them - not `refused`, which would suggest the split was attempted.
    // They are said by category at the end: a thousand walls are one sentence.
    if (!isDuct && !isPipe) { notMepCurve.Add(element.Id); continue; }

    var kindName = isDuct ? "Duct" : "Pipe";

    var location = element.Location as LocationCurve;
    if (location == null || location.Curve == null)
    {
        notMepCurve.Add(element.Id);
        findings.Add(string.Format("{0} {1} has no centre line to measure along, so it was not split", kindName, element.Id));
        continue;
    }

    var curve = location.Curve;
    var length = curve.Length;

    // Outside the run, or exactly at either end. The tolerance is a
    // millimetre's worth of feet: closer than that to an end and the shorter
    // half is not a duct anybody can work with.
    if (distance <= 1.0 / 304.8 || distance >= length - 1.0 / 304.8)
    {
        refused.Add(element.Id);
        findings.Add(string.Format(
            distance <= 1.0 / 304.8
                ? "{0} {1} was not split: {2} mm from its start is at the start itself. It is {3} mm long, so give a distance between 0 and {3} mm"
                : distance > length + 1.0 / 304.8
                    ? "{0} {1} was not split: it is only {3} mm long, and the split was asked for {2} mm from its start. Give a distance below {3} mm"
                    : "{0} {1} was not split: {2} mm from its start is at its far end. It is {3} mm long, so give a distance below {3} mm",
            kindName, element.Id, asMm(distance), asMm(length)));
        continue;
    }

    // Normalised, so Evaluate walks the curve's own parameterisation rather
    // than a straight line between its ends.
    var at = curve.Evaluate(distance / length, true);

    // Revit's own words when it throws, kept for the sentence below.
    ElementId newId = null;
    var revitSaid = "";
    try
    {
        newId = isDuct
            ? MechanicalUtils.BreakCurve(doc, element.Id, at)
            : PlumbingUtils.BreakCurve(doc, element.Id, at);
    }
    catch (Exception notBroken) { revitSaid = notBroken.Message; }

    // InvalidElementId comes back when Revit declined the break - a run inside
    // a group, one owned by somebody else, one whose connectors will not
    // divide. Recorded rather than reported as a success with a bad id.
    if (newId == null || newId == ElementId.InvalidElementId)
    {
        refused.Add(element.Id);
        findings.Add(string.Format("{0} {1} ({2} mm long) was not split at {3} mm: {4}",
            kindName, element.Id, asMm(length), asMm(distance),
            revitSaid.Length > 0
                ? "Revit refused it: " + revitSaid
                : "Revit declined the break and gave no reason. A run inside a group, or one another user owns, is the usual one"));
        continue;
    }

    created.Add(newId);

    // VERSION 2. THE JOINT IN THE MIDDLE IS ITS OWN QUESTION.
    //
    // The far ends keep whatever they were connected to. Whether the two new
    // halves are joined TO EACH OTHER is not the same fact, and the earlier
    // library measured the break leaving it open - a run that traces as two
    // systems while looking perfect on screen. Unverified here, so this asks
    // rather than asserts: the connectors nearest the cut are found, joined if
    // they are not already, and which happened is reported.
    var halves = new List<Element>();
    halves.Add(doc.GetElement(element.Id));
    halves.Add(doc.GetElement(newId));

    Connector first = null, second = null;
    double closest = double.MaxValue;
    bool alreadyJoined = false;

    foreach (var oneEnd in connectorsNear(halves[0], at))
    {
        foreach (var otherEnd in connectorsNear(halves[1], at))
        {
            if (oneEnd == null || otherEnd == null) continue;

            bool joined = false;
            try
            {
                foreach (Connector reference in oneEnd.AllRefs)
                {
                    if (reference == null || reference.Owner == null) continue;
                    if (reference.Owner.Id == newId) { joined = true; break; }
                }
            }
            catch { }
            if (joined) { alreadyJoined = true; break; }

            double apart;
            try { apart = oneEnd.Origin.DistanceTo(otherEnd.Origin); } catch { continue; }
            if (apart < closest) { closest = apart; first = oneEnd; second = otherEnd; }
        }
        if (alreadyJoined) break;
    }

    if (alreadyJoined) { halvesJoined.Add(element.Id); continue; }

    bool nowJoined = false;
    var openBecause = "";
    if (first != null && second != null)
    {
        try { first.ConnectTo(second); nowJoined = first.IsConnected; }
        catch (Exception notJoined) { nowJoined = false; openBecause = ": " + notJoined.Message; }
    }

    if (nowJoined) halvesJoined.Add(element.Id);
    else
    {
        halvesLeftOpen.Add(element.Id);
        findings.Add(string.Format("{0} {1} was split, and its two halves are NOT joined to each other - the run is open at the cut{2}",
            kindName, element.Id, openBecause));
    }
}

foreach (var kindGiven in elements.Where(e => e != null && !(e is Duct) && !(e is Pipe))
    .GroupBy(e => e.Category != null ? e.Category.Name : e.GetType().Name))
    findings.Add(string.Format("{0} of what was given {1} not a duct or a pipe but {2}: Revit splits ducts and pipes and nothing else",
        kindGiven.Count(), kindGiven.Count() == 1 ? "is" : "are", kindGiven.Key));
