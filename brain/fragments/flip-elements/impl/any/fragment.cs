// NOT STANDALONE. Assumes `elements`, `flipHand`, `flipFacing`,
// `fromToRoomOnly` and `flipWorkPlane` are in scope; leaves `flipped`,
// `cannotFlip`, `notFamilyInstance`, `roomsSwapped`, `roomsLeft`,
// `workPlaneFlips`, `cannotFlipWorkPlane`, `findings` and `problem` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// A FLIP IS NOT A ROTATION, and reaching for rotation instead is the mistake
// this fragment exists to prevent. A flip uses the family's OWN control, so it
// respects how the family was authored and keeps a hosted element correct
// against its host. Rotating a door 180 degrees moves geometry and can leave it
// in the wall the wrong way round, which looks right in plan and is wrong on
// site.
//
// ONLY A FAMILY INSTANCE CAN FLIP AT ALL, and not every family instance can
// flip in a given direction - whether a flip control exists is a decision the
// family AUTHOR made. So both are asked before either is attempted:
//
//   notFamilyInstance   a wall, a duct, a system element. Nothing to flip
//   cannotFlip          a family instance whose author gave it no such control
//
// Kept apart because they need different answers. The first is the wrong
// selection; the second is a family that would have to be edited.
//
// ASKING FIRST RATHER THAN CATCHING. `CanFlipHand` and `CanFlipFacing` are
// cheap and exact, so an unsupported flip is a reported outcome rather than an
// exception - and a batch of forty does not stop at the eleventh.
//
// VERSION 2 - A DOOR'S FROM AND TO ROOM FOLLOW ITS SWING. Revit does NOT swap
// From Room and To Room when a door's facing is flipped (seen 2026-10-19 on
// Revit 2020: FacingFlipped True, the room on the facing side right, get_ToRoom
// still the room it used to swing into). So after a facing flip every DOOR is
// read on the last phase - the one the bare To Room answers for - and its To
// Room is swapped with FlipFromToRoom ONLY WHEN THE GEOMETRY SAYS BOTH SIDES
// ARE THE WRONG WAY ROUND: the room a short way out along its facing is its
// From Room, and the room behind is its To Room. Anything less certain is left
// and said, never guessed. `fromToRoomOnly` does the same for every door
// handed in and flips nothing - for doors already wrong.
//
// A WINDOW IS NOT SWAPPED. Its To Room is not tied to the way it faces -
// PLACE_HOSTED_FAMILY sets it to the room inside while the window faces out -
// so it is named in `roomsLeft` instead.
//
// VERSION 3 - A WORK-PLANE-BASED PART CAN FLIP ITS WORK PLANE. Seen
// 2026-10-24 on Revit 2020: a nested damper quadrant handle placed on a front
// reference plane whose normal points +Y came in facing inward and upside
// down. flipHand and flipFacing cannot turn it, and a rotation was refused
// ("Can't rotate element into this position"); IsWorkPlaneFlipped = true put
// it right in a rolled-back probe. So `flipWorkPlane` asks CanFlipWorkPlane
// first, toggles IsWorkPlaneFlipped, and after one regeneration reads back
// the flag, the facing and the bounding box against what they were - one line
// each in `workPlaneFlips`. One that cannot is named in `cannotFlipWorkPlane`
// and never forced. The setter is not caught: a throw ends the call, and the
// transaction group rolls the whole of it back.
//
// VERSION 4 (FRAGMENT-ISSUES row 5b-1881) - A DOOR'S ROOMS ARE READ ON A PHASE
// IT STANDS IN, AND THAT PHASE IS NAMED. Versions 2 and 3 read every door on
// the model's LAST phase only. Seen 2026-11-20 on Revit 2020, a copy of
// rac_basic_sample_project.rvt: its rooms are on 'Working Drawings', its last
// phase is 'Learning Content', so a door flipped on its facing answered "no
// room on either side, so nothing was swapped" while Hall 105 and Bath 103
// were either side of it. Now each door is read first on its own Phase
// Created, then on each later phase it still stands in (before its Phase
// Demolished), in the model's order, and the first of those with a room on
// either side is the one used - the version 2 test (the room ahead along its
// facing is its From Room and the room behind its To Room) unchanged on it.
// Every line names the phase read, and "no room on either side" names every
// phase tried. FlipFromToRoom is not bound to a phase; the read-back after it
// is on the same phase. A door whose Phase Created cannot be read is read on
// the last phase, as before, and the line says so.
//
// VERSION 5 (issue #2158) - EACH OF THE FOUR MAY BE LEFT OUT, AND LEFT OUT IS
// FALSE. `flipHand` and `flipFacing` had to be typed even when only the work
// plane or the rooms were asked for. With none of the four true nothing was
// asked: `problem` says so, and no instance is named as one that cannot flip.

var flipped = 0;
var cannotFlip = new List<ElementId>();
var notFamilyInstance = new List<ElementId>();
var roomsSwapped = new List<string>();
var roomsLeft = new List<string>();
var workPlaneFlips = new List<string>();
var cannotFlipWorkPlane = new List<string>();

// What each work plane flip started from, read back after one regeneration.
var planeFlipped = new List<FamilyInstance>();
var planeWas = new List<bool>();
var facingWas = new List<XYZ>();
var boxWas = new List<BoundingBoxXYZ>();
// VERSION 6: each instance asked, those on which a flip was read back, and why not.
var asked = new List<FamilyInstance>();
var took = new HashSet<ElementId>();
var why = new List<string>();
var findings = new List<string>();
Func<FamilyInstance, string> partOf = fi => string.Format("{0} {1} ('{2}')",
    fi.Symbol == null ? "Instance" : fi.Symbol.FamilyName, fi.Id, fi.Name);

string problem = null;
var nothingAsked = !flipHand && !flipFacing && !fromToRoomOnly && !flipWorkPlane;
if (nothingAsked)
    problem = "No flip was asked for, so NOTHING WAS CHANGED. Say which: flipHand, flipFacing, "
        + "flipWorkPlane, or fromToRoomOnly to set doors' From and To Room without flipping them.";

var toCheck = new List<FamilyInstance>();
var doorCategory = new ElementId(BuiltInCategory.OST_Doors);
var windowCategory = new ElementId(BuiltInCategory.OST_Windows);
Func<FamilyInstance, bool> isDoor = fi => fi.Category != null && fi.Category.Id == doorCategory;
Func<FamilyInstance, string> labelOf = fi =>
    string.Format("{0} {1} ('{2}')", isDoor(fi) ? "Door" : "Window", fi.Id, fi.Name);

foreach (var element in elements)
{
    if (nothingAsked) break;
    var instance = element as FamilyInstance;
    if (instance == null)
    {
        if (element != null) notFamilyInstance.Add(element.Id);
        continue;
    }

    // Rooms only: nothing is flipped, every door is checked.
    if (fromToRoomOnly)
    {
        if (isDoor(instance)) toCheck.Add(instance);
        else roomsLeft.Add(string.Format("{0} ('{1}') - not a door, so it has no From and To Room "
            + "to set", instance.Id, instance.Name));
        continue;
    }

    if (asked.Any(one => one.Id == instance.Id)) continue;       // given twice, flipped once
    asked.Add(instance);

    if (flipWorkPlane)
    {
        if (instance.CanFlipWorkPlane)
        {
            planeFlipped.Add(instance);
            planeWas.Add(instance.IsWorkPlaneFlipped);
            facingWas.Add(instance.FacingOrientation);
            boxWas.Add(instance.get_BoundingBox(null));
            instance.IsWorkPlaneFlipped = !instance.IsWorkPlaneFlipped;
        }
        else cannotFlipWorkPlane.Add(partOf(instance) + " - it cannot flip its work plane (not "
            + "work-plane-based, or Revit will not flip it here), so it was left as it was");
    }
}

// VERSION 6 (2026-12-28, row 5b-2459) - A HAND OR FACING FLIP IS READ BACK. Version
// 5 counted one on the call alone, and said nothing where only one of the two asked
// for could be made. Now the hand and the facing of each are read after one
// regeneration and counted where they turned; `findings` says why the others did
// not. Where none turned the step is rolled back.
if ((flipHand || flipFacing) && asked.Count > 0)
{
    using (var attempt = new SubTransaction(asked[0].Document))
    {
        attempt.Start();
        var tried = new List<Tuple<FamilyInstance, bool, bool, XYZ, string>>();   // is it the hand, its flag and way before
        foreach (var instance in asked)
        {
            foreach (var isHand in new[] { true, false })
            {
                if (isHand ? !flipHand : !flipFacing) continue;
                var what = isHand ? "hand" : "facing";
                var said = "";
                var flag = false;
                XYZ way = null;
                try
                {
                    flag = isHand ? instance.HandFlipped : instance.FacingFlipped;
                    way = isHand ? instance.HandOrientation : instance.FacingOrientation;
                    if (isHand ? !instance.CanFlipHand : !instance.CanFlipFacing)
                        said = "its family has no flip control for the " + what;
                    else if (isHand) instance.flipHand();
                    else instance.flipFacing();
                }
                catch (Exception failure)
                {
                    said = "Revit refused to flip its " + what + " - " + string.Join(" ", (failure.Message ?? "").Split(
                        new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Take(1).ToArray()).Trim().TrimEnd('.');
                }
                tried.Add(Tuple.Create(instance, isHand, flag, way, said));
            }
        }

        asked[0].Document.Regenerate();

        var facingTurned = new List<FamilyInstance>();
        foreach (var one in tried)
        {
            var instance = one.Item1;
            var said = one.Item5;
            if (said == "")
            {
                var turned = false;
                try
                {
                    var flag = one.Item2 ? instance.HandFlipped : instance.FacingFlipped;
                    var way = one.Item2 ? instance.HandOrientation : instance.FacingOrientation;
                    turned = flag != one.Item3 || (way != null && one.Item4 != null && way.DotProduct(one.Item4) < -0.99);
                    if (!turned) said = "Revit took the " + (one.Item2 ? "hand" : "facing") + " flip and it reads as before";
                }
                catch (Exception) { said = "its " + (one.Item2 ? "hand" : "facing") + " could not be read back"; }
                if (turned)
                {
                    took.Add(instance.Id);
                    if (!one.Item2) facingTurned.Add(instance);
                    continue;
                }
            }
            why.Add(partOf(instance) + " - " + said);
        }

        if (took.Count > 0) attempt.Commit();
        else attempt.RollBack();

        foreach (var instance in facingTurned)
        {
            if (instance.Category == null) continue;
            if (isDoor(instance)) toCheck.Add(instance);
            else if (instance.Category.Id == windowCategory)
                roomsLeft.Add(labelOf(instance) + " - a window's To Room is not tied to the way it "
                    + "faces, so From and To Room were left as they were");
        }
    }
}

if (planeFlipped.Count > 0)
{
    planeFlipped[0].Document.Regenerate();               // the work planes just flipped

    Func<double, string> mm = feet => Math.Round(feet * 304.8).ToString("0");
    Func<XYZ, string> way = v => v == null ? "(no facing)"
        : string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "{0:0.##},{1:0.##},{2:0.##}", v.X, v.Y, v.Z);
    Func<BoundingBoxXYZ, string> box = b => b == null ? "(no bounding box)"
        : string.Format("X {0}..{1}, Y {2}..{3}, Z {4}..{5} mm", mm(b.Min.X), mm(b.Max.X),
            mm(b.Min.Y), mm(b.Max.Y), mm(b.Min.Z), mm(b.Max.Z));
    Func<bool, string> state = f => f ? "flipped" : "not flipped";

    for (var i = 0; i < planeFlipped.Count; i++)
    {
        var part = planeFlipped[i];
        var now = part.IsWorkPlaneFlipped;
        if (now != planeWas[i]) took.Add(part.Id);
        workPlaneFlips.Add(partOf(part) + (now == planeWas[i] ? " - the work plane flip did NOT take: "
                : " - work plane ") + state(planeWas[i]) + " -> " + state(now)
            + "; faces " + way(part.FacingOrientation) + " (was " + way(facingWas[i]) + "); sits "
            + box(part.get_BoundingBox(null)) + " (was " + box(boxWas[i]) + ")");
    }
}

// COUNTED BY WHAT TURNED: one flip of those asked for is enough for `flipped`, and
// a second one that did not take is still said.
foreach (var instance in asked)
{
    if (took.Contains(instance.Id)) flipped++;
    else cannotFlip.Add(instance.Id);
}
if (why.Count > 0)
    findings.Add("NOT flipped as asked: " + string.Join("; ", why.Take(10)) + (why.Count > 10 ? "; and " + (why.Count - 10) + " more" : ""));
if (asked.Count > 0 && flipped == 0 && planeFlipped.Count == 0)
    problem = "Not one of them could be flipped, so NOTHING WAS CHANGED: "
        + string.Join("; ", why.Concat(cannotFlipWorkPlane).Take(10)) + ".";

if (toCheck.Count > 0)
{
    var doc = toCheck[0].Document;
    doc.Regenerate();                                    // the facing just flipped

    // VERSION 4 (row 5b-1881): the model's phases in their order, and for
    // each door the phases it stands in - its Phase Created first.
    var phases = new List<Phase>();
    foreach (Phase candidate in doc.Phases)
    {
        if (candidate != null) phases.Add(candidate);
    }
    Func<ElementId, int> phaseIndex = id =>
    {
        if (id == null || id == ElementId.InvalidElementId) return -1;
        for (var k = 0; k < phases.Count; k++) if (phases[k].Id == id) return k;
        return -1;
    };

    Func<Room, string> nameOf = r => r == null ? "(outside)" : "'" + r.Name + "'";
    Func<Room, Room, bool> same = (a, b) => a == null ? b == null : b != null && a.Id == b.Id;

    foreach (var door in toCheck)
    {
        var label = labelOf(door);
        if (phases.Count == 0)
        {
            roomsLeft.Add(label + " - this model has no phases, so From and To Room cannot be read");
            continue;
        }

        var created = -1;
        var demolished = phases.Count;
        try { created = phaseIndex(door.CreatedPhaseId); } catch { }
        try
        {
            var gone = phaseIndex(door.DemolishedPhaseId);
            if (gone >= 0) demolished = gone;
        }
        catch { }
        var tried = new List<Phase>();
        var createdNote = "";
        if (created < 0)
        {
            tried.Add(phases[phases.Count - 1]);
            createdNote = " (its Phase Created could not be read, so the model's last phase was used)";
        }
        else
        {
            for (var k = created; k < demolished && k < phases.Count; k++) tried.Add(phases[k]);
            if (tried.Count == 0) tried.Add(phases[created]);
        }

        Phase phase = null;
        Room from = null, to = null;
        foreach (var candidate in tried)
        {
            Room f = null, t = null;
            try { f = door.get_FromRoom(candidate); t = door.get_ToRoom(candidate); } catch { }
            if (f != null || t != null) { phase = candidate; from = f; to = t; break; }
        }

        if (phase == null)
        {
            var names = new List<string>();
            foreach (var candidate in tried) names.Add("'" + candidate.Name + "'");
            roomsLeft.Add(label + " - no room on either side on phase " + string.Join(", ", names)
                + (tried.Count > 1 ? " (every phase it stands in)" : "") + createdNote
                + ", so nothing was swapped");
            continue;
        }

        // The rooms a short way either side along its facing - clear of the
        // wall's half-thickness, well short of the far side of a corridor - a
        // foot above where it stands, so inside the room's height.
        Room ahead = null, behind = null;
        var at = door.Location as LocationPoint;
        if (at == null)
        {
            roomsLeft.Add(label + " - it has no point location, so the sides could not be read and "
                + "From and To Room were left as " + nameOf(from) + " -> " + nameOf(to)
                + " on phase '" + phase.Name + "'" + createdNote);
            continue;
        }
        var wall = door.Host as Wall;
        var reach = (wall == null ? 0 : wall.Width / 2) + 300.0 / 304.8;
        var facing = door.FacingOrientation;
        var z = at.Point.Z + 1.0;
        try
        {
            ahead = doc.GetRoomAtPoint(new XYZ(at.Point.X + facing.X * reach,
                                               at.Point.Y + facing.Y * reach, z), phase);
            behind = doc.GetRoomAtPoint(new XYZ(at.Point.X - facing.X * reach,
                                                at.Point.Y - facing.Y * reach, z), phase);
        }
        catch { }

        if (same(to, ahead) && same(from, behind))
        {
            roomsLeft.Add(label + " - already right: " + nameOf(from) + " -> " + nameOf(to)
                + " on phase '" + phase.Name + "'" + createdNote);
            continue;
        }

        if (!(same(from, ahead) && same(to, behind)))
        {
            roomsLeft.Add(label + " - Revit says " + nameOf(from) + " -> " + nameOf(to)
                + ", the rooms found are " + nameOf(behind) + " behind and " + nameOf(ahead)
                + " on the side it faces, on phase '" + phase.Name + "'" + createdNote
                + ". A swap would not make them agree, so it was left");
            continue;
        }

        string refused = null;
        try
        {
            door.FlipFromToRoom();
            doc.Regenerate();
        }
        catch (Exception failure) { refused = failure.Message; }

        Room nowFrom = null, nowTo = null;
        try { nowFrom = door.get_FromRoom(phase); nowTo = door.get_ToRoom(phase); } catch { }

        if (refused == null && same(nowTo, ahead) && same(nowFrom, behind))
            roomsSwapped.Add(label + " - From -> To was " + nameOf(from) + " -> " + nameOf(to)
                + ", now " + nameOf(nowFrom) + " -> " + nameOf(nowTo) + " on phase '" + phase.Name
                + "'" + createdNote);
        else
            roomsLeft.Add(label + " - the swap did not take: To Room reads " + nameOf(nowTo)
                + ", not " + nameOf(ahead) + ", on phase '" + phase.Name + "'"
                + (refused == null ? "" : ". Revit said: " + refused));
    }
}
