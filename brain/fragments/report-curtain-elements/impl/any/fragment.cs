// NOT STANDALONE. Assumes `doc`, `elements` and `toleranceMm` are in scope;
// leaves `findings`, `curtainWallsFound`, `curtainSystemsFound`, `panelCount`,
// `mullionCount`, `emptyCells`, `joinedCells`, `notCurtain`, `differentPanelSizes`,
// `panelSizes` and `sizesNotRead` behind.
//
// READ ONLY. Opens no transaction and needs none.
//
// A PANEL IS NOT ALWAYS A `Panel`. A curtain grid cell can hold a BASIC WALL
// instead of a curtain panel family - that is how a solid infill or a spandrel
// is normally modelled - and it comes back from GetPanelIds like any other cell.
// Counting only Panel elements under-reports the wall and makes a glazing
// takeoff look short, so both kinds are counted and the wall-as-panel ones are
// named separately: they are the ones a glass order must NOT include.
//
// AN EMPTY CELL IS A REAL STATE. A cell whose panel was deleted returns an id
// that resolves to nothing. It is a hole in the elevation, reported rather than
// skipped - a skipped null and a solid infill look identical in a count.
//
// MULLIONS ARE GROUPED BY TYPE, WHICH IS WHAT GETS ORDERED. Forty mullions is
// not a purchase order; twelve of one profile and twenty-eight of another is.
//
// VERSION 2 (2026-10-29) - PANEL SIZES. Everything version 1 wrote is still
// written, in the same words and in the same order; the size lines are ADDED -
// one at the end of each wall's block, and one for every wall together as the
// LAST line of all. Nothing else moved.
//
//   MEASURED, NEVER WORKED OUT. A cell's size is the Width and Height Revit
//   gives the element IN the cell - CURTAIN_WALL_PANELS_WIDTH and _HEIGHT, read
//   by Revit's own ids, the two read-only values the Properties palette shows
//   for a curtain panel. It is never taken from the grid's spacing (a wall's
//   end panels and any line added by hand are not the spacing), and never from
//   the panel's TYPE, which is not this cell.
//
//   A SIZE REVIT DOES NOT GIVE IS NOT GUESSED (D-52). A cell whose element has
//   no such value, or one that is not a length above zero, is put in NO size:
//   it is named in `sizesNotRead` with the reason, and the wall's size line
//   says how many. ASSUMPTION for the proof (NEEDS-CHECKING Group JR): whether
//   a BASIC WALL in a cell, and a curtain wall DOOR, carry those two values at
//   all. Either way the answer is honest - sized if Revit gives them, named
//   as not sized if it does not.
//
//   ASSUMPTION for the proof: that the two values are the CELL's size, grid
//   line to grid line, and not the glass inside the mullions. The rig in
//   Group JR has no mullions, so its numbers hold either way; row JR6 measures
//   it on a type that has them.
//
//   AN EMPTY CELL IS IN NO SIZE. There is no element there to measure. It is
//   still counted in `emptyCells` as version 1 counts it, and the wall's size
//   line says it is left out.
//
//   A DOOR OR A BASIC WALL IS SIZED LIKE ANY CELL, AND SAID. A size line reads
//   "4 at 1500 x 3000 mm (1 of them a door)", so the cell is neither hidden
//   nor sold as glass. Anything that is not a Curtain Panels element is named
//   the same way, by its category.
//
//   WITHIN THE TOLERANCE. Two cells are one size when their widths AND their
//   heights each differ by no more than `toleranceMm` - 5 mm when the modeller
//   gives none (the card's `absent:`), 0 for exact. Sizes are sorted, smallest
//   width first, and each cell is compared with its group's FIRST member, not
//   the last one to join, so no group spans more than the tolerance: 1500,
//   1504 and 1508 at 5 mm are two sizes, not one chain. A group whose members
//   differ is printed as the range it covers - "1500-1503 x 3000 mm". Width
//   and height are kept as Revit gives them: 1500 x 3000 and 3000 x 1500 are
//   two sizes, because a unit turned on its side is not the same unit.
//
//   PER WALL AND ACROSS THE WALLS. Each wall's block ends with its own sizes;
//   the last line groups every sized cell of every wall handed in together, so
//   a size shared by two walls is ONE size there. `differentPanelSizes` and
//   `panelSizes` are that across-the-walls answer.
//
// VERSION 3 (2026-11-26, row 5b-2028) - A CURTAIN SYSTEM IS READ TOO. A
// curtain system made By Face on a mass is not a Wall, so version 2 put it in
// notCurtain as "not a wall" - and a question about its panels reached tools
// that CHANGE curtain panels instead, for want of a read that knew it.
//
//   ONE GRID PER FACE. A curtain system holds one CurtainGrid for each face it
//   was made on (`CurtainSystem.CurtainGrids`), and each is read exactly as a
//   curtain wall's one grid is - panels, basic-wall cells, empty cells,
//   mullions by type, grid lines, panel sizes - under its own heading,
//   "'<name>' (id N), curtain system face 1 of 3:". The counts and sizes join
//   the walls' in the same totals.
//
//   A WALL READS AS IT DID. Every line version 2 wrote for a curtain wall is
//   written in the same words and order; the opening line and the last line
//   name curtain systems only when one was handed in, so a run on walls alone
//   answers exactly as version 2 did. An element that is neither a wall nor a
//   curtain system is still named in notCurtain, now "is not a wall or a
//   curtain system".
//
//   ASSUMPTION for the proof (NEEDS-CHECKING Group QU): that
//   `CurtainSystem.CurtainGrids` gives one grid per face on Revit 2020 to the
//   latest, and that a grid's GetPanelIds and GetMullionIds behave as a
//   curtain wall's do. A system whose grids Revit will not give is said so in
//   findings, never counted as empty.
//
// VERSION 4 (2026-12-28, row 5b-2723) - WHICH GRID LINES, AND WHICH ARE PINNED.
// The count of lines stands as it was; under it come the vertical ones and the
// horizontal ones, each with its id, whether it is pinned, and on a straight
// curtain wall where it is - millimetres along the wall from its start, or above
// its base - measured off the grid's own outline exactly as MOVE_CURTAIN_GRID_LINE
// and EDIT_CURTAIN_GRID_SEGMENTS measure `lineAt`, so a number here can be typed
// there. Those two refuse a pinned line, and nothing gave its id. Which way a line
// runs is read off its own curve. On a curved wall or a curtain system's face
// there is no such distance, and the lines are given by id alone.
//
// VERSION 5 (2026-12-28, row 5b-3091) - TWO CELLS JOINED ARE ONE PANEL. When a
// piece of a grid line is taken out, Revit keeps an element for the cell that was
// joined to its neighbour and gives it no width and no height (Revit 2024: 16
// told, 15 on the wall). It is now in `joinedCells`, by id, and not in
// `panelCount`. INFERRED, for the reference names no such state: a curtain panel
// with neither size, on a grid with at least as many pieces taken out as it has
// such panels. Otherwise it is counted and named as not sized, as before.

var findings = new List<string>();
var curtainWallsFound = 0;
// VERSION 3 - curtain systems read, and their face grids. The size of the
// sweep, never a panel found (D-52).
var curtainSystemsFound = 0;
var systemGrids = 0;
var panelCount = 0;
var mullionCount = 0;
var emptyCells = 0;
var joinedCells = 0;
var notCurtain = new List<string>();

// VERSION 2 - what the sizes leave behind.
var differentPanelSizes = 0;
var panelSizes = new List<string>();
var sizesNotRead = new List<string>();

const double MillimetresPerFoot = 304.8;

// Floating-point slack on top of the tolerance, so 0 means "the same to a
// thousandth of a millimetre" rather than "the same bit pattern".
const double SameMm = 0.001;

var invariant = System.Globalization.CultureInfo.InvariantCulture;

// Millimetres the way the answer says them: one decimal at most, a point.
Func<double, string> sayMm = value => Math.Round(value, 1).ToString("0.#", invariant);

// A tolerance that is not a length cannot group anything. Said once, and no
// cell is sized - never a silent fall back to another number.
var tolerance = toleranceMm;
var toleranceUsable = !double.IsNaN(tolerance) && !double.IsInfinity(tolerance) && tolerance >= 0;

var panelsCategory = new ElementId(BuiltInCategory.OST_CurtainWallPanels);
var doorsCategory = new ElementId(BuiltInCategory.OST_Doors);

// One length off the element in the cell, in millimetres - or null. Read off
// the element itself, never its type.
Func<Element, BuiltInParameter, double?> lengthOf = (cell, id) =>
{
    Parameter value = null;
    try { value = cell.get_Parameter(id); } catch (Exception) { value = null; }
    if (value == null || !value.HasValue || value.StorageType != StorageType.Double) return null;
    double feet;
    try { feet = value.AsDouble(); } catch (Exception) { return null; }
    if (double.IsNaN(feet) || double.IsInfinity(feet) || feet <= 0) return null;
    return feet * MillimetresPerFoot;
};

// VERSION 5 - how many pieces of this grid's lines are taken out, which is what
// joins two cells into one.
Func<CurtainGrid, int> segmentsTakenOut = grid =>
{
    var pieces = 0;
    foreach (var id in grid.GetVGridLineIds().Concat(grid.GetUGridLineIds()))
    {
        try { pieces += ((CurtainGridLine)doc.GetElement(id)).SkippedSegmentCurves.Size; }
        catch (Exception) { }
    }
    return pieces;
};

// What a cell is, when it is not a plain curtain panel - "" when it is one.
Func<Element, string> kindOf = cell =>
{
    if (cell is Wall) return "a basic wall";
    Category category = null;
    try { category = cell.Category; } catch (Exception) { category = null; }
    if (category == null || category.Id == panelsCategory) return "";
    if (category.Id == doorsCategory) return "a door";
    return "a " + category.Name + " element";
};

// A range the way it is printed: one number when every member rounds alike.
Func<double, double, string> span = (low, high) =>
    sayMm(low) == sayMm(high) ? sayMm(low) : sayMm(low) + "-" + sayMm(high);

// The sizes, grouped within the tolerance - one line per size, in order of
// width then height. Item1 width, Item2 height, Item3 what the cell is.
Func<List<Tuple<double, double, string>>, List<string>> groupSizes = measured =>
{
    var sorted = measured.OrderBy(m => m.Item1).ThenBy(m => m.Item2).ToList();
    var groups = new List<List<Tuple<double, double, string>>>();
    foreach (var cell in sorted)
    {
        List<Tuple<double, double, string>> home = null;
        foreach (var group in groups)
        {
            if (Math.Abs(cell.Item1 - group[0].Item1) <= tolerance + SameMm
                && Math.Abs(cell.Item2 - group[0].Item2) <= tolerance + SameMm)
            {
                home = group;
                break;
            }
        }
        if (home == null) groups.Add(new List<Tuple<double, double, string>> { cell });
        else home.Add(cell);
    }

    var lines = new List<string>();
    foreach (var group in groups)
    {
        var line = string.Format("{0} at {1} x {2} mm", group.Count,
            span(group.Min(m => m.Item1), group.Max(m => m.Item1)),
            span(group.Min(m => m.Item2), group.Max(m => m.Item2)));

        var kinds = new Dictionary<string, int>();
        foreach (var cell in group)
        {
            if (string.IsNullOrEmpty(cell.Item3)) continue;
            if (kinds.ContainsKey(cell.Item3)) kinds[cell.Item3]++;
            else kinds[cell.Item3] = 1;
        }
        if (kinds.Count > 0)
        {
            var parts = new List<string>();
            foreach (var pair in kinds) parts.Add(string.Format("{0} of them {1}", pair.Value, pair.Key));
            line += " (" + string.Join(", ", parts) + ")";
        }
        lines.Add(line);
    }
    return lines;
};

// Every sized cell of every wall, for the across-the-walls line.
var allSized = new List<Tuple<double, double, string>>();
var allUnsized = 0;

// VERSION 4 - every grid line of one grid, in up to four lines of the answer:
// vertical, horizontal, at an angle, not measured. `path` is a curtain wall's
// location line, null for a curtain system's face. The measuring is
// MOVE_CURTAIN_GRID_LINE's own, so the numbers agree.
Action<CurtainGrid, Curve> readLines = (grid, path) =>
{
    var steep = Math.Cos(doc.Application.AngleTolerance);
    var level = Math.Sin(doc.Application.AngleTolerance);
    var run = path as Line;
    XYZ start = null, flat = null;
    double alongMin = double.MaxValue, zMin = double.MaxValue;
    if (run != null)
    {
        start = run.GetEndPoint(0);
        flat = new XYZ(run.Direction.X, run.Direction.Y, 0);
        flat = flat.GetLength() <= 1e-9 ? null : flat.Normalize();
    }
    if (flat != null)
    {
        try
        {
            foreach (var cell in grid.GetCurtainCells())
            {
                CurveArrArray loops = null;
                try { loops = cell == null ? null : cell.CurveLoops; } catch (Exception) { loops = null; }
                if (loops == null) continue;
                foreach (CurveArray loop in loops)
                    foreach (Curve edge in loop)
                        for (var end = 0; end < 2; end++)
                        {
                            XYZ corner;
                            try { corner = edge.GetEndPoint(end); } catch (Exception) { continue; }
                            alongMin = Math.Min(alongMin, (corner - start).DotProduct(flat));
                            zMin = Math.Min(zMin, corner.Z);
                        }
            }
        }
        catch (Exception) { alongMin = double.MaxValue; }
    }
    var placed = flat != null && alongMin < double.MaxValue && zMin < double.MaxValue;

    var ids = new List<ElementId>();
    try { ids.AddRange(grid.GetVGridLineIds()); ids.AddRange(grid.GetUGridLineIds()); }
    catch (Exception ex)
    {
        findings.Add(string.Format("        the grid lines could not be read: {0}", ex.Message));
        return;
    }

    // 0 vertical, 1 horizontal, 2 at an angle, 3 not measured.
    var byWay = new[] { new List<Tuple<double, string>>(), new List<Tuple<double, string>>(),
        new List<Tuple<double, string>>(), new List<Tuple<double, string>>() };
    foreach (var id in ids)
    {
        var line = doc.GetElement(id) as CurtainGridLine;
        var pin = "";
        try { if (line != null && line.Pinned) pin = ", pinned"; }
        catch (Exception) { pin = ", pinned or not could not be read"; }
        var way = 3;
        var at = 0.0;
        try
        {
            var curve = line.FullCurve;
            var stretch = curve.GetEndPoint(1) - curve.GetEndPoint(0);
            var rise = Math.Abs(stretch.Z) / stretch.GetLength();
            way = double.IsNaN(rise) ? 3 : rise >= steep ? 0 : rise <= level ? 1 : 2;
            var middle = (curve.GetEndPoint(0) + curve.GetEndPoint(1)) / 2.0;
            if (placed && way == 0) at = ((middle - start).DotProduct(flat) - alongMin) * MillimetresPerFoot;
            if (placed && way == 1) at = (middle.Z - zMin) * MillimetresPerFoot;
        }
        catch (Exception) { way = 3; }
        byWay[way].Add(Tuple.Create(at, placed && way < 2
            ? string.Format("{0} (id {1}{2})", sayMm(at), id, pin)
            : string.Format("id {0}{1}", id, pin.Length == 0 ? "" : " (" + pin.Substring(2) + ")")));
    }
    var heads = new[]
    {
        placed ? "vertical, mm from the wall's start: " : "vertical: ",
        placed ? "horizontal, mm above the wall's base: " : "horizontal: ",
        "at an angle: ",
        "which way it runs not read: "
    };
    for (var way = 0; way < 4; way++)
        if (byWay[way].Count > 0)
            findings.Add("        " + heads[way] + string.Join(", ", byWay[way].OrderBy(l => l.Item1)
                .Select(l => l.Item2)));
    if (!placed && ids.Count > 0)
        findings.Add("        no distance along the wall - that is measured on a straight curtain wall only");
};

// VERSION 3 - ONE CURTAIN GRID, read the way version 2 read a curtain wall's:
// a curtain wall's one grid, or one face's grid of a curtain system. `heading`
// is the block's first line; `owner` and `ownerId` name it in sizesNotRead;
// `path` is the wall's location line, null for a face (version 4).
Action<string, string, ElementId, CurtainGrid, Curve> readGrid = (heading, owner, ownerId, grid, path) =>
{
    findings.Add(heading);

    // Panels. Both curtain panels and basic walls used as infill.
    var realPanels = 0;
    var wallPanels = new List<string>();
    var thisEmpty = 0;

    // VERSION 2 - this wall's cells, sized or not.
    var thisSized = new List<Tuple<double, double, string>>();
    var thisUnsized = 0;
    var panelsRead = true;
    // VERSION 5 - the leftovers of joined cells on this grid.
    var joined = new List<string>();
    var takenOut = 0;
    try
    {
        var cells = new List<Element>();
        foreach (var id in grid.GetPanelIds())
        {
            var cell = doc.GetElement(id);
            if (cell == null) thisEmpty++;
            else cells.Add(cell);
        }
        var noSize = cells.Where(c => c is Panel
            && !lengthOf(c, BuiltInParameter.CURTAIN_WALL_PANELS_WIDTH).HasValue
            && !lengthOf(c, BuiltInParameter.CURTAIN_WALL_PANELS_HEIGHT).HasValue).ToList();
        if (noSize.Count > 0) takenOut = segmentsTakenOut(grid);
        // More of them than pieces taken out: some have no size for another
        // reason, and which is not known. They stay counted, as before.
        if (noSize.Count > takenOut) noSize.Clear();

        foreach (var cell in cells)
        {
            if (noSize.Contains(cell)) { joined.Add(cell.Id.ToString()); continue; }

            var asWall = cell as Wall;
            if (asWall != null) wallPanels.Add(asWall.Name);
            else realPanels++;
            panelCount++;

            if (!toleranceUsable) continue;
            var kind = kindOf(cell);
            var width = lengthOf(cell, BuiltInParameter.CURTAIN_WALL_PANELS_WIDTH);
            var height = lengthOf(cell, BuiltInParameter.CURTAIN_WALL_PANELS_HEIGHT);
            if (width.HasValue && height.HasValue)
            {
                thisSized.Add(Tuple.Create(width.Value, height.Value, kind));
                continue;
            }

            thisUnsized++;
            string cellName = "";
            try { cellName = cell.Name; } catch (Exception) { cellName = ""; }
            sizesNotRead.Add(string.Format("'{0}' (id {1}): cell {2}{3}{4} - Revit gives it no {5}, "
                + "so it is in no size",
                owner, ownerId, cell.Id,
                string.IsNullOrEmpty(kind) ? "" : ", " + kind,
                string.IsNullOrEmpty(cellName) ? "" : " '" + cellName + "'",
                !width.HasValue && !height.HasValue ? "panel Width or Height"
                    : (!width.HasValue ? "panel Width" : "panel Height")));
        }
    }
    catch (Exception ex)
    {
        panelsRead = false;
        findings.Add(string.Format("    panels could not be read: {0}", ex.Message));
    }

    emptyCells += thisEmpty;
    findings.Add(string.Format("    {0} curtain panel(s)", realPanels));

    if (wallPanels.Count > 0)
    {
        // Grouped so the order is readable, and named because they are not glass.
        var byName = new Dictionary<string, int>();
        foreach (var name in wallPanels)
        {
            if (byName.ContainsKey(name)) byName[name]++;
            else byName[name] = 1;
        }
        var parts = new List<string>();
        foreach (var pair in byName) parts.Add(string.Format("{0} x {1}", pair.Value, pair.Key));
        findings.Add(string.Format("    {0} cell(s) filled with a BASIC WALL, not a panel - {1}. "
            + "These are not glazing and must not go on a glass order",
            wallPanels.Count, string.Join(", ", parts)));
    }

    if (thisEmpty > 0)
    {
        findings.Add(string.Format("    {0} EMPTY cell(s) - a hole in the elevation where a panel "
            + "was deleted", thisEmpty));
    }

    joinedCells += joined.Count;
    if (joined.Count > 0)
        findings.Add(string.Format("    {0} cell(s) joined to a neighbour, not counted as a panel - id {1}. "
            + "Revit keeps an element there with no width and no height, and {2} piece(s) of this grid's "
            + "lines are taken out", joined.Count, string.Join(", ", joined), takenOut));

    // Mullions, grouped by type - that is what gets ordered.
    try
    {
        var byType = new Dictionary<string, int>();
        foreach (var id in grid.GetMullionIds())
        {
            var mullion = doc.GetElement(id) as Mullion;
            if (mullion == null) continue;
            mullionCount++;

            var type = doc.GetElement(mullion.GetTypeId()) as ElementType;
            var name = type == null ? "<unknown type>" : type.Name;
            if (byType.ContainsKey(name)) byType[name]++;
            else byType[name] = 1;
        }

        if (byType.Count == 0)
        {
            findings.Add("    no mullions - the grid lines carry none");
        }
        else
        {
            foreach (var pair in byType)
            {
                findings.Add(string.Format("    {0} x mullion '{1}'", pair.Value, pair.Key));
            }
        }
    }
    catch (Exception ex)
    {
        findings.Add(string.Format("    mullions could not be read: {0}", ex.Message));
    }

    try
    {
        findings.Add(string.Format("    grid: {0} vertical line(s), {1} horizontal line(s)",
            grid.GetVGridLineIds().Count, grid.GetUGridLineIds().Count));
    }
    catch (Exception) { }
    readLines(grid, path);

    // VERSION 2 - this wall's panel sizes, the last line of its block.
    if (!toleranceUsable) return;
    allSized.AddRange(thisSized);
    allUnsized += thisUnsized;

    var leftOut = new List<string>();
    if (thisUnsized > 0)
        leftOut.Add(string.Format("{0} panel(s) not sized - Revit gave no size for them, each is "
            + "named in sizesNotRead", thisUnsized));
    if (thisEmpty > 0)
        leftOut.Add(string.Format("{0} empty cell(s) in no size - there is no panel there to measure",
            thisEmpty));
    if (!panelsRead)
        leftOut.Add("its panels could not be read, so none was sized");
    var leftOutText = leftOut.Count == 0 ? "" : ". " + string.Join("; ", leftOut);

    if (thisSized.Count == 0)
    {
        findings.Add(string.Format("    panel sizes: none measured{0}",
            leftOutText.Length == 0 ? " - the wall has no panel" : leftOutText));
    }
    else
    {
        var sizes = groupSizes(thisSized);
        findings.Add(string.Format("    panel sizes, width x height within {0} mm: {1} - {2}{3}",
            sayMm(tolerance), sizes.Count, string.Join(", ", sizes), leftOutText));
    }
};

foreach (var element in elements)
{
    // VERSION 3 - a curtain system: each face's grid, read as a wall's grid is.
    var system = element as CurtainSystem;
    if (system != null)
    {
        var grids = new List<CurtainGrid>();
        string gridsWhy = null;
        try
        {
            var set = system.CurtainGrids;
            if (set != null)
                foreach (CurtainGrid one in set)
                    if (one != null) grids.Add(one);
        }
        catch (Exception ex) { gridsWhy = ex.Message; }

        curtainSystemsFound++;
        if (gridsWhy != null || grids.Count == 0)
        {
            findings.Add(string.Format("'{0}' (id {1}), a curtain system: its grids could not be read - {2}",
                system.Name, system.Id, gridsWhy ?? "Revit gave none"));
            continue;
        }
        for (var face = 0; face < grids.Count; face++)
        {
            systemGrids++;
            readGrid(string.Format("'{0}' (id {1}), curtain system face {2} of {3}:",
                system.Name, system.Id, face + 1, grids.Count),
                system.Name, system.Id, grids[face], null);
        }
        continue;
    }

    var wall = element as Wall;
    if (wall == null)
    {
        notCurtain.Add(string.Format("'{0}' is not a wall or a curtain system",
            element == null ? "(nothing)" : element.Name));
        continue;
    }

    CurtainGrid grid = null;
    try { grid = wall.CurtainGrid; }
    catch (Exception) { grid = null; }

    if (grid == null)
    {
        notCurtain.Add(string.Format("'{0}' is a wall but not a CURTAIN wall - its build-up is "
            + "layers, not panels", wall.Name));
        continue;
    }

    curtainWallsFound++;
    Curve wallPath = null;
    try { wallPath = ((LocationCurve)wall.Location).Curve; } catch (Exception) { wallPath = null; }
    readGrid(string.Format("'{0}' (id {1}):", wall.Name, wall.Id), wall.Name, wall.Id, grid, wallPath);
}

// VERSION 3 - curtain systems are named only when one was handed in, so a run
// on walls alone opens exactly as version 2 did.
var readWhat = curtainSystemsFound == 0
    ? string.Format("{0} curtain wall(s)", curtainWallsFound)
    : string.Format("{0} curtain wall(s) and {1} curtain system(s) ({2} face grid(s))",
        curtainWallsFound, curtainSystemsFound, systemGrids);
findings.Insert(0, string.Format("{0}: {1} panel cell(s), {2} mullion(s), {3} empty "
    + "cell(s). {4} of what was handed in was not a curtain wall{5}",
    readWhat, panelCount, mullionCount, emptyCells, notCurtain.Count,
    curtainSystemsFound == 0 ? "" : " or a curtain system"));

// VERSION 2 - every wall together, the last line. Said only when a curtain
// wall was read, so a run on no curtain wall answers exactly as version 1 did.
if (curtainWallsFound > 0 || systemGrids > 0)
{
    var acrossWhat = curtainSystemsFound == 0
        ? string.Format("{0} curtain wall(s)", curtainWallsFound)
        : string.Format("{0} curtain wall(s) and {1} curtain system(s)", curtainWallsFound,
            curtainSystemsFound);
    if (!toleranceUsable)
    {
        var why = string.Format("a tolerance of {0} mm is not a size - give 0 mm or more",
            toleranceMm.ToString(invariant));
        sizesNotRead.Add(why + "; no panel was sized");
        findings.Add("Panel sizes were not read: " + why + ".");
    }
    else
    {
        panelSizes = groupSizes(allSized);
        differentPanelSizes = panelSizes.Count;
        var notSized = allUnsized == 0 && emptyCells == 0 ? ""
            : string.Format(" Not in any size: {0} panel(s) Revit gave no size for, {1} empty cell(s).",
                allUnsized, emptyCells);
        findings.Add(allSized.Count == 0
            ? string.Format("Across the {0}: no panel size measured.{1}",
                acrossWhat, notSized)
            : string.Format("Across the {0}: {1} different panel size(s), width x height "
                + "within {2} mm - {3}.{4}",
                acrossWhat, differentPanelSizes, sayMm(tolerance),
                string.Join(", ", panelSizes), notSized));
    }
}
