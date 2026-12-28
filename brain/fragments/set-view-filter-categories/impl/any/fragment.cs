// NOT STANDALONE. Assumes `doc`, `filterNames`, `categories`, `newName`,
// `parameterName` and `matchValue` are in scope; leaves `changed`, `readBack`,
// `alreadySet`, `leftOut`, `notFound` and `refused` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16) and does not open one.
//
// EDITS FILTERS THAT ALREADY EXIST - their categories, their name and their
// rule, any of the three, in one call - and never makes one. No view is
// touched: a filter that is on a view stays on it with its overrides, under
// its new name, and one that is on none stays on none.
//
// A BLANK KEEPS WHAT THE FILTER HAS (version 2, 2026-10-15). `categories`
// blank keeps its categories, `newName` blank keeps its name, `parameterName`
// and `matchValue` blank keep its rule. Version 1 took categories only and
// every older call still passes them, so it means exactly what it meant.
//
// THE CATEGORY LIST GIVEN IS THE WHOLE NEW LIST. A category the filter held
// and the list does not name is taken off; that is how "not Duct Systems" is
// said, and "add Grids" is said by giving the ones it has AND Grids.
//
// THE CATEGORIES ARE READ HERE, NOT BY THE ADD-IN, since version 2. The
// add-in's binder refuses a blank category list before a fragment runs, so a
// list that may be blank is typed as text and turned into categories here, in
// the binder's own order: the API name as typed (OST_DuctCurves), then the
// name Revit shows (Ducts, Railings - 5b-444), then the API name without its
// prefix (DuctCurves). One that is none of those stops the call, named, as
// the binder stopped it.
//
// A CATEGORY THE RULE CANNOT APPLY TO IS LEFT OUT, NAMED, AND THE REST ARE
// STILL SET - when categories are given. Unlike CREATE_VIEW_FILTERS_BY_RULE,
// which refuses the whole call: there, a category the modeller named is part
// of the filter being asked for; here, the modeller is correcting a list, and
// the owner's instruction was that one unusable category must not stop the
// others. Each category is asked twice - whether Revit lists every parameter
// the rule tests among what it may be filtered by, and then Revit's own
// acceptability test for the rule - and the survivors are tested together once
// more before anything is set.
//
// A NEW RULE WITH THE CATEGORIES KEPT MUST FIT EVERY ONE OF THEM. Leaving one
// out would take off a category nobody mentioned, so the filter is refused
// instead, naming the ones that cannot take it.
//
// A NEW NAME OR A NEW RULE IS ALL OR NOTHING. If any filter named cannot take
// what was asked, or any name is no rule-based filter here, NOTHING is changed
// - not the categories either. A name goes
// on one filter only, and one already used by another filter is refused by
// name; a name that differs from the filter's own only in capitals is a
// rename.
//
// VERSION 3 (2026-11-21, row 5b-1364 item 1, issue #950): "HAS NO VALUE" IS
// A RULE HERE TOO, as CREATE_VIEW_FILTER version 4 has made it since
// 2026-11-01. The value "has no value" - or "is blank", the same rule in
// plainer words - IS the operator, with nothing after it, and builds Revit's
// CreateHasNoValueParameterRule on the parameter: it catches the elements
// whose parameter holds no value. "has no value Level 1" is refused, and
// "equals has no value" matches those words. The read-back names such a rule
// "<parameter> has no value". Version 2 read "has no value" as text to match
// with equals, so the filter caught only an element whose value was those
// three words. Not run in Revit: NEEDS-CHECKING Group PE.
//
// VERSION 5 (2026-12-28, row 5b-3052): A PART OF A NAME NOTHING HAS TODAY, with
// contains, begins with or ends with on a type or the like, makes the rule and is said
// to catch nothing today; version 4 refused it. ONLY WHERE REVIT GOES BY A PART OF A
// NAME, asked with a name the parameter holds. On a wall's Base Constraint it does not
// (Revit 2024), and the rule is refused. As CREATE_VIEW_FILTER version 8 has it.
//
// VERSION 4 (2026-12-28, row 5b-2921): THE NEW RULE FOLLOWS WHAT THE PARAMETER
// HOLDS, as CREATE_VIEW_FILTER version 7 has it. A new rule was always a TEXT
// rule, and one on a size, a number, a yes/no or a level catches nothing. A
// number is read in the project's unit or the one written, a yes/no takes yes or
// no, a level or a type is found by its name, and "is greater than", "is less
// than" and their "or equal to" - or > >= < <= - work on numbers and levels.
// What cannot be read as that kind is refused and nothing is changed, but a name
// no type or level has today still makes the rule, on the name as text, and a
// name two types share takes both, each named in the answer. A text
// parameter is as it was. Two number rules are the same only when the number
// is: until now "Width equals 300" and "Width equals 600" had one key, so the
// second read as already so.
//
// THE RULE IS WRITTEN THE WAY CREATE_VIEW_FILTERS_BY_RULE VERSION 2 TAKES IT -
// the operator in front of the value, in Revit's Filters dialog words: "does
// not contain ABC_MEC", "begins with M_", "equals Level 1"; none means equals.
// `parameterName` blank keeps the parameter the filter's rule already tests,
// which is how "change the rule to does not contain ABC_MEC" is said. A filter
// whose rule tests more than one parameter, or none, or holds more than one
// condition, needs the parameter named. A NEW RULE REPLACES EVERY CONDITION
// the filter had, AND or OR; the read-back says what it holds afterwards.
//
// KEPT IN STEP WITH CREATE_VIEW_FILTERS_BY_RULE, BY HAND. A fragment is a
// snippet compiled on its own and cannot call another one's code, so these
// parts are copies and must change together: the operator words and their
// factory methods, the factory reached by reflection (CreateNotContainsRule
// and the rest are (ElementId, string, bool) on 2020 to 2025 and (ElementId,
// string) on 2023 to 2027 - the two-argument one is preferred where it
// exists, the three-argument one passed `false`), the parameter matched by its
// label or its built-in name, and the read-back's rule words for every rule
// CREATE_VIEW_FILTERS_BY_RULE can make.
//
// SETTING WHAT THE FILTER ALREADY HOLDS IS NOT A CHANGE. Categories are
// compared as a set and the rule by an exact key - each parameter by its id,
// each evaluator by its class, the case-sensitive tick where a release has
// one - never by the words alone, since two parameters can share a label.
// What already matches is reported in `alreadySet` and not written - so a
// second run changes nothing and leaves nothing in the undo list.
//
// A SELECTION FILTER HAS NO CATEGORIES - it holds chosen elements - and is
// named in `notFound` rather than being edited.
//
// THE READ-BACK IS WHAT REVIT HOLDS AFTERWARDS, for every filter named - the
// changed ones and the ones already so: name, categories and rule read out of
// the filter, and what that rule catches in the model today, per category.
//
// Everything that could be checked is checked before the first change; the
// changing calls are not caught, so an unexpected failure ends the run and
// Heron rolls the whole call back rather than leaving some filters changed.

var changed = new List<Element>();
var readBack = "";
var alreadySet = new List<string>();
var leftOut = new List<string>();
var notFound = new List<string>();
var refused = "";

var names = new List<string>();
if (filterNames != null)
{
    var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    foreach (var given in filterNames)
    {
        var name = (given ?? "").Trim();
        if (name.Length > 0 && seen.Add(name)) names.Add(name);
    }
}

var renameTo = (newName ?? "").Trim();
var wanted = (parameterName ?? "").Trim();
var ruleValue = (matchValue ?? "").Trim();
var changingRule = ruleValue.Length > 0;

// The categories, once each, with the name Revit shows for them - in the
// add-in binder's order (see the header).
var categoryIds = new List<ElementId>();
var categoryName = new Dictionary<ElementId, string>();
var unknownCategories = new List<string>();
if (categories != null)
{
    foreach (var given in categories)
    {
        var text = (given ?? "").Trim();
        if (text.Length == 0) continue;

        ElementId id = null;
        string label = null;

        BuiltInCategory builtIn;
        if (Enum.TryParse(text, true, out builtIn) && builtIn != BuiltInCategory.INVALID
            && Enum.IsDefined(typeof(BuiltInCategory), builtIn))
        {
            id = new ElementId(builtIn);
        }

        if (id == null)
        {
            foreach (Category category in doc.Settings.Categories)
            {
                if (category == null) continue;
                string readable;
                try { readable = category.Name; } catch { continue; }
                if (!string.Equals(readable, text, StringComparison.OrdinalIgnoreCase)) continue;
                id = category.Id;
                label = readable;
                break;
            }
        }

        if (id == null && Enum.TryParse("OST_" + text, true, out builtIn)
            && Enum.IsDefined(typeof(BuiltInCategory), builtIn))
        {
            id = new ElementId(builtIn);
        }

        if (id == null)
        {
            unknownCategories.Add(text);
            continue;
        }
        if (categoryIds.Contains(id)) continue;
        categoryIds.Add(id);

        if (label == null)
        {
            label = text;
            try
            {
                var category = Category.GetCategory(doc, id);
                if (category != null) label = category.Name;
            }
            catch { }
        }
        categoryName[id] = label;
    }
}

// The new rule's value split into the operator in front of it and the text it
// matches - CREATE_VIEW_FILTER's grammar, kept in step by hand. Longest first,
// so "does not contain" is never read as something shorter.
var operatorWords = new[]
{
    "does not begin with", "does not end with", "does not contain", "does not equal",
    "has no value", "begins with", "ends with", "is blank", "contains", "equals",
};
// VERSION 3: THE OPERATORS THAT TAKE NO TEXT - the value IS the operator, and
// text after one is refused. "is blank" is the same rule in plainer words.
var noTextOperators = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "has no value", "is blank" };
var operatorMethods = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
{
    { "has no value", "CreateHasNoValueParameterRule" },
    { "is blank", "CreateHasNoValueParameterRule" },
    { "does not begin with", "CreateNotBeginsWithRule" },
    { "does not end with", "CreateNotEndsWithRule" },
    { "does not contain", "CreateNotContainsRule" },
    { "does not equal", "CreateNotEqualsRule" },
    { "begins with", "CreateBeginsWithRule" },
    { "ends with", "CreateEndsWithRule" },
    { "contains", "CreateContainsRule" },
    { "equals", "CreateEqualsRule" },
    // VERSION 4. The four that compare order; on text they go by the letters.
    { "is greater than or equal to", "CreateGreaterOrEqualRule" },
    { "is less than or equal to", "CreateLessOrEqualRule" },
    { "is greater than", "CreateGreaterRule" },
    { "is less than", "CreateLessRule" },
};
var ruleOperator = "equals";
var ruleText = ruleValue;
var bareOperator = false;
var noTextWithText = false;
foreach (var word in operatorWords)
{
    if (string.Equals(ruleValue, word, StringComparison.OrdinalIgnoreCase))
    {
        // "has no value" alone IS the rule; any other word alone has nothing
        // to match.
        if (noTextOperators.Contains(word)) { ruleOperator = word; ruleText = ""; }
        else bareOperator = true;
        break;
    }
    if (ruleValue.StartsWith(word + " ", StringComparison.OrdinalIgnoreCase))
    {
        if (noTextOperators.Contains(word)) { noTextWithText = true; break; }
        ruleOperator = word;
        ruleText = ruleValue.Substring(word.Length).Trim();
        break;
    }
}

// ---- what was asked for, checked before Revit is asked anything -----------

if (names.Count == 0)
{
    refused = "no filter name was given - name the filters to change";
}
else if (unknownCategories.Count > 0)
{
    refused = string.Format("NOTHING WAS CHANGED. {0} {1} not a category Revit knows - type what "
        + "Visibility/Graphics shows, Ducts or Mechanical Equipment, and separate several with commas",
        string.Join(", ", unknownCategories), unknownCategories.Count == 1 ? "is" : "are");
}
else if (categoryIds.Count == 0 && renameTo.Length == 0 && !changingRule && wanted.Length == 0)
{
    refused = "nothing to change was given - give the categories, a new name, a new rule, or any of "
        + "them; a blank keeps what the filter has";
}
else if (renameTo.Length > 0 && names.Count != 1)
{
    refused = string.Format("NOTHING WAS CHANGED. A new name goes on one filter, and {0} were named - "
        + "rename them one at a time", names.Count);
}
else if (renameTo.Length > 0 && !NamingUtils.IsValidName(renameTo))
{
    refused = string.Format("NOTHING WAS CHANGED. '{0}' cannot be a filter name - Revit does not allow "
        + "characters such as : ; [ ] {{ }} | < > ? ` ~ in a name", renameTo);
}
else if (wanted.Length > 0 && !changingRule)
{
    refused = string.Format("NOTHING WAS CHANGED. '{0}' was named for the rule but no value was given - "
        + "write what it should match, \"does not contain ABC\", or leave both blank to keep the rule",
        wanted);
}
else if (bareOperator)
{
    refused = string.Format("NOTHING WAS CHANGED. '{0}' is an operator with nothing after it - write "
        + "what it should match, \"{0} ABC\", or \"equals {0}\" to match the word itself", ruleValue);
}
else if (noTextWithText)
{
    refused = string.Format("NOTHING WAS CHANGED. \"{0}\" - \"has no value\" and \"is blank\" take "
        + "nothing after them; they catch the elements whose parameter is empty. Type the operator "
        + "alone, or \"equals {0}\" to match those words", ruleValue);
}
else if (changingRule && ruleText.Length == 0 && !noTextOperators.Contains(ruleOperator))
{
    refused = "NOTHING WAS CHANGED. The rule's value was an operator with nothing after it - write the "
        + "text it should match";
}

// ---- the filters, by name --------------------------------------------------

var targets = new List<ParameterFilterElement>();
var everyFilter = new List<Element>();

if (refused.Length == 0)
{
    foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(FilterElement)))
        everyFilter.Add(element);

    foreach (var name in names)
    {
        Element exact = null;
        var loose = new List<Element>();
        foreach (var element in everyFilter)
        {
            var held = element.Name ?? "";
            if (held == name) exact = element;
            else if (string.Equals(held, name, StringComparison.OrdinalIgnoreCase)) loose.Add(element);
        }

        var found = exact ?? (loose.Count == 1 ? loose[0] : null);
        if (found == null)
        {
            notFound.Add(loose.Count > 1
                ? string.Format("{0} - {1} filters differ from it only in capitals; type one exactly",
                    name, loose.Count)
                : string.Format("{0} - no filter of that name in this project", name));
            continue;
        }

        var ruleBased = found as ParameterFilterElement;
        if (ruleBased == null)
        {
            notFound.Add(string.Format("{0} - a selection filter: it holds chosen elements, not "
                + "categories", found.Name));
            continue;
        }

        if (!targets.Contains(ruleBased)) targets.Add(ruleBased);
    }

    if (targets.Count == 0)
    {
        refused = "none of the names is a rule-based filter in this project - nothing was changed";
    }
    else if (renameTo.Length > 0)
    {
        // A name another filter already has - rule-based or selection, they
        // share one list - is refused by name. The filter's own name in other
        // capitals is a rename, not a clash.
        foreach (var element in everyFilter)
        {
            if (element.Id == targets[0].Id) continue;
            if (!string.Equals(element.Name ?? "", renameTo, StringComparison.OrdinalIgnoreCase)) continue;
            refused = string.Format("NOTHING WAS CHANGED. '{0}' is already the name of another filter "
                + "in this project - a filter name can be used once", element.Name);
            break;
        }
        if (refused.Length == 0
            && !string.Equals(targets[0].Name ?? "", renameTo, StringComparison.OrdinalIgnoreCase)
            && !FilterElement.IsNameUnique(doc, renameTo))
        {
            refused = string.Format("NOTHING WAS CHANGED. Revit says '{0}' is not a unique filter name in "
                + "this project", renameTo);
        }
    }
}

// ---- the categories to ask about, and what each may be filtered by ---------

// Categories given, or - when they are kept and the rule changes - the ones
// each filter already holds, since the new rule has to fit them.
var asked = new List<ElementId>(categoryIds);
if (refused.Length == 0 && categoryIds.Count == 0 && changingRule)
{
    foreach (var filter in targets)
    {
        foreach (var categoryId in filter.GetCategories())
        {
            if (asked.Contains(categoryId)) continue;
            asked.Add(categoryId);
            var label = categoryId.ToString();
            try
            {
                var category = Category.GetCategory(doc, categoryId);
                if (category != null) label = category.Name;
            }
            catch { }
            categoryName[categoryId] = label;
        }
    }
}

var allowedBy = new Dictionary<ElementId, ICollection<ElementId>>();
var allowedProblem = new Dictionary<ElementId, string>();

if (refused.Length == 0 && asked.Count > 0)
{
    ICollection<ElementId> filterable = null;
    try { filterable = ParameterFilterUtilities.GetAllFilterableCategories(); } catch { }

    foreach (var categoryId in asked)
    {
        if (filterable != null && !filterable.Contains(categoryId))
        {
            allowedProblem[categoryId] = "Revit cannot filter this category at all";
            continue;
        }
        try
        {
            var single = new List<ElementId>();
            single.Add(categoryId);
            var allowed = ParameterFilterUtilities.GetFilterableParametersInCommon(doc, single);
            allowedBy[categoryId] = allowed ?? new List<ElementId>();
        }
        catch (Exception ex)
        {
            allowedProblem[categoryId] = "Revit would not list what it can be filtered by: " + ex.Message;
        }
    }
}

// ---- names for the parameters ----------------------------------------------

var parameterLabel = new Dictionary<ElementId, string>();
var builtInName = new Dictionary<ElementId, string>();

if (refused.Length == 0 && targets.Count > 0)
{
    // Every parameter the rules test today, and - when a parameter is named for
    // a new rule - every one the categories asked about may be filtered by.
    var everyCandidate = new HashSet<ElementId>();
    foreach (var filter in targets)
    {
        var tested = filter.GetElementFilterParameters();
        if (tested == null) continue;
        foreach (var parameterId in tested) if (parameterId != null) everyCandidate.Add(parameterId);
    }
    if (wanted.Length > 0)
    {
        foreach (var allowed in allowedBy.Values)
            foreach (var parameterId in allowed) if (parameterId != null) everyCandidate.Add(parameterId);
    }

    var unnamed = new HashSet<ElementId>();
    foreach (var parameterId in everyCandidate)
    {
        string label = null;
        try
        {
            var definition = doc.GetElement(parameterId) as ParameterElement;
            if (definition != null && definition.GetDefinition() != null)
                label = definition.GetDefinition().Name;
        }
        catch { }
        if (label != null) parameterLabel[parameterId] = label;
        else unnamed.Add(parameterId);
    }

    // Built-in ones: the enumeration walked once, each member turned INTO an
    // id - never an id read as a number.
    if (unnamed.Count > 0)
    {
        foreach (BuiltInParameter builtIn in Enum.GetValues(typeof(BuiltInParameter)))
        {
            if (unnamed.Count == 0) break;
            ElementId candidate = null;
            try { candidate = new ElementId(builtIn); } catch { continue; }
            if (candidate == null || !unnamed.Contains(candidate)) continue;

            var label = builtIn.ToString();
            try { label = LabelUtils.GetLabelFor(builtIn); } catch { }
            parameterLabel[candidate] = label;
            builtInName[candidate] = builtIn.ToString();
            unnamed.Remove(candidate);
        }
        foreach (var parameterId in unnamed) parameterLabel[parameterId] = parameterId.ToString();
    }
}

// A parameter answers to the name typed - by the label Revit shows, or by its
// built-in name.
Func<ElementId, bool> answersToName = parameterId =>
    parameterId != null
    && ((parameterLabel.ContainsKey(parameterId)
            && string.Equals(parameterLabel[parameterId], wanted, StringComparison.OrdinalIgnoreCase))
        || (builtInName.ContainsKey(parameterId)
            && string.Equals(builtInName[parameterId], wanted, StringComparison.OrdinalIgnoreCase)));

Func<ElementId, string> labelOf = id => id != null && parameterLabel.ContainsKey(id) ? parameterLabel[id] : id == null ? "?" : id.ToString();
Func<ElementId, string> builtInNameOf = id => id != null && builtInName.ContainsKey(id) ? builtInName[id] : "";
var lookIn = new List<ElementId>(asked);
if (lookIn.Count == 0) foreach (var filter in targets) lookIn = lookIn.Union(filter.GetCategories()).ToList();

string factoryProblem = null;

// A text rule, from the factory for its operator in whichever spelling this
// release has.
Func<ElementId, string, string, FilterRule> textRule = (pid, op, said) =>
{
    factoryProblem = null;
    var method = operatorMethods[op];

    // "has no value" takes the parameter alone; the factory is in every
    // release this card claims, so it is called by name, not reflected.
    if (noTextOperators.Contains(op))
    {
        try
        {
            var empty = ParameterFilterRuleFactory.CreateHasNoValueParameterRule(pid);
            if (empty == null) factoryProblem = "Revit built no rule 'has no value'";
            return empty;
        }
        catch (Exception ex)
        {
            factoryProblem = "Revit would not build the rule 'has no value': " + ex.Message;
            return null;
        }
    }

    System.Reflection.MethodInfo withoutFlag = null;
    System.Reflection.MethodInfo withFlag = null;
    foreach (var candidate in typeof(ParameterFilterRuleFactory).GetMethods())
    {
        if (candidate.Name != method) continue;
        var arguments = candidate.GetParameters();
        if (arguments.Length < 2 || arguments[0].ParameterType != typeof(ElementId)
            || arguments[1].ParameterType != typeof(string)) continue;
        if (arguments.Length == 2) withoutFlag = candidate;
        else if (arguments.Length == 3 && arguments[2].ParameterType == typeof(bool)) withFlag = candidate;
    }
    if (withoutFlag == null && withFlag == null)
    {
        factoryProblem = "this Revit version has no text rule '" + op + "' this recognises";
        return null;
    }
    try
    {
        var made = withoutFlag != null
            ? withoutFlag.Invoke(null, new object[] { pid, said }) as FilterRule
            : withFlag.Invoke(null, new object[] { pid, said, false }) as FilterRule;
        if (made == null) factoryProblem = "Revit built no rule '" + op + " " + said + "'";
        return made;
    }
    catch (Exception ex)
    {
        factoryProblem = "Revit would not build the rule '" + op + " " + said + "': "
            + (ex.InnerException != null ? ex.InnerException.Message : ex.Message);
        return null;
    }
};

// ==== WHAT A PARAMETER HOLDS, AND A TYPED VALUE TURNED INTO IT ===============
// (row 5b-2920.) THE SAME TEXT STANDS IN CREATE_VIEW_FILTER AND
// SET_VIEW_FILTER_CATEGORIES: a fragment cannot call another one's code.
// tests/test_view_filter_values.py fails when the two differ. It reads `doc`,
// `lookIn` (the filter's categories), `labelOf`, `builtInNameOf`,
// `noTextOperators`, `textRule` and `factoryProblem`.
//
// Until this every rule was a TEXT rule, and a text rule on a duct's Width
// catches nothing whatever is typed. The parameter now says what it holds: what
// the elements hold first, then the parameter's own definition, then Revit's
// table for a built-in one - so a model with no such element is answered too.

var invariant = System.Globalization.CultureInfo.InvariantCulture;
var valueNotes = new List<string>();

var orderForms = new[]
{
    // The Filters dialog's four, which a text parameter takes too, then other
    // ways of saying them, which on text stay the text to match.
    new[] { "is greater than or equal to", "is greater than or equal to" },
    new[] { "is less than or equal to", "is less than or equal to" },
    new[] { "is greater than", "is greater than" }, new[] { "is less than", "is less than" },
    new[] { "greater than or equal to", "is greater than or equal to" },
    new[] { "less than or equal to", "is less than or equal to" },
    new[] { "greater than", "is greater than" }, new[] { "less than", "is less than" },
    new[] { "is more than", "is greater than" }, new[] { "more than", "is greater than" },
    new[] { "is at least", "is greater than or equal to" }, new[] { "at least", "is greater than or equal to" },
    new[] { "is at most", "is less than or equal to" }, new[] { "at most", "is less than or equal to" },
    new[] { "is at or above", "is greater than or equal to" }, new[] { "is at or below", "is less than or equal to" },
    new[] { "is above", "is greater than" }, new[] { "is below", "is less than" },
    new[] { ">=", "is greater than or equal to" }, new[] { "<=", "is less than or equal to" },
    new[] { "!=", "does not equal" }, new[] { ">", "is greater than" }, new[] { "<", "is less than" },
    new[] { "=", "equals" },
};
Func<string, bool> comparesOrder = op => op.StartsWith("is greater", StringComparison.Ordinal)
    || op.StartsWith("is less", StringComparison.Ordinal);

// The parameter on one element, by its id and never by a name.
Func<ElementId, Func<Element, Parameter>> readerOf = pid =>
{
    BuiltInParameter builtIn;
    var isBuiltIn = Enum.TryParse(builtInNameOf(pid), out builtIn);
    Definition own = null;
    if (!isBuiltIn)
    {
        var asElement = doc.GetElement(pid) as ParameterElement;
        own = asElement == null ? null : asElement.GetDefinition();
    }
    return holder =>
    {
        if (holder == null) return null;
        try { return isBuiltIn ? holder.get_Parameter(builtIn) : own == null ? null : holder.get_Parameter(own); }
        catch (Exception) { return null; }
    };
};

// What a definition says it holds. "" is "it does not say".
Func<Definition, string> kindFrom = definition =>
{
    if (definition == null) return "";
    try
    {
#if REVIT2020 || REVIT2021
        switch (definition.ParameterType)
        {
            case ParameterType.Invalid: return "";
            case ParameterType.Text: case ParameterType.URL: case ParameterType.MultilineText: return "text";
            case ParameterType.YesNo: return "yes or no";
            case ParameterType.Integer: case ParameterType.NumberOfPoles: return "a whole number";
            case ParameterType.Material: case ParameterType.Image: case ParameterType.FamilyType:
            case ParameterType.LoadClassification: return "an element";
            default: return "a number";
        }
#else
        var spec = definition.GetDataType();
        if (spec == null || spec.Empty()) return "";
        if (spec == SpecTypeId.String.Text || spec == SpecTypeId.String.MultilineText || spec == SpecTypeId.String.Url) return "text";
        if (spec == SpecTypeId.Boolean.YesNo) return "yes or no";
        if (spec == SpecTypeId.Int.Integer || spec == SpecTypeId.Int.NumberOfPoles) return "a whole number";
        return UnitUtils.IsMeasurableSpec(spec) ? "a number" : "an element";
#endif
    }
    catch (Exception) { return ""; }
};

// What the elements of the filter's categories hold in one parameter: the kind,
// a definition that has the unit, and each value once with the words Revit
// shows. Instances first; the types only add what is held the same way. Kept,
// because one call asks more than once.
var heldAlready = new Dictionary<ElementId, Tuple<string, Definition, Dictionary<ElementId, string>, Dictionary<int, string>, Dictionary<double, string>>>();
Func<ElementId, Tuple<string, Definition, Dictionary<ElementId, string>, Dictionary<int, string>, Dictionary<double, string>>> heldBy = pid =>
{
    if (heldAlready.ContainsKey(pid)) return heldAlready[pid];
    var kind = "";
    Definition says = null;
    var ids = new Dictionary<ElementId, string>();
    var wholes = new Dictionary<int, string>();
    var numbers = new Dictionary<double, string>();
    var reader = readerOf(pid);
    foreach (var types in new[] { false, true })
    {
        if (kind == "text" || lookIn.Count == 0) break;
        var some = new FilteredElementCollector(doc).WherePasses(new ElementMulticategoryFilter(new List<ElementId>(lookIn)));
        foreach (var sample in types ? some.WhereElementIsElementType() : some.WhereElementIsNotElementType())
        {
            try
            {
                var on = reader(sample);
                if (on == null && !types)
                {
                    var typeId = sample.GetTypeId();
                    if (typeId != null && typeId != ElementId.InvalidElementId) on = reader(doc.GetElement(typeId));
                }
                if (on == null || on.StorageType == StorageType.None) continue;
                var sort = on.StorageType == StorageType.String ? "text" : on.StorageType == StorageType.ElementId ? "an element"
                    : on.StorageType == StorageType.Double ? "a number" : kindFrom(on.Definition) == "yes or no" ? "yes or no" : "a whole number";
                if (types && kind.Length > 0 && sort != kind) continue;
                kind = sort;
                if (says == null) says = on.Definition;
                if (kind == "text") break;
                if (kind == "an element")
                {
                    var id = on.AsElementId();
                    if (id == null || id == ElementId.InvalidElementId || ids.ContainsKey(id)) continue;
                    var words = on.AsValueString();
                    if (string.IsNullOrEmpty(words))
                    {
                        var target = doc.GetElement(id);
                        words = target == null ? "" : target.Name ?? "";
                    }
                    ids[id] = words;
                }
                else if (!on.HasValue) continue;
                else if (kind == "a number") { if (!numbers.ContainsKey(on.AsDouble())) numbers[on.AsDouble()] = on.AsValueString() ?? ""; }
                else if (!wholes.ContainsKey(on.AsInteger())) wholes[on.AsInteger()] = on.AsValueString() ?? "";
            }
            catch (Exception) { }
        }
    }
    BuiltInParameter known;
    if (Enum.TryParse(builtInNameOf(pid), out known))
    {
        if (kind.Length == 0)
        {
            try
            {
                var stores = doc.get_TypeOfStorage(known);
                kind = stores == StorageType.String ? "text" : stores == StorageType.ElementId ? "an element"
                    : stores == StorageType.Integer ? "a whole number" : stores == StorageType.Double ? "a number" : "";
            }
            catch (Exception) { }
        }
        if (known == BuiltInParameter.ELEM_PARTITION_PARAM) kind = "a workset";
    }
    else if (kind.Length == 0)
    {
        var asElement = doc.GetElement(pid) as ParameterElement;
        says = asElement == null ? null : asElement.GetDefinition();
        kind = kindFrom(says);
    }
    // Nobody can say: a text rule, as every version before this one built.
    if (kind.Length == 0) kind = "text";
    return heldAlready[pid] = Tuple.Create(kind, says, ids, wholes, numbers);
};

// THE UNIT A NUMBER IS READ IN. Item1 is whether it is known, Item2 the unit -
// null for a plain number. No Revit release tells a built-in parameter's unit
// without something that holds it, so with nothing in the model a schedule is
// made for one of the categories, its field asked, and all of it rolled back
// inside this call: a template with no duct in it can still get its filter.
var unitAlready = new Dictionary<ElementId, Tuple<bool, object>>();
Func<ElementId, Tuple<bool, object>> unitOf = pid =>
{
    if (unitAlready.ContainsKey(pid)) return unitAlready[pid];
    var known = false;
    object unit = null;
    var says = heldBy(pid).Item2;
    if (says != null)
    {
        try
        {
#if REVIT2020 || REVIT2021
            if (says.UnitType != UnitType.UT_Undefined) unit = says.UnitType;
#else
            if (UnitUtils.IsMeasurableSpec(says.GetDataType())) unit = says.GetDataType();
#endif
            known = true;
        }
        catch (Exception) { }
    }
    foreach (var categoryId in lookIn)
    {
        if (known) break;
        using (var trial = new SubTransaction(doc))
        {
            trial.Start();
            try
            {
                var table = ViewSchedule.CreateSchedule(doc, categoryId).Definition;
                foreach (var offered in table.GetSchedulableFields())
                {
                    if (offered.ParameterId != pid) continue;
                    var field = table.AddField(offered);
#if REVIT2020 || REVIT2021
                    if (field.UnitType != UnitType.UT_Undefined) unit = field.UnitType;
#else
                    if (UnitUtils.IsMeasurableSpec(field.GetSpecTypeId())) unit = field.GetSpecTypeId();
#endif
                    known = true;
                    break;
                }
            }
            catch (Exception) { }
            finally { trial.RollBack(); }
        }
    }
    return unitAlready[pid] = Tuple.Create(known, unit);
};

// A held number as the project shows it - `fully`, to a millionth. The unit is
// written out where the project's format prints none.
Func<ElementId, double, bool, string> printed = (pid, number, fully) =>
{
    var unit = unitOf(pid).Item2;
    if (!unitOf(pid).Item1) return number.ToString("R", invariant) + " (Revit internal units, not converted)";
    if (unit == null) return number.ToString(fully ? "R" : "0.######", invariant);
    try
    {
#if REVIT2020 || REVIT2021
        var format = new FormatOptions(doc.GetUnits().GetFormatOptions((UnitType)unit));
#else
        var format = new FormatOptions(doc.GetUnits().GetFormatOptions((ForgeTypeId)unit));
#endif
        format.UseDefault = false;
        if (fully)
        {
            try { format.Accuracy = 0.000001; } catch (Exception) { }
            try { format.SuppressTrailingZeros = true; } catch (Exception) { }
        }
        var options = new FormatValueOptions();
        options.SetFormatOptions(format);
#if REVIT2020 || REVIT2021
        var words = UnitFormatUtils.Format(doc.GetUnits(), (UnitType)unit, number, false, false, options);
        if (words.Length > 0 && char.IsDigit(words[words.Length - 1]))
            words += " " + LabelUtils.GetLabelFor(format.DisplayUnits).ToLowerInvariant();
#else
        var words = UnitFormatUtils.Format(doc.GetUnits(), (ForgeTypeId)unit, number, false, options);
        if (words.Length > 0 && char.IsDigit(words[words.Length - 1]))
            words += " " + LabelUtils.GetLabelForUnit(format.GetUnitTypeId()).ToLowerInvariant();
#endif
        return words;
    }
    catch (Exception) { return number.ToString("R", invariant) + " (Revit internal units, not converted)"; }
};
Func<ElementId, double, string> numberWords = (pid, number) =>
{
    var shown = printed(pid, number, false);
    var full = printed(pid, number, true);
    return shown == full ? shown : full + " (the project shows " + shown + ")";
};

// HOW NEAR IS THE SAME NUMBER. Revit's own dialog forgives about a millionth of
// a foot; the same is taken here, and less for a number smaller than one, so a
// very small quantity is not swallowed whole. 300 mm is caught, 300.5 mm not.
Func<double, double> nearTo = number => Math.Max(1e-9, Math.Min(1e-6, Math.Abs(number) * 1e-6));

// The names worth offering for one that was not found: those sharing a word
// with it, else the first of them all.
Func<string, IEnumerable<string>, string> nearNames = (said, all) =>
{
    var every = all.Where(n => !string.IsNullOrEmpty(n)).Distinct().OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
    if (every.Count == 0) return "(none)";
    var words = said.Split(new[] { ' ', '-', '_', ':', ',' }, StringSplitOptions.RemoveEmptyEntries);
    var near = every.Where(n => words.Any(w => w.Length > 1 && n.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0)).ToList();
    var offered = near.Count > 0 ? near : every;
    return string.Join(", ", offered.Take(20)) + (offered.Count > 20 ? ", ..." : "");
};

// Every element a name means, among what the parameter holds and the others of
// that kind - a level with nothing on it, a type nobody has placed. Two types
// can share one name, and then both are meant. Item2 says which they are, or
// that there is none.
Func<ElementId, string, Tuple<List<ElementId>, string>> elementCalled = (pid, said) =>
{
    var parameter = builtInNameOf(pid);
    var family = parameter == "ELEM_FAMILY_PARAM";
    var shown = new Dictionary<ElementId, string>(heldBy(pid).Item3);
    Func<Element, string> nameIn = one =>
    {
        var type = one as ElementType;
        return type != null && family ? type.FamilyName ?? ""
            : type != null && parameter == "ELEM_FAMILY_AND_TYPE_PARAM" ? type.FamilyName + ": " + type.Name : one.Name ?? "";
    };
    var others = new List<Element>();
    try
    {
        var classes = new List<Type>();
        foreach (var id in shown.Keys)
        {
            var one = doc.GetElement(id);
            if (one != null && !(one is ElementType && !(one is MEPSystemType)) && !classes.Contains(one.GetType())) classes.Add(one.GetType());
        }
        var ofTypes = parameter == "ELEM_TYPE_PARAM" || parameter == "SYMBOL_ID_PARAM" || family || parameter == "ELEM_FAMILY_AND_TYPE_PARAM";
        if (ofTypes)
            others.AddRange(new FilteredElementCollector(doc).WherePasses(new ElementMulticategoryFilter(new List<ElementId>(lookIn))).WhereElementIsElementType());
        else if (classes.Count == 0)
        {
            if (parameter.Contains("LEVEL") || parameter.Contains("CONSTRAINT")) classes.Add(typeof(Level));
            else if (parameter.Contains("PHASE")) classes.Add(typeof(Phase));
            else if (parameter.Contains("MATERIAL")) classes.Add(typeof(Material));
            else if (parameter.Contains("SYSTEM_TYPE")) { classes.Add(typeof(MechanicalSystemType)); classes.Add(typeof(PipingSystemType)); }
        }
        foreach (var one in classes) others.AddRange(new FilteredElementCollector(doc).OfClass(one));
    }
    catch (Exception) { }
    foreach (var other in others) if (!shown.ContainsKey(other.Id)) shown[other.Id] = nameIn(other);

    Func<ElementId, string> fullName = id =>
    {
        var type = doc.GetElement(id) as ElementType;
        return type == null ? shown[id] : type.FamilyName + ": " + type.Name;
    };
    foreach (var way in new Func<ElementId, string>[] { id => shown[id], fullName })
        foreach (var compare in new[] { StringComparison.Ordinal, StringComparison.OrdinalIgnoreCase })
        {
            var found = shown.Keys.Where(id => string.Equals((way(id) ?? "").Trim(), said.Trim(), compare)).ToList();
            if (found.Count == 0) continue;
            if (found.Count == 1) return Tuple.Create(found, (string)null);
            return Tuple.Create(found, string.Format("{0} of them are called '{1}', and every one is meant: {2}. One made later "
                + "is not among them. {3}", found.Count, said.Trim(),
                string.Join(", ", found.Select(fullName).Take(20)) + (found.Count > 20 ? ", ..." : ""),
                family ? "'Family Name' is text, and takes the family with every type it gets"
                    : "For one alone, give it as family: type"));
        }
    return Tuple.Create(new List<ElementId>(), string.Format("nothing it can hold is called '{0}' today. {1}: {2}", said.Trim(),
        shown.Count == 0 ? "This model has" : "There are", nearNames(said, shown.Values)));
};

// A whole number: the number, yes or no, or the word Revit shows for it - a
// workset, a wall's Function. Item2 is why not.
Func<ElementId, string, Tuple<int?, string>> wholeCalled = (pid, said) =>
{
    var held = heldBy(pid);
    var words = new Dictionary<int, string>(held.Item4);
    if (held.Item1 == "a workset")
    {
        words.Clear();
        try
        {
            foreach (var workset in new FilteredWorksetCollector(doc).OfKind(WorksetKind.UserWorkset))
                words[workset.Id.IntegerValue] = workset.Name;
        }
        catch (Exception) { }
    }
    var typedWord = said.Trim();
    foreach (var compare in new[] { StringComparison.Ordinal, StringComparison.OrdinalIgnoreCase })
        foreach (var pair in words)
            if (pair.Value.Length > 0 && string.Equals(pair.Value.Trim(), typedWord, compare)) return Tuple.Create((int?)pair.Key, (string)null);
    if (held.Item1 == "a workset")
        return Tuple.Create((int?)null, words.Count == 0 ? "this model has no worksets"
            : string.Format("no workset is called '{0}'. There are: {1}", typedWord, nearNames(typedWord, words.Values)));

    var low = typedWord.ToLowerInvariant();
    if (held.Item1 == "yes or no" || words.Count == 0)
    {
        if (low == "yes" || low == "true" || low == "ticked" || low == "on") return Tuple.Create((int?)1, (string)null);
        if (low == "no" || low == "false" || low == "unticked" || low == "off") return Tuple.Create((int?)0, (string)null);
    }
    int number;
    var isWhole = int.TryParse(typedWord, System.Globalization.NumberStyles.AllowLeadingSign, invariant, out number);
    if (held.Item1 == "yes or no")
        return isWhole && (number == 0 || number == 1) ? Tuple.Create((int?)number, (string)null)
            : Tuple.Create((int?)null, string.Format("it holds yes or no, and '{0}' is neither", typedWord));
    // The number behind a word is Revit's own, so where words show, a word is asked for.
    var worded = words.Where(pair => pair.Value.Length > 0 && pair.Value.Trim() != pair.Key.ToString(invariant)).Select(pair => pair.Value).ToList();
    if (worded.Count > 0)
        return Tuple.Create((int?)null, string.Format("nothing there reads '{0}'. It shows: {1}", typedWord, nearNames(typedWord, worded)));
    return isWhole ? Tuple.Create((int?)number, (string)null)
        : Tuple.Create((int?)null, string.Format("it holds whole numbers, and '{0}' is not one", typedWord));
};

// A rule on a value of the kind the parameter holds: a double, an int or an id.
Func<ElementId, string, object, FilterRule> typedRule = (pid, op, value) =>
{
    factoryProblem = null;
    try
    {
        if (value is double)
        {
            var number = (double)value;
            var near = nearTo(number);
            switch (op)
            {
                case "equals": return ParameterFilterRuleFactory.CreateEqualsRule(pid, number, near);
                case "does not equal": return ParameterFilterRuleFactory.CreateNotEqualsRule(pid, number, near);
                case "is greater than": return ParameterFilterRuleFactory.CreateGreaterRule(pid, number, near);
                case "is greater than or equal to": return ParameterFilterRuleFactory.CreateGreaterOrEqualRule(pid, number, near);
                case "is less than": return ParameterFilterRuleFactory.CreateLessRule(pid, number, near);
                case "is less than or equal to": return ParameterFilterRuleFactory.CreateLessOrEqualRule(pid, number, near);
            }
        }
        else if (value is int)
        {
            var whole = (int)value;
            switch (op)
            {
                case "equals": return ParameterFilterRuleFactory.CreateEqualsRule(pid, whole);
                case "does not equal": return ParameterFilterRuleFactory.CreateNotEqualsRule(pid, whole);
                case "is greater than": return ParameterFilterRuleFactory.CreateGreaterRule(pid, whole);
                case "is greater than or equal to": return ParameterFilterRuleFactory.CreateGreaterOrEqualRule(pid, whole);
                case "is less than": return ParameterFilterRuleFactory.CreateLessRule(pid, whole);
                case "is less than or equal to": return ParameterFilterRuleFactory.CreateLessOrEqualRule(pid, whole);
            }
        }
        else
        {
            var id = (ElementId)value;
            switch (op)
            {
                case "equals": return ParameterFilterRuleFactory.CreateEqualsRule(pid, id);
                case "does not equal": return ParameterFilterRuleFactory.CreateNotEqualsRule(pid, id);
                case "is greater than": return ParameterFilterRuleFactory.CreateGreaterRule(pid, id);
                case "is greater than or equal to": return ParameterFilterRuleFactory.CreateGreaterOrEqualRule(pid, id);
                case "is less than": return ParameterFilterRuleFactory.CreateLessRule(pid, id);
                case "is less than or equal to": return ParameterFilterRuleFactory.CreateLessOrEqualRule(pid, id);
            }
        }
        factoryProblem = "Revit has no rule '" + op + "' for this";
    }
    catch (Exception ex) { factoryProblem = "Revit would not build the rule '" + op + "': " + ex.Message; }
    return null;
};

// The operator in front of a value nothing else claimed: Item1 the operator in
// the dialog's words, Item2 what follows. Null is none. On TEXT only the
// dialog's own four are read: "> 5" there is still the text to match.
Func<ElementId, string, Tuple<string, string>> orderIn = (pid, said) =>
{
    var onText = heldBy(pid).Item1 == "text";
    foreach (var form in orderForms)
    {
        if (onText && form[0] != form[1] || !said.StartsWith(form[0], StringComparison.OrdinalIgnoreCase)) continue;
        var after = said.Substring(form[0].Length);
        if (char.IsLetter(form[0][0]) && after.Length > 0 && !char.IsWhiteSpace(after[0])) continue;
        return Tuple.Create(form[1], after.Trim());
    }
    return null;
};

Func<FilterRule, ElementFilter> asTest = rule => rule == null ? null : new ElementParameterFilter(rule);
// A name no element has, by parameter and name: what is said of it.
var notCalled = new Dictionary<string, string>();

// Whether Revit finds anything there by a NAME AS TEXT: asked of it with the names the
// parameter holds now, never assumed - it does on some parameters and not on others.
// Item1: there was a name to ask with. Item2: it found one.
Func<ElementId, string, Tuple<bool, bool>> findsByName = (pid, op) =>
{
    var known = heldBy(pid).Item3.Values.Where(w => w.Length > 0).Distinct().Take(3).ToList();
    var finds = false;
    foreach (var name in known)
        try
        {
            var sample = textRule(pid, op, name);
            finds = finds || sample != null && new FilteredElementCollector(doc)
                .WherePasses(new ElementMulticategoryFilter(new List<ElementId>(lookIn))).WhereElementIsNotElementType()
                .WherePasses(new ElementParameterFilter(sample)).GetElementCount() > 0;
        }
        catch (Exception) { }
    return Tuple.Create(known.Count > 0, finds);
};
// The same as words to add to a name nothing has today.
Func<string, Tuple<bool, bool>, string> laterByName = (op, asked) =>
{
    var does = op.StartsWith("does not", StringComparison.Ordinal) ? "leave out" : "catch";
    return asked.Item2 ? string.Format(". The rule goes by the name, so it will {0} one that gets it later", does)
        : asked.Item1 ? string.Format(". The rule goes by the name, and Revit finds nothing there by a name it does hold "
            + "either, so it will NOT {0} one made later - set the rule again then", does)
        : ". The rule goes by the name, and with none there now it could not be tried whether Revit finds one by it";
};

// A typed value as a test of the kind the parameter holds - one rule, or for a
// name several elements share one rule for each, held together as one test so
// that nothing beside it comes between them. Null is no, and factoryProblem
// says why.
Func<ElementId, string, string, ElementFilter> ruleFor = (pid, op, said) =>
{
    foreach (var form in orderForms) if (form[0] == op) { op = form[1]; break; }
    var held = heldBy(pid);
    var kind = held.Item1;
    if (noTextOperators.Contains(op)) return asTest(textRule(pid, op, said));
    if (kind == "text")
    {
        if (comparesOrder(op))
            valueNotes.Add(string.Format("'{0}' holds text, so '{1}' goes by the letters and not by the amount - as text, "
                + "10 comes before 9", labelOf(pid), op));
        return asTest(textRule(pid, op, said));
    }

    var where = "'" + labelOf(pid) + "' holds " + kind;
    var part = op != "equals" && op != "does not equal" && !comparesOrder(op);
    if (part && kind == "an element")
    {
        // PART OF A NAME, on a parameter that holds a type, a level or the like.
        // Whether Revit reads the name behind it is asked of Revit: the same
        // words the other way up, on elements known to show them.
        var plain = op.Replace("does not contain", "contains").Replace("does not begin", "begins").Replace("does not end", "ends");
        var shows = held.Item3.Values.Where(w => plain == "contains" ? w.IndexOf(said, StringComparison.OrdinalIgnoreCase) >= 0
            : plain == "begins with" ? w.StartsWith(said, StringComparison.OrdinalIgnoreCase) : w.EndsWith(said, StringComparison.OrdinalIgnoreCase)).ToList();
        var positive = textRule(pid, plain, said);
        var catches = false;
        try
        {
            catches = positive != null && new FilteredElementCollector(doc).WherePasses(new ElementMulticategoryFilter(new List<ElementId>(lookIn)))
                .WhereElementIsNotElementType().WherePasses(new ElementParameterFilter(positive)).GetElementCount() > 0;
        }
        catch (Exception) { }
        if (catches) return asTest(textRule(pid, op, said));
        // WHERE REVIT GOES BY NO PART OF A NAME, the rule can never do anything, whether a
        // name has the part today or gets it later: refused at once (Base Constraint,
        // Revit 2024). Asked with a name it holds, so a parameter where it works is kept.
        var byParts = findsByName(pid, plain);
        if (shows.Count > 0 || byParts.Item1 && !byParts.Item2)
        {
            factoryProblem = string.Format("{0} - a type, a level or the like - and Revit finds nothing there by {1}. Use equals or "
                + "does not equal with the whole name. It holds: {2}", where, byParts.Item2
                    ? "that part of a name today, '" + plain + " " + said + "'"
                    : "a part of a name, not even of one it holds, so '" + op + " " + said + "' would never "
                        + (op == plain ? "catch" : "leave out") + " anything",
                nearNames(said, shows.Count > 0 ? shows : held.Item3.Values.ToList()));
            return null;
        }
        // NO NAME HAS THE PART TODAY, and Revit does go by one, or nothing was there to
        // ask it with: a filter made for later, kept and said, as a whole name nothing has is.
        var byPart = textRule(pid, op, said);
        if (byPart == null) return null;
        var noneYet = string.Format("'{0}' - no name there {1} '{2}' today. {3}", labelOf(pid), plain, said,
            held.Item3.Count == 0 ? "Nothing in these categories holds one now" : "It holds: " + nearNames(said, held.Item3.Values.ToList()))
            + laterByName(op, byParts);
        notCalled[pid + "\n" + said] = noneYet;
        valueNotes.Add(noneYet);
        return asTest(byPart);
    }
    if (part)
    {
        factoryProblem = string.Format("{0}, and '{1}' is for text. It takes equals, does not equal{2} or has no value", where, op,
            kind == "a number" || kind == "a whole number"
                ? ", is greater than, is greater than or equal to, is less than, is less than or equal to" : "");
        return null;
    }
    if (comparesOrder(op) && (kind == "yes or no" || kind == "a workset"))
    {
        factoryProblem = string.Format("{0}, so '{1}' means nothing there. It takes equals, does not equal or has no value", where, op);
        return null;
    }

    if (kind == "an element")
    {
        var called = elementCalled(pid, said);
        var meant = called.Item1;
        var note = "'" + labelOf(pid) + "' - " + called.Item2;
        if (comparesOrder(op))
        {
            // Above and below need one level that is there.
            if (meant.Count == 1 && doc.GetElement(meant[0]) is Level) return asTest(typedRule(pid, op, meant[0]));
            factoryProblem = meant.Count == 0 || meant.All(id => doc.GetElement(id) is Level) ? note
                : string.Format("'{0}' does not hold a level, and only levels are above or below one another. "
                    + "It takes equals, does not equal or has no value", labelOf(pid));
            return null;
        }
        if (meant.Count == 0)
        {
            // A NAME NOTHING HAS TODAY: a filter made for later, which only the
            // name as text can be - there is no element to point at. Whether
            // Revit will find one by it is asked with a name it holds now.
            var byName = textRule(pid, op, said);
            if (byName == null) { factoryProblem = note + ". " + factoryProblem; return null; }
            note += laterByName(op, findsByName(pid, "equals"));
            notCalled[pid + "\n" + said] = note;
            valueNotes.Add(note);
            return asTest(byName);
        }
        var each = meant.Select(id => typedRule(pid, op, id)).ToList();
        if (each.Any(r => r == null)) return null;
        if (each.Count == 1) return asTest(each[0]);
        // ONE NAME, SEVERAL ELEMENTS: any of them for equals, none of them for
        // does not equal. The rules of one parameter filter are all to be met.
        valueNotes.Add(note);
        return op == "equals" ? (ElementFilter)new LogicalOrFilter(each.Select(r => asTest(r)).ToList()) : new ElementParameterFilter(each);
    }
    if (kind != "a number")
    {
        var whole = wholeCalled(pid, said);
        if (whole.Item1 == null) { factoryProblem = "'" + labelOf(pid) + "' - " + whole.Item2; return null; }
        return asTest(typedRule(pid, op, whole.Item1.Value));
    }

    var unit = unitOf(pid);
    if (!unit.Item1)
    {
        factoryProblem = string.Format("{0}, nothing in this model has one yet, and Revit would not say which unit it is in - "
            + "so '{1}' cannot be read. Make the filter once the model has such an element", where, said);
        return null;
    }
    var number = 0.0;
    var read = false;
    try
    {
        read = unit.Item2 == null
            ? double.TryParse(said, System.Globalization.NumberStyles.Float, invariant, out number)
#if REVIT2020 || REVIT2021
            : UnitFormatUtils.TryParse(doc.GetUnits(), (UnitType)unit.Item2, said, out number);
#else
            : UnitFormatUtils.TryParse(doc.GetUnits(), (ForgeTypeId)unit.Item2, said, out number);
#endif
    }
    catch (Exception) { read = false; }
    if (!read || double.IsNaN(number) || double.IsInfinity(number))
    {
        factoryProblem = string.Format("{0}, and Revit does not read '{1}' as one. Give the number in the unit the project "
            + "shows, or with its unit - this project writes one as {2}", where, said, printed(pid, 1.0, false));
        return null;
    }
    // A value that only SHOWS the same is another number to Revit, and is said.
    if (!comparesOrder(op))
    {
        var shownAs = printed(pid, number, false);
        var alike = held.Item5.Keys.Where(h => Math.Abs(h - number) > nearTo(number) && printed(pid, h, false) == shownAs).ToList();
        if (alike.Count > 0)
            valueNotes.Add(string.Format("{0} other value(s) of '{1}' also show as {2} but are not exactly that number ({3}), and "
                + "'{4}' goes by the number, not by what shows", alike.Count, labelOf(pid), shownAs,
                string.Join(", ", alike.Take(3).Select(h => printed(pid, h, true))), op));
    }
    return asTest(typedRule(pid, op, number));
};

// A rule Revit holds on a number, a whole number or an element, in the Filters
// dialog's words after the parameter's name. Null for a rule of another kind.
Func<FilterRule, bool, string> typedWords = (rule, inverted) =>
{
    var numeric = rule as FilterNumericValueRule;
    if (numeric == null) return null;
    var evaluator = numeric.GetEvaluator();
    var verb = evaluator == null ? "?" : evaluator.GetType().Name;
    verb = verb == "FilterNumericEquals" ? (inverted ? "does not equal" : "equals")
        : (inverted ? "NOT " : "") + (verb == "FilterNumericGreater" ? "is greater than"
            : verb == "FilterNumericGreaterOrEqual" ? "is greater than or equal to"
            : verb == "FilterNumericLess" ? "is less than"
            : verb == "FilterNumericLessOrEqual" ? "is less than or equal to" : verb);
    var pid = rule.GetRuleParameter();
    var asDouble = rule as FilterDoubleRule;
    if (asDouble != null) return verb + " " + numberWords(pid, asDouble.RuleValue);
    var asId = rule as FilterElementIdRule;
    if (asId != null)
    {
        var target = doc.GetElement(asId.RuleValue);
        // A type with its family: two families can have a type of one name.
        var type = target is MEPSystemType ? null : target as ElementType;
        return verb + " '" + (target == null ? "(id " + asId.RuleValue + ")"
            : type != null && !string.IsNullOrEmpty(type.FamilyName) ? type.FamilyName + ": " + type.Name : target.Name) + "'";
    }
    var asWhole = rule as FilterIntegerRule;
    if (asWhole == null) return null;
    var held = heldBy(pid);
    var word = held.Item4.ContainsKey(asWhole.RuleValue) ? held.Item4[asWhole.RuleValue] : "";
    if (held.Item1 == "yes or no") word = asWhole.RuleValue == 0 ? "No" : "Yes";
    if (held.Item1 == "a workset")
        try
        {
            foreach (var workset in new FilteredWorksetCollector(doc).OfKind(WorksetKind.UserWorkset))
                if (workset.Id.IntegerValue == asWhole.RuleValue) word = workset.Name;
        }
        catch (Exception) { }
    var plainNumber = asWhole.RuleValue.ToString(invariant);
    return verb + " " + (word.Length > 0 && word != plainNumber ? "'" + word + "'" : plainNumber);
};

// What to say of a filter that catches nothing while its categories have
// elements: a wrong value reads just like a filter made for later. "" is nothing.
Func<string, ElementId, string, string> caughtNothing = (filterCalled, pid, said) =>
{
    var there = new FilteredElementCollector(doc).WherePasses(new ElementMulticategoryFilter(new List<ElementId>(lookIn)))
        .WhereElementIsNotElementType().GetElementCount();
    if (there == 0) return "";
    var absent = "";
    if (pid != null && notCalled.TryGetValue(pid + "\n" + said, out absent))
    {
        valueNotes.Remove(absent);
        return string.Format("'{0}' CATCHES NOTHING TODAY, though this model has {1} element(s) in its categories: {2}", filterCalled, there, absent);
    }
    var held = pid == null ? null : heldBy(pid);
    var reads = held == null ? new List<string>()
        : held.Item1 == "a number" ? held.Item5.Keys.OrderBy(h => h).Select(h => printed(pid, h, false)).Distinct().ToList()
        : held.Item3.Values.Concat(held.Item4.Values).Where(w => w.Length > 0).Distinct().OrderBy(w => w, StringComparer.OrdinalIgnoreCase).ToList();
    return string.Format("'{0}' CATCHES NOTHING TODAY, though this model has {1} element(s) in its categories. Right for a filter "
        + "made for later; if not, check the value{2}", filterCalled, there, reads.Count == 0 ? ""
            : " - '" + labelOf(pid) + "' there reads " + string.Join(", ", reads.Take(8)) + (reads.Count > 8 ? ", ..." : ""));
};
// ==== END OF WHAT A PARAMETER HOLDS ==========================================

// A filter's rules in words. The read-back's are Revit's Filters dialog words
// with each parameter by the label it shows - the same words
// CREATE_VIEW_FILTERS_BY_RULE's read-back gives for every rule it can make,
// and this one also says OR, and NOT for a filter Revit holds inverted, which
// only a filter made elsewhere has. `exact` gives a KEY instead: each
// parameter by its id, as text, each evaluator by its class, and the
// case-sensitive tick where a release has one - so two parameters that share a
// label ("Type Name" is two built-in ones) are never taken for one. The key is
// what "already so" is judged by (a review of version 2's first draft found
// the words alone let a rule moved onto the other "Type Name" read as already
// so, 2026-10-16).
Func<ElementFilter, bool, bool, string> ruleWords = null;
ruleWords = (held, exact, top) =>
{
    if (held == null) return "NONE";
    var parts = new List<string>();
    var join = " AND ";

    var logical = held as ElementLogicalFilter;
    var byParameter = held as ElementParameterFilter;
    if (logical != null)
    {
        if (held is LogicalOrFilter) join = " OR ";
        // A group of ONE says its child as the child would at this level, so a
        // filter Revit wraps in a single group gains no brackets.
        var inners = new List<ElementFilter>();
        foreach (var inner in logical.GetFilters()) if (inner != null) inners.Add(inner);
        foreach (var inner in inners) parts.Add(ruleWords(inner, exact, top && inners.Count == 1));
    }
    else if (byParameter != null)
    {
        foreach (var outerRule in byParameter.GetRules())
        {
            // A "does not" rule is held as the positive one, inverted.
            var heldRule = outerRule;
            var inverted = false;
            var inverse = outerRule as FilterInverseRule;
            if (inverse != null && inverse.GetInnerRule() != null)
            {
                heldRule = inverse.GetInnerRule();
                inverted = true;
            }

            var parameterText = "?";
            try
            {
                var parameterId = heldRule.GetRuleParameter();
                parameterText = exact || !parameterLabel.ContainsKey(parameterId)
                    ? parameterId.ToString()
                    : parameterLabel[parameterId];
            }
            catch { }

            var heldText = heldRule as FilterStringRule;
            string typedSaid = null;
            if (!exact) try { typedSaid = typedWords(heldRule, inverted); } catch { }
            if (exact)
            {
                var key = string.Format("{0}:{1}{2}", parameterText, inverted ? "!" : "", heldRule.GetType().Name);
                if (heldText != null)
                {
                    var evaluator = heldText.GetEvaluator();
                    var tick = "";
                    try
                    {
                        var caseSensitive = heldText.GetType().GetProperty("CaseSensitive");
                        if (caseSensitive != null) tick = ":" + caseSensitive.GetValue(heldText, null);
                    }
                    catch { }
                    key += string.Format(":{0}{1}:'{2}'", evaluator == null ? "?" : evaluator.GetType().Name,
                        tick, heldText.RuleString);
                }
                // VERSION 4: a number, a whole number or an element by its value too.
                var numeric = heldRule as FilterNumericValueRule;
                if (numeric != null)
                {
                    var evaluator = numeric.GetEvaluator();
                    var asDouble = heldRule as FilterDoubleRule;
                    var asWhole = heldRule as FilterIntegerRule;
                    var asId = heldRule as FilterElementIdRule;
                    key += ":" + (evaluator == null ? "?" : evaluator.GetType().Name) + ":"
                        + (asDouble != null ? asDouble.RuleValue.ToString("R", invariant) + "~" + asDouble.Epsilon.ToString("R", invariant)
                            : asWhole != null ? asWhole.RuleValue.ToString(invariant) : asId != null ? asId.RuleValue.ToString() : "?");
                }
                parts.Add(key);
            }
            else if (typedSaid != null) parts.Add(parameterText + " " + typedSaid);
            else if (heldText != null)
            {
                // Revit's Filters dialog words, not the evaluator's class name.
                var evaluator = heldText.GetEvaluator();
                var verb = evaluator == null ? "?" : evaluator.GetType().Name;
                if (verb == "FilterStringEquals") verb = inverted ? "does not equal" : "equals";
                else if (verb == "FilterStringContains") verb = inverted ? "does not contain" : "contains";
                else if (verb == "FilterStringBeginsWith") verb = inverted ? "does not begin with" : "begins with";
                else if (verb == "FilterStringEndsWith") verb = inverted ? "does not end with" : "ends with";
                else verb = (inverted ? "NOT " : "") + (verb == "FilterStringGreater" ? "is greater than"
                    : verb == "FilterStringGreaterOrEqual" ? "is greater than or equal to"
                    : verb == "FilterStringLess" ? "is less than"
                    : verb == "FilterStringLessOrEqual" ? "is less than or equal to" : verb);
                parts.Add(string.Format("{0} {1} '{2}'", parameterText, verb, heldText.RuleString));
            }
            else if (heldRule is HasNoValueFilterRule)
            {
                // VERSION 3: the Filters dialog's words for the rule this card
                // can now make.
                parts.Add(string.Format("{0} {1}", parameterText, inverted ? "has a value" : "has no value"));
            }
            else
            {
                parts.Add(string.Format("{0} ({1}{2})", parameterText, inverted ? "NOT " : "",
                    heldRule.GetType().Name));
            }
        }
    }
    else
    {
        parts.Add(held.GetType().Name);
    }

    // The order of the rules in a group means nothing, so the key has none.
    if (exact) parts.Sort(StringComparer.Ordinal);
    var said = parts.Count == 0 ? "NONE"
        : parts.Count == 1 ? parts[0]
        : top ? string.Join(join, parts)
        : "(" + string.Join(join, parts) + ")";

    var invertedFilter = false;
    try { invertedFilter = held.Inverted; } catch { }
    return invertedFilter ? "NOT (" + said + ")" : said;
};
Func<ElementFilter, string> describeRule = held => ruleWords(held, false, true);
Func<ElementFilter, string> ruleKey = held => ruleWords(held, true, true);

// How many conditions a filter's rule holds - the rules inside every logical
// filter, each rule one, and anything else one.
Func<ElementFilter, int> conditionCount = null;
conditionCount = held =>
{
    if (held == null) return 0;
    var logical = held as ElementLogicalFilter;
    if (logical != null)
    {
        var count = 0;
        foreach (var inner in logical.GetFilters()) count += conditionCount(inner);
        return count;
    }
    var byParameter = held as ElementParameterFilter;
    return byParameter != null ? byParameter.GetRules().Count : 1;
};

// ---- what each filter will hold, worked out before anything is set --------

var plan = new Dictionary<ParameterFilterElement, List<ElementId>>();
var newRule = new Dictionary<ParameterFilterElement, ElementFilter>();
var refusals = new List<string>();
// "category - reason" -> the filters it was left out of, so one reason shared by
// every filter is said once.
var leftOutOf = new Dictionary<string, List<string>>();
var leftOutOrder = new List<string>();
// One rule per parameter, so filters testing the same one share it.
var builtRule = new Dictionary<ElementId, ElementFilter>();
var builtOn = new Dictionary<ElementId, string>();   // the value each was built on

if (refused.Length == 0 && targets.Count > 0)
{
    foreach (var filter in targets)
    {
        var current = new List<ElementId>(filter.GetCategories());

        // A rename alone asks nothing of the categories or the rule.
        if (categoryIds.Count == 0 && !changingRule)
        {
            plan[filter] = current;
            continue;
        }

        var keepingCategories = categoryIds.Count == 0;
        var candidates = keepingCategories ? current : categoryIds;
        ElementFilter rule = filter.GetElementFilter();
        ICollection<ElementId> tested = filter.GetElementFilterParameters();
        var reasons = new List<KeyValuePair<ElementId, string>>();
        var pool = new List<ElementId>(candidates);

        if (changingRule)
        {
            ElementId ruleParameter = null;
            if (wanted.Length == 0)
            {
                // The parameter the filter's rule tests today, kept - only when
                // the rule is ONE condition. Two conditions on one parameter
                // ("equals SA OR equals EA") would be replaced by one, which the
                // modeller did not say; naming the parameter says it.
                var count = tested == null ? 0 : tested.Count;
                var conditions = conditionCount(rule);
                if (count != 1 || conditions != 1)
                {
                    refusals.Add(count != 1
                        ? string.Format("'{0}' - its rule tests {1} parameters, so the new rule's parameter has "
                            + "to be named", filter.Name, count == 0 ? "no" : count.ToString())
                        : string.Format("'{0}' - its rule has {1} conditions ({2}); name the parameter, and the "
                            + "new rule replaces all of them", filter.Name, conditions, describeRule(rule)));
                    continue;
                }
                foreach (var parameterId in tested) ruleParameter = parameterId;
            }
            else
            {
                // Each category asked on its own whether it may be filtered by a
                // parameter of that name, then the one they share.
                pool.Clear();
                foreach (var categoryId in candidates)
                {
                    if (allowedProblem.ContainsKey(categoryId))
                    {
                        reasons.Add(new KeyValuePair<ElementId, string>(categoryId, allowedProblem[categoryId]));
                        continue;
                    }
                    var answers = false;
                    foreach (var parameterId in allowedBy[categoryId])
                    {
                        if (answersToName(parameterId)) { answers = true; break; }
                    }
                    if (answers) pool.Add(categoryId);
                    else reasons.Add(new KeyValuePair<ElementId, string>(categoryId,
                        string.Format("it cannot be filtered by '{0}'", wanted)));
                }

                if (pool.Count > 0)
                {
                    ICollection<ElementId> common = null;
                    var why = "";
                    try { common = ParameterFilterUtilities.GetFilterableParametersInCommon(doc, pool); }
                    catch (Exception ex) { why = ex.Message; }

                    var matching = new List<ElementId>();
                    if (common != null)
                        foreach (var parameterId in common) if (answersToName(parameterId)) matching.Add(parameterId);

                    if (common == null)
                    {
                        refusals.Add(string.Format("'{0}' - Revit would not list the parameters its categories "
                            + "share: {1}", filter.Name, why));
                        continue;
                    }
                    if (matching.Count == 0)
                    {
                        refusals.Add(string.Format("'{0}' - every category can be filtered by a parameter called "
                            + "'{1}', but not by the SAME one, and a rule is built on one", filter.Name, wanted));
                        continue;
                    }
                    if (matching.Count > 1)
                    {
                        var described = new List<string>();
                        foreach (var parameterId in matching)
                        {
                            described.Add(builtInName.ContainsKey(parameterId)
                                ? string.Format("'{0}' (built in, {1})", parameterLabel[parameterId],
                                    builtInName[parameterId])
                                : string.Format("'{0}' (a project or shared parameter)", parameterLabel[parameterId]));
                        }
                        refusals.Add(string.Format("'{0}' - '{1}' names {2} different parameters on its "
                            + "categories: {3}. Type the built-in one by its Revit name to choose it",
                            filter.Name, wanted, matching.Count, string.Join(", ", described)));
                        continue;
                    }
                    ruleParameter = matching[0];
                }
            }

            if (ruleParameter != null)
            {
                if (!builtRule.ContainsKey(ruleParameter))
                {
                    // The order operators, now that the parameter is known (version 4).
                    var order = ruleText == ruleValue ? orderIn(ruleParameter, ruleValue) : null;
                    ElementFilter made = null;
                    if (order != null && order.Item2.Length == 0)
                        factoryProblem = string.Format("'{0}' is an operator with nothing after it - write what it should "
                            + "compare with, \"{0} 300\"", ruleValue);
                    else
                        made = ruleFor(ruleParameter, order == null ? ruleOperator : order.Item1, order == null ? ruleText : order.Item2);
                    builtRule[ruleParameter] = made;
                    builtOn[ruleParameter] = order == null ? ruleText : order.Item2;
                    if (made == null)
                    {
                        refusals.Add(string.Format("'{0}' - {1}", filter.Name, factoryProblem));
                        continue;
                    }
                }
                if (builtRule[ruleParameter] == null) continue;
                rule = builtRule[ruleParameter];
                tested = new List<ElementId>();
                tested.Add(ruleParameter);
            }
        }

        // Each category left in the running, asked whether it may be filtered by
        // every parameter the rule tests, then put to Revit's own test.
        var keep = new List<ElementId>();
        foreach (var categoryId in pool)
        {
            if (allowedProblem.ContainsKey(categoryId))
            {
                reasons.Add(new KeyValuePair<ElementId, string>(categoryId, allowedProblem[categoryId]));
                continue;
            }

            var missing = new List<string>();
            if (tested != null)
            {
                foreach (var parameterId in tested)
                {
                    if (parameterId == null || allowedBy[categoryId].Contains(parameterId)) continue;
                    missing.Add("'" + (parameterLabel.ContainsKey(parameterId)
                        ? parameterLabel[parameterId] : parameterId.ToString()) + "'");
                }
            }

            if (missing.Count > 0)
            {
                reasons.Add(new KeyValuePair<ElementId, string>(categoryId,
                    "it cannot be filtered by " + string.Join(" or ", missing)));
                continue;
            }

            if (rule != null)
            {
                var alone = new HashSet<ElementId>();
                alone.Add(categoryId);
                var acceptable = false;
                var why = "";
                try
                {
                    acceptable = ParameterFilterElement.ElementFilterIsAcceptableForParameterFilterElement(
                        doc, alone, rule);
                }
                catch (Exception ex) { why = ": " + ex.Message; }

                if (!acceptable)
                {
                    reasons.Add(new KeyValuePair<ElementId, string>(categoryId, (changingRule
                        ? "Revit rejects the new rule for it" : "Revit rejects this filter's rule for it") + why));
                    continue;
                }
            }

            keep.Add(categoryId);
        }

        if (keepingCategories && reasons.Count > 0)
        {
            // A new rule that does not fit a category the filter holds: leaving
            // that category out would take off one nobody mentioned.
            var said = new List<string>();
            foreach (var reason in reasons)
                said.Add(string.Format("{0} - {1}", categoryName[reason.Key], reason.Value));
            refusals.Add(string.Format("'{0}' - the new rule cannot apply to every category it holds: {1}. "
                + "Give the categories it should hold instead", filter.Name, string.Join("; ", said)));
            continue;
        }

        foreach (var reason in reasons)
        {
            var key = string.Format("{0} - {1}", categoryName[reason.Key], reason.Value);
            if (!leftOutOf.ContainsKey(key))
            {
                leftOutOf[key] = new List<string>();
                leftOutOrder.Add(key);
            }
            leftOutOf[key].Add(filter.Name);
        }

        if (keep.Count == 0)
        {
            refusals.Add(string.Format("'{0}' left exactly as it was - none of the categories given "
                + "can take its {1}rule, and a filter is never emptied", filter.Name,
                changingRule ? "new " : ""));
            continue;
        }

        if (rule != null)
        {
            var together = false;
            var why = "";
            try
            {
                together = ParameterFilterElement.ElementFilterIsAcceptableForParameterFilterElement(
                    doc, new HashSet<ElementId>(keep), rule);
            }
            catch (Exception ex) { why = ": " + ex.Message; }

            if (!together)
            {
                refusals.Add(string.Format("'{0}' left exactly as it was - Revit accepts its {1}rule for "
                    + "each category alone but not for all of them together{2}", filter.Name,
                    changingRule ? "new " : "", why));
                continue;
            }
        }

        plan[filter] = keep;
        if (changingRule) newRule[filter] = rule;
    }

    foreach (var key in leftOutOrder)
    {
        leftOut.Add(leftOutOf[key].Count == targets.Count
            ? key
            : string.Format("{0} (for {1})", key, string.Join(", ", leftOutOf[key])));
    }
}

// A new name or a new rule is all or nothing: one filter that cannot take it,
// or one name that is no rule-based filter here - a typo - leaves every filter
// as it was.
var allOrNothing = (renameTo.Length > 0 || changingRule) && (refusals.Count > 0 || notFound.Count > 0);
if (allOrNothing)
{
    plan.Clear();
    newRule.Clear();
}

// ---- change, then read every named filter back out of Revit ----------------

if (refused.Length == 0 && targets.Count > 0)
{
    var lines = new List<string>();

    foreach (var filter in targets)
    {
        var state = "left as it was";
        if (plan.ContainsKey(filter))
        {
            var oldName = filter.Name;
            var currentSet = new HashSet<ElementId>(filter.GetCategories());
            var categoriesChange = !currentSet.SetEquals(plan[filter]);
            var ruleChange = newRule.ContainsKey(filter)
                && ruleKey(filter.GetElementFilter()) != ruleKey(newRule[filter]);
            var nameChange = renameTo.Length > 0 && oldName != renameTo;

            if (!categoriesChange && !ruleChange && !nameChange)
            {
                alreadySet.Add(oldName);
                state = "already so, not changed";
            }
            else
            {
                // Not caught, on purpose - see the header. Both changing: the old
                // rule may not fit the new categories nor the new rule the old
                // ones, so the rule is cleared, the categories set, then the rule.
                if (ruleChange && categoriesChange)
                {
                    filter.ClearRules();
                    filter.SetCategories(plan[filter]);
                    if (!filter.SetElementFilter(newRule[filter]))
                        throw new InvalidOperationException(string.Format("Revit would not set the new rule on "
                            + "'{0}', though it passed every check first - nothing is kept", oldName));
                }
                else if (ruleChange)
                {
                    if (!filter.SetElementFilter(newRule[filter]))
                        throw new InvalidOperationException(string.Format("Revit would not set the new rule on "
                            + "'{0}', though it passed every check first - nothing is kept", oldName));
                }
                else if (categoriesChange)
                {
                    filter.SetCategories(plan[filter]);
                }
                if (nameChange) filter.Name = renameTo;

                changed.Add(filter);
                var what = new List<string>();
                if (nameChange) what.Add(string.Format("renamed from '{0}'", oldName));
                if (categoriesChange) what.Add("categories set");
                if (ruleChange) what.Add("rule set");
                state = "changed - " + string.Join(", ", what);
            }
        }

        var heldCategories = new List<string>();
        var heldIds = new List<ElementId>(filter.GetCategories());
        foreach (var categoryId in heldIds)
        {
            var label = categoryId.ToString();
            try
            {
                var category = Category.GetCategory(doc, categoryId);
                if (category != null) label = category.Name;
            }
            catch { }
            heldCategories.Add(label);
        }
        heldCategories.Sort(StringComparer.OrdinalIgnoreCase);

        var held = filter.GetElementFilter();

        // What the rule, as Revit holds it, catches in the model today.
        var perCategory = new List<string>();
        var total = 0;
        if (held != null)
        {
            foreach (var categoryId in heldIds)
            {
                var single = new List<ElementId>();
                single.Add(categoryId);
                var count = new FilteredElementCollector(doc)
                    .WherePasses(new ElementMulticategoryFilter(single))
                    .WhereElementIsNotElementType()
                    .WherePasses(held)
                    .GetElementCount();
                total += count;
                if (count > 0)
                {
                    var label = categoryId.ToString();
                    try
                    {
                        var category = Category.GetCategory(doc, categoryId);
                        if (category != null) label = category.Name;
                    }
                    catch { }
                    perCategory.Add(string.Format("{0} {1}", label, count));
                }
            }
            // A new rule that catches nothing is said, as CREATE_VIEW_FILTER says it.
            if (total == 0 && newRule.ContainsKey(filter))
            {
                ElementId only = null;
                foreach (var parameterId in filter.GetElementFilterParameters()) only = parameterId;
                var empty = caughtNothing(filter.Name, only, only != null && builtOn.ContainsKey(only) ? builtOn[only] : "");
                if (empty.Length > 0) valueNotes.Insert(0, empty);
            }
        }

        lines.Add(string.Format("'{0}' ({1}): categories {2}; rule {3}; catches {4} element(s) in "
            + "the model today{5}", filter.Name, state, string.Join(", ", heldCategories),
            describeRule(held), total,
            perCategory.Count == 0 ? "" : " (" + string.Join(", ", perCategory) + ")"));
    }

    readBack = string.Join(" | ", (allOrNothing ? new List<string>() : valueNotes).Distinct().Concat(lines));

    var said = new List<string>();
    if (allOrNothing)
    {
        said.Add(string.Format("NOTHING WAS CHANGED - a new name or rule changes every filter named or "
            + "none{0}", refusals.Count == 0 ? ", and a name below is not one" : ": " + string.Join("; ", refusals)));
    }
    else
    {
        said.AddRange(refusals);
    }
    if (leftOut.Count > 0)
    {
        said.Add(string.Format("left out and NOT set: {0}", string.Join("; ", leftOut)));
    }
    if (notFound.Count > 0)
    {
        said.Add(string.Format("not a rule-based filter here: {0}", string.Join("; ", notFound)));
    }
    refused = string.Join(". ", said);
}
