// NOT STANDALONE. Assumes `doc` (version 4), `elements`, `parameterName`,
// `prefix`, `startAt`, `existingValues` and `width` (version 3) are in scope;
// leaves `renumbered`, `refused`, `ambiguous`, `collisions`, `widthRefused`
// (version 3), `heldElsewhere` (version 4), `findings` (version 5) and
// `alreadySo` (version 6) behind.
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
// `existingValues` IS AN INPUT, NOT SOMETHING READ HERE. What counts as
// "already taken" depends on the scope somebody means - this level, this
// building, the whole model - and that is a question about the job, not about
// the API. Collecting it inside this fragment would bake one answer in.
//
// THE ELEMENTS BEING RENUMBERED ARE EXCLUDED FROM THEIR OWN COLLISION CHECK.
// A door already called D-05 that is about to be renumbered to D-05 is not a
// clash with itself, and treating it as one would refuse the commonest batch
// of all: re-running a numbering that is already correct.

var renumbered = 0;
var alreadySo = 0;
var refused = new List<ElementId>();
var ambiguous = new List<ElementId>();
var collisions = new List<string>();
var heldElsewhere = new List<string>();
var findings = new List<string>();
var why = new List<string>();
Action<Element, string> refuse = (one, said) => { refused.Add(one.Id); why.Add("id " + one.Id + " - " + said); };

// VERSION 4 - how many times each number is listed, not only that it is.
var taken = new Dictionary<string, int>();
foreach (var listed in existingValues ?? new List<string>())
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
    if (element.GetParameters(parameterName).Count > 1)
    {
        ambiguous.Add(element.Id);
        why.Add("id " + element.Id + " - it has two parameters called '" + parameterName + "', and which one a number would reach is chance");
        continue;
    }

    var parameter = element.LookupParameter(parameterName);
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

var withinBatch = new HashSet<string>();
foreach (var entry in planned)
{
    if (taken.ContainsKey(entry.Value) || !withinBatch.Add(entry.Value))
    {
        collisions.Add(entry.Value);
    }
}

if (collisions.Count == 0)
{
    var written = new Dictionary<string, ElementId>();
    foreach (var entry in planned)
    {
        var parameter = entry.Key.LookupParameter(parameterName);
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
    // The same category only: a door and a window may both be 1.
    var holders = new Dictionary<string, List<ElementId>>();
    var numberedIds = new HashSet<ElementId>(written.Values);
    var lookedIn = new HashSet<string>();
    foreach (var entry in planned)
    {
        if (written.Count == 0) break;
        var category = entry.Key.Category;
        if (category == null) continue;
        var isType = entry.Key is ElementType;
        if (!lookedIn.Add(category.Id.ToString() + (isType ? " types" : ""))) continue;

        var others = new FilteredElementCollector(doc).OfCategoryId(category.Id);
        others = isType ? others.WhereElementIsElementType() : others.WhereElementIsNotElementType();
        foreach (var other in others)
        {
            if (numberedIds.Contains(other.Id)) continue;
            foreach (var held in other.GetParameters(parameterName)
                                      .Where(p => p.StorageType == StorageType.String)
                                      .Select(p => p.AsString())
                                      .Distinct())
            {
                if (string.IsNullOrEmpty(held) || !written.ContainsKey(held)) continue;
                if (!holders.ContainsKey(held)) holders[held] = new List<ElementId>();
                holders[held].Add(other.Id);
            }
        }
    }

    const int named = 10;
    foreach (var entry in planned)
    {
        List<ElementId> ids;
        if (!holders.TryGetValue(entry.Value, out ids)) continue;
        heldElsewhere.Add(string.Format("{0}: written on {1}, and {2} other element(s) of the same category "
            + "already had it - {3}{4}", entry.Value, written[entry.Value], ids.Count,
            string.Join(", ", ids.Take(named).Select(id => id.ToString())),
            ids.Count > named ? " and " + (ids.Count - named) + " more" : ""));
    }
}
if (alreadySo > 0)
    findings.Add(alreadySo + " had the number asked for already, so nothing was written on "
        + (alreadySo == 1 ? "it" : "them"));
if (why.Count > 0)
    findings.Add((refused.Count + ambiguous.Count) + " NOT numbered: " + string.Join("; ", why.Take(10))
        + (why.Count > 10 ? "; and " + (why.Count - 10) + " more" : ""));
