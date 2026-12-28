// NOT STANDALONE. Assumes `doc`, `run`, `startMm`, `endMm`, `offsetMm`,
// `angleDegrees`, `direction` and `makeElbows` are in scope; leaves `runs`,
// `elements`, `elbows`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// VERSION 5 (2026-12-28, row 5b-3099) - an elbow of a family just loaded and never placed
// yet is switched on before it is asked for, inside each step that may be taken back.
//
// VERSION 3 (2026-12-28, row 5b-2990) - THE WHOLE OFFSET, NOT HALF OF IT. Version
// 2 broke the run, moved the stretch, drew two legs and left four open corners for
// FIT_MEP_JOINTS - under a name that tool does not read. Now the four elbows are
// made here, in the same step: all four, or the run is left as it was. The legs
// and the elbows take the run's insulation, lining, workset, phase, comments and
// project parameters; what the run was joined to is compared before and after;
// cable tray and conduit are done too, and a run may go sideways.
//
// THE ELBOW IS MEASURED BEFORE THE RUN IS TOUCHED. Revit takes an elbow on a leg
// that is too short, turns the leg inside out, and refuses the whole job at the
// very end - so a call that did not throw says nothing. Two elbows of the run's
// own type and size are built on long pieces well clear of it, read, and rolled
// back. Every length a refusal names comes from that reading, never from a table.
//
// BREAK, MOVE, DRAW, FIT. Ducts and pipes are broken with Revit's own break, so
// their far ends keep their connections. Revit has no break for a cable tray or a
// conduit: there the run is cut back to its first piece, the rest is drawn new on
// its type and size, and what was joined at the far end is joined to the new piece.
//
// VERSION 2 (row 5b-2459) - EVERY PIECE IS READ BACK, OR NOTHING STAYS.

var runs = new List<Element>();
var elements = new List<Element>();
var elbows = new List<Element>();
var refused = new List<string>();
var findings = new List<string>();

var curve = run == null ? null : run as MEPCurve;
Line line = null;
if (curve != null)
{
    var place = curve.Location as LocationCurve;
    if (place != null) line = place.Curve as Line;
}

// Inside a block to the end, so what this works with is not printed in the answer.
{
// A PART NEVER PLACED YET IS SWITCHED ON FIRST (row 5b-3099). The types of a family just
// loaded are not active in Revit, and a fitting made of one is refused with "failed to
// insert union" and no more. So every part the run types name - each group of the Routing
// Preferences, and the fittings in the type itself - is made active before Revit is asked
// for the first fitting. This block is the same, word for word, in each card that asks.
var neverPlaced = new List<string>();
Action<IEnumerable<ElementId>> switchPartsOn = kindIds =>
{
    var ruleParts = new List<FamilySymbol>();
    foreach (var kindId in kindIds.Distinct().ToList())
    {
        var ruleType = doc.GetElement(kindId) as MEPCurveType;
        if (ruleType == null) continue;
        foreach (RoutingPreferenceRuleGroupType ruleGroup in Enum.GetValues(typeof(RoutingPreferenceRuleGroupType)))
        {
            // A cable tray or a conduit has no manager, and "Undefined" is no group.
            try
            {
                var ruleManager = ruleType.RoutingPreferenceManager;
                for (var ruleAt = 0; ruleManager != null && ruleAt < ruleManager.GetNumberOfRules(ruleGroup); ruleAt++)
                    ruleParts.Add(doc.GetElement(ruleManager.GetRule(ruleGroup, ruleAt).MEPPartId) as FamilySymbol);
            }
            catch (Exception) { }
        }
        foreach (var ownPart in new Func<FamilySymbol>[] { () => ruleType.Elbow, () => ruleType.Tee, () => ruleType.Cross,
            () => ruleType.Tap, () => ruleType.Union, () => ruleType.Transition, () => ruleType.MultiShapeTransition })
        {
            try { ruleParts.Add(ownPart()); } catch (Exception) { }
        }
    }
    var madeActive = false;
    foreach (var rulePart in ruleParts)
    {
        if (rulePart == null || rulePart.IsActive) continue;
        var partSaid = "'" + rulePart.FamilyName + ": " + rulePart.Name + "'";
        try { rulePart.Activate(); madeActive = true; partSaid += " (switched on first)"; }
        catch (Exception failure) { partSaid += " (Revit would not switch it on - " + failure.Message.TrimEnd('.', ' ') + ")"; }
        if (!neverPlaced.Contains(partSaid)) neverPlaced.Add(partSaid);
    }
    if (madeActive) doc.Regenerate();
};
Func<string> partsSaid = () => neverPlaced.Count == 0 ? ""
    : " Never placed yet in this model: " + string.Join(", ", neverPlaced.ToArray()) + ".";

var mm = 304.8;
var isDuct = run is Duct;
var isPipe = run is Pipe;
var isTray = run is CableTray;
var isConduit = run is Conduit;
var kind = isDuct ? "Duct" : isPipe ? "Pipe" : isTray ? "Cable tray" : "Conduit";

// How far along the run a leg goes while it crosses `reach` at this angle.
Func<double, double, double> leanOf = (reach, degrees) =>
    Math.Abs(degrees - 90.0) < 0.01 ? 0.0 : reach / Math.Tan(degrees * Math.PI / 180.0);
// How long that leg is.
Func<double, double, double> legOf = (reach, degrees) => reach / Math.Sin(degrees * Math.PI / 180.0);
// What does not fit, in millimetres. `onRun` is what one elbow takes of the run
// before and after, `legFoot` and `legHead` what the two take of a leg, `onStretch`
// what one takes of the moved stretch. Revit draws no run shorter than 2.54 mm, so
// `slack` of 3 mm has to be left.
Func<double, double, double, double, double, double, double, double, double, double, List<string>> tooShort =
    (offset, degrees, from, to, whole, onRun, legFoot, legHead, onStretch, slack) =>
{
    // A millimetre up, but not for the dust of the arithmetic.
    Func<double, double> up = value => Math.Ceiling(value - 0.01);
    var said = new List<string>();
    var leg = legOf(offset, degrees);
    var stretch = to - from - 2.0 * leanOf(offset, degrees);
    if (leg < legFoot + legHead + slack - 0.02)
        said.Add(string.Format("each leg is {0:0} mm long and its two elbows take {1:0} mm of it - the shortest "
            + "offset that works at {2:0.#} degrees is {3:0} mm", leg, up(legFoot + legHead), degrees,
            up((legFoot + legHead + slack) * Math.Sin(degrees * Math.PI / 180.0))));
    if (stretch < 2.0 * onStretch + slack - 0.02)
        said.Add(string.Format("the moved stretch is {0:0} mm between its corners and its two elbows take {1:0} mm "
            + "of it - make the two distances at least {2:0} mm apart", stretch, up(2.0 * onStretch),
            up(to - from + 2.0 * onStretch + slack - stretch)));
    if (from < onRun + slack - 0.02)
        said.Add(string.Format("the first corner is {0:0} mm from the run's start and its elbow takes {1:0} mm - start "
            + "at {2:0} mm or more", from, up(onRun), up(onRun + slack)));
    if (whole - to < onRun + slack - 0.02)
        said.Add(string.Format("the last corner is {0:0} mm from the run's end and its elbow takes {1:0} mm - end at "
            + "{2:0} mm or less", whole - to, up(onRun), whole - up(onRun + slack)));
    return said;
};

// A FAILED REGENERATION ENDS THE CALL: the model may not be read after one, so it
// is thrown past every catch below and the whole step goes back.
var stopped = false;
Action regenerate = () =>
{
    try { doc.Regenerate(); }
    catch (Exception) { stopped = true; throw; }
};

Func<Element, Line> lineOf = e =>
{
    var lc = e == null ? null : e.Location as LocationCurve;
    return lc == null ? null : lc.Curve as Line;
};
Func<Element, ConnectorManager> managerOf = e =>
{
    var asCurve = e as MEPCurve;
    if (asCurve != null) return asCurve.ConnectorManager;
    var asPart = e as FamilyInstance;
    return asPart == null || asPart.MEPModel == null ? null : asPart.MEPModel.ConnectorManager;
};
// The end of a piece nearest a point.
Func<Element, XYZ, Connector> endAt = (e, where) =>
{
    Connector best = null;
    var manager = managerOf(e);
    if (manager == null) return null;
    foreach (Connector c in manager.Connectors)
        if (c != null && c.ConnectorType == ConnectorType.End
            && (best == null || c.Origin.DistanceTo(where) < best.Origin.DistanceTo(where))) best = c;
    return best;
};
// What a connector is really joined to. Its system and the insulation wrapped
// round it are in AllRefs as well, and are neither.
Func<Connector, List<Connector>> partnersOf = c =>
{
    var found = new List<Connector>();
    if (c == null || !c.IsConnected) return found;
    foreach (Connector r in c.AllRefs)
    {
        if (r == null || r.Owner == null || r.Owner.Id == c.Owner.Id) continue;
        if (r.ConnectorType == ConnectorType.Logical || r.Owner is MEPSystem || r.Owner is InsulationLiningBase) continue;
        found.Add(r);
    }
    return found;
};
// Everything outside these pieces that they are joined to.
Func<IEnumerable<Element>, List<ElementId>> joinedOutside = pieces =>
{
    var own = pieces.Where(p => p != null).Select(p => p.Id).ToList();
    var found = new List<ElementId>();
    foreach (var piece in pieces)
    {
        var manager = managerOf(piece);
        if (manager == null) continue;
        foreach (Connector c in manager.Connectors)
            foreach (var r in partnersOf(c))
                if (!own.Contains(r.Owner.Id) && !found.Contains(r.Owner.Id)) found.Add(r.Owner.Id);
    }
    return found;
};

// ---- WHY NOT, before anything is touched.
XYZ toward = null;
var wayWord = "";
var way = (direction ?? "").Trim().ToLowerInvariant();
Func<string> whyNot = () =>
{
    if (run == null) return "No duct, pipe, cable tray or conduit was given.";
    if (!isDuct && !isPipe && !isTray && !isConduit)
        return string.Format("{0} is not a duct, a pipe, a cable tray or a conduit{1}. A flexible run or a fabrication "
            + "part has no straight line to break.", run.Id, run.Category == null ? "" : " but " + run.Category.Name);
    if (line == null) return string.Format("{0} is not one straight run, so it was not touched.", run.Id);
    if ((isDuct && ((Duct)run).IsPlaceholder) || (isPipe && ((Pipe)run).IsPlaceholder))
        return string.Format("{0} is a placeholder. Convert it to a real {1} first.", run.Id, kind.ToLowerInvariant());
    // The group is asked first: Revit reads what is in a group as pinned too.
    if (run.GroupId != null && run.GroupId != ElementId.InvalidElementId)
    {
        // Version 4 (row 5b-3054): which group, in the words SPLIT_MEP_RUN uses.
        var itsGroup = doc.GetElement(run.GroupId);
        return string.Format("{0} {1} was not offset, and nothing on it was changed: it is in the group '{2}' (id {3}), and a cut "
            + "from outside changes this copy of the group alone. Offset it by hand in Edit Group in Revit, or Ungroup it first and "
            + "ask again.", kind, run.Id, itsGroup == null ? "(name not read)" : itsGroup.Name, run.GroupId);
    }
    if (run.Pinned) return string.Format("{0} is pinned. Unpin it and ask again. Nothing was changed.", run.Id);
    if (run.DesignOption != null && run.DesignOption.Id != DesignOption.GetActiveDesignOptionId(doc))
        return string.Format("{0} is in the design option \"{1}\", which is not the one being edited.", run.Id, run.DesignOption.Name);
    if (doc.IsWorkshared)
        foreach (var id in new[] { run.Id }.Concat(joinedOutside(new[] { run })))
        {
            string owner;
            if (WorksharingUtils.GetCheckoutStatus(doc, id, out owner) == CheckoutStatus.OwnedByOtherUser)
                return string.Format("{0} is held by {1} in this shared model{2}. Nothing was changed.", id,
                    string.IsNullOrEmpty(owner) ? "another user" : owner,
                    id == run.Id ? "" : string.Format(", and {0} is joined to it", run.Id));
        }
    if (!(angleDegrees > 9.99 && angleDegrees < 90.01))
        return string.Format("{0:0.#} degrees was asked for; the legs are drawn at 90, 45, 30 or any angle from 10 to "
            + "90.", angleDegrees);
    if (double.IsNaN(offsetMm) || double.IsInfinity(offsetMm) || double.IsNaN(startMm) || double.IsNaN(endMm))
        return "The two distances and the offset have to be numbers, in millimetres.";
    if (Math.Abs(offsetMm) < 1.0)
        return string.Format("An offset of {0:0.###} mm was asked for, so the run was not touched. The offset is in "
            + "millimetres.", offsetMm);

    var along = line.Direction;
    var steep = Math.Abs(along.Z) > 0.5;
    if (way != "" && offsetMm < 0)
        return string.Format("With direction={0} the offset is how far, so give it without the minus sign.", way);
    if (way == "" || way == "up" || way == "down")
    {
        if (steep)
            return string.Format("{0} rises more than it runs, so up and down is no offset for it. Say where it goes with "
                + "direction: north, south, east or west{1}.", run.Id, Math.Abs(along.Z) > 0.999 ? "" : ", left or right");
        var up = way == "" ? offsetMm > 0 : way == "up";
        toward = up ? XYZ.BasisZ : XYZ.BasisZ.Negate();
        wayWord = up ? "UP" : "DOWN";
        return "";
    }
    if (way == "left" || way == "right")
    {
        if (Math.Abs(along.Z) > 0.999)
            return string.Format("{0} is upright, so it has no left or right. Say direction=north, south, east or west.", run.Id);
        // Looking from the run's start to its end.
        var left = XYZ.BasisZ.CrossProduct(along).Normalize();
        toward = way == "left" ? left : left.Negate();
        wayWord = "to the " + way.ToUpperInvariant();
        return "";
    }
    if (way == "north" || way == "south" || way == "east" || way == "west")
    {
        toward = way == "north" ? XYZ.BasisY : way == "south" ? XYZ.BasisY.Negate()
            : way == "east" ? XYZ.BasisX : XYZ.BasisX.Negate();
        if (Math.Abs(along.DotProduct(toward)) > 0.02)
            return string.Format("{0} does not cross {1} squarely on plan, so it cannot be offset that way. Use left or "
                + "right, looking from its start to its end.", run.Id, way);
        wayWord = "to the " + way.ToUpperInvariant();
        return "";
    }
    return string.Format("\"{0}\" is not a direction this knows. Use up, down, left, right, north, south, east or west - "
        + "or leave it out, and a minus offset goes down.", direction);
};

var stop = whyNot();
double d1 = 0, d2 = 0, length = 0, lean = 0, reachFt = 0;
if (stop == "")
{
    length = line.Length;
    d1 = Math.Min(startMm, endMm) / mm;
    d2 = Math.Max(startMm, endMm) / mm;
    reachFt = Math.Abs(offsetMm) / mm;
    lean = leanOf(reachFt, angleDegrees);
    if (d1 <= 1.0 / mm || d2 >= length - 1.0 / mm)
        stop = string.Format("The stretch {0:0} to {1:0} mm does not fall inside the run, which is "
            + "{2:0} mm long measured from its start.", d1 * mm, d2 * mm, length * mm);
    else if (d2 - d1 <= 2.0 * lean + 1.0 / mm)
        stop = lean > 0
            ? string.Format("At {0:0.#} degrees each leg runs {1:0} mm along, so the stretch must be longer "
                + "than {2:0} mm - it is {3:0}.", angleDegrees, lean * mm, 2.0 * lean * mm, (d2 - d1) * mm)
            : "The two distances are the same, so there is no stretch between them to move.";
    else
    {
        // A BRANCH TAPPED INTO THE STRETCH WOULD BE TORN OFF when it moves, so
        // it is looked for BEFORE anything is broken: a joined connector whose
        // point lies between the two distances.
        var tapped = new List<string>();
        foreach (Connector c in curve.ConnectorManager.Connectors)
        {
            var partners = partnersOf(c);
            if (partners.Count == 0) continue;
            var at = (c.Origin - line.GetEndPoint(0)).DotProduct(line.Direction);
            if (at > d1 - 1.0 / mm && at < d2 + 1.0 / mm)
                foreach (var r in partners) tapped.Add(string.Format("{0} at {1:0} mm", r.Owner.Id, at * mm));
        }
        if (tapped.Count > 0)
            stop = string.Format("Something is connected to {0} inside the stretch - {1} - and would be "
                + "torn off when it moves. Nothing was changed; move the stretch clear of it, or reroute the "
                + "branch first.", run.Id, string.Join(", ", tapped));
    }
}

if (stop == "")
{
    var start = line.GetEndPoint(0);
    var end = line.GetEndPoint(1);
    var along = line.Direction;
    var a = start + along * d1;
    var b = start + along * d2;
    // The stretch: out by the offset, pulled in by the lean of its legs.
    var aTop = a + along * lean + toward * reachFt;
    var bTop = b - along * lean + toward * reachFt;

    // ---- WHAT THE RUN IS, read before it is touched.
    var typeId = run.GetTypeId();
    var runType = doc.GetElement(typeId) as MEPCurveType;
    var typeName = runType == null ? "its type" : "'" + runType.Name + "'";
    var level = curve.ReferenceLevel;
    var systemTypeId = ElementId.InvalidElementId;
    if (isDuct || isPipe)
    {
        var systemParam = run.get_Parameter(isDuct ? BuiltInParameter.RBS_DUCT_SYSTEM_TYPE_PARAM
                                                   : BuiltInParameter.RBS_PIPING_SYSTEM_TYPE_PARAM);
        if (systemParam != null && systemParam.HasValue) systemTypeId = systemParam.AsElementId();
    }
    var sizeParams = isDuct
        ? new[] { BuiltInParameter.RBS_CURVE_WIDTH_PARAM, BuiltInParameter.RBS_CURVE_HEIGHT_PARAM,
                  BuiltInParameter.RBS_CURVE_DIAMETER_PARAM }
        : isPipe ? new[] { BuiltInParameter.RBS_PIPE_DIAMETER_PARAM }
        : isTray ? new[] { BuiltInParameter.RBS_CABLETRAY_WIDTH_PARAM, BuiltInParameter.RBS_CABLETRAY_HEIGHT_PARAM }
        : new[] { BuiltInParameter.RBS_CONDUIT_DIAMETER_PARAM };
    var sizes = new Dictionary<BuiltInParameter, double>();
    foreach (var which in sizeParams)
    {
        var p = run.get_Parameter(which);
        if (p != null && p.HasValue && !p.IsReadOnly) sizes[which] = p.AsDouble();
    }
    var sizeOf = sizes.Values.DefaultIfEmpty(1.0).Max();
    var isFlatSided = sizes.Count == 2;

    // The insulation and the lining it carries: each one's type and thickness.
    Func<ElementId, bool, List<InsulationLiningBase>> coversOn = (id, lining) =>
        (lining ? InsulationLiningBase.GetLiningIds(doc, id) : InsulationLiningBase.GetInsulationIds(doc, id))
            .Select(one => doc.GetElement(one) as InsulationLiningBase).Where(one => one != null).ToList();
    var insulationWas = isDuct || isPipe
        ? coversOn(run.Id, false).Select(one => new KeyValuePair<ElementId, double>(one.GetTypeId(), one.Thickness)).ToList()
        : new List<KeyValuePair<ElementId, double>>();
    var liningWas = isDuct
        ? coversOn(run.Id, true).Select(one => new KeyValuePair<ElementId, double>(one.GetTypeId(), one.Thickness)).ToList()
        : new List<KeyValuePair<ElementId, double>>();

    // What it is joined to, and what is drawn on it.
    var joinedBefore = joinedOutside(new[] { run });
    var atStart = partnersOf(endAt(run, start)).Select(r => r.Owner.Id.ToString()).Distinct().ToList();
    var atEnd = partnersOf(endAt(run, end)).Select(r => r.Owner.Id.ToString()).Distinct().ToList();
    var noted = run.GetDependentElements(new LogicalOrFilter(new ElementClassFilter(typeof(IndependentTag)),
        new ElementClassFilter(typeof(Dimension)))).Where(id => id != run.Id).ToList();
    // Its System Name is not read: Revit joins the systems up only at the commit, and
    // before that the new pieces read other names or none.

    // WHICH WAY ITS WIDTH LIES. A leg has to be the run turned about the elbow's
    // axis - Revit draws an upright duct with a width of its own choosing. Null
    // on a round run, which has none.
    var runWidth = isFlatSided && endAt(run, start) != null ? endAt(run, start).CoordinateSystem.BasisX : null;
    var trayUp = isTray ? ((CableTray)run).CurveNormal : null;
    var legUp = (aTop - a).Normalize();
    var legDown = (b - bTop).Normalize();
    Func<XYZ, XYZ, XYZ> turnedTo = (what, heading) =>
    {
        var axis = along.CrossProduct(heading);
        var sine = axis.GetLength();
        if (sine < 1e-9) return what;
        axis = axis * (1.0 / sine);
        var cosine = along.DotProduct(heading);
        return what * cosine + axis.CrossProduct(what) * sine + axis * (axis.DotProduct(what) * (1.0 - cosine));
    };

    var notCopied = new List<string>();
    // The run's own words and numbers onto a new piece: its workset and phases, and -
    // on a piece of run - its comments and the project's own parameters. Never its Mark.
    Action<Element, bool> carry = (made, isPiece) =>
    {
        Action<Parameter, Parameter, string> put = (from, to, name) =>
        {
            if (from == null || !from.HasValue || to == null) return;
            if (from.StorageType != to.StorageType) return;
            try
            {
                if (from.StorageType == StorageType.String)
                {
                    var text = from.AsString() ?? "";
                    if (text == (to.AsString() ?? "")) return;
                    if (to.IsReadOnly || !to.Set(text)) { if (!notCopied.Contains(name)) notCopied.Add(name); }
                }
                else if (from.StorageType == StorageType.Double)
                {
                    if (to.HasValue && from.AsDouble() == to.AsDouble()) return;
                    if (to.IsReadOnly || !to.Set(from.AsDouble())) { if (!notCopied.Contains(name)) notCopied.Add(name); }
                }
                else if (from.StorageType == StorageType.Integer)
                {
                    if (to.HasValue && from.AsInteger() == to.AsInteger()) return;
                    if (to.IsReadOnly || !to.Set(from.AsInteger())) { if (!notCopied.Contains(name)) notCopied.Add(name); }
                }
                else if (from.StorageType == StorageType.ElementId)
                {
                    if (to.HasValue && from.AsElementId() == to.AsElementId()) return;
                    if (to.IsReadOnly || !to.Set(from.AsElementId())) { if (!notCopied.Contains(name)) notCopied.Add(name); }
                }
            }
            catch (Exception) { if (!notCopied.Contains(name)) notCopied.Add(name); }
        };
        if (doc.IsWorkshared)
            put(run.get_Parameter(BuiltInParameter.ELEM_PARTITION_PARAM), made.get_Parameter(BuiltInParameter.ELEM_PARTITION_PARAM), "Workset");
        put(run.get_Parameter(BuiltInParameter.PHASE_CREATED), made.get_Parameter(BuiltInParameter.PHASE_CREATED), "Phase Created");
        put(run.get_Parameter(BuiltInParameter.PHASE_DEMOLISHED), made.get_Parameter(BuiltInParameter.PHASE_DEMOLISHED), "Phase Demolished");
        if (!isPiece) return;
        put(run.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS), made.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS), "Comments");
        foreach (Parameter p in run.Parameters)
        {
            var own = p == null ? null : p.Definition as InternalDefinition;
            if (own == null || own.BuiltInParameter != BuiltInParameter.INVALID || p.IsReadOnly) continue;
            put(p, made.get_Parameter(own), own.Name);
        }
    };

    // One new piece on the run's type, system and size.
    var segmentParam = isPipe ? run.get_Parameter(BuiltInParameter.RBS_PIPE_SEGMENT_PARAM) : null;
    Func<XYZ, XYZ, MEPCurve> draw = (from, to) =>
    {
        MEPCurve made;
        if (isDuct) made = Duct.Create(doc, systemTypeId, typeId, level.Id, from, to);
        else if (isPipe) made = Pipe.Create(doc, systemTypeId, typeId, level.Id, from, to);
        else if (isTray) made = CableTray.Create(doc, typeId, from, to, level == null ? ElementId.InvalidElementId : level.Id);
        else made = Conduit.Create(doc, typeId, from, to, level == null ? ElementId.InvalidElementId : level.Id);
        if (segmentParam != null && segmentParam.HasValue)
        {
            var p = made.get_Parameter(BuiltInParameter.RBS_PIPE_SEGMENT_PARAM);
            if (p != null && !p.IsReadOnly && p.AsElementId() != segmentParam.AsElementId()) p.Set(segmentParam.AsElementId());
        }
        foreach (var size in sizes)
        {
            var p = made.get_Parameter(size.Key);
            if (p != null && !p.IsReadOnly) p.Set(size.Value);
        }
        return made;
    };
    // Turned until its width lies as the run's does, seen through the elbow.
    // Read after a regeneration; false when it still does not.
    Func<MEPCurve, XYZ, XYZ, bool> standsRight = (piece, from, heading) =>
    {
        if (runWidth == null) return true;
        var c = endAt(piece, from);
        return c != null && Math.Abs(c.CoordinateSystem.BasisX.DotProduct(turnedTo(runWidth, heading))) > 0.999;
    };
    Action<MEPCurve, XYZ, XYZ> square = (piece, from, heading) =>
    {
        if (isTray) { ((CableTray)piece).CurveNormal = turnedTo(trayUp, heading); return; }
        if (runWidth == null || standsRight(piece, from, heading)) return;
        var lies = endAt(piece, from).CoordinateSystem.BasisX;
        var want = turnedTo(runWidth, heading);
        var turn = Math.Atan2(heading.DotProduct(lies.CrossProduct(want)), lies.DotProduct(want));
        ElementTransformUtils.RotateElement(doc, piece.Id, Line.CreateBound(from, from + heading), turn);
    };

    // WHAT REVIT INSERTS AT A CORNER, said when it will not - as FIT_MEP_JOINTS says it.
    Func<string> elbowRule = () =>
    {
        try
        {
            if (runType == null) return "";
            if (isTray || isConduit)
            {
                var part = runType.Elbow;
                return string.Format(". {0} has {1} - look at the Fitting rows in its Type Properties", typeName,
                    part == null ? "NO elbow set" : "the elbow '" + part.FamilyName + ": " + part.Name + "'");
            }
            var manager = runType.RoutingPreferenceManager;
            var rules = manager == null ? 0 : manager.GetNumberOfRules(RoutingPreferenceRuleGroupType.Elbows);
            if (rules == 0)
                return string.Format(". {0} has NO Elbows rule in its Routing Preferences, so Revit has no part "
                    + "to insert - add one (SET_ROUTING_PREFERENCE)", typeName);
            var parts = new List<string>();
            for (var r = 0; r < rules; r++)
            {
                var symbol = doc.GetElement(manager.GetRule(RoutingPreferenceRuleGroupType.Elbows, r).MEPPartId) as FamilySymbol;
                parts.Add("rule " + r + (symbol == null ? " <a part not loaded>" : " '" + symbol.FamilyName + ": " + symbol.Name + "'"));
            }
            return string.Format(". {0} Elbows rule(s): {1}", typeName, string.Join(", ", parts.ToArray()));
        }
        catch (Exception) { return ""; }
    };
    Func<XYZ, string> placeOf = p => string.Format("({0:0}, {1:0}, {2:0}) mm", p.X * mm, p.Y * mm, p.Z * mm);

    if ((isDuct || isPipe) && (level == null || systemTypeId == ElementId.InvalidElementId))
        stop = string.Format("{0} has no reference level or no system type for the legs to take, so it was not "
            + "touched.", run.Id);
    // An elbow turns a flat-sided run about one of its sides, never about a corner.
    else if (makeElbows && runWidth != null)
    {
        var acrossWidth = Math.Abs(runWidth.DotProduct(along.CrossProduct(toward).Normalize()));
        if (acrossWidth > 0.04 && acrossWidth < 0.999)
            stop = string.Format("{0} is rolled about its own line: neither its width nor its height lies square to that "
                + "direction, so no elbow turns it that way. Nothing was changed.", run.Id);
    }
    if (stop == "" && makeElbows && (isDuct || isPipe) && runType != null
        && (runType.RoutingPreferenceManager == null
            || runType.RoutingPreferenceManager.GetNumberOfRules(RoutingPreferenceRuleGroupType.Elbows) == 0))
        stop = string.Format("No elbow can be made for {0}{1}. Nothing was changed.", run.Id, elbowRule());

    // ---- THE ELBOW, MEASURED. Three long pieces and the two elbows of one end, ten
    // metres to the side of the run, read and rolled back.
    if (stop == "" && makeElbows)
    {
        double onRun = 0, legFoot = 0, legHead = 0, onStretch = 0;
        var revitSaid = "";
        using (var trial = new SubTransaction(doc))
        {
            trial.Start();
            try
            {
                switchPartsOn(new[] { run.GetTypeId() });
                var apart = Math.Max(3000.0 / mm, 20.0 * sizeOf);
                var corner = a + along.CrossProduct(toward).Normalize() * (10000.0 / mm + sizeOf);
                var head = corner + legUp * apart;
                var one = draw(corner - along * apart, corner);
                var two = draw(corner, head);
                var three = draw(head, head + along * apart);
                regenerate();
                square(one, corner, along); square(two, corner, legUp); square(three, head, along);
                regenerate();
                var foot = doc.Create.NewElbowFitting(endAt(one, corner), endAt(two, corner));
                var top = foot == null ? null : doc.Create.NewElbowFitting(endAt(two, head), endAt(three, head));
                regenerate();
                if (foot == null || top == null) revitSaid = "Revit returned no elbow";
                else
                {
                    onRun = mm * endAt(one, corner).Origin.DistanceTo(corner);
                    legFoot = mm * endAt(two, corner).Origin.DistanceTo(corner);
                    legHead = mm * endAt(two, head).Origin.DistanceTo(head);
                    onStretch = mm * endAt(three, head).Origin.DistanceTo(head);
                }
            }
            catch (Exception failure)
            {
                if (stopped) throw;
                revitSaid = failure.Message.TrimEnd('.', ' ');
            }
            trial.RollBack();
        }
        if (revitSaid != "")
            stop = string.Format("Revit would not build the elbow at {0:0.#} degrees, on a trial with room to spare - "
                + "{1}{2}.{3} Nothing was changed.", angleDegrees, revitSaid, elbowRule(), partsSaid());
        else
        {
            var said = tooShort(Math.Abs(offsetMm), angleDegrees, d1 * mm, d2 * mm, length * mm,
                onRun, legFoot, legHead, onStretch, 3.0);
            if (said.Count > 0)
                stop = string.Format("The four elbows do not fit on {0}: {1}. Nothing was changed.", run.Id,
                    string.Join("; ", said.ToArray()));
        }
    }

    if (stop == "")
    {
        using (var attempt = new SubTransaction(doc))
        {
        attempt.Start();
        try
        {
            // Again: the trial above was taken back, and the part went back to sleep with it.
            if (makeElbows) switchPartsOn(new[] { run.GetTypeId() });
            Element startPiece = null, middle = null, endPiece = null;
            if (isDuct || isPipe)
            {
                Func<ElementId, XYZ, ElementId> breakAt = (id, point) =>
                    isDuct ? MechanicalUtils.BreakCurve(doc, id, point) : PlumbingUtils.BreakCurve(doc, id, point);

                // Break at the far point first, then at the near point on whichever
                // piece still holds it.
                var firstNew = breakAt(run.Id, b);
                if (firstNew == null || firstNew == ElementId.InvalidElementId)
                    stop = string.Format("Revit would not break {0} at {1:0} mm. Nothing was changed.", run.Id, d2 * mm);
                else
                {
                    var pieces = new List<Element> { doc.GetElement(run.Id), doc.GetElement(firstNew) };
                    Element holdsA = null;
                    foreach (var piece in pieces)
                    {
                        var l = lineOf(piece);
                        if (l != null && l.Distance(a) < 1.0 / mm) { holdsA = piece; break; }
                    }
                    var secondNew = holdsA == null ? ElementId.InvalidElementId : breakAt(holdsA.Id, a);
                    if (secondNew == null || secondNew == ElementId.InvalidElementId)
                        stop = string.Format("{0} was broken at {1:0} mm and Revit would not break it again at "
                            + "{2:0} mm, so the first break was taken back. Nothing was changed.", run.Id, d2 * mm, d1 * mm);
                    else
                    {
                        pieces.Add(doc.GetElement(secondNew));

                        // Told apart by where each one's middle is, because which half
                        // keeps the original id is Revit's business.
                        Func<XYZ, Element> nearestTo = target =>
                        {
                            Element best = null; var bestGap = double.MaxValue;
                            foreach (var piece in pieces)
                            {
                                var l = lineOf(piece);
                                if (l == null) continue;
                                var gap = l.Evaluate(0.5, true).DistanceTo(target);
                                if (gap < bestGap) { bestGap = gap; best = piece; }
                            }
                            return best;
                        };
                        startPiece = nearestTo((start + a) / 2.0);
                        middle = nearestTo((a + b) / 2.0);
                        endPiece = nearestTo((b + end) / 2.0);

                        // Open the joints at the two points: a leg goes in there.
                        Action<Element, Element> open = (one, other) =>
                        {
                            foreach (Connector c in managerOf(one).Connectors)
                                foreach (var r in partnersOf(c).Where(r => r.Owner.Id == other.Id).ToList()) c.DisconnectFrom(r);
                        };
                        open(startPiece, middle);
                        open(middle, endPiece);
                        ((LocationCurve)middle.Location).Curve = Line.CreateBound(aTop, bTop);
                        carry(startPiece, true); carry(middle, true); carry(endPiece, true);
                    }
                }
            }
            else
            {
                // NO BREAK FOR THESE TWO. What is joined at the far end is let go,
                // the run is cut back to its first piece, and the rest is drawn.
                var far = endAt(run, end);
                var held = partnersOf(far);
                foreach (var r in held) far.DisconnectFrom(r);
                ((LocationCurve)curve.Location).Curve = Line.CreateBound(start, a);
                startPiece = run;
                middle = draw(aTop, bTop);
                endPiece = draw(b, end);
                regenerate();
                square((MEPCurve)middle, aTop, along); square((MEPCurve)endPiece, b, along);
                carry(middle, true); carry(endPiece, true);
                regenerate();
                foreach (var r in held) endAt(endPiece, end).ConnectTo(r);
            }

            if (stop == "")
            {
                var legA = draw(a, aTop);
                var legB = draw(bTop, b);
                regenerate();
                square(legA, a, legUp); square(legB, bTop, legDown);
                carry(legA, true); carry(legB, true);

                // WHERE EACH PIECE STANDS, against where it was sent.
                regenerate();
                var five = new List<Element> { startPiece, legA, middle, legB, endPiece };
                var names = new[] { "the piece before it", "the first leg", "the stretch itself", "the second leg", "the piece after it" };
                var from = new[] { start, a, aTop, bTop, b };
                var to = new[] { a, aTop, bTop, b, end };
                var astray = new List<string>();
                for (var i = 0; i < 5; i++)
                {
                    var l = lineOf(five[i]);
                    var miss = l == null ? double.NaN : mm * Math.Min(
                        Math.Max(l.GetEndPoint(0).DistanceTo(from[i]), l.GetEndPoint(1).DistanceTo(to[i])),
                        Math.Max(l.GetEndPoint(0).DistanceTo(to[i]), l.GetEndPoint(1).DistanceTo(from[i])));
                    if (!(miss <= 1.0))
                        astray.Add(names[i] + (double.IsNaN(miss) ? " could not be read" : string.Format(" stands {0:0} mm from its place", miss)));
                    foreach (var size in sizes)
                    {
                        var p = five[i].get_Parameter(size.Key);
                        if (p != null && p.HasValue && Math.Abs(p.AsDouble() - size.Value) * mm > 0.1)
                            astray.Add(string.Format("{0} came out {1:0.#} mm where the run is {2:0.#}", names[i], p.AsDouble() * mm, size.Value * mm));
                    }
                }

                // THE FOUR ELBOWS.
                if (astray.Count == 0 && makeElbows)
                {
                    // Which end of each piece is which, by Revit's own number for it: a piece
                    // its elbows turned inside out has its two ends the wrong way round.
                    var firstEnd = Enumerable.Range(0, 5).Select(i => endAt(five[i], from[i]).Id).ToList();
                    var lastEnd = Enumerable.Range(0, 5).Select(i => endAt(five[i], to[i]).Id).ToList();
                    for (var i = 0; i < 4 && stop == ""; i++)
                    {
                        var corner = to[i];
                        var said = "";
                        FamilyInstance made = null;
                        try { made = doc.Create.NewElbowFitting(endAt(five[i], corner), endAt(five[i + 1], corner)); }
                        catch (Exception failure) { said = " - " + failure.Message.TrimEnd('.', ' '); }
                        if (made == null)
                            stop = string.Format("{0}: Revit would not build the elbow between {1} and {2}{3}{4}.{5} All of it "
                                + "was taken back, so nothing was changed.", placeOf(corner), names[i], names[i + 1], said, elbowRule(), partsSaid());
                        else { elbows.Add(made); carry(made, false); }
                    }
                    if (stop == "")
                    {
                        regenerate();
                        for (var i = 0; i < 5; i++)
                        {
                            // Trimmed by its elbows, never turned round, gone or moved off its line.
                            var onward = (to[i] - from[i]).Normalize();
                            XYZ near = null, next = null;
                            foreach (Connector c in managerOf(five[i]).Connectors)
                            {
                                if (c.ConnectorType != ConnectorType.End) continue;
                                if (c.Id == firstEnd[i]) near = c.Origin;
                                if (c.Id == lastEnd[i]) next = c.Origin;
                            }
                            if (near == null || next == null) { astray.Add(names[i] + " could not be read"); continue; }
                            var off = Math.Max((near - from[i]).CrossProduct(onward).GetLength(), (next - from[i]).CrossProduct(onward).GetLength());
                            if ((next - near).DotProduct(onward) <= 0) astray.Add(names[i] + " was turned end for end by its elbows - it is too short for them");
                            else if (off * mm > 1.0) astray.Add(string.Format("{0} stands {1:0} mm off its line", names[i], off * mm));
                        }
                        if (endAt(startPiece, start).Origin.DistanceTo(start) * mm > 1.0) astray.Add("the run's start has moved");
                        if (endAt(endPiece, end).Origin.DistanceTo(end) * mm > 1.0) astray.Add("the run's end has moved");
                        for (var i = 0; i < 4; i++)
                        {
                            var holds = joinedOutside(new[] { elbows[i] });
                            if (!holds.Contains(five[i].Id) || !holds.Contains(five[i + 1].Id))
                                astray.Add(string.Format("the elbow at {0} is not joined to both of its pieces", placeOf(to[i])));
                        }
                        if (!standsRight(legA, a, legUp)) astray.Add("the first leg is turned, its width where its height should be");
                        if (!standsRight(legB, bTop, legDown)) astray.Add("the second leg is turned, its width where its height should be");
                    }
                }
                if (stop == "" && astray.Count == 0)
                {
                    var joinedNow = joinedOutside(five.Concat(elbows));
                    var lost = joinedBefore.Where(id => !joinedNow.Contains(id)).Select(id => id.ToString()).ToList();
                    if (lost.Count > 0) astray.Add("it is no longer joined to " + string.Join(", ", lost));
                }
                if (stop == "" && astray.Count > 0)
                    stop = string.Format("Revit took the move of {0} and it reads back wrong: {1}. All of it was "
                        + "taken back, so nothing was changed.", run.Id, string.Join("; ", astray));

                if (stop == "")
                {
                    // THE INSULATION AND THE LINING, wherever one of them reads bare.
                    var wrapped = 0;
                    var bare = new List<string>();
                    if (insulationWas.Count + liningWas.Count > 0)
                    {
                        foreach (var e in five.Concat(elbows))
                            foreach (var lining in new[] { false, true })
                            {
                                var was = lining ? liningWas : insulationWas;
                                if (was.Count == 0 || coversOn(e.Id, lining).Count > 0) continue;
                                try
                                {
                                    foreach (var cover in was)
                                        if (lining) DuctLining.Create(doc, e.Id, cover.Key, cover.Value);
                                        else if (isDuct) DuctInsulation.Create(doc, e.Id, cover.Key, cover.Value);
                                        else PipeInsulation.Create(doc, e.Id, cover.Key, cover.Value);
                                    if (coversOn(e.Id, lining).Count > 0) wrapped++;
                                    else bare.Add(string.Format("{0} took no {1}", e.Id, lining ? "lining" : "insulation"));
                                }
                                catch (Exception failure)
                                {
                                    bare.Add(string.Format("{0} took no {1}: {2}", e.Id, lining ? "lining" : "insulation", failure.Message));
                                }
                            }
                        regenerate();
                    }

                    runs.AddRange(five);
                    elements.AddRange(five);
                    findings.Add(string.Format("{0} {1}: the stretch from {2:0} to {3:0} mm along it moved {4} by "
                        + "{5:0} mm, with a leg at each end at {6:0.#} degrees.", kind, run.Id, d1 * mm, d2 * mm, wayWord,
                        reachFt * mm, angleDegrees));
                    findings.Add("Its five pieces: " + string.Join("; ", Enumerable.Range(0, 5).Select(i => string.Format("{0} {1}, {2:0} mm",
                        names[i], five[i].Id, lineOf(five[i]).Length * mm)).ToArray()) + ".");
                    if (elbows.Count > 0)
                    {
                        var parts = elbows.Select(e => doc.GetElement(e.GetTypeId()) as FamilySymbol)
                            .Where(s => s != null).Select(s => "'" + s.FamilyName + ": " + s.Name + "'").Distinct().ToArray();
                        findings.Add(string.Format("Its four elbows: {0} - {1}, by {2}'s own rule.{3}",
                            string.Join(", ", elbows.Select(e => e.Id.ToString()).ToArray()), string.Join(", ", parts), typeName, partsSaid()));
                    }
                    else
                        findings.Add("NO ELBOW WAS MADE, as asked: the four corners are open. FIT_MEP_JOINTS on `elements` "
                            + "fits all four or none.");
                    findings.Add(string.Format("The run's start {0}, and its end {1}, as before.",
                        atStart.Count == 0 ? "is open" : "is joined to " + string.Join(", ", atStart),
                        atEnd.Count == 0 ? "is open" : "is joined to " + string.Join(", ", atEnd)));
                    if (insulationWas.Count + liningWas.Count > 0)
                    {
                        var what = new List<string>();
                        foreach (var cover in insulationWas) what.Add(string.Format("insulation '{0}' {1:0.#} mm", doc.GetElement(cover.Key).Name, cover.Value * mm));
                        foreach (var cover in liningWas) what.Add(string.Format("lining '{0}' {1:0.#} mm", doc.GetElement(cover.Key).Name, cover.Value * mm));
                        findings.Add(bare.Count == 0
                            ? string.Format("The run's {0} is on every piece and elbow.", string.Join(" and ", what))
                            : string.Format("The run has {0}. NOT ON ALL OF IT: {1}.", string.Join(" and ", what), string.Join("; ", bare)));
                    }
                    if (Math.Abs(along.Z) > 0.0005 && Math.Abs(along.Z) <= 0.5)
                        findings.Add(string.Format("The run {0} {1:0.##} % from its start, and every piece of it keeps that{2}.",
                            along.Z < 0 ? "falls" : "rises", 100.0 * Math.Abs(along.Z) / Math.Sqrt(1.0 - along.Z * along.Z),
                            wayWord == "UP" || wayWord == "DOWN" ? "; the legs are set out from the plumb line, so the elbows turn a little more or less than asked" : ""));
                    if (notCopied.Count > 0)
                        findings.Add("Not carried onto every new piece, because Revit would not take it there: " + string.Join(", ", notCopied) + ".");
                    if (noted.Count > 0)
                    {
                        var gone = noted.Where(id => doc.GetElement(id) == null).Select(id => id.ToString()).ToList();
                        var stay = five.FindIndex(e => e.Id == run.Id);
                        findings.Add(string.Format("{0} tag(s) or dimension(s) were on the run: {1}{2}.", noted.Count,
                            gone.Count == noted.Count ? "all of them are gone" : string.Format("{0} are there still, on {1}, which is now {2}",
                                noted.Count - gone.Count, run.Id, stay < 0 ? "one of the pieces" : names[stay]),
                            gone.Count > 0 && gone.Count < noted.Count ? "; gone: " + string.Join(", ", gone) : ""));
                    }
                }
            }
        }
        catch (Exception failure)
        {
            if (stopped) throw;
            stop = string.Format("Revit refused the offset of {0}: {1}. All of it was taken back, so nothing was changed.",
                run.Id, failure.Message.TrimEnd('.', ' '));
        }
        if (stop == "") attempt.Commit();
        else
        {
            attempt.RollBack();
            runs.Clear(); elements.Clear(); elbows.Clear(); findings.Clear();
        }
        }
    }
}

if (stop != "") refused.Add(stop);
}

foreach (var reason in refused) findings.Add(reason);
