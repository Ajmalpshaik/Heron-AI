// NOT STANDALONE. Assumes `doc`, `elements`, `sourceTypeName` and `groups`
// are in scope; leaves `rulesCopied`, `groupsCopied`, `typesTouched`,
// `sourceTypes`, `summary`, `skipped`, `notRoutable`, `unverified`, `refused`
// and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION and does not open one (Golden Rule 16), so
// copying every group is one undo entry.
//
// A GROUP HOLDS MORE THAN ONE RULE. A real copper type carries a full tee AND
// a reduced tee under Junctions, covering different sizes. That is why this
// rebuilds a whole group rather than replacing one rule.
//
// SEGMENTS IS EXCLUDED UNLESS NAMED. The segment carries the MATERIAL, so
// copying it silently replaces what the type is made of - and on a type
// somebody has just pointed at their own segment, that undoes the work
// without a word.
//
// EVERYTHING IS RESOLVED BEFORE ANYTHING IS CLEARED. A group is rebuilt by
// removing every rule and adding new ones, so failing halfway leaves it EMPTY
// - and an empty group inserts no fitting at all, with no error. A group
// whose parts cannot all be resolved is left exactly as it was.
//
// THE SIZE WINDOW TRAVELS WITH THE RULE. A rebuilt rule with no criterion
// covers every size, and a size outside every rule's range gets NO fitting.
// Criteria stay in internal feet the whole way - no units call is made. A
// criterion that cannot be read leaves the whole group alone.
//
// VERSION 2 (2026-12-21):
//   A PIPE TYPE NEVER TAKES A DUCT TYPE'S FITTINGS. Every project has a type
//   called "Default" or "Standard" for pipes, for ducts and for flex, and
//   version 1 copied from the first one the search met, whatever it was. The
//   source is now chosen for EACH target: a type of that name of the target's
//   own kind, in its own family first ("Round Duct" for a round duct). Two that
//   fit equally are named and neither is used.
//   A FAILED REBUILD IS PUT BACK. Version 1 cleared the group and then added the
//   rules, so one Revit refused left the group empty or half filled. Each group
//   is rebuilt in its own SubTransaction and rolled back when a rule is refused
//   or the count does not read back - it is left as it was, and named.
//
// VERSION 3 (2026-12-26, row 5b-2341):
//   THE PREFERRED JUNCTION GOES WITH THE JUNCTIONS. Tee or Tap is not one of the
//   rules - it is a setting of its own beside them - so version 2 copied every tee
//   and tap and left the target choosing the other kind. It is set in the same
//   SubTransaction and read back, so it and the rules are copied together or not
//   at all.
//
// VERSION 4 (2026-12-28, row 5b-2880), all three seen on Revit 2024:
//   A NO IS A NO. A source type that is not there was only a finding, so the answer
//   opened NOTHING CHANGED. `refused` holds the sentence when nothing was copied
//   because it was turned down.
//   A TYPE COPIED ONTO ITSELF IS SAID. It was passed over without a word.
//   WHAT IS SO ALREADY IS LEFT ALONE. The rules were taken out and put back the same,
//   which Revit counts as a change, so a second copy read KEPT. A group whose rules
//   and preferred junction are the source's already is not touched, and
//   `typesTouched` counts only a type that something was copied onto.
//   THE SOURCE IS NAMED WITH ITS FAMILY. "Family: Type" is taken beside the type's own
//   name, and `findings` says which source each type was given and what that one had:
//   four families can each have a "Default", and one with no rules read as a copy of 0.
//
// VERSION 5 (2026-12-28, row 5b-2328): A RULE SET TO NONE IS NAMED AS ONE. It
//   holds no part, so there is nothing to carry - but until now its family was
//   said not to be loaded, and to be loaded first. What is copied is the same.

var findings = new List<string>();
var refused = "";
var skipped = new List<string>();
var notRoutable = new List<string>();
var unverified = new List<string>();
var summaryRows = new List<string>();
var rulesCopied = 0;
var groupsCopied = 0;
var typesTouched = 0;
var summary = "";

var everyGroup = new Dictionary<string, RoutingPreferenceRuleGroupType>(
    StringComparer.OrdinalIgnoreCase)
{
    { "Segments", RoutingPreferenceRuleGroupType.Segments },
    { "Elbows", RoutingPreferenceRuleGroupType.Elbows },
    { "Junctions", RoutingPreferenceRuleGroupType.Junctions },
    { "Crosses", RoutingPreferenceRuleGroupType.Crosses },
    { "Transitions", RoutingPreferenceRuleGroupType.Transitions },
    { "Unions", RoutingPreferenceRuleGroupType.Unions },
    { "MechanicalJoints", RoutingPreferenceRuleGroupType.MechanicalJoints },
    { "Caps", RoutingPreferenceRuleGroupType.Caps },
};

var proceed = true;

// WHICH GROUPS. Empty means every FITTING group - Segments is material and is
// only copied when somebody names it. See the header.
var wantedGroups = new List<RoutingPreferenceRuleGroupType>();
var wantedNames = new List<string>();
var asked = (groups ?? "").Trim();

if (asked.Length == 0)
{
    foreach (var pair in everyGroup)
    {
        if (pair.Value == RoutingPreferenceRuleGroupType.Segments) continue;
        wantedGroups.Add(pair.Value);
        wantedNames.Add(pair.Key);
    }
}
else
{
    foreach (var piece in asked.Split(','))
    {
        var one = piece.Trim();
        if (one.Length == 0) continue;
        RoutingPreferenceRuleGroupType found;
        if (!everyGroup.TryGetValue(one, out found))
        {
            findings.Add(string.Format("'{0}' is not a routing preference group. It is one of: {1}",
                one, string.Join(", ", everyGroup.Keys.ToArray())));
            proceed = false;
            continue;
        }
        wantedGroups.Add(found);
        wantedNames.Add(one);
    }
}

if (proceed && wantedGroups.Count == 0)
{
    findings.Add("No group was named and none could be worked out, so nothing was copied.");
    proceed = false;
}

// THE SOURCE TYPES OF THAT NAME - which one is used is decided per target. The
// answer names them with their families (version 4); the types stay out of it.
var sourceTypes = new List<string>();
Func<List<MEPCurveType>> sources;
{
    var ofThatName = new List<MEPCurveType>();
    sources = () => ofThatName;
}
Func<MEPCurveType, string> familyAndType = curveType => curveType.FamilyName + ": " + curveType.Name;
if (proceed)
{
    var wantedSource = (sourceTypeName ?? "").Trim();
    if (wantedSource.Length == 0)
    {
        findings.Add("No source type was named. This copies FROM a type that already has the "
            + "fittings wanted, so there is no sensible default.");
        proceed = false;
    }
    else
    {
        // By the type's name, or by "Family: Type" as every other tool takes it (version 4).
        Func<string, string> tight = words => string.Join(":", words.Split(':').Select(part => part.Trim()));
        var everyType = new List<MEPCurveType>();
        try
        {
            everyType = new FilteredElementCollector(doc).OfClass(typeof(MEPCurveType)).ToElements()
                .OfType<MEPCurveType>().Where(each => each.Name != null).ToList();
        }
        catch (Exception) { }
        sources().AddRange(everyType.Where(each => string.Equals(each.Name, wantedSource, StringComparison.OrdinalIgnoreCase)));
        if (sources().Count == 0)
            sources().AddRange(everyType.Where(each => string.Equals(tight(familyAndType(each)), tight(wantedSource),
                StringComparison.OrdinalIgnoreCase)));
        sourceTypes.AddRange(sources().Select(familyAndType));

        if (sourceTypes.Count == 0)
        {
            findings.Add(string.Format("No pipe or duct type is called '{0}' to copy from.{1}", wantedSource,
                everyType.Count == 0 ? "" : " This model has: " + string.Join(", ", everyType.Take(20).Select(familyAndType))
                    + (everyType.Count > 20 ? " and " + (everyType.Count - 20) + " more" : "") + "."));
            proceed = false;
        }
    }
}

Func<MEPCurveType, RoutingPreferenceManager> managerOf = curveType =>
{
    try { return curveType.RoutingPreferenceManager; }
    catch (Exception) { return null; }
};

if (proceed && !sources().Any(each => managerOf(each) != null))
{
    findings.Add(string.Format("'{0}' has no routing preference manager to copy from.",
        string.Join("', '", sourceTypes)));
    proceed = false;
}

// Version 4: whatever stopped it so far is the reason nothing was copied.
if (!proceed) refused = "NOTHING WAS COPIED: " + string.Join(" ", findings);
var alreadyTheSame = 0;

// The targets, deduped to types - two pipes of one type are ONE type.
var seenTypes = new HashSet<ElementId>();
var targets = new List<MEPCurveType>();
if (proceed)
{
    foreach (var element in elements)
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
        if (seenTypes.Add(type.Id)) targets.Add(type);
    }
}

foreach (var target in targets)
{
    var manager = managerOf(target);
    if (manager == null)
    {
        notRoutable.Add(string.Format("'{0}' has no routing preference manager", target.Name));
        continue;
    }

    // WHICH TYPE OF THAT NAME - one of the target's own kind (version 2).
    var sameKind = sources().Where(each => each.GetType() == target.GetType()
        && managerOf(each) != null).ToList();
    var sameFamily = sameKind.Where(each => string.Equals(each.FamilyName, target.FamilyName,
        StringComparison.OrdinalIgnoreCase)).ToList();
    if (sameFamily.Count > 0) sameKind = sameFamily;
    if (sameKind.Any(each => each.Id.Equals(target.Id)))   // copying onto itself is nothing, and said (version 4)
    {
        alreadyTheSame++;
        findings.Add(string.Format("'{0}' ({1}) is the type to copy FROM, so there was nothing to copy onto it",
            target.Name, target.FamilyName));
        continue;
    }
    if (sameKind.Count != 1)
    {
        notRoutable.Add(sameKind.Count == 0
            ? string.Format("'{0}' is a {1} type and no {1} type is called '{2}', so nothing was copied onto it",
                target.Name, target.FamilyName, (sourceTypeName ?? "").Trim())
            : string.Format("'{0}' ({1}): {2} types called '{3}' fit it equally ({4}), so none was used. Give the one "
                + "meant with its family, \"Family: Type\"", target.Name, target.FamilyName, sameKind.Count,
                (sourceTypeName ?? "").Trim(),
                string.Join(", ", sameKind.Select(each => familyAndType(each) + ", id " + each.Id.ToString()).ToArray())));
        continue;
    }
    var sourceType = sameKind[0];
    var sourceManager = managerOf(sourceType);

    var groupsBefore = groupsCopied;
    var groupParts = new List<string>();

    for (var g = 0; g < wantedGroups.Count; g++)
    {
        var group = wantedGroups[g];
        var groupName = wantedNames[g];

        var sourceCount = 0;
        try { sourceCount = sourceManager.GetNumberOfRules(group); }
        catch (Exception) { sourceCount = 0; }

        if (sourceCount == 0)
        {
            groupParts.Add(string.Format("{0}=source has none, left alone", groupName));
            continue;
        }

        // READ AND RESOLVE EVERYTHING FIRST. See the header - clearing before
        // knowing the rules can be rebuilt is how a group ends up empty.
        var partIds = new List<ElementId>();
        var descriptions = new List<string>();
        var criteriaPerRule = new List<List<PrimarySizeCriterion>>();
        var wholeGroupOk = true;

        for (var i = 0; i < sourceCount; i++)
        {
            RoutingPreferenceRule rule = null;
            try { rule = sourceManager.GetRule(group, i); }
            catch (Exception) { rule = null; }

            if (rule == null)
            {
                skipped.Add(string.Format("'{0}' {1} rule {2} could not be read", sourceType.Name,
                    groupName, i));
                wholeGroupOk = false;
                break;
            }

            // A RULE SET TO NONE (version 5). No part, so nothing to carry and
            // nothing to load.
            if (rule.MEPPartId == null || rule.MEPPartId == ElementId.InvalidElementId)
            {
                skipped.Add(string.Format("'{0}' {1} rule {2} is set to None - no part is set at its sizes - so "
                    + "there was nothing to copy; no family is missing", sourceType.Name, groupName, i));
                continue;
            }

            // A RULE POINTING AT AN UNLOADED FAMILY. Copying the id writes a
            // rule the target cannot use either, so it is named, not carried.
            var part = doc.GetElement(rule.MEPPartId);
            if (part == null)
            {
                skipped.Add(string.Format("'{0}' {1} rule {2} points at a family that is NOT "
                    + "LOADED, so it was not copied - load the family and run this again",
                    sourceType.Name, groupName, i));
                continue;
            }

            var criteria = new List<PrimarySizeCriterion>();
            try
            {
                for (var c = 0; c < rule.NumberOfCriteria; c++)
                {
                    var size = rule.GetCriterion(c) as PrimarySizeCriterion;
                    if (size == null) continue;
                    criteria.Add(new PrimarySizeCriterion(size.MinimumSize, size.MaximumSize));
                }
            }
            catch (Exception)
            {
                skipped.Add(string.Format("'{0}' {1} rule {2} has a size range that could not be read",
                    sourceType.Name, groupName, i));
                wholeGroupOk = false;
                break;
            }

            partIds.Add(rule.MEPPartId);
            descriptions.Add(rule.Description);
            criteriaPerRule.Add(criteria);
        }

        if (!wholeGroupOk)
        {
            groupParts.Add(string.Format("{0}=LEFT ALONE, source unreadable", groupName));
            continue;
        }

        if (partIds.Count == 0)
        {
            groupParts.Add(string.Format("{0}=LEFT ALONE, nothing copyable", groupName));
            continue;
        }

        // TEE OR TAP - read before anything is cleared (version 3). One that will
        // not be read is named, and the target keeps its own.
        PreferredJunctionType? wantedJunction = null;
        if (group == RoutingPreferenceRuleGroupType.Junctions)
        {
            try { wantedJunction = sourceManager.PreferredJunctionType; }
            catch (Exception error)
            {
                skipped.Add(string.Format("'{0}' preferred junction, tee or tap, could not be read, so '{1}' "
                    + "keeps its own: {2}", sourceType.Name, target.Name, error.Message));
            }
        }

        // THE SAME ALREADY (version 4): the same fittings in the same order, each with
        // the same words and size window, and the same preferred junction. One that will
        // not be read is not called the same.
        var same = false;
        try
        {
            same = manager.GetNumberOfRules(group) == partIds.Count
                && (wantedJunction == null || manager.PreferredJunctionType == wantedJunction.Value);
            for (var i = 0; same && i < partIds.Count; i++)
            {
                var standing = manager.GetRule(group, i);
                var windows = criteriaPerRule[i];
                same = standing.MEPPartId.Equals(partIds[i])
                    && (standing.Description ?? "") == (descriptions[i] ?? "")
                    && standing.NumberOfCriteria == windows.Count;
                for (var c = 0; same && c < windows.Count; c++)
                {
                    var window = standing.GetCriterion(c) as PrimarySizeCriterion;
                    same = window != null && Math.Abs(window.MinimumSize - windows[c].MinimumSize) < 1e-9
                        && Math.Abs(window.MaximumSize - windows[c].MaximumSize) < 1e-9;
                }
            }
        }
        catch (Exception) { same = false; }
        if (same)
        {
            alreadyTheSame++;
            groupParts.Add(string.Format("{0}=the same already, left alone", groupName));
            continue;
        }

        // Now, and only now, clear and rebuild - and put it back whole when any
        // of it is refused (version 2).
        SubTransaction step = null;
        Action putBack = () =>
        {
            if (step == null || !step.HasStarted() || step.HasEnded()) return;
            try { step.RollBack(); } catch (Exception) { }
        };
        try
        {
            step = new SubTransaction(doc);
            step.Start();
            var existing = manager.GetNumberOfRules(group);
            for (var i = existing - 1; i >= 0; i--) manager.RemoveRule(group, i);

            for (var i = 0; i < partIds.Count; i++)
            {
                var rebuilt = new RoutingPreferenceRule(partIds[i], descriptions[i]);
                foreach (var criterion in criteriaPerRule[i]) rebuilt.AddCriterion(criterion);
                manager.AddRule(group, rebuilt);
            }

            if (wantedJunction != null && manager.PreferredJunctionType != wantedJunction.Value)
                manager.PreferredJunctionType = wantedJunction.Value;
        }
        catch (Exception error)
        {
            putBack();
            unverified.Add(string.Format("'{0}' {1} could not be rebuilt, so it was left as it was: {2}",
                target.Name, groupName, error.Message));
            groupParts.Add(string.Format("{0}=FAILED, left as it was", groupName));
            continue;
        }

        // READ BACK. See the header.
        var after = 0;
        try { after = manager.GetNumberOfRules(group); }
        catch (Exception) { after = -1; }

        var junctionHeld = true;
        if (wantedJunction != null)
        {
            try { junctionHeld = manager.PreferredJunctionType == wantedJunction.Value; }
            catch (Exception) { junctionHeld = false; }
        }

        if (after == partIds.Count && junctionHeld)
        {
            step.Commit();
            groupsCopied++;
            rulesCopied += partIds.Count;
            groupParts.Add(string.Format("{0}={1} rule(s){2}", groupName, partIds.Count,
                wantedJunction == null ? "" : ", " + wantedJunction.Value + " preferred"));
        }
        else
        {
            putBack();
            if (!junctionHeld)
                unverified.Add(string.Format("'{0}' would not take {1} as its preferred junction, so {2} was "
                    + "left as it was", target.Name, wantedJunction.Value, groupName));
            else
                unverified.Add(string.Format("'{0}' {1} asked for {2} rule(s) and read back {3}, so it was left "
                    + "as it was", target.Name, groupName, partIds.Count, after));
            groupParts.Add(string.Format("{0}=UNVERIFIED, left as it was", groupName));
        }
    }

    if (groupsCopied > groupsBefore) typesTouched++;
    // Version 4: which source was used, of which family, and what it had to give.
    var nothingToGive = groupParts.All(part => part.EndsWith("=source has none, left alone"));
    findings.Add(string.Format("'{0}' from '{1}': {2}", familyAndType(target), familyAndType(sourceType),
        nothingToGive ? "that type has no rule in any of " + string.Join(", ", wantedNames) + ", so there was nothing to copy"
            : string.Join(", ", groupParts.ToArray())));
    summaryRows.Add(string.Format("{0}: {1}", target.Name,
        string.Join(", ", groupParts.ToArray())));
}

summary = string.Join("  ||  ", summaryRows.ToArray());

// Version 4: nothing copied because every type was turned down, not because all of
// it was so already or the source had nothing to give.
if (refused.Length == 0 && rulesCopied == 0 && alreadyTheSame == 0 && notRoutable.Count + unverified.Count > 0)
    refused = "NOTHING WAS COPIED: " + string.Join(". ", notRoutable.Concat(unverified));
else if (refused.Length == 0 && rulesCopied == 0 && alreadyTheSame > 0)
    findings.Add("Nothing had to be copied: what was asked for stands there already.");

findings.Insert(0, string.Format("{0} rule(s) copied across {1} group(s) onto {2} type(s); {3} "
    + "source rule(s) skipped, {4} group(s) unverified",
    rulesCopied, groupsCopied, typesTouched, skipped.Count, unverified.Count));

if (rulesCopied > 0)
{
    findings.Add("Editing a type changes EVERY element of that type. One Ctrl+Z puts all of "
        + "this back in a single step.");
}
