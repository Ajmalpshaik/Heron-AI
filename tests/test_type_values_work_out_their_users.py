#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
SET_FAMILY_TYPE_VALUES version 10 works out again every formula that uses a value it
writes, says so, and refuses a text that names no size table. The whole card is run,
on a make-believe family.

    python tests/test_type_values_work_out_their_users.py [folder]

Exits 0 on a pass, 1 on a failure, 3 when it could not run (no .NET SDK) -
3 is NOT a pass (tests/README.md). A second folder of the same shape may be
named, to see it fail on older code.

WHY IT EXISTS - row 5b-2578. Revit 2024: the name of another size table put into
every type of a family left the size looked up through it at the old table's, and
the reply said nothing.

HOW IT RUNS WITHOUT REVIT. The make-believe family does what was measured in Revit:
a formula is worked out when it is SET and not when what it uses is given a formula;
FamilyManager.Set works out what uses the value, in the current type; a lookup whose
table is not there is refused when it is set, and by Set is left at its old value with
nothing said. It stands in for that and for nothing else. Group VM runs the real one.
"""

import importlib.util
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
SPEC = importlib.util.spec_from_file_location(
    "region_small_arcs", os.path.join(HERE, "test_region_small_arcs.py"))
REGION = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(REGION)
check = REGION.check

BASE = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else REGION.ROOT
CS = os.path.join(BASE, "brain", "fragments", "set-family-type-values", "impl", "any", "fragment.cs")

FAMILY = r"""
namespace Stand {
public enum StorageType { None, Integer, Double, String, ElementId }
public class ElementId { public static ElementId InvalidElementId = new ElementId(); }
public class ForgeTypeId { public string TypeId; public ForgeTypeId(string id) { TypeId = id; } }
public static class SpecTypeId {
    public static ForgeTypeId Length { get; } = new ForgeTypeId("length");
    public static ForgeTypeId Number { get; } = new ForgeTypeId("number");
    public static class Int { public static ForgeTypeId Integer { get; } = new ForgeTypeId("integer");
        public static ForgeTypeId NumberOfPoles { get; } = new ForgeTypeId("poles"); }
    public static class String { public static ForgeTypeId Text { get; } = new ForgeTypeId("text"); } }
public class Definition { public string Name; public ForgeTypeId Kind; public ForgeTypeId GetDataType() { return Kind; } }
public class SetOf { public int Size; }
public class FamilyParameter { public Definition Definition; public string Formula; public StorageType StorageType; public ElementId Id = new ElementId();
    public bool CanAssignFormula = true, IsReporting, IsDeterminedByFormula; public SetOf AssociatedParameters = new SetOf(); }
public class FamilyType { public string Name; public Dictionary<string, object> Holds = new Dictionary<string, object>();
    public bool HasValue(FamilyParameter p) { return Holds.ContainsKey(p.Definition.Name); }
    public double? AsDouble(FamilyParameter p) { return Holds[p.Definition.Name] as double?; }
    public int? AsInteger(FamilyParameter p) { return Holds[p.Definition.Name] as int?; }
    public string AsString(FamilyParameter p) { object held; Holds.TryGetValue(p.Definition.Name, out held); return held as string; }
    public ElementId AsElementId(FamilyParameter p) { return null; } }
public class FamilyTypes : List<FamilyType> { public int Size { get { return Count; } } }
public class FamilyManager {
    public List<FamilyParameter> Parameters = new List<FamilyParameter>();
    public FamilyTypes Types = new FamilyTypes();
    public Dictionary<string, Dictionary<string, double>> Tables = new Dictionary<string, Dictionary<string, double>>();
    public List<string> Asked = new List<string>();
    public string RefusesAgain = "";
    FamilyType current;
    public FamilyType CurrentType { get { return current ?? Types[0]; } set { current = value; Asked.Add("current " + value.Name); } }
    public void Back(FamilyType type) { current = type; }
    public FamilyParameter get_Parameter(string name) { return Parameters.FirstOrDefault(p => p.Definition.Name == name); }
    public FamilyParameter get_Parameter(Definition definition) { return get_Parameter(definition.Name); }
    object Works(string text, FamilyType type) {
        var literal = System.Text.RegularExpressions.Regex.Match(text, "^\"([^\"]*)\"$");
        if (literal.Success) return literal.Groups[1].Value;
        var looks = System.Text.RegularExpressions.Regex.Match(text, "^size_lookup\\(([^,]+), \"([^\"]*)\"");
        if (looks.Success) {
            Dictionary<string, double> table; double size;
            if (!Tables.TryGetValue((string)type.Holds[looks.Groups[1].Value], out table) || !table.TryGetValue(looks.Groups[2].Value, out size))
                throw new Exception("It is an invalid formula string.\r\nParameter name: formula");
            return size / 304.8;
        }
        var plus = System.Text.RegularExpressions.Regex.Match(text, "^([A-Za-z ]+) \\+ (\\d+) mm$");
        if (plus.Success) return (double)type.Holds[plus.Groups[1].Value] + double.Parse(plus.Groups[2].Value) / 304.8;
        return type.Holds[text];
    }
    public void SetFormula(FamilyParameter p, string text) {
        Asked.Add(p.Definition.Name + "=" + text);
        if (text != null && p.Definition.Name == RefusesAgain) throw new Exception("not a second time");
        if (text != null) foreach (var one in Types.Select(t => Tuple.Create(t, Works(text, t))).ToList()) one.Item1.Holds[p.Definition.Name] = one.Item2;
        p.Formula = text;
    }
    void Put(FamilyParameter p, object value) {
        Asked.Add("set " + p.Definition.Name + " in " + CurrentType.Name);
        CurrentType.Holds[p.Definition.Name] = value;
        for (var pass = 0; pass < 4; pass++)
            foreach (var one in Parameters.Where(o => o.Formula != null))
                try { CurrentType.Holds[one.Definition.Name] = Works(one.Formula, CurrentType); } catch (Exception) { }
    }
    public void Set(FamilyParameter p, double value) { Put(p, value); }
    public void Set(FamilyParameter p, int value) { Put(p, value); }
    public void Set(FamilyParameter p, string value) { Put(p, value); }
    public void Set(FamilyParameter p, ElementId value) { Put(p, value); }
    public FamilyType NewType(string name) {
        var made = new FamilyType { Name = name, Holds = new Dictionary<string, object>(CurrentType.Holds) }; Types.Add(made); current = made; return made; }
    public void DeleteCurrentType() { } public void RenameCurrentType(string name) { CurrentType.Name = name; } }
public class Family { public ElementId Id; }
public class FormatOptions { public bool UseDefault, SuppressTrailingZeros; public double Accuracy; public FormatOptions(FormatOptions from) { } }
public class FormatValueOptions { public void SetFormatOptions(FormatOptions options) { } }
public class Units { public FormatOptions GetFormatOptions(ForgeTypeId spec) { return null; } }
public static class UnitFormatUtils {
    public static bool TryParse(Units units, ForgeTypeId spec, string text, out double value) { return double.TryParse(text, out value); }
    public static string Format(Units units, ForgeTypeId spec, double value, bool edit) { return value.ToString(); }
    public static string Format(Units units, ForgeTypeId spec, double value, bool edit, FormatValueOptions options) { return value.ToString(); } }
public class Material { public string Name; public ElementId Id; }
public class Dimension { public FamilyParameter FamilyLabel; public double? Value; public string UniqueId = "d";
    public Func<double?> Reads; public Dimension Now() { Value = Reads(); return this; } }
public class FilteredElementCollector {
    Document doc; Type kind; public FilteredElementCollector(Document d) { doc = d; }
    public FilteredElementCollector OfClass(Type type) { kind = type; return this; }
    public IEnumerable<T> Cast<T>() { return kind == typeof(Dimension) ? doc.Dimensions.Select(d => (T)(object)d.Now()).ToList() : new List<T>(); } }
public class Document { public bool IsFamilyDocument = true; public FamilyManager FamilyManager = new FamilyManager(); public Family OwnerFamily = new Family();
    public List<Dimension> Dimensions = new List<Dimension>();
    public void Regenerate() { } public Units GetUnits() { return new Units(); } public Material GetElement(ElementId id) { return null; } }
public class SubTransaction : IDisposable {
    Document doc; List<string> formulas; List<Dictionary<string, object>> holds; FamilyType was;
    public SubTransaction(Document d) { doc = d; }
    public void Start() { was = doc.FamilyManager.CurrentType; formulas = doc.FamilyManager.Parameters.Select(p => p.Formula).ToList();
        holds = doc.FamilyManager.Types.Select(t => new Dictionary<string, object>(t.Holds)).ToList(); }
    public void Commit() { doc.FamilyManager.Asked.Add("kept"); }
    public void RollBack() { doc.FamilyManager.Asked.Add("taken back"); doc.FamilyManager.Back(was);
        for (var i = 0; i < formulas.Count; i++) doc.FamilyManager.Parameters[i].Formula = formulas[i];
        for (var i = 0; i < holds.Count; i++) doc.FamilyManager.Types[i].Holds = holds[i]; }
    public void Dispose() { } }
public class SizeColumn { public string Name; }
public class FamilySizeTable { public List<string> Names; public int NumberOfColumns { get { return Names.Count; } }
    public SizeColumn GetColumnHeader(int i) { return new SizeColumn { Name = Names[i] }; } }
public class FamilySizeTableManager { Document doc;
    public static FamilySizeTableManager GetFamilySizeTableManager(Document d, ElementId id) { return d.FamilyManager.Tables.Count == 0 ? null : new FamilySizeTableManager { doc = d }; }
    public List<string> GetAllSizeTableNames() { return doc.FamilyManager.Tables.Keys.ToList(); }
    public FamilySizeTable GetSizeTable(string name) { return new FamilySizeTable { Names = new[] { "" }.Concat(doc.FamilyManager.Tables[name].Keys).ToList() }; } }
}
"""

# Two types, A current. Body Length is looked up through Table Name: 51 in Sizes A, 102 in
# Sizes B; Sizes C has no such column. Overall uses it. Via hands Sub Name on as text, and
# Sub Length is looked up through that. Nothing uses Note. A plane is labelled Overall.
HELPERS = r"""
Func<Document> family = () =>
{
    var doc = new Document();
    var fm = doc.FamilyManager;
    fm.Types.Add(new FamilyType { Name = "A" });
    fm.Types.Add(new FamilyType { Name = "B" });
    Action<string, object, string> add = (name, value, text) =>
    {
        fm.Parameters.Add(new FamilyParameter { Formula = text, StorageType = value is string ? StorageType.String : StorageType.Double,
            Definition = new Definition { Name = name, Kind = value is string ? SpecTypeId.String.Text : SpecTypeId.Length } });
        foreach (var type in fm.Types) type.Holds[name] = value;
    };
    fm.Tables["Sizes A"] = new Dictionary<string, double> { { "BL", 51 } };
    fm.Tables["Sizes B"] = new Dictionary<string, double> { { "BL", 102 } };
    fm.Tables["Sizes C"] = new Dictionary<string, double> { { "XX", 7 } };
    add("Table Name", "Sizes A", null); add("Note", "", null); add("Width", 600 / 304.8, null); add("Sub Name", "Sizes A", null);
    add("Overall", 71 / 304.8, "Body Length + 20 mm");
    add("Body Length", 51 / 304.8, "size_lookup(Table Name, \"BL\", 10 mm, Width)");
    add("Via", "Sizes A", "Sub Name");
    add("Sub Length", 51 / 304.8, "size_lookup(Via, \"BL\", 10 mm, Width)");
    add("Half", 610 / 304.8, "Width + 10 mm");
    return doc;
};
Func<Document, string, string, string, string> call = (doc, types, name, value) =>
{
    try { return Run(doc, types, new Dictionary<string, string> { { name, value } }, false); }
    catch (Exception thrown) { return "THREW " + thrown.Message; }
};
Func<Document, string, string> reads = (doc, names) => string.Join(" ", names.Split(',').Select(n => n + " " + string.Join("/", doc.FamilyManager.Types.Select(t =>
    t.Holds[n] is double ? Math.Round((double)t.Holds[n] * 304.8, 1).ToString(System.Globalization.CultureInfo.InvariantCulture) : (string)t.Holds[n]))));
Func<string, string, string, string, string> after = (types, name, value, names) => { var doc = family(); call(doc, types, name, value); return reads(doc, names); };
Func<string, string, string, string> told = (types, name, value) => call(family(), types, name, value);
Func<string, string, string, string> asked = (types, name, value) =>
    { var doc = family(); call(doc, types, name, value); return "[" + string.Join(",", doc.FamilyManager.Asked) + "]"; };
Func<string, string> refusing = stubborn =>
    { var doc = family(); doc.FamilyManager.RefusesAgain = stubborn; return call(doc, "all", "Table Name", "Sizes B") + " ## " + reads(doc, "Overall"); };
Func<bool, string> labelled = stuck =>
{
    var doc = family();
    var overall = doc.FamilyManager.get_Parameter("Overall");
    doc.Dimensions.Add(new Dimension { FamilyLabel = overall, Reads = () => stuck ? 71 / 304.8 : doc.FamilyManager.CurrentType.AsDouble(overall) });
    return call(doc, "all", "Table Name", "Sizes B");
};
Func<string, string> noTables = types => { var doc = family(); doc.FamilyManager.Tables.Clear(); return call(doc, types, "Table Name", "Sizes B"); };
"""

NONE_HELD = 'This family holds no size table called "%s" - it holds Sizes A, Sizes B, Sizes C'
# (what it holds, the C# asked, the words the answer holds; ! before words it must not hold)
RUNS = [
    ("every type: the size looked up follows the text", 'after("all", "Table Name", "Sizes B", "Body Length")', "Body Length 102/102"),
    ("and what uses that size", 'after("all", "Table Name", "Sizes B", "Overall")', "Overall 122/122"),
    ("the text itself is in, in both types", 'after("all", "Table Name", "Sizes B", "Table Name")', "Table Name Sizes B/Sizes B"),
    ("the answer names both, with what they give", 'told("all", "Table Name", "Sizes B")',
     'Also worked out again, because they use it, with their formulas as they were: "Body Length" gives 102 mm  ||  "Overall" gives 122 mm.'),
    ("with no type made current", 'asked("all", "Table Name", "Sizes B")', "!current"),
    ("and their formulas as they were", 'asked("all", "Table Name", "Sizes B")',
     'Table Name=,Body Length=size_lookup(Table Name, "BL", 10 mm, Width),Overall=Body Length + 20 mm'),
    ("through another parameter too", 'after("all", "Sub Name", "Sizes B", "Sub Length")', "Sub Length 102/102"),
    ("one type: Revit works it out, and it is said", 'told("B", "Table Name", "Sizes B")', '"Body Length" gives 102 mm  ||  "Overall" gives 122 mm.'),
    ("and the other type keeps its size", 'after("B", "Table Name", "Sizes B", "Body Length")', "Body Length 51/102"),
    ("a length's users are said too", 'told("all", "Width", "700")', '"Half" gives 710 mm'),
    ("a text that names no table is refused, every type", 'told("all", "Table Name", "Sizes X")',
     'Nothing was written. "Sizes X" cannot go into "Table Name": the formula of "Body Length" looks its size up in the table this text names. '
     + NONE_HELD % "Sizes X"),
    ("and one type", 'told("B", "Table Name", "Sizes X")', "Nothing was written. \"Sizes X\" cannot go into"),
    ("with nothing asked of Revit", 'asked("all", "Table Name", "Sizes X") + asked("B", "Table Name", "Sizes X")', "[][]"),
    ("a blank names no table", 'told("all", "Table Name", "")', NONE_HELD % ""),
    ("a table without the column is refused", 'told("all", "Table Name", "Sizes C")', 'The size table "Sizes C" has no column "BL" - it has XX.'),
    ("a table's name in another case is not refused before it is tried",'told("all", "Table Name", "sizes b")', "!cannot go into"),
    ("a family with no size table says so", 'noTables("all")', "it holds none. WRITE_FAMILY_SIZE_TABLE"),
    ("no table through another parameter: nothing is kept, every type", 'told("all", "Sub Name", "Sizes X")', "THREW Revit would not work out the size lookup of \"Sub Length\""),
    ("and the tables it does hold are named", 'told("all", "Sub Name", "Sizes X")', "It is an invalid formula string. The size tables this family holds: Sizes A, Sizes B, Sizes C. NOTHING from this call was kept."),
    ("and one type", 'told("B", "Sub Name", "Sizes X")', "THREW A size lookup would find nothing with these values: \"Sub Length\""),
    ("a formula Revit will not take again: the types are written in turn", 'refusing("Overall")', "Each type was made current in turn"),
    ("and its size follows", 'refusing("Overall")', "Overall 122/122"),
    ("a plane that follows its size", 'labelled(false)', "every labelled dimension reads its parameter in the current type, the one looked at."),
    ("a plane that cannot is not kept", 'labelled(true)', "THREW Revit could not move the family to these values"),
    ("a text nothing uses is written as version 9 wrote it", 'asked("all", "Note", "x")', '[Note="x",Note=,kept]'),
    ("and nothing is said of any formula", 'told("all", "Note", "x")', "!worked out again"),
    ("nor of geometry that did not move", 'told("all", "Note", "x")', "so no geometry moved."),
    ("a text held already is not written", 'asked("all", "Table Name", "Sizes A")', "[]"),
]


def main():
    print("A value written into family types, and what uses it (row 5b-2578)")
    lines = ["using System;", "using System.Collections.Generic;", "using System.Linq;", "using Stand;",
             "string Run(Document doc, string typeName, IDictionary<string, string> values, bool deleteType) {", REGION.read(CS),
             'return string.Join(" ## ", findings); }', HELPERS]
    lines += ['Console.WriteLine("RUN|%d|" + (%s));' % (i, row[1]) for i, row in enumerate(RUNS)]
    out, why = REGION.run("\n".join(lines) + "\n" + FAMILY)
    if out is None:
        print("NOT RUN - %s. NOT RUN is not a pass (tests/README.md)." % why)
        return 3
    answers = dict(line.split("|", 2)[1:] for line in out if line.startswith("RUN|"))
    check(len(answers) == len(RUNS), "the card runs on the make-believe family")
    if len(answers) != len(RUNS):
        print("\n".join(out))
    for index, (name, _, words) in enumerate(RUNS):
        got = answers.get(str(index), "")
        right = got and (words[1:] not in got if words[0] == "!" else words in got)
        check(right, name + ("" if right else " - got %r" % got))
    print()
    print("%d passed, %d failed" % (REGION.passes[0], len(REGION.failures)))
    return 1 if REGION.failures else 0


if __name__ == "__main__":
    sys.exit(main())
