// NOT STANDALONE. Assumes `doc` and `elements` are in scope; leaves `findings`,
// `heatingW`, `coolingW`, `airflowLs`, `notSpaces` and `noLoad` behind - and,
// since version 2, `specifiedSupplyLs`, `calculatedSupplyLs`,
// `specifiedReturnLs`, `specifiedExhaustLs`, `actualSupplyLs`,
// `actualReturnLs`, `actualExhaustLs`, `noDesignFigure` and `unplaced`.
//
// VERSION 2 (2026-11-01) took in REPORT_SPACE_AIRFLOW, which is DEPRECATED,
// merged into this card. What it read that this did not is read here now:
// the SPECIFIED (typed) supply, return and exhaust airflow and the ACTUAL
// supply, return and exhaust - the sum of what the space's terminals carry,
// Revit's own figure - in litres per second; `noDesignFigure`, the spaces
// with no typed airflow of any kind, so a zero-against-zero space never reads
// as balanced; and `unplaced`, a space with no area, named and not read.
//
// TYPED AND CALCULATED ARE KEPT APART - the safer of the two cards' rules.
// `airflowLs` is what version 1 gave: the typed figure where one was entered,
// the calculated one otherwise, and the finding says which. The design TARGET
// is never taken from a calculated figure silently: `specifiedSupplyLs` holds
// only what was typed, `calculatedSupplyLs` only what the analysis gave, and
// `noDesignFigure` is decided on typed figures alone.
//
// READ ONLY. Opens no transaction and needs none.
//
// TWO CONVERSIONS, BOTH EXACT ARITHMETIC.
//
//   AIRFLOW  ft3/s to L/s. 1 ft = 0.3048 m EXACTLY by the definition of the
//            international inch, so 1 ft3 = 0.3048^3 m3 = 0.028316846592 m3 =
//            28.316846592 L. Exact, checkable on paper, same class as D-20's
//            304.8, and nothing for a unit API rewrite to reach.
//
//   LOAD     Revit's internal power unit is kg ft2 / s3 - the watt with the
//            metre made a foot - so 1 W = 1 / 0.3048^2 internal units and
//            watts = internal x 0.3048^2 = internal x 0.09290304, exactly
//            (version 4, FRAGMENT-ISSUES 5b-1628). Measured 2026-11-13, Revit
//            2024: a Design Heating Load of 3000 W is held as 32291.73, and
//            UnitUtils.ConvertToInternalUnits(3000, UnitTypeId.Watts) gave the
//            same. VERSIONS 1 TO 3 ASSUMED BTU PER SECOND and multiplied by
//            1055.05585262, so that 3000 W read 34069580 W - out by a constant
//            factor of about 11,356, the most dangerous shape a unit error
//            takes: each number looked plausible beside the others. The factor
//            is checked against Revit's own UnitUtils on the release that runs
//            (DisplayUnitType in 2020, UnitTypeId from 2021), as the electrical
//            cards check their volt; if the two disagree, Revit's own is used
//            and the disagreement is named. STILL THE FIRST THING TO CHECK
//            against a model: one space's load here, against what Revit puts
//            on screen.
//
// DESIGN AND CALCULATED ARE BOTH READ, AND WHICH ONE IS REPORTED IS SAID. The
// calculated figure comes from the heating and cooling analysis; the design
// figure is what a person typed and it overrides. Where they disagree it is
// either a deliberate decision or an analysis nobody re-ran, and reporting one
// number without saying which hides the difference.
//
// A ZERO IS NOT A LOAD. Handing back "0 W" puts a number-shaped non-answer in
// front of somebody sizing equipment.
//
// VERSION 5 (row 5b-2503) SAYS WHICH REASON IT IS. A space with no load was told
// that volumes were off or the space unbounded, when both were fine and the
// loads had never been calculated. The model's Area and Volume setting and the
// space's own volume are now read, one reason is given, and spaces that share it
// share one sentence with the count.
//
// VERSION 6 (2026-12-28, row 5b-2330): the space's number is said ONCE. Revit's
// own Name for a space has its number in it, so version 5 said "1 Office 1".

var findings = new List<string>();
var heatingW = new Dictionary<ElementId, double>();
var coolingW = new Dictionary<ElementId, double>();
var airflowLs = new Dictionary<ElementId, double>();
var notSpaces = new List<ElementId>();
var noLoad = new List<ElementId>();

// VERSION 2, from REPORT_SPACE_AIRFLOW - see the header.
var specifiedSupplyLs = new Dictionary<ElementId, double>();
var calculatedSupplyLs = new Dictionary<ElementId, double>();
var specifiedReturnLs = new Dictionary<ElementId, double>();
var specifiedExhaustLs = new Dictionary<ElementId, double>();
var actualSupplyLs = new Dictionary<ElementId, double>();
var actualReturnLs = new Dictionary<ElementId, double>();
var actualExhaustLs = new Dictionary<ElementId, double>();
var noDesignFigure = new List<ElementId>();
var unplaced = new List<ElementId>();

// A built-in airflow parameter in Revit's internal cubic feet per second, 0
// when the space has none - REPORT_SPACE_AIRFLOW's own read.
Func<Element, BuiltInParameter, double> flowOf = (element, which) =>
{
    try
    {
        var p = element.get_Parameter(which);
        if (p != null && p.HasValue) return p.AsDouble();
    }
    catch (Exception) { }
    return 0.0;
};

// ONE LOAD FIGURE, READ ON ITS OWN (version 3, FRAGMENT-ISSUES 5b-323): null
// when Revit refuses it. The six figures were read inside one guard, and the
// calculated ones throw until Revit's own Heating and Cooling Loads analysis
// has run - so a Design Cooling Load somebody typed was lost with them and
// the space read "NO LOAD READABLE". Measured 2026-10-05 on Project2, Revit
// 2024: three Spaces holding typed design loads, all three called unreadable.
Func<Func<double>, double?> figure = read =>
{
    try { return read(); }
    catch (Exception) { return null; }
};

// Exact. See above.
var litresPerCubicFoot = 28.316846592;

// Exact, and checked against Revit's own (version 4). See above.
var wattsPerInternalLoad = 0.3048 * 0.3048;
double revitsWattsPerInternalLoad = wattsPerInternalLoad;
try
{
#if REVIT2020
    revitsWattsPerInternalLoad = UnitUtils.ConvertFromInternalUnits(1.0, DisplayUnitType.DUT_WATTS);
#else
    revitsWattsPerInternalLoad = UnitUtils.ConvertFromInternalUnits(1.0, UnitTypeId.Watts);
#endif
}
catch (Exception) { revitsWattsPerInternalLoad = wattsPerInternalLoad; }
if (Math.Abs(revitsWattsPerInternalLoad - wattsPerInternalLoad) > 1e-9 * wattsPerInternalLoad)
{
    var invariantCulture = System.Globalization.CultureInfo.InvariantCulture;
    findings.Add("Revit makes one internal load unit " + revitsWattsPerInternalLoad.ToString(invariantCulture)
        + " W where Heron expected " + wattsPerInternalLoad.ToString(invariantCulture)
        + " - the loads below use Revit's own.");
    wattsPerInternalLoad = revitsWattsPerInternalLoad;
}

// VERSION 5 (row 5b-2503): whether this model computes volumes at all - null
// when Revit would not say.
bool? volumesComputed = null;
try { volumesComputed = AreaVolumeSettings.GetAreaVolumeSettings(doc).ComputeVolumes; } catch (Exception) { }

// The rows below are gathered inside this block, so they are not in the answer:
// the reason, the space, its airflows, and whether it has any airflow.
{
// VERSION 6 (row 5b-2330): number, then the name alone. Where the Name parameter
// does not answer, Revit's own Name - which has the number in it already.
Func<Space, string> labelOf = one =>
{
    string alone = null;
    try
    {
        var nameParameter = one.get_Parameter(BuiltInParameter.ROOM_NAME);
        if (nameParameter != null) alone = nameParameter.AsString();
    }
    catch (Exception) { alone = null; }
    return (alone == null ? one.Name ?? "" : (one.Number ?? "") + " " + alone).Trim();
};
var withoutLoad = new List<Tuple<string, string, string, bool>>();
foreach (var element in elements)
{
    if (element == null) continue;

    var space = element as Space;

    // A Room is not a Space and carries no load. Recorded rather than skipped:
    // a model with rooms and no spaces answers nothing here, and that is the
    // finding, not an empty result.
    if (space == null) { notSpaces.Add(element.Id); continue; }

    var label = labelOf(space);

    // AN UNPLACED SPACE IS REPORTED, NOT HIDDEN (version 2, from
    // REPORT_SPACE_AIRFLOW). Revit gives it an area of zero and it carries no
    // meaningful load or flow; a space in the schedule that is not in the model
    // is a real finding, and reading it would print zeros as if they were
    // figures.
    double area = 0.0;
    try { area = space.Area; } catch (Exception) { area = 0.0; }
    if (area <= 0.0)
    {
        unplaced.Add(space.Id);
        findings.Add(string.Format("{0}  - NOT PLACED. In the schedule, not in the model - it has no area, "
            + "so nothing is read from it", label));
        continue;
    }

    // THE AIRFLOWS, TYPED AND ACTUAL (version 2). Read before the loads,
    // because they do not throw where the loads do, and a space whose loads
    // cannot be computed still has its typed design flow and its terminals.
    var typedSupply = flowOf(space, BuiltInParameter.ROOM_DESIGN_SUPPLY_AIRFLOW_PARAM);
    var typedReturn = flowOf(space, BuiltInParameter.ROOM_DESIGN_RETURN_AIRFLOW_PARAM);
    var typedExhaust = flowOf(space, BuiltInParameter.ROOM_DESIGN_EXHAUST_AIRFLOW_PARAM);
    var realSupply = flowOf(space, BuiltInParameter.ROOM_ACTUAL_SUPPLY_AIRFLOW_PARAM);
    var realReturn = flowOf(space, BuiltInParameter.ROOM_ACTUAL_RETURN_AIRFLOW_PARAM);
    var realExhaust = flowOf(space, BuiltInParameter.ROOM_ACTUAL_EXHAUST_AIRFLOW_PARAM);

    specifiedSupplyLs[space.Id] = typedSupply * litresPerCubicFoot;
    specifiedReturnLs[space.Id] = typedReturn * litresPerCubicFoot;
    specifiedExhaustLs[space.Id] = typedExhaust * litresPerCubicFoot;
    actualSupplyLs[space.Id] = realSupply * litresPerCubicFoot;
    actualReturnLs[space.Id] = realReturn * litresPerCubicFoot;
    actualExhaustLs[space.Id] = realExhaust * litresPerCubicFoot;

    // A SPACE WITH NO DESIGN FLOW LOOKS BALANCED - zero typed, zero actual,
    // difference zero. No typed target of ANY kind - supply, return and
    // exhaust all zero - is the case; a return-only space is not it. A
    // CALCULATED supply is never counted as a design target here.
    var noDesign = typedSupply <= 1e-9 && typedReturn <= 1e-9 && typedExhaust <= 1e-9;
    if (noDesign) noDesignFigure.Add(space.Id);

    var flows = string.Format(
        "; specified supply {0:0.#}, return {1:0.#}, exhaust {2:0.#} L/s; actual supply {3:0.#}, "
        + "return {4:0.#}, exhaust {5:0.#} L/s{6}",
        typedSupply * litresPerCubicFoot, typedReturn * litresPerCubicFoot, typedExhaust * litresPerCubicFoot,
        realSupply * litresPerCubicFoot, realReturn * litresPerCubicFoot, realExhaust * litresPerCubicFoot,
        noDesign ? " - NO DESIGN AIRFLOW TYPED: zero against zero is not a balance, nobody has designed it" : "");

    // THESE SIX PROPERTIES THROW, AND THE HANDLER FOR IT WAS UNREACHABLE.
    //
    // Found 2026-09-07 by running this against 16 spaces in Snowdon Towers: the
    // whole fragment died with Revit's own `Not Computed!`. That is what
    // DesignHeatingLoad and its siblings raise when the model's Areas and
    // Volumes computation is off, or the space is unbounded - or, seen on
    // 2026-12-27 on 67 spaces of the same sample with volumes on and a volume
    // each, when the loads were simply never calculated. Version 5 reads which.
    //
    // So the reads are guarded and a throw routes into that same `noLoad`
    // list, which is where it was always meant to end up. One space with
    // volumes off costs that space, not the report for the other fifteen -
    // the rule this file already applies everywhere else.
    //
    // EACH ON ITS OWN SINCE VERSION 3 (5b-323) - one refused figure costs that
    // figure, not the other five. `figure` catches `Exception` rather than
    // Revit's own exception type, and not by preference. Revit's exceptions
    // namespace is not among the ones the executor imports
    // (HeronFragmentImports), so the type cannot be named unqualified - and
    // naming it in full would put a vendor namespace inside `brain/`, which
    // check-structure refuses on sight, comments included: the adapter
    // boundary in docs/16 section 4. It is also what every other fragment in
    // this library does. The catch is narrow in REACH even if broad in TYPE:
    // it wraps one property read and nothing else.
    var designHeat = figure(() => space.DesignHeatingLoad);
    var calcHeat = figure(() => space.CalculatedHeatingLoad);
    var designCool = figure(() => space.DesignCoolingLoad);
    var calcCool = figure(() => space.CalculatedCoolingLoad);
    var designAir = figure(() => space.DesignSupplyAirflow);
    var calcAir = figure(() => space.CalculatedSupplyAirflow);
    // Named as the Properties palette names them, so the finding can say which.
    var refusedNames = new List<string>();
    if (!designHeat.HasValue) refusedNames.Add("Design Heating Load");
    if (!calcHeat.HasValue) refusedNames.Add("Calculated Heating Load");
    if (!designCool.HasValue) refusedNames.Add("Design Cooling Load");
    if (!calcCool.HasValue) refusedNames.Add("Calculated Cooling Load");
    if (!designAir.HasValue) refusedNames.Add("Specified Supply Airflow");
    if (!calcAir.HasValue) refusedNames.Add("Calculated Supply Airflow");
    var refusedAny = refusedNames.Count > 0;

    // Design overrides calculated where somebody has entered one, which is what
    // Revit itself does. Zero means nothing was entered. A figure Revit
    // refused stays null - it is never read as zero.
    var heatIsDesign = designHeat.HasValue && designHeat.Value > 1e-9;
    var heat = heatIsDesign ? designHeat : calcHeat;

    var coolIsDesign = designCool.HasValue && designCool.Value > 1e-9;
    var cool = coolIsDesign ? designCool : calcCool;

    var airIsDesign = designAir.HasValue && designAir.Value > 1e-9;
    var air = airIsDesign ? designAir : calcAir;

    var anyFigure = (heat.HasValue && heat.Value > 1e-9) || (cool.HasValue && cool.Value > 1e-9)
        || (air.HasValue && air.Value > 1e-9);

    // NO FIGURE AT ALL, AND WHICH OF THE REASONS IT IS (version 5, row
    // 5b-2503). Said after the loop, once for each reason. A figure Revit
    // refused is not a zero, so a space it refused is told apart from one that
    // holds zeros.
    if (!anyFigure)
    {
        noLoad.Add(space.Id);
        var volume = figure(() => space.Volume);
        // Every figure read, and each one 0: the dictionaries hold them, as before.
        if (!refusedAny)
        {
            heatingW[space.Id] = 0.0;
            coolingW[space.Id] = 0.0;
            airflowLs[space.Id] = 0.0;
            calculatedSupplyLs[space.Id] = 0.0;
        }
        var because =
            volumesComputed == false
                ? "this model's Area and Volume Computations are set to Areas only, so Revit has no volume to work a "
                  + "load out from. Turn on Areas and Volumes, then calculate Heating and Cooling Loads (Analyze tab)"
            : volume.HasValue && volume.Value <= 1e-9
                ? "the space has an area and NO VOLUME, so there is nothing to work a load out from. Check its Upper "
                  + "Limit and Limit Offset, and the ceiling, floor or roof above it"
            : refusedAny && volumesComputed == true && volume.HasValue
                ? "Heating and Cooling Loads have never been calculated here - areas and volumes are on and the space "
                  + "has a volume. Calculate them (Analyze tab), or type design loads, and ask again"
            : refusedAny
                ? "Revit refused the figures. " + (volumesComputed.HasValue ? "" : "Whether areas and volumes are on could "
                  + "not be read. ") + (volume.HasValue ? "" : "The space's volume could not be read. ")
                  + "Heating and Cooling Loads may never have been calculated"
                : "Revit holds 0 for every load and for the supply airflow: nothing was typed, and Heating and Cooling "
                  + "Loads gave this space nothing";
        withoutLoad.Add(Tuple.Create(because, label, flows,
            typedSupply + typedReturn + typedExhaust + realSupply + realReturn + realExhaust > 1e-9));
        continue;
    }

    if (heat.HasValue) heatingW[space.Id] = heat.Value * wattsPerInternalLoad;
    if (cool.HasValue) coolingW[space.Id] = cool.Value * wattsPerInternalLoad;
    if (air.HasValue) airflowLs[space.Id] = air.Value * litresPerCubicFoot;
    if (calcAir.HasValue) calculatedSupplyLs[space.Id] = calcAir.Value * litresPerCubicFoot;

    var name = label;

    // Every figure says where it came from. A design figure that disagrees with
    // the calculated one is either a decision or a stale analysis, and the row
    // has to let somebody tell which. A figure Revit refused, with none entered
    // in its place, is said as that - never as a number (5b-323).
    Func<double?, string> missing = entered => entered.HasValue
        ? "NOT COMPUTED - Revit refused the calculated figure and none is entered"
        : "NOT READ - Revit refused the entered figure and the calculated one";
    findings.Add(string.Format(
        "{0}  - heating {1}, cooling {2}, supply {3}{4}{5}",
        name,
        heat.HasValue
            ? string.Format("{0:0} W ({1})", heat.Value * wattsPerInternalLoad, heatIsDesign ? "entered" : "calculated")
            : missing(designHeat),
        cool.HasValue
            ? string.Format("{0:0} W ({1})", cool.Value * wattsPerInternalLoad, coolIsDesign ? "entered" : "calculated")
            : missing(designCool),
        air.HasValue
            ? string.Format("{0:0.#} L/s ({1})", air.Value * litresPerCubicFoot, airIsDesign ? "entered" : "calculated")
            : missing(designAir),
        flows,
        refusedAny
            ? ". Revit refused " + string.Join(", ", refusedNames.ToArray()) + " for this space - a calculated "
              + "figure is not computed until Revit's own Heating and Cooling Loads analysis has run"
              + (volumesComputed == true ? "" : " with Area and Volume Computations on")
              + " - so only what could be read is reported"
            : ""));
}

// VERSION 5: EACH REASON ONCE, WITH ITS COUNT - 67 spaces with one reason were
// 67 copies of one sentence. The spaces are named when they are only some of
// those read. A space whose airflow is typed, or served by terminals, still gets
// its own line: that figure is not in the shared sentence.
var spacesRead = specifiedSupplyLs.Count;
foreach (var reason in withoutLoad.GroupBy(row => row.Item1))
{
    var rows = reason.ToList();
    if (rows.Count == 1)
    {
        findings.Add(string.Format("{0}  - NO LOAD: {1}{2}", rows[0].Item2, reason.Key, rows[0].Item3));
        continue;
    }
    var noFlow = rows.Count(row => !row.Item4);
    findings.Add(string.Format("{0} - NO LOAD: {1}{2}{3}",
        rows.Count == spacesRead ? "All " + rows.Count + " spaces" : rows.Count + " of " + spacesRead + " spaces",
        reason.Key,
        noFlow > 0
            ? string.Format(". {0} of them also have no airflow, typed or from a terminal: zero against zero is not a "
                + "balance, nobody has designed it", noFlow)
            : "",
        rows.Count == spacesRead ? ""
            : ". They are " + string.Join(", ", rows.Take(40).Select(row => row.Item2))
              + (rows.Count > 40 ? " and " + (rows.Count - 40) + " more" : "")));
    foreach (var row in rows.Where(row => row.Item4))
        findings.Add(string.Format("{0}  - no load{1}", row.Item2, row.Item3));
}
}
