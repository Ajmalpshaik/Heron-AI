// NOT STANDALONE. Assumes `doc` (version 4), `elements`, `parameterName`,
// `prefix`, `startAt`, `existingValues` and `width` (version 3) are in scope;
// leaves `renumbered`, `refused`, `ambiguous`, `collisions`, `widthRefused`
// (version 3), `heldElsewhere` (version 4), `findings` (version 5),
// `alreadySo` (version 6) and `notNumbered` (version 7) behind.
//
// VERSION 6 (2026-12-28, row 5b-2923) - A NUMBER AN ELEMENT HAS ALREADY IS NOT
// WRITTEN AGAIN. Run twice with one prefix and start, version 5 wrote every
// number a second time and counted them all, so the answer read as a change where
// nothing had. They are counted in `alreadySo` now.
//
// VERSION 5 (2026-12-28, row 5b-2509, issue #2424) - EACH ONE NOT NUMBERED SAYS
// WHY, in `findings`: no parameter by that name, read-only, not a text one, two
// by the same name, or the value Revit kept instead. Version 4 gave the ids alone,
// and used a number up on a parameter that holds no text.
//
// VERSION 4 (2026-12-22) - A NUMBER ANOTHER ELEMENT ALREADY HOLDS IS SAID.
// Version 3 could write one in silence, two ways. With `existingValues` empty
// nothing outside the batch was looked at. And a number the batch itself held
// was taken off the list whole, so where a door outside held it as well, a
// second door got it and the reply read clean. Now:
//   - `existingValues` is COUNTED: a number listed twice and held once in the
//     batch is still taken, and refuses the batch as before.
//   - every number written is looked for on the elements of the same category
//     that were NOT renumbered, and `heldElsewhere` names each one found and
//     who holds it. SAID, NOT REFUSED: a number that repeats on another level
//     is a mistake on one job and the scheme on the next, and which numbers
//     refuse the batch is what `existingValues` is for (below).
//
// VERSION 3 (2026-11-07, row 5b-215) - THE NUMBER CAN BE ZERO-PADDED. Version 2
// wrote the bare number, so one call could not give "Office 01" to "Office 09"
// and "Office 10" to "Office 14": on 2026-09-24 that took two passes and a
// one-room fix. `width` is how many digits the number has at least - 2 gives
// 01..09 then 10..14 - padded with zeros on the left, NEVER CUT: 100 with
// width 2 stays 100, because a cut number is a duplicate waiting to happen.
// Left out it is 0, the bare number, version 2's job. A width below 0 or above
// 9 is refused before anything is worked out, and `widthRefused` says so.
// (The prefix's own trailing space - "Office " - arrives since 2026-11-07 when
// it is written in double quotes, prefix="Office ".)
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// TWO PASSES, AND THE ORDER OF THEM IS THE POINT.
//
// Pass one works out every value and checks it against what the model already
// holds. Pass two writes, and only if pass one found nothing wrong. Renumbering
// half a corridor and stopping is worse than not starting: the drawing now has
// two numbering schemes in it and no record of where the change stopped.
//
// A COLLISION IS NOT A WARNING. Revit accepts two doors called D-05 without
// complaint - it is a legal model, it just is not a correct drawing, and
// nobody finds out until it is printed or scheduled. So a clash refuses the
// whole batch, and names the values that clashed so the caller can pick a
// different prefix or start number rather than guess.
//
// `existingValues` IS WHAT THE MODELLER COUNTS AS TAKEN. That depends on the
// scope somebody means - this level, this building, the whole model. Left out,
// since version 7, it is what the other elements of the same category hold in
// this model, read here.
//
// THE ELEMENTS BEING RENUMBERED ARE EXCLUDED FROM THEIR OWN COLLISION CHECK.
// A door already called D-05 that is about to be renumbered to D-05 is not a
// clash with itself, and treating it as one would refuse the commonest batch
// of all: re-running a numbering that is already correct.
//
// VERSION 7 (2026-12-28, rows 5b-3030 and 5b-3031).
//   ONE NAME IN PROPERTIES IS ONE PARAMETER. No sheet could be numbered by Sheet
// Number, because Revit gives a second one that Properties does not show. The
// block below says which are really two; those still get no number, and the
// finding says how one alone is named.
//   A CLASH IS A NO, IN WORDS. Five rooms from G-01 with G-02 taken answered
// NOTHING CHANGED and gave the number alone. `refused` is a sentence now: which
// number is taken and by what, that nothing was renumbered, and the first start
// from which the whole run is free. The ids it used to hold are `notNumbered`.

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

var renumbered = 0;
var alreadySo = 0;
string refused = null;
var notNumbered = new List<ElementId>();
var ambiguous = new List<ElementId>();
var collisions = new List<string>();
var heldElsewhere = new List<string>();
var findings = new List<string>();
var why = new List<string>();
Action<Element, string> refuse = (one, said) => { notNumbered.Add(one.Id); why.Add("id " + one.Id + " - " + said); };

// VERSION 7 - left out (or blank), the card's own words arrive here, and the
// numbers taken are read from the model below.
var readFromModel = existingValues == null
    || (existingValues.Count == 1 && existingValues.First() == "read from the model");

// VERSION 4 - how many times each number is listed, not only that it is.
var taken = new Dictionary<string, int>();
foreach (var listed in readFromModel ? new List<string>() : existingValues)
{
    if (string.IsNullOrEmpty(listed)) continue;
    int times;
    taken.TryGetValue(listed, out times);
    taken[listed] = times + 1;
}

// VERSION 3 - the digits, zero-padded to `width`, never cut.
string widthRefused = null;
if (width < 0 || width > 9)
{
    widthRefused = "width " + width + " is not a number of digits this pads to - say 0 (the bare "
        + "number) up to 9, e.g. 2 for 01, 02 ... 10. NOTHING WAS RENUMBERED.";
}
Func<int, string> digits = n =>
    width > 0 && n >= 0 ? n.ToString().PadLeft(width, '0') : n.ToString();

// What each element currently holds, so it can be discounted from the clash
// check, and so an unchanged value is not rewritten for nothing.
var current = new Dictionary<ElementId, string>();
var planned = new List<KeyValuePair<Element, string>>();
var next = startAt;

foreach (var element in (widthRefused == null ? elements : new List<Element>()))
{
    if (element == null) continue;

    // A NAME TWO PARAMETERS SHARE GETS NO NUMBER. A shared or project parameter
    // can be bound beside a built-in one of the same name, and LookupParameter
    // then returns one of them - "determined at random", in Autodesk's own
    // reference - so a number would land in a field no tag reads. It is skipped
    // BEFORE a number is given out, so the sequence has no gap where it would
    // have been (D-54 s3, FRAGMENT-ISSUES 5b-203).
    var carried = parametersNamed(element, parameterName);
    if (carried.Count > 1)
    {
        ambiguous.Add(element.Id);
        why.Add("id " + element.Id + " - it has two parameters called '" + parameterName + "', and which one is meant is "
            + "yours to say: name it " + string.Join(" or ", carried.Select(twin => toldApart(twin)[1])));
        continue;
    }

    var parameter = carried.FirstOrDefault();
    if (parameter == null || parameter.IsReadOnly)
    {
        // Named, never skipped. A read-only or missing parameter is the
        // commonest reason a renumber "did nothing", and it is invisible
        // unless it is reported.
        refuse(element, parameter == null ? "it has no parameter called '" + parameterName + "'"
            : "its '" + parameterName + "' is read-only");
        continue;
    }
    if (parameter.StorageType != StorageType.String)
    {
        refuse(element, "its '" + parameterName + "' does not hold text, so it cannot take a number with a prefix");
        continue;
    }

    var was = parameter.AsString();
    current[element.Id] = was ?? string.Empty;

    var value = (prefix ?? string.Empty) + digits(next);
    next++;

    planned.Add(new KeyValuePair<Element, string>(element, value));
}

// Its own batch is not a clash with itself - one off the count for each element
// of the batch holding it, so a number held outside as well stays taken.
foreach (var was in current.Values)
{
    int times;
    if (string.IsNullOrEmpty(was) || !taken.TryGetValue(was, out times)) continue;
    if (times > 1) taken[was] = times - 1;
    else taken.Remove(was);
}

// Each value that an element of the same category holds, leaving some aside, and
// which elements hold it. The same category only: a door and a window may both
// be 1.
Func<IEnumerable<ElementId>, Dictionary<string, List<Element>>> heldBesides = leftAside =>
{
    var holding = new Dictionary<string, List<Element>>();
    var aside = new HashSet<ElementId>(leftAside);
    var lookedIn = new HashSet<string>();
    foreach (var entry in planned)
    {
        var category = entry.Key.Category;
        if (category == null) continue;
        var isType = entry.Key is ElementType;
        if (!lookedIn.Add(category.Id.ToString() + (isType ? " types" : ""))) continue;

        var others = new FilteredElementCollector(doc).OfCategoryId(category.Id);
        others = isType ? others.WhereElementIsElementType() : others.WhereElementIsNotElementType();
        foreach (var other in others)
        {
            if (aside.Contains(other.Id)) continue;
            foreach (var held in parametersNamed(other, parameterName)
                                     .Where(p => p.StorageType == StorageType.String)
                                     .Select(p => p.AsString())
                                     .Distinct())
            {
                if (string.IsNullOrEmpty(held)) continue;
                if (!holding.ContainsKey(held)) holding[held] = new List<Element>();
                holding[held].Add(other);
            }
        }
    }
    return holding;
};

// VERSION 7 - with existingValues left out, what is taken is what the others hold.
var readHere = readFromModel ? heldBesides(planned.Select(entry => entry.Key.Id)) : null;
if (readHere != null) foreach (var value in readHere.Keys) taken[value] = readHere[value].Count;

var withinBatch = new HashSet<string>();
foreach (var entry in planned)
{
    if (taken.ContainsKey(entry.Value) || !withinBatch.Add(entry.Value))
    {
        collisions.Add(entry.Value);
    }
}

if (collisions.Count > 0)
{
    // VERSION 7 - WHICH, BY WHAT, AND WHERE THE RUN WOULD FIT.
    var holding = readHere ?? heldBesides(planned.Select(entry => entry.Key.Id));
    Func<Element, string> calledWhat = holder =>
    {
        var name = "";
        try { name = holder.Name ?? ""; } catch (Exception) { }
        return "id " + holder.Id + (name.Length > 0 ? " ('" + name + "')" : "");
    };
    var each = collisions.Distinct().Select(value => value + (holding.ContainsKey(value)
        ? " by " + string.Join(", ", holding[value].Take(3).Select(calledWhat))
            + (holding[value].Count > 3 ? " and " + (holding[value].Count - 3) + " more" : "")
        : " (it is in existingValues)")).ToList();

    // The first start, after this one, with nothing taken all the way along. Each
    // step goes past a number that is taken, so it ends.
    var free = startAt;
    for (var at = planned.Count - 1; at >= 0; at--)
    {
        var value = (prefix ?? string.Empty) + digits(free + at);
        if (!taken.ContainsKey(value) && !holding.ContainsKey(value)) continue;
        free += at + 1;
        at = planned.Count;
    }
    refused = string.Format("NOTHING WAS RENUMBERED: {0} of the {1} number(s) wanted {2} taken already - {3}{4}. "
        + "The whole run is free from startAt {5}: {6} to {7}.",
        each.Count, planned.Count, each.Count == 1 ? "is" : "are", string.Join("; ", each.Take(10)),
        each.Count > 10 ? "; and " + (each.Count - 10) + " more" : "", free,
        (prefix ?? string.Empty) + digits(free), (prefix ?? string.Empty) + digits(free + planned.Count - 1));
}
else
{
    var written = new Dictionary<string, ElementId>();
    foreach (var entry in planned)
    {
        var parameter = parametersNamed(entry.Key, parameterName).FirstOrDefault();
        if (parameter == null || parameter.IsReadOnly)
        {
            refuse(entry.Key, "its '" + parameterName + "' went read-only while the others were numbered");
            continue;
        }

        // VERSION 6: it reads that number already, so nothing is written and it is
        // not counted as numbered. It still holds it, for the look below.
        if (current[entry.Key.Id] == entry.Value) { alreadySo++; written[entry.Value] = entry.Key.Id; continue; }

        parameter.Set(entry.Value);

        // READ BACK, because Set returning true is not evidence that the value
        // stored is the value asked for - the parameter path in this repository
        // has already been caught reporting a size Revit then snapped to
        // something else. A string does not snap, but a refusal that returns
        // true still has to be caught by looking.
        var stored = parameter.AsString();
        if (stored == entry.Value) { renumbered++; written[entry.Value] = entry.Key.Id; }
        else refuse(entry.Key, "Revit was given '" + entry.Value + "' and it reads '" + stored + "'");
    }

    // VERSION 4 - WHO ELSE HOLDS ONE OF THESE NUMBERS. Read after the writing,
    // so an element Revit would not renumber counts with the number it kept.
    var holders = written.Count == 0 ? new Dictionary<string, List<Element>>() : heldBesides(written.Values);

    const int named = 10;
    foreach (var entry in planned)
    {
        List<Element> alike;
        if (!written.ContainsKey(entry.Value) || !holders.TryGetValue(entry.Value, out alike)) continue;
        heldElsewhere.Add(string.Format("{0}: written on {1}, and {2} other element(s) of the same category "
            + "already had it - {3}{4}", entry.Value, written[entry.Value], alike.Count,
            string.Join(", ", alike.Take(named).Select(one => one.Id.ToString())),
            alike.Count > named ? " and " + (alike.Count - named) + " more" : ""));
    }
}
if (alreadySo > 0)
    findings.Add(alreadySo + " had the number asked for already, so nothing was written on "
        + (alreadySo == 1 ? "it" : "them"));
if (why.Count > 0)
    findings.Add((notNumbered.Count + ambiguous.Count) + " NOT numbered: " + string.Join("; ", why.Take(10))
        + (why.Count > 10 ? "; and " + (why.Count - 10) + " more" : ""));

// VERSION 7 - every way nothing was numbered is a no, with its reason.
if (refused == null && widthRefused != null) refused = widthRefused;
if (refused == null && renumbered == 0 && alreadySo == 0 && why.Count > 0)
    refused = "NOTHING WAS RENUMBERED. " + findings.Last();
