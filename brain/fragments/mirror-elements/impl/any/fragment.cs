// NOT STANDALONE. Assumes `doc`, `elements`, `planeFrom`, `planeTo` and
// `asCopy` are in scope; leaves `copies`, `mirrored`, `degenerate`,
// `notMirrored`, `notChecked`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). Points are internal FEET.
//
// MIRRORING CONNECTED MEP IN PLACE DOES NOT DO WHAT IT LOOKS LIKE.
//
// Mirror a duct run in place WITHOUT its fittings and Revit keeps the
// connections and re-fits the geometry around them. What comes back is a
// constrained shape, not a reflection - and it looks like a bug in the mirror
// rather than what it is, which is Revit protecting the system. Include the
// fittings in the selection, or mirror as a COPY, where nothing is connected
// to anything yet.
//
// THE PLANE IS VERTICAL, THROUGH TWO POINTS IN PLAN. That is the "draw an axis
// and mirror about it" the interactive tool does, and it is what somebody means
// by "mirror it to the other room". A mirror about a horizontal plane is a
// different request and is not this fragment.
//
// TWO POINTS AT THE SAME PLACE DEFINE NO PLANE. Revit would throw; this reports
// `degenerate` and changes nothing, because "your axis has no length" is an
// answer somebody can act on and an exception is not.
//
// VERSION 2 (row 5b-2341) - AN IN-PLACE MIRROR IS READ BACK. Version 1 counted
// every element handed in. Each one's point, or the two ends of its line, is
// read before and after: only one standing at the reflected place is counted in
// `mirrored`; one standing elsewhere - a connected duct Revit re-fitted - is
// in `notMirrored`. One with neither, a floor or a roof, cannot be told this way
// and is in `notChecked`, never counted.
//
// VERSION 3 (row 5b-2375, issue #2267) - `degenerate` IS SAID IN WORDS TOO.
// Version 2 answered two equal points with "degenerate true" and nothing else.
//
// VERSION 4 (2026-12-28, row 5b-2509, issue #2424) - EACH ONE NOT MIRRORED SAYS
// WHY: how far it stands from the reflected place, or that it has no point or line
// to read. A PINNED element is not tried in place - Revit takes the call and then
// refuses it at the end with every other one - and is named. Nothing mirrored at
// all is a refusal, in `refused`.

string refused = null;
var copies = new List<ElementId>();
var mirrored = 0;
var degenerate = false;
var notMirrored = new List<ElementId>();
var notChecked = new List<ElementId>();
var findings = new List<string>();

var along = planeTo - planeFrom;

// Only the plan direction matters - the plane is vertical whatever height the
// two points were picked at.
var flat = new XYZ(along.X, along.Y, 0);

if (flat.GetLength() < (1.0 / 304.8))
{
    degenerate = true;
    findings.Add("NOTHING WAS MIRRORED. The mirror line needs two different points, and in plan the two given are "
        + "less than 1 mm apart" + (Math.Abs(along.Z) < (1.0 / 304.8) ? "" : " - one is above the other, and the "
        + "mirror line is drawn in plan, so a height makes no difference") + ". Give a second point somewhere else "
        + "along the line to mirror about.");
}
else
{
    // The plane's normal is the plan direction turned through a right angle.
    var normal = new XYZ(-flat.Y, flat.X, 0).Normalize();
    var plane = Plane.CreateByNormalAndOrigin(normal, planeFrom);

    var ids = new List<ElementId>();
    foreach (var element in elements)
    {
        if (element != null && !ids.Contains(element.Id)) ids.Add(element.Id);
    }

    if (ids.Count > 0)
    {
        if (asCopy)
        {
            // The copies come back, so this mode is self-evidencing in the way
            // COPY_ELEMENTS is - no position probe needed or possible, since
            // the originals are meant to be exactly where they were.
            var made = ElementTransformUtils.MirrorElements(doc, ids, plane, true);
            if (made != null) copies.AddRange(made);
            mirrored = copies.Count;
        }
        else
        {
            // Where a thing stands: its point, or the two ends of its line.
            Func<ElementId, List<XYZ>> standsAt = id =>
            {
                var at = new List<XYZ>();
                try
                {
                    var location = doc.GetElement(id).Location;
                    var asPoint = location as LocationPoint;
                    var asCurve = location as LocationCurve;
                    if (asPoint != null) at.Add(asPoint.Point);
                    else if (asCurve != null && asCurve.Curve.IsBound)
                    {
                        at.Add(asCurve.Curve.GetEndPoint(0));
                        at.Add(asCurve.Curve.GetEndPoint(1));
                    }
                }
                catch { at.Clear(); }
                return at;
            };
            Func<XYZ, XYZ> reflected = p => p - 2 * normal.DotProduct(p - planeFrom) * normal;

            var why = new List<string>();
            foreach (var id in ids.Where(each => doc.GetElement(each).Pinned).ToList())
            {
                ids.Remove(id);
                notMirrored.Add(id);
                why.Add("id " + id + " - it is pinned, so it was not tried");
            }

            if (ids.Count > 0)
            {
                var before = new Dictionary<ElementId, List<XYZ>>();
                foreach (var id in ids) before[id] = standsAt(id);

                ElementTransformUtils.MirrorElements(doc, ids, plane, false);
                doc.Regenerate();

                const double SamePlace = 1.0 / 304.8;        // one millimetre, in feet
                foreach (var id in ids)
                {
                    var was = before[id];
                    var now = standsAt(id);
                    if (was.Count == 0 || now.Count != was.Count)
                    {
                        notChecked.Add(id);
                        why.Add("id " + id + " - not checked: it has no point or line of its own to read");
                        continue;
                    }
                    // A line's two ends may come back in either order.
                    var off = was.Max(p => now.Min(q => q.DistanceTo(reflected(p))));
                    if (off < SamePlace) { mirrored++; continue; }
                    notMirrored.Add(id);
                    why.Add("id " + id + " - it stands " + Math.Round(off * 304.8).ToString("0")
                        + " mm from the reflected place - what it is joined to or hosted on can hold it");
                }
            }
            if (why.Count > 0)
                findings.Add("NOT read back as mirrored: " + string.Join("; ", why.Take(10))
                    + (why.Count > 10 ? "; and " + (why.Count - 10) + " more" : ""));
            if (ids.Count == 0) refused = "NOTHING WAS MIRRORED. " + string.Join("; ", why.Take(10)) + ".";
        }
    }
}
if (degenerate) refused = findings[0];
