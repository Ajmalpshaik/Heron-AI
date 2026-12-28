// NOT STANDALONE. Assumes `doc`, `categories`, `familyNameContains` and
// `typeNameContains` are in scope; leaves `elements`, `matchedNames`,
// `scanned`, `found` and `findings` behind.
//
// READ ONLY. Opens no transaction and needs none.
//
// THIS RETURNS TYPES, NOT INSTANCES, AND THAT IS THE WHOLE POINT. Every other
// route to a type here starts from a placed element and asks what type it is,
// which cannot see a type that has been loaded and never used - the one
// somebody wants to rename before it spreads, or check against a standard.
//
// AT LEAST ONE CATEGORY IS REQUIRED, AND THIS COMMENT USED TO SAY THE
// OPPOSITE. It read "NULL OR EMPTY MEANS EVERY CATEGORY... allowed rather than
// refused" until 2026-09-19, and a caller believed it: calling with
// `categories=` returns `bad_request_value: No categories were named. Separate
// them with commas.` That refusal is not this fragment's - it comes from the
// BINDER (`RevitFragment.cs`), which rejects an empty `IList<Category>` before
// a line of this file runs. The binder is right to: guessing a category is how
// a job runs against the wrong thing. THE COMMENT WAS THE FALSE HALF.
// FRAGMENT-ISSUES row 112.
//
// The loop below still tolerates an empty list, and that is deliberate rather
// than dead code - it is what the fragment would do if the binder ever allowed
// one - but nothing can reach it from a caller today, so do not document it as
// a behaviour anybody can use.
//
// FAMILY NAME IS TWO DIFFERENT QUESTIONS:
//
//   FamilySymbol       a loadable family - the family is an OBJECT
//   every other type   a system family - duct, pipe, wall - which carries
//                      only a NAME and has no family object at all
//
// Asking a system family type for a Family gets nothing, and a filter that
// only matched the loadable case would report zero for a duct type whose
// family is sitting in the browser. Both are matched.

var elements = new List<Element>();
var matchedNames = new List<string>();

// Resolved categories in, ids out. Never a name in a string, and never an id
// read as a number - ElementId is compared to ElementId throughout.
var wantedCategoryIds = new HashSet<ElementId>();
if (categories != null)
{
    foreach (var category in categories)
    {
        if (category == null) continue;
        wantedCategoryIds.Add(category.Id);
    }
}

var familyNeedle = string.IsNullOrEmpty(familyNameContains) ? null : familyNameContains;
var typeNeedle = string.IsNullOrEmpty(typeNameContains) ? null : typeNameContains;

var scanned = 0;

// VERSION 2 (2026-12-28, row 5b-3146): THE TYPES REVIT GIVES NO CATEGORY. Asked for
// Text Notes, version 1 answered 0 with no word on why, in a project full of text
// types: a TextNoteType's own Category is empty. So is a dimension style's and a
// filled region type's. Each is taken by its class, for the category its placed
// elements show in Properties, and `findings` says it was.
var findings = new List<string>();
var byKind = new List<string>();
Func<ElementType, Tuple<BuiltInCategory, string>> kindOf = type =>
{
    if (type is TextNoteType) return Tuple.Create(BuiltInCategory.OST_TextNotes, "text");
    if (type is FilledRegionType) return Tuple.Create(BuiltInCategory.OST_DetailComponents, "filled region");
    var spot = type as SpotDimensionType;
    if (spot != null)
    {
        if (spot.StyleType == DimensionStyleType.SpotElevation) return Tuple.Create(BuiltInCategory.OST_SpotElevations, "spot elevation");
        if (spot.StyleType == DimensionStyleType.SpotCoordinate) return Tuple.Create(BuiltInCategory.OST_SpotCoordinates, "spot coordinate");
        if (spot.StyleType == DimensionStyleType.SpotSlope) return Tuple.Create(BuiltInCategory.OST_SpotSlopes, "spot slope");
        return null;
    }
    if (type is DimensionType) return Tuple.Create(BuiltInCategory.OST_Dimensions, "dimension");
    return null;
};

foreach (var candidate in new FilteredElementCollector(doc).WhereElementIsElementType())
{
    var elementType = candidate as ElementType;
    if (elementType == null) continue;

    scanned++;
    string kindHere = null;

    if (wantedCategoryIds.Count > 0)
    {
        var category = elementType.Category;
        // A type with no category cannot match a category that was asked for.
        // It is skipped rather than treated as a wildcard, which is how an
        // internal type ends up in a rename batch. The one exception is a kind
        // Revit gives no category although what is placed from it has one: text,
        // dimension and filled region types. Those are known by what they are.
        if (category == null)
        {
            var kind = kindOf(elementType);
            if (kind == null || !wantedCategoryIds.Contains(new ElementId(kind.Item1))) continue;
            kindHere = kind.Item2;
        }
        else if (!wantedCategoryIds.Contains(category.Id)) continue;
    }

    var typeName = elementType.Name;
    if (typeNeedle != null)
    {
        if (string.IsNullOrEmpty(typeName)) continue;
        if (typeName.IndexOf(typeNeedle, StringComparison.OrdinalIgnoreCase) < 0) continue;
    }

    // The two ways a type carries a family, both answered. A FamilySymbol
    // whose Family cannot be read falls back to the name property rather than
    // dropping out - a type that exists is reported one way or another.
    string familyName = null;
    var familySymbol = elementType as FamilySymbol;
    if (familySymbol != null && familySymbol.Family != null)
    {
        familyName = familySymbol.Family.Name;
    }
    if (string.IsNullOrEmpty(familyName))
    {
        familyName = elementType.FamilyName;
    }

    if (familyNeedle != null)
    {
        if (string.IsNullOrEmpty(familyName)) continue;
        if (familyName.IndexOf(familyNeedle, StringComparison.OrdinalIgnoreCase) < 0) continue;
    }

    elements.Add(elementType);
    if (kindHere != null) byKind.Add(kindHere);
    matchedNames.Add(
        (string.IsNullOrEmpty(familyName) ? "(no family)" : familyName)
        + " : "
        + (string.IsNullOrEmpty(typeName) ? "(no name)" : typeName));
}

var found = elements.Count;

if (byKind.Count > 0)
    findings.Add("Revit gives " + string.Join(", ", byKind.Distinct().Select(k => k + " types").ToArray())
        + " no category of their own, so they were taken by what they are.");
if (found == 0)
    findings.Add("No type fits, out of " + scanned + " type(s) read in this model"
        + (familyNeedle == null && typeNeedle == null
            ? ": none of the category named. Some kinds have no type at all, rooms and detail lines among them."
            : ": " + (familyNeedle == null ? "" : "family name holding \"" + familyNeedle + "\"")
                + (familyNeedle != null && typeNeedle != null ? " and " : "")
                + (typeNeedle == null ? "" : "type name holding \"" + typeNeedle + "\"") + ", in the category named."));
