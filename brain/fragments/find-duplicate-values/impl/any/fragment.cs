// NOT STANDALONE. Assumes `doc`, `elements` and `parameterName` are in scope;
// leaves `findings`, `duplicated`, `blank`, `noSuchParameter` and `ambiguous`
// behind.
//
// READ ONLY. Opens no transaction and needs none.
//
// THREE ANSWERS, NOT ONE, AND KEEPING THEM APART IS THE POINT:
//
//   duplicated       two or more elements carrying the same value
//   blank            the parameter is there and empty
//   noSuchParameter  the element does not carry that parameter at all
//
// Folding the last two together lets "none of these HAS a Mark parameter" read
// as "no duplicate marks found", which is a clean bill of health for a question
// that was never actually asked.
//
// A BLANK IS NEVER A DUPLICATE. On a real model most elements carry no Mark, so
// grouping the empties would report the whole model as one enormous clash and
// bury the four rows that matter.
//
// VALUES ARE COMPARED AS REVIT RENDERS THEM (AsValueString), because that is
// what a schedule prints and what somebody reads off the drawing. Comparing the
// raw internal double would split two identical-looking sizes over a rounding
// difference nobody can see.
//
// A NAME TWO PARAMETERS SHARE IS NOT READ (version 2; D-54 s3, FRAGMENT-ISSUES
// 5b-203). Element.LookupParameter hands back "the first one encountered" when
// two parameters on one element share the name, and Autodesk's reference says
// that match "is determined at random" - a shared or project parameter bound
// beside a built-in one of the same name does it. A duplicate found, or missed,
// on a value read that way is a coin toss that reads like a fact. So the name
// is counted on each element first, and an element carrying it twice goes to
// `ambiguous`: never read, never compared, never called unique.
//
// VERSION 3 (2026-12-28, row 5b-3030): ONE NAME IN PROPERTIES IS ONE PARAMETER. The
// Sheet Number of every sheet was NOT READ, because Revit gives a second one that
// Properties does not show. The block below says which are really two; those are
// not compared, as before, and the finding says how one alone is named.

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

// ---- TWO OF REVIT'S OWN THAT READ THE SAME ARE ONE READING (D-164, row 5b-3130) ----
// Word for word the same in every card that READS by a name and takes it; never in
// one that writes to it. tests/test_one_name_one_parameter.py holds the copies.
//
// Every element shows two called Category, both Revit's own, both holding the same
// word. Whichever is taken, the answer is the same, so it is one value. One of the
// project's or the family's among them, or two that differ, stay refused: null here.
Func<Element, string, Parameter> builtInTwinsAgree = (twinHolder, twinName) =>
{
    try
    {
        var twinsHeld = parametersNamed(twinHolder, twinName);
        if (twinsHeld.Count < 2) return null;
        foreach (var twinOne in twinsHeld)
        {
            var twinAs = twinOne.Definition as InternalDefinition;
            if (twinAs == null || twinAs.BuiltInParameter == BuiltInParameter.INVALID) return null;
        }
        // As Revit shows it, and a number as Revit stores it too: two that only round alike differ.
        var twinReadings = twinsHeld.Select(twinOne => (twinOne.AsValueString() ?? twinOne.AsString() ?? "")
            + (twinOne.StorageType == StorageType.Double
                ? " = " + twinOne.AsDouble().ToString("R", System.Globalization.CultureInfo.InvariantCulture) : ""))
            .Distinct(StringComparer.Ordinal).ToList();
        return twinReadings.Count == 1 ? twinsHeld[0] : null;
    }
    catch (Exception) { return null; }
};
// ---- the end of the twins block ----

var findings = new List<string>();
var duplicated = new List<ElementId>();
var blank = new List<ElementId>();
var noSuchParameter = new List<ElementId>();
var ambiguous = new List<ElementId>();
var waysToName = new List<string>();

var seen = new Dictionary<string, List<ElementId>>();

foreach (var element in elements)
{
    if (element == null) continue;

    // VERSION 4 (D-164, row 5b-3130): two of Revit's own that read the same are one value.
    var carried = parametersNamed(element, parameterName);
    var carriedCount = carried.Count;
    var agreed = carriedCount > 1 ? builtInTwinsAgree(element, parameterName) : null;
    if (carriedCount > 1 && agreed == null)
    {
        ambiguous.Add(element.Id);
        foreach (var twin in carried)
            if (waysToName.Count < 6 && !waysToName.Contains(toldApart(twin)[1])) waysToName.Add(toldApart(twin)[1]);
        continue;
    }

    var parameter = agreed ?? carried.FirstOrDefault();
    if (parameter == null) { noSuchParameter.Add(element.Id); continue; }

    string value = null;
    try
    {
        if (parameter.StorageType == StorageType.String) value = parameter.AsString();
        else if (parameter.StorageType == StorageType.ElementId)
        {
            var referenced = doc.GetElement(parameter.AsElementId());
            // A category is no element: Revit's own word for it (version 4). None is blank.
            if (referenced != null) value = referenced.Name;
            else if (parameter.AsElementId() != ElementId.InvalidElementId) value = parameter.AsValueString();
        }
        else value = parameter.AsValueString();
    }
    catch { value = null; }

    if (string.IsNullOrEmpty(value) || value.Trim().Length == 0)
    {
        blank.Add(element.Id);
        continue;
    }

    var key = value.Trim();
    if (!seen.ContainsKey(key)) seen[key] = new List<ElementId>();
    seen[key].Add(element.Id);
}

foreach (var pair in seen)
{
    if (pair.Value.Count < 2) continue;
    foreach (var id in pair.Value) duplicated.Add(id);
    findings.Add(string.Format("'{0}' is on {1} elements - {2}",
        pair.Key, pair.Value.Count, string.Join(", ", pair.Value.Select(id => id.ToString()))));
}

// The two figures that are answers in their own right, not footnotes.
if (blank.Count > 0)
    findings.Add(string.Format("{0} element(s) have '{1}' EMPTY - not counted as duplicates, and worth "
        + "its own look", blank.Count, parameterName));

if (noSuchParameter.Count > 0)
    findings.Add(string.Format("{0} element(s) do not carry a parameter called '{1}' at all - nothing "
        + "was checked on those", noSuchParameter.Count, parameterName));

if (ambiguous.Count > 0)
    findings.Add(string.Format("{0} element(s) carry TWO OR MORE parameters called '{1}' - NOT READ and not "
        + "compared, because which one is meant is yours to say: {2}. Name the one meant {3}",
        ambiguous.Count, parameterName, string.Join(", ", ambiguous.Select(id => id.ToString())),
        string.Join(" or ", waysToName)));

if (findings.Count == 0)
    findings.Add(string.Format("Every '{0}' in the {1} element(s) checked is unique",
        parameterName, elements.Count));
