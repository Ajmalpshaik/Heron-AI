// NOT STANDALONE. Assumes `doc`, `circuitKind`, `circuitName` and
// `includeLinks` are in scope; leaves `elements`, `panels`, `findings`,
// `linksSearched`, `linkedMatches` and `unresolvedCircuits` behind.
//
// VERSION 5 (2026-12-21) - "LIGHTING" FINDS LIGHTING CIRCUITS. Revit has no
// lighting KIND of circuit: a light is on a PowerCircuit like a socket, and no
// name in the enumeration (Data, PowerCircuit, Telephone, Security, FireAlarm,
// NurseCall, Controls, Communication, PowerBalanced, PowerUnBalanced) holds
// the word. So "select all the lighting circuits" - this card's own sentence -
// answered "No circuit matched" in every model. Now the kind "lighting" means
// a power circuit with at least one LIGHTING FIXTURE among its loads, the
// answer says that is what it means, and a load that is not a fixture but
// shares such a circuit is selected with it and counted. And a kind is
// compared without its spaces and hyphens, so "fire alarm" finds FireAlarm and
// "nurse call" finds NurseCall, which a space also kept from matching.
//
// VERSION 4 (2026-11-24, D-64, row 5b-1909, work-note item WN-7 of issue
// #1005) - A CIRCUIT THAT WILL NOT GIVE ITS LOADS IS COUNTED. Version 3, asked
// for what is on NO circuit, passed over such a circuit without a word, so
// every load on it was selected as on no circuit - a failed read answered as a
// no (D-52). `unresolvedCircuits` carries the count every time, in this model
// and any link read; the sentence naming it is added only when it is above 0
// and only to the "on no circuit" answer, so every other answer reads as
// version 3's.
//
// A CIRCUIT'S Elements ARE ITS LOADS. THE PANEL IS NOT AMONG THEM. Measured: a
// circuit plainly involving a receptacle and a panelboard reported ONE element.
// Revit is right - everything downstream of the panel is on the circuit, the
// panel FEEDS it - and it is very easy to read as a broken filter. So the
// panels are reported separately rather than left as an apparent omission.
//
// SEPARATE FROM SELECT_BY_MEP_SYSTEM ON PURPOSE. A duct or pipe system type is
// a document element with a name a project renames; a circuit's type is a fixed
// enumeration in the API. Same words from a modeller, genuinely different reads.
//
// THE KIND IS MATCHED AS TEXT against the enumeration's own name, so "power"
// finds PowerCircuit. The alternative is asking a modeller to know the API's
// spelling. "lighting" alone is not in the enumeration and is read off the
// loads - version 5, above.
//
// "none" ASKS THE OPPOSITE QUESTION (version 3, 2026-10-14): the devices and
// fixtures with an electrical connector that NO circuit carries - "which lights
// are not on a circuit" (FRAGMENT-ISSUES row 5b-478, where that question
// reached CREATE_ELECTRICAL_CIRCUIT, a write). Every circuit's own Elements are
// gathered first, the way the match below reads them, and an element with an
// electrical connector that is in none of them is selected. Membership is read
// that way rather than through MEPModel, whose ElectricalSystems property was
// replaced by GetElectricalSystems() at Revit 2021 - neither compiles on all
// eight. Electrical equipment is counted apart, never selected: a panel FEEDS
// circuits, and one with no supply of its own is a different finding.
//
// LINKS ARE READ ONLY WHEN ASKED FOR, AND THEY ARE COUNTED, NEVER SELECTED -
// D-59. The electrical model is often a link in somebody else's model. With
// `includeLinks` set, each loaded link's circuits are matched the same way and
// reported as TEXT in `linkedMatches`, one line per link: circuits, loads and
// the panels that feed them. Nothing enters `elements` or `panels`: those feed
// the next fragment, and the chain revives ids against the HOST document, so a
// linked id carried there binds an unrelated element silently
// (FRAGMENT-ISSUES row 75). NESTED LINKS ARE NOT READ, AND THE ANSWER COUNTS
// THEM. Only model elements are read from a link, never its views or sheets.

var elements = new List<Element>();
var panels = new List<string>();
var findings = new List<string>();

// ---- D-59: which links, only when asked for --------------------------------

var linksSearched = 0;
var linkedMatches = new List<string>();
var linkedTotal = 0;
var nestedLinks = 0;

// One entry per link FILE, keyed by link type - a file placed twice is one
// model placed twice, and counting placements would report a job with four
// links as having nine. LIST_LINKED_MODELS' rule, as REPORT_AREAS applies it.
var linkTypes = new List<ElementId>();
var linkDocs = new List<Document>();
var linkPlacements = new List<List<RevitLinkInstance>>();

if (includeLinks)
{
    foreach (var instance in new FilteredElementCollector(doc)
        .OfClass(typeof(RevitLinkInstance)).Cast<RevitLinkInstance>())
    {
        if (instance == null) continue;

        var typeId = instance.GetTypeId();
        if (typeId == null || typeId == ElementId.InvalidElementId) continue;

        var known = linkTypes.IndexOf(typeId);
        if (known >= 0) { linkPlacements[known].Add(instance); continue; }

        // LOADED IS ESTABLISHED BY ASKING FOR THE DOCUMENT, never by a status.
        Document linked = null;
        try { linked = instance.GetLinkDocument(); }
        catch (Exception) { linked = null; }
        if (linked == null) continue;

        linkTypes.Add(typeId);
        linkDocs.Add(linked);
        linkPlacements.Add(new List<RevitLinkInstance> { instance });

        try
        {
            nestedLinks += new FilteredElementCollector(linked)
                .OfClass(typeof(RevitLinkInstance)).GetElementCount();
        }
        catch (Exception) { }
    }
}

var linkBlocked = "";

var wantKind = string.IsNullOrEmpty(circuitKind) ? "" : circuitKind.Trim();
var wantName = string.IsNullOrEmpty(circuitName) ? "" : circuitName.Trim();

// Version 3: "none" (or "unassigned") - what no circuit carries.
var wantNone = wantKind.Equals("none", StringComparison.OrdinalIgnoreCase)
    || wantKind.Equals("unassigned", StringComparison.OrdinalIgnoreCase);

// VERSION 5: a kind compared by its letters and digits alone, and "lighting"
// read off the loads.
Func<string, string> bare = text =>
    new string((text ?? "").ToLowerInvariant().Where(c => char.IsLetterOrDigit(c)).ToArray());
var kindKey = bare(wantKind);
var wantLighting = new[] { "light", "lights", "lighting", "lightingcircuit", "lightingcircuits",
    "lightingfixture", "lightingfixtures" }.Contains(kindKey);
Func<Element, bool> isLightingFixture = load => load != null && load.Category != null
    && load.Category.Id.Equals(new ElementId(BuiltInCategory.OST_LightingFixtures));

// Every load of every circuit in a document, by id.
// VERSION 4 (D-64): circuits whose loads Revit would not give.
var unresolvedCircuits = 0;

Func<Document, HashSet<ElementId>> onACircuit = d =>
{
    var carried = new HashSet<ElementId>();
    foreach (var circuit in new FilteredElementCollector(d)
        .OfClass(typeof(ElectricalSystem)).Cast<ElectricalSystem>())
    {
        try
        {
            foreach (Element load in circuit.Elements)
                if (load != null) carried.Add(load.Id);
        }
        catch (Exception) { unresolvedCircuits++; }
    }
    return carried;
};

// Whether a family instance has a connector in the electrical domain.
Func<FamilyInstance, bool> electrical = instance =>
{
    try
    {
        var model = instance.MEPModel;
        if (model == null || model.ConnectorManager == null) return false;
        foreach (Connector connector in model.ConnectorManager.Connectors)
            if (connector.Domain == Domain.DomainElectrical) return true;
    }
    catch (Exception) { }
    return false;
};

// VERSION 5: whether a circuit is of the kind asked for. A circuit that will
// not give its loads cannot be told to be a lighting one: counted, not matched.
Func<ElectricalSystem, bool> ofTheKind = circuit =>
{
    if (wantKind.Length == 0) return true;
    if (wantLighting)
    {
        try
        {
            if (circuit.SystemType != ElectricalSystemType.PowerCircuit) return false;
            foreach (Element load in circuit.Elements)
                if (isLightingFixture(load)) return true;
        }
        catch (Exception) { unresolvedCircuits++; }
        return false;
    }
    var kindText = "";
    try { kindText = circuit.SystemType.ToString(); }
    catch { kindText = ""; }
    return kindKey.Length > 0 && bare(kindText).IndexOf(kindKey, StringComparison.Ordinal) >= 0;
};

if (wantNone)
{
    var carried = onACircuit(doc);
    var byCategory = new SortedDictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    var equipmentUnfed = 0;
    var checkedCount = 0;
    foreach (var instance in new FilteredElementCollector(doc)
        .OfClass(typeof(FamilyInstance)).WhereElementIsNotElementType().Cast<FamilyInstance>())
    {
        if (!electrical(instance)) continue;
        checkedCount++;
        if (carried.Contains(instance.Id)) continue;
        var category = instance.Category;
        if (category != null && category.Id.Equals(new ElementId(BuiltInCategory.OST_ElectricalEquipment)))
        {
            equipmentUnfed++;
            continue;
        }
        elements.Add(instance);
        var label = category == null ? "(no category)" : category.Name;
        int count;
        byCategory[label] = byCategory.TryGetValue(label, out count) ? count + 1 : 1;
    }

    findings.Add(string.Format("{0} of {1} element(s) with an electrical connector are on NO circuit and "
        + "are selected{2}", elements.Count, checkedCount,
        byCategory.Count == 0 ? "" : ": " + string.Join(", ", byCategory.Select(kv => kv.Key + " " + kv.Value).ToArray())));
    if (equipmentUnfed > 0)
        findings.Add(string.Format("{0} piece(s) of electrical equipment have no supply circuit of their own. "
            + "They are NOT selected - a panel feeds circuits, and one with no supply is often the main "
            + "board, not a fault", equipmentUnfed));
    // VERSION 4 (D-64): said only when a circuit of THIS model was passed over -
    // links are read below, and their circuits join the count after this line.
    if (unresolvedCircuits > 0)
        findings.Add(string.Format("{0} circuit(s) in this model would not give their loads, so an element "
            + "on one of them may be selected here as on NO circuit", unresolvedCircuits));
    if (checkedCount == 0)
        findings.Add("Nothing in the model has an electrical connector, so there was nothing to check - "
            + "the same answer a model with no electrical work at all gives");

    // The same count in each link, never selected (D-59).
    for (var i = 0; i < linkDocs.Count; i++)
    {
        var linked = linkDocs[i];
        var linkCarried = onACircuit(linked);
        var linkUncircuited = 0;
        try
        {
            foreach (var instance in new FilteredElementCollector(linked)
                .OfClass(typeof(FamilyInstance)).WhereElementIsNotElementType().Cast<FamilyInstance>())
            {
                if (!electrical(instance) || linkCarried.Contains(instance.Id)) continue;
                var category = instance.Category;
                if (category != null && category.Id.Equals(new ElementId(BuiltInCategory.OST_ElectricalEquipment))) continue;
                linkUncircuited++;
            }
        }
        catch (Exception) { }
        linksSearched++;
        linkedTotal += linkUncircuited;
        linkedMatches.Add(string.Format("{0}: {1} element(s) on no circuit", linked.Title, linkUncircuited));
    }
}
else if (wantKind.Length == 0 && wantName.Length == 0)
{
    findings.Add("Name a circuit kind - power, lighting, data - or a circuit name, or both. Every "
        + "circuit in the model is a legitimate answer to neither, and almost never the question");
}
else
{
    var matched = 0;
    var seen = new List<ElementId>();

    foreach (var circuit in new FilteredElementCollector(doc)
        .OfClass(typeof(ElectricalSystem)).Cast<ElectricalSystem>())
    {
        if (!ofTheKind(circuit)) continue;

        var name = circuit.Name ?? "";
        if (wantName.Length > 0 && name.IndexOf(wantName, StringComparison.OrdinalIgnoreCase) < 0)
            continue;

        matched++;

        try
        {
            var panelName = circuit.PanelName;
            if (!string.IsNullOrEmpty(panelName) && !panels.Contains(panelName)) panels.Add(panelName);
        }
        catch
        {
            // An unassigned circuit has no panel. That is a real state, not a failure.
        }

        foreach (Element load in circuit.Elements)
        {
            if (load == null) continue;

            var already = false;
            foreach (var known in seen)
            {
                if (known == load.Id) { already = true; break; }
            }
            if (already) continue;

            seen.Add(load.Id);
            elements.Add(load);
        }
    }

    var asked = new List<string>();
    if (wantLighting) asked.Add("at least one lighting fixture on it");
    else if (wantKind.Length > 0) asked.Add(string.Format("kind containing '{0}'", wantKind));
    if (wantName.Length > 0) asked.Add(string.Format("name containing '{0}'", wantName));

    findings.Add(string.Format("{0} element(s) across {1} circuit(s) with {2}",
        elements.Count, matched, string.Join(" and ", asked.ToArray())));

    // VERSION 5: what "lighting" was taken to mean, and what came along with it.
    if (wantLighting)
    {
        var sharing = elements.Count(e => !isLightingFixture(e));
        findings.Add("Revit has no lighting kind of circuit - a light is on a power circuit - so a lighting "
            + "circuit here is a power circuit with a lighting fixture on it"
            + (sharing > 0 ? string.Format(". {0} of the element(s) selected are not lighting fixtures - they share "
                + "a circuit with one", sharing) : ""));
        if (unresolvedCircuits > 0)
            findings.Add(string.Format("{0} circuit(s) in this model would not give their loads, so whether they "
                + "carry lighting is not known and they are not selected", unresolvedCircuits));
    }

    if (matched > 0)
        findings.Add(string.Format("These are the LOADS. The panel feeding a circuit is NOT one of "
            + "its elements, so a count that looks one short usually is not: the panel(s) here are {0}",
            panels.Count == 0 ? "none - these circuits have no panel assigned" : string.Join(", ", panels.ToArray())));

    if (matched == 0)
        findings.Add("No circuit matched. A model with no electrical work at all gives the same "
            + "answer, so check that circuits exist before reading this as a filter problem");

    // THE SAME MATCH IN EACH LINK. Counted, never selected.
    for (var i = 0; i < linkDocs.Count; i++)
    {
        var linked = linkDocs[i];
        var linkCircuits = 0;
        var linkLoads = new HashSet<ElementId>();
        var linkPanels = new List<string>();
        try
        {
            foreach (var circuit in new FilteredElementCollector(linked)
                .OfClass(typeof(ElectricalSystem)).Cast<ElectricalSystem>())
            {
                if (!ofTheKind(circuit)) continue;
                var name = circuit.Name ?? "";
                if (wantName.Length > 0 && name.IndexOf(wantName, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                linkCircuits++;
                try
                {
                    var panelName = circuit.PanelName;
                    if (!string.IsNullOrEmpty(panelName) && !linkPanels.Contains(panelName))
                        linkPanels.Add(panelName);
                }
                catch { }
                foreach (Element load in circuit.Elements)
                    if (load != null) linkLoads.Add(load.Id);
            }
        }
        catch (Exception) { }

        linksSearched++;
        linkedTotal += linkLoads.Count;
        linkedMatches.Add(string.Format("{0}: {1} load(s) across {2} circuit(s); panel(s) {3}",
            linked.Title, linkLoads.Count, linkCircuits,
            linkPanels.Count == 0 ? "none" : string.Join(", ", linkPanels.ToArray())));
    }
}

if (wantKind.Length == 0 && wantName.Length == 0 && linkDocs.Count > 0)
    linkBlocked = "Links NOT read: no circuit kind or name was given to look for";

// THE ANSWER SAYS WHAT IT READ. Asked-and-found, asked-and-none-loaded and not
// asked read differently on purpose - D-59's own worked example.
if (!includeLinks)
    linkedMatches.Insert(0, "Host model only - links not read");
else if (linkBlocked.Length > 0)
    linkedMatches.Insert(0, linkBlocked);
else if (linksSearched == 0)
    linkedMatches.Insert(0, "Links asked for, NONE loaded - host only");
else
    linkedMatches.Insert(0, wantNone
        ? string.Format("{0} link(s) read: {1} element(s) on no circuit, NOT selected", linksSearched, linkedTotal)
        : string.Format("{0} link(s) read: {1} load(s) on matching circuits, NOT selected", linksSearched, linkedTotal));

if (includeLinks && nestedLinks > 0)
    linkedMatches.Add(string.Format("{0} link placement(s) nested inside those links were NOT "
        + "read", nestedLinks));

if (linksSearched > 0)
    linkedMatches.Add("Linked elements are counted here, never selected - the next step would "
        + "look them up in this model and could bind the wrong element");
