// NOT STANDALONE. Assumes `doc` and `elements` are in scope; leaves `corner`,
// `moved`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). The earlier version of this
// opened its own, which turns a batch into several undo steps.
//
// VERSION 2 (2026-12-28, FRAGMENT-ISSUES row 5b-2643) - TWO RUNS AT TWO HEIGHTS
// DO NOT MEET, AND THE ANSWER SAYS SO. Two ducts at 3000 and 3500 mm were moved to
// one place in plan and told as a solved corner, with no word that the ends stood
// 500 mm apart. Revit's own Trim/Extend to Corner does not join two ducts at two
// heights, so for a duct, a pipe, a cable tray or a conduit that is REFUSED, with
// both heights and what to do. Walls and lines have no fitting between them: they
// are still trimmed in plan and any gap is said. The heights are each one's OWN,
// followed to the corner, so two sloped pipes that truly meet there are not
// refused - and each end is put on its own line, so a slope stays the slope it was.
// The corner is said in millimetres. If one of the two does not take, neither is kept.
//
// VERSION 3 (2026-12-28, row 5b-2881) - TWO WALLS HAVE NO MEP CONNECTION. Seen on
// Revit 2024: two walls, and two lines, squared off were told that any MEP connection
// is broken and that FIT_MEP_JOINTS makes an elbow. It is said only where one of the
// two is a duct, a pipe, a tray or a conduit, and the elbow only where both are.
//
// WRITING THE CURVE IS NOT PROOF IT TOOK. Reassigning a location curve in place
// has been seen to do NOTHING for two drafting lines that already shared an
// endpoint - no exception, the transaction commits clean, and re-reading the
// element gives back the original geometry. So both elements are RE-READ
// afterwards and the report says where each end actually landed. A move that
// silently did not happen becomes a stated failure instead of a success line.
//
// THE CORNER IS SOLVED IN PLAN. Two runs at the same height square off; two
// skew in 3D have no single corner.
//
// PARALLEL IS REFUSED. There is no corner, and inventing one is worse than
// saying so.

const double MillimetresPerFoot = 304.8;
// Closer than this in height, the two ends are at one height.
const double SameHeightMm = 1.0;

XYZ corner = null;
var moved = 0;
string refused = null;
var findings = new List<string>();

Func<double, string> mm = feet => (feet * MillimetresPerFoot).ToString("0.#",
    System.Globalization.CultureInfo.InvariantCulture);
Func<Element, string> named = element =>
    (element.Category == null ? "element" : element.Category.Name) + " " + element.Id;

if (elements == null || elements.Count != 2)
{
    refused = string.Format("This squares off exactly TWO elements - {0} were given. Nothing "
        + "changed", elements == null ? 0 : elements.Count);
}
else
{
    var locationA = elements[0] == null ? null : elements[0].Location as LocationCurve;
    var locationB = elements[1] == null ? null : elements[1].Location as LocationCurve;
    var lineA = locationA == null ? null : locationA.Curve as Line;
    var lineB = locationB == null ? null : locationB.Curve as Line;

    if (lineA == null || lineB == null)
    {
        refused = "Both elements need a straight line location. An arc, or an element placed at a "
            + "point rather than along a line, has no direction to cross. Nothing changed";
    }
    else
    {
        var startA = lineA.GetEndPoint(0);
        var startB = lineB.GetEndPoint(0);
        var dirA = lineA.Direction;
        var dirB = lineB.Direction;

        var denominator = dirA.X * dirB.Y - dirA.Y * dirB.X;

        if (Math.Abs(denominator) < 1e-9)
        {
            refused = "The two are parallel in plan, or one of them is vertical, so there is no corner to "
                + "meet at. Nothing changed - a corner invented here would be somewhere neither of them goes";
        }
        else
        {
            // The corner in plan, reached along each one's OWN line, so each has
            // its own height there.
            var alongA = ((startB.X - startA.X) * dirB.Y - (startB.Y - startA.Y) * dirB.X) / denominator;
            var alongB = ((startB.X - startA.X) * dirA.Y - (startB.Y - startA.Y) * dirA.X) / denominator;
            var cornerA = startA + dirA * alongA;
            var cornerB = startB + dirB * alongB;
            var gap = Math.Abs(cornerA.Z - cornerB.Z);
            var apart = gap * MillimetresPerFoot > SameHeightMm;
            var bothRuns = elements[0] is MEPCurve && elements[1] is MEPCurve;

            if (apart && bothRuns)
            {
                refused = string.Format("Nothing was changed. The two do not meet: they cross in plan at {0}, {1} mm, "
                    + "and there the centre line of {2} is at {3} mm and that of {4} at {5} mm - {6} mm apart in "
                    + "height. Set both to one height first and ask again, or draw a vertical piece between them",
                    mm(cornerA.X), mm(cornerA.Y), named(elements[0]), mm(cornerA.Z), named(elements[1]),
                    mm(cornerB.Z), mm(gap));
            }
            else
            {
                // The nearer end moves to the corner; the far end is left exactly
                // where it was, which is what makes this trim AND extend at once.
                Func<Line, XYZ, Line> squaredOff = (line, at) =>
                {
                    var first = line.GetEndPoint(0);
                    var second = line.GetEndPoint(1);
                    return first.DistanceTo(at) <= second.DistanceTo(at)
                        ? Line.CreateBound(at, second)
                        : Line.CreateBound(first, at);
                };

                // READ IT BACK. This is the whole point - see the header.
                Func<Element, Line, bool> landedWhereAsked = (element, wanted) =>
                {
                    var fresh = doc.GetElement(element.Id);
                    if (fresh == null) return false;
                    var freshLine = fresh.Location as LocationCurve;
                    var actual = freshLine == null ? null : freshLine.Curve as Line;
                    if (actual == null) return false;

                    return actual.GetEndPoint(0).DistanceTo(wanted.GetEndPoint(0)) < 1e-3
                        && actual.GetEndPoint(1).DistanceTo(wanted.GetEndPoint(1)) < 1e-3;
                };

                var tookA = false;
                var tookB = false;
                var failures = new List<string>();
                var trimming = new SubTransaction(doc);
                try
                {
                    trimming.Start();
                    var wantedA = squaredOff(lineA, cornerA);
                    var wantedB = squaredOff(lineB, cornerB);

                    try { locationA.Curve = wantedA; }
                    catch (Exception ex) { failures.Add(string.Format("{0}: {1}", named(elements[0]), ex.Message)); }

                    try { locationB.Curve = wantedB; }
                    catch (Exception ex) { failures.Add(string.Format("{0}: {1}", named(elements[1]), ex.Message)); }

                    doc.Regenerate();
                    tookA = landedWhereAsked(elements[0], wantedA);
                    tookB = landedWhereAsked(elements[1], wantedB);
                    if (tookA && tookB)
                    {
                        trimming.Commit();
                        moved = 2;
                        corner = cornerA;
                    }
                }
                catch (Exception ex) { failures.Add(ex.Message); }
                if (trimming.HasStarted() && !trimming.HasEnded()) trimming.RollBack();

                if (moved == 2)
                {
                    findings.Add(string.Format("The corner is at {0}, {1} mm in plan, and both really end there when "
                        + "re-read", mm(corner.X), mm(corner.Y)));
                    if (apart)
                        findings.Add(string.Format("THEY DO NOT TOUCH: they were trimmed in plan, and at the corner "
                            + "{0} is at {1} mm and {2} at {3} mm - {4} mm apart in height",
                            named(elements[0]), mm(cornerA.Z), named(elements[1]), mm(cornerB.Z), mm(gap)));
                    // VERSION 3: only where there is a duct, pipe, tray or conduit to break.
                    if (elements[0] is MEPCurve || elements[1] is MEPCurve)
                        findings.Add("Any MEP connection at a moved end is now broken - Revit does not put it back"
                            + (bothRuns ? ". FIT_MEP_JOINTS joins the new corner with a real elbow" : ""));
                }
                else
                {
                    refused = "Nothing was changed. " + (failures.Count > 0
                        ? "Revit refused: " + string.Join("; ", failures)
                        : string.Format("{0} did NOT move, and the write raised nothing. Two drafting lines that "
                            + "already shared an endpoint are the known case: Revit accepts the new curve and keeps "
                            + "the old geometry. Delete and recreate those two rather than editing them in place",
                            !tookA && !tookB ? "Neither " + named(elements[0]) + " nor " + named(elements[1])
                                : named(!tookA ? elements[0] : elements[1])))
                        + (tookA != tookB ? ". The other one was put back, so the two are as they were" : "");
                }
            }
        }
    }
}
if (refused != null) findings.Add(refused);
