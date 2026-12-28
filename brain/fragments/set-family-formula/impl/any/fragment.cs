// NOT STANDALONE. Assumes `doc`, `parameterName` and `formula` are in scope;
// leaves `formulaNow`, `valueNow`, `formulaSet`, `cleared`, `notAFamily`,
// `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16) and does not open one.
//
// A FORMULA NEEDS A CURRENT TYPE. Revit refuses one in a family with no type
// ("There is no valid family type") - reported from an earlier family build -
// so that is checked first and named, rather than asked of Revit.
//
// A PARAMETER NAME IN QUOTES IS REFUSED HERE, with the reason. Revit's own
// refusal of `Height + "Neck Depth"` says only that the formula is invalid, and
// the fix - names are bare, spaces and all - was found by trying each name
// alone. Only the family's OWN parameter names are checked, so a text formula
// with quoted strings in it is left alone.
//
// THE ONE WRITE IS THE FORMULA, made inside a SubTransaction. A refusal from
// Revit is rolled back there and comes back through `refused` with Revit's
// words (version 3). What the family holds afterwards - the formula and the
// value it produced - is read back, never assumed.
//
// VERSION 2 (2026-11-23, row 5b-2001): THE VALUE IS READ BY ITS KIND.
// Version 1 read every value with `FamilyType.AsValueString`, which gave
// NOTHING for an Integer parameter - "Blade_Count" = rounddown(...) read back
// as "it gives ." while a flex read 5, 7, 12 and 25 blades. A whole number is
// now read as one, a Yes/No as Yes or No, a text as its text; a length, an
// angle or any other measured value as Revit shows it, as before. The current
// type holds an INSTANCE parameter's value too - its default for a new
// placement - so the same read serves both.
//
// VERSION 3 (2026-11-24): REVIT'S REFUSAL COMES BACK AS `refused`. Version 2
// threw it, so "Neck Top + 10 mm" on Neck Top itself - measured on Revit 2020
// - ended `fragment_threw` with the right words in the wrong place, which is
// how a crash looks. SetFormula and the regenerate now run in a SubTransaction
// that is rolled back on Revit's refusal, and the same words come back through
// `refused` and `findings`, nothing kept.
//
// VERSION 4 (2026-11-24, row 5b-2009): `formulaSet` COUNTS THE SET PATH.
// Setting a formula - the card's main job - could not be signed: its only
// count was `cleared`, false whenever a formula is set, and beside a count
// `accept` does not count the sentences `formulaNow` and `valueNow` (D-51).
// `formulaSet` is 1 when a formula was asked for, Revit took it, and the
// family READ BACK afterwards holds a formula on that parameter; 0 on a clear,
// a refusal or nothing to do. Nothing else changed.
//
// VERSION 6 (2026-12-26, issues #2155 and #2156): A YES/NO REVIT HAS NOT WORKED
// OUT AGAIN IS SAID, with what uses it, and A REFUSED size_lookup SAYS WHAT ITS
// COLUMN IS beside the parameter. What is set, and how, is unchanged.
//
// VERSION 7 (2026-12-27, issue #2157): SEVERAL FORMULAS IN ONE CALL, SO ONE UNDO.
// With no `parameterName`, `formula` is read as a list: "Neck Top = Height + Neck
// Depth; Neck Width = Width - 100 mm; Body Depth =" - a parameter, an equals sign
// and its formula, `;` between; nothing after the sign clears that one.
//   ALL OR NOTHING, as the issue asks: every name and every formula is looked at
// first, and one that Revit refuses takes the whole list back, named.
//   EACH ONE AFTER THE ONES IT USES, else in the order given, and one Revit refuses is
// tried again after the others, because a formula may only be taken once another has
// been changed. It ends when a round sets nothing more.
//   THEN WORKED OUT AGAIN. Revit works a formula out when it is set and not when what
// it uses gets a formula of its own: "LC = LD * 2" set before "LD = LA / 4" kept the
// old LD's value and was read back as right (Revit 2024, 2026-12-27, Group UH). So
// every formula that uses one set here - in the list, or in the family already - is
// cleared and set again, the same text, in the order they need, until two readings
// running agree. Never agreeing fails the call.
//   A LIST IS TWO OR MORE. One pair without a parameter's name is refused: with the
// name forgotten, the Yes/No formula "Count = 3" would read as a formula FOR Count.
// `formula` stays a value that must be given, so a call that leaves it out can
// never clear a formula. A call that names its parameter runs as version 6 did.
//
// VERSION 8 (2026-12-28, row 5b-2575): ONE FORMULA WORKS OUT WHAT USES IT TOO. Revit
// 2024: "LD = LA / 4" set alone gave LD 50, and LE, "LD + 1 mm", still read 11. The
// list's working-out is one piece now and both forms go through it; what was worked
// out again is told. It reads every type, where version 7 read the current one.

var findings = new List<string>();
var formulaNow = "";
var valueNow = "";
var cleared = false;
var formulaSet = 0;
var notAFamily = false;
string refused = null;

var wantedName = parameterName == null ? "" : parameterName.Trim();
var wantedFormula = formula == null ? "" : formula.Trim();

FamilyParameter target = null;
var nothingToDo = false;
var had = "";
var severalAsked = false;

// A TICK BOX IS FOUND BY WHAT IT IS - the version-safe check CREATE_SHEETS and
// SET_PARAMETER_VALUES_BY_ID make: SpecTypeId.Boolean.YesNo from 2022; null on
// 2020 and 2021, which answer through ParameterType instead.
var yesNoSpecs = typeof(Document).Assembly.GetType(typeof(Document).Namespace + ".SpecTypeId+Boolean");
var yesNoProperty = yesNoSpecs == null ? null : yesNoSpecs.GetProperty("YesNo",
    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
var yesNoSpec = yesNoProperty == null ? null : yesNoProperty.GetValue(null, null);

Func<FamilyParameter, bool> isYesNo = p =>
{
    if (p == null || p.StorageType != StorageType.Integer) return false;
    try
    {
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
        // Not known to be a tick box: read as the whole number it is stored as.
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

// ---- RUN WITHOUT REVIT: begin
// VERSION 6 (issue #2156): each size_lookup in a formula, as the table it names -
// a parameter's name, or a text in quotes - and the column it reads.
Func<string, List<string[]>> lookups = text =>
    System.Text.RegularExpressions.Regex.Matches(text ?? "", @"size_lookup\s*\(\s*(""[^""]*""|[^,;""]+?)\s*[,;]\s*""([^""]*)""",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase).Cast<System.Text.RegularExpressions.Match>()
        .Select(m => new[] { m.Groups[1].Value, m.Groups[2].Value }).ToList();

// What a refused lookup's column is, beside the parameter it was for. The two are
// called different only where that is certain; `alone` is a formula that is the
// lookup and nothing else, so the column's value is the parameter's.
Func<string, string, string, string, string, bool, string> columnSaid = (table, column, holds, parameter, wants, alone) =>
{
    var headers = new Dictionary<string, string> { { "number", "##NUMBER##GENERAL" }, { "length", "##LENGTH##MILLIMETERS" },
        { "angle", "##ANGLE##DEGREES" } };
    var said = " The column \"" + column + "\" of the size table \"" + table + "\" is "
        + (holds.Length == 0 ? "of no kind Revit names, as one headed ##OTHER## is" : "typed " + holds) + ", and \""
        + parameter + "\" is " + (wants.Length == 0 ? "of a kind not read" : "typed " + wants) + ".";
    if (alone && headers.ContainsKey(wants) && (holds.Length == 0 || holds == "string" || holds == "text" || headers.ContainsKey(holds))
        && holds != wants)
        said += " THEY DO NOT MATCH, the likely reason for the refusal: head the column \"" + column
            + headers[wants] + "\" in the CSV and import the table again.";
    return said;
};

// WHAT IS INSIDE QUOTES, letter by letter, the quotes with it; and whether one is
// still open at the end. A " straight after a digit, with no quote open, is an INCH
// MARK - 1' 6" - and opens nothing. One that closes an open quote always closes it,
// so "Length 2" ends where it looks as if it ends.
Func<string, Tuple<bool[], bool>> quotesIn = text =>
{
    var inside = new bool[text.Length];
    var open = false;
    for (var i = 0; i < text.Length; i++)
    {
        var mark = text[i] == '"' && (open || i == 0 || !char.IsDigit(text[i - 1]));
        inside[i] = open || mark;
        if (mark) open = !open;
    }
    return Tuple.Create(inside, open);
};

// WHICH OF `names` A FORMULA USES: written bare, whole, the longest that fits - "Neck
// Width" is not "Width".
Func<string, List<string>, List<string>> usedIn = (text, names) =>
{
    var inside = quotesIn(text).Item1;
    var longest = names.Where(n => n.Length > 0).OrderByDescending(n => n.Length).ToList();
    Func<int, bool> inWord = i => i >= 0 && i < text.Length && (char.IsLetterOrDigit(text[i]) || text[i] == '_');
    var used = new List<string>();
    for (var i = 0; i < text.Length; i++)
    {
        if (inside[i] || (inWord(i) && inWord(i - 1))) continue;
        var name = longest.FirstOrDefault(n => string.CompareOrdinal(text, i, n, 0, n.Length) == 0
            && !(inWord(i + n.Length - 1) && inWord(i + n.Length)));
        if (name == null) continue;
        if (!used.Contains(name)) used.Add(name);
        i += name.Length - 1;
    }
    return used;
};

// { parameter, formula } rows, as the places they are set in: each after the rows it
// uses, else as they stand. Rows that use one another in a ring keep their order.
Func<List<string[]>, List<string>, List<int>> setOrder = (rows, names) =>
{
    var needs = rows.Select(r => usedIn(r[1], names).Where(n => n != r[0]).ToList()).ToList();
    var left = Enumerable.Range(0, rows.Count).ToList();
    var order = new List<int>();
    while (left.Count > 0)
    {
        var free = left.Where(i => !left.Any(j => j != i && needs[i].Contains(rows[j][0]))).ToList();
        var next = free.Count > 0 ? free[0] : left[0];
        order.Add(next);
        left.Remove(next);
    }
    return order;
};

// WHAT MAY HOLD AN OLD VALUE once the formulas of `set` are in: every row that uses
// one of them, or uses a row that does, in the order they are worked out in.
Func<List<string>, List<string[]>, List<string>, List<string>> workedAgain = (set, rows, names) =>
{
    var moved = new HashSet<string>(set);
    var late = new HashSet<string>();
    for (var more = true; more; )
    {
        more = false;
        foreach (var row in rows)
            if (!late.Contains(row[0]) && usedIn(row[1], names).Any(n => n != row[0] && moved.Contains(n)))
            {
                late.Add(row[0]);
                moved.Add(row[0]);
                more = true;
            }
    }
    var again = rows.Where(r => late.Contains(r[0])).ToList();
    return setOrder(again, names).Select(i => again[i][0]).ToList();
};

// VERSION 7 (issue #2157): a list of formulas, as { parameter, formula } pairs in
// the order given. A `;` parts two pairs only outside brackets and quotes, because
// Revit takes one inside both. A pair's name is the longest of the family's own
// names it opens with, so a name that holds an equals sign is read whole; else it
// is what stands before the first equals sign. What cannot be read goes to
// `problems`, in words.
Func<string, List<string>, List<string>, List<string[]>> formulaPairs = (text, names, problems) =>
{
    var parts = new List<string>();
    var part = new System.Text.StringBuilder();
    var depth = 0;
    var whole = text ?? "";
    var quotes = quotesIn(whole);
    for (var i = 0; i < whole.Length; i++)
    {
        var c = whole[i];
        var quoted = quotes.Item1[i];
        if (!quoted && (c == '(' || c == '[')) depth++;
        else if (!quoted && (c == ')' || c == ']') && depth > 0) depth--;
        if (!quoted && depth == 0 && (c == ';' || c == '\n')) { parts.Add(part.ToString()); part.Clear(); }
        else part.Append(c);
    }
    parts.Add(part.ToString());
    if (quotes.Item2) problems.Add("a quote is opened and never closed");
    else if (depth > 0) problems.Add("a bracket is opened and never closed");
    var pairs = new List<string[]>();
    foreach (var one in parts.Select(p => p.Trim()).Where(p => p.Length > 0))
    {
        var name = names.Where(n => n.Length > 0 && one.StartsWith(n, StringComparison.Ordinal)
                && one.Substring(n.Length).TrimStart().StartsWith("=", StringComparison.Ordinal))
            .OrderByDescending(n => n.Length).FirstOrDefault();
        var at = name == null ? one.IndexOf('=') : one.IndexOf('=', name.Length);
        if (at <= 0) { problems.Add("\"" + one + "\" does not read as a parameter, an equals sign and its formula"); continue; }
        name = name ?? one.Substring(0, at).Trim();
        if (pairs.Any(p => p[0] == name)) problems.Add("\"" + name + "\" is given twice");
        pairs.Add(new[] { name, one.Substring(at + 1).Trim() });
    }
    return pairs;
};

// Each of `count` things tried in order, and one that is refused tried again after
// the others, until a round takes nothing more. `take` gives null when it took it,
// and the refusal when not. What is left comes back with its LAST refusal.
Func<int, Func<int, string>, Dictionary<int, string>> takeInRounds = (count, take) =>
{
    var left = Enumerable.Range(0, count).ToDictionary(i => i, i => "");
    var before = count + 1;
    while (left.Count > 0 && left.Count < before)
    {
        before = left.Count;
        foreach (var i in left.Keys.OrderBy(k => k).ToList())
        {
            var why = take(i);
            if (why == null) left.Remove(i);
            else left[i] = why;
        }
    }
    return left;
};
// ---- RUN WITHOUT REVIT: end

// WHAT THE PARAMETER HOLDS IN A TYPE, read by its kind. Empty only when the
// type holds no value for it at all.
Func<FamilyType, FamilyParameter, string> valueIn = (type, p) =>
{
    if (type == null || p == null || !type.HasValue(p)) return "";
    if (p.StorageType == StorageType.Integer)
    {
        var whole = type.AsInteger(p);
        if (!whole.HasValue) return "";
        if (isYesNo(p)) return whole.Value != 0 ? "Yes" : "No";
        return whole.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
    if (p.StorageType == StorageType.String) return type.AsString(p) ?? "";
    return type.AsValueString(p) ?? "";
};

// THE SAME AS IT IS STORED, to the last figure, to tell one reading from the next.
Func<FamilyType, FamilyParameter, string> exactIn = (type, p) =>
{
    if (type == null || p == null || !type.HasValue(p)) return "";
    if (p.StorageType == StorageType.Double)
    {
        var size = type.AsDouble(p);
        return size.HasValue ? size.Value.ToString("G12", System.Globalization.CultureInfo.InvariantCulture) : "";
    }
    if (p.StorageType != StorageType.ElementId) return valueIn(type, p);
    var id = type.AsElementId(p);
    return id == null ? "" : id.ToString();
};

// ---- WHAT ONE FORMULA AND A LIST OF THEM SHARE (version 7) ----
Func<string> noTypeSaid = () => "This family has no type yet, and a formula needs a current type to hold its "
    + "result - Revit refuses it with \"There is no valid family type\". Make the first type "
    + "with SET_FAMILY_TYPE_VALUES: typeName=<a name for the type, e.g. Standard> and in values at "
    + "least ONE row for a parameter that has no formula, e.g. \"Width=600\" (that card "
    + "refuses a call with no values, so the type cannot be made from a name alone) - then run "
    + "this again. NOTHING WAS CHANGED.";

// THE FAMILY'S OWN NAMES, IN QUOTES. The one mistake Revit's refusal does not
// explain.
Func<string, List<string>> namesInQuotes = text =>
{
    var quoted = new List<string>();
    foreach (FamilyParameter other in doc.FamilyManager.Parameters)
    {
        var name = other.Definition.Name;
        if (text.Contains("\"" + name + "\"") || text.Contains("'" + name + "'")) quoted.Add(name);
    }
    return quoted;
};

// THE ONE PLACE A FORMULA IS SET, always inside the caller's SubTransaction.
Action<FamilyParameter, string> setFormula = (p, text) =>
{
    doc.FamilyManager.SetFormula(p, text.Length == 0 ? null : text);
};

// VERSION 6 (issue #2156): a refused size_lookup is looked into - whether the
// family holds that table and that column, and what kind the column is. Read
// after the rollback, only to add to the words; what cannot be read is said to be
// so. It reads `wantedName` and `wantedFormula`.
Func<string> aboutLookups = () =>
{
    var fm = doc.FamilyManager;
    var said = "";
    foreach (var lookup in lookups(wantedFormula))
    {
        try
        {
            var table = lookup[0].Trim('"');
            if (!lookup[0].StartsWith("\""))
            {
                var naming = fm.get_Parameter(lookup[0]);
                if (naming == null || naming.StorageType != StorageType.String)
                {
                    said += " Its size table was not looked at: no Text parameter of this family is called \""
                        + lookup[0] + "\".";
                    continue;
                }
                table = fm.CurrentType.AsString(naming) ?? "";
            }
            var tables = FamilySizeTableManager.GetFamilySizeTableManager(doc, doc.OwnerFamily.Id);
            var names = tables == null ? new List<string>() : tables.GetAllSizeTableNames().ToList();
            var held = names.FirstOrDefault(n => string.Equals(n, table, StringComparison.OrdinalIgnoreCase));
            if (held == null)
            {
                said += " This family holds no size table called \"" + table + "\" - it holds "
                    + (names.Count == 0 ? "none" : string.Join(", ", names)) + ". WRITE_FAMILY_SIZE_TABLE imports one.";
                continue;
            }
            var sizes = tables.GetSizeTable(held);
            var columns = Enumerable.Range(0, sizes.NumberOfColumns).Select(i => sizes.GetColumnHeader(i)).ToList();
            var column = columns.FirstOrDefault(c => string.Equals(c.Name, lookup[1], StringComparison.OrdinalIgnoreCase));
            if (column == null)
                said += " The size table \"" + table + "\" has no column \"" + lookup[1] + "\" - it has "
                    + string.Join(", ", columns.Select(c => c.Name).Where(n => !string.IsNullOrEmpty(n))) + ".";
            else
                said += columnSaid(table, column.Name, kindWord(column, "GetSpecTypeId", "UnitType"), wantedName,
                    kindWord(fm.get_Parameter(wantedName).Definition, "GetDataType", "ParameterType"),
                    System.Text.RegularExpressions.Regex.IsMatch(wantedFormula, @"^\s*size_lookup\s*\([^()]*\)\s*$",
                        System.Text.RegularExpressions.RegexOptions.IgnoreCase));
        }
        catch (Exception)
        {
            said += " The size table and its column \"" + lookup[1] + "\" could not be read, so they were not checked.";
        }
    }
    return said;
};

// EVERY FORMULA THAT USES ONE SET HERE IS WORKED OUT AGAIN, and read twice, in every
// type: `listed` is what was set, `all` the caller's open step, taken back before
// anything is thrown, and `kept` the caller's last words. Gives what was worked out
// beside the ones set; one Revit would not take a second time goes to `notAgain`.
Func<List<string>, SubTransaction, List<string>, string, List<string>> workOutAgain = (listed, all, notAgain, kept) =>
{
    var fm = doc.FamilyManager;
    var own = fm.Parameters.Cast<FamilyParameter>().Where(p => p != null && p.Definition != null)
        .Select(p => p.Definition.Name ?? "").ToList();
    var formulas = fm.Parameters.Cast<FamilyParameter>()
        .Where(p => p != null && p.Definition != null && !string.IsNullOrEmpty(p.Formula))
        .Select(p => new[] { p.Definition.Name, p.Formula }).ToList();
    var again = workedAgain(listed, formulas, own);
    var watched = listed.Union(again).ToList();
    List<string> last = null;
    var agree = again.Count == 0;
    for (var pass = 0; !agree && pass < again.Count + 2; pass++)
    {
        foreach (var name in again.Except(notAgain).ToList())
        {
            var text = formulas.First(f => f[0] == name)[1];
            var step = new SubTransaction(doc);
            try
            {
                step.Start();
                // Cleared first: the same text given twice may be no change to Revit.
                setFormula(fm.get_Parameter(name), "");
                setFormula(fm.get_Parameter(name), text);
                step.Commit();
            }
            catch (Exception ex)
            {
                if (step.HasStarted() && !step.HasEnded()) step.RollBack();
                if (listed.Contains(name))
                {
                    all.RollBack();
                    throw new InvalidOperationException("Revit took \"" + text + "\" on \"" + name + "\" and would not take "
                        + "it again to work it out with the others in: " + ex.Message + " NOTHING from this call was kept.");
                }
                notAgain.Add(name);
            }
        }
        try { doc.Regenerate(); }
        catch (Exception ex)
        {
            all.RollBack();
            throw new InvalidOperationException("Revit could not rebuild the family once the formulas were worked out "
                + "together: " + ex.Message + kept);
        }
        var now = fm.Types.Cast<FamilyType>().SelectMany(t => watched.Select(n => exactIn(t, fm.get_Parameter(n)))).ToList();
        agree = last != null && now.SequenceEqual(last);
        last = now;
    }
    var changedText = formulas.Where(f => again.Contains(f[0]) && (fm.get_Parameter(f[0]).Formula ?? "") != f[1])
        .Select(f => f[0]).ToList();
    if (!agree || changedText.Count > 0)
    {
        all.RollBack();
        throw new InvalidOperationException((agree ? "The formula of " + string.Join(", ", changedText.Select(n => "\"" + n + "\""))
                + " did not come back as it was once worked out again."
            : "The values of these formulas changed at every reading, so none of them can be told: "
                + string.Join(", ", watched.Select(n => "\"" + n + "\"")) + ".") + kept);
    }
    return again.Where(n => !listed.Contains(n)).ToList();
};

// And how that is told. Nothing when nothing uses what was set.
Action<List<string>, List<string>> tellWorkedOut = (alsoAgain, notAgain) =>
{
    var fm = doc.FamilyManager;
    if (alsoAgain.Except(notAgain).Any())
        findings.Add("Also worked out again, because they use " + (severalAsked ? "one of these" : "it") + ", with their formulas as "
            + "they were: " + string.Join("  ||  ", alsoAgain.Except(notAgain).Select(n => "\"" + n + "\" gives "
                + valueIn(fm.CurrentType, fm.get_Parameter(n)))) + ".");
    if (notAgain.Count > 0)
        findings.Add("NOT WORKED OUT AGAIN: Revit would not take the formula of " + string.Join(", ", notAgain.Select(n => "\"" + n + "\""))
            + " a second time, so it was left as it was and may still show the value from before this call. Open Family Types and "
            + "press Apply, then look at it.");
};

if (!doc.IsFamilyDocument)
{
    notAFamily = true;
    refused = "The document in front is a project, not a family open in the Family Editor, so it has "
        + "no family formulas. Open the family first.";
}
else if (wantedName.Length == 0)
{
    // VERSION 7: a list, read below - or nothing at all, refused as before.
    if (wantedFormula.Length > 0) severalAsked = true;
    else refused = "No parameter was named, so no formula was set.";
}
else
{
    var fm = doc.FamilyManager;
    target = fm.get_Parameter(wantedName);

    if (target == null)
    {
        refused = "\"" + wantedName + "\" is not a parameter of this family, so no formula was set. "
            + "ADD_FAMILY_PARAMETERS makes one.";
    }
    else if (fm.CurrentType == null)
    {
        refused = noTypeSaid();
    }
    else if (!target.CanAssignFormula)
    {
        refused = "Revit does not allow a formula on \"" + wantedName + "\" - a reporting parameter, "
            + "or one of the category's own built-in fields that Revit keeps to itself.";
    }
    else if (wantedFormula.Length == 0 && string.IsNullOrEmpty(target.Formula))
    {
        nothingToDo = true;
        findings.Add("\"" + wantedName + "\" has no formula, so there was nothing to clear and nothing "
            + "changed.");
    }
    else
    {
        var quoted = namesInQuotes(wantedFormula);
        if (quoted.Count > 0)
        {
            refused = "The formula puts " + string.Join(", ", quoted.Select(n => "\"" + n + "\""))
                + " in quotes. Parameter names are written BARE in a Revit formula, spaces and all - "
                + "Height + Neck Depth, not Height + \"Neck Depth\" - and quoted, Revit rejects the "
                + "whole formula as invalid without saying why. Nothing changed.";
        }
    }
}

if (refused == null && !nothingToDo && target != null)
{
    had = target.Formula ?? "";

    // VERSION 3: REVIT'S REFUSAL IS A REFUSAL, NOT A THROW. The formula and
    // the regenerate run inside a SubTransaction; when Revit will not take the
    // formula - a loop through the parameter it sets, a name it cannot find - it
    // is rolled back and Revit's words come back through `refused`, so nothing
    // is kept and the call still ends normally.
    // VERSION 7: a formula Revit TOOK and could not rebuild the family with is a
    // throw. Its reference forbids reading the document after that, and the look
    // into the size tables below is a read.
    var trial = new SubTransaction(doc);
    var tookIt = false;
    try
    {
        trial.Start();
        setFormula(target, wantedFormula);
        tookIt = true;
        doc.Regenerate();
        trial.Commit();
    }
    catch (Exception ex)
    {
        try { if (trial.HasStarted() && !trial.HasEnded()) trial.RollBack(); } catch (Exception) { }
        if (tookIt)
            throw new InvalidOperationException("Revit took \"" + wantedFormula + "\" on \"" + wantedName + "\" and could not "
                + "rebuild the family with it: " + ex.Message + " NOTHING from this call was kept. Look at what that "
                + "parameter drives.");
        refused = "Revit refused the formula \"" + wantedFormula + "\" on \"" + wantedName + "\": "
            + ex.Message + " Names are written bare, spaces and all; a unit may follow a number (60 mm); "
            + "and a formula cannot use the parameter it sets, directly or through another." + aboutLookups()
            + " Nothing was kept.";
    }
}

// ---- VERSION 7 (issue #2157): SEVERAL FORMULAS. Kept in one block, so none of
// its lists leaves the script beside the answer.
if (severalAsked)
{
    var fm = doc.FamilyManager;
    var problems = new List<string>();
    var nothing = new List<string>();
    var own = fm.Parameters.Cast<FamilyParameter>().Where(p => p != null && p.Definition != null)
        .Select(p => p.Definition.Name ?? "").ToList();
    var pairs = formulaPairs(wantedFormula, own, problems);
    var work = new List<string[]>();

    if (pairs.Count == 0 || (pairs.Count == 1 && problems.Count == 0))
        refused = "No parameter was named, so no formula was set. For one formula give its parameterName. For "
            + "several leave parameterName out and give two or more in formula, a semicolon between: \"Neck Top = "
            + "Height + Neck Depth; Neck Width = Width - 100 mm\".";
    else if (fm.CurrentType == null) refused = noTypeSaid();
    else
    {
        // EVERY ONE IS LOOKED AT BEFORE ANY IS SET, and all that is wrong is said
        // at once.
        foreach (var pair in pairs)
        {
            var p = fm.get_Parameter(pair[0]);
            if (p == null)
                problems.Add("\"" + pair[0] + "\" is not a parameter of this family (ADD_FAMILY_PARAMETERS makes one)");
            else if (!p.CanAssignFormula)
                problems.Add("Revit does not allow a formula on \"" + pair[0] + "\" - a reporting parameter, or one of "
                    + "the category's own built-in fields");
            else if (namesInQuotes(pair[1]).Count > 0)
                problems.Add("the formula for \"" + pair[0] + "\" puts "
                    + string.Join(", ", namesInQuotes(pair[1]).Select(n => "\"" + n + "\""))
                    + " in quotes, and names are written BARE in a Revit formula, spaces and all");
            else if (pair[1].Length == 0 && string.IsNullOrEmpty(p.Formula)) nothing.Add("\"" + pair[0] + "\"");
            else work.Add(new[] { pair[0], pair[1], p.Formula ?? "" });
        }
        if (problems.Count > 0)
            refused = "None of the " + pairs.Count + " formulas was set, because the list is all or nothing: "
                + string.Join("; ", problems) + ".";
    }

    // Formulas already in the family that use one set here, and any that Revit would
    // not take a second time.
    var alsoAgain = new List<string>();
    var notAgain = new List<string>();
    if (refused == null && work.Count > 0)
    {
        // Set in the order they need one another, told in the order given.
        var order = setOrder(work, own);
        // ALL OR NOTHING: each formula in a step of its own inside one step that
        // holds them all. A refused one leaves only its own step; when any is still
        // refused after the last round the outer step goes back whole. A failure to
        // put that back is thrown, never swallowed: the call is then rolled back.
        var all = new SubTransaction(doc);
        all.Start();
        var left = takeInRounds(work.Count, i =>
        {
            var one = work[order[i]];
            var step = new SubTransaction(doc);
            var took = false;
            try
            {
                step.Start();
                setFormula(fm.get_Parameter(one[0]), one[1]);
                took = true;
                doc.Regenerate();
                step.Commit();
                return null;
            }
            catch (Exception ex)
            {
                // REVIT TOOK THE FORMULA AND COULD NOT REBUILD THE FAMILY WITH IT. Its
                // reference forbids reading or changing a document after that, so the
                // whole call stops here and nothing is tried again.
                if (step.HasStarted() && !step.HasEnded()) step.RollBack();
                if (took) all.RollBack();
                if (took)
                    throw new InvalidOperationException("Revit took \"" + one[1] + "\" on \"" + one[0] + "\" and could not "
                        + "rebuild the family with it: " + ex.Message + " NOTHING from this call was kept - the list is all or "
                        + "nothing. Look at what that parameter drives, or put this formula after the ones it needs.");
                return ex.Message;
            }
        });
        if (left.Count == 0)
        {
            alsoAgain = workOutAgain(work.Where(w => w[1].Length > 0).Select(w => w[0]).ToList(), all, notAgain,
                " NOTHING from this call was kept - the list is all or nothing.");
            all.Commit();
        }
        else
        {
            all.RollBack();
            refused = "None of the " + pairs.Count + " formulas was kept, because the list is all or nothing. Revit "
                + "refused " + left.Count + " of them, tried again after the others: ";
            foreach (var i in left.Keys.OrderBy(k => order[k]))
            {
                wantedName = work[order[i]][0];
                wantedFormula = work[order[i]][1];
                refused += "\"" + wantedFormula + "\" on \"" + wantedName + "\" - " + left[i] + aboutLookups() + "  ||  ";
            }
            wantedName = "";
            refused += "Names are written bare, spaces and all; a unit may follow a number (60 mm); and a formula "
                + "cannot use the parameter it sets, directly or through another.";
        }
    }

    // READ BACK, for every parameter of the list this family has - after a refusal
    // too, when it is what they still hold.
    var read = pairs.Select(p => fm.get_Parameter(p[0])).Where(p => p != null).ToList();
    formulaNow = string.Join("; ", read.Select(p => p.Definition.Name + " = " + (p.Formula ?? "")));
    valueNow = string.Join("; ", read.Select(p => p.Definition.Name + ": " + valueIn(fm.CurrentType, p)));

    if (refused == null)
    {
        var unread = new List<string>();
        var old = oldValues(fm, unread);
        var said = new List<string>();
        var clearedCount = 0;
        foreach (var one in work)
        {
            var p = fm.get_Parameter(one[0]);
            var now = p == null ? "" : p.Formula ?? "";
            var value = valueIn(fm.CurrentType, p);
            if (one[1].Length == 0)
            {
                if (now.Length == 0) clearedCount++;
                said.Add(now.Length == 0
                    ? "\"" + one[0] + "\" cleared of \"" + one[2] + "\", keeping " + (value.Length > 0 ? value : "no value")
                    : "\"" + one[0] + "\" was cleared and reads \"" + now + "\" afterwards - Revit did not keep that");
                continue;
            }
            if (now.Length > 0) formulaSet++;
            said.Add(now.Length == 0
                ? "\"" + one[0] + "\" was given \"" + one[1] + "\" and holds NO formula afterwards - Revit did not keep that"
                : "\"" + one[0] + "\" = " + now + ", gives " + (value.Length > 0 ? value : "no value Revit would show")
                  + ageOf(one[0], old) + (one[2].Length > 0 && one[2] != now ? ", in place of \"" + one[2] + "\"" : ""));
        }
        cleared = clearedCount > 0;
        if (work.Count > 0)
            findings.Add(formulaSet + " formula(s) set" + (clearedCount > 0 ? " and " + clearedCount + " cleared" : "")
                + ", read back in type \"" + fm.CurrentType.Name + "\": " + string.Join("  ||  ", said) + ".");
        tellWorkedOut(alsoAgain, notAgain);
        if (nothing.Count > 0)
            findings.Add("No formula to clear on " + string.Join(", ", nothing)
                + (work.Count == 0 ? ", so nothing changed." : "."));
        if (old.Count > 0) findings.Insert(0, string.Join("  ||  ", old.Select(o => o.Item2)));
        if (unread.Count > 0) findings.Add(unreadSaid(unread));
    }
}

if (refused == null && !nothingToDo && target != null)
{
    var fm = doc.FamilyManager;

    // VERSION 8 (row 5b-2575): WHAT USES IT IS WORKED OUT AGAIN, as a list does.
    // With nothing using it, nothing here is set again and nothing more is said. A
    // clear moves no value, so nothing is worked out after one.
    var alsoAgain = new List<string>();
    var notAgain = new List<string>();
    if (wantedFormula.Length > 0)
    {
        var all = new SubTransaction(doc);
        all.Start();
        alsoAgain = workOutAgain(new List<string> { target.Definition.Name }, all, notAgain, " NOTHING from this call was kept.");
        all.Commit();
    }

    // READ BACK - the formula the family holds and what it produced.
    var readBack = fm.get_Parameter(wantedName);
    formulaNow = readBack == null || readBack.Formula == null ? "" : readBack.Formula;
    valueNow = valueIn(fm.CurrentType, readBack);
    cleared = wantedFormula.Length == 0 && formulaNow.Length == 0;
    // FROM THE READ-BACK: a formula was asked for, and the family holds one
    // afterwards. The request alone never makes it 1.
    formulaSet = wantedFormula.Length > 0 && formulaNow.Length > 0 ? 1 : 0;

    // VERSION 6 (issue #2155): an old value is said, first, never put right here:
    // a formula nobody asked about is not this call's to set again.
    var unread = new List<string>();
    var old = oldValues(fm, unread);

    if (wantedFormula.Length == 0)
    {
        findings.Add(cleared
            ? "Cleared the formula \"" + had + "\" on \"" + wantedName + "\". It keeps the value the "
              + "formula last gave it - " + valueNow + " in type \"" + fm.CurrentType.Name + "\" - and "
              + "can be typed into again."
            : "The formula on \"" + wantedName + "\" was cleared and reads \"" + formulaNow
              + "\" afterwards. Revit did not keep the change.");
    }
    else
    {
        findings.Add("\"" + wantedName + "\" = " + formulaNow + ", read back from the family. In the "
            + "current type \"" + fm.CurrentType.Name + "\" it gives "
            + (valueNow.Length > 0 ? valueNow : "no value Revit would show") + ageOf(wantedName, old) + "."
            + (had.Length > 0 ? " It replaced the formula \"" + had + "\"." : ""));

        if (!string.Equals(formulaNow.Replace(" ", ""), wantedFormula.Replace(" ", ""),
                           StringComparison.OrdinalIgnoreCase))
            findings.Add("Revit holds the formula as \"" + formulaNow + "\", not exactly as it was "
                + "typed. That is Revit tidying it; the value above is what it gives.");
    }
    tellWorkedOut(alsoAgain, notAgain);

    // One finding, however many: a list is cut short in an answer.
    if (old.Count > 0) findings.Insert(0, string.Join("  ||  ", old.Select(o => o.Item2)));
    if (unread.Count > 0) findings.Add(unreadSaid(unread));
}

// ON A REFUSAL, what the parameter HAS is still the answer: its formula and
// the value it gives are read from the family, so an empty `formulaNow` always
// means "no formula" and never "nothing was looked at".
// After Revit's own refusal (version 3) that is read AFTER the rollback, and
// the parameter is found again by name rather than trusted from before it.
if (refused != null && target != null)
{
    var holdingParameter = doc.FamilyManager.get_Parameter(wantedName) ?? target;
    formulaNow = holdingParameter.Formula ?? "";
    var holding = doc.FamilyManager.CurrentType;
    if (holding != null) valueNow = valueIn(holding, holdingParameter);
}

if (refused != null) findings.Add(refused);
