// NOT STANDALONE. Assumes `doc` and `elements` are in scope; leaves `findings`,
// `summary`, `typesReported`, `emptyGroups`, `missingFamilies`, `noneRules`
// and `notRoutable` behind.
//
// READ ONLY. Opens no transaction and needs none.
//
// A SIZE OUTSIDE EVERY RULE'S RANGE GETS NO FITTING AT ALL, with no error and no
// warning - the run just stays unconnected at that junction. That gap is what
// this fragment is really for, so the COVERED SIZE RANGE per group is reported
// explicitly rather than left to be worked out from a table of numbers.
//
// A RULE POINTING AT AN UNLOADED FAMILY LOOKS LIKE A BUG AND IS NOT. The rule is
// fine; the family is gone. Same symptom as an empty group, different fix, so
// the two are reported separately.
//
// AN EMPTY GROUP IS A REAL ANSWER. A type with no cap rule cannot cap a run.
// Reporting only the groups that have rules hides exactly the group somebody is
// asking about when a run will not close.
//
// THE SIZE WINDOW COMES FROM GetCriterion(i), NOT FROM A GetCriteria()
// COLLECTION - that method exists on no release.
//
// VERSION 2 (2026-12-11, issue #1995, row 5b-2237). Each rule numbered as
// SET_ROUTING_PREFERENCE's ruleIndex counts, 0 the top; every size window of a
// rule, not the last alone; the type's Preferred Junction Type; a gap between
// two rules' ranges; and Flange, the dialog's name, for MechanicalJoints.
// Still version 2, before any proof (the Group SU run, 2026-12-11): a rule at
// Revit's own All reads "All", not +/-3048...e29 mm, and is not warned about.
//
// VERSION 3 (2026-12-18, row 5b-2273, issue #1994): `elements` is optional. With
// nothing selected every pipe type and duct type in the model is read, and the
// first finding says so.
//
// VERSION 4 (2026-12-28, row 5b-2328, issue #2116): A RULE SET TO NONE IS NOT A
// MISSING FAMILY. The dialog lets a rule be None, and Revit hands that over as an
// invalid part id - "no MEPPart will be allowed when the conditions satisfy the
// criteria in this rule", in its own API notes. Looked up, that found nothing and
// was reported as a family to load, and the rule's sizes as covered. Such a rule
// reads "None - no part is set", is listed in `noneRules`, and its sizes are not
// counted as covered. A rule Revit will not give is said, not passed over.
//
// SIZES ARE INTERNAL FEET, MULTIPLIED BY 304.8. Plain arithmetic at the edge,
// never a units API - that is the call that breaks at Revit 2021.

var findings = new List<string>();
// EVERY RULE ON ONE LINE, AS A STRING. `findings` is a list, and a list is
// abbreviated to its first three entries before a reader sees it - so a type
// with eight rule groups showed three and read as though it had three. A
// string is not abbreviated. This is the line somebody actually reads when
// deciding whether one type's fittings can be copied onto another.
var summary = "";
var summaryRows = new List<string>();
var typesReported = 0;
var emptyGroups = new List<string>();
var missingFamilies = new List<string>();
// VERSION 4 (row 5b-2328) - see the header.
var noneRules = new List<string>();
var notRoutable = new List<string>();

// The groups worth reporting. Undefined is Revit's own placeholder.
var groups = new List<RoutingPreferenceRuleGroupType>
{
    RoutingPreferenceRuleGroupType.Segments,
    RoutingPreferenceRuleGroupType.Elbows,
    RoutingPreferenceRuleGroupType.Junctions,
    RoutingPreferenceRuleGroupType.Crosses,
    RoutingPreferenceRuleGroupType.Transitions,
    RoutingPreferenceRuleGroupType.Unions,
    RoutingPreferenceRuleGroupType.MechanicalJoints,
    RoutingPreferenceRuleGroupType.Caps,
};

// REVIT'S OWN "ALL" (version 2, the Group SU run on 2026-12-11). A rule set to
// All in the dialog holds Revit's bottom and top sizes, about 10^30 feet each
// way, so it printed as -304800000000000000000000000000000 to 3048... mm with an
// "OUTSIDE this range" warning that was never true. A side that is All's own is
// written "All" - or "up to"/"and up" when only one side is - and a rule that is
// All both ways covers every size. Read once; not readable, the numbers stand.
PrimarySizeCriterion allSizes = null;
try { allSizes = PrimarySizeCriterion.All(); }
catch (Exception) { allSizes = null; }
Func<double, double, bool> isAllSide = (sideFeet, allFeet) =>
    Math.Abs(allFeet) > 1e6 && Math.Abs(sideFeet - allFeet) <= Math.Abs(allFeet) * 1e-6;

// Dedupe to types: an instance resolves to its type, a type is used as-is.
var seenTypes = new HashSet<ElementId>();
var typesToReport = new List<MEPCurveType>();

// VERSION 3 (row 5b-2273): NOTHING HANDED IN READS EVERY PIPE AND DUCT TYPE.
// With nothing selected the add-in refused - "elements never supplied" - and a
// SELECT_TYPES step was needed first, for a job that only reads. Pipe and duct
// types only: flex, cable tray and conduit types carry no routing preferences a
// modeller sets, and would only fill `notRoutable`.
var handedIn = (elements ?? new List<Element>()).Where(e => e != null).ToList();
var readAll = handedIn.Count == 0;
if (readAll)
{
    foreach (var found in new FilteredElementCollector(doc).OfClass(typeof(PipeType)).ToElements())
        handedIn.Add(found);
    foreach (var found in new FilteredElementCollector(doc).OfClass(typeof(DuctType)).ToElements())
        handedIn.Add(found);
}

foreach (var element in handedIn)
{
    if (element == null) continue;
    var asType = element as MEPCurveType;
    var type = asType ?? doc.GetElement(element.GetTypeId()) as MEPCurveType;

    if (type == null)
    {
        notRoutable.Add(string.Format("'{0}' is not a pipe or duct type and has no routing "
            + "preferences", element.Name));
        continue;
    }

    if (seenTypes.Add(type.Id)) typesToReport.Add(type);
}

foreach (var type in typesToReport)
{
    RoutingPreferenceManager manager = null;
    try { manager = type.RoutingPreferenceManager; }
    catch (Exception) { manager = null; }

    if (manager == null)
    {
        notRoutable.Add(string.Format("'{0}' has no routing preference manager", type.Name));
        continue;
    }

    typesReported++;
    findings.Add(string.Format("TYPE '{0}':", type.Name));
    var groupParts = new List<string>();

    // THE PREFERRED JUNCTION TYPE (version 2) - Tee or Tap, a setting of the
    // type that decides which of the Junctions rules Revit reaches for first.
    var junctionSaid = "could not be read";
    try { junctionSaid = manager.PreferredJunctionType.ToString(); }
    catch (Exception) { junctionSaid = "could not be read"; }
    findings.Add(string.Format("    Preferred junction type: {0}", junctionSaid));

    foreach (var group in groups)
    {
        // THE DIALOG'S NAME (version 2, row 5b-2237): Revit's Routing
        // Preferences dialog calls MechanicalJoints "Flange", and so does this.
        var groupName = group == RoutingPreferenceRuleGroupType.MechanicalJoints ? "Flange" : group.ToString();

        var ruleCount = 0;
        try { ruleCount = manager.GetNumberOfRules(group); }
        catch (Exception) { ruleCount = 0; }

        if (ruleCount == 0)
        {
            emptyGroups.Add(string.Format("'{0}' has NO {1} rule", type.Name, groupName));
            findings.Add(string.Format("    {0,-22} NO RULE - this type cannot place a {1} at all",
                groupName, groupName));
            continue;
        }

        var lowestMm = double.MaxValue;
        var highestMm = double.MinValue;
        var sawSize = false;
        var coversEverySize = false;
        var windowsMm = new List<double[]>();
        var noneHere = 0;

        findings.Add(string.Format("    {0,-22} {1} rule(s):", groupName, ruleCount));

        for (var i = 0; i < ruleCount; i++)
        {
            RoutingPreferenceRule rule = null;
            try { rule = manager.GetRule(group, i); }
            catch (Exception) { rule = null; }
            if (rule == null)
            {
                findings.Add(string.Format("        rule {0}: could NOT be read - Revit would not give it, so the "
                    + "sizes below may leave it out", i));
                groupParts.Add(string.Format("{0}=<rule {1} not read>", groupName, i));
                continue;
            }

            // NONE, which is a choice made in the dialog (version 4), and then the
            // family the rule points at. Missing means UNLOADED, not broken.
            var isNone = rule.MEPPartId == null || rule.MEPPartId == ElementId.InvalidElementId;
            var part = isNone ? null : doc.GetElement(rule.MEPPartId);
            string partName;
            if (isNone)
            {
                partName = "None - no part is set";
                noneHere++;
                noneRules.Add(string.Format("'{0}' / {1} rule {2}", type.Name, groupName, i));
            }
            else if (part == null)
            {
                partName = "<FAMILY NOT LOADED - the rule is fine, the family is gone>";
                missingFamilies.Add(string.Format("'{0}' / {1} rule {2} points at a family that is "
                    + "not in this project", type.Name, groupName, i));
            }
            else
            {
                var partType = part as ElementType;
                partName = partType == null ? part.Name
                    : string.Format("{0}: {1}", partType.FamilyName, partType.Name);
            }

            // EVERY size window, through GetCriterion (version 2 - version 1
            // kept only the last of several). See the header. A rule with no
            // size criterion covers every size.
            var windows = new List<string>();
            try
            {
                for (var c = 0; c < rule.NumberOfCriteria; c++)
                {
                    var size = rule.GetCriterion(c) as PrimarySizeCriterion;
                    if (size == null) continue;

                    var minMm = size.MinimumSize * 304.8;
                    var maxMm = size.MaximumSize * 304.8;
                    var lowIsAll = allSizes != null && isAllSide(size.MinimumSize, allSizes.MinimumSize);
                    var highIsAll = allSizes != null && isAllSide(size.MaximumSize, allSizes.MaximumSize);
                    if (lowIsAll && highIsAll)
                    {
                        windows.Add("All");
                        if (!isNone) coversEverySize = true;
                        continue;
                    }
                    if (lowIsAll) windows.Add(string.Format("up to {0:0.#} mm", maxMm));
                    else if (highIsAll) windows.Add(string.Format("{0:0.#} mm and up", minMm));
                    else windows.Add(string.Format("{0:0.#} to {1:0.#} mm", minMm, maxMm));
                    // The sizes of a None rule get no part, so none is covered by it.
                    if (isNone) continue;
                    windowsMm.Add(new[] { minMm, maxMm });

                    if (minMm < lowestMm) lowestMm = minMm;
                    if (maxMm > highestMm) highestMm = maxMm;
                    sawSize = true;
                }
            }
            catch (Exception) { }
            if (windows.Count == 0 && !isNone) coversEverySize = true;
            var window = windows.Count == 0 ? "any size" : string.Join(" + ", windows.ToArray());

            // THE POSITION IS SET_ROUTING_PREFERENCE'S ruleIndex (version 2):
            // 0 is the top row, as the card that changes it counts.
            findings.Add(string.Format("        rule {0}: {1,-28} {2}", i, window, partName));
            groupParts.Add(string.Format("{0}={1}", groupName, partName));
        }

        if (ruleCount == 0) groupParts.Add(string.Format("{0}=NONE", groupName));
        if (noneHere == ruleCount)
            findings.Add(string.Format("        no rule here sets a part, so this type places no {0} at all", groupName));

        // A side at All's own reaches every size that way - nothing is left
        // outside on that side, so only the side that stops is named.
        var lowestIsAll = allSizes != null && isAllSide(lowestMm / 304.8, allSizes.MinimumSize);
        var highestIsAll = allSizes != null && isAllSide(highestMm / 304.8, allSizes.MaximumSize);
        if (lowestIsAll && highestIsAll) coversEverySize = true;

        if (sawSize && !coversEverySize)
        {
            if (lowestIsAll)
                findings.Add(string.Format("        covered up to {0:0.#} mm - ABOVE this Revit inserts "
                    + "NOTHING, with no warning", highestMm));
            else if (highestIsAll)
                findings.Add(string.Format("        covered from {0:0.#} mm up - BELOW this Revit inserts "
                    + "NOTHING, with no warning", lowestMm));
            else
                findings.Add(string.Format("        covered {0:0.#} to {1:0.#} mm - OUTSIDE this range "
                    + "Revit inserts NOTHING, with no warning", lowestMm, highestMm));

            // A GAP BETWEEN TWO RULES is the same silence inside the range
            // (version 2): a size no rule covers gets no part. The windows are
            // walked in order of their minimum; half a millimetre is rounding.
            windowsMm.Sort((a, b) => a[0].CompareTo(b[0]));
            var reach = windowsMm[0][1];
            for (var w = 1; w < windowsMm.Count; w++)
            {
                if (windowsMm[w][0] > reach + 0.5)
                {
                    findings.Add(string.Format("        GAP: no {0} rule {3}covers {1:0.#} to {2:0.#} mm - "
                        + "a size between gets no part. Fine where no pipe or duct comes in those "
                        + "sizes; check the segment's size list", groupName, reach, windowsMm[w][0],
                        noneHere > 0 ? "that sets a part " : ""));
                }
                if (windowsMm[w][1] > reach) reach = windowsMm[w][1];
            }
        }
    }

    // One line per type. See the note beside `summary`.
    summaryRows.Add(string.Format("{0}: {1}", type.Name,
        string.Join(", ", groupParts.ToArray())));
}

if (emptyGroups.Count > 0)
{
    findings.Add(string.Format("{0} empty rule group(s) - a type with no rule for a group cannot "
        + "place that fitting, which is one cause of a run that will not close",
        emptyGroups.Count));
}

if (missingFamilies.Count > 0)
{
    findings.Add(string.Format("{0} rule(s) point at a family NOT LOADED in this project. The rules "
        + "are fine - load the families", missingFamilies.Count));
}

// VERSION 4 (row 5b-2328): beside the missing families, and not one of them.
if (noneRules.Count > 0)
{
    findings.Add(string.Format("{0} rule(s) are set to None: no part is set, so Revit inserts nothing at their "
        + "sizes. No family is missing - choose a part in the type's Routing Preferences if one is wanted",
        noneRules.Count));
}

summary = string.Join("  ||  ", summaryRows.ToArray());

findings.Insert(0, string.Format("{0} pipe/duct type(s) reported{4}; {1} empty group(s), {2} rule(s) "
    + "with a missing family, {5} rule(s) set to None, {3} thing(s) handed in that have no routing preferences",
    typesReported, emptyGroups.Count, missingFamilies.Count, notRoutable.Count,
    readAll ? " - nothing was handed in, so every pipe and duct type in the model was read" : "", noneRules.Count));
