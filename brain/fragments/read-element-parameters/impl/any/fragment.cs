// NOT STANDALONE. Assumes `elements` and `parameterName` are in scope, and
// leaves `values`, `blank`, `absent`, `resolvedFrom` and `noteWording` - and,
// since version 7, `ambiguous`.
//
// VERSION 8 (2026-11-20, FRAGMENT-ISSUES row 5b-342) - "Level" asks the level
// parameters in turn and the first that HOLDS a level answers; an empty
// phantom Family Level no longer answers `absent` for an element whose level
// is in its Schedule Level. See the Level read below.
//
// THREE OUTCOMES, NOT TWO, and this is the whole point of the fragment.
//
//   values   the parameter is there and has something in it
//   blank    the parameter is there and is empty
//   absent   the element does not have that parameter at all
//
// Collapsing blank and absent into "no value" is the common shortcut and it
// hides the difference that matters: a blank parameter is a modelling job, an
// absent one is a family or a category problem, and they go to different people.
// A report that says "12 have no system name" when 9 of them cannot have one is
// a report that sends somebody to fix the wrong thing.
//
// ----------------------------------------------------------------------
// VERSION 2 - TWO WAYS THIS ANSWERED "ABSENT" WHEN THE VALUE WAS RIGHT THERE
// ----------------------------------------------------------------------
//
// Version 1 asked `e.LookupParameter(name)` and nothing else. That is correct
// for an instance parameter on a family instance and wrong for two whole
// classes of question a modeller asks every day. Both were found by reading
// what a mature library had already had to solve, not by hitting them here.
//
// 1. THE PARAMETER LIVES ON THE TYPE. Size, fire rating, manufacturer, most of
//    a schedule's columns - all held once on the type, not per instance.
//    LookupParameter on the instance returns null for every one of them, so
//    "what size are these" came back as `absent` for the entire set. The type
//    is now asked second, and `resolvedFrom` records which one answered, so
//    "they all share one value" stays distinguishable from "they each carry
//    the same value" - a different fix in the model.
//
// 2. "LEVEL" IS NOT ONE PARAMETER. There is no single way to ask an element
//    which level it is on, and this is the trap that produces a confident
//    wrong answer rather than an error:
//
//      a wall           has NO level-named parameter at all; only Element.LevelId
//      a duct or pipe   calls it "Reference Level", and Element.LevelId is invalid
//      an air terminal  does have "Level", which is why a spot check looks fine
//
//    Ask for "Level" across a mixed set with LookupParameter alone and the
//    walls and the ducts come back absent while the terminals answer. The
//    report then reads as "most of the model has no level", which is not a
//    thing that can be true. `Element.LevelId` is tried first and five
//    built-in parameters after it, RBS_START_LEVEL_PARAM last because it is
//    the one that catches MEP curves.
//
// The special case is LEVEL ONLY. Category, Family and Type are presentation -
// they are how a table is labelled, not something read off the element - and
// D-20 keeps that at the edge where the user is. Adding them here would put
// this fragment in the business of formatting.
//
// ----------------------------------------------------------------------
// VERSION 3 - "Text" ON A TEXT NOTE IS WHAT THE NOTE SAYS
// ----------------------------------------------------------------------
//
// No Heron tool read a note's wording: asked to "read what the text notes in
// this view say", a chat had to send scratch code. This fragment could not do
// it either, because a note's wording is no parameter - MEASURED 2026-10-17,
// Revit 2020: LookupParameter("Text") on a TextNote is null and
// GetParameters("Text") is empty, so every note answered `absent`.
//
// So `Text` on a text note reads the note itself, by the rule EDIT_TEXT_VALUES
// writes it by: its plain text WITHOUT the closing carriage return Revit always
// adds. `values` carries that wording as it is, `resolvedFrom` says "note", and
// `noteWording` says it so a chat can SEE it - a dictionary in a reply arrives
// as a count. There each note is one line: every paragraph end shown as \r,
// every soft line break (Shift+Enter) as \v and a backslash as \\, which are
// the marks EDIT_TEXT_VALUES takes back; then each paragraph's list type,
// indent and the number the list starts from, as Revit's FormattedText reads
// them; then any character a keyboard does not type plainly - a curly
// apostrophe, U+2019, was in the real note that started this, and a replace
// typed with a straight one finds nothing. Past 20,000 characters the rest are
// counted, not printed.
//
// VERSION 4 (2026-10-17, FRAGMENT-ISSUES 5b-737) adds what EDIT_TEXT_VALUES
// version 5 can now SET, so a check reads exactly what a format wrote: each
// paragraph's bold, italic and underline - "bold 1; partly bold 3; underline
// 5-6", all of a paragraph, part of it, or left out when none - and every
// list's own start number, where version 3 read the first paragraph's only.
//
// Not a text note, or not "Text": everything above, exactly as version 2.
//
// VERSION 7 (2026-11-11; D-54 s3, FRAGMENT-ISSUES 5b-203) - A NAME TWO
// PARAMETERS SHARE IS NOT READ. LookupParameter hands back "the first one
// encountered" when two parameters on one element share the name, and
// Autodesk's reference says that match "is determined at random" - a shared
// or project parameter bound beside a built-in one of the same name does it.
// A value read that way is a coin toss that reads like a fact. So the name is
// counted first, on the element and on the type the read falls through to,
// and an element carrying it twice goes to `ambiguous`: no value, not blank,
// not absent, and said in `findings`.
//
// VERSION 10 (2026-12-28, row 5b-3030) - ONE NAME IN PROPERTIES IS ONE PARAMETER.
// Version 9 read no duct's Middle Elevation: Revit gives that one parameter back
// twice, and two was refused. The block below says which are really two. Those
// are still in `ambiguous` and never in `values`, where a next step would take one
// text for one value - but `findings` now gives what EACH holds and whose it is.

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

// ---- TWO OF REVIT'S OWN THAT READ THE SAME ARE ONE READING (D-164, row 5b-3130) ----
// Word for word the same in every card that READS by a name and takes it; never in
// one that writes to it. tests/test_one_name_one_parameter.py holds the copies.
//
// Every element shows two called Category, both Revit's own, both holding the same
// word. Whichever is taken, the answer is the same, so it is one value. One of the
// project's or the family's among them, or two that differ, stay refused: null here.
Func<Element, string, Parameter> builtInTwinsAgree = (twinHolder, twinName) =>
{
    try
    {
        var twinsHeld = parametersNamed(twinHolder, twinName);
        if (twinsHeld.Count < 2) return null;
        foreach (var twinOne in twinsHeld)
        {
            var twinAs = twinOne.Definition as InternalDefinition;
            if (twinAs == null || twinAs.BuiltInParameter == BuiltInParameter.INVALID) return null;
        }
        // As Revit shows it, and a number as Revit stores it too: two that only round alike differ.
        var twinReadings = twinsHeld.Select(twinOne => (twinOne.AsValueString() ?? twinOne.AsString() ?? "")
            + (twinOne.StorageType == StorageType.Double
                ? " = " + twinOne.AsDouble().ToString("R", System.Globalization.CultureInfo.InvariantCulture) : ""))
            .Distinct(StringComparer.Ordinal).ToList();
        return twinReadings.Count == 1 ? twinsHeld[0] : null;
    }
    catch (Exception) { return null; }
};
// ---- the end of the twins block ----

var values = new Dictionary<ElementId, string>();
var blank = new List<ElementId>();
var absent = new List<ElementId>();
// VERSION 7 (5b-203) - see the header.
var ambiguous = new List<ElementId>();
var resolvedFrom = new Dictionary<ElementId, string>();

bool askingForLevel = string.Equals((parameterName ?? "").Trim(), "Level",
                                    StringComparison.OrdinalIgnoreCase);
bool askingText = string.Equals((parameterName ?? "").Trim(), "Text",
                                StringComparison.OrdinalIgnoreCase);
// One line per text note read, notes apart by a line break - a note's own
// wording can never hold one (Revit refuses a line feed in a note), so the
// separator cannot be mistaken for the text. Null when no note was read.
string noteWording = null;

// AsValueString() first: it gives the number as the user sees it, with the
// project's own units, which is what a modeller checks against. AsString()
// is the fallback for text parameters, where AsValueString returns null.
Func<Parameter, string> readValue = p =>
{
    string text = null;
    try { text = p.AsValueString(); } catch { }
    if (string.IsNullOrWhiteSpace(text))
    {
        try { text = p.AsString(); } catch { }
    }
    return text;
};

// VERSION 10: what each parameter of a doubled name holds and whose it is, with
// the elements that read alike, and how one alone is named.
var twiceSaid = new Dictionary<string, List<ElementId>>();
var waysToName = new List<string>();
Action<Element, List<Parameter>> noteTwice = (holder, twins) =>
{
    ambiguous.Add(holder.Id);
    var each = string.Join("; ", twins.Select(twin =>
    {
        var held = readValue(twin);
        return (string.IsNullOrWhiteSpace(held) ? "blank" : held) + " (" + toldApart(twin)[0] + ")";
    }));
    if (!twiceSaid.ContainsKey(each)) twiceSaid[each] = new List<ElementId>();
    twiceSaid[each].Add(holder.Id);
    foreach (var twin in twins)
        if (waysToName.Count < 6 && !waysToName.Contains(toldApart(twin)[1])) waysToName.Add(toldApart(twin)[1]);
};

foreach (var e in elements)
{
    if (e == null) continue;

    var note = askingText ? e as TextNote : null;
    if (note != null)
    {
        FormattedText shape = null;
        string plain = null;
        try { shape = note.GetFormattedText(); plain = shape.GetPlainText(); } catch { }
        if (plain == null) { try { plain = note.Text; } catch { } }

        var wording = (plain ?? "").TrimEnd('\r', '\n');
        if (string.IsNullOrWhiteSpace(wording)) { blank.Add(e.Id); continue; }
        values[e.Id] = wording;
        resolvedFrom[e.Id] = "note";

        var pieces = wording.Split('\r');
        var lists = new List<string>();
        var styles = new List<string>();
        if (shape == null) lists.Add("unreadable - Revit gave no formatted text");
        else
        {
            // Runs of paragraphs with the same list and indent: "1-8 ArabicNumbers from 1".
            // Read over each paragraph WITH its closing carriage return, so an
            // empty paragraph has a range too.
            int at = 0, first = 0;
            var kinds = new List<string>();
            for (int k = 0; k < pieces.Length; k++)
            {
                var whole = new TextRange(at, pieces[k].Length + 1);
                string kind;
                try { kind = shape.GetListType(whole).ToString(); } catch { kind = "unreadable"; }
                if (kind == "None") kind = "no list";
                int indent = -1;
                try { indent = shape.GetIndentLevel(whole); } catch { }
                if (indent > 0) kind += " indent " + indent;
                kinds.Add(kind);
                at += pieces[k].Length + 1;
            }
            // Each run's own start number (version 4): a note can hold two
            // lists, and the second can start anywhere. -1 off a bullet or no list.
            Func<int, int> startOf = k =>
            {
                int startsAt = 0;
                for (int j = 0; j < k; j++) startsAt += pieces[j].Length + 1;
                try { return shape.GetListStartNumber(new TextRange(startsAt, pieces[k].Length + 1)); }
                catch { return -1; }
            };
            for (int k = 1; k <= kinds.Count; k++)
            {
                if (k < kinds.Count && kinds[k] == kinds[first]) continue;
                var startNumber = startOf(first);
                lists.Add((k - 1 == first ? (first + 1).ToString() : (first + 1) + "-" + k) + " "
                    + kinds[first] + (startNumber > 0 ? " from " + startNumber : ""));
                first = k;
            }

            // Version 4: bold, italic and underline, paragraph by paragraph -
            // "bold 1; partly bold 3; underline 5-6". A paragraph is all one
            // way, partly, or not at all, as Revit's FormatStatus says.
            at = 0;
            var all = new List<int>[3];
            var part = new List<int>[3];
            for (int s = 0; s < 3; s++) { all[s] = new List<int>(); part[s] = new List<int>(); }
            for (int k = 0; k < pieces.Length; k++)
            {
                if (pieces[k].Length > 0)
                {
                    var chars = new TextRange(at, pieces[k].Length);
                    for (int s = 0; s < 3; s++)
                    {
                        var status = FormatStatus.None;
                        try
                        {
                            status = s == 0 ? shape.GetBoldStatus(chars)
                                : s == 1 ? shape.GetItalicStatus(chars) : shape.GetUnderlineStatus(chars);
                        }
                        catch { }
                        if (status == FormatStatus.All) all[s].Add(k + 1);
                        else if (status == FormatStatus.Mixed) part[s].Add(k + 1);
                    }
                }
                at += pieces[k].Length + 1;
            }
            Func<List<int>, string> runsOf = numbers =>
            {
                var said = new List<string>();
                for (int a = 0; a < numbers.Count; a++)
                {
                    int b = a;
                    while (b + 1 < numbers.Count && numbers[b + 1] == numbers[b] + 1) b++;
                    said.Add(b == a ? numbers[a].ToString() : numbers[a] + "-" + numbers[b]);
                    a = b;
                }
                return string.Join(", ", said);
            };
            string[] styleWords = { "bold", "italic", "underline" };
            for (int s = 0; s < 3; s++)
            {
                if (all[s].Count > 0) styles.Add(styleWords[s] + " " + runsOf(all[s]));
                if (part[s].Count > 0) styles.Add("partly " + styleWords[s] + " " + runsOf(part[s]));
            }
        }

        var unusual = new List<string>();
        foreach (var ch in wording)
        {
            if (ch <= 126 || ch == '\v') continue;
            var named = string.Format("{0} (U+{1:X4})", ch, (int)ch);
            if (!unusual.Contains(named)) unusual.Add(named);
        }

        // A note in no list at all - most of them - says so in two words.
        var listed = lists.Count == 1 && lists[0].EndsWith(" no list") ? "no list"
            : "lists: " + string.Join(", ", lists);
        var line = string.Format("note {0}, {1} paragraph(s): {2} || {3}{4}{5}", e.Id, pieces.Length,
            wording.Replace("\\", "\\\\").Replace("\r", "\\r").Replace("\v", "\\v"),
            listed,
            styles.Count > 0 ? " || " + string.Join("; ", styles) : "",
            unusual.Count > 0 ? " || not typed plainly: " + string.Join(", ", unusual) : "");
        noteWording = noteWording == null ? line : noteWording + "\n" + line;
        continue;
    }

    if (askingForLevel)
    {
        // Element.LevelId is the only thing that answers for a wall, and it is
        // invalid on an MEP curve - so neither route alone is enough.
        ElementId levelId = ElementId.InvalidElementId;
        try { levelId = e.LevelId; } catch { }

        // VERSION 8 (FRAGMENT-ISSUES rows 5b-342 and 5b-335): the five in
        // turn, and the first that holds a LEVEL answers. Version 7 took the
        // first of them get_Parameter returned at all - and on a work
        // plane-based diffuser on a level's plane it returns an empty "Level"
        // the element does not carry, so a diffuser whose Schedule Level is
        // Level 1 was answered `absent`, "not on a level".
        if (levelId == ElementId.InvalidElementId)
        {
            foreach (var which in new[] { BuiltInParameter.FAMILY_LEVEL_PARAM,
                                          BuiltInParameter.SCHEDULE_LEVEL_PARAM,
                                          BuiltInParameter.LEVEL_PARAM,
                                          BuiltInParameter.INSTANCE_REFERENCE_LEVEL_PARAM,
                                          BuiltInParameter.RBS_START_LEVEL_PARAM })
            {
                Parameter lp = null;
                try { lp = e.get_Parameter(which); } catch { lp = null; }
                if (lp == null || lp.StorageType != StorageType.ElementId) continue;
                ElementId held = ElementId.InvalidElementId;
                try { held = lp.AsElementId(); } catch { }
                if (held == null || held == ElementId.InvalidElementId) continue;
                if (e.Document.GetElement(held) is Level) { levelId = held; break; }
            }
        }

        if (levelId == null || levelId == ElementId.InvalidElementId)
        {
            // Genuinely not on a level - a view-specific annotation, a group, a
            // level itself. That is `absent`, and it is a real answer.
            absent.Add(e.Id);
            continue;
        }

        var levelElement = e.Document.GetElement(levelId);
        var levelName = levelElement == null ? null : levelElement.Name;
        if (string.IsNullOrWhiteSpace(levelName)) blank.Add(e.Id);
        else
        {
            values[e.Id] = levelName;
            resolvedFrom[e.Id] = "level";
        }
        continue;
    }

    // VERSION 11 (D-164, row 5b-3130): two of Revit's own that read the same - Category,
    // on every element - are one value. Anything else twice is refused as before.
    var onInstance = parametersNamed(e, parameterName);
    var instanceCount = onInstance.Count;
    var agreed = instanceCount > 1 ? builtInTwinsAgree(e, parameterName) : null;
    if (instanceCount > 1 && agreed == null) { noteTwice(e, onInstance); continue; }

    var p = agreed ?? onInstance.FirstOrDefault();
    string from = "instance";

    if (p == null)
    {
        // The type is asked SECOND, never first: an instance parameter of the
        // same name must win, because that is the one the modeller edited.
        Element typeElement = null;
        try { typeElement = e.Document.GetElement(e.GetTypeId()); } catch { }
        if (typeElement != null)
        {
            var onType = parametersNamed(typeElement, parameterName);
            var typeCount = onType.Count;
            var agreedOnType = typeCount > 1 ? builtInTwinsAgree(typeElement, parameterName) : null;
            if (typeCount > 1 && agreedOnType == null) { noteTwice(e, onType); continue; }

            p = agreedOnType ?? onType.FirstOrDefault();
            from = "type";
        }
    }

    if (p == null)
    {
        absent.Add(e.Id);
        continue;
    }

    var text = readValue(p);
    if (string.IsNullOrWhiteSpace(text)) blank.Add(e.Id);
    else
    {
        values[e.Id] = text;
        resolvedFrom[e.Id] = from;
    }
}

// Past 20,000 characters the remaining notes are counted, not printed - their
// wording is still in `values`. A note is never cut in half.
if (noteWording != null && noteWording.Length > 20000)
{
    var every = noteWording.Split('\n');
    var printed = new List<string>();
    int size = 0;
    foreach (var one in every)
    {
        if (printed.Count > 0 && size + one.Length > 20000) break;
        printed.Add(one);
        size += one.Length + 1;
    }
    noteWording = string.Join("\n", printed) + (printed.Count < every.Length
        ? string.Format("\n... and {0} more text note(s) not printed here - read fewer at a time",
            every.Length - printed.Count)
        : "");
}

// ----------------------------------------------------------------------
// VERSION 5 - THE ANSWER IN WORDS, SO IT SURVIVES ANY FORMATTER
// ----------------------------------------------------------------------
//
// `values` and `resolvedFrom` are dictionaries, and a dictionary reached a
// chat as its count alone: on 2026-10-22 (Revit 2020, session 78736) one
// parameter read on four connectors answered "values 4 entry(ies)" and not
// one value (FRAGMENT-ISSUES 5b-1325). The add-in now sends a dictionary's
// first entries beside its count; this line is the same answer in the
// fragment's own words, so it holds whatever add-in or formatter carries it:
// each element's id, its value and where the value came from - EVERY one
// (version 6, 2026-10-28: version 5 said the first twelve and how many more,
// and the 38 volume control dampers of a real project took some forty reads
// to tabulate) - then the blank and the absent ones by id, all of them. A
// value is cut at 60 characters, as a list item is - a text note's wording is
// whole in `noteWording`.
//
// VERSION 9 (2026-12-28, row 5b-2834) - PAST 50 VALUES IT COUNTS THEM. On 3,056
// pipe fittings of Revit 2024 one answer held every value twice, 69,070 characters
// here and 41,517 in `values`, and "instance" 3,056 times in `resolvedFrom`. Now
// this line says each different value with how many hold it, the 20 most common,
// and `values` alone says which element holds which. Where every value came from
// the same place, that is said once and `resolvedFrom` is left empty. The blank,
// absent and ambiguous ids are still all here: nothing else prints them all. Up to
// 50 values the answer is version 8's, word for word.
var findings = "";
{
    var asked = (parameterName ?? "").Trim();
    Func<string, string> cut = text => text == null ? "" : text.Length > 60 ? text.Substring(0, 60) + "..." : text;
    Func<IList<ElementId>, string> ids = list =>
        string.Join(", ", list.Select(id => id.ToString()));

    var said = new List<string>();
    var line = "\"" + asked + "\": " + values.Count + " of " + elements.Count + " carry a value, "
        + blank.Count + " blank, " + absent.Count + " absent"
        // VERSION 10: said beside the counts, so that "0 absent" never reads as all well.
        + (ambiguous.Count > 0 ? ", AND " + ambiguous.Count + " NOT READ AS ONE VALUE - the name is on them more "
            + "than once, see the end." : ".");
    if (values.Count > 50)
    {
        // VERSION 9 (row 5b-2834) - see the header.
        var sources = resolvedFrom.Values.Distinct().ToList();
        var same = values.GroupBy(pair => pair.Value).OrderByDescending(one => one.Count()).ToList();
        var most = same.Take(20).Select(one => "\"" + cut(one.Key) + "\" on " + one.Count()).ToList();
        line += same.Count == 1
            ? " All " + values.Count + " hold \"" + cut(same[0].Key) + "\"."
            : " They hold " + same.Count + " different values" + (most.Count < same.Count
                ? ", the " + most.Count + " most common: " : ": ") + string.Join("; ", most) + ".";
        line += " Which element holds which is in `values`, as far as this reply prints it.";
        if (sources.Count == 1)
        {
            line += " Every one was read from the " + sources[0] + ", so `resolvedFrom` is left empty.";
            resolvedFrom.Clear();
        }
    }
    else foreach (var pair in values)
    {
        string from;
        said.Add(pair.Key + ": " + cut(pair.Value)
            + (resolvedFrom.TryGetValue(pair.Key, out from) ? " (" + from + ")" : ""));
    }
    if (said.Count > 0)
        line += " " + string.Join("; ", said) + ".";
    if (blank.Count > 0) line += " Blank: " + ids(blank) + ".";
    if (absent.Count > 0) line += " Absent: " + ids(absent) + ".";
    if (ambiguous.Count > 0)
        line += " " + ambiguous.Count + " element(s) carry TWO OR MORE parameters called '" + asked
            + "', on the element or on its type. What each holds, none of them chosen: "
            + string.Join(" | ", twiceSaid.Select(pair => pair.Key + " - " + ids(pair.Value)))
            + ". To read one alone, name it " + string.Join(" or ", waysToName) + ".";
    findings = line;
}
