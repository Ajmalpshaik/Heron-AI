// NOT STANDALONE. Assumes `view`, `elements`, `marginMm`, `boundary`, `corners`
// and `joinToleranceMm` are in scope; leaves `applied`, `enclosed`,
// `noGeometry`, `viewRefused`, `worstGap`, `refused` and `findings` behind.
//
// VERSION 6 (2026-12-28, rows 5b-2913 and 5b-2545) - A SQUARE OUTLINE IS THE PLAIN
// CROP RECTANGLE. Four corners square to the view went down the shape road and
// Revit held them as a sketched shape, so nothing could work a model position out
// of a picture of that view (Revit 2024). Now an outline whose every side runs
// along one of the four sides of its own extent, in the view's right and up, is
// written as the crop box, as the road for elements does: an earlier shape is
// taken off first, the view depth is left, and the box is read back. A turned
// outline, any other shape, and any shape on a split crop stay shapes. `findings`
// says which of the two was set, and carries a bridged gap, which `refused` held
// although nothing was refused - at 0 mm too.
//
// VERSION 5 (row 5b-2570) - A DRAFTING VIEW AND A LEGEND ARE REFUSED, on both
// roads. Revit prints them, so `CanBePrinted` let them through, and it takes the
// crop flags there without a word - on a view whose Properties have no crop to
// turn off again.
//
// VERSION 4 (2026-12-27) - THE SHAPE CAN BE TYPED, as its `corners`. `boundary` is
// filled by an earlier step only: the add-in reads a need either from what was
// typed or from the step before, never from both, so making it typed would have
// taken the handed-on loop away. The corners become lines, last to first, and go
// down version 2's road.
//
// VERSION 2 (2026-11-01) - SET_VIEW_CROP_TO_SHAPE MERGED IN, on the owner's
// instruction ("make sure there is no duplicate tools"). A crop is a crop: a
// rectangle round elements, or - with `boundary` - a SHAPED one from a closed
// loop of curves, an L round a wing, a stepped match line, a room's outline.
// The crop BOX can only ever be a rectangle; a shape goes through the view's
// crop-region shape manager, a different mechanism, and this does both:
//
//   REVIT SILENTLY REQUIRES THREE THINGS OF THE LOOP AND GIVES THE SAME
//   UNHELPFUL ERROR FOR ALL THREE: closed end to end, flat in the view's own
//   plane, and not crossing itself. The curves are CHAINED head to tail here,
//   because lines drawn by eye arrive in drawing order and almost never close;
//   a gap within `joinToleranceMm` is bridged and the WORST GAP BRIDGED IS
//   REPORTED, so a shape that was never really closed does not pass as one
//   that was. A gap past it is refused with the distance in millimetres.
//
//   THE CROP IS SWITCHED ON BEFORE CanHaveShape IS ASKED - it reads false on a
//   view whose crop is merely off, the ordinary state of most views - and its
//   visibility on afterwards, because a shaped crop on a view with cropping
//   off changes nothing anybody can see.
//
//   A SHEET IS REFUSED BEFORE THE CROP IS SWITCHED ON - forcing CropBoxActive
//   onto a sheet flips CanHaveShape true and SetCropShape then reports success
//   while nothing changes (measured 2026-09-17). A template is refused too.
//
//   ONE VIEW. A shape that fits one view rarely fits another.
//
//   VERSION 3 (2026-12-21) - A REFUSED SHAPE LEAVES THE CROP AS IT WAS. The crop
//   is switched on to ask the question above, and version 2 left it on when the
//   loop was then refused: a view with cropping off came back cropped to its
//   old box, work gone from the drawing under an answer saying nothing was done.
//
// `refused` says, in words, why nothing was done on either road. With no
// `boundary` the rectangle road runs exactly as version 1, and a call that gives
// neither elements nor a loop is refused.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// THE BOUNDING BOXES ARE ASKED FOR IN THIS VIEW, not in model space, and that
// is the difference between this fragment and SET_VIEW_SECTION_BOX. A crop
// region lives in the VIEW's coordinates: passing null here would give model
// coordinates and crop the wrong rectangle, on a view whose plane is not the
// model's.
//
// SET AND SWITCH ON, BOTH. A crop box that is set and inactive leaves the view
// looking exactly as it did, which reads as the call having done nothing at
// all. `CropBoxVisible` is left alone deliberately - whether the crop boundary
// is drawn is a drafting preference and not part of this instruction.
//
// AN ELEMENT WITH NO BOUNDING BOX IN THIS VIEW IS NAMED. It may be hidden,
// outside the view range, or on a different level - all normal, and all
// meaning it cannot contribute to the region. Folding a null in would stretch
// the crop to the project origin and enclose the whole drawing, which looks
// exactly like the request being ignored.
//
// A CROP CHANGES WHAT PRINTS. If this view is on a sheet, whatever falls
// outside is gone from the issued drawing and nobody reviewing it can tell it
// was ever there.

var applied = false;
var enclosed = 0;
var noGeometry = new List<ElementId>();
var viewRefused = false;
var worstGap = 0.0;
var refused = new List<string>();
var findings = new List<string>();

const double MillimetresPerFoot = 304.8;

// VERSION 2: a loop of curves asks for a SHAPED crop. Left out it binds empty,
// and the rectangle road below is version 1's.
var loopCurves = new List<Curve>();
if (boundary != null) loopCurves.AddRange(boundary.Where(c => c != null));

// VERSION 4: the same loop typed as its corners, in order, in feet by now.
string cornersWhy = null;
if (corners != null && corners.Count > 0 && view != null)
{
    var ring = corners.ToList();
    var shortest = view.Document.Application.ShortCurveTolerance;
    // The first corner typed again at the end closes nothing that is not closed.
    if (ring.Count > 1 && ring[0].DistanceTo(ring[ring.Count - 1]) <= shortest) ring.RemoveAt(ring.Count - 1);
    var widest = ring.Max(a => ring.Max(b => a.DistanceTo(b))) * MillimetresPerFoot;
    if (loopCurves.Count > 0)
        cornersWhy = "a loop was handed on and corners were typed too - give one of the two";
    else if (ring.Count < 3)
        cornersWhy = string.Format("a crop shape needs at least three corners, and {0} came", ring.Count);
    // Metres typed for millimetres: a crop nobody could see on the sheet.
    else if (widest / Math.Max(1, view.Scale) < 1.0)
        cornersWhy = string.Format(System.Globalization.CultureInfo.InvariantCulture, "the corners are {0:0.#} mm apart at "
            + "the most, which at 1:{1} is less than 1 mm on the sheet. They are typed in millimetres: 12 metres is 12000",
            widest, Math.Max(1, view.Scale));
    for (var i = 0; i < ring.Count && cornersWhy == null; i++)
    {
        var next = (i + 1) % ring.Count;
        if (ring[i].DistanceTo(ring[next]) <= shortest)
            cornersWhy = string.Format("corners {0} and {1} are the same place", i + 1, next + 1);
        else loopCurves.Add(Line.CreateBound(ring[i], ring[next]));
    }
}
var shapeAsked = loopCurves.Count > 0;

// A schedule or a legend has no crop region to set. `CanBePrinted` is the
// property that separates a drawable view from one that is not, and a template
// is refused because cropping one would reach every view using it.
//
// A SHEET IS REFUSED FIRST, AND `CanBePrinted` IS WHY IT HAD TO BE.
//
// A sheet is the most printable thing in the model, so that test answers TRUE
// for one - it separates drawable from not-drawable, which is a different
// question from *does this have a crop region*. Measured 2026-09-13 on sheet
// `A101` of `Project1 work_ajmal.al`, handed 9 ducts that live in `1 - Mech`:
// **`applied true`, `enclosed 9`, `viewRefused false`**. `CropBoxActive` was
// set and read back as true on the sheet, so even the read-back agreed - it is
// the question that was wrong, not the answer. FRAGMENT-ISSUES rows 20 and 24.
//
// AND THIS ONE REFUSES THE WHOLE SHEET WHERE `hide-elements` AND
// `isolate-elements` REJECT ONLY THE ELEMENTS, WHICH IS A DIFFERENCE ON
// PURPOSE. Those two can be asked to hide or isolate something that genuinely
// lives on the sheet - a text note, a revision cloud, a title block - so
// refusing the view would block a real request, and they drop the off-sheet
// elements instead. A CROP REGION IS NOT LIKE THAT: a sheet has none at all,
// so there is no element, on the sheet or off it, that would make this call
// mean something. There is nothing narrower to refuse than the view.
// VERSION 5: no crop of its own - drawn on paper, or none of the three crop
// settings in its Properties.
var noCropOfItsOwn = view != null && (view.ViewType == ViewType.DraftingView || view.ViewType == ViewType.Legend
    || (view.get_Parameter(BuiltInParameter.VIEWER_CROP_REGION) == null
        && view.get_Parameter(BuiltInParameter.VIEWER_CROP_REGION_VISIBLE) == null
        && view.get_Parameter(BuiltInParameter.VIEWER_ANNOTATION_CROP_ACTIVE) == null));
if (view == null || view is ViewSheet || view.IsTemplate || !view.CanBePrinted || noCropOfItsOwn)
{
    viewRefused = true;
    refused.Add(view == null ? "no view was given"
        : view is ViewSheet ? string.Format("'{0}' is a SHEET - crop the VIEW placed on it, not the sheet", view.Name)
        : view.IsTemplate ? string.Format("'{0}' is a view TEMPLATE - a crop is set on a real view, and cropping a "
            + "template would reach every view using it", view.Name)
        : string.Format("'{0}' ({1}) has no crop region to set{2}", view.Name, view.ViewType,
            view.ViewType == ViewType.DraftingView || view.ViewType == ViewType.Legend
                ? " - it is drawn on paper, not cut from the model" : ""));
}
else if (cornersWhy != null)
{
    viewRefused = true;
    refused.Add(cornersWhy + ". Nothing was changed");
}
else if (shapeAsked)
{
    // ---- VERSION 2: A SHAPED CROP (from SET_VIEW_CROP_TO_SHAPE) ----
    // MILLIMETRES IN, FEET INSIDE (D-71).
    double toleranceMm;
    if (!double.TryParse((joinToleranceMm ?? "").Trim(), System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out toleranceMm) || toleranceMm < 0)
        toleranceMm = -1;
    var joinTolerance = toleranceMm / MillimetresPerFoot;

    if (toleranceMm < 0)
    {
        viewRefused = true;
        refused.Add(string.Format("\"{0}\" is not a join tolerance - millimetres, such as 1", joinToleranceMm));
    }
    else if (loopCurves.Count < 3)
    {
        viewRefused = true;
        refused.Add("a crop shape needs at least three curves forming a closed loop");
    }
    else using (var shaping = new SubTransaction(view.Document))
    {
        // Kept only when the shape was set. On a refusal it is rolled back below,
        // and on a throw by the `using`, so the view is never written to.
        shaping.Start();

        // SWITCH THE CROP ON BEFORE ASKING WHETHER IT CAN BE SHAPED - see the
        // header. The lines further down set the same two parameters AFTER
        // SetCropShape has succeeded, so they can never rescue a view the
        // guard below has turned away.
        view.CropBoxActive = true;
        view.CropBoxVisible = true;

        var manager = view.GetCropRegionShapeManager();
        if (manager == null || !manager.CanHaveShape)
        {
            viewRefused = true;
            refused.Add(string.Format("'{0}' ({1}) cannot take a shaped crop at all", view.Name, view.ViewType));
        }
        else
        {
            // Chain the curves head to tail. The order they arrive in is
            // drawing order, which is not loop order.
            var remaining = new List<Curve>(loopCurves);
            var chain = new List<Curve>();
            chain.Add(remaining[0]);
            remaining.RemoveAt(0);
            var tail = chain[0].GetEndPoint(1);
            var broken = false;

            while (remaining.Count > 0)
            {
                var bestIndex = -1;
                var bestDistance = double.MaxValue;
                var bestReversed = false;
                for (var i = 0; i < remaining.Count; i++)
                {
                    var toStart = tail.DistanceTo(remaining[i].GetEndPoint(0));
                    var toEnd = tail.DistanceTo(remaining[i].GetEndPoint(1));
                    if (toStart < bestDistance) { bestDistance = toStart; bestIndex = i; bestReversed = false; }
                    if (toEnd < bestDistance) { bestDistance = toEnd; bestIndex = i; bestReversed = true; }
                }
                if (bestIndex < 0 || bestDistance > joinTolerance)
                {
                    refused.Add(string.Format("the boundary does not close - the nearest unused curve is {0:0.#} mm "
                        + "away, past the {1:0.#} mm allowed. Lines drawn by eye almost never meet",
                        bestDistance * MillimetresPerFoot, toleranceMm));
                    broken = true;
                    break;
                }
                if (bestDistance > worstGap) worstGap = bestDistance;
                var next = remaining[bestIndex];
                remaining.RemoveAt(bestIndex);
                var ordered = bestReversed ? next.CreateReversed() : next;
                chain.Add(ordered);
                tail = ordered.GetEndPoint(1);
            }

            if (broken) viewRefused = true;
            else
            {
                var closingGap = tail.DistanceTo(chain[0].GetEndPoint(0));
                if (closingGap > worstGap) worstGap = closingGap;
                if (closingGap > joinTolerance)
                {
                    viewRefused = true;
                    refused.Add(string.Format("the loop's two ends are {0:0.#} mm apart, past the {1:0.#} mm allowed - "
                        + "it is an open shape, not a crop boundary", closingGap * MillimetresPerFoot, toleranceMm));
                }
                else
                {
                    try
                    {
                        var loop = CurveLoop.Create(chain);
                        if (!manager.IsCropRegionShapeValid(loop))
                        {
                            viewRefused = true;
                            refused.Add("Revit rejects this loop as a crop shape. It is closed, so the cause is one "
                                + "of the other two: the curves are not all in the view's own plane, or the shape "
                                + "crosses itself");
                        }
                        else
                        {
                            // VERSION 6: IS IT THE VIEW'S OWN RECTANGLE? Read in the
                            // crop box's frame - its X is right on screen and its Y up.
                            // Revit has just said the loop does not cross itself, so one
                            // whose every side lies on a side of its extent IS that
                            // rectangle, whatever points stand on the way. Within 1 mm,
                            // for corners worked out in a turned view and typed round.
                            var plain = manager.Split ? null : view.CropBox;
                            double left = 0, right = 0, bottom = 0, top = 0;
                            if (plain != null)
                            {
                                var near = 1.0 / MillimetresPerFoot;
                                var toView = plain.Transform.Inverse;
                                var starts = chain.Select(c => toView.OfPoint(c.GetEndPoint(0))).ToList();
                                var finishes = chain.Select(c => toView.OfPoint(c.GetEndPoint(1))).ToList();
                                left = starts.Min(p => p.X); right = starts.Max(p => p.X);
                                bottom = starts.Min(p => p.Y); top = starts.Max(p => p.Y);
                                var square = right - left > 4 * near && top - bottom > 4 * near;
                                for (var i = 0; i < chain.Count && square; i++)
                                {
                                    XYZ a = starts[i], b = finishes[i];
                                    square = (Math.Abs(a.X - left) <= near && Math.Abs(b.X - left) <= near)
                                        || (Math.Abs(a.X - right) <= near && Math.Abs(b.X - right) <= near)
                                        || (Math.Abs(a.Y - bottom) <= near && Math.Abs(b.Y - bottom) <= near)
                                        || (Math.Abs(a.Y - top) <= near && Math.Abs(b.Y - top) <= near);
                                }
                                if (!square) plain = null;
                            }

                            if (plain != null)
                            {
                                // The road for elements says why: the box's own frame,
                                // its Z left alone, and a shape taken off first.
                                plain.Min = new XYZ(left, bottom, plain.Min.Z);
                                plain.Max = new XYZ(right, top, plain.Max.Z);
                                var hadShape = manager.ShapeSet;
                                if (hadShape) manager.RemoveCropRegionShape();
                                view.CropBox = plain;
                                view.Document.Regenerate();

                                // THE READ-BACK: a view held to a crop from elsewhere
                                // takes the box without a word.
                                var now = view.CropBox;
                                var asAsked = 1.0 / MillimetresPerFoot;
                                applied = now != null && !view.GetCropRegionShapeManager().ShapeSet
                                    && Math.Abs(now.Min.X - left) <= asAsked && Math.Abs(now.Max.X - right) <= asAsked
                                    && Math.Abs(now.Min.Y - bottom) <= asAsked && Math.Abs(now.Max.Y - top) <= asAsked;
                                if (applied)
                                    findings.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                                        "The outline is square to the view, so the crop is its plain rectangle, {0:0.#} x {1:0.#} mm{2}",
                                        (right - left) * MillimetresPerFoot, (top - bottom) * MillimetresPerFoot,
                                        hadShape ? ". The earlier shaped crop was taken off" : ""));
                                else
                                {
                                    viewRefused = true;
                                    refused.Add(string.Format("'{0}' did not take the rectangle - its crop reads something else "
                                        + "afterwards, as where a scope box sets it. The crop was left as it was", view.Name));
                                }
                            }
                            else
                            {
                                manager.SetCropShape(loop);
                                applied = true;
                                findings.Add(string.Format("The crop is SHAPED, {0} sides", chain.Count));
                            }

                            if (applied)
                            {
                                // A crop on a view with cropping off changes
                                // nothing anybody can see.
                                var cropOn = view.get_Parameter(BuiltInParameter.VIEWER_CROP_REGION);
                                var cropVisible = view.get_Parameter(BuiltInParameter.VIEWER_CROP_REGION_VISIBLE);
                                if (cropOn != null && !cropOn.IsReadOnly) cropOn.Set(1);
                                if (cropVisible != null && !cropVisible.IsReadOnly) cropVisible.Set(1);

                                // Only a gap there was, and never as a refusal (row 5b-2545).
                                if (worstGap * MillimetresPerFoot >= 0.01)
                                    findings.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                                        "The outline did not quite close: the widest gap bridged was {0:0.##} mm. Check the "
                                        + "crop against what was drawn if that sounds larger than a rounding error",
                                        worstGap * MillimetresPerFoot));
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        viewRefused = true;
                        refused.Add(string.Format("Revit refused the loop - {0}", ex.Message));
                    }
                }
            }
        }

        // VERSION 4: switching the crop off again by hand left the view as it was,
        // and Revit still counted it as changed (Revit 2024, 2026-12-27).
        if (applied) shaping.Commit();
        else shaping.RollBack();
    }
}
else if (elements == null || elements.Count == 0)
{
    // VERSION 2: neither road was asked for.
    viewRefused = true;
    refused.Add("nothing to crop to - hand in the elements to crop round, or type the corners of a shape");
}
else
{
    double minX = 0, minY = 0, minZ = 0, maxX = 0, maxY = 0, maxZ = 0;
    var any = false;

    foreach (var element in elements)
    {
        if (element == null) continue;

        // MODEL SPACE, AND THAT IS THE WHOLE POINT.
        //
        // get_BoundingBox(VIEW) returns a box whose Min/Max are expressed in
        // that box's OWN Transform, which this fragment then read as if they
        // were model coordinates - and combined across elements that need not
        // share a transform at all. Passing null asks for the model box with an
        // identity transform, which is the only space in which two elements'
        // extents can honestly be merged.
        //
        // Found 2026-09-17 by the owner LOOKING AT THE SCREEN: the crop landed
        // "only one side and very less", and the selected wall was outside it.
        // Nothing in the reply could have said so - see the note at the bottom.
        var box = element.get_BoundingBox(null);
        if (box == null)
        {
            noGeometry.Add(element.Id);
            continue;
        }

        if (!any)
        {
            minX = box.Min.X; minY = box.Min.Y; minZ = box.Min.Z;
            maxX = box.Max.X; maxY = box.Max.Y; maxZ = box.Max.Z;
            any = true;
        }
        else
        {
            if (box.Min.X < minX) minX = box.Min.X;
            if (box.Min.Y < minY) minY = box.Min.Y;
            if (box.Min.Z < minZ) minZ = box.Min.Z;
            if (box.Max.X > maxX) maxX = box.Max.X;
            if (box.Max.Y > maxY) maxY = box.Max.Y;
            if (box.Max.Z > maxZ) maxZ = box.Max.Z;
        }

        enclosed++;
    }

    if (!any)
    {
        // Nothing measurable. The existing crop is LEFT ALONE rather than
        // replaced with a degenerate region, which would show an empty drawing.
        viewRefused = true;
        refused.Add("none of the elements has a box to crop round, so the crop was left as it was");
    }
    else
    {
        var margin = marginMm / MillimetresPerFoot;

        // A CROP BOX IS READ IN ITS OWN TRANSFORM, NEVER IN MODEL COORDINATES.
        //
        // `new BoundingBoxXYZ()` carries an IDENTITY transform. Handing model
        // X/Y/Z to a box like that and assigning it to view.CropBox puts the
        // crop wherever the view's real transform happens to send those
        // numbers - which on a plan view is somewhere else entirely. The view
        // reports CropBoxActive true afterwards either way, so the fragment
        // said `applied true, enclosed 7` while cropping the wrong place.
        //
        // The view's OWN box is taken here and only its Min/Max are moved, so
        // whatever transform the view carries is preserved rather than
        // replaced.
        var region = view.CropBox;
        var toCrop = region.Transform.Inverse;

        // ALL EIGHT CORNERS, because the transform can rotate. Sending only the
        // two opposite corners through it gives the box's diagonal in crop
        // space rather than its extent, and a rotated view would crop to
        // something smaller than what was asked for - narrowing on one side,
        // which is exactly how this was spotted.
        var boxCorners = new List<XYZ>
        {
            new XYZ(minX, minY, minZ), new XYZ(maxX, minY, minZ),
            new XYZ(minX, maxY, minZ), new XYZ(maxX, maxY, minZ),
            new XYZ(minX, minY, maxZ), new XYZ(maxX, minY, maxZ),
            new XYZ(minX, maxY, maxZ), new XYZ(maxX, maxY, maxZ)
        };

        var first = toCrop.OfPoint(boxCorners[0]);
        double cropMinX = first.X, cropMinY = first.Y;
        double cropMaxX = first.X, cropMaxY = first.Y;

        foreach (var corner in boxCorners)
        {
            var local = toCrop.OfPoint(corner);
            if (local.X < cropMinX) cropMinX = local.X;
            if (local.Y < cropMinY) cropMinY = local.Y;
            if (local.X > cropMaxX) cropMaxX = local.X;
            if (local.Y > cropMaxY) cropMaxY = local.Y;
        }

        // Z IS LEFT EXACTLY AS THE VIEW HAD IT, and that is deliberate. On a
        // plan view the crop box's Z is the view DEPTH - the front and back
        // clipping planes - not the height of anything being enclosed. Writing
        // the elements' own Z into it clips the view to the thickness of what
        // was selected, which is a second way to make the very thing you asked
        // to see disappear.
        region.Min = new XYZ(cropMinX - margin, cropMinY - margin, region.Min.Z);
        region.Max = new XYZ(cropMaxX + margin, cropMaxY + margin, region.Max.Z);

        // A SHAPED CROP OUTRANKS THE BOX, AND SETTING THE BOX UNDER ONE DOES
        // NOTHING AT ALL.
        //
        // If a shaped crop is on this view - version 2's boundary road, or SET_VIEW_CROP_TO_SHAPE before it -
        // Revit follows the SHAPE and the rectangle written below is simply
        // ignored - silently. The view keeps the old outline at the old size, so
        // every margin asked for lands nowhere, while CropBoxActive still reads
        // back true and this fragment still reports `applied true`.
        //
        // FOUND 2026-09-17, AND ONLY BY LOOKING. Six runs at 500 mm and 3000 mm
        // all reported success on a view whose crop never moved off 8800 x 6800
        // - the outline of the room a shaped crop had been set to earlier. The
        // owner saw one wall at the left edge and 27 missing, and said so; no
        // number in any reply could have.
        //
        // The shape is removed rather than refused, because the caller asking
        // for a rectangle with a margin has said plainly which of the two they
        // want.
        var shapeManager = view.GetCropRegionShapeManager();
        if (shapeManager != null && shapeManager.ShapeSet)
        {
            shapeManager.RemoveCropRegionShape();
        }

        view.CropBox = region;
        view.CropBoxActive = true;
        view.CropBoxVisible = true;

        // NOT EVIDENCE THAT THE CROP IS IN THE RIGHT PLACE, and it never was.
        // CropBoxActive reads back true whatever region was written, so this
        // says the crop is ON and nothing more. `enclosed` counts what was
        // MEASURED, not what ended up inside. Neither could see the defect
        // above, and a person looking at the view found it in seconds.
        applied = view.CropBoxActive;
    }
}
