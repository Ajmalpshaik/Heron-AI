// NOT STANDALONE. Assumes `doc`, `systemNameContains` and `includeLinks` are in
// scope; leaves `findings`, `systemsCalculated`, `uncalculated`,
// `criticalPathTotals`, `linksSearched`, `linkedMatches`, `skippedSections` and
// `systemsNotRead` behind.
//
// VERSION 4 (2026-12-26, FRAGMENT-ISSUES row 5b-2340) - A READ THAT FAILED IS NOT
// A ZERO. A section Revit gave but whose figures it would not was a row of
// zeros, and its loss was missing from the total with nothing said: it is now
// counted with the sections not read. A system whose section count could not be
// read was called UNCALCULATED: it is now in `systemsNotRead`. And a critical
// path that could not be read is said, not shown as a loss of 0. The same in a
// link. Nothing changes in an answer where everything was read.
//
// VERSION 3 (2026-11-24, D-64, row 5b-1909, work-note item WN-7 of issue
// #1005) - A SECTION THAT WILL NOT READ IS COUNTED. Version 2 passed over a
// section Revit would not give by its index without a word, so a system's
// rows and its critical-path total could be short with nothing saying so.
// `skippedSections` carries the count every time; a line under the system it
// came from is added only when that system passed one over, so every other
// answer reads as version 2's.
//
// READ ONLY. Opens no transaction and needs none.
//
// SECTION INDEX AND SECTION NUMBER ARE NOT THE SAME THING. `SectionsCount`
// bounds the INDEX; the number is a property of the section and is NOT
// guaranteed to run 1..N without gaps. Looping over numbers reads some sections
// twice and misses others - and being a report, it looks plausible either way.
// So this iterates by INDEX and reads `.Number` off each section.
//
// A SYSTEM THAT IS NOT FULLY CONNECTED REPORTS ZERO SECTIONS, NOT AN ERROR.
// Revit only computes hydraulics for a complete, sized, connected system. Zero
// sections means NOT CALCULABLE, not "no pressure loss" - so those systems are
// listed separately and named, never folded into the table as zeros.
//
// THE CRITICAL PATH IS THE POINT. Total loss along it is what the fan or pump
// must overcome; the whole-system total over-specifies the plant.
//
// PRESSURE AND FRICTION STAY IN REVIT'S INTERNAL UNITS AND ARE SAID TO BE.
// Converting needs the units API, the call that breaks at Revit 2021.
//
// MEPSection IS IN THE Mechanical NAMESPACE FOR PIPE SYSTEMS TOO, which its use
// on a PipingSystem does not suggest.
//
// LINKS ARE READ ONLY WHEN ASKED FOR, AND ONLY AS TEXT - D-59. On a job split
// by trade the plumbing or the mechanical model is a link. With `includeLinks`
// set, each loaded link's systems are read the same way - calculated or not,
// and the critical-path total - and reported in `linkedMatches`, one line per
// link and one per calculated system. `systemsCalculated`, `uncalculated` and
// `criticalPathTotals` stay this model's own, so the host answer reads exactly
// as before. NESTED LINKS ARE NOT READ, AND THE ANSWER COUNTS THEM. Only model
// elements are read from a link, never its views or sheets.

var findings = new List<string>();
var systemsCalculated = 0;
var uncalculated = new List<string>();
var criticalPathTotals = new List<string>();
// VERSION 3 (D-64): host-model sections passed over because Revit would not
// give them.
var skippedSections = 0;
// VERSION 4: systems whose section count Revit would not give, named.
var systemsNotRead = new List<string>();

// ---- D-59: which links, only when asked for --------------------------------

var linksSearched = 0;
var linkedMatches = new List<string>();
var linkedTotal = 0;
var nestedLinks = 0;
var nestedNotRead = 0;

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
        catch (Exception) { nestedNotRead++; }
    }
}

var linkBlocked = "";

// Both system kinds, walked the same way.
var systems = new List<MEPSystem>();
foreach (var element in new FilteredElementCollector(doc)
    .OfClass(typeof(MechanicalSystem)).WhereElementIsNotElementType())
{
    var system = element as MEPSystem;
    if (system != null) systems.Add(system);
}
foreach (var element in new FilteredElementCollector(doc)
    .OfClass(typeof(PipingSystem)).WhereElementIsNotElementType())
{
    var system = element as MEPSystem;
    if (system != null) systems.Add(system);
}

foreach (var system in systems)
{
    var name = system.Name;
    if (!string.IsNullOrEmpty(systemNameContains)
        && name.IndexOf(systemNameContains, StringComparison.OrdinalIgnoreCase) < 0)
    {
        continue;
    }

    var mech = system as MechanicalSystem;
    var pipe = system as PipingSystem;

    var sectionCount = 0;
    try { sectionCount = mech != null ? mech.SectionsCount : (pipe != null ? pipe.SectionsCount : 0); }
    catch (Exception ex)
    {
        systemsNotRead.Add(string.Format("'{0}' - NOT READ. Revit would not say how many sections it has: {1}. "
            + "That is not the same as uncalculated, and not no pressure loss", name, ex.Message));
        continue;
    }

    if (sectionCount == 0)
    {
        uncalculated.Add(string.Format("'{0}' - UNCALCULATED. Revit computes hydraulics only for a "
            + "complete, sized, connected system. An open end, an unconnected terminal or an "
            + "unsized segment gives nothing - which is NOT the same as no pressure loss",
            name));
        continue;
    }

    // The critical path, as section NUMBERS.
    var criticalNumbers = new HashSet<int>();
    var criticalWhy = "";
    try
    {
        var path = mech != null
            ? mech.GetCriticalPathSectionNumbers()
            : pipe.GetCriticalPathSectionNumbers();
        if (path != null) foreach (var n in path) criticalNumbers.Add(n);
    }
    catch (Exception ex) { criticalWhy = ex.Message.Length == 0 ? "no reason given" : ex.Message; }

    findings.Add(string.Format("'{0}' - {1} section(s):", name, sectionCount));

    var criticalLoss = 0.0;
    var criticalSeen = 0;
    var rows = new List<string>();
    var unreadHere = 0;

    // BY INDEX. See the header.
    for (var i = 0; i < sectionCount; i++)
    {
        MEPSection section = null;
        try
        {
            section = mech != null ? mech.GetSectionByIndex(i) : pipe.GetSectionByIndex(i);
        }
        catch (Exception) { section = null; }

        if (section == null) { unreadHere++; continue; }

        var number = 0;
        var flow = 0.0;
        var velocity = 0.0;
        var loss = 0.0;
        var friction = 0.0;
        try
        {
            number = section.Number;
            flow = section.Flow;
            velocity = section.Velocity;
            loss = section.TotalPressureLoss;
            friction = section.Friction;
        }
        catch (Exception) { unreadHere++; continue; }

        var onCritical = criticalNumbers.Contains(number);
        if (onCritical) { criticalLoss += loss; criticalSeen++; }

        rows.Add(string.Format("    section {0,-5} flow {1,10:0.###}  velocity {2,8:0.##}  "
            + "loss {3,10:0.####}  friction {4,10:0.######}{5}",
            number, flow, velocity, loss, friction,
            onCritical ? "   <-- CRITICAL PATH" : ""));
    }

    // Critical path first - it is what sizes the plant.
    if (criticalWhy.Length > 0)
        findings.Add("    CRITICAL PATH: COULD NOT BE READ - " + criticalWhy + ". The rows below are this "
            + "system's sections, with none marked");
    else
        findings.Add(string.Format("    CRITICAL PATH: {0} section(s), total pressure loss {1:0.####} "
            + "(Revit internal units, NOT converted). This is what the fan or pump has to overcome",
            criticalSeen, criticalLoss));

    // VERSION 3 (D-64): said only under a system that passed a section over.
    if (unreadHere > 0)
    {
        skippedSections += unreadHere;
        findings.Add(string.Format("    {0} of its {1} section(s) could not be read and are in neither the "
            + "rows below nor the critical-path total above - that total may be short", unreadHere, sectionCount));
    }

    if (criticalSeen == 0 && criticalWhy.Length == 0)
    {
        findings.Add("    no critical path reported for this system - it is sectioned but Revit "
            + "names no index run, which usually means it is not fully connected end to end");
    }

    foreach (var row in rows) findings.Add(row);

    criticalPathTotals.Add(criticalWhy.Length > 0
        ? string.Format("{0} = NOT READ ({1})", name, criticalWhy)
        : string.Format("{0} = {1:0.####} (internal units)", name, criticalLoss)
            + (unreadHere == 0 ? "" : string.Format(" - may be short, {0} section(s) not read", unreadHere)));
    systemsCalculated++;
}

if (uncalculated.Count > 0)
{
    findings.Add(string.Format("{0} system(s) UNCALCULATED - listed above. Use FIND_DEAD_ENDS to "
        + "find the break and CONNECT_OPEN_ENDS to close it", uncalculated.Count));
}

findings.AddRange(systemsNotRead);

findings.Insert(0, string.Format("{0} system(s) with hydraulics calculated, {1} uncalculated{2}. "
    + "Pressure and friction are in REVIT'S INTERNAL UNITS and are not converted - compare against "
    + "the system's own properties in Revit, where the same figures appear formatted",
    systemsCalculated, uncalculated.Count,
    systemsNotRead.Count == 0 ? "" : string.Format(", {0} that could not be read", systemsNotRead.Count)));

// ---- D-59: the same read, in each link -------------------------------------

for (var i = 0; i < linkDocs.Count; i++)
{
    var linked = linkDocs[i];
    var linkSystems = new List<MEPSystem>();
    var linkListWhy = "";
    try
    {
        foreach (var element in new FilteredElementCollector(linked)
            .OfClass(typeof(MechanicalSystem)).WhereElementIsNotElementType())
        {
            var system = element as MEPSystem;
            if (system != null) linkSystems.Add(system);
        }
        foreach (var element in new FilteredElementCollector(linked)
            .OfClass(typeof(PipingSystem)).WhereElementIsNotElementType())
        {
            var system = element as MEPSystem;
            if (system != null) linkSystems.Add(system);
        }
    }
    catch (Exception ex) { linkListWhy = ex.Message.Length == 0 ? "no reason given" : ex.Message; }

    var linkCalculated = 0;
    var linkUncalculated = 0;
    var linkNotRead = 0;
    var rows = new List<string>();
    foreach (var system in linkSystems)
    {
        var name = system.Name ?? "";
        if (!string.IsNullOrEmpty(systemNameContains)
            && name.IndexOf(systemNameContains, StringComparison.OrdinalIgnoreCase) < 0)
            continue;

        var mech = system as MechanicalSystem;
        var pipe = system as PipingSystem;
        var sectionCount = 0;
        try { sectionCount = mech != null ? mech.SectionsCount : (pipe != null ? pipe.SectionsCount : 0); }
        catch (Exception) { linkNotRead++; continue; }
        if (sectionCount == 0) { linkUncalculated++; continue; }

        var criticalNumbers = new HashSet<int>();
        var criticalWhy = "";
        try
        {
            var path = mech != null ? mech.GetCriticalPathSectionNumbers() : pipe.GetCriticalPathSectionNumbers();
            if (path != null) foreach (var n in path) criticalNumbers.Add(n);
        }
        catch (Exception ex) { criticalWhy = ex.Message.Length == 0 ? "no reason given" : ex.Message; }

        // BY INDEX, as above.
        var criticalLoss = 0.0;
        var linkUnread = 0;
        for (var index = 0; index < sectionCount; index++)
        {
            try
            {
                var section = mech != null ? mech.GetSectionByIndex(index) : pipe.GetSectionByIndex(index);
                if (section == null) linkUnread++;
                else if (criticalNumbers.Contains(section.Number))
                    criticalLoss += section.TotalPressureLoss;
            }
            catch (Exception) { linkUnread++; }
        }

        linkCalculated++;
        rows.Add(criticalWhy.Length > 0
            ? string.Format("  {0} - '{1}' critical path NOT READ ({2})", linked.Title, name, criticalWhy)
            : string.Format("  {0} - '{1}' critical path {2:0.####} (internal units){3}{4}",
                linked.Title, name, criticalLoss,
                criticalNumbers.Count == 0 ? " - no critical path reported" : "",
                linkUnread == 0 ? "" : string.Format(" - may be short, {0} section(s) not read", linkUnread)));
    }

    linksSearched++;
    linkedTotal += linkCalculated;
    linkedMatches.Add(string.Format("{0}: {1} system(s) calculated, {2} UNCALCULATED{3}{4}",
        linked.Title, linkCalculated, linkUncalculated,
        linkNotRead == 0 ? "" : string.Format(", {0} that could not be read", linkNotRead),
        linkListWhy.Length == 0 ? "" : " - its list of systems COULD NOT ALL BE READ: " + linkListWhy));
    linkedMatches.AddRange(rows);
}

// THE ANSWER SAYS WHAT IT READ. Asked-and-found, asked-and-none-loaded and not
// asked read differently on purpose - D-59's own worked example.
if (!includeLinks)
    linkedMatches.Insert(0, "Host model only - links not read");
else if (linkBlocked.Length > 0)
    linkedMatches.Insert(0, linkBlocked);
else if (linksSearched == 0)
    linkedMatches.Insert(0, "Links asked for, NONE loaded - host only");
else
    linkedMatches.Insert(0, string.Format("{0} link(s) read: {1} calculated system(s), NOT selected",
        linksSearched, linkedTotal));

if (includeLinks && nestedLinks > 0)
    linkedMatches.Add(string.Format("{0} link placement(s) nested inside those links were NOT "
        + "read", nestedLinks));

if (nestedNotRead > 0)
    linkedMatches.Add(string.Format("Links nested inside {0} of those links could not be counted, and were "
        + "NOT read", nestedNotRead));

if (linksSearched > 0)
    linkedMatches.Add("What a link holds is reported here as text only - nothing from a link "
        + "is carried to the next step, which would look it up in this model");
