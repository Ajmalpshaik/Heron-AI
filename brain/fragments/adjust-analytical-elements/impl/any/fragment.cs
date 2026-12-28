// NOT STANDALONE. Assumes `doc`, `elements`, `offset` and `points` are in
// scope, and leaves `adjusted`, `adjustedIds`, `report`, `noAnalytical`,
// `skipped`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION and never opens one (Golden Rule 16).
//
// WHAT IT DOES. Moves the ANALYTICAL line of each beam, column or brace, or the
// analytical outline of each floor or wall, handed in - never the physical
// element - either
//
//   by `offset`   every one by the same distance          SetCurve / SetOuterContour
//   by `points`   ONE redrawn through new points:         of a translated copy,
//                 two for a member, three or more         or of a new line or
//                 corners for a panel                     outline
//
// and reads each one back before and after - AFTER AN ERROR FROM REVIT TOO,
// because Revit 2024 raises one from SetCurve and moves the line all the same.
// One that does not read back within a millimetre of where it was asked to go
// is reported in `skipped` with where it stands, not counted.
//
// AN ANALYTICAL NODE handed in is said to be one: it follows its member or
// panel, so nothing is done to it by itself.
//
// POINTS AND THE OFFSET ARRIVE IN FEET. Typed in millimetres, converted by the
// add-in (RevitFragment.OnePoint and ManyPoints); reported back in
// millimetres (D-20).
//
// A PHYSICAL ELEMENT reaches its analytical element through Revit's own
// association (AnalyticalToPhysicalAssociationManager); one with none is named
// in noAnalytical and left alone. An analytical element handed in is used as
// it is. A link is skipped - it follows its two nodes.
//
// NEVER DELETES an element, physical or analytical, and never moves the
// physical one.
//
// RELEASES: 2023-2027, the card's claim (tools/api-surface --members,
// 2026-11-02). None of the analytical classes read here exist on 2020-2022.
//
// AN ElementId IS COMPARED WITH ==, NEVER READ AS A NUMBER.

var adjusted = 0;
var adjustedIds = new List<ElementId>();
var report = "";
var noAnalytical = new List<ElementId>();
var skipped = new List<string>();
var refused = new List<string>();
var findings = new List<string>();

var invariant = System.Globalization.CultureInfo.InvariantCulture;
Func<double, string> mm = feet => Math.Round(feet * 304.8, 0).ToString("0", invariant);
Func<XYZ, string> pt = p => p == null ? "?" : "(" + mm(p.X) + ", " + mm(p.Y) + ", " + mm(p.Z) + ") mm";
Func<string, string> quoted = n => "\"" + (n ?? "") + "\"";
Func<Element, string> describe = e => e == null ? "?" : (e.Category == null ? "" : e.Category.Name + " ") + quoted(e.Name) + " (" + e.Id + ")";
var tolerance = 1.0 / 304.8;
var tried = 0;             // asked of Revit
var refusedByRevit = 0;    // Revit raised an error, and it reads back where it was
var movedAllTheSame = 0;   // Revit raised an error, and it reads back where it was asked to go
var adrift = 0;            // reads back somewhere else, or cannot be read back
var lines = new List<string>();
var ok = true;

var move = offset ?? XYZ.Zero;
var byOffset = !move.IsZeroLength();
var newPoints = (points ?? new List<XYZ>()).Where(p => p != null).ToList();
var byPoints = newPoints.Count > 0;
var handed = (elements ?? new List<Element>()).Where(e => e != null).ToList();

if (byOffset && byPoints)
{
    refused.Add("Both an offset and new points were given - one or the other: an offset moves every analytical line "
        + "or outline by the same distance, points redraw one. Nothing was changed.");
    ok = false;
}
else if (!byOffset && !byPoints)
{
    refused.Add("Neither how far to move it nor where to redraw it was given - an offset in mm (\"200 mm down\" is "
        + "0,0,-200) or the new points. Nothing was changed.");
    ok = false;
}
if (ok && handed.Count == 0)
{
    refused.Add("No element was handed in - select the beams, columns, braces, floors or walls, or their analytical "
        + "elements. Nothing was changed.");
    ok = false;
}

// ---- The analytical element of each one handed in ---------------------------------------
AnalyticalToPhysicalAssociationManager manager = null;
try { manager = AnalyticalToPhysicalAssociationManager.GetAnalyticalToPhysicalAssociationManager(doc); } catch { }
Func<ElementId, string> physicalOf = id =>
{
    try
    {
        var other = manager == null ? ElementId.InvalidElementId : manager.GetAssociatedElementId(id);
        return other == null || other == ElementId.InvalidElementId ? "no physical element" : describe(doc.GetElement(other));
    }
    catch { return "no physical element"; }
};
var nodeCategory = new ElementId(BuiltInCategory.OST_AnalyticalNodes);
Func<Element, bool> isNode = e => e.Category != null && e.Category.Id == nodeCategory;
var nodes = new List<ElementId>();
var targets = new List<AnalyticalElement>();
if (ok)
{
    foreach (var e in handed)
    {
        AnalyticalElement a = e as AnalyticalElement;
        if (a == null && !(e is AnalyticalLink))
        {
            try
            {
                var aid = manager == null ? ElementId.InvalidElementId : manager.GetAssociatedElementId(e.Id);
                if (aid != null && aid != ElementId.InvalidElementId) a = doc.GetElement(aid) as AnalyticalElement;
            }
            catch { }
        }
        if (e is AnalyticalLink) { skipped.Add(describe(e) + " - an analytical link follows its two nodes; move them instead."); continue; }
        if (a == null && isNode(e)) { nodes.Add(e.Id); continue; }
        if (a == null) { noAnalytical.Add(e.Id); continue; }
        if (targets.Any(t => t.Id == a.Id)) continue;
        if (!(a is AnalyticalMember) && !(a is AnalyticalSurfaceBase))
        {
            skipped.Add(describe(e) + " - its analytical element " + a.Id + " is neither a member nor a panel.");
            continue;
        }
        targets.Add(a);
    }
    if (targets.Count == 0 && nodes.Count > 0 && nodes.Count == handed.Count)
    {
        refused.Add("Only analytical nodes were handed in. A node follows the member or panel it belongs to - select that "
            + "instead. Nothing was changed.");
        ok = false;
    }
    else if (byPoints && targets.Count != 1)
    {
        refused.Add("New points redraw ONE analytical element; " + targets.Count + " were found in what was handed in. "
            + "Select one, or move them all by an offset. Nothing was changed.");
        ok = false;
    }
    // VERSION 4: nothing to move is a refusal, with what each one is.
    else if (targets.Count == 0)
    {
        refused.Add("None of the " + handed.Count + " element(s) handed in has an analytical line or outline to move"
            + (noAnalytical.Count == 0 ? "" : ". No analytical element: " + string.Join(", ", noAnalytical.Take(10)
                .Select(id => describe(doc.GetElement(id)))) + (noAnalytical.Count > 10 ? " and " + (noAnalytical.Count - 10) + " more" : ""))
            + (skipped.Count == 0 ? "" : ". See skipped for the rest") + ". Nothing was changed.");
        ok = false;
    }
}

// ---- Change each one, and read it back -----------------------------------------------------
// REVIT'S OWN REASON, NOT ITS WRAPPER (row 5b-2185): the kind of error, and the inner
// message where there is one - the outer one can say only "A managed exception was thrown".
Func<Exception, string> saidBy = ex =>
{
    var told = ex.InnerException != null && !string.IsNullOrWhiteSpace(ex.InnerException.Message) ? ex.InnerException : ex;
    return "(" + told.GetType().Name + ") " + told.Message;
};
// WHERE ONE STANDS, as points: a member's two ends and its middle, a panel's corners.
Func<Curve, List<XYZ>> alongIt = c => new List<XYZ> { c.GetEndPoint(0), c.GetEndPoint(1), c.Evaluate(0.5, true) };
Func<CurveLoop, List<XYZ>> cornersOf = loop =>
{
    var list = new List<XYZ>();
    foreach (Curve c in loop) list.Add(c.GetEndPoint(0));
    return list;
};
Func<AnalyticalElement, List<XYZ>> placeOf = e => e is AnalyticalMember
    ? alongIt(((AnalyticalMember)e).GetCurve()) : cornersOf(((AnalyticalSurfaceBase)e).GetOuterContour());
Func<AnalyticalElement, List<XYZ>, string> inWords = (e, p) => e is AnalyticalMember
    ? pt(p[0]) + " to " + pt(p[1]) : string.Join("; ", p.Select(pt));
// How far apart two places are, whichever end or corner comes first.
Func<List<XYZ>, List<XYZ>, double> gapBetween = (a, b) => a.Count == 0 || a.Count != b.Count ? double.MaxValue
    : Math.Max(a.Max(p => b.Min(q => p.DistanceTo(q))), b.Max(p => a.Min(q => p.DistanceTo(q))));
if (ok)
{
    var shift = Transform.CreateTranslation(move);
    foreach (var a in targets)
    {
        var member = a as AnalyticalMember;
        var panel = a as AnalyticalSurfaceBase;
        var what = member != null ? "line" : "outline";
        var label = "analytical " + (member != null ? "member " : "panel ") + a.Id + " of " + physicalOf(a.Id);
        // THE NEW PLACE IS WORKED OUT FIRST. Nothing in here changes the model, so what goes
        // wrong here left it as it was.
        List<XYZ> was;
        List<XYZ> asked;
        Curve wantCurve = null;
        CurveLoop wantLoop = null;
        try
        {
            was = placeOf(a);
            if (member != null)
            {
                if (byPoints && newPoints.Count != 2)
                {
                    skipped.Add(label + " - a member's line is redrawn through exactly two points; " + newPoints.Count
                        + " were given. Not changed.");
                    continue;
                }
                wantCurve = byOffset ? member.GetCurve().CreateTransformed(shift) : Line.CreateBound(newPoints[0], newPoints[1]);
                if (!AnalyticalMember.IsValidCurve(wantCurve))
                {
                    skipped.Add(label + " - Revit says that line cannot be an analytical member. Not changed.");
                    continue;
                }
                asked = alongIt(wantCurve);
            }
            else
            {
                if (byPoints && newPoints.Count < 3)
                {
                    skipped.Add(label + " - an outline needs three or more corners; " + newPoints.Count + " were given. Not changed.");
                    continue;
                }
                if (byOffset) wantLoop = CurveLoop.CreateViaTransform(panel.GetOuterContour(), shift);
                else
                {
                    wantLoop = new CurveLoop();
                    for (var i = 0; i < newPoints.Count; i++) wantLoop.Append(Line.CreateBound(newPoints[i], newPoints[(i + 1) % newPoints.Count]));
                }
                asked = cornersOf(wantLoop);
            }
        }
        catch (Exception ex)
        {
            skipped.Add(label + " - its new " + what + " could not be worked out, so it was not touched: " + saidBy(ex));
            continue;
        }
        if (gapBetween(was, asked) < 1e-6)
        {
            skipped.Add(label + " - its " + what + " is there already. Not changed.");
            continue;
        }

        // AN ERROR FROM REVIT IS NOT PROOF THAT NOTHING MOVED (version 3, row 5b-2185). On
        // Revit 2024 SetCurve raises an internal error AND moves the line. So the error is
        // only remembered here, and where the line stands is read, error or not.
        Exception raised = null;
        tried++;
        try
        {
            if (member != null) member.SetCurve(wantCurve);
            else panel.SetOuterContour(wantLoop);
        }
        catch (Exception ex) { raised = ex; }
        // Outside any catch: a model Revit cannot rebuild stops the whole call.
        doc.Regenerate();

        var error = raised == null ? "" : saidBy(raised);
        List<XYZ> now = null;
        try { now = placeOf(a); } catch (Exception) { }
        if (now == null || now.Count == 0)
        {
            adrift++;
            skipped.Add(label + " - NOT READ: its " + what + " cannot be read back, so it may have moved. Look at it."
                + (raised == null ? "" : " Revit raised an error: " + error));
            continue;
        }
        var toAsked = gapBetween(now, asked);
        var toWas = gapBetween(now, was);
        var line = label + ": was " + inWords(a, was) + ", now " + inWords(a, now);
        if (toAsked <= tolerance && toAsked < toWas)
        {
            adjusted++;
            adjustedIds.Add(a.Id);
            if (raised != null) { movedAllTheSame++; line += " - Revit raised an error and moved it all the same: " + error; }
            lines.Add(line);
        }
        else if (toWas <= tolerance && raised != null)
        {
            refusedByRevit++;
            skipped.Add(label + " - Revit refused to change its " + what + ", and it reads back where it was. Revit said: " + error);
        }
        else if (toWas <= tolerance)
            skipped.Add(label + " - Revit took the change, and its " + what + " reads back where it was: " + inWords(a, now) + ".");
        else
        {
            adrift++;
            skipped.Add(line + " - it MOVED, but not to where it was asked to go (" + inWords(a, asked) + ")."
                + (raised == null ? "" : " Revit raised an error: " + error));
        }
    }
    if (movedAllTheSame > 0)
        findings.Add("Revit raised an error on " + movedAllTheSame + " of them and moved it all the same - each reads back where "
            + "it was asked to go.");
    if (adrift > 0)
        findings.Add(adrift + " moved to another place than asked, or could not be read back - see skipped. Undo takes this "
            + "whole change back.");
    if (refusedByRevit > 0 && refusedByRevit == tried)
        refused.Add("Revit refused every analytical line or outline it was asked to change (" + refusedByRevit
            + "), and each reads back where it was. See skipped for what Revit said.");
    if (noAnalytical.Count > 0)
        findings.Add(noAnalytical.Count + " element(s) have no analytical element, so nothing was moved for them: "
            + string.Join(", ", noAnalytical.Select(id => describe(doc.GetElement(id)))) + ".");
}
if (nodes.Count > 0)
    findings.Add(nodes.Count + " analytical node(s) were handed in (" + string.Join(", ", nodes) + "). A node follows the "
        + "member or panel it belongs to, so nothing is done to it by itself.");

report = string.Join("\n", lines);
if (adjusted > 0)
    findings.Add(adjusted + " analytical line(s) or outline(s) changed" + (byOffset ? " by " + pt(move) : " to the points given")
        + ", read back. Only the analytical ones were asked to move, never the physical elements.");
else if (adrift == 0)
    findings.Add("No analytical line or outline was changed" + (tried == 0 ? " - the model is as it was."
        : " - each one tried reads back where it was."));
