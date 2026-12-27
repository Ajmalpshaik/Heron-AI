// NOT STANDALONE. Assumes `doc`, `panelName`, `edit`, `slots` and `toSlot` are
// in scope; leaves `changed`, `report`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). One call is one undo entry.
//
// THE PANEL SCHEDULE'S OWN BUTTONS: Assign Spare, Assign Space, Remove Spare or
// Space, and Move To. Every one of them works on the SCHEDULE VIEW, by its cells
// - so a board with no schedule view is refused, naming the tool that makes one.
//
// SLOTS, NOT ROWS. The modeller says a slot number; Revit's calls take a row and
// a column of the schedule's body, and where a slot stands depends on the
// template (one column, two columns down, two across). So each slot's cells are
// asked of Revit, and the cell is asked back for its slot before it is used.
//
// WHICH CIRCUIT IS NEVER GUESSED. For a move, a number is read as the circuit
// number the schedule shows and as a slot. When the two name different circuits
// - a naming scheme numbers them its own way - it is refused with both named.
//
// A SLOT IN USE IS NEVER WRITTEN OVER, and a move that shifted any OTHER circuit
// throws, so the caller's transaction rolls back: a three-pole circuit takes
// more slots than the one that was named, and a board's numbering is what is
// printed on its door. A circuit in a group moves the whole group ("all circuits
// in the group will be moved accordingly", RevitAPI.xml), so it is refused.
//
// ONLY WHAT READS BACK COUNTS.
//
// VERSION 2 (2026-12-27) - REVIT LOCKS EVERY SPARE AND SPACE IT ASSIGNS. So
// version 1's "is locked - unlock it first" met every spare this very card had
// put in, and none could be taken out or moved.
//   REMOVING NEEDS NO UNLOCK: Revit 2024 removes a locked spare or space as it
//   stands (measured 2026-12-27) - only this card's own check was in the way.
//   MOVING: Revit 2024 would not move one while it was locked, so it is unlocked,
//   moved and locked again in a step of its own, taken back whole when any part
//   fails. Seen there the same day, and "unlock" and "lock" with it.
// A locked CIRCUIT is somebody's own lock: it is still refused, and the reply
// says how to unlock it - "unlock" and "lock" are edits of their own.
//
// THE CALL THAT UNLOCKS, SetLockSlot, IS REVIT 2023 AND LATER. The add-in hands a
// fragment no REVIT2023_OR_GREATER, so the releases WITHOUT it are named: under
// that name the call was compiled on no release at all (row 5b-2435).
//
// AND A PANEL WHOSE PANEL NAME IS BLANK IS COUNTED, never left out: version 1
// answered "The ones with a schedule: none" while one had a schedule.
//
// NOT SEEN IN REVIT: a real circuit moved, a locked one refused, any release but
// 2024, and which cells a slot of each template answers with.

var changed = 0;
var rows = new List<string>();
var refused = new List<string>();
var findings = new List<string>();

var wantedPanel = (panelName ?? "").Trim();
var said = (edit ?? "").Trim().ToLowerInvariant();
var askedSlots = (slots ?? "").Trim();
var askedTo = (toSlot ?? "").Trim();
var go = true;
Action<string> stop = why => { refused.Add(why + " NOTHING WAS CHANGED."); go = false; };

var mode = "";
if (said == "add spare" || said == "assign spare" || said == "spare") mode = "add spare";
else if (said == "add space" || said == "assign space" || said == "space") mode = "add space";
else if (said == "remove spare") mode = "remove spare";
else if (said == "remove space") mode = "remove space";
else if (said == "move" || said == "move to") mode = "move";
else if (said == "unlock" || said == "lock") mode = said;
else stop("'" + (edit ?? "") + "' is not something a panel schedule does. Say \"add spare\", \"add space\", \"remove spare\", "
    + "\"remove space\", \"move\", \"unlock\" or \"lock\".");
var locking = mode == "unlock" || mode == "lock";

// WHETHER THIS REVIT CAN LOCK AND UNLOCK A SLOT THROUGH ITS API AT ALL.
#if !(REVIT2020 || REVIT2021 || REVIT2022)
var canLock = true;
#else
var canLock = false;
#endif
var byHand = "select the slot in the panel schedule and use Lock/Unlock on the ribbon";
if (go && locking && !canLock)
    stop("Heron can " + mode + " a slot from Revit 2023 on - this release has no call for it. By hand: " + byHand + ".");
if (go && wantedPanel.Length == 0) stop("No panel was named. Give its Panel Name - \"LP-1\".");
if (go && askedSlots.Length == 0)
    stop(mode == "move" ? "No circuit was named to move. Give its number as the schedule shows it."
        : "No slot was named. Give the slot numbers - \"9, 11\" - "
            + (mode.StartsWith("add") ? "\"first free\" or \"all free\"."
                : locking ? "of the ones to " + mode + "." : "of the ones to remove."));
if (go && mode == "move" && askedTo.Length == 0) stop("No slot was named to move it to.");
if (go && mode != "move" && askedTo.Length > 0)
    stop("A slot to move to (" + askedTo + ") was given with \"" + mode + "\", which moves nothing.");

// ---- The panel's schedule ------------------------------------------------------

PanelScheduleView schedule = null;
if (go)
{
    Func<Element, string> panelLabel = panel =>
    {
        if (panel == null) return "";
        var p = panel.get_Parameter(BuiltInParameter.RBS_ELEC_PANEL_NAME);
        var text = p == null ? null : p.AsString();
        return string.IsNullOrEmpty(text) ? "" : text.Trim();
    };

    var boards = new Dictionary<ElementId, PanelScheduleView>();
    var names = new List<string>();
    var unnamed = new List<string>();
    foreach (var element in new FilteredElementCollector(doc).OfClass(typeof(PanelScheduleView)))
    {
        var view = element as PanelScheduleView;
        if (view == null || view.IsPanelScheduleTemplate()) continue;
        ElementId panelId = null;
        try { panelId = view.GetPanel(); }
        catch (Exception) { panelId = null; }
        if (panelId == null || panelId == ElementId.InvalidElementId) continue;
        var name = panelLabel(doc.GetElement(panelId));
        if (name.Length > 0) names.Add(name);
        else if (!unnamed.Contains(panelId.ToString())) unnamed.Add(panelId.ToString());
        if (string.Equals(name, wantedPanel, StringComparison.OrdinalIgnoreCase) && !boards.ContainsKey(panelId))
            boards[panelId] = view;
    }

    if (boards.Count == 1) schedule = boards.Values.First();
    else if (boards.Count > 1)
        stop(boards.Count + " panels are named '" + wantedPanel + "' (ids "
            + string.Join(", ", boards.Keys.Select(id => id.ToString()).ToArray()) + "), so the name does not say which. Give "
            + "one of them a name of its own first.");
    else
    {
        var isThere = false;
        foreach (var element in new FilteredElementCollector(doc)
            .OfCategory(BuiltInCategory.OST_ElectricalEquipment).WhereElementIsNotElementType())
            if (string.Equals(panelLabel(element), wantedPanel, StringComparison.OrdinalIgnoreCase)) { isThere = true; break; }
        stop(isThere
            ? "Panel '" + wantedPanel + "' has no panel schedule yet, and spares, spaces and slots are set on the schedule. Make "
                + "it first with CREATE_PANEL_SCHEDULES."
            : "No panel is named '" + wantedPanel + "'. The ones with a schedule: "
                + (names.Count == 0 ? (unnamed.Count == 0 ? "none" : "none that carries a name")
                    : string.Join(", ", names.Distinct().OrderBy(n => n).ToArray())) + "."
                // VERSION 2: a panel with a blank Panel Name is said, or its schedule is not there to be asked for.
                + (unnamed.Count == 0 ? "" : " " + unnamed.Count + " panel(s) with a schedule carry no Panel Name (ids "
                    + string.Join(", ", unnamed.Take(20).ToArray()) + (unnamed.Count > 20 ? " and " + (unnamed.Count - 20) + " more" : "")
                    + ") - give each its Panel Name in Properties, then ask by that name."));
    }
}

var slotCount = 0;
if (go)
{
    try { slotCount = schedule.GetTableData().NumberOfSlots; }
    catch (Exception ex) { stop("Revit would not read the schedule '" + schedule.Name + "': " + ex.Message + "."); }
    if (go && slotCount < 1) stop("The schedule '" + schedule.Name + "' has no slots.");
}

// How many breakers the panel says it has, under the name Properties shows, or
// "" when neither it nor its type carries the number. SEEN ON REVIT 2024: on a
// panel of 12, every move to an empty slot from 13 up was refused, though a spare
// can be put there - so past the breakers is a likely reason, never a known one.
Func<string> breakersOf = () =>
{
    try
    {
        var panel = doc.GetElement(schedule.GetPanel());
        foreach (var holder in new[] { panel, panel == null ? null : doc.GetElement(panel.GetTypeId()) })
        {
            var p = holder == null ? null : holder.get_Parameter(BuiltInParameter.RBS_ELEC_MAX_POLE_BREAKERS);
            if (p != null && p.HasValue && p.StorageType == StorageType.Integer && p.AsInteger() > 0)
                return " (its " + p.Definition.Name + " is " + p.AsInteger() + ")";
        }
    }
    catch (Exception) { }
    return "";
};

// The cells a slot stands in, each checked back against its slot.
Func<int, List<int[]>> cellsOf = slot =>
{
    var found = new List<int[]>();
    IList<int> rowNumbers;
    IList<int> columnNumbers;
    try { schedule.GetCellsBySlotNumber(slot, out rowNumbers, out columnNumbers); }
    catch (Exception) { return found; }
    if (rowNumbers == null || columnNumbers == null) return found;
    for (var i = 0; i < Math.Min(rowNumbers.Count, columnNumbers.Count); i++)
    {
        var back = -1;
        try { back = schedule.GetSlotNumberByCell(rowNumbers[i], columnNumbers[i]); }
        catch (Exception) { back = -1; }
        if (back == slot) found.Add(new[] { rowNumbers[i], columnNumbers[i] });
    }
    return found;
};
Func<int, ElectricalSystem> circuitAt = slot =>
{
    foreach (var cell in cellsOf(slot))
    {
        ElectricalSystem circuit = null;
        try { circuit = schedule.GetCircuitByCell(cell[0], cell[1]); }
        catch (Exception) { circuit = null; }
        if (circuit != null) return circuit;
    }
    return null;
};
Func<ElectricalSystem, string> numberOf = circuit =>
{
    try { return circuit.CircuitNumber ?? ""; } catch (Exception) { return "(no number)"; }
};
Func<ElectricalSystem, string> loadOf = circuit =>
{
    try { return circuit.LoadName ?? ""; } catch (Exception) { return "(no load name)"; }
};
Func<int, string> stateOf = slot =>
{
    var cells = cellsOf(slot);
    if (cells.Count == 0) return "not found";
    foreach (var cell in cells)
    {
        if (schedule.IsSpare(cell[0], cell[1])) return "spare";
        if (schedule.IsSpace(cell[0], cell[1])) return "space";
    }
    var circuit = circuitAt(slot);
    return circuit == null ? "empty" : "circuit " + numberOf(circuit) + " '" + loadOf(circuit) + "'";
};

Func<int, bool> lockedAt = slot => cellsOf(slot).Any(cell => schedule.IsSlotLocked(cell[0], cell[1]));

// A model that would not regenerate is never worked on further: the whole call stops.
Action<string> settle = doing =>
{
    try { doc.Regenerate(); }
    catch (Exception ex)
    {
        throw new InvalidOperationException("Revit could not update the model after " + doing + ": " + ex.Message
            + " NOTHING from this call was kept.");
    }
};

// Locks or unlocks one slot and reads it back: "" when it reads as asked, or why not.
Func<int, bool, string> setLock = (slot, on) =>
{
#if !(REVIT2020 || REVIT2021 || REVIT2022)
    try
    {
        var cell = cellsOf(slot)[0];
        schedule.SetLockSlot(cell[0], cell[1], on);
    }
    catch (Exception ex) { return "Revit refused - " + ex.Message; }
    settle((on ? "locking" : "unlocking") + " slot " + slot);
    return lockedAt(slot) == on ? "" : "it still reads " + (on ? "unlocked" : "locked");
#else
    return "this release of Revit has no call for it";
#endif
};

// ---- Spares and spaces, and locks -------------------------------------------------

if (go && mode != "move")
{
    var word = mode.EndsWith("spare") ? "spare" : "space";
    var adding = mode.StartsWith("add");
    var asked = new List<int>();
    var low = askedSlots.ToLowerInvariant();
    var firstOnly = low == "first free" || low == "first empty";
    if (firstOnly || low == "all free" || low == "all empty" || low == "all the empty slots")
    {
        if (!adding) stop("\"" + askedSlots + "\" is for adding. Give the slot numbers "
            + (locking ? "to " + mode : "of the " + word + "s to remove") + ".");
        else
        {
            for (var slot = 1; slot <= slotCount && !(firstOnly && asked.Count > 0); slot++)
                if (stateOf(slot) == "empty") asked.Add(slot);
            if (go && asked.Count == 0) stop("Panel '" + wantedPanel + "' has no empty slot among its " + slotCount + ".");
        }
    }
    else
        foreach (var piece in low.Replace(" and ", ",").Replace(" - ", "-").Replace("slots", "").Replace("slot", "")
            .Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var ends = piece.Split('-');
            int from;
            int to = 0;
            var ok = int.TryParse(ends[0], out from) && ends.Length <= 2;
            if (ok) ok = ends.Length == 1 || int.TryParse(ends[1], out to);
            if (ends.Length == 1) to = from;
            if (!ok || from < 1 || to < from || to > slotCount)
            {
                stop("'" + piece + "' is not a slot of this panel, which has slots 1 to " + slotCount + ".");
                break;
            }
            for (var slot = from; slot <= to; slot++) if (!asked.Contains(slot)) asked.Add(slot);
        }

    // VERSION 2 - LOCK AND UNLOCK, only the slots named. Every slot's lock is read
    // first and again after: a circuit of several poles, or a group, may lock as
    // one, and a slot nobody named that changed with it is said.
    if (go && locking)
    {
        var on = mode == "lock";
        Func<Dictionary<int, bool>> locks = () =>
        {
            var found = new Dictionary<int, bool>();
            for (var slot = 1; slot <= slotCount; slot++)
            {
                var state = stateOf(slot);
                if (state != "empty" && state != "not found") found[slot] = lockedAt(slot);
            }
            return found;
        };
        var was = locks();
        var tried = new List<int>();
        foreach (var slot in asked)
        {
            if (!was.ContainsKey(slot))
            {
                refused.Add("Slot " + slot + " holds nothing to " + mode + " (" + stateOf(slot) + ") - left alone.");
                continue;
            }
            if (was[slot] == on)
            {
                // In the report, and `changed` stays 0. The outcome then reads ROLLED
                // BACK, not NOTHING CHANGED: Heron's own word when Revit counted
                // nothing to keep (D-160), not this card's.
                rows.Add("slot " + slot + " (" + stateOf(slot) + "): was " + mode + "ed already, left as it is");
                continue;
            }
            var why = lockedAt(slot) == on ? "" : setLock(slot, on);
            if (why == "") tried.Add(slot);
            else refused.Add("Slot " + slot + " (" + stateOf(slot) + ") was not " + mode + "ed: " + why + ". By hand: " + byHand + ".");
        }
        if (tried.Count > 0) settle(mode + "ing slot(s) " + string.Join(", ", tried.Select(s => s.ToString()).ToArray()));
        var isNow = locks();
        foreach (var slot in tried)
        {
            if (isNow.ContainsKey(slot) && isNow[slot] == on)
            {
                changed++;
                rows.Add("slot " + slot + " (" + stateOf(slot) + "): was " + (on ? "unlocked" : "locked") + ", now " + mode + "ed");
            }
            else refused.Add("Slot " + slot + ": asked to " + mode + " and it does not read back so.");
        }
        var others = was.Where(p => !asked.Contains(p.Key) && isNow.ContainsKey(p.Key) && isNow[p.Key] != p.Value)
            .Select(p => p.Key.ToString()).ToArray();
        if (others.Length > 0)
            findings.Add("Revit " + mode + "ed slot(s) " + string.Join(", ", others) + " with them - one circuit or one group locks as one.");
    }

    if (go && !locking)
        foreach (var slot in asked)
        {
            var before = stateOf(slot);
            if (before == "not found")
            {
                refused.Add("Slot " + slot + ": Revit gives no cell for it in this schedule - left alone.");
                continue;
            }
            if (adding && before != "empty")
            {
                refused.Add("Slot " + slot + " is in use (" + before + ") - left alone.");
                continue;
            }
            if (!adding && before != word)
            {
                refused.Add("Slot " + slot + " is not a " + word + " (" + before + ") - left alone.");
                continue;
            }
            var cell = cellsOf(slot)[0];
            var wasLocked = !adding && lockedAt(slot);
            // ONE SLOT IS ONE STEP: edited and read back, or taken back whole. A
            // locked one is taken out as it stands: Revit 2024 does that.
            using (var step = new SubTransaction(doc))
            {
                step.Start();
                var why = "";
                try
                {
                    if (mode == "add spare") schedule.AddSpare(cell[0], cell[1]);
                    else if (mode == "add space") schedule.AddSpace(cell[0], cell[1]);
                    else if (mode == "remove spare") schedule.RemoveSpare(cell[0], cell[1]);
                    else schedule.RemoveSpace(cell[0], cell[1]);
                }
                catch (Exception ex) { why = "Revit refused - " + ex.Message; }
                var after = "";
                if (why == "")
                {
                    settle("the edit of slot " + slot);
                    after = stateOf(slot);
                    if (after != (adding ? word : "empty")) why = "asked to " + mode + " and it read back " + after + ".";
                }
                if (why == "")
                {
                    step.Commit();
                    changed++;
                    rows.Add("slot " + slot + ": was " + before + (wasLocked ? ", locked" : "") + ", now " + after);
                }
                else
                {
                    step.RollBack();
                    if (stateOf(slot) != before || (!adding && lockedAt(slot) != wasLocked))
                        throw new InvalidOperationException("Slot " + slot + ": " + why + " And it does not read as it did before ("
                            + before + (wasLocked ? ", locked" : "") + "). NOTHING from this call was kept.");
                    refused.Add("Slot " + slot + ": " + why + " Left as it was" + (wasLocked
                        ? ", still locked. " + (canLock ? "Ask with edit \"unlock\" first, then remove it - or by hand: " : "By hand: ")
                            + byHand + ", then remove it." : "."));
                }
            }
        }
}

// ---- Move ------------------------------------------------------------------------

var moved = "circuit";
if (go && mode == "move")
{
    // Every circuit on the board and the first slot it stands in.
    Func<Dictionary<ElementId, int>> places = () =>
    {
        var found = new Dictionary<ElementId, int>();
        for (var slot = 1; slot <= slotCount; slot++)
        {
            var circuit = circuitAt(slot);
            if (circuit != null && !found.ContainsKey(circuit.Id)) found[circuit.Id] = slot;
        }
        return found;
    };
    var before = places();

    int destination;
    if (!int.TryParse(askedTo.ToLowerInvariant().Replace("slot", "").Trim(), out destination)
        || destination < 1 || destination > slotCount)
        stop("'" + askedTo + "' is not a slot of this panel, which has slots 1 to " + slotCount + ".");

    var asked = askedSlots;
    foreach (var lead in new[] { "circuit ", "slot " })
        if (asked.StartsWith(lead, StringComparison.OrdinalIgnoreCase)) asked = asked.Substring(lead.Length).Trim();
    var bySlotOnly = askedSlots.StartsWith("slot ", StringComparison.OrdinalIgnoreCase);

    ElectricalSystem moving = null;
    // VERSION 2: a spare or a space standing in the slot asked for, when Revit
    // gives no circuit for its cell.
    var fillerSlot = 0;
    if (go)
    {
        Func<string, string> tight = text => (text ?? "").Replace(" ", "");
        var numbered = before.Keys.Select(id => doc.GetElement(id) as ElectricalSystem)
            .Where(c => c != null && string.Equals(tight(numberOf(c)), tight(asked), StringComparison.OrdinalIgnoreCase)).ToList();
        int asSlot;
        var standing = int.TryParse(asked, out asSlot) && asSlot >= 1 && asSlot <= slotCount ? circuitAt(asSlot) : null;

        if (bySlotOnly) moving = standing;
        else if (numbered.Count > 1)
            stop(numbered.Count + " circuits on this panel are numbered " + asked + ". Say \"slot N\" for the one meant.");
        else if (numbered.Count == 1 && standing != null && standing.Id != numbered[0].Id)
            stop("Circuit number " + asked + " is '" + loadOf(numbered[0]) + "' in slot " + before[numbered[0].Id] + ", and slot "
                + asked + " holds circuit " + numberOf(standing) + " '" + loadOf(standing) + "'. Say \"slot "
                + before[numbered[0].Id] + "\" or \"slot " + asked + "\" for the one meant.");
        else moving = numbered.Count == 1 ? numbered[0] : standing;

        if (go && moving == null && asSlot >= 1 && asSlot <= slotCount
            && (stateOf(asSlot) == "spare" || stateOf(asSlot) == "space")) fillerSlot = asSlot;
        if (go && moving == null && fillerSlot == 0)
            stop("No circuit on panel '" + wantedPanel + "' is numbered " + asked + (bySlotOnly ? " or stands in that slot." : ", and none "
                + "stands in a slot of that number."));
    }

    if (go)
    {
        var movingId = moving == null ? ElementId.InvalidElementId : moving.Id;
        var start = moving == null ? fillerSlot : before[movingId];
        var from = cellsOf(start)[0];
        var kind = stateOf(start);
        var filler = kind == "spare" || kind == "space";
        if (filler) moved = kind;
        var name = filler ? "the " + kind + " in slot " + start : "circuit " + numberOf(moving) + " '" + loadOf(moving) + "'";
        var wasLocked = lockedAt(start);
        var inTarget = stateOf(destination);
        var standsThere = circuitAt(destination);

        if (start == destination) stop(name + " is already in slot " + destination + ".");
        else if (inTarget == "not found") stop("Revit gives no cell for slot " + destination + " in this schedule.");
        else if (inTarget != "empty" && (standsThere == null || standsThere.Id != movingId))
            stop("Slot " + destination + " is in use (" + inTarget + "), so " + name + " was not moved onto it. Move or remove what is "
                + "there first.");
        else if (wasLocked && !filler)
            // SOMEBODY'S OWN LOCK. Never opened on the way to a move: asked for by name, or by hand.
            stop(name + " is locked in slot " + start + ", so it was not moved. " + (canLock
                ? "To move it: ask again with edit \"unlock\" and slots \"" + start + "\", then this move, then edit \"lock\" for slot "
                    + destination + ". Or by hand: "
                : "By hand: ") + byHand + ".");
        else if (schedule.IsSlotGrouped(from[0], from[1]) > 0)
            stop(name + " is in a group, and Revit moves the whole group together. Ungroup it in the schedule first.");
        else using (var step = new SubTransaction(doc))
        {
            // UNLOCKED, MOVED AND LOCKED AGAIN IN ONE STEP, taken back whole when Revit will not move it.
            step.Start();
            var unlockWhy = wasLocked && canLock ? setLock(start, false) : "";
            var to = cellsOf(destination)[0];
            var can = false;
            if (unlockWhy == "")
                try { can = schedule.CanMoveSlotTo(from[0], from[1], to[0], to[1]); }
                catch (Exception) { can = false; }
            if (!can)
            {
                step.RollBack();
                if (lockedAt(start) != wasLocked)
                    throw new InvalidOperationException("Revit would not move " + name + ", and its lock did not go back. NOTHING from "
                        + "this call was kept.");
                if (unlockWhy != "") stop(name + " is locked and could not be unlocked: " + unlockWhy + ". By hand: " + byHand + ".");
                else stop("Revit will not move " + name + " from slot " + start + " to slot " + destination + ", and does not say why. It "
                    + "needs room for every pole and a slot on the phases its poles take, or the slot is past the breakers this panel has"
                    + breakersOf() + "." + (wasLocked && !canLock
                        ? " It is also locked, and this release has no call to unlock it. By hand: " + byHand + "." : ""));
            }
            else
            {
                try
                {
                    schedule.MoveSlotTo(from[0], from[1], to[0], to[1]);
                    doc.Regenerate();
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException("Revit refused to move " + name + " to slot " + destination + ": " + ex.Message
                        + " NOTHING from this call was kept.");
                }

                var after = places();
                var shifted = new List<string>();
                foreach (var pair in before)
                {
                    if (pair.Key == movingId) continue;
                    int slotNow;
                    if (!after.TryGetValue(pair.Key, out slotNow)) slotNow = 0;
                    if (slotNow == pair.Value) continue;
                    var other = doc.GetElement(pair.Key) as ElectricalSystem;
                    shifted.Add((other == null ? "a circuit" : "'" + loadOf(other) + "'") + " from slot " + pair.Value
                        + (slotNow == 0 ? " to none" : " to slot " + slotNow));
                }
                var now = circuitAt(destination);
                if (shifted.Count > 0)
                    throw new InvalidOperationException("Moving " + name + " to slot " + destination + " also moved "
                        + string.Join(", ", shifted.ToArray()) + ". NOTHING from this call was kept.");
                // A spare or space is the same one by its kind there and an empty slot behind it: Revit may give it a new id.
                var arrived = (now != null && now.Id == movingId)
                    || (filler && stateOf(destination) == kind && stateOf(start) == "empty");
                if (!arrived)
                    throw new InvalidOperationException("Revit moved " + name + " and slot " + destination + " reads back "
                        + stateOf(destination) + ". NOTHING from this call was kept.");

                var lockSaid = "";
                if (wasLocked)
                {
                    var lockWhy = lockedAt(destination) ? "" : canLock ? setLock(destination, true) : "by hand";
                    if (lockWhy != "" && canLock)
                        throw new InvalidOperationException("Revit moved " + name + " and would not lock it again in slot " + destination
                            + ": " + lockWhy + ". NOTHING from this call was kept.");
                    lockSaid = !canLock ? (lockWhy == "" ? "; it is still locked" : "; it was locked and is not now - lock it by hand: " + byHand)
                        : "; it was locked, so it was unlocked for the move and locked again";
                }
                step.Commit();

                changed = 1;
                rows.Add(name + ": was in slot " + start + ", now in slot " + destination
                    + (now == null ? "" : ", numbered " + numberOf(now)) + lockSaid);
            }
        }
    }
}

var report = rows.Count == 0 ? "" : "Panel " + wantedPanel + ", schedule '" + schedule.Name + "' - " + string.Join("; ", rows.ToArray());
if (go) findings.Add(changed + (mode == "move" ? " " + moved + "(s) moved" : " slot(s) changed") + " on panel " + wantedPanel + ", " + refused.Count
    + " refused.");
if (report != "") findings.Add(report);
