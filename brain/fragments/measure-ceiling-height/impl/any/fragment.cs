// NOT STANDALONE. Assumes `elements` (Rooms and/or Spaces), `doc` and
// `includeLinks` are in scope, and leaves `mainCeiling`, `mainHeight`,
// `ceilingsOver`, `heights`, `coverage`, `noCeiling`, `linksSearched` and
// `linkedMatches` behind - and, since version 3, `limitBelowCeiling` and
// `findings`.
//
// READ ONLY, AND THAT COST SOMETHING. See the last section.
//
// A ROOM USUALLY HAS MORE THAN ONE CEILING.
//
// A bulkhead, a soffit over the joinery and the main grid are three ceilings
// over one room at three heights. Taking the first found is how a report quotes
// a 400 mm bulkhead as the room's ceiling height. The MAIN one here is the
// ceiling covering the most of the room in plan, and every ceiling found comes
// back with its own height so the drop and the bulkhead are both visible.
//
// THE HEIGHT IS THE CEILING'S OWN PARAMETER, NOT GEOMETRY.
//
// Height-above-level plus the level's elevation is exact, cheap, and is what
// Revit's own Properties palette shows. Deriving it from a solid gives a second
// figure disagreeing in the last decimal, and two numbers that both look right
// is worse than one that is plainly wrong.
//
// ProjectElevation, NOT Elevation. A level has two heights and only one is in
// the same space as the model's coordinates; on a survey-offset site model the
// other is wrong by exactly that offset, silently.
//
// WHAT THIS DELIBERATELY DOES NOT DO.
//
// The obvious method is to intersect the room's SOLID with the ceilings. A
// room's solid stops at its Upper Limit, and on a great many real models that
// is left just above the room's own level - so the solid stops BELOW the
// ceiling, intersects nothing, and the report says "no ceiling" for a room that
// plainly has one. The known workaround is to raise the upper limit, measure,
// and roll it back.
//
// A FRAGMENT HERE MAY NOT DO THAT. Golden Rule 16: a fragment runs inside a
// transaction it did not open and must not open one, so a change-and-rollback
// would land inside somebody else's batch and take its undo entry with it. A
// read that quietly writes is worse than a read that returns less. The
// plan-overlap test below needs no room solid, so it never meets the trap.
//
// THE COST, STATED RATHER THAN HIDDEN: bounding boxes are axis-aligned, so a
// rotated room over-reports how much of it a ceiling covers, and ranking by
// plan area can choose differently from a volume test where a large thin soffit
// competes with a smaller main grid. `coverage` comes back per ceiling so a
// close call is visible instead of settled in silence.
//
// A ROOM THAT STOPS SHORT OF ITS CEILING IS NAMED (version 3, FRAGMENT-ISSUES
// 5b-1128). The plan-overlap test needs no room solid, but it does stop at the
// top of the room's own box - and that top IS the room's Upper Limit. Measured
// 2026-10-18, Revit 2020: two rooms at the template's default limits under two
// ceilings at 2600 mm answered `ceilingsOver 0` and an empty `mainHeight`, and
// read exactly like rooms with no ceiling at all; with their limit raised to
// Level 2 the same rooms measured. The limit is still the limit - a ceiling
// above it is NOT measured as the room's, because the next storey's ceiling
// lies over the room in plan too and nothing here can tell the two apart. But
// a room with no ceiling inside its limit and one or more over it above that
// limit is now listed in `limitBelowCeiling` and said in `findings`, with the
// room's own height and the lowest such ceiling's, so the modeller can see
// which it is and raise the limit. `noCeiling` still holds it, as before.
//
// ONLY A CEILING HUNG FROM A LEVEL INSIDE THE ROOM'S OWN HEIGHT COUNTS FOR
// THAT. The storey above has ceilings too, and they lie over this room in
// plan: a shaft with no ceiling, under them, would be told to raise its limit
// to reach another storey's ceiling. A ceiling is drawn on a level, so one
// whose own level is at or above the room's upper limit is another storey's
// and is left out of the count; a ceiling-less room under it stays in
// `noCeiling` alone, with nothing said. WHAT THAT LEAVES OUT, stated: a
// ceiling of this storey drawn on a level of its own above the room's limit -
// a "Level 1 Ceiling" level at 2600 over a room that stops at 2438 - is not
// counted either, and that room is not named.
//
// THE CEILINGS ARE USUALLY THE ARCHITECT'S, IN A LINK, AND THEY ARE READ ONLY
// WHEN ASKED FOR - D-59. An MEP model's spaces sit under ceilings it does not
// contain. With `includeLinks` set, every loaded link's ceilings are measured
// the same way - their own height above their own level - carried through
// each placement into THIS model's space, and tested against each room or
// space by the same plan-overlap rule. The main linked ceiling per room is
// TEXT in `linkedMatches`, with its clear height, coverage and type. Every
// dictionary above stays this model's own: they are keyed and valued by ids
// the next step would look up here, and a linked ceiling's id is not one
// (FRAGMENT-ISSUES row 75). NESTED LINKS ARE NOT READ, AND THE ANSWER COUNTS
// THEM. Only model elements are read from a link, never its views or sheets.
//
// VERSION 4 (2026-12-26, row 5b-2342, issue #2122) - ONE CEILING, SEVERAL ROOMS.
// `heights` and `coverage` hold one figure per CEILING, so a ceiling that lies
// over three rooms kept the last room's figures and nothing said so. They still
// do - a caller reads them - and `findings` now gives each room's own height
// and coverage under such a ceiling. `mainHeight` is per room and was always
// right. AND A FAILED READ IS NOT "NO CEILING": a ceiling whose extent or height
// above its level Revit will not give was measured at its level, or skipped; it
// is in `ceilingsNotRead` now and said, and so is a room with no extent.
//
// VERSION 5 (row 5b-2361, issue #2251) - A CEILING THAT ONLY TOUCHES A ROOM IS
// NOT OVER IT. A ceiling whose plan box overlaps the room's edge by under 0.5%
// was still added to `over`, counted, and taken as `best` when nothing else
// covered the room, so a room with no ceiling of its own was reported as having
// its neighbour's ceiling and height. Such a ceiling is now left out of `over`,
// `best`, the room's `ceilingsOver` and the count above the limit. It is named in
// the room's finding instead, as touching the room at its edge. Its `heights` and
// `coverage` are kept as version 4 kept them.

var mainCeiling = new Dictionary<ElementId, ElementId>();
var mainHeight = new Dictionary<ElementId, double>();
var ceilingsOver = new Dictionary<ElementId, IList<ElementId>>();
var heights = new Dictionary<ElementId, double>();
var coverage = new Dictionary<ElementId, double>();
var noCeiling = new List<ElementId>();
// VERSION 3 (5b-1128) - see the header.
var limitBelowCeiling = new List<ElementId>();
var findings = new List<string>();
// VERSION 4 - see the header.
var ceilingsNotRead = new List<ElementId>();
var refusedHere = 0;
var roomsWithoutExtent = new List<ElementId>();
var roomsUnder = new Dictionary<ElementId, List<string>>();

// Collected by CATEGORY, not by the `Ceiling` class. The class IS reachable
// here - measured, not assumed - so this is a choice: a category collector
// catches a ceiling from any family or subclass without a cast, which is what a
// real model contains.
var allCeilings = new FilteredElementCollector(doc)
    .OfCategory(BuiltInCategory.OST_Ceilings)
    .WhereElementIsNotElementType()
    .ToElements();

// Height once per ceiling, not once per room. The underside above the project
// origin: the ceiling's own height-above-level plus that level's elevation.
var undersideOf = new Dictionary<ElementId, double>();
var boxOf = new Dictionary<ElementId, BoundingBoxXYZ>();
// The elevation of the level each ceiling is drawn on - what tells this
// storey's ceiling from the next one's (version 3, see the header).
var levelOfCeiling = new Dictionary<ElementId, double>();
// One millimetre, in feet: a level AT the room's limit is not inside it.
var levelTolerance = 1.0 / 304.8;

foreach (var ceiling in allCeilings)
{
    // All three or none: a height missing its level, or a level missing its
    // height, puts the ceiling on the floor.
    BoundingBoxXYZ box = null;
    double aboveLevel = 0.0;
    double levelElevation = 0.0;
    var readable = false;
    var refusedIt = false;
    try
    {
        box = ceiling.get_BoundingBox(null);
        var p = ceiling.get_Parameter(BuiltInParameter.CEILING_HEIGHTABOVELEVEL_PARAM);
        var level = doc.GetElement(ceiling.LevelId) as Level;
        if (box != null && p != null && p.HasValue && level != null)
        {
            aboveLevel = p.AsDouble();
            levelElevation = level.ProjectElevation;
            readable = true;
        }
    }
    catch (Exception) { readable = false; refusedIt = true; }
    if (!readable) { ceilingsNotRead.Add(ceiling.Id); if (refusedIt) refusedHere++; continue; }

    boxOf[ceiling.Id] = box;
    undersideOf[ceiling.Id] = levelElevation + aboveLevel;
    levelOfCeiling[ceiling.Id] = levelElevation;
}

foreach (var element in elements)
{
    var spatial = element as SpatialElement;
    if (spatial == null) continue;

    BoundingBoxXYZ roomBox = null;
    try { roomBox = spatial.get_BoundingBox(null); } catch { }
    if (roomBox == null) { noCeiling.Add(element.Id); roomsWithoutExtent.Add(element.Id); continue; }

    var roomNameHere = "";
    try { roomNameHere = spatial.Name ?? ""; } catch { }

    double roomFloor = roomBox.Min.Z;
    var over = new List<ElementId>();
    ElementId best = ElementId.InvalidElementId;
    double bestOverlap = 0.0;
    // Ceilings over this room in plan whose underside is above the room's
    // upper limit - counted, never measured as its ceiling (5b-1128).
    var aboveLimit = 0;
    var lowestAboveLimit = double.MaxValue;
    // VERSION 5 (5b-2361): ceilings that only touch this room's edge.
    var touchingHere = new List<string>();

    foreach (var pair in boxOf)
    {
        var box = pair.Value;

        // Overlap in plan only. A ceiling that does not sit over this room in
        // plan is not this room's ceiling whatever its height.
        double wide = Math.Min(roomBox.Max.X, box.Max.X) - Math.Max(roomBox.Min.X, box.Min.X);
        double deep = Math.Min(roomBox.Max.Y, box.Max.Y) - Math.Max(roomBox.Min.Y, box.Min.Y);
        if (wide <= 0.0 || deep <= 0.0) continue;

        // And it has to be ABOVE the floor. Without this a ceiling on the
        // storey below is directly under the room in plan and would be picked.
        double underside;
        if (!undersideOf.TryGetValue(pair.Key, out underside)) continue;
        if (underside <= roomFloor) continue;

        double overlap = wide * deep;
        double roomArea = (roomBox.Max.X - roomBox.Min.X) * (roomBox.Max.Y - roomBox.Min.Y);
        double covered = roomArea > 0.0 ? overlap / roomArea * 100.0 : 0.0;

        // VERSION 5 (5b-2361): a ceiling that only touches the room's edge is not
        // over it - not counted, not above the limit, never the main ceiling. It
        // keeps version 4's `heights` and `coverage` where it lies inside the
        // room's limit, and is named in the room's finding.
        var touchesOnly = covered < 0.5;
        if (touchesOnly)
        {
            if (underside <= roomBox.Max.Z && !heights.ContainsKey(pair.Key))
            {
                heights[pair.Key] = underside - roomFloor;
                coverage[pair.Key] = covered;
            }
            touchingHere.Add(string.Format("ceiling id {0} ({1:0}%)", pair.Key, covered));
            continue;
        }

        // Nor may it be so far above that it belongs to the storey above. The
        // room's own box top is the honest limit: it is where the room stops.
        if (underside > roomBox.Max.Z)
        {
            // Another storey's ceiling - drawn on a level at or above this
            // room's limit - is not this room's to stop short of.
            if (levelOfCeiling[pair.Key] >= roomBox.Max.Z - levelTolerance) continue;
            aboveLimit++;
            if (underside < lowestAboveLimit) lowestAboveLimit = underside;
            continue;
        }

        over.Add(pair.Key);

        // VERSION 4: one figure per ceiling, the last room's (see the header).
        heights[pair.Key] = underside - roomFloor;
        coverage[pair.Key] = covered;

        List<string> under;
        if (!roomsUnder.TryGetValue(pair.Key, out under)) roomsUnder[pair.Key] = under = new List<string>();
        under.Add(string.Format("'{0}' (id {1}) {2:0} mm, {3:0}%", roomNameHere, element.Id,
            (underside - roomFloor) * 304.8, covered));

        if (overlap > bestOverlap) { bestOverlap = overlap; best = pair.Key; }
    }

    if (over.Count == 0)
    {
        noCeiling.Add(element.Id);

        // VERSION 5 (5b-2361): a room that only touches a ceiling says so, and
        // is not given that ceiling as its own.
        if (touchingHere.Count > 0)
            findings.Add(string.Format("'{0}' (id {1}): NO CEILING MEASURED - it only touches {2} at its edge, "
                + "covering under 0.5% of the room in plan, and a ceiling that only touches a room is not its "
                + "ceiling. Its id is in noCeiling", roomNameHere, element.Id,
                string.Join(", ", touchingHere.Take(20))));

        // NOT "NO CEILING" - THE ROOM STOPS SHORT OF ONE (5b-1128).
        if (aboveLimit > 0)
        {
            limitBelowCeiling.Add(element.Id);
            var stoppedName = "";
            try { stoppedName = spatial.Name ?? ""; } catch { }
            findings.Add(string.Format("'{0}' (id {1}): NO CEILING MEASURED - it stops at its upper limit, "
                + "{2:0} mm above its floor, and {3} ceiling(s) drawn on a level inside that height lie over it "
                + "in plan above the limit, the lowest with its underside {4:0} mm above the floor. Raise its "
                + "Upper Limit or Limit Offset to above that ceiling and ask again. A ceiling drawn on a level "
                + "at or above the limit is taken as another storey's and is not counted here",
                stoppedName, element.Id, (roomBox.Max.Z - roomFloor) * 304.8, aboveLimit,
                (lowestAboveLimit - roomFloor) * 304.8));
        }
        continue;
    }

    ceilingsOver[element.Id] = over;
    mainCeiling[element.Id] = best;
    mainHeight[element.Id] = undersideOf[best] - roomFloor;
}

// VERSION 4: a ceiling over several rooms, each room's own figures.
var shared = roomsUnder.Where(pair => pair.Value.Count > 1).ToList();
foreach (var pair in shared.Take(50))
    findings.Add(string.Format("Ceiling id {0} lies over {1} of these rooms. Clear height and how much of the "
        + "room it covers, room by room: {2}{3}. `heights` and `coverage` hold only the last of them",
        pair.Key, pair.Value.Count, string.Join("; ", pair.Value.Take(20)),
        pair.Value.Count > 20 ? "; and " + (pair.Value.Count - 20) + " more" : ""));
if (shared.Count > 50)
    findings.Add(string.Format("{0} more ceiling(s) lie over several of these rooms and are not listed - ask "
        + "for fewer rooms at a time", shared.Count - 50));

if (ceilingsNotRead.Count > 0)
    findings.Add(string.Format("{0} ceiling(s) of this model were NOT MEASURED: {1}{2}. They have no height above "
        + "a level to read, which is normal for an in-place ceiling or one made from a family - measure those in a "
        + "section{3}. A room under one can read as having no ceiling",
        ceilingsNotRead.Count, string.Join(", ", ceilingsNotRead.Take(20).Select(id => id.ToString())),
        ceilingsNotRead.Count > 20 ? " and " + (ceilingsNotRead.Count - 20) + " more" : "",
        refusedHere > 0 ? "; " + refusedHere + " of them Revit REFUSED to read" : ""));
if (roomsWithoutExtent.Count > 0)
    findings.Add(string.Format("{0} room(s) or space(s) were NOT MEASURED - Revit gives no extent for them, as "
        + "for one that is not placed: {1}{2}. They are in `noCeiling`, which does not mean they have none",
        roomsWithoutExtent.Count, string.Join(", ", roomsWithoutExtent.Take(20).Select(id => id.ToString())),
        roomsWithoutExtent.Count > 20 ? " and " + (roomsWithoutExtent.Count - 20) + " more" : ""));

// ---- D-59: the linked ceilings over the same rooms ------------------------

// ---- D-59: which links, only when asked for --------------------------------

var linksSearched = 0;
var linkedMatches = new List<string>();
var linkedTotal = 0;
var nestedLinks = 0;
var linksRefused = 0;
var nestedNotRead = 0;

// One entry per link FILE, keyed by link type - a file placed twice is one
// model placed twice, and counting placements would report a job with four
// links as having nine. LIST_LINKED_MODELS' rule, as REPORT_AREAS applies it.
var linkTypes = new List<ElementId>();
var linkDocs = new List<Document>();
var linkPlacements = new List<List<RevitLinkInstance>>();

if (includeLinks)
{
    foreach (var instance in new FilteredElementCollector(doc)
        .OfClass(typeof(RevitLinkInstance)).Cast<RevitLinkInstance>())
    {
        if (instance == null) continue;

        var typeId = instance.GetTypeId();
        if (typeId == null || typeId == ElementId.InvalidElementId) continue;

        var known = linkTypes.IndexOf(typeId);
        if (known >= 0) { linkPlacements[known].Add(instance); continue; }

        // LOADED IS ESTABLISHED BY ASKING FOR THE DOCUMENT, never by a status.
        Document linked = null;
        try { linked = instance.GetLinkDocument(); }
        catch (Exception) { linksRefused++; continue; }
        if (linked == null) continue;

        linkTypes.Add(typeId);
        linkDocs.Add(linked);
        linkPlacements.Add(new List<RevitLinkInstance> { instance });

        try
        {
            nestedLinks += new FilteredElementCollector(linked)
                .OfClass(typeof(RevitLinkInstance)).GetElementCount();
        }
        catch (Exception) { nestedNotRead++; }
    }
}

var linkBlocked = "";

// Every linked ceiling as a box in THIS model's space and an underside height
// here, with a name for the answer. One entry per placement.
var linkedBoxes = new List<Outline>();
var linkedUndersides = new List<double>();
var linkedNames = new List<string>();
// Each linked ceiling's own level, carried here like its underside.
var linkedLevels = new List<double>();

for (var i = 0; i < linkDocs.Count; i++)
{
    var linked = linkDocs[i];
    var count = 0;
    var notReadHere = 0;
    var placementsNotRead = 0;
    var ceilingsRefused = false;
    IList<Element> ceilings = new List<Element>();
    try
    {
        ceilings = new FilteredElementCollector(linked)
            .OfCategory(BuiltInCategory.OST_Ceilings).WhereElementIsNotElementType().ToElements();
    }
    catch (Exception) { ceilingsRefused = true; }

    foreach (var placement in linkPlacements[i])
    {
        Transform placed = null;
        try { placed = placement.GetTotalTransform(); } catch (Exception) { placed = null; }
        if (placed == null) { placementsNotRead++; continue; }

        foreach (var ceiling in ceilings)
        {
            // All three or none, as for this model's own.
            BoundingBoxXYZ box = null;
            double aboveLevel = 0.0;
            double levelElevation = 0.0;
            var readable = false;
            try
            {
                box = ceiling.get_BoundingBox(null);
                var p = ceiling.get_Parameter(BuiltInParameter.CEILING_HEIGHTABOVELEVEL_PARAM);
                var level = linked.GetElement(ceiling.LevelId) as Level;
                if (box != null && p != null && p.HasValue && level != null)
                {
                    aboveLevel = p.AsDouble();
                    levelElevation = level.ProjectElevation;
                    readable = true;
                }
            }
            catch (Exception) { readable = false; }
            if (!readable) { notReadHere++; continue; }

            // The box's eight corners, carried here.
            var low = new XYZ(double.MaxValue, double.MaxValue, double.MaxValue);
            var high = new XYZ(double.MinValue, double.MinValue, double.MinValue);
            foreach (var x in new[] { box.Min.X, box.Max.X })
                foreach (var y in new[] { box.Min.Y, box.Max.Y })
                    foreach (var z in new[] { box.Min.Z, box.Max.Z })
                    {
                        var corner = placed.OfPoint(new XYZ(x, y, z));
                        low = new XYZ(Math.Min(low.X, corner.X), Math.Min(low.Y, corner.Y), Math.Min(low.Z, corner.Z));
                        high = new XYZ(Math.Max(high.X, corner.X), Math.Max(high.Y, corner.Y), Math.Max(high.Z, corner.Z));
                    }

            var typeName = "";
            try
            {
                var type = linked.GetElement(ceiling.GetTypeId()) as ElementType;
                if (type != null) typeName = type.Name;
            }
            catch { }

            linkedBoxes.Add(new Outline(low, high));
            linkedUndersides.Add(placed.OfPoint(new XYZ(0, 0, levelElevation + aboveLevel)).Z);
            linkedLevels.Add(placed.OfPoint(new XYZ(0, 0, levelElevation)).Z);
            linkedNames.Add(string.Format("{0} - Ceilings '{1}' (id {2} in the link)",
                linked.Title, typeName, ceiling.Id));
            count++;
        }
    }
    linksSearched++;
    linkedMatches.Add(string.Format("{0}: {1}{2}{3}", linked.Title,
        ceilingsRefused ? "its ceilings were NOT READ - Revit would not give them"
            : count + " ceiling placement(s) read",
        notReadHere > 0 ? string.Format("; {0} NOT read - no height above a level, normal for an in-place "
            + "or family ceiling",
            notReadHere) : "",
        placementsNotRead > 0 ? string.Format("; {0} placement(s) of the link would not say where they are and "
            + "were NOT read", placementsNotRead) : ""));
}

foreach (var element in linkDocs.Count > 0 ? elements : new List<Element>())
{
    var spatial = element as SpatialElement;
    if (spatial == null) continue;
    BoundingBoxXYZ roomBox = null;
    try { roomBox = spatial.get_BoundingBox(null); } catch { }
    if (roomBox == null) continue;

    var roomFloor = roomBox.Min.Z;
    var roomArea = (roomBox.Max.X - roomBox.Min.X) * (roomBox.Max.Y - roomBox.Min.Y);
    var best = -1;
    var bestOverlap = 0.0;
    var over = 0;
    // The same count as the host's, for the linked ceilings (5b-1128).
    var aboveLimit = 0;
    var lowestAboveLimit = double.MaxValue;
    // VERSION 5 (5b-2361): linked ceilings that only touch this room's edge.
    var touchingLinked = 0;
    for (var c = 0; c < linkedBoxes.Count; c++)
    {
        var box = linkedBoxes[c];
        var wide = Math.Min(roomBox.Max.X, box.MaximumPoint.X) - Math.Max(roomBox.Min.X, box.MinimumPoint.X);
        var deep = Math.Min(roomBox.Max.Y, box.MaximumPoint.Y) - Math.Max(roomBox.Min.Y, box.MinimumPoint.Y);
        if (wide <= 0.0 || deep <= 0.0) continue;
        var underside = linkedUndersides[c];
        if (underside <= roomFloor) continue;
        // VERSION 5 (5b-2361): under 0.5% of the room in plan is touching, not over
        // it - the same rule as the host's.
        var coveredLinked = roomArea > 0.0 ? wide * deep / roomArea * 100.0 : 0.0;
        if (coveredLinked < 0.5) { touchingLinked++; continue; }
        if (underside > roomBox.Max.Z)
        {
            if (linkedLevels[c] >= roomBox.Max.Z - levelTolerance) continue;
            aboveLimit++;
            if (underside < lowestAboveLimit) lowestAboveLimit = underside;
            continue;
        }
        over++;
        if (wide * deep > bestOverlap) { bestOverlap = wide * deep; best = c; }
    }

    var roomName = "";
    try { roomName = spatial.Name ?? ""; } catch { }
    if (best < 0)
    {
        linkedMatches.Add(aboveLimit > 0
            ? string.Format("  '{0}' (id {1}): no linked ceiling inside its upper limit, {2:0} mm above its "
                + "floor - {3} linked ceiling(s) drawn on a level inside that height lie over it in plan above "
                + "the limit, the lowest {4:0} mm above the floor; raise its Upper Limit or Limit Offset to "
                + "above that ceiling and ask again", roomName, element.Id,
                (roomBox.Max.Z - roomFloor) * 304.8, aboveLimit, (lowestAboveLimit - roomFloor) * 304.8)
            : string.Format("  '{0}' (id {1}): no linked ceiling over it", roomName, element.Id)
              + (touchingLinked > 0
                  ? string.Format(" - {0} linked ceiling(s) only touch its edge, and are not over it", touchingLinked)
                  : ""));
        continue;
    }
    linkedTotal++;
    linkedMatches.Add(string.Format("  '{0}' (id {1}): {2:0} mm clear under {3}, covering {4:0}% in plan"
        + "{5}", roomName, element.Id, (linkedUndersides[best] - roomFloor) * 304.8, linkedNames[best],
        roomArea > 0.0 ? bestOverlap / roomArea * 100.0 : 0.0,
        over > 1 ? string.Format("; {0} linked ceilings over it in all", over) : ""));
}

// THE ANSWER SAYS WHAT IT READ. Asked-and-found, asked-and-none-loaded and not
// asked read differently on purpose - D-59's own worked example.
if (!includeLinks)
    linkedMatches.Insert(0, "Host model only - links not read");
else if (linkBlocked.Length > 0)
    linkedMatches.Insert(0, linkBlocked);
else if (linksSearched == 0)
    linkedMatches.Insert(0, linksRefused > 0
        ? "Links asked for, NONE read - host only"
        : "Links asked for, NONE loaded - host only");
else
    linkedMatches.Insert(0, string.Format("{0} link(s) read: {1} room(s) or space(s) under a linked ceiling, NOT selected",
        linksSearched, linkedTotal));

if (includeLinks && nestedLinks > 0)
    linkedMatches.Add(string.Format("{0} link placement(s) nested inside those links were NOT "
        + "read", nestedLinks));
if (linksRefused > 0)
    linkedMatches.Add(string.Format("{0} link placement(s) would NOT give their model, so their ceilings are "
        + "not in this answer", linksRefused));
if (nestedNotRead > 0)
    linkedMatches.Add(string.Format("{0} of those links would not say whether others are nested inside them",
        nestedNotRead));

if (linksSearched > 0)
    linkedMatches.Add("What a link holds is reported here as text only - nothing from a link "
        + "is carried to the next step, which would look it up in this model");
