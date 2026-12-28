// NOT STANDALONE. Assumes `doc`, `elements` and `toleranceMm` are in scope;
// leaves `fitted`, `created`, `summary`, `freeEnds`, `ontoOutlets`,
// `notMepCurve`, `noOpenEnd`, `gaps`, `refused` and `tapNotes` behind.
//
// VERSION 6 (2026-12-28, row 5b-2328): the words of a failed joint tell a
// Routing Preferences rule set to None from one whose family is gone. Version 5
// called both "a part not loaded". Nothing else moved.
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
// Revit's takeoff - and the run it lands on is NOT cut. That is how a duct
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
Func<Connector, MEPCurve, double[]> sideReach = (end, candidate) =>
{
    try
    {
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
                // SET TO NONE (version 6): no part was chosen, so none is gone.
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

var failures = new List<string>();
var dangling = new List<Connector>();
var ontoOutlets = 0;
var jointCount = 0;
int elbows = 0, unions = 0, transitions = 0, tees = 0, crosses = 0, taps = 0;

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
                freeEnds++;
                // An end on NOTHING - no outlet under it, no run to tap - is
                // where a gap may be; see `gaps` below.
                if (outlet == null) dangling.Add(joint[0]);
                continue;
            }
            jointCount++;

            var ontoAt = placeOf(joint[0].Origin);
            FamilyInstance onto = null;

            // The duct's end FIRST: a transition sits on the side of the
            // connector passed first, and a unit cannot make room for it.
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

        try { tap = doc.Create.NewTakeoffFitting(joint[0], target); }
        catch (Exception failure)
        {
            // The MAIN's routing preference decides the tap - it is the run
            // being tapped - so its Junctions row is the one named. Version 4
            // read the branch's.
            var mainEnd0 = (Connector)null;
            foreach (Connector c in target.ConnectorManager.Connectors) { mainEnd0 = c; break; }
            failures.Add(tapAt + ": Revit would not build the tap into " + target.Id + " - " + failure.Message
                + (mainEnd0 != null ? partCause(mainEnd0, null, "tap") : partCause(joint[0], null, "tap")));
            continue;
        }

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

if (failures.Count > 0)
{
    throw new InvalidOperationException(string.Format(
        "{0} of {1} joint(s) could not be fitted, so NOTHING was kept - one request is one "
        + "change, whole or not at all (Article 8). {2}",
        failures.Count, jointCount, string.Join(" | ", failures)));
}

// THE GAPS, NAMED - PLACE_MEP_FITTING's "the nearest open ends are 40 mm
// apart". Two free ends of DIFFERENT runs, each the other's nearest, with
// nothing under either - not an outlet, not another run's side - are two ends
// that were meant to meet and do not. Nothing is moved to close the gap:
// where the services run is a decision, not a detail. Only mutual nearest
// pairs, so a long layout names each gap once and not every end's distance
// to every other.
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
    gaps.Add(string.Format(invariantCulture, "{0} and {1}: two open ends {2:0.#} mm apart - nothing was moved to close it",
        placeOf(dangling[i].Origin), placeOf(partner.Origin), apartMm));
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
    else if (gaps.Count > 0)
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
    + (refused != null ? ". Nothing fitted: " + refused : "");
