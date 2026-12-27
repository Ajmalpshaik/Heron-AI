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
// dimension. Writing past any of them would break the lock or move the plane.
//
// ALL OR NOTHING, READ BACK. After Revit regenerates both ends of every form are read
// again, every reference plane must be where it was, no dimension or lock may be gone,
// and each form must cut, be cut by and be joined to what it was. Anything else fails
// the call. Another form, a nested family or a connector that moved with it is said by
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
    Func<List<Dimension>> dimensions = () =>
        new FilteredElementCollector(doc).OfClass(typeof(Dimension)).Cast<Dimension>().ToList();

    // What Revit would not say, told in the answer and never taken for "the same".
    var notRead = new List<string>();
    // WHAT HOLDS AN END: a lock on the face there, or a dimension labelled on it. A
    // face Revit gives no geometry for is left to the read-back.
    Func<GenericForm, bool, string> heldBy = (f, first) =>
    {
        var sketch = sketchOf(f);
        if (sketch == null) return null;
        var plane = sketch.SketchPlane.GetPlane();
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
                    var face = f.GetGeometryObjectFromReference(mine) as PlanarFace;
                    if (face == null || Math.Abs(Math.Abs(face.FaceNormal.DotProduct(plane.Normal)) - 1) > 1e-6
                        || Math.Abs((face.Origin - plane.Origin).DotProduct(plane.Normal) - place) > exactly) continue;
                    var to = string.Join(" and ", ends.Where(r => r.ElementId != f.Id).Select(r => doc.GetElement(r.ElementId))
                        .Where(e => e != null).Select(e => "\"" + e.Name + "\"").Distinct());
                    return labelled != null ? "a dimension labelled \"" + labelled.Definition.Name + "\""
                        : "a lock" + (to.Length == 0 ? "" : " to " + to);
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
            if (joinedNow == null || joinedBefore[form.Id] == null) notRead.Add("what " + label(form) + " cuts and is joined to");
            else if (joinedNow != joinedBefore[form.Id])
                fail(label(form) + " no longer cuts, is cut by or is joined to the forms it was.");
            var same = Math.Abs(now.Item1 - old.Item1) <= 1e-9 && Math.Abs(now.Item2 - old.Item2) <= 1e-9;
            if (same) alreadySo++;
            else changed++;
            lines.Add(kind.Item1 + " " + label(form) + ": " + kind.Item2 + " " + (Math.Abs(now.Item1 - old.Item1) <= 1e-9 ? "stays "
                    : say(old.Item1, kind.Item6) + " -> ") + say(now.Item1, kind.Item6) + ", " + kind.Item3 + " "
                + (Math.Abs(now.Item2 - old.Item2) <= 1e-9 ? "stays " : say(old.Item2, kind.Item6) + " -> ") + say(now.Item2, kind.Item6)
                + ", " + say(Math.Abs(now.Item2 - now.Item1), kind.Item6) + (kind.Item6 ? " round" : " deep"));
        }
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
            findings.Add("The ends are the same in every type of the family. The forms kept their ids and locks, and no reference "
                + "plane moved" + (notRead.Count == 0 ? "; what they cut and are joined to is the same." : "."));
        if (moved.Count > 0)
            findings.Add("These moved or changed too, because something ties them to a form that changed: " + string.Join(", ", moved)
                + ". Look at them before going on.");
        if (notRead.Count > 0)
            findings.Add("NOT READ, so not known to be unchanged: " + string.Join(", ", notRead.Distinct().Take(10))
                + (notRead.Distinct().Count() > 10 ? " and " + (notRead.Distinct().Count() - 10) + " more" : "") + ".");
    }
}

if (refused != null) findings.Add(refused);
