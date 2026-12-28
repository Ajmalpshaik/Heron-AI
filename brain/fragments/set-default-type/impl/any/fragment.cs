// NOT STANDALONE. Assumes `doc`, `elements`, `typeName`, `category` and
// `defaultFor` are in scope; leaves `changed`, `oldDefault`, `newDefault`,
// `defaultKind`, `choices`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// WHAT A DEFAULT TYPE IS. Revit keeps, in the project, the type each tool
// starts with. It keeps them in two places: a list of its own kinds - DuctType,
// WallType, FloorType, LinearDimensionType - for system families, and one per
// CATEGORY for loaded ones - Doors, Duct Tags. Which one a type belongs to is
// asked of Revit (Is...Valid) and never worked out from its name.
//
// IT CHANGES NOTHING ALREADY DRAWN. An element keeps its type; only the next
// one placed starts with another.
//
// THE KINDS ARE READ FROM THE RUNNING REVIT and none is named here: the list
// grew between 2020 and 2027, and a name one release lacks would stop the card
// compiling there.

var findings = new List<string>();
var changed = false;
var oldDefault = "";
var newDefault = "";
var defaultKind = "";
var choices = "";
string refused = null;

Func<string, string> given = text =>
{
    var said = (text ?? "").Trim();
    return string.Equals(said, "none", StringComparison.OrdinalIgnoreCase) ? "" : said;
};
var askedType = given(typeName);
var askedCategory = given(category);
var askedKind = given(defaultFor);

// ---- RUN ALONE: begin
Func<string, string> plain = text => new string((text ?? "").Where(char.IsLetterOrDigit)
    .Select(char.ToLowerInvariant).ToArray());
// "duct type", "Ducts" and "duct" are one word here; "Duct Fittings" is not.
Func<string, string> word = text =>
{
    var said = plain(text);
    if (said.EndsWith("types")) said = said.Substring(0, said.Length - 5);
    else if (said.EndsWith("type")) said = said.Substring(0, said.Length - 4);
    return said.EndsWith("s") ? said.Substring(0, said.Length - 1) : said;
};
// ---- RUN ALONE: end

Func<ElementType, string> full = type =>
    (string.IsNullOrEmpty(type.FamilyName) ? "" : type.FamilyName + ": ") + type.Name;
Func<ElementId, string> named = id =>
{
    if (id == null || id == ElementId.InvalidElementId) return "none";
    var held = doc.GetElement(id) as ElementType;
    return held == null ? "a type that is not there (id " + id + ")" : full(held) + " (id " + id + ")";
};
// The words that may stand for a type's kind: its category and its family
// ("Duct", "Round Duct"). A view type has no category, only the second.
Func<ElementType, bool> inCategory = type => askedCategory.Length == 0
    || (type.Category != null && word(type.Category.Name) == word(askedCategory))
    || word(type.FamilyName) == word(askedCategory);

// ---------------------------------------------------------------- which type
ElementType wanted = null;
var pool = new FilteredElementCollector(doc).WhereElementIsElementType().OfType<ElementType>().ToList();

if (askedType.Length > 0)
{
    var byId = pool.Where(t => t.Id.ToString() == askedType).ToList();
    var hits = byId.Count == 1 ? byId : pool.Where(t => inCategory(t)
        && (string.Equals(t.Name, askedType, StringComparison.OrdinalIgnoreCase)
            || string.Equals(full(t), askedType, StringComparison.OrdinalIgnoreCase)
            || string.Equals((t.FamilyName ?? "") + ":" + t.Name, askedType, StringComparison.OrdinalIgnoreCase))).ToList();
    // Two that differ only in capitals: the one spelt as asked.
    if (hits.Count > 1)
    {
        var exact = hits.Where(t => t.Name == askedType || full(t) == askedType).ToList();
        if (exact.Count == 1) hits = exact;
    }
    if (byId.Count == 1 && !inCategory(byId[0]))
        refused = "The type with the id " + askedType + " is '" + full(byId[0]) + "'"
            + (byId[0].Category == null ? "" : " in " + byId[0].Category.Name) + ", not in '" + askedCategory
            + "'. Nothing was changed. Give a type of that category, or leave the category out.";
    else if (hits.Count == 1) wanted = hits[0];
    else if (hits.Count > 1)
    {
        refused = hits.Count + " types are called '" + askedType + "'. Say which - by Family: Type, by its category, or by id.";
        choices = string.Join("  ||  ", hits.OrderBy(t => full(t)).Take(60)
            .Select(t => (t.Category == null ? "" : t.Category.Name + " - ") + full(t) + " (id " + t.Id + ")").ToArray());
    }
    else
    {
        refused = "There is no type called '" + askedType + "'"
            + (askedCategory.Length == 0 ? "" : " in '" + askedCategory + "'") + " in this model. Nothing was changed.";
        var near = pool.Where(t => askedCategory.Length > 0 ? inCategory(t)
            : full(t).IndexOf(askedType, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
        choices = string.Join("  ||  ", near.OrderBy(t => full(t)).Take(60).Select(t => full(t)).ToArray());
    }
}
else
{
    var picked = (elements ?? new List<Element>()).Where(e => e != null)
        .Select(e => (e as ElementType) ?? (doc.GetElement(e.GetTypeId()) as ElementType)).ToList();
    var kinds = picked.Where(t => t != null).GroupBy(t => t.Id.ToString()).Select(g => g.First()).Where(inCategory).ToList();
    if (kinds.Count == 1 && picked.All(t => t != null)) wanted = kinds[0];
    else if (askedCategory.Length > 0)
    {
        refused = "Which type should '" + askedCategory + "' start with? Name it, or select one element of that type.";
        choices = string.Join("  ||  ", pool.Where(inCategory).OrderBy(t => full(t)).Take(60).Select(t => full(t)).ToArray());
    }
    else if (picked.Count == 0)
        refused = "No type was named and nothing is selected. Name the type, or select one element of it.";
    else
        refused = picked.Any(t => t == null)
            ? "Something selected has no type of its own, so which type is meant is not clear. Select one element, or name the type."
            : "The elements selected are of " + kinds.Count + " types and a default is one. Select one of them, or name the type: "
                + string.Join(", ", kinds.Take(10).Select(t => full(t)).ToArray()) + ".";
}

// --------------------------------------------------------- where it belongs
// (what it is called, read it, write it)
var places = new List<Tuple<string, Func<ElementId>, Action>>();
if (refused == null)
{
    var id = wanted.Id;
    if (wanted.Category != null)
    {
        var categoryId = wanted.Category.Id;
        var fits = false;
        try { fits = wanted is FamilySymbol && doc.IsDefaultFamilyTypeIdValid(categoryId, id); }
        catch (Exception) { fits = false; }
        if (fits)
            places.Add(Tuple.Create(wanted.Category.Name, (Func<ElementId>)(() => doc.GetDefaultFamilyTypeId(categoryId)),
                (Action)(() => doc.SetDefaultFamilyTypeId(categoryId, id))));
    }
    if (places.Count == 0)
        foreach (var each in Enum.GetValues(typeof(ElementTypeGroup)).Cast<ElementTypeGroup>().Distinct())
        {
            var group = each;
            var fits = false;
            try
            {
                fits = doc.IsDefaultElementTypeIdValid(group, id);
                // A place that now holds another class of type is not this one's.
                var held = fits ? doc.GetElement(doc.GetDefaultElementTypeId(group)) : null;
                if (held != null && held.GetType() != wanted.GetType()) fits = false;
            }
            catch (Exception) { fits = false; }
            if (fits)
                places.Add(Tuple.Create(group.ToString(), (Func<ElementId>)(() => doc.GetDefaultElementTypeId(group)),
                    (Action)(() => doc.SetDefaultElementTypeId(group, id))));
        }

    if (places.Count > 1 && askedKind.Length > 0)
    {
        var said = places.Where(p => word(p.Item1) == word(askedKind)).ToList();
        if (said.Count == 1) places = said;
    }
    if (places.Count == 0)
        refused = "Revit keeps no default for '" + full(wanted) + "'"
            + (wanted.Category == null ? "" : " (" + wanted.Category.Name + ")") + ". Nothing was changed.";
    else if (places.Count > 1)
    {
        refused = "'" + full(wanted) + "' can be the default in " + places.Count + " places. Say which one: "
            + string.Join(", ", places.Select(p => p.Item1).ToArray()) + ".";
        choices = string.Join("  ||  ", places.Select(p => p.Item1 + " - now " + named(p.Item2())).ToArray());
    }
}

// --------------------------------------------------------------- set, read back
if (refused == null)
{
    var place = places[0];
    defaultKind = place.Item1;
    var before = place.Item2();
    oldDefault = named(before);
    if (before != null && before.Equals(wanted.Id))
    {
        // VERSION 2 (2026-12-28, row 5b-3161): `newDefault` is a result, and a result
        // that is filled reads as something made. There is no new default here.
        findings.Add(oldDefault + " is already the default for " + defaultKind + ". Nothing was changed.");
    }
    else
    {
        using (var attempt = new SubTransaction(doc))
        {
            attempt.Start();
            string whyNot = null;
            try
            {
                place.Item3();
                var after = place.Item2();
                if (after == null || !after.Equals(wanted.Id)) whyNot = "it reads back " + named(after);
            }
            catch (Exception ex) { whyNot = ex.Message; }
            if (whyNot == null)
            {
                attempt.Commit();
                changed = true;
            }
            else
            {
                attempt.RollBack();
                refused = "Revit did not take '" + full(wanted) + "' as the default for " + defaultKind + ": " + whyNot;
            }
        }
        if (changed) newDefault = named(place.Item2());
        if (changed)
        {
            // NEVER "IS NOW". This is written before the job is kept, and it is
            // not kept today: Revit counts no element for a default type, and
            // the add-in rolls back a change Revit counted nothing in (D-160,
            // row 5b-2413, seen in Revit 2024 on 2026-12-27).
            findings.Add("The default for " + defaultKind + " is " + oldDefault + ". It would become " + newDefault
                + ", and Revit took that while this ran.");
            findings.Add("HERON CANNOT KEEP IT YET: Revit counts no element for a default type, so Heron rolls the change back and "
                + "the default stays " + oldDefault + ", unless the outcome line says KEPT. To set it by hand, start the tool, pick the "
                + "type in the Type Selector and place one.");
            findings.Add("Nothing already drawn would change type.");
        }
    }
}
if (refused != null) findings.Add(refused);
// Let go of what holds the model's own objects.
places.Clear();
pool.Clear();
wanted = null;
