// NOT STANDALONE. Assumes `doc`, `elements`, `slopeRatio`, `slope`,
// `anchorEnd`, `fallAwayFromAnchor` and `maxEndMoveMm` are in scope; leaves
// `sloped`, `findings`, `risers`, `bothEndsConnected`, `inGroup` and `refused`
// behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// ===========================================================================
// THIS MOVES REAL GEOMETRY. IT IS NOT A COSMETIC CHANGE.
// ===========================================================================
//
// Setting a run's fall changes where its ends are in space, which changes what
// its fittings sit on, which can drag or break a joint at either end. Every
// row reported says whether the end being moved had something connected to it.
//
// WHAT IS NEVER TOUCHED, AND WHY EACH TEST IS GEOMETRIC RATHER THAN A NUMBER:
//
//   A GROUP MEMBER. A move on one is SILENTLY IGNORED by Revit - it returns
//   normally and changes nothing. Refused before anything is attempted, because
//   counting that call as success is how a report claims work nobody can see.
//   Note the trap inside the trap: the MEMBER reports Pinned = true while the
//   GROUP reports false, so asking the group gives the wrong answer.
//
//   A RISER. A run that rises more than it runs is steeper than 45 degrees and
//   is a stack or a drop, not a graded line. A millimetre threshold does not
//   catch this: a 2 m drop with 10 mm of horizontal run passes any sane minimum
//   run and would be RE-DRAWN 10 MM LONG, destroying the pipe.
//
//   A RUN WITH NOTHING TO SLOPE AGAINST. Horizontal run at or below the
//   document's own short-curve tolerance means both ends sit over each other -
//   there is no length to fall over, and the new curve would be zero length.
//
//   AN END THAT WOULD MOVE FURTHER THAN ASKED. The guard against a typed ratio.
//
// AN UNKNOWN WORD IS NEVER TAKEN AS "low" (version 2, row 5b-2341). Version 1 held
// the lower end for any word it did not know, so "downstream" or a typing slip
// moved the wrong end with nothing said. The four words are asked for, and
// anything else stops the run before a pipe is touched. So does a ratio that is
// not above 0 - a negative one falls the other way - and a limit that is not a
// number, which no move is ever past. An empty value is still "low", and is said.
//
// A RUN THAT DID NOT LAND IS PUT BACK. Each run is written in a SubTransaction,
// and one that is refused, or does not read back where it was sent, is as it was
// before - never left part-way with the word "refused" beside it.
//
// EVERY WRITE IS READ BACK. Revit has more than one way to accept a write and
// do nothing with it - a constraint, a pinned neighbour, a group - and every
// one of them returns normally. The end is re-measured against where it was
// asked to go, and a run that did not move is reported as REFUSED rather than
// counted as done. That read-back is the fragment, not a nicety around it.
//
// THE SLOPE PARAMETER IS READ, NEVER WRITTEN. On a plain pipe Revit's Slope
// reports what the geometry is doing. Writing it to say something the geometry
// does not do puts a lie into every schedule that reads it.

var sloped = 0;
var findings = new List<string>();
var risers = new List<ElementId>();
var bothEndsConnected = new List<ElementId>();
var inGroup = new List<ElementId>();
var refused = new List<string>();

var mmPerFoot = 304.8;
var maxEndMove = maxEndMoveMm / mmPerFoot;
var shortest = doc.Application.ShortCurveTolerance;
var anchor = (anchorEnd ?? "").Trim().ToLowerInvariant();

// ---- What was asked, before anything is touched -----------------------------
var asked = true;
var endNotNamed = false;
if (anchor.Length == 0)
{
    anchor = "low";
    endNotNamed = true;
}
else if (anchor != "start" && anchor != "end" && anchor != "low" && anchor != "high")
{
    refused.Add(string.Format("'{0}' is not an end to hold - it is start, end, low or high. "
        + "NOTHING WAS SLOPED", anchorEnd));
    asked = false;
}
// VERSION 3 (row 5b-2955): the fall as a drawing writes it - "1%", "1:100",
// "1 in 100" or "100" - in `slope`, beside the number `slopeRatio` has always
// taken. `ratio` is the X in 1 in X, whichever of the two gave it.
var ratio = slopeRatio;
var plain = System.Globalization.CultureInfo.InvariantCulture;
var slopeText = (slope ?? "").Trim();
if (slopeText.Length > 0)
{
    var number = System.Globalization.NumberStyles.Float;
    var percent = slopeText.EndsWith("%");
    var sides = percent ? new[] { slopeText.TrimEnd('%') }
        : slopeText.ToLowerInvariant().Replace(" in ", ":").Replace("/", ":").Split(':');
    double first = 1.0, last;
    var read = double.TryParse(sides[sides.Length - 1].Trim(), number, plain, out last) && last > 0;
    if (sides.Length == 2) read = double.TryParse(sides[0].Trim(), number, plain, out first) && first > 0 && read;
    if (!read || sides.Length > 2)
    {
        refused.Add(string.Format("'{0}' is not a fall - write 1%, 1:100, 1 in 100 or 100. NOTHING WAS SLOPED", slope));
        asked = false;
    }
    else
    {
        ratio = percent ? 100.0 / last : last / first;
        if (slopeRatio > 0 && Math.Abs(slopeRatio - ratio) > ratio * 1e-6)
        {
            refused.Add(string.Format(plain, "Two different falls were given: '{0}', which is 1 in {1:0.###}, and 1 in {2:0.###}. "
                + "Give one. NOTHING WAS SLOPED", slope, ratio, slopeRatio));
            asked = false;
        }
    }
}
else if (!(slopeRatio > 0) || double.IsInfinity(slopeRatio))
{
    refused.Add(string.Format("A fall of 1 in {0} cannot be set - the ratio is a number above 0, "
        + "100 for 1 in 100. NOTHING WAS SLOPED", slopeRatio));
    asked = false;
}
// Below 1 is steeper than 45 degrees, and nobody asks a drain for that: 0.01
// was typed for 1 %.
if (asked && ratio < 1.0 - 1e-9)
{
    refused.Add(string.Format(plain, "'{0}': that reads as 1 in {1:0.####}; for {2:0.###} % type {3:0.###}. NOTHING WAS SLOPED",
        slopeText.Length > 0 ? slopeText : slopeRatio.ToString(plain), ratio, ratio * 100.0, 1.0 / ratio));
    asked = false;
}
if (double.IsNaN(maxEndMoveMm))
{
    refused.Add("The limit on how far an end may move is not a number, so it would stop nothing. "
        + "NOTHING WAS SLOPED");
    asked = false;
}

// A run's connectors live in a different place depending on what it is.
Func<Element, ConnectorManager> managerOf = e =>
{
    var curve = e as MEPCurve;
    if (curve != null) return curve.ConnectorManager;
    var instance = e as FamilyInstance;
    if (instance != null && instance.MEPModel != null) return instance.MEPModel.ConnectorManager;
    return null;
};

// Is THIS end joined to something? Asked at the end's own position, because a
// run's two connectors are told apart by where they are, not by their order.
Func<Element, XYZ, bool> endIsConnected = (e, point) =>
{
    var manager = managerOf(e);
    if (manager == null) return false;
    try
    {
        foreach (Connector connector in manager.Connectors)
        {
            if (connector.ConnectorType != ConnectorType.End) continue;
            if (connector.Origin.DistanceTo(point) > shortest * 10.0) continue;
            if (connector.IsConnected) return true;
        }
    }
    catch { }
    return false;
};

// VERSION 4 (row 5b-3132): the run whose SIDE this point stands on - an arm's end on
// its main - or null. The end of another run, a riser under the arm, is not one.
var levelMm = 0.1;
Func<Element, XYZ, ElementId> standsOn = (e, point) =>
{
    var reach = new XYZ(5.0 / mmPerFoot, 5.0 / mmPerFoot, 5.0 / mmPerFoot);
    var beside = new FilteredElementCollector(doc)
        .WherePasses(new BoundingBoxIntersectsFilter(new Outline(point - reach, point + reach))).OfType<MEPCurve>().ToList();
    foreach (var other in beside)
    {
        if (other.Id == e.Id) continue;
        var place = other.Location as LocationCurve;
        if (place == null || place.Curve == null) continue;
        var half = 0.0;
        foreach (Connector c in other.ConnectorManager.Connectors)
            if (c.ConnectorType == ConnectorType.End)
                half = Math.Max(half, c.Shape == ConnectorProfileType.Round ? c.Radius : Math.Max(c.Width, c.Height) / 2.0);
        var foot = place.Curve.Project(point);
        if (foot == null || foot.XYZPoint.DistanceTo(point) > half + 1.0 / mmPerFoot) continue;
        if (foot.XYZPoint.DistanceTo(place.Curve.GetEndPoint(0)) > reach.X
            && foot.XYZPoint.DistanceTo(place.Curve.GetEndPoint(1)) > reach.X) return other.Id;
    }
    return null;
};
Func<XYZ, string> at = p => string.Format(plain, "({0:0}, {1:0}, {2:0.#}) mm", p.X * mmPerFoot, p.Y * mmPerFoot, p.Z * mmPerFoot);

foreach (var element in elements)
{
    if (!asked) break;
    if (element == null) continue;

    if (element.GroupId != null && element.GroupId != ElementId.InvalidElementId)
    {
        inGroup.Add(element.Id);
        continue;
    }

    var location = element.Location as LocationCurve;
    if (location == null || location.Curve == null)
    {
        // A fitting has no curve to slope. Not a failure - it is the wrong kind
        // of element for this question, and saying so is the answer.
        refused.Add(string.Format("{0}: not a linear run - nothing to slope", element.Id));
        continue;
    }

    var a = location.Curve.GetEndPoint(0);
    var b = location.Curve.GetEndPoint(1);

    var run = Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y));
    var rise = Math.Abs(b.Z - a.Z);

    if (run <= shortest)
    {
        risers.Add(element.Id);
        continue;
    }

    if (rise >= run)
    {
        // Steeper than 45 degrees. A stack, a drop, or a swept bend leg.
        risers.Add(element.Id);
        continue;
    }

    XYZ fixedEnd, movingEnd;
    var heldWhy = "";
    if (rise * mmPerFoot < levelMm && (anchor == "low" || anchor == "high"))
    {
        // VERSION 4 (row 5b-3132): a level run has no lower end. Version 3 held its
        // first one and said nothing, so an arm drawn level was sloped back to the drain.
        var aJoined = endIsConnected(element, a);
        var bJoined = endIsConnected(element, b);
        var holdA = aJoined;
        // An arm joined to its riser and only STANDING on its drain: the drain is the low
        // side, and holding the riser made the arm fall away from it. Asked to fall AWAY
        // from the held end it may be a vent, so which end is held is asked.
        var drainOn = aJoined == bJoined ? null : standsOn(element, aJoined ? b : a);
        if (drainOn != null && fallAwayFromAnchor)
        {
            refused.Add(string.Format("{0}: it is level, so neither end is {1}, and its {2} is joined while its {3} stands on run {4}. "
                + "Say anchorEnd=start to hold {5} or anchorEnd=end to hold {6}; it falls away from the one held. It was not sloped",
                element.Id, anchor == "low" ? "the lower" : "the higher", aJoined ? "start" : "end", aJoined ? "end" : "start",
                drainOn, at(a), at(b)));
            continue;
        }
        if (drainOn != null)
        {
            holdA = bJoined;
            heldWhy = "it stands on run " + drainOn + ", which is the low side; the end that is joined is the one that moved";
        }
        else if (aJoined != bJoined) heldWhy = "it is the end that is joined";
        else if (!aJoined)
        {
            var aOn = standsOn(element, a);
            var bOn = standsOn(element, b);
            if ((aOn == null) == (bOn == null))
            {
                refused.Add(string.Format("{0}: it is level, so neither end is {1}, and {2}. Say anchorEnd=start to hold {3} "
                    + "or anchorEnd=end to hold {4}. It was not sloped", element.Id, anchor == "low" ? "the lower" : "the higher",
                    aOn == null ? "neither is joined or stands on another run" : "both stand on another run", at(a), at(b)));
                continue;
            }
            holdA = aOn != null;
            heldWhy = "it stands on run " + (aOn ?? bOn);
        }
        fixedEnd = holdA ? a : b;
        movingEnd = holdA ? b : a;
    }
    else if (anchor == "start") { fixedEnd = a; movingEnd = b; }
    else if (anchor == "end") { fixedEnd = b; movingEnd = a; }
    else if (anchor == "high") { if (a.Z >= b.Z) { fixedEnd = a; movingEnd = b; } else { fixedEnd = b; movingEnd = a; } }
    else { if (a.Z <= b.Z) { fixedEnd = a; movingEnd = b; } else { fixedEnd = b; movingEnd = a; } }

    var movingConnected = endIsConnected(element, movingEnd);
    var fixedConnected = endIsConnected(element, fixedEnd);

    if (movingConnected && fixedConnected)
    {
        bothEndsConnected.Add(element.Id);
        continue;
    }

    // The fall this run's own horizontal length asks for.
    var drop = run / ratio;
    var targetZ = fallAwayFromAnchor ? fixedEnd.Z - drop : fixedEnd.Z + drop;
    var moved = Math.Abs(targetZ - movingEnd.Z);

    if (moved > maxEndMove)
    {
        refused.Add(string.Format(
            "{0}: would move an end {1:0} mm, past the {2:0} mm limit asked for - check the ratio",
            element.Id, moved * mmPerFoot, maxEndMoveMm));
        continue;
    }

    var target = new XYZ(movingEnd.X, movingEnd.Y, targetZ);

    // Put back whole when the write is refused or does not land (version 2).
    var step = new SubTransaction(doc);
    try
    {
        step.Start();
        // Drawn the way it was (version 4): held at its end, version 3 wrote it end to
        // start, so "end" meant the other end the next time.
        location.Curve = fixedEnd == a ? Line.CreateBound(a, target) : Line.CreateBound(target, b);

        // READ IT BACK. This is the whole fragment.
        var after = (element.Location as LocationCurve);
        if (after == null || after.Curve == null)
        {
            step.RollBack();
            refused.Add(string.Format("{0}: lost its curve after the write, so it was put back as it was",
                element.Id));
            continue;
        }

        var off = Math.Min(after.Curve.GetEndPoint(0).DistanceTo(target),
                           after.Curve.GetEndPoint(1).DistanceTo(target));
        if (off * mmPerFoot > 1.0)
        {
            step.RollBack();
            refused.Add(string.Format(
                "{0}: the write was accepted and the run did NOT move - still {1:0} mm from where it "
                + "was sent, so it was put back as it was. A constraint, a group or a pinned neighbour "
                + "is holding it",
                element.Id, off * mmPerFoot));
            continue;
        }

        step.Commit();
        sloped++;

        // Revit's own report of the result, rendered its way. Read, never
        // written - see the header.
        // The run is done by now, so a slope that will not read is said here and
        // never puts the run in `refused` as well.
        var reads = "unreadable";
        try
        {
            var slopeParameter = element.get_Parameter(BuiltInParameter.RBS_PIPE_SLOPE);
            reads = slopeParameter == null ? "no slope parameter" : (slopeParameter.AsValueString() ?? "unreadable");
        }
        catch (Exception) { }

        findings.Add(string.Format(
            "{0}  - run {1:0} mm, end moved {2:0} mm, Revit now reads {3}. Its {4} stayed, at {5}{6}; it falls from {7} to {8}{9}",
            element.Id, run * mmPerFoot, moved * mmPerFoot, reads,
            fixedEnd == a ? "start" : "end", at(fixedEnd),
            heldWhy.Length == 0 ? "" : ", because the run was level and " + heldWhy,
            at(fallAwayFromAnchor ? fixedEnd : target), at(fallAwayFromAnchor ? target : fixedEnd),
            movingConnected ? "  [SOMETHING WAS CONNECTED to the end that moved - check that joint]" : ""));
    }
    catch (Exception ex)
    {
        if (step.HasStarted() && !step.HasEnded())
        {
            try { step.RollBack(); } catch (Exception) { }
        }
        refused.Add(string.Format("{0}: {1}", element.Id, ex.Message));
    }
}

if (slopeText.Length > 0 && sloped > 0)
    findings.Insert(0, string.Format(plain, "'{0}' is a fall of 1 in {1:0.###}, which is {2:0.###} %", slopeText, ratio, 100.0 / ratio));
if (endNotNamed && sloped > 0)
    findings.Insert(0, "No end to hold was named, so the lower end of each run was held - of a level run, the end named in its line");
