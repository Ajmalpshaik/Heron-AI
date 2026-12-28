// NOT STANDALONE. Assumes `doc`, `elements`, `parameterNames` and `csvPath`
// are in scope; leaves `rows`, `findings` and - since version 2 - `ambiguous`,
// `notCarried` and `blankEverywhere` behind, since version 3 `written`, and
// since version 4 `fileWritten`, `overwrote` and `refused`.
//
// PUBLISH, NOT MODIFY. The model is untouched and a file appears where other
// people can open it, so the path is reported.
//
// THE ELEMENT ID IS THE FIRST COLUMN AND IS NOT OPTIONAL. A round trip needs a
// key; without one an edited file cannot be matched back except by a name that
// may not be unique and may be the very thing somebody edited.
//
// VALUES GO OUT THE WAY REVIT DISPLAYS THEM, not the way it stores them - a
// length as millimetres, not decimal feet. That is what makes the file
// editable, and anything reading it back has to use the same convention or the
// numbers change meaning on the way home.
//
// COMMAS, QUOTES AND LINE BREAKS ARE QUOTED PROPERLY. A Comments field with a
// comma silently splits one row into two columns, and every column after it is
// wrong for that element alone - the hardest kind of error to see in a
// spreadsheet.
//
// VERSION 2 (2026-11-20). A NAME TWO PARAMETERS SHARE IS NOT READ
// (FRAGMENT-ISSUES row 5b-203, D-54 s3). LookupParameter hands back "the
// first one encountered" when an element carries two parameters by one name -
// a shared or project parameter bound beside a built-in one, or a curtain
// wall type's doubled mullion settings - and Autodesk's reference says that
// match "is determined at random". So the name is counted with GetParameters
// on the receiver it is then looked up on - the element, and its type where
// the read falls through - and a name carried twice leaves that cell EMPTY,
// the element in `ambiguous` and named in findings as NOT READ. Never a
// marker in the cell: a file brought back would carry it into the model.
//
// AND A COLUMN BLANK ON EVERY ELEMENT IS NOT A NAME THAT DOES NOT EXIST
// (row 5b-1551). Version 1 kept one list - a column left it only when some
// element gave it a value - and called every column on it "a parameter name
// that does not exist on these". A Mark exported in order to be filled in is
// there and blank on all of them. Each column is now counted twice: on how
// many elements the parameter was FOUND (instance or type), and on how many
// it held a value. Found on none is `notCarried`; found and empty on every
// one is `blankEverywhere`, and each is said in its own words.
//
// VERSION 3 (2026-12-01, FRAGMENT-ISSUES row 5b-2027, issue #1360).
//
//   "LEVEL" IS READ THE WAY READ_ELEMENT_PARAMETERS READS IT. On Revit 2024's
//   Snowdon Towers sample the 61 furniture pieces on L2 read their level there
//   and came out of this card with the Level column blank on every row, each
//   turned down as carrying two parameters called Level. Level is not one
//   parameter: Element.LevelId answers for a wall and is invalid on an MEP
//   curve, so the column named Level (any case, spaces trimmed) is read the
//   same way the read card reads it - Element.LevelId first, then
//   FAMILY_LEVEL_PARAM, SCHEDULE_LEVEL_PARAM, LEVEL_PARAM,
//   INSTANCE_REFERENCE_LEVEL_PARAM and RBS_START_LEVEL_PARAM in that order,
//   the first that holds a LEVEL answering - and its cell is that level's
//   name. Each is read by its built-in id, never by the shared name, so the
//   doubled-name rule does not apply to it. Findings names, for every element,
//   which of them its cell came from; an element on no level is left empty
//   and counted with a name nothing carries, as the read card calls it absent.
//
//   `written` IS THE RESULT, AND IT IS 0 WHEN NO VALUE WAS WRITTEN. Version 2's
//   `rows` was one per element given whatever the columns held - 61 for Level
//   and 61 for a name nothing carries - so its one result could never come back
//   empty and the card could never pass a D-30 negative on it. `written` counts
//   the cells beyond the id column that hold a value in a file that was
//   written; `rows` stays beside it as accounting.
//
// VERSION 4 (2026-12-28, FRAGMENT-ISSUES row 5b-2770). A FILE THAT WAS THERE IS
// SAID, FIRST: the file is still written over, and the answer now opens with
// when that file was last changed. `overwrote` holds it, `fileWritten` the path
// of a file that was written - a file of blank cells is a file too.
//
//   NO FILE WHEN EVERY COLUMN IS ON NO ELEMENT. Version 3 wrote the ids alone,
//   over whatever stood there. Nothing in such a file can be edited, so nothing
//   is written and `refused` says why, as it does for every other call that
//   wrote no file. One column found, or one carried twice, and the file is
//   written as before.
//
// VERSION 5 (2026-12-28, row 5b-3030): ONE NAME IN PROPERTIES IS ONE PARAMETER. A
// Middle Elevation column came out empty on every duct, because Revit gives that
// one parameter back twice. The block below says which are really two. Their cell
// is still left EMPTY - a file brought back would carry a marker into the model -
// and findings now say what each holds, and the column name that reaches one alone.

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

var rows = 0;
var written = 0;
var overwrote = false;
var fileWritten = "";
var refused = "";
var findings = new List<string>();
var ambiguous = new List<ElementId>();
var notCarried = new List<string>();
var blankEverywhere = new List<string>();

if (elements == null || elements.Count == 0)
{
    refused = "No elements were given to export";
    findings.Add(refused);
}
else if (parameterNames == null || parameterNames.Count == 0)
{
    refused = "No parameters were named - say which columns the file should have";
    findings.Add(refused);
}
else if (string.IsNullOrEmpty(csvPath))
{
    refused = "No file path was given - an export has to be told where to write";
    findings.Add(refused);
}
else
{
    Func<string, string> quoted = value =>
    {
        var v = value == null ? "" : value;
        if (v.IndexOf(',') < 0 && v.IndexOf('"') < 0 && v.IndexOf('\n') < 0) return v;
        return "\"" + v.Replace("\"", "\"\"") + "\"";
    };

    // Names an element carries twice, in the order met - one entry each time
    // a cell is turned down, so a column turned down on every element is told
    // from one carried by none.
    var doubled = new List<string>();

    // VERSION 3 (5b-2027). For a Level column: which level parameter each
    // element's cell came from, in the order first met - said in findings.
    var levelSources = new List<string>();
    var levelFrom = new Dictionary<string, List<ElementId>>();

    // The level the read card reads, or null when the element is on none.
    Func<Element, string> readLevel = element =>
    {
        ElementId levelId = ElementId.InvalidElementId;
        string source = "the element's own level";
        try { levelId = element.LevelId; } catch { levelId = ElementId.InvalidElementId; }

        if (levelId == null || levelId == ElementId.InvalidElementId)
        {
            levelId = ElementId.InvalidElementId;
            foreach (var which in new[] { BuiltInParameter.FAMILY_LEVEL_PARAM,
                                          BuiltInParameter.SCHEDULE_LEVEL_PARAM,
                                          BuiltInParameter.LEVEL_PARAM,
                                          BuiltInParameter.INSTANCE_REFERENCE_LEVEL_PARAM,
                                          BuiltInParameter.RBS_START_LEVEL_PARAM })
            {
                Parameter lp = null;
                try { lp = element.get_Parameter(which); } catch { lp = null; }
                if (lp == null || lp.StorageType != StorageType.ElementId) continue;
                ElementId held = ElementId.InvalidElementId;
                try { held = lp.AsElementId(); } catch { held = ElementId.InvalidElementId; }
                if (held == null || held == ElementId.InvalidElementId) continue;
                if (doc.GetElement(held) is Level)
                {
                    levelId = held;
                    string shown = null;
                    try { shown = lp.Definition == null ? null : lp.Definition.Name; } catch { shown = null; }
                    source = string.IsNullOrEmpty(shown) ? which.ToString()
                        : string.Format("'{0}' ({1})", shown, which);
                    break;
                }
            }
        }

        if (levelId == ElementId.InvalidElementId) return null;

        var level = doc.GetElement(levelId);
        var levelName = level == null ? null : level.Name;

        if (!levelFrom.ContainsKey(source))
        {
            levelFrom[source] = new List<ElementId>();
            levelSources.Add(source);
        }
        if (!levelFrom[source].Contains(element.Id)) levelFrom[source].Add(element.Id);

        return string.IsNullOrWhiteSpace(levelName) ? "" : levelName;
    };

    var twiceSaid = new Dictionary<string, List<ElementId>>();
    var waysToName = new List<string>();

    // What a parameter holds as Revit displays it, "" when it holds nothing.
    Func<Parameter, string> shownBy = p =>
    {
        if (!p.HasValue) return "";

        string v = null;
        try { v = p.AsValueString(); } catch { v = null; }

        if (string.IsNullOrEmpty(v) && p.StorageType == StorageType.String) v = p.AsString();
        if (string.IsNullOrEmpty(v) && p.StorageType == StorageType.Integer) v = p.AsInteger().ToString();

        return v == null ? "" : v;
    };

    // NULL when neither the element nor its type carries the name, or when
    // one of them carries it twice (then `doubled` grew); "" when it is there
    // and holds nothing.
    Func<Element, string, string> read = (element, name) =>
    {
        if (string.Equals((name ?? "").Trim(), "Level", StringComparison.OrdinalIgnoreCase))
            return readLevel(element);

        var carrier = element;
        var named = parametersNamed(carrier, name);
        if (named.Count == 0)
        {
            carrier = doc.GetElement(element.GetTypeId());
            named = parametersNamed(carrier, name);
        }
        // VERSION 6 (D-164, row 5b-3130): two of Revit's own that read the same are one value.
        var namedCount = named.Count;
        var agreed = namedCount > 1 ? builtInTwinsAgree(carrier, name) : null;
        if (agreed != null) return shownBy(agreed);
        if (namedCount > 1)
        {
            if (!ambiguous.Contains(element.Id)) ambiguous.Add(element.Id);
            doubled.Add(name);
            // VERSION 5: what each of them holds, and the elements that read alike.
            var each = "'" + name + "': " + string.Join("; ", named.Select(twin =>
            {
                var held = shownBy(twin);
                return (string.IsNullOrEmpty(held) ? "blank" : held) + " (" + toldApart(twin)[0] + ")";
            }).ToArray());
            if (!twiceSaid.ContainsKey(each)) twiceSaid[each] = new List<ElementId>();
            twiceSaid[each].Add(element.Id);
            foreach (var twin in named)
                if (waysToName.Count < 6 && !waysToName.Contains(toldApart(twin)[1])) waysToName.Add(toldApart(twin)[1]);
            return null;
        }
        return named.Count == 0 ? null : shownBy(named[0]);
    };

    try
    {
        var lines = new List<string>();

        var header = new List<string>();
        header.Add("ElementId");
        foreach (var name in parameterNames) header.Add(quoted(name));
        lines.Add(string.Join(",", header.ToArray()));

        // Per column: on how many elements the parameter was found, and on how
        // many it held a value - the two counts version 1 had as one.
        var found = new int[parameterNames.Count];
        var valued = new int[parameterNames.Count];
        var cellsWithValue = 0;

        foreach (var element in elements)
        {
            if (element == null) continue;

            var cells = new List<string>();
            cells.Add(element.Id.ToString());

            for (var i = 0; i < parameterNames.Count; i++)
            {
                var value = read(element, parameterNames[i]);
                if (value != null)
                {
                    found[i]++;
                    if (value.Length > 0) { valued[i]++; cellsWithValue++; }
                }
                // Not read and not carried both leave the cell EMPTY.
                cells.Add(quoted(value ?? ""));
            }

            lines.Add(string.Join(",", cells.ToArray()));
            rows++;
        }

        for (var i = 0; i < parameterNames.Count; i++)
        {
            var name = parameterNames[i];
            var twice = doubled.Count(n => n == name);
            if (found[i] == 0 && twice == 0) notCarried.Add(name);
            else if (found[i] > 0 && valued[i] == 0) blankEverywhere.Add(name);
        }

        // VERSION 4 (5b-2770). Read before anything is written.
        var existedBefore = System.IO.File.Exists(csvPath);
        var changedBefore = existedBefore
            ? System.IO.File.GetLastWriteTime(csvPath).ToString("yyyy-MM-dd HH:mm") : "";

        if (notCarried.Count == parameterNames.Count)
        {
            rows = 0;
            refused = "NO FILE WAS WRITTEN - not one of these is a parameter of the elements given or of "
                + "their types: " + string.Join(", ", notCarried.ToArray())
                + ". The file would hold the element ids and nothing to edit"
                + (existedBefore ? ". The file already at that path was left as it is" : "");
            findings.Add(refused);
        }
        else
        {
            var folder = System.IO.Path.GetDirectoryName(csvPath);
            var folderMade = !string.IsNullOrEmpty(folder) && !System.IO.Directory.Exists(folder);
            if (folderMade) System.IO.Directory.CreateDirectory(folder);
            System.IO.File.WriteAllLines(csvPath, lines.ToArray());
            if (folderMade) findings.Add("The folder was not there, so it was made: '" + folder + "'");

            // Counted only once the file is on disk: a failed write wrote nothing.
            written = cellsWithValue;
            fileWritten = csvPath;
            overwrote = existedBefore;

            if (overwrote)
                findings.Add("IT REPLACED the file that was there, last changed " + changedBefore
                    + ". What that file held is gone: '" + csvPath + "'");

            findings.Add(string.Format("{0} row(s) and {1} parameter column(s) written to '{2}', "
                + "{3} value(s) in them. The element id is the first column, and it is what an edited "
                + "file has to be matched back on", rows, parameterNames.Count, csvPath, written));

            if (written == 0)
                findings.Add("NO VALUE WAS WRITTEN - every cell after the element id is empty. The "
                    + "reasons are below");

            findings.Add("Values are written as Revit DISPLAYS them - a length as millimetres, not as "
                + "decimal feet - so anything reading this file back has to set them the same way");
        }

        // VERSION 3 (5b-2027): which level parameter each Level cell came from.
        if (levelSources.Count > 0)
            findings.Add(string.Format("'Level' is read as READ_ELEMENT_PARAMETERS reads it - the "
                + "element's own level first, then the first of its level parameters that holds a "
                + "level - each by its built-in id, so a name two parameters share does not stop it. "
                + "Where each cell came from: {0}",
                string.Join("; ", levelSources.Select(src => string.Format("{0}: {1} element(s) - {2}",
                    src, levelFrom[src].Count,
                    string.Join(", ", levelFrom[src].Select(id => id.ToString()).ToArray()))).ToArray())));

        if (notCarried.Count > 0)
            findings.Add(string.Format("{0} column(s) are on NO element given - neither the element "
                + "nor its type carries a parameter by that name: {1}. Check the spelling against "
                + "the Properties palette{2}",
                notCarried.Count, string.Join(", ", notCarried.ToArray()),
                fileWritten.Length > 0 ? "; the column is in the file, empty" : ""));

        if (blankEverywhere.Count > 0)
            findings.Add(string.Format("{0} column(s) are FOUND on the elements and EMPTY on every "
                + "one: {1}. The parameter is there - these are blank values to fill in, not a "
                + "wrong name", blankEverywhere.Count, string.Join(", ", blankEverywhere.ToArray())));

        if (ambiguous.Count > 0)
            findings.Add(string.Format("{0} element(s) carry TWO OR MORE parameters called {1} - "
                + "which one was meant is yours to say, so their cell is left EMPTY. What each holds: "
                + "{2}{3}. For a column with one alone, name it {4}. The elements: {5}",
                ambiguous.Count,
                string.Join(", ", doubled.Distinct().Select(n => "'" + n + "'").ToArray()),
                string.Join(" | ", twiceSaid.Take(20).Select(pair => pair.Key + " - "
                    + string.Join(", ", pair.Value.Take(10).Select(id => id.ToString()).ToArray())
                    + (pair.Value.Count > 10 ? " and " + (pair.Value.Count - 10) + " more" : "")).ToArray()),
                twiceSaid.Count > 20 ? " | and " + (twiceSaid.Count - 20) + " more readings" : "",
                string.Join(" or ", waysToName.ToArray()),
                string.Join(", ", ambiguous.Select(id => id.ToString()).ToArray())));
    }
    catch (Exception ex)
    {
        var failed = string.Format("Writing '{0}' failed: {1}. Nothing can be assumed about what is "
            + "in that file now", csvPath, ex.Message.TrimEnd('.'));
        if (fileWritten.Length == 0) refused = failed;
        findings.Add(failed);
    }
}
