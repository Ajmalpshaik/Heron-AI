// NOT STANDALONE. Assumes `doc`, `uidoc`, `form`, `parameterName` and `diameter`
// are in scope; leaves `labelled`, `valueMm`, `notAFamily`, `refused` and
// `findings` behind.
//
// VERSION 10 (2026-12-27, FRAGMENT-ISSUES 5b-2224, issue #1995) - A PLAIN BLEND
// TOO. A blend between two circles was refused, so a cone's base or top radius
// could not follow a parameter. Its base and top sketches (Blend.BottomSketch
// and TopSketch) are read as a swept blend's profiles are, and every circle or
// arc of the size takes a radial or diameter dimension. `form` may say which
// end - "9659268 top", "9659268 base", or both; with neither, a size that both
// ends have is refused, because which is meant cannot be told. The centres are
// not held by a label: LOCK_FORM_SKETCH_TO_PLANES does that. Every other form
// takes the path it took. Not run in Revit when written.
//
// VERSION 9 (2026-12-21, FRAGMENT-ISSUES 5b-2284, 5b-2238 and 5b-2278; issues
// #2036, #1993, #2029).
//   A PARAMETER WITH A FORMULA. Revit takes one as a label only when the size
//   drawn is exactly what the formula gives, and no value can be typed into
//   it, so it took four tools: clear the formula, type the present size in,
//   label, put the formula back. This does the four itself. The form's present
//   size is read; when the formula gives another, the formula is kept and
//   cleared, the parameter set to the size as drawn, the label made and read
//   back as always - then the formula goes back, and the formula, its value,
//   every dimension on the parameter and the circle are read again. For an
//   extrusion whose circles are all ONE size, and a 2D arc, the size may
//   differ by any amount: there is no doubt which circle is meant. On every
//   other form, and an extrusion of several sizes, only a difference within
//   half a millimetre is taken up - 196.6 drawn, 196.5625 given - and beyond
//   it the call is refused with the four steps, because the value is how the
//   size meant is told from the others.
//   A FORM BY EITHER ID - the number Revit prints or the unique id.
// Not run in Revit when written.
//
// VERSION 8 (2026-12-18, FRAGMENT-ISSUES 5b-2274) - A PARAMETER THAT IS NOT A
// LENGTH IS REFUSED BY ITS KIND'S NAME. Seen 2026-12-03 on Revit 2024 building
// a fan coil unit family: "Condensate_Drain_Diameter" was refused as "not a
// length". The refusal now names the kind in Revit's own words (LabelUtils)
// and, for a kind Revit measures as a length (Pipe Size, Duct Size - read by
// whether the kind takes millimetres, not from a list), says this card labels
// only Length, and the route: a Length parameter, with the Pipe Size one given
// it as a formula. WHAT IS LABELLED IS UNCHANGED. Whether to widen waits for
// NEEDS-CHECKING Group TD's probe of Dimension.FamilyLabel; the words are
// true either way.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16) and does not open one.
//
// A ROUND FORM'S SIZE TIED TO A PARAMETER - a dimension INSIDE THE FORM'S
// SKETCH, labelled with a length parameter of the family, which is where a
// modeller puts it by hand with Edit Extrusion or Edit Revolve.
//
// THE LABEL GOES ON THE SKETCH, NEVER ON THE FINISHED EDGE. Version 1 labelled
// the round EDGE of the finished form. Revit accepted the label and the circle
// did not follow it: on 2026-10-03 a diameter label on a stem's edge in Family1
// (Revit 2024) read 8 mm while its parameter held 14, and FLEX_FAMILY refused
// (NEEDS-CHECKING BM3, row 5b-305). The same evening a dimension made on the
// SKETCH's own curves, outside sketch mode, went into the sketch and drove the
// form at 300 and at 40 mm - on a cylinder made in that run and on one made
// days before. A sketch curve's reference is what the dimension takes; no
// sketch-editing scope is needed, which matters because SketchEditScope
// refuses a family document on every release.
//
// TWO SHAPES OF ROUND SIZE.
//   An EXTRUSION's circle: a radial or diameter dimension on one of the
//   sketch's arcs of that radius. One half of a split circle drives both.
//   A REVOLVE's radius: a straight distance, in the sketch's plane, from a
//   REFERENCE PLANE the axis lies on to the profile line parallel to the axis
//   at that radius - and the axis is locked to that plane. Measured from the
//   revolve's own axis line instead, Revit moved the AXIS at the first flex
//   and the solid broke at the second; from a plane it held at 300, 40 and 50.
//   So a revolve whose axis lies on no reference plane is refused, saying so.
//   A distance from the axis is a radius: a diameter parameter is refused with
//   the formula that gives a radius from it.
//   A REVOLVE WHOSE PROFILE IS A CIRCLE - a torus, a handwheel's rim - has two
//   more: the circle's own radius or diameter, labelled on its arc as an
//   extrusion's is, and its CENTRE's distance from the axis, measured from the
//   plane through the axis to the circle's centre point, axis locked as above.
//   A SWEPT BLEND - version 4, for the half-turns of a coil spring - has three,
//   measured 2026-10-07 on a scratch family (SpringProbe, Revit 2024):
//     its PATH's arc radius: a radial or diameter dimension on the path arc in
//     the plan or elevation looking at the path's plane, and the arc's centre
//     locked to every reference plane through it. At 40, 60 and 25 mm the arc
//     kept its centre and its ends, and both profiles went with its ends.
//     a PROFILE circle's own radius or diameter, on every circle of that size
//     in the bottom and top profiles - a half circle's arc included. One
//     dimension per circle; both profiles followed one parameter at 8 and 3.
//     a profile circle's CENTRE's distance from the path's plane - the rise of
//     a coil: a plane through the centre, parallel to the path's plane, the
//     centre locked to it and the plane dimensioned from the level or plane
//     the path is sketched on. The circle rose with it at 30 and fell at 6.
//   ONE PARAMETER MAY LABEL THE SAME KIND OF SIZE ON SEVERAL SWEPT BLENDS - the
//   half-turns of one coil share their radii - so for a swept blend a
//   parameter already on other radial or diameter dimensions is not refused;
//   a rise reuses the plane its parameter already labels from the path's plane.
//
// THE PARAMETER MUST ALREADY HOLD THE SIZE. A label moves the geometry to the
// parameter's value - a new length reads zero - so the sketch is searched for
// the curve whose size the parameter already holds, and a form with none is
// refused, listing the sizes it has.
//
// ONE LABEL PER PARAMETER. A second dimension driving it fights the first -
// except a circle's own radius or diameter, which may share its parameter
// with other radial or diameter dimensions (version 7, row 180): each drives
// only the circle it measures.
//
// ALL OR NOTHING, READ BACK after Revit regenerates: the label, and the value
// the dimension reads, must be the parameter's. Anything else fails the call.
//
// THE TWO REFERENCES ARE CHECKED BEFORE REVIT IS ASKED - version 5, row
// 5b-1318. On Revit 2020 (2026-10-22, session 78736, the owner's floor drain
// families) the revolve route threw Revit's own "Invalid number of
// references" three times from the dimension call - in an elevation from a
// made plane, in a plan from a template plane - while the extrusion route
// labelled three sketched circles in the same session. Revit says that when
// one of the two references it is handed is not one it will measure to, not
// only when it is handed fewer than two: row 5b-306 saw it for a circle's
// centre point on 2024, and Group EH for a whole element inside a link on
// 2020 until ":0:SURFACE" named its first surface. So the plane's reference
// and the profile line's (or the centre plane's) are read first - that each
// exists and names the element it should - and a call with one MISSING is
// REFUSED naming which, and the release, before Revit is asked; the one
// exception is a centre plane made at the label, checked once it is made,
// after the axis lock, and a miss there throws the same sentence for the
// transaction group to roll back. Each reference's kind is read and said -
// a surface for a plane, a line for a sketch curve are what a straight
// dimension is expected to take - but a kind other than that is a note, not
// a refusal: which kinds Revit takes is not measured here, and a refusal on
// an assumption would turn away a pair that labelled fine on 2024. When
// Revit refuses the dimension with both in hand, it is asked again with
// each reference read back from its written form - the way row 5b-306's
// centre point was taken for an alignment - so the answer names the one
// Revit would not take as first read; and the sentence that reaches the
// modeller is Heron's, counting the tries made, with Revit's words after it
// in quotes, never Revit's alone. The retry fires on Revit's English words;
// on a Revit in another language the refusal is wrapped as version 4 did.
// Which of the two it is on 2020 is NOT known here: NEEDS-CHECKING Group IS
// asks Revit, on 2020 and again on 2024.
//
// A 2D ARC TOO - version 6, 2026-11-11, row 5b-1503. A DETAIL or SYMBOLIC line
// that is an arc - a plan symbol's round end, a detail item's curved arrow -
// named by its id, takes a radial dimension (a diameter one for a diameter
// parameter) on the arc itself, in the arc's OWN VIEW: a detail line's Owner
// View, and for a symbolic line its Owner View where Revit gives one, else
// the view looking straight at its sketch plane: for a plane facing up or
// down a FLOOR plan, the one on its level first, and a ceiling plan only when
// no floor plan looks at it (said in the answer); for one facing sideways an
// elevation or section, the one whose own sketch plane it is first. The same safety order as a form:
// the parameter must already hold the arc's size (half of it for a diameter),
// one label per parameter, and the label and the value read back after Revit
// regenerates - and the arc's own radius read again. A straight line is
// refused: it has no radius, and its planes are labelled by
// LABEL_FAMILY_DIMENSION. Forms take exactly the path they took.

var findings = new List<string>();
var labelled = "";
var valueMm = 0.0;
var notAFamily = false;
string refused = null;

var flags = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static;
var revitAssembly = typeof(Document).Assembly;
var dbNamespace = typeof(Document).Namespace;
var invariant = System.Globalization.CultureInfo.InvariantCulture;
Func<double, string> mm = feet => Math.Round(feet * 304.8, 2).ToString(invariant);
var halfMillimetre = 0.5 / 304.8;

Func<XYZ, int> axisOf = n =>
    Math.Abs(n.X) > 0.9999 ? 0 : Math.Abs(n.Y) > 0.9999 ? 1 : Math.Abs(n.Z) > 0.9999 ? 2 : -1;

// TWO KINDS ARE THE SAME KIND WHATEVER VERSION THEIR IDS CARRY - from 2021 a
// kind is a ForgeTypeId compared by name; before that an enum.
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

// Is this parameter a length? Read the way its own release allows: the data
// type from 2022, the parameter type before.
Func<FamilyParameter, bool> isLength = p =>
{
    try
    {
        var definition = p.Definition;
        var getDataType = definition.GetType().GetMethod("GetDataType", System.Type.EmptyTypes);
        if (getDataType != null)
        {
            var spec = getDataType.Invoke(definition, null);
            var owner = revitAssembly.GetType(dbNamespace + ".SpecTypeId");
            var property = owner == null ? null : owner.GetProperty("Length", flags);
            var length = property == null ? null : property.GetValue(null);
            return sameKind(spec, length);
        }
        var old = definition.GetType().GetProperty("ParameterType");
        var value = old == null ? null : old.GetValue(definition);
        return value != null && value.ToString() == "Length";
    }
    catch (Exception)
    {
        return false;
    }
};

// VERSION 5 (2026-12-18, row 5b-2274): THE KIND OF A PARAMETER THAT IS NOT A
// LENGTH, in Revit's own words - "Duct Size", "Pipe Size", "Area" - and
// whether Revit measures it in millimetres all the same (a Duct Size or Pipe
// Size parameter is a length in feet inside Revit, though not of kind Length).
// Only the refusal's words use them: what is labelled is unchanged.
Func<FamilyParameter, string> kindWords = p =>
{
    try
    {
#if REVIT2020 || REVIT2021
        return LabelUtils.GetLabelFor(p.Definition.ParameterType);
#else
        return LabelUtils.GetLabelForSpec(p.Definition.GetDataType());
#endif
    }
    catch (Exception)
    {
        return "";
    }
};
Func<FamilyParameter, bool> measuredInMillimetres = p =>
{
    try
    {
#if REVIT2020 || REVIT2021
        return UnitUtils.IsValidDisplayUnit(p.Definition.UnitType, DisplayUnitType.DUT_MILLIMETERS);
#else
        var spec = p.Definition.GetDataType();
        return UnitUtils.IsMeasurableSpec(spec) && UnitUtils.IsValidUnit(spec, UnitTypeId.Millimeters);
#endif
    }
    catch (Exception)
    {
        return false;
    }
};
Func<FamilyParameter, string, string> notALength = (p, what) =>
{
    var kind = kindWords(p);
    var named = "\"" + p.Definition.Name + "\" is " + (kind.Length == 0 ? "not a Length parameter"
        : (("AEIOU".IndexOf(char.ToUpperInvariant(kind[0])) >= 0) ? "an " : "a ") + kind + " parameter, not a Length one");
    if (!measuredInMillimetres(p))
        return named + ", and only a Length can label " + what + ".";
    return named + ". Revit measures it as a length, but this labels " + what + " only with a Length "
        + "parameter. Label a Length parameter instead - ADD_FAMILY_PARAMETERS makes one - and, to keep \""
        + p.Definition.Name + "\" in step, give it that Length parameter as its formula in Family Types; "
        + "ADD_FAMILY_CONNECTOR also sizes a duct or pipe connector by a Length parameter directly.";
};

GenericForm target = null;
// VERSION 6: a detail or symbolic line that is an arc, its arc, and its view.
CurveElement line2d = null;
Arc lineArc = null;
View lineView = null;
// VERSION 9: the parameter's formula, empty when it has none; what it gave
// before anything was touched; whether it is set aside just now.
var formulaKept = "";
var formulaGives = 0.0;
var formulaAside = false;
var sizeDrawn = 0.0;
// VERSION 10: DOES THIS PARAMETER HAVE A FORMULA. Asked of the formula itself: Revit
// 2024 answered IsDeterminedByFormula false for a length with one (2026-12-27), so
// nothing of version 9 had ever run there.
Func<FamilyParameter, bool> hasFormula = p => !string.IsNullOrEmpty(p.Formula) || p.IsDeterminedByFormula;
// Every value of every type, as Revit holds it, and which of them read otherwise now. A
// parameter that reads the geometry is left out: the label is meant to change that.
Func<List<Tuple<FamilyParameter, string, object>>> everyValue = () =>
{
    var held = new List<Tuple<FamilyParameter, string, object>>();
    foreach (FamilyType t in doc.FamilyManager.Types)
        foreach (FamilyParameter p in doc.FamilyManager.Parameters)
        {
            if (p.IsReporting) continue;
            object value = null;
            if (t.HasValue(p))
                value = p.StorageType == StorageType.Double ? (object)t.AsDouble(p) : p.StorageType == StorageType.Integer
                    ? (object)t.AsInteger(p) : p.StorageType == StorageType.String ? (object)t.AsString(p) : (object)t.AsElementId(p);
            held.Add(Tuple.Create(p, t.Name, value));
        }
    return held;
};
var heldBefore = new List<Tuple<FamilyParameter, string, object>>();
Func<List<Tuple<FamilyParameter, string, object>>> readOtherwise = () =>
{
    var now = everyValue();
    return heldBefore.Where(b => !now.Any(n => n.Item1.Id == b.Item1.Id && n.Item2 == b.Item2
        && (n.Item3 is double && b.Item3 is double ? Math.Abs((double)n.Item3 - (double)b.Item3) <= 1e-6 : Equals(n.Item3, b.Item3)))).ToList();
};
// Said in the answer when the view had to be a ceiling plan.
string lineViewNote = null;
FamilyParameter parameter = null;
double wanted = 0;
View view = null;
// An extrusion's circle, or a revolve's profile circle labelled by its own size.
Arc arc = null;
// A revolve's distance from its axis: the profile line, or the profile circle
// and its centre point, the plane the axis lies on, and the line the dimension
// is drawn along.
Curve sideLine = null;
Arc centreArc = null;
Reference centreReference = null;
// The plane through the profile circle's centre, square to the sketch; made
// when the family has none.
ReferencePlane centrePlane = null;
// A dimension the parameter already labels.
Dimension already = null;
// VERSION 7: a radial or diameter dimension the parameter already puts on
// THIS circle, and how many other round sizes it labels.
Dimension onThisCircle = null;
var sharedWith = 0;
// Does this dimension join exactly these two reference planes?
Func<Dimension, ReferencePlane, ReferencePlane, bool> joins = (d, first, second) =>
{
    try
    {
        var ids = d.References.Cast<Reference>().Select(r => r.ElementId).ToList();
        return ids.Count == 2 && ids.Contains(first.Id) && ids.Contains(second.Id);
    }
    catch (Exception) { return false; }
};
ReferencePlane axisPlane = null;
Line along = null;
var problems = new List<string>();

// VERSION 10: a plain blend, and which end was named - "base", "top", "both" or
// nothing - and the ends whose circles are labelled.
Blend plainBlend = null;
var endNamed = "";
var endsLabelled = new List<Tuple<string, Sketch>>();

// ---- RUN WITHOUT REVIT: begin (tests/test_family_tools_widened.py compiles the
// text between these markers, as it is, with no Revit type in it.)
// VERSION 10: "9659268 top" is the form 9659268 and its top. (the form, the end.)
Func<string, Tuple<string, string>> formAndEnd = text =>
{
    var words = (text ?? "").Trim();
    var cut = words.LastIndexOfAny(new[] { ' ', '\t' });
    var last = cut < 0 ? "" : words.Substring(cut + 1).ToLowerInvariant();
    return last == "base" || last == "bottom" || last == "top" || last == "both"
        ? Tuple.Create(words.Substring(0, cut).Trim(), last == "bottom" ? "base" : last) : Tuple.Create(words, "");
};
// VERSION 10: the parameters whose formula uses one of `first`, through others too. `rows`
// are { parameter, formula }. The longest of the family's names that fits is the one read,
// so "Rim" is not found in "Rim Radius".
Func<List<string>, List<string[]>, List<string>, List<string>> usesAny = (first, rows, names) =>
{
    var longest = names.Where(n => n.Length > 0).OrderByDescending(n => n.Length).ToList();
    Func<string, int, bool> inWord = (text, i) => i >= 0 && i < text.Length && (char.IsLetterOrDigit(text[i]) || text[i] == '_');
    Func<string, List<string>> usedIn = text =>
    {
        var used = new List<string>();
        for (var i = 0; i < text.Length; i++)
        {
            if (inWord(text, i) && inWord(text, i - 1)) continue;
            var name = longest.FirstOrDefault(n => string.CompareOrdinal(text, i, n, 0, n.Length) == 0
                && !(inWord(text, i + n.Length - 1) && inWord(text, i + n.Length)));
            if (name == null) continue;
            used.Add(name);
            i += name.Length - 1;
        }
        return used;
    };
    var reached = new List<string>();
    for (var before = -1; before != reached.Count; )
    {
        before = reached.Count;
        foreach (var row in rows)
            if (!reached.Contains(row[0]) && usedIn(row[1]).Any(n => first.Contains(n) || reached.Contains(n))) reached.Add(row[0]);
    }
    return reached;
};
// VERSION 10: whether the form lies where it did. Two boxes, X Y Z low then high, in
// feet, and the axis it runs along (0 X, 1 Y, 2 Z, -1 none known): whether it moved
// along that axis, and in words what moved. A size labelled may change across it, so
// there only the middle is looked at. Empty when nothing moved.
Func<double[], double[], int, Tuple<bool, string>> formShift = (before, after, along) =>
{
    var near = 0.01 / 304.8;
    Func<double, string> inMm = feet => Math.Round(feet * 304.8, 2).ToString(System.Globalization.CultureInfo.InvariantCulture);
    if (along >= 0 && (Math.Abs(after[along] - before[along]) > near || Math.Abs(after[along + 3] - before[along + 3]) > near))
        return Tuple.Create(true, "XYZ".Substring(along, 1) + " " + inMm(after[along]) + " to " + inMm(after[along + 3]) + " mm, where it lay at "
            + inMm(before[along]) + " to " + inMm(before[along + 3]) + " mm");
    var moved = Enumerable.Range(0, 3).Select(axis => Tuple.Create(axis, (after[axis] + after[axis + 3] - before[axis] - before[axis + 3]) / 2))
        .Where(m => Math.Abs(m.Item2) > near).Select(m => "its middle by " + inMm(m.Item2) + " mm in " + "XYZ".Substring(m.Item1, 1)).ToList();
    return Tuple.Create(false, string.Join(", ", moved));
};
// ---- RUN WITHOUT REVIT: end

// A SWEPT BLEND's sizes - see the header. Each list or field is filled only
// for the kind of size the parameter's value picked.
SweptBlend blend = null;
// The path's arc, the view looking at its plane, and a radial or diameter
// dimension this parameter already puts on it.
Arc pathArc = null;
View pathView = null;
Dimension pathAlready = null;
// Profile circles labelled by their own size: the arc, the view looking at
// its profile, and whether this parameter already labels it.
var circles = new List<Tuple<Arc, View, bool>>();
// Profile circles whose centre's distance from the path's plane is labelled:
// the arc, its sketch, and its centre point's reference.
var risers = new List<Tuple<Arc, ElementId, Reference>>();
// The level or reference plane the path lies on, the path plane's facing,
// the view the rise is dimensioned in, the plane through the centres (found,
// or made at the label) and a dimension that already labels it.
Element pathDatum = null;
Reference pathDatumReference = null;
XYZ pathNormal = null;
View riseView = null;
ReferencePlane risePlane = null;
Dimension riseAlready = null;
// Does a dimension join exactly these two elements?
Func<Dimension, ElementId, ElementId, bool> joinsIds = (d, first, second) =>
{
    try
    {
        var ids = d.References.Cast<Reference>().Select(r => r.ElementId).ToList();
        return ids.Count == 2 && ids.Contains(first) && ids.Contains(second);
    }
    catch (Exception) { return false; }
};
// Every dimension a parameter labels.
Func<FamilyParameter, List<Dimension>> labelledWith = p =>
{
    var found = new List<Dimension>();
    foreach (var d in new FilteredElementCollector(doc).OfClass(typeof(Dimension)).Cast<Dimension>())
    {
        FamilyParameter label = null;
        try { label = d.FamilyLabel; } catch (Exception) { }
        if (label != null && label.Id == p.Id) found.Add(d);
    }
    return found;
};
Func<Dimension, bool> isRound = d =>
{
    try { return d.DimensionShape == DimensionShape.Radial || d.DimensionShape == DimensionShape.Diameter; }
    catch (Exception) { return false; }
};
// Does a dimension measure this curve element?
Func<Dimension, ElementId, bool> measures = (d, curveId) =>
{
    try { return d.References.Cast<Reference>().Any(r => r.ElementId == curveId); }
    catch (Exception) { return false; }
};

// VERSION 5: the two references of a straight dimension from the axis's
// plane, read and checked before Revit is asked - see the header. The
// release they were read on goes into every sentence about them.
Reference planeReference = null;
Reference otherReference = null;
var referenceNotes = new List<string>();
var release = "";
try { release = doc.Application.VersionNumber; } catch (Exception) { release = ""; }
// What Revit calls a reference - surface, linear, none, instance... - in
// lower case; "no" for one that was not given at all.
Func<Reference, string> kindOf = r =>
{
    if (r == null) return "no";
    try { return r.ElementReferenceType.ToString().Replace("REFERENCE_TYPE_", "").ToLowerInvariant(); }
    catch (Exception) { return "unreadable"; }
};
// A reference's written form, empty when Revit gives it none.
Func<Reference, string> writtenOf = r =>
{
    if (r == null) return "";
    try { return r.ConvertToStableRepresentation(doc) ?? ""; } catch (Exception) { return ""; }
};
// A reference read back from a written form; null when Revit will not.
Func<string, Reference> readBack = s =>
{
    if (string.IsNullOrEmpty(s)) return null;
    try { return Reference.ParseFromStableRepresentation(doc, s); } catch (Exception) { return null; }
};
// A plane's reference as the dimension will be handed it: MISSING when it is
// not given at all, names no element, or names another element - that is
// refused before Revit is asked. Its kind is read and said - a plane's is
// expected to be a surface - but a kind other than the expected one is a
// note, not a refusal: which kinds Revit takes is Revit's to say, the
// retry at the dimension call reads it back from its written form, and the
// sentence after a refusal names the kind. Item1 is the reference to hand
// on, null when it is missing; Item2 says what was read.
Func<ReferencePlane, Tuple<Reference, string>> planeReferenceOf = plane =>
{
    Reference r = null;
    try { r = plane.GetReference(); } catch (Exception) { r = null; }
    var written = writtenOf(r);
    Element owner = null;
    try { owner = r == null ? null : doc.GetElement(r); } catch (Exception) { owner = null; }
    var kind = kindOf(r);
    var fault = r == null ? "gave no reference"
        : owner == null ? "gave a " + kind + " reference that names no element"
        : owner.Id != plane.Id ? "gave a " + kind + " reference that names another element" : null;
    var said = "the plane \"" + plane.Name + "\" " + (fault ?? "gave a " + kind + " reference"
            + (kind == "surface" ? "" : " - not the surface a straight dimension is expected to take"))
        + (written.Length > 0 ? " (" + written + ")" : "");
    return Tuple.Create(fault == null ? r : null, said);
};
// A sketch curve's reference the same way: MISSING when not given, naming no
// element, or naming something that is not a sketch line of this family; a
// line's kind is expected to be linear, and any other is said, not refused.
Func<Curve, string, Tuple<Reference, string>> curveReferenceOf = (curve, called) =>
{
    var r = curve.Reference;
    var written = writtenOf(r);
    Element owner = null;
    try { owner = r == null ? null : doc.GetElement(r); } catch (Exception) { owner = null; }
    var kind = kindOf(r);
    var fault = r == null ? "gave no reference"
        : owner == null ? "gave a " + kind + " reference that names no element"
        : !(owner is CurveElement) ? "gave a " + kind + " reference that names no sketch line" : null;
    var said = called + " " + (fault ?? "gave a " + kind + " reference"
            + (kind == "linear" ? "" : " - not the line a straight dimension is expected to take"))
        + (written.Length > 0 ? " (" + written + ")" : "");
    return Tuple.Create(fault == null ? r : null, said);
};
// A reference read back from its written form for a second try - a plane's
// with ":0:SURFACE" after it when that is missing, the form Group EH
// measured Revit 2020 to need for a whole element (row 5b-486); null when
// Revit gives it no written form or will not read it back.
Func<Reference, bool, Reference> readAgain = (r, isPlane) =>
{
    var written = writtenOf(r);
    if (written.Length == 0) return null;
    if (isPlane && !written.EndsWith(":SURFACE", StringComparison.Ordinal)) written += ":0:SURFACE";
    return readBack(written);
};

if (!doc.IsFamilyDocument)
{
    notAFamily = true;
    refused = "The document in front is a project, not a family open in the Family Editor. A family dimension is "
        + "labelled inside the family - open it first.";
}
else
{
    var formAsked = formAndEnd(form);
    var said = formAsked.Item1;
    endNamed = formAsked.Item2;
    Element chosen = null;
    if (string.Equals(said, "selected", StringComparison.OrdinalIgnoreCase)
        || string.Equals(said, "selection", StringComparison.OrdinalIgnoreCase))
    {
        if (uidoc == null || uidoc.Document == null || !uidoc.Document.Equals(doc))
            problems.Add("\"selected\" means what is selected in this family's window, and this family is not the "
                + "window in front. Bring it to the front, or name the form by its id.");
        else
        {
            var ids = uidoc.Selection.GetElementIds().ToList();
            if (ids.Count != 1) problems.Add(ids.Count + " elements are selected. Select exactly one form.");
            else chosen = doc.GetElement(ids[0]);
        }
    }
    else if (said.Length == 0) problems.Add("No form was named.");
    else
    {
        // VERSION 9 (row 5b-2278, issue #2029): AN ELEMENT BY EITHER ID - the number
        // Revit's Select by ID and Heron's reads print, or the long unique id. The
        // number is built the way each release's ElementId takes it.
        Func<string, Element> elementById = text =>
        {
            try
            {
                if (!text.All(char.IsDigit)) return doc.GetElement(text);
#if REVIT2024_OR_GREATER
                long number;
                if (long.TryParse(text, System.Globalization.NumberStyles.None,
                        System.Globalization.CultureInfo.InvariantCulture, out number))
                    return doc.GetElement(new ElementId(number));
#else
                int number;
                if (int.TryParse(text, System.Globalization.NumberStyles.None,
                        System.Globalization.CultureInfo.InvariantCulture, out number))
                    return doc.GetElement(new ElementId(number));
#endif
            }
            catch (Exception) { }
            return null;
        };
        chosen = elementById(said);
        if (chosen == null) problems.Add("No element in this family has the id \"" + said + "\". Name the form or the arc "
            + "by the id Revit prints for it (a number such as 9659268) or by its unique id - the tool that made it gives "
            + "one back.");
    }
    if (chosen != null && (chosen is DetailCurve || chosen is SymbolicCurve))
        line2d = (CurveElement)chosen;
    else if (chosen != null)
    {
        target = chosen as GenericForm;
        if (target == null)
            problems.Add("\"" + (chosen.Name ?? said) + "\" is not a form - an extrusion, revolve, blend, sweep or "
                + "swept blend - nor a detail or symbolic line that is an arc.");
        else if (!(target is Extrusion) && !(target is Revolution) && !(target is SweptBlend) && !(target is Blend))
            problems.Add("\"" + (chosen.Name ?? said) + "\" is a " + target.GetType().Name.ToLowerInvariant() + ". A round "
                + "size is labelled on an extrusion's circle, a revolve's radius, a blend's base and top circles or a "
                + "swept blend's path and profiles; for any other form, label it by hand in the form's sketch.");
        blend = target as SweptBlend;
        plainBlend = target as Blend;
    }
    if (chosen != null && endNamed.Length > 0 && plainBlend == null)
        problems.Add("\"" + endNamed + "\" names an end of a blend, and \"" + (chosen.Name ?? said) + "\" is not one. Give "
            + "its id alone.");

    var fm = doc.FamilyManager;
    var wantedParameter = (parameterName ?? "").Trim();
    parameter = wantedParameter.Length == 0 ? null : fm.get_Parameter(wantedParameter);
    if (wantedParameter.Length == 0) problems.Add("No parameter was named to label the size with.");
    else if (parameter == null)
        problems.Add("\"" + wantedParameter + "\" is not a parameter of this family - ADD_FAMILY_PARAMETERS makes one.");
    else if (!isLength(parameter)) problems.Add(notALength(parameter, "a radius or a diameter"));
    else if (parameter.IsReporting) problems.Add("\"" + wantedParameter + "\" is a reporting parameter - it would read "
        + "the size, not drive it.");
    else if (fm.CurrentType == null)
        problems.Add("This family has no type yet, so \"" + wantedParameter + "\" holds no value and a label would "
            + "drive the circle to nothing. SET_FAMILY_TYPE_VALUES makes the first type.");
    else
    {
        var holds = fm.CurrentType.AsDouble(parameter);
        if (hasFormula(parameter)) formulaKept = parameter.Formula ?? "";
        if (formulaKept.Length > 0 && holds.HasValue) formulaGives = holds.Value;
        if (formulaKept.Length > 0 && (!holds.HasValue || holds.Value <= 0))
            problems.Add("\"" + wantedParameter + "\" has a formula (= " + formulaKept + ") that gives "
                + (holds.HasValue ? mm(holds.Value) + " mm" : "no value") + " in type \"" + fm.CurrentType.Name + "\", and a "
                + "round form cannot be that size. Change what the formula is worked out from first.");
        else if (!holds.HasValue || holds.Value <= 0)
            problems.Add("\"" + wantedParameter + "\" holds " + (holds.HasValue ? mm(holds.Value) + " mm" : "no value")
                + " in type \"" + fm.CurrentType.Name + "\". Set it to the form's " + (diameter ? "diameter" : "radius")
                + " first with SET_FAMILY_TYPE_VALUES - a label moves the circle to the parameter's value.");
        else wanted = diameter ? holds.Value / 2 : holds.Value;

        foreach (var d in new FilteredElementCollector(doc).OfClass(typeof(Dimension)).Cast<Dimension>())
        {
            FamilyParameter label = null;
            try { label = d.FamilyLabel; } catch (Exception) { }
            if (label != null && label.Id == parameter.Id)
            {
                already = d;
                break;
            }
        }
    }

    var views = new FilteredElementCollector(doc).OfClass(typeof(View)).Cast<View>()
        .Where(v => !v.IsTemplate && (v.ViewType == ViewType.FloorPlan || v.ViewType == ViewType.Elevation))
        .ToList();
    Func<XYZ, View> viewFacing = normal =>
    {
        var facing = axisOf(normal);
        if (facing < 0) return null;
        return views.FirstOrDefault(v => axisOf(v.ViewDirection) == facing
            && (facing == 2 ? v.ViewType == ViewType.FloorPlan : v.ViewType == ViewType.Elevation));
    };

    // VERSION 9: what to do when no size matches - a value cannot be typed into
    // a parameter with a formula.
    var setFirst = formulaKept.Length == 0 ? "set the parameter to one of those first"
        : "\"" + (parameter == null ? "" : parameter.Definition.Name) + "\" has a formula (= " + formulaKept + "), so clear it "
            + "(SET_FAMILY_FORMULA with the formula left empty), set the parameter to the size meant "
            + "(SET_FAMILY_TYPE_VALUES), label, and put the formula back with SET_FAMILY_FORMULA";

    // VERSION 9 - ONE SIZE AND A FORMULA THAT GIVES ANOTHER. With every circle
    // of the extrusion one size, or a single 2D arc, there is no doubt which
    // size is meant, so it is looked for as drawn; the formula brings it to its
    // own value once it is put back.
    if (problems.Count == 0 && formulaKept.Length > 0)
    {
        var drawnSizes = new List<double>();
        if (line2d != null)
        {
            var only = line2d.GeometryCurve as Arc;
            if (only != null) drawnSizes.Add(only.Radius);
        }
        else if (target is Extrusion)
            foreach (CurveArray loop in ((Extrusion)target).Sketch.Profile)
                foreach (Curve curve in loop)
                    if (curve is Arc) drawnSizes.Add(((Arc)curve).Radius);
        // VERSION 10: a blend's named end, as an extrusion's one sketch.
        if (plainBlend != null && endNamed.Length > 0)
            foreach (var sketch in new[] { endNamed == "top" ? null : plainBlend.BottomSketch,
                                           endNamed == "base" ? null : plainBlend.TopSketch })
                if (sketch != null)
                    foreach (CurveArray loop in sketch.Profile)
                        foreach (Curve curve in loop)
                            if (curve is Arc) drawnSizes.Add(((Arc)curve).Radius);
        if (drawnSizes.Count > 0 && drawnSizes.All(s => Math.Abs(s - drawnSizes[0]) <= halfMillimetre))
            wanted = drawnSizes[0];
    }

    // VERSION 6 - A 2D ARC: a detail or symbolic line, labelled in its own view.
    if (problems.Count == 0 && line2d != null)
    {
        var lineWord = line2d is DetailCurve ? "detail line" : "symbolic line";
        lineArc = line2d.GeometryCurve as Arc;
        if (lineArc == null)
            problems.Add("The " + lineWord + " " + line2d.UniqueId + " is not an arc - a straight line has no radius. Its "
                + "length follows the planes its ends are locked to (LOCK_FAMILY_LINES_TO_PLANES), and the planes are "
                + "labelled by LABEL_FAMILY_DIMENSION.");
        else if (lineArc.Reference == null)
            problems.Add("The " + lineWord + " " + line2d.UniqueId + " gives no reference for a dimension to measure.");
        else if (Math.Abs(lineArc.Radius - wanted) > halfMillimetre)
            problems.Add("The " + lineWord + "'s arc has a radius of " + mm(lineArc.Radius) + " mm (a diameter of "
                + mm(lineArc.Radius * 2) + " mm), and \"" + parameter.Definition.Name + "\" holds " + mm(diameter ? wanted * 2
                    : wanted) + " mm as a " + (diameter ? "diameter" : "radius") + ". Set it to the arc's size first with "
                + "SET_FAMILY_TYPE_VALUES - a label moves the arc to the parameter's value.");
        else
        {
            View owned = null;
            if (line2d.OwnerViewId != null && !line2d.OwnerViewId.Equals(ElementId.InvalidElementId))
                owned = doc.GetElement(line2d.OwnerViewId) as View;
            if (owned != null && !owned.IsTemplate && !(owned is View3D)) lineView = owned;
            else if (line2d is DetailCurve)
                problems.Add("The detail line " + line2d.UniqueId + " gives no view of its own to read, so the view to "
                    + "label it in is not known.");
            else
            {
                // A symbolic line: the view looking straight at its sketch plane,
                // the one whose own sketch plane it is first.
                Plane drawnOn = null;
                try { drawnOn = line2d.SketchPlane == null ? null : line2d.SketchPlane.GetPlane(); } catch (Exception) { drawnOn = null; }
                if (drawnOn == null)
                    problems.Add("The symbolic line " + line2d.UniqueId + " gives no sketch plane to read, so the view to "
                        + "label it in is not known.");
                else
                {
                    var facing = new FilteredElementCollector(doc).OfClass(typeof(View)).Cast<View>()
                        .Where(v => !v.IsTemplate && !(v is View3D)
                            && (v.ViewType == ViewType.FloorPlan || v.ViewType == ViewType.CeilingPlan
                                || v.ViewType == ViewType.Elevation || v.ViewType == ViewType.Section)
                            && Math.Abs(Math.Abs(v.ViewDirection.DotProduct(drawnOn.Normal)) - 1) < 1e-6)
                        .ToList();
                    // Does a view stand on the line's plane - its own sketch plane
                    // there, or, for a plan, its level at the plane's height?
                    Func<View, bool> ownPlane = v =>
                    {
                        try
                        {
                            var sketch = v.SketchPlane;
                            if (sketch != null
                                && Math.Abs((sketch.GetPlane().Origin - drawnOn.Origin).DotProduct(drawnOn.Normal)) <= halfMillimetre)
                                return true;
                            var level = v.GenLevel;
                            return level != null && Math.Abs(Math.Abs(drawnOn.Normal.Z) - 1) < 1e-6
                                && Math.Abs(level.Elevation - drawnOn.Origin.Z) <= halfMillimetre;
                        }
                        catch (Exception) { return false; }
                    };
                    // A plane facing up or down is seen in a FLOOR plan - the one on
                    // its level first, then any - and in a ceiling plan only when no
                    // floor plan looks at it, said in the answer. A plane facing
                    // sideways is seen in an elevation or section, its own first.
                    var upDown = Math.Abs(Math.Abs(drawnOn.Normal.Z) - 1) < 1e-6;
                    if (upDown)
                    {
                        var floors = facing.Where(v => v.ViewType == ViewType.FloorPlan).ToList();
                        lineView = floors.FirstOrDefault(ownPlane) ?? floors.FirstOrDefault();
                        if (lineView == null)
                        {
                            var ceilings = facing.Where(v => v.ViewType == ViewType.CeilingPlan).ToList();
                            lineView = ceilings.FirstOrDefault(ownPlane) ?? ceilings.FirstOrDefault();
                            if (lineView != null)
                                lineViewNote = "No floor plan of this family looks at the plane the symbolic line is drawn "
                                    + "on, so the dimension is in the CEILING plan \"" + lineView.Name + "\".";
                        }
                    }
                    else
                    {
                        var sides = facing.Where(v => v.ViewType == ViewType.Elevation || v.ViewType == ViewType.Section).ToList();
                        lineView = sides.FirstOrDefault(ownPlane) ?? sides.FirstOrDefault();
                    }
                    if (lineView == null)
                        problems.Add("No plan or elevation of this family looks straight at the plane the symbolic line "
                            + line2d.UniqueId + " is drawn on, so there is no view to label it in.");
                }
            }
        }
    }

    // AN EXTRUSION: a sketch arc of the radius the parameter holds.
    if (problems.Count == 0 && target is Extrusion)
    {
        var radii = new List<double>();
        foreach (CurveArray loop in ((Extrusion)target).Sketch.Profile)
            foreach (Curve curve in loop)
            {
                var round = curve as Arc;
                if (round == null) continue;
                radii.Add(round.Radius);
                if (arc != null || Math.Abs(round.Radius - wanted) > halfMillimetre || round.Reference == null) continue;
                var seen = viewFacing(round.Normal);
                if (seen == null) continue;
                arc = round;
                view = seen;
            }
        if (arc == null)
        {
            var found = radii.Select(r => mm(r)).Distinct().OrderBy(r => r).ToList();
            problems.Add("No circle in the extrusion's sketch has a radius of " + mm(wanted) + " mm"
                + (diameter ? " (a diameter of " + mm(wanted * 2) + " mm)" : "") + " on a plane a plan or an "
                + "elevation of this family looks at. "
                + (found.Count == 0 ? "Its sketch has no arcs at all."
                    : "Its sketch's arcs have radii of " + string.Join(", ", found) + " mm - " + setFirst + "."));
        }
    }

    // A REVOLVE: three round sizes, each found by the size the parameter holds.
    //   The profile CIRCLE's own radius or diameter - a torus's tube - takes a
    //   radial or diameter dimension on its arc, as an extrusion's circle does.
    //   The distance from the axis to the profile circle's CENTRE - a torus's
    //   ring - takes a straight dimension from a reference plane the axis lies
    //   on to the circle's centre point, with the axis locked to that plane.
    //   The distance from the axis to a profile LINE alongside it - a bell, a
    //   drum - takes a straight dimension from that plane to the line.
    // A distance from the axis is a radius; only the circle's own size can be
    // a diameter. On 2026-10-03 a torus rim in Family4 was refused both ways by
    // version 2, which knew only the third (row 5b-306).
    if (problems.Count == 0 && target is Revolution)
    {
        var revolve = (Revolution)target;
        var sketchNormal = revolve.Sketch.SketchPlane.GetPlane().Normal;
        var axisLine = revolve.Axis == null ? null : revolve.Axis.GeometryCurve as Line;
        if (axisLine == null) problems.Add("The revolve's axis could not be read as a straight line.");
        else
        {
            var axisDirection = axisLine.Direction.Normalize();
            var axisPoint = axisLine.GetEndPoint(0);
            Func<XYZ, double> distanceFromAxis = point =>
            {
                var offset = point - axisPoint;
                return (offset - axisDirection.Multiply(offset.DotProduct(axisDirection))).GetLength();
            };
            var lineDistances = new List<double>();
            var circleRadii = new List<double>();
            var centreDistances = new List<double>();
            var lineMatches = new List<Curve>();
            var circleMatches = new List<Arc>();
            var centreMatches = new List<Arc>();
            var centreReferences = new List<Reference>();
            foreach (CurveArray loop in revolve.Sketch.Profile)
                foreach (Curve curve in loop)
                {
                    // The two halves of one circle share a centre and a radius:
                    // one circle, counted once.
                    var round = curve as Arc;
                    if (round != null)
                    {
                        var fromAxis = distanceFromAxis(round.Center);
                        circleRadii.Add(round.Radius);
                        centreDistances.Add(fromAxis);
                        if (round.Reference == null) continue;
                        if (Math.Abs(round.Radius - wanted) <= halfMillimetre
                            && !circleMatches.Any(c => c.Center.IsAlmostEqualTo(round.Center, halfMillimetre)))
                            circleMatches.Add(round);
                        if (!diameter && Math.Abs(fromAxis - wanted) <= halfMillimetre
                            && !centreMatches.Any(c => c.Center.IsAlmostEqualTo(round.Center, halfMillimetre)))
                        {
                            var drawn = doc.GetElement(round.Reference) as CurveElement;
                            Reference centrePoint = null;
                            try { centrePoint = drawn == null ? null : drawn.CenterPointReference; } catch (Exception) { }
                            if (centrePoint == null) continue;
                            centreMatches.Add(round);
                            centreReferences.Add(centrePoint);
                        }
                        continue;
                    }
                    var straight = curve as Line;
                    if (diameter || straight == null
                        || Math.Abs(Math.Abs(straight.Direction.DotProduct(axisDirection)) - 1) > 1e-6) continue;
                    var distance = distanceFromAxis(straight.GetEndPoint(0));
                    lineDistances.Add(distance);
                    if (Math.Abs(distance - wanted) <= halfMillimetre && straight.Reference != null) lineMatches.Add(straight);
                }
            Func<List<double>, string> listed = sizes =>
                string.Join(", ", sizes.Select(r => mm(r)).Distinct().OrderBy(r => double.Parse(r, invariant)));

            var kinds = (circleMatches.Count > 0 ? 1 : 0) + (centreMatches.Count > 0 ? 1 : 0) + (lineMatches.Count > 0 ? 1 : 0);
            if (kinds == 0)
            {
                var sizes = new List<string>();
                if (circleRadii.Count > 0)
                    sizes.Add("its circles have radii of " + listed(circleRadii) + " mm"
                        + (diameter ? "" : " and centres " + listed(centreDistances) + " mm from the axis"));
                if (lineDistances.Count > 0) sizes.Add("its lines alongside the axis lie " + listed(lineDistances) + " mm from it");
                problems.Add((diameter
                        ? "No circle of the revolve's profile is " + mm(wanted * 2) + " mm across. A distance from the axis "
                            + "is a RADIUS - for that, label with a length parameter given the formula \"" + parameter.Definition.Name
                            + " / 2\". "
                        : "Nothing in the revolve's profile is " + mm(wanted) + " mm in size: no circle of that radius, no "
                            + "circle centred that far from the axis, no line alongside the axis that far from it. ")
                    + (sizes.Count == 0 ? "The profile has no circle and no line alongside the axis."
                        : "In the profile, " + string.Join("; ", sizes) + " - " + setFirst + "."));
            }
            else if (kinds > 1)
                problems.Add(mm(wanted) + " mm is more than one size of this revolve - "
                    + string.Join(" and ", new[] {
                        circleMatches.Count > 0 ? "a circle's radius" : null,
                        centreMatches.Count > 0 ? "a circle's centre from the axis" : null,
                        lineMatches.Count > 0 ? "a line's distance from the axis" : null }.Where(w => w != null))
                    + ". Only one can be labelled and which one is meant cannot be told - label it by hand in Edit Revolve.");
            else if (circleMatches.Count > 1 || centreMatches.Count > 1 || lineMatches.Count > 1)
                problems.Add(Math.Max(circleMatches.Count, Math.Max(centreMatches.Count, lineMatches.Count)) + " "
                    + (lineMatches.Count > 1 ? "lines of the revolve's profile lie " + mm(wanted) + " mm from its axis"
                        : circleMatches.Count > 1 ? "circles of the revolve's profile have a radius of " + mm(wanted) + " mm"
                        : "circles of the revolve's profile are centred " + mm(wanted) + " mm from its axis")
                    + ". Only one can be labelled, and the others would not follow - "
                    + (lineMatches.Count > 1 ? "join them into one line by hand first." : "label it by hand in Edit Revolve."));
            else if (circleMatches.Count == 1)
            {
                // The circle's own size needs no plane: its centre stays where it is.
                arc = circleMatches[0];
                view = viewFacing(arc.Normal);
                if (view == null)
                    problems.Add("No plan or elevation of this family looks straight at the revolve's sketch, so its "
                        + "circle cannot be dimensioned.");
            }
            else if (centreMatches.Count == 1)
            {
                centreArc = centreMatches[0];
                centreReference = centreReferences[0];
            }
            else sideLine = lineMatches[0];

            // A DISTANCE FROM THE AXIS: the plane the axis lies on, square to the sketch.
            if (problems.Count == 0 && arc == null)
            {
                foreach (var candidate in new FilteredElementCollector(doc).OfClass(typeof(ReferencePlane))
                    .Cast<ReferencePlane>())
                {
                    var plane = candidate.GetPlane();
                    if (Math.Abs(plane.Normal.DotProduct(axisDirection)) > 1e-6) continue;
                    if (Math.Abs(plane.Normal.DotProduct(sketchNormal)) > 1e-6) continue;
                    if (Math.Abs(plane.Normal.DotProduct(axisPoint - plane.Origin)) > halfMillimetre / 10) continue;
                    axisPlane = candidate;
                    break;
                }
                // The circle's own plane, the way a modeller draws a torus by
                // hand: a plane through the circle's centre, parallel to the
                // axis's plane, and the dimension between the two planes.
                if (axisPlane != null && centreArc != null)
                    foreach (var candidate in new FilteredElementCollector(doc).OfClass(typeof(ReferencePlane))
                        .Cast<ReferencePlane>())
                    {
                        var plane = candidate.GetPlane();
                        if (candidate.Id == axisPlane.Id) continue;
                        if (Math.Abs(plane.Normal.DotProduct(axisDirection)) > 1e-6) continue;
                        if (Math.Abs(plane.Normal.DotProduct(sketchNormal)) > 1e-6) continue;
                        if (Math.Abs(plane.Normal.DotProduct(centreArc.Center - plane.Origin)) > halfMillimetre / 10) continue;
                        centrePlane = candidate;
                        break;
                    }
                if (axisPlane == null)
                    problems.Add("No reference plane runs through the revolve's axis. Measured from the axis line "
                        + "itself, Revit moves the axis when the size changes and the revolve breaks - make a reference "
                        + "plane through the axis first (CREATE_REFERENCE_PLANES), then label.");
                // A RING'S DISTANCE FROM THE AXIS IS HELD BACK (row 5b-1333).
                // Measured 2026-10-24 on Revit 2020 (session 83568, the scratch
                // family Heron IS Radius, Group IS row IS6): labelled from
                // "Center (Left/Right)" to the plane made through the circle's
                // centre, "Ring Radius" 200 -> 400 grew the ring as asked - and
                // moved three OTHER forms 200 mm with the made plane, two
                // revolves and an extrusion that nothing labelled. Revit's
                // automatic sketch dimensions tied their sketch lines to the new
                // plane. Until that is understood the route is refused, with an
                // existing centre plane as well: the same plane-to-plane
                // dimension, not measured either way.
                else if (centreArc != null)
                    problems.Add("A ring's distance from the revolve's axis is not labelled by this tool for now: on "
                        + "Revit 2020 the plane it needs through the circle's centre, once dimensioned, moved OTHER forms "
                        + "in the family with it when the size changed - two revolves and an extrusion that nothing "
                        + "labelled moved 200 mm (row 5b-1333). Label it by hand in Edit Revolve, then change the size "
                        + "once and check that nothing else moved. The circle's own radius or diameter, and a revolve's "
                        + "radius to a profile line, are still labelled here.");
            }
            if (problems.Count == 0 && arc == null)
            {
                view = viewFacing(sketchNormal);
                if (view == null)
                    problems.Add("No plan or elevation of this family looks straight at the revolve's sketch, so its "
                        + "radius cannot be dimensioned.");
                else
                {
                    var middle = centreArc != null ? centreArc.Center : sideLine.Evaluate(0.5, true);
                    var offset = middle - axisPoint;
                    var foot = axisPoint + axisDirection.Multiply(offset.DotProduct(axisDirection));
                    along = Line.CreateBound(foot, middle);
                }
            }

            // VERSION 5: BOTH REFERENCES READ AND CHECKED BEFORE REVIT IS
            // ASKED. The plane's, and the profile line's or the centre
            // plane's when the family already has one; a centre plane made at
            // the label is checked there. A dimension the parameter already
            // labels is used as it is and needs neither.
            if (problems.Count == 0 && arc == null && already == null)
            {
                var first = planeReferenceOf(axisPlane);
                planeReference = first.Item1;
                referenceNotes.Add(first.Item2);
                Tuple<Reference, string> second = null;
                if (centreArc == null) second = curveReferenceOf(sideLine, "the profile line");
                else if (centrePlane != null) second = planeReferenceOf(centrePlane);
                if (second != null)
                {
                    otherReference = second.Item1;
                    referenceNotes.Add(second.Item2);
                }
                var missing = new List<string>();
                if (planeReference == null) missing.Add("the plane \"" + axisPlane.Name + "\"");
                if (second != null && otherReference == null)
                    missing.Add(centreArc == null ? "the profile line" : "the plane \"" + centrePlane.Name + "\"");
                if (missing.Count > 0)
                    problems.Add("On Revit " + release + " " + string.Join(" and ", missing)
                        + (missing.Count > 1 ? " give" : " gives") + " no reference a straight dimension can measure to, so the "
                        + (centreArc == null ? "revolve's radius" : "circle's distance from the axis") + " cannot be labelled from \""
                        + axisPlane.Name + "\": " + string.Join("; ", referenceNotes) + ". A dimension needs both - label it by hand "
                        + "in Edit Revolve.");
            }
        }
    }

    // A SWEPT BLEND: three round sizes, each found by the size the parameter
    // holds - the path's arc radius, a profile circle's own size, and a
    // profile circle centre's distance from the path's plane. See the header.
    if (problems.Count == 0 && blend != null)
    {
        var pathPlane = blend.PathSketch.SketchPlane.GetPlane();
        pathNormal = pathPlane.Normal.Normalize();
        var pathCurves = new List<Curve>();
        foreach (CurveArray loop in blend.PathSketch.Profile)
            foreach (Curve curve in loop) pathCurves.Add(curve);
        var pathRound = pathCurves.Count == 1 ? pathCurves[0] as Arc : null;
        // How far a point stands off the path's plane, on its facing side.
        Func<XYZ, double> standOff = point => pathNormal.DotProduct(point - pathPlane.Origin);

        var radii = new List<double>();
        var heights = new List<double>();
        var ownSize = new List<Tuple<Arc, ElementId>>();
        foreach (var sketch in new[] { blend.BottomSketch, blend.TopSketch })
        {
            if (sketch == null) continue;
            foreach (CurveArray loop in sketch.Profile)
                foreach (Curve curve in loop)
                {
                    // The two halves of one circle share a centre and a radius:
                    // one circle, counted once per profile.
                    var round = curve as Arc;
                    if (round == null || round.Reference == null) continue;
                    var height = standOff(round.Center);
                    radii.Add(round.Radius);
                    if (Math.Abs(height) > halfMillimetre) heights.Add(Math.Abs(height));
                    if (Math.Abs(round.Radius - wanted) <= halfMillimetre
                        && !ownSize.Any(t => t.Item2 == sketch.Id && t.Item1.Center.IsAlmostEqualTo(round.Center, halfMillimetre)))
                        ownSize.Add(Tuple.Create(round, sketch.Id));
                    if (!diameter && Math.Abs(height) > halfMillimetre && Math.Abs(Math.Abs(height) - wanted) <= halfMillimetre
                        && !risers.Any(t => t.Item2 == sketch.Id && t.Item1.Center.IsAlmostEqualTo(round.Center, halfMillimetre)))
                    {
                        var drawn = doc.GetElement(round.Reference) as CurveElement;
                        Reference centrePoint = null;
                        try { centrePoint = drawn == null ? null : drawn.CenterPointReference; } catch (Exception) { }
                        if (centrePoint != null) risers.Add(Tuple.Create(round, sketch.Id, centrePoint));
                    }
                }
        }
        var onPath = pathRound != null && pathRound.Reference != null
            && Math.Abs(pathRound.Radius - wanted) <= halfMillimetre;
        Func<List<double>, string> listed = sizes =>
            string.Join(", ", sizes.Select(r => mm(r)).Distinct().OrderBy(r => double.Parse(r, invariant)));

        var kinds = (onPath ? 1 : 0) + (ownSize.Count > 0 ? 1 : 0) + (risers.Count > 0 ? 1 : 0);
        if (kinds == 0)
        {
            var sizes = new List<string>();
            if (pathRound != null) sizes.Add("its path is an arc of radius " + mm(pathRound.Radius) + " mm");
            if (radii.Count > 0) sizes.Add("its profiles' circles have radii of " + listed(radii) + " mm");
            if (heights.Count > 0 && !diameter)
                sizes.Add("their centres stand " + listed(heights) + " mm off the path's plane");
            problems.Add((diameter ? "Nothing in the swept blend is " + mm(wanted * 2) + " mm across. "
                    : "Nothing in the swept blend is " + mm(wanted) + " mm in size: not its path's radius, no profile "
                        + "circle's radius, no profile circle centred that far off the path's plane. ")
                + (sizes.Count == 0 ? "Its path is not an arc and its profiles have no circles."
                    : "In it, " + string.Join("; ", sizes) + " - " + setFirst + "."));
        }
        else if (kinds > 1)
            problems.Add(mm(wanted) + " mm is more than one size of this swept blend - "
                + string.Join(" and ", new[] {
                    onPath ? "its path's radius" : null,
                    ownSize.Count > 0 ? "a profile circle's radius" : null,
                    risers.Count > 0 ? "a profile circle's height off the path's plane" : null }.Where(w => w != null))
                + ". Only one can be labelled and which one is meant cannot be told - give the parameter a size only "
                + "one of them has, label, then set it back.");
        else if (onPath)
        {
            pathArc = pathRound;
            pathView = viewFacing(pathNormal);
            if (pathView == null)
                problems.Add("No plan or elevation of this family looks straight at the swept blend's path, so its "
                    + "radius cannot be dimensioned.");
        }
        else if (ownSize.Count > 0)
        {
            foreach (var found in ownSize)
            {
                var seen = viewFacing(found.Item1.Normal);
                if (seen == null)
                {
                    problems.Add("No plan or elevation of this family looks straight at the swept blend's profile, so its "
                        + "circle cannot be dimensioned.");
                    break;
                }
                circles.Add(Tuple.Create(found.Item1, seen, false));
            }
        }
        else
        {
            // ONE SIDE OF THE PATH'S PLANE: the centres share one plane only
            // when they stand off it the same way.
            var sides = risers.Select(r => Math.Sign(standOff(r.Item1.Center))).Distinct().Count();
            if (sides > 1)
                problems.Add("The profile circles " + mm(wanted) + " mm off the path's plane stand on both sides of it, "
                    + "and one plane cannot hold them both. Label one profile by hand in Edit Swept Blend.");
            riseView = viewFacing(risers[0].Item1.Normal);
            if (riseView == null)
                problems.Add("No plan or elevation of this family looks straight at the swept blend's profile, so its "
                    + "height cannot be dimensioned.");

            // THE PATH'S PLANE, as the level or named reference plane the
            // path was sketched on - the sketch plane carries its name.
            var sketchName = blend.PathSketch.SketchPlane.Name ?? "";
            var onDatum = new List<Element>();
            foreach (var level in new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<Level>())
                if (Math.Abs(Math.Abs(pathNormal.Z) - 1) < 1e-6
                    && Math.Abs(level.Elevation - pathPlane.Origin.Z) <= halfMillimetre / 10)
                    onDatum.Add(level);
            foreach (var candidate in new FilteredElementCollector(doc).OfClass(typeof(ReferencePlane)).Cast<ReferencePlane>())
            {
                var plane = candidate.GetPlane();
                if (Math.Abs(Math.Abs(plane.Normal.DotProduct(pathNormal)) - 1) > 1e-6) continue;
                if (Math.Abs(plane.Normal.DotProduct(pathPlane.Origin - plane.Origin)) > halfMillimetre / 10) continue;
                if ((candidate.Name ?? "").Length == 0) continue;
                onDatum.Add(candidate);
            }
            pathDatum = onDatum.FirstOrDefault(e => e.Name == sketchName) ?? onDatum.FirstOrDefault();
            if (pathDatum == null)
                problems.Add("The swept blend's path lies on no level or named reference plane, so the profile's height "
                    + "has nothing to be measured from. Sketch the path on one.");
            else pathDatumReference = pathDatum is Level ? ((Level)pathDatum).GetPlaneReference()
                : ((ReferencePlane)pathDatum).GetReference();

            // A PLANE ALREADY THROUGH THE CENTRES, parallel to the path's.
            var centre = risers[0].Item1.Center;
            foreach (var candidate in new FilteredElementCollector(doc).OfClass(typeof(ReferencePlane)).Cast<ReferencePlane>())
            {
                var plane = candidate.GetPlane();
                if (Math.Abs(Math.Abs(plane.Normal.DotProduct(pathNormal)) - 1) > 1e-6) continue;
                if (Math.Abs(plane.Normal.DotProduct(centre - plane.Origin)) > halfMillimetre / 10) continue;
                risePlane = candidate;
                break;
            }
        }

        // ONE LABEL PER PARAMETER - EXCEPT ACROSS SWEPT BLENDS. A coil's
        // half-turns share their radii, so a parameter already on other radial
        // or diameter dimensions may label this one's too; a curve it already
        // labels is left as it is. A rise reuses the plane its parameter
        // already labels from the path's plane; any other dimension the
        // parameter drives is refused, as for every other form.
        if (problems.Count == 0)
        {
            var labels = labelledWith(parameter);
            if (risers.Count > 0)
            {
                riseAlready = risePlane == null || pathDatum == null ? null
                    : labels.FirstOrDefault(d => joinsIds(d, pathDatum.Id, risePlane.Id));
                var other = labels.FirstOrDefault(d => d != riseAlready);
                if (other != null)
                    problems.Add("\"" + parameter.Definition.Name + "\" already labels another dimension in this family. "
                        + "A height labelled twice would fight the first as soon as anything moves.");
                if (risePlane != null && riseAlready == null)
                {
                    FamilyParameter heldBy = null;
                    foreach (var d in new FilteredElementCollector(doc).OfClass(typeof(Dimension)).Cast<Dimension>())
                    {
                        FamilyParameter label = null;
                        try { label = d.FamilyLabel; } catch (Exception) { }
                        if (label != null && joinsIds(d, pathDatum.Id, risePlane.Id)) { heldBy = label; break; }
                    }
                    if (heldBy != null)
                        problems.Add("\"" + risePlane.Name + "\" runs through the profile's centre and is already held "
                            + "from \"" + pathDatum.Name + "\" by \"" + heldBy.Definition.Name + "\". Use that "
                            + "parameter, or move the profile first.");
                }
            }
            else
            {
                if (labels.Any(d => !isRound(d)))
                    problems.Add("\"" + parameter.Definition.Name + "\" already labels a straight dimension in this "
                        + "family. A round size shares its parameter only with other round sizes.");
                if (pathArc != null)
                {
                    var drawn = pathArc.Reference.ElementId;
                    pathAlready = labels.FirstOrDefault(d => measures(d, drawn));
                }
                for (var i = 0; i < circles.Count; i++)
                {
                    // Either half of the circle may carry the label.
                    var circle = circles[i].Item1;
                    var halves = new List<ElementId>();
                    foreach (var sketch in new[] { blend.BottomSketch, blend.TopSketch })
                        foreach (CurveArray loop in sketch.Profile)
                            foreach (Curve curve in loop)
                            {
                                var round = curve as Arc;
                                if (round != null && round.Reference != null
                                    && round.Center.IsAlmostEqualTo(circle.Center, halfMillimetre)
                                    && Math.Abs(round.Radius - circle.Radius) <= halfMillimetre)
                                    halves.Add(round.Reference.ElementId);
                            }
                    if (labels.Any(d => halves.Any(h => measures(d, h))))
                        circles[i] = Tuple.Create(circles[i].Item1, circles[i].Item2, true);
                }
            }
        }
    }

    // VERSION 10 (row 5b-2224) - A PLAIN BLEND: the circles and arcs of its base
    // and top sketches, each found by the size the parameter holds.
    if (problems.Count == 0 && plainBlend != null)
    {
        var sizes = new List<string>();
        var found = new List<Tuple<string, Sketch, Arc, List<ElementId>>>();
        foreach (var end in new[] { Tuple.Create("base", plainBlend.BottomSketch), Tuple.Create("top", plainBlend.TopSketch) })
        {
            if (end.Item2 == null) continue;
            var radii = new List<double>();
            foreach (CurveArray loop in end.Item2.Profile)
                foreach (Curve curve in loop)
                {
                    var round = curve as Arc;
                    if (round == null) continue;
                    radii.Add(round.Radius);
                    if (round.Reference == null || Math.Abs(round.Radius - wanted) > halfMillimetre) continue;
                    if ((endNamed == "base" || endNamed == "top") && endNamed != end.Item1) continue;
                    // The two halves of one circle share a centre: one circle, one label.
                    var same = found.FirstOrDefault(f => f.Item1 == end.Item1
                        && f.Item3.Center.IsAlmostEqualTo(round.Center, halfMillimetre));
                    if (same != null) same.Item4.Add(round.Reference.ElementId);
                    else found.Add(Tuple.Create(end.Item1, end.Item2, round, new List<ElementId> { round.Reference.ElementId }));
                }
            sizes.Add("its " + end.Item1 + (radii.Count == 0 ? " has no circle or arc"
                : " has radii of " + string.Join(", ", radii.OrderBy(x => x).Select(x => mm(x)).Distinct()) + " mm"));
        }
        var ends = found.Select(f => f.Item1).Distinct().ToList();
        if (found.Count == 0)
            problems.Add("No circle in the blend's " + (endNamed == "base" || endNamed == "top" ? endNamed : "base or top")
                + " has a radius of " + mm(wanted) + " mm" + (diameter ? " (a diameter of " + mm(wanted * 2) + " mm)" : "")
                + ". In the blend, " + string.Join("; ", sizes) + " - " + setFirst + ".");
        else if (endNamed.Length == 0 && ends.Count > 1)
            problems.Add("The blend's base and its top both have a radius of " + mm(wanted) + " mm, and which is meant cannot "
                + "be told. Say it after the form - \"" + target.Id + " base\", \"" + target.Id + " top\" or \"" + target.Id
                + " both\".");
        else if (endNamed == "both" && ends.Count < 2)
            problems.Add("Only the blend's " + ends[0] + " has a radius of " + mm(wanted) + " mm - " + string.Join("; ", sizes)
                + ". One parameter gives both ends one size, so nothing was labelled. Name the end meant.");
        else
        {
            var labels = labelledWith(parameter);
            var straight = labels.FirstOrDefault(d => !isRound(d));
            if (straight != null)
                problems.Add("\"" + parameter.Definition.Name + "\" already labels a straight dimension in this family (id "
                    + straight.Id + "). A round size shares its parameter only with other round sizes.");
            foreach (var one in found)
            {
                var seen = viewFacing(one.Item3.Normal);
                if (seen == null)
                {
                    problems.Add("No plan or elevation of this family looks straight at the blend's " + one.Item1 + ", so its "
                        + "circle cannot be dimensioned.");
                    break;
                }
                circles.Add(Tuple.Create(one.Item3, seen, labels.Any(d => one.Item4.Any(h => measures(d, h)))));
                if (!endsLabelled.Any(e => e.Item1 == one.Item1)) endsLabelled.Add(Tuple.Create(one.Item1, one.Item2));
            }
            // ANOTHER PARAMETER ON THE SAME CIRCLE would fight this one.
            if (problems.Count == 0)
                foreach (var d in new FilteredElementCollector(doc).OfClass(typeof(Dimension)).Cast<Dimension>())
                {
                    if (!isRound(d) || labels.Any(l => l.Id == d.Id) || !found.Any(f => f.Item4.Any(h => measures(d, h)))) continue;
                    FamilyParameter other = null;
                    try { other = d.FamilyLabel; } catch (Exception) { }
                    if (other == null) continue;
                    problems.Add("The blend's circle of that size is already labelled \"" + other.Definition.Name + "\" (dimension "
                        + d.Id + "). Two parameters on one circle would fight - use that one, or take its label off first.");
                    break;
                }
        }
    }

    // VERSION 7 (row 180) - ONE PARAMETER ON SEVERAL CIRCLES. A symmetric
    // family - a valve's left and right caps - puts one diameter on two
    // separate circles, as a swept blend's half-turns already share theirs.
    // A radial or diameter dimension drives only the circle it measures, so
    // two of them on one parameter move two circles to one size and do not
    // fight. An extrusion's or a revolve's own circle may therefore share its
    // parameter with OTHER RADIAL OR DIAMETER dimensions; a parameter already
    // on a straight dimension stays refused, naming it; a circle the parameter
    // already labels is left as it is. The read-back below still decides.
    if (problems.Count == 0 && already != null && arc != null && blend == null && line2d == null)
    {
        var labels = labelledWith(parameter);
        var straight = labels.FirstOrDefault(d => !isRound(d));
        if (straight != null)
            problems.Add("\"" + parameter.Definition.Name + "\" already labels a straight dimension in this family (id "
                + straight.Id + "). A round size shares its parameter only with other round sizes.");
        else
        {
            // Either half of this circle may carry the label already.
            var halves = new List<ElementId>();
            var profile = target is Extrusion ? ((Extrusion)target).Sketch.Profile : ((Revolution)target).Sketch.Profile;
            foreach (CurveArray loop in profile)
                foreach (Curve curve in loop)
                {
                    var round = curve as Arc;
                    if (round != null && round.Reference != null
                        && round.Center.IsAlmostEqualTo(arc.Center, halfMillimetre)
                        && Math.Abs(round.Radius - arc.Radius) <= halfMillimetre)
                        halves.Add(round.Reference.ElementId);
                }
            onThisCircle = labels.FirstOrDefault(d => halves.Any(h => measures(d, h)));
            sharedWith = labels.Count(d => d != onThisCircle);
        }
    }

    // ONE LABEL PER PARAMETER. The exceptions are the dimension this call
    // would make anyway: a torus whose centre plane is already labelled from
    // the axis's plane, its circle not yet locked to it - Family4's rim on
    // 2026-10-03, built by hand that way before this tool could do it - and a
    // circle's own size, just above. A swept blend's own rule is above that.
    if (problems.Count == 0 && already != null && blend == null && plainBlend == null && arc == null
        && !(centreArc != null && centrePlane != null && joins(already, axisPlane, centrePlane)))
        problems.Add("\"" + parameter.Definition.Name + "\" already labels a dimension in this family. A second label "
            + "on it would fight the first as soon as anything moves.");

    if (problems.Count > 0) refused = "Nothing was labelled. " + string.Join(" ", problems);
}

// ---------------------------------------------------------------------------
// VERSION 9 - A FORMULA SET ASIDE WHILE THE SIZE AS DRAWN IS LABELLED
// ---------------------------------------------------------------------------

// VERSION 10: WHERE THE FORM LIES, before anything is written. A label holds a size
// and must not move what it measures (Group UH, Revit 2024, 2026-12-27: a blend lay
// 300 mm higher than it was labelled at, and nothing said so).
Func<double[]> formLiesAt = () =>
{
    try
    {
        var box = target == null ? null : target.get_BoundingBox(null);
        if (box == null) return null;
        var low = box.Transform.OfPoint(box.Min);
        var high = box.Transform.OfPoint(box.Max);
        return new[] { low.X, low.Y, low.Z, high.X, high.Y, high.Z };
    }
    catch (Exception) { return null; }
};
var layAt = refused == null ? formLiesAt() : null;

if (refused == null && formulaKept.Length > 0)
{
    // The size as drawn, whichever kind it is. One this parameter already
    // labels follows the formula now, so there is nothing to set aside for it.
    var drawnRadius = 0.0;
    if (line2d != null) drawnRadius = lineArc.Radius;
    else if (blend == null && arc != null) drawnRadius = onThisCircle == null ? arc.Radius : 0;
    else if (blend == null && along != null) drawnRadius = already == null ? along.Length : 0;
    else if (pathArc != null) drawnRadius = pathAlready == null ? pathArc.Radius : 0;
    else if (circles.Count > 0) drawnRadius = circles.All(c => c.Item3) ? 0 : circles.First(c => !c.Item3).Item1.Radius;
    else if (risers.Count > 0 && riseAlready == null)
        drawnRadius = Math.Abs(pathNormal.DotProduct(risers[0].Item1.Center - blend.PathSketch.SketchPlane.GetPlane().Origin));
    sizeDrawn = diameter ? drawnRadius * 2 : drawnRadius;

    if (sizeDrawn > 0 && Math.Abs(sizeDrawn - formulaGives) > 1e-9)
    {
        try
        {
            heldBefore = everyValue();
            doc.FamilyManager.SetFormula(parameter, null);
            doc.FamilyManager.Set(parameter, sizeDrawn);
            formulaAside = true;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Revit would not set the formula of \"" + parameter.Definition.Name + "\" (= "
                + formulaKept + ") aside to label the size as drawn: " + ex.Message + " NOTHING from this call was kept.");
        }
    }
}

// ---------------------------------------------------------------------------
// VERSION 6 - A 2D ARC: LABEL IN ITS VIEW, THEN READ IT BACK
// ---------------------------------------------------------------------------

if (refused == null && line2d != null)
{
    var lineWord = line2d is DetailCurve ? "detail line" : "symbolic line";
    var what = (diameter ? "diameter" : "radius") + " of the " + lineWord + "'s arc " + line2d.UniqueId + " (radius "
        + mm(lineArc.Radius) + " mm) in \"" + lineView.Name + "\"";
    // Where the dimension's text sits: the arc's middle, or a point on a full circle.
    var origin = lineArc.IsBound ? lineArc.Evaluate(0.5, true)
        : lineArc.Center + lineArc.XDirection.Normalize() * lineArc.Radius;
    Dimension dimension;
    try
    {
        dimension = diameter
            ? doc.FamilyCreate.NewDiameterDimension(lineView, lineArc.Reference, origin)
            : doc.FamilyCreate.NewRadialDimension(lineView, lineArc.Reference, origin);
        if (dimension == null) throw new InvalidOperationException("Revit made no dimension and raised no error.");
        dimension.FamilyLabel = parameter;
    }
    catch (Exception ex)
    {
        throw new InvalidOperationException("Revit refused to label the " + what + " with \"" + parameter.Definition.Name
            + "\": " + ex.Message + " NOTHING from this call was kept.");
    }

    doc.Regenerate();

    var readLabel = dimension.FamilyLabel;
    var reads = dimension.Value;
    var holds = doc.FamilyManager.CurrentType.AsDouble(parameter);
    if (readLabel == null || readLabel.Id != parameter.Id)
        throw new InvalidOperationException("The dimension was made and does not carry \"" + parameter.Definition.Name
            + "\" afterwards. NOTHING from this call was kept.");
    if (!reads.HasValue || !holds.HasValue || Math.Abs(reads.Value - holds.Value) > halfMillimetre)
        throw new InvalidOperationException("The labelled dimension reads "
            + (reads.HasValue ? mm(reads.Value) + " mm" : "nothing") + " and \"" + parameter.Definition.Name
            + "\" holds " + (holds.HasValue ? mm(holds.Value) + " mm" : "nothing") + ". NOTHING from this call was kept.");
    // A FAMILY'S DIMENSION BELONGS TO NO VIEW. Measured 2026-11-12 on Revit 2020
    // (Group NF, NF10, row 5b-1572): a diameter dimension made on a symbolic arc
    // in "Ref. Level" read back with no Owner View at all. So no view is right;
    // a dimension that belongs to ANOTHER view is still refused.
    if (dimension.OwnerViewId != null && !dimension.OwnerViewId.Equals(ElementId.InvalidElementId)
        && !dimension.OwnerViewId.Equals(lineView.Id))
        throw new InvalidOperationException("The labelled dimension is not in \"" + lineView.Name + "\" ("
            + lineView.ViewType + ", id " + lineView.Id + "), the view the arc was labelled in - Revit gives it "
            + (dimension.OwnerViewId == null || dimension.OwnerViewId.Equals(ElementId.InvalidElementId) ? "no view"
               : "\"" + doc.GetElement(dimension.OwnerViewId).Name + "\" (" + ((View)doc.GetElement(dimension.OwnerViewId)).ViewType
                 + ", id " + dimension.OwnerViewId + ")")
            + ". NOTHING from this call was kept.");
    var arcNow = line2d.GeometryCurve as Arc;
    var radiusAsked = diameter ? holds.Value / 2 : holds.Value;
    if (arcNow == null || Math.Abs(arcNow.Radius - radiusAsked) > halfMillimetre)
        throw new InvalidOperationException("After the label the " + lineWord + " reads "
            + (arcNow == null ? "no arc" : "a radius of " + mm(arcNow.Radius) + " mm") + ", not the " + mm(radiusAsked)
            + " mm \"" + parameter.Definition.Name + "\" gives it. NOTHING from this call was kept.");

    valueMm = Math.Round(reads.Value * 304.8, 2);
    labelled = "The " + what + ", labelled \"" + parameter.Definition.Name + "\", reading " + mm(reads.Value) + " mm"
        + " - the arc's radius read back at " + mm(arcNow.Radius) + " mm.";
    findings.Add(labelled);
    if (lineViewNote != null) findings.Add(lineViewNote);
    findings.Add("FLEX_FAMILY with \"" + parameter.Definition.Name + "\" at two different sizes is what shows the arc "
        + "following. Where the arc's ends are locked to planes, those planes hold its ends while its radius moves.");
}

if (refused == null && blend == null && plainBlend == null && line2d == null)
{
    Dimension dimension;
    var what = arc != null ? (diameter ? "diameter" : "radius") + " of the " + (target is Extrusion
            ? "extrusion's sketched circle" : "revolve's profile circle") + " (radius " + mm(arc.Radius) + " mm)"
        : centreArc != null ? "distance of the revolve's profile circle from its axis, from \"" + axisPlane.Name
            + "\" to " + (centrePlane == null ? "a new reference plane" : "\"" + centrePlane.Name + "\"") + " through the "
            + "circle's centre, " + mm(along.Length) + " mm out"
        : "radius of the revolve, from \"" + axisPlane.Name + "\" to its profile line " + mm(along.Length) + " mm out";
    var lockNote = "";
    // A sentence of Heron's own from inside the try below - a reference
    // checked and found missing, or Revit's refusal put into words - thrown
    // as it is, never wrapped as "Revit refused".
    string ownProblem = null;
    try
    {
        if (arc != null && onThisCircle != null) dimension = onThisCircle;
        else if (arc != null)
            dimension = diameter
                ? doc.FamilyCreate.NewDiameterDimension(view, arc.Reference, arc.Evaluate(0.5, true))
                : doc.FamilyCreate.NewRadialDimension(view, arc.Reference, arc.Evaluate(0.5, true));
        else
        {
            // The axis is locked to the plane first, so the plane holds it while
            // the profile line, or the circle, moves.
            try
            {
                var alignment = doc.FamilyCreate.NewAlignment(view, axisPlane.GetReference(),
                    ((Revolution)target).Axis.GeometryCurve.Reference);
                alignment.IsLocked = true;
                lockNote = " Its axis is locked to \"" + axisPlane.Name + "\".";
            }
            catch (Exception lockFailure)
            {
                lockNote = " Its axis was NOT locked to \"" + axisPlane.Name + "\" (" + lockFailure.Message + ") - the "
                    + "plane still holds the dimension, which is what kept the axis in place when this was measured.";
            }
            // A TORUS: the circle's centre locked to a plane through it, and
            // that plane dimensioned from the axis's plane. A dimension straight
            // to the centre point is refused by Revit ("Invalid number of
            // references", measured 2026-10-03 on a scratch family); the centre
            // point does take an alignment once its reference is read back
            // from its stable form.
            if (centreArc != null)
            {
                var sketchNormal = ((Revolution)target).Sketch.SketchPlane.GetPlane().Normal;
                if (centrePlane == null)
                {
                    centrePlane = doc.FamilyCreate.NewReferencePlane(centreArc.Center + along.Direction.CrossProduct(sketchNormal),
                        centreArc.Center, sketchNormal, view);
                    var name = parameter.Definition.Name;
                    if (!new FilteredElementCollector(doc).OfClass(typeof(ReferencePlane)).Cast<ReferencePlane>()
                        .Any(p => p.Name == name))
                        centrePlane.Name = name;
                    doc.Regenerate();
                    lockNote += " A reference plane" + (centrePlane.Name == name ? " \"" + name + "\"" : "") + " was made "
                        + "through the circle's centre.";
                }
                var centrePoint = Reference.ParseFromStableRepresentation(doc,
                    centreReference.ConvertToStableRepresentation(doc));
                try
                {
                    var held = doc.FamilyCreate.NewAlignment(view, centrePlane.GetReference(), centrePoint);
                    held.IsLocked = true;
                    lockNote += " The circle's centre is locked to \"" + centrePlane.Name + "\".";
                }
                catch (Exception centreFailure)
                {
                    // Run a second time, the lock is already there and Revit
                    // refuses another; the read-back below still checks the
                    // circle sits on the plane.
                    if (already == null) throw;
                    lockNote += " The circle's centre was not locked again (" + centreFailure.Message + ").";
                }
            }
            if (already != null) dimension = already;
            else
            {
                if (otherReference == null)
                {
                    // The centre plane made just above, checked as the others were.
                    var made = planeReferenceOf(centrePlane);
                    referenceNotes.Add(made.Item2);
                    if (made.Item1 == null)
                    {
                        ownProblem = "On Revit " + release + " the plane \"" + centrePlane.Name + "\" made through the circle's "
                            + "centre gives no reference a straight dimension can measure to, so the circle's distance from the "
                            + "axis cannot be labelled: " + string.Join("; ", referenceNotes) + ". Label it by hand in Edit Revolve.";
                        throw new InvalidOperationException(ownProblem);
                    }
                    otherReference = made.Item1;
                }
                // THE DIMENSION. Both references were read and checked before
                // this; when Revit answers "Invalid number of references" it
                // is asked again with each reference read back from its
                // written form - the plane's, the other's, both - so the
                // answer names the one it would not take as first read. A
                // reference Revit will not read back is not tried; the tries
                // made are counted into the sentence. Any other refusal is
                // thrown as it comes.
                var secondName = centreArc == null ? "the profile line's" : "the centre plane's";
                var planeAgain = readAgain(planeReference, true);
                var otherAgain = readAgain(otherReference, centreArc != null);
                var tries = new[] {
                    Tuple.Create(planeReference, otherReference, ""),
                    Tuple.Create(planeAgain, otherReference, "the plane's"),
                    Tuple.Create(planeReference, otherAgain, secondName),
                    Tuple.Create(planeAgain, otherAgain, "both") };
                dimension = null;
                Exception last = null;
                var asked = new List<string>();
                foreach (var attempt in tries)
                {
                    if (attempt.Item1 == null || attempt.Item2 == null) continue;
                    asked.Add(attempt.Item3.Length == 0 ? "as read" : "with " + attempt.Item3 + " read back");
                    var references = new ReferenceArray();
                    references.Append(attempt.Item1);
                    references.Append(attempt.Item2);
                    try { dimension = doc.FamilyCreate.NewDimension(view, along, references); }
                    catch (Exception refusal)
                    {
                        last = refusal;
                        dimension = null;
                        if ((refusal.Message ?? "").IndexOf("Invalid number of references", StringComparison.OrdinalIgnoreCase) < 0)
                            throw;
                        continue;
                    }
                    if (dimension == null) continue;
                    if (attempt.Item3 == "both")
                        lockNote += " Revit took the dimension only once both references were read again from their written "
                            + "forms - neither as first read.";
                    else if (attempt.Item3.Length > 0)
                        lockNote += " Revit took the dimension only once " + attempt.Item3 + " reference was read again from its "
                            + "written form - that is the one it would not take as first read.";
                    break;
                }
                if (dimension == null)
                {
                    ownProblem = "Revit " + release + " would not take one of the two references for the " + what
                        + ", asked " + asked.Count + (asked.Count == 1 ? " time" : " times") + " (" + string.Join(", ", asked)
                        + ") with both read before the call: " + string.Join("; ", referenceNotes) + "." + lockNote
                        + " Which of the two it refused Revit does not say; "
                        + (last == null ? "it gave no dimension and no words." : "its words were \"" + last.Message + "\".");
                    throw new InvalidOperationException(ownProblem);
                }
            }
        }
        if (dimension != already && dimension != onThisCircle) dimension.FamilyLabel = parameter;
    }
    catch (Exception ex)
    {
        if (ownProblem != null)
            throw new InvalidOperationException("Nothing was labelled. " + ownProblem + " NOTHING from this call was kept.");
        throw new InvalidOperationException("Revit refused to label the " + what + " with \"" + parameter.Definition.Name
            + "\": " + ex.Message + " NOTHING from this call was kept.");
    }

    doc.Regenerate();

    var readLabel = dimension.FamilyLabel;
    var reads = dimension.Value;
    var holds = doc.FamilyManager.CurrentType.AsDouble(parameter);
    if (readLabel == null || readLabel.Id != parameter.Id)
        throw new InvalidOperationException("The dimension was made and does not carry \"" + parameter.Definition.Name
            + "\" afterwards. NOTHING from this call was kept.");
    if (!reads.HasValue || !holds.HasValue || Math.Abs(reads.Value - holds.Value) > halfMillimetre)
        throw new InvalidOperationException("The labelled dimension reads "
            + (reads.HasValue ? mm(reads.Value) + " mm" : "nothing") + " and \"" + parameter.Definition.Name
            + "\" holds " + (holds.HasValue ? mm(holds.Value) + " mm" : "nothing") + ". NOTHING from this call was kept.");

    // A TORUS'S CIRCLE MUST SIT ON THE PLANE THE LABEL MOVES.
    if (centreArc != null)
    {
        var onPlane = false;
        var plane = centrePlane.GetPlane();
        foreach (CurveArray loop in ((Revolution)target).Sketch.Profile)
            foreach (Curve curve in loop)
            {
                var round = curve as Arc;
                if (round != null && Math.Abs(round.Radius - centreArc.Radius) <= halfMillimetre
                    && Math.Abs(plane.Normal.DotProduct(round.Center - plane.Origin)) <= halfMillimetre)
                    onPlane = true;
            }
        if (!onPlane)
            throw new InvalidOperationException("After the label, the revolve's circle does not sit on \"" + centrePlane.Name
                + "\", so the ring would not follow \"" + parameter.Definition.Name + "\". NOTHING from this call was kept.");
    }

    valueMm = Math.Round(reads.Value * 304.8, 2);
    labelled = "The " + what + ", " + (dimension == already || dimension == onThisCircle ? "already labelled" : "labelled") + " \""
        + parameter.Definition.Name + "\" inside the form's sketch, reading "
        + mm(reads.Value) + " mm." + lockNote;
    findings.Add(labelled);
    if (sharedWith > 0)
        findings.Add("\"" + parameter.Definition.Name + "\" also labels " + sharedWith + " other round size"
            + (sharedWith == 1 ? "" : "s") + " in this family. FLEX_FAMILY with it at two different sizes is what shows "
            + "every circle on it following.");
    if (referenceNotes.Count > 0)
        findings.Add("Its two references, read on Revit " + release + " before the dimension was asked for: "
            + string.Join("; ", referenceNotes) + ".");
    findings.Add("The dimension is in the sketch, where Edit " + (target is Extrusion ? "Extrusion" : "Revolve") + " shows it. "
        + "FLEX_FAMILY with \"" + parameter.Definition.Name + "\" at two different sizes is what shows the form following.");
}

// ---------------------------------------------------------------------------
// A SWEPT BLEND: LABEL, LOCK, THEN READ EVERY SIZE BACK
// ---------------------------------------------------------------------------

if (refused == null && (blend != null || plainBlend != null))
{
    // VERSION 10: a plain blend's circles take the profile circles' road.
    var formSaid = plainBlend != null ? "blend" : "swept blend";
    var made = new List<Dimension>();
    var notes = new List<string>();
    var name = parameter.Definition.Name;
    var what = "";
    try
    {
        if (pathArc != null)
        {
            what = (diameter ? "diameter" : "radius") + " of the swept blend's path arc";
            if (pathAlready != null)
            {
                made.Add(pathAlready);
                notes.Add("The path arc already carried \"" + name + "\".");
            }
            else
            {
                var d = diameter
                    ? doc.FamilyCreate.NewDiameterDimension(pathView, pathArc.Reference, pathArc.Evaluate(0.5, true))
                    : doc.FamilyCreate.NewRadialDimension(pathView, pathArc.Reference, pathArc.Evaluate(0.5, true));
                d.FamilyLabel = parameter;
                made.Add(d);
            }
            // THE CENTRE HELD - locked to every named reference plane through
            // it, square to the path's plane, as a revolve's axis is.
            var drawn = doc.GetElement(pathArc.Reference) as CurveElement;
            Reference centrePoint = null;
            try { centrePoint = drawn == null ? null : drawn.CenterPointReference; } catch (Exception) { }
            var through = new FilteredElementCollector(doc).OfClass(typeof(ReferencePlane)).Cast<ReferencePlane>()
                .Where(rp => (rp.Name ?? "").Length > 0
                    && Math.Abs(rp.GetPlane().Normal.DotProduct(pathNormal)) < 1e-6
                    && Math.Abs(rp.GetPlane().Normal.DotProduct(pathArc.Center - rp.GetPlane().Origin)) <= halfMillimetre / 10)
                .ToList();
            foreach (var rp in through)
            {
                if (centrePoint == null) break;
                try
                {
                    var held = doc.FamilyCreate.NewAlignment(pathView, rp.GetReference(),
                        Reference.ParseFromStableRepresentation(doc, centrePoint.ConvertToStableRepresentation(doc)));
                    held.IsLocked = true;
                    notes.Add("Its centre is locked to \"" + rp.Name + "\".");
                }
                catch (Exception lockFailure)
                {
                    notes.Add("Its centre was not locked to \"" + rp.Name + "\" (" + lockFailure.Message + ").");
                }
            }
            if (through.Count == 0)
                notes.Add("No named reference plane runs through the path's centre, so the sketch alone holds it - "
                    + "measured, an arc whose radius alone was labelled kept its centre.");
        }
        else if (circles.Count > 0)
        {
            what = (diameter ? "diameter" : "radius") + " of " + circles.Count + (plainBlend != null
                ? " circle(s) or arc(s) of the blend's " + string.Join(" and ", endsLabelled.Select(e => e.Item1))
                : " profile circle(s) of the swept blend");
            foreach (var circle in circles)
            {
                if (circle.Item3)
                {
                    notes.Add((plainBlend != null ? "A circle" : "A profile circle") + " already carried \"" + name + "\".");
                    continue;
                }
                var d = diameter
                    ? doc.FamilyCreate.NewDiameterDimension(circle.Item2, circle.Item1.Reference, circle.Item1.Evaluate(0.5, true))
                    : doc.FamilyCreate.NewRadialDimension(circle.Item2, circle.Item1.Reference, circle.Item1.Evaluate(0.5, true));
                d.FamilyLabel = parameter;
                made.Add(d);
            }
        }
        else
        {
            what = "height of " + risers.Count + " profile circle centre(s) off \"" + pathDatum.Name + "\"";
            var centre = risers[0].Item1.Center;
            var profileNormal = risers[0].Item1.Normal.Normalize();
            if (risePlane == null)
            {
                // Drawn in the profile's view, along the path's plane: its
                // normal is the path's.
                var across = pathNormal.CrossProduct(profileNormal).Normalize();
                risePlane = doc.FamilyCreate.NewReferencePlane(centre + across, centre - across, profileNormal, riseView);
                if (!new FilteredElementCollector(doc).OfClass(typeof(ReferencePlane)).Cast<ReferencePlane>()
                        .Any(p => p.Name == name)
                    && !new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<Level>().Any(l => l.Name == name))
                    risePlane.Name = name;
                doc.Regenerate();
                notes.Add("A reference plane" + (risePlane.Name == name ? " \"" + name + "\"" : "") + " was made through "
                    + "the centre, parallel to \"" + pathDatum.Name + "\".");
            }
            foreach (var riser in risers)
            {
                try
                {
                    var held = doc.FamilyCreate.NewAlignment(riseView, risePlane.GetReference(),
                        Reference.ParseFromStableRepresentation(doc, riser.Item3.ConvertToStableRepresentation(doc)));
                    held.IsLocked = true;
                    notes.Add("A profile circle's centre is locked to \"" + risePlane.Name + "\".");
                }
                catch (Exception lockFailure)
                {
                    // Run a second time, the lock is already there and Revit
                    // refuses another; the read-back below still checks the
                    // centre sits on the plane.
                    if (riseAlready == null) throw;
                    notes.Add("A profile circle's centre was not locked again (" + lockFailure.Message + ").");
                }
            }
            if (riseAlready != null)
            {
                made.Add(riseAlready);
                notes.Add("\"" + risePlane.Name + "\" was already labelled \"" + name + "\" from \"" + pathDatum.Name
                    + "\" - used as it is.");
            }
            else
            {
                var origin = blend.PathSketch.SketchPlane.GetPlane().Origin;
                var foot = centre - pathNormal.Multiply(pathNormal.DotProduct(centre - origin));
                var references = new ReferenceArray();
                references.Append(pathDatumReference);
                references.Append(risePlane.GetReference());
                var d = doc.FamilyCreate.NewDimension(riseView, Line.CreateBound(foot, centre), references);
                d.FamilyLabel = parameter;
                made.Add(d);
            }
        }
    }
    catch (Exception ex)
    {
        throw new InvalidOperationException("Revit refused to label the " + formSaid + " with \"" + name + "\": " + ex.Message
            + " NOTHING from this call was kept.");
    }

    doc.Regenerate();

    // READ BACK: every dimension carries the parameter and reads its value.
    var holds = doc.FamilyManager.CurrentType.AsDouble(parameter);
    if (!holds.HasValue)
        throw new InvalidOperationException("\"" + name + "\" holds no value after the label. NOTHING from this call was kept.");
    foreach (var d in made)
    {
        FamilyParameter readLabel = null;
        try { readLabel = d.FamilyLabel; } catch (Exception) { }
        var reads = d.Value;
        if (readLabel == null || readLabel.Id != parameter.Id)
            throw new InvalidOperationException("A dimension was made and does not carry \"" + name + "\" afterwards. "
                + "NOTHING from this call was kept.");
        if (!reads.HasValue || Math.Abs(reads.Value - holds.Value) > halfMillimetre)
            throw new InvalidOperationException("A labelled dimension reads " + (reads.HasValue ? mm(reads.Value) + " mm" : "nothing")
                + " and \"" + name + "\" holds " + mm(holds.Value) + " mm. NOTHING from this call was kept.");
    }

    // A RISE MUST LEAVE EVERY CENTRE ON THE PLANE THE LABEL MOVES.
    if (risers.Count > 0)
    {
        var plane = risePlane.GetPlane();
        foreach (var riser in risers)
        {
            var sketch = doc.GetElement(riser.Item2) as Sketch;
            var onPlane = false;
            if (sketch != null)
                foreach (CurveArray loop in sketch.Profile)
                    foreach (Curve curve in loop)
                    {
                        var round = curve as Arc;
                        if (round != null && Math.Abs(round.Radius - riser.Item1.Radius) <= halfMillimetre
                            && Math.Abs(plane.Normal.DotProduct(round.Center - plane.Origin)) <= halfMillimetre)
                            onPlane = true;
                    }
            if (!onPlane)
                throw new InvalidOperationException("After the label, a profile circle's centre does not sit on \""
                    + risePlane.Name + "\", so it would not follow \"" + name + "\". NOTHING from this call was kept.");
        }
    }

    // VERSION 10: THE BLEND'S OWN CIRCLES, read again.
    foreach (var end in endsLabelled)
    {
        var radiusHeld = diameter ? holds.Value / 2 : holds.Value;
        var radiiRead = end.Item2.Profile.Cast<CurveArray>().SelectMany(loop => loop.Cast<Curve>()).OfType<Arc>()
            .Select(a => a.Radius).ToList();
        if (!radiiRead.Any(x => Math.Abs(x - radiusHeld) <= halfMillimetre))
            throw new InvalidOperationException("After the label the blend's " + end.Item1 + " has "
                + (radiiRead.Count == 0 ? "no circle" : "radii of " + string.Join(", ", radiiRead.Select(x => mm(x)).Distinct()) + " mm")
                + ", not the " + mm(radiusHeld) + " mm \"" + name + "\" gives it. NOTHING from this call was kept.");
    }

    valueMm = Math.Round(holds.Value * 304.8, 2);
    labelled = "The " + what + ", labelled \"" + name + "\" inside the " + formSaid + "'s sketches"
        + (made.Count > 1 ? " (" + made.Count + " dimensions)" : "") + ", reading " + mm(holds.Value) + " mm."
        + (notes.Count > 0 ? " " + string.Join(" ", notes) : "");
    findings.Add(labelled);
    findings.Add("The dimensions are in the sketches, where Edit " + (plainBlend != null ? "Blend" : "Swept Blend")
        + " shows them. FLEX_FAMILY with \"" + name + "\" at two different sizes is what shows the form following.");
    if (plainBlend != null)
        findings.Add("The label holds the size, not the place. LOCK_FORM_SKETCH_TO_PLANES locks the centres of the blend's "
            + "base and top circles to the planes through them, so they stay where they are when the family flexes.");
}

// ---------------------------------------------------------------------------
// VERSION 9 - THE FORMULA PUT BACK, AND EVERYTHING ON IT READ AGAIN
// ---------------------------------------------------------------------------

if (refused == null && formulaAside)
{
    var driving = parameter.Definition.Name;
    try
    {
        doc.FamilyManager.SetFormula(parameter, formulaKept);
        doc.Regenerate();
    }
    catch (Exception ex)
    {
        throw new InvalidOperationException("The size was labelled with \"" + driving + "\", and Revit would not take its "
            + "formula (= " + formulaKept + ") back: " + ex.Message + " NOTHING from this call was kept.");
    }

    var formulaNow = hasFormula(parameter) ? parameter.Formula ?? "" : "";
    var givesNow = doc.FamilyManager.CurrentType.AsDouble(parameter);
    if (formulaNow.Length == 0 || !givesNow.HasValue || Math.Abs(givesNow.Value - formulaGives) > 1e-6)
        throw new InvalidOperationException("The formula of \"" + driving + "\" (= " + formulaKept + ") was put back and reads "
            + (formulaNow.Length == 0 ? "empty" : "\"" + formulaNow + "\"") + ", giving "
            + (givesNow.HasValue ? mm(givesNow.Value) + " mm" : "nothing") + " where it gave " + mm(formulaGives)
            + " mm. NOTHING from this call was kept.");

    // EVERY OTHER VALUE AS IT WAS. A formula that uses this one was worked out at the size
    // as drawn meanwhile, and Revit does not work it out again by itself when this formula
    // goes back (Group UH, UH1), so each such formula is set once more, in as many rounds
    // as they hang on each other.
    var otherwise = readOtherwise();
    try
    {
        for (var left = otherwise.Count + 1; otherwise.Count > 0 && otherwise.Count < left; )
        {
            left = otherwise.Count;
            var again = otherwise.Select(o => o.Item1).Where(p => hasFormula(p)).GroupBy(p => p.Id).Select(g => g.First()).ToList();
            if (again.Count == 0) break;
            foreach (var p in again)
            {
                var text = p.Formula;
                doc.FamilyManager.SetFormula(p, null);
                doc.FamilyManager.SetFormula(p, text);
            }
            doc.Regenerate();
            otherwise = readOtherwise();
        }
    }
    catch (Exception ex)
    {
        throw new InvalidOperationException("The formula of \"" + driving + "\" was put back, and Revit would not work out again "
            + "what uses it: " + ex.Message + " NOTHING from this call was kept.");
    }
    // Only a formula that uses a reporting parameter may read otherwise: that one reads the
    // geometry, which the label is there to change.
    var own = doc.FamilyManager.Parameters.Cast<FamilyParameter>().ToList();
    var readsShape = usesAny(own.Where(p => p.IsReporting).Select(p => p.Definition.Name).ToList(),
        own.Where(p => hasFormula(p)).Select(p => new[] { p.Definition.Name, p.Formula ?? "" }).ToList(),
        own.Select(p => p.Definition.Name).ToList());
    Func<IEnumerable<Tuple<FamilyParameter, string, object>>, List<string>> named = rows =>
        rows.Select(o => "\"" + o.Item1.Definition.Name + "\" in type \"" + o.Item2 + "\"").Distinct().ToList();
    Func<List<string>, string> firstTen = all => string.Join(", ", all.Take(10)) + (all.Count > 10 ? " and " + (all.Count - 10) + " more" : "");
    var differ = named(otherwise.Where(o => !readsShape.Contains(o.Item1.Definition.Name)));
    if (differ.Count > 0)
        throw new InvalidOperationException("With the formula of \"" + driving + "\" back, these do not read what they did: "
            + firstTen(differ) + ". NOTHING from this call was kept.");
    var follow = named(otherwise);
    if (follow.Count > 0)
        findings.Add("THESE READ OTHERWISE NOW: " + firstTen(follow) + ". Their formulas use a parameter that reads the geometry, "
            + "which the label changed. Look at them.");

    var onParameter = labelledWith(parameter);
    if (onParameter.Count == 0)
        throw new InvalidOperationException("With its formula back, no dimension carries \"" + driving + "\". NOTHING from this "
            + "call was kept.");
    foreach (var d in onParameter)
    {
        var readsNow = d.Value;
        if (!readsNow.HasValue || Math.Abs(readsNow.Value - givesNow.Value) > halfMillimetre)
            throw new InvalidOperationException("With its formula back, \"" + driving + "\" gives " + mm(givesNow.Value)
                + " mm and a dimension it labels reads " + (readsNow.HasValue ? mm(readsNow.Value) + " mm" : "nothing")
                + ". NOTHING from this call was kept.");
    }

    // THE CIRCLE ITSELF, where one can be read again plainly.
    var radiusGiven = diameter ? givesNow.Value / 2 : givesNow.Value;
    var radiiNow = new List<double>();
    if (line2d != null)
    {
        var arcAfter = line2d.GeometryCurve as Arc;
        if (arcAfter != null) radiiNow.Add(arcAfter.Radius);
    }
    else if (target is Extrusion)
        foreach (CurveArray loop in ((Extrusion)target).Sketch.Profile)
            foreach (Curve curve in loop)
                if (curve is Arc) radiiNow.Add(((Arc)curve).Radius);
    foreach (var end in endsLabelled)
        radiiNow.AddRange(end.Item2.Profile.Cast<CurveArray>().SelectMany(loop => loop.Cast<Curve>()).OfType<Arc>()
            .Select(a => a.Radius));
    if ((line2d != null || target is Extrusion || plainBlend != null) && !radiiNow.Any(r => Math.Abs(r - radiusGiven) <= halfMillimetre))
        throw new InvalidOperationException("With its formula back, \"" + driving + "\" gives a radius of " + mm(radiusGiven)
            + " mm and the circle reads " + (radiiNow.Count == 0 ? "none" : string.Join(", ", radiiNow.Select(r => mm(r)).Distinct()))
            + " mm. NOTHING from this call was kept.");

    Func<double, string> fine = feet => Math.Round(feet * 304.8, 4).ToString(invariant);
    valueMm = Math.Round(givesNow.Value * 304.8, 2);
    var formulaSaid = "\"" + driving + "\" has a formula (= " + formulaNow + ") giving " + fine(givesNow.Value)
        + " mm, and the size was drawn at " + fine(sizeDrawn) + " mm. Revit labels with such a parameter only when the two "
        + "agree, so the formula was cleared, the size labelled as drawn, and the formula put back: it now reads "
        + fine(givesNow.Value) + " mm.";
    labelled += " " + formulaSaid;
    findings.Add(formulaSaid);
}

// VERSION 10: AND WHERE THE FORM LIES NOW. Along the way an extrusion or a blend runs
// it must be where it was, or the call fails; any other shift is said.
if (refused == null && target != null)
{
    var runs = target is Extrusion ? ((Extrusion)target).Sketch : plainBlend != null ? plainBlend.BottomSketch : null;
    var liesNow = formLiesAt();
    if (layAt == null || liesNow == null)
        findings.Add("NOT READ: where the form lies in the family, so whether the label moved it is not known. Look at it.");
    else
    {
        var shift = formShift(layAt, liesNow, runs == null || runs.SketchPlane == null ? -1 : axisOf(runs.SketchPlane.GetPlane().Normal));
        if (shift.Item1)
            throw new InvalidOperationException("The label moved the form: in the family it lies at " + shift.Item2 + ". A label holds a "
                + "size and must not move what it measures. NOTHING from this call was kept.");
        if (shift.Item2.Length > 0) findings.Add("THE FORM MOVED with the label: " + shift.Item2 + ". Look at it before going on.");
    }
}

if (refused != null) findings.Add(refused);
