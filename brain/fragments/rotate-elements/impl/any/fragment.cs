// NOT STANDALONE. Assumes `doc`, `elements`, `angleRadians`, `pivot` and
// `axisLine` are in scope; leaves `rotated`, `blocked`, `unverified`,
// `refused`, `rotatedIds` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). The angle is in RADIANS;
// `pivot` and `axisLine` are MILLIMETRES, converted below (D-71).
//
// VERSION 8 (2026-12-28, row 5b-2882) - A LINKED MODEL IS CHECKED TOO. Seen on Revit
// 2024: a link turned 90 degrees and the answer was "0 turned, 1 could not be
// checked". Its transform is read, as MOVE_ELEMENTS reads it. What turns is unchanged.
//
// VERSION 6 (2026-12-28, row 5b-2811) - AN ERROR FROM REVIT IS NOT PROOF THAT IT
// DID NOT TURN. Revit 2024 raises one from another call and changes the model all
// the same (row 5b-2185), so one that raised an error is read back like the rest.
//
// VERSION 5 (2026-12-28, row 5b-2509, issue #2424) - EACH ONE NOT TURNED SAYS
// WHY. Version 4 called every refusal "pinned" and dropped what Revit said. A
// pinned element is looked for first and not tried; any other refusal carries
// Revit's own words.
//
// VERSION 4 (2026-11-16) - THE FINDINGS SAY THE TURN, in degrees and which
// way, and the working remainder no longer prints as if it were the turn
// (FRAGMENT-ISSUES row 5b-1708). Nothing about what is turned or how it is
// checked changed.
//
// VERSION 3 (2026-11-01, the review of the merges) - THE PIVOT MAY BE LEFT OUT,
// AS THE PURPOSE ALWAYS SAID. `pivot` was a point the add-in converted, and an
// absent point is refused before this runs - so "each about its own point",
// the "spin that damper round" job version 1's code handled with a null pivot,
// could never be asked. It is text now, "x,y,z" in millimetres as before, and
// left out it binds "none": each element turns about a vertical axis through
// its own location point. "itself" is read the same way. A pivot that is not
// three numbers is refused and nothing is turned.
//
// VERSION 2 (2026-11-01) - ROTATE_ELEMENTS_ABOUT_AXIS MERGED IN:
//
//   AN AXIS IN ANY DIRECTION, so it can TILT. `axisLine` "x,y,z; x,y,z" in
//   millimetres is the line every element turns about - a sloped panel, a
//   raked support. Left out, the axis is vertical, through `pivot` or each
//   element's own point, as version 1. "Rotate about X" means nothing until
//   somebody says WHERE that line is, so the caller gives the line.
//
//   REFUSED IS KEPT APART FROM DID-NOT-MOVE. Revit refusing the call outright
//   - a pinned element - is `refused`; accepted and still where it was - a
//   group member, a constraint - is `blocked`. Version 1 put both in
//   `blocked`.
//
//   A ZERO ANGLE IS REFUSED, AND SO IS A WHOLE TURN. Nothing would move, and
//   nothing is attempted - which is not the same as nothing being turnable.
//   Version 1 counted both as rotated; the safer rule is kept.
//
//   NOTHING TO COMPARE IS UNVERIFIED, NEVER TURNED. ROTATE_ELEMENTS_ABOUT_AXIS
//   counted an element with nothing to compare as turned; this card never did.
//
//   WHAT IS COMPARED, FIXED IN THE MOVE. ROTATE_ELEMENTS_ABOUT_AXIS compared a
//   placed element's POSITION only, so one turned about a line through its
//   own point - which does not move it - was reported as not moving. The
//   signature below is everything that changes when a thing turns, in three
//   dimensions: a family instance's whole placement (origin and its three
//   axes), a curve's two ends, a placed point and its rotation, the box.
//
// THE SAME SILENT NO-OP AS MOVING, MEASURED THE SAME WAY. Revit's rotate call
// returns normally and rotates NOTHING for a member of a group. Five grouped
// air terminals stayed at 0.00 degrees while code that trusted the call
// reported "rotated 5, skipped 0". Only the model can confirm a rotation.

var rotated = 0;
var blocked = new List<ElementId>();
var unverified = new List<ElementId>();
var refused = new List<ElementId>();
var rotatedIds = new List<ElementId>();
var findings = new List<string>();

var culture = System.Globalization.CultureInfo.InvariantCulture;
Func<XYZ, string> at = p => p.X.ToString("F6", culture) + "," + p.Y.ToString("F6", culture) + ","
    + p.Z.ToString("F6", culture);

// WHAT CHANGES WHEN A THING TURNS, about any axis. Every reading the element
// has is joined, so a change in any one of them is a turn: a family's own
// axes swing even when its origin is on the axis, and a curve's ends swing
// even when its midpoint does not move.
Func<Element, string> orientationOf = e =>
{
    if (e == null) return null;
    var parts = new List<string>();

    var instance = e as FamilyInstance;
    if (instance != null)
    {
        try
        {
            var t = instance.GetTransform();
            parts.Add("T" + at(t.Origin) + ";" + at(t.BasisX) + ";" + at(t.BasisY) + ";" + at(t.BasisZ));
        }
        catch { }
    }
    // VERSION 8: a linked model or an import has no point, no curve and often no box
    // of its own. Its placement is its transform, and that turns with it.
    else if (e is Instance)
    {
        try
        {
            var t = ((Instance)e).GetTotalTransform();
            parts.Add("T" + at(t.Origin) + ";" + at(t.BasisX) + ";" + at(t.BasisY) + ";" + at(t.BasisZ));
        }
        catch { }
    }

    var placed = e.Location as LocationPoint;
    if (placed != null)
    {
        try { parts.Add("P" + at(placed.Point) + ";R" + placed.Rotation.ToString("F6", culture)); }
        catch { parts.Add("P" + at(placed.Point)); }
    }

    var line = e.Location as LocationCurve;
    if (line != null && line.Curve != null)
        parts.Add("C" + at(line.Curve.GetEndPoint(0)) + ";" + at(line.Curve.GetEndPoint(1)));

    try
    {
        var box = e.get_BoundingBox(null);
        if (box != null) parts.Add("B" + at(box.Min) + ";" + at(box.Max));
    }
    catch
    {
        // No geometry to read. Reported as unverified, never as turned.
    }
    return parts.Count == 0 ? null : string.Join("|", parts);
};

// A whole turn changes nothing, and neither does no turn at all.
//
// VERSION 4 (2026-11-16, FRAGMENT-ISSUES row 5b-1708) - THE WORKING VALUE IS
// KEPT INSIDE THE TEST. Every variable this script leaves at its top is handed
// back and printed, so version 3's `normalised` - the size of the turn left
// after whole turns, used only for this test - printed "normalised 1.5707963"
// for a turn asked as -1.5707963 and read as a +90 degree turn the other way.
// The element turned as asked. The remainder lives inside this test now, which
// prints as code and not as an answer, and the findings say the turn itself.
Func<double, bool> isNoTurn = radians =>
{
    var whole = 2.0 * Math.PI;
    var left = Math.Abs(radians % whole);
    return left < 1e-9 || Math.Abs(left - whole) < 1e-9;
};
var askedForNothing = isNoTurn(angleRadians);

// THE TURN IN WORDS (version 4): its size in degrees and its direction, the
// way the modeller asked for it. Revit turns a positive angle anticlockwise
// seen from the end of the axis looking back along it - from above, for the
// vertical axis this card uses when no axis is given. A turn past a whole one
// says what it comes to.
Func<double, bool, string> turnInWords = (radians, vertical) =>
{
    var degrees = radians * 180.0 / Math.PI;
    var size = Math.Round(Math.Abs(degrees), 2).ToString("0.##", culture);
    var way = degrees < 0 ? "clockwise" : "anticlockwise";
    var seen = vertical ? " seen from above"
        : " seen from the axis's second point looking back to its first";
    var text = size + " degrees " + way + seen;
    if (Math.Abs(degrees) > 360.0 + 1e-6)
    {
        var rest = Math.Round(Math.Abs(degrees) % 360.0, 2).ToString("0.##", culture);
        text += " (" + rest + " degrees past whole turns, which is where it ends up)";
    }
    return text;
};

// A POINT IN MILLIMETRES, to feet - the axis's ends and, since version 3, the
// pivot. Null for anything that is not three finite numbers within 100 km.
Func<string, XYZ> pointMm = text =>
{
    var bits = (text ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
    if (bits.Length != 3) return null;
    var v = new double[3];
    for (var i = 0; i < 3; i++)
    {
        if (!double.TryParse(bits[i].Trim(), System.Globalization.NumberStyles.Float, culture, out v[i])
            || double.IsNaN(v[i]) || double.IsInfinity(v[i]) || Math.Abs(v[i]) > 100000000.0) return null;
    }
    return new XYZ(v[0] / 304.8, v[1] / 304.8, v[2] / 304.8);
};

// THE PIVOT (version 3): "none" - the card's `absent:` - or "itself" is each
// element about its own point; anything else must be a point.
string stop = null;
var pivotText = (pivot ?? "").Trim();
var eachAboutItself = pivotText.Length == 0
    || string.Equals(pivotText, "none", StringComparison.OrdinalIgnoreCase)
    || string.Equals(pivotText, "itself", StringComparison.OrdinalIgnoreCase);
XYZ pivotPoint = eachAboutItself ? null : pointMm(pivotText);
if (!eachAboutItself && pivotPoint == null)
    stop = "\"" + pivotText + "\" is not a pivot. A pivot is a point - three numbers in millimetres, "
        + "\"24000,3000,0\" - or leave it out (\"none\") to turn each element about its own point. "
        + "Nothing was turned";

// THE AXIS, IF ONE WAS GIVEN - two points in millimetres, to feet.
var axisText = (axisLine ?? "").Trim();
var aboutALine = axisText.Length > 0 && !string.Equals(axisText, "none", StringComparison.OrdinalIgnoreCase);
Line given = null;

if (stop == null && aboutALine)
{
    var ends = axisText.Split(';').Select(each => each.Trim()).Where(each => each.Length > 0).ToList();
    var a = ends.Count == 2 ? pointMm(ends[0]) : null;
    var b = ends.Count == 2 ? pointMm(ends[1]) : null;
    if (a == null || b == null)
        stop = "\"" + axisText + "\" is not an axis. An axis is a LINE in space - two points in "
            + "millimetres, \"0,0,3000; 5000,0,3000\" - because naming X or Y does not say where that line "
            + "is. Nothing was turned";
    else if (a.DistanceTo(b) < 1.0 / 304.8)
        stop = "The two points of the axis are the same - a line needs two. Nothing was turned";
    else
        given = Line.CreateBound(a, b);
}

if (stop == null && askedForNothing)
{
    // VERSION 2: REFUSED, NOT COUNTED (the safer of the two cards' rules).
    stop = "The angle is zero, or a whole turn, so nothing would move. Nothing was attempted, which is "
        + "not the same as nothing being turnable";
}
if (stop == null && (elements == null || elements.Count == 0))
{
    stop = "No elements were given, so there is nothing to turn";
}

if (stop != null)
{
    findings.Add(stop);
}
else
{
    var before = new Dictionary<ElementId, string>();
    foreach (var element in elements)
    {
        if (element == null) continue;
        var was = orientationOf(element);
        if (was != null) before[element.Id] = was;
    }

    var why = new List<string>();
    var attempted = new List<Element>();
    var raised = new Dictionary<ElementId, string>();   // VERSION 6: what Revit said, by id
    var turnedAllTheSame = new List<string>();
    var heldInGroup = new List<Element>();
    foreach (var element in elements)
    {
        if (element == null) continue;

        var axis = given;
        if (axis == null)
        {
            // NO PIVOT (left out, version 3): each element then turns about
            // its own position - "spin that damper round" against "swing this
            // row about the corner".
            var about = pivotPoint;
            if (about == null)
            {
                var placed = element.Location as LocationPoint;
                if (placed == null)
                {
                    // Nothing to turn it about, and this fragment will not invent one.
                    // VERSION 5: never tried, so it is refused, not unverified.
                    refused.Add(element.Id);
                    // VERSION 8: a link or an import is placed by an origin, so that one is offered.
                    var origin = element is RevitLinkInstance || element is ImportInstance
                        ? ((Instance)element).GetTotalTransform().Origin : null;
                    why.Add("id " + element.Id + " - it has no point of its own to turn about; give a pivot"
                        + (origin == null ? "" : string.Format(System.Globalization.CultureInfo.InvariantCulture,
                            " - its own origin is at {0:0.#}, {1:0.#}, {2:0.#} mm", origin.X * 304.8, origin.Y * 304.8, origin.Z * 304.8)));
                    continue;
                }
                about = placed.Point;
            }
            // A vertical axis through the pivot. Revit needs a bounded line,
            // and its length is irrelevant to the rotation.
            axis = Line.CreateBound(about, about + XYZ.BasisZ);
        }

        // VERSION 5: a pinned element is not tried, and is named as pinned.
        if (element.Pinned)
        {
            // VERSION 7 (row 5b-2811): Revit 2024 reads Pinned as true on a member of a
            // group too. The group is asked first, as MOVE_ELEMENTS does.
            if (element.GroupId != null && !element.GroupId.Equals(ElementId.InvalidElementId))
            {
                refused.Add(element.Id);
                heldInGroup.Add(element);
                continue;
            }
            refused.Add(element.Id);
            why.Add("id " + element.Id + " - it is pinned, so it was not tried");
            continue;
        }
        attempted.Add(element);
        try { ElementTransformUtils.RotateElement(doc, element.Id, axis, angleRadians); }
        catch (Exception failure) { raised[element.Id] = (failure.Message ?? "").Split('\n')[0].Trim().TrimEnd('.'); }
    }

    doc.Regenerate();

    foreach (var element in attempted)
    {
        string was;
        string error;
        raised.TryGetValue(element.Id, out error);
        var now = orientationOf(element);
        if (now == null || !before.TryGetValue(element.Id, out was))
        {
            unverified.Add(element.Id);
            if (error != null) why.Add("id " + element.Id + " - NOT READ: Revit raised an error, and which way it faces "
                + "cannot be read, so it may have turned: " + error);
            continue;
        }

        if (now != was)
        {
            rotated++;
            rotatedIds.Add(element.Id);
            if (error != null) turnedAllTheSame.Add("id " + element.Id + ": " + error);
        }
        // Refused is KEPT APART from one that was accepted and did not move
        // (version 2). VERSION 5: in Revit's words.
        else if (error != null)
        {
            refused.Add(element.Id);
            why.Add("id " + element.Id + " - Revit would not turn it: " + error);
        }
        else blocked.Add(element.Id);
    }

    // VERSION 4: the sentence says the turn asked - "Asked to turn 90 degrees
    // clockwise seen from above, about ...: 6 turned" - in degrees and the way
    // it goes, never left to a working value; and when nothing turned it does
    // not read as a turn made.
    findings.Add(string.Format(
        "Asked to turn {6}, about {1}: {0} turned, {2} accepted the call and did not move (a group "
        + "member, or held by a constraint), {3} not turned at all, {4} could not be "
        + "checked{5}",
        rotated,
        given != null ? "the axis given" : pivotPoint != null ? "a vertical axis through the pivot"
            : "a vertical axis through each one's own point",
        blocked.Count, refused.Count, unverified.Count,
        given != null && pivotPoint != null ? ". The pivot is not used when an axis is given" : "",
        turnInWords(angleRadians, given == null)));
    if (turnedAllTheSame.Count > 0)
        findings.Add("Revit raised an error on " + turnedAllTheSame.Count + " and turned it all the same, read back: "
            + string.Join("; ", turnedAllTheSame.Take(10))
            + (turnedAllTheSame.Count > 10 ? "; and " + (turnedAllTheSame.Count - 10) + " more" : ""));
    if (heldInGroup.Count > 0)
    {
        var holders = heldInGroup.Select(one => one.GroupId.ToString()).Distinct().ToList();
        findings.Add(string.Format("{0} element(s) are IN A GROUP and were not turned (id {1}{2}; the group: id {3}{4}) - "
            + "Revit does not turn a member of a group on its own. Turn the whole group, turn them in Edit Group, or "
            + "ungroup them (UNGROUP_ELEMENTS) and turn them again", heldInGroup.Count,
            string.Join(", ", heldInGroup.Take(10).Select(one => one.Id.ToString())), heldInGroup.Count > 10 ? ", ..." : "",
            string.Join(", ", holders.Take(5)), holders.Count > 5 ? ", ..." : ""));
    }
    if (why.Count > 0)
        findings.Add((why.Any(one => one.Contains(" - NOT READ: ")) ? "NOT turned, or not read: " : "NOT turned: ") + string.Join("; ", why.Take(10))
            + (why.Count > 10 ? "; and " + (why.Count - 10) + " more" : ""));
}
