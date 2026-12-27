// NOT STANDALONE. Assumes `doc`, `view`, `elements`, `arrowFamilyName`,
// `arrowTypeName` and `spacingMm` are in scope, and leaves `placed`,
// `noDirection`, `tooVertical`, `notPlaced`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). A view of arrows, one undo.
//
// THE CURVE DOES NOT KNOW WHICH WAY THE AIR GOES.
//
// A duct's location curve runs whichever way somebody drew it. The connectors
// know: one is an inlet and one an outlet, and the arrow runs from the first
// to the second. Using the curve puts half a drawing's arrows backwards with
// nothing to warn anybody - and once printed, an arrow is read as fact.
//
// A RUN THAT WILL NOT SAY GETS NOTHING.
//
// Ductwork modelled without a system carries no direction on its connectors.
// Naming those runs is the honest answer; an arrow chosen from the geometry
// looks exactly like one that was known.
//
// VERSION 2 (2026-12-21) - NO ARROW LEFT POINTING THE WRONG WAY, AND NONE LOST
// IN SILENCE:
//   an arrow Revit places but will not turn is DELETED again - version 1 left
//   it lying along the sheet and counted it, a wrong arrow that reads as fact;
//   a placement Revit refuses, and a run too short for even one arrow, are
//   named in `notPlaced` with why - version 1 said nothing;
//   the direction is read between the run's two ENDS. A duct with branches
//   taken off its side carries a connector for each, out at the duct's edge,
//   and version 1 could draw the arrow towards one of those, off the run.
//
// ROTATE ABOUT THE VIEW'S OWN AXIS.
//
// The symbol is placed in the view and turned to line up with the run. The
// axis is the view's direction, not world Z - about Z it is right in a plain
// plan and wrong in every section and elevation, which is the kind of error
// that only shows up on one sheet.
//
// AN INACTIVE SYMBOL THROWS ON THE FIRST PLACEMENT.
//
// The classic first-use-in-a-session failure, and it looks like the family is
// wrong rather than unactivated.

const double MmToFeet = 1.0 / 304.8;

int placed = 0;
var noDirection = new List<ElementId>();
var tooVertical = new List<ElementId>();
string refused = "";
string notPlaced = "";
var why = new List<string>();
// VERSION 3: what was left alone, and what the modeller does about it, in words.
var findings = new List<string>();

double spacing = spacingMm * MmToFeet;

FamilySymbol arrow = null;
foreach (var element in new FilteredElementCollector(doc)
             .OfClass(typeof(FamilySymbol)))
{
    var symbol = element as FamilySymbol;
    if (symbol == null) continue;
    string family = "";
    string type = "";
    try { family = symbol.FamilyName ?? ""; } catch { }
    try { type = symbol.Name ?? ""; } catch { }

    if (string.Equals(family, (arrowFamilyName ?? "").Trim(), StringComparison.OrdinalIgnoreCase) &&
        string.Equals(type, (arrowTypeName ?? "").Trim(), StringComparison.OrdinalIgnoreCase))
    {
        arrow = symbol;
        break;
    }
}

if (arrow == null)
{
    refused = "No symbol '" + arrowFamilyName + " : " + arrowTypeName + "' is loaded. This fragment " +
              "places an arrow family that is already in the project and loads nothing - the arrow is a " +
              "drawing-office standard, not something to invent here.";
}
else if (spacing <= 0)
{
    refused = "A spacing of zero or less would place arrows for ever, or none at all.";
}

if (refused.Length == 0)
{
    int notARun = 0;
    foreach (var element in elements)
    {
        if (element == null) continue;

        var location = element.Location as LocationCurve;
        Line run = location != null ? location.Curve as Line : null;
        if (run == null || !(element is MEPCurve)) { notARun++; noDirection.Add(element.Id); continue; }

        // Which way the flow goes, from the connectors.
        XYZ from = null, to = null;
        ConnectorManager manager = null;
        var curve = element as MEPCurve;
        if (curve != null) { try { manager = curve.ConnectorManager; } catch { } }

        if (manager != null)
        {
            ConnectorSet set = null;
            try { set = manager.Connectors; } catch { }
            if (set != null)
            {
                foreach (Connector connector in set)
                {
                    if (connector == null) continue;
                    try
                    {
                        // The run's own ends, not a branch off its side.
                        if (connector.ConnectorType != ConnectorType.End) continue;
                        if (connector.Direction == FlowDirectionType.In) from = connector.Origin;
                        else if (connector.Direction == FlowDirectionType.Out) to = connector.Origin;
                    }
                    catch { }
                }
            }
        }

        if (from == null || to == null) { noDirection.Add(element.Id); continue; }

        var flow = to - from;
        if (flow.GetLength() < 1e-9) { noDirection.Add(element.Id); continue; }
        flow = flow.Normalize();

        // Flat in the view's plane. A run pointing at the reader has almost
        // nothing left after this, and an arrow drawn from it is nonsense.
        var flat = flow - view.ViewDirection.Multiply(flow.DotProduct(view.ViewDirection));
        if (flat.GetLength() < 0.2) { tooVertical.Add(element.Id); continue; }
        flat = flat.Normalize();

        double length = run.Length;
        double angle = Math.Atan2(flat.DotProduct(view.UpDirection), flat.DotProduct(view.RightDirection));

        if (length <= spacing / 2.0)
        {
            why.Add(element.Id + ": " + Math.Round(length / MmToFeet) + " mm long, too short for an arrow at "
                + "this spacing");
            continue;
        }
        int refusedHere = 0;
        string lastReason = "";

        // VERSION 3 (2026-12-27, row 5b-2486): the type is made ready here, once a
        // run is found that takes an arrow. Version 2 did it first, so a call with
        // no such run still changed the project. A failure here stops the call.
        if (!arrow.IsActive) { arrow.Activate(); doc.Regenerate(); }

        // Start half a spacing in, so an arrow does not sit on a fitting.
        for (double along = spacing / 2.0; along < length; along += spacing)
        {
            XYZ point;
            try { point = run.Evaluate(along / length, true); }
            catch (Exception ex) { refusedHere++; lastReason = ex.Message; break; }

            FamilyInstance instance = null;
            try { instance = doc.Create.NewFamilyInstance(point, arrow, view); }
            catch (Exception ex) { refusedHere++; lastReason = ex.Message; continue; }
            if (instance == null) { refusedHere++; lastReason = "Revit returned no arrow"; continue; }

            if (Math.Abs(angle) > 1e-9)
            {
                try
                {
                    var axis = Line.CreateBound(point, point + view.ViewDirection);
                    ElementTransformUtils.RotateElement(doc, instance.Id, axis, angle);
                }
                catch (Exception ex)
                {
                    // Lying across the view it would show a direction nobody
                    // checked, so it does not stay.
                    refusedHere++;
                    lastReason = "Revit would not turn the arrow - " + ex.Message;
                    try { doc.Delete(instance.Id); }
                    catch { lastReason += " - and it is STILL on the drawing, id " + instance.Id; }
                    continue;
                }
            }

            placed++;
        }
        if (refusedHere > 0)
            why.Add(element.Id + ": " + refusedHere + " arrow(s) not placed - " + lastReason);
    }
    if (notARun > 0)
        findings.Add(notARun + " element(s) are not a straight duct, pipe, conduit or tray, so they take no flow arrow.");
    if (noDirection.Count > notARun)
        findings.Add((noDirection.Count - notARun) + " straight run(s) have no flow direction in Revit, so no arrow was "
            + "drawn - which way it points would be a guess. Revit knows it once the run is connected, in one system, to "
            + "the terminals or equipment that give and take the flow. The ids are in noDirection.");
    if (tooVertical.Count > 0)
        findings.Add(tooVertical.Count + " run(s) go straight towards or away from the reader in this view, so they take no arrow.");
    if (why.Count > 0)
        notPlaced = string.Join("; ", why.Take(20)) + (why.Count > 20 ? "; and " + (why.Count - 20) + " more run(s)" : "");
}
