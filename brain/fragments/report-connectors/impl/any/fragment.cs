// NOT STANDALONE. Assumes `elements` and `sizeTolerance` are in scope, and
// leaves `connectorFacts`, `connections`, `openConnectors`, `flagDisagrees`,
// `noConnectors`, `connectorSummary`, `mismatched`, `unconnectedSpigots`,
// `findings`, `connectorMeasurements`, `connectorKinds` and
// `electricalOffCircuit` behind.
//
// READ ONLY. Opens no transaction and needs none.
//
// VERSION 3 (2026-11-01) - EVERY JOINT ON A PLACED FAMILY IS GRADED TOO.
// CHECK_EQUIPMENT_CONNECTORS (check-equipment-connectors) was merged into this
// card on the owner's instruction and is DEPRECATED. Its grading is carried
// here, below the description: on each FamilyInstance - equipment, terminal,
// fixture, fitting, accessory - every connector is compared with what is
// REALLY joined to it. A pipe on a duct spigot is a DOMAIN MISMATCH, its own
// class; a round-to-rectangular joint is a SHAPE CHANGE, said and not
// measured; same shape is compared per shape - diameter, or width and height -
// within `sizeTolerance` (MILLIMETRES, D-71; left out, 0); and an open spigot
// is NOTHING PLUGGED IN, counted in `unconnectedSpigots`. `mismatched` names
// each element with a domain or size mismatch, once. Its sentences are in
// MILLIMETRES, as that card's were - they are read by a person.
//
// THE SAFER RULE OF THE TWO IS KEPT. That card took the first ref in AllRefs
// that was not the unit itself as the partner, and trusted IsConnected to say
// whether anything was plugged in - so the logical MEPSystem, which AllRefs
// also carries, could be graded as the "duct" on the other side, and a spigot
// whose flag lied read as joined. Here the partner is the same physical one
// the description uses: refs owned by the element itself or by an MEPSystem
// are dropped first, and a spigot with no physical partner is OPEN whatever
// the flag says.
//
// VERSION 4 (2026-11-21, work-note item WN-4 of issue #1005) - THE
// MEASUREMENTS AS NUMBERS, NOT ONLY AS TEXT. A size filter or a connection
// planner that reads `connectorFacts` has to parse a sentence to get a
// diameter back. `connectorMeasurements` holds each connector's numbers, one
// entry a number, keyed "<element id>/<connector number>/<measure>": the
// connector number counts the element's connectors from 1 in the order Revit
// lists them - the same number `findings` uses - and the measures are
// diameterMm on a round connector, widthMm and heightMm on a rectangular or
// oval one, xMm, yMm and zMm for where it sits (MILLIMETRES from Revit's
// internal origin, the unit in each key's own name, since a bare double is
// not converted at the boundary), and facingX, facingY and facingZ for the
// way it faces (a unit vector, no unit). A measure Revit will not give is
// LEFT OUT, never written as 0 - an electrical connector has no size, so it
// has no size keys. `connectorKinds` holds "<element id>/<connector number>"
// -> its domain, system and shape in the words `connectorFacts` uses, so
// every connector has an entry even where no number could be read. The text
// outputs are unchanged.
//
// THE FLAG IS REPORTED, NEVER TRUSTED.
//
// `Connector.IsConnected` has been true in a real model with nothing joined to
// it. A run traced from the flag comes back complete while the air stops at a
// gap - the worst kind of wrong answer, because it is confident. The partner
// list is therefore built from `AllRefs` and the flag is only compared against
// it afterwards: where they disagree the element is named, so the disagreement
// is a finding rather than a silent choice made here.
//
// WHAT COUNTS AS A PARTNER.
//
// `AllRefs` carries four kinds of reference and only one of them is a
// physical joint:
//
//   the connector's own element   itself, and joining a thing to itself is not
//                                 a connection
//   an MEPSystem                  the LOGICAL system this connector belongs
//                                 to. Counting it would make every connector
//                                 on a named system read as connected, which
//                                 is the same false positive the flag gives
//   insulation or lining          what WRAPS the run, a reference and no joint
//                                 (version 7)
//   another element               the joint. This is the only one kept
//
// SIZE THROWS RATHER THAN RETURNING ZERO.
//
// `Radius` exists only on a round connector, `Width` and `Height` only on a
// rectangular one, and asking the wrong one throws on every release. An
// electrical connector has no profile at all. Each is guarded separately, and
// a connector whose size cannot be read is still reported with its domain and
// direction - which is what the caller came for - rather than being dropped.
//
// WHICH AIR, WHICH WATER.
//
// The first thing a modeller asks of a connector is which system it serves -
// "put the SUPPLY connector 2000 from the wall" - and until 2026-09-23 this
// said `DomainHvac` and stopped there. So a duct connector now carries its
// `DuctSystemType` and a pipe connector its `PipeSystemType`, straight after
// the domain: "DomainHvac SupplyAir". Each property THROWS on a connector of
// any other domain - InvalidOperationException, documented the same on every
// release 2020 to 2027 - so each is asked only inside its own domain, and one
// that still cannot be read says "system unavailable" rather than vanishing: a
// missing word would read as a connector with no system at all.
//
// It is Revit's "instantaneous system type at this connector, calculated
// according to system", and the API says an unconnected connector's is
// undefined - yet an OPEN connector read SupplyAir in Project1 on Revit
// 2024 (2026-09-23). What the open end of a duct says has not been read
// on a real model yet; `UndefinedSystemType` is Revit's word for none, and it
// is printed as it comes.
//
// VERSION 5 (2026-12-01, row 5b-2118) - AN ELECTRICAL CONNECTOR SAYS ITS
// SYSTEM, AND "Invalid" IS NO LONGER PRINTED AS ITS SHAPE. On Revit 2020 the
// Power Balanced connector (230 V, 1 pole) of a placed fan coil unit read
// "DomainElectrical, Invalid, size unavailable". The "Invalid" was not a
// system at all: it was `Connector.Shape`, which on a connector with no
// profile returns `ConnectorProfileType.Invalid` rather than throwing, and
// was printed in the shape's place - while the electrical system type was
// never asked (until version 4 this note said so). Now an electrical
// connector carries `Connector.ElectricalSystemType` after its domain, asked
// only inside that domain as the duct and pipe ones are ("DomainElectrical
// PowerBalanced"); a profile Revit calls Invalid is said as "no profile", and
// a connector with no profile has "no size" rather than "size unavailable" -
// nothing failed to read, there is nothing to read. Every other connector
// reads word for word as version 4 read it.
//
// VERSION 6 (2026-12-18, row 5b-2283) - AN ELECTRICAL CONNECTOR IS NOT A
// SPIGOT. On Revit 2024 a VAV unit's power connector, in a test project with
// no circuits, was graded as a duct spigot: "connector 3 [(size unreadable)]:
// NOTHING PLUGGED IN. No clash test and no connectivity walk will flag this",
// and counted in `unconnectedSpigots`. A power or data connector has no size,
// and it is not joined by a duct or pipe but put on a CIRCUIT - which is an
// MEPSystem, the one kind of ref this card drops before it looks for a
// partner, so even a circuited connector read as nothing plugged in. Now an
// electrical connector on a placed family is graded on its own: on a circuit
// (an ElectricalSystem among its refs, named) or NOT ON A CIRCUIT, said as
// normal until the electrical design circuits it, with no size, counted in
// `electricalOffCircuit` and never in `unconnectedSpigots`. Its fact line
// names the circuit where there is one. Duct, pipe, cable tray and conduit
// connectors read and grade word for word as version 5.
//
// VERSION 7 (2026-12-28, row 5b-2932) - INSULATION IS NOT A JOINT, AND A SIZE IS
// SAID AS THE PROJECT SHOWS IT. On Revit 2024 the open end of an insulated duct
// was "joined to" its own insulation, so `openConnectors` read 0 on a run open at
// that end. A ref of the type Reference, or one owned by insulation or lining, is
// said apart ("wrapped in ...") and never counted as a partner. The fact lines
// gave feet in a millimetre project; they are now written by Revit in the
// project's own units, a round connector by its diameter.
// `connectorMeasurements` is unchanged, in millimetres.
//
// THE WHOLE ANSWER ALSO COMES BACK AS ONE STRING.
//
// A reply prints a dictionary as its size and nothing else. Through a chat
// this answered `connectorFacts 1 entry(ies)` - where each connector sits,
// which way it faces and what it is, the one thing this fragment is for, could
// not be seen at all (Project1, Revit 2024, 2026-09-23). `connectorSummary` is
// every line of `connectorFacts`, element by element, joined into one string,
// which a reply prints whole. The three dictionaries are left exactly as they
// were, for anything that reads them after this.
//
// It is EMPTY when nothing had a connector, never a sentence saying so. The
// proving tool reads an empty string as nothing found and any sentence as a
// shape it cannot count, so a note there would turn a correct empty answer
// into a failed negative case. `noConnectors` already says what was looked at.
//
// It STOPS AFTER 50 CONNECTORS and says how many it left out. A tool answers a
// question and never returns the model (D-26): every connector on three
// thousand ducts is the best part of a megabyte of text nobody reads. It stops at
// a whole element, the first element is always listed in full, and the last
// part says how many elements and connectors were not listed. `connectorFacts`
// still holds every one of them.
//
// THE UNITS ARE THE PROJECT'S, written by Revit itself and never worked out here
// (version 7). Whoever wants a number to reckon with reads `connectorMeasurements`.

var connectorFacts = new Dictionary<ElementId, IList<string>>();
var connectorMeasurements = new Dictionary<string, double>();
var connectorKinds = new Dictionary<string, string>();
var connections = new Dictionary<ElementId, IList<ElementId>>();
var openConnectors = new Dictionary<ElementId, int>();
var flagDisagrees = new List<ElementId>();
var noConnectors = new List<ElementId>();

// ---- VERSION 3: the grading, from CHECK_EQUIPMENT_CONNECTORS.
//
// MILLIMETRES IN, FEET INSIDE (D-71). The add-in converts an XYZ at the
// boundary and cannot convert a bare double, so the tolerance is converted
// here, once, before it is used. A negative one grades no size at all and says
// so, rather than calling every joint a mismatch.
const double MillimetresPerFoot = 304.8;
var gradeSizes = !(sizeTolerance < 0) && !double.IsNaN(sizeTolerance);
var toleranceFeet = gradeSizes ? sizeTolerance / MillimetresPerFoot : 0;
var mismatched = new List<ElementId>();
var unconnectedSpigots = 0;
var electricalOffCircuit = 0;
var findings = new List<string>();
var gradeLines = new List<string>();
var gradeLeft = 0;
var unitsGraded = 0;
Action<string> grade = line =>
{
    // A tool answers a question and never returns the model (D-26): the first
    // 100 sentences are kept, and the rest are counted.
    if (gradeLines.Count < 100) gradeLines.Add(line); else gradeLeft++;
};
Func<Connector, string> describeMm = connector =>
{
    try
    {
        if (connector.Shape == ConnectorProfileType.Round)
        {
            return string.Format("round {0:0} mm dia", connector.Radius * 2 * MillimetresPerFoot);
        }
        if (connector.Shape == ConnectorProfileType.Rectangular
            || connector.Shape == ConnectorProfileType.Oval)
        {
            return string.Format("{0} {1:0} x {2:0} mm",
                connector.Shape == ConnectorProfileType.Oval ? "oval" : "rect",
                connector.Width * MillimetresPerFoot, connector.Height * MillimetresPerFoot);
        }
    }
    catch { }
    return "(size unreadable)";
};

// VERSION 7: a size or a place as this project shows it, with its unit. A duct, a
// pipe, a tray and a conduit each have a size unit of their own, and a place is a
// length. Where Revit will not write it, millimetres, said as such.
Func<Connector, double, bool, string> asShown = (connector, feet, isSize) =>
{
    try
    {
        var withSymbol = new FormatValueOptions();
        withSymbol.AppendUnitSymbol = true;
        var kind = isSize ? connector.Domain : Domain.DomainUndefined;
        var units = connector.Owner.Document.GetUnits();
#if REVIT2020
        var spec = kind == Domain.DomainHvac ? UnitType.UT_HVAC_DuctSize
            : kind == Domain.DomainPiping ? UnitType.UT_PipeSize
            : kind == Domain.DomainCableTrayConduit
                ? (connector.Shape == ConnectorProfileType.Round ? UnitType.UT_Electrical_ConduitSize : UnitType.UT_Electrical_CableTraySize)
            : UnitType.UT_Length;
        var words = UnitFormatUtils.Format(units, spec, feet, false, false, withSymbol);
#else
        var spec = kind == Domain.DomainHvac ? SpecTypeId.DuctSize
            : kind == Domain.DomainPiping ? SpecTypeId.PipeSize
            : kind == Domain.DomainCableTrayConduit
                ? (connector.Shape == ConnectorProfileType.Round ? SpecTypeId.ConduitSize : SpecTypeId.CableTraySize)
            : SpecTypeId.Length;
        var words = UnitFormatUtils.Format(units, spec, feet, false, withSymbol);
#endif
        if (!string.IsNullOrEmpty(words)) return words;
    }
    catch { }
    return (feet * MillimetresPerFoot).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " mm";
};

foreach (var element in elements)
{
    if (element == null) continue;

    // Two different homes for the same thing: a duct or pipe carries its own
    // manager, a piece of equipment carries one inside its MEP model. An
    // element with neither is not a failure - a wall has no connectors and
    // saying so is the honest answer.
    ConnectorManager manager = null;
    var curve = element as MEPCurve;
    if (curve != null) { try { manager = curve.ConnectorManager; } catch { } }
    if (manager == null)
    {
        var instance = element as FamilyInstance;
        if (instance != null && instance.MEPModel != null)
        {
            try { manager = instance.MEPModel.ConnectorManager; } catch { } 
        }
    }

    if (manager == null)
    {
        noConnectors.Add(element.Id);
        // VERSION 3: CHECK_EQUIPMENT_CONNECTORS's two sentences, kept apart -
        // nothing to connect, and a family that can never join a system.
        if (!(element is FamilyInstance))
            grade(string.Format("{0} (id {1}): not a placed family instance or an MEP run - it has no "
                + "connectors", element.Name, element.Id));
        else
            grade(string.Format("{0} (id {1}): no MEP model at all. A Generic Model used as equipment, "
                + "or a placeholder - it can never join a system", element.Name, element.Id));
        continue;
    }

    // VERSION 3: only a placed family is graded - its spigots against what is
    // bolted on. A duct's or pipe's own ends are described and not graded, so
    // a joint between two elements handed in together is judged once, from the
    // family's side.
    var unit = curve == null ? element as FamilyInstance : null;
    var index = 0;
    var unitMismatched = false;

    var facts = new List<string>();
    var partners = new List<ElementId>();
    int open = 0;
    bool flagSaysConnected = false;
    bool anyRealPartner = false;

    ConnectorSet set = null;
    try { set = manager.Connectors; } catch { }
    if (set == null) { noConnectors.Add(element.Id); continue; }

    foreach (Connector connector in set)
    {
        if (connector == null) continue;
        index++;

        var mine = new List<ElementId>();
        // VERSION 3: the first physical partner's own connector, which is what
        // a joint is graded against - through a transition, the FITTING.
        Connector partner = null;
        // VERSION 7: what wraps it, never a partner. Insulation handed in itself
        // is still described by what it lies on, as before.
        var wrappedIn = new List<ElementId>();
        try
        {
            foreach (Connector reference in connector.AllRefs)
            {
                if (reference == null) continue;
                Element owner = null;
                try { owner = reference.Owner; } catch { }
                if (owner == null) continue;
                if (owner.Id == element.Id) continue;
                if (owner is MEPSystem) continue;
                if (!(element is InsulationLiningBase))
                {
                    var noJoint = owner is InsulationLiningBase;
                    try { if (reference.ConnectorType == ConnectorType.Reference) noJoint = true; } catch { }
                    if (noJoint) { if (!wrappedIn.Contains(owner.Id)) wrappedIn.Add(owner.Id); continue; }
                }
                mine.Add(owner.Id);
                if (partner == null) partner = reference;
            }
        }
        catch { }

        bool flag = false;
        try { flag = connector.IsConnected; } catch { }
        if (flag) flagSaysConnected = true;
        if (mine.Count > 0) anyRealPartner = true; else open++;

        // Every read below is independent, because one that throws must not
        // cost the reader the ones that would have worked.
        string domain = "unknown domain";
        try { domain = connector.Domain.ToString(); } catch { }

        // WHICH AIR, WHICH WATER - the note at the top says why each system
        // type is asked only inside its own domain.
        string system = "";
        bool hvac = false;
        bool piping = false;
        bool electrical = false;
        try
        {
            hvac = connector.Domain == Domain.DomainHvac;
            piping = connector.Domain == Domain.DomainPiping;
            electrical = connector.Domain == Domain.DomainElectrical;
        }
        catch { }
        if (hvac)
        {
            system = "system unavailable";
            try { system = connector.DuctSystemType.ToString(); } catch { }
        }
        else if (piping)
        {
            system = "system unavailable";
            try { system = connector.PipeSystemType.ToString(); } catch { }
        }
        else if (electrical)
        {
            // VERSION 5: the electrical system type, asked only in its domain.
            system = "system unavailable";
            try { system = connector.ElectricalSystemType.ToString(); } catch { }
        }
        if (system.Length > 0) domain += " " + system;

        string shape = "no profile";
        string size = "size unavailable";
        try
        {
            // VERSION 5: a connector with no profile is said to have none -
            // Revit returns Invalid for it rather than throwing.
            if (connector.Shape == ConnectorProfileType.Invalid)
                size = "no size";
            else
                shape = connector.Shape.ToString();
            if (connector.Shape == ConnectorProfileType.Round)
                size = "diameter " + asShown(connector, connector.Radius * 2, true);
            else if (connector.Shape == ConnectorProfileType.Rectangular ||
                     connector.Shape == ConnectorProfileType.Oval)
                size = asShown(connector, connector.Width, true) + " x " +
                       asShown(connector, connector.Height, true);
        }
        catch { }

        string origin = "no origin";
        string facing = "no direction";
        try
        {
            var point = connector.Origin;
            origin = "at (" + asShown(connector, point.X, false) + ", " +
                     asShown(connector, point.Y, false) + ", " + asShown(connector, point.Z, false) + ")";
        }
        catch { }
        try
        {
            // BasisZ is the way the connector FACES - the direction a duct
            // leaves it. It is the number that decides whether a spigot is
            // usable, and it is not in any schedule.
            var direction = connector.CoordinateSystem.BasisZ;
            facing = "facing (" + direction.X.ToString("0.##") + ", " +
                     direction.Y.ToString("0.##") + ", " + direction.Z.ToString("0.##") + ")";
        }
        catch { }

        // VERSION 4: the same reads as numbers, each on its own so one that
        // throws costs only itself. Millimetres, as the keys say.
        var measured = element.Id.ToString() + "/" + index;
        connectorKinds[measured] = domain + ", " + shape;
        try
        {
            if (connector.Shape == ConnectorProfileType.Round)
                connectorMeasurements[measured + "/diameterMm"] = connector.Radius * 2 * MillimetresPerFoot;
            else if (connector.Shape == ConnectorProfileType.Rectangular
                     || connector.Shape == ConnectorProfileType.Oval)
            {
                var wide = connector.Width * MillimetresPerFoot;
                var high = connector.Height * MillimetresPerFoot;
                connectorMeasurements[measured + "/widthMm"] = wide;
                connectorMeasurements[measured + "/heightMm"] = high;
            }
        }
        catch { }
        try
        {
            var at = connector.Origin;
            connectorMeasurements[measured + "/xMm"] = at.X * MillimetresPerFoot;
            connectorMeasurements[measured + "/yMm"] = at.Y * MillimetresPerFoot;
            connectorMeasurements[measured + "/zMm"] = at.Z * MillimetresPerFoot;
        }
        catch { }
        try
        {
            var way = connector.CoordinateSystem.BasisZ;
            connectorMeasurements[measured + "/facingX"] = way.X;
            connectorMeasurements[measured + "/facingY"] = way.Y;
            connectorMeasurements[measured + "/facingZ"] = way.Z;
        }
        catch { }

        // VERSION 6: the circuit an electrical connector is on - a circuit is
        // an MEPSystem, so the partner walk above drops it on purpose.
        string circuit = null;
        if (electrical)
        {
            try
            {
                foreach (Connector reference in connector.AllRefs)
                {
                    if (reference == null) continue;
                    var onCircuit = reference.Owner as ElectricalSystem;
                    if (onCircuit == null) continue;
                    circuit = "circuit \"" + onCircuit.Name + "\" (id " + onCircuit.Id + ")";
                    break;
                }
            }
            catch { circuit = null; }
        }

        string joined = mine.Count > 0
            ? "joined to " + string.Join(", ", mine.Select(id => id.ToString()).ToArray())
            : (circuit != null ? "on " + circuit + ", no physical joint" : "OPEN");
        if (wrappedIn.Count > 0)
            joined += ", wrapped in " + string.Join(", ", wrappedIn.Select(id => id.ToString()).ToArray());

        facts.Add(domain + ", " + shape + ", " + size + ", " + origin + ", " + facing +
                  ", " + joined + " (IsConnected flag: " + flag.ToString() + ")");

        foreach (var id in mine) if (!partners.Contains(id)) partners.Add(id);

        // ---- VERSION 3: GRADE THIS JOINT, on a placed family only.
        if (unit == null) continue;

        // VERSION 6: an electrical connector is graded as one, never as a
        // spigot - no size, and a circuit is its connection.
        if (electrical && partner == null)
        {
            if (circuit == null)
            {
                electricalOffCircuit++;
                grade(string.Format("{0} (id {1}) connector {2} [electrical, {3}]: not on a circuit. Normal "
                    + "until the electrical design circuits it - an electrical connector has no size and is "
                    + "not a duct or pipe spigot, so it is not counted as one",
                    element.Name, element.Id, index, system));
            }
            continue;
        }

        var spigot = describeMm(connector);

        if (partner == null)
        {
            // OPEN, decided by what is physically joined and never by the
            // flag - the safer of the two cards' rules.
            unconnectedSpigots++;
            grade(string.Format("{0} (id {1}) connector {2} [{3}]: NOTHING PLUGGED IN{4}. No clash test "
                + "and no connectivity walk will flag this - the services that ARE connected trace perfectly",
                element.Name, element.Id, index, spigot,
                flag ? " - though its IsConnected flag says joined" : ""));
            continue;
        }

        var theirs = describeMm(partner);
        string ownerName = "element";
        try
        {
            if (partner.Owner != null && partner.Owner.Category != null) ownerName = partner.Owner.Category.Name;
        }
        catch { }

        // Domain first: a different kind of wrong, never a tolerance.
        var domainClash = false;
        try { domainClash = connector.Domain != partner.Domain; }
        catch { }
        if (domainClash)
        {
            unitMismatched = true;
            string mineDomain = "unknown domain";
            string theirDomain = "unknown domain";
            try { mineDomain = connector.Domain.ToString(); } catch { }
            try { theirDomain = partner.Domain.ToString(); } catch { }
            grade(string.Format("{0} (id {1}) connector {2}: DOMAIN MISMATCH - {3} joined to a {4} ({5}). "
                + "Not a tolerance problem; usually the wrong family was placed",
                element.Name, element.Id, index, mineDomain, theirDomain, ownerName));
            continue;
        }

        // Shape next, never compared as one number. A connector with no
        // profile - an electrical one - throws on Shape and has no size to
        // grade; the domain above is all there is to compare.
        ConnectorProfileType myShape;
        ConnectorProfileType theirShape;
        try { myShape = connector.Shape; theirShape = partner.Shape; }
        catch { continue; }
        if (myShape != theirShape)
        {
            grade(string.Format("{0} (id {1}) connector {2}: SHAPE CHANGE - {3} onto {4} ({5}). May be a "
                + "correct transition; it should be a decision rather than an accident",
                element.Name, element.Id, index, spigot, theirs, ownerName));
            continue;
        }
        if (!gradeSizes) continue;

        // Size, per shape. The 1e-9 ft is floating noise, not a tolerance.
        var differs = false;
        var detail = "";
        try
        {
            if (myShape == ConnectorProfileType.Round)
            {
                var delta = Math.Abs(connector.Radius - partner.Radius) * 2;
                differs = delta > toleranceFeet + 1e-9;
                detail = string.Format("{0:0.#} mm on diameter", delta * MillimetresPerFoot);
            }
            else if (myShape == ConnectorProfileType.Rectangular || myShape == ConnectorProfileType.Oval)
            {
                var dw = Math.Abs(connector.Width - partner.Width);
                var dh = Math.Abs(connector.Height - partner.Height);
                differs = dw > toleranceFeet + 1e-9 || dh > toleranceFeet + 1e-9;
                detail = string.Format("{0:0.#} mm wide, {1:0.#} mm high",
                    dw * MillimetresPerFoot, dh * MillimetresPerFoot);
            }
        }
        catch { differs = false; }

        if (differs)
        {
            unitMismatched = true;
            grade(string.Format("{0} (id {1}) connector {2}: SIZE MISMATCH - spigot {3}, {4} is {5}. Out by "
                + "{6}. Revit builds it with a transition and nobody sees it until the airflow does not "
                + "arrive", element.Name, element.Id, index, spigot, ownerName, theirs, detail));
        }
    }

    if (unitMismatched && !mismatched.Contains(element.Id)) mismatched.Add(element.Id);

    if (facts.Count == 0) { noConnectors.Add(element.Id); continue; }
    if (unit != null) unitsGraded++;

    connectorFacts[element.Id] = facts;
    connections[element.Id] = partners;
    openConnectors[element.Id] = open;

    // The disagreement, in the only direction that misleads anybody: the flag
    // claiming a joint that is not there. The opposite - a real partner with
    // the flag down - has not been seen, and would be reported here too.
    if (flagSaysConnected != anyRealPartner) flagDisagrees.Add(element.Id);
}

// THE WHOLE ANSWER AS ONE STRING - the note at the top says why. Walked in the
// order the elements were handed in, rather than in the dictionary's, and
// built inside this block so its working values stay out of the answer: the
// host reports every top-level variable a fragment leaves in scope, and a
// `shown` or a `listed` there would read as something this fragment found.
var connectorSummary = "";
if (connectorFacts.Count > 0)
{
    int limit = 50;
    int shown = 0;
    int leftElements = 0;
    int leftConnectors = 0;
    var parts = new List<string>();
    var listed = new HashSet<ElementId>();

    foreach (var element in elements)
    {
        if (element == null || !listed.Add(element.Id)) continue;
        IList<string> lines;
        if (!connectorFacts.TryGetValue(element.Id, out lines)) continue;

        // Whole elements only, and never the first one left out: one
        // element's connectors are the answer to "what does this have", and
        // half of them would answer a different question.
        if (leftElements > 0 || (parts.Count > 0 && shown + lines.Count > limit))
        {
            leftElements++;
            leftConnectors += lines.Count;
            continue;
        }

        parts.Add("element " + element.Id.ToString() + ": " +
                  string.Join(" ; ", lines.ToArray()));
        shown += lines.Count;
    }

    if (leftElements > 0)
        parts.Add(leftElements + " more element(s) with " + leftConnectors +
                  " connector(s) not listed here - select fewer to see them");

    connectorSummary = string.Join("  ||  ", parts.ToArray());
}

// ---- VERSION 3: THE GRADING'S OWN SENTENCES, the summary first - in
// CHECK_EQUIPMENT_CONNECTORS's words, with its warning that every size is what
// the FAMILY declares.
findings.Add(string.Format("{0} placed family instance(s) graded: {1} with a mismatched joint, {2} "
    + "spigot(s) with nothing physically plugged in, {4} electrical connector(s) not on a circuit{3}. Sizes are what the FAMILY declares - check one unit "
    + "of each type against its datasheet once, or every result agrees with itself and is wrong together",
    unitsGraded, mismatched.Count, unconnectedSpigots,
    gradeSizes
        ? (sizeTolerance > 0 ? string.Format(", sizes compared within {0:0.#} mm", sizeTolerance) : ", sizes compared exactly")
        : ". NO SIZE WAS GRADED: a sizeTolerance of " + sizeTolerance + " mm is not a tolerance - give 0 or more",
    electricalOffCircuit));
findings.AddRange(gradeLines);
if (gradeLeft > 0)
    findings.Add(gradeLeft + " more sentence(s) not listed here - select fewer to see them. `mismatched` "
        + "still names every element with a mismatched joint");
