#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A schedule filter's value goes in as the kind its column holds - a type or a
level by its name, a number with its unit, a word for a whole number - and a
rule the schedule has already is not added again.

    python tests/test_schedule_filter_values.py

WHY THIS EXISTS
---------------
Row 5b-2590. On Revit 2024 "Type equals Generic - 200mm" was refused: every new
rule was sent as text, whatever its column held, and the refusal was Revit's
own words for a programmer. An add with a rule already there kept it twice.

HOW, AND WHAT IT CANNOT SAY
---------------------------
As tests/test_delete_reply.py: the whole fragment.cs is compiled against a small
stand-in schedule whose SetFilters refuses a value of the wrong kind in Revit's
own words. The stand-in parses millimetres only, and says nothing about what a
column of a real schedule holds: that is NEEDS-CHECKING Group UV. Exits 3 when
.NET is absent or cannot build here, which is NOT a pass.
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
CARD = os.path.join(ROOT, "brain", "fragments", "set-schedule-filters", "impl", "any", "fragment.cs")

STAND_INS = r"""
namespace Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;

    public enum BuiltInParameter { INVALID = -1, COMMENTS = -10, ELEM_TYPE_PARAM = -11, ELEM_FAMILY_PARAM = -12,
        ELEM_FAMILY_AND_TYPE_PARAM = -13, SCHEDULE_LEVEL_PARAM = -14, LENGTH = -15, FUNCTION = -16, BOUNDING = -17,
        ELEM_PARTITION_PARAM = -18, BAYS = -19, SCHEDULE_FILTER_PARAM = -20 }
    public enum BuiltInCategory { OST_Rooms = -100, OST_MEPSpaces = -101, OST_Walls = -102, OST_Doors = -103 }
    public enum StorageType { None, Integer, Double, String, ElementId }
    public enum ScheduleFieldType { Instance, ElementType, Room, FromRoom, ToRoom, Space, ProjectInfo, Material, StructuralMaterial }
    public enum ScheduleFilterType { Equal, NotEqual, GreaterThan, GreaterThanOrEqual, LessThan, LessThanOrEqual, Contains,
        NotContains, BeginsWith, NotBeginsWith, EndsWith, NotEndsWith, HasValue, HasNoValue, HasParameter,
        IsAssociatedWithGlobalParameter, IsNotAssociatedWithGlobalParameter }

    public class ElementId
    {
        private readonly long _v;
        public static readonly ElementId InvalidElementId = new ElementId(-1L);
        public ElementId(long v) { _v = v; }
        public ElementId(BuiltInParameter v) { _v = (long)v; }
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
        public static readonly ForgeTypeId Length = new ForgeTypeId { TypeId = "length" };
        public static class Boolean { public static readonly ForgeTypeId YesNo = new ForgeTypeId { TypeId = "yesno" }; }
    }
    public static class UnitUtils { public static bool IsMeasurableSpec(ForgeTypeId s) { return s == SpecTypeId.Length; } }
    public class FormatOptions
    {
        public bool UseDefault { get; set; }
        public bool SuppressTrailingZeros { get; set; }
        public double Accuracy = 1;
        public FormatOptions() { UseDefault = true; }
        public FormatOptions(FormatOptions o) { UseDefault = o.UseDefault; Accuracy = o.Accuracy; }
        public ForgeTypeId GetUnitTypeId() { return new ForgeTypeId { TypeId = "mm" }; }
    }
    public class FormatValueOptions { public FormatOptions F; public void SetFormatOptions(FormatOptions f) { F = f; } }
    public class ValueParsingOptions { public FormatOptions F; public void SetFormatOptions(FormatOptions f) { F = f; } }
    public class Units { public FormatOptions GetFormatOptions(ForgeTypeId s) { return new FormatOptions { UseDefault = false }; } }
    public static class LabelUtils { public static string GetLabelForUnit(ForgeTypeId u) { return "Millimeters"; } }
    public static class UnitFormatUtils
    {
        public static bool TryParse(Units u, ForgeTypeId s, string text, ValueParsingOptions o, out double value)
        {
            var bare = text.Replace("mm", "").Trim();
            var ok = double.TryParse(bare, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
            value /= 304.8;
            return ok;
        }
        public static string Format(Units u, ForgeTypeId s, double value, bool forEditing, FormatValueOptions o)
        {
            return (Math.Round(Math.Round(value * 304.8 / o.F.Accuracy) * o.F.Accuracy, 6)).ToString(CultureInfo.InvariantCulture);
        }
    }

    public class Definition { public ForgeTypeId Spec = new ForgeTypeId(); public ForgeTypeId GetDataType() { return Spec; } }
    public class Parameter
    {
        public object Value; public string Words; public Definition Definition = new Definition();
        public bool HasValue { get { return true; } }
        public StorageType StorageType { get { return Value is string ? StorageType.String : Value is ElementId ? StorageType.ElementId
            : Value is int ? StorageType.Integer : StorageType.Double; } }
        public string AsValueString() { return Words; }
        public ElementId AsElementId() { return (ElementId)Value; }
        public int AsInteger() { return (int)Value; }
        public double AsDouble() { return (double)Value; }
    }
    public class Category { public ElementId Id; }
    public class Element
    {
        public ElementId Id { get; set; }
        public string Name { get; set; }
        public Category Category { get; set; }
        public ElementId TypeId = ElementId.InvalidElementId;
        public Dictionary<BuiltInParameter, Parameter> Holds = new Dictionary<BuiltInParameter, Parameter>();
        public ElementId GetTypeId() { return TypeId; }
        public Parameter get_Parameter(BuiltInParameter p) { return Holds.ContainsKey(p) ? Holds[p] : null; }
        public Parameter get_Parameter(Definition p) { return null; }
    }
    public class ElementType : Element { public string FamilyName { get; set; } }
    public class WallType : ElementType { }
    public class Wall : Element { }
    public class Level : Element { }
    public class Phase : Element { }
    public class Material : Element { }
    public class ParameterElement : Element { public Definition GetDefinition() { return null; } }
    public class View : Element
    {
        public ElementId ViewTemplateId = ElementId.InvalidElementId;
        public ICollection<ElementId> GetNonControlledTemplateParameterIds() { return new List<ElementId>(); }
    }
    public class ViewSchedule : View { public ScheduleDefinition Definition { get; set; } }
    public class ScheduleSheetInstance : Element { public ElementId ScheduleId { get; set; } }

    public class ScheduleFieldId
    {
        public int At;
        public static bool operator ==(ScheduleFieldId a, ScheduleFieldId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && !ReferenceEquals(b, null) && a.At == b.At); }
        public static bool operator !=(ScheduleFieldId a, ScheduleFieldId b) { return !(a == b); }
        public override bool Equals(object o) { return this == (o as ScheduleFieldId); }
        public override int GetHashCode() { return At; }
    }
    public class ScheduleField
    {
        public string Name; public BuiltInParameter Reads; public StorageType Stores; public ForgeTypeId Spec = new ForgeTypeId();
        public ScheduleFieldId FieldId { get; set; }
        public string ColumnHeading { get { return Name; } }
        public string GetName() { return Name; }
        public ElementId ParameterId { get { return new ElementId(Reads); } }
        public ScheduleFieldType FieldType { get { return ScheduleFieldType.Instance; } }
        public ForgeTypeId GetSpecTypeId() { return Spec; }
        public FormatOptions GetFormatOptions() { return new FormatOptions(); }
    }
    public class ScheduleFilter
    {
        public object Value;
        public ScheduleFieldId FieldId { get; set; }
        public ScheduleFilterType FilterType { get; set; }
        public ScheduleFilter(ScheduleFieldId f, ScheduleFilterType t) { FieldId = f; FilterType = t; }
        public ScheduleFilter(ScheduleFieldId f, ScheduleFilterType t, string v) : this(f, t) { Value = v; }
        public ScheduleFilter(ScheduleFieldId f, ScheduleFilterType t, int v) : this(f, t) { Value = v; }
        public ScheduleFilter(ScheduleFieldId f, ScheduleFilterType t, double v) : this(f, t) { Value = v; }
        public ScheduleFilter(ScheduleFieldId f, ScheduleFilterType t, ElementId v) : this(f, t) { Value = v; }
        public bool IsNullValue { get { return Value == null; } }
        public bool IsStringValue { get { return Value is string; } }
        public bool IsIntegerValue { get { return Value is int; } }
        public bool IsDoubleValue { get { return Value is double; } }
        public bool IsElementIdValue { get { return Value is ElementId; } }
        public string GetStringValue() { return (string)Value; }
        public int GetIntegerValue() { return (int)Value; }
        public double GetDoubleValue() { return (double)Value; }
        public ElementId GetElementIdValue() { return (ElementId)Value; }
    }
    public class ScheduleDefinition
    {
        public List<ScheduleField> Fields = new List<ScheduleField>();
        public List<ScheduleFilter> Rules = new List<ScheduleFilter>();
        public int Writes;
        public bool Key;
        public ElementId CategoryId { get { return new ElementId((long)BuiltInCategory.OST_Walls); } }
        public IList<ScheduleFieldId> GetFieldOrder() { return Fields.Select(f => f.FieldId).ToList(); }
        public ScheduleField GetField(ScheduleFieldId id) { return Fields[id.At]; }
        public IList<ScheduleFilter> GetFilters() { return Rules.ToList(); }
        public int GetFilterCount() { return Rules.Count; }
        public void ClearFilters() { Writes++; Rules.Clear(); }
        public bool CanFilter() { return !Key; }
        public bool CanFilterByValue(ScheduleFieldId id) { return true; }
        public bool CanFilterByValuePresence(ScheduleFieldId id) { return true; }
        // Revit 2024 answers true for the Type column and then takes only a whole type (row 5b-2830).
        public bool CanFilterBySubstring(ScheduleFieldId id) { return Fields[id.At].Stores == StorageType.String || Fields[id.At].Name == "Type"; }
        public void SetFilters(IList<ScheduleFilter> rules)
        {
            Writes++;
            if (rules.Count > 8) throw new ArgumentException("There are more than 8 filters.\r\nParameter name: filters");
            foreach (var rule in rules)
            {
                var stores = Fields[rule.FieldId.At].Stores;
                var kind = rule.Value == null ? stores : rule.Value is string ? StorageType.String : rule.Value is int ? StorageType.Integer
                    : rule.Value is double ? StorageType.Double : StorageType.ElementId;
                if (kind != stores || (rule.Value is string && (string)rule.Value == "REFUSE"))
                    throw new ArgumentException("A filter value is not valid for the field and filter type.\r\nParameter name: filters");
            }
            Rules = rules.ToList();
        }
    }

    public class WorksetId { public int IntegerValue; }
    public class Workset { public WorksetId Id; public string Name; }
    public enum WorksetKind { UserWorkset }
    public enum CheckoutStatus { NotOwned, OwnedByOtherUser }
    public static class WorksharingUtils
    {
        public static CheckoutStatus GetCheckoutStatus(Document doc, ElementId id, out string owner)
        { owner = doc.Owner; return doc.Owner == null ? CheckoutStatus.NotOwned : CheckoutStatus.OwnedByOtherUser; }
    }
    public class FilteredWorksetCollector : List<Workset>
    {
        public FilteredWorksetCollector(Document doc) { Add(new Workset { Id = new WorksetId { IntegerValue = 41 }, Name = "Shell" }); }
        public FilteredWorksetCollector OfKind(WorksetKind kind) { return this; }
    }
    public class Document
    {
        public List<Element> Model = new List<Element>();
        public string Owner;
        public bool IsWorkshared { get { return Owner != null; } }
        public Element ProjectInformation { get { return null; } }
        public Element GetElement(ElementId id) { return Model.FirstOrDefault(e => e.Id == id); }
        public Units GetUnits() { return new Units(); }
        public StorageType get_TypeOfStorage(BuiltInParameter p) { return p == BuiltInParameter.SCHEDULE_LEVEL_PARAM ? StorageType.ElementId : StorageType.None; }
    }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private IEnumerable<Element> _from;
        public FilteredElementCollector(Document doc) { _from = doc.Model.ToList(); }
        public FilteredElementCollector OfClass(Type t) { _from = _from.Where(t.IsInstanceOfType); return this; }
        public FilteredElementCollector OfCategory(BuiltInCategory c) { return OfCategoryId(new ElementId((long)c)); }
        public FilteredElementCollector OfCategoryId(ElementId c) { _from = _from.Where(e => e.Category != null && e.Category.Id == c); return this; }
        public FilteredElementCollector WhereElementIsNotElementType() { _from = _from.Where(e => !(e is ElementType)); return this; }
        public FilteredElementCollector WhereElementIsElementType() { _from = _from.Where(e => e is ElementType); return this; }
        public IEnumerator<Element> GetEnumerator() { return _from.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
}
"""

HARNESS = r"""
namespace HeronFilters
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using Stand;

    public static class Card
    {
        public static object Run(Document doc, IList<Element> elements, string filterFieldName, string filterValue,
            string matchType, string filterAction, int ruleNumber, string filterRules, ScheduleDefinition kept)
        {
#line 1 "set-schedule-filters/fragment.cs"
%(card)s
#line default
            return new { filtered, cannotFilterBy, notPresent, appliedRules, refused, rulesBefore, rulesAfter,
                already = %(already)s, notes = %(notes)s, writes = kept.Writes,
                rules = kept.Rules.Select(r => kept.Fields[r.FieldId.At].Name + "|" + r.FilterType + "|"
                    + (r.Value is double ? (Math.Round((double)r.Value * 304.8, 6)).ToString(CultureInfo.InvariantCulture) + "mm"
                        : r.Value is string ? "'" + r.Value + "'" : r.Value is ElementId ? "#" + r.Value : r.Value)).ToArray(),
                raw = kept.Rules.Select(r => r.Value is double ? ((double)r.Value).ToString("R", CultureInfo.InvariantCulture) : "").ToArray() };
        }
    }

    public static class Program
    {
        static ElementId Walls = new ElementId((long)BuiltInCategory.OST_Walls);
        static ElementId Doors = new ElementId((long)BuiltInCategory.OST_Doors);

        static WallType Type(long id, string family, string name, ElementId category)
        { return new WallType { Id = new ElementId(id), FamilyName = family, Name = name, Category = new Category { Id = category } }; }

        static Wall Wall(Document doc, long id, long type, long level, double mm, int function, bool bounding, string comments)
        {
            var wall = new Wall { Id = new ElementId(id), Name = "a wall", Category = new Category { Id = Walls }, TypeId = new ElementId(type) };
            var t = (ElementType)doc.GetElement(new ElementId(type));
            wall.Holds[BuiltInParameter.ELEM_TYPE_PARAM] = new Parameter { Value = t.Id, Words = t.Name };
            wall.Holds[BuiltInParameter.ELEM_FAMILY_PARAM] = new Parameter { Value = t.Id, Words = t.FamilyName };
            wall.Holds[BuiltInParameter.ELEM_FAMILY_AND_TYPE_PARAM] = new Parameter { Value = t.Id, Words = t.FamilyName + ": " + t.Name };
            wall.Holds[BuiltInParameter.SCHEDULE_LEVEL_PARAM] = new Parameter { Value = new ElementId(level), Words = doc.GetElement(new ElementId(level)).Name };
            wall.Holds[BuiltInParameter.LENGTH] = new Parameter { Value = mm / 304.8, Words = "" };
            wall.Holds[BuiltInParameter.FUNCTION] = new Parameter { Value = function, Words = function == 0 ? "Interior" : "Exterior" };
            wall.Holds[BuiltInParameter.BOUNDING] = new Parameter { Value = bounding ? 1 : 0, Words = bounding ? "Yes" : "No",
                Definition = new Definition { Spec = SpecTypeId.Boolean.YesNo } };
            wall.Holds[BuiltInParameter.ELEM_PARTITION_PARAM] = new Parameter { Value = 40, Words = "Partitions" };
            wall.Holds[BuiltInParameter.BAYS] = new Parameter { Value = 4, Words = "4" };
            wall.Holds[BuiltInParameter.COMMENTS] = new Parameter { Value = comments, Words = null };
            return wall;
        }

        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
            {
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    Func<string, string, string> text = (key, left) => { JsonElement v; return one.TryGetProperty(key, out v) ? v.GetString() : left; };
                    Func<string, bool> flag = key => { JsonElement v; return one.TryGetProperty(key, out v) && v.GetBoolean(); };
                    var doc = new Document { Owner = text("owner", null) };
                    doc.Model.Add(Type(1, "Basic Wall", "Generic - 200mm", Walls));
                    doc.Model.Add(Type(2, "Basic Wall", "Generic - 300mm", Walls));
                    doc.Model.Add(Type(3, "Basic Wall", "Standard", Walls));
                    doc.Model.Add(Type(4, "Curtain Wall", "Standard", Walls));
                    doc.Model.Add(Type(5, "Basic Wall", "Unplaced - 90mm", Walls));
                    doc.Model.Add(Type(6, "Single Door", "0915 x 2134mm", Doors));
                    doc.Model.Add(new Level { Id = new ElementId(20), Name = "Level 1" });
                    doc.Model.Add(new Level { Id = new ElementId(21), Name = "Level 2" });
                    doc.Model.Add(new Level { Id = new ElementId(22), Name = "Roof" });
                    if (!flag("empty"))
                    {
                        doc.Model.Add(Wall(doc, 101, 1, 20, 900, 0, true, "EVE"));
                        doc.Model.Add(Wall(doc, 102, 2, 21, 900.4, 1, true, ""));
                        doc.Model.Add(Wall(doc, 103, 3, 20, 3000, 1, true, ""));
                        var noisy = Wall(doc, 104, 4, 20, 1200, 1, true, "");
                        noisy.Holds[BuiltInParameter.LENGTH].Value = 1200 / 304.8 + 1e-15 * 4;
                        doc.Model.Add(noisy);
                    }
                    var made = new ScheduleDefinition { Key = flag("key") };
                    Action<string, BuiltInParameter, StorageType, ForgeTypeId> column = (name, reads, stores, spec) =>
                        made.Fields.Add(new ScheduleField { Name = name, Reads = reads, Stores = stores, Spec = spec ?? new ForgeTypeId(), FieldId = new ScheduleFieldId { At = made.Fields.Count } });
                    column("Comments", BuiltInParameter.COMMENTS, StorageType.String, null);
                    column("Type", BuiltInParameter.ELEM_TYPE_PARAM, StorageType.ElementId, null);
                    column("Family", BuiltInParameter.ELEM_FAMILY_PARAM, StorageType.ElementId, null);
                    column("Family and Type", BuiltInParameter.ELEM_FAMILY_AND_TYPE_PARAM, StorageType.ElementId, null);
                    column("Level", BuiltInParameter.SCHEDULE_LEVEL_PARAM, StorageType.ElementId, null);
                    column("Length", BuiltInParameter.LENGTH, StorageType.Double, SpecTypeId.Length);
                    column("Function", BuiltInParameter.FUNCTION, StorageType.Integer, null);
                    column("Room Bounding", BuiltInParameter.BOUNDING, StorageType.Integer, null);
                    column("Workset", BuiltInParameter.ELEM_PARTITION_PARAM, StorageType.Integer, null);
                    column("Bays", BuiltInParameter.BAYS, StorageType.Integer, null);
                    var schedule = new ViewSchedule { Id = new ElementId(500), Name = "Walls", Definition = made };
                    doc.Model.Add(schedule);
                    JsonElement had;
                    if (one.TryGetProperty("had", out had))
                        foreach (var h in had.EnumerateArray())
                            switch (h.GetString())
                            {
                                case "text": made.Rules.Add(new ScheduleFilter(new ScheduleFieldId { At = 0 }, ScheduleFilterType.NotContains, "EVE")); break;
                                case "level": made.Rules.Add(new ScheduleFilter(new ScheduleFieldId { At = 4 }, ScheduleFilterType.Equal, new ElementId(20L))); break;
                                case "length": made.Rules.Add(new ScheduleFilter(new ScheduleFieldId { At = 5 }, ScheduleFilterType.Equal, 3000 / 304.8)); break;
                                case "function": made.Rules.Add(new ScheduleFilter(new ScheduleFieldId { At = 6 }, ScheduleFilterType.Equal, 1)); break;
                            }
                    var handed = new List<Element> { schedule };
                    if (flag("onSheets"))
                    {
                        handed.Clear();
                        for (var i = 0; i < 3; i++) handed.Add(new ScheduleSheetInstance { Id = new ElementId(600L + i), ScheduleId = schedule.Id });
                    }
                    object said;
                    try
                    {
                        said = Card.Run(doc, handed, text("field", "none"), text("value", "keep"), text("match", "keep"),
                            text("action", "replace"), 0, text("rules", "none"), made);
                    }
                    catch (Exception failure) { said = new { threw = failure.ToString() }; }
                    Console.WriteLine(JsonSerializer.Serialize(said));
                }
            }
            return 0;
        }
    }
}
"""


def ask(field, match, value, action="add", **more):
    return dict(more, field=field, match=match, value=value, action=action)


TEXT, LEVEL = "Comments|NotContains|'EVE'", "Level|Equal|#20"
# label: (the call, the rules it must leave, and words that must stand in one output of the reply)
CASES = {
    "a type by its name": (ask("Type", "equals", "Generic - 200mm"), ["Type|Equal|#1"], ("appliedRules", "Type equals 'Generic - 200mm'")),
    "capitals aside": (ask("Type", "equals", "generic - 200MM"), ["Type|Equal|#1"], None),
    "a type nobody placed": (ask("Type", "equals", "Unplaced - 90mm"), ["Type|Equal|#5"], None),
    "two types of one name": (ask("Type", "equals", "Standard"), [], ("cannotFilterBy", "Basic Wall: Standard, Curtain Wall: Standard")),
    "and one of them, by its family": (ask("Type", "equals", "Curtain Wall: Standard"), ["Type|Equal|#4"], None),
    "a type that is not there": (ask("Type", "equals", "Generic - 250mm"), [], ("notPresent", "Generic - 200mm, Generic - 300mm")),
    "a door's type in a wall schedule": (ask("Type", "equals", "0915 x 2134mm"), [], ("notPresent", "nothing that column can hold")),
    "a family": (ask("Family", "equals", "Curtain Wall"), ["Family|Equal|#4"], ("appliedRules", "Family equals 'Curtain Wall'")),
    "a family with several types": (ask("Family", "does not equal", "Basic Wall"), ["Family|NotEqual|#1"], None),
    "family and type": (ask("Family and Type", "equals", "Basic Wall: Standard"), ["Family and Type|Equal|#3"],
                        ("appliedRules", "equals 'Basic Wall: Standard'")),
    "a level": (ask("Level", "equals", "Level 2", action="replace", had=["text"]), ["Level|Equal|#21"], None),
    "a level with nothing on it": (ask("Level", "equals", "roof"), ["Level|Equal|#22"], None),
    "a level in an empty schedule": (ask("Level", "equals", "Level 2", empty=True), ["Level|Equal|#21"], None),
    "a type order cannot rank": (ask("Type", "is greater than", "Standard"), [], ("cannotFilterBy", "allows only equals and does not equal")),
    "part of a type's name": (ask("Type", "contains", "Generic"), [], ("cannotFilterBy", "'contains' is not possible on this column: Revit filters it by the whole name")),
    "and the names it does hold": (ask("Type", "begins with", "Generic"), [], ("cannotFilterBy", "It holds: Generic - 200mm, Generic - 300mm")),
    "even when the word is a whole name": (ask("Type", "does not contain", "Generic - 200mm"), [], ("cannotFilterBy", "Use equals or does not equal")),
    "part of a level's name":(ask("Level", "contains", "2"), [], ("cannotFilterBy", "does not hold text")),
    "a length in the column's unit": (ask("Length", "is greater than", "1000"), ["Length|GreaterThan|1000mm"],
                                      ("appliedRules", "Length is greater than 1000 millimeters")),
    "a length with its unit": (ask("Length", "is less than or equal to", "900 mm"), ["Length|LessThanOrEqual|900mm"], None),
    "a length that others show as": (ask("Length", "equals", "900"), ["Length|Equal|900mm"], ("notes", "900.4")),
    "a length held a hair off": (ask("Length", "equals", "1200"), ["Length|Equal|1200mm"], None),
    "a length nobody has": (ask("Length", "equals", "77"), ["Length|Equal|77mm"], ("notes", "leaves no rows")),
    "a length that is not one": (ask("Length", "equals", "wide"), [], ("cannotFilterBy", "does not read 'wide'")),
    "a word for a whole number": (ask("Function", "equals", "exterior"), ["Function|Equal|1"], ("appliedRules", "Function equals 'Exterior'")),
    "a number where words stand": (ask("Function", "equals", "1"), [], ("cannotFilterBy", "Exterior, Interior")),
    "yes": (ask("Room Bounding", "equals", "yes"), ["Room Bounding|Equal|1"], ("appliedRules", "'Yes'")),
    "no, which nothing holds": (ask("Room Bounding", "equals", "No"), ["Room Bounding|Equal|0"], ("appliedRules", "'No'")),
    "neither yes nor no": (ask("Room Bounding", "equals", "maybe"), [], ("cannotFilterBy", "yes or no")),
    "a workset with nothing on it": (ask("Workset", "equals", "Shell"), ["Workset|Equal|41"], ("appliedRules", "'Shell'")),
    "a whole number": (ask("Bays", "is greater than or equal to", "3"), ["Bays|GreaterThanOrEqual|3"], None),
    "half a bay": (ask("Bays", "equals", "2.5"), [], ("cannotFilterBy", "holds whole numbers")),
    "text, as before": (ask("Comments", "contains", "EVE"), ["Comments|Contains|'EVE'"], ("appliedRules", "Comments contains 'EVE'")),
    "text by order": (ask("Comments", "is greater than", "9"), ["Comments|GreaterThan|'9'"], ("notes", "10 comes before 9")),
    "a rule it has already": (ask("Comments", "does not contain", "EVE", had=["text", "level"]), [TEXT, LEVEL], ("already", "rule 1, Comments does not contain 'EVE'")),
    "a level rule it has already": (ask("Level", "equals", "level 1", had=["text", "level"]), [TEXT, LEVEL], ("already", "rule 2, Level equals 'Level 1'")),
    "a length rule it has already": (ask("Length", "equals", "3000 mm", had=["length"]), ["Length|Equal|3000mm"], ("already", "rule 1")),
    "one it has and one it has not": (dict(action="add", had=["text"], rules="Comments | does not contain | EVE; Level | equals | Level 2"),
                                      [TEXT, "Level|Equal|#21"], ("already", "has this rule already")),
    "one rule through three sheets": (ask("Level", "equals", "Level 1", had=["text"], onSheets=True), [TEXT, LEVEL], None),
    "a level rule changed": (ask("Level", "keep", "Level 2", action="change", had=["text", "level"]), [TEXT, "Level|Equal|#21"], None),
    "a level rule changed to nothing": (ask("Level", "keep", "Level 9", action="change", had=["level"]), [LEVEL], ("notPresent", "Level 1, Level 2")),
    "a length rule changed": (ask("Length", "is less than", "2500", action="change", had=["text", "length"]), [TEXT, "Length|LessThan|2500mm"], None),
    "a word rule changed": (ask("Function", "keep", "Interior", action="change", had=["function"]), ["Function|Equal|0"], None),
    "two at once, the second wrong": (dict(action="replace", had=["text"], rules="Type | equals | Generic - 200mm; Level | equals | Level 9"),
                                      [TEXT], ("notPresent", "Level 9")),
    "Revit refuses one of two": (dict(action="replace", had=["text"], rules="Level | equals | Level 2; Comments | equals | REFUSE"),
                                 [TEXT], ("cannotFilterBy", "refused the rule Comments equals 'REFUSE': A filter value is not valid for the field and filter type. The rules it had were put back.")),
    "nine rules": (dict(action="replace", had=["text"], rules="; ".join("Comments | contains | %d" % n for n in range(9))), [TEXT], ("cannotFilterBy", "8 at most")),
    "a key schedule": (ask("Comments", "equals", "x", key=True), [], ("cannotFilterBy", "does not filter this kind of schedule")),
    "another person has it": (ask("Comments", "equals", "x", owner="a colleague"), [], ("refused", "being edited by a colleague")),
    "a match type that is none": (ask("Length", "roughly", "900"), [], ("refused", "is less than or equal to")),
}
# Told apart by the reply: nothing written, so nothing that counts as a result.
UNWRITTEN = [label for label, (call, left, _) in CASES.items()
             if left == {"text": [TEXT], "level": [LEVEL], "length": ["Length|Equal|3000mm"]}.get("".join(call.get("had", [])), [])
             or label in ("a rule it has already", "a level rule it has already")]


def build_and_run(tfm, work):
    with io.open(CARD, encoding="utf-8") as handle:
        card = handle.read()
    extra = {name: name if "var %s" % name in card else "new List<string>()" for name in ("alreadyThere", "notes")}
    source = STAND_INS + HARNESS % {"card": card, "already": extra["alreadyThere"], "notes": extra["notes"]}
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


def main():
    print("A schedule filter's value is of its column's kind (row 5b-2590)")
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-filters-")
    try:
        answers = build_and_run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(answers is not None, "the card's C# builds and answers every case (%s)" % tfm):
        return 1
    for label, (call, left, words) in CASES.items():
        answer = answers[label]
        if "threw" in answer:
            check(False, "%s: it threw - %s" % (label, answer["threw"][:600]))
            continue
        check(answer["rules"] == left, "%s: leaves %r%s" % (label, left, "" if answer["rules"] == left else " - got %r, %r" % (
            answer["rules"], answer["cannotFilterBy"] + answer["notPresent"] + answer["refused"])))
        if words is not None:
            said = answer[words[0]]
            said = said if isinstance(said, str) else " / ".join(said)
            check(words[1] in said, "%s: %s says so%s" % (label, words[0], "" if words[1] in said else " - %r" % said))
        everything = json.dumps(answer)
        check("Parameter name" not in everything, "%s: no programmer's words" % label)
        if label in UNWRITTEN:
            check(answer["filtered"] == 0 and not answer["appliedRules"] and not answer["rulesAfter"],
                  "%s: nothing counts as done" % label)
            # Row 5b-2571 beside row 5b-2590: a rule that could not be written is a
            # refusal; a rule the schedule has already is not one.
            check(bool(answer["refused"]) != bool(answer["already"]),
                  "%s: %s" % (label, "no refusal, it is there already" if answer["already"] else "the reason is in `refused` too"))
    check(answers["a length held a hair off"].get("raw") == [repr(1200 / 304.8 + 4e-15)],
          "a length within a hair of one held is written as held - %r" % answers["a length held a hair off"].get("raw"))
    check(answers["a rule it has already"].get("writes") == 0, "a rule there already writes nothing at all")
    print()
    print("%d FAILED" % len(RUNNER.FAILURES) if RUNNER.FAILURES else "All passed.")
    return 1 if RUNNER.FAILURES else 0


if __name__ == "__main__":
    sys.exit(main())
