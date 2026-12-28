// NOT STANDALONE. Assumes `doc`, `imports`, `layerNames`, `asDetailLines`,
// `view`, `maxCurves` and `listOnly` are in scope; leaves `created`,
// `layerCounts`, `coordinates`, `refused` and `findings` behind.
//
// VERSION 6 (2026-12-28, row 5b-2880): A NO IS A NO. Seen on Revit 2024: a wall handed
// in was told in the right words that it is no CAD file, under NOTHING CHANGED.
// `refused` holds the reason when lines or coordinates were asked for and none came:
// no CAD file, no view for detail lines, no such layer, or not one curve that could be
// drawn. A survey and a list are answers, as before. What is drawn has not changed.
//
// THE COORDINATES COME BACK TOO (version 2, 2026-10-13, the gap fill): every
// matched segment's two ends in millimetres, layer by layer, the first 200 -
// and with `listOnly` true nothing is drawn, so a drawing's setting-out can be
// read without a line landing in the model.
//
// VERSION 3 (2026-12-21) - A FULL CIRCLE HAS NO ENDS. Version 2 asked every
// curve for its two ends, and Revit throws on a circle, so one CAD circle ended
// the whole job. A circle is flat when its axis is upright, is drawn whole, and
// is listed by centre and radius. Blocks are counted: what is inside one is not
// read here, and the answer now says so.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). Golden Rule 17's preview - run,
// look, roll back - is how to see the result before keeping it.
//
// NAMING NO LAYER SURVEYS; NAMING LAYERS EXTRACTS. The empty list creates
// NOTHING and reports what is in the drawing. That is the opposite of the
// obvious default on purpose: layer names cannot be guessed, they are
// case-sensitive, and "all layers" on a survey drawing is tens of thousands of
// lines nobody asked for.
//
// FLAT CURVES ONLY, AND THE REST ARE COUNTED. A model line needs a sketch plane
// and a detail line lives in one view; a curve whose ends differ in height
// belongs to neither. A survey drawing with levels baked in produces almost
// nothing, and that count is the only clue why.
//
// POLYLINES BECOME SEGMENTS; SPLINES AND ELLIPSES ARE REFUSED AND COUNTED.
// A polyline already IS a chain of straight pieces. A spline is not, and
// approximating one quietly would put linework in the model that does not match
// the drawing it came from.

var created = new List<ElementId>();
var coordinates = "";
var layerCounts = new Dictionary<string, int>();
var findings = new List<string>();
var refused = "";

var wantedLayers = new List<string>();
if (layerNames != null)
    foreach (var name in layerNames)
        if (!string.IsNullOrEmpty(name)) wantedLayers.Add(name.Trim());

var cap = maxCurves > 0 ? maxCurves : 500;

var byLayer = new Dictionary<string, List<Curve>>();
var importsRead = 0;
var curvedSkipped = 0;
var blocksNotRead = 0;   // VERSION 3

if (imports != null)
{
    foreach (var element in imports)
    {
        var import = element as ImportInstance;
        if (import == null) continue;
        importsRead++;

        var geometry = import.get_Geometry(new Options());
        if (geometry == null) continue;

        foreach (GeometryObject top in geometry)
        {
            var nested = top as GeometryInstance;
            if (nested == null) continue;

            // GetInstanceGeometry, not GetSymbolGeometry: the import's own
            // placement transform is already applied, so the coordinates are
            // where the linework actually sits in this model.
            foreach (GeometryObject item in nested.GetInstanceGeometry())
            {
                if (item is GeometryInstance) { blocksNotRead++; continue; }

                var style = doc.GetElement(item.GraphicsStyleId) as GraphicsStyle;
                var layer = "(no layer)";
                if (style != null && style.GraphicsStyleCategory != null)
                    layer = style.GraphicsStyleCategory.Name;

                var pieces = new List<Curve>();

                if (item is Line || item is Arc)
                {
                    pieces.Add((Curve)item);
                }
                else if (item is PolyLine)
                {
                    var points = ((PolyLine)item).GetCoordinates();
                    for (var i = 0; i < points.Count - 1; i++)
                        if (points[i].DistanceTo(points[i + 1]) > 1e-6)
                            pieces.Add(Line.CreateBound(points[i], points[i + 1]));
                }
                else if (item is Curve)
                {
                    curvedSkipped++;   // spline or ellipse - a deliberate refusal
                    continue;
                }

                if (pieces.Count == 0) continue;

                if (!byLayer.ContainsKey(layer)) byLayer[layer] = new List<Curve>();
                byLayer[layer].AddRange(pieces);
            }
        }
    }
}

foreach (var layer in byLayer) layerCounts[layer.Key] = layer.Value.Count;

if (importsRead == 0)
{
    refused = "None of what was handed in is an imported or linked CAD file, so there was nothing "
        + "to read. LIST_CAD_LAYER_NAMES names each CAD file linked or imported here, with its layers - "
        + "select the one you want in Revit and ask again";
    findings.Add(refused);
}
else
{
    var summary = new List<string>();
    foreach (var layer in byLayer)
        summary.Add(string.Format("'{0}': {1}", layer.Key, layer.Value.Count));

    findings.Add(string.Format("{0} CAD import(s) read. Layers and curve segments: {1}",
        importsRead, summary.Count == 0 ? "none found" : string.Join(", ", summary.ToArray())));

    if (curvedSkipped > 0)
        findings.Add(string.Format("{0} spline or ellipse object(s) were refused rather than "
            + "approximated - linework that does not match the drawing it came from is worse than "
            + "linework that is missing", curvedSkipped));

    if (blocksNotRead > 0)
        findings.Add(string.Format("{0} block(s) in the drawing were NOT read, so what is drawn inside "
            + "them is in none of the counts here. Explode them in the CAD file if that linework is "
            + "wanted", blocksNotRead));

    if (wantedLayers.Count == 0)
    {
        findings.Add("NO LAYER WAS NAMED, so this was a survey and NOTHING was created. Name the "
            + "layers wanted - exactly as listed above, including case - and run it again");
    }
    else if (listOnly)
    {
        var listed = new List<string>();
        var total = 0;
        var invariant = System.Globalization.CultureInfo.InvariantCulture;
        Func<XYZ, string> mm = p => "(" + Math.Round(p.X * 304.8).ToString(invariant) + ", " + Math.Round(p.Y * 304.8).ToString(invariant)
            + ", " + Math.Round(p.Z * 304.8).ToString(invariant) + ")";
        foreach (var name in wantedLayers)
        {
            if (!byLayer.ContainsKey(name)) { findings.Add("No layer called '" + name + "' is in these imports."); continue; }
            foreach (var curve in byLayer[name])
            {
                total++;
                if (listed.Count >= 200) continue;
                // VERSION 3: no ends means a full circle.
                var circle = curve.IsBound ? null : curve as Arc;
                if (circle != null)
                    listed.Add(name + ": circle, centre " + mm(circle.Center) + ", radius "
                        + Math.Round(circle.Radius * 304.8).ToString(invariant));
                else if (!curve.IsBound) listed.Add(name + ": a line with no ends");
                else listed.Add(name + ": " + mm(curve.GetEndPoint(0)) + " to " + mm(curve.GetEndPoint(1)));
            }
        }
        coordinates = string.Join(" | ", listed);
        findings.Add(total + " segment(s) on the layers named, listed in millimetres" + (total > listed.Count ? " - the first " + listed.Count : "")
            + ". listOnly was set, so NOTHING was created.");
        if (total == 0) refused = "Nothing was listed: no layer called '" + string.Join("', '", wantedLayers)
            + "' holds a line in these imports";
    }
    else if (asDetailLines && view == null)
    {
        refused = "Detail lines live in one view, so the view has to be named. Nothing created";
        findings.Add(refused);
    }
    else
    {
        var wanted = new List<Curve>();
        var unmatched = new List<string>();

        foreach (var name in wantedLayers)
        {
            if (byLayer.ContainsKey(name)) wanted.AddRange(byLayer[name]);
            else unmatched.Add(name);
        }

        foreach (var name in unmatched)
            findings.Add(string.Format("No layer called '{0}' is in these imports. Layer names are "
                + "case-sensitive and are whatever the other office typed - take one from the list "
                + "above", name));

        var found = wanted.Count;
        var notFlat = 0;
        var madeDetail = asDetailLines;

        foreach (var curve in wanted)
        {
            if (created.Count >= cap) break;

            // VERSION 3: a full circle has no ends to compare - its axis says
            // whether it is flat.
            var circle = curve.IsBound ? null : curve as Arc;
            if (circle == null && !curve.IsBound) { notFlat++; continue; }
            var first = circle != null ? circle.Center : curve.GetEndPoint(0);
            if (circle != null ? Math.Abs(circle.Normal.Z) < 1 - 1e-9
                : Math.Abs(first.Z - curve.GetEndPoint(1).Z) > 1e-6) { notFlat++; continue; }

            try
            {
                if (madeDetail)
                {
                    created.Add(doc.Create.NewDetailCurve(view, curve).Id);
                }
                else
                {
                    var plane = Plane.CreateByNormalAndOrigin(XYZ.BasisZ, first);
                    var sketch = SketchPlane.Create(doc, plane);
                    created.Add(doc.Create.NewModelCurve(curve, sketch).Id);
                }
            }
            catch (Exception ex)
            {
                findings.Add(string.Format("One curve could not be redrawn: {0}. The rest continued",
                    ex.Message));
            }
        }

        findings.Add(string.Format("{0} {1} line(s) created from {2} matched segment(s){3}{4}",
            created.Count,
            madeDetail ? "detail" : "model",
            found,
            notFlat == 0 ? "" : string.Format(", {0} skipped as not flat - both ends of a curve must "
                + "be at one height", notFlat),
            found > cap ? string.Format(", CAPPED at {0}", cap) : ""));

        if (created.Count == 0)
            refused = found == 0
                ? "Nothing was drawn: no layer called '" + string.Join("', '", wantedLayers) + "' holds a line in these imports"
                : "Nothing was drawn: not one of the " + found + " segment(s) on the layers named could be redrawn"
                    + (notFlat == 0 ? "" : ", " + notFlat + " of them because their ends are at two heights");
        if (created.Count > 0)
            findings.Add("These landed on a default line style, not on anything matching the CAD "
                + "layer they came from. REMAP_LINE_STYLES is what puts them right");
    }
}
