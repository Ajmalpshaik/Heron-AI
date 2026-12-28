#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Three cards that refused what the modeller has in hand, run whole.

    python tests/test_partition_landing_and_region_type_run.py
    python tests/test_partition_landing_and_region_type_run.py <folder>    # another copy of it

WHAT WAS SEEN, on Revit 2024, 2026-12-28
  * EDIT_REBAR_NUMBERING version 1 showed the partition with no name as "(no partition
    name)" and refused that name typed back (row 5b-3153).
  * ADD_STAIRS_LANDING version 1 wanted the two runs and refused the stair (row 5b-3154).
  * COPY_FILLED_REGION_TYPE version 1 copied the type itself, which Revit refuses into any
    family. A drawn region of the type, copied view to view, brings it (row 5b-3152).

HOW, AND WHAT IT CANNOT SAY
The three cards run whole against a small stand-in model (tests/support/cards_run.py),
which refuses a type copied by itself as Revit did. What Revit itself does with a
numbering schema, a landing or a region is NEEDS REAL REVIT.
"""

import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "support"))
import cards_run as RUN                                           # noqa: E402

check = RUN.check
CARDS = {"number": "edit-rebar-numbering", "landing": "add-stairs-landing", "region": "copy-filled-region-type"}

HARNESS = r"""
namespace HeronThree.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public enum BuiltInCategory { OST_Rebar = -11, OST_Coupler = -12, OST_FabricReinforcement = -13, OST_Lines = -14, OST_DetailComponents = -15 }
    public enum BuiltInParameter { NUMBER_PARTITION_PARAM }
    public enum StorageType { String, Integer }
    public enum CheckoutStatus { NotOwned, OwnedByOtherUser }
    public enum CategoryType { Model, Annotation }
    public enum ViewType { FloorPlan, DrawingSheet, ProjectBrowser, SystemBrowser, Internal, Undefined, ThreeD }
    public enum TransactionStatus { Committed, RolledBack }
    public class ElementId
    {
        public static readonly ElementId InvalidElementId = new ElementId(-1L);
        private readonly long _value;
        public ElementId(long value) { _value = value; }
        public ElementId(BuiltInCategory value) { _value = (long)value; }
        public override string ToString() { return _value.ToString(); }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other)._value == _value; }
        public override int GetHashCode() { return _value.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public class XYZ
    {
        public double X, Y, Z; public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; }
        public static XYZ BasisX { get { return new XYZ(1, 0, 0); } }
        public double DotProduct(XYZ o) { return X * o.X + Y * o.Y + Z * o.Z; }
        public XYZ Normalize() { var l = Math.Sqrt(DotProduct(this)); return new XYZ(X / l, Y / l, Z / l); }
        public static XYZ operator -(XYZ a, XYZ b) { return new XYZ(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
    }
    public class Curve { public XYZ A, B; public XYZ GetEndPoint(int end) { return end == 0 ? A : B; } }
    public class Transform { public static Transform Identity { get { return new Transform(); } } }
    public class CategoryMap : List<Category> { public Category get_Item(BuiltInCategory which) { return this.FirstOrDefault(c => c.Id == new ElementId(which)); } }
    public class Category { public string Name; public ElementId Id; public CategoryType CategoryType; public CategoryMap SubCategories = new CategoryMap(); }
    public class Settings { public CategoryMap Categories = new CategoryMap(); }
    public class Parameter { public ElementId Id; public StorageType StorageType; public string S; public int I; public string AsString() { return S; } public int AsInteger() { return I; } public string AsValueString() { return S; } }
    public class Element
    {
        public ElementId Id, TypeId = ElementId.InvalidElementId, OwnerViewId = ElementId.InvalidElementId, GroupId = ElementId.InvalidElementId; public string Name { get; set; } public Category Category; public Document Document;
        public ElementId GetTypeId() { return TypeId; }
        public virtual IEnumerable<Parameter> Parameters { get { return new Parameter[0]; } }
        public virtual Parameter get_Parameter(BuiltInParameter which) { return null; }
    }

    // --- rebar numbers ---
    public class Bar : Element
    {
        public string Partition = ""; public int Number;
        public override IEnumerable<Parameter> Parameters { get { return new[] { new Parameter { Id = new ElementId(500L), StorageType = StorageType.Integer, I = Number } }; } }
        public override Parameter get_Parameter(BuiltInParameter which) { return new Parameter { StorageType = StorageType.String, S = Partition }; }
    }
    public static class NumberingSchemaTypes { public static class StructuralNumberingSchemas { public const int Rebar = 0, RebarCoupler = 1, ReinforcementFabric = 2; } }
    public class IntegerRange { public int Low, High; }
    public class NumberingSchema
    {
        public const int MaximumStartingNumber = 100000; public Document Doc; public ElementId NumberingParameterId = new ElementId(500L);
        private IEnumerable<Bar> All { get { return Doc.Model.Values.OfType<Bar>(); } }
        public static NumberingSchema GetNumberingSchema(Document doc, int which) { return which == 0 ? new NumberingSchema { Doc = doc } : null; }
        public static bool IsValidPartitionName(string name, out string message) { message = name.Length == 0 ? "it is empty" : ""; return name.Length > 0; }
        public IList<string> GetNumberingSequences() { return All.Select(b => b.Partition).Distinct().ToList(); }
        public IList<IntegerRange> GetNumbers(string name)
        {
            if (!GetNumberingSequences().Contains(name)) throw new ArgumentException("no such partition");
            return All.Where(b => b.Partition == name).OrderBy(b => b.Number).Select(b => new IntegerRange { Low = b.Number, High = b.Number }).ToList();
        }
        public void ShiftNumbers(string name, int first) { var by = first - All.Where(b => b.Partition == name).Min(b => b.Number); foreach (var b in All.Where(b => b.Partition == name)) b.Number += by; }
        public void RemoveGaps(string name) { var n = All.Where(b => b.Partition == name).Min(b => b.Number); foreach (var b in All.Where(b => b.Partition == name).OrderBy(b => b.Number).ToList()) b.Number = n++; }
        public IList<ElementId> ChangeNumber(string name, int from, int to) { var hit = All.Where(b => b.Partition == name && b.Number == from).ToList(); foreach (var b in hit) b.Number = to; return hit.Select(b => b.Id).ToList(); }
        public void MoveSequence(string from, string to) { foreach (var b in All.Where(b => b.Partition == from).ToList()) b.Partition = to; }
        public void AppendSequence(string from, string to) { MoveSequence(from, to); }
        public void MergeSequences(IList<string> from, string to) { foreach (var f in from) MoveSequence(f, to); }
        public void AssignElementsToSequence(ISet<ElementId> ids, string to) { foreach (var b in All.Where(b => ids.Contains(b.Id)).ToList()) b.Partition = to; }
    }
    public static class WorksharingUtils { public static CheckoutStatus GetCheckoutStatus(Document doc, ElementId id, out string owner) { owner = ""; return CheckoutStatus.NotOwned; } }

    // --- stairs ---
    public interface IFailuresPreprocessor { }
    public class FailureHandlingOptions { public void SetFailuresPreprocessor(IFailuresPreprocessor one) { } public void SetClearAfterRollback(bool yes) { } }
    public class Transaction : IDisposable
    {
        public Transaction(Document doc, string name) { } public void Start() { } public void Dispose() { } public void RollBack() { } public TransactionStatus Commit() { return TransactionStatus.Committed; }
        public FailureHandlingOptions GetFailureHandlingOptions() { return new FailureHandlingOptions(); } public void SetFailureHandlingOptions(FailureHandlingOptions o) { }
    }
    public class StairsEditScope : IDisposable
    {
        public bool IsPermitted = true, IsActive; public StairsEditScope(Document doc, string name) { }
        public ElementId Start(ElementId id) { IsActive = true; return id; } public void Commit(IFailuresPreprocessor one) { IsActive = false; } public void Cancel() { IsActive = false; } public void Dispose() { }
    }
    public class Stairs : Element
    {
        public List<ElementId> Runs = new List<ElementId>(), Landings = new List<ElementId>(); public int ActualRisersNumber = 20;
        public ICollection<ElementId> GetStairsRuns() { return Runs; } public ICollection<ElementId> GetStairsLandings() { return Landings; }
    }
    public class MultistoryStairs : Element { }
    public class StairsRun : Element
    {
        public Stairs Of; public double BaseElevation, TopElevation; public Stairs GetStairs() { return Of; }
        public IEnumerable<Curve> GetStairsPath() { return new[] { new Curve { A = new XYZ(0, 0, 0), B = new XYZ(1, 0, 0) } }; }
    }
    public class StairsLanding : Element
    {
        public double Thickness = 0.5, BaseElevation; public StairsRun From, To;
        public IEnumerable<Curve> GetFootprintBoundary() { return new[] { new Curve { A = new XYZ(0, 0, 0), B = new XYZ(4, 0, 0) } }; }
        // Revit joins two runs that meet in height and have no landing yet.
        public static bool CanCreateAutomaticLanding(Document doc, ElementId a, ElementId b)
        {
            var one = (StairsRun)doc.GetElement(a); var two = (StairsRun)doc.GetElement(b);
            return one.Of == two.Of && Math.Abs(one.TopElevation - two.BaseElevation) < 0.01 && !one.Of.Landings.Select(i => (StairsLanding)doc.GetElement(i)).Any(l => l.From == one && l.To == two);
        }
        public static IList<ElementId> CreateAutomaticLanding(Document doc, ElementId a, ElementId b)
        {
            var one = (StairsRun)doc.GetElement(a); var made = doc.Add(++doc.Next, new StairsLanding { From = one, To = (StairsRun)doc.GetElement(b), BaseElevation = one.TopElevation });
            one.Of.Landings.Add(made.Id); return new List<ElementId> { made.Id };
        }
    }

    // --- filled regions ---
    public interface IDuplicateTypeNamesHandler { }
    public class CopyPasteOptions { public void SetDuplicateTypeNamesHandler(IDuplicateTypeNamesHandler one) { } }
    public class Color { public bool IsValid = true; public int Red, Green, Blue; }
    public class FillPattern { public bool IsSolidFill; }
    public class FillPatternElement : Element { public bool Solid; public FillPattern GetFillPattern() { return new FillPattern { IsSolidFill = Solid }; } }
    public class FilledRegionType : Element { public ElementId ForegroundPatternId = ElementId.InvalidElementId, BackgroundPatternId = ElementId.InvalidElementId; public Color ForegroundPatternColor = new Color(); public bool IsMasking; public int LineWeight = 1; }
    public class FilledRegion : Element { }
    public class View : Element { public bool IsTemplate, Refuses; public ViewType ViewType; }
    public class ViewPlan : View { } public class View3D : View { } public class ViewSchedule : View { } public class ViewSheet : View { }
    public class Family : Element { public Category FamilyCategory; }
    public class Application { public List<Document> Documents = new List<Document>(); }
    public static class ElementTransformUtils
    {
        public const string No = "Copying one or more elements failed.";
        public static ICollection<ElementId> CopyElements(Document from, ICollection<ElementId> ids, Document to, Transform by, CopyPasteOptions how) { throw new InvalidOperationException(No); }
        public static ICollection<ElementId> CopyElements(View from, ICollection<ElementId> ids, View to, Transform by, CopyPasteOptions how)
        {
            var into = to.Document; if (to.Refuses || into.OwnerFamily.FamilyCategory.Id != new ElementId(BuiltInCategory.OST_DetailComponents)) throw new InvalidOperationException(No);
            var region = from.Document.GetElement(ids.First()); var type = (FilledRegionType)from.Document.GetElement(region.GetTypeId()); var fill = (FillPatternElement)from.Document.GetElement(type.ForegroundPatternId);
            var here = into.Model.Values.OfType<FillPatternElement>().FirstOrDefault(p => p.Name == fill.Name) ?? into.Add(++into.Next, new FillPatternElement { Name = fill.Name, Solid = fill.Solid });
            var came = into.Add(++into.Next, new FilledRegionType { Name = type.Name, ForegroundPatternId = here.Id, IsMasking = type.IsMasking });
            into.Settings.Categories.get_Item(BuiltInCategory.OST_Lines).SubCategories.Add(new Category { Name = "Fine Outline" });
            return new List<ElementId> { into.Add(++into.Next, new FilledRegion { TypeId = came.Id, OwnerViewId = to.Id }).Id };
        }
    }

    public class SubTransaction : IDisposable
    {
        private readonly Document _doc; private Dictionary<string, Element> _model;
        public SubTransaction(Document doc) { _doc = doc; } public void Start() { _model = new Dictionary<string, Element>(_doc.Model); } public void Commit() { } public void RollBack() { _doc.Model = _model; } public void Dispose() { }
    }
    public class Document
    {
        public bool IsWorkshared, IsFamilyDocument, IsLinked; public string Title = "", PathName = ""; public int Next = 900; public Family OwnerFamily; public View ActiveView; public Settings Settings = new Settings();
        public Dictionary<string, Element> Model = new Dictionary<string, Element>();
        public T Add<T>(long id, T one) where T : Element { one.Id = new ElementId(id); one.Document = this; Model[id.ToString()] = one; return one; }
        public Element GetElement(ElementId id) { Element found; return id != null && Model.TryGetValue(id.ToString(), out found) ? found : null; }
        public void Delete(ICollection<ElementId> ids) { foreach (var id in ids) Model.Remove(id.ToString()); }
        public void Regenerate() { }
    }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private IEnumerable<Element> _from;
        public FilteredElementCollector(Document doc) { _from = doc.Model.Values.ToList(); }
        public FilteredElementCollector OfClass(Type type) { _from = _from.Where(e => type.IsInstanceOfType(e)); return this; }
        public FilteredElementCollector OfCategory(BuiltInCategory which) { _from = _from.Where(e => e.Category != null && e.Category.Id == new ElementId(which)); return this; }
        public FilteredElementCollector WhereElementIsNotElementType() { return this; }
        public IList<Element> ToElements() { return _from.ToList(); } public ICollection<ElementId> ToElementIds() { return _from.Select(e => e.Id).ToList(); } public int GetElementCount() { return _from.Count(); }
        public IEnumerator<Element> GetEnumerator() { return _from.GetEnumerator(); } IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
}

namespace HeronThree
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronThree.Stand;
    using Said = System.Collections.Generic.Dictionary<string, object>;

    public static class Cards
    {
        public static Said Number(Document doc, IList<Element> elements, string action, string partition, string toPartition, int startAt, int fromNumber, int toNumber, string reinforcement)
        {
#line 1 "edit-rebar-numbering/fragment.cs"
%(number)s
#line default
            return %(number.said)s;
        }
        public static Said Landing(Document doc, IFailuresPreprocessor editScopeFailures, IList<Element> elements)
        {
#line 1 "add-stairs-landing/fragment.cs"
%(landing)s
#line default
            return %(landing.said)s;
        }
        public static Said Region(Document doc, Application app, string sourceDocumentTitle, string typeName, string newName, IDuplicateTypeNamesHandler duplicateTypes)
        {
#line 1 "copy-filled-region-type/fragment.cs"
%(region)s
#line default
            return %(region.said)s;
        }
    }

    public static class Program
    {
        // Bars: 1 to 3 of no partition, numbered 1, 2, 5; 4 and 5 of P1, numbered 1, 2. With "none is a name": 6 of "none", numbered 7.
        // With "all named" 1 to 3 are of P2.
        static Document Bars(List<string> asked)
        {
            var doc = new Document(); var rebar = new Category { Name = "Structural Rebar", Id = new ElementId(BuiltInCategory.OST_Rebar) }; var numbers = new[] { 1, 2, 5, 1, 2, 7 };
            var named = asked.Remove("all named"); var literal = asked.Remove("none is a name");
            for (var i = 0; i < (literal ? 6 : 5); i++) doc.Add(i + 1, new Bar { Name = "Bar " + (i + 1), Category = rebar, Partition = i == 5 ? "none" : i > 2 ? "P1" : named ? "P2" : "", Number = numbers[i] });
            return doc;
        }
        // Stair 10: runs 11 and 12, no landing. 20: runs 21 and 22 with landing 29. 30: runs 31, 32, 33, no landing. 40: one run. 50 multistory.
        static Document Stair()
        {
            var doc = new Document();
            foreach (var count in new[] { new[] { 10, 2 }, new[] { 20, 2 }, new[] { 30, 3 }, new[] { 40, 1 } })
            {
                var stair = doc.Add(count[0], new Stairs { Name = "Stair" });
                for (var r = count[1]; r >= 1; r--) stair.Runs.Add(doc.Add(count[0] + r, new StairsRun { Of = stair, BaseElevation = (r - 1) * 5, TopElevation = r * 5 }).Id);
            }
            StairsLanding.CreateAutomaticLanding(doc, new ElementId(21L), new ElementId(22L)); doc.Add(50, new MultistoryStairs());
            return doc;
        }
        // The project: Solid Black, Dots and Solid Grey; regions of what is asked are drawn. The family: a plan, and what is asked.
        static Document Project(string drawn)
        {
            var doc = new Document { Title = "Source" }; doc.Add(1, new ViewPlan { Name = "Level 1" }); doc.Add(2, new ViewPlan { Name = "Template", IsTemplate = true });
            var solid = doc.Add(3, new FillPatternElement { Name = "<Solid fill>", Solid = true }); var dots = doc.Add(4, new FillPatternElement { Name = "Dots" });
            doc.Add(5, new FilledRegionType { Name = "Solid Black", ForegroundPatternId = solid.Id }); doc.Add(6, new FilledRegionType { Name = "Dots", ForegroundPatternId = dots.Id }); doc.Add(7, new FilledRegionType { Name = "Solid Grey", ForegroundPatternId = solid.Id });
            var n = 20; foreach (var name in drawn.Split(',').Where(x => x.Length > 0)) doc.Add(++n, new FilledRegion { TypeId = doc.Model.Values.OfType<FilledRegionType>().First(t => t.Name == name).Id, OwnerViewId = new ElementId(1L) });
            return doc;
        }
        static Document FamilyOf(string kind)
        {
            var doc = new Document { Title = "Symbol", IsFamilyDocument = kind != "project" }; doc.Settings.Categories.Add(new Category { Name = "Lines", Id = new ElementId(BuiltInCategory.OST_Lines) });
            doc.OwnerFamily = new Family { FamilyCategory = kind == "detail" ? new Category { Name = "Detail Items", Id = new ElementId(BuiltInCategory.OST_DetailComponents) } : new Category { Name = "Generic Models", Id = new ElementId(-6L) } };
            doc.ActiveView = doc.Add(1, new View3D { Name = "{3D}", ViewType = ViewType.ThreeD }); doc.Add(2, new ViewPlan { Name = "Ref. Level" }); doc.Add(3, new ViewPlan { Name = "A first plan", Refuses = true });
            return doc;
        }

        public static void Main(string[] args)
        {
            foreach (var one in JsonDocument.Parse(File.ReadAllText(args[0])).RootElement.EnumerateArray())
            {
                var asked = one.EnumerateArray().Select(x => x.GetString()).ToList(); Said answer = null; var after = "";
                try
                {
                    if (asked[0] == "number")
                    {
                        var doc = Bars(asked); var picked = asked.Skip(5).Select(n => doc.Model[n]).ToList();
                        try { answer = Cards.Number(doc, picked, asked[1], asked[2], asked[3], int.Parse(asked[4]), 0, 0, "rebar"); }
                        finally { after = string.Join(" ", doc.Model.Values.OfType<Bar>().Select(b => b.Partition + ":" + b.Number)); }
                    }
                    if (asked[0] == "landing")
                    {
                        var doc = Stair(); answer = Cards.Landing(doc, null, asked.Skip(1).Select(n => doc.Model[n]).ToList());
                        after = string.Join(" ", doc.Model.Values.OfType<StairsLanding>().Select(l => l.From.Id + "-" + l.To.Id));
                    }
                    if (asked[0] == "region")
                    {
                        var project = Project(asked[2]); var family = FamilyOf(asked[1]); var app = new Application(); app.Documents.Add(project); app.Documents.Add(family);
                        try { answer = Cards.Region(family, app, "source.rvt", asked[3], asked[4], null); }
                        finally { after = string.Join(" ", family.Model.Values.OfType<FilledRegionType>().Select(t => t.Name)) + "|" + family.Model.Values.OfType<FilledRegion>().Count(); }
                    }
                }
                catch (InvalidOperationException ex) { answer = new Said { { "_threw", ex.Message } }; }
                answer["_after"] = after;
                Console.WriteLine(JsonSerializer.Serialize(answer));
            }
        }
    }
}
"""

NO, KEPT = RUN.REFUSED, RUN.KEPT
SAME = ":1 :2 :5 P1:1 P1:2"


def number(action, partition, *picked, to="(none)", start="0", also=()):
    return ["number", action, partition, to, start] + list(picked) + list(also)


def region(kind="detail", drawn="Solid Black", name="Solid Black", new="none"):
    return ["region", kind, drawn, name, new]


# what is asked: (the case, the outcome word, words the answer holds, words it must not hold, the model after)
CASES = {
    "start the partition with no name at 50": (number("start", "(no partition name)", start="50"), KEPT, ["'changed': 3,", "(no partition name) starts at 50"], [], ":50 :51 :54 P1:1 P1:2"),
    "the same, as none": (number("start", "none", start="50"), KEPT, ["'changed': 3,"], [], ":50 :51 :54 P1:1 P1:2"),
    "the same, as an empty text": (number("start", "", start="50"), KEPT, ["'changed': 3,"], [], ":50 :51 :54 P1:1 P1:2"),
    "a partition really called none wins": (number("start", "none", start="50", also=["none is a name"]), KEPT, ["'changed': 1,", '"none" starts at 50'], [], ":1 :2 :5 P1:1 P1:2 none:50"),
    "one that differs in capitals is not taken for either": (number("start", "None", start="50", also=["none is a name"]), NO, ["differs only in capitals"], [], ":1 :2 :5 P1:1 P1:2 none:7"),
    "no bar without a partition": (number("start", "none", start="50", also=["all named"]), NO, ["No rebar partition is named (no partition name)", '"P1", "P2"'], [], "P2:1 P2:2 P2:5 P1:1 P1:2"),
    "close its gaps": (number("compact", "(No Partition Name)"), KEPT, ["'changed': 1,"], [], ":1 :2 :3 P1:1 P1:2"),
    "give it a name": (number("rename", "none", to="P9"), KEPT, ['(no partition name) is now "P9"'], [], "P9:1 P9:2 P9:5 P1:1 P1:2"),
    "a named one into it": (number("merge", "P1", to="(no partition name)"), KEPT, ['"P1" merged into (no partition name)'], [], ":1 :2 :5 :1 :2"),
    "both into a new one": (number("merge", "(no partition name);P1", to="P9"), KEPT, ["'changed': 5,"], [], "P9:1 P9:2 P9:5 P9:1 P9:2"),
    "a list that ends in ; names one": (number("merge", "P1;", to="P9"), KEPT, ["'changed': 2,"], [], ":1 :2 :5 P9:1 P9:2"),
    "a bar taken out of its partition": (number("move", "none", "4"), KEPT, ["'changed': 1,"], [], ":1 :2 :5 :1 P1:2"),
    "rename with no new name": (number("rename", "P1"), NO, ["rename needs toPartition"], [], SAME),
    "a partition that is not there": (number("start", "Z9", start="50"), NO, ['named "Z9"', '(no partition name), "P1"'], [], SAME),
    "all, for start": (number("start", "all", start="50"), NO, ["taken by compact alone"], [], SAME),
    "a named one, as before": (number("start", "P1", start="50"), KEPT, ["'changed': 2,"], [], ":1 :2 :5 P1:50 P1:51"),

    "the stair itself": (["landing", "10"], KEPT, ["between runs 11 and 12"], ["Nothing was changed"], "21-22 11-12"),
    "its two runs, as before": (["landing", "12", "11"], KEPT, ["between runs 11 and 12"], [], "21-22 11-12"),
    "a stair that has its landing": (["landing", "20"], NO, ["cannot put a landing between any two runs", "run 21 (0 to 1524 mm", "It has 1 landing(s) now"], [], "21-22"),
    "a stair with two places": (["landing", "30"], NO, ["has 2 places for a landing", "run 32 (1524 to 3048 mm"], [], "21-22"),
    "one of those places, by its runs": (["landing", "32", "33"], KEPT, ["between runs 32 and 33"], [], "21-22 32-33"),
    "a stair of one run": (["landing", "40"], NO, ["has 1 run(s), and a landing joins two"], [], "21-22"),
    "a multistory stair": (["landing", "50"], NO, ["A multistory stair is not one stair"], [], "21-22"),
    "one run": (["landing", "11"], NO, ["Select the stair, or the two stair runs"], [], "21-22"),
    "runs of two stairs": (["landing", "11", "22"], NO, ["belong to different stairs"], [], "21-22"),

    "a type a region of which is drawn": (region(), KEPT, ['"Solid Black": foreground "<Solid fill>" (solid fill)', 'copied into "Ref. Level"', 'line style "Fine Outline"'], [], "Solid Black|0"),
    "under a new name": (region(new="My Solid"), KEPT, ['"My Solid": foreground'], [], "My Solid|0"),
    "a type no region of which is drawn": (region(drawn="Dots"), NO, ["no region of it is drawn there", "DRAW_FAMILY_FILLED_REGION", "Types drawn there now: Dots"], [], "|0"),
    "the solid one, by default, that is drawn": (region(drawn="Dots,Solid Grey", name="solid fill"), KEPT, ['"Solid Grey": foreground'], [], "Solid Grey|0"),
    "a 3D family": (region(kind="model"), NO, ["no filled region type in a 3D family (this one is Generic Models)", "Detail Item", "nest it"], [], "|0"),
    "a project in front": (region(kind="project"), NO, ["TRANSFER_PROJECT_STANDARDS"], [], "|0"),
    "a type the project has not": (region(name="Zz"), NO, ['no filled region type called "Zz"'], [], "|0"),
}


def body(bench):
    answers = bench.run(HARNESS, CARDS, [case[0] for case in CASES.values()])
    if answers is None:
        check(False, "the cards' C# builds and runs")
        return
    for (label, (case, word, held, not_held, after)), answer in zip(CASES.items(), answers):
        said = str(answer)
        got = answer.get("_threw") or bench.word(CARDS[case[0]], answer)
        check(got == word, "%s: %s" % (label, word), "%s - %s" % (got, said[:600]))
        for words in held:
            check(words in said, "%s: it says %r" % (label, words), said[:900])
        for words in not_held:
            check(words not in said, "%s: it does not say %r" % (label, words), said[:900])
        check(answer["_after"] == after, "%s: the model after it is %r" % (label, after), answer["_after"])


if __name__ == "__main__":
    sys.exit(RUN.suite("THE NAMELESS PARTITION, THE STAIR ITSELF AND A TYPE ON ITS REGION", body))
