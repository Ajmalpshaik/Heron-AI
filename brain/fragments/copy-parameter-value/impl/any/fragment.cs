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

foreach (var element in elements)
{
    if (element == null) continue;

    var type = element.Document.GetElement(element.GetTypeId());

    if (element.GetParameters(fromName).Count > 1
        || element.GetParameters(toName).Count > 1)
    {
        ambiguous.Add(element.Id);
        continue;
    }

    var from = element.LookupParameter(fromName);
    var to = element.LookupParameter(toName);

    // THE SOURCE ON THE TYPE: the element has no such parameter, or has it with
    // nothing in it, and its type holds the value.
    var isTheTypes = false;
    string typeName = null;
    if (from == null || !from.HasValue)
    {
        if (type != null && type.GetParameters(fromName).Count > 1)
        {
            ambiguous.Add(element.Id);
            continue;
        }
        var onType = type == null ? null : type.LookupParameter(fromName);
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
        leave(element.Id, type != null && type.LookupParameter(toName) != null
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
            + toName + "\", and Revit would take one of them at random.");

    // Nothing copied because it was turned down, not because there was nothing.
    if (copied == 0 && (notCopied.Count > 0 || ambiguous.Count > 0))
        refused = string.Join(" ", findings);
}
