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
//
// VERSION 5 (2026-12-28, row 5b-2976) - A MIRRORED COPY KEEPS ITS SYSTEM. A pipe mirrored
// as a copy without what it was joined to came out on System Type "Undefined" (Revit 2024),
// and nothing said so. It is set back to its original's, in `findings`.

string refused = null;
var copies = new List<ElementId>();
var mirrored = 0;
var degenerate = false;
var notMirrored = new List<ElementId>();
var notChecked = new List<ElementId>();
var findings = new List<string>();
// VERSION 5: what the copying made, and where a point of an original goes in it.
var copySteps = new List<Tuple<ICollection<ElementId>, Func<XYZ, XYZ>>>();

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
            copySteps.Add(Tuple.Create<ICollection<ElementId>, Func<XYZ, XYZ>>(copies,
                p => p - 2 * normal.DotProduct(p - planeFrom) * normal));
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

// ---- A COPY KEEPS ITS SYSTEM: begin (tests/test_copies_keep_their_system.py)
// The same lines stand in COPY_ELEMENTS, MIRROR_ELEMENTS and
// COPY_ELEMENTS_BETWEEN_DOCUMENTS (row 5b-2976). Revit leaves a pipe copied without
// what it was joined to on System Type "Undefined", with no System Name, and says
// nothing (Revit 2024, 2026-12-28). So each copied pipe, flex pipe, duct and flex duct
// is matched to its original - by type and by where it stands - given the original's
// system type again, and read back.
Func<Element, string> runWord = e => e is Pipe ? "pipe" : e is FlexPipe ? "flex pipe"
    : e is Duct ? "duct" : e is FlexDuct ? "flex duct" : null;
Func<Element, ElementId> systemTypeOf = run =>
{
    var held = run.get_Parameter(run is Pipe || run is FlexPipe ? BuiltInParameter.RBS_PIPING_SYSTEM_TYPE_PARAM
        : BuiltInParameter.RBS_DUCT_SYSTEM_TYPE_PARAM);
    return held == null ? ElementId.InvalidElementId : held.AsElementId() ?? ElementId.InvalidElementId;
};
Func<Element, List<XYZ>> runEnds = run =>
{
    var drawn = run.Location as LocationCurve;
    return drawn == null || drawn.Curve == null || !drawn.Curve.IsBound ? new List<XYZ>()
        : new List<XYZ> { drawn.Curve.GetEndPoint(0), drawn.Curve.GetEndPoint(1) };
};
// What is really joined to a connector. Insulation and lining answer in AllRefs as a
// Reference and a system as Logical, and neither is a joint.
Func<Connector, List<Element>> joinedTo = end =>
{
    var found = new List<Element>();
    foreach (Connector other in end.AllRefs)
        if ((other.ConnectorType & ConnectorType.Physical) != 0 && other.Owner != null && other.Owner.Id != end.Owner.Id
            && !(other.Owner is MEPSystem) && !(other.Owner is InsulationLiningBase)) found.Add(other.Owner);
    return found;
};
Func<IEnumerable<ElementId>, string> idList = some =>
{
    var each = some.Select(id => id.ToString()).ToList();
    return "id " + string.Join(", ", each.Take(20)) + (each.Count > 20 ? " and " + (each.Count - 20) + " more" : "");
};
// `typeHere` gives the system type in this model for one of the originals' model:
// itself, or between two models the one of the same name.
Func<IEnumerable<Element>, List<Tuple<ICollection<ElementId>, Func<XYZ, XYZ>>>, Func<ElementId, ElementId>, List<string>> keepSystems =
    (originals, steps, typeHere) =>
{
    var said = new List<string>();
    var runs = originals.Where(e => e != null && runWord(e) != null)
        .Select(e => Tuple.Create(e, runEnds(e), systemTypeOf(e))).ToList();
    if (steps.Count == 0 || runs.All(r => r.Item3 == ElementId.InvalidElementId)) return said;

    var near = 1.0 / 304.8;
    var made = new HashSet<ElementId>(steps.SelectMany(s => s.Item1));
    var wrong = new List<Tuple<Element, ElementId>>();
    var unsure = new List<ElementId>();
    var held = new List<string>();
    var noType = new List<Tuple<ElementId, string>>();
    foreach (var step in steps)
        foreach (var id in step.Item1)
        {
            var copy = doc.GetElement(id);
            if (copy == null || runWord(copy) == null) continue;
            var ends = runEnds(copy);
            var alike = runs.Where(r => r.Item1.GetType() == copy.GetType() && r.Item1.Name == copy.Name).ToList();
            var there = alike.Where(r =>
            {
                if (r.Item2.Count != 2 || ends.Count != 2) return false;
                XYZ a = step.Item2(r.Item2[0]), b = step.Item2(r.Item2[1]);
                return (a.DistanceTo(ends[0]) < near && b.DistanceTo(ends[1]) < near)
                    || (a.DistanceTo(ends[1]) < near && b.DistanceTo(ends[0]) < near);
            }).ToList();
            if (there.Count > 0) alike = there;
            var was = alike.GroupBy(r => r.Item3).Select(g => g.First()).ToList();
            if (was.Count != 1)
            {
                // Two originals it could be a copy of, on different systems: never guessed.
                if (systemTypeOf(copy) == ElementId.InvalidElementId) unsure.Add(id);
                continue;
            }
            if (was[0].Item3 == ElementId.InvalidElementId) continue;      // Undefined on the original too
            var here = typeHere(was[0].Item3);
            if (here == null || here == ElementId.InvalidElementId)
            {
                noType.Add(Tuple.Create(id, runWord(copy).Replace("flex ", "") + " system type '"
                    + was[0].Item1.Document.GetElement(was[0].Item3).Name + "'"));
                continue;
            }
            if (systemTypeOf(copy) == here) continue;
            // One joined to something that was here before takes that one's system, and
            // changing it would change the other too.
            var manager = ((MEPCurve)copy).ConnectorManager;
            var outside = manager == null ? null : manager.Connectors.Cast<Connector>().SelectMany(c => joinedTo(c))
                .FirstOrDefault(o => !made.Contains(o.Id));
            if (outside != null) held.Add("id " + id + " is joined to id " + outside.Id);
            else wrong.Add(Tuple.Create(copy, here));
        }

    var why = new Dictionary<ElementId, string>();
    foreach (var one in wrong)
    {
        // Setting one of a run sets the ones it is joined to.
        if (systemTypeOf(one.Item1) == one.Item2) continue;
        try
        {
            var pipe = one.Item1 as Pipe;
            var duct = one.Item1 as Duct;
            if (pipe != null) pipe.SetSystemType(one.Item2);
            else if (duct != null) duct.SetSystemType(one.Item2);
            else
            {
                var slot = one.Item1.get_Parameter(one.Item1 is FlexPipe ? BuiltInParameter.RBS_PIPING_SYSTEM_TYPE_PARAM
                    : BuiltInParameter.RBS_DUCT_SYSTEM_TYPE_PARAM);
                if (slot == null || slot.IsReadOnly) throw new InvalidOperationException("its System Type cannot be written");
                slot.Set(one.Item2);
            }
        }
        catch (Exception ex) { why[one.Item1.Id] = ex.Message; }
    }
    if (wrong.Count > 0) doc.Regenerate();
    foreach (var alike in wrong.GroupBy(w => runWord(w.Item1) + "|" + w.Item2))
    {
        var word = runWord(alike.First().Item1);
        var name = "'" + doc.GetElement(alike.First().Item2).Name + "'";
        var back = alike.Where(w => systemTypeOf(w.Item1) == w.Item2).ToList();
        var not = alike.Where(w => systemTypeOf(w.Item1) != w.Item2).Select(w => w.Item1.Id).ToList();
        if (back.Count > 0)
            said.Add(back.Count + " copied " + word + "(s) had lost their system in Revit's copy and were set back to " + name + ".");
        if (not.Count > 0)
            said.Add(not.Count + " copied " + word + "(s) are NOT on " + name + ", the system type of their original, and Revit did "
                + "not take it back: " + idList(not) + (not.Any(id => why.ContainsKey(id))
                    ? " - " + string.Join("; ", not.Where(id => why.ContainsKey(id)).Select(id => why[id]).Distinct().Take(3)) : "")
                + ". SET_MEP_SYSTEM_TYPE sets it.");
    }
    foreach (var none in noType.GroupBy(n => n.Item2))
        said.Add("This model has no " + none.Key + ", so " + none.Count() + " copied one(s) are not on it: "
            + idList(none.Select(n => n.Item1)) + ". Make that system type here, then SET_MEP_SYSTEM_TYPE.");
    if (held.Count > 0)
        said.Add(held.Count + " copied one(s) read another system type than their original and were left, because they are joined "
            + "to something that was here before: " + string.Join("; ", held.Take(10)) + ".");
    if (unsure.Count > 0)
        said.Add(unsure.Count + " copied one(s) have System Type Undefined, and which original each is a copy of could not be told, so "
            + "none was guessed: " + idList(unsure) + ".");
    return said;
};
// ---- A COPY KEEPS ITS SYSTEM: end
if (copySteps.Count > 0 && elements.Any(e => e != null && runWord(e) != null))
{
    doc.Regenerate();
    findings.AddRange(keepSystems(elements, copySteps, id => id));
}
