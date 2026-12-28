// NOT STANDALONE. Assumes `elements` and `maximumVelocity` are in scope; leaves
// `velocity`, `revitSays`, `overLimit`, `disagrees`, `noFlow`, `lined`,
// `notMeasured` and `findings` behind.
//
// READ ONLY. Opens no transaction and needs none.
//
// VERSION 4 (2026-12-28, FRAGMENT-ISSUES row 5b-2911) - AN OPEN END MAKES THE
// FLOW TOO LOW, AND THAT IS SAID. Revit lets part of the air in at every open
// end of a system: a 200 L/s diffuser on a branch open at its far end gave the
// branch a Flow of 126.2 L/s (Revit 2024), and the speed worked out from it read
// low with not a word. Now the open ends of the systems these ducts are in are
// counted and named in `findings`. No number changes for it and nothing is
// refused: which end the system is fed from is the modeller's to know.
//
// VERSION 3 (2026-12-27, FRAGMENT-ISSUES row 5b-2520) - A LINED DUCT IS MEASURED
// INSIDE ITS LINING. Width, Height and Diameter are the OUTSIDE of the lining;
// the air has what Revit calls the Free Size. Version 2 divided by the outside,
// so every lined duct read too slow and was missing from `overLimit`: a 14x4 in
// with 25 mm of lining came out at 9.144 m/s where Revit says 20.950 (Revit
// 2024). The lining's thickness now comes off both sides of whatever shape it
// is. It is read as a number: the text of Free Size is rounded, and an inch for
// 25 mm is already past the tolerance below. The duct's own Lining Thickness is
// asked first, and where that is absent or nought the lining elements on the
// duct are, so a lining the duct does not mention is still found. A duct whose
// lining cannot be read, or leaves no free area, is given no speed and named.
// Without a lining, nothing taken off is 0.0 and the figure is version 2's.
//
// VERSION 2 (2026-12-21) - AN OVAL DUCT IS NOT A RECTANGLE. It carries a width
// and a height too, so version 1 gave it width x height: too much area, the
// velocity a tenth too low on a 600x300, and the duct in `disagrees` as if its
// size had changed since the system was calculated. Its area is now a flat
// oval's - straight sides and two half-round ends: (long - short) x short, and
// a circle of the short side. Asked by the duct TYPE's own shape, because an
// oval can carry a diameter as well (REPORT_DUCT_WEIGHT's rule).
//
// COMPUTED FROM FLOW AND AREA, AND REVIT'S OWN VALUE READ ALONGSIDE IT.
//
// This repository's standing rule is that Revit's reported values describe
// intent. `RBS_VELOCITY` is derived from the size and the flow the system last
// calculated, and a duct resized afterwards keeps reporting the old figure -
// which looks entirely correct on a schedule. Computing it from the geometry
// and the flow gives a second number from the same model, and a disagreement
// is the finding.
//
// UNITS ARE ARITHMETIC (D-20), NOT UnitUtils, which was rewritten in 2021:
//
//   flow      internal is CUBIC FEET PER SECOND
//   size      internal is DECIMAL FEET
//   so        flow / area is FEET PER SECOND
//   and       1 ft = 0.3048 m exactly, by definition of the international inch
//
// ROUND, OVAL AND RECTANGULAR EACH NEED THEIR OWN ARITHMETIC. The oval is asked
// for first, by the duct type's shape; then the diameter, because a round duct
// carries no width or height; anything with neither is named rather than
// assigned an area.
//
// NO FLOW IS NOT ZERO VELOCITY. A duct not yet in a calculated system has no
// flow, and dividing gives 0.0 - which reads as "well within limits" on the
// one duct nobody has connected yet.

var velocity = new Dictionary<ElementId, double>();
var revitSays = new Dictionary<ElementId, double>();
var overLimit = new List<ElementId>();
var disagrees = new List<ElementId>();
var noFlow = new List<ElementId>();
var lined = new List<ElementId>();
var notMeasured = new List<ElementId>();
var findings = new List<string>();

const double MetresPerFoot = 0.3048;

// Two velocities more than a tenth of a metre per second apart are reporting
// different states of the model, not rounding.
const double DisagreementMs = 0.1;

// VERSION 3: how thick the lining is, in Revit's feet - 0.0 with none, and -1.0
// where there may be one and it could not be read.
Func<Element, double> liningOf = one =>
{
    var own = one.get_Parameter(BuiltInParameter.RBS_REFERENCE_LINING_THICKNESS);
    if (own != null && own.HasValue && own.StorageType == StorageType.Double && own.AsDouble() > 0.0)
        return own.AsDouble();

    ICollection<ElementId> layers;
    // Revit lines ducts, fittings and accessories, and refuses the question for
    // anything else - a flex duct. A DUCT that would not answer is not "none".
    try { layers = InsulationLiningBase.GetLiningIds(one.Document, one.Id); }
    catch (Exception) { return one is Duct ? -1.0 : 0.0; }
    if (layers == null) return 0.0;

    var thick = 0.0;
    foreach (var id in layers)
    {
        var layer = one.Document.GetElement(id) as DuctLining;
        if (layer == null) continue;
        try { thick += layer.Thickness; }
        catch (Exception) { return -1.0; }
    }
    return thick;
};

var liningNotRead = new List<string>();
var allLining = new List<string>();
var worstApart = 0.0;
var worstWords = "";

foreach (var element in elements)
{
    if (element == null) continue;
    if (velocity.ContainsKey(element.Id) || noFlow.Contains(element.Id) || notMeasured.Contains(element.Id)) continue;

    var flowParameter = element.get_Parameter(BuiltInParameter.RBS_DUCT_FLOW_PARAM);
    if (flowParameter == null || !flowParameter.HasValue
        || flowParameter.StorageType != StorageType.Double)
    {
        noFlow.Add(element.Id);
        continue;
    }

    var flow = flowParameter.AsDouble();          // cubic feet per second
    if (flow <= 0.0)
    {
        noFlow.Add(element.Id);
        continue;
    }

    // Off both sides of every size below (version 3).
    var lining = liningOf(element);
    if (lining < 0.0)
    {
        notMeasured.Add(element.Id);
        liningNotRead.Add(element.Id.ToString());
        continue;
    }
    var bothSides = 2.0 * lining;
    var outside = "";

    // Area, in square feet.
    var area = 0.0;

    // VERSION 2: is it an oval? The duct type says so outright.
    var isOval = false;
    try
    {
        var ductType = element.Document.GetElement(element.GetTypeId()) as DuctType;
        isOval = ductType != null && ductType.Shape == ConnectorProfileType.Oval;
    }
    catch (Exception) { isOval = false; }

    var diameter = element.get_Parameter(BuiltInParameter.RBS_CURVE_DIAMETER_PARAM);
    if (!isOval && diameter != null && diameter.HasValue
        && diameter.StorageType == StorageType.Double && diameter.AsDouble() > 0.0)
    {
        var across = diameter.AsDouble() - bothSides;
        var radius = across / 2.0;
        area = across > 0.0 ? Math.PI * radius * radius : 0.0;
        outside = Math.Round(diameter.AsDouble() * 304.8) + " mm round";
    }
    else
    {
        var width = element.get_Parameter(BuiltInParameter.RBS_CURVE_WIDTH_PARAM);
        var height = element.get_Parameter(BuiltInParameter.RBS_CURVE_HEIGHT_PARAM);
        if (width != null && width.HasValue && height != null && height.HasValue
            && width.StorageType == StorageType.Double
            && height.StorageType == StorageType.Double)
        {
            var longSide = Math.Max(width.AsDouble(), height.AsDouble()) - bothSides;
            var shortSide = Math.Min(width.AsDouble(), height.AsDouble()) - bothSides;
            // What is left of an oval inside an even lining is an oval again.
            area = shortSide <= 0.0 ? 0.0 : isOval
                ? (longSide - shortSide) * shortSide + Math.PI * shortSide * shortSide / 4.0
                : longSide * shortSide;
            if (width.AsDouble() > 0.0 && height.AsDouble() > 0.0)
                outside = Math.Round(width.AsDouble() * 304.8) + "x" + Math.Round(height.AsDouble() * 304.8) + " mm";
        }
    }

    if (area <= 0.0 && lining > 0.0 && outside.Length > 0)
    {
        // Sized, and the lining takes all of it: not a duct with no size.
        notMeasured.Add(element.Id);
        allLining.Add(element.Id + " (" + outside + ", " + Math.Round(lining * 304.8, 1).ToString("0.#") + " mm of lining)");
        continue;
    }

    if (area <= 0.0)
    {
        // Neither round, oval nor rectangular, or a size not filled in. Named rather
        // than given an invented area, which would produce a confident number.
        noFlow.Add(element.Id);
        continue;
    }

    var computed = (flow / area) * MetresPerFoot;
    velocity[element.Id] = computed;
    if (lining > 0.0) lined.Add(element.Id);

    if (computed > maximumVelocity) overLimit.Add(element.Id);

    // Revit's own, read for comparison only. Its absence is not a fault - it
    // is simply nothing to compare against.
    var reported = element.get_Parameter(BuiltInParameter.RBS_VELOCITY);
    if (reported == null || !reported.HasValue
        || reported.StorageType != StorageType.Double)
    {
        continue;
    }

    var theirs = reported.AsDouble() * MetresPerFoot;
    revitSays[element.Id] = theirs;

    var apart = Math.Abs(theirs - computed);
    if (apart > DisagreementMs) disagrees.Add(element.Id);
    if (apart > worstApart)
    {
        worstApart = apart;
        worstWords = element.Id + ", " + computed.ToString("0.0##") + " m/s here and " + theirs.ToString("0.0##") + " in Revit";
    }
}

// VERSION 4 (row 5b-2911): THE OPEN ENDS OF THE SYSTEMS THESE DUCTS ARE IN, in
// words, or nothing where there is none. An END connector for air with no other
// element's end, curve or surface connector joined to it. A ref to the element
// itself, to a system, or to a logical connector is not a joint - and nor is the
// INSULATION, which stands in every end's refs by a REFERENCE connector, open or
// joined (Revit 2024). IsConnected is not asked (REPORT_CONNECTORS's rule). Revit's own network of each system is read, once,
// and nothing else in the model. The same words as AUTO_SIZE_MEP.
Func<string> openEndsOfTheSystems = () =>
{
    var systems = new Dictionary<ElementId, MechanicalSystem>();
    var notRead = 0;
    foreach (var item in elements)
    {
        var run = item as MEPCurve;
        if (run == null) continue;
        try
        {
            var on = run.MEPSystem as MechanicalSystem;
            if (on != null) systems[on.Id] = on;
        }
        catch (Exception) { notRead++; }
    }

    var seen = new HashSet<ElementId>();
    var openAt = new List<ElementId>();
    var openCount = 0;
    var withNoEquipment = false;
    foreach (var system in systems.Values)
    {
        ElementSet network = null;
        try { network = system.DuctNetwork; } catch (Exception) { network = null; }
        if (network == null) { notRead++; continue; }
        var openHere = 0;
        foreach (Element part in network)
        {
            if (part == null || !seen.Add(part.Id)) continue;
            ConnectorSet itsConnectors = null;
            try
            {
                var curve = part as MEPCurve;
                var instance = part as FamilyInstance;
                if (curve != null) itsConnectors = curve.ConnectorManager.Connectors;
                else if (instance != null && instance.MEPModel != null && instance.MEPModel.ConnectorManager != null)
                    itsConnectors = instance.MEPModel.ConnectorManager.Connectors;
            }
            catch (Exception) { itsConnectors = null; }
            if (itsConnectors == null) { notRead++; continue; }

            var openOnPart = 0;
            foreach (Connector connector in itsConnectors)
            {
                try
                {
                    if (connector.ConnectorType != ConnectorType.End || connector.Domain != Domain.DomainHvac) continue;
                    var joined = false;
                    foreach (Connector other in connector.AllRefs)
                    {
                        var owner = other == null ? null : other.Owner;
                        if (owner == null || owner is MEPSystem || owner.Id == part.Id) continue;
                        if (other.ConnectorType != ConnectorType.End && other.ConnectorType != ConnectorType.Curve
                            && other.ConnectorType != ConnectorType.Surface) continue;
                        joined = true;
                        break;
                    }
                    if (!joined) openOnPart++;
                }
                catch (Exception) { notRead++; }
            }
            if (openOnPart > 0) { openHere += openOnPart; openAt.Add(part.Id); }
        }
        openCount += openHere;
        if (openHere > 0)
        {
            try { if (system.BaseEquipment == null) withNoEquipment = true; }
            catch (Exception) { withNoEquipment = true; }
        }
    }

    var words = "";
    if (openCount > 0)
        words = string.Format("OPEN ENDS: {0} in the {1} duct system(s) these are in, on {2}{3}. Revit lets part of the air in "
            + "or out at each one, so the flow it gives a duct can be too low, and so is what is worked out from it here: the "
            + "flows are only as good as the system is closed{4}", openCount, systems.Count,
            string.Join(", ", openAt.Take(5).Select(id => id.ToString())),
            openAt.Count > 5 ? string.Format(" and {0} more element(s)", openAt.Count - 5) : "",
            !withNoEquipment ? "" : openCount == 1 ? ". It may be where the system is fed from, and then nothing is wrong"
                : ". One of them may be where it is fed from");
    if (notRead > 0)
        words += (words.Length > 0 ? ". " : "") + string.Format("Whether there are {0}open ends could not be read in {1} "
            + "place(s) of the duct system(s) these are in", openCount > 0 ? "more " : "", notRead);
    return words;
};

// VERSION 3: what the numbers cannot say for themselves. Nothing is added where
// no duct is lined, Revit agrees and the systems are closed (version 4).
var openEndsSaid = openEndsOfTheSystems();
if (openEndsSaid.Length > 0) findings.Add(openEndsSaid);
if (lined.Count > 0)
    findings.Add(string.Format("{0} of the {1} duct(s) given a speed are LINED. Theirs is worked out on the free size "
        + "inside the lining - the thickness off both sides - which is all the air has; `lined` holds them",
        lined.Count, velocity.Count));
if (disagrees.Count > 0)
    findings.Add(string.Format("{0} duct(s) do not agree with Revit's own Velocity: this speed is worked out now from the "
        + "flow and the free size, so Revit is most likely still showing one from before a size, a lining or a flow "
        + "was changed (furthest apart: {1})", disagrees.Count, worstWords));
if (allLining.Count > 0)
    findings.Add(string.Format("NO FREE AREA in {0} duct(s): the lining is as thick as the duct, so there is no speed to "
        + "give. Look at the size or the lining of: {1}", allLining.Count, string.Join(", ", allLining.ToArray())));
if (liningNotRead.Count > 0)
    findings.Add(string.Format("The lining of {0} duct(s) could not be read, so their free size is not known and no speed "
        + "is given: {1}", liningNotRead.Count, string.Join(", ", liningNotRead.ToArray())));
