#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
An element counts where it stands, and one left behind says why - ALIGN_ELEMENTS,
OFFSET_ELEMENTS, MOVE_ANNOTATION, MIRROR_ELEMENTS, RENUMBER_SEQUENTIAL and
SET_CATEGORY_VISIBILITY run whole against a stand-in model, and the short rules of
three more cards run alone.

    python tests/test_stands_where_asked.py             # this repository
    python tests/test_stands_where_asked.py <folder>    # another copy of it

WHY THIS EXISTS
---------------
Rows 5b-2459, 5b-2448, 5b-2449 and 5b-2509. A desk whose Elevation from Level is
read-only takes a move without an error and stays where it was; these cards
counted it on the call alone, or gave its id and no reason. A pinned element is
worse: Revit takes the move and refuses it at the end, with every other one.

HOW, AND WHAT IT CANNOT SAY
---------------------------
As tests/test_moved_means_moved.py: each fragment.cs is compiled whole against a
small stand-in whose positions follow only after Regenerate, whose desk takes a
move and stays, and whose SubTransaction really puts the model back. A pinned one
that is tried throws. What Revit itself does is NEEDS-CHECKING Group UT. Exits 3
when .NET is absent or cannot build here, which is NOT a pass.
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


def raw(card):
    with io.open(os.path.join(FRAGMENTS, card, "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
        return handle.read()


def code(card):
    """The C# with every // line out and its spacing flattened."""
    lines = [line for line in raw(card).splitlines() if not line.lstrip().startswith("//")]
    return re.sub(r"\s+", " ", " ".join(lines))


def alone(card):
    """What the card marks as touching no Revit type, or nothing."""
    parts = raw(card).split("// ---- RUN ALONE: begin")[1:]
    return "\n".join(part.split("\n", 1)[1].split("// ---- RUN ALONE: end", 1)[0] for part in parts)


STAND_INS = r"""
namespace HeronStands.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public enum BuiltInCategory { OST_PipeFitting = 1, OST_PipeAccessory, OST_DuctFitting, OST_DuctAccessory }
    public class ElementId
    {
        public static readonly ElementId InvalidElementId = new ElementId(-1);
        private readonly long _value;
        public ElementId(long value) { _value = value; }
        public ElementId(BuiltInParameter which) { _value = -1000 - (long)which; }
        public ElementId(BuiltInCategory which) { _value = -2000000 - (long)which; }
        public override string ToString() { return _value.ToString(System.Globalization.CultureInfo.InvariantCulture); }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other)._value == _value; }
        public override int GetHashCode() { return _value.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public class XYZ
    {
        public readonly double X, Y, Z;
        public static readonly XYZ BasisX = new XYZ(1, 0, 0), BasisY = new XYZ(0, 1, 0), BasisZ = new XYZ(0, 0, 1);
        public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; }
        public double GetLength() { return Math.Sqrt(X * X + Y * Y + Z * Z); }
        public bool IsZeroLength() { return GetLength() < 1e-9; }
        public double DotProduct(XYZ o) { return X * o.X + Y * o.Y + Z * o.Z; }
        public double DistanceTo(XYZ o) { return (this - o).GetLength(); }
        public XYZ Normalize() { return this * (1 / GetLength()); }
        public static XYZ operator +(XYZ a, XYZ b) { return new XYZ(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static XYZ operator -(XYZ a, XYZ b) { return new XYZ(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static XYZ operator *(XYZ a, double by) { return new XYZ(a.X * by, a.Y * by, a.Z * by); }
        public static XYZ operator *(double by, XYZ a) { return a * by; }
    }
    public class Plane
    {
        public XYZ Normal, Origin;
        public static Plane CreateByNormalAndOrigin(XYZ normal, XYZ origin) { return new Plane { Normal = normal, Origin = origin }; }
    }

    public enum CategoryType { Invalid, Model, Annotation, Internal, AnalyticalModel }
    public class Category { public ElementId Id; public string Name; public CategoryType CategoryType = CategoryType.Model; public Category Parent; public bool get_AllowsVisibilityControl(View view) { return true; } }
    public enum BuiltInParameter { INVALID, INSTANCE_ELEVATION_PARAM, RBS_CURVE_HEIGHT_PARAM, RBS_CURVE_DIAMETER_PARAM, RBS_PIPE_DIAMETER_PARAM, RBS_CABLETRAY_HEIGHT_PARAM,
        VIS_GRAPHICS_MODEL, VIS_GRAPHICS_ANNOTATION, VIS_GRAPHICS_ANALYTICAL_MODEL, RBS_PIPING_SYSTEM_TYPE_PARAM, RBS_DUCT_SYSTEM_TYPE_PARAM }
    public enum StorageType { None, Integer, Double, String }
    public class Definition { public string Name = "Mark"; }
    public class InternalDefinition : Definition { public BuiltInParameter BuiltInParameter; }
    public class BindingMap { public bool Contains(Definition one) { return false; } }
    public class Parameter
    {
        // What a card asks to tell two parameters of one name apart (row 5b-3030).
        private static long _made; public ElementId Id = new ElementId(++_made); public bool IsShared; public Guid GUID; public Element Element; public Definition Definition = new InternalDefinition();
        public bool IsReadOnly, HasValue = true, Deaf; public StorageType StorageType; public string Text = ""; public double Number;
        public string AsString() { return StorageType == StorageType.String ? Text : null; }
        public double AsDouble() { return Number; }
        public ElementId AsElementId() { return ElementId.InvalidElementId; }
        public bool Set(ElementId value) { return false; }
        public bool Set(string value) { if (StorageType != StorageType.String) return false; if (!Deaf) Text = value; return true; }
    }

    public class Curve
    {
        public XYZ A, B; public bool IsBound = true;
        public Curve Clone() { return new Curve { A = A, B = B }; }
        public void MakeUnbound() { }
        public XYZ GetEndPoint(int which) { return which == 0 ? A : B; }
        public XYZ Evaluate(double at, bool normalized) { return A + (B - A) * at; }
        public Curve CreateOffset(double by, XYZ about)
        {
            if (Math.Abs(by) > 90) throw new InvalidOperationException("The offset is past the arc's centre.\r\nParameter name: offsetDist");
            var side = new XYZ(-(B - A).Y, (B - A).X, 0).Normalize();
            return new Curve { A = A + side * by, B = B + side * by };
        }
        public double Distance(XYZ point)
        {
            var along = (B - A).Normalize(); var to = point - A;
            return (to - along * to.DotProduct(along)).GetLength();
        }
    }
    public class Location { }
    public class LocationPoint : Location { public Element Of; public XYZ Point { get { return Of.A; } } }
    public class LocationCurve : Location
    {
        public Element Of;
        public Curve Curve { get { return new Curve { A = Of.A, B = Of.B }; } set { Of.Send(value.A, value.B); } }
    }
    public class BoundingBoxXYZ { public XYZ Min, Max; }

    // Way is what a move does to it: "free" goes, "desk" takes it and stays, "half" goes
    // half way, "throws" is refused with a reason.
    public class Element
    {
        public Document Document; public ElementId Id, OwnerViewId = ElementId.InvalidElementId, GroupId = ElementId.InvalidElementId;
        public string Name { get; set; } = "";
        public Category Category; public bool Pinned, ViewSpecific, IsValidObject = true, NoPlace; public string Way = "free";
        public XYZ A, B, NextA, NextB; public double Size;
        public Dictionary<string, List<Parameter>> Held = new Dictionary<string, List<Parameter>>();
        public Location Location { get { return NoPlace ? null : B != null ? (Location)new LocationCurve { Of = this } : new LocationPoint { Of = this }; } }
        public BoundingBoxXYZ get_BoundingBox(View view) { return null; }
        public Parameter get_Parameter(BuiltInParameter which)
        {
            if (which == BuiltInParameter.INSTANCE_ELEVATION_PARAM) return new Parameter { IsReadOnly = Way == "desk" };
            return which == BuiltInParameter.RBS_CURVE_HEIGHT_PARAM && Size > 0 ? new Parameter { StorageType = StorageType.Double, Number = Size } : null;
        }
        public IList<Parameter> GetParameters(string name) { List<Parameter> found; return Held.TryGetValue(name, out found) ? found : new List<Parameter>(); }
        public IList<Parameter> GetOrderedParameters() { return Held.Values.SelectMany(p => p).ToList(); }
        public Parameter get_Parameter(Guid guid) { return null; }
        public IEnumerable Parameters { get { return GetOrderedParameters(); } }
        public Parameter LookupParameter(string name) { return GetParameters(name).FirstOrDefault(); }
        public void Send(XYZ a, XYZ b)
        {
            if (Pinned) throw new InvalidOperationException("a pinned one was tried - Revit would refuse the whole job at commit");
            if (Way == "throws") throw new InvalidOperationException("This one will not move.\r\nParameter name: id");
            var part = Way == "desk" ? 0.0 : Way == "half" ? 0.5 : 1.0;
            NextA = A + (a - A) * part; NextB = B == null ? null : B + (b - B) * part;
        }
    }
    public class ElementType : Element { }
    // MIRROR_ELEMENTS names these since version 5. No case here holds one: a copied run's
    // system is tests/test_copies_keep_their_system.py's.
    [Flags] public enum ConnectorType { End = 1, Curve = 2, Logical = 4, Reference = 8, Surface = 16, Physical = 19 }
    public class Connector
    {
        public Element Owner; public ConnectorType ConnectorType; public List<Connector> AllRefs = new List<Connector>();
        public int Id; public XYZ Origin; public MEPSystem MEPSystem;
        public void DisconnectFrom(Connector other) { }
        public void ConnectTo(Connector other) { }
        public bool IsConnectedTo(Connector other) { return true; }
    }
    public class ConnectorManager { public List<Connector> Connectors = new List<Connector>(); }
    public class MEPSystem : Element { public ElementId GetTypeId() { return ElementId.InvalidElementId; } }
    public class MEPCurve : Element { public ConnectorManager ConnectorManager; public MEPSystem MEPSystem; }
    public class MEPModel { public ConnectorManager ConnectorManager; }
    public class FamilyInstance : Element { public MEPModel MEPModel; }
    public class FabricationPart : Element { public ConnectorManager ConnectorManager; }
    public class InsulationLiningBase : MEPCurve { }
    public class Pipe : MEPCurve { public void SetSystemType(ElementId type) { } }
    public class Duct : MEPCurve { public void SetSystemType(ElementId type) { } }
    public class FlexPipe : MEPCurve { }
    public class FlexDuct : MEPCurve { }
    public class IndependentTag : Element { public XYZ TagHeadPosition { get { return A; } set { Send(value, null); } } }
    public class Dimension : Element { public XYZ Origin { get { return A; } } }
    public class TextNote : Element { public XYZ Coord { get { return A; } } }
    public class View : Element
    {
        public XYZ RightDirection = XYZ.BasisX, UpDirection = XYZ.BasisY, ViewDirection = XYZ.BasisZ;
        public ElementId ViewTemplateId = ElementId.InvalidElementId;
        public HashSet<string> Off = new HashSet<string>();
        // As a template: the rows it lists, and those whose Include box is unticked. Null is one Revit would not read.
        public List<ElementId> Rows = new List<ElementId>(), Unticked = new List<ElementId>();
        public ICollection<ElementId> GetTemplateParameterIds() { return Read(Rows); }
        public ICollection<ElementId> GetNonControlledTemplateParameterIds() { return Read(Unticked); }
        static ICollection<ElementId> Read(List<ElementId> rows) { if (rows == null) throw new InvalidOperationException("not read"); return rows; }
        public bool CanCategoryBeHidden(ElementId id) { return true; }
        public bool GetCategoryHidden(ElementId id) { return Off.Contains(id.ToString()); }
        public void SetCategoryHidden(ElementId id, bool hide)
        {
            if (ViewTemplateId != ElementId.InvalidElementId) throw new InvalidOperationException("The category's visibility cannot be changed in this view.\r\nParameter name: hide");
            if (hide) Off.Add(id.ToString()); else Off.Remove(id.ToString());
        }
    }

    public class Document
    {
        public BindingMap ParameterBindings = new BindingMap();
        public Dictionary<string, Element> Model = new Dictionary<string, Element>();
        public int Kept, PutBack;
        public T Add<T>(long id, T one) where T : Element { one.Id = new ElementId(id); one.Document = this; Model[id.ToString()] = one; return one; }
        public Element GetElement(ElementId id) { Element found; return Model.TryGetValue(id.ToString(), out found) ? found : null; }
        public void Regenerate() { foreach (var one in Model.Values) if (one.NextA != null) { one.A = one.NextA; one.B = one.NextB; one.NextA = one.NextB = null; } }
        public string Said()
        {
            return string.Join(" | ", Model.Values.Where(e => e.A != null).Select(e => string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "{0}:{1:0.#},{2:0.#},{3:0.#}", e.Id, e.A.X * 304.8, e.A.Y * 304.8, e.A.Z * 304.8)).ToArray());
        }
    }
    public static class ElementTransformUtils
    {
        public static void MoveElement(Document doc, ElementId id, XYZ by)
        {
            var one = doc.GetElement(id);
            one.Send(one.A + by, one.B == null ? null : one.B + by);
        }
        public static ICollection<ElementId> MirrorElements(Document doc, ICollection<ElementId> ids, Plane plane, bool copies)
        {
            Func<XYZ, XYZ> over = p => p == null ? null : p - 2 * plane.Normal.DotProduct(p - plane.Origin) * plane.Normal;
            var made = new List<ElementId>();
            foreach (var id in ids)
            {
                var one = doc.GetElement(id);
                if (copies) { made.Add(doc.Add(900 + made.Count, new Element { A = over(one.A), B = over(one.B) }).Id); continue; }
                if (one.NoPlace) continue;
                one.Send(over(one.A), over(one.B));
            }
            return made;
        }
    }
    public class SubTransaction : IDisposable
    {
        private readonly Document _doc; private Dictionary<string, XYZ[]> _was; private bool _open;
        public SubTransaction(Document doc) { _doc = doc; }
        public void Start() { _open = true; _was = _doc.Model.ToDictionary(p => p.Key, p => new[] { p.Value.A, p.Value.B }); }
        public void Commit() { Done(); _doc.Kept++; }
        public void RollBack()
        {
            Done(); _doc.PutBack++;
            foreach (var p in _was) { var one = _doc.Model[p.Key]; one.A = p.Value[0]; one.B = p.Value[1]; one.NextA = one.NextB = null; }
        }
        private void Done() { if (!_open) throw new InvalidOperationException("not open"); _open = false; }
        public void Dispose() { if (_open) RollBack(); }
    }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private IEnumerable<Element> _from;
        public FilteredElementCollector(Document doc) { _from = doc.Model.Values.ToList(); }
        public FilteredElementCollector OfCategoryId(ElementId id) { _from = _from.Where(e => e.Category != null && e.Category.Id == id); return this; }
        public FilteredElementCollector WhereElementIsElementType() { _from = _from.Where(e => e is ElementType); return this; }
        public FilteredElementCollector WhereElementIsNotElementType() { _from = _from.Where(e => !(e is ElementType)); return this; }
        public IEnumerator<Element> GetEnumerator() { return _from.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
}
"""

HARNESS = r"""
namespace HeronStands
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronStands.Stand;

    public static class Cards
    {
        static string Ids(IEnumerable<ElementId> all) { return string.Join(",", all.Select(id => id.ToString()).ToArray()); }
        static string Say(IEnumerable<string> all) { return string.Join(" // ", all.ToArray()); }

        public static object[] Align(Document doc, IList<Element> elements, Element reference, bool alignX, bool alignY, bool alignZ, string edge, double targetZ)
        {
#line 1 "align-elements/fragment.cs"
//%align-elements%
#line default
            return new object[] { aligned, Ids(blocked.Concat(noSize).Concat(notCurveBased)), //%said:align-elements%, refused ?? "" };
        }
        public static object[] Offset(IList<Element> elements, double distance)
        {
#line 1 "offset-elements/fragment.cs"
//%offset-elements%
#line default
            return new object[] { offset, Ids(refused), //%said:offset-elements%, "" };
        }
        public static object[] Annotation(Document doc, IList<Element> elements, XYZ target, string arrange)
        {
#line 1 "move-annotation/fragment.cs"
//%move-annotation%
#line default
            return new object[] { moved.Count, Ids(notMovable), Say(findings), //%no:move-annotation% };
        }
        public static object[] Mirror(Document doc, IList<Element> elements, XYZ planeFrom, XYZ planeTo, bool asCopy)
        {
#line 1 "mirror-elements/fragment.cs"
//%mirror-elements%
#line default
            return new object[] { mirrored, Ids(notMirrored.Concat(notChecked)), Say(findings), //%no:mirror-elements% };
        }
        public static object[] Number(Document doc, IList<Element> elements, string parameterName, string prefix, int startAt, ICollection<string> existingValues, int width)
        {
#line 1 "renumber-sequential/fragment.cs"
//%renumber-sequential%
#line default
            return new object[] { renumbered, Ids(//%notNumbered%.Concat(ambiguous)), //%said:renumber-sequential%, //%no:renumber-sequential% };
        }
        public static object[] Switch(View view, IList<Category> categories, bool visible)
        {
#line 1 "set-category-visibility/fragment.cs"
//%set-category-visibility%
#line default
            return new object[] { changed, "", Say(refused), "" };
        }
    }

    public static class Alone
    {
        public static string[] Height()
        {
//%height%
            return new[] { whyNotHeight(false, false, "Elevation from Level"), whyNotHeight(true, true, "Elevation from Level"), whyNotHeight(true, false, "Offset") };
        }
        public static string[] Sizes()
        {
//%sizes%
            Func<double, double> mm = n => n / 304.8;
            var conduit = new List<double> { mm(21), mm(27), mm(35), mm(41) };
            var tray = new List<double> { mm(100), mm(300) };
            return new[] { hasNoSize("RMC", conduit, mm(40)), hasNoSize("RMC", conduit, mm(10)), hasNoSize("RMC", conduit, mm(60)),
                (listedSize(conduit, mm(41.02)) * 304.8).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture), listedSize(conduit, mm(40)).ToString(),
                traySays(tray, mm(300), "width", new List<string> { "id 1" }), traySays(tray, mm(310), "width", new List<string> { "id 1" }),
                traySays(null, mm(310), "width", new List<string> { "id 1" }) };
        }
        // A wall that runs along X, off its place by the first two numbers, in mm.
        public static string[] Corner()
        {
//%corner%
            Func<double, double, double, string> off = (x, y, give) => endMiss(x, y, 1, 0, give).ToString("0", System.Globalization.CultureInfo.InvariantCulture);
            return new[] { off(100, 0, 400), off(-100, 0, 400), off(100, 0, 0), off(500, 0, 400), off(100, 30, 400), off(6000, 6000, 400) };
        }
    }

    public static class Program
    {
        static XYZ Mm(double x, double y, double z) { return new XYZ(x / 304.8, y / 304.8, z / 304.8); }

        // Desks: 1 free, 2 cannot leave its level, 3 pinned, 4 refused by Revit, 5 goes half way, 6 free, 7 no place.
        // Runs: 11 free, 12 stays, 13 pinned. Notes in view 50: 21 free, 22 pinned; tag 23; dimension 24 stays.
        static Document Made()
        {
            var doc = new Document();
            var desks = new Category { Id = new ElementId(-10), Name = "Furniture" };
            var notes = new Category { Id = new ElementId(-20), Name = "Text Notes", CategoryType = CategoryType.Annotation };
            var ways = new[] { "free", "desk", "free", "throws", "half", "free", "free" };
            for (var n = 1; n <= 7; n++)
            {
                var desk = doc.Add(n, new Element { Way = ways[n - 1], Pinned = n == 3, NoPlace = n == 7, Category = desks, A = Mm(n * 1000, 0, 0) });
                desk.Held["Mark"] = new List<Parameter> { new Parameter { StorageType = StorageType.String, IsReadOnly = n == 2, Deaf = n == 4 } };
                desk.Held["Count"] = new List<Parameter> { new Parameter { StorageType = StorageType.Integer } };
                if (n == 5) desk.Held["Mark"].Add(new Parameter { StorageType = StorageType.String });
            }
            for (var n = 11; n <= 13; n++)
                doc.Add(n, new Element { Way = n == 12 ? "desk" : "free", Pinned = n == 13, Size = 200 / 304.8, Category = desks, A = Mm(0, n * 100, 2700), B = Mm(3000, n * 100, 2700) });
            doc.Add(50, new View { Name = "Plan" });
            var view = new ElementId(50);
            doc.Add(21, new TextNote { Category = notes, ViewSpecific = true, OwnerViewId = view, A = Mm(0, 0, 0) });
            doc.Add(22, new TextNote { Category = notes, ViewSpecific = true, OwnerViewId = view, A = Mm(500, 0, 0), Pinned = true });
            doc.Add(23, new IndependentTag { Category = notes, ViewSpecific = true, OwnerViewId = view, A = Mm(900, 0, 0) });
            doc.Add(24, new Dimension { Category = notes, ViewSpecific = true, OwnerViewId = view, A = Mm(1200, 0, 0), Way = "desk" });
            // Templates: 60 holds both tabs, 61 leaves Annotation to the view, 62 cannot be read, 63 lists neither row.
            Func<List<ElementId>> tabs = () => new List<ElementId> { new ElementId(BuiltInParameter.VIS_GRAPHICS_MODEL), new ElementId(BuiltInParameter.VIS_GRAPHICS_ANNOTATION) };
            doc.Add(60, new View { Name = "Coordination", Rows = tabs() });
            doc.Add(61, new View { Name = "Working", Rows = tabs(), Unticked = new List<ElementId> { new ElementId(BuiltInParameter.VIS_GRAPHICS_ANNOTATION) } });
            doc.Add(62, new View { Name = "Odd", Rows = null, Unticked = null });
            doc.Add(63, new View { Name = "Short" });
            for (var n = 0; n < 4; n++)
                doc.Add(51 + n, new View { Name = "Plan with a template", ViewTemplateId = new ElementId(60 + n) });
            return doc;
        }

        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    var doc = Made();
                    var before = doc.Said();
                    var card = one[0].GetString();
                    var given = one[1].GetString().Split(',').Select(n => doc.Model[n]).ToList();
                    var way = one[2].GetString();
                    object[] said;
                    try
                    {
                        said = card == "align" ? (way == "edge" ? Cards.Align(doc, given, null, false, false, false, "bottom", 3000)
                                                    : Cards.Align(doc, given, new Element { Id = new ElementId(99), A = Mm(0, 0, 900) }, false, false, true, "none", double.NaN))
                            : card == "offset" ? Cards.Offset(given, double.Parse(way, System.Globalization.CultureInfo.InvariantCulture))
                            : card == "annotation" ? Cards.Annotation(doc, given, Mm(4000, 700, 0), way)
                            : card == "mirror" ? Cards.Mirror(doc, given, Mm(0, 0, 0), way == "nowhere" ? Mm(0, 0, 900) : Mm(0, 1000, 0), way == "copy")
                            : card == "number" ? Cards.Number(doc, given, way, "D-", 1, new List<string>(), 0)
                            : card == "number twice" ? new[] { 1, 2 }.Select(n => Cards.Number(doc, given, way, "D-", 1, new List<string>(), 0)).ToList().Last()
                            : Cards.Switch((View)given[0], new List<Category> { way == "sub" ? new Category { Id = new ElementId(700), Name = "Rise", Parent = new Category { Id = new ElementId(-31), Name = "Ducts" } }
                                : way == "import" ? new Category { Id = new ElementId(701), Name = "plan.dwg" }
                                : new Category { Id = new ElementId(-30), Name = "Duct Tags", CategoryType = CategoryType.Annotation } }, false);
                    }
                    catch (Exception failure) { said = new object[] { -1, "", "THREW " + failure.Message, "" }; }
                    Console.WriteLine(JsonSerializer.Serialize(new { count = said[0], left = said[1], words = said[2], no = said[3],
                        same = doc.Said() == before, kept = doc.Kept, putBack = doc.PutBack,
                        marks = string.Join(",", given.Select(e => { var mark = e.LookupParameter("Mark"); return mark == null ? "" : mark.Text; }).ToArray()) }));
                }
            Console.WriteLine(JsonSerializer.Serialize(Alone.Corner()));
            Console.WriteLine(JsonSerializer.Serialize(Alone.Height()));
            Console.WriteLine(JsonSerializer.Serialize(Alone.Sizes()));
            return 0;
        }
    }
}
"""

PINNED = "it is pinned"
# label: (case, how many done, who was not, words in the findings, words in the refusal, model as it was)
CASES = {
    "align up, a desk that stays": (["align", "2", "ref"], 0, "2", "Elevation from Level is read-only", "NOTHING WAS MOVED", True),
    "align up, a free one, one that stays and a pinned one": (["align", "1,2,3", "ref"], 1, "2,3", PINNED, "", False),
    "align up, one that goes half way": (["align", "5", "ref"], 0, "5", "went only part of the way, 450 mm off the line", "", False),
    "align up, one Revit refuses": (["align", "4", "ref"], 0, "4", "Revit refused it - This one will not move", "NOTHING WAS MOVED", True),
    "align up, free ones": (["align", "1,6", "ref"], 2, "", "2 element(s) stand in line", "", False),
    "align by the bottom edge": (["align", "11,12", "edge"], 1, "12", "id 12 did not move, 400 mm off the line", "", None),
    "align by an edge, a desk": (["align", "1", "edge"], 0, "1", "are not runs", "NOTHING WAS MOVED", True),
    "offset, a free run, one that stays and a pinned one": (["offset", "11,12,13", "600"], 1, "12,13", PINNED, "", False),
    "offset, a run that stays": (["offset", "12", "600"], 0, "12", "nothing was kept", "", True),
    "offset, past what Revit can draw": (["offset", "11", "90000"], 0, "11", "The offset is past the arc's centre", "", True),
    "offset 0": (["offset", "11", "0"], 0, "", "moves nothing", "", True),
    "to a point, a note, a tag and a pinned note": (["annotation", "21,22,23", "point"], 2, "22", PINNED, "", False),
    "to a point, the pinned note": (["annotation", "22", "point"], 0, "22", PINNED, PINNED, True),
    "to a point, a dimension that stays": (["annotation", "24", "point"], 0, "24", "square to its own line", "did not move", True),
    "line up on the right, one pinned": (["annotation", "21,22,23", "align right"], 2, "22", PINNED, "", False),
    "a desk is not annotation": (["annotation", "1", "point"], 0, "", "MOVE_ELEMENTS moves a model element", "NOTHING WAS MOVED", True),
    "mirror, two free desks and a pinned one": (["mirror", "1,6,3", "place"], 2, "3", PINNED, "", False),
    "mirror, the pinned one": (["mirror", "3", "place"], 0, "3", PINNED, "NOTHING WAS MIRRORED", True),
    "mirror, one that stays": (["mirror", "2", "place"], 0, "2", "4000 mm from the reflected place", "", True),
    "mirror, one with no place": (["mirror", "1,7", "place"], 1, "7", "no point or line of its own to read", "", False),
    "mirror as a copy, the pinned one with them": (["mirror", "1,3", "copy"], 2, "", "", "", None),
    "mirror about no line": (["mirror", "1", "nowhere"], 0, "", "NOTHING WAS MIRRORED", "two different points", True),
    "number, one read-only": (["number", "1,2,6", "Mark"], 2, "2", "its 'Mark' is read-only", "", True),
    "number, no such parameter": (["number", "1,6", "Zz"], 0, "1,6", "it has no parameter called 'Zz'", "NOTHING WAS RENUMBERED", True),
    "number, not text": (["number", "1", "Count"], 0, "1", "does not hold text", "NOTHING WAS RENUMBERED", True),
    "number, one that keeps its own": (["number", "4", "Mark"], 0, "4", "Revit was given 'D-1' and it reads ''", "NOTHING WAS RENUMBERED", True),
    "number, two of the name": (["number", "5,6", "Mark"], 1, "5", "two parameters called 'Mark'", "", True),
    "number, all": (["number", "1,6", "Mark"], 2, "", "", "", True),
    # Row 5b-2923: the same call sent again writes nothing, and says so.
    "number, twice the same": (["number twice", "1,6", "Mark"], 0, "", "2 had the number asked for already", "", True),
    "switch off, a view with a template": (["switch", "51", ""], 0, "", "view template 'Coordination'", "", True),
    # Row 5b-2871: the template is the reason only when it holds that tab, and Revit's own words come first.
    "switch off, its template holds that tab": (["switch", "51", ""], 0, "", "the template holds V/G Overrides Annotation: switch it in the template", "", True),
    "switch off, its template leaves that tab to the view": (["switch", "52", ""], 0, "",
        "'Working', but the template leaves V/G Overrides Annotation to the view, so it is not the reason", "", True),
    "switch off, a sub-category, on its parent's tab": (["switch", "52", "sub"], 0, "", "the template holds V/G Overrides Model", "", True),
    "switch off, a template that cannot be read": (["switch", "53", ""], 0, "", "'Odd'; whether the template holds this setting was not read", "", True),
    "switch off, a template with no such row": (["switch", "54", ""], 0, "", "'Short'; whether the template holds this setting was not read", "", True),
    "switch off, an imported drawing": (["switch", "51", "import"], 0, "", "'Coordination'; whether the template holds this setting was not read", "", True),
    "switch off, a view with none": (["switch", "50", ""], 1, "", "", "", True),
}
RUN_WHOLE = ("align-elements", "offset-elements", "move-annotation", "mirror-elements", "renumber-sequential", "set-category-visibility")


def build_and_run(tfm, work):
    text = STAND_INS + HARNESS
    for card in RUN_WHOLE:
        # A version before `findings`, or before `refused` in words, is run too, so that it can be seen to FAIL.
        text = text.replace("//%said:" + card + "%", "Say(findings)" if "var findings" in code(card) else '""')
        text = text.replace("//%no:" + card + "%", 'refused ?? ""' if "string refused" in code(card) else '""')
        text = text.replace("//%" + card + "%", raw(card))
    # Before version 7 of renumber-sequential, `refused` was the ids it left out.
    text = text.replace("//%notNumbered%", "notNumbered" if "var notNumbered" in code("renumber-sequential") else "refused")
    text = text.replace("//%height%", alone("place-family-instances")
                        or 'Func<bool, bool, string, string> whyNotHeight = (a, b, c) => "";')
    text = text.replace("//%sizes%", alone("create-mep-runs") if "hasNoSize" in alone("create-mep-runs") else
                        'Func<string, List<double>, double, string> hasNoSize = (a, b, c) => ""; Func<List<double>, double, double> listedSize'
                        ' = (a, b) => 0; Func<List<double>, double, string, List<string>, string> traySays = (a, b, c, d) => "";')
    text = text.replace("//%corner%", alone("copy-elements")
                        or "Func<double, double, double, double, double, double> endMiss = (a, b, c, d, e) => -1;")
    with io.open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as fh:
        fh.write(text)
    with io.open(os.path.join(work, "HeronDelete.csproj"), "w", encoding="utf-8") as fh:
        fh.write(RUNNER.PROJECT % tfm)
    with io.open(os.path.join(work, "cases.json"), "w", encoding="utf-8") as fh:
        json.dump([case[0] for case in CASES.values()], fh)
    out = os.path.join(work, "out")
    built = subprocess.run(["dotnet", "build", work, "-o", out, "--nologo", "-v", "q", "-m:1"],
                           stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    if built.returncode != 0:
        words = (built.stdout or b"").decode("utf-8", "replace")
        print("\n".join("    " + line for line in words.splitlines()[-25:]))
        if not RUNNER.against_the_code(words):
            raise RUNNER.CouldNotBuild()
        return None
    ran = subprocess.run(["dotnet", os.path.join(out, "HeronDelete.dll"), os.path.join(work, "cases.json")],
                         stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    lines = (ran.stdout or b"").decode("utf-8", "replace").splitlines()
    if ran.returncode != 0 or len(lines) != len(CASES) + 3:
        print("\n".join("    " + line for line in lines[-25:]))
        return None
    return [json.loads(line) for line in lines]


# The cards too large to run whole: what has to be in their C#, comments out.
WRITTEN = {
    "arrange-tags": ["Regenerate()", ".Pinned", "RollBack()"],
    "copy-elements": ["Revit took the move of copy ", " mm from its place round the point. Nothing was kept"],
    "flip-elements": ["Regenerate()", "Not one of them could be flipped, so NOTHING WAS CHANGED"],
    "offset-mep-section": ["Regenerate()", "and it reads back wrong: ", "taken back, so nothing was changed."],
    "place-flow-arrows": ["arrow(s) read back pointing another way than the flow", "is STILL on the drawing - delete it",
                          "if (placed > 0) findings.Add(\"'\" + arrowFamilyName + \"' has to be drawn pointing RIGHT in its family"],  # 5b-2812
    "apply-color-fill-scheme": ["Regenerate()", "; it is NOT at the point asked - Revit took the move and the legend stands "],
    "center-room-tags": ["doc.Regenerate();", "it is pinned - unpin it first", "attempt.RollBack()", "which is not loaded"],
    "force-tag-leader-lshape": ["Revit would not free its leader end", "Revit would not place its leader's end and corner", "NOT bent: "],
    "rotate-elements": ["if (element.Pinned)", "it is pinned, so it was not tried", "Revit would not turn it: "],
}


def main():
    print("An element counts where it stands (rows 5b-2459, 5b-2448, 5b-2449, 5b-2509, 5b-2871 and 5b-2923)")
    for card in sorted(WRITTEN):
        missing = [words for words in WRITTEN[card] if words not in code(card)]
        check(not missing, "%s: reads back, and says why - missing %r" % (card, missing))
    check("(pinned)" not in code("rotate-elements"), "rotate-elements no longer calls every refusal pinned")

    # Row 5b-2534: a copy brought back first stood on its original, joined it, and was dragged by the turn.
    copying = code("copy-elements")
    for where, turn, back in (("round a point", "RotateElements(doc, standsAlone, sweepAxisAside,", "MoveElements(doc, standsAlone, new XYZ(-sweepAside, 0, 0))"),
                              ("onto levels", "RotateElements(doc, ownIds, axisAside,", "MoveElements(doc, ownIds, new XYZ(-aside, 0, 0))")):
        check(0 < copying.find(turn) < copying.find(back), "copy-elements, %s: turned while it stands aside, and only then brought back" % where)

    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-stands-")
    try:
        answers = build_and_run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(answers is not None, "the cards' C# builds and answers every case (%s)" % tfm):
        return 1
    for label, answer in zip(CASES, answers):
        _, count, left, words, no, same = CASES[label]
        check(answer["count"] == count and answer["left"] == left, "%s: %d done, not done [%s] - %r" % (label, count, left, answer))
        check(words in answer["words"] and (words or not answer["words"]), "%s: the reason is said" % label)
        check(no in answer["no"] and (no or not answer["no"]), "%s: a refusal is one only when nothing was done" % label)
        if same is not None:
            check(answer["same"] is same and (not same or answer["kept"] == 0 or answer["count"] > 0),
                  "%s: the model is %s" % (label, "as it was" if same else "changed"))
    by = dict(zip(CASES, answers))
    check(by["number, one read-only"]["marks"] == "D-1,,D-2", "a number is not used up on one that cannot take it")

    check(answers[-2] == ["it carries no Elevation from Level to correct that with",
                          "its Elevation from Level is read-only - this family stays on its level",
                          "its Offset does not hold a length"],
          "place-family-instances: a height that is there and read-only is not called missing (row 5b-2448) - %r" % answers[-2])
    check(answers[-3] == ["0", "0", "100", "500", "30", "8485"],
          "copy-elements: a wall's end drawn along its line to a corner is no miss; sideways, too far, or with no corner it is - %r" % answers[-3])
    sizes = answers[-1]
    check(sizes[:3] == ["'RMC' has no 40 mm size - its nearest are 35 and 41 mm", "'RMC' has no 10 mm size - its nearest is 21 mm",
                        "'RMC' has no 60 mm size - its nearest is 41 mm"], "create-mep-runs: the nearest sizes are named (row 5b-2449) - %r" % sizes[:3])
    check(sizes[3:5] == ["41", "0"], "a size within 0.05 mm is the listed one, and any other is none - %r" % sizes[3:5])
    check(sizes[5] == "" and "310 mm" in sizes[6] and "its nearest is 300 mm" in sizes[6] and "could not be read" in sizes[7],
          "a tray at a listed size says nothing, one at another says so, and a list not read says that - %r" % sizes[5:])
    print()
    print("%d FAILED" % len(RUNNER.FAILURES) if RUNNER.FAILURES else "All passed.")
    return 1 if RUNNER.FAILURES else 0


if __name__ == "__main__":
    sys.exit(main())
