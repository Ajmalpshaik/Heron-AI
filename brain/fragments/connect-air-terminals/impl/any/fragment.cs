// NOT STANDALONE. Assumes `doc`, `elements`, `ducts`, `maxDistanceMm` and `slope`
// are in scope; leaves `connected`, `findings`, `alreadyConnected`, `noDuctNear`,
// `refused`, `moved`, `notMeasured`, `branched`, `runs`, `noMainNear`,
// `created` and `needsDrop` behind - and, version 7, `elements`: what `runs`
// holds, for FIT_MEP_JOINTS next, when a head was branched.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// VERSION 4 (2026-12-03, the owner's answers on GitHub issue #922) - NOTHING
// HERE MOVES A TERMINAL, AND CONNECT_INTO_MAIN MERGED IN.
//
//   NO TERMINAL IS MOVED (row 5b-187). Revit 2024 lifted three diffusers 550,
//   101.6 and 550 mm onto their ducts' underside and called them connected.
//   The owner's rule: Heron must not move a terminal. Each tap is made inside
//   its own SubTransaction; after Revit accepts it the model is regenerated and
//   the terminal read again, and if it is more than 1 mm from where it was, or
//   turned, that one tap is ROLLED BACK - the terminal stays where the modeller
//   put it, is listed in `needsDrop`, and the reply says it needs a drop (flex
//   or rigid), not a direct tap. A terminal whose position cannot be read
//   before or after is taken back too: could not look is not did not move. A
//   tap Revit accepted that does not join the terminal to the duct chosen is
//   rolled back the same way, where version 3 left it in the model.
//
//   CONNECT_INTO_MAIN (version 1, DRAFT) MERGED IN (row 5b-1570). It was this
//   card's version 3 moved out on 2026-11-02 to keep version 2's Revit 2024
//   proof; both cards are DRAFT now, so the reason has gone. What it had and
//   this card did not, both carried here: a fixture with MORE THAN ONE open
//   pipe connector - a sink's waste, cold and hot - uses only the connector
//   whose system classification is the main's, and nothing is drawn when none
//   or several match; and `created`, every element made, by id - the tap
//   fitting read off the terminal's connector, each riser and arm. NOT
//   carried, because this card's rule is the safer one: CONNECT_INTO_MAIN read
//   "joined" off IsConnected and tapped anything with a duct end; here joined
//   is the physical partners, and only Air Terminals are tapped.
//
// VERSION 2 (2026-11-01) - CREATE_FIXTURE_BRANCHES MERGED IN. AIR TERMINALS AND
// SPRINKLERS OR FIXTURES, ONE TOOL. An element handed in with a DUCT connector
// is an air terminal and is tapped into the nearest DUCT exactly as version 1
// did. An element with a PIPE connector and no duct one - a sprinkler, a floor
// drain - is BRANCHED to the nearest PIPE among `ducts` (they may be named
// "Ducts, Pipes" together): Revit has no pipe twin of the tap call, so a
// straight RISER is drawn from the head's connector to the main's centreline
// height and a level ARM across to the main's centreline, at the connector's
// own size, on the main's pipe type and system, and joined at the head.
// FIT_MEP_JOINTS then makes the elbow and the tap or tee, from `elements`.
//
// THE BRANCH'S RULES, CARRIED WHOLE: the connector must face UP or DOWN and
// the main must be that way; the arm lands at least 100 mm or two main
// diameters in from a main's end; riser and arm together within maxDistanceMm,
// or the head goes to `noMainNear`; a head already connected is skipped; no
// head, fixture or main is moved by this file - and a head's point is read
// before and after with the terminals', so if Revit moves one it is in `moved`.
//
// THE CONFLICT, AND THE SAFER RULE KEPT. CREATE_FIXTURE_BRANCHES kept the pipes
// it had drawn when Revit refused the rest of a branch, and kept a branch that
// would not join the head. A terminal Revit declines is left UNCHANGED here, so
// a head is too: each head's branch is drawn inside its own SubTransaction and
// rolled back whole when Revit refuses any part of it or the head still reads
// open - nothing is left behind for that head, and it is named in `refused`.
//
// VERSION 3 (2026-11-23, WN-79 - work note FRAGMENT-REVIEW-PLAN-CHATGPT-2026-09-07
// C05, issue #1005) - ONE KIND OF CONNECTION EVIDENCE, AND THE DUCT CHOSEN FROM
// THE ONES THAT FIT. Version 2 took a terminal's FIRST End connector whatever
// its domain, trusted `IsConnected` - an intent flag, wrong in a real model
// (REPORT_CONNECTORS) - both to skip a terminal and to call it joined, and
// picked the nearest duct before asking whether it could take the terminal.
// So a nearer return duct beside a supply diffuser hid the supply duct behind
// it, and Revit 2024 was seen joining a supply diffuser to a return duct (row
// 5b-187). Now:
//   - only an AIR TERMINAL (its category) is tapped; anything else handed in
//     with a duct end - a fan coil, an AHU - is refused by name, never counted;
//   - the terminal's connector is its HVAC (duct) End connector, never a pipe
//     or electrical one;
//   - "joined" is read off the PHYSICAL PARTNERS in AllRefs, the rule
//     REPORT_CONNECTORS uses: refs owned by the terminal itself or by an
//     MEPSystem are not partners. That decides the skip AND the result, and a
//     head's join too;
//   - the ducts are FILTERED FIRST - a straight Duct only, and one whose system
//     classification is not the opposite air system of the terminal's (supply,
//     return, exhaust) - then the nearest of those within maxDistanceMm is
//     taken. A nearer duct skipped as the wrong system is said by id;
//   - after the tap the terminal must be joined to THAT duct, directly or
//     through the one fitting between them; joined to anything else goes to
//     `refused`, never `connected`.
// Version 2 was PROVEN (its proof block kept as the record); its C# moved, so
// the card is DRAFT until NEEDS-CHECKING Group PZ proves version 3 (D-30).
//
// ONE CALL, AND IT MAKES NO FITTING. Revit's own API notes (RevitAPI.xml,
// 2024) say ConnectAirTerminalOnDuct "connects an air terminal to a duct
// directly (without the need for a tee or takeoff)": the terminal's point is
// projected to the duct's centreline and the terminal put on the duct's most
// suitable face. This header said until version 5 that it "creates the tap
// fitting", which it does not - so `created` is empty for it, and the reply
// says "seated on the face", never "tapped", when no fitting stands between.
//
// VERSION 6 (2026-12-21): the reply's line on `needsDrop` says both reasons a
// terminal is in it - it would have moved, or it was joined across open air.
//
// VERSION 5 (2026-12-20, row 5b-2305): A JOIN ACROSS A GAP IS TAKEN BACK. On
// the owner's real model (Revit 2024) a dry run on a grille's collar 742 mm
// from the main came back "tapped into ... 742 mm away" with nothing made:
// the terminal had not moved, yet Revit reported its connector joined straight
// to the duct. A join with 742 mm of air in it carries nothing. Now, when the
// terminal is joined straight to the duct with no fitting between, its
// connector must sit ON the duct - inside its section or within seatLimitMm of
// its face. Further off, the join is rolled back, the terminal goes to
// `needsDrop` and `refused` names the gap: it needs a drop, and FIT_MEP_JOINTS
// taps the drop into the main.
//
// IT RETURNS A BOOL, AND FALSE IS NOT AN EXCEPTION. Revit declining - a supply
// diffuser on a return duct - leaves the model unchanged for that terminal. A
// false is reported by id and never counted as done.
//
// NEAREST IS MEASURED TO THE TERMINAL'S CONNECTOR. A ceiling diffuser's
// connector is on TOP of it, and that is the end that has to reach. Measuring
// from the middle of the diffuser picks the wrong duct where two run side by
// side.
//
// AN ALREADY CONNECTED TERMINAL IS SKIPPED. Reconnecting leaves the old tap
// behind as an orphan fitting nobody sees.
//
// ===========================================================================
// THE TERMINAL CAN MOVE, AND THIS HEADER USED TO SAY IT COULD NOT.
// ===========================================================================
//
// Until 2026-09-23 the last line here read "NOTHING IS MOVED. The terminal has
// to be in the right place already." Nothing in this file moves a terminal -
// but the Revit call it makes was OBSERVED ELSEWHERE, mostly on Revit 2020,
// lifting a terminal 625 mm to meet the duct. NOT YET PROVEN HERE. A tap that
// drags a diffuser out of its ceiling still comes back `connected`, so the
// count alone can never show it.
//
// So every terminal handed in is READ BEFORE ANY CALL and READ AGAIN AFTER -
// its point and the way it faces - and every one that changed is listed in
// `moved`, with how far in millimetres and on which axis. All of them, not only
// the ones tapped: a terminal that moved when it was not the one being
// connected is the same surprise.
//
// UNTIL VERSION 4 NO AMOUNT OF MOVEMENT WAS CALLED ACCEPTABLE HERE, because
// nobody had given the number. The owner gave it on 2026-12-03 (issue #922):
// a terminal more than 1 mm from where it was, or turned, has its tap taken
// back (VERSION 4 above). The read after the whole run is kept: anything
// handed in that is not where it was at the end - a head, or a terminal
// within the 1 mm - is still listed in `moved`.
//
// A terminal whose position cannot be read, before or after, goes to
// `notMeasured`. It is NOT counted as unmoved: could not look is not did not
// move.

var connected = 0;
var findings = new List<string>();
var alreadyConnected = new List<ElementId>();
var noDuctNear = new List<ElementId>();
var refused = new List<string>();
var moved = new List<string>();
var notMeasured = new List<ElementId>();
// VERSION 2 - CREATE_FIXTURE_BRANCHES' answers.
var branched = 0;
var runs = new List<Element>();
var noMainNear = new List<ElementId>();
// VERSION 4 - CONNECT_INTO_MAIN's `created`, and the terminals that need a drop.
var created = new List<ElementId>();
var needsDrop = new List<ElementId>();

var maxDistance = maxDistanceMm / 304.8;
// VERSION 4: how far Revit may leave a terminal from where it was before the
// tap is taken back - the owner's figure, 1 mm (issue #922, row 5b-187).
var moveLimitMm = 1.0;
// VERSION 5: how far a terminal joined STRAIGHT to a duct may sit off the
// duct's face - a rounding gap, not a hole. Not the owner's figure: chosen so a
// collar drawn on the face passes and one a drop's length away never does.
var seatLimitMm = 5.0;

// VERSION 5: how far a point is OUTSIDE a straight duct's cross-section, in
// feet - 0 inside it. Width along the duct's end connector's BasisX, height
// along its BasisY, or the radius. Null when it cannot be read.
Func<Element, XYZ, double?> outsideDuct = (d, p) =>
{
    try
    {
        var curve = d as MEPCurve;
        var location = curve == null ? null : curve.Location as LocationCurve;
        var line = location == null ? null : location.Curve as Line;
        if (line == null) return null;
        Connector face = null;
        foreach (Connector c in curve.ConnectorManager.Connectors)
            if (c != null && c.ConnectorType == ConnectorType.End) { face = c; break; }
        if (face == null) return null;
        var offset = p - line.Project(p).XYZPoint;
        if (face.Shape == ConnectorProfileType.Round) return Math.Max(0.0, offset.GetLength() - face.Radius);
        var across = Math.Max(0.0, Math.Abs(offset.DotProduct(face.CoordinateSystem.BasisX)) - face.Width / 2.0);
        var up = Math.Max(0.0, Math.Abs(offset.DotProduct(face.CoordinateSystem.BasisY)) - face.Height / 2.0);
        return Math.Sqrt(across * across + up * up);
    }
    catch { return null; }
};

// VERSION 2: which kind of element this is. A duct connector makes it an air
// terminal - version 1's path, untouched. Only an element with a pipe end and
// no duct end is branched.
Func<Element, bool> isPipeHead = e =>
{
    var instance = e as FamilyInstance;
    if (instance == null || instance.MEPModel == null || instance.MEPModel.ConnectorManager == null) return false;
    var piping = false;
    try
    {
        foreach (Connector c in instance.MEPModel.ConnectorManager.Connectors)
        {
            if (c.ConnectorType != ConnectorType.End) continue;
            if (c.Domain == Domain.DomainHvac) return false;
            if (c.Domain == Domain.DomainPiping) piping = true;
        }
    }
    catch { return false; }
    return piping;
};

// THE MAINS for a branch: the straight pipes among `ducts`.
var mmPerFoot = 304.8;
var minRiser = 50.0 / mmPerFoot;       // shorter than this leaves no room for an elbow
var minArm = 1.0 / mmPerFoot;          // shorter than this, the riser lands on the main itself
var endClearMin = 100.0 / mmPerFoot;   // the arm lands at least this far in from a main's end
var mains = new List<Pipe>();
if (ducts != null)
{
    foreach (var candidate in ducts)
    {
        var pipe = candidate as Pipe;
        if (pipe == null) continue;
        var place = pipe.Location as LocationCurve;
        if (place == null || !(place.Curve is Line)) continue;
        mains.Add(pipe);
    }
}
// VERSION 4, FROM CONNECT_INTO_MAIN: a main's system classification, as its
// piping system type says it - compared by name with a connector's
// PipeSystemType, whose names are the piping classifications' names.
Func<Pipe, string> classOf = p =>
{
    try
    {
        var sp = p.get_Parameter(BuiltInParameter.RBS_PIPING_SYSTEM_TYPE_PARAM);
        var st = sp == null ? null : doc.GetElement(sp.AsElementId()) as MEPSystemType;
        return st == null ? null : st.SystemClassification.ToString();
    }
    catch { return null; }
};
var mainsUsed = new HashSet<ElementId>();
// VERSION 7 (row 5b-2956): the arms drawn on a drain, which are level.
var levelOnDrain = new List<ElementId>();
// VERSION 8 (row 5b-3133): the ones on a vent, which falls the other way.
var levelOnVent = new List<ElementId>();
var headsSeen = new HashSet<ElementId>();

// VERSION 8 (row 5b-3133): THE ARMS DRAWN FALLING TO THE MAIN, asked as `slope` in the
// forms SET_MEP_SLOPE takes. `ratio` is the X in 1 in X, and 0 when none was asked.
var plain = System.Globalization.CultureInfo.InvariantCulture;
var slopeText = (slope ?? "").Trim();
var ratio = 0.0;
var fallRead = true;
if (slopeText.Length > 0)
{
    var number = System.Globalization.NumberStyles.Float;
    var percent = slopeText.EndsWith("%");
    var sides = percent ? new[] { slopeText.TrimEnd('%') }
        : slopeText.ToLowerInvariant().Replace(" in ", ":").Replace("/", ":").Split(':');
    double first = 1.0, last;
    fallRead = double.TryParse(sides[sides.Length - 1].Trim(), number, plain, out last) && last > 0;
    if (sides.Length == 2) fallRead = double.TryParse(sides[0].Trim(), number, plain, out first) && first > 0 && fallRead;
    if (!fallRead || sides.Length > 2)
    {
        fallRead = false;
        refused.Add(string.Format("'{0}' is not a fall - write 1%, 1:100, 1 in 100 or 100. NOTHING WAS DRAWN OR JOINED", slope));
    }
    else
    {
        ratio = percent ? 100.0 / last : last / first;
        if (ratio < 1.0 - 1e-9)
        {
            fallRead = false;
            refused.Add(string.Format(plain, "'{0}': that reads as 1 in {1:0.####}; for {2:0.###} % type {3:0.###}. NOTHING WAS DRAWN OR JOINED",
                slopeText, ratio, ratio * 100.0, 1.0 / ratio));
        }
    }
}
var fallsTo = new[] { "Sanitary", "Storm", "CondensateDrain", "OtherPipe" };
var sloped = new List<string>();
var airTerminals = 0;

// VERSION 3: WHAT IS PHYSICALLY JOINED TO A CONNECTOR - the elements that own
// its partners in AllRefs, leaving out the connector's own element and the
// logical MEPSystem, which AllRefs carries too (REPORT_CONNECTORS' rule).
// IsConnected is never asked. Null when AllRefs cannot be read: could not look
// is not open.
Func<Connector, List<ElementId>> partnersOf = c =>
{
    var owners = new List<ElementId>();
    if (c == null) return null;
    try
    {
        var self = c.Owner == null ? ElementId.InvalidElementId : c.Owner.Id;
        foreach (Connector other in c.AllRefs)
        {
            Element owner = null;
            try { owner = other.Owner; } catch { }
            if (owner == null || owner is MEPSystem || owner.Id == self) continue;
            if (!owners.Contains(owner.Id)) owners.Add(owner.Id);
        }
    }
    catch { return null; }
    return owners;
};

// VERSION 3: AN AIR TERMINAL IS ITS CATEGORY. ConnectAirTerminalOnDuct is
// Revit's call for an air terminal; a fan coil or an AHU with a duct spigot is
// not one, and is refused rather than tried.
var airTerminalCategory = new ElementId(BuiltInCategory.OST_DuctTerminal);
Func<Element, bool> isAirTerminal = e =>
{
    try { return e != null && e.Category != null && e.Category.Id == airTerminalCategory; }
    catch { return false; }
};

// The terminal's own DUCT connectors - not its insertion point (see the
// header), and VERSION 3: only HVAC End connectors, never a pipe or an
// electrical one a family may also carry. Null when they cannot be read.
Func<Element, List<Connector>> ductEndsOf = e =>
{
    var ends = new List<Connector>();
    var instance = e as FamilyInstance;
    if (instance == null || instance.MEPModel == null) return ends;
    var manager = instance.MEPModel.ConnectorManager;
    if (manager == null) return ends;
    try
    {
        foreach (Connector connector in manager.Connectors)
            if (connector.ConnectorType == ConnectorType.End && connector.Domain == Domain.DomainHvac)
                ends.Add(connector);
    }
    catch { return null; }
    return ends;
};

// VERSION 3: WHICH AIR SYSTEM A CONNECTOR IS ON - supply, return or exhaust -
// or null when it is none of the three (other air, undefined, unreadable),
// and then nothing is refused on it.
Func<Connector, string> airSystemOf = c =>
{
    try
    {
        var kind = c.DuctSystemType;
        if (kind == DuctSystemType.SupplyAir) return "supply air";
        if (kind == DuctSystemType.ReturnAir) return "return air";
        if (kind == DuctSystemType.ExhaustAir) return "exhaust air";
    }
    catch { }
    return null;
};

// A duct's air system, read off its own connectors - the first that says one.
Func<Element, string> ductSystemOf = d =>
{
    var curve = d as MEPCurve;
    if (curve == null || curve.ConnectorManager == null) return null;
    try
    {
        foreach (Connector c in curve.ConnectorManager.Connectors)
        {
            var said = airSystemOf(c);
            if (said != null) return said;
        }
    }
    catch { }
    return null;
};

// VERSION 3: IS THE TERMINAL JOINED TO THAT DUCT - directly, or through the one
// fitting the tap puts between them. Answers null when it is, otherwise why
// not, in the modeller's words.
Func<Element, ElementId, string> notJoinedTo = (e, ductId) =>
{
    var fresh = doc.GetElement(e.Id);
    var ends = ductEndsOf(fresh);
    if (ends == null) return "its duct connector could not be read back";
    var others = new List<ElementId>();
    foreach (var end in ends)
    {
        var partners = partnersOf(end);
        if (partners == null) return "what its duct connector is joined to could not be read back";
        foreach (var id in partners)
        {
            if (id == ductId) return null;
            var between = doc.GetElement(id) as FamilyInstance;
            if (between != null && between.MEPModel != null && between.MEPModel.ConnectorManager != null)
            {
                try
                {
                    foreach (Connector c in between.MEPModel.ConnectorManager.Connectors)
                    {
                        var next = partnersOf(c);
                        if (next != null && next.Contains(ductId)) return null;
                    }
                }
                catch { }
            }
            if (!others.Contains(id)) others.Add(id);
        }
    }
    if (others.Count == 0) return "nothing is physically joined to its duct connector";
    return "it is joined to " + string.Join(", ", others.Select(x => x.ToString()).ToArray())
        + ", which does not reach duct " + ductId;
};

// Where a terminal is and which way it faces. Null when either cannot be read,
// which becomes `notMeasured` rather than "it did not move".
Func<Element, XYZ> pointOf = e =>
{
    if (e == null) return null;
    try
    {
        var place = e.Location as LocationPoint;
        return place == null ? null : place.Point;
    }
    catch { return null; }
};

Func<Element, XYZ> facingOf = e =>
{
    if (e == null) return null;
    try
    {
        var place = e.Location as LocationPoint;
        if (place == null) return null;
        return new XYZ(Math.Cos(place.Rotation), Math.Sin(place.Rotation), 0.0);
    }
    catch { return null; }
};

// BEFORE ANYTHING IS CALLED. Every terminal handed in, not only the ones that
// will be tapped - see the header.
var pointBefore = new Dictionary<ElementId, XYZ>();
var facingBefore = new Dictionary<ElementId, XYZ>();
foreach (var terminal in elements)
{
    if (terminal == null) continue;
    var point = pointOf(terminal);
    if (point != null) pointBefore[terminal.Id] = point;
    var facing = facingOf(terminal);
    if (facing != null) facingBefore[terminal.Id] = facing;
}

// How many times Revit was actually asked. With none, nothing can have moved,
// and the comparison below is skipped rather than run over an untouched model.
var called = 0;

foreach (var terminal in elements)
{
    if (!fallRead) break;
    if (terminal == null) continue;

    // =====================================================================
    // VERSION 2: A SPRINKLER OR A FIXTURE - CREATE_FIXTURE_BRANCHES' path.
    // =====================================================================
    if (isPipeHead(terminal))
    {
        var head = terminal;
        if (!headsSeen.Add(head.Id)) continue;
        var instance = (FamilyInstance)head;

        // The head's open pipe ends. All piping ends connected already: skipped.
        // VERSION 3: open means NO PHYSICAL PARTNER, read off AllRefs - never
        // the IsConnected flag (the header).
        var opens = new List<Connector>();
        var headUnreadable = false;
        try
        {
            foreach (Connector c in instance.MEPModel.ConnectorManager.Connectors)
            {
                if (c.ConnectorType != ConnectorType.End || c.Domain != Domain.DomainPiping) continue;
                var partners = partnersOf(c);
                if (partners == null) { headUnreadable = true; break; }
                if (partners.Count == 0) opens.Add(c);
            }
        }
        catch (Exception ex)
        {
            refused.Add(string.Format("{0}: its connectors could not be read - {1}", head.Id, ex.Message));
            continue;
        }
        if (headUnreadable)
        {
            refused.Add(string.Format("{0}: what its pipe connector is joined to could not be read, so no "
                + "branch was drawn", head.Id));
            continue;
        }
        if (opens.Count == 0) { alreadyConnected.Add(head.Id); continue; }

        if (mains.Count == 0)
        {
            refused.Add(string.Format("{0} ('{1}'): no straight pipe was handed in as a main, so no branch was "
                + "drawn. Name the mains by category - \"Pipes\", or \"Ducts, Pipes\" with terminals too.",
                head.Id, head.Name));
            continue;
        }

        // VERSION 4, FROM CONNECT_INTO_MAIN: more than one open pipe connector -
        // a sink's waste, cold and hot - and only the one whose system is the
        // main's is used, and only to mains of that system. None or several
        // matching: nothing is drawn and the connectors are named.
        var open = opens[0];
        var headMains = mains;
        if (opens.Count > 1)
        {
            var mainClasses = new HashSet<string>(mains.Select(m => classOf(m)).Where(n => n != null));
            var matching = opens.Where(c => mainClasses.Contains(c.PipeSystemType.ToString())).ToList();
            if (matching.Count != 1)
            {
                refused.Add(string.Format("{0} ('{1}'): it has {2} open pipe connectors ({3}) and {4} of them "
                    + "matches the system of the pipes handed in ({5}), so nothing was drawn - hand in the one "
                    + "main its connector belongs on.", head.Id, head.Name, opens.Count,
                    string.Join(", ", opens.Select(c => c.PipeSystemType.ToString()).ToArray()),
                    matching.Count == 0 ? "none" : matching.Count.ToString(),
                    mainClasses.Count == 0 ? "no system read" : string.Join(", ", mainClasses.ToArray())));
                continue;
            }
            open = matching[0];
            var wantedClass = open.PipeSystemType.ToString();
            headMains = mains.Where(m => classOf(m) == wantedClass).ToList();
        }
        if (maxDistanceMm <= 0)
        {
            refused.Add(string.Format("{0}: a maximum branch length greater than zero is required, so no "
                + "branch was drawn.", head.Id));
            continue;
        }

        var facing = open.CoordinateSystem.BasisZ;
        if (Math.Abs(facing.Z) < 0.99)
        {
            refused.Add(string.Format("{0}: its pipe connector faces sideways, not up or down. This draws a "
                + "riser and an arm only - a sideways connector needs a branch shape this does not guess.",
                head.Id));
            continue;
        }

        var start = open.Origin;
        Pipe best = null;
        XYZ bestLanding = null;
        var bestLift = 0.0;
        var bestLength = double.MaxValue;
        var noRoomToFall = false;

        foreach (var main in headMains)
        {
            var line = (Line)((LocationCurve)main.Location).Curve;
            var a = line.GetEndPoint(0);
            var b = line.GetEndPoint(1);
            var dx = b.X - a.X;
            var dy = b.Y - a.Y;
            var planLengthSq = dx * dx + dy * dy;
            if (planLengthSq < 1e-9) continue; // a vertical pipe is not a main to branch from here

            // Nearest point on the main, in plan, to the connector.
            var t = ((start.X - a.X) * dx + (start.Y - a.Y) * dy) / planLengthSq;
            var length = line.Length;

            var mainDiameter = 0.0;
            var dp = main.get_Parameter(BuiltInParameter.RBS_PIPE_DIAMETER_PARAM);
            if (dp != null && dp.HasValue) mainDiameter = dp.AsDouble();
            var clear = Math.Max(endClearMin, 2.0 * mainDiameter);
            var tClear = length > 0 ? clear / length : 1.0;
            if (t < tClear || t > 1.0 - tClear) continue; // lands at or past an end

            var landing = a + (b - a) * t;
            var rise = landing.Z - start.Z;
            if (Math.Abs(rise) < minRiser) continue;            // no room for an elbow
            if (Math.Sign(rise) != Math.Sign(facing.Z)) continue; // the main is behind the head

            // VERSION 8: with a fall asked, the riser meets the arm that much above the main.
            var lift = ratio > 0 ? new XYZ(start.X, start.Y, landing.Z).DistanceTo(landing) / ratio : 0.0;
            rise += lift;
            if (Math.Abs(rise) < minRiser || Math.Sign(rise) != Math.Sign(facing.Z)) { noRoomToFall = true; continue; }

            var bend = new XYZ(start.X, start.Y, landing.Z + lift);
            var total = Math.Abs(rise) + bend.DistanceTo(landing);
            if (total < bestLength) { bestLength = total; best = main; bestLanding = landing; bestLift = lift; }
        }

        if (best == null || bestLength > maxDistance)
        {
            if (best == null && noRoomToFall)
                refused.Add(string.Format("{0}: with an arm falling '{1}' to the main, less than {2:0} mm is left for the riser, so "
                    + "nothing was drawn for this head - a flatter fall or a lower main", head.Id, slopeText, minRiser * mmPerFoot));
            else noMainNear.Add(head.Id);
            continue;
        }

        // VERSION 8: WHICH PIPES ARE LAID TO A FALL. A pressure pipe is not, and a vent
        // falls back to its fixture, which is not the fall this draws. Refused by name.
        if (ratio > 0)
        {
            var kind = classOf(best) ?? "unknown";
            var whyNot = kind == "Vent" ? "a vent falls back to the fixture and not to the main. Leave slope out and run "
                    + "SET_MEP_SLOPE on the arm, anchorEnd=end and fallAwayFromAnchor=true"
                : !fallsTo.Contains(kind) ? "a pipe of that system is not laid to a fall. Leave slope out"
                : facing.Z > 0 ? "it runs above this head, so an arm falling to it would drain nothing. Leave slope out" : "";
            if (whyNot.Length > 0)
            {
                refused.Add(string.Format("{0}: slope '{1}' was asked and main {2} is of the system class {3} - {4}. Nothing was "
                    + "drawn for this head", head.Id, slopeText, best.Id, kind, whyNot));
                continue;
            }
        }

        var bendPoint = new XYZ(start.X, start.Y, bestLanding.Z + bestLift);

        var systemTypeId = ElementId.InvalidElementId;
        var sp = best.get_Parameter(BuiltInParameter.RBS_PIPING_SYSTEM_TYPE_PARAM);
        if (sp != null && sp.HasValue) systemTypeId = sp.AsElementId();
        var level = best.ReferenceLevel;
        if (systemTypeId == ElementId.InvalidElementId || level == null)
        {
            refused.Add(string.Format("{0}: main {1} has no piping system type or no reference level "
                + "to give the branch, so nothing was drawn for this head.", head.Id, best.Id));
            continue;
        }

        // ONE HEAD, ONE SUBTRANSACTION - kept whole or rolled back whole.
        SubTransaction branch = null;
        var made = new List<Element>();
        try
        {
            branch = new SubTransaction(doc);
            branch.Start();
            called++;

            var riser = Pipe.Create(doc, systemTypeId, best.GetTypeId(), level.Id, start, bendPoint);
            made.Add(riser);

            if (open.Shape == ConnectorProfileType.Round)
            {
                var rp = riser.get_Parameter(BuiltInParameter.RBS_PIPE_DIAMETER_PARAM);
                if (rp != null && !rp.IsReadOnly) rp.Set(open.Radius * 2.0);
            }

            Pipe arm = null;
            if (bendPoint.DistanceTo(bestLanding) >= minArm)
            {
                arm = Pipe.Create(doc, systemTypeId, best.GetTypeId(), level.Id, bendPoint, bestLanding);
                made.Add(arm);
                var rp = riser.get_Parameter(BuiltInParameter.RBS_PIPE_DIAMETER_PARAM);
                var ap = arm.get_Parameter(BuiltInParameter.RBS_PIPE_DIAMETER_PARAM);
                if (rp != null && ap != null && !ap.IsReadOnly) ap.Set(rp.AsDouble());
            }

            var diameterText = "";
            var rd = riser.get_Parameter(BuiltInParameter.RBS_PIPE_DIAMETER_PARAM);
            if (rd != null) diameterText = rd.AsValueString();

            // Join the riser to the head: the riser's end nearest the connector.
            Connector riserEnd = null;
            var nearestGap = double.MaxValue;
            foreach (Connector c in riser.ConnectorManager.Connectors)
            {
                if (c.ConnectorType != ConnectorType.End) continue;
                var gap = c.Origin.DistanceTo(start);
                if (gap < nearestGap) { nearestGap = gap; riserEnd = c; }
            }

            var joined = false;
            var joinProblem = "";
            if (riserEnd != null)
            {
                // READ IT BACK. ConnectTo returning is not a connection, and
                // VERSION 3: joined means the RISER is the head's partner.
                try
                {
                    open.ConnectTo(riserEnd);
                    var partners = partnersOf(open);
                    joined = partners != null && partners.Contains(riser.Id);
                }
                catch (Exception ex) { joinProblem = ex.Message; }
            }

            if (!joined)
            {
                branch.RollBack();
                refused.Add(string.Format("{0}: the branch to main {1} would NOT join the head - {2} - so it "
                    + "was taken back and NOTHING is left for this head. The head's size against the main's "
                    + "pipe type is the usual reason.", head.Id, best.Id,
                    riserEnd == null ? "its end at the head could not be found"
                        : joinProblem.Length > 0 ? "Revit said: " + joinProblem
                        : "Revit accepted the join and the head still reads open"));
                continue;
            }

            branch.Commit();

            foreach (var e in made) { runs.Add(e); created.Add(e.Id); }
            if (mainsUsed.Add(best.Id)) runs.Add(best);
            branched++;
            var kindOfMain = classOf(best) ?? "";
            if (arm != null && ratio > 0)
            {
                // READ BACK, off the arm and the riser as they stand.
                var laid = ((LocationCurve)arm.Location).Curve;
                var stood = ((LocationCurve)riser.Location).Curve;
                var gapNow = Math.Min(stood.GetEndPoint(0).DistanceTo(laid.GetEndPoint(0)), stood.GetEndPoint(1).DistanceTo(laid.GetEndPoint(0)));
                sloped.Add(string.Format(plain, "{0} falls {1:0.#} mm to the main{2}", arm.Id,
                    (laid.GetEndPoint(0).Z - laid.GetEndPoint(1).Z) * mmPerFoot,
                    gapNow * mmPerFoot < 1.0 ? "" : string.Format(plain, ", and its riser {0} stands {1:0.#} mm off it", riser.Id, gapNow * mmPerFoot)));
            }
            else if (arm != null && kindOfMain == "Vent") levelOnVent.Add(arm.Id);
            else if (arm != null && kindOfMain != "OtherPipe" && fallsTo.Contains(kindOfMain)) levelOnDrain.Add(arm.Id);
            findings.Add(string.Format("{0}: riser {1} mm{2}, {3}, to main {4}; joined at the head; new pipe id(s) {5}",
                head.Id, Math.Round(Math.Abs(bendPoint.Z - start.Z) * mmPerFoot),
                arm == null ? " landing on the main's axis"
                    : string.Format(" and arm {0} mm", Math.Round(bendPoint.DistanceTo(bestLanding) * mmPerFoot)),
                string.IsNullOrEmpty(diameterText) ? "at the connector's size" : diameterText,
                best.Id, string.Join(", ", made.Select(e => e.Id.ToString()).ToArray())));
        }
        catch (Exception ex)
        {
            var undoFailed = "";
            try
            {
                if (branch != null && branch.HasStarted() && !branch.HasEnded()) branch.RollBack();
            }
            catch (Exception undo) { undoFailed = undo.Message ?? "no message"; }

            refused.Add(string.Format("{0}: Revit refused the branch to main {1} - {2}. {3}", head.Id, best.Id,
                ex.Message, undoFailed.Length > 0
                    ? "Taking the " + made.Count + " pipe(s) back failed too: \"" + undoFailed
                      + "\" - check the model and use Undo if they are there."
                    : "The " + made.Count + " pipe(s) made before the refusal were taken back; nothing is "
                      + "left for this head."));
        }
        continue;
    }

    // VERSION 3: AN AIR TERMINAL ONLY - anything else with a duct end is refused
    // by name, never tapped and never counted.
    if (!isAirTerminal(terminal))
    {
        var categoryName = "no category";
        try { if (terminal.Category != null) categoryName = terminal.Category.Name; } catch { }
        refused.Add(string.Format("{0} ('{1}', {2}): not an air terminal, so it was not tapped. Only Air "
            + "Terminals are tapped into a duct here; Connect Into from equipment - an AHU or a fan coil "
            + "spigot into a main - is not built", terminal.Id, terminal.Name, categoryName));
        continue;
    }

    airTerminals++;
    var ends = ductEndsOf(terminal);
    if (ends == null)
    {
        refused.Add(string.Format("{0}: its connectors could not be read", terminal.Id));
        continue;
    }
    if (ends.Count == 0)
    {
        refused.Add(string.Format("{0} ('{1}'): it has no duct connector, so there is nothing to tap",
            terminal.Id, terminal.Name));
        continue;
    }

    // VERSION 3: ALREADY JOINED is read off the partners, never IsConnected. A
    // terminal with a duct end physically joined is skipped - reconnecting it
    // leaves the old tap behind (the header).
    Connector connector = null;
    var joinedAlready = false;
    var unreadable = false;
    foreach (var end in ends)
    {
        var partners = partnersOf(end);
        if (partners == null) { unreadable = true; break; }
        if (partners.Count > 0) joinedAlready = true;
        else if (connector == null) connector = end;
    }
    if (unreadable)
    {
        refused.Add(string.Format("{0}: what its duct connector is joined to could not be read, so it was "
            + "not tapped", terminal.Id));
        continue;
    }
    if (joinedAlready || connector == null) { alreadyConnected.Add(terminal.Id); continue; }

    // VERSION 3: THE DUCTS THAT FIT, THEN THE NEAREST OF THOSE. A straight Duct
    // only - a pipe is a head's main, and flex or a cable tray is not tapped -
    // and not one on the opposite air system. A nearer duct passed over for
    // its system is said, so the choice is never silent.
    var terminalSystem = airSystemOf(connector);
    Element nearest = null;
    var nearestDistance = double.MaxValue;
    Element nearerWrong = null;
    var nearerWrongDistance = double.MaxValue;
    string nearerWrongSystem = null;

    foreach (var duct in ducts)
    {
        if (!(duct is Duct)) continue;
        var location = duct.Location as LocationCurve;
        if (location == null || location.Curve == null) continue;

        double distance;
        try { distance = location.Curve.Distance(connector.Origin); }
        catch { continue; }

        var ductSystem = ductSystemOf(duct);
        if (terminalSystem != null && ductSystem != null && ductSystem != terminalSystem)
        {
            if (distance < nearerWrongDistance)
            {
                nearerWrongDistance = distance;
                nearerWrong = duct;
                nearerWrongSystem = ductSystem;
            }
            continue;
        }

        if (distance < nearestDistance) { nearestDistance = distance; nearest = duct; }
    }

    var passedOver = "";
    if (nearerWrong != null && nearerWrongDistance <= maxDistance
        && (nearest == null || nearerWrongDistance < nearestDistance))
    {
        passedOver = string.Format("; duct {0}, {1:0} mm away, was passed over - it is {2} and the terminal "
            + "is {3}", nearerWrong.Id, nearerWrongDistance * 304.8, nearerWrongSystem, terminalSystem);
    }

    if (nearest == null || nearestDistance > maxDistance)
    {
        noDuctNear.Add(terminal.Id);
        if (passedOver.Length > 0)
            findings.Add(string.Format("{0}: no duct of its own system within {1:0} mm{2}", terminal.Id,
                maxDistanceMm, passedOver));
        continue;
    }

    // VERSION 4: ONE TERMINAL, ONE SUBTRANSACTION - kept only when the terminal
    // is joined to THAT duct and has not moved; otherwise rolled back whole.
    SubTransaction tap = null;
    try
    {
        tap = new SubTransaction(doc);
        tap.Start();
        called++;
        var ok = MechanicalUtils.ConnectAirTerminalOnDuct(doc, terminal.Id, nearest.Id);

        if (!ok)
        {
            // Revit declined. Usually the system types disagree, and that is a
            // modelling question rather than something to work around.
            tap.RollBack();
            refused.Add(string.Format("{0}: Revit declined the tap into {1} at {2:0} mm - usually the "
                + "system types do not agree", terminal.Id, nearest.Id, nearestDistance * 304.8));
            continue;
        }

        // VERSION 4: NOTHING HERE MOVES A TERMINAL (row 5b-187). Read it where
        // the tap left it; more than the owner's 1 mm, or turned, and the tap
        // is taken back - the terminal needs a drop, not a direct tap.
        doc.Regenerate();
        var fresh = doc.GetElement(terminal.Id);
        XYZ was;
        pointBefore.TryGetValue(terminal.Id, out was);
        var now = pointOf(fresh);
        if (was == null || now == null)
        {
            tap.RollBack();
            refused.Add(string.Format("{0}: where it sits could not be read before and after the tap into {1}, "
                + "so whether Revit moved it is not known - the tap was TAKEN BACK and nothing is left for "
                + "this terminal", terminal.Id, nearest.Id));
            continue;
        }
        var shiftMm = was.DistanceTo(now) * 304.8;
        var turnedBy = 0.0;
        XYZ facedBefore;
        var facingNow = facingOf(fresh);
        if (facingNow != null && facingBefore.TryGetValue(terminal.Id, out facedBefore)
            && !facingNow.IsAlmostEqualTo(facedBefore))
            turnedBy = facedBefore.AngleTo(facingNow) * 180.0 / Math.PI;
        if (shiftMm > moveLimitMm || turnedBy > 0.0)
        {
            tap.RollBack();
            needsDrop.Add(terminal.Id);
            refused.Add(string.Format("{0}: Revit would move it {1:0.0} mm (x {2:+0.0;-0.0;0.0}, y {3:+0.0;-0.0;0.0}, "
                + "z {4:+0.0;-0.0;0.0}){5} to tap it into {6}, so the tap was TAKEN BACK and the terminal is where "
                + "it was. It needs a drop (flex or rigid), not a direct tap",
                terminal.Id, shiftMm, (now.X - was.X) * 304.8, (now.Y - was.Y) * 304.8, (now.Z - was.Z) * 304.8,
                turnedBy > 0.0 ? string.Format(" and turn it {0:0.0} degrees", turnedBy) : "", nearest.Id));
            continue;
        }

        // VERSION 5: JOINED STRAIGHT TO THE DUCT IS CHECKED FOR A GAP. With no
        // fitting between them, the terminal's connector must sit on the duct.
        var straightOn = false;
        var endsJoined = ductEndsOf(doc.GetElement(terminal.Id));
        if (endsJoined != null)
            foreach (var end in endsJoined)
            {
                var partners = partnersOf(end);
                if (partners != null && partners.Contains(nearest.Id))
                {
                    straightOn = true;
                    var gap = outsideDuct(doc.GetElement(nearest.Id), end.Origin);
                    if (gap == null || gap.Value * 304.8 > seatLimitMm)
                    {
                        tap.RollBack();
                        tap = null;
                        needsDrop.Add(terminal.Id);
                        refused.Add(gap == null
                            ? string.Format("{0}: Revit joined it straight to duct {1} with no fitting, and whether "
                                + "its connector sits on the duct could not be read - so the join was TAKEN BACK",
                                terminal.Id, nearest.Id)
                            : string.Format("{0}: Revit joined it straight to duct {1} with no fitting while its "
                                + "connector is {2:0} mm off the duct's face - a join across a gap carries nothing, "
                                + "so it was TAKEN BACK. It needs a drop (flex or rigid); FIT_MEP_JOINTS taps the "
                                + "drop into the duct", terminal.Id, nearest.Id, gap.Value * 304.8));
                        break;
                    }
                }
            }
        if (tap == null) continue;

        // READ IT BACK. A returned true is not a connection, and VERSION 3: a
        // connection is to THIS duct, read off the partners. VERSION 4: one that
        // is not is taken back, not left in the model.
        var why = notJoinedTo(terminal, nearest.Id);
        if (why != null)
        {
            tap.RollBack();
            refused.Add(string.Format("{0}: the tap into {1} was accepted, and {2} - so it was TAKEN BACK and "
                + "not counted as connected", terminal.Id, nearest.Id, why));
            continue;
        }

        tap.Commit();
        connected++;

        // VERSION 4, FROM CONNECT_INTO_MAIN: the tap Revit cut, by id - what the
        // terminal's duct connector is joined to now, other than the duct.
        var tapIds = new List<ElementId>();
        var endsNow = ductEndsOf(doc.GetElement(terminal.Id));
        if (endsNow != null)
            foreach (var end in endsNow)
            {
                var partners = partnersOf(end);
                if (partners == null) continue;
                foreach (var id in partners)
                    if (id != nearest.Id && !tapIds.Contains(id)) tapIds.Add(id);
            }
        created.AddRange(tapIds);
        // VERSION 5: the words follow what was made. No fitting between is
        // Revit's direct connection - "seated on the face", never "tapped".
        findings.Add(tapIds.Count == 0 || straightOn
            ? string.Format("{0} seated straight on the face of duct {1} - Revit's direct connection, no tap "
                + "fitting made (its connector was {2:0} mm from the duct's centreline){3}",
                terminal.Id, nearest.Id, nearestDistance * 304.8, passedOver)
            : string.Format("{0} joined to duct {1} through fitting(s) {2} (its connector was {3:0} mm from the "
                + "duct's centreline){4}", terminal.Id, nearest.Id,
                string.Join(", ", tapIds.Select(i => i.ToString()).ToArray()), nearestDistance * 304.8, passedOver));
    }
    catch (Exception ex)
    {
        var undoFailed = "";
        try
        {
            if (tap != null && tap.HasStarted() && !tap.HasEnded()) tap.RollBack();
        }
        catch (Exception undo) { undoFailed = undo.Message ?? "no message"; }
        refused.Add(string.Format("{0}: {1}{2}", terminal.Id, ex.Message, undoFailed.Length > 0
            ? ". Taking the tap back failed too: \"" + undoFailed + "\" - check the model and use Undo"
            : ". Nothing is left for this terminal"));
    }
}

// AFTER. One regeneration, so a terminal Revit moves as part of a tap is read
// where it ended up rather than where the call left it pending.
var furthestMm = 0.0;
if (called > 0)
{
    doc.Regenerate();

    var looked = new HashSet<ElementId>();
    foreach (var terminal in elements)
    {
        if (terminal == null || !looked.Add(terminal.Id)) continue;

        XYZ was;
        if (!pointBefore.TryGetValue(terminal.Id, out was)) { notMeasured.Add(terminal.Id); continue; }

        var fresh = doc.GetElement(terminal.Id);
        var now = pointOf(fresh);
        if (now == null) { notMeasured.Add(terminal.Id); continue; }

        var shifted = !now.IsAlmostEqualTo(was);

        var turned = false;
        var turnedDegrees = 0.0;
        XYZ facedBefore;
        var facingNow = facingOf(fresh);
        if (facingNow != null && facingBefore.TryGetValue(terminal.Id, out facedBefore))
        {
            turned = !facingNow.IsAlmostEqualTo(facedBefore);
            if (turned) turnedDegrees = facedBefore.AngleTo(facingNow) * 180.0 / Math.PI;
        }

        if (!shifted && !turned) continue;

        var distanceMm = was.DistanceTo(now) * 304.8;
        if (distanceMm > furthestMm) furthestMm = distanceMm;

        moved.Add(string.Format("{0}: moved {1:0.0} mm (x {2:+0.0;-0.0;0.0}, y {3:+0.0;-0.0;0.0}, "
            + "z {4:+0.0;-0.0;0.0}){5}",
            terminal.Id, distanceMm,
            (now.X - was.X) * 304.8, (now.Y - was.Y) * 304.8, (now.Z - was.Z) * 304.8,
            turned ? string.Format(", turned {0:0.0} degrees", turnedDegrees) : ""));
    }
}

// VERSION 8 (row 5b-3133): each kind counted by itself. Version 7 said "0 terminal(s)
// joined to a duct" beside five joined sprinklers, and counted them "already connected".
var headsJoinedBefore = alreadyConnected.Count(id => headsSeen.Contains(id));
var headsRefused = headsSeen.Count(id => refused.Any(r => r.StartsWith(id + ":") || r.StartsWith(id + " (")));
if (headsSeen.Count == 0 || airTerminals > 0 || refused.Count > headsRefused)
    findings.Add(string.Format("{0} terminal(s) joined to a duct. {1} were already connected, {2} had no duct "
        + "within {3:0} mm, {4} were refused{5}", connected, alreadyConnected.Count - headsJoinedBefore,
        noDuctNear.Count, maxDistanceMm, refused.Count - headsRefused,
        connected == 0 ? "" : ". CHECK THE RESULT with TRACE_CONNECTIVITY rather than trusting this count"));
if (ratio > 0 && airTerminals > 0)
    findings.Add(string.Format("slope '{0}' did nothing for the {1} air terminal(s): a tap on a duct has no arm to lay to a fall",
        slopeText, airTerminals));

if (headsSeen.Count > 0)
{
    // VERSION 2 - CREATE_FIXTURE_BRANCHES' sentence, said only when a head was handed in.
    findings.Add(string.Format("{0} of {1} sprinkler or fixture head(s) branched and joined at the head; {2} already "
        + "connected, {3} refused, {4} had no main within {5:0} mm in the direction they face{6}",
        branched, headsSeen.Count, headsJoinedBefore, headsRefused, noMainNear.Count, maxDistanceMm,
        branched == 0 ? "" : ". NO FITTING IS MADE HERE: run FIT_MEP_JOINTS on the branches for the elbows and the taps or "
            + "tees, then TRACE_CONNECTIVITY to prove it"));
    // `connected` is everything this call joined, a head as much as a terminal.
    connected += branched;
    // VERSION 7 (row 5b-2958): FIT_MEP_JOINTS reads `elements`, and this card
    // left them as `runs` only, so the step its own words asked for was refused
    // or was given the heads. The same list under both names now. With nothing
    // drawn, `elements` stays what was handed in, as it always did.
    if (runs.Count > 0)
    {
        elements = runs;
        findings.Add(string.Format("What FIT_MEP_JOINTS takes next, {0} pipe(s) - the branches and the main(s) they land on, "
            + "left as `elements`: {1}", runs.Count, string.Join(", ", runs.Select(e => e.Id.ToString()).ToArray())));
    }
    // VERSION 7 (row 5b-2956): said, never done here - how much fall a drain
    // needs is the job's, and nothing in this card knows it.
    // VERSION 8 (row 5b-3133): the whole call, because "holding the end on the main" was
    // read as "low" and sloped an arm away from its drain. An arm is drawn riser to main.
    var levelArms = "SET_MEP_SLOPE with the job's fall, anchorEnd=end (the end on the main stays) and fallAwayFromAnchor={0}, on arm "
        + "id(s) {1}; then FIT_MEP_JOINTS with toleranceMm a little over the millimetres that reply says the ends moved, because "
        + "each riser then ends that far from its arm";
    if (levelOnDrain.Count > 0)
        findings.Add("These arms are on a drain and are level. Before the fittings: " + string.Format(levelArms, "false",
            string.Join(", ", levelOnDrain.Select(i => i.ToString()).ToArray()))
            + ". Or take this back and run it again with slope, 1% or 1:100 as the job has it: the arms are then drawn falling and the "
            + "risers to meet them");
    if (levelOnVent.Count > 0)
        findings.Add("These arms are on a vent and are level; a vent falls back to its fixture. Before the fittings: "
            + string.Format(levelArms, "true", string.Join(", ", levelOnVent.Select(i => i.ToString()).ToArray())));
    if (sloped.Count > 0)
        findings.Add(string.Format(plain, "Arms drawn at '{0}', a fall of 1 in {1:0.###}: {2}. No SET_MEP_SLOPE is needed before FIT_MEP_JOINTS",
            slopeText, ratio, string.Join("; ", sloped.ToArray())));
}

if (needsDrop.Count > 0)
{
    // VERSION 4 - the owner's wording (issue #922): a terminal Revit would move
    // is left where it was, and what it needs is said.
    // Two reasons lead here (version 5 added the second), so both are said:
    // which one a terminal had is its own line in `refused`.
    findings.Add(string.Format("{0} terminal(s) need a drop (flex or rigid), not a direct tap: Revit would either "
        + "move the terminal more than {1:0} mm to reach its duct or join it to the duct across open air. Each "
        + "was taken back and nothing was moved - {2}",
        needsDrop.Count, moveLimitMm, string.Join(", ", needsDrop.Select(i => i.ToString()).ToArray())));
}

if (moved.Count > 0)
{
    findings.Add(string.Format("{0} element(s) handed in are NOT where they were when this ran - the furthest by "
        + "{1:0.0} mm. A terminal moved more than {2:0} mm had its tap taken back, so these are within that or "
        + "were not tapped here. Look at each one in a section before keeping this", moved.Count, furthestMm,
        moveLimitMm));
}
else if (called > 0 && notMeasured.Count == 0)
{
    findings.Add("No terminal moved: every one handed in is at the same point, facing the same way, as "
        + "before the taps were made");
}

if (notMeasured.Count > 0)
{
    findings.Add(string.Format("{0} terminal(s) could not be measured before and after, so whether they "
        + "moved is NOT known - they are not counted as unmoved", notMeasured.Count));
}
