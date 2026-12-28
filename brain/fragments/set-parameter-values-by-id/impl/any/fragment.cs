// NOT STANDALONE. Assumes `doc`, `rows`, `keepFace`, `renameViews`, `csvPath`
// and `blankCells` are in scope, and leaves `written`, `resultJson`,
// `stale`, `refused`, `findings`, `rowsMatched`, `rowsUnmatched`,
// `blankCellsSkipped`, `cellsCleared`, `valuesRejected` and `rowFindings`
// behind. VERSION 7: `csvPath` and `blankCells` are
// IMPORT_PARAMETER_VALUES', merged in - see "a CSV file" below; `rows` left
// out reads "none", no rows, for a run from a file. `keepFace` is version 3's and the card reads it as "none" when it is
// left out - see "keep a face" below. `renameViews` is version 5's, "none"
// when left out - see "a level's name" below.
//
// ASSUMES AN OPEN TRANSACTION. It does not start one: the operation's
// TransactionGroup makes the whole Apply one entry in Revit's undo list.
//
// TWO WAYS TO NAME THE ELEMENTS, AND THE FIRST ROW SAYS WHICH (version 2).
//
//   BY ID - version 1, for the Companion's table and the loads Finalize:
//   rows `id|uniqueId|parameter|was|new`. Its code below is unchanged but
//   for two `keyed` guards that make it step aside.
//
//   BY ID ALONE - version 13 (row 5b-2247): `id|parameter|new`, for one value
//   on one element whose id is known. See "an element id alone" below.
//
//   BY ANY PARAMETER VALUE - a room's Number, a sheet's Sheet Number, a
//   Mark: a first row `key=Number|in=Rooms`, then `5|Name=Lift 02` for each
//   element. A caller cannot get element ids out of a reply - a list stops
//   at three - so giving 13 rooms 13 names took 26 calls, a find and a write
//   per room (FRAGMENT-ISSUES 5b-459). A key that names no element, or more
//   than one, refuses THAT ROW by name and never guesses.
//
//   VERSION 4 (5b-1260): `types=yes` on the first row looks among the TYPES
//   in those categories, not the elements placed from them - a column type's
//   Material is one row, `key=Type Name|in=Columns|types=yes`. Left out it is
//   no, and the search is version 3's. And a parameter holding another
//   element takes a NAME, by either shape (5b-1259) - see "an element
//   reference takes a name".
//
//   VERSION 8 (2026-11-11): A KEY WITH A * IS A PATTERN and names EVERY
//   element (or type) in the search whose key matches it - `*` alone every
//   one, `600*` every one starting 600 - ignoring case, as Revit names types.
//   The same values go onto all of them, so "clear Manufacturer, Model and URL
//   on every type of this family" is ONE row:
//   `key=Type Name|in=Air Terminals|types=yes|Family Name=KDF Square
//   Diffuser;*|Manufacturer=|Model=|URL=`. A pattern row is ALL OR NOTHING ON
//   ITS OWN: one element it names that lacks a parameter, holds it read-only,
//   or turns a value down, and NOTHING on that row is written, the elements
//   named. A blank value - `Manufacturer=` - writes empty text, as on any row.
//   A key that is some element's whole value is still that one key, star and
//   all, exactly as before.
//
//   VERSION 12 (2026-12-26, issues #2161, #2192 and #2121): THE KEYED WAY SAYS
//   WHAT IT DID. `applied` and `readBack` were filled for id rows only, so a
//   keyed run that wrote printed `applied false` and `readBack 0` beside its
//   own `written`. And `written` counted a row before reading it back; now a
//   row counts only when every value on it reads back as asked, by the id rows'
//   rule, and one that does not is in `valuesRejected` and named. Both ways, a
//   type's name and a list value are refused WITH THE TOOL THAT TAKES THEM.
//
// BY ID: TWO PASSES, AND THE FIRST WRITES NOTHING. Every row is checked
// against the model before any row is written - still there, the same
// element, the parameter there once, writable, and still holding the value
// the table SHOWED. One failure and nothing is written at all (Article 12c;
// the owner's answer to docs/40 section 18 question 2). A half-applied table
// is the "preview that expired" the Constitution forbids.
//
// THE BACKSLASH AND THE QUOTE ARE BUILT FROM THEIR CHARACTER CODES; see
// read-element-table for why.

var written = 0;
var alreadySo = 0;
var stale = new List<string>();
var refused = new List<string>();
var findings = new List<string>();
var resultJson = "";

var backslash = ((char)92).ToString();
var quote = ((char)34).ToString();

Func<string, string> esc = text =>
{
    if (text == null) return "null";
    var sb = new System.Text.StringBuilder(quote);
    foreach (var c in text)
    {
        if (c == (char)92) sb.Append(backslash + backslash);
        else if (c == (char)34) sb.Append(backslash + quote);
        else if (c < (char)32) sb.Append(backslash + "u" + ((int)c).ToString("x4"));
        else sb.Append(c);
    }
    return sb.Append(quote).ToString();
};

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

Func<string, string> same = text => (text ?? "").Trim();

// WHAT COUNTS AS "STILL THE SAME". Text is compared EXACTLY - a Comment
// changed in Revit from "A" to " A " is a change, and trimming would have
// written over it (Codex review of #362). A number, a length or a tick box
// is compared by its display string trimmed, because that is the form both
// sides read it in.
Func<Parameter, string, bool> unchanged = (p, was) =>
    p.StorageType == StorageType.String
        ? (readValue(p) ?? "") == (was ?? "")
        : same(readValue(p)) == same(was);

// A TICK BOX IS FOUND BY WHAT IT IS, NOT BY WHAT IT SAYS. Version 1 looked for
// the display words "Yes" or "No", which a Revit in another language does not
// show. This is write-element-parameters' own version-safe check, the same
// text, so the two cannot disagree about which parameter is a Yes/No.
// SpecTypeId.Boolean.YesNo on 2022 and later; null on 2020 and 2021, which
// answer through ParameterType instead.
var yesNoSpecs = typeof(Document).Assembly.GetType(typeof(Document).Namespace + ".SpecTypeId+Boolean");
var yesNoProperty = yesNoSpecs == null ? null : yesNoSpecs.GetProperty("YesNo",
    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
var yesNoSpec = yesNoProperty == null ? null : yesNoProperty.GetValue(null, null);

Func<Parameter, bool> isYesNo = p =>
{
    if (p.StorageType != StorageType.Integer) return false;
    try
    {
        var definition = p.Definition;
        if (definition == null) return false;

        var getDataType = definition.GetType().GetMethod("GetDataType", System.Type.EmptyTypes);
        if (getDataType != null && yesNoSpec != null)
        {
            var spec = getDataType.Invoke(definition, null);
            if (spec == null) return false;
            // NameEquals, because a spec id carries its version -
            // "...bool-1.0.0" - and a parameter made under another version
            // must still read as a tick box.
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
        // Not known to be a tick box, so it takes the version 3 road, where
        // SetValueString refused the two Yes/No values measured rather than
        // writing them wrongly.
        return false;
    }
};

// ===========================================================================
// AN ELEMENT REFERENCE TAKES A NAME (FRAGMENT-ISSUES 5b-1259).
// ===========================================================================
//
// A parameter that holds another element - a Material, a Level, a type - was
// refused or handed to SetValueString, which takes no name: on Revit 2020 a
// column type's Material was refused 'TRG_Material_Teak_Wood' that way, and a
// mullion type's Material before it. So a NAME is now looked up, exactly:
// a material and a level by Name, a family type as "Family: Type", the way
// Properties shows it. Matching none, or two, is refused by name - never
// guessed (D-33) - and the id Revit holds afterwards is read back.
//
// WHAT THE NAME MAY BE is narrowed first, so a name cannot land on the wrong
// kind of element: by what the parameter holds now (a type: types of that
// category only), else by its definition - Material, or on 2020 and 2021 a
// FamilyType - read by reflection like the Yes/No above, since
// `ParameterType` is gone from 2023 and `SpecTypeId.Reference` begins at
// 2022. A parameter holding <By Category> and saying nothing more is matched
// against all three kinds, and a name two of them share is refused.
// Anything else it holds - a phase, a view template - is matched against its own
// kind: see "THE NAME AS PROPERTIES SHOWS IT" below.
//
// No ElementId is built from a number: the id comes from the element found.
var materialSpecProperty = (typeof(Document).Assembly.GetType(typeof(Document).Namespace + ".SpecTypeId+Reference")
    ?? typeof(object)).GetProperty("Material",
    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
var materialSpec = materialSpecProperty == null ? null : materialSpecProperty.GetValue(null, null);

// kind, category (types only), name, id - every material, level and type in
// this document, read once, the first time a name is asked for.
List<Tuple<string, ElementId, string, ElementId>> namedElements = null;

// ===========================================================================
// THE NAME AS PROPERTIES SHOWS IT, AND EVERY OTHER KIND (row 5b-2952).
// ===========================================================================
//
// Properties shows "120/208 Wye" for a panel's Distribution System, and only
// "Distribution System: 120/208 Wye" was taken. So the full name is looked for
// first, as before, and then the bare one - among the elements this parameter
// may hold and nowhere else. One is taken and said in `takenByName`; several
// are refused, each named in full.
//
// WHAT IT MAY HOLD is read off what it holds now: elements of the same class,
// and of the same category where it has one. When it holds nothing, the
// built-in parameter says which class - the list below. Classes and parameters
// are named as text because a release may lack one: Revit 2020 has no circuit
// naming scheme, and Revit 2027 no longer has two of the hook parameters.
//
// "None" and a blank empty a reference, where Revit lets it be empty. An
// element that is really called None is looked for first.
var takenByName = new List<string>();
var holdsByParameter = new Dictionary<BuiltInParameter, Tuple<string, string>>();
foreach (var kindLine in new[]
{
    "phase|Phase|PHASE_CREATED,PHASE_DEMOLISHED,VIEW_PHASE,ROOM_PHASE",
    "phase filter|PhaseFilter|VIEW_PHASE_FILTER",
    "scope box|OST_VolumeOfInterest|VIEWER_VOLUME_OF_INTEREST_CROP,DATUM_VOLUME_OF_INTEREST",
    "guide grid|OST_GuideGrid|SHEET_GUIDE_GRID",
    "view template|View|VIEW_TEMPLATE,VIEW_TEMPLATE_FOR_SCHEDULE",
    "analysis display style|Analysis.AnalysisDisplayStyle|VIEW_ANALYSIS_DISPLAY_STYLE",
    "distribution system|Electrical.DistributionSysType|RBS_FAMILY_CONTENT_DISTRIBUTION_SYSTEM,RBS_FAMILY_CONTENT_SECONDARY_DISTRIBSYS",
    "circuit naming scheme|Electrical.CircuitNamingScheme|RBS_ELEC_CIRCUIT_NAMING",
    "wire type|Electrical.WireType|RBS_ELEC_CIRCUIT_WIRE_TYPE_PARAM",
    "pipe segment|Plumbing.PipeSegment|RBS_PIPE_SEGMENT_PARAM",
    "rebar cover|Structure.RebarCoverType|CLEAR_COVER,CLEAR_COVER_TOP,CLEAR_COVER_BOTTOM,CLEAR_COVER_OTHER,CLEAR_COVER_INTERIOR,CLEAR_COVER_EXTERIOR",
    "rebar hook|Structure.RebarHookType|REBAR_ELEM_HOOK_START_TYPE,REBAR_ELEM_HOOK_END_TYPE,REBAR_SHAPE_HOOK_START_TYPE,REBAR_SHAPE_HOOK_END_TYPE",
    "image|ImageType|ALL_MODEL_IMAGE,ALL_MODEL_TYPE_IMAGE,REBAR_SHAPE_IMAGE",
    "space type|Analysis.HVACLoadSpaceType|ROOM_SPACE_TYPE_PARAM",
    "construction type|Mechanical.MEPBuildingConstruction|ROOM_CONSTRUCTION_SET_PARAM",
})
{
    var kindParts = kindLine.Split('|');
    foreach (var parameterWord in kindParts[2].Split(','))
    {
        BuiltInParameter itsParameter;
        if (Enum.TryParse(parameterWord, out itsParameter))
            holdsByParameter[itsParameter] = Tuple.Create(kindParts[0], kindParts[1]);
    }
}

// Every element of one class or one category: its name in full, its bare name
// and its id. Read once for each kind asked for.
var choicesRead = new Dictionary<string, List<Tuple<string, string, ElementId>>>();
Func<System.Type, ElementId, bool, List<Tuple<string, string, ElementId>>> choicesOf = (ofClass, ofCategory, templates) =>
{
    var choiceKey = ofClass.FullName + "|" + ofCategory + "|" + templates;
    List<Tuple<string, string, ElementId>> choices;
    if (choicesRead.TryGetValue(choiceKey, out choices)) return choices;
    choices = new List<Tuple<string, string, ElementId>>();
    var everything = new FilteredElementCollector(doc).WherePasses(new LogicalOrFilter(
        new ElementIsElementTypeFilter(true), new ElementIsElementTypeFilter(false)));
    if (ofCategory != null) everything = everything.OfCategoryId(ofCategory);
    foreach (var e in everything)
    {
        if (e.GetType() != ofClass && (ofClass == typeof(Element) || !ofClass.IsInstanceOfType(e))) continue;
        var asView = e as View;
        if (asView != null && asView.IsTemplate != templates) continue;
        var bareName = "";
        try { bareName = e.Name ?? ""; } catch (Exception) { }
        if (bareName.Length == 0) continue;
        var asType = e as ElementType;
        choices.Add(Tuple.Create(asType != null && !string.IsNullOrEmpty(asType.FamilyName)
            ? asType.FamilyName + ": " + bareName : bareName, bareName, e.Id));
    }
    choicesRead[choiceKey] = choices;
    return choices;
};

// The names a refusal shows: those that share a word with the one given, or -
// where the kind is known and none does - the first of all there are.
Func<IEnumerable<string>, string, bool, string> namesNear = (names, given, listAll) =>
{
    var all = names.Distinct().OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
    var low = given.ToLowerInvariant();
    var givenWords = low.Split(' ', ':', '-', '_', ',').Where(w => w.Length > 2).ToArray();
    var near = all.Where(n => n.ToLowerInvariant().Contains(low)
        || givenWords.Any(w => n.ToLowerInvariant().Contains(w))).ToList();
    if (near.Count == 0 && !listAll) return "";
    if (near.Count == 0 && all.Count == 0) return ". This model has none";
    var toShow = near.Count > 0 ? near : all;
    return (near.Count > 0 ? ". Near it: " : ". There are: ")
        + string.Join(", ", toShow.Take(8).Select(n => "'" + n + "'").ToArray())
        + (toShow.Count > 8 ? " and " + (toShow.Count - 8) + " more" : "");
};
var emptyWords = new[] { "", "none", "<none>", "(none)", "<by category>" };

// The id a name resolves to, or null and the reason in words.
Func<Parameter, string, Tuple<ElementId, string>> referenceByName = (p, text) =>
{
    var said = (text ?? "").Trim();
    var kind = "any";
    ElementId categoryId = null;
    Tuple<string, string> itsKind = null;
    System.Type itsClass = null;
    var asTemplate = false;
    try
    {
        var heldId = p.AsElementId();
        var held = heldId == null || heldId == ElementId.InvalidElementId ? null : doc.GetElement(heldId);
        var itsDefinition = p.Definition as InternalDefinition;
        if (itsDefinition != null) holdsByParameter.TryGetValue(itsDefinition.BuiltInParameter, out itsKind);
        if (held is Material) kind = "material";
        else if (held is Level) kind = "level";
        else if (held is ElementType)
        {
            kind = "type";
            itsClass = held.GetType();
            if (held.Category != null) categoryId = held.Category.Id;
        }
        else if (held != null)
        {
            // Its own kind, by class and category. A view template is any view
            // that is a template: Revit refuses one of the wrong kind itself.
            kind = "listed";
            asTemplate = held is View && ((View)held).IsTemplate;
            itsClass = asTemplate ? typeof(View) : held.GetType();
            if (!asTemplate && held.Category != null) categoryId = held.Category.Id;
            if (itsKind == null) itsKind = Tuple.Create(asTemplate ? "view template" : held.GetType().Name, "");
        }
        else if (itsKind != null && (itsKind.Item2.StartsWith("OST_")
                 || typeof(Document).Assembly.GetType(typeof(Document).Namespace + "." + itsKind.Item2) != null))
        {
            kind = "listed";
            asTemplate = itsKind.Item1 == "view template";
            BuiltInCategory itsCategory;
            if (Enum.TryParse(itsKind.Item2, out itsCategory))
            {
                itsClass = typeof(Element);
                var itsOwn = Category.GetCategory(doc, itsCategory);
                if (itsOwn != null) categoryId = itsOwn.Id;
                else kind = "any";
            }
            else itsClass = typeof(Document).Assembly.GetType(typeof(Document).Namespace + "." + itsKind.Item2);
        }
        else if (p.Definition != null)
        {
            var definition = p.Definition;
            var getDataType = definition.GetType().GetMethod("GetDataType", System.Type.EmptyTypes);
            if (getDataType != null && materialSpec != null)
            {
                var spec = getDataType.Invoke(definition, null);
                var nameEquals = spec == null ? null
                    : spec.GetType().GetMethod("NameEquals", new[] { materialSpec.GetType() });
                if (spec != null && (nameEquals != null
                        ? (bool)nameEquals.Invoke(spec, new[] { materialSpec })
                        : spec.Equals(materialSpec)))
                    kind = "material";
            }
            else
            {
                var parameterType = definition.GetType().GetProperty("ParameterType");
                var dataKind = parameterType == null ? null : parameterType.GetValue(definition, null);
                var word = dataKind == null ? "" : dataKind.ToString();
                if (word == "Material") kind = "material";
                else if (word == "FamilyType") kind = "type";
            }
        }
    }
    catch (Exception)
    {
        kind = "any";
        categoryId = null;
    }

    var what = kind == "material" ? "material" : kind == "level" ? "level"
        : kind == "type" ? itsKind != null ? itsKind.Item1 : "family type" + (categoryId == null ? "" : " of that category")
        : kind == "listed" ? itsKind.Item1
        : "material, level or family type";
    var toEmpty = Array.IndexOf(emptyWords, said.ToLowerInvariant()) >= 0
        && (!said.StartsWith("<By", StringComparison.OrdinalIgnoreCase) || kind == "material" || kind == "any");
    // A value left out by mistake must not empty what the parameter holds.
    if (said.Length == 0)
        return Tuple.Create((ElementId)null, "no value was given, and a blank does not empty it. Type None to empty it");

    // Row 5b-2952: the elements this parameter may hold, by full name, then bare.
    var mayHold = kind == "listed" || (kind == "type" && itsClass != null) ? choicesOf(itsClass, categoryId, asTemplate)
        : kind == "type" ? choicesOf(typeof(ElementType), null, false) : null;
    if (kind == "listed")
    {
        var full = mayHold.Where(c => c.Item1 == said).ToList();
        if (full.Count == 1) return Tuple.Create(full[0].Item3, (string)null);
    }

    if (namedElements == null)
    {
        namedElements = new List<Tuple<string, ElementId, string, ElementId>>();
        foreach (var m in new FilteredElementCollector(doc).OfClass(typeof(Material)))
            namedElements.Add(Tuple.Create("material", (ElementId)null, m.Name, m.Id));
        foreach (var l in new FilteredElementCollector(doc).OfClass(typeof(Level)))
            namedElements.Add(Tuple.Create("level", (ElementId)null, l.Name, l.Id));
        foreach (var e in new FilteredElementCollector(doc).WhereElementIsElementType())
        {
            var t = e as ElementType;
            if (t == null || string.IsNullOrEmpty(t.FamilyName)) continue;
            namedElements.Add(Tuple.Create("type", t.Category == null ? null : t.Category.Id,
                t.FamilyName + ": " + t.Name, t.Id));
        }
    }

    var hits = namedElements.Where(n => (kind == "any" || n.Item1 == kind)
        && (categoryId == null || categoryId.Equals(n.Item2))
        && n.Item3 == said).ToList();
    if (hits.Count == 1) return Tuple.Create(hits[0].Item4, (string)null);
    if (hits.Count == 0)
    {
        // The bare name, only among what this parameter may hold.
        var bareHits = mayHold == null ? new List<Tuple<string, string, ElementId>>()
            : mayHold.Where(c => c.Item2 == said).ToList();
        if (bareHits.Count == 1)
        {
            var took = "'" + said + "' was taken as " + what + " '" + bareHits[0].Item1 + "' (id " + bareHits[0].Item3 + ")";
            if (bareHits[0].Item1 != said && !takenByName.Contains(took)) takenByName.Add(took);
            return Tuple.Create(bareHits[0].Item3, (string)null);
        }
        if (bareHits.Count > 1)
            return Tuple.Create((ElementId)null, bareHits.Count + " are called '" + said + "' - name the one meant: "
                + string.Join(", ", bareHits.Take(8).Select(c => "'" + c.Item1 + "' (id " + c.Item3 + ")").ToArray())
                + (bareHits.Count > 8 ? " and " + (bareHits.Count - 8) + " more" : ""));
        if (toEmpty) return Tuple.Create(ElementId.InvalidElementId, (string)null);
        return Tuple.Create((ElementId)null, "no " + what + " in this model is called '" + said + "'"
            + (kind == "any" ? " - a family type is named 'Family: Type'" : "")
            + ". Names are matched exactly"
            + (mayHold != null ? namesNear(mayHold.Select(c => c.Item1), said, true)
                : namesNear(namedElements.Where(n => kind == "any" || n.Item1 == kind).Select(n => n.Item3), said, kind != "any")));
    }
    return Tuple.Create((ElementId)null, hits.Count + " elements in this model are called '" + said + "' ("
        + string.Join(", ", hits.Take(3).Select(n => n.Item1 + " " + n.Item4).ToArray())
        + ") - which one is meant would be a guess");
};

var ticked = new[] { "yes", "true", "on", "1", "ticked" };
var unticked = new[] { "no", "false", "off", "0", "unticked" };

// VERSION 11 (2026-11-24, FRAGMENT-ISSUES 5b-2017): A TICK BOX TAKES 1 OR 0,
// AND ANY OTHER VALUE IS TURNED DOWN WHILE THE ROWS ARE CHECKED - before any
// row is written, in the same words for an id row, a CSV cell and a keyed row.
// Until then '-1' reached the write, Revit would not take it, and the run
// THREW: on Revit 2020, 2026-11-24, six shared Yes/No sheet parameters in a
// CSV on a real project ended `fragment_threw` - the right words,
// nothing kept, but the shape of a crash.
Func<Parameter, string, string, string> yesNoAsks = (p, name, value) =>
{
    if (p == null || !isYesNo(p)) return null;
    var said = same(value).ToLowerInvariant();
    if (Array.IndexOf(ticked, said) >= 0 || Array.IndexOf(unticked, said) >= 0) return null;
    return name + " is a Yes/No, which takes 1 or 0 (yes or no) - not '" + (value ?? "") + "'";
};

// ONE NAME, SEVERAL PARAMETERS - AND WHEN ONLY ONE OF THEM CAN BE WRITTEN, THAT
// ONE IS MEANT. A sheet carries its own Sheet Number and, being a view, a second
// read-only "Sheet Number" saying which sheet it sits on; version 1 refused
// both, so no sheet number could be edited (the owner, 2026-09-29, on the
// first table he opened). D-54 s3 forbids GUESSING between parameters that
// could each be written; when every one but one is read-only there is nothing
// to guess, because a write can only land on that one. Two or more writable
// still refuses, exactly as before (FRAGMENT-ISSUES 5b-203).
//
// VERSION 6 (FRAGMENT-ISSUES 5b-1344): A PARAMETER NAMED BY ITS GUID. Two
// SHARED parameters can carry one name - Revit tells shared parameters apart
// by GUID, never by name - and when both can be written the rule above
// refuses both, so neither could be written at all. Seen 2026-10-28 on Revit
// 2020 in a real project: every duct accessory carries two writable "Equipment
// Tag" parameters, one holding the tags and one blank everywhere. A name
// written "Equipment Tag {e133774c-3f62-45f1-a0c6-7e6c6238380b}" now means the
// ONE parameter with that GUID, and only while it is still called that: a GUID
// under another name, or one the element does not carry, finds nothing and
// says so - never a guess (D-54 s3). REPORT_PARAMETER_INVENTORY prints every
// parameter's GUID. A name found as it is spelt is found that way first, so
// every name that worked before reaches exactly what it reached.
//
// VERSION 9 (2026-11-16, FRAGMENT-ISSUES 5b-1703): A BUILT-IN PARAMETER NAMED
// BY REVIT'S OWN NAME FOR IT. The GUID form reaches shared parameters alone,
// and two BUILT-IN parameters can carry one name too: an architectural column
// (M_Rectangular Column, Revit 2024, `villa 2`, Ajmalpshaik/Heron-AI#853 item
// B2) has two writable "Top Level", so its top level could not be set at all.
// "Top Level {FAMILY_TOP_LEVEL_PARAM}" now means the ONE parameter in the
// element's own parameter set that IS that built-in, and only while it is
// called that - the GUID form's rule. A word in the braces that is neither a
// GUID nor a name Revit gives a built-in finds nothing, as before; the
// refusal for two writable parameters names each one in the form that
// reaches it (`namedAs`). A name found as it is spelt is still found that way
// first.
//
// ONE NAME IN PROPERTIES IS ONE PARAMETER (version 15, row 5b-2962). Asked for
// "Middle Elevation" of a duct, Revit hands back the very same parameter twice;
// for a door's "Level" it adds one Properties does not show. Each is taken once,
// by its id, and where there are several the ones Properties shows are the ones
// meant. Two that are both shown are still two (D-54 s3).
Func<Element, string, IList<Parameter>> calledAs = (element, name) =>
{
    var all = element.GetParameters(name).GroupBy(p => p.Id).Select(hit => hit.First()).ToList();
    if (all.Count < 2) return all;
    var shown = element.GetOrderedParameters().Where(p => p.Definition != null && p.Definition.Name == name)
        .GroupBy(p => p.Id).Select(hit => hit.First()).ToList();
    return shown.Count > 0 ? shown : all;
};
Func<Element, string, IList<Parameter>> parametersCalled = (element, parameterName) =>
{
    var found = calledAs(element, parameterName);
    if (found.Count > 0) return found;
    var text = (parameterName ?? "").Trim();
    var open = text.LastIndexOf('{');
    if (open < 0 || !text.EndsWith("}")) return found;
    var inBraces = text.Substring(open + 1, text.Length - open - 2).Trim();
    var called = text.Substring(0, open).Trim();
    Guid guid;
    if (Guid.TryParse(inBraces, out guid))
    {
        var byGuid = new List<Parameter>();
        var one = element.get_Parameter(guid);
        if (one != null && (called.Length == 0 || (one.Definition != null && one.Definition.Name == called)))
            byGuid.Add(one);
        return byGuid;
    }
    // VERSION 9: a built-in, by the name Revit's API gives it - letters first,
    // so a number in braces never reads as one.
    BuiltInParameter builtIn;
    if (inBraces.Length == 0 || !char.IsLetter(inBraces[0])
        || !Enum.TryParse(inBraces, false, out builtIn) || !Enum.IsDefined(typeof(BuiltInParameter), builtIn)
        || builtIn == BuiltInParameter.INVALID)
        return found;
    var byBuiltIn = new List<Parameter>();
    foreach (Parameter one in element.Parameters)
    {
        var definition = one.Definition as InternalDefinition;
        if (definition == null || definition.BuiltInParameter != builtIn) continue;
        if (called.Length == 0 || definition.Name == called) byBuiltIn.Add(one);
    }
    return byBuiltIn.Count == 1 ? byBuiltIn : new List<Parameter>();
};

// VERSION 9: how to name each writable parameter of one name so that only it
// is reached - a built-in by Revit's name for it, a shared one by its GUID. A
// project parameter has no second name: renaming it is the way out.
Func<Element, string, string> namedAs = (element, name) =>
{
    var ways = new List<string>();
    foreach (var one in calledAs(element, name))
    {
        if (one.IsReadOnly) continue;
        var definition = one.Definition as InternalDefinition;
        if (definition != null && definition.BuiltInParameter != BuiltInParameter.INVALID)
            ways.Add("'" + name + " {" + definition.BuiltInParameter + "}'");
        else if (one.IsShared)
            ways.Add("'" + name + " {" + one.GUID + "}'");
        else
            ways.Add("(a project parameter, which has no other name - rename it in Manage > Project Parameters)");
    }
    return ways.Count == 0 ? "'" + name + " {its GUID}'" : string.Join(" or ", ways.Distinct().ToArray());
};

Func<Element, string, Parameter> theOne = (element, parameterName) =>
{
    var found = parametersCalled(element, parameterName);
    if (found.Count == 1) return found[0];
    Parameter writable = null;
    foreach (var candidate in found)
    {
        if (candidate.IsReadOnly) continue;
        if (writable != null) return null;       // two could be written: refuse
        writable = candidate;
    }
    return writable;
};

// VERSION 12 (issue #2192): a refusal says what WOULD work, where a tool of
// Heron's does, told from the parameter and never from the word typed: a
// type's own name, which every type holds read-only and EDIT_TEXT_VALUES
// renames; and an element's workset, which SET_ELEMENT_WORKSET moves. Empty
// for anything else. A list value was the third until version 14 - see
// `listChoice` below, which sets it here or names the choices.
Func<Element, string, string> whatWorks = (element, name) =>
{
    var one = theOne(element, name) ?? parametersCalled(element, name).FirstOrDefault();
    if (one == null) return "";
    if (one.IsReadOnly)
    {
        var definition = one.Definition as InternalDefinition;
        return element is ElementType && definition != null
            && (definition.BuiltInParameter == BuiltInParameter.ALL_MODEL_TYPE_NAME
                || definition.BuiltInParameter == BuiltInParameter.SYMBOL_NAME_PARAM)
            ? " here - EDIT_TEXT_VALUES with field Name renames a type" : "";
    }
    var known = one.Definition as InternalDefinition;
    return known != null && known.BuiltInParameter == BuiltInParameter.ELEM_PARTITION_PARAM
        ? " - SET_ELEMENT_WORKSET moves an element to a workset by its name" : "";
};

// ===========================================================================
// A LIST VALUE BY THE WORD PROPERTIES SHOWS (version 14, issue #2192).
// ===========================================================================
//
// A wall type's Function, a wall's Structural Usage: Revit keeps each as a
// WHOLE NUMBER and shows a word for it, SetValueString takes neither, and
// Revit's API has no call that lists the choices. WRITE_ELEMENT_PARAMETERS reads
// them from the parameter itself and this is its way (version 8 there), with
// one difference: the reading happens in a sub-transaction of its own that is
// ROLLED BACK, so nothing is put back by hand. Each number from 0 to 63 is
// set, and kept as a choice only where Revit then holds it and shows a word.
// Read once for each kind of parameter and category.
//
// THE WORD MUST NAME ONE CHOICE: as it is spelt, ignoring case, then ignoring
// spaces and punctuation. A number is not taken for a choice (the owner's
// answer on issue #919). None or several - refused, with every choice named.
//
// Null when the parameter is no list - a plain whole number, a length, a
// workset - and then the caller's refusal is what it was. Where EVERY number
// shows a word (a line colour shows its RGB) there is no list to choose from
// either.
Func<Element, string, string, Tuple<int?, string>> listChoice = new[] { new Dictionary<string, List<Tuple<int, string>>>() }
    .Select(seen => (Func<Element, string, string, Tuple<int?, string>>)((element, name, asked) =>
{
    var p = theOne(element, name);
    if (p == null || p.StorageType != StorageType.Integer || isYesNo(p)) return null;
    var definition = p.Definition as InternalDefinition;
    var builtIn = definition == null ? BuiltInParameter.INVALID : definition.BuiltInParameter;
    if (builtIn == BuiltInParameter.ELEM_PARTITION_PARAM) return null;
    string shown = null;
    var heldNumber = 0;
    try { shown = p.AsValueString(); heldNumber = p.AsInteger(); } catch { shown = null; }
    int asNumber;
    if (string.IsNullOrEmpty(shown) || int.TryParse(shown.Trim(), out asNumber)) return null;

    var kind = (builtIn != BuiltInParameter.INVALID ? builtIn.ToString() : p.Definition == null ? name : p.Definition.Name)
        + "|" + (element.Category == null ? "" : element.Category.Id.ToString()) + "|" + (element is ElementType);
    List<Tuple<int, string>> choices;
    if (!seen.TryGetValue(kind, out choices))
    {
        choices = new List<Tuple<int, string>>();
        using (var reading = new SubTransaction(doc))
        {
            reading.Start();
            for (var n = 0; n <= 63; n++)
            {
                string word = null;
                try { if (p.Set(n) && p.AsInteger() == n) word = p.AsValueString(); }
                catch (Exception) { word = null; }
                if (!string.IsNullOrEmpty(word)
                    && word.Trim() != n.ToString(System.Globalization.CultureInfo.InvariantCulture))
                    choices.Add(Tuple.Create(n, word.Trim()));
            }
            reading.RollBack();
        }
        seen[kind] = choices;
        var after = theOne(element, name);
        if (after == null || after.AsInteger() != heldNumber)
            throw new InvalidOperationException(name + " of " + element.Id + " did not go back to '"
                + shown + "' after its choices were read.");
    }
    if (choices.Count == 0 || choices.Count == 64) return null;

    Func<string, string> plain = text => new string((text ?? "").Where(char.IsLetterOrDigit)
        .Select(char.ToLowerInvariant).ToArray());
    var hits = choices.Where(c => string.Equals(c.Item2, same(asked), StringComparison.OrdinalIgnoreCase)).ToList();
    if (hits.Count == 0 && plain(asked).Length > 0) hits = choices.Where(c => plain(c.Item2) == plain(asked)).ToList();
    if (hits.Count == 1) return Tuple.Create((int?)hits[0].Item1, (string)null);
    return Tuple.Create((int?)null, "'" + asked + "' " + (hits.Count == 0 ? "is not one of" : "matches " + hits.Count + " of")
        + " the choices Revit shows for " + name + ": "
        + string.Join(", ", choices.Select(c => "'" + c.Item2 + "'").Distinct().ToArray()) + ". It holds '" + shown + "'");
})).First();


// THE STORED VALUE, beside the display text. A length shown as "1000 mm" can
// hold two different raw values that round to the same text, and comparing
// only the text would miss a change made in Revit between the two (Codex
// review of #362). Numbers are compared by what Revit stores.
Func<Parameter, string> storedValue = p =>
{
    try
    {
        if (p.StorageType == StorageType.Double)
            return p.AsDouble().ToString("R", System.Globalization.CultureInfo.InvariantCulture);
        if (p.StorageType == StorageType.Integer)
            return p.AsInteger().ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (p.StorageType == StorageType.String) return p.AsString() ?? "";
        // Version 4: the id it holds, as Revit prints it - never built back
        // into an id from the number.
        if (p.StorageType == StorageType.ElementId) return p.AsElementId().ToString();
    }
    catch { }
    return null;
};

// A MEMBER OF A MODEL GROUP whose parameter does not vary across groups: a
// change to it is copied into the same element in every placement of the
// group, so one row would silently edit elements the table never showed
// (Codex review of #362). Such a cell is not editable.
Func<Element, Parameter, bool> groupLocked = (element, p) =>
{
    if (element.GroupId == null || element.GroupId == ElementId.InvalidElementId) return false;
    try
    {
        var definition = p.Definition as InternalDefinition;
        return definition == null || !definition.VariesAcrossGroups;
    }
    catch { return true; }
};

// ------------------------------------------------------------ a level's name
// VERSION 5 (FRAGMENT-ISSUES 5b-1221, D-145). Writing a LEVEL's name makes
// Revit ask "Would you like to rename corresponding views?" - dialog id
// TaskDialog_Confirm_Level_Rename, measured 2026-10-19 on Revit 2020, model
// 'Kerala house design'. Heron declines every dialog in a job, so the whole
// run was rolled back. The question is the caller's to answer: renameViews
// yes renames the plan and ceiling views that carry the level's name, no
// renames the level alone. The add-in gives Revit that answer - the card's
// `dialog:` line on the need - and nothing here touches the dialog.
//
// LEFT OUT ("none"), a level's name is REFUSED HERE, before anything is
// written, saying what to send - rather than written, met by the dialog, and
// rolled back with Revit's question as the only explanation. By id that is a
// stale row and nothing is written; by key that row alone. Any other
// parameter, and any element that is not a level, is version 4's run.
//
// THE NAME IS FOUND BY WHAT IT IS, not by the word "Name", which a Revit in
// another language does not show: the level's built-in name parameter, or the
// text parameter holding exactly the level's own name.
Func<Element, Parameter, string> levelAsks = (element, p) =>
{
    if (!(element is Level) || p == null) return null;
    var word = (renameViews ?? "none").Trim().ToLowerInvariant();
    if (word == "yes" || word == "no") return null;
    var isName = false;
    try
    {
        var definition = p.Definition as InternalDefinition;
        isName = definition != null && definition.BuiltInParameter == BuiltInParameter.DATUM_TEXT;
        if (!isName && p.StorageType == StorageType.String)
            isName = (p.AsString() ?? "") == (element.Name ?? "");
    }
    catch { }
    if (!isName) return null;
    return "renaming a level makes Revit ask whether to rename its views too - send renameViews=yes "
         + "to rename the plan and ceiling views that carry the level's name as well, or renameViews=no "
         + "to rename the level alone";
};

// ------------------------------------------------------------ keep a face
// VERSION 3 (FRAGMENT-ISSUES 5b-610). `keepFace` names ONE face of every
// element written that must stay where it is while the values change: left,
// right, top, bottom, near or far of a named view ("left of Section 3"), or
// "outside", the face looking out of the building. Left out it reads "none"
// (the card's `absent:`), faceKeeper is null, and every line below that asks
// it steps aside: the run is version 2's, statement for statement.
//
// MEASURED, NEVER WORKED OUT FROM A VALUE. Before anything is written the
// face is measured off the element's geometry - its outermost point in that
// direction. After the write and one regeneration it is measured again, the
// element is moved back by exactly the difference, and after a second
// regeneration it is measured a third time. On the first job 13 of 18
// openings held a Wall Width of 255.5 while Revit SHOWED 260 - the project
// rounds to 10 mm - so a move worked out from the shown value was 2.25 mm
// out. Nothing here reads the value to decide a move.
//
// THE SAME TRANSACTION as the write, so Ctrl+Z takes back both at once. A
// face that is not back within 0.1 mm throws, and the operation's
// TransactionGroup takes back every row - all or nothing, as for a value
// Revit turns down after the check.
//
// ONE TOP-LEVEL NAME, as `keyed` was for version 2: every top-level variable
// is printed in the reply, so the whole mode lives inside one object.
var faceKeeper = new[] { keepFace }.Select(asked =>
{
    var said = (asked ?? "").Trim();
    if (said.Length == 0 || said.Equals("none", StringComparison.OrdinalIgnoreCase)) return null;

    var invariant = System.Globalization.CultureInfo.InvariantCulture;
    var metre = 1.0 / 0.3048;
    var tolerance = 0.1 / 304.8;
    Func<double, int, string> plain = (value, places) =>
    {
        var rounded = Math.Round(value, places);
        if (rounded == 0) rounded = 0;   // never "-0"
        return rounded.ToString("0.####", invariant);
    };
    Func<double, string> mmNumber = feet => double.IsNaN(feet) ? "null" : plain(feet * 304.8, 3);
    Func<XYZ, string> facing = d => "x " + plain(d.X, 2) + ", y " + plain(d.Y, 2);

    // ------------------------------------------------- what was asked
    // "<side> of <view>", "<side>: <view>" or "<side> face of <view>".
    var cut = said.IndexOfAny(new[] { ' ', ':', '|' });
    var side = (cut < 0 ? said : said.Substring(0, cut)).Trim().ToLowerInvariant();
    var viewName = cut < 0 ? "" : said.Substring(cut + 1).Trim().TrimStart(':', '|').Trim();
    if (viewName.Equals("face", StringComparison.OrdinalIgnoreCase)) viewName = "";
    if (viewName.StartsWith("face ", StringComparison.OrdinalIgnoreCase)) viewName = viewName.Substring(5).Trim();
    if (viewName.Equals("of", StringComparison.OrdinalIgnoreCase)) viewName = "";
    if (viewName.StartsWith("of ", StringComparison.OrdinalIgnoreCase)) viewName = viewName.Substring(3).Trim();

    string ruleProblem = null;
    XYZ viewToward = null;
    var sides = new[] { "left", "right", "top", "bottom", "near", "far", "outside" };
    if (Array.IndexOf(sides, side) < 0)
    {
        ruleProblem = "keepFace '" + said + "' names no face Heron knows. Say outside, or left, right, top, " +
                      "bottom, near or far of a named view - left of Section 3 - or none.";
    }
    else if (side == "outside" && viewName.Length > 0)
    {
        ruleProblem = "keepFace outside needs no view - the outside is found from the building, not from a view. " +
                      "Say outside on its own, or a side of a view (left of " + viewName + ").";
    }
    else if (side != "outside" && viewName.Length == 0)
    {
        ruleProblem = "keepFace " + side + " needs a view - which face is " + side + " depends on how the model " +
                      "is looked at. Say '" + side + " of <view name>'.";
    }
    else if (side != "outside")
    {
        // A VIEW IS FOUND BY ITS NAME, NEVER A TEMPLATE. A floor plan and a
        // ceiling plan may share a name; that is no guess when both make
        // the asked side point the same way, and refused when they do not.
        Func<View, XYZ> sideOf = v =>
            side == "left" ? v.RightDirection.Negate()
            : side == "right" ? v.RightDirection
            : side == "top" ? v.UpDirection
            : side == "bottom" ? v.UpDirection.Negate()
            : side == "near" ? v.ViewDirection
            : v.ViewDirection.Negate();
        // A view's Name THROWS on a handful of view kinds rather than reading
        // empty (the add-in's own ViewsNamed guards it the same way), and one
        // such view must not stop the run.
        Func<View, string> nameOf = v =>
        {
            try { return v.Name; } catch (Exception) { return null; }
        };
        var named = new FilteredElementCollector(doc).OfClass(typeof(View)).Cast<View>()
            .Where(v => !v.IsTemplate && string.Equals(nameOf(v), viewName, StringComparison.OrdinalIgnoreCase))
            .ToList();
        var inModel = named.Where(v => v.ViewType == ViewType.FloorPlan || v.ViewType == ViewType.CeilingPlan
                                       || v.ViewType == ViewType.EngineeringPlan || v.ViewType == ViewType.AreaPlan
                                       || v.ViewType == ViewType.Elevation || v.ViewType == ViewType.Section
                                       || v.ViewType == ViewType.Detail || v.ViewType == ViewType.ThreeD)
                           .ToList();
        if (named.Count == 0)
            ruleProblem = "No view in this model is called '" + viewName + "', so its " + side + " is not known.";
        else if (inModel.Count == 0)
            ruleProblem = "'" + viewName + "' is a " + named[0].ViewType + " view - only a plan, section, " +
                          "elevation, detail or 3D view has a " + side + " in the model.";
        else
        {
            viewToward = sideOf(inModel[0]).Normalize();
            if (inModel.Skip(1).Any(v => !sideOf(v).Normalize().IsAlmostEqualTo(viewToward)))
            {
                ruleProblem = inModel.Count + " views are called '" + viewName + "' and their " + side +
                              " faces point different ways, so which is meant would be a guess.";
                viewToward = null;
            }
        }
    }

    // ------------------------------------------------- measuring a face
    // Every point of an element's geometry, in this model's coordinates: the
    // ends of every edge of every solid, every curve and mesh. Visible
    // geometry first; an element with none (a void-only cut-out) is measured
    // with its hidden geometry, and every later measure of it the same way.
    Func<Element, bool, List<XYZ>> pointsOf = (element, hidden) =>
    {
        var points = new List<XYZ>();
        Action<GeometryElement, Transform> walk = null;
        walk = (geometry, place) =>
        {
            if (geometry == null) return;
            foreach (GeometryObject piece in geometry)
            {
                var instance = piece as GeometryInstance;
                if (instance != null)
                {
                    walk(instance.GetSymbolGeometry(), place.Multiply(instance.Transform));
                    continue;
                }
                var solid = piece as Solid;
                if (solid != null)
                {
                    if (solid.Faces.Size == 0) continue;
                    foreach (Edge edge in solid.Edges)
                        foreach (var p in edge.Tessellate()) points.Add(place.OfPoint(p));
                    continue;
                }
                var curve = piece as Curve;
                if (curve != null)
                {
                    foreach (var p in curve.Tessellate()) points.Add(place.OfPoint(p));
                    continue;
                }
                var mesh = piece as Mesh;
                if (mesh != null)
                {
                    foreach (var p in mesh.Vertices) points.Add(place.OfPoint(p));
                    continue;
                }
                var spot = piece as Point;
                if (spot != null) points.Add(place.OfPoint(spot.Coord));
            }
        };
        GeometryElement whole = null;
        try
        {
            whole = element.get_Geometry(new Options
            {
                DetailLevel = ViewDetailLevel.Fine,
                IncludeNonVisibleObjects = hidden
            });
        }
        catch (Exception) { }
        walk(whole, Transform.Identity);
        return points;
    };
    Func<List<XYZ>, XYZ, double> outermost = (points, toward) => points.Max(p => p.DotProduct(toward));

    // ------------------------------------------- the outside: three signs
    // THE MODEL AND ITS LOADED LINKS, each with the transform that takes its
    // coordinates into this model's. A link not loaded is counted and said.
    var models = new List<Tuple<Document, Transform, string>>();
    var linksNotLoaded = 0;
    if (side == "outside" && ruleProblem == null)
    {
        models.Add(Tuple.Create(doc, Transform.Identity, "this model"));
        foreach (RevitLinkInstance link in new FilteredElementCollector(doc).OfClass(typeof(RevitLinkInstance)))
        {
            Document linkDoc = null;
            try { linkDoc = link.GetLinkDocument(); } catch (Exception) { }
            if (linkDoc == null) { linksNotLoaded++; continue; }
            models.Add(Tuple.Create(linkDoc, link.GetTotalTransform(), link.Name));
        }
    }

    // Elements of one category whose box meets a box given in THIS model's
    // coordinates, looked for in the model or link's own.
    Func<Tuple<Document, Transform, string>, XYZ, XYZ, BuiltInCategory, List<Element>> nearBy =
        (model, low, high, category) =>
        {
            var back = model.Item2.Inverse;
            var corners = new List<XYZ>();
            foreach (var x in new[] { low.X, high.X })
                foreach (var y in new[] { low.Y, high.Y })
                    foreach (var z in new[] { low.Z, high.Z })
                        corners.Add(back.OfPoint(new XYZ(x, y, z)));
            var box = new Outline(new XYZ(corners.Min(p => p.X), corners.Min(p => p.Y), corners.Min(p => p.Z)),
                                  new XYZ(corners.Max(p => p.X), corners.Max(p => p.Y), corners.Max(p => p.Z)));
            return new FilteredElementCollector(model.Item1).OfCategory(category).WhereElementIsNotElementType()
                .WherePasses(new BoundingBoxIntersectsFilter(box)).ToList();
        };

    // A wall's middle line where it passes nearest a point given in this
    // model's coordinates: the foot of the line, its horizontal normal and
    // its along direction - all in this model's coordinates - or null.
    Func<Tuple<Document, Transform, string>, Wall, XYZ, Tuple<XYZ, XYZ, XYZ>> wallLineNear = (model, wall, at) =>
    {
        var located = wall.Location as LocationCurve;
        if (located == null || located.Curve == null) return null;
        var curve = located.Curve;
        var mine = model.Item2.Inverse.OfPoint(at);
        IntersectionResult hit = null;
        try { hit = curve.Project(new XYZ(mine.X, mine.Y, curve.GetEndPoint(0).Z)); } catch (Exception) { }
        if (hit == null) return null;
        XYZ along;
        try { along = curve.ComputeDerivatives(hit.Parameter, false).BasisX; } catch (Exception) { return null; }
        along = new XYZ(along.X, along.Y, 0);
        if (along.GetLength() < 1e-9) return null;
        along = along.Normalize();
        var foot = model.Item2.OfPoint(new XYZ(hit.XYZPoint.X, hit.XYZPoint.Y, mine.Z));
        var alongHere = model.Item2.OfVector(along).Normalize();
        return Tuple.Create(foot, alongHere.CrossProduct(XYZ.BasisZ).Normalize(), alongHere);
    };

    Func<Element, double?> levelHeight = element =>
    {
        var ids = new List<ElementId> { element.LevelId };
        foreach (var which in new[] { BuiltInParameter.INSTANCE_REFERENCE_LEVEL_PARAM,
                                      BuiltInParameter.INSTANCE_SCHEDULE_ONLY_LEVEL_PARAM,
                                      BuiltInParameter.FAMILY_LEVEL_PARAM })
        {
            try
            {
                var p = element.get_Parameter(which);
                if (p != null && p.StorageType == StorageType.ElementId) ids.Add(p.AsElementId());
            }
            catch (Exception) { }
        }
        var placed = element as FamilyInstance;
        if (placed != null && placed.Host is Level) ids.Add(placed.Host.Id);
        foreach (var id in ids)
        {
            var level = id == null ? null : doc.GetElement(id) as Level;
            if (level != null) return level.ProjectElevation;
        }
        return null;
    };

    // A STRUCTURAL floor at a spot, in a band from 1 m below the element's
    // level to 0.5 m above it - in this model or any loaded link. Answers
    // where it found one, or null.
    Func<XYZ, double, string> slabAt = (spot, levelZ) =>
    {
        var top = new XYZ(spot.X, spot.Y, levelZ + 0.5 * metre);
        var bottom = new XYZ(spot.X, spot.Y, levelZ - 1.0 * metre);
        var reach = new XYZ(0.01, 0.01, 0);
        foreach (var model in models)
        {
            var back = model.Item2.Inverse;
            Line probe;
            try { probe = Line.CreateBound(back.OfPoint(top), back.OfPoint(bottom)); }
            catch (Exception) { continue; }
            foreach (var candidate in nearBy(model, bottom - reach, top + reach, BuiltInCategory.OST_Floors))
            {
                if (!(candidate is Floor)) continue;
                var structural = candidate.get_Parameter(BuiltInParameter.FLOOR_PARAM_IS_STRUCTURAL);
                if (structural == null || structural.AsInteger() != 1) continue;
                GeometryElement shape = null;
                try { shape = candidate.get_Geometry(new Options()); } catch (Exception) { }
                if (shape == null) continue;
                foreach (GeometryObject piece in shape)
                {
                    var solid = piece as Solid;
                    if (solid == null || solid.Faces.Size == 0) continue;
                    try
                    {
                        if (solid.IntersectWithCurve(probe, new SolidCurveIntersectionOptions()).SegmentCount > 0)
                            return "floor " + candidate.Id + " in " + model.Item3;
                    }
                    catch (Exception) { }
                }
            }
        }
        return null;
    };

    // OUTSIDE. Measured on 18 openings in a real project, three signs agreed
    // every time, and each is asked here on its own:
    //   slab  - no structural floor 1 m and 3 m out on that side, at the
    //           element's level, in this model or a loaded link, and one on
    //           the other side;
    //   skin  - a thin linked wall (at most half as thick as the wall the
    //           element sits in) runs beside it on that side only;
    //   ducts - this model's ducts and duct accessories nearby sit on the
    //           OTHER side, the inside.
    // A sign that finds nothing to go on says so and does not vote. None
    // voting, or two voting different ways, refuses the element and names
    // what each sign found - never a guess.
    // Answers the direction, or null with why, and the signs as JSON.
    Func<Element, List<XYZ>, Tuple<XYZ, string, string>> outsideOf = (element, points) =>
    {
        var low = new XYZ(points.Min(p => p.X), points.Min(p => p.Y), points.Min(p => p.Z));
        var high = new XYZ(points.Max(p => p.X), points.Max(p => p.Y), points.Max(p => p.Z));
        var middle = (low + high) * 0.5;

        // THE WALL IT SITS IN: one whose middle line passes within half its
        // thickness of the element's middle, in this model or a loaded link.
        var pad = new XYZ(0.5 * metre, 0.5 * metre, 0);
        var holders = new List<Tuple<XYZ, XYZ, double, string>>();   // foot, normal, width, which
        foreach (var model in models)
        {
            foreach (var candidate in nearBy(model, low - pad, high + pad, BuiltInCategory.OST_Walls))
            {
                var wall = candidate as Wall;
                // A WALL WRITTEN ITSELF is the wall it sits in: its own middle
                // line passes through its own middle, so it is not skipped.
                if (wall == null) continue;
                double width;
                try { width = wall.Width; } catch (Exception) { continue; }
                var line = wallLineNear(model, wall, middle);
                if (line == null) continue;
                var apart = middle - line.Item1;
                if (Math.Abs(apart.DotProduct(line.Item2)) > width / 2 + 0.001 * metre) continue;
                if (Math.Abs(apart.DotProduct(line.Item3)) > 0.001 * metre) continue;   // past the wall's end
                var box = candidate.get_BoundingBox(null);
                if (box != null)
                {
                    var zs = new[] { model.Item2.OfPoint(box.Min).Z, model.Item2.OfPoint(box.Max).Z };
                    if (middle.Z < zs.Min() - 0.001 * metre || middle.Z > zs.Max() + 0.001 * metre) continue;
                }
                holders.Add(Tuple.Create(line.Item1, line.Item2, width, "wall " + wall.Id + " in " + model.Item3));
            }
        }
        var unloaded = linksNotLoaded > 0 ? " (" + linksNotLoaded + " link(s) not loaded were not looked in)" : "";
        if (holders.Count == 0)
            return Tuple.Create((XYZ)null, "it sits in no wall of this model or its loaded links" + unloaded +
                                           ", so which side is outside cannot be told", (string)null);
        var normal = holders[0].Item2;
        var across = holders.FirstOrDefault(h => Math.Abs(h.Item2.DotProduct(normal)) < 0.9998);
        if (across != null)
            return Tuple.Create((XYZ)null, "it sits where two walls meet (" + holders[0].Item4 + " and " +
                                           across.Item4 + "), so which face is outside would be a guess", (string)null);
        var foot0 = holders[0].Item1;
        var halfWall = holders.Max(h => h.Item3) / 2;

        // Each sign answers +1 (outside faces `normal`), -1 (outside faces
        // away from it) or 0 (nothing to go on), and what it found, in words.
        var sideA = "the side facing " + facing(normal);
        var sideB = "the side facing " + facing(normal.Negate());
        Func<int, string> named = vote => vote > 0 ? sideA : sideB;

        // slab
        int slabVote = 0;
        string slabSaid;
        var levelZ = levelHeight(element);
        if (levelZ == null)
        {
            slabSaid = "not used - the element has no level, so no slab at its level can be looked for";
        }
        else
        {
            var found = new Dictionary<int, List<string>>();
            foreach (var way in new[] { 1, -1 })
            {
                var toward = normal.Multiply(way);
                // OUT FROM THE WALL'S FACE, or the element's where it stands
                // proud of it: an element thinner than its wall would otherwise
                // probe 1 m out from a point inside the wall.
                var wallFace = foot0.DotProduct(toward) + halfWall;
                var reachOut = Math.Max(outermost(points, toward), wallFace) - middle.DotProduct(toward);
                found[way] = new List<string>();
                foreach (var metres in new[] { 1.0, 3.0 })
                {
                    var where = slabAt(middle + toward.Multiply(reachOut + metres * metre), levelZ.Value);
                    if (where != null) found[way].Add(metres + " m out: " + where);
                }
            }
            if (found[1].Count == 0 && found[-1].Count > 0) slabVote = 1;
            else if (found[-1].Count == 0 && found[1].Count > 0) slabVote = -1;
            slabSaid = slabVote != 0
                ? "outside is " + named(slabVote) + " - no structural floor 1 m or 3 m out there, and "
                  + string.Join("; ", found[-slabVote].ToArray()) + " on the other side"
                : found[1].Count > 0
                    ? "not used - a structural floor on both sides (" + found[1][0] + "; " + found[-1][0] + ")"
                    : "not used - no structural floor 1 m or 3 m out on either side at its level" + unloaded;
        }

        // skin
        var skins = new Dictionary<int, List<string>> { { 1, new List<string>() }, { -1, new List<string>() } };
        var skinPad = new XYZ(1.5 * metre, 1.5 * metre, 0);
        foreach (var model in models.Skip(1))
        {
            foreach (var candidate in nearBy(model, low - skinPad, high + skinPad, BuiltInCategory.OST_Walls))
            {
                var wall = candidate as Wall;
                if (wall == null) continue;
                double width;
                try { width = wall.Width; } catch (Exception) { continue; }
                if (width <= 0 || width > halfWall) continue;
                var line = wallLineNear(model, wall, middle);
                if (line == null || Math.Abs(line.Item2.DotProduct(normal)) < 0.9998) continue;
                if (Math.Abs((middle - line.Item1).DotProduct(line.Item3)) > 0.001 * metre) continue;
                var offset = (line.Item1 - foot0).DotProduct(normal);
                if (Math.Abs(offset) <= halfWall || Math.Abs(offset) > halfWall + 1.0 * metre) continue;
                skins[offset > 0 ? 1 : -1].Add("wall " + wall.Id + " (" + mmNumber(width) + " mm) in " + model.Item3);
            }
        }
        var skinVote = skins[1].Count > 0 && skins[-1].Count == 0 ? 1
                     : skins[-1].Count > 0 && skins[1].Count == 0 ? -1 : 0;
        var skinSaid = skinVote != 0
            ? "outside is " + named(skinVote) + " - thin linked wall " + string.Join(", ", skins[skinVote].Take(3).ToArray())
            : skins[1].Count > 0
                ? "not used - thin linked walls on both sides (" + skins[1][0] + "; " + skins[-1][0] + ")"
                : "not used - no thin linked wall within 1 m of either face" + unloaded;

        // ducts
        var ductPad = new XYZ(3.0 * metre, 3.0 * metre, 1.0 * metre);
        var count = new Dictionary<int, int> { { 1, 0 }, { -1, 0 } };
        foreach (var category in new[] { BuiltInCategory.OST_DuctCurves, BuiltInCategory.OST_DuctAccessory })
        {
            foreach (var near in nearBy(models[0], low - ductPad, high + ductPad, category))
            {
                // A DUCT BY ITS POINT NEAREST THE ELEMENT, never its ends: a long
                // duct passing outside the wall has both ends far away, and one
                // through the opening has its nearest point in the wall itself.
                var spots = new List<XYZ>();
                var onCurve = near.Location as LocationCurve;
                var onPoint = near.Location as LocationPoint;
                if (onCurve != null && onCurve.Curve != null)
                {
                    IntersectionResult closest = null;
                    try { closest = onCurve.Curve.Project(middle); } catch (Exception) { }
                    if (closest != null && closest.XYZPoint.DistanceTo(middle) <= 3.0 * metre)
                        spots.Add(closest.XYZPoint);
                }
                else if (onPoint != null && onPoint.Point.DistanceTo(middle) <= 3.0 * metre) spots.Add(onPoint.Point);
                foreach (var spot in spots)
                {
                    var offset = (spot - foot0).DotProduct(normal);
                    if (Math.Abs(offset) <= halfWall) continue;   // in the wall itself
                    count[offset > 0 ? 1 : -1]++;
                }
            }
        }
        var ductVote = count[1] > count[-1] ? -1 : count[-1] > count[1] ? 1 : 0;
        var ductSaid = ductVote != 0
            ? "outside is " + named(ductVote) + " - " + count[-ductVote] + " duct(s) or duct accessories "
              + "within 3 m on the other side, the inside, and " + count[ductVote] + " on this one"
            : count[1] > 0
                ? "not used - as many ducts or duct accessories on each side (" + count[1] + ")"
                : "not used - no duct or duct accessory of this model within 3 m";

        var signsJson = "{" + esc("slab") + ": " + esc(slabSaid) + ", " + esc("skin") + ": " + esc(skinSaid)
                      + ", " + esc("ducts") + ": " + esc(ductSaid) + "}";
        var votes = new[] { slabVote, skinVote, ductVote };
        var all = "slab: " + slabSaid + "; skin: " + skinSaid + "; ducts: " + ductSaid;
        if (votes.All(v => v == 0))
            return Tuple.Create((XYZ)null, "none of the three signs of the outside applies here - " + all, signsJson);
        if (votes.Contains(1) && votes.Contains(-1))
            return Tuple.Create((XYZ)null, "the signs of the outside disagree - " + all, signsJson);
        return Tuple.Create(normal.Multiply(votes.Contains(1) ? 1 : -1), (string)null, signsJson);
    };

    // ------------------------------------------- each element, three times
    var faceToward = new Dictionary<string, XYZ>();
    var hiddenToo = new Dictionary<string, bool>();
    var before = new Dictionary<string, double>();
    var afterWrite = new Dictionary<string, double>();
    var settled = new Dictionary<string, double>();
    var signs = new Dictionary<string, string>();
    var turnedDown = new List<string>();
    var refusedWhy = new Dictionary<string, string>();
    var refusedRows = 0;
    var keptCount = 0;

    // BEFORE ANYTHING IS WRITTEN: the face can be found and the element can
    // be moved. Measures the face and keeps it. Null when it can be kept.
    Func<Element, string> checkFace = element =>
    {
        if (ruleProblem != null) return null;   // said once, for the whole run
        var key = element.UniqueId;
        if (faceToward.ContainsKey(key)) return null;   // another row on the same element
        if (refusedWhy.ContainsKey(key))
        {
            refusedRows++;
            return refusedWhy[key];
        }
        string why = null;
        if (element.Pinned)
            why = "it is pinned, and keeping its " + side + " face means moving it - unpin it, or leave keepFace out";
        else if (element.GroupId != null && element.GroupId != ElementId.InvalidElementId)
            why = "it is in a model group, which cannot move one member at a time";
        else
        {
            var hidden = false;
            var points = pointsOf(element, false);
            if (points.Count == 0)
            {
                hidden = true;
                points = pointsOf(element, true);
            }
            if (points.Count == 0) why = "it has no geometry to measure a face on";
            else
            {
                var found = side == "outside"
                    ? outsideOf(element, points)
                    : Tuple.Create(viewToward, (string)null, (string)null);
                if (found.Item3 != null) signs[key] = found.Item3;
                if (found.Item1 == null) why = found.Item2;
                else
                {
                    faceToward[key] = found.Item1;
                    hiddenToo[key] = hidden;
                    before[key] = outermost(points, found.Item1);
                }
            }
        }
        if (why == null) return null;
        turnedDown.Add(element.Id.ToString());
        refusedRows++;
        refusedWhy[key] = "its " + side + " face cannot be kept - " + why;
        return refusedWhy[key];
    };

    // AFTER THE WRITE AND ONE REGENERATION: where each face went, the move
    // that puts it back, a second regeneration and a third measure. Null when
    // every face is back within 0.1 mm; otherwise why, and the caller throws.
    Func<IEnumerable<Element>, string> keepFaces = elements =>
    {
        var moving = new List<Element>();
        var once = new HashSet<string>(StringComparer.Ordinal);
        foreach (var element in elements)
        {
            if (faceToward.ContainsKey(element.UniqueId) && once.Add(element.UniqueId))
                moving.Add(element);
        }
        foreach (var element in moving)
        {
            var key = element.UniqueId;
            var points = pointsOf(element, hiddenToo[key]);
            if (points.Count == 0)
                return element.Id + " has no geometry after the write, so its " + side + " face cannot be put back.";
            afterWrite[key] = outermost(points, faceToward[key]);
        }
        foreach (var element in moving)
        {
            var key = element.UniqueId;
            var back = before[key] - afterWrite[key];
            if (Math.Abs(back) < 1e-9) continue;
            try { ElementTransformUtils.MoveElement(doc, element.Id, faceToward[key].Multiply(back)); }
            catch (Exception failure)
            {
                return failure.Message + " (Revit, moving " + element.Id + " back by " + mmNumber(back) + " mm).";
            }
        }
        doc.Regenerate();
        var off = new List<string>();
        foreach (var element in moving)
        {
            var key = element.UniqueId;
            var points = pointsOf(element, hiddenToo[key]);
            settled[key] = points.Count == 0 ? double.NaN : outermost(points, faceToward[key]);
            if (double.IsNaN(settled[key]) || Math.Abs(settled[key] - before[key]) > tolerance)
                off.Add(element.Id + " (" + mmNumber(settled[key] - before[key]) + " mm from where it was)");
        }
        if (off.Count > 0)
        {
            return "The " + side + " face of " + off.Count + " element(s) did not go back to where it was after the " +
                   "move - " + string.Join(", ", off.Take(5).ToArray()) + (off.Count > 5 ? " and more" : "") +
                   ". Revit may hold them to a host or a constraint.";
        }
        keptCount = moving.Count;
        return null;
    };

    // What one element's face did, for its readBack entry; empty for an
    // element whose face was not kept.
    Func<Element, string> faceJson = element =>
    {
        var key = element.UniqueId;
        if (!faceToward.ContainsKey(key) || !settled.ContainsKey(key)) return "";
        var d = faceToward[key];
        return ", " + esc("face") + ": {" + esc("side") + ": " + esc(side) + ", "
             + esc("toward") + ": [" + plain(d.X, 4) + ", " + plain(d.Y, 4) + ", " + plain(d.Z, 4) + "], "
             + esc("measured") + ": " + esc(hiddenToo[key] ? "hidden geometry" : "geometry") + ", "
             + esc("beforeMm") + ": " + mmNumber(before[key]) + ", "
             + esc("writeMovedItMm") + ": " + mmNumber(afterWrite[key] - before[key]) + ", "
             + esc("movedBackMm") + ": " + mmNumber(before[key] - afterWrite[key]) + ", "
             + esc("nowMm") + ": " + mmNumber(settled[key]) + ", "
             + esc("offByMm") + ": " + mmNumber(settled[key] - before[key])
             + (signs.ContainsKey(key) ? ", " + esc("signs") + ": " + signs[key] : "") + "}";
    };

    Func<string> summaryJson = () =>
        "{" + esc("asked") + ": " + esc(said) + ", " + esc("side") + ": " + esc(side) + ", "
        + esc("view") + ": " + esc(viewName.Length > 0 ? viewName : null) + ", "
        + esc("problem") + ": " + esc(ruleProblem) + ", "
        + esc("kept") + ": " + keptCount + ", "
        + esc("turnedDown") + ": " + turnedDown.Count + ", "
        + esc("toleranceMm") + ": 0.1}";

    Func<string> keptSentence = () =>
    {
        var moved = afterWrite.Keys.Where(k => settled.ContainsKey(k))
                              .Select(k => Math.Abs(afterWrite[k] - before[k])).ToList();
        return "The " + side + " face of " + keptCount + " element(s) was kept where it was: the write moved it "
             + mmNumber(moved.Min()) + (moved.Max() - moved.Min() > tolerance ? " to " + mmNumber(moved.Max()) : "")
             + " mm and each element was moved back by exactly what was measured, in the same undo entry.";
    };

    // When the face stopped the run: the rule itself, or some elements. Said
    // beside version 2's sentence for the rows that changed in Revit, never
    // instead of it - the two have different fixes.
    Func<string> stoppedSentence = () => ruleProblem != null
        ? "Nothing was written: " + ruleProblem
        : "Nothing was written: the " + side + " face of " + turnedDown.Count + " element(s) cannot be kept - "
          + "stale says why, row by row.";

    return new
    {
        Problem = ruleProblem,
        Check = checkFace,
        Keep = keepFaces,
        Json = faceJson,
        Summary = summaryJson,
        Kept = (Func<int>)(() => keptCount),
        Said = keptSentence,
        Stopped = stoppedSentence,
        // The id rows the face turned down - the rule's own stale row counts one.
        Rows = (Func<int>)(() => (ruleProblem != null ? 1 : 0) + refusedRows)
    };
}).First();

// ------------------------------------------------------------- a CSV file
// VERSION 7 (2026-11-01) - IMPORT_PARAMETER_VALUES MERGED IN. `csvPath` names
// a CSV whose FIRST column is the element's id - as Revit prints it, the way
// EXPORT_PARAMETERS_TO_CSV writes its ElementId column - and whose other
// columns are parameter names, one value per cell. Each cell becomes an id row
// of its own, `id|uniqueId|parameter|was|new`, with `was` the value the model
// holds as the file is read - so every rule of the id rows holds for the file:
// all or nothing, each parameter found once and writable, a level's name
// refused unless renameViews says, read back after one regeneration.
//
// ROWS ARE MATCHED BY ID AS TEXT and no ElementId is ever built from a number
// - the cell is compared with element.Id.ToString(), IMPORT_PARAMETER_VALUES'
// rule. A column called UniqueId, where the file has one, must name the same
// element as the id, or that row stops the run: the check that catches a file
// from another model whose ids happen to be in use here.
//
// IT NEVER WIDENS PAST THE ROWS. IMPORT_PARAMETER_VALUES was scoped to the
// elements handed in, so a stale file could not write anywhere. This card
// takes NO elements and no selection at all - a selection made after the
// table was read would be written onto (the Companion's rule, held by
// tests/test_companion.py) - so the rows alone name the elements, nothing
// outside them is touched, and every id must name one element of this model
// or NOTHING is written, where the import skipped that row and wrote the
// rest. All or nothing is the safer of the two rules.
//
// A BLANK CELL IS ASKED, NEVER GUESSED: `blankCells` skip leaves it as it is
// and counts it in `blankCellsSkipped` - since VERSION 10 (row 5b-1526) before
// its parameter is looked for, so a column its element has not got, or has on
// its type, stops nothing for a blank; clear empties a TEXT parameter and
// counts it in `cellsCleared`, and a blank for a number, a tick box or a
// reference stops the run - WRITE_ELEMENT_PARAMETERS clear=true is Revit's own
// clear for those. Neither word, and a CSV is refused before anything is read.
//
// A PARAMETER ON THE TYPE, REACHED FROM AN INSTANCE'S ROW, IS REFUSED - the
// import's includeTypeParameters is not carried. A type is shared, so a row
// for one instance would change every other one; name the TYPE's id in the
// row to write the type, and every instance of it changes, said in the row.
var csvMode = !string.IsNullOrEmpty((csvPath ?? "").Trim())
    && !(csvPath ?? "").Trim().Equals("none", StringComparison.OrdinalIgnoreCase);
var rowsGiven = rows != null && rows.Trim().Length > 0
    && !rows.Trim().Equals("none", StringComparison.OrdinalIgnoreCase);
if (!rowsGiven) rows = "";
var rowsMatched = 0;
var rowsUnmatched = 0;
var blankCellsSkipped = 0;
var cellsCleared = 0;
var valuesRejected = 0;
var rowFindings = "";
var csvStale = new List<string>();

if (csvMode)
{
    var blankHow = (blankCells ?? "").Trim().ToLowerInvariant();
    string csvText = null;
    if (rowsGiven)
        csvStale.Add("csv: rows and csvPath were both given - one source of rows per run");
    else if (blankHow != "skip" && blankHow != "clear")
        csvStale.Add("csv: blankCells must be skip or clear - there is no default, because one of the two "
            + "deletes what somebody typed");
    else
    {
        try { csvText = System.IO.File.ReadAllText(csvPath.Trim()); }
        catch (Exception ex) { csvStale.Add("csv: '" + csvPath.Trim() + "' could not be read - " + ex.Message); }
    }

    // RFC 4180, the shape a spreadsheet saves: commas, quoted cells, a doubled
    // quote inside one. Built from character codes - no backslash in this file.
    var table = new List<List<string>>();
    if (csvText != null)
    {
        var quoteMark = (char)34;
        var lineFeed = (char)10;
        var carriage = (char)13;
        var cellsNow = new List<string>();
        var cellText = new System.Text.StringBuilder();
        var quoted = false;
        var body = csvText.TrimStart((char)0xFEFF);
        for (var at = 0; at < body.Length; at++)
        {
            var c = body[at];
            if (quoted)
            {
                if (c == quoteMark)
                {
                    if (at + 1 < body.Length && body[at + 1] == quoteMark) { cellText.Append(quoteMark); at++; }
                    else quoted = false;
                }
                else cellText.Append(c);
            }
            else if (c == quoteMark) quoted = true;
            else if (c == ',') { cellsNow.Add(cellText.ToString()); cellText.Length = 0; }
            else if (c == carriage) { }
            else if (c == lineFeed)
            {
                cellsNow.Add(cellText.ToString());
                cellText.Length = 0;
                if (cellsNow.Any(x => x.Trim().Length > 0)) table.Add(cellsNow);
                cellsNow = new List<string>();
            }
            else cellText.Append(c);
        }
        cellsNow.Add(cellText.ToString());
        if (cellsNow.Any(x => x.Trim().Length > 0)) table.Add(cellsNow);
        if (table.Count < 2 || table[0].Count < 2)
            csvStale.Add("csv: the file needs a header - the id column, then parameter names - and at least one row");
    }

    if (csvText != null && csvStale.Count == 0)
    {
        var heading = table[0].Select(h => h.Trim()).ToList();
        var uniqueColumn = heading.FindIndex(h => h.Equals("UniqueId", StringComparison.OrdinalIgnoreCase));
        var wantedIds = new HashSet<string>();
        for (var r = 1; r < table.Count; r++) wantedIds.Add(table[r][0].Trim());

        // The elements the ids name, in this model. Matched as text; nothing
        // is built from it.
        var byId = new Dictionary<string, Element>();
        Action<Element> consider = candidate =>
        {
            if (candidate == null) return;
            var text = candidate.Id.ToString();
            if (wantedIds.Contains(text) && !byId.ContainsKey(text)) byId[text] = candidate;
        };
        foreach (var candidate in new FilteredElementCollector(doc).WhereElementIsNotElementType()) consider(candidate);
        foreach (var candidate in new FilteredElementCollector(doc).WhereElementIsElementType()) consider(candidate);

        var built = new List<string>();
        var seenCells = new HashSet<string>();
        // Version 10: the columns whose parameter was looked for on at least
        // one element - a column every cell of which was blank and skipped is
        // said, never passed over in silence.
        var columnFound = new HashSet<string>();
        for (var r = 1; r < table.Count; r++)
        {
            var line = table[r];
            var rowId = line[0].Trim();
            Element target;
            if (!byId.TryGetValue(rowId, out target))
            {
                rowsUnmatched++;
                csvStale.Add(rowId + ": names no element in this model - the wrong model's file, most likely");
                continue;
            }
            if (uniqueColumn > 0 && uniqueColumn < line.Count && line[uniqueColumn].Trim().Length > 0
                && line[uniqueColumn].Trim() != target.UniqueId)
            {
                rowsUnmatched++;
                csvStale.Add(rowId + ": its UniqueId in the file is not this element's - a file from another model");
                continue;
            }
            rowsMatched++;
            for (var col = 1; col < heading.Count; col++)
            {
                if (col == uniqueColumn || heading[col].Length == 0) continue;
                var parameterName = heading[col];
                var cell = col < line.Count ? line[col] : "";
                if (!seenCells.Add(rowId + "|" + parameterName))
                {
                    csvStale.Add(rowId + ": " + parameterName + " is given twice in the file");
                    continue;
                }
                // VERSION 10 (row 5b-1526): under skip a blank cell is left
                // as it is BEFORE its parameter is looked for. A file mixing
                // kinds of element - ducts and air terminals - has columns
                // some of its elements have not got, or have on their type,
                // and the small file of the comparison step leaves blank
                // every cell its element did not change. Version 9 refused
                // the whole file for such a blank, a cell nobody asked it to
                // write. A cell with a value still needs its parameter, and
                // under clear so does a blank: there is something to empty.
                var blankCell = cell.Trim().Length == 0;
                if (blankCell)
                {
                    if (blankHow == "skip") { blankCellsSkipped++; continue; }
                }
                var matches = parametersCalled(target, parameterName);
                columnFound.Add(parameterName);
                if (matches.Count == 0)
                {
                    Element itsType = null;
                    try { itsType = doc.GetElement(target.GetTypeId()); } catch { itsType = null; }
                    csvStale.Add(rowId + ": " + (itsType != null && parametersCalled(itsType, parameterName).Count > 0
                        ? parameterName + " is on its TYPE (id " + itsType.Id + ") - a row for one instance would "
                          + "change every other one; name the type's id in the row to write the type"
                        : "has no parameter called " + parameterName));
                    continue;
                }
                var p = theOne(target, parameterName);
                if (blankCell)
                {
                    if (p != null && p.StorageType != StorageType.String)
                    {
                        csvStale.Add(rowId + ": a blank cannot clear " + parameterName + ", which is not text - "
                            + "WRITE_ELEMENT_PARAMETERS clear=true is Revit's own clear");
                        continue;
                    }
                    if (p == null || !string.IsNullOrEmpty(p.AsString())) cellsCleared++;
                    cell = "";
                }
                var was = p == null ? "" : (readValue(p) ?? "");
                var wasRaw = p == null ? "" : (storedValue(p) ?? "");
                built.Add(string.Join("|", new[] { rowId, target.UniqueId, parameterName, was, cell, wasRaw }
                    .Select(x => Uri.EscapeDataString(x ?? "")).ToArray()));
            }
        }
        var wholeBlank = new List<string>();
        for (var col = 1; col < heading.Count; col++)
            if (col != uniqueColumn && heading[col].Length > 0 && !columnFound.Contains(heading[col])
                && !wholeBlank.Contains(heading[col]))
                wholeBlank.Add(heading[col]);
        if (wholeBlank.Count > 0 && rowsMatched > 0 && csvStale.Count == 0)
            findings.Add("Every cell under " + string.Join(", ", wholeBlank.Select(h => "'" + h + "'").ToArray())
                + " was blank and skipped: no element was looked at for it, and nothing in it was written.");
        rows = string.Join(";", built.ToArray());
        if (built.Count == 0 && csvStale.Count == 0)
            findings.Add("The file named elements but no cell to write - every blank was skipped.");
    }
}

// ------------------------------------------------------------- which way
// BY KEY when the first row is key=... - an id row starts with an element id,
// so nothing a version 1 caller sends can land there by accident. One
// top-level name only: every top-level variable is printed in the reply.
var keyed = (rows ?? "").Split(';').Where(r => r.Trim().Length > 0).Take(1)
    .Any(r => r.IndexOf('=') > 0 && Uri.UnescapeDataString(r.Substring(0, r.IndexOf('=')))
                                        .Trim().Equals("key", StringComparison.OrdinalIgnoreCase));

// ------------------------------------------------------------------ parse
var plan = new List<Tuple<Element, string, string>>();   // element, parameter, new value
var staleJson = new List<string>();

// Version 7: what stopped a CSV before any row was built - each a stale row,
// so nothing is written, by the id rows' own rule.
foreach (var csvWhy in csvStale)
{
    stale.Add(csvWhy);
    staleJson.Add("{" + esc("id") + ": null, " + esc("name") + ": " + esc("csv")
                  + ", " + esc("why") + ": " + esc(csvWhy) + "}");
}
if (csvStale.Count > 0)
    findings.Add(string.Format("Nothing was written from '{0}': {1} row(s) or cell(s) of the file cannot be "
        + "used - stale says each and why. The file is all or nothing.", (csvPath ?? "").Trim(), csvStale.Count));

// A keepFace that cannot be used stops the run once, as its own stale row.
if (!keyed && faceKeeper != null && faceKeeper.Problem != null)
{
    stale.Add("keepFace: " + faceKeeper.Problem);
    staleJson.Add("{" + esc("id") + ": null, " + esc("name") + ": " + esc("keepFace")
                  + ", " + esc("why") + ": " + esc(faceKeeper.Problem) + "}");
}

// ------------------------------------------------------ an element id alone
// VERSION 13 (2026-12-27, row 5b-2247, issue #1995): A ROW OF THREE PARTS,
// `id|parameter|new`. The full row needs the UniqueId and the old value, so
// setting one value on one element took a table read first. Here the element
// is found by its id - as text, among the elements and the types of this
// model, never built from the number - and the old value is read from it.
//
// WHAT THE SHORT ROW GIVES UP, AND WHAT STANDS IN FOR IT. The UniqueId catches
// an id that now names another element, and the old value catches a change made
// since the table was read. Neither can be checked here, so the reply SAYS WHAT
// WAS WRITTEN ON: the category, the name and the value each held before, beside
// the value Revit holds now - in `rowFindings`, shown whole, and in readBack.
// Every other check of a full row holds, all or nothing with it, and three
// more: an id and parameter given twice, an element another user has borrowed,
// and a parameter that is on the TYPE.
//
// Null when no row has three parts, and then every line that asks it steps
// aside: a full row, a CSV and a key are version 12's run.
var idAlone = new[] { keyed ? "" : (rows ?? "") }.Select(given =>
{
    var wantedIds = new HashSet<string>(given.Split(';').Select(raw => raw.Split('|'))
        .Where(f => f.Length == 3).Select(f => Uri.UnescapeDataString(f[0]).Trim()));
    if (wantedIds.Count == 0) return null;

    var byId = new Dictionary<string, Element>();
    foreach (var candidate in new FilteredElementCollector(doc).WhereElementIsNotElementType()
        .Concat(new FilteredElementCollector(doc).WhereElementIsElementType()))
    {
        var text = candidate.Id.ToString();
        if (wantedIds.Contains(text) && !byId.ContainsKey(text)) byId[text] = candidate;
    }
    return new
    {
        Find = (Func<string, Element>)(text => { Element hit; return byId.TryGetValue(text, out hit) ? hit : null; }),
        // By place in the plan: category, name, the value before.
        Before = new Dictionary<int, Tuple<string, string, string>>(),
        // One line for each value read back.
        Said = new List<string>(),
        // Ids whose borrower could not be asked.
        OwnerNotRead = new HashSet<string>(),
        // Values whose percent codes were read: a short row is typed by hand,
        // so 25%25 turning into 25% is said, never done in silence.
        Decoded = new List<string>()
    };
}).First();

foreach (var raw in (keyed ? "" : (rows ?? "")).Split(';'))
{
    if (raw.Trim().Length == 0) continue;
    var f = raw.Split('|');
    if (f.Length != 5 && f.Length != 6 && f.Length != 3)
    {
        findings.Add("A row did not have its five parts - id, UniqueId, parameter, old value, " +
                     "new value, and optionally the stored old value - or its three - id, parameter, " +
                     "new value - so nothing was written.");
        stale.Add("(unreadable row)");
        continue;
    }
    var alone = f.Length == 3;
    var id = Uri.UnescapeDataString(f[0]);
    if (alone) id = id.Trim();
    var uniqueId = alone ? "" : Uri.UnescapeDataString(f[1]);
    var name = alone ? Uri.UnescapeDataString(f[1]).Trim() : Uri.UnescapeDataString(f[2]);
    var was = alone ? "" : Uri.UnescapeDataString(f[3]);
    var want = Uri.UnescapeDataString(f[alone ? 2 : 4]);
    if (alone && want != f[2]) idAlone.Decoded.Add(id + ", " + name + ": '" + f[2] + "' was read as '" + want + "'");
    var wasStored = f.Length == 6 ? Uri.UnescapeDataString(f[5]) : "";

    string why = null;
    string now = null;
    string nowStored = null;
    Element element = null;
    if (alone) element = idAlone.Find(id);
    else { try { element = doc.GetElement(uniqueId); } catch { } }

    if (element == null) why = alone ? "no element in this model has this id" : "it is no longer in the model";
    else if (element.Id.ToString() != id) why = "the id no longer names the same element";
    else
    {
        var matches = parametersCalled(element, name);
        var target = matches.Count > 0 ? theOne(element, name) : null;
        // Version 13: a value given twice, and an element somebody else holds.
        if (idAlone != null && plan.Any(step => step.Item1.Id == element.Id && step.Item2 == name))
            why = name + " is given twice for it, so which value is meant would be a guess";
        else if (alone)
        {
            try
            {
                string owner;
                if (WorksharingUtils.GetCheckoutStatus(doc, element.Id, out owner) == CheckoutStatus.OwnedByOtherUser)
                    why = "it is borrowed by " + (string.IsNullOrEmpty(owner) ? "another user" : owner)
                        + " - they relinquish it, then ask again";
            }
            // Not read is not free: said below, and Revit itself still refuses
            // an element another user holds.
            catch (Exception) { if (doc.IsWorkshared) idAlone.OwnerNotRead.Add(id); }
        }
        if (why != null) { }
        else if (alone && matches.Count == 0)
        {
            Element itsType = null;
            try { itsType = doc.GetElement(element.GetTypeId()); } catch { itsType = null; }
            why = itsType != null && parametersCalled(itsType, name).Count > 0
                ? name + " is on its TYPE '" + itsType.Name + "' (id " + itsType.Id + ") - give the type's id to change "
                  + "every element of that type"
                : "it has no parameter called " + name;
        }
        else if (matches.Count == 0) why = "it no longer has a parameter called " + name;
        else if (matches.All(m => m.IsReadOnly)) why = name + " is read-only" + whatWorks(element, name);
        else if (target == null)
            why = "two parameters on it are called " + name + " and more than one can be written"
                + " - name the one meant as " + namedAs(element, name);
        else if (target.StorageType == StorageType.None)
            why = name + " holds a reference to another element, which cannot be typed as text";
        else if (target.StorageType == StorageType.ElementId
                 && referenceByName(target, want).Item1 == null)
            why = name + ": " + referenceByName(target, want).Item2;
        else if (yesNoAsks(target, name, want) != null)
            why = yesNoAsks(target, name, want);
        else if (groupLocked(element, target))
            why = "it is in a model group, and " + name + " would change in every copy of the group";
        else if (levelAsks(element, target) != null)
            why = levelAsks(element, target);
        else if (alone)
        {
            // Nothing was shown to compare with. What it holds now is kept for
            // the reply; the place in the plan is the next one.
            var type = element as ElementType;
            idAlone.Before[plan.Count] = Tuple.Create(element.Category == null ? "element" : element.Category.Name,
                type != null && !string.IsNullOrEmpty(type.FamilyName) ? type.FamilyName + ": " + type.Name : element.Name,
                readValue(target) ?? storedValue(target) ?? "(could not be read)");
        }
        else if (!unchanged(target, was)
                 || (wasStored.Length > 0 && target.StorageType != StorageType.String
                     && storedValue(target) != wasStored))
        {
            now = readValue(target) ?? "";
            nowStored = storedValue(target);
            why = "it was changed in Revit since the table was read - it now reads '" + now + "'";
        }
    }

    // Version 3: the face to keep is found and measured now, before any row
    // is written - one that cannot be kept stops the run like a stale row.
    if (why == null && faceKeeper != null) why = faceKeeper.Check(element);

    if (why != null)
    {
        stale.Add(id + ": " + why);
        // WHAT REVIT HOLDS NOW, for a cell that was changed there: the table
        // takes it as its new "was", so the next Apply is checked against
        // the model as it is, not refused for ever (Codex review of #362).
        staleJson.Add("{" + esc("id") + ": " + esc(id) + ", " + esc("name") + ": " + esc(name)
                      + ", " + esc("why") + ": " + esc(why)
                      + (now == null ? "" : ", " + esc("now") + ": " + esc(now)
                         + ", " + esc("nowRaw") + ": " + esc(nowStored)) + "}");
        continue;
    }
    plan.Add(Tuple.Create(element, name, want));
}

// ------------------------------------------------------------------ write
var readBack = new List<string>();
var applied = stale.Count == 0 && plan.Count > 0;

if (stale.Count > 0)
{
    // Version 3: rows the face turned down are said apart from rows changed
    // in Revit. Left out, faceRows is 0 and this is version 2's sentence.
    var faceRows = faceKeeper == null ? 0 : faceKeeper.Rows();
    if (faceRows > 0) findings.Add(faceKeeper.Stopped());
    if (stale.Count > faceRows + csvStale.Count && idAlone != null)
        // Version 13: rows given by id alone never came from a table.
        findings.Add(string.Format("Nothing was written: {0} row(s) cannot be - stale says which and why. The rows "
            + "are all or nothing.", stale.Count - faceRows - csvStale.Count));
    else if (stale.Count > faceRows + csvStale.Count)
    findings.Add(string.Format(
        "Nothing was written: {0} row(s) no longer match what the table showed. " +
        "Refresh the table, look at them, and apply again.", stale.Count - faceRows - csvStale.Count));
}
else if (plan.Count == 0)
{
    if (!keyed) findings.Add("No rows were given, so nothing was written.");
}
else
{
    // Version 4: the id each element reference was set to, by plan row.
    var askedIds = new List<ElementId>();
    // Version 14: the number a list's word stands for, the same way.
    var askedNumbers = new List<int?>();
    // Version 15 (row 5b-2963): what each cell held, by plan row, so one that
    // held the value already is not counted as written.
    var heldBefore = plan.Select(step => storedValue(theOne(step.Item1, step.Item2)) ?? "").ToList();
    // VERSION 11 (row 5b-2017): A VALUE REVIT TURNS DOWN AFTER THE CHECK PASSED
    // IS A STALE ROW, NOT AN EXCEPTION. Every row is written in ONE
    // sub-transaction; one turned down - or one Revit throws on - rolls that
    // sub-transaction back, so NOTHING is kept, and each is said in `stale`
    // and `resultJson` the way a row that failed the check is. All or nothing
    // holds as before; only the shape of the answer moved. Until version 11
    // this threw, and the reply read `fragment_threw`.
    var turnedDown = new List<Tuple<Element, string, string>>();
    using (var attempt = new SubTransaction(doc))
    {
        attempt.Start();
        foreach (var step in plan)
        {
            var want = step.Item3;
            var ok = false;
            ElementId askedId = null;
            string revitSaid = null;
            try
            {
                var p = theOne(step.Item1, step.Item2);
                if (isYesNo(p))
                {
                    var said = same(want).ToLowerInvariant();
                    if (Array.IndexOf(ticked, said) >= 0) ok = p.Set(1);
                    else if (Array.IndexOf(unticked, said) >= 0) ok = p.Set(0);
                }
                else if (p.StorageType == StorageType.String)
                {
                    ok = p.Set(want ?? "");
                }
                else if (p.StorageType == StorageType.ElementId)
                {
                    askedId = referenceByName(p, want).Item1;
                    ok = askedId != null && p.Set(askedId);
                }
                else
                {
                    ok = p.SetValueString(want ?? "");
                }
            }
            catch (Exception failure)
            {
                // REVIT'S OWN WORDS FIRST - a reply cuts a line at 60 characters.
                ok = false;
                revitSaid = failure.Message;
            }
            // Version 14: refused as text, it may be a list value by its word.
            var choice = ok ? null : listChoice(step.Item1, step.Item2, want);
            if (choice != null && choice.Item1.HasValue)
            {
                try { ok = theOne(step.Item1, step.Item2).Set(choice.Item1.Value); revitSaid = null; }
                catch (Exception failure) { revitSaid = failure.Message; }
            }
            askedIds.Add(askedId);
            askedNumbers.Add(ok && choice != null ? choice.Item1 : null);

            if (!ok && choice != null && !choice.Item1.HasValue)
                turnedDown.Add(Tuple.Create(step.Item1, step.Item2, choice.Item2));
            else if (!ok)
                turnedDown.Add(Tuple.Create(step.Item1, step.Item2,
                    revitSaid != null
                        ? revitSaid + " (Revit, writing '" + want + "' for " + step.Item2 + ")"
                        : "Revit would not take '" + want + "' for " + step.Item2
                            + whatWorks(step.Item1, step.Item2)));
        }
        if (turnedDown.Count == 0) attempt.Commit();
        else attempt.RollBack();
    }

    if (turnedDown.Count > 0)
    {
        applied = false;
        foreach (var down in turnedDown)
        {
            var downId = down.Item1.Id.ToString();
            stale.Add(downId + ": " + down.Item3);
            staleJson.Add("{" + esc("id") + ": " + esc(downId) + ", " + esc("name") + ": " + esc(down.Item2)
                          + ", " + esc("why") + ": " + esc(down.Item3) + "}");
        }
        findings.Add(string.Format("Nothing was written: Revit turned down {0} of the {1} value(s), so every "
            + "row was taken back - stale says which and why. Correct those and apply again.",
            turnedDown.Count, plan.Count));
        plan.Clear();
    }

    if (plan.Count > 0) doc.Regenerate();

    // Version 3: each face put back where it was, in this same transaction.
    // One that will not go back takes every row back with it.
    if (faceKeeper != null && plan.Count > 0)
    {
        var notKept = faceKeeper.Keep(plan.Select(step => step.Item1));
        if (notKept != null) throw new InvalidOperationException("Nothing was kept. " + notKept);
    }

    for (var at = 0; at < plan.Count; at++)
    {
        var step = plan[at];
        var again = theOne(step.Item1, step.Item2);
        var now = again == null ? null : readValue(again);
        var nowRaw = again == null ? null : storedValue(again);
        // VERSION 7, IMPORT_PARAMETER_VALUES' rule: what reads back different
        // is not counted as written. Text exactly, a tick box by the 1 or 0
        // Revit holds, a reference by its id. A number is Revit's own parse
        // in the project's units, so its read-back is in `resultJson` as it is.
        var differs = false;
        if (again == null) differs = true;
        else if (askedIds[at] != null) differs = !askedIds[at].Equals(again.AsElementId());
        else if (askedNumbers[at].HasValue) differs = again.AsInteger() != askedNumbers[at].Value;
        else if (isYesNo(again))
        {
            var said = same(step.Item3).ToLowerInvariant();
            var meant = Array.IndexOf(ticked, said) >= 0 ? 1 : 0;
            differs = again.AsInteger() != meant;
        }
        else if (again.StorageType == StorageType.String) differs = (again.AsString() ?? "") != (step.Item3 ?? "");
        if (differs)
        {
            valuesRejected++;
            findings.Add(step.Item1.Id + ": " + step.Item2 + " reads back '" + now + "', not '" + step.Item3 + "'");
        }
        else if ((nowRaw ?? "") == heldBefore[at]) alreadySo++;
        else written++;
        // Version 13: what an id given alone turned out to name.
        Tuple<string, string, string> before = null;
        if (idAlone != null && idAlone.Before.TryGetValue(at, out before))
            idAlone.Said.Add(step.Item1.Id + " is " + before.Item1 + " '" + before.Item2 + "': " + step.Item2 + " was '"
                + before.Item3 + "', now " + (again == null ? "not readable" : "'" + (now ?? nowRaw) + "'"));
        readBack.Add("{" + esc("id") + ": " + esc(step.Item1.Id.ToString()) + ", "
                     + (before == null ? "" : esc("category") + ": " + esc(before.Item1) + ", "
                         + esc("element") + ": " + esc(before.Item2) + ", " + esc("was") + ": " + esc(before.Item3) + ", ")
                     + esc("name") + ": " + esc(step.Item2) + ", "
                     + esc("value") + ": " + esc(now) + ", "
                     + esc("raw") + ": " + esc(nowRaw)
                     + (faceKeeper == null ? "" : faceKeeper.Json(step.Item1)) + "}");
    }
}

resultJson = "{" + esc("format") + ": 1, "
           + esc("applied") + ": " + (applied ? "true" : "false") + ", "
           + esc("written") + ": " + written + ", "
           + esc("alreadySo") + ": " + alreadySo + ", "
           + esc("stale") + ": [" + string.Join(", ", staleJson.ToArray()) + "], "
           + esc("readBack") + ": [" + string.Join(", ", readBack.ToArray()) + "]}";

if (keyed)
{
    // ============================================================== by key
    // Version 2. The first row names the key; every row after it names ONE
    // element by the value it holds and gives what to write on it. Nothing
    // here runs for the id rows above, and nothing above runs for these.

    var keyedRows = new List<string>();
    foreach (var raw in (rows ?? "").Split(';'))
    {
        if (raw.Trim().Length > 0) keyedRows.Add(raw);
    }
    var header = keyedRows[0];
    keyedRows.RemoveAt(0);

    // ------------------------------------------------------------ the header
    // key=   the parameter whose value names each element - Number, Mark.
    // in=    the categories to look in, comma-separated, by the name
    //        Visibility/Graphics shows. REQUIRED: a door's Mark and a
    //        window's Mark can both read W1, and a key must never land on a
    //        kind of element nobody meant.
    // Any other name=value NARROWS the search to elements that hold that
    // value too - Level=Level 14 when every floor numbers its rooms from 1.
    string keyName = null;
    var wantTypes = false;
    var categoryNames = new List<string>();
    var narrowing = new List<Tuple<string, string>>();
    string problem = null;

    foreach (var part in header.Split('|'))
    {
        if (part.Trim().Length == 0) continue;
        var at = part.IndexOf('=');
        var word = at < 0 ? "" : Uri.UnescapeDataString(part.Substring(0, at)).Trim();
        if (word.Length == 0)
        {
            problem = "The first row's '" + Uri.UnescapeDataString(part) + "' is not name=value - " +
                      "the first row is key=<parameter>|in=<categories>.";
            break;
        }
        var said = part.Substring(at + 1);
        if (word.Equals("key", StringComparison.OrdinalIgnoreCase))
        {
            keyName = Uri.UnescapeDataString(said).Trim();
        }
        else if (word.Equals("types", StringComparison.OrdinalIgnoreCase))
        {
            // Version 4: types=yes looks among the TYPES in those categories
            // - a column type's Material, a door type's Fire Rating - and not
            // the elements placed from them. Left out, it is no.
            var answer = same(Uri.UnescapeDataString(said)).ToLowerInvariant();
            if (Array.IndexOf(ticked, answer) >= 0) wantTypes = true;
            else if (Array.IndexOf(unticked, answer) >= 0) wantTypes = false;
            else
            {
                problem = "types='" + Uri.UnescapeDataString(said) + "' is not yes or no - types=yes " +
                          "writes the types in those categories, and leaving it out writes the elements.";
                break;
            }
        }
        else if (word.Equals("in", StringComparison.OrdinalIgnoreCase))
        {
            foreach (var one in said.Split(','))
            {
                var name = Uri.UnescapeDataString(one).Trim();
                if (name.Length > 0) categoryNames.Add(name);
            }
        }
        else
        {
            narrowing.Add(Tuple.Create(word, Uri.UnescapeDataString(said)));
        }
    }

    if (problem == null && string.IsNullOrEmpty(keyName))
        problem = "The first row names no key - write key=<parameter>, for example key=Number.";
    if (problem == null && categoryNames.Count == 0)
        problem = "The first row says no category to look in - add in=<categories>, for example " +
                  "in=Rooms, so a key cannot land on a kind of element you did not mean.";
    if (problem == null && faceKeeper != null && faceKeeper.Problem != null)
        problem = faceKeeper.Problem;
    if (problem == null && faceKeeper != null && wantTypes)
        problem = "keepFace moves an element to keep its face where it was, and a type is not placed " +
                  "anywhere - types=yes and keepFace cannot go together.";

    var categories = new List<Category>();
    if (problem == null)
    {
        foreach (var wanted in categoryNames)
        {
            Category found = null;
            foreach (Category category in doc.Settings.Categories)
            {
                if (string.Equals(category.Name, wanted, StringComparison.OrdinalIgnoreCase))
                {
                    found = category;
                    break;
                }
            }
            if (found == null)
            {
                problem = "This model has no category called '" + wanted + "'. Give it as " +
                          "Visibility/Graphics shows it - Rooms, Sheets, Doors.";
                break;
            }
            if (!categories.Any(c => c.Id == found.Id)) categories.Add(found);
        }
    }

    var where = string.Join(", ", categoryNames.ToArray()) + (wantTypes ? " types" : "");
    if (narrowing.Count > 0)
    {
        where += " with " + string.Join(" and ",
            narrowing.Select(n => n.Item1 + " '" + n.Item2 + "'").ToArray());
    }

    // ------------------------------------------------------ the candidates
    // Every element in those categories - never a type - in THIS model; a
    // linked model's elements are not written here. A value is compared as
    // the Properties palette shows it, exactly, ignoring spaces at the ends:
    // "01" is not "1", and "Lift 1" is not "lift 1".
    Func<Element, string, string, bool> holds = (element, name, value) =>
    {
        foreach (Parameter p in parametersCalled(element, name))
        {
            if (same(readValue(p)) == same(value)) return true;
        }
        return false;
    };

    var byKey = new Dictionary<string, List<Element>>(StringComparer.Ordinal);
    // Version 4: by elements, the keys a TYPE in those categories holds - so
    // a key that names no element but names a type says to add types=yes.
    var typeKeys = new HashSet<string>(StringComparer.Ordinal);
    var candidates = 0;
    var carryingKey = 0;
    if (problem == null)
    {
        foreach (var category in categories)
        {
            var collector = wantTypes
                ? new FilteredElementCollector(doc).OfCategoryId(category.Id).WhereElementIsElementType()
                : new FilteredElementCollector(doc).OfCategoryId(category.Id).WhereElementIsNotElementType();
            if (!wantTypes)
            {
                foreach (var type in new FilteredElementCollector(doc).OfCategoryId(category.Id).WhereElementIsElementType())
                {
                    if (narrowing.Any(n => !holds(type, n.Item1, n.Item2))) continue;
                    foreach (var p in parametersCalled(type, keyName)) typeKeys.Add(same(readValue(p)));
                }
            }
            foreach (var element in collector)
            {
                if (narrowing.Any(n => !holds(element, n.Item1, n.Item2))) continue;
                candidates++;

                // AN ELEMENT IS LISTED ONCE PER VALUE IT SHOWS under the key's
                // name - a sheet carries two parameters called Sheet Number.
                var keyParameters = parametersCalled(element, keyName);
                if (keyParameters.Count > 0) carryingKey++;
                var seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (var p in keyParameters)
                {
                    var value = same(readValue(p));
                    if (!seen.Add(value)) continue;
                    List<Element> list;
                    if (!byKey.TryGetValue(value, out list))
                    {
                        list = new List<Element>();
                        byKey[value] = list;
                    }
                    list.Add(element);
                }
            }
        }

        if (candidates == 0)
            problem = "There is no element in " + where + " in this model, so no key can name one.";
        else if (carryingKey == 0)
            problem = "No element in " + where + " has a parameter called " + keyName + ".";
    }

    // ----------------------------------------------------------- the rows
    // EVERY KEY IS MATCHED AGAINST THE MODEL AS IT WAS BEFORE ANY ROW IS
    // WRITTEN, so a row that renumbers an element never moves another row
    // onto it. A ROW IS REFUSED ON ITS OWN, never guessed: a key that names
    // no element, or several, or is given twice, writes nothing for that row
    // and says why by name; the other rows are written.
    var refusedJson = new List<string>();
    Action<string, string> refuse = (key, why) =>
    {
        refused.Add(key + ": " + why);
        refusedJson.Add("{" + esc("key") + ": " + esc(key) + ", " + esc("why") + ": " + esc(why) + "}");
    };

    Func<List<Element>, string> idsOf = list =>
        string.Join(", ", list.Take(5).Select(e => e.Id.ToString()).ToArray())
        + (list.Count > 5 ? " and " + (list.Count - 5) + " more" : "");

    // The same reasons a cell cannot be written as the id rows above,
    // in the same words.
    Func<Element, string, string, string> whyNot = (element, name, value) =>
    {
        var matches = parametersCalled(element, name);
        var target = matches.Count > 0 ? theOne(element, name) : null;
        if (matches.Count == 0) return "it has no parameter called " + name;
        if (matches.All(m => m.IsReadOnly)) return name + " is read-only" + whatWorks(element, name);
        if (target == null)
            return "two parameters on it are called " + name + " and more than one can be written"
                 + " - name the one meant as " + namedAs(element, name);
        if (target.StorageType == StorageType.None)
            return name + " holds a reference to another element, which cannot be typed as text";
        if (groupLocked(element, target))
            return "it is in a model group, and " + name + " would change in every copy of the group";
        // Version 11 (row 5b-2017): a tick box takes 1 or 0.
        var tick = yesNoAsks(target, name, value);
        if (tick != null) return tick;
        // Version 4: an element reference takes a name that names one element.
        if (target.StorageType == StorageType.ElementId)
        {
            var named = referenceByName(target, value);
            if (named.Item1 == null) return name + ": " + named.Item2;
        }
        return levelAsks(element, target);
    };

    // VERSION 8 - a key with a * matches as a pattern: * is any run of
    // characters, anything else is itself, ignoring case.
    Func<string, string, bool> starMatch = (pattern, value) =>
    {
        var p = pattern.ToLowerInvariant();
        var v = (value ?? "").ToLowerInvariant();
        int pi = 0, vi = 0, starAt = -1, resumeAt = 0;
        while (vi < v.Length)
        {
            if (pi < p.Length && p[pi] != '*' && p[pi] == v[vi]) { pi++; vi++; }
            else if (pi < p.Length && p[pi] == '*') { starAt = pi++; resumeAt = vi; }
            else if (starAt >= 0) { pi = starAt + 1; vi = ++resumeAt; }
            else return false;
        }
        while (pi < p.Length && p[pi] == '*') pi++;
        return pi == p.Length;
    };
    var patternKeys = new HashSet<string>(StringComparer.Ordinal);

    // An element as a modeller knows it - a type as Family: Type - with its id.
    Func<Element, string> described = element =>
    {
        var type = element as ElementType;
        var name = type != null && !string.IsNullOrEmpty(type.FamilyName)
            ? type.FamilyName + ": " + type.Name
            : element.Name;
        return "'" + name + "' (id " + element.Id + ")";
    };

    var keyedPlan = new List<Tuple<string, Element, List<Tuple<string, string>>>>();
    if (problem == null)
    {
        var parsed = new List<Tuple<string, List<Tuple<string, string>>>>();
        var timesGiven = new Dictionary<string, int>(StringComparer.Ordinal);
        var rowNumber = 1;
        foreach (var raw in keyedRows)
        {
            rowNumber++;
            var f = raw.Split('|');
            var key = same(Uri.UnescapeDataString(f[0]));
            var pairs = new List<Tuple<string, string>>();
            string bad = key.Length == 0 ? "it has no key before the first |" : null;
            for (var i = 1; i < f.Length && bad == null; i++)
            {
                if (f[i].Trim().Length == 0) continue;
                var at = f[i].IndexOf('=');
                var name = at < 0 ? "" : Uri.UnescapeDataString(f[i].Substring(0, at)).Trim();
                if (name.Length == 0) bad = "'" + Uri.UnescapeDataString(f[i]) + "' is not parameter=value";
                else if (pairs.Any(x => x.Item1 == name)) bad = name + " is given twice";
                else pairs.Add(Tuple.Create(name, Uri.UnescapeDataString(f[i].Substring(at + 1))));
            }
            if (bad == null && pairs.Count == 0) bad = "it gives no parameter=value to write";
            if (bad != null)
            {
                refuse(key.Length > 0 ? key : "(row " + rowNumber + ")", "not written - " + bad);
                continue;
            }
            parsed.Add(Tuple.Create(key, pairs));
            timesGiven[key] = (timesGiven.ContainsKey(key) ? timesGiven[key] : 0) + 1;
        }

        var matched = new List<Tuple<string, Element, List<Tuple<string, string>>>>();
        foreach (var row in parsed)
        {
            var key = row.Item1;
            List<Element> hits;
            byKey.TryGetValue(key, out hits);
            // VERSION 8 - a key with a * that is no element's whole value is a
            // PATTERN: every element whose key matches it, each listed once.
            if (key.IndexOf('*') >= 0 && (hits == null || hits.Count == 0) && timesGiven[key] == 1)
            {
                var named = new List<Element>();
                var seenIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (var entry in byKey)
                {
                    if (!starMatch(key, entry.Key)) continue;
                    foreach (var element in entry.Value)
                        if (seenIds.Add(element.Id.ToString())) named.Add(element);
                }
                if (named.Count == 0)
                {
                    refuse(key, "no " + (wantTypes ? "type" : "element") + " in " + where + " has a " + keyName
                           + " matching '" + key + "' - not written");
                    continue;
                }
                patternKeys.Add(key);
                foreach (var element in named) matched.Add(Tuple.Create(key, element, row.Item2));
                continue;
            }
            if (timesGiven[key] > 1)
                refuse(key, "given on " + timesGiven[key] + " rows, so which value is meant would be a guess - not written");
            else if ((hits == null || hits.Count == 0) && typeKeys.Contains(key))
                refuse(key, "no element in " + where + " has " + keyName + " '" + key + "', but a type does - "
                       + "add types=yes to the first row to write the type - not written");
            else if (hits == null || hits.Count == 0)
                refuse(key, "no element in " + where + " has " + keyName + " '" + key + "' - not written");
            else if (hits.Count > 1)
                refuse(key, hits.Count + " elements in " + where + " have " + keyName + " '" + key + "' (ids "
                       + idsOf(hits) + ") - which one is meant would be a guess, so none is written");
            else
                matched.Add(Tuple.Create(key, hits[0], row.Item2));
        }

        // TWO ROWS ON ONE ELEMENT - two keys that are both values it shows -
        // would write over each other, so neither is written.
        var rowsOnElement = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var row in matched)
        {
            var id = row.Item2.Id.ToString();
            rowsOnElement[id] = (rowsOnElement.ContainsKey(id) ? rowsOnElement[id] : 0) + 1;
        }

        foreach (var row in matched)
        {
            if (patternKeys.Contains(row.Item1)) continue;
            var element = row.Item2;
            if (rowsOnElement[element.Id.ToString()] > 1)
            {
                refuse(row.Item1, "another row's key names the same element (id " + element.Id + ") - not written");
                continue;
            }
            string why = null;
            foreach (var pair in row.Item3)
            {
                why = whyNot(element, pair.Item1, pair.Item2);
                if (why != null) break;
            }
            // Version 3: the face to keep, found and measured before any row
            // is written; one that cannot be kept refuses this row alone.
            if (why == null && faceKeeper != null) why = faceKeeper.Check(element);
            if (why != null)
            {
                refuse(row.Item1, why + " - not written (id " + element.Id + ")");
                continue;
            }
            keyedPlan.Add(row);
        }

        // VERSION 8 - A PATTERN ROW IS CHECKED WHOLE: every element it names
        // must take every value, or none of them is written, each one that
        // cannot named with why.
        foreach (var key in patternKeys)
        {
            var members = matched.Where(r => r.Item1 == key).ToList();
            var cannot = new List<string>();
            foreach (var row in members)
            {
                var element = row.Item2;
                string why = null;
                if (rowsOnElement[element.Id.ToString()] > 1)
                    why = "another row's key names it too";
                foreach (var pair in row.Item3)
                {
                    if (why != null) break;
                    why = whyNot(element, pair.Item1, pair.Item2);
                }
                if (why == null && faceKeeper != null) why = faceKeeper.Check(element);
                if (why != null) cannot.Add(described(element) + ": " + why);
            }
            if (cannot.Count > 0)
            {
                refuse(key, "the pattern names " + members.Count + " " + (wantTypes ? "type(s)" : "element(s)")
                       + " and " + cannot.Count + " cannot take these values - "
                       + string.Join("; ", cannot.Take(5).ToArray())
                       + (cannot.Count > 5 ? "; and " + (cannot.Count - 5) + " more" : "")
                       + " - so NONE of the " + members.Count + " is written");
                continue;
            }
            keyedPlan.AddRange(members);
        }
    }

    // ------------------------------------------------------------ write
    // EACH ROW IN ITS OWN SUB-TRANSACTION: a value Revit turns down takes
    // back that row's other values and no other row's. The whole call is
    // still ONE entry in Revit's undo list - the operation's TransactionGroup.
    var done = new List<Tuple<string, Element, List<Tuple<string, string>>>>();
    // Version 4: the id each element reference was set to, by element and name.
    var idAsked = new Dictionary<string, ElementId>(StringComparer.Ordinal);
    // Version 14: the number a list's word stands for, the same way.
    var numberAsked = new Dictionary<string, int>(StringComparer.Ordinal);
    // Version 15 (row 5b-2963): what each value was, by element and name.
    var heldFirst = new Dictionary<string, string>(StringComparer.Ordinal);
    foreach (var row in keyedPlan)
        foreach (var pair in row.Item3)
            heldFirst[row.Item2.Id + "|" + pair.Item1] = storedValue(theOne(row.Item2, pair.Item1)) ?? "";
    // VERSION 8: a ROW is one sub-transaction - one element for a key, every
    // element a pattern names for a pattern - so a pattern row is kept whole or
    // taken back whole.
    foreach (var keyRows in keyedPlan.GroupBy(r => r.Item1))
    {
        var rowGroup = keyRows.ToList();
        Element element = null;
        string turnedDown = null;
        using (var attempt = new SubTransaction(doc))
        {
            attempt.Start();
            try
            {
                foreach (var row in rowGroup)
                {
                    element = row.Item2;
                    foreach (var pair in row.Item3)
                    {
                        var target = theOne(element, pair.Item1);
                        var asked = pair.Item2 ?? "";
                        var ok = false;
                        if (isYesNo(target))
                        {
                            var said = same(asked).ToLowerInvariant();
                            if (Array.IndexOf(ticked, said) >= 0) ok = target.Set(1);
                            else if (Array.IndexOf(unticked, said) >= 0) ok = target.Set(0);
                        }
                        else if (target.StorageType == StorageType.String)
                        {
                            ok = target.Set(asked);
                        }
                        else if (target.StorageType == StorageType.ElementId)
                        {
                            var id = referenceByName(target, asked).Item1;
                            ok = id != null && target.Set(id);
                            if (ok) idAsked[element.Id + "|" + pair.Item1] = id;
                        }
                        else
                        {
                            // Version 14: refused as text - or thrown on - it
                            // may be a list value by its word.
                            Exception thrown = null;
                            try { ok = target.SetValueString(asked); }
                            catch (Exception failure) { thrown = failure; }
                            var choice = ok ? null : listChoice(element, pair.Item1, asked);
                            if (choice != null && !choice.Item1.HasValue)
                            {
                                turnedDown = choice.Item2;
                                break;
                            }
                            if (choice != null)
                            {
                                ok = theOne(element, pair.Item1).Set(choice.Item1.Value);
                                if (ok) numberAsked[element.Id + "|" + pair.Item1] = choice.Item1.Value;
                            }
                            else if (thrown != null) throw thrown;
                        }
                        if (!ok)
                        {
                            turnedDown = "Revit would not take '" + asked + "' for " + pair.Item1
                                       + whatWorks(element, pair.Item1);
                            break;
                        }
                    }
                    if (turnedDown != null) break;
                }
            }
            catch (Exception failure)
            {
                // REVIT'S OWN WORDS FIRST - a reply cuts a line at 60 characters.
                turnedDown = failure.Message + " (Revit, writing this row)";
            }
            if (turnedDown == null) attempt.Commit();
            else attempt.RollBack();
        }

        if (turnedDown != null)
        {
            if (patternKeys.Contains(keyRows.Key))
                refuse(keyRows.Key, turnedDown + " on " + (element == null ? "an element" : described(element))
                       + " - the pattern names " + rowGroup.Count + ", and NONE of them was kept");
            else
                refuse(keyRows.Key, turnedDown + " - nothing on this row was kept (id " + element.Id + ")");
            continue;
        }
        done.AddRange(rowGroup);
    }

    // ------------------------------------------------------- read back
    // After ONE regeneration, every value is read from the model again: what
    // Revit holds now, not what was asked.
    var keyedReadBack = new List<string>();
    if (done.Count > 0) doc.Regenerate();
    // Version 3: each face put back where it was, in this same transaction.
    // One that will not go back takes every row back with it - a row already
    // written cannot be refused on its own once its element has moved.
    if (done.Count > 0 && faceKeeper != null)
    {
        var notKept = faceKeeper.Keep(done.Select(row => row.Item2));
        if (notKept != null) throw new InvalidOperationException("Nothing was kept. " + notKept);
    }
    // VERSION 12: a row is written when EVERY value on it reads back as asked -
    // the id rows' rule (text exactly, a tick box by its 1 or 0, a reference by
    // its id; a number is Revit's own parse, and its read-back is there to see).
    // One that does not is still IN THE MODEL, so it is counted and named as
    // that: neither written as asked nor refused.
    var asAsked = new List<Tuple<string, Element, List<Tuple<string, string>>>>();
    var storedOther = new List<string>();
    foreach (var row in done)
    {
        var rowDiffers = false;
        var rowMoved = false;
        foreach (var pair in row.Item3)
        {
            var again = theOne(row.Item2, pair.Item1);
            var now = again == null ? null : readValue(again);
            var nowRaw = again == null ? null : storedValue(again);
            keyedReadBack.Add("{" + esc("key") + ": " + esc(row.Item1) + ", "
                         + esc("id") + ": " + esc(row.Item2.Id.ToString()) + ", "
                         + esc("name") + ": " + esc(pair.Item1) + ", "
                         + esc("asked") + ": " + esc(pair.Item2) + ", "
                         + esc("value") + ": " + esc(now) + ", "
                         + esc("raw") + ": " + esc(nowRaw)
                         + (faceKeeper == null ? "" : faceKeeper.Json(row.Item2)) + "}");
            if ((nowRaw ?? "") != heldFirst[row.Item2.Id + "|" + pair.Item1]) rowMoved = true;
            var differs = false;
            ElementId idWanted;
            int numberWanted;
            if (again == null) differs = true;
            else if (idAsked.TryGetValue(row.Item2.Id + "|" + pair.Item1, out idWanted))
                differs = !idWanted.Equals(again.AsElementId());
            else if (numberAsked.TryGetValue(row.Item2.Id + "|" + pair.Item1, out numberWanted))
                differs = again.AsInteger() != numberWanted;
            else if (isYesNo(again))
            {
                var said = same(pair.Item2).ToLowerInvariant();
                differs = again.AsInteger() != (Array.IndexOf(ticked, said) >= 0 ? 1 : 0);
            }
            else if (again.StorageType == StorageType.String)
                differs = (again.AsString() ?? "") != (pair.Item2 ?? "");
            if (differs)
            {
                rowDiffers = true;
                valuesRejected++;
                findings.Add(row.Item1 + ": " + pair.Item1 + " was written, but "
                             + (again == null ? "cannot be read back" : "Revit holds '" + now + "'")
                             + ", not the '" + pair.Item2 + "' asked for (id " + row.Item2.Id + ")");
            }
        }
        if (rowDiffers) { storedOther.Add(described(row.Item2)); continue; }
        asAsked.Add(row);
        if (!rowMoved) { alreadySo++; continue; }
        written++;
    }
    foreach (var keyRows in done.Where(r => patternKeys.Contains(r.Item1)).GroupBy(r => r.Item1))
    {
        var rowGroup = asAsked.Where(r => r.Item1 == keyRows.Key).ToList();
        findings.Add("'" + keyRows.Key + "' named " + keyRows.Count() + " " + (wantTypes ? "type(s)" : "element(s)")
                     + " in " + where + ", and " + (rowGroup.Count == keyRows.Count() ? "all " : "ONLY ")
                     + rowGroup.Count + (alreadySo > 0 ? " hold what was asked" : " were written" + (rowGroup.Count == keyRows.Count() ? "" : " as asked")) + ": "
                     + string.Join(", ", rowGroup.Take(10).Select(r => described(r.Item2)).ToArray())
                     + (rowGroup.Count > 10 ? " and " + (rowGroup.Count - 10) + " more" : "") + ".");
    }
    // The answer's own `applied` and `readBack`, as the id rows fill them.
    applied = done.Count > 0;
    readBack.AddRange(keyedReadBack);
    if (storedOther.Count > 0)
        findings.Insert(0, storedOther.Count + " written, but Revit stored something else: "
                           + string.Join(", ", storedOther.Take(10).ToArray())
                           + (storedOther.Count > 10 ? " and " + (storedOther.Count - 10) + " more" : "")
                           + ". They hold that value now; readBack gives asked and held.");

    if (problem != null)
        findings.Insert(0, "Nothing was written. " + problem);
    else if (refused.Count > 0)
        findings.Insert(0, string.Format("{0} row(s) not written, {1} written - refused says why, by key.",
                                         refused.Count, written));
    else if (keyedRows.Count == 0)
        findings.Add("No rows were given after the key row, so nothing was written.");

    resultJson = "{" + esc("format") + ": 2, "
               + esc("applied") + ": " + (applied ? "true" : "false") + ", "
               + esc("written") + ": " + written + ", "
               + esc("alreadySo") + ": " + alreadySo + ", "
               + esc("storedOther") + ": " + storedOther.Count + ", "
               + esc("key") + ": " + esc(keyName) + ", "
               + esc("types") + ": " + (wantTypes ? "true" : "false") + ", "
               + esc("in") + ": [" + string.Join(", ", categoryNames.Select(n => esc(n)).ToArray()) + "], "
               + esc("where") + ": [" + string.Join(", ", narrowing.Select(n => "{" + esc("name") + ": "
                   + esc(n.Item1) + ", " + esc("value") + ": " + esc(n.Item2) + "}").ToArray()) + "], "
               + esc("problem") + ": " + esc(problem) + ", "
               + esc("stale") + ": [], "
               + esc("refused") + ": [" + string.Join(", ", refusedJson.ToArray()) + "], "
               + esc("readBack") + ": [" + string.Join(", ", keyedReadBack.ToArray()) + "]}";
}

// Version 15 (row 5b-2952): which element a bare name was taken as.
if (written > 0) findings.AddRange(takenByName);

// ------------------------------------------------------------ keep a face
// Version 3: what keepFace asked and how it went, on the answer itself.
// Nothing here runs when keepFace is left out.
if (faceKeeper != null)
{
    if (faceKeeper.Kept() > 0) findings.Add(faceKeeper.Said());
    resultJson = resultJson.Substring(0, resultJson.Length - 1)
               + ", " + esc("keepFace") + ": " + faceKeeper.Summary() + "}";

    // LET IT GO. Every top-level name is kept in the chain after the run, and
    // this one holds the document, every loaded link and each element's
    // measures; resultJson already carries all of it. Null, the reply prints
    // `faceKeeper (null)` - the same line as when keepFace is left out.
    faceKeeper = null;
}

// VERSION 7 - IMPORT_PARAMETER_VALUES' one string of every row's finding,
// shown whole where a list is cut to three items.
if (stale.Count > 0) cellsCleared = 0;
rowFindings = string.Join(" | ", stale.Concat(refused).ToArray());

// VERSION 15 (row 5b-2963): A FILE OR A TABLE TURNED DOWN WHOLE IS A NO. Only
// `stale` said so, and the reply read NOTHING CHANGED. One sentence in `refused`
// counts them and names the first few; the lists above stay as they were.
if (stale.Count > 0)
    refused.Add("Nothing was written: " + stale.Count + " row(s) or cell(s) were turned down, and it is all or nothing - "
        + string.Join("; ", stale.Take(3).ToArray()) + (stale.Count > 3 ? "; and " + (stale.Count - 3) + " more" : ""));
else if (written == 0 && refused.Count == 0 && findings.Count > 0
         && findings[0].StartsWith("Nothing was written. ", StringComparison.Ordinal))
    refused.Add(findings[0]);
if (alreadySo > 0)
    findings.Insert(0, alreadySo + (keyed ? " row(s)" : " value(s)") + " already held what was asked, so nothing changed there; "
        + written + " changed.");

// VERSION 13: for ids given alone, what each one named and held before - the
// line to read, so an id that named the wrong element is seen at once.
if (idAlone != null)
{
    if (idAlone.Said.Count > 0)
    {
        findings.Insert(0, "CHECK THE ELEMENTS - an id given alone cannot be checked against what you meant. "
            + "rowFindings names each one, with the value it held before.");
        rowFindings = string.Join(" | ", idAlone.Said.ToArray());
    }
    if (idAlone.OwnerNotRead.Count > 0)
        findings.Add("Whether another user has it borrowed could not be read for id "
            + string.Join(", ", idAlone.OwnerNotRead.Take(20).ToArray())
            + (idAlone.OwnerNotRead.Count > 20 ? " and " + (idAlone.OwnerNotRead.Count - 20) + " more" : "") + ".");
    if (idAlone.Decoded.Count > 0)
        findings.Insert(0, "PERCENT CODES IN A VALUE ARE READ AS THE CHARACTER THEY STAND FOR, so % itself is typed %25. "
            + string.Join("; ", idAlone.Decoded.Take(20).ToArray())
            + (idAlone.Decoded.Count > 20 ? "; and " + (idAlone.Decoded.Count - 20) + " more" : "") + ".");
    // Let go of the elements, as faceKeeper is above.
    idAlone = null;
}
