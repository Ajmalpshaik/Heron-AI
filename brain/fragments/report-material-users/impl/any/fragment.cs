// NOT STANDALONE. Assumes `doc` and `materialName` are in scope; leaves
// `usedBy`, `holderCount`, `unreadable` and `findings` behind.
//
// READ ONLY. Opens no transaction and needs none. Nothing is swapped, purged
// or deleted - swapping a material is REPLACE_MATERIAL's job, and that is a
// change (row 158, issue #954: "why will this material not purge" was
// declared on it, so a question was handed a write).
//
// WHY WILL A MATERIAL NOT PURGE? Because something still holds it. Revit has
// no "used by" list for a material, so every holder is asked, in three kinds:
//
//   ELEMENTS AND TYPES - placed elements and every type, placed or not, by
//   both material sets Revit gives: the make-up (geometry and compound
//   layers) and the paint on faces. FIND_PURGEABLE_ELEMENTS reads the same
//   two sets to decide a material is unused.
//
//   TYPE PARAMETERS - a type whose material parameter points at it, which an
//   unplaced type holds with no geometry to show it.
//
//   OBJECT STYLES - a category or subcategory whose Material column is it.
//
// WHAT IS NOT READ, AND SAID SO: a form inside a loaded family that is not
// placed. Its material came in with the family; the family's own editor, or
// purging the family first, is the way to it.
//
// IT WALKS EVERY ELEMENT AND EVERY TYPE, and that cost is the price of an
// answer nothing in Revit keeps. An element that will not report its
// materials is counted in `unreadable` (D-64), never read as not holding it.
//
// A MISSED NAME IS ANSWERED WITH THE NEAREST REAL NAMES - material names are
// long and near-duplicated, so a miss is usually a spelling.

var lines = new List<string>();
var holderCount = 0;
var unreadable = 0;
var findings = new List<string>();

var wanted = (materialName ?? "").Trim();
Material material = null;
var near = new List<string>();
foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(Material)))
{
    var candidate = element as Material;
    if (candidate == null || string.IsNullOrEmpty(candidate.Name)) continue;
    if (string.Equals(candidate.Name.Trim(), wanted, StringComparison.OrdinalIgnoreCase))
    {
        material = candidate;
        break;
    }
    if (wanted.Length > 0 && candidate.Name.IndexOf(wanted, StringComparison.OrdinalIgnoreCase) >= 0
        && near.Count < 10)
        near.Add(candidate.Name);
}

if (wanted.Length == 0)
{
    findings.Add("No material was named. Name the one that will not purge, exactly as the Material Browser shows it.");
}
else if (material == null)
{
    findings.Add("No material called '" + wanted + "' is in this " + (doc.IsFamilyDocument ? "family" : "project")
        + (near.Count > 0 ? ". Names holding those words: " + string.Join(", ", near.ToArray())
                          : ", and no material name holds those words."));
}
else
{
    var id = material.Id;
    // Holders grouped by a label, each with up to 10 names and a count.
    var groups = new Dictionary<string, List<string>>();
    var counts = new Dictionary<string, int>();
    var order = new List<string>();
    Action<string, string> hold = (group, name) =>
    {
        if (!counts.ContainsKey(group)) { counts[group] = 0; groups[group] = new List<string>(); order.Add(group); }
        counts[group]++;
        if (groups[group].Count < 10 && !groups[group].Contains(name)) groups[group].Add(name);
        holderCount++;
    };

    // ELEMENTS AND TYPES - both material sets.
    var everything = new List<Element>();
    everything.AddRange(new FilteredElementCollector(doc).WhereElementIsNotElementType().ToElements());
    everything.AddRange(new FilteredElementCollector(doc).WhereElementIsElementType().ToElements());
    foreach (var element in everything)
    {
        if (element == null || element is Material) continue;
        var isType = element is ElementType;
        var made = false;
        var painted = false;
        var answeredOne = false;
        try
        {
            var ids = element.GetMaterialIds(false);
            answeredOne = true;
            if (ids != null && ids.Contains(id)) made = true;
        }
        catch (Exception) { }
        try
        {
            var ids = element.GetMaterialIds(true);
            answeredOne = true;
            if (ids != null && ids.Contains(id)) painted = true;
        }
        catch (Exception) { }

        // TYPE PARAMETERS - an unplaced type holds its material here.
        var byParameter = false;
        if (isType && !made)
        {
            try
            {
                foreach (Parameter parameter in element.Parameters)
                {
                    if (parameter == null || parameter.StorageType != StorageType.ElementId) continue;
                    var value = parameter.AsElementId();
                    if (value != null && value == id) { byParameter = true; break; }
                }
            }
            catch (Exception) { }
        }

        if (!answeredOne && !byParameter) { unreadable++; continue; }
        if (!made && !painted && !byParameter) continue;

        string categoryName = "(no category)";
        try { if (element.Category != null) categoryName = element.Category.Name; } catch (Exception) { }
        string name = element.Name ?? "(no name)";
        var type = element as ElementType;
        if (type != null)
        {
            try { if (!string.IsNullOrEmpty(type.FamilyName)) name = type.FamilyName + ": " + name; } catch (Exception) { }
        }
        var how = made ? "made of it" : painted ? "painted with it" : "a material parameter names it";
        hold((isType ? "Types" : "Placed elements") + ", " + categoryName + ", " + how, name);
    }

    // OBJECT STYLES - a category or subcategory whose Material column is it.
    try
    {
        foreach (Category category in doc.Settings.Categories)
        {
            if (category == null) continue;
            try
            {
                if (category.Material != null && category.Material.Id == id)
                    hold("Object Styles", category.Name);
            }
            catch (Exception) { }
            try
            {
                if (category.SubCategories == null) continue;
                foreach (Category sub in category.SubCategories)
                {
                    if (sub != null && sub.Material != null && sub.Material.Id == id)
                        hold("Object Styles", category.Name + " > " + sub.Name);
                }
            }
            catch (Exception) { }
        }
    }
    catch (Exception) { unreadable++; }

    foreach (var group in order)
    {
        var shown = groups[group];
        lines.Add(group + ": " + counts[group] + " - " + string.Join(", ", shown.ToArray())
            + (counts[group] > shown.Count ? ", ..." : ""));
    }

    if (holderCount == 0)
        findings.Add("Nothing read here holds '" + material.Name + "' - no element, type, type parameter or object "
            + "style. If Purge Unused still keeps it, a loaded family that is not placed may use it on a form inside "
            + "it: purge that family first, or open it.");
    else
        findings.Add(holderCount + " holder(s) keep '" + material.Name + "' from purging. Each one has to let go of it "
            + "- or be purged itself - before Purge Unused offers the material.");
    if (unreadable > 0)
        findings.Add(unreadable + " element(s) would not report their materials, so they were passed over - not "
            + "counted as free of it.");
}
var usedBy = string.Join("\n", lines.ToArray());
