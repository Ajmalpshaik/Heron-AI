// NOT STANDALONE. Assumes `doc`, `elements` and `toleranceMm` are in scope;
// leaves `elements` narrowed to the EXTRAS, plus `findings`, `noPoint` and
// `notCompared`.
//
// READ ONLY. Opens no transaction, needs none, and deletes nothing. The split
// between finding and deleting is deliberate - see the routing table.
//
// MILLIMETRES TO FEET BY ARITHMETIC (D-20).
//
// ONE OF EACH CLUSTER IS KEPT, and the rest are handed on. That is what makes
// the result safe to pass to DELETE_ELEMENTS: acting on every member of a
// cluster removes the real element along with its copy, and the drawing loses a
// diffuser that was supposed to be there. So a cluster of three yields two.
//
// SAME TYPE AND SAME PLACE, BOTH REQUIRED. Two different diffuser types at one
// point is a design clash - a real coordination problem - and putting it in
// this list files it under "things to bulk delete".
//
// AND THE SAME THING (version 2). One type and one middle point are not enough:
// two pipes crossing at their middles share both, and so do a long and a short
// one, two rings of different radius about one centre, and the title blocks of
// two sheets. Version 1 called each of those a duplicate, and a duplicate is
// what somebody deletes next. So the line is compared - both ends, either way
// round, and its shape - with the size, the turn, the flips, the level, host,
// phase, design option, view, line style and system - and for a wall, where its
// body stands and what sits in it. What differs is said in `findings` and left
// out of `elements`; what Revit will not give is in `notCompared` and left out
// too.
//
// A PART OF SOMETHING IS NEVER AN EXTRA. A nested family, or a member of a
// group, an assembly or a stacked wall, is that thing's: deleting it changes
// the thing. It is named in `findings` with what it is part of.
//
// THE ONE KEPT is the one with most to lose - connected ends, then what is
// hosted on it, then tags - and else the oldest, so the answer does not hang
// on the order handed in. Every extra was compared with that one.
//
// WHAT GOES WITH AN ELEMENT is Revit's slowest question here, so it is asked
// only of an extra, or where it decides which one is kept, and of MostAsked
// elements at the most. Past that the oldest of the equally connected is kept,
// and `findings` says which extras were not looked at.
//
// GROUPED ON A ROUNDED CELL, NOT ALL AGAINST ALL. Comparing every element
// with every other is fine for fifty and unusable for five thousand, which is
// the size a whole-floor check actually is. Only what shares a cell of the
// tolerance's size, or the next one, is compared.
//
// AND THE NEIGHBOURING CELLS ARE CHECKED TOO, because rounding alone misses the
// pair this fragment most needs to catch: two elements 1 mm apart that fall
// either side of a cell boundary land in different cells and are reported as
// unique. Twenty-seven cells per element is still one pass.
//
// A CURVE-BASED ELEMENT IS PLACED BY ITS MIDPOINT. Two identical ducts on top
// of each other share a midpoint; two ducts merely meeting end to end do not,
// which is right - they are a run, not a duplicate.
//
// VERSION 2 (2026-12-26, row 5b-2342, issue #2122) - THE MIDDLE OF THE CURVE,
// NOT OF ITS TWO ENDS. Version 1 took the point half-way between the ends: a
// full circle has none, so one stopped the whole check, and the two halves of
// a ring share that point, so they read as duplicates of each other. A full
// circle or ellipse is placed by its centre; a closed curve of another kind
// goes to `noPoint`.
//
// VERSION 3 (2026-12-26, row 5b-2372, issue #2264) - REVIT'S OWN CENTRE LINE IS
// NOTHING TO LOSE. Revit draws one in every pipe, duct and flex, and in their
// fittings, and hands it back as something that goes with the element. Version 2
// counted it, so every extra pipe was said to have "1 hosted or dependent (Center
// Line)" and the warning said nothing. A connected end, a tag and what is hosted
// on the element are named as before. VERSION 4, the same day: the centre lines of
// cable tray, conduit and fabrication parts, which have categories of their own.

// "The same place" ends somewhere: past this every element of a type would be
// asked about every other, and none of the answers would mean a duplicate.
const double MostMm = 500.0;
if (!(toleranceMm <= MostMm))
    throw new InvalidOperationException("toleranceMm " + toleranceMm + " is too wide for \"the same place\", so "
        + "NOTHING was checked. " + MostMm + " mm is the most: 5 finds a copy on top of another, 50 one that was nudged.");
var tolerance = toleranceMm / 304.8;

// How many elements are asked what goes with them when they are deleted. Set so
// thousands of copies cannot hold Revit for minutes; not timed in Revit yet.
const int MostAsked = 1000;

var findings = new List<string>();
var noPoint = new List<ElementId>();
var notCompared = new List<ElementId>();

// ---- RULE BEGIN - numbers only, no Revit in it. tests/test_duplicate_rule.py
// takes these lines out of this file and RUNS them, so keep both marks.

// The centre of a ring and a point its radius away on either side of it. A
// circle is that along its axis, so centre, radius and tilt are all in three
// points; an ellipse is that along each of its two axes.
Func<double[], double, double[][]> acrossCentre = (axis, radius) => new[]
{
    new[] { -axis[0] * radius, -axis[1] * radius, -axis[2] * radius },
    new[] { 0.0, 0.0, 0.0 },
    new[] { axis[0] * radius, axis[1] * radius, axis[2] * radius },
};

// "" when two elements of one type are the same thing, else what tells them
// apart. Item1 is words that must be equal, "level|311"; Item2 is measured from
// the element's own point: `path` the line it is drawn on, `across` what lies
// square to it - each may run either way round - `turn` the way it is turned,
// `facing`, `section`, `box`, `sides` the faces of a wall, `holds` what sits in
// it, each with its type; and `spot`, the point itself. "part of|" is the
// family, group, assembly or stacked wall an element belongs to.
Func<Tuple<string[], Dictionary<string, double[][]>>, Tuple<string[], Dictionary<string, double[][]>>, double, string>
    tellsApart = (one, other, within) =>
{
    if (one.Item1.Length != other.Item1.Length) return "another kind of element";
    for (var f = 0; f < one.Item1.Length; f++)
        if (!one.Item1[f].StartsWith("part of|", StringComparison.Ordinal)
            && !string.Equals(one.Item1[f], other.Item1[f], StringComparison.Ordinal))
            return "another " + one.Item1[f].Split('|')[0];

    Func<Dictionary<string, double[][]>, string, double[][]> rowsOf = (parts, part) =>
    {
        double[][] rows;
        return parts.TryGetValue(part, out rows) ? rows : new double[0][];
    };
    // The same rows in any order, every column of each.
    Func<string, double, bool> anyOrder = (part, by) =>
    {
        var left = rowsOf(other.Item2, part).ToList();
        var here = rowsOf(one.Item2, part);
        if (here.Length != left.Count) return false;
        foreach (var row in here)
        {
            var at = left.FindIndex(r => r.Length == row.Length
                && Math.Sqrt(r.Select((v, k) => (v - row[k]) * (v - row[k])).Sum()) <= by);
            if (at < 0) return false;
            left.RemoveAt(at);
        }
        return true;
    };
    Func<string, bool, double, double, bool> near = (part, backwards, sign, by) =>
    {
        var here = rowsOf(one.Item2, part);
        var there = rowsOf(other.Item2, part);
        if (here.Length != there.Length) return false;
        for (var i = 0; i < here.Length; i++)
        {
            var against = there[backwards ? there.Length - 1 - i : i];
            var sum = 0.0;
            for (var k = 0; k < 3; k++) sum += Math.Pow(here[i][k] - sign * against[k], 2);
            if (Math.Sqrt(sum) > by) return false;
        }
        return true;
    };

    // Drawn the other way, a line runs backwards and what sits on it is turned
    // half round. One point has no other way.
    var sameWay = near("path", false, 1.0, within);
    var otherWay = one.Item2["path"].Length > 1 && near("path", true, 1.0, within);
    if (!sameWay && !otherWay) return "another length, direction or shape";
    if (!near("across", false, 1.0, within) && !near("across", true, 1.0, within))
        return "another shape, or rolled about its own line";
    if (!(sameWay && near("turn", false, 1.0, 0.002)) && !(otherWay && near("turn", false, -1.0, 0.002)))
        return "turned another way";
    if (!near("facing", false, 1.0, 0.002)) return "facing another way";
    if (!near("section", false, 1.0, 0.1 / 304.8)) return "another duct or pipe size";
    // An area has no extent, nor has a room Revit calls redundant: the very
    // same spot settles those.
    if (rowsOf(one.Item2, "box").Length == 0 || rowsOf(other.Item2, "box").Length == 0)
    {
        if (!near("spot", false, 1.0, within)) return "another point, with no extent to compare";
    }
    else if (!near("box", false, 1.0, within)) return "another size";
    if (!anyOrder("sides", within)) return "its body stands elsewhere across its line";
    if (!anyOrder("holds", within)) return "other openings, inserts, panels or mullions";
    // The same thing - but a part of something is that thing's to answer for.
    if (one.Item1.Concat(other.Item1).Any(w => w.StartsWith("part of|", StringComparison.Ordinal)
                                               && w != "part of|nothing")) return "part of another element";
    return "";
};

// The groups, as places in the list: the FIRST of each is the one to keep, and
// every other was compared with that one. EVERY element is asked against every
// later one of its kind within reach, not only against the first of its cell -
// version 1 did that, and a pair beside an unrelated third was missed. The
// cells keep it from asking everything about everything. `worth` is what one
// has to lose, the weightiest first; the higher is kept.
Func<IList<string>, IList<double[]>, double, Func<int, int, string>, Func<int, double[]>, List<List<int>>> grouped =
    (kinds, places, within, compared, worth) =>
{
    // Guarded: a zero tolerance would put every point in one cell.
    var reach = within > 1e-9 ? within : 1e-9;
    Func<int, int, long> cellOf = (i, k) => (long)Math.Floor(places[i][k] / reach);
    var cells = new Dictionary<string, List<int>>();
    for (var i = 0; i < places.Count; i++)
    {
        var at = kinds[i] + "/" + cellOf(i, 0) + "/" + cellOf(i, 1) + "/" + cellOf(i, 2);
        List<int> held;
        if (!cells.TryGetValue(at, out held)) cells[at] = held = new List<int>();
        held.Add(i);
    }

    var alike = new Dictionary<int, List<int>>();
    for (var i = 0; i < places.Count; i++)
        for (long dx = -1; dx <= 1; dx++)
        for (long dy = -1; dy <= 1; dy++)
        for (long dz = -1; dz <= 1; dz++)
        {
            List<int> held;
            if (!cells.TryGetValue(kinds[i] + "/" + (cellOf(i, 0) + dx) + "/" + (cellOf(i, 1) + dy)
                + "/" + (cellOf(i, 2) + dz), out held)) continue;
            foreach (var j in held)
            {
                if (j <= i) continue;
                var sum = 0.0;
                for (var k = 0; k < 3; k++) sum += Math.Pow(places[i][k] - places[j][k], 2);
                if (Math.Sqrt(sum) > reach || compared(i, j).Length > 0) continue;
                if (!alike.ContainsKey(i)) alike[i] = new List<int>();
                if (!alike.ContainsKey(j)) alike[j] = new List<int>();
                alike[i].Add(j);
                alike[j].Add(i);
            }
        }

    var worths = alike.Keys.ToDictionary(i => i, i => worth(i));
    var inOrder = alike.Keys.ToList();
    inOrder.Sort((a, b) =>
    {
        for (var k = 0; k < worths[a].Length; k++)
            if (worths[a][k] != worths[b][k]) return worths[b][k].CompareTo(worths[a][k]);
        return a.CompareTo(b);
    });
    var groups = new List<List<int>>();
    var taken = new HashSet<int>();
    foreach (var kept in inOrder)
    {
        if (taken.Contains(kept)) continue;
        var group = new List<int> { kept };
        group.AddRange(alike[kept].Where(j => !taken.Contains(j)).OrderBy(j => j));
        if (group.Count < 2) continue;
        taken.UnionWith(group);
        groups.Add(group);
    }
    return groups;
};

// Which elements to ask what goes with them. `pairs` are the ones found alike,
// `ends` how many connected ends one has. Of the elements that hang together
// the one with the most ends is kept whatever the answer, so it is not asked
// when no other has as many. Those that hang together are asked all or none -
// half of them asked would keep one for having been asked. Oldest first, and
// `most` elements in all.
Func<IList<int[]>, Func<int, double>, int, HashSet<int>> toAsk = (pairs, ends, most) =>
{
    var next = new Dictionary<int, List<int>>();
    foreach (var pair in pairs)
        foreach (var way in new[] { pair, new[] { pair[1], pair[0] } })
        {
            if (!next.ContainsKey(way[0])) next[way[0]] = new List<int>();
            next[way[0]].Add(way[1]);
        }
    var asked = new HashSet<int>();
    var seen = new HashSet<int>();
    foreach (var first in next.Keys.OrderBy(i => i))
    {
        if (!seen.Add(first)) continue;
        var together = new List<int> { first };
        for (var n = 0; n < together.Count; n++)
            foreach (var other in next[together[n]])
                if (seen.Add(other)) together.Add(other);
        var top = together.Max(i => ends(i));
        var alone = together.Count(i => ends(i) == top) == 1;
        var wanted = together.Where(i => !alone || ends(i) != top).ToList();
        if (asked.Count + wanted.Count <= most) asked.UnionWith(wanted);
    }
    return asked;
};

// The word for the area scheme of an area boundary line. With none it throws,
// and the line is NOT COMPARED: two lines that both say "none" would be alike.
Func<string, string> areaSchemeWord = scheme =>
{
    if (string.IsNullOrEmpty(scheme))
        throw new InvalidOperationException("it is an area boundary line, and Revit does not say of which area scheme");
    return "area scheme|" + scheme;
};

// The category names of what an element really has to lose, of the things
// hosted on it or deleted with it: {category id, category name}. What Revit
// makes itself is left out by its category's ID - the name is written in the
// language that Revit runs in.
Func<IEnumerable<string[]>, HashSet<string>, List<string>> namesToLose = (things, revitsOwn) =>
    things.Where(thing => !revitsOwn.Contains(thing[0])).Select(thing => thing[1]).ToList();

// What to say of the extras before anything is deleted: the ones that have
// something to lose, the ones Revit would not tell of, and the ones past the
// limit - three different answers, so never one count. `lossOf` and `refusedOf`
// hold what is known of each, `ends` its connected ends, `asked` the ones asked
// what goes with them. One whose ends were read before Revit refused the rest
// has those ends to lose, and is not known: it is on both lists.
Func<IList<int>, Func<int, string>, IDictionary<int, string>, IDictionary<int, string>, Func<int, double>, HashSet<int>, int, List<string>>
    lossSaid = (ones, idOf, lossOf, refusedOf, ends, asked, most) =>
{
    var loses = new List<string>();
    var unread = new List<string>();
    var notAsked = new List<string>();
    foreach (var i in ones)
    {
        if (lossOf.ContainsKey(i)) loses.Add(idOf(i) + " (" + lossOf[i] + ")");
        else if (refusedOf.ContainsKey(i) && ends(i) > 0 && ends(i) < double.MaxValue)
            loses.Add(idOf(i) + " (" + ends(i) + " connected end(s), and more Revit would not say)");
        if (refusedOf.ContainsKey(i)) unread.Add(idOf(i) + " (" + refusedOf[i] + ")");
        else if (!asked.Contains(i)) notAsked.Add(idOf(i));
    }
    Func<IList<string>, string> listed = ids => "id " + string.Join("; id ", ids.Take(20).ToArray())
        + (ids.Count > 20 ? "; and " + (ids.Count - 20) + " more" : "");
    var said = new List<string>();
    if (loses.Count > 0)
        said.Add("LOOK AT THESE EXTRAS FIRST, BEFORE ANYTHING IS DELETED - " + loses.Count
            + " of them HAVE THINGS OF THEIR OWN TO LOSE: " + listed(loses));
    if (unread.Count > 0)
        said.Add("LOOK AT THESE TOO - of " + unread.Count + " extra(s) Revit WOULD NOT SAY all that is joined to "
            + "them or hosted on them, so whether they have more to lose is not known: " + listed(unread));
    if (notAsked.Count > 0)
        said.Add("NOT LOOKED AT for " + notAsked.Count + " extra(s): their tags and what else goes with them when they are "
            + "deleted. That is asked of " + most + " elements at the most, and more than that have a copy here. Of these "
            + "the one with the most connected ends or hosted families is kept, else the oldest. Check fewer at a time - "
            + "one category, or one level - to have them looked at: " + listed(notAsked));
    return said;
};
// ---- RULE END

var candidates = new List<Element>();
var kindOf = new List<string>();
var placeOf = new List<double[]>();
var handedIn = new HashSet<ElementId>();
// An id as a number, whatever the release holds it in - only to order by.
Func<ElementId, double> number = id => double.Parse(id.ToString(), System.Globalization.CultureInfo.InvariantCulture);

// Oldest first, so the answer does not hang on the order they came in.
foreach (var element in elements.Where(e => e != null).OrderBy(e => number(e.Id)).ToList())
{
    if (!handedIn.Add(element.Id)) continue;

    XYZ point = null;
    try
    {
        var asPoint = element.Location as LocationPoint;
        if (asPoint != null) point = asPoint.Point;
        else
        {
            var asCurve = element.Location as LocationCurve;
            if (asCurve != null && asCurve.Curve != null)
            {
                var curve = asCurve.Curve;
                if (curve.IsBound) point = curve.Evaluate(0.5, true);
                else if (curve is Arc) point = ((Arc)curve).Center;
                else if (curve is Ellipse) point = ((Ellipse)curve).Center;
            }
        }
    }
    catch (Exception) { point = null; }

    // No location at all - a datum, a floor, a view-owned element. It cannot be
    // in the same PLACE as anything, so it is recorded rather than silently
    // dropped from a count somebody reconciles.
    if (point == null) { noPoint.Add(element.Id); continue; }

    candidates.Add(element);
    // The category beside the type: a room, a space and a line all have no type.
    kindOf.Add(element.GetTypeId() + "|" + (element.Category == null ? "none" : element.Category.Id.ToString()));
    placeOf.Add(new[] { point.X, point.Y, point.Z });
}

// What an element is a part of. Deleting a member of a group or a nested part
// changes the thing it belongs to, and the copy to look at is that thing.
Func<Element, string> partOf = element =>
{
    var owners = new List<string>();
    var nested = element as FamilyInstance;
    if (nested != null && nested.SuperComponent != null) owners.Add("family instance id " + nested.SuperComponent.Id);
    if (element.GroupId != ElementId.InvalidElementId) owners.Add("group id " + element.GroupId);
    if (element.AssemblyInstanceId != ElementId.InvalidElementId)
        owners.Add("assembly id " + element.AssemblyInstanceId);
    var member = element as Wall;
    if (member != null && member.IsStackedWallMember) owners.Add("stacked wall id " + member.StackedWallOwnerId);
    return owners.Count == 0 ? "nothing" : string.Join(", ", owners.ToArray());
};

// WHAT MAKES AN ELEMENT THAT ELEMENT, beside its type and its point. Asked only
// of one with another beside it. Anything Revit will not give throws, and the
// element is then NOT COMPARED - never taken for the same.
Func<int, Tuple<string[], Dictionary<string, double[][]>>> readOne = index =>
{
    var element = candidates[index];
    var at = new XYZ(placeOf[index][0], placeOf[index][1], placeOf[index][2]);
    Func<XYZ, double[]> direction = v => new[] { v.X, v.Y, v.Z };
    Func<XYZ, double[]> fromHere = p => direction(p - at);

    // One view's detail line is not another view's, nor one sheet's title block
    // another's; a wall taken down is not the new one in its place.
    var words = new List<string>
    {
        "view|" + element.OwnerViewId,
        "level|" + element.LevelId,
        "phase|" + element.CreatedPhaseId + "/" + element.DemolishedPhaseId,
        "design option|" + (element.DesignOption == null ? "none" : element.DesignOption.Id.ToString()),
        "part of|" + partOf(element),
    };
    var parts = new Dictionary<string, double[][]>
    {
        { "path", new[] { new[] { 0.0, 0.0, 0.0 } } },
        { "across", new double[0][] }, { "turn", new double[0][] }, { "facing", new double[0][] },
        { "section", new double[0][] },
    };

    // A room or space keeps its phase in a parameter of its own, and an area
    // belongs to a scheme: the room of another phase, or the area of another
    // scheme, stands at the very same point.
    if (element is SpatialElement)
    {
        var roomPhase = element.get_Parameter(BuiltInParameter.ROOM_PHASE);
        words.Add("phase|" + (roomPhase == null ? "none" : roomPhase.AsElementId().ToString()));
        var area = element as Area;
        words.Add("area scheme|" + (area == null ? "none" : area.AreaScheme.Id.ToString()));
    }

    // Two notes, or two tags, may fill one box and say another thing.
    var note = element as TextElement;
    if (note != null) words.Add("text|" + note.Text);
    if (element is IndependentTag || element is SpatialElementTag)
        throw new InvalidOperationException("it is a tag, and what it tags is not compared");

    var alongCurve = element.Location as LocationCurve;
    if (alongCurve != null)
    {
        var curve = alongCurve.Curve;
        words.Add("kind of line|" + curve.GetType().Name + (curve.IsBound ? "" : " closed"));
        if (!curve.IsBound && curve is Arc)
            parts["path"] = acrossCentre(direction(((Arc)curve).Normal), ((Arc)curve).Radius);
        else if (!curve.IsBound)
        {
            var ring = (Ellipse)curve;
            var longFirst = ring.RadiusX >= ring.RadiusY;
            parts["path"] = acrossCentre(direction(longFirst ? ring.XDirection : ring.YDirection),
                Math.Max(ring.RadiusX, ring.RadiusY));
            parts["across"] = acrossCentre(direction(longFirst ? ring.YDirection : ring.XDirection),
                Math.Min(ring.RadiusX, ring.RadiusY));
        }
        else
        {
            // Both ends and points between. Four spans settle a line, an arc
            // and an ellipse; a spline takes eight for each of its points.
            var spans = 4;
            if (curve is NurbSpline) spans = 8 * ((NurbSpline)curve).CtrlPoints.Count;
            else if (curve is HermiteSpline) spans = 8 * ((HermiteSpline)curve).ControlPoints.Count;
            else if (!(curve is Line) && !(curve is Arc) && !(curve is Ellipse))
                throw new InvalidOperationException("its line is a " + curve.GetType().Name);
            parts["path"] = Enumerable.Range(0, spans + 1)
                .Select(s => fromHere(curve.Evaluate((double)s / spans, true))).ToArray();
        }
    }

    var instance = element as Instance;
    if (instance != null)
    {
        var turned = instance.GetTotalTransform();
        parts["turn"] = new[] { direction(turned.BasisX), direction(turned.BasisY) };
        parts["facing"] = new[] { direction(turned.BasisZ) };
    }
    else if (alongCurve == null && !(element is SpatialElement))
    {
        // Revit refuses this for a group and a model text: not compared.
        var angle = ((LocationPoint)element.Location).Rotation;
        parts["turn"] = new[] { new[] { Math.Cos(angle), Math.Sin(angle), 0.0 } };
    }

    var family = element as FamilyInstance;
    if (family != null)
    {
        words.Add("host|" + (family.Host == null ? "none" : family.Host.Id.ToString()));
        words.Add("flip|" + family.HandFlipped + family.FacingFlipped + family.Mirrored);
    }

    // AN AREA BOUNDARY LINE BELONGS TO AN AREA SCHEME, and the plans of two
    // schemes hold lines at the very same place. The scheme is that of the area
    // plan that owns the line, or the one the line itself names; with neither it
    // is not compared. A room or space separation line has no such thing: its
    // level, phase and category are compared like any other's.
    if (element.Category != null && element.Category.Id.Equals(new ElementId(BuiltInCategory.OST_AreaSchemeLines)))
    {
        var ownerPlan = doc.GetElement(element.OwnerViewId) as ViewPlan;
        var scheme = ownerPlan == null ? null : ownerPlan.AreaScheme;
        var named = element.get_Parameter(BuiltInParameter.AREA_SCHEME_ID);
        if (scheme == null && named != null && named.StorageType == StorageType.ElementId)
            scheme = doc.GetElement(named.AsElementId()) as AreaScheme;
        words.Add(areaSchemeWord(scheme == null ? null : scheme.Id.ToString()));
    }

    var drawn = element as CurveElement;
    if (drawn != null) words.Add("line style|" + (drawn.LineStyle == null ? "none" : drawn.LineStyle.Id.ToString()));

    // Type, place in the model from this element's point, for what sits in it.
    Func<ElementId, double[]> held = id =>
    {
        var inside = doc.GetElement(id);
        var room = inside.get_BoundingBox(null);
        if (room == null) throw new InvalidOperationException("Revit gives no extent for id " + id + " in it");
        var middle = fromHere((room.Min + room.Max) / 2.0);
        return new[] { number(inside.GetTypeId()), middle[0], middle[1], middle[2] };
    };

    var wall = element as Wall;
    if (wall != null)
    {
        // A wall of one layer is the same whichever side is its outside.
        var layers = wall.WallType.GetCompoundStructure();
        if (layers == null || layers.LayerCount > 1) parts["facing"] = new[] { direction(wall.Orientation) };

        // Its outline, the same or not, is not in its line and its height.
        if (wall.GetDependentElements(new ElementClassFilter(typeof(Sketch))).Count > 0)
            throw new InvalidOperationException("the profile of the wall, or of something in it, is edited");
        foreach (var attached in new[] { BuiltInParameter.WALL_TOP_IS_ATTACHED, BuiltInParameter.WALL_BOTTOM_IS_ATTACHED }
                 .Select(p => wall.get_Parameter(p)))
            if (attached != null && attached.AsInteger() == 1)
                throw new InvalidOperationException("its top or base is attached, and to what is not compared");

        // Its own only: a door in a wall joined to this one cuts both, and as a
        // "shadow" it would make the plain one look like the one with the door.
        var holds = wall.FindInserts(true, false, true, true).Select(held).ToList();
        if (wall.CurtainGrid != null)
        {
            var grid = wall.CurtainGrid;
            holds.AddRange(grid.GetPanelIds().Concat(grid.GetMullionIds()).Select(held));
            // A line of the grid with no mullion on it, by its middle.
            holds.AddRange(grid.GetUGridLineIds().Concat(grid.GetVGridLineIds()).Select(id =>
                fromHere(((CurtainGridLine)doc.GetElement(id)).FullCurve.Evaluate(0.5, true))));
        }
        parts["holds"] = holds.ToArray();

        // WHERE ITS BODY STANDS. Two leaves side by side can be drawn on one
        // line with another Location Line, or from opposite ends. So the way
        // from the wall's point to each of its two faces, square to the face -
        // joins move the ends of a wall, never that. A curtain or stacked wall
        // gives no such face: there the Location Line itself must agree, and
        // `facing` holds the direction it was drawn in.
        if (layers == null || wall.WallType.Kind != WallKind.Basic)
        {
            var line = wall.get_Parameter(BuiltInParameter.WALL_KEY_REF_PARAM);
            words.Add("location line|" + (line == null ? "none" : line.AsInteger().ToString()));
        }
        else
            parts["sides"] = new[] { ShellLayerType.Exterior, ShellLayerType.Interior }.Select(side =>
            {
                var face = HostObjectUtils.GetSideFaces(wall, side)
                    .Select(r => wall.GetGeometryObjectFromReference(r)).OfType<Face>().FirstOrDefault();
                var flat = face as PlanarFace;
                if (flat != null) return direction(flat.FaceNormal * flat.FaceNormal.DotProduct(flat.Origin - at));
                var round = face == null ? null : face.GetSurface() as CylindricalSurface;
                if (round != null) return new[] { round.Radius, 0.0, 0.0 };
                throw new InvalidOperationException("where the sides of the wall stand would not read");
            }).ToArray();
    }

    var cover = element as InsulationLiningBase;
    if (cover != null) words.Add("host|" + cover.HostElementId);

    var run = element as MEPCurve;
    if (run != null)
    {
        words.Add("level|" + (run.ReferenceLevel == null ? "none" : run.ReferenceLevel.Id.ToString()));
        foreach (var systemParameter in new[] { BuiltInParameter.RBS_DUCT_SYSTEM_TYPE_PARAM,
                                                BuiltInParameter.RBS_PIPING_SYSTEM_TYPE_PARAM })
        {
            var system = run.get_Parameter(systemParameter);
            words.Add("system|" + (system == null ? "none" : system.AsElementId().ToString()));
        }

        var sizes = new[] { BuiltInParameter.RBS_CURVE_WIDTH_PARAM, BuiltInParameter.RBS_CURVE_HEIGHT_PARAM,
            BuiltInParameter.RBS_CURVE_DIAMETER_PARAM, BuiltInParameter.RBS_PIPE_DIAMETER_PARAM,
            BuiltInParameter.RBS_CONDUIT_DIAMETER_PARAM, BuiltInParameter.RBS_CABLETRAY_WIDTH_PARAM,
            BuiltInParameter.RBS_CABLETRAY_HEIGHT_PARAM }
            .Select(p => run.get_Parameter(p)).Select(p => p == null || !p.HasValue ? -1.0 : p.AsDouble()).ToList();
        parts["section"] = sizes.Select(s => new[] { s, 0.0, 0.0 }).ToArray();

        // The way a duct or tray is rolled about its own line - two rolled 45
        // degrees to either side fill the same box.
        Connector end = null;
        if (run.ConnectorManager != null) foreach (Connector each in run.ConnectorManager.Connectors)
            if (each.ConnectorType == ConnectorType.End && each.Shape != ConnectorProfileType.Round
                && (end == null || each.Id < end.Id)) end = each;
        if (end != null) parts["across"] = acrossCentre(direction(end.CoordinateSystem.BasisX), sizes.Max() / 2.0);
    }

    // The room it takes up: a wall's height - its plan follows what it is
    // joined to, and a copy may be joined otherwise - and a family's own size.
    // A room fills the same walls wherever its point stands in them, so its
    // extent is taken as it is in the model; an area may have none.
    var ownView = element.OwnerViewId == ElementId.InvalidElementId ? null : doc.GetElement(element.OwnerViewId) as View;
    var box = element.get_BoundingBox(ownView);
    parts["spot"] = new[] { direction(at) };
    if (box == null && !(element is SpatialElement)) throw new InvalidOperationException("Revit gives no extent for it");
    parts["box"] = box == null ? new double[0][]
        : wall != null
            ? new[] { new[] { 0.0, 0.0, box.Min.Z - at.Z }, new[] { 0.0, 0.0, box.Max.Z - at.Z } }
            : element is SpatialElement
                ? new[] { direction(box.Min), direction(box.Max) }
                : new[] { fromHere(box.Min), fromHere(box.Max) };
    return Tuple.Create(words.ToArray(), parts);
};

var readSoFar = new Dictionary<int, Tuple<string[], Dictionary<string, double[][]>>>();
var whyNotCompared = new List<string>();
Func<int, Tuple<string[], Dictionary<string, double[][]>>> readOnce = index =>
{
    Tuple<string[], Dictionary<string, double[][]>> known;
    if (readSoFar.TryGetValue(index, out known)) return known;
    try { known = readOne(index); }
    catch (Exception ex)
    {
        known = null;
        notCompared.Add(candidates[index].Id);
        whyNotCompared.Add(candidates[index].Id + " (" + ex.Message.Trim() + ")");
    }
    readSoFar[index] = known;
    return known;
};

// THE TOLERANCE IS FOR THE PLACE. The thing itself is the same within 1 mm or
// not at all, so a wide tolerance never makes a short pipe a copy of a long one.
var shapeWithin = Math.Min(Math.Max(tolerance, 0.0), 1.0 / 304.8) + 1e-6;
var samePlaceOnly = 0;
var samePlaceLines = new List<string>();
var partsOnly = 0;
var partLines = new List<string>();

// WHAT AN ELEMENT HAS TO LOSE, asked only of one with a copy: its connected
// ends, what is hosted on it or goes with it when it is deleted, and its tags.
// Its own nested parts, panels and mullions are itself. A face-based family is
// not deleted with its host, so the hosts are read too - once, for all.
var toLose = new Dictionary<int, string>();
// The centre lines Revit draws itself. Each name is in the API of 2020 to 2027.
var revitsOwnLines = new HashSet<string>(new[]
{
    BuiltInCategory.OST_PipeCurvesCenterLine, BuiltInCategory.OST_PipeFittingCenterLine,
    BuiltInCategory.OST_FlexPipeCurvesCenterLine, BuiltInCategory.OST_DuctCurvesCenterLine,
    BuiltInCategory.OST_DuctFittingCenterLine, BuiltInCategory.OST_FlexDuctCurvesCenterLine,
    BuiltInCategory.OST_CableTrayCenterLine, BuiltInCategory.OST_CableTrayFittingCenterLine,
    BuiltInCategory.OST_ConduitCenterLine, BuiltInCategory.OST_ConduitFittingCenterLine,
    BuiltInCategory.OST_FabricationPipeworkCenterLine, BuiltInCategory.OST_FabricationDuctworkCenterLine,
    BuiltInCategory.OST_FabricationContainmentCenterLine,
}.Select(own => new ElementId(own).ToString()));
var wouldNotRead = new Dictionary<int, string>();
var alikePairs = new List<int[]>();
HashSet<int> asking = null;

// Its connected ends - quick, so asked of every one with a copy. When Revit
// refuses, more than any other has, so that one is kept.
Func<int, double> endsOf = null;
{
// The braces keep `endsKnown` out of the reply, as `hostedOn` below (row 5b-2883).
var endsKnown = new Dictionary<int, double>();
endsOf = index =>
{
    double known;
    if (endsKnown.TryGetValue(index, out known)) return known;
    var element = candidates[index];
    try
    {
        ConnectorManager manager = null;
        var asRun = element as MEPCurve;
        var asPart = element as FabricationPart;
        var asFamily = element as FamilyInstance;
        if (asRun != null) manager = asRun.ConnectorManager;
        else if (asPart != null) manager = asPart.ConnectorManager;
        else if (asFamily != null && asFamily.MEPModel != null) manager = asFamily.MEPModel.ConnectorManager;
        if (manager != null)
            foreach (Connector each in manager.Connectors)
                if (each.ConnectorType != ConnectorType.Logical && each.IsConnected) known++;
    }
    catch (Exception ex)
    {
        wouldNotRead[index] = ex.Message.Trim();
        known = double.MaxValue;
    }
    endsKnown[index] = known;
    return known;
};
}
Func<int, double[]> worthOf = null;
{
// The braces keep `hostedOn` out of the reply: it is every host in the model, and
// what stands on it (row 5b-2817). The add-in prints what a card leaves at the top.
Dictionary<ElementId, List<ElementId>> hostedOn = null;
string hostsRefused = null;
worthOf = index =>
{
    var element = candidates[index];
    // Every pair is known by now: `grouped` asks this last.
    if (asking == null) asking = toAsk(alikePairs, endsOf, MostAsked);
    var joined = endsOf(index);
    if (wouldNotRead.ContainsKey(index)) return new[] { joined, 0.0, 0.0 };
    try
    {
        if (hostedOn == null)
        {
            hostedOn = new Dictionary<ElementId, List<ElementId>>();
            try
            {
                foreach (var each in new FilteredElementCollector(doc).OfClass(typeof(FamilyInstance)).Cast<FamilyInstance>())
                {
                    if (each.Host == null) continue;
                    if (!hostedOn.ContainsKey(each.Host.Id)) hostedOn[each.Host.Id] = new List<ElementId>();
                    hostedOn[each.Host.Id].Add(each.Id);
                }
            }
            catch (Exception ex) { hostsRefused = ex.Message; }
        }
        // Refused once is refused for all: half a list would pass for "nothing".
        if (hostsRefused != null) throw new InvalidOperationException(hostsRefused);
        var ids = new HashSet<ElementId>();
        if (asking.Contains(index)) ids.UnionWith(element.GetDependentElements(null));
        if (hostedOn.ContainsKey(element.Id)) ids.UnionWith(hostedOn[element.Id]);
        ids.Remove(element.Id);

        var tags = 0;
        var goesToo = new List<string[]>();
        foreach (var each in ids.Select(id => doc.GetElement(id)))
        {
            if (each == null || each.Category == null || each.Category.CategoryType == CategoryType.Internal
                || each.Category.CategoryType == CategoryType.AnalyticalModel) continue;
            var within = each as FamilyInstance;
            if (each is Panel || each is Mullion || each is CurtainGridLine
                || (within != null && within.SuperComponent != null)) continue;
            if (each is IndependentTag || each is SpatialElementTag) tags++;
            else goesToo.Add(new[] { each.Category.Id.ToString(), each.Category.Name });
        }
        var others = namesToLose(goesToo, revitsOwnLines);

        var says = new List<string>();
        if (joined > 0) says.Add(joined + " connected end(s)");
        if (others.Count > 0)
            says.Add(others.Count + " hosted or dependent (" + string.Join(", ", others.Distinct().Take(4).ToArray()) + ")");
        if (tags > 0) says.Add(tags + " tag(s)");
        if (says.Count > 0) toLose[index] = string.Join(", ", says.ToArray());
        return new double[] { joined, others.Count, tags };
    }
    catch (Exception ex)
    {
        // Before one with as many connected ends, never before one with more.
        wouldNotRead[index] = ex.Message.Trim();
        return new[] { joined, double.MaxValue, 0.0 };
    }
};
}
var clustersFound = grouped(kindOf, placeOf, tolerance, (i, j) =>
{
    var one = readOnce(i);
    var other = readOnce(j);
    if (one == null || other == null) return "not compared";
    var why = tellsApart(one, other, shapeWithin);
    if (why == "part of another element")
    {
        partsOnly++;
        if (partLines.Count < 20)
            partLines.Add(string.Join(" and ", new[] { i, j }.Select(n =>
            {
                var owner = partOf(candidates[n]);
                return candidates[n].Id + (owner == "nothing" ? "" : " (in " + owner + ")");
            }).ToArray()));
    }
    else if (why.Length > 0)
    {
        samePlaceOnly++;
        if (samePlaceLines.Count < 20)
            samePlaceLines.Add(candidates[i].Id + " and " + candidates[j].Id + " (" + why + ")");
    }
    else alikePairs.Add(new[] { i, j });
    return why;
}, worthOf);

var extras = new List<Element>();
var clusters = clustersFound.Count;
var clusterLines = new List<string>();
var extraOnes = clustersFound.SelectMany(cluster => cluster.Skip(1)).ToList();
foreach (var cluster in clustersFound)
{
    var kept = candidates[cluster[0]];
    extras.AddRange(cluster.Skip(1).Select(i => candidates[i]));
    var type = doc.GetElement(kept.GetTypeId());

    clusterLines.Add(string.Format(
        "{0} x{1} at the same point - {2} extra: KEPT id {3}; extra id {4}{5}",
        type == null ? kept.Name : type.Name,
        cluster.Count,
        cluster.Count - 1,
        kept.Id,
        string.Join(", ", cluster.Skip(1).Take(50).Select(i => candidates[i].Id.ToString()).ToArray()),
        cluster.Count > 51 ? " and " + (cluster.Count - 51) + " more" : ""));
}

// What must not be missed stands first: a long reply is cut at its end.
findings.AddRange(lossSaid(extraOnes, i => candidates[i].Id.ToString(), toLose, wouldNotRead, endsOf, asking, MostAsked));
if (partsOnly > 0)
    findings.Add(string.Format("{0} pair(s) are alike, but one or both are PART OF a family, group, assembly or stacked "
        + "wall, so they are not in this list - look at what they are part of: id {1}{2}", partsOnly,
        string.Join("; id ", partLines.ToArray()),
        partsOnly > partLines.Count ? "; and " + (partsOnly - partLines.Count) + " more" : ""));
if (samePlaceOnly > 0)
    findings.Add(string.Format("{0} pair(s) of one type stand at one point and DIFFER, so they are not in this list. One "
        + "that is only turned, mirrored or on another level may still be a copy - look at it: id {1}{2}",
        samePlaceOnly, string.Join("; id ", samePlaceLines.ToArray()),
        samePlaceOnly > samePlaceLines.Count ? "; and " + (samePlaceOnly - samePlaceLines.Count) + " more" : ""));
if (notCompared.Count > 0)
    findings.Add(string.Format("{0} element(s) share a point with another of their type and were NOT COMPARED, so "
        + "they are not in this list - look at them in Revit: id {1}{2}", notCompared.Count,
        string.Join("; id ", whyNotCompared.Take(20).ToArray()),
        notCompared.Count > 20 ? "; and " + (notCompared.Count - 20) + " more" : ""));
if (clusters > 0)
    findings.Add("Their Mark, comments and other typed values were not compared, and a dimension to them may not be "
        + "counted - look before deleting.");

if (clusters > 0)
{
    findings.Add(string.Format(
        "{0} cluster(s), {1} extra element(s). ONE of each cluster is kept and is NOT "
        + "in this list - the one with most to lose or one Revit would not tell of, else the oldest - because deleting "
        + "all of them would remove the real element along with its copy", clusters, extras.Count));
}
findings.AddRange(clusterLines);

elements = extras;
