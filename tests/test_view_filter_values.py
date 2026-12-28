#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A view filter on a size, a number, a yes/no or a level catches what it says, and
a value that is not one is refused before a filter exists.

    python tests/test_view_filter_values.py

WHY THIS EXISTS
---------------
Rows 5b-2920 and 5b-2921. On Revit 2024 "Ducts, Width, 300" was KEPT and caught
none of the two ducts 300 wide: every rule was a text rule whatever the
parameter held. SET_VIEW_FILTER_CATEGORIES holds the same code, kept in step by
hand; the last check here is that the two copies are one text.

HOW, AND WHAT IT CANNOT SAY
---------------------------
As tests/test_schedule_filter_values.py: each whole fragment.cs is compiled
against small stand-in Revit classes, whose rules are EVALUATED, so a case says
which ducts a filter catches and not only what kind of rule it is. A text rule
catches nothing on a number, and goes by the name shown on what holds a type or a
level, as Revit 2024 did with a duct's System Type on 2026-12-28 (Group VQ, VQ11).
Whether Revit does so on every such parameter and release is not known, so Phase
Created stands here for one where it does not. The stand-in reads millimetres and feet and inches only, and is compiled as Revit 2022 and
later: the 2020 and 2021 lines are held by the compile gate alone. What a real
Revit holds is NEEDS-CHECKING Group VQ. Exits 3 when .NET is absent or cannot
build here, which is NOT a pass.
"""

import importlib.util
import io
import json
import os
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


def card(folder):
    with io.open(os.path.join(ROOT, "brain", "fragments", folder, "impl", "any", "fragment.cs"), encoding="utf-8") as fh:
        return fh.read()


STAND_INS = r"""
namespace Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text.RegularExpressions;

    public enum BuiltInParameter { INVALID = -1, ALL_MODEL_MARK = -10, RBS_CURVE_WIDTH_PARAM = -11, RBS_START_LEVEL_PARAM = -12,
        WALL_ROOM_BOUNDING = -13, FUNCTION_PARAM = -14, ELEM_PARTITION_PARAM = -15, PHASE_CREATED = -16, RBS_CURVE_HEIGHT_PARAM = -17,
        ELEM_TYPE_PARAM = -18, RBS_ROUGH_COUNT = -19, SEALED_PARAM = -20, VIS_GRAPHICS_FILTERS = -21 }
    public enum BuiltInCategory { INVALID = -1, OST_DuctCurves = -100, OST_PipeCurves = -101 }
    public enum StorageType { None, Integer, Double, String, ElementId }

    public class ElementId
    {
        private readonly long _v;
        public static readonly ElementId InvalidElementId = new ElementId(-1L);
        public ElementId(long v) { _v = v; }
        public ElementId(BuiltInParameter v) { _v = (long)v; }
        public ElementId(BuiltInCategory v) { _v = (long)v; }
        public override string ToString() { return _v.ToString(CultureInfo.InvariantCulture); }
        public override bool Equals(object o) { return o is ElementId && ((ElementId)o)._v == _v; }
        public override int GetHashCode() { return _v.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public class ForgeTypeId
    {
        public string TypeId = "";
        public bool Empty() { return TypeId == ""; }
        public static bool operator ==(ForgeTypeId a, ForgeTypeId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && !ReferenceEquals(b, null) && a.TypeId == b.TypeId); }
        public static bool operator !=(ForgeTypeId a, ForgeTypeId b) { return !(a == b); }
        public override bool Equals(object o) { return this == (o as ForgeTypeId); }
        public override int GetHashCode() { return TypeId.GetHashCode(); }
    }
    public static class SpecTypeId
    {
        static ForgeTypeId F(string s) { return new ForgeTypeId { TypeId = s }; }
        public static readonly ForgeTypeId Length = F("length");
        public static class Boolean { public static readonly ForgeTypeId YesNo = F("yesno"); }
        public static class String { public static readonly ForgeTypeId Text = F("text"), MultilineText = F("lines"), Url = F("url"); }
        public static class Int { public static readonly ForgeTypeId Integer = F("integer"), NumberOfPoles = F("poles"); }
    }
    public static class UnitUtils { public static bool IsMeasurableSpec(ForgeTypeId s) { return s == SpecTypeId.Length; } }
    public class FormatOptions
    {
        public bool UseDefault { get; set; }
        public bool SuppressTrailingZeros { get; set; }
        public double Accuracy = 1;
        public FormatOptions() { }
        public FormatOptions(FormatOptions o) { Accuracy = o.Accuracy; }
        public ForgeTypeId GetUnitTypeId() { return new ForgeTypeId { TypeId = "mm" }; }
    }
    public class FormatValueOptions { public FormatOptions F = new FormatOptions(); public void SetFormatOptions(FormatOptions f) { F = f; } }
    public class Units { public FormatOptions GetFormatOptions(ForgeTypeId s) { return new FormatOptions(); } }
    public static class LabelUtils
    {
        public static string GetLabelForUnit(ForgeTypeId u) { return "Millimeters"; }
        public static string GetLabelFor(BuiltInParameter p) { return Document.Labels[p]; }
    }
    public static class UnitFormatUtils
    {
        public static bool TryParse(Units u, ForgeTypeId s, string text, out double value)
        {
            var feet = Regex.Match(text, "^(\\d+)' ?-? ?(\\d+)\"$");
            if (feet.Success) { value = int.Parse(feet.Groups[1].Value) + int.Parse(feet.Groups[2].Value) / 12.0; return true; }
            var ok = double.TryParse(text.Replace("mm", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
            value /= 304.8;
            return ok;
        }
        public static string Format(Units u, ForgeTypeId s, double value, bool forEditing, FormatValueOptions o)
        {
            return Math.Round(Math.Round(value * 304.8 / o.F.Accuracy) * o.F.Accuracy, 6).ToString(CultureInfo.InvariantCulture) + " mm";
        }
    }

    public class Definition { public string Name; public ForgeTypeId Spec = new ForgeTypeId(); public ForgeTypeId GetDataType() { return Spec; } }
    public class Parameter
    {
        public object Value; public string Words; public Definition Definition = new Definition();
        public bool HasValue { get { return Value != null; } }
        public StorageType Kind;
        public StorageType StorageType { get { return Kind; } }
        public string AsValueString() { return Words; }
        public string AsString() { return (string)Value; }
        public ElementId AsElementId() { return (ElementId)Value; }
        public int AsInteger() { return (int)Value; }
        public double AsDouble() { return (double)Value; }
    }
    public class Category
    {
        public ElementId Id; public string Name;
        public static Category GetCategory(Document doc, BuiltInCategory c) { return GetCategory(doc, new ElementId(c)); }
        public static Category GetCategory(Document doc, ElementId c) { return doc.Settings.Categories.First(k => k.Id == c); }
    }
    public class Settings { public List<Category> Categories = new List<Category>(); }
    public class Element
    {
        public ElementId Id { get; set; }
        public virtual string Name { get; set; }
        public Category Category { get; set; }
        public ElementId TypeId = ElementId.InvalidElementId;
        public bool IsValidObject { get { return true; } }
        public Dictionary<ElementId, Parameter> Holds = new Dictionary<ElementId, Parameter>();
        public ElementId GetTypeId() { return TypeId; }
        public Parameter get_Parameter(BuiltInParameter p) { var id = new ElementId(p); return Holds.ContainsKey(id) ? Holds[id] : null; }
        public Parameter get_Parameter(Definition p) { return null; }
        public IList<Parameter> GetParameters(string name) { return new List<Parameter>(); }
    }
    public class ElementType : Element { public string FamilyName { get; set; } }
    public class MEPSystemType : ElementType { }
    public class MechanicalSystemType : MEPSystemType { }
    public class PipingSystemType : MEPSystemType { }
    public class Level : Element { public double Elevation; }
    public class Phase : Element { }
    public class Material : Element { }
    public class ParameterElement : Element { public Definition Own; public Definition GetDefinition() { return Own; } }

    public class Color { public byte Red, Green, Blue; public bool IsValid { get { return true; } } public Color(byte r, byte g, byte b) { Red = r; Green = g; Blue = b; } }
    public class OverrideGraphicSettings
    {
        public Color ProjectionLineColor { get; set; }
        public void SetProjectionLineColor(Color c) { ProjectionLineColor = c; }
        public void SetCutLineColor(Color c) { }
        public void SetSurfaceForegroundPatternColor(Color c) { }
        public void SetCutForegroundPatternColor(Color c) { }
    }
    public class View : Element
    {
        public bool IsTemplate { get; set; }
        public ElementId ViewTemplateId = ElementId.InvalidElementId;
        public ICollection<ElementId> GetNonControlledTemplateParameterIds() { return new List<ElementId>(); }
        public void AddFilter(ElementId id) { }
        public void SetFilterOverrides(ElementId id, OverrideGraphicSettings s) { }
        public OverrideGraphicSettings GetFilterOverrides(ElementId id) { return new OverrideGraphicSettings(); }
        public ICollection<ElementId> GetFilters() { return new List<ElementId>(); }
    }

    // The schedule made for one question and rolled back.
    public class SchedulableField { public ElementId ParameterId; }
    public class ScheduleField { public ForgeTypeId Spec; public ForgeTypeId GetSpecTypeId() { return Spec; } }
    public class ScheduleDefinition
    {
        public IList<SchedulableField> GetSchedulableFields() { return new List<SchedulableField> { new SchedulableField { ParameterId = new ElementId(BuiltInParameter.RBS_CURVE_HEIGHT_PARAM) } }; }
        public ScheduleField AddField(SchedulableField f) { return new ScheduleField { Spec = SpecTypeId.Length }; }
    }
    public class ViewSchedule : View
    {
        public ScheduleDefinition Definition = new ScheduleDefinition();
        public static ViewSchedule CreateSchedule(Document doc, ElementId category)
        { var made = new ViewSchedule { Id = new ElementId(900), Name = "Trial" }; doc.Model.Add(made); return made; }
    }
    public class SubTransaction : IDisposable
    {
        private readonly Document _doc; private List<Element> _was;
        public SubTransaction(Document doc) { _doc = doc; }
        public void Start() { _was = _doc.Model.ToList(); }
        public void RollBack() { _doc.Model = _was; }
        public void Dispose() { }
    }

    public abstract class FilterRule { public ElementId P; public ElementId GetRuleParameter() { return P; } public abstract bool Passes(Element e);
        protected Parameter On(Element e, StorageType kind) { Parameter p; return e.Holds.TryGetValue(P, out p) && p.Kind == kind && p.HasValue ? p : null; } }
    public class FilterInverseRule : FilterRule { public FilterRule Inner; public FilterRule GetInnerRule() { return Inner; } public override bool Passes(Element e) { return !Inner.Passes(e); } }
    public class HasNoValueFilterRule : FilterRule { public override bool Passes(Element e) { return e.Holds.ContainsKey(P) && !e.Holds[P].HasValue; } }
    public class HasValueFilterRule : FilterRule { public override bool Passes(Element e) { return e.Holds.ContainsKey(P) && e.Holds[P].HasValue; } }
    public abstract class FilterStringRuleEvaluator { public abstract bool Is(string held, string rule); }
    public class FilterStringEquals : FilterStringRuleEvaluator { public override bool Is(string h, string r) { return string.Equals(h, r, StringComparison.OrdinalIgnoreCase); } }
    public class FilterStringContains : FilterStringRuleEvaluator { public override bool Is(string h, string r) { return h.IndexOf(r, StringComparison.OrdinalIgnoreCase) >= 0; } }
    public class FilterStringBeginsWith : FilterStringRuleEvaluator { public override bool Is(string h, string r) { return h.StartsWith(r, StringComparison.OrdinalIgnoreCase); } }
    public class FilterStringEndsWith : FilterStringRuleEvaluator { public override bool Is(string h, string r) { return h.EndsWith(r, StringComparison.OrdinalIgnoreCase); } }
    public class FilterStringGreater : FilterStringRuleEvaluator { public override bool Is(string h, string r) { return string.Compare(h, r, StringComparison.OrdinalIgnoreCase) > 0; } }
    public class FilterStringGreaterOrEqual : FilterStringRuleEvaluator { public override bool Is(string h, string r) { return string.Compare(h, r, StringComparison.OrdinalIgnoreCase) >= 0; } }
    public class FilterStringLess : FilterStringRuleEvaluator { public override bool Is(string h, string r) { return string.Compare(h, r, StringComparison.OrdinalIgnoreCase) < 0; } }
    public class FilterStringLessOrEqual : FilterStringRuleEvaluator { public override bool Is(string h, string r) { return string.Compare(h, r, StringComparison.OrdinalIgnoreCase) <= 0; } }
    // A TEXT RULE CATCHES NOTHING ON A NUMBER, as Revit 2024 showed on Width, and goes by the name
    // shown on an element, as it showed on System Type. On Phase Created it finds nothing here.
    public class FilterStringRule : FilterRule
    {
        public string RuleString { get; set; } public FilterStringRuleEvaluator E;
        public FilterStringRuleEvaluator GetEvaluator() { return E; }
        public override bool Passes(Element e) {
            var p = On(e, StorageType.String); if (p != null) return E.Is(p.AsString(), RuleString);
            p = P == new ElementId(BuiltInParameter.PHASE_CREATED) ? null : On(e, StorageType.ElementId);
            return p != null && E.Is(p.AsValueString(), RuleString);
        }
    }
    public abstract class FilterNumericRuleEvaluator { public abstract bool Is(double apart, double near); }
    public class FilterNumericEquals : FilterNumericRuleEvaluator { public override bool Is(double d, double n) { return Math.Abs(d) <= n; } }
    public class FilterNumericGreater : FilterNumericRuleEvaluator { public override bool Is(double d, double n) { return d > n; } }
    public class FilterNumericGreaterOrEqual : FilterNumericRuleEvaluator { public override bool Is(double d, double n) { return d >= -n; } }
    public class FilterNumericLess : FilterNumericRuleEvaluator { public override bool Is(double d, double n) { return d < -n; } }
    public class FilterNumericLessOrEqual : FilterNumericRuleEvaluator { public override bool Is(double d, double n) { return d <= n; } }
    public abstract class FilterNumericValueRule : FilterRule { public FilterNumericRuleEvaluator E; public FilterNumericRuleEvaluator GetEvaluator() { return E; } }
    public class FilterDoubleRule : FilterNumericValueRule
    {
        public double RuleValue { get; set; } public double Epsilon { get; set; }
        public override bool Passes(Element e) { var p = On(e, StorageType.Double); return p != null && E.Is(p.AsDouble() - RuleValue, Epsilon); }
    }
    public class FilterIntegerRule : FilterNumericValueRule
    {
        public int RuleValue { get; set; }
        public override bool Passes(Element e) { var p = On(e, StorageType.Integer); return p != null && E.Is(p.AsInteger() - RuleValue, 0); }
    }
    public class FilterElementIdRule : FilterNumericValueRule
    {
        public ElementId RuleValue { get; set; }
        public static Document Doc;
        static double Rank(ElementId id) { var level = Doc.GetElement(id) as Level; return level == null ? long.Parse(id.ToString()) : level.Elevation; }
        public override bool Passes(Element e) { var p = On(e, StorageType.ElementId); return p != null && E.Is(Rank(p.AsElementId()) - Rank(RuleValue), 0); }
    }
    public static class ParameterFilterRuleFactory
    {
        static FilterRule S(ElementId p, string v, FilterStringRuleEvaluator e) { return new FilterStringRule { P = p, RuleString = v, E = e }; }
        static FilterRule N(ElementId p, double v, double n, FilterNumericRuleEvaluator e) { return new FilterDoubleRule { P = p, RuleValue = v, Epsilon = n, E = e }; }
        static FilterRule N(ElementId p, int v, FilterNumericRuleEvaluator e) { return new FilterIntegerRule { P = p, RuleValue = v, E = e }; }
        static FilterRule N(ElementId p, ElementId v, FilterNumericRuleEvaluator e) { return new FilterElementIdRule { P = p, RuleValue = v, E = e }; }
        static FilterRule Not(FilterRule r) { return new FilterInverseRule { P = r.P, Inner = r }; }
        public static FilterRule CreateHasNoValueParameterRule(ElementId p) { return new HasNoValueFilterRule { P = p }; }
        public static FilterRule CreateHasValueParameterRule(ElementId p) { return new HasValueFilterRule { P = p }; }
        // Both spellings of a text rule, as 2023 to 2025 have them.
        public static FilterRule CreateContainsRule(ElementId p, string v) { return S(p, v, new FilterStringContains()); }
        public static FilterRule CreateContainsRule(ElementId p, string v, bool c) { return CreateContainsRule(p, v); }
        public static FilterRule CreateNotContainsRule(ElementId p, string v) { return Not(CreateContainsRule(p, v)); }
        public static FilterRule CreateBeginsWithRule(ElementId p, string v) { return S(p, v, new FilterStringBeginsWith()); }
        public static FilterRule CreateNotBeginsWithRule(ElementId p, string v) { return Not(CreateBeginsWithRule(p, v)); }
        public static FilterRule CreateEndsWithRule(ElementId p, string v) { return S(p, v, new FilterStringEndsWith()); }
        public static FilterRule CreateNotEndsWithRule(ElementId p, string v) { return Not(CreateEndsWithRule(p, v)); }
        public static FilterRule CreateEqualsRule(ElementId p, string v) { return S(p, v, new FilterStringEquals()); }
        public static FilterRule CreateEqualsRule(ElementId p, string v, bool c) { return CreateEqualsRule(p, v); }
        public static FilterRule CreateNotEqualsRule(ElementId p, string v) { return Not(CreateEqualsRule(p, v)); }
        public static FilterRule CreateGreaterRule(ElementId p, string v) { return S(p, v, new FilterStringGreater()); }
        public static FilterRule CreateGreaterOrEqualRule(ElementId p, string v) { return S(p, v, new FilterStringGreaterOrEqual()); }
        public static FilterRule CreateLessRule(ElementId p, string v) { return S(p, v, new FilterStringLess()); }
        public static FilterRule CreateLessOrEqualRule(ElementId p, string v) { return S(p, v, new FilterStringLessOrEqual()); }
        public static FilterRule CreateEqualsRule(ElementId p, double v, double n) { return N(p, v, n, new FilterNumericEquals()); }
        public static FilterRule CreateNotEqualsRule(ElementId p, double v, double n) { return Not(CreateEqualsRule(p, v, n)); }
        public static FilterRule CreateGreaterRule(ElementId p, double v, double n) { return N(p, v, n, new FilterNumericGreater()); }
        public static FilterRule CreateGreaterOrEqualRule(ElementId p, double v, double n) { return N(p, v, n, new FilterNumericGreaterOrEqual()); }
        public static FilterRule CreateLessRule(ElementId p, double v, double n) { return N(p, v, n, new FilterNumericLess()); }
        public static FilterRule CreateLessOrEqualRule(ElementId p, double v, double n) { return N(p, v, n, new FilterNumericLessOrEqual()); }
        public static FilterRule CreateEqualsRule(ElementId p, int v) { return N(p, v, new FilterNumericEquals()); }
        public static FilterRule CreateNotEqualsRule(ElementId p, int v) { return Not(CreateEqualsRule(p, v)); }
        public static FilterRule CreateGreaterRule(ElementId p, int v) { return N(p, v, new FilterNumericGreater()); }
        public static FilterRule CreateGreaterOrEqualRule(ElementId p, int v) { return N(p, v, new FilterNumericGreaterOrEqual()); }
        public static FilterRule CreateLessRule(ElementId p, int v) { return N(p, v, new FilterNumericLess()); }
        public static FilterRule CreateLessOrEqualRule(ElementId p, int v) { return N(p, v, new FilterNumericLessOrEqual()); }
        public static FilterRule CreateEqualsRule(ElementId p, ElementId v) { return N(p, v, new FilterNumericEquals()); }
        public static FilterRule CreateNotEqualsRule(ElementId p, ElementId v) { return Not(CreateEqualsRule(p, v)); }
        public static FilterRule CreateGreaterRule(ElementId p, ElementId v) { return N(p, v, new FilterNumericGreater()); }
        public static FilterRule CreateGreaterOrEqualRule(ElementId p, ElementId v) { return N(p, v, new FilterNumericGreaterOrEqual()); }
        public static FilterRule CreateLessRule(ElementId p, ElementId v) { return N(p, v, new FilterNumericLess()); }
        public static FilterRule CreateLessOrEqualRule(ElementId p, ElementId v) { return N(p, v, new FilterNumericLessOrEqual()); }
    }

    public abstract class ElementFilter { public bool Inverted { get { return false; } } public abstract bool Passes(Element e); }
    public class ElementParameterFilter : ElementFilter
    {
        private readonly List<FilterRule> _r;
        public ElementParameterFilter(FilterRule r) { _r = new List<FilterRule> { r }; }
        public ElementParameterFilter(IList<FilterRule> r) { _r = r.ToList(); }
        public IList<FilterRule> GetRules() { return _r; }
        public override bool Passes(Element e) { return _r.All(r => r.Passes(e)); }
    }
    public abstract class ElementLogicalFilter : ElementFilter { public IList<ElementFilter> F; public IList<ElementFilter> GetFilters() { return F; } }
    public class LogicalOrFilter : ElementLogicalFilter { public LogicalOrFilter(IList<ElementFilter> f) { F = f; } public override bool Passes(Element e) { return F.Any(x => x.Passes(e)); } }
    public class LogicalAndFilter : ElementLogicalFilter { public LogicalAndFilter(IList<ElementFilter> f) { F = f; } public override bool Passes(Element e) { return F.All(x => x.Passes(e)); } }
    public class ElementMulticategoryFilter : ElementFilter
    {
        private readonly List<ElementId> _c;
        public ElementMulticategoryFilter(ICollection<ElementId> c) { _c = c.ToList(); }
        public override bool Passes(Element e) { return e.Category != null && _c.Contains(e.Category.Id); }
    }
    public class FilterElement : Element
    {
        public static bool IsNameUnique(Document doc, string name) { return doc.Model.OfType<FilterElement>().All(f => f.Name != name); }
    }
    public class ParameterFilterElement : FilterElement
    {
        public List<ElementId> Cats; public ElementFilter Test; public int Writes;
        public static ParameterFilterElement Create(Document doc, string name, ICollection<ElementId> cats, ElementFilter test)
        {
            if (!NamingUtils.IsValidName(name)) throw new ArgumentException("name cannot include prohibited characters");
            var made = new ParameterFilterElement { Id = new ElementId(700L + doc.Model.Count), Name = name, Cats = cats.ToList(), Test = test };
            doc.Model.Add(made); return made;
        }
        public static bool ElementFilterIsAcceptableForParameterFilterElement(Document doc, ISet<ElementId> cats, ElementFilter test) { return test != null; }
        public ICollection<ElementId> GetCategories() { return Cats; }
        public ElementFilter GetElementFilter() { return Test; }
        public ICollection<ElementId> GetElementFilterParameters() { return Under(Test).Select(r => r.P).Distinct().ToList(); }
        static IEnumerable<FilterRule> Under(ElementFilter f) { var l = f as ElementLogicalFilter; return l == null ? ((ElementParameterFilter)f).GetRules() : l.F.SelectMany(Under); }
        public void ClearRules() { }
        public void SetCategories(ICollection<ElementId> c) { Writes++; Cats = c.ToList(); }
        public bool SetElementFilter(ElementFilter f) { Writes++; Test = f; return true; }
    }
    public static class ParameterFilterUtilities
    {
        public static ICollection<ElementId> GetAllFilterableCategories() { return new List<ElementId> { new ElementId(BuiltInCategory.OST_DuctCurves), new ElementId(BuiltInCategory.OST_PipeCurves) }; }
        public static ICollection<ElementId> GetFilterableParametersInCommon(Document doc, ICollection<ElementId> c)
        { return Document.Labels.Keys.Select(k => new ElementId(k)).Concat(doc.Model.OfType<ParameterElement>().Select(p => p.Id)).ToList(); }
    }
    public static class NamingUtils { public static bool IsValidName(string s) { return s.IndexOfAny("\\:{}[]|;<>?`~".ToCharArray()) < 0; } }

    public class WorksetId { public int IntegerValue; }
    public class Workset { public WorksetId Id; public string Name; }
    public enum WorksetKind { UserWorkset }
    public class FilteredWorksetCollector : List<Workset>
    {
        public FilteredWorksetCollector(Document doc) { Add(new Workset { Id = new WorksetId { IntegerValue = 41 }, Name = "Shell" }); Add(new Workset { Id = new WorksetId { IntegerValue = 42 }, Name = "HVAC" }); }
        public FilteredWorksetCollector OfKind(WorksetKind kind) { return this; }
    }
    public class Document
    {
        public static readonly Dictionary<BuiltInParameter, string> Labels = new Dictionary<BuiltInParameter, string> {
            { BuiltInParameter.ALL_MODEL_MARK, "Mark" }, { BuiltInParameter.RBS_CURVE_WIDTH_PARAM, "Width" }, { BuiltInParameter.RBS_START_LEVEL_PARAM, "Reference Level" },
            { BuiltInParameter.WALL_ROOM_BOUNDING, "Room Bounding" }, { BuiltInParameter.FUNCTION_PARAM, "Function" }, { BuiltInParameter.ELEM_PARTITION_PARAM, "Workset" },
            { BuiltInParameter.PHASE_CREATED, "Phase Created" }, { BuiltInParameter.RBS_CURVE_HEIGHT_PARAM, "Height" }, { BuiltInParameter.ELEM_TYPE_PARAM, "Type" },
            { BuiltInParameter.RBS_ROUGH_COUNT, "Count" }, { BuiltInParameter.SEALED_PARAM, "Sealed Depth" } };
        public List<Element> Model = new List<Element>();
        public Settings Settings = new Settings();
        public Element GetElement(ElementId id) { return Model.FirstOrDefault(e => e.Id == id); }
        public Units GetUnits() { return new Units(); }
        public StorageType get_TypeOfStorage(BuiltInParameter p)
        {
            return p == BuiltInParameter.RBS_CURVE_WIDTH_PARAM || p == BuiltInParameter.RBS_CURVE_HEIGHT_PARAM || p == BuiltInParameter.SEALED_PARAM ? StorageType.Double
                : p == BuiltInParameter.RBS_START_LEVEL_PARAM || p == BuiltInParameter.PHASE_CREATED || p == BuiltInParameter.ELEM_TYPE_PARAM ? StorageType.ElementId
                : p == BuiltInParameter.ALL_MODEL_MARK ? StorageType.String : StorageType.Integer;
        }
    }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private IEnumerable<Element> _from;
        public FilteredElementCollector(Document doc) { _from = doc.Model.ToList(); }
        public FilteredElementCollector OfClass(Type t) { _from = _from.Where(t.IsInstanceOfType); return this; }
        public FilteredElementCollector WherePasses(ElementFilter f) { _from = _from.Where(f.Passes); return this; }
        public FilteredElementCollector WhereElementIsNotElementType() { _from = _from.Where(e => !(e is ElementType)); return this; }
        public FilteredElementCollector WhereElementIsElementType() { _from = _from.Where(e => e is ElementType); return this; }
        public int GetElementCount() { return _from.Count(); }
        public IEnumerator<Element> GetEnumerator() { return _from.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
}
"""

HARNESS = r"""
namespace HeronViewFilters
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using Stand;

    public static class Cards
    {
        public static object Create(Document doc, View view, IList<string> filterName, IList<BuiltInCategory> categoryIds, string parameterName,
            string matchValue, string moreRules, string combine, string colour, IList<Element> elements, bool perValue, string namePrefix)
        {
#line 1 "create-view-filter/fragment.cs"
//%create-view-filter%
#line default
            return new { made = createdIds.Count, readBack, refused = refused ?? "", valuesFound, already = alreadyExists };
        }
        public static object Set(Document doc, IList<string> filterNames, IList<string> categories, string newName, string parameterName, string matchValue)
        {
#line 1 "set-view-filter-categories/fragment.cs"
//%set-view-filter-categories%
#line default
            return new { made = changed.Count, readBack, refused, valuesFound = new List<string>(), already = alreadySet };
        }
    }

    public static class Program
    {
        static void Hold(Element e, BuiltInParameter p, StorageType kind, object value, string words, ForgeTypeId spec)
        { e.Holds[new ElementId(p)] = new Parameter { Kind = kind, Value = value, Words = words, Definition = new Definition { Spec = spec ?? new ForgeTypeId() } }; }

        static Element Duct(Document doc, long id, double? mm, string mark, long level, int sealed_, int function)
        {
            var duct = new Element { Id = new ElementId(id), Name = "Standard", Category = doc.Settings.Categories[0], TypeId = new ElementId(function == 0 ? 10L : 11L) };
            if (mm != null) Hold(duct, BuiltInParameter.RBS_CURVE_WIDTH_PARAM, StorageType.Double, mm.Value / 304.8, Math.Round(mm.Value) + " mm", SpecTypeId.Length);
            Hold(duct, BuiltInParameter.ALL_MODEL_MARK, StorageType.String, mark, null, SpecTypeId.String.Text);
            Hold(duct, BuiltInParameter.RBS_START_LEVEL_PARAM, StorageType.ElementId, new ElementId(level), doc.GetElement(new ElementId(level)).Name, null);
            Hold(duct, BuiltInParameter.WALL_ROOM_BOUNDING, StorageType.Integer, sealed_, sealed_ == 1 ? "Yes" : "No", SpecTypeId.Boolean.YesNo);
            Hold(duct, BuiltInParameter.FUNCTION_PARAM, StorageType.Integer, function, function == 0 ? "Interior" : "Exterior", SpecTypeId.Int.Integer);
            Hold(duct, BuiltInParameter.ELEM_PARTITION_PARAM, StorageType.Integer, 41 + function, function == 0 ? "Shell" : "HVAC", SpecTypeId.Int.Integer);
            Hold(duct, BuiltInParameter.PHASE_CREATED, StorageType.ElementId, new ElementId(30L), "New Construction", null);
            Hold(duct, BuiltInParameter.ELEM_TYPE_PARAM, StorageType.ElementId, duct.TypeId, "Standard", null);
            Hold(duct, BuiltInParameter.RBS_ROUGH_COUNT, StorageType.Integer, 2 + function, (2 + function).ToString(), SpecTypeId.Int.Integer);
            return duct;
        }

        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
            {
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    Func<string, string, string> text = (key, left) => { JsonElement v; return one.TryGetProperty(key, out v) ? v.GetString() : left; };
                    Func<string, bool> flag = key => { JsonElement v; return one.TryGetProperty(key, out v) && v.GetBoolean(); };
                    var doc = new Document();
                    FilterElementIdRule.Doc = doc;
                    doc.Settings.Categories.Add(new Category { Id = new ElementId(BuiltInCategory.OST_DuctCurves), Name = "Ducts" });
                    doc.Settings.Categories.Add(new Category { Id = new ElementId(BuiltInCategory.OST_PipeCurves), Name = "Pipes" });
                    doc.Model.Add(new Level { Id = new ElementId(20), Name = "Level 1", Elevation = 0 });
                    doc.Model.Add(new Level { Id = new ElementId(22), Name = "Level 2", Elevation = 12 });
                    doc.Model.Add(new Level { Id = new ElementId(21), Name = "Roof", Elevation = 24 });
                    doc.Model.Add(new Phase { Id = new ElementId(30), Name = "New Construction" });
                    doc.Model.Add(new Phase { Id = new ElementId(31), Name = "Existing" });
                    doc.Model.Add(new ParameterElement { Id = new ElementId(40), Name = "Checked", Own = new Definition { Name = "Checked", Spec = SpecTypeId.Boolean.YesNo } });
                    doc.Model.Add(new ElementType { Id = new ElementId(10), Name = "Standard", FamilyName = "Rectangular Duct", Category = doc.Settings.Categories[0] });
                    doc.Model.Add(new ElementType { Id = new ElementId(11), Name = "Standard", FamilyName = "Round Duct", Category = doc.Settings.Categories[0] });
                    var ducts = new List<Element>();
                    if (!flag("empty"))
                    {
                        ducts.Add(Duct(doc, 101, 300, "D-01", 20, 1, 0));
                        ducts.Add(Duct(doc, 102, 300 + 1e-7, "D-02", 20, 1, 0));
                        ducts.Add(Duct(doc, 103, 300.4, "> 5", 22, 0, 0));
                        ducts.Add(Duct(doc, 104, 600, "is it, really", 22, 1, 1));
                        ducts.Add(Duct(doc, 105, null, "100", 21, 1, 1));
                        doc.Model.AddRange(ducts);
                    }
                    var had = text("had", null);
                    if (had != null)
                        ParameterFilterElement.Create(doc, "Wide", new List<ElementId> { new ElementId(BuiltInCategory.OST_DuctCurves) },
                            new ElementParameterFilter(ParameterFilterRuleFactory.CreateEqualsRule(new ElementId(BuiltInParameter.RBS_CURVE_WIDTH_PARAM), double.Parse(had) / 304.8, 1e-6 * double.Parse(had) / 304.8)));
                    object said;
                    try
                    {
                        said = text("card", "create") == "set"
                            ? Cards.Set(doc, new List<string> { "Wide" }, new List<string>(), "", text("p", ""), text("v", ""))
                            : Cards.Create(doc, null, text("names", flag("each") ? "none" : "F").Split('/').ToList(),
                                flag("each") ? new List<BuiltInCategory>() : new List<BuiltInCategory> { BuiltInCategory.OST_DuctCurves },
                                text("p", ""), text("v", "none"), text("more", "none"), text("how", "and"), "none", ducts, flag("each"), text("prefix", "none"));
                    }
                    catch (Exception failure) { said = new { threw = failure.ToString() }; }
                    var filters = doc.Model.OfType<ParameterFilterElement>().ToDictionary(f => f.Name, f => doc.Model.Where(e => e.Category != null
                        && !(e is ElementType) && f.Cats.Contains(e.Category.Id) && f.Test.Passes(e)).Select(e => int.Parse(e.Id.ToString()) - 100).ToArray());
                    Console.WriteLine(JsonSerializer.Serialize(new { said, filters, left = doc.Model.OfType<ViewSchedule>().Count(),
                        writes = doc.Model.OfType<ParameterFilterElement>().Sum(f => f.Writes) }));
                }
            }
            return 0;
        }
    }
}
"""


def one(parameter, value, **more):
    return dict(more, p=parameter, v=value)


def each(parameter, **more):
    return dict(more, p=parameter, each=True)


def change(value, parameter="", had="300"):
    return {"card": "set", "p": parameter, "v": value, "had": had}


INCH = '1\' 0"'
# The model: ducts 1 and 2 are 300 wide - the second a hair off - 3 is 300.4, which
# also shows as 300 mm, 4 is 600, and 5 is round and has no width.
# label: (the call, the filters it must leave with the ducts each catches, words
# that must stand in the reply)
CASES = {
    "a width": (one("Width", "300"), {"F": [1, 2]}, "Width equals 300 mm"),
    "a width with its unit": (one("Width", "300 mm"), {"F": [1, 2]}, "catches 2 element(s)"),
    "one that only shows the same is said": (one("Width", "300"), {"F": [1, 2]}, "also show as 300 mm but are not exactly that number (300.4 mm)"),
    "that one itself": (one("Width", "300.4"), {"F": [3]}, "Width equals 300.4 mm (the project shows 300 mm)"),
    "feet and inches": (one("Width", "is greater than " + INCH), {"F": [4]}, "Width is greater than 304.8 mm"),
    "wider than, in words": (one("Width", "is greater than 300"), {"F": [3, 4]}, "Width is greater than 300 mm"),
    "wider than, as a sign": (one("Width", "> 300"), {"F": [3, 4]}, "Width is greater than 300 mm"),
    "and with no space": (one("Width", ">=300mm"), {"F": [1, 2, 3, 4]}, "is greater than or equal to 300 mm"),
    "at least": (one("Width", "at least 600"), {"F": [4]}, "is greater than or equal to 600 mm"),
    "narrower than": (one("Width", "is less than 600"), {"F": [1, 2, 3]}, "Width is less than 600 mm"),
    "up to": (one("Width", "<= 300"), {"F": [1, 2]}, "Width is less than or equal to 300 mm"),
    "not that width": (one("Width", "does not equal 300"), {"F": [3, 4, 5]}, "Width does not equal 300 mm"),
    "!= too": (one("Width", "!= 600"), {"F": [1, 2, 3, 5]}, "Width does not equal 600 mm"),
    "several widths": (one("Width", "300, > 500", names="A/B"), {"A": [1, 2], "B": [4]}, "Width is greater than 500 mm"),
    "several in feet and inches": (one("Width", "> %s, <= %s" % (INCH, INCH), names="A/B"), {"A": [4], "B": [1, 2, 3]}, "304.8 mm"),
    "contains on a number": (one("Width", "contains 30"), {}, "'Width' holds a number, and 'contains' is for text. It takes equals"),
    "a word for a number": (one("Width", "wide"), {}, "does not read 'wide' as one. Give the number in the unit the project shows, or with its unit - this project writes one as 305 mm"),
    "a sign and nothing after it": (one("Width", ">"), {}, "'>' is an operator with nothing after it"),
    "the second of two wrong": (one("Width", "300, wide", names="A/B"), {}, "does not read 'wide'"),
    "a width nobody has": (one("Width", "450"), {"F": []}, "'F' CATCHES NOTHING TODAY, though this model has 5 element(s) in its categories"),
    "and what there is": (one("Width", "450"), {"F": []}, "'Width' there reads 300 mm, 600 mm"),
    "a filter for later": (one("Width", "> 600", empty=True), {}, "nothing in this model has one yet"),
    "a filter for later, the unit off a schedule": (one("Height", "> 600", empty=True), {"F": []}, "Height is greater than 600 mm"),
    "a yes": (one("Room Bounding", "yes"), {"F": [1, 2, 4, 5]}, "Room Bounding equals 'Yes'"),
    "a no, as a number": (one("Room Bounding", "0"), {"F": [3]}, "Room Bounding equals 'No'"),
    "neither": (one("Room Bounding", "maybe"), {}, "it holds yes or no, and 'maybe' is neither"),
    "more than yes": (one("Room Bounding", "> no"), {}, "'is greater than' means nothing there"),
    "a yes/no of the project's own, on nothing": (one("Checked", "true"), {"F": []}, "Checked equals 'Yes'"),
    "a word for a whole number": (one("Function", "exterior"), {"F": [4, 5]}, "Function equals 'Exterior'"),
    "a word it does not show": (one("Function", "retaining"), {}, "It shows: Exterior, Interior"),
    "a whole number": (one("Count", "> 2"), {"F": [4, 5]}, "Count is greater than 2"),
    "half of one": (one("Count", "2.5"), {}, "it holds whole numbers, and '2.5' is not one"),
    "a workset": (one("Workset", "hvac"), {"F": [4, 5]}, "Workset equals 'HVAC'"),
    "no such workset": (one("Workset", "Site"), {}, "There are: HVAC, Shell"),
    "a level by its name": (one("Reference Level", "Level 2"), {"F": [3, 4]}, "Reference Level equals 'Level 2'"),
    "above a level": (one("Reference Level", "is above Level 1"), {"F": [3, 4, 5]}, "Reference Level is greater than 'Level 1'"),
    "at or below a level": (one("Reference Level", "<= Level 2"), {"F": [1, 2, 3, 4]}, "is less than or equal to 'Level 2'"),
    # A NAME NOTHING HAS TODAY is a filter for later, as it was in version 6.
    "a level there is not": (one("Reference Level", "Level 9"), {"F": []}, "'F' CATCHES NOTHING TODAY, though this model has 5 element(s) in its categories: "
        "'Reference Level' - nothing it can hold is called 'Level 9' today. There are: Level 1, Level 2. The rule goes by the name, so it will catch one that gets it later | 'F': "),
    "everything but a level there is not": (one("Reference Level", "does not equal Level 9"), {"F": [1, 2, 3, 4, 5]}, "it will leave out one that gets it later"),
    "a type there is not, beside one there is": (one("Type", "Oval, Round Duct: Standard", names="A/B"), {"A": [], "B": [4, 5]}, "'A' CATCHES NOTHING TODAY"),
    "a phase there is not, where Revit goes by no name": (one("Phase Created", "Phase 9"), {"F": []}, "so it will NOT catch one made later"),
    "a level there is not, none in use": (one("Reference Level", "Level 9", empty=True), {"F": []}, "it could not be tried"),
    "above a level there is not": (one("Reference Level", "> Level 9"), {}, "nothing it can hold is called 'Level 9' today"),
    "part of a level's name": (one("Reference Level", "contains Level"), {"F": [1, 2, 3, 4]}, "Reference Level contains 'Level'"),
    # A PART OF A NAME NOTHING HAS TODAY is a filter for later too (row 5b-3052); version 7 refused it.
    "part of a name nothing has": (one("Reference Level", "contains Attic"), {"F": []}, "'F' CATCHES NOTHING TODAY, though this model has 5 element(s) in its categories: "
        "'Reference Level' - no name there contains 'Attic' today. It holds: Level 1, Level 2, Roof. The rule goes by the name, so it will catch one that gets it later | 'F': "),
    "the start of a name nothing has": (one("Reference Level", "begins with Attic"), {"F": []}, "'F' CATCHES NOTHING TODAY, though this model has 5 element(s) in its categories: "
        "'Reference Level' - no name there begins with 'Attic' today"),
    "the end of a name nothing has": (one("Reference Level", "ends with Attic"), {"F": []}, "no name there ends with 'Attic' today"),
    "part of a type's name nothing has": (one("Type", "contains Oval"), {"F": []}, "'F' CATCHES NOTHING TODAY"),
    "everything but a part nothing has": (one("Reference Level", "does not contain Attic"), {"F": [1, 2, 3, 4, 5]}, "so it will leave out one that gets it later"),
    "a part nothing has, none in use": (one("Reference Level", "contains Attic", empty=True), {"F": []}, "Nothing in these categories holds one now. The rule goes by the name, and with none there now it could not be tried"),
    "a part nothing has, where Revit goes by no name": (one("Phase Created", "contains Attic"), {}, "Revit finds nothing there by a part of a name, not even of one it holds, so 'contains Attic' would never catch anything. Use equals"),
    "a part a name there has, where Revit goes by no name": (one("Phase Created", "contains New"), {}, "so 'contains New' would never catch anything. Use equals or does not equal with the whole name. It holds: New Construction"),
    "everything but a part, where Revit goes by no name": (one("Phase Created", "does not contain New"), {}, "so 'does not contain New' would never leave out anything"),
    "a phase nothing is in": (one("Phase Created", "Existing"), {"F": []}, "Phase Created equals 'Existing'"),
    "above a phase": (one("Phase Created", "> Existing"), {}, "only levels are above or below one another"),
    # A NAME TWO TYPES SHARE takes both, as it did in version 6, and says which.
    "two types of one name": (one("Type", "Standard"), {"F": [1, 2, 3, 4, 5]}, "2 of them are called 'Standard', and every one is meant: Rectangular Duct: Standard, Round Duct: Standard"),
    "and read back by family": (one("Type", "Standard"), {"F": [1, 2, 3, 4, 5]}, "rule Type equals 'Rectangular Duct: Standard' OR Type equals 'Round Duct: Standard'; catches 5"),
    "neither of two of one name": (one("Type", "does not equal Standard"), {"F": []}, "Type does not equal 'Rectangular Duct: Standard' AND Type does not equal 'Round Duct: Standard'"),
    "one of them": (one("Type", "Round Duct: Standard"), {"F": [4, 5]}, "Type equals 'Round Duct: Standard'"),
    "above a name two share": (one("Type", "> Standard"), {}, "only levels are above or below one another"),
    # TEXT IS AS IT WAS.
    "text begins with": (one("Mark", "begins with D-0"), {"F": [1, 2]}, "Mark begins with 'D-0'"),
    "text that looks like a number": (one("Mark", "100"), {"F": [5]}, "Mark equals '100'"),
    "text that starts with a sign": (one("Mark", "> 5"), {"F": [3]}, "Mark equals '> 5'"),
    "text with a comma": (one("Mark", "is it, really"), {"F": [4]}, "Mark equals 'is it, really'"),
    "text in quotes": (one("Mark", '100, "is it, really"', names="A/B"), {"A": [5], "B": [4]}, None),
    "text by the letters": (one("Mark", "is greater than D"), {"F": [1, 2, 4]}, "goes by the letters"),
    "no value": (one("Mark", "has no value"), {"F": []}, "Mark has no value"),
    # MORE RULES. The first three are on text alone, and pass on version 6 as well:
    # < and > became operators there, and a value that holds one is still a value.
    "a second rule, = with a sign in its text": (one("Mark", "does not contain zz", more="Mark = > 5"), {"F": [3]}, "Mark equals '> 5'"),
    "a second rule, contains with a sign": (one("Mark", "does not contain zz", more="Mark contains > 5"), {"F": [3]}, "Mark contains '> 5'"),
    "a second rule, != with two signs": (one("Mark", "begins with D", more="Mark != x<=y"), {"F": [1, 2]}, "Mark does not equal 'x<=y'"),
    "two rules on numbers": (one("Width", ">= 300", more="Width <= 400; Mark contains D-"), {"F": [1, 2]}, "Width is less than or equal to 400 mm"),
    "either of two": (one("Width", "600", more="Reference Level = Level 1", how="or"), {"F": [1, 2, 4]}, " OR "),
    "a rule's text that holds a sign": (one("Width", "> 1", more="Mark equals > 5"), {"F": [3]}, "Mark equals '> 5'"),
    "a shared name, and a second rule": (one("Type", "Standard", more="Width = 600"), {"F": [4]},
        "rule (Type equals 'Rectangular Duct: Standard' OR Type equals 'Round Duct: Standard') AND Width equals 600 mm; catches 1"),
    "a shared name as the second rule": (one("Width", "300", more="Type = Standard"), {"F": [1, 2]}, "Width equals 300 mm AND (Type equals"),
    "neither of a shared name, or a second rule": (one("Type", "does not equal Standard", more="Width = 600", how="or"), {"F": [4]},
        "rule (Type does not equal 'Rectangular Duct: Standard' AND Type does not equal 'Round Duct: Standard') OR Width equals 600 mm"),
    "a name nothing has as the second rule": (one("Width", "300", more="Reference Level != Level 9"), {"F": [1, 2]}, "nothing it can hold is called 'Level 9' today"),
    "a second rule that is not a number": (one("Width", "600", more="Width > wide"), {}, "does not read 'wide'"),
    # ONE PER VALUE.
    "one per width": (each("Width", prefix="W "), {"W 300 mm": [1, 2], "W 300.4 mm": [3], "W 600 mm": [4]}, "3 distinct value(s) of 'Width'"),
    "one per level": (each("Reference Level"), {"Level 1": [1, 2], "Level 2": [3, 4], "Roof": [5]}, None),
    "one per yes and no": (each("Room Bounding", prefix="RB "), {"RB No": [3], "RB Yes": [1, 2, 4, 5]}, None),
    "one per type": (each("Type"), {"Rectangular Duct - Standard": [1, 2, 3], "Round Duct - Standard": [4, 5]}, None),
    # A FILTER THAT IS THERE, GIVEN A NEW RULE.
    "changed: a width": (change("600"), {"Wide": [4]}, "Width equals 600 mm; catches 1"),
    "changed: a width by a sign": (change("> 300", "Width"), {"Wide": [3, 4]}, "Width is greater than 300 mm"),
    "changed: already so": (change("300 mm"), {"Wide": [1, 2]}, "already so, not changed"),
    "changed: to a level": (change("Level 2", "Reference Level"), {"Wide": [3, 4]}, "Reference Level equals 'Level 2'"),
    "changed: to a level there is not": (change("Level 9", "Reference Level"), {"Wide": []}, "'Wide' CATCHES NOTHING TODAY, though this model has 5 element(s) in its categories: "
        "'Reference Level' - nothing it can hold is called 'Level 9' today"),
    "changed: to a part of a name nothing has": (change("contains Attic", "Reference Level"), {"Wide": []}, "'Wide' CATCHES NOTHING TODAY, though this model has 5 element(s) in its categories: "
        "'Reference Level' - no name there contains 'Attic' today"),
    "changed: to a part, where Revit goes by no name": (change("contains Attic", "Phase Created"), {"Wide": [1, 2]}, "so 'contains Attic' would never catch anything"),
    "changed: to a name two types share": (change("Standard", "Type"), {"Wide": [1, 2, 3, 4, 5]}, "every one is meant: Rectangular Duct: Standard, Round Duct: Standard"),
    "changed: to one of them": (change("Round Duct: Standard", "Type"), {"Wide": [4, 5]}, "Type equals 'Round Duct: Standard'"),
    "changed: above a level there is not": (change("> Level 9", "Reference Level"), {"Wide": [1, 2]}, "nothing it can hold is called 'Level 9' today"),
    "changed: not a number": (change("wide"), {"Wide": [1, 2]}, "does not read 'wide'"),
    "changed: contains": (change("contains 3"), {"Wide": [1, 2]}, "is for text"),
    "changed: to nothing there": (change("450"), {"Wide": []}, "CATCHES NOTHING TODAY"),
    "changed: text": (change("begins with D-0", "Mark"), {"Wide": [1, 2]}, "Mark begins with 'D-0'"),
}


def build_and_run(tfm, work):
    source = STAND_INS + HARNESS
    for folder in ("create-view-filter", "set-view-filter-categories"):
        source = source.replace("//%" + folder + "%", card(folder))
    with io.open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as fh:
        fh.write(source)
    with io.open(os.path.join(work, "HeronDelete.csproj"), "w", encoding="utf-8") as fh:
        fh.write(RUNNER.PROJECT % tfm)
    with io.open(os.path.join(work, "cases.json"), "w", encoding="utf-8") as fh:
        fh.write(json.dumps([call for call, _, _ in CASES.values()]))
    out = os.path.join(work, "out")
    built = subprocess.run(["dotnet", "build", work, "-o", out, "--nologo", "-v", "q", "-m:1"],
                           stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    said = built.stdout.decode("utf-8", "replace")
    if built.returncode != 0:
        print(said[-3000:])
        if not RUNNER.against_the_code(said):
            raise RUNNER.CouldNotBuild()
        return None
    ran = subprocess.run(["dotnet", os.path.join(out, "HeronDelete.dll"), os.path.join(work, "cases.json")],
                         stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    lines = ran.stdout.decode("utf-8", "replace").splitlines()
    if ran.returncode != 0 or len(lines) != len(CASES):
        print("\n".join(lines)[-3000:])
        return None
    return dict(zip(CASES, [json.loads(line) for line in lines]))


def shared_part(source):
    start, end = "// ==== WHAT A PARAMETER HOLDS", "// ==== END OF WHAT A PARAMETER HOLDS"
    return source[source.index(start):source.index(end)] if start in source and end in source else None


def main():
    print("A view filter's rule is of the kind its parameter holds (rows 5b-2920, 5b-2921)")
    ours, theirs = shared_part(card("create-view-filter")), shared_part(card("set-view-filter-categories"))
    check(ours is not None and ours == theirs, "both cards hold one and the same reading of a value")
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return 1 if RUNNER.FAILURES else RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-view-filters-")
    try:
        answers = build_and_run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return 1 if RUNNER.FAILURES else RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(answers is not None, "both cards' C# builds and answers every case (%s)" % tfm):
        return 1
    for label, (call, left, words) in CASES.items():
        answer = answers[label]
        said = answer["said"]
        if "threw" in said:
            check(False, "%s: it threw - %s" % (label, said["threw"][:600]))
            continue
        same = answer["filters"] == left
        check(same, "%s: leaves %r%s" % (label, left, "" if same else " - got %r, %r" % (answer["filters"], said)))
        if words is not None:
            stands = words in said["readBack"] + " " + said["refused"]
            check(stands, "%s: says %r%s" % (label, words, "" if stands else " - said %r" % said))
        if call.get("card") != "set" and not left:
            check(said["made"] == 0 and said["readBack"] == "" and said["refused"] != "",
                  "%s: refused, with nothing else in the reply" % label)
        if answer["left"]:
            check(False, "%s: a schedule was left in the model" % label)
    print("  %d checks failed" % len(RUNNER.FAILURES) if RUNNER.FAILURES else "  every check passed")
    return 1 if RUNNER.FAILURES else 0


if __name__ == "__main__":
    sys.exit(main())
