// NOT STANDALONE. Assumes `elements`, `measure` and `groupBy` are in scope, and
// leaves `quantities`, `lengths`, `areas`, `areaUnknown`, `lengthUnknown`,
// `refused`, `lengthsMm`, `totalMm`, `findings`, `quantitiesAre`,
// `quantitiesMm` and `quantitiesM2` behind.
//
// VERSION 3 (2026-12-28, row 5b-3015) - METRES FOR EACH SIZE, IN ONE CALL.
//
//   Revit 2024: "how many metres of pipe of each size" took three cards, and the
//   last one answered "25 mm: 29.53" - feet, with nothing saying so, for 9.00 m
//   of pipe. Now `groupBy` names one or more parameters and `findings` gives each
//   group's total in metres (square metres for an area), how many pieces, and how
//   many of them had nothing to measure - the largest total first, the grand total
//   on the line above. EVERY element handed in is in one group: one whose value is
//   blank, one that has no such parameter and one that shows two of that name are
//   groups of their own, so the pieces add up. A name nobody carries is refused.
//
//   WHICH PARAMETER A NAME IS. What Properties shows, each once by its id - Revit
//   hands the same one back twice for some names. None shown: what it holds of that
//   name. Then the type's. Two really shown: `Name {BUILT_IN_NAME}` or
//   `Name {GUID}` picks one, and the group says so.
//
//   WHAT `quantities` HOLDS IS SAID, in `quantitiesAre`, and the same numbers are in
//   `quantitiesMm` or `quantitiesM2` - only the one that was measured is filled, so
//   GROUP_AND_COUNT can tell a length from an area. Without groupBy nothing that
//   version 2 left has changed.
//
// VERSION 2 (2026-11-01) - MEASURE_ELEMENT_LENGTHS MERGED IN, AND WHAT IT HAD:
//
//   MILLIMETRES BESIDE THE FEET. `lengthsMm` is every length in millimetres and
//   `totalMm` their sum - the takeoff answer a person reads. `quantities`,
//   `lengths` and `areas` stay in Revit's internal feet and square feet,
//   exactly as version 1 handed them on, because GROUP_AND_COUNT (SUM_BY_GROUP
//   until it was merged there, 2026-11-01) totals `quantities` in whatever
//   unit it arrives in, and an existing output never
//   changes its unit under a caller.
//
//   ANY ELEMENT WITH A LENGTH, not only a duct or a pipe - a wall, a beam, a
//   line. The parameter Revit schedules, CURVE_ELEM_LENGTH, is still asked
//   FIRST, for the reason below; an element with no such parameter is measured
//   along its LOCATION CURVE instead, which is how a beam or a model line has
//   a length at all. MEASURE_ELEMENT_LENGTHS asked the curve first - the
//   conflict is settled for the schedule, the safer of the two: it is the
//   number a quantity surveyor is billed against.
//
//   A ZERO LENGTH IS UNKNOWN, NOT ZERO. A degenerate element with a length of
//   0 is something to look at, so it goes in `lengthUnknown` rather than into
//   the total, where it would disappear.
//
//   AN ELEMENT HANDED IN TWICE IS MEASURED ONCE. A duplicate would otherwise
//   count twice into `totalMm` while each dictionary kept one entry - the two
//   would disagree, and the total is the number nobody re-checks.
//
// READ ONLY. Opens no transaction and needs none.
//
// TWO NUMBERS, IN REVIT'S INTERNAL UNITS.
//
//   CURVE_ELEM_LENGTH       feet. What Revit schedules, and what a quantity
//                           surveyor is billed against.
//   RBS_CURVE_SURFACE_AREA  square feet. Revit's OWN perimeter x length,
//                           already computed and sitting on the element. For
//                           ductwork that is the sheet-metal area of the
//                           straight runs.
//
// Handed on in feet and square feet, not millimetres - D-20 keeps the
// conversion at the edge where the user is, and doing it here would make this
// the second place that knows about units.
//
// LENGTH COMES FROM THE PARAMETER, NOT THE LOCATION CURVE - WHERE THERE IS ONE.
//
// They are not reliably the same number - a duct's curve is its centreline.
// Measuring the curve gives a defensible figure that disagrees with the model's
// own schedule, and that is worse than a plainly wrong one: both sides look
// right and nobody can say which to bill. The curve is the FALLBACK, for an
// element that carries no length parameter at all (version 2).
//
// A MISSING AREA IS NOT ZERO.
//
// Cable tray and conduit carry no surface area parameter. Zero would read as
// "no metal in it" - a plausible number and a false one. They are named in
// `areaUnknown` instead, so a total built on them declares what it is missing
// rather than quietly absorbing it.

// WHICH MEASURE IS A REQUEST INPUT, NOT A DEFAULT.
//
// "How much ductwork is there" means metres to one person and square metres to
// another. Choosing one silently answers a question nobody asked. `measure`
// says which, and the chosen one is copied into `quantities` so GROUP_AND_COUNT
// (SUM_BY_GROUP until 2026-11-01) can total it WITHOUT KNOWING WHAT IT IS - which is what lets one totalling
// serve length, area, insulation, tray weight and concrete rather than being
// rewritten per material. Both are still returned separately.
//
// It is recognised GENEROUSLY rather than matched exactly, so "area", "areas"
// and "surface area" all mean the same thing - AND SO DO "length", "lengths"
// and "total length". Both sides are matched the same way, which they were not
// until 2026-09-09: area was tested by substring and length against a closed
// list of single words, so "surface area" was understood and "total length"
// was REFUSED. A fragment that accepts a phrase for one of its two modes and
// demands a bare word for the other teaches nobody anything; it just fails on
// the half of the requests that were phrased naturally.
//
// AND IT IS MATCHED BY WORD, NOT BY SUBSTRING. "diameter" contains "meter" and
// "volume" contains "m", so a raw substring test hands back a length for two of
// the commonest wrong asks in this library - silently, which is the exact
// failure this fragment was fixed for in the first place. The words are split
// out and compared whole.
//
// AREA IS TESTED FIRST, AND THE ORDER IS THE WHOLE REASON IT IS SAFE. "square
// metres" is an area request carrying a length word inside it, and asking the
// length question first would answer it in millimetres. Anything naming an area
// wins outright, so a phrase carrying both reads as area.
//
// AND A WORD IT DOES NOT RECOGNISE IS REFUSED, NOT QUIETLY READ AS LENGTH.
//
// Until 2026-09-09 an unrecognised `measure` fell through to length. Proving
// it in front of a model showed what that costs: `measure=ZZZNOTHINGHERE`
// produced an answer IDENTICAL to a valid mode, which means the input had no
// effect at all and nothing about the fragment could be tested by varying it.
//
// On a real project it is worse than untestable. Somebody who asks for the
// wrong measure - "weight", "volume", "insulation" - gets a confident column
// of numbers in the wrong unit rather than a question, and every one of them
// is a length pretending to be something else. Refusing costs one round trip.
// Answering the wrong question costs whatever was billed against it.
//
// AN ABSENT `measure` IS STILL LENGTH, deliberately and narrowly: length is
// the only measure every linear element has, and an input nobody supplied is a
// different thing from an input somebody got wrong. A WORD that means nothing
// here is the one that gets refused.
string refused = null;
bool wantArea = false;

// Version 4 (row 5b-3072): inside a block, so the word lists are not printed in the answer.
{
var wantedMeasure = (measure ?? "").Trim().ToLowerInvariant();

// Split on the punctuation a person actually types between words. Anything
// left is compared WHOLE, so "diameter" is never read as "meter".
var measureWords = new List<string>(wantedMeasure.Split(
    new[] { ' ', '\t', ',', '-', '/', '.', '_', '(', ')', ';', ':' },
    StringSplitOptions.RemoveEmptyEntries));

Func<string[], bool> namesOneOf = accepted =>
{
    foreach (var word in measureWords)
    {
        foreach (var candidate in accepted)
        {
            if (word == candidate) return true;
        }
    }
    return false;
};

var areaWords = new[] { "area", "areas", "sqm", "m2", "sq" };
var lengthWords = new[] { "length", "lengths", "long", "linear", "run", "runs",
                          "distance", "metre", "metres", "meter", "meters", "m", "mm" };

// "sheet metal" and "square metres" are PHRASES - neither word means area on
// its own, and "metal" and "metres" must not be read as length because of it.
var saysSheetMetal = wantedMeasure.IndexOf("sheet metal", StringComparison.Ordinal) >= 0;
var saysSquareMetres = namesOneOf(new[] { "square", "sq" })
    && namesOneOf(new[] { "metre", "metres", "meter", "meters", "m" });

// AREA FIRST. See the header: a phrase naming both reads as area.
if (namesOneOf(areaWords) || saysSheetMetal || saysSquareMetres)
{
    wantArea = true;
}
else if (wantedMeasure.Length == 0 || namesOneOf(lengthWords))
{
    wantArea = false;
}
else
{
    refused = string.Format(
        "'{0}' is not a measure this fragment takes, so NOTHING WAS MEASURED. It knows two: "
        + "LENGTH (length, linear, run, distance, metres - or leave it out) and AREA (area, "
        + "surface area, sheet metal, square metres). Either may be part of a longer phrase, "
        + "so 'total length' and 'surface area' both read. Reading an unknown word as length "
        + "would hand back a column of confident numbers in the wrong unit. If what you want "
        + "is weight, volume or insulation, that is a different fragment", measure);
}
}

var quantities = new Dictionary<ElementId, double>();
var lengths = new Dictionary<ElementId, double>();
var areas = new Dictionary<ElementId, double>();
var areaUnknown = new List<ElementId>();
var lengthUnknown = new List<ElementId>();
var lengthsMm = new Dictionary<ElementId, double>();
var totalMm = 0.0;

// D-20: feet to millimetres is arithmetic, never UnitUtils.
const double MillimetresPerFoot = 304.8;

var answered = new HashSet<ElementId>();

// Version 3: the answer in words, and which group an element is in.
var findings = new List<string>();
Func<Element, string> groupOf = null;
if (refused == null && !string.IsNullOrWhiteSpace(groupBy))
{
    // The parameters of that name on one element or type - see the header.
    Func<Element, string, List<Parameter>> named = (one, name) =>
    {
        int brace = name.LastIndexOf('{');
        if (brace > 0 && name.EndsWith("}", StringComparison.Ordinal))
        {
            var which = name.Substring(brace + 1, name.Length - brace - 2).Trim();
            Parameter only = null;
            Guid shared;
            BuiltInParameter known;
            try
            {
                if (Guid.TryParse(which, out shared)) only = one.get_Parameter(shared);
                else if (Enum.TryParse(which, out known)) only = one.get_Parameter(known);
            }
            catch { }
            return only == null ? new List<Parameter>() : new List<Parameter> { only };
        }
        Func<IEnumerable<Parameter>, StringComparison, List<Parameter>> once = (all, how) => all
            .Where(p => p != null && p.Definition != null && string.Equals(p.Definition.Name, name, how))
            .GroupBy(p => p.Id).Select(same => same.First()).ToList();
        IList<Parameter> shown = new List<Parameter>();
        try { shown = one.GetOrderedParameters(); } catch { }
        var found = once(shown, StringComparison.Ordinal);
        if (found.Count == 0) { try { found = once(one.GetParameters(name), StringComparison.Ordinal); } catch { } }
        return found.Count > 0 ? found : once(shown, StringComparison.OrdinalIgnoreCase);
    };

    Func<Element, Element> typeOf = one =>
    {
        try { return one.Document.GetElement(one.GetTypeId()); } catch { return null; }
    };

    // The level, as READ_ELEMENT_PARAMETERS reads it: a wall has no parameter called
    // Level and a duct calls it Reference Level.
    Func<Element, string> levelOf = one =>
    {
        Level on = null;
        try { on = one.Document.GetElement(one.LevelId) as Level; } catch { }
        foreach (var which in new[] { BuiltInParameter.FAMILY_LEVEL_PARAM, BuiltInParameter.SCHEDULE_LEVEL_PARAM,
            BuiltInParameter.LEVEL_PARAM, BuiltInParameter.INSTANCE_REFERENCE_LEVEL_PARAM, BuiltInParameter.RBS_START_LEVEL_PARAM })
        {
            if (on != null) break;
            try
            {
                var held = one.get_Parameter(which);
                if (held != null && held.StorageType == StorageType.ElementId) on = one.Document.GetElement(held.AsElementId()) as Level;
            }
            catch { }
        }
        return on == null ? "(on no level)" : on.Name;
    };

    // One element's value of one name; null when neither it nor its type has it.
    Func<Element, string, string> valueOf = (one, name) =>
    {
        if (string.Equals(name, "Level", StringComparison.OrdinalIgnoreCase)) return levelOf(one);
        if (string.Equals(name, "Type Name", StringComparison.OrdinalIgnoreCase))
        {
            var kind = typeOf(one);
            return kind == null ? null : kind.Name;
        }
        var found = named(one, name);
        if (found.Count == 0 && typeOf(one) != null) found = named(typeOf(one), name);
        if (found.Count == 0) return null;
        if (found.Count > 1)
            return string.Format("({0} are called {1}, not read - name one: {2})", found.Count, name,
                string.Join(" or ", found.Select(p =>
                {
                    try { if (p.IsShared) return name + " {" + p.GUID + "}"; } catch { }
                    var inside = p.Definition as InternalDefinition;
                    return name + " {" + (inside == null ? "?" : inside.BuiltInParameter.ToString()) + "}";
                })));
        string text = null;
        try { text = found[0].AsValueString(); } catch { }
        if (string.IsNullOrWhiteSpace(text)) { try { text = found[0].AsString(); } catch { } }
        return string.IsNullOrWhiteSpace(text) ? "(" + name + " blank)" : text.Trim();
    };

    var handedIn = elements.Where(one => one != null).GroupBy(one => one.Id).Select(same => same.First()).ToList();
    var names = new List<string> { groupBy.Trim() };
    // A comma parts two names, unless a parameter is called that, comma and all.
    if (groupBy.IndexOfAny(new[] { ',', ';' }) >= 0 && handedIn.All(one => valueOf(one, names[0]) == null))
        names = groupBy.Split(',', ';').Select(name => name.Trim()).Where(name => name.Length > 0).Distinct().ToList();

    var keys = new Dictionary<ElementId, string>();
    var carried = new HashSet<string>();
    foreach (var one in handedIn)
        keys[one.Id] = string.Join(" / ", names.Select(name =>
        {
            var text = valueOf(one, name);
            if (text != null) carried.Add(name);
            return text ?? "(no " + name + ")";
        }));

    var nobody = names.Where(name => !carried.Contains(name)).ToList();
    if (handedIn.Count > 0 && nobody.Count > 0)
    {
        // A name mistyped is not a group of everything.
        var near = new List<string>();
        try
        {
            near = handedIn.Take(20).SelectMany(one => one.GetOrderedParameters()).Where(p => p != null && p.Definition != null)
                .Select(p => p.Definition.Name).Distinct()
                .Where(shown => nobody.Any(name => shown.IndexOf(name.Substring(0, Math.Min(3, name.Length)), StringComparison.OrdinalIgnoreCase) >= 0))
                .OrderBy(shown => shown).Take(8).ToList();
        }
        catch { }
        refused = string.Format("none of the {0} element(s) handed in, nor its type, has a parameter called {1}, so NOTHING WAS "
            + "MEASURED. Give the name as Properties shows it{2}", handedIn.Count, string.Join(" or ", nobody.Select(name => "'" + name + "'")),
            near.Count == 0 ? "" : " - it shows " + string.Join(", ", near));
    }
    groupOf = one => keys[one.Id];
}

foreach (var element in elements)
{
    // Nothing is measured at all when the measure was not understood. A
    // partial answer here would be indistinguishable from a whole one.
    if (refused != null) break;
    if (element == null) continue;

    // Measured once, however many times it was handed in (version 2).
    if (!answered.Add(element.Id)) continue;

    // THE SCHEDULE'S NUMBER FIRST, THE CURVE ONLY WHERE THERE IS NONE.
    double lengthFt = 0.0;
    var lengthFound = false;

    Parameter lengthParameter = null;
    try { lengthParameter = element.get_Parameter(BuiltInParameter.CURVE_ELEM_LENGTH); } catch { }

    if (lengthParameter != null && lengthParameter.HasValue
        && lengthParameter.StorageType == StorageType.Double)
    {
        lengthFt = lengthParameter.AsDouble();
        lengthFound = true;
    }
    else
    {
        // Version 2, from MEASURE_ELEMENT_LENGTHS: a beam, a model line - an
        // element with a location curve and no length parameter.
        try
        {
            var placement = element.Location as LocationCurve;
            if (placement != null && placement.Curve != null)
            {
                lengthFt = placement.Curve.Length;
                lengthFound = true;
            }
        }
        catch { }
    }

    // A length of nothing is a degenerate element, not a measurement
    // (version 2): named, never added to the total as 0.
    if (lengthFound && lengthFt > 0.0)
    {
        lengths[element.Id] = lengthFt;
        if (!wantArea) quantities[element.Id] = lengthFt;

        var millimetres = lengthFt * MillimetresPerFoot;
        lengthsMm[element.Id] = millimetres;
        totalMm += millimetres;
    }
    else
        lengthUnknown.Add(element.Id);

    Parameter areaParameter = null;
    try { areaParameter = element.get_Parameter(BuiltInParameter.RBS_CURVE_SURFACE_AREA); } catch { }

    if (areaParameter != null && areaParameter.HasValue)
    {
        areas[element.Id] = areaParameter.AsDouble();
        if (wantArea) quantities[element.Id] = areaParameter.AsDouble();
    }
    else
        areaUnknown.Add(element.Id);
}

// Version 3: what `quantities` holds, in words and in the unit it is not in.
const double SquareMetresPerSquareFoot = 0.09290304;
var quantitiesMm = new Dictionary<ElementId, double>();
var quantitiesM2 = new Dictionary<ElementId, double>();
foreach (var pair in quantities)
{
    if (wantArea) quantitiesM2[pair.Key] = pair.Value * SquareMetresPerSquareFoot;
    else quantitiesMm[pair.Key] = pair.Value * MillimetresPerFoot;
}
string quantitiesAre = refused != null ? null : wantArea
    ? "areas in SQUARE FEET, Revit's own unit - never m\u00b2. quantitiesM2 has the same in m\u00b2; groupBy gives m\u00b2 for each size"
    : "lengths in FEET, Revit's own unit - never metres. quantitiesMm has the same in mm; groupBy gives metres for each size";

if (refused == null && groupOf != null)
{
    var unit = wantArea ? "m\u00b2" : "m";
    var what = wantArea ? "area" : "length";
    Func<ICollection<Element>, string> said = some =>
    {
        var with = some.Where(one => quantities.ContainsKey(one.Id)).ToList();
        double sum = with.Sum(one => wantArea ? quantitiesM2[one.Id] : quantitiesMm[one.Id] / 1000.0);
        int without = some.Count - with.Count;
        return (with.Count == 0 ? "no " + what : sum.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " " + unit)
            + ", " + some.Count + (some.Count == 1 ? " piece" : " pieces")
            + (without == 0 || with.Count == 0 ? "" : ", " + without + " of them with no " + what + " and not in the total");
    };
    var every = elements.Where(one => one != null).GroupBy(one => one.Id).Select(same => same.First()).ToList();
    var rows = every.GroupBy(groupOf)
        .OrderByDescending(row => row.Any(one => quantities.ContainsKey(one.Id)))
        .ThenByDescending(row => row.Sum(one => quantities.ContainsKey(one.Id) ? quantities[one.Id] : 0.0))
        .ThenBy(row => row.Key, StringComparer.OrdinalIgnoreCase).ToList();
    findings.Add(string.Format("Total: {0}, in {1} group(s) by {2}", said(every), rows.Count, groupBy.Trim()));
    foreach (var row in rows) findings.Add(row.Key + ": " + said(row.ToList()));
}
