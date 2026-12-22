// NOT STANDALONE. Assumes `doc`, `boundaryMm`, `level`, `beamType`,
// `spacingMm` and `directionEdge` are in scope; leaves `beamSystem`,
// `beamCount`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). One call is one undo entry.
//
// A BEAM SYSTEM FILLING ONE BAY - the bay's corners in millimetres, the beams
// at a fixed spacing, running parallel to one edge of the bay. Revit lays the
// beams; this reads back how many it laid.
//
//   boundaryMm      "x,y; x,y; x,y; x,y" - the corners in order, closed
//                   automatically
//   directionEdge   which edge the beams run along: 0 is first corner to
//                   second, 1 is second to third, and so on
//   spacingMm       the fixed distance between beams, centred in the bay
//
// The level gives the height; the beam type is any structural framing type.
//
// VERSION 2 (2026-12-21):
//   "NOTHING WAS MADE" IS TRUE. Version 1 created the system and then set its
//   beam type and spacing; when Revit refused either of those, the reply said
//   nothing was made while a system of the default type and spacing stayed in
//   the model. It is all in one SubTransaction now, rolled back on a refusal.
//   THE HEIGHT IS THE LEVEL'S PROJECT ELEVATION. Level.Elevation is measured
//   from whatever the level type's base says, so on a model set out to a survey
//   datum the bay was sketched at the wrong height. CREATE_WALL reads the same.
//   A corner given twice is a refusal in Heron's words, and a bay that got no
//   beams says so.

const double MmPerFoot = 304.8;
var findings = new List<string>();
string refused = null;
BeamSystem beamSystem = null;
var beamCount = 0;

var corners = new List<XYZ>();
var culture = System.Globalization.CultureInfo.InvariantCulture;
var numberStyle = System.Globalization.NumberStyles.Float;
foreach (var chunk in (boundaryMm ?? "").Split(';'))
{
    if (chunk.Trim() == "") continue;
    var parts = chunk.Split(',');
    double x, y;
    if (parts.Length < 2 || !double.TryParse(parts[0].Trim(), numberStyle, culture, out x)
        || !double.TryParse(parts[1].Trim(), numberStyle, culture, out y))
    {
        refused = "\"" + chunk.Trim() + "\" is not a corner - two numbers in millimetres. NOTHING WAS MADE.";
        break;
    }
    corners.Add(new XYZ(x / MmPerFoot, y / MmPerFoot, level == null ? 0 : level.ProjectElevation));
}

if (refused == null && corners.Count < 3) refused = "A bay needs at least three corners. NOTHING WAS MADE.";
else if (refused == null && level == null) refused = "No level was given. NOTHING WAS MADE.";
else if (refused == null && beamType == null) refused = "No beam type was given. NOTHING WAS MADE.";
else if (refused == null && spacingMm <= 0) refused = "The spacing must be more than 0 mm. NOTHING WAS MADE.";
else if (refused == null && (directionEdge < 0 || directionEdge >= corners.Count))
    refused = "The bay has " + corners.Count + " edges, numbered 0 to " + (corners.Count - 1) + "; " + directionEdge + " is not one. NOTHING WAS MADE.";

if (refused == null)
{
    SubTransaction step = null;
    try
    {
        step = new SubTransaction(doc);
        step.Start();
        var profile = new List<Curve>();
        for (var i = 0; i < corners.Count; i++)
            profile.Add(Line.CreateBound(corners[i], corners[(i + 1) % corners.Count]));
        if (!beamType.IsActive) beamType.Activate();
        beamSystem = BeamSystem.Create(doc, profile, level, directionEdge, false);
        beamSystem.BeamType = beamType;
        beamSystem.LayoutRule = new LayoutRuleFixedDistance(spacingMm / MmPerFoot, BeamSystemJustifyType.Center);
        doc.Regenerate();
        beamCount = beamSystem.GetBeamIds().Count;
        step.Commit();
        findings.Add("Made a beam system of " + beamCount + " \"" + beamType.Name + "\" beam(s) at " + spacingMm
            + " mm on " + level.Name + ", running along edge " + directionEdge + " (read back).");
        if (beamCount == 0)
            findings.Add("REVIT LAID NO BEAMS in this bay - the system is there and empty. The spacing is wider than the "
                + "bay, or the beams run along the wrong edge.");
    }
    catch (Exception ex)
    {
        if (step != null && step.HasStarted() && !step.HasEnded())
        {
            try { step.RollBack(); } catch { }
        }
        refused = "Revit refused the beam system: " + ex.Message + ". NOTHING WAS MADE.";
        beamSystem = null;
        beamCount = 0;
    }
}
if (refused != null) findings.Add(refused);
