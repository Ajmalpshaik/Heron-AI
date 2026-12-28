// NOT STANDALONE. Assumes `doc`, `elements`, `mode` and `value` are in
// scope; leaves `edited`, `resultIds`, `report` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). One call is one undo entry.
//
// THE TERRAIN'S OWN TOOLS, on the toposolids handed in:
//
//   mode "excavate"    value: element ids, comma separated - floors, building
//                      pads, foundations - each cutting its shape out of the
//                      terrain (Revit 2025 on)
//   mode "unexcavate"  value: the same ids - the cut taken away again
//                      (Revit 2025 on)
//   mode "split"       value: "x,y; x,y; ... | ..." in millimetres, closed
//                      loops - each loop's area becomes a toposolid of its own
//   mode "simplify"    value: the share of inner points to keep, 1 to 99 (%)
//   mode "smooth"      value: "on" or "off" - Smooth Surface, which Revit
//                      takes with the document (Revit 2025 on)
//   mode "subdivide"   value: "x,y; x,y; ..." in millimetres, one outline,
//                      closed automatically - a subdivision on each toposolid
//                      (a car park, a path, a planted bed) that follows the
//                      terrain and takes its own material. VERSION 3.
//
// VERSION 3 (2026-11-01) - ADD_TOPOSOLID_SUBDIVISION MERGED IN, as mode
// "subdivide": Toposolid.CreateSubDivision, each toposolid's subdivisions
// listed before and after and only a new one counted, its id in `resultIds`.
// Its outline is read as that card read it - two numbers or more per point
// (a third ignored), at least three points, a bad point named. ONE RULE WAS
// NOT CARRIED, THE SAFER KEPT: it drew the outline at the toposolid's
// Level.Elevation, a height measured from the level type's Elevation Base,
// which on a model set out to a survey datum is not where the terrain is; the
// outline now lies on the toposolid's OWN SKETCH PLANE, split's rule, so the
// two loop-taking modes agree. Whether Revit wants the loop there or at any
// height at all is NOT MEASURED - NEEDS REAL REVIT.
//
// VERSION 4 (2026-12-21) - AN EXCAVATION THAT CUT NOTHING IS NOT AN EDIT. In
// modes excavate and unexcavate, versions 1 to 3 counted the toposolid and put
// it in `resultIds` even when every id given "cannot cut it", so the answer
// read "1 toposolid(s) edited" with the terrain as it was - the fault version 2
// put right for simplify. It counts only when at least one cut went in; else it
// is named as left as it was. An id the model does not hold is now named too:
// it was dropped in silence whenever another id was found.
//
// Excavation and smoothing arrived in 2025 and are found by name, so the card
// runs on 2024 and says so when a 2025 call is asked of it there. Point
// heights and laying a floor to the terrain are EDIT_SLAB_SHAPE's.
//
// READ BACK: excavation by reading Revit's own check again, a split by the
// new toposolids looked up, a simplify by the shape points counted before
// and after - a toposolid whose count did not change is named as left as it
// was, never counted as edited - smoothing by its setting read again.
// Version 4: a toposolid none of the cutters cut is left as it was, likewise.

const double MmPerFoot = 304.8;
var edited = 0;
var unchanged = 0;
var resultIds = new List<ElementId>();
var lines = new List<string>();
var findings = new List<string>();
string refusal = null;

var how = (mode ?? "").Trim().ToLowerInvariant();
var text = (value ?? "").Trim();
var culture = System.Globalization.CultureInfo.InvariantCulture;
var numberStyle = System.Globalization.NumberStyles.Float;
if (how != "excavate" && how != "unexcavate" && how != "split" && how != "simplify" && how != "smooth"
    && how != "subdivide")
    refusal = "\"" + mode + "\" is not excavate, unexcavate, split, simplify, smooth or subdivide. NOTHING WAS CHANGED.";

// Cutters by id.
var cutters = new List<Element>();
if (refusal == null && (how == "excavate" || how == "unexcavate"))
{
    var wanted = new HashSet<string>(text.Split(',').Select(t => t.Trim()).Where(t => t != ""));
    foreach (var candidate in new FilteredElementCollector(doc).WhereElementIsNotElementType())
        if (wanted.Contains(candidate.Id.ToString()) || wanted.Contains(candidate.UniqueId)) cutters.Add(candidate);
    // Version 4: an id not found is named, never dropped beside one that was.
    var absent = wanted.Where(w => !cutters.Any(c => c.Id.ToString() == w || c.UniqueId == w)).ToList();
    if (cutters.Count > 0 && absent.Count > 0)
        lines.Add("Not in this model, so not used: " + string.Join(", ", absent) + ".");
    if (cutters.Count == 0) refusal = "None of the ids \"" + text + "\" is in this model. NOTHING WAS CHANGED.";
}

// Split loops.
var loops = new List<List<XYZ>>();
if (refusal == null && how == "split")
{
    foreach (var loopText in text.Split('|'))
    {
        var loop = new List<XYZ>();
        foreach (var chunk in loopText.Split(';'))
        {
            if (chunk.Trim() == "") continue;
            var parts = chunk.Split(',');
            double x, y;
            if (parts.Length != 2 || !double.TryParse(parts[0].Trim(), numberStyle, culture, out x)
                || !double.TryParse(parts[1].Trim(), numberStyle, culture, out y)) { loops = null; break; }
            loop.Add(new XYZ(x / MmPerFoot, y / MmPerFoot, 0));
        }
        if (loops == null) break;
        if (loop.Count > 0) loops.Add(loop);
    }
    if (loops == null || loops.Count == 0 || loops.Any(l => l.Count < 3))
        refusal = "Each split loop is three x,y points or more in millimetres, loops separated by |. NOTHING WAS CHANGED.";
}

// Version 3, mode subdivide: ONE outline, as ADD_TOPOSOLID_SUBDIVISION read
// it - two numbers or more per point, the first two taken, three points or more.
var outline = new List<XYZ>();
if (refusal == null && how == "subdivide")
{
    foreach (var chunk in text.Split(';'))
    {
        if (chunk.Trim() == "") continue;
        var parts = chunk.Split(',');
        double x, y;
        if (parts.Length < 2 || !double.TryParse(parts[0].Trim(), numberStyle, culture, out x)
            || !double.TryParse(parts[1].Trim(), numberStyle, culture, out y))
        { refusal = "\"" + chunk.Trim() + "\" is not a point - two numbers in millimetres. NOTHING WAS MADE."; break; }
        outline.Add(new XYZ(x / MmPerFoot, y / MmPerFoot, 0));
    }
    if (refusal == null && outline.Count < 3) refusal = "A subdivision outline needs three points or more. NOTHING WAS MADE.";
}

// THE TOPOSOLID'S OWN SKETCH PLANE - the height a split's loops, and since
// version 3 a subdivision's outline, are drawn at. 0 when it has none.
Func<Toposolid, double> sketchHeight = solid =>
{
    var sketch = doc.GetElement(solid.SketchId) as Sketch;
    return sketch != null && sketch.SketchPlane != null ? sketch.SketchPlane.GetPlane().Origin.Z : 0.0;
};

double share = 0;
if (refusal == null && how == "simplify"
    && (!double.TryParse(text.TrimEnd('%'), numberStyle, culture, out share) || share < 1 || share > 99))
    refusal = "For simplify, give the share of inner points to keep, 1 to 99. NOTHING WAS CHANGED.";
if (refusal == null && how == "smooth" && text.ToLowerInvariant() != "on" && text.ToLowerInvariant() != "off")
    refusal = "For smooth, give on or off. NOTHING WAS CHANGED.";

if (refusal == null)
{
    foreach (var element in elements)
    {
        var topo = element as Toposolid;
        if (topo == null) { if (element != null) lines.Add(element.Id + ": not a toposolid."); continue; }
        try
        {
            if (how == "excavate" || how == "unexcavate")
            {
                var cut = topo.GetType().GetMethod(how == "excavate" ? "ExcavateBy" : "RemoveExcavationBy", new[] { typeof(ElementId) });
                var check = topo.GetType().GetMethod("CanBeExcavatedBy", new[] { typeof(ElementId) });
                if (cut == null) { lines.Add(topo.Id + ": this Revit has no toposolid excavation - Revit 2025 brought it."); continue; }
                var done = new List<string>();
                var cuts = 0;
                foreach (var cutter in cutters)
                {
                    if (how == "excavate" && check != null && !(bool)check.Invoke(topo, new object[] { cutter.Id }))
                    { done.Add(cutter.Id + " cannot cut it"); continue; }
                    // One id refused leaves the others' cuts standing, so it is
                    // named here and the toposolid still answers for the rest.
                    try { cut.Invoke(topo, new object[] { cutter.Id }); }
                    catch (System.Reflection.TargetInvocationException wrapped)
                    { done.Add(cutter.Id + " refused by Revit (" + (wrapped.InnerException ?? wrapped).Message.TrimEnd('.') + ")"); continue; }
                    cuts++;
                    done.Add((how == "excavate" ? "cut by " : "uncut by ") + cutter.Id);
                }
                // Version 4: nothing cut is not an edit.
                if (cuts == 0)
                {
                    unchanged++;
                    lines.Add("toposolid " + topo.Id + ": " + (how == "excavate" ? "nothing cut it" : "no cut taken away") + ", left as it was - " + string.Join(", ", done) + ".");
                    continue;
                }
                doc.Regenerate();
                edited++;
                resultIds.Add(topo.Id);
                lines.Add("toposolid " + topo.Id + ": " + string.Join(", ", done) + ".");
            }
            else if (how == "split")
            {
                // VERSION 6 (2026-12-28, row 5b-3157): LOOKED AT FIRST. Revit refuses to split
                // a toposolid that holds a subdivision ("the sub-divide can not be
                // completed"), and says so only at the end, when the whole call is taken back.
                var held = topo.GetSubDivisionIds();
                if (held.Count > 0)
                {
                    lines.Add("toposolid " + topo.Id + ": left as it was - it holds " + held.Count + " subdivision(s), "
                        + string.Join(", ", held.Take(10).Select(i => i.ToString())) + (held.Count > 10 ? " and " + (held.Count - 10) + " more" : "")
                        + ", and Revit does not split a toposolid that holds one. Split first and subdivide after: delete "
                        + "the subdivision(s), split, then make them again on the piece they belong to.");
                    continue;
                }
                var z = sketchHeight(topo);
                var curveLoops = new List<CurveLoop>();
                foreach (var loop in loops)
                {
                    var curveLoop = new CurveLoop();
                    for (var i = 0; i < loop.Count; i++)
                    {
                        var a = loop[i];
                        var b = loop[(i + 1) % loop.Count];
                        curveLoop.Append(Line.CreateBound(new XYZ(a.X, a.Y, z), new XYZ(b.X, b.Y, z)));
                    }
                    curveLoops.Add(curveLoop);
                }
                var made = topo.Split(curveLoops);
                doc.Regenerate();
                var found = made.Where(id => doc.GetElement(id) != null).ToList();
                resultIds.AddRange(found);
                edited++;
                lines.Add("toposolid " + topo.Id + ": split into " + found.Count + " new toposolid(s), read back: " + string.Join(", ", found.Select(i => i.ToString())) + ".");
            }
            else if (how == "subdivide")
            {
                // VERSION 3, from ADD_TOPOSOLID_SUBDIVISION. Each toposolid's
                // subdivisions listed before, so only a NEW one counts.
                var before = new HashSet<ElementId>(topo.GetSubDivisionIds());
                var z = sketchHeight(topo);
                var loop = new CurveLoop();
                for (var i = 0; i < outline.Count; i++)
                {
                    var a = outline[i];
                    var b = outline[(i + 1) % outline.Count];
                    loop.Append(Line.CreateBound(new XYZ(a.X, a.Y, z), new XYZ(b.X, b.Y, z)));
                }
                topo.CreateSubDivision(doc, new List<CurveLoop> { loop });
                doc.Regenerate();
                var added = topo.GetSubDivisionIds().Where(id => !before.Contains(id)).ToList();
                if (added.Count > 0)
                {
                    edited++;
                    resultIds.AddRange(added);
                    lines.Add("toposolid " + topo.Id + ": subdivision " + string.Join(", ", added.Select(i => i.ToString()))
                        + ", read back.");
                }
                else lines.Add("toposolid " + topo.Id + ": asked, and no new subdivision reads back.");
            }
            else if (how == "simplify")
            {
                var before = topo.GetSlabShapeEditor().SlabShapeVertices.Size;
                // VERSION 5: a step of its own, taken back when no point went, so an
                // unchanged terrain is not counted by Revit as changed.
                int after;
                using (var attempt = new SubTransaction(doc))
                {
                    attempt.Start();
                    topo.Simplify(share / 100.0);
                    doc.Regenerate();
                    after = topo.GetSlabShapeEditor().SlabShapeVertices.Size;
                    if (after == before) attempt.RollBack(); else attempt.Commit();
                }
                // Only a toposolid whose shape points changed is edited (row
                // 5b-1331): on Revit 2024.3 one of ten read 2399 -> 1293 and
                // nine read 0 -> 0, and all ten were counted.
                if (after == before)
                {
                    unchanged++;
                    lines.Add("toposolid " + topo.Id + ": " + (before == 0
                        ? "nothing to simplify - 0 shape points, left as it was."
                        : "unchanged - " + before + " shape point(s) before and after."));
                    continue;
                }
                edited++;
                resultIds.Add(topo.Id);
                lines.Add("toposolid " + topo.Id + ": " + before + " shape point(s) before, " + after + " after.");
            }
            else
            {
                // Smooth Surface is taken by Revit with the document, so it
                // is set once, on the first toposolid's call, and read back.
                var set = typeof(Toposolid).GetMethod("SetSmoothedSurface", new[] { typeof(Document), typeof(bool) });
                var read = typeof(Toposolid).GetMethod("IsSmoothedSurfaceEnabled", new[] { typeof(Document) });
                if (set == null) { lines.Add(topo.Id + ": this Revit has no Smooth Surface setting in code - Revit 2025 brought it."); continue; }
                var on = text.ToLowerInvariant() == "on";
                if (edited == 0)
                {
                    set.Invoke(set.IsStatic ? null : topo, new object[] { doc, on });
                    doc.Regenerate();
                }
                var now = read != null ? read.Invoke(read.IsStatic ? null : topo, new object[] { doc }) : null;
                edited++;
                resultIds.Add(topo.Id);
                lines.Add("toposolid " + topo.Id + ": Smooth Surface asked " + (on ? "on" : "off") + (now != null ? ", reads " + now : "") + ".");
            }
        }
        catch (System.Reflection.TargetInvocationException wrapped)
        {
            lines.Add("toposolid " + topo.Id + ": Revit refused - " + (wrapped.InnerException ?? wrapped).Message);
        }
        catch (Exception ex) { lines.Add("toposolid " + topo.Id + ": Revit refused - " + ex.Message); }
    }
    if (how == "subdivide")
        findings.Add(resultIds.Count + " subdivision(s) made on " + edited + " toposolid(s) and read back.");
    findings.Add(edited + " toposolid(s) edited (" + how + ") and read back."
        + (unchanged > 0 ? " " + unchanged + " toposolid(s) unchanged - "
            + (how == "simplify" ? "the shape point count did not change." : (how == "excavate" ? "nothing given cut them." : "no cut was taken away.")) : ""));
}

if (refusal != null) lines.Add(refusal);
var report = string.Join(" | ", lines);
findings.AddRange(lines);
// VERSION 5 (row 5b-2697): every element passed over is a no, with each one's reason. A
// terrain with no point to drop is not: simplify was asked and there was nothing to do.
if (refusal == null && edited == 0 && lines.Count > 0 && !(how == "simplify" && unchanged > 0))
    refusal = "NOTHING WAS CHANGED. " + string.Join(" ", lines.Take(10)) + (lines.Count > 10 ? " And " + (lines.Count - 10) + " more." : "");
