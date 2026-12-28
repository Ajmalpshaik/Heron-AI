#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
SET_FAMILY_FORMULA version 8 works out again what uses the ONE formula it sets,
in every type, as its list does. The whole card is run, on a make-believe family.

    python tests/test_one_formula_works_out_its_users.py [folder]

Exits 0 on a pass, 1 on a failure, 3 when it could not run (no .NET SDK) -
3 is NOT a pass (tests/README.md). A second folder of the same shape may be
named, to see it fail on older code.

WHY IT EXISTS - row 5b-2575. Revit 2024: "LD = LA / 4" set alone gave LD 50, and
LE, "LD + 1 mm", still read 11.

HOW IT RUNS WITHOUT REVIT. The make-believe family does the one thing measured in
Revit: a formula is worked out when it is SET, in every type, and what uses it is
not. It stands in for that and for nothing else. Group UU runs the real one.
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
CS = os.path.join(BASE, "brain", "fragments", "set-family-formula", "impl", "any", "fragment.cs")

FAMILY = r"""
enum StorageType { None, Integer, Double, String, ElementId }
class ElementId { }
class Definition { public string Name; }
class FamilyParameter { public Definition Definition; public string Formula; public StorageType StorageType = StorageType.Double;
    public bool CanAssignFormula = true; public bool TakenOnce; }
class FamilyType { public string Name; public Dictionary<string, double> Holds = new Dictionary<string, double>();
    public bool HasValue(FamilyParameter p) { return Holds.ContainsKey(p.Definition.Name); }
    public double? AsDouble(FamilyParameter p) { return Holds[p.Definition.Name]; }
    public int? AsInteger(FamilyParameter p) { return null; }
    public string AsString(FamilyParameter p) { return null; }
    public ElementId AsElementId(FamilyParameter p) { return null; }
    public string AsValueString(FamilyParameter p) { return Holds[p.Definition.Name].ToString(System.Globalization.CultureInfo.InvariantCulture); } }
class FamilyManager {
    public List<FamilyParameter> Parameters = new List<FamilyParameter>();
    public List<FamilyType> Types = new List<FamilyType>();
    public List<string> Asked = new List<string>();
    public FamilyType CurrentType { get { return Types[1]; } }
    public FamilyParameter get_Parameter(string name) { return Parameters.FirstOrDefault(p => p.Definition.Name == name); }
    public void SetFormula(FamilyParameter p, string text) {
        Asked.Add(p.Definition.Name + "=" + text);
        if (text != null && p.TakenOnce) throw new Exception("not a second time");
        p.Formula = text;
        if (text == null) return;
        var says = System.Text.RegularExpressions.Regex.Match(text, @"^(\w+) ([/*+]) (\d+)( mm)?$");
        if (!says.Success) throw new Exception("not a formula");
        foreach (var type in Types) {
            var from = type.Holds[says.Groups[1].Value];
            var by = double.Parse(says.Groups[3].Value);
            type.Holds[p.Definition.Name] = says.Groups[2].Value == "/" ? from / by : says.Groups[2].Value == "*" ? from * by : from + by;
        } } }
class Family { public ElementId Id; }
class Document { public bool IsFamilyDocument = true; public FamilyManager FamilyManager = new FamilyManager();
    public Family OwnerFamily = new Family(); public void Regenerate() { } }
class SubTransaction {
    Document doc; List<string> formulas; List<Dictionary<string, double>> holds; bool started, ended;
    public SubTransaction(Document d) { doc = d; }
    public void Start() { started = true; formulas = doc.FamilyManager.Parameters.Select(p => p.Formula).ToList();
        holds = doc.FamilyManager.Types.Select(t => new Dictionary<string, double>(t.Holds)).ToList(); }
    public void Commit() { ended = true; }
    public void RollBack() { ended = true;
        for (var i = 0; i < formulas.Count; i++) doc.FamilyManager.Parameters[i].Formula = formulas[i];
        for (var i = 0; i < holds.Count; i++) doc.FamilyManager.Types[i].Holds = holds[i]; }
    public bool HasStarted() { return started; } public bool HasEnded() { return ended; } }
class SizeColumn { public string Name; }
class FamilySizeTable { public int NumberOfColumns; public SizeColumn GetColumnHeader(int i) { return null; } }
class FamilySizeTableManager { public static FamilySizeTableManager GetFamilySizeTableManager(Document d, ElementId id) { return null; }
    public List<string> GetAllSizeTableNames() { return null; } public FamilySizeTable GetSizeTable(string name) { return null; } }
"""

# LA is 100 in type A and 200 in type B, the current one. LD was typed as 10, and LE,
# LF and LX were worked out from what they use.
HELPERS = r"""
Func<bool, Document> family = onlyOnce =>
{
    var doc = new Document();
    Action<string, string, double, double> add = (name, text, a, b) =>
    {
        doc.FamilyManager.Parameters.Add(new FamilyParameter { Definition = new Definition { Name = name }, Formula = text });
        doc.FamilyManager.Types[0].Holds[name] = a;
        doc.FamilyManager.Types[1].Holds[name] = b;
    };
    doc.FamilyManager.Types.Add(new FamilyType { Name = "A" });
    doc.FamilyManager.Types.Add(new FamilyType { Name = "B" });
    add("LA", null, 100, 200); add("LD", null, 10, 10); add("LF", "LE * 2", 22, 22); add("LE", "LD + 1 mm", 11, 11);
    add("LX", "LA / 2", 50, 100); add("Free", null, 7, 7);
    doc.FamilyManager.get_Parameter("LE").TakenOnce = onlyOnce;
    return doc;
};
Func<Document, string, string> reads = (doc, names) => string.Join(" ", names.Split(',').Select(n =>
    n + " " + string.Join("/", doc.FamilyManager.Types.Select(t => t.AsValueString(doc.FamilyManager.get_Parameter(n))))));
Func<bool, string, string, string, string> after = (onlyOnce, name, text, names) =>
    { var doc = family(onlyOnce); Run(doc, name, text); return reads(doc, names); };
Func<bool, string, string, string> told = (onlyOnce, name, text) =>
    { var doc = family(onlyOnce); return string.Join(" ## ", Run(doc, name, text)); };
Func<string, string, string> asked = (name, text) =>
    { var doc = family(false); Run(doc, name, text); return string.Join(",", doc.FamilyManager.Asked); };
"""

# (what it holds, the C# asked, the words the answer holds; ! before words it must not hold)
RUNS = [
    ("what uses the one formula set follows it, in both types", 'after(false, "LD", "LA / 4", "LD,LE")', "LD 25/50 LE 26/51"),
    ("and what uses that", 'after(false, "LD", "LA / 4", "LF")', "LF 52/102"),
    ("the answer names both, with what they give", 'told(false, "LD", "LA / 4")',
     'Also worked out again, because they use it, with their formulas as they were: "LE" gives 51  ||  "LF" gives 102.'),
    ("what does not use it is not touched", 'asked("LD", "LA / 4")', "!LX="),
    ("a formula nothing uses is set once, as before", '"[" + asked("Free", "LA / 4") + "]"', "[Free=LA / 4]"),
    ("and nothing more is said of it", 'told(false, "Free", "LA / 4")', "!worked out again"),
    ("a clear is one step, as before", '"[" + asked("LE", "") + "]"', "[LE=]"),
    ("one Revit would not take again keeps its formula and is said", 'told(true, "LD", "LA / 4")',
     'NOT WORKED OUT AGAIN: Revit would not take the formula of "LE" a second time'),
    ("a formula Revit refuses changes nothing", 'after(false, "LD", "no such thing", "LD,LE")', "LD 10/10 LE 11/11"),
    ("a list works out what uses it as version 7 did", 'after(false, "", "LD = LA / 4; Free = LA / 2", "LD,LE,LF,Free")',
     "LD 25/50 LE 26/51 LF 52/102 Free 50/100"),
    ("and says so in its own words", 'told(false, "", "LD = LA / 4; Free = LA / 2")', "because they use one of these"),
]


def main():
    print("One formula set alone, and what uses it (row 5b-2575)")
    lines = ["using System;", "using System.Collections.Generic;", "using System.Linq;",
             "List<string> Run(Document doc, string parameterName, string formula) {", REGION.read(CS),
             "return findings; }", HELPERS]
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
