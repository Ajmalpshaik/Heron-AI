// NOT STANDALONE. Assumes `doc`, `elements`, `anchor`, `spacingX` and
// `spacingY` are in scope; leaves `snapped`, `notPointBased`, `blocked` and
// `problem`.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). `spacingX` and `spacingY`
// arrive in MILLIMETRES and are divided below.
//
// PLAN ONLY. Z IS NEVER TOUCHED, and that is a decision rather than a
// simplification. Putting a diffuser in the right place on the ceiling and
// putting it at the right height are two jobs, and a fragment that did both
// could not do either on its own. MOVE_TO_RAY_HIT is the other half.
//
// CELL CENTRES, NOT GRID LINES. A ceiling tile's centre sits half a tile from
// the intersection, which is where a diffuser goes. Snapping to the
// intersection instead puts every diffuser on a tile corner - a mistake that
// looks tidy in plan and is wrong in the ceiling.
//
// THE MOVE IS VERIFIED, for the same reason the plain move fragment is: Revit
// returns normally and moves nothing for a member of a group. Here the check is
// cheap - these are point-based elements, so the position is one read.
//
// READ AFTER A REGENERATION, AGAINST THE CENTRE (version 3, 2026-12-27, row
// 5b-2453). Version 2 read the point before the model was regenerated and asked
// only whether it had moved at all, so one that went part of the way counted as
// snapped. Now it is on its centre, within 1 mm, or in `blocked`. When not one of
// them moved, the step is rolled back and nothing is kept.

// MILLIMETRES IN, FEET INSIDE (D-71). Every length a caller types is
// millimetres. The add-in converts an XYZ at the boundary and cannot convert a
// bare double - nothing in a contract says which doubles are lengths - so the
// conversion belongs here, once, before the value is used for anything.
const double MillimetresPerFoot = 304.8;
spacingX = spacingX / MillimetresPerFoot;
spacingY = spacingY / MillimetresPerFoot;

var snapped = 0;
var notPointBased = new List<ElementId>();
var blocked = new List<ElementId>();

string problem = null;

var tolerance = 1.0 / 304.8;   // one millimetre, in feet

// A grid with no spacing has no cells to snap to. Refused rather than divided
// by: it would be a division by zero on every element. VERSION 2 (row 5b-2341)
// says so in `problem`; version 1 changed nothing and gave no reason.
if (spacingX > tolerance && spacingY > tolerance)
{
    // Where each one is to go, worked out before anything moves.
    var plan = new List<Tuple<Element, XYZ, XYZ>>();
    foreach (var element in elements)
    {
        var placed = element.Location as LocationPoint;
        if (placed == null)
        {
            notPointBased.Add(element.Id);
            continue;
        }

        var at = placed.Point;

        // Which cell it is in, then that cell's centre. The half-cell is what
        // makes this a centre rather than a corner.
        var cellX = Math.Floor((at.X - anchor.X) / spacingX);
        var cellY = Math.Floor((at.Y - anchor.Y) / spacingY);

        var centreX = anchor.X + (cellX + 0.5) * spacingX;
        var centreY = anchor.Y + (cellY + 0.5) * spacingY;

        var shift = new XYZ(centreX - at.X, centreY - at.Y, 0);

        // Already on a centre. Counted as snapped rather than moved, because it
        // IS where it should be - and a zero move would otherwise be read as
        // blocked by the check below.
        if (shift.GetLength() < tolerance)
        {
            snapped++;
            continue;
        }

        plan.Add(Tuple.Create((Element)element, at, at.Add(shift)));
    }

    if (plan.Count > 0)
    {
        using (var attempt = new SubTransaction(doc))
        {
            attempt.Start();
            foreach (var step in plan)
                ElementTransformUtils.MoveElement(doc, step.Item1.Id, step.Item3 - step.Item2);
            doc.Regenerate();

            var shiftedAny = false;
            foreach (var step in plan)
            {
                var now = step.Item1.Location as LocationPoint;
                if (now == null || now.Point.DistanceTo(step.Item2) > 1e-6) shiftedAny = true;
                if (now == null || now.Point.DistanceTo(step.Item3) > tolerance) blocked.Add(step.Item1.Id);
                else snapped++;
            }
            if (shiftedAny) attempt.Commit();
            else attempt.RollBack();
        }
    }
}
else
{
    problem = string.Format(System.Globalization.CultureInfo.InvariantCulture,
        "The grid spacing must be more than 1 mm each way, and {0:0.###} by {1:0.###} mm was given, so "
        + "NOTHING WAS MOVED. Give the tile size, 600 by 600.",
        spacingX * MillimetresPerFoot, spacingY * MillimetresPerFoot);
}
