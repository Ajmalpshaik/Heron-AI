// NOT STANDALONE. Assumes `doc`, `levelId`, `placeKind`, `phaseId`,
// `planViewId`, `points`, `areaPlanName`, `names` and `numbers` are in scope;
// leaves `created`, `refused`, `unbounded`, `untagged`, `pointsRefused`,
// `refusedPoints`, `notKept`, `notNamed` and `phaseUsed` behind.
//
// VERSION 9 (2026-12-28, row 5b-2974) - THE PHASE REFUSAL NAMES THE PHASES. It said
// only "name the phase". Now it lists the model's phases and the one the view in
// front shows, and a model with one phase only has it taken, in `phaseUsed`.
//
// VERSION 7 (2026-12-27, issue #2189) - ROOMS AND SPACES AT POINTS TAKE `names`
// AND `numbers` TOO, in point order, by the rules areas have: an empty value
// leaves Revit's, more values than points is refused, and one that does not read
// back undoes the call. NEW, FOR ROOMS AND SPACES: a number typed twice, or one
// a room of the same phase already has (a space's is checked against spaces), is
// refused before anything is placed - Revit only warns of it. Without points they
// are still refused: which area Revit fills first is its own. Areas, and a call
// with no names or numbers, are version 6's.
//
// VERSION 6 (2026-12-21) - AN EMPTY NAME KEEPS ITS PLACE. `names` "Office,,Store"
// for three areas says "leave the second as Revit has it", as the card
// promises; versions 3 to 5 dropped the empty value, so Store went on the
// SECOND area and the third kept Revit's name. The same for `numbers`. Empty
// values at the END still say nothing.
//
// VERSION 5 (2026-12-04) - rows 5b-1363 and 5b-1365: the two findings on
// spaces placed without tags name TAG_ELEMENTS_IN_VIEW, the live tag tool;
// they named TAG_ROOMS, retired into it on 2026-11-01. Words only.
//
// VERSION 4 (2026-12-03) - rows 5b-1113 and 5b-1118, the owner's answer on
// GitHub issue #923 ("accept every recommendation ... as written": repair
// both together, so one Revit run proves both). ROOMS IN EVERY AREA OF A
// LEVEL ONLY:
//
//   A LEVEL WITH NO PLAN VIEW IS REFUSED BY NAME (5b-1113). Revit's NewRooms2
//   threw "level Parameter name: Level is not associated to a plan view" on a
//   level CREATE_LEVEL made (measured 2026-10-18, Revit 2020), and the reply
//   named an argument instead of the fix. Now the level's own plan is asked
//   for first (Level.FindAssociatedPlanViewId, Revit's own answer) and, with
//   none, nothing is placed and the reply says to make a floor plan of it.
//
//   A ROOM THIS CALL JUST MADE THAT COMES OUT UNBOUNDED IS NOT KEPT (5b-1118).
//   On a level whose enclosed areas already had rooms, NewRooms2 made two more,
//   both with no area (measured 2026-10-18, Revit 2020). They are deleted in
//   the same transaction, `notKept` says how many, and with none left the
//   reply says every enclosed area already has a room. ROOMS ALREADY IN THE
//   MODEL ARE NEVER TOUCHED - only ids this call's NewRooms2 returned are
//   deleted. Rooms or spaces AT POINTS keep version 2's rule: one with no area
//   is kept and named in `unbounded`, because the point was chosen.
//
// VERSION 3 (2026-11-01) - PLACE_AREAS MERGED IN. A THIRD KIND, `area`:
// Revit's Area tool for many at once. One area at each point, placed with
// NewArea in an AREA PLAN CHOSEN BY NAME (`areaPlanName`, matched as the
// Project Browser shows it, never a floor plan), each inside a region the
// area boundary lines enclose; `names` and `numbers`, comma separated, go on
// in the same order as the points, and an empty value leaves Revit's. What
// that card had, all of it here:
//
//   AN AREA PLACED WHERE NO BOUNDARY ENCLOSES IT HAS NO SIZE. Everything is
//   placed, Revit regenerates once, and each is measured; one with no size is
//   named in `unbounded` (that card's `unenclosed`), left for the modeller.
//
//   A POINT REVIT REFUSES is counted in `pointsRefused` and named in
//   `refusedPoints`, the others still placed - that card's rule and this
//   card's. A point of two numbers - "x,y" - is taken, as that card took it.
//
//   AN AREA HAS NO PHASE. The phase requirement is for rooms and spaces only,
//   and is unchanged for them: `phaseId` may now be left out ("none"), and a
//   room or a space with none named is still refused. The KIND must still be
//   said - an area is never inferred from an area plan being named.
//
//   NEW FOR THE MERGE, THE SAFER SIDE: a name or a number that does not read
//   back as given undoes the whole call (that card set them and did not look);
//   a level named that is not the area plan's own is refused; names or
//   numbers handed in for rooms or spaces were refused rather than ignored,
//   until version 7 put them on.
//
// VERSION 2 (2026-11-01) - PLACE_ROOM_AT_POINT MERGED IN. As well as one in
// every enclosed area, a room or a space can now go AT THE POINTS CHOSEN -
// `points`, "x,y,z; x,y,z" in millimetres, only the plan position used, the
// level deciding the height. What that card had, and its rules made safer:
//
//   A POINT OUTSIDE AN ENCLOSED REGION STILL MAKES A ROOM, with no area and
//   no error from Revit. So everything is placed, Revit regenerates once, and
//   each is measured: one with no area is named in `unbounded`.
//
//   A POINT REVIT REFUSES IS COUNTED in `pointsRefused`, named in
//   `refusedPoints`, and the
//   other points are still placed - that card's rule.
//
//   THE PHASE AND THE KIND ARE REQUIRED AT A POINT TOO - this card's rules,
//   the safer ones. PLACE_ROOM_AT_POINT used the calls that take no phase.
//   A space goes in with its phase named (NewSpace with a Phase). A room has
//   no call that takes a point AND a phase, so it is placed at the point and
//   its phase READ BACK; one that came out in another phase undoes the whole
//   call - which phase Revit gives it is NEEDS REAL REVIT.
//
//   NO PLAN VIEW IS NEEDED AT A POINT. NewSpace with a point takes none;
//   only filling every area of a level from a plan does.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16) and does not open one.
//
// ROOMS AND SPACES ARE NOT PLACED THE SAME WAY, and this fragment was written
// assuming they were. The compile gate refused it on all eight releases:
//
//   NewRooms2(Level)                  a room needs only the level
//   NewSpaces2(Level, Phase, View)    a space needs a PHASE and a PLAN VIEW
//
// Identical on 2020 and on 2026, so it is not a version difference - it is what
// the two elements ARE. A space belongs to a phase and is placed from a view; a
// room can be placed without either being named. Worth keeping as a modelling
// fact and not just as a signature.
//
// THE PHASE IS ASKED FOR EITHER WAY. Rooms have the shorter overload, and using
// it takes the document's current phase silently - which on a refurbishment job
// puts every room in "Existing" when the work is "New Construction", and every
// room-based schedule then reports on the wrong half of the building. So the
// phase is required and the two-argument overload is used for rooms too.
//
// ROOM OR SPACE IS ASKED FOR, NEVER GUESSED. They look identical on a plan and
// do different jobs: the architect's model carries Rooms, MEP loads and airflow
// run on Spaces. Placing the wrong kind gives a drawing that looks finished and
// a load calculation with nothing to run on.
//
// AN UNBOUNDED RESULT IS THE USEFUL HALF OF THE ANSWER. A room that comes out
// "Not Enclosed" is a GAP IN THE WALLS - and the same gap is why the room next
// door came out enormous, because Revit ran the boundary through it and
// swallowed the corridor. That list is a snag list.

var created = new List<ElementId>();
var unbounded = new List<ElementId>();
string refused = null;
string untagged = null;
// VERSION 2, from PLACE_ROOM_AT_POINT.
int pointsRefused = 0;
string refusedPoints = "";
var refusedAt = new List<string>();
var placedFrom = new Dictionary<int, ElementId>();   // what stands at each point, by its place in the list
// VERSION 4 (row 5b-1118). How many rooms this call made and did not keep.
string notKept = "";
// VERSION 8. The points that got no name or no number where some were given.
string notNamed = "";
var fillRooms = false;

// THE POINTS, IF ANY WERE CHOSEN - three real numbers in millimetres inside
// 100 km each, to feet. Only the plan position is used.
var pointsText = (points ?? "").Trim();
var atPoints = pointsText.Length > 0 && !string.Equals(pointsText, "none", StringComparison.OrdinalIgnoreCase);
var chosen = new List<XYZ>();
string pointProblem = null;
if (atPoints)
{
    foreach (var piece in pointsText.Split(';'))
    {
        var one = piece.Trim();
        if (one.Length == 0) continue;
        var bits = one.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
        var v = new double[3];
        // Version 3: two numbers are taken too, as PLACE_AREAS took them -
        // only the plan position is used either way.
        var ok = bits.Length == 3 || bits.Length == 2;
        for (var i = 0; ok && i < bits.Length; i++)
            ok = double.TryParse(bits[i].Trim(), System.Globalization.NumberStyles.Float,
                                 System.Globalization.CultureInfo.InvariantCulture, out v[i])
                 && !double.IsNaN(v[i]) && !double.IsInfinity(v[i]) && Math.Abs(v[i]) <= 100000000.0;
        if (!ok)
        {
            pointProblem = "\"" + one + "\" is not a point - two or three numbers in MILLIMETRES, with a "
                + "semicolon between points: \"3000,2000,0; 9000,2000,0\"";
            break;
        }
        chosen.Add(new XYZ(v[0] / 304.8, v[1] / 304.8, v[2] / 304.8));
    }
    if (pointProblem == null && chosen.Count == 0)
        pointProblem = "points were asked for and none was given";
}

// What was placed, measured below whichever kind it was.
ICollection<ElementId> placed = null;

var kind = (placeKind ?? "").Trim().ToLowerInvariant();

var wantSpaces = kind.Contains("space");
var wantRooms = kind.Contains("room");
// VERSION 3, from PLACE_AREAS.
var wantAreas = kind.Contains("area");
var kindsSaid = (wantSpaces ? 1 : 0) + (wantRooms ? 1 : 0) + (wantAreas ? 1 : 0);

// Left out ("none"), either one is InvalidElementId and reads back null.
var level = levelId == null || levelId == ElementId.InvalidElementId ? null : doc.GetElement(levelId) as Level;
var phase = phaseId == null || phaseId == ElementId.InvalidElementId ? null : doc.GetElement(phaseId) as Phase;

// VERSION 9 (row 5b-2974). The phases this model has, in their own order. With one
// there is nothing to choose: it is taken and said. With more, the refusal names
// them and the one the view in front shows. One named that is not here is never
// replaced.
string phaseUsed = "";
var phaseChoice = "";
if (phase == null && !wantAreas && kindsSaid == 1)
{
    var phasesHere = doc.Phases.Cast<Phase>().ToList();
    if (phasesHere.Count == 1 && (phaseId == null || phaseId == ElementId.InvalidElementId))
    {
        phase = phasesHere[0];
        phaseUsed = "No phase was named, and '" + phase.Name + "' is the only one in this model, so it was used";
    }
    else if (phasesHere.Count > 0)
    {
        phaseChoice = " This model has: " + string.Join(", ", phasesHere.Select(p => "'" + p.Name + "'")) + ".";
        try
        {
            var front = doc.ActiveView;
            var shows = front == null ? null : front.get_Parameter(BuiltInParameter.VIEW_PHASE);
            var shown = shows == null ? null : doc.GetElement(shows.AsElementId()) as Phase;
            if (shown != null)
                phaseChoice += " The view in front, '" + front.Name + "', shows '" + shown.Name + "' - likely the one meant.";
        }
        catch (Exception) { }
    }
}

// VERSION 3. Names and numbers in point order; "none" or empty is none, which
// leaves Revit's. VERSION 6: an empty value between two commas is
// kept, so the values after it stay with their own points. VERSION 8: a list with
// a semicolon in it is parted there and nowhere else, so a name may hold a comma;
// "Office; Store; Pantry" went on the first room as one name (Revit 2024, 2026-12-27).
// ---- RUN ALONE: begin (tests/test_wall_floor_room_tools.py)
Func<string, List<string>> commaList = text =>
{
    var whole = (text ?? "").Trim();
    if (whole.Length == 0 || string.Equals(whole, "none", StringComparison.OrdinalIgnoreCase)) return new List<string>();
    var each = whole.Split(whole.Contains(";") ? ';' : ',').Select(value => value.Trim()).ToList();
    while (each.Count > 0 && each[each.Count - 1].Length == 0) each.RemoveAt(each.Count - 1);
    return each;
};
// VERSION 7. Why these names and numbers cannot go on rooms or spaces at this
// many points, or null. `used` holds the numbers already taken in the phase.
Func<List<string>, List<string>, int, ICollection<string>, string, string> labelProblem =
    (namesGiven, numbersGiven, count, used, plural) =>
{
    if (namesGiven.Count > count || numbersGiven.Count > count)
        return string.Format("{0} point(s), {1} name(s) and {2} number(s) were given - names and numbers go on "
            + "in point order, so there cannot be more of them than points. Nothing was placed",
            count, namesGiven.Count, numbersGiven.Count);
    var given = numbersGiven.Where(value => value.Length > 0).ToList();
    var twice = given.GroupBy(value => value).Where(group => group.Count() > 1).Select(group => group.Key).ToList();
    if (twice.Count > 0)
        return "the number " + string.Join(", ", twice) + " was given more than once. Nothing was placed";
    var taken = given.Where(value => used.Contains(value)).ToList();
    if (taken.Count > 0)
        return "other " + plural + " in this phase already have the number " + string.Join(", ", taken)
            + ", and two with one number cannot be told apart in a schedule. Nothing was placed";
    return null;
};
// Numbers on ones whose phase Revit does not give: whether they clash is not
// known, so a match is a refusal in words and never a pass in silence.
Func<List<string>, ICollection<string>, string, string> unsureProblem = (numbersGiven, unread, plural) =>
{
    var maybe = numbersGiven.Where(value => value.Length > 0 && unread.Contains(value)).ToList();
    return maybe.Count == 0 ? null
        : plural + " whose phase could not be read already have the number " + string.Join(", ", maybe)
            + ", so whether it is free in this phase is not known. Give another number. Nothing was placed";
};
// VERSION 8. Which points got no name, and which no number, where some were given.
// `standing` is the place in the list, from 0, of each point something stands at: a
// point Revit refused has nothing to name, and is said among the refused ones.
Func<List<string>, List<string>, List<int>, string> notGiven = (namesGiven, numbersGiven, standing) =>
{
    var said = new List<string>();
    foreach (var one in new[] { new { word = "name", given = namesGiven }, new { word = "number", given = numbersGiven } })
    {
        if (one.given.Count == 0) continue;
        var without = standing.Where(i => i >= one.given.Count || one.given[i].Length == 0).ToList();
        if (without.Count > 0)
            said.Add("No " + one.word + " was given for point(s) " + string.Join(", ", without.Select(i => (i + 1).ToString()))
                + ", so Revit's own stands there");
    }
    return string.Join(". ", said);
};
// ---- RUN ALONE: end
var nameList = commaList(names);
var numberList = commaList(numbers);
string labelWhy = null;
// VERSION 7. The phase a room or space already there is in: its own Phase Id,
// else its Phase. InvalidElementId when Revit gives neither.
Func<SpatialElement, ElementId> phaseOf = there =>
{
    foreach (var name in new[] { BuiltInParameter.ROOM_PHASE_ID, BuiltInParameter.ROOM_PHASE })
    {
        var held = there.get_Parameter(name);
        if (held != null && held.StorageType == StorageType.ElementId && held.AsElementId() != ElementId.InvalidElementId)
            return held.AsElementId();
    }
    return ElementId.InvalidElementId;
};
// The numbers already on the rooms or spaces of one phase.
Func<ElementId, HashSet<string>> numbersIn = which => new HashSet<string>(new FilteredElementCollector(doc)
    .OfCategory(wantSpaces ? BuiltInCategory.OST_MEPSpaces : BuiltInCategory.OST_Rooms)
    .WhereElementIsNotElementType().OfType<SpatialElement>().Where(there => phaseOf(there) == which).Select(there => there.Number ?? ""));
var planText = (areaPlanName ?? "").Trim();
if (string.Equals(planText, "none", StringComparison.OrdinalIgnoreCase)) planText = "";

if (kindsSaid == 0)
{
    refused = "say which - rooms, spaces or areas. Rooms and spaces look the same on a plan "
            + "and are different elements: MEP loads and airflow run on SPACES, and placing "
            + "rooms instead gives a drawing that looks finished with nothing to "
            + "calculate on. Areas go in an area plan, for the area schemes";
}
else if (kindsSaid > 1)
{
    refused = "rooms, spaces and areas are placed separately - ask for one, then the other";
}
else if (!wantAreas && !atPoints && (nameList.Count > 0 || numberList.Count > 0))
{
    // VERSION 7. In every area of a level Revit chooses the order, so which
    // room a name would land on is not known.
    refused = "names and numbers go on in the order of the POINTS, and none were given - in every area of a "
            + "level Revit chooses which is made first. Give a point inside each room (points), or leave the "
            + "names and numbers out. Nothing was placed";
}
else if (wantAreas)
{
    // ---- VERSION 3: AREAS, PLACE_AREAS' JOB -----------------------------
    // An AREA PLAN chosen by name - never a floor plan of the same name.
    ViewPlan areaPlan = null;
    if (planText.Length > 0)
    {
        foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(ViewPlan)))
        {
            var candidate = element as ViewPlan;
            if (candidate != null && !candidate.IsTemplate && candidate.ViewType == ViewType.AreaPlan
                && string.Equals(candidate.Name, planText, StringComparison.OrdinalIgnoreCase)) { areaPlan = candidate; break; }
        }
    }

    if (planText.Length == 0)
        refused = "areas are placed in an AREA PLAN - name it (areaPlanName). Nothing was placed";
    else if (areaPlan == null)
        refused = "No area plan is named \"" + planText + "\". Nothing was placed";
    else if (levelId != null && levelId != ElementId.InvalidElementId
             && (level == null || areaPlan.GenLevel == null || level.Id != areaPlan.GenLevel.Id))
        refused = "the level named is not the level of the area plan \"" + areaPlan.Name + "\" - an area is "
                + "placed on its area plan's own level. Leave the level out, or name that plan's. Nothing was placed";
    else if (!atPoints)
        refused = "areas are placed AT POINTS - one inside each region the area boundary lines enclose. "
                + "Nothing was placed";
    else if (pointProblem != null)
        refused = pointProblem + ". Nothing was placed";
    else if (nameList.Count > chosen.Count || numberList.Count > chosen.Count)
        // Names and numbers go on in point order; more of them than points
        // means the two lists do not line up, and a guess would misname.
        refused = string.Format("{0} point(s), {1} name(s) and {2} number(s) were given - names and numbers go on "
                + "in point order, so there cannot be more of them than points. Nothing was placed",
                chosen.Count, nameList.Count, numberList.Count);
    else
    {
        var one = new List<ElementId>();
        var wrongLabel = new List<string>();
        for (var i = 0; i < chosen.Count; i++)
        {
            var where = new UV(chosen[i].X, chosen[i].Y);
            var label = string.Format("point {0} ({1:0}, {2:0})", i + 1, chosen[i].X * 304.8, chosen[i].Y * 304.8);
            Area made = null;
            try { made = doc.Create.NewArea(areaPlan, where); }
            catch (Exception failure) { refusedAt.Add(label + " - " + failure.Message); made = null; }
            if (made == null)
            {
                pointsRefused++;
                if (refusedAt.Count < pointsRefused) refusedAt.Add(label + " - Revit placed nothing");
                continue;
            }
            one.Add(made.Id);
            placedFrom[i] = made.Id;

            // Name and number in point order, READ BACK: one that does not
            // read as given undoes the call (below).
            if (i < nameList.Count && nameList[i].Length > 0)
            {
                var named = made.get_Parameter(BuiltInParameter.ROOM_NAME);
                if (named != null && !named.IsReadOnly) named.Set(nameList[i]);
                if (named == null || named.AsString() != nameList[i])
                    wrongLabel.Add(label + " did not take the name '" + nameList[i] + "'");
            }
            if (i < numberList.Count && numberList[i].Length > 0)
            {
                made.Number = numberList[i];
                if (made.Number != numberList[i])
                    wrongLabel.Add(label + " did not take the number '" + numberList[i] + "'");
            }
        }
        if (wrongLabel.Count > 0)
            throw new InvalidOperationException("Areas placed in \"" + areaPlan.Name + "\": "
                + string.Join("; ", wrongLabel) + ". An area named or numbered wrongly reports under the wrong "
                + "name in every area schedule, so nothing this call did is kept");
        placed = one;
    }
}
else if (level == null)
{
    refused = levelId == null || levelId == ElementId.InvalidElementId
        ? "name the level - rooms and spaces are placed level by level"
        : "that is not a level in this project, and these are placed level by level";
}
else if (phase == null)
{
    refused = "name the phase." + phaseChoice + " Taking the document's current one silently puts every "
            + "room into Existing on a refurbishment job, and every room-based schedule "
            + "then reports on the wrong half of the building";
}
else if (pointProblem != null)
{
    refused = pointProblem + ". Nothing was placed";
}
else if ((nameList.Count > 0 || numberList.Count > 0)
         && (labelWhy = labelProblem(nameList, numberList, chosen.Count, numbersIn(phase.Id), wantSpaces ? "spaces" : "rooms")
                ?? unsureProblem(numberList, numbersIn(ElementId.InvalidElementId), wantSpaces ? "spaces" : "rooms")) != null)
{
    // VERSION 7 - said before anything is placed.
    refused = labelWhy;
}
else
{
    if (atPoints)
    {
        // VERSION 2, PLACE_ROOM_AT_POINT'S JOB - one at each point chosen.
        var one = new List<ElementId>();
        var wrongPhase = new List<string>();
        var wrongLabel = new List<string>();
        for (var i = 0; i < chosen.Count; i++)
        {
            var where = new UV(chosen[i].X, chosen[i].Y);
            var label = string.Format("point {0} ({1:0}, {2:0})", i + 1, chosen[i].X * 304.8, chosen[i].Y * 304.8);
            Element made = null;
            try
            {
                made = wantSpaces
                    ? (Element)doc.Create.NewSpace(level, phase, where)
                    : (Element)doc.Create.NewRoom(level, where);
            }
            catch (Exception failure)
            {
                refusedAt.Add(label + " - " + failure.Message);
                made = null;
            }
            if (made == null)
            {
                pointsRefused++;
                if (refusedAt.Count < pointsRefused) refusedAt.Add(label + " - Revit placed nothing");
                continue;
            }
            one.Add(made.Id);
            placedFrom[i] = made.Id;

            // A ROOM HAS NO CALL THAT TAKES A POINT AND A PHASE, so its phase is
            // read back, and one in another phase undoes the call (below).
            if (!wantSpaces)
            {
                var held = made.get_Parameter(BuiltInParameter.ROOM_PHASE_ID);
                var heldId = held == null ? ElementId.InvalidElementId : held.AsElementId();
                if (heldId != phase.Id)
                {
                    var other = heldId == ElementId.InvalidElementId ? null : doc.GetElement(heldId);
                    wrongPhase.Add(string.Format("{0} came out in phase '{1}'", label,
                        other == null ? "none Revit names" : other.Name));
                }
            }

            // VERSION 7. Name and number by the POINT's own place in the list,
            // so a point Revit refused does not move the ones after it.
            var spatial = made as SpatialElement;
            if (i < nameList.Count && nameList[i].Length > 0)
            {
                var named = made.get_Parameter(BuiltInParameter.ROOM_NAME);
                if (named != null && !named.IsReadOnly) named.Set(nameList[i]);
                if (named == null || named.AsString() != nameList[i])
                    wrongLabel.Add(label + " did not take the name '" + nameList[i] + "'");
            }
            if (i < numberList.Count && numberList[i].Length > 0)
            {
                if (spatial != null) spatial.Number = numberList[i];
                if (spatial == null || spatial.Number != numberList[i])
                    wrongLabel.Add(label + " did not take the number '" + numberList[i] + "'");
            }
        }
        // A room left to Revit's own number can come out with one typed for
        // another - the typed one went on after it.
        if (numberList.Count > 0)
            foreach (var clash in one.Select(id => doc.GetElement(id) as SpatialElement).Where(s => s != null)
                         .GroupBy(s => s.Number).Where(group => group.Count() > 1))
                wrongLabel.Add("the number '" + clash.Key + "' came out on " + clash.Count() + " of them, one of them "
                    + "numbered by Revit - give every point a number");
        if (wrongLabel.Count > 0)
            throw new InvalidOperationException((wantSpaces ? "Spaces" : "Rooms") + " placed on '" + level.Name + "': "
                + string.Join("; ", wrongLabel) + ". One named or numbered wrongly reports under the wrong name in "
                + "every schedule, so nothing this call did is kept");
        if (wrongPhase.Count > 0)
            throw new InvalidOperationException(string.Format(
                "Asked for rooms in phase '{0}': {1}. A room in the wrong phase reports on the wrong half of "
                + "the building in every room schedule, so nothing this call did is kept", phase.Name,
                string.Join("; ", wrongPhase)));
        placed = one;
        if (wantSpaces && one.Count > 0)
            untagged = "spaces placed at points are placed without tags - TAG_ELEMENTS_IN_VIEW tags them";
    }
    else if (wantSpaces)
    {
        // A space is placed FROM a view - Revit's own Space tool needs an
        // active plan, and the API says the same thing by requiring one.
        var view = doc.GetElement(planViewId) as ViewPlan;

        if (view == null)
        {
            refused = "spaces are placed from a PLAN VIEW and none was given. That is "
                    + "not true of rooms, which need only the level - it is a real "
                    + "difference between the two elements, not a missing argument";
        }
        else
        {
            // NO SPACE TAGS FAMILY, NO NewSpaces2. It tags every space it makes
            // in the view, and with no Space Tags type loaded it THROWS ("No
            // Space Tags family is loaded in the project") instead of placing
            // them untagged - and an MEP model started from an architectural
            // template has none. MEASURED 2026-10-19 on Project4, Revit 2020:
            // both legs of the first proof threw before anything was placed.
            //
            // So with none loaded, each enclosed area of the level's plan
            // topology gets its own NewSpace, which makes no tag, and an area a
            // space already sits in is passed over - as NewSpaces2 does. The
            // point is tested a foot above the level because a space starts AT
            // its level and the level plane itself is its boundary.
            var spaceTag = new FilteredElementCollector(doc)
                .OfCategory(BuiltInCategory.OST_MEPSpaceTags)
                .WhereElementIsElementType()
                .FirstElement();

            if (spaceTag != null)
            {
                placed = doc.Create.NewSpaces2(level, phase, view);
            }
            else
            {
                var one = new List<ElementId>();

                foreach (PlanCircuit circuit in doc.get_PlanTopology(level, phase).Circuits)
                {
                    var inside = circuit.GetPointInside();
                    var probe = new XYZ(inside.U, inside.V, level.ProjectElevation + 1.0);

                    if (doc.GetSpaceAtPoint(probe, phase) != null) continue;

                    var space = doc.Create.NewSpace(level, phase, inside);
                    if (space != null) one.Add(space.Id);
                }

                placed = one;
                if (one.Count > 0)
                    untagged = "no Space Tags family is loaded in this project, so the spaces "
                             + "were placed without tags. Load one (Insert > Load Family > "
                             + "Annotations) and TAG_ELEMENTS_IN_VIEW tags them";
            }
        }
    }
    else
    {
        // VERSION 4 (row 5b-1113). NewRooms2 needs the level to have a plan
        // view and throws, naming an argument, when it has none - Revit's own
        // answer to "which plan is this level's" is asked first.
        if (level.FindAssociatedPlanViewId() == ElementId.InvalidElementId)
        {
            refused = "level '" + level.Name + "' has no plan view, and Revit places rooms in "
                    + "every area of a level only through a plan of it. Make a floor plan of '"
                    + level.Name + "' (View > Plan Views > Floor Plan), then ask again. "
                    + "Nothing was placed";
        }
        else
        {
            placed = doc.Create.NewRooms2(level, phase);
            fillRooms = true;
        }
    }
}

// MEASURED, WHICHEVER KIND WAS PLACED (version 3 moved this out of the room
// and space branch so areas are measured by the same rule).
if (refused == null && atPoints && (placed == null || placed.Count == 0))
{
    refused = "nothing was placed - Revit refused every point: " + string.Join("; ", refusedAt);
}
else if (refused == null && (placed == null || placed.Count == 0))
{
    refused = "nothing was placed - there is no enclosed area on this level. Rooms "
            + "and spaces need bounding elements, and walls that do not meet "
            + "enclose nothing";
}
else if (placed != null)
{
    // A ROOM HAS NO AREA UNTIL REVIT WORKS ONE OUT, and it does that on
    // regeneration rather than on creation. Reading ROOM_AREA in the same
    // breath as NewRooms2 therefore returns 0 for every room just placed -
    // including the ones sitting correctly inside four walls - and 0 is
    // precisely the test below for "Not Enclosed". So a healthy run reported
    // every room it made as unbounded, which is the opposite of the truth.
    //
    // MEASURED 2026-09-13 on `test projject`: a 7200 x 5200 x 3000 box built
    // on Level 2, read back and confirmed at Z 4000 to 7000, gave
    // `created 1, unbounded 1`.
    doc.Regenerate();

    foreach (var id in placed)
    {
        if (id == null || id == ElementId.InvalidElementId) continue;

        created.Add(id);

        var element = doc.GetElement(id);
        if (element == null) continue;

        // Zero area is exactly the "Not Enclosed" condition - the same test
        // Revit's own schedules use, and it needs no assumption about which
        // elements are bounding.
        // VERSION 3: an AREA is measured as PLACE_AREAS measured it, by its
        // own Area - no size is no boundary enclosing it.
        if (wantAreas)
        {
            var spatial = element as SpatialElement;
            if (spatial == null || spatial.Area <= 1e-9) unbounded.Add(id);
            continue;
        }
        var area = element.get_Parameter(BuiltInParameter.ROOM_AREA);
        if (area != null && area.AsDouble() <= 1e-9) unbounded.Add(id);
    }

    // VERSION 4 (row 5b-1118). Rooms in every area of a level: a room this call
    // just made with no area is not kept. Only ids NewRooms2 returned above
    // are in `unbounded` here, so no room already in the model is touched.
    if (fillRooms && unbounded.Count > 0)
    {
        var dropped = unbounded.Count;
        foreach (var id in unbounded)
        {
            created.Remove(id);
            doc.Delete(id);
        }
        unbounded.Clear();

        if (created.Count == 0)
            refused = "every enclosed area on this level already has a room - nothing was placed. "
                    + "Revit made " + dropped + " room(s) with no area, and they were not kept";
        else
            notKept = dropped + " room(s) Revit made came out with no area and were not kept - "
                    + "the rooms in " + created.Count + " enclosed area(s) were";
    }
}

// VERSION 9: a call that placed nothing used no phase.
if (refused != null) phaseUsed = "";

// VERSION 2: a point Revit refused is named, the others still placed.
refusedPoints = string.Join("; ", refusedAt);
// VERSION 8: and so are the points that got no name or number.
if (atPoints && created.Count > 0) notNamed = notGiven(nameList, numberList,
    Enumerable.Range(0, chosen.Count).Where(i => placedFrom.ContainsKey(i) && created.Contains(placedFrom[i])).ToList());
