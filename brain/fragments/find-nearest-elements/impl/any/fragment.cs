// NOT STANDALONE. Assumes `elements` (the sources), `targets` (what to search),
// `against`, `metric`, `withinMm` and `doc` are in scope, and leaves `nearest`,
// `distancesMm`, `tied`, `withinRadius`, `unmeasurable`, `measuredAgainst`,
// `how` and `refused` behind.
//
// VERSION 5 (2026-12-28, FRAGMENT-ISSUES row 5b-2910) - A WORD THIS DOES NOT
// KNOW IS REFUSED, NEVER MEASURED CENTRE TO CENTRE. Until now anything but gap
// and manhattan fell to centre, and the reply printed the word typed: a pipe
// 4843 mm clear of a wall, asked with "surface", read 5133 mm on Revit 2024.
// Now surface, face, edge, clear and clearance are read as gap, center as
// centre, and any other word measures NOTHING and says why in `refused`. No
// word at all is centre, as it always was. `how` says in words which way the
// answer was measured, every time. The three measurements are version 4's.
//
// VERSION 3 (2026-12-03) - A SECOND SET BY IDS, `against` (row 135, issue
// #917; the owner accepted the recommendation there: "Add an optional second
// set by ids, the same way Find Clashes takes 'against' ... One set stays the
// default."). `targets` binds `elements`, so until now what was searched was
// always the set handed in, and "which FCU is nearest each diffuser" could only
// be asked of a set holding both. `against` is taken exactly as FIND_CLASHES
// takes it - element ids from the request, the selection; left out it reads
// "none", one no-element id, which is dropped, so it is an empty set.
//
//   GIVEN, its elements are what is searched, and `targets` is not read:
//   each element's nearest is one of them, never another element handed in.
//   AN ID NOT IN THIS MODEL is counted in `measuredAgainst`, never dropped in
//   silence - and never a reason to search `targets` instead. Given and none
//   found, every element is `unmeasurable`: nothing to compare against is not
//   "nothing is near".
//
//   LEFT OUT, version 2's answer exactly, and `measuredAgainst` says the
//   search was `targets`.
//
// EVERYTHING WITHIN A DISTANCE TOO (version 2, 2026-10-13, the gap fill):
// `withinMm` above 0 also lists, for each element, every target no farther
// than that by the same metric, nearest first - twenty per element, a hundred
// elements. 0 keeps the answer to the nearest alone.
//
// READ ONLY. Opens no transaction and needs none.
//
// THREE METRICS, AND THE CHOICE CHANGES THE ANSWER.
//
//   centre     straight line between box centres. Fine for point-like
//              equipment. MISLEADING for long elements - a 30 m wall's centre
//              can be far away while the wall runs right past you.
//   gap        closest approach between the two boxes, 0 when they overlap.
//              Real clearance, and the honest answer to "how close is that".
//   manhattan  |dx| + |dy| + |dz| between centres. Cable, conduit and duct do
//              not fly diagonally through a building; they run orthogonally,
//              so for "how much cable will this take" this beats a straight
//              line by a wide margin.
//
// It is a REQUEST input rather than a default because all three are defensible
// and picking one silently answers a different question from the one asked.
//
// PROXIMITY IS NOT CONNECTION OR DIRECTION. The nearest FCU to a terminal is
// not necessarily the one serving it, and the nearest exit may be through a
// wall. This narrows a search; TRACE_CONNECTIVITY establishes what is joined.
//
// THE GAP IS OPTIMISTIC ON A ROTATED ELEMENT. Bounding boxes are axis-aligned,
// so a rotated element's box is bigger than the element and two of them read
// closer than they are. Fine for RANKING, which is what this is for. Not a
// certified clearance.

// MILLIMETRES OUT, FEET INSIDE. Every comparison below is done in Revit's own
// feet - that is what a bounding box is in, and converting before comparing
// would buy nothing and risk the tie tolerance. The ONE number that leaves
// this fragment is converted, once, where it is stored.
//
// A DISTANCE IN THE WRONG UNIT IS A WRONG ANSWER THAT LOOKS RIGHT. `distances`
// used to be handed out in feet under a bare name, and its own contract cited
// D-20 for it. D-20 says no units API - plain arithmetic - and says nothing
// about what a RESULT is measured in; D-71 left that open in as many words.
// MEASURE_DISTANCE, which answers the same question about two named elements,
// has always multiplied by 304.8 and says so in its purpose. Two fragments
// answering "how far apart" in units 304.8x apart is the failure this library
// is built to refuse.
const double MillimetresPerFoot = 304.8;

var nearest = new Dictionary<ElementId, ElementId>();
var distancesMm = new Dictionary<ElementId, double>();
var tied = new List<ElementId>();
var unmeasurable = new List<ElementId>();
var withinRadius = "";
var withinLines = new List<string>();
var radius = withinMm > 0 ? withinMm / MillimetresPerFoot : 0.0;

// VERSION 5: which way was asked, and `how` in words. Any other word is refused
// below, before a box is read.
string asked = (metric ?? "").Trim().ToLowerInvariant();
bool saidAsGap = asked == "surface" || asked == "face" || asked == "edge" || asked == "clear" || asked == "clearance";
bool useGap = asked == "gap" || saidAsGap;
bool useManhattan = asked == "manhattan";
bool useCentre = asked.Length == 0 || asked == "centre" || asked == "center";
var refused = useGap || useManhattan || useCentre ? "" : string.Format("metric \"{0}\" is not a way this measures, so "
    + "NOTHING was measured. Say centre (centre to centre), gap (the closest the two come - surface, face, edge, clear and "
    + "clearance are read as gap) or manhattan (along X, Y and Z, added)", asked);
var how = refused.Length > 0 ? "Nothing was measured"
    : useGap ? "Measured as a gap: the closest the two boxes come, 0 where they overlap"
        + (saidAsGap ? " - \"" + asked + "\" is read as gap" : "")
    : useManhattan ? "Measured as manhattan: along X, Y and Z between the middles of the two boxes, added"
    : "Measured centre to centre: a straight line between the middles of the two boxes. For how close two long "
        + "elements really come, ask for gap" + (asked.Length == 0 ? " (no metric was given)" : "");

Func<Element, BoundingBoxXYZ> boxOf = element =>
{
    try { return element.get_BoundingBox(null); }
    catch { return null; }
};

// Gap on one axis: how far apart the two spans are, 0 when they overlap.
Func<double, double, double, double, double> axisGap = (aMin, aMax, bMin, bMax) =>
{
    if (bMin > aMax) return bMin - aMax;
    if (aMin > bMax) return aMin - bMax;
    return 0.0;
};

// VERSION 3: what is searched - `against`'s elements when it names any, else
// `targets` (see the header). "none" and any other no-element id are dropped.
var againstIds = (against ?? new List<ElementId>())
    .Where(id => id != null && id != ElementId.InvalidElementId).Distinct().ToList();
var againstGiven = againstIds.Count > 0;
var againstMissing = new List<ElementId>();
var againstElements = new List<Element>();
foreach (var id in againstIds)
{
    Element found = null;
    try { found = doc.GetElement(id); } catch { found = null; }
    if (found == null) againstMissing.Add(id);
    else againstElements.Add(found);
}
IList<Element> searched = againstGiven ? againstElements : targets;
IList<Element> sources = elements;
// VERSION 5: refused, so neither set is read.
if (refused.Length > 0) { searched = new List<Element>(); sources = new List<Element>(); }
var measuredAgainst = refused.Length > 0 ? "Nothing was searched" : againstGiven
    ? string.Format("Second set: the {0} element(s) given in `against`{1}", againstElements.Count,
        againstMissing.Count == 0 ? ""
            : string.Format("; {0} id(s) in `against` are not in this model and were NOT searched: {1}",
                againstMissing.Count, string.Join(", ", againstMissing.Take(20).Select(id => id.ToString()))))
    : "Second set: `targets` - `against` was left out. Filled from the same set as the elements "
        + "(the default), each element's nearest is another of them";

// Boxes once per target, not once per source pair.
// VERSION 4 (FRAGMENT-ISSUES row 106): AND THEIR CORNERS AS PLAIN NUMBERS, READ
// ONCE - low x, y, z, high x, y, z, then the centre's x, y, z. Every `box.Min`,
// `box.Max` and `new XYZ` is a call into Revit, and version 3 made up to six of
// them for every pair - n x n for one set against itself. The pair loop below
// now touches numbers only. They are the same numbers, so every distance,
// nearest and tie is the same.
Func<BoundingBoxXYZ, double[]> numbersOf = box =>
{
    XYZ low = box.Min, high = box.Max;
    return new[] { low.X, low.Y, low.Z, high.X, high.Y, high.Z,
        (low.X + high.X) / 2.0, (low.Y + high.Y) / 2.0, (low.Z + high.Z) / 2.0 };
};
var targetBoxes = new List<KeyValuePair<ElementId, double[]>>();
foreach (var target in searched)
{
    if (target == null) continue;
    var box = boxOf(target);
    if (box != null) targetBoxes.Add(new KeyValuePair<ElementId, double[]>(target.Id, numbersOf(box)));
}

// A tie is real. Two candidates equally close is a situation the model is
// actually in, and settling it on id order would make the answer depend on
// whatever order Revit handed them back in.
const double TieTolerance = 1.0 / 304.8;   // one millimetre, in feet

foreach (var element in sources)
{
    if (element == null) continue;

    var sourceBox = boxOf(element);
    if (sourceBox == null || targetBoxes.Count == 0)
    {
        unmeasurable.Add(element.Id);
        continue;
    }

    var s = numbersOf(sourceBox);
    ElementId best = ElementId.InvalidElementId;
    double bestDistance = double.MaxValue;
    int equallyClose = 0;
    var close = new List<KeyValuePair<ElementId, double>>();

    foreach (var pair in targetBoxes)
    {
        if (pair.Key == element.Id) continue;   // never its own nearest
        var t = pair.Value;
        double distance;

        if (useGap)
        {
            double dx = axisGap(s[0], s[3], t[0], t[3]);
            double dy = axisGap(s[1], s[4], t[1], t[4]);
            double dz = axisGap(s[2], s[5], t[2], t[5]);
            distance = Math.Sqrt((dx * dx) + (dy * dy) + (dz * dz));
        }
        else
        {
            double dx = t[6] - s[6];
            double dy = t[7] - s[7];
            double dz = t[8] - s[8];
            distance = useManhattan
                ? Math.Abs(dx) + Math.Abs(dy) + Math.Abs(dz)
                : Math.Sqrt((dx * dx) + (dy * dy) + (dz * dz));
        }

        if (radius > 0 && distance <= radius) close.Add(new KeyValuePair<ElementId, double>(pair.Key, distance));

        if (distance < bestDistance - TieTolerance)
        {
            bestDistance = distance;
            best = pair.Key;
            equallyClose = 1;
        }
        else if (Math.Abs(distance - bestDistance) <= TieTolerance)
        {
            equallyClose++;
        }
    }

    if (best == ElementId.InvalidElementId) { unmeasurable.Add(element.Id); continue; }

    if (radius > 0 && withinLines.Count < 100)
        withinLines.Add(element.Id + ": " + (close.Count == 0 ? "none within " + withinMm + " mm"
            : string.Join(", ", close.OrderBy(c => c.Value).Take(20)
                .Select(c => c.Key + " " + Math.Round(c.Value * MillimetresPerFoot) + " mm"))
              + (close.Count > 20 ? " and " + (close.Count - 20) + " more" : "")));

    nearest[element.Id] = best;
    distancesMm[element.Id] = bestDistance * MillimetresPerFoot;
    if (equallyClose > 1) tied.Add(element.Id);
}

withinRadius = string.Join(" | ", withinLines);
