// NOT STANDALONE. Assumes `doc`, `elements`, `offset`, `toLevels`,
// `turnDegrees`, `turnCentreMm`, `toWorkset`, `count`, `spacingMm` and
// `sweepDegrees` are in scope; leaves `copies`, `notCopied`, `copiedTo`,
// `onWorksets`, `refused`, `copiesEach`, `stepDegrees` and `findings` behind.
//
// VERSION 8 (2026-12-28, rows 5b-2975 and 5b-2976) - COPIES OF DUCTS AND PIPES. One
// that lost its system in Revit's copy is set back to its original's, and copies left
// with open ends are named, both in `findings`. The copying itself is version 7's.
//
// VERSION 5 (2026-11-01) - ARRAY_ELEMENTS_RADIAL MERGED IN. `sweepDegrees`
// copies the set ROUND A POINT - bollards round a turning head, seats round a
// table - `count` positions in all, the original the first, about a vertical
// axis through `turnCentreMm`. A full circle divides the sweep by the count, a
// part sweep by the count less one, and `stepDegrees` says the angle. Kept
// from that card: the full-circle rule, the count as the total, the set copied
// together, every copy counted from the model. The SAFER rule kept in each
// conflict: a sweep over 360 is refused (that card read 720 as a full circle
// and stood half its copies on the others), a copy Revit will not bring round
// takes the whole call back (that card left it on top of the original), the
// copies are made a kilometre aside first (the level path's measured join
// lesson), and a sweep with no centre is refused rather than turned about the
// set's own middle. Left out ("none"), version 4 exactly.
//
// VERSION 4 (2026-11-01) - ARRAY_ELEMENTS MERGED IN. Copied by the offset,
// the set can now be REPEATED - an even run along a direction, diffusers down
// a corridor:
//
//   count       how many there are AFTERWARDS, THE ORIGINAL INCLUDED - eight
//               is the original and seven copies, as Revit's own array counts.
//               Left out it is 2: one copy, version 3 exactly. 1 or less is an
//               array of nothing and is refused.
//   spacingMm   the pitch in millimetres. Given, `offset` is read as a
//               DIRECTION only - NORMALISED, its length ignored - so a
//               direction typed as the vector between two points 12 m apart
//               does not multiply the pitch by twelve. Left out, `offset`
//               itself is the step.
//
// THE SET IS COPIED TOGETHER AT EVERY STEP - the safer of the two cards'
// rules. ARRAY_ELEMENTS copied element by element, which breaks the
// relationships between them: a duct and its fitting arrive unconnected. Here
// each step is one CopyElements call over the whole set, as the offset copy
// always was, and a step Revit copies fewer for is counted in `notCopied`.
//
// A PLAIN COPY, NOT A REVIT ARRAY ELEMENT. A real Array is a constrained group
// that stays linked and renumbers itself; these copies are independent.
//
// A count or a pitch is applied only when copying by the offset; onto levels
// either is refused rather than ignored.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). `offset` is in internal FEET.
//
// WHICH WORKSET THE COPIES GO ON (version 3, 2026-10-17, FRAGMENT-ISSUES
// 5b-860). Revit puts every copy on the ACTIVE workset, whatever workset its
// original is on. Seen 2026-10-15 on a BIM 360 project in Revit 2020:
// builders-work openings copied from instances on BHVD_BW_WALL_OPENING landed
// on the active workset and had to be moved with SET_ELEMENT_WORKSET after.
//
//   toWorkset "active"  Revit's own way - version 2, line for line. It is what
//                       a call that leaves toWorkset out is read as (the
//                       card's `absent: active`), so no workset is read or
//                       written and `onWorksets` stays empty.
//   toWorkset "source"  each copy on the workset of the element it is a copy
//                       of. "same", "own" and "original" say the same.
//   any other text      every copy on the user workset of that name - case and
//                       extra spaces forgiven. A name in double quotes is
//                       always a name, for a workset called "Source".
//
// Both paths copy exactly as version 2 does. Onto a NAMED workset the copy is
// made with that workset active, as a modeller would, and the active workset
// put back after. For "source" each copy's workset parameter is given its
// original's value, the way SET_ELEMENT_WORKSET writes it. Every copy's
// workset is then read back from the model. A copy whose workset Revit will
// not let be set - a curtain panel, a mullion, something drawn in a view -
// follows its host or its view and is counted as such, never written.
//
// TWO WAYS TO COPY, CHOSEN BY `toLevels` (version 2, 2026-10-13, FRAGMENT-ISSUES
// 5b-460):
//
//   toLevels blank   copy once, by `offset` - version 1, line for line. The
//                    block below that does it is version 1's code unchanged.
//   toLevels named   Revit's Paste Aligned > Selected Levels: one copy on each
//                    level named, standing over the originals in plan, each one
//                    BELONGING to its level, and optionally turned a further
//                    `turnDegrees` per level about a plan point.
//
// WHY THERE IS NO POSITION CHECK IN THE OFFSET PATH, WHEN THE MOVE AND ROTATE
// FRAGMENTS ARE ALMOST ENTIRELY POSITION CHECKS.
//
// Those two call an API that returns NOTHING and can silently do nothing. This
// one returns the ids it created. A copy that did not happen is simply absent
// from that list, so the evidence arrives with the answer and a before-and-after
// comparison would be measuring something already known.
//
// The count is still checked rather than assumed equal: `notCopied` is the
// difference. Revit can return fewer than it was given - an element that cannot
// be duplicated is dropped without complaint - and a caller that assumed one
// copy per element would then pair up the wrong ids downstream.
//
// COPYING IS NOT MOVING, and the whole set is copied in ONE call on purpose.
// Copying elements one at a time breaks the relationships between them: a duct
// and its fitting copied separately arrive unconnected, where copying both
// together preserves the join. That is why this takes a list rather than
// looping - and why the level path still copies the whole set once per level.

var copies = new List<ElementId>();
var notCopied = 0;
var copiedTo = "";
var onWorksets = "";
string refused = null;
// VERSION 4, from ARRAY_ELEMENTS: copies of each element - count less the
// original.
var copiesEach = 0;

var source = new List<ElementId>();
foreach (var element in elements)
{
    if (element != null) source.Add(element.Id);
}

var levelsText = (toLevels ?? "").Trim();
var turnText = (turnDegrees ?? "").Trim();
var centreText = (turnCentreMm ?? "").Trim();

// A TURN IS READ THE SAME WAY ON BOTH PATHS, so "0" means no turn on either.
// A degree sign or the word typed after the number is forgiven; anything else
// that is not a number is refused, because a turn that silently read as zero
// is a tower that silently did not twist.
double turn = 0;
string turnProblem = null;
if (turnText.Length > 0)
{
    var bare = turnText.Replace("°", " ").ToLowerInvariant()
        .Replace("degrees", " ").Replace("degree", " ").Replace("deg", " ").Trim();
    if (!double.TryParse(bare, System.Globalization.NumberStyles.Float,
                         System.Globalization.CultureInfo.InvariantCulture, out turn)
        || double.IsNaN(turn) || double.IsInfinity(turn))
    {
        turnProblem = "\"" + turnText + "\" is not an angle. Type the turn in degrees as a number - "
            + "2.8125, or -5 to turn clockwise - or leave it blank for no turn.";
        turn = 0;
    }
}

// ----------------------------------------------------------------------
// VERSION 3 - THE WORKSET, read once here and used by both paths below.
// `worksetMode` stays null for "active" or blank, and then nothing below it
// runs: no workset is read, none is written, `onWorksets` stays empty.
//
// NO WORKSET IS EVER READ AS A NUMBER. A workset is a WorksetId, compared
// with ==; the integer ELEM_PARTITION_PARAM is only ever written with the
// integer the ORIGINAL's own ELEM_PARTITION_PARAM holds - the value
// SET_ELEMENT_WORKSET reads and writes. So "source" needs no number, and a
// NAMED workset is reached the way a modeller reaches it in Revit: it is made
// the active workset for the copy, and the active workset put back after.
// ----------------------------------------------------------------------
var worksetText = (toWorkset ?? "").Trim();
string worksetMode = null;              // null, "source" or "named"
string worksetProblem = null;
var worksetNamed = WorksetId.InvalidWorksetId;
var worksetNames = new Dictionary<WorksetId, string>();
{
    var quoted = worksetText.Length >= 2 && worksetText.StartsWith("\"") && worksetText.EndsWith("\"");
    var word = string.Join(" ", worksetText.ToLowerInvariant()
        .Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries));
    if (word.EndsWith(" workset")) word = word.Substring(0, word.Length - " workset".Length);
    if (word.StartsWith("the ")) word = word.Substring(4);
    if (word.StartsWith("its ")) word = word.Substring(4);

    if (!quoted && (word.Length == 0 || word == "active"))
    {
        // VERSION 2: Revit's own - every copy on the active workset.
    }
    else if (!doc.IsWorkshared)
    {
        // A VALUE THAT WOULD BE IGNORED IS REFUSED INSTEAD - the same rule as
        // the turn. With no worksets the copies would be made and the workset
        // asked for silently never applied.
        worksetProblem = "This model is not workshared, so there is no workset to put the copies on - leave the "
            + "workset out and they are copied as before.";
    }
    else
    {
        var userWorksets = new FilteredWorksetCollector(doc).OfKind(WorksetKind.UserWorkset).ToWorksets();
        foreach (var workset in userWorksets) worksetNames[workset.Id] = workset.Name;

        if (!quoted && (word == "source" || word == "same" || word == "own" || word == "original"))
        {
            worksetMode = "source";
        }
        else
        {
            var wanted = quoted ? worksetText.Substring(1, worksetText.Length - 2) : worksetText;
            var key = string.Join(" ", wanted.ToLowerInvariant()
                .Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries));
            var match = userWorksets.FirstOrDefault(w => string.Join(" ", w.Name.ToLowerInvariant()
                .Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)) == key);
            if (match != null && !match.IsOpen)
            {
                // A CLOSED workset cannot be the active one, and copies put on
                // it would vanish from every view - so it is said, not done.
                worksetProblem = "\"" + match.Name + "\" is closed in this session - open it (Collaborate > "
                    + "Worksets) and ask again, or the copies would sit where Revit does not show them.";
            }
            else if (match != null)
            {
                worksetNamed = match.Id;
                worksetMode = "named";
            }
            else
            {
                var known = worksetNames.Values.OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();
                worksetProblem = "This model has no user workset named \"" + wanted + "\". Its user worksets: "
                    + (known.Count == 0 ? "none" : string.Join(", ", known.Take(40)))
                    + (known.Count > 40 ? " and " + (known.Count - 40) + " more" : "")
                    + ". Or type source for each copy on its own original's workset.";
            }
        }
    }
}

// THE ACTIVE WORKSET WHEN THE CALL STARTED - named in the answer, and put
// back after every copy onto a named workset.
var worksetActive = worksetMode != null ? doc.GetWorksetTable().GetActiveWorksetId() : WorksetId.InvalidWorksetId;

Func<WorksetId, string> worksetName = id =>
{
    string name;
    if (worksetNames.TryGetValue(id, out name)) return name;
    var other = id == WorksetId.InvalidWorksetId ? null : doc.GetWorksetTable().GetWorkset(id);
    return other != null ? other.Name : "no workset";
};

// A COPY ONTO A NAMED WORKSET IS MADE WITH THAT WORKSET ACTIVE - Revit puts
// every copy, and everything that rides with it, on the active workset. Put
// back whatever happens to the copy. Any other mode copies exactly as before.
Func<Func<ICollection<ElementId>>, ICollection<ElementId>> copyOnWorkset = copy =>
{
    if (worksetMode != "named" || worksetNamed == worksetActive) return copy();
    var table = doc.GetWorksetTable();
    table.SetActiveWorksetId(worksetNamed);
    try { return copy(); }
    finally { table.SetActiveWorksetId(worksetActive); }
};

// "source": THE COPY'S WORKSET, WRITTEN - for every copy in `made`, while each
// copy still stands `dx, dy` in plan from its original. Read back for all of
// them at the end (onWorksets).
var worksetWanted = new Dictionary<ElementId, WorksetId>();
var worksetFollowers = new List<string>();
var worksetUnmatched = new List<string>();
List<Element> worksetPool = null;

Func<Element, string> worksetCategory = element =>
    element.Category != null ? element.Category.Name : element.GetType().Name;

// WHERE AN ELEMENT IS IN PLAN - its point, both ends of its line, or its box -
// to tell two copies of one type apart when their originals sit on different
// worksets. Plan only: a copy by an upward vector can leave a wall where it
// was (measured 2026-10-14, see ONTO LEVELS below), and onto levels each copy
// is a storey up.
Func<Element, List<XYZ>> worksetMarks = element =>
{
    var marks = new List<XYZ>();
    var at = element.Location as LocationPoint;
    var along = element.Location as LocationCurve;
    if (at != null) marks.Add(at.Point);
    else if (along != null && along.Curve != null)
    {
        marks.Add(along.Curve.GetEndPoint(0));
        marks.Add(along.Curve.GetEndPoint(1));
    }
    else
    {
        var box = element.get_BoundingBox(null);
        if (box != null) { marks.Add(box.Min); marks.Add(box.Max); }
    }
    return marks;
};

Action<ICollection<ElementId>, double, double> putOnWorksets = (made, dx, dy) =>
{
    if (worksetMode == null || made == null) return;
    doc.Regenerate();

    if (worksetMode == "named")
    {
        // Made on it already (copyOnWorkset). Only the read-back is owed.
        foreach (var id in made) worksetWanted[id] = worksetNamed;
        return;
    }

    // EVERY ELEMENT A COPY CAN BE A COPY OF - each one given, and what Revit
    // copies with it: a door in a given wall, a curtain panel, a nested part.
    // Read once, before anything is written. Only one whose own workset
    // parameter holds a value can lend it to its copy.
    if (worksetPool == null)
    {
        worksetPool = new List<Element>();
        var seen = new HashSet<ElementId>();
        foreach (var element in elements)
        {
            if (element == null) continue;
            var family = new List<ElementId> { element.Id };
            family.AddRange(element.GetDependentElements(new ElementIsElementTypeFilter(true)));
            foreach (var id in family)
            {
                if (!seen.Add(id)) continue;
                var member = doc.GetElement(id);
                if (member == null || !worksetNames.ContainsKey(doc.GetWorksetId(id))) continue;
                var held = member.get_Parameter(BuiltInParameter.ELEM_PARTITION_PARAM);
                if (held != null && held.StorageType == StorageType.Integer && held.HasValue) worksetPool.Add(member);
            }
        }
    }

    const double samePlan = 2.0 / 304.8;
    foreach (var id in made)
    {
        var copy = doc.GetElement(id);
        if (copy == null) continue;
        var parameter = copy.get_Parameter(BuiltInParameter.ELEM_PARTITION_PARAM);
        if (parameter == null || parameter.StorageType != StorageType.Integer || parameter.IsReadOnly)
        {
            // FOLLOWS ITS HOST OR ITS VIEW - Revit decides its workset.
            worksetFollowers.Add(worksetCategory(copy));
            continue;
        }

        // ITS ORIGINAL. When every original is on one workset - the usual
        // case, and the BHVD_BW_WALL_OPENING one - any of them answers for
        // every copy. Otherwise its original is found: the same category and
        // type, and where that is not enough to name one workset, the same
        // place in plan less the step. A copy of a kind no original is (a
        // sketch plane, a grid line) is left where Revit made it and counted;
        // two originals on different worksets that it could be a copy of are
        // never guessed between.
        var candidates = worksetPool;
        if (worksetPool.Select(o => doc.GetWorksetId(o.Id)).Distinct().Count() > 1)
        {
            candidates = worksetPool.Where(o => o.GetTypeId() == copy.GetTypeId()
                && worksetCategory(o) == worksetCategory(copy)).ToList();
            if (candidates.Count == 0)
            {
                worksetUnmatched.Add(worksetCategory(copy));
                continue;
            }
            if (candidates.Select(o => doc.GetWorksetId(o.Id)).Distinct().Count() > 1)
            {
                var marks = worksetMarks(copy);
                candidates = candidates.Where(o =>
                {
                    var was = worksetMarks(o);
                    if (marks.Count == 0 || was.Count != marks.Count) return false;
                    for (var i = 0; i < marks.Count; i++)
                    {
                        if (Math.Abs(marks[i].X - dx - was[i].X) > samePlan
                            || Math.Abs(marks[i].Y - dy - was[i].Y) > samePlan) return false;
                    }
                    return true;
                }).ToList();
            }
        }
        var on = candidates.Select(o => doc.GetWorksetId(o.Id)).Distinct().ToList();
        if (on.Count != 1)
            throw new InvalidOperationException("A copy of a " + worksetCategory(copy) + " could not be told "
                + "from its original" + (on.Count > 1 ? "s on different worksets" : "") + ", so its workset "
                + "would be a guess. Nothing was kept - name one workset in toWorkset, or copy each "
                + "workset's elements on their own.");

        var original = candidates.First(o => doc.GetWorksetId(o.Id) == on[0]);
        var value = original.get_Parameter(BuiltInParameter.ELEM_PARTITION_PARAM).AsInteger();
        if (parameter.AsInteger() != value && !parameter.Set(value))
            throw new InvalidOperationException("Revit would not put a copy of a " + worksetCategory(copy)
                + " on workset \"" + worksetName(on[0]) + "\". Nothing was kept.");
        worksetWanted[id] = on[0];
    }
};

// READ BACK - every copy's workset as the model now holds it, never the
// value written: Set returning true is not evidence it stored (the reason
// SET_ELEMENT_WORKSET reads back too). A copy whose workset can be set that
// does not hold the one asked for takes the whole call back.
Action readBackWorksets = () =>
{
    if (worksetMode == null || copies.Count == 0) return;
    var held = new Dictionary<string, int>();
    var right = 0;
    var settable = 0;
    var total = 0;
    foreach (var id in copies)
    {
        var copy = doc.GetElement(id);
        if (copy == null) continue;
        total++;
        var on = doc.GetWorksetId(id);
        var name = worksetName(on);
        held[name] = held.ContainsKey(name) ? held[name] + 1 : 1;

        WorksetId wanted;
        if (!worksetWanted.TryGetValue(id, out wanted)) continue;
        var parameter = copy.get_Parameter(BuiltInParameter.ELEM_PARTITION_PARAM);
        if (parameter == null || parameter.StorageType != StorageType.Integer || parameter.IsReadOnly)
        {
            // Named: made on the workset, but Revit decides this one's.
            if (worksetMode == "named") worksetFollowers.Add(worksetCategory(copy));
            continue;
        }
        settable++;
        if (on != wanted)
            throw new InvalidOperationException("A copy of a " + worksetCategory(copy) + " reads workset \"" + name
                + "\" after it was put on \"" + worksetName(wanted) + "\". Nothing was kept.");
        right++;
    }

    var lines = new List<string>();
    lines.Add(worksetMode == "named"
        ? "Every copy asked onto workset \"" + worksetName(worksetNamed) + "\" - made with it the active workset, and \""
          + worksetName(worksetActive) + "\" the active workset again after."
        : "Each copy asked onto its own original's workset; Revit makes copies on the active workset, \""
          + worksetName(worksetActive) + "\".");
    lines.Add("Read back, all " + total + " copies: "
        + string.Join(", ", held.OrderBy(p => p.Key, StringComparer.OrdinalIgnoreCase)
            .Select(p => p.Key + " " + p.Value)) + ".");
    lines.Add(right + " of " + settable + " copies whose workset can be set are on the workset asked for"
        + (worksetFollowers.Count > 0
            ? "; " + worksetFollowers.Count + " follow their host or view and were not set ("
              + string.Join(", ", worksetFollowers.Distinct()) + ")"
            : "")
        + (worksetUnmatched.Count > 0
            ? "; " + worksetUnmatched.Count + " are of a kind none of the originals is and stay where Revit made "
              + "them (" + string.Join(", ", worksetUnmatched.Distinct()) + ")"
            : "")
        + ".");
    onWorksets = string.Join("\n", lines);
};

// VERSION 4: THE RUN, read once for both paths.
var pitchText = (spacingMm ?? "").Trim();
var byPitch = pitchText.Length > 0 && !string.Equals(pitchText, "none", StringComparison.OrdinalIgnoreCase);
double pitchMm = 0;
string runProblem = null;
if (count < 2)
    runProblem = string.Format("A count of {0} is an array of nothing - the count is how many there are "
        + "afterwards, the original included, so one copy is 2.", count);
else if (byPitch && (!double.TryParse(pitchText, System.Globalization.NumberStyles.Float,
                                      System.Globalization.CultureInfo.InvariantCulture, out pitchMm)
                     || double.IsNaN(pitchMm) || double.IsInfinity(pitchMm) || pitchMm <= 0))
    runProblem = "\"" + pitchText + "\" is not a spacing - a number of millimetres more than 0.";
else if (byPitch && (offset == null || offset.GetLength() < 1e-9))
    runProblem = "A spacing was given and the direction to space along is zero - give `offset` as the "
        + "direction, \"1,0,0\" for along X.";

// VERSION 5: THE SWEEP, read once - copies ROUND A POINT (ARRAY_ELEMENTS_RADIAL's
// job, merged in). `sweepDegrees` left out ("none") is version 4 exactly.
var sweepText = (sweepDegrees ?? "").Trim();
var bySweep = sweepText.Length > 0 && !string.Equals(sweepText, "none", StringComparison.OrdinalIgnoreCase);
double sweep = 0;
XYZ sweepCentre = null;
string sweepProblem = null;
if (bySweep)
{
    var bareSweep = sweepText.Replace("°", " ").ToLowerInvariant()
        .Replace("degrees", " ").Replace("degree", " ").Replace("deg", " ").Trim();
    if (!double.TryParse(bareSweep, System.Globalization.NumberStyles.Float,
                         System.Globalization.CultureInfo.InvariantCulture, out sweep)
        || double.IsNaN(sweep) || double.IsInfinity(sweep))
        sweepProblem = "\"" + sweepText + "\" is not a sweep. Type it in degrees - 360 for a full circle, 90 for a "
            + "quarter - or leave it out to copy by the offset.";
    else if (Math.Abs(sweep) < 1e-9)
        sweepProblem = "A sweep of 0 degrees puts every copy on top of the original.";
    else if (Math.Abs(sweep) > 360.0 + 1e-9)
        // THE SAFER RULE, KEPT OVER ARRAY_ELEMENTS_RADIAL's. That card read 720
        // degrees as a full circle and stepped by 720 / count - so eight round
        // 720 stood copies at 360, 450, 540 and 630: four of them exactly on the
        // original and on other copies, each scheduling twice.
        sweepProblem = "A sweep of " + sweep.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture)
            + " degrees goes round more than once, and the second time round puts copies on top of the first - "
            + "360 is a full circle.";
    else if (levelsText.Length > 0)
        sweepProblem = "A sweep copies round a point on the originals' own level; onto levels each level's copy "
            + "turns by turnDegrees instead - give one or the other.";
    else if (Math.Abs(turn) > 1e-12)
        sweepProblem = "turnDegrees and sweepDegrees are two ways to say the turn - round a point the step comes "
            + "from the sweep and the count. Leave turnDegrees out.";
    else if (byPitch)
        sweepProblem = "A spacing runs along a direction and a sweep goes round a point - give one or the other.";
    else if (offset != null && offset.GetLength() > 1e-9)
        sweepProblem = "Round a point the copies stand where the turn puts them, so `offset` must be 0,0,0. A shift "
            + "as well is MOVE_ELEMENTS after.";
    else if (centreText.Length == 0)
        // Never the middle of what is copied: one element turned about its own
        // middle is a stack of copies on the spot it already stands on.
        sweepProblem = "A sweep needs the point to go round - give turnCentreMm as \"x, y\" in millimetres, the "
            + "column's or the table's centre.";
    else
    {
        var centreParts = centreText.Split(new[] { ',', ';', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        var centreNumbers = new List<double>();
        foreach (var part in centreParts)
        {
            double value;
            if (double.TryParse(part, System.Globalization.NumberStyles.Float,
                                System.Globalization.CultureInfo.InvariantCulture, out value)
                && !double.IsNaN(value) && !double.IsInfinity(value) && Math.Abs(value) <= 100000000.0)
                centreNumbers.Add(value);
            else
            {
                centreNumbers.Clear();
                break;
            }
        }
        if (centreNumbers.Count == 2 || centreNumbers.Count == 3)
            sweepCentre = new XYZ(centreNumbers[0] / 304.8, centreNumbers[1] / 304.8, 0);
        else
            sweepProblem = "\"" + centreText + "\" is not a plan point. Type it as two numbers in MILLIMETRES - "
                + "\"26000, 20000\".";
    }
}
// VERSION 5: the angle between one position and the next, worked out from the
// sweep and the count before anything is made. 0 when no sweep was asked.
var stepDegrees = 0.0;
// VERSION 8: what each copying made, and where a point of an original goes in it.
var copySteps = new List<Tuple<ICollection<ElementId>, Func<XYZ, XYZ>>>();

if (levelsText.Length == 0)
{
    if (turnProblem != null)
    {
        refused = turnProblem + " Nothing was copied.";
    }
    else if (runProblem != null)
    {
        refused = runProblem + " Nothing was copied.";
    }
    else if (sweepProblem != null)
    {
        refused = sweepProblem + " Nothing was copied.";
    }
    else if (bySweep && worksetProblem != null)
    {
        refused = worksetProblem + " Nothing was copied.";
    }
    else if (bySweep && source.Count == 0)
    {
        // Nothing given: nothing copied, exactly as the offset path - and never
        // the turn refusal below, which would read as the wrong reason.
    }
    else if (bySweep)
    {
        // ------------------------------------------------------------------
        // VERSION 5 - ROUND A POINT, from ARRAY_ELEMENTS_RADIAL.
        //
        // A FULL CIRCLE AND A PART SWEEP DIVIDE DIFFERENTLY, and getting it
        // wrong stacks a copy on the original:
        //   full circle  step = sweep / count        the last gap closes to the start
        //   part sweep   step = sweep / (count - 1)  both ends are occupied
        // Eight round 360 stand at 0, 45 ... 315; eight across 90 at 0, 12.86 ... 90.
        //
        // THE AXIS IS VERTICAL through turnCentreMm - the array anybody draws
        // on a plan.
        //
        // THE SET IS COPIED TOGETHER AT EVERY STEP - one CopyElements over the
        // whole set, as both cards did - and made A KILOMETRE ASIDE, TURNED
        // THERE, and only then brought to its place. A copy made on top of its
        // original joins to it, and Revit refused to keep that join once the
        // copy was turned ("Can't keep elements joined", measured on the level
        // path, 2026-10-14). VERSION 7 (row 5b-2534): the copy was brought back
        // onto its original first and turned after, so it could join there all
        // the same. One wall round a point as a square failed (Revit 2024,
        // 2026-12-28). Only copies that stand on their own are moved; a door, a
        // panel or a nested part follows its host.
        //
        // A COPY REVIT WILL NOT BRING ROUND TAKES THE WHOLE CALL BACK - the safer
        // rule, kept over ARRAY_ELEMENTS_RADIAL's, which left such a copy where it
        // was made, on top of the original, and reported it: a stacked duplicate
        // that schedules twice (Article 8 - never a model partly changed).
        //
        // EVERY COPY IS COUNTED FROM THE MODEL after Revit regenerates.
        // ------------------------------------------------------------------
        var closesOnItself = Math.Abs(Math.Abs(sweep) - 360.0) < 1e-9;
        stepDegrees = closesOnItself ? sweep / count : sweep / (count - 1);
        copiesEach = count - 1;

        double sweepMinX = double.MaxValue, sweepMaxX = double.MinValue;
        foreach (var element in elements)
        {
            var box = element == null ? null : element.get_BoundingBox(null);
            if (box == null) continue;
            sweepMinX = Math.Min(sweepMinX, box.Min.X);
            sweepMaxX = Math.Max(sweepMaxX, box.Max.X);
        }
        var sweepAside = (sweepMaxX > sweepMinX ? sweepMaxX - sweepMinX : 0) + 1000000.0 / 304.8;
        // The centre as the copies see it while they stand aside.
        var sweepAxisAside = Line.CreateBound(sweepCentre + new XYZ(sweepAside, 0, 0),
                                              sweepCentre + new XYZ(sweepAside, 0, 0) + XYZ.BasisZ);
        // The copy, its position, which end, where that end is to stand, and the way its line runs there.
        var sweepPlaces = new List<Tuple<ElementId, int, int, XYZ, XYZ>>();
        var sweepUnread = 0;                                          // no point or line of its own to read
        // Its point, or both ends of its line, each with the way the line runs.
        Func<Element, List<Tuple<XYZ, XYZ>>> sweepEndsOf = element =>
        {
            var found = new List<Tuple<XYZ, XYZ>>();
            var at = element.Location as LocationPoint;
            var line = element.Location as LocationCurve;
            if (at != null) found.Add(Tuple.Create(at.Point, XYZ.BasisX));
            else if (line != null && line.Curve != null && line.Curve.IsBound)
                for (var end = 0; end < 2; end++)
                    found.Add(Tuple.Create(line.Curve.GetEndPoint(end), line.Curve.ComputeDerivatives(end, true).BasisX.Normalize()));
            return found;
        };
        // WALLS THAT MEET AT A CORNER: Revit may draw a wall's end along its own
        // line to clean the corner. That is not a miss, up to the widths of the
        // two walls that meet. 0 for an end that meets no wall, and for all else.
        Func<Element, int, double> cornerGive = (element, end) =>
        {
            var wall = element as Wall;
            var line = element.Location as LocationCurve;
            if (wall == null || line == null) return 0;
            var widest = 0.0;
            var meets = line.get_ElementsAtJoin(end);
            if (meets != null)
                foreach (Element other in meets)
                {
                    var otherWall = other as Wall;
                    if (otherWall != null && otherWall.Id != wall.Id) widest = Math.Max(widest, otherWall.Width);
                }
            return widest > 0 ? wall.Width + widest : 0;
        };
        // ---- RUN ALONE: begin
        // How far off an end stands, in plan: all of it, or only what is sideways
        // to its line when it was drawn along that line by no more than `give`.
        Func<double, double, double, double, double, double> endMiss = (offX, offY, wayX, wayY, give) =>
            give > 0 && Math.Abs(offX * wayX + offY * wayY) <= give
                ? Math.Abs(offX * wayY - offY * wayX)
                : Math.Sqrt(offX * offX + offY * offY);
        // ---- RUN ALONE: end

        for (var i = 1; i <= copiesEach; i++)
        {
            var made = copyOnWorkset(() => ElementTransformUtils.CopyElements(doc, source, new XYZ(sweepAside, 0, 0)));
            var got = made == null ? 0 : made.Count;
            if (got < source.Count) notCopied += source.Count - got;
            if (got == 0) continue;

            // VERSION 3 - nothing at all unless a workset was asked for. Each
            // copy still stands `sweepAside` east of its original.
            putOnWorksets(made, sweepAside, 0);

            var standsAlone = new List<ElementId>();
            foreach (var id in made)
            {
                var copy = doc.GetElement(id);
                if (copy == null) continue;
                var instance = copy as FamilyInstance;
                if (instance != null
                    && ((instance.SuperComponent != null && made.Contains(instance.SuperComponent.Id))
                        || (instance.Host != null && made.Contains(instance.Host.Id))))
                    continue;
                standsAlone.Add(id);
            }

            // VERSION 7 (2026-12-28, row 5b-2459): WHERE EACH COPY IS TO STAND,
            // worked out from where it was made, and read back below.
            var toItsPlace = Transform.CreateRotationAtPoint(XYZ.BasisZ, stepDegrees * i * Math.PI / 180.0, sweepCentre)
                .Multiply(Transform.CreateTranslation(new XYZ(-sweepAside, 0, 0)));
            foreach (var id in standsAlone)
            {
                var ends = sweepEndsOf(doc.GetElement(id));
                for (var end = 0; end < ends.Count; end++)
                    sweepPlaces.Add(Tuple.Create(id, i, end, toItsPlace.OfPoint(ends[end].Item1), toItsPlace.OfVector(ends[end].Item2)));
                if (ends.Count == 0) sweepUnread++;
            }

            try
            {
                if (standsAlone.Count > 0)
                {
                    // TURNED WHILE ASIDE, and only then moved: it never stands on its original.
                    ElementTransformUtils.RotateElements(doc, standsAlone, sweepAxisAside, stepDegrees * i * Math.PI / 180.0);
                    ElementTransformUtils.MoveElements(doc, standsAlone, new XYZ(-sweepAside, 0, 0));
                }
            }
            catch (Exception failure)
            {
                throw new InvalidOperationException("Revit would not bring copy " + i + " of " + copiesEach
                    + " round into place: " + failure.Message + " Nothing was kept - a copy left where it was made "
                    + "would stand a kilometre aside, or on top of an original.");
            }
            copies.AddRange(made);
            // Worked out again rather than taken from toItsPlace: from the original, not from aside.
            var round = Transform.CreateRotationAtPoint(XYZ.BasisZ, stepDegrees * i * Math.PI / 180.0, sweepCentre);
            copySteps.Add(Tuple.Create<ICollection<ElementId>, Func<XYZ, XYZ>>(made, p => round.OfPoint(p)));
        }

        doc.Regenerate();
        // VERSION 7: a copy that is not where the turn puts it, in plan, takes the
        // whole call back, as one Revit refuses to turn does.
        foreach (var place in sweepPlaces)
        {
            var copy = doc.GetElement(place.Item1);
            var ends = copy == null ? null : sweepEndsOf(copy);
            if (ends == null || place.Item3 >= ends.Count) continue;  // gone: counted below
            var stands = ends[place.Item3].Item1;
            var miss = endMiss(stands.X - place.Item4.X, stands.Y - place.Item4.Y, place.Item5.X, place.Item5.Y,
                               cornerGive(copy, place.Item3)) * 304.8;
            if (miss > 1.0)
                throw new InvalidOperationException("Revit took the move of copy " + place.Item2 + " of " + copiesEach
                    + " (" + worksetCategory(copy) + ") and it stands " + Math.Round(miss).ToString("0")
                    + " mm from its place round the point. Nothing was kept - a copy left there would not be part of the ring.");
        }
        var gone = copies.RemoveAll(id => doc.GetElement(id) == null);
        notCopied += gone;
        readBackWorksets();

        var invariantText = System.Globalization.CultureInfo.InvariantCulture;
        copiedTo = "Round " + (sweepCentre.X * 304.8).ToString("0", invariantText) + ", "
            + (sweepCentre.Y * 304.8).ToString("0", invariantText) + " mm, "
            + (closesOnItself
                ? "a full circle: the step is the sweep divided by the count, because the last gap closes back to "
                  + "the start"
                : "a part sweep: the step is the sweep divided by the count less one, because both ends are "
                  + "occupied")
            + ". " + count + " position(s) " + stepDegrees.ToString("0.####", invariantText)
            + " deg apart, the originals the first and not moved; " + copies.Count + " copies made of "
            + (source.Count * copiesEach) + " asked."
            + (sweepUnread == 0 ? "" : " " + sweepUnread + " of them have no point or line of their own, so where they "
                + "stand was not read back - look at them.");
    }
    else if (Math.Abs(turn) > 1e-12 || centreText.Length > 0)
    {
        // A VALUE THAT WOULD BE IGNORED IS REFUSED INSTEAD. A turn is only ever
        // applied per level; reading one here and copying by the offset anyway
        // would be a fragment that succeeded while not doing what it was told.
        refused = "A turn is applied only when copying onto levels - name them in toLevels. To turn "
            + "elements where they are, ROTATE_ELEMENTS does it; to copy them round a point, give "
            + "sweepDegrees and turnCentreMm. Nothing was copied.";
    }
    else if (worksetProblem != null)
    {
        refused = worksetProblem + " Nothing was copied.";
    }
    else if (source.Count > 0)
    {
        // VERSION 1, UNCHANGED for a count of 2 - but for a named workset, made
        // active for it. VERSION 4: one CopyElements call over the WHOLE SET per
        // step of the run, so the set's own joins and hosts come along each time.
        var step = byPitch ? offset.Normalize().Multiply(pitchMm / 304.8) : offset;
        copiesEach = count - 1;
        for (var i = 1; i <= copiesEach; i++)
        {
            var shift = step.Multiply(i);
            var made = copyOnWorkset(() => ElementTransformUtils.CopyElements(doc, source, shift));
            var got = made == null ? 0 : made.Count;
            if (made != null) copies.AddRange(made);

            // Fewer back than went in. Not an error and not silence either - the
            // caller needs to know the lists do not line up before it starts
            // pairing originals with copies. An empty return is Revit accepting
            // the call and copying nothing, never a copy.
            if (got < source.Count) notCopied += source.Count - got;

            // VERSION 3 - nothing at all unless a workset was asked for.
            putOnWorksets(made, shift.X, shift.Y);
            if (made != null) copySteps.Add(Tuple.Create<ICollection<ElementId>, Func<XYZ, XYZ>>(made, p => p + shift));
        }
        readBackWorksets();
    }
}
else
{
    // ------------------------------------------------------------------
    // ONTO LEVELS.
    //
    // THE METHOD, AND WHY EACH STEP IS THERE - one pass per level, in the
    // order the levels were named:
    //
    //  1. Copy the whole set once, the way Revit's own Paste Aligned to
    //     Selected Levels does it: from a floor plan on the originals' level
    //     to a floor plan on the target - one ElementTransformUtils call, so
    //     joins and hosted elements come along exactly as in the offset path.
    //     A level with no floor plan gets a temporary one, deleted as soon as
    //     the copy is made, inside the same undo entry. A kilometre to the
    //     side as well, because a copy made against its original joins to it
    //     and Revit refuses to keep that join once the copy is turned ("Can't
    //     keep elements joined").
    //     WHY PLAN TO PLAN, ALL MEASURED 2026-10-14 ON REVIT 2020, rolled
    //     back: copied by a +4000 mm vector, four walls stayed at 0..4000 on
    //     Level 1 while the slab rose; and a curtain wall moved onto Level 2
    //     by its Base Constraint keeps all six panels on Level 1, read-only.
    //     Plan to plan, the walls came out on Level 3 + 0 with their top tie
    //     moved from Level 2 to Level 4, the slab on Level 3 + 0 and all six
    //     panels on Level 3 - with walls and floors hidden in the source plan,
    //     and into a plan made for the copy and deleted after it.
    //  2. Match every copy to its original - same category, same type, same
    //     outline in plan less the step aside.
    //  3. Make sure each copy is ON its level, from its ORIGINAL's values:
    //     the level parameter the level, and every height the original's own
    //     one storey up, so the offset is the original's. A wall tied to the
    //     level above is tied to the level the same height above its new
    //     base; with none there it is left unconnected at the same height.
    //     Only a value that differs is written - Revit's copy has normally
    //     set them all already, and a level written again for nothing is
    //     what strands a curtain wall's panels on the old one.
    //  4. Turn the copies, while they still stand aside, about a vertical line
    //     through the centre as far aside, by the turn times the level's place
    //     in the list, and only then move them over the originals (VERSION 7,
    //     row 5b-2534: moved first, a copy could join what stands there and be
    //     dragged by the turn). Only elements standing on their own are moved; a door,
    //     a panel or a mullion follows its host.
    //  5. Read every copy back after Revit has regenerated, against its own
    //     original: its level, its box exactly the rise above the original's
    //     to half a millimetre, its offset, and its plan point where the turn
    //     puts it. A copy that fails the level or the height takes the WHOLE
    //     call back with it (the exceptions below), because a tower with one
    //     storey left on the ground floor's level is worse than no tower.
    //
    // WHAT IS REFUSED BEFORE ANYTHING IS COPIED - each one says "nothing was
    // copied" in as many words: a level name the model does not have (the
    // negative case), the same level or two levels at one height named twice,
    // a level the originals already stand on, a non-zero offset (each copy
    // stands over the original; a shift as well is MOVE_ELEMENTS after), an
    // element with no level Heron knows how to change, and a hosted element
    // given without its host.
    // ------------------------------------------------------------------

    const double mmPerFoot = 304.8;
    const double sameHeight = 1.0 / mmPerFoot;     // two levels nearer than 1 mm are one height
    const double stayedPut = 0.5 / mmPerFoot;      // a copy that moved more than 0.5 mm moved

    var problems = new List<string>();
    if (turnProblem != null) problems.Add(turnProblem);
    if (worksetProblem != null) problems.Add(worksetProblem);
    // VERSION 4: a run is copied by the offset only - never ignored here.
    if (count != 2 || byPitch)
        problems.Add("A count or a spacing repeats a copy by the offset, and onto levels each level gets one "
            + "copy - leave both out, or copy by the offset instead.");
    // VERSION 5: a sweep goes round a point on the originals' own level - never
    // ignored here either.
    if (bySweep)
        problems.Add("A sweep copies round a point on the originals' own level; onto levels each level's copy "
            + "turns by turnDegrees instead - give one or the other.");

    Func<string, string> squeeze = text => string.Join(" ",
        (text ?? "").Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)).ToLowerInvariant();

    var allLevels = new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<Level>()
        .OrderBy(level => level.Elevation).ThenBy(level => level.Name).ToList();

    Func<string, Level> levelNamed = name =>
    {
        var key = squeeze(name);
        return allLevels.FirstOrDefault(level => squeeze(level.Name) == key);
    };

    Func<double, Level> levelAt = elevation =>
        allLevels.FirstOrDefault(level => Math.Abs(level.Elevation - elevation) < sameHeight);

    Func<double, string> mm = feet => Math.Round(feet * mmPerFoot, 1)
        .ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);

    // THE TARGETS, IN THE ORDER GIVEN - the order decides the turn. "A..B" is
    // every level from A to B by height, both included, which is how a tower's
    // thirty-one storeys are named without typing thirty-one names. A level
    // whose own name contains ".." is found by that name first.
    var targets = new List<Level>();
    var unknown = new List<string>();
    foreach (var raw in levelsText.Split(','))
    {
        var item = raw.Trim();
        if (item.Length == 0) continue;

        var exact = levelNamed(item);
        if (exact != null) { targets.Add(exact); continue; }

        var dots = item.IndexOf("..", StringComparison.Ordinal);
        if (dots < 0) { unknown.Add(item); continue; }

        var fromName = item.Substring(0, dots).Trim();
        var toName = item.Substring(dots + 2).Trim();
        var from = levelNamed(fromName);
        var to = levelNamed(toName);
        if (from == null) unknown.Add(fromName);
        if (to == null) unknown.Add(toName);
        if (from == null || to == null) continue;

        var low = Math.Min(from.Elevation, to.Elevation) - sameHeight;
        var high = Math.Max(from.Elevation, to.Elevation) + sameHeight;
        var run = allLevels.Where(level => level.Elevation >= low && level.Elevation <= high).ToList();
        if (from.Elevation > to.Elevation) run.Reverse();
        targets.AddRange(run);
    }

    if (unknown.Count > 0)
    {
        problems.Add("This model has no level named " + string.Join(", ", unknown.Select(n => "\"" + n + "\""))
            + ". Its levels, lowest first: " + string.Join(", ", allLevels.Take(40).Select(l => l.Name))
            + (allLevels.Count > 40 ? " and " + (allLevels.Count - 40) + " more" : "") + ".");
    }
    else if (targets.Count == 0)
    {
        problems.Add("toLevels named no level.");
    }

    for (var i = 0; i < targets.Count; i++)
    {
        for (var j = 0; j < i; j++)
        {
            if (targets[i].Id == targets[j].Id)
                problems.Add(targets[i].Name + " is named twice - it would get two copies, one on top of the other.");
            else if (Math.Abs(targets[i].Elevation - targets[j].Elevation) < sameHeight)
                problems.Add(targets[j].Name + " and " + targets[i].Name + " are at the same height - the copies "
                    + "on them would stand one inside the other.");
        }
    }

    if (offset != null && offset.GetLength() > 1e-9)
    {
        problems.Add("With levels named, each copy stands over its original in plan, so the offset must be "
            + "0,0,0. To shift them as well, copy them onto the levels first and MOVE_ELEMENTS after.");
    }

    // THE TURN CENTRE, in millimetres - "x, y" or "x, y, z", the height ignored.
    XYZ centre = null;
    if (centreText.Length > 0)
    {
        var parts = centreText.Split(new[] { ',', ';', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        var numbers = new List<double>();
        foreach (var part in parts)
        {
            double value;
            if (double.TryParse(part, System.Globalization.NumberStyles.Float,
                                System.Globalization.CultureInfo.InvariantCulture, out value)
                && !double.IsNaN(value) && !double.IsInfinity(value) && Math.Abs(value) <= 100000000.0)
                numbers.Add(value);
            else
                numbers.Clear();
            if (numbers.Count == 0) break;
        }
        if (numbers.Count == 2 || numbers.Count == 3)
            centre = new XYZ(numbers[0] / mmPerFoot, numbers[1] / mmPerFoot, 0);
        else
            problems.Add("\"" + centreText + "\" is not a plan point. Type it as two numbers in MILLIMETRES - "
                + "\"26000, 20000\" - or leave it blank to turn about the middle of what is copied.");
    }

    // WHICH PARAMETER HOLDS AN ELEMENT'S LEVEL, AND WHICH ITS HEIGHT ABOVE IT.
    // [0] the level, [1] the level its top is tied to, [2] that top's offset,
    // [3..] every offset measured from [0]. INVALID where a kind has none.
    // The pairs are the ones SET_ELEMENT_LEVEL and SET_WALL_CONSTRAINTS
    // already change in proven runs, and one row per kind the brief names.
    Func<Element, BuiltInParameter, Parameter> writable = (element, which) =>
    {
        var parameter = element.get_Parameter(which);
        return parameter != null && !parameter.IsReadOnly ? parameter : null;
    };

    Func<Element, BuiltInParameter[]> ruleFor = element =>
    {
        var none = BuiltInParameter.INVALID;
        if (element is Wall)
            return new[] { BuiltInParameter.WALL_BASE_CONSTRAINT, BuiltInParameter.WALL_HEIGHT_TYPE,
                           BuiltInParameter.WALL_TOP_OFFSET, BuiltInParameter.WALL_BASE_OFFSET };
        if (element is MEPCurve)
            return new[] { BuiltInParameter.RBS_START_LEVEL_PARAM, none, none, BuiltInParameter.RBS_OFFSET_PARAM };
        if (element is Floor)
            return new[] { BuiltInParameter.LEVEL_PARAM, none, none, BuiltInParameter.FLOOR_HEIGHTABOVELEVEL_PARAM };
        if (element is Ceiling)
            return new[] { BuiltInParameter.LEVEL_PARAM, none, none, BuiltInParameter.CEILING_HEIGHTABOVELEVEL_PARAM };
        if (element is FootPrintRoof)
            return new[] { BuiltInParameter.ROOF_BASE_LEVEL_PARAM, none, none, BuiltInParameter.ROOF_LEVEL_OFFSET_PARAM };
        if (element is ExtrusionRoof)
            return new[] { BuiltInParameter.ROOF_CONSTRAINT_LEVEL_PARAM, none, none,
                           BuiltInParameter.ROOF_CONSTRAINT_OFFSET_PARAM };
        if (element is FamilyInstance)
        {
            // A column: a base and a top, each on a level.
            if (writable(element, BuiltInParameter.FAMILY_BASE_LEVEL_PARAM) != null)
                return new[] { BuiltInParameter.FAMILY_BASE_LEVEL_PARAM, BuiltInParameter.FAMILY_TOP_LEVEL_PARAM,
                               BuiltInParameter.FAMILY_TOP_LEVEL_OFFSET_PARAM,
                               BuiltInParameter.FAMILY_BASE_LEVEL_OFFSET_PARAM };
            // A beam or a brace: a reference level and an offset at each end.
            if (writable(element, BuiltInParameter.INSTANCE_REFERENCE_LEVEL_PARAM) != null)
                return new[] { BuiltInParameter.INSTANCE_REFERENCE_LEVEL_PARAM, none, none,
                               BuiltInParameter.STRUCTURAL_BEAM_END0_ELEVATION,
                               BuiltInParameter.STRUCTURAL_BEAM_END1_ELEVATION };
            // Everything else placed on a level: equipment, furniture, fixtures.
            if (writable(element, BuiltInParameter.FAMILY_LEVEL_PARAM) != null)
            {
                if (writable(element, BuiltInParameter.INSTANCE_FREE_HOST_OFFSET_PARAM) != null)
                    return new[] { BuiltInParameter.FAMILY_LEVEL_PARAM, none, none,
                                   BuiltInParameter.INSTANCE_FREE_HOST_OFFSET_PARAM };
                if (writable(element, BuiltInParameter.INSTANCE_ELEVATION_PARAM) != null)
                    return new[] { BuiltInParameter.FAMILY_LEVEL_PARAM, none, none,
                                   BuiltInParameter.INSTANCE_ELEVATION_PARAM };
            }
        }
        return null;
    };

    Func<Element, BuiltInParameter, Level> levelIn = (element, which) =>
    {
        if (which == BuiltInParameter.INVALID) return null;
        var parameter = element.get_Parameter(which);
        if (parameter == null || parameter.StorageType != StorageType.ElementId) return null;
        return doc.GetElement(parameter.AsElementId()) as Level;
    };

    Func<Element, BuiltInParameter, double> valueOf = (element, which) =>
    {
        var parameter = element.get_Parameter(which);
        return parameter != null && parameter.HasValue && parameter.StorageType == StorageType.Double
            ? parameter.AsDouble() : 0;
    };

    // RIDES WITH SOMETHING ELSE: a door in its wall, a panel or a mullion in
    // its curtain wall, a nested family in its parent. Copying the host brings
    // it; turning or re-levelling it on its own would pull it off the host.
    // A level-based family's Host IS its level, which is not a host here.
    Func<Element, Element> hostOf = element =>
    {
        var instance = element as FamilyInstance;
        if (instance == null) return null;
        if (instance.SuperComponent != null) return instance.SuperComponent;
        var host = instance.Host;
        return host is Level ? null : host;
    };
    Func<Element, bool> rides = element =>
        element is Mullion || element is Panel || hostOf(element) != null;

    Func<Element, string> categoryOf = element =>
        element.Category != null ? element.Category.Name : element.GetType().Name;

    var given = new HashSet<ElementId>(source);
    var standing = new List<Element>();
    var withoutHost = new List<string>();
    var noLevel = new List<string>();
    foreach (var element in elements)
    {
        if (element == null) continue;
        if (rides(element))
        {
            var host = hostOf(element);
            if (host == null || given.Contains(host.Id)) continue;
            withoutHost.Add(categoryOf(element));
            continue;
        }
        var rule = ruleFor(element);
        if (rule == null || writable(element, rule[0]) == null || levelIn(element, rule[0]) == null)
        {
            noLevel.Add(categoryOf(element));
            continue;
        }
        standing.Add(element);
    }

    if (withoutHost.Count > 0)
        problems.Add(withoutHost.Count + " element(s) sit in a host that was not given with them ("
            + string.Join(", ", withoutHost.Distinct()) + ") - give the walls or hosts too, and they come along.");
    if (noLevel.Count > 0)
        problems.Add(noLevel.Count + " element(s) have no level Heron knows how to change ("
            + string.Join(", ", noLevel.Distinct()) + "). This copies walls, curtain walls, floors, roofs, "
            + "ceilings, ducts, pipes and family instances placed on a level.");

    // THE ORIGINALS' LEVEL - the lowest one any of them stands on. Every target
    // is measured from it. Elements on a higher level keep their place above it.
    var originalLevels = new HashSet<ElementId>();
    Level reference = null;
    foreach (var element in standing)
    {
        var level = levelIn(element, ruleFor(element)[0]);
        originalLevels.Add(level.Id);
        if (reference == null || level.Elevation < reference.Elevation) reference = level;
    }
    foreach (var target in targets)
    {
        if (originalLevels.Contains(target.Id))
            problems.Add(target.Name + " is a level the originals already stand on - a copy there would sit on "
                + "top of them.");
    }

    if (problems.Count > 0)
    {
        refused = string.Join(" ", problems.Distinct()) + " Nothing was copied.";
    }
    else if (source.Count > 0 && standing.Count > 0)
    {
        // THE ORIGINALS' BOX IN PLAN, and each one's own box: the turn centre
        // when none was given, how far aside the copies are made, and how each
        // copy is matched back to its original.
        double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
        var boxes = new Dictionary<ElementId, BoundingBoxXYZ>();
        foreach (var element in standing)
        {
            var box = element.get_BoundingBox(null);
            if (box == null)
                throw new InvalidOperationException("Revit gives a " + categoryOf(element) + " in the set no extent to "
                    + "measure, so its copies could not be checked. Nothing was copied.");
            boxes[element.Id] = box;
            minX = Math.Min(minX, box.Min.X); minY = Math.Min(minY, box.Min.Y);
            maxX = Math.Max(maxX, box.Max.X); maxY = Math.Max(maxY, box.Max.Y);
        }
        if (centre == null) centre = new XYZ((minX + maxX) / 2, (minY + maxY) / 2, 0);

        // ASIDE: a kilometre east of the originals' box, so no copy ever stands
        // on, in or against an original - see step 1. The turn is made there too.
        var aside = (maxX - minX) + 1000000.0 / mmPerFoot;
        var axisAside = Line.CreateBound(centre + new XYZ(aside, 0, 0), centre + new XYZ(aside, 0, 0) + XYZ.BasisZ);
        const double samePlace = 2.0 / mmPerFoot;

        // A PLAN POINT FOR EVERY ORIGINAL THAT HAS ONE - a wall's start, a
        // duct's start, a family's insertion point. Turned by each level's
        // angle, it is where its copy must be found. Floors, roofs and ceilings
        // have no single point and are checked by their level and height alone.
        Func<Element, XYZ> pointOf = element =>
        {
            var at = element.Location as LocationPoint;
            if (at != null) return at.Point;
            var along = element.Location as LocationCurve;
            if (along != null && along.Curve != null) return along.Curve.GetEndPoint(0);
            return null;
        };

        // WRITTEN ONLY WHEN IT DIFFERS - see step 3.
        Func<Element, BuiltInParameter, ElementId, bool> putLevel = (element, which, id) =>
        {
            var held = element.get_Parameter(which);
            if (held != null && held.StorageType == StorageType.ElementId && held.AsElementId() == id) return true;
            var parameter = writable(element, which);
            return parameter != null && parameter.Set(id);
        };
        Func<Element, BuiltInParameter, double, bool> putLength = (element, which, value) =>
        {
            var held = element.get_Parameter(which);
            if (held != null && held.StorageType == StorageType.Double && held.HasValue
                && Math.Abs(held.AsDouble() - value) < 1e-9) return true;
            var parameter = writable(element, which);
            return parameter != null && parameter.Set(value);
        };

        // A FLOOR PLAN ON A LEVEL - the model's own when it has one, else one
        // made for the copy and deleted straight after it (step 1).
        var floorPlanType = new FilteredElementCollector(doc).OfClass(typeof(ViewFamilyType))
            .Cast<ViewFamilyType>().FirstOrDefault(t => t.ViewFamily == ViewFamily.FloorPlan);
        var temporaryPlans = new List<ElementId>();
        Func<Level, ViewPlan> planOn = level =>
        {
            var own = new FilteredElementCollector(doc).OfClass(typeof(ViewPlan)).Cast<ViewPlan>()
                .FirstOrDefault(v => !v.IsTemplate && v.ViewType == ViewType.FloorPlan
                    && v.GenLevel != null && v.GenLevel.Id == level.Id);
            if (own != null) return own;
            if (floorPlanType == null)
                throw new InvalidOperationException("This model has no floor plan type to make a plan on " + level.Name
                    + " with, and Revit copies onto a level from one plan to another. Nothing was copied.");
            var plan = ViewPlan.Create(doc, floorPlanType.Id, level.Id);
            temporaryPlans.Add(plan.Id);
            return plan;
        };
        Action dropTemporaryPlans = () =>
        {
            foreach (var id in temporaryPlans) if (doc.GetElement(id) != null) doc.Delete(id);
            temporaryPlans.Clear();
        };
        var fromPlan = planOn(reference);

        var lines = new List<string>();
        lines.Add("From " + reference.Name + " onto " + targets.Count + " level(s)"
            + (Math.Abs(turn) > 1e-12
                ? ", each turned " + turn.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture)
                  + " deg more than the one before, anticlockwise, about (" + mm(centre.X) + ", " + mm(centre.Y) + ") mm"
                : ", not turned")
            + ". " + standing.Count + " element(s) of " + source.Count + " given stand on a level; the rest "
            + "ride with them.");

        var unconnectedTops = 0;
        var columnTops = 0;

        for (var place = 0; place < targets.Count; place++)
        {
            var target = targets[place];
            var rise = target.Elevation - reference.Elevation;
            var degrees = turn * (place + 1);
            var radians = degrees * Math.PI / 180.0;

            // 1. COPY, PLAN TO PLAN AND ASIDE - see the method above.
            ICollection<ElementId> made;
            try
            {
                var toPlan = planOn(target);
                var toPlanId = toPlan.Id;
                made = copyOnWorkset(() => ElementTransformUtils.CopyElements(fromPlan, source, toPlan,
                    Transform.CreateTranslation(new XYZ(aside, 0, 0)), new CopyPasteOptions()));
                if (temporaryPlans.Contains(toPlanId))
                {
                    // Read before the delete: a deleted view's own Id cannot be.
                    temporaryPlans.Remove(toPlanId);
                    doc.Delete(toPlanId);
                }
            }
            catch (Exception failure)
            {
                throw new InvalidOperationException("Revit would not copy them onto " + target.Name + ": "
                    + failure.Message + " Nothing was kept - the copies on the levels before it were taken back too.");
            }
            if (made == null || made.Count == 0)
                throw new InvalidOperationException("Revit made no copies on " + target.Name
                    + ". Nothing was kept - the copies on the levels before it were taken back too.");

            copies.AddRange(made);
            notCopied += Math.Max(0, source.Count - made.Count);
            doc.Regenerate();

            // THE COPIES THAT STAND ON A LEVEL - one per original that does.
            // Whatever else Revit made rides with them: a door, a panel, a
            // curtain grid line, a slab edge. Fewer than the originals means
            // Revit dropped one, and a storey with a slab missing is stopped
            // here rather than reported as a storey.
            var own = made.Select(id => doc.GetElement(id))
                .Where(e => e != null && !rides(e) && ruleFor(e) != null).ToList();
            if (own.Count != standing.Count)
                throw new InvalidOperationException("Revit made " + own.Count + " copies on " + target.Name + " of the "
                    + standing.Count + " element(s) that stand on a level. Nothing was kept - the copies on the "
                    + "levels before it were taken back too.");

            // 2. EACH COPY MATCHED TO ITS ORIGINAL: the same category, the same
            // type, the same outline in plan less the step aside. Two alike in
            // plan are told apart by height, lowest with lowest.
            var unmatched = new List<Element>(standing);
            var pairs = new List<Tuple<Element, Element, Level>>();
            foreach (var copy in own.OrderBy(e => e.get_BoundingBox(null) == null ? 0 : e.get_BoundingBox(null).Min.Z))
            {
                var box = copy.get_BoundingBox(null);
                var match = box == null ? null : unmatched
                    .Where(o => o.GetTypeId() == copy.GetTypeId() && categoryOf(o) == categoryOf(copy)
                        && Math.Abs(box.Min.X - aside - boxes[o.Id].Min.X) < samePlace
                        && Math.Abs(box.Max.X - aside - boxes[o.Id].Max.X) < samePlace
                        && Math.Abs(box.Min.Y - boxes[o.Id].Min.Y) < samePlace
                        && Math.Abs(box.Max.Y - boxes[o.Id].Max.Y) < samePlace)
                    .OrderBy(o => boxes[o.Id].Min.Z).FirstOrDefault();
                if (match == null)
                    throw new InvalidOperationException("A copy of a " + categoryOf(copy) + " on " + target.Name
                        + " came out a different shape from every original. Nothing was kept.");
                unmatched.Remove(match);

                // The level a copy belongs on: as far above its original's level
                // as the target is above the originals'. For everything on the
                // originals' level that is the target itself.
                var from = levelIn(match, ruleFor(match)[0]);
                var wanted = from.Id == reference.Id ? target : (levelAt(from.Elevation + rise) ?? target);
                pairs.Add(Tuple.Create(copy, match, wanted));
            }

            // 3. ONTO THE LEVEL, AT THE ORIGINAL'S OFFSET. Every height is the
            // original's own, one rise up; the level parameter is the wanted
            // level and the offset is what is left. Going up, the top is set
            // before the base, so the wall is never asked to end below where it
            // starts; going down, the other way round.
            foreach (var pair in pairs)
            {
                var copy = pair.Item1;
                var original = pair.Item2;
                var wanted = pair.Item3;
                var rule = ruleFor(original);
                var from = levelIn(original, rule[0]);

                var heights = new double[rule.Length - 3];
                for (var i = 3; i < rule.Length; i++) heights[i - 3] = from.Elevation + valueOf(original, rule[i]) + rise;

                var topFrom = levelIn(original, rule[1]);
                var topHeight = topFrom != null ? topFrom.Elevation + valueOf(original, rule[2]) + rise : 0;
                var topWanted = topFrom != null ? levelAt(topFrom.Elevation + rise) : null;

                Func<bool> putBase = () =>
                {
                    var done = putLevel(copy, rule[0], wanted.Id);
                    for (var i = 3; i < rule.Length && done; i++)
                        done = putLength(copy, rule[i], heights[i - 3] - wanted.Elevation);
                    return done;
                };
                Func<bool> putTop = () =>
                {
                    if (topFrom == null)
                    {
                        // An unconnected wall: the copy keeps the original's height.
                        if (!(copy is Wall)) return true;
                        var tie = writable(copy, BuiltInParameter.WALL_HEIGHT_TYPE);
                        if (tie != null && tie.AsElementId() != ElementId.InvalidElementId
                            && !tie.Set(ElementId.InvalidElementId)) return false;
                        return putLength(copy, BuiltInParameter.WALL_USER_HEIGHT_PARAM,
                            valueOf(original, BuiltInParameter.WALL_USER_HEIGHT_PARAM));
                    }
                    if (topWanted != null)
                        return putLevel(copy, rule[1], topWanted.Id)
                            && putLength(copy, rule[2], topHeight - topWanted.Elevation);
                    if (copy is Wall)
                    {
                        // No level that far above the new base - the top of the
                        // building. The wall keeps its height, unconnected.
                        unconnectedTops++;
                        return putLevel(copy, BuiltInParameter.WALL_HEIGHT_TYPE, ElementId.InvalidElementId)
                            && putLength(copy, BuiltInParameter.WALL_USER_HEIGHT_PARAM, topHeight - heights[0]);
                    }
                    // A column's top must be on a level: its own base level,
                    // raised by the column's height.
                    columnTops++;
                    return putLevel(copy, rule[1], wanted.Id) && putLength(copy, rule[2], topHeight - wanted.Elevation);
                };

                var written = rise >= 0 ? putTop() && putBase() : putBase() && putTop();
                if (!written)
                    throw new InvalidOperationException("Revit would not put a copy of a " + categoryOf(copy)
                        + " on " + wanted.Name + ". Nothing was kept.");
            }

            // 3a. VERSION 3 - ONTO THE WORKSET ASKED FOR, while every copy
            // still stands a kilometre aside of its original in plan. Nothing
            // at all unless a workset was asked for.
            putOnWorksets(made, aside, 0);

            // 4. TURNED WHILE ASIDE, THEN OVER THE ORIGINALS. What rides follows its host.
            var ownIds = own.Select(e => e.Id).ToList();
            try
            {
                if (Math.Abs(radians) > 1e-12) ElementTransformUtils.RotateElements(doc, ownIds, axisAside, radians);
                ElementTransformUtils.MoveElements(doc, ownIds, new XYZ(-aside, 0, 0));
            }
            catch (Exception failure)
            {
                throw new InvalidOperationException("Revit would not bring the copies on " + target.Name
                    + " into place: " + failure.Message + " Nothing was kept.");
            }
            doc.Regenerate();
            copySteps.Add(Tuple.Create<ICollection<ElementId>, Func<XYZ, XYZ>>(made, p => new XYZ(
                centre.X + (p.X - centre.X) * Math.Cos(radians) - (p.Y - centre.Y) * Math.Sin(radians),
                centre.Y + (p.X - centre.X) * Math.Sin(radians) + (p.Y - centre.Y) * Math.Cos(radians), p.Z + rise)));

            // 5. READ BACK, each copy against its own original: its level, its
            // height one rise above the original's, its offset, its plan point.
            var onLevel = 0;
            var atOffset = 0;
            var withPoint = 0;
            var placed = 0;
            foreach (var pair in pairs)
            {
                var copy = pair.Item1;
                var original = pair.Item2;
                var rule = ruleFor(original);

                var level = levelIn(copy, rule[0]);
                if (level == null || level.Id != pair.Item3.Id)
                    throw new InvalidOperationException("A copy of a " + categoryOf(copy) + " did not take " + pair.Item3.Name
                        + " as its level. Nothing was kept.");
                if (level.Id == target.Id) onLevel++;

                var box = copy.get_BoundingBox(null);
                var was = boxes[original.Id];
                var off = box == null ? double.MaxValue
                    : Math.Max(Math.Abs(box.Min.Z - (was.Min.Z + rise)), Math.Abs(box.Max.Z - (was.Max.Z + rise)));
                if (off > stayedPut)
                    throw new InvalidOperationException("A copy of a " + categoryOf(copy) + " on " + level.Name + " is "
                        + (box == null ? "not measurable" : mm(off) + " mm away from " + mm(rise) + " mm above its original")
                        + ". Nothing was kept.");

                if (Math.Abs(valueOf(copy, rule[3]) - valueOf(original, rule[3])) < stayedPut) atOffset++;

                var p = pointOf(original);
                var q = pointOf(copy);
                if (p == null || q == null) continue;
                withPoint++;
                var dx = p.X - centre.X;
                var dy = p.Y - centre.Y;
                var x = centre.X + dx * Math.Cos(radians) - dy * Math.Sin(radians);
                var y = centre.Y + dx * Math.Sin(radians) + dy * Math.Cos(radians);
                if (Math.Abs(q.X - x) < samePlace && Math.Abs(q.Y - y) < samePlace) placed++;
            }

            // AND WHAT RIDES ON THEM: a curtain wall's panels and mullions, a
            // door in its wall. Each should read the level its host now has -
            // the thing a re-levelled curtain wall gets wrong (step 1).
            var parts = 0;
            var partsOff = 0;
            foreach (var pair in pairs)
            {
                var hostLevel = levelIn(pair.Item1, ruleFor(pair.Item2)[0]);
                var wall = pair.Item1 as Wall;
                var riding = new List<ElementId>();
                if (wall != null && wall.CurtainGrid != null)
                {
                    riding.AddRange(wall.CurtainGrid.GetPanelIds());
                    riding.AddRange(wall.CurtainGrid.GetMullionIds());
                }
                riding.AddRange(made.Where(id =>
                {
                    var e = doc.GetElement(id);
                    var host = e == null ? null : hostOf(e);
                    return host != null && host.Id == pair.Item1.Id;
                }));
                foreach (var id in riding.Distinct())
                {
                    var part = doc.GetElement(id);
                    if (part == null || part.LevelId == ElementId.InvalidElementId) continue;
                    parts++;
                    if (part.LevelId != hostLevel.Id) partsOff++;
                }
            }

            lines.Add(target.Name + " (" + (rise >= 0 ? "+" : "") + mm(rise) + " mm): " + made.Count + " copied; "
                + onLevel + " of " + own.Count + " belong to " + target.Name + ", " + atOffset
                + " at their original's offset, each exactly " + mm(rise) + " mm above its original; " + placed + " of " + withPoint
                + " plan point(s) where "
                + (Math.Abs(radians) > 1e-12
                    ? "a turn of " + degrees.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture) + " deg"
                    : "no turn")
                + " puts them"
                + (parts > 0
                    ? (partsOff == 0
                        ? "; all " + parts + " panel(s), mullion(s) and hosted part(s) on their host's level"
                        : "; " + partsOff + " of " + parts + " panel(s), mullion(s) and hosted part(s) still read ANOTHER level than their host")
                    : "")
                + ".");
        }
        dropTemporaryPlans();
        readBackWorksets();

        if (unconnectedTops > 0)
            lines.Add(unconnectedTops + " wall copy(ies) had no level as far above their new base as their "
                + "original's top was tied to, so each keeps its height with its top unconnected.");
        if (columnTops > 0)
            lines.Add(columnTops + " column copy(ies) had no level for their top, so each top is tied to its own "
                + "base level, raised by the column's height.");

        copiedTo = string.Join("\n", lines);
    }
}

// VERSION 8 (2026-12-28): what a copy of ducts and pipes lost, put back or said.
var findings = new List<string>();
// ---- A COPY KEEPS ITS SYSTEM: begin (tests/test_copies_keep_their_system.py)
// The same lines stand in COPY_ELEMENTS, MIRROR_ELEMENTS and
// COPY_ELEMENTS_BETWEEN_DOCUMENTS (row 5b-2976). Revit leaves a pipe copied without
// what it was joined to on System Type "Undefined", with no System Name, and says
// nothing (Revit 2024, 2026-12-28). So each copied pipe, flex pipe, duct and flex duct
// is matched to its original - by type and by where it stands - given the original's
// system type again, and read back.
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
Func<Element, List<XYZ>> runEnds = run =>
{
    var drawn = run.Location as LocationCurve;
    return drawn == null || drawn.Curve == null || !drawn.Curve.IsBound ? new List<XYZ>()
        : new List<XYZ> { drawn.Curve.GetEndPoint(0), drawn.Curve.GetEndPoint(1) };
};
Func<IEnumerable<ElementId>, string> idList = some =>
{
    var each = some.Select(id => id.ToString()).ToList();
    return "id " + string.Join(", ", each.Take(20)) + (each.Count > 20 ? " and " + (each.Count - 20) + " more" : "");
};
// `typeHere` gives the system type in this model for one of the originals' model:
// itself, or between two models the one of the same name.
Func<IEnumerable<Element>, List<Tuple<ICollection<ElementId>, Func<XYZ, XYZ>>>, Func<ElementId, ElementId>, List<string>> keepSystems =
    (originals, steps, typeHere) =>
{
    var said = new List<string>();
    var runs = originals.Where(e => e != null && runWord(e) != null)
        .Select(e => Tuple.Create(e, runEnds(e), systemTypeOf(e))).ToList();
    if (steps.Count == 0 || runs.All(r => r.Item3 == ElementId.InvalidElementId)) return said;

    var near = 1.0 / 304.8;
    var made = new HashSet<ElementId>(steps.SelectMany(s => s.Item1));
    var wrong = new List<Tuple<ElementId, ElementId, string>>();
    // Which joined run each thing made is in, and what each such run is joined to that was
    // here before - straight, or through what was made with it.
    var runOf = new Dictionary<ElementId, int>();
    var outsideOf = new List<ElementId>();
    Func<Element, int> joinedRun = e =>
    {
        if (!runOf.ContainsKey(e.Id))
        {
            var all = networkOf(e, o => made.Contains(o.Id));
            foreach (var each in all.Where(o => made.Contains(o.Id))) runOf[each.Id] = outsideOf.Count;
            outsideOf.Add(all.Where(o => !made.Contains(o.Id)).Select(o => o.Id).FirstOrDefault());
        }
        return runOf[e.Id];
    };
    var unsure = new List<ElementId>();
    var held = new List<string>();
    var noType = new List<Tuple<ElementId, string>>();
    foreach (var step in steps)
        foreach (var id in step.Item1)
        {
            var copy = doc.GetElement(id);
            if (copy == null || runWord(copy) == null) continue;
            var ends = runEnds(copy);
            var alike = runs.Where(r => r.Item1.GetType() == copy.GetType() && r.Item1.Name == copy.Name).ToList();
            var there = alike.Where(r =>
            {
                if (r.Item2.Count != 2 || ends.Count != 2) return false;
                XYZ a = step.Item2(r.Item2[0]), b = step.Item2(r.Item2[1]);
                return (a.DistanceTo(ends[0]) < near && b.DistanceTo(ends[1]) < near)
                    || (a.DistanceTo(ends[1]) < near && b.DistanceTo(ends[0]) < near);
            }).ToList();
            if (there.Count > 0) alike = there;
            var was = alike.GroupBy(r => r.Item3).Select(g => g.First()).ToList();
            if (was.Count != 1)
            {
                // Two originals it could be a copy of, on different systems: never guessed.
                if (systemTypeOf(copy) == ElementId.InvalidElementId) unsure.Add(id);
                continue;
            }
            if (was[0].Item3 == ElementId.InvalidElementId) continue;      // Undefined on the original too
            var here = typeHere(was[0].Item3);
            if (here == null || here == ElementId.InvalidElementId)
            {
                noType.Add(Tuple.Create(id, runWord(copy).Replace("flex ", "") + " system type '"
                    + was[0].Item1.Document.GetElement(was[0].Item3).Name + "'"));
                continue;
            }
            if (onSystem(copy, here)) continue;
            // One joined to something that was here before takes that one's system, and
            // changing it would change the other too.
            var outside = outsideOf[joinedRun(copy)];
            if (outside != null) held.Add("id " + id + " is joined to id " + outside);
            else wrong.Add(Tuple.Create(id, here, runWord(copy)));
        }

    var why = new Dictionary<ElementId, string>();
    Action<IEnumerable<Tuple<ElementId, ElementId, string>>> give = some =>
    {
        foreach (var one in some)
        {
            var no = giveSystem(doc.GetElement(one.Item1), one.Item2);
            if (no.Length > 0) why[one.Item1] = no;
        }
        doc.Regenerate();
    };
    Func<List<Tuple<ElementId, ElementId, string>>> notYet = () => wrong.Where(w => !onSystem(doc.GetElement(w.Item1), w.Item2)).ToList();
    // One of each joined run, because Revit gives it to those it is joined to. Then, with
    // that settled, each that still reads another. Then those with their joints open.
    if (wrong.Count > 0) give(wrong.GroupBy(w => runOf[w.Item1] + "|" + w.Item2).Select(g => g.First()).ToList());
    var left = notYet();
    if (left.Count > 0)
    {
        give(left);
        left = notYet();
    }
    foreach (var joined in left.GroupBy(w => runOf[w.Item1]).ToList())
    {
        var no = setOpened(joined.ToDictionary(w => w.Item1, w => w.Item2), c => made.Contains(c.Owner.Id));
        if (!string.IsNullOrEmpty(no)) foreach (var one in joined) why[one.Item1] = no;
    }
    if (left.Count > 0) left = notYet();
    foreach (var alike in wrong.GroupBy(w => w.Item3 + "|" + w.Item2))
    {
        var word = alike.First().Item3;
        var name = "'" + doc.GetElement(alike.First().Item2).Name + "'";
        var not = alike.Where(w => left.Contains(w)).Select(w => w.Item1).ToList();
        if (alike.Count() > not.Count)
            said.Add((alike.Count() - not.Count) + " copied " + word + "(s) had lost their system in Revit's copy and were set back to " + name + ".");
        if (not.Count > 0)
            said.Add(not.Count + " copied " + word + "(s) are NOT on " + name + ", the system type of their original, and Revit did "
                + "not take it back: " + idList(not) + (not.Any(id => why.ContainsKey(id))
                    ? " - " + string.Join("; ", not.Where(id => why.ContainsKey(id)).Select(id => why[id]).Distinct().Take(3)) : "")
                + ". They are as Revit copied them. By hand: disconnect them, set the System Type of each, and connect them again.");
    }
    foreach (var none in noType.GroupBy(n => n.Item2))
        said.Add("This model has no " + none.Key + ", so " + none.Count() + " copied one(s) are not on it: "
            + idList(none.Select(n => n.Item1)) + ". Make that system type here, then SET_MEP_SYSTEM_TYPE on them all at once.");
    if (held.Count > 0)
        said.Add(held.Count + " copied one(s) read another system type than their original and were left, because they are joined "
            + "to something that was here before: " + string.Join("; ", held.Take(10)) + ".");
    if (unsure.Count > 0)
        said.Add(unsure.Count + " copied one(s) have System Type Undefined, and which original each is a copy of could not be told, so "
            + "none was guessed: " + idList(unsure) + ".");
    return said;
};
// The systems, and (row 5b-2975) AN END THAT WAS JOINED AND IS NOT ON THE COPY. Pipes copied
// without the fittings between them come out with open ends, and nothing said so.
// An end that is open on the original too is not named.
Func<IEnumerable<Element>, List<Tuple<ICollection<ElementId>, Func<XYZ, XYZ>>>, Func<ElementId, ElementId>, List<string>> settleCopies =
    (originals, steps, typeHere) =>
{
    var said = new List<string>();
    var given = originals.Where(e => e != null && connectorsOf(e).Count > 0).ToList();
    if (steps.Count == 0 || given.Count == 0) return said;
    doc.Regenerate();
    // Where an original's end is joined, and whether what it is joined to was copied too.
    // Read first: setOpened may take a step back.
    var joints = new List<Tuple<XYZ, bool>>();
    var unread = "";
    try
    {
        var ids = new HashSet<ElementId>(given.Select(e => e.Id));
        foreach (var end in given.SelectMany(e => connectorsOf(e)).Where(c => c.ConnectorType == ConnectorType.End))
        {
            var partners = partnersOf(end);
            if (partners.Count > 0) joints.Add(Tuple.Create(end.Origin, partners.Any(p => ids.Contains(p.Owner.Id))));
        }
    }
    catch (Exception ex) { unread = ex.Message; }
    said.AddRange(keepSystems(given, steps, typeHere));
    try
    {
        var openIds = new[] { new List<ElementId>(), new List<ElementId>() };
        foreach (var step in steps)
        {
            var goes = joints.Select(j => Tuple.Create(step.Item2(j.Item1), j.Item2)).ToList();
            foreach (var id in step.Item1)
            {
                var copy = doc.GetElement(id);
                if (copy == null) continue;
                foreach (var end in connectorsOf(copy).Where(c => c.ConnectorType == ConnectorType.End))
                {
                    if (partnersOf(end).Count > 0) continue;
                    var was = goes.Where(j => j.Item1.DistanceTo(end.Origin) < 1.0 / 304.8).ToList();
                    if (was.Count > 0) openIds[was.All(j => j.Item2) ? 1 : 0].Add(id);
                }
            }
        }
        if (openIds[0].Count > 0)
            said.Add(openIds[0].Distinct().Count() + " of the copies have open ends (" + openIds[0].Count + "), because the "
                + "fittings between them, or what else they were joined to, were not in the set - " + idList(openIds[0].Distinct()) + ".");
        if (openIds[1].Count > 0)
            said.Add(openIds[1].Distinct().Count() + " of the copies have open ends (" + openIds[1].Count + ") though what they were "
                + "joined to was copied with them - Revit did not join them again: " + idList(openIds[1].Distinct()) + ".");
    }
    catch (Exception ex) { unread = ex.Message; }
    if (unread.Length > 0) said.Add("Whether the copies have open ends could not be read (" + unread + ") - look at them.");
    return said;
};
// ---- A COPY KEEPS ITS SYSTEM: end
if (refused == null) findings.AddRange(settleCopies(elements, copySteps, id => id));
