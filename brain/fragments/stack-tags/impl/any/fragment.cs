// NOT STANDALONE. Assumes `doc`, `view`, `elements`, `stackAt`, `gapMm`,
// `layout` and `marginMm` are in scope, and leaves `stacked`, `noHead`,
// `notTags`, `refused`, `overlapping`, `problem`, `perSide`, `usedTagExtent`
// and `findings` behind.
//
// VERSION 4 (2026-12-28, rows 5b-2883 and 5b-2509) - THE WORKING STAYS INSIDE. The
// answer printed `gap`, in feet, beside `gapMm` in millimetres (Revit 2024). And a tag
// that could not be moved was an id in `refused` with no reason: each now has one.
// Where the tags go is unchanged.
//
// VERSION 3 (2026-12-28, row 5b-2702) - THE GAP IS FROM HEAD TO HEAD, AND TAGS
// THAT TOUCH ARE SAID. 5 mm on four wall tags about 6.5 mm high, Revit 2024,
// answered "stacked 5" over tags lying on each other. What the number does is
// unchanged. After the move the tags' boxes are read, without their leaders,
// and when two in a column touch or overlap they are in `overlapping` and the
// smallest gap that clears them is given. `gapMm` LEFT OUT is that gap: worked
// out before anything moves, for both layouts, the same for both columns. A
// refusal of the whole call is in `problem` as well as in `findings`.
// THE MOVE IS REGENERATED BEFORE THE BOXES ARE READ. The first writing of this
// version did not: on Revit 2024 the tags moved, read back where they were sent,
// but the view went on showing them at the old place. A trial that is rolled
// back over a move not yet regenerated leaves the drawing stale.
//
// VERSION 2 (2026-11-01) - ARRANGE_TAGS_TO_VIEW_EDGES MERGED IN, on the
// owner's instruction ("make sure there is no duplicate tools"). Both gather
// tags into tidy columns, each still leadered to its own element. `layout`
// `edges` parks them in TWO columns just outside the left and right edges of
// the view - the "I cannot read the drawing for tags" fix - where `point`, the
// default, stacks one column at `stackAt` as version 1 did. What that card
// had that this lacked:
//
//   EACH TAG GOES TO THE SIDE ITS OWN ELEMENT IS ON. One edge for everything
//   doubles the leader lengths and drags every leader across the drawing.
//   Which half of the view the element sits in decides - its element's
//   middle, the tag's head when the element cannot be found.
//
//   THE ORDER DOWN EACH COLUMN FOLLOWS THE ELEMENTS UP THE VIEW, highest
//   first, so the leaders fan out without crossing - this card's own rule.
//
//   THE MARGIN, LIKE THE GAP, IS PAPER MILLIMETRES, multiplied by the view
//   scale: a model-distance margin puts the tags off the paper at 1:200 and
//   inside the building at 1:20. `marginMm` must be given for `edges`.
//
//   THE CROP IS THE EDGE WHEN THERE IS ONE. An uncropped view has no edges to
//   park against, so the extent of the tags' own heads stands in and the
//   columns sit outside it - and `usedTagExtent` says so, because the result
//   looks different and nothing else would explain why. `perSide` says how
//   many went left and right.
//
//   A STACK POINT LEFT OUT reads 0,0,0 - the project origin, never a place a
//   column of tags belongs - so on the `point` road it is refused, in
//   `findings`, rather than every tag being sent there.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// NEAREST ELEMENT FIRST, OR THE LEADERS CROSS.
//
// Sorting by whatever order the set arrived in produces a stack whose leaders
// weave through each other - the same tags, the same places, and a drawing
// that looks like the tool is broken. Sorted by where each tag's own element
// sits along the stack axis, the leaders fan out cleanly.
//
// THE GAP IS PAPER MILLIMETRES AND MUST BE SCALED.
//
// 5 mm from head to head is 500 model mm at 1:100 and 250 at 1:50. Every clearance
// in tag work is a paper number, and using it as a model distance is the
// commonest mistake in the subject: the stack comes out unreadable or off the
// sheet.
//
// TAG CLASSES SHARE NO BASE THAT CARRIES A HEAD POSITION.
//
// An independent tag and a room, space or area tag each declare their own.
// Casting to the independent kind silently skips every room tag in the set -
// so both are handled explicitly, which the compiler can check and a reflected
// property name cannot.

int stacked = 0;
var noHead = new List<ElementId>();
var notTags = new List<ElementId>();
var refused = new List<ElementId>();
var overlapping = new List<ElementId>();
var problem = "";
var perSide = new Dictionary<string, int>();
var usedTagExtent = false;
var findings = new List<string>();

// VERSION 4: everything from here is working, and stays in these braces. A value left
// at the top is printed in the answer, and the working gap is in feet.
{
const double MmToFeet = 1.0 / 304.8;
var whyNot = new List<string>();   // VERSION 4: one line for each tag not moved
Action<ElementId, string> turnDown = (id, reason) => { refused.Add(id); whyNot.Add("id " + id + " - " + reason); };
Func<Exception, string> words = failure => "Revit would not move it: " + (failure.Message ?? "").Split('\n')[0].Trim().TrimEnd('.');

// VERSION 2: which road. `point` (left out) is version 1's one column.
var layoutWord = (layout ?? "").Trim().ToLowerInvariant();
if (layoutWord.Length == 0) layoutWord = "point";
var edges = layoutWord == "edges" || layoutWord == "sides" || layoutWord == "edge";
var layoutProblem = "";
double edgeMarginMm = 0;
if (!edges && layoutWord != "point")
    layoutProblem = "\"" + layout + "\" is not a layout - point, one column at stackAt, or edges, two columns at the "
        + "view's left and right edges. Nothing was moved.";
else if (edges && !double.TryParse((marginMm ?? "").Trim(), System.Globalization.NumberStyles.Float,
             System.Globalization.CultureInfo.InvariantCulture, out edgeMarginMm))
    layoutProblem = "edges needs marginMm - the paper millimetres between the view's edge and the column, such as "
        + "10. Nothing was moved.";
else if (!edges && (stackAt == null || stackAt.IsZeroLength()))
    layoutProblem = "No stack point was given - left out it reads 0,0,0, the project origin, and a column of tags "
        + "does not belong there. Give stackAt, or layout edges. Nothing was moved.";
if (edges)
{
    perSide["left"] = 0;
    perSide["right"] = 0;
}

int scale = 1;
try { scale = Math.Max(1, view.Scale); } catch { }

// VERSION 3: left out (not a number), the gap is worked out from the tags' own
// boxes once their order is known. Given, it is what it always was.
var gapWorkedOut = double.IsNaN(gapMm);
double gap = gapWorkedOut ? 0 : gapMm * MmToFeet * scale;
// The tags as they stand, top first: one column, or the left and the right -
// and where each head was sent, for the last reading.
var placedColumns = new List<List<Element>> { new List<Element>(), new List<Element>() };
var sentTo = new Dictionary<ElementId, XYZ>();
var parkedAgainst = "";
var down = view.UpDirection.Negate();

Func<Element, XYZ> headOf = element =>
{
    var independent = element as IndependentTag;
    if (independent != null) { try { return independent.TagHeadPosition; } catch { return null; } }
    var spatial = element as SpatialElementTag;
    if (spatial != null) { try { return spatial.TagHeadPosition; } catch { return null; } }
    return null;
};

// VERSION 3 - HOW FAR EACH TAG'S OWN BOX REACHES FROM ITS HEAD: above, below,
// left and right in the view, in feet. READ WITH THE LEADERS SWITCHED OFF: the
// box of a tag with a leader wraps the leader too, down to the element. The
// leaders are switched off in a sub-transaction that is rolled back, so not one
// tag is changed by it. A tag that keeps its leader, or gives no box, is left
// out and said as not read. A failed redraw is let out: it stops the call.
Func<IEnumerable<Element>, Dictionary<ElementId, double[]>> measureHeads = asked =>
{
    var reaches = new Dictionary<ElementId, double[]>();
    // WHAT WAS MOVED BEFORE THIS IS REGENERATED FIRST. Without it the tags moved
    // but the view went on showing them at the old place: a trial that is rolled
    // back over a move not yet regenerated leaves the drawing stale. Reading the
    // heads back does not show that; only the view does.
    doc.Regenerate();
    using (var trial = new SubTransaction(doc))
    {
        trial.Start();
        var bare = new List<Element>();
        foreach (var one in asked)
        {
            try
            {
                var elementTag = one as IndependentTag;
                var roomTag = one as SpatialElementTag;
                if (elementTag != null) { if (elementTag.HasLeader) elementTag.HasLeader = false; if (elementTag.HasLeader) continue; }
                else if (roomTag != null) { if (roomTag.HasLeader) roomTag.HasLeader = false; if (roomTag.HasLeader) continue; }
                bare.Add(one);
            }
            catch (Exception) { }
        }
        doc.Regenerate();
        foreach (var one in bare)
        {
            var at = headOf(one);
            var around = one.get_BoundingBox(view);
            if (at == null || around == null) continue;
            var reach = new[] { double.MinValue, double.MinValue, double.MinValue, double.MinValue };
            for (var corner = 0; corner < 8; corner++)
            {
                var from = around.Transform.OfPoint(new XYZ((corner & 1) == 0 ? around.Min.X : around.Max.X,
                    (corner & 2) == 0 ? around.Min.Y : around.Max.Y, (corner & 4) == 0 ? around.Min.Z : around.Max.Z)) - at;
                var upward = from.DotProduct(view.UpDirection);
                var rightward = from.DotProduct(view.RightDirection);
                reach[0] = Math.Max(reach[0], upward);
                reach[1] = Math.Max(reach[1], -upward);
                reach[2] = Math.Max(reach[2], -rightward);
                reach[3] = Math.Max(reach[3], rightward);
            }
            reaches[one.Id] = reach;
        }
        trial.RollBack();
    }
    return reaches;
};
var headBoxes = new Dictionary<ElementId, double[]>();
// The distance, head to head, two tags in one column need, the first above the
// second. None when they stand side by side and cannot meet.
Func<double[], double[], double> needsBetween = (above, below) =>
    above[3] <= -below[2] || below[3] <= -above[2] ? 0.0 : Math.Max(0.0, above[1] + below[0]);
// Feet in the model to paper millimetres, rounded UP to the next tenth.
Func<double, double> clearsOnPaper = feet => Math.Ceiling(feet / MmToFeet / scale * 10 + 1e-6) / 10;
Func<List<Element>, double> gapThatClears = ordered =>
{
    double most = 0;
    for (var i = 0; i < ordered.Count; i++)
        for (var j = i + 1; j < ordered.Count; j++)
        {
            double[] first, second;
            if (headBoxes.TryGetValue(ordered[i].Id, out first) && headBoxes.TryGetValue(ordered[j].Id, out second))
                most = Math.Max(most, needsBetween(first, second) / (j - i));
        }
    return clearsOnPaper(most) * MmToFeet * scale;
};

// What each tag points AT, used only for the ordering. A tag whose target
// cannot be found keeps its own head position as its key, which puts it near
// where it already is rather than at an arbitrary end of the stack.
Func<Element, XYZ> targetOf = element =>
{
    var independent = element as IndependentTag;
    if (independent != null)
    {
        try
        {
#if REVIT2020 || REVIT2021
            var pair = independent.TaggedElementId;
            if (pair != null)
            {
                var id = pair.HostElementId;
                var target = id != ElementId.InvalidElementId ? doc.GetElement(id) : null;
                if (target != null)
                {
                    var box = target.get_BoundingBox(view);
                    if (box != null) return (box.Min + box.Max) / 2.0;
                }
            }
#else
            foreach (var id in independent.GetTaggedLocalElementIds())
            {
                var target = doc.GetElement(id);
                if (target == null) continue;
                var box = target.get_BoundingBox(view);
                if (box != null) return (box.Min + box.Max) / 2.0;
            }
#endif
        }
        catch { }
    }

    var spatial = element as SpatialElementTag;
    if (spatial != null)
    {
        try
        {
            var room = spatial.Location as LocationPoint;
            if (room != null) return room.Point;
        }
        catch { }
    }

    return headOf(element);
};

var movable = new List<KeyValuePair<double, Element>>();

if (layoutProblem.Length == 0) foreach (var element in elements)
{
    if (element == null) continue;

    bool isTag = element is IndependentTag || element is SpatialElementTag;
    if (!isTag) { notTags.Add(element.Id); continue; }

    var head = headOf(element);
    if (head == null) { noHead.Add(element.Id); continue; }

    var target = targetOf(element) ?? head;

    // The key: how far along the stack axis this tag's own element sits.
    movable.Add(new KeyValuePair<double, Element>(target.DotProduct(down), element));
}

// VERSION 3 - A GAP LEFT OUT needs every tag's box, before anything is moved.
if (gapWorkedOut && movable.Count > 0)
{
    headBoxes = measureHeads(movable.Select(m => m.Value));
    var noBox = movable.Where(m => !headBoxes.ContainsKey(m.Value.Id)).Select(m => m.Value.Id.ToString()).ToList();
    if (noBox.Count > 0)
    {
        layoutProblem = "No gapMm was given, and the gap that clears these tags cannot be worked out: Revit gives no box for "
            + string.Join(", ", noBox.Take(10)) + (noBox.Count > 10 ? " and " + (noBox.Count - 10) + " more" : "")
            + ". Give gapMm - the paper millimetres from one tag's head to the next. Nothing was moved.";
        movable.Clear();
    }
}
if (layoutProblem.Length > 0)
{
    problem = layoutProblem;
    findings.Add(layoutProblem);
    // Every tag handed in was refused, and is said so.
    foreach (var element in elements)
        if ((element is IndependentTag || element is SpatialElementTag) && !refused.Contains(element.Id)) refused.Add(element.Id);
}

// VERSION 2 - THE EDGES ROAD, from ARRANGE_TAGS_TO_VIEW_EDGES. Each tag to
// the side its element is on, the columns ordered by the elements up the view.
if (edges && layoutProblem.Length == 0)
{
    var margin = edgeMarginMm * MmToFeet * scale;
    var right = view.RightDirection;
    var up = view.UpDirection;

    // The edges: the crop when the view has one, otherwise the tags' own extent.
    double leftEdge = double.MaxValue, rightEdge = double.MinValue;
    var cropped = false;
    try { cropped = view.CropBoxActive; } catch { }
    if (cropped)
    {
        try
        {
            var box = view.CropBox;
            var lower = box.Transform.OfPoint(box.Min);
            var upper = box.Transform.OfPoint(box.Max);
            double a = lower.DotProduct(right), b = upper.DotProduct(right);
            leftEdge = Math.Min(a, b);
            rightEdge = Math.Max(a, b);
        }
        catch { cropped = false; }
    }
    if (!cropped)
    {
        usedTagExtent = true;
        foreach (var entry in movable)
        {
            var head = headOf(entry.Value);
            if (head == null) continue;
            var along = head.DotProduct(right);
            if (along < leftEdge) leftEdge = along;
            if (along > rightEdge) rightEdge = along;
        }
    }

    if (leftEdge == double.MaxValue || rightEdge == double.MinValue)
    {
        // Nothing to measure against and nothing to park.
        foreach (var entry in movable) turnDown(entry.Value.Id, "this view gives no edge to park a tag against");
    }
    else
    {
        var middle = (leftEdge + rightEdge) / 2.0;
        var goingLeft = new List<KeyValuePair<double, Element>>();
        var goingRight = new List<KeyValuePair<double, Element>>();
        foreach (var entry in movable)
        {
            var where = targetOf(entry.Value) ?? headOf(entry.Value);
            if (where.DotProduct(right) <= middle) goingLeft.Add(new KeyValuePair<double, Element>(where.DotProduct(up), entry.Value));
            else goingRight.Add(new KeyValuePair<double, Element>(where.DotProduct(up), entry.Value));
        }

        Action<List<KeyValuePair<double, Element>>, double, string> park = (column, edge, side) =>
        {
            // Highest first, so the column reads down the sheet the way the
            // elements sit up the view and the leaders do not cross.
            var top = column.Count > 0 ? column.Max(e => e.Key) : 0.0;
            var place = 0;
            foreach (var entry in column.OrderByDescending(e => e.Key))
            {
                var tag = entry.Value;
                var head = headOf(tag);
                if (head == null) { noHead.Add(tag.Id); continue; }
                var goal = head + right * (edge - head.DotProduct(right)) + up * (top - gap * place - head.DotProduct(up));

                // A free leader end travels with the head, so it is put back.
                XYZ freeEnd = null;
                var independent = tag as IndependentTag;
                if (independent != null)
                {
                    try
                    {
                        if (independent.HasLeader && independent.LeaderEndCondition == LeaderEndCondition.Free)
                        {
#if REVIT2020 || REVIT2021
                            freeEnd = independent.LeaderEnd;
#else
                            var references = independent.GetTaggedReferences();
                            if (references != null && references.Count > 0)
                                freeEnd = independent.GetLeaderEnd(references[0]);
#endif
                        }
                    }
                    catch { }
                }

                try
                {
                    if (independent != null) independent.TagHeadPosition = goal;
                    else ((SpatialElementTag)tag).TagHeadPosition = goal;
                }
                catch (Exception failure) { turnDown(tag.Id, words(failure)); continue; }

                if (freeEnd != null && independent != null)
                {
#if REVIT2020 || REVIT2021
                    try { independent.LeaderEnd = freeEnd; } catch { }
#else
                    try
                    {
                        var references = independent.GetTaggedReferences();
                        if (references != null && references.Count > 0)
                            independent.SetLeaderEnd(references[0], freeEnd);
                    }
                    catch { }
#endif
                }

                // Read back: a head that did not move is not a parked tag.
                var now = headOf(tag);
                if (now == null || !now.IsAlmostEqualTo(goal)) { turnDown(tag.Id, "it reads back at another place than it was sent to"); continue; }

                stacked++;
                perSide[side] = perSide[side] + 1;
                place++;
                sentTo[tag.Id] = goal;
                placedColumns[side == "left" ? 0 : 1].Add(tag);
            }
        };

        // One gap for both columns, so the two sides of the sheet read alike.
        if (gapWorkedOut)
            gap = Math.Max(gapThatClears(goingLeft.OrderByDescending(e => e.Key).Select(e => e.Value).ToList()),
                gapThatClears(goingRight.OrderByDescending(e => e.Key).Select(e => e.Value).ToList()));
        park(goingLeft, leftEdge - margin, "left");
        park(goingRight, rightEdge + margin, "right");
        // How many were parked is said after the last reading of the heads.
        parkedAgainst = usedTagExtent ? "the tags' own extent, because the view is not cropped" : "the view's crop";
    }
    movable.Clear();
}

// The point road alone: the edges road has its gap, and nothing left to move.
if (gapWorkedOut && !edges) gap = gapThatClears(movable.OrderBy(m => m.Key).Select(m => m.Value).ToList());
int index = 0;
foreach (var entry in movable.OrderBy(m => m.Key))
{
    var tag = entry.Value;
    var target = stackAt + down * (gap * index);

    // A free leader end travels with the head, so it is put back afterwards.
    XYZ freeEnd = null;
    var independent = tag as IndependentTag;
    if (independent != null)
    {
        try
        {
            if (independent.HasLeader && independent.LeaderEndCondition == LeaderEndCondition.Free)
            {
#if REVIT2020 || REVIT2021
                freeEnd = independent.LeaderEnd;
#else
                var references = independent.GetTaggedReferences();
                if (references != null && references.Count > 0)
                    freeEnd = independent.GetLeaderEnd(references[0]);
#endif
            }
        }
        catch { }
    }

    try
    {
        if (independent != null) independent.TagHeadPosition = target;
        else ((SpatialElementTag)tag).TagHeadPosition = target;
    }
    catch (Exception failure) { turnDown(tag.Id, words(failure)); continue; }

    if (freeEnd != null && independent != null)
    {
#if REVIT2020 || REVIT2021
        try { independent.LeaderEnd = freeEnd; } catch { }
#else
        try
        {
            var references = independent.GetTaggedReferences();
            if (references != null && references.Count > 0)
                independent.SetLeaderEnd(references[0], freeEnd);
        }
        catch { }
#endif
    }

    // Read back: a head that did not move is not a stacked tag.
    var now = headOf(tag);
    if (now == null || !now.IsAlmostEqualTo(target)) { turnDown(tag.Id, "it reads back at another place than it was sent to"); continue; }

    stacked++;
    index++;
    sentTo[tag.Id] = target;
    placedColumns[0].Add(tag);
}

// VERSION 3 - DO ANY OF THEM TOUCH OR OVERLAP. The boxes are read again where
// the tags now stand, and every two in one column are compared, not only
// neighbours: a tall tag can reach past a short one.
if (stacked > 0)
{
    headBoxes = measureHeads(placedColumns.SelectMany(c => c));

    // EVERY HEAD READ ONCE MORE, after the last roll back: a tag that is not
    // where it was sent is not stacked, whatever was read before. In the plane
    // of the view and to a millimetre in the model - depth is not seen there.
    var notThere = new List<string>();
    for (var side = 0; side < placedColumns.Count; side++)
        foreach (var tag in placedColumns[side].ToList())
        {
            var standsAt = headOf(tag);
            var off = standsAt == null ? null : standsAt - sentTo[tag.Id];
            if (off != null && Math.Abs(off.DotProduct(view.UpDirection)) <= MmToFeet
                && Math.Abs(off.DotProduct(view.RightDirection)) <= MmToFeet) continue;
            placedColumns[side].Remove(tag);
            stacked--;
            if (edges) perSide[side == 0 ? "left" : "right"] = perSide[side == 0 ? "left" : "right"] - 1;
            if (!refused.Contains(tag.Id)) refused.Add(tag.Id);
            notThere.Add(tag.Id.ToString());
        }
    if (notThere.Count > 0)
    {
        var saidLost = notThere.Count + " tag(s) took the move and do NOT stand there when read again, so they are not counted: "
            + string.Join(", ", notThere.Take(10)) + (notThere.Count > 10 ? " and " + (notThere.Count - 10) + " more" : "");
        findings.Add(saidLost);
        if (stacked == 0) problem = saidLost;
    }
}
if (parkedAgainst.Length > 0)
    findings.Add(string.Format("{0} tag(s) parked - {1} at the left edge, {2} at the right - against {3}",
        stacked, perSide["left"], perSide["right"], parkedAgainst));
if (stacked > 0)
{
    double needed = 0;
    foreach (var column in placedColumns)
        for (var i = 0; i < column.Count; i++)
            for (var j = i + 1; j < column.Count; j++)
            {
                double[] first, second;
                if (!headBoxes.TryGetValue(column[i].Id, out first) || !headBoxes.TryGetValue(column[j].Id, out second)) continue;
                var headOne = headOf(column[i]);
                var headTwo = headOf(column[j]);
                if (headOne == null || headTwo == null) continue;
                var apart = Math.Abs((headOne - headTwo).DotProduct(view.UpDirection));
                // A gap below zero stacks upward, so the second is the upper one.
                var must = gap >= 0 ? needsBetween(first, second) : needsBetween(second, first);
                needed = Math.Max(needed, must / (j - i));
                if (must <= 0 || apart > must + 1e-9) continue;
                if (!overlapping.Contains(column[i].Id)) overlapping.Add(column[i].Id);
                if (!overlapping.Contains(column[j].Id)) overlapping.Add(column[j].Id);
            }
    var paperGap = Math.Round(gap / MmToFeet / scale, 2);
    if (overlapping.Count > 0)
        findings.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "{0} of the {1} stacked tag(s) TOUCH OR OVERLAP another - the ids are in overlapping. gapMm is measured from one "
            + "tag's head to the next, not from the bottom of one to the top of the next, and {2} mm is less than these tags need. "
            + "The smallest gap that clears them is gapMm={3}; left out, the gap is worked out to clear them",
            overlapping.Count, stacked, paperGap, gap >= 0 ? clearsOnPaper(needed) : -clearsOnPaper(needed)));
    var notMeasured = placedColumns.SelectMany(c => c).Where(t => !headBoxes.ContainsKey(t.Id)).Select(t => t.Id.ToString()).ToList();
    if (notMeasured.Count > 0)
        findings.Add("Whether these touch another tag was NOT READ - Revit gave no box for them without their leader: "
            + string.Join(", ", notMeasured.Take(10)) + (notMeasured.Count > 10 ? " and " + (notMeasured.Count - 10) + " more" : ""));
    if (gapWorkedOut)
        findings.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "No gap was given, so {0} mm on paper was used from head to head - the smallest that clears these tags", paperGap));
}
if (whyNot.Count > 0)
{
    var saidWhy = "NOT moved: " + string.Join("; ", whyNot.Take(10)) + (whyNot.Count > 10 ? "; and " + (whyNot.Count - 10) + " more" : "");
    findings.Add(saidWhy);
    if (stacked == 0 && problem.Length == 0) problem = saidWhy;
}
}
