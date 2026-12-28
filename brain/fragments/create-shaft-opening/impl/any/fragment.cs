// NOT STANDALONE. Assumes `doc`, `editScopeFailures`, `baseLevel`, `topLevel` and
// `corners`; leaves `created`, `openingId`, `built`, `slabsCut`, `readUnchanged`, `refused`
// and `findings`.
//
// VERSION 2 (2026-12-28, FRAGMENT-ISSUES row 5b-2642), all seen on Revit 2024: a
// shaft that cut a slab - its Area 48 to 46.5 m2 - was told as having taken
// nothing; corners typed in metres cut a shaft 1 mm square; and corners that
// cross were refused as lying on one line, which they do not.
//
// VERSION 3 (2026-12-28, the same row, run on Revit 2024): THE SLABS ARE READ AFTER
// THE COMMIT. Version 2 fetched each slab again after a Regenerate and still read
// 25 m2 where the next call read 23.5: Revit cuts at the commit. And a slab whose
// top is on the base level was listed as in the shaft's reach. It is under it.
//
// THIS FRAGMENT OPENS ITS OWN TRANSACTION, AND ONLY BECAUSE IT HAS TO (D-112,
// D-115). Declaring `editScopeFailures` makes the add-in run it inside Heron's
// group with no transaction open, so the job is still one undo and a dry run
// still rolls all of it back. Lengths are internal FEET.
//
// A SHAFT OPENING - Revit's Architecture > Opening > Shaft: one plan outline,
// drawn from a base level up to a top level, that cuts every floor, roof and
// ceiling between. `Document.Create.NewOpening(Level, Level, CurveArray)`.
// No host is named: that is what makes it a different tool from
// CREATE_OPENING, which cuts one host it is given.
//
// THE LEVELS ARE NEVER GUESSED (D-33). Each is a name matched exactly; a name
// no level has, or one two levels share, makes nothing and lists every level
// with its elevation. A top level that is not ABOVE the base is refused,
// naming both.
//
// THE OUTLINE IS THE CALLER'S: corners in plan, in millimetres (the add-in
// reads "0,0,0; 1200,0,0; 1200,800,0; 0,800,0" and hands them here in feet),
// at least three, closed back to the first. Their heights are not used - the
// outline is drawn on the base level. Two corners in one place, a side
// shorter than Revit's shortest line, an outline with no area and one that
// crosses itself are each refused by name before anything is made.
//
// READ BACK, ALL OR NOTHING. The shaft's outline extent is read back against
// the corners to a millimetre, and its Base Constraint and Top Constraint
// against the two levels; on a miss the shaft is taken back and refused. Every
// floor, roof and ceiling whose box lies in the shaft's reach has its volume
// and its area read before and after: the ones that lost either are `slabsCut`, and
// the ones that read the same are `readUnchanged`, each with what
// was read. That is SAID, not refused - a shaft drawn ahead of the slabs is a
// real thing to want - and it is never told as "took nothing".

var created = ElementId.InvalidElementId;
var openingId = "";
var built = "";
var slabsCut = new List<ElementId>();
var readUnchanged = new List<ElementId>();
string refused = null;
var findings = new List<string>();

var invariant = System.Globalization.CultureInfo.InvariantCulture;
Func<double, string> mm = feet => Math.Round(feet * 304.8, 0).ToString(invariant);
var oneMillimetre = 1.0 / 304.8;
var problems = new List<string>();

if (doc.IsFamilyDocument)
{
    refused = "A shaft opening is cut in a project, between two of its levels - the family editor has no levels to "
        + "cut between. An opening in a family's own wall or ceiling is CREATE_OPENING's - nothing was cut";
    findings.Add(refused);
}
else
{
    // ---- THE TWO LEVELS, BY NAME ---------------------------------------------
    var levels = new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<Level>()
        .OrderBy(l => l.ProjectElevation).ToList();
    var levelList = levels.Count == 0
        ? "This model has no levels."
        : "The levels here are " + string.Join(", ", levels.Select(l => "\"" + l.Name + "\" ("
            + mm(l.ProjectElevation) + " mm)")) + ".";
    Func<string, string, Level> levelNamed = (said, role) =>
    {
        var name = (said ?? "").Trim();
        if (name.Length == 0)
        {
            problems.Add("No " + role + " level was given.");
            return null;
        }
        var found = levels.Where(l => string.Equals(l.Name, name, StringComparison.Ordinal)).ToList();
        if (found.Count == 1) return found[0];
        problems.Add(found.Count == 0
            ? "No level is called \"" + name + "\" for the " + role + " - the name has to match the Project Browser "
              + "exactly."
            : found.Count + " levels are called \"" + name + "\", so which is the " + role + " is not clear.");
        return null;
    };
    var bottom = levelNamed(baseLevel, "base");
    var top = levelNamed(topLevel, "top");
    if (bottom != null && top != null && top.ProjectElevation <= bottom.ProjectElevation + oneMillimetre)
        problems.Add("The top level \"" + top.Name + "\" (" + mm(top.ProjectElevation) + " mm) is not above the base "
            + "level \"" + bottom.Name + "\" (" + mm(bottom.ProjectElevation) + " mm) - a shaft runs UP from its base.");
    var levelsMissing = problems.Count > 0;

    // ---- THE OUTLINE ---------------------------------------------------------
    var shortest = doc.Application.ShortCurveTolerance;
    var ring = new List<XYZ>();
    if (corners == null || corners.Count == 0)
        problems.Add("No corners were given. A shaft's outline is its corners in plan, in millimetres - "
            + "\"0,0,0; 1200,0,0; 1200,800,0; 0,800,0\".");
    else if (corners.Any(c => c == null))
        problems.Add("A corner is missing from the list.");
    else
    {
        foreach (var c in corners) ring.Add(new XYZ(c.X, c.Y, 0));
        // Closed back to the first: a last corner repeating the first is dropped.
        if (ring.Count > 1 && ring[0].DistanceTo(ring[ring.Count - 1]) < shortest) ring.RemoveAt(ring.Count - 1);
        if (ring.Count < 3)
            problems.Add("A shaft's outline needs at least three corners and " + ring.Count + " were given.");
        else
        {
            for (var i = 0; i < ring.Count; i++)
            {
                var a = ring[i];
                var b = ring[(i + 1) % ring.Count];
                if (a.DistanceTo(b) < shortest)
                {
                    problems.Add("Corners " + (i + 1) + " and " + ((i + 1) % ring.Count + 1) + " are "
                        + (a.DistanceTo(b) < 1e-9 ? "in the same place" : "closer than Revit's shortest line")
                        + " - " + mm(a.X) + "," + mm(a.Y) + " mm.");
                    break;
                }
            }
            var twiceArea = 0.0;
            for (var i = 0; i < ring.Count; i++)
            {
                var p = ring[i];
                var q = ring[(i + 1) % ring.Count];
                twiceArea += p.X * q.Y - q.X * p.Y;
            }
            // An outline that crosses itself: two sides that are not neighbours meet.
            Func<XYZ, XYZ, XYZ, double> turn = (o, p, q) => (p.X - o.X) * (q.Y - o.Y) - (p.Y - o.Y) * (q.X - o.X);
            var n = ring.Count;
            for (var i = 0; i < n && problems.Count == 0; i++)
            {
                for (var j = i + 1; j < n; j++)
                {
                    if (j == i + 1 || (i == 0 && j == n - 1)) continue;
                    XYZ a = ring[i], b = ring[(i + 1) % n], c = ring[j], d = ring[(j + 1) % n];
                    var d1 = turn(c, d, a); var d2 = turn(c, d, b);
                    var d3 = turn(a, b, c); var d4 = turn(a, b, d);
                    if (((d1 > 0 && d2 < 0) || (d1 < 0 && d2 > 0)) && ((d3 > 0 && d4 < 0) || (d3 < 0 && d4 > 0)))
                    {
                        problems.Add("The outline crosses itself - the side from corner " + (i + 1) + " meets the "
                            + "side from corner " + (j + 1) + ". Give the corners in order round the shaft.");
                        break;
                    }
                }
            }
            // AFTER the crossing: a bow tie's two halves cancel to no area too.
            if (problems.Count == 0 && Math.Abs(twiceArea) / 2 < shortest * shortest)
                problems.Add("The corners enclose no area - they lie on one line.");
            // METRES TYPED FOR MILLIMETRES (version 2), at the limit
            // EDIT_FLOOR_BOUNDARY uses for a hole.
            var acrossX = (ring.Max(p => p.X) - ring.Min(p => p.X)) * 304.8;
            var acrossY = (ring.Max(p => p.Y) - ring.Min(p => p.Y)) * 304.8;
            if (problems.Count == 0 && Math.Min(acrossX, acrossY) < 10 - 0.01)
                problems.Add("The shaft is only " + acrossX.ToString("0.#", invariant) + " x "
                    + acrossY.ToString("0.#", invariant) + " mm. It looks like METRES, and a corner is in MILLIMETRES - "
                    + "3 m is 3000.");
        }
    }

    if (problems.Count > 0)
    {
        refused = "Nothing was cut. " + string.Join(" ", problems) + (levelsMissing ? " " + levelList : "");
        findings.Add(refused);
    }
    else
    {
        // ---- WHAT IT REACHES, MEASURED BEFORE ------------------------------------
        var z = bottom.ProjectElevation;
        var xMin = ring.Min(p => p.X); var xMax = ring.Max(p => p.X);
        var yMin = ring.Min(p => p.Y); var yMax = ring.Max(p => p.Y);
        var hosts = new List<Element>();
        foreach (var category in new[] { BuiltInCategory.OST_Floors, BuiltInCategory.OST_Roofs,
                                         BuiltInCategory.OST_Ceilings })
            hosts.AddRange(new FilteredElementCollector(doc).OfCategory(category).WhereElementIsNotElementType());
        // Volume in m3 and area in m2, as Revit shows them. NaN where one is
        // not there.
        Func<Element, BuiltInParameter, double> numberOf = (element, id) =>
        {
            var parameter = element == null ? null : element.get_Parameter(id);
            return parameter == null || !parameter.HasValue ? double.NaN : parameter.AsDouble();
        };
        Func<Element, double[]> measured = element => new[] {
            numberOf(element, BuiltInParameter.HOST_VOLUME_COMPUTED) * 0.0283168466,
            numberOf(element, BuiltInParameter.HOST_AREA_COMPUTED) * 0.09290304 };
        Func<Element, string> called = element =>
        {
            var level = doc.GetElement(element.LevelId) as Level;
            return (element.Category == null ? "an element" : element.Category.Name) + " \"" + element.Name + "\""
                + (level == null ? "" : " on \"" + level.Name + "\"") + " (id " + element.Id + ")";
        };
        var reached = new List<ElementId>();
        // Slabs whose top is on the base level, or whose underside is on the top
        // level: they touch the shaft's end and are not in it.
        var besideTheEnds = new List<string>();
        var before = new Dictionary<ElementId, double[]>();
        foreach (var element in hosts)
        {
            var box = element.get_BoundingBox(null);
            if (box == null || box.Max.X <= xMin + oneMillimetre || box.Min.X >= xMax - oneMillimetre
                || box.Max.Y <= yMin + oneMillimetre || box.Min.Y >= yMax - oneMillimetre)
                continue;
            if (Math.Abs(box.Max.Z - z) <= oneMillimetre)
                besideTheEnds.Add(called(element) + " is under the shaft, not in it: its top is on the base level \""
                    + bottom.Name + "\", so it stays whole.");
            else if (Math.Abs(box.Min.Z - top.ProjectElevation) <= oneMillimetre)
                besideTheEnds.Add(called(element) + " is over the shaft, not in it: its underside is on the top level \""
                    + top.Name + "\", so it stays whole.");
            if (box.Max.Z <= z + oneMillimetre || box.Min.Z >= top.ProjectElevation - oneMillimetre) continue;
            reached.Add(element.Id);
            before[element.Id] = measured(element);
        }

        var outline = new CurveArray();
        for (var i = 0; i < ring.Count; i++)
        {
            var a = ring[i];
            var b = ring[(i + 1) % ring.Count];
            outline.Append(Line.CreateBound(new XYZ(a.X, a.Y, z), new XYZ(b.X, b.Y, z)));
        }

        // ---- THE CUT, COMMITTED, AND ONLY THEN READ (version 3) ------------------
        // Revit takes the hole out of the slabs at the COMMIT: a Regenerate inside
        // the transaction still read them whole (Revit 2024). The group can still
        // take that commit back, so a shaft that reads wrong leaves nothing.
        string failed = null;
        var kept = false;
        Opening shaft = null;
        var read = new List<XYZ>();
        var baseRead = ElementId.InvalidElementId;
        var topRead = ElementId.InvalidElementId;
        var after = new Dictionary<ElementId, double[]>();
        using (var cutting = new TransactionGroup(doc, "Heron: cut a shaft opening"))
        {
            cutting.Start();
            using (var making = new Transaction(doc, "Heron: make the shaft opening"))
            {
                making.Start();
                var options = making.GetFailureHandlingOptions();
                options.SetFailuresPreprocessor(editScopeFailures);
                options.SetClearAfterRollback(true);
                making.SetFailureHandlingOptions(options);
                try
                {
                    shaft = doc.Create.NewOpening(bottom, top, outline);
                    if (shaft == null) failed = "Revit made no shaft";
                }
                catch (Exception ex)
                {
                    failed = "Revit refused the shaft: " + (ex.Message ?? "").Replace("\r", "").Replace("\n", " ").Trim()
                        .TrimEnd('.');
                }
                if (failed != null) making.RollBack();
                else if (making.Commit() != TransactionStatus.Committed)
                {
                    // The discipline the add-in hands in records what Revit posted.
                    var said = editScopeFailures == null ? null : editScopeFailures.ToString();
                    failed = "Revit would not keep the shaft"
                        + (said != null && said.StartsWith("Revit would not let it through", StringComparison.Ordinal)
                            ? " - " + said : "");
                }
            }

            // ---- READ BACK, ALL OR NOTHING ---------------------------------------
            if (failed == null)
            {
                try
                {
                    foreach (Curve curve in shaft.BoundaryCurves) read.AddRange(curve.Tessellate());
                    var baseIs = shaft.get_Parameter(BuiltInParameter.WALL_BASE_CONSTRAINT);
                    var topIs = shaft.get_Parameter(BuiltInParameter.WALL_HEIGHT_TYPE);
                    if (baseIs != null) baseRead = baseIs.AsElementId();
                    if (topIs != null) topRead = topIs.AsElementId();
                    foreach (var id in reached) after[id] = measured(doc.GetElement(id));
                    if (read.Count == 0)
                        failed = "The shaft has no outline to read back";
                    else if (Math.Abs(read.Min(p => p.X) - xMin) > oneMillimetre
                        || Math.Abs(read.Max(p => p.X) - xMax) > oneMillimetre
                        || Math.Abs(read.Min(p => p.Y) - yMin) > oneMillimetre
                        || Math.Abs(read.Max(p => p.Y) - yMax) > oneMillimetre)
                        failed = "The shaft reads X " + mm(read.Min(p => p.X)) + " to " + mm(read.Max(p => p.X)) + ", Y "
                            + mm(read.Min(p => p.Y)) + " to " + mm(read.Max(p => p.Y)) + " mm, not where its corners are - X "
                            + mm(xMin) + " to " + mm(xMax) + ", Y " + mm(yMin) + " to " + mm(yMax) + " mm";
                    else if (baseIs != null && baseRead != bottom.Id)
                        failed = "The shaft's Base Constraint reads another level than \"" + bottom.Name + "\"";
                    else if (topIs != null && topRead != top.Id)
                        failed = "The shaft's Top Constraint reads another level than \"" + top.Name + "\"";
                }
                catch (Exception ex) { failed = "The shaft could not be read back - " + (ex.Message ?? "").Trim().TrimEnd('.'); }
            }
            if (failed == null)
            {
                if (cutting.Assimilate() == TransactionStatus.Committed) kept = true;
                else failed = "Revit would not keep the shaft";
            }
            if (!kept && cutting.GetStatus() == TransactionStatus.Started
                && cutting.RollBack() != TransactionStatus.RolledBack)
                throw new InvalidOperationException(failed + ", and it could not be taken back. The call failed, and Heron "
                    + "rolls the whole call back.");
        }

        if (!kept)
        {
            refused = failed + " - nothing was cut";
            findings.Add(refused);
        }
        else
        {
            var rx0 = read.Min(p => p.X); var rx1 = read.Max(p => p.X);
            var ry0 = read.Min(p => p.Y); var ry1 = read.Max(p => p.Y);
            created = shaft.Id;
            openingId = shaft.UniqueId;
            var twice = 0.0;
            for (var i = 0; i < ring.Count; i++)
                twice += ring[i].X * ring[(i + 1) % ring.Count].Y - ring[(i + 1) % ring.Count].X * ring[i].Y;
            var squareMetres = Math.Round(Math.Abs(twice) / 2 * 0.09290304, 2).ToString(invariant);
            built = "A shaft from \"" + bottom.Name + "\" (" + mm(bottom.ProjectElevation) + " mm) to \"" + top.Name
                + "\" (" + mm(top.ProjectElevation) + " mm), " + mm(top.ProjectElevation - bottom.ProjectElevation)
                + " mm tall; its outline " + ring.Count + " corners, X " + mm(rx0) + " to " + mm(rx1) + ", Y " + mm(ry0)
                + " to " + mm(ry1) + " mm - " + mm(rx1 - rx0) + " x " + mm(ry1 - ry0) + " mm, " + squareMetres
                + " m2 - read back.";
            findings.Add(built);
            if (baseRead == ElementId.InvalidElementId || topRead == ElementId.InvalidElementId)
                findings.Add("The shaft's Base Constraint and Top Constraint could not be read from its parameters, so "
                    + "its levels are the ones it was made with, not read back.");

            // ---- WHAT IT CUT, MEASURED AFTER --------------------------------------
            // Each slab was fetched AGAIN after the commit, its volume AND its
            // area. Where neither moved, what was read is said - never that
            // nothing was cut.
            Func<double, double, double> lost = (was, now) =>
                double.IsNaN(was) || double.IsNaN(now) ? 0 : was - now;
            Func<double[], string> readAs = pair =>
                (double.IsNaN(pair[1]) ? "area not read" : pair[1].ToString("0.###", invariant) + " m2") + ", "
                + (double.IsNaN(pair[0]) ? "volume not read" : pair[0].ToString("0.###", invariant) + " m3");
            foreach (var id in reached)
            {
                var was = before[id];
                var now = after[id];
                var slab = doc.GetElement(id);
                var name = slab == null ? "an element (id " + id + ")" : called(slab);
                if (lost(was[0], now[0]) > 0.0001 || lost(was[1], now[1]) > 0.0001)
                {
                    slabsCut.Add(id);
                    findings.Add("Cut through " + name + " - " + readAs(was) + " before, " + readAs(now) + " after.");
                }
                else
                {
                    readUnchanged.Add(id);
                    findings.Add("CUT NOT CONFIRMED: " + name + " lies in the shaft's reach and reads the same before "
                        + "and after - " + readAs(now) + ". That does not say it was left whole: read its Area again "
                        + "now, or look in a section.");
                }
            }
            if (reached.Count == 0)
                findings.Add("No floor, roof or ceiling lies in the shaft's reach yet - it will cut the ones drawn there "
                    + "later.");
            findings.AddRange(besideTheEnds);
        }
    }
}
