#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
What Properties shows once is one parameter - in every card that finds one by name.

    python tests/test_one_name_one_parameter.py             # this repository
    python tests/test_one_name_one_parameter.py <folder>    # another copy of it

WHY IT EXISTS - rows 5b-3030 and 5b-3031, seen on Revit 2024 on 2026-12-28. Revit gave a
duct's Middle Elevation back twice, the very same parameter, and a sheet's Sheet Number
with a second one that Properties does not show. Fifteen cards called that two parameters
and read, picked and wrote nothing. And five rooms numbered over a number that was taken
answered "nothing changed", with no word of which room had it.

WHAT IT CHECKS
  1. THE BLOCK is word for word the same in every card that has it, stands there once,
     and no card reads a parameter by a name in any other way beside it - but for the
     lines listed below, each with its reason.
  2. THE CARDS' OWN C#, run against a stand-in model with four kinds of element: the
     same parameter given twice; two given, one shown; two given, both shown; one given
     and not shown. The first two and the last are one value. The third is never chosen
     from, and the answer says how each is named - and that name reaches it.
     TWO OF REVIT'S OWN THAT READ THE SAME are one value in the cards of READS_TWINS (D-164,
     row 5b-3130) - Category is that on every element. In every other card, the ones that
     write among them, they are refused as before; and so are two of Revit's own that
     differ, and one of the project's beside one of Revit's though both hold the same.
  3. A NUMBER THAT IS TAKEN is a refusal in words, and names a start that works.

Nine cards are run whole. Of six, too tied to views, links or whole files, the part that
finds the parameter is cut out of the card between two lines and run.

WHAT IT CANNOT SAY
Which of two parameters Revit shows, and whether it gives one twice on another release:
NEEDS REAL REVIT - Group VW. Exits 3 when .NET is absent or cannot build here, which is
NOT a pass.
"""

import importlib.util
import io
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
SPEC = importlib.util.spec_from_file_location("delete_reply", os.path.join(HERE, "test_delete_reply.py"))
RUNNER = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(RUNNER)
check = RUNNER.check

ROOT = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else RUNNER.ROOT
FRAGMENTS = os.path.join(ROOT, "brain", "fragments")

BEGIN = "// ---- ONE NAME IN PROPERTIES IS ONE PARAMETER (row 5b-3030) ----"
END = "// ---- the end of the shared block ----"

TWINS_BEGIN = "// ---- TWO OF REVIT'S OWN THAT READ THE SAME ARE ONE READING (D-164, row 5b-3130) ----"
TWINS_END = "// ---- the end of the twins block ----"

CARDS = (
    "read-element-parameters", "read-element-table", "export-parameters-to-csv", "copy-parameter-value",
    "select-by-parameter-value", "color-by-parameter", "edit-text-values", "assign-location-data",
    "compare-elements", "compare-models", "find-duplicate-values", "show-analysis-heatmap", "find-clashes",
    "check-model-standards", "renumber-sequential",
)
# D-164: the cards that take two of Revit's own that read the same as one value. The first
# seven through one block, word for word; compare-elements through a helper of its own.
TWINS_BLOCK = (
    "read-element-parameters", "read-element-table", "export-parameters-to-csv", "select-by-parameter-value",
    "find-duplicate-values", "compare-models", "check-model-standards",
)
READS_TWINS = TWINS_BLOCK + ("compare-elements",)
# A lookup by name that stays outside the block, and why.
BESIDE = {
    "find-clashes": {
        '"Fire Rating"': "a fixed name, guarded where it stands - tests/test_same_name_guard.py check 5",
    },
}


def raw(card):
    with io.open(os.path.join(FRAGMENTS, card, "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
        return handle.read().replace("\r\n", "\n")


def block_of(code):
    return code[code.index(BEGIN):code.index(END) + len(END)] if code.count(BEGIN) == 1 and code.count(END) == 1 else None


def twins_of(code):
    whole = code.count(TWINS_BEGIN) == 1 and code.count(TWINS_END) == 1
    return code[code.index(TWINS_BEGIN):code.index(TWINS_END) + len(TWINS_END)] if whole else None


def plain(code):
    return "\n".join(line for line in code.splitlines() if not line.lstrip().startswith("//"))


def the_copies():
    print("1. One block, the same in every card, and no other road to a name beside it")
    blocks = {card: block_of(raw(card)) for card in CARDS}
    first = blocks[CARDS[0]]
    for card in CARDS:
        if not check(blocks[card] is not None, "%s has the block, once" % card):
            continue
        check(blocks[card] == first, "%s has it word for word" % card)
        rest = plain(raw(card).replace(blocks[card], ""))
        roads = set(re.findall(r"\.(?:LookupParameter|GetParameters)\(\s*([^()]+?)\s*\)", rest)) - set(BESIDE.get(card, ()))
        check(not roads, "%s finds a parameter by name through the block alone%s"
              % (card, " - and not " + ", ".join(sorted(roads)) if roads else ""))
        check("parametersNamed(" in rest and "toldApart(" in rest, "%s uses both halves of it" % card)
    holding = sorted(name for name in os.listdir(FRAGMENTS)
                     if os.path.isfile(os.path.join(FRAGMENTS, name, "impl", "any", "fragment.cs")) and BEGIN in raw(name))
    check(holding == sorted(CARDS), "the cards that have the block are the ones listed here: %s"
          % (", ".join(sorted(set(holding) ^ set(CARDS))) or "yes"))
    twins = {card: twins_of(raw(card)) for card in TWINS_BLOCK}
    for card in TWINS_BLOCK:
        check(twins[card] is not None and twins[card] == twins[TWINS_BLOCK[0]],
              "%s has the block of D-164, once and word for word" % card)
    others = sorted(name for name in holding if name not in TWINS_BLOCK and TWINS_BEGIN in raw(name))
    check(not others, "and no card outside the list has it: %s" % (", ".join(others) or "yes"))


STAND_INS = r"""
namespace HeronNames.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public class ElementId
    {
        public static readonly ElementId InvalidElementId = new ElementId(-1);
        private readonly long _value;
        public ElementId(long value) { _value = value; }
        public override string ToString() { return _value.ToString(System.Globalization.CultureInfo.InvariantCulture); }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other)._value == _value; }
        public override int GetHashCode() { return _value.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public enum StorageType { None, Integer, Double, String, ElementId }
    public enum BuiltInCategory { OST_Rooms }
    public enum BuiltInParameter { INVALID, RBS_DUCT_PRESSURE_DROP, VIEWER_SHEET_NUMBER, ALL_MODEL_MARK, ALL_MODEL_TYPE_MARK, ALL_MODEL_TYPE_NAME,
        SYMBOL_NAME_PARAM, ALL_MODEL_FAMILY_NAME, SYMBOL_FAMILY_NAME_PARAM, FAMILY_LEVEL_PARAM, SCHEDULE_LEVEL_PARAM, LEVEL_PARAM,
        INSTANCE_REFERENCE_LEVEL_PARAM, RBS_START_LEVEL_PARAM }
    // Nothing here is measured, so no units are judged (COPY_PARAMETER_VALUE version 5).
    public class ForgeTypeId { public string TypeId = ""; }
    public static class UnitUtils { public static IList<ForgeTypeId> GetValidUnits(ForgeTypeId spec) { return new List<ForgeTypeId>(); } }
    public class Definition { public string Name = ""; public ForgeTypeId GetDataType() { return new ForgeTypeId(); } }
    public class InternalDefinition : Definition { public BuiltInParameter BuiltInParameter; public bool VariesAcrossGroups; }

    // Tag says which of the element's parameters it is, whatever it holds by now.
    public class Parameter
    {
        public Element Element; public ElementId Id; public Definition Definition; public StorageType StorageType;
        public bool IsReadOnly, IsShared; public Guid GUID; public string Tag, Text; public double Number;
        public bool HasValue { get { return StorageType == StorageType.Double || Text != null; } }
        public string AsString() { return StorageType == StorageType.String ? Text : null; }
        public string AsValueString() { return StorageType == StorageType.Double ? Tag : null; }
        public double AsDouble() { return Number; }
        public int AsInteger() { return 0; }
        public ElementId AsElementId() { return ElementId.InvalidElementId; }
        public bool Set(string value) { Text = value; return true; }
        public bool Set(double value) { Number = value; return true; }
        public bool Set(int value) { return false; }
        public bool Set(ElementId value) { return false; }
    }
    public class Category { public ElementId Id; public string Name; }

    // Given: what Revit hands back for a name, in its order. Shown: what Properties shows.
    public class Element
    {
        public Document Document; public ElementId Id, LevelId = ElementId.InvalidElementId, GroupId = ElementId.InvalidElementId;
        public string Name { get; set; } = ""; public string UniqueId = "u"; public Category Category;
        public List<Parameter> Given = new List<Parameter>(), Shown = new List<Parameter>();
        public ElementId GetTypeId() { return ElementId.InvalidElementId; }
        public IList<Parameter> GetParameters(string name) { return Given.Where(p => p.Definition.Name == name).ToList(); }
        public IList<Parameter> GetOrderedParameters() { return Shown; }
        public IEnumerable Parameters { get { return Given.Distinct().ToList(); } }
        public Parameter LookupParameter(string name) { return GetParameters(name).FirstOrDefault(); }
        public Parameter get_Parameter(Guid guid) { return Given.FirstOrDefault(p => p.IsShared && p.GUID == guid); }
        public Parameter get_Parameter(BuiltInParameter which) { return Given.FirstOrDefault(p => ((InternalDefinition)p.Definition).BuiltInParameter == which); }
    }
    public class ElementType : Element { public string FamilyName = ""; }
    public class FamilySymbol : ElementType { public Element Family = new Element(); }
    public class FamilyInstance : Element { public FamilySymbol Symbol; }
    public class Level : Element { }
    public class View : Element
    {
        public string ViewType = "FloorPlan";
        public bool AreGraphicsOverridesAllowed() { return true; }
        public OverrideGraphicSettings GetElementOverrides(ElementId id) { return new OverrideGraphicSettings(); }
        public void SetElementOverrides(ElementId id, OverrideGraphicSettings settings) { }
    }
    public class RevitLinkInstance : Element { public Document GetLinkDocument() { return null; } }
    public class BindingMap { public bool Contains(Definition one) { return false; } }
    public class Document
    {
        public string Title = "Test"; public BindingMap ParameterBindings = new BindingMap();
        public List<Element> Model = new List<Element>();
        public Element GetElement(ElementId id) { return Model.FirstOrDefault(e => e.Id == id); }
    }
    public class SubTransaction : IDisposable
    {
        public SubTransaction(Document doc) { }
        public void Start() { } public void Commit() { } public void RollBack() { } public void Dispose() { }
        public bool HasStarted() { return true; } public bool HasEnded() { return true; }
    }
    public class ElementMulticategoryFilter { public ElementMulticategoryFilter(ICollection<BuiltInCategory> which) { } }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private IEnumerable<Element> _from;
        public FilteredElementCollector(Document doc) { _from = doc.Model.ToList(); }
        public FilteredElementCollector(Document doc, ElementId view) { _from = doc.Model.ToList(); }
        public FilteredElementCollector OfClass(Type type) { _from = _from.Where(type.IsInstanceOfType); return this; }
        public FilteredElementCollector OfCategoryId(ElementId id) { _from = _from.Where(e => e.Category != null && e.Category.Id == id); return this; }
        public FilteredElementCollector WhereElementIsElementType() { _from = _from.Where(e => e is ElementType); return this; }
        public FilteredElementCollector WhereElementIsNotElementType() { _from = _from.Where(e => !(e is ElementType)); return this; }
        public FilteredElementCollector WherePasses(ElementMulticategoryFilter which) { return this; }
        public int GetElementCount() { return _from.Count(); }
        public IEnumerator<Element> GetEnumerator() { return _from.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }

    public class Color { public byte Red, Green, Blue; public Color(byte r, byte g, byte b) { Red = r; Green = g; Blue = b; } }
    public class FillPattern { public bool IsSolidFill = true; }
    public class FillPatternElement : Element { public FillPattern GetFillPattern() { return new FillPattern(); } }
    public class OverrideGraphicSettings
    {
        public void SetProjectionLineColor(Color c) { } public void SetCutLineColor(Color c) { }
        public void SetSurfaceForegroundPatternId(ElementId id) { } public void SetSurfaceForegroundPatternColor(Color c) { }
        public void SetSurfaceForegroundPatternVisible(bool on) { } public void SetCutForegroundPatternId(ElementId id) { }
        public void SetCutForegroundPatternColor(Color c) { } public void SetCutForegroundPatternVisible(bool on) { }
    }
    public class InsulationLiningBase : Element
    {
        public ElementId HostElementId = ElementId.InvalidElementId;
        public static ICollection<ElementId> GetInsulationIds(Document doc, ElementId id) { return new List<ElementId>(); }
        public static ICollection<ElementId> GetLiningIds(Document doc, ElementId id) { return new List<ElementId>(); }
    }
    public class TextRange { public TextRange(int start, int length) { } }
    public enum FormatStatus { None, All, Mixed }
    public class FormattedText
    {
        public string GetPlainText() { return ""; } public string GetListType(TextRange r) { return "None"; }
        public int GetIndentLevel(TextRange r) { return 0; } public int GetListStartNumber(TextRange r) { return 0; }
        public FormatStatus GetBoldStatus(TextRange r) { return FormatStatus.None; }
        public FormatStatus GetItalicStatus(TextRange r) { return FormatStatus.None; }
        public FormatStatus GetUnderlineStatus(TextRange r) { return FormatStatus.None; }
    }
    public class TextNote : Element { public string Text = ""; public FormattedText GetFormattedText() { return new FormattedText(); } }
}
"""

HARNESS = r"""
namespace HeronNames
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Text.Json;
    using HeronNames.Stand;

    public static class Cards
    {
        static string Say(IEnumerable<string> all) { return string.Join(" // ", all.ToArray()); }
        // The parameters whose words are not what they began with.
        static string Wrote(IEnumerable<Element> all)
        { return string.Join(",", all.SelectMany(e => e.Given).Distinct().Where(p => p.StorageType == StorageType.String && p.Tag != "TARGET" && p.Text != p.Tag).Select(p => p.Tag).ToArray()); }
        static object[] Got(string got, int twice, string words) { return new object[] { got ?? "", twice, words ?? "" }; }

        public static object[] Read(Document doc, IList<Element> elements, string parameterName)
        {
#line 1 "read-element-parameters/fragment.cs"
//%read-element-parameters%
#line default
            return Got(Say(values.Values), ambiguous.Count, findings);
        }
        public static object[] Table(Document doc, IList<Element> elements, string parameterNames)
        {
            var maxRows = 100; var compact = false;
#line 1 "read-element-table/fragment.cs"
//%read-element-table%
#line default
            var doubled = findings.Any(said => said.Contains("TWO OR MORE"));
            return Got(doubled && tableJson.Contains("\"editable\": false") ? "" : tableJson, doubled ? 1 : 0, tableJson + Say(findings));
        }
        public static object[] Export(Document doc, IList<Element> elements, IList<string> parameterNames, string csvPath)
        {
#line 1 "export-parameters-to-csv/fragment.cs"
//%export-parameters-to-csv%
#line default
            return Got(File.Exists(csvPath) ? Say(File.ReadAllLines(csvPath).Skip(1).Select(line => line.Substring(line.IndexOf(',') + 1))) : "", ambiguous.Count, Say(findings));
        }
        public static object[] Copy(Document doc, IList<Element> elements, string fromName, string toName)
        {
#line 1 "copy-parameter-value/fragment.cs"
//%copy-parameter-value%
#line default
            return Got(Say(elements.Select(e => e.LookupParameter(toName).Text ?? "")), ambiguous.Count, refused + Say(findings));
        }
        public static object[] Select(Document doc, string parameterName, string matchText)
        {
            var matchMode = "equals"; var includeTypeParameters = false; IList<BuiltInCategory> categories = new List<BuiltInCategory>();
            var includeLinks = false; var exactMatch = false; double compareValue = double.NaN, compareValueMax = double.NaN, tolerance = 0;
#line 1 "select-by-parameter-value/fragment.cs"
//%select-by-parameter-value%
#line default
            return Got(elements.Count > 0 ? matchText : "", ambiguous, refused + Say(findings));
        }
        public static object[] Colour(Document doc, View view, IList<Element> elements, string parameterName)
        {
            var colourBand = "vivid";
#line 1 "color-by-parameter/fragment.cs"
//%color-by-parameter%
#line default
            return Got(Say(legend), ambiguous.Count, refused + Say(refusedWhy));
        }
        public static object[] Compare(Document doc, IList<Element> elements, string parameterName)
        {
#line 1 "compare-elements/fragment.cs"
//%compare-elements%
#line default
            return Got(differing.ContainsKey(parameterName) ? Say(differing[parameterName]) : "", ambiguous.Count, Say(findings));
        }
        public static object[] Duplicates(Document doc, IList<Element> elements, string parameterName)
        {
#line 1 "find-duplicate-values/fragment.cs"
//%find-duplicate-values%
#line default
            return Got(duplicated.Count > 0 ? Say(findings) : "", ambiguous.Count, Say(findings));
        }
        public static object[] Number(Document doc, IList<Element> elements, string parameterName, string prefix, int startAt, ICollection<string> existingValues, int width)
        {
#line 1 "renumber-sequential/fragment.cs"
//%renumber-sequential%
#line default
            return Got(Wrote(elements), ambiguous.Count, Say(findings) + Say(heldElsewhere)).Concat(new object[] { //%no%, Say(collisions), renumbered }).ToArray();
        }

        // THE PART OF A CARD THAT FINDS THE PARAMETER, cut out between two of its own lines.
        public static object[] Models(Document doc, Element element, string parameterName)
        {
            const string SharedName = "(shared)"; var sharedNames = new List<string>(); var waysToName = new List<string>();
//%cut:compare-models%
            var value = valueOf(element, parameterName);
            return Got(value == SharedName ? "" : value, sharedNames.Count, Say(waysToName));
        }
        public static object[] Clashes(Document doc, Element element, string parameterWord)
        {
            Func<Parameter, bool> isLength = p => true;
//%cut:find-clashes%
            var value = parameterOf(element);
            return Got(value.Item2 != null ? "" : value.Item1 == 1 ? "ONE" : value.Item1 == 2 ? "TWO" : "HIDDEN",
                (value.Item2 ?? "").StartsWith("NOT READ") ? 1 : 0, value.Item2);
        }
        public static object[] Location(Document doc, Element element, string target)
        {
            var waysToName = new Dictionary<string, List<string>>();
//%cut:assign-location-data%
            var ended = fill(element, target, "Room 7");
            return Got(Wrote(new[] { element }), ended == 1 ? 1 : 0, Say(waysToName.Values.SelectMany(w => w)));
        }
        public static object[] Heat(Document doc, Element given, string wantedParameter)
        {
            var why = new Dictionary<ElementId, string>(); var missing = 0; string got = null;
            foreach (var element in new[] { given })
            {
//%cut:show-analysis-heatmap%
                got = found[0].Tag;
            }
            var said = why.Count > 0 ? why.Values.First() : "";
            return Got(got, said.StartsWith("NOT READ") ? 1 : 0, said);
        }
        public static object[] Standards(Document doc, Element given, string parameterName)
        {
            var notRead = 0; var totalNotRead = 0; var shown = 0; var maxRows = 5; var findings = new List<string>(); string got = null;
            foreach (var element in new[] { given })
            {
//%cut:check-model-standards%
                got = parameter == null ? null : parameter.Tag;
            }
            return Got(got, notRead, Say(findings));
        }
        public static object[] Edit(Document doc, Element given, string field)
        {
            var ambiguous = new List<ElementId>(); Parameter kept = null; var ways = "";
            foreach (var element in new[] { given })
            {
                ElementId heldType = null; Parameter parameter = null;
//%cut:edit-text-values%
                kept = parameter;
            }
            return Got(kept == null ? null : kept.Tag, ambiguous.Count, ways);
        }
    }

    public static class Program
    {
        static readonly Category Ducts = new Category { Id = new ElementId(-10), Name = "Ducts" };
        static readonly Guid Shared = new Guid("11111111-2222-3333-4444-555555555555");
        static readonly Guid SharedSize = new Guid("66666666-2222-3333-4444-555555555555");

        static Parameter One(Element on, string name, string tag, StorageType kind, long id, BuiltInParameter built)
        {
            return new Parameter { Element = on, Id = new ElementId(id), StorageType = kind, Tag = tag, Text = kind == StorageType.String ? tag : null,
                Number = tag.StartsWith("ONE") ? 1 : tag == "TWO" ? 2 : 3, IsShared = tag.StartsWith("ONE") && built == BuiltInParameter.INVALID,
                GUID = name == "Size" ? SharedSize : Shared, Definition = new InternalDefinition { Name = name, BuiltInParameter = built } };
        }
        // "same", "hidden", "both", "only" - see the four kinds above. A hidden one comes first, so the first match is the wrong one.
        static Element Made(Document doc, long id, string kind, string one)
        {
            var made = new Element { Id = new ElementId(id), Document = doc, Name = "duct " + id, Category = Ducts, UniqueId = "u" + id };
            doc.Model.Add(made);
            foreach (var pair in new[] { Tuple.Create("Twin", StorageType.String, 500L), Tuple.Create("Size", StorageType.Double, 600L) })
            {
                var shown = One(made, pair.Item1, one, pair.Item2, pair.Item3, BuiltInParameter.INVALID);
                var second = One(made, pair.Item1, "TWO", pair.Item2, pair.Item3 + 1, BuiltInParameter.RBS_DUCT_PRESSURE_DROP);
                var hidden = One(made, pair.Item1, one.EndsWith(" B") ? "HIDDEN B" : "HIDDEN", pair.Item2, pair.Item3 + 2, BuiltInParameter.VIEWER_SHEET_NUMBER);
                // The very same parameter - one id - in two objects.
                if (kind == "same") { made.Given.Add(shown); made.Given.Add(One(made, pair.Item1, one, pair.Item2, pair.Item3, BuiltInParameter.INVALID)); made.Shown.Add(shown); }
                if (kind == "hidden") { made.Given.Add(hidden); made.Given.Add(shown); made.Shown.Add(shown); }
                if (kind == "both") { made.Given.Add(shown); made.Given.Add(second); made.Shown.Add(shown); made.Shown.Add(second); }
                if (kind == "only") made.Given.Add(hidden);
                // Two shown. "alike": both Revit's own, one word. "apart": both Revit's own, two words. "mixed": one word, one of them not Revit's.
                if (kind == "alike" || kind == "apart" || kind == "mixed")
                {
                    var first = One(made, pair.Item1, one, pair.Item2, pair.Item3 + 3, kind == "mixed" ? BuiltInParameter.INVALID : BuiltInParameter.VIEWER_SHEET_NUMBER);
                    var other = One(made, pair.Item1, kind == "apart" ? "TWO" : one, pair.Item2, pair.Item3 + 1, BuiltInParameter.RBS_DUCT_PRESSURE_DROP);
                    made.Given.Add(first); made.Given.Add(other); made.Shown.Add(first); made.Shown.Add(other);
                }
            }
            var target = One(made, "Target", "TARGET", StorageType.String, 700, BuiltInParameter.INVALID); target.IsShared = false; target.Text = null;
            made.Given.Add(target); made.Shown.Add(target);
            return made;
        }

        static object[] Ask(string card, string kind, string name, string wanted, string folder)
        {
            var doc = new Document();
            var a = Made(doc, 1, kind, "ONE"); var b = Made(doc, 2, kind, card == "find-duplicate-values" ? "ONE" : "ONE B");
            var both = new List<Element> { a, b }; var alone = new List<Element> { a };
            var size = name.Replace("Twin", "Size").Replace(Shared.ToString(), SharedSize.ToString());
            switch (card)
            {
                case "read-element-parameters": return Cards.Read(doc, alone, name);
                case "read-element-table": return Cards.Table(doc, alone, name);
                case "export-parameters-to-csv": return Cards.Export(doc, alone, new List<string> { name }, Path.Combine(folder, Guid.NewGuid() + ".csv"));
                case "copy-parameter-value": return Cards.Copy(doc, alone, name, "Target");
                case "select-by-parameter-value": doc.Model.Remove(b); return Cards.Select(doc, name, wanted);
                case "color-by-parameter": return Cards.Colour(doc, new View { Id = new ElementId(9), Name = "Plan" }, alone, name);
                case "compare-elements": return Cards.Compare(doc, both, name);
                case "find-duplicate-values": return Cards.Duplicates(doc, both, name);
                case "renumber-sequential": return Cards.Number(doc, alone, name, "N-", 1, new List<string>(), 0);
                case "compare-models": return Cards.Models(doc, a, name);
                case "find-clashes": return Cards.Clashes(doc, a, size);
                case "assign-location-data": return Cards.Location(doc, a, name);
                case "show-analysis-heatmap": return Cards.Heat(doc, a, size);
                case "check-model-standards": return Cards.Standards(doc, a, name);
                default: return Cards.Edit(doc, a, name);
            }
        }

        // Five rooms to number, and others that have the numbers named.
        static object[] Rooms(string others, string given, string text, int startAt)
        {
            var doc = new Document(); var rooms = new Category { Id = new ElementId(-20), Name = "Rooms" };
            Func<long, string, Element> room = (id, number) =>
            {
                var made = new Element { Id = new ElementId(id), Document = doc, Name = "Room " + id, Category = rooms };
                var holds = One(made, "Number", number, StorageType.String, 500, BuiltInParameter.INVALID);
                made.Given.Add(holds); made.Shown.Add(holds); doc.Model.Add(made); return made;
            };
            var five = Enumerable.Range(1, 5).Select(n => room(n, "old " + n)).ToList();
            var at = 40L;
            foreach (var number in others.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) room(at++, number);
            var taken = given == "left out" ? new List<string> { "read from the model" }
                : given.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).ToList();
            return Cards.Number(doc, five, text, "G-", startAt, taken, 2);
        }

        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    object[] said;
                    try
                    {
                        said = one[0].GetString() == "rooms" ? Rooms(one[1].GetString(), one[2].GetString(), one[3].GetString(), one[4].GetInt32())
                            : Ask(one[0].GetString(), one[1].GetString(), one[2].GetString(), one[3].GetString(), args[1]);
                    }
                    catch (Exception failure) { said = new object[] { "THREW", -1, failure.ToString() }; }
                    Console.WriteLine(JsonSerializer.Serialize(said));
                }
            return 0;
        }
    }
}
"""

WHOLE = ("read-element-parameters", "read-element-table", "export-parameters-to-csv", "copy-parameter-value",
         "select-by-parameter-value", "color-by-parameter", "compare-elements", "find-duplicate-values",
         "renumber-sequential")
# Each part begins at the first of these words and ends before the second - the same
# two in the code before the block and in the code with it.
CUT = {
    "compare-models": ("Func<Element, string, string> valueOf = ", "\n};\n", True),
    "find-clashes": ("Func<Element, Tuple<double, string>> parameterOf = ", "\n};\n", True),
    "assign-location-data": ("Func<Element, string, string, int> fill = ", "\n};\n", True),
    "show-analysis-heatmap": ("Element type = null;\n                try { type = doc.GetElement", "var parameter = found[0];", False),
    "check-model-standards": ("var type = doc.GetElement(element.GetTypeId()) as ElementType;\n                var ",
                              "if (parameter == null)\n", False),
    "edit-text-values": ("// A FIELD NAME TWO PARAMETERS SHARE IS NOT EDITED", "// A TYPE HANDED IN ITSELF", False),
}
BRACED, BY_GUID = "Twin {RBS_DUCT_PRESSURE_DROP}", "Twin {11111111-2222-3333-4444-555555555555}"


def cut(card):
    code = raw(card)
    first, last, whole = CUT[card]
    start = code.index(first)
    end = code.index(last, start)
    part = code[start:end + len(last)] if whole else code[start:end]
    before = (block_of(code) or "") + "\n" + (twins_of(code) or "")
    if card == "edit-text-values" and block_of(code):
        # Version 14's own list of the ways, which stands between the block and the loop.
        after = code.index(END)
        before += "\n" + code[code.index("var waysToName", after):code.index("var changed = ", after)]
        part = part.replace("noteWays(onElement);", "noteWays(onElement); ways = string.Join(\" or \", waysToName);")
    return before + "\n" + part


def the_cases():
    asked = []
    for card in CARDS:
        for kind, wanted in (("same", "ONE"), ("hidden", "ONE"), ("only", "HIDDEN"), ("both", "ONE"),
                             ("alike", "ONE"), ("apart", "ONE"), ("mixed", "ONE")):
            asked.append([card, kind, "Twin", wanted])
        if card != "compare-elements":                     # it takes no name
            asked.append([card, "both", BRACED, "TWO"])
            asked.append([card, "both", BY_GUID, "ONE"])
    return asked


ROOMS = [["rooms", "G-02", "left out", "Number", 1], ["rooms", "G-02", "G-02", "Number", 1], ["rooms", "G-02", "", "Number", 1],
         ["rooms", "G-02,G-05,G-08", "left out", "Number", 1], ["rooms", "", "G-04", "Number", 1], ["rooms", "", "left out", "Number", 1],
         ["rooms", "G-02", "left out", "Number", 3], ["rooms", "", "left out", "Nomber", 1]]


def run(tfm, work):
    program = STAND_INS + HARNESS
    for card in WHOLE:
        program = program.replace("//%" + card + "%", raw(card))
    for card in CUT:
        program = program.replace("//%cut:" + card + "%", cut(card))
    # Before version 7 `refused` was a list of ids, and no sentence.
    program = program.replace("//%no%", 'refused ?? ""' if "string refused = null;" in raw("renumber-sequential") else '""')
    with io.open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as handle:
        handle.write(program)
    with io.open(os.path.join(work, "HeronDelete.csproj"), "w", encoding="utf-8") as handle:
        handle.write(RUNNER.PROJECT % tfm)
    with io.open(os.path.join(work, "cases.json"), "w", encoding="utf-8") as handle:
        json.dump(the_cases() + ROOMS, handle)
    out = os.path.join(work, "out")
    built = subprocess.run(["dotnet", "build", "-c", "Release", "-o", out, work], stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    if built.returncode != 0:
        said = built.stdout.decode("utf-8", "replace")
        print("\n".join(sorted(set("    " + line for line in said.splitlines() if "error" in line))[:40]))
        if not RUNNER.against_the_code(said):
            raise RUNNER.CouldNotBuild()
        return None
    ran = subprocess.run(["dotnet", os.path.join(out, "HeronDelete.dll"), os.path.join(work, "cases.json"), work],
                         stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    if ran.returncode != 0:
        print(ran.stdout.decode("utf-8", "replace")[-3000:])
        return None
    return [json.loads(line) for line in ran.stdout.decode("utf-8", "replace").splitlines() if line.startswith("[")]


KINDS = {"same": "the same parameter given twice is one", "hidden": "one of two is shown, and that one is taken",
         "only": "the only one, not shown, is taken",
         "alike": "two of Revit's own that read the same are one value (D-164)"}
REFUSED = {"alike": "two of Revit's own that read the same are still refused here",
           "apart": "two of Revit's own that differ are refused",
           "mixed": "one of Revit's own beside one that is not is refused, though both read the same"}


def the_names(answers):
    print("2. The cards' own C#, over the four kinds of element")
    for (card, kind, name, wanted), (got, twice, words) in zip(the_cases(), [a[:3] for a in answers]):
        what = "%s: " % card
        if kind in REFUSED and not (kind == "alike" and card in READS_TWINS):
            check(got == "" and twice > 0, what + REFUSED[kind] + (" - got %r" % got[:80] if got else ""))
        elif kind != "both":
            check(wanted in got and twice == 0 and ("HIDDEN" in got) == (wanted == "HIDDEN"),
                  what + KINDS[kind] + (" - got %r, %s twice, %r" % (got[:60], twice, words[:160]) if wanted not in got or twice else ""))
        elif name == "Twin":
            check(got == "" and twice > 0, what + "two shown - neither is taken" + (" - got %r" % got[:80] if got else ""))
            if card != "compare-elements":
                check("{RBS_DUCT_PRESSURE_DROP}" in words and re.search(r"\{[0-9a-f]{8}-", words), what + "and the answer says how each is named")
            if card in ("compare-elements", "read-element-parameters", "read-element-table", "export-parameters-to-csv"):
                check("the family's own" in words and "Revit's RBS_DUCT_PRESSURE_DROP" in words, what + "and whose each of them is")
            if card in ("read-element-parameters", "read-element-table", "export-parameters-to-csv"):
                check("ONE" in words and "TWO" in words.replace("TWO OR MORE", ""), what + "and what both hold")
        else:
            other = "TWO" if wanted == "ONE" else "ONE"
            seen = got.replace("TWO OR MORE", "")
            check(wanted in seen and other not in seen and twice == 0, what + "%s reaches that one alone%s"
                  % (name[5:18] + "...}", " - got %r, %r" % (got[:80], words[:120]) if wanted not in seen else ""))


def the_numbers(answers):
    print("3. A number that is taken is a no, in words")
    if any(len(answer) < 6 for answer in answers):
        check(False, "the numbering answered every case: %r" % answers)
        return
    left, given, none, more, not_held, clear, later, no_name = [
        dict(zip(("wrote", "twice", "findings", "refused", "clash", "count"), answer)) for answer in answers]
    for how, one in (("left out", left), ("G-02 given", given)):
        check(one["count"] == 0 and one["wrote"] == "" and one["clash"] == "G-02", "existingValues %s: nothing is written" % how)
        check("NOTHING WAS RENUMBERED" in one["refused"] and "G-02 by id 40 ('Room 40')" in one["refused"],
              "existingValues %s: the no names the number and the room that has it - %r" % (how, one["refused"]))
        check("free from startAt 3: G-03 to G-07" in one["refused"], "existingValues %s: and the first start that works" % how)
    check(none["count"] == 5 and none["refused"] == "" and "G-02" in none["findings"],
          "existingValues with nothing taken writes all five and names the room that had one, as before")
    check("startAt 9: G-09 to G-13" in more["refused"] and "2 of the 5" in more["refused"],
          "a gap too short for the run is passed over - %r" % more["refused"])
    check("G-04 (it is in existingValues)" in not_held["refused"] and "startAt 5: G-05 to G-09" in not_held["refused"],
          "a number only the modeller gave is said to be that - %r" % not_held["refused"])
    check(clear["count"] == 5 and clear["refused"] == "" and later["count"] == 5 and later["refused"] == "",
          "with nothing in the way, and from the start it named, all five are numbered")
    check(no_name["count"] == 0 and "Nomber" in no_name["refused"], "a name no room has is a no as well - %r" % no_name["refused"])


def main():
    print("One name in Properties is one parameter (rows 5b-3030 and 5b-3031)")
    the_copies()
    tfm = RUNNER._tfm()
    if tfm is None:
        if RUNNER.FAILURES:
            return 1
        print("\nCOULD NOT RUN part 2 and 3: no .NET SDK here. NOT a pass.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-names-")
    try:
        try:
            answers = run(tfm, work)
        except RUNNER.CouldNotBuild:
            print("\nCOULD NOT RUN: .NET could not build here. NOT a pass.")
            return 1 if RUNNER.FAILURES else RUNNER.COULD_NOT_RUN
        if check(answers is not None and len(answers) == len(the_cases()) + len(ROOMS), "the cards' C# builds and answers every case (%s)" % tfm):
            the_names(answers[:len(the_cases())])
            the_numbers(answers[len(the_cases()):])
    finally:
        shutil.rmtree(work, ignore_errors=True)
    print("\n%d FAILED" % len(RUNNER.FAILURES) if RUNNER.FAILURES else "\nPASS")
    return 1 if RUNNER.FAILURES else 0


if __name__ == "__main__":
    sys.exit(main())
