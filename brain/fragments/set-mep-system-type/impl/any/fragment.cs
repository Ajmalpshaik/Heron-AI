// NOT STANDALONE. Assumes `doc`, `elements` and `systemType` are in scope;
// leaves `changed`, `changedIds`, `alreadyThat`, `notChanged`, `report` and
// `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). One call is one undo entry.
//
// WHAT CAN TAKE A SYSTEM TYPE, AND HOW:
//
//   a duct or a pipe     Duct.SetSystemType / Pipe.SetSystemType - the API's
//                        own call for exactly this
//   a flex duct or pipe  no such call exists on any release, so the System
//                        Type parameter itself is written
//   a system             the system element's own type is changed, which is
//                        what the System Browser does
//
// Fittings, accessories and terminals take their system from what they are
// connected to, so they are named and left alone rather than written.
//
// A DUCT TYPE IS NEVER GIVEN A PIPE SYSTEM, and the other way round: the
// domain is checked before anything is written.
//
// ONLY THE MODEL SAYS IT CHANGED. Revit may hold the old type - a run joined
// to a system with base equipment can refuse, or carry the change to the
// whole connected network. So each element's System Type is read back after
// a regeneration, and only a read that equals the asked type counts.
//
// VERSION 3 (2026-12-28, row 5b-2979) - A JOINED RUN WITH NO SYSTEM AT ALL. Pipes joined
// to fittings that have no system either refused every type, and version 2 said "it
// belongs to a system it will not split", which was not so. When all of such a joined
// run is handed in, its joints are opened, each run is set, and the same joints are
// closed again and read back; if one does not close, all of that is taken back. When part
// of it was not handed in, nothing is opened and the answer names what is missing. A
// joint to anything that has a system is never opened.

var changed = 0;
var changedIds = new List<ElementId>();
var alreadyThat = new List<ElementId>();
var notChanged = new List<ElementId>();
var findings = new List<string>();
var lines = new List<string>();

var isDuctType = systemType is MechanicalSystemType;
var isPipeType = systemType is PipingSystemType;

Func<Element, ElementId> currentType = e =>
{
    try
    {
        var system = e as MEPSystem;
        if (system != null) return system.GetTypeId();
        var p = e.get_Parameter(BuiltInParameter.RBS_DUCT_SYSTEM_TYPE_PARAM);
        if (p == null || p.AsElementId() == ElementId.InvalidElementId)
            p = e.get_Parameter(BuiltInParameter.RBS_PIPING_SYSTEM_TYPE_PARAM);
        return p == null ? ElementId.InvalidElementId : p.AsElementId();
    }
    catch { return ElementId.InvalidElementId; }
};

Func<Element, string> label = e =>
    (e.Category == null ? "element" : e.Category.Name) + " " + e.Id;

// ---- SET WITH THE JOINTS OPEN: begin
// The same lines stand in COPY_ELEMENTS, MIRROR_ELEMENTS, COPY_ELEMENTS_BETWEEN_DOCUMENTS
// and SET_MEP_SYSTEM_TYPE (row 5b-2979). Revit takes no system type on a run with no system
// while it is joined to fittings that have none either: it throws nothing and the run stays
// Undefined. With the joints of every such run open each one takes it, and joined again
// they hold it (seen on Revit 2024, 2026-12-28).
Func<Element, string> runWord = e => e is Pipe ? "pipe" : e is FlexPipe ? "flex pipe"
    : e is Duct ? "duct" : e is FlexDuct ? "flex duct" : null;
Func<Element, ElementId> systemTypeOf = run =>
{
    var held = run.get_Parameter(run is Pipe || run is FlexPipe ? BuiltInParameter.RBS_PIPING_SYSTEM_TYPE_PARAM
        : BuiltInParameter.RBS_DUCT_SYSTEM_TYPE_PARAM);
    return held == null ? ElementId.InvalidElementId : held.AsElementId() ?? ElementId.InvalidElementId;
};
Func<Element, List<Connector>> connectorsOf = e =>
{
    var run = e as MEPCurve;
    var family = e as FamilyInstance;
    var part = e as FabricationPart;
    var manager = run != null && !(e is InsulationLiningBase) ? run.ConnectorManager
        : family != null && family.MEPModel != null ? family.MEPModel.ConnectorManager
        : part != null ? part.ConnectorManager : null;
    return manager == null ? new List<Connector>() : manager.Connectors.Cast<Connector>().ToList();
};
// What is really joined to a connector. Insulation and lining answer in AllRefs as a
// Reference and a system as Logical, and neither is a joint.
Func<Connector, List<Connector>> partnersOf = end => end.AllRefs.Cast<Connector>()
    .Where(c => (c.ConnectorType & ConnectorType.Physical) != 0 && c.Owner != null && c.Owner.Id != end.Owner.Id
        && !(c.Owner is MEPSystem) && !(c.Owner is InsulationLiningBase)).ToList();
// All that is joined to an element, one to the next, going on through what `through` lets.
Func<Element, Func<Element, bool>, List<Element>> networkOf = (start, through) =>
{
    var found = new List<Element> { start };
    var seen = new HashSet<ElementId> { start.Id };
    for (var i = 0; i < found.Count; i++)
        if (through(found[i]))
            foreach (var other in connectorsOf(found[i]).SelectMany(c => partnersOf(c)).Select(c => c.Owner))
                if (seen.Add(other.Id)) found.Add(other);
    return found;
};
// A joined run ends at equipment and terminals: what is on their other side is on a system of its own.
var passesOn = new[] { BuiltInCategory.OST_PipeFitting, BuiltInCategory.OST_PipeAccessory, BuiltInCategory.OST_DuctFitting,
    BuiltInCategory.OST_DuctAccessory }.Select(c => new ElementId(c)).ToList();
Func<Element, bool> inRun = e => runWord(e) != null || (e.Category != null && passesOn.Contains(e.Category.Id));
// The system types the connectors of a joined run read. Read once for each run of it, and
// forgotten when one is set or a step is taken back.
var connectorTypes = new Dictionary<ElementId, List<ElementId>>();
// By its own System Type, or by the system it is in. A run copied with its fittings can read
// Undefined with neither until the change is kept: Revit has put a system on each open END of
// it and merges them only then (seen on Revit 2024, 2026-12-28). So the connectors of all of
// its joined run are asked too - a pipe in the middle has no open end of its own.
Func<Element, ElementId, bool> onSystem = (run, type) =>
{
    var own = systemTypeOf(run);
    if (own == type) return true;
    var system = ((MEPCurve)run).MEPSystem;
    if (system != null) return system.GetTypeId() == type;
    if (own != ElementId.InvalidElementId) return false;
    if (!connectorTypes.ContainsKey(run.Id))
    {
        var joined = networkOf(run, inRun).Where(inRun).ToList();
        var read = new List<ElementId>();
        foreach (var end in joined.SelectMany(e => connectorsOf(e)))
        {
            try { if (end.MEPSystem != null) read.Add(end.MEPSystem.GetTypeId()); }
            catch (Exception) { }                    // a connector that cannot be on a system
        }
        foreach (var each in joined) connectorTypes[each.Id] = read;
    }
    var types = connectorTypes[run.Id];
    return types.Count > 0 && types.All(t => t == type);
};
// Empty when Revit took the call - whether it holds is read after a Regenerate.
Func<Element, ElementId, string> giveSystem = (run, type) =>
{
    connectorTypes.Clear();
    try
    {
        if (run is Pipe) ((Pipe)run).SetSystemType(type);
        else if (run is Duct) ((Duct)run).SetSystemType(type);
        else
        {
            var slot = run.get_Parameter(run is FlexPipe ? BuiltInParameter.RBS_PIPING_SYSTEM_TYPE_PARAM
                : BuiltInParameter.RBS_DUCT_SYSTEM_TYPE_PARAM);
            if (slot == null || slot.IsReadOnly) return "its System Type cannot be written";
            slot.Set(type);
        }
        return "";
    }
    catch (Exception ex) { return ex.Message; }
};
// The runs in `asked`, each with the type it is to have: their joints opened, each one set,
// the same joints closed again. Empty when all of it reads back, null when there is no joint
// that may be opened, else the reason - and then it was all taken back, so whatever was held
// from before must be fetched again by its id.
Func<Dictionary<ElementId, ElementId>, Func<Connector, bool>, string> setOpened = (asked, mayOpen) =>
{
    Func<ElementId, int, Connector> endOf = (id, number) => connectorsOf(doc.GetElement(id)).FirstOrDefault(c => c.Id == number);
    var ends = new List<Tuple<ElementId, int, XYZ>>();
    var others = new List<Tuple<ElementId, int, XYZ>>();
    foreach (var id in asked.Keys)
        foreach (var end in connectorsOf(doc.GetElement(id)).Where(c => c.ConnectorType == ConnectorType.End && mayOpen(c)))
            // A tap stands on the side of its pipe and would not find its place again: End to End only.
            foreach (var other in partnersOf(end).Where(c => c.ConnectorType == ConnectorType.End && mayOpen(c)))
            {
                if (Enumerable.Range(0, ends.Count).Any(i => ends[i].Item1 == other.Owner.Id && ends[i].Item2 == other.Id
                    && others[i].Item1 == id && others[i].Item2 == end.Id)) continue;
                ends.Add(Tuple.Create(id, end.Id, end.Origin));
                others.Add(Tuple.Create(other.Owner.Id, other.Id, other.Origin));
            }
    if (ends.Count == 0) return null;

    var no = "";
    using (var taken = new SubTransaction(doc))
    {
        taken.Start();
        try
        {
            for (var i = 0; i < ends.Count; i++)
                endOf(ends[i].Item1, ends[i].Item2).DisconnectFrom(endOf(others[i].Item1, others[i].Item2));
        }
        catch (Exception ex) { no = "a joint would not open (" + ex.Message + ")"; }
        if (no.Length == 0)
        {
            doc.Regenerate();
            foreach (var one in asked)
                if (no.Length == 0) no = giveSystem(doc.GetElement(one.Key), one.Value);
        }
        if (no.Length == 0)
        {
            doc.Regenerate();
            try
            {
                for (var i = 0; i < ends.Count; i++)
                    endOf(ends[i].Item1, ends[i].Item2).ConnectTo(endOf(others[i].Item1, others[i].Item2));
            }
            catch (Exception ex) { no = "a joint would not close again (" + ex.Message + ")"; }
        }
        if (no.Length == 0)
        {
            doc.Regenerate();
            for (var i = 0; i < ends.Count && no.Length == 0; i++)
            {
                Connector a = endOf(ends[i].Item1, ends[i].Item2), b = endOf(others[i].Item1, others[i].Item2);
                if (a == null || b == null || !a.IsConnectedTo(b))
                    no = "id " + ends[i].Item1 + " and id " + others[i].Item1 + " would not join again";
                else if (a.Origin.DistanceTo(ends[i].Item3) > 1.0 / 304.8 || b.Origin.DistanceTo(others[i].Item3) > 1.0 / 304.8)
                    no = "the joint of id " + ends[i].Item1 + " and id " + others[i].Item1 + " moved";
            }
            if (no.Length == 0 && asked.Any(one => !onSystem(doc.GetElement(one.Key), one.Value)))
                no = "Revit did not hold it when they were joined again";
        }
        if (no.Length == 0) taken.Commit();
        else taken.RollBack();
    }
    if (no.Length > 0) connectorTypes.Clear();
    return no;
};
// ---- SET WITH THE JOINTS OPEN: end

var attempted = new List<ElementId>();
var labelOf = new Dictionary<ElementId, string>();

if (systemType == null || (!isDuctType && !isPipeType))
{
    lines.Add("No duct or pipe system type was given, so NOTHING WAS CHANGED. Name one as it "
        + "reads in the Project Browser - Return Air, Domestic Hot Water.");
}
else
{
    foreach (var element in elements)
    {
        if (element == null || !element.IsValidObject) continue;

        if (currentType(element) == systemType.Id)
        {
            alreadyThat.Add(element.Id);
            continue;
        }

        var duct = element as Duct;
        var pipe = element as Pipe;
        var system = element as MEPSystem;
        var isDuctSide = duct != null || element is FlexDuct || element is MechanicalSystem;
        var isPipeSide = pipe != null || element is FlexPipe || element is PipingSystem;

        if (!isDuctSide && !isPipeSide)
        {
            notChanged.Add(element.Id);
            lines.Add(label(element) + ": left alone - a fitting, accessory, terminal or "
                + "equipment takes its system from what it is connected to.");
            continue;
        }
        if ((isDuctSide && !isDuctType) || (isPipeSide && !isPipeType))
        {
            notChanged.Add(element.Id);
            lines.Add(label(element) + ": left alone - \"" + systemType.Name + "\" is a "
                + (isDuctType ? "duct" : "pipe") + " system type and this is a "
                + (isDuctSide ? "duct" : "pipe") + ".");
            continue;
        }

        try
        {
            var no = "";
            if (system != null) system.ChangeTypeId(systemType.Id);
            else no = giveSystem(element, systemType.Id);
            if (no.Length > 0) throw new InvalidOperationException(no);
            attempted.Add(element.Id);
            labelOf[element.Id] = label(element);
        }
        catch (Exception ex)
        {
            notChanged.Add(element.Id);
            lines.Add(label(element) + ": Revit refused - " + ex.Message);
        }
    }

    doc.Regenerate();

    // Several of one joined run set in one go may read the old type until they are set once
    // more, with the first settled.
    var typeId = systemType.Id;
    Func<ElementId, bool> holds = id =>
    {
        var now = doc.GetElement(id);
        return now is MEPCurve ? onSystem(now, typeId) : currentType(now) == typeId;
    };
    var late = attempted.Where(id => doc.GetElement(id) is MEPCurve && systemTypeOf(doc.GetElement(id)) != typeId).ToList();
    if (late.Count > 0)
    {
        foreach (var id in late) giveSystem(doc.GetElement(id), typeId);
        doc.Regenerate();
        late = late.Where(id => !holds(id)).ToList();
    }

    // VERSION 3: those that have no system at all, one joined run after the other.
    var given = new HashSet<ElementId>(elements.Where(e => e != null && e.IsValidObject).Select(e => e.Id));
    var why = new Dictionary<ElementId, string>();
    var openedFor = 0;
    foreach (var id in late)
    {
        if (why.ContainsKey(id) || holds(id)) continue;
        var run = (MEPCurve)doc.GetElement(id);
        if (run.MEPSystem != null || systemTypeOf(run) != ElementId.InvalidElementId) continue;

        var joined = networkOf(run, inRun);
        var runs = joined.Where(e => runWord(e) != null && !onSystem(e, typeId)).Select(e => e.Id).ToList();
        var missing = runs.Where(each => !given.Contains(each)).ToList();
        var no = "";
        string owner;
        if (missing.Count > 0)
            no = "it has no system, and Revit takes a system type on such a joined run only when all of it is set in one go. "
                + "Hand in these too: id " + string.Join(", ", missing.Take(20)) + (missing.Count > 20 ? " and " + (missing.Count - 20) + " more" : "");
        else if (doc.IsWorkshared)
            foreach (var each in joined)
                if (no.Length == 0 && WorksharingUtils.GetCheckoutStatus(doc, each.Id, out owner) == CheckoutStatus.OwnedByOtherUser)
                    no = "it has no system, and id " + each.Id + " of the same joined run is being edited by " + owner;
        if (no.Length == 0)
        {
            var asked = runs.Where(each => late.Contains(each)).ToList();
            Func<Connector, bool> onNone = c => { try { return c.MEPSystem == null; } catch (Exception) { return false; } };
            no = setOpened(asked.ToDictionary(each => each, each => typeId), onNone)
                ?? "it has no system, Revit did not take one, and it has no joint that could be opened";
            if (no.Length == 0) openedFor += asked.Count;
        }
        if (no.Length > 0) foreach (var each in runs) why[each] = no;
    }

    // READ BACK. Only a System Type that now equals the asked one counts.
    foreach (var id in attempted)
    {
        if (holds(id))
        {
            changed++;
            changedIds.Add(id);
        }
        else
        {
            notChanged.Add(id);
            lines.Add(labelOf[id] + (why.ContainsKey(id) ? ": NOT changed - " + why[id] + "."
                : ": asked, and its System Type still reads the old one - "
                    + "Revit kept it, usually because the run belongs to a system it will not split."));
        }
    }

    findings.Add("System type \"" + doc.GetElement(typeId).Name + "\": " + changed + " changed and read back, "
        + alreadyThat.Count + " already that type, " + notChanged.Count + " not changed.");
    if (openedFor > 0)
        findings.Add(openedFor + " of them had no system at all, so their joints were opened, each was set, and the same joints "
            + "were closed again and read back.");
    if (changed > 0)
        findings.Add("Revit can carry a system type along the whole connected run, so elements "
            + "beyond those handed in may have changed too. Check the System Browser.");
}

var report = string.Join(" | ", lines);
findings.AddRange(lines);
// Why none was changed, in words (version 2, row 5b-2744) - only when none was
// that type already.
var refused = changed == 0 && alreadyThat.Count == 0 && lines.Count > 0
    ? "No system type was changed. " + string.Join(" ", lines.Take(5)) + (lines.Count > 5 ? " And " + (lines.Count - 5) + " more." : "") : "";
