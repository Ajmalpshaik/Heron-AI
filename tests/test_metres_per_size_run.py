#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   14
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
"How many metres of pipe of each size" is answered in metres - MEASURE_RUN_QUANTITIES'
and GROUP_AND_COUNT's own C#, run against stand-ins (rows 5b-3015, 5b-3016).

    python tests/test_metres_per_size_run.py

WHY IT EXISTS - seen on Revit 2024, 2026-12-28. Three cards answered it, and the totals
read 29.53, 13.12 and 14.76. Those are feet and nothing said so: a bill of quantities
wants 9.00, 4.00 and 4.50 m.

HOW, AND WHAT IT CANNOT SAY
The whole fragment.cs of each card is run by tests/support/cards_run.py, on the pipes and
ducts of that run. What Revit itself answers is NEEDS REAL REVIT - Group VV.

A second tree may be named, to see it fail on older code:
    python tests/test_metres_per_size_run.py <folder>
"""

import re
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "support"))
import cards_run as RUN                                           # noqa: E402

check = RUN.check

HARNESS = r"""
namespace HeronMetres.Stand
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    public enum StorageType { None, Double, String, ElementId }
    public enum BuiltInParameter
    { INVALID, CURVE_ELEM_LENGTH, RBS_CURVE_SURFACE_AREA, FAMILY_LEVEL_PARAM, SCHEDULE_LEVEL_PARAM, LEVEL_PARAM,
      INSTANCE_REFERENCE_LEVEL_PARAM, RBS_START_LEVEL_PARAM, RBS_CALCULATED_SIZE, ALL_MODEL_MARK, DOOR_NUMBER }
    public class ElementId
    {
        private readonly long _value;
        public ElementId(long value) { _value = value; }
        public override string ToString() { return _value.ToString(); }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other)._value == _value; }
        public override int GetHashCode() { return _value.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public class Definition { public string Name; }
    public class InternalDefinition : Definition { public BuiltInParameter BuiltInParameter; }
    public class Parameter
    {
        public ElementId Id; public Definition Definition; public StorageType StorageType = StorageType.String; public BuiltInParameter Which;
        public string Text; public double Number; public ElementId Held; public bool IsShared; public Guid GUID;
        public bool HasValue { get { return StorageType == StorageType.Double || Text != null || Held != null; } }
        public double AsDouble() { return Number; }
        public string AsValueString() { return null; }
        public string AsString() { return Text; }
        public ElementId AsElementId() { return Held; }
    }
    public class Curve { public double Length; }
    public class Location { }
    public class LocationCurve : Location { public Curve Curve; }
    public class Element
    {
        public Document Document; public ElementId Id; public string Name = ""; public ElementId Kind = new ElementId(-1), LevelId = new ElementId(-1);
        public List<Parameter> Shown = new List<Parameter>(), Hidden = new List<Parameter>(); public Location Location;
        public ElementId GetTypeId() { return Kind; }
        // Revit's Properties order holds one of them twice, as seen for Size.
        public IList<Parameter> GetOrderedParameters() { return Shown.Concat(Shown.Take(1)).ToList(); }
        public IList<Parameter> GetParameters(string name) { return Shown.Concat(Hidden).Where(p => p.Definition.Name == name).ToList(); }
        public Parameter get_Parameter(BuiltInParameter which) { return Shown.Concat(Hidden).FirstOrDefault(p => p.Which == which && which != BuiltInParameter.INVALID); }
        public Parameter get_Parameter(Guid shared) { return Shown.Concat(Hidden).FirstOrDefault(p => p.IsShared && p.GUID == shared); }
    }
    public class Level : Element { }
    public class Units { public string Of; }
    public class Document
    {
        public List<Element> Model = new List<Element>(); public string UnitsAre = "mm";
        public Element GetElement(ElementId id) { return Model.FirstOrDefault(e => e.Id == id); }
        public Units GetUnits() { return new Units { Of = UnitsAre }; }
    }
    public class ForgeTypeId { public bool Area; }
    public static class SpecTypeId { public static ForgeTypeId Length = new ForgeTypeId(), Area = new ForgeTypeId { Area = true }; }
    public class FormatValueOptions { public bool AppendUnitSymbol; }
    public static class UnitFormatUtils
    {
        public static string Format(Units units, ForgeTypeId spec, double value, bool forEditing, FormatValueOptions how)
        {
            if (!how.AppendUnitSymbol) throw new InvalidOperationException("no unit asked for");
            var plain = System.Globalization.CultureInfo.InvariantCulture;
            if (spec.Area) return (value * 0.09290304).ToString("0.00", plain) + " m\u00b2";
            return units.Of == "m" ? (value * 0.3048).ToString("0.000", plain) + " m" : units.Of == "ft" ? value.ToString("0.0", plain) + "'"
                : (value * 304.8).ToString("0", plain) + " mm";
        }
    }
}

namespace HeronMetres
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronMetres.Stand;

    public static class Program
    {
        private static Dictionary<ElementId, double> Feet = null, Mm = null, M2 = null;

        private static Dictionary<string, object> Measure(Document doc, IList<Element> elements, string measure, string groupBy)
        {
#line 1 "measure-run-quantities/fragment.cs"
%(measure)s
#line default
            var told = %(measure.said)s;
            Feet = quantities;
            // Worked out here, so older code is handed the same; section 4 reads the card's own.
            Mm = wantArea ? new Dictionary<ElementId, double>() : Feet.ToDictionary(p => p.Key, p => p.Value * 304.8);
            M2 = wantArea ? Feet.ToDictionary(p => p.Key, p => p.Value * 0.09290304) : new Dictionary<ElementId, double>();
            return told;
        }

        private static Dictionary<string, object> Group(Document doc, IDictionary<ElementId, string> values, IDictionary<ElementId, double> quantities,
            IDictionary<ElementId, double> quantitiesMm, IDictionary<ElementId, double> quantitiesM2)
        {
#line 1 "group-and-count/fragment.cs"
%(group)s
#line default
            var told = %(group.said)s;
            told["totalOf"] = totals.ToDictionary(p => p.Key.ToString(), p => p.Value);
            return told;
        }

        private static int _next = 9000;
        private static Parameter Text(string name, string text, BuiltInParameter which = BuiltInParameter.INVALID)
        { return new Parameter { Id = new ElementId(_next++), Definition = new InternalDefinition { Name = name, BuiltInParameter = which }, Text = text, Which = which }; }

        // An element: "size|length mm|area m2|system|marks". A length or an area of - is none.
        private static object One(JsonElement one)
        {
            var doc = new Document { UnitsAre = one.GetProperty("units").GetString() };
            doc.Model.Add(new Level { Id = new ElementId(1), Name = "L1" });
            doc.Model.Add(new Element { Id = new ElementId(2), Name = "Copper", Shown = { Text("Type Mark", "CU") } });
            var elements = new List<Element>();
            foreach (var words in one.GetProperty("runs").EnumerateArray().Select(v => v.GetString().Split('|')))
            {
                var run = new Element { Document = doc, Id = new ElementId(100 + elements.Count), Kind = new ElementId(2), LevelId = new ElementId(1) };
                if (words[0] != "-") run.Shown.Add(Text("Size", words[0], BuiltInParameter.RBS_CALCULATED_SIZE));
                run.Shown.Add(Text("System Type", words[3]));
                if (words[1] != "-") run.Shown.Add(new Parameter { Id = new ElementId(_next++), Definition = new Definition { Name = "Length" }, StorageType = StorageType.Double,
                    Number = double.Parse(words[1]) / 304.8, Which = BuiltInParameter.CURVE_ELEM_LENGTH });
                if (words[2] != "-") run.Shown.Add(new Parameter { Id = new ElementId(_next++), Definition = new Definition { Name = "Area" }, StorageType = StorageType.Double,
                    Number = double.Parse(words[2], System.Globalization.CultureInfo.InvariantCulture) / 0.09290304, Which = BuiltInParameter.RBS_CURVE_SURFACE_AREA });
                run.Hidden.Add(Text("Size", "not shown"));
                if (words[4] == "two") run.Shown.Add(Text("Size", "another", BuiltInParameter.ALL_MODEL_MARK));
                doc.Model.Add(run); elements.Add(run);
                if (words[4] == "twice") elements.Add(run);
            }
            var said = Measure(doc, elements, one.GetProperty("measure").GetString(), one.GetProperty("by").GetString());
            var kind = one.GetProperty("kind").GetString();
            if (kind == "not grouped") return said;
            // As READ_ELEMENT_PARAMETERS leaves them: a blank one is in no value.
            var sizes = elements.Distinct().Where(e => !string.IsNullOrEmpty((e.get_Parameter(BuiltInParameter.RBS_CALCULATED_SIZE) ?? new Parameter()).Text))
                .ToDictionary(e => e.Id, e => e.get_Parameter(BuiltInParameter.RBS_CALCULATED_SIZE).Text);
            if (kind == "none") return Group(doc, sizes, null, null, null);
            if (kind == "no kind") return Group(doc, sizes, Feet, null, null);
            if (kind == "another's") return Group(doc, sizes, Feet, Mm.ToDictionary(p => p.Key, p => p.Value * 2), M2);
            return Group(doc, sizes, Feet, Mm, M2);
        }

        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    object said;
                    try { said = One(one); }
                    catch (Exception failure) { said = new { threw = failure.ToString() }; }
                    Console.WriteLine(JsonSerializer.Serialize(said));
                }
            return 0;
        }
    }
}
"""

# The five pipes and four ducts of the run on Revit 2024.
PIPES = ["25 mm|6000|0.6|Supply|", "25 mm|3000|0.3|Return|", "50 mm|4000|0.8|Supply|", "100 mm|2000|0.7|Supply|", "100 mm|2500|0.9|Return|"]
DUCTS = ["300x200|5000|5.0|Supply Air|", "300x200|2500|2.5|Supply Air|", "200|3300|2.07|Supply Air|", "200x300|1500|1.5|Supply Air|"]


def case(runs, by="", measure="length", units="mm", kind="not grouped"):
    return {"runs": runs, "by": by, "measure": measure, "units": units, "kind": kind}


ODD = PIPES + ["|1000|0.1|Supply|", "-|700|0.1|Supply|", "32 mm|-|-|Supply|", "25 mm|-|-|Supply|", "50 mm|1000|0.2|Supply|twice"]
CASES = {
    "by size": case(PIPES, "Size"),
    "capitals": case(PIPES, "size"),
    "area": case(DUCTS, "Size", "area"),
    "ducts": case(DUCTS, "Size"),
    "two names": case(PIPES, "Size, System Type"),
    "type and level": case(PIPES, "Type Name, Level, Type Mark"),
    "odd ones": case(ODD, "Size"),
    "two of a name": case(PIPES + ["65 mm|1000|0.2|Supply|two"], "Size"),
    "two of a name, picked": case(PIPES + ["65 mm|1000|0.2|Supply|two"], "Size {RBS_CALCULATED_SIZE}"),
    "nobody's": case(PIPES, "Sizze"),
    "one of two is nobody's": case(PIPES, "Size, Colour"),
    "no groupBy": case(PIPES),
    "wrong measure": case(PIPES, "Size", "weight"),
    "chain": case(PIPES, kind="chain"),
    "chain, project in m": case(PIPES, units="m", kind="chain"),
    "chain, area": case(DUCTS, measure="area", kind="chain"),
    "chain, odd": case(ODD, kind="chain"),
    "chain, no kind": case(PIPES, kind="no kind"),
    "chain, another's": case(PIPES, kind="another's"),
    "chain, a count": case(PIPES, kind="none"),
}


def body(bench):
    answers = bench.run(HARNESS, {"measure": "measure-run-quantities", "group": "group-and-count"}, list(CASES.values()))
    if not check(answers is not None, "the cards' C# builds and answers every case (%s)" % bench.tfm):
        return
    said = dict(zip(CASES, answers))
    for label, answer in said.items():
        if not check("threw" not in answer, "%s: it answered" % label, answer.get("threw")):
            return

    def lines(label):
        return said[label].get("findings") or []

    print("\n1. One call, in metres (row 5b-3015)")
    want = ["Total: 17.50 m, 5 pieces, in 3 group(s) by Size", "25 mm: 9.00 m, 2 pieces", "100 mm: 4.50 m, 2 pieces", "50 mm: 4.00 m, 1 piece"]
    check(lines("by size") == want, "the five pipes: the largest total first, and the grand total above", lines("by size"))
    check(lines("capitals")[1:] == want[1:], "the name in other capitals", lines("capitals"))
    check(lines("ducts") == ["Total: 12.30 m, 4 pieces, in 3 group(s) by Size", "300x200: 7.50 m, 2 pieces", "200: 3.30 m, 1 piece", "200x300: 1.50 m, 1 piece"],
          "the four ducts", lines("ducts"))
    check(lines("area") == ["Total: 11.07 m\u00b2, 4 pieces, in 3 group(s) by Size", "300x200: 7.50 m\u00b2, 2 pieces", "200: 2.07 m\u00b2, 1 piece", "200x300: 1.50 m\u00b2, 1 piece"],
          "their surface, in square metres", lines("area"))
    check(lines("two names")[1:3] == ["25 mm / Supply: 6.00 m, 1 piece", "50 mm / Supply: 4.00 m, 1 piece"] and len(lines("two names")) == 6,
          "two names, a comma between them", lines("two names"))
    check(lines("type and level")[1:] == ["Copper / L1 / CU: 17.50 m, 5 pieces"], "the type's name, the level and a value of the type", lines("type and level"))

    print("\n2. Nobody is dropped")
    got = lines("odd ones")
    check(got[:1] == ["Total: 20.20 m, 10 pieces, 2 of them with no length and not in the total, in 6 group(s) by Size"]
          and "25 mm: 9.00 m, 3 pieces, 1 of them with no length and not in the total" in got and "(Size blank): 1.00 m, 1 piece" in got
          and got[-1:] == ["32 mm: no length, 1 piece"], "a blank value and no length are each said, and one handed in twice is one", got)
    check(any(one.startswith("not shown: 0.70 m") for one in got), "one that shows no Size: the Size it holds is read", got)
    pieces = [int(one.split(" piece")[0].split()[-1]) for one in got]
    check(len(pieces) == 7 and sum(pieces[1:]) == pieces[0] == 10, "the pieces of every line add up to what was handed in", pieces)
    got = lines("two of a name")
    check(any("2 are called Size, not read - name one: Size {RBS_CALCULATED_SIZE} or Size {ALL_MODEL_MARK}" in one for one in got)
          and got[0].startswith("Total: 18.50 m, 6 pieces"), "two shown of that name: a line that says how to name one", got)
    check("65 mm: 1.00 m, 1 piece" in lines("two of a name, picked"), "    and named, it is read", lines("two of a name, picked"))

    print("\n3. A name nobody carries is refused, and a wrong measure as before")
    for label, name in (("nobody's", "'Sizze'"), ("one of two is nobody's", "'Colour'")):
        got = said[label]
        check(bench.word("measure-run-quantities", got) == RUN.REFUSED and name in got["refused"] and not got["quantities"] and not got["findings"],
              "%s: refused by name, nothing measured" % label, got["refused"])
    check("it shows Size" in (said["nobody's"]["refused"] or ""), "    with the near name there is", said["nobody's"]["refused"])
    check(said["wrong measure"]["refused"] and not lines("wrong measure"), "a measure it does not take", said["wrong measure"])

    print("\n4. Without groupBy, what it gave before, and what quantities holds")
    got = said["no groupBy"]
    check(got["quantities"] == said["by size"]["quantities"] and abs(got["totalMm"] - 17500) < 1e-6 and not got["refused"] and len(got["lengths"]) == 5, "the numbers are the same")
    check(not lines("no groupBy") and "FEET" in (got.get("quantitiesAre") or "") and "SQUARE FEET" in (said["area"].get("quantitiesAre") or ""),
          "no table, and the unit is said", got.get("quantitiesAre"))
    check(len(got.get("quantitiesMm") or []) == 5 and got.get("quantitiesM2") == [] and len(said["area"].get("quantitiesM2") or []) == 4 and said["area"].get("quantitiesMm") == [],
          "the same numbers in mm or in square metres, one of the two")
    first = [float(one.strip("[]").split(", ")[1]) for one in (got.get("quantitiesMm") or ["[0, 0]"])[:1] + (said["area"].get("quantitiesM2") or ["[0, 0]"])[:1]]
    check([round(one, 6) for one in first] == [6000, 5], "    6000 mm for the first pipe, 5 m\u00b2 for the first duct", first)

    # Row 5b-3072: what is declared outside every block is printed in the answer.
    code = re.sub(r'"(?:\\.|[^"\\])*"|//[^\n]*|\'(?:\\.|[^\'])\'', "", open(bench.path("measure-run-quantities", "impl", "any", "fragment.cs"), encoding="utf-8").read())
    outside, depth = "", 0
    for letter in code:
        depth -= letter == "}"
        outside += letter if depth == 0 else ""
        depth += letter == "{"
    shown = [name for name in ("measureWords", "areaWords", "lengthWords", "namesOneOf", "wantedMeasure") if re.search(r"\b%s\s*=" % name, outside)]
    check(shown == [] and "quantitiesAre =" in outside, "the word lists it works with are not printed (row 5b-3072)", shown)

    print("\n5. The totals of GROUP_AND_COUNT say their unit (row 5b-3016)")
    check(lines("chain") == ["Total: 17500 mm (17.50 m), 5 pieces, in 3 group(s)", "25 mm: 9000 mm (9.00 m), 2 pieces", "100 mm: 4500 mm (4.50 m), 2 pieces",
                             "50 mm: 4000 mm (4.00 m), 1 piece"], "in the project's unit, and in metres", lines("chain"))
    check(lines("chain, project in m")[1:2] == ["25 mm: 9.00 m, 2 pieces"], "a project in metres: once", lines("chain, project in m"))
    check(lines("chain, area")[1:2] == ["300x200: 7.50 m\u00b2, 2 pieces"], "areas in square metres", lines("chain, area"))
    for label in ("chain, no kind", "chain, another's"):
        check("THE UNIT IS NOT KNOWN" in "".join(lines(label)[:1]) and "do not read them as metres" in "".join(lines(label)[:1])
              and " m," not in "".join(lines(label)[1:]) and "25 mm: 29.5276, 2 pieces" in lines(label), "%s: said, and no unit written" % label, lines(label))
    got = lines("chain, odd")
    check(any(one.startswith("2 more were measured and have no value to group by") for one in got)
          and "32 mm: nothing measured, 1 piece" in got, "one with no value, and one with no length", got)
    check(abs(said["chain"]["totalOf"]["25 mm"] - 29.5275590551) < 1e-6 and not said["chain"]["incomplete"], "`totals` is as it was, for a card that goes on from it")
    check(not lines("chain, a count") and len(said["chain, a count"]["counts"]) == 3 and not said["chain, a count"]["totalOf"], "nothing measured: a count, as before")


if __name__ == "__main__":
    sys.exit(RUN.suite("Metres for each size (rows 5b-3015, 5b-3016)", body))
