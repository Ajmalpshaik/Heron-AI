// NOT STANDALONE. Assumes `doc`, `uidoc`, `category`, `system`, `forms`,
// `family`, `type` and `links` are in scope; leaves `linkReport`, `changed`,
// `alreadyLinked`, `matched`, `linked`, `notAFamily`, `refused` and `findings`
// behind.
//
// VERSION 3 (2026-11-01): ONE TOOL FOR "ASSOCIATE FAMILY PARAMETER". Three
// cards were merged into this one and are DEPRECATED:
//
//   LINK_FAMILY_FORM_PARAMETER  particular forms and nested copies, named by
//                               the ids the form tools or PLACE_NESTED_FAMILY
//                               gave back, or `selected` - `forms` here
//   LINK_NESTED_TYPE_PARAMETER  a nested family's TYPE parameters, named by
//                               the family and its type - `family` and `type`
//   SET_FAMILY_FORM_MATERIAL    a form's Material linked, or SET to a material
//                               the family holds, or put back to <By Category>
//                               - "Material=Steel", "Material=by category"
//
// The elements are named ONE way per call: a category (with `system`), forms
// by id, or a nested family and type; left out, each binds "none". What each
// card refused first is refused here too: a reporting family parameter cannot
// drive anything; a TYPE parameter of a nested copy belongs to its type and is
// named by family and type; an instance parameter of a nested type is on the
// copy; a void has no material; a name that is both a family parameter and a
// material is not guessed between; a field already linked is unlinked before
// a material is written into it, and the answer says so.
//
// THE CONFLICT, AND THE SAFER RULE KEPT: SET_FAMILY_FORM_MATERIAL read "none"
// as <By Category>; here "none" UNLINKS, as it always has on this card, and
// leaves the value - <By Category> is said "by category". Unlinking changes no
// material; reading "none" as a material change would.
//
// VERSION 4 (2026-11-11, FRAGMENT-ISSUES 5b-1497): A FAMILY'S 2D TOO. Ids
// in `forms` (or `selected`) may now name a DETAIL LINE (DetailCurve - line,
// arc, ellipse or spline), a SYMBOLIC LINE (SymbolicCurve), a FILLED or
// MASKING REGION (FilledRegion) or MODEL TEXT, as well as a form or a nested
// copy - for whatever parameter Revit lets be linked on it, the job asked for
// being a plan arrow's Visible on a Yes/No family parameter. Version 3 refused
// every one of them by name. Nothing else changed: anything that is none of
// these is still refused by name, every check runs as it did, and every link
// is read back with GetAssociatedFamilyParameter as before. The Properties
// palette's own words now name these kinds in the answer ("Symbolic Line id
// N") where version 3 said their Revit category.
//
// VERSION 5 (2026-11-20, FRAGMENT-ISSUES row 177, issue #944): A FORM'S
// EXTRUSION START AND END SAY WHICH WAY THEY RUN. LINK_FAMILY_FORM_PARAMETER
// was merged into this card, and linking a form's Extrusion Start or
// Extrusion End associates Revit's RAW value, which runs along the form's
// SKETCH PLANE's normal - not along the model axis CREATE_FAMILY_EXTRUSION
// takes its start and end on. Found 2026-10-04, Revit 2024: on `Port Right`,
// whose sketch plane faces -X, +1 at build is raw -1, so a linked +1 put a
// thin cap on the other side and a connector made on it pointed into the
// valve. So for every extrusion whose Extrusion Start or End is in the call
// (EXTRUSION_START_PARAM, EXTRUSION_END_PARAM, by Revit's ids), `linkReport`
// now says which way its sketch plane faces in model terms - "Extrusion End
// runs along -X here: its sketch plane, on "Port Right", faces -X, so a
// positive value goes left" - and, after the links and the regenerate, where
// the form reaches along that axis, read back off its geometry: "the form
// now runs X 48 to 49 mm". Every other path is version 4's, unchanged.
//
// VERSION 6 (2026-11-22): A REFERENCE POINT TOO. The folded pattern-panel
// tip: PLACE_ADAPTIVE_POINTS version 2 pushes a reference point off another
// point's plane ("on point 7 normal 300"), and that distance is the point's
// Offset (BuiltInParameter.POINT_ELEMENT_OFFSET, "Offset" in Properties) -
// which the modeller then links to a Length family parameter such as "Tip
// Depth" with the Associate Family Parameter button on the point's Offset
// row. Ids in `forms` (or `selected`) may now name a REFERENCE POINT
// (ReferencePoint), which version 5 refused by name. It is linked by the
// Properties name, "Offset", like any other parameter: every check runs as it
// did - the same kind on both sides (a Yes/No cannot drive a Length),
// CanElementParameterBeAssociated, read back before and after, all or
// nothing. A free point, hosted on nothing, has no Offset, and is refused as
// any element lacking the parameter named is. The answer names it as the
// Properties palette does, "Reference Point id N" - and so does a by-category
// inventory, where version 5 printed its Revit category. Nothing else changed.
//
// VERSION 7 (2026-11-24, FRAGMENT-ISSUES row 5b-2013): A PLAIN ELEMENT ID
// IN `forms`. Version 6 read every id with Document.GetElement(string), which
// knows unique ids only, so the number every read tool prints for an element
// - "ELEMENT id 9659268" from REPORT_PARAMETER_INVENTORY, measured in Revit
// 2020 on a nested fan copy - was refused as naming nothing, and only its
// unique id linked it. Now an id of digits alone is read as that element id,
// built as a 64-bit ElementId from Revit 2024 on and 32-bit before; anything
// else is a unique id, as before. An id that names nothing is still refused,
// and the refusal says both kinds are taken. Nothing else changed.
//
// VERSION 8 (2026-12-18, FRAGMENT-ISSUES row 5b-2262): ONE READ-ONLY TARGET
// NO LONGER BLOCKS THE REST. Measured 2026-12-13, Revit 2024, a family with
// two Supply Air duct connectors: category "Duct Connector", system "Supply
// Air", "Pressure Drop=Pressure_Drop" was refused whole because the outlet's
// Pressure Drop is read-only, and the inlet, which takes the link, got
// nothing - with no way to name one connector, the modeller linked it by hand
// in every family. Now, by a NAMED category only, an element whose parameter
// is there but cannot be linked is LEFT OUT WHOLE (none of its links in the
// call is made) and the rest are linked; linkReport gives it a row saying
// "LEFT OUT" and why, a finding says "NOT ALL LINKED", and `leftOut` counts
// it. When anything else in the call is refused, or nothing would be left to
// link, the call is refused with version 7's sentences, unchanged. Ids in
// `forms` and a nested type still refuse: each was named on purpose. The
// all-or-nothing of what IS linked is as before - a refusal from Revit
// part-way still throws and the whole call is rolled back.
//
// VERSION 9 (2026-12-20): TEXT NOTES AND LABELS BY ID TOO. Found 2026-12-20,
// Revit 2024, a title block family: forms=3009 (a text note, type "2.5mm
// Arial"), links=Visible=Scale_NTS was refused as "none of what this links by
// id", though Revit's own Associate Family Parameter button sits on that
// text's Visible row - a title block's "NTS" shown by a Yes/No. Ids in `forms`
// (or `selected`) may now name any TextElement: a TEXT NOTE (TextNote) or a
// LABEL (a TextElement that is not a TextNote - what a title block's or a
// tag's label is in the API; that this is how Revit hands a label over is
// owed a measurement). The palette's words name them, "Text Note id N" and
// "Label id N" - in a by-category inventory too, where a label printed its
// class name before. Every check is version 8's unchanged: the same kind on
// both sides (a Length cannot drive Visible), CanElementParameterBeAssociated,
// read back before and after, all or nothing. And a refusal for a parameter
// an element has not got no longer ends "What can be linked there: ." with an
// empty list - a text note in a model family has no Visible (Group TN, TN7,
// Revit 2024, 2026-12-20): it says "Nothing on it can be linked to a family
// parameter." Nothing else changed.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16) and does not open one.
//
// THE "ASSOCIATE FAMILY PARAMETER" BUTTON, FOR ELEMENTS ALREADY IN THE FAMILY.
// ADD_FAMILY_CONNECTOR ties the size of a connector it has just made; this
// links or unlinks any parameter Revit lets be linked, on elements that were
// there before the call - a connector's Flow, a solid's Material or Visible.
// Revit decides what can be linked (CanElementParameterBeAssociated), so the
// family's own answer is what is offered, never a list typed here.
//
// THE ELEMENTS ARE NAMED, NEVER GUESSED (D-33). A category is matched to the
// element's Revit category or to what the Properties palette calls it - "Duct
// Connector", "Extrusion", a nested family's name - with case and spaces
// ignored and a plural read as its singular. A system narrows the choice to
// connectors of that system classification. A selector that takes nothing is
// refused with what the family has.
//
// A LINK REVIT WOULD REFUSE IS REFUSED HERE FIRST, BY NAME. Revit's own rule is
// that the two parameters hold the same kind of value - "the parameter types of
// these two input parameter should be same" (RevitAPI.xml) - so a mismatch is
// refused naming both parameters and both kinds before anything changes. The
// kind moved at 2022, Definition.ParameterType before and GetDataType() from,
// so both are reached by reflection; a kind that cannot be read on either side
// is left to Revit to judge rather than refused on a guess.
//
// NOTHING IS CHANGED UNTIL EVERYTHING HAS BEEN CHECKED, so a refusal leaves the
// family as it was. A refusal from Revit part-way THROWS, and the host rolls
// back what came before it: one undo, all or nothing. Its words say the call
// FAILED and is rolled back, never that nothing was kept - the rollback is the
// host's, and whether it held cannot be seen from here (Codex, PR #356).
//
// EVERY LINK IS READ BACK, and one that does not read what was asked THROWS.
// One already as asked is reported "already linked" and not counted - which
// also makes a run with no transaction open a safe way to read the links: it
// changes nothing when nothing needs changing, and when something would, Revit
// refuses and the refusal says how each link stands.

var findings = new List<string>();
var linkReport = "";
var changed = 0;
var alreadyLinked = 0;
var matched = 0;
var notAFamily = false;
string refused = null;
// VERSION 3, from SET_FAMILY_FORM_MATERIAL: true when the call left at least
// one parameter linked to a family parameter, false when it only unlinked or
// set values - "linked rather than set".
var linked = false;

var flags = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static;
var revitAssembly = typeof(Document).Assembly;
var dbNamespace = typeof(Document).Namespace;

Func<string, string> squash = text =>
    new string((text ?? "").ToLowerInvariant().Where(c => char.IsLetterOrDigit(c)).ToArray());

// "SupplyAir" read as "Supply Air", the way a modeller writes it.
Func<string, string> spaced = name =>
{
    var text = new System.Text.StringBuilder();
    for (var i = 0; i < name.Length; i++)
    {
        if (i > 0 && char.IsUpper(name[i]) && !char.IsUpper(name[i - 1])) text.Append(' ');
        text.Append(name[i]);
    }
    return text.ToString();
};

// ONE NAME FOR ANOTHER with case and spaces ignored, and a plural read as its
// singular - "Duct Connectors" is the Duct Connector the palette shows.
Func<string, string, bool> sameWord = (said, label) =>
{
    var a = squash(said);
    var b = squash(label);
    if (a.Length == 0 || b.Length == 0) return false;
    return a == b || a == b + "s" || a + "s" == b;
};

// A SYSTEM IN EITHER ORDER. Revit's list says "Hydronic Supply" where its enum
// says SupplyHydronic, so the same words in another order are the same system.
// And a modeller writes "Fire Protection Wet", the name of Revit's own piping
// system, where the enum says FireProtectWet - so "protection" is read as
// "protect" before either comparison (row 5b-260).
Func<string, string> systemWords = said => (said ?? "").ToLowerInvariant().Replace("protection", "protect");
Func<string, string, bool> sameSystem = (said, enumName) =>
{
    var words = systemWords(said);
    if (squash(words) == squash(enumName)) return true;
    var one = words.Split(new[] { ' ', '-', '_' }, StringSplitOptions.RemoveEmptyEntries)
        .OrderBy(w => w).ToArray();
    var two = spaced(enumName).ToLowerInvariant().Split(' ').Where(w => w.Length > 0).OrderBy(w => w).ToArray();
    return one.Length > 0 && one.SequenceEqual(two);
};

// TWO KINDS ARE THE SAME KIND WHATEVER VERSION THEIR IDS CARRY. A ForgeTypeId
// names its version - "...:airFlow-2.0.0" - and plain equality may compare it,
// so a kind a template made under an older version would read as some other
// kind. NameEquals compares the name alone, from 2021; before that a kind is
// an enum and plain equality is exact.
Func<object, object, bool> sameKind = (first, second) =>
{
    if (first == null || second == null) return false;
    var nameEquals = first.GetType().GetMethod("NameEquals", new[] { second.GetType() });
    if (nameEquals != null)
    {
        try { return (bool)nameEquals.Invoke(first, new[] { second }); }
        catch (Exception) { }
    }
    return first.Equals(second);
};

// WHAT KIND OF VALUE A PARAMETER HOLDS, and the words Revit shows for it -
// "Air Flow", "Length", "Material". Item1 is null when the kind cannot be
// read, and then Revit judges the link rather than this.
Func<Definition, Tuple<object, string>> kindOf = definition =>
{
    var unknown = Tuple.Create<object, string>(null, "a kind that could not be read");
    if (definition == null) return unknown;
    try
    {
        var labels = revitAssembly.GetType(dbNamespace + ".LabelUtils");
        var getDataType = definition.GetType().GetMethod("GetDataType", System.Type.EmptyTypes);
        if (getDataType != null)
        {
            var spec = getDataType.Invoke(definition, null);
            if (spec == null) return unknown;
            var typeIdProperty = spec.GetType().GetProperty("TypeId");
            var typeId = typeIdProperty == null ? null : typeIdProperty.GetValue(spec, null) as string;
            if (string.IsNullOrEmpty(typeId)) return unknown;
            string words = null;
            var forSpec = labels == null ? null
                : labels.GetMethod("GetLabelForSpec", flags, null, new[] { spec.GetType() }, null);
            if (forSpec != null)
            {
                try { words = forSpec.Invoke(null, new[] { spec }) as string; }
                catch (Exception) { words = null; }
            }
            return Tuple.Create<object, string>(spec, string.IsNullOrEmpty(words) ? typeId : words);
        }

        var property = definition.GetType().GetProperty("ParameterType");
        var old = property == null ? null : property.GetValue(definition, null);
        if (old == null || old.ToString() == "Invalid") return unknown;
        string oldWords = null;
        var forType = labels == null ? null
            : labels.GetMethod("GetLabelFor", flags, null, new[] { old.GetType() }, null);
        if (forType != null)
        {
            try { oldWords = forType.Invoke(null, new[] { old }) as string; }
            catch (Exception) { oldWords = null; }
        }
        return Tuple.Create<object, string>(old, string.IsNullOrEmpty(oldWords) ? spaced(old.ToString()) : oldWords);
    }
    catch (Exception)
    {
        return unknown;
    }
};

// WHAT THE PROPERTIES PALETTE CALLS AN ELEMENT: a connector by its domain, a
// solid by its form, a nested family by its family's name, anything else by
// its Revit category.
Func<Element, string> kindName = e =>
{
    // A NESTED TYPE (version 3, LINK_NESTED_TYPE_PARAMETER's): its family and
    // its type, the words in Type Properties.
    var nestedType = e as FamilySymbol;
    if (nestedType != null)
    {
        try { return "Nested type \"" + nestedType.FamilyName + " : " + nestedType.Name + "\""; }
        catch (Exception) { return "Nested type"; }
    }
    var connector = e as ConnectorElement;
    if (connector != null)
    {
        var domain = "";
        try { domain = connector.Domain.ToString(); } catch (Exception) { domain = ""; }
        if (domain == "DomainHvac") return "Duct Connector";
        if (domain == "DomainPiping") return "Pipe Connector";
        if (domain == "DomainElectrical") return "Electrical Connector";
        if (domain == "DomainCableTrayConduit") return "Cable Tray or Conduit Connector";
        return "Connector";
    }
    var form = e as GenericForm;
    if (form != null)
    {
        var shape = e is Extrusion ? "Extrusion" : e is Blend ? "Blend" : e is Revolution ? "Revolve"
            : e is SweptBlend ? "Swept Blend" : e is Sweep ? "Sweep" : "Form";
        var solid = true;
        try { solid = form.IsSolid; } catch (Exception) { solid = true; }
        return solid ? shape : "Void " + shape;
    }
    // A FAMILY'S 2D (version 4): the words the Properties palette uses.
    if (e is DetailCurve) return "Detail Line";
    if (e is SymbolicCurve) return "Symbolic Line";
    var region = e as FilledRegion;
    if (region != null)
    {
        var masking = false;
        try { masking = region.IsMasking; } catch (Exception) { masking = false; }
        return masking ? "Masking Region" : "Filled Region";
    }
    if (e is ModelText) return "Model Text";
    // TEXT AND LABELS (version 9): a text note, and any other TextElement -
    // a label in a title block or tag family.
    if (e is TextNote) return "Text Note";
    if (e is TextElement) return "Label";
    // A REFERENCE POINT (version 6): the palette's words for it.
    if (e is ReferencePoint) return "Reference Point";
    var nested = e as FamilyInstance;
    if (nested != null)
    {
        try
        {
            if (nested.Symbol != null && nested.Symbol.Family != null) return nested.Symbol.Family.Name;
        }
        catch (Exception) { }
    }
    if (e.Category != null) return e.Category.Name;
    return spaced(e.GetType().Name);
};

// THE SYSTEM A CONNECTOR SERVES, as its classification is named. Empty for
// anything that is not a connector.
Func<Element, string> classificationOf = e =>
{
    var connector = e as ConnectorElement;
    if (connector == null) return "";
    try { return connector.SystemClassification.ToString(); }
    catch (Exception) { return ""; }
};

Func<Element, string> describe = e =>
{
    var served = classificationOf(e);
    return kindName(e) + (served.Length > 0 ? " (" + spaced(served) + ")" : "") + " id " + e.Id.ToString();
};

Func<FamilyParameter, string> nameOf = fp =>
{
    if (fp == null) return "not linked";
    try { return fp.Definition.Name; }
    catch (Exception) { return "?"; }
};

// WHAT A PARAMETER READS, in Revit's own words - never a number re-derived
// here, so no unit is named for a parameter's value. (The one length this
// file writes in millimetres itself is a form's extent read back off its
// geometry, version 5.)
Func<Parameter, string> reads = p =>
{
    try
    {
        var text = p.AsValueString() ?? "";
        if (text.Length == 0 && p.StorageType == StorageType.ElementId)
        {
            var referenced = doc.GetElement(p.AsElementId());
            text = referenced == null ? "" : referenced.Name;
        }
        if (text.Length == 0 && p.StorageType == StorageType.String) text = p.AsString() ?? "";
        return text;
    }
    catch (Exception)
    {
        return "";
    }
};

// A CONNECTOR'S OWN FLOW, by Revit's id for it rather than by the word "Flow":
// it is the one parameter on a connector that is read-only until its Flow
// Configuration is Preset, so the refusal says that of it and of nothing else
// (row 5b-260). The duct and the pipe flow are the only two parameters Revit
// labels "Flow" that are not obsolete (RevitAPI.xml, 2020, 2024 and 2027).
var ductFlow = new ElementId(BuiltInParameter.RBS_DUCT_FLOW_PARAM);
var pipeFlow = new ElementId(BuiltInParameter.RBS_PIPE_FLOW_PARAM);
Func<Parameter, bool> isFlow = p =>
{
    try { return p != null && (p.Id == ductFlow || p.Id == pipeFlow); }
    catch (Exception) { return false; }
};

// Each link asked for: the element parameter's name, the family parameter's
// name as typed, and whether it is an unlink.
var asked = new List<Tuple<string, string, bool>>();

// Each link to make: the element, its parameter, the family parameter (null to
// unlink), the parameter's name as typed, and the family parameter it is
// linked to now.
// VERSION 3: and the material to SET, for a Material written rather than
// linked - InvalidElementId for <By Category>, null for a link or an unlink.
var plans = new List<Tuple<Element, Parameter, FamilyParameter, string, FamilyParameter, ElementId>>();
// Beside each plan: what a Material read before the call, and whether it
// already held the material asked for.
var planBefore = new List<string>();
var planAlready = new List<bool>();
var chosen = new List<Element>();
var leftOut = 0;
// Each element "all" left out, and the parameters asked for that it lacks.
var lacking = new List<Tuple<Element, List<string>>>();
// VERSION 8 (row 5b-2262): each element a NAMED category took whose parameter
// is there but Revit will not let be linked on it - read-only, as an outlet
// duct connector's Pressure Drop was in the row's family - with the
// parameter's name, the refusal sentence version 7 said, and whether Revit
// marks it read-only. Left out
// with the reason when something else in the call can be linked; the call is
// refused with those sentences, as version 7 refused it, when nothing can.
var readOnlyAt = new List<Tuple<Element, string, string, bool>>();
var readOnlyLeft = new List<Element>();

// WHAT EACH ONE "all" LEFT OUT LACKS, grouped by what it lacks and named. With
// two links an element can have one and lack the other, and version 1's "no
// Visible or Material" was untrue of the one that has Visible (row 5b-260).
Func<List<string>, string> quoted = names =>
{
    var marked = names.Select(n => "\"" + n + "\"").ToList();
    return marked.Count <= 2 ? string.Join(" and ", marked)
        : string.Join(", ", marked.Take(marked.Count - 1)) + " and " + marked[marked.Count - 1];
};
Func<string> whatEachLacks = () => string.Join("; ", lacking
    .GroupBy(l => quoted(l.Item2))
    .Select(g => g.Count() + (g.Count() == 1 ? " lacks " : " lack ") + g.Key + ": "
        + string.Join(", ", g.Take(20).Select(l => describe(l.Item1)))
        + (g.Count() > 20 ? " and " + (g.Count() - 20) + " more" : "")));
// WHAT EACH SELECTOR BINDS WHEN LEFT OUT is "none", read as not given
// (version 3) - and a "none" typed reads the same.
Func<string, string> unlessNone = text =>
{
    var said = (text ?? "").Trim();
    return string.Equals(said, "none", StringComparison.OrdinalIgnoreCase) ? "" : said;
};
var saidCategory = unlessNone(category);
var saidSystem = unlessNone(system);
var saidForms = unlessNone(forms);
var saidFamily = unlessNone(family);
var saidType = unlessNone(type);
var everyCategory = squash(saidCategory) == "all";
var everySystem = squash(saidSystem) == "all";
var byCategory = saidCategory.Length > 0;
var byForms = saidForms.Length > 0;
var byNested = saidFamily.Length > 0 || saidType.Length > 0;
var ways = (byCategory ? 1 : 0) + (byForms ? 1 : 0) + (byNested ? 1 : 0);

// A FORM'S MATERIAL FIELD, by Revit's id for it (SET_FAMILY_FORM_MATERIAL's
// field) - the one parameter a material may be SET on here as well as linked.
var materialField = new ElementId(BuiltInParameter.MATERIAL_ID_PARAM);
Func<Parameter, bool> isMaterialField = p =>
{
    try { return p != null && p.Id == materialField; }
    catch (Exception) { return false; }
};
Func<Element, bool> isVoidForm = e =>
{
    var form = e as GenericForm;
    if (form == null) return false;
    try { return !form.IsSolid; } catch (Exception) { return false; }
};
Func<ElementId, string> materialWords = id =>
{
    if (id == null || id == ElementId.InvalidElementId) return "<By Category>";
    var material = doc.GetElement(id) as Material;
    return material == null ? "<By Category>" : material.Name;
};

// VERSION 5 (row 177): A FORM'S EXTRUSION START AND END, by Revit's ids for
// them. Their values run along the form's SKETCH PLANE's normal, not along a
// model axis, so every form one is linked on is said which way that is.
var extrusionStartField = new ElementId(BuiltInParameter.EXTRUSION_START_PARAM);
var extrusionEndField = new ElementId(BuiltInParameter.EXTRUSION_END_PARAM);
Func<Parameter, bool> isExtrusionField = p =>
{
    try { return p != null && (p.Id == extrusionStartField || p.Id == extrusionEndField); }
    catch (Exception) { return false; }
};
// A direction in the model's words: its axis, which way that is in the
// Family Editor, and the axis's index - null for one along no model axis.
Func<XYZ, Tuple<string, string, int>> modelAxis = d =>
{
    if (Math.Abs(d.X) > 0.9999) return d.X > 0 ? Tuple.Create("+X", "right", 0) : Tuple.Create("-X", "left", 0);
    if (Math.Abs(d.Y) > 0.9999) return d.Y > 0 ? Tuple.Create("+Y", "to the back", 1) : Tuple.Create("-Y", "to the front", 1);
    if (Math.Abs(d.Z) > 0.9999) return d.Z > 0 ? Tuple.Create("+Z", "up", 2) : Tuple.Create("-Z", "down", 2);
    return null;
};

if (!doc.IsFamilyDocument)
{
    notAFamily = true;
    refused = "The document in front, \"" + doc.Title + "\", is a project, not a family open in the Family "
        + "Editor. A link between an element's parameter and a family parameter lives inside the family - "
        + "open it for editing first (OPEN_FAMILY_FOR_EDITING). Nothing was changed.";
}
else
{
    var fm = doc.FamilyManager;
    var problems = new List<string>();

    var familyParameters = new List<FamilyParameter>();
    foreach (FamilyParameter fp in fm.Parameters) if (fp != null) familyParameters.Add(fp);

    // A FAMILY PARAMETER BY NAME - exactly as typed first, then the one whose
    // name differs only in case, and only when exactly one does.
    Func<string, FamilyParameter> familyParameterNamed = name =>
    {
        FamilyParameter exact = null;
        try { exact = fm.get_Parameter(name); } catch (Exception) { exact = null; }
        if (exact != null) return exact;
        var loose = familyParameters.Where(fp => string.Equals(nameOf(fp), name, StringComparison.OrdinalIgnoreCase)).ToList();
        return loose.Count == 1 ? loose[0] : null;
    };

    Func<Parameter, bool> canLink = p =>
    {
        try { return p != null && fm.CanElementParameterBeAssociated(p); }
        catch (Exception) { return false; }
    };

    // An element's parameters by name, case ignored - the name in Properties.
    Func<Element, string, List<Parameter>> parametersNamed = (e, name) =>
    {
        var found = new List<Parameter>();
        foreach (Parameter p in e.Parameters)
        {
            var own = "";
            try { own = p.Definition == null ? "" : p.Definition.Name; } catch (Exception) { own = ""; }
            if (string.Equals(own, name, StringComparison.OrdinalIgnoreCase)) found.Add(p);
        }
        return found;
    };

    Func<Element, List<string>> linkableNames = e =>
    {
        var names = new List<string>();
        foreach (Parameter p in e.Parameters)
        {
            if (!canLink(p)) continue;
            try { if (p.Definition != null) names.Add(p.Definition.Name); } catch (Exception) { }
        }
        return names.Distinct().OrderBy(n => n).ToList();
    };

    // WHAT CAN BE LINKED ON AN ELEMENT, AS A SENTENCE (version 9). With
    // nothing linkable on it - a text note in a model family, measured
    // 2026-12-20 on Revit 2024, has no Visible - the sentence says so in
    // words instead of leaving an empty list after a colon.
    Func<Element, string, string> whatCanBeLinked = (e, lead) =>
    {
        var names = linkableNames(e);
        return names.Count == 0
            ? "Nothing on it can be linked to a family parameter."
            : lead + ": " + string.Join(", ", names) + ".";
    };

    // THE FAMILY PARAMETERS THAT COULD DRIVE ONE ELEMENT PARAMETER: the same
    // kind of value, or a kind that cannot be read and so is Revit's to judge.
    Func<Parameter, List<string>> couldDrive = own =>
    {
        var ownKind = kindOf(own.Definition);
        return familyParameters
            .Where(fp =>
            {
                try
                {
                    if (fp.StorageType != own.StorageType) return false;
                    var theirs = kindOf(fp.Definition);
                    return ownKind.Item1 == null || theirs.Item1 == null || sameKind(ownKind.Item1, theirs.Item1);
                }
                catch (Exception) { return false; }
            })
            .Select(nameOf).OrderBy(n => n).ToList();
    };

    // THE LINKS ASKED FOR.
    if (links == null || links.Count == 0)
        problems.Add("No links were given - \"Flow=Actual_Supply_Air_Flow\", semicolons between, or "
            + "\"Flow=none\" to unlink.");
    else
    {
        foreach (var pair in links)
        {
            var own = (pair.Key ?? "").Trim();
            var wanted = (pair.Value ?? "").Trim();

            // THE SAME PARAMETER TWICE, in another case - "Flow=A; flow=A". The
            // table keeps both keys and both find the one parameter, so it would
            // be planned twice (Codex, PR #356).
            var twice = asked.FirstOrDefault(a => string.Equals(a.Item1, own, StringComparison.OrdinalIgnoreCase));
            if (twice != null)
            {
                problems.Add("\"" + twice.Item1 + "\" and \"" + own + "\" name the same parameter twice in the links - "
                    + "say it once.");
                continue;
            }

            if (wanted.Length == 0)
            {
                problems.Add("\"" + own + "=\" names no family parameter - write \"" + own + "=none\" to unlink it.");
                continue;
            }
            var unlink = string.Equals(wanted, "none", StringComparison.OrdinalIgnoreCase);
            if (unlink && familyParameters.Any(fp => string.Equals(nameOf(fp), wanted, StringComparison.OrdinalIgnoreCase)))
            {
                problems.Add("This family has a parameter called \"" + wanted + "\", so \"" + own + "=" + wanted
                    + "\" could mean unlink it or link it to that parameter - rename the parameter first.");
                continue;
            }
            asked.Add(Tuple.Create(own, unlink ? "none" : wanted, unlink));
        }
    }

    // THE ELEMENTS, NAMED ONE WAY (version 3).
    if (ways == 0)
        problems.Add("No elements were named - a category such as \"Duct Connector\" or \"Extrusion\", or \"all\" "
            + "(with a system); or forms, nested parts, detail and symbolic lines, regions, model text, text "
            + "notes, labels and reference points by the ids the tools that made them gave back, or \"selected\"; or a nested family and its type, for its "
            + "type parameters.");
    else if (ways > 1)
        problems.Add("Name the elements ONE way in a call - a category, forms by id, or a nested family and its "
            + "type - not " + (byCategory ? "category \"" + saidCategory + "\"" : "")
            + (byCategory && byForms ? " and " : "") + (byForms ? "forms \"" + saidForms + "\"" : "")
            + ((byCategory || byForms) && byNested ? " and " : "")
            + (byNested ? "family \"" + saidFamily + "\" type \"" + saidType + "\"" : "") + " together.");

    // A BLANK SYSTEM IS NOT "ALL". Read as all, a missing classification on
    // "Duct Connector" would relink supply, return and exhaust alike, and the
    // choice would be this code's rather than the modeller's (Codex, PR #356).
    if (ways == 1 && byCategory && saidSystem.Length == 0)
        problems.Add("No system was named - a connector classification such as \"Supply Air\", or \"all\" for "
            + "every element whatever its system. A blank is not read as all.");
    // A SYSTEM NARROWS A CATEGORY. Forms and nested types are named exactly,
    // so a system beside them would be a narrowing nobody can see applied.
    if (ways == 1 && !byCategory && saidSystem.Length > 0 && !everySystem)
        problems.Add("A system narrows a category of connectors - \"" + saidSystem + "\" cannot narrow "
            + (byForms ? "forms named by id" : "a nested type") + ". Leave the system out.");

    // A SYSTEM REVIT DOES NOT HAVE is refused with the close ones, before the
    // family is searched for it. Every classification Revit has counts but
    // Undefined. "Global" and "Fitting" are "used for UI filtering in Family
    // Editor" in RevitAPI.xml's words, and a family's own connectors carry
    // them - the inventory below can print "Duct Connector (Fitting)" - so
    // refusing them refused a name the refusal itself had offered (row 5b-260).
    if (!everySystem && saidSystem.Length > 0)
    {
        var classifications = Enum.GetNames(typeof(MEPSystemClassification))
            .Where(n => n != "UndefinedSystemClassification").ToList();
        if (!classifications.Any(n => sameSystem(saidSystem, n)))
        {
            var saidSquashed = squash(systemWords(saidSystem));
            var near = classifications
                .Where(n => squash(n).Contains(saidSquashed) || saidSquashed.Contains(squash(n)))
                .Select(spaced).Take(8).ToList();
            problems.Add("No system classification is called \"" + saidSystem + "\"." + (near.Count > 0
                ? " Close: " + string.Join(", ", near) + "."
                : " Revit's names are used - Supply Air, Return Air, Exhaust Air, Hydronic Supply, Hydronic "
                  + "Return, Domestic Cold Water, Sanitary, Power Balanced - or \"all\"."));
        }
    }

    // FORMS AND NESTED PARTS BY ID, or SELECTED (version 3, from
    // LINK_FAMILY_FORM_PARAMETER and SET_FAMILY_FORM_MATERIAL). In a family
    // open in the Family Editor every FamilyInstance is a nested family's
    // placed copy. VERSION 4: a detail line, a symbolic line, a filled or
    // masking region and model text get in too - a family's 2D, whose Visible
    // a plan symbol hangs on. VERSION 6: a reference point - its Offset off
    // the plane it is hosted on, a folded panel's tip. VERSION 9: a text note
    // or a label (TextElement, which TextNote derives from) - a title block's
    // "NTS" text shown by a Yes/No. Nothing else does.
    Func<Element, bool> canBeNamed = element =>
        element is GenericForm || element is FamilyInstance || element is DetailCurve
        || element is SymbolicCurve || element is FilledRegion || element is ModelText
        || element is TextElement || element is ReferencePoint;
    if (problems.Count == 0 && byForms)
    {
        var named = new List<Element>();
        if (string.Equals(saidForms, "selected", StringComparison.OrdinalIgnoreCase)
            || string.Equals(saidForms, "selection", StringComparison.OrdinalIgnoreCase))
        {
            if (uidoc == null || uidoc.Document == null || !uidoc.Document.Equals(doc))
                problems.Add("\"selected\" means what is selected in this family's window, and this family is not "
                    + "the window in front. Bring it to the front, or name the forms by their ids.");
            else
                foreach (var id in uidoc.Selection.GetElementIds())
                {
                    var element = doc.GetElement(id);
                    if (element != null) named.Add(element);
                }
        }
        else
            foreach (var part in saidForms.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0))
            {
                // VERSION 7: a PLAIN element id - the number every read tool
                // and Revit's own Select by ID print, "9659268" - is accepted
                // as well as a unique id. All digits is never a unique id
                // (those carry hyphens), so the two cannot be confused. The
                // id is built the release-safe way: 64-bit from 2024 on.
                Element element = null;
                var plain = part.All(char.IsDigit);
                try
                {
                    if (plain)
                    {
#if REVIT2024_OR_GREATER
                        long number;
                        if (long.TryParse(part, System.Globalization.NumberStyles.None,
                                System.Globalization.CultureInfo.InvariantCulture, out number))
                            element = doc.GetElement(new ElementId(number));
#else
                        int number;
                        if (int.TryParse(part, System.Globalization.NumberStyles.None,
                                System.Globalization.CultureInfo.InvariantCulture, out number))
                            element = doc.GetElement(new ElementId(number));
#endif
                    }
                    else element = doc.GetElement(part);
                }
                catch (Exception) { element = null; }
                if (element == null)
                    problems.Add("No element in this family has the id \"" + part + "\". Name an element by the "
                        + "id Revit prints for it (a number such as 9659268) or by its unique id - the read tools "
                        + "and the tools that made it give both.");
                else named.Add(element);
            }

        foreach (var element in named)
        {
            if (!canBeNamed(element))
                problems.Add("\"" + (element.Name ?? element.UniqueId) + "\" (" + element.UniqueId + ") is none of what "
                    + "this links by id - a form (an extrusion, revolve, blend, sweep or swept blend), a nested family "
                    + "placed in this one, a detail line, a symbolic line, a filled or masking region, model text, a "
                    + "text note, a label, or a reference point.");
            else if (!chosen.Any(c => c.Id == element.Id)) chosen.Add(element);
        }
        if (problems.Count == 0 && chosen.Count == 0)
            problems.Add("No form, nested part, line, region, model text, text note, label or reference point was named. Name them by the ids the "
                + "tools that made them gave back, commas between, or select them and say \"selected\".");
        if (problems.Count > 0) chosen.Clear();
    }

    // A NESTED FAMILY'S TYPE (version 3, from LINK_NESTED_TYPE_PARAMETER) - by
    // the family's name as loaded into this one, and its type's.
    if (problems.Count == 0 && byNested)
    {
        if (saidFamily.Length == 0 || saidType.Length == 0)
            problems.Add("A nested type is named by its family AND its type - "
                + (saidFamily.Length == 0 ? "no family" : "no type") + " was given.");
        else
        {
            var ownFamily = doc.OwnerFamily == null ? ElementId.InvalidElementId : doc.OwnerFamily.Id;
            var loaded = new FilteredElementCollector(doc).OfClass(typeof(Family)).Cast<Family>()
                .Where(f => f.Id != ownFamily).ToList();
            var nestedFamily = loaded.FirstOrDefault(f => string.Equals(f.Name, saidFamily,
                StringComparison.OrdinalIgnoreCase));
            if (nestedFamily == null)
                problems.Add("No family called \"" + saidFamily + "\" is loaded into this family. Loaded: "
                    + (loaded.Count == 0 ? "none"
                        : string.Join(", ", loaded.Select(f => f.Name).OrderBy(n => n).Take(25))) + ".");
            else
            {
                var types = nestedFamily.GetFamilySymbolIds().Select(id => doc.GetElement(id) as FamilySymbol)
                    .Where(x => x != null).ToList();
                var nestedType = types.FirstOrDefault(x => string.Equals(x.Name, saidType,
                    StringComparison.OrdinalIgnoreCase));
                if (nestedType == null)
                    problems.Add("\"" + nestedFamily.Name + "\" has no type called \"" + saidType + "\". Its types: "
                        + string.Join(", ", types.Select(x => x.Name).OrderBy(n => n)) + ".");
                else chosen.Add(nestedType);
            }
        }
    }

    // EVERY ELEMENT THAT HAS SOMETHING TO LINK.
    var candidates = new List<Element>();
    if (problems.Count == 0 && byCategory)
    {
        foreach (var e in new FilteredElementCollector(doc).WhereElementIsNotElementType())
        {
            var linkable = false;
            try
            {
                foreach (Parameter p in e.Parameters)
                {
                    if (canLink(p)) { linkable = true; break; }
                }
            }
            catch (Exception) { linkable = false; }
            if (linkable) candidates.Add(e);
        }

        // A CATEGORY MATCHES EXACTLY FIRST, case aside. Only when no element
        // carries the name exactly is the loose match used - spaces and
        // punctuation ignored, a plural read as its singular - and a loose
        // match that reaches two DIFFERENT sets of elements, nested families
        // "Pump" and "Pumps" say, is refused rather than taking both (Codex,
        // PR #356). Two names on the same elements are one set, not two.
        Func<Element, List<string>> labelsOf = e =>
        {
            var labels = new List<string> { kindName(e) };
            if (e.Category != null) labels.Add(e.Category.Name);
            return labels;
        };
        Func<string, string, bool> sameName = (one, two) =>
            string.Equals((one ?? "").Trim(), (two ?? "").Trim(), StringComparison.OrdinalIgnoreCase);
        var takenBy = new List<string>();
        var ambiguous = false;
        if (!everyCategory)
        {
            var allLabels = candidates.SelectMany(labelsOf).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            takenBy = allLabels.Where(l => sameName(l, saidCategory)).ToList();
            if (takenBy.Count == 0)
            {
                takenBy = allLabels.Where(l => sameWord(saidCategory, l)).ToList();
                var sets = takenBy
                    .Select(l => string.Join(",", candidates.Where(c => labelsOf(c).Any(x => sameName(x, l)))
                        .Select(c => c.Id.ToString()).OrderBy(id => id)))
                    .Distinct().ToList();
                if (sets.Count > 1)
                {
                    ambiguous = true;
                    problems.Add("\"" + saidCategory + "\" could mean " + string.Join(" or ", takenBy.Select(l => "\"" + l + "\""))
                        + ", which are different elements - name one of them exactly.");
                }
            }
        }

        foreach (var e in candidates)
        {
            if (ambiguous) break;
            if (!everyCategory && !labelsOf(e).Any(l => takenBy.Any(t => sameName(t, l)))) continue;
            if (!everySystem)
            {
                var served = classificationOf(e);
                if (served.Length == 0 || !sameSystem(saidSystem, served)) continue;
            }
            chosen.Add(e);
        }

        // "all" TAKES ONLY WHAT HAS EVERY PARAMETER NAMED; a named category
        // must have them all, or the call is refused below. What each one left
        // out lacks is kept: with two links an element can have one and lack
        // the other, and the finding names which (row 5b-260).
        if (everyCategory)
        {
            var kept = new List<Element>();
            foreach (var e in chosen)
            {
                var missing = asked.Where(a => !parametersNamed(e, a.Item1).Any(canLink)).Select(a => a.Item1).ToList();
                if (missing.Count == 0) kept.Add(e);
                else lacking.Add(Tuple.Create(e, missing));
            }
            chosen = kept;
            leftOut = lacking.Count;
        }

        if (chosen.Count == 0 && !ambiguous)
        {
            var inventory = candidates
                .GroupBy(e => kindName(e) + (classificationOf(e).Length > 0 ? " (" + spaced(classificationOf(e)) + ")" : ""))
                .OrderBy(g => g.Key)
                .Select(g => g.Count() + " " + g.Key).ToList();
            var categories = candidates.Where(e => e.Category != null).Select(e => e.Category.Name)
                .Distinct().OrderBy(n => n).ToList();
            problems.Add("Nothing in this family matches \"" + saidCategory + "\""
                + (everySystem ? "" : " on the system \"" + saidSystem + "\"")
                + (everyCategory && leftOut > 0 ? " with " + string.Join(" and ", asked.Select(a => "\"" + a.Item1 + "\"")) + " to link" : "")
                + (everyCategory && leftOut > 0 && asked.Count > 1 ? " - " + whatEachLacks() : "")
                + ". What it has that can be linked: "
                + (inventory.Count > 0 ? string.Join(", ", inventory) : "nothing")
                + (categories.Count > 0 ? " - in the Revit categories " + string.Join(", ", categories) : "") + ".");
        }
    }

    matched = chosen.Count;

    // EVERY ELEMENT, EVERY LINK, CHECKED BEFORE THE FIRST CHANGE.
    //
    // THE SAME REFUSAL ON MANY ELEMENTS IS SAID ONCE, with every element it
    // applies to named in it. Measured 2026-09-28 on the fan coil family:
    // eight extrusions refused one Length parameter said the same sentence
    // eight times. Each sentence carries <<ELEMENTS>> where the elements go.
    var perElement = new List<Tuple<string, List<string>>>();
    Action<string, Element> refuseFor = (sentence, e) =>
    {
        var found = perElement.FirstOrDefault(g => g.Item1 == sentence);
        if (found == null)
        {
            found = Tuple.Create(sentence, new List<string>());
            perElement.Add(found);
        }
        found.Item2.Add(describe(e));
    };

    // THE MATERIALS THIS FAMILY HOLDS, for a Material SET by name (version 3).
    var materials = new FilteredElementCollector(doc).OfClass(typeof(Material)).Cast<Material>().ToList();

    if (problems.Count == 0)
    {
        foreach (var e in chosen)
        {
            foreach (var link in asked)
            {
                var named = parametersNamed(e, link.Item1);
                var linkable = named.Where(canLink).ToList();
                if (linkable.Count == 0)
                {
                    // A TYPE PARAMETER OF A NESTED COPY is not on the copy - say
                    // whose it is rather than "no such parameter" (version 3,
                    // LINK_FAMILY_FORM_PARAMETER's rule). And an INSTANCE
                    // parameter is not on a nested type.
                    var copy = e as FamilyInstance;
                    var onType = false;
                    try
                    {
                        onType = named.Count == 0 && copy != null && copy.Symbol != null
                            && parametersNamed(copy.Symbol, link.Item1).Count > 0;
                    }
                    catch (Exception) { onType = false; }
                    if (onType)
                        refuseFor("\"" + link.Item1 + "\" is a TYPE parameter of <<ELEMENTS>> - it belongs to every copy "
                            + "of that type. Name the nested family and its type (family=, type=) to link it there. "
                            + whatCanBeLinked(e, "What can be linked on this copy alone"), e);
                    else if (named.Count == 0 && e is FamilySymbol)
                        refuseFor("No parameter called \"" + link.Item1 + "\" on <<ELEMENTS>>. "
                            + whatCanBeLinked(e, "What can be linked there") + " An INSTANCE parameter of the nested family is "
                            + "on its placed copy - name the copy by its id (forms=).", e);
                    else if (named.Count == 0)
                        refuseFor("No parameter called \"" + link.Item1 + "\" on <<ELEMENTS>>. "
                            + whatCanBeLinked(e, "What can be linked there"), e);
                    else
                    {
                        var notLinkable = "Revit does not let \"" + link.Item1 + "\" be linked to a family parameter on <<ELEMENTS>>"
                            + (named.Any(p => p.IsReadOnly)
                                ? " - it is read-only there" + (e is ConnectorElement && named.Any(p => p.IsReadOnly && isFlow(p))
                                    ? ", as a connector's flow is unless its Flow Configuration is Preset" : "")
                                : "") + ".";
                        // VERSION 8: by a named category, kept to be left out
                        // below rather than refusing the whole call. Ids in
                        // `forms` and a nested type were each named on purpose
                        // and still refuse.
                        if (byCategory) readOnlyAt.Add(Tuple.Create(e, link.Item1, notLinkable, named.Any(p => p.IsReadOnly)));
                        else refuseFor(notLinkable, e);
                    }
                    continue;
                }
                if (linkable.Count > 1)
                {
                    refuseFor(linkable.Count + " parameters called \"" + link.Item1 + "\" can be linked on <<ELEMENTS>>, "
                        + "and which one is meant cannot be told from the name - nothing was changed rather than one "
                        + "picked.", e);
                    continue;
                }

                var own = linkable[0];
                // A READ THAT FAILED IS NOT "NOT LINKED" - null is what an
                // unlinked parameter answers too (Codex, PR #356).
                FamilyParameter now = null;
                string unreadable = null;
                try { now = fm.GetAssociatedFamilyParameter(own); }
                catch (Exception ex) { unreadable = ex.Message; }
                if (unreadable != null)
                {
                    refuseFor("Revit could not say which family parameter \"" + link.Item1 + "\" is linked to on "
                        + "<<ELEMENTS>>: " + unreadable, e);
                    continue;
                }

                FamilyParameter target = null;
                if (!link.Item3)
                {
                    target = familyParameterNamed(link.Item2);

                    // A FORM'S MATERIAL, LINKED OR SET (version 3, from
                    // SET_FAMILY_FORM_MATERIAL). The name is looked for as a
                    // family parameter and as a material the family holds, and
                    // "by category" puts it back. Never guessed between: a name
                    // that is both is refused. A void has no material to show -
                    // refused for a value anywhere, and for a link when the
                    // void was named by its id.
                    if (isMaterialField(own))
                    {
                        var putBack = squash(link.Item2) == "bycategory";
                        var asMaterial = materials.FirstOrDefault(m => string.Equals(m.Name, link.Item2,
                            StringComparison.OrdinalIgnoreCase));
                        if (target != null && asMaterial != null)
                        {
                            refuseFor("\"" + link.Item2 + "\" is both a family parameter and a material in this "
                                + "family, so it does not say which is meant for the Material of <<ELEMENTS>>. "
                                + "Rename one of them.", e);
                            continue;
                        }
                        if (isVoidForm(e) && (target == null || byForms))
                        {
                            refuseFor("<<ELEMENTS>> is a void, and a void has no material to show.", e);
                            continue;
                        }
                        if (target == null && (putBack || asMaterial != null))
                        {
                            var wantedId = putBack ? ElementId.InvalidElementId : asMaterial.Id;
                            ElementId wasId = null;
                            try { wasId = own.AsElementId(); } catch (Exception) { wasId = null; }
                            plans.Add(Tuple.Create(e, own, (FamilyParameter)null, link.Item1, now, wantedId));
                            planBefore.Add(now != null ? "linked to " + nameOf(now) : materialWords(wasId));
                            planAlready.Add(now == null && wasId != null && wasId == wantedId);
                            continue;
                        }
                        if (target == null)
                        {
                            var fieldKind = kindOf(own.Definition);
                            var materialParameters = familyParameters.Where(fp =>
                            {
                                try
                                {
                                    var theirs = kindOf(fp.Definition);
                                    return fp.StorageType == own.StorageType && fieldKind.Item1 != null
                                        && theirs.Item1 != null && sameKind(fieldKind.Item1, theirs.Item1);
                                }
                                catch (Exception) { return false; }
                            }).Select(nameOf).OrderBy(n => n).ToList();
                            refuseFor("\"" + link.Item2 + "\" is neither a family parameter nor a material in this "
                                + "family, for the Material of <<ELEMENTS>>. Its material parameters are "
                                + (materialParameters.Count == 0 ? "none - ADD_FAMILY_PARAMETERS makes one"
                                    : string.Join(", ", materialParameters))
                                + "; its materials include "
                                + string.Join(", ", materials.Select(m => m.Name).OrderBy(n => n).Take(15))
                                + "; or say \"by category\".", e);
                            continue;
                        }
                    }

                    if (target == null)
                    {
                        var drivers = couldDrive(own);
                        refuseFor("No family parameter is called \"" + link.Item2 + "\"." + (drivers.Count > 0
                            ? " The ones that could drive \"" + link.Item1 + "\" (" + kindOf(own.Definition).Item2 + ") on "
                              + "<<ELEMENTS>>: " + string.Join(", ", drivers) + "."
                            : " None in this family could drive \"" + link.Item1 + "\" (" + kindOf(own.Definition).Item2
                              + ") on <<ELEMENTS>> - ADD_FAMILY_PARAMETERS makes one."), e);
                        continue;
                    }

                    // A REPORTING PARAMETER only reads a value off the family -
                    // it cannot drive one (version 3: LINK_FAMILY_FORM_PARAMETER
                    // and LINK_NESTED_TYPE_PARAMETER refused it first).
                    var reporting = false;
                    try { reporting = target.IsReporting; } catch (Exception) { reporting = false; }
                    if (reporting)
                    {
                        refuseFor("\"" + nameOf(target) + "\" is a reporting parameter - it reads a value off the "
                            + "family and cannot drive \"" + link.Item1 + "\" on <<ELEMENTS>>.", e);
                        continue;
                    }

                    var ownKind = kindOf(own.Definition);
                    var targetKind = kindOf(target.Definition);
                    var kindsDiffer = ownKind.Item1 != null && targetKind.Item1 != null && !sameKind(ownKind.Item1, targetKind.Item1);
                    var storesDiffer = false;
                    try { storesDiffer = own.StorageType != target.StorageType; } catch (Exception) { storesDiffer = false; }
                    if (kindsDiffer || storesDiffer)
                    {
                        var drivers = couldDrive(own);
                        refuseFor("\"" + nameOf(target) + "\" (" + targetKind.Item2 + ") cannot drive \"" + link.Item1
                            + "\" (" + ownKind.Item2 + ") on <<ELEMENTS>> - Revit links two parameters only when they "
                            + "hold the same kind of value." + (drivers.Count > 0
                                ? " The ones that could drive it: " + string.Join(", ", drivers) + "."
                                : " None in this family could - ADD_FAMILY_PARAMETERS makes one."), e);
                        continue;
                    }
                }

                plans.Add(Tuple.Create(e, own, target, link.Item1, now, (ElementId)null));
                planBefore.Add("");
                planAlready.Add(false);
            }
        }
    }

    // VERSION 8 (row 5b-2262): A READ-ONLY TARGET NO LONGER BLOCKS THE REST.
    // Measured 2026-12-13, Revit 2024: category "Duct Connector", system
    // "Supply Air", "Pressure Drop=Pressure_Drop", on a family whose inlet
    // takes the link and whose outlet's Pressure Drop is read-only - version 7
    // refused the whole call over the outlet, and nothing names one connector,
    // so the inlet could only be linked by hand. Now an element with such a
    // parameter is LEFT OUT WHOLE - none of its links in this call is made, so
    // it is never half linked - and the others are linked, when nothing else
    // in the call is refused and at least one link is left to make. Otherwise
    // the same sentences refuse the call, as version 7's did.
    if (readOnlyAt.Count > 0)
    {
        Func<Element, bool> isLeftOut = e => readOnlyAt.Any(r => r.Item1.Id == e.Id);
        var othersRefused = problems.Count > 0 || perElement.Count > 0;
        var anyLeftToLink = plans.Any(p => !isLeftOut(p.Item1));
        if (othersRefused || !anyLeftToLink)
        {
            foreach (var r in readOnlyAt) refuseFor(r.Item3, r.Item1);
        }
        else
        {
            var keptPlans = new List<Tuple<Element, Parameter, FamilyParameter, string, FamilyParameter, ElementId>>();
            var keptBefore = new List<string>();
            var keptAlready = new List<bool>();
            for (var index = 0; index < plans.Count; index++)
            {
                if (isLeftOut(plans[index].Item1)) continue;
                keptPlans.Add(plans[index]);
                keptBefore.Add(planBefore[index]);
                keptAlready.Add(planAlready[index]);
            }
            plans = keptPlans;
            planBefore = keptBefore;
            planAlready = keptAlready;
            readOnlyLeft = chosen.Where(isLeftOut).ToList();
            chosen = chosen.Where(e => !isLeftOut(e)).ToList();
            matched = chosen.Count;
            leftOut += readOnlyLeft.Count;
        }
    }

    foreach (var refusal in perElement)
    {
        var onWhat = refusal.Item2.Count == 1
            ? refusal.Item2[0]
            : refusal.Item2.Count + " elements (" + string.Join(", ", refusal.Item2.Take(20))
              + (refusal.Item2.Count > 20 ? " and " + (refusal.Item2.Count - 20) + " more" : "") + ")";
        problems.Add(refusal.Item1.Replace("<<ELEMENTS>>", onWhat));
    }

    if (problems.Count > 0)
    {
        var shown = problems.Take(12).ToList();
        refused = "Nothing was changed. " + string.Join(" ", shown)
            + (problems.Count > shown.Count ? " And " + (problems.Count - shown.Count) + " more like these." : "");
    }
}

// ---------------------------------------------------------------------------
// LINK, THEN READ EVERY ONE BACK
// ---------------------------------------------------------------------------

if (refused == null)
{
    var fm = doc.FamilyManager;
    Func<FamilyParameter, FamilyParameter, bool> same = (first, second) =>
        first == null ? second == null : second != null && first.Id == second.Id;

    // HOW EVERY LINK STOOD, for any refusal from here on - a run with no
    // transaction open is refused by Revit at the first change, and this is
    // what makes that refusal a reading.
    var asItWas = string.Join("; ", plans.Select(p => describe(p.Item1) + " " + p.Item4 + " " + nameOf(p.Item5)));

    var any = false;
    for (var index = 0; index < plans.Count; index++)
    {
        var plan = plans[index];

        // A MATERIAL SET (version 3, SET_FAMILY_FORM_MATERIAL's way): a linked
        // field is unlinked first, because a linked field cannot hold a value
        // of its own and leaving the link would leave the value ignored.
        if (plan.Item6 != null)
        {
            if (planAlready[index]) continue;
            try
            {
                if (plan.Item5 != null) fm.AssociateElementParameterToFamilyParameter(plan.Item2, null);
                if (!plan.Item2.Set(plan.Item6))
                    throw new InvalidOperationException("Revit did not take the value");
                any = true;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Revit refused to give " + describe(plan.Item1) + " the material "
                    + materialWords(plan.Item6) + ": " + ex.Message + " The call failed there, and Heron rolls the "
                    + "whole call back - read the links again to see that it did. As they stood before the call: "
                    + asItWas + ".");
            }
            continue;
        }

        if (same(plan.Item5, plan.Item3)) continue;
        try
        {
            fm.AssociateElementParameterToFamilyParameter(plan.Item2, plan.Item3);
            any = true;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Revit refused to " + (plan.Item3 == null
                    ? "unlink \"" + plan.Item4 + "\" on " + describe(plan.Item1)
                    : "link \"" + plan.Item4 + "\" on " + describe(plan.Item1) + " to \"" + nameOf(plan.Item3) + "\"")
                + ": " + ex.Message + " The call failed there, and Heron rolls the whole call back - read the "
                + "links again to see that it did. As they stood before the call: " + asItWas + ".");
        }
    }

    if (any) doc.Regenerate();

    // VERSION 5 (row 177): WHICH WAY A FORM'S EXTRUSION START AND END RUN, in
    // the model's words, and where the form reaches along that axis now - read
    // back off its geometry after the links, never worked out from the values.
    // A positive value goes along its sketch plane's normal, so on a plane that
    // faces -X a positive Extrusion End goes left, whatever the build tool's
    // own start and end meant.
    var mmFormat = System.Globalization.CultureInfo.InvariantCulture;
    Func<double, string> extentMm = feet => (feet * 304.8).ToString("0.#", mmFormat);
    Func<Extrusion, List<string>, string> extrusionNote = (form, fields) =>
    {
        var runs = string.Join(" and ", fields) + (fields.Count == 1 ? " runs" : " run");
        Plane sketchPlane = null;
        var planeLabel = "";
        try
        {
            var onPlane = form.Sketch.SketchPlane;
            sketchPlane = onPlane.GetPlane();
            planeLabel = onPlane.Name ?? "";
        }
        catch (Exception) { sketchPlane = null; }
        if (sketchPlane == null)
            return " - which way " + runs + " could not be read: Revit gave back no sketch plane for this form";

        // THE PLANE BY THE NAME THE MODELLER KNOWS: the one named reference
        // plane it lies on, when exactly one does; else the sketch plane's own.
        var normal = sketchPlane.Normal;
        var onNamed = new List<string>();
        foreach (var rp in new FilteredElementCollector(doc).OfClass(typeof(ReferencePlane)).Cast<ReferencePlane>())
        {
            try
            {
                var datum = rp.get_Parameter(BuiltInParameter.DATUM_TEXT);
                var text = datum == null ? null : datum.AsString();
                if (string.IsNullOrEmpty(text)) continue;
                var its = rp.GetPlane();
                if (Math.Abs(Math.Abs(its.Normal.DotProduct(normal)) - 1.0) < 1e-6
                    && Math.Abs((its.Origin - sketchPlane.Origin).DotProduct(normal)) < 0.5 / 304.8)
                    onNamed.Add(text);
            }
            catch (Exception) { }
        }
        if (onNamed.Distinct().Count() == 1) planeLabel = onNamed[0];

        var axis = modelAxis(normal);
        var facing = axis == null
            ? "(" + Math.Round(normal.X, 3).ToString(mmFormat) + ", " + Math.Round(normal.Y, 3).ToString(mmFormat) + ", "
              + Math.Round(normal.Z, 3).ToString(mmFormat) + ")"
            : axis.Item1;
        var said = " - " + runs + " along " + (axis == null ? "its sketch plane's normal, " + facing + ", along no model axis"
                : axis.Item1) + " here: its sketch plane" + (planeLabel.Length > 0 ? ", on \"" + planeLabel + "\"," : "")
            + " faces " + facing + (axis == null ? "" : ", so a positive value goes " + axis.Item2);

        // WHERE IT REACHES NOW, along that axis - off its solid's edges, or its
        // bounding box when it has none of its own (a joined or cut form).
        Func<XYZ, double> measure = q => axis == null ? q.DotProduct(normal)
            : axis.Item3 == 0 ? q.X : axis.Item3 == 1 ? q.Y : q.Z;
        var lowest = double.MaxValue;
        var highest = double.MinValue;
        try
        {
            var geometry = form.get_Geometry(new Options());
            if (geometry != null)
                foreach (GeometryObject piece in geometry)
                {
                    var solid = piece as Solid;
                    if (solid == null) continue;
                    foreach (Edge edge in solid.Edges)
                        foreach (var q in edge.Tessellate())
                        {
                            lowest = Math.Min(lowest, measure(q));
                            highest = Math.Max(highest, measure(q));
                        }
                }
            if (lowest > highest && axis != null)
            {
                var box = form.get_BoundingBox(null);
                if (box != null)
                {
                    lowest = measure(box.Min);
                    highest = measure(box.Max);
                }
            }
        }
        catch (Exception) { lowest = double.MaxValue; highest = double.MinValue; }
        if (lowest > highest)
            return said + "; where the form reaches now could not be read back - Revit gave back none of its geometry";
        return said + "; the form now runs " + (axis == null ? "" : axis.Item1.Substring(1) + " ") + extentMm(lowest)
            + " to " + extentMm(highest) + " mm" + (axis == null ? " along that normal" : "");
    };

    var rows = new List<string>();
    foreach (var e in chosen)
    {
        var parts = new List<string>();
        for (var index = 0; index < plans.Count; index++)
        {
            var plan = plans[index];
            if (plan.Item1.Id != e.Id) continue;
            // A READ-BACK THAT FAILED FAILS THE CALL. Taken as null it would pass
            // an unlink it never saw (Codex, PR #356).
            FamilyParameter after = null;
            try
            {
                after = fm.GetAssociatedFamilyParameter(plan.Item2);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("\"" + plan.Item4 + "\" on " + describe(e) + " could not be read "
                    + "back after the call: " + ex.Message + " The call failed, and Heron rolls the whole call back - "
                    + "read the links again to see that it did. As they stood before the call: " + asItWas + ".");
            }
            // A MATERIAL SET IS READ BACK AS ONE: no link left, and the material
            // asked for (version 3).
            if (plan.Item6 != null)
            {
                ElementId nowId = null;
                try { nowId = plan.Item2.AsElementId(); } catch (Exception) { nowId = null; }
                if (after != null || nowId == null || nowId != plan.Item6)
                    throw new InvalidOperationException("\"" + plan.Item4 + "\" on " + describe(e) + " reads "
                        + (after != null ? "linked to " + nameOf(after) : materialWords(nowId)) + " after being given "
                        + materialWords(plan.Item6) + ". The call failed, and Heron rolls the whole call back - read "
                        + "the links again to see that it did. As they stood before the call: " + asItWas + ".");
                if (planAlready[index])
                {
                    alreadyLinked++;
                    parts.Add(plan.Item4 + " already " + materialWords(nowId));
                }
                else
                {
                    changed++;
                    parts.Add(plan.Item4 + " " + planBefore[index] + " -> " + materialWords(nowId)
                        + (plan.Item5 != null ? " (its link was removed first)" : ""));
                }
                continue;
            }

            if (!same(after, plan.Item3))
                throw new InvalidOperationException("\"" + plan.Item4 + "\" on " + describe(e) + " reads " + nameOf(after)
                    + " after the call, not " + (plan.Item3 == null ? "unlinked" : "\"" + nameOf(plan.Item3) + "\"")
                    + ". The call failed, and Heron rolls the whole call back - read the links again to see that "
                    + "it did. As they stood before the call: " + asItWas + ".");

            var value = reads(plan.Item2);
            var tail = value.Length > 0 ? " (reads " + value + ")" : "";
            if (same(plan.Item5, plan.Item3))
            {
                alreadyLinked++;
                parts.Add(plan.Item4 + (after == null ? " already not linked" : " already linked to " + nameOf(after)) + tail);
            }
            else
            {
                changed++;
                parts.Add(plan.Item4 + " " + nameOf(plan.Item5) + " -> " + nameOf(after) + tail);
            }
        }
        // VERSION 5: an extrusion whose Extrusion Start or End was in the call.
        var extrusionFields = plans.Where(p => p.Item1.Id == e.Id && isExtrusionField(p.Item2))
            .Select(p => p.Item2.Definition.Name).Distinct().ToList();
        var asExtrusion = e as Extrusion;
        rows.Add(describe(e) + ": " + string.Join("; ", parts)
            + (asExtrusion != null && extrusionFields.Count > 0 ? extrusionNote(asExtrusion, extrusionFields) : ""));
    }
    // VERSION 8: every element left out is on the report too, with why - in
    // linkReport itself, which is read whole, not only in a finding.
    foreach (var e in readOnlyLeft)
    {
        var here = readOnlyAt.Where(r => r.Item1.Id == e.Id).ToList();
        var why = here.Select(r => r.Item2).Distinct().ToList();
        var others = asked.Select(a => a.Item1).Where(n => !why.Contains(n)).ToList();
        rows.Add(describe(e) + ": LEFT OUT, nothing linked on it - Revit does not let " + quoted(why)
            + " be linked to a family parameter here" + (here.All(r => r.Item4) ? " (read-only)" : "")
            + (others.Count > 0 ? "; its " + quoted(others) + " left as " + (others.Count == 1 ? "it was" : "they were") : ""));
    }
    linkReport = string.Join("  ||  ", rows);
    linked = plans.Any(p => p.Item6 == null && p.Item3 != null);

    findings.Add("Family '" + doc.Title + "': " + changed + " link(s) or value(s) changed and " + alreadyLinked
        + " already as asked, on " + matched + " element(s) "
        + (byCategory ? "matching \"" + saidCategory + "\"" + (everySystem ? "" : " on the system \"" + saidSystem + "\"")
            : byForms ? (string.Equals(saidForms, "selected", StringComparison.OrdinalIgnoreCase) ? "selected"
                : "named by id")
            : "- the nested type \"" + saidFamily + " : " + saidType + "\"")
        + " - read back from the family.");
    // VERSION 8: said second, before anything else, because the call did not
    // do all that was asked.
    if (readOnlyLeft.Count > 0)
        findings.Add("NOT ALL LINKED: " + readOnlyLeft.Count + " element(s) were left out, nothing linked on them - "
            + string.Join(", ", readOnlyLeft.Take(20).Select(describe))
            + (readOnlyLeft.Count > 20 ? " and " + (readOnlyLeft.Count - 20) + " more" : "")
            + " - because Revit does not let " + quoted(readOnlyAt.Select(r => r.Item2).Distinct().ToList())
            + " be linked there" + (readOnlyAt.All(r => r.Item4) ? " - it is read-only on them" : "")
            + ". What else was asked is in the report, element by element.");
    if (byNested && changed > 0)
        findings.Add("Every copy of \"" + saidFamily + " : " + saidType + "\" placed in this family follows these "
            + "links; another type of that family does not, until it is linked too.");
    if (plans.Any(p => p.Item6 != null) && changed > 0)
        findings.Add("A Material SET holds that material in every type. Linked to a family material parameter "
            + "instead, its value is picked per type in Family Types - SET_FAMILY_TYPE_VALUES refuses a material "
            + "by name, as its card says.");
    // With one link what the ones left out lack is that link; with more, which
    // one each lacks is named (row 5b-260).
    if (lacking.Count > 0 && asked.Count == 1)
        findings.Add(lacking.Count + " element(s) matched \"all\" but have no \"" + asked[0].Item1
            + "\" that can be linked, and were left alone.");
    else if (lacking.Count > 0)
        findings.Add(lacking.Count + " element(s) matched \"all\" but lack at least one of "
            + quoted(asked.Select(a => a.Item1).ToList()) + " that can be linked, and were left alone - "
            + whatEachLacks() + ".");
    if (plans.Any(p => p.Item3 == null && p.Item5 != null))
        findings.Add("An unlinked parameter keeps the value it had and can be typed into again in Properties.");
    if (changed > 0)
        findings.Add("The links are in the family only. Placed units in a project follow them once the family is "
            + "loaded into that project again, and the family has not been saved.");
}

if (refused != null) findings.Add(refused);
