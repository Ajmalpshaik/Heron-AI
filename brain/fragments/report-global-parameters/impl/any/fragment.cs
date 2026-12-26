// NOT STANDALONE. Assumes `doc` is in scope; leaves `findings`, `globalCount`,
// `allowed` and `notRead` behind.
//
// READ ONLY. Opens no transaction and needs none.
//
// A GLOBAL PARAMETER IS NOT A PROJECT PARAMETER. A project parameter is a
// COLUMN - every door has its own value. A global is ONE value for the whole
// model that can be attached to dimensions, so changing it MOVES GEOMETRY.
//
// THE INTERESTING PART IS GetLabeledDimensions, NOT THE VALUE. The value is one
// number; the dimensions labelled by it are the list of things that move when
// somebody edits it, and that is the answer to "why did that wall shift".
//
// NOT EVERY DOCUMENT ALLOWS THEM - a family document does not. Asked first,
// because an empty list otherwise reads as "this model has none" when the truth
// is "this kind of document cannot have any".
//
// A VALUE IS SHOWN IN ITS OWN UNIT (version 2, 2026-12-21). Version 1 wrote every
// number as feet and millimetres, so a 45 degree angle read "0.7854 ft (239.4
// mm)" and a plain number 5 read "5 ft (1524 mm)". A length reads as before; any
// other number is formatted by Revit in the project's units for what it is.
//
// A YES/NO SAYS YES OR NO, AND A READ THAT FAILED SAYS SO (version 3). Revit keeps
// a Yes/No as 1 or 0, and that is what was printed. And a failed look at what a
// parameter drives read as "drives 0 dimension(s) ... editing it moves nothing",
// which invites an edit that moves the model.

var findings = new List<string>();
var globalCount = 0;
var notRead = new List<string>();

var allowed = GlobalParametersManager.AreGlobalParametersAllowed(doc);

if (!allowed)
{
    findings.Add("this document cannot hold global parameters at all - a family document and some "
        + "template states do not allow them. That is NOT the same as having none");
}
else
{
    var ids = GlobalParametersManager.GetAllGlobalParameters(doc);
    globalCount = ids.Count;

    if (globalCount == 0)
    {
        findings.Add("this project has no global parameters. Nothing here is driven by one");
    }

    foreach (var id in ids)
    {
        var parameter = doc.GetElement(id) as GlobalParameter;
        if (parameter == null)
        {
            notRead.Add(string.Format("global parameter id {0}", id));
            findings.Add(string.Format("id {0}: Revit lists a global parameter and will not give it - NOT READ", id));
            continue;
        }

        var value = "(unreadable)";
        try
        {
            var held = parameter.GetValue();
            var asDouble = held as DoubleParameterValue;
            var asString = held as StringParameterValue;
            var asInt = held as IntegerParameterValue;
            var asId = held as ElementIdParameterValue;

            if (asDouble != null)
            {
                // A length is internal feet, reported in mm as well, because
                // that is the number the person typed into the dialog.
                var isLength = false;
                string shown = null;
                try
                {
                    var definition = parameter.GetDefinition();
#if REVIT2020 || REVIT2021
                    isLength = definition.UnitType == UnitType.UT_Length;
                    if (!isLength)
                        shown = UnitFormatUtils.Format(doc.GetUnits(), definition.UnitType, asDouble.Value, false, false);
#else
                    isLength = definition.GetDataType() == SpecTypeId.Length;
                    if (!isLength)
                        shown = UnitFormatUtils.Format(doc.GetUnits(), definition.GetDataType(), asDouble.Value, false);
#endif
                }
                catch { }

                value = isLength
                    ? string.Format("{0:0.####} ft  ({1:0.#} mm)", asDouble.Value, asDouble.Value * 304.8)
                    : string.IsNullOrEmpty(shown)
                        ? string.Format("{0:0.####} (Revit's internal unit)", asDouble.Value)
                        : shown;
            }
            else if (asString != null) value = "\"" + asString.Value + "\"";
            else if (asInt != null)
            {
                value = asInt.Value.ToString();
                try
                {
                    var definition = parameter.GetDefinition();
#if REVIT2020 || REVIT2021
                    var isYesNo = definition.ParameterType == ParameterType.YesNo;
#else
                    var isYesNo = definition.GetDataType() == SpecTypeId.Boolean.YesNo;
#endif
                    if (isYesNo) value = asInt.Value != 0 ? "Yes" : "No";
                }
                catch { value += " (a whole number, or a Yes/No held as 1 or 0 - which could not be read)"; }
            }
            else if (asId != null)
            {
                var pointed = doc.GetElement(asId.Value);
                value = pointed == null ? "(nothing)" : pointed.Name;
            }
        }
        catch { }
        if (value == "(unreadable)") notRead.Add(string.Format("the value of '{0}'", parameter.Name));

        var how = "typed in";
        try
        {
            if (parameter.IsReporting) how = "REPORTING - it reads a dimension from the model and "
                + "cannot be set at all";
            else if (parameter.IsDrivenByFormula)
            {
                var formula = "";
                try { formula = parameter.GetFormula(); }
                catch { }
                how = string.IsNullOrEmpty(formula) ? "driven by a formula" : "= " + formula;
            }
        }
        catch
        {
            how = "whether it is typed in, a formula or reporting COULD NOT BE READ";
            notRead.Add(string.Format("how '{0}' is set", parameter.Name));
        }

        var drives = 0;
        var drivesWhy = "";
        try
        {
            var labelled = parameter.GetLabeledDimensions();
            if (labelled != null) drives = labelled.Count;
        }
        catch (Exception ex) { drivesWhy = ex.Message.Length == 0 ? "no reason given" : ex.Message; }

        if (drivesWhy.Length > 0)
        {
            notRead.Add(string.Format("what '{0}' drives", parameter.Name));
            findings.Add(string.Format("'{0}' = {1}  - {2}  - which dimensions it drives COULD NOT BE READ ({3}), so "
                + "editing it may move the model", parameter.Name, value, how, drivesWhy));
            continue;
        }

        findings.Add(string.Format("'{0}' = {1}  - {2}  - drives {3} dimension(s){4}",
            parameter.Name, value, how, drives,
            drives == 0
                ? ". Attached to no dimension, so editing it moves nothing"
                : ". Those move when this number changes"));
    }

    findings.Insert(0, string.Format("{0} global parameter(s) in this project. A global is ONE value "
        + "for the whole model, not a column on each element", globalCount));
}
