// NOT STANDALONE. Assumes `doc`, `elements`, `points`, `tangentMm` and
// `maxLengthMm` are in scope; leaves `reshaped`, `shapes`, `notReshaped`,
// `refused`, `report` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION and does not open one (Golden Rule 16).
//
// WHAT IT DOES. Reshapes a flex duct or flex pipe that is ALREADY THERE, in
// place - the way a modeller drags a flex's vertex grips in Revit - instead of
// deleting it and drawing it again. Its two END POINTS ARE NEVER MOVED: they
// are read off the element and written back as they were, so each end stays
// joined to what it is joined to. Revit's own rule (FlexDuct.Points /
// FlexPipe.Points, 2014+): "If the end points are changed, the connection will
// be maintained by Revit automatically. The set operation will fail if the
// modification makes the connection invalid."
//
// TWO WAYS:
//   points given   the new INTERIOR points, x,y,z in millimetres, ";" between
//                  them - the ends are added from the element. One flex only.
//   points "none"  the smooth "make it flow" shape: each end leaves along the
//                  facing of what it is joined to for a straight lead of
//                  `tangentMm`, then a smooth curve (a cubic Bezier, sampled
//                  at 7 points) joins the two leads - an S for an offset, a
//                  sweep for a turn, two points for a straight.
//
// WHY. 2026-12-20, QPDC, Ajmal PS: FCU supply branches to linear slot
// diffuser collars. Flexes drawn tight (2 or 4 points over a 237 mm across x
// 164 mm down offset at d200) showed almost nothing in 3D, and the only fix
// was delete, save, redraw - a save on the real model each time, and the
// joints dropped in between. CREATE_MEP_RUNS only DRAWS a new flex.
//
// EACH END'S AIM. A joined end leaves along the facing of the connector it is
// joined to (that connector faces out of its own element, into the flex) - the
// same sign rule CREATE_MEP_RUNS version 6 found on Revit 2024: a good flex end
// faces the OPPOSITE of what it meets. A free end in the smooth shape is aimed
// at the other end's lead; in the points shape, along its first or last
// segment. The flex's own old tangents are never trusted: version 6 measured
// Revit leaving them sideways.
//
// ALL OR NOTHING - ARTICLE 8. A flex Revit will not reshape, an end that moved
// or came unjoined, or a flex over `maxLengthMm` THROWS and the whole call is
// rolled back. Anything handed in that is not a flex, or a flex someone else
// owns, is named and left as it was.

var refused = "";
var findings = new List<string>();
var reshaped = new List<ElementId>();
var shapes = new List<string>();
var notReshaped = new List<string>();
var report = "";

var mmPerFoot = 304.8;
var invariant = System.Globalization.CultureInfo.InvariantCulture;
var numberStyle = System.Globalization.NumberStyles.Float;

// Two points closer than this are one point to a flex: interior points closer
// to their neighbour are dropped (smooth) or refused (given).
var closest = 5.0 / mmPerFoot;
var bendSamples = 7;

Func<double, string> mmText = ft => (ft * mmPerFoot).ToString("0.#", invariant);
Func<XYZ, string> pointText = p => (p.X * mmPerFoot).ToString("0", invariant) + ","
    + (p.Y * mmPerFoot).ToString("0", invariant) + "," + (p.Z * mmPerFoot).ToString("0", invariant);
Func<XYZ, string> facingText = v => "("
    + v.X.ToString("0.###", invariant) + "," + v.Y.ToString("0.###", invariant) + ","
    + v.Z.ToString("0.###", invariant) + ")";
Func<XYZ, XYZ, double> angleOff = (a, b) =>
    Math.Acos(Math.Max(-1.0, Math.Min(1.0, a.Normalize().DotProduct(b.Normalize())))) * 180.0 / Math.PI;
Func<Element, string> named = e =>
{
    var category = e.Category == null ? "element" : e.Category.Name;
    return category + " '" + e.Name + "' (id " + e.Id + ")";
};

// The end connector of a flex nearest a point.
Func<MEPCurve, XYZ, Connector> endNear = (curve, at) =>
{
    Connector best = null;
    var bestGap = double.MaxValue;
    foreach (Connector c in curve.ConnectorManager.Connectors)
    {
        if (c.ConnectorType != ConnectorType.End) continue;
        var gap = c.Origin.DistanceTo(at);
        if (gap < bestGap) { bestGap = gap; best = c; }
    }
    return best;
};

// What an end connector is joined to: the other element's connector, or null.
// VERSION 3 (2026-12-28, row 5b-2977): THE INSULATION ON A FLEX IS NOT WHAT IT IS JOINED
// TO. It is an MEPCurve and answers in AllRefs with a Reference connector that has no
// position, so version 2 could aim an insulated flex at its own insulation.
Func<Connector, ElementId, Connector> partnerOf = (c, self) =>
{
    if (c == null || !c.IsConnected) return null;
    foreach (Connector other in c.AllRefs)
    {
        if (other == null || other.Owner == null || other.Owner.Id == self) continue;
        if ((other.ConnectorType & ConnectorType.Physical) == 0 || other.Owner is InsulationLiningBase) continue;
        if (!(other.Owner is MEPCurve) && !(other.Owner is FamilyInstance)) continue;
        return other;
    }
    return null;
};

Func<IList<XYZ>, double> polyLength = list =>
{
    var total = 0.0;
    for (var i = 1; i < list.Count; i++) total += list[i].DistanceTo(list[i - 1]);
    return total;
};

// ---- the interior points, when given -------------------------------------
var givenText = (points ?? "").Trim();
var useGiven = givenText.Length > 0 && !givenText.Equals("none", StringComparison.OrdinalIgnoreCase);
var given = new List<XYZ>();
var badPoints = new List<string>();
if (useGiven)
{
    foreach (var raw in givenText.Split(';'))
    {
        var one = raw.Trim();
        if (one.Length == 0) continue;
        var parts = one.Split(',');
        double x, y, z;
        if (parts.Length != 3
            || !double.TryParse(parts[0].Trim(), numberStyle, invariant, out x)
            || !double.TryParse(parts[1].Trim(), numberStyle, invariant, out y)
            || !double.TryParse(parts[2].Trim(), numberStyle, invariant, out z))
        {
            badPoints.Add("'" + one + "'");
            continue;
        }
        given.Add(new XYZ(x / mmPerFoot, y / mmPerFoot, z / mmPerFoot));
    }
}

// ---- what was handed in --------------------------------------------------
var flexes = new List<MEPCurve>();
foreach (var e in elements ?? new List<Element>())
{
    if (e == null) continue;
    if (!(e is FlexDuct) && !(e is FlexPipe))
    {
        notReshaped.Add(named(e) + ": not a flex duct or a flex pipe - only a flex has points to "
            + "reshape. Left as it is.");
        continue;
    }
    if (doc.IsWorkshared)
    {
        string owner;
        if (WorksharingUtils.GetCheckoutStatus(doc, e.Id, out owner) == CheckoutStatus.OwnedByOtherUser)
        {
            notReshaped.Add(named(e) + ": borrowed by " + owner + " - left as it is.");
            continue;
        }
    }
    flexes.Add((MEPCurve)e);
}

if (flexes.Count == 0)
{
    refused = "Nothing was reshaped: no flex duct or flex pipe was handed in. Select the flex "
        + "(or name it with FILTER_ELEMENTS_BY_ID) and run this again.";
}
else if (badPoints.Count > 0)
{
    refused = "Nothing was reshaped: " + string.Join(", ", badPoints) + " is not a point - write "
        + "each as x,y,z in millimetres with ; between them, or leave points out for the smooth shape.";
}
else if (useGiven && flexes.Count != 1)
{
    refused = "Nothing was reshaped: points were given and " + flexes.Count + " flexes were handed in. "
        + "Given points fit ONE flex - select just that one, or leave points out for the smooth "
        + "shape on all of them.";
}
else if (useGiven && given.Count == 0)
{
    refused = "Nothing was reshaped: points was given but held no point.";
}
else if (tangentMm < 0 || maxLengthMm < 0)
{
    refused = "Nothing was reshaped: a lead or a length cannot be below zero.";
}

if (refused.Length == 0)
{
    var problems = new List<string>();
    // Read back after one regeneration, for every flex together.
    var checks = new List<object[]>();

    foreach (var flex in flexes)
    {
        var label = (flex is FlexDuct ? "Flex duct" : "Flex pipe") + " " + flex.Id;
        var duct = flex as FlexDuct;
        var pipe = flex as FlexPipe;
        var old = duct != null ? duct.Points : pipe.Points;
        if (old == null || old.Count < 2)
        {
            problems.Add(label + ": its points could not be read");
            continue;
        }
        var p0 = old[0];
        var p3 = old[old.Count - 1];
        var oldLengthFt = 0.0;
        var lengthParam = flex.get_Parameter(BuiltInParameter.CURVE_ELEM_LENGTH);
        if (lengthParam != null) oldLengthFt = lengthParam.AsDouble();

        var startEnd = endNear(flex, p0);
        var lastEnd = endNear(flex, p3);
        if (startEnd == null || lastEnd == null || startEnd.Origin.DistanceTo(lastEnd.Origin) < closest)
        {
            problems.Add(label + ": its two end connectors could not be told apart");
            continue;
        }
        var startPartner = partnerOf(startEnd, flex.Id);
        var lastPartner = partnerOf(lastEnd, flex.Id);

        // Size, for the default lead: the diameter, or the larger side.
        var sizeFt = 0.0;
        try
        {
            sizeFt = startEnd.Shape == ConnectorProfileType.Round
                ? startEnd.Radius * 2.0
                : Math.Max(startEnd.Width, startEnd.Height);
        }
        catch { sizeFt = 0.0; }

        var chord = p3 - p0;
        var chordFt = chord.GetLength();
        if (chordFt < 3.0 * closest)
        {
            problems.Add(label + ": its two ends are " + mmText(chordFt) + " mm apart - too close to shape");
            continue;
        }

        // Directions of travel: leaving the first end, arriving at the last.
        XYZ leave = null, arrive = null;
        string leaveFrom, arriveFrom;
        if (startPartner != null)
        {
            leave = startPartner.CoordinateSystem.BasisZ.Normalize();
            leaveFrom = "joined to " + startPartner.Owner.Id + ", leaves along its facing";
        }
        else leaveFrom = "free";
        if (lastPartner != null)
        {
            arrive = lastPartner.CoordinateSystem.BasisZ.Normalize().Negate();
            arriveFrom = "joined to " + lastPartner.Owner.Id + ", arrives against its facing";
        }
        else arriveFrom = "free";

        var newPoints = new List<XYZ>();
        var how = "";
        if (useGiven)
        {
            newPoints.Add(p0);
            newPoints.AddRange(given);
            newPoints.Add(p3);
            for (var i = 1; i < newPoints.Count; i++)
            {
                if (newPoints[i].DistanceTo(newPoints[i - 1]) < closest)
                    problems.Add(label + ": point " + pointText(newPoints[i]) + " is under "
                        + mmText(closest) + " mm from the point before it");
            }
            if (leave == null)
            {
                leave = (newPoints[1] - newPoints[0]).Normalize();
                leaveFrom = "free, aimed along its first segment";
            }
            if (arrive == null)
            {
                arrive = (newPoints[newPoints.Count - 1] - newPoints[newPoints.Count - 2]).Normalize();
                arriveFrom = "free, aimed along its last segment";
            }
            how = "through the " + given.Count + " point(s) given";
        }
        else
        {
            var lead = tangentMm > 0 ? tangentMm / mmPerFoot : Math.Max(sizeFt, 50.0 / mmPerFoot);
            var leadAsked = lead;
            if (lead > chordFt / 3.0) lead = chordFt / 3.0;

            // A free end aims at the other end's lead point (or the chord).
            if (leave == null && arrive == null)
            {
                leave = chord.Normalize();
                arrive = chord.Normalize();
                leaveFrom = "free, aimed at the other end";
                arriveFrom = "free, aimed from the other end";
            }
            else if (leave == null)
            {
                leave = ((p3 - arrive.Multiply(lead)) - p0).Normalize();
                leaveFrom = "free, aimed at the other end's lead";
            }
            else if (arrive == null)
            {
                arrive = (p3 - (p0 + leave.Multiply(lead))).Normalize();
                arriveFrom = "free, aimed from the other end's lead";
            }

            var a = p0 + leave.Multiply(lead);
            var b = p3 - arrive.Multiply(lead);
            var straight = chord.Normalize();
            var isStraight = leave.DotProduct(straight) > Math.Cos(Math.PI / 180.0)
                && arrive.DotProduct(straight) > Math.Cos(Math.PI / 180.0);

            // VERSION 2 - A TIGHT OFFSET STAYS TWO POINTS (Ajmal PS, 2026-12-20,
            // "Yes, change it"). Group TM: on a d200 flex 237 mm and 347 mm
            // apart the 11-point S drew NO better in 3D than 4 points (TM
            // pictures), and in QPDC the 2-point flex drew fine once there was
            // room. So where the ends face the same way with under 1.5 x the
            // size straight between them, no bend points are added: the flex
            // is two points with its ends aimed, and the room warning below
            // says what does help.
            var tightOffset = sizeFt > 0 && leave.DotProduct(arrive) > Math.Cos(Math.PI / 6.0)
                && chord.DotProduct(leave) < 1.5 * sizeFt;

            newPoints.Add(p0);
            if (isStraight)
            {
                how = "straight - the two ends face each other, so two points";
            }
            else if (tightOffset)
            {
                how = "two points, ends aimed - too tight for a smooth S, which draws no better here";
            }
            else
            {
                var span = a.DistanceTo(b);
                var handle = 0.4 * span;
                var c1 = a + leave.Multiply(handle);
                var c2 = b - arrive.Multiply(handle);
                var curve = new List<XYZ> { a };
                for (var k = 1; k <= bendSamples; k++)
                {
                    var s = (double)k / (bendSamples + 1);
                    var u = 1.0 - s;
                    curve.Add(a.Multiply(u * u * u) + c1.Multiply(3.0 * u * u * s)
                        + c2.Multiply(3.0 * u * s * s) + b.Multiply(s * s * s));
                }
                curve.Add(b);
                foreach (var p in curve)
                {
                    if (p.DistanceTo(newPoints[newPoints.Count - 1]) < closest) continue;
                    if (p.DistanceTo(p3) < closest) continue;
                    newPoints.Add(p);
                }
                how = "smooth - straight leads of " + mmText(lead) + " mm"
                    + (lead < leadAsked - 1e-9 ? " (asked " + mmText(leadAsked) + ", cut to a third of the "
                        + mmText(chordFt) + " mm between the ends)" : "")
                    + " out of each end, then a smooth curve through " + (newPoints.Count - 1) + " point(s)";
            }
            newPoints.Add(p3);
        }

        // ROOM, NOT POINTS (field result, QPDC 2026-12-20): d200 flex, branch
        // end facing +Y, collar neck facing -Y, 164 mm lower. 237 mm apart
        // along Y, the 2-, 4- and 6-point flexes ALL drew badly in 3D; with
        // the branch cut back 110 mm (347 mm apart) a plain 2-point flex drew
        // fine - Ajmal PS: "its worked". So when the two ends face the same
        // way (an offset), the straight distance along that way is measured
        // and a warning given under 1.5 x the size: 300 mm at d200, which
        // puts 237 under and 347 over. A warning only - it still reshapes
        // (version 2: in the smooth shape, as two points).
        if (sizeFt > 0 && leave.DotProduct(arrive) > Math.Cos(Math.PI / 6.0))
        {
            var room = chord.DotProduct(leave);
            var needed = 1.5 * sizeFt;
            if (room < needed)
            {
                var warning = label + ": only " + mmText(room) + " mm straight between its ends along their "
                    + "facing, under 1.5 x its " + mmText(sizeFt) + " mm size (" + mmText(needed) + " mm) - "
                    + "a flex this tight may not draw properly in 3D whatever its points. Shorten the "
                    + "branch or move the terminal for more room.";
                findings.Add("NOT ENOUGH ROOM. " + warning);
                how += " - NOT ENOUGH ROOM, see findings";
            }
        }

        var routeFt = polyLength(newPoints);
        if (maxLengthMm > 0 && routeFt * mmPerFoot > maxLengthMm)
        {
            problems.Add(label + ": the new shape measures at least " + mmText(routeFt) + " mm, over the "
                + maxLengthMm.ToString("0", invariant) + " mm limit given");
            continue;
        }

        try
        {
            if (duct != null)
            {
                duct.Points = newPoints;
                duct.StartTangent = leave;
                duct.EndTangent = arrive;
            }
            else
            {
                pipe.Points = newPoints;
                pipe.StartTangent = leave;
                pipe.EndTangent = arrive;
            }
        }
        catch (Exception failure)
        {
            problems.Add(label + ": Revit would not reshape it - " + failure.Message);
            continue;
        }

        checks.Add(new object[] { label, flex, p0, p3, leave, arrive, leaveFrom, arriveFrom,
            startPartner == null ? null : startPartner.Owner.Id,
            lastPartner == null ? null : lastPartner.Owner.Id, how, oldLengthFt, old.Count });
    }

    if (problems.Count == 0 && checks.Count > 0)
    {
        doc.Regenerate();
        foreach (var check in checks)
        {
            var label = (string)check[0];
            var flex = (MEPCurve)check[1];
            var lines = new List<string>();
            for (var side = 0; side < 2; side++)
            {
                var at = (XYZ)check[2 + side];
                var aim = (XYZ)check[4 + side];
                var from = (string)check[6 + side];
                var partnerId = (ElementId)check[8 + side];
                var which = side == 0 ? "first end" : "last end";
                var end = endNear(flex, at);
                if (end == null)
                {
                    problems.Add(label + ", " + which + ": its connector could not be read back");
                    continue;
                }
                var moved = end.Origin.DistanceTo(at);
                if (moved > 0.5 / mmPerFoot)
                    problems.Add(label + ", " + which + ": it moved " + mmText(moved) + " mm - the ends are not to move");
                var text = which + " at " + pointText(end.Origin) + " (" + from + ")";
                if (partnerId != null)
                {
                    var partner = partnerOf(end, flex.Id);
                    if (partner == null || partner.Owner.Id != partnerId)
                    {
                        problems.Add(label + ", " + which + ": it was joined to " + partnerId
                            + " and is not any more");
                        continue;
                    }
                    text += ", still joined to " + partnerId + ", gap "
                        + mmText(end.Origin.DistanceTo(partner.Origin)) + " mm";
                }
                else text += ", not joined (it was not before)";
                // A first end faces back against its leave; a last end along its arrive.
                var wantFacing = side == 0 ? aim.Negate() : aim;
                var off = angleOff(end.CoordinateSystem.BasisZ, wantFacing);
                text += ", faces " + facingText(end.CoordinateSystem.BasisZ.Normalize())
                    + (off <= 1.0 ? " - lines up" : " - " + off.ToString("0", invariant) + " degrees OFF its aim");
                lines.Add(text);
            }

            var duct = flex as FlexDuct;
            var pipe = flex as FlexPipe;
            var after = duct != null ? duct.Points : pipe.Points;
            var lengthParam = flex.get_Parameter(BuiltInParameter.CURVE_ELEM_LENGTH);
            var newLengthFt = lengthParam == null ? 0.0 : lengthParam.AsDouble();
            if (maxLengthMm > 0 && newLengthFt * mmPerFoot > maxLengthMm)
                problems.Add(label + ": Revit measures it " + mmText(newLengthFt) + " mm, over the "
                    + maxLengthMm.ToString("0", invariant) + " mm limit given");

            reshaped.Add(flex.Id);
            shapes.Add(label + ": " + (string)check[10] + "; " + (int)check[12] + " point(s) before, "
                + (after == null ? 0 : after.Count) + " now; length " + mmText((double)check[11])
                + " -> " + mmText(newLengthFt) + " mm; " + string.Join("; ", lines));
        }
    }

    if (problems.Count > 0)
    {
        throw new InvalidOperationException(string.Format(
            "{0} problem(s) reshaping the flex, so NOTHING was kept - one request is one change, "
            + "whole or not at all (Article 8): {1}", problems.Count, string.Join(" | ", problems)));
    }
}

if (refused.Length > 0)
{
    report = refused;
    findings.Add(refused);
}
else
{
    report = "Reshaped " + reshaped.Count + " flex(es) in place, ends kept where they were: "
        + string.Join(" || ", shapes);
    foreach (var said in findings)
        if (said.StartsWith("NOT ENOUGH ROOM", StringComparison.Ordinal)) report += " " + said;
    findings.Add("Each end stays on the point it was on and joined to what it was joined to - read back.");
}
foreach (var left in notReshaped) findings.Add(left);
if (notReshaped.Count > 0) report += " Left as they were: " + string.Join("; ", notReshaped);
