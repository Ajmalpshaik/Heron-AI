// NOT STANDALONE. Assumes `doc`, `systemNameContains` and `includeLinks` are in
// scope; leaves `findings`, `systemsCalculated`, `uncalculated`,
// `criticalPathTotals`, `linksSearched`, `linkedMatches`, `skippedSections` and
// `systemsNotRead` behind.
//
// VERSION 6 (2026-12-28, FRAGMENT-ISSUES row 5b-3014) - THE SYSTEMS WITH A PRESSURE
// COME FIRST, HIGHEST FIRST, AND THOSE WITH NO CRITICAL PATH ARE SAID ONCE. A
// model with many small systems printed 236 of them one by one, each with "no
// critical path", between the few that answer the question. Past three, one line
// now counts them and names a few, `criticalPathTotals` ends with their number, and
// asked for by name each shows its sections as before. The same in a link, where
// every one is still named, many to a line.
//
// VERSION 5(2026-12-27, FRAGMENT-ISSUES rows 5b-2432 and 5b-2480):
//   * EVERY FIGURE HAS ITS UNIT, in L/s, m/s, Pa and Pa/m, with Revit's own
//     number in brackets. Version 4 printed Revit's own numbers alone and called
//     them "internal units", which nobody can size a fan with.
//   * A SYSTEM WITH NO CRITICAL PATH SAYS SO. It read "= 0 (internal units)",
//     a fan with nothing to overcome.
//   * A NAME NO SYSTEM HAS IS SAID, with some of the names there are, and
//     `systems` holds only the systems reported on - it held every one in the
//     model whatever name was asked. The name may be left out, and "all" typed
//     exactly is every system, as in the other cards that take a name.
//
// VERSION 4(2026-12-26, FRAGMENT-ISSUES row 5b-2340) - A READ THAT FAILED IS NOT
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
// THE CONVERSION IS ARITHMETIC, NOT THE UNITS API, which changed at Revit 2021.
// Revit holds a pressure in kg/(ft.s2), a friction in kg/(ft2.s2), a flow in
// ft3/s and a velocity in ft/s, so each is one factor. Revit's own number stays
// beside each, so a factor that is wrong can be seen and not only trusted.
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

// VERSION 5: Revit's own number into the unit a modeller reads, both printed.
const double PaPerRevitPressure = 1.0 / 0.3048;          // kg/(ft.s2) to Pa
const double PaPerMetrePerRevitFriction = 1.0 / 0.09290304;  // kg/(ft2.s2) to Pa/m
const double LitresPerCubicFoot = 28.316846592;          // ft3/s to L/s
const double MetresPerFoot = 0.3048;                     // ft/s to m/s
Func<double, double, string, string> inUnit = (value, factor, unit) =>
{
    var culture = System.Globalization.CultureInfo.InvariantCulture;
    return (value * factor).ToString("0.###", culture) + " " + unit
        + " (" + value.ToString("0.######", culture) + ")";
};

// VERSION 5: left out or "all" is every system; else the name holds the text.
Func<string, bool> nameAsked = systemName =>
{
    var text = (systemNameContains ?? "").Trim();
    return text.Length == 0 || string.Equals(text, "all", StringComparison.OrdinalIgnoreCase)
        || (systemName ?? "").IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0;
};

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

// Both system kinds, walked the same way. VERSION 5: only the ones asked for are
// kept - `systems` is printed, and is what the answer is about.
var systems = new List<MEPSystem>();
{
    var everyName = new List<string>();
    foreach (var kind in new[] { typeof(MechanicalSystem), typeof(PipingSystem) })
        foreach (var element in new FilteredElementCollector(doc).OfClass(kind).WhereElementIsNotElementType())
        {
            var found = element as MEPSystem;
            if (found == null) continue;
            everyName.Add(found.Name ?? "");
            if (nameAsked(found.Name)) systems.Add(found);
        }

    if (everyName.Count == 0)
        findings.Add("This model has no duct or pipe system in it.");
    else if (systems.Count == 0)
        findings.Add(string.Format("NO SYSTEM'S NAME HOLDS '{0}', so nothing was read. This model has {1} duct and pipe "
            + "system(s){2}: {3}. Leave the name out for every one.", (systemNameContains ?? "").Trim(), everyName.Count,
            everyName.Count > 8 ? ", 8 of them" : "",
            string.Join(", ", everyName.OrderBy(n => n, StringComparer.OrdinalIgnoreCase).Take(8))));
    else if (string.Equals((systemNameContains ?? "").Trim(), "all", StringComparison.OrdinalIgnoreCase))
        findings.Add("\"all\" was read as every system, not as text a name holds.");
}

// VERSION 6: past this many, the systems with no critical path are said in one
// line - in this model and in each link.
const int NoPathOneByOne = 3;
var noCriticalPath = 0;

// The braces keep `losses` out of the reply: it only puts the totals in order.
// Its total, its line for `criticalPathTotals`, its own lines for `findings`, and
// its name where Revit names no critical path for it - null for every other.
{
var losses = new List<Tuple<double, string, List<string>, string>>();
foreach (var system in systems)
{
    var here = new List<string>();
    var name = system.Name ?? "";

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

    here.Add(string.Format("'{0}' - {1} section(s):", name, sectionCount));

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

        rows.Add(string.Format("    section {0}: flow {1}, velocity {2}, loss {3}, friction {4}{5}",
            number, inUnit(flow, LitresPerCubicFoot, "L/s"), inUnit(velocity, MetresPerFoot, "m/s"),
            inUnit(loss, PaPerRevitPressure, "Pa"), inUnit(friction, PaPerMetrePerRevitFriction, "Pa/m"),
            onCritical ? "   <-- CRITICAL PATH" : ""));
    }

    // VERSION 5: no critical path, and a critical path none of whose sections
    // could be read, are two different answers and neither is a loss of 0.
    var noCritical = criticalSeen > 0 ? ""
        : criticalNumbers.Count == 0 ? "no critical path - Revit names none for this system"
        : string.Format("NOT READ (Revit names {0} section(s) on its critical path, and none of them could be read)",
            criticalNumbers.Count);

    // Critical path first - it is what sizes the plant.
    if (criticalWhy.Length > 0)
        here.Add("    CRITICAL PATH: COULD NOT BE READ - " + criticalWhy + ". The rows below are this "
            + "system's sections, with none marked");
    else if (noCritical.Length > 0)
        here.Add("    CRITICAL PATH: " + noCritical + ". That is not a loss of 0 - a system that is sectioned "
            + "and names no index run is usually not fully connected end to end");
    else
        here.Add(string.Format("    CRITICAL PATH: {0} section(s), total pressure loss {1}. "
            + "This is what the fan or pump has to overcome",
            criticalSeen, inUnit(criticalLoss, PaPerRevitPressure, "Pa")));

    // VERSION 3 (D-64): said only under a system that passed a section over.
    if (unreadHere > 0)
    {
        skippedSections += unreadHere;
        here.Add(string.Format("    {0} of its {1} section(s) could not be read and are in neither the "
            + "rows below nor the critical-path total above - that total may be short", unreadHere, sectionCount));
    }

    foreach (var row in rows) here.Add(row);

    losses.Add(Tuple.Create(criticalWhy.Length > 0 || noCritical.Length > 0 ? double.NegativeInfinity : criticalLoss,
        criticalWhy.Length > 0
        ? string.Format("{0} = NOT READ ({1})", name, criticalWhy)
        : string.Format("{0} = {1}", name,
                noCritical.Length > 0 ? noCritical : inUnit(criticalLoss, PaPerRevitPressure, "Pa"))
            + (unreadHere == 0 ? "" : string.Format(" - may be short, {0} section(s) not read", unreadHere)),
        here, criticalWhy.Length == 0 && criticalNumbers.Count == 0 ? name : null));
    systemsCalculated++;
}

// VERSION 6: the tables, the highest loss first; then the systems with no critical
// path, one by one while they are few and in one line when they are not.
foreach (var one in losses.Where(l => l.Item4 == null).OrderByDescending(l => l.Item1)) findings.AddRange(one.Item3);
var noPath = losses.Where(l => l.Item4 != null).ToList();
noCriticalPath = noPath.Count;
if (noPath.Count <= NoPathOneByOne) foreach (var one in noPath) findings.AddRange(one.Item3);
else findings.Add(string.Format("{0} system(s) have no critical path - no flow, or not joined to equipment: {1} and {2} more. "
    + "That is not a loss of 0. Ask for one by its name to see its sections",
    noPath.Count, string.Join(", ", noPath.Take(NoPathOneByOne).Select(l => l.Item4)), noPath.Count - NoPathOneByOne));

// VERSION 5: the highest total first, and past ten systems the ten highest are
// said before the tables - in a model of 150 the worst one was 2,000 lines down.
// VERSION 6: more than three with no critical path are one line here too.
criticalPathTotals.AddRange(losses.Where(l => l.Item4 == null || noPath.Count <= NoPathOneByOne)
    .OrderByDescending(l => l.Item1).Select(l => l.Item2));
if (noPath.Count > NoPathOneByOne) criticalPathTotals.Add(string.Format("and {0} with no critical path", noPath.Count));
if (losses.Count > 10 && losses.Any(l => l.Item1 > double.NegativeInfinity))
    findings.Insert(0, "Highest critical path totals: " + string.Join("; ", losses.Where(l => l.Item1 > double.NegativeInfinity)
        .OrderByDescending(l => l.Item1).Take(10).Select(l => l.Item2)));
}

if (uncalculated.Count > 0)
{
    findings.Add(string.Format("{0} system(s) UNCALCULATED - listed above. Use FIND_DEAD_ENDS to "
        + "find the break and CONNECT_OPEN_ENDS to close it", uncalculated.Count));
}

findings.AddRange(systemsNotRead);

// With no system to read, why there is none stands first.
findings.Insert(systems.Count == 0 ? findings.Count : 0, string.Format("{0} system(s) with hydraulics calculated{3}, {1} uncalculated{2}. "
    + "In brackets is Revit's own number: flow in ft3/s, velocity in ft/s, pressure in kg/(ft.s2), friction in "
    + "kg/(ft2.s2). Compare one with the system's own properties in Revit, where the same figures appear",
    systemsCalculated, uncalculated.Count,
    systemsNotRead.Count == 0 ? "" : string.Format(", {0} that could not be read", systemsNotRead.Count),
    noCriticalPath <= NoPathOneByOne ? "" : string.Format(" ({0} of them with no critical path)", noCriticalPath)));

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
    var linkNamed = 0;
    // Its loss, its line, and its name where Revit names no critical path for it.
    var rows = new List<Tuple<double, string, string>>();
    foreach (var system in linkSystems)
    {
        var name = system.Name ?? "";
        if (!nameAsked(name)) continue;
        linkNamed++;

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
        var linkSeen = 0;
        for (var index = 0; index < sectionCount; index++)
        {
            try
            {
                var section = mech != null ? mech.GetSectionByIndex(index) : pipe.GetSectionByIndex(index);
                if (section == null) linkUnread++;
                else if (criticalNumbers.Contains(section.Number))
                {
                    criticalLoss += section.TotalPressureLoss;
                    linkSeen++;
                }
            }
            catch (Exception) { linkUnread++; }
        }

        linkCalculated++;
        rows.Add(Tuple.Create(criticalWhy.Length == 0 && linkSeen > 0 ? criticalLoss : double.NegativeInfinity, criticalWhy.Length > 0
            ? string.Format("  {0} - '{1}' critical path NOT READ ({2})", linked.Title, name, criticalWhy)
            : string.Format("  {0} - '{1}' {2}{3}", linked.Title, name,
                linkSeen > 0 ? "critical path " + inUnit(criticalLoss, PaPerRevitPressure, "Pa")
                    : criticalNumbers.Count == 0 ? "no critical path - Revit names none for this system"
                    : "critical path NOT READ (none of its sections could be read)",
                linkUnread == 0 ? "" : string.Format(" - may be short, {0} section(s) not read", linkUnread)),
            criticalWhy.Length == 0 && criticalNumbers.Count == 0 ? name : null));
    }

    linksSearched++;
    linkedTotal += linkCalculated;
    linkedMatches.Add(string.Format("{0}: {1} system(s) calculated, {2} UNCALCULATED{3}{4}",
        linked.Title, linkCalculated, linkUncalculated,
        linkNotRead == 0 ? "" : string.Format(", {0} that could not be read", linkNotRead),
        linkListWhy.Length > 0 ? " - its list of systems COULD NOT ALL BE READ: " + linkListWhy
            : linkNamed == 0 && linkSystems.Count > 0 ? string.Format(" - no system's name holds '{0}', of the {1} in it",
                (systemNameContains ?? "").Trim(), linkSystems.Count) : ""));
    // VERSION 6: as above. A link's systems stand nowhere else, so every name is
    // given here, twenty to a line.
    linkedMatches.AddRange(rows.Where(r => r.Item3 == null).OrderByDescending(r => r.Item1).Select(r => r.Item2));
    var linkNoPath = rows.Where(r => r.Item3 != null).ToList();
    if (linkNoPath.Count <= NoPathOneByOne) linkedMatches.AddRange(linkNoPath.Select(r => r.Item2));
    else
    {
        linkedMatches.Add(string.Format("  {0} - {1} system(s) have no critical path - no flow, or not joined to equipment. "
            + "That is not a loss of 0. They are:", linked.Title, linkNoPath.Count));
        for (var from = 0; from < linkNoPath.Count; from += 20)
            linkedMatches.Add("    " + string.Join(", ", linkNoPath.Skip(from).Take(20).Select(r => r.Item3)));
    }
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
