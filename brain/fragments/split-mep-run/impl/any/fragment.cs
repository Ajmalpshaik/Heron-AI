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
// VERSION 4 (row 5b-2951): AND EVERY RUN SPLIT HAS ONE - which id is which
// piece, how long each is, and that the halves are joined straight to each
// other with no coupling. A run in a group is refused before it is touched
// (row 5b-2964).
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16) and does not open one.
//
// MILLIMETRES TO FEET BY ARITHMETIC (D-20).
//
// TWO UTILITIES, ONE JOB, AND NO SHARED BASE THAT DOES IT. Duct and Pipe both
// derive from MEPCurve and MEPCurve has no break of its own; the break lives on
// MechanicalUtils for ducts and PlumbingUtils for pipes, with identical
// signatures and no common ancestor. So the type test is not defensiveness -
// it is the only way to reach either call.
//
// CABLE TRAY AND CONDUIT (version 4, row 5b-2960) derive from MEPCurve too and
// have NO break at all. They are cut the way a modeller without the Split tool
// would do it: the run is shortened to the point and a copy of it is the other
// half, which takes over what the far end was joined to. In a step of its own,
// taken back whole when any part of it fails.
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

// Inside a block to the end, so what this works with is not printed in the answer.
{
// Which finding is told by where its pieces lie, once every run is cut.
var saidAfter = new List<Tuple<int, Func<string>>>();

// Feet to the millimetres the modeller typed, to a tenth.
Func<double, string> asMm = feet => Math.Round(feet * 304.8, 1).ToString(System.Globalization.CultureInfo.InvariantCulture);

// A cable tray or a conduit cut by shortening it and copying it. Item1 is the
// new half, null when it was not made; Item2 says why.
Func<MEPCurve, XYZ, Tuple<ElementId, string>> cutByCopy = (run, at) =>
{
    var where = run.Location as LocationCurve;
    var whole = where.Curve as Line;
    if (whole == null) return Tuple.Create((ElementId)null, "it is not straight, and only a straight one can be cut");
    using (var step = new SubTransaction(doc))
    {
        step.Start();
        var why = "";
        try
        {
            var farEnd = whole.GetEndPoint(1);
            Func<MEPCurve, Connector> farOf = one => one.ConnectorManager.Connectors.Cast<Connector>()
                .Where(c => c.ConnectorType == ConnectorType.End).OrderBy(c => c.Origin.DistanceTo(farEnd)).First();
            var far = farOf(run);
            var wasJoinedTo = far.AllRefs.Cast<Connector>().Where(c => c.Owner != null && c.Owner.Id != run.Id
                && c.ConnectorType != ConnectorType.Logical && !(c.Owner is MEPSystem)).ToList();
            foreach (var other in wasJoinedTo) far.DisconnectFrom(other);
            var copy = ElementTransformUtils.CopyElement(doc, run.Id, XYZ.Zero)
                .Select(id => doc.GetElement(id)).OfType<MEPCurve>().FirstOrDefault();
            if (copy == null) why = "Revit made no copy of it";
            else
            {
                where.Curve = Line.CreateBound(whole.GetEndPoint(0), at);
                (copy.Location as LocationCurve).Curve = Line.CreateBound(at, farEnd);
                doc.Regenerate();
                foreach (var other in wasJoinedTo) farOf(copy).ConnectTo(other);
                if (wasJoinedTo.Count == 0 || farOf(copy).IsConnected)
                {
                    step.Commit();
                    return Tuple.Create(copy.Id, "");
                }
                why = "what its far end was joined to would not join the new half";
            }
        }
        catch (Exception failure) { why = failure.Message; }
        if (!step.HasEnded()) step.RollBack();
        return Tuple.Create((ElementId)null, why);
    }
};

foreach (var element in elements)
{
    if (element == null) continue;

    var isDuct = element is Duct;
    var isPipe = element is Pipe;
    var isTray = element is CableTray;

    // Everything else lands here, and is said by category at the end: a
    // thousand walls are one sentence.
    if (!isDuct && !isPipe && !isTray && !(element is Conduit)) { notMepCurve.Add(element.Id); continue; }

    var kindName = isDuct ? "Duct" : isPipe ? "Pipe" : isTray ? "Cable tray" : "Conduit";

    // A RUN IN A GROUP IS NOT CUT (version 4, row 5b-2964). Revit 2024 lets one
    // copy of the group be cut and says nothing: the other copies keep the whole
    // run, and the new piece is outside the group.
    if (element.GroupId != null && element.GroupId != ElementId.InvalidElementId)
    {
        var itsGroup = doc.GetElement(element.GroupId);
        refused.Add(element.Id);
        findings.Add(string.Format("{0} {1} was not split, and nothing on it was changed: it is in the group '{2}' (id {3}), and a cut "
            + "from outside changes this copy of the group alone. Split it by hand in Edit Group in Revit, or Ungroup it first and ask again",
            kindName, element.Id, itsGroup == null ? "(name not read)" : itsGroup.Name, element.GroupId));
        continue;
    }

    var location = element.Location as LocationCurve;
    if (location == null || location.Curve == null)
    {
        notMepCurve.Add(element.Id);
        findings.Add(string.Format("{0} {1} has no centre line to measure along, so it was not split", kindName, element.Id));
        continue;
    }

    var curve = location.Curve;
    var length = curve.Length;
    var startWas = curve.GetEndPoint(0);
    var alongWas = (curve.GetEndPoint(1) - startWas).Normalize();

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
        if (isDuct) newId = MechanicalUtils.BreakCurve(doc, element.Id, at);
        else if (isPipe) newId = PlumbingUtils.BreakCurve(doc, element.Id, at);
        else
        {
            var cut = cutByCopy((MEPCurve)element, at);
            newId = cut.Item1;
            revitSaid = cut.Item2;
        }
    }
    catch (Exception notBroken) { revitSaid = notBroken.Message; }

    // InvalidElementId comes back when Revit declined the break - a run owned by
    // somebody else, one whose connectors will not
    // divide. Recorded rather than reported as a success with a bad id.
    if (newId == null || newId == ElementId.InvalidElementId)
    {
        refused.Add(element.Id);
        findings.Add(string.Format("{0} {1} ({2} mm long) was not split at {3} mm: {4}",
            kindName, element.Id, asMm(length), asMm(distance),
            revitSaid.Length > 0
                ? "Revit refused it: " + revitSaid
                : "Revit declined the break and gave no reason. One that another user owns is the usual one"));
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

    // VERSION 4 (row 5b-2951): WHICH ID IS WHICH PIECE. Revit keeps the old id on
    // one part and gives the new id to the other, and not always the same way
    // round - on Revit 2024 the old id was seen on the part AFTER the point - so
    // each piece is read back and told by where its middle lies, never by its id.
    // After every run is cut and the model is worked out once more: before that
    // Revit 2024 still gave the old half's place as the whole run's, and both
    // parts were said to be at the start.
    Func<Element, string> pieceSaid = piece =>
    {
        var where = piece == null ? null : piece.Location as LocationCurve;
        if (where == null || where.Curve == null) return "could not be read back";
        var middle = (where.Curve.GetEndPoint(0) + where.Curve.GetEndPoint(1)) * 0.5;
        return "is the part " + ((middle - startWas).DotProduct(alongWas) < (at - startWas).DotProduct(alongWas)
                ? "at the start" : "at the far end")
            + ", " + asMm(where.Curve.Length) + " mm long";
    };
    Func<string> pieces = () => string.Format("{0} {1} ({2} mm long) was split at {3} mm from its start: {1} {4}, and the new {5} {6}",
        kindName, element.Id, asMm(length), asMm(distance), pieceSaid(doc.GetElement(element.Id)), newId, pieceSaid(doc.GetElement(newId)));
    const string JoinedStraight = ". The two are joined straight to each other, with no coupling between them";

    saidAfter.Add(Tuple.Create(findings.Count, pieces));
    if (alreadyJoined) { halvesJoined.Add(element.Id); findings.Add(JoinedStraight); continue; }

    bool nowJoined = false;
    var openBecause = "";
    if (first != null && second != null)
    {
        try { first.ConnectTo(second); nowJoined = first.IsConnected; }
        catch (Exception notJoined) { nowJoined = false; openBecause = ": " + notJoined.Message; }
    }

    if (nowJoined) { halvesJoined.Add(element.Id); findings.Add(JoinedStraight); }
    else
    {
        halvesLeftOpen.Add(element.Id);
        findings.Add(". The two are NOT joined to each other - the run is open at the cut" + openBecause);
    }
}

if (saidAfter.Count > 0) doc.Regenerate();
foreach (var later in saidAfter) findings[later.Item1] = later.Item2() + findings[later.Item1];

foreach (var kindGiven in elements.Where(e => e != null && !(e is Duct) && !(e is Pipe) && !(e is CableTray) && !(e is Conduit))
    .GroupBy(e => e.Category != null ? e.Category.Name : e.GetType().Name))
    findings.Add(string.Format("{0} of what was given {1} not a duct or a pipe but {2}: only a duct, a pipe, a cable tray or a conduit is split here",
        kindGiven.Count(), kindGiven.Count() == 1 ? "is" : "are", kindGiven.Key));
}
