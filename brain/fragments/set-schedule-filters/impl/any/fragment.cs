// NOT STANDALONE. Assumes `doc`, `elements`, `filterFieldName`, `filterValue`,
// `matchType`, `filterAction`, `ruleNumber` and `filterRules` are in scope;
// leaves `filtered`, `replacedRules`, `cannotFilterBy`, `notPresent`,
// `appliedRules`, `refused`, `rulesBefore`, `rulesAfter`, `alreadyThere` and
// `notes` behind.
//
// VERSION 5 (row 5b-2590) - A VALUE GOES IN AS THE KIND THE COLUMN HOLDS.
// Until then a new rule was always TEXT, so on Revit 2024 "Type equals Generic
// - 200mm" was refused, and no rule by type, level or number could be made. Now
// the column says what it holds and the value is turned into that:
//   AN ELEMENT (type, family, level, phase, material, system type) - by the NAME
//     the column shows, looked up among what the elements this schedule can list
//     hold there, then among the others of that kind. Exact first, capitals aside
//     second; none, or more than one, is refused with the names that are there.
//   A NUMBER - read by Revit's own parser in the unit the column shows, or in the
//     unit written ("900 mm", "10 L/s"), and handed over in internal units.
//   A WHOLE NUMBER, a yes/no, a workset or a listed word (a wall's Function).
//   TEXT, and any column whose kind cannot be told - text, exactly as before.
//
// WHY VERSION 2 REFUSED NUMBERS, AND WHAT ANSWERS IT. It feared a number that
// works on one release and is silently mis-scaled on another, because the units
// API breaks at Revit 2021. Fragments are now compiled with the release's own
// symbols (5b-181), so each release calls the units API it has, and the compiler
// checks both; the unit is the COLUMN's own and never guessed; what Revit cannot
// read as that quantity is refused; and the value is read back and shown by
// Revit with its unit, so a wrong scale stands in the reply.
//
// "EQUALS" ON A NUMBER. The same 900 mm reached two ways can differ in the last
// of 16 digits, and whether Revit's filter forgives that is NOT MEASURED. So a
// typed value within that noise of one the elements hold is written AS THEY HOLD
// IT - on the side that keeps the meaning, for the four that compare order. A
// value that only SHOWS the same (900.4 in a column of whole millimetres) is
// another number: `notes` counts those and names the two rules that catch them.
//
// A RULE THE SCHEDULE HAS ALREADY IS NOT ADDED AGAIN - `alreadyThere` names it.
// Text is the same only when the capitals are too: whether Revit's own text
// filter minds capitals is not measured, so the other is written, and said.
//
// `cannotFilterBy` AND `refused` ARE DIFFERENT SENTENCES, and separating them
// is the point of `refused`. The first is a finding ABOUT THE SCHEDULE - Revit
// will not filter on that field. The second is this fragment saying it could
// not use what it was handed, which is not a finding about anything and must
// not read as one. Section 3h.1 of docs/FRAGMENT-ISSUES.md, 2026-09-09.
//
// ASSUMES AN OPEN TRANSACTION and does not open one (Golden Rule 16).
//
// NOTHING IN THE MODEL IS TOUCHED. This changes which rows a table shows. The
// sentence it answers used to resolve to SET_ELEMENT_LEVEL, which moves ducts
// to another level - so it is worth saying plainly in the file itself.
//
// THE MATCH TYPE IS A STATED INPUT AND IS NOT GUESSED FROM THE VALUE. "Equals",
// "contains" and "begins with" produce different drawings from the same word,
// and inferring one is how a schedule silently includes Level 20 when somebody
// asked for Level 2. An unrecognised match type is REFUSED rather than
// defaulted - a wrong default here is invisible on screen.
//
// VERSION 2 - FOUR WAYS TO WRITE, ONE OF THEM VERSION 1's (row 5b-1290).
// `filterAction` left out is "replace": every rule the schedule had goes and
// the rule given takes their place, exactly as version 1 did, and what was
// there is reported before it goes. "change" alters ONE existing rule's value
// and/or match type and keeps every other rule; "add" puts a rule beside the
// existing ones; "remove" takes one rule out. `filterRules` gives several rules
// in one call. Found on 2026-10-21 on a real project: a duplicated schedule
// carried two rules - a type value and a level - and the modeller asked to
// change the value. Version 1 would have cleared both and written one, so the
// level rule would have gone with nothing on screen to say so.
//
// A RULE TO CHANGE OR REMOVE IS PICKED BY ITS FIELD, AND TWO RULES ON ONE FIELD
// ARE REFUSED WITHOUT A NUMBER. Picking the first of two is a guess, and a
// guessed rule is the wrong rows on a sheet that nobody re-reads. `ruleNumber`
// counts from 1 in the order the schedule holds its rules - the order
// REPORT_SCHEDULE_DEFINITION lists them in.
//
// A CHANGED VALUE IS WRITTEN IN THE KIND THE RULE ALREADY HOLDS - text, an
// element by its name, a whole number or a number with its unit - by the same
// look-up as a new rule (version 5; until then a number was refused).
//
// NOTHING IS WRITTEN UNTIL THE WHOLE NEW SET OF RULES IS KNOWN, AND A REFUSAL
// FROM REVIT PUTS THE OLD SET BACK. Version 1 cleared the rules and then added
// one; when Revit refused the one, the schedule was left with no rules at all,
// which reads as a filter that matched everything.
//
// READ FIRST, WRITE, READ BACK. `rulesBefore` is what the schedule filtered on
// before anything was written; `rulesAfter` and `appliedRules` are a second
// read of what it filters on now. Both are ONE line each, because a list is cut
// to three entries before anyone reads it.

// A SCHEDULE ON A SHEET IS A ScheduleSheetInstance, NOT A ViewSchedule, AND
// CLICKING IT IS THE ONLY WAY A PERSON CAN POINT AT ONE. The same fix and the
// same reason as REPORT_SCHEDULE_DEFINITION, where it was found on 2026-09-08:
// a schedule is a VIEW, a view cannot be selected as an element, opening one
// selects its ROWS, and nothing in this library provides a ViewSchedule to
// chain from. So a bare cast refuses the only input that could ever arrive.
//
// The placement carries the id of the schedule it draws, so it is resolved
// here rather than passed over.
Func<Element, ViewSchedule> scheduleBehind = candidate =>
{
    var direct = candidate as ViewSchedule;
    if (direct != null) return direct;

    var placed = candidate as ScheduleSheetInstance;
    if (placed == null) return null;

    // Guarded like everything else: a placement whose schedule was deleted
    // under it should cost one element, not the whole run.
    try { return doc.GetElement(placed.ScheduleId) as ViewSchedule; }
    catch { return null; }
};

var filtered = 0;
var replacedRules = new List<string>();
var cannotFilterBy = new List<string>();
var notPresent = new List<string>();
var appliedRules = new List<string>();
var refused = new List<string>();
var rulesBefore = "";
var rulesAfter = "";
var alreadyThere = new List<string>();
var notes = "";

var noteLines = new List<string>();
var beforeLines = new List<string>();
var afterLines = new List<string>();

var handed = 0;
var schedulesSeen = 0;
var requestUnusable = false;
var rulesLost = false;

// "keep" is what a left-out value or match type is bound as (the card's
// `absent:`), and "none" a left-out field or rule list.
Func<string, bool> leftOut = text =>
{
    var t = (text ?? "").Trim().ToLowerInvariant();
    return t == "keep" || t == "none";
};

// A match type, from the words a person uses. Unrecognised is a refusal, not a
// default - so this answers null for it.
Func<string, ScheduleFilterType?> matchFrom = said =>
{
    var w = (said ?? "").Trim().ToLowerInvariant();
    if (w == "equals" || w == "equal" || w == "is") return ScheduleFilterType.Equal;
    if (w == "notequals" || w == "not equals" || w == "is not" || w == "does not equal")
        return ScheduleFilterType.NotEqual;
    if (w == "contains") return ScheduleFilterType.Contains;
    if (w == "notcontains" || w == "does not contain") return ScheduleFilterType.NotContains;
    if (w == "beginswith" || w == "begins with" || w == "starts with")
        return ScheduleFilterType.BeginsWith;
    if (w == "notbeginswith" || w == "does not begin with") return ScheduleFilterType.NotBeginsWith;
    if (w == "endswith" || w == "ends with") return ScheduleFilterType.EndsWith;
    if (w == "notendswith" || w == "does not end with") return ScheduleFilterType.NotEndsWith;
    if (w == "hasvalue" || w == "has value" || w == "has a value" || w == "is filled")
        return ScheduleFilterType.HasValue;
    if (w == "hasnovalue" || w == "has no value" || w == "is blank")
        return ScheduleFilterType.HasNoValue;
    // VERSION 5: the four that compare order, longest words first by exact match.
    if (w == "is greater than or equal to" || w == "greater than or equal to" || w == "greaterthanorequal"
        || w == "at least" || w == "is at least" || w == ">=")
        return ScheduleFilterType.GreaterThanOrEqual;
    if (w == "is less than or equal to" || w == "less than or equal to" || w == "lessthanorequal"
        || w == "at most" || w == "is at most" || w == "<=")
        return ScheduleFilterType.LessThanOrEqual;
    if (w == "is greater than" || w == "greater than" || w == "greaterthan" || w == "more than"
        || w == "is more than" || w == ">")
        return ScheduleFilterType.GreaterThan;
    if (w == "is less than" || w == "less than" || w == "lessthan" || w == "<")
        return ScheduleFilterType.LessThan;
    return null;
};

// A match type in the words a person reads - the reverse of the above, and
// every member of the enum, because a rule this fragment does not WRITE can
// still be one it has to REPORT.
Func<ScheduleFilterType, string> matchWords = type =>
{
    switch (type)
    {
        case ScheduleFilterType.Equal: return "equals";
        case ScheduleFilterType.NotEqual: return "does not equal";
        case ScheduleFilterType.GreaterThan: return "is greater than";
        case ScheduleFilterType.GreaterThanOrEqual: return "is greater than or equal to";
        case ScheduleFilterType.LessThan: return "is less than";
        case ScheduleFilterType.LessThanOrEqual: return "is less than or equal to";
        case ScheduleFilterType.Contains: return "contains";
        case ScheduleFilterType.NotContains: return "does not contain";
        case ScheduleFilterType.BeginsWith: return "begins with";
        case ScheduleFilterType.NotBeginsWith: return "does not begin with";
        case ScheduleFilterType.EndsWith: return "ends with";
        case ScheduleFilterType.NotEndsWith: return "does not end with";
        case ScheduleFilterType.HasValue: return "has a value";
        case ScheduleFilterType.HasNoValue: return "has no value";
        case ScheduleFilterType.HasParameter: return "has the parameter";
        case ScheduleFilterType.IsAssociatedWithGlobalParameter: return "is associated with a global parameter";
        case ScheduleFilterType.IsNotAssociatedWithGlobalParameter: return "is not associated with a global parameter";
        default: return type.ToString();
    }
};

Func<ScheduleFilterType, bool> takesNoValue = type =>
    type == ScheduleFilterType.HasValue || type == ScheduleFilterType.HasNoValue;

Func<ScheduleFilterType, bool> comparesOrder = type =>
    type == ScheduleFilterType.GreaterThan || type == ScheduleFilterType.GreaterThanOrEqual
    || type == ScheduleFilterType.LessThan || type == ScheduleFilterType.LessThanOrEqual;

Func<ScheduleFilterType, bool> matchesText = type =>
    type == ScheduleFilterType.Contains || type == ScheduleFilterType.NotContains
    || type == ScheduleFilterType.BeginsWith || type == ScheduleFilterType.NotBeginsWith
    || type == ScheduleFilterType.EndsWith || type == ScheduleFilterType.NotEndsWith;

// The heading as it prints, and the field's own name beside it when somebody
// has renamed the heading - only one of them is on the drawing.
Func<ScheduleDefinition, ScheduleFieldId, string> fieldLabel = (definition, fieldId) =>
{
    ScheduleField field = null;
    try { field = definition.GetField(fieldId); } catch { field = null; }
    if (field == null) return "(a field no longer in the schedule)";
    var name = field.GetName();
    var heading = field.ColumnHeading;
    if (string.IsNullOrEmpty(heading) || string.Equals(heading, name, StringComparison.Ordinal))
        return name;
    return string.Format("{0} (field {1})", heading, name);
};

// ---- VERSION 5: what a column HOLDS, and a typed value turned into it. -----

var invariant = System.Globalization.CultureInfo.InvariantCulture;

Func<ScheduleField, BuiltInParameter, bool> isColumn = (field, builtIn) =>
{
    try { return field.ParameterId == new ElementId(builtIn); }
    catch (Exception) { return false; }
};

// The built-in parameter a column reads; null for a shared or project one. The
// ids are compared, never read as numbers - an id is 64-bit from Revit 2024.
Func<ScheduleField, BuiltInParameter?> builtInOf = field =>
{
    try
    {
        var id = field.ParameterId;
        if (id == null || id == ElementId.InvalidElementId) return null;
        foreach (BuiltInParameter builtIn in Enum.GetValues(typeof(BuiltInParameter)))
            if (new ElementId(builtIn) == id) return builtIn;
    }
    catch (Exception) { }
    return null;
};

Func<Definition, bool> isYesNo = holds =>
{
    try
    {
#if REVIT2020 || REVIT2021
        return holds != null && holds.ParameterType == ParameterType.YesNo;
#else
        return holds != null && holds.GetDataType() == SpecTypeId.Boolean.YesNo;
#endif
    }
    catch (Exception) { return false; }
};

// What the elements this schedule can list hold in one column: the kind (text,
// element, whole, yesno, number, unknown), and each value once with the words
// Revit shows for it. Read from the elements of the schedule's category, NOT from
// its rows - a rule already there hides rows, and the value asked for may be on
// one of them. Kept per column, because one call asks more than once.
var columnsRead = new Dictionary<Tuple<ElementId, ElementId, ScheduleFieldType>,
    Tuple<string, Dictionary<ElementId, string>, Dictionary<int, string>, List<double>>>();
Func<ScheduleDefinition, ScheduleField,
    Tuple<string, Dictionary<ElementId, string>, Dictionary<int, string>, List<double>>> columnOf = (definition, field) =>
{
    var key = Tuple.Create(definition.CategoryId, field.ParameterId, field.FieldType);
    if (columnsRead.ContainsKey(key)) return columnsRead[key];

    var kind = "unknown";
    var ids = new Dictionary<ElementId, string>();
    var wholes = new Dictionary<int, string>();
    var numbers = new List<double>();
    var seenNumbers = new HashSet<double>();
    var builtIn = builtInOf(field);
    Definition own = null;
    if (builtIn == null)
    {
        try
        {
            var asElement = doc.GetElement(field.ParameterId) as ParameterElement;
            own = asElement == null ? null : asElement.GetDefinition();
        }
        catch (Exception) { own = null; }
    }

    if (builtIn != null || own != null)
    {
        var samples = new List<Element>();
        try
        {
            switch (field.FieldType)
            {
                case ScheduleFieldType.Room:
                case ScheduleFieldType.FromRoom:
                case ScheduleFieldType.ToRoom:
                    samples.AddRange(new FilteredElementCollector(doc)
                        .OfCategory(BuiltInCategory.OST_Rooms).WhereElementIsNotElementType());
                    break;
                case ScheduleFieldType.Space:
                    samples.AddRange(new FilteredElementCollector(doc)
                        .OfCategory(BuiltInCategory.OST_MEPSpaces).WhereElementIsNotElementType());
                    break;
                case ScheduleFieldType.ProjectInfo:
                    samples.Add(doc.ProjectInformation);
                    break;
                case ScheduleFieldType.Material:
                case ScheduleFieldType.StructuralMaterial:
                    samples.AddRange(new FilteredElementCollector(doc).OfClass(typeof(Material)));
                    break;
                default:
                    var listed = new FilteredElementCollector(doc).WhereElementIsNotElementType();
                    if (definition.CategoryId != null && definition.CategoryId != ElementId.InvalidElementId)
                        listed = listed.OfCategoryId(definition.CategoryId);
                    samples.AddRange(listed);
                    break;
            }
        }
        catch (Exception) { }

        foreach (var sample in samples)
        {
            if (sample == null) continue;
            try
            {
                Parameter held = null;
                if (field.FieldType != ScheduleFieldType.ElementType)
                    held = builtIn != null ? sample.get_Parameter(builtIn.Value) : sample.get_Parameter(own);
                if (held == null)
                {
                    var typeId = sample.GetTypeId();
                    var type = typeId == null || typeId == ElementId.InvalidElementId
                        ? null : doc.GetElement(typeId);
                    if (type != null)
                        held = builtIn != null ? type.get_Parameter(builtIn.Value) : type.get_Parameter(own);
                }
                if (held == null) continue;

                if (held.StorageType == StorageType.String) kind = "text";
                else if (held.StorageType == StorageType.ElementId)
                {
                    kind = "element";
                    var id = held.AsElementId();
                    if (id == null || id == ElementId.InvalidElementId || ids.ContainsKey(id)) continue;
                    var words = held.AsValueString();
                    if (string.IsNullOrEmpty(words))
                    {
                        var target = doc.GetElement(id);
                        words = target == null ? "" : target.Name ?? "";
                    }
                    ids[id] = words;
                }
                else if (held.StorageType == StorageType.Integer)
                {
                    kind = isYesNo(held.Definition) ? "yesno" : "whole";
                    if (!held.HasValue || wholes.ContainsKey(held.AsInteger())) continue;
                    wholes[held.AsInteger()] = held.AsValueString() ?? "";
                }
                else if (held.StorageType == StorageType.Double)
                {
                    kind = "number";
                    if (held.HasValue && seenNumbers.Add(held.AsDouble())) numbers.Add(held.AsDouble());
                }
                if (kind == "text") break;
            }
            catch (Exception) { }
        }
    }

    // Nothing in the model holds it: Revit's own table says what a built-in one
    // stores, and a shared or project one says it is a yes/no.
    if (kind == "unknown" && builtIn != null)
    {
        try
        {
            var stores = doc.get_TypeOfStorage(builtIn.Value);
            kind = stores == StorageType.String ? "text" : stores == StorageType.ElementId ? "element"
                : stores == StorageType.Integer ? "whole" : stores == StorageType.Double ? "number" : "unknown";
        }
        catch (Exception) { kind = "unknown"; }
    }
    if (kind == "unknown" && isYesNo(own)) kind = "yesno";

    var read = Tuple.Create(kind, ids, wholes, numbers);
    columnsRead[key] = read;
    return read;
};

// Is this column a quantity with a unit? The column's own answer - empty, or
// undefined on Revit 2020 and 2021, means a plain number.
Func<ScheduleField, bool> hasUnit = field =>
{
#if REVIT2020 || REVIT2021
    return field.UnitType != UnitType.UT_Undefined;
#else
    var spec = field.GetSpecTypeId();
    return spec != null && !spec.Empty() && UnitUtils.IsMeasurableSpec(spec);
#endif
};

// How the column prints a number: its own format where it has one, else the
// project's for that quantity.
Func<ScheduleField, FormatOptions> formatOf = field =>
{
    FormatOptions own = null;
    try { own = field.GetFormatOptions(); } catch (Exception) { own = null; }
    if (own != null && !own.UseDefault) return own;
#if REVIT2020 || REVIT2021
    return doc.GetUnits().GetFormatOptions(field.UnitType);
#else
    return doc.GetUnits().GetFormatOptions(field.GetSpecTypeId());
#endif
};

// Typed text to Revit's internal number, by Revit's own parser - the method
// SET_FAMILY_TYPE_VALUES uses, with the column's unit in place of the project's.
// Null is "Revit does not read that as this quantity", and is refused: it is
// never taken as a bare number instead.
Func<ScheduleField, string, double?> parseNumber = (field, text) =>
{
    double parsed;
    try
    {
        if (hasUnit(field))
        {
            var reading = new ValueParsingOptions();
            reading.SetFormatOptions(formatOf(field));
#if REVIT2020 || REVIT2021
            if (UnitFormatUtils.TryParse(doc.GetUnits(), field.UnitType, text, reading, out parsed)) return parsed;
#else
            if (UnitFormatUtils.TryParse(doc.GetUnits(), field.GetSpecTypeId(), text, reading, out parsed)) return parsed;
#endif
            return null;
        }
    }
    catch (Exception) { return null; }
    if (double.TryParse(text, System.Globalization.NumberStyles.Float, invariant, out parsed)) return parsed;
    return null;
};

// A held number as the column prints it, or - `fully` - to a millionth. The unit
// is written out where the format prints none.
Func<ScheduleField, double, bool, string> printed = (field, value, fully) =>
{
    if (!hasUnit(field)) return value.ToString("R", invariant);
    var format = new FormatOptions(formatOf(field));
    format.UseDefault = false;
    if (fully)
    {
        try { format.Accuracy = 0.000001; } catch (Exception) { }
        try { format.SuppressTrailingZeros = true; } catch (Exception) { }
    }
    var options = new FormatValueOptions();
    options.SetFormatOptions(format);
#if REVIT2020 || REVIT2021
    var text = UnitFormatUtils.Format(doc.GetUnits(), field.UnitType, value, false, false, options);
    if (text.Length > 0 && char.IsDigit(text[text.Length - 1]))
        text += " " + LabelUtils.GetLabelFor(format.DisplayUnits).ToLowerInvariant();
#else
    var text = UnitFormatUtils.Format(doc.GetUnits(), field.GetSpecTypeId(), value, false, options);
    if (text.Length > 0 && char.IsDigit(text[text.Length - 1]))
        text += " " + LabelUtils.GetLabelForUnit(format.GetUnitTypeId()).ToLowerInvariant();
#endif
    return text;
};

Func<ScheduleField, double, string> numberWords = (field, value) =>
{
    try
    {
        var shown = printed(field, value, false);
        var held = printed(field, value, true);
        if (string.IsNullOrEmpty(held) || held == shown) return shown;
        return held + " (the column shows " + shown + ")";
    }
    catch (Exception)
    {
        return value.ToString(invariant) + " (Revit internal units, not converted)";
    }
};

// An element as this column shows it: the Family column shows a type's FAMILY,
// Family and Type shows both, every other column the name.
Func<ScheduleField, Element, string> nameIn = (field, target) =>
{
    var type = target as ElementType;
    if (type != null && isColumn(field, BuiltInParameter.ELEM_FAMILY_PARAM)) return type.FamilyName ?? "";
    if (type != null && isColumn(field, BuiltInParameter.ELEM_FAMILY_AND_TYPE_PARAM))
        return type.FamilyName + ": " + type.Name;
    return target.Name ?? "";
};

// The names worth offering for one that was not found: those that share a word
// with it, else the first of them all.
Func<string, IEnumerable<string>, string> nearNames = (said, names) =>
{
    var all = names.Where(n => !string.IsNullOrEmpty(n)).Distinct()
        .OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
    if (all.Count == 0) return "(none)";
    var words = said.Split(new[] { ' ', '-', '_', ':', ',' }, StringSplitOptions.RemoveEmptyEntries);
    var near = all.Where(n => words.Any(w => w.Length > 1
        && n.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0)).ToList();
    var offered = near.Count > 0 ? near : all;
    return string.Join(", ", offered.Take(20)) + (offered.Count > 20 ? ", ..." : "");
};

// The element a column's words mean. Item2 is why not, and Item3 whether that is
// an absence. `current` is what a rule being changed points at now, or null.
Func<ScheduleDefinition, ScheduleField, Element, string, Tuple<ElementId, string, bool>> elementCalled =
    (definition, field, current, said) =>
{
    var shown = new Dictionary<ElementId, string>(columnOf(definition, field).Item2);
    var typeColumn = isColumn(field, BuiltInParameter.ELEM_TYPE_PARAM)
        || isColumn(field, BuiltInParameter.ELEM_FAMILY_PARAM)
        || isColumn(field, BuiltInParameter.ELEM_FAMILY_AND_TYPE_PARAM);
    var familyColumn = isColumn(field, BuiltInParameter.ELEM_FAMILY_PARAM);

    // One of each kind held, to look up the others of that kind - a level with
    // nothing on it, a type nobody has placed.
    var patterns = new List<Element>();
    Action<Element> alsoKind = one =>
    {
        if (one == null) return;
        foreach (var had in patterns)
            if (had.GetType() == one.GetType() && (!(one is ElementType)
                || (had.Category == null ? null : had.Category.Id) == (one.Category == null ? null : one.Category.Id)))
                return;
        patterns.Add(one);
    };
    foreach (var id in shown.Keys.ToList()) alsoKind(doc.GetElement(id));
    alsoKind(current);

    var others = new List<Element>();
    foreach (var pattern in patterns)
    {
        try
        {
            foreach (var other in new FilteredElementCollector(doc).OfClass(pattern.GetType()))
                if (!(other is ElementType)
                    || (other.Category == null ? null : other.Category.Id)
                        == (pattern.Category == null ? null : pattern.Category.Id))
                    others.Add(other);
        }
        catch (Exception) { }
    }
    try
    {
        if (typeColumn && definition.CategoryId != null && definition.CategoryId != ElementId.InvalidElementId)
            others.AddRange(new FilteredElementCollector(doc).OfCategoryId(definition.CategoryId)
                .WhereElementIsElementType());
        else if (patterns.Count == 0)
        {
            var parameter = (builtInOf(field) ?? BuiltInParameter.INVALID).ToString();
            Type kind = parameter.Contains("LEVEL") || parameter.Contains("CONSTRAINT") ? typeof(Level)
                : parameter.Contains("PHASE") ? typeof(Phase)
                : parameter.Contains("MATERIAL") ? typeof(Material) : null;
            if (kind != null) others.AddRange(new FilteredElementCollector(doc).OfClass(kind));
        }
    }
    catch (Exception) { }
    foreach (var other in others)
        if (!shown.ContainsKey(other.Id)) shown[other.Id] = nameIn(field, other);

    var wanted = said.Trim();
    Func<ElementId, string> fullName = id =>
    {
        var type = doc.GetElement(id) as ElementType;
        return type == null ? shown[id] : type.FamilyName + ": " + type.Name;
    };
    Func<ElementId, string> plainName = id =>
    {
        var target = doc.GetElement(id);
        return target == null ? "" : target.Name ?? "";
    };
    var ways = new List<Func<ElementId, string>> { id => shown[id], fullName };
    if (!familyColumn) ways.Add(plainName);

    foreach (var way in ways)
        foreach (var compare in new[] { StringComparison.Ordinal, StringComparison.OrdinalIgnoreCase })
        {
            var found = shown.Keys.Where(id => string.Equals((way(id) ?? "").Trim(), wanted, compare)).ToList();
            if (found.Count == 0) continue;
            // The Family column holds ANY type of that family, so several types
            // showing one family are one answer.
            if (found.Count == 1 || familyColumn && found.Select(id => shown[id]).Distinct().Count() == 1)
                return Tuple.Create(found[0], (string)null, false);
            return Tuple.Create((ElementId)null, string.Format("{0} of them are called '{1}', so which was "
                + "meant cannot be told: {2}{3}", found.Count, wanted,
                string.Join(", ", found.Select(fullName).Take(20)),
                typeColumn ? ". Give it as family: type" : ""), false);
        }

    // What version 2 and 3 did for a rule being changed: any element of the same
    // class, whatever its category, when one alone has the name.
    if (current != null)
    {
        try
        {
            var named = new FilteredElementCollector(doc).OfClass(current.GetType())
                .Where(e => string.Equals((e.Name ?? "").Trim(), wanted, StringComparison.OrdinalIgnoreCase)).ToList();
            if (named.Count == 1) return Tuple.Create(named[0].Id, (string)null, false);
        }
        catch (Exception) { }
    }

    return Tuple.Create((ElementId)null, string.Format("nothing that column can hold is called '{0}'. {1}: {2}",
        wanted, shown.Count == 0 ? "This model has" : "There are", nearNames(wanted, shown.Values)), true);
};

// A whole number, from a number or from the word the column shows for it.
Func<ScheduleDefinition, ScheduleField, string, Tuple<int?, string>> wholeCalled = (definition, field, said) =>
{
    var column = columnOf(definition, field);
    var wanted = said.Trim();
    var words = new Dictionary<int, string>(column.Item3);
    if (isColumn(field, BuiltInParameter.ELEM_PARTITION_PARAM))
    {
        try
        {
            foreach (var workset in new FilteredWorksetCollector(doc).OfKind(WorksetKind.UserWorkset))
                words[workset.Id.IntegerValue] = workset.Name;
        }
        catch (Exception) { }
    }
    foreach (var compare in new[] { StringComparison.Ordinal, StringComparison.OrdinalIgnoreCase })
        foreach (var pair in words)
            if (pair.Value.Length > 0 && string.Equals(pair.Value.Trim(), wanted, compare))
                return Tuple.Create((int?)pair.Key, (string)null);

    var low = wanted.ToLowerInvariant();
    if (column.Item1 == "yesno" || words.Count == 0)
    {
        if (low == "yes" || low == "true" || low == "ticked" || low == "on") return Tuple.Create((int?)1, (string)null);
        if (low == "no" || low == "false" || low == "unticked" || low == "off") return Tuple.Create((int?)0, (string)null);
    }

    int typed;
    var isWhole = int.TryParse(wanted, System.Globalization.NumberStyles.AllowLeadingSign, invariant, out typed);
    if (column.Item1 == "yesno")
        return isWhole && (typed == 0 || typed == 1) ? Tuple.Create((int?)typed, (string)null)
            : Tuple.Create((int?)null, string.Format("it holds yes or no, and '{0}' is neither", wanted));

    // A column that shows WORDS for its whole numbers - a workset, a wall's
    // Function - is not given a number: the number behind a word is Revit's own.
    var worded = words.Where(pair => pair.Value.Length > 0 && pair.Value.Trim() != pair.Key.ToString(invariant))
        .Select(pair => pair.Value).ToList();
    if (worded.Count > 0)
        return Tuple.Create((int?)null, string.Format("nothing there reads '{0}'. It shows: {1}", wanted,
            nearNames(wanted, worded)));
    return isWhole ? Tuple.Create((int?)typed, (string)null)
        : Tuple.Create((int?)null, string.Format("it holds whole numbers, and '{0}' is not one", wanted));
};

// Two numbers that differ only in the last few of a double's sixteen digits.
Func<double, double, bool> sameNumber = (a, b) =>
    Math.Abs(a - b) <= 1e-9 * Math.Max(1.0, Math.Max(Math.Abs(a), Math.Abs(b)));

// Why this match type cannot be used on this column, or null. Asked before a
// value is looked at, so the reason is the column's and not the value's.
Func<ScheduleDefinition, ScheduleField, ScheduleFilterType, string> matchProblem = (definition, field, type) =>
{
    if (matchesText(type))
    {
        var canPart = true;
        try { canPart = definition.CanFilterBySubstring(field.FieldId); } catch (Exception) { canPart = true; }
        if (!canPart)
            return string.Format("it does not hold text, so '{0}' cannot be asked of it. Use equals or does "
                + "not equal", matchWords(type));
    }
    if (comparesOrder(type) && (isColumn(field, BuiltInParameter.ELEM_TYPE_PARAM)
        || isColumn(field, BuiltInParameter.ELEM_FAMILY_PARAM)
        || isColumn(field, BuiltInParameter.ELEM_FAMILY_AND_TYPE_PARAM)
        || isColumn(field, BuiltInParameter.ELEM_PARTITION_PARAM)))
        return string.Format("Revit allows only equals and does not equal on this column, not '{0}'",
            matchWords(type));
    return null;
};

// A typed value as a rule of the kind the column holds. Item2 is why not, Item3
// whether that is an absence. `old` is the rule being changed, or null: its own
// kind is kept. What a modeller should know goes into `toSay`.
Func<ScheduleDefinition, ScheduleFieldId, ScheduleFilterType, string, ScheduleFilter, List<string>,
    Tuple<ScheduleFilter, string, bool>> ruleFor = (definition, fieldId, type, said, old, toSay) =>
{
    var field = definition.GetField(fieldId);
    var where = fieldLabel(definition, fieldId);
    var why = matchProblem(definition, field, type);
    if (why != null) return Tuple.Create((ScheduleFilter)null, "'" + where + "' - " + why, false);

    string kind;
    if (old != null && old.IsStringValue) kind = "text";
    else if (old != null && old.IsElementIdValue) kind = "element";
    else if (old != null && old.IsDoubleValue) kind = "number";
    else if (old != null && old.IsIntegerValue) kind = "whole";
    else
    {
        try { kind = columnOf(definition, field).Item1; } catch (Exception) { kind = "unknown"; }
        try { if (kind == "unknown" && hasUnit(field)) kind = "number"; } catch (Exception) { }
    }

    // VERSION 6 (row 5b-2830): PART OF A NAME, on a column that holds a type, a level or
    // the like. Revit 2024 answers that the Type column can be asked for part of its
    // text, and then takes only a whole type; so version 5 looked the word up as a
    // name and said nothing is called that, which sent the modeller after the spelling.
    if (kind == "element" && matchesText(type))
    {
        var holds = new Dictionary<ElementId, string>();
        try { holds = columnOf(definition, field).Item2; } catch (Exception) { }
        return Tuple.Create((ScheduleFilter)null, string.Format("'{0}' - '{1}' is not possible on this column: Revit "
            + "filters it by the whole name, never by part of one. Use equals or does not equal with the whole name, or "
            + "has a value or has no value. {2}", where, matchWords(type),
            holds.Count == 0 ? "Nothing listed holds one now" : "It holds: " + nearNames(said, holds.Values)), false);
    }

    if (kind == "element")
    {
        Element current = null;
        if (old != null && old.IsElementIdValue)
            try { current = doc.GetElement(old.GetElementIdValue()); } catch (Exception) { current = null; }
        var called = elementCalled(definition, field, current, said);
        if (called.Item1 == null)
            return Tuple.Create((ScheduleFilter)null, "'" + where + "' - " + called.Item2, called.Item3);
        return Tuple.Create(new ScheduleFilter(fieldId, type, called.Item1), (string)null, false);
    }

    if (kind == "whole" || kind == "yesno")
    {
        var whole = wholeCalled(definition, field, said);
        if (whole.Item1 == null)
            return Tuple.Create((ScheduleFilter)null, "'" + where + "' - " + whole.Item2, false);
        return Tuple.Create(new ScheduleFilter(fieldId, type, whole.Item1.Value), (string)null, false);
    }

    if (kind == "number")
    {
        var parsed = parseNumber(field, said.Trim());
        if (parsed == null)
        {
            var example = "";
            try { example = " as " + printed(field, 1.0, false); } catch (Exception) { example = ""; }
            return Tuple.Create((ScheduleFilter)null, string.Format("'{0}' holds a number, and Revit does not "
                + "read '{1}' as one. Give the number in the unit the column shows, or with its unit - this "
                + "column writes one{2}", where, said.Trim(),
                example.Length == 0 ? " with its unit" : example), false);
        }
        var value = parsed.Value;
        var held = columnOf(definition, field).Item4;
        var same = held.Where(h => sameNumber(h, value)).ToList();
        if (same.Count > 0)
        {
            if (type == ScheduleFilterType.GreaterThanOrEqual || type == ScheduleFilterType.LessThan)
                value = Math.Min(value, same.Min());
            else if (type == ScheduleFilterType.GreaterThan || type == ScheduleFilterType.LessThanOrEqual)
                value = Math.Max(value, same.Max());
            else if (!same.Contains(value))
                value = same.OrderBy(h => Math.Abs(h - parsed.Value)).First();
        }
        if (type == ScheduleFilterType.Equal || type == ScheduleFilterType.NotEqual)
        {
            try
            {
                var shown = printed(field, value, false);
                var alike = held.Where(h => !sameNumber(h, value) && printed(field, h, false) == shown).ToList();
                if (alike.Count > 0)
                    toSay.Add(string.Format("'{0}': {1} other value(s) in the model also show as {2} but are not "
                        + "exactly that number ({3}), and '{4}' goes by the number, not by what shows. To take "
                        + "them in, use two rules, is greater than or equal to and is less than or equal to, a little either side",
                        where, alike.Count, shown,
                        string.Join(", ", alike.Take(3).Select(h => printed(field, h, true))), matchWords(type)));
                else if (type == ScheduleFilterType.Equal && held.Count > 0 && same.Count == 0)
                    toSay.Add(string.Format("'{0}': nothing in this model holds {1} there now, so this rule "
                        + "leaves no rows", where, numberWords(field, value)));
            }
            catch (Exception) { }
        }
        return Tuple.Create(new ScheduleFilter(fieldId, type, value), (string)null, false);
    }

    if (comparesOrder(type))
        toSay.Add(string.Format("'{0}' holds text, so '{1}' goes by the letters and not by the amount - as text, "
            + "10 comes before 9", where, matchWords(type)));
    return Tuple.Create(new ScheduleFilter(fieldId, type, said), (string)null, false);
};

// Two rules that say the same thing: one column, one match type, one value.
Func<ScheduleFilter, ScheduleFilter, bool> sameRule = (a, b) =>
{
    if (a.FieldId != b.FieldId || a.FilterType != b.FilterType) return false;
    if (a.IsNullValue || b.IsNullValue) return a.IsNullValue && b.IsNullValue;
    if (a.IsStringValue) return b.IsStringValue && a.GetStringValue() == b.GetStringValue();
    if (a.IsElementIdValue) return b.IsElementIdValue && a.GetElementIdValue() == b.GetElementIdValue();
    if (a.IsIntegerValue) return b.IsIntegerValue && a.GetIntegerValue() == b.GetIntegerValue();
    return a.IsDoubleValue && b.IsDoubleValue && sameNumber(a.GetDoubleValue(), b.GetDoubleValue());
};

// Revit's own sentence without the programmer's tail it puts on it.
Func<string, string> inPlainWords = message =>
{
    var text = message ?? "";
    foreach (var tail in new[] { "Parameter name:", "(Parameter '" })
    {
        var at = text.IndexOf(tail, StringComparison.Ordinal);
        if (at >= 0) text = text.Substring(0, at);
    }
    return text.Trim().TrimEnd('.');
};

// A rule as a person reads it. An element value is shown by its NAME - a Level
// rule holds the level's id, and the id means nothing to anyone.
Func<ScheduleDefinition, ScheduleFilter, string> describeRule = (definition, rule) =>
{
    ScheduleField field = null;
    try { field = definition.GetField(rule.FieldId); } catch { field = null; }

    string value;
    if (rule.IsNullValue) value = "";
    else if (rule.IsStringValue) value = " '" + rule.GetStringValue() + "'";
    else if (rule.IsElementIdValue)
    {
        Element target = null;
        try { target = doc.GetElement(rule.GetElementIdValue()); } catch { target = null; }
        value = target == null ? " (an element no longer here)"
            : " '" + (field == null ? target.Name : nameIn(field, target)) + "'";
    }
    else if (rule.IsIntegerValue)
    {
        // The word the column shows for it, where it shows one.
        var whole = rule.GetIntegerValue();
        var word = "";
        try
        {
            if (field != null && isColumn(field, BuiltInParameter.ELEM_PARTITION_PARAM))
            {
                foreach (var workset in new FilteredWorksetCollector(doc).OfKind(WorksetKind.UserWorkset))
                    if (workset.Id.IntegerValue == whole) word = workset.Name;
            }
            else if (field != null)
            {
                var column = columnOf(definition, field);
                if (column.Item3.ContainsKey(whole)) word = column.Item3[whole];
                if (word.Length == 0 && column.Item1 == "yesno") word = whole != 0 ? "Yes" : "No";
            }
        }
        catch (Exception) { word = ""; }
        value = word.Length == 0 || word == whole.ToString(invariant) ? " " + whole : " '" + word + "'";
    }
    else if (rule.IsDoubleValue)
        value = " " + (field == null
            ? rule.GetDoubleValue().ToString(invariant) + " (Revit internal units, not converted)"
            : numberWords(field, rule.GetDoubleValue()));
    else value = " (a kind of value this does not read)";

    return fieldLabel(definition, rule.FieldId) + " " + matchWords(rule.FilterType) + value;
};

Func<ScheduleDefinition, IList<ScheduleFilter>, string> describeAll = (definition, rules) =>
{
    if (rules.Count == 0) return "no filter rules";
    var parts = new List<string>();
    for (var i = 0; i < rules.Count; i++)
        parts.Add(string.Format("{0}. {1}", i + 1, describeRule(definition, rules[i])));
    return string.Join("; ", parts);
};

// A fresh copy of a rule, value and all, so the set put back after a refusal
// does not depend on what Revit did to the objects it was handed.
Func<ScheduleFilter, ScheduleFilter> copyOf = rule =>
{
    if (rule.IsStringValue) return new ScheduleFilter(rule.FieldId, rule.FilterType, rule.GetStringValue());
    if (rule.IsElementIdValue) return new ScheduleFilter(rule.FieldId, rule.FilterType, rule.GetElementIdValue());
    if (rule.IsIntegerValue) return new ScheduleFilter(rule.FieldId, rule.FilterType, rule.GetIntegerValue());
    if (rule.IsDoubleValue) return new ScheduleFilter(rule.FieldId, rule.FilterType, rule.GetDoubleValue());
    return new ScheduleFilter(rule.FieldId, rule.FilterType);
};

// A field by its name or its printed heading, ignoring case.
Func<ScheduleDefinition, string, ScheduleFieldId> fieldCalled = (definition, said) =>
{
    foreach (var fieldId in definition.GetFieldOrder())
    {
        var field = definition.GetField(fieldId);
        if (field == null) continue;
        if (string.Equals(field.GetName(), said, StringComparison.OrdinalIgnoreCase)
            || string.Equals(field.ColumnHeading, said, StringComparison.OrdinalIgnoreCase))
            return fieldId;
    }
    return null;
};

// ---- What was asked, read once, before any schedule is looked at. ----------

var action = (filterAction ?? "").Trim().ToLowerInvariant();
if (action == "" || action == "replace" || action == "set" || action == "keep") action = "replace";
else if (action == "change" || action == "edit" || action == "modify" || action == "update") action = "change";
else if (action == "add" || action == "append") action = "add";
else if (action == "remove" || action == "delete") action = "remove";
else
{
    requestUnusable = true;
    refused.Add(string.Format("'{0}' is not something this does to a schedule's filters, so NOTHING "
        + "WAS CHANGED. Use replace (every rule goes and the one given takes their place - what "
        + "happens when this is left out), change (one rule's value or match type, the rest kept), "
        + "add (a rule beside the others) or remove (one rule out)", filterAction));
}

// Each rule asked for, as three words: field, match type, value. "keep" in the
// second or third means the request did not give one.
var asks = new List<string[]>();
var rulesGiven = !leftOut(filterRules) && !string.IsNullOrEmpty((filterRules ?? "").Trim());
var fieldGiven = !leftOut(filterFieldName) && !string.IsNullOrEmpty((filterFieldName ?? "").Trim());

if (rulesGiven)
{
    if (fieldGiven)
    {
        requestUnusable = true;
        refused.Add("a column was named on its own AND a list of rules was given, so NOTHING WAS "
            + "CHANGED - which of the two was meant cannot be told. Give the rules in one or the "
            + "other");
    }
    foreach (var line in filterRules.Split(new[] { ';', '\n' }, StringSplitOptions.RemoveEmptyEntries))
    {
        if (string.IsNullOrEmpty(line.Trim())) continue;
        var parts = line.Split('|');
        var field = parts[0].Trim();
        var match = parts.Length > 1 && parts[1].Trim().Length > 0 ? parts[1].Trim() : "keep";
        // The value is everything after the second bar, so a value with a bar
        // in it survives.
        // A blank value keeps the rule's own when changing one, and is an empty
        // value when writing a new one.
        var value = parts.Length > 2 ? string.Join("|", parts, 2, parts.Length - 2).Trim() : "keep";
        if (value.Length == 0 && action == "change") value = "keep";
        asks.Add(new[] { field, match, value });
    }
    if (asks.Count == 0)
    {
        requestUnusable = true;
        refused.Add("the list of rules held no rule, so NOTHING WAS CHANGED. Write each as "
            + "column | match type | value, with a semicolon between rules");
    }
}
else
{
    // A blank match type is one not given; a blank VALUE is a value - version 1
    // was called with an empty one beside "has value".
    asks.Add(new[] { fieldGiven ? filterFieldName.Trim() : "",
        string.IsNullOrEmpty((matchType ?? "").Trim()) ? "keep" : matchType,
        filterValue ?? "keep" });
}

if (ruleNumber < 0)
{
    requestUnusable = true;
    refused.Add(string.Format("rule number {0} is not a rule - they count from 1, so NOTHING WAS "
        + "CHANGED", ruleNumber));
}
if (ruleNumber > 0 && (action == "replace" || action == "add"))
{
    requestUnusable = true;
    refused.Add(string.Format("a rule number picks a rule that is already there, to change or "
        + "remove it - it means nothing to {0}, so NOTHING WAS CHANGED", action));
}
if (ruleNumber > 0 && asks.Count > 1)
{
    requestUnusable = true;
    refused.Add("a rule number picks ONE rule, and several were given, so NOTHING WAS CHANGED. "
        + "Change or remove that one rule in a call of its own");
}

foreach (var ask in asks)
{
    if (requestUnusable) break;
    var wantsMatch = !leftOut(ask[1]);
    var match = wantsMatch ? matchFrom(ask[1]) : null;

    if (wantsMatch && match == null)
    {
        // A REFUSAL, not a finding. It was in `cannotFilterBy` until 2026-09-09,
        // where it made an unusable request look like something learnt about the
        // schedule - so a negative case could never come back empty.
        requestUnusable = true;
        refused.Add(string.Format("'{0}' is not a match type this fragment writes, so NOTHING WAS "
            + "FILTERED. Use one of: equals, does not equal, contains, does not contain, begins "
            + "with, does not begin with, ends with, does not end with, is greater than, is greater "
            + "than or equal to, is less than, is less than or equal to, has value, has no value. "
            + "Guessing one from the value is how a schedule quietly includes Level 20 when "
            + "somebody asked for Level 2", ask[1]));
        break;
    }

    if (ask[0].Length == 0 && !(ruleNumber > 0 && (action == "change" || action == "remove")))
    {
        requestUnusable = true;
        refused.Add("no column was named to filter on, so NOTHING WAS FILTERED. Name the field or "
            + "the heading as it prints"
            + (action == "change" || action == "remove" ? ", or the rule's number" : ""));
        break;
    }

    if (action == "replace" || action == "add")
    {
        if (!wantsMatch)
        {
            requestUnusable = true;
            refused.Add(string.Format("no match type was given for the rule on '{0}', so NOTHING "
                + "WAS FILTERED - there is no rule there yet whose match type could be kept. Say "
                + "equals, contains, begins with, has value or another", ask[0]));
            break;
        }
        if (!takesNoValue(match.Value) && leftOut(ask[2]))
        {
            requestUnusable = true;
            refused.Add(string.Format("no value was given for '{0} {1}', so NOTHING WAS FILTERED",
                ask[0], matchWords(match.Value)));
            break;
        }
    }

    if (action == "change" && !wantsMatch && leftOut(ask[2]))
    {
        requestUnusable = true;
        refused.Add(string.Format("neither a new value nor a new match type was given for the rule "
            + "on '{0}', so NOTHING WAS CHANGED", ask[0].Length == 0 ? "rule " + ruleNumber : ask[0]));
        break;
    }
}

// ---- Each schedule. --------------------------------------------------------

// A schedule handed in twice - itself and its placement on a sheet, or two
// placements - is filtered and counted once: action "add"
// wrote its rule a second time (2026-12-26, issue #2121).
var done = new HashSet<ElementId>();

foreach (var element in elements)
{
    if (requestUnusable) break;
    if (element == null) continue;
    handed++;

    var schedule = scheduleBehind(element);
    if (schedule == null) continue;
    schedulesSeen++;
    if (!done.Add(schedule.Id)) continue;

    ScheduleDefinition definition;
    try { definition = schedule.Definition; }
    catch (Exception) { continue; }

    var before = definition.GetFilters();
    beforeLines.Add(string.Format("'{0}': {1}", schedule.Name, describeAll(definition, before)));

    // The whole new set, built before anything is written. A reason not to
    // write lands in `problem`, and the schedule is left as it was.
    var wanted = new List<ScheduleFilter>();
    foreach (var rule in before) wanted.Add(copyOf(rule));
    var touched = new List<int>();
    var gone = new List<string>();
    string problem = null;
    var problemIsAbsence = false;
    var toSay = new List<string>();
    var hadAlready = new List<string>();

    if (action == "replace") wanted.Clear();

    foreach (var ask in asks)
    {
        if (problem != null) break;

        ScheduleFieldId fieldId = null;
        if (ask[0].Length > 0)
        {
            fieldId = fieldCalled(definition, ask[0]);
            if (ReferenceEquals(fieldId, null))
            {
                problem = string.Format("'{0}' on '{1}' - a schedule cannot filter on a field it "
                    + "does not carry. Add the column first", ask[0], schedule.Name);
                problemIsAbsence = true;
                break;
            }
        }

        var wantsMatch = !leftOut(ask[1]);
        var match = wantsMatch ? matchFrom(ask[1]) : null;

        if (action == "replace" || action == "add")
        {
            var type = match.Value;
            ScheduleFilter fresh;
            if (!takesNoValue(type))
            {
                var canFilter = false;
                try { canFilter = definition.CanFilterByValue(fieldId); } catch { canFilter = false; }
                if (!canFilter)
                {
                    problem = string.Format("'{0}' on '{1}' - Revit does not allow filtering this "
                        + "field by a value", fieldLabel(definition, fieldId), schedule.Name);
                    break;
                }
                var made = ruleFor(definition, fieldId, type, ask[2], null, toSay);
                if (made.Item1 == null)
                {
                    problem = string.Format("'{0}': {1}", schedule.Name, made.Item2);
                    problemIsAbsence = made.Item3;
                    break;
                }
                fresh = made.Item1;
            }
            else
            {
                var canPresence = false;
                try { canPresence = definition.CanFilterByValuePresence(fieldId); } catch { canPresence = false; }
                if (!canPresence)
                {
                    problem = string.Format("'{0}' on '{1}' - Revit does not allow a has-a-value "
                        + "or has-no-value rule on this field", fieldLabel(definition, fieldId),
                        schedule.Name);
                    break;
                }
                fresh = new ScheduleFilter(fieldId, type);
            }

            // A rule it has already - or one given twice in this call - is not
            // written a second time: it hides nothing more, and Revit keeps both.
            var twin = wanted.FindIndex(rule => sameRule(rule, fresh));
            if (twin >= 0)
            {
                hadAlready.Add(string.Format("'{0}' {1}, so it was not added again: rule {2}, {3}", schedule.Name,
                    twin < before.Count && action == "add" ? "has this rule already" : "was given this rule twice",
                    twin + 1, describeRule(definition, wanted[twin])));
                continue;
            }
            wanted.Add(fresh);
            touched.Add(wanted.Count - 1);
            continue;
        }

        // change and remove: find the ONE rule meant.
        var at = -1;
        if (ruleNumber > 0)
        {
            if (ruleNumber > wanted.Count)
            {
                problem = string.Format("'{0}' has {1} filter rule(s), so there is no rule {2}",
                    schedule.Name, wanted.Count, ruleNumber);
                problemIsAbsence = true;
                break;
            }
            at = ruleNumber - 1;
            if (!ReferenceEquals(fieldId, null) && wanted[at].FieldId != fieldId)
            {
                problem = string.Format("rule {0} on '{1}' is on {2}, not on '{3}' - the number "
                    + "and the column disagree, so neither was trusted", ruleNumber, schedule.Name,
                    fieldLabel(definition, wanted[at].FieldId), ask[0]);
                break;
            }
        }
        else
        {
            var onField = new List<int>();
            for (var i = 0; i < wanted.Count; i++)
                if (wanted[i].FieldId == fieldId) onField.Add(i);
            if (onField.Count == 0)
            {
                problem = string.Format("no filter rule on '{0}' uses '{1}' - it is a column there, "
                    + "but nothing filters on it. Use add to put a rule on it", schedule.Name,
                    fieldLabel(definition, fieldId));
                problemIsAbsence = true;
                break;
            }
            if (onField.Count > 1)
            {
                problem = string.Format("{0} filter rules on '{1}' use '{2}' - rules {3} - so which "
                    + "one was meant cannot be told. Say which with its rule number",
                    onField.Count, schedule.Name, fieldLabel(definition, fieldId),
                    string.Join(" and ", onField.Select(i => (i + 1).ToString())));
                break;
            }
            at = onField[0];
        }

        if (touched.Contains(at))
        {
            problem = string.Format("rule {0} on '{1}' was asked to change twice in one call",
                at + 1, schedule.Name);
            break;
        }
        touched.Add(at);

        var old = wanted[at];
        if (action == "remove")
        {
            gone.Add(string.Format("'{0}' rule {1}: {2}", schedule.Name, at + 1, describeRule(definition, old)));
            continue;
        }

        // change.
        if (old.FilterType == ScheduleFilterType.HasParameter
            || old.FilterType == ScheduleFilterType.IsAssociatedWithGlobalParameter
            || old.FilterType == ScheduleFilterType.IsNotAssociatedWithGlobalParameter)
        {
            problem = string.Format("rule {0} on '{1}' ({2}) is a kind of rule this does not "
                + "write. Change it in Revit's schedule Properties, Filter tab", at + 1,
                schedule.Name, describeRule(definition, old));
            break;
        }

        var newType = wantsMatch ? match.Value : old.FilterType;
        ScheduleFilter changed;

        if (takesNoValue(newType))
        {
            var canPresence = false;
            try { canPresence = definition.CanFilterByValuePresence(old.FieldId); } catch { canPresence = false; }
            if (!canPresence)
            {
                problem = string.Format("'{0}' on '{1}' - Revit does not allow a has-a-value or "
                    + "has-no-value rule on this field", fieldLabel(definition, old.FieldId), schedule.Name);
                break;
            }
            changed = new ScheduleFilter(old.FieldId, newType);
        }
        else if (leftOut(ask[2]))
        {
            // The value kept, whatever its kind - only the match type moves.
            if (old.IsNullValue)
            {
                problem = string.Format("rule {0} on '{1}' ({2}) holds no value to keep, and "
                    + "'{3}' needs one - give the value", at + 1, schedule.Name,
                    describeRule(definition, old), matchWords(newType));
                break;
            }
            changed = copyOf(old);
            changed.FilterType = newType;
            var cannot = matchProblem(definition, definition.GetField(old.FieldId), newType);
            if (cannot != null)
            {
                problem = string.Format("rule {0} on '{1}' ({2}) - {3}", at + 1, schedule.Name,
                    describeRule(definition, old), cannot);
                break;
            }
        }
        else
        {
            // A new value, of the kind the rule holds now (version 5: one path
            // for text, an element's name, a whole number and a number).
            var canFilter = false;
            try { canFilter = definition.CanFilterByValue(old.FieldId); } catch { canFilter = false; }
            if (!canFilter && !old.IsElementIdValue)
            {
                problem = string.Format("'{0}' on '{1}' - Revit does not allow filtering this field "
                    + "by a value", fieldLabel(definition, old.FieldId), schedule.Name);
                break;
            }
            var made = ruleFor(definition, old.FieldId, newType, ask[2], old, toSay);
            if (made.Item1 == null)
            {
                problem = string.Format("rule {0} on '{1}': {2}", at + 1, schedule.Name, made.Item2);
                problemIsAbsence = made.Item3;
                break;
            }
            changed = made.Item1;
        }

        gone.Add(string.Format("'{0}' rule {1} was: {2}", schedule.Name, at + 1, describeRule(definition, old)));
        wanted[at] = changed;
    }

    // VERSION 5: what Revit would refuse in its own words, said first in plain
    // ones. Asked after the column and the value, so an earlier reason stands.
    if (problem == null && action != "remove")
    {
        var filters = true;
        try { filters = definition.CanFilter(); } catch (Exception) { filters = true; }
        if (!filters)
            problem = string.Format("'{0}' - Revit does not filter this kind of schedule (a key or a "
                + "revision schedule)", schedule.Name);
        else if (wanted.Count > 8)
            problem = string.Format("'{0}' would have {1} filter rules, and a Revit schedule holds 8 at "
                + "most", schedule.Name, wanted.Count);
    }

    if (problem != null)
    {
        if (problemIsAbsence) notPresent.Add(problem);
        else cannotFilterBy.Add(problem);
        continue;
    }

    alreadyThere.AddRange(hadAlready);
    if (action == "add" && touched.Count == 0) continue;

    if (doc.IsWorkshared)
    {
        var owner = "";
        var taken = false;
        try
        {
            taken = WorksharingUtils.GetCheckoutStatus(doc, schedule.Id, out owner)
                == CheckoutStatus.OwnedByOtherUser;
        }
        catch (Exception) { taken = false; }
        if (taken)
        {
            refused.Add(string.Format("'{0}' is being edited by {1}, so its filters were left alone. Ask them "
                + "to relinquish it, then run this again", schedule.Name,
                string.IsNullOrEmpty(owner) ? "somebody else" : owner));
            continue;
        }
    }

    // A view template that holds the filters sets them again.
    try
    {
        var template = schedule.ViewTemplateId == ElementId.InvalidElementId
            ? null : doc.GetElement(schedule.ViewTemplateId) as View;
        if (template != null && !template.GetNonControlledTemplateParameterIds()
                .Contains(new ElementId(BuiltInParameter.SCHEDULE_FILTER_PARAM)))
            toSay.Add(string.Format("'{0}' takes its filters from the view template '{1}', which can put its own "
                + "back over these", schedule.Name, template.Name));
    }
    catch (Exception) { }

    if (action == "remove")
    {
        touched.Sort();
        for (var i = touched.Count - 1; i >= 0; i--) wanted.RemoveAt(touched[i]);
    }

    if (action == "replace")
    {
        for (var i = 0; i < before.Count; i++)
            gone.Add(string.Format("'{0}' rule {1}: {2}", schedule.Name, i + 1, describeRule(definition, before[i])));
    }

    // The old set, kept apart, so a refusal can put it back.
    var restore = new List<ScheduleFilter>();
    foreach (var rule in before) restore.Add(copyOf(rule));

    try
    {
        if (wanted.Count == 0) definition.ClearFilters();
        else definition.SetFilters(wanted);
    }
    catch (Exception ex)
    {
        // Which rule it was: the only one written, or - of several - the first
        // that Revit refuses on its own.
        string blamed = null;
        if (action != "remove")
            foreach (var i in touched)
            {
                if (touched.Count == 1) { blamed = describeRule(definition, wanted[i]); break; }
                try { definition.SetFilters(new List<ScheduleFilter> { copyOf(wanted[i]) }); }
                catch (Exception) { blamed = describeRule(definition, wanted[i]); break; }
            }

        var putBack = false;
        try
        {
            if (restore.Count == 0) definition.ClearFilters();
            else definition.SetFilters(restore);
            putBack = definition.GetFilterCount() == restore.Count;
        }
        catch (Exception) { putBack = false; }
        if (!putBack) rulesLost = true;

        cannotFilterBy.Add(string.Format("'{0}' - Revit refused {1}: {2}. {3}", schedule.Name,
            blamed == null ? "the rules" : "the rule " + blamed, inPlainWords(ex.Message), putBack
                ? "The rules it had were put back."
                : "THE RULES IT HAD COULD NOT BE PUT BACK - open its Filter tab before trusting it"));
        continue;
    }

    // Read back. What is reported is what a second read found.
    var after = definition.GetFilters();
    var same = after.Count == wanted.Count;
    for (var i = 0; same && i < after.Count; i++)
        same = after[i].FieldId == wanted[i].FieldId
            && after[i].FilterType == wanted[i].FilterType
            && describeRule(definition, after[i]) == describeRule(definition, wanted[i]);

    // A read back that differs is still a schedule that CHANGED, so what it
    // holds now goes into `rulesAfter` as well as into the reason.
    if (!same)
    {
        afterLines.Add(string.Format("'{0}': {1}", schedule.Name, describeAll(definition, after)));
        cannotFilterBy.Add(string.Format("'{0}' - {1} rule(s) were written and a read back finds "
            + "something else: {2}", schedule.Name, wanted.Count, describeAll(definition, after)));
        continue;
    }

    filtered++;
    noteLines.AddRange(toSay);
    replacedRules.AddRange(gone);
    afterLines.Add(string.Format("'{0}': {1}", schedule.Name, describeAll(definition, after)));

    if (action == "remove")
        appliedRules.Add(string.Format("'{0}': {1} rule(s) removed, {2} left", schedule.Name,
            touched.Count, after.Count));
    else
        foreach (var i in touched)
            appliedRules.Add(string.Format("'{0}' rule {1}: {2}", schedule.Name, i + 1,
                describeRule(definition, after[i])));
}

rulesBefore = string.Join("  ||  ", beforeLines);
rulesAfter = string.Join("  ||  ", afterLines);
notes = string.Join("  ||  ", noteLines.Distinct());

// Decided after the loop, and safe there: an element that is not a schedule
// `continue`s before anything is written.
if (!requestUnusable && handed > 0 && schedulesSeen == 0)
{
    refused.Add(string.Format(
        "not one of the {0} element(s) handed in is a schedule, so NOTHING WAS FILTERED. "
        + "A schedule is a VIEW and cannot be selected in the model; what CAN be "
        + "selected is a schedule PLACED ON A SHEET, which this now reads through to "
        + "the schedule behind it. Click the schedule on the sheet, or select the "
        + "category 'Schedule Graphics'",
        handed));
}

// VERSION 4 (row 5b-2571): a column the schedule has not got, and a field Revit
// will not filter on, gave their reason in lists of their own. With no schedule
// filtered and none left other than it was, they are the refusal.
if (filtered == 0 && refused.Count == 0 && afterLines.Count == 0 && !rulesLost)
{
    refused.AddRange(notPresent);
    refused.AddRange(cannotFilterBy);
}
