// NOT STANDALONE. Assumes `elements` and `doc` are in scope, and leaves
// `differing`, `identicalCount`, `comparedCount`, `tooFewToCompare`,
// `ambiguous` and `findings` behind.
//
// READ ONLY. Opens no transaction and needs none.
//
// THE SUPPRESSION IS THE FEATURE.
//
// A real element carries fifty to eighty parameters, and on two elements of the
// same type nearly all of them match. Returning all of them and leaving a
// person to find the three that differ is the work they came here to avoid.
// Only the differences come back - and `identicalCount` says how many matched,
// so "they are the same" is something this fragment SAYS rather than something
// an empty result might mean.
//
// COMPARED AS REVIT DISPLAYS THEM, NOT AS DOUBLES.
//
// Two ducts both drawn at 2500 mm can hold internal feet differing in the
// twelfth decimal place. As numbers they differ; as the text Revit shows, they
// match. Matching is the true answer - nothing in the model behaves differently
// because of that noise. The cost: a real difference finer than the project's
// display rounding cannot be seen here. That is a stated limit, not a hidden
// one.
//
// A PARAMETER PRESENT ON ONE SIDE ONLY IS A DIFFERENCE.
//
// Comparing a wall against a duct, most parameters exist on one side only.
// Skipping them for not being comparable throws away the most useful finding -
// "that one has no System Name at all" is usually what was being asked.
//
// TYPE PARAMETERS COUNT.
//
// If two elements differ only in their type, EVERY difference lives on the
// type. Comparing instance parameters alone reports them identical, which is a
// confident wrong answer to the exact question asked. Type parameters are
// gathered too and their names carry a marker so it stays clear where a
// difference has to be fixed.
//
// A NAME TWO PARAMETERS SHARE IS NOT READ (version 2; D-54 s3, FRAGMENT-ISSUES
// 5b-203). The names are gathered off each element's own parameter list, so a
// name that sits there twice - a shared or project parameter bound beside a
// built-in one, a curtain wall type's two "Interior Type" - is asked for once
// and LookupParameter hands back "the first one encountered", which Autodesk's
// reference says "is determined at random". Compared that way the row could
// read identical, or different, on a coin toss. So each name is counted on
// each element first, and a name carried twice on any of them is neither
// identical nor differing: the elements go to `ambiguous` and `findings` says
// which name, in the words every reader of row 5b-203 uses. AND IT FAILS
// CLOSED: where Revit will not say how many parameters carry the name, none
// is picked either - the row is said as not read, never looked up anyway.
//
// EXCEPT WHERE EVERY ONE OF THEM IS BUILT-IN AND THEY READ THE SAME (version
// 3, D-164, FRAGMENT-ISSUES 5b-1631). Revit gives every element two built-in
// parameters named "Category" - ELEM_CATEGORY_PARAM and ELEM_CATEGORY_PARAM_MT
// - so version 2 said "'Category' - NOT READ" on every element in every model
// (Revit 2024, 2026-11-13), while Category itself was never compared. Two
// parameters of one name that are BOTH Revit's own and give the SAME value are
// one reading, not a doubt: whichever Revit meets first, the answer is the
// same. That value is compared as any other. A shared or project parameter
// among them, or built-ins that read differently, stays NOT READ exactly as
// version 2 says it. The reading is its own step, `builtInTwinsAgree`, asked
// before the refusal and only of a name counted twice; the refusal itself
// fills in no value (tests/test_same_name_guard.py checks 5 and 7).
//
// VERSION 4 (2026-12-26, row 5b-2342, issue #2122) - WHAT WAS NOT COMPARED IS
// SAID. Only the first eight elements are compared, and version 3 left the rest
// to be worked out from a count; `findings` now names them. And a value Revit
// would not give read "(empty)", so two failed reads were "identical": such a
// parameter is NOT READ, neither identical nor differing.
//
// VERSION 5 (2026-12-28, row 5b-3030): ONE NAME IN PROPERTIES IS ONE PARAMETER. A
// duct's Middle Elevation was NOT READ, because Revit gives that one parameter
// back twice. The block below says which are really two; those are refused as
// before, and the twins of version 3 are asked of them alone.

// ---- ONE NAME IN PROPERTIES IS ONE PARAMETER (row 5b-3030) ----
// Word for word the same in every card that has it;
// tests/test_one_name_one_parameter.py holds the copies together.
//
// GetParameters(name) can give the SAME parameter back twice - a duct's Middle
// Elevation - or one more that Properties does not show - a column's Base Offset
// (probed on Revit 2024). So each is taken once, by its id, and where more than
// one is left, those Properties shows decide. One is the one the modeller named.
// More than one is never chosen from (D-54 s3): all are handed back, and the card
// says so. A name found as it is spelt goes first; then `Name {BUILT_IN_NAME}`
// and `Name {GUID}` each reach one alone, or `{...}` with no name before it.
Func<Element, string, List<Parameter>> parametersNamed = (nameOwner, nameAsked) =>
{
    var eachOnce = new List<Parameter>();
    if (nameOwner == null || string.IsNullOrEmpty(nameAsked)) return eachOnce;
    foreach (var carriedOne in nameOwner.GetParameters(nameAsked))
        if (carriedOne != null && !eachOnce.Any(had => had.Id.Equals(carriedOne.Id))) eachOnce.Add(carriedOne);
    if (eachOnce.Count > 1)
    {
        var shownIds = new HashSet<ElementId>();
        try { foreach (var shownOne in nameOwner.GetOrderedParameters()) shownIds.Add(shownOne.Id); }
        catch (Exception) { shownIds.Clear(); }
        var inProperties = eachOnce.Where(had => shownIds.Contains(had.Id)).ToList();
        if (inProperties.Count > 0) eachOnce = inProperties;
    }
    if (eachOnce.Count > 0) return eachOnce;

    var textAsked = nameAsked.Trim();
    var braceAt = textAsked.LastIndexOf('{');
    if (braceAt < 0 || !textAsked.EndsWith("}")) return eachOnce;
    var insideBraces = textAsked.Substring(braceAt + 1, textAsked.Length - braceAt - 2).Trim();
    var beforeBraces = textAsked.Substring(0, braceAt).Trim();
    Guid guidAsked;
    BuiltInParameter builtInAsked;
    if (Guid.TryParse(insideBraces, out guidAsked))
    {
        var sharedOne = nameOwner.get_Parameter(guidAsked);
        if (sharedOne != null && (beforeBraces.Length == 0 || sharedOne.Definition.Name == beforeBraces))
            eachOnce.Add(sharedOne);
    }
    else if (insideBraces.Length > 0 && char.IsLetter(insideBraces[0]) && insideBraces.IndexOf(',') < 0
        && Enum.TryParse(insideBraces, false, out builtInAsked)
        && Enum.IsDefined(typeof(BuiltInParameter), builtInAsked) && builtInAsked != BuiltInParameter.INVALID)
    {
        var lookedAmong = beforeBraces.Length > 0
            ? nameOwner.GetParameters(beforeBraces) : nameOwner.Parameters.Cast<Parameter>();
        foreach (var carriedOne in lookedAmong)
        {
            var carriedAs = carriedOne.Definition as InternalDefinition;
            if (carriedAs != null && carriedAs.BuiltInParameter == builtInAsked && eachOnce.Count == 0)
                eachOnce.Add(carriedOne);
        }
    }
    return eachOnce;
};

// Of one parameter among several of a name: whose it is, and how it is named so
// that it alone is reached.
Func<Parameter, string[]> toldApart = partedOne =>
{
    var partedName = partedOne.Definition.Name;
    var partedAs = partedOne.Definition as InternalDefinition;
    if (partedAs != null && partedAs.BuiltInParameter != BuiltInParameter.INVALID)
        return new[] { "Revit's " + partedAs.BuiltInParameter, "'" + partedName + " {" + partedAs.BuiltInParameter + "}'" };
    var projectsOwn = false;
    try { projectsOwn = partedOne.Element.Document.ParameterBindings.Contains(partedOne.Definition); }
    catch (Exception) { }
    var whose = projectsOwn ? "the project's own" : "the family's own";
    return new[] { whose, partedOne.IsShared ? "'" + partedName + " {" + partedOne.GUID + "}' (" + whose + ")"
        : "(" + whose + ", which has no other name)" };
};
// ---- the end of the shared block ----

var differing = new Dictionary<string, IList<string>>();
int identicalCount = 0;
var ambiguous = new List<ElementId>();
var findings = new List<string>();

// Eight columns is where a side-by-side stops being readable. The rest are not
// dropped silently - comparedCount says how many were actually looked at, and
// `findings` says which were not (version 4).
var comparing = elements.Take(8).ToList();
int comparedCount = comparing.Count;
bool tooFewToCompare = comparedCount < 2;
if (elements.Count > comparedCount)
    findings.Add(string.Format("ONLY THE FIRST {0} of {1} elements were compared. NOT compared: {2}{3}. "
        + "Nothing here is said about them - ask again with those",
        comparedCount, elements.Count,
        string.Join(", ", elements.Skip(comparedCount).Take(20).Where(e => e != null).Select(e => e.Id.ToString())),
        elements.Count - comparedCount > 20 ? " and " + (elements.Count - comparedCount - 20) + " more" : ""));

const string Absent = "(not on this element)";
const string Empty = "(empty)";
const string Unread = "(NOT READ)";
const string TypeMarker = " [type]";

Func<Parameter, string> readValue = p =>
{
    if (p == null) return Absent;
    if (!p.HasValue) return Empty;

    string text = null;
    try { text = p.AsValueString(); } catch { }

    if (string.IsNullOrEmpty(text))
    {
        try
        {
            if (p.StorageType == StorageType.String) text = p.AsString();
            else if (p.StorageType == StorageType.Integer) text = p.AsInteger().ToString();
            else if (p.StorageType == StorageType.Double) text = p.AsDouble().ToString("F4");
            else if (p.StorageType == StorageType.ElementId)
            {
                // Resolved to a NAME, never to the id's number. That keeps this
                // clear of the 2024 64-bit ElementId change, and a name is what
                // a person reads anyway - two elements pointing at the same
                // level should not read as different because their ids differ.
                var target = doc.GetElement(p.AsElementId());
                text = target == null ? Empty : target.Name;
            }
        }
        catch { return Unread; }
    }

    return string.IsNullOrEmpty(text) ? Empty : text;
};

// D-164: THE ONE READING OF A NAME EVERY CARRIER OF WHICH IS BUILT-IN AND ALL
// OF WHICH READ THE SAME - null otherwise, and on anything Revit refuses, so
// the name is refused as D-54 item 3 says. A shared or project parameter is an
// InternalDefinition too, with BuiltInParameter INVALID, so one among them
// keeps the refusal.
Func<Element, string, string> builtInTwinsAgree = (holder, name) =>
{
    try
    {
        var carrying = parametersNamed(holder, name);
        if (carrying.Count < 2) return null;
        foreach (var q in carrying)
        {
            var definition = q == null ? null : q.Definition as InternalDefinition;
            if (definition == null || definition.BuiltInParameter == BuiltInParameter.INVALID) return null;
        }
        var readings = carrying.Select(q => readValue(q)).Distinct(StringComparer.Ordinal).ToList();
        return readings.Count == 1 ? readings[0] : null;
    }
    catch { return null; }
};

if (!tooFewToCompare)
{
    // Every parameter name seen on ANY of them, so a parameter that only one
    // side has still gets a row. That row is the most useful one in the table.
    var names = new List<string>();
    var seen = new HashSet<string>();

    Action<Element, bool> collectNames = (element, fromType) =>
    {
        if (element == null) return;
        foreach (Parameter p in element.Parameters)
        {
            if (p == null || p.Definition == null) continue;
            string name = p.Definition.Name + (fromType ? TypeMarker : "");
            if (seen.Add(name)) names.Add(name);
        }
    };

    // VERSION 4: a type Revit will not give is not a type without parameters. One
    // refused, and no type parameter is compared - and that is said.
    var typeOf = new Dictionary<ElementId, Element>();
    var typeNotRead = new List<string>();
    foreach (var element in comparing)
    {
        try { typeOf[element.Id] = doc.GetElement(element.GetTypeId()); }
        catch { typeNotRead.Add(element.Id.ToString()); }
    }
    if (typeNotRead.Count > 0)
        findings.Add("TYPE PARAMETERS WERE NOT COMPARED: Revit would not give the type of "
            + string.Join(", ", typeNotRead) + ". Only what is on the elements themselves was");

    foreach (var element in comparing)
    {
        collectNames(element, false);
        if (typeNotRead.Count == 0) collectNames(typeOf[element.Id], true);
    }

    foreach (var name in names)
    {
        bool fromType = name.EndsWith(TypeMarker);
        string lookFor = fromType ? name.Substring(0, name.Length - TypeMarker.Length) : name;

        var row = new List<string>();
        // The elements this name sits on twice, and the ones Revit would not
        // count it on (5b-203).
        var twiceOn = new List<ElementId>();
        var uncountedOn = new List<ElementId>();
        var whoseTwins = new List<string>();
        foreach (var element in comparing)
        {
            Element source = fromType ? typeOf[element.Id] : element;

            Parameter found = null;
            if (source != null)
            {
                var sameName = -1;
                var carried = new List<Parameter>();
                try { carried = parametersNamed(source, lookFor); sameName = carried.Count; } catch { }

                // BUILT-IN TWINS THAT AGREE ARE ONE READING (D-164, version 3,
                // 5b-1631) - asked only of a name counted twice, before the
                // refusal below, which is unchanged. null for anything else.
                var agreed = sameName > 1 ? builtInTwinsAgree(source, lookFor) : null;
                if (agreed != null) { row.Add(agreed); continue; }

                if (sameName > 1)
                {
                    twiceOn.Add(element.Id);
                    foreach (var twin in carried) if (!whoseTwins.Contains(toldApart(twin)[0])) whoseTwins.Add(toldApart(twin)[0]);
                    continue;
                }
                if (sameName < 0) { uncountedOn.Add(element.Id); continue; }

                found = carried.FirstOrDefault();
            }
            row.Add(readValue(found));
        }

        if (twiceOn.Count > 0)
        {
            foreach (var id in twiceOn) if (!ambiguous.Contains(id)) ambiguous.Add(id);
            findings.Add(string.Format("{0} element(s) carry TWO OR MORE parameters called '{1}' ({3}) - NOT READ, "
                + "because neither is the one more than the other: {2}. '{1}' is counted neither as "
                + "identical nor as differing; compare it in Properties",
                twiceOn.Count, name, string.Join(", ", twiceOn.Select(id => id.ToString())),
                string.Join(" and ", whoseTwins)));
            continue;
        }

        if (uncountedOn.Count > 0)
        {
            findings.Add(string.Format("'{0}' was NOT READ on {1}: Revit would not say how many parameters "
                + "carry that name there, so none was picked. It is counted neither as identical nor as "
                + "differing", name, string.Join(", ", uncountedOn.Select(id => id.ToString()))));
            continue;
        }

        // Every element has its place in `row` here, so the two line up.
        var unreadOn = comparing.Where((e, i) => row[i] == Unread).Select(e => e.Id.ToString()).ToList();
        if (unreadOn.Count > 0)
        {
            findings.Add(string.Format("'{0}' was NOT READ on {1}: Revit would not give its value there. It is "
                + "counted neither as identical nor as differing", name, string.Join(", ", unreadOn)));
            continue;
        }

        bool allSame = true;
        for (int i = 1; i < row.Count; i++)
        {
            if (!string.Equals(row[i], row[0], StringComparison.Ordinal)) { allSame = false; break; }
        }

        if (allSame) identicalCount++;
        else differing[name] = row;
    }
}
