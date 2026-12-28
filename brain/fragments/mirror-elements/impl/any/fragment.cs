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
// and nothing said so. It is set back to its original's, in `findings`, and copies left with
// open ends are named there too.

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
// ---- SET WITH THE JOINTS OPEN: begin
// The same lines stand in COPY_ELEMENTS, MIRROR_ELEMENTS, COPY_ELEMENTS_BETWEEN_DOCUMENTS
// and SET_MEP_SYSTEM_TYPE (row 5b-2979). Revit takes no system type on a run with no system
// while it is joined to fittings that have none either: it throws nothing and the run stays
// Undefined. With the joints of every such run open each one takes it, and joined again
// they hold it (seen on Revit 2024, 2026-12-28).
Func<Element, string> runWord = e => e is Pipe ? "pipe" : e is FlexPipe ? "flex pipe"
    : e is Duct ? "duct" : e is FlexDuct ? "flex duct" : null;
Func<Element, ElementId> systemTypeOf = run =>
{
    var held = run.get_Parameter(run is Pipe || run is FlexPipe ? BuiltInParameter.RBS_PIPING_SYSTEM_TYPE_PARAM
        : BuiltInParameter.RBS_DUCT_SYSTEM_TYPE_PARAM);
    return held == null ? ElementId.InvalidElementId : held.AsElementId() ?? ElementId.InvalidElementId;
};
Func<Element, List<Connector>> connectorsOf = e =>
{
    var run = e as MEPCurve;
    var family = e as FamilyInstance;
    var part = e as FabricationPart;
    var manager = run != null && !(e is InsulationLiningBase) ? run.ConnectorManager
        : family != null && family.MEPModel != null ? family.MEPModel.ConnectorManager
        : part != null ? part.ConnectorManager : null;
    return manager == null ? new List<Connector>() : manager.Connectors.Cast<Connector>().ToList();
};
// What is really joined to a connector. Insulation and lining answer in AllRefs as a
// Reference and a system as Logical, and neither is a joint.
Func<Connector, List<Connector>> partnersOf = end => end.AllRefs.Cast<Connector>()
    .Where(c => (c.ConnectorType & ConnectorType.Physical) != 0 && c.Owner != null && c.Owner.Id != end.Owner.Id
        && !(c.Owner is MEPSystem) && !(c.Owner is InsulationLiningBase)).ToList();
// All that is joined to an element, one to the next, going on through what `through` lets.
Func<Element, Func<Element, bool>, List<Element>> networkOf = (start, through) =>
{
    var found = new List<Element> { start };
    var seen = new HashSet<ElementId> { start.Id };
    for (var i = 0; i < found.Count; i++)
        if (through(found[i]))
            foreach (var other in connectorsOf(found[i]).SelectMany(c => partnersOf(c)).Select(c => c.Owner))
                if (seen.Add(other.Id)) found.Add(other);
    return found;
};
// A joined run ends at equipment and terminals: what is on their other side is on a system of its own.
var passesOn = new[] { BuiltInCategory.OST_PipeFitting, BuiltInCategory.OST_PipeAccessory, BuiltInCategory.OST_DuctFitting,
    BuiltInCategory.OST_DuctAccessory }.Select(c => new ElementId(c)).ToList();
Func<Element, bool> inRun = e => runWord(e) != null || (e.Category != null && passesOn.Contains(e.Category.Id));
// The system types the connectors of a joined run read. Read once for each run of it, and
// forgotten when one is set or a step is taken back.
var connectorTypes = new Dictionary<ElementId, List<ElementId>>();
// By its own System Type, or by the system it is in. A run copied with its fittings can read
// Undefined with neither until the change is kept: Revit has put a system on each open END of
// it and merges them only then (seen on Revit 2024, 2026-12-28). So the connectors of all of
// its joined run are asked too - a pipe in the middle has no open end of its own.
Func<Element, ElementId, bool> onSystem = (run, type) =>
{
    var own = systemTypeOf(run);
    if (own == type) return true;
    var system = ((MEPCurve)run).MEPSystem;
    if (system != null) return system.GetTypeId() == type;
    if (own != ElementId.InvalidElementId) return false;
    if (!connectorTypes.ContainsKey(run.Id))
    {
        var joined = networkOf(run, inRun).Where(inRun).ToList();
        var read = new List<ElementId>();
        foreach (var end in joined.SelectMany(e => connectorsOf(e)))
        {
            try { if (end.MEPSystem != null) read.Add(end.MEPSystem.GetTypeId()); }
            catch (Exception) { }                    // a connector that cannot be on a system
        }
        foreach (var each in joined) connectorTypes[each.Id] = read;
    }
    var types = connectorTypes[run.Id];
    return types.Count > 0 && types.All(t => t == type);
};
// Empty when Revit took the call - whether it holds is read after a Regenerate.
Func<Element, ElementId, string> giveSystem = (run, type) =>
{
    connectorTypes.Clear();
    try
    {
        if (run is Pipe) ((Pipe)run).SetSystemType(type);
        else if (run is Duct) ((Duct)run).SetSystemType(type);
        else
        {
            var slot = run.get_Parameter(run is FlexPipe ? BuiltInParameter.RBS_PIPING_SYSTEM_TYPE_PARAM
                : BuiltInParameter.RBS_DUCT_SYSTEM_TYPE_PARAM);
            if (slot == null || slot.IsReadOnly) return "its System Type cannot be written";
            slot.Set(type);
        }
        return "";
    }
    catch (Exception ex) { return ex.Message; }
};
// The runs in `asked`, each with the type it is to have: their joints opened, each one set,
// the same joints closed again. Empty when all of it reads back, null when there is no joint
// that may be opened, else the reason - and then it was all taken back, so whatever was held
// from before must be fetched again by its id.
Func<Dictionary<ElementId, ElementId>, Func<Connector, bool>, string> setOpened = (asked, mayOpen) =>
{
    Func<ElementId, int, Connector> endOf = (id, number) => connectorsOf(doc.GetElement(id)).FirstOrDefault(c => c.Id == number);
    var ends = new List<Tuple<ElementId, int, XYZ>>();
    var others = new List<Tuple<ElementId, int, XYZ>>();
    foreach (var id in asked.Keys)
        foreach (var end in connectorsOf(doc.GetElement(id)).Where(c => c.ConnectorType == ConnectorType.End && mayOpen(c)))
            // A tap stands on the side of its pipe and would not find its place again: End to End only.
            foreach (var other in partnersOf(end).Where(c => c.ConnectorType == ConnectorType.End && mayOpen(c)))
            {
                if (Enumerable.Range(0, ends.Count).Any(i => ends[i].Item1 == other.Owner.Id && ends[i].Item2 == other.Id
                    && others[i].Item1 == id && others[i].Item2 == end.Id)) continue;
                ends.Add(Tuple.Create(id, end.Id, end.Origin));
                others.Add(Tuple.Create(other.Owner.Id, other.Id, other.Origin));
            }
    if (ends.Count == 0) return null;

    var no = "";
    using (var taken = new SubTransaction(doc))
    {
        taken.Start();
        try
        {
            for (var i = 0; i < ends.Count; i++)
                endOf(ends[i].Item1, ends[i].Item2).DisconnectFrom(endOf(others[i].Item1, others[i].Item2));
        }
        catch (Exception ex) { no = "a joint would not open (" + ex.Message + ")"; }
        if (no.Length == 0)
        {
            doc.Regenerate();
            foreach (var one in asked)
                if (no.Length == 0) no = giveSystem(doc.GetElement(one.Key), one.Value);
        }
        if (no.Length == 0)
        {
            doc.Regenerate();
            try
            {
                for (var i = 0; i < ends.Count; i++)
                    endOf(ends[i].Item1, ends[i].Item2).ConnectTo(endOf(others[i].Item1, others[i].Item2));
            }
            catch (Exception ex) { no = "a joint would not close again (" + ex.Message + ")"; }
        }
        if (no.Length == 0)
        {
            doc.Regenerate();
            for (var i = 0; i < ends.Count && no.Length == 0; i++)
            {
                Connector a = endOf(ends[i].Item1, ends[i].Item2), b = endOf(others[i].Item1, others[i].Item2);
                if (a == null || b == null || !a.IsConnectedTo(b))
                    no = "id " + ends[i].Item1 + " and id " + others[i].Item1 + " would not join again";
                else if (a.Origin.DistanceTo(ends[i].Item3) > 1.0 / 304.8 || b.Origin.DistanceTo(others[i].Item3) > 1.0 / 304.8)
                    no = "the joint of id " + ends[i].Item1 + " and id " + others[i].Item1 + " moved";
            }
            if (no.Length == 0 && asked.Any(one => !onSystem(doc.GetElement(one.Key), one.Value)))
                no = "Revit did not hold it when they were joined again";
        }
        if (no.Length == 0) taken.Commit();
        else taken.RollBack();
    }
    if (no.Length > 0) connectorTypes.Clear();
    return no;
};
// ---- SET WITH THE JOINTS OPEN: end
Func<Element, List<XYZ>> runEnds = run =>
{
    var drawn = run.Location as LocationCurve;
    return drawn == null || drawn.Curve == null || !drawn.Curve.IsBound ? new List<XYZ>()
        : new List<XYZ> { drawn.Curve.GetEndPoint(0), drawn.Curve.GetEndPoint(1) };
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
    var wrong = new List<Tuple<ElementId, ElementId, string>>();
    // Which joined run each thing made is in, and what each such run is joined to that was
    // here before - straight, or through what was made with it.
    var runOf = new Dictionary<ElementId, int>();
    var outsideOf = new List<ElementId>();
    Func<Element, int> joinedRun = e =>
    {
        if (!runOf.ContainsKey(e.Id))
        {
            var all = networkOf(e, o => made.Contains(o.Id));
            foreach (var each in all.Where(o => made.Contains(o.Id))) runOf[each.Id] = outsideOf.Count;
            outsideOf.Add(all.Where(o => !made.Contains(o.Id)).Select(o => o.Id).FirstOrDefault());
        }
        return runOf[e.Id];
    };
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
            if (onSystem(copy, here)) continue;
            // One joined to something that was here before takes that one's system, and
            // changing it would change the other too.
            var outside = outsideOf[joinedRun(copy)];
            if (outside != null) held.Add("id " + id + " is joined to id " + outside);
            else wrong.Add(Tuple.Create(id, here, runWord(copy)));
        }

    var why = new Dictionary<ElementId, string>();
    Action<IEnumerable<Tuple<ElementId, ElementId, string>>> give = some =>
    {
        foreach (var one in some)
        {
            var no = giveSystem(doc.GetElement(one.Item1), one.Item2);
            if (no.Length > 0) why[one.Item1] = no;
        }
        doc.Regenerate();
    };
    Func<List<Tuple<ElementId, ElementId, string>>> notYet = () => wrong.Where(w => !onSystem(doc.GetElement(w.Item1), w.Item2)).ToList();
    // One of each joined run, because Revit gives it to those it is joined to. Then, with
    // that settled, each that still reads another. Then those with their joints open.
    if (wrong.Count > 0) give(wrong.GroupBy(w => runOf[w.Item1] + "|" + w.Item2).Select(g => g.First()).ToList());
    var left = notYet();
    if (left.Count > 0)
    {
        give(left);
        left = notYet();
    }
    foreach (var joined in left.GroupBy(w => runOf[w.Item1]).ToList())
    {
        var no = setOpened(joined.ToDictionary(w => w.Item1, w => w.Item2), c => made.Contains(c.Owner.Id));
        if (!string.IsNullOrEmpty(no)) foreach (var one in joined) why[one.Item1] = no;
    }
    if (left.Count > 0) left = notYet();
    foreach (var alike in wrong.GroupBy(w => w.Item3 + "|" + w.Item2))
    {
        var word = alike.First().Item3;
        var name = "'" + doc.GetElement(alike.First().Item2).Name + "'";
        var not = alike.Where(w => left.Contains(w)).Select(w => w.Item1).ToList();
        if (alike.Count() > not.Count)
            said.Add((alike.Count() - not.Count) + " copied " + word + "(s) had lost their system in Revit's copy and were set back to " + name + ".");
        if (not.Count > 0)
            said.Add(not.Count + " copied " + word + "(s) are NOT on " + name + ", the system type of their original, and Revit did "
                + "not take it back: " + idList(not) + (not.Any(id => why.ContainsKey(id))
                    ? " - " + string.Join("; ", not.Where(id => why.ContainsKey(id)).Select(id => why[id]).Distinct().Take(3)) : "")
                + ". They are as Revit copied them. By hand: disconnect them, set the System Type of each, and connect them again.");
    }
    foreach (var none in noType.GroupBy(n => n.Item2))
        said.Add("This model has no " + none.Key + ", so " + none.Count() + " copied one(s) are not on it: "
            + idList(none.Select(n => n.Item1)) + ". Make that system type here, then SET_MEP_SYSTEM_TYPE on them all at once.");
    if (held.Count > 0)
        said.Add(held.Count + " copied one(s) read another system type than their original and were left, because they are joined "
            + "to something that was here before: " + string.Join("; ", held.Take(10)) + ".");
    if (unsure.Count > 0)
        said.Add(unsure.Count + " copied one(s) have System Type Undefined, and which original each is a copy of could not be told, so "
            + "none was guessed: " + idList(unsure) + ".");
    return said;
};
// The systems, and (row 5b-2975) AN END THAT WAS JOINED AND IS NOT ON THE COPY. Pipes copied
// without the fittings between them come out with open ends, and nothing said so.
// An end that is open on the original too is not named.
Func<IEnumerable<Element>, List<Tuple<ICollection<ElementId>, Func<XYZ, XYZ>>>, Func<ElementId, ElementId>, List<string>> settleCopies =
    (originals, steps, typeHere) =>
{
    var said = new List<string>();
    var given = originals.Where(e => e != null && connectorsOf(e).Count > 0).ToList();
    if (steps.Count == 0 || given.Count == 0) return said;
    doc.Regenerate();
    // Where an original's end is joined, and whether what it is joined to was copied too.
    // Read first: setOpened may take a step back.
    var joints = new List<Tuple<XYZ, bool>>();
    var unread = "";
    try
    {
        var ids = new HashSet<ElementId>(given.Select(e => e.Id));
        foreach (var end in given.SelectMany(e => connectorsOf(e)).Where(c => c.ConnectorType == ConnectorType.End))
        {
            var partners = partnersOf(end);
            if (partners.Count > 0) joints.Add(Tuple.Create(end.Origin, partners.Any(p => ids.Contains(p.Owner.Id))));
        }
    }
    catch (Exception ex) { unread = ex.Message; }
    said.AddRange(keepSystems(given, steps, typeHere));
    try
    {
        var openIds = new[] { new List<ElementId>(), new List<ElementId>() };
        foreach (var step in steps)
        {
            var goes = joints.Select(j => Tuple.Create(step.Item2(j.Item1), j.Item2)).ToList();
            foreach (var id in step.Item1)
            {
                var copy = doc.GetElement(id);
                if (copy == null) continue;
                foreach (var end in connectorsOf(copy).Where(c => c.ConnectorType == ConnectorType.End))
                {
                    if (partnersOf(end).Count > 0) continue;
                    var was = goes.Where(j => j.Item1.DistanceTo(end.Origin) < 1.0 / 304.8).ToList();
                    if (was.Count > 0) openIds[was.All(j => j.Item2) ? 1 : 0].Add(id);
                }
            }
        }
        if (openIds[0].Count > 0)
            said.Add(openIds[0].Distinct().Count() + " of the copies have open ends (" + openIds[0].Count + "), because the "
                + "fittings between them, or what else they were joined to, were not in the set - " + idList(openIds[0].Distinct()) + ".");
        if (openIds[1].Count > 0)
            said.Add(openIds[1].Distinct().Count() + " of the copies have open ends (" + openIds[1].Count + ") though what they were "
                + "joined to was copied with them - Revit did not join them again: " + idList(openIds[1].Distinct()) + ".");
    }
    catch (Exception ex) { unread = ex.Message; }
    if (unread.Length > 0) said.Add("Whether the copies have open ends could not be read (" + unread + ") - look at them.");
    return said;
};
// ---- A COPY KEEPS ITS SYSTEM: end
findings.AddRange(settleCopies(elements, copySteps, id => id));
