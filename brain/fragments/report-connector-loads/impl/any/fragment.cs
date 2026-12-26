// NOT STANDALONE. Assumes `elements` is in scope, and leaves `loads`, `figures`,
// `unset`, `noConnectors` and `expectedEmpty` behind.
//
// READ ONLY. Opens no transaction and needs none.
//
// THE INPUT SIDE OF A CALCULATION EVERYBODY READS THE OUTPUT OF.
//
// Revit sizes systems and reports pressure loss from what is SET ON THE
// CONNECTORS. A fixture with no demand, a sprinkler with no K-factor, an air
// terminal whose flow was never assigned - each contributes zero, and the
// system report comes back clean, fast and completely wrong. The numbers look
// right because they are real numbers. Nothing downstream can tell that an
// input was never filled in.
//
// READING A PROPERTY THE DOMAIN DOES NOT HAVE THROWS.
//
// A duct connector has no K-factor. An electrical connector has no flow. Revit
// RAISES rather than returning zero, so each value is guarded on its own. Guard
// the whole connector in one block instead and a single inapplicable property
// discards every readable value beside it - reporting a properly filled-in
// fixture as empty, which is worse than not reporting it.
//
// EVERY FIGURE HAS ITS UNIT BESIDE IT, IN `figures` (version 2). `loads` holds
// Revit's own internal numbers, as it always has, for a card that calculates with
// them - a flow there is in cubic feet a second, and nothing said so. `figures` is
// the same reading in words, one line per element: flow and pressure in the
// project's own units, formatted by Revit; a figure with no unit says so; and the
// K-factor is said to be Revit's internal number, not converted here.
//
// A ZERO ON A CURVE IS NORMAL; A ZERO ON A FIXTURE IS THE FINDING.
//
// A duct or pipe's own connectors carry no demand - the demand belongs to the
// fixture at the end of the run. `expectedEmpty` holds the curves so they are
// not counted as holes, and `unset` holds the family instances that genuinely
// have nothing assigned. Counting every zero as a problem produces a report
// nobody reads, which lands in the same place as writing none.

var loads = new Dictionary<ElementId, IDictionary<string, double>>();
var figures = new Dictionary<ElementId, string>();
var unset = new List<ElementId>();
var noConnectors = new List<ElementId>();
var expectedEmpty = new List<ElementId>();

// One figure with its unit. `kind` is "flow", "pressure", "none" or "internal".
Func<Document, bool, string, double, string> withUnit = (document, isDuct, kind, value) =>
{
    var culture = System.Globalization.CultureInfo.InvariantCulture;
    if (kind == "none") return value.ToString("0.####", culture) + " (no unit)";
    if (kind == "flow" || kind == "pressure")
    {
        try
        {
#if REVIT2020
            var spec = kind == "flow"
                ? (isDuct ? UnitType.UT_HVAC_Airflow : UnitType.UT_Piping_Flow)
                : (isDuct ? UnitType.UT_HVAC_Pressure : UnitType.UT_Piping_Pressure);
            var text = UnitFormatUtils.Format(document.GetUnits(), spec, value, false, false);
#else
            var spec = kind == "flow"
                ? (isDuct ? SpecTypeId.AirFlow : SpecTypeId.Flow)
                : (isDuct ? SpecTypeId.HvacPressure : SpecTypeId.PipingPressure);
            var text = UnitFormatUtils.Format(document.GetUnits(), spec, value, false);
#endif
            // The project may be set to show no unit symbol, or too few places.
            // Revit's own number is said beside either, with what it is in.
            return text + " (" + value.ToString("0.######", culture)
                + (kind == "flow" ? " ft3/s" : " kg/(ft.s2)") + " in Revit's own units)";
        }
        catch { }
    }
    return value.ToString("0.######", culture) + " (Revit's internal unit, not converted)";
};

foreach (var element in elements)
{
    if (element == null) continue;

    ConnectorManager manager = null;
    // MEPCurve and FamilyInstance reach their connectors by different routes,
    // and neither is a base of the other. Both are asked so one code path
    // serves ducts, pipes, terminals and equipment.
    var curve = element as MEPCurve;
    if (curve != null)
    {
        try { manager = curve.ConnectorManager; } catch { }
    }
    else
    {
        var instance = element as FamilyInstance;
        if (instance != null && instance.MEPModel != null)
        {
            try { manager = instance.MEPModel.ConnectorManager; } catch { }
        }
    }

    if (manager == null) { noConnectors.Add(element.Id); continue; }

    ConnectorSet connectors = null;
    try { connectors = manager.Connectors; } catch { }
    if (connectors == null || connectors.Size == 0) { noConnectors.Add(element.Id); continue; }

    var readings = new Dictionary<string, double>();
    var said = new List<string>();
    int index = 0;

    foreach (Connector connector in connectors)
    {
        if (connector == null) continue;
        string prefix = index.ToString() + ".";
        index++;
        // Air or water: a flow and a pressure are shown in different units.
        var isDuct = false;
        try { isDuct = connector.Domain == Domain.DomainHvac; } catch { }

        // Each read stands alone. A throw here means the domain does not have
        // that property - which is a different fact from a value of zero, and
        // is recorded by the key being ABSENT rather than by a zero being
        // written.
        try { readings[prefix + "Flow"] = connector.Flow; } catch { }
        try { readings[prefix + "AssignedFlow"] = connector.AssignedFlow; } catch { }
        try { readings[prefix + "Demand"] = connector.Demand; } catch { }
        try { readings[prefix + "KCoefficient"] = connector.AssignedKCoefficient; } catch { }
        try { readings[prefix + "FixtureUnits"] = connector.AssignedFixtureUnits; } catch { }
        try { readings[prefix + "LossCoefficient"] = connector.AssignedLossCoefficient; } catch { }
        try { readings[prefix + "PressureDrop"] = connector.AssignedPressureDrop; } catch { }
        try { readings[prefix + "Coefficient"] = connector.Coefficient; } catch { }

        var parts = new List<string>();
        foreach (var figure in new[] { "Flow|flow", "AssignedFlow|flow", "Demand|flow", "KCoefficient|internal",
            "FixtureUnits|none", "LossCoefficient|none", "PressureDrop|pressure", "Coefficient|none" })
        {
            var named = figure.Split('|');
            double read;
            if (readings.TryGetValue(prefix + named[0], out read))
                parts.Add(named[0] + " " + withUnit(element.Document, isDuct, named[1], read));
        }
        said.Add("connector " + prefix.TrimEnd('.') + ": "
            + (parts.Count == 0 ? "no figure to read" : string.Join(", ", parts.ToArray())));
    }

    loads[element.Id] = readings;
    figures[element.Id] = string.Join("; ", said.ToArray());

    bool anythingAssigned = false;
    foreach (var reading in readings)
    {
        if (Math.Abs(reading.Value) > 0.0) { anythingAssigned = true; break; }
    }

    if (anythingAssigned) continue;

    // Nothing assigned anywhere on this element. Whether that is a hole depends
    // entirely on what the element IS.
    if (curve != null) expectedEmpty.Add(element.Id);
    else unset.Add(element.Id);
}
