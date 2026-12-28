// NOT STANDALONE. Assumes `elements`, `fromName` and `toName` are in scope;
// leaves `copied`, `sourceEmpty`, `ambiguous`, `notCopied`, `typeMismatch`,
// `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// VERSION 3 (2026-12-28, FRAGMENT-ISSUES row 5b-2647) - WHY NOTHING WAS COPIED.
// Seen on Revit 2024: a length into Comments answered typeMismatch true and not a
// word of what or why; Type Name was called empty, though it stands on the TYPE;
// a read-only parameter gave an id and no reason; and a call that copied nothing
// never said so. Each is a sentence now. `refused` is that sentence, the ids it
// held are in `notCopied`, and a value that stands on the element's type is read
// there and said to be the type's.
//
// THE STORAGE TYPES ARE COMPARED BEFORE ANYTHING IS WRITTEN, and a mismatch
// stops the WHOLE batch. One wrong-typed pair found halfway leaves a set that
// is half converted with no record of where it stopped - the same reason
// RENUMBER_SEQUENTIAL checks its collisions up front.
//
// WHAT IS STORED, NOT WHAT IS DISPLAYED. A length shown as "2400 mm" is stored
// as feet. Copying the display string into a text field writes a unit-suffixed
// string that no later calculation can use, and it looks perfectly right on a
// schedule. Matching storage types and moving the internal value is what makes
// the copy exact - and it is why no unit conversion appears in this fragment.
//
// AN EMPTY SOURCE IS NOT COPIED. Writing a blank over a filled destination
// destroys data to no purpose, and it is indistinguishable afterwards from the
// destination never having been filled.
//
// THE SOURCE MAY BE THE TYPE'S, THE DESTINATION NEVER. Reading a type changes
// nothing; writing one changes every element of the type, and nobody asked that.
//
// A NAME TWO PARAMETERS SHARE IS NOT COPIED FROM OR TO. A shared or project
// parameter can be bound beside a built-in one of the same name, and then
// LookupParameter returns one of them - "determined at random", in Autodesk's
// own reference. Copying from the wrong one moves a value nobody chose; copying
// into the wrong one fills a field no schedule is reading. Either side matching
// twice puts the element in `ambiguous`, untouched (D-54 s3, FRAGMENT-ISSUES
// 5b-203).
//
// VERSION 4 (2026-12-28, row 5b-3030): ONE NAME IN PROPERTIES IS ONE PARAMETER. A
// duct's Middle Elevation was left out as two parameters, because Revit gives
// that one back twice. The block below says which are really two; those are still
// left out, and the finding says how one alone is named.
//
// VERSION 5 (2026-12-28, row 5b-2654): TWO NUMBERS THAT MEASURE DIFFERENT THINGS ARE
// REFUSED. Both are stored as a bare number, so an area went into a length as if it
// were feet, and was called copied. See `unitsOf`.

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

var copied = 0;
var sourceEmpty = new List<ElementId>();
var ambiguous = new List<ElementId>();
var notCopied = new List<ElementId>();
var typeMismatch = false;
string refused = null;
var findings = new List<string>();
var fromTheType = 0;

// Each reason once, with every element it covers.
var reasons = new Dictionary<string, List<ElementId>>();
Action<ElementId, string> leave = (id, why) =>
{
    notCopied.Add(id);
    if (!reasons.ContainsKey(why)) reasons[why] = new List<ElementId>();
    reasons[why].Add(id);
};
Func<ICollection<ElementId>, string> named = ids =>
    ids.Count + " element(s) (id " + string.Join(", ", ids.Take(10)) + (ids.Count > 10 ? ", ..." : "") + ")";

Func<StorageType, string> kindOf = kind =>
    kind == StorageType.String ? "text"
    : kind == StorageType.Double ? "a measured number (a length, an area, a flow)"
    : kind == StorageType.Integer ? "a whole number or a yes/no"
    : kind == StorageType.ElementId ? "a choice from the project (a level, a type, a material)"
    : "nothing that can be read";

// VERSION 5 (row 5b-2654): the units a number may be shown in. A length, a duct size
// and a pipe size share millimetres, so they go into each other; an area shares none
// of them. Empty where Revit gives none, and then nothing is judged by it.
Func<Parameter, List<string>> unitsOf = parameter =>
{
    try
    {
#if REVIT2020
        return UnitUtils.GetValidDisplayUnits(parameter.Definition.UnitType).Select(unit => unit.ToString()).ToList();
#elif REVIT2021
        return UnitUtils.GetValidUnits(parameter.Definition.GetSpecTypeId()).Select(unit => unit.TypeId).ToList();
#else
        return UnitUtils.GetValidUnits(parameter.Definition.GetDataType()).Select(unit => unit.TypeId).ToList();
#endif
    }
    catch (Exception) { return new List<string>(); }
};
// What it measures, in Revit's own word for it: "autodesk.spec.aec:area-2.0.0" is "area".
Func<Parameter, string> measureOf = parameter =>
{
#if REVIT2020
    var word = parameter.Definition.UnitType.ToString().Replace("UT_", "").Replace('_', ' ');
#elif REVIT2021
    var word = parameter.Definition.GetSpecTypeId().TypeId;
#else
    var word = parameter.Definition.GetDataType().TypeId;
#endif
    word = word.Substring(word.LastIndexOf(':') + 1).Split('-')[0];
    return string.Concat(word.Select(letter => char.IsUpper(letter) ? " " + char.ToLowerInvariant(letter) : letter.ToString())).Trim();
};

// The name of a type or a family stands on no parameter that holds a value on
// some releases, so it is read off the type itself.
Func<Parameter, Element, string> nameOfType = (parameter, type) =>
{
    var definition = parameter == null ? null : parameter.Definition as InternalDefinition;
    var asType = type as ElementType;
    if (definition == null || asType == null) return null;
    if (definition.BuiltInParameter == BuiltInParameter.ALL_MODEL_TYPE_NAME
        || definition.BuiltInParameter == BuiltInParameter.SYMBOL_NAME_PARAM) return asType.Name;
    if (definition.BuiltInParameter == BuiltInParameter.ALL_MODEL_FAMILY_NAME
        || definition.BuiltInParameter == BuiltInParameter.SYMBOL_FAMILY_NAME_PARAM) return asType.FamilyName;
    return null;
};

// Pass one: prove every pair agrees before a single write. A value read off the
// type by name is kept beside its pair.
var pairs = new List<Tuple<Parameter, Parameter, string, bool>>();

// How each parameter of a doubled name is named alone.
var waysToName = new List<string>();
Action<List<Parameter>> noteWays = twins =>
{
    if (twins.Count < 2) return;
    foreach (var twin in twins)
        if (waysToName.Count < 6 && !waysToName.Contains(toldApart(twin)[1])) waysToName.Add(toldApart(twin)[1]);
};

foreach (var element in elements)
{
    if (element == null) continue;

    var type = element.Document.GetElement(element.GetTypeId());

    var fromHere = parametersNamed(element, fromName);
    var toHere = parametersNamed(element, toName);
    if (fromHere.Count > 1 || toHere.Count > 1)
    {
        ambiguous.Add(element.Id);
        noteWays(fromHere);
        noteWays(toHere);
        continue;
    }

    var from = fromHere.FirstOrDefault();
    var to = toHere.FirstOrDefault();

    // THE SOURCE ON THE TYPE: the element has no such parameter, or has it with
    // nothing in it, and its type holds the value.
    var isTheTypes = false;
    string typeName = null;
    if (from == null || !from.HasValue)
    {
        var fromType = parametersNamed(type, fromName);
        if (fromType.Count > 1)
        {
            ambiguous.Add(element.Id);
            noteWays(fromType);
            continue;
        }
        var onType = fromType.FirstOrDefault();
        typeName = nameOfType(from, type) ?? nameOfType(onType, type);
        if (onType != null && (onType.HasValue || typeName != null)) { from = onType; isTheTypes = true; }
        else if (from != null && typeName != null) isTheTypes = true;
    }

    if (from == null)
    {
        leave(element.Id, "has no parameter called \"" + fromName + "\", and neither has its type");
        continue;
    }
    if (to == null)
    {
        leave(element.Id, parametersNamed(type, toName).Count > 0
            ? "has \"" + toName + "\" on its TYPE, where writing it changes every element of the type - give the "
                + "type's id to SET_PARAMETER_VALUES_BY_ID to do that"
            : "has no parameter called \"" + toName + "\"");
        continue;
    }

    if (from.StorageType != to.StorageType)
    {
        typeMismatch = true;
        notCopied.Add(element.Id);
        refused = "NOTHING WAS COPIED: \"" + fromName + "\" holds " + kindOf(from.StorageType) + " and \"" + toName
            + "\" holds " + kindOf(to.StorageType) + " (seen on id " + element.Id + "). A value goes only into a "
            + "parameter of the same kind, so choose one that holds " + kindOf(from.StorageType)
            + (to.StorageType == StorageType.String
                ? ", or write the words you want with WRITE_ELEMENT_PARAMETERS." : ".");
        break;
    }

    // VERSION 5: AN AREA IS NOT A LENGTH, though both are stored as a number.
    if (from.StorageType == StorageType.Double)
    {
        var fromUnits = unitsOf(from);
        var toUnits = unitsOf(to);
        if (fromUnits.Count > 0 && toUnits.Count > 0 && !fromUnits.Intersect(toUnits).Any())
        {
            typeMismatch = true;
            notCopied.Add(element.Id);
            refused = "NOTHING WAS COPIED: \"" + fromName + "\" is measured as " + measureOf(from) + " and \"" + toName
                + "\" as " + measureOf(to) + " (seen on id " + element.Id + "). Its bare number would go in as a different "
                + "size, so choose a parameter that measures the same.";
            break;
        }
    }

    if (to.IsReadOnly)
    {
        leave(element.Id, "has \"" + toName + "\" READ-ONLY - Revit works it out itself or another setting drives it, "
            + "so no value can be put there");
        continue;
    }

    if (!from.HasValue && typeName == null)
    {
        sourceEmpty.Add(element.Id);
        continue;
    }

    pairs.Add(Tuple.Create(from, to, typeName, isTheTypes));
}

if (!typeMismatch)
{
    foreach (var pair in pairs)
    {
        var from = pair.Item1;
        var to = pair.Item2;
        var text = pair.Item3;
        var target = to.Element.Id;

        // A value Revit changes on the way in goes back to what stood there.
        var writing = new SubTransaction(to.Element.Document);
        writing.Start();
        string why = null;
        try
        {
            var took = from.StorageType == StorageType.String ? to.Set(text ?? from.AsString())
                : from.StorageType == StorageType.Double ? to.Set(from.AsDouble())
                : from.StorageType == StorageType.Integer ? to.Set(from.AsInteger())
                : from.StorageType == StorageType.ElementId && to.Set(from.AsElementId());
            if (!took) why = "would not take the value of \"" + fromName + "\" into \"" + toName + "\"";
        }
        catch (Exception failure)
        {
            why = "would not take the value of \"" + fromName + "\" into \"" + toName + "\": " + failure.Message;
        }

        // READ BACK. Set returning without throwing is not evidence the value
        // stored - this repository has already been caught by a parameter that
        // returned TRUE and snapped the value to something else.
        if (why == null)
        {
            var ok = from.StorageType == StorageType.String
                ? to.AsString() == (text ?? from.AsString())
                : from.StorageType == StorageType.Integer
                    ? to.AsInteger() == from.AsInteger()
                    : from.StorageType == StorageType.ElementId
                        ? to.AsElementId() == from.AsElementId()
                        : Math.Abs(to.AsDouble() - from.AsDouble()) < 0.0000001;
            if (!ok) why = "stored something else in \"" + toName + "\" than \"" + fromName + "\" holds, so it was put back";
        }

        if (why == null)
        {
            writing.Commit();
            copied++;
            if (pair.Item4) fromTheType++;
        }
        else
        {
            writing.RollBack();
            leave(target, why);
        }
    }

    findings.Add(copied == 0
        ? "NOTHING WAS COPIED: no value was written to \"" + toName + "\" on any element."
        : "Copied \"" + fromName + "\" into \"" + toName + "\" on " + copied + " element(s).");
    if (fromTheType > 0)
        findings.Add("On " + fromTheType + " of them \"" + fromName + "\" is the TYPE's value, not the element's own: it was "
            + "read from the type, and it does not follow if the type changes later.");
    foreach (var each in reasons) findings.Add("Left out, " + named(each.Value) + ": it " + each.Key + ".");
    if (sourceEmpty.Count > 0)
        findings.Add("Left out, " + named(sourceEmpty) + ": \"" + fromName + "\" holds nothing there, on the element or "
            + "its type, and a blank is never written over a value.");
    if (ambiguous.Count > 0)
        findings.Add("Left out, " + named(ambiguous) + ": two parameters there have the name \"" + fromName + "\" or \""
            + toName + "\", and which one is meant is yours to say. Name the one meant " + string.Join(" or ", waysToName) + ".");

    // Nothing copied because it was turned down, not because there was nothing.
    if (copied == 0 && (notCopied.Count > 0 || ambiguous.Count > 0))
        refused = string.Join(" ", findings);
}
