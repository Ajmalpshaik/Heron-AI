// NOT STANDALONE. Assumes `elements` and `distance` are in scope; leaves
// `offset`, `notLinear`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). `distance` is in MILLIMETRES,
// converted below (D-71).
//
// THIS IS A PLAN OFFSET. The offset direction is fixed to the world vertical,
// which means the run moves sideways within a horizontal plane - the normal
// case, a parallel run beside another. A VERTICAL RISER OR A SLOPED RUN WILL
// NOT DO WHAT YOU EXPECT: there is no meaningful "sideways in plan" for a pipe
// going straight up. Not a defect, but not this fragment's job either.
//
// THE SIGN PICKS THE SIDE, AND IT IS NOT "LEFT" OR "RIGHT". Which side a
// positive distance lands on follows the run's own direction, so two parallel
// ducts drawn in opposite directions offset to opposite sides for the same
// number. If it lands on the wrong side, flip the sign - there is no naming
// that would make this predictable without knowing how each run was drawn.
//
// OFFSETTING CONNECTED MEP BREAKS THE CONNECTIONS. The geometry moves and the
// fittings do not follow, so the run comes apart at every joint. Revit's
// behaviour, not this fragment's, and the same caveat the plain move carries.
// Reconnect afterwards, or offset the fittings with it.
//
// IN PLACE ONLY. A parallel COPY is COPY_ELEMENTS and then this, which is the
// composition doing its job rather than a mode this fragment has to grow.
//
// VERSION 2 (2026-12-28, row 5b-2459) - COUNTED WHERE IT STANDS. Version 1 set
// the new line and counted the run on that alone, and Revit can take a line and
// leave the run where it was. Now each run is read after one regeneration and
// counted only where both its ends lie on the line it was sent to - ON it, not at
// its ends, because a fitting may lengthen a neighbour along its own line. A run
// that is not there is in `refused`, and `findings` says why. Where not one run
// left its place, the whole step is rolled back.

// MILLIMETRES IN, FEET INSIDE (D-71). Every length a caller types is
// millimetres. The add-in converts an XYZ at the boundary and cannot convert a
// bare double - nothing in a contract says which doubles are lengths - so the
// conversion belongs here, once, before the value is used for anything.
const double MillimetresPerFoot = 304.8;
distance = distance / MillimetresPerFoot;

var offset = 0;
var notLinear = new List<ElementId>();
var refused = new List<ElementId>();
var findings = new List<string>();

const double StoodStill = 1e-6;
const double OnTheLine = 1.0 / MillimetresPerFoot;
var why = new List<string>();

// Revit's own words, on one line.
Func<Exception, string> saidBy = failure => "Revit refused it - " + string.Join(" ", (failure.Message ?? "").Split(
    new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Take(1).ToArray()).Trim().TrimEnd('.');

// Why Revit held it, from what the element itself says - or nothing, never a guess.
Func<Element, string> heldBy = element =>
{
    try
    {
        if (element.GroupId != null && !element.GroupId.Equals(ElementId.InvalidElementId))
            return ": it is in a group (id " + element.GroupId + ")";
        if (element.Pinned) return ": it is pinned";
    }
    catch (Exception) { }
    return "";
};

// How far a point lies off a line that goes on past its ends.
Func<Curve, XYZ, double> offTheLine = (target, point) =>
{
    var whole = target.Clone();
    try { whole.MakeUnbound(); } catch (Exception) { }
    return whole.Distance(point);
};

var plan = new List<Tuple<Element, XYZ, XYZ, Curve>>();
foreach (var element in elements)
{
    if (element == null) continue;
    var line = element.Location as LocationCurve;
    if (line == null || line.Curve == null) { notLinear.Add(element.Id); continue; }

    Curve moved = null;
    var said = "Revit gave no line that far to the side of it";
    // An offset Revit cannot construct - an arc offset inward past its own
    // centre is the usual one, where the result would have a negative radius.
    try { moved = line.Curve.CreateOffset(distance, XYZ.BasisZ); }
    catch (Exception failure) { said = saidBy(failure); }
    if (moved == null) { refused.Add(element.Id); why.Add("id " + element.Id + " - " + said); continue; }

    plan.Add(Tuple.Create(element, line.Curve.GetEndPoint(0), line.Curve.GetEndPoint(1), moved));
}

if (Math.Abs(distance) < StoodStill)
{
    findings.Add("An offset of 0 mm moves nothing, so nothing was changed");
}
else if (plan.Count > 0)
{
    var model = plan[0].Item1.Document;
    using (var attempt = new SubTransaction(model))
    {
        attempt.Start();
        var refusedBecause = new Dictionary<ElementId, string>();
        foreach (var step in plan)
        {
            // Revit refuses a pinned one only at the end, and takes every other
            // move back with it - so it is never tried.
            var pinned = false;
            try { pinned = step.Item1.Pinned; } catch (Exception) { }
            if (pinned) { refusedBecause[step.Item1.Id] = "it was not tried" + heldBy(step.Item1); continue; }
            // Constrained by a host, or joined to something that will not give:
            // named, and the rest of the batch still runs.
            try { ((LocationCurve)step.Item1.Location).Curve = step.Item4; }
            catch (Exception failure) { refusedBecause[step.Item1.Id] = saidBy(failure); }
        }

        // A run's line does not update until the document regenerates.
        model.Regenerate();

        var shiftedAny = false;
        foreach (var step in plan)
        {
            var place = step.Item1.IsValidObject ? step.Item1.Location as LocationCurve : null;
            var now = place == null ? null : place.Curve;
            var still = now != null && now.GetEndPoint(0).DistanceTo(step.Item2) <= StoodStill
                && now.GetEndPoint(1).DistanceTo(step.Item3) <= StoodStill;
            if (!still) shiftedAny = true;

            string said;
            var tried = !refusedBecause.TryGetValue(step.Item1.Id, out said);
            var off = now == null ? double.MaxValue
                : Math.Max(offTheLine(step.Item4, now.GetEndPoint(0)), offTheLine(step.Item4, now.GetEndPoint(1)));
            if (tried && !still && off < OnTheLine) { offset++; continue; }

            refused.Add(step.Item1.Id);
            why.Add("id " + step.Item1.Id + " - " + (!tried ? said
                : (now == null ? "its line could not be read back"
                    : still ? "Revit took the new line and left it where it was"
                    : "it stands " + Math.Round(off * MillimetresPerFoot, 1).ToString("0.#",
                        System.Globalization.CultureInfo.InvariantCulture) + " mm off the line it was sent to") + heldBy(step.Item1)));
        }

        if (shiftedAny) attempt.Commit();
        else attempt.RollBack();
        if (!shiftedAny) why.Add("nothing moved, so nothing was kept - the model is as it was");
    }
}

if (offset > 0)
    findings.Add(offset + " run(s) moved " + Math.Round(Math.Abs(distance) * MillimetresPerFoot, 1).ToString("0.#",
        System.Globalization.CultureInfo.InvariantCulture) + " mm sideways, read back on each");
if (notLinear.Count > 0)
    findings.Add(notLinear.Count + " element(s) have no line of their own to offset. MOVE_ELEMENTS moves those");
if (why.Count > 0)
    findings.Add(refused.Count + " did NOT move as asked: " + string.Join("; ", why.Take(10))
        + (why.Count > 10 ? "; and " + (why.Count - 10) + " more" : ""));
