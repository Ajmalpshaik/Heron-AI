// NOT STANDALONE. Assumes `doc` and `which` are in scope; leaves `formCount`,
// `formList`, `combinationList`, `scanned`, `notAFamily`, `elements`,
// `twoDCount`, `twoDList`, `finishedSize`, `refused` and `findings` behind.
//
// VERSION 10 (2026-12-27, GitHub issue #2216) - THE FINISHED SIZE. "Together
// reaching" counts the voids and every solid as drawn, so a family with cut ends
// read wider than it is and no line gave its size. `finishedSize` is what is left:
// the solids once cut and joined and the nested families, voids left out, in the
// current type, and each join or cut says its own. Measured from points on the
// finished faces beside Revit's own box, and where a curved side makes the two
// differ it says by how much. Every type in turn needs the family changed and put
// back, which a read cannot do: FLEX_FAMILY with trials=types.
//
// VERSION 9 (2026-12-26, GitHub issue #2210) - EACH SOLID'S MATERIAL. "Which
// material does each form in this family have" had no answer: a line gave the
// subcategory and never the material. Now a solid's line says it after the
// volume, as LINK_FAMILY_PARAMETER reads it back: the material's name, "By
// Category" when none is set, and the family parameter it is linked to - its
// value then is the current type's. A void has none to show and says nothing.
//
// VERSION 8 (2026-12-03, FRAGMENT-ISSUES 5b-295, issue #920) - A CUT OR JOINED
// SOLID DOES NOT READ "0 L". Measured 2026-10-02, Revit 2024: a minibus body
// cut by a void with COMBINE_FAMILY_FORMS - which itself measured 33288.157 L
// before and 31796.287 L after - listed here as "0 L", while every uncut form
// read its real volume. Revit gives the cut body to the COMBINATION, which is
// where COMBINE_FAMILY_FORMS reads it. So every join or cut in
// `combinationList` carries its own volume, read the same way, and a solid
// that reads no volume of its own while it is in one says so and points there
// - a 0 that reads as an empty form is never printed for it. A solid in no
// join or cut prints as before. Written first on 2026-11-11 (commit ae7a4c59)
// and lost at a merge the next day (row 5b-1588); put back on the owner's
// answer on issue #920, 2026-12-03: "Put it back now as version 8."
//
// VERSION 7 (2026-11-21, row 5b-1911, issue #1111) - NOTHING TYPED IS ECHOED,
// AND A BOUND ON `twoDList`. The add-in sends every list of text a fragment
// leaves at its top level whole beside the answer, and version 6 still left
// four: `parts` and `ids` printed every id typed in `which` twice more (a
// 60-id call added about 120 echoed lines), `words` the kinds typed, and
// `problems` repeated `refused` - which `findings` carries too. Everything
// after the outputs is now read inside ONE block, so none of those lists
// leaves the script; no output was renamed or dropped. `twoDList` had no
// bound: it now holds the first `formsDescribed` (60) 2D lines, and past that
// ONE line says how many more, their ids (the first 240) and how to read them
// - `formList`'s rule. `twoDCount` still counts every 2D element read, and
// `elements` still hands on every one a 2D kind or an id named (version 5's rule).
//
// VERSION 6 (2026-11-20, issue #1051 item A1) - ONE COPY OF THE LIST, AND A
// BOUND ON IT. Version 5 kept each form's line in a list beside `formList`,
// and the add-in sends such a list whole, so every line came twice: 98 forms
// answered 50,871 characters and 130 answered 57,449, more than the chat can
// show. The lines (and the joins') are now kept where they are read, and
// `formList` opens with the count, solid and void, and how far the forms reach
// together; then each form's line once, the first `formsDescribed` (60); past
// that ONE line saying how many more, their ids (the first 240) and how to
// read them. `elements` still hands on EVERY form read, so a selection or a
// delete chained after this reaches all of them. Nothing matched, `formList`
// stays empty, as before.
//
// VERSION 5 (2026-11-11, row 5b-1496) - THE FAMILY'S 2D SIDE TOO, on the
// owner's word: no second tool for the same kind of job. Beside the forms,
// every DETAIL LINE, SYMBOLIC LINE, FILLED and MASKING REGION and NESTED
// FAMILY in the family is read into `twoDList`: its view or plane, ends in
// millimetres (an arc's centre and radius), line style or region type, a
// symbolic line's visibility settings, its Visible and what that is linked to,
// a nested family's type, point, rotation, mirror and parameter links - and
// every dimension and alignment that references it, in words: "locked along
// Head Top", "locked at an end to Tip", "labelled Length to ...", "EQ with".
// A filled region's sketch edges are its own (GetDependentElements), counted
// under it and never listed as loose lines. `which` takes the 2D kinds - "2d",
// "detail line", "symbolic line", "line", "filled region", "masking region",
// "region", "nested" - and their ids, mixed with forms' ids as one list. A call
// naming only form words reads no 2D, and one naming only 2D words reads no
// form, so every version 4 call answers its forms exactly as before.
//
// READS ONLY. Nothing is changed, and nothing is highlighted - SET_SELECTION
// does that with the `elements` this leaves, and DELETE_ELEMENTS deletes them.
//
// VERSION 4 (2026-11-01) took in SELECT_FAMILY_FORMS, which picked the same
// forms by the same ids or kinds and handed them on, and is DEPRECATED, merged
// into this card. What it did that this did not is here now: the forms read
// are handed on as `elements` - in the order their ids were named, each once
// - for SET_SELECTION, DELETE_ELEMENTS or any tool that takes elements; a call
// that reads nothing says why in `refused`; and "freeform" is a kind, as a
// FreeFormElement is a form. ALL OR NOTHING as that card was: one id that is
// not a form refuses the call and `elements` stays EMPTY, so a delete after it
// can never reach part of a list.
//
// NOTHING NAMED, NOTHING HANDED ON - the conflict, and the safer rule kept.
// SELECT_FAMILY_FORMS refused a call that named no form; this card reads
// every form when `which` is left out (row 5b-488). Both stand: left out,
// `which` binds the card's own "not named" - every form is READ, as before,
// and NONE is handed on, so a delete chained after it has nothing to delete.
// Typing "all" names every form and hands them all on.
//
// EVERY FORM IN THE FAMILY OPEN IN THE FAMILY EDITOR, with the id a later step
// names it by: what kind it is, solid or void, the plane its sketch is on, its
// extent and a solid's volume and material, its subcategory, where it shows, and
// the join or cut it belongs to. The question asked before locking, labelling, cutting or
// hiding anything - and the only way to name a form made by hand, which no form
// tool gave an id for.
//
// ONE LINE, NOT A LIST. A list is cut to three entries before anyone reads it,
// and the whole of this is the answer - the reason REPORT_FAMILY_PARAMETERS
// answers on one line too.
//
// `which` NARROWS IT: "all" or nothing for every form, or kinds and sides with
// commas between - "void", "extrusion", "solid, revolve". A form is kept when it
// matches every word given, so "void, extrusion" is the void extrusions.
//
// OR THE IDS THE FORM TOOLS GAVE BACK (version 3, row 5b-1312) - the long
// UniqueId each answers with and this lists, commas between - so one form's
// extents are read after a flex without the rest. Read as SELECT_FAMILY_FORMS
// reads them: a part that is not a kind or side is an id; ids and words are not
// mixed in one call; and one id that is not a form of this family refuses the
// whole call, each bad one named, before anything is read. The short number
// Select by ID shows is refused with that said - an ElementId built from typed
// text is the constructor that changed at 2024.

var findings = new List<string>();
var formCount = 0;
var formList = "";
// VERSION 5: the family's 2D side.
var twoDCount = 0;
var twoDList = "";
var combinationList = "";
// VERSION 10 (issue #2216).
var finishedSize = "";
var scanned = 0;
var notAFamily = false;
// VERSION 4, from SELECT_FAMILY_FORMS.
var elements = new List<Element>();
string refused = null;

var invariant = System.Globalization.CultureInfo.InvariantCulture;
Func<double, string> mm = feet => Math.Round(feet * 304.8, 1).ToString(invariant);
Func<string, string> squash = text =>
    new string((text ?? "").ToLowerInvariant().Where(c => char.IsLetterOrDigit(c)).ToArray());

Func<GenericForm, string> kindOf = f => f is Extrusion ? "extrusion" : f is Revolution ? "revolve"
    : f is Blend ? "blend" : f is SweptBlend ? "swept blend" : f is Sweep ? "sweep"
    : f is FreeFormElement ? "freeform" : "form";

// The sketch a form stands on, by its plane's name - the work plane it was
// drawn on. Each kind keeps it under a different name.
Func<GenericForm, string> planeOf = f =>
{
    Sketch sketch = null;
    try
    {
        if (f is Extrusion) sketch = ((Extrusion)f).Sketch;
        else if (f is Revolution) sketch = ((Revolution)f).Sketch;
        else if (f is Blend) sketch = ((Blend)f).BottomSketch;
        else if (f is SweptBlend) sketch = ((SweptBlend)f).PathSketch;
        else if (f is Sweep) sketch = ((Sweep)f).PathSketch;
    }
    catch (Exception) { }
    var plane = sketch == null ? null : sketch.SketchPlane;
    return plane == null ? "(no sketch plane)" : "on " + plane.Name;
};

// VERSION 7 (row 5b-1911): EVERYTHING BELOW IS ONE BLOCK, closed at the end of
// the file, so the lists it keeps - `parts`, `ids`, `words`, `problems` and the
// rest - stay inside the read and are not sent whole beside the answer. Only
// the outputs above leave the script. (Not re-indented, so the change reads.)
{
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
// ---- END OF WHAT FLEX_FAMILY HOLDS TOO

var known = new[] { "solid", "void", "extrusion", "revolve", "revolution", "blend", "sweep", "sweptblend",
                    "freeform" };
// LEFT OUT, `which` is the card's "not named": every form read, none handed
// on (version 4). Anything typed - "all" included - names what is handed on.
var notNamed = squash(which) == "notnamed";
var parts = (which ?? "").Split(',').Select(p => p.Trim())
    .Where(p => squash(p).Length > 0 && squash(p) != "all" && squash(p) != "notnamed").ToList();
// VERSION 5: the 2D kinds, squashed, and the rows each one keeps.
var twoDWords = new Dictionary<string, string[]>
{
    // "2d" takes a nested family only when it is 2D itself - a detail item or
    // an annotation (Codex review, PR #843); "nested" takes every nested family.
    { "2d", new[] { "detail line", "symbolic line", "filled region", "masking region", "nested 2d" } },
    { "detailline", new[] { "detail line" } }, { "detaillines", new[] { "detail line" } },
    { "symbolicline", new[] { "symbolic line" } }, { "symboliclines", new[] { "symbolic line" } },
    { "line", new[] { "detail line", "symbolic line" } }, { "lines", new[] { "detail line", "symbolic line" } },
    { "filledregion", new[] { "filled region" } }, { "filledregions", new[] { "filled region" } },
    { "maskingregion", new[] { "masking region" } }, { "maskingregions", new[] { "masking region" } },
    { "region", new[] { "filled region", "masking region" } }, { "regions", new[] { "filled region", "masking region" } },
    { "nested", new[] { "nested" } }, { "nestedfamily", new[] { "nested" } }, { "nestedfamilies", new[] { "nested" } },
};
var words = parts.Select(squash).Where(w => known.Contains(w)).ToList();
var words2D = parts.Select(squash).Where(w => twoDWords.ContainsKey(w)).ToList();
var ids = parts.Where(p => !known.Contains(squash(p)) && !twoDWords.ContainsKey(squash(p))).ToList();
var wanted2D = new HashSet<string>(words2D.SelectMany(w => twoDWords[w]));

// VERSION 5: the 2D kind of an element, or null when it is not one read here.
Func<Element, string> kind2D = e =>
{
    if (e is SymbolicCurve) return "symbolic line";
    if (e is DetailCurve) return "detail line";
    var asRegion = e as FilledRegion;
    if (asRegion != null) return asRegion.IsMasking ? "masking region" : "filled region";
    if (e is FamilyInstance) return "nested";
    return null;
};
// A nested family that is 2D itself: it has an owner view, or its family is
// view-based, or it is a detail item or a generic annotation.
Func<FamilyInstance, bool> isViewBased = fi =>
{
    if (fi.OwnerViewId != ElementId.InvalidElementId) return true;
    var fam = fi.Symbol == null ? null : fi.Symbol.Family;
    if (fam != null && fam.FamilyPlacementType == FamilyPlacementType.ViewBased) return true;
    var cat = fi.Category;
    if (cat == null) return false;
    return cat.Id == new ElementId(BuiltInCategory.OST_DetailComponents)
        || cat.Id == new ElementId(BuiltInCategory.OST_GenericAnnotation);
};

// VERSION 6: each form's line, and each join's, is kept INSIDE the block that
// reads them below, not here. The add-in sends every list of text a fragment
// leaves at this level whole beside the answer, so `rows` and `joins` here
// printed every line of `formList` and `combinationList` a second time
// (issue #1051 item A1).
// THE FORMS DESCRIBED LINE BY LINE IN ONE ANSWER - past it the rest are one
// line of ids. Issue #1051 item A1: 98 forms answered 50,871 characters and
// 130 forms 57,449, every line twice, past what the chat can show; 60 lines
// is about a third of that. A bound for the reply, not a limit of Revit's.
const int formsDescribed = 60;
// The ids named on that one line, at most - so a family of thousands of forms
// still answers in a size the chat shows; past it, `which` narrows the read.
const int idsNamedBeyond = 240;
var named = new HashSet<string>();
// The forms - and, since version 5, the 2D elements - named by id, in the
// order named, each once - the order `elements` hands them on in
// (SELECT_FAMILY_FORMS' rule).
var namedInOrder = new List<Element>();
var problems = new List<string>();

// VERSION 5: a filled region's sketch edges, found once - they are the
// region's own, never read or handed on as loose lines.
var edgesOf = new Dictionary<ElementId, List<ElementId>>();
var regionOfEdge = new Dictionary<ElementId, FilledRegion>();
var regions = new List<FilledRegion>();
var edgesUnread = 0;
if (doc.IsFamilyDocument)
{
    regions = new FilteredElementCollector(doc).OfClass(typeof(FilledRegion)).Cast<FilledRegion>().ToList();
    foreach (var region in regions)
    {
        var edges = new List<ElementId>();
        try
        {
            foreach (var id in region.GetDependentElements(new ElementClassFilter(typeof(CurveElement))))
                edges.Add(id);
        }
        catch (Exception) { edges.Clear(); }
        // Thrown OR empty: a region always has edges, so none read is unread
        // (Codex review, PR #843) - said in a finding, never "0" said as fact.
        if (edges.Count == 0) edgesUnread++;
        edgesOf[region.Id] = edges;
        foreach (var id in edges) regionOfEdge[id] = region;
    }
}
var named2D = false;

if (doc.IsFamilyDocument && words.Count == 0 && words2D.Count == 0)
{
    foreach (var id in ids)
    {
        Element element = null;
        // All digits is the number Select by ID shows and Heron's replies print, 64-bit from
        // Revit 2024 on; anything else a unique id, which carries hyphens.
        try
        {
            if (!id.All(char.IsDigit)) element = doc.GetElement(id);
            else
            {
#if REVIT2024_OR_GREATER
                long number;
                if (long.TryParse(id, System.Globalization.NumberStyles.None, invariant, out number))
                    element = doc.GetElement(new ElementId(number));
#else
                int number;
                if (int.TryParse(id, System.Globalization.NumberStyles.None, invariant, out number))
                    element = doc.GetElement(new ElementId(number));
#endif
            }
        }
        catch (Exception) { element = null; }

        var form = element as GenericForm;
        if (element == null)
            problems.Add("\"" + id + "\" is not an id in this family - "
                + (id.All(char.IsDigit)
                    ? "no element here has that number"
                    : "nor a kind of form or a side (solid, void, extrusion, revolve, blend, sweep, swept blend, "
                      + "freeform) or of 2D (2d, detail line, symbolic line, line, filled region, masking region, "
                      + "region, nested)"));
        else if (form == null && kind2D(element) == null)
            problems.Add("\"" + id + "\" is "
                + (string.IsNullOrEmpty(element.Name) ? "an element" : "\"" + element.Name + "\"")
                + (element.Category != null ? " (" + element.Category.Name + ")" : "")
                + ", not a form, a line, a region or a nested family");
        else if (regionOfEdge.ContainsKey(element.Id))
            problems.Add("\"" + id + "\" is an edge of the filled region " + regionOfEdge[element.Id].UniqueId
                + " - name the region; its edges are read under it");
        else if (named.Add(element.UniqueId))
        {
            namedInOrder.Add(element);
            if (form == null) named2D = true;
        }
    }
}

if (!doc.IsFamilyDocument)
{
    notAFamily = true;
    refused = "The document in front is a project, not a family open in the Family Editor. A family's forms are "
        + "read inside the family - open it first.";
    findings.Add(refused);
}
else if ((words.Count > 0 || words2D.Count > 0) && ids.Count > 0)
{
    refused = "Nothing was read. Name forms by their ids OR by kind and side, not both in one call - \""
        + string.Join(", ", ids) + "\" read as ids beside \"" + string.Join(", ", words.Concat(words2D)) + "\". A "
        + "word that is neither is read as an id: name solid or void, and extrusion, revolve, blend, sweep, swept "
        + "blend or freeform; or 2d, detail line, symbolic line, line, filled region, masking region, region or "
        + "nested; or all.";
    findings.Add(refused);
}
else if (problems.Count > 0)
{
    refused = "Nothing was read. " + string.Join("; ", problems) + ".";
    findings.Add(refused);
}
else
{
    var rows = new List<string>();
    var rowIds = new List<string>();
    var joins = new List<string>();
    // VERSION 6: how far the forms read reach together, X Y Z low then high.
    var overall = new[] { double.MaxValue, double.MaxValue, double.MaxValue,
                          double.MinValue, double.MinValue, double.MinValue };
    var solids = 0;
    var forms = new FilteredElementCollector(doc).OfClass(typeof(GenericForm)).Cast<GenericForm>().ToList();
    scanned = forms.Count;
    foreach (var f in forms.OrderBy(x => kindOf(x)).ThenBy(x => x.UniqueId))
    {
        var kind = kindOf(f);
        var side = f.IsSolid ? "solid" : "void";
        var matches = words.All(w => w == side || w == squash(kind) || (w == "revolution" && kind == "revolve"));
        if (!matches || (ids.Count > 0 && !named.Contains(f.UniqueId))) continue;
        // VERSION 5: a call naming only 2D kinds reads no form.
        if (words.Count == 0 && words2D.Count > 0) continue;
        if (ids.Count == 0 && !notNamed) elements.Add(f);

        var extent = "";
        var box = f.get_BoundingBox(null);
        if (box != null)
        {
            extent = "X " + mm(box.Min.X) + " to " + mm(box.Max.X) + ", Y " + mm(box.Min.Y) + " to " + mm(box.Max.Y)
                + ", Z " + mm(box.Min.Z) + " to " + mm(box.Max.Z) + " mm";
            overall[0] = Math.Min(overall[0], box.Min.X);
            overall[1] = Math.Min(overall[1], box.Min.Y);
            overall[2] = Math.Min(overall[2], box.Min.Z);
            overall[3] = Math.Max(overall[3], box.Max.X);
            overall[4] = Math.Max(overall[4], box.Max.Y);
            overall[5] = Math.Max(overall[5], box.Max.Z);
        }
        if (f.IsSolid) solids++;

        var volume = 0.0;
        if (f.IsSolid)
        {
            var geometry = f.get_Geometry(new Options());
            if (geometry != null)
                foreach (GeometryObject piece in geometry)
                {
                    var body = piece as Solid;
                    if (body != null && body.Volume > 0) volume += body.Volume;
                }
        }

        var shows = "";
        var seen = f.GetVisibility();
        if (seen != null)
        {
            var levels = new[] { seen.IsShownInCoarse ? "coarse" : null, seen.IsShownInMedium ? "medium" : null,
                                 seen.IsShownInFine ? "fine" : null }.Where(s => s != null).ToList();
            var kinds = new[] { seen.IsShownInTopBottom ? "plan" : null, seen.IsShownInFrontBack ? "front/back" : null,
                                seen.IsShownInLeftRight ? "left/right" : null }.Where(s => s != null).ToList();
            shows = "shows in " + (levels.Count == 0 ? "no detail level" : string.Join(", ", levels)) + " | "
                + (kinds.Count == 0 ? "no plan or elevation" : string.Join(", ", kinds));
        }

        // VERSION 9 (#2210): the material, and what it is linked to.
        var material = "";
        if (f.IsSolid)
        {
            try
            {
                var field = f.get_Parameter(BuiltInParameter.MATERIAL_ID_PARAM);
                if (field == null) material = ", no Material field";
                else
                {
                    var setId = field.AsElementId();
                    var none = setId == null || setId == ElementId.InvalidElementId;
                    var set = none ? null : doc.GetElement(setId) as Material;
                    var link = doc.FamilyManager.GetAssociatedFamilyParameter(field);
                    material = ", material " + (none ? "By Category" : set == null ? "not read" : set.Name)
                        + (link == null ? "" : " (linked to " + link.Definition.Name + ")");
                }
            }
            catch (Exception) { material = ", material not read"; }
        }

        var inJoin = new List<string>();
        foreach (GeomCombination one in f.Combinations) inJoin.Add(one.UniqueId);

        rows.Add(side + " " + kind + " " + f.UniqueId + " (" + planeOf(f) + ")"
            + (extent.Length > 0 ? ": " + extent : "")
            + (!f.IsSolid ? ""
                : volume <= 0 && inJoin.Count > 0
                    ? ", no volume read on the form itself - it is in a join or cut, and the volume is listed "
                      + "with that join or cut"
                    : ", " + Math.Round(volume * 28.316846592, 3).ToString(invariant) + " L")
            + material
            + ", subcategory " + (f.Subcategory == null ? "(the family's own)" : f.Subcategory.Name)
            + (shows.Length > 0 ? ", " + shows : "")
            + (inJoin.Count > 0 ? ", in " + string.Join(" and ", inJoin) : ""));
        rowIds.Add(f.UniqueId);
    }

    foreach (var c in new FilteredElementCollector(doc).OfClass(typeof(GeomCombination)).Cast<GeomCombination>())
    {
        var members = new List<string>();
        foreach (CombinableElement m in c.AllMembers)
        {
            var mf = m as GenericForm;
            members.Add(mf == null ? m.UniqueId : (mf.IsSolid ? "solid " : "void ") + kindOf(mf) + " " + m.UniqueId);
        }

        // THE COMBINATION'S OWN VOLUME (version 8, 5b-295) - the solids left
        // after the join or cut, read as COMBINE_FAMILY_FORMS reads them.
        var combined = 0.0;
        var combinedGeometry = c.get_Geometry(new Options());
        if (combinedGeometry != null)
            foreach (GeometryObject piece in combinedGeometry)
            {
                var body = piece as Solid;
                if (body != null && body.Volume > 0) combined += body.Volume;
            }

        // VERSION 10 (issue #2216): and how far what is left of it reaches.
        var left = reachOf(combinedGeometry);
        var reaches = reachSaid(left.Item1, left.Item2);
        joins.Add(c.UniqueId + ": " + string.Join(", ", members) + " - "
            + (combined > 0
                ? Math.Round(combined * 28.316846592, 3).ToString(invariant) + " L as joined or cut"
                : "no volume read on it")
            + (reaches.Length > 0 ? ", finished size " + reaches : ""));
    }

    // VERSION 10 (issue #2216): read when the forms are and no ids narrowed the call,
    // and always for the WHOLE family, whatever kinds were named.
    if (ids.Count == 0 && (words.Count > 0 || words2D.Count == 0))
    {
        finishedSize = finishedNow();
        var type = doc.FamilyManager.CurrentType;
        if (finishedSize.Length > 0 && type != null) finishedSize += ". In type \"" + type.Name + "\"";
    }

    // ---- VERSION 5: THE FAMILY'S 2D SIDE ----------------------------------------
    // Read when nothing narrowed the call, when 2D kinds were named, or when
    // ids were named (then only those). A call naming only form words reads
    // none, so it answers as version 4 did.
    var rows2D = new List<string>();
    var rowIds2D = new List<string>();
    var scanned2D = 0;
    var locks2D = 0;
    var dimensionsUnread = 0;
    var read2D = words2D.Count > 0 || (words.Count == 0 && (ids.Count == 0 || named2D));
    if (read2D)
    {
        Func<ElementId, string> nameOf = id =>
        {
            var e = doc.GetElement(id);
            if (e == null) return "an element no longer here";
            var plane = e as ReferencePlane;
            if (plane != null)
            {
                var datum = plane.get_Parameter(BuiltInParameter.DATUM_TEXT);
                var text = datum == null ? null : datum.AsString();
                return string.IsNullOrEmpty(text) ? "an unnamed reference plane " + e.UniqueId : text;
            }
            if (e is Level) return e.Name;
            var gf = e as GenericForm;
            if (gf != null) return kindOf(gf) + " " + e.UniqueId;
            return (kind2D(e) ?? (e.Category != null ? e.Category.Name : "element")) + " " + e.UniqueId;
        };

        // Every dimension and alignment, once, with the ids it references.
        var dimensions = new List<Tuple<Dimension, List<ElementId>>>();
        foreach (var d in new FilteredElementCollector(doc).OfClass(typeof(Dimension)).Cast<Dimension>())
        {
            var refIds = new List<ElementId>();
            try { foreach (Reference r in d.References) if (r != null) refIds.Add(r.ElementId); }
            catch (Exception) { dimensionsUnread++; continue; }
            dimensions.Add(Tuple.Create(d, refIds));
        }

        // What holds an element (or a region by its edges), in words.
        Func<ElementId, Curve> curveOf = id =>
        {
            var asCurve = doc.GetElement(id) as CurveElement;
            return asCurve == null ? null : asCurve.GeometryCurve;
        };
        Func<IEnumerable<ElementId>, List<string>> holdsOf = ownIds =>
        {
            var own = new HashSet<ElementId>(ownIds);
            var said = new List<string>();
            foreach (var t in dimensions)
            {
                if (!t.Item2.Any(own.Contains)) continue;
                var d = t.Item1;
                var others = t.Item2.Where(i => !own.Contains(i)).Distinct().ToList();
                // The line - or the region's edge - this dimension holds.
                var curve = curveOf(t.Item2.First(own.Contains));
                var segments = 0;
                try { segments = d.NumberOfSegments; } catch (Exception) { segments = 0; }
                var otherNames = others.Count == 0 ? "itself" : string.Join(", ", others.Select(nameOf));
                string label = null;
                try { label = d.FamilyLabel == null ? null : d.FamilyLabel.Definition.Name; } catch (Exception) { label = null; }
                var locked = false;
                try { locked = d.NumberOfSegments == 0 && d.IsLocked; } catch (Exception) { locked = false; }
                var equal = false;
                try { equal = d.NumberOfSegments > 1 && d.AreSegmentsEqual; } catch (Exception) { equal = false; }

                if (label != null) said.Add("labelled " + label + " to " + otherNames);
                else if (equal) said.Add("EQ with " + otherNames);
                else if (locked)
                {
                    // ALONG or AT AN END: a straight line in a plane running along
                    // it is locked along it; a plane crossing it holds an end.
                    var how = "locked to ";
                    var line = curve as Line;
                    if (line != null && others.Count == 1)
                    {
                        var plane = doc.GetElement(others[0]) as ReferencePlane;
                        if (plane != null)
                            how = Math.Abs(plane.Normal.DotProduct(line.Direction)) < 1e-6 ? "locked along " : "locked at an end to ";
                    }
                    said.Add(how + otherNames);
                }
                else if (segments > 1) said.Add("a dimension of " + segments + " segments to " + otherNames
                    + " (locks per segment not read)");
                else said.Add("dimensioned (not locked) to " + otherNames);
            }
            return said;
        };

        Func<Element, string> visibleOf = e =>
        {
            var visible = e.get_Parameter(BuiltInParameter.IS_VISIBLE_PARAM);
            if (visible == null) return "";
            FamilyParameter linked = null;
            try { linked = doc.FamilyManager.GetAssociatedFamilyParameter(visible); } catch (Exception) { linked = null; }
            return "Visible " + (visible.AsInteger() == 1 ? "yes" : "no")
                + (linked != null ? " (linked to " + linked.Definition.Name + ")" : "");
        };

        Func<Element, string> whereOf = e =>
        {
            if (e.OwnerViewId != ElementId.InvalidElementId)
            {
                var view = doc.GetElement(e.OwnerViewId) as View;
                return "in view " + (view == null ? "(gone)" : view.Name);
            }
            var asCurve = e as CurveElement;
            if (asCurve != null && asCurve.SketchPlane != null) return "on plane " + asCurve.SketchPlane.Name;
            var asNested = e as FamilyInstance;
            if (asNested != null && asNested.Host != null) return "on " + nameOf(asNested.Host.Id);
            var asRegion = e as FilledRegion;
            if (asRegion != null && edgesOf.ContainsKey(asRegion.Id))
                foreach (var edgeId in edgesOf[asRegion.Id])
                {
                    var edge = doc.GetElement(edgeId) as CurveElement;
                    if (edge != null && edge.SketchPlane != null) return "on plane " + edge.SketchPlane.Name;
                }
            return "no view or plane";
        };

        Func<XYZ, string> at = p => mm(p.X) + "," + mm(p.Y) + "," + mm(p.Z);

        // A REGION'S EDGES ARE ITS OWN, never listed as loose lines - found
        // once, before the ids were read.

        var candidates = new List<Element>();
        foreach (var c in new FilteredElementCollector(doc).OfClass(typeof(CurveElement)).Cast<CurveElement>())
            if ((c is DetailCurve || c is SymbolicCurve) && !regionOfEdge.ContainsKey(c.Id)) candidates.Add(c);
        candidates.AddRange(regions);
        candidates.AddRange(new FilteredElementCollector(doc).OfClass(typeof(FamilyInstance)).Cast<FamilyInstance>());
        scanned2D = candidates.Count;

        foreach (var e in candidates.OrderBy(x => kind2D(x)).ThenBy(x => x.UniqueId))
        {
            var kind = kind2D(e);
            if (kind == null) continue;
            if (ids.Count > 0 && !named.Contains(e.UniqueId)) continue;
            if (wanted2D.Count > 0 && !wanted2D.Contains(kind)
                && !(kind == "nested" && wanted2D.Contains("nested 2d") && isViewBased((FamilyInstance)e))) continue;
            // Handed on only when named by a 2D kind (or by id, below): "all"
            // hands on forms alone, as version 4 did, so a delete chained after
            // "all" can never reach a line it did not before.
            if (ids.Count == 0 && !notNamed && words2D.Count > 0) elements.Add(e);

            var bits = new List<string> { kind + " " + e.UniqueId + " (" + whereOf(e) + ")" };
            List<string> holds;
            var curveElement = e as CurveElement;
            var region = e as FilledRegion;
            var nested = e as FamilyInstance;
            if (curveElement != null)
            {
                var curve = curveElement.GeometryCurve;
                var arc = curve as Arc;
                if (arc != null)
                    bits.Add(curve.IsBound
                        ? "arc from " + at(curve.GetEndPoint(0)) + " to " + at(curve.GetEndPoint(1)) + ", centre "
                          + at(arc.Center) + ", radius " + mm(arc.Radius) + " mm"
                        : "circle centre " + at(arc.Center) + ", radius " + mm(arc.Radius) + " mm");
                else if (curve != null && curve.IsBound)
                    bits.Add("from " + at(curve.GetEndPoint(0)) + " to " + at(curve.GetEndPoint(1)) + " mm, "
                        + mm(curve.Length) + " long");
                else if (curve != null) bits.Add("a closed " + curve.GetType().Name.ToLowerInvariant());
                var style = curveElement.LineStyle as GraphicsStyle;
                bits.Add("style " + (style == null || style.GraphicsStyleCategory == null ? "(none)" : style.GraphicsStyleCategory.Name));
                var symbolic = e as SymbolicCurve;
                if (symbolic != null)
                {
                    FamilyElementVisibility seen = null;
                    try { seen = symbolic.GetVisibility(); } catch (Exception) { seen = null; }
                    if (seen != null)
                    {
                        var levels = new[] { seen.IsShownInCoarse ? "coarse" : null, seen.IsShownInMedium ? "medium" : null,
                                             seen.IsShownInFine ? "fine" : null }.Where(x => x != null).ToList();
                        var views = new[] { seen.IsShownInTopBottom ? "plan" : null, seen.IsShownInFrontBack ? "front/back" : null,
                                            seen.IsShownInLeftRight ? "left/right" : null }.Where(x => x != null).ToList();
                        bits.Add("shows in " + (levels.Count == 0 ? "no detail level" : string.Join(", ", levels)) + " | "
                            + (views.Count == 0 ? "no plan or elevation" : string.Join(", ", views)));
                    }
                }
                holds = holdsOf(new[] { e.Id });
            }
            else if (region != null)
            {
                var type = doc.GetElement(region.GetTypeId());
                bits.Add("type " + (type == null ? "(none)" : type.Name));
                double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
                double minZ = double.MaxValue, maxZ = double.MinValue;
                var loops = 0;
                try
                {
                    foreach (var loop in region.GetBoundaries())
                    {
                        loops++;
                        foreach (var c in loop)
                            foreach (var p in new[] { c.GetEndPoint(0), c.GetEndPoint(1) })
                            {
                                minX = Math.Min(minX, p.X); minY = Math.Min(minY, p.Y);
                                maxX = Math.Max(maxX, p.X); maxY = Math.Max(maxY, p.Y);
                                minZ = Math.Min(minZ, p.Z); maxZ = Math.Max(maxZ, p.Z);
                            }
                    }
                }
                catch (Exception) { }
                if (loops > 0)
                    bits.Add(loops + " loop(s), X " + mm(minX) + " to " + mm(maxX) + ", Y " + mm(minY) + " to " + mm(maxY)
                        + ", Z " + mm(minZ) + " to " + mm(maxZ) + " mm");
                var edges = edgesOf.ContainsKey(region.Id) ? edgesOf[region.Id] : new List<ElementId>();
                bits.Add(edges.Count + " sketch edge(s)");
                holds = holdsOf(edges.Concat(new[] { region.Id }));
            }
            else
            {
                var symbol = nested.Symbol;
                bits.Add((symbol == null ? "(no type)" : (symbol.Family == null ? "" : symbol.Family.Name + " : ") + symbol.Name)
                    + (nested.Category != null ? " (" + nested.Category.Name + ")" : ""));
                var point = nested.Location as LocationPoint;
                if (point != null)
                {
                    var turned = 0.0;
                    try { turned = point.Rotation * 180.0 / Math.PI; } catch (Exception) { turned = 0.0; }
                    bits.Add("at " + at(point.Point) + " mm, turned " + Math.Round(turned, 2).ToString(invariant) + " deg");
                }
                if (nested.Mirrored) bits.Add("mirrored");
                var links = new List<string>();
                foreach (Parameter p in nested.Parameters)
                {
                    FamilyParameter linked = null;
                    try { linked = doc.FamilyManager.GetAssociatedFamilyParameter(p); } catch (Exception) { linked = null; }
                    if (linked != null) links.Add(p.Definition.Name + "=" + linked.Definition.Name);
                }
                if (symbol != null)
                    foreach (Parameter p in symbol.Parameters)
                    {
                        FamilyParameter linked = null;
                        try { linked = doc.FamilyManager.GetAssociatedFamilyParameter(p); } catch (Exception) { linked = null; }
                        if (linked != null) links.Add("type " + p.Definition.Name + "=" + linked.Definition.Name);
                    }
                if (links.Count > 0) bits.Add("linked " + string.Join("; ", links.OrderBy(x => x)));
                holds = holdsOf(new[] { e.Id });
            }

            var visibleText = visibleOf(e);
            if (visibleText.Length > 0) bits.Add(visibleText);
            locks2D += holds.Count(h => h.StartsWith("locked") || h.StartsWith("labelled") || h.StartsWith("EQ"));
            bits.Add(holds.Count == 0 ? "nothing holds it" : string.Join("; ", holds));
            rows2D.Add(string.Join(", ", bits));
            rowIds2D.Add(e.UniqueId);
        }
    }
    twoDCount = rows2D.Count;
    // VERSION 7 (row 5b-1911): the first `formsDescribed` 2D lines, then ONE
    // line for the rest - `formList`'s rule, so a family of thousands of lines
    // still answers in a size the chat shows.
    var listed2D = rows2D.Take(formsDescribed).ToList();
    if (twoDCount > formsDescribed)
    {
        var rest2D = rowIds2D.Skip(formsDescribed).ToList();
        listed2D.Add("and " + rest2D.Count + " more 2D element(s), not described here so that this answer stays "
            + "short enough to be shown - their ids"
            + (rest2D.Count > idsNamedBeyond ? ", the first " + idsNamedBeyond + " of them" : "") + ": "
            + string.Join(", ", rest2D.Take(idsNamedBeyond))
            + (rest2D.Count > idsNamedBeyond ? " (and " + (rest2D.Count - idsNamedBeyond) + " more, not named here)" : "")
            + ". Read them by naming those ids, up to " + formsDescribed + " at a time, or by a 2D kind - \"detail "
            + "line\", \"filled region\", \"nested\" - to read fewer at once.");
    }
    twoDList = string.Join("  ||  ", listed2D);
    if (read2D && edgesUnread > 0)
        findings.Add("Revit did not give the sketch edges of " + edgesUnread + " filled region(s): those regions read "
            + "\"0 sketch edge(s)\", their edges may be listed as loose lines, and locks on them are not read.");
    if (read2D && dimensionsUnread > 0)
        findings.Add(dimensionsUnread + " dimension(s) or alignment(s) could not be read, so a \"nothing holds it\" "
            + "above may be wrong.");
    if (read2D)
        findings.Add(twoDCount + " 2D element(s) of " + scanned2D + " lines, regions and nested families"
            + (words2D.Count > 0 ? " match \"" + string.Join(", ", words2D) + "\"" : ids.Count > 0 ? ", by id" : "")
            + "; " + locks2D + " lock(s), label(s) or EQ on them.");

    // BY ID, IN THE ORDER NAMED (version 4) - the order a caller listed them
    // in is the order they are handed on.
    if (ids.Count > 0) foreach (var f in namedInOrder) elements.Add(f);

    formCount = rows.Count;
    // VERSION 6 (issue #1051 item A1): THE COUNT AND HOW FAR THE FORMS REACH
    // TOGETHER FIRST, then each form's line ONCE - the first `formsDescribed`
    // of them. Past that, the rest are ONE line: how many, their ids, and how
    // to read them. `elements` still hands on every form read, so a selection
    // or a delete chained after this reaches all of them, described or not.
    if (formCount > 0)
    {
        var listed = new List<string>();
        listed.Add(formCount + " form(s), " + solids + " solid and " + (formCount - solids) + " void"
            + (overall[0] <= overall[3]
                ? ", together reaching X " + mm(overall[0]) + " to " + mm(overall[3]) + ", Y " + mm(overall[1])
                  + " to " + mm(overall[4]) + ", Z " + mm(overall[2]) + " to " + mm(overall[5]) + " mm"
                  // VERSION 10 (issue #2216): easy to read as the family's size, and
                  // with a void or a cut in it, it is not.
                  + (solids < formCount || joins.Count > 0
                      ? " (as drawn, before any cut" + (solids < formCount ? " and with the voids" : "") + ")" : "")
                : ""));
        listed.AddRange(rows.Take(formsDescribed));
        if (formCount > formsDescribed)
        {
            var rest = rowIds.Skip(formsDescribed).ToList();
            listed.Add("and " + rest.Count + " more form(s), not described here so that this answer stays short "
                + "enough to be shown - their ids"
                + (rest.Count > idsNamedBeyond ? ", the first " + idsNamedBeyond + " of them" : "") + ": "
                + string.Join(", ", rest.Take(idsNamedBeyond))
                + (rest.Count > idsNamedBeyond ? " (and " + (rest.Count - idsNamedBeyond) + " more, not named here)" : "")
                + ". Read them by naming those ids, up to " + formsDescribed + " at a time, or by a kind or a side - "
                + "\"void\", \"revolve\", \"solid, extrusion\" - to read fewer at once"
                + (notNamed ? "" : ". Every one of the " + formCount + " is still handed on, to select or delete") + ".");
        }
        formList = string.Join("  ||  ", listed);
    }
    combinationList = string.Join("  ||  ", joins);
    findings.Add(formCount + " form(s) of " + scanned + " in the family" + (words.Count > 0 ? " match \""
        + string.Join(", ", words) + "\"" : ids.Count > 0 ? ", by id" : "") + "; " + joins.Count + " join(s) or cut(s).");
    if (scanned == 0) findings.Add("This family has no forms yet - nothing has been modelled in it.");
    findings.Add(notNamed
        ? "No form was named, so none is handed on - every form was read. Name them by id, by kind and side, or "
          + "say all, to hand them to SET_SELECTION or DELETE_ELEMENTS."
        : elements.Count + (read2D ? " form(s) and 2D element(s)" : " form(s)") + " handed on as elements - "
          + "SET_SELECTION highlights them; DELETE_ELEMENTS deletes them once the modeller has said yes.");
}
}   // VERSION 7 (row 5b-1911): the end of the one block opened after the outputs.
