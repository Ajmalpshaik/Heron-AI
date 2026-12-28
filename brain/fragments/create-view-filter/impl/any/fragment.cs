// NOT STANDALONE. Assumes `doc`, `view`, `filterName`, `categoryIds`,
// `parameterName`, `matchValue`, `moreRules`, `combine`, `colour`,
// `elements`, `perValue` and `namePrefix` are in scope; leaves `created`,
// `createdIds`, `readBack`, `alreadyExists`, `cannotFilter`, `refused`,
// `valuesFound`, `droppedCategories` and `leftOut` behind.
//
// VERSION 8 (2026-12-28, row 5b-3052) - A PART OF A NAME NOTHING HAS TODAY, with
// contains, begins with or ends with on a type or the like, makes the filter again
// and is said to catch nothing today, as in version 6; version 7 refused it. ONLY WHERE
// REVIT GOES BY A PART OF A NAME, asked with a name the parameter holds. On a wall's
// Base Constraint it does not (Revit 2024: a level Attic with a wall on it, and nothing
// caught), so such a rule could never catch one and is refused, whatever the names are.
//
// VERSION 7 (2026-12-28, row 5b-2920) - THE RULE FOLLOWS WHAT THE PARAMETER
// HOLDS. Until then every rule was a TEXT rule, and a text rule on a size
// catches nothing: Ducts, Width, 300 was KEPT with two such ducts in the model
// and none of them in it. Now a number is read in the project's unit or the one
// written ("300", "300 mm", "1' 0""), a yes/no takes yes or no, a level, a type,
// a phase or a workset is found by its name, and the rule Revit gets is a
// number, a whole number or an element. WHAT IS NOT ONE IS REFUSED before
// anything is made. A TEXT parameter is as it was, "Mark equals 100" too: the
// parameter decides and never the look of the value.
//
//   A NAME NOTHING HAS TODAY, for a type, a level or the like, is kept as version
//   6 kept it: a text rule on the name, said first as one that catches nothing. A
//   NAME TWO TYPES SHARE takes both, as it did: a rule on each, held as one unit
//   beside `moreRules`, and the answer names them.
//
//   THE ORDER OPERATORS - is greater than, is greater than or equal to, is less
//   than, is less than or equal to, and > >= < <= - on numbers and levels. On
//   text the dialog's four words work as they do in the dialog, by the letters;
//   a value that merely starts with > stays the text to match, as it was.
//
//   ONE FILTER PER VALUE goes by the held number, not by what shows. Two values
//   a rounding apart are one filter; two that only SHOW the same (300.2 and
//   300.4) are two, each named with the number it holds.
//
//   A NEW FILTER THAT CATCHES NOTHING while its categories have elements is
//   said first in `readBack`, with what the parameter reads there. It is kept: a
//   filter for later is a real job.
//
// VERSION 5 (2026-11-01) - CREATE_VIEW_FILTERS_BY_VALUE MERGED IN, on the
// owner's instruction ("make sure there is no duplicate tools"). ONE FILTER PER
// DISTINCT VALUE, THE VALUES READ OFF THE ELEMENTS - "a filter per system",
// "one for each fire zone" - asked for with `perValue` true and the elements
// handed in. What that card had that this lacked:
//
//   THE VALUES ARE READ OFF THE ELEMENTS, never typed: every distinct value of
//   the parameter across them, capitals ignored, because the rule ignores
//   them too. Each filter is named `namePrefix` and the value.
//
//   THE CATEGORIES COME FROM THE ELEMENTS when none are typed - the distinct
//   categories they belong to. THE OPPOSITE RULES, AND WHICH WAS KEPT WHERE:
//   a category TYPED that cannot take the rule STOPS THE CALL and is named, as
//   this card always did - the caller named it, so a filter without it is not
//   what was asked; a category DERIVED from the elements that cannot take the
//   rule is DROPPED AND NAMED in `droppedCategories`, as that card did -
//   nobody named it, and Revit rejects a filter whose categories hold one the
//   parameter does not apply to, so including it would lose every filter.
//
//   AN ELEMENT CARRYING THE NAME TWICE IS LEFT OUT - a shared or project
//   parameter bound beside a built-in one of the same name, where Revit's
//   lookup picks one "at random" in Autodesk's own words - and never gives a
//   value; so is one with no such parameter on it or on its type, and one
//   outside the categories typed. Each kind counted and named in `leftOut`
//   (D-54 s3, FRAGMENT-ISSUES 5b-203).
//
//   THE BLANK GROUP is a filter of its own, named "(no value)", so elements
//   with nothing in the parameter are not left plain - plain, in a coloured
//   drawing, reads as "not part of this". Its rule is THIS CARD's: "has no
//   value" (CreateHasNoValueParameterRule), where that card built an equals
//   rule on empty text.
//
//   THE COLOURS ARE STEPPED EVENLY ROUND THE HUE WHEEL, ONE PER FILTER, on
//   the view given - a fixed palette of six repeats on the seventh system and
//   two runs then look like one. So a `colour` beside perValue is refused:
//   one colour for every value is the opposite of the job. Left out with the
//   view too, the filters are made on no view, as typed filters are.
//
//   Everything else is this card's: a name already taken is skipped and
//   named, never overwritten; every filter's test is checked by Revit before
//   any filter exists; a name Revit cannot take stops the call before any is
//   made; and each new filter is read back. `moreRules` is refused beside
//   perValue, as it is beside several names.
//
// `filterName`, `matchValue` and `categoryIds` are OPTIONAL since version 5,
// because a perValue call names none of them - left out they read `none`,
// `none` and INVALID. A typed call that leaves one out is refused here, in
// words, as the binder refused it before; "equals none" matches the word.
//
// VERSION 4 (2026-11-01) - CREATE_VIEW_FILTERS_BY_RULE MERGED IN, on the
// owner's instruction. What it had that this lacked:
//
//   MANY FILTERS IN ONE CALL, ONE VALUE EACH. `filterName` is a list now,
//   comma separated, and `matchValue` holds one value per name in the same
//   order - "Supply Air, Return Air, Exhaust Air" with three values, divided
//   by this code (see the review fixes below). One name and one value mean
//   what they meant in version 3. moreRules belongs to ONE filter, and is
//   refused beside several names.
//
//   THE VIEW AND THE COLOUR ARE OPTIONAL, TOGETHER. Both left out, the filters
//   are made on NO view - the standards job, done the way a modeller does it
//   in Manage > Filters - and APPLY_VIEW_FILTER puts one on a view later. A
//   view with no colour, or a colour with no view, is refused before anything
//   is made: neither half alone is something this can finish.
//
//   CATEGORIES BY REVIT'S OWN NAME TOO - OST_DuctCurves beside "Ducts".
//   `categoryIds` is read as a list of BuiltInCategory, which the binder fills
//   from either spelling.
//
//   EVERY CATEGORY ASKED ON ITS OWN, and each that cannot take the rule NAMED
//   in `cannotFilter` - Revit cannot filter it at all
//   (GetAllFilterableCategories), or it has no parameter by that name. Revit
//   rejects a filter whose categories hold one the parameter does not apply
//   to, and rejects it whole, so one entry there means nothing was made.
//
//   PAIRING, BLANK, REPEAT AND NAME REFUSALS before Revit is asked anything:
//   as many values as names, none blank, no name twice, every name one
//   NamingUtils.IsValidName takes.
//
//   A NAME ALREADY TAKEN IS SKIPPED AND NAMED, NEVER OVERWRITTEN, and the
//   others are still made (`alreadyExists`). The clash scan reads every
//   FilterElement, so a SELECTION filter of the same name is seen too - both
//   live in one list and Revit throws on the duplicate. Version 3 scanned rule
//   filters only. Anything else that stops one filter stops all of them, before
//   any exists.
//
//   `readBack`: each new filter as Revit holds it - its categories, its rules
//   (a "does not" rule is held as a FilterInverseRule round the positive one,
//   and is unwrapped and said as "does not"), how many elements it catches in
//   the model today, and whether it is on the view with its colour.
//
// `created` is still ONE id - the filter made, or the first of several - so a
// caller of version 3 reads what it read; `createdIds` is every one.
//
// VERSION 4, REVIEW FIXES OF 2026-11-01 (the owner's rule: a merged card
// covers everything both old cards did):
//
//   A BLANK VALUE IS ASKED FOR IN WORDS - "has no value", or "is blank" -
//   the Filters dialog's own operator, built by Revit's
//   CreateHasNoValueParameterRule (in RevitAPI 2020 to 2027, read off the
//   reference assemblies). It catches elements whose parameter holds no
//   value. An EMPTY value is still refused, as both old cards refused it: a
//   value left out by accident must not make a filter that catches every
//   element with the parameter unset. "has no value Level 1" - the operator
//   with text after it - is refused, and "equals has no value" matches the
//   words. It works in moreRules too ("Comments has no value"). NOT COPIED
//   INTO SET_VIEW_FILTER_CATEGORIES, whose rule code is otherwise kept in
//   step with this by hand: that card is PROVEN, and its impl/ is changed
//   only with its own next version.
//
//   A COMMA INSIDE ONE VALUE NO LONGER SPLITS IT. `matchValue` is TEXT again,
//   as in version 3, and divided here rather than by the binder - the
//   binder's list rule (Parts() in RevitFragment.cs) splits on every comma
//   and has no quote or escape, so "Smith, John" arrived as two values and
//   one name, and was refused. Now: with ONE filter name the whole text is
//   the one value, commas and all, exactly as version 3 read it. With
//   several names it is divided at the commas, and a value holding a comma
//   is written in double quotes - Supply Air, "Return, Mixed" - which are
//   taken off. A value that is wholly in double quotes is taken as written
//   inside them in either case, so "does not contain" in quotes matches
//   those words rather than being read as an operator.
//
// VERSION 3 (2026-10-15): THE PARAMETER IS TYPED BY ITS NAME. Version 2 took
// `parameterId`, an ElementId the add-in binds by no name at all
// (FRAGMENT-ISSUES 5b-191), so every call was refused before it reached Revit.
// `parameterName` is the name Revit shows - "Type Name", "System
// Classification" - looked for among the parameters the filter's categories
// may ALL be filtered by (ParameterFilterUtilities), so no element has to
// exist. A name that means none of them, or two, is refused and nothing is
// made; a built-in parameter can also be typed by its Revit name,
// RBS_SYSTEM_CLASSIFICATION_PARAM, which is how one of two is chosen.
//
// AND `matchValue` MAY LEAD WITH AN OPERATOR, in the words of Revit's own
// Filters dialog, exactly as CREATE_VIEW_FILTERS_BY_RULE version 2 reads one:
// equals, does not equal, contains, does not contain, begins with, does not
// begin with, ends with, does not end with - "does not contain Level 1". No
// operator is equals, as versions 1 and 2 read it. "equals contains" matches
// the word itself; an operator with nothing after it is refused.
//
// MORE THAN ONE RULE (version 2, 2026-10-13, the gap fill). `moreRules` adds
// rules beside the first, "Parameter Name = value; Other Name contains text",
// each operator one of =, != or the eight words above; the parameter is found
// by name the same way as the first one's. `combine` "or" makes the filter
// match any rule; EMPTY or "and" makes it match all. EMPTY `moreRules` is the
// one rule alone.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16) and does not open one.
//
// A FILTER IS NOT AN OVERRIDE, and the difference decides whether the drawing
// still reads correctly next month. An override is stuck to the element ids it
// was given; a filter matches. A duct drawn next week on the right system comes
// out the right colour by itself, and on a drawing that gets reissued that is
// the entire reason to use one.
//
// THE RULE FACTORIES ARE REACHED BY REFLECTION, by method name. Each text rule
// has two spellings, read off the reference assembly for each release:
//
//   Create<Op>Rule(ElementId, string, bool)   2020 to 2025. REMOVED IN 2026
//                                             - the flag is case sensitivity
//   Create<Op>Rule(ElementId, string)         ADDED IN 2023
//
// Neither covers the whole span, and until version 3 this split on a REVIT20xx
// compile symbol. The add-in compiled fragments with NO release symbols until
// 2026-10-09 (FRAGMENT-ISSUES 5b-181), so on 2020 to 2022 it took the newer
// branch and failed; an add-in installed before that change still does. So the
// overload is picked at run time, as CREATE_VIEW_FILTERS_BY_RULE picks it: the
// two-argument one where it exists, otherwise the three-argument one passed
// `false`, NOT case sensitive.
//
// >> VERSION 2 PASSED `true` THERE, AND IT CHANGED ON PURPOSE. 2023 and later
// >> have nowhere to say, so a case-sensitive 2020 to 2022 could match
// >> different elements from the same filter on a newer Revit. `false` is what
// >> CREATE_VIEW_FILTERS_BY_RULE and CREATE_VIEW_FILTERS_BY_VALUE pass. Whether
// >> the two-argument form ignores capitals is still not measured - the test
// >> cases say so rather than this comment settling it.
//
// THE NAME IS CHECKED FIRST. A filter lives in the PROJECT, not in the view, so
// a duplicate name collides with something another view may be relying on -
// and Revit throws, after which the view has been modified and the filter has
// not been made. Every rule is built, and the whole filter tested against
// Revit's own acceptability check, before anything is created.

ElementId created = null;
var createdIds = new List<ElementId>();
string refused = null;
var readBack = "";
var alreadyExists = new List<string>();
var cannotFilter = new List<string>();
var valuesFound = new List<string>();
var droppedCategories = new List<string>();
var leftOut = new List<string>();

// Version 5: what leaving a need out reads as, and which road this call is.
Func<string, bool> isNone = text => string.Equals((text ?? "").Trim(), "none", StringComparison.OrdinalIgnoreCase);
var prefix = isNone(namePrefix) ? "" : (namePrefix ?? "");
var noValueGiven = isNone(matchValue) || (matchValue ?? "").Trim().Length == 0;
var handed = new List<Element>();
if (elements != null) foreach (var element in elements) if (element != null && element.IsValidObject) handed.Add(element);
// `moreRules` left out reads "none" (version 5): no more rules, as an empty
// one always meant.
if (isNone(moreRules)) moreRules = "";

// One name per filter and one value per name, in the same order (version 4).
// A single name and a single value bind as a list of one, so every call
// version 3 took is still taken.
var names = new List<string>();
if (filterName != null)
    foreach (var givenName in filterName) names.Add((givenName ?? "").Trim());
// LEFT OUT reads as the one name "none" (version 5) - no name given.
if (names.Count == 1 && isNone(names[0])) names.Clear();
var namesGiven = names.Count > 0;

// THE VALUES, DIVIDED HERE AND NOT BY THE BINDER (review fix, 2026-11-01).
// One name: the whole text is its one value, commas and all - version 3's
// reading. Several: divided at each comma outside double quotes, an empty
// piece dropped as the binder drops one ("a,,b" is a typing slip).
var values = new List<string>();
var quoteProblem = "";
var valueText = noValueGiven ? "" : (matchValue ?? "").Trim();
if (perValue)
{
    // The values come from the elements, below; none is typed.
}
else if (names.Count <= 1)
{
    values.Add(valueText);
}
else
{
    var piece = new System.Text.StringBuilder();
    var inQuotes = false;
    foreach (var character in valueText)
    {
        // A quote right after a digit is an inch mark, 1' 0", and opens nothing
        // (version 7).
        if (character == '"' && (inQuotes || piece.Length == 0 || !char.IsDigit(piece[piece.Length - 1]))) inQuotes = !inQuotes;
        if (character == ',' && !inQuotes)
        {
            if (piece.ToString().Trim().Length > 0) values.Add(piece.ToString().Trim());
            piece.Length = 0;
            continue;
        }
        piece.Append(character);
    }
    if (piece.ToString().Trim().Length > 0) values.Add(piece.ToString().Trim());
    if (inQuotes)
        quoteProblem = "matchValue opens a double quote and never closes it - put a value that holds "
            + "a comma in double quotes, \"Return, Mixed\", and close it; nothing was made";
}

// A value wholly in double quotes - one pair, nothing outside it - is the text
// inside them, taken as written.
Func<string, string> unquoted = text =>
    text.Length >= 2 && text[0] == '"' && text[text.Length - 1] == '"'
        && text.IndexOf('"', 1) == text.Length - 1
        ? text.Substring(1, text.Length - 2)
        : text;

var wanted = (parameterName ?? "").Trim();

// The eight text rules the Filters dialog offers, longest first so "does not
// contain" is never read as something shorter, and the factory each one calls.
// `=` and `!=` are moreRules' short forms of equals and does not equal.
var operatorWords = new[]
{
    "does not begin with", "does not end with", "does not contain", "does not equal",
    "has no value", "begins with", "ends with", "is blank", "contains", "equals",
};
// THE OPERATORS THAT TAKE NO TEXT (review fix, 2026-11-01): the value IS the
// operator, and text after one is refused. "is blank" is the same rule in
// plainer words.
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
    { "!=", "CreateNotEqualsRule" },
    { "=", "CreateEqualsRule" },
    // VERSION 7. The four that compare order; on text they go by the letters.
    { "is greater than or equal to", "CreateGreaterOrEqualRule" },
    { "is less than or equal to", "CreateLessOrEqualRule" },
    { "is greater than", "CreateGreaterRule" },
    { "is less than", "CreateLessRule" },
};

// Each value's operator, read off its front. No operator is equals. The ones
// that compare order are read further down, once the parameter is known: on a
// text parameter "> 5" is the text to match (version 7).
var operators = new List<string>();
var texts = new List<string>();
var typedValues = new List<object>();
var noOperator = new List<bool>();
var bareOperator = "";
var noTextWithText = "";
foreach (var value in values)
{
    var valueOperator = "equals";
    var ruleText = unquoted(value);
    foreach (var word in operatorWords)
    {
        if (string.Equals(value, word, StringComparison.OrdinalIgnoreCase))
        {
            // "has no value" alone IS the rule; any other word alone has
            // nothing to match.
            if (noTextOperators.Contains(word)) { valueOperator = word; ruleText = ""; }
            else if (bareOperator.Length == 0) bareOperator = value;
            break;
        }
        if (value.StartsWith(word + " ", StringComparison.OrdinalIgnoreCase))
        {
            if (noTextOperators.Contains(word))
            {
                if (noTextWithText.Length == 0) noTextWithText = value;
                break;
            }
            valueOperator = word;
            ruleText = unquoted(value.Substring(word.Length).Trim());
            break;
        }
    }
    operators.Add(valueOperator);
    texts.Add(ruleText);
    typedValues.Add(null);
    noOperator.Add(ruleText == value);
}

// The categories, once each, with the name Revit shows for them (version 4:
// typed as Visibility/Graphics shows them OR by Revit's own name,
// OST_DuctCurves - the binder reads both into a BuiltInCategory).
var categoryList = new List<ElementId>();
var categoryName = new Dictionary<ElementId, string>();
if (categoryIds != null)
{
    foreach (var builtIn in categoryIds)
    {
        // LEFT OUT binds INVALID (version 5), which names no category.
        if (builtIn == BuiltInCategory.INVALID) continue;
        var categoryId = new ElementId(builtIn);
        if (categoryList.Contains(categoryId)) continue;
        categoryList.Add(categoryId);

        var shown = builtIn.ToString();
        try
        {
            var category = Category.GetCategory(doc, builtIn);
            if (category != null) shown = category.Name;
        }
        catch { }
        categoryName[categoryId] = shown;
    }
}

// THE CATEGORIES FROM THE ELEMENTS (version 5, from CREATE_VIEW_FILTERS_BY_
// VALUE), when perValue names none: the distinct categories they belong to.
var categoriesTyped = categoryList.Count > 0;
if (perValue && !categoriesTyped)
{
    foreach (var element in handed)
    {
        Category category = null;
        try { category = element.Category; } catch { category = null; }
        if (category == null || categoryList.Contains(category.Id)) continue;
        categoryList.Add(category.Id);
        categoryName[category.Id] = category.Name;
    }
}

// THE COLOUR, OR NONE (version 4). Three numbers 0 to 255, "255,0,0", or left
// out - which is "none", and goes with leaving the view out.
var colourWord = (colour ?? "").Trim();
var wantColour = colourWord.Length > 0
    && !string.Equals(colourWord, "none", StringComparison.OrdinalIgnoreCase);
Color paint = null;
var colourProblem = "";
if (wantColour)
{
    var channels = colourWord.Split(',').Select(c => c.Trim()).ToList();
    var bytes = new List<byte>();
    foreach (var channel in channels)
    {
        int number;
        if (int.TryParse(channel, System.Globalization.NumberStyles.Integer,
                         System.Globalization.CultureInfo.InvariantCulture, out number)
            && number >= 0 && number <= 255)
            bytes.Add((byte)number);
    }
    if (channels.Count == 3 && bytes.Count == 3) paint = new Color(bytes[0], bytes[1], bytes[2]);
    else colourProblem = "\"" + colourWord + "\" is not a colour - type three numbers from 0 to 255, "
        + "comma separated, \"255,0,0\" for red, or leave the colour out with the view";
}

// ---- what was asked for, checked before Revit is asked anything -----------

var repeated = "";
var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
foreach (var oneName in names)
{
    if (oneName.Length > 0 && !seen.Add(oneName)) { repeated = oneName; break; }
}

var badName = "";
foreach (var oneName in names)
{
    if (oneName.Length > 0 && !NamingUtils.IsValidName(oneName)) { badName = oneName; break; }
}

// VERSION 6: A VIEW WHOSE TEMPLATE OWNS ITS FILTERS IS REFUSED, AS
// COPY_VIEW_FILTERS BLOCKS ONE. Version 5 put the filters on it and read their
// colours back off it, and said nothing of the template - though the template
// takes them off when it reasserts (row 5b-1650). Whether the
// template owns them is read FROM THE TEMPLATE, as REORDER_VIEW_FILTERS does:
// the filters slot not among the parameters it leaves out of its control
// (row 5b-1854). A test that cannot be read is a refusal, never a pass.
string templateRefusal = null;
if (view != null && !view.IsTemplate && view.ViewTemplateId != ElementId.InvalidElementId)
{
    try
    {
        var owner = doc.GetElement(view.ViewTemplateId) as View;
        if (owner == null) throw new InvalidOperationException("its view template could not be found");
        var leftFree = new HashSet<ElementId>(owner.GetNonControlledTemplateParameterIds());
        if (!leftFree.Contains(new ElementId(BuiltInParameter.VIS_GRAPHICS_FILTERS)))
            templateRefusal = string.Format("the view template '{0}' controls the filters on '{1}', so a filter "
                + "put on the view itself would be taken off when the template reasserts. Nothing was made. "
                + "Leave the view and the colour out to make the filter on no view, then put it on the "
                + "template '{0}' with APPLY_VIEW_FILTER - every view following it gets it - or untick "
                + "V/G Overrides Filters in that template first", owner.Name, view.Name);
    }
    catch (Exception thrown)
    {
        templateRefusal = string.Format("Heron could not read whether the view template of '{0}' controls its "
            + "filters - Revit says: {1}. Nothing was made: a filter the template then takes off would not "
            + "stay", view.Name, thrown.Message);
    }
}

if (view != null && view.IsTemplate)
{
    refused = "a filter is put on a real view - a template is not one. Leave the view out to make "
            + "the filter on no view";
}
else if (templateRefusal != null)
{
    refused = templateRefusal;
}
else if (perValue)
{
    // ONE FILTER PER VALUE (version 5) - what it needs, checked first.
    if (handed.Count == 0)
        refused = "one filter per value reads the values off the elements, and none was handed in - select the "
                + "elements, or give the filters' names and values instead";
    else if (namesGiven || !noValueGiven)
        refused = "one filter per value names each filter after its value and reads the values off the elements - "
                + "leave filterName and matchValue out, and give namePrefix for the start of every name";
    else if (!string.IsNullOrWhiteSpace(moreRules))
        refused = "moreRules makes ONE filter that needs several rules to match, and one filter per value makes "
                + "several - make that filter in a call of its own; nothing was made";
    else if (wantColour || colourProblem.Length > 0)
        refused = "one filter per value gives EACH filter its own colour, stepped evenly round the hue wheel, so "
                + "one colour for all of them is refused - leave the colour out; nothing was made";
    else if (wanted.Length == 0)
        refused = "a filter needs a parameter to test, by the name Revit shows";
    else if (categoryList.Count == 0)
        refused = "none of the elements handed in belongs to a category, so there is nothing to filter";
}
else if (!namesGiven)
{
    refused = "a filter needs a name - it goes in the project's filter list, where other views will see it. "
            + "For one filter per value read off the elements, set perValue";
}
else if (noValueGiven)
{
    refused = "no value was given for the rule to match - type it, \"has no value\" to catch the elements whose "
            + "parameter is empty, or \"equals none\" to match the word none";
}
else if (view != null && !wantColour)
{
    refused = "a view was given and no colour - a filter put on a view here is coloured in the same "
            + "call, so give one (\"255,0,0\"), or leave the view out too and the filter is made on "
            + "no view. APPLY_VIEW_FILTER puts a filter that exists on a view with any settings";
}
else if (view == null && wantColour)
{
    refused = "a colour was given and no view to colour it in - give the view, or leave the colour "
            + "out too and the filter is made on no view";
}
else if (colourProblem.Length > 0)
{
    refused = colourProblem;
}
else if (names.Count == 0)
{
    refused = "a filter needs a name - it goes in the project's filter list, where "
            + "other views will see it";
}
else if (names.Count != values.Count)
{
    refused = string.Format("{0} filter name(s) and {1} value(s) were given - each filter needs "
        + "exactly one value, in the same order as the names", names.Count, values.Count);
}
else if (quoteProblem.Length > 0)
{
    refused = quoteProblem;
}
else if (names.Contains("") || values.Contains(""))
{
    refused = "a filter name or a value was blank - every filter needs both. To catch the elements "
            + "whose parameter is empty, say so: type the value as \"has no value\"";
}
else if (bareOperator.Length > 0)
{
    refused = string.Format("'{0}' is an operator with nothing after it - write what it should "
            + "match, \"{0} Level 1\", or \"equals {0}\" to match the word itself - nothing was made",
            bareOperator);
}
else if (noTextWithText.Length > 0)
{
    refused = string.Format("\"{0}\" - \"has no value\" and \"is blank\" take nothing after them; "
            + "they catch the elements whose parameter is empty. Type the operator alone, or \"equals "
            + "{0}\" to match those words - nothing was made", noTextWithText);
}
else if (Enumerable.Range(0, texts.Count).Any(i => texts[i] == "" && !noTextOperators.Contains(operators[i])))
{
    refused = "a value was an operator with nothing after it, or an empty pair of quotes - every "
            + "filter needs text to match, or \"has no value\" to catch an empty parameter";
}
else if (repeated.Length > 0)
{
    refused = string.Format("'{0}' was asked for twice - a filter name can be used once in a "
        + "project", repeated);
}
else if (badName.Length > 0)
{
    refused = string.Format("'{0}' cannot be a filter name - Revit does not allow characters "
        + "such as : ; [ ] {{ }} | < > ? ` ~ in a name", badName);
}
else if (categoryList.Count == 0)
{
    refused = "a filter needs at least one category to look at";
}
else if (wanted.Length == 0)
{
    refused = "a filter needs a parameter to test, by the name Revit shows - without one it "
            + "matches everything in the category, which is what SET_CATEGORY_GRAPHICS is for";
}
else if (names.Count > 1 && !string.IsNullOrWhiteSpace(moreRules))
{
    refused = "moreRules makes ONE filter that needs several rules to match, and " + names.Count
            + " filter names were given - make that filter in a call of its own; nothing was made";
}

// A project or shared parameter is an element and names itself; a built-in
// one's id is its enum value, whose label is the same on every release, where
// the property that holds the number changed.
Func<ElementId, string> labelOf = id =>
{
    var element = doc.GetElement(id);
    if (element != null) return element.Name;
    try { return LabelUtils.GetLabelFor((BuiltInParameter)(int)long.Parse(id.ToString())); } catch { return ""; }
};
Func<ElementId, string> builtInNameOf = id =>
{
    if (doc.GetElement(id) != null) return "";
    try { return ((BuiltInParameter)(int)long.Parse(id.ToString())).ToString(); } catch { return ""; }
};
Func<ElementId, string, bool> answersTo = (id, paramName) => id != null
    && (string.Equals(labelOf(id), paramName, StringComparison.OrdinalIgnoreCase)
        || string.Equals(builtInNameOf(id), paramName, StringComparison.OrdinalIgnoreCase));

// ---- each category, asked on its own (version 4) --------------------------
// Revit rejects a filter whose categories include ONE the parameter does not
// apply to, and rejects it whole - so every category is asked first, each that
// cannot be filtered by the parameter is NAMED, and nothing is made.

if (refused == null)
{
    ICollection<ElementId> filterable = null;
    try { filterable = ParameterFilterUtilities.GetAllFilterableCategories(); } catch { }

    var keptCategories = new List<ElementId>();
    foreach (var categoryId in categoryList)
    {
        var before = cannotFilter.Count;
        if (filterable != null && !filterable.Contains(categoryId))
        {
            cannotFilter.Add(string.Format("{0} - Revit cannot filter this category at all",
                categoryName[categoryId]));
            continue;
        }

        ICollection<ElementId> allowed = null;
        try
        {
            allowed = ParameterFilterUtilities.GetFilterableParametersInCommon(
                doc, new List<ElementId> { categoryId });
        }
        catch (Exception ex)
        {
            cannotFilter.Add(string.Format("{0} - Revit would not list what it can be filtered by: "
                + "{1}", categoryName[categoryId], ex.Message));
            continue;
        }

        if (allowed == null || !allowed.Any(id => answersTo(id, wanted)))
            cannotFilter.Add(string.Format("{0} - it cannot be filtered by '{1}'",
                categoryName[categoryId], wanted));
        if (cannotFilter.Count == before) keptCategories.Add(categoryId);
    }

    // A CATEGORY DERIVED FROM THE ELEMENTS IS DROPPED AND NAMED (version 5) -
    // nobody named it. A TYPED one stops the call, below, as it always did.
    if (perValue && !categoriesTyped && cannotFilter.Count > 0)
    {
        droppedCategories.AddRange(cannotFilter);
        cannotFilter.Clear();
        categoryList = keptCategories;
        if (categoryList.Count == 0)
            refused = string.Format("NOTHING WAS CREATED. None of the elements' categories can take a rule on '{0}': "
                + "{1}", wanted, string.Join("; ", droppedCategories));
    }

    if (cannotFilter.Count > 0)
    {
        refused = string.Format("NOTHING WAS CREATED. {0} of the {1} categories cannot take a rule on "
            + "'{2}': {3}. Revit rejects a filter whose categories include one the parameter does not "
            + "apply to, so take {4} out of the list and ask again",
            cannotFilter.Count, categoryList.Count, wanted, string.Join("; ", cannotFilter),
            cannotFilter.Count == 1 ? "it" : "them");
    }
}

// ---- one parameter the categories share, and the rules --------------------

ICollection<ElementId> shared = null;
if (refused == null)
{
    try { shared = ParameterFilterUtilities.GetFilterableParametersInCommon(doc, categoryList); }
    catch (Exception ex) { refused = "Revit would not list the parameters these categories share: " + ex.Message; }
}
if (shared == null) shared = new List<ElementId>();

// The ONE parameter a name means, or the reason it means none or two.
string parameterProblem = null;
Func<string, ElementId> parameterCalled = paramName =>
{
    parameterProblem = null;
    var found = shared.Where(id => answersTo(id, paramName)).ToList();
    if (found.Count == 1) return found[0];
    if (found.Count == 0)
    {
        parameterProblem = "no parameter the filter's categories share is called \"" + paramName
            + "\" - every category can be filtered by one of that name, but not by the SAME one";
    }
    else
    {
        var described = found.Select(id => builtInNameOf(id).Length > 0
            ? "'" + labelOf(id) + "' (built in, " + builtInNameOf(id) + ")"
            : "'" + labelOf(id) + "' (a project or shared parameter)").ToList();
        parameterProblem = found.Count + " parameters the filter's categories share are called \""
            + paramName + "\": " + string.Join(", ", described)
            + " - type the built-in one by its Revit name to choose it";
    }
    return null;
};

// A text rule, from the factory for its operator in whichever spelling this
// release has.
string factoryProblem = null;
Func<ElementId, string, string, FilterRule> textRule = (pid, op, ruleValue) =>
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
            ? withoutFlag.Invoke(null, new object[] { pid, ruleValue }) as FilterRule
            : withFlag.Invoke(null, new object[] { pid, ruleValue, false }) as FilterRule;
        if (made == null) factoryProblem = "Revit built no rule '" + op + " " + ruleValue + "'";
        return made;
    }
    catch (Exception ex)
    {
        factoryProblem = "Revit would not build the rule '" + op + " " + ruleValue + "': "
            + (ex.InnerException != null ? ex.InnerException.Message : ex.Message);
        return null;
    }
};

var lookIn = categoryList;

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

ElementId firstParameter = null;
string ruleProblem = null;
if (refused == null)
{
    firstParameter = parameterCalled(wanted);
    if (firstParameter == null) ruleProblem = parameterProblem;
}

// The operators that compare order, now that the parameter is known (version 7).
if (refused == null && ruleProblem == null)
{
    for (var index = 0; index < values.Count && ruleProblem == null; index++)
    {
        var order = noOperator[index] ? orderIn(firstParameter, values[index]) : null;
        if (order == null) continue;
        operators[index] = order.Item1;
        texts[index] = unquoted(order.Item2);
        if (texts[index].Length == 0)
            ruleProblem = string.Format("'{0}' is an operator with nothing after it - write what it should compare with, "
                + "\"{0} 300\"", values[index]);
    }
}

// ---- ONE FILTER PER VALUE: THE VALUES, READ OFF THE ELEMENTS (version 5) ----
// The parameter the categories share, read on each element - or on its type,
// for a type parameter - by its id, never by a name lookup that can pick one
// of two at random. An element carrying the name twice is left out.

if (perValue && refused == null && ruleProblem == null && firstParameter != null)
{
    var builtInName = builtInNameOf(firstParameter);
    var label = labelOf(firstParameter);
    ParameterElement asElement = doc.GetElement(firstParameter) as ParameterElement;
    Func<Element, Parameter> parameterOn = holder =>
    {
        if (holder == null) return null;
        try
        {
            if (builtInName.Length > 0)
                return holder.get_Parameter((BuiltInParameter)(int)long.Parse(firstParameter.ToString()));
            if (asElement != null && asElement.GetDefinition() != null) return holder.get_Parameter(asElement.GetDefinition());
        }
        catch { }
        return null;
    };

    var kept = new HashSet<ElementId>(categoryList);
    var byValue = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    // VERSION 7: a number, a yes/no or an element is told apart by what is HELD.
    var asText = heldBy(firstParameter).Item1 == "text";
    var byHeld = new Dictionary<object, string>();
    var hasBlank = false;
    int outside = 0, twice = 0, without = 0;
    foreach (var element in handed)
    {
        Category category = null;
        try { category = element.Category; } catch { category = null; }
        if (category == null || !kept.Contains(category.Id)) { outside++; continue; }
        if (label.Length > 0 && element.GetParameters(label).Count > 1) { twice++; continue; }

        var parameter = parameterOn(element);
        if (parameter == null)
        {
            Element type = null;
            try { type = doc.GetElement(element.GetTypeId()); } catch { type = null; }
            parameter = parameterOn(type);
        }
        if (parameter == null) { without++; continue; }

        var text = "";
        try { text = parameter.StorageType == StorageType.String ? parameter.AsString() ?? "" : parameter.AsValueString() ?? ""; }
        catch { text = ""; }
        text = text.Trim();
        if (!asText)
        {
            object one = null;
            if (parameter.StorageType == StorageType.Double) { if (parameter.HasValue) one = parameter.AsDouble(); }
            else if (parameter.StorageType == StorageType.Integer) { if (parameter.HasValue) one = parameter.AsInteger(); }
            else if (parameter.StorageType == StorageType.ElementId && parameter.AsElementId() != ElementId.InvalidElementId)
            {
                one = parameter.AsElementId();
                var target = doc.GetElement(parameter.AsElementId());
                if (text.Length == 0 && target != null) text = target.Name ?? "";
            }
            if (one == null) { hasBlank = true; continue; }
            if (text.Length == 0)
                text = one is double ? printed(firstParameter, (double)one, false) : one is int ? ((int)one).ToString(invariant) : "id " + one;
            if (!byHeld.ContainsKey(one)) byHeld[one] = text;
            continue;
        }
        if (text.Length == 0) { hasBlank = true; continue; }
        if (!byValue.ContainsKey(text)) byValue[text] = text;
    }

    if (outside > 0)
        leftOut.Add(string.Format("{0} element(s) are in no category the filters are made for - {1} - and gave no "
            + "value", outside, categoriesTyped ? "outside the categories named" : "a category that cannot take the rule"));
    if (twice > 0)
        leftOut.Add(string.Format("{0} element(s) carry TWO OR MORE parameters called '{1}' - usually a shared or "
            + "project parameter bound beside a built-in one of the same name - and were left out. Revit would pick "
            + "one of them at random, and a filter is built on one parameter", twice, label));
    if (without > 0)
        leftOut.Add(string.Format("{0} element(s) have no '{1}' on themselves or their type and gave no value",
            without, label));

    var ordered = new List<string>(byValue.Values);
    ordered.Sort(StringComparer.OrdinalIgnoreCase);
    foreach (var value in ordered)
    {
        valuesFound.Add(value);
        names.Add(prefix + value);
        values.Add(value);
        operators.Add("equals");
        texts.Add(value);
        typedValues.Add(null);
    }

    // The held values, one filter each (version 7). Numbers go from the smallest
    // up, and one within the rule's own nearness of the last is that one again, so
    // no element falls between two filters or into both.
    var apart = new List<KeyValuePair<object, string>>();
    foreach (var one in byHeld.Where(v => v.Key is double).OrderBy(v => (double)v.Key)
        .Concat(byHeld.Where(v => !(v.Key is double)).OrderBy(v => v.Value, StringComparer.OrdinalIgnoreCase)))
    {
        if (one.Key is double && apart.Count > 0 && Math.Abs((double)one.Key - (double)apart[apart.Count - 1].Key)
            <= nearTo((double)apart[apart.Count - 1].Key)) continue;
        apart.Add(one);
    }
    foreach (var one in apart)
    {
        // Two that show the same are named by more: the number held, the family.
        var called = one.Value;
        if (apart.Count(v => string.Equals(v.Value, called, StringComparison.OrdinalIgnoreCase)) > 1)
        {
            var type = one.Key is ElementId ? doc.GetElement((ElementId)one.Key) as ElementType : null;
            if (type != null) called = type.FamilyName + " - " + called;
            else if (one.Key is double)
            {
                var exactly = printed(firstParameter, (double)one.Key, true);
                called = apart.Count(v => v.Key is double && printed(firstParameter, (double)v.Key, true) == exactly) == 1 ? exactly
                    : called + " (" + ((double)one.Key).ToString("0.########", invariant) + " in Revit's own unit)";
            }
        }
        valuesFound.Add(called);
        names.Add(prefix + (one.Key is ElementId ? called.Replace(": ", " - ") : called));
        values.Add(called);
        operators.Add("equals");
        texts.Add(called);
        typedValues.Add(one.Key);
    }
    if (hasBlank)
    {
        // THE BLANK GROUP, ITS OWN FILTER, on this card's "has no value" rule.
        valuesFound.Add("(no value)");
        names.Add(prefix + "(no value)");
        values.Add("has no value");
        operators.Add("has no value");
        texts.Add("");
        typedValues.Add(null);
    }

    if (names.Count == 0)
        ruleProblem = "none of the elements handed in gave a value of '" + wanted + "'";
    else
    {
        var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var oneName in names)
        {
            if (!NamingUtils.IsValidName(oneName))
            {
                ruleProblem = string.Format("'{0}' cannot be a filter name - Revit does not allow characters such as "
                    + ": ; [ ] {{ }} | < > ? ` ~ in a name, and a value named it. No filter is made until every name "
                    + "can be", oneName);
                break;
            }
            if (!seenNames.Add(oneName))
            {
                ruleProblem = string.Format("'{0}' would be two filters' name - two values differ only in capitals "
                    + "or spaces", oneName);
                break;
            }
        }
    }
}

// The extra rules of ONE filter, read before anything is made. The operator
// is the one that starts EARLIEST in the text - the parameter's name comes
// first - and the longest of those that start there.
var extra = new List<ElementFilter>();
var how = (combine ?? "").Trim().ToLowerInvariant();
if (refused == null && ruleProblem == null && how != "" && how != "and" && how != "or")
    ruleProblem = "\"" + combine + "\" is not and or or";
if (refused == null && ruleProblem == null && !string.IsNullOrWhiteSpace(moreRules))
{
    var moreOperators = operatorWords.Concat(new[] { "!=", "=", ">=", "<=", ">", "<", "is greater than or equal to",
        "is less than or equal to", "is greater than", "is less than" }).ToArray();
    foreach (var ruleText in moreRules.Split(';'))
    {
        if (ruleText.Trim() == "") continue;
        string op = null;
        var at = -1;
        foreach (var candidate in moreOperators)
        {
            var position = ruleText.IndexOf(candidate, StringComparison.OrdinalIgnoreCase);
            if (position <= 0) continue;
            if (op == null || position < at || (position == at && candidate.Length > op.Length))
            {
                op = candidate;
                at = position;
            }
        }
        if (op == null) { ruleProblem = "\"" + ruleText.Trim() + "\" has no operator (=, !=, >, >=, <, <=, " + string.Join(", ", operatorWords) + ")"; break; }
        var extraName = ruleText.Substring(0, at).Trim();
        var extraValue = unquoted(ruleText.Substring(at + op.Length).Trim());
        if (noTextOperators.Contains(op) && extraValue.Length > 0)
        {
            ruleProblem = "\"" + ruleText.Trim() + "\" - \"" + op + "\" takes nothing after it";
            break;
        }
        var pid = parameterCalled(extraName);
        if (pid == null) { ruleProblem = parameterProblem; break; }
        var extraRule = ruleFor(pid, op, extraValue);
        if (extraRule == null) { ruleProblem = factoryProblem; break; }
        extra.Add(extraRule);
    }
}

// ---- every filter's test, built and checked before any filter exists ------
// Filter names already in the project - FilterElement, so a SELECTION filter
// of the same name is seen too; both live in one list, and Revit throws on the
// duplicate. A name taken is SKIPPED AND NAMED, never overwritten, and the
// others are still made (version 4).

var toCreate = new List<int>();
var tests = new Dictionary<int, ElementFilter>();

if (refused == null && ruleProblem == null)
{
    var existing = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(FilterElement)))
    {
        var held = element.Name ?? "";
        if (!existing.ContainsKey(held)) existing[held] = held;
    }

    var categorySet = new HashSet<ElementId>(categoryList);

    for (var index = 0; index < names.Count && ruleProblem == null; index++)
    {
        if (existing.ContainsKey(names[index]))
        {
            alreadyExists.Add(existing[names[index]] == names[index]
                ? names[index]
                : string.Format("{0} (held as '{1}')", names[index], existing[names[index]]));
            continue;
        }

        var first = typedValues[index] != null ? asTest(typedRule(firstParameter, operators[index], typedValues[index]))
            : ruleFor(firstParameter, operators[index], texts[index]);
        if (first == null) { ruleProblem = factoryProblem; break; }

        // Each rule typed is ONE unit, also where a shared name made several
        // rules of it: with "and", (this type or that one) and the next rule.
        var test = first;
        if (extra.Count > 0)
        {
            var units = new List<ElementFilter> { first };
            units.AddRange(extra);
            test = how == "or" ? new LogicalOrFilter(units)
                : units.All(u => u is ElementParameterFilter)
                    ? (ElementFilter)new ElementParameterFilter(units.SelectMany(u => ((ElementParameterFilter)u).GetRules()).ToList())
                    : new LogicalAndFilter(units);
        }

        // Revit's own test, before anything exists.
        var acceptable = false;
        var why = "";
        try
        {
            acceptable = ParameterFilterElement.ElementFilterIsAcceptableForParameterFilterElement(
                doc, categorySet, test);
        }
        catch (Exception ex) { why = " - " + ex.Message; }
        if (!acceptable)
        {
            ruleProblem = string.Format("Revit says the rule '{0}' {1} '{2}' cannot be used on these "
                + "categories{3}", wanted, operators[index], texts[index], why);
            break;
        }

        toCreate.Add(index);
        tests[index] = test;
    }
}

if (refused == null && ruleProblem != null)
{
    refused = ruleProblem + " - nothing was made";
}

// ---- create, put on the view when one was given, then read each back -------

if (refused == null)
{
    var lines = new List<string>();

    foreach (var index in toCreate)
    {
        // Everything that could be checked has been. A failure here ends the
        // run and Heron rolls the whole call back, so a half-made set of
        // filters is never left behind.
        var filter = ParameterFilterElement.Create(doc, names[index], categoryList, tests[index]);
        if (filter == null)
            throw new InvalidOperationException("Revit declined to create the filter '" + names[index]
                + "' - the whole call is rolled back, so nothing was kept");

        createdIds.Add(filter.Id);
        if (created == null) created = filter.Id;

        if (view != null)
        {
            view.AddFilter(filter.Id);

            // ONE COLOUR PER FILTER, stepped evenly round the hue wheel
            // (version 5, from CREATE_VIEW_FILTERS_BY_VALUE) - a fixed palette
            // of six repeats on the seventh. The typed road keeps its colour.
            if (perValue)
            {
                var step = toCreate.IndexOf(index);
                var hue = (360.0 * step) / Math.Max(toCreate.Count, 1);
                var sector = (int)(hue / 60.0) % 6;
                var fraction = (hue / 60.0) - Math.Floor(hue / 60.0);
                byte high = 235;
                byte low = 60;
                byte rising = (byte)(low + (high - low) * fraction);
                byte falling = (byte)(high - (high - low) * fraction);
                byte red = high, green = high, blue = high;
                if (sector == 0) { red = high; green = rising; blue = low; }
                else if (sector == 1) { red = falling; green = high; blue = low; }
                else if (sector == 2) { red = low; green = high; blue = rising; }
                else if (sector == 3) { red = low; green = falling; blue = high; }
                else if (sector == 4) { red = rising; green = low; blue = high; }
                else { red = high; green = low; blue = falling; }
                paint = new Color(red, green, blue);
            }

            // Projection AND cut, because a duct in a plan is cut by the view
            // range and a duct in a 3D view is not. Setting only one leaves
            // half the drawing uncoloured, and which half depends on the view.
            var look = new OverrideGraphicSettings();
            look.SetProjectionLineColor(paint);
            look.SetCutLineColor(paint);
            look.SetSurfaceForegroundPatternColor(paint);
            look.SetCutForegroundPatternColor(paint);

            view.SetFilterOverrides(filter.Id, look);
        }

        // THE READ-BACK IS WHAT REVIT HOLDS, NOT AN ECHO OF THE REQUEST
        // (version 4, from CREATE_VIEW_FILTERS_BY_RULE): the categories and
        // rules read out of the filter after it exists.
        var heldCategories = new List<string>();
        foreach (var heldId in filter.GetCategories())
        {
            var label = heldId.ToString();
            try
            {
                var category = Category.GetCategory(doc, heldId);
                if (category != null) label = category.Name;
            }
            catch { }
            heldCategories.Add(label);
        }
        heldCategories.Sort(StringComparer.OrdinalIgnoreCase);

        // The rules in words, a group inside another in brackets.
        var heldFilter = filter.GetElementFilter();
        Func<ElementFilter, bool, string> inWords = null;
        inWords = (next, top) =>
        {
            var heldRules = new List<string>();
            Func<string> together = () => heldRules.Count == 0 ? "NONE" : heldRules.Count == 1 ? heldRules[0]
                : (top ? "" : "(") + string.Join(next is LogicalOrFilter ? " OR " : " AND ", heldRules) + (top ? "" : ")");
            if (next == null) return "NONE";

            var logical = next as ElementLogicalFilter;
            if (logical != null)
            {
                var inners = logical.GetFilters().Where(f => f != null).ToList();
                foreach (var inner in inners) heldRules.Add(inWords(inner, top && inners.Count == 1));
                return together();
            }

            var byParameter = next as ElementParameterFilter;
            if (byParameter == null) return next.GetType().Name;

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
                try { parameterText = labelOf(heldRule.GetRuleParameter()); } catch { }

                var heldText = heldRule as FilterStringRule;
                if (heldText != null)
                {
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
                    heldRules.Add(string.Format("{0} {1} '{2}'", parameterText, verb, heldText.RuleString));
                }
                else if (heldRule is HasNoValueFilterRule)
                {
                    heldRules.Add(string.Format("{0} {1}", parameterText,
                        inverted ? "has a value" : "has no value"));
                }
                else if (heldRule is HasValueFilterRule)
                {
                    heldRules.Add(string.Format("{0} {1}", parameterText,
                        inverted ? "has no value" : "has a value"));
                }
                else
                {
                    // A number, a whole number or an element, in the project's own
                    // words and unit (version 7).
                    string typedSaid = null;
                    try { typedSaid = typedWords(heldRule, inverted); } catch { }
                    heldRules.Add(typedSaid != null ? parameterText + " " + typedSaid
                        : string.Format("{0} ({1}{2})", parameterText, inverted ? "NOT " : "", heldRule.GetType().Name));
                }
            }
            return together();
        };

        // What the rule, as Revit holds it, catches in the model today.
        var perCategory = new List<string>();
        var total = 0;
        if (heldFilter != null)
        {
            foreach (var categoryId in categoryList)
            {
                var count = new FilteredElementCollector(doc)
                    .WherePasses(new ElementMulticategoryFilter(new List<ElementId> { categoryId }))
                    .WhereElementIsNotElementType()
                    .WherePasses(heldFilter)
                    .GetElementCount();
                total += count;
                if (count > 0) perCategory.Add(string.Format("{0} {1}", categoryName[categoryId], count));
            }
            var empty = total == 0 ? caughtNothing(names[index], firstParameter, texts[index]) : "";
            if (empty.Length > 0) valueNotes.Insert(0, empty);
        }

        // Where it is, read back from the view rather than assumed.
        var placed = "on no view";
        if (view != null)
        {
            var onView = false;
            try { onView = view.GetFilters().Contains(filter.Id); } catch { }
            var lineColour = "none";
            try
            {
                var c = view.GetFilterOverrides(filter.Id).ProjectionLineColor;
                if (c != null && c.IsValid) lineColour = string.Format("{0},{1},{2}", c.Red, c.Green, c.Blue);
            }
            catch { }
            placed = onView
                ? string.Format("on '{0}', line colour read back {1}", view.Name, lineColour)
                : string.Format("NOT on '{0}' - Revit did not keep it there", view.Name);
        }

        lines.Add(string.Format("'{0}': categories {1}; rule {2}; catches {3} element(s) in the model "
            + "today{4}; {5}", filter.Name, string.Join(", ", heldCategories),
            inWords(heldFilter, true), total,
            perCategory.Count == 0 ? "" : " (" + string.Join(", ", perCategory) + ")", placed));
    }

    if (lines.Count > 0)
    {
        readBack = string.Join(" | ", valueNotes.Distinct().Concat(lines))
            + (view == null ? " | none of them is on a view yet - APPLY_VIEW_FILTER puts one on a view" : "");
    }

    if (alreadyExists.Count > 0)
    {
        refused = string.Format("{0} name(s) already a filter in this project and left exactly as "
            + "they were, not overwritten - filters are project-wide, so another view may be relying "
            + "on one: {1}", alreadyExists.Count, string.Join(", ", alreadyExists));
    }
}

// VERSION 5: what one filter per value read, said.
if (perValue && (createdIds.Count > 0 || refused == null) && (valuesFound.Count > 0 || droppedCategories.Count > 0 || leftOut.Count > 0))
{
    var said = new List<string>();
    if (valuesFound.Count > 0)
        said.Add(string.Format("{0} distinct value(s) of '{1}' read off the elements: {2}. These are FILTERS, not "
            + "overrides - anything modelled tomorrow that matches a rule is caught", valuesFound.Count, wanted,
            string.Join(", ", valuesFound)));
    if (droppedCategories.Count > 0)
        said.Add("left out of the filters' categories, because Revit would reject every filter with them in: "
            + string.Join("; ", droppedCategories));
    said.AddRange(leftOut);
    readBack = readBack.Length == 0 ? string.Join(" | ", said) : string.Join(" | ", said) + " | " + readBack;
}
