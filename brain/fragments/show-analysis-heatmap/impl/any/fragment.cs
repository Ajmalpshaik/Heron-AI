// NOT STANDALONE. Assumes `doc`, `view`, `elements`, `parameterName`, `values`,
// `velocity`, `weights`, `measurementName` and `earlierMap` are in scope, and
// leaves `painted`, `cleared`, `allOneValue`, `noFaces`, `noValue`, `legend`,
// `leftOut`, `earlierFound` and `refused` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// VERSION 3: WHERE THE NUMBER COMES FROM IS ONE OF FOUR, NEVER TWO. A named
// parameter, read here; or a map an earlier tool handed on, by the name that
// tool leaves it under (`values`, `velocity`, `weights`). The add-in binds a map
// nobody handed on to null.
//
// EVERYTHING IS READ AND EVERY REFUSAL IS MADE BEFORE THE VIEW IS TOUCHED. The
// analysis data is kept beside the model rather than in it, so what is left
// half done may not come back with Undo.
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

int painted = 0;
int cleared = 0;
bool allOneValue = false;
var noFaces = new List<ElementId>();
var noValue = new List<ElementId>();
string legend = "";
var leftOut = new List<string>();
string earlierFound = "";
string refused = "";

{
    var byName = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static;
    var plain = System.Globalization.CultureInfo.InvariantCulture;
    var wantedParameter = (parameterName ?? "").Trim();
    var legendName = (measurementName ?? "").Trim();
    var earlier = (earlierMap ?? "").Trim().ToLowerInvariant();
    if (earlier.Length == 0) earlier = "keep";
    const string madeBy = "Heat map made by Heron AI";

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
    var foreignNames = new HashSet<string>();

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
                if (schema.Description == madeBy) { own.Add(schema.Name); registeredAs[schema.Name] = id; }
                else { foreign.Add(schema.Name); foreignNames.Add(schema.Name); }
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
            if (used != null && usedStyles.Contains(used.Name) && !setting.IsReadOnly)
                setting.Set(ElementId.InvalidElementId);
            earlierFound = "Cleared from '" + view.Name + "': " + quoted(own) + ".";
        }
    }

    // ---- 3. the number of each element ------------------------------------------

    var numbers = new Dictionary<ElementId, double>();
    var why = new Dictionary<ElementId, string>();
    var toPaint = new List<Element>();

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

                IList<Parameter> found = new List<Parameter>();
                foreach (var source in new[] { element, type })
                {
                    if (source == null) continue;
                    try { found = source.GetParameters(wantedParameter); } catch (Exception) { }
                    if (found.Count > 0) break;
                }
                if (found.Count == 0) { missing++; why[element.Id] = "has no parameter '" + wantedParameter + "'"; continue; }
                if (found.Count > 1)
                {
                    why[element.Id] = "NOT READ - " + found.Count + " of its parameters share that name";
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
                    var row = Enumerable.Range(0, b.Length + 1).ToArray();
                    for (var i = 1; i <= a.Length; i++)
                    {
                        var previous = row[0];
                        row[0] = i;
                        for (var j = 1; j <= b.Length; j++)
                        {
                            var kept = row[j];
                            row[j] = Math.Min(Math.Min(row[j] + 1, row[j - 1] + 1), previous + (a[i - 1] == b[j - 1] ? 0 : 1));
                            previous = kept;
                        }
                    }
                    return row[b.Length];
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
        if (refused.Length == 0 && foreignNames.Contains(legendName))
            refused = "'" + view.Name + "' already holds a result called '" + legendName + "' that Heron did not make. "
                + "Give another measurementName. Nothing was changed.";
    }

    // ---- 4. the faces of each element --------------------------------------------

    var facesOf = new List<Tuple<Element, List<Tuple<Face, bool>>>>();
    if (refused.Length == 0 && earlier != "clear")
    {
        var geometryOptions = new Options();
        geometryOptions.ComputeReferences = true;
        geometryOptions.IncludeNonVisibleObjects = false;
        geometryOptions.View = view;
        SpatialElementGeometryCalculator calculator = null;

        foreach (var element in toPaint)
        {
            if (!numbers.ContainsKey(element.Id)) continue;

            var hidden = false;
            try { hidden = element.IsHidden(view) || (element.Category != null && view.GetCategoryHidden(element.Category.Id)); }
            catch (Exception) { }

            var faces = new List<Tuple<Face, bool>>();       // true: the element's own face, false: a copy
            var solidsSeen = false;
            Action<Solid, bool> take = (solid, itsOwn) =>
            {
                var real = false;
                try { real = solid.Faces.Size > 0 && solid.Volume > 0; } catch (Exception) { }
                if (!real) return;
                solidsSeen = true;
                foreach (Face face in solid.Faces) faces.Add(Tuple.Create(face, itsOwn));
            };

            GeometryElement geometry = null;
            if (!hidden) { try { geometry = element.get_Geometry(geometryOptions); } catch (Exception) { } }
            if (geometry != null)
            {
                var pending = new Stack<Tuple<GeometryElement, bool>>();
                pending.Push(Tuple.Create(geometry, true));
                while (pending.Count > 0)
                {
                    var current = pending.Pop();
                    foreach (GeometryObject item in current.Item1)
                    {
                        var solid = item as Solid;
                        if (solid != null) { take(solid, current.Item2); continue; }
                        var nested = item as GeometryInstance;
                        if (nested != null)
                        {
                            try { pending.Push(Tuple.Create(nested.GetInstanceGeometry(), false)); } catch (Exception) { }
                        }
                    }
                }
            }

            // A ROOM OR A SPACE IS NOT DRAWN AS A SOLID in most views. Revit works
            // its volume out when it is asked.
            var spatial = element as SpatialElement;
            if (spatial != null && !solidsSeen && !hidden)
            {
                try
                {
                    if (calculator == null) calculator = new SpatialElementGeometryCalculator(doc);
                    if (SpatialElementGeometryCalculator.CanCalculateGeometry(spatial))
                        take(calculator.CalculateSpatialElementGeometry(spatial).GetGeometry(), false);
                }
                catch (Exception) { }
            }

            if (faces.Count > 0) { facesOf.Add(Tuple.Create(element, faces)); continue; }
            noFaces.Add(element.Id);
            why[element.Id] = hidden ? "it is hidden in this view"
                : spatial != null ? "Revit gives it no volume - it is not placed, not enclosed, or an area"
                : view.DetailLevel == ViewDetailLevel.Coarse
                    ? "this view draws it with no face to paint - at Coarse a pipe or a duct is a line, so set Medium or Fine"
                    : "this view draws it with no face to paint";
        }
        if (calculator != null) calculator.Dispose();

        if (facesOf.Count == 0)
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
            earlierFound = "Replaced in '" + view.Name + "': " + quoted(own) + ".";
        }
        else if (own.Count + foreign.Count > 0)
            earlierFound = "'" + view.Name + "' already held " + (own.Count + foreign.Count) + " analysis result(s), and they are "
                + "still there: " + quoted(own.Concat(foreign)) + ". An element in both carries both."
                + (own.Count > 0 && foreign.Count == 0 ? " earlierMap=replace takes the earlier one away first." : "");

        int schemaIndex;
        if (!registeredAs.TryGetValue(legendName, out schemaIndex))
        {
            schemaIndex = -1;
            try { schemaIndex = manager.RegisterResult(new AnalysisResultSchema(legendName, madeBy)); }
            catch (Exception error) { refused = "Revit would not take a result called '" + legendName + "': " + error.Message; }
        }

        // A manager somebody else made may want more than one number at each point.
        var each = Math.Max(1, manager.NumberOfMeasurements);
        double smallest = double.MaxValue, largest = double.MinValue;
        var facesRefused = 0;

        if (refused.Length == 0)
            foreach (var pair in facesOf)
            {
                var element = pair.Item1;
                var number = numbers[element.Id];
                var onOne = 0;
                foreach (var held in pair.Item2)
                {
                    var face = held.Item1;
                    var primitive = -1;
                    // REVIT'S OWN RULE: a face that is part of the model goes in by its
                    // reference, and Revit then hides the face it covers. By the face
                    // itself is for one that is not - a family's copy, a room's volume.
                    if (held.Item2 && face.Reference != null)
                    {
                        try { primitive = manager.AddSpatialFieldPrimitive(face.Reference); } catch (Exception) { }
                    }
                    try
                    {
                        if (primitive < 0) primitive = manager.AddSpatialFieldPrimitive(face, Transform.Identity);

                        // Two corners of the face's own parameter space, both
                        // carrying the element's value: a flat colour per face,
                        // graded against every other element by the style.
                        var box = face.GetBoundingBox();
                        var points = new List<UV> { box.Min, box.Max };
                        var readings = new List<ValueAtPoint>
                        {
                            new ValueAtPoint(Enumerable.Repeat(number, each).ToList()),
                            new ValueAtPoint(Enumerable.Repeat(number, each).ToList())
                        };
                        manager.UpdateSpatialFieldPrimitive(primitive, new FieldDomainPointsByUV(points),
                            new FieldValues(readings), schemaIndex);
                        onOne++;
                    }
                    catch (Exception)
                    {
                        facesRefused++;
                        if (primitive >= 0) { try { manager.RemoveSpatialFieldPrimitive(primitive); } catch (Exception) { } }
                    }
                }
                if (onOne == 0) { noFaces.Add(element.Id); why[element.Id] = "Revit refused every one of its faces"; continue; }
                painted++;
                if (number < smallest) smallest = number;
                if (number > largest) largest = number;
            }

        if (refused.Length == 0 && painted == 0)
            refused = "Revit refused every face of every element, so nothing was painted.";

        if (painted > 0)
        {
            allOneValue = largest - smallest <= 1e-9 * Math.Max(1.0, Math.Abs(largest));
            legend = legendName + ": " + written(smallest) + (allOneValue ? " on every one of " : " to " + written(largest) + " on ")
                + painted + " element(s)." + (allOneValue ? " Every value is the same, so it is all one colour." : "")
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
                var styleId = AnalysisDisplayStyle.FindByName(doc, styleName);
                var held = doc.GetElement(styleId) as AnalysisDisplayStyle;
                // The same name on a style of another kind shows no gradient.
                if (held != null && !held.HasColoredSurfaceSettings())
                {
                    styleName += " - Heron";
                    styleId = AnalysisDisplayStyle.FindByName(doc, styleName);
                }
                if (styleId == ElementId.InvalidElementId)
                {
                    var surface = new AnalysisDisplayColoredSurfaceSettings();
                    var colours = new AnalysisDisplayColorSettings();
                    colours.ColorSettingsType = AnalysisDisplayStyleColorSettingsType.GradientColor;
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
