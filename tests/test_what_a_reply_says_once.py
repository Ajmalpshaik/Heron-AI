#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Three answers said once, in plain words. The first two cards are run whole, on
make-believe elements; the third is read.

    python tests/test_what_a_reply_says_once.py [folder]

Exits 0 on a pass, 1 on a failure, 3 when it could not run (no .NET SDK) -
3 is NOT a pass (tests/README.md). A second folder of the same shape may be
named, to see it fail on older code.

  READ_ELEMENT_PARAMETERS  row 5b-2834. Revit 2024, 3,056 pipe fittings: every
      value was written twice and "instance" 3,056 times. Past 50 values the
      sentence counts them; up to 50 it reads as it always did.
  ADD_DATUM_LEADERS        row 5b-2832. An end that has a bubble and does not show
      it in the view was answered with Revit's "not visible at the datumEnd".
  DISPLACE_ELEMENTS        row 5b-2835. Its own table of hosts was a top-level
      variable, and a reply prints every one.

NONE OF THIS IS A RUN IN REVIT: Group VK runs the real ones.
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

BASE = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else REGION.ROOT


def card(folder):
    return REGION.read(os.path.join(BASE, "brain", "fragments", folder, "impl", "any", "fragment.cs"))


MODEL = r"""
class ElementId { public int N; public static readonly ElementId InvalidElementId = new ElementId { N = -1 };
    public override string ToString() { return N.ToString(); } }
class Definition { public string Name = ""; }
class BindingMap { public bool Contains(Definition one) { return false; } }
class Document { public BindingMap ParameterBindings = new BindingMap(); public Element GetElement(ElementId id) { return null; } public void Regenerate() { } }
class Category { public string Name; }
class View { public string Name = "Level 1"; }
enum StorageType { ElementId, String, Double }
enum BuiltInParameter { INVALID, FAMILY_LEVEL_PARAM, SCHEDULE_LEVEL_PARAM, LEVEL_PARAM, INSTANCE_REFERENCE_LEVEL_PARAM, RBS_START_LEVEL_PARAM }
class InternalDefinition : Definition { public BuiltInParameter BuiltInParameter; }
class Parameter { static int made; public ElementId Id = new ElementId { N = ++made }; public Definition Definition = new InternalDefinition();
    public Element Element; public bool IsShared; public Guid GUID; public string Text; public StorageType StorageType = StorageType.String;
    public string AsValueString() { return null; } public string AsString() { return Text; } public double AsDouble() { return 0; }
    public ElementId AsElementId() { return ElementId.InvalidElementId; } }
class Element { public ElementId Id; public Category Category; public Document Document = new Document(); public bool IsValidObject = true;
    public ElementId LevelId = ElementId.InvalidElementId; public string Name; public string Held; public bool Lacks;
    public ElementId GetTypeId() { return ElementId.InvalidElementId; }
    public Parameter get_Parameter(BuiltInParameter which) { return null; }
    public Parameter get_Parameter(Guid guid) { return null; }
    public List<Parameter> GetOrderedParameters() { return new List<Parameter>(); }
    public System.Collections.IEnumerable Parameters { get { return new List<Parameter>(); } }
    public Parameter LookupParameter(string name) { return Lacks ? null : new Parameter { Text = Held }; }
    public List<Parameter> GetParameters(string name) { return Lacks ? new List<Parameter>() : new List<Parameter> { LookupParameter(name) }; } }
class Level : Element { }
class TextRange { public TextRange(int start, int length) { } }
enum FormatStatus { None, All, Mixed }
class FormattedText { public string GetPlainText() { return ""; } public string GetListType(TextRange r) { return "None"; }
    public int GetIndentLevel(TextRange r) { return 0; } public int GetListStartNumber(TextRange r) { return 0; }
    public FormatStatus GetBoldStatus(TextRange r) { return FormatStatus.None; }
    public FormatStatus GetItalicStatus(TextRange r) { return FormatStatus.None; }
    public FormatStatus GetUnderlineStatus(TextRange r) { return FormatStatus.None; } }
class TextNote : Element { public string Text = ""; public FormattedText GetFormattedText() { return new FormattedText(); } }
class ReferencePlane : Element { }
enum DatumEnds { End0, End1 }
class Leader { }
// Has[end] is a bubble the grid has there, Shown[end] one this view shows.
class DatumPlane : Element { public bool[] Has = new bool[2]; public bool[] Shown = new bool[2]; public Leader[] Made = new Leader[2];
    public bool Awkward;
    public bool CanBeVisibleInView(View v) { return true; }
    public bool HasBubbleInView(DatumEnds end, View v) { return Has[(int)end]; }
    public bool IsBubbleVisibleInView(DatumEnds end, View v) { return Shown[(int)end]; }
    public Leader GetLeader(DatumEnds end, View v) { return Made[(int)end]; }
    public void AddLeader(DatumEnds end, View v) {
        if (Awkward) throw new Exception("The view does not take one.");
        if (!Shown[(int)end]) throw new Exception("The bubble is not visible at the datumEnd of the datum plane.");
        Made[(int)end] = new Leader(); } }
"""

# (what it holds, the C# that makes the elements, words in the answer, words not in it)
READS = [
    ("50 values are written out, each with where it came from", "Many(50, i => \"DN\" + i)",
     ["50 of 50 carry a value", "7: DN7 (instance)", "from 50"], ["They hold", "All 50"]),
    ("51 of one value: the value once, and the source once", "Many(51, i => \"0.0 L/s\")",
     ["51 of 51 carry a value, 0 blank, 0 absent. All 51 hold \"0.0 L/s\".",
      "Which element holds which is in `values`", "Every one was read from the instance",
      "values 51", "from 0"], ["7: 0.0", "(instance)"]),
    ("3,056 of a few values: each with how many hold it, most common first",
     "Many(3056, i => i % 4 == 0 ? \"DN80\" : \"DN50\")",
     ["They hold 2 different values: \"DN50\" on 2292; \"DN80\" on 764.", "values 3056"], ["7: DN"]),
    ("3,056 different ones: the sentence stays short and says how many there are",
     "Many(3056, i => \"T-\" + i)", ["They hold 3056 different values, the 20 most common: ", "values 3056"], ["on 0"]),
    ("two long values with one beginning are two values",
     "Many(60, i => new string('x', 70) + (i % 2))", ["They hold 2 different values"], []),
    ("the blank and the absent ones are still named, every one",
     "Many(200, i => i <= 60 ? \"a\" : i <= 130 ? \"\" : null)",
     ["60 of 200 carry a value, 70 blank, 70 absent", "Blank: 61, 62, ", ", 130. Absent: 131, ", ", 200."], []),
]
DATUMS = [
    ("an end that has a bubble and does not show it is said in plain words, with the view", "true, true, true, false", "",
     ["added 1 none 1", "Grids 5: its end shows no bubble in \"Level 1\", so that end takes no elbow."],
     ["datumEnd", "Revit refused"]),
    ("where that is every end asked for, it is the refusal", "true, true, false, false", "start",
     ["added 0 none 1", "refusal [No elbow could be added. Grids 5: its start shows no bubble"], ["datumEnd"]),
    ("both ends shown take their elbows, and nothing is said", "true, true, true, true", "", ["added 2 none 0"], ["shows no"]),
    ("another reason of Revit's is still given as Revit gave it", "awkward", "end",
     ["added 0 none 0", "Revit refused the elbow - The view does not take one."], ["shows no"]),
]


def program():
    read = card("read-element-parameters")
    datum = card("add-datum-leaders")
    lines = ["using System;", "using System.Collections.Generic;", "using System.Linq;",
             "string Read(IList<Element> elements, string parameterName) {", read,
             'return findings + " | values " + values.Count + " from " + resolvedFrom.Count; }',
             "string Datum(Document doc, IList<Element> elements, View view, string ends) {", datum,
             'return "added " + added + " none " + noBubble + " " + string.Join(" / ", findings) + " refusal [" + refusal + "]"; }',
             "IList<Element> Many(int count, Func<int, string> held) { return Enumerable.Range(1, count).Select(i => new Element "
             "{ Id = new ElementId { N = i }, Held = held(i) == null ? null : held(i), Lacks = held(i) == null }).ToList(); }",
             "IList<Element> Grid(bool a, bool b, bool c, bool d) { return new List<Element> { new DatumPlane { Id = new ElementId "
             "{ N = 5 }, Category = new Category { Name = \"Grids\" }, Has = new[] { a, b }, Shown = new[] { c, d } } }; }"]
    for index, (_, made, _, _) in enumerate(READS):
        lines.append('Console.WriteLine("READ%d|" + Read(%s, "Size").Replace("\\n", " "));' % (index, made))
    for index, (_, made, ends, _, _) in enumerate(DATUMS):
        grid = "Grid(%s)" % (made if made != "awkward" else "true, true, true, true")
        lines.append("{ var grid = %s; ((DatumPlane)grid[0]).Awkward = %s; Console.WriteLine(\"DATUM%d|\" + Datum(new "
                     "Document(), grid, new View(), \"%s\").Replace(\"\\n\", \" \")); }"
                     % (grid, "true" if made == "awkward" else "false", index, ends))
    return "\n".join(lines) + "\n" + MODEL


def top_level(source):
    """The names a card declares outside every brace: what a reply prints."""
    bare = re.sub(r'//[^\n]*|/\*.*?\*/|@"(?:[^"]|"")*"|"(?:\\.|[^"\\\n])*"|\'(?:\\.|[^\'\\\n])*\'', "", source, flags=re.S)
    depth, outside = 0, []
    for char in bare:
        depth -= char == "}"
        outside.append(char if depth == 0 else " " if char != "\n" else char)
        depth += char == "{"
    return set(re.findall(r"^\s*[\w<>\[\], ]+\s(\w+)\s*(?:=|;)", "".join(outside), re.M))


def main():
    print("What a reply says once, in plain words (rows 5b-2832, 5b-2834, 5b-2835)")
    names = top_level(card("displace-elements"))
    check({"displaced", "putBackIds", "sets", "report", "leftOut", "refused"} <= names,
          "DISPLACE_ELEMENTS leaves its six answers - found %s" % ", ".join(sorted(names)))
    check("byHost" not in names, "and not its own table of what is hosted on what")

    out, why = REGION.run(program())
    if out is None:
        print("NOT RUN - %s. NOT RUN is not a pass (tests/README.md)." % why)
        return 3
    answers = dict(line.split("|", 1) for line in out if re.match(r"(READ|DATUM)\d+\|", line))
    check(len(answers) == len(READS) + len(DATUMS), "both cards run on the make-believe elements")
    if len(answers) != len(READS) + len(DATUMS):
        print("\n".join(out[-30:]))
    rows = [("READ%d" % i, r[0], r[2], r[3]) for i, r in enumerate(READS)]
    rows += [("DATUM%d" % i, r[0], r[3], r[4]) for i, r in enumerate(DATUMS)]
    for key, name, words, never in rows:
        got = answers.get(key, "")
        right = bool(got) and all(w in got for w in words) and not any(w in got for w in never)
        check(right, name + ("" if right else " - got %r" % got[:300]))
    check(0 < len(answers.get("READ3", "")) < 1500,
          "3,056 different values take under 1,500 characters of it - %d" % len(answers.get("READ3", "")))
    print()
    print("%d passed, %d failed" % (REGION.passes[0], len(REGION.failures)))
    return 1 if REGION.failures else 0


if __name__ == "__main__":
    sys.exit(main())
