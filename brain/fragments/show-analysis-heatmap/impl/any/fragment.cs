// NOT STANDALONE. Assumes `doc`, `view`, `elements`, `parameterName`, `values`,
// `velocity`, `weights`, `measurementName` and `earlierMap` are in scope, and
// leaves `painted`, `cleared`, `allOneValue`, `noFaces`, `noValue`, `legend`,
// `leftOut`, `earlierFound`, `findings` and `refused` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// WHAT REVIT 2024 DOES WITH A FACE, measured 2026-12-27 (row 5b-2463). Each of
// these ended in "nothing was painted" or in an internal error:
//
//   a face read BEFORE the result is registered is dead after it. Faces are read
//     again after it, element by element, straight before they are painted
//   a face read with Options.View set to the view being painted dies at the first
//     one painted. So the view is asked only WHETHER it draws a solid, and the
//     faces come from Options with the view's detail level and no view
//   a duct's face is refused by its Reference, always. By the face itself it goes
//     in, so every face goes in that way
//   the colour then lies exactly in the element's own surface and the two flicker.
//     So a flat face is painted 5 mm clear of it, and a round one on a cylinder
//     5 mm larger made for it. A transform that stretches is refused, so a bend is
//     painted where it is, and `findings` says it may flicker
//   what is registered and painted OUTLIVES A ROLL BACK, and what is cleared stays
//     cleared. A refusal takes its own paint out. A dry run cannot be taken back,
//     so the card says `no-dry-run` and Heron does not send one
//
// VERSION 3: WHERE THE NUMBER COMES FROM IS ONE OF FOUR, NEVER TWO. A named
// parameter, read here; or a map an earlier tool handed on, by the name that
// tool leaves it under (`values`, `velocity`, `weights`). The add-in binds a map
// nobody handed on to null.
//
// EVERY NUMBER IS READ, AND EVERY REFUSAL THAT CAN BE FORESEEN IS MADE, BEFORE THE
// VIEW IS TOUCHED. The analysis data is kept beside the model rather than in it.
//
// FIVE WAYS THIS SHOWS NOTHING, AND NONE OF THEM THROWS.
//
//   the view is not using the style   creating a display style is not enough;
//                                     the view's own parameter has to point at
//                                     it, or the data is stored, no legend
//                                     appears, and the model looks untouched
//   the schema id has gone stale      the id handed back by registering a
//                                     result is only valid while that schema
//                                     is registered on this view's manager.
//                                     Clear the view and it is gone, so it is
//                                     re-checked against what IS registered
//                                     rather than remembered
//   the element has no faces          the paint attaches to a FACE. Anything
//                                     the view draws as a line contributes
//                                     nothing, which is a fact about the view
//                                     and not a failure
//   it is a plan                      the faces painted are the ones you look
//                                     down at - for a pipe, the top of a
//                                     cylinder. A 3D view is what this is for
//   every value is the same           one colour over everything, which reads
//                                     as broken. Reported as its own state
//
// ONE PRIMITIVE HOLDS ABOUT A THOUSAND POINTS. This paints two per face, so
// the limit is nowhere near - but anything that ever paints point clouds
// through this has to split them across primitives.
//
// VERSION 4 (2026-12-28, row 5b-3030): ONE NAME IN PROPERTIES IS ONE PARAMETER. No
// air terminal was painted by Flow, because Revit gives a second one that
// Properties does not show. The block below says which are really two; those are
// left out as before, with how one alone is named.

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

int painted = 0;
int cleared = 0;
bool allOneValue = false;
var noFaces = new List<ElementId>();
var noValue = new List<ElementId>();
string legend = "";
var leftOut = new List<string>();
string earlierFound = "";
var findings = new List<string>();
string refused = "";

{
    var byName = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static;
    var plain = System.Globalization.CultureInfo.InvariantCulture;
    var wantedParameter = (parameterName ?? "").Trim();
    var legendName = (measurementName ?? "").Trim();
    var earlier = (earlierMap ?? "").Trim().ToLowerInvariant();
    if (earlier.Length == 0) earlier = "keep";
    const string madeBy = "Heat map made by Heron AI";
    const string styleEnding = " - Heron";      // after a display style's name that is taken

    Func<double, string> written = number => number.ToString("0.######", plain);
    Func<IEnumerable<string>, string> quoted = names => string.Join(", ", names.Select(n => "'" + n + "'"));

    // A display style's name takes none of these characters; a legend does.
    Func<string, string> styleNameOf = name =>
    {
        foreach (var bad in new[] { "\\", ":", "{", "}", "[", "]", "|", ";", "<", ">", "?", "`", "~" })
            name = name.Replace(bad, "-");
        return name;
    };

    // ---- 1. the view, and what is on it already --------------------------------

    SpatialFieldManager manager = null;
    var foreign = new List<string>();      // results in the view that Heron did not make
    var own = new List<string>();          // and those it did
    var registeredAs = new Dictionary<string, int>();
    var namesTaken = new HashSet<string>();

    if (earlier != "keep" && earlier != "replace" && earlier != "clear")
        refused = "earlierMap is keep, replace or clear, and was given as '" + earlier + "'. Nothing was changed.";
    else if (doc.IsFamilyDocument)
        refused = "This is a family. Revit makes an analysis display style in a project only. Nothing was changed.";
    else if (view == null)
        refused = "No view was given, so there is nothing to paint in.";
    else if (view.IsTemplate)
        refused = "'" + view.Name + "' is a view template. Name a view. Nothing was changed.";
    else
    {
        try { manager = SpatialFieldManager.GetSpatialFieldManager(view); }
        catch (Exception error) { refused = "Revit would not say what '" + view.Name + "' shows: " + error.Message; }
    }

    if (manager != null && refused.Length == 0)
    {
        try
        {
            foreach (var id in manager.GetRegisteredResults())
            {
                var schema = manager.GetResultSchema(id);
                if (schema == null) continue;
                // THE UNIT IS THE SCHEMA'S OWN and not part of its name, or Revit
                // writes "Length (mm) (No units)" over the legend.
                var called = schema.Name;
                var itsUnit = schema.GetNumberOfUnits() > 0 ? schema.GetUnitsName(schema.CurrentUnits) : "";
                if (schema.Description == madeBy && !string.IsNullOrEmpty(itsUnit) && itsUnit != "No units")
                    called += " (" + itsUnit + ")";
                namesTaken.Add(schema.Name);
                if (schema.Description == madeBy) { own.Add(called); registeredAs[called] = id; }
                else foreign.Add(called);
            }
        }
        catch (Exception error)
        {
            refused = "Revit would not list the results already in '" + view.Name + "': " + error.Message
                + " Nothing was changed.";
        }
    }

    // REVIT CLEARS A VIEW'S RESULTS TOGETHER. It has no list of what each one
    // painted, so one made by somebody else cannot be kept while Heron's goes.
    if (refused.Length == 0 && earlier != "keep" && foreign.Count > 0)
        refused = "'" + view.Name + "' also holds " + foreign.Count + " analysis result(s) Heron did not make: "
            + quoted(foreign) + ". Revit can only clear a view's results all together, so nothing was cleared"
            + (earlier == "replace" ? " and nothing was painted. Give another view, or earlierMap=keep." : ".");

    // ---- 2. taking a heat map away ----------------------------------------------

    if (refused.Length == 0 && earlier == "clear")
    {
        if (wantedParameter.Length > 0)
            refused = "earlierMap=clear takes a heat map away and paints none, and a parameter was named too. "
                + "Use replace to paint a new one in its place. Nothing was changed.";
        else if (own.Count == 0)
            refused = "'" + view.Name + "' holds no heat map Heron made, so there was nothing to clear.";
        else
        {
            var usedStyles = own.Select(styleNameOf).ToList();
            manager.Clear();
            var still = manager.GetRegisteredResults().Count;
            if (still > 0) refused = "Revit was told to clear '" + view.Name + "' and " + still + " result(s) are still there.";
            cleared = own.Count - still;

            // The view goes back to no display style - only from one of ours.
            var setting = view.get_Parameter(BuiltInParameter.VIEW_ANALYSIS_DISPLAY_STYLE);
            var used = setting == null ? null : doc.GetElement(setting.AsElementId());
            if (used != null && usedStyles.Any(s => used.Name == s || used.Name.StartsWith(s + styleEnding)) && !setting.IsReadOnly)
                setting.Set(ElementId.InvalidElementId);
            earlierFound = "Cleared from '" + view.Name + "': " + quoted(own) + ".";
            findings.Add("Revit keeps a heat map outside its undo, so Undo may not bring this one back. Paint it again if it is wanted.");
        }
    }

    // ---- 3. the number of each element ------------------------------------------

    var numbers = new Dictionary<ElementId, double>();
    var why = new Dictionary<ElementId, string>();
    var toPaint = new List<Element>();
    string schemaName = "", schemaUnit = "";

    if (refused.Length == 0 && earlier != "clear")
    {
        var handed = new List<Tuple<string, IDictionary<ElementId, double>, string>>();
        if (values != null) handed.Add(Tuple.Create("values", values, ""));
        if (velocity != null) handed.Add(Tuple.Create("velocity", velocity, "Velocity (m/s)"));
        if (weights != null) handed.Add(Tuple.Create("weights", weights, "Weight (kg)"));

        if (handed.Count + (wantedParameter.Length > 0 ? 1 : 0) > 1)
            refused = "There are two or more sets of numbers and only one can be painted: "
                + quoted(handed.Select(h => h.Item1))
                + (wantedParameter.Length > 0 ? " from an earlier tool, and the parameter '" + wantedParameter + "'" : " from earlier tools")
                + ". To paint a parameter, run the tool that found the elements again and name that one in "
                + "expect_from. To paint what a tool measured, run that tool again after the find, and leave "
                + "parameterName out. Nothing was changed.";
        else if (handed.Count == 0 && wantedParameter.Length == 0)
            refused = "Nothing says which number to paint. Give parameterName, such as Length, or run a tool that "
                + "measures first and name it in expect_from. Nothing was changed.";
        else if (handed.Count == 1 && handed[0].Item3.Length == 0 && legendName.Length == 0)
            refused = "The numbers came from an earlier tool and nothing says what they are. Give measurementName "
                + "as the legend should read, with the unit: Airflow (L/s). Nothing was changed.";

        // The elements: as handed or selected, each once. A tool that measured
        // names its own when none came with it.
        var seen = new HashSet<ElementId>();
        var asked = (elements ?? new List<Element>()).Where(e => e != null && e.IsValidObject).ToList();
        if (asked.Count == 0 && handed.Count == 1)
            asked = handed[0].Item2.Keys.Select(id => doc.GetElement(id)).Where(e => e != null).ToList();
        foreach (var element in asked) if (seen.Add(element.Id)) toPaint.Add(element);

        if (refused.Length == 0 && toPaint.Count == 0)
            refused = "No element was given to paint. Select them in Revit, or run a tool that finds them and name it "
                + "in expect_from. Nothing was changed.";

        if (refused.Length == 0 && handed.Count == 1)
        {
            var map = handed[0].Item2;
            if (legendName.Length == 0) legendName = handed[0].Item3;
            foreach (var element in toPaint)
            {
                double number;
                if (!map.TryGetValue(element.Id, out number)) why[element.Id] = "the earlier tool left no number for it";
                else if (double.IsNaN(number) || double.IsInfinity(number)) why[element.Id] = "its number is not a real one";
                else numbers[element.Id] = number;
            }
        }
        else if (refused.Length == 0)
        {
            // THE UNIT IS ASKED OF THE RUNNING REVIT BY NAME. The add-in compiles
            // with no release symbols (FRAGMENT-ISSUES 5b-181), so an `#if` would
            // take one branch on every release. 2021 on: Parameter.GetUnitTypeId.
            // 2020: Parameter.DisplayUnitType.
            var getUnit = typeof(Parameter).GetMethod("GetUnitTypeId", System.Type.EmptyTypes);
            var oldUnit = typeof(Parameter).GetProperty("DisplayUnitType");

            // A Number has no unit and Revit throws when asked for one. Anything
            // else that throws is a unit nobody could read, and is not painted as
            // feet by mistake.
            Func<Parameter, bool> hasNoUnit = parameter =>
            {
                try
                {
                    var definition = parameter.Definition;
                    foreach (var asking in new[] { "GetDataType", "GetSpecTypeId" })
                    {
                        var method = definition.GetType().GetMethod(asking, System.Type.EmptyTypes);
                        if (method == null) continue;
                        var spec = method.Invoke(definition, null);
                        var id = spec == null ? null : spec.GetType().GetProperty("TypeId");
                        var text = id == null ? "" : (id.GetValue(spec) as string) ?? "";
                        return text.IndexOf("aec:number", StringComparison.OrdinalIgnoreCase) >= 0;
                    }
                    var old = definition.GetType().GetProperty("UnitType");
                    var kind = old == null ? null : old.GetValue(definition);
                    return kind != null && (kind.ToString() == "UT_Number" || kind.ToString() == "UT_Undefined");
                }
                catch (Exception) { return false; }
            };

            // What the unit is written as: its shortest symbol, "mm" or "L/s",
            // else Revit's name for it.
            var labels = new Dictionary<string, string>();
            Func<object, string> unitLabel = unit =>
            {
                var idOf = unit.GetType().GetProperty("TypeId");
                var key = idOf == null ? unit.ToString() : (idOf.GetValue(unit) as string) ?? "";
                string known;
                if (labels.TryGetValue(key, out known)) return known;
                known = "";

                // FOUR UNITS ARE A WAY OF WRITING ONE NUMBER AS TWO, and Revit
                // converts to the plain one: 2.04 for 2' 0 1/2". The legend says
                // that one, and not "Feet and fractional inches".
                var unitKey = key.Replace("_", "").ToLowerInvariant();
                if (unitKey.Contains("feetfractionalinches")) known = "ft";
                else if (unitKey.Contains("fractionalinches")) known = "in";
                else if (unitKey.Contains("meterscentimeters")) known = "m";
                else if (unitKey.Contains("degreesminutes") || unitKey.Contains("degreesandminutes")) known = "\u00B0";
                if (known.Length > 0) { labels[key] = known; return known; }

                try
                {
                    var one = new[] { unit.GetType() };
                    var symbols = typeof(FormatOptions).GetMethod("GetValidSymbols", byName, null, one, null)
                        ?? typeof(FormatOptions).GetMethod("GetValidUnitSymbols", byName, null, one, null);
                    var found = symbols == null ? null
                        : symbols.Invoke(null, new[] { unit }) as System.Collections.IEnumerable;
                    if (found != null)
                        foreach (var symbol in found)
                        {
                            try
                            {
                                var asSymbol = new[] { symbol.GetType() };
                                var label = typeof(LabelUtils).GetMethod("GetLabelForSymbol", byName, null, asSymbol, null)
                                    ?? typeof(LabelUtils).GetMethod("GetLabelFor", byName, null, asSymbol, null);
                                var text = label == null ? null : label.Invoke(null, new[] { symbol }) as string;
                                // "None" has no label, and a bare ' or " is not a word.
                                if (!string.IsNullOrEmpty(text) && (text.Any(char.IsLetter) || text == "%" || text == "\u00B0")
                                    && (known.Length == 0 || text.Length < known.Length)) known = text;
                            }
                            catch (Exception) { }
                        }
                    if (known.Length == 0)
                    {
                        var name = typeof(LabelUtils).GetMethod("GetLabelForUnit", byName, null, one, null)
                            ?? typeof(LabelUtils).GetMethod("GetLabelFor", byName, null, one, null);
                        known = (name == null ? null : name.Invoke(null, new[] { unit }) as string) ?? "";
                    }
                }
                catch (Exception) { }
                labels[key] = known;
                return known;
            };

            // Text is a number when it is written plainly, with the project's own
            // decimal sign. "1,200" in a project that writes a dot could be either.
            var decimalSign = doc.GetUnits().DecimalSymbol == DecimalSymbol.Comma ? "," : ".";
            var plainNumber = new System.Text.RegularExpressions.Regex(
                "^[+-]?[0-9]+(" + System.Text.RegularExpressions.Regex.Escape(decimalSign) + "[0-9]+)?$");

            var unitOf = new Dictionary<ElementId, string>();
            var missing = 0;
            foreach (var element in toPaint)
            {
                Element type = null;
                try { type = doc.GetElement(element.GetTypeId()); } catch (Exception) { }

                var found = new List<Parameter>();
                foreach (var source in new[] { element, type })
                {
                    if (source == null) continue;
                    try { found = parametersNamed(source, wantedParameter); } catch (Exception) { }
                    if (found.Count > 0) break;
                }
                if (found.Count == 0) { missing++; why[element.Id] = "has no parameter '" + wantedParameter + "'"; continue; }
                if (found.Count > 1)
                {
                    why[element.Id] = "NOT READ - " + found.Count + " of its parameters share that name. Name the one meant "
                        + string.Join(" or ", found.Select(twin => toldApart(twin)[1]));
                    continue;
                }

                var parameter = found[0];
                if (!parameter.HasValue) { why[element.Id] = "'" + wantedParameter + "' is empty"; continue; }
                var unitText = "";
                double number = 0;
                if (parameter.StorageType == StorageType.Double)
                {
                    object unit = null;
                    try
                    {
                        if (getUnit != null) unit = getUnit.Invoke(parameter, null);
                        else if (oldUnit != null) unit = oldUnit.GetValue(parameter);
                    }
                    catch (Exception) { }
                    number = parameter.AsDouble();
                    if (unit != null)
                    {
                        try
                        {
                            var convert = typeof(UnitUtils).GetMethod("ConvertFromInternalUnits", byName, null,
                                new[] { typeof(double), unit.GetType() }, null);
                            number = (double)convert.Invoke(null, new[] { (object)number, unit });
                            unitText = unitLabel(unit);
                        }
                        catch (Exception) { why[element.Id] = "NOT READ - Revit would not convert its unit"; continue; }
                    }
                    else if (!hasNoUnit(parameter))
                    {
                        why[element.Id] = "NOT READ - Revit would not say which unit it is shown in";
                        continue;
                    }
                }
                else if (parameter.StorageType == StorageType.Integer)
                {
                    // Yes/No and a pick from a list are stored as whole numbers and
                    // shown as words. A word is not how much.
                    string shown = null;
                    try { shown = parameter.AsValueString(); } catch (Exception) { }
                    if (!string.IsNullOrEmpty(shown) && shown.Any(char.IsLetter))
                    {
                        why[element.Id] = "'" + shown + "' is a choice and not a number";
                        continue;
                    }
                    number = parameter.AsInteger();
                }
                else if (parameter.StorageType == StorageType.String)
                {
                    var text = (parameter.AsString() ?? "").Trim();
                    if (text.Length == 0) { why[element.Id] = "'" + wantedParameter + "' is empty"; continue; }
                    if (!plainNumber.IsMatch(text))
                    {
                        why[element.Id] = "the text '" + text + "' is not a plain number";
                        continue;
                    }
                    number = double.Parse(text.Replace(',', '.'), plain);
                }
                else { why[element.Id] = "'" + wantedParameter + "' names another element and holds no number"; continue; }

                if (double.IsNaN(number) || double.IsInfinity(number)) { why[element.Id] = "its number is not a real one"; continue; }
                numbers[element.Id] = number;
                unitOf[element.Id] = unitText;
            }

            var units = unitOf.Values.GroupBy(u => u).ToList();
            if (missing == toPaint.Count)
            {
                // AN UNKNOWN NAME IS NOT "NOTHING TO PAINT". The nearest names say
                // whether it was a spelling.
                Func<string, string, int> editsApart = (first, second) =>
                {
                    var a = first.ToLowerInvariant();
                    var b = second.ToLowerInvariant();
                    // Two letters the wrong way round are ONE slip: "Lenght" is
                    // nearer to Length than to Height.
                    var steps = new int[a.Length + 1, b.Length + 1];
                    for (var i = 0; i <= a.Length; i++) steps[i, 0] = i;
                    for (var j = 0; j <= b.Length; j++) steps[0, j] = j;
                    for (var i = 1; i <= a.Length; i++)
                        for (var j = 1; j <= b.Length; j++)
                        {
                            steps[i, j] = Math.Min(Math.Min(steps[i - 1, j] + 1, steps[i, j - 1] + 1),
                                steps[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
                            if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1])
                                steps[i, j] = Math.Min(steps[i, j], steps[i - 2, j - 2] + 1);
                        }
                    return steps[a.Length, b.Length];
                };
                var names = new HashSet<string>();
                foreach (var element in toPaint.Take(200))
                    foreach (var source in new[] { element, doc.GetElement(element.GetTypeId()) })
                        if (source != null)
                            foreach (Parameter parameter in source.Parameters)
                                if (parameter.Definition != null
                                    && (parameter.StorageType == StorageType.Double || parameter.StorageType == StorageType.Integer))
                                    names.Add(parameter.Definition.Name);
                var near = names
                    .OrderBy(n => n.IndexOf(wantedParameter, StringComparison.OrdinalIgnoreCase) >= 0 ? 0 : 1)
                    .ThenBy(n => editsApart(n, wantedParameter)).ThenBy(n => n).Take(5).ToList();
                refused = "None of the " + toPaint.Count + " element(s) has a parameter '" + wantedParameter
                    + "', on itself or on its type." + (near.Count > 0 ? " The nearest that can hold a number: " + quoted(near) + "." : "")
                    + " Nothing was changed.";
            }
            else if (units.Count > 1)
                refused = "'" + wantedParameter + "' is not one kind of number here: "
                    + string.Join(", ", units.Select(u => u.Count() + " element(s) in " + (u.Key.Length > 0 ? u.Key : "no unit")))
                    + ". One scale cannot show both. Give one kind of element at a time. Nothing was changed.";
            else if (units.Count == 1 && legendName.Length == 0)
                legendName = wantedParameter + (units[0].Key.Length > 0 ? " (" + units[0].Key + ")" : "");
        }

        if (refused.Length == 0 && numbers.Count == 0)
            refused = "None of the " + toPaint.Count + " element(s) has a number to paint: "
                + string.Join("; ", why.Values.GroupBy(w => w).OrderByDescending(g => g.Count()).Take(4)
                    .Select(g => g.Count() + " - " + g.Key))
                + ". A parameter that holds words is coloured by COLOR_BY_PARAMETER. Nothing was changed.";

        // "Length (mm)" is the name Length and the unit mm.
        var bracket = legendName.EndsWith(")") ? legendName.LastIndexOf(" (") : -1;
        if (bracket > 0)
        {
            schemaName = legendName.Substring(0, bracket).Trim();
            schemaUnit = legendName.Substring(bracket + 2, legendName.Length - bracket - 3).Trim();
        }
        if (schemaName.Length == 0 || schemaUnit.Length == 0) { schemaName = legendName; schemaUnit = ""; }

        if (refused.Length == 0 && earlier == "keep" && namesTaken.Contains(schemaName) && !registeredAs.ContainsKey(legendName))
            refused = "'" + view.Name + "' already holds a result called '" + schemaName + "', in another unit or not made by Heron. "
                + "Give another measurementName" + (foreign.Count == 0 ? ", or earlierMap=replace" : "") + ". Nothing was changed.";
    }

    // ---- 4. which elements have something to paint ---------------------------------

    // The solids of one element, asked of the view or of no view (see the head).
    // A ROOM OR A SPACE IS NOT DRAWN AS A SOLID in most views; Revit works its
    // volume out when it is asked, and that is the same either way.
    SpatialElementGeometryCalculator calculator = null;
    Func<Element, bool, List<Solid>> solidsOf =(element, asTheViewDrawsIt) =>
    {
        var solids = new List<Solid>();
        Action<Solid> take = solid =>
        {
            try
            {
                if (solid.Faces.Size == 0 || solid.Volume <= 0) return;
                // With no view asked, a part whose subcategory this view hides
                // still comes back.
                var style = asTheViewDrawsIt ? null : doc.GetElement(solid.GraphicsStyleId) as GraphicsStyle;
                if (style != null && style.GraphicsStyleCategory != null
                    && view.GetCategoryHidden(style.GraphicsStyleCategory.Id)) return;
                solids.Add(solid);
            }
            catch (Exception) { }
        };

        var spatial = element as SpatialElement;
        if (spatial != null)
        {
            try
            {
                if (calculator == null) calculator = new SpatialElementGeometryCalculator(doc);
                if (SpatialElementGeometryCalculator.CanCalculateGeometry(spatial))
                    take(calculator.CalculateSpatialElementGeometry(spatial).GetGeometry());
            }
            catch (Exception) { }
            return solids;
        }

        try
        {
            var options = new Options();
            options.ComputeReferences = true;
            options.IncludeNonVisibleObjects = false;
            if (asTheViewDrawsIt) options.View = view;
            else options.DetailLevel = view.DetailLevel == ViewDetailLevel.Undefined ? ViewDetailLevel.Fine : view.DetailLevel;

            var pending = new Stack<GeometryElement>();
            var whole = element.get_Geometry(options);
            if (whole != null) pending.Push(whole);
            while (pending.Count > 0)
                foreach (GeometryObject item in pending.Pop())
                {
                    var solid = item as Solid;
                    if (solid != null) { take(solid); continue; }
                    var nested = item as GeometryInstance;
                    if (nested != null) pending.Push(nested.GetInstanceGeometry());
                }
        }
        catch (Exception) { }
        return solids;
    };

    var paintable = new List<Element>();
    if (refused.Length == 0 && earlier != "clear")
    {
        // WHAT THE VIEW SHOWS IS ASKED OF THE VIEW. The paint goes on whether or
        // not the element is there to be seen: three walls a section does not show
        // were counted as painted and only the legend changed (Revit 2024).
        // A 3D VIEW NEVER LISTS A ROOM OR A SPACE, and they are painted there on
        // purpose, so in 3D they are judged by the section box alone.
        HashSet<ElementId> listed = null;
        try
        {
            using (var inView = new FilteredElementCollector(doc, view.Id))
                listed = new HashSet<ElementId>(inView.WhereElementIsNotElementType().ToElementIds());
        }
        catch (Exception) { }       // a view that will not list: every element is taken as shown
        var in3D = view as View3D;

        Func<Element, bool> isShown = element =>
        {
            if (!(element is SpatialElement) || in3D == null) return listed == null || listed.Contains(element.Id);
            try
            {
                var around = in3D.IsSectionBoxActive ? element.get_BoundingBox(null) : null;
                if (around == null) return true;
                var cut = in3D.GetSectionBox();
                var intoCut = cut.Transform.Inverse;
                var corners = new List<XYZ>();
                foreach (var x in new[] { around.Min.X, around.Max.X })
                    foreach (var y in new[] { around.Min.Y, around.Max.Y })
                        foreach (var z in new[] { around.Min.Z, around.Max.Z })
                            corners.Add(intoCut.OfPoint(new XYZ(x, y, z)));
                return corners.Max(c => c.X) > cut.Min.X && corners.Min(c => c.X) < cut.Max.X
                    && corners.Max(c => c.Y) > cut.Min.Y && corners.Min(c => c.Y) < cut.Max.Y
                    && corners.Max(c => c.Z) > cut.Min.Z && corners.Min(c => c.Z) < cut.Max.Z;
            }
            catch (Exception) { return true; }
        };

        foreach (var element in toPaint)
        {
            if (!numbers.ContainsKey(element.Id)) continue;

            var hidden = false;
            try { hidden = element.IsHidden(view) || (element.Category != null && view.GetCategoryHidden(element.Category.Id)); }
            catch (Exception) { }

            var shown = !hidden && isShown(element);
            if (shown && solidsOf(element, true).Count > 0) { paintable.Add(element); continue; }
            noFaces.Add(element.Id);
            why[element.Id] = hidden ? "it is hidden in this view"
                : !shown ? "it is not shown in this view"
                : element is SpatialElement ? "Revit gives it no volume - it is not placed, not enclosed, or an area"
                : view.DetailLevel != ViewDetailLevel.Fine
                    ? "this view draws it with no face to paint - a duct is a line at Coarse, and a pipe at Medium too, so set Fine"
                    : "this view draws it with no face to paint";
        }

        if (paintable.Count == 0)
            refused = "Not one of the " + numbers.Count + " element(s) with a number has a face to paint in '" + view.Name + "': "
                + string.Join("; ", noFaces.Select(id => why[id]).GroupBy(w => w).OrderByDescending(g => g.Count()).Take(3)
                    .Select(g => g.Count() + " - " + g.Key)) + ". Nothing was changed.";
    }

    // ---- 5. painting --------------------------------------------------------------

    if (refused.Length == 0 && earlier != "clear")
    {
        if (manager == null)
        {
            try { manager = SpatialFieldManager.CreateSpatialFieldManager(view, 1); }
            catch (Exception)
            {
                refused = "'" + view.Name + "' will not take an analysis display. A 3D view is what this is for; a plan and "
                    + "a section take one too. Nothing was changed.";
            }
        }
    }

    if (refused.Length == 0 && earlier != "clear")
    {
        if (earlier == "replace" && own.Count > 0)
        {
            manager.Clear();
            cleared = own.Count - manager.GetRegisteredResults().Count;
            registeredAs.Clear();
            earlierFound = "Taken out of '" + view.Name + "' first: " + quoted(own) + ".";
        }
        else if (own.Count + foreign.Count > 0)
            earlierFound = "'" + view.Name + "' already held " + (own.Count + foreign.Count) + " analysis result(s), and they are "
                + "still there: " + quoted(own.Concat(foreign)) + ". An element in both carries both."
                + (own.Count > 0 && foreign.Count == 0 ? " earlierMap=replace takes the earlier one away first." : "");

        double smallest = double.MaxValue, largest = double.MinValue;
        var facesRefused = 0;
        var mayFlicker = 0;
        var added = new List<int>();
        var others = own.Count + foreign.Count - cleared;       // what is in the view and is not this run's

        // WHAT THIS RUN PUT IN, TAKEN OUT AGAIN. A roll back does not do it. Revit
        // can empty a view's results but not take one name off the list, so beside
        // another result the empty name stays.
        Action takeOut = () =>
        {
            try
            {
                if (others == 0) { manager.Clear(); return; }
                foreach (var primitive in added) manager.RemoveSpatialFieldPrimitive(primitive);
            }
            catch (Exception)
            {
                refused += " And Revit would not take out what was painted before that: earlierMap=clear does.";
            }
        };

        const double clearOf = 5.0 / 304.8;     // how far the paint stands off a surface

        // WHERE ONE FACE IS PAINTED: clear of the surface it covers. Outwards, and
        // for a room's volume inwards, because its faces lie in those of the walls.
        // False when it is painted where it is and may flicker. Revit's own curved
        // face is copied only when it is a whole piece of a cylinder - its area
        // says so - and not one with an opening in it, which the copy would cover.
        Func<Face, bool, List<Tuple<Face, Transform>>, bool> standOff = (face, inwards, into) =>
        {
            var box = face.GetBoundingBox();
            var normal = face.ComputeNormal((box.Min + box.Max) * 0.5);
            var side = inwards ? -1.0 : 1.0;
            if (face is PlanarFace)
            {
                into.Add(Tuple.Create(face, Transform.CreateTranslation(normal * (side * clearOf))));
                return true;
            }

            var round = face as CylindricalFace;
            if (round != null)
            {
                try
                {
                    var turn = box.Max.U - box.Min.U;
                    Func<double, double, XYZ> at = (u, v) => round.Evaluate(
                        new UV(box.Min.U + u * turn, box.Min.V + v * (box.Max.V - box.Min.V)));
                    var axis = round.Axis.Normalize();
                    var along = at(0, 1) - at(0, 0);
                    var length = along.GetLength();
                    var centre = round.Origin + axis * (at(0, 0) - round.Origin).DotProduct(axis);
                    var radius = (at(0, 0) - centre).GetLength();
                    var whole = Math.Abs(along.DotProduct(axis)) > 0.99999 * length
                        && Math.Abs(round.Area - radius * turn * length) < 0.01 * round.Area;

                    var middle = at(0.5, 0.5);
                    var fromAxis = middle - (round.Origin + axis * (middle - round.Origin).DotProduct(axis));
                    var larger = radius + side * clearOf * (normal.DotProduct(fromAxis) > 0 ? 1.0 : -1.0);
                    if (whole && larger > clearOf)
                    {
                        Func<double, XYZ> rim = u => centre + (at(u, 0) - centre) * (larger / radius);
                        var profile = new List<Curve>();
                        if (turn > 2 * Math.PI - 1e-6)
                        {
                            profile.Add(Arc.Create(rim(0), rim(0.5), rim(0.25)));
                            profile.Add(Arc.Create(rim(0.5), rim(0), rim(0.75)));
                        }
                        else
                        {
                            profile.Add(Arc.Create(rim(0), rim(1), rim(0.5)));
                            profile.Add(Line.CreateBound(rim(1), rim(0)));
                        }
                        var made = GeometryCreationUtilities.CreateExtrusionGeometry(
                            new List<CurveLoop> { CurveLoop.Create(profile) }, along.Normalize(), length);
                        foreach (Face copy in made.Faces)
                            if (copy is CylindricalFace) into.Add(Tuple.Create(copy, Transform.Identity));
                        if (into.Count > 0) return true;
                    }
                }
                catch (Exception) { into.Clear(); }
            }

            into.Add(Tuple.Create(face, Transform.Identity));
            return false;
        };

        try
        {
            // A manager somebody else made may want more than one number at each point.
            var each = Math.Max(1, manager.NumberOfMeasurements);
            int schemaIndex;
            if (!registeredAs.TryGetValue(legendName, out schemaIndex))
            {
                var schema = new AnalysisResultSchema(schemaName, madeBy);
                if (schemaUnit.Length > 0) schema.SetUnits(new List<string> { schemaUnit }, new List<double> { 1.0 });
                schemaIndex = manager.RegisterResult(schema);
            }

            // NOTHING READ BEFORE THIS LINE IS PAINTED: it is dead now. The
            // calculator keeps the volumes it worked out, so it starts again too.
            if (calculator != null) calculator.Dispose();
            calculator = null;
            foreach (var element in paintable)
            {
                var number = numbers[element.Id];
                var reading = new ValueAtPoint(Enumerable.Repeat(number, each).ToList());
                var onOne = 0;
                var flickers = false;
                foreach (var solid in solidsOf(element, false))
                    foreach (Face face in solid.Faces)
                    {
                        // Clear of the surface first; where Revit will not take that,
                        // where the face is.
                        var done = false;
                        foreach (var standingOff in new[] { true, false })
                        {
                            var mine = new List<int>();
                            try
                            {
                                var pieces = new List<Tuple<Face, Transform>>();
                                var clear = false;
                                if (standingOff) clear = standOff(face, element is SpatialElement, pieces);
                                else pieces.Add(Tuple.Create(face, Transform.Identity));
                                foreach (var piece in pieces)
                                {
                                    var primitive = manager.AddSpatialFieldPrimitive(piece.Item1, piece.Item2);
                                    mine.Add(primitive);
                                    added.Add(primitive);

                                    // Two corners of the face's own parameter space, both
                                    // carrying the element's value: a flat colour per face,
                                    // graded against every other element by the style.
                                    var box = piece.Item1.GetBoundingBox();
                                    manager.UpdateSpatialFieldPrimitive(primitive,
                                        new FieldDomainPointsByUV(new List<UV> { box.Min, box.Max }),
                                        new FieldValues(new List<ValueAtPoint> { reading, reading }), schemaIndex);
                                }
                                done = true;
                                if (!clear) flickers = true;
                                break;
                            }
                            catch (Exception)
                            {
                                foreach (var primitive in mine)
                                {
                                    try { manager.RemoveSpatialFieldPrimitive(primitive); added.Remove(primitive); }
                                    catch (Exception) { }
                                }
                            }
                        }
                        if (done) onOne++; else facesRefused++;
                    }
                if (onOne == 0) { noFaces.Add(element.Id); why[element.Id] = "Revit refused every one of its faces"; continue; }
                painted++;
                if (flickers) mayFlicker++;
                if (number < smallest) smallest = number;
                if (number > largest) largest = number;
            }

            if (painted == 0) refused = "Revit refused every face of every element, so nothing was painted.";
        }
        catch (Exception error)
        {
            painted = 0;
            refused = "Revit stopped while '" + legendName + "' was being painted: " + error.Message + " Nothing is painted.";
        }
        if (painted == 0) takeOut();

        if (painted > 0)
        {
            if (mayFlicker > 0)
                findings.Add("On " + mayFlicker + " element(s) a curved surface, such as a bend, is painted exactly where it is. "
                    + "The colour may flicker or show in stripes there.");
            if (view is ViewPlan || view is ViewSection)
                findings.Add("In a plan or a section only a face that looks at you shows its colour. An element the view cuts, "
                    + "such as a wall in a plan, may show none, and is counted as painted all the same.");
            if (why.Count > 0)
                findings.Add(why.Count + " element(s) left out: "
                    + string.Join("; ", why.Values.GroupBy(w => w).OrderByDescending(g => g.Count()).Take(4)
                        .Select(g => g.Count() + " - " + g.Key)) + ".");
            findings.Add("Revit keeps these colours outside its undo, so Undo may leave them in '" + view.Name
                + "'. earlierMap=clear takes them away.");
            allOneValue = largest - smallest <= 1e-9 * Math.Max(1.0, Math.Abs(largest));
            legend = legendName + ": " + written(smallest) + (allOneValue ? " on every one of " : " to " + written(largest) + " on ")
                + painted + " element(s)." + (allOneValue ? " Every value is the same, so it is all one colour."
                    : " Blue is the lowest and red the highest.")
                + (facesRefused > 0 ? " Revit refused " + facesRefused + " face(s) of theirs." : "");

            // AND THE STEP THAT MAKES IT VISIBLE. Without this the data is all
            // stored and the view shows nothing at all. VERSION 2 (2026-12-21): so
            // it is read back, and a view that did not take it - its template holds
            // the setting, most often - is said in `refused`. Version 1 passed over
            // it in silence and still gave `painted` as if the colours were showing.
            var styleTaken = false;
            var styleWhy = "";
            var styleName = styleNameOf(legendName);
            try
            {
                // RED IS THE HIGHEST, as everybody reads a heat map. Revit's own
                // default colours run the other way.
                var lowest = new Color(0, 0, 255);
                var highest = new Color(255, 0, 0);
                Func<Color, Color, bool> same = (one, two) => one != null && one.IsValid
                    && one.Red == two.Red && one.Green == two.Green && one.Blue == two.Blue;

                // A STYLE OF THAT NAME IS USED ONLY WHEN IT SHOWS THIS SCALE. One of
                // another kind, or with other colours, may be somebody's own: it is
                // left alone and the next free name is taken.
                var styleId = ElementId.InvalidElementId;
                for (var attempt = 1; attempt < 20; attempt++)
                {
                    styleName = styleNameOf(legendName) + (attempt == 1 ? "" : attempt == 2 ? styleEnding : styleEnding + " " + attempt);
                    styleId = AnalysisDisplayStyle.FindByName(doc, styleName);
                    var held = doc.GetElement(styleId) as AnalysisDisplayStyle;
                    if (held == null) { styleId = ElementId.InvalidElementId; break; }
                    var its = held.HasColoredSurfaceSettings() ? held.GetColorSettings() : null;
                    if (its != null && its.ColorSettingsType == AnalysisDisplayStyleColorSettingsType.GradientColor
                        && same(its.MinColor, lowest) && same(its.MaxColor, highest)) break;
                    styleId = ElementId.InvalidElementId;
                }
                if (styleId == ElementId.InvalidElementId)
                {
                    var surface = new AnalysisDisplayColoredSurfaceSettings();
                    var colours = new AnalysisDisplayColorSettings();
                    colours.ColorSettingsType = AnalysisDisplayStyleColorSettingsType.GradientColor;
                    colours.MinColor = lowest;
                    colours.MaxColor = highest;
                    colours.SetIntermediateColors(new List<AnalysisDisplayColorEntry>
                    {
                        new AnalysisDisplayColorEntry(new Color(0, 255, 255)),
                        new AnalysisDisplayColorEntry(new Color(0, 255, 0)),
                        new AnalysisDisplayColorEntry(new Color(255, 255, 0))
                    });
                    var style = AnalysisDisplayStyle.CreateAnalysisDisplayStyle(
                        doc, styleName, surface, colours, new AnalysisDisplayLegendSettings());
                    if (style != null) styleId = style.Id;
                }

                if (styleId != ElementId.InvalidElementId)
                {
                    var parameter = view.get_Parameter(BuiltInParameter.VIEW_ANALYSIS_DISPLAY_STYLE);
                    if (parameter == null)
                        styleWhy = "the view has no Analysis Display Style setting";
                    else
                    {
                        var before = doc.GetElement(parameter.AsElementId());
                        if (parameter.IsReadOnly)
                            styleWhy = "the view's Analysis Display Style is locked, usually by its view template";
                        else
                            parameter.Set(styleId);
                        styleTaken = styleId.Equals(parameter.AsElementId());
                        if (styleTaken && before != null && !before.Id.Equals(styleId))
                            earlierFound += (earlierFound.Length > 0 ? " " : "") + "The view's Analysis Display Style was '"
                                + before.Name + "' and is now '" + styleName + "'.";
                    }
                }
                else styleWhy = "no display style called '" + styleName + "' could be made";
            }
            catch (Exception error) { styleWhy = error.Message; }

            if (!styleTaken)
                refused = "The values were stored on " + painted + " element(s), but the view was not set to "
                    + "show them" + (styleWhy.Length > 0 ? " - " + styleWhy : "") + ". Set Analysis Display "
                    + "Style in the view's Properties to '" + styleName + "', or no colour and no legend appear.";
            else
            {
                var showing = true;
                try
                {
                    if (!manager.ResultsVisibleInView) manager.ResultsVisibleInView = true;
                    showing = manager.ResultsVisibleInView;
                }
                catch (Exception) { showing = false; }
                if (!showing)
                    refused = "The values were stored on " + painted + " element(s), but the view has its analysis results "
                        + "turned off and would not turn them on. Turn on Analysis Display in the view's Visibility/Graphics.";
            }
        }
    }

    if (calculator != null) calculator.Dispose();

    // ---- 6. every element that was not painted, and why ---------------------------

    foreach (var element in toPaint)
    {
        string reason;
        if (!why.TryGetValue(element.Id, out reason)) continue;
        if (!numbers.ContainsKey(element.Id)) noValue.Add(element.Id);
        if (leftOut.Count < 100)
            leftOut.Add(element.Id + " " + (element.Category == null ? "" : element.Category.Name + " ")
                + "'" + element.Name + "': " + reason);
    }
    if (why.Count > 100) leftOut.Add("... and " + (why.Count - 100) + " more. `noValue` and `noFaces` hold every one.");
}
