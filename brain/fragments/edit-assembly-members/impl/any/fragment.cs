// NOT STANDALONE. Assumes `doc`, `elements`, `action` and `assemblyName` are in
// scope; leaves `changed`, `changedIds`, `assemblyId`, `memberCount`,
// `leftOut`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION and does not open one (Golden Rule 16).
//
// ADD TO, OR TAKE OUT OF, AN ASSEMBLY THAT IS ALREADY THERE - Edit Assembly in
// the ribbon.
//
// WHICH ASSEMBLY IS NEVER GUESSED. It is the one selected with the elements,
// the one named, or - for taking out - the one every element is in. Matching
// assemblies share one name in Revit, so a name that two of them have is
// refused and the one meant has to be selected.
//
// AN ELEMENT IS IN ONE ASSEMBLY ONLY. One that belongs to another is named with
// that assembly and left where it is, never moved across.
//
// THE LAST MEMBER IS NOT TAKEN OUT. An assembly with nothing in it is a
// different job - Disassemble - and it takes the assembly's views with it.
//
// READ BACK. The members are read off the assembly after a regeneration; if
// they are not what was asked for, this throws and the host rolls all of it
// back.

var changed = 0;
var changedIds = new List<ElementId>();
var assemblyId = ElementId.InvalidElementId;
var memberCount = 0;
var leftOut = new List<string>();
string refused = null;
var findings = new List<string>();

var verb = (action ?? "").Trim().ToLowerInvariant();
var adding = verb == "add";
var wanted = (assemblyName ?? "").Trim();
if (!adding && verb != "remove") refused = "Say \"add\" or \"remove\" - \"" + (action ?? "").Trim() + "\" is neither.";

Func<Element, string> label = e => (e.Category == null ? "Element" : e.Category.Name) + " " + e.Id;
Func<AssemblyInstance, string> nameOf = a =>
{
    try { return a.AssemblyTypeName ?? ""; } catch (Exception) { return ""; }
};

// ---- the elements, and any assembly handed in with them --------------------
var picked = new List<Element>();
var handed = new List<AssemblyInstance>();
var seen = new HashSet<ElementId>();
foreach (var element in elements)
{
    if (element == null || !element.IsValidObject || !seen.Add(element.Id)) continue;
    var whole = element as AssemblyInstance;
    if (whole != null) handed.Add(whole);
    else picked.Add(element);
}

// ---- which assembly ---------------------------------------------------------
AssemblyInstance assembly = null;
var everyAssembly = new FilteredElementCollector(doc).OfClass(typeof(AssemblyInstance)).Cast<AssemblyInstance>().ToList();
if (refused == null)
{
    if (handed.Count > 1)
        refused = handed.Count + " assemblies are selected. Select the one to change, with the elements.";
    else if (handed.Count == 1)
    {
        assembly = handed[0];
        if (wanted.Length > 0 && !string.Equals(nameOf(assembly), wanted, StringComparison.OrdinalIgnoreCase))
            refused = "The assembly selected is \"" + nameOf(assembly) + "\" and the one named is \"" + wanted + "\". Say which.";
    }
    else if (wanted.Length > 0)
    {
        var same = everyAssembly.Where(a => string.Equals(nameOf(a), wanted, StringComparison.OrdinalIgnoreCase)).ToList();
        if (same.Count == 1) assembly = same[0];
        else if (same.Count > 1)
            refused = same.Count + " assemblies are called \"" + wanted + "\" - matching assemblies share a name. Select the one "
                + "meant together with the elements.";
        else
            refused = "No assembly is called \"" + wanted + "\"." + (everyAssembly.Count == 0 ? " This model has no assembly."
                : " It has: " + string.Join(", ", everyAssembly.Select(nameOf).Distinct().OrderBy(n => n).Take(20).ToArray()) + ".");
    }
    else if (!adding)
    {
        var owners = picked.Select(e => e.AssemblyInstanceId)
            .Where(id => id != null && id != ElementId.InvalidElementId).Distinct().ToList();
        if (owners.Count == 1) assembly = doc.GetElement(owners[0]) as AssemblyInstance;
        else
            refused = owners.Count == 0 ? "None of the elements handed in is in an assembly."
                : "The elements are in " + owners.Count + " different assemblies. Do one assembly at a time.";
    }
    if (refused == null && assembly == null)
        refused = "Say which assembly: give its name, or select it together with the elements.";
}
if (refused == null && picked.Count == 0)
    refused = adding ? "No element to add was handed in."
        : "Only the assembly itself is selected. To take something out, pick the element inside it - press Tab over it until it "
            + "is highlighted.";

Func<ElementId, string> borrower = id =>
{
    if (!doc.IsWorkshared) return null;
    string owner;
    return WorksharingUtils.GetCheckoutStatus(doc, id, out owner) == CheckoutStatus.OwnedByOtherUser
        ? (string.IsNullOrEmpty(owner) ? "another user" : owner) : null;
};
if (refused == null)
{
    var who = borrower(assembly.Id);
    if (who != null)
        refused = "The assembly \"" + nameOf(assembly) + "\" is borrowed by " + who + ". Ask them to relinquish it.";
}

// ---- what can go in, or come out --------------------------------------------
var before = new HashSet<ElementId>();
var ids = new List<ElementId>();
var name = "";
if (refused == null)
{
    assemblyId = assembly.Id;
    name = nameOf(assembly);
    before.UnionWith(assembly.GetMemberIds());
    memberCount = before.Count;

    foreach (var element in picked)
    {
        var owner = element.AssemblyInstanceId ?? ElementId.InvalidElementId;
        var inThis = before.Contains(element.Id);
        var who = borrower(element.Id);
        if (adding && inThis)
            leftOut.Add(label(element) + ": already in this assembly");
        else if (adding && owner != ElementId.InvalidElementId)
        {
            var other = doc.GetElement(owner) as AssemblyInstance;
            leftOut.Add(label(element) + ": in another assembly" + (other == null ? "" : ", \"" + nameOf(other) + "\"")
                + " - take it out of that one first");
        }
        else if (!adding && !inThis)
            leftOut.Add(label(element) + ": not in this assembly");
        else if (who != null)
            leftOut.Add(label(element) + ": borrowed by " + who);
        else
        {
            var fits = true;
            if (adding)
                try { fits = AssemblyInstance.AreElementsValidForAssembly(doc, new List<ElementId> { element.Id }, assembly.Id); }
                catch (Exception) { fits = false; }
            if (fits) ids.Add(element.Id);
            else leftOut.Add(label(element) + ": Revit does not take it in an assembly - a view's own element, one in a group, or "
                + "a kind Revit does not assemble");
        }
    }

    if (ids.Count == 0)
        refused = "Nothing was changed. " + string.Join("; ", leftOut.Take(10).ToArray()) + ".";
    else if (!adding && ids.Count == before.Count)
        refused = "That is every member of \"" + name + "\". An assembly is not emptied here - use Disassemble in Revit, which "
            + "removes the assembly and its views and keeps the elements.";
    else
    {
        var allowed = false;
        try
        {
            allowed = adding ? AssemblyInstance.AreElementsValidForAssembly(doc, ids, assembly.Id)
                : AssemblyInstance.CanRemoveElementsFromAssembly(assembly, ids);
        }
        catch (Exception) { allowed = false; }
        if (!allowed)
            refused = "Revit will not " + (adding ? "add these elements to" : "take these elements out of") + " \"" + name
                + "\" together - some go only with the element they belong to, such as insulation with its pipe. Nothing was "
                + "changed.";
    }
}

// ---- the change -------------------------------------------------------------
if (refused == null)
{
    var sharing = everyAssembly.Count(a => a.Id != assembly.Id && a.GetTypeId() == assembly.GetTypeId());
    string why = null;
    try
    {
        if (adding) assembly.AddMemberIds(ids); else assembly.RemoveMemberIds(ids);
        doc.Regenerate();
    }
    catch (Exception ex) { why = ex.Message; }
    // OUTSIDE THE TRY, so that it leaves the fragment and the host rolls back.
    if (why != null)
        throw new InvalidOperationException("Revit refused to change the assembly \"" + name + "\": " + why
            + " Nothing of this is kept.");

    var after = new HashSet<ElementId>(assembly.GetMemberIds());
    var wrong = ids.Where(id => after.Contains(id) != adding).ToList();
    if (wrong.Count > 0)
        throw new InvalidOperationException("Revit answered that the assembly \"" + name + "\" was changed, and " + wrong.Count
            + " of the " + ids.Count + " element(s) read back as they were. Nothing of this is kept.");

    changedIds.AddRange(ids);
    changed = ids.Count;
    memberCount = after.Count;
    findings.Add(changed + " element(s) " + (adding ? "added to" : "taken out of") + " \"" + name + "\", which had " + before.Count
        + " member(s) and now has " + after.Count + ".");

    // Something Revit moved with them - insulation, a hosted part.
    var also = (adding ? after.Except(before) : before.Except(after)).Where(id => !ids.Contains(id)).ToList();
    if (also.Count > 0)
        findings.Add("Revit " + (adding ? "added " : "took out ") + also.Count + " more with them: "
            + string.Join(", ", also.Take(10).Select(id => doc.GetElement(id) == null ? id.ToString() : label(doc.GetElement(id))).ToArray())
            + ".");
    if (sharing > 0)
        findings.Add(sharing + " other assembly(ies) called \"" + name + "\" were NOT changed. This one no longer matches them, so "
            + "Revit may give it another name - look at it in the Project Browser.");
    if (leftOut.Count > 0)
        findings.Add("Left as they were, " + leftOut.Count + ": " + string.Join("; ", leftOut.Take(10).ToArray()) + ".");
}
if (refused != null) findings.Add(refused);
