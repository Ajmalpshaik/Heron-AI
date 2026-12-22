// NOT STANDALONE. Assumes `doc` and `elements` are in scope, and leaves
// `mismatched`, `checkedTerminals`, `notJoined`, `notCompared`, `notTerminals`
// and `findings` behind.
//
// READ ONLY. Opens no transaction and needs none. CONNECT_AIR_TERMINALS makes
// the taps; this only says whether each terminal is joined to its own air
// system.
//
// WHY IT EXISTS (row 5b-1570, gap 3; the owner's answer on GitHub issue #922,
// 2026-12-03). Revit 2024 joined a supply diffuser to a return duct and called
// it connected (row 5b-187), and nothing in Heron flagged a joint between two
// air systems: REPORT_CONNECTORS reads both systems and grades only domain,
// shape and size.
//
// THE TERMINALS READ are the Air Terminals among the elements given; with none
// given, every Air Terminal in the model. Anything else handed in is named in
// `notTerminals`, never read as a terminal.
//
// A TERMINAL'S AIR SYSTEM is its duct (HVAC) End connector's DuctSystemType -
// supply, return or exhaust air. Anything else (other air, undefined,
// unreadable) cannot be compared and is named in `notCompared`, never counted
// as matching.
//
// WHAT IT IS JOINED TO is read off the connector's PHYSICAL PARTNERS in
// AllRefs - refs owned by the terminal itself or by an MEPSystem are not
// partners (REPORT_CONNECTORS' rule) - never off IsConnected, a flag that has
// been wrong in a real model. Nothing physically joined goes to `notJoined`.
//
// THE OTHER SIDE'S AIR SYSTEM is read off the partner's own connector that
// meets the terminal and, when the partner is a fitting (a tap or a takeoff),
// off whatever is joined beyond the fitting's other connectors - so a supply
// diffuser on a takeoff on a return duct is caught though the takeoff itself
// may say nothing. A joint is MISMATCHED when one of those reads a different
// one of supply, return and exhaust than the terminal. What Revit reports on
// each side after a cross-system tap has NOT been seen yet - NEEDS-CHECKING
// Group PZ (PZ11 to PZ13) is that look.

var mismatched = new List<ElementId>();
var checkedTerminals = new List<ElementId>();
var notJoined = new List<ElementId>();
var notCompared = new List<ElementId>();
var notTerminals = new List<ElementId>();
var findings = new List<string>();
var lines = new List<string>();

var airTerminalCategory = new ElementId(BuiltInCategory.OST_DuctTerminal);
var ductFittingCategory = new ElementId(BuiltInCategory.OST_DuctFitting);
var ductAccessoryCategory = new ElementId(BuiltInCategory.OST_DuctAccessory);
Func<Element, bool> passesAirThrough = e =>
{
    try
    {
        return e.Category != null
            && (e.Category.Id == ductFittingCategory || e.Category.Id == ductAccessoryCategory);
    }
    catch { return false; }
};
var toRead = new List<Element>();
if (elements == null || elements.Count == 0)
{
    toRead.AddRange(new FilteredElementCollector(doc)
        .OfCategory(BuiltInCategory.OST_DuctTerminal)
        .WhereElementIsNotElementType()
        .ToElements());
}
else
{
    foreach (var element in elements)
    {
        if (element == null) continue;
        var isTerminal = false;
        try { isTerminal = element.Category != null && element.Category.Id == airTerminalCategory; }
        catch { }
        if (isTerminal) toRead.Add(element);
        else notTerminals.Add(element.Id);
    }
}

// Supply, return or exhaust air - or null when the connector says none of the
// three, or cannot be read.
Func<Connector, string> airSystemOf = c =>
{
    try
    {
        if (c == null || c.Domain != Domain.DomainHvac) return null;
        var kind = c.DuctSystemType;
        if (kind == DuctSystemType.SupplyAir) return "supply air";
        if (kind == DuctSystemType.ReturnAir) return "return air";
        if (kind == DuctSystemType.ExhaustAir) return "exhaust air";
    }
    catch { }
    return null;
};

// The connectors of an element, whatever kind of element it is.
Func<Element, List<Connector>> connectorsOf = e =>
{
    var found = new List<Connector>();
    try
    {
        ConnectorManager manager = null;
        var instance = e as FamilyInstance;
        if (instance != null && instance.MEPModel != null) manager = instance.MEPModel.ConnectorManager;
        var curve = e as MEPCurve;
        if (curve != null) manager = curve.ConnectorManager;
        if (manager == null) return found;
        foreach (Connector c in manager.Connectors) found.Add(c);
    }
    catch { }
    return found;
};

// The partner connectors on OTHER elements - not the element itself, not an
// MEPSystem. Null when AllRefs cannot be read: could not look is not open.
Func<Connector, List<Connector>> partnersOf = c =>
{
    var others = new List<Connector>();
    if (c == null) return null;
    try
    {
        var self = c.Owner == null ? ElementId.InvalidElementId : c.Owner.Id;
        foreach (Connector other in c.AllRefs)
        {
            Element owner = null;
            try { owner = other.Owner; } catch { }
            if (owner == null || owner is MEPSystem || owner.Id == self) continue;
            others.Add(other);
        }
    }
    catch { return null; }
    return others;
};

foreach (var terminal in toRead)
{
    var ends = new List<Connector>();
    foreach (var c in connectorsOf(terminal))
    {
        try
        {
            if (c.ConnectorType == ConnectorType.End && c.Domain == Domain.DomainHvac) ends.Add(c);
        }
        catch { }
    }
    if (ends.Count == 0)
    {
        notCompared.Add(terminal.Id);
        lines.Add(string.Format("{0} ('{1}'): it has no duct connector, so its system could not be compared",
            terminal.Id, terminal.Name));
        continue;
    }

    var anyJoined = false;
    var anyCompared = false;
    var wrong = new List<string>();
    var unreadable = false;
    foreach (var end in ends)
    {
        var mine = airSystemOf(end);
        var partners = partnersOf(end);
        if (partners == null) { unreadable = true; continue; }
        if (partners.Count == 0) continue;
        anyJoined = true;
        if (mine == null) continue;

        foreach (var partner in partners)
        {
            Element owner = null;
            try { owner = partner.Owner; } catch { }
            if (owner == null) continue;

            // The partner's own connector, then - for a fitting - what is
            // joined beyond its other connectors.
            var seen = new List<KeyValuePair<ElementId, string>>();
            var said = airSystemOf(partner);
            if (said != null) seen.Add(new KeyValuePair<ElementId, string>(owner.Id, said));
            // VERSION 2: a fitting or an accessory, never equipment - a fan coil
            // rightly has supply on one side and return on the other.
            if (owner is FamilyInstance && passesAirThrough(owner))
            {
                foreach (var other in connectorsOf(owner))
                {
                    var beyond = partnersOf(other);
                    if (beyond == null) continue;
                    foreach (var far in beyond)
                    {
                        Element farOwner = null;
                        try { farOwner = far.Owner; } catch { }
                        if (farOwner == null || farOwner.Id == terminal.Id) continue;
                        var farSaid = airSystemOf(far);
                        if (farSaid != null) seen.Add(new KeyValuePair<ElementId, string>(farOwner.Id, farSaid));
                    }
                }
            }

            foreach (var pair in seen)
            {
                anyCompared = true;
                if (pair.Value != mine)
                {
                    var text = string.Format("{0} on {1}", pair.Key, pair.Value);
                    if (!wrong.Contains(text)) wrong.Add(text);
                }
            }
        }
        if (wrong.Count > 0)
        {
            mismatched.Add(terminal.Id);
            lines.Add(string.Format("{0} ('{1}'): a {2} terminal JOINED TO ANOTHER AIR SYSTEM - {3}. Check it in "
                + "a section; nothing was changed", terminal.Id, terminal.Name, mine, string.Join(", ", wrong.ToArray())));
            break;
        }
    }

    if (mismatched.Contains(terminal.Id)) { checkedTerminals.Add(terminal.Id); continue; }
    if (unreadable && !anyJoined)
    {
        notCompared.Add(terminal.Id);
        lines.Add(string.Format("{0}: what its duct connector is joined to could not be read", terminal.Id));
        continue;
    }
    if (!anyJoined) { notJoined.Add(terminal.Id); continue; }
    if (!anyCompared)
    {
        notCompared.Add(terminal.Id);
        lines.Add(string.Format("{0} ('{1}'): joined, but neither it nor what it is joined to says supply, return "
            + "or exhaust air, so nothing could be compared", terminal.Id, terminal.Name));
        continue;
    }
    checkedTerminals.Add(terminal.Id);
}

findings.Add(string.Format(
    "{0} air terminal(s) compared with what they are joined to: {1} joined to ANOTHER AIR SYSTEM; {2} joined to "
    + "nothing; {3} could not be compared{4}. Nothing was changed",
    checkedTerminals.Count, mismatched.Count, notJoined.Count, notCompared.Count,
    notTerminals.Count > 0 ? string.Format("; {0} element(s) given are not air terminals and were not read",
        notTerminals.Count) : ""));
findings.AddRange(lines);
