// NOT STANDALONE. Assumes `doc` and `nameContains` are in scope; leaves
// `parameterCount`, `parameterList`, `materialParameters`, `currentTypeName`,
// `scanned`, `notAFamily` and `findings` behind.
//
// READ ONLY. Opens no transaction and needs none.
//
// IT ANSWERS "WHERE DOES THIS FAMILY GET ITS MATERIAL". A fitting family
// usually carries a MATERIAL PARAMETER and ties its geometry to that, so the
// project can drive it per type. Painting a material onto the geometry
// instead hard-codes it forever. Which of the two a family does is invisible
// from outside, so it is read before anything is changed.
//
// A FORMULA MEANS THE VALUE IS NOT YOURS TO SET. A parameter driven by a
// formula refuses a written value, and that refusal reads like a broken write
// rather than a fact about the parameter - so the formula is reported beside
// the value.
//
// DisplayUnitType IS DELIBERATELY NOT READ. It is the property that became
// ForgeTypeId at 2021, and touching it is what makes one implementation for
// every release impossible. Values cross as Revit's own strings instead.
//
// EVERY PARAMETER COMES BACK AS ONE STRING. A list is abbreviated to three
// entries before a reader sees it, and forty parameters then read as three.
//
// A YES/NO READS Yes OR No (version 2, FRAGMENT-ISSUES 5b-351). Revit's own
// string for a tick box is empty, so every Yes/No printed <blank> - measured
// 2026-10-06, Revit 2024: "Show M8 [Integer/instance] = <blank> (formula:
// and(Thread Size > 7.5 mm, ...))", and a visibility flag could not be read
// back at all. Where Revit's string is empty and the parameter IS a Yes/No,
// the stored whole number is read instead: 0 is No, anything else Yes. A
// tick box Revit holds no value for stays <blank> - what a Yes/No is, is asked
// of the parameter, never guessed from an empty string.
//
// EVERY OTHER WHOLE NUMBER READS ITS NUMBER (version 3, FRAGMENT-ISSUES
// 5b-1629). Version 2 kept Revit's empty string for a plain Integer, so
// "Count [Integer/type] = <blank>" was printed for a Count holding 1 -
// measured 2026-11-13, Revit 2024, beside Flag = Yes read right. Where the
// string is empty and the parameter stores a whole number, the stored number
// is printed; only one Revit holds no value for stays <blank>.
//
// A MATERIAL PARAMETER IS FOUND BY ITS KIND (version 4, 2026-12-21). Versions 1
// to 3 took any id parameter with "material" in its NAME, so a Material
// parameter called "Body Finish" was missed and the answer then said the family
// "does not take its material from a parameter" - which was false. The kind is
// asked the way the tick box below is; the name decides only where Revit gives
// no kind at all.
//
// A VALUE REVIT HAS NOT WORKED OUT AGAIN IS SAID (version 5, 2026-12-26, issue
// #2155), beside the value and in the findings. See THE OLD VALUE RULE.

// A TICK BOX IS FOUND BY WHAT IT IS - the library's version-safe check
// (SET_PARAMETER_VALUES_BY_ID, CREATE_SHEETS): SpecTypeId.Boolean.
// YesNo on 2022 and later; null on 2020 and 2021, which answer through
// ParameterType instead. Read by reflection, so one file serves every release
// and the unit property this fragment keeps away from is still never touched.
var yesNoSpecs = typeof(Document).Assembly.GetType(typeof(Document).Namespace + ".SpecTypeId+Boolean");
var yesNoProperty = yesNoSpecs == null ? null : yesNoSpecs.GetProperty("YesNo",
    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
var yesNoSpec = yesNoProperty == null ? null : yesNoProperty.GetValue(null, null);

var materialSpecs = typeof(Document).Assembly.GetType(typeof(Document).Namespace + ".SpecTypeId+Reference");
var materialProperty = materialSpecs == null ? null : materialSpecs.GetProperty("Material",
    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
var materialSpec = materialProperty == null ? null : materialProperty.GetValue(null, null);

// True or false where Revit gives the parameter's kind, null where it gives none.
Func<FamilyParameter, bool?> isMaterialKind = p =>
{
    try
    {
        var definition = p.Definition;
        var getDataType = definition.GetType().GetMethod("GetDataType", System.Type.EmptyTypes);
        if (getDataType != null && materialSpec != null)
        {
            var spec = getDataType.Invoke(definition, null);
            if (spec == null) return null;
            var nameEquals = spec.GetType().GetMethod("NameEquals", new[] { materialSpec.GetType() });
            return nameEquals != null
                ? (bool)nameEquals.Invoke(spec, new[] { materialSpec })
                : spec.Equals(materialSpec);
        }
        var parameterType = definition.GetType().GetProperty("ParameterType");
        var kind = parameterType == null ? null : parameterType.GetValue(definition, null);
        if (kind == null) return null;
        return kind.ToString() == "Material";
    }
    catch (Exception) { return null; }
};

Func<FamilyParameter, bool> isYesNo = p =>
{
    try
    {
        if (p == null || p.StorageType != StorageType.Integer) return false;
        var definition = p.Definition;
        if (definition == null) return false;
        var getDataType = definition.GetType().GetMethod("GetDataType", System.Type.EmptyTypes);
        if (getDataType != null && yesNoSpec != null)
        {
            var spec = getDataType.Invoke(definition, null);
            if (spec == null) return false;
            // NameEquals: a spec id carries its version - "...bool-1.0.0".
            var nameEquals = spec.GetType().GetMethod("NameEquals", new[] { yesNoSpec.GetType() });
            return nameEquals != null
                ? (bool)nameEquals.Invoke(spec, new[] { yesNoSpec })
                : spec.Equals(yesNoSpec);
        }
        var parameterType = definition.GetType().GetProperty("ParameterType");
        var kind = parameterType == null ? null : parameterType.GetValue(definition, null);
        return kind != null && kind.ToString() == "YesNo";
    }
    catch (Exception)
    {
        // Not known to be a tick box: it keeps Revit's own string, blank
        // included, which is what version 1 printed.
        return false;
    }
};

// ---- RUN WITHOUT REVIT: begin (tests/test_old_formula_values.py compiles the
// text between these markers, as it is, with no Revit type in it.)
// THE OLD VALUE RULE (issue #2155; the same text in SET_FAMILY_FORMULA and
// REPORT_FAMILY_PARAMETERS). Seen on Revit 2024: a Yes/No with the formula "Kit
// Number > 0.5" still read No after a formula had made Kit Number 1, and every
// formula using it was worked out from that No. Revit gives no sign of it, so
// the one shape that can be worked out here with certainty is: a parameter, <, >
// or =, and a plain number. Any other formula is left alone, never guessed at.
//
// What kind of value a parameter or a column holds, as one word - "number",
// "length", "integer" - or "" where Revit names none. From 2022 a kind is an id,
// "autodesk.spec.aec:length-2.0.0"; before it is a name, "Length" or "UT_Length".
Func<object, string, string, string> kindWord = (owner, method, property) =>
{
    try
    {
        object kind = null;
        var asks = owner.GetType().GetMethod(method, System.Type.EmptyTypes);
        if (asks != null) kind = asks.Invoke(owner, null);
        else
        {
            var holds = owner.GetType().GetProperty(property);
            kind = holds == null ? null : holds.GetValue(owner, null);
        }
        if (kind == null) return "";
        var id = kind.GetType().GetProperty("TypeId");
        var text = (id == null ? kind.ToString() : id.GetValue(kind, null) as string) ?? "";
        text = text.Substring(text.LastIndexOf(':') + 1).Split('-')[0];
        if (text.StartsWith("spec.")) text = text.Substring(5);
        if (text.StartsWith("UT_")) text = text.Substring(3);
        text = text.Replace("_", "").ToLowerInvariant();
        return text == "undefined" || text == "invalid" || text == "custom" ? "" : text == "int64" ? "integer"
            : text == "bool" || text == "yesno" ? "yes/no" : text;
    }
    catch (Exception) { return ""; }
};

// "Kit Number > 0.5" as its name, its sign and its number - or null.
Func<string, Tuple<string, string, double>> simpleTest = text =>
{
    var found = System.Text.RegularExpressions.Regex.Match(text ?? "", @"^\s*(.+?)\s*([<>=])\s*(-?\d+(?:\.\d+)?)\s*$");
    return !found.Success ? null : Tuple.Create(found.Groups[1].Value, found.Groups[2].Value,
        double.Parse(found.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture));
};

// What that test gives for a value - or null where it is too close to say, or
// asks whether a number that is not whole is equal to one.
Func<Tuple<string, string, double>, double, bool, bool?> testGives = (test, value, whole) =>
{
    if (test.Item2 == "=") return whole ? value == test.Item3 : (bool?)null;
    if (!whole && Math.Abs(value - test.Item3) < 1e-9) return null;
    return test.Item2 == ">" ? value > test.Item3 : value < test.Item3;
};

// Every parameter whose formula uses this one, itself or through another. Names
// are bare in a formula and may hold one another - "Is Kit" in "Is Kit Tall" - so
// the longest name that fits is the one read, and quoted text is none.
Func<string, Dictionary<string, string>, List<string>> whoUses = (name, formulas) =>
{
    var any = new System.Text.RegularExpressions.Regex(@"(?<!\w)(?:" + string.Join("|", formulas.Keys
        .OrderByDescending(k => k.Length).Select(System.Text.RegularExpressions.Regex.Escape)) + @")(?!\w)");
    var reads = formulas.ToDictionary(f => f.Key, f => new HashSet<string>(any.Matches(
            System.Text.RegularExpressions.Regex.Replace(f.Value ?? "", "\"[^\"]*\"", "\"\""))
        .Cast<System.Text.RegularExpressions.Match>().Select(m => m.Value)));
    var users = new List<string>();
    var ask = new Queue<string>(new[] { name });
    while (ask.Count > 0)
    {
        var next = ask.Dequeue();
        foreach (var other in formulas.Keys)
            if (other != name && !users.Contains(other) && reads[other].Contains(next)) { users.Add(other); ask.Enqueue(other); }
    }
    return users;
};

// What to put after a parameter's value: that it is old, that it may be, or nothing.
Func<string, List<Tuple<string, string, List<string>>>, string> ageOf = (name, old) =>
{
    if (old.Any(o => o.Item1 == name)) return " - OLD VALUE, see the findings";
    var from = old.Where(o => o.Item3.Contains(name)).Select(o => o.Item1).ToList();
    return from.Count > 0 ? " - MAY BE OLD, worked out from " + string.Join(", ", from) : "";
};

// Not looked at is not the same as nothing old, so it is said.
Func<List<string>, string> unreadSaid = unread =>
    "NOT CHECKED for an old value, because Revit would not give what the check needs: " + string.Join(", ", unread)
        + ". Look at them in Family Types.";
// ---- RUN WITHOUT REVIT: end

// Each Yes/No the current type holds the old answer of: its name, what is wrong
// in words, and the parameters worked out from it. One that could not be looked at
// goes into `unread`, and nothing here throws: a check never undoes what was asked.
Func<FamilyManager, List<string>, List<Tuple<string, string, List<string>>>> oldValues = (manager, unread) =>
{
    var old = new List<Tuple<string, string, List<string>>>();
    var byName = new Dictionary<string, FamilyParameter>();
    FamilyType type = null;
    try
    {
        type = manager.CurrentType;
        if (type == null) return old;
        foreach (FamilyParameter p in manager.Parameters)
            if (p != null && p.Definition != null && !string.IsNullOrEmpty(p.Definition.Name)) byName[p.Definition.Name] = p;
    }
    catch (Exception)
    {
        unread.Add("every Yes/No of this family");
        return old;
    }
    foreach (var entry in byName)
    {
        try
        {
            var test = string.IsNullOrEmpty(entry.Value.Formula) || !isYesNo(entry.Value) ? null
                : simpleTest(entry.Value.Formula);
            FamilyParameter driver;
            if (test == null || !byName.TryGetValue(test.Item1, out driver)) continue;
            // Only a plain Number or Integer: a length's number is in the units
            // the project shows, and which those are is not read here.
            var kind = kindWord(driver.Definition, "GetDataType", "ParameterType");
            if (kind.Length == 0) { unread.Add(entry.Key); continue; }
            var whole = driver.StorageType == StorageType.Integer && kind == "integer";
            if (!whole && !(driver.StorageType == StorageType.Double && kind == "number")) continue;
            var value = whole ? type.AsInteger(driver) : type.AsDouble(driver);
            var holds = type.AsInteger(entry.Value);
            if (!value.HasValue || !holds.HasValue) { unread.Add(entry.Key); continue; }
            var gives = testGives(test, value.Value, whole);
            if (!gives.HasValue || gives.Value == (holds.Value != 0)) continue;
            var users = whoUses(entry.Key, byName.ToDictionary(b => b.Key, b => b.Value.Formula));
            old.Add(Tuple.Create(entry.Key, "OLD VALUE: \"" + entry.Key + "\" still reads "
                + (holds.Value != 0 ? "Yes" : "No") + ", and its formula \"" + entry.Value.Formula + "\" gives "
                + (gives.Value ? "Yes" : "No") + " with \"" + test.Item1 + "\" at "
                + value.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) + ". Revit has not worked it "
                + "out again" + (users.Count > 0 ? ", so what uses it may be old too: " + string.Join(", ", users) : "")
                + ". In Family Types change one size, Apply, put it back and Apply; then read the values again.", users));
        }
        catch (Exception) { unread.Add(entry.Key); }
    }
    return old;
};

var findings = new List<string>();
var parameterCount = 0;
var scanned = 0;
var parameterList = "";
var materialParameters = "";
var currentTypeName = "";
var notAFamily = false;

var needle = (nameContains ?? "").Trim();
var rows = new List<string>();
var materialRows = new List<string>();

if (!doc.IsFamilyDocument)
{
    notAFamily = true;
    findings.Add("The document in front is a project, not a family being edited. Parameters "
        + "belong to the family - open the family for editing and run this again.");
}
else
{
    var manager = doc.FamilyManager;
    if (manager == null)
    {
        findings.Add("This family document has no family manager, which should not happen - "
            + "nothing could be read.");
    }
    else
    {
        FamilyType current = null;
        try { current = manager.CurrentType; }
        catch (Exception) { current = null; }

        // VALUES WITHOUT A TYPE BESIDE THEM ARE VALUES FROM NOWHERE. A family
        // holds one set of values per type, so which type is being read is
        // part of the answer.
        try { currentTypeName = current == null ? "" : current.Name; }
        catch (Exception) { currentTypeName = ""; }

        if (currentTypeName.Length == 0) currentTypeName = "<no current type>";

        var parameters = new List<FamilyParameter>();
        try
        {
            foreach (FamilyParameter parameter in manager.GetParameters())
                if (parameter != null) parameters.Add(parameter);
        }
        catch (Exception) { }

        scanned = parameters.Count;

        // VERSION 5 (issue #2155): the values Revit has not worked out again, over
        // every parameter - a name filter must not hide why a value is wrong.
        var unread = new List<string>();
        var old = oldValues(manager, unread);

        foreach (var parameter in parameters)
        {
            var name = "";
            try
            {
                if (parameter.Definition != null) name = parameter.Definition.Name;
            }
            catch (Exception) { }
            if (name == null || name.Length == 0) name = "<unnamed>";

            if (needle.Length > 0
                && name.IndexOf(needle, StringComparison.OrdinalIgnoreCase) < 0)
                continue;

            parameterCount++;

            var storage = "";
            try { storage = parameter.StorageType.ToString(); }
            catch (Exception) { storage = "?"; }

            var scope = "type";
            try { if (parameter.IsInstance) scope = "instance"; }
            catch (Exception) { }

            var formula = "";
            try { formula = parameter.Formula ?? ""; }
            catch (Exception) { }

            // REVIT'S OWN STRING, never a number re-derived here. See the
            // header - this is also what keeps DisplayUnitType out of it.
            var value = "";
            if (current != null)
            {
                try
                {
                    if (parameter.StorageType == StorageType.ElementId)
                    {
                        var id = current.AsElementId(parameter);
                        var referenced = id == null ? null : doc.GetElement(id);
                        value = referenced == null ? "<none>" : referenced.Name;
                    }
                    else if (parameter.StorageType == StorageType.String)
                    {
                        value = current.AsString(parameter) ?? "";
                    }
                    else
                    {
                        value = current.AsValueString(parameter) ?? "";

                        // A WHOLE NUMBER WHOSE STRING IS EMPTY: the stored
                        // number is read - a Yes/No as its tick (5b-351), any
                        // other whole number as itself (version 3, 5b-1629:
                        // "Count" holding 1 printed <blank>). One Revit holds
                        // no value for stays <blank>.
                        if (value.Length == 0 && parameter.StorageType == StorageType.Integer)
                        {
                            var stored = current.AsInteger(parameter);
                            if (stored.HasValue)
                                value = isYesNo(parameter)
                                    ? (stored.Value != 0 ? "Yes" : "No")
                                    : stored.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
                        }
                    }
                }
                catch (Exception) { value = "?"; }
            }

            rows.Add(string.Format("{0} [{1}/{2}] = {3}{4}{5}", name, storage, scope,
                value.Length == 0 ? "<blank>" : value,
                formula.Length == 0 ? "" : string.Format(" (formula: {0})", formula), ageOf(name, old)));

            // THE MATERIAL PARAMETERS, CALLED OUT. They are the usual reason
            // for asking, and finding them in a list of forty is the work.
            // By kind, whatever the parameter is called (version 4).
            var isMaterial = false;
            try
            {
                isMaterial = parameter.StorageType == StorageType.ElementId
                    && parameter.Definition != null
                    && (isMaterialKind(parameter)
                        ?? name.IndexOf("material", StringComparison.OrdinalIgnoreCase) >= 0);
            }
            catch (Exception) { }

            if (isMaterial)
            {
                materialRows.Add(string.Format("{0} [{1}] = {2}", name, scope,
                    value.Length == 0 ? "<blank>" : value));
            }
        }

        parameterList = string.Join("  ||  ", rows.ToArray());
        materialParameters = string.Join("  ||  ", materialRows.ToArray());

        // One finding, however many: a list is cut short in an answer.
        if (old.Count > 0) findings.Add(string.Join("  ||  ", old.Select(o => o.Item2)));

        if (materialRows.Count == 0)
        {
            findings.Add("NO material parameter was found. This family does not take its "
                + "material from a parameter - so either its geometry carries a material "
                + "directly, or it carries none at all and draws in the category's own.");
        }
        else
        {
            findings.Add(string.Format("{0} material parameter(s): {1}", materialRows.Count,
                materialParameters));
        }
        if (unread.Count > 0) findings.Add(unreadSaid(unread));
    }
}

findings.Insert(0, string.Format("{0}; {1} parameter(s) reported of {2}, values from type '{3}'",
    notAFamily ? "NOT a family document" : string.Format("family '{0}'", doc.Title),
    parameterCount, scanned, currentTypeName));
