// NOT STANDALONE. Assumes `doc`, `fluidName`, `temperatures`, `units`,
// `copyFrom` and `addToExisting` are in scope; leaves `fluidId`, `created`,
// `temperaturesAdded`, `heldNow`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16).
//
// EVERY NUMBER IS THE PERSON'S. A fluid's viscosity and density go into every
// pressure loss worked out with it, and a wrong one is not seen in any view. So
// none is filled in, rounded or worked out between two others: a row with a
// value missing is refused, and so is a fluid with no row.
//
// ALL OR NOTHING. Every row is read before anything is made, and one Revit
// turns down takes the whole fluid back.
//
// THE UNITS ARE REVIT'S TO CONVERT, not a factor typed here. And they are
// checked against the project: each fluid already there is read the same way,
// and if one of those comes out as no fluid could be, nothing is written.

var findings = new List<string>();
ElementId fluidId = ElementId.InvalidElementId;
var created = false;
var temperaturesAdded = 0;
var heldNow = "";
string refused = null;

var invariant = System.Globalization.CultureInfo.InvariantCulture;
var name = (fluidName ?? "").Trim();
var source = (copyFrom ?? "").Trim();
if (string.Equals(source, "none", StringComparison.OrdinalIgnoreCase)) source = "";
var said = (units ?? "").Trim();
var imperial = string.Equals(said, "imperial", StringComparison.OrdinalIgnoreCase);
if (!imperial && said.Length > 0 && !string.Equals(said, "metric", StringComparison.OrdinalIgnoreCase))
    refused = "units is '" + said + "' - it is metric (degrees C, centipoise, kg/m3) or imperial (degrees F, centipoise, lb/ft3).";

// (temperature, viscosity, density) in the units asked for, to Revit's own and back.
#if REVIT2020
var inUnit = new[]
{
    imperial ? DisplayUnitType.DUT_FAHRENHEIT : DisplayUnitType.DUT_CELSIUS,
    DisplayUnitType.DUT_CENTIPOISES,
    imperial ? DisplayUnitType.DUT_POUNDS_MASS_PER_CUBIC_FOOT : DisplayUnitType.DUT_KILOGRAMS_PER_CUBIC_METER,
    DisplayUnitType.DUT_CELSIUS,
    DisplayUnitType.DUT_KILOGRAMS_PER_CUBIC_METER
};
#else
var inUnit = new[]
{
    imperial ? UnitTypeId.Fahrenheit : UnitTypeId.Celsius,
    UnitTypeId.Centipoises,
    imperial ? UnitTypeId.PoundsMassPerCubicFoot : UnitTypeId.KilogramsPerCubicMeter,
    UnitTypeId.Celsius,
    UnitTypeId.KilogramsPerCubicMeter
};
#endif
Func<double, int, double> toRevit = (value, unit) => UnitUtils.ConvertToInternalUnits(value, inUnit[unit]);
Func<double, int, double> fromRevit = (value, unit) => UnitUtils.ConvertFromInternalUnits(value, inUnit[unit]);

// Why no fluid could be this, or null - asked in degrees C, cP and kg/m3.
// Wide on purpose: cold helium to molten metal, steam to mercury.
// ---- RUN ALONE: begin
Func<double, double, double, string> senseless = (celsius, centipoise, density) =>
{
    if (celsius <= -273.15 || celsius > 2000) return "no fluid is at that temperature";
    if (centipoise < 0.003) return "that viscosity is below any fluid's - was it given in Pa.s? Give centipoise (1 Pa.s is 1000 cP)";
    if (centipoise > 1000000) return "that viscosity is far above any fluid a pipe carries. Give centipoise";
    if (density <= 0.001 || density > 25000) return "no fluid has that density";
    if (density < 20 && centipoise > 0.2) return "a density that low is a gas, and that viscosity is a liquid's - was the density given in g/cm3?";
    return null;
};
// ---- RUN ALONE: end

Func<FluidTemperature, string> rowText = t =>
    fromRevit(t.Temperature, 0).ToString("0.##", invariant) + (imperial ? " F" : " C") + ": "
    + fromRevit(t.Viscosity, 1).ToString("0.######", invariant) + " cP, "
    + fromRevit(t.Density, 2).ToString("0.####", invariant) + (imperial ? " lb/ft3" : " kg/m3");
Func<double, double, bool> same = (a, b) => Math.Abs(a - b) <= 1e-6 * Math.Max(1e-9, Math.Max(Math.Abs(a), Math.Abs(b)));

if (refused == null && name.Length == 0) refused = "No name was given for the fluid.";

// ------------------------------------------------------------------ the rows
// (temperature, viscosity, density) in Revit's own units
var rows = new List<Tuple<double, double, double>>();
if (refused == null)
    foreach (var raw in (temperatures ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
    {
        if (raw.Trim().Length == 0 || string.Equals(raw.Trim(), "none", StringComparison.OrdinalIgnoreCase)) continue;
        var parts = raw.Split('|').Select(p => p.Trim()).ToArray();
        var values = new double[3];
        var ok = parts.Length == 3;
        // A dot is the decimal mark on every PC; "1,05" is refused, never read as 105.
        for (var n = 0; ok && n < 3; n++)
            ok = double.TryParse(parts[n], System.Globalization.NumberStyles.AllowLeadingSign
                    | System.Globalization.NumberStyles.AllowDecimalPoint, invariant, out values[n])
                && !double.IsNaN(values[n]) && !double.IsInfinity(values[n]);
        if (!ok)
        {
            refused = "'" + raw.Trim() + "' is not temperature|viscosity|density as three plain numbers with a dot, such as "
                + "20|2.5|1035. None is filled in for you.";
            break;
        }
        var row = Tuple.Create(toRevit(values[0], 0), toRevit(values[1], 1), toRevit(values[2], 2));
        var why = senseless(fromRevit(row.Item1, 3), fromRevit(row.Item2, 1), fromRevit(row.Item3, 4));
        if (why != null)
        {
            refused = "'" + raw.Trim() + "' was not taken: " + why + ".";
            break;
        }
        if (rows.Any(r => same(r.Item1, row.Item1)))
        {
            refused = "The temperature " + parts[0] + " is given twice, so which values are meant would be a guess.";
            break;
        }
        rows.Add(row);
    }

// ----------------------------------------------------- the fluids already here
var fluids = new FilteredElementCollector(doc).OfClass(typeof(FluidType)).Cast<FluidType>().ToList();
Func<FluidType, List<FluidTemperature>> rowsOf = fluid =>
{
    var held = new List<FluidTemperature>();
    foreach (FluidTemperature t in fluid) held.Add(t);
    return held.OrderBy(t => t.Temperature).ToList();
};
Func<string, FluidType> fluidCalled = text => fluids.FirstOrDefault(f => f.Name == text)
    ?? fluids.FirstOrDefault(f => string.Equals(f.Name, text, StringComparison.OrdinalIgnoreCase));
Func<string> fluidNames = () => fluids.Count == 0 ? "none"
    : string.Join(", ", fluids.Select(f => f.Name).OrderBy(n => n).ToArray());

if (refused == null)
    foreach (var fluid in fluids)
        foreach (var t in rowsOf(fluid))
            if (refused == null && senseless(fromRevit(t.Temperature, 3), fromRevit(t.Viscosity, 1), fromRevit(t.Density, 4)) != null)
                refused = "'" + fluid.Name + "', already in this project, reads " + rowText(t) + ", which no fluid is - so the units "
                    + "this would write in cannot be trusted here. Nothing was changed; add the fluid in Mechanical Settings.";

var target = refused == null ? fluidCalled(name) : null;
FluidType basedOn = null;
if (refused == null && target != null && !addToExisting)
    refused = "There is already a fluid called '" + target.Name + "'. Give another name, or say to add temperatures to that one.";
if (refused == null && target == null && addToExisting)
    refused = "There is no fluid called '" + name + "' to add to. The fluids here: " + fluidNames() + ".";
if (refused == null && addToExisting && source.Length > 0)
    refused = "Adding to a fluid that is there and copying another are two jobs. Ask for one.";
if (refused == null && source.Length > 0)
{
    basedOn = fluidCalled(source);
    if (basedOn == null) refused = "There is no fluid called '" + source + "' to copy. The fluids here: " + fluidNames() + ".";
}
if (refused == null && rows.Count == 0 && basedOn == null)
    refused = "No temperature was given. Each needs its viscosity and its density, from the maker's sheet: "
        + "temperature|viscosity|density, such as 20|2.5|1035.";

// A temperature the fluid has already: the same values are nothing to do, others
// are refused - changing one changes every pressure loss worked out with it.
var toAdd = new List<Tuple<double, double, double>>(rows);
if (refused == null && (target ?? basedOn) != null)
    foreach (var t in rowsOf(target ?? basedOn))
    {
        var again = toAdd.FirstOrDefault(r => same(r.Item1, t.Temperature));
        if (again == null) continue;
        if (same(again.Item2, t.Viscosity) && same(again.Item3, t.Density))
        {
            toAdd.Remove(again);
            findings.Add("Already there with the same values: " + rowText(t) + ".");
        }
        else
        {
            refused = "'" + (target ?? basedOn).Name + "' already holds " + rowText(t) + ", and other values were given for that "
                + "temperature. This adds temperatures and changes none.";
            break;
        }
    }

// -------------------------------------------------------- make it, read it back
if (refused == null && target != null && toAdd.Count == 0)
{
    fluidId = target.Id;
    findings.Add("Nothing was changed - '" + target.Name + "' holds every temperature given already.");
}
else if (refused == null)
{
    using (var attempt = new SubTransaction(doc))
    {
        attempt.Start();
        string whyNot = null;
        FluidType made = null;
        try
        {
            made = target ?? (basedOn == null ? FluidType.Create(doc, name) : FluidType.Create(doc, name, basedOn));
            foreach (var row in toAdd) made.AddTemperature(new FluidTemperature(row.Item1, row.Item2, row.Item3));
            var held = rowsOf(made);
            foreach (var row in rows)
                if (!held.Any(t => same(t.Temperature, row.Item1) && same(t.Viscosity, row.Item2) && same(t.Density, row.Item3)))
                    whyNot = "the temperature " + fromRevit(row.Item1, 0).ToString("0.##", invariant) + " does not read back as given";
            if (whyNot == null && target == null && made.Name != name) whyNot = "Revit named it '" + made.Name + "'";
        }
        catch (Exception ex) { whyNot = ex.Message; }
        if (whyNot == null)
        {
            attempt.Commit();
            fluidId = made.Id;
            created = target == null;
            temperaturesAdded = toAdd.Count;
        }
        else
        {
            attempt.RollBack();
            refused = "Revit did not take '" + name + "': " + whyNot + ". Nothing was kept.";
        }
    }
}

if (refused != null) findings.Add(refused);
else
{
    var now = doc.GetElement(fluidId) as FluidType;
    heldNow = now == null ? "" : now.Name + " - " + string.Join("  ||  ", rowsOf(now).Select(t => rowText(t)).ToArray());
    if (created)
        findings.Add("The fluid '" + name + "' was made" + (basedOn == null ? "" : " as a copy of '" + basedOn.Name + "'") + " with "
            + temperaturesAdded + " temperature(s) added. Check heldNow against the maker's sheet.");
    else if (temperaturesAdded > 0)
        findings.Add(temperaturesAdded + " temperature(s) were added to '" + name + "'. Check heldNow against the maker's sheet.");
    if (created)
        findings.Add("No pipe system uses it yet - that is Fluid Type and Fluid Temperature in the system type's properties.");
}
// Let go of what holds the model's own objects.
fluids.Clear();
target = null;
basedOn = null;
