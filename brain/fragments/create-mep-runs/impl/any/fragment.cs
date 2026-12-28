// NOT STANDALONE. Assumes `doc`, `systemType`, `ductType`, `level`, `runs`,
// `maxLengthMm`, `runKind` and `joinEnds` are in scope; leaves `elements`,
// `runsDrawn`, `segments`, `sized`, `lengthMm`, `joined`, `joints`,
// `endsOpen`, `systemsRemoved`, `flexEnds`, `flexLengths`, `transitions`,
// `refusal` and `summary` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16) and does not open one.
//
// VERSION 11 (2026-12-28, row 5b-3099) - the transition a flex end needs may be of a
// family just loaded and never placed yet: it is switched on before Revit is asked.
//
// VERSION 10 (2026-12-28, row 5b-2820) - A RUN THAT CANNOT BE DRAWN IS REFUSED IN
// WORDS. A flex past `maxLengthMm`, a size not listed, a run that will not read: each
// was thrown, so Revit 2024 answered ROLLED BACK, as if something had gone wrong half
// way. Nothing was ever drawn, so it is said in `refusal`. A fault met WHILE drawing is
// still thrown: that one must take the whole job back.
//
// DUCT OR PIPE (version 2, 2026-11-01). CREATE_PIPE, which drew straight pipe
// between consecutive points, is DEPRECATED and merged into this card, the way
// CREATE_FLEX_PIPE took flex duct: the TYPE decides what is drawn. `ductType`
// keeps its name so every call written for version 1 runs unchanged, and is
// now any MEPCurveType - a DuctType draws Duct.Create, a PipeType draws
// Pipe.Create. `systemType` is an MEPSystemType that must go with it - a duct
// system with a duct type, a piping system with a pipe type - checked by name
// before Revit is asked. A pipe run's size is a diameter, d50, set through the
// pipe's own diameter parameter and read back as a duct's is: Revit snaps a
// pipe size to its segment's sizes and reports success (77 asked, 80 made),
// so a snap fails the whole job, named - and since version 8 a size its segment
// does not list is refused before it is drawn. Any other type is refused by name.
//
// CABLE TRAY, CONDUIT, FLEX DUCT AND FLEX PIPE (version 3, 2026-11-01).
// CREATE_ELECTRICAL_RUN, which drew cable tray or conduit between consecutive
// points, and CREATE_FLEX_PIPE, which made ONE flexible duct or pipe along the
// points given, are DEPRECATED and merged into this card. The type still
// decides:
//
//   a DuctType           Duct.Create per pair      duct system required
//   a PipeType           Pipe.Create per pair      piping system required
//   a CableTrayType      CableTray.Create per pair NO system type - leave it out
//   a ConduitType        Conduit.Create per pair   NO system type - leave it out
//   a FlexDuctType       FlexDuct.Create, ONE curve through every point of the run
//   a flex pipe type     FlexPipe.Create, ONE curve through every point of the run
//                        - Revit's own FlexPipe.IsFlexPipeTypeId decides it
//
// Tray and conduit carry no system in Revit, so `systemType` is optional
// (version 3) and a system NAMED with one is refused rather than ignored: it
// says the caller meant something other than containment. CREATE_ELECTRICAL_RUN
// asked "tray" or "conduit" in a word as well as the type, so the two could
// disagree; `runKind` carries that - left out the type alone decides, given it
// must agree with the type or nothing is drawn.
//
// A FLEX RUN HAS A REQUIRED MAXIMUM LENGTH, CREATE_FLEX_PIPE'S RULE. A flex drop
// is listed for a maximum length and is exceeded by accident - two points
// further apart than they looked - so `maxLengthMm` must be greater than zero
// for a flex type, and a run longer than it is REFUSED BEFORE ANYTHING IS MADE.
// Given for a rigid type, the same limit holds for each run there too.
//
// MILLIMETRES TO FEET BY ARITHMETIC (D-20). `runs` arrives as the caller typed
// it, so this is the one place its numbers are converted.
//
// EVERY RUN IN ONE CALL. CREATE_DUCT draws one polyline per call, and five
// small rooms took twenty-five of them plus two sizing calls on 2026-09-23.
// Here every run arrives together, each with its own size:
//
//     850x195: 3075,-2100,3122.5; 3075,-1100,3122.5 | 300x300: 3075,-1100,3122.5; 3075,8100,3122.5
//
// Runs are separated by | . A run is an optional size - WxH for rectangular,
// d250 for round, in millimetres - then a colon, then its points in
// millimetres, x,y,z each, separated by ; . Consecutive points make one duct
// segment each, exactly as CREATE_DUCT does. No size means the duct type's own.
//
// IT GUESSES NO ROUTE. Every point is given, in order, and used as given. The
// thinking about where ducts go happens before this call, not in it.
//
// IT DOES NOT CONNECT ANYTHING - unless `joinEnds` is true (version 4,
// below), and then ONLY a run's first and last point, to an open connector of
// something already in the model. Segments that share a point are NOT joined
// here. FIT_MEP_JOINTS puts the fittings in, and it can take these ducts
// straight from here: the new ducts are left as `elements` for exactly that.
// A flex run sharing an endpoint with a diffuser or a sprinkler is not joined
// to it either unless `joinEnds` is true - then CONNECT_OPEN_ENDS is not
// needed; left out, CONNECT_OPEN_ENDS joins it, TRACE_CONNECTIVITY proves it.
//
// CREATE_PIPE's and CREATE_ELECTRICAL_RUN's rule that kept the segments that
// worked and COUNTED the refused ones is NOT carried - the conflict, and the
// safer rule kept. CREATE_ELECTRICAL_RUN and CREATE_FLEX_PIPE set no size and
// left the snap to SET_MEP_SIZE; here a size is optional per run and read back.
//
// JOIN THE ENDS (version 4, 2026-12-01). On Revit 2020 a fan coil unit family
// was tested in a project: each duct and pipe drawn from exactly a connector's
// point answered "NOTHING IS CONNECTED", and every connector test then needed
// a select step and CONNECT_OPEN_ENDS - four or five calls where one would do.
// With `joinEnds` true, each run's FIRST and LAST point that lands on an OPEN
// connector of an element this call did not make - equipment, a fitting, a
// terminal, another run's free end - is joined to it. OFF BY DEFAULT: left
// out, nothing is joined, exactly as version 3.
//
// CONNECT_OPEN_ENDS' TESTS, all of them, and two of them tighter, because
// here nothing is read before it is joined:
//
//   1  BOTH OPEN      a connector already joined is never joined again
//   2  SAME DOMAIN    duct to duct, pipe to pipe - never across
//   3  SAME SIZE      same shape, and width and height (or diameter) within
//                     1 mm. CONNECT_OPEN_ENDS lets the caller set this; here
//                     it is fixed. A size change is a fitting, not a joint
//                     - except a round FLEX DUCT end on a rectangular end,
//                     joined through a transition (version 7, below)
//   4  FACING         the two point INTO each other within 5 degrees - a run
//                     arriving from the side of a connector is not a joint
//
// AND THE GAP IS 2 MM, FIXED. It covers a point typed to the millimetre from
// a connector read to the tenth; it does not cover a modelling gap. Nothing is
// moved - ConnectTo joins two connectors where they already are - so a wider
// gap would buy a model that REPORTS connected and is not (CONNECT_OPEN_ENDS'
// own warning).
//
// EVERY JOINT IS READ BACK, and an end that is not joined is REPORTED, never
// thrown: the run itself was drawn as asked, so the drawing stands and
// `endsOpen` says which end stayed open and why. A free end with nothing
// under it is normal and is said as such.
//
// WHAT REVIT REMOVED BY ITSELF (version 5, 2026-12-18, row 5b-2282). On Revit 2024 a VAV
// unit was placed, then two ducts were drawn onto its two duct connectors with
// `joinEnds` true. The change came back "2 deleted" - ids 936207 and 936208,
// the two ids right after the unit's own - with no category and no name, and
// the add-in's line for a delete with Ask to Delete off. Nothing in this card
// deletes anything: the likely cause, NOT CONFIRMED in Revit, is that joining
// a connector merges the logical MEP system it was on into the run's system,
// and Revit deletes the system it no longer needs. So, before each joint, the
// system on BOTH connectors is noted (category, name, id), and after the
// joints - one regeneration later - each one no longer in the model is named
// in `systemsRemoved` and said in `summary` as Revit's own, a system and not
// a drawn element. Only what was read is said: a system still in the model is
// not listed, and the card does not claim to know Revit's whole delete count.
//
// FLEX ENDS AIMED (version 6, 2026-12-20). On Revit 2024 a flex duct drawn
// from points alone - FlexDuct.Create(doc, system, type, level, points) - came
// back with BOTH end connectors facing sideways, (1,0,0) and (-1,0,0), on a
// route that left a duct drop along -Y and met a diffuser neck facing +Y: the
// flex twisted into a zig-zag, and `joinEnds` refused both ends as 90 degrees
// off. A good hand-drawn flex in the same model faced (0,1,0) at the duct and
// (0,-1,0) at the neck - each end the OPPOSITE of what it meets. So each flex
// end is now given a tangent through the overload that takes them: the facing
// of the open connector its point lands on (within the same 2 mm), else the
// direction of the run's first or last segment. Each end's facing is READ
// BACK after a regeneration and said in `flexEnds` - lines up, or how many
// degrees off its aim - never assumed. Flex pipe takes the same path.
//
// A ROUND FLEX ON A RECTANGULAR END GETS ITS TRANSITION (version 7,
// 2026-12-20). On Ajmal PS's QPDC model a round d200 flex drawn from a
// 200x200 rectangular duct drop to a d200 grille neck was refused at the
// duct end by test 3 - "a size or shape change is a fitting, not a joint" -
// and left open. Revit's own Flex Duct tool, drawn by hand from the same
// duct end, puts a rectangular-to-round transition there by itself. So, for
// a FLEX DUCT only, a round flex end that passes tests 1, 2 and 4 on an open
// RECTANGULAR end is now joined THROUGH A TRANSITION:
// doc.Create.NewTransitionFitting, so REVIT chooses the transition family,
// as it does by hand - never a family named here. The rectangular type's
// own "Multi Shape Transition Rectangular to Round" routing rule
// (TransitionsRectangularToRound - not its Transitions rule, which is
// rectangular to rectangular) is READ and said with the answer, so where the
// family came from is shown, not assumed. MEASURED 2026-12-20 on a scratch
// copy (Revit 2024): Revit placed "M_Rectangular to Round Transition - Angle
// : 45 Degree"; the duct end did not move and the flex end moved 50 mm onto
// the transition's round end. It runs in a
// sub-transaction; unless the transition is then read back joined on BOTH
// sides it is rolled back and the end is left open with Revit's reason.
// Each transition is named in `transitions` - its id, family and type, the
// two sizes, and how far the duct end and the flex end moved to make room.
// A round size change, a rigid run and a flex pipe keep test 3 as it was.
// The flex ends' facing is now read back AFTER the joints, so it describes
// the flex as left.
//
// ALL OR NOTHING - ARTICLE 8. A run that cannot be read, a segment too short to
// exist, a duct Revit will not create, a flex run over its limit, or a size the
// type snaps to something else - any one of them THROWS, the whole job is
// rolled back, and the message names each problem. Half a layout that looks
// drawn is worse than none.

var mmPerFoot = 304.8;
var invariant = System.Globalization.CultureInfo.InvariantCulture;
var numberStyle = System.Globalization.NumberStyles.Float;

var elements = new List<Element>();
var runsDrawn = 0;
var segments = 0;
var sized = 0;
var lengthMm = 0.0;
var joined = 0;
var joints = new List<string>();
var endsOpen = new List<string>();
var systemsRemoved = new List<string>();
var transitions = new List<string>();
string summary = null;

var problems = new List<string>();

// WHAT IS DRAWN, decided by the type. Refused by name before a single run is
// read, so a wrong pair never reaches Revit. Flex is asked first: Revit's own
// test decides a flex pipe type, and a flex duct type is its own class.
var isFlexDuct = ductType is FlexDuctType;
var isFlexPipe = !isFlexDuct && ductType != null && FlexPipe.IsFlexPipeTypeId(doc, ductType.Id);
var isFlex = isFlexDuct || isFlexPipe;
var isTray = !isFlex && ductType is CableTrayType;
var isConduit = !isFlex && ductType is ConduitType;
var isPipe = !isFlex && ductType is PipeType;
var isDuct = !isFlex && ductType is DuctType;
var drawn = isFlexDuct ? "flex duct" : isFlexPipe ? "flex pipe" : isTray ? "cable tray"
    : isConduit ? "conduit" : isPipe ? "pipe" : "duct";
var typeName = ductType == null ? "(none)" : ductType.Name;
var systemName = systemType == null ? "(none)" : systemType.Name;

if (!isPipe && !isDuct && !isTray && !isConduit && !isFlex)
{
    problems.Add("'" + typeName + "' is not a duct, pipe, cable tray, conduit, flex duct or flex pipe type - "
        + "name one as the Project Browser lists it");
}
else if ((isDuct || isFlexDuct) && !(systemType is MechanicalSystemType))
{
    problems.Add("'" + typeName + "' is a " + drawn + " type and '" + systemName
        + "' is not a duct system - name a duct system type, Supply Air or Return Air say");
}
else if ((isPipe || isFlexPipe) && !(systemType is PipingSystemType))
{
    problems.Add("'" + typeName + "' is a " + drawn + " type and '" + systemName
        + "' is not a piping system - name a piping system type, Domestic Cold Water or Sanitary say");
}
else if ((isTray || isConduit) && systemType != null)
{
    // VERSION 3. Revit gives cable tray and conduit no system; one named here
    // says the caller meant duct or pipe, and is refused rather than ignored.
    problems.Add("'" + typeName + "' is a " + drawn + " type, and " + drawn + " carries no system in Revit - "
        + "leave systemType out, or name a duct or pipe type if '" + systemName + "' is what was meant");
}

// RUN KIND, CREATE_ELECTRICAL_RUN's "asked for, never guessed" (version 3).
// Left out it is "any" and the type decides; said, it must agree with the type.
var kindSaid = (runKind ?? "").Trim().ToLowerInvariant();
if (kindSaid.Length > 0 && kindSaid != "any")
{
    string kindMeant = null;
    if (kindSaid == "duct") kindMeant = "duct";
    else if (kindSaid == "pipe") kindMeant = "pipe";
    else if (kindSaid == "tray" || kindSaid == "cable tray" || kindSaid == "cabletray") kindMeant = "cable tray";
    else if (kindSaid == "conduit") kindMeant = "conduit";
    else if (kindSaid == "flex duct" || kindSaid == "flexible duct") kindMeant = "flex duct";
    else if (kindSaid == "flex pipe" || kindSaid == "flexible pipe") kindMeant = "flex pipe";

    if (kindMeant == null)
        problems.Add("runKind '" + runKind + "' is not a kind this draws - say duct, pipe, tray, conduit, "
            + "flex duct or flex pipe, or leave it out and the type decides. Guessing makes a drawing that "
            + "looks right and a schedule that is wrong");
    else if (kindMeant != drawn)
        problems.Add("runKind says " + kindMeant + " and '" + typeName + "' is a " + drawn
            + " type - the two must agree, so nothing was drawn");
}

// FLEX NEEDS ITS LIMIT (version 3, CREATE_FLEX_PIPE's rule).
if (isFlex && !(maxLengthMm > 0))
    problems.Add("a maximum length greater than zero is required for a " + drawn + " - it is listed for "
        + "one in most specifications, and it is asked for rather than assumed");

// Parse everything FIRST, so a typing mistake in the last run refuses the job
// before a single duct exists.
var runPoints = new List<List<XYZ>>();
var runWidth = new List<double>();
var runHeight = new List<double>();
var runDiameter = new List<double>();
var runLabel = new List<string>();

var takesDiameter = isDuct || isPipe || isConduit || isFlex;
var takesWidth = isDuct || isTray || isFlexDuct;

var runTexts = (runs ?? "").Split('|');

for (var r = 0; r < runTexts.Length; r++)
{
    var text = runTexts[r].Trim();
    if (text.Length == 0) continue;

    var label = "run " + (runLabel.Count + 1);
    double width = 0, height = 0, diameter = 0;
    var body = text;

    var colon = text.IndexOf(':');
    if (colon >= 0)
    {
        var size = text.Substring(0, colon).Trim().ToLowerInvariant();
        body = text.Substring(colon + 1);

        if (size.StartsWith("d") && !takesDiameter)
        {
            problems.Add(label + ": the size '" + size + "' is a diameter, and a " + drawn + " is width x height - write 300x100");
        }
        else if (size.StartsWith("d"))
        {
            if (!double.TryParse(size.Substring(1).Trim(), numberStyle, invariant, out diameter) || diameter <= 0)
                problems.Add(label + ": the size '" + size + "' is not a diameter in millimetres - write d250");
        }
        else if (size.Contains("x") && !takesWidth)
        {
            problems.Add(label + ": the size '" + size + "' is width x height, and a " + drawn + " is round - write d50");
        }
        else if (size.Contains("x"))
        {
            var sides = size.Split('x');
            if (sides.Length != 2
                || !double.TryParse(sides[0].Trim(), numberStyle, invariant, out width)
                || !double.TryParse(sides[1].Trim(), numberStyle, invariant, out height)
                || width <= 0 || height <= 0)
                problems.Add(label + ": the size '" + size + "' is not width x height in millimetres - write 300x300");
        }
        else
        {
            problems.Add(label + ": the size '" + size + "' is neither WxH nor d250");
        }
    }

    var points = new List<XYZ>();
    foreach (var raw in body.Split(';'))
    {
        var point = raw.Trim();
        if (point.Length == 0) continue;

        var parts = point.Split(',');
        double x, y, z;
        if (parts.Length != 3
            || !double.TryParse(parts[0].Trim(), numberStyle, invariant, out x)
            || !double.TryParse(parts[1].Trim(), numberStyle, invariant, out y)
            || !double.TryParse(parts[2].Trim(), numberStyle, invariant, out z))
        {
            problems.Add(label + ": '" + point + "' is not a point - write x,y,z in millimetres");
            continue;
        }

        points.Add(new XYZ(x / mmPerFoot, y / mmPerFoot, z / mmPerFoot));
    }

    if (points.Count < 2) problems.Add(label + ": a run needs at least two points");

    // THE LIMIT, MEASURED ALONG THE ROUTE AS GIVEN, BEFORE ANYTHING IS MADE
    // (version 3). Required for flex above; held for any run when given.
    if (maxLengthMm > 0 && points.Count >= 2)
    {
        var routeFt = 0.0;
        for (var i = 1; i < points.Count; i++) routeFt += points[i].DistanceTo(points[i - 1]);
        var routeMm = routeFt * mmPerFoot;
        if (routeMm > maxLengthMm)
            problems.Add(label + ": the route measures " + Math.Round(routeMm).ToString(invariant)
                + " mm, over the " + Math.Round(maxLengthMm).ToString(invariant)
                + " mm limit given - shorten the route or raise the limit deliberately");
    }

    runPoints.Add(points);
    runWidth.Add(width / mmPerFoot);
    runHeight.Add(height / mmPerFoot);
    runDiameter.Add(diameter / mmPerFoot);
    runLabel.Add(label);
}

if (runLabel.Count == 0) problems.Add("no runs were given - write them as size: x,y,z; x,y,z | size: ...");

// VERSION 8 (2026-12-28, row 5b-2449) - A SIZE IS LOOKED UP BEFORE IT IS DRAWN.
// Revit 2024 keeps 40 mm on a conduit whose standard has 35 and 41 but no 40, so
// the read-back after the write agreed and the run was counted as sized. As
// SET_MEP_SIZE does: a conduit's size is looked up in its standard, a pipe's in
// the segments its type's routing rules name. In none of them - refused, with the
// nearest named, before anything is drawn. In one - the LISTED size is drawn, never
// the number typed (9.5 is the 9.525 it lists), and the summary says so. A pipe
// Revit then leaves on a segment without the size fails the job, named. A list
// that cannot be read is not "not listed": the run is drawn, and the summary says
// it was not checked.
//
// A CABLE TRAY IS NOT REFUSED: Cable Tray Settings > Size is one list for every
// tray, to pick from, and Revit keeps a size it lacks. That is said at the end.
// ---- RUN ALONE: begin
Func<double, string> sizeText = feet => Math.Round(feet * 304.8, 3)
    .ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
// The size the list holds for the one asked - the nearest within 0.05 mm - or zero.
Func<List<double>, double, double> listedSize = (sizes, asked) =>
    sizes.Where(size => Math.Abs(size - asked) * 304.8 < 0.05)
        .OrderBy(size => Math.Abs(size - asked)).FirstOrDefault();
// "'EMT' has no 40 mm size - its nearest are 35 and 41 mm". Smallest first.
Func<string, List<double>, double, string> hasNoSize = (name, sizes, asked) =>
{
    var near = new List<string>();
    if (sizes.Any(size => size < asked)) near.Add(sizeText(sizes.Last(size => size < asked)));
    if (sizes.Any(size => size > asked)) near.Add(sizeText(sizes.First(size => size > asked)));
    return "'" + name + "' has no " + sizeText(asked) + " mm size - its nearest "
        + (near.Count == 1 ? "is " : "are ") + string.Join(" and ", near) + " mm";
};
// One sentence on the trays drawn at a size the project does not list, or none.
// `sizes` null - the list was not read.
Func<List<double>, double, string, List<string>, string> traySays = (sizes, asked, name, trays) =>
{
    if (trays.Count == 0 || (sizes != null && listedSize(sizes, asked) > 0)) return "";
    var who = string.Join(", ", trays.Take(10)) + (trays.Count > 10 ? " and " + (trays.Count - 10) + " more" : "");
    return sizes == null
        ? "Whether " + sizeText(asked) + " mm is one of the project's cable tray sizes could not be read, so the " + name
            + " of " + trays.Count + " cable tray piece(s) was not checked against them: " + who
        : trays.Count + " cable tray piece(s) have a " + name + " of " + sizeText(asked) + " mm, which Revit keeps, but "
            + hasNoSize("Cable Tray Settings > Size", sizes, asked) + ": " + who;
};
// VERSION 9: what is said of one flex - Revit's Length (NaN, not read), the length along
// its points and the limit, all in mm - and of the limit, from every one of those lines.
Func<double, double, double, string> flexLengthSaid = (own, along, limit) => (double.IsNaN(own)
        ? "Revit's Length was NOT READ, " : "Revit's Length " + Math.Round(own) + " mm, ")
    + Math.Round(along) + " mm along its points"
    + (Math.Abs(own - along) > 0.1 * along ? " - THE FLEX IS FOLDED or does not follow its points, look at it" : "")
    + (limit > 0 && own > limit + 1.0 ? " - OVER the " + Math.Round(limit) + " mm limit" : "");
Func<List<string>, double, string> flexLimitSaid = (lines, limit) =>
{
    var over = lines.Count(line => line.Contains(" - OVER the "));
    var unread = lines.Count(line => line.Contains("NOT READ"));
    return (over > 0 ? over + " run(s) are OVER the " : unread > 0 ? unread + " run(s) could not be checked against the "
        : "every run is within the ") + Math.Round(limit) + " mm limit by Revit's own Length";
};
// ---- RUN ALONE: end

// What the summary says about the sizes, one sentence each.
var sizeNotes = new List<string>();
// The lists a diameter is looked up in: a name and its sizes, smallest first.
var sizeLists = new List<KeyValuePair<string, List<double>>>();
Func<PipeSegment, List<double>> segmentSizes = segment =>
{
    try
    {
        var sizes = new List<double>();
        foreach (MEPSize size in segment.GetSizes()) sizes.Add(size.NominalDiameter);
        sizes.Sort();
        return sizes.Count == 0 ? null : sizes;
    }
    catch (Exception) { return null; }
};
if ((isConduit || isPipe) && runDiameter.Any(d => d > 0))
{
    var notRead = false;
    var listKind = isConduit ? "conduit standard" : "pipe segment";
    try
    {
        if (isConduit)
        {
            var holds = ductType.get_Parameter(BuiltInParameter.CONDUIT_STANDARD_TYPE_PARAM);
            var standard = holds == null ? "" : (holds.AsValueString() ?? "");
            foreach (var pair in ConduitSizeSettings.GetConduitSizeSettings(doc))
            {
                if (standard.Length == 0 || pair.Value == null
                    || !string.Equals(pair.Key ?? "", standard, StringComparison.OrdinalIgnoreCase)) continue;
                var sizes = new List<double>();
                foreach (ConduitSize size in pair.Value) sizes.Add(size.NominalDiameter);
                sizes.Sort();
                if (sizes.Count > 0) sizeLists.Add(new KeyValuePair<string, List<double>>(standard, sizes));
                break;
            }
        }
        else
        {
            var manager = ((PipeType)ductType).RoutingPreferenceManager;
            var rules = manager == null ? 0 : manager.GetNumberOfRules(RoutingPreferenceRuleGroupType.Segments);
            for (var i = 0; i < rules; i++)
            {
                var rule = manager.GetRule(RoutingPreferenceRuleGroupType.Segments, i);
                var segment = rule == null ? null : doc.GetElement(rule.MEPPartId) as PipeSegment;
                if (segment == null || sizeLists.Any(have => have.Key == segment.Name)) continue;
                var sizes = segmentSizes(segment);
                if (sizes == null) notRead = true;
                else sizeLists.Add(new KeyValuePair<string, List<double>>(segment.Name, sizes));
            }
        }
    }
    catch (Exception) { notRead = true; }

    for (var r = 0; r < runDiameter.Count; r++)
    {
        var asked = runDiameter[r];
        if (!(asked > 0)) continue;
        var holder = sizeLists.FirstOrDefault(list => listedSize(list.Value, asked) > 0);
        if (holder.Value != null)
        {
            var own = listedSize(holder.Value, asked);
            if (sizeText(own) != sizeText(asked))
            {
                var said = sizeText(asked) + " mm is the " + sizeText(own) + " mm of '" + holder.Key + "', so that is the size drawn";
                if (!sizeNotes.Contains(said)) sizeNotes.Add(said);
            }
            runDiameter[r] = own;
        }
        else if (sizeLists.Count == 0 || notRead)
        {
            sizeNotes.Add(runLabel[r] + " was drawn without its " + sizeText(asked) + " mm being checked, because the "
                + listKind + "'s size list could not be read");
        }
        else
        {
            problems.Add(runLabel[r] + ": the " + listKind + " " + hasNoSize(sizeLists[0].Key, sizeLists[0].Value, asked)
                + (sizeLists.Count == 1 ? "" : ". Nor has " + string.Join(", nor ",
                    sizeLists.Skip(1).Select(list => "'" + list.Key + "'")) + ", the other segments of '" + typeName + "'")
                + ". Ask for a size it lists, or add this one to it first");
        }
    }
}

// VERSION 10 (row 5b-2820): said, not thrown. Nothing has been drawn yet, so with no
// run left there is nothing below to do and nothing for Revit to roll back.
var refusal = "";
if (problems.Count > 0)
{
    refusal = string.Format("{0} problem(s) reading the runs, so nothing was drawn: {1}",
        problems.Count, string.Join(" | ", problems));
    runPoints.Clear();
    problems.Clear();
}

// Which parameter takes each part of a size, for what is drawn.
var widthParam = isTray ? BuiltInParameter.RBS_CABLETRAY_WIDTH_PARAM : BuiltInParameter.RBS_CURVE_WIDTH_PARAM;
var heightParam = isTray ? BuiltInParameter.RBS_CABLETRAY_HEIGHT_PARAM : BuiltInParameter.RBS_CURVE_HEIGHT_PARAM;
var diameterParam = (isPipe || isFlexPipe) ? BuiltInParameter.RBS_PIPE_DIAMETER_PARAM
    : isConduit ? BuiltInParameter.RBS_CONDUIT_DIAMETER_PARAM
    : BuiltInParameter.RBS_CURVE_DIAMETER_PARAM;

// Draw, and ask for each run's size as its segments are made.
var shortest = doc.Application.ShortCurveTolerance;
var pending = new List<Element>();
var pendingParam = new List<BuiltInParameter>();
var pendingAsked = new List<double>();
var pendingLabel = new List<string>();

// VERSION 6: which way each flex end points, and where that came from.
var flexEnds = new List<string>();
var flexLengths = new List<string>();
var flexAimed = new List<object[]>();

// VERSION 6: the open end connector of something already in the model that a
// flex run's end point lands on - within the same 2 mm `joinEnds` uses, in
// the flex's own domain. Its facing is what the flex end must meet.
Func<XYZ, Connector> openEndAt = at =>
{
    var reachFt = 2.0 / mmPerFoot;
    var wantDomain = isFlexDuct ? Domain.DomainHvac : Domain.DomainPiping;
    var box = new XYZ(reachFt, reachFt, reachFt);
    Connector found = null;
    var foundGap = double.MaxValue;
    IList<Element> around;
    try
    {
        around = new FilteredElementCollector(doc)
            .WhereElementIsNotElementType()
            .WherePasses(new BoundingBoxIntersectsFilter(new Outline(at - box, at + box)))
            .ToElements();
    }
    catch { return null; }
    foreach (var other in around)
    {
        ConnectorManager manager = null;
        var asCurve = other as MEPCurve;
        if (asCurve != null) manager = asCurve.ConnectorManager;
        var asInstance = other as FamilyInstance;
        if (manager == null && asInstance != null && asInstance.MEPModel != null)
            manager = asInstance.MEPModel.ConnectorManager;
        if (manager == null) continue;
        try
        {
            foreach (Connector c in manager.Connectors)
            {
                if (c.ConnectorType != ConnectorType.End || c.Domain != wantDomain || c.IsConnected) continue;
                var gap = c.Origin.DistanceTo(at);
                if (gap <= reachFt && gap < foundGap) { foundGap = gap; found = c; }
            }
        }
        catch { }
    }
    return found;
};

// VERSION 9: does this point lie on that element - at one of its connectors, joined or
// not, or on its line - within the same 2 mm? Not told is no.
Func<Element, XYZ, bool> liesOn = (owner, at) =>
{
    var reachFt = 2.0 / mmPerFoot;
    try
    {
        var asCurve = owner as MEPCurve;
        var asInstance = owner as FamilyInstance;
        var manager = asCurve != null ? asCurve.ConnectorManager
            : asInstance != null && asInstance.MEPModel != null ? asInstance.MEPModel.ConnectorManager : null;
        if (manager != null)
            foreach (Connector c in manager.Connectors)
                if (c.ConnectorType == ConnectorType.End && c.Origin.DistanceTo(at) <= reachFt) return true;
        var line = owner.Location as LocationCurve;
        return line != null && line.Curve != null && line.Curve.Distance(at) <= reachFt;
    }
    catch { return false; }
};

Func<XYZ, string> facingText = v => "("
    + v.X.ToString("0.###", invariant) + "," + v.Y.ToString("0.###", invariant) + ","
    + v.Z.ToString("0.###", invariant) + ")";

// Version 4: each run's first and last piece, for `joinEnds`.
var runFirstPiece = new List<MEPCurve>();
var runLastPiece = new List<MEPCurve>();
var runEndLabel = new List<string>();

for (var r = 0; r < runPoints.Count; r++)
{
    var points = runPoints[r];
    var label = runLabel[r];

    // The pieces this run is made of: every consecutive pair for a rigid run,
    // and ONE piece through every point for a flex run (CREATE_FLEX_PIPE).
    var made = new List<KeyValuePair<string, MEPCurve>>();
    var tooShort = false;

    for (var i = 0; i + 1 < points.Count; i++)
    {
        if (points[i].DistanceTo(points[i + 1]) <= shortest)
        {
            problems.Add(label + ", segment " + (i + 1) + ": its two points are too close for a " + drawn + " to exist");
            tooShort = true;
        }
    }
    if (tooShort) continue;

    if (isFlex)
    {
        // VERSION 6 - THE ENDS ARE AIMED, NOT LEFT TO REVIT. Drawn from points
        // alone, Revit left both end connectors facing sideways (+X and -X)
        // whatever the route, so the flex twisted into a zig-zag and no end
        // faced what it landed on. Each end is now given a tangent: the
        // facing of the open connector it lands on when there is one - out of
        // a duct end into the flex at the start, into a diffuser neck at the
        // end - else the direction of the run's first or last segment.
        var startAim = (points[1] - points[0]).Normalize();
        var endAim = (points[points.Count - 1] - points[points.Count - 2]).Normalize();
        var startFrom = "its first segment";
        var endFrom = "its last segment";

        // VERSION 9 (row 5b-2816): never at an element the run's OTHER end lies on too.
        // The same run asked for twice lay on the first flex at both ends, was aimed back
        // out of it at each, and folded on itself.
        var startMeets = openEndAt(points[0]);
        var endMeets = openEndAt(points[points.Count - 1]);
        if (startMeets != null && liesOn(startMeets.Owner, points[points.Count - 1]))
            startFrom += " - not from " + startMeets.Owner.Id + ", which its other end lies on too";
        else if (startMeets != null)
        {
            startAim = startMeets.CoordinateSystem.BasisZ.Normalize();
            startFrom = "the open end of " + startMeets.Owner.Id + " it starts on";
        }
        if (endMeets != null && liesOn(endMeets.Owner, points[0]))
            endFrom += " - not from " + endMeets.Owner.Id + ", which its other end lies on too";
        else if (endMeets != null)
        {
            endAim = endMeets.CoordinateSystem.BasisZ.Normalize().Negate();
            endFrom = "the open end of " + endMeets.Owner.Id + " it lands on";
        }

        MEPCurve flex = null;
        string flexRefusal = null;
        try
        {
            flex = isFlexDuct
                ? (MEPCurve)FlexDuct.Create(doc, systemType.Id, ductType.Id, level.Id, startAim, endAim, points)
                : FlexPipe.Create(doc, systemType.Id, ductType.Id, level.Id, startAim, endAim, points);
        }
        catch (Exception failure)
        {
            flexRefusal = label + ": Revit would not create the " + drawn + " - " + failure.Message;
        }
        if (flexRefusal != null) problems.Add(flexRefusal);
        else if (flex == null) problems.Add(label + ": Revit returned no " + drawn + " and raised no error");
        else
        {
            made.Add(new KeyValuePair<string, MEPCurve>(label, flex));
            flexAimed.Add(new object[] { label, flex, points[0], points[points.Count - 1],
                startAim, endAim, startFrom, endFrom,
                Enumerable.Range(1, points.Count - 1).Sum(i => points[i].DistanceTo(points[i - 1])) * mmPerFoot });
        }
    }
    else
    {
        for (var i = 0; i + 1 < points.Count; i++)
        {
            var start = points[i];
            var end = points[i + 1];

            MEPCurve duct = null;
            try
            {
                if (isTray) duct = CableTray.Create(doc, ductType.Id, start, end, level.Id);
                else if (isConduit) duct = Conduit.Create(doc, ductType.Id, start, end, level.Id);
                else if (isPipe) duct = Pipe.Create(doc, systemType.Id, ductType.Id, level.Id, start, end);
                else duct = Duct.Create(doc, systemType.Id, ductType.Id, level.Id, start, end);
            }
            catch (Exception failure)
            {
                problems.Add(label + ", segment " + (i + 1) + ": Revit would not create it - " + failure.Message);
                continue;
            }

            if (duct == null)
            {
                problems.Add(label + ", segment " + (i + 1) + ": Revit returned no " + drawn);
                continue;
            }

            made.Add(new KeyValuePair<string, MEPCurve>(label + ", segment " + (i + 1), duct));
        }
    }

    foreach (var piece in made)
    {
        var duct = piece.Value;
        elements.Add(duct);
        segments++;

        var wanted = new List<KeyValuePair<BuiltInParameter, double>>();
        if (runWidth[r] > 0) wanted.Add(new KeyValuePair<BuiltInParameter, double>(widthParam, runWidth[r]));
        if (runHeight[r] > 0) wanted.Add(new KeyValuePair<BuiltInParameter, double>(heightParam, runHeight[r]));
        if (runDiameter[r] > 0) wanted.Add(new KeyValuePair<BuiltInParameter, double>(diameterParam, runDiameter[r]));

        foreach (var request in wanted)
        {
            var parameter = duct.get_Parameter(request.Key);
            if (parameter == null || parameter.IsReadOnly || !parameter.Set(request.Value))
            {
                problems.Add(piece.Key + ": the " + drawn + " type would not take that size - is it the right shape?");
                continue;
            }
            pending.Add(duct);
            pendingParam.Add(request.Key);
            pendingAsked.Add(request.Value);
            pendingLabel.Add(piece.Key);
        }
    }

    // The length drawn, measured along the points as given (CREATE_FLEX_PIPE's
    // `lengthMm`, now for every kind).
    if (made.Count > 0)
    {
        runFirstPiece.Add(made[0].Value);
        runLastPiece.Add(made[made.Count - 1].Value);
        runEndLabel.Add(label);

        var routeFt = 0.0;
        for (var i = 1; i < points.Count; i++) routeFt += points[i].DistanceTo(points[i - 1]);
        lengthMm += routeFt * mmPerFoot;
    }

    runsDrawn++;
}

// A SIZE IS READ BACK, NOT ASSUMED. Revit snaps a size to one the type allows,
// silently, and the snap is only visible after a regenerate - the same check
// SET_MEP_SIZE makes.
if (pending.Count > 0)
{
    doc.Regenerate();

    var sizedIds = new List<ElementId>();
    var snappedIds = new List<ElementId>();

    for (var i = 0; i < pending.Count; i++)
    {
        var parameter = pending[i].get_Parameter(pendingParam[i]);
        var stored = parameter == null ? double.NaN : parameter.AsDouble();
        var want = pendingAsked[i];

        if (double.IsNaN(stored) || Math.Abs(stored - want) > Math.Abs(want) * 1e-9 + 1e-12)
        {
            if (!snappedIds.Contains(pending[i].Id))
            {
                snappedIds.Add(pending[i].Id);
                problems.Add(pendingLabel[i] + ": asked for " + (want * mmPerFoot).ToString("0.#", invariant)
                    + " mm and the " + drawn + " type made it "
                    + (double.IsNaN(stored) ? "nothing" : (stored * mmPerFoot).ToString("0.#", invariant)) + " mm");
            }
        }
        else if (!sizedIds.Contains(pending[i].Id))
        {
            sizedIds.Add(pending[i].Id);
        }
    }

    // VERSION 8: the segment each pipe HAS, not only the ones its type names -
    // Revit may leave it on another. One without the size gives it no wall.
    if (isPipe)
    {
        var sizesById = new Dictionary<ElementId, List<double>>();
        for (var i = 0; i < pending.Count; i++)
        {
            var pipe = pending[i] as Pipe;
            PipeSegment has = null;
            try { has = pipe == null ? null : pipe.PipeSegment; } catch (Exception) { }
            if (has == null || snappedIds.Contains(pipe.Id)) continue;
            List<double> sizes;
            if (!sizesById.TryGetValue(has.Id, out sizes)) sizesById[has.Id] = sizes = segmentSizes(has);
            if (sizes == null || listedSize(sizes, pendingAsked[i]) > 0) continue;
            snappedIds.Add(pipe.Id);
            problems.Add(pendingLabel[i] + ": Revit left it on a pipe segment without that size - "
                + hasNoSize(has.Name, sizes, pendingAsked[i]));
        }
    }

    foreach (var id in sizedIds) if (!snappedIds.Contains(id)) sized++;

    // VERSION 8: a tray size the project does not list is kept by Revit, and said.
    if (isTray)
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
        foreach (var same in Enumerable.Range(0, pending.Count)
            .GroupBy(i => (pendingParam[i] == widthParam ? "width" : "height") + "|" + sizeText(pendingAsked[i])))
        {
            var says = traySays(traySizes, pendingAsked[same.First()], same.Key.Split('|')[0],
                same.Select(i => pendingLabel[i]).ToList());
            if (says != "") sizeNotes.Add(says);
        }
    }
}

if (problems.Count > 0)
{
    throw new InvalidOperationException(string.Format(
        "{0} problem(s) drawing the runs, so NOTHING was kept - one request is one change, "
        + "whole or not at all (Article 8): {1}",
        problems.Count, string.Join(" | ", problems)));
}

// A PART NEVER PLACED YET IS SWITCHED ON FIRST (row 5b-3099). The types of a family just
// loaded are not active in Revit, and a fitting made of one is refused with "failed to
// insert union" and no more. So every part the run types name - each group of the Routing
// Preferences, and the fittings in the type itself - is made active before Revit is asked
// for the first fitting. This block is the same, word for word, in each card that asks.
var neverPlaced = new List<string>();
Action<IEnumerable<ElementId>> switchPartsOn = kindIds =>
{
    var ruleParts = new List<FamilySymbol>();
    foreach (var kindId in kindIds.Distinct().ToList())
    {
        var ruleType = doc.GetElement(kindId) as MEPCurveType;
        if (ruleType == null) continue;
        foreach (RoutingPreferenceRuleGroupType ruleGroup in Enum.GetValues(typeof(RoutingPreferenceRuleGroupType)))
        {
            // A cable tray or a conduit has no manager, and "Undefined" is no group.
            try
            {
                var ruleManager = ruleType.RoutingPreferenceManager;
                for (var ruleAt = 0; ruleManager != null && ruleAt < ruleManager.GetNumberOfRules(ruleGroup); ruleAt++)
                    ruleParts.Add(doc.GetElement(ruleManager.GetRule(ruleGroup, ruleAt).MEPPartId) as FamilySymbol);
            }
            catch (Exception) { }
        }
        foreach (var ownPart in new Func<FamilySymbol>[] { () => ruleType.Elbow, () => ruleType.Tee, () => ruleType.Cross,
            () => ruleType.Tap, () => ruleType.Union, () => ruleType.Transition, () => ruleType.MultiShapeTransition })
        {
            try { ruleParts.Add(ownPart()); } catch (Exception) { }
        }
    }
    var madeActive = false;
    foreach (var rulePart in ruleParts)
    {
        if (rulePart == null || rulePart.IsActive) continue;
        var partSaid = "'" + rulePart.FamilyName + ": " + rulePart.Name + "'";
        try { rulePart.Activate(); madeActive = true; partSaid += " (switched on first)"; }
        catch (Exception failure) { partSaid += " (Revit would not switch it on - " + failure.Message.TrimEnd('.', ' ') + ")"; }
        if (!neverPlaced.Contains(partSaid)) neverPlaced.Add(partSaid);
    }
    if (madeActive) doc.Regenerate();
};
Func<string> partsSaid = () => neverPlaced.Count == 0 ? ""
    : " Never placed yet in this model: " + string.Join(", ", neverPlaced.ToArray()) + ".";

// VERSION 4 - JOIN EACH RUN'S FIRST AND LAST POINT TO AN OPEN CONNECTOR IT
// LANDS ON, when asked. See the header for the four tests and the fixed gap.
if (joinEnds && refusal.Length == 0)
{
    doc.Regenerate();

    var joinGap = 2.0 / mmPerFoot;
    var sizeTolerance = 1.0 / mmPerFoot;
    var facingLimit = -Math.Cos(5.0 * Math.PI / 180.0);

    // Version 5: the system on each connector a joint touches, read BEFORE the
    // joint - a system Revit deletes cannot be read after it is gone.
    var watchedSystems = new Dictionary<ElementId, string>();
    Action<Connector> watchSystem = c =>
    {
        try
        {
            var system = c.MEPSystem;
            if (system == null || watchedSystems.ContainsKey(system.Id)) return;
            watchedSystems[system.Id] = (system.Category == null ? "MEP system" : system.Category.Name)
                + " \"" + system.Name + "\" (id " + system.Id + ")";
        }
        catch { }
    };

    var madeIds = new HashSet<ElementId>();
    foreach (var piece in elements) madeIds.Add(piece.Id);

    Func<Element, ConnectorManager> managerOf = e =>
    {
        var curve = e as MEPCurve;
        if (curve != null) return curve.ConnectorManager;
        var instance = e as FamilyInstance;
        if (instance != null && instance.MEPModel != null) return instance.MEPModel.ConnectorManager;
        return null;
    };

    Func<Connector, string> sizeLabel = c =>
    {
        try
        {
            if (c.Shape == ConnectorProfileType.Round)
                return "d" + (c.Radius * 2.0 * mmPerFoot).ToString("0.#", invariant);
            return (c.Width * mmPerFoot).ToString("0.#", invariant) + "x"
                + (c.Height * mmPerFoot).ToString("0.#", invariant);
        }
        catch { return "size unreadable"; }
    };

    Func<Connector, Connector, bool> sameSize = (a, b) =>
    {
        try
        {
            if (a.Shape != b.Shape) return false;
            if (a.Shape == ConnectorProfileType.Round)
                return Math.Abs(a.Radius - b.Radius) * 2.0 <= sizeTolerance;
            return Math.Abs(a.Width - b.Width) <= sizeTolerance
                && Math.Abs(a.Height - b.Height) <= sizeTolerance;
        }
        catch { return false; }
    };

    for (var r = 0; r < runFirstPiece.Count; r++)
    {
        for (var side = 0; side < 2; side++)
        {
            var piece = side == 0 ? runFirstPiece[r] : runLastPiece[r];
            var where = runEndLabel[r] + (side == 0 ? ", first point" : ", last point");
            var point = side == 0 ? runPoints[r][0] : runPoints[r][runPoints[r].Count - 1];

            // The new piece's own open end at that point.
            Connector mine = null;
            var mineGap = double.MaxValue;
            try
            {
                foreach (Connector c in piece.ConnectorManager.Connectors)
                {
                    if (c.ConnectorType != ConnectorType.End) continue;
                    var gap = c.Origin.DistanceTo(point);
                    if (gap < mineGap) { mineGap = gap; mine = c; }
                }
            }
            catch { mine = null; }
            if (mine == null || mineGap > joinGap)
            {
                endsOpen.Add(where + ": the new " + drawn + "'s own end could not be read there");
                continue;
            }
            if (mine.IsConnected) continue;

            // What else has an open end connector within the gap.
            var reach = new XYZ(joinGap, joinGap, joinGap);
            var near = new FilteredElementCollector(doc)
                .WhereElementIsNotElementType()
                .WherePasses(new BoundingBoxIntersectsFilter(new Outline(point - reach, point + reach)))
                .ToElements();

            Connector best = null;
            Element bestOwner = null;
            var bestGap = double.MaxValue;
            var refused = new List<string>();

            // Version 7: the nearest open rectangular end a round flex end
            // faces - joined through a transition when nothing joins directly.
            Connector turnTo = null;
            Element turnOwner = null;
            var turnGap = double.MaxValue;

            foreach (var other in near)
            {
                if (other == null || madeIds.Contains(other.Id)) continue;
                var manager = managerOf(other);
                if (manager == null) continue;
                try
                {
                    foreach (Connector theirs in manager.Connectors)
                    {
                        if (theirs.ConnectorType != ConnectorType.End) continue;
                        if (theirs.Domain == Domain.DomainUndefined) continue;
                        var gap = theirs.Origin.DistanceTo(mine.Origin);
                        if (gap > joinGap) continue;

                        if (theirs.IsConnected)
                        {
                            refused.Add(other.Id + " is already joined there");
                            continue;
                        }
                        if (theirs.Domain != mine.Domain)
                        {
                            refused.Add(other.Id + " is " + theirs.Domain + " and this is " + mine.Domain);
                            continue;
                        }
                        if (!sameSize(mine, theirs))
                        {
                            // VERSION 7: a round flex duct end on a rectangular
                            // end is a transition, as Revit's Flex Duct tool makes
                            // it - kept as a candidate if it faces the end.
                            if (isFlexDuct && mine.Shape == ConnectorProfileType.Round
                                && theirs.Shape == ConnectorProfileType.Rectangular)
                            {
                                var turnFacing = mine.CoordinateSystem.BasisZ.Normalize()
                                    .DotProduct(theirs.CoordinateSystem.BasisZ.Normalize());
                                if (turnFacing > facingLimit)
                                {
                                    refused.Add(other.Id + " is " + sizeLabel(theirs) + " and does not face this end - "
                                        + (Math.Acos(Math.Max(-1.0, Math.Min(1.0, -turnFacing))) * 180.0 / Math.PI).ToString("0", invariant)
                                        + " degrees off, so no transition was tried");
                                    continue;
                                }
                                if (gap < turnGap) { turnGap = gap; turnTo = theirs; turnOwner = other; }
                                continue;
                            }
                            refused.Add(other.Id + " is " + sizeLabel(theirs) + " and this is " + sizeLabel(mine)
                                + " - a size or shape change is a fitting, not a joint");
                            continue;
                        }
                        var facing = mine.CoordinateSystem.BasisZ.Normalize()
                            .DotProduct(theirs.CoordinateSystem.BasisZ.Normalize());
                        if (facing > facingLimit)
                        {
                            refused.Add(other.Id + " does not face this end - "
                                + (Math.Acos(Math.Max(-1.0, Math.Min(1.0, -facing))) * 180.0 / Math.PI).ToString("0", invariant)
                                + " degrees off");
                            continue;
                        }
                        if (gap < bestGap) { bestGap = gap; best = theirs; bestOwner = other; }
                    }
                }
                catch (Exception unreadable)
                {
                    refused.Add(other.Id + ": its connectors could not be read - " + unreadable.Message);
                }
            }

            // VERSION 7 - THROUGH A TRANSITION, the family Revit's choice.
            // Tried in a sub-transaction, each connector
            // order once; kept only when read back joined on both sides.
            if (best == null && turnTo != null)
            {
                var ductEndBefore = turnTo.Origin;
                var flexEndBefore = mine.Origin;
                var turnSizes = sizeLabel(turnTo) + " to " + sizeLabel(mine);
                var ownerCurve = turnOwner as MEPCurve;
                var ownerLengthBefore = -1.0;
                try
                {
                    if (ownerCurve != null) ownerLengthBefore = ((LocationCurve)ownerCurve.Location).Curve.Length;
                }
                catch { ownerLengthBefore = -1.0; }

                // What the rectangular type's own Multi Shape Transition
                // Rectangular to Round rule names - read, so the answer says
                // where the family could have come from rather than guessing.
                var shapeRule = "no rectangular type to read";
                try
                {
                    var ownerType = ownerCurve == null ? null : doc.GetElement(ownerCurve.GetTypeId()) as MEPCurveType;
                    var manager = ownerType == null ? null : ownerType.RoutingPreferenceManager;
                    if (manager != null)
                    {
                        var ruleCount = manager.GetNumberOfRules(RoutingPreferenceRuleGroupType.TransitionsRectangularToRound);
                        var named = new List<string>();
                        for (var i = 0; i < ruleCount; i++)
                        {
                            var rule = manager.GetRule(RoutingPreferenceRuleGroupType.TransitionsRectangularToRound, i);
                            var part = rule == null ? null : doc.GetElement(rule.MEPPartId) as FamilySymbol;
                            named.Add(part == null ? "(a rule with no part)" : part.FamilyName + " : " + part.Name);
                        }
                        shapeRule = "'" + ownerType.Name + "' Multi Shape Transition Rectangular to Round rule: "
                            + (named.Count == 0 ? "NONE" : string.Join(", ", named));
                    }
                }
                catch (Exception unread) { shapeRule = "its rectangular-to-round rule could not be read - " + unread.Message; }
                watchSystem(mine);
                watchSystem(turnTo);

                // A connector is read again for each try: one held across a
                // rolled-back sub-transaction may no longer describe the model.
                Func<Element, XYZ, Connector> endNear = (owner, at) =>
                {
                    Connector nearest = null;
                    var nearestGap = double.MaxValue;
                    try
                    {
                        var ownerManager = managerOf(owner);
                        if (ownerManager == null) return null;
                        foreach (Connector c in ownerManager.Connectors)
                        {
                            if (c.ConnectorType != ConnectorType.End) continue;
                            var g = c.Origin.DistanceTo(at);
                            if (g < nearestGap) { nearestGap = g; nearest = c; }
                        }
                    }
                    catch { return null; }
                    return nearestGap <= joinGap ? nearest : null;
                };

                FamilyInstance turn = null;
                Connector turnDuctSide = null;
                Connector turnFlexSide = null;
                var turnTries = new List<string>();
                for (var order = 0; order < 2 && turn == null; order++)
                {
                    var ductSide = endNear(turnOwner, ductEndBefore);
                    var flexSide = endNear(piece, flexEndBefore);
                    if (ductSide == null || flexSide == null || ductSide.IsConnected || flexSide.IsConnected)
                    {
                        turnTries.Add("the two open ends could not be read again");
                        break;
                    }
                    using (var sub = new SubTransaction(doc))
                    {
                        sub.Start();
                        try
                        {
                            // In this step: a transition that is not kept leaves no part switched on.
                            switchPartsOn(new[] { turnOwner.GetTypeId(), piece.GetTypeId() });
                            ductSide = endNear(turnOwner, ductEndBefore);
                            flexSide = endNear(piece, flexEndBefore);
                            var placed = order == 0
                                ? doc.Create.NewTransitionFitting(ductSide, flexSide)
                                : doc.Create.NewTransitionFitting(flexSide, ductSide);
                            doc.Regenerate();

                            // READ IT BACK: one of its ends joined to the duct
                            // (or what the flex landed on), the other to the flex.
                            Connector toDuct = null, toFlex = null;
                            if (placed != null && placed.MEPModel != null && placed.MEPModel.ConnectorManager != null)
                            {
                                foreach (Connector own in placed.MEPModel.ConnectorManager.Connectors)
                                {
                                    if (own.ConnectorType != ConnectorType.End || !own.IsConnected) continue;
                                    foreach (Connector far in own.AllRefs)
                                    {
                                        if (far.Owner == null || far.ConnectorType != ConnectorType.End) continue;
                                        if (far.Owner.Id == turnOwner.Id) toDuct = far;
                                        else if (far.Owner.Id == piece.Id) toFlex = far;
                                    }
                                }
                            }
                            if (placed != null && toDuct != null && toFlex != null)
                            {
                                sub.Commit();
                                turn = placed;
                                turnDuctSide = toDuct;
                                turnFlexSide = toFlex;
                            }
                            else
                            {
                                sub.RollBack();
                                turnTries.Add(placed == null
                                    ? "Revit returned no transition"
                                    : "Revit placed a transition that was not joined to both the "
                                      + drawn + " and " + turnOwner.Id + ", so it was taken back");
                            }
                        }
                        catch (Exception failure)
                        {
                            if (sub.HasStarted() && !sub.HasEnded()) sub.RollBack();
                            turnTries.Add(failure.Message);
                        }
                    }
                }

                if (turn == null)
                {
                    endsOpen.Add(where + ": not joined - " + turnOwner.Id + " is " + turnSizes.Split(' ')[0]
                        + " and Revit would not place a transition from it to this round " + drawn + " - "
                        + string.Join("; ", turnTries)
                        + ". " + shapeRule + " - name a loaded rectangular-to-round transition family there in Routing Preferences"
                        + (neverPlaced.Count > 0 ? "." + partsSaid().TrimEnd('.') : "")
                        + (refused.Count > 0 ? ". Also there: " + string.Join("; ", refused) : ""));
                    continue;
                }

                var ductMoved = turnDuctSide.Origin.DistanceTo(ductEndBefore) * mmPerFoot;
                var flexMoved = turnFlexSide.Origin.DistanceTo(flexEndBefore) * mmPerFoot;
                var ownerShortened = "";
                try
                {
                    if (ownerCurve != null && ownerLengthBefore > 0)
                    {
                        var change = (ownerLengthBefore - ((LocationCurve)ownerCurve.Location).Curve.Length) * mmPerFoot;
                        if (Math.Abs(change) > 0.5)
                            ownerShortened = ", and Revit made " + turnOwner.Id + " "
                                + Math.Abs(change).ToString("0", invariant) + " mm "
                                + (change > 0 ? "SHORTER" : "LONGER") + " to fit it";
                    }
                }
                catch { ownerShortened = ""; }
                var turnName = turn.Symbol == null ? turn.Name
                    : turn.Symbol.FamilyName + " : " + turn.Symbol.Name;

                joined++;
                joints.Add(where + " (" + piece.Id + ") joined to " + turnOwner.Id + " "
                    + (turnOwner.Category == null ? "" : turnOwner.Category.Name + " ")
                    + "\"" + turnOwner.Name + "\" THROUGH transition " + turn.Id + " - " + turnSizes);
                transitions.Add(where + ": transition " + turn.Id + " \"" + turnName + "\", " + turnSizes
                    + ", placed by Revit from the routing preferences (" + shapeRule + "); the duct end moved "
                    + ductMoved.ToString("0", invariant) + " mm and the flex end "
                    + flexMoved.ToString("0", invariant) + " mm" + ownerShortened
                    + (neverPlaced.Count > 0 ? "." + partsSaid().TrimEnd('.') : ""));
                continue;
            }

            if (best == null)
            {
                endsOpen.Add(where + (refused.Count == 0
                    ? ": nothing open within 2 mm - a free end"
                    : ": not joined - " + string.Join("; ", refused)));
                continue;
            }

            try
            {
                watchSystem(mine);
                watchSystem(best);
                mine.ConnectTo(best);

                // READ IT BACK. A call that returned is not a joint.
                var reallyJoined = false;
                try { reallyJoined = mine.IsConnected && best.IsConnected; }
                catch { reallyJoined = false; }

                if (!reallyJoined)
                {
                    endsOpen.Add(where + ": Revit accepted the join to " + bestOwner.Id
                        + " and both ends are STILL open - refused quietly");
                    continue;
                }

                joined++;
                joints.Add(where + " (" + piece.Id + ") joined to " + bestOwner.Id + " "
                    + (bestOwner.Category == null ? "" : bestOwner.Category.Name + " ")
                    + "\"" + bestOwner.Name + "\" - " + sizeLabel(mine) + ", gap "
                    + (bestGap * mmPerFoot).ToString("0.#", invariant) + " mm");
            }
            catch (Exception failure)
            {
                endsOpen.Add(where + ": Revit would not join it to " + bestOwner.Id + " - " + failure.Message);
            }
        }
    }

    // Version 5: which of the noted systems Revit removed as the joints merged
    // them. Read after one regeneration; an id that no longer resolves is gone.
    if (watchedSystems.Count > 0)
    {
        doc.Regenerate();
        foreach (var watched in watchedSystems)
        {
            Element still = null;
            try { still = doc.GetElement(watched.Key); } catch { still = null; }
            if (still == null || !still.IsValidObject) systemsRemoved.Add(watched.Value);
        }
    }
}

// VERSION 6 - EACH FLEX END'S FACING, READ BACK. A start end must face back
// against its start tangent and a last end along its end tangent; the angle
// off that is said, never assumed. Version 7: read AFTER the joints, so a
// flex end a transition moved is described where it was left.
if (flexAimed.Count > 0)
{
    doc.Regenerate();
    foreach (var aimed in flexAimed)
    {
        var flexLabel = (string)aimed[0];
        var flexCurve = (MEPCurve)aimed[1];
        for (var side = 0; side < 2; side++)
        {
            var at = (XYZ)aimed[2 + side];
            var want = side == 0 ? ((XYZ)aimed[4]).Negate() : (XYZ)aimed[5];
            var from = (string)aimed[6 + side];
            Connector end = null;
            var endGap = double.MaxValue;
            try
            {
                foreach (Connector c in flexCurve.ConnectorManager.Connectors)
                {
                    if (c.ConnectorType != ConnectorType.End) continue;
                    var gap = c.Origin.DistanceTo(at);
                    if (gap < endGap) { endGap = gap; end = c; }
                }
            }
            catch { end = null; }
            var which = flexLabel + (side == 0 ? ", first end" : ", last end");
            if (end == null)
            {
                flexEnds.Add(which + ": its connector could not be read");
                continue;
            }
            var faces = end.CoordinateSystem.BasisZ.Normalize();
            var off = Math.Acos(Math.Max(-1.0, Math.Min(1.0, faces.DotProduct(want.Normalize())))) * 180.0 / Math.PI;
            flexEnds.Add(which + " (" + flexCurve.Id + ") faces " + facingText(faces) + ", aimed from "
                + from + (off <= 1.0 ? " - lines up" : " - " + off.ToString("0", invariant) + " degrees OFF its aim"));
        }
    }
}

// VERSION 9 (row 5b-2816) - EACH FLEX'S OWN LENGTH, READ FROM REVIT beside the length
// along the points. The limit was judged on the points before anything was made; what
// was made is judged on what Revit says. A flex more than a tenth from its points has
// folded back on itself or was drawn short, and it is said, never refused.
foreach (var aimed in flexAimed)
{
    var alongMm = (double)aimed[8];
    var ownMm = double.NaN;
    try
    {
        var own = ((MEPCurve)aimed[1]).get_Parameter(BuiltInParameter.CURVE_ELEM_LENGTH);
        if (own != null && own.StorageType == StorageType.Double) ownMm = own.AsDouble() * mmPerFoot;
    }
    catch { }
    flexLengths.Add((string)aimed[0] + " (" + ((MEPCurve)aimed[1]).Id + ") " + flexLengthSaid(ownMm, alongMm, maxLengthMm));
}
Func<string, int> flexesSaying = words => flexLengths.Count(line => line.Contains(words));
Func<string> limitSaid = () => isFlex && maxLengthMm > 0 ? "; " + flexLimitSaid(flexLengths, maxLengthMm) : "";

if (refusal.Length == 0) summary = string.Format(
    "{0} run(s) drawn as {1} {3} piece(s), {4} mm along the points given; {2} sized as asked. ",
    runsDrawn, segments, sized, drawn, Math.Round(lengthMm).ToString(invariant))
    + (flexesSaying("IS FOLDED") > 0 ? "LOOK AT " + flexesSaying("IS FOLDED") + " FLEX(ES) BEFORE USING THEM: Revit's own "
        + "Length is more than a tenth from the length along the points. " : "")
    + (flexLengths.Count > 0 ? "Lengths: " + string.Join("; ", flexLengths) + ". " : "")
    + (joinEnds
        ? joined + " run end(s) joined to an open connector they land on"
          + (joints.Count > 0 ? ": " + string.Join("; ", joints) : "")
          + ". " + (endsOpen.Count > 0 ? endsOpen.Count + " left open: " + string.Join("; ", endsOpen) + ". " : "")
          + (systemsRemoved.Count > 0
              ? "Revit removed " + systemsRemoved.Count + " MEP system(s) by itself as the joints merged them into"
                + " the run's system: " + string.Join("; ", systemsRemoved) + ". A system is Revit's own grouping"
                + " of connected elements, not anything drawn - this card deletes nothing, and Revit's own count"
                + " of deleted elements includes these. "
              : "")
          + (transitions.Count > 0
              ? transitions.Count + " transition(s) placed by Revit from the routing preferences, where a round flex"
                + " met a rectangular end: " + string.Join("; ", transitions) + ". "
              : "")
          + "The pieces of a run are NOT joined to each other - sharing a point is not a joint in Revit. "
        : "NOTHING IS CONNECTED - sharing a point is not a joint in Revit. ")
    + (flexEnds.Count > 0 ? "Flex ends: " + string.Join("; ", flexEnds) + ". " : "")
    + (isFlex
        ? (joinEnds && endsOpen.Count == 0
              ? "Both ends of each flex were joined here; TRACE_CONNECTIVITY proves it"
              : "CONNECT_OPEN_ENDS joins a flex end left open to its " + (isFlexDuct ? "diffuser or branch" : "sprinkler or tee")
                + ", and TRACE_CONNECTIVITY proves it")
          + limitSaid()
        : "FIT_MEP_JOINTS puts the fittings in and can take these " + drawn + " pieces straight from here")
    + (sizeNotes.Count > 0 ? ". SIZES: " + string.Join("; ", sizeNotes) : "");
