// NOT STANDALONE. Assumes `doc`, `elements`, `targetVelocity`, `roundSizesMm`,
// `rectSizesMm` and `holdWidth` are in scope; leaves `sized`, `findings`,
// `noFlow` and `refused` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16). `targetVelocity` is m/s.
//
// VERSION 4 (2026-12-28, FRAGMENT-ISSUES row 5b-2911) - AN OPEN END MAKES THE
// FLOW TOO LOW, SO THE SIZE TOO SMALL, AND THAT IS SAID. Revit lets part of the
// air in at every open end of a system: a 200 L/s diffuser on a branch open at
// its far end gave the branch a Flow of 126.2 L/s (Revit 2024). The open ends of
// the systems these ducts are in are counted before the first write and named in
// `findings`, before the sizes. Every size is version 3's, and nothing is
// refused for it.
//
// VERSION 3 (2026-12-27, FRAGMENT-ISSUES row 5b-2521) - A LINED DUCT IS SIZED ON
// THE AIR IT HAS. The size Revit holds, and the size written here, are the
// OUTSIDE of the lining. Version 2 took them for the air's own, so on a lined
// duct it picked a size too small and gave a speed too low for it. Now the free
// size needed is worked out and the lining added on both sides, that is snapped
// up to the next size given, and the speed said is the one inside the lining.
// The aspect stays the outside one: it is about fitting and making the duct. A
// held side that is all lining, or a lining that cannot be read, refuses that
// duct before anything is written on it. Without a lining 0.0 is added and taken
// off, so every size and every word is version 2's. How the lining is found is
// MEASURE_MEP_VELOCITY's rule, in the same words.
//
// VERSION 5 (2026-12-28, FRAGMENT-ISSUES row 5b-2522) - AN OVAL IS SIZED ON AN
// OVAL'S AREA. It has less than the rectangle round it, and until now the card divided
// the area the air needs by the held side whatever the shape, so an oval came
// out a size too small and its speed read too low. The duct type says the shape;
// one that will not say it is refused by name. AN OVAL KEEPS THE WAY IT LIES:
// its free side stays on the same side of the held one, so a wide oval is never
// written higher than it is wide. Where the held side is the longer and no size
// up to it is enough, that duct is refused and nothing is written on it. Revit
// 2024 kept an oval 500x400, its width held; more is NOT KNOWN. Round and rectangular are untouched.
//
// ===========================================================================
// THE UNIT ASSUMPTION IS PRINTED BEFORE ANYTHING IS WRITTEN.
// ===========================================================================
//
// Revit's internal airflow unit is TAKEN to be cubic feet per second and
// converted at 0.028316846592 m3 per ft3 - exact arithmetic if that assumption
// holds, since 1 ft = 0.3048 m by definition. Reflection over an assembly shows
// a property type, never a unit.
//
// So the first line of the report puts the RAW internal value beside Revit's
// own display string for the same duct. Wrong assumption, and those two
// disagree obviously on the first run, before a single size is written.
//
// VERSION 2 (2026-11-20, WN-2): THE CHECK IS A GATE, NOT A LINE TO READ.
// Version 1 printed "If those disagree, STOP" and then wrote every size
// anyway - the check was left to whoever read the reply after the model had
// changed. Now, before any duct is touched, the first readable flow is
// converted twice: by the constant below, and by Revit's own
// UnitUtils.ConvertFromInternalUnits to litres per second (DisplayUnitType on
// Revit 2020, UnitTypeId from 2021 - the one adapter, `revitLitresPerSecond`).
// If the two disagree by more than one part in a million, or Revit's
// conversion cannot be read, NOTHING is written and `refused` says why. When
// they agree, every size is worked out exactly as version 1 worked it out.
//
// IT ALWAYS ROUNDS UP. Rounding down to the nearer standard size pushes the
// velocity ABOVE the design figure, and that is the direction that causes noise
// complaints and rework.
//
// ZERO FLOW IS NOT A SIZE. A duct connected to nothing carries zero, and zero
// sizes to nothing. Those are reported as NO FLOW, never sized to the smallest
// size in the list - a whole run with no flow is a connectivity problem and
// belongs to TRACE_CONNECTIVITY.
//
// SHAPE IS READ, NEVER GUESSED. Setting a diameter on a rectangular duct is
// refused by Revit. Which parameters the duct actually has is what decides, and
// its type says whether it is an oval (version 5).

var sized = 0;
var findings = new List<string>();
var noFlow = new List<ElementId>();
var refused = new List<string>();

var mmPerFoot = 304.8;
var cubicMetresPerCubicFoot = 0.028316846592;

// The release's own conversion of an internal airflow to litres per second
// (version 2, WN-2) - the second opinion the gate below asks for.
Func<double, double> revitLitresPerSecond = v => v;
#if REVIT2020
revitLitresPerSecond = v => UnitUtils.ConvertFromInternalUnits(v, DisplayUnitType.DUT_LITERS_PER_SECOND);
#else
revitLitresPerSecond = v => UnitUtils.ConvertFromInternalUnits(v, UnitTypeId.LitersPerSecond);
#endif

// Ascending, so the first one big enough is the next size UP.
var round = roundSizesMm.OrderBy(v => v).ToList();
var rect = rectSizesMm.OrderBy(v => v).ToList();

Func<List<double>, double, double> nextSizeUp = (sizes, needMm) =>
{
    foreach (var size in sizes) if (size >= needMm) return size;
    return -1.0;
};

// VERSION 3: how thick the lining is, in Revit's feet - 0.0 with none, and -1.0
// where there may be one and it could not be read.
Func<Element, double> liningOf = one =>
{
    var own = one.get_Parameter(BuiltInParameter.RBS_REFERENCE_LINING_THICKNESS);
    if (own != null && own.HasValue && own.StorageType == StorageType.Double && own.AsDouble() > 0.0)
        return own.AsDouble();

    ICollection<ElementId> layers;
    // Revit lines ducts, fittings and accessories, and refuses the question for
    // anything else - a flex duct. A DUCT that would not answer is not "none".
    try { layers = InsulationLiningBase.GetLiningIds(one.Document, one.Id); }
    catch (Exception) { return one is Duct ? -1.0 : 0.0; }
    if (layers == null) return 0.0;

    var thick = 0.0;
    foreach (var id in layers)
    {
        var layer = one.Document.GetElement(id) as DuctLining;
        if (layer == null) continue;
        try { thick += layer.Thickness; }
        catch (Exception) { return -1.0; }
    }
    return thick;
};
var linedSized = 0;

// VERSION 5: the free side an oval needs, from the area and the side held. Both
// halves are one oval's area turned round: the first where the free side comes
// out the longer, the second where it comes out the shorter. They meet at a round.
Func<double, double, double> ovalSide = (areaMm, held) =>
{
    var corners = 1.0 - Math.PI / 4.0;
    return areaMm >= Math.PI * held * held / 4.0
        ? areaMm / held + corners * held
        : (held - Math.Sqrt(held * held - 4.0 * corners * areaMm)) / (2.0 * corners);
};

// VERSION 4 (row 5b-2911): THE OPEN ENDS OF THE SYSTEMS THESE DUCTS ARE IN, in
// words, or nothing where there is none. An END connector for air with no other
// element's end, curve or surface connector joined to it. A ref to the element
// itself, to a system, or to a logical connector is not a joint - and nor is the
// INSULATION, which stands in every end's refs by a REFERENCE connector, open or
// joined (Revit 2024). IsConnected is not asked (REPORT_CONNECTORS's rule). Revit's own network of each system is read, once,
// and nothing else in the model. The same words as MEASURE_MEP_VELOCITY.
Func<string> openEndsOfTheSystems = () =>
{
    var systems = new Dictionary<ElementId, MechanicalSystem>();
    var notRead = 0;
    foreach (var item in elements)
    {
        var run = item as MEPCurve;
        if (run == null) continue;
        try
        {
            var on = run.MEPSystem as MechanicalSystem;
            if (on != null) systems[on.Id] = on;
        }
        catch (Exception) { notRead++; }
    }

    var seen = new HashSet<ElementId>();
    var openAt = new List<ElementId>();
    var openCount = 0;
    var withNoEquipment = false;
    foreach (var system in systems.Values)
    {
        ElementSet network = null;
        try { network = system.DuctNetwork; } catch (Exception) { network = null; }
        if (network == null) { notRead++; continue; }
        var openHere = 0;
        foreach (Element part in network)
        {
            if (part == null || !seen.Add(part.Id)) continue;
            ConnectorSet itsConnectors = null;
            try
            {
                var curve = part as MEPCurve;
                var instance = part as FamilyInstance;
                if (curve != null) itsConnectors = curve.ConnectorManager.Connectors;
                else if (instance != null && instance.MEPModel != null && instance.MEPModel.ConnectorManager != null)
                    itsConnectors = instance.MEPModel.ConnectorManager.Connectors;
            }
            catch (Exception) { itsConnectors = null; }
            if (itsConnectors == null) { notRead++; continue; }

            var openOnPart = 0;
            foreach (Connector connector in itsConnectors)
            {
                try
                {
                    if (connector.ConnectorType != ConnectorType.End || connector.Domain != Domain.DomainHvac) continue;
                    var joined = false;
                    foreach (Connector other in connector.AllRefs)
                    {
                        var owner = other == null ? null : other.Owner;
                        if (owner == null || owner is MEPSystem || owner.Id == part.Id) continue;
                        if (other.ConnectorType != ConnectorType.End && other.ConnectorType != ConnectorType.Curve
                            && other.ConnectorType != ConnectorType.Surface) continue;
                        joined = true;
                        break;
                    }
                    if (!joined) openOnPart++;
                }
                catch (Exception) { notRead++; }
            }
            if (openOnPart > 0) { openHere += openOnPart; openAt.Add(part.Id); }
        }
        openCount += openHere;
        if (openHere > 0)
        {
            try { if (system.BaseEquipment == null) withNoEquipment = true; }
            catch (Exception) { withNoEquipment = true; }
        }
    }

    var words = "";
    if (openCount > 0)
        words = string.Format("OPEN ENDS: {0} in the {1} duct system(s) these are in, on {2}{3}. Revit lets part of the air in "
            + "or out at each one, so the flow it gives a duct can be too low, and so is what is worked out from it here: the "
            + "flows are only as good as the system is closed{4}", openCount, systems.Count,
            string.Join(", ", openAt.Take(5).Select(id => id.ToString())),
            openAt.Count > 5 ? string.Format(" and {0} more element(s)", openAt.Count - 5) : "",
            !withNoEquipment ? "" : openCount == 1 ? ". It may be where the system is fed from, and then nothing is wrong"
                : ". One of them may be where it is fed from");
    if (notRead > 0)
        words += (words.Length > 0 ? ". " : "") + string.Format("Whether there are {0}open ends could not be read in {1} "
            + "place(s) of the duct system(s) these are in", openCount > 0 ? "more " : "", notRead);
    return words;
};

if (targetVelocity <= 0)
{
    findings.Add("A target velocity is needed and there is no default worth trusting - a main at 7 m/s "
        + "and a branch at 4 m/s give completely different ducts for the same air");
}
else
{
    // THE UNIT CHECK. First readable duct only - and since version 2 (WN-2)
    // a GATE: a disagreement stops the run before any size is written.
    var unitsAgree = true;
    foreach (var element in elements)
    {
        var flowParameter = element == null ? null : element.get_Parameter(BuiltInParameter.RBS_DUCT_FLOW_PARAM);
        if (flowParameter == null || !flowParameter.HasValue) continue;
        var raw = flowParameter.AsDouble();
        // A duct carrying no flow cannot test the unit: 0 agrees with 0 under
        // any factor. Checked on the first duct that carries some - the same
        // test the sizing loop below uses to leave a duct alone (the review of
        // 2026-11-20).
        if (raw * cubicMetresPerCubicFoot <= 1e-9) continue;
        var shown = "";
        try { shown = flowParameter.AsValueString(); } catch { }
        var ours = raw * cubicMetresPerCubicFoot * 1000.0;
        double? revits = null;
        try { revits = revitLitresPerSecond(raw); } catch { revits = null; }
        if (revits == null)
        {
            unitsAgree = false;
            refused.Add(string.Format("UNIT CHECK on {0}: Revit's own conversion of its flow to L/s could not "
                + "be read, so the unit this card assumes could not be checked - NOTHING was sized", element.Id));
        }
        else if (Math.Abs(ours - revits.Value) > 1e-6 * Math.Max(1.0, Math.Abs(revits.Value)))
        {
            unitsAgree = false;
            refused.Add(string.Format(
                "UNIT CHECK on {0}: internal {1:0.000000} reads {2:0.000} L/s by this card's factor but {3:0.000} "
                + "L/s by Revit's own conversion (Revit shows '{4}') - every size would be wrong by the same "
                + "factor, so NOTHING was sized", element.Id, raw, ours, revits.Value, shown));
        }
        else
        {
            findings.Add(string.Format(
                "UNIT CHECK on {0}: internal {1:0.000000} read as {2:0.0} L/s, the same as Revit's own "
                + "conversion, and Revit itself shows '{3}' - checked before any size was written",
                element.Id, raw, ours, shown));
        }
        break;
    }

    // EVERY FLOW, SIZE AND LINING IS READ HERE, BEFORE THE FIRST WRITE (version 3,
    // row 5b-2527). Revit works the system out again after a size changes, and
    // until it has, the ducts still to come read another flow or none. Read one by
    // one in the loop below, eight ducts that all carried air came back as 3 sized
    // and 5 with NO FLOW. Nought where the duct has no such number.
    Func<Element, BuiltInParameter, double> numberOf = (one, which) =>
    {
        var parameter = one.get_Parameter(which);
        return parameter != null && parameter.HasValue ? parameter.AsDouble() : 0.0;
    };
    var starts = elements.Where(one => one != null).Select(one => new
    {
        element = one,
        flow = numberOf(one, BuiltInParameter.RBS_DUCT_FLOW_PARAM) * cubicMetresPerCubicFoot,
        lining = liningOf(one),
        diameter = numberOf(one, BuiltInParameter.RBS_CURVE_DIAMETER_PARAM) * mmPerFoot,
        width = numberOf(one, BuiltInParameter.RBS_CURVE_WIDTH_PARAM) * mmPerFoot,
        height = numberOf(one, BuiltInParameter.RBS_CURVE_HEIGHT_PARAM) * mmPerFoot
    }).ToList();

    // Read with the flows, before a size is written (version 4).
    var openEndsSaid = unitsAgree ? openEndsOfTheSystems() : "";
    if (openEndsSaid.Length > 0) findings.Add(openEndsSaid);

    foreach (var start in starts)
    {
        if (!unitsAgree) break;

        var element = start.element;
        var flow = start.flow;
        if (flow <= 1e-9) { noFlow.Add(element.Id); continue; }

        var neededArea = flow / targetVelocity;

        var diameter = element.get_Parameter(BuiltInParameter.RBS_CURVE_DIAMETER_PARAM);
        var width = element.get_Parameter(BuiltInParameter.RBS_CURVE_WIDTH_PARAM);
        var height = element.get_Parameter(BuiltInParameter.RBS_CURVE_HEIGHT_PARAM);

        // VERSION 5: is it an oval? The duct type says so outright - a flex duct's
        // is not a duct type, and is none.
        var isOval = false;
        try
        {
            var ductType = element.Document.GetElement(element.GetTypeId()) as DuctType;
            isOval = ductType != null && ductType.Shape == ConnectorProfileType.Oval;
        }
        catch (Exception)
        {
            refused.Add(string.Format("{0}: its type's shape could not be read, so whether it is an oval is not known - "
                + "NOT sized", element.Id));
            continue;
        }

        var isRound = !isOval && diameter != null && diameter.HasValue && (width == null || !width.HasValue);

        // The lining, off both sides of the size and back on both (version 3).
        var lining = start.lining;
        if (lining < 0.0)
        {
            refused.Add(string.Format("{0}: its lining could not be read, so the free size it needs is not known - "
                + "NOT sized", element.Id));
            continue;
        }
        var bothSides = 2.0 * lining * mmPerFoot;
        var ofLining = lining > 0.0
            ? string.Format(" with its {0:0.#} mm of lining on both sides", lining * mmPerFoot) : "";

        try
        {
            if (isRound)
            {
                var neededMm = Math.Sqrt(4.0 * neededArea / Math.PI) * 1000.0 + bothSides;
                var pick = nextSizeUp(round, neededMm);
                if (pick < 0)
                {
                    refused.Add(string.Format("{0}: needs {1:0} mm diameter{2}, past the largest size given",
                        element.Id, neededMm, ofLining));
                    continue;
                }

                var was = start.diameter;
                diameter.Set(pick / mmPerFoot);
                doc.Regenerate();

                // READ IT BACK. Revit snaps a size to what the type allows and
                // returns success while doing it - the whole reason SET_MEP_SIZE
                // exists as its own capability.
                var got = diameter.AsDouble() * mmPerFoot;
                var free = got - bothSides;
                var velocity = flow / (Math.PI * Math.Pow(free / 1000.0, 2) / 4.0);

                sized++;
                if (lining > 0.0) linedSized++;
                findings.Add(string.Format("{0}: {1:0} -> {2:0} mm round, {3:0.0} L/s at {4:0.0} m/s{5}{6}",
                    element.Id, was, got, flow * 1000.0, velocity,
                    lining > 0.0 ? string.Format(", lined {0:0.#} mm, free size {1:0}", lining * mmPerFoot, free) : "",
                    Math.Abs(got - pick) > 0.5
                        ? string.Format("  [asked {0:0}, the type gave {1:0}]", pick, got) : ""));
            }
            else if (width != null && height != null && width.HasValue && height.HasValue)
            {
                var wasW = start.width;
                var wasH = start.height;
                var neededAreaMm = neededArea * 1e6;

                var newW = wasW;
                var newH = wasH;

                if (lining > 0.0 && (holdWidth ? wasW : wasH) - bothSides <= 0.0)
                {
                    refused.Add(string.Format("{0}: {1:0} mm {2} is held, and its {3:0.#} mm of lining on both sides "
                        + "leaves no free area in that - NOT sized", element.Id, holdWidth ? wasW : wasH,
                        holdWidth ? "wide" : "high", lining * mmPerFoot));
                    continue;
                }

                var ovalPick = 0.0;
                if (isOval)
                {
                    var held = holdWidth ? wasW : wasH;
                    var heldSaid = holdWidth ? "wide" : "high";
                    var freeSaid = holdWidth ? "high" : "wide";
                    var neededMm = ovalSide(neededAreaMm, Math.Max(held - bothSides, 1.0)) + bothSides;
                    var heldIsLong = wasW >= wasH ? holdWidth : !holdWidth;

                    // The held side the shorter: never written shorter than that.
                    ovalPick = nextSizeUp(rect, heldIsLong ? neededMm : Math.Max(neededMm, held));
                    if (heldIsLong && (neededMm > held + 0.5 || ovalPick > held + 0.5))
                    {
                        refused.Add(string.Format("{0}: an oval {1:0} mm {2} needs {3:0} mm {4}{5}, {6} - NOT sized. Hold "
                            + "the other side, or make it more than {1:0} {2} first", element.Id, held, heldSaid, neededMm,
                            freeSaid, ofLining, neededMm > held + 0.5
                                ? "more than the side held, so it would stand the other way up"
                                : "and there is no size in the list from that up to the side held"));
                        continue;
                    }
                    if (ovalPick < 0)
                    {
                        refused.Add(string.Format("{0}: an oval {1:0} mm {2} needs {3:0} mm {4}{5}, past the "
                            + "largest size given", element.Id, held, heldSaid, neededMm, freeSaid, ofLining));
                        continue;
                    }
                    if (holdWidth) height.Set(ovalPick / mmPerFoot);
                    else width.Set(ovalPick / mmPerFoot);
                }
                else if (holdWidth)
                {
                    var neededMm = neededAreaMm / Math.Max(wasW - bothSides, 1.0) + bothSides;
                    var pick = nextSizeUp(rect, neededMm);
                    if (pick < 0)
                    {
                        refused.Add(string.Format("{0}: needs {1:0} mm high at {2:0} wide{3}, past the "
                            + "largest size given", element.Id, neededMm, wasW, ofLining));
                        continue;
                    }
                    newH = pick;
                    height.Set(newH / mmPerFoot);
                }
                else
                {
                    var neededMm = neededAreaMm / Math.Max(wasH - bothSides, 1.0) + bothSides;
                    var pick = nextSizeUp(rect, neededMm);
                    if (pick < 0)
                    {
                        refused.Add(string.Format("{0}: needs {1:0} mm wide at {2:0} high{3}, past the "
                            + "largest size given", element.Id, neededMm, wasH, ofLining));
                        continue;
                    }
                    newW = pick;
                    width.Set(newW / mmPerFoot);
                }

                doc.Regenerate();

                var gotW = width.AsDouble() * mmPerFoot;
                var gotH = height.AsDouble() * mmPerFoot;
                var freeW = gotW - bothSides;
                var freeH = gotH - bothSides;
                var longSide = Math.Max(freeW, freeH);
                var shortSide = Math.Min(freeW, freeH);
                var velocity = isOval
                    ? flow / (((longSide - shortSide) * shortSide + Math.PI * shortSide * shortSide / 4.0) / 1e6)
                    : flow / ((freeW / 1000.0) * (freeH / 1000.0));
                var gave = holdWidth ? gotH : gotW;
                var aspect = Math.Max(gotW, gotH) / Math.Max(1.0, Math.Min(gotW, gotH));

                sized++;
                if (lining > 0.0) linedSized++;
                findings.Add(string.Format(
                    "{0}: {1:0}x{2:0} -> {3:0}x{4:0} mm{10}, {5:0.0} L/s at {6:0.0} m/s, aspect {7:0.0}:1{8}{9}{11}",
                    element.Id, wasW, wasH, gotW, gotH, flow * 1000.0, velocity, aspect,
                    lining > 0.0 ? string.Format(", lined {0:0.#} mm, free size {1:0}x{2:0}", lining * mmPerFoot, freeW, freeH)
                        : "",
                    aspect > 4.0 ? "  [FLAT - over 4:1, and hard to fit or fabricate]" : "",
                    isOval ? " oval" : "",
                    isOval && Math.Abs(gave - ovalPick) > 0.5
                        ? string.Format("  [asked {0:0}, Revit gave {1:0}]", ovalPick, gave) : ""));
            }
            else
            {
                refused.Add(string.Format("{0}: its shape could not be read - it carries neither a "
                    + "usable diameter nor a width and height", element.Id));
            }
        }
        catch (Exception ex)
        {
            refused.Add(string.Format("{0}: {1}", element.Id, ex.Message));
        }
    }

    if (!unitsAgree)
        findings.Add("NOTHING was sized: the unit check above failed, and a size worked out from a flow in "
            + "the wrong unit is wrong by the same factor on every duct");
    else
        findings.Add(string.Format("{0} duct(s) sized at {1:0.0} m/s. {2} carried NO FLOW and were left "
            + "alone - if that is most of them, the system is not connected and sizing is not the problem",
            sized, targetVelocity, noFlow.Count));
    if (linedSized > 0)
        findings.Add(string.Format("{0} of them are LINED. The size written is the OUTSIDE of the duct, as Revit keeps "
            + "it: the free size the air needs, and the lining on both sides. The speed is the one inside the lining",
            linedSized));

    // THE FLOW AFTERWARDS (version 3, row 5b-2529). Revit 2024 can leave a whole duct
    // system with no flow after a resize, and a second run then passes those ducts
    // over. It still shows the old flow here and works it out again only once the job
    // is kept, so this is said, never measured. The same words as SET_MEP_SIZE.
    if (sized > 0)
        findings.Add("Revit works the flow out again after this is kept, and for some sizes gives none. Read the flow "
            + "before you size again; if it is gone, Undo brings it back.");
}
