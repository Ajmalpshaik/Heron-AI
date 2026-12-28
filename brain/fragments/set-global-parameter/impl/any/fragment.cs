// NOT STANDALONE. Assumes `doc`, `parameterName` and `newValue` are in scope;
// leaves `changed`, `before`, `after`, `drives`, `refused` and `findings` behind.
//
// ASSUMES AN OPEN TRANSACTION (Golden Rule 16) and does not open one.
//
// THIS MOVES GEOMETRY. A global drives every dimension labelled by it, so one
// write can move walls on twelve levels. REPORT_GLOBAL_PARAMETERS lists what
// each one drives, and that list is what will move.
//
// A GLOBAL'S VALUE IS NOT A PARAMETER ON AN ELEMENT. It is read and written
// through its own pair of calls, which is why WRITE_ELEMENT_PARAMETERS cannot
// reach it - pointed at a global, the ordinary parameter writer finds nothing
// to write.
//
// TWO KINDS CANNOT BE SET AND BOTH LOOK ORDINARY:
//
//   driven by a formula   the value comes from the formula; a write is refused
//   reporting             it READS a dimension out of the model - an output,
//                         never an input
//
// Both are checked before anything is attempted.
//
// A FAMILY DOCUMENT CANNOT HAVE GLOBALS AT ALL, and "none found" there means
// this kind of document cannot, not there are none.
//
// VERSION 2 (2026-12-28, row 5b-2722). Version 1 gave a length in Revit's
// internal feet - 1500 mm typed was answered "4.9212598425196852 (internal
// units)" - and said EVERYTHING LABELLED BY IT HAS MOVED of a global that labels
// nothing. Both values are now as Revit shows them in this project's units, by
// the parameter's own kind, and what it drives is COUNTED, none included.
// Whether it changed is asked of the value itself and never of the words, which
// are rounded as the project rounds.

var findings = new List<string>();
var changed = false;
var before = "";
var after = "";
var drives = "";
var refused = "";

// A value as Revit shows it: a length, angle or flow in the project's units with
// its symbol, a plain number, a whole number, text or a Yes/No as it is.
Func<GlobalParameter, ParameterValue, string> describe = (owner, value) =>
{
    if (value == null) return "(none)";
    var plain = System.Globalization.CultureInfo.InvariantCulture;

    var asDouble = value as DoubleParameterValue;
    if (asDouble != null)
    {
        try
        {
            var definition = owner.GetDefinition();
            var withSymbol = new FormatValueOptions();
            withSymbol.AppendUnitSymbol = true;
#if REVIT2020 || REVIT2021
            if (definition.UnitType == UnitType.UT_Number) return asDouble.Value.ToString("0.######", plain);
            var shown = UnitFormatUtils.Format(doc.GetUnits(), definition.UnitType, asDouble.Value, false, false, withSymbol);
#else
            if (definition.GetDataType() == SpecTypeId.Number) return asDouble.Value.ToString("0.######", plain);
            var shown = UnitFormatUtils.Format(doc.GetUnits(), definition.GetDataType(), asDouble.Value, false, withSymbol);
#endif
            if (!string.IsNullOrEmpty(shown)) return shown;
        }
        catch (Exception) { }
        return asDouble.Value.ToString("0.######", plain) + " (Revit's internal unit - it gave no other)";
    }

    var asString = value as StringParameterValue;
    if (asString != null) return "\"" + (asString.Value ?? "") + "\"";

    var asInteger = value as IntegerParameterValue;
    if (asInteger != null)
    {
        var isYesNo = false;
        try
        {
#if REVIT2020 || REVIT2021
            isYesNo = owner.GetDefinition().ParameterType == ParameterType.YesNo;
#else
            isYesNo = owner.GetDefinition().GetDataType() == SpecTypeId.Boolean.YesNo;
#endif
        }
        catch (Exception) { isYesNo = false; }
        if (isYesNo) return asInteger.Value != 0 ? "Yes" : "No";
        return asInteger.Value.ToString(plain);
    }

    var asElementId = value as ElementIdParameterValue;
    if (asElementId != null)
    {
        var pointed = doc.GetElement(asElementId.Value);
        return pointed == null ? "(nothing)" : "'" + pointed.Name + "'";
    }

    return "(unreadable kind)";
};

// The same value or not - asked of the value, never of how it is shown.
Func<ParameterValue, ParameterValue, bool> same = (one, other) =>
{
    if (one == null || other == null) return one == null && other == null;
    var aDouble = one as DoubleParameterValue;
    var bDouble = other as DoubleParameterValue;
    if (aDouble != null && bDouble != null) return Math.Abs(aDouble.Value - bDouble.Value) < 1e-9;
    var aString = one as StringParameterValue;
    var bString = other as StringParameterValue;
    if (aString != null && bString != null) return (aString.Value ?? "") == (bString.Value ?? "");
    var aInteger = one as IntegerParameterValue;
    var bInteger = other as IntegerParameterValue;
    if (aInteger != null && bInteger != null) return aInteger.Value == bInteger.Value;
    var aId = one as ElementIdParameterValue;
    var bId = other as ElementIdParameterValue;
    if (aId != null && bId != null) return aId.Value.Equals(bId.Value);
    return false;
};

if (!GlobalParametersManager.AreGlobalParametersAllowed(doc))
{
    refused = "This document cannot hold global parameters at all - they exist in projects, not "
        + "in families. That is different from having none, and reporting it as \"not found\" "
        + "would send somebody looking for a parameter that could never be there. Nothing was changed.";
}
else if (string.IsNullOrEmpty(parameterName))
{
    refused = "No global parameter name was given, so nothing was written.";
}
else if (newValue == null)
{
    refused = "No value was given, so nothing was written. Clearing a global is not the same "
        + "as writing an empty one and is not what this does.";
}
else
{
    var id = GlobalParametersManager.FindByName(doc, parameterName);
    var global = id == null || id == ElementId.InvalidElementId ? null : doc.GetElement(id) as GlobalParameter;

    if (id == null || id == ElementId.InvalidElementId)
    {
        refused = "No global parameter called \"" + parameterName + "\" in this project. "
            + "REPORT_GLOBAL_PARAMETERS lists the exact names. Nothing was changed.";
    }
    else if (global == null)
    {
        refused = "\"" + parameterName + "\" resolved to something that is not a global "
            + "parameter. Nothing was written.";
    }
    else
    {
        var held = global.GetValue();
        before = describe(global, held);
        after = before;

        var reporting = false;
        try { reporting = global.IsReporting; } catch (Exception) { }

        var formula = "";
        try { formula = global.GetFormula(); } catch (Exception) { }

        if (reporting)
        {
            refused = "\"" + parameterName + "\" is a REPORTING global - it reads a "
                + "dimension out of the model and can never be written. It is an output. "
                + "Nothing was changed.";
        }
        else if (!string.IsNullOrEmpty(formula))
        {
            refused = "\"" + parameterName + "\" is driven by the formula " + formula
                + ", so its value comes from that and a write is refused. Change the formula, "
                + "or the parameters the formula reads. Nothing was changed.";
        }
        else if (held != null && held.GetType() != newValue.GetType())
        {
            refused = "\"" + parameterName + "\" holds " + before + " and the value offered "
                + "is a different kind. Refused rather than coerced - writing text into a "
                + "length is not a conversion anybody meant. Nothing was changed.";
        }
        else
        {
            try { global.SetValue(newValue); }
            catch (Exception failure)
            {
                refused = "Revit did not take the value for \"" + parameterName + "\" - "
                    + (failure.Message ?? "").Split('\n')[0].Trim().TrimEnd('.') + ". It still reads "
                    + before + ". Nothing was changed.";
            }
        }

        if (refused.Length == 0)
        {
            // Read back. A global that refuses can return without raising,
            // and what moved is the whole point of this fragment.
            var now = global.GetValue();
            after = describe(global, now);
            changed = !same(held, now);

            // WHAT IT DRIVES, IN REVIT'S OWN THREE LISTS. A labelled dimension is
            // the one REPORT_GLOBAL_PARAMETERS counts; Revit keeps apart the
            // elements whose own parameters are tied to it, and the globals whose
            // formula reads it. A list it will not give is said, never read as none.
            var parts = new List<string>();
            var any = false;
            var unread = false;
            Action<Func<ICollection<ElementId>>, string> count = (read, what) =>
            {
                try
                {
                    var ids = read();
                    var found = ids == null ? 0 : ids.Count;
                    any = any || found > 0;
                    parts.Add(found + " " + what);
                }
                catch (Exception) { unread = true; parts.Add("COULD NOT COUNT the " + what); }
            };
            count(() => global.GetLabeledDimensions(), "dimension(s) labelled by it");
            count(() => global.GetAffectedElements(), "element(s) with a parameter tied to it");
            count(() => global.GetAffectedGlobalParameters(), "other global(s) whose formula reads it");
            drives = string.Join(", ", parts);

            if (!changed)
            {
                findings.Add("\"" + parameterName + "\" reads " + after + " after the write, which is "
                    + "what it read before. Nothing moved.");
            }
            else
            {
                findings.Add("\"" + parameterName + "\" changed from " + before + " to " + after
                    + (before == after ? " - a difference smaller than this project's units show" : "")
                    + ". It drives " + drives + (any
                        ? ". Those follow the new value - REPORT_GLOBAL_PARAMETERS lists what it drives."
                        : unread ? ". What could not be counted may have moved."
                        : ", so nothing in the model moved."));
            }
        }
    }
}

if (refused.Length > 0) findings.Add(refused);
