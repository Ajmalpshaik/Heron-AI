// NOT STANDALONE. Assumes `doc` and `trials` are in scope; leaves `allHeld`,
// `trialResults`, `restored`, `notAFamily`, `refused` and `findings` behind.
//
// VERSION 10 (2026-12-28, row 5b-2533). A FAMILY WITH NOTHING LABELLED HAS A LAST
// LINE OF ITS OWN. With no labelled dimension and no tied connector `allHeld` stays
// false, and the last line sent the modeller to "the trials marked NOT HELD" when
// none was marked. Now it says that no size could be compared.
//
// VERSION 9 (2026-12-27, row 5b-2462). A SOLID THAT IS GONE AT A SIZE IS SAID,
// FIRST. An extrusion whose start and end were one height had no body in that
// trial; Revit gives it no box, so it was not counted, "54 solid(s)" stood where
// the others said 55, and the trial read as held. The solids of every trial and
// every type are held against the family as it was, each by its own id.
//
// VERSION 8 (2026-12-27, issue #2216). `trials` "types", or "types: A; B", puts the
// family in each of its types in turn and reads the finished size there - what is
// left once the voids have cut, as REPORT_FAMILY_FORMS version 10 reads it for the
// current type - then puts its own type back. A read cannot do that: Revit measures
// a type only by being in it. Trials of values are word for word version 7's.
//
// VERSION 7 (2026-12-26, rows 5b-2249 and 5b-2250, issue #1992). A value Revit
// refuses before the trial's others are in is tried again after them, so a size
// that is right as a whole is not refused part-way; and every trial after the
// first starts from the family's own values, put back first.
//
// VERSION 6 (2026-12-21, issue #1992). Row 5b-2254: a name given twice in one
// trial is refused - "A=100; A=150; A=200" was one trial at 100 whose line named
// all three. Row 5b-2242: where a solid stands is held to 0.01 mm, as every
// labelled size is, not to a third of a thousandth, which a redrawn circle does
// not meet - and one that is out is said with how far and on which side. Row
// 5b-2246: a value Revit refuses is named with its parameter.
//
// VERSION 5 (2026-12-15, row 5b-2257, issue #2004): A LABELLED ANGLE'S
// MISMATCH IS SAID IN DEGREES. Version 4 passed every label's reading and value
// through mm(), which takes feet - an angle's are radians, so a dimension at
// 45 degrees printed as about 239 mm - and held it to a length's tolerance.
// The label's kind is read with kindOf; an angle is said in degrees and held
// to 0.01 degrees. The verdict was right before; only the words and numbers move.
//
// VERSION 4 (2026-12-04, row 5b-2160, issue #1746): A DUCT SIZE OR PIPE SIZE
// PARAMETER IS TRIED AS A LENGTH. ADD_FAMILY_CONNECTOR sizes a duct connector
// by Duct Size parameters and a pipe connector by Pipe Size ones, and sends the
// modeller here to check the connector follows through a resize - and version 3
// refused both kinds before any trial. Each holds a length in Revit's feet, so
// millimetres convert as a length's do: `HVACDuctSize` and `PipeSize` on 2020
// and 2021, `SpecTypeId.DuctSize` and `.PipeSize` from 2022. A parameter of a
// kind this card does not try is now refused NAMING that kind - "\"Model\"
// (string) is not a kind of parameter this card tries" - not with the words
// about digits, which answered a value that was digits in millimetres. Which
// kinds are tried is read from `kindsOld`, one list rather than a second copy.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16) and does not open one.
//
// THIS WRITES, AND IS DECLARED MODIFY FOR THAT REASON. A read may not change a
// value and roll it back to measure something - Golden Rule 16 and the recipe
// both say so - and this changes values on purpose. It puts every one back,
// reads them back, and measures the solid against how it started; a family
// that does not come back exactly THROWS, and the host rolls the whole call
// back.
//
// THE SOLID IS MEASURED, NOT THE PLANES. Planes moving prove the dimensions
// work, not that the geometry followed - reported from an earlier family
// build. Each trial reads EVERY solid form's own extent - a neck that moves
// inside a body that does not is invisible in their union - compares every
// labelled dimension with its parameter, and every connector size tied to a
// parameter with that parameter. Labelled planes that moved while no solid
// did is named for what it is: geometry not locked to them. A dimension that
// cannot reach its parameter is a size the family cannot take, and it THROWS
// naming the trial, because at commit it would be lost or kept silently.
//
// EACH TRIAL STARTS FROM THE ORIGINAL VALUES plus only what it names, so the
// trials do not leak into one another. From version 7 the family is put back
// before each trial after the first; before, a trial was written over the last.
//
// A SOLID IS FOLLOWED BY ITS OWN ID - except an ARRAY'S MEMBER THAT REVIT
// REMADE (version 2, 5b-373). When an array's count changes, Revit remakes its
// copies and their ids change with it, so a flex through a labelled count
// came back with the same solids under new ids and was called "not back as it
// was". Every solid whose id survived is still compared with itself; only the
// array members whose ids did not survive are compared by shape - the same
// boxes, matched one to one, at the same tolerance - and the findings say how
// many were judged each way. A solid that is no array's member is never
// matched by shape: its id changing is itself a change.
//
// EVERY NESTED FAMILY IS MEASURED TOO (version 3, 2026-11-20, row 5b-367).
// Seen 2026-10-07 flexing a spring family on Revit 2024: every trial said
// "across 4 solid(s)" - the family's own forms - while the 4 to 8 arrayed
// one-turn families nested in it were never read, so a nested part that failed
// to follow would have passed. Each trial now reads every nested family's own
// box in model coordinates, as a solid's is read, and says how many beside the
// solids. The same judgements hold for them: labelled planes that moved while
// no nested family did is NOT HELD; and after the trials every nested family
// must be back where it started, by its own id - or, for an array's copy Revit
// remade with a new id, by the same box matched one to one, the version 2 rule
// - or the call throws. With nested families and no solid, the solids' "no
// solid did" is not said; with neither, it is said as before. A detail item or
// an annotation has no extent outside its view: it is counted, not measured.
// Like the solids, a single nested family that stays while others move is not
// singled out - only all of them staying, and anything not coming back.

var findings = new List<string>();
var allHeld = false;
var trialResults = new List<string>();
var restored = false;
var notAFamily = false;
string refused = null;

var flags = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static;
var revitAssembly = typeof(Document).Assembly;
var dbNamespace = typeof(Document).Namespace;
var invariant = System.Globalization.CultureInfo.InvariantCulture;
Func<double, string> mm = feet => Math.Round(feet * 304.8, 2).ToString(invariant);
var tolerance = 0.01 / 304.8;
// VERSION 5 (row 5b-2257): an angle is radians in Revit, said in degrees and
// held to 0.01 degrees - LABEL_FAMILY_DIMENSION's angle tolerance.
Func<double, string> degrees = radians => Math.Round(radians * 180.0 / Math.PI, 2).ToString(invariant);
var angleTolerance = 0.01 * Math.PI / 180.0;

// TWO KINDS ARE THE SAME KIND WHATEVER VERSION THEIR IDS CARRY. A ForgeTypeId
// names its version - "...:length-2.0.0" - and plain equality may compare it,
// so a length a template made under an older version would read as some other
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

Func<string, string, object> specNamed = (owner, property) =>
{
    var type = revitAssembly.GetType(dbNamespace + "." + owner);
    var found = type == null ? null : type.GetProperty(property, flags);
    return found == null ? null : found.GetValue(null);
};

var kindsNew = new List<KeyValuePair<string, object>>
{
    new KeyValuePair<string, object>("length",  specNamed("SpecTypeId", "Length")),
    new KeyValuePair<string, object>("angle",   specNamed("SpecTypeId", "Angle")),
    new KeyValuePair<string, object>("number",  specNamed("SpecTypeId", "Number")),
    new KeyValuePair<string, object>("integer", specNamed("SpecTypeId+Int", "Integer")),
    new KeyValuePair<string, object>("yesno",   specNamed("SpecTypeId+Boolean", "YesNo")),
    // VERSION 4: a Duct Size or Pipe Size parameter is a length in Revit's feet.
    new KeyValuePair<string, object>("length",  specNamed("SpecTypeId", "DuctSize")),
    new KeyValuePair<string, object>("length",  specNamed("SpecTypeId", "PipeSize")),
};
var kindsOld = new Dictionary<string, string>
{
    { "Length", "length" }, { "Angle", "angle" }, { "Number", "number" },
    { "Integer", "integer" }, { "YesNo", "yesno" },
    // VERSION 4: Revit 2020 and 2021's names for Duct Size and Pipe Size.
    { "HVACDuctSize", "length" }, { "PipeSize", "length" },
};

Func<FamilyParameter, string> kindOf = p =>
{
    try
    {
        var definition = p.Definition;
        var getDataType = definition.GetType().GetMethod("GetDataType", System.Type.EmptyTypes);
        if (getDataType != null)
        {
            var spec = getDataType.Invoke(definition, null);
            if (spec == null) return "unknown";
            foreach (var entry in kindsNew)
                if (sameKind(entry.Value, spec)) return entry.Key;
            // A ForgeTypeId prints as its CLASS name, so the id string is shown.
            var typeId = spec.GetType().GetProperty("TypeId");
            var id = typeId == null ? null : typeId.GetValue(spec) as string;
            return string.IsNullOrEmpty(id) ? "unnamed" : id;
        }
        var property = definition.GetType().GetProperty("ParameterType");
        var old = property == null ? null : property.GetValue(definition);
        if (old == null) return "unknown";
        string word;
        return kindsOld.TryGetValue(old.ToString(), out word) ? word : old.ToString();
    }
    catch (Exception)
    {
        return "unknown";
    }
};

// ---- RUN WITHOUT REVIT: begin (tests/test_family_tools_widened.py compiles the
// text between these markers, as it is, with no Revit type in it.)
// VERSION 10 (issue #2216): HOW FAR A FINISHED SHAPE REACHES. A reach is X Y Z low
// then high, in feet. `least` is made of points ON the shape, so it is never too
// big; `most` is Revit's own box round it, so it is never too small. The same text
// is in FLEX_FAMILY.
Func<double[]> noReach = () => new[] { double.MaxValue, double.MaxValue, double.MaxValue,
                                       double.MinValue, double.MinValue, double.MinValue };
Action<double[], double, double, double> takeIn = (reach, x, y, z) =>
{
    var p = new[] { x, y, z };
    for (var axis = 0; axis < 3; axis++)
    {
        reach[axis] = Math.Min(reach[axis], p[axis]);
        reach[axis + 3] = Math.Max(reach[axis + 3], p[axis]);
    }
};
// In words: where it reaches, its three sizes, and - where a curved side makes the
// two differ - by how much the points may fall short. `most` null: not known.
Func<double[], double[], string> reachSaid = (least, most) =>
{
    if (least[0] > least[3]) return "";
    Func<double, string> inMm = feet => Math.Round(feet * 304.8, 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
    var said = "X " + inMm(least[0]) + " to " + inMm(least[3]) + ", Y " + inMm(least[1]) + " to " + inMm(least[4])
        + ", Z " + inMm(least[2]) + " to " + inMm(least[5]) + " mm - " + inMm(least[3] - least[0]) + " x "
        + inMm(least[4] - least[1]) + " x " + inMm(least[5] - least[2]) + " mm";
    if (most == null) return said + ", read from points on its faces, so a curved side may read a little small";
    var beyond = Enumerable.Range(0, 3).Max(axis => Math.Max(least[axis] - most[axis], most[axis + 3] - least[axis + 3])) * 304.8;
    return beyond <= 0.05 ? said : said + ", read from points on its faces: a curved side may reach up to "
        + Math.Round(beyond, 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + " mm further";
};
// WHAT THAT SIZE IS MADE OF, after it: the solids counted alone, the joins and cuts,
// the nested parts with a body, what is hidden and so left out, what is counted though
// it may be hidden, and the solids Revit gave no body for. What was not read is said.
Func<int, int, int, int, int, int, string> countedSaid = (alone, joined, parts, hidden, unsure, noBody) =>
{
    var notRead = new List<string>();
    if (noBody > 0) notRead.Add(noBody + " solid(s) or cut(s) Revit gave no body for, so not in this size");
    if (unsure > 0) notRead.Add("whether " + unsure + " of them show at all, a join with a hidden solid in it or a part whose "
        + "Visible Revit did not give, so they are in it");
    if (parts > 0) notRead.Add("whether a nested part's own Visibility Settings show it at Fine, so it is in it");
    var ends = notRead.Count == 0 ? "" : ". NOT READ: " + string.Join("; ", notRead);
    if (alone + joined + parts == 0)
        return hidden == 0 ? ends.TrimStart('.', ' ')
            : "nothing shows at Fine: every solid and nested part here is hidden, by its Visible or its Visibility Settings" + ends;
    return "; voids left out, cuts applied, solids and nested parts as shown at Fine: " + alone + " solid(s) alone, " + joined
        + " join(s) or cut(s), " + parts + " nested 3D part(s)"
        + (hidden > 0 ? ", and " + hidden + " left out as hidden by its Visible or its Visibility Settings" : "") + ends;
};
// ---- RUN WITHOUT REVIT: end

// VERSION 10: one finished body into both reaches. A body of flat faces and
// straight edges needs only its corners. Answers whether `most` still holds: Revit
// gives a body's box in the body's own axes, and one turned against the family's
// would read too big.
Func<Solid, double[], double[], bool> takeBody = (body, least, most) =>
{
    var straight = true;
    foreach (Edge edge in body.Edges)
    {
        var line = edge.AsCurve() is Line;
        straight = straight && line;
        foreach (var p in edge.Tessellate()) takeIn(least, p.X, p.Y, p.Z);
    }
    foreach (Face face in body.Faces)
    {
        if (face is PlanarFace) continue;
        straight = false;
        Mesh mesh = null;
        try { mesh = face.Triangulate(1.0); } catch (Exception) { mesh = null; }
        if (mesh != null) foreach (XYZ p in mesh.Vertices) takeIn(least, p.X, p.Y, p.Z);
    }
    if (straight)
    {
        foreach (Edge edge in body.Edges)
            foreach (var p in edge.Tessellate()) takeIn(most, p.X, p.Y, p.Z);
        return true;
    }
    var box = body.GetBoundingBox();
    if (box == null || !box.Transform.BasisX.IsAlmostEqualTo(XYZ.BasisX) || !box.Transform.BasisY.IsAlmostEqualTo(XYZ.BasisY))
        return false;
    var low = box.Transform.OfPoint(box.Min);
    var high = box.Transform.OfPoint(box.Max);
    takeIn(most, low.X, low.Y, low.Z);
    takeIn(most, high.X, high.Y, high.Z);
    return true;
};
// Every body an element shows, a nested family's own included. A void has none.
Func<GeometryElement, List<Solid>> shownBodies = null;
shownBodies = geometry =>
{
    var bodies = new List<Solid>();
    if (geometry == null) return bodies;
    foreach (GeometryObject piece in geometry)
    {
        var body = piece as Solid;
        var placed = piece as GeometryInstance;
        if (body != null && body.Volume > 0) bodies.Add(body);
        else if (placed != null) bodies.AddRange(shownBodies(placed.GetInstanceGeometry()));
    }
    return bodies;
};
// The two reaches of what a geometry shows: `least`, and `most` or null.
Func<GeometryElement, Tuple<double[], double[]>> reachOf = geometry =>
{
    var least = noReach();
    var most = noReach();
    var known = true;
    foreach (var body in shownBodies(geometry)) known = takeBody(body, least, most) && known;
    return Tuple.Create(least, known ? most : null);
};
Func<Element, bool?> hiddenNow = e =>
{
    // Its Visible is off, or its Visibility Settings leave Fine out. Null when Revit gives
    // no Visible, or none of a solid's settings; a nested part's settings it never gives.
    try
    {
        var visible = e.get_Parameter(BuiltInParameter.IS_VISIBLE_PARAM);
        var known = visible != null && visible.StorageType == StorageType.Integer;
        if (known && visible.AsInteger() == 0) return true;
        var form = e as GenericForm;
        var shown = form == null ? null : form.GetVisibility();
        if (shown != null && !shown.IsShownInFine) return true;
        return known && (form == null || shown != null) ? (bool?)false : null;
    }
    catch (Exception) { return null; }
};
// THE FINISHED SIZE OF THE WHOLE FAMILY, in the type it is in now: the solids as
// they are left once cut and joined, and every nested family, all read at Fine. Voids
// are left out, and so is what Revit says is hidden, which is counted. A join or cut
// is hidden when every solid in it is; with only some hidden, whether it still shows
// them is not read, and said. Empty when there is nothing.
Func<string> finishedNow = () =>
{
    var shapes = new List<Tuple<double[], double[]>>();
    var hidden = 0;
    var unsure = 0;
    var noBody = 0;
    var fine = new Options { DetailLevel = ViewDetailLevel.Fine };
    Action<GeometryElement, bool?, bool> add = (geometry, off, mayBe2D) =>
    {
        var reach = reachOf(geometry);
        var body = reach.Item1[0] <= reach.Item1[3];
        // A nested part may be 2D only, so one with no body is no miss.
        if (!body && mayBe2D) return;
        if (off == true) hidden++;
        else if (!body) noBody++;
        else
        {
            shapes.Add(reach);
            if (off == null) unsure++;
        }
    };
    foreach (var f in new FilteredElementCollector(doc).OfClass(typeof(GenericForm)).Cast<GenericForm>()
        .Where(f => f.IsSolid && f.Combinations.IsEmpty))
        add(f.get_Geometry(fine), hiddenNow(f), false);
    var alone = shapes.Count;
    foreach (var c in new FilteredElementCollector(doc).OfClass(typeof(GeomCombination)).Cast<GeomCombination>())
    {
        var solidsIn = c.AllMembers.Cast<CombinableElement>().OfType<GenericForm>().Where(m => m.IsSolid).Select(m => hiddenNow(m)).ToList();
        if (solidsIn.Count == 0) continue;
        add(c.get_Geometry(fine), solidsIn.All(h => h == true) ? true : solidsIn.All(h => h == false) ? (bool?)false : null, false);
    }
    var joined = shapes.Count - alone;
    foreach (var nested in new FilteredElementCollector(doc).OfClass(typeof(FamilyInstance)).Cast<FamilyInstance>())
        add(nested.get_Geometry(fine), hiddenNow(nested), true);
    var counted = countedSaid(alone, joined, shapes.Count - alone - joined, hidden, unsure, noBody);
    if (shapes.Count == 0) return counted;

    var least = noReach();
    var most = noReach();
    foreach (var shape in shapes)
    {
        takeIn(least, shape.Item1[0], shape.Item1[1], shape.Item1[2]);
        takeIn(least, shape.Item1[3], shape.Item1[4], shape.Item1[5]);
        if (shape.Item2 == null) continue;
        takeIn(most, shape.Item2[0], shape.Item2[1], shape.Item2[2]);
        takeIn(most, shape.Item2[3], shape.Item2[4], shape.Item2[5]);
    }
    return reachSaid(least, shapes.Any(s => s.Item2 == null) ? null : most) + counted;
};
// ---- END OF WHAT IS IN REPORT_FAMILY_FORMS TOO, word for word

// ---- RUN WITHOUT REVIT: begin
// VERSION 8 (issue #2216): EVERY TYPE, OR THE ONES NAMED. "types" is every type of
// the family, "types: A; B" those. Null when it is neither, an empty list for every
// type. Neither could be a trial before: there is no "=" in the one, and Revit
// allows no ":" in a parameter's name.
Func<string, List<string>> typesAsked = asked =>
{
    var text = (asked ?? "").Trim();
    if (!text.StartsWith("types", StringComparison.OrdinalIgnoreCase)) return null;
    var rest = text.Substring(5).Trim();
    if (rest.Length == 0) return new List<string>();
    if (rest[0] != ':') return null;
    return rest.Substring(1).Split(';').Select(n => n.Trim()).Where(n => n.Length > 0).Distinct().ToList();
};
// ---- RUN WITHOUT REVIT: end

// ---------------------------------------------------------------------------
// READ THE TRIALS, AND CHECK THEM ALL BEFORE THE FIRST WRITE
// ---------------------------------------------------------------------------

// VERSION 8 (issue #2216): the types to put the family through, one after another.
var throughTypes = new List<FamilyType>();
var namedTypes = typesAsked(trials);
Func<FamilyType, string> typeSaid = t => string.IsNullOrWhiteSpace(t.Name) ? "the unnamed type" : "type \"" + t.Name + "\"";

// Each trial: (parameter, value in Revit's own unit, as typed).
var planned = new List<List<Tuple<FamilyParameter, object, string>>>();
var touched = new Dictionary<string, FamilyParameter>();
var originals = new Dictionary<string, object>();

if (!doc.IsFamilyDocument)
{
    notAFamily = true;
    refused = "The document in front is a project, not a family open in the Family Editor, so there is "
        + "nothing to flex. Open the family first.";
}
else if (doc.FamilyManager.CurrentType == null)
{
    refused = "This family has no type yet, so there are no values to flex from or put back. "
        + "SET_FAMILY_TYPE_VALUES makes the first type.";
}
else if (string.IsNullOrEmpty(trials) || trials.Trim().Length == 0)
{
    refused = "No sizes were given to try - \"Width=900; Depth=500 | Width=400; Depth=700\", a pipe "
        + "between trials.";
}
else if (namedTypes != null)
{
    var all = doc.FamilyManager.Types.Cast<FamilyType>().ToList();
    var names = string.Join(", ", all.Take(40).Select(t => "\"" + t.Name + "\"")) + (all.Count > 40 ? ", ..." : "");
    var unknown = namedTypes.Where(n => !all.Any(t => t.Name == n)).ToList();
    throughTypes = namedTypes.Count == 0 ? all : all.Where(t => namedTypes.Contains(t.Name)).ToList();
    if (unknown.Count > 0)
        refused = "Nothing was tried. This family has no type named " + string.Join(", ", unknown.Select(n => "\"" + n + "\""))
            + " - capitals count. Its types: " + names + ".";
    else if (trials.Contains(":") && namedTypes.Count == 0)
        refused = "Nothing was tried. No type is named after \"types:\" - \"types\" alone is every type. Its types: " + names + ".";
    else if (throughTypes.Count > 40)
        refused = "Nothing was tried. " + throughTypes.Count + " types, and forty is the most one call goes through - each "
            + "one regenerates the whole family. Name them, \"types: A; B\". Its first types: " + names + ".";
    if (refused != null) throughTypes.Clear();
}
else
{
    var fm = doc.FamilyManager;
    var current = fm.CurrentType;
    var problems = new List<string>();
    // DOES THIS PARAMETER HAVE A FORMULA. Asked of the formula itself: Revit 2024 answered
    // IsDeterminedByFormula false for a length with one (2026-12-27).
    Func<FamilyParameter, bool> hasFormula = p => !string.IsNullOrEmpty(p.Formula) || p.IsDeterminedByFormula;
    var pieces = trials.Split('|').Select(t => t.Trim()).Where(t => t.Length > 0).ToList();

    if (pieces.Count > 10)
        problems.Add(pieces.Count + " trials were given. Ten is the most one flex tries - each one "
            + "regenerates the whole family.");

    foreach (var piece in pieces)
    {
        var trial = new List<Tuple<FamilyParameter, object, string>>();

        foreach (var entry in piece.Split(';').Select(e => e.Trim()).Where(e => e.Length > 0))
        {
            var split = entry.IndexOf('=');
            if (split <= 0) { problems.Add("\"" + entry + "\" is not name=value."); continue; }

            var name = entry.Substring(0, split).Trim();
            var text = entry.Substring(split + 1).Trim();
            var p = fm.get_Parameter(name);

            if (p == null) { problems.Add("\"" + name + "\" is not a parameter of this family."); continue; }
            if (hasFormula(p)) { problems.Add("\"" + name + "\" is driven by the formula \"" + p.Formula + "\" and cannot be flexed directly - flex what the formula reads."); continue; }
            if (p.IsReporting) { problems.Add("\"" + name + "\" is a reporting parameter - it is read off the geometry, not flexed."); continue; }

            var kindWord = kindOf(p);
            double number;
            var isNumber = double.TryParse(text, System.Globalization.NumberStyles.Float, invariant, out number)
            && !double.IsNaN(number) && !double.IsInfinity(number);
            object value = null;

            if (kindWord == "length" && isNumber) value = number / 304.8;
            else if (kindWord == "angle" && isNumber) value = number * Math.PI / 180.0;
            else if (kindWord == "number" && isNumber) value = number;
            else if (kindWord == "integer" && isNumber && Math.Abs(number - Math.Round(number)) < 1e-9) value = (int)Math.Round(number);
            else if (kindWord == "yesno")
            {
                var lowered = text.ToLowerInvariant();
                if (lowered == "true" || lowered == "yes" || lowered == "1") value = 1;
                else if (lowered == "false" || lowered == "no" || lowered == "0") value = 0;
            }

            if (value == null)
            {
                // A kind it tries is one kindsOld maps a name to - one list, not a second copy.
                var tried = kindsOld.ContainsValue(kindWord);
                // From Revit 2022 an untried kind comes back as its spec id
                // ("autodesk.spec:spec.string-2.0.0"): show only its own word ("string").
                var shown = kindWord;
                var colon = shown.LastIndexOf(':');
                if (colon >= 0) shown = shown.Substring(colon + 1);
                if (shown.StartsWith("spec.")) shown = shown.Substring(5);
                var dash = shown.IndexOf('-');
                if (dash > 0) shown = shown.Substring(0, dash);
                problems.Add(tried
                    ? "\"" + text + "\" cannot be tried for \"" + name + "\" (" + kindWord + ") - a "
                        + "length is millimetres, digits only; an angle degrees; a yes/no true or false."
                    : "\"" + name + "\" (" + shown + ") is not a kind of parameter this card tries - "
                        + "it tries lengths (with Duct Size and Pipe Size), angles, numbers, integers "
                        + "and yes/no. Flex it by hand in Family Types.");
                continue;
            }

            // THE ORIGINAL, taken once, in the unit Revit holds it in.
            if (!touched.ContainsKey(name))
            {
                if (!current.HasValue(p)) { problems.Add("\"" + name + "\" has no value in type \"" + current.Name + "\", so there would be nothing to put back."); continue; }
                touched[name] = p;
                originals[name] = value is double ? (object)current.AsDouble(p).Value : (object)current.AsInteger(p).Value;
            }

            // VERSION 6 (row 5b-2254): the trial would use the first and drop
            // the rest.
            var twice = trial.FirstOrDefault(t => t.Item1.Id == p.Id);
            if (twice != null)
            {
                problems.Add("\"" + name + "\" is given twice in one trial (" + twice.Item3 + " and " + name + "="
                    + text + "). Put a pipe between trials - \"" + twice.Item3 + " | " + name + "=" + text + "\".");
                continue;
            }
            trial.Add(Tuple.Create(p, value, name + "=" + text));
        }

        if (trial.Count > 0) planned.Add(trial);
    }

    if (problems.Count > 0) refused = "Nothing was tried. " + string.Join(" ", problems);
    else if (planned.Count == 0) refused = "No sizes were given to try.";
}

// ---------------------------------------------------------------------------
// FLEX
// ---------------------------------------------------------------------------

if (refused == null)
{
    var fm = doc.FamilyManager;

    // WHAT THE FAMILY READS NOW, as one snapshot:
    //   Item1  the union of every solid's extent - what the report shows
    //   Item2  each solid form's OWN extent, by its unique id - what is judged.
    //          A neck that moves inside a body that does not is invisible in
    //          the union, and a flex judged on the union would call a
    //          correctly locked neck "not locked"
    //   Item3  labelled dimensions that disagree with their parameter
    //   Item4  tied connector sizes that disagree with their parameter
    //   Item5  how many labels and ties were checked
    //   Item6  each labelled dimension's reading, to see whether planes moved
    //   Item7  the unique ids of every array's members, and of the forms in
    //          them - every member, the original too, is a model group (5b-358)
    Func<Tuple<double[], Dictionary<string, double[]>, List<string>, List<string>, int, Dictionary<string, double>, HashSet<string>>> measure = () =>
    {
        double[] union = null;
        var boxes = new Dictionary<string, double[]>();
        var everything = new FilteredElementCollector(doc).WhereElementIsNotElementType().ToElements();
        var arrayed = new HashSet<string>();
        foreach (var array in everything.OfType<BaseArray>())
        {
            var memberIds = new List<ElementId>();
            try { memberIds.AddRange(array.GetOriginalMemberIds()); } catch (Exception) { }
            try { memberIds.AddRange(array.GetCopiedMemberIds()); } catch (Exception) { }
            foreach (var id in memberIds)
            {
                var member = doc.GetElement(id);
                if (member == null) continue;
                arrayed.Add(member.UniqueId);
                var group = member as Group;
                if (group == null) continue;
                foreach (var inner in group.GetMemberIds())
                {
                    var held = doc.GetElement(inner);
                    if (held != null) arrayed.Add(held.UniqueId);
                }
            }
        }
        var forms = everything.OfType<GenericForm>().Where(f => f.IsSolid).ToList();
        foreach (var form in forms)
        {
            var bounds = form.get_BoundingBox(null);
            if (bounds == null) continue;
            var own = new[] { bounds.Min.X, bounds.Min.Y, bounds.Min.Z, bounds.Max.X, bounds.Max.Y, bounds.Max.Z };
            boxes[form.UniqueId] = own;
            if (union == null) union = (double[])own.Clone();
            else
            {
                for (var k = 0; k < 3; k++) union[k] = Math.Min(union[k], own[k]);
                for (var k = 3; k < 6; k++) union[k] = Math.Max(union[k], own[k]);
            }
        }

        var dimensionMisses = new List<string>();
        var portMisses = new List<string>();
        var checks = 0;
        var labels = new Dictionary<string, double>();
        var type = fm.CurrentType;

        foreach (var dimension in new FilteredElementCollector(doc).OfClass(typeof(Dimension)).Cast<Dimension>())
        {
            FamilyParameter label = null;
            try { label = dimension.FamilyLabel; } catch (Exception) { }
            if (label == null) continue;
            var reads = dimension.Value;
            var holds = type.AsDouble(label);
            if (!reads.HasValue || !holds.HasValue) continue;
            checks++;
            labels[dimension.UniqueId] = reads.Value;
            // VERSION 5 (row 5b-2257): an ANGLE label reads and holds radians,
            // so it is compared within 0.01 degrees and said in degrees - not
            // passed through mm(), which takes feet.
            if (kindOf(label) == "angle")
            {
                if (Math.Abs(reads.Value - holds.Value) > angleTolerance)
                    dimensionMisses.Add("the angle labelled " + label.Definition.Name + " reads " + degrees(reads.Value)
                        + " degrees and the parameter holds " + degrees(holds.Value) + " degrees");
            }
            else if (Math.Abs(reads.Value - holds.Value) > tolerance)
                dimensionMisses.Add("the dimension labelled " + label.Definition.Name + " reads " + mm(reads.Value)
                    + " mm and the parameter holds " + mm(holds.Value) + " mm");
        }

        var sized = new[]
        {
            Tuple.Create(BuiltInParameter.CONNECTOR_WIDTH, "width"),
            Tuple.Create(BuiltInParameter.CONNECTOR_HEIGHT, "height"),
            Tuple.Create(BuiltInParameter.CONNECTOR_DIAMETER, "diameter"),
        };
        foreach (var port in new FilteredElementCollector(doc).OfClass(typeof(ConnectorElement)).Cast<ConnectorElement>())
        {
            foreach (var tie in sized)
            {
                var ownParameter = port.get_Parameter(tie.Item1);
                if (ownParameter == null) continue;
                FamilyParameter driver = null;
                try { driver = fm.GetAssociatedFamilyParameter(ownParameter); } catch (Exception) { }
                if (driver == null) continue;
                var holds = type.AsDouble(driver);
                if (!holds.HasValue) continue;
                checks++;
                var reads = ownParameter.AsDouble();
                if (Math.Abs(reads - holds.Value) > tolerance)
                    portMisses.Add("a connector's " + tie.Item2 + " reads " + mm(reads) + " mm and "
                        + driver.Definition.Name + " holds " + mm(holds.Value) + " mm");
            }
        }

        return Tuple.Create(union, boxes, dimensionMisses, portMisses, checks, labels, arrayed);
    };

    // VERSION 9 (row 5b-2462): every solid by its unique id - what to call it, and
    // "body", "none" (no extent, or no volume) or "hidden" (its Visible is off, so
    // its body is not asked for). The volume is read only of a solid that shows at
    // Fine and is not joined or cut: Revit may give the body of one that is to the join.
    Func<Dictionary<string, string[]>> solidsNow = () =>
    {
        var read = new Dictionary<string, string[]>();
        var atFine = new Options { DetailLevel = ViewDetailLevel.Fine };
        foreach (var form in new FilteredElementCollector(doc).OfClass(typeof(GenericForm)).Cast<GenericForm>().Where(f => f.IsSolid))
        {
            var visible = form.get_Parameter(BuiltInParameter.IS_VISIBLE_PARAM);
            var state = "body";
            if (visible != null && visible.StorageType == StorageType.Integer && visible.AsInteger() == 0) state = "hidden";
            else if (form.get_BoundingBox(null) == null) state = "none";
            else if (form.Combinations.IsEmpty && hiddenNow(form) == false && shownBodies(form.get_Geometry(atFine)).Count == 0)
                state = "none";
            read[form.UniqueId] = new[] { form.GetType().Name + " id " + form.Id, state };
        }
        return read;
    };
    // ---- RUN WITHOUT REVIT: begin (tests/test_flex_lost_solid.py compiles the text
    // between these markers, as it is, with no Revit type in it.)
    // What is gone and what is new, in words; empty when neither. A hidden solid is
    // neither. An array whose count follows the size makes and deletes copies: one of
    // those that came or went whole is no fault, one that stayed with no body is.
    Func<Dictionary<string, string[]>, Dictionary<string, string[]>, HashSet<string>, HashSet<string>, string> solidsChanged =
        (before, after, arrayedBefore, arrayedAfter) =>
    {
        Func<IEnumerable<string>, string, string, string> say = (names, one, many) =>
        {
            var all = names.ToList();
            return all.Count == 0 ? "" : all.Count + (all.Count == 1 ? " solid " + one : " solids " + many) + " ("
                + string.Join(", ", all.Take(10)) + (all.Count > 10 ? " and " + (all.Count - 10) + " more" : "") + ")";
        };
        var gone = say(before.Where(s => s.Value[1] != "none"
                && (after.ContainsKey(s.Key) ? after[s.Key][1] == "none" : !arrayedBefore.Contains(s.Key)))
            .Select(s => s.Value[0]), "DISAPPEARS", "DISAPPEAR");
        var made = say(after.Where(s => s.Value[1] == "body"
                && (before.ContainsKey(s.Key) ? before[s.Key][1] == "none" : !arrayedAfter.Contains(s.Key)))
            .Select(s => s.Value[0]), "APPEARS", "APPEAR");
        return gone + (gone.Length > 0 && made.Length > 0 ? ", " : "")
            + (made.Length > 0 ? made + " that had no body in the family as it was" : "");
    };
    // ---- RUN WITHOUT REVIT: end

    // VERSION 3 (row 5b-367): each NESTED FAMILY's own box, by its unique id,
    // in model coordinates - read as a solid's is. One with no extent to read -
    // a detail item or an annotation, outside its view - is counted in
    // `unmeasuredNested`, not measured.
    var unmeasuredNested = 0;
    Func<Dictionary<string, double[]>> measureNested = () =>
    {
        var boxes = new Dictionary<string, double[]>();
        var none = 0;
        foreach (var nested in new FilteredElementCollector(doc).OfClass(typeof(FamilyInstance)).Cast<FamilyInstance>())
        {
            BoundingBoxXYZ bounds = null;
            try { bounds = nested.get_BoundingBox(null); } catch (Exception) { bounds = null; }
            if (bounds == null) { none++; continue; }
            boxes[nested.UniqueId] = new[] { bounds.Min.X, bounds.Min.Y, bounds.Min.Z, bounds.Max.X, bounds.Max.Y, bounds.Max.Z };
        }
        unmeasuredNested = none;
        return boxes;
    };
    Func<Dictionary<string, double[]>, double[]> unionOf = boxes =>
    {
        double[] union = null;
        foreach (var own in boxes.Values)
        {
            if (union == null) { union = (double[])own.Clone(); continue; }
            for (var k = 0; k < 3; k++) union[k] = Math.Min(union[k], own[k]);
            for (var k = 3; k < 6; k++) union[k] = Math.Max(union[k], own[k]);
        }
        return union;
    };
    Func<int, string> nestedFamilies = k => k + (k == 1 ? " nested family" : " nested families");

    Func<double[], string> sizeOf = box => mm(box[3] - box[0]) + " x " + mm(box[4] - box[1]) + " x " + mm(box[5] - box[2])
          + " mm, centre X " + mm((box[0] + box[3]) / 2) + " Y " + mm((box[1] + box[4]) / 2)
          + ", base Z " + mm(box[2]);
    Func<double[], string> describe = box => box == null ? "no solid geometry" : "solid " + sizeOf(box);

    Func<double[], double[], bool> sameBox = (first, second) =>
    {
        if (first == null || second == null) return first == null && second == null;
        for (var i = 0; i < 6; i++) if (Math.Abs(first[i] - second[i]) > tolerance) return false;
        return true;
    };
    // VERSION 6 (row 5b-2242): which side is furthest out, where it was, where
    // it is and by how much - at a precision that shows a small one.
    Func<double[], double[], string> howFarOut = (was, now) =>
    {
        if (was == null || now == null) return "";
        var sides = new[] { "lowest X", "lowest Y", "lowest Z", "highest X", "highest Y", "highest Z" };
        var worst = 0;
        for (var i = 1; i < 6; i++)
            if (Math.Abs(now[i] - was[i]) > Math.Abs(now[worst] - was[worst])) worst = i;
        Func<double, string> fine = feet => Math.Round(feet * 304.8, 4).ToString(invariant);
        return ": its " + sides[worst] + " was " + fine(was[worst]) + " mm and is " + fine(now[worst])
            + " mm, " + fine(Math.Abs(now[worst] - was[worst])) + " mm out";
    };

    // Every one where it was, by its own id - and none appearing or vanishing.
    // Answers: the same or not; how many were compared by their own id; how
    // many array members Revit remade were matched by shape; and, when not the
    // same, what differed in words. `nested` (version 3) words it for nested
    // families; the solids' words are version 2's.
    Func<Dictionary<string, double[]>, Dictionary<string, double[]>, HashSet<string>, HashSet<string>, bool,
         Tuple<bool, int, int, string>> compareBoxes = (first, second, arrayedBefore, arrayedAfter, nested) =>
    {
        Func<int, string> some = k => nested ? nestedFamilies(k) : k + " solid(s)";
        if (first.Count != second.Count)
            return Tuple.Create(false, 0, 0, some(second.Count) + " where there were " + first.Count);

        var byId = 0;
        foreach (var entry in first)
        {
            if (!second.ContainsKey(entry.Key)) continue;
            if (!sameBox(entry.Value, second[entry.Key]))
                return Tuple.Create(false, byId, 0, (nested ? "the nested family " : "the solid ") + entry.Key
                    + " is not where it was" + howFarOut(entry.Value, second[entry.Key]));
            byId++;
        }

        // THE IDS THAT DID NOT SURVIVE - matched by shape only when every one,
        // before and after, is an array's member.
        var gone = first.Keys.Where(k => !second.ContainsKey(k)).ToList();
        var made = second.Keys.Where(k => !first.ContainsKey(k)).ToList();
        if (gone.Count == 0) return Tuple.Create(true, byId, 0, "");
        var loose = gone.Where(k => !arrayedBefore.Contains(k)).Concat(made.Where(k => !arrayedAfter.Contains(k))).ToList();
        if (loose.Count > 0)
            return Tuple.Create(false, byId, 0, some(loose.Count) + (nested && loose.Count == 1 ? " that is" : " that are")
                + " no array's member came back under a different id - " + string.Join(", ", loose.Take(3))
                + (loose.Count > 3 ? ", ..." : ""));

        var unmatched = made.Select(k => second[k]).ToList();
        foreach (var key in gone)
        {
            var match = unmatched.FirstOrDefault(box => sameBox(first[key], box));
            if (match == null)
                return Tuple.Create(false, byId, 0, "an array member Revit remade is not where one was: "
                    + (nested ? "a nested family " + sizeOf(first[key]) : describe(first[key])) + " has no match among "
                    + "the " + made.Count + " remade");
            unmatched.Remove(match);
        }
        return Tuple.Create(true, byId, gone.Count, "");
    };
    Func<Tuple<double[], Dictionary<string, double[]>, List<string>, List<string>, int, Dictionary<string, double>, HashSet<string>>,
         Tuple<double[], Dictionary<string, double[]>, List<string>, List<string>, int, Dictionary<string, double>, HashSet<string>>,
         Tuple<bool, int, int, string>> compareForms = (before, after) =>
        compareBoxes(before.Item2, after.Item2, before.Item7, after.Item7, false);

    // ---- RUN WITHOUT REVIT: begin (tests/test_flex_order.py compiles the text
    // between these markers, as it is, with no Revit type in it.)
    // VERSION 7 (row 5b-2249): REVIT SOLVES THE FAMILY AT EVERY VALUE WRITTEN, and
    // has no call that takes several at once - so a size it refuses before the
    // others are in may be fine after them. Every value is written in turn; one
    // refused is put off and tried again after the rest, for as long as a round
    // gets at least one more in. `write` gives null when a value is in, or why it
    // is not. Back come the ones in, in the order they went in, the ones still
    // refused, and the first refusal of the last round.
    Func<int, Func<int, string>, Tuple<List<int>, List<int>, string>> writeInTurn = (count, write) =>
    {
        var wrote = new List<int>();
        var waiting = Enumerable.Range(0, count).ToList();
        while (waiting.Count > 0)
        {
            var still = new List<int>();
            var first = "";
            foreach (var at in waiting)
            {
                var why = write(at);
                if (why == null) { wrote.Add(at); continue; }
                if (still.Count == 0) first = why;
                still.Add(at);
            }
            if (still.Count == waiting.Count) return Tuple.Create(wrote, still, first);
            waiting = still;
        }
        return Tuple.Create(wrote, waiting, "");
    };
    // ---- RUN WITHOUT REVIT: end

    // Writes every touched parameter: the trial's value where it names one,
    // the original everywhere else. Each value goes in a SubTransaction of its
    // own, so a refused one leaves nothing half solved behind it.
    var cannotTake = " That size is one the family cannot take.";
    var closing = cannotTake;
    Action<List<Tuple<FamilyParameter, object, string>>> apply = trial =>
    {
        closing = cannotTake;
        var entries = touched.ToList();
        Func<int, string> nameAndValue = at =>
        {
            var parameter = entries[at].Value;
            var named = trial == null ? null : trial.FirstOrDefault(t => t.Item1.Id == parameter.Id);
            var value = named != null ? named.Item2 : originals[entries[at].Key];
            var kind = kindOf(parameter);
            return "\"" + parameter.Definition.Name + "\" at " + (kind == "length" ? mm((double)value) + " mm"
                    : kind == "angle" ? degrees((double)value) + " degrees" : Convert.ToString(value, invariant))
                + (named == null ? " (its own value, put back)" : "");
        };
        var went = writeInTurn(entries.Count, at =>
        {
            var parameter = entries[at].Value;
            var named = trial == null ? null : trial.FirstOrDefault(t => t.Item1.Id == parameter.Id);
            var value = named != null ? named.Item2 : originals[entries[at].Key];
            var one = new SubTransaction(doc);
            one.Start();
            try
            {
                if (value is double) fm.Set(parameter, (double)value);
                else fm.Set(parameter, (int)value);
                one.Commit();
                return null;
            }
            catch (Exception ex)
            {
                if (one.HasStarted() && !one.HasEnded()) one.RollBack();
                return ex.Message;
            }
        });
        if (went.Item2.Count == 0) return;
        // VERSION 6 (row 5b-2246): the refusal names the parameter and the value,
        // which Revit's own words do not. VERSION 7: and what was in before it.
        if (went.Item2.Count > 1)
            closing = " Revit solves the family at each value written, and these refuse one another whichever goes "
                + "first - so this is a size the family cannot take, or one it cannot reach a value at a time. Type "
                + "them all in Family Types and press Apply once to tell which.";
        throw new InvalidOperationException("Revit refused " + nameAndValue(went.Item2[0]) + ": " + went.Item3
            + (went.Item2.Count > 1 ? " Also refused: " + string.Join(", ", went.Item2.Skip(1).Select(nameAndValue)) + "."
                : "")
            + (went.Item1.Count > 0 ? " Already in: " + string.Join(", ", went.Item1.Select(nameAndValue)) + "." : ""));
    };

    var start = measure();
    var startNested = measureNested();
    var startSolids = solidsNow();
    var doNotWork = new List<string>();                 // VERSION 9: the sizes and types that lose or gain a solid
    const string NotItsSolids = "that is not the family's own set of solids, so it does not work there";
    var notMeasured = unmeasuredNested;
    var every = true;
    var number = 0;

    // VERSION 8 (issue #2216): THROUGH THE TYPES, reading the finished size in each.
    // The family's own type is put back below, with the values.
    var ownType = fm.CurrentType;
    foreach (var type in throughTypes)
    {
        try
        {
            if (fm.CurrentType.Name != type.Name) fm.CurrentType = type;
            doc.Regenerate();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Revit would not put the family in " + typeSaid(type) + ": " + ex.Message
                + " NOTHING from this was kept. " + (trialResults.Count > 0 ? "Before it: " + string.Join(" / ", trialResults) : ""));
        }
        var now = measure();
        if (now.Item3.Count > 0)
            throw new InvalidOperationException("The family could not be solved in " + typeSaid(type) + ": "
                + string.Join("; ", now.Item3) + ". NOTHING from this was kept. "
                + (trialResults.Count > 0 ? "Before it: " + string.Join(" / ", trialResults) : ""));
        var misses = new List<string>(now.Item4);
        var changed = solidsChanged(startSolids, solidsNow(), start.Item7, now.Item7);
        if (changed.Length > 0) { misses.Insert(0, NotItsSolids); doNotWork.Add(typeSaid(type) + ": " + changed); }
        if (misses.Count > 0) every = false;
        var finished = finishedNow();
        trialResults.Add("In " + typeSaid(type) + ": " + (changed.Length > 0 ? changed + "; " : "")
            + (finished.Length > 0 ? finished : "no 3D to measure") + "; "
            + (now.Item5 - now.Item4.Count) + " of " + now.Item5 + " driven sizes read their parameters"
            + (misses.Count > 0 ? " - NOT HELD: " + string.Join("; ", misses) : ""));
    }

    foreach (var trial in planned)
    {
        number++;
        var said = string.Join(", ", trial.Select(t => t.Item3));

        // VERSION 7 (row 5b-2250): BACK TO THE FAMILY'S OWN VALUES BEFORE THE NEXT
        // TRIAL, as the card says. Version 6 wrote trial 2 over trial 1, so a
        // value of trial 1's still in place could refuse one of trial 2's. Where
        // Revit will not put them back first, the trial is written over the one
        // before it, as in version 6, and its line says so.
        var over = "";
        if (number > 1)
        {
            var between = new SubTransaction(doc);
            between.Start();
            var rebuilding = false;
            try
            {
                apply(null);
                rebuilding = true;
                doc.Regenerate();
                between.Commit();
            }
            catch (Exception ex)
            {
                if (between.HasStarted() && !between.HasEnded()) between.RollBack();
                // VERSION 8: a family Revit could not REBUILD may not be read or
                // changed after that, says its reference - so no further trial.
                if (rebuilding)
                    throw new InvalidOperationException("Before trial " + number + " the family's own values went back and Revit "
                        + "could not rebuild it with them: " + ex.Message + " NOTHING from this flex was kept. Trials: "
                        + string.Join(" / ", trialResults));
                over = " (written over trial " + (number - 1) + ", because Revit would not put the family's own values "
                    + "back first: " + ex.Message + ")";
            }
        }

        try
        {
            apply(trial);
            closing = cannotTake;
            doc.Regenerate();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Trial " + number + " (" + said + ") broke the family" + over
                + ": " + ex.Message + closing + " NOTHING from this flex was kept. "
                + (trialResults.Count > 0 ? "Before it: " + string.Join(" / ", trialResults) : ""));
        }

        var now = measure();
        var nowNested = measureNested();

        // A LABELLED DIMENSION THAT DID NOT REACH ITS PARAMETER is a size the
        // constraints cannot take. Revit may post it as a warning the host
        // dismisses, or as an error that rolls everything back at commit and
        // loses which trial it was - so it is thrown HERE, naming the trial.
        if (now.Item3.Count > 0)
            throw new InvalidOperationException("Trial " + number + " (" + said + ") could not be solved" + over + ": "
                + string.Join("; ", now.Item3) + ". That size is one the family cannot take. NOTHING from "
                + "this flex was kept. " + (trialResults.Count > 0 ? "Before it: " + string.Join(" / ", trialResults) : ""));

        var misses = new List<string>(now.Item4);
        var changed = solidsChanged(startSolids, solidsNow(), start.Item7, now.Item7);
        if (changed.Length > 0) { misses.Insert(0, NotItsSolids); doNotWork.Add("trial " + number + " (" + said + "): " + changed); }
        var formsMoved = !compareForms(start, now).Item1;
        // VERSION 3 (row 5b-367): the nested families, judged as the solids are.
        var anyNested = startNested.Count > 0 || nowNested.Count > 0;
        var nestedMoved = !compareBoxes(startNested, nowNested, start.Item7, now.Item7, true).Item1;

        // PLANES MOVED AND NO SOLID DID: the failure a flex exists for. With
        // nested families and no solid, it is theirs to answer, below.
        var planesMoved = now.Item6.Any(l => start.Item6.ContainsKey(l.Key)
                                          && Math.Abs(start.Item6[l.Key] - l.Value) > tolerance);
        if (planesMoved && !formsMoved && (start.Item2.Count > 0 || !anyNested))
            misses.Add("the labelled planes moved and no solid did - the geometry is not locked to them");
        if (planesMoved && anyNested && !nestedMoved)
            misses.Add("the labelled planes moved and " + (startNested.Count == 1 ? "the one nested family did not"
                : "none of the " + startNested.Count + " nested families did") + " - "
                + (startNested.Count == 1 ? "it is" : "they are") + " not locked to them");

        if (now.Item5 == 0 && !formsMoved && !nestedMoved)
            misses.Add("nothing in this family is driven by these parameters - no labelled dimension, no "
                + "tied connector, and no solid " + (anyNested ? "or nested family " : "") + "moved");

        if (misses.Count > 0) every = false;

        var nestedUnion = unionOf(nowNested);
        trialResults.Add("Trial " + number + " (" + said + ")" + over + ": " + (changed.Length > 0 ? changed + "; " : "")
            + describe(now.Item1) + " across "
            + now.Item2.Count + " solid(s)"
            + (anyNested ? " and " + nestedFamilies(nowNested.Count)
                + (nestedUnion == null ? "" : " (together " + sizeOf(nestedUnion) + ")") : "")
            + "; " + (now.Item5 - now.Item4.Count) + " of " + now.Item5
            + " driven sizes read their parameters"
            + (misses.Count > 0 ? " - NOT HELD: " + string.Join("; ", misses) : ""));
    }

    // PUT EVERYTHING BACK, and prove it - every solid, not only their union.
    try
    {
        if (fm.CurrentType.Name != ownType.Name) fm.CurrentType = ownType;
        apply(null);
        doc.Regenerate();
    }
    catch (Exception ex)
    {
        throw new InvalidOperationException("Putting the original values back was refused: " + ex.Message
            + " NOTHING from this flex was kept. Trials: " + string.Join(" / ", trialResults));
    }

    var end = measure();
    var endNested = measureNested();
    var valuesBack = touched.All(entry =>
    {
        var original = originals[entry.Key];
        if (original is double)
        {
            var now = fm.CurrentType.AsDouble(entry.Value);
            return now.HasValue && Math.Abs(now.Value - (double)original) < 1e-9;
        }
        var whole = fm.CurrentType.AsInteger(entry.Value);
        return whole.HasValue && whole.Value == (int)original;
    }) && fm.CurrentType.Name == ownType.Name;

    var back = compareForms(start, end);
    // VERSION 3 (row 5b-367): every nested family back where it started too.
    var hasNested = startNested.Count > 0 || endNested.Count > 0;
    var nestedBack = compareBoxes(startNested, endNested, start.Item7, end.Item7, true);
    restored = valuesBack && back.Item1 && nestedBack.Item1;

    if (!restored)
        throw new InvalidOperationException("After the flex the family did not come back as it was - "
            + (valuesBack ? "" : "a value did not return; ") + (back.Item1 ? "" : back.Item4 + "; ")
            + (nestedBack.Item1 ? "" : nestedBack.Item4 + "; ")
            + "it started as " + describe(start.Item1) + " and ended as " + describe(end.Item1)
            + (hasNested ? " (every solid and every nested family is compared, not only the whole). "
                : " (every solid is compared, not only the whole). ")
            + "NOTHING from this flex was kept. Trials: " + string.Join(" / ", trialResults));

    allHeld = every && start.Item5 > 0;

    // VERSION 9: before everything else, the sizes and types that do not work.
    if (doNotWork.Count > 0)
        findings.Add(doNotWork.Count + " of " + trialResults.Count + (throughTypes.Count > 0 ? " type(s) DO NOT WORK" : " trial(s) DO NOT WORK")
            + " - " + string.Join("; ", doNotWork) + ".");

    findings.Add((throughTypes.Count > 0 ? "Read the family in " + throughTypes.Count + " type(s) and put it back in "
            + typeSaid(ownType) : "Flexed " + planned.Count + " size(s) and put the family back") + ": " + describe(end.Item1)
        + ", every solid back where it started"
        + (back.Item3 > 0
            ? " - " + back.Item2 + " compared by their own ids, and " + back.Item3 + " array member(s) Revit remade "
              + "with new ids when the count changed compared by shape: the same boxes, matched one to one"
            : ", each compared by its own id")
        + (hasNested
            ? "; and " + (startNested.Count == 1 ? "the one nested family"
                : "every one of the " + nestedFamilies(startNested.Count)) + " where it started"
              + (nestedBack.Item3 > 0
                  ? " - " + nestedBack.Item2 + " compared by their own ids, and " + nestedBack.Item3 + " in an array "
                    + "Revit remade with new ids compared by shape, matched one to one"
                  : ", each compared by its own id")
            : "")
        + ", with every value read back.");
    if (notMeasured > 0)
        findings.Add(nestedFamilies(notMeasured) + " with no extent to read - a detail item or an annotation has none "
            + "outside its view - " + (notMeasured == 1 ? "was" : "were") + " not measured, and "
            + (notMeasured == 1 ? "is" : "are") + " not in the comparison.");
    findings.AddRange(trialResults);
    if (throughTypes.Count > 0)
        findings.Add(every ? "Each line above is the finished size in that type - what is left once the voids have cut."
            : "NOT EVERYTHING HELD - see the types marked NOT HELD. The family is back as it was.");
    else findings.Add(allHeld
        ? "Every labelled dimension and every tied connector read its parameter in every trial, and the "
          + (hasNested ? "solids and nested families" : "solids") + " moved with their planes. Compare the sizes "
          + "above with the sizes tried - that "
          + "comparison is the modeller's, and a square trial alone hides a width and depth swapped."
        // VERSION 10 (row 5b-2533): no trial is marked, and nothing could be compared.
        : every
        ? "NO SIZE COULD BE COMPARED - this family has no labelled dimension and no tied connector to read. In every trial the "
          + (hasNested ? "solids or nested families" : "solids") + " did move, and the family is back as it was. Compare the "
          + "sizes above with the values tried - that comparison is the modeller's."
        : "NOT EVERYTHING HELD - see the trials marked NOT HELD. The family is back as it was.");
}

if (refused != null) findings.Add(refused);
