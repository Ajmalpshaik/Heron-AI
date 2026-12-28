// NOT STANDALONE. Assumes `doc`, `elements`, `couplerType`, `barEnd` and
// `between` are in scope; leaves `placed`, `alreadyCoupled`, `skipped`,
// `couplerTypes`, `report`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). One call is one undo entry and
// the caller owns it. Each coupler is made inside a SubTransaction of its own
// within it, so a coupler Revit refuses leaves nothing behind and the rest of
// the batch stands.
//
// REVIT'S STRUCTURE > REINFORCEMENT > REBAR COUPLER, both of its placements:
// "Coupler at bar end" caps one end of a bar (or of every bar in a rebar set),
// and "Coupler between bars" joins two bars that meet end to end. The API is
// one call, the same on every release 2020 to 2027 (read with
// tools/api-surface --members on 2026-11-01):
//   RebarCoupler.Create(doc, couplerTypeId, first, second, out RebarCouplerError)
// with RebarReinforcementData.Create(rebarId, end) for each bar end - end 0 is
// the bar's Start and 1 its End - and `second` null to cap a single end.
//
// THE COUPLER TYPE IS NEVER GUESSED. It is a type of the Structural Rebar
// Couplers category (OST_Coupler), named by the modeller exactly - its type
// name, or "Family: Type" where two families share a type name. None named,
// one not loaded, or a name two families share: NOTHING IS MADE and the loaded
// coupler types are listed in `couplerTypes`.
//
// WHICH END. `barEnd` is "both" (left out), "start" or "end" - Revit's own
// Start and End of the bar - or "top" or "bottom", read from the bar's own
// centre line: the end that is higher (or lower). A bar whose two ends are at
// the same height has no top; it is named and left, never given one.
// "between" ignores `barEnd`: the ends joined are the ends where two selected
// bars meet, and an end two other bars meet is named and left, never paired by
// a rule Heron chose.
//
// SKIPPED, NEVER DOUBLED: a bar end that already has a coupler (Rebar.
// GetCouplerId) is left as it was and named in `alreadyCoupled`; a pair where
// either end already has one likewise.
//
// REVIT'S REFUSALS IN PLAIN WORDS. Every RebarCouplerError value that is on all
// the releases 2020 to 2027 is said per bar end - a hook on that end, a coupler
// type for another bar size, bars that do not touch, are not in line or not
// parallel, or rebar sets laid out differently. One a later release added is
// given by its own name.
//
// VERSION 2 (2026-12-28, rows 5b-2740 and 5b-2741) - AN END IS A PLACE, NOT A
// NUMBER. Seen on Revit 2024: once a bar takes a coupler Revit may turn it round,
// and end 0 and end 1 change places. The coupler asked on the End stood there,
// the read back asked the other end and said it was not, and the next call for
// "end" capped the start. So each end is remembered by its POINT before anything
// is made; the number is worked out from that point just before each coupler,
// and a coupler counts where it STANDS (RebarCoupler.GetPointsForPlacement). One
// that lands on the other end is rolled back and asked for once more under the
// other number. When every end was refused the call says so in `refused`, and
// the coupler type is not left switched on.
//
// STRUCTURAL SETTINGS > REBAR SETTINGS. When "Include end treatments in Rebar
// Shape definition" is on (ReinforcementSettings.RebarShapeDefinesEndTreatments),
// Revit may refuse a coupler or change a bar's shape to carry it. Heron does
// not change a project setting: it is read, named in the findings, and named
// again beside every coupler Revit refused.
//
// READ BACK: after a regenerate each bar asked is read again, and a coupler
// counts when that bar holds it - under either number - and it stands at the end
// asked. One that was made and cannot be read so is named by its id. Ids are
// carried and compared as ElementId, never read as numbers.

var placed = new List<ElementId>();
var alreadyCoupled = new List<string>();
var skipped = new List<string>();
var couplerTypes = new List<string>();
var findings = new List<string>();
var lines = new List<string>();
string refused = "";

// Two bar ends this close count as meeting, for "between". Revit itself
// decides whether they TOUCH (BarsNotTouching); this only pairs them.
const double MeetFeet = 10.0 / 304.8;
const double LevelFeet = 1.0 / 304.8;

Func<Element, string> name = one =>
{
    if (one == null) return "(nothing)";
    var category = one.Category != null ? one.Category.Name : "Element";
    string label = null;
    try { label = one.Name; } catch { label = null; }
    return category + " " + one.Id + (string.IsNullOrEmpty(label) ? "" : " \"" + label + "\"");
};
Func<int, string> endWord = e => e == 0 ? "Start" : "End";

Func<RebarCouplerError, string> sayError = error =>
{
    switch (error)
    {
        case RebarCouplerError.IncorrectInputData:
            return "Revit did not accept this bar end for a coupler (incorrect input)";
        case RebarCouplerError.DifferentLayout:
            return "the two rebar sets are laid out differently - a coupler between sets needs the same layout, number and spacing";
        case RebarCouplerError.BarsNotTouching:
            return "the two bars do not touch end to end";
        case RebarCouplerError.IncorrectEndTreatmentHook:
            return "this bar end has a hook - a coupler goes only on an end with no hook";
        case RebarCouplerError.IncorrectEndTreatmentCoupler:
            return "this bar end already has a coupler, or an end treatment that does not suit this one";
        case RebarCouplerError.InvalidDiameter:
            return "this coupler type is made for another bar size";
        case RebarCouplerError.InconsistentShape:
            return "Revit says the bar's shape is not right for a coupler";
        case RebarCouplerError.CurvesOtherThanLine:
            return "the bar is curved at this end - a coupler goes on a straight leg";
        case RebarCouplerError.BarSegmentSmallerThanEngagement:
            return "the bar's last leg is shorter than the length this coupler grips";
        case RebarCouplerError.VaryingDistanceBetweenDistributionsBars:
            return "the bars of the two sets are not the same distance apart";
        case RebarCouplerError.BarSegementsAreNotParallel:
            return "the end segments of the two bars are not parallel";
        case RebarCouplerError.BarSegmentsAreNotOnSameLine:
            return "the end segments of the two bars are not in line";
        default:
            return "Revit refused it (" + error + ")";
    }
};

// ---- the project setting that can block a coupler ----
var shapeHoldsEndTreatments = false;
try
{
    var settings = ReinforcementSettings.GetReinforcementSettings(doc);
    shapeHoldsEndTreatments = settings != null && settings.RebarShapeDefinesEndTreatments;
}
catch { shapeHoldsEndTreatments = false; }
var settingNote = shapeHoldsEndTreatments
    ? " Structural Settings > Rebar Settings has \"Include end treatments in Rebar Shape definition\" ON - with it on Revit can refuse a coupler; it is a project setting Heron does not change."
    : "";

// ---- the coupler types loaded ----
var symbols = new FilteredElementCollector(doc)
    .OfClass(typeof(FamilySymbol))
    .OfCategory(BuiltInCategory.OST_Coupler)
    .Cast<FamilySymbol>()
    .OrderBy(s => s.FamilyName + ": " + s.Name)
    .ToList();
foreach (var s in symbols) couplerTypes.Add(s.FamilyName + ": " + s.Name);

// A family can stand in the model with no type in it: it is there, loading it
// again says so, and nothing can be placed from it (row 5b-2742).
var couplerCategory = new ElementId(BuiltInCategory.OST_Coupler);
var emptyFamilies = new FilteredElementCollector(doc).OfClass(typeof(Family)).Cast<Family>()
    .Where(f => f.FamilyCategory != null && f.FamilyCategory.Id == couplerCategory && f.GetFamilySymbolIds().Count == 0)
    .Select(f => "\"" + f.Name + "\"").OrderBy(n => n).ToList();
var emptyNote = emptyFamilies.Count == 0 ? ""
    : " The coupler famil" + (emptyFamilies.Count == 1 ? "y " : "ies ") + string.Join(", ", emptyFamilies)
        + (emptyFamilies.Count == 1 ? " is" : " are") + " in this model with NO TYPES, so nothing can be placed from "
        + (emptyFamilies.Count == 1 ? "it" : "them") + " - run LOAD_FAMILY on the family file with reload=true, which brings the file's types.";

// The bar size a coupler type says it is for: Bar Size 1, and Bar Size 2 where
// it differs. Empty when the type does not carry them.
Func<FamilySymbol, string> barSizeOf = s =>
{
    var said = new List<string>();
    foreach (var sizeParameter in new[] { BuiltInParameter.COUPLER_MAIN_BAR_SIZE, BuiltInParameter.COUPLER_COUPLED_BAR_SIZE })
    {
        string text = null;
        try
        {
            var parameter = s.get_Parameter(sizeParameter);
            if (parameter != null) text = parameter.AsValueString() ?? parameter.AsString();
        }
        catch { text = null; }
        if (!string.IsNullOrEmpty(text) && !said.Contains(text)) said.Add(text);
    }
    return string.Join(" to ", said);
};

FamilySymbol chosen = null;
var asked = (couplerType ?? "").Trim();
if (symbols.Count == 0)
    refused = "No coupler type is loaded in this model" + (emptyNote == "" ? " - load a Structural Rebar Couplers family first." : "." + emptyNote)
        + " NOTHING WAS MADE.";
else if (asked == "" || asked.Equals("none", StringComparison.OrdinalIgnoreCase))
    refused = "No coupler type was named - Heron never chooses one. Loaded: " + string.Join(", ", couplerTypes)
        + ". Say which. NOTHING WAS MADE.";
else
{
    var byFull = symbols.Where(s => (s.FamilyName + ": " + s.Name) == asked
                                 || (s.FamilyName + " : " + s.Name) == asked).ToList();
    var byName = symbols.Where(s => s.Name == asked).ToList();
    if (byFull.Count == 1) chosen = byFull[0];
    else if (byName.Count == 1) chosen = byName[0];
    else if (byName.Count > 1)
        refused = "\"" + asked + "\" is a type in " + byName.Count + " coupler families ("
            + string.Join(", ", byName.Select(s => s.FamilyName + ": " + s.Name))
            + ") - say which as \"Family: Type\". NOTHING WAS MADE.";
    else
        refused = "No coupler type named \"" + asked + "\" is loaded. Loaded: " + string.Join(", ", couplerTypes)
            + "." + emptyNote + " NOTHING WAS MADE.";
}

// ---- which end ----
var which = (barEnd ?? "").Trim().ToLowerInvariant();
if (which == "" || which == "ends" || which == "both ends") which = "both";
if (refused == "" && !between
    && which != "both" && which != "start" && which != "end" && which != "top" && which != "bottom")
    refused = "\"" + barEnd + "\" is not a bar end - say start, end, both, top or bottom. NOTHING WAS MADE.";

// ---- the bars ----
var bars = new List<Rebar>();
if (refused == "")
{
    foreach (var element in elements)
    {
        if (element == null) continue;
        var bar = element as Rebar;
        if (bar == null)
        {
            skipped.Add(name(element) + ": not a rebar bar or rebar set - a coupler goes on rebar only.");
            continue;
        }
        bars.Add(bar);
    }
    if (bars.Count == 0)
        refused = "None of the " + skipped.Count + " element(s) given is a rebar bar or set. NOTHING WAS MADE.";
    else if (between && bars.Count < 2)
        refused = "Coupler between bars joins two bars - only one rebar was given. NOTHING WAS MADE.";
}

// The two end points of a bar's centre line, hooks left out, read from the
// first bar position that exists (a set may leave its first bar out).
Func<Rebar, XYZ[]> endsOf = bar =>
{
    try
    {
        var position = 0;
        var count = Math.Max(1, bar.NumberOfBarPositions);
        while (position < count && !bar.DoesBarExistAtPosition(position)) position++;
        if (position >= count) return null;
        var curves = bar.GetCenterlineCurves(false, true, true, MultiplanarOption.IncludeOnlyPlanarCurves, position);
        if (curves == null || curves.Count == 0) return null;
        return new[] { curves[0].GetEndPoint(0), curves[curves.Count - 1].GetEndPoint(1) };
    }
    catch { return null; }
};

// ---- an end of a bar is a place (version 2) ----
// A bar end is carried as the bar, the number Revit gave it before anything was
// made, its point then, and the point of the bar's other end. The points are
// null when the centre line could not be read.
Func<XYZ, string> at = p => p == null ? "" : " at (" + Math.Round(p.X * 304.8) + ", " + Math.Round(p.Y * 304.8) + ", "
    + Math.Round(p.Z * 304.8) + ") mm";

Func<Rebar, int, ElementId> heldAt = (bar, number) =>
{
    try { return bar.GetCouplerId(number) ?? ElementId.InvalidElementId; } catch { return ElementId.InvalidElementId; }
};

// Where a coupler stands: one point, or one per bar of a set. Null when Revit
// does not say.
Func<ElementId, IList<XYZ>> placesOf = id =>
{
    try
    {
        var one = doc.GetElement(id) as RebarCoupler;
        var places = one == null ? null : one.GetPointsForPlacement();
        return places == null || places.Count == 0 ? null : places;
    }
    catch { return null; }
};

// False on a closed bar, whose two ends are one place: there only the number
// can tell them apart.
Func<Tuple<Rebar, int, XYZ, XYZ>, bool> hasTwoPlaces = end =>
    end.Item3 != null && end.Item4 != null && end.Item3.DistanceTo(end.Item4) > MeetFeet;

// A coupler stands a little way along the bar from the end it caps, and a set's
// stand side by side - so this asks which END it is nearer, never how near.
Func<IList<XYZ>, Tuple<Rebar, int, XYZ, XYZ>, bool> isAtEnd = (places, end) =>
    places.Min(p => p.DistanceTo(end.Item3)) < places.Min(p => p.DistanceTo(end.Item4));

// The number Revit gives that end NOW. A coupler already on the bar says it
// best - its place and the number Revit holds it under; else the centre line.
Func<Tuple<Rebar, int, XYZ, XYZ>, int> numberNow = end =>
{
    if (!hasTwoPlaces(end)) return end.Item2;
    foreach (var number in new[] { 0, 1 })
    {
        var held = heldAt(end.Item1, number);
        var places = held == ElementId.InvalidElementId ? null : placesOf(held);
        if (places != null) return isAtEnd(places, end) ? number : 1 - number;
    }
    var points = endsOf(end.Item1);
    if (points == null) return end.Item2;
    return points[end.Item2].DistanceTo(end.Item3) <= points[1 - end.Item2].DistanceTo(end.Item3) ? end.Item2 : 1 - end.Item2;
};

// The coupler standing at that end, whatever number Revit holds it under.
Func<Tuple<Rebar, int, XYZ, XYZ>, ElementId> couplerOn = end =>
{
    foreach (var number in new[] { 0, 1 })
    {
        var held = heldAt(end.Item1, number);
        if (held == ElementId.InvalidElementId) continue;
        var places = hasTwoPlaces(end) ? placesOf(held) : null;
        if (places == null ? number == numberNow(end) : isAtEnd(places, end)) return held;
    }
    return ElementId.InvalidElementId;
};

// Is this coupler on every end asked? 1 yes; -1 no, it stands at a bar's other
// end; 0 Revit does not say.
Func<ElementId, List<Tuple<Rebar, int, XYZ, XYZ>>, int> standsOn = (id, barEnds) =>
{
    var answer = 1;
    foreach (var end in barEnds)
    {
        var places = hasTwoPlaces(end) ? placesOf(id) : null;
        if (places != null && !isAtEnd(places, end)) return -1;
        if (couplerOn(end) != id) answer = 0;
    }
    return answer;
};

// What was asked: the coupler made, and every bar end it should now sit on.
var made = new List<Tuple<ElementId, List<Tuple<Rebar, int, XYZ, XYZ>>, string>>();
var wrongSize = false;
var unread = 0;

Action<List<Tuple<Rebar, int, XYZ, XYZ>>, string> makeOne = (barEnds, label) =>
{
    // The numbers are read HERE, just before the coupler, because the one made
    // before it may have turned this bar round.
    var numbers = barEnds.Select(e => numberNow(e)).ToList();
    for (var attempt = 0; attempt < 2; attempt++)
    {
        var redrawFailed = false;
        var step = new SubTransaction(doc);
        try
        {
            step.Start();
            // Inside the step, so a type switched on for a coupler Revit then
            // refuses goes back with it and the model is left as it was.
            if (!chosen.IsActive)
            {
                chosen.Activate();
                try { doc.Regenerate(); } catch { redrawFailed = true; throw; }
            }
            var first = RebarReinforcementData.Create(barEnds[0].Item1.Id, numbers[0]);
            var second = barEnds.Count > 1 ? RebarReinforcementData.Create(barEnds[1].Item1.Id, numbers[1]) : null;
            RebarCouplerError error;
            var coupler = RebarCoupler.Create(doc, chosen.Id, first, second, out error);
            if (coupler == null || error != RebarCouplerError.ValidationSuccessfuly)
            {
                if (error == RebarCouplerError.InvalidDiameter) wrongSize = true;
                step.RollBack();
                skipped.Add(label + ": not placed - " + sayError(error) + "." + settingNote);
                return;
            }
            var couplerId = coupler.Id;
            try { doc.Regenerate(); } catch { redrawFailed = true; throw; }
            if (standsOn(couplerId, barEnds) < 0)
            {
                step.RollBack();
                if (barEnds.Count == 1 && attempt == 0) { numbers[0] = 1 - numbers[0]; continue; }
                skipped.Add(label + ": Revit put the coupler on the other end of the bar, so it was taken out again - nothing was left there.");
                return;
            }
            step.Commit();
            made.Add(Tuple.Create(couplerId, barEnds, label));
            return;
        }
        catch (Exception ex)
        {
            // A model that will not redraw is not read or changed again: the
            // whole call goes back.
            if (redrawFailed) throw;
            if (step.HasStarted() && !step.HasEnded()) step.RollBack();
            skipped.Add(label + ": Revit refused it - " + ex.Message + settingNote);
            return;
        }
    }
};

if (refused == "" && !between)
{
    foreach (var bar in bars)
    {
        var points = endsOf(bar);
        var endsAsked = new List<int>();
        if (which == "both") { endsAsked.Add(0); endsAsked.Add(1); }
        else if (which == "start") endsAsked.Add(0);
        else if (which == "end") endsAsked.Add(1);
        else
        {
            if (points == null)
            {
                skipped.Add(name(bar) + ": its centre line could not be read, so which end is the " + which + " is not known - left.");
                continue;
            }
            var rise = points[1].Z - points[0].Z;
            if (Math.Abs(rise) < LevelFeet)
            {
                skipped.Add(name(bar) + ": both ends are at the same height, so it has no " + which + " end - say start or end. Left.");
                continue;
            }
            var startIsTop = rise < 0;
            endsAsked.Add((which == "top") == startIsTop ? 0 : 1);
        }

        // Remembered before the first coupler: the point of each end asked.
        var remembered = endsAsked.Select(e => Tuple.Create(bar, e, points == null ? null : points[e],
            points == null ? null : points[1 - e])).ToList();
        foreach (var end in remembered)
        {
            var label = name(bar) + " at its " + endWord(end.Item2) + (which == "top" || which == "bottom" ? " (" + which + ")" : "")
                + at(end.Item3);
            var existing = couplerOn(end);
            if (existing != ElementId.InvalidElementId)
            {
                alreadyCoupled.Add(label + ": already has coupler " + existing + " - left as it was.");
                continue;
            }
            // "start" and "end" are Revit's words for this bar as it is now, and
            // a bar that took a coupler may have been turned round since.
            if (which == "start" || which == "end")
            {
                var otherEnd = Tuple.Create(bar, 1 - end.Item2, end.Item4, end.Item3);
                var onOther = couplerOn(otherEnd);
                if (onOther != ElementId.InvalidElementId)
                    lines.Add(name(bar) + ": its other end" + at(end.Item4) + " already carries coupler " + onOther
                        + ". Revit may turn a bar round when it takes a coupler, so its " + endWord(end.Item2)
                        + " is now" + at(end.Item3) + " - check that this is the end you mean.");
            }
            makeOne(new List<Tuple<Rebar, int, XYZ, XYZ>> { end }, label);
        }
    }
}

if (refused == "" && between)
{
    var allEnds = new List<Tuple<Rebar, int, XYZ, XYZ>>();
    foreach (var bar in bars)
    {
        var points = endsOf(bar);
        if (points == null)
        {
            skipped.Add(name(bar) + ": its centre line could not be read, so where it meets another bar is not known - left.");
            continue;
        }
        allEnds.Add(Tuple.Create(bar, 0, points[0], points[1]));
        allEnds.Add(Tuple.Create(bar, 1, points[1], points[0]));
    }

    var paired = new HashSet<string>();
    var anyMeeting = new HashSet<ElementId>();
    foreach (var one in allEnds)
    {
        var key = one.Item1.Id + "/" + one.Item2;
        if (paired.Contains(key)) continue;
        var partners = allEnds.Where(o => o.Item1.Id != one.Item1.Id && o.Item3.DistanceTo(one.Item3) <= MeetFeet).ToList();
        if (partners.Count == 0) continue;
        anyMeeting.Add(one.Item1.Id);
        var label = name(one.Item1) + " " + endWord(one.Item2);
        if (partners.Count > 1)
        {
            paired.Add(key);
            foreach (var p in partners) { paired.Add(p.Item1.Id + "/" + p.Item2); anyMeeting.Add(p.Item1.Id); }
            skipped.Add(label + ": " + partners.Count + " other selected bars meet it here ("
                + string.Join(", ", partners.Select(p => name(p.Item1))) + ") - select the two to join. Left.");
            continue;
        }
        var other = partners[0];
        var otherKey = other.Item1.Id + "/" + other.Item2;
        if (paired.Contains(otherKey)) continue;
        paired.Add(key);
        paired.Add(otherKey);
        anyMeeting.Add(other.Item1.Id);
        var pairLabel = label + " to " + name(other.Item1) + " " + endWord(other.Item2);

        var hereHas = couplerOn(one);
        var thereHas = couplerOn(other);
        var hereTaken = hereHas != ElementId.InvalidElementId;
        if (hereTaken || thereHas != ElementId.InvalidElementId)
        {
            alreadyCoupled.Add(pairLabel + ": already has coupler " + (hereTaken ? hereHas : thereHas) + " - left as it was.");
            continue;
        }
        makeOne(new List<Tuple<Rebar, int, XYZ, XYZ>> { one, other }, pairLabel);
    }
    foreach (var bar in bars)
        if (!anyMeeting.Contains(bar.Id) && allEnds.Any(o => o.Item1.Id == bar.Id))
            skipped.Add(name(bar) + ": no other selected bar meets it end to end - nothing joined.");
}

// ---- read back ----
if (made.Count > 0)
{
    doc.Regenerate();
    foreach (var m in made)
    {
        var coupler = doc.GetElement(m.Item1) as RebarCoupler;
        if (coupler == null)
        {
            skipped.Add(m.Item3 + ": coupler " + m.Item1 + " was made and is not in the model any more - nothing stands there.");
            continue;
        }
        var stands = standsOn(m.Item1, m.Item2);
        if (stands != 1)
        {
            // It is in the model, whatever could be read of it: say which one.
            unread++;
            skipped.Add(m.Item3 + ": coupler " + m.Item1 + " WAS MADE AND STANDS IN THE MODEL, but "
                + (stands < 0 ? "it reads back at the other end of the bar"
                    : "Revit does not say that it sits on " + (m.Item2.Count > 1 ? "both bar ends" : "that bar end"))
                + " - look at it, and delete it if it is not wanted.");
            continue;
        }
        var turned = new List<string>();
        foreach (var end in m.Item2)
        {
            if (!hasTwoPlaces(end)) continue;
            var number = heldAt(end.Item1, 0) == m.Item1 ? 0 : 1;
            if (number != end.Item2)
                turned.Add("Revit now calls that end of " + end.Item1.Id + " its " + endWord(number) + ", not its " + endWord(end.Item2));
        }
        var quantity = 1;
        try { quantity = coupler.GetCouplerQuantity(); } catch { quantity = 1; }
        placed.Add(m.Item1);
        lines.Add(m.Item3 + ": coupler " + m.Item1 + " \"" + chosen.FamilyName + ": " + chosen.Name + "\" placed"
            + (quantity > 1 ? " - " + quantity + " couplers, one per bar in the set" : "")
            + (turned.Count > 0 ? ". " + string.Join("; ", turned) : "") + ".");
    }
}

// Which size each loaded type is for, once, beside a refusal for the size.
if (wrongSize)
{
    var others = symbols.Take(30).Select(s =>
    {
        var size = barSizeOf(s);
        return s.FamilyName + ": " + s.Name + (size == "" ? "" : " (bar size " + size + ")");
    }).ToList();
    lines.Add("The coupler types loaded: " + string.Join(", ", others)
        + (symbols.Count > 30 ? " and " + (symbols.Count - 30) + " more" : "") + ". Name the one for this bar's size.");
}

if (refused == "")
    findings.Add(placed.Count + " coupler(s) placed and read back; " + alreadyCoupled.Count + " bar end(s) already had one; "
        + skipped.Count + (unread > 0 ? " named with why, " + unread + " of them MADE and standing in the model." : " skipped, each named with why."));

// NOTHING AT ALL WAS DONE, and each reason is a no: the call was refused. A bar
// end that already has a coupler is no refusal.
if (refused == "" && made.Count == 0 && alreadyCoupled.Count == 0 && skipped.Count > 0)
    refused = "No coupler was placed. " + string.Join(" ", skipped.Take(3)) + (skipped.Count > 3 ? " And " + (skipped.Count - 3) + " more." : "")
        + (wrongSize ? " " + lines[lines.Count - 1] : "") + " NOTHING WAS MADE.";
if (shapeHoldsEndTreatments) findings.Add(settingNote.Trim());
lines.AddRange(alreadyCoupled);
lines.AddRange(skipped);
if (refused != "") lines.Add(refused);
var report = string.Join(" | ", lines);
findings.AddRange(lines);
