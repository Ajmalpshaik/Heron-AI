// NOT STANDALONE. Assumes `doc` and `familyNames` are in scope; leaves `elements`,
// `picked`, `scanned`, `refused` and `findings` behind.
//
// READ ONLY - opens no transaction. Issue #2211.
//
// THE FAMILY ITSELF, by its name: one loaded family, or several with semicolons
// between, in a project or in the family that is open. Nothing here deletes, and
// nothing is decided about whether it is used.
//
// ALL OR NOTHING. One name that is not there, or that two families answer to, and
// nothing is handed on - a delete after this can then never reach part of a list.
//
// PLACED IS COUNTED BY TYPE, over everything that is not a type itself, so a tag or
// a title block counts as a placed component does. What Revit does not hold that
// way - a profile a type uses, a family nested in another - is not in the count and
// the answer says so; DELETE_ELEMENTS' own dry run is what says what would go. In a
// family, a type a Family Type parameter holds is said beside the count, named.

var elements = new List<Element>();
var picked = "";
var scanned = 0;
string refused = null;
var findings = new List<string>();

// ---- RUN WITHOUT REVIT: begin (tests/test_family_tools_widened.py compiles the
// text between these markers, as it is, with no Revit type in it.)
// WHICH OF THE LOADED FAMILIES WERE MEANT. Each row is a family's name, its number
// and its long id. A name matches whole - capitals as typed first, then without
// regard to them, and ".rfa" on the end does not count - or by either id. Answers
// the rows, in the order named, and why not when any one cannot be settled.
Func<string, List<string[]>, Tuple<List<int>, string>> whichFamilies = (asked, rows) =>
{
    var names = (asked ?? "").Split(';').Select(n => n.Trim()).Where(n => n.Length > 0)
        .Select(n => n.EndsWith(".rfa", StringComparison.OrdinalIgnoreCase) ? n.Substring(0, n.Length - 4).Trim() : n)
        .Where(n => n.Length > 0).ToList();
    if (names.Count == 0) return Tuple.Create(new List<int>(), "No family was named. Give its name as the Project Browser "
        + "shows it, with semicolons between several.");
    Func<Func<string[], bool>, List<int>> all = fits => Enumerable.Range(0, rows.Count).Where(i => fits(rows[i])).ToList();
    Func<List<int>, string> listed = these => string.Join(", ", these.Take(12).Select(i => "\"" + rows[i][0] + "\" (id "
        + rows[i][1] + ")")) + (these.Count > 12 ? " and " + (these.Count - 12) + " more" : "");
    var found = new List<int>();
    var problems = new List<string>();
    foreach (var name in names)
    {
        var hits = all(r => r[0] == name);
        if (hits.Count == 0) hits = all(r => string.Equals(r[0], name, StringComparison.OrdinalIgnoreCase));
        if (hits.Count == 0) hits = all(r => r[1] == name || r[2] == name);
        if (hits.Count == 1) { if (!found.Contains(hits[0])) found.Add(hits[0]); continue; }
        if (hits.Count > 1)
        {
            problems.Add(hits.Count + " families answer to \"" + name + "\": " + listed(hits) + " - give the id of the one meant.");
            continue;
        }
        var near = all(r => r[0].IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0);
        problems.Add("No loaded family is named \"" + name + "\"" + (near.Count == 0 ? "." : " - these have it in their name: "
            + listed(near) + "."));
    }
    return problems.Count > 0 ? Tuple.Create(new List<int>(), string.Join(" ", problems)) : Tuple.Create(found, "");
};
// WHAT USES A FAMILY: how many are placed, and each { Family Type parameter, family
// type } that chooses one of its types. `read` false: the parameters could not be read,
// so nothing placed is not nothing used.
Func<int, List<string[]>, bool, string> usesSaid = (placed, choices, read) =>
{
    var said = placed == 0 ? "nothing placed" : placed + " placed";
    if (choices.Count > 0)
        said += (placed == 0 ? ", BUT CHOSEN by " : ", and chosen by ") + string.Join(" and ", choices.GroupBy(c => c[0])
            .Select(g => "the Family Type parameter \"" + g.Key + "\" in type " + string.Join(", ", g.Take(5).Select(c => "\"" + c[1] + "\""))
                + (g.Count() > 5 ? " and " + (g.Count() - 5) + " more" : "")));
    return said + (read ? "" : "; whether a Family Type parameter chooses it was NOT READ");
};
// ---- RUN WITHOUT REVIT: end

// Everything below is in one block, so its working lists do not reach the reply.
{
    // The family being edited is itself in Revit's list and is not one loaded in it.
    var own = doc.IsFamilyDocument ? doc.OwnerFamily : null;
    var families = new FilteredElementCollector(doc).OfClass(typeof(Family)).Cast<Family>()
        .Where(f => !string.IsNullOrEmpty(f.Name) && (own == null || f.Id != own.Id))
        .OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase).ToList();
    scanned = families.Count;

    var which = whichFamilies(familyNames, families.Select(f => new[] { f.Name, f.Id.ToString(), f.UniqueId }).ToList());
    if (which.Item2.Length > 0)
    {
        refused = "Nothing was picked. " + which.Item2;
        // A SYSTEM FAMILY HAS NOTHING TO PICK: it is a name on its types.
        var asked = (familyNames ?? "").Split(';').Select(n => n.Trim()).Where(n => n.Length > 0).ToList();
        var system = new FilteredElementCollector(doc).WhereElementIsElementType().OfType<ElementType>()
            .Where(t => !(t is FamilySymbol)).Select(t => t.FamilyName ?? "")
            .Where(n => asked.Any(a => string.Equals(a, n, StringComparison.OrdinalIgnoreCase))).Distinct().ToList();
        if (system.Count > 0)
            refused += " " + string.Join(", ", system.Select(n => "\"" + n + "\"")) + " is a system family: Revit loads and "
                + "deletes none, only its types - SELECT_TYPES lists those.";
        refused += " " + scanned + " families are loaded here; what is in a linked model is not.";
        findings.Add(refused);
    }
    else
    {
        var placed = new Dictionary<ElementId, int>();
        foreach (var element in new FilteredElementCollector(doc).WhereElementIsNotElementType())
        {
            var typeId = element.GetTypeId();
            if (typeId == null || typeId == ElementId.InvalidElementId) continue;
            placed[typeId] = placed.ContainsKey(typeId) ? placed[typeId] + 1 : 1;
        }

        // CHOSEN AND NOT PLACED: in a family, a Family Type parameter may hold a type of
        // the nested family in a family type that is not the one shown. Read type by type.
        var chosen = new List<Tuple<ElementId, string, string>>();
        var choicesRead = true;
        if (doc.IsFamilyDocument)
        {
            try
            {
                foreach (FamilyParameter p in doc.FamilyManager.Parameters)
                    if (p.StorageType == StorageType.ElementId)
                        foreach (FamilyType t in doc.FamilyManager.Types)
                        {
                            var id = t.HasValue(p) ? t.AsElementId(p) : null;
                            if (id != null && id != ElementId.InvalidElementId) chosen.Add(Tuple.Create(id, p.Definition.Name, t.Name));
                        }
            }
            catch (Exception) { choicesRead = false; }
        }

        var lines = new List<string>();
        foreach (var at in which.Item1)
        {
            var family = families[at];
            var types = family.GetFamilySymbolIds().Select(id => doc.GetElement(id)).Where(t => t != null)
                .OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase).ToList();
            var uses = types.Sum(t => placed.ContainsKey(t.Id) ? placed[t.Id] : 0);
            var holder = "";
            if (doc.IsWorkshared)
            {
                try
                {
                    string owner;
                    if (WorksharingUtils.GetCheckoutStatus(doc, family.Id, out owner) == CheckoutStatus.OwnedByOtherUser)
                        holder = ", held by " + (string.IsNullOrEmpty(owner) ? "another user" : owner) + " in this shared model";
                }
                catch (Exception) { holder = ", who holds it in this shared model could not be read"; }
            }
            elements.Add(family);
            lines.Add("\"" + family.Name + "\" (id " + family.Id + "), "
                + (family.FamilyCategory == null ? "no category" : family.FamilyCategory.Name)
                + (family.IsInPlace ? ", modelled in place" : "") + ": " + types.Count + " type(s)"
                + (types.Count == 0 ? "" : " - " + string.Join(", ", types.Take(10).Select(t => t.Name))
                    + (types.Count > 10 ? " and " + (types.Count - 10) + " more" : ""))
                + "; " + usesSaid(uses, chosen.Where(c => types.Any(t => t.Id == c.Item1)).Select(c => new[] { c.Item2, c.Item3 }).ToList(),
                    choicesRead) + holder);
        }
        picked = string.Join("  ||  ", lines);
        findings.AddRange(lines);
        findings.Add("Picked " + elements.Count + " of the " + scanned + " families loaded here, and handed on as `elements`. "
            + "Nothing was changed. Deleting a family takes its types and everything placed from them; a profile a type "
            + "uses, a family nested in another, or " + (doc.IsFamilyDocument ? "a type only the formula of a Family Type parameter would "
                + "choose" : "a type that a Family Type parameter of a loaded family chooses")
            + ", is not in the placed count - DELETE_ELEMENTS' dry run says what would go.");
    }
}
