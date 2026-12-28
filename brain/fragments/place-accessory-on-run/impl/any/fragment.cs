// NOT STANDALONE. Assumes `doc`, `elements`, `accessorySymbol`,
// `positionAlong` and `points` are in scope, and leaves `placed`,
// `leftSevered`, `notARun`, `refused`, `refusedWhy`, `notTurned`, `notSized`,
// `notTrimmed`, `notJoined`, `sidePorts`, `onLevel` and `atPoints` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). It matters more here than
// usual: a half-done insert leaves a severed system, and one undo has to put
// the run back.
//
// HOSTING THE ACCESSORY ON THE RUN DOES NOT BREAK THE RUN.
//
// The obvious call takes the run as a host and looks exactly like the Revit
// command that breaks it. Measured: the duct count does not change, the
// accessory has no host, and it sits loose on the duct with neither connector
// joined - and nothing throws. The sequence that works is break, place,
// connect.
//
// THE BREAK SWAPS WHICH HALF KEEPS THE ID.
//
// The original id stays with the SECOND half; the first half is the new one.
// Anything holding an element across the break is then holding the wrong one,
// so both halves are re-fetched by id.
//
// THE BREAK DOES NOT JOIN THE HALVES TO EACH OTHER.
//
// That gap is where the accessory goes. If the placement then fails, the run
// is left in two pieces - which is reported with both ids rather than
// swallowed, because a severed system that nobody knows about is the worst
// outcome available here.
//
// ENDS ARE PAIRED BY SIDE, NOT BY DISTANCE - VERSION 2.
//
// Version 1 paired each half's nearest free end with the accessory's nearest
// free end. Both halves end at the cut, and the accessory's two ends sit the
// same distance either side of it, so "nearest" was a tie, settled by the
// order Revit lists connectors - and on a LONE duct each half also has its far
// end free. A half joined to the accessory end on the OTHER half's side must
// run back through the accessory, which is Revit's "modified to be in the
// opposite direction causing the connections to be invalid" (row 5b-1119,
// Revit 2020, every lone duct and pipe). Read from the code; the Revit run is
// owed. Now each half's end AT THE CUT is joined to the accessory end lying on
// that half's side of the cut.
//
// THE ACCESSORY IS TURNED TO THE RUN FIRST. A family is placed along its own
// X axis whichever way the run goes; version 1 never turned it, so on a run
// not drawn along that axis its ends did not lie on the run at all. It is
// turned in plan about the cut until the line through its two ends is
// parallel to the run. A vertical run is not turned - said in notTurned.
//
// ONE RUN IT CANNOT SPLIT CLEANLY IS LEFT ALONE - VERSION 3 (row 5b-2164).
//
// Revit 2020, ten joined ducts in a callout: Revit refused the WHOLE job -
// "The Tap must be attached to duct" on two, "modified to be in the opposite
// direction" on four - and Heron rolled all ten back. Revit only POSTS those
// as the job is kept, so catching them here is too late (D-193): a run that
// would raise one is found BEFORE it is changed and named in refused, with its
// reason in refusedWhy, and the other runs go on.
//   - A TAP (a takeoff) on the run - a joined connector that is not one of its
//     two ends. Revit will not let a tap stay on a split duct. Checked before
//     the cut; nothing is done to that run.
//   - A HALF THAT WOULD TURN ROUND. Joining a half's end at the cut to the
//     accessory moves that end back to the accessory's end. If the accessory's
//     end lies at or beyond the half's far end, the half would have to point
//     the other way - Revit's "opposite direction". Each run is cut, the
//     accessory placed and turned inside a SubTransaction of its own; when a
//     half would turn round, that SubTransaction is rolled back BEFORE anything
//     is joined, so the run is whole again, and it is named.
// The cause on the owner's ducts was not watched in Revit: these are the two
// read from Revit's own messages and the code. Anything else Revit posts at
// the end still rolls the whole call back, one undo (Article 8).
//
// THE ACCESSORY TAKES THE RUN'S SIZE - VERSION 4 (row 5b-2300).
//
// Placed at a point, a family comes in at its own default size. Revit 2024,
// the owner's real model: a round damper whose diameter is an INSTANCE
// parameter (default 250) went onto a 300 duct at 250, and Revit put two
// 300-to-250 reducers and a short stub round it. Placed by hand, Revit sizes
// the same family to the duct. So, after placing and before turning or
// joining, the accessory's ends are set to the run's own end size: the
// diameter for a round run, width and height for a rectangular or oval one.
// Measured 2026-12-20 on Revit 2024, seven damper families: setting one end
// connector's size drives the instance parameter its connectors are linked
// to, and both ends follow. It is done in a SubTransaction of its own and
// checked afterwards:
//   - a type parameter of the accessory changed -> taken back: changing it
//     would resize every accessory of that type in the model;
//   - Revit refused, or an end still differs (a formula, a fixed size, a
//     different shape) -> left at its own size and said in notSized, per run.
// Revit fits a transition or reducer for a size difference only AFTER this
// code has ended (measured 2026-12-20: with the sizing skipped, a 250 damper
// joined to a 350 duct, no fitting existed yet when the card finished), so the
// card cannot count them: notSized is the signal - empty means every accessory
// is joined at its run's own size, and no reducer has a reason to appear.
//
// THE DUCT ENDS ARE PULLED BACK TO THE ACCESSORY'S FACES - VERSION 4.
//
// Versions 1-3 joined each half's end where it was, AT THE CUT, so each half
// ran on into the accessory's body by half its length (measured 2026-12-20:
// a 175 damper on a 250 duct, both duct ends left at the cut, 87.5 inside the
// damper on each side) - joined, but drawn and scheduled through it. Placed
// by hand, Revit trims them. Each half's end at the cut is now moved to the
// accessory end it is joined to, before the join; one it cannot move is named
// in notTrimmed (new).
//
// AN INSULATED RUN - VERSION 5 (row 5b-2303).
//
// Revit 2024, the owner's real model: an AV 11 damper on two insulated
// 200x200 drops was placed and sized, but neither end was trimmed or joined
// (both runs in leftSevered, the supply flow 539 -> 144 L/s); with the
// insulation deleted the same call joined both. MEASURED 2026-12-20 on a
// scratch copy: on an insulated duct or fitting, each end connector's AllRefs
// lists the INSULATION's own connector (a logical one, with no position). So
// freeConnectorsOf counted every end of an insulated half as joined, found no
// end at the cut, paired nothing, trimmed nothing and joined nothing - and an
// empty catch hid it. Insulation and lining are now never counted as a join.
// The insulation stays on: Revit's own cut gives each half its insulation.
// Also new:
//   - each join is made on connectors read fresh after the trim, and a
//     refused join keeps Revit's reason in notJoined;
//   - the trim is read back, and an end left more than 1 mm off the
//     accessory's face is named in notTrimmed.
//
// UPRIGHT ON A LYING PIPE, AND A LOOSE PIECE NOBODY NAMED - VERSION 6 (rows
// 5b-2252 and 5b-2253, issue #1994).
//
// Revit 2024: an alarm check valve whose two pipe ends are one above the other
// in its family was put on a horizontal DN150 pipe. It stood upright, the pipe
// was cut, neither end was joined, and the reply blamed a vertical run. This
// card turns an accessory in plan only, so it can never lay such a part down -
// nor stand a level one up in a riser. So before ANY run is cut the accessory
// is placed once in a step that is rolled back, and its flow line is read:
//   - vertical part, run not vertical, or the reverse -> the run is refused,
//     uncut, and refusedWhy says which way each one points;
//   - Revit will not place the part at all -> every run is refused, uncut,
//     with Revit's reason, instead of cut first and left in two pieces;
//   - a part with more than two ends was not judged then. Version 8 judges it.
// And leftSevered names the PIECE left loose. It named the run's id, which
// after Revit's cut belongs to one half - on the riser, the half that WAS
// joined - so the modeller was sent to the wrong pipe.
//
// THE THROUGH PAIR - VERSION 8 (rows 5b-2630 and 5b-2631).
//
// Revit 2024, 2026-12-28: M_Alarm Check Valve has four pipe connectors - 100
// down, 100 up, and trim ports of 50 and 32 on its side. Version 7 judged only
// a part with exactly two ends, so on a level pipe this one was kept upright
// with the pipe cut and one half open, and on a riser, where it was joined
// right, the reply said its size (50 dia) was wrong: a trim port was read.
// Now a part is judged by its THROUGH PAIR: the two ends of the run's own kind
// that face opposite ways on one line - the largest such pair, and between
// equal ones the one the family links. The flow line, the size, the turn, the
// trim, the joins and every sentence use that pair only; the other ends are
// named once, in sidePorts, as left open. A part with no such pair (an angle
// part, a cap) or with equal ones (a cross) is refused before the cut.
//   - Connectors of another kind - the electrical one of a motorised damper -
//     are passed over. Version 7's code counted them as ends too (read, not
//     seen in Revit).
//   - A part with two ends is judged as before, but for two that face at an
//     angle to each other.
//   - The joint sizes are read back after the join. The same day a 65 valve was
//     joined to a 100 riser with no reducer, and the reply said only that Revit
//     "may fit a transition".
//   - The turn and trim lines of a run that is then taken back go with it.
//
// ON THE RUN'S OWN LEVEL - VERSION 9 (row 5b-2905).
//
// Revit 2024, 2026-12-28: a valve put in by this card had NO level - LevelId -1,
// and its Level could not be set afterwards - so it was missing from every
// schedule and filter by level. The call that takes a point and no level leaves it
// so. The one that takes a level gives it, with the height counted FROM that level.
// Now the run's reference level is given, or, with none on the run, the nearest one
// at or below the cut, and the point is asked for less that level's height. Where its
// insertion point stands is read back; 0.1 mm off, it is moved, and read again. If Revit refuses, or
// it still stands elsewhere, that is taken back and it is placed as version 8 did -
// so it always stands on the run - and onLevel says NO LEVEL and why.
//
// AT POINTS, MANY ON ONE RUN - VERSION 10 (row 5b-3013).
//
// The usual job is a damper at each rated wall a duct crosses. The crossings are
// printed as points in mm, and version 9 took only one fraction for each run. Now
// `points` may be given instead of positionAlong, and everything above is done for
// each one:
//   - A point goes to the run handed in whose middle line is nearest, within 5 mm:
//     a printed point is rounded to a whole mm, and two runs never lie that close.
//     It is put exactly on that line. One that is on no run is refused by its place,
//     and the others go on.
//   - EACH CUT CHANGES WHICH PIECE HOLDS THE NEXT POINT, and which half keeps the id
//     is not to be relied on. So the pieces of each run handed in are remembered,
//     and the one that holds the next point is found by where it is, read fresh.
//   - Every line about a point begins with its number and its place. atPoints says
//     which accessory stands at which.
// positionAlong and points together, or neither, is refused whole. And a call that
// holds no duct or pipe at all says what it was given: version 9 said nothing.
//
// A RUN IN A MODEL GROUP IS LEFT WHOLE - VERSION 11 (row 5b-3054). A cut from outside
// changes one copy of the group and says nothing: the other copies keep the whole run
// (seen on Revit 2024 with a split). It is refused before it is touched, with the
// group's name, and the other runs go on.

var placed = new List<ElementId>();
var leftSevered = new List<ElementId>();
var notARun = new List<ElementId>();
var refused = new List<ElementId>();
var refusedWhy = new List<string>();
var notTurned = new List<string>();
var notSized = new List<string>();
var notTrimmed = new List<string>();
var notJoined = new List<string>();
var sidePorts = new List<string>();
var onLevel = new List<string>();
var atPoints = new List<string>();

// Version 9: the level an accessory goes on - the run's own reference level, else
// the nearest at or below the point - and how it was chosen, in words.
Func<MEPCurve, double, Tuple<Level, string>> levelFor = null;
{
    List<Level> levels = null;
    levelFor = (run, z) =>
    {
        Level own = null;
        try
        {
            var given = run.get_Parameter(BuiltInParameter.RBS_START_LEVEL_PARAM);
            own = given == null ? null : doc.GetElement(given.AsElementId()) as Level;
        }
        catch { }
        if (own != null) return Tuple.Create(own, "the run's own level");
        if (levels == null) levels = new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<Level>().ToList();
        var under = levels.Where(each => each.ProjectElevation <= z + 0.0003).OrderByDescending(each => each.ProjectElevation).FirstOrDefault();
        return Tuple.Create(under, under == null ? "the run has no level of its own and none stands at or below it"
            : "the nearest level at or below it - the run has none of its own");
    };
}

// Size of a connector as text, in mm, for the lines a person reads.
Func<Connector, string> sizeText = c =>
{
    try
    {
        if (c.Shape == ConnectorProfileType.Round)
            return string.Format("{0:0.#} dia", c.Radius * 2 * 304.8);
        return string.Format("{0:0.#}x{1:0.#}", c.Width * 304.8, c.Height * 304.8);
    }
    catch { return "?"; }
};

// Same size as a saved one (shape, radius, width, height), to a tenth of a
// millimetre.
Func<Connector, ConnectorProfileType, double, double, double, bool> sameSize = (a, shape, radius, width, height) =>
{
    const double tolerance = 0.1 / 304.8;
    try
    {
        if (a.Shape != shape) return false;
        if (shape == ConnectorProfileType.Round) return Math.Abs(a.Radius - radius) < tolerance;
        return Math.Abs(a.Width - width) < tolerance && Math.Abs(a.Height - height) < tolerance;
    }
    catch { return false; }
};

// A parameter's raw value, unrounded - the display text rounds, and a change
// smaller than its last digit would read as no change (PR #2066 review).
Func<Parameter, string> rawValue = p =>
{
    try
    {
        switch (p.StorageType)
        {
            case StorageType.Double: return p.AsDouble().ToString("R");
            case StorageType.Integer: return p.AsInteger().ToString();
            case StorageType.ElementId: return p.AsElementId() == null ? "" : p.AsElementId().ToString();
            default: return p.AsString() ?? "";
        }
    }
    catch { return "?"; }
};

double along = positionAlong;
if (!(along > 0 && along < 1)) along = 0.5;     // left out it is not a number

Func<Element, List<Connector>> freeConnectorsOf = element =>
{
    var free = new List<Connector>();
    ConnectorManager manager = null;
    var curve = element as MEPCurve;
    if (curve != null) { try { manager = curve.ConnectorManager; } catch { } }
    var instance = element as FamilyInstance;
    if (manager == null && instance != null && instance.MEPModel != null)
    {
        try { manager = instance.MEPModel.ConnectorManager; } catch { }
    }
    if (manager == null) return free;

    ConnectorSet set = null;
    try { set = manager.Connectors; } catch { }
    if (set == null) return free;

    foreach (Connector connector in set)
    {
        if (connector == null) continue;
        bool joined = false;
        try
        {
            foreach (Connector reference in connector.AllRefs)
            {
                if (reference == null || reference.Owner == null) continue;
                if (reference.Owner.Id == element.Id) continue;
                if (reference.Owner is MEPSystem) continue;
                // Version 5 (row 5b-2303): an insulated or lined duct lists
                // its insulation's own connector among each end's references.
                // That is not a join - counted as one, both halves of an
                // insulated run had no free end, so nothing was trimmed or
                // joined (measured 2026-12-20, Revit 2024).
                if (reference.Owner is InsulationLiningBase) continue;
                joined = true;
                break;
            }
        }
        catch { }
        if (!joined) free.Add(connector);
    }
    return free;
};

// Version 8: which two ends the run goes through. `at` is where each end is, in
// feet; `facing` the way it points, null where Revit would not say; `size` the
// side of a square of the same opening; `linkedTo` the end the family links it
// to, or -1. Answers the two ends, or -1, -1 and why there is no such pair.
// ---- RUN ALONE: begin (tests/test_through_pair.py)
Func<string, IList<double[]>, IList<double[]>, IList<double>, IList<int>, Tuple<int, int, string>> throughPair =
    (kind, at, facing, size, linkedTo) =>
{
    Func<double[], double[], double> dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
    const double opposite = -0.985;     // 180 degrees apart, give or take 10
    if (at.Count == 0) return Tuple.Create(-1, -1, "it has no " + kind + " connector");
    if (at.Count == 1)
        return Tuple.Create(-1, -1, "it has only one " + kind + " connector, so a run cannot go through it");
    if (at.Count == 2)
    {
        // An angle only: two ends facing the SAME way are a connector turned round in
        // the family, and go on as in version 7.
        if (facing[0] != null && facing[1] != null && dot(facing[0], facing[1]) > opposite
            && dot(facing[0], facing[1]) < -opposite)
            return Tuple.Create(-1, -1, string.Format("the ways its two {0} ends face are {1:0} degrees apart and not "
                + "180, so a straight run cannot go through it (an angle part)", kind,
                Math.Acos(Math.Max(-1.0, Math.Min(1.0, dot(facing[0], facing[1])))) * 180.0 / Math.PI));
        return Tuple.Create(0, 1, (string)null);
    }

    var pairs = new List<Tuple<int, int, double>>();
    for (int i = 0; i < at.Count; i++)
        for (int j = i + 1; j < at.Count; j++)
        {
            if (facing[i] == null || facing[j] == null || dot(facing[i], facing[j]) > opposite) continue;
            var across = new[] { at[j][0] - at[i][0], at[j][1] - at[i][1], at[j][2] - at[i][2] };
            double length = Math.Sqrt(dot(across, across));
            double alongI = dot(across, facing[i]), alongJ = dot(across, facing[j]);
            // Each points away from the other, out of the part.
            if (length < 1e-9 || alongI >= 0 || alongJ <= 0) continue;
            // On one line: neither stands more than 1 mm, or 1 in 100, off the other's.
            double off = Math.Sqrt(Math.Max(0, length * length - Math.Min(alongI * alongI, alongJ * alongJ)));
            if (off > Math.Max(1.0 / 304.8, length / 100)) continue;
            pairs.Add(Tuple.Create(i, j, Math.Min(size[i], size[j])));
        }
    if (pairs.Count == 0)
    {
        int unread = facing.Count(f => f == null);
        return Tuple.Create(-1, -1, string.Format("no two of its {0} {1} ends face opposite ways on one line, so a "
            + "straight run cannot go through it{2}", at.Count, kind,
            unread == 0 ? "" : " (Revit would not say which way " + unread + " of them face)"));
    }
    double largest = pairs.Max(p => p.Item3);
    var tied = pairs.Where(p => p.Item3 > largest - 0.5 / 304.8).ToList();
    if (tied.Count > 1)
    {
        var linked = tied.Where(p => linkedTo[p.Item1] == p.Item2 || linkedTo[p.Item2] == p.Item1).ToList();
        if (linked.Count != 1)
            return Tuple.Create(-1, -1, string.Format("{0} pairs of its {1} {2} ends face opposite ways on one line at "
                + "the same size (a cross-like part), and the family links {3} of them, so nothing says which pair "
                + "the run goes through", tied.Count, at.Count, kind, linked.Count == 0 ? "none" : "more than one"));
        tied = linked;
    }
    return Tuple.Create(tied[0].Item1, tied[0].Item2, (string)null);
};
// ---- RUN ALONE: end

// The free ends of the run's own kind on a part, as plain values: id, place,
// facing, size, size in words, and the id of the end the family links it to.
Func<Element, Domain, List<Tuple<int, double[], double[], double, string, int>>> endsOf = (part, wanted) =>
{
    var ends = new List<Tuple<int, double[], double[], double, string, int>>();
    foreach (var c in freeConnectorsOf(part))
    {
        double[] at;
        try
        {
            if (c.Domain != wanted) continue;
            at = new[] { c.Origin.X, c.Origin.Y, c.Origin.Z };
        }
        catch { continue; }
        double[] facing = null;
        try
        {
            var way = c.CoordinateSystem.BasisZ.Normalize();
            facing = new[] { way.X, way.Y, way.Z };
        }
        catch { }
        double size = 0;
        try
        {
            size = c.Shape == ConnectorProfileType.Round ? Math.Sqrt(Math.PI) * c.Radius : Math.Sqrt(c.Width * c.Height);
        }
        catch { }
        int linked = -1;
        try
        {
            var info = c.GetMEPConnectorInfo();
            if (info != null && info.LinkedConnector != null) linked = info.LinkedConnector.Id;
        }
        catch { }
        ends.Add(Tuple.Create(c.Id, at, facing, size, sizeText(c), linked));
    }
    return ends;
};
Func<string, List<Tuple<int, double[], double[], double, string, int>>, Tuple<int, int, string>> pairOf = (kind, ends) =>
    throughPair(kind, ends.Select(e => e.Item2).ToList(), ends.Select(e => e.Item3).ToList(),
        ends.Select(e => e.Item4).ToList(), ends.Select(e => ends.FindIndex(o => o.Item1 == e.Item6)).ToList());

// Version 6: which way the accessory's flow points, read once from a placement
// that is taken back at once. Vertical means less than 1 in 100 off plumb.
Func<XYZ, bool> isVertical = direction =>
    direction.GetLength() > 1e-9
    && new XYZ(direction.X, direction.Y, 0).GetLength() < 0.01 * direction.GetLength();
bool trialDone = false;
// The trial's ends, by kind; none until it has been placed. A lambda, because a
// list at this level would be printed in the reply as if it were an answer.
Func<bool, List<Tuple<int, double[], double[], double, string, int>>> sampleEndsOf = forDuct => null;
string trialRefused = null;
Action<XYZ> tryPlacing = at =>
{
    trialDone = true;
    SubTransaction trial = null;
    try { trial = new SubTransaction(doc); trial.Start(); }
    catch { return; }
    try
    {
        // VERSION 7 (2026-12-27, row 5b-2486): the type is made ready inside the
        // trial, and taken back with it - and again inside the step that places
        // the accessory. Until version 6 it was done first of all, so a call that
        // refused every run still changed the project.
        if (!accessorySymbol.IsActive) { accessorySymbol.Activate(); doc.Regenerate(); }
        var sample = doc.Create.NewFamilyInstance(at, accessorySymbol, StructuralType.NonStructural);
        if (sample == null) trialRefused = "Revit returned nothing";
        else
        {
            doc.Regenerate();
            // Both kinds, as plain values: the call may hold ducts and pipes.
            var ductEnds = endsOf(sample, Domain.DomainHvac);
            var pipeEnds = endsOf(sample, Domain.DomainPiping);
            sampleEndsOf = forDuct => forDuct ? ductEnds : pipeEnds;
        }
    }
    catch (Exception ex) { trialRefused = ex.Message; }
    finally { try { if (trial.HasStarted() && !trial.HasEnded()) trial.RollBack(); } catch { } }
};

// Version 10: where to put one, in order: the run handed in and, by point, the
// point's number and its place on that run's line.
Func<List<Tuple<Element, int, XYZ>>> placesAsked = null;
// The piece of that run that holds the place now, and the place on that piece's
// line, or null; and a piece a cut made.
Func<ElementId, XYZ, Tuple<MEPCurve, XYZ>> pieceAt = null;
Action<ElementId, ElementId> pieceMade = null;
// Every line said from now on is about this place.
Action<string> nowAt = null;
Action noPointOn = () => { };       // the runs handed in that no point is on, said last
Func<int, string> pointSaid = number => string.Format("point {0} ({1:0.#}, {2:0.#}, {3:0.#} mm)", number,
    points[number - 1].X * 304.8, points[number - 1].Y * 304.8, points[number - 1].Z * 304.8);
{
    const double nearMm = 5;
    // The nearest place on a run's line, how far it is, and how far that place is
    // from the nearer end. Every duct and pipe is straight.
    Func<Element, XYZ, Tuple<XYZ, double, double>> nearestOn = (run, at) =>
    {
        var where = run.Location as LocationCurve;
        if (where == null || where.Curve == null) return null;
        XYZ from = where.Curve.GetEndPoint(0), to = where.Curve.GetEndPoint(1);
        double length = from.DistanceTo(to);
        if (length < 1e-9) return null;
        var way = (to - from).Normalize();
        double t = Math.Max(0, Math.Min(length, (at - from).DotProduct(way)));
        var spot = from + way * t;
        return Tuple.Create(spot, spot.DistanceTo(at), Math.Min(t, length - t));
    };
    var pieces = new Dictionary<ElementId, List<ElementId>>();

    placesAsked = () =>
    {
        var asked = new List<Tuple<Element, int, XYZ>>();
        var given = elements.Where(each => each != null).ToList();
        bool byPoint = points != null && points.Count > 0, byPart = !double.IsNaN(positionAlong);
        var runs = given.Where(each => (each is Duct || each is Pipe) && each.Location is LocationCurve)
            .GroupBy(each => each.Id).Select(same => same.First()).ToList();

        string wrong = null;
        if (byPoint && byPart)
            wrong = "positionAlong and points were both given, and they are two ways to say where, so NOTHING WAS PLACED. "
                + "Give points to put one at each of them, or positionAlong to put one that far along each run";
        else if (!byPoint && !byPart)
            wrong = "nothing says where, so NOTHING WAS PLACED. Give positionAlong (0 to 1, 0.5 is the middle) to put one on "
                + "each run, or points (x,y,z in mm, a semicolon between two) to put one at each of them";
        else if (given.Count > 0 && runs.Count == 0)
            wrong = string.Join(", ", given.GroupBy(each => each.Category == null ? "element(s) of no category" : each.Category.Name)
                .OrderByDescending(kind => kind.Count()).Select(kind => kind.Count() + " " + kind.Key))
                + " and no straight duct or pipe was handed in, so NOTHING WAS PLACED";
        if (wrong != null)
        {
            foreach (var each in given)
            {
                refused.Add(each.Id);
                if (!runs.Any(run => run.Id == each.Id)) notARun.Add(each.Id);
            }
            refusedWhy.Add(wrong);
            return asked;
        }

        if (!byPoint) return given.Select(each => Tuple.Create(each, 0, (XYZ)null)).ToList();

        foreach (var each in given) if (!runs.Any(run => run.Id == each.Id)) notARun.Add(each.Id);
        foreach (var run in runs) pieces[run.Id] = new List<ElementId> { run.Id };
        for (int number = 1; number <= points.Count; number++)
        {
            // The nearest line; of two as near, the one it is further from the end of.
            var best = runs.Select(run => new { run, near = nearestOn(run, points[number - 1]) }).Where(each => each.near != null)
                .OrderBy(each => Math.Round(each.near.Item2 * 304.8, 1)).ThenByDescending(each => each.near.Item3).FirstOrDefault();
            string no = null;
            if (best == null) no = "Revit gives no line for any run handed in";
            else if (best.near.Item2 * 304.8 > nearMm)
                no = string.Format("it lies on none of the runs handed in - the nearest is run {0}, its middle line {1:0.#} mm away, "
                    + "and {2:0} mm is the most that is taken as on it", best.run.Id, best.near.Item2 * 304.8, nearMm);
            else
            {
                var same = asked.FirstOrDefault(other => other.Item1.Id == best.run.Id && other.Item3.DistanceTo(best.near.Item1) * 304.8 <= nearMm);
                if (same != null) no = string.Format("it is the same place on run {0} as point {1}, and one goes there", best.run.Id, same.Item2);
            }
            if (no == null) { asked.Add(Tuple.Create(best.run, number, best.near.Item1)); continue; }
            // A point has no id: the run nearest to it stands for it in `refused`.
            refused.Add((best == null ? runs[0] : best.run).Id);
            refusedWhy.Add(pointSaid(number) + ": " + no + ". Nothing was placed for it");
        }
        var without = runs.Where(run => !asked.Any(each => each.Item1.Id == run.Id)).Select(run => run.Id.ToString()).ToList();
        if (without.Count > 0) noPointOn = () => atPoints.Add(string.Format("no point lies on {0} of the {1} run(s) handed in, "
            + "left as they are: {2}", without.Count, runs.Count, string.Join(", ", without)));
        return asked;
    };

    pieceAt = (handedIn, at) =>
    {
        // At least 1 mm from both ends: at an end there is nothing to cut, and a
        // place inside an accessory put in before is on no piece at all. How far off the
        // piece it is does not count here: an accessory stands level on a sloped run, so
        // the pieces beside it lie a little off the line they were cut from.
        return pieces[handedIn].Select(id => doc.GetElement(id) as MEPCurve).Where(piece => piece != null)
            .Select(piece => new { piece, near = nearestOn(piece, at) })
            .Where(each => each.near != null && each.near.Item3 * 304.8 >= 1)
            .OrderBy(each => each.near.Item2).Select(each => Tuple.Create(each.piece, each.near.Item1)).FirstOrDefault();
    };
    pieceMade = (handedIn, made) =>
    {
        List<ElementId> known;
        if (pieces.TryGetValue(handedIn, out known)) known.Add(made);
    };

    var said = new[] { refusedWhy, notTurned, notSized, notTrimmed, notJoined };
    var before = new int[said.Length];
    var label = "";
    nowAt = next =>
    {
        for (int k = 0; k < said.Length; k++)
        {
            for (int i = before[k]; i < said[k].Count; i++) said[k][i] = label + said[k][i];
            before[k] = said[k].Count;
        }
        label = next;
    };
}

foreach (var place in placesAsked())
{
    var element = place.Item1;
    nowAt(place.Item3 == null ? "" : pointSaid(place.Item2) + ", ");
    var run = element as MEPCurve;
    if (run == null || accessorySymbol == null)
    {
        if (element != null) notARun.Add(element.Id);
        continue;
    }
    XYZ spot = null;
    if (place.Item3 != null)
    {
        var piece = pieceAt(element.Id, place.Item3);
        if (piece != null) { run = piece.Item1; spot = piece.Item2; }
        if (piece == null)
        {
            refused.Add(element.Id);
            refusedWhy.Add(string.Format("run {0}: there is no length of it to cut at that place - it is an end of the run, or "
                + "an accessory this call put in before stands there. Nothing was placed for it", element.Id));
            continue;
        }
    }

    var location = run.Location as LocationCurve;
    Curve line = location != null ? location.Curve : null;
    if (line == null) { notARun.Add(run.Id); continue; }

    XYZ point;
    try { point = spot ?? line.Evaluate(along, true); }
    catch
    {
        refused.Add(run.Id);
        refusedWhy.Add(string.Format("run {0}: Revit would not give the point {1:0.##} of the way along it - "
            + "left as it was", run.Id, along));
        continue;
    }

    var runId = run.Id;
    bool isDuct = run is Duct;
    bool isPipe = run is Pipe;
    if (!isDuct && !isPipe) { notARun.Add(run.Id); continue; }

    // A RUN IN A GROUP IS NOT CUT (version 11, row 5b-3054), as SPLIT_MEP_RUN has it.
    if (run.GroupId != null && run.GroupId != ElementId.InvalidElementId)
    {
        var itsGroup = doc.GetElement(run.GroupId);
        refused.Add(runId);
        refusedWhy.Add(string.Format("run {0}: this {1} was not cut, and nothing on it was changed: it is in the group '{2}' (id {3}), "
            + "and a cut from outside changes this copy of the group alone. Put the accessory in by hand in Edit Group in Revit, or "
            + "Ungroup it first and ask again", runId, isDuct ? "duct" : "pipe", itsGroup == null ? "(name not read)" : itsGroup.Name,
            run.GroupId));
        continue;
    }

    // Version 3: a tap (a takeoff) on the run - a joined connector that is not
    // one of the run's two ends. Revit will not keep a tap on a split run and
    // refuses the whole job at the end, so the run is left as it is.
    ElementId tapId = null;
    try
    {
        foreach (Connector connector in run.ConnectorManager.Connectors)
        {
            if (connector == null) continue;
            if (connector.ConnectorType == ConnectorType.End
                || connector.ConnectorType == ConnectorType.BlankEnd) continue;
            foreach (Connector reference in connector.AllRefs)
            {
                if (reference == null || reference.Owner == null) continue;
                if (reference.Owner.Id == run.Id) continue;
                if (reference.Owner is MEPSystem) continue;
                tapId = reference.Owner.Id;
                break;
            }
            if (tapId != null) break;
        }
    }
    catch { }
    if (tapId != null)
    {
        refused.Add(runId);
        refusedWhy.Add(string.Format("run {0}: element {1} is a tap (a takeoff) on it, and Revit will not keep "
            + "a tap on a split {2} - left as it was; put the accessory where no tap is", runId, tapId,
            isDuct ? "duct" : "pipe"));
        continue;
    }

    // Version 6: asked before the cut, so a run it cannot go into stays whole.
    if (!trialDone) tryPlacing(point);
    if (trialRefused != null)
    {
        refused.Add(runId);
        refusedWhy.Add(string.Format("run {0}: Revit would not place '{1}' - {2}; the run was not cut", runId,
            accessorySymbol.Name, trialRefused));
        continue;
    }
    // Version 8: the two ends the run goes through, and refused here without them.
    var kind = isDuct ? "duct" : "pipe";
    var runDomain = isDuct ? Domain.DomainHvac : Domain.DomainPiping;
    var sampleEnds = sampleEndsOf(isDuct);
    bool flowKnown = false, flowVertical = false;
    if (sampleEnds != null)
    {
        var through = pairOf(kind, sampleEnds);
        if (through.Item3 != null)
        {
            refused.Add(runId);
            refusedWhy.Add(string.Format("run {0}: '{1}' does not go into a {2}: {3}. The run was not cut; use a type "
                + "with two ends in line, or place this one by hand in Revit", runId, accessorySymbol.Name, kind,
                through.Item3));
            continue;
        }
        double[] one = sampleEnds[through.Item1].Item2, two = sampleEnds[through.Item2].Item2;
        var axis = new XYZ(two[0] - one[0], two[1] - one[1], two[2] - one[2]);
        flowKnown = axis.GetLength() > 1e-9;
        flowVertical = isVertical(axis);
    }
    bool runVertical = false, runRead = false;
    try { runVertical = isVertical(line.GetEndPoint(1) - line.GetEndPoint(0)); runRead = true; } catch { }
    if (flowKnown && runRead && flowVertical != runVertical)
    {
        refused.Add(runId);
        refusedWhy.Add(string.Format(flowVertical
            ? "run {0}: '{1}' has its two ends one above the other - its flow is VERTICAL - and this run is not "
              + "vertical, so it would stand upright with both ends open. The run was not cut; use a type whose "
              + "ends face along the run, or put this one on a riser"
            : "run {0}: this run is VERTICAL and '{1}' has its two ends side by side, so it would lie across the "
              + "riser with both ends open. The run was not cut; use a type whose ends are one above the other, "
              + "or place it by hand in Revit", runId, accessorySymbol.Name));
        continue;
    }

    // Version 4: the run's own end size, saved as plain values before the cut -
    // the cut can hand that end to the other half, so the connector itself is
    // not kept across it (PR #2066 review).
    bool haveRunSize = false;
    ConnectorProfileType runShape = ConnectorProfileType.Invalid;
    double runRadius = 0, runWidth = 0, runHeight = 0;
    string runSize = "?";
    try
    {
        foreach (Connector connector in run.ConnectorManager.Connectors)
        {
            if (connector == null || connector.ConnectorType != ConnectorType.End) continue;
            runShape = connector.Shape;
            if (runShape == ConnectorProfileType.Round) runRadius = connector.Radius;
            else { runWidth = connector.Width; runHeight = connector.Height; }
            runSize = sizeText(connector);
            haveRunSize = true;
            break;
        }
    }
    catch { haveRunSize = false; }

    // Version 9: read before the cut, like the size.
    var level = levelFor(run, point.Z);

    // Version 3: this run's cut, placement and turn are one step of their own,
    // so a half that would turn round can be taken back before anything is
    // joined (row 5b-2164).
    SubTransaction step = null;
    try { step = new SubTransaction(doc); step.Start(); }
    catch { step = null; }
    if (step == null)
    {
        refused.Add(runId);
        refusedWhy.Add(string.Format("run {0}: Revit would not open a step of its own for it, so it was not cut "
            + "- left as it was", runId));
        continue;
    }
    bool takeBack = false;
    ElementId cutOff = null;        // version 10: the piece this cut made
    int turnedBefore = notTurned.Count, trimmedBefore = notTrimmed.Count;
    try
    {
        // The break. Ducts and pipes have separate utilities and no shared call.
        ElementId otherHalfId = ElementId.InvalidElementId;
        try
        {
            // Ducts and pipes break through their own utility - there is no
            // shared call, and each namespace is already in scope for a fragment.
            otherHalfId = isDuct
                ? MechanicalUtils.BreakCurve(doc, runId, point)
                : PlumbingUtils.BreakCurve(doc, runId, point);
        }
        catch (Exception ex)
        {
            refused.Add(run.Id);
            refusedWhy.Add(string.Format("run {0}: Revit would not cut it - {1}", runId, ex.Message));
            continue;
        }

        if (otherHalfId == ElementId.InvalidElementId)
        {
            refused.Add(run.Id);
            refusedWhy.Add(string.Format("run {0}: Revit did not cut it - left as it was", runId));
            continue;
        }

        cutOff = otherHalfId;

        // Re-fetched by id: the original id now belongs to the SECOND half.
        var halfOne = doc.GetElement(runId);
        var halfTwo = doc.GetElement(otherHalfId);

        if (halfOne == null || halfTwo == null)
        {
            leftSevered.Add(runId);
            continue;
        }

        // Outside the catch, so a model Revit cannot work out again stops the call.
        if (!accessorySymbol.IsActive) { accessorySymbol.Activate(); doc.Regenerate(); }

        FamilyInstance accessory = null;

        // Version 9: on its level first. A rebuild Revit cannot do is not caught
        // here either: it takes this back and stops the call.
        string noLevel = level.Item1 == null ? level.Item2 : null;
        if (level.Item1 != null)
        {
            SubTransaction leveled = null;
            try { leveled = new SubTransaction(doc); leveled.Start(); }
            catch { leveled = null; noLevel = "Revit would not open a step of its own to place it on a level"; }
            if (leveled != null)
            {
                bool stands = false;
                try
                {
                    try
                    {
                        accessory = doc.Create.NewFamilyInstance(
                            new XYZ(point.X, point.Y, point.Z - level.Item1.ProjectElevation),
                            accessorySymbol, level.Item1, StructuralType.NonStructural);
                        if (accessory == null) noLevel = "Revit placed nothing on " + level.Item1.Name;
                    }
                    catch (Exception ex) { noLevel = "Revit would not place it on " + level.Item1.Name + " - " + ex.Message.TrimEnd('.', ' '); }
                    if (accessory != null)
                    {
                        const double hair = 0.1 / 304.8;
                        doc.Regenerate();
                        // Its INSERTION point, which version 8 put on the run. A family whose
                        // origin planes were moved has its transform's origin elsewhere - 852 mm
                        // on one seen on Revit 2024 - so that is read only where there is no point.
                        Func<XYZ> standsAt = () =>
                        {
                            var at = accessory.Location as LocationPoint;
                            return at == null ? accessory.GetTransform().Origin : at.Point;
                        };
                        var off = point - standsAt();
                        if (off.GetLength() > hair)
                        {
                            try { ElementTransformUtils.MoveElement(doc, accessory.Id, off); }
                            catch { }
                            doc.Regenerate();
                            off = point - standsAt();
                        }
                        stands = off.GetLength() <= hair;
                        if (!stands) noLevel = string.Format("placed on {0} it stands {1:0.#} mm off the run and would not move there",
                            level.Item1.Name, off.GetLength() * 304.8);
                    }
                }
                finally
                {
                    if (leveled.HasStarted() && !leveled.HasEnded())
                    {
                        if (stands) leveled.Commit();
                        else leveled.RollBack();
                    }
                    if (!stands) accessory = null;
                }
            }
        }

        if (accessory == null)
        {
            try
            {
                accessory = doc.Create.NewFamilyInstance(
                    point, accessorySymbol, StructuralType.NonStructural);
            }
            catch { }
        }

        if (accessory == null)
        {
            // The run is in two pieces and nothing bridges them. Reported with the
            // ids, never swallowed.
            leftSevered.Add(runId);
            leftSevered.Add(otherHalfId);
            continue;
        }

        doc.Regenerate();

        // Version 8: the two ends the run goes through, on this one. Held by id -
        // sizing and turning move them - and worked out again should an id be gone.
        var pairIds = new HashSet<int>();
        string noPair = null;
        Action findPair = () =>
        {
            var ends = endsOf(accessory, runDomain);
            var through = pairOf(kind, ends);
            noPair = through.Item3;
            pairIds.Clear();
            if (noPair != null) return;
            pairIds.Add(ends[through.Item1].Item1);
            pairIds.Add(ends[through.Item2].Item1);
        };
        Func<List<Connector>> pairNow = () =>
        {
            var two = freeConnectorsOf(accessory).Where(c => pairIds.Contains(c.Id)).ToList();
            if (two.Count == 2) return two;
            findPair();
            return freeConnectorsOf(accessory).Where(c => pairIds.Contains(c.Id)).ToList();
        };
        findPair();
        var accessoryEnds = pairNow();
        if (accessoryEnds.Count != 2)
        {
            takeBack = true;
            refused.Add(runId);
            refusedWhy.Add(string.Format("run {0}: '{1}' does not go into a {2}: {3} - the run was put back as it was",
                runId, accessorySymbol.Name, kind, noPair ?? "its two ends could not be read once it was placed"));
            continue;
        }

        // Version 4: the accessory takes the run's size before it is turned or
        // joined, so Revit has no reason to put a transition or a reducer in.
        // Version 8: what is said about it waits until the joints are read back.
        string sizeNote = null;
        if (!haveRunSize)
        {
            sizeNote = "Revit gave no end of the run to read its size from, so the accessory was left at its own size";
        }
        else
        {
            bool shapeDiffers = false;
            foreach (var end in accessoryEnds)
            {
                try { if (end.Shape != runShape) shapeDiffers = true; } catch { shapeDiffers = true; }
            }
            bool allSame = true;
            foreach (var end in accessoryEnds)
                if (!sameSize(end, runShape, runRadius, runWidth, runHeight)) allSame = false;

            if (shapeDiffers)
            {
                sizeNote = string.Format("the run is {0} ({1}) and the accessory's ends are {2} - a different shape, "
                    + "so it was left at its own size ({3})", runShape, runSize, accessoryEnds[0].Shape,
                    string.Join(" and ", accessoryEnds.Select(sizeText).Distinct()));
            }
            else if (!allSame)
            {
                string before = string.Join(" and ", accessoryEnds.Select(sizeText).Distinct());
                // A type parameter that changes would resize every accessory of
                // that type in the model: read them all before, compare after.
                var typeBefore = new Dictionary<string, string>();
                bool typeRead = true;
                try
                {
                    foreach (Parameter p in accessorySymbol.Parameters)
                    {
                        if (p == null || p.Definition == null) continue;
                        string key = p.Definition.Name + "#" + p.Id;
                        if (!typeBefore.ContainsKey(key)) typeBefore[key] = rawValue(p);
                    }
                }
                catch { typeRead = false; }

                SubTransaction sizing = null;
                try { sizing = new SubTransaction(doc); sizing.Start(); } catch { sizing = null; }
                string why = null;
                if (!typeRead)
                {
                    why = "Revit would not let its type's values be read first, so a change to the type could "
                        + "not be ruled out";
                    try { if (sizing != null && sizing.HasStarted() && !sizing.HasEnded()) sizing.RollBack(); } catch { }
                }
                else if (sizing == null)
                {
                    why = "Revit would not open a step of its own to size it";
                }
                else
                {
                    try
                    {
                        // One end is enough: Revit drives the parameter that end is
                        // linked to, and every end linked to it follows. Any end
                        // still wrong afterwards is set too, then checked.
                        foreach (var end in accessoryEnds)
                        {
                            if (sameSize(end, runShape, runRadius, runWidth, runHeight)) continue;
                            if (runShape == ConnectorProfileType.Round) end.Radius = runRadius;
                            else { end.Width = runWidth; end.Height = runHeight; }
                            doc.Regenerate();
                        }
                    }
                    catch (Exception ex) { why = "Revit refused the size - " + ex.Message; }

                    if (why == null)
                    {
                        try
                        {
                            foreach (Parameter p in accessorySymbol.Parameters)
                            {
                                if (p == null || p.Definition == null) continue;
                                string key = p.Definition.Name + "#" + p.Id;
                                string now = rawValue(p);
                                string was;
                                if (typeBefore.TryGetValue(key, out was) && was != now)
                                {
                                    why = string.Format("its size is the TYPE parameter '{0}' of {1} - changing it "
                                        + "would resize every accessory of that type in the model, so it was not",
                                        p.Definition.Name, accessorySymbol.Name);
                                    break;
                                }
                            }
                        }
                        catch
                        {
                            why = "Revit would not let its type's values be read back, so a change to the type "
                                + "could not be ruled out";
                        }
                    }

                    if (why == null)
                    {
                        foreach (var end in pairNow())
                        {
                            if (!sameSize(end, runShape, runRadius, runWidth, runHeight))
                            {
                                why = string.Format("an end stayed at {0} after the size was set - the family's size "
                                    + "is fixed, a formula, or not linked to that end", sizeText(end));
                                break;
                            }
                        }
                    }

                    try
                    {
                        if (sizing.HasStarted() && !sizing.HasEnded())
                        {
                            if (why == null) sizing.Commit();
                            else sizing.RollBack();
                        }
                    }
                    catch { }
                }

                if (why != null)
                    sizeNote = string.Format("the accessory was left at its own size ({0}), the run is {1}: {2}",
                        before, runSize, why);
                try { doc.Regenerate(); }
                catch (Exception ex)
                {
                    // Revit wants the step rolled back after a failed
                    // regeneration (PR #2066 review): the run is put back whole.
                    takeBack = true;
                    refused.Add(runId);
                    refusedWhy.Add(string.Format("run {0}: Revit could not rebuild the model after sizing the accessory "
                        + "- {1}; left as it was", runId, ex.Message));
                    continue;
                }
                accessoryEnds = pairNow();
            }
        }

        // Turn the accessory in plan until the line through its two ends is
        // parallel to the run. Either way along the line will do: the ends are
        // then paired by side, below.
        XYZ runDirection = null;
        try { runDirection = (line.GetEndPoint(1) - line.GetEndPoint(0)).Normalize(); } catch { }
        if (runDirection != null && accessoryEnds.Count != 2)
            notTurned.Add(string.Format("run {0}: the accessory's two ends could not be read after it was sized - not "
                + "turned", runId));
        if (runDirection != null && accessoryEnds.Count == 2)
        {
            var runFlat = new XYZ(runDirection.X, runDirection.Y, 0);
            XYZ axis = null;
            try { axis = accessoryEnds[1].Origin - accessoryEnds[0].Origin; } catch { }
            var axisFlat = axis == null ? null : new XYZ(axis.X, axis.Y, 0);
            if (runFlat.GetLength() < 1e-6 || axisFlat == null || axisFlat.GetLength() < 1e-6)
            {
                notTurned.Add(string.Format("run {0}: vertical - the accessory was not turned about it; "
                    + "check which way its handle faces", runId));
            }
            else
            {
                var angle = Math.Atan2(runFlat.Y, runFlat.X) - Math.Atan2(axisFlat.Y, axisFlat.X);
                if (Math.Abs(Math.Sin(angle)) > 1e-6)
                {
                    try
                    {
                        ElementTransformUtils.RotateElement(doc, accessory.Id,
                            Line.CreateBound(point, point + XYZ.BasisZ), angle);
                        doc.Regenerate();
                        accessoryEnds = pairNow();
                    }
                    catch (Exception ex)
                    {
                        notTurned.Add(string.Format("run {0}: Revit would not turn the accessory - {1}",
                            runId, ex.Message));
                    }
                }
            }
        }

        // Pair each half's end AT THE CUT with the accessory end on that half's
        // side - and, version 3, before joining anything, check that the join
        // would not turn the half round.
        var cutEnds = new List<Connector>();
        var pairedEnds = new List<Connector>();
        var cutHalves = new List<Element>();
        var unpaired = new List<Connector>(accessoryEnds);
        string turnsRound = null;
        double shortest = 0;
        try { shortest = doc.Application.ShortCurveTolerance; } catch { }

        foreach (var half in new Element[] { halfOne, halfTwo })
        {
            // The half's end AT THE CUT - on a lone run its far end is free too,
            // and is never the one to join.
            Connector cutEnd = null;
            double cutDistance = double.MaxValue;
            foreach (var halfEnd in freeConnectorsOf(half))
            {
                double distance;
                try { distance = halfEnd.Origin.DistanceTo(point); }
                catch { continue; }
                if (distance < cutDistance) { cutDistance = distance; cutEnd = halfEnd; }
            }
            if (cutEnd == null) continue;

            // Which side of the cut this half lies on: from the cut towards the
            // middle of the half.
            Curve halfCurve = null;
            XYZ side = null;
            try
            {
                halfCurve = ((LocationCurve)half.Location).Curve;
                side = halfCurve.Evaluate(0.5, true) - point;
            }
            catch { }
            if (side == null || side.GetLength() < 1e-9) continue;

            // The accessory end lying furthest along that side.
            Connector sameSide = null;
            double best = 0;
            foreach (var accessoryEnd in unpaired)
            {
                double along2;
                try { along2 = (accessoryEnd.Origin - point).DotProduct(side.Normalize()); }
                catch { continue; }
                if (along2 > best) { best = along2; sameSide = accessoryEnd; }
            }
            if (sameSide == null) continue;
            unpaired.Remove(sameSide);

            // Would the join turn this half round? Its far end stays; its end at
            // the cut moves back to the accessory's end. What is left of the half
            // is measured from the far end towards the cut.
            try
            {
                XYZ a = halfCurve.GetEndPoint(0), b = halfCurve.GetEndPoint(1);
                XYZ far = a.DistanceTo(point) >= b.DistanceTo(point) ? a : b;
                XYZ toCut = point - far;
                if (toCut.GetLength() > 1e-9)
                {
                    double left = (sameSide.Origin - far).DotProduct(toCut.Normalize());
                    if (left <= shortest && turnsRound == null)
                        turnsRound = string.Format("run {0}: the half {1} is {2:0} mm from its far end to the cut, and "
                            + "the accessory's end reaches {3:0} mm past the cut on that side, so joining it would turn "
                            + "the half round (Revit's \"opposite direction\") - left as it was; a longer run, or "
                            + "a place (positionAlong, or the point) nearer the middle, leaves room",
                            runId, half.Id, toCut.GetLength() * 304.8,
                            (sameSide.Origin - point).DotProduct(side.Normalize()) * 304.8);
                }
            }
            catch { }

            cutEnds.Add(cutEnd);
            pairedEnds.Add(sameSide);
            cutHalves.Add(half);
        }

        if (turnsRound != null)
        {
            // Nothing has been joined yet: rolling this run's step back leaves it
            // whole, with its own id, and no accessory.
            takeBack = true;
            refused.Add(runId);
            refusedWhy.Add(turnsRound);
            continue;
        }

        // Version 4: pull each half's end at the cut back to the accessory end
        // it is about to be joined to, so the duct stops at the accessory's
        // face instead of running on into it. The far end stays where it is.
        for (int i = 0; i < cutHalves.Count; i++)
        {
            try
            {
                var halfLocation = (LocationCurve)cutHalves[i].Location;
                var halfLine = halfLocation.Curve as Line;
                if (halfLine == null)
                {
                    notTrimmed.Add(string.Format("run {0}: the half {1} is not straight - its end was left at the cut, "
                        + "inside the accessory", runId, cutHalves[i].Id));
                    continue;
                }
                XYZ a = halfLine.GetEndPoint(0), b = halfLine.GetEndPoint(1);
                XYZ target = pairedEnds[i].Origin;
                if (a.DistanceTo(point) <= b.DistanceTo(point))
                {
                    if (a.DistanceTo(target) > 1e-9) halfLocation.Curve = Line.CreateBound(target, b);
                }
                else
                {
                    if (b.DistanceTo(target) > 1e-9) halfLocation.Curve = Line.CreateBound(a, target);
                }
            }
            catch (Exception ex)
            {
                notTrimmed.Add(string.Format("run {0}: Revit would not move the half {1}'s end to the accessory's "
                    + "face - {2}; it was left at the cut, inside the accessory", runId, cutHalves[i].Id, ex.Message));
            }
        }
        try { doc.Regenerate(); }
        catch (Exception ex)
        {
            // Nothing is joined yet: the run is put back whole (PR #2066 review).
            takeBack = true;
            refused.Add(runId);
            refusedWhy.Add(string.Format("run {0}: Revit could not rebuild the model after moving the duct ends "
                + "to the accessory - {1}; left as it was", runId, ex.Message));
            continue;
        }

        // Version 5: the trim read back. A move Revit accepted but did not
        // carry out would leave the duct inside the accessory and say nothing.
        for (int i = 0; i < cutHalves.Count; i++)
        {
            try
            {
                XYZ target = pairedEnds[i].Origin;
                double gap = double.MaxValue;
                foreach (var c in freeConnectorsOf(cutHalves[i]))
                {
                    double d = c.Origin.DistanceTo(target);
                    if (d < gap) gap = d;
                }
                if (gap != double.MaxValue && gap * 304.8 > 1.0)
                    notTrimmed.Add(string.Format("run {0}: the half {1}'s end is {2:0} mm from the accessory's face "
                        + "after it was moved there", runId, cutHalves[i].Id, gap * 304.8));
            }
            catch { }
        }

        // Version 5: where each join is to be made, saved as a point. The
        // connectors read before the duct ends moved are NOT used for the
        // join - each one is found again, fresh, at that point (row 5b-2303).
        var joinAt = new List<XYZ>();
        for (int i = 0; i < pairedEnds.Count; i++)
        {
            XYZ at = null;
            try { at = pairedEnds[i].Origin; } catch { }
            joinAt.Add(at);
        }

        // One join, on connectors read fresh: the half's free end nearest the
        // point, and the accessory's free end nearest it. Answers null when
        // joined, or why not.
        Func<Element, XYZ, string> joinAtPoint = (half, at) =>
        {
            if (at == null) return "Revit gave no position for the accessory's end";
            Connector halfEnd = null, accessoryEnd = null;
            double halfBest = double.MaxValue, accessoryBest = double.MaxValue;
            foreach (var c in freeConnectorsOf(half))
            {
                double d; try { d = c.Origin.DistanceTo(at); } catch { continue; }
                if (d < halfBest) { halfBest = d; halfEnd = c; }
            }
            foreach (var c in freeConnectorsOf(accessory).Where(end => pairIds.Contains(end.Id)))
            {
                double d; try { d = c.Origin.DistanceTo(at); } catch { continue; }
                if (d < accessoryBest) { accessoryBest = d; accessoryEnd = c; }
            }
            if (halfEnd == null) return "the duct half had no free end left";
            if (accessoryEnd == null) return "the accessory had no free end left";
            try { halfEnd.ConnectTo(accessoryEnd); }
            catch (Exception ex) { return "Revit refused the join - " + ex.Message; }
            return null;
        };

        int joins = 0;
        var failedHalves = new List<int>();
        var failedWhy = new List<string>();
        for (int i = 0; i < cutHalves.Count; i++)
        {
            var why = joinAtPoint(cutHalves[i], joinAt[i]);
            if (why == null) joins++;
            else { failedHalves.Add(i); failedWhy.Add(why); }
        }

        // Version 8: the joints read back. Is each half still joined, and is its
        // end the same size as the accessory's end it is joined to?
        var twoSizes = new List<string>();
        var jointNotes = new List<string>();
        if (joins > 0)
        {
            try { doc.Regenerate(); }
            catch (Exception ex)
            {
                takeBack = true;
                refused.Add(runId);
                refusedWhy.Add(string.Format("run {0}: Revit could not rebuild the model after joining the accessory "
                    + "- {1}; left as it was", runId, ex.Message));
                continue;
            }
            for (int i = 0; i < cutHalves.Count; i++)
            {
                if (failedHalves.Contains(i)) continue;
                try
                {
                    Connector mine = null, theirs = null;
                    var atCut = ((MEPCurve)cutHalves[i]).ConnectorManager.Connectors.Cast<Connector>()
                        .Where(c => c != null && (c.ConnectorType == ConnectorType.End))
                        .OrderBy(c => c.Origin.DistanceTo(joinAt[i])).First();
                    foreach (Connector reference in atCut.AllRefs)
                    {
                        if (reference == null || reference.Owner == null || reference.Owner.Id == cutHalves[i].Id
                            || reference.Owner is MEPSystem || reference.Owner is InsulationLiningBase) continue;
                        mine = atCut;
                        theirs = reference;
                        if (reference.Owner.Id == accessory.Id) break;
                    }
                    if (mine == null)
                    {
                        joins--;
                        failedHalves.Add(i);
                        failedWhy.Add("Revit took the join and the half still reads open");
                    }
                    else if (theirs.Owner.Id != accessory.Id)
                        jointNotes.Add(string.Format("Revit put element {0} between the half {1} and the accessory",
                            theirs.Owner.Id, cutHalves[i].Id));
                    else if (mine.Shape == ConnectorProfileType.Round
                        ? !sameSize(theirs, mine.Shape, mine.Radius, 0, 0)
                        : !sameSize(theirs, mine.Shape, 0, mine.Width, mine.Height))
                        twoSizes.Add(string.Format("the half {0} is {1} and the accessory's end it is joined to is {2}",
                            cutHalves[i].Id, sizeText(mine), sizeText(theirs)));
                }
                catch (Exception ex)
                {
                    jointNotes.Add(string.Format("the joint to the half {0} could not be read back - {1}",
                        cutHalves[i].Id, ex.Message));
                }
            }
        }
        if (twoSizes.Count > 0)
            jointNotes.Insert(0, string.Format("THE JOINT SIZES ARE NOT EQUAL: {0}. No reducer stood there when this was "
                + "read; Revit puts one in by itself at some joints after this ends, and at others never, so look at "
                + "each joint, and fit a reducer or use a type of the run's size", string.Join(", and ", twoSizes)));
        else if (sizeNote != null && joins > 0 && jointNotes.Count == 0)
            jointNotes.Add("read back, the joint sizes are equal");
        if (sizeNote != null) jointNotes.Add(sizeNote);
        if (jointNotes.Count > 0)
            notSized.Add(string.Format("run {0}: {1}", runId, string.Join("; ", jointNotes)));

        // Version 8: the other ends, one line for every accessory that has the same.
        var others = endsOf(accessory, runDomain).Where(end => !pairIds.Contains(end.Item1)).ToList();
        if (others.Count > 0)
        {
            var words = string.Format("'{0}' has {1} side port(s): {2} - beside the two ends on the run, left open for "
                + "you to connect. On ", accessorySymbol.Name, others.Count, string.Join(", ", others.Select(end => end.Item5)));
            int known = sidePorts.FindIndex(said => said.StartsWith(words, StringComparison.Ordinal));
            if (known < 0) sidePorts.Add(words + accessory.Id);
            else sidePorts[known] += ", " + accessory.Id;
        }

        for (int k = 0; k < failedHalves.Count; k++)
            notJoined.Add(string.Format("run {0}: the half {1} was not joined to the accessory - {2}", runId,
                cutHalves[failedHalves[k]].Id, failedWhy[k]));
        if (cutHalves.Count < 2)
            notJoined.Add(string.Format("run {0}: only {1} of the 2 halves had a free end at the cut to join - left "
                + "open: {2}", runId, cutHalves.Count, string.Join(", ", new Element[] { halfOne, halfTwo }
                    .Where(half => cutHalves.All(paired => paired.Id != half.Id))
                    .Select(half => half.Id.ToString()))));

        // Version 9: read off the accessory, never taken from what was asked.
        var standsOn = doc.GetElement(accessory.LevelId) as Level;
        onLevel.Add(standsOn == null
            ? string.Format("{0}: NO LEVEL - {1}. It stands on the run, and no schedule or filter by level will show it",
                accessory.Id, noLevel ?? "Revit gave it none")
            : string.Format("{0}: {1} - {2}", accessory.Id, standsOn.Name,
                level.Item1 != null && standsOn.Id == level.Item1.Id ? level.Item2 : "the level Revit gave it"));
        if (place.Item3 != null)
        {
            // How far it stands from the point given: what the point was off the run, and
            // more where an accessory put in before has moved a sloped run's piece.
            double stood = point.DistanceTo(points[place.Item2 - 1]) * 304.8;
            atPoints.Add(string.Format("{0}: accessory {1}, on run {2}, {3:0.#} mm from the point{4}", pointSaid(place.Item2),
                accessory.Id, element.Id, stood, stood <= 5.05 ? " (a point up to 5 mm off a run's middle line is taken)"
                    : " - the run lies there now, since an accessory stands level on a sloped run and moves the pieces beside it"));
        }

        if (joins == 2) placed.Add(accessory.Id);
        else
        {
            // Placed but not fully joined: the accessory exists and the system
            // does not run through it. That is a severed run with something in
            // the gap, and it has to be visible.
            placed.Add(accessory.Id);

            // Version 6 (row 5b-2253): the piece that is LOOSE, by its own id -
            // not the run's id, which one of the two halves carries.
            foreach (var half in new Element[] { halfOne, halfTwo })
            {
                int paired = cutHalves.FindIndex(each => each.Id == half.Id);
                if (paired < 0 || failedHalves.Contains(paired)) leftSevered.Add(half.Id);
            }
        }
    }
    finally
    {
        // Kept, or taken back whole - and then its turn and trim lines, which are
        // about an accessory that is no longer there, go too (version 8).
        if (takeBack)
        {
            notTurned.RemoveRange(turnedBefore, notTurned.Count - turnedBefore);
            notTrimmed.RemoveRange(trimmedBefore, notTrimmed.Count - trimmedBefore);
        }
        try
        {
            if (step.HasStarted() && !step.HasEnded())
            {
                if (takeBack) step.RollBack();
                else step.Commit();
            }
        }
        catch { }
        if (!takeBack && cutOff != null) pieceMade(element.Id, cutOff);
    }
}
nowAt("");
noPointOn();