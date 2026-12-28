// NOT STANDALONE. Assumes `doc`, `run`, `symbol`, `spacingMm` and
// `startOffsetMm` are in scope; leaves `placed`, `leftoverMm`, `refused`,
// `onLevel` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16), so a run full of hangers is one
// undo.
//
// VERSION 2 (2026-12-28, FRAGMENT-ISSUES rows 5b-2640 and 5b-2641), all seen on
// Revit 2024:
//   - A SPACING THAT FITS EXACTLY FITS. 5000 mm less 500 at each end is four
//     spaces of 1000, and 4 were placed with "1000 mm left over": the length
//     comes back out of feet a hair under. The count allows a hundredth of a mm.
//   - EACH ONE STANDS AT THE RUN'S HEIGHT, OR THE ANSWER SAYS WHERE IT STANDS. A
//     family placed on a level ignored the point's height and stood on the
//     floor, with no word. Its height is written now, and read back.
//   - NEVER SEVERAL ON ONE SPOT. Up a riser those families came out on top of
//     each other and were told as placed. That is taken back and refused.
//   - A FAILURE HALF WAY LEAVES NOTHING. The answer said the transaction undid
//     the ones already made, and the call was kept with them.
//
// VERSION 3 (2026-12-28, row 5b-2641, run on Revit 2024): WHERE A PIECE STANDS IS ITS
// LOCATION POINT. Version 2 read its transform's origin, and told desks that stood
// exactly on the run as beside it.
//
// VERSION 4 (2026-12-28, row 5b-2934): EACH ONE IS ON A LEVEL. The call that takes a
// point alone leaves the piece with no level, and no schedule or filter by level shows
// it. It is given the run's own level, or, with none, the nearest one at or below its
// point, and Revit is asked for the height less that level's own. Where it stands is
// read back; one that is off is moved, and one that will not stand there on a level
// is placed as version 3 did if that stands nearer, with NO LEVEL and why in `onLevel`.
//
// THE SPACING IS NOT STRETCHED TO FIT. A 7.3 m run at 2 m centres takes four
// and leaves 1.3 m over. Quietly using 1.825 m to come out even is a DIFFERENT
// instruction, and it is how a support ends up somewhere the drawing says it is
// not. The leftover is reported and the decision stays with whoever asked.
//
// WHAT IS PLACED IS NOT HOSTED ON THE RUN. These are point-placed instances
// standing where the run is today; move the duct and they stay behind. Revit's
// own hanger families behave the same way and it surprises people every time,
// so it is in the read-back rather than left to be discovered.

const double MillimetresPerFoot = 304.8;
// A length that went into feet and back can read a hair under itself.
const double HairMm = 0.01;
// How far off its point one may stand and still be there.
const double CloseMm = 1.0;

var placed = new List<ElementId>();
var leftoverMm = 0.0;
string refused = null;
var onLevel = new List<string>();
var findings = new List<string>();

var location = run == null ? null : run.Location as LocationCurve;
var curve = location == null ? null : location.Curve;

if (run == null || symbol == null)
{
    refused = "A run and a family type are both needed - name the element to follow and the "
        + "family to place along it. Nothing placed";
}
else if (curve == null)
{
    refused = string.Format("{0} is not placed along a line or a curve, so there is nothing to "
        + "distribute along. Nothing placed", run.Name);
}
else if (spacingMm <= 0)
{
    refused = string.Format("A spacing above zero is needed - {0} mm was given. Nothing placed",
        spacingMm);
}
else
{
    var lengthFeet = curve.Length;
    var lengthMm = lengthFeet * MillimetresPerFoot;
    var offsetMm = startOffsetMm < 0 ? 0 : startOffsetMm;

    if (offsetMm * 2 >= lengthMm)
    {
        refused = string.Format("A start offset of {0:0} mm at each end leaves nothing of a "
            + "{1:0} mm run to place along. Nothing placed", offsetMm, lengthMm);
    }
    else
    {
        var usableMm = lengthMm - offsetMm * 2;
        var intervals = (int)Math.Floor((usableMm + HairMm) / spacingMm);
        var count = intervals + 1;
        leftoverMm = usableMm - intervals * spacingMm;
        if (leftoverMm < HairMm) leftoverMm = 0.0;

        var made = new List<FamilyInstance>();
        var askedAt = new List<XYZ>();

        // ---- WHICH LEVEL (version 4) -----------------------------------------
        // One entry for each piece: the level it was put on, or null, and why.
        var putOn = new List<Level>();
        var whyLevel = new List<string>();
        Level ownLevel = null;
        try
        {
            var given = run.get_Parameter(BuiltInParameter.RBS_START_LEVEL_PARAM);
            ownLevel = given == null ? null : doc.GetElement(given.AsElementId()) as Level;
            if (ownLevel == null) ownLevel = doc.GetElement(run.LevelId) as Level;
        }
        catch (Exception) { }
        var levels = new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<Level>().ToList();
        Func<XYZ, Level> levelFor = point => ownLevel ?? levels.Where(each => each.ProjectElevation <= point.Z + 0.0003)
            .OrderByDescending(each => each.ProjectElevation).FirstOrDefault();

        var making = new SubTransaction(doc);
        try
        {
            making.Start();
            if (!symbol.IsActive) { symbol.Activate(); doc.Regenerate(); }

            for (var i = 0; i < count; i++)
            {
                var alongMm = offsetMm + i * spacingMm;
                var alongFeet = alongMm / MillimetresPerFoot;

                // Normalised so it works for any curve, not only a straight line.
                var parameter = alongFeet / lengthFeet;
                if (parameter < 0) parameter = 0;
                if (parameter > 1) parameter = 1;

                var point = curve.Evaluate(parameter, true);

                var level = levelFor(point);
                var why = ownLevel != null ? "the run's own level"
                    : level != null ? "the nearest level at or below it - the run has none of its own"
                    : "the run has no level of its own and none stands at or below it";
                FamilyInstance instance = null;
                if (level != null)
                {
                    try
                    {
                        // The height is counted FROM the level given.
                        instance = doc.Create.NewFamilyInstance(new XYZ(point.X, point.Y,
                            point.Z - level.ProjectElevation), symbol, level, StructuralType.NonStructural);
                        if (instance == null) why = "Revit placed nothing on " + level.Name;
                    }
                    catch (Exception ex)
                    {
                        why = "Revit would not place it on " + level.Name + " - " + ex.Message.TrimEnd('.', ' ');
                    }
                }
                if (instance == null)
                {
                    level = null;
                    instance = doc.Create.NewFamilyInstance(point, symbol, StructuralType.NonStructural);
                }

                if (instance == null) continue;
                made.Add(instance);
                askedAt.Add(point);
                putOn.Add(level);
                whyLevel.Add(why);
            }
            doc.Regenerate();

            // ---- THE HEIGHT, WHERE REVIT DID NOT PUT IT ALREADY ------------------
            // WHERE ONE STANDS IS ITS LOCATION POINT, never its transform's origin
            // (version 3): a family whose origin planes were moved has the two
            // apart, and desks exactly on the run were told as beside it. The
            // transform is read only where there is no location point - and for a
            // height the location point did not follow when it was written.
            Func<FamilyInstance, XYZ> bodyOf = instance => instance.GetTransform().Origin;
            Func<FamilyInstance, XYZ> pointOf = instance =>
            {
                var at = instance.Location as LocationPoint;
                return at == null ? bodyOf(instance) : at.Point;
            };
            var firstPoint = made.Select(instance => pointOf(instance)).ToList();
            var firstBody = made.Select(instance => bodyOf(instance)).ToList();
            Func<int, XYZ> standsAt = i =>
            {
                var point = pointOf(made[i]);
                var body = bodyOf(made[i]);
                foreach (var z in new[] { point.Z, firstPoint[i].Z + body.Z - firstBody[i].Z, body.Z })
                    if (Math.Abs(z - askedAt[i].Z) * MillimetresPerFoot <= CloseMm) return new XYZ(point.X, point.Y, z);
                return point;
            };
            Action<IEnumerable<int>> raise = which =>
            {
                var written = false;
                foreach (var i in which)
                {
                    var climb = askedAt[i].Z - standsAt(i).Z;
                    if (Math.Abs(climb) * MillimetresPerFoot <= CloseMm) continue;
                    foreach (var id in new[] { BuiltInParameter.INSTANCE_ELEVATION_PARAM,
                                               BuiltInParameter.INSTANCE_FREE_HOST_OFFSET_PARAM })
                    {
                        var height = made[i].get_Parameter(id);
                        if (height == null || height.IsReadOnly || height.StorageType != StorageType.Double) continue;
                        // What it holds now, moved by how far off it stands: right
                        // whatever level the family was put on. One that will not
                        // take it is found by the read-back below.
                        try { if (height.Set(height.AsDouble() + climb)) { written = true; break; } }
                        catch (Exception) { continue; }
                    }
                }
                if (written) doc.Regenerate();
            };
            raise(Enumerable.Range(0, made.Count));

            // ---- ON ITS LEVEL AND OFF ITS POINT (version 4) ----------------------
            // Moved there; one that will not go is placed as version 3 did too, and
            // the nearer is kept, so a level never costs a piece its place.
            Func<List<int>> strays = () => Enumerable.Range(0, made.Count).Where(i => putOn[i] != null
                && standsAt(i).DistanceTo(askedAt[i]) * MillimetresPerFoot > CloseMm).ToList();
            var astray = strays();
            foreach (var i in astray)
            {
                try { ElementTransformUtils.MoveElement(doc, made[i].Id, askedAt[i] - standsAt(i)); }
                catch (Exception) { }
            }
            if (astray.Count > 0)
            {
                doc.Regenerate();
                astray = strays();
            }
            var offOnLevel = astray.ToDictionary(i => i, i => standsAt(i).DistanceTo(askedAt[i]));
            var onItsLevel = astray.ToDictionary(i => i, i => made[i]);
            var startedAt = astray.ToDictionary(i => i, i => Tuple.Create(firstPoint[i], firstBody[i]));
            foreach (var i in astray)
                made[i] = doc.Create.NewFamilyInstance(askedAt[i], symbol, StructuralType.NonStructural);
            if (astray.Count > 0)
            {
                doc.Regenerate();
                foreach (var i in astray)
                {
                    firstPoint[i] = pointOf(made[i]);
                    firstBody[i] = bodyOf(made[i]);
                }
                raise(astray);
            }
            foreach (var i in astray)
            {
                // The nearer of the two is kept. A family that stands on the floor
                // whatever it is asked is on the floor of its own level, not at 0.
                if (standsAt(i).DistanceTo(askedAt[i]) + CloseMm / MillimetresPerFoot < offOnLevel[i])
                {
                    whyLevel[i] = string.Format("placed on {0} it stands {1:0.#} mm off its point and would not move there",
                        putOn[i].Name, offOnLevel[i] * MillimetresPerFoot);
                    putOn[i] = null;
                    doc.Delete(onItsLevel[i].Id);
                }
                else
                {
                    doc.Delete(made[i].Id);
                    made[i] = onItsLevel[i];
                    firstPoint[i] = startedAt[i].Item1;
                    firstBody[i] = startedAt[i].Item2;
                }
            }
            if (astray.Count > 0) doc.Regenerate();

            // ---- READ BACK WHERE EACH ONE STANDS ---------------------------------
            var stands = Enumerable.Range(0, made.Count).Select(i => standsAt(i)).ToList();
            Func<double, string> mm = feet => (feet * MillimetresPerFoot).ToString("0.#",
                System.Globalization.CultureInfo.InvariantCulture);
            Func<IEnumerable<XYZ>, string> heights = points =>
            {
                var low = points.Min(p => p.Z);
                var high = points.Max(p => p.Z);
                return (high - low) * MillimetresPerFoot <= CloseMm ? mm(low) + " mm" : mm(low) + " to " + mm(high) + " mm";
            };

            var onOneSpot = 0;
            for (var i = 1; i < stands.Count; i++)
                for (var j = 0; j < i; j++)
                    if (stands[i].DistanceTo(stands[j]) * MillimetresPerFoot <= CloseMm
                        && askedAt[i].DistanceTo(askedAt[j]) * MillimetresPerFoot > CloseMm)
                    { onOneSpot++; break; }

            if (made.Count == 0)
            {
                refused = string.Format("Revit placed none of the {0} asked for. Nothing placed", count);
            }
            else if (onOneSpot > 0)
            {
                refused = string.Format("Nothing was placed. The run climbs from {0} mm to {1} mm and '{2}' does not "
                    + "take the height of its point: {3} of the {4} would stand on a spot another one is on, at {5}. "
                    + "Revit gave no height on it that could be set. Use a family that is placed on a face or a work "
                    + "plane, or one that carries Elevation from Level",
                    mm(askedAt.Min(p => p.Z)), mm(askedAt.Max(p => p.Z)), symbol.Name, onOneSpot, made.Count,
                    heights(stands));
            }
            else
            {
                findings.Add(string.Format("{0} of {1} placed at {2:0.#} mm centres along a {3:0} mm run, "
                    + "starting {4:0} mm in. {5}",
                    made.Count, count, spacingMm, lengthMm, offsetMm,
                    leftoverMm > 0
                        ? string.Format("{0:0.#} mm is left over at the far end and the spacing was NOT "
                            + "stretched to absorb it", leftoverMm)
                        : "The spacing fits exactly - nothing is left over"));

                var all = Enumerable.Range(0, made.Count).ToList();
                var offHeight = all.Where(i => Math.Abs(askedAt[i].Z - stands[i].Z) * MillimetresPerFoot
                    > CloseMm).ToList();
                var offPlan = all.Where(i => new XYZ(askedAt[i].X - stands[i].X, askedAt[i].Y - stands[i].Y, 0)
                    .GetLength() * MillimetresPerFoot > CloseMm).ToList();
                if (offHeight.Count == 0)
                    findings.Add("Read back, they stand at " + heights(stands) + ", the height of the run's centre line");
                else
                    findings.Add(string.Format("{0} of {1} do NOT stand at the run's height: they are at {2} and the "
                        + "run's centre line is at {3} there. Revit gave no height on '{4}' that could be set, so "
                        + "raise them by hand or use a family placed on a face. Ids {5}",
                        offHeight.Count, made.Count, heights(offHeight.Select(i => stands[i])),
                        heights(offHeight.Select(i => askedAt[i])), symbol.Name,
                        string.Join(", ", offHeight.Select(i => made[i].Id.ToString()))));
                if (offPlan.Count > 0)
                    findings.Add(string.Format("{0} of {1} do not stand on the run in plan. Revit put them beside "
                        + "their points: ids {2}", offPlan.Count, made.Count,
                        string.Join(", ", offPlan.Select(i => made[i].Id.ToString()))));

                // Read off each piece, never taken from what was asked.
                var ofLevel = new List<string>();
                foreach (var i in all)
                {
                    var on = doc.GetElement(made[i].LevelId) as Level;
                    ofLevel.Add(on == null ? "NO LEVEL" : on.Name);
                    onLevel.Add(on == null
                        ? string.Format("{0}: NO LEVEL - {1}. No schedule or filter by level will show it", made[i].Id,
                            putOn[i] == null ? whyLevel[i] : "Revit gave it none")
                        : string.Format("{0}: {1} - {2}", made[i].Id, on.Name,
                            putOn[i] != null && on.Id == putOn[i].Id ? whyLevel[i] : "the level Revit gave it"));
                }
                findings.Add("By level: " + string.Join(", ", ofLevel.GroupBy(name => name)
                    .Select(group => group.Count() + " on " + group.Key)) + ". Each one's is in `onLevel`");

                if (made.Count < count)
                    findings.Add(string.Format("{0} of them did not come back as elements. Revit refused "
                        + "those placements and the rest continued", count - made.Count));

                findings.Add("These are NOT hosted on the run. They stand where it is today, and "
                    + "moving the run leaves them behind");

                // LAST, so nothing after it can fail with the pieces kept.
                making.Commit();
                foreach (var instance in made) placed.Add(instance.Id);
            }
        }
        catch (Exception ex)
        {
            placed.Clear();
            onLevel.Clear();
            findings.Clear();
            refused = string.Format("Placing along the run failed after {0}: {1}. The ones already made were "
                + "taken back. Nothing placed", made.Count, ex.Message);
        }
        if (making.HasStarted() && !making.HasEnded()) making.RollBack();
        if (refused != null) leftoverMm = 0.0;
    }
}
if (refused != null) findings.Add(refused);
