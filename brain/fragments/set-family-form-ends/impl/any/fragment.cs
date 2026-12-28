// NOT STANDALONE. Assumes `doc`, `uidoc`, `forms`, `start` and `end` are in scope;
// leaves `formReport`, `changed`, `alreadySo`, `notAFamily`, `refused` and `findings`
// behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16) and does not open one.
//
// THE TWO ENDS OF A FORM THAT IS ALREADY THERE (issue #2213) - Extrusion Start and
// Extrusion End, a blend's First End and Second End, a revolve's Start Angle and End
// Angle, as Properties shows them. The form is the same element afterwards, so its
// material, its visibility, its cuts and its joins are the ones it had.
//
// NOT ITS SKETCH. Revit opens a sketch for a program only from 2022 (SketchEditScope),
// and that refuses a family on every release, so Edit Extrusion stays by hand.
//
// AN END THAT SOMETHING HOLDS IS REFUSED BEFORE ANYTHING IS CHANGED: one a family
// parameter drives, one whose face is locked to a plane or carries a labelled
// dimension. Writing past any of them would break the lock or move the plane. A
// revolve's angle has no height to find the face by, so any lock or label on the
// revolve refuses it.
//
// ALL OR NOTHING, READ BACK. After Revit regenerates both ends of every form are read
// again, every reference plane must be where it was, no dimension or lock may be gone,
// and each form must cut, be cut by and be joined to what it was. Anything else fails
// the call. Ids alone do not tell that a void still reaches its solid, so the volume of
// each join and cut is read before and after, and a change is said.
//
// WHERE THE FORM LIES IN THE FAMILY is read from its own box, not from its ends (Group
// UH, Revit 2024, 2026-12-27). A blend that lay at Z 0 to 300 read First End 0 and Second
// End -300, its work plane at the top; Second End 457.2 put it at Z 300 to 757.2 and
// only the numbers were told. So one end that would pass the other is refused before
// anything is changed, the place is told before and after, and an end that was to stay
// and did not fails the call.
// Another form, a nested family or a connector that moved with it is said by
// name, one that is gone fails the call, and what could not be read is said to be so.

var formReport = "";
var changed = 0;
var alreadySo = 0;
var notAFamily = false;
string refused = null;
var findings = new List<string>();

// ---- RUN WITHOUT REVIT: begin (tests/test_family_tools_widened.py compiles the
// text between these markers, as it is, with no Revit type in it.)
// WHERE AN END IS ASKED TO BE: "150", "150 mm", "6 in", "1' 6\"", "0.5 m", an angle
// "90" or "90 deg" - or a step from where it is, "by 50", "by -0.1 mm". `now` is where
// it is, in millimetres or degrees. (the new place, or null; why not.)
Func<string, bool, double, Tuple<double?, string>> endAsked = (text, angle, now) =>
{
    var written = (text ?? "").Trim();
    var step = written.StartsWith("by ", StringComparison.OrdinalIgnoreCase);
    var rest = step ? written.Substring(3).Trim() : written;
    Func<string, Tuple<double?, string>> no = why => Tuple.Create((double?)null, "\"" + written + "\" " + why);
    if (!step && rest.StartsWith("+"))
        return no("could be a place or a step. Write \"" + rest.Substring(1).Trim() + "\" for the place, or \"by "
            + rest.Substring(1).Trim() + "\" to go that much further.");
    var style = System.Globalization.CultureInfo.InvariantCulture;
    var number = @"([+-]?(?:\d+(?:\.\d*)?|\.\d+))";
    double value;
    var plain = System.Text.RegularExpressions.Regex.Match(rest, "^" + number + @"\s*([a-z""'°]*)$",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    var both = System.Text.RegularExpressions.Regex.Match(rest, @"^(-?)(\d+)\s*'\s*-?\s*(\d+(?:\.\d+)?)\s*""$");
    if (angle)
    {
        var unit = plain.Success ? plain.Groups[2].Value.ToLowerInvariant() : "?";
        if (unit != "" && unit != "°" && unit != "deg" && unit != "degree" && unit != "degrees")
            return no("is not an angle in degrees - \"90\", or \"by 15\".");
        value = double.Parse(plain.Groups[1].Value, style);
    }
    else if (both.Success)
        value = (both.Groups[1].Value == "-" ? -1 : 1)
            * (double.Parse(both.Groups[2].Value, style) * 304.8 + double.Parse(both.Groups[3].Value, style) * 25.4);
    else
    {
        var units = new Dictionary<string, double> { { "", 1 }, { "mm", 1 }, { "cm", 10 }, { "m", 1000 }, { "in", 25.4 },
            { "\"", 25.4 }, { "ft", 304.8 }, { "'", 304.8 } };
        var unit = plain.Success ? plain.Groups[2].Value.ToLowerInvariant() : "?";
        if (!units.ContainsKey(unit))
            return no("is not a length - \"150\" is millimetres; \"6 in\" and \"1' 6\"\" are read too, and \"by 50\" is a step.");
        value = double.Parse(plain.Groups[1].Value, style) * units[unit];
    }
    return Tuple.Create((double?)(step ? now + value : value), (string)null);
};
// A NUMBER TYPED IN ANOTHER UNIT: 0.15 meant as metres, on a form 100 mm deep. Only a
// number with no unit after it is doubted, and only when the form would be a hundred
// times deeper or thinner than it is - so a real 0.5 mm sheet is made by writing "0.5 mm".
Func<string, double, double, string> unitDoubted = (text, was, now) =>
{
    var bare = System.Text.RegularExpressions.Regex.IsMatch((text ?? "").Trim(), @"^(by\s+)?[+-]?[\d.]+$",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    if (!bare || was <= 0 || now <= 0 || (now < was * 100 && now > was / 100)) return null;
    Func<double, string> three = v => Math.Round(v, 3).ToString(System.Globalization.CultureInfo.InvariantCulture);
    return "would make it " + three(now) + " mm deep, where it is " + three(was) + " mm now. A number alone is "
        + "millimetres. If that is what you mean, write the unit too: \"" + text.Trim() + " mm\".";
};
// WHICH END IS WRITTEN FIRST. Two ends on one place are no form at all, and an end that
// passes the other turns it inside out for a moment, so the one that keeps the form its
// own way round goes first.
Func<double, double, double, bool> startFirst = (oldStart, oldEnd, newStart) =>
    Math.Abs(oldEnd - newStart) > 1e-6 && Math.Sign(oldEnd - newStart) == Math.Sign(oldEnd - oldStart);
// WHETHER THE FORM STAYED WHERE IT WAS. `before` and `after` are where it lies along
// its own direction, low then high; `was` and `now` its two ends, from its work plane
// and counted the same way round. The work plane is found from each, and must be the
// same one. Null when it cannot be told: no place read, or a place that is not as long
// as the two ends are apart.
Func<double[], double[], double[], double[], double, bool?> stoodStill = (before, was, after, now, near) =>
{
    if (before == null || after == null) return null;
    if (Math.Abs(before[1] - before[0] - Math.Abs(was[1] - was[0])) > near) return null;
    return Math.Abs(after[1] - after[0] - Math.Abs(now[1] - now[0])) <= near
        && Math.Abs((after[0] - now.Min()) - (before[0] - was.Min())) <= near;
};
// THE OUTERMOST OF WHAT A THING IS IN, by id; `above` gives the ids one is in. A
// combination may name itself among its own (Group UH, UH21, Revit 2024, 2026-12-27: none
// ever came out), so itself is passed over. Where every one is in another, going round,
// the last found are taken.
Func<string, Func<string, List<string>>, List<string>> outermost = (start, above) =>
{
    var seen = new HashSet<string> { start };
    var look = new Queue<string>();
    look.Enqueue(start);
    var top = new List<string>();
    var round = new List<string>();
    while (look.Count > 0)
    {
        var one = look.Dequeue();
        var over = above(one).Where(id => id != one).ToList();
        if (one != start && over.Count == 0) top.Add(one);
        else if (one != start && over.All(id => seen.Contains(id))) round.Add(one);
        foreach (var id in over)
            if (seen.Add(id)) look.Enqueue(id);
    }
    return top.Count > 0 ? top : round;
};
// THE VOLUMES OF THE JOINS AND CUTS, each a name with its cubic millimetres before and
// after, null where Revit gave none: how the sentence on them ends, what changed, and
// what was not read. A volume that is not read is never called the same.
Func<List<Tuple<string, double?, double?>>, Tuple<string, string, List<string>>> volumesSaid = rows =>
{
    Func<double, string> round = v => Math.Round(v, 1).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
    var unread = rows.Where(r => !r.Item2.HasValue || !r.Item3.HasValue).ToList();
    var other = rows.Except(unread).Where(r => Math.Abs(r.Item3.Value - r.Item2.Value)
        > 1e-9 * Math.Max(Math.Abs(r.Item2.Value), Math.Abs(r.Item3.Value))).ToList();
    return Tuple.Create(
        rows.Count == 0 ? "" : other.Count > 0 ? "; they are joined to the same forms, and what that leaves has changed"
            : unread.Count > 0 ? "; they are joined to the same forms, and what that leaves was not read"
            : "; they are joined to the same forms, and what that leaves has the same volume",
        other.Count == 0 ? "" : "THE VOLUME CHANGED of " + string.Join(", ", other.Select(r => r.Item1 + ": " + round(r.Item2.Value)
            + " -> " + round(r.Item3.Value) + " mm³")) + ". A void that no longer reaches its solid stays joined to it all the "
            + "same, so look that each cut is still there.",
        unread.Select(r => "the volume of " + r.Item1).ToList());
};
// ---- RUN WITHOUT REVIT: end

{
    var invariant = System.Globalization.CultureInfo.InvariantCulture;
    var problems = new List<string>();
    var startText = (start ?? "").Trim();
    var endText = (end ?? "").Trim();
    // Feet in a millimetre, and radians in a degree.
    var perMillimetre = 1 / 304.8;
    var perDegree = Math.PI / 180;
    var exactly = 0.01 * perMillimetre;
    Func<ElementId, string> idOf = id => id == null ? "" : id.ToString();

    // One form: what it is, its two ends as Properties calls them, their built-in
    // parameters, whether they are angles, and reading and writing each.
    Func<GenericForm, Tuple<string, string, string, BuiltInParameter, BuiltInParameter, bool>> kindOf = f =>
        f is Extrusion ? Tuple.Create("extrusion", "Extrusion Start", "Extrusion End",
            BuiltInParameter.EXTRUSION_START_PARAM, BuiltInParameter.EXTRUSION_END_PARAM, false)
        : f is Blend ? Tuple.Create("blend", "First End", "Second End",
            BuiltInParameter.BLEND_START_PARAM, BuiltInParameter.BLEND_END_PARAM, false)
        : f is Revolution ? Tuple.Create("revolve", "Start Angle", "End Angle",
            BuiltInParameter.REVOLUTION_START_ANGLE, BuiltInParameter.REVOLUTION_END_ANGLE, true)
        : null;
    Func<GenericForm, bool, double> read = (f, first) =>
        f is Extrusion ? (first ? ((Extrusion)f).StartOffset : ((Extrusion)f).EndOffset)
        : f is Blend ? (first ? ((Blend)f).BottomOffset : ((Blend)f).TopOffset)
        : (first ? ((Revolution)f).StartAngle : ((Revolution)f).EndAngle);
    Action<GenericForm, bool, double> write = (f, first, value) =>
    {
        if (f is Extrusion) { if (first) ((Extrusion)f).StartOffset = value; else ((Extrusion)f).EndOffset = value; }
        else if (f is Blend) { if (first) ((Blend)f).BottomOffset = value; else ((Blend)f).TopOffset = value; }
        else if (first) ((Revolution)f).StartAngle = value;
        else ((Revolution)f).EndAngle = value;
    };
    Func<double, bool, string> say = (value, angle) => angle
        ? Math.Round(value / perDegree, 3).ToString(invariant) + " degrees"
        : Math.Round(value / perMillimetre, 2).ToString(invariant) + " mm";
    Func<Element, string> label = e => "\"" + (e.Name ?? "") + "\" (id " + idOf(e.Id) + ")";
    Func<GenericForm, Sketch> sketchOf = f => f is Extrusion ? ((Extrusion)f).Sketch : f is Blend ? ((Blend)f).BottomSketch : null;

    // WHAT A FORM CUTS, IS CUT BY AND IS JOINED TO, as one line to compare. Null when
    // Revit would not say, which is told and never taken for "the same".
    Func<GenericForm, string> joinedTo = f =>
    {
        var parts = new List<string>();
        try
        {
            foreach (GeomCombination one in f.Combinations)
                parts.Add("combination " + idOf(one.Id) + ":" + string.Join(",", one.AllMembers.Cast<Element>()
                    .Select(m => idOf(m.Id)).OrderBy(x => x, StringComparer.Ordinal)));
            // Cuts made with Cut Geometry, which a form may not take part in at all.
            if (SolidSolidCutUtils.IsAllowedForSolidCut(f))
            {
                parts.AddRange(SolidSolidCutUtils.GetCuttingSolids(f).Select(i => "cut by " + idOf(i)));
                parts.AddRange(SolidSolidCutUtils.GetSolidsBeingCut(f).Select(i => "cuts " + idOf(i)));
            }
        }
        catch (Exception) { return null; }
        return string.Join("; ", parts.OrderBy(x => x, StringComparer.Ordinal));
    };
    // THE JOINS AND CUTS A FORM IS IN, outermost: Revit keeps the bodies there and gives
    // a member none of its own. What Cut Geometry took is compared by id only. Null when
    // Revit would not say, or names a join and none comes out as the outermost.
    Func<GenericForm, List<GeomCombination>> joinsOf = f =>
    {
        var found = new Dictionary<string, CombinableElement> { { idOf(f.Id), f } };
        try
        {
            var whole = outermost(idOf(f.Id), id =>
            {
                var over = new List<string>();
                foreach (GeomCombination up in found[id].Combinations)
                {
                    found[idOf(up.Id)] = up;
                    over.Add(idOf(up.Id));
                }
                return over;
            }).Select(id => found[id]).OfType<GeomCombination>().ToList();
            return whole.Count == 0 && !f.Combinations.IsEmpty ? null : whole;
        }
        catch (Exception) { return null; }
    };
    // Its cubic millimetres, or null when Revit gives it no body.
    Func<ElementId, double?> volumeOf = id =>
    {
        try
        {
            var geometry = doc.GetElement(id).get_Geometry(new Options());
            var total = geometry == null ? 0.0 : geometry.OfType<Solid>().Where(s => s.Volume > 0).Sum(s => s.Volume);
            return total > 0 ? (double?)(total * 304.8 * 304.8 * 304.8) : null;
        }
        catch (Exception) { return null; }
    };
    // THE DIRECTION A FORM RUNS IN, off its work plane, turned to the family's own axis
    // where it lies along one: (the axis's letter, or none; the direction; 1 or -1 as the
    // ends are counted along it or against it). Null for a revolve.
    Func<GenericForm, Tuple<string, XYZ, int>> runsAlong = f =>
    {
        var sketch = sketchOf(f);
        if (sketch == null || sketch.SketchPlane == null) return null;
        var n = sketch.SketchPlane.GetPlane().Normal.Normalize();
        var parts = new[] { n.X, n.Y, n.Z };
        var axis = Enumerable.Range(0, 3).OrderByDescending(i => Math.Abs(parts[i])).First();
        var side = parts[axis] < 0 ? -1 : 1;
        return Tuple.Create(Math.Abs(parts[axis]) > 0.999999 ? "XYZ".Substring(axis, 1) : "", n * side, side);
    };
    // WHERE IT LIES THAT WAY, low then high: from Revit's box when it runs along an axis,
    // from its own edges when it does not. Null when Revit gives neither.
    Func<GenericForm, Tuple<string, XYZ, int>, double[]> liesAt = (f, way) =>
    {
        if (way == null) return null;
        try
        {
            var points = new List<XYZ>();
            if (way.Item1.Length > 0)
            {
                var box = f.get_BoundingBox(null);
                if (box != null) points.AddRange(new[] { box.Transform.OfPoint(box.Min), box.Transform.OfPoint(box.Max) });
            }
            else
            {
                var geometry = f.get_Geometry(new Options());
                if (geometry != null)
                    points.AddRange(geometry.OfType<Solid>().SelectMany(s => s.Edges.Cast<Edge>()).SelectMany(e => e.Tessellate()));
            }
            var heights = points.Select(p => p.DotProduct(way.Item2)).ToList();
            return heights.Count == 0 ? null : new[] { heights.Min(), heights.Max() };
        }
        catch (Exception) { return null; }
    };
    Func<Tuple<string, XYZ, int>, double[], string> saidAt = (way, place) => (way.Item1.Length > 0 ? way.Item1
        : "along its own direction, from the family's origin,") + " " + say(place[0], false).Replace(" mm", "") + " to " + say(place[1], false);
    Func<List<Dimension>> dimensions = () =>
        new FilteredElementCollector(doc).OfClass(typeof(Dimension)).Cast<Dimension>().ToList();

    // What Revit would not say, told in the answer and never taken for "the same".
    var notRead = new List<string>();
    // WHAT HOLDS AN END: a lock on the face there, or a dimension labelled on it. A
    // face Revit gives no geometry for is left to the read-back. A REVOLVE's faces turn
    // with its angle, and none has a height to know it by, so a lock or a label on any
    // of them holds both its angles.
    Func<GenericForm, bool, string> heldBy = (f, first) =>
    {
        var turns = f is Revolution;
        var sketch = sketchOf(f);
        if (sketch == null && !turns) return null;
        var plane = turns ? null : sketch.SketchPlane.GetPlane();
        var place = read(f, first);
        foreach (var d in dimensions())
        {
            try
            {
                FamilyParameter labelled = null;
                try { labelled = d.FamilyLabel; } catch (Exception) { }
                var locked = false;
                try { locked = d.IsLocked; } catch (Exception) { }
                if (!locked && labelled == null) continue;
                var ends = d.References.Cast<Reference>().ToList();
                foreach (var mine in ends.Where(r => r.ElementId == f.Id))
                {
                    var face = turns ? null : f.GetGeometryObjectFromReference(mine) as PlanarFace;
                    if (!turns && (face == null || Math.Abs(Math.Abs(face.FaceNormal.DotProduct(plane.Normal)) - 1) > 1e-6
                        || Math.Abs((face.Origin - plane.Origin).DotProduct(plane.Normal) - place) > exactly)) continue;
                    var to = string.Join(" and ", ends.Where(r => r.ElementId != f.Id).Select(r => doc.GetElement(r.ElementId))
                        .Where(e => e != null).Select(e => "\"" + e.Name + "\"").Distinct());
                    return labelled != null ? "a dimension labelled \"" + labelled.Definition.Name + "\""
                        : "a lock" + (to.Length == 0 ? " (dimension " + idOf(d.Id) + ")" : " to " + to);
                }
            }
            catch (Exception) { notRead.Add("what the locked or labelled dimension " + idOf(d.Id) + " holds"); }
        }
        return null;
    };

    // Each form with where its two ends go: (form, start, end) in Revit's own units.
    var jobs = new List<Tuple<GenericForm, double, double>>();

    if (!doc.IsFamilyDocument)
    {
        notAFamily = true;
        refused = "The document in front is a project, not a family open in the Family Editor. A form's ends are "
            + "changed inside the family - open it first.";
    }
    else
    {
        var named = new List<Element>();
        var said = (forms ?? "").Trim();
        if (string.Equals(said, "selected", StringComparison.OrdinalIgnoreCase)
            || string.Equals(said, "selection", StringComparison.OrdinalIgnoreCase))
        {
            if (uidoc == null || uidoc.Document == null || !uidoc.Document.Equals(doc))
                problems.Add("\"selected\" means what is selected in this family's window, and this family is not the "
                    + "window in front. Bring it to the front, or name the forms by their ids.");
            else named.AddRange(uidoc.Selection.GetElementIds().Select(i => doc.GetElement(i)).Where(e => e != null));
        }
        else
        {
            // A typed number is compared as text, so the 64-bit ids of 2024 do not matter here.
            var all = new FilteredElementCollector(doc).WhereElementIsNotElementType().ToList();
            foreach (var part in said.Split(',', ';').Select(p => p.Trim()).Where(p => p.Length > 0).Distinct())
            {
                var element = all.FirstOrDefault(e => idOf(e.Id) == part || e.UniqueId == part);
                if (element == null)
                    problems.Add("No element in this family has the id \"" + part + "\" - REPORT_FAMILY_FORMS lists the forms "
                        + "with theirs.");
                else named.Add(element);
            }
        }
        if (problems.Count == 0 && named.Count == 0)
            problems.Add("No form was named. Give its id, several with commas between, or select it and say \"selected\".");
        if (startText.Length == 0 && endText.Length == 0)
            problems.Add("Neither a start nor an end was given, so there is nothing to change.");

        foreach (var element in named.GroupBy(e => e.Id).Select(g => g.First()))
        {
            var form = element as GenericForm;
            var kind = form == null ? null : kindOf(form);
            if (kind == null)
            {
                problems.Add(label(element) + (element is Sweep || element is SweptBlend
                        ? " is a " + (element is Sweep ? "sweep" : "swept blend") + ": it is as long as its path, and Revit "
                            + "gives no start or end to set. Change its path by hand in the Family Editor."
                    : element is FreeFormElement ? " is a free-form shape with no sketch, so it has no start or end."
                    : element is FamilyInstance ? " is a nested family. Its size is set in its own parameters."
                    : " is not an extrusion, a blend or a revolve."));
                continue;
            }
            if (element.GroupId != null && element.GroupId != ElementId.InvalidElementId)
            {
                problems.Add(label(element) + " is in a group or an array. Edit the group by hand, or ungroup it first - "
                    + "changed alone it would not match its copies.");
                continue;
            }
            var angle = kind.Item6;
            var unit = angle ? perDegree : perMillimetre;
            var places = new[] { read(form, true), read(form, false) };
            var bad = false;
            for (var i = 0; i < 2; i++)
            {
                var text = i == 0 ? startText : endText;
                if (text.Length == 0) continue;
                var name = i == 0 ? kind.Item2 : kind.Item3;
                var went = endAsked(text, angle, places[i] / unit);
                if (!went.Item1.HasValue)
                {
                    problems.Add(name + ": " + went.Item2);
                    bad = true;
                    continue;
                }
                var asked = went.Item1.Value * unit;
                if (Math.Abs(asked - places[i]) <= (angle ? 1e-9 : 1e-7)) continue;
                var own = form.get_Parameter(i == 0 ? kind.Item4 : kind.Item5);
                FamilyParameter driver = null;
                try { driver = own == null ? null : doc.FamilyManager.GetAssociatedFamilyParameter(own); }
                catch (Exception ex)
                {
                    problems.Add("Whether a family parameter drives " + label(form) + "'s " + name + " could not be read, so it "
                        + "was left alone: " + ex.Message);
                    bad = true;
                    continue;
                }
                var holds = driver != null ? null : heldBy(form, i == 0);
                if (driver != null)
                    problems.Add(label(form) + "'s " + name + " is driven by the family parameter \"" + driver.Definition.Name
                        + "\", now " + say(places[i], angle) + ". Change that parameter with SET_FAMILY_TYPE_VALUES, or unlink "
                        + "it first with LINK_FAMILY_PARAMETER, forms = its id, links = \"" + name + "=none\".");
                else if (holds != null && form is Revolution)
                    problems.Add(label(form) + "'s " + name + ", " + say(places[i], angle) + ", was left alone: " + holds
                        + " is on a face of this revolve, and which face was not read. Change what holds it - or, where it holds "
                        + "another face, unlock it by hand, change the angle and lock it again.");
                else if (holds != null)
                    problems.Add(label(form) + "'s " + name + " is held by " + holds + ", at " + say(places[i], angle)
                        + ". Move what holds it and the form follows; changed here, the lock would be lost or the plane "
                        + "moved.");
                else if (own != null && own.IsReadOnly)
                    problems.Add(label(form) + "'s " + name + " is read-only in Revit just now.");
                if (driver != null || holds != null || (own != null && own.IsReadOnly)) bad = true;
                places[i] = asked;
            }
            if (bad) continue;
            var long_ = Math.Abs(places[1] - places[0]);
            var doubted = angle ? null : new[] { startText, endText }.Where(t => t.Length > 0)
                .Select(t => unitDoubted(t, Math.Abs(read(form, false) - read(form, true)) / unit, long_ / unit))
                .FirstOrDefault(w => w != null);
            if (doubted != null)
            {
                problems.Add("On " + label(form) + " that " + doubted);
                continue;
            }
            // ONE END ASKED FOR, AND IT PASSES THE OTHER: the form would lie on the other
            // side of the end that stays. Both ends typed say that it is meant.
            var had = new[] { read(form, true), read(form, false) };
            var turnsOver = (startText.Length == 0 || endText.Length == 0) && long_ >= (angle ? perDegree * 0.01 : exactly)
                && Math.Sign(places[1] - places[0]) != Math.Sign(had[1] - had[0]);
            if (turnsOver)
            {
                var stays = startText.Length == 0 ? 0 : 1;
                var way = angle ? null : runsAlong(form);
                var lies = liesAt(form, way);
                var names = new[] { kind.Item2, kind.Item3 };
                problems.Add(label(form) + " runs from " + kind.Item2 + " " + say(had[0], angle) + " to " + kind.Item3 + " "
                    + say(had[1], angle) + (lies == null ? "" : ", and lies at " + saidAt(way, lies) + " in the family") + ". "
                    + names[1 - stays] + " " + say(places[1 - stays], angle) + " passes " + names[stays] + ", so the form would turn "
                    + "over to the other side of it. If that is meant, give both ends: start \"" + say(places[0], angle) + "\", end \""
                    + say(places[1], angle) + "\". To keep it on the side it is on, give " + names[1 - stays] + " a value "
                    + (had[1 - stays] < had[stays] ? "below " : "above ") + say(had[stays], angle) + ".");
                continue;
            }
            if (long_ < (angle ? perDegree * 0.01 : exactly))
                problems.Add(label(form) + " would start and end at " + say(places[0], angle) + ", which is no form at all.");
            else if (angle && long_ > 2 * Math.PI + 1e-9)
                problems.Add(label(form) + " would turn " + say(long_, true) + " - a revolve goes once round, 360 degrees, at most.");
            else jobs.Add(Tuple.Create(form, places[0], places[1]));
        }
        if (problems.Count > 0) refused = "Nothing was changed. " + string.Join(" ", problems.Distinct());
    }

    if (refused == null)
    {
        // BEFORE: what must be the same afterwards.
        Func<Dictionary<ElementId, Tuple<string, XYZ, XYZ>>> planesNow = () =>
            new FilteredElementCollector(doc).OfClass(typeof(ReferencePlane)).Cast<ReferencePlane>()
                .ToDictionary(p => p.Id, p => Tuple.Create(p.Name, p.GetPlane().Origin, p.GetPlane().Normal));
        // THE NEIGHBOURS: every other form, every nested family and every connector, with
        // where it is - or no place, when Revit gives none.
        Func<Dictionary<ElementId, Tuple<string, XYZ, XYZ>>> othersNow = () =>
        {
            var places = new Dictionary<ElementId, Tuple<string, XYZ, XYZ>>();
            foreach (var kind in new[] { typeof(GenericForm), typeof(FamilyInstance), typeof(ConnectorElement) })
                foreach (var e in new FilteredElementCollector(doc).OfClass(kind).Where(e => !jobs.Any(j => j.Item1.Id == e.Id)))
                {
                    XYZ low = null, high = null;
                    try
                    {
                        var connector = e as ConnectorElement;
                        var box = connector == null ? e.get_BoundingBox(null) : null;
                        low = connector != null ? connector.Origin : box == null ? null : box.Min;
                        high = connector != null ? connector.Origin : box == null ? null : box.Max;
                    }
                    catch (Exception) { low = null; }
                    places[e.Id] = Tuple.Create((e is FamilyInstance ? "nested family " : e is ConnectorElement ? "connector " : "")
                        + label(e), low, high);
                }
            return places;
        };
        var planesBefore = planesNow();
        var othersBefore = othersNow();
        var dimensionsBefore = dimensions().Select(d => d.Id).ToList();
        var joinedBefore = jobs.ToDictionary(j => j.Item1.Id, j => joinedTo(j.Item1));
        var was = jobs.ToDictionary(j => j.Item1.Id, j => Tuple.Create(read(j.Item1, true), read(j.Item1, false)));
        var ways = jobs.ToDictionary(j => j.Item1.Id, j => runsAlong(j.Item1));
        var layAt = jobs.ToDictionary(j => j.Item1.Id, j => liesAt(j.Item1, ways[j.Item1.Id]));
        var inJoins = jobs.Select(j => Tuple.Create(j.Item1, joinsOf(j.Item1))).ToList();
        notRead.AddRange(inJoins.Where(j => j.Item2 == null).Select(j => "the volume of what " + label(j.Item1) + " cuts or is joined to"));
        var joins = inJoins.Where(j => j.Item2 != null).SelectMany(j => j.Item2).Select(c => c.Id).Distinct().ToList();
        var volumesBefore = joins.ToDictionary(id => id, id => volumeOf(id));
        Action<string> fail = what =>
        {
            throw new InvalidOperationException(what + " The call failed, and Heron rolls the whole call back.");
        };

        foreach (var job in jobs)
        {
            var old = was[job.Item1.Id];
            var order = startFirst(old.Item1, old.Item2, job.Item2) ? new[] { true, false } : new[] { false, true };
            foreach (var first in order)
            {
                var to = first ? job.Item2 : job.Item3;
                if (Math.Abs(to - (first ? old.Item1 : old.Item2)) <= 1e-9) continue;
                try { write(job.Item1, first, to); }
                catch (Exception ex)
                {
                    var kind = kindOf(job.Item1);
                    fail("Revit would not set the " + (first ? kind.Item2 : kind.Item3) + " of " + label(job.Item1) + " to "
                        + say(to, kind.Item6) + ": " + ex.Message);
                }
            }
        }
        doc.Regenerate();

        // READ BACK.
        var lines = new List<string>();
        var tiesUnread = false;
        foreach (var job in jobs)
        {
            var form = job.Item1;
            var kind = kindOf(form);
            var old = was[form.Id];
            if (!form.IsValidObject) fail("A form is no longer in the family.");
            var now = Tuple.Create(read(form, true), read(form, false));
            var near = kind.Item6 ? 1e-7 : 1e-6;
            if (Math.Abs(now.Item1 - job.Item2) > near || Math.Abs(now.Item2 - job.Item3) > near)
                fail(label(form) + " reads " + say(now.Item1, kind.Item6) + " to " + say(now.Item2, kind.Item6) + ", not "
                    + say(job.Item2, kind.Item6) + " to " + say(job.Item3, kind.Item6) + ".");
            var joinedNow = joinedTo(form);
            if (joinedNow == null || joinedBefore[form.Id] == null)
            {
                tiesUnread = true;
                notRead.Add("what " + label(form) + " cuts and is joined to");
            }
            else if (joinedNow != joinedBefore[form.Id])
                fail(label(form) + " no longer cuts, is cut by or is joined to the forms it was.");
            else if (joinedNow.Contains("cut by ") || joinedNow.Contains("cuts "))
                notRead.Add("how much Cut Geometry takes between " + label(form) + " and what it is tied to (compared by id only)");
            // AND WHERE IT LIES IN THE FAMILY, which its two ends do not tell.
            var way = ways[form.Id];
            var place = "";
            if (way != null)
            {
                var liesNow = liesAt(form, way);
                var before = layAt[form.Id];
                var still = stoodStill(before, new[] { old.Item1 * way.Item3, old.Item2 * way.Item3 }, liesNow,
                    new[] { now.Item1 * way.Item3, now.Item2 * way.Item3 }, exactly);
                place = before == null || liesNow == null ? "" : ", in the family " + saidAt(way, before) + " -> " + saidAt(way, liesNow);
                if (still == null) notRead.Add("whether " + label(form) + " stayed where it was in the family");
                else if (!still.Value)
                    fail(label(form) + " lay at " + saidAt(way, before) + " and lies at " + saidAt(way, liesNow) + " after it, so more "
                        + "than the end asked for has moved.");
            }
            var same = Math.Abs(now.Item1 - old.Item1) <= 1e-9 && Math.Abs(now.Item2 - old.Item2) <= 1e-9;
            if (same) alreadySo++;
            else changed++;
            lines.Add(kind.Item1 + " " + label(form) + ": " + kind.Item2 + " " + (Math.Abs(now.Item1 - old.Item1) <= 1e-9 ? "stays "
                    : say(old.Item1, kind.Item6) + " -> ") + say(now.Item1, kind.Item6) + ", " + kind.Item3 + " "
                + (Math.Abs(now.Item2 - old.Item2) <= 1e-9 ? "stays " : say(old.Item2, kind.Item6) + " -> ") + say(now.Item2, kind.Item6)
                + ", " + say(Math.Abs(now.Item2 - now.Item1), kind.Item6) + (kind.Item6 ? " round" : " deep") + place);
        }
        var volumes = volumesSaid(joins.Select(id => Tuple.Create("the join or cut (id " + idOf(id) + ")", volumesBefore[id], volumeOf(id))).ToList());
        var planesAfter = planesNow();
        foreach (var p in planesBefore)
            if (!planesAfter.ContainsKey(p.Key)
                || Math.Abs((planesAfter[p.Key].Item2 - p.Value.Item2).DotProduct(p.Value.Item3)) > exactly
                || !planesAfter[p.Key].Item3.IsAlmostEqualTo(p.Value.Item3))
                fail("The reference plane \"" + p.Value.Item1 + "\" moved with the form, so something ties the two together. "
                    + "Move the plane, and the form follows.");
        var left = new HashSet<ElementId>(dimensions().Select(d => d.Id));
        var gone = dimensionsBefore.Count(d => !left.Contains(d));
        if (gone > 0) fail("Revit took away " + gone + " dimension(s) or lock(s) to make the change.");
        var othersAfter = othersNow();
        var lost = othersBefore.Where(o => !othersAfter.ContainsKey(o.Key)).Select(o => o.Value.Item1).ToList();
        if (lost.Count > 0) fail("Revit took away " + string.Join(", ", lost) + " to make the change.");
        // No place before or after is not "unmoved": it is said as not read.
        var unplaced = othersBefore.Where(o => o.Value.Item2 == null || othersAfter[o.Key].Item2 == null).ToList();
        notRead.AddRange(unplaced.Select(o => "where " + o.Value.Item1 + " is"));
        var moved = othersBefore.Except(unplaced)
            .Where(o => othersAfter[o.Key].Item2.DistanceTo(o.Value.Item2) > exactly
                || othersAfter[o.Key].Item3.DistanceTo(o.Value.Item3) > exactly).Select(o => o.Value.Item1).ToList();

        formReport = string.Join("  ||  ", lines);
        findings.Add(changed + " form(s) changed" + (alreadySo > 0 ? ", " + alreadySo + " already so" : "") + ". " + formReport + ".");
        if (changed > 0)
        {
            // VERSION 2 (row 5b-2596): one type was read, so one type is spoken for.
            var typeNow = "";
            var types = 0;
            try
            {
                types = doc.FamilyManager.Types.Size;
                typeNow = doc.FamilyManager.CurrentType == null ? "" : doc.FamilyManager.CurrentType.Name ?? "";
            }
            catch (Exception) { }
            findings.Add("Read back in the type that is current" + (typeNow.Trim().Length > 0 ? ", \"" + typeNow + "\"" : "")
                + (types > 1 ? "; the family's other " + (types - 1) + " type(s) were not looked at" : "")
                + ". The forms kept their ids and locks, and no reference "
                + "plane moved" + (tiesUnread ? "" : volumes.Item1) + ".");
        }
        if (volumes.Item2.Length > 0) findings.Add(volumes.Item2);
        notRead.AddRange(volumes.Item3);
        if (moved.Count > 0)
            findings.Add("These moved or changed too, because something ties them to a form that changed: " + string.Join(", ", moved)
                + ". Look at them before going on.");
        if (notRead.Count > 0)
            findings.Add("NOT READ, so not known to be unchanged: " + string.Join(", ", notRead.Distinct().Take(10))
                + (notRead.Distinct().Count() > 10 ? " and " + (notRead.Distinct().Count() - 10) + " more" : "") + ".");
    }
}

if (refused != null) findings.Add(refused);
