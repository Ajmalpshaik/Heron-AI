// NOT STANDALONE. Assumes `doc`, `elements`, `parameterName`, `value` and
// `clear` are in scope, and leaves `written`, `snapped`, `unverified`,
// `readOnly`, `absent`, `ambiguous`, `refused`, `alreadyThat`, `findings`,
// `cleared` and `alreadyEmpty` behind.
//
// VERSION 12 (2026-12-27, row 5b-2438) - THE CHOICES OF A LIST PARAMETER ARE READ
// IN A STEP THAT IS ROLLED BACK. See "A LIST PARAMETER" below.
//
// VERSION 11 (2026-12-26, issue #2121) - AN ELEMENT HANDED IN TWICE IS WRITTEN
// AND COUNTED ONCE. `written` counted it twice, so it could say more elements
// than there are.
//
// VERSION 8 (2026-12-03, FRAGMENT-ISSUES 5b-1827) - A LIST PARAMETER BY THE
// WORDS PROPERTIES SHOWS, A KEY PARAMETER BY ITS KEY NAME, AND EVERY REFUSAL
// SAYS WHY. See "A LIST PARAMETER" and "EVERY REFUSAL SAYS WHY" below.
//
// VERSION 7 (2026-11-16, FRAGMENT-ISSUES 5b-1703) - A BUILT-IN PARAMETER BY
// REVIT'S OWN NAME FOR IT. See "TWO PARAMETERS CAN ANSWER TO ONE NAME" below.
//
// VERSION 6 (2026-11-01) - REMOVE_PARAMETER_VALUE MERGED IN: `clear` true
// empties the parameter instead of writing a value. See "CLEARING" below.
//
// ASSUMES AN OPEN TRANSACTION. It does not start one. Golden Rule 16 wants one
// user action to be one undo entry, and that is owned by the operation's
// TransactionGroup - a fragment opening its own transaction is how a single
// "set the airflow" turns into forty undo steps.
//
// WHY THE VALUE IS TEXT, AND WHY THIS IS NOT A UNIT CONVERSION.
//
// The obvious version of this fragment takes a double and writes it. It is
// wrong, and it fails quietly, which is worse.
//
// Revit stores lengths in decimal FEET. Ajmal speaks millimetres. So a
// length-shaped fragment would convert with mm / 304.8 (D-20 - plain
// arithmetic, exact on every release). But this fragment is also asked to set
// an AIRFLOW, an AREA, a temperature and a comment, and those are stored in
// their own internal units or in none at all. A blanket /304.8 writes 200 mm
// into an airflow as 0.656 of whatever that parameter measures, reports
// success, and is found weeks later by somebody reading a schedule.
//
// `SetValueString` is the call that already knows. It parses the text in the
// DOCUMENT's own display units - the units the user is looking at while they
// type - and it is the only route here that cannot be wrong about which
// quantity it is writing. It also returns FALSE rather than throwing when the
// text does not parse, which is reported rather than swallowed.
//
// A parameter that stores an ElementId takes a NAME since version 5 - a
// material, a level, or a family type as "Family: Type" - looked up exactly,
// and refused by name when it names none or two. Never guessed: D-33 says
// Heron asks rather than assumes. See "an element reference takes a name".
//
// ===========================================================================
// A TRUE RETURN VALUE IS NOT EVIDENCE THAT THE VALUE WAS WRITTEN.
// ===========================================================================
//
// This is the whole reason this fragment is at version 2, and it is the same
// defect that was found in Heron's own move path: reporting the number that was
// ASKED FOR as the number that HAPPENED.
//
// Revit accepts a size and then SNAPS it to the nearest size its type allows.
// The set returns TRUE. Nothing throws. Ask a pipe for 77 and it becomes 80,
// and a fragment that trusts the return value reports a clean success while the
// model holds a different number. Version 1 of this file did exactly that - and
// its own proof case asked a human to check that "the number shown in Revit
// MATCHES WHAT WAS TYPED", which the code had no way of knowing.
//
// THE CHECK USES THE SNAP'S OWN TIMING, and that is why it needs no string
// parsing, no culture and no display-rounding tolerance:
//
//   * immediately after the set, the parameter still reports WHAT WAS ASKED FOR
//   * the snap happens at REGENERATION, not at the set
//
// So read the internal double straight after the set, regenerate once, read it
// again, and compare. Two numbers from the same API in the same units. The
// alternative - comparing `AsValueString()` against the user's text - has to
// cope with "300" against "300.0 mm", with thousands separators, and with a
// display rounded to the project's decimal places, and would raise false alarms
// on all three.
//
// ONE regeneration for the whole batch, not one per element. The snap is
// applied to everything pending, so a single regenerate settles all of them,
// and regenerating inside the loop turns a 400-element write into 400 model
// updates.
//
// `unverified` is separated from `snapped` and is NOT counted as written. It
// means the check could not be run - the parameter vanished between the write
// and the read-back, which should not happen and is reported rather than
// assumed away. Silence about a check that did not run is how an unproven
// claim becomes a believed one.
//
// ===========================================================================
// A YES/NO PARAMETER IS A TICK BOX, NOT A NUMBER THAT PARSES. (Version 4.)
// ===========================================================================
//
// Revit stores a Yes/No parameter as an Integer, 1 or 0, so version 3 sent it
// down the numeric road above - and `SetValueString` returned FALSE for it,
// "No" and "0" alike. Measured 2026-09-27 on 15 fan coil units in "heron ai
// bulding" (Revit 2024), their instance tick box "Show_Clearance": refused 15,
// written 0, twice (FRAGMENT-ISSUES 5b-247).
//
// So a Yes/No parameter is found first and written with `Set(1)` or `Set(0)`.
// The words are the ones a modeller says of a tick box - Yes/No, True/False,
// On/Off, 1/0, Ticked/Unticked, any case. Anything else is refused and the
// refusal names the value and those words; "Maybe" is never guessed at.
//
// THE KIND IS READ BY REFLECTION, NOT BY `#if`. Read from the reference
// assemblies of all eight releases on 2026-09-27: `Definition.GetDataType()`
// and `SpecTypeId.Boolean.YesNo` exist from 2022; `Definition.ParameterType`
// exists in 2020, 2021 and 2022 and is gone from 2023. The add-in compiles
// fragments with no release symbols (5b-181), so an `#if` would take the same
// branch on every release. The member present on the running Revit is looked
// up and asked - the way `set-family-type-values` reads a family parameter's
// kind.
//
// The read-back is the one above, unchanged: the element joins `pending` with
// the 1 or 0 asked for, and after the one regeneration `AsInteger` has to
// equal it before it counts as written.
//
// An element that ALREADY holds the value asked for is not written again and
// is counted in `alreadyThat`, so a second run says so rather than claiming
// fifteen fresh writes. Only a Yes/No parameter is checked this way; every
// other storage type goes exactly the road it went in version 3.

var written = 0;
var snapped = new List<ElementId>();
var unverified = new List<ElementId>();
var readOnly = new List<ElementId>();
var absent = new List<ElementId>();
var ambiguous = new List<ElementId>();
var refused = new List<ElementId>();
var alreadyThat = new List<ElementId>();
var findings = new List<string>();
var cleared = 0;
var alreadyEmpty = new List<ElementId>();

// Inside a block to the end, so what this works with is not printed in the answer.
{

// ===========================================================================
// EVERY REFUSAL SAYS WHY (version 8, row 5b-1827).
// ===========================================================================
//
// Measured 2026-11-16 on Revit 2024 (`Heron OC Tags`, NEEDS-CHECKING OC0 step
// 11): a wall's Location Line written "Finish Face: Exterior", and again "2",
// came back `refused [352519]`, `written 0` and NO LINE SAYING WHY. Every
// element turned down here now leaves a reason, one line per reason with how
// many it covers - read-only, absent (and whether its TYPE carries it), a
// value Revit would not take, a list choice it does not show.
var refuseOrder = new List<string>();
var refuseCount = new Dictionary<string, int>();
Action<ElementId, string> refuse = (id, why) =>
{
    refused.Add(id);
    if (!refuseCount.ContainsKey(why)) { refuseCount[why] = 0; refuseOrder.Add(why); }
    refuseCount[why]++;
};
var absentOnType = 0;

// ===========================================================================
// A BUILT-IN NAMED BY REVIT'S OWN NAME FOR IT (version 7, row 5b-1703).
// ===========================================================================
//
// Two writable parameters can carry one name, and version 3 refuses both (the
// rule under "TWO PARAMETERS" below). When both are BUILT-IN there was no way
// past it: an architectural column, M_Rectangular Column, carries two
// writable "Top Level", so a porch post's top level could not be set by name
// on Revit 2024 (`villa 2`, Ajmalpshaik/Heron-AI#853 item B2). Written
// "Top Level {FAMILY_TOP_LEVEL_PARAM}", the name means the ONE parameter in the
// element's own parameter set that IS that built-in, and only while it is
// called "Top Level" - matched, never guessed (D-54 s3). Left before the
// braces empty, the built-in alone. A word in the braces that is no name Revit
// gives a built-in is looked up as the whole name, as version 6 did, and the
// finding says so when that found nothing. The refusal for two of one name
// says how each is named.
//
// A NAME AS IT IS SPELT IS STILL FOUND THAT WAY FIRST, so every name that
// worked before reaches what it reached - SET_PARAMETER_VALUES_BY_ID's rule.
// The working values live inside the closure below, so none of them prints as
// an answer (the lesson of ROTATE_ELEMENTS' row 5b-1708): what is left at the
// top is three functions.
//
// ONE NAME IN PROPERTIES IS ONE PARAMETER (version 13, row 5b-2962). Asked for
// "Middle Elevation" of a duct, Revit hands back the very same parameter twice;
// for a door's "Level" it adds one Properties does not show. Each is taken once,
// by its id, and where there are several the ones Properties shows are the ones
// meant. Two that are both shown are still two, and still refused (D-54 s3).
Func<Element, string, IList<Parameter>> calledAs = (element, name) =>
{
    var all = element.GetParameters(name).GroupBy(p => p.Id).Select(hit => hit.First()).ToList();
    if (all.Count < 2) return all;
    var shown = element.GetOrderedParameters().Where(p => p.Definition != null && p.Definition.Name == name)
        .GroupBy(p => p.Id).Select(hit => hit.First()).ToList();
    return shown.Count > 0 ? shown : all;
};
Func<Element, Parameter> parameterOn = null;
Action<Element> noteClash = null;
Func<string> clashFinding = null;
Func<bool, string> bracesFinding = null;
((Action)(() =>
{
    var builtIn = BuiltInParameter.INVALID;
    var called = "";
    var inBraces = "";
    var text = (parameterName ?? "").Trim();
    var open = text.LastIndexOf('{');
    if (open >= 0 && text.EndsWith("}"))
    {
        inBraces = text.Substring(open + 1, text.Length - open - 2).Trim();
        BuiltInParameter parsed;
        if (inBraces.Length > 0 && char.IsLetter(inBraces[0])
            && Enum.TryParse(inBraces, false, out parsed) && Enum.IsDefined(typeof(BuiltInParameter), parsed)
            && parsed != BuiltInParameter.INVALID)
        {
            builtIn = parsed;
            called = text.Substring(0, open).Trim();
        }
    }

    parameterOn = e =>
    {
        if (e == null) return null;
        var whole = calledAs(e, parameterName);
        if (whole.Count > 1) return null;   // which is a guess (D-54 s3)
        if (whole.Count == 1 || builtIn == BuiltInParameter.INVALID) return whole.FirstOrDefault();
        Parameter only = null;
        foreach (Parameter one in e.Parameters)
        {
            var definition = one.Definition as InternalDefinition;
            if (definition == null || definition.BuiltInParameter != builtIn) continue;
            if (called.Length > 0 && definition.Name != called) continue;
            if (only != null) return null;   // two would be a guess (D-54 s3)
            only = one;
        }
        return only;
    };

    // How each parameter of the clashing name can be named so only it is reached.
    var ways = new List<string>();
    noteClash = e =>
    {
        foreach (var one in calledAs(e, parameterName))
        {
            var definition = one.Definition as InternalDefinition;
            string way;
            if (definition != null && definition.BuiltInParameter != BuiltInParameter.INVALID)
                way = "'" + parameterName + " {" + definition.BuiltInParameter + "}'"
                    + (one.IsReadOnly ? " (read-only)" : "");
            else if (one.IsShared)
                way = "a shared parameter, GUID " + one.GUID + " - SET_PARAMETER_VALUES_BY_ID reaches it as '"
                    + parameterName + " {" + one.GUID + "}'";
            else
                way = "a project parameter, which has no other name - rename it in Manage > Project Parameters";
            if (!ways.Contains(way)) ways.Add(way);
        }
    };
    clashFinding = () => string.Join("; ", ways.Take(6));

    // Braces that named no built-in, said only when the name then found nothing.
    bracesFinding = anyAbsent =>
    {
        if (!anyAbsent || inBraces.Length == 0 || builtIn != BuiltInParameter.INVALID) return null;
        Guid guid;
        return Guid.TryParse(inBraces, out guid)
            ? "'{" + inBraces + "}' is a GUID. This card names a parameter by its name or a built-in by Revit's "
              + "name for it; a shared parameter by its GUID is SET_PARAMETER_VALUES_BY_ID's"
            : "'{" + inBraces + "}' is not a name Revit gives a built-in parameter, so '" + text
              + "' was looked up as a whole name";
    };
}))();

// ===========================================================================
// CLEARING (version 6, from REMOVE_PARAMETER_VALUE).
// ===========================================================================
//
// AN EMPTY PARAMETER AND A ZERO ARE NOT THE SAME THING. A blank in a schedule
// means nobody has said; 0 means somebody said none. An empty value written as
// text clears a text parameter and NOT a length, an airflow or an element
// reference - so `clear` true asks Revit's own ClearValue, which works on
// every storage kind that can be cleared, and never writes a 0.
//
//   REVIT REFUSES ClearValue ON A PLAIN TEXT BUILT-IN - Comments, measured
//   2026-09-13 on `test projject`, every one refused "Cannot call Clear...".
//   For a TEXT parameter the empty string IS the empty state, so that is the
//   fallback, and only for text: a number or a reference that will not clear
//   is refused, never set to zero.
//   A TYPE PARAMETER REACHED FROM AN INSTANCE IS REFUSED. A type is shared;
//   clearing it from forty instances empties it on every other instance in
//   the project. Hand in the types if that is what is meant.
//   ALREADY EMPTY is `alreadyEmpty`, not `cleared`, and every clear is READ
//   BACK - empty after, or it is `unverified`.
//   A READ-ONLY PARAMETER (Area, Volume, Length - computed by Revit) is
//   `readOnly`, reported, never skipped in silence.
//
// `clear` with a value as well is two opposite asks, and is refused before
// anything is touched.
var clearOnType = 0;
var clearRefusals = new List<string>();
var notThere = 0;
var clearAndValue = clear && !string.IsNullOrEmpty(value);

// VERSION 14 (row 5b-3155): A VIEW'S TEMPLATE HOLDS THE VALUE. Such a parameter
// is read-only on the view and free on its template, so the template is named.
var heldByTemplate = new Dictionary<string, int>();
Action<Element, Parameter> noteTemplate = (element, parameter) =>
{
    var view = element as View;
    if (view == null || view.IsTemplate) return;
    try
    {
        var template = doc.GetElement(view.ViewTemplateId) as View;
        if (template == null || !template.GetTemplateParameterIds().Contains(parameter.Id)
            || template.GetNonControlledTemplateParameterIds().Contains(parameter.Id)) return;
        var called = "\"" + template.Name + "\" (id " + template.Id + ")";
        heldByTemplate[called] = (heldByTemplate.ContainsKey(called) ? heldByTemplate[called] : 0) + 1;
    }
    catch (Exception) { }
};
if (clearAndValue)
{
    findings.Add(string.Format("clear was asked AND a value ('{0}') was given - two opposite asks, so "
        + "NOTHING WAS CHANGED. To empty '{1}', give clear=true and leave value empty; to write a "
        + "value, leave clear out", value, parameterName));
}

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
// A COLOUR IS A WHOLE NUMBER THAT PROPERTIES SHOWS AS A SWATCH. (Version 10.)
// ===========================================================================
//
// Measured 2026-12-20 on Revit 2024 (row 5b-2314): a filled region type's
// "Foreground Pattern Color" written 10047765, and again 255, came back
// refused "'255' is not a whole number" - both ARE whole numbers. Revit keeps
// a colour as an Integer, red + green x 256 + blue x 65536, and SetValueString
// takes no number for it; the list-choice reader (version 8) then answered for
// every value that its shown text was empty, with a sentence that assumed the
// value was not a number. That sentence is now true (see `listChoice`), and a
// colour is found first and written with Set(int).
//
// WHICH PARAMETER IS A COLOUR. Revit's API names no colour kind on any release
// 2020 to 2027 - no SpecTypeId for it, no ParameterType.Color (the RevitAPI XML
// of all eight, read 2026-12-20; only ColorTemperature, a number). So a colour
// is a WHOLE-NUMBER built-in Revit names as one - the built-ins whose own
// description is a colour, matched by NAME so that one a release lacks (Line
// Color Above Cut Mark arrived in 2027) costs nothing elsewhere - and, for a
// release that one day gives colours a kind, a data type whose id says
// "color" and not "temperature". What Revit reads its kind as is said in
// `findings`, so a live run shows it.
//
// THE VALUE: "R,G,B" (21,81,153), "RGB 21-81-153" (Properties' own way of
// writing it), "#RRGGBB" (#155199), or Revit's whole number (10047765) - the
// same blue all four ways. Each channel 0 to 255, the number 0 to 16777215;
// anything else is refused, naming the value. Read back like every number,
// after the one regeneration, and said back as R,G,B.
//
// ASKED WITH .Contains, NEVER Array.IndexOf (version 12): the reply leaves out a
// list the script only reads, and an `Array.` call reads there as one that may
// change it - so these names were the first lines of every reply.
var colourBuiltIns = new[]
{
    "LINE_COLOR", "TEXT_COLOR", "MATERIAL_PARAM_COLOR", "FOREGROUND_PATTERN_COLOR_PARAM",
    "BACKGROUND_PATTERN_COLOR_PARAM", "COARSE_SCALE_FILL_PATTERN_COLOR", "GRID_END_SEGMENT_COLOR",
    "GRID_CENTER_SEGMENT_COLOR", "LINE_COLOR_ABOVE_CUT_MARK", "FBX_LIGHT_COLOR_FILTER"
};

// What Revit reads a parameter's kind as - a data type id from 2022, the
// ParameterType's name before - or "" when it says nothing.
Func<Parameter, string> kindOf = p =>
{
    try
    {
        var definition = p.Definition;
        if (definition == null) return "";
        var getDataType = definition.GetType().GetMethod("GetDataType", System.Type.EmptyTypes);
        if (getDataType != null)
        {
            var spec = getDataType.Invoke(definition, null);
            var typeIdProperty = spec == null ? null : spec.GetType().GetProperty("TypeId");
            var typeId = typeIdProperty == null ? null : typeIdProperty.GetValue(spec, null) as string;
            return typeId ?? "";
        }
        var parameterType = definition.GetType().GetProperty("ParameterType");
        var kind = parameterType == null ? null : parameterType.GetValue(definition, null);
        return kind == null ? "" : kind.ToString();
    }
    catch (Exception) { return ""; }
};

Func<Parameter, bool> isColour = p =>
{
    if (p == null || p.StorageType != StorageType.Integer) return false;
    try
    {
        var definition = p.Definition as InternalDefinition;
        if (definition != null && definition.BuiltInParameter != BuiltInParameter.INVALID
            && colourBuiltIns.Contains(definition.BuiltInParameter.ToString()))
            return true;
    }
    catch (Exception) { }
    var kindSaid = kindOf(p).ToLowerInvariant();
    return kindSaid.Contains("color") && !kindSaid.Contains("temperature");
};

// ---- RUN WITHOUT REVIT: begin (tests/test_write_colour_parameter.py compiles
// the text between these markers, as it is, with no Revit type in it.)
//
// The whole number Revit keeps for a colour written as text, or null and why.
Func<string, Tuple<int?, string>> colourOf = text =>
{
    var given = (text ?? "").Trim();
    var lower = given.ToLowerInvariant();
    Func<string, string> notAColour = why => "'" + given + "' is not a colour - " + why + ". Give R,G,B from 0 to "
        + "255 (21,81,153), RGB 21-81-153 as Properties writes it, #RRGGBB (#155199), or Revit's whole number for "
        + "it, 0 to 16777215";
    if (given.Length == 0) return Tuple.Create((int?)null, notAColour("it is empty"));

    long whole;
    if (System.Text.RegularExpressions.Regex.IsMatch(given, @"^[+-]?\d+$"))
    {
        if (!long.TryParse(given, System.Globalization.NumberStyles.Integer,
                System.Globalization.CultureInfo.InvariantCulture, out whole) || whole < 0 || whole > 16777215)
            return Tuple.Create((int?)null, notAColour("as Revit's whole number it must be 0 to 16777215"));
        return Tuple.Create((int?)(int)whole, (string)null);
    }

    int[] channels = null;
    if (lower.StartsWith("#"))
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(lower, "^#[0-9a-f]{6}$"))
            return Tuple.Create((int?)null, notAColour("a # colour is six hex digits, #RRGGBB"));
        channels = new[] { Convert.ToInt32(lower.Substring(1, 2), 16), Convert.ToInt32(lower.Substring(3, 2), 16),
            Convert.ToInt32(lower.Substring(5, 2), 16) };
    }
    else
    {
        var body = lower.StartsWith("rgb") ? lower.Substring(3) : lower;
        body = body.Trim().TrimStart('(').TrimEnd(')');
        // THE DASH SEPARATES ONLY IN ONE WORD, "21-81-153" as Properties writes
        // it. Elsewhere commas, spaces, slashes or semicolons separate, and a
        // minus sign stays with its number, so "-1,0,0" and "21,-81,153" are
        // refused - never read as 1,0,0 and 21,81,153.
        var bits = body.Split(new[] { ',', ' ', '/', ';', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        if (bits.Length == 1) bits = bits[0].Split('-');
        if (bits.Length != 3)
            return Tuple.Create((int?)null, notAColour("it is not three numbers"));
        channels = new int[3];
        for (var i = 0; i < 3; i++)
        {
            if (System.Text.RegularExpressions.Regex.IsMatch(bits[i], @"^-\d+$"))
                return Tuple.Create((int?)null, notAColour("'" + bits[i] + "' is below 0, and each of red, green "
                    + "and blue is 0 to 255"));
            if (!System.Text.RegularExpressions.Regex.IsMatch(bits[i], @"^\d+$")
                || !int.TryParse(bits[i], System.Globalization.NumberStyles.Integer,
                    System.Globalization.CultureInfo.InvariantCulture, out channels[i]))
                return Tuple.Create((int?)null, notAColour("'" + bits[i] + "' is not a whole number"));
        }
    }
    var names = new[] { "red", "green", "blue" };
    for (var i = 0; i < 3; i++)
        if (channels[i] < 0 || channels[i] > 255)
            return Tuple.Create((int?)null, notAColour("its " + names[i] + " is " + channels[i] + ", and each of red, "
                + "green and blue is 0 to 255"));
    return Tuple.Create((int?)(channels[0] + channels[1] * 256 + channels[2] * 65536), (string)null);
};

// Revit's whole number for a colour, said as R,G,B.
Func<int, string> rgbOf = number =>
    (number & 255) + "," + ((number >> 8) & 255) + "," + ((number >> 16) & 255);
// ---- RUN WITHOUT REVIT: end

// Version 10: what the colour was, read back, by element - and what Revit
// read the parameter's kind as, once.
var colourWritten = new List<ElementId>();
string colourKind = null;

// ===========================================================================
// AN ELEMENT REFERENCE TAKES A NAME (FRAGMENT-ISSUES 5b-1259).
// ===========================================================================
//
// A parameter that holds another element - a Material, a Level, a type - was
// refused or handed to SetValueString, which takes no name: on Revit 2020 a
// column type's Material was refused 'ABC_Material_Teak_Wood' that way, and a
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

// VERSION 8 (row 5b-1827): A KEY PARAMETER - the one a key schedule of the
// element's category is keyed on, by the parameter's name. Its schedule's name
// and every row's Key Name and id, or null when the parameter is no key. Rows
// are the elements the key schedule view owns, as ADD_KEY_SCHEDULE_ROWS reads
// them. Read once per parameter name and category.
var keyCache = new Dictionary<string, Tuple<string, List<Tuple<string, ElementId>>>>();
Func<Parameter, Tuple<string, List<Tuple<string, ElementId>>>> keyRowsFor = p =>
{
    string name;
    ElementId categoryOf = null;
    try
    {
        name = p.Definition == null ? "" : p.Definition.Name;
        var owner = p.Element;
        if (owner != null && owner.Category != null) categoryOf = owner.Category.Id;
    }
    catch (Exception) { return null; }
    if (string.IsNullOrEmpty(name)) return null;

    var cacheKey = name + "|" + (categoryOf == null ? "" : categoryOf.ToString());
    Tuple<string, List<Tuple<string, ElementId>>> found;
    if (keyCache.TryGetValue(cacheKey, out found)) return found;
    found = null;
    foreach (ViewSchedule schedule in new FilteredElementCollector(doc).OfClass(typeof(ViewSchedule)))
    {
        try
        {
            if (schedule.IsTemplate || !schedule.Definition.IsKeySchedule) continue;
            if (schedule.KeyScheduleParameterName != name) continue;
            if (categoryOf != null && !categoryOf.Equals(schedule.Definition.CategoryId)) continue;
            var rows = new List<Tuple<string, ElementId>>();
            foreach (var row in new FilteredElementCollector(doc, schedule.Id).WhereElementIsNotElementType())
            {
                var called = "";
                try { called = row.Name ?? ""; } catch (Exception) { called = ""; }
                rows.Add(Tuple.Create(called, row.Id));
            }
            found = Tuple.Create(schedule.Name, rows);
            break;
        }
        catch (Exception) { continue; }
    }
    keyCache[cacheKey] = found;
    return found;
};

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
    // A value left out by mistake must not empty what the parameter holds.
    if (said.Length == 0)
        return Tuple.Create((ElementId)null, "no value was given, and a blank does not empty it. Type None to empty it, or use clear");

    // VERSION 8: A KEY PARAMETER takes the Key Name of a row of its own key
    // schedule - the words Properties shows for it. Found first, because a
    // key row is none of the three kinds below.
    var key = keyRowsFor(p);
    if (key != null)
    {
        var keyHits = key.Item2.Where(k => k.Item1 == said).ToList();
        if (keyHits.Count == 1) return Tuple.Create(keyHits[0].Item2, (string)null);
        if (keyHits.Count == 0 && said.ToLowerInvariant() != "<by category>"
            && Array.IndexOf(emptyWords, said.ToLowerInvariant()) >= 0)
            return Tuple.Create(ElementId.InvalidElementId, (string)null);
        if (keyHits.Count == 0)
            return Tuple.Create((ElementId)null, "no key in the key schedule '" + key.Item1 + "' is called '" + said
                + "' - its keys are " + (key.Item2.Count == 0 ? "none"
                    : string.Join(", ", key.Item2.Take(12).Select(k => "'" + k.Item1 + "'").ToArray())
                      + (key.Item2.Count > 12 ? " and " + (key.Item2.Count - 12) + " more" : ""))
                + ". Key names are matched exactly");
        return Tuple.Create((ElementId)null, keyHits.Count + " keys in '" + key.Item1 + "' are called '" + said
            + "' - which one is meant would be a guess");
    }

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

// ===========================================================================
// A LIST PARAMETER BY THE WORDS PROPERTIES SHOWS (version 8, row 5b-1827).
// ===========================================================================
//
// A wall's Location Line, its Function, a beam's justification: Revit keeps
// each as a WHOLE NUMBER and shows a word for it - "Finish Face: Exterior" is
// 2. SetValueString takes neither the word nor the number for it (measured,
// row 5b-1827), and Revit's API has no call that lists a parameter's choices.
// So the choices are READ FROM THE PARAMETER ITSELF, once per parameter kind:
// each whole number from 0 to 63 is set in turn, kept only where Revit then
// HOLDS that number and shows a word for it - all inside a SubTransaction that
// is ROLLED BACK (version 12, row 5b-2438), so the parameter holds again what it
// held before anything else is done, and what Revit posted about a choice
// nobody asked for should go with it. THAT LAST PART IS NOT MEASURED: whether a
// rolled-back step drops a posted failure is Revit's, and Group UK says to look.
// Then only the choice asked for is set, in the job's one transaction, and if
// Revit refuses that one the reply is Revit's own words about it.
//
// ONLY A PARAMETER THAT SHOWS WORDS is read this way - one whose shown text is
// not its number. A plain whole number that did not parse is refused as that,
// and nothing is set. The words are matched ignoring case, then ignoring
// spaces and punctuation - "finish face exterior" is "Finish Face: Exterior" -
// and only where exactly ONE choice matches (D-54 s3). A number is not taken
// for a choice: the owner's answer on issue #919 was the words Properties
// shows. A word no choice has is refused with every choice named.
//
// The number chosen goes into `pending` like any other number, and after the
// one regeneration `AsInteger` must equal it before it counts as written.
Func<Parameter, string, Tuple<int?, string>> listChoice = null;
((Action)(() =>
{
    var seen = new Dictionary<string, List<Tuple<int, string>>>();
    Func<string, string> plain = t => new string((t ?? "").Where(char.IsLetterOrDigit)
        .Select(char.ToLowerInvariant).ToArray());
    listChoice = (p, text) =>
    {
        var askedWords = (text ?? "").Trim();
        string shown;
        int held;
        try { shown = p.AsValueString(); held = p.AsInteger(); }
        catch (Exception) { shown = null; held = 0; }
        int shownNumber;
        if (string.IsNullOrEmpty(shown) || int.TryParse(shown.Trim(), System.Globalization.NumberStyles.Integer,
                System.Globalization.CultureInfo.InvariantCulture, out shownNumber))
        {
            // VERSION 10 (row 5b-2314): said only when it is TRUE. Version 8
            // said "'255' is not a whole number" of 255 - SetValueString had
            // refused it, and this sentence assumed why. Only the WORDING looks
            // at whether it is written as a whole number - nothing is parsed,
            // so a number is still never taken for a choice (issue #919).
            if (System.Text.RegularExpressions.Regex.IsMatch(askedWords, @"^[+-]?\d+$"))
                return Tuple.Create((int?)null, "Revit would not take the whole number '" + askedWords + "' for '"
                    + parameterName + "' - it holds a whole number, but not every one is allowed, and Revit "
                    + "gave no reason (Revit reads its kind as '" + kindOf(p) + "')");
            return Tuple.Create((int?)null, "'" + askedWords + "' is not a whole number, and '" + parameterName
                + "' holds a whole number");
        }

        var definition = p.Definition as InternalDefinition;
        var builtInHere = definition == null ? BuiltInParameter.INVALID : definition.BuiltInParameter;
        var kindKey = builtInHere != BuiltInParameter.INVALID ? builtInHere.ToString()
            : (p.Definition == null ? "" : p.Definition.Name) + "|"
              + (p.Element == null || p.Element.Category == null ? "" : p.Element.Category.Id.ToString());

        List<Tuple<int, string>> choices;
        if (!seen.TryGetValue(kindKey, out choices))
        {
            choices = new List<Tuple<int, string>>();
            // VERSION 12 (row 5b-2438): in a step of their own that is ROLLED
            // BACK, never committed. Setting a choice this element may not have
            // posts a Revit failure, and the failure stayed after the value was
            // put back - so an ordinary wall's Cross-Section could be set to
            // nothing at all, the whole job failing over 'Tapered', which
            // nobody asked for.
            bool back;
            using (var reading = new SubTransaction(doc))
            {
                bool opened;
                try { opened = reading.Start() == TransactionStatus.Started; }
                catch (Exception) { opened = false; }
                // Nothing was set yet, so there is nothing to put back.
                if (!opened)
                    return Tuple.Create((int?)null, "Revit would not start the step in which the choices of '"
                        + parameterName + "' are read, so '" + askedWords + "' could not be matched to one");
                for (var n = 0; n <= 63; n++)
                {
                    bool took;
                    try { took = p.Set(n) && p.AsInteger() == n; }
                    catch (Exception) { took = false; }
                    if (!took) continue;
                    string word;
                    try { word = p.AsValueString(); }
                    catch (Exception) { word = null; }
                    if (string.IsNullOrEmpty(word) || word.Trim() == n.ToString(System.Globalization.CultureInfo.InvariantCulture))
                        continue;
                    choices.Add(Tuple.Create(n, word.Trim()));
                }
                try { back = reading.RollBack() == TransactionStatus.RolledBack; }
                catch (Exception) { back = false; }
            }
            // Read again, not believed: it must hold what it held.
            try { back = back && p.AsInteger() == held; }
            catch (Exception) { back = false; }
            if (!back)
                return Tuple.Create((int?)null, "'" + parameterName + "' could not be put back to '" + shown
                    + "' after its choices were read - press Discard in Revit to take it back");
            seen[kindKey] = choices;
        }

        if (choices.Count == 0)
            return Tuple.Create((int?)null, "Revit showed no choices Heron could read for '" + parameterName
                + "', so '" + askedWords + "' could not be matched to one");

        var hits = choices.Where(c => string.Equals(c.Item2, askedWords, StringComparison.OrdinalIgnoreCase)).ToList();
        if (hits.Count == 0 && plain(askedWords).Length > 0)
            hits = choices.Where(c => plain(c.Item2) == plain(askedWords)).ToList();
        var numbers = hits.Select(c => c.Item1).Distinct().ToList();
        if (numbers.Count == 1) return Tuple.Create((int?)numbers[0], (string)null);

        var named = string.Join(", ", choices.Select(c => "'" + c.Item2 + "'").Distinct().ToArray());
        if (numbers.Count == 0)
            return Tuple.Create((int?)null, "'" + askedWords + "' is not one of the choices Revit shows for '"
                + parameterName + "': " + named + " - give one as Properties shows it");
        return Tuple.Create((int?)null, "'" + askedWords + "' matches " + numbers.Count + " of the choices Revit shows for '"
            + parameterName + "' (" + named + ") - which one is meant would be a guess");
    };
}))();

// What the text means for a tick box: 1, 0, or null for "not a Yes/No word".
var tickedWords = new[] { "yes", "true", "on", "1", "ticked" };
var untickedWords = new[] { "no", "false", "off", "0", "unticked" };
var said = (value ?? "").Trim().ToLowerInvariant();
int? tickAsked = tickedWords.Contains(said) ? 1
    : untickedWords.Contains(said) ? 0
    : (int?)null;
var notAYesNoWord = 0;

// Integer parameters report through AsInteger and read 0 from AsDouble, so the
// read has to branch. It is written once and used on both sides of the
// regeneration, so the two comparisons cannot drift apart.
Func<Parameter, double> numericValue = p =>
    p.StorageType == StorageType.Integer ? (double)p.AsInteger() : p.AsDouble();

// Accepted by the set, and therefore NOT YET BELIEVED. Parallel lists rather
// than a carried Parameter, because the parameter is looked up again after the
// regeneration rather than held across it.
var pending = new List<Element>();
var asked = new List<double>();
// VERSION 13 (row 5b-2957): what Revit showed for a number right after the set,
// by its place in `asked` - the value asked for, at the precision this model
// shows. Measured on Revit 2024: "150 L/s" on a diffuser's flow was written
// right, came back off by less than the display shows, and was called snapped.
var shownWhenSet = new Dictionary<int, string>();

// VERSION 14 (2026-12-28, row 5b-3155) - THE NUMBER TYPED DECIDES, NOT WHAT THE
// PARAMETER READ STRAIGHT AFTER THE SET. A diffuser's flow does not show the new
// value before the regeneration, so version 13 compared 150 with the number that
// was there before and still called it snapped. The typed text is now read by
// Revit itself, in the parameter's own unit, and that number is compared with the
// one held. Where Revit reads no number from the text, version 13's way stands.
//
// Found by name on the running Revit, as `isYesNo` does: 2020 takes a unit type,
// 2022 and later a spec, and 2021 has both.
var unitWords = typeof(Document).Assembly.GetType(typeof(Document).Namespace + ".UnitFormatUtils");
Func<Parameter, object> unitKind = p =>
{
    var kindOf = p.Definition.GetType().GetMethod("GetDataType", System.Type.EmptyTypes);
    if (kindOf != null) return kindOf.Invoke(p.Definition, null);
    var older = p.Definition.GetType().GetProperty("UnitType");
    return older == null ? null : older.GetValue(p.Definition, null);
};
Func<string, object, System.Reflection.MethodInfo> unitCall = (name, kind) => unitWords.GetMethods()
    .Where(m => m.Name == name && m.GetParameters().Length >= 4 && m.GetParameters()[1].ParameterType.IsInstanceOfType(kind)
        && (name == "TryParse" ? m.GetParameters().Length == 4
            : m.GetParameters().Skip(3).All(a => a.ParameterType == typeof(bool))))
    .FirstOrDefault();

// What was typed, as the number Revit reads it as; null where it reads none.
Func<Parameter, double?> typedNumber = p =>
{
    if (unitWords == null || p.StorageType != StorageType.Double) return null;
    try
    {
        var kind = unitKind(p);
        var parse = kind == null ? null : unitCall("TryParse", kind);
        if (parse == null) return null;
        var given = new object[] { doc.GetType().GetMethod("GetUnits").Invoke(doc, null), kind, value, 0.0 };
        if (!(bool)parse.Invoke(null, given)) return null;
        var number = (double)given[3];
        return double.IsNaN(number) || double.IsInfinity(number) ? (double?)null : number;
    }
    catch (Exception) { return null; }
};

// A number of this parameter's kind as the project shows it; null when not read.
Func<Parameter, double, string> shownNumber = (p, number) =>
{
    try
    {
        var kind = unitKind(p);
        var format = unitCall("Format", kind);
        var given = new List<object> { doc.GetType().GetMethod("GetUnits").Invoke(doc, null), kind, number };
        while (given.Count < format.GetParameters().Length) given.Add(false);
        return (string)format.Invoke(null, given.ToArray());
    }
    catch (Exception) { return null; }
};

// Version 5: an element reference set by name, and the id it was set to -
// believed, like a number, only after the one regeneration.
var pendingReference = new List<Element>();
var askedReference = new List<ElementId>();

// VERSION 9 (row 5b-2186): TEXT IS BELIEVED AFTER THE REGENERATION TOO.
// Version 8 read text back straight after the set, on the same Parameter
// handle, on the reasoning that nothing in a regeneration changes text.
// Measured 2026-12-07 on Revit 2020 (run wf-20261207-082205-0053-4ce3): the
// text "60" written to 'UNIT' on 5 title blocks came back `written 0` with all
// 5 in `snapped` - and READ_ELEMENT_TABLE, read afterwards, showed all 5
// holding 60. The write was right and the reply was wrong. What that early
// read returned was not printed, so WHY it differed is not known from here;
// what is known is that the early read on the old handle was the one witness
// that disagreed with the model. So text now waits for the one regeneration
// like every other value, is looked up again from the element fetched by its
// id, and a value that still differs is named in `findings` with what Revit
// holds - so a `snapped` line can be read, not only counted.
var pendingText = new List<ElementId>();

var writeOnce = new HashSet<ElementId>();   // version 11: a repeat is passed over

foreach (var element in elements)
{
    // Version 6, REMOVE_PARAMETER_VALUE's rule: an element deleted since it was
    // found is counted and passed over, and the rest of the batch completes.
    if (element == null || !element.IsValidObject) { notThere++; continue; }
    if (!writeOnce.Add(element.Id)) continue;
    if (clearAndValue) { refused.Add(element.Id); continue; }

    // TWO PARAMETERS CAN ANSWER TO ONE NAME, AND THEN A WRITE BY NAME IS A COIN
    // TOSS. A shared or project parameter can be bound beside a built-in one of
    // the same name, and a curtain wall type carries its grid and mullion
    // settings twice, once for each direction. LookupParameter then returns "the
    // first one encountered", which Autodesk's own reference says "is determined
    // at random" - and the read-back below looks the name up the same way, so it
    // would confirm whichever one was written. D-54 s3: a name that matches twice
    // is refused, never chosen from. FRAGMENT-ISSUES 5b-203. What counts as two
    // is `calledAs`' to say.
    if (calledAs(element, parameterName).Count > 1)
    {
        ambiguous.Add(element.Id);
        // VERSION 7: say how each can be named, so the refusal is a way out.
        noteClash(element);
        continue;
    }

    var parameter = parameterOn(element);

    if (clear)
    {
        if (parameter == null)
        {
            // On the TYPE rather than the instance - a different, wider act.
            Element elementType = null;
            try { elementType = doc.GetElement(element.GetTypeId()); } catch { elementType = null; }
            if (elementType != null && (parameterOn(elementType) != null || calledAs(elementType, parameterName).Count > 1))
            {
                clearOnType++;
                refused.Add(element.Id);
            }
            else absent.Add(element.Id);
            continue;
        }
        if (parameter.IsReadOnly) { readOnly.Add(element.Id); noteTemplate(element, parameter); continue; }

        bool emptyNow = !parameter.HasValue
            || (parameter.StorageType == StorageType.String && string.IsNullOrEmpty(parameter.AsString()));
        if (emptyNow) { alreadyEmpty.Add(element.Id); continue; }

        var done = false;
        string why = null;
        try { parameter.ClearValue(); done = true; }
        catch (Exception ex) { why = ex.Message; }
        if (!done && parameter.StorageType == StorageType.String)
        {
            try { done = parameter.Set(string.Empty); }
            catch (Exception ex) { why = ex.Message; }
        }
        if (!done)
        {
            refused.Add(element.Id);
            clearRefusals.Add(string.Format("{0} (id {1}): {2}", element.Name, element.Id,
                why ?? "Revit would not clear it"));
            continue;
        }

        // READ BACK. A clear that threw nothing is not evidence it took.
        var emptyAfter = false;
        try
        {
            emptyAfter = !parameter.HasValue
                || (parameter.StorageType == StorageType.String && string.IsNullOrEmpty(parameter.AsString()));
        }
        catch { emptyAfter = false; }
        if (emptyAfter) cleared++;
        else unverified.Add(element.Id);
        continue;
    }

    if (parameter == null)
    {
        // ABSENT IS A FAMILY QUESTION, NOT A TYPING ONE. The parameter does not
        // exist on this element at all, so no value would have helped. Kept
        // apart from read-only for that reason - they need different answers.
        absent.Add(element.Id);
        // VERSION 8: said apart when the TYPE carries it - a different, wider
        // write, made by handing in the types.
        Element typeOfThis = null;
        try { typeOfThis = doc.GetElement(element.GetTypeId()); }
        catch (Exception) { typeOfThis = null; }
        if (typeOfThis != null && (parameterOn(typeOfThis) != null || calledAs(typeOfThis, parameterName).Count > 1)) absentOnType++;
        continue;
    }

    if (parameter.IsReadOnly)
    {
        readOnly.Add(element.Id);
        noteTemplate(element, parameter);
        continue;
    }

    if (isYesNo(parameter))
    {
        if (tickAsked == null)
        {
            refused.Add(element.Id);
            notAYesNoWord++;
            continue;
        }

        if (parameter.HasValue && parameter.AsInteger() == tickAsked.Value)
        {
            alreadyThat.Add(element.Id);
            continue;
        }

        if (!parameter.Set(tickAsked.Value))
        {
            refuse(element.Id, "Revit would not tick or untick '" + parameterName + "' on it");
            continue;
        }

        // Believed only after the regeneration, like every other number here.
        pending.Add(element);
        asked.Add(tickAsked.Value);
        continue;
    }

    // VERSION 10 (row 5b-2314): A COLOUR, by R,G,B, RGB r-g-b, #RRGGBB or
    // Revit's whole number - see "A COLOUR IS A WHOLE NUMBER" above.
    if (isColour(parameter))
    {
        if (colourKind == null) colourKind = kindOf(parameter);
        var colour = colourOf(value);
        if (!colour.Item1.HasValue)
        {
            refuse(element.Id, colour.Item2);
            continue;
        }
        bool tookColour;
        try { tookColour = parameter.Set(colour.Item1.Value); }
        catch (Exception) { tookColour = false; }
        if (!tookColour)
        {
            refuse(element.Id, "Revit would not take the colour " + rgbOf(colour.Item1.Value) + " for '"
                + parameterName + "' on it");
            continue;
        }
        // Believed only after the regeneration, like every other number here.
        pending.Add(element);
        asked.Add(colour.Item1.Value);
        colourWritten.Add(element.Id);
        continue;
    }

    var ok = false;
    var numeric = false;

    switch (parameter.StorageType)
    {
        case StorageType.String:
            ok = parameter.Set(value);
            break;

        case StorageType.Integer:
        case StorageType.Double:
            // Units belong to the document, not to this code. See the note above.
            ok = parameter.SetValueString(value);
            numeric = true;
            if (!ok && parameter.StorageType == StorageType.Integer)
            {
                // VERSION 8: a list parameter by the words Properties shows.
                var choice = listChoice(parameter, value);
                if (!choice.Item1.HasValue)
                {
                    refuse(element.Id, choice.Item2);
                    continue;
                }
                bool tookChoice;
                try { tookChoice = parameter.Set(choice.Item1.Value); }
                catch (Exception) { tookChoice = false; }
                if (!tookChoice)
                {
                    refuse(element.Id, "Revit would not take '" + value + "' for '" + parameterName + "' on it");
                    continue;
                }
                pending.Add(element);
                asked.Add(choice.Item1.Value);
                continue;
            }
            break;

        case StorageType.ElementId:
            // Version 5: a name, resolved exactly, or refused with the reason.
            var named = referenceByName(parameter, value);
            var setRef = false;
            if (named.Item1 != null)
            {
                try { setRef = parameter.Set(named.Item1); }
                catch (Exception) { setRef = false; }
            }
            if (!setRef)
            {
                refused.Add(element.Id);
                var line = "'" + value + "' was not written to '" + parameterName + "': "
                    + (named.Item2 ?? "Revit would not take it there");
                if (!findings.Contains(line)) findings.Add(line);
                continue;
            }
            pendingReference.Add(element);
            askedReference.Add(named.Item1);
            continue;

        default:
            // None. Refused by name rather than attempted.
            refuse(element.Id, "'" + parameterName + "' holds no value a card can write");
            continue;
    }

    if (!ok)
    {
        refuse(element.Id, numeric
            ? "Revit would not read '" + value + "' as a value for '" + parameterName + "' - a number in this "
              + "model's units, with its unit if needed (for example '300' or '300 mm')"
            : "Revit would not take the text '" + value + "' for '" + parameterName + "'");
        continue;
    }

    if (!numeric)
    {
        // Version 9: believed after the one regeneration, not on this handle
        // now (row 5b-2186 - see `pendingText`).
        pendingText.Add(element.Id);
        continue;
    }

    // Read BEFORE the regeneration: this is what Revit parsed the text as, and
    // it is the only moment it is available.
    pending.Add(element);
    asked.Add(numericValue(parameter));
    if (parameter.StorageType == StorageType.Double)
    {
        try { shownWhenSet[asked.Count - 1] = parameter.AsValueString(); }
        catch (Exception) { }
    }
}

// What Revit holds after the regeneration, for a `snapped` line: by element
// id, the text Properties shows. Read once per element, never throws.
var heldInstead = new List<string>();
Action<Parameter> noteHeld = p =>
{
    string shown = null;
    try
    {
        // Version 10: a colour is said as R,G,B - Properties shows it as a swatch.
        shown = p.StorageType == StorageType.String ? p.AsString()
            : isColour(p) ? rgbOf(p.AsInteger())
            : p.AsValueString();
    }
    catch (Exception) { shown = null; }
    heldInstead.Add(shown ?? "(empty)");
};

// Counted as written because it shows the same, though the number underneath is
// more than one part in a thousand away. Said, never hidden.
var hiddenByDisplay = 0;

// Version 9: the element fetched again by its id after the regeneration, so a
// managed handle Revit left stale is never the one asked (row 5b-2186).
Func<ElementId, Parameter> readBack = id =>
{
    Element again = null;
    try { again = doc.GetElement(id); } catch (Exception) { again = null; }
    if (again == null || !again.IsValidObject) return null;
    try { return parameterOn(again); } catch (Exception) { return null; }
};

if (pending.Count > 0 || pendingReference.Count > 0 || pendingText.Count > 0)
{
    doc.Regenerate();

    // Version 9: text, read back from the element fetched again by its id.
    foreach (var id in pendingText)
    {
        var parameter = readBack(id);
        if (parameter == null) { unverified.Add(id); continue; }
        string holds = null;
        try { holds = parameter.AsString(); } catch (Exception) { holds = null; }
        if (holds == value) written++;
        else { snapped.Add(id); noteHeld(parameter); }
    }

    // Version 5: the id Revit holds now must be the one the name resolved to.
    for (var i = 0; i < pendingReference.Count; i++)
    {
        var parameter = readBack(pendingReference[i].Id);
        if (parameter == null) unverified.Add(pendingReference[i].Id);
        else if (askedReference[i].Equals(parameter.AsElementId())) written++;
        else { snapped.Add(pendingReference[i].Id); noteHeld(parameter); }
    }

    for (var i = 0; i < pending.Count; i++)
    {
        var parameter = readBack(pending[i].Id);

        if (parameter == null)
        {
            unverified.Add(pending[i].Id);
            continue;
        }

        var stored = numericValue(parameter);
        var want = asked[i];

        // VERSION 14 (row 5b-3155): the typed number decides wherever Revit reads one.
        var typed = typedNumber(parameter);
        if (typed.HasValue)
        {
            var off = Math.Abs(stored - typed.Value);
            var same = off <= Math.Abs(typed.Value) * 1e-6 + 1e-12;
            if (!same)
            {
                var shownTyped = shownNumber(parameter, typed.Value);
                same = !string.IsNullOrEmpty(shownTyped) && shownTyped == shownNumber(parameter, stored);
                if (same && off > Math.Abs(typed.Value) * 1e-3) hiddenByDisplay++;
            }
            if (same) written++;
            else { snapped.Add(pending[i].Id); noteHeld(parameter); }
            continue;
        }

        // Both sides came from the same API in the same internal units. A whole
        // number must be the same one. A measured number is the same when it is
        // equal but for floating point, or when Revit shows it exactly as it
        // showed it right after the set (version 13, row 5b-2957) - THE VALUE
        // decides, never how the value typed was written. A size Revit moved to
        // another in its list shows another number, and is `snapped`.
        var gap = Math.Abs(stored - want);
        var measured = parameter.StorageType == StorageType.Double;
        var sameNumber = gap <= Math.Abs(want) * (measured ? 1e-6 : 1e-9) + 1e-12;
        string shownThen;
        if (!sameNumber && measured && shownWhenSet.TryGetValue(i, out shownThen) && !string.IsNullOrEmpty(shownThen))
        {
            string shownNow = null;
            try { shownNow = parameter.AsValueString(); } catch (Exception) { }
            sameNumber = shownNow == shownThen;
            if (sameNumber && gap > Math.Abs(want) * 1e-3) hiddenByDisplay++;
        }
        if (sameNumber) written++;
        else { snapped.Add(pending[i].Id); noteHeld(parameter); }
    }
}

// VERSION 10 (row 5b-2314): a colour written is said back as R,G,B, read off
// the element fetched again after the regeneration - with what Revit reads the
// parameter's kind as, so a live run shows which kind a colour is.
if (colourWritten.Count > 0)
{
    var heldColours = new List<string>();
    foreach (var id in colourWritten)
    {
        if (snapped.Contains(id) || unverified.Contains(id)) continue;
        var parameter = readBack(id);
        if (parameter == null) continue;
        try { heldColours.Add(rgbOf(parameter.AsInteger()) + " (Revit's number " + parameter.AsInteger() + ")"); }
        catch (Exception) { }
    }
    foreach (var held in heldColours.GroupBy(h => h))
        findings.Add(string.Format("'{0}' is a colour: {1} element(s) now hold {2}, read back after Revit "
            + "regenerated (asked '{3}'). Revit reads its kind as '{4}'", parameterName, held.Count(), held.Key,
            value, string.IsNullOrEmpty(colourKind) ? "(nothing)" : colourKind));
}

// VERSION 9 (row 5b-2186): a `snapped` element says what Revit holds instead,
// one line per value with how many - the set took, the read-back after the
// regeneration found something else.
foreach (var held in heldInstead.GroupBy(h => h).Take(10))
{
    findings.Add(string.Format("written, but Revit holds '{0}' for '{1}' on {2} element(s), not '{3}' - "
        + "they are in `snapped`", held.Key, parameterName, held.Count(), value));
}
if (unverified.Count > 0 && !clear)
{
    findings.Add(string.Format("{0} element(s) took the write but could not be read back after Revit "
        + "regenerated, so they are NOT counted as written - read '{1}' on them to see what they hold",
        unverified.Count, parameterName));
}

if (hiddenByDisplay > 0)
    findings.Add(string.Format("'{0}' shows as asked on {1} element(s), but the number Revit holds under it moved after "
        + "the write by less than the display shows - more decimals in Project Units show it", parameterName, hiddenByDisplay));

// VERSION 13 (row 5b-2952): which element a bare name was taken as.
if (written > 0) findings.AddRange(takenByName);

// VERSION 8 (row 5b-1827): EVERY REFUSAL SAYS WHY - one line per reason.
foreach (var why in refuseOrder)
    findings.Add(string.Format("not written - {0}: {1} element(s)", why, refuseCount[why]));
if (absent.Count > 0)
{
    findings.Add(string.Format("{0} element(s) have no parameter called '{1}', so nothing was written to them. "
        + "A name is matched exactly, as Properties shows it.{2}", absent.Count, parameterName,
        absentOnType > 0 && !clear
            ? string.Format(" {0} of them carry it on their TYPE: hand in the types to write it there - it then "
                + "changes every instance of that type", absentOnType)
            : ""));
}
foreach (var held in heldByTemplate)
{
    findings.Add(string.Format("'{0}' of {1} view(s) is held by their view template {2}, so it cannot be changed on the "
        + "view. Three ways: change it on the template (every view that has it follows), leave '{0}' out of the "
        + "template, or take the template off the view", parameterName, held.Value, held.Key));
}
var lockedElse = readOnly.Count - heldByTemplate.Values.Sum();
if (lockedElse > 0 && !clear)
{
    findings.Add(string.Format("{0} element(s) carry '{1}' as READ-ONLY - Revit works it out or locks it - so "
        + "nothing was written to them", lockedElse, parameterName));
}

// VERSION 7: two parameters of one name - which, and how to name each.
if (ambiguous.Count > 0)
{
    findings.Add(string.Format("{0} element(s) carry more than one parameter called '{1}', so which one is "
        + "meant would be a guess and nothing on them was touched. Name the one meant: {2}",
        ambiguous.Count, parameterName, clashFinding()));
}
{
    var braces = bracesFinding(absent.Count > 0);
    if (braces != null) findings.Add(braces);
}

if (notAYesNoWord > 0)
{
    findings.Add(string.Format(
        "'{0}' is not a Yes/No value, so {1} element(s) were left as they were. " +
        "'{2}' is a Yes/No parameter: say Yes or No - True/False, On/Off, 1/0 " +
        "and Ticked/Unticked mean the same.",
        value, notAYesNoWord, parameterName));
}

// VERSION 6 - what a clear did, said the way REMOVE_PARAMETER_VALUE said it.
if (notThere > 0)
{
    findings.Add(string.Format("{0} element(s) handed in are no longer in the model - deleted since they "
        + "were found - and were passed over; the rest were done", notThere));
}
if (clear && !clearAndValue)
{
    if (clearOnType > 0)
    {
        findings.Add(string.Format("{0} element(s) carry '{1}' on their TYPE, not on the instance. "
            + "Clearing it there would empty it on every other instance using that type, so it was NOT "
            + "done - hand in the types if that is what you want", clearOnType, parameterName));
    }
    if (lockedElse > 0)
    {
        findings.Add(string.Format("{0} element(s) carry '{1}' as READ-ONLY and it cannot be cleared. "
            + "Area, Volume and Length are computed by Revit", lockedElse, parameterName));
    }
    foreach (var line in clearRefusals.Take(10)) findings.Add("not cleared - " + line);
    if (clearRefusals.Count > 10)
        findings.Add(string.Format("and {0} more not cleared", clearRefusals.Count - 10));
    findings.Add(string.Format("{0} cleared, {1} already empty. An empty field and a zero are different "
        + "things in a schedule - blank means nobody has said, 0 means somebody said none",
        cleared, alreadyEmpty.Count));
}

// VERSION 13 (row 5b-2963): NOTHING AT ALL WAS DONE, AND NOT ONE ELEMENT HELD
// WHAT WAS ASKED: that is a no, and the reply read NOTHING CHANGED because
// `refused` was empty. The ones left out stay in their own lists as well.
if (written + cleared + snapped.Count + unverified.Count + alreadyThat.Count + alreadyEmpty.Count == 0)
    refused.AddRange(ambiguous.Concat(absent).Concat(readOnly).Where(id => !refused.Contains(id)).ToList());
}
