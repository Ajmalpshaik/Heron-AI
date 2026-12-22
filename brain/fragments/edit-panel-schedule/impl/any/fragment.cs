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
// NOT SEEN IN REVIT: every line of it - above all which cells a slot of each
// template answers with, and whether an empty slot reads as neither a spare nor
// a space.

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
else stop("'" + (edit ?? "") + "' is not something a panel schedule does. Say \"add spare\", \"add space\", \"remove spare\", "
    + "\"remove space\" or \"move\".");
if (go && wantedPanel.Length == 0) stop("No panel was named. Give its Panel Name - \"LP-1\".");
if (go && askedSlots.Length == 0)
    stop(mode == "move" ? "No circuit was named to move. Give its number as the schedule shows it."
        : "No slot was named. Give the slot numbers - \"9, 11\" - "
            + (mode.StartsWith("add") ? "\"first free\" or \"all free\"." : "of the ones to remove."));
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
                + (names.Count == 0 ? "none" : string.Join(", ", names.Distinct().OrderBy(n => n).ToArray())) + ".");
    }
}

var slotCount = 0;
if (go)
{
    try { slotCount = schedule.GetTableData().NumberOfSlots; }
    catch (Exception ex) { stop("Revit would not read the schedule '" + schedule.Name + "': " + ex.Message + "."); }
    if (go && slotCount < 1) stop("The schedule '" + schedule.Name + "' has no slots.");
}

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

// ---- Spares and spaces -----------------------------------------------------------

if (go && mode != "move")
{
    var word = mode.EndsWith("spare") ? "spare" : "space";
    var adding = mode.StartsWith("add");
    var asked = new List<int>();
    var low = askedSlots.ToLowerInvariant();
    var firstOnly = low == "first free" || low == "first empty";
    if (firstOnly || low == "all free" || low == "all empty" || low == "all the empty slots")
    {
        if (!adding) stop("\"" + askedSlots + "\" is for adding. Give the slot numbers of the " + word + "s to remove.");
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

    if (go)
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
            if (!adding && schedule.IsSlotLocked(cell[0], cell[1]))
            {
                refused.Add("Slot " + slot + " is locked in the schedule - unlock it first. Left alone.");
                continue;
            }
            try
            {
                if (mode == "add spare") schedule.AddSpare(cell[0], cell[1]);
                else if (mode == "add space") schedule.AddSpace(cell[0], cell[1]);
                else if (mode == "remove spare") schedule.RemoveSpare(cell[0], cell[1]);
                else schedule.RemoveSpace(cell[0], cell[1]);
                doc.Regenerate();
            }
            catch (Exception ex)
            {
                refused.Add("Slot " + slot + ": Revit refused - " + ex.Message + " Left as it was.");
                continue;
            }
            var after = stateOf(slot);
            if (after == (adding ? word : "empty"))
            {
                changed++;
                rows.Add("slot " + slot + ": was " + before + ", now " + after);
            }
            else refused.Add("Slot " + slot + ": asked to " + mode + " and it reads back " + after + ".");
        }
}

// ---- Move ------------------------------------------------------------------------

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

        if (go && moving == null)
            stop("No circuit on panel '" + wantedPanel + "' is numbered " + asked + (bySlotOnly ? " or stands in that slot." : ", and none "
                + "stands in a slot of that number."));
    }

    if (go)
    {
        var name = "circuit " + numberOf(moving) + " '" + loadOf(moving) + "'";
        var start = before[moving.Id];
        var from = cellsOf(start)[0];
        var inTarget = stateOf(destination);
        var standsThere = circuitAt(destination);

        if (start == destination) stop(name + " is already in slot " + destination + ".");
        else if (inTarget == "not found") stop("Revit gives no cell for slot " + destination + " in this schedule.");
        else if (inTarget != "empty" && (standsThere == null || standsThere.Id != moving.Id))
            stop("Slot " + destination + " is in use (" + inTarget + "), so " + name + " was not moved onto it. Move or remove what is "
                + "there first.");
        else if (schedule.IsSlotLocked(from[0], from[1]))
            stop(name + " is locked in its slot. Unlock it in the schedule first.");
        else if (schedule.IsSlotGrouped(from[0], from[1]) > 0)
            stop(name + " is in a group, and Revit moves the whole group together. Ungroup it in the schedule first.");
        else
        {
            var to = cellsOf(destination)[0];
            var can = false;
            try { can = schedule.CanMoveSlotTo(from[0], from[1], to[0], to[1]); }
            catch (Exception) { can = false; }
            if (!can)
                stop("Revit will not move " + name + " from slot " + start + " to slot " + destination + " - it needs room for every pole, "
                    + "and a slot on the phases its poles take.");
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
                    if (pair.Key == moving.Id) continue;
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
                if (now == null || now.Id != moving.Id)
                    throw new InvalidOperationException("Revit moved " + name + " and slot " + destination + " reads back "
                        + stateOf(destination) + ". NOTHING from this call was kept.");

                changed = 1;
                rows.Add(name + ": was in slot " + start + ", now in slot " + destination + ", numbered " + numberOf(moving));
            }
        }
    }
}

var report = rows.Count == 0 ? "" : "Panel " + wantedPanel + ", schedule '" + schedule.Name + "' - " + string.Join("; ", rows.ToArray());
if (go) findings.Add(changed + (mode == "move" ? " circuit(s) moved" : " slot(s) changed") + " on panel " + wantedPanel + ", " + refused.Count
    + " refused.");
if (report != "") findings.Add(report);
