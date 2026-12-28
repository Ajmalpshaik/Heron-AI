// NOT STANDALONE. Assumes `doc` and `values` are in scope - values normally from
// READ_ELEMENT_PARAMETERS - and `quantities`, `quantitiesMm` and `quantitiesM2`,
// each NULL when nothing handed one on. Leaves `groups`, `counts`, `totals`,
// `missing`, `incomplete` and `findings` behind.
//
// Ordered by count descending, then by the value itself, so the answer is
// stable between runs. An unstable order in a report reads as the model having
// changed when nothing has.
//
// Elements whose parameter was blank or absent are NOT here: they never reach
// `values`. That is deliberate - a breakdown that silently folds them into an
// empty-string row reports a size called "" and buries a data problem inside a
// size table. A key that IS the empty string - an unfilled parameter read as
// one - is its own group, counted and totalled, never discarded.
//
// VERSION 2 (2026-11-01) - SUM_BY_GROUP MERGED IN. When a measuring fragment
// hands on `quantities` (MEASURE_RUN_QUANTITIES does, beside `values`), each
// group's quantity is added up as well as counted - the line a quantity
// surveyor prices: "forty lengths of 300x150 totalling 212 metres".
//
// AN ELEMENT WITH NO QUANTITY IS THE WHOLE DIFFICULTY. Three things could be
// done with it and two of them lie:
//
//   add zero    the total looks complete when it is not
//   drop it     the count disagrees with a count taken over the same set
//   count it    which is what happens here. `missing` holds how many per
//               group, so a total resting on partial data says so on the
//               same line as the number, and `incomplete` says it once
//
// NOT HANDED ON AND HANDED ON EMPTY ARE DIFFERENT ANSWERS. With no
// `quantities` at all (null - the binder's word for "nothing filled it") this
// counts, as version 1 did, and `totals` and `missing` stay empty. Handed on
// EMPTY, every element is missing a quantity and `incomplete` is true - a
// measure that found nothing is not a takeoff of zero.
//
// The grouping decides the population: a quantity for an element NOT in
// `values` is added to no group.

var groups = values
    .GroupBy(pair => pair.Value ?? "")
    .Select(g => new KeyValuePair<string, int>(g.Key, g.Count()))
    .OrderByDescending(kv => kv.Value)
    .ThenBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase)
    .ToList();

var counts = new Dictionary<string, int>();
foreach (var row in groups) counts[row.Key] = row.Value;

var totals = new Dictionary<string, double>();
var missing = new Dictionary<string, int>();
bool incomplete = false;

if (quantities != null)
{
    foreach (var row in groups)
    {
        totals[row.Key] = 0.0;
        missing[row.Key] = 0;
    }

    foreach (var pair in values)
    {
        var key = pair.Value ?? "";
        double quantity;
        if (quantities.TryGetValue(pair.Key, out quantity)) totals[key] = totals[key] + quantity;
        else missing[key] = missing[key] + 1;
    }

    foreach (var pair in missing)
    {
        if (pair.Value > 0) { incomplete = true; break; }
    }
}

// VERSION 3 (2026-12-28, row 5b-3016) - THE TOTALS IN WORDS, WITH THEIR UNIT.
//
// Revit 2024: the totals of three pipe sizes read 29.53, 13.12 and 14.76. Those are
// FEET, Revit's own unit, and nothing said so - for a bill of quantities they read as
// metres. `totals` is as it was, for a card that goes on from it. `findings` says each
// one in the project's own unit, and in metres or m2 beside it where that is another.
//
// WHAT KIND OF NUMBER IT IS comes with it: MEASURE_RUN_QUANTITIES fills quantitiesMm
// for lengths or quantitiesM2 for areas, never both. It is believed only when it is
// the same numbers as `quantities`, so one left by an earlier call says nothing. With
// neither, the line says the unit is not known.
var findings = new List<string>();
if (quantities != null)
{
    Func<IDictionary<ElementId, double>, double, bool> same = (other, factor) =>
        other != null && quantities.Count > 0 && other.Count == quantities.Count && quantities.All(pair =>
        {
            double there;
            return other.TryGetValue(pair.Key, out there)
                && Math.Abs(pair.Value * factor - there) <= 1e-6 * Math.Max(1.0, Math.Abs(there));
        });
    bool isLength = same(quantitiesMm, 304.8), isArea = !isLength && same(quantitiesM2, 0.09290304);
    var plain = System.Globalization.CultureInfo.InvariantCulture;

    Func<double, string> said = total =>
    {
        if (!isLength && !isArea) return total.ToString("0.####", plain);
        var metric = isLength ? (total * 0.3048).ToString("0.00", plain) + " m" : (total * 0.09290304).ToString("0.00", plain) + " m\u00b2";
        try
        {
            var withSymbol = new FormatValueOptions();
            withSymbol.AppendUnitSymbol = true;
#if REVIT2020
            var words = UnitFormatUtils.Format(doc.GetUnits(), isLength ? UnitType.UT_Length : UnitType.UT_Area, total, false, false, withSymbol);
#else
            var words = UnitFormatUtils.Format(doc.GetUnits(), isLength ? SpecTypeId.Length : SpecTypeId.Area, total, false, withSymbol);
#endif
            if (string.IsNullOrWhiteSpace(words) || words.EndsWith(isLength ? " m" : " m\u00b2", StringComparison.Ordinal)) return metric;
            return words + " (" + metric + ")";
        }
        catch { return metric; }
    };
    Func<string, int, int, string> pieces = (total, count, without) => (without == count ? "nothing measured" : total)
        + ", " + count + (count == 1 ? " piece" : " pieces")
        + (without == 0 || without == count ? "" : ", " + without + " of them with nothing measured and not in the total");

    findings.Add(string.Format("Total: {0}, in {1} group(s){2}", pieces(said(totals.Values.Sum()), counts.Values.Sum(), missing.Values.Sum()),
        groups.Count, isLength || isArea || quantities.Count == 0 ? "" : ". THE UNIT IS NOT KNOWN: the numbers are in the unit "
        + "they were handed on in, and Revit's own is feet - do not read them as metres"));
    int inNoGroup = quantities.Keys.Count(id => !values.ContainsKey(id));
    if (inNoGroup > 0) findings.Add(string.Format("{0} more were measured and have no value to group by, so they are in no group and not in the total", inNoGroup));
    foreach (var row in groups.OrderByDescending(row => missing[row.Key] < row.Value).ThenByDescending(row => totals[row.Key]))
        findings.Add((row.Key.Length == 0 ? "(blank)" : row.Key) + ": " + pieces(said(totals[row.Key]), row.Value, missing[row.Key]));
}
