// NOT STANDALONE. Assumes `doc`, `view`, `elements`, `minGapMm`, `maxPasses`,
// `fallbackTagWidthMm`, `fallbackTagHeightMm` and `roomTagsStayPut` are in
// scope, and leaves `moved`, `measuredFrom`, `bothHadToMove`,
// `stillOverlapping`, `nearerThanGap`, `notTags`, `refused`, `keptInPlace` and
// `findings` behind.
//
// VERSION 4 (2026-11-20) - EACH TAG SPACED BY ITS OWN SIZE, not one median
// for every tag handed in (row 5b-1652). See where `halfW` is set.
//
// VERSION 3 (2026-11-20) - `minGapMm` and both fallback sizes are on PAPER,
// multiplied by the view's scale (row 5b-240). See where `gap` is set.
//
// VERSION 2 (2026-11-16) - ROOM, SPACE AND AREA TAGS TOO (row 5b-1732, issue
// #854 item c, villa 2 on Revit 2024). Version 1 kept an element only as an
// IndependentTag, so a room tag - a SpatialElementTag - went to `notTags`,
// was never moved and was not even an obstacle: the commonest clash on a
// plan, a door tag over a room tag, could not be pushed apart. A
// SpatialElementTag is now arranged by its TagHeadPosition like the rest; its
// leader, if it has one, is not written to. With `roomTagsStayPut`
// true, room, space and area tags stay exactly where they are - counted as
// fixed obstacles the other tags move away from, in both phases, and named in
// `keptInPlace`.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). One tidy-up, one undo.
//
// THE BOUNDING BOX OF A LEADERED TAG IS NOT THE SIZE OF THE TAG.
//
// It wraps the head AND the leader line. On a congested plan that box is
// metres across, and spacing worked out from it throws tags off the sheet. So
// the size is measured from LEADERLESS tags only, and a leadered tag takes the
// median of its own tag type's (version 4). When every tag in the set has a leader there is nothing to measure
// from, and the caller's stated size is used - which is a number somebody
// chose, rather than a measured one that is silently wrong.
//
// WORK IN THE VIEW'S OWN PLANE.
//
// Tags are annotation: they live on the view's plane, and a separation vector
// computed in model space can push one out of it. Every position is reduced to
// two numbers - along the view's right and up directions - and put back the
// same way, so nothing moves in the direction the reader cannot see.
//
// A BENT LEADER STAYS PUT, AND THAT PREFERENCE IS NOT UNCONDITIONAL.
//
// An elbow means the tag was already threaded past something. Moving it
// reopens a solved problem, so when one tag of a clashing pair is straight,
// that one takes the whole separation. A tag boxed in by bent neighbours
// cannot escape alone, though, which is why the first phase has a budget and
// the second drops the preference for whatever is still clashing - and names
// it.
//
// A FREE LEADER END TRAVELS WITH THE HEAD.
//
// An attached end follows the element it points at and needs nothing. A free
// one is its own point, and moving the head drags the arrow off the thing it
// was pointing at - across the whole drawing, quietly. Free ends are read
// before and written back after.

const double MmToFeet = 1.0 / 304.8;

int moved = 0;
int measuredFrom = 0;
var bothHadToMove = new List<ElementId>();
var stillOverlapping = new List<ElementId>();
var nearerThanGap = new List<ElementId>();
var notTags = new List<ElementId>();
var refused = new List<ElementId>();
var findings = new List<string>();
var why = new List<string>();
// Revit's own words, on one line.
Func<Exception, string> saidBy = failure => string.Join(" ", (failure.Message ?? "").Split(
    new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Take(1).ToArray()).Trim().TrimEnd('.');
// VERSION 2 (row 5b-1732): room, space and area tags held still on request.
var keptInPlace = new List<ElementId>();

// VERSION 3 (2026-11-20, row 5b-240, Ajmalpshaik/Heron-AI#924) - THE GAP AND
// THE FALLBACK SIZES ARE PAPER MILLIMETRES, multiplied by the view's scale, as
// STACK_TAGS takes its gap. Version 2 took them as model millimetres: 3 mm
// asked for came out 0.04 mm on a 1:75 sheet. A measured size is read off
// a tag in the view, is a model distance already, and is not multiplied.
int scale = 1;
try { scale = Math.Max(1, view.Scale); } catch { }

double gap = minGapMm * MmToFeet * scale;

var right = view.RightDirection;
var up = view.UpDirection;

// VERSION 2: an IndependentTag OR a room, space or area tag.
var tags = new List<Element>();
foreach (var element in elements)
{
    if (element == null) continue;
    if (element is IndependentTag || element is SpatialElementTag) tags.Add(element);
    else notTags.Add(element.Id);
}

Func<Element, XYZ> headOf = element =>
{
    var independent = element as IndependentTag;
    if (independent != null) { try { return independent.TagHeadPosition; } catch { return null; } }
    var spatial = element as SpatialElementTag;
    if (spatial != null) { try { return spatial.TagHeadPosition; } catch { return null; } }
    return null;
};
var fixedTag = new Dictionary<ElementId, bool>();

// ---- what each tag is, and where it is ----
var atX = new Dictionary<ElementId, double>();   // along the view's right
var atY = new Dictionary<ElementId, double>();   // along the view's up
var heads = new Dictionary<ElementId, XYZ>();
var straight = new Dictionary<ElementId, bool>();
var freeEnds = new Dictionary<ElementId, XYZ>();

var measuredWidths = new List<double>();
var measuredHeights = new List<double>();
// VERSION 4: each tag's own measured size, and its tag type.
var ownWidth = new Dictionary<ElementId, double>();
var ownHeight = new Dictionary<ElementId, double>();
var typeOfTag = new Dictionary<ElementId, ElementId>();

foreach (var anyTag in tags)
{
    XYZ head = headOf(anyTag);
    if (head == null)
    {
        refused.Add(anyTag.Id);
        why.Add("id " + anyTag.Id + " - Revit gives no place for its head, so it was left out");
        continue;
    }

    heads[anyTag.Id] = head;
    try { typeOfTag[anyTag.Id] = anyTag.GetTypeId(); } catch { typeOfTag[anyTag.Id] = ElementId.InvalidElementId; }
    atX[anyTag.Id] = head.DotProduct(right);
    atY[anyTag.Id] = head.DotProduct(up);

    // VERSION 2: a room, space or area tag - straight, and held still when
    // asked. Only a leaderless one is measured, as for the rest.
    var spatialTag = anyTag as SpatialElementTag;
    if (spatialTag != null)
    {
        fixedTag[anyTag.Id] = roomTagsStayPut;
        if (roomTagsStayPut) keptInPlace.Add(anyTag.Id);
        straight[anyTag.Id] = true;
        bool spatialLeader = false;
        try { spatialLeader = spatialTag.HasLeader; } catch { }
        if (!spatialLeader)
        {
            try
            {
                var spatialBox = spatialTag.get_BoundingBox(view);
                if (spatialBox != null)
                {
                    var spatialSize = spatialBox.Max - spatialBox.Min;
                    double spatialWidth = Math.Abs(spatialSize.DotProduct(right));
                    double spatialHeight = Math.Abs(spatialSize.DotProduct(up));
                    if (spatialWidth > 0 && spatialHeight > 0)
                    {
                        measuredWidths.Add(spatialWidth);
                        measuredHeights.Add(spatialHeight);
                        ownWidth[anyTag.Id] = spatialWidth;
                        ownHeight[anyTag.Id] = spatialHeight;
                    }
                }
            }
            catch { }
        }
        continue;
    }
    fixedTag[anyTag.Id] = false;
    var tag = (IndependentTag)anyTag;

    bool hasLeader = false;
    try { hasLeader = tag.HasLeader; } catch { }

    // Straight or bent, read fresh from the elbow. No elbow - or no leader at
    // all - counts as straight, which is the kind that is allowed to move.
    bool bent = false;
    XYZ freeEnd = null;

    if (hasLeader)
    {
        bool endIsFree = false;
        try { endIsFree = tag.LeaderEndCondition == LeaderEndCondition.Free; } catch { }

#if REVIT2020 || REVIT2021
        XYZ elbow = null, end = null;
        try { elbow = tag.LeaderElbow; } catch { }
        try { end = tag.LeaderEnd; } catch { }
#else
        XYZ elbow = null, end = null;
        Reference taggedReference = null;
        try
        {
            var references = tag.GetTaggedReferences();
            if (references != null && references.Count > 0) taggedReference = references[0];
        }
        catch { }
        if (taggedReference != null)
        {
            try { elbow = tag.GetLeaderElbow(taggedReference); } catch { }
            try { end = tag.GetLeaderEnd(taggedReference); } catch { }
        }
#endif

        if (elbow != null && end != null)
        {
            // Bent means the elbow is off the straight line from head to end.
            var line = end - head;
            var toElbow = elbow - head;
            double length = line.GetLength();
            if (length > 1e-9)
            {
                double away = line.CrossProduct(toElbow).GetLength() / length;
                bent = away > 0.01;   // a hundredth of a foot, about 3 mm
            }
        }

        if (endIsFree && end != null) freeEnd = end;
    }

    straight[tag.Id] = !bent;
    if (freeEnd != null) freeEnds[tag.Id] = freeEnd;

    // Only a LEADERLESS tag can be measured - see the note above.
    if (!hasLeader)
    {
        try
        {
            var box = tag.get_BoundingBox(view);
            if (box != null)
            {
                var size = box.Max - box.Min;
                double width = Math.Abs(size.DotProduct(right));
                double height = Math.Abs(size.DotProduct(up));
                if (width > 0 && height > 0)
                {
                    measuredWidths.Add(width);
                    measuredHeights.Add(height);
                    ownWidth[tag.Id] = width;
                    ownHeight[tag.Id] = height;
                }
            }
        }
        catch { }
    }
}

measuredFrom = measuredWidths.Count;

Func<List<double>, double> medianOf = numbers =>
{
    var sorted = numbers.OrderBy(n => n).ToList();
    return sorted[sorted.Count / 2];
};

double halfWidth = measuredFrom > 0
    ? medianOf(measuredWidths) / 2.0
    : fallbackTagWidthMm * MmToFeet * scale / 2.0;
double halfHeight = measuredFrom > 0
    ? medianOf(measuredHeights) / 2.0
    : fallbackTagHeightMm * MmToFeet * scale / 2.0;

// VERSION 4 (row 5b-1652): EACH TAG IS SPACED BY ITS OWN SIZE. Version 3 gave
// every tag handed in ONE size, the median - so with duct tags and diffuser
// tags in one call, a diffuser tag 2.1 ft tall was spaced as if it were a duct
// tag 0.67 ft tall, and stayed on top of its neighbour. Now a leaderless tag
// is spaced by its own measured box; a leadered one by the median of
// leaderless tags OF ITS OWN TAG TYPE; with none of its type measured, the
// median of all; with nothing measured, the fallback size. Two tags clash when
// their half-sizes added, and the gap, are more than the distance between
// their heads - on both axes.
var typeWidths = new Dictionary<ElementId, List<double>>();
var typeHeights = new Dictionary<ElementId, List<double>>();
foreach (var measured in ownWidth.Keys)
{
    var typeId = typeOfTag.ContainsKey(measured) ? typeOfTag[measured] : ElementId.InvalidElementId;
    if (!typeWidths.ContainsKey(typeId)) { typeWidths[typeId] = new List<double>(); typeHeights[typeId] = new List<double>(); }
    typeWidths[typeId].Add(ownWidth[measured]);
    typeHeights[typeId].Add(ownHeight[measured]);
}
var halfW = new Dictionary<ElementId, double>();
var halfH = new Dictionary<ElementId, double>();
var sizedByType = 0;
foreach (var id in heads.Keys)
{
    if (ownWidth.ContainsKey(id)) { halfW[id] = ownWidth[id] / 2.0; halfH[id] = ownHeight[id] / 2.0; continue; }
    var typeId = typeOfTag.ContainsKey(id) ? typeOfTag[id] : ElementId.InvalidElementId;
    if (typeId != ElementId.InvalidElementId && typeWidths.ContainsKey(typeId))
    {
        halfW[id] = medianOf(typeWidths[typeId]) / 2.0;
        halfH[id] = medianOf(typeHeights[typeId]) / 2.0;
        sizedByType++;
        continue;
    }
    halfW[id] = halfWidth;
    halfH[id] = halfHeight;
}
Func<ElementId, ElementId, double> needXOf = (a, b) => halfW[a] + halfW[b] + gap;
Func<ElementId, ElementId, double> needYOf = (a, b) => halfH[a] + halfH[b] + gap;

// ---- separate ----
var working = heads.Keys.ToList();

Func<bool, int> separate = allowBothToMove =>
{
    int pairsTouched = 0;

    for (int pass = 0; pass < Math.Max(1, maxPasses); pass++)
    {
        bool anyMovedThisPass = false;

        for (int i = 0; i < working.Count; i++)
        {
            for (int j = i + 1; j < working.Count; j++)
            {
                var one = working[i];
                var two = working[j];

                double dx = atX[two] - atX[one];
                double dy = atY[two] - atY[one];
                double overlapX = needXOf(one, two) - Math.Abs(dx);
                double overlapY = needYOf(one, two) - Math.Abs(dy);

                // Boxes only clash when they overlap on BOTH axes.
                if (overlapX <= 0 || overlapY <= 0) continue;

                // Push along whichever axis needs the least movement: it is
                // the shortest way out, so tags stay nearest where they were.
                bool pushAlongX = overlapX <= overlapY;
                double push = pushAlongX ? overlapX : overlapY;
                double direction = pushAlongX
                    ? (dx >= 0 ? 1.0 : -1.0)
                    : (dy >= 0 ? 1.0 : -1.0);

                bool oneCanMove = straight[one];
                bool twoCanMove = straight[two];

                if (!allowBothToMove && !oneCanMove && !twoCanMove) continue;

                if (allowBothToMove) { oneCanMove = true; twoCanMove = true; }

                // VERSION 2: a tag held still never moves, in either phase.
                if (fixedTag[one]) oneCanMove = false;
                if (fixedTag[two]) twoCanMove = false;
                if (!oneCanMove && !twoCanMove) continue;

                double shareOne, shareTwo;
                if (oneCanMove && twoCanMove) { shareOne = push / 2.0; shareTwo = push / 2.0; }
                else if (oneCanMove) { shareOne = push; shareTwo = 0; }
                else { shareOne = 0; shareTwo = push; }

                if (pushAlongX)
                {
                    atX[one] -= direction * shareOne;
                    atX[two] += direction * shareTwo;
                }
                else
                {
                    atY[one] -= direction * shareOne;
                    atY[two] += direction * shareTwo;
                }

                anyMovedThisPass = true;
                pairsTouched++;

                if (allowBothToMove && oneCanMove && twoCanMove)
                {
                    if (!bothHadToMove.Contains(one)) bothHadToMove.Add(one);
                    if (!bothHadToMove.Contains(two)) bothHadToMove.Add(two);
                }
            }
        }

        if (!anyMovedThisPass) break;
    }

    return pairsTouched;
};

separate(false);

// Anything still clashing had nowhere to go under the preference. Phase two
// drops it for those pairs only, and every tag it applies to is named.
bool anyLeft = false;
for (int i = 0; i < working.Count && !anyLeft; i++)
{
    for (int j = i + 1; j < working.Count; j++)
    {
        double dx = Math.Abs(atX[working[j]] - atX[working[i]]);
        double dy = Math.Abs(atY[working[j]] - atY[working[i]]);
        if (dx < needXOf(working[i], working[j]) && dy < needYOf(working[i], working[j])) { anyLeft = true; break; }
    }
}

if (anyLeft) separate(true);

// ---- write it back ----
//
// VERSION 5 (2026-12-28, row 5b-2459) - COUNTED WHERE IT STANDS. Version 4 counted
// a tag that had moved at all. Now all are written, Revit regenerates once, and a
// tag is counted only within 1 mm of the place worked out for it. The others are in
// `refused`, `findings` says why (row 5b-2509), and what still overlaps is worked
// out from where the tags ARE. Where none left its place the step is rolled back.
var sent = new Dictionary<ElementId, XYZ>();
var refusedBecause = new Dictionary<ElementId, string>();
foreach (var id in working)
{
    var head = heads[id];
    double alongRight = atX[id] - head.DotProduct(right);
    double alongUp = atY[id] - head.DotProduct(up);
    if (Math.Abs(alongRight) < 1e-9 && Math.Abs(alongUp) < 1e-9) continue;
    sent[id] = head + right * alongRight + up * alongUp;
}

if (sent.Count > 0)
{
    using (var attempt = new SubTransaction(doc))
    {
        attempt.Start();
        foreach (var step in sent)
        {
            var element = doc.GetElement(step.Key);
            // Revit refuses a pinned one only at the end, and takes every other move
            // back with it - so it is never tried.
            bool pinned = false;
            try { pinned = element.Pinned; } catch (Exception) { }
            if (pinned) { refusedBecause[step.Key] = "it is pinned, so it was not tried"; continue; }

            // VERSION 2: a room, space or area tag, by its head.
            var spatialToMove = element as SpatialElementTag;
            var tag = element as IndependentTag;
            try
            {
                if (spatialToMove != null) spatialToMove.TagHeadPosition = step.Value;
                else tag.TagHeadPosition = step.Value;
            }
            catch (Exception failure) { refusedBecause[step.Key] = "Revit refused it - " + saidBy(failure); continue; }

            // Put the free leader end back where it was pointing.
            if (tag == null || !freeEnds.ContainsKey(step.Key)) continue;
            var end = freeEnds[step.Key];
            try
            {
#if REVIT2020 || REVIT2021
                tag.LeaderEnd = end;
#else
                var references = tag.GetTaggedReferences();
                if (references != null && references.Count > 0) tag.SetLeaderEnd(references[0], end);
#endif
            }
            catch (Exception failure)
            {
                findings.Add("The leader of tag id " + step.Key + " could not be put back where it pointed: "
                    + saidBy(failure) + ". Look at its arrow");
            }
        }

        doc.Regenerate();

        bool shiftedAny = false;
        foreach (var step in sent)
        {
            var now = headOf(doc.GetElement(step.Key));
            if (now == null || now.DistanceTo(heads[step.Key]) > 1e-6) shiftedAny = true;
            var where = now ?? heads[step.Key];
            atX[step.Key] = where.DotProduct(right);
            atY[step.Key] = where.DotProduct(up);
            var apart = step.Value - where;
            double off = Math.Sqrt(Math.Pow(apart.DotProduct(right), 2) + Math.Pow(apart.DotProduct(up), 2));
            if (now != null && off < MmToFeet) { moved++; continue; }

            refused.Add(step.Key);
            string said;
            if (!refusedBecause.TryGetValue(step.Key, out said))
                said = now == null ? "it could not be read back"
                    : (now.DistanceTo(heads[step.Key]) <= 1e-6 ? "Revit took the new place and left it where it was"
                        : "it stands " + Math.Round(off / MmToFeet, 1).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)
                            + " mm from the place it was sent to");
            why.Add("id " + step.Key + " - " + said);
        }

        if (shiftedAny) attempt.Commit();
        else attempt.RollBack();
        if (!shiftedAny) why.Add("nothing moved, so nothing was kept");
    }
}
if (why.Count > 0)
    findings.Add(refused.Count + " tag(s) are NOT where they were to go: " + string.Join("; ", why.Take(10))
        + (why.Count > 10 ? "; and " + (why.Count - 10) + " more" : ""));

// What is still on top of something, after everything. Reported rather than
// left for the eye to find on the sheet.
//
// VERSION 6 (row 5b-3095) - ON EACH OTHER AND TOO NEAR ARE TWO THINGS. Version 5
// put a pair nearer than the gap in `stillOverlapping`, so two tags standing clear
// of each other were told as overlapping. Each is measured with the 1 mm a tag may
// stand off its place (version 5), and said in words with its ids.
var nearPairs = new List<string>();
var overPairs = new List<string>();
for (int i = 0; i < working.Count; i++)
{
    for (int j = i + 1; j < working.Count; j++)
    {
        var one = working[i];
        var two = working[j];
        double clearX = Math.Abs(atX[two] - atX[one]) - halfW[one] - halfW[two];
        double clearY = Math.Abs(atY[two] - atY[one]) - halfH[one] - halfH[two];
        double clear = Math.Max(clearX, clearY);
        if (clear >= gap - MmToFeet) continue;
        bool over = clear < -MmToFeet;
        (over ? overPairs : nearPairs).Add("ids " + one + " and " + two);
        var into = over ? stillOverlapping : nearerThanGap;
        if (!into.Contains(one)) into.Add(one);
        if (!into.Contains(two)) into.Add(two);
    }
}

Func<List<string>, string> firstOf = pairs => string.Join("; ", pairs.Take(10))
    + (pairs.Count > 10 ? "; and " + (pairs.Count - 10) + " more" : "");
var gapSaid = minGapMm.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)
    + " mm on paper you asked for";
if (working.Count > 0)
{
    findings.Insert(0, sent.Count == 0
        ? "None of the " + working.Count + " tag(s) had to move"
        : moved + " of " + working.Count + " tag(s) moved, each read back at its new place");
    findings.Add(overPairs.Count == 0 ? "No tag is on another"
        : overPairs.Count + " pair(s) of tags are still ON each other: " + firstOf(overPairs));
    if (nearPairs.Count > 0)
        findings.Add(nearPairs.Count + " pair(s) stand clear of each other but nearer than the " + gapSaid
            + ": " + firstOf(nearPairs));
}
else findings.Insert(0, "No tag was handed in that can be arranged, so nothing moved");
