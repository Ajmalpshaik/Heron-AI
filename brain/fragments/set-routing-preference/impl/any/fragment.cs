// NOT STANDALONE. Assumes `doc`, `elements`, `group`, `partName`,
// `ruleIndex`, `mode`, `minSize`, `maxSize`, `allowOverlap`, `toIndex` and
// `junctionType` are in scope;
// leaves `rulesChanged`, `typesTouched`, `alreadyCorrect`, `nearMisses`,
// `notRoutable`, `unverified` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION and does not open one (Golden Rule 16), so
// changing several types is one undo entry.
//
// THERE IS NO SetRule ON ANY RELEASE, AND MEPPartId IS READ-ONLY. Changing
// which part a rule points at is RemoveRule then AddRule at the same index, so
// the rule is REBUILT rather than edited - and whatever is not copied across
// is silently gone.
//
// THE SIZE WINDOW IS WHAT GETS LOST. A rule carries its criteria separately
// from its part, so a rebuilt rule with no criterion covers EVERY size. Where
// the old rule covered 15 to 50 mm that is not a smaller mistake than naming
// the wrong segment: a size outside every rule's range gets NO fitting at all,
// with no error and no warning. Every criterion is read off the old rule
// before it is removed, put back on the new one, and the count is reported.
//
// A CARRIED SIZE IS NEVER CONVERTED. A criterion copied off the old rule is
// read in Revit's internal feet and handed straight back in internal feet.
// Version 3 adds sizes the CALLER types: those are millimetres, divided by
// 304.8 once at the edge (D-20) - plain arithmetic, never a units call, so
// the 2021 units move is still never touched.
//
// READ BACK, NEVER TRUST THE CALL. AddRule returns nothing. This said "and
// throws nothing when the part is wrong for the group" until 2026-11-11; that
// was never measured, and Revit's own reference says the opposite on every
// release 2020 to 2027 - ArgumentException, "the rule is not valid for this
// group (e.g. an elbow may not be added to the junction group)". Which Revit
// really does is still not measured, so BOTH are handled the same way: a
// throw, or a rule that does not read back, takes the swap back. The part id
// AND the number of rules are read again afterwards - see version 2 below.
//
// A PART NAMED BUT NOT FOUND RETURNS THE NEAR MISSES. "Copper" and
// "Copper - K" are different segments, and choosing one for the caller is a
// confident wrong answer.
//
// ===========================================================================
// VERSION 2 (FRAGMENT-ISSUES 5b-1120 and 5b-1549).
// ===========================================================================
//
// A FITTING IS A FAMILY AND A TYPE, AND THE TYPE NAME ALONE DOES NOT SAY WHICH.
// "Standard" is the type name of a mitred elbow and of a balancing damper in
// one ordinary project, and version 1 took whichever of them the collector met
// first, wrote it into the rule and reported a change. A fitting is now named
// the way Revit's type selector writes it - "Family: Type", with or without a
// space round the colon, the spelling the binder takes for a type - or by its
// type name alone when ONE loaded family has a type of that name. A type name
// two families share is refused, and each is listed as "Family: Type".
//
// A REFUSED SWAP IS PUT BACK. RemoveRule comes before AddRule because there is
// no SetRule, and until version 2 a refusal after it - AddRule throwing, or
// the read-back not showing the part - left the type with its rule REMOVED:
// nothing here threw, so the caller's transaction was kept. The two calls and
// the read-back now sit in one SubTransaction, kept only when the rule reads
// back as asked and rolled back otherwise, so a refusal leaves that type's
// routing preferences exactly as they were (Constitution Article 8).
//
// "READS BACK AS ASKED" IS THE PART AND THE COUNT. If AddRule added nothing
// and the NEXT rule already pointed at the part asked for, the rule now at
// that index reads as asked while one rule has been deleted. So the group
// must also hold as many rules as it did before, or the swap is taken back.
//
// "PUT BACK" IS READ, NEVER SAID ON TRUST. After a swap is rolled back the
// rule is read again - how many rules, which part, how many criteria - and
// only when all three read as they did is the type named in `unverified` as
// put back. If they do not, this throws: the add-in then rolls the WHOLE job
// back and says so, which is the one thing left that can still restore it.
//
// SEVERAL TYPES ARE NOT ALL-OR-NOTHING, and that is said in the answer. Each
// type's swap is its own SubTransaction, as each column is in ATTACH_COLUMNS
// and each duct in CONVERT_TO_FLEX_DUCT: a type whose swap is refused is put
// back and named, and the types already changed STAY changed. It is still one
// Undo entry. Only a put-back that does not read as before stops everything.
//
// ===========================================================================
// VERSION 4 (FRAGMENT-ISSUES 5b-2272, issue #1994).
// ===========================================================================
//
// A PART WITH NO CONNECTORS OF THE TYPE'S KIND IS WARNED ABOUT, NOT REFUSED.
// A swap or an add that put a fitting into a rule reads how many piping (pipe
// type) or HVAC (duct type) connectors the part has; fewer than the row needs
// is a WARNING second in the findings, and the change stays - the modeller's
// to keep, as Revit's own dialog keeps it. See the block before the closing
// findings.
//
// ===========================================================================
// VERSION 3 (FRAGMENT-ISSUES 5b-2227 and 5b-2228, issue #1995).
// ===========================================================================
//
// TWO MORE JOBS ON THE SAME RULES, chosen by `mode`:
//   swap (or empty) - as before: point rule `ruleIndex` at `partName`. Sizes
//                     may now be given with it; without them the old window
//                     is carried, exactly as version 2 did.
//   add             - a NEW rule for `partName` at position `ruleIndex`
//                     (0 is the top; the number of rules puts it below the
//                     last), with the size range `minSize` to `maxSize`. An
//                     empty group takes one too - the empty Flange row of
//                     row 5b-2227.
//   size            - rule `ruleIndex` keeps its part and takes a new size
//                     range. A side left empty keeps what the rule has, so
//                     "maximum 300" on a 6 - 200 mm segment rule gives
//                     6 - 300 mm (row 5b-2228).
//
// A SIZE IS MILLIMETRES - "65", "65 mm", "DN65" - OR THE WORD All. All on one
// side is Revit's own bottom or top (PrimarySizeCriterion.All()); All on one
// side with the other left empty is the whole range. What Revit's All()
// reads as in numbers is not measured here, and nothing below depends on it.
//
// A NEW RULE'S RANGE IS NEVER GUESSED. Add needs both sides, or All: a rule
// whose range Heron made up is the quiet failure in the header, inverted.
//
// TWO RULES IN ONE GROUP THAT COVER THE SAME SIZE ARE REFUSED unless
// `allowOverlap` is true. Revit takes the upper rule where two cover a size,
// so an overlap is sometimes meant - a narrow rule above an All rule - and
// more often a range that was not thought about. Both ends count as inside
// a range here, so 15 - 50 beside 50 - 65 is an overlap (both take 50 mm);
// whether Revit counts the ends the same way is not measured. A rule with no
// size criterion covers every size, so it overlaps anything.
//
// ONE PLACE CHANGES THE RULES, FOR ALL THREE JOBS. Add is the same
// SubTransaction with no RemoveRule before the AddRule; size is a swap whose
// part is the part the rule already has. The read-back asks for one rule MORE
// after an add and as many as before otherwise, the part, and - when sizes
// were given - the range. A refusal is put back and read again, as version 2.
//
// THE MODELLER'S NAMES, NOT THE API'S. Revit's Routing Preferences dialog
// calls the group the API names MechanicalJoints "Flange"; it is taken by
// either name and called Flange in every answer (row 5b-2237, issue #1994 -
// REPORT_ROUTING_PREFERENCES version 2 says Flange too).
//
// THE REST OF THE DIALOG, on the owner's word (issue #1995):
//   remove   - RemoveRule on rule `ruleIndex`, alone in the SubTransaction.
//              Read back by the count (one fewer) and by the rule that was
//              below now standing at the index. The last Segments rule is
//              never removed - a type with no segment cannot be drawn.
//   move     - rule `ruleIndex` rebuilt with its part and criteria, as a swap
//              is, and put back at `toIndex`. Read back at `toIndex`.
//   junction - the Preferred Junction Type, Tee or Tap: a property of the
//              manager, not a rule, set in a SubTransaction of its own and
//              read back; a refusal is read again, and throws if it moved.
// Every rule job appends with the two-argument AddRule when the place is
// below the last, so the three-argument call is never handed an index equal
// to the number of rules.

var findings = new List<string>();
var rulesChanged = 0;
var typesTouched = 0;
var alreadyCorrect = new List<string>();
var nearMisses = new List<string>();
var notRoutable = new List<string>();
var unverified = new List<string>();

// WHICH GROUP. Undefined is Revit's own placeholder and is deliberately not
// offered - it names no rule anybody can mean. The keys are the names
// groupKeyOf answers with (version 3); the caller's word goes through it.
var groupsByName = new Dictionary<string, RoutingPreferenceRuleGroupType>(
    StringComparer.OrdinalIgnoreCase)
{
    { "Segments", RoutingPreferenceRuleGroupType.Segments },
    { "Elbows", RoutingPreferenceRuleGroupType.Elbows },
    { "Junctions", RoutingPreferenceRuleGroupType.Junctions },
    { "Crosses", RoutingPreferenceRuleGroupType.Crosses },
    { "Transitions", RoutingPreferenceRuleGroupType.Transitions },
    { "Unions", RoutingPreferenceRuleGroupType.Unions },
    { "MechanicalJoints", RoutingPreferenceRuleGroupType.MechanicalJoints },
    { "Caps", RoutingPreferenceRuleGroupType.Caps },
};

var proceed = true;

// THE PART, BY NAME. Segments are Segment elements; every other group points
// at a loaded family symbol, and looking in the wrong collection is how a
// perfectly real name comes back missing.
//
// ---- PART NAMES: plain text only, no Revit type ----------------------------
// tests/test_binding_note.py compiles everything between this marker line and
// END PART NAMES into Heron.BindingNote.TestHost and asks it row 5b-1120's own
// names, beside the binder's rule - so the matching is tested with no Revit.
// The rule for keeping a swap sits here too, for the same reason (5b-1549),
// and since version 3 the rules for what is asked - the job, the group, a
// size, a range, an overlap and a position (5b-2227, 5b-2228).
// Keep both marker lines, and keep every Revit type out from between them.
//
// A name fits a part when it is the part's own name, or "Family: Type" for a
// part that has a family. Revit allows no colon in a family or type name, so
// the first colon is the divider and the spaces round it carry nothing.
// Capitals do not count, as they never did here.
Func<string, string, string, bool> namesPart = (family, name, wanted) =>
{
    if (name == null || wanted == null) return false;
    if (string.Equals(name, wanted, StringComparison.OrdinalIgnoreCase)) return true;
    var colon = wanted.IndexOf(':');
    if (colon < 0 || string.IsNullOrEmpty(family)) return false;
    return string.Equals(wanted.Substring(0, colon).Trim(), family, StringComparison.OrdinalIgnoreCase)
        && string.Equals(wanted.Substring(colon + 1).Trim(), name, StringComparison.OrdinalIgnoreCase);
};

// Every part the name fits, by position. ONE is the part; two or more is a
// name that does not say which; none is a name nothing has.
Func<IList<string>, IList<string>, string, List<int>> partsNamed = (families, names, wanted) =>
{
    var fits = new List<int>();
    for (var i = 0; i < names.Count; i++)
        if (namesPart(families[i], names[i], wanted)) fits.Add(i);
    return fits;
};

// A change is kept only when the group holds as many rules as it should AND
// the rule at the index reads as asked. The count is what catches a rule that
// was removed and never added again while its neighbour happened to point at
// the same part. Version 3 hands in the count it SHOULD hold - one more after
// an add (rulesExpected) - and "reads as asked" takes the range as well when
// one was given.
Func<int, int, bool, bool> swapHeld = (rulesBefore, rulesAfter, pointsAtWanted) =>
    rulesAfter == rulesBefore && pointsAtWanted;

// VERSION 3 - how many rules the group should hold afterwards: one more after
// an add, one fewer after a remove, as many as before after a swap, a size
// change or a move.
Func<int, string, int> rulesExpected = (rulesBeforeChange, jobDone) =>
    jobDone == "add" ? rulesBeforeChange + 1
    : jobDone == "remove" ? rulesBeforeChange - 1
    : rulesBeforeChange;

// VERSION 3 - WHICH JOB. Empty is swap, the job version 2 did, so a caller
// that never says `mode` gets exactly what it got before. Anything else is
// refused rather than guessed: "change" could mean the part or the range.
Func<string, string> modeOf = said =>
{
    var word = (said ?? "").Trim().ToLowerInvariant();
    if (word.Length == 0 || word == "swap" || word == "replace") return "swap";
    if (word == "add" || word == "insert" || word == "add rule" || word == "new rule") return "add";
    if (word == "size" || word == "sizes" || word == "range" || word == "size range"
        || word == "resize") return "size";
    if (word == "remove" || word == "delete" || word == "remove rule" || word == "delete rule")
        return "remove";
    if (word == "move" || word == "reorder" || word == "move rule") return "move";
    if (word == "junction" || word == "junction type" || word == "preferred junction"
        || word == "preferred junction type") return "junction";
    return null;
};

// VERSION 3 - THE PREFERRED JUNCTION TYPE, as the dialog lists it: Tee or
// Tap, capitals aside. Anything else is null - refused, never guessed.
Func<string, string> junctionOf = said =>
{
    var word = (said ?? "").Trim().ToLowerInvariant();
    if (word == "tee") return "Tee";
    if (word == "tap") return "Tap";
    return null;
};

// VERSION 3 - WHICH GROUP, in the modeller's words as well as the API's.
// Spaces, dashes, underscores and capitals do not count; singular and plural
// are both taken; Flange is MechanicalJoints (row 5b-2237). Empty means
// Segments, as it always did. Null is a word that names no group.
Func<string, string> groupKeyOf = said =>
{
    var squeezed = new string((said ?? "")
        .Where(ch => !char.IsWhiteSpace(ch) && ch != '-' && ch != '_').ToArray()).ToLowerInvariant();
    switch (squeezed)
    {
        case "": case "segments": case "segment": case "pipesegments": case "pipesegment":
            return "Segments";
        case "elbows": case "elbow": return "Elbows";
        case "junctions": case "junction": return "Junctions";
        case "crosses": case "cross": return "Crosses";
        case "transitions": case "transition": return "Transitions";
        case "unions": case "union": return "Unions";
        case "flange": case "flanges": case "mechanicaljoints": case "mechanicaljoint":
            return "MechanicalJoints";
        case "caps": case "cap": return "Caps";
        default: return null;
    }
};

// The name an answer gives a group: the dialog's Flange for MechanicalJoints,
// the group's own name for the rest.
Func<string, string> groupLabelOf = key => key == "MechanicalJoints" ? "Flange" : key;

// VERSION 3 - ONE SIDE OF A SIZE RANGE, AS TYPED, IN MILLIMETRES.
// NaN: nothing typed. PositiveInfinity: the word All. -1: not a size - a
// word, a negative number, a sum. "65", "65 mm", "65mm" and "DN65" are 65.
// Numbers are read with a point for the decimal on every PC, never a comma.
Func<string, double> sizeOf = said =>
{
    var text = (said ?? "").Trim();
    if (text.Length == 0) return double.NaN;
    if (string.Equals(text, "all", StringComparison.OrdinalIgnoreCase)) return double.PositiveInfinity;
    if (text.StartsWith("DN", StringComparison.OrdinalIgnoreCase)) text = text.Substring(2).Trim();
    if (text.EndsWith("mm", StringComparison.OrdinalIgnoreCase)) text = text.Substring(0, text.Length - 2).Trim();
    double typedMm;
    if (!double.TryParse(text, System.Globalization.NumberStyles.AllowDecimalPoint,
            System.Globalization.CultureInfo.InvariantCulture, out typedMm)) return -1;
    if (double.IsNaN(typedMm) || double.IsInfinity(typedMm) || typedMm < 0) return -1;
    return typedMm;
};

// A size an answer can show: millimetres to one decimal, the point always a
// point.
Func<double, string> mmText = sizeMm =>
    Math.Round(sizeMm, 1).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);

// Two sizes that are the same once Revit has stored them. Both are read back
// in the units they were written in, so the slack is for rounding alone.
Func<double, double, bool> sameSize = (oneSize, otherSize) =>
    Math.Abs(oneSize - otherSize)
        <= 1e-6 * Math.Max(1.0, Math.Max(Math.Abs(oneSize), Math.Abs(otherSize)));

// A range whose minimum is above its maximum covers no size at all. Null
// when the range is sound, else what is wrong with it, in words.
Func<double, double, string> rangeProblem = (lowMm, highMm) =>
    lowMm > highMm && !sameSize(lowMm, highMm)
        ? string.Format("its minimum, {0} mm, is larger than its maximum, {1} mm, so it would "
            + "cover no size at all", mmText(lowMm), mmText(highMm))
        : null;

// Two ranges overlap when one size is inside both. Both ends count as inside
// - see the header - so ranges that only touch overlap too.
Func<double, double, double, double, bool> rangesOverlap = (firstLow, firstHigh, secondLow, secondHigh) =>
    (firstLow < secondHigh || sameSize(firstLow, secondHigh))
    && (secondLow < firstHigh || sameSize(secondLow, firstHigh));

// Where a rule can be: an existing one, 0 to one less than the number of
// rules, for a swap or a size change; for an add, 0 (the top) to the number
// of rules (below the last).
Func<string, int, int, bool> positionFits = (jobWord, position, rulesNow) =>
    position >= 0 && (jobWord == "add" ? position <= rulesNow : position < rulesNow);
// ---- END PART NAMES ---------------------------------------------------------

// WHICH JOB (version 3).
// VERSION 5 (row 5b-2571): the reason nothing was changed, in one text, and null
// where a rule was changed or was already as asked.
string problem = null;

var wantedMode = modeOf(mode);
if (wantedMode == null)
{
    findings.Add(string.Format("'{0}' is not one of the things this does: swap (point a rule at "
        + "another part - the default), add (a new rule with its size range), size (a rule's size "
        + "range), remove (a rule), move (a rule to another position) or junction (the preferred "
        + "junction type, Tee or Tap). Nothing was changed.", (mode ?? "").Trim()));
    proceed = false;
    wantedMode = "swap";
}
var adds = wantedMode == "add";
var removes = wantedMode == "remove";
var moves = wantedMode == "move";
var setsJunction = wantedMode == "junction";

// WHAT EACH JOB TAKES, AND WHAT IT DOES NOT. A value given to a job that does
// not use it is refused, not ignored: a modeller who typed a part for a
// remove meant something this would not do.
var wantedJunctionName = junctionOf(junctionType);
if (proceed && setsJunction && wantedJunctionName == null)
{
    findings.Add(string.Format("The preferred junction type is Tee or Tap, as the Routing Preferences "
        + "dialog lists it, and '{0}' is neither. Nothing was changed.", (junctionType ?? "").Trim()));
    proceed = false;
}
if (proceed && !setsJunction && (junctionType ?? "").Trim().Length > 0)
{
    findings.Add("junctionType is only for mode junction - it sets the type's preferred junction "
        + "type, not a rule. Nothing was changed.");
    proceed = false;
}
if (proceed && moves && toIndex < 0)
{
    findings.Add("mode move needs toIndex - the position the rule goes to, 0 being the top. Nothing "
        + "was changed.");
    proceed = false;
}
if (proceed && !setsJunction && ruleIndex < 0)
{
    findings.Add(string.Format("mode {0} needs ruleIndex - which rule, 0 being the top of the group{1}. "
        + "Nothing was changed.", wantedMode, adds ? " (the number of rules puts it below the last)" : ""));
    proceed = false;
}
if (proceed && !moves && toIndex >= 0)
{
    findings.Add("toIndex is only for mode move. Nothing was changed.");
    proceed = false;
}
if (proceed && (removes || moves || setsJunction)
    && ((partName ?? "").Trim().Length > 0 || (minSize ?? "").Trim().Length > 0
        || (maxSize ?? "").Trim().Length > 0))
{
    findings.Add(string.Format("mode {0} takes no part and no size - {1}. Nothing was changed.",
        wantedMode, setsJunction ? "it sets only the preferred junction type"
            : removes ? "it removes the rule at ruleIndex as it is"
            : "it moves the rule at ruleIndex as it is, part and sizes kept"));
    proceed = false;
}

// WHICH GROUP. Empty means Segments, because the material question is what
// this was first for and a caller who names no group means the one the type
// is made of.
var wantedGroupKey = groupKeyOf(group);
var wantedGroupName = wantedGroupKey == null ? (group ?? "").Trim() : groupLabelOf(wantedGroupKey);
var wantedGroup = RoutingPreferenceRuleGroupType.Segments;
if (proceed && !setsJunction
    && (wantedGroupKey == null || !groupsByName.TryGetValue(wantedGroupKey, out wantedGroup)))
{
    findings.Add(string.Format("'{0}' is not a routing preference group. It is one of: Segments, "
        + "Elbows, Junctions, Crosses, Transitions, Unions, Flange, Caps", (group ?? "").Trim()));
    proceed = false;
}

var wantedName = (partName ?? "").Trim();
if (proceed && (wantedMode == "swap" || adds) && wantedName.Length == 0)
{
    findings.Add(adds
        ? "No part was named. A new rule needs the segment or fitting it is for - 'Family: Type' for "
            + "a fitting, the name alone for a segment."
        : "No part was named. This needs the segment or fitting to point the rule at - "
            + "'Copper', 'Copper - K', an elbow family type - because there is no sensible default "
            + "for what a type should be made of.");
    proceed = false;
}
if (proceed && wantedMode == "size" && wantedName.Length > 0)
{
    findings.Add(string.Format("mode size changes only a rule's size range and keeps its part, and "
        + "'{0}' was named as well. Nothing was changed. To change the part and the range together, "
        + "use mode swap with the sizes.", wantedName));
    proceed = false;
}

// THE SIZES ASKED FOR (version 3), as typed - NaN for a side not given.
var minAsked = sizeOf(minSize);
var maxAsked = sizeOf(maxSize);
if (proceed && (minAsked == -1 || maxAsked == -1))
{
    findings.Add(string.Format("'{0}' is not a size. A size is millimetres - 65, 65 mm or DN65 - or "
        + "the word All. Nothing was changed.", minAsked == -1 ? (minSize ?? "").Trim() : (maxSize ?? "").Trim()));
    proceed = false;
}
// All on one side and nothing on the other is the whole range.
if (double.IsPositiveInfinity(minAsked) && double.IsNaN(maxAsked)) maxAsked = double.PositiveInfinity;
if (double.IsPositiveInfinity(maxAsked) && double.IsNaN(minAsked)) minAsked = double.PositiveInfinity;
var sizesGiven = !double.IsNaN(minAsked) || !double.IsNaN(maxAsked);

if (proceed && adds && (double.IsNaN(minAsked) || double.IsNaN(maxAsked)))
{
    findings.Add("A new rule needs its size range: minSize and maxSize in millimetres, or All. Heron "
        + "does not make one up - a size outside every rule's range gets no fitting at all, with no "
        + "warning. Nothing was added.");
    proceed = false;
}
if (proceed && wantedMode == "size" && !sizesGiven)
{
    findings.Add("mode size needs a size - minSize, maxSize or both, in millimetres, or All. A side "
        + "left empty keeps what the rule has. Nothing was changed.");
    proceed = false;
}
if (proceed && !double.IsNaN(minAsked) && !double.IsNaN(maxAsked)
    && !double.IsInfinity(minAsked) && !double.IsInfinity(maxAsked))
{
    var typedProblem = rangeProblem(minAsked, maxAsked);
    if (typedProblem != null)
    {
        findings.Add(string.Format("The size range asked for is not one: {0}. Nothing was changed.",
            typedProblem));
        proceed = false;
    }
}

// REVIT'S OWN "ALL", read once, only where a side said All or a rule has no
// size criterion and must be compared. Not readable is said, never guessed.
PrimarySizeCriterion allSizes = null;
try { allSizes = PrimarySizeCriterion.All(); }
catch (Exception) { allSizes = null; }
if (proceed && allSizes == null
    && (double.IsPositiveInfinity(minAsked) || double.IsPositiveInfinity(maxAsked)))
{
    findings.Add("Revit's own 'All' size range could not be read, so a range with All in it cannot be "
        + "written. Give both sizes in millimetres. Nothing was changed.");
    proceed = false;
}

// A rule's range in internal feet: the span of its size criteria, or All's
// when it has none - a rule with no size criterion covers every size. Null
// only when it has none AND All cannot be read.
Func<RoutingPreferenceRule, double[]> rangeOf = rule =>
{
    var found = false;
    var low = 0.0;
    var high = 0.0;
    try
    {
        for (var c = 0; c < rule.NumberOfCriteria; c++)
        {
            var size = rule.GetCriterion(c) as PrimarySizeCriterion;
            if (size == null) continue;
            if (!found || size.MinimumSize < low) low = size.MinimumSize;
            if (!found || size.MaximumSize > high) high = size.MaximumSize;
            found = true;
        }
    }
    catch (Exception) { }
    if (found) return new[] { low, high };
    return allSizes == null ? null : new[] { allSizes.MinimumSize, allSizes.MaximumSize };
};

// A range as an answer writes it: "All" where it is Revit's All, else
// "15 - 50 mm". Feet in, millimetres out.
Func<double[], string> rangeText = feet =>
{
    if (feet == null) return "an unreadable range";
    if (allSizes != null && sameSize(feet[0], allSizes.MinimumSize) && sameSize(feet[1], allSizes.MaximumSize))
        return "All";
    return string.Format("{0} - {1} mm", mmText(feet[0] * 304.8), mmText(feet[1] * 304.8));
};

// A part the way Revit's type selector writes it: "Family: Type" for a
// fitting, the name alone for a segment.
Func<Element, string> partLabel = part =>
{
    if (part == null) return "<not loaded>";
    var symbol = part as FamilySymbol;
    var family = "";
    if (symbol != null)
    {
        try { family = symbol.FamilyName ?? ""; }
        catch (Exception) { family = ""; }
    }
    return family.Length == 0 ? part.Name : family + ": " + part.Name;
};

// A LIST A PERSON CAN READ. "Standard" is the type name of dozens of loaded
// families in an ordinary project, and every loaded family is looked through
// because Revit has no list of what a group will take. So what is listed is
// capped, duct and pipe fittings first - the ones a routing rule is likeliest
// to mean - then by name, and the answer says how many were left off.
var listLimit = 12;
var ductFittings = new ElementId(BuiltInCategory.OST_DuctFitting);
var pipeFittings = new ElementId(BuiltInCategory.OST_PipeFitting);
Func<Element, bool> isFitting = part =>
{
    try
    {
        var category = part.Category;
        return category != null && (category.Id == ductFittings || category.Id == pipeFittings);
    }
    catch (Exception) { return false; }
};
Func<List<Element>, int> listParts = which =>
{
    var ordered = which
        .OrderBy(part => isFitting(part) ? 0 : 1)
        .ThenBy(part => partLabel(part), StringComparer.OrdinalIgnoreCase)
        .ToList();
    foreach (var each in ordered.Take(listLimit)) nearMisses.Add(partLabel(each));
    return Math.Max(0, ordered.Count - listLimit);
};
Func<int, string> leftOff = more => more == 0
    ? "They are listed"
    : string.Format("The first {0} are listed, duct and pipe fittings first, and {1} more are not",
        listLimit, more);

Element wantedPart = null;
if (proceed && wantedName.Length > 0)
{
    var candidates = new List<Element>();
    try
    {
        if (wantedGroup == RoutingPreferenceRuleGroupType.Segments)
        {
            foreach (var found in new FilteredElementCollector(doc)
                .OfClass(typeof(Segment)).ToElements())
                candidates.Add(found);
        }
        else
        {
            foreach (var found in new FilteredElementCollector(doc)
                .OfClass(typeof(FamilySymbol)).ToElements())
                candidates.Add(found);
        }
    }
    catch (Exception) { }

    // Three lists, position for position: the part, its family ("" for a
    // segment) and its own name. Only the two text lists go to the matching.
    var parts = new List<Element>();
    var partFamilies = new List<string>();
    var partNames = new List<string>();
    foreach (var candidate in candidates)
    {
        if (candidate == null || candidate.Name == null) continue;
        var asSymbol = candidate as FamilySymbol;
        var familyName = "";
        if (asSymbol != null)
        {
            try { familyName = asSymbol.FamilyName ?? ""; }
            catch (Exception) { familyName = ""; }
        }
        parts.Add(candidate);
        partFamilies.Add(familyName);
        partNames.Add(candidate.Name);
    }

    var fitting = partsNamed(partFamilies, partNames, wantedName);
    if (fitting.Count == 1)
    {
        wantedPart = parts[fitting[0]];
    }
    else if (fitting.Count > 1)
    {
        // TWO PARTS OF ONE NAME ARE NEVER CHOSEN BETWEEN. Version 1 took the
        // first, and which came first was the collector's order.
        var several = new List<Element>();
        foreach (var at in fitting) several.Add(parts[at]);
        var unlisted = listParts(several);

        // Only a bare type name can fit twice - "Family: Type" is one type - so
        // for a fitting the parts that fit are types of different families,
        // and not all of them need be fittings: every loaded family is looked
        // through, because Revit has no list of what a group will take.
        findings.Add(wantedGroup == RoutingPreferenceRuleGroupType.Segments
            ? string.Format("{0} segments are called '{1}', so the name does not say which one is "
                + "meant, and nothing was changed. {2}.", fitting.Count, wantedName, leftOff(unlisted))
            : string.Format("'{0}' is the type name of {1} loaded families, so it does not say which "
                + "one is meant, and nothing was changed. {2} - name the one meant as 'Family: Type', "
                + "the way Revit's type selector writes it.", wantedName, fitting.Count,
                leftOff(unlisted)));
        proceed = false;
    }
    else
    {
        var close = new List<Element>();
        foreach (var candidate in parts)
        {
            if (partLabel(candidate).IndexOf(wantedName, StringComparison.OrdinalIgnoreCase) >= 0)
                close.Add(candidate);
        }
        var closeUnlisted = listParts(close);

        findings.Add(string.Format("No {0} part is called '{1}' in this project. {2}",
            wantedGroupName, wantedName,
            close.Count == 0
                ? "Nothing came close either, so check the name in Manage > MEP Settings."
                : string.Format("{0} name(s) came close. {1} - say which one is meant.",
                    close.Count, leftOff(closeUnlisted))));
        proceed = false;
    }
}

// Dedupe to types: an instance resolves to its type, a type is used as-is.
// Same reduction as REPORT_ROUTING_PREFERENCES, because two pipes of one type
// are ONE type and changing it twice is the same change.
var seenTypes = new HashSet<ElementId>();
var typesToChange = new List<MEPCurveType>();

if (proceed)
{
    foreach (var element in elements)
    {
        if (element == null) continue;
        var asType = element as MEPCurveType;
        var type = asType ?? doc.GetElement(element.GetTypeId()) as MEPCurveType;

        if (type == null)
        {
            notRoutable.Add(string.Format("'{0}' is not a pipe or duct type and has no routing "
                + "preferences", element.Name));
            continue;
        }

        if (seenTypes.Add(type.Id)) typesToChange.Add(type);
    }
}

var rangesSet = 0;
// VERSION 4 (row 5b-2272): the kinds of type whose rules took the part.
var changedDomains = new HashSet<Domain>();
foreach (var type in typesToChange)
{
    RoutingPreferenceManager manager = null;
    try { manager = type.RoutingPreferenceManager; }
    catch (Exception) { manager = null; }

    if (manager == null)
    {
        notRoutable.Add(string.Format("'{0}' has no routing preference manager", type.Name));
        continue;
    }

    // THE PREFERRED JUNCTION TYPE (version 3) - a setting of the type, not a
    // rule. Read, set, read back; a set that does not read back is taken back
    // in its own SubTransaction and read again, as a rule is below.
    if (setsJunction)
    {
        typesTouched++;
        var junctionWanted = wantedJunctionName == "Tap" ? PreferredJunctionType.Tap : PreferredJunctionType.Tee;
        PreferredJunctionType junctionBefore;
        try { junctionBefore = manager.PreferredJunctionType; }
        catch (Exception)
        {
            unverified.Add(string.Format("'{0}': its preferred junction type could not be read, so it "
                + "was not changed", type.Name));
            continue;
        }
        if (junctionBefore == junctionWanted)
        {
            alreadyCorrect.Add(string.Format("'{0}' already prefers {1}", type.Name, wantedJunctionName));
            continue;
        }
        string junctionNotSet = null;
        using (var junctionSet = new SubTransaction(doc))
        {
            try
            {
                junctionSet.Start();
                manager.PreferredJunctionType = junctionWanted;
                var junctionAfter = type.RoutingPreferenceManager.PreferredJunctionType;
                if (junctionAfter == junctionWanted)
                {
                    var junctionKept = junctionSet.Commit();
                    if (junctionKept != TransactionStatus.Committed)
                        junctionNotSet = "was not kept - Revit answered " + junctionKept + " to the commit";
                }
                else
                {
                    junctionSet.RollBack();
                    junctionNotSet = "read back as " + junctionAfter + " - Revit took the call and did "
                        + "not change it";
                }
            }
            catch (Exception error)
            {
                if (junctionSet.HasStarted() && !junctionSet.HasEnded()) junctionSet.RollBack();
                junctionNotSet = "could not be set: " + error.Message;
            }
        }
        if (junctionNotSet != null)
        {
            var junctionNow = type.RoutingPreferenceManager.PreferredJunctionType;
            if (junctionNow != junctionBefore)
            {
                throw new InvalidOperationException(string.Format("'{0}': the preferred junction type "
                    + "{1}, and after that was taken back it reads {2} where it was {3}. Heron stopped "
                    + "here so that the whole job is rolled back.", type.Name, junctionNotSet,
                    junctionNow, junctionBefore));
            }
            unverified.Add(string.Format("'{0}': the preferred junction type {1}. Read again: {2}, as "
                + "before.", type.Name, junctionNotSet, junctionNow));
            continue;
        }
        rulesChanged++;
        findings.Add(string.Format("'{0}': preferred junction type {1} -> {2}", type.Name,
            junctionBefore, wantedJunctionName));
        continue;
    }

    var ruleCount = 0;
    try { ruleCount = manager.GetNumberOfRules(wantedGroup); }
    catch (Exception) { ruleCount = 0; }

    // AN EMPTY GROUP IS NOT A RULE TO CHANGE. Pointing it elsewhere, or
    // resizing it, would mean inventing a rule nobody asked for, with a size
    // window this would have to guess. An ADD is asked for, with its range,
    // and an empty group takes it (version 3).
    if (ruleCount == 0 && !adds)
    {
        findings.Add(string.Format("'{0}' has NO {1} rule, so there is nothing to {2}. A rule has to "
            + "exist before it can be changed - mode add makes one.", type.Name, wantedGroupName,
            wantedMode == "size" ? "resize" : removes ? "remove" : moves ? "move"
                : "point elsewhere"));
        continue;
    }

    if (!positionFits(wantedMode, ruleIndex, ruleCount))
    {
        findings.Add(adds
            ? string.Format("'{0}' has {1} {2} rule(s), so a new rule can go at position 0 (the top) "
                + "to {1} (below the last), and {3} is not one of them", type.Name, ruleCount,
                wantedGroupName, ruleIndex)
            : string.Format("'{0}' has {1} {2} rule(s), so rule {3} is not one of them",
                type.Name, ruleCount, wantedGroupName, ruleIndex));
        continue;
    }
    if (moves && !positionFits(wantedMode, toIndex, ruleCount))
    {
        findings.Add(string.Format("'{0}' has {1} {2} rule(s), so a rule can move to position 0 "
            + "(the top) to {3} (the bottom), and {4} is not one of them", type.Name, ruleCount,
            wantedGroupName, ruleCount - 1, toIndex));
        continue;
    }
    // THE LAST SEGMENT IS NEVER REMOVED. A pipe or duct type with no segment
    // rule cannot be drawn at all; point it at another segment instead.
    if (removes && ruleCount == 1 && wantedGroup == RoutingPreferenceRuleGroupType.Segments)
    {
        findings.Add(string.Format("'{0}' has one Segments rule, and a type with none cannot be "
            + "drawn. Nothing was removed - point it at another segment (mode swap) instead.",
            type.Name));
        continue;
    }

    // THE RULE AT THE INDEX, AS IT IS - the one a swap or a size change
    // rebuilds, or the one an add pushes down. An add below the last has none.
    RoutingPreferenceRule old = null;
    if (ruleIndex < ruleCount)
    {
        try { old = manager.GetRule(wantedGroup, ruleIndex); }
        catch (Exception) { old = null; }

        if (old == null)
        {
            unverified.Add(string.Format("'{0}' {1} rule {2} could not be read at all",
                type.Name, wantedGroupName, ruleIndex));
            continue;
        }
    }

    typesTouched++;

    var oldPartId = old != null ? old.MEPPartId : ElementId.InvalidElementId;
    var oldName = old != null ? partLabel(doc.GetElement(oldPartId)) : "";
    var oldRange = old != null ? rangeOf(old) : null;
    var criteriaSeen = 0;
    if (old != null)
    {
        try { criteriaSeen = old.NumberOfCriteria; }
        catch (Exception) { criteriaSeen = 0; }
    }

    // WHICH PART THE RULE WILL POINT AT. A size change keeps the rule's own.
    var partWanted = wantedPart != null ? wantedPart.Id : oldPartId;
    var partWantedName = wantedPart != null ? partLabel(wantedPart) : oldName;

    // THE RANGE IT WILL COVER, in internal feet - only when sizes were given.
    // A side left empty keeps the rule's own (a size change, or a swap with
    // one side); a side that said All takes Revit's All.
    double[] newRange = null;
    if (sizesGiven)
    {
        // SEVERAL SIZE WINDOWS ARE NEVER MERGED QUIETLY. The rule takes ONE
        // range, so a side kept from a rule of two windows would fill the gap
        // between them - refused. Both sides given replace them, and it says so.
        var windowsSeen = 0;
        if (!adds && old != null)
        {
            try
            {
                for (var c = 0; c < old.NumberOfCriteria; c++)
                    if (old.GetCriterion(c) is PrimarySizeCriterion) windowsSeen++;
            }
            catch (Exception) { }
        }
        if (windowsSeen > 1 && (double.IsNaN(minAsked) || double.IsNaN(maxAsked)))
        {
            findings.Add(string.Format("'{0}' {1} rule {2} covers {3} separate size windows, and a side "
                + "left empty would join them into one and fill the gap between them. Give both sizes. "
                + "Nothing was changed for this type.", type.Name, wantedGroupName, ruleIndex, windowsSeen));
            continue;
        }
        if (windowsSeen > 1)
        {
            findings.Add(string.Format("'{0}' {1} rule {2} covered {3} separate size windows; they are "
                + "replaced by the one range asked for.", type.Name, wantedGroupName, ruleIndex, windowsSeen));
        }
        if (!adds && oldRange == null && (double.IsNaN(minAsked) || double.IsNaN(maxAsked)))
        {
            findings.Add(string.Format("'{0}' {1} rule {2} has no size range that can be read, so the "
                + "side left empty has nothing to keep. Give both sizes. Nothing was changed for this "
                + "type.", type.Name, wantedGroupName, ruleIndex));
            continue;
        }
        var low = double.IsNaN(minAsked) ? oldRange[0]
            : double.IsPositiveInfinity(minAsked) ? allSizes.MinimumSize : minAsked / 304.8;
        var high = double.IsNaN(maxAsked) ? oldRange[1]
            : double.IsPositiveInfinity(maxAsked) ? allSizes.MaximumSize : maxAsked / 304.8;
        var keptProblem = rangeProblem(low * 304.8, high * 304.8);
        if (keptProblem != null)
        {
            findings.Add(string.Format("'{0}' {1} rule {2}: with the side kept from its range ({3}), "
                + "{4}. Nothing was changed for this type.", type.Name, wantedGroupName, ruleIndex,
                rangeText(oldRange), keptProblem));
            continue;
        }
        newRange = new[] { low, high };
    }

    // ALREADY SO IS NOT A CHANGE, and not a failure either (D-52).
    if (adds)
    {
        var sameRuleAt = -1;
        for (var r = 0; r < ruleCount && sameRuleAt < 0; r++)
        {
            RoutingPreferenceRule existing = null;
            try { existing = manager.GetRule(wantedGroup, r); }
            catch (Exception) { existing = null; }
            if (existing == null || existing.MEPPartId == null || !existing.MEPPartId.Equals(partWanted)) continue;
            var existingRange = rangeOf(existing);
            if (existingRange != null && sameSize(existingRange[0], newRange[0])
                && sameSize(existingRange[1], newRange[1]))
                sameRuleAt = r;
        }
        if (sameRuleAt >= 0)
        {
            alreadyCorrect.Add(string.Format("'{0}' {1} rule {2} already uses '{3}' for {4}, so no "
                + "rule was added", type.Name, wantedGroupName, sameRuleAt, partWantedName,
                rangeText(newRange)));
            continue;
        }
    }
    else if (moves && toIndex == ruleIndex)
    {
        alreadyCorrect.Add(string.Format("'{0}' {1} rule {2}, '{3}', is already at position {2}",
            type.Name, wantedGroupName, ruleIndex, oldName));
        continue;
    }
    else if (!removes && !moves && old.MEPPartId != null && old.MEPPartId.Equals(partWanted)
        && (newRange == null || (oldRange != null && sameSize(oldRange[0], newRange[0])
            && sameSize(oldRange[1], newRange[1]))))
    {
        alreadyCorrect.Add(newRange == null
            ? string.Format("'{0}' {1} rule {2} already uses '{3}'", type.Name, wantedGroupName,
                ruleIndex, partWantedName)
            : string.Format("'{0}' {1} rule {2} already uses '{3}' for {4}", type.Name,
                wantedGroupName, ruleIndex, partWantedName, rangeText(newRange)));
        continue;
    }

    // TWO RULES FOR ONE SIZE ARE REFUSED unless asked for (version 3). Every
    // other rule in the group is compared - every rule, for an add.
    if (newRange != null && !allowOverlap)
    {
        string overlapSaid = null;
        for (var r = 0; r < ruleCount && overlapSaid == null; r++)
        {
            if (!adds && r == ruleIndex) continue;
            RoutingPreferenceRule other = null;
            try { other = manager.GetRule(wantedGroup, r); }
            catch (Exception) { other = null; }
            var otherRange = other == null ? null : rangeOf(other);
            if (otherRange == null)
            {
                overlapSaid = string.Format("rule {0}'s size range could not be read, so whether it "
                    + "covers the same sizes is not known", r);
                continue;
            }
            if (rangesOverlap(newRange[0] * 304.8, newRange[1] * 304.8,
                    otherRange[0] * 304.8, otherRange[1] * 304.8))
                overlapSaid = string.Format("rule {0}, '{1}', covers {2}, and {3} overlaps it", r,
                    partLabel(doc.GetElement(other.MEPPartId)), rangeText(otherRange),
                    rangeText(newRange));
        }
        if (overlapSaid != null)
        {
            findings.Add(string.Format("'{0}' {1}: {2}. Nothing was changed for this type. Narrow one "
                + "of the two ranges first, or say allowOverlap=true if two rules for those sizes are "
                + "meant - Revit takes the upper rule where two cover a size.", type.Name,
                wantedGroupName, overlapSaid));
            continue;
        }
    }

    // THE CRITERIA. With sizes given, the rule takes the ONE range asked for.
    // Without, every criterion comes off the old rule first - see the header,
    // this is the whole reason the rule is rebuilt rather than replaced.
    var criteria = new List<PrimarySizeCriterion>();
    if (newRange != null)
    {
        criteria.Add(new PrimarySizeCriterion(newRange[0], newRange[1]));
    }
    else
    {
        try
        {
            for (var c = 0; c < criteriaSeen; c++)
            {
                var size = old.GetCriterion(c) as PrimarySizeCriterion;
                if (size == null) continue;
                criteria.Add(new PrimarySizeCriterion(size.MinimumSize, size.MaximumSize));
            }
        }
        catch (Exception) { }
    }

    // A CRITERION THAT IS NOT A SIZE CANNOT BE COPIED, and saying so is the
    // difference between a carried rule and a quietly narrowed one. An add
    // rebuilds no rule, so it says nothing about the rule it pushes down -
    // the count is still read, the put-back check below compares it.
    var sizeCriteriaSeen = 0;
    if (old != null)
    {
        try
        {
            for (var c = 0; c < criteriaSeen; c++)
                if (old.GetCriterion(c) is PrimarySizeCriterion) sizeCriteriaSeen++;
        }
        catch (Exception) { }
    }
    if (!adds && !removes && criteriaSeen > sizeCriteriaSeen)
    {
        findings.Add(string.Format("'{0}' {1} rule {2} had {3} criterion(s) that are not size "
            + "windows and could NOT be carried across - check the rule in Revit",
            type.Name, wantedGroupName, ruleIndex, criteriaSeen - sizeCriteriaSeen));
    }

    // A REMOVE READS BACK BY WHAT MOVES UP: the rule below the one removed
    // should then stand at its index. None below, and the count alone says it.
    var partBelowId = ElementId.InvalidElementId;
    if (removes && ruleIndex + 1 < ruleCount)
    {
        try { partBelowId = manager.GetRule(wantedGroup, ruleIndex + 1).MEPPartId; }
        catch (Exception) { partBelowId = ElementId.InvalidElementId; }
    }

    var rebuilt = new RoutingPreferenceRule(partWanted, old != null && !adds ? old.Description : "");
    foreach (var criterion in criteria) rebuilt.AddCriterion(criterion);

    // THE CHANGE, IN A SUBTRANSACTION OF ITS OWN. See the header - a refusal
    // after RemoveRule must not leave the rule removed, and a refused add
    // must not leave a rule behind. An add removes nothing first.
    var rulesWanted = rulesExpected(ruleCount, wantedMode);
    var doing = adds
        ? string.Format("a new rule for '{0}' at position {1}", partWantedName, ruleIndex)
        : removes ? string.Format("removing rule {0}", ruleIndex)
        : moves ? string.Format("moving rule {0} to position {1}", ruleIndex, toIndex)
        : string.Format("rule {0}", ruleIndex);
    // Where the rule stands afterwards, and how many rules sit in the group
    // between the remove and the add - the number below which the
    // three-argument AddRule is handed an index.
    var placeAt = moves ? toIndex : ruleIndex;
    var rulesBetween = adds ? ruleCount : ruleCount - 1;
    string notSwapped = null;
    using (var swap = new SubTransaction(doc))
    {
        try
        {
            swap.Start();
            if (!adds) manager.RemoveRule(wantedGroup, ruleIndex);
            // BELOW THE LAST, THE TWO-ARGUMENT CALL, which appends - for every
            // job, so the three-argument call is never handed an index equal
            // to the number of rules, which nothing here has measured. (Version
            // 2 did hand it that, rebuilding a group's last rule.) A remove adds
            // nothing back.
            if (!removes)
            {
                if (placeAt < rulesBetween) manager.AddRule(wantedGroup, rebuilt, placeAt);
                else manager.AddRule(wantedGroup, rebuilt);
            }

            // READ BACK, BEFORE IT IS KEPT: the part at the index, how many
            // rules the group holds, and the range when one was asked for.
            RoutingPreferenceRule after = null;
            if (!removes || ruleIndex < ruleCount - 1)
            {
                try { after = manager.GetRule(wantedGroup, placeAt); }
                catch (Exception) { after = null; }
            }
            var rulesAfter = -1;
            try { rulesAfter = manager.GetNumberOfRules(wantedGroup); }
            catch (Exception) { rulesAfter = -1; }
            // A remove: what was below now stands at the index, or nothing
            // was below. Everything else: the part asked for, at its place.
            var pointsAtWanted = removes
                ? (ruleIndex >= ruleCount - 1
                    || (after != null && after.MEPPartId != null && after.MEPPartId.Equals(partBelowId)))
                : after != null && after.MEPPartId != null && after.MEPPartId.Equals(partWanted);
            var rangeAfter = after == null ? null : rangeOf(after);
            // A move carries the rule's range, and is read for it.
            var rangeKept = moves ? oldRange : newRange;
            var rangeAsAsked = removes || rangeKept == null
                || (rangeAfter != null && sameSize(rangeAfter[0], rangeKept[0])
                    && sameSize(rangeAfter[1], rangeKept[1]));
            var readsAsAsked = pointsAtWanted && rangeAsAsked;

            if (swapHeld(rulesWanted, rulesAfter, readsAsAsked))
            {
                var kept = swap.Commit();
                if (kept != TransactionStatus.Committed)
                    notSwapped = "was not kept - Revit answered " + kept + " to the commit";
            }
            else
            {
                swap.RollBack();
                notSwapped = rulesAfter != rulesWanted
                    ? string.Format("left the group with {0} rule(s) where it should have had {1}",
                        rulesAfter < 0 ? "an unreadable number of" : rulesAfter.ToString(), rulesWanted)
                    : !pointsAtWanted
                        ? string.Format("did not read back as '{0}' - Revit took the call without "
                            + "complaint and the rule did not point there", partWantedName)
                        : string.Format("read back with the size range {0} where {1} was asked for",
                            rangeText(rangeAfter), rangeText(rangeKept));
            }
        }
        catch (Exception error)
        {
            if (swap.HasStarted() && !swap.HasEnded()) swap.RollBack();
            notSwapped = (adds ? "could not be added: " : removes ? "could not be removed: "
                : "could not be rebuilt: ") + error.Message;
        }
    }

    if (notSwapped != null)
    {
        // PUT BACK IS READ, NOT SAID ON TRUST. See the header. Outside every
        // try on purpose: what is thrown here has to leave the fragment. An
        // add below the last had no rule at the index, so only the count is
        // compared there.
        var rulesNow = -1;
        var partNow = ElementId.InvalidElementId;
        var criteriaNow = -1;
        try
        {
            var managerNow = type.RoutingPreferenceManager;
            rulesNow = managerNow.GetNumberOfRules(wantedGroup);
            if (ruleIndex < ruleCount)
            {
                var ruleNow = managerNow.GetRule(wantedGroup, ruleIndex);
                partNow = ruleNow.MEPPartId;
                criteriaNow = ruleNow.NumberOfCriteria;
            }
        }
        catch (Exception) { }

        var asBefore = rulesNow == ruleCount
            && (ruleIndex >= ruleCount
                || (partNow != null && partNow.Equals(oldPartId) && criteriaNow == criteriaSeen));
        if (!asBefore)
        {
            throw new InvalidOperationException(string.Format("'{0}' {1}: {2} {3}, and after that "
                + "was taken back the group does NOT read as it did before: {4} rule(s) where there "
                + "were {5}{6}. Heron stopped here so that the whole job is rolled back - check the "
                + "type's Routing Preferences in Revit before anything else is done to it.",
                type.Name, wantedGroupName, doing, notSwapped,
                rulesNow < 0 ? "an unreadable number of" : rulesNow.ToString(), ruleCount,
                ruleIndex >= ruleCount ? "" : string.Format(", and rule {0} has {1} criterion(s) where "
                    + "it had {2} and {3} '{4}'", ruleIndex,
                    criteriaNow < 0 ? "an unreadable number of" : criteriaNow.ToString(), criteriaSeen,
                    partNow != null && partNow.Equals(oldPartId) ? "still points at" : "no longer points at",
                    oldName)));
        }

        unverified.Add(ruleIndex < ruleCount
            ? string.Format("'{0}' {1}: {2} {3}. The rule was put back and read again: {4} rule(s), "
                + "{5} size window(s), still pointing at '{6}', as before.",
                type.Name, wantedGroupName, doing, notSwapped, rulesNow, criteriaNow, oldName)
            : string.Format("'{0}' {1}: {2} {3}. Nothing was left behind - the group was read again "
                + "and holds {4} rule(s), as before.", type.Name, wantedGroupName, doing, notSwapped,
                rulesNow));
        continue;
    }

    rulesChanged++;
    if (newRange != null) rangesSet++;
    if (type is PipeType) changedDomains.Add(Domain.DomainPiping);
    else if (type is DuctType) changedDomains.Add(Domain.DomainHvac);
    if (removes)
    {
        findings.Add(string.Format("'{0}' {1}: removed rule {2}, '{3}' ({4}); the group now holds {5} "
            + "rule(s)", type.Name, wantedGroupName, ruleIndex, oldName, rangeText(oldRange), rulesWanted));
        if (rulesWanted == 0)
        {
            findings.Add(string.Format("'{0}' now has NO {1} rule, so that type will place no {1} part "
                + "at all.", type.Name, wantedGroupName));
        }
    }
    else if (moves)
    {
        findings.Add(string.Format("'{0}' {1}: moved '{2}' ({3}) from position {4} to {5}", type.Name,
            wantedGroupName, oldName, rangeText(oldRange), ruleIndex, toIndex));
    }
    else if (adds)
    {
        findings.Add(string.Format("'{0}' {1}: added '{2}' at position {3} for {4}; the group now "
            + "holds {5} rule(s)", type.Name, wantedGroupName, partWantedName, ruleIndex,
            rangeText(newRange), rulesWanted));
    }
    else if (wantedMode == "size")
    {
        findings.Add(string.Format("'{0}' {1} rule {2}, '{3}': size range {4} -> {5}", type.Name,
            wantedGroupName, ruleIndex, oldName, rangeText(oldRange), rangeText(newRange)));
    }
    else if (newRange != null)
    {
        findings.Add(string.Format("'{0}' {1} rule {2}: '{3}' -> '{4}', size range {5} -> {6}",
            type.Name, wantedGroupName, ruleIndex, oldName, partWantedName, rangeText(oldRange),
            rangeText(newRange)));
    }
    else
    {
        findings.Add(string.Format("'{0}' {1} rule {2}: '{3}' -> '{4}', {5} size window(s) "
            + "carried across", type.Name, wantedGroupName, ruleIndex, oldName, partWantedName,
            criteria.Count));
    }
}

if (rulesChanged == 0 && alreadyCorrect.Count == 0)
{
    var reasons = findings.Concat(notRoutable).Concat(unverified).ToList();
    if (reasons.Count > 0) problem = string.Join(" ", reasons);
}

findings.Insert(0, string.Format("{0} rule(s) {1} across {2} type(s) examined; {3} already "
    + "correct, {4} unverified, {5} thing(s) with no routing preferences",
    rulesChanged, adds ? "added" : removes ? "removed" : moves ? "moved"
        : setsJunction ? "set" : "changed", typesTouched, alreadyCorrect.Count, unverified.Count,
    notRoutable.Count));

// VERSION 4 (row 5b-2272): A PART REVIT CANNOT INSERT IS SAID, AND KEPT. A
// pipe-fitting family with no connectors went into a Unions rule with no word,
// and every union Revit tried after it failed (row 5b-2271). Revit's own dialog
// takes such a part too, so the change stands - the modeller's to keep - and
// the warning goes second in the findings, where a reader of the first three
// sees it. The count is READ: off a placed copy of the part in the model, or a
// trial copy placed and rolled back in a SubTransaction of its own; where
// neither can be read, nothing is claimed.
if (rulesChanged > 0 && !removes && !moves && !setsJunction && wantedMode != "size"
    && wantedPart is FamilySymbol && wantedGroup != RoutingPreferenceRuleGroupType.Segments)
{
    var partSymbol = (FamilySymbol)wantedPart;
    // VERSION 6 (row 5b-3099): SWITCHED ON, FOR GOOD. The types of a family just loaded are
    // not active, and Revit refuses every fitting of one with no reason. The trial below
    // switched it on and was rolled back, so the rule pointed at a part Revit would not
    // insert. Here, outside that trial, it stays on with the rule it was put in.
    if (!partSymbol.IsActive)
    {
        try
        {
            partSymbol.Activate();
            doc.Regenerate();
            findings.Insert(1, string.Format("'{0}' was never placed yet in this model, so it was switched on: Revit "
                + "refuses a fitting of a part that is not.", partLabel(partSymbol)));
        }
        catch (Exception failure)
        {
            findings.Insert(1, string.Format("WARNING: '{0}' was never placed yet in this model, and Revit would not switch "
                + "it on - {1}. Place one by hand and delete it, or Revit refuses its fittings.",
                partLabel(partSymbol), failure.Message.TrimEnd('.', ' ')));
        }
    }
    // Junctions holds tees AND taps, and how many connectors a tap needs is
    // not settled (docs/43-building-revit-families.md - one source says 2,
    // another implies 1), so that row only flags a part with none at all.
    var needed = wantedGroup == RoutingPreferenceRuleGroupType.Caps ? 1
        : wantedGroup == RoutingPreferenceRuleGroupType.Junctions ? 1
        : wantedGroup == RoutingPreferenceRuleGroupType.Crosses ? 4 : 2;
    Func<FamilyInstance, Domain, int[]> countOn = (instance, domain) =>
    {
        if (instance == null || instance.MEPModel == null) return new[] { 0, 0 };
        var connectorManager = instance.MEPModel.ConnectorManager;
        if (connectorManager == null) return new[] { 0, 0 };
        int ofDomain = 0, all = 0;
        foreach (Connector connector in connectorManager.Connectors)
        {
            if (connector == null) continue;
            all++;
            try { if (connector.Domain == domain) ofDomain++; } catch (Exception) { }
        }
        return new[] { ofDomain, all };
    };
    foreach (var domain in changedDomains)
    {
        int[] counted = null;
        try
        {
            var placed = new FilteredElementCollector(doc)
                .WherePasses(new FamilyInstanceFilter(doc, partSymbol.Id))
                .FirstElement() as FamilyInstance;
            if (placed != null) counted = countOn(placed, domain);
        }
        catch (Exception) { counted = null; }

        if (counted == null)
        {
            using (var trial = new SubTransaction(doc))
            {
                try
                {
                    trial.Start();
                    if (!partSymbol.IsActive) partSymbol.Activate();
                    FamilyInstance copy = null;
                    try
                    {
                        copy = doc.Create.NewFamilyInstance(XYZ.Zero, partSymbol, StructuralType.NonStructural);
                    }
                    catch (Exception)
                    {
                        var level = new FilteredElementCollector(doc).OfClass(typeof(Level)).FirstElement() as Level;
                        if (level != null)
                            copy = doc.Create.NewFamilyInstance(XYZ.Zero, partSymbol, level, StructuralType.NonStructural);
                    }
                    // Regenerated before it is counted, so a copy placed a
                    // moment ago lists every connector its family has.
                    if (copy != null) { doc.Regenerate(); counted = countOn(copy, domain); }
                }
                catch (Exception) { counted = null; }
                finally
                {
                    if (trial.HasStarted() && !trial.HasEnded()) trial.RollBack();
                }
            }
        }

        if (counted != null && counted[0] < needed)
        {
            var kindWord = domain == Domain.DomainPiping ? "pipe" : "duct";
            findings.Insert(1, string.Format("WARNING: '{0}' has {1} {2} connector(s) of its {3}, and a "
                + "{4} part needs {5} - Revit cannot insert it, so a {4} fitting on that type that comes to "
                + "this rule will fail. The change is kept, as Revit's own dialog keeps it. Put a part with "
                + "{2} connectors in that row, or add them to the family (REPORT_FAMILY_CONNECTORS in it "
                + "shows them).",
                partLabel(partSymbol), counted[0], kindWord, counted[1], wantedGroupName, needed));
        }
    }
}

if (rulesChanged > 0)
{
    findings.Add("Editing a type changes EVERY element of that type, not only the ones handed "
        + "in. One Ctrl+Z puts all of this back in a single step.");
}

// A NEW RANGE CAN OPEN A GAP. Sizes outside every rule's range get no part at
// all, and nothing here looks for them - that is REPORT_ROUTING_PREFERENCES.
if (rangesSet > 0)
{
    findings.Add("A size outside every rule's range gets no part at all, with no warning. "
        + "REPORT_ROUTING_PREFERENCES on the same type shows each rule's range, to check none was "
        + "left uncovered.");
}

// NOT ALL-OR-NOTHING, SAID. See the header.
if (rulesChanged > 0 && unverified.Count > 0)
{
    findings.Add(string.Format("{0} rule(s) were changed and are part of this job; {1} could not "
        + "be and were put back as they were. The job is not all-or-nothing: keeping it keeps the "
        + "{0} that changed, and one Undo takes them back.", rulesChanged, unverified.Count));
}
