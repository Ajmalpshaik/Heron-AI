// NOT STANDALONE. Assumes `doc`, `view3d`, `elements`, `direction`,
// `maxDistance` and `offsetAlongRay` are in scope; leaves `snapped`,
// `alreadyThere`, `noHit`, `notPointBased`, `notMoved`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). `maxDistance` and
// `offsetAlongRay` arrive in MILLIMETRES and are divided below.
//
// ===================================================================
// THE VIEW DECIDES WHAT THE RAY CAN SEE, AND THIS FRAGMENT MOVES THINGS.
// ===================================================================
//
// A ray only finds what is VISIBLE IN THE VIEW it is given - hidden categories,
// the section box, view filters and worksets all apply. Identical code found
// nothing in a view with walls hidden and found them in a view where they were
// visible.
//
// A view where the target is hidden ENTIRELY is the harmless case: every ray
// misses and nothing moves. The dangerous case is a PARTIALLY hidden model,
// where the ray passes through the real nearest surface and lands on whatever
// is visible behind it - and the elements are then moved there, confidently.
//
// This fragment cannot check that for the caller: "can this view see the thing
// we are snapping to" is not a question the API answers. Pass a view with full
// visibility. It is written in capitals because the failure is silent, plausible
// and moves real geometry.
//
// RAYS MUST SEE INTO LINKED MODELS. On a normal project the architecture - and
// therefore the ceilings and slabs almost everything snaps to - lives in a
// linked model. Without this flag every ray finds nothing and the fragment
// reads as broken when the model is simply arranged the usual way.
//
// NEVER `FindNearest` WHEN THE RAY STARTS INSIDE THE SOURCE ELEMENT. It returns
// the element's OWN face, every time, and a fragment built on it reports
// "nothing found" while sitting inside the answer. The pattern that works is
// find them all, drop the self-hits, then take the nearest of what is left.
//
// AN ELEMENT ALREADY ON ITS SURFACE STAYS THERE (version 2, row 5b-2337). Run
// twice, the ceiling is at distance 0 - or a hair behind the start, by rounding -
// and version 1 dropped it and went on to the next surface above. The ray now
// starts 1 mm behind the insertion point, so a surface at the point is met.
//
// BUT THE SURFACE IT STANDS ON IS AT 0 AS WELL. A terminal modelled at floor
// level and sent UP touches the floor's top face, and taking that for "already
// there" would stop it ever going up. So a surface at 0 counts only when what it
// belongs to is AHEAD: a second ray is sent the other way, and something met
// again back there is being left, not reached. A level, a grid, a reference plane
// and a mesh are not asked: at 0 they are passed over, as before. "At 0" allows
// for rounding, on both sides of it.
//
// A SURFACE WITH ONLY ONE FACE CANNOT BE TOLD. With nothing behind the point and
// nothing further ahead, being on it and leaving it look the same - a ceiling
// type with no thickness may be one. It is taken as reached, because the other
// guess moves the element past it, and `findings` names the element and says so.
//
// SNAPPED IS WHERE IT STANDS, NOT WHAT WAS ASKED (version 3, 2026-12-27, row
// 5b-2453). A desk that cannot leave its level was sent up to a ceiling: Revit
// took the move, moved nothing and threw nothing, and version 2 counted it. The
// rays are all cast first, the moves made together, the model regenerated, and
// each insertion point read again - within 1 mm of where it was sent, or it is in
// `notMoved` with where it stands and why, if Revit says why. When not one of
// them moved at all, the whole step is rolled back and nothing is kept. A pinned
// element is not tried: Revit refuses it only at the end, with all the others.
//
// THE ELEMENT LANDS BY ITS INSERTION POINT, not by its top face. A family whose
// insertion point is its centre will look half-buried in the slab it just
// snapped to. That is what `offsetAlongRay` is for - negative pulls it back
// along the ray. Check ONE element by eye before running a batch.

// MILLIMETRES IN, FEET INSIDE (D-71). Every length a caller types is
// millimetres. The add-in converts an XYZ at the boundary and cannot convert a
// bare double - nothing in a contract says which doubles are lengths - so the
// conversion belongs here, once, before the value is used for anything.
const double MillimetresPerFoot = 304.8;
maxDistance = maxDistance / MillimetresPerFoot;
offsetAlongRay = offsetAlongRay / MillimetresPerFoot;

var snapped = 0;
var alreadyThere = new List<ElementId>();
var noHit = new List<ElementId>();
var notPointBased = new List<ElementId>();
var oneFace = new List<ElementId>();
var findings = new List<string>();

var notMoved = new List<ElementId>();
// Where each one is to go, worked out before anything moves.
var plan = new List<Tuple<Element, XYZ, XYZ>>();

var unit = direction.Normalize();

var intersector = new ReferenceIntersector(view3d);
intersector.FindReferencesInRevitLinks = true;

// How far either side of the insertion point still counts as being on it.
var touch = 1.0 / MillimetresPerFoot;

// And how much of a distance is only rounding, in feet.
const double OnIt = 1e-6;

// The same thing met twice - in a link, the same element of the same placement.
Func<Reference, Reference, bool> sameThing = (one, other) =>
    one.ElementId == other.ElementId && one.LinkedElementId == other.LinkedElementId;

// Where what this reference belongs to is, from a point on it: 1 is ahead, so it
// is reached; -1 is behind, so it is being left; 0 has one face and cannot be told.
Func<XYZ, Reference, IList<ReferenceWithContext>, int> sideOf = (point, met, ahead) =>
{
    if (met.ElementReferenceType != ElementReferenceType.REFERENCE_TYPE_SURFACE) return -1;
    var owner = doc.GetElement(met.ElementId);
    if (owner is DatumPlane) return -1;
    var link = owner as RevitLinkInstance;
    if (link != null)
    {
        var linked = link.GetLinkDocument();
        var inLink = linked == null ? null : linked.GetElement(met.LinkedElementId);
        if (inLink == null || inLink is DatumPlane) return -1;
    }
    var behindIt = intersector.Find(point.Add(unit.Multiply(touch)), unit.Negate());
    foreach (var back in behindIt ?? new List<ReferenceWithContext>())
    {
        var behind = back.GetReference();
        if (behind != null && sameThing(behind, met) && back.Proximity - touch > touch) return -1;
    }
    foreach (var on in ahead)
    {
        var further = on.GetReference();
        if (further != null && sameThing(further, met) && on.Proximity - touch > touch) return 1;
    }
    return 0;
};

foreach (var element in elements)
{
    // Only a point-based element can be "moved onto" a surface. A duct has a
    // curve, and moving it to a single point is not the job this fragment does.
    var placed = element.Location as LocationPoint;
    if (placed == null)
    {
        notPointBased.Add(element.Id);
        continue;
    }

    var from = placed.Point;

    // From 1 mm behind, so a surface at the point itself is met. Every distance
    // below is still measured from the insertion point.
    var hits = intersector.Find(from.Subtract(unit.Multiply(touch)), unit);
    if (hits == null || hits.Count == 0)
    {
        noHit.Add(element.Id);
        continue;
    }

    // Drop the self-hits and keep the nearest of the rest. Both halves matter:
    // without the drop, every element snaps to itself and moves nothing.
    var best = 0.0;
    var bestSide = 1;
    var found = false;
    foreach (var hit in hits)
    {
        var reference = hit.GetReference();
        if (reference == null) continue;
        if (reference.ElementId == element.Id) continue;

        var away = hit.Proximity - touch;
        if (away > maxDistance) continue;
        // At the point, or up to 1 mm behind it: reached, or being left?
        var side = 1;
        if (away <= OnIt)
        {
            side = sideOf(from, reference, hits);
            if (side < 0) continue;
        }
        if (!found || away < best) { best = away; bestSide = side; found = true; }
    }

    if (!found)
    {
        noHit.Add(element.Id);
        continue;
    }

    if (bestSide == 0) oneFace.Add(element.Id);

    var travel = best + offsetAlongRay;

    // Nothing to move, and a move of zero is not a move.
    if (Math.Abs(travel) < OnIt)
    {
        alreadyThere.Add(element.Id);
        continue;
    }

    plan.Add(Tuple.Create(element, from, from.Add(unit.Multiply(travel))));
}

Func<XYZ, string> at = point => string.Join(", ", new[] { point.X, point.Y, point.Z }.Select(one =>
    Math.Round(one * MillimetresPerFoot, 1).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)).ToArray());

// Why Revit held it, from what the element itself says - or nothing, never a guess.
Func<Element, string> heldBy = element =>
{
    try
    {
        if (element.GroupId != null && !element.GroupId.Equals(ElementId.InvalidElementId))
            return "it is in a group (id " + element.GroupId + "), and Revit does not move one member of a group on its own";
        if (element.Pinned) return "it is pinned";
        var height = element.get_Parameter(BuiltInParameter.INSTANCE_ELEVATION_PARAM);
        if (Math.Abs(unit.Z) > 0.5 && height != null && height.IsReadOnly)
            return "its Elevation from Level is read-only - this family stays on its level";
    }
    catch (Exception) { }
    return "";
};

var held = new List<string>();
if (plan.Count > 0)
{
    using (var attempt = new SubTransaction(doc))
    {
        attempt.Start();
        var refusedBecause = new Dictionary<ElementId, string>();
        foreach (var step in plan)
        {
            var pinned = false;
            try { pinned = step.Item1.Pinned; } catch (Exception) { }
            if (pinned) continue;
            try { ElementTransformUtils.MoveElement(doc, step.Item1.Id, step.Item3 - step.Item2); }
            catch (Exception failure)
            {
                refusedBecause[step.Item1.Id] = "Revit refused it - " + string.Join(" ", (failure.Message ?? "").Split(
                    new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Take(1).ToArray()).Trim().TrimEnd('.');
            }
        }

        // Positions do not update until the document regenerates.
        doc.Regenerate();

        var shiftedAny = false;
        foreach (var step in plan)
        {
            var placed = step.Item1.Location as LocationPoint;
            var now = placed == null ? null : placed.Point;
            if (now == null || now.DistanceTo(step.Item2) > OnIt) shiftedAny = true;
            if (now != null && now.DistanceTo(step.Item3) < touch) { snapped++; continue; }
            notMoved.Add(step.Item1.Id);
            string why;
            if (!refusedBecause.TryGetValue(step.Item1.Id, out why)) why = heldBy(step.Item1);
            held.Add(string.Format("id {0} was sent to {1} and {2}{3}", step.Item1.Id, at(step.Item3),
                now == null ? "its place could not be read back" : (now.DistanceTo(step.Item2) <= OnIt
                    ? "did not move - it stands at " : "went only part of the way - it stands at ") + at(now),
                why.Length == 0 ? "" : ": " + why));
        }

        if (shiftedAny) attempt.Commit();
        else attempt.RollBack();
        if (!shiftedAny) held.Add("Nothing moved, so nothing was kept - the model is as it was");
    }
}
if (notMoved.Count > 0)
    findings.Add(string.Format("{0} moved the whole way, {1} did NOT reach what the ray met. {2}{3}", snapped, notMoved.Count,
        string.Join(". ", held.Take(10).ToArray()), held.Count > 10 ? ". The rest are in notMoved" : ""));

// VERSION 4 (row 5b-2818): a ray that met nothing is said, with what a ray cannot see.
// VERSION 5: when that is all there was, it is the refusal, and is not said twice.
var refused = "";
if (noHit.Count > 0)
{
    var metNothing = string.Format("{0} element(s) met no surface in the view '{1}' within {2} mm along {3}, so they were left "
        + "where they stand: {4}{5}. A ray meets only what that view shows: a category hidden in it, or anything outside "
        + "its section box, is not met. Show it there, or give a 3D view that does, or a longer maxDistance",
        noHit.Count, view3d.Name,
        Math.Round(maxDistance * MillimetresPerFoot).ToString(System.Globalization.CultureInfo.InvariantCulture),
        string.Join(", ", new[] { unit.X, unit.Y, unit.Z }.Select(one =>
            one.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)).ToArray()),
        string.Join(", ", noHit.Take(20).Select(id => id.ToString()).ToArray()),
        noHit.Count > 20 ? " and " + (noHit.Count - 20) + " more" : "");
    if (plan.Count == 0 && alreadyThere.Count == 0) refused = metNothing + ". Nothing was moved";
    else findings.Add(metNothing);
}

if (oneFace.Count > 0)
{
    findings.Add(string.Format("{0} element(s) stand on a surface that gives only one face, so whether they "
        + "had reached it or were leaving it cannot be told: {1}. It was taken as reached. If they were "
        + "to go AWAY from it, move them clear of it first and run this again",
        oneFace.Count, string.Join(", ", oneFace.Select(id => id.ToString()).ToArray())));
}
