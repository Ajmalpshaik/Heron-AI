// NOT STANDALONE. Assumes `elements`, `parameterNames`, `maxRows` and
// `compact` are in scope, and leaves `tableJson`, `rowCount`, `truncated` and
// `findings` behind.
//
// VERSION 2 (2026-11-07, FRAGMENT-ISSUES 5b-1466): `compact` true writes
// format 2 - the columns once, then each row's id and its values in column
// order - for a table read in a chat. Format 1 is unchanged and stays the
// default, because the Companion's editable table is built from it.
//
// READS ONLY. No transaction is opened and nothing is set.
//
// ONE STRING, BECAUSE A LIST CROSSES AS THREE NAMES. The Companion page needs
// every row; a list output reaches the caller as its first three items
// (FRAGMENT-ISSUES 5b-195). So the table is built here as JSON, format 1, and
// crosses whole. The JSON is written by hand: net472 has no serialiser this
// code can rely on, and the shape is small and fixed.
//
// THE BACKSLASH AND THE QUOTE ARE BUILT FROM THEIR CHARACTER CODES, because the
// tools that write these files have eaten typed backslashes before (the
// owner's memory, "heredocs and Write eat backslashes").
//
// VERSION 3 (2026-12-28, row 5b-3030): ONE NAME IN PROPERTIES IS ONE PARAMETER. A
// duct's Middle Elevation is given back twice and was called two parameters, so
// it could not be edited. The block below says which are really two; such a cell
// now holds what each of them holds and whose it is, and `findings` says how to
// name one alone. On a type, too, the first match was shown as if it were the one.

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
var truncated = 0;
var rowCount = 0;
var tableJson = "";

var cap = maxRows > 0 ? maxRows : 2000;
var backslash = ((char)92).ToString();
var quote = ((char)34).ToString();

Func<string, string> esc = text =>
{
    if (text == null) return "null";
    var sb = new System.Text.StringBuilder(quote);
    foreach (var c in text)
    {
        if (c == (char)92) sb.Append(backslash + backslash);
        else if (c == (char)34) sb.Append(backslash + quote);
        else if (c < (char)32) sb.Append(backslash + "u" + ((int)c).ToString("x4"));
        else sb.Append(c);
    }
    return sb.Append(quote).ToString();
};

var names = new List<string>();
foreach (var part in (parameterNames ?? "").Split(','))
{
    var name = part.Trim();
    if (name.Length > 0 && !names.Contains(name)) names.Add(name);
}
if (names.Count == 0)
{
    findings.Add("No parameter was named, so there is no column to show. Name them " +
                 "separated by commas - for example: Mark, Comments, Flow.");
}

// The display string first, in the project's units, then the raw text - the
// same reading read-element-parameters makes, and the exact string the write
// half compares before it writes (Article 12c).
Func<Parameter, string> readValue = p =>
{
    string text = null;
    try { text = p.AsValueString(); } catch { }
    if (string.IsNullOrWhiteSpace(text))
    {
        try { text = p.AsString(); } catch { }
    }
    return text;
};

// ONE NAME, SEVERAL PARAMETERS - AND WHEN ONLY ONE OF THEM CAN BE WRITTEN, THAT
// ONE IS MEANT. A sheet carries its own Sheet Number and, being a view, a second
// read-only "Sheet Number" saying which sheet it sits on; version 1 refused
// both, so no sheet number could be edited (the owner, 2026-09-29, on the
// first table he opened). D-54 s3 forbids GUESSING between parameters that
// could each be written; when every one but one is read-only there is nothing
// to guess, because a write can only land on that one. Two or more writable
// still refuses, exactly as before (FRAGMENT-ISSUES 5b-203).
Func<List<Parameter>, Parameter> theOne = found =>
{
    if (found.Count == 1) return found[0];
    Parameter writable = null;
    foreach (var candidate in found)
    {
        if (candidate.IsReadOnly) continue;
        if (writable != null) return null;       // two could be written: refuse
        writable = candidate;
    }
    return writable;
};


// THE STORED VALUE, beside the display text. A length shown as "1000 mm" can
// hold two different raw values that round to the same text, and comparing
// only the text would miss a change made in Revit between the two (Codex
// review of #362). Numbers are compared by what Revit stores.
Func<Parameter, string> storedValue = p =>
{
    try
    {
        if (p.StorageType == StorageType.Double)
            return p.AsDouble().ToString("R", System.Globalization.CultureInfo.InvariantCulture);
        if (p.StorageType == StorageType.Integer)
            return p.AsInteger().ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (p.StorageType == StorageType.String) return p.AsString() ?? "";
    }
    catch { }
    return null;
};

// A MEMBER OF A MODEL GROUP whose parameter does not vary across groups: a
// change to it is copied into the same element in every placement of the
// group, so one row would silently edit elements the table never showed
// (Codex review of #362). Such a cell is not editable.
Func<Element, Parameter, bool> groupLocked = (element, p) =>
{
    if (element.GroupId == null || element.GroupId == ElementId.InvalidElementId) return false;
    try
    {
        var definition = p.Definition as InternalDefinition;
        return definition == null || !definition.VariesAcrossGroups;
    }
    catch { return true; }
};

// MARK AND TYPE MARK BY WHAT THEY ARE, not by their English names: the page
// never copies or fills them down, and a Revit in another language names them
// differently (Codex review of #362).
Func<Parameter, bool> isMark = p =>
{
    try
    {
        var definition = p.Definition as InternalDefinition;
        return definition != null
            && (definition.BuiltInParameter == BuiltInParameter.ALL_MODEL_MARK
                || definition.BuiltInParameter == BuiltInParameter.ALL_MODEL_TYPE_MARK);
    }
    catch { return false; }
};

// VERSION 3: what each parameter of a doubled name holds and whose it is; and,
// for `findings`, the names met twice, on how many elements, and how one alone is
// named.
Func<List<Parameter>, string> eachHolds = twins => string.Join("; ", twins.Select(twin =>
{
    var held = readValue(twin);
    return (string.IsNullOrWhiteSpace(held) ? "blank" : held) + " (" + toldApart(twin)[0] + ")";
}));
var twiceOn = new Dictionary<string, List<string>>();
var twiceWays = new Dictionary<string, List<string>>();
var twiceHolds = new Dictionary<string, string>();
Action<Element, string, List<Parameter>> noteTwice = (holder, column, twins) =>
{
    if (!twiceOn.ContainsKey(column))
    {
        twiceOn[column] = new List<string>();
        twiceWays[column] = new List<string>();
        twiceHolds[column] = holder.Id + ": " + eachHolds(twins);
    }
    twiceOn[column].Add(holder.Id.ToString());
    foreach (var twin in twins)
        if (twiceWays[column].Count < 6 && !twiceWays[column].Contains(toldApart(twin)[1]))
            twiceWays[column].Add(toldApart(twin)[1]);
};

var rows = new List<string>();
foreach (var e in elements)
{
    if (e == null || names.Count == 0) continue;
    if (rows.Count >= cap) { truncated++; continue; }

    Element typeElement = null;
    try { typeElement = e.Document.GetElement(e.GetTypeId()); } catch { }

    string family = null;
    var instance = e as FamilyInstance;
    if (instance != null && instance.Symbol != null && instance.Symbol.Family != null)
        family = instance.Symbol.Family.Name;

    var cells = new List<string>();
    var valuesOnly = new List<string>();
    foreach (var name in names)
    {
        string value = null;
        string stored = null;
        var editable = false;
        var noCopy = false;
        string why = null;

        var matches = parametersNamed(e, name);
        var matchCount = matches.Count;
        var chosen = matches.Count > 0 ? theOne(matches) : null;
        // VERSION 4 (D-164, row 5b-3130): two of Revit's own that read the same, Category on
        // every element, are shown as that one value. Never edited by it: which of the two a
        // change goes to is not settled by both holding the same.
        var agreed = matchCount > 1 ? builtInTwinsAgree(e, name) : null;
        if (matches.Count > 1 && agreed == null) noteTwice(e, name, matches);
        if (chosen == null && agreed != null)
        {
            value = readValue(agreed);
            stored = storedValue(agreed);
            noCopy = isMark(agreed);
            why = matches.All(twin => twin.IsReadOnly) ? "read-only - Revit sets it"
                : "two of Revit's own parameters share the name and could each be written - name the column "
                    + string.Join(" or ", matches.Select(twin => toldApart(twin)[1]));
        }
        else if (matches.Count > 1 && chosen == null)
        {
            why = "two parameters on this element share the name and which one is meant is yours to say - "
                + "name the column " + string.Join(" or ", matches.Select(twin => toldApart(twin)[1]));
            value = eachHolds(matches);
        }
        else if (matches.Count >= 1)
        {
            var p = chosen ?? matches[0];
            value = readValue(p);
            stored = storedValue(p);
            noCopy = isMark(p);
            if (p.IsReadOnly) why = "read-only - Revit sets it";
            else if (p.StorageType == StorageType.ElementId || p.StorageType == StorageType.None)
                why = "it holds a reference to another element, which cannot be typed as text";
            else if (groupLocked(e, p))
                why = "this element is in a model group - changing it changes the same element " +
                      "in every copy of the group";
            else editable = true;
        }
        else
        {
            var typeMatches = parametersNamed(typeElement, name);
            var typeCount = typeMatches.Count;
            var agreedOnType = typeCount > 1 ? builtInTwinsAgree(typeElement, name) : null;
            if (typeMatches.Count > 1 && agreedOnType == null) noteTwice(e, name, typeMatches);
            if (typeMatches.Count > 0)
            {
                value = agreedOnType != null ? readValue(agreedOnType)
                    : typeMatches.Count == 1 ? readValue(typeMatches[0]) : eachHolds(typeMatches);
                why = "a type parameter - changing it changes every element of this type";
            }
            else
            {
                why = "this element does not have that parameter";
            }
        }

        cells.Add(esc(name) + ": {" + esc("value") + ": " + esc(value) + ", "
                  + esc("raw") + ": " + esc(stored) + ", "
                  + esc("noCopy") + ": " + (noCopy ? "true" : "false") + ", "
                  + esc("editable") + ": " + (editable ? "true" : "false") + ", "
                  + esc("why") + ": " + esc(why) + "}");
        valuesOnly.Add(esc(value));
    }

    if (compact)
    {
        rows.Add("{" + esc("id") + ": " + esc(e.Id.ToString()) + ", "
                 + esc("values") + ": [" + string.Join(", ", valuesOnly.ToArray()) + "]}");
        continue;
    }

    rows.Add("{" + esc("id") + ": " + esc(e.Id.ToString()) + ", "
             + esc("uniqueId") + ": " + esc(e.UniqueId) + ", "
             + esc("category") + ": " + esc(e.Category == null ? null : e.Category.Name) + ", "
             + esc("family") + ": " + esc(family) + ", "
             + esc("type") + ": " + esc(typeElement == null ? null : typeElement.Name) + ", "
             + esc("cells") + ": {" + string.Join(", ", cells.ToArray()) + "}}");
}

rowCount = rows.Count;

var columnList = new List<string>();
foreach (var name in names) columnList.Add(esc(name));

tableJson = "{" + esc("format") + ": " + (compact ? "2" : "1") + ", "
          + esc("columns") + ": [" + string.Join(", ", columnList.ToArray()) + "], "
          + esc("rows") + ": [" + string.Join(", ", rows.ToArray()) + "], "
          + esc("truncated") + ": " + truncated + "}";

foreach (var column in twiceOn.Keys)
    findings.Add(string.Format("{0} element(s) carry TWO OR MORE parameters called '{1}'. Where only one of them can be "
        + "written the cell is that one's, else it holds what each holds. The first, {2}. To have one alone as a column, "
        + "name it {3}. On: {4}{5}", twiceOn[column].Count, column, twiceHolds[column],
        string.Join(" or ", twiceWays[column]), string.Join(", ", twiceOn[column].Take(20)),
        twiceOn[column].Count > 20 ? " and " + (twiceOn[column].Count - 20) + " more" : ""));

if (truncated > 0)
{
    findings.Add(string.Format(
        "Only the first {0} elements are in the table; {1} more were left out. " +
        "Ask for fewer at a time, or raise maxRows.", cap, truncated));
}
