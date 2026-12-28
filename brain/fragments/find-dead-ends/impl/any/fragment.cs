// NOT STANDALONE. Assumes `elements` and `stubLength` are in scope, and leaves
// `deadEnds`, `stubs`, `openOnServedRuns`, `served`, `capped`, `openEndsFound`,
// `openEndCount` and `findings` behind.
//
// READ ONLY. Opens no transaction and needs none.
//
// MOST OPEN ENDS ARE MEANT TO BE THERE.
//
// A run ending at an air terminal, a fixture, equipment or a cap is FINISHED,
// not broken. Report those as faults and the sweep gets switched off within a
// week - which is the same outcome as never writing it. So every open end is
// classified and only the unexplained ones are the finding.
//
// "SERVES NOTHING" IS DECIDED BY WALKING, NOT BY THE LAST ELEMENT.
//
// A branch can end at a fitting that ends at another fitting that ends at
// nothing. Judging the last element alone calls that chain SERVED, because a
// fitting is something. The walk follows the chain from each open end until it
// finds something served or runs out of elements.
//
// A STUB IS REPORTED SEPARATELY RATHER THAN SUPPRESSED. A short open spur is
// usually deliberate and occasionally the whole problem. Folded into deadEnds
// it is a false alarm; dropped it is a missed one.
//
// VERSION 2 (2026-12-28, row 5b-2931) - AN OPEN END ON A RUN THAT DOES SERVE
// SOMETHING IS STILL AN OPEN END. Version 1 put the element in `served` as soon as
// its chain reached one terminal anywhere, so a main with two diffusers and three
// open ends answered "none". `served` is now only the terminal or equipment whose
// OWN connector is open; the others are `openOnServedRuns`. Every unexplained end
// is named in `findings`, with where it is. `openEndsFound` counts ELEMENTS, as it
// always did, and `openEndCount` counts ENDS.
//
// ONLY THE END OF A DUCT, A PIPE, A TRAY OR A CONDUIT IS AN OPEN END (row 5b-2634).
// An unwired electrical connector and an open side port are said beside the answer
// and never counted: a motorised damper joined at both ends and not wired yet has
// no loose end.

// MILLIMETRES IN, FEET INSIDE (D-71). Every length a caller types is
// millimetres. The add-in converts an XYZ at the boundary and cannot convert a
// bare double - nothing in a contract says which doubles are lengths - so the
// conversion belongs here, once, before the value is used for anything.
const double MillimetresPerFoot = 304.8;
stubLength = stubLength / MillimetresPerFoot;

var deadEnds = new List<ElementId>();
var stubs = new List<ElementId>();
var openOnServedRuns = new List<ElementId>();
var served = new List<ElementId>();
var capped = new List<ElementId>();
var findings = new List<string>();
int openEndsFound = 0;
int openEndCount = 0;

var terminalCategories = new List<BuiltInCategory>
{
    BuiltInCategory.OST_DuctTerminal,
    BuiltInCategory.OST_PlumbingFixtures,
    BuiltInCategory.OST_MechanicalEquipment,
    BuiltInCategory.OST_Sprinklers,
};

// PLUMBING EQUIPMENT - a water heater, a pump, a tank - is a category of its
// own only in the newer releases: the API names it from the 2023.1 reference
// assemblies on, and not in 2020, 2021 or 2022. A run ending at one is served,
// and until 2026-09-23 this list did not know the category existed, so every
// such run came back a dead end. It is looked up BY NAME AT RUN TIME rather
// than spelled BuiltInCategory.OST_PlumbingEquipment, because that spelling
// does not compile on the older releases - and a version #if cannot stand in:
// the add-in compiles fragments with no release symbols defined
// (FRAGMENT-ISSUES 5b-181), so the #if branch would never be the one that ran.
BuiltInCategory plumbingEquipment;
if (Enum.TryParse("OST_PlumbingEquipment", out plumbingEquipment))
    terminalCategories.Add(plumbingEquipment);

Func<Element, bool> servesSomething = element =>
{
    try
    {
        if (element.Category == null) return false;
        foreach (var category in terminalCategories)
        {
            if (element.Category.Id == new ElementId(category)) return true;
        }
    }
    catch { }
    return false;
};

Func<Element, bool> isCap = element =>
{
    try
    {
        var instance = element as FamilyInstance;
        if (instance == null || instance.MEPModel == null) return false;
        // A cap is the one fitting with a single connector. Recognised by shape
        // rather than by name, which is localised and set by whoever built the
        // family.
        var connectors = instance.MEPModel.ConnectorManager.Connectors;
        return connectors != null && connectors.Size == 1;
    }
    catch { }
    return false;
};

Func<Element, ConnectorSet> connectorsOf = element =>
{
    try
    {
        var curve = element as MEPCurve;
        if (curve != null) return curve.ConnectorManager.Connectors;
        var instance = element as FamilyInstance;
        if (instance != null && instance.MEPModel != null)
            return instance.MEPModel.ConnectorManager.Connectors;
    }
    catch { }
    return null;
};

Func<Element, double> lengthOf = element =>
{
    try
    {
        var p = element.get_Parameter(BuiltInParameter.CURVE_ELEM_LENGTH);
        if (p != null && p.HasValue) return p.AsDouble();
    }
    catch { }
    return 0.0;
};

{
    var deadLines = new List<string>();
    var stubLines = new List<string>();
    var servedRunLines = new List<string>();
    var notWired = new List<ElementId>();
    var sidePorts = new List<ElementId>();
    int looked = 0, atTerminals = 0, atCaps = 0;

    Func<Element, string> named = element =>
    {
        var category = "element";
        try { if (element.Category != null) category = element.Category.Name; } catch { }
        return category + " " + element.Id;
    };

    Func<Element, string> levelOf = element =>
    {
        foreach (var asked in new[] { BuiltInParameter.RBS_START_LEVEL_PARAM, BuiltInParameter.FAMILY_LEVEL_PARAM })
        {
            try
            {
                var p = element.get_Parameter(asked);
                var level = p == null ? null : element.Document.GetElement(p.AsElementId()) as Level;
                if (level != null) return level.Name;
            }
            catch { }
        }
        try
        {
            var level = element.Document.GetElement(element.LevelId) as Level;
            if (level != null) return level.Name;
        }
        catch { }
        return null;
    };

    Func<Element, Connector, string> placeOf = (element, connector) =>
    {
        var level = levelOf(element);
        var where = "place not read";
        try
        {
            var at = connector.Origin;
            where = "at " + Math.Round(at.X * MillimetresPerFoot) + ", " + Math.Round(at.Y * MillimetresPerFoot) + ", "
                + Math.Round(at.Z * MillimetresPerFoot) + " mm";
        }
        catch { }
        return named(element) + ", open end " + where + (level == null ? ", no level" : ", level '" + level + "'");
    };

    foreach (var element in elements)
    {
        if (element == null) continue;
        var connectors = connectorsOf(element);
        if (connectors == null) continue;
        looked++;

        var openEnds = new List<Connector>();
        foreach (Connector connector in connectors)
        {
            if (connector == null) continue;
            bool connected = true;
            try { connected = connector.IsConnected; } catch { }
            if (connected) continue;

            // What it is, asked apart: one that will not say is counted, as before.
            bool wire = false, side = false;
            try { wire = connector.Domain == Domain.DomainElectrical; } catch { }
            try { side = connector.ConnectorType != ConnectorType.End; } catch { }
            if (wire) { if (!notWired.Contains(element.Id)) notWired.Add(element.Id); }
            else if (side) { if (!sidePorts.Contains(element.Id)) sidePorts.Add(element.Id); }
            else openEnds.Add(connector);
        }

        if (openEnds.Count == 0) continue;
        openEndsFound++;
        openEndCount += openEnds.Count;

        if (servesSomething(element)) { served.Add(element.Id); atTerminals += openEnds.Count; continue; }
        if (isCap(element)) { capped.Add(element.Id); atCaps += openEnds.Count; continue; }

        // Walk the chain from here. A fitting is not an answer - what matters is
        // whether anything ANYWHERE along the chain serves something. A cap is met
        // and walked past, so the run is said to reach a terminal when it does both.
        Element serves = null, cap = null;
        var visited = new HashSet<ElementId>();
        var pending = new Stack<Element>();
        pending.Push(element);
        visited.Add(element.Id);

        while (pending.Count > 0 && serves == null)
        {
            var here = pending.Pop();
            var theirs = connectorsOf(here);
            if (theirs == null) continue;

            foreach (Connector connector in theirs)
            {
                if (connector == null) continue;
                ConnectorSet joined = null;
                try { joined = connector.AllRefs; } catch { }
                if (joined == null) continue;

                foreach (Connector other in joined)
                {
                    if (other == null || other.Owner == null) continue;
                    var neighbour = other.Owner;
                    if (!visited.Add(neighbour.Id)) continue;

                    if (servesSomething(neighbour)) { serves = neighbour; break; }
                    if (isCap(neighbour)) { if (cap == null) cap = neighbour; continue; }
                    pending.Push(neighbour);
                }
                if (serves != null) break;
            }
        }

        bool shortOne = lengthOf(element) > 0.0 && lengthOf(element) <= stubLength;
        List<string> into;
        var tail = "";
        if (serves != null || cap != null)
        {
            openOnServedRuns.Add(element.Id);
            into = servedRunLines;
            tail = serves != null ? ". Its run serves " + named(serves) : ". Its run reaches the cap " + cap.Id + " and serves nothing";
            if (shortOne) tail += ". A short one, " + Math.Round(lengthOf(element) * MillimetresPerFoot) + " mm";
        }
        else if (shortOne) { stubs.Add(element.Id); into = stubLines; }
        else { deadEnds.Add(element.Id); into = deadLines; }

        foreach (var open in openEnds) into.Add(placeOf(element, open) + tail + ".");
    }

    findings.Add(openEndCount + " open end(s) on " + openEndsFound + " of " + looked + " element(s) with connectors: "
        + deadLines.Count + " on a run that reaches nothing, " + stubLines.Count + " on a short stub (up to "
        + Math.Round(stubLength * MillimetresPerFoot) + " mm) that reaches nothing, " + servedRunLines.Count
        + " on a run that DOES serve something and is open there all the same, " + atTerminals
        + " on a terminal, fixture or equipment itself, " + atCaps + " on a cap itself.");

    // Named to sixty, the unexplained ones first: the ids of all are in the lists.
    var lines = deadLines.Select(line => "DEAD END - " + line)
        .Concat(servedRunLines.Select(line => "OPEN ON A RUN THAT SERVES - " + line))
        .Concat(stubLines.Select(line => "STUB - " + line)).ToList();
    findings.AddRange(lines.Take(60));
    if (lines.Count > 60) findings.Add((lines.Count - 60) + " more open end(s) are not named here; their elements are in the lists.");

    if (notWired.Count > 0)
        findings.Add("NOT COUNTED, no duct or pipe end: an unwired electrical connector on " + notWired.Count + " element(s): "
            + string.Join(", ", notWired.Take(20)) + (notWired.Count > 20 ? ", ..." : "") + ".");
    if (sidePorts.Count > 0)
        findings.Add("NOT COUNTED, no end: an open side port on " + sidePorts.Count + " element(s): "
            + string.Join(", ", sidePorts.Take(20)) + (sidePorts.Count > 20 ? ", ..." : "") + ".");
}
