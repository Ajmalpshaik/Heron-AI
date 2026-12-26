#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
SET_FAMILY_FORMULA and REPORT_FAMILY_PARAMETERS say when a Yes/No still holds
the old answer of its formula, and a refused size_lookup says what its column is.

    python tests/test_old_formula_values.py

Exits 0 on a pass, 1 on a failure, 3 when it could not run (no .NET SDK) -
3 is NOT a pass (tests/README.md).

WHY THIS EXISTS
---------------
Issue #2155, seen on Revit 2024: "Is Kit" with the formula "Kit Number > 0.5"
read No beside a Kit Number of 1, a size was worked out from that No, and both
tools gave the values with no word of it. Issue #2156: Revit refused a formula
because the size table's column was headed ##OTHER##, and the answer spoke of
names and loops.

HOW IT RUNS WITHOUT REVIT
-------------------------
The rules touch no Revit type and are marked "RUN WITHOUT REVIT". They are
compiled as they are and run on made-up formulas and make-believe parameters.
What Revit is asked, and where the words go, is read as text.

WHAT IT CANNOT SAY: what Revit does. NOT RUN in any Revit.
"""

import importlib.util
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
SPEC = importlib.util.spec_from_file_location(
    "region_small_arcs", os.path.join(HERE, "test_region_small_arcs.py"))
REGION = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(REGION)

check = REGION.check
SET, REPORT = "set-family-formula", "report-family-parameters"

HELPERS = """
Func<string, double, bool, string> gives = (text, value, whole) =>
{
    var test = simpleTest(text);
    if (test == null) return "not a simple test";
    var answer = testGives(test, value, whole);
    return test.Item1 + "/" + (answer.HasValue ? (answer.Value ? "Yes" : "No") : "not said");
};
var family = new Dictionary<string, string> {
    { "Kit Number", "size_lookup(Table, \\"Is Kit\\", 0, Size)" }, { "Is Kit", "Kit Number > 0.5" }, { "Is Kit Tall", "Size > 9 mm" },
    { "Body", "if(Is Kit, Size, 2 * Size)" }, { "Half", "Body / 2" }, { "Hood", "if(Is Kit Tall, 1 mm, 2 mm)" },
    { "Size", null }, { "Table", "\\"Is Kit\\"" } };
"""

TYPES = """
class ForgeId { public string TypeId { get; set; } }
class New { public ForgeId Id; public ForgeId GetDataType() { return Id; } }
enum Old { Invalid, Number, YesNo, UT_Length, UT_Undefined }
class Before { public Old ParameterType { get; set; } }
"""

# A make-believe family for the reading itself, which is not marked: it names
# Revit's types, and these stand in for them.
FAMILY = """
enum StorageType { Integer, Double, String }
class Def { public string Name; public string Kind;
    public ForgeId GetDataType() { return new ForgeId { TypeId = Kind }; } }
class FamilyParameter { public Def Definition; public string Formula; public StorageType StorageType; public double? Holds; public bool Throws; }
class FamilyType {
    double? Read(FamilyParameter p) { if (p.Throws) throw new Exception("no"); return p.Holds; }
    public int? AsInteger(FamilyParameter p) { return (int?)Read(p); }
    public double? AsDouble(FamilyParameter p) { return Read(p); } }
class FamilyManager { public bool Throws; public List<FamilyParameter> All = new List<FamilyParameter>();
    public FamilyType CurrentType { get { return new FamilyType(); } }
    public List<FamilyParameter> Parameters { get { if (Throws) throw new Exception("no"); return All; } }
    public FamilyManager Add(string name, string kind, double? holds, string formula, bool throws = false) {
        All.Add(new FamilyParameter { Definition = new Def { Name = name, Kind = "autodesk.spec:spec." + kind + "-1.0.0" },
            StorageType = kind == "number" ? StorageType.Double : StorageType.Integer, Holds = holds, Formula = formula,
            Throws = throws });
        return this; } }
"""
READ_HELPERS = """
Func<FamilyParameter, bool> isYesNo = p => p.Definition.Kind.Contains("bool");
Func<FamilyManager, string> looked = manager =>
{
    var unread = new List<string>();
    var old = oldValues(manager, unread);
    return string.Join(",", old.Select(o => o.Item1)) + "/" + string.Join(",", unread);
};
Func<double?, double?, bool, FamilyManager> kit = (number, tick, throws) => new FamilyManager()
    .Add("Kit Number", "number", number, null, throws).Add("Is Kit", "bool", tick, "Kit Number > 0.5");
var stale = new List<Tuple<string, string, List<string>>> { Tuple.Create("Is Kit", "", new List<string> { "Body" }) };
"""
READS = [
    ("an old Yes/No is found", "looked(kit(1, 0, false))", "Is Kit/"),
    ("a right one is not", "looked(kit(1, 1, false))", "/"),
    ("one Revit throws on is said to be unchecked", "looked(kit(1, 0, true))", "/Is Kit"),
    ("one with no value is said to be unchecked", "looked(kit(null, 0, false))", "/Is Kit"),
    ("a listing that throws is said, and does not throw", "looked(new FamilyManager { Throws = true })",
     "/every Yes/No of this family"),
    ("the value set is marked when it is the old one", 'ageOf("Is Kit", stale)', " - OLD VALUE, see the findings"),
    ("and when it was worked out from the old one", 'ageOf("Body", stale)', " - MAY BE OLD, worked out from Is Kit"),
    ("and not when it was not", '"[" + ageOf("Hood", stale) + "]"', "[]"),
]

# (what it holds, the C# asked, what it must say)
RUNS = [
    ("a number over its limit", 'gives("Kit Number > 0.5", 1, false)', "Kit Number/Yes"),
    ("a number under its limit", 'gives("Kit Number > 0.5", 0, false)', "Kit Number/No"),
    ("a less-than with a minus and no spaces", 'gives("Kit Number<-2", -3, false)', "Kit Number/Yes"),
    ("a whole number equal to one", 'gives("Count = 3", 3, true)', "Count/Yes"),
    ("a number not whole asked for equal is never judged", 'gives("Kit Number = 1", 1, false)', "Kit Number/not said"),
    ("a number on its limit is never judged", 'gives("Kit Number > 0.5", 0.5, false)', "Kit Number/not said"),
    ("a whole number on its limit is", 'gives("Count > 3", 3, true)', "Count/No"),
    ("a limit with a unit is left alone", 'gives("Size > 60 mm", 61, false)', "not a simple test"),
    ("two parameters are left alone", 'gives("Size > Kit Number", 61, false)', "not a simple test"),
    ("what uses it, itself and through another, and no name that only holds it",
     'string.Join(",", whoUses("Is Kit", family))', "Body,Half"),
    ("a kind from 2022 on", 'kindWord(new New { Id = new ForgeId { TypeId = "autodesk.spec.aec:length-2.0.0" } }, '
     '"GetDataType", "ParameterType")', "length"),
    ("a whole number's kind", 'kindWord(new New { Id = new ForgeId { TypeId = "autodesk.spec:spec.int64-2.0.0" } }, '
     '"GetDataType", "ParameterType")', "integer"),
    ("a kind Revit leaves empty", '"[" + kindWord(new New { Id = new ForgeId { TypeId = "" } }, "GetDataType", '
     '"ParameterType") + "]"', "[]"),
    ("a kind before 2022", 'kindWord(new Before { ParameterType = Old.Number }, "GetDataType", "ParameterType")', "number"),
    ("a unit type before 2022", 'kindWord(new Before { ParameterType = Old.UT_Length }, "GetDataType", "ParameterType")',
     "length"),
    ("no unit type before 2022", '"[" + kindWord(new Before { ParameterType = Old.UT_Undefined }, "GetDataType", '
     '"ParameterType") + "]"', "[]"),
]

# Only in SET_FAMILY_FORMULA.
LOOKUPS = [
    ("the lookup of the issue is read",
     'string.Join(";", lookups("size_lookup(Lookup Table Name, \\"KIT\\", 1, Nominal Diameter)").Select(l => l[0] + "/" + '
     'l[1]))', "Lookup Table Name/KIT", None),
    ("two lookups, one naming its table in quotes",
     'string.Join(";", lookups("if(A, size_lookup(\\"T\\", \\"X\\", 1, D), Size_Lookup( Tab , \\"Y\\", 2, D))").Select(l => '
     'l[0] + "/" + l[1]))', '"T"/X;Tab/Y', None),
    ("a column of no kind is said not to match, with the header to use",
     'columnSaid("T", "KIT", "", "Kit Number", "number", true)', 'KIT##NUMBER##GENERAL', "THEY DO NOT MATCH"),
    ("nor is a text column",
     'columnSaid("T", "KIT", "string", "Kit Number", "number", true)', "typed string", "THEY DO NOT MATCH"),
    ("a length column under a number is said not to match",
     'columnSaid("T", "KIT", "length", "Kit Number", "number", true)', "typed length", "THEY DO NOT MATCH"),
    ("a column that matches is never blamed", 'columnSaid("T", "KIT", "number", "Kit Number", "number", true)',
     "typed number", "!THEY DO NOT MATCH"),
    ("nor one inside a longer formula", 'columnSaid("T", "KIT", "length", "Kit Number", "number", false)', "typed length",
     "!THEY DO NOT MATCH"),
    ("nor a kind this cannot be sure of", 'columnSaid("T", "D", "length", "Port", "pipesize", true)', "typed pipesize",
     "!THEY DO NOT MATCH"),
]


def reading(text):
    """The reading of the family, as it stands in the card."""
    start = text.find("Func<FamilyManager, List<string>, List<Tuple<")
    return "" if start < 0 else text[start:text.find("    return old;\n};\n", text.find("foreach (var entry", start))
                                     + len("    return old;\n};\n")]


def run(blocks, asked, text):
    helpers = READ_HELPERS.split("Func<FamilyManager, string>", 1)
    lines = (["using System;", "using System.Collections.Generic;", "using System.Linq;"] + blocks
             + [HELPERS, helpers[0], reading(text), "Func<FamilyManager, string>" + helpers[1]])
    for index, row in enumerate(asked):
        lines.append('Console.WriteLine("RUN|%d|" + (%s));' % (index, row[1]))
    out, why = REGION.run("\n".join(lines) + "\n" + TYPES + FAMILY)
    if out is None:
        print("NOT RUN - %s. NOT RUN is not a pass (tests/README.md)." % why)
        return None
    answers = {}
    for line in out:
        parts = line.split("|", 2)
        if parts[0] == "RUN":
            answers[int(parts[1])] = parts[2]
    if not answers:
        check(False, "the marked text compiles and runs on its own")
        print("\n".join(out))
    return answers


def main():
    print("Old values after a formula, and a refused lookup's column (issues #2155 and #2156)")
    texts, blocks = {}, {}
    for folder in (SET, REPORT):
        texts[folder] = REGION.read(os.path.join(REGION.ROOT, "brain", "fragments", folder, "impl", "any", "fragment.cs"))
        blocks[folder] = REGION.marked(texts[folder])
        check(len(blocks[folder]) >= 1 and "simpleTest" in blocks[folder][0],
              "%s: the old value rule is marked RUN WITHOUT REVIT" % folder)

    code = dict((folder, re.sub(r"//[^\n]*", "", text)) for folder, text in texts.items())
    check("var old = oldValues(fm, unread);" in code[SET] and "findings.Insert(0, string.Join(" in code[SET],
          "%s: an old value is said first in the findings" % SET)
    check("old = oldValues(manager, unread);" in code[REPORT] and "ageOf(name, old)" in code[REPORT]
          and "if (old.Count > 0) findings.Add(string.Join(" in code[REPORT],
          "%s: an old value is said beside the value and in the findings" % REPORT)
    check("+ ageOf(wantedName, old) + " in code[SET], "%s: the value it gives is marked when it is old" % SET)
    for folder in (SET, REPORT):
        check("if (unread.Count > 0) findings.Add(unreadSaid(unread));" in code[folder],
              "%s: a value that could not be checked is said" % folder)
    check("could not be read, so they were not checked." in code[SET],
          "%s: a size table that could not be read is said" % SET)
    check(len(re.findall(r"\.SetFormula\(", code[SET])) == 1,
          "%s: no formula but the one asked for is ever set" % SET)
    check("+ aboutLookups()" in code[SET] and code[SET].find("RollBack()") < code[SET].find("+ aboutLookups()"),
          "%s: a refused formula's lookups are looked into, after the rollback" % SET)
    check(len(blocks[SET]) == 2 and "columnSaid" in blocks[SET][-1], "%s: so is the lookup rule" % SET)

    if not REGION.failures:
        def whole(folder):
            text = texts[folder]
            start = text.find("// THE OLD VALUE RULE")
            return text[start:text.find("    return old;\n};\n", text.find("foreach (var entry", start))]
        check(whole(SET) == whole(REPORT), "THE OLD VALUE RULE reads alike in both cards")
        answers = run(blocks[SET], RUNS + LOOKUPS + READS, texts[SET])
        if answers is None:
            return 3
        for index, row in enumerate(RUNS):
            got = answers.get(index)
            check(got == row[2], "#2155: %s%s" % (row[0], "" if got == row[2] else " - got %r" % (got,)))
        for index, (name, _, wanted) in enumerate(READS, len(RUNS) + len(LOOKUPS)):
            got = answers.get(index)
            check(got == wanted, "#2155: %s%s" % (name, "" if got == wanted else " - got %r" % (got,)))
        for index, (name, _, words, also) in enumerate(LOOKUPS, len(RUNS)):
            got = answers.get(index, "")
            right = got == words if also is None else (
                words in got and (also[1:] not in got if also[0] == "!" else also in got))
            check(right, "#2156: %s%s" % (name, "" if right else " - got %r" % (got,)))
    print()
    print("%d passed, %d failed" % (REGION.passes[0], len(REGION.failures)))
    return 1 if REGION.failures else 0


if __name__ == "__main__":
    sys.exit(main())
