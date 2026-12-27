// NOT STANDALONE. Assumes `doc`, `uidoc` and `forms` are in scope; leaves
// `combinationId`, `combined`, `cut`, `notAFamily`, `refused` and `findings`
// behind.
//
// LISTED AND TAKEN APART, TOO (version 2, 2026-10-13, the gap fill), said in
// `forms` itself as "selected" already is, so no call made before changes:
// "list" changes nothing and says every combination in the family and the
// forms in it; "separate <ids>" takes apart the combinations named - by their
// own ids or by a form in them - so the forms stand alone again, as Unjoin
// Geometry does. Every form that was in one must still be there afterwards,
// or the call throws and the host rolls it back.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16) and does not open one.
//
// JOIN SOLIDS, OR CUT A SOLID WITH A VOID, in the family open in the Family
// Editor - Revit's Join Geometry and Cut Geometry there - by combining the
// forms named into ONE geometry combination. Solids in it are joined; a void in
// it cuts them.
//
// THIS IS THE ONLY ROUTE THE API HAS IN AN ORDINARY FAMILY, and its own remarks
// say why, 2020 to 2027: the solid-cut utility refuses any document that is not
// a project, a conceptual mass, a curtain panel or an adaptive component, and
// the join utility says it "is not available for family documents". A geometry
// combination is "created by Join and Cut operations ... in a family
// document", and Document.CombineElements makes one.
//
// A VOID MADE THROUGH THE API CUTS NOTHING UNTIL THIS. A void drawn by hand
// cuts what it touches when its sketch is finished; one made by the API does
// not - which is what an earlier family build measured five ways and called a
// void that never cut.
//
// THE CUT IS MEASURED, NOT ASSUMED. The solids' volume is read before, and the
// combination's after: a void that took nothing away fails the call, and so
// does a join that came out bigger than its parts. Nothing is kept from a call
// that fails.
//
// AND EVERY SOLID NAMED MUST BE IN WHAT REVIT MADE (5b-370). Revit leaves out
// of a combination any form its join or cut fails on, and still lists it as a
// member: the form's own geometry is gone and the combination's holds only the
// rest. It says "Can't keep elements joined" only when the transaction commits,
// after this has measured. Measured 2026-10-07 on a scratch family, Revit 2024:
// 24 stacked 15-degree revolves of a coil and two end voids - every other
// revolve was left out, and the call reported half the coil "taken away" by
// two voids that grind its ends. With EVERY solid left out the combination
// holds no solid at all - "no solid in it to measure", as the owner's Family1
// coil and Family11 seat threw. The seat was reproduced with a void whose
// sides lie on its faces and whose corner arcs were typed to whole millimetres;
// with those sides a millimetre past the faces it cut. So points inside each solid
// are taken BEFORE combining, and each one that no void covers must be inside
// the result afterwards. Inside is judged by counting where rays from the point
// cross the solid's faces - a void's own geometry is an inside-out solid, and
// Revit's inside/outside answer for one reads backwards.
//
// A FORM ALREADY IN A COMBINATION IS NAMED BY ITS COMBINATION. Revit's remarks:
// a solid belongs to at most one, so naming a member of one would quietly
// merge two; it is refused with the combination's id instead. A VOID may cut
// several combinations - run this once per body to cut two bodies with one void
// and keep them apart.
//
// AN ARRAY'S COPY BY ITS GROUP'S ID (version 3, 2026-11-20, row 5b-358). Every
// member of an ARRAY_FAMILY_FORMS row is a model group, even for one form, and
// that tool's `members` gives the groups' ids - so an id that is a model group
// stands for the form(s) inside it, and a finding says so. Whether Revit
// combines a form inside a group at all is NOT KNOWN - untried. If it refuses,
// the call throws in plain words, naming the group as the likely cause and the
// way round (ungroup that copy, then name the form by its own id - the array's
// `memberForms`), and the host rolls the whole call back. What Revit says of a
// group edited this way when the change is committed is not known either. A
// group holding no form is refused by name. Taking a combination apart
// ("separate") still takes a combination's or a form's id, not a group's.
//
// VERSION 5 (2026-12-27, issue #2214): WHEN A VOID CANNOT CUT, WHICH ONE AND WHERE.
// The refusal named the solid Revit left out and never the void, so with two voids
// the wrong one was found by working the coordinates out by hand. Now, only when
// the whole is refused, each void is tried alone with the solids - and the solids
// without a void - each taken back as the first trial is; the one that fails is
// named, with the three places where an edge of it and a face of a solid come
// within 2 mm, measured from their bodies before anything was combined. A void
// clear of every solid is said to be, with how far. What is joined or cut, and what
// is refused, is version 4's.

var findings = new List<string>();
var combinationId = "";
var combined = "";
var cut = false;
var notAFamily = false;
string refused = null;

var invariant = System.Globalization.CultureInfo.InvariantCulture;
// A VOLUME IN WORDS, in the unit `scale` calls for: litres to a thousandth
// from one litre up, cubic millimetres to a tenth below. Litres alone read an
// LED-sized solid as 0 L, and a refusal could not show the difference it had
// judged - "0.003 L before and the cut combination 0.003 L" (5b-398).
Func<double, double, string> volume = (cubicFeet, scale) =>
{
    var cubicMm = cubicFeet * 304.8 * 304.8 * 304.8;
    return Math.Abs(scale * 304.8 * 304.8 * 304.8) >= 1e6
        ? Math.Round(cubicMm / 1e6, 3).ToString(invariant) + " L"
        : Math.Round(cubicMm, 1).ToString(invariant) + " mm³";
};
// WHAT COUNTS AS NO CHANGE: a part in a billion of the solids' own volume.
// Revit's volume of one body, read twice, agrees far closer than that, and a
// real cut, however small, takes far more. Until 5b-398 it was one cubic
// centimetre - "less than any cut worth making" - which refused every real cut
// smaller: a 3 x 12 x 3 mm keyhole, 108 mm³, in a cylinder 22 mm across read
// "the void took nothing away". A void that misses, or one Revit did not cut
// with, still takes nothing away, and is still refused.
var partOfVolume = 1e-9;

Func<Element, double> volumeOf = element =>
{
    var total = 0.0;
    var geometry = element.get_Geometry(new Options());
    if (geometry == null) return 0.0;
    foreach (GeometryObject piece in geometry)
    {
        var body = piece as Solid;
        if (body != null && body.Volume > 0) total += body.Volume;
    }
    return total;
};

Func<Element, string> describe = element =>
{
    var form = element as GenericForm;
    if (form == null) return "the combination " + element.UniqueId;
    var kind = element is Extrusion ? "extrusion" : element is Revolution ? "revolve" : element is Blend ? "blend"
        : element is SweptBlend ? "swept blend" : element is Sweep ? "sweep" : "form";
    return (form.IsSolid ? "solid " : "void ") + kind + " " + element.UniqueId;
};

// VERSION 4 (2026-12-21, row 5b-2278): AN ID AS REVIT SHOWS IT, OR AS THE FORM TOOLS
// GIVE IT. All digits is the number Select by ID and Heron's reads print - 64-bit
// from Revit 2024 on - and anything else a unique id, which carries hyphens.
Func<string, Element> elementNamed = text =>
{
    try
    {
        if (!text.All(char.IsDigit)) return doc.GetElement(text);
#if REVIT2024_OR_GREATER
        long number;
        if (!long.TryParse(text, System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture, out number)) return null;
#else
        int number;
        if (!int.TryParse(text, System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture, out number)) return null;
#endif
        return doc.GetElement(new ElementId(number));
    }
    catch (Exception) { return null; }
};

// ---- RUN WITHOUT REVIT: begin (tests/test_family_tools_widened.py compiles the
// text between these markers, as it is, with no Revit type in it.)
// VERSION 5 (issue #2214): two boxes, each X Y Z low then high, and the direction
// they are furthest clear of each other in, with by how much - or null when they
// are clear in none.
Func<double[], double[], Tuple<string, double>> clearBy = (one, other) =>
{
    Tuple<string, double> most = null;
    for (var axis = 0; axis < 3; axis++)
    {
        var gap = Math.Max(one[axis] - other[axis + 3], other[axis] - one[axis + 3]);
        if (gap > 0 && (most == null || gap > most.Item2)) most = Tuple.Create("XYZ".Substring(axis, 1), gap);
    }
    return most;
};

// What the voids did one at a time: `solidsAlone` null when the solids go together
// without a void; each row { the void, what went wrong or null, where it nearly
// meets }; and how many voids were not tried. Solids that fail without a void say
// nothing about any void: none is tried then, so none is judged or measured.
Func<string, List<string[]>, int, string> voidsSaid = (solidsAlone, rows, notTried) =>
{
    if (solidsAlone != null)
        return " THE SOLIDS DO NOT GO TOGETHER EVEN WITHOUT A VOID - " + solidsAlone + ". So no void was tried, and this says "
            + "nothing about the " + (rows.Count + notTried) + " named: put the solids right first.";
    var said = "";
    var bad = rows.Where(r => r[1] != null).ToList();
    var good = rows.Where(r => r[1] == null).Select(r => r[0]).ToList();
    if (bad.Count > 0)
        said += " WHICH VOID: " + string.Join("; ", bad.Select(r => "the " + r[0] + " cannot cut on its own (" + r[1] + ") - " + r[2])) + "."
            + " What is measured here may be why; Revit does not say. Moving that side of the void a millimetre or two is worth trying.";
    if (good.Count > 0)
        said += (bad.Count > 0 ? " These cut on their own: " : " EACH VOID CUTS ON ITS OWN, so it is two or more of them together that fail: ")
            + string.Join(", ", good) + ".";
    return said + (notTried > 0 ? " " + notTried + " more void(s) were not tried one at a time." : "");
};
// ---- RUN WITHOUT REVIT: end

var members = new List<Element>();
var problems = new List<string>();
var act = "combine";
var separateText = "";
var spoken = (forms ?? "").Trim();
if (string.Equals(spoken, "list", StringComparison.OrdinalIgnoreCase)) act = "list";
else if (spoken.StartsWith("separate", StringComparison.OrdinalIgnoreCase))
{
    act = "separate";
    separateText = spoken.Substring("separate".Length).TrimStart(':', ' ');
}

if (refused != null) { }
else if (!doc.IsFamilyDocument)
{
    notAFamily = true;
    refused = "The document in front is a project, not a family open in the Family Editor. Forms are joined and "
        + "cut inside the family - open it first.";
}
else if (act == "combine")
{
    var said = (forms ?? "").Trim();
    var named = new List<Element>();
    if (string.Equals(said, "selected", StringComparison.OrdinalIgnoreCase)
        || string.Equals(said, "selection", StringComparison.OrdinalIgnoreCase))
    {
        if (uidoc == null || uidoc.Document == null || !uidoc.Document.Equals(doc))
            problems.Add("\"selected\" means what is selected in this family's window, and this family is not the "
                + "window in front. Bring it to the front, or name the forms by their ids.");
        else
            foreach (var id in uidoc.Selection.GetElementIds())
            {
                var element = doc.GetElement(id);
                if (element != null) named.Add(element);
            }
    }
    else
    {
        foreach (var part in said.Split(',').Select(p => p.Trim()).Where(p => p.Length > 0))
        {
            var element = elementNamed(part);
            if (element == null)
                problems.Add("No element in this family has the id \"" + part + "\" - name it by the number Revit's Select by ID shows, such "
                + "as 9659268, or by the unique id the form tools give back.");
            else named.Add(element);
        }
    }

    // VERSION 3 (row 5b-358): a model group - an array's copy, by the id
    // ARRAY_FAMILY_FORMS gives in `members` - stands for the form(s) inside it.
    var expanded = new List<Element>();
    foreach (var element in named)
    {
        var group = element as Group;
        if (group == null) { expanded.Add(element); continue; }
        var held = group.GetMemberIds().Select(id => doc.GetElement(id)).Where(e => e is GenericForm).ToList();
        if (held.Count == 0)
        {
            problems.Add("The group \"" + (group.Name ?? group.UniqueId) + "\" (" + group.UniqueId + ") holds no form - "
                + "an extrusion, revolve, blend, sweep or swept blend - to join or cut.");
            continue;
        }
        findings.Add("The id " + group.UniqueId + " is a model group - each copy in an array is one - so the "
            + string.Join(", ", held.Select(describe)) + " inside it " + (held.Count == 1 ? "is" : "are")
            + " what was named.");
        expanded.AddRange(held);
    }

    foreach (var element in expanded)
    {
        if (members.Any(m => m.Id == element.Id)) continue;
        var combinable = element as CombinableElement;
        if (combinable == null || !(element is GenericForm || element is GeomCombination))
        {
            problems.Add("\"" + (element.Name ?? element.UniqueId) + "\" (" + element.UniqueId + ") is not a form - "
                + "an extrusion, revolve, blend, sweep or swept blend - nor a join of them.");
            continue;
        }
        var form = element as GenericForm;
        if (form != null && form.IsSolid)
        {
            GeomCombination already = null;
            foreach (GeomCombination one in combinable.Combinations) { already = one; break; }
            if (already != null)
            {
                problems.Add("The " + describe(element) + " is already joined or cut in the combination "
                    + already.UniqueId + " - name that combination instead, so the two are not merged without "
                    + "being asked.");
                continue;
            }
        }
        members.Add(element);
    }

    if (problems.Count == 0 && members.Count < 2)
        problems.Add((members.Count == 0 ? "Nothing was named" : "Only one form was named") + " - joining or "
            + "cutting needs at least two forms. Name them by the ids the form tools gave back, commas between, or "
            + "select them and say \"selected\".");

    if (problems.Count == 0
        && members.All(m => m is GenericForm && !((GenericForm)m).IsSolid))
        problems.Add("Every form named is a void. A void cuts a solid - name the solid it should cut as well.");

    if (problems.Count > 0) refused = "Nothing was joined or cut. " + string.Join(" ", problems);
}

// ---- list and separate (version 2) --------------------------------------------
if (refused == null && act == "list")
{
    var rows = new List<string>();
    foreach (GeomCombination one in new FilteredElementCollector(doc).OfClass(typeof(GeomCombination)))
    {
        var parts = new List<string>();
        foreach (CombinableElement member in one.AllMembers) parts.Add(describe(member));
        rows.Add("combination " + one.UniqueId + ": " + string.Join(", ", parts));
    }
    combined = string.Join(" | ", rows);
    findings.Add(rows.Count + " combination(s) of joined or cut forms in this family"
        + (rows.Count == 0 ? "." : ", each with its forms. Nothing was changed."));
}
else if (refused == null && act == "separate")
{
    var targets = new List<GeomCombination>();
    foreach (var part in separateText.Split(',').Select(p => p.Trim()).Where(p => p.Length > 0))
    {
        var element = elementNamed(part);
        var asCombination = element as GeomCombination;
        var asForm = element as CombinableElement;
        if (element == null)
            problems.Add("No element in this family has the id \"" + part + "\" - name it by the number Revit's Select by ID shows, such "
                + "as 9659268, or by the unique id the form tools give back.");
        else if (asCombination != null) { if (!targets.Any(t => t.Id == asCombination.Id)) targets.Add(asCombination); }
        else if (asForm != null)
        {
            var any = false;
            foreach (GeomCombination one in asForm.Combinations)
            {
                any = true;
                if (!targets.Any(t => t.Id == one.Id)) targets.Add(one);
            }
            if (!any) problems.Add("The " + describe(element) + " is in no combination - there is nothing to take apart.");
        }
        else problems.Add("\"" + part + "\" is not a form nor a combination of them.");
    }
    if (problems.Count == 0 && targets.Count == 0) problems.Add("Nothing was named - \"separate\" then the combination's id, or a form in it.");
    if (problems.Count > 0) refused = "Nothing was taken apart. " + string.Join(" ", problems);
    else
    {
        var kept = new List<ElementId>();
        var rows = new List<string>();
        foreach (var one in targets)
        {
            var parts = new List<string>();
            foreach (CombinableElement member in one.AllMembers) { kept.Add(member.Id); parts.Add(describe(member)); }
            rows.Add(string.Join(", ", parts));
            doc.Delete(one.Id);
        }
        doc.Regenerate();
        var gone = kept.Where(id => doc.GetElement(id) == null).ToList();
        if (gone.Count > 0)
            throw new InvalidOperationException("Taking the combination apart removed " + gone.Count + " of its forms too - "
                + "NOTHING from this call was kept.");
        combined = string.Join(" | ", rows);
        findings.Add(targets.Count + " combination(s) taken apart; their " + kept.Count + " form(s) stand alone again, "
            + "each read back as still in the family: " + combined + ".");
    }
}

if (refused == null && act == "combine")
{
    var solids = members.Where(m => !(m is GenericForm) || ((GenericForm)m).IsSolid).ToList();
    var voids = members.Where(m => m is GenericForm && !((GenericForm)m).IsSolid).ToList();
    cut = voids.Count > 0;

    var before = solids.Sum(s => volumeOf(s));
    if (before <= 0)
        throw new InvalidOperationException("The solids named hold no volume to measure, so nothing could prove a "
            + "join or a cut. NOTHING from this call was kept.");
    var noChange = before * partOfVolume;

    // POINTS INSIDE EACH SOLID, TAKEN BEFORE COMBINING - afterwards a member's
    // own geometry is empty. One per face, from the chord through the solid
    // along the face's normal, so every separate lump of a form is sampled.
    var touching = 0.01 / 304.8;
    var rays = new[] { new XYZ(0.5773, 0.5774, 0.5775).Normalize(), new XYZ(-0.6, 0.48, 0.64).Normalize(),
        new XYZ(0.31, -0.71, 0.63).Normalize() };
    // SPARE DIRECTIONS, for a ray Revit cannot cast (5b-1001). On a VOID's body a
    // line through one of its edges throws Revit's internal "Error from
    // cutGCurveWithGeometry"; a solid's body takes the same line. Measured
    // 2026-10-17, Revit 2024: a 40 mm square void on a cylinder's axis, a point
    // on the axis, and the first ray running to the void's corner edge - the
    // other two rays, and the first from 5 mm off the axis, answered.
    var spares = new[] { new XYZ(0.8, 0.36, 0.48).Normalize(), new XYZ(-0.42, -0.83, 0.37).Normalize(),
        new XYZ(0.23, 0.55, -0.8).Normalize() };
    Func<Element, List<Solid>> bodiesOf = element =>
    {
        var bodies = new List<Solid>();
        var geometry = element.get_Geometry(new Options());
        if (geometry == null) return bodies;
        foreach (GeometryObject piece in geometry)
        {
            var body = piece as Solid;
            if (body != null && Math.Abs(body.Volume) > 0) bodies.Add(SolidUtils.Clone(body));
        }
        return bodies;
    };
    // INSIDE, BY COUNTING CROSSINGS: an odd number of face crossings between the
    // point and a far point means inside, whichever way the faces are turned. Two
    // of three skewed rays must agree, so one that grazes an edge is outvoted.
    // A ray Revit cannot cast at all is replaced by the next spare direction, and
    // with none left the call is refused in plain words rather than Revit's.
    Func<Solid, XYZ, bool> holds = (body, point) =>
    {
        var box = body.GetBoundingBox();
        var local = box.Transform.Inverse.OfPoint(point);
        if (local.X < box.Min.X - touching || local.Y < box.Min.Y - touching || local.Z < box.Min.Z - touching
            || local.X > box.Max.X + touching || local.Y > box.Max.Y + touching || local.Z > box.Max.Z + touching)
            return false;
        var reach = box.Max.DistanceTo(box.Min) + 1.0;
        var votes = 0;
        var cast = 0;
        string revitWords = null;
        foreach (var ray in rays.Concat(spares))
        {
            if (cast == rays.Length) break;
            var far = point + ray * reach;
            SolidCurveIntersection hit;
            try { hit = body.IntersectWithCurve(Line.CreateBound(point, far), new SolidCurveIntersectionOptions()); }
            catch (Exception ex) when (ex.GetType().Name == "InternalException")
            {
                revitWords = ex.Message;
                continue;
            }
            cast++;
            var crossings = 0;
            for (var i = 0; i < hit.SegmentCount; i++)
            {
                var piece = hit.GetCurveSegment(i);
                for (var end = 0; end < 2; end++)
                {
                    var at = piece.GetEndPoint(end);
                    if (at.DistanceTo(point) > touching && at.DistanceTo(far) > touching) crossings++;
                }
            }
            if (crossings % 2 == 1) votes++;
        }
        if (cast < rays.Length)
            throw new InvalidOperationException("Revit could not tell whether the point ("
                + Math.Round(point.X * 304.8, 1).ToString(invariant) + ", " + Math.Round(point.Y * 304.8, 1).ToString(invariant)
                + ", " + Math.Round(point.Z * 304.8, 1).ToString(invariant) + ") mm lies inside a form: a line cast from "
                + "it in " + (rays.Length + spares.Length - cast) + " of " + (rays.Length + spares.Length) + " directions "
                + "failed in Revit, which happens where the line runs through one of the form's edges - its own words "
                + "are \"" + revitWords + "\". NOTHING from this call was kept.");
        return votes >= 2;
    };
    Func<Solid, List<XYZ>> pointsIn = body =>
    {
        var points = new List<XYZ>();
        var box = body.GetBoundingBox();
        var across = box.Max.DistanceTo(box.Min) + 1.0;
        foreach (Face face in body.Faces)
        {
            if (points.Count >= 24) break;
            var mesh = face.Triangulate();
            if (mesh == null || mesh.NumTriangles == 0) continue;
            var corner = mesh.get_Triangle(0);
            var near = face.Project((corner.get_Vertex(0) + corner.get_Vertex(1) + corner.get_Vertex(2)) / 3.0);
            if (near == null) continue;
            var normal = face.ComputeNormal(near.UVPoint);
            if (normal.IsZeroLength()) continue;
            normal = normal.Normalize();
            var hit = body.IntersectWithCurve(Line.CreateBound(near.XYZPoint - normal * across,
                near.XYZPoint + normal * across), new SolidCurveIntersectionOptions());
            Curve chord = null;
            var gap = double.MaxValue;
            for (var i = 0; i < hit.SegmentCount; i++)
            {
                var piece = hit.GetCurveSegment(i);
                var off = piece.Distance(near.XYZPoint);
                if (off < gap) { gap = off; chord = piece; }
            }
            if (chord != null && gap < 1.0 / 304.8) points.Add(chord.Evaluate(0.5, true));
        }
        return points;
    };
    // VERSION 5 (issue #2214): each form's own body, kept from before anything is
    // combined, so a void that fails can be measured against the solids.
    var solidParts = solids.Select(s => new KeyValuePair<Element, List<Solid>>(s, bodiesOf(s))).ToList();
    var voidParts = voids.Select(v => new KeyValuePair<Element, List<Solid>>(v, bodiesOf(v))).ToList();
    var voidBodies = voidParts.SelectMany(kv => kv.Value).ToList();
    var samples = solidParts.Select(kv => new KeyValuePair<Element, List<XYZ>>(kv.Key, kv.Value.SelectMany(pointsIn).ToList()))
        .ToList();
    var unsampled = samples.Where(kv => kv.Value.Count == 0).Select(kv => describe(kv.Key)).ToList();
    if (unsampled.Count > 0)
        throw new InvalidOperationException("No point inside " + string.Join(", ", unsampled) + " could be found to "
            + "check it by, so nothing could prove it ends up in the combination. NOTHING from this call was kept.");
    // A point a void covers may rightly be gone; every other one must stay.
    var watched = samples.Select(kv => new KeyValuePair<Element, List<XYZ>>(kv.Key,
        kv.Value.Where(p => !voidBodies.Any(v => holds(v, p))).ToList())).ToList();

    // ONE COMBINATION OF THE FORMS NAMED, regenerated so what it holds can be read.
    Func<GeomCombination> combine = () =>
    {
        GeomCombination made;
        try
        {
            var array = new CombinableElementArray();
            foreach (var m in members) array.Append((CombinableElement)m);
            made = doc.CombineElements(array);
        }
        catch (Exception ex)
        {
            // VERSION 3 (row 5b-358): a form inside a group - an array's copy.
            var grouped = members.Where(m => m.GroupId != null && !m.GroupId.Equals(ElementId.InvalidElementId))
                .ToList();
            if (grouped.Count > 0)
                throw new InvalidOperationException("Nothing was joined or cut. Revit refused to combine "
                    + string.Join(", ", members.Select(describe)) + " - its words: \"" + ex.Message + "\" - and "
                    + "the " + string.Join(", ", grouped.Select(describe)) + " " + (grouped.Count == 1 ? "is" : "are")
                    + " inside a model group, as each copy in an array is: Revit will not combine a form inside an "
                    + "array's group. Ungroup that copy first, "
                    + "then name the form by its own id - ARRAY_FAMILY_FORMS gives it in `memberForms`. NOTHING from "
                    + "this call was kept.");
            throw new InvalidOperationException("Revit refused to combine "
                + string.Join(", ", members.Select(describe)) + ": " + ex.Message
                + " NOTHING from this call was kept.");
        }
        doc.Regenerate();
        if (made == null)
            throw new InvalidOperationException("Revit combined nothing. NOTHING from this call was kept.");
        return made;
    };
    Func<List<Solid>, List<Element>> leftOutOf = result => watched
        .Where(kv => kv.Value.Any(p => !result.Any(r => holds(r, p)))).Select(kv => kv.Key).ToList();
    Func<List<Element>, string> leftOutWords = left => "Revit could not take " + left.Count + " of the "
        + solids.Count + " solid(s) named into the combination: " + string.Join(", ", left.Take(5).Select(describe))
        + (left.Count > 5 ? " and " + (left.Count - 5) + " more" : "") + ". Their material went missing from what it "
        + "made - it would vanish from the family - while Revit still listed them in it; its own words are \"Can't "
        + "keep elements joined\". Its join or cut fails like this where forms meet on faces that only partly line "
        + "up: a void whose sides lie exactly on a solid's faces, which cuts once its sides are moved a millimetre "
        + "past them, or the stepped segments of a coil, where overlapping them by a degree does not help.";

    // ---- VERSION 5 (issue #2214): WHICH VOID, AND WHERE ------------------------
    Func<Element, string> withNumber = element => describe(element) + " (id " + element.Id + ")";
    Func<XYZ, string> at3 = p => "(" + string.Join(", ", new[] { p.X, p.Y, p.Z }
        .Select(v => Math.Round(v * 304.8, 2).ToString(invariant))) + ") mm";
    // How far a form reaches, X Y Z low then high, in feet. A body's own box is in
    // its own axes, so its corners are turned into the family's: never too small.
    Func<List<Solid>, double[]> extentOf = bodies =>
    {
        var reach = new[] { double.MaxValue, double.MaxValue, double.MaxValue,
                            double.MinValue, double.MinValue, double.MinValue };
        foreach (var body in bodies)
        {
            var box = body.GetBoundingBox();
            for (var corner = 0; corner < 8; corner++)
            {
                var p = box.Transform.OfPoint(new XYZ((corner & 1) == 0 ? box.Min.X : box.Max.X,
                    (corner & 2) == 0 ? box.Min.Y : box.Max.Y, (corner & 4) == 0 ? box.Min.Z : box.Max.Z));
                for (var axis = 0; axis < 3; axis++)
                {
                    reach[axis] = Math.Min(reach[axis], p[axis]);
                    reach[axis + 3] = Math.Max(reach[axis + 3], p[axis]);
                }
            }
        }
        return reach;
    };
    // A void clear of every solid cannot cut any: said with the solid it comes
    // nearest to. Null when it is not clear of one of them.
    Func<KeyValuePair<Element, List<Solid>>, string> missSaid = part =>
    {
        string nearest = null;
        var least = double.MaxValue;
        if (part.Value.Count == 0) return null;
        foreach (var solid in solidParts)
        {
            if (solid.Value.Count == 0) return null;
            var gap = clearBy(extentOf(part.Value), extentOf(solid.Value));
            if (gap == null || gap.Item2 * 304.8 < 0.001) return null;
            if (gap.Item2 >= least) continue;
            least = gap.Item2;
            nearest = "the " + withNumber(part.Key) + " reaches no solid named - it is "
                + Math.Round(gap.Item2 * 304.8, 2).ToString(invariant) + " mm clear of the " + withNumber(solid.Key) + " in " + gap.Item1;
        }
        return nearest;
    };
    // WHERE THEY NEARLY MEET, MEASURED: every corner, and every point along a curved
    // edge, of the void against the solids' faces, and of the solids against the
    // void's. It says what is close and never that it is the reason: Revit gives
    // none. A gap that is not nothing comes before a point lying on a face.
    var close = 2.0 / 304.8;
    Func<KeyValuePair<Element, List<Solid>>, string> nearSaid = part =>
    {
        var found = new List<Tuple<double, XYZ, string>>();
        var looks = 0;
        const int looksAtMost = 40000;
        Action<List<Solid>, List<Solid>, string> look = (from, to, words) =>
        {
            var points = new Dictionary<string, XYZ>();
            foreach (var body in from)
                foreach (Edge edge in body.Edges)
                    foreach (var p in edge.Tessellate())
                        points[Math.Round(p.X, 6) + "/" + Math.Round(p.Y, 6) + "/" + Math.Round(p.Z, 6)] = p;
            foreach (var p in points.Values)
                foreach (var body in to)
                    foreach (Face face in body.Faces)
                    {
                        if (++looks > looksAtMost) return;
                        IntersectionResult on = null;
                        try { on = face.Project(p); } catch (Exception) { on = null; }
                        if (on != null && on.Distance <= close) found.Add(Tuple.Create(on.Distance, p, words));
                    }
        };
        foreach (var solid in solidParts)
        {
            look(part.Value, solid.Value, "an edge of the void at {0} is {1} a face of the " + withNumber(solid.Key));
            look(solid.Value, part.Value, "an edge of the " + withNumber(solid.Key) + " at {0} is {1} a face of the void");
        }
        var exact = 0.0005 / 304.8;
        var first = found.OrderBy(f => f.Item1 <= exact ? 1 : 0).ThenBy(f => f.Item1).Take(3).ToList();
        return (first.Count == 0
                ? "no edge of either comes within 2 mm of a face of the other without crossing it"
                : string.Join(", and ", first.Select(f => string.Format(f.Item3, at3(f.Item2), f.Item1 <= exact ? "right on"
                    : Math.Round(f.Item1 * 304.8, 4).ToString(invariant) + " mm from"))))
            + (looks > looksAtMost ? " (these forms have too many edges and faces to look at them all)" : "");
    };
    // ONE VOID WITH THE SOLIDS, OR THE SOLIDS ALONE, tried as the whole was and
    // always taken back. Null when it goes together; else what went wrong. A trial
    // that cannot be taken back is thrown, never swallowed.
    Func<Element, string> triedWith = only =>
    {
        string wrong;
        using (var alone = new SubTransaction(doc))
        {
            alone.Start();
            var rebuilding = false;
            try
            {
                var array = new CombinableElementArray();
                foreach (var s in solids) array.Append((CombinableElement)s);
                if (only != null) array.Append((CombinableElement)only);
                var made = doc.CombineElements(array);
                rebuilding = true;
                doc.Regenerate();
                rebuilding = false;
                var gone = leftOutOf(bodiesOf(made).Where(b => b.Volume > 0).ToList());
                wrong = gone.Count == 0 ? null : "Revit leaves out " + string.Join(", ", gone.Take(5).Select(withNumber))
                    + (gone.Count > 5 ? " and " + (gone.Count - 5) + " more" : "");
            }
            catch (Exception ex)
            {
                // Revit's reference forbids reading a document it could not rebuild, so
                // the looking stops there, and says what it stopped at.
                if (rebuilding)
                    throw new InvalidOperationException(refused + " Looking for the void that fails stopped at "
                        + (only == null ? "the solids without a void" : "the " + withNumber(only)) + ": Revit could not rebuild "
                        + "the family with it - " + ex.Message + " NOTHING from this call was kept.");
                wrong = "Revit's words: \"" + ex.Message + "\"";
            }
            alone.RollBack();
        }
        return wrong;
    };

    // A TRIAL FIRST, ALWAYS TAKEN BACK (5b-370): Revit reports a form it left
    // out only at commit, so the combination is made once in a sub-transaction,
    // read form by form and rolled back. A solid left out refuses the call with
    // nothing kept; only then is the real one made - and read again.
    List<Element> leftOut;
    using (var trial = new SubTransaction(doc))
    {
        trial.Start();
        leftOut = leftOutOf(bodiesOf(combine()).Where(b => b.Volume > 0).ToList());
        trial.RollBack();
    }

    if (leftOut.Count > 0)
    {
        cut = false;
        refused = "Nothing was joined or cut. " + leftOutWords(leftOut);

        // VERSION 5 (issue #2214): each void tried alone, and where it nearly meets
        // the solids. One void named is the one that failed, so it is only measured. When
        // the solids fail without a void, no void is tried or measured at all.
        const int voidsTried = 12;
        if (voids.Count > 0)
        {
            var solidsAlone = solids.Count > 1 ? triedWith(null) : null;
            var rows = voidParts.Take(solidsAlone == null ? voidsTried : 0).Select(part =>
            {
                var wrong = voids.Count == 1 ? "it is the only void named" : triedWith(part.Key);
                return new[] { withNumber(part.Key), wrong, wrong == null ? "" : missSaid(part) ?? nearSaid(part) };
            }).ToList();
            refused += voidsSaid(solidsAlone, rows, voids.Count - rows.Count);
        }
    }
    else
    {
        var combination = combine();
        var result = bodiesOf(combination).Where(b => b.Volume > 0).ToList();
        var after = result.Sum(b => b.Volume);

        var left = leftOutOf(result);
        if (left.Count > 0)
            throw new InvalidOperationException(leftOutWords(left) + " NOTHING from this call was kept.");

        if (after <= 0)
            throw new InvalidOperationException("Nothing is left of the solids once they are cut - the voids named "
                + "take all of them away. NOTHING from this call was kept.");

        if (cut && after > before - noChange)
            throw new InvalidOperationException("The solids measured " + volume(before, before) + " before and the "
                + "cut combination " + volume(after, before) + ", " + volume(before - after, before - after)
                + " apart - less than a billionth of their volume, so the void took nothing away. It does not "
                + "pass through them, or Revit did not cut with it."
                + string.Concat(voidParts.Select(missSaid).Where(m => m != null).Take(5)
                    .Select(m => " " + m.Substring(0, 1).ToUpperInvariant() + m.Substring(1) + "."))
                + " NOTHING from this call was kept.");
        if (!cut && after > before + noChange)
            throw new InvalidOperationException("The solids measured " + volume(before, before) + " apart and "
                + volume(after, before) + " joined - a join cannot add material. NOTHING from this call was kept.");

        combinationId = combination.UniqueId;
        combined = (cut ? "Cut " + solids.Count + " solid(s) with " + voids.Count + " void(s)"
                        : "Joined " + solids.Count + " solid(s)")
            + ": " + volume(before, before) + " before, " + volume(after, before) + " after"
            + (cut ? " - " + volume(before - after, before - after) + " taken away." : (before - after > noChange
                ? " - " + volume(before - after, before - after) + " where they overlapped, now counted once."
                : " - they only touched."))
            + " Read back form by form: all " + solids.Count + " solid(s) are in the result - "
            + watched.Sum(kv => kv.Value.Count) + " point(s) inside them that no void covers, every one found in it.";

        findings.Add(combined + " The combination's id is " + combinationId + ".");
        // VERSION 5 (issue #2214): a void that reaches none of the solids cut nothing,
        // whatever the others took away.
        var missed = voidParts.Select(missSaid).Where(m => m != null).ToList();
        if (missed.Count > 0) findings.Add("CUT NOTHING, though it is in the combination: " + string.Join("; ", missed) + ".");
        findings.Add("Combined: " + string.Join(", ", members.Select(describe)) + ".");
        findings.Add("Undo, or Revit's Unjoin Geometry and Uncut Geometry, take it apart again; the forms themselves "
            + "are unchanged.");
    }
}

if (refused != null) findings.Add(refused);
