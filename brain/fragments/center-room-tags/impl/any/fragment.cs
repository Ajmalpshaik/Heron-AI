// NOT STANDALONE. Assumes `doc` and `elements` are in scope, and leaves
// `centred`, `landedAt`, `interiorPointUsed`, `orphanTags`, `notRoomTags`,
// `refused`, `findings` and `alreadyInTheMiddle` (version 4) behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). One plan of tags, one undo.
//
// FOUR WAYS TO FIND "THE MIDDLE", IN THIS ORDER, AND THE ORDER IS THE POINT.
//
//   1  the area-weighted centroid of the room's own boundary
//   2  a sampled point that is genuinely INSIDE, when 1 falls outside
//   3  the centre of the bounding box, when the boundary cannot be read
//   4  the room's own location point, when nothing else survives
//
// Step 2 is the one that earns its place. On an L-shaped or U-shaped room the
// true centroid lands in the corridor or in the next tenancy, and a tag there
// reads as belonging to a room it is not in - a worse fault than the untidy
// tag it replaced, and a quiet one, because the tag still shows the right
// name.
//
// AND THE SAMPLING CAN MISS (version 2, 2026-12-21): a corridor narrower than the
// grid's step holds no sample. The room's own placed point - inside it by
// definition - is taken then, and with none of those either the tag is refused
// where it stands, never sent to a centroid known to be outside.
//
// THE BOX CENTRE IS NOT A SUBSTITUTE FOR THE CENTROID.
//
// They agree on a rectangle and disagree on everything else, and the
// disagreement points at doorways. The box is kept only for a room whose
// boundary cannot be read at all.
//
// A LINKED ROOM IS IN THE LINK'S COORDINATES.
//
// On an MEP job the rooms usually live in the architect's link. Its centre
// comes back in that model's coordinate system and has to be pushed through
// the link's transform before it means anything here. Skipping that does not
// look like a small error - it puts the tag at the far end of the site.
//
// THE HEAD IS WHAT MOVES. Setting the tag's Location does nothing useful on a
// room tag. The head position is the property Revit draws from, and it is read
// back afterwards so the report says where the tag IS, not where it was sent.

int centred = 0;
var landedAt = new Dictionary<ElementId, XYZ>();
var interiorPointUsed = new List<ElementId>();
var orphanTags = new List<ElementId>();
var notRoomTags = new List<ElementId>();
var refused = new List<ElementId>();

// VERSION 3 (2026-12-28, rows 5b-2459 and 5b-2509): WHY each refused tag was
// refused, in `findings`; and a tag counts where it is read back standing at the
// middle, after a regeneration - version 2 counted one it could read at all.
var findings = new List<string>();

// VERSION 4 (2026-12-28, rows 5b-3053 and 5b-2410): A TAG THAT STOOD THERE ALREADY IS
// NOT CENTRED AGAIN. Version 3 sent all four of four tags that were at the middle, and
// said "centred 4" and KEPT. One within 1 mm of the middle, on the paper of its own
// view, is left alone and named here - pinned or not, nothing is owed to it. And every
// refused tag has its reason: they are told by reason with a count, where version 3
// gave the first ten and "and 121 more".
var alreadyInTheMiddle = new List<ElementId>();

// WHAT IS WORKED WITH STAYS IN THIS BLOCK. At the top of the script it was printed in
// the answer, every reason a second time.
{
var why = new List<Tuple<string, string>>();            // the reason, and the tag it is about
var toSend = new List<Tuple<RoomTag, XYZ, bool>>();     // where its head is to go, and was that point sampled
Action<ElementId, string, string> refuseWith = (id, said, more) =>
{
    refused.Add(id);
    why.Add(Tuple.Create(said, id + (more.Length > 0 ? " (" + more + ")" : "")));
};
Action<ElementId, string> refuse = (id, said) => refuseWith(id, said, "");

// How far apart two places are in mm, on the paper of the tag's own view.
Func<RoomTag, XYZ, XYZ, double> apart = (tag, one, other) =>
{
    var its = doc.GetElement(tag.OwnerViewId) as View;
    var gap = one - other;
    return 304.8 * (its == null ? gap.GetLength()
        : Math.Sqrt(Math.Pow(gap.DotProduct(its.RightDirection), 2) + Math.Pow(gap.DotProduct(its.UpDirection), 2)));
};

var boundaryOptions = new SpatialElementBoundaryOptions();

// The area-weighted centroid of one closed loop of points, by the standard
// polygon formula. A degenerate loop - a slither with no area - returns null
// rather than a division by zero, and the caller falls through to the box.
Func<IList<XYZ>, XYZ> centroidOf = points =>
{
    if (points == null || points.Count < 3) return null;
    double twiceArea = 0, cx = 0, cy = 0;
    for (int i = 0; i < points.Count; i++)
    {
        var a = points[i];
        var b = points[(i + 1) % points.Count];
        double cross = a.X * b.Y - b.X * a.Y;
        twiceArea += cross;
        cx += (a.X + b.X) * cross;
        cy += (a.Y + b.Y) * cross;
    }
    if (Math.Abs(twiceArea) < 1e-9) return null;
    return new XYZ(cx / (3.0 * twiceArea), cy / (3.0 * twiceArea), points[0].Z);
};

foreach (var element in elements)
{
    var tag = element as RoomTag;
    if (tag == null)
    {
        if (element != null) notRoomTags.Add(element.Id);
        continue;
    }

    // The room, and the transform that puts it in THIS model's coordinates.
    // A local room needs the identity transform; a linked one needs its
    // link's, and a link that cannot be resolved is refused rather than
    // guessed at.
    Room room = null;
    Transform toHost = Transform.Identity;

    try { room = tag.Room; } catch { }

    if (room == null)
    {
        LinkElementId taggedId = null;
        try { taggedId = tag.TaggedRoomId; } catch { }

        if (taggedId != null && taggedId.LinkInstanceId != ElementId.InvalidElementId)
        {
            RevitLinkInstance link = null;
            try { link = doc.GetElement(taggedId.LinkInstanceId) as RevitLinkInstance; } catch { }
            if (link == null) { refuse(tag.Id, "its room is in a link that is no longer in this model"); continue; }

            Document linkedDocument = null;
            try { linkedDocument = link.GetLinkDocument(); } catch { }
            if (linkedDocument == null) { refuse(tag.Id, "its room is in link '" + link.Name + "', which is not loaded"); continue; }

            try { room = linkedDocument.GetElement(taggedId.LinkedElementId) as Room; } catch { }
            try { toHost = link.GetTotalTransform(); } catch { toHost = Transform.Identity; }
        }
    }

    if (room == null) { orphanTags.Add(tag.Id); continue; }

    // An unplaced room has no area and nowhere to be centred on. Not a
    // failure of this fragment, and reported as its own state.
    double area = 0;
    try { area = room.Area; } catch { }
    if (area <= 0) { orphanTags.Add(tag.Id); continue; }

    // ---- 1. the boundary centroid ----
    XYZ target = null;
    bool sampled = false;
    IList<XYZ> outline = null;

    try
    {
        var loops = room.GetBoundarySegments(boundaryOptions);
        if (loops != null && loops.Count > 0)
        {
            var points = new List<XYZ>();
            foreach (var segment in loops[0])
            {
                Curve curve = null;
                try { curve = segment.GetCurve(); } catch { }
                if (curve == null) continue;
                // Tessellated, so an arc wall contributes its shape rather
                // than a chord - a curved room's centroid is otherwise pulled
                // towards the straight line across it.
                var pieces = curve.Tessellate();
                if (pieces == null) continue;
                for (int i = 0; i < pieces.Count - 1; i++) points.Add(pieces[i]);
            }
            if (points.Count >= 3) { outline = points; target = centroidOf(points); }
        }
    }
    catch { }

    // ---- 2. inside, or find one that is ----
    if (target != null)
    {
        bool inside = false;
        try { inside = room.IsPointInRoom(target); } catch { }

        if (!inside && outline != null)
        {
            // Sample across the loop's own extent and keep the inside point
            // nearest the centroid: nearest keeps the tag where the eye
            // expects it on a room that is only slightly concave, and any
            // inside point beats a point in the corridor.
            double minX = outline.Min(p => p.X), maxX = outline.Max(p => p.X);
            double minY = outline.Min(p => p.Y), maxY = outline.Max(p => p.Y);
            XYZ best = null;
            double bestDistance = double.MaxValue;
            const int steps = 12;

            for (int ix = 1; ix < steps; ix++)
            {
                for (int iy = 1; iy < steps; iy++)
                {
                    var candidate = new XYZ(
                        minX + (maxX - minX) * ix / steps,
                        minY + (maxY - minY) * iy / steps,
                        target.Z);
                    bool ok = false;
                    try { ok = room.IsPointInRoom(candidate); } catch { }
                    if (!ok) continue;
                    double distance = candidate.DistanceTo(target);
                    if (distance < bestDistance) { bestDistance = distance; best = candidate; }
                }
            }

            if (best == null)
            {
                try
                {
                    var placed = room.Location as LocationPoint;
                    if (placed != null && placed.Point != null) best = placed.Point;
                }
                catch { }
            }

            if (best == null) { refuse(tag.Id, "no point inside its room could be found, and the middle falls outside it"); continue; }
            target = best;
            sampled = true;
        }
    }

    // ---- 3. the bounding box, only if the boundary was unreadable ----
    if (target == null)
    {
        try
        {
            var box = room.get_BoundingBox(null);
            if (box != null) target = (box.Min + box.Max) / 2.0;
        }
        catch { }
    }

    // ---- 4. the room's own point ----
    if (target == null)
    {
        try
        {
            var point = room.Location as LocationPoint;
            if (point != null) target = point.Point;
        }
        catch { }
    }

    if (target == null) { refuse(tag.Id, "its room gives no boundary, no box and no point to find a middle from"); continue; }

    XYZ inHostCoordinates;
    try { inHostCoordinates = toHost.OfPoint(target); }
    catch { refuse(tag.Id, "the middle of its linked room could not be brought into this model"); continue; }

    // The tag keeps its own height. A room tag is annotation in a plan, and
    // its Z belongs to the view it is drawn in, not to the room.
    XYZ head = null;
    try { head = tag.TagHeadPosition; } catch { }
    double z = head != null ? head.Z : inHostCoordinates.Z;
    var middle = new XYZ(inHostCoordinates.X, inHostCoordinates.Y, z);

    // VERSION 4: there already. Asked before the pin, which is no fault in a tag that
    // need not move. A head that cannot be read is never called there.
    if (head != null && apart(tag, head, middle) <= 1.0)
    {
        alreadyInTheMiddle.Add(tag.Id);
        if (sampled) interiorPointUsed.Add(tag.Id);
        continue;
    }

    // A pinned tag is not tried: Revit takes the move and refuses it at the end,
    // with every other tag's move.
    if (tag.Pinned) { refuse(tag.Id, "it is pinned - unpin it first"); continue; }
    toSend.Add(Tuple.Create(tag, middle, sampled));
}

if (toSend.Count > 0)
{
    using (var attempt = new SubTransaction(doc))
    {
        attempt.Start();
        var sent = new List<Tuple<RoomTag, XYZ, bool>>();
        foreach (var one in toSend)
        {
            try { one.Item1.TagHeadPosition = one.Item2; sent.Add(one); }
            catch (Exception failure)
            {
                refuse(one.Item1.Id, "Revit would not move it: " + (failure.Message ?? "").Split('\n')[0].Trim().TrimEnd('.'));
            }
        }
        doc.Regenerate();

        // Where it actually IS, read back, never where it was sent - and held
        // against where it was sent, on the paper of its own view.
        foreach (var one in sent)
        {
            var tag = one.Item1;
            XYZ now = null;
            try { now = tag.TagHeadPosition; } catch { }
            if (now == null) { refuse(tag.Id, "where it stands could not be read back"); continue; }

            var miss = apart(tag, now, one.Item2);
            if (miss > 1.0)
            {
                refuseWith(tag.Id, "Revit took the move and did not leave it at the middle of its room",
                    "it stands " + Math.Round(miss).ToString("0") + " mm from it");
                continue;
            }
            landedAt[tag.Id] = now;
            centred++;
            if (one.Item3) interiorPointUsed.Add(tag.Id);
        }
        if (centred > 0) attempt.Commit();
        else attempt.RollBack();
    }
}

// ONE LINE A REASON, with how many it holds: no refused tag is left without one.
foreach (var reason in why.GroupBy(each => each.Item1).OrderByDescending(each => each.Count()))
    findings.Add(reason.Count() + " tag(s) NOT centred - " + reason.Key + ": id "
        + string.Join(", ", reason.Take(10).Select(each => each.Item2))
        + (reason.Count() > 10 ? " and " + (reason.Count() - 10) + " more for this reason" : ""));
}

if (alreadyInTheMiddle.Count > 0)
    findings.Add(alreadyInTheMiddle.Count + " tag(s) already stood in the middle of their rooms, within 1 mm, and were "
        + "left alone. They are not counted as centred");
