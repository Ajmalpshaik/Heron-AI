// NOT STANDALONE. Assumes `doc`, `elements` and `toleranceMm` are in scope;
// leaves `fitted`, `created`, `summary`, `freeEnds`, `ontoOutlets`,
// `notMepCurve`, `noOpenEnd`, `gaps`, `refused`, `tapNotes`, `newPieces` and
// `findings` behind.
//
// VERSION 8 (2026-12-28, rows 5b-3098 and 5b-3099): a piece Revit put between that is
// crooked is said with its millimetres, and a tee that failed on a stub of the main names
// the toleranceMm that makes it an elbow. And a part of the run types that was never
// placed yet is switched on before the first fitting: Revit refuses a fitting of one.
//
// VERSION 7 (2026-12-28, row 5b-2328): the words of a failed joint tell a
// Routing Preferences rule set to None from one whose family is gone. Version 6
// called both "a part not loaded". Nothing else moved.
//
// VERSION 6 (2026-12-28, row 5b-2950): where the main's type has a tee and no
// takeoff, and Revit has refused the tap, the main is cut and the tee is built
// there. So is one where two runs are joined straight to each other with no
// fitting between, which is what SPLIT_MEP_RUN leaves. A tap Revit can build is
// built, as before. Ends that meet ON a main are branches of it, never joined to
// each other over it: a tap each, or a cross (row 5b-2959). A cable tray or a
// conduit has no tap, so its branch goes straight to the tee (row 5b-2960). Only
// a gap under 500 mm between two loose chains is named (row 5b-2961).
//
// VERSION 5 (2026-12-20, row 5b-2304): a branch end that touches a main's side
// face or sits inside the main, facing it, is tapped - not only one on the
// main's centreline - and that main may have both its ends joined already (see
// tapTarget). Each tap is read back on the main's side as well: joined to the
// main, the main still one piece with its ends joined as before, and the
// routing rule the tap came from named (`tapNotes`). A tap Revit refuses names
// the MAIN's Junctions rules; version 4 named the branch's.
//
// VERSION 4 (2026-12-18, rows 5b-2271 and 5b-2234, issue #1994): a fitting
// Revit will not build names the type's routing preference rule and its part,
// with the part's connectors where they can be read; a tee built but not
// joined names the likely cause. Only the words of a failure changed - what
// is built, and when, is version 3's.
//
// VERSION 3 (2026-11-01) took in PLACE_MEP_FITTING, which joined ONE joint a
// call and is DEPRECATED, merged into this card. What it did that this did
// not is carried here: two open ends that are APART are named with the gap
// ("40 mm apart") rather than only counted as free ends; a run handed in with
// no open end is named (`noOpenEnd`); and when nothing at all is fitted the
// reason is said in `refused` in that card's words - no duct or pipe, no open
// end, the gap, or a single run whose ends meet nothing. Its two-to-four rule
// is a rule about ONE JOINT here: a point where five or more ends meet fails
// the job, as it did. Its transition, built in whichever order the ends came,
// is NOT carried: the larger end goes first, the rule measured below.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16) and does not open one.
//
// MILLIMETRES TO FEET BY ARITHMETIC (D-20).
//
// EVERY JOINT IN ONE CALL. PLACE_MEP_FITTING builds one fitting per call, so a
// run drawn as straight segments needed a selection and a call for every
// joint - 45 of each for five small rooms on 2026-09-23, most of an hour for
// work whose shape was fully known the moment the ducts were drawn. Here the
// runs are handed in once and every point where two, three or four open ends
// meet gets its fitting.
//
// THE FITTING IS CHOSEN FROM THE GEOMETRY, by the same rules as
// PLACE_MEP_FITTING, which are the rules Revit follows when one duct is dragged
// onto another:
//
//   2 ends, in line, same size        union
//   2 ends, in line, different size   transition
//   2 ends, at an angle               elbow
//   3 ends                            tee    - the most nearly head-on pair is
//                                              the main, the odd one the branch
//   4 ends                            cross
//   1 end on the SIDE of another run  tap    - the main is not cut; see
//                                              tapTarget below
//                                     tee    - ONLY where the main's type has no
//                                              takeoff: the main is cut there
//   2 ends from opposite sides        2 taps - or, with no takeoff, ONE CROSS
//     of a third run                           and the main cut there
//   1 end where 2 runs are joined     tee    - the two let go of each other
//     straight, no fitting between
//
// A LONE END IS NOT A JOINT - unless it lands on the side of another run. An end with nothing meeting it - the one at a
// unit's outlet, the one sitting on a diffuser's neck - is counted in
// `freeEnds` and left alone. Joining those to equipment and terminals is
// CONNECT_OPEN_ENDS, which needs no fitting.
//
// EXCEPT WHERE THE SIZE CHANGES AT THE UNIT OR TERMINAL. An end sitting on the
// open connector of a unit, a terminal or an accessory of a DIFFERENT size
// needs a transition, and CONNECT_OPEN_ENDS builds none. So the transition is
// built here, with the duct's end passed FIRST, so it sits in the duct and
// straight on the outlet - which is how Revit itself joins a duct to a unit.
// The run is drawn from the outlet at the main's own size.
//
// NEVER A SHORT OUTLET-SIZED PIECE INSTEAD. Measured 2026-09-28 on heron ai
// bulding, Office 01, Revit 2024: the run had been drawn with a 700 mm piece
// of 850x195 out of the unit, which the 664 mm transition left 36 mm long.
// Revit's own Duct Sizing resized that piece to the main's size and deleted the
// main carrying both taps, leaving two of three diffusers on open ends. A run
// Revit had built itself, transition straight on the unit, sized cleanly.
//
// ALL OR NOTHING - ARTICLE 8. If any joint cannot be fitted, this THROWS, and
// the whole job is rolled back with every failed joint named in the message.
// Keeping forty-four fittings of forty-five leaves a run that looks finished
// and carries no air past the gap, which is the partial change Article 8
// forbids. The message is what the next attempt is built from.
//
// NOTHING IS MOVED TO CLOSE A GAP. Ends are grouped only when they already sit
// within the tolerance of one another. Ends that are apart stay apart and
// simply do not form a joint.
//
// EVERY FITTING IS READ BACK. A fitting call returning without an exception is
// not the same as the runs being joined to it, so each joint's ends are asked
// afterwards whether they are connected, and a joint whose ends say no is a
// failure like any other.

var mmPerFoot = 304.8;
var tolerance = toleranceMm / mmPerFoot;

var fitted = 0;
var created = new List<ElementId>();
string summary = null;
var freeEnds = 0;
var notMepCurve = new List<ElementId>();
// VERSION 3, from PLACE_MEP_FITTING: the runs with no open end, the gaps
// between free ends that are apart, and why nothing was fitted.
var noOpenEnd = new List<ElementId>();
var gaps = new List<string>();
string refused = null;
// VERSION 5: one line per tap built - which tap, which main, which routing
// rule it came from, and how far the branch end was moved onto the main.
var tapNotes = new List<string>();
var invariantCulture = System.Globalization.CultureInfo.InvariantCulture;

// Every open end of every run handed in, with the run it belongs to.
var ends = new List<Connector>();
var owners = new List<ElementId>();
var runs = new List<MEPCurve>();
var runCount = 0;

foreach (var element in elements)
{
    if (element == null) continue;

    var run = element as MEPCurve;
    if (run == null) { notMepCurve.Add(element.Id); continue; }
    runCount++;
    runs.Add(run);

    var manager = run.ConnectorManager;
    var openHere = 0;

    if (manager != null)
    {
        foreach (Connector connector in manager.Connectors)
        {
            if (connector == null) continue;
            if (connector.ConnectorType != ConnectorType.End) continue;
            if (connector.IsConnected) continue;

            ends.Add(connector);
            owners.Add(run.Id);
            openHere++;
        }
    }

    // A RUN WITH NO OPEN END - every connector already carrying something - has
    // nothing to join. PLACE_MEP_FITTING refused it; here it is named, because
    // in a whole layout it is a run already fitted, and another run's branch
    // may still be tapped onto its side.
    if (openHere == 0) noOpenEnd.Add(run.Id);
}

// The joints: every end within the tolerance of a group's first end, one end
// per run. Two ends of the same run never meet at a point, and letting them
// would build a fitting from a run to itself.
var taken = new bool[ends.Count];
var joints = new List<List<Connector>>();

for (var i = 0; i < ends.Count; i++)
{
    if (taken[i]) continue;
    taken[i] = true;

    var joint = new List<Connector> { ends[i] };
    var runsHere = new List<ElementId> { owners[i] };

    for (var j = i + 1; j < ends.Count; j++)
    {
        if (taken[j]) continue;
        if (runsHere.Contains(owners[j])) continue;
        if (ends[i].Origin.DistanceTo(ends[j].Origin) > tolerance) continue;

        taken[j] = true;
        joint.Add(ends[j]);
        runsHere.Add(owners[j]);
    }

    joints.Add(joint);
}

Func<XYZ, string> placeOf = p => string.Format("({0:0}, {1:0}, {2:0}) mm",
    p.X * mmPerFoot, p.Y * mmPerFoot, p.Z * mmPerFoot);

// A LONE END ON THE SIDE OF ANOTHER RUN IS A BRANCH TO TAP IN. Drawn to a
// point on another run's axis, clear of both its ends, the end gets a TAP -
// Revit's takeoff - and a tap never cuts the run it lands on. That is how a duct
// type whose routing preference is "Taps" wants its branches: the owner's
// correction on 2026-09-23 was "tap, not tee". Which tap family is built is
// the duct type's own routing preference, never chosen here. Only a straight
// run can be tapped this way.
//
// VERSION 5 (2026-12-20, row 5b-2304): AN END ON THE MAIN'S SIDE FACE, NOT ONLY
// ON ITS CENTRELINE. Until version 4 the end had to sit within the tolerance of
// the main's AXIS. On the owner's real model a round 200 branch was drawn to
// start 10 mm inside the side face of a 450x250 main whose two ends were
// already joined - the way a modeller draws a branch to a main, and the way
// Revit taps it when you drag a duct onto a main's side - and that end was
// about 215 mm off the axis, so it was a "free end" and the reply said "no
// open end ... nothing here to join". The main was never left out: a run with
// no open end was always a tap target; the axis rule was the block. Now an end
// counts when it lies INSIDE the main's cross-section, or within the tolerance
// outside its face - half the width and half the height across the main's own
// connector axes, or the radius - AND the branch FACES the main: it points
// towards the main's axis and crosses it at 41 degrees or more (a 45-degree
// tap still counts, a duct lying alongside never does). The tolerance itself is
// NOT widened: it also decides which ends meet at a joint.
//
// sideReach answers, for an end and a run: how far OUTSIDE the run's
// cross-section the end is (0 inside it), its distance off the run's axis,
// whether the branch faces the run, and whether it is clear of the run's two
// ends. Null when the run is not straight or its section cannot be read.
//
// VERSION 6: null too for a run of another trade, which no fitting joins to this
// one - a pipe end inside a duct, a conduit end on a cable tray.
Func<Element, bool> trayOrConduit = run => run is CableTray || run is Conduit;
Func<Connector, MEPCurve, double[]> sideReach = (end, candidate) =>
{
    try
    {
        if (trayOrConduit(candidate) || trayOrConduit(end.Owner))
        {
            if (candidate.GetType() != end.Owner.GetType()) return null;
        }
        else if (candidate.ConnectorManager.Connectors.Cast<Connector>()
                 .Any(c => c != null && c.ConnectorType == ConnectorType.End && c.Domain != end.Domain)) return null;

        var location = candidate.Location as LocationCurve;
        if (location == null) return null;
        var line = location.Curve as Line;
        if (line == null) return null;

        var projected = line.Project(end.Origin);
        if (projected == null) return null;
        var onAxis = projected.XYZPoint;
        var clear = onAxis.DistanceTo(line.GetEndPoint(0)) > tolerance
                 && onAxis.DistanceTo(line.GetEndPoint(1)) > tolerance;

        // The main's section, read off its own end connector - connected or
        // not, its CoordinateSystem and size are there to read. Width lies
        // along the connector's BasisX, height along its BasisY.
        Connector face = null;
        foreach (Connector c in candidate.ConnectorManager.Connectors)
        {
            if (c != null && c.ConnectorType == ConnectorType.End) { face = c; break; }
        }
        if (face == null) return null;

        var offset = end.Origin - onAxis;
        var radial = offset.GetLength();
        double outside;
        if (face.Shape == ConnectorProfileType.Round)
            outside = Math.Max(0.0, radial - face.Radius);
        else
        {
            var across = Math.Abs(offset.DotProduct(face.CoordinateSystem.BasisX)) - face.Width / 2.0;
            var up = Math.Abs(offset.DotProduct(face.CoordinateSystem.BasisY)) - face.Height / 2.0;
            outside = Math.Sqrt(Math.Pow(Math.Max(0.0, across), 2) + Math.Pow(Math.Max(0.0, up), 2));
        }

        // Facing: the branch's own outward direction at this end - towards
        // what it joins - must cross the main, and point at its axis. On the
        // axis itself (version 4's case) there is no side to point at.
        var direction = end.CoordinateSystem.BasisZ;
        var faces = Math.Abs(direction.DotProduct(line.Direction)) <= 0.75;
        if (faces && radial > tolerance)
            faces = direction.DotProduct(offset.Negate().Normalize()) >= 0.5;

        return new[] { outside, radial, faces ? 1.0 : 0.0, clear ? 1.0 : 0.0 };
    }
    catch (Exception) { return null; }
};

Func<Connector, MEPCurve> tapTarget = end =>
{
    MEPCurve best = null;
    var bestDistance = double.MaxValue;

    foreach (var candidate in runs)
    {
        if (candidate.Id == end.Owner.Id) continue;

        var reach = sideReach(end, candidate);
        if (reach == null || reach[3] < 0.5) continue;

        // Version 4's rule, unchanged: on the axis within the tolerance.
        var onAxisRule = reach[1] <= tolerance;
        // Version 5: inside the section or touching its face, and facing it.
        var onSideRule = reach[0] <= tolerance && reach[2] > 0.5;
        if (!onAxisRule && !onSideRule) continue;

        if (reach[1] < bestDistance) { bestDistance = reach[1]; best = candidate; }
    }

    return best;
};

// The open connectors of units, terminals and accessories that a lone end sits
// on - ALL of them, so the caller can refuse a guess. Fittings are left out BY
// CATEGORY: an end meeting another fitting is a run problem, not an outlet, and
// an accessory - a damper, a valve - can carry a MechanicalFitting MEP model
// just as a fitting does, so the model's class cannot tell the two apart.
// Searched in the model rather than among `elements`, because what is handed
// in is the ducts just drawn and the unit is not one of them.
var fittingCategories = new List<ElementId>
{
    new ElementId(BuiltInCategory.OST_DuctFitting),
    new ElementId(BuiltInCategory.OST_PipeFitting),
    new ElementId(BuiltInCategory.OST_CableTrayFitting),
    new ElementId(BuiltInCategory.OST_ConduitFitting),
};

Func<Connector, List<Connector>> outletsUnder = end =>
{
    var found = new List<Connector>();
    var at = end.Origin;
    var reach = new XYZ(tolerance, tolerance, tolerance);
    var near = new FilteredElementCollector(doc)
        .OfClass(typeof(FamilyInstance))
        .WherePasses(new BoundingBoxIntersectsFilter(new Outline(at - reach, at + reach)));

    foreach (var element in near)
    {
        var instance = element as FamilyInstance;
        if (instance == null || instance.MEPModel == null) continue;
        if (instance.Category != null && fittingCategories.Contains(instance.Category.Id)) continue;

        var manager = instance.MEPModel.ConnectorManager;
        if (manager == null) continue;

        foreach (Connector connector in manager.Connectors)
        {
            if (connector == null) continue;
            if (connector.ConnectorType != ConnectorType.End) continue;
            if (connector.Domain != end.Domain) continue;
            if (connector.IsConnected) continue;
            if (connector.Origin.DistanceTo(at) > tolerance) continue;
            found.Add(connector);
        }
    }

    return found;
};

// Shape before size, as below: reading Radius off a rectangular connector throws.
Func<Connector, Connector, bool> sameSizeAs = (a, b) =>
{
    if (a.Shape != b.Shape) return false;
    if (a.Shape == ConnectorProfileType.Round) return Math.Abs(a.Radius - b.Radius) < 1e-6;
    return Math.Abs(a.Width - b.Width) < 1e-6 && Math.Abs(a.Height - b.Height) < 1e-6;
};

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

// Asked before each fitting, done once: a call that fits nothing switches nothing on.
var partsReady = false;
Action readyParts = () =>
{
    if (partsReady) return;
    partsReady = true;
    switchPartsOn(runs.Select(run => run.GetTypeId()));
};

// VERSION 4 (row 5b-2271): A FAILED FITTING NAMES THE RULE'S PART. "Revit
// would not build the union - failed to insert union" came back at all 9
// joints of a run, and the cause was the pipe type's Unions rule: its part had
// no connectors, so Revit could never insert it. Revit's own message names
// neither the rule nor the part, so on a failure the run's type is read - its
// routing preference group for the fitting tried, each rule's part as
// "Family: Type" - and how many connectors of the run's kind (piping for a
// pipe, HVAC for a duct) the part has. That count is READ, never guessed:
// off a placed copy of the part in the model, or else off a trial copy placed
// at the origin and deleted at once - safe here, because a failure throws and
// the whole job is rolled back (Article 8). Where it cannot be read, the part
// is named and REPORT_FAMILY_CONNECTORS in that family is the way to see. Read
// once for each type and group, so nine failed unions read one family once.
var causeRead = new Dictionary<string, string>();
Func<FamilySymbol, Domain, int[]> connectorsOfPart = (symbol, domain) =>
{
    Func<FamilyInstance, int[]> count = instance =>
    {
        if (instance == null || instance.MEPModel == null) return new[] { 0, 0 };
        var manager = instance.MEPModel.ConnectorManager;
        if (manager == null) return new[] { 0, 0 };
        int ofDomain = 0, all = 0;
        foreach (Connector connector in manager.Connectors)
        {
            if (connector == null) continue;
            all++;
            try { if (connector.Domain == domain) ofDomain++; } catch (Exception) { }
        }
        return new[] { ofDomain, all };
    };

    try
    {
        var placed = new FilteredElementCollector(doc)
            .WherePasses(new FamilyInstanceFilter(doc, symbol.Id))
            .FirstElement() as FamilyInstance;
        if (placed != null) return count(placed);
    }
    catch (Exception) { }

    FamilyInstance trial = null;
    try
    {
        if (!symbol.IsActive) symbol.Activate();
        try
        {
            trial = doc.Create.NewFamilyInstance(XYZ.Zero, symbol, StructuralType.NonStructural);
        }
        catch (Exception)
        {
            var level = new FilteredElementCollector(doc).OfClass(typeof(Level)).FirstElement() as Level;
            if (level != null)
                trial = doc.Create.NewFamilyInstance(XYZ.Zero, symbol, level, StructuralType.NonStructural);
        }
        if (trial == null) return null;
        // Regenerated before it is counted, so a copy placed a moment ago
        // lists every connector its family has.
        doc.Regenerate();
        var counted = count(trial);
        try { doc.Delete(trial.Id); } catch (Exception) { }
        return counted;
    }
    catch (Exception)
    {
        if (trial != null) { try { doc.Delete(trial.Id); } catch (Exception) { } }
        return null;
    }
};
Func<Element, bool> withoutFittings = run =>
{
    var type = doc.GetElement(run.GetTypeId());
    var tray = type as CableTrayType;
    var conduit = type as ConduitType;
    return (tray != null && !tray.IsWithFitting) || (conduit != null && !conduit.IsWithFitting);
};
// `end` is the connector Revit was handed first - the run the type is read
// from - and `other` the end it was joined to, whose shape picks the row for a
// transition between two shapes.
Func<Connector, Connector, string, string> partCause = (end, other, kind) =>
{
    RoutingPreferenceRuleGroupType group;
    if (kind == "elbow") group = RoutingPreferenceRuleGroupType.Elbows;
    else if (kind == "union") group = RoutingPreferenceRuleGroupType.Unions;
    else if (kind == "transition")
    {
        // Revit keeps a transition between two shapes in a row of its own.
        group = RoutingPreferenceRuleGroupType.Transitions;
        try
        {
            if (other != null && end.Shape != other.Shape)
            {
                var shapes = new HashSet<ConnectorProfileType> { end.Shape, other.Shape };
                if (shapes.Contains(ConnectorProfileType.Rectangular) && shapes.Contains(ConnectorProfileType.Round))
                    group = RoutingPreferenceRuleGroupType.TransitionsRectangularToRound;
                else if (shapes.Contains(ConnectorProfileType.Rectangular) && shapes.Contains(ConnectorProfileType.Oval))
                    group = RoutingPreferenceRuleGroupType.TransitionsRectangularToOval;
                else if (shapes.Contains(ConnectorProfileType.Oval) && shapes.Contains(ConnectorProfileType.Round))
                    group = RoutingPreferenceRuleGroupType.TransitionsOvalToRound;
            }
        }
        catch (Exception) { }
    }
    else if (kind == "tee" || kind == "tap") group = RoutingPreferenceRuleGroupType.Junctions;
    else if (kind == "cross") group = RoutingPreferenceRuleGroupType.Crosses;
    else return "";
    // Junctions holds tees AND taps, and how many connectors a tap needs is not
    // settled (docs/43-building-revit-families.md - one source says 2, another
    // implies 1), so that row only flags a part with none at all.
    var needed = group == RoutingPreferenceRuleGroupType.Junctions ? 1
        : kind == "cross" ? 4 : 2;
    var neededWord = group == RoutingPreferenceRuleGroupType.Junctions
        ? "a part in that row needs at least 1"
        : "a " + kind + " needs " + needed;

    try
    {
        var run = end.Owner as MEPCurve;
        var type = run == null ? null : doc.GetElement(run.GetTypeId()) as MEPCurveType;
        if (type == null) return "";
        // VERSION 6: a cable tray or conduit type has no Routing Preferences.
        // Its fittings are named in its own type properties, one of each.
        if (trayOrConduit(run))
        {
            if (withoutFittings(run))
                return string.Format(". '{0}: {1}' is a type without fittings, so Revit makes none", type.FamilyName, type.Name);
            var its = kind == "tee" ? type.Tee : kind == "cross" ? type.Cross : kind == "elbow" ? type.Elbow
                : kind == "union" ? type.Union : kind == "transition" ? type.Transition : null;
            return its == null
                ? string.Format(". '{0}' names no {1} in its type properties, so Revit has none to insert", type.Name, kind)
                : string.Format(". '{0}' names '{1}: {2}' as its {3}", type.Name, its.FamilyName, its.Name, kind);
        }
        var key = type.Id.ToString() + "|" + group + "|" + kind;
        string known;
        if (causeRead.TryGetValue(key, out known)) return known;

        var row = group.ToString();
        var domain = end.Domain;
        var kindWord = domain == Domain.DomainPiping ? "pipe" : domain == Domain.DomainHvac ? "duct" : "";
        var said = "";
        var manager = type.RoutingPreferenceManager;
        var rules = manager == null ? 0 : manager.GetNumberOfRules(group);
        if (manager != null && rules == 0)
        {
            said = string.Format(". '{0}' has NO {1} rule in its Routing Preferences, so Revit has no part "
                + "to insert - add one (SET_ROUTING_PREFERENCE)", type.Name, row);
        }
        else if (manager != null)
        {
            var parts = new List<string>();
            var dead = new List<string>();
            var noneSet = new List<string>();
            for (var r = 0; r < rules; r++)
            {
                // SET TO NONE (version 7): no part was chosen, so none is gone.
                var partId = manager.GetRule(group, r).MEPPartId;
                if (partId == null || partId == ElementId.InvalidElementId)
                {
                    parts.Add("rule " + r + " None - no part is set");
                    noneSet.Add("rule " + r);
                    continue;
                }
                var symbol = doc.GetElement(partId) as FamilySymbol;
                if (symbol == null)
                {
                    parts.Add("rule " + r + " <a part not loaded>");
                    dead.Add("rule " + r + "'s part is not loaded in the model");
                    continue;
                }
                var label = symbol.FamilyName + ": " + symbol.Name;
                parts.Add("rule " + r + " '" + label + "'");
                if (kindWord.Length == 0) continue;
                var counted = connectorsOfPart(symbol, domain);
                if (counted != null && counted[0] < needed)
                    dead.Add(string.Format("rule {0}'s '{1}' has {2} {3} connector(s) of its {4}, and {5}",
                        r, label, counted[0], kindWord, counted[1], neededWord));
            }
            // Which rule Revit took for this size is not read - each rule's size
            // range and the order are Revit's - so a part Revit cannot insert is
            // named as the likely cause, never as the certain one. With none,
            // nothing is added: "no room" and the like are causes of their own.
            said = string.Format(". '{0}' {1} rule(s): {2}", type.Name, row, string.Join(", ", parts.ToArray()))
                + (dead.Count > 0
                    ? " - " + string.Join("; ", dead.ToArray()) + ". Revit cannot insert such a part; if it "
                      + "chose that rule for this size, that is why. Put a part with connectors in that row "
                      + "(SET_ROUTING_PREFERENCE), or add them to the family"
                    : "")
                + (noneSet.Count > 0
                    ? " - " + string.Join(", ", noneSet.ToArray()) + " set to None: at those sizes Revit inserts "
                      + "nothing; if this size is one of them, that is why. Choose a part there (SET_ROUTING_PREFERENCE)"
                    : "");
        }
        causeRead[key] = said;
        return said;
    }
    catch (Exception) { return ""; }
};

// VERSION 6 (row 5b-2950): A TEE ON A MAIN THAT IS DRAWN ALREADY. A pipe type
// can have tees in its Junctions rules and no takeoff at all - a drainage type
// is like that - and then Revit refuses every tap with "No routing preference
// for takeoff set". THE TAP STAYS FIRST, on every main: it is still what Revit
// is asked for, and a tap it builds is kept. Only a main whose type has no
// takeoff part, and has another part, is cut, and only after Revit has refused
// the tap on it. The tees are built after every other joint, because a cut main
// changes under the connectors the other joints hold.
//
// What the type can build is READ off its Junctions rules: each part's Part
// Type. A part that cannot be read counts as a takeoff, so a main is never cut
// on a guess. Item1 is the takeoffs, Item2 the other parts, Item3 their names.
var junctionsRead = new Dictionary<string, Tuple<int, int, string>>();
Func<MEPCurve, Tuple<int, int, string>> junctionsOf = run =>
{
    var typeId = run.GetTypeId();
    Tuple<int, int, string> known;
    if (junctionsRead.TryGetValue(typeId.ToString(), out known)) return known;
    int takeoffs = 0, others = 0;
    var names = new List<string>();
    try
    {
        var type = doc.GetElement(typeId) as MEPCurveType;
        if (trayOrConduit(run))
        {
            // No tap in Revit, ever: the tee its type names, or none.
            var its = type == null || withoutFittings(run) ? null : type.Tee;
            known = Tuple.Create(0, its == null ? 0 : 1, its == null ? "" : "'" + its.FamilyName + ": " + its.Name + "'");
            junctionsRead[typeId.ToString()] = known;
            return known;
        }
        var manager = type == null ? null : type.RoutingPreferenceManager;
        var count = manager == null ? 0 : manager.GetNumberOfRules(RoutingPreferenceRuleGroupType.Junctions);
        for (var r = 0; r < count; r++)
        {
            var symbol = doc.GetElement(manager.GetRule(RoutingPreferenceRuleGroupType.Junctions, r).MEPPartId) as FamilySymbol;
            if (symbol == null) continue;
            var holds = symbol.Family == null ? null : symbol.Family.get_Parameter(BuiltInParameter.FAMILY_CONTENT_PART_TYPE);
            var part = holds == null ? PartType.TapAdjustable : (PartType)holds.AsInteger();
            if (part == PartType.TapAdjustable || part == PartType.TapPerpendicular
                || part == PartType.SpudAdjustable || part == PartType.SpudPerpendicular) takeoffs++;
            else { others++; names.Add("'" + symbol.FamilyName + ": " + symbol.Name + "'"); }
        }
    }
    catch (Exception) { takeoffs++; }
    known = Tuple.Create(takeoffs, others, string.Join(", ", names.Distinct().ToArray()));
    junctionsRead[typeId.ToString()] = known;
    return known;
};
Func<MEPCurve, bool> teeAndNoTakeoff = run =>
    (run is Pipe || run is Duct) && junctionsOf(run).Item1 == 0 && junctionsOf(run).Item2 > 0;

// Has the type a cross for two branches facing each other? Its Crosses rules, a
// cross kept among its Junctions rules, or the one a tray or conduit type names.
Func<MEPCurve, bool> hasCross = run =>
{
    try
    {
        var type = doc.GetElement(run.GetTypeId()) as MEPCurveType;
        if (type == null) return false;
        if (trayOrConduit(run)) return !withoutFittings(run) && type.Cross != null;
        var manager = type.RoutingPreferenceManager;
        if (manager == null) return false;
        if (manager.GetNumberOfRules(RoutingPreferenceRuleGroupType.Crosses) > 0) return true;
        for (var r = 0; r < manager.GetNumberOfRules(RoutingPreferenceRuleGroupType.Junctions); r++)
        {
            var symbol = doc.GetElement(manager.GetRule(RoutingPreferenceRuleGroupType.Junctions, r).MEPPartId) as FamilySymbol;
            var holds = symbol == null || symbol.Family == null ? null
                : symbol.Family.get_Parameter(BuiltInParameter.FAMILY_CONTENT_PART_TYPE);
            if (holds != null && (PartType)holds.AsInteger() == PartType.Cross) return true;
        }
        return false;
    }
    catch (Exception) { return true; }   // not read: Revit is asked, and says no itself
};

Func<Element, List<Connector>> endsOf = element =>
{
    var found = new List<Connector>();
    var run = element as MEPCurve;
    if (run == null || run.ConnectorManager == null) return found;
    foreach (Connector c in run.ConnectorManager.Connectors)
        if (c != null && c.ConnectorType == ConnectorType.End) found.Add(c);
    return found;
};
// Asked of the model again each time: a connector held from before a cut is not
// to be trusted after it.
Func<ElementId, XYZ, Connector> endNear = (id, at) =>
    endsOf(doc.GetElement(id)).OrderBy(c => c.Origin.DistanceTo(at)).FirstOrDefault();

// What a connector is physically joined to. Insulation lists a connector of its
// own on the run it covers, and a system is not a joint.
Func<Connector, List<Connector>> joinedTo = end =>
{
    var found = new List<Connector>();
    foreach (Connector other in end.AllRefs)
    {
        if (other == null || other.Owner == null || other.Owner.Id == end.Owner.Id) continue;
        if (other.Owner is InsulationLiningBase || other.Owner is MEPSystem) continue;
        found.Add(other);
    }
    return found;
};

// TWO RUNS JOINED STRAIGHT TO EACH OTHER, end to end with no fitting between -
// what SPLIT_MEP_RUN leaves - with the branch end on that point. No end of
// theirs is open, so version 5 saw no joint there. Item1 and Item2 are the two
// runs, Item3 the point. Only for a type that has a tee; any other lone branch
// end is left as the free end it was. Asked without that rule (`anyType`) where
// two branch ends meet there: joining those two to each other would be wrong.
Func<Element, bool> rigidRun = run => run is Pipe || run is Duct || trayOrConduit(run);
Func<Connector, bool, Tuple<ElementId, ElementId, XYZ>> straightJointUnder = (end, anyType) =>
{
    foreach (var candidate in runs)
    {
        if (candidate.Id == end.Owner.Id || !rigidRun(candidate)) continue;
        var reach = sideReach(end, candidate);
        if (reach == null || reach[3] > 0.5 || reach[2] < 0.5) continue;
        if (reach[1] > tolerance && reach[0] > tolerance) continue;
        if (!anyType && junctionsOf(candidate).Item2 == 0) continue;
        foreach (var c in endsOf(candidate))
        {
            if (Math.Abs((end.Origin - c.Origin).DotProduct(c.CoordinateSystem.BasisZ)) > tolerance) continue;
            foreach (var other in joinedTo(c))
            {
                if (!rigidRun(other.Owner) || other.Owner.Id == end.Owner.Id) continue;
                if (other.ConnectorType != ConnectorType.End) continue;
                if (other.Origin.DistanceTo(c.Origin) > 1.0 / mmPerFoot) continue;
                if (c.CoordinateSystem.BasisZ.DotProduct(other.CoordinateSystem.BasisZ) > -0.999) continue;
                return Tuple.Create(candidate.Id, other.Owner.Id, c.Origin);
            }
        }
    }
    return null;
};

// The tees to build once everything else is: the branch, where its end is, the
// main, the second run and the point when two joined runs meet there (null when
// the main is to be cut), and what Revit said to the tap.
var teesWanted = new List<Tuple<ElementId, XYZ, ElementId, ElementId, XYZ, string>>();
// The new half of each main that is cut, and the notes `findings` gives.
var newPieces = new List<ElementId>();
var findings = new List<string>();
var teeNotes = new List<string>();

var failures = new List<string>();
var dangling = new List<Connector>();
var danglingAt = new List<XYZ>();
var ontoOutlets = 0;
var jointCount = 0;
int elbows = 0, unions = 0, transitions = 0, tees = 0, crosses = 0, taps = 0;

// VERSION 6 (row 5b-2959): ENDS THAT MEET ON A MAIN ARE BRANCHES OF THAT MAIN.
// Measured on Revit 2024: two ducts drawn to one point of a main from opposite
// sides were given a union over the main, and two rows of sprinkler arms four
// unions, with "all fitted" and no water. The ends were grouped with each other
// first, and nobody looked for the main lying through their point. So a group is
// asked first: does another run handed in pass through here, or are two joined
// straight here? Then each end goes on by itself, as the branch it is - and two
// that face each other on a type with no takeoff become a cross further down.
//
// An elbow, a union or a transition is NEVER made inside a run that does not
// end there. Where the ends are not branches of it - they lie along it, or
// inside its section and not facing it - the joint is left open and said.
var notBuilt = new List<string>();
var ofOneMain = new List<Connector>();
var toBuild = new List<List<Connector>>();
foreach (var joint in joints)
{
    if (joint.Count == 1) { toBuild.Add(joint); continue; }

    MEPCurve through = null;
    var branches = false;
    foreach (var candidate in runs)
    {
        if (branches || joint.Any(c => c.Owner.Id == candidate.Id)) continue;
        var reaches = joint.Select(c => sideReach(c, candidate)).ToList();
        if (reaches.Any(r => r == null || r[3] < 0.5 || (r[1] > tolerance && r[0] > 1e-9))) continue;
        var main = ((candidate.Location as LocationCurve).Curve as Line).Direction;
        through = candidate;
        branches = joint.Select((c, n) => Math.Abs(c.CoordinateSystem.BasisZ.DotProduct(main)) < 0.999
            && (reaches[n][1] <= tolerance || reaches[n][2] > 0.5)).All(isBranch => isBranch);
    }

    if (branches || (through == null && joint.All(c => straightJointUnder(c, true) != null)))
    {
        foreach (var c in joint) { ofOneMain.Add(c); toBuild.Add(new List<Connector> { c }); }
    }
    else if (through != null)
    {
        freeEnds += joint.Count;
        notBuilt.Add(string.Format("{0}: the ends of {1} meet inside run {2}, which does not end there, and they are not "
            + "branches into its side - so no fitting was made and they are left open. Move one of the runs",
            placeOf(joint[0].Origin), string.Join(" and ", joint.Select(c => c.Owner.Id.ToString()).ToArray()), through.Id));
    }
    else toBuild.Add(joint);
}
joints = toBuild;

foreach (var joint in joints)
{
    if (joint.Count == 1)
    {
        var target = tapTarget(joint[0]);
        if (target == null)
        {
            var outlets = outletsUnder(joint[0]);
            if (outlets.Count > 1)
            {
                // Two units or terminals overlapping at one outlet. Taking
                // whichever Revit enumerates first would build the transition
                // against a guess and report it as done.
                jointCount++;
                failures.Add(placeOf(joint[0].Origin) + ": " + outlets.Count + " open outlets meet "
                    + "this end - two units or terminals overlap there, so no transition was built "
                    + "against a guess");
                continue;
            }

            var outlet = outlets.Count == 1 ? outlets[0] : null;
            if (outlet == null || sameSizeAs(joint[0], outlet))
            {
                var straight = outlet == null ? straightJointUnder(joint[0], ofOneMain.Contains(joint[0])) : null;
                if (straight != null)
                {
                    jointCount++;
                    teesWanted.Add(Tuple.Create(joint[0].Owner.Id, joint[0].Origin, straight.Item1, straight.Item2,
                        straight.Item3, ""));
                    continue;
                }
                freeEnds++;
                // An end on NOTHING - no outlet under it, no run to tap - is
                // where a gap may be; see `gaps` below.
                if (outlet == null) { dangling.Add(joint[0]); danglingAt.Add(joint[0].Origin); }
                continue;
            }
            jointCount++;

            var ontoAt = placeOf(joint[0].Origin);
            FamilyInstance onto = null;

            // The duct's end FIRST: a transition sits on the side of the
            // connector passed first, and a unit cannot make room for it.
            readyParts();
            try { onto = doc.Create.NewTransitionFitting(joint[0], outlet); }
            catch (Exception failure)
            {
                failures.Add(ontoAt + ": Revit would not build the transition onto the outlet - " + failure.Message
                    + partCause(joint[0], outlet, "transition"));
                continue;
            }

            if (onto == null) { failures.Add(ontoAt + ": Revit returned no transition onto the outlet" + partCause(joint[0], outlet, "transition")); continue; }

            var ontoJoined = false;
            try { ontoJoined = joint[0].IsConnected && outlet.IsConnected; } catch { ontoJoined = false; }
            if (!ontoJoined)
            {
                failures.Add(ontoAt + ": the transition was built but the duct end or the outlet does not report being joined to it");
                continue;
            }

            created.Add(onto.Id);
            fitted++;
            transitions++;
            ontoOutlets++;
            continue;
        }
        jointCount++;

        var tapAt = placeOf(joint[0].Origin);
        FamilyInstance tap = null;

        // VERSION 6 (row 5b-2960): a cable tray or a conduit has no tap in Revit
        // at all ("the curve should be a duct or pipe"), so its branch goes
        // straight to the tee.
        if (trayOrConduit(target))
        {
            teesWanted.Add(Tuple.Create(joint[0].Owner.Id, joint[0].Origin, target.Id, (ElementId)null, (XYZ)null, ""));
            continue;
        }

        // VERSION 5: what the main is BEFORE the tap - its two end points and
        // how many of its ends are joined - so a tap that split the main or let
        // go of one of its joins is caught, not counted (a main joined at both
        // ends is the normal case now). And where the branch end was, so how far
        // Revit moved it onto the main's face is said.
        var targetLine = (target.Location as LocationCurve).Curve as Line;
        var mainStart = targetLine.GetEndPoint(0);
        var mainEnd = targetLine.GetEndPoint(1);
        var mainJoinedBefore = 0;
        foreach (Connector c in target.ConnectorManager.Connectors)
            if (c != null && c.ConnectorType == ConnectorType.End && c.IsConnected) mainJoinedBefore++;
        var branchRun = joint[0].Owner as MEPCurve;
        var branchWas = joint[0].Origin;
        var branchTypeId = branchRun == null ? ElementId.InvalidElementId : branchRun.GetTypeId();

        // VERSION 6: where the main's type has a tee and no takeoff, the tap is
        // tried in a step of its own, taken back when Revit refuses it.
        var mayTee = teeAndNoTakeoff(target);
        readyParts();   // outside the step that may be taken back
        SubTransaction tapTried = null;
        if (mayTee) { tapTried = new SubTransaction(doc); tapTried.Start(); }

        try { tap = doc.Create.NewTakeoffFitting(joint[0], target); }
        catch (Exception failure)
        {
            if (mayTee)
            {
                tapTried.RollBack();
                teesWanted.Add(Tuple.Create(joint[0].Owner.Id, branchWas, target.Id, (ElementId)null, (XYZ)null,
                    failure.Message));
                continue;
            }
            // The MAIN's routing preference decides the tap - it is the run
            // being tapped - so its Junctions row is the one named. Version 4
            // read the branch's.
            var mainEnd0 = (Connector)null;
            foreach (Connector c in target.ConnectorManager.Connectors) { mainEnd0 = c; break; }
            failures.Add(tapAt + ": Revit would not build the tap into " + target.Id + " - " + failure.Message
                + (mainEnd0 != null ? partCause(mainEnd0, null, "tap") : partCause(joint[0], null, "tap")));
            continue;
        }

        if (tap == null && mayTee)
        {
            tapTried.RollBack();
            teesWanted.Add(Tuple.Create(joint[0].Owner.Id, branchWas, target.Id, (ElementId)null, (XYZ)null,
                "Revit returned no tap"));
            continue;
        }
        if (mayTee) tapTried.Commit();

        if (tap == null) { failures.Add(tapAt + ": Revit returned no tap" + partCause(joint[0], null, "tap")); continue; }

        doc.Regenerate();

        var tapJoined = false;
        try { tapJoined = joint[0].IsConnected; } catch { tapJoined = false; }
        if (!tapJoined)
        {
            failures.Add(tapAt + ": the tap was built but the branch end does not report being joined to it");
            continue;
        }

        // VERSION 5: READ BACK THE MAIN SIDE TOO. The tap must be joined to the
        // main - one of its connectors' physical partners is the main - and the
        // main must still be one piece, end to end where it was, with as many
        // of its ends joined as before.
        var tapOnMain = false;
        try
        {
            foreach (Connector c in tap.MEPModel.ConnectorManager.Connectors)
                foreach (Connector other in c.AllRefs)
                    if (other != null && other.Owner != null && other.Owner.Id == target.Id) tapOnMain = true;
        }
        catch (Exception) { tapOnMain = false; }
        if (!tapOnMain)
        {
            failures.Add(tapAt + ": the tap was built and holds the branch, but it is not joined to main " + target.Id);
            continue;
        }

        var mainNow = doc.GetElement(target.Id) as MEPCurve;
        var lineNow = mainNow == null ? null : (mainNow.Location as LocationCurve).Curve as Line;
        var mainJoinedAfter = 0;
        if (mainNow != null)
            foreach (Connector c in mainNow.ConnectorManager.Connectors)
                if (c != null && c.ConnectorType == ConnectorType.End && c.IsConnected) mainJoinedAfter++;
        if (lineNow == null
            || lineNow.GetEndPoint(0).DistanceTo(mainStart) > 1e-6
            || lineNow.GetEndPoint(1).DistanceTo(mainEnd) > 1e-6
            || mainJoinedAfter < mainJoinedBefore)
        {
            failures.Add(tapAt + ": the tap was built but main " + target.Id + " did not stay as it was - "
                + (lineNow == null ? "it is gone or no longer straight"
                   : mainJoinedAfter < mainJoinedBefore
                       ? string.Format("{0} of its ends were joined before and {1} after", mainJoinedBefore, mainJoinedAfter)
                       : "its ends moved (it was cut or stretched)")
                + ". A tap never cuts the main");
            continue;
        }

        // VERSION 5: WHICH ROUTING RULE THE TAP CAME FROM, read, not assumed -
        // the built tap's family and type looked for in the main's Junctions
        // row, then the branch's.
        var tapLabel = tap.Symbol == null ? "a tap" : tap.Symbol.FamilyName + ": " + tap.Symbol.Name;
        Func<ElementId, bool> inJunctions = typeId =>
        {
            try
            {
                var type = doc.GetElement(typeId) as MEPCurveType;
                var manager = type == null ? null : type.RoutingPreferenceManager;
                if (manager == null || tap.Symbol == null) return false;
                var count = manager.GetNumberOfRules(RoutingPreferenceRuleGroupType.Junctions);
                for (var r = 0; r < count; r++)
                    if (manager.GetRule(RoutingPreferenceRuleGroupType.Junctions, r).MEPPartId == tap.Symbol.Id) return true;
            }
            catch (Exception) { }
            return false;
        };
        var mainType = doc.GetElement(target.GetTypeId());
        var ruleFrom = inJunctions(target.GetTypeId())
            ? "the main's type '" + (mainType == null ? "?" : mainType.Name) + "' Junctions rule"
            : inJunctions(branchTypeId)
                ? "the BRANCH's type's Junctions rule, not the main's"
                : "neither the main's nor the branch's Junctions rules (Revit's own choice)";

        var branchMovedMm = -1.0;
        try
        {
            if (branchRun != null)
            {
                var nearestNow = double.MaxValue;
                foreach (Connector c in branchRun.ConnectorManager.Connectors)
                {
                    if (c == null || c.ConnectorType != ConnectorType.End) continue;
                    var d = c.Origin.DistanceTo(branchWas);
                    if (d < nearestNow) nearestNow = d;
                }
                branchMovedMm = nearestNow * mmPerFoot;
            }
        }
        catch (Exception) { }

        tapNotes.Add(string.Format(invariantCulture,
            "{0}: '{1}' ({2}) taps branch {3} into main {4}, from {5}; the main is still one piece with {6} "
            + "end(s) joined, as before{7}",
            tapAt, tapLabel, tap.Id, joint[0].Owner.Id, target.Id, ruleFrom, mainJoinedAfter,
            branchMovedMm >= 0.05
                ? string.Format(invariantCulture, "; the branch end now stops {0:0.#} mm from where it was drawn - "
                    + "Revit trimmed it back to make room for the tap", branchMovedMm)
                : ""));

        created.Add(tap.Id);
        fitted++;
        taps++;
        continue;
    }
    jointCount++;

    var at = placeOf(joint[0].Origin);

    if (joint.Count > 4)
    {
        failures.Add(at + ": " + joint.Count + " ends meet there, and no fitting joins more than four");
        continue;
    }

    FamilyInstance fitting = null;
    var kind = "fitting";
    // The end Revit is handed first, and the one it is joined to: where a
    // failure reads its routing preferences from.
    Connector handed = joint[0];
    Connector handedTo = joint.Count > 1 ? joint[1] : null;

    readyParts();
    try
    {
        if (joint.Count == 2)
        {
            var first = joint[0];
            var second = joint[1];

            // Facing each other means the run carries straight on through; any
            // other angle turns. Measured on the connectors' own outward
            // directions, never on the curves, whose direction depends on
            // which end they were drawn from.
            var facing = first.CoordinateSystem.BasisZ.DotProduct(second.CoordinateSystem.BasisZ);

            if (facing > -0.999)
            {
                kind = "elbow";
                handed = first;
                handedTo = second;
                fitting = doc.Create.NewElbowFitting(first, second);
            }
            else
            {
                // Shape before size: reading Radius off a rectangular
                // connector throws, and round meeting rectangular is a
                // transition whatever the numbers say.
                var sameSize = false;
                if (first.Shape == second.Shape)
                {
                    if (first.Shape == ConnectorProfileType.Round)
                        sameSize = Math.Abs(first.Radius - second.Radius) < 1e-6;
                    else if (first.Shape == ConnectorProfileType.Rectangular
                          || first.Shape == ConnectorProfileType.Oval)
                        sameSize = Math.Abs(first.Width - second.Width) < 1e-6
                                && Math.Abs(first.Height - second.Height) < 1e-6;
                }

                // THE TRANSITION IS BUILT INTO THE LARGER RUN, ON PURPOSE.
                // Measured 2026-09-23 on Project1, Revit 2024: an 850x195 to
                // 300x300 transition came out 664 mm long and sat wholly on
                // the side of the connector passed FIRST. Left to the order
                // the ends were found in, it landed in whichever run happened
                // to come first, and a 600 mm run shorter than the fitting was
                // turned inside out - Revit's "modified to be in the opposite
                // direction". Passing the larger end first puts it where a
                // modeller expects it: in the run leaving the equipment.
                if (!sameSize && first.Shape != ConnectorProfileType.Round
                    && second.Shape != ConnectorProfileType.Round
                    && first.Width * first.Height < second.Width * second.Height)
                {
                    var larger = second;
                    second = first;
                    first = larger;
                }
                else if (!sameSize && first.Shape == ConnectorProfileType.Round
                         && second.Shape == ConnectorProfileType.Round
                         && first.Radius < second.Radius)
                {
                    var larger = second;
                    second = first;
                    first = larger;
                }

                kind = sameSize ? "union" : "transition";
                handed = first;
                handedTo = second;
                fitting = sameSize
                    ? doc.Create.NewUnionFitting(first, second)
                    : doc.Create.NewTransitionFitting(first, second);
            }
        }
        else
        {
            // The MAIN is the pair facing each other most nearly head-on, so a
            // tee is never built sideways because of the order ends were found.
            var mainA = 0;
            var mainB = 1;
            var mostOpposed = double.MaxValue;

            for (var a = 0; a < joint.Count; a++)
                for (var b = a + 1; b < joint.Count; b++)
                {
                    var facing = joint[a].CoordinateSystem.BasisZ
                                     .DotProduct(joint[b].CoordinateSystem.BasisZ);
                    if (facing < mostOpposed) { mostOpposed = facing; mainA = a; mainB = b; }
                }

            var branches = new List<Connector>();
            for (var k = 0; k < joint.Count; k++)
                if (k != mainA && k != mainB) branches.Add(joint[k]);

            kind = joint.Count == 3 ? "tee" : "cross";
            handed = joint[mainA];
            handedTo = joint[mainB];
            fitting = joint.Count == 3
                ? doc.Create.NewTeeFitting(joint[mainA], joint[mainB], branches[0])
                : doc.Create.NewCrossFitting(joint[mainA], joint[mainB], branches[0], branches[1]);
        }
    }
    catch (Exception failure)
    {
        failures.Add(at + ": Revit would not build the " + kind + " - " + failure.Message + partCause(handed, handedTo, kind));
        continue;
    }

    if (fitting == null)
    {
        failures.Add(at + ": Revit returned no " + kind + partCause(handed, handedTo, kind));
        continue;
    }

    var allJoined = true;
    foreach (var end in joint)
    {
        try { if (!end.IsConnected) allJoined = false; }
        catch { allJoined = false; }
    }

    if (!allJoined)
    {
        // VERSION 4 (row 5b-2234): the likely cause, named. A tee family whose
        // branch connector does not lie in plan was the cause found by trial on
        // 2026-12-10 (row 5b-2233). CHECK_FAMILY_STANDARDS does not catch it yet
        // (issue #1991), so the connector report is named instead.
        failures.Add(at + ": the " + kind + " was built but not every run end reports being joined to it"
            + (kind == "tee" || kind == "cross"
                ? " - a likely cause is the " + kind + " family's branch connector not lying in plan: "
                  + "Revit's own tees point it along the family's +Y, and one pointing up (+Z) was built "
                  + "and not joined (row 5b-2233). REPORT_FAMILY_CONNECTORS in that family shows where "
                  + "it points"
                : ""));
        continue;
    }

    created.Add(fitting.Id);
    fitted++;

    if (kind == "elbow") elbows++;
    else if (kind == "union") unions++;
    else if (kind == "transition") transitions++;
    else if (kind == "tee") tees++;
    else crosses++;
}

// THE TEES ON RUNS THAT ARE DRAWN ALREADY (version 6), after every other joint.
// Everything is asked of the model again, one tee at a time, because each cut
// changes the main under the next. Which piece holds the next point is found by
// where the point is and NEVER by id: Revit gives the new id to one half and
// keeps the old id on the other, and not always the same way round.
var piecesOf = new Dictionary<string, List<ElementId>>();
int teesCut = 0, teesOnJoint = 0;
Func<Element, Line> lineOf = element =>
{
    var where = element == null ? null : element.Location as LocationCurve;
    return where == null ? null : where.Curve as Line;
};
Func<double, string> asMm = feet => (feet * mmPerFoot).ToString("0.#", invariantCulture);
// The insulation or the lining on a run or a fitting, each one's type and
// thickness. Null when Revit would not say; a cable tray and a conduit have none.
Func<ElementId, bool, List<KeyValuePair<ElementId, double>>> coversOn = (id, lining) =>
{
    var none = new List<KeyValuePair<ElementId, double>>();
    var owner = doc.GetElement(id);
    if (trayOrConduit(owner) || (lining && owner is Pipe)) return none;
    try
    {
        return (lining ? InsulationLiningBase.GetLiningIds(doc, id) : InsulationLiningBase.GetInsulationIds(doc, id))
            .Select(one => doc.GetElement(one) as InsulationLiningBase).Where(one => one != null)
            .Select(one => new KeyValuePair<ElementId, double>(one.GetTypeId(), one.Thickness)).ToList();
    }
    catch (Exception) { return null; }
};
// The same insulation or lining put on what reads bare, and read back. What it
// gives is why it is still bare, empty when it is not.
Func<ElementId, List<KeyValuePair<ElementId, double>>, bool, bool, string> coverLike = (id, covers, lining, ofDuct) =>
{
    var now = coversOn(id, lining);
    if (now == null) return "what it has was not read";
    if (now.Count > 0) return "";
    try
    {
        foreach (var cover in covers)
            if (lining) DuctLining.Create(doc, id, cover.Key, cover.Value);
            else if (ofDuct) DuctInsulation.Create(doc, id, cover.Key, cover.Value);
            else PipeInsulation.Create(doc, id, cover.Key, cover.Value);
    }
    catch (Exception failure) { return failure.Message; }
    now = coversOn(id, lining);
    return now != null && now.Count > 0 ? "" : "Revit put none on it and gave no reason";
};
Func<ElementId, int> tagsOn = id =>
{
    try { return doc.GetElement(id).GetDependentElements(new ElementClassFilter(typeof(IndependentTag))).Count; }
    catch (Exception) { return -1; }
};
Func<ElementId, Parameter> commentsOf = id =>
{
    var element = doc.GetElement(id);
    return element == null ? null : element.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS);
};
// The branches tapped into a run's side: each is a connector on the run that is
// not one of its ends.
Func<ElementId, int> sideJoinsOf = id =>
{
    var count = 0;
    var run = doc.GetElement(id) as MEPCurve;
    if (run != null && run.ConnectorManager != null)
        foreach (Connector c in run.ConnectorManager.Connectors)
            if (c != null && c.ConnectorType == ConnectorType.Curve && c.IsConnected) count++;
    return count;
};

// WHERE A BRANCH'S AXIS AND A MAIN'S CROSS: the point on the main nearest to the
// branch's own axis, not the branch end dropped square onto the main - a branch
// may come in at an angle, and a drain falls. Item1 is that point on the main,
// Item2 the one on the branch; null when the two lie along each other.
Func<Connector, Line, Tuple<XYZ, XYZ>> crossingOf = (end, mainLine) =>
{
    var along = mainLine.Direction;
    var into = end.CoordinateSystem.BasisZ;
    var from = end.Origin - mainLine.GetEndPoint(0);
    var lean = into.DotProduct(along);
    var square = 1.0 - lean * lean;
    if (square < 1e-4) return null;
    var mainRunTo = (from.DotProduct(along) - lean * from.DotProduct(into)) / square;
    return Tuple.Create(mainLine.GetEndPoint(0) + along * mainRunTo,
        end.Origin + into * (lean * mainRunTo - from.DotProduct(into)));
};
// Revit cuts a duct or a pipe itself. A CABLE TRAY OR A CONDUIT IT WILL NOT
// (row 5b-2960), so that one is shortened to the point and a copy of it made the
// second half, which takes over what the far end was joined to. Item2 is why not.
Func<MEPCurve, XYZ, Tuple<ElementId, string>> cutAt = (run, at) =>
{
    const string NoReason = "Revit gave no reason. A run another user has is the usual one";
    if (!trayOrConduit(run))
    {
        var made = run is Duct ? MechanicalUtils.BreakCurve(doc, run.Id, at) : PlumbingUtils.BreakCurve(doc, run.Id, at);
        return Tuple.Create(made, NoReason);
    }
    var whole = lineOf(run);
    var farEnd = whole.GetEndPoint(1);
    var far = endNear(run.Id, farEnd);
    var wasJoinedTo = joinedTo(far);
    foreach (var other in wasJoinedTo) far.DisconnectFrom(other);
    var copy = ElementTransformUtils.CopyElement(doc, run.Id, XYZ.Zero)
        .Select(id => doc.GetElement(id)).OfType<MEPCurve>().FirstOrDefault();
    if (copy == null) return Tuple.Create((ElementId)null, NoReason);
    (run.Location as LocationCurve).Curve = Line.CreateBound(whole.GetEndPoint(0), at);
    (copy.Location as LocationCurve).Curve = Line.CreateBound(at, farEnd);
    doc.Regenerate();
    foreach (var other in wasJoinedTo) endNear(copy.Id, farEnd).ConnectTo(other);
    return wasJoinedTo.Count == 0 || endNear(copy.Id, farEnd).IsConnected
        ? Tuple.Create(copy.Id, NoReason)
        : Tuple.Create((ElementId)null, "what its far end was joined to would not join the new half");
};
Func<ElementId, string, string> whyNoTap = (mainId, revitSaid) =>
{
    var main = doc.GetElement(mainId) as MEPCurve;
    if (trayOrConduit(main)) return "Revit has no tap for a cable tray or a conduit";
    return string.Format("'{0}' has no takeoff in its Junctions rules, only {1}, and Revit refused a tap{2}",
        doc.GetElement(main.GetTypeId()).Name, junctionsOf(main).Item3, revitSaid.Length > 0 ? " (" + revitSaid + ")" : "");
};
var crossesCut = 0;
var inACross = new HashSet<int>();

if (teesWanted.Count > 0) readyParts();
for (var w = 0; w < teesWanted.Count; w++)
{
    if (inACross.Contains(w)) continue;
    var want = teesWanted[w];
    var teeAt = placeOf(want.Item2);
    var mainRun = doc.GetElement(want.Item3) as MEPCurve;
    var onJoint = want.Item4 != null;
    var whyTee = onJoint
        ? string.Format("runs {0} and {1} are joined straight to each other there with no fitting between", want.Item3, want.Item4)
        : whyNoTap(want.Item3, want.Item6);

    if (!piecesOf.ContainsKey(want.Item3.ToString()))
        piecesOf[want.Item3.ToString()] = new List<ElementId> { want.Item3 };
    var pieces = piecesOf[want.Item3.ToString()];

    var branchEnd = endNear(want.Item1, want.Item2);
    var mainLine = lineOf(mainRun);
    if (branchEnd == null || branchEnd.IsConnected || mainLine == null)
    {
        failures.Add(teeAt + ": the open end of " + want.Item1 + " could not be found again for a tee on " + want.Item3);
        continue;
    }

    if (trayOrConduit(mainRun) && withoutFittings(mainRun))
    {
        failures.Add(string.Format("{0}: branch {1} ends on {2}, and{3}. Give both a type with fittings, or leave them as they are",
            teeAt, want.Item1, want.Item3, partCause(endsOf(mainRun).First(), null, "tee").TrimStart('.')));
        continue;
    }

    var along = mainLine.Direction;
    var crossing = crossingOf(branchEnd, mainLine);
    if (crossing == null)
    {
        failures.Add(teeAt + ": branch " + want.Item1 + " lies along " + want.Item3 + ", so no tee joins them");
        continue;
    }
    var cut = crossing.Item1;
    var onBranch = crossing.Item2;
    var missedBy = cut.DistanceTo(onBranch);
    if (missedBy > tolerance)
    {
        failures.Add(string.Format("{0}: {1}. So a tee was tried, and the middle line of branch {2} passes {3} mm from the "
            + "middle line of main {4} - a tee needs the two to cross. Bring the branch to the main's middle line",
            teeAt, whyTee, want.Item1, asMm(missedBy), want.Item3));
        continue;
    }

    // ANOTHER BRANCH AT THE SAME POINT OF THE SAME MAIN (row 5b-2959): from the
    // opposite side, the four make a cross; at any other angle no fitting takes
    // them and it is said.
    var kindWanted = "tee";
    var mateAt = -1;
    XYZ onMate = null;
    var many = 0;
    for (var n = w + 1; n < teesWanted.Count; n++)
    {
        var other = teesWanted[n];
        if (inACross.Contains(n) || (other.Item4 != null) != onJoint) continue;
        if (other.Item3 != want.Item3 && !(onJoint && other.Item3 == want.Item4)) continue;
        var itsEnd = endNear(other.Item1, other.Item2);
        var itsCrossing = itsEnd == null ? null : crossingOf(itsEnd, mainLine);
        if (itsCrossing == null || itsCrossing.Item1.DistanceTo(cut) > tolerance) continue;
        inACross.Add(n);
        jointCount--;   // counted as a joint of its own until now; the cross is one
        many++;
        mateAt = n;
        onMate = itsCrossing.Item2;
    }
    var mate = mateAt < 0 ? null : endNear(teesWanted[mateAt].Item1, teesWanted[mateAt].Item2);
    if (mate != null)
    {
        kindWanted = "cross";
        var said = "";
        if (many > 1) said = (many + 1) + " branches meet the main at one point, and no fitting takes more than two there";
        else if (onMate.DistanceTo(cut) > tolerance)
            said = string.Format("the middle line of branch {0} passes {1} mm from the main's", mate.Owner.Id, asMm(onMate.DistanceTo(cut)));
        else if (branchEnd.CoordinateSystem.BasisZ.DotProduct(mate.CoordinateSystem.BasisZ) > -0.999)
            said = string.Format("branches {0} and {1} meet the main at one point and are not in line with each other, so no cross "
                + "joins them, and there is no tap for each - move one of them along the main", want.Item1, mate.Owner.Id);
        else if (!hasCross(mainRun))
            said = string.Format("branches {0} and {1} meet the main from opposite sides, and that wants a cross. There is no cross "
                + "in the type's Junctions or Crosses rule{2}. They are never joined to each other over the main: add a cross to the "
                + "type, or move one branch along the main for two tees", want.Item1, mate.Owner.Id,
                partCause(endsOf(mainRun).First(), null, "cross"));
        if (said.Length > 0)
        {
            failures.Add(string.Format("{0}: {1}, and {2}", teeAt, whyTee, said));
            continue;
        }
    }
    var allBranches = want.Item1 + (mate == null ? "" : " and " + mate.Owner.Id);
    var mateId = mate == null ? null : mate.Owner.Id;

    MEPCurve one = null, two = null;
    int tagsBefore = 0, sideJoinsBefore = 0;
    var mainCovers = new List<KeyValuePair<ElementId, double>>[2];   // insulation, lining
    var comment = "";
    Line heldLine = null;
    if (onJoint)
    {
        one = doc.GetElement(want.Item3) as MEPCurve;
        two = doc.GetElement(want.Item4) as MEPCurve;
        if (cut.DistanceTo(want.Item5) > tolerance)
        {
            failures.Add(string.Format("{0}: branch {1} meets runs {2} and {3} {4} mm from the point where the two are joined, "
                + "so no tee was built there", teeAt, want.Item1, want.Item3, want.Item4, asMm(cut.DistanceTo(want.Item5))));
            continue;
        }
        cut = want.Item5;
        // Two runs that were there: the fitting is covered where BOTH are.
        foreach (var lining in new[] { false, true })
        {
            var onOne = coversOn(one.Id, lining);
            var onTwo = coversOn(two.Id, lining);
            mainCovers[lining ? 1 : 0] = onOne == null || onTwo == null ? null
                : onTwo.Count == 0 ? onTwo : onOne;
        }
    }
    else
    {
        var room = Math.Max(tolerance, 1.0 / mmPerFoot);
        MEPCurve holder = null;
        foreach (var id in pieces)
        {
            var line = lineOf(doc.GetElement(id));
            if (line == null) continue;
            var reached = (cut - line.GetEndPoint(0)).DotProduct(line.Direction);
            if (reached > room && reached < line.Length - room) { holder = doc.GetElement(id) as MEPCurve; heldLine = line; }
        }
        if (holder == null)
        {
            failures.Add(string.Format("{0}: {1}. So a {4} was tried, and branch {2} meets main {3} at one of its ends, past them, or "
                + "too near another branch's fitting", teeAt, whyTee, allBranches, want.Item3, kindWanted));
            continue;
        }

        // A MAIN IN A GROUP IS NOT CUT (row 5b-2964). Revit 2024 cuts one copy of
        // the group and says nothing: the others keep the whole main.
        if (holder.GroupId != null && holder.GroupId != ElementId.InvalidElementId)
        {
            var itsGroup = doc.GetElement(holder.GroupId);
            failures.Add(string.Format("{0}: {1}. So main {2} was to be cut for a {3}, and it is in the group '{4}' (id {5}): a cut from "
                + "outside changes this copy of the group alone. Build the {3} by hand in Edit Group in Revit, or Ungroup it first and ask again",
                teeAt, whyTee, holder.Id, kindWanted, itsGroup == null ? "(name not read)" : itsGroup.Name, holder.GroupId));
            continue;
        }

        mainCovers = new[] { coversOn(holder.Id, false), coversOn(holder.Id, true) };
        tagsBefore = tagsOn(holder.Id);
        sideJoinsBefore = sideJoinsOf(holder.Id);
        var held = commentsOf(holder.Id);
        if (held != null) comment = held.AsString() ?? "";

        ElementId newId = null;
        var notCut = "";
        try
        {
            var halves = cutAt(holder, heldLine.Project(cut).XYZPoint);
            newId = halves.Item1;
            notCut = halves.Item2;
        }
        catch (Exception failure) { notCut = failure.Message; }
        if (newId == null || newId == ElementId.InvalidElementId)
        {
            failures.Add(string.Format("{0}: {1}. So the main was to be cut for a {4}, and Revit would not cut {2} - {3}",
                teeAt, whyTee, holder.Id, notCut, kindWanted));
            continue;
        }
        one = holder;
        two = doc.GetElement(newId) as MEPCurve;
        pieces.Add(newId);
        newPieces.Add(newId);
        runs.Add(two);
    }

    var drawnAt = branchEnd.Origin;

    // A branch is carried along its own middle line to the point where the two
    // cross; the fitting trims it back to its own size. Its other end stays.
    foreach (var pair in new[] { Tuple.Create(branchEnd, onBranch), Tuple.Create(mate, onMate) })
    {
        var branchLine = pair.Item1 == null ? null : lineOf(pair.Item1.Owner);
        if (branchLine == null || pair.Item1.Origin.DistanceTo(pair.Item2) <= 0.01 / mmPerFoot) continue;
        try
        {
            var startIsNear = branchLine.GetEndPoint(0).DistanceTo(pair.Item1.Origin) < branchLine.GetEndPoint(1).DistanceTo(pair.Item1.Origin);
            (pair.Item1.Owner.Location as LocationCurve).Curve = startIsNear
                ? Line.CreateBound(pair.Item2, branchLine.GetEndPoint(1))
                : Line.CreateBound(branchLine.GetEndPoint(0), pair.Item2);
        }
        catch (Exception) { /* Revit is asked for the fitting from where the branch is */ }
    }
    doc.Regenerate();

    // The two ends at the cut, let go of each other where Revit joined them.
    var endOne = endNear(one.Id, cut);
    var endTwo = endNear(two.Id, cut);
    var farOne = endsOf(one).OrderByDescending(c => c.Origin.DistanceTo(cut)).First();
    var farTwo = endsOf(two).OrderByDescending(c => c.Origin.DistanceTo(cut)).First();
    var farWas = new[] { farOne.Origin, farTwo.Origin };
    var farJoined = new[] { farOne.IsConnected, farTwo.IsConnected };
    branchEnd = endNear(want.Item1, onBranch);
    FamilyInstance tee = null;
    var roomSaid = string.Format("The straight lengths either side are {0} mm and {1} mm, and a {2} takes some of each",
        asMm(farWas[0].DistanceTo(cut)), asMm(farWas[1].DistanceTo(cut)), kindWanted);
    // VERSION 8 (row 5b-3098): A STUB IS NOT A STRAIGHT LENGTH. What is left of the
    // main past the branch is open and shorter than the main is wide, so no tee has
    // room there. A toleranceMm just over it makes that end and the branch's ONE
    // corner, which is an elbow. One branch on one main that is cut: nothing else.
    var stubSide = farWas[0].DistanceTo(cut) <= farWas[1].DistanceTo(cut) ? 0 : 1;
    var stub = farWas[stubSide].DistanceTo(cut);
    if (!onJoint && mateId == null && !farJoined[stubSide]
        && stub < (endOne.Shape == ConnectorProfileType.Round ? endOne.Radius * 2 : endOne.Width))
        roomSaid += string.Format(". The {0} mm is a stub, shorter than the main is wide: toleranceMm={1} takes the main's end and the "
            + "branch's as one corner and makes an elbow there. It counts for every joint of the call, so ask it for these two runs",
            asMm(stub), Math.Ceiling(Math.Max(stub, farWas[stubSide].DistanceTo(drawnAt)) * mmPerFoot) + 1);
    try
    {
        foreach (var other in joinedTo(endOne))
            if (other.Owner.Id == two.Id) endOne.DisconnectFrom(other);
        tee = mateId == null ? doc.Create.NewTeeFitting(endOne, endTwo, branchEnd)
            : doc.Create.NewCrossFitting(endOne, endTwo, branchEnd, endNear(mateId, onMate));
    }
    catch (Exception failure)
    {
        failures.Add(string.Format("{0}: {1}. So a {5} was tried, and Revit would not build it - {2}{3}. {4}",
            teeAt, whyTee, failure.Message, partCause(endOne, endTwo, kindWanted), roomSaid, kindWanted));
        continue;
    }
    if (tee == null)
    {
        failures.Add(string.Format("{0}: {1}. So a {4} was tried, and Revit returned none{2}. {3}",
            teeAt, whyTee, partCause(endOne, endTwo, kindWanted), roomSaid, kindWanted));
        continue;
    }
    doc.Regenerate();

    // READ BACK. The branch and both pieces joined to a fitting; the far end of
    // each piece where it was, and joined as before; each piece still on the
    // main's own line, the same way round, so the fall is the main's; and every
    // tap that was in the main's side still there.
    var wrong = new List<string>();
    var between = new List<ElementId>();
    var betweenOn = new List<ElementId>();   // the run each of those is on
    var allEnds = new List<Connector> { endNear(one.Id, cut), endNear(two.Id, cut), endNear(want.Item1, onBranch) };
    if (mateId != null) allEnds.Add(endNear(mateId, onMate));
    foreach (var end in allEnds)
    {
        var fittingThere = end == null ? null
            : joinedTo(end).Select(c => c.Owner).FirstOrDefault(owner => owner is FamilyInstance);
        if (fittingThere == null) wrong.Add(end == null ? "a run lost its end" : end.Owner.Id + " is not joined to it");
        else if (fittingThere.Id != tee.Id) { between.Add(fittingThere.Id); betweenOn.Add(end.Owner.Id); }
    }
    var fall = Math.Sqrt(along.X * along.X + along.Y * along.Y);
    foreach (var side in new[] { 0, 1 })
    {
        var run = side == 0 ? one : two;
        var line = lineOf(doc.GetElement(run.Id));
        if (line == null) { wrong.Add(run.Id + " is gone or no longer straight"); continue; }
        var far = endsOf(run).OrderBy(c => c.Origin.DistanceTo(farWas[side])).First();
        var near = endNear(run.Id, cut);
        if (far.Origin.DistanceTo(farWas[side]) > 0.1 / mmPerFoot)
            wrong.Add(string.Format("the far end of {0} moved {1} mm", run.Id, asMm(far.Origin.DistanceTo(farWas[side]))));
        if (farJoined[side] && !far.IsConnected) wrong.Add("the far end of " + run.Id + " let go of what it was joined to");
        var off = near.Origin - farWas[side];
        var way = (cut - farWas[side]).Normalize();
        if (off.DotProduct(way) <= 0) wrong.Add(run.Id + " was turned round: there is no room for the " + kindWanted);
        else if ((off - way * off.DotProduct(way)).GetLength() > 1.0 / mmPerFoot)
            wrong.Add(run.Id + " left the main's line, so its fall changed");
    }
    if (!onJoint && sideJoinsBefore > sideJoinsOf(one.Id) + sideJoinsOf(two.Id))
        wrong.Add("a branch tapped into the side of the main came off");
    if (wrong.Count > 0)
    {
        failures.Add(string.Format("{0}: {1}. The {4} was built, and {2}. {3}", teeAt, whyTee,
            string.Join("; ", wrong.ToArray()), roomSaid, kindWanted));
        continue;
    }

    // WHAT THE MAIN CARRIED, on both halves or said. Its insulation and lining go
    // on the new fitting too: a bare tee is a hole in insulation that was whole
    // (seen on Revit 2024). What Revit put between takes that of the run it is on.
    var carried = new List<string>();
    foreach (var lining in new[] { false, true })
    {
        var word = lining ? "lining" : "insulation";
        var had = mainCovers[lining ? 1 : 0];
        if (had == null) { carried.Add("whether it had " + word + " was not read"); continue; }
        if (had.Count == 0) continue;
        var bare = new List<string>();
        var toCover = new List<ElementId> { tee.Id };
        if (!onJoint) { toCover.Add(one.Id); toCover.Add(two.Id); }
        foreach (var id in toCover)
        {
            var why = coverLike(id, had, lining, one is Duct);
            if (why.Length > 0) bare.Add(id + " (" + why + ")");
        }
        for (var n = 0; n < between.Count; n++)
        {
            var onMain = betweenOn[n] == one.Id || betweenOn[n] == two.Id;
            var its = onMain ? had : coversOn(betweenOn[n], lining);
            var why = its == null ? "that of branch " + betweenOn[n] + " was not read"
                : its.Count == 0 ? "branch " + betweenOn[n] + " has none"
                : coverLike(between[n], its, lining, one is Duct);
            if (why.Length > 0) bare.Add(between[n] + " (" + why + ")");
        }
        carried.Add(string.Format("its {0} of {1} mm is {2}", word, string.Join(" and ", had.Select(cover => asMm(cover.Value)).ToArray()),
            bare.Count > 0 ? "NOT on " + string.Join(", ", bare.ToArray()) + " - add it there"
                : onJoint ? "on the " + kindWanted + " too" : "on both and on the " + kindWanted));
    }
    if (!onJoint)
    {
        if (comment.Length > 0)
        {
            var missing = new List<string>();
            foreach (var id in new[] { one.Id, two.Id })
            {
                var holds = commentsOf(id);
                if (holds != null && holds.AsString() == comment) continue;
                try { if (holds != null && !holds.IsReadOnly) holds.Set(comment); } catch (Exception) { }
                if (holds == null || holds.AsString() != comment) missing.Add(id.ToString());
            }
            carried.Add(missing.Count == 0 ? "its Comments on both" : "its Comments are NOT on " + string.Join(" and ", missing.ToArray()));
        }
        if (tagsBefore < 0) carried.Add("whether it had tags was not read");
        else if (tagsBefore > 0)
            carried.Add(string.Format("its {0} tag(s): {1} on {2}, {3} on {4}", tagsBefore,
                Math.Max(0, tagsOn(one.Id)), one.Id, Math.Max(0, tagsOn(two.Id)), two.Id));
    }
    if (fall > 0 && Math.Abs(along.Z) > 1e-6)
        carried.Add(string.Format(invariantCulture, "both keep its fall, {0:0.##} %", Math.Abs(along.Z) / fall * 100.0));

    // VERSION 8 (row 5b-3098): WHAT REVIT PUT BETWEEN MAY BE CROOKED - its two ends
    // side by side and not in one line. That is measured on the piece's own ends.
    var crooked = new List<string>();
    foreach (var id in between.Distinct())
    {
        var model = ((FamilyInstance)doc.GetElement(id)).MEPModel;
        var faces = model == null || model.ConnectorManager == null ? new List<Connector>()
            : model.ConnectorManager.Connectors.Cast<Connector>().Where(c => c != null && c.IsConnected).ToList();
        if (faces.Count != 2) continue;
        var step = faces[1].Origin - faces[0].Origin;
        var through = faces[0].CoordinateSystem.BasisZ;
        var aside = (step - through * step.DotProduct(through)).GetLength();
        if (Math.Abs(through.DotProduct(faces[1].CoordinateSystem.BasisZ)) > 0.999 && aside > 0.5 / mmPerFoot)
            crooked.Add(string.Format("the two ends of {0} are {1} mm out of line", id, asMm(aside)));
    }
    if (crooked.Count > 0 && missedBy > 0.5 / mmPerFoot)
        crooked.Add(string.Format("a crooked piece, because branch {0} passes {1} mm from the middle line of the main. Undo, move the "
            + "branch onto that line and ask again",
            want.Item1, asMm(missedBy)));

    teeNotes.Add(string.Format("{0}: {1} ({2}) joins branch {3} to {4}{5}{6}",
        teeAt, tee.Symbol == null ? "a " + kindWanted : "'" + tee.Symbol.FamilyName + ": " + tee.Symbol.Name + "'", tee.Id, allBranches,
        onJoint ? string.Format("runs {0} and {1}, which were joined straight to each other", one.Id, two.Id)
                : string.Format("main {0}, cut there - {1} is the new piece", one.Id, two.Id),
        carried.Count > 0 ? "; " + string.Join("; ", carried.ToArray()) : "",
        between.Count > 0 ? "; Revit put a fitting between, id " + string.Join(", ", between.Select(id => id.ToString()).ToArray())
            + (crooked.Count > 0 ? " - " + string.Join("; ", crooked.ToArray()) : "") : ""));

    created.Add(tee.Id);
    fitted++;
    if (mateId == null) tees++; else crosses++;
    if (onJoint) teesOnJoint++;
    else if (mateId == null) teesCut++;
    else crossesCut++;
}

if (failures.Count > 0)
{
    throw new InvalidOperationException(string.Format(
        "{0} of {1} joint(s) could not be fitted, so NOTHING was kept - one request is one "
        + "change, whole or not at all (Article 8). {2}",
        failures.Count, jointCount, string.Join(" | ", failures)) + partsSaid());
}
if (neverPlaced.Count > 0) findings.Add(partsSaid().Trim());

// VERSION 6: how many taps, how many tees and why a tee, and what each main
// that was cut is now, piece by piece from its start.
if (teeNotes.Count > 0)
{
    if (teesCut + crossesCut > 0)
        findings.Add(string.Format("{0} tap(s), and {1} tee(s) and {2} cross(es) cut into a main that was drawn already. Not a tap, "
            + "because {3}", taps, teesCut, crossesCut,
            string.Join("; ", teesWanted.Where(one => one.Item4 == null).Select(one => whyNoTap(one.Item3, "")).Distinct().ToArray())));
    if (teesOnJoint > 0)
        findings.Add(string.Format("{0} tee(s) or cross(es) where two runs were joined straight to each other with no fitting "
            + "between - the two let go of each other and the fitting joins them", teesOnJoint));
    findings.AddRange(teeNotes);
    foreach (var pieces in piecesOf.Values.Where(ids => ids.Count > 1))
    {
        var first = lineOf(doc.GetElement(pieces[0]));
        var inOrder = pieces.Select(id => lineOf(doc.GetElement(id))).ToList();
        var told = pieces.Select((id, n) => Tuple.Create((inOrder[n].Evaluate(0.5, true) - first.GetEndPoint(0)).DotProduct(first.Direction),
                id + " (" + asMm(inOrder[n].Length) + " mm)"))
            .OrderBy(piece => piece.Item1).Select(piece => piece.Item2).ToArray();
        findings.Add(string.Format("Main {0} is now {1} pieces, in order: {2}", pieces[0], pieces.Count, string.Join(", ", told)));
    }

    // A free end held from before a cut may be on another piece now, so each is
    // found again where it was; one that is joined by now is no longer free.
    var stillFree = new List<Connector>();
    for (var i = 0; i < dangling.Count; i++)
    {
        var was = danglingAt[i];
        var now = runs.SelectMany(run => endsOf(run)).Where(c => !c.IsConnected && c.Origin.DistanceTo(was) <= tolerance)
            .OrderBy(c => c.Origin.DistanceTo(was)).FirstOrDefault();
        if (now != null) stillFree.Add(now);
    }
    dangling = stillFree;
}
findings.AddRange(notBuilt);

// THE GAPS, NAMED - PLACE_MEP_FITTING's "the nearest open ends are 40 mm
// apart". Two free ends of DIFFERENT runs, each the other's nearest, with
// nothing under either - not an outlet, not another run's side - are two ends
// that were meant to meet and do not. Nothing is moved to close the gap:
// where the services run is a decision, not a detail. Only mutual nearest
// pairs, so a long layout names each gap once and not every end's distance
// to every other.
//
// VERSION 6 (row 5b-2961): only a gap a person could have meant to close - under
// half a metre - and never the two ends of one chain that is joined: the far
// ends of a run just fitted, 5.6 m apart, were named as a gap. How near the
// nearest two are is still what `refused` says when nothing was fitted.
const double GapNamedMm = 500.0;
Func<Element, Element, bool> oneChain = (from, to) =>
{
    var seen = new HashSet<ElementId> { from.Id };
    var next = new Queue<Element>();
    next.Enqueue(from);
    while (next.Count > 0 && seen.Count < 5000)
    {
        var here = next.Dequeue();
        if (here.Id == to.Id) return true;
        var run = here as MEPCurve;
        var part = here as FamilyInstance;
        var manager = run != null ? run.ConnectorManager
            : part != null && part.MEPModel != null ? part.MEPModel.ConnectorManager : null;
        if (manager == null) continue;
        foreach (Connector c in manager.Connectors)
        {
            if (c == null || c.ConnectorType == ConnectorType.Logical) continue;
            foreach (var other in joinedTo(c))
                if (other.ConnectorType != ConnectorType.Logical && seen.Add(other.Owner.Id)) next.Enqueue(other.Owner);
        }
    }
    return false;
};
Func<Connector, Connector> nearestOf = end =>
{
    Connector best = null;
    var bestDistance = double.MaxValue;
    foreach (var other in dangling)
    {
        if (other == end || other.Owner.Id == end.Owner.Id) continue;
        var distance = end.Origin.DistanceTo(other.Origin);
        if (distance < bestDistance) { bestDistance = distance; best = other; }
    }
    return best;
};

var nearestGapMm = double.MaxValue;
for (var i = 0; i < dangling.Count; i++)
{
    var partner = nearestOf(dangling[i]);
    if (partner == null || nearestOf(partner) != dangling[i]) continue;
    if (dangling.IndexOf(partner) < i) continue;

    var apartMm = dangling[i].Origin.DistanceTo(partner.Origin) * mmPerFoot;
    nearestGapMm = Math.Min(nearestGapMm, apartMm);
    if (apartMm >= GapNamedMm || oneChain(dangling[i].Owner, partner.Owner)) continue;
    gaps.Add(string.Format(invariantCulture, "{0} and {1}: two open ends {2:0.#} mm apart - nothing was moved to close it",
        placeOf(dangling[i].Origin), placeOf(partner.Origin), apartMm));
}

// AN END BESIDE A RUN'S SIDE THAT WAS NOT JOINED (version 6): a branch drawn
// 30 mm under the main was refused with "the nearest open ends are 3000.1 mm
// apart", which is how far it is from the main's END. So the distance to the
// main itself is told, and before that one when it is the smaller. An end that
// is already joined to that run, the long way round, is not one.
var nearSide = "";
var nearSideMm = double.MaxValue;
foreach (var end in dangling)
{
    var itsNearest = double.MaxValue;
    var said = "";
    foreach (var candidate in runs)
    {
        if (candidate.Id == end.Owner.Id) continue;
        var reach = sideReach(end, candidate);
        if (reach == null || reach[3] < 0.5 || reach[0] * mmPerFoot >= GapNamedMm || reach[1] * mmPerFoot >= itsNearest) continue;
        var itsLine = lineOf(candidate);
        if (Math.Abs(end.CoordinateSystem.BasisZ.DotProduct(itsLine.Direction)) > 0.75) continue;
        if (oneChain(end.Owner, candidate)) continue;
        // Pointing away from it: the far end of a short branch, not a near miss.
        var towards = itsLine.Project(end.Origin).XYZPoint - end.Origin;
        if (reach[1] > tolerance && end.CoordinateSystem.BasisZ.DotProduct(towards.Normalize()) < -0.5) continue;
        var crossing = crossingOf(end, itsLine);
        if (crossing == null) continue;
        var miss = crossing.Item1.DistanceTo(crossing.Item2);
        itsNearest = reach[1] * mmPerFoot;
        said = string.Format("{0}: the open end of {1} ", placeOf(end.Origin), end.Owner.Id)
            + (miss > tolerance
                ? string.Format("passes {0} mm from the middle line of run {1}, so it does not point at it", asMm(miss), candidate.Id)
                : string.Format("points at run {0} and stops {1} mm short of its side", candidate.Id, asMm(reach[0])));
        if (fitted > 0 && reach[0] * mmPerFoot > 50.0) said = "";
    }
    if (said.Length == 0) continue;
    if (fitted > 0) gaps.Add(said + " - nothing was moved to close it");
    if (itsNearest < nearSideMm) { nearSideMm = itsNearest; nearSide = said; }
}

// WHY NOTHING WAS FITTED, in PLACE_MEP_FITTING's words, when nothing was. A
// layout that fitted some joints needs none of this: `summary` says what was
// done and `gaps` what was not.
if (fitted == 0)
{
    if (runCount == 0)
        refused = string.Format(
            "no duct or pipe was handed in - {0} element(s), none of them a run. A fitting joins two, three or "
            + "four runs: two make an elbow, a union or a transition, three a tee, four a cross",
            notMepCurve.Count);
    else if (noOpenEnd.Count == runCount)
        refused = "every connector on " + (runCount == 1 ? "this run" : "these runs") + " is already carrying "
                + "something, so there is no open end here to join";
    else if (notBuilt.Count > 0)
        refused = notBuilt[0];
    else if (nearSide.Length > 0 && nearSideMm < nearestGapMm)
        refused = nearSide + ". A branch is joined where its middle line meets the main's. Nothing is moved to close "
            + "that - where the services run is a decision, not a detail";
    else if (nearestGapMm < double.MaxValue)
        refused = string.Format(invariantCulture,
            "the nearest open ends are {0:0.#} mm apart and a fitting is built where they MEET. Nothing is "
            + "moved to close that - where the services run is a decision, not a detail", nearestGapMm);
    else if (noOpenEnd.Count > 0)
    {
        // VERSION 5: a joined run is a main a branch can still be tapped
        // into, so the sentence says how near the nearest open end came to a
        // run's SIDE, not only that some runs have no open end.
        var nearest = "";
        var nearestOutside = double.MaxValue;
        foreach (var end in dangling)
            foreach (var candidate in runs)
            {
                if (candidate.Id == end.Owner.Id) continue;
                var reach = sideReach(end, candidate);
                if (reach == null) continue;
                if (reach[0] >= nearestOutside) continue;
                nearestOutside = reach[0];
                nearest = string.Format(invariantCulture,
                    " The nearest open end, at {0} on run {1}, is {2:0.#} mm outside the side of run {3}{4}{5}",
                    placeOf(end.Origin), end.Owner.Id, reach[0] * mmPerFoot, candidate.Id,
                    reach[2] > 0.5 ? "" : ", and does not face it",
                    reach[3] > 0.5 ? "" : ", too near one of its ends to tap");
            }
        refused = string.Format(
            "{0} of the {1} run(s) have no open end - every connector on them is already carrying something - "
            + "and no open end touches or sits inside another run's side facing it, or meets another end, so "
            + "there is nothing here to join. A branch is tapped when its end lies on the main's side or inside "
            + "it, pointing at it - within {2:0.#} mm outside the face.{3}",
            noOpenEnd.Count, runCount, toleranceMm, nearest);
    }
    else if (runCount == 1)
        refused = "one run was given and neither of its ends meets anything - a fitting joins two, three or four "
                + "runs, or one run onto an outlet of another size or onto the side of another run";
}

summary = string.Format(
    "{0} joint(s) among {1} run(s), and all {2} fitted: {3} elbow(s), {4} tee(s), "
    + "{5} tap(s), {6} transition(s) - {10} of them straight onto a unit's or terminal's "
    + "outlet - {7} union(s), {8} cross(es). {9} free end(s) left open - an end with nothing "
    + "meeting it, or on an outlet of its own size, is not a joint; CONNECT_OPEN_ENDS joins "
    + "those to equipment and terminals",
    jointCount, runCount, fitted, elbows, tees, taps, transitions, unions, crosses, freeEnds,
    ontoOutlets)
    + (gaps.Count > 0 ? ". " + gaps.Count + " gap(s) between free ends, named: " + string.Join(" | ", gaps) : "")
    + (noOpenEnd.Count > 0 ? ". " + noOpenEnd.Count + " run(s) handed in had no open end at all" : "")
    + (tapNotes.Count > 0 ? ". Taps: " + string.Join(" | ", tapNotes) : "")
    + (teeNotes.Count > 0 ? ". On runs that were drawn already: " + string.Join(" | ", teeNotes) : "")
    + (notBuilt.Count > 0 ? ". NOT FITTED: " + string.Join(" | ", notBuilt) : "")
    + (refused != null ? ". Nothing fitted: " + refused : "");
