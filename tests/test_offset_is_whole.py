#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
OFFSET_MEP_SECTION does the whole offset: five pieces, four elbows, the
insulation, and the far ends still joined - or nothing at all.

    python tests/test_offset_is_whole.py             # this repository
    python tests/test_offset_is_whole.py <folder>    # another copy of it

WHY THIS EXISTS
---------------
Row 5b-2990. Version 2 moved the stretch, drew two legs, left four open corners and
sent the chat to another tool for the elbows - which would not take what it left.

HOW, AND WHAT IT CANNOT SAY
---------------------------
The card's fragment.cs is compiled whole against a small stand-in and run: a run
with a neighbour at each end, a break that joins its two halves and leaves the new
half bare, an upright duct drawn with its width the other way, and an elbow that
takes a length of each piece and does not complain when there is not enough of it -
the piece only comes out inside out, as Revit does it. SubTransaction really puts
the model back. What Revit itself does is NEEDS-CHECKING Group VU. Exits 3 when .NET
is absent or cannot build here, which is NOT a pass.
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
CARD = os.path.join(ROOT, "brain", "fragments", "offset-mep-section", "impl", "any", "fragment.cs")

STAND_IN = r"""
namespace HeronOffset
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public class ElementId
    {
        public static readonly ElementId InvalidElementId = new ElementId(-1);
        public readonly long V;
        public ElementId(long value) { V = value; }
        public override string ToString() { return V.ToString(); }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other).V == V; }
        public override int GetHashCode() { return V.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public class XYZ
    {
        public readonly double X, Y, Z;
        public static XYZ BasisX = new XYZ(1, 0, 0), BasisY = new XYZ(0, 1, 0), BasisZ = new XYZ(0, 0, 1);
        public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; }
        public double GetLength() { return Math.Sqrt(X * X + Y * Y + Z * Z); }
        public double DotProduct(XYZ o) { return X * o.X + Y * o.Y + Z * o.Z; }
        public XYZ CrossProduct(XYZ o) { return new XYZ(Y * o.Z - Z * o.Y, Z * o.X - X * o.Z, X * o.Y - Y * o.X); }
        public double DistanceTo(XYZ o) { return (this - o).GetLength(); }
        public XYZ Normalize() { return this * (1 / GetLength()); }
        public XYZ Negate() { return this * -1; }
        public static XYZ operator +(XYZ a, XYZ b) { return new XYZ(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static XYZ operator -(XYZ a, XYZ b) { return new XYZ(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static XYZ operator *(XYZ a, double by) { return new XYZ(a.X * by, a.Y * by, a.Z * by); }
        public static XYZ operator /(XYZ a, double by) { return a * (1 / by); }
    }
    public class Curve { }
    public class Line : Curve
    {
        XYZ _a, _b;
        public static Line CreateBound(XYZ a, XYZ b) { if (a.DistanceTo(b) < 0.0085) throw new Exception("too short to draw"); return new Line { _a = a, _b = b }; }
        public static Line Of(XYZ a, XYZ b) { return new Line { _a = a, _b = b }; }
        public XYZ GetEndPoint(int which) { return which == 0 ? _a : _b; }
        public double Length { get { return _a.DistanceTo(_b); } }
        public XYZ Direction { get { return (_b - _a).Normalize(); } }
        public XYZ Evaluate(double at, bool normalized) { return _a + (_b - _a) * at; }
        public double Distance(XYZ p)
        {
            var t = Math.Max(0, Math.Min(Length, (p - _a).DotProduct(Direction)));
            return p.DistanceTo(_a + Direction * t);
        }
    }
    public class Location { }
    public class LocationCurve : Location
    {
        public Element Of;
        public Curve Curve { get { return Line.Of(Of.A, Of.B); } set { Of.A = ((Line)value).GetEndPoint(0); Of.B = ((Line)value).GetEndPoint(1); } }
    }
    public enum BuiltInParameter { INVALID, RBS_DUCT_SYSTEM_TYPE_PARAM, RBS_PIPING_SYSTEM_TYPE_PARAM, RBS_CURVE_WIDTH_PARAM, RBS_CURVE_HEIGHT_PARAM,
        RBS_CURVE_DIAMETER_PARAM, RBS_PIPE_DIAMETER_PARAM, RBS_CABLETRAY_WIDTH_PARAM, RBS_CABLETRAY_HEIGHT_PARAM, RBS_CONDUIT_DIAMETER_PARAM,
        RBS_SYSTEM_NAME_PARAM, RBS_PIPE_SEGMENT_PARAM, ELEM_PARTITION_PARAM, PHASE_CREATED, PHASE_DEMOLISHED, ALL_MODEL_INSTANCE_COMMENTS }
    public enum StorageType { None, Integer, Double, String, ElementId }
    public class Definition { public string Name; }
    public class InternalDefinition : Definition { public BuiltInParameter BuiltInParameter; }
    public class Parameter
    {
        public Element Of; public string Key; public Definition Definition; public bool IsReadOnly;
        object Held { get { object v; return Of.Values.TryGetValue(Key, out v) ? v : null; } }
        public bool HasValue { get { return Held != null; } }
        public StorageType StorageType { get { return Held is double ? StorageType.Double : Held is ElementId ? StorageType.ElementId : StorageType.String; } }
        public double AsDouble() { return (double)Held; }
        public int AsInteger() { return 0; }
        public string AsString() { return Held as string; }
        public ElementId AsElementId() { return Held as ElementId; }
        public bool Set(double v) { Of.Values[Key] = v; return true; }
        public bool Set(int v) { return false; }
        public bool Set(string v) { Of.Values[Key] = v; return true; }
        public bool Set(ElementId v) { Of.Values[Key] = v; return true; }
    }
    public class Category { public string Name; }
    public class DesignOption : Element { public static ElementId GetActiveDesignOptionId(Document doc) { return ElementId.InvalidElementId; } }
    public class Level : Element { }
    public class ElementFilter { }
    public class ElementClassFilter : ElementFilter { public ElementClassFilter(Type of) { } }
    public class LogicalOrFilter : ElementFilter { public LogicalOrFilter(ElementFilter a, ElementFilter b) { } }
    public class IndependentTag : Element { }
    public class Dimension : Element { }

    public class Element
    {
        public Document Document; public ElementId Id, GroupId = ElementId.InvalidElementId, TypeId = ElementId.InvalidElementId;
        public string Name { get; set; } = "";
        public bool Pinned; public DesignOption DesignOption; public Category Category;
        public XYZ A, B, Across; // Across is which way its width lies
        public Dictionary<string, object> Values = new Dictionary<string, object>();
        public ElementId GetTypeId() { return TypeId; }
        public Location Location { get { return A == null ? null : new LocationCurve { Of = this }; } }
        static readonly string[] Sized = { "WIDTH", "HEIGHT", "DIAMETER" };
        public Parameter get_Parameter(BuiltInParameter which)
        {
            var key = which.ToString();
            if (Sized.Any(key.Contains) && !Values.ContainsKey(key)) return null;
            return new Parameter { Of = this, Key = key, Definition = new InternalDefinition { Name = key, BuiltInParameter = which } };
        }
        public Parameter get_Parameter(Definition own) { return new Parameter { Of = this, Key = own.Name, Definition = own }; }
        public IEnumerable Parameters { get { return Values.Keys.Where(k => k.StartsWith("Own ")).Select(k => new Parameter { Of = this, Key = k, Definition = new InternalDefinition { Name = k } }).ToList(); } }
        public IList<ElementId> GetDependentElements(ElementFilter filter) { return Document.Model.Values.Where(e => e is IndependentTag && e.TypeId == Id).Select(e => e.Id).ToList(); }
        public Element Copy() { var c = (Element)MemberwiseClone(); c.Values = new Dictionary<string, object>(Values); return c; }
        public void Back(Element was) { A = was.A; B = was.B; Across = was.Across; Values = new Dictionary<string, object>(was.Values); }
    }
    public enum ConnectorType { End, Curve, Logical }
    public class Transform { public XYZ BasisX; }
    public class Connector
    {
        public Element Owner; public int Id; public ConnectorType ConnectorType = ConnectorType.End;
        public XYZ Origin { get { return Id == 0 ? Owner.A : Id == 1 ? Owner.B : (Owner.A + Owner.B) * 0.5; } }
        public Transform CoordinateSystem { get { return new Transform { BasisX = Owner.Across }; } }
        public string Key { get { return Owner.Id + "/" + Id; } }
        IEnumerable<string> Others { get { return Owner.Document.Links.Where(l => l[0] == Key || l[1] == Key).Select(l => l[0] == Key ? l[1] : l[0]); } }
        public bool IsConnected { get { return Others.Any(); } }
        // Its system and the insulation round it are in here too, as Revit has them.
        public IEnumerable AllRefs { get {
            var all = Others.Select(Owner.Document.At).ToList();
            all.Add(new Connector { Owner = Owner.Document.System, ConnectorType = ConnectorType.Logical });
            var wrap = Owner.Document.Model.Values.OfType<InsulationLiningBase>().FirstOrDefault(i => i.HostElementId == Owner.Id);
            if (wrap != null) all.Add(new Connector { Owner = wrap });
            return all; } }
        public void DisconnectFrom(Connector o)
        {
            if (Owner.Document.Links.RemoveAll(l => (l[0] == Key && l[1] == o.Key) || (l[1] == Key && l[0] == o.Key)) == 0) throw new Exception("not joined");
        }
        public void ConnectTo(Connector o)
        {
            if (Origin.DistanceTo(o.Origin) > 0.001) throw new Exception("the ends are not at one point");
            Owner.Document.Links.Add(new[] { Key, o.Key });
        }
    }
    public class ConnectorManager { public List<Connector> Connectors; }
    public class MEPSystem : Element { }
    public class MEPCurve : Element
    {
        public Level ReferenceLevel { get { return Document.Level; } }
        public ConnectorManager ConnectorManager { get { return new ConnectorManager { Connectors = Enumerable.Range(0, Tapped ? 3 : 2).Select(i => new Connector { Owner = this, Id = i, ConnectorType = i == 2 ? ConnectorType.Curve : ConnectorType.End }).ToList() }; } }
        public bool Tapped, IsPlaceholder;
        public static T Make<T>(Document doc, ElementId type, XYZ a, XYZ b) where T : MEPCurve, new()
        {
            var along = (b - a).Normalize();
            if (a.DistanceTo(b) < 0.0085) throw new Exception("the points are too close");
            return doc.Add(new T { A = a, B = b, TypeId = type, Across = Math.Abs(along.Z) > 0.999 ? XYZ.BasisX : XYZ.BasisZ.CrossProduct(along).Normalize() });
        }
    }
    public class Duct : MEPCurve
    {
        public static Duct Create(Document doc, ElementId system, ElementId type, ElementId level, XYZ a, XYZ b)
        {
            var made = Make<Duct>(doc, type, a, b);
            made.Values["RBS_CURVE_WIDTH_PARAM"] = 1.0; made.Values["RBS_CURVE_HEIGHT_PARAM"] = 1.0; made.Values["RBS_DUCT_SYSTEM_TYPE_PARAM"] = system;
            return made;
        }
    }
    public class Pipe : MEPCurve
    {
        public static Pipe Create(Document doc, ElementId system, ElementId type, ElementId level, XYZ a, XYZ b)
        { var made = Make<Pipe>(doc, type, a, b); made.Values["RBS_PIPE_DIAMETER_PARAM"] = 0.1; made.Values["RBS_PIPING_SYSTEM_TYPE_PARAM"] = system; return made; }
    }
    public class CableTray : MEPCurve
    {
        public XYZ CurveNormal { get { return (B - A).Normalize().CrossProduct(Across); } set { Across = value.CrossProduct((B - A).Normalize()); } }
        public static CableTray Create(Document doc, ElementId type, XYZ a, XYZ b, ElementId level)
        { var made = Make<CableTray>(doc, type, a, b); made.Values["RBS_CABLETRAY_WIDTH_PARAM"] = 1.0; made.Values["RBS_CABLETRAY_HEIGHT_PARAM"] = 0.3; return made; }
    }
    public class Conduit : MEPCurve
    {
        public static Conduit Create(Document doc, ElementId type, XYZ a, XYZ b, ElementId level)
        { var made = Make<Conduit>(doc, type, a, b); made.Values["RBS_CONDUIT_DIAMETER_PARAM"] = 0.1; return made; }
    }
    public class InsulationLiningBase : MEPCurve
    {
        public ElementId HostElementId; public double Thickness;
        public static ICollection<ElementId> Of<T>(Document doc, ElementId host) where T : InsulationLiningBase
        {
            var on = doc.GetElement(host);
            if (on is CableTray || on is Conduit) throw new Exception("this id is no host for insulation");
            return doc.Model.Values.OfType<T>().Where(i => i.HostElementId == host).Select(i => i.Id).ToList();
        }
        public static ICollection<ElementId> GetInsulationIds(Document doc, ElementId host) { return Of<Insulation>(doc, host); }
        public static ICollection<ElementId> GetLiningIds(Document doc, ElementId host) { return Of<DuctLining>(doc, host); }
    }
    public class Insulation : InsulationLiningBase { }
    public class DuctInsulation : Insulation
    { public static DuctInsulation Create(Document doc, ElementId host, ElementId type, double thick) { return doc.Add(new DuctInsulation { HostElementId = host, TypeId = type, Thickness = thick }); } }
    public class PipeInsulation : Insulation
    { public static PipeInsulation Create(Document doc, ElementId host, ElementId type, double thick) { return doc.Add(new PipeInsulation { HostElementId = host, TypeId = type, Thickness = thick }); } }
    public class DuctLining : InsulationLiningBase
    { public static DuctLining Create(Document doc, ElementId host, ElementId type, double thick) { return doc.Add(new DuctLining { HostElementId = host, TypeId = type, Thickness = thick }); } }

    public class FamilySymbol : Element
    {
        public string FamilyName = "Radius Elbow";
        // Never placed yet: Revit refuses an elbow of it until it is switched on.
        public bool IsActive { get { return !Values.ContainsKey("asleep"); } }
        public void Activate() { if (Values.ContainsKey("stuck")) throw new Exception("The symbol cannot be activated."); Values.Remove("asleep"); }
    }
    public enum RoutingPreferenceRuleGroupType { Elbows }
    public class RoutingPreferenceRule { public ElementId MEPPartId; }
    public class RoutingPreferenceManager
    {
        public int Rules = 1;
        public int GetNumberOfRules(RoutingPreferenceRuleGroupType group) { return Rules; }
        public RoutingPreferenceRule GetRule(RoutingPreferenceRuleGroupType group, int which) { return new RoutingPreferenceRule { MEPPartId = new ElementId(3) }; }
    }
    public class MEPCurveType : Element
    {
        public RoutingPreferenceManager RoutingPreferenceManager = new RoutingPreferenceManager();
        public FamilySymbol Elbow { get { return (FamilySymbol)Document.GetElement(new ElementId(3)); } }
        public FamilySymbol Tee, Cross, Tap, Union, Transition, MultiShapeTransition;
    }
    public class MEPModel { public ConnectorManager ConnectorManager; }
    public class FamilyInstance : Element
    { public MEPModel MEPModel { get { return new MEPModel { ConnectorManager = new ConnectorManager { Connectors = Enumerable.Range(0, 2).Select(i => new Connector { Owner = this, Id = i }).ToList() } }; } } }

    public enum CheckoutStatus { OwnedByCurrentUser, OwnedByOtherUser }
    public static class WorksharingUtils
    { public static CheckoutStatus GetCheckoutStatus(Document doc, ElementId id, out string owner) { owner = doc.Held == id.V ? "a colleague" : ""; return owner == "" ? CheckoutStatus.OwnedByCurrentUser : CheckoutStatus.OwnedByOtherUser; } }

    public class Creation
    {
        public Document Doc;
        public FamilyInstance NewElbowFitting(Connector one, Connector two)
        {
            if (!((FamilySymbol)Doc.GetElement(new ElementId(3))).IsActive) throw new Exception("failed to insert elbow.");
            Doc.Asked++;
            if (Doc.ElbowFails == Doc.Asked) throw new Exception("failed to insert elbow.");
            if (one.Origin.DistanceTo(two.Origin) > 0.001) throw new Exception("the connectors are not close enough together");
            var corner = one.Origin;
            // It turns a flat-sided run about one of its sides, and both have to lie the same way.
            Func<Connector, XYZ> away = c => ((c.Id == 0 ? c.Owner.B : c.Owner.A) - corner).Normalize();
            var axis = away(one).CrossProduct(away(two)).Normalize();
            var over = Math.Abs(axis.DotProduct(one.Owner.Across)); var under = Math.Abs(axis.DotProduct(two.Owner.Across));
            if (one.Owner.Values.Count(v => v.Key.Contains("WIDTH")) > 0 && Math.Abs(over - under) > 0.01) throw new Exception("the two are turned against each other");
            var takes = Doc.Takes / 304.8;
            var made = Doc.Add(new FamilyInstance { TypeId = new ElementId(3), Across = one.Owner.Across });
            var a = corner + away(one) * takes; var b = corner + away(two) * takes;
            if (one.Id == 0) one.Owner.A = a; else one.Owner.B = a;
            if (two.Id == 0) two.Owner.A = b; else two.Owner.B = b;
            made.A = a; made.B = b;
            Doc.Links.Add(new[] { one.Key, made.Id + "/0" }); Doc.Links.Add(new[] { two.Key, made.Id + "/1" });
            return made;
        }
    }
    public class Document
    {
        public Dictionary<string, Element> Model = new Dictionary<string, Element>();
        public List<string[]> Links = new List<string[]>();
        public Creation Create; public Level Level; public MEPSystem System; public bool IsWorkshared; public long Held;
        public int Asked, ElbowFails; public double Takes = 150; long _next = 100;
        public Document() { Create = new Creation { Doc = this }; }
        public T Add<T>(T one, long id = 0) where T : Element { one.Id = new ElementId(id == 0 ? _next++ : id); one.Document = this; Model[one.Id.ToString()] = one; return one; }
        public Element GetElement(ElementId id) { Element found; return Model.TryGetValue(id.ToString(), out found) ? found : null; }
        public Connector At(string key) { var at = key.Split('/'); return new Connector { Owner = Model[at[0]], Id = int.Parse(at[1]), ConnectorType = at[1] == "2" ? ConnectorType.Curve : ConnectorType.End }; }
        public void Regenerate() { }
        public string Said()
        {
            return string.Join("|", Model.Values.Where(e => e.A != null).Select(e => e.Id + ":" + e.A.X.ToString("0.000") + "," + e.A.Z.ToString("0.000") + ">" + e.B.X.ToString("0.000") + "," + e.B.Z.ToString("0.000")).ToArray())
                + "#" + string.Join("|", Links.Select(l => l[0] + "-" + l[1]).OrderBy(l => l).ToArray()) + "#" + Model.Count;
        }
        public ElementId Break(ElementId id, XYZ at)
        {
            var run = (MEPCurve)GetElement(id);
            var rest = (MEPCurve)run.Copy(); Add(rest);
            // The new piece is the FIRST half here: which one keeps the id is Revit's business.
            rest.B = at; run.A = at;
            foreach (var l in Links) for (var i = 0; i < 2; i++) if (l[i] == id + "/0") l[i] = rest.Id + "/0";
            Links.Add(new[] { rest.Id + "/1", id + "/0" });
            return rest.Id;
        }
    }
    public static class MechanicalUtils { public static ElementId BreakCurve(Document doc, ElementId id, XYZ at) { return doc.Break(id, at); } }
    public static class PlumbingUtils { public static ElementId BreakCurve(Document doc, ElementId id, XYZ at) { return doc.Break(id, at); } }
    public static class ElementTransformUtils
    {
        public static void RotateElement(Document doc, ElementId id, Line about, double by)
        {
            var e = doc.GetElement(id); var n = about.Direction; var v = e.Across;
            e.Across = v * Math.Cos(by) + n.CrossProduct(v) * Math.Sin(by) + n * (n.DotProduct(v) * (1 - Math.Cos(by)));
        }
    }
    public class SubTransaction : IDisposable
    {
        readonly Document _doc; Dictionary<string, Element> _was, _held; List<string[]> _links; bool _open;
        public SubTransaction(Document doc) { _doc = doc; }
        public void Start() { _open = true; _held = new Dictionary<string, Element>(_doc.Model); _was = _doc.Model.ToDictionary(p => p.Key, p => p.Value.Copy()); _links = _doc.Links.Select(l => new[] { l[0], l[1] }).ToList(); }
        public void Commit() { _open = false; }
        public void RollBack() { _open = false; _doc.Model = _held; foreach (var p in _was) _held[p.Key].Back(p.Value); _doc.Links = _links; }
        public void Dispose() { if (_open) RollBack(); }
    }

    public class Asked
    {
        public string kind { get; set; } public double[] from { get; set; } public double[] to { get; set; } public bool edge { get; set; }
        public double start { get; set; } public double end { get; set; } public double offset { get; set; } public double angle { get; set; }
        public string direction { get; set; } public bool elbows { get; set; } = true; public string state { get; set; } = "";
    }
    public static class Card
    {
        public static object[] Run(Document doc, Element run, double startMm, double endMm, double offsetMm, double angleDegrees, string direction, bool makeElbows)
        {
#line 1 "offset-mep-section/fragment.cs"
//%card%
#line default
            return new object[] { runs, elements, elbows, refused, findings };
        }
    }
    public static class Program
    {
        public static void Main(string[] args)
        {
            foreach (var c in System.Text.Json.JsonSerializer.Deserialize<List<Asked>>(System.IO.File.ReadAllText(args[0])))
            {
                var doc = new Document(); var mm = 304.8;
                doc.Level = doc.Add(new Level(), 1); doc.System = doc.Add(new MEPSystem(), 2);
                doc.Add(new FamilySymbol { Name = "1.5 W" }, 3);
                doc.Add(new Element { Name = "Wrap" }, 4);
                var type = doc.Add(new MEPCurveType { Name = "Plain" }, 5);
                XYZ a = new XYZ(c.from[0], c.from[1], c.from[2]) / mm, b = new XYZ(c.to[0], c.to[1], c.to[2]) / mm;
                MEPCurve run = c.kind == "duct" ? Duct.Create(doc, doc.System.Id, type.Id, doc.Level.Id, a, b)
                    : c.kind == "pipe" ? Pipe.Create(doc, doc.System.Id, type.Id, doc.Level.Id, a, b)
                    : c.kind == "tray" ? CableTray.Create(doc, type.Id, a, b, doc.Level.Id) : (MEPCurve)Conduit.Create(doc, type.Id, a, b, doc.Level.Id);
                if (c.kind == "duct") { run.Values["RBS_CURVE_WIDTH_PARAM"] = 400 / mm; run.Values["RBS_CURVE_HEIGHT_PARAM"] = 200 / mm; }
                if (c.kind == "pipe") run.Values["RBS_PIPE_DIAMETER_PARAM"] = 80 / mm;
                if (c.edge) run.Across = (b - a).Normalize().CrossProduct(run.Across);
                if (c.state == "rolled") run.Across = (run.Across + (b - a).Normalize().CrossProduct(run.Across)).Normalize();
                run.Values["ALL_MODEL_INSTANCE_COMMENTS"] = "riser 4"; run.Values["Own Zone"] = "Z2";
                if (c.kind == "duct") { DuctInsulation.Create(doc, run.Id, new ElementId(4), 25 / mm); DuctLining.Create(doc, run.Id, new ElementId(4), 10 / mm); }
                if (c.kind == "pipe") PipeInsulation.Create(doc, run.Id, new ElementId(4), 25 / mm);
                var first = doc.Add(new FamilyInstance { A = a, B = a, Across = run.Across }, 11); var last = doc.Add(new FamilyInstance { A = b, B = b, Across = run.Across }, 12);
                doc.Links.Add(new[] { first.Id + "/0", run.Id + "/0" }); doc.Links.Add(new[] { run.Id + "/1", last.Id + "/0" });
                doc.Add(new IndependentTag { TypeId = run.Id }, 13);
                if (c.state == "tapped") { run.Tapped = true; var tap = doc.Add(new FamilyInstance { A = a, B = a }, 14); doc.Links.Add(new[] { run.Id + "/2", tap.Id + "/0" }); }
                if (c.state == "pinned") run.Pinned = true;
                if (c.state == "grouped") { run.GroupId = doc.Add(new Element { Name = "Toilet pod" }, 9).Id; run.Pinned = true; }
                if (c.state == "borrowed") { doc.IsWorkshared = true; doc.Held = run.Id.V; }
                if (c.state == "neighbour") { doc.IsWorkshared = true; doc.Held = 12; }
                if (c.state == "no rule") type.RoutingPreferenceManager.Rules = 0;
                if (c.state.StartsWith("asleep")) doc.GetElement(new ElementId(3)).Values["asleep"] = "yes";
                if (c.state == "asleep, stuck") doc.GetElement(new ElementId(3)).Values["stuck"] = "yes";
                if (c.state == "no elbow") doc.ElbowFails = 1;
                if (c.state == "third fails") doc.ElbowFails = 5;
                var was = doc.Said();
                var got = Card.Run(doc, run, c.start, c.end, c.offset, c.angle, c.direction, c.elbows);
                var pieces = (List<Element>)got[0]; var elbows = (List<Element>)got[2];
                Func<XYZ, double[]> say = p => new[] { Math.Round(p.X * mm, 1), Math.Round(p.Y * mm, 1), Math.Round(p.Z * mm, 1) };
                Func<Element, string, bool> has = (e, what) => { object v; return e.Values.TryGetValue(what, out v) && (string)v != ""; };
                Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new {
                    pieces = pieces.Select(e => new[] { say(e.A), say(e.B) }).ToArray(), same = ((List<Element>)got[1]).SequenceEqual(pieces),
                    across = pieces.Select(e => new[] { Math.Round(Math.Abs(e.Across.X), 2), Math.Round(Math.Abs(e.Across.Y), 2), Math.Round(Math.Abs(e.Across.Z), 2) }).ToArray(),
                    elbows = elbows.Count, links = doc.Links.Count, asWas = doc.Said() == was,
                    startHeld = pieces.Count > 0 && doc.Links.Any(l => l.Contains("11/0") && l.Any(k => k.StartsWith(pieces[0].Id + "/"))),
                    endHeld = pieces.Count > 0 && doc.Links.Any(l => l.Contains("12/0") && l.Any(k => k.StartsWith(pieces[4].Id + "/"))),
                    wrapped = pieces.Concat(elbows).Count(e => doc.Model.Values.OfType<Insulation>().Count(i => i.HostElementId == e.Id && Math.Abs(i.Thickness * mm - 25) < 0.01) == 1),
                    lined = pieces.Concat(elbows).Count(e => doc.Model.Values.OfType<DuctLining>().Count(i => i.HostElementId == e.Id) == 1),
                    noted = pieces.Count(e => has(e, "ALL_MODEL_INSTANCE_COMMENTS") && has(e, "Own Zone")),
                    refused = (List<string>)got[3], findings = (List<string>)got[4] }));
            }
        }
    }
}
"""

ALONG = dict(kind="duct", start=3000, end=6000, offset=500, angle=90, direction="", **{"from": [0, 0, 3000], "to": [10000, 0, 3000]})


def asked(**over):
    return dict(ALONG, **over)


def slope(per_cent):
    return [10000, 0, 3000 - 100.0 * per_cent]


# What is asked, and - where it works - the five pieces' centre lines before the elbows take their share.
WORKS = [
    ("a flat duct up, 90", asked(), [(0, 0, 3000), (3000, 0, 3000), (3000, 0, 3500), (6000, 0, 3500), (6000, 0, 3000), (10000, 0, 3000)]),
    ("a duct on edge down, 90", asked(edge=True, offset=-600), [(0, 0, 3000), (3000, 0, 3000), (3000, 0, 2400), (6000, 0, 2400), (6000, 0, 3000), (10000, 0, 3000)]),
    ("a flat duct up, 45", asked(angle=45), [(0, 0, 3000), (3000, 0, 3000), (3500, 0, 3500), (5500, 0, 3500), (6000, 0, 3000), (10000, 0, 3000)]),
    ("a flat duct left, 90", asked(direction="Left"), [(0, 0, 3000), (3000, 0, 3000), (3000, 500, 3000), (6000, 500, 3000), (6000, 0, 3000), (10000, 0, 3000)]),
    ("a falling pipe down, 45", asked(kind="pipe", to=slope(1), offset=-500, angle=45), None),
    ("a pipe up, 30, distances the other way round", asked(kind="pipe", start=6000, end=3000, angle=30),
     [(0, 0, 3000), (3000, 0, 3000), (3866, 0, 3500), (5134, 0, 3500), (6000, 0, 3000), (10000, 0, 3000)]),
    ("a pipe riser east", asked(kind="pipe", to=[0, 0, 13000], direction="east"),
     [(0, 0, 3000), (0, 0, 6000), (500, 0, 6000), (500, 0, 9000), (0, 0, 9000), (0, 0, 13000)]),
    ("a duct riser north", asked(to=[0, 0, 13000], direction="north"),
     [(0, 0, 3000), (0, 0, 6000), (0, 500, 6000), (0, 500, 9000), (0, 0, 9000), (0, 0, 13000)]),
    ("a cable tray up, 90", asked(kind="tray"), [(0, 0, 3000), (3000, 0, 3000), (3000, 0, 3500), (6000, 0, 3500), (6000, 0, 3000), (10000, 0, 3000)]),
    ("a cable tray right, 45", asked(kind="tray", direction="right", angle=45),
     [(0, 0, 3000), (3000, 0, 3000), (3500, -500, 3000), (5500, -500, 3000), (6000, 0, 3000), (10000, 0, 3000)]),
    ("a conduit down, 45", asked(kind="conduit", offset=-500, angle=45),
     [(0, 0, 3000), (3000, 0, 3000), (3500, 0, 2500), (5500, 0, 2500), (6000, 0, 3000), (10000, 0, 3000)]),
    ("an elbow never placed yet", asked(state="asleep"), [(0, 0, 3000), (3000, 0, 3000), (3000, 0, 3500), (6000, 0, 3500), (6000, 0, 3000), (10000, 0, 3000)]),
    ("a tray's elbow never placed yet", asked(kind="tray", state="asleep"), None),
    ("the shortest offset it named", asked(offset=303), [(0, 0, 3000), (3000, 0, 3000), (3000, 0, 3303), (6000, 0, 3303), (6000, 0, 3000), (10000, 0, 3000)]),
]
# What is asked, and words of the refusal. Nothing may have changed.
REFUSED = [
    ("a leg too short", asked(offset=250), "the shortest offset that works at 90 degrees is 303 mm"),
    ("a leg too short, 45", asked(offset=200, angle=45), "the shortest offset that works at 45 degrees is 215 mm"),
    ("a stretch too short", asked(end=3200), "make the two distances at least 303 mm apart"),
    ("a corner too near the start", asked(start=100), "start at 153 mm or more"),
    ("a corner too near the end", asked(end=9900), "end at 9847 mm or less"),
    ("no Elbows rule", asked(state="no rule"), "has NO Elbows rule in its Routing Preferences"),
    ("no elbow at this angle", asked(state="no elbow"), "on a trial with room to spare - failed to insert elbow."),
    ("an elbow Revit will not switch on", asked(state="asleep, stuck"),
     "Never placed yet in this model: 'Radius Elbow: 1.5 W' (Revit would not switch it on - The symbol cannot be activated). Nothing was changed."),
    ("the third elbow fails", asked(state="third fails"), "Revit would not build the elbow between"),
    ("past the end", asked(end=12000), "does not fall inside the run, which is 10000 mm long"),
    ("something joined in the stretch", asked(state="tapped"), "torn off when it moves"),
    ("pinned", asked(state="pinned"), "is pinned. Unpin it"),
    ("in a group", asked(state="grouped"), "was not offset, and nothing on it was changed: it is in the group 'Toilet pod' (id 9), and a cut from outside"),
    ("borrowed", asked(state="borrowed"), "is held by a colleague"),
    ("its neighbour borrowed", asked(state="neighbour"), "12 is held by a colleague"),
    ("rolled", asked(state="rolled"), "rolled about its own line"),
    ("a riser up", asked(to=[0, 0, 13000]), "Say where it goes with direction"),
    ("a direction it does not know", asked(direction="sideways"), "is not a direction this knows"),
    ("a direction and a minus", asked(direction="left", offset=-500), "without the minus sign"),
    ("east along the run", asked(direction="east"), "does not cross east squarely"),
    ("an offset in metres", asked(offset=0.5), "The offset is in millimetres"),
    ("5 degrees", asked(angle=5), "any angle from 10 to 90"),
]
OPEN = ("no elbows asked for", asked(elbows=False, offset=250))


def run_all(tfm, work):
    with io.open(CARD, encoding="utf-8") as handle:
        text = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n" + STAND_IN.replace("//%card%", handle.read())
    with io.open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as fh:
        fh.write(text)
    with io.open(os.path.join(work, "HeronDelete.csproj"), "w", encoding="utf-8") as fh:
        fh.write(RUNNER.PROJECT % tfm)
    with io.open(os.path.join(work, "cases.json"), "w", encoding="utf-8") as fh:
        json.dump([c[1] for c in WORKS + REFUSED + [OPEN]], fh)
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
    if ran.returncode != 0 or len(lines) != len(WORKS) + len(REFUSED) + 1:
        print("\n".join("    " + line for line in lines[-25:]))
        return None
    return [json.loads(line) for line in lines]


def length(a, b):
    return sum((q - p) ** 2 for p, q in zip(a, b)) ** 0.5


def main():
    print("An offset is one whole job (row 5b-2990)")
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-offset-")
    try:
        answers = run_all(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(answers is not None, "the card's C# builds and answers every case (%s)" % tfm):
        return 1

    print("1. What it does")
    for (label, given, corners), got in zip(WORKS, answers):
        if not check(got["elbows"] == 4 and len(got["pieces"]) == 5 and got["same"] and not got["refused"],
                     "%s: five pieces and four elbows - %r" % (label, got["refused"])):
            continue
        check(got["startHeld"] and got["endHeld"] and got["links"] == 10, "%s: both far ends and all eight elbow ends are joined" % label)
        if corners:
            want = [length(corners[i], corners[i + 1]) - (150 if i in (0, 4) else 300) for i in range(5)]
            have = [length(*piece) for piece in got["pieces"]]
            check(all(abs(w - h) < 1.0 for w, h in zip(want, have)), "%s: each piece is as long as its corners less its elbows - %r" % (label, have))
        check(got["noted"] == 5, "%s: comments and project parameters are on all five" % label)
        if given["kind"] in ("duct", "pipe"):
            check(got["wrapped"] == 9, "%s: the insulation is on all nine, once - %d" % (label, got["wrapped"]))
        if given["kind"] == "duct":
            check(got["lined"] == 9, "%s: and the lining" % label)
        said = " ".join(got["findings"])
        check("Its five pieces: " in said and "Its four elbows: " in said and "'Radius Elbow: 1.5 W'" in said
              and "FIT_MEP_JOINTS" not in said, "%s: the reply names all nine and sends nobody on" % label)
    for label in ("an elbow never placed yet", "a tray's elbow never placed yet"):
        got = answers[[case[0] for case in WORKS].index(label)]
        check("Never placed yet in this model: 'Radius Elbow: 1.5 W' (switched on first)." in " ".join(got["findings"]), "%s: and it is said (row 5b-3099)" % label)
    by = dict((case[0], got) for case, got in zip(WORKS + REFUSED + [OPEN], answers))
    check(by["a flat duct up, 90"]["across"][1] == [0, 1, 0], "an upright leg's width lies as the flat duct's does")
    check(by["a duct on edge down, 90"]["across"][1] == [1, 0, 0], "and on a duct on edge, along the run")
    check(by["a cable tray up, 90"]["across"][1] == [0, 1, 0], "a tray's leg opens the way the tray does")
    check(any("falls 1 %" in one for one in by["a falling pipe down, 45"]["findings"]), "a falling run says it still falls")
    pieces = by["a falling pipe down, 45"]["pieces"]
    check(abs((pieces[2][0][2] - pieces[2][1][2]) / (pieces[2][1][0] - pieces[2][0][0]) - 0.01) < 0.001, "and the moved stretch falls as much")
    check(any("1 tag(s) or dimension(s) were on the run: 1 are there still" in one for one in by["a flat duct up, 90"]["findings"]),
          "the tag on it is counted")

    print("2. What it refuses, with nothing changed")
    for (label, given, words), got in zip(REFUSED, answers[len(WORKS):]):
        check(len(got["refused"]) == 1 and words in got["refused"][0], "%s: %r" % (label, got["refused"]))
        check(got["asWas"] and not got["pieces"] and not got["elbows"] and got["findings"] == got["refused"], "%s: the model is as it was" % label)

    print("3. Without the elbows, as before")
    got = answers[-1]
    check(len(got["pieces"]) == 5 and got["elbows"] == 0 and got["links"] == 2 and got["wrapped"] == 5
          and any("FIT_MEP_JOINTS on `elements`" in one for one in got["findings"]), "five pieces, four open corners, and the next step by its right name")

    if RUNNER.FAILURES:
        print("\n%d FAILED" % len(RUNNER.FAILURES))
        return 1
    print("\nAll of it holds. NONE OF THIS IS A RUN IN REVIT.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
