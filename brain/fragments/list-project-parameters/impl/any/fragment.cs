// NOT STANDALONE. Assumes `doc` and `nameContains` are in scope, and leaves
// `parameterCount`, `parameterList`, `sharedCount`, `totalInModel` and
// `findings` behind.
//
// READ ONLY. Opens no transaction and needs none.
//
// MANAGE > PROJECT PARAMETERS. Every definition in the project's parameter
// bindings, the list that dialog shows: its name, instance or type binding,
// shared (with the GUID of its SharedParameterElement) or not, whether its
// value varies across group instances, and the categories it is bound to.
// The same walk REMOVE_PROJECT_PARAMETER makes before it removes anything;
// this one stops at the list.
//
// A FAMILY HAS NO PROJECT PARAMETERS - its own are family parameters
// (REPORT_FAMILY_PARAMETERS). Said, never answered as an empty project.
//
// NO GROUP, NO DATA TYPE. Definition.ParameterGroup is gone after 2024 and
// GetGroupTypeId is not on 2020 or 2021 (tools/api-surface, 2026-12-03).

var parameterCount = 0;
var parameterList = "";
var sharedCount = 0;
var totalInModel = 0;
var findings = new List<string>();

// "all", or nothing, is no narrowing. Several parts with commas or
// semicolons between; any one matches, ignoring case.
var said = (nameContains ?? "").Trim();
var parts = new List<string>();
if (said != "" && !string.Equals(said, "all", StringComparison.OrdinalIgnoreCase))
    parts = said.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
        .Select(p => p.Trim()).Where(p => p != "").ToList();

if (doc.IsFamilyDocument)
{
    findings.Add("This is a family, and a family has no project parameters - its own parameters are "
        + "family parameters, listed by REPORT_FAMILY_PARAMETERS. Nothing was read as a project parameter.");
}
else
{
    var lines = new List<Tuple<string, string>>();
    var it = doc.ParameterBindings.ForwardIterator();
    it.Reset();
    while (it.MoveNext())
    {
        var definition = it.Key;
        var binding = it.Current as ElementBinding;
        if (definition == null || binding == null) continue;
        totalInModel++;

        var name = definition.Name ?? "";
        if (parts.Count > 0 && !parts.Any(p => name.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0))
            continue;

        var internalDef = definition as InternalDefinition;
        var shared = internalDef != null ? doc.GetElement(internalDef.Id) as SharedParameterElement : null;
        if (shared != null) sharedCount++;

        var categories = new List<string>();
        if (binding.Categories != null)
            foreach (Category c in binding.Categories)
                if (c != null) categories.Add(c.Name);
        categories.Sort(StringComparer.OrdinalIgnoreCase);

        var line = name
            + " | " + (binding is InstanceBinding ? "instance" : "type")
            + " | " + (shared != null ? "shared, GUID " + shared.GuidValue : "not shared")
            + " | " + (internalDef != null && internalDef.VariesAcrossGroups ? "values can vary by group instance"
                                                                              : "same value in every group instance")
            + " | " + (categories.Count == 0 ? "bound to no category" : string.Join(", ", categories));
        lines.Add(Tuple.Create(name, line));
    }

    lines.Sort((a, b) => string.Compare(a.Item1, b.Item1, StringComparison.OrdinalIgnoreCase));
    parameterCount = lines.Count;
    parameterList = string.Join("  ||  ", lines.Select(l => l.Item2));

    // THE WHOLE ANSWER AS ONE LINE - a reply shows a list's first entries and
    // its count, and this line carries the answer in words.
    if (totalInModel == 0)
        findings.Add("This model has no project parameters - Manage > Project Parameters is empty.");
    else if (parts.Count > 0 && parameterCount == 0)
        findings.Add("No project parameter's name holds " + string.Join(" or ", parts.Select(p => "\"" + p + "\""))
            + " - the model has " + totalInModel + " project parameter(s) in all.");
    else
        findings.Add(parameterCount + " project parameter(s)"
            + (parts.Count > 0 ? " whose name holds " + string.Join(" or ", parts.Select(p => "\"" + p + "\""))
                + ", of " + totalInModel + " in the model" : "")
            + "; " + sharedCount + " shared, " + (parameterCount - sharedCount) + " not shared.");
    findings.AddRange(lines.Select(l => l.Item2));
}
