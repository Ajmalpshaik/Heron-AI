// NOT STANDALONE. Assumes `doc`, `elements`, `target` and `arrange` are in
// scope; leaves `moved`, `notMovable`, `modelElements`, `refused` and `findings`.
//
// VERSION 4 (2026-12-03) - A MODEL ELEMENT IS REFUSED, NAMING MOVE_ELEMENTS
// (row 5b-2026, the owner's answer on issue #917). On Revit 2024, 2026-11-24,
// sixty-one pieces of furniture handed in with a target answered "moved 61",
// each by its location point - this card's name and purpose say annotation. A
// model element - in a model category and not drawn in one view - handed in
// with annotation now refuses the WHOLE call before anything moves, with its
// id in `modelElements` and MOVE_ELEMENTS named, the same shape as
// MOVE_ELEMENTS' own refusal of a mistyped id. A detail item (a model category
// drawn in one view) is still moved here. One tool for each job.
//
// LINED UP OR SPREAD OUT, TOO (version 2, 2026-10-13, the gap fill). `arrange`
// EMPTY or "point" moves each one to `target`, as version 1 did. Otherwise:
//   "align left", "align right", "align top", "align bottom" - each moved
//   across or up its view until it lines up with the outermost one;
//   "align centre" or "align middle" - lined up on the average, across or up
//   (centre across, middle up);
//   "spread across", "spread down" - spaced evenly between the outermost two.
// Across and up are the annotation's own view's directions, not the model's.
// A tag is placed by its head, a dimension by the middle of its line, a text
// note by its text position (version 3), anything else by its location point;
// `target` is not used.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). The target is internal FEET.
//
// EVERY OTHER TAG FRAGMENT HERE DECIDES THE POSITION ITSELF - arrange, stack,
// centre, park at the edges. Not one takes a position, which is why "move this
// tag" had no route at all.
//
// A TAG MOVES BY ITS HEAD. IndependentTag.TagHeadPosition is the head; moving
// the ELEMENT drags the whole tag including its leader anchor, which is a
// different result from the one somebody asking means.
//
// THE LEADER IS LEFT ALONE. What the tag points at does not change - only where
// its head sits. Re-anchoring while moving would quietly re-tag things.

var moved = new List<ElementId>();
var notMovable = new List<ElementId>();
var findings = new List<string>();
// VERSION 4 (row 5b-2026): what was handed in that is a model element - a
// model category, not drawn in one view. Any one refuses the whole call.
var modelElements = new List<ElementId>();
if (elements != null)
{
    foreach (var element in elements)
    {
        if (element == null || element.Category == null || element.ViewSpecific) continue;
        if (element.Category.CategoryType == CategoryType.Model) modelElements.Add(element.Id);
    }
}

var how = (arrange ?? "").Trim().ToLowerInvariant();
var arranging = how != "" && how != "point";
var known = new[] { "align left", "align right", "align top", "align bottom", "align centre", "align center", "align middle", "spread across", "spread down" };

// Where an annotation sits, and how to put it somewhere else.
Func<Element, XYZ> placeOf = element =>
{
    var tag = element as IndependentTag;
    if (tag != null) { try { return tag.TagHeadPosition; } catch (Exception) { return null; } }
    var dimension = element as Dimension;
    if (dimension != null) { try { return dimension.Origin; } catch { return null; } }
    // VERSION 3: A TEXT NOTE BY ITS OWN POSITION. A text note has no tag head
    // and no location point, so version 2 answered notMovable for every one,
    // while its purpose promised to move them (row 5b-1115). TextNote.Coord is
    // where its text sits; the note is then moved like any other annotation.
    var note = element as TextNote;
    if (note != null) { try { return note.Coord; } catch { return null; } }
    var spot = element.Location as LocationPoint;
    return spot != null ? spot.Point : null;
};
var byHead = 0;
var byLocation = 0;

// VERSION 5 (2026-12-28, row 5b-2459) - COUNTED WHERE IT STANDS. Version 4 counted
// a tag or a note as moved when Revit took the call. Now each is read after one
// regeneration and is in `moved` only within 1 mm of where it was sent; the others
// are in `notMovable`, and `findings` says why, each by its id. Where nothing left
// its place the step is rolled back.
var sent = new List<Tuple<Element, XYZ, XYZ>>();
var refusedBecause = new Dictionary<ElementId, string>();
var why = new List<string>();
// Why nothing at all was moved, so the answer reads as a refusal; null otherwise.
string refused = null;
var keptAny = false;
Action<Element> noPlace = element =>
{
    notMovable.Add(element.Id);
    why.Add("id " + element.Id + " has no position of its own to move");
};
Action<Element, XYZ> putAt = (element, to) =>
{
    var from = placeOf(element);
    if (from == null) { noPlace(element); return; }
    sent.Add(Tuple.Create(element, from, to));
    // Revit refuses a pinned one only at the end, and takes every other move back
    // with it - so it is never tried.
    var pinned = false;
    try { pinned = element.Pinned; } catch (Exception) { }
    if (pinned) { refusedBecause[element.Id] = "it is pinned, so it was not tried"; return; }
    var tag = element as IndependentTag;
    try
    {
        if (tag != null) tag.TagHeadPosition = to;
        else if (!(to - from).IsZeroLength()) ElementTransformUtils.MoveElement(doc, element.Id, to - from);
    }
    catch (Exception failure)
    {
        refusedBecause[element.Id] = "Revit refused it - " + string.Join(" ", (failure.Message ?? "").Split(
            new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Take(1).ToArray()).Trim().TrimEnd('.');
    }
};
// Read back, sorted into `moved` and `notMovable`, and kept or put back. `gapOf`
// says how far a place is from the one asked for.
Action<SubTransaction, Func<Element, XYZ, XYZ, double>> settle = (attempt, gapOf) =>
{
    doc.Regenerate();
    var shiftedAny = false;
    foreach (var one in sent)
    {
        var element = one.Item1;
        var now = placeOf(element);
        if (now == null || now.DistanceTo(one.Item2) > 1e-6) shiftedAny = true;
        var gap = now == null ? double.MaxValue : gapOf(element, now, one.Item3);
        if (gap < 1.0 / 304.8)
        {
            moved.Add(element.Id);
            if (element is IndependentTag) byHead++; else byLocation++;
            continue;
        }
        notMovable.Add(element.Id);
        string said;
        if (!refusedBecause.TryGetValue(element.Id, out said))
            said = element is Dimension ? "a dimension moves only square to its own line" : "";
        why.Add("id " + element.Id + (now == null ? " could not be read back"
            : (now.DistanceTo(one.Item2) <= 1e-6 ? " did not move" : " went only part of the way") + ", "
                + Math.Round(gap * 304.8, 1).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)
                + " mm short of its place") + (said == "" ? "" : ": " + said));
    }
    if (shiftedAny) { attempt.Commit(); keptAny = true; }
    else attempt.RollBack();
    if (!shiftedAny && notMovable.Count > 0) why.Add("nothing moved, so nothing was kept");
};

if (elements == null || elements.Count == 0)
{
    findings.Add("No annotation was given, so there is nothing to move");
}
else if (modelElements.Count > 0)
{
    // VERSION 4 (row 5b-2026): refused before anything moves.
    var named = modelElements.Take(10).Select(id => id.ToString()).ToArray();
    findings.Add(string.Format("{0} of the {1} element(s) handed in are model elements, not annotation (id {2}{3}). "
        + "This moves tags, dimensions and text notes; MOVE_ELEMENTS moves a model element - by a distance, or "
        + "to a point. NOTHING WAS MOVED", modelElements.Count, elements.Count, string.Join(", ", named),
        modelElements.Count > named.Length ? ", ..." : ""));
}
else if (arranging && !known.Contains(how))
{
    findings.Add("\"" + arrange + "\" is not point, align left, align right, align top, align bottom, align centre, "
        + "align middle, spread across or spread down. NOTHING WAS MOVED");
}
else if (!arranging && target == null)
{
    findings.Add("No target point was given");
}
else if (!arranging)
{
    using (var attempt = new SubTransaction(doc))
    {
        attempt.Start();
        foreach (var element in elements)
            if (element != null) putAt(element, target);
        // ON THE DRAWING: an annotation lies in its own view's plane, so how far the
        // point lies in front of or behind that plane is not a miss.
        settle(attempt, (element, now, to) =>
        {
            var apart = to - now;
            var on = doc.GetElement(element.OwnerViewId) as View;
            return on == null ? apart.GetLength()
                : (apart - on.ViewDirection * apart.DotProduct(on.ViewDirection)).GetLength();
        });
    }
    findings.Add(string.Format(
        "{0} moved, read back at the point - {1} by its tag head, {2} by its location point or text position - and {3} "
        + "not. What each tag POINTS AT is unchanged",
        moved.Count, byHead, byLocation, notMovable.Count));
}
else
{
    // Across and up are the first annotation's own view's.
    var placed = new List<Tuple<Element, XYZ>>();
    foreach (var element in elements)
    {
        if (element == null) continue;
        var at = placeOf(element);
        if (at == null) noPlace(element); else placed.Add(Tuple.Create(element, at));
    }
    View owner = placed.Count > 0 ? doc.GetElement(placed[0].Item1.OwnerViewId) as View : null;
    var across = owner != null ? owner.RightDirection : XYZ.BasisX;
    var up = owner != null ? owner.UpDirection : XYZ.BasisY;
    var vertical = how == "align top" || how == "align bottom" || how == "align middle" || how == "spread down";
    var axis = vertical ? up : across;
    if (placed.Count < 2) findings.Add("Lining up or spreading out needs two annotations or more with a position. NOTHING WAS MOVED");
    else using (var attempt = new SubTransaction(doc))
    {
        attempt.Start();
        var along = placed.Select(p => p.Item2.DotProduct(axis)).ToList();
        if (how.StartsWith("spread"))
        {
            var order = placed.OrderBy(p => p.Item2.DotProduct(axis)).ToList();
            var first = along.Min();
            var step = (along.Max() - first) / (order.Count - 1);
            for (var i = 0; i < order.Count; i++)
                putAt(order[i].Item1, order[i].Item2 + axis * (first + step * i - order[i].Item2.DotProduct(axis)));
        }
        else
        {
            var line = how == "align left" || how == "align bottom" ? along.Min()
                : how == "align right" || how == "align top" ? along.Max() : along.Average();
            foreach (var p in placed) putAt(p.Item1, p.Item2 + axis * (line - p.Item2.DotProduct(axis)));
        }
        // READ BACK: each one's place along the axis, against where it was sent.
        settle(attempt, (element, now, to) => Math.Abs((to - now).DotProduct(axis)));
        findings.Add(string.Format("{0} {1}, read back - {2} by its tag head, {3} by its location or dimension line - and {4} "
            + "not. What each tag POINTS AT is unchanged", moved.Count,
            how.StartsWith("spread") ? "spread evenly (" + how + ")" : "lined up (" + how + ")", byHead, byLocation, notMovable.Count));
    }
}
if (why.Count > 0)
    findings.Add("NOT where it was sent: " + string.Join("; ", why.Take(10)) + (why.Count > 10 ? "; and " + (why.Count - 10) + " more" : ""));
if (elements != null && elements.Count > 0 && moved.Count == 0 && !keptAny && findings.Count > 0)
    refused = findings[findings.Count - 1] + ".";
