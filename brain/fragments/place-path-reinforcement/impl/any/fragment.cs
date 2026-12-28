// NOT STANDALONE. Assumes `doc`, `elements`, `path`, `bars`, `barLength`,
// `face`, `flip`, `hook` and `pathReinforcementType` are in scope; leaves
// `placed`, `barsInPath`, `readBackWrong`, `report`, `refused` and `findings`
// behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). One call is one undo entry.
//
// PATH REINFORCEMENT: bars laid ACROSS a path drawn on one slab or wall - an
// edge strip, the top of a wall, a band over a beam - each bar the length
// asked, at the spacing asked. The path arrives as lines in millimetres.
// Bar type, spacing, length and face are the modeller's (D-33, D-71).
//
// THE FACE is set by Revit's own parameter id (PATH_REIN_FACE_SLAB or
// PATH_REIN_FACE_WALL), whose stored number is not documented: each value is
// tried and the one Revit DISPLAYS as the face asked is kept, read back. A face
// none of them displays is left as Revit placed it and said.

var invariant = System.Globalization.CultureInfo.InvariantCulture;
var styleFloat = System.Globalization.NumberStyles.Float;
Func<double, string> mm = feet => Math.Round(feet * 304.8, 1).ToString("0.#", invariant);
Func<RebarBarType, double> nominalOf = t =>
{
#if REVIT2020 || REVIT2021
    return t.BarDiameter;
#else
    return t.BarNominalDiameter;
#endif
};

var placed = new List<ElementId>();
var barsInPath = 0;
var readBackWrong = new List<string>();
var findings = new List<string>();
var refused = "";
var report = "";
var sideNote = "";

var barTypes = new FilteredElementCollector(doc).OfClass(typeof(RebarBarType)).Cast<RebarBarType>().ToList();
var hookTypes = new FilteredElementCollector(doc).OfClass(typeof(RebarHookType)).Cast<RebarHookType>().ToList();
var pathTypes = new FilteredElementCollector(doc).OfClass(typeof(PathReinforcementType)).Cast<PathReinforcementType>().ToList();
Func<string> barList = () => barTypes.Count == 0 ? "none" : string.Join(", ", barTypes.OrderBy(t => nominalOf(t))
    .Select(t => "'" + t.Name + "' " + mm(nominalOf(t)) + " mm"));

// A bar type by its exact name, or a diameter in millimetres matched to the ONE
// type of that nominal diameter. Null with `refused` set.
Func<string, string, RebarBarType> barTypeFrom = (text, role) =>
{
    var asked = (text ?? "").Trim();
    var named = barTypes.FirstOrDefault(t => string.Equals(t.Name, asked, StringComparison.Ordinal));
    if (named != null) return named;
    var number = asked.EndsWith("mm", StringComparison.OrdinalIgnoreCase) ? asked.Substring(0, asked.Length - 2).Trim() : asked;
    double diameter;
    if (!double.TryParse(number, styleFloat, invariant, out diameter) || diameter <= 0)
    {
        refused = "No Rebar Bar Type is named '" + asked + "' (the " + role + " asked). Loaded: " + barList()
            + ". Give one of these names, or the diameter in millimetres. If '" + asked + "' is a bar mark from the "
            + "drawings, say which type or diameter it means. Nothing was placed";
        return null;
    }
    var matching = barTypes.Where(t => Math.Abs(nominalOf(t) * 304.8 - diameter) < 0.05).ToList();
    if (matching.Count == 1) return matching[0];
    refused = matching.Count > 1
        ? matching.Count + " bar types are " + diameter.ToString("0.#", invariant) + " mm: "
            + string.Join(", ", matching.Select(t => "'" + t.Name + "'")) + ". Say which, by its name. Nothing was placed"
        : "No Rebar Bar Type of " + diameter.ToString("0.#", invariant) + " mm is loaded. Loaded: " + barList()
            + ". CREATE_REBAR_BAR_TYPE makes one from the spec's diameter and bend diameters. Nothing was placed";
    return null;
};
// "<bar type> @ <spacing>" or "none". Spacing in feet.
Func<string, string, Tuple<RebarBarType, double>> typeAndSpacing = (text, role) =>
{
    var asked = (text ?? "").Trim();
    if (asked.Equals("none", StringComparison.OrdinalIgnoreCase)) return Tuple.Create((RebarBarType)null, 0.0);
    var at = asked.LastIndexOf('@');
    double spacing;
    var spacingText = at < 0 ? "" : asked.Substring(at + 1).Trim();
    if (spacingText.EndsWith("mm", StringComparison.OrdinalIgnoreCase)) spacingText = spacingText.Substring(0, spacingText.Length - 2).Trim();
    if (at <= 0 || !double.TryParse(spacingText, styleFloat, invariant, out spacing) || spacing <= 0)
    {
        refused = "'" + asked + "' is not a bar type and spacing. Say it as <bar type> @ <spacing in mm> - 12mm @ 200 "
            + "- or none. Nothing was placed";
        return null;
    }
    var type = barTypeFrom(asked.Substring(0, at), role);
    return type == null ? null : Tuple.Create(type, spacing / 304.8);
};

Func<Element, BuiltInParameter, Parameter> param = (e, bip) =>
{
    try { return e.get_Parameter(bip); } catch (Exception) { return null; }
};

// ---- the request, read once ------------------------------------------------------------
var hosts = elements.Where(e => e != null).ToList();
Element host = null;
if (hosts.Count != 1)
    refused = "A path is drawn on ONE slab or wall, and " + hosts.Count + " element(s) were handed in. Select the one it "
        + "goes on. Nothing was placed";
else
{
    host = hosts[0];
    if (!(host is Floor) && !(host is Wall))
        refused = "'" + host.Name + "' is not a slab or a wall - path reinforcement goes only on those. Nothing was placed";
    else if (!RebarHostData.IsValidHost(host))
        refused = "'" + host.Name + "' is not a rebar host - its type is not structural, or its material is not concrete. Nothing was placed";
}
var asked = refused.Length == 0 ? typeAndSpacing(bars, "path bars") : null;
if (refused.Length == 0 && asked.Item1 == null)
    refused = "The bars were asked as none, so there is nothing to place. Nothing was placed";
var lengthText = (barLength ?? "").Trim();
if (lengthText.EndsWith("mm", StringComparison.OrdinalIgnoreCase)) lengthText = lengthText.Substring(0, lengthText.Length - 2).Trim();
double lengthMm = 0;
if (refused.Length == 0 && (!double.TryParse(lengthText, styleFloat, invariant, out lengthMm) || lengthMm <= 0))
    refused = "'" + (barLength ?? "") + "' is not a bar length in millimetres. Nothing was placed";
var curves = path == null ? new List<Curve>() : path.ToList();
if (refused.Length == 0 && curves.Count == 0)
    refused = "No path was given. Give it as lines in millimetres - x,y,z; x,y,z | x,y,z; x,y,z. Nothing was placed";
for (var i = 1; refused.Length == 0 && i < curves.Count; i++)
    if (curves[i - 1].GetEndPoint(1).DistanceTo(curves[i].GetEndPoint(0)) > 1 / 304.8)
        refused = "Line " + (i + 1) + " of the path does not start where line " + i + " ends - a path is one run, end to end. Nothing was placed";

var faceWord = (face ?? "").Trim().ToLowerInvariant();
if (refused.Length == 0)
{
    var wallWords = new[] { "exterior", "interior" };
    var slabWords = new[] { "top", "bottom" };
    if (host is Wall ? !wallWords.Contains(faceWord) : !slabWords.Contains(faceWord))
        refused = "'" + (face ?? "") + "' is not a face of a " + (host is Wall ? "wall - say exterior or interior" : "slab - say top or bottom")
            + ". Nothing was placed";
}

RebarHookType hookType = null;
var hookText = (hook ?? "").Trim();
if (refused.Length == 0 && hookText.Length > 0 && !hookText.Equals("none", StringComparison.OrdinalIgnoreCase))
{
    hookType = hookTypes.FirstOrDefault(h => string.Equals(h.Name, hookText, StringComparison.Ordinal));
    if (hookType == null || hookType.Style != RebarStyle.Standard)
        refused = (hookType == null ? "No Rebar Hook Type is named '" + hookText + "'" : "'" + hookText + "' is a hook for stirrups and ties")
            + ". Hooks for these bars: " + string.Join(", ", hookTypes.Where(h => h.Style == RebarStyle.Standard).Select(h => "'" + h.Name + "'"))
            + " - or none. Nothing was placed";
}

PathReinforcementType pathType = null;
var pathTypeText = (pathReinforcementType ?? "").Trim();
if (refused.Length == 0)
{
    if (pathTypeText.Length == 0 || pathTypeText.Equals("only", StringComparison.OrdinalIgnoreCase))
    {
        if (pathTypes.Count == 1) pathType = pathTypes[0];
        else if (pathTypes.Count > 1)
            refused = pathTypes.Count + " Path Reinforcement Types are loaded: " + string.Join(", ", pathTypes.Select(t => "'" + t.Name + "'"))
                + ". Say which, by its name. Nothing was placed";
    }
    else
    {
        pathType = pathTypes.FirstOrDefault(t => string.Equals(t.Name, pathTypeText, StringComparison.Ordinal));
        if (pathType == null)
            refused = "No Path Reinforcement Type is named '" + pathTypeText + "'. Loaded: "
                + (pathTypes.Count == 0 ? "none" : string.Join(", ", pathTypes.Select(t => "'" + t.Name + "'"))) + ". Nothing was placed";
    }
}

// ---- VERSION 3 (row 5b-3131): where the bars stand, and what is there already ----------
//
// Revit lays the bars to ONE side of the line, to the right of the way it is drawn, and
// keeps them there even when that is off the slab. So they are measured in the host.
var acrossHost = host is Wall ? (host as Wall).Orientation : XYZ.BasisZ;
Func<XYZ, XYZ> flat = p => p - acrossHost * p.DotProduct(acrossHost);
Func<List<Solid>> hostSolids = () =>
{
    var solids = new List<Solid>();
    var shape = host.get_Geometry(new Options());
    if (shape != null) foreach (var piece in shape)
    {
        var solid = piece as Solid;
        if (solid != null && solid.Volume > 0) solids.Add(solid);
    }
    return solids;
};

// WORKED OUT BEFORE ANYTHING IS MADE. A strip laid and deleted again leaves nothing
// behind, and Revit still counts its slab as changed. The share of the bars that would
// stand in the host, read by lines straight through it at 8 places along the path and
// 26 along the bar. NaN when it could not be read - a curved wall, a host with no solid.
Func<bool, double> shareBeside = turned =>
{
    try
    {
        var solids = hostSolids();
        var box = host.get_BoundingBox(null);
        var wallLine = host is Wall ? host.Location as LocationCurve : null;
        if (solids.Count == 0 || box == null || (host is Wall && (wallLine == null || !(wallLine.Curve is Line)))) return double.NaN;
        var depths = new List<double>();
        foreach (var x in new[] { box.Min.X, box.Max.X })
            foreach (var y in new[] { box.Min.Y, box.Max.Y })
                foreach (var z in new[] { box.Min.Z, box.Max.Z })
                    depths.Add(new XYZ(x, y, z).DotProduct(acrossHost));
        int within = 0, tried = 0;
        for (var i = 0; i < 8; i++)
        {
            var place = (i + 0.5) / 8 * curves.Count;
            var curve = curves[Math.Min(curves.Count - 1, (int)Math.Floor(place))];
            var at = place - Math.Floor(place);
            var way = flat(curve.Evaluate(Math.Min(1, at + 0.01), true) - curve.Evaluate(Math.Max(0, at - 0.01), true));
            var aside = way.CrossProduct(acrossHost);
            if (aside.GetLength() < 1e-9) continue;
            aside = aside * ((turned ? -1 : 1) / aside.GetLength());
            for (var j = 0; j < 26; j++)
            {
                var foot = flat(curve.Evaluate(at, true)) + aside * (lengthMm / 304.8 * (0.01 + 0.98 * j / 25));
                var probe = Line.CreateBound(foot + acrossHost * (depths.Min() - 1), foot + acrossHost * (depths.Max() + 1));
                tried++;
                if (solids.Any(solid => solid.IntersectWithCurve(probe, new SolidCurveIntersectionOptions()).SegmentCount > 0)) within++;
            }
        }
        return tried == 0 ? double.NaN : within / (double)tried;
    }
    catch (Exception) { return double.NaN; }
};

// The share of the bars' own length that stands in the host: 0 is wholly outside. NaN
// when neither the bars nor the two boxes could be read.
Func<PathReinforcement, double> shareInHost = strip =>
{
    try
    {
        var solids = hostSolids();
        double inside = 0, whole = 0;
        foreach (var setId in strip.GetRebarInSystemIds())
        {
            var set = doc.GetElement(setId) as RebarInSystem;
            if (set == null) continue;
            var centre = set.GetCenterlineCurves(false, false, false);
            var step = Math.Max(1, set.NumberOfBarPositions / 40);
            for (var at = 0; at < set.NumberOfBarPositions; at += step)
            {
                var move = set.GetBarPositionTransform(at);
                foreach (var part in centre)
                {
                    var bar = part.CreateTransformed(move);
                    whole += bar.Length;
                    foreach (var solid in solids)
                    {
                        var within = solid.IntersectWithCurve(bar, new SolidCurveIntersectionOptions());
                        for (var k = 0; k < within.SegmentCount; k++) inside += within.GetCurveSegment(k).Length;
                    }
                }
            }
        }
        if (whole > 0 && solids.Count > 0) return inside / whole;
    }
    catch (Exception) { }
    // Bars not hosted one by one, or a shape Revit would not cut: two boxes that do not
    // meet are still a certain no.
    try
    {
        var ours = strip.get_BoundingBox(null);
        var theirs = host.get_BoundingBox(null);
        if (ours != null && theirs != null
            && (Math.Min(ours.Max.X, theirs.Max.X) - Math.Max(ours.Min.X, theirs.Min.X) < 1 / 304.8
                || Math.Min(ours.Max.Y, theirs.Max.Y) - Math.Max(ours.Min.Y, theirs.Min.Y) < 1 / 304.8
                || Math.Min(ours.Max.Z, theirs.Max.Z) - Math.Max(ours.Min.Z, theirs.Min.Z) < 1 / 304.8)) return 0;
    }
    catch (Exception) { }
    return double.NaN;
};

// Which side of the asked path a strip lies on: 1 or -1, and 0 when it cannot be told.
Func<PathReinforcement, int> sideOf = strip =>
{
    try
    {
        var box = strip.get_BoundingBox(null);
        var first = curves[0];
        var along = flat(first.GetEndPoint(1) - first.GetEndPoint(0));
        if (box == null || along.GetLength() < 1e-6) return 0;
        var off = flat((box.Min + box.Max) * 0.5) - flat(first.Evaluate(0.5, true));
        return Math.Sign(off.DotProduct(acrossHost.CrossProduct(along)));
    }
    catch (Exception) { return 0; }
};

// The path reinforcements this host already holds on the asked face AND along the asked
// path. A line that only crosses it is not one: more than one place of nine must lie on it.
var onSameLine = new List<PathReinforcement>();
if (refused.Length == 0)
{
    var held = RebarHostData.GetRebarHostData(host).GetPathReinforcementsInHost();
    foreach (var strip in held)
    {
        var heldFace = param(strip, host is Wall ? BuiltInParameter.PATH_REIN_FACE_WALL : BuiltInParameter.PATH_REIN_FACE_SLAB);
        var heldWord = heldFace == null ? "" : (heldFace.AsValueString() ?? "").ToLowerInvariant();
        if (heldWord.Length > 0 && !heldWord.Contains(faceWord)) continue;
        var drawn = new List<XYZ[]>();
        foreach (var lineId in strip.GetCurveElementIds())
        {
            var line = doc.GetElement(lineId) as CurveElement;
            if (line == null || line.GeometryCurve == null) continue;
            var points = line.GeometryCurve.Tessellate();
            for (var i = 1; i < points.Count; i++) drawn.Add(new[] { flat(points[i - 1]), flat(points[i]) });
        }
        var same = curves.Any(curve => Enumerable.Range(1, 9).Count(n =>
        {
            var p = flat(curve.Evaluate(n / 10.0, true));
            return drawn.Any(piece =>
            {
                var along = piece[1] - piece[0];
                var size = along.DotProduct(along);
                if (size < 1e-12) return false;
                var t = Math.Max(0, Math.Min(1, (p - piece[0]).DotProduct(along) / size));
                return (piece[0] + along * t).DistanceTo(p) < 1 / 304.8;
            });
        }) > 1);
        if (same) onSameLine.Add(strip);
    }
}

// Our own no, in place of "Revit refused": Revit keeps what stands outside its host.
var hostSaid = host == null ? "" : "'" + host.Name + "' (id " + host.Id + ")";
var hostWord = host is Wall ? "wall" : "slab";
Func<bool, string> outsideNo = turnedAsked => turnedAsked
    ? "With flip true every bar stands outside " + hostSaid + ". Leave flip out and the bars go to the side the " + hostWord + " is on"
    : "The path does not lie on " + hostSaid + ": to neither side of it does a bar stand in the " + hostWord
        + ". Draw it on the " + hostWord + " or along its edge";
Func<PathReinforcement, string> twinNo = strip => hostSaid + " already holds path reinforcement id " + strip.Id + " on this line, on its "
    + faceWord + " face and to the same side - run again would double the bars. REPORT_HOST_REBAR reads it; to change it, "
    + "delete it first or edit it in Properties";

// THE NO IS SAID HERE, WITH NOTHING MADE. On a slab, whose bars Revit was seen to lay to
// the right of the line, the side is known too. On a wall which side is Revit's own was
// not seen, so only a path with no bar in the wall to EITHER side is refused here, and
// the rest is read off the bars themselves, below.
var side = flip;
if (refused.Length == 0)
{
    var unturned = shareBeside(false);
    var turned = shareBeside(true);
    var no = "";
    if (unturned == 0 && turned == 0) no = outsideNo(false);
    else if (host is Floor)
    {
        if (flip && turned == 0) no = outsideNo(true);
        else if (!flip && unturned == 0) side = true;
        if (no.Length == 0)
        {
            var ours = side ? 1 : -1;
            var twin = onSameLine.FirstOrDefault(strip => sideOf(strip) == 0 || sideOf(strip) == ours);
            if (twin != null) no = twinNo(twin);
        }
    }
    if (no.Length > 0) refused = no + ". Nothing was placed";
}

if (refused.Length == 0)
{
    if (pathType == null)
    {
        pathType = doc.GetElement(PathReinforcementType.CreateDefaultPathReinforcementType(doc)) as PathReinforcementType;
        findings.Add("No Path Reinforcement Type was loaded, so Revit's default one was made"
            + (pathType == null ? "" : ": '" + pathType.Name + "'") + ".");
    }
    PathReinforcement made = null;
    string failure = null;
    var faceShown = "";
    var faceNote = "";
    var stands = double.NaN;
    // The last safeguard: what the bars themselves say once they stand.
    var ownNo = "";
    Action<bool> lay = turned =>
    {
        faceNote = "";
        var hookId = hookType == null ? ElementId.InvalidElementId : hookType.Id;
        made = PathReinforcement.Create(doc, host, curves, turned, pathType.Id, asked.Item1.Id, hookId, hookId);
        if (made == null) throw new InvalidOperationException("Revit made no path reinforcement");
        var spacing = param(made, BuiltInParameter.PATH_REIN_SPACING);
        var length = param(made, BuiltInParameter.PATH_REIN_LENGTH_1);
        var alternating = param(made, BuiltInParameter.PATH_REIN_ALTERNATING);
        if (spacing == null || length == null) throw new InvalidOperationException("its spacing or bar length cannot be set");
        spacing.Set(asked.Item2);
        length.Set(lengthMm / 304.8);
        if (alternating != null && !alternating.IsReadOnly) alternating.Set(0);
        var faceParameter = param(made, host is Wall ? BuiltInParameter.PATH_REIN_FACE_WALL : BuiltInParameter.PATH_REIN_FACE_SLAB);
        if (faceParameter != null && !faceParameter.IsReadOnly && faceParameter.StorageType == StorageType.Integer)
        {
            // VERSION 2 (row 5b-2341): what Revit set, put back when neither value reads
            // as the face asked. Version 1 left the last one tried and called it Revit's.
            var wasFace = faceParameter.AsInteger();
            var kept = false;
            foreach (var value in new[] { 0, 1 })
            {
                faceParameter.Set(value);
                var shown = (faceParameter.AsValueString() ?? "").ToLowerInvariant();
                if (shown.Contains(faceWord)) { kept = true; break; }
            }
            if (!kept) faceParameter.Set(wasFace);
            if (!kept) faceNote = "No value of the path's Face reads '" + faceWord + "' in this Revit, so the face is as Revit set it.";
        }
        doc.Regenerate();
        faceShown = faceParameter == null ? "?" : faceParameter.AsValueString();
    };
    try
    {
        lay(side);
        stands = shareInHost(made);
        // Wholly outside, and flip was not asked: the other side of the same line. An asked
        // flip is the modeller's own, so it is refused and never turned back.
        if (stands < 0.01 && !flip)
        {
            doc.Delete(made.Id);
            made = null;
            side = !side;
            lay(side);
            stands = shareInHost(made);
        }
        if (stands < 0.01) ownNo = outsideNo(flip);
        else
        {
            var ourSide = onSameLine.Count == 0 ? 0 : sideOf(made);
            var twin = onSameLine.FirstOrDefault(strip => ourSide == 0 || sideOf(strip) == 0 || sideOf(strip) == ourSide);
            if (twin != null) ownNo = twinNo(twin);
        }
        if (ownNo.Length > 0) failure = ownNo;
    }
    catch (Exception ex)
    {
        failure = ex.Message;
    }
    if (faceNote.Length > 0) findings.Add(faceNote);
    if (failure != null)
    {
        var after = ". Nothing was placed";
        if (made != null && made.IsValidObject)
        {
            try { doc.Delete(made.Id); after = ownNo.Length > 0 ? ". Nothing was kept" : ". It was removed again"; }
            catch (Exception notGone) { after = ". IT COULD NOT BE REMOVED - id " + made.Id + " is still in the model: " + notGone.Message; }
        }
        refused = (ownNo.Length > 0 ? "" : "Revit refused the path reinforcement: ") + failure + after;
    }
    else
    {
        // ---- read back --------------------------------------------------------------------
        var typeNow = param(made, BuiltInParameter.PATH_REIN_TYPE_1);
        var spacingNow = param(made, BuiltInParameter.PATH_REIN_SPACING);
        var lengthNow = param(made, BuiltInParameter.PATH_REIN_LENGTH_1);
        var countNow = param(made, BuiltInParameter.PATH_REIN_NUMBER_OF_BARS);
        barsInPath = countNow == null ? 0 : countNow.AsInteger();
        placed.Add(made.Id);
        var typeName = typeNow == null || doc.GetElement(typeNow.AsElementId()) == null ? "?" : doc.GetElement(typeNow.AsElementId()).Name;
        report = "path reinforcement id " + made.Id + " on '" + host.Name + "' (id " + host.Id + "): " + barsInPath + " x '" + typeName
            + "' @ " + (spacingNow == null ? "?" : mm(spacingNow.AsDouble())) + " mm, each " + (lengthNow == null ? "?" : mm(lengthNow.AsDouble()))
            + " mm long, face " + faceShown + (side ? ", flipped" : "") + (hookType == null ? "" : ", hooks '" + hookType.Name + "'")
            + ", path " + mm(curves.Sum(c => c.Length)) + " mm long";
        if (typeNow == null || typeNow.AsElementId() != asked.Item1.Id) readBackWrong.Add("the bar type reads back as '" + typeName + "'");
        if (spacingNow == null || Math.Abs(spacingNow.AsDouble() - asked.Item2) > 0.05 / 304.8) readBackWrong.Add("the spacing reads back other than " + mm(asked.Item2) + " mm");
        if (lengthNow == null || Math.Abs(lengthNow.AsDouble() * 304.8 - lengthMm) > 0.05) readBackWrong.Add("the bar length reads back other than " + lengthMm.ToString("0.#", invariant) + " mm");
        if (!(faceShown ?? "").ToLowerInvariant().Contains(faceWord)) readBackWrong.Add("the face reads back as " + faceShown + ", not " + faceWord);
        if (barsInPath == 0) readBackWrong.Add("the path holds no bars");
        if (side && !flip)
            sideNote = "Drawn this way the line would lay every bar outside the " + hostWord + ", so they were laid to its other side (flip true).";
        else if (double.IsNaN(stands))
            sideNote = "Whether the bars stand in the " + hostWord + " could not be read - look at them in a view.";
        if (stands >= 0.01 && stands < 0.5)
            sideNote += (sideNote.Length > 0 ? " " : "") + "Only " + (stands * 100).ToString("0", invariant) + " % of the bars' length stands in the "
                + hostWord + " - the rest runs past its edge.";
    }
}

if (refused.Length > 0) findings.Add(refused + ".");
else
{
    findings.Add("Placed path reinforcement and read it back: " + report + ".");
    if (sideNote.Length > 0) findings.Add(sideNote);
    findings.AddRange(readBackWrong.Select(w => "Read back wrong: " + w + "."));
}
