#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
PLACE_ACCESSORY_ON_RUN finds the two ends the run goes through on a part with
side ports, and leaves the run alone when there are none - the pair rule run
alone on made-up connectors, then the whole card on a stand-in model.

    python tests/test_through_pair.py

WHY THIS EXISTS
---------------
Rows 5b-2630 and 5b-2631, Revit 2024, 2026-12-28. An alarm check valve has four
pipe connectors: two that the pipe goes through and two trim ports on its side.
Version 7 judged only a part with exactly two free ends. So on a LEVEL pipe the
valve was kept upright with the pipe cut and one half open; on a riser, where it
was joined right, the reply said a trim port's size was the valve's; and a 65
valve joined to a 100 riser was only said to maybe get a transition.

HOW, AND WHAT IT CANNOT SAY
---------------------------
As tests/test_moved_means_moved.py: the card's own C# is compiled against a
small stand-in whose SubTransaction really puts the model back and whose fixed
ports take no size, as that valve's did. It cannot say what Revit reports for a
connector's facing or for a link between two connectors, nor whether Revit
fits a reducer once the card has ended: NEEDS-CHECKING Group UX.

THE LEVEL (row 5b-2905): a valve placed at a point has no level and none can be
given it later. The stand-in's call with a level counts the height FROM it, as
measured on Revit 2024 (a level at 3600, z 3000, landed at 6600). How a real
family takes the level is Group VO's. What is measured is its INSERTION point: in a
family whose origin planes were moved the transform's origin is hundreds of mm away
(1,247 instances measured there), and a valve moved by that leaves the run. Exits 3 when
.NET is absent or cannot build here, which is NOT a pass.

AT POINTS (row 5b-3013): many on one run in one call. The stand-in cuts as Revit does and
gives the new id to either half, since Revit does not always give it to the same one. What
Revit makes of two dampers on one duct is Group VV's.

A second folder of the same shape may be named, to see it fail on older code:
    python tests/test_through_pair.py <folder>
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

FRAGMENT = os.path.join(os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else RUNNER.ROOT, "brain", "fragments", "place-accessory-on-run", "impl", "any", "fragment.cs")

STAND_INS = r"""
namespace HeronPair.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public enum Domain { DomainUndefined, DomainHvac, DomainElectrical, DomainPiping }
    public enum ConnectorProfileType { Invalid, Round, Rectangular, Oval }
    public enum ConnectorType { End, Curve, BlankEnd }
    public enum StructuralType { NonStructural }
    public enum StorageType { None, Integer, Double, String, ElementId }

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
    public class XYZ
    {
        public readonly double X, Y, Z;
        public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; }
        public static XYZ BasisZ { get { return new XYZ(0, 0, 1); } }
        public double GetLength() { return Math.Sqrt(X * X + Y * Y + Z * Z); }
        public double DotProduct(XYZ o) { return X * o.X + Y * o.Y + Z * o.Z; }
        public double DistanceTo(XYZ o) { return (this - o).GetLength(); }
        public XYZ Normalize() { return this * (1 / GetLength()); }
        public XYZ Turned(double by) { return new XYZ(X * Math.Cos(by) - Y * Math.Sin(by), X * Math.Sin(by) + Y * Math.Cos(by), Z); }
        public static XYZ operator +(XYZ a, XYZ b) { return new XYZ(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static XYZ operator -(XYZ a, XYZ b) { return new XYZ(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static XYZ operator *(XYZ a, double by) { return new XYZ(a.X * by, a.Y * by, a.Z * by); }
    }
    public class Curve
    {
        public XYZ A, B;
        public XYZ GetEndPoint(int which) { return which == 0 ? A : B; }
        public XYZ Evaluate(double at, bool normalized) { return A + (B - A) * at; }
    }
    public class Line : Curve { public static Line CreateBound(XYZ a, XYZ b) { return new Line { A = a, B = b }; } }
    public class Location { }
    public class LocationCurve : Location { public Curve Curve { get; set; } }
    public class LocationPoint : Location { public XYZ Point { get; set; } }
    public class Transform { public XYZ BasisZ, Origin; }
    public enum BuiltInParameter { RBS_START_LEVEL_PARAM }

    public class MEPConnectorInfo { public Connector LinkedConnector; }
    public class ConnectorSet : IEnumerable
    {
        public List<Connector> All = new List<Connector>();
        public IEnumerator GetEnumerator() { return All.ToArray().GetEnumerator(); }
    }
    public class ConnectorManager { public ConnectorSet Connectors = new ConnectorSet(); }
    public class Connector
    {
        public int Id; public Element Owner; public Domain Domain;
        public ConnectorType ConnectorType = ConnectorType.End;
        public XYZ Off, Faces; public int Link = -1;
        // A fixed port takes a size and stays as it was, with no error.
        public bool Fixed; public double Half;
        public List<Connector> Refs = new List<Connector>();
        public ConnectorProfileType Shape { get { if (Domain == Domain.DomainElectrical) throw new InvalidOperationException("no shape"); return ConnectorProfileType.Round; } }
        public double Radius
        {
            get { return Half; }
            set
            {
                var part = Owner as FamilyInstance;
                if (part == null || Fixed) return;
                foreach (var c in part.MEPModel.ConnectorManager.Connectors.All) if (!c.Fixed && c.Domain == Domain) c.Half = value;
            }
        }
        public double Width { get { throw new InvalidOperationException("round"); } set { } }
        public double Height { get { throw new InvalidOperationException("round"); } set { } }
        public XYZ Origin
        {
            get
            {
                var run = Owner as MEPCurve;
                if (run != null) return ((LocationCurve)run.Location).Curve.GetEndPoint(Id);
                var part = (FamilyInstance)Owner;
                return part.Point + Off.Turned(part.Angle);
            }
        }
        public Transform CoordinateSystem
        {
            get
            {
                var run = Owner as MEPCurve;
                if (run == null) return new Transform { BasisZ = Faces.Turned(((FamilyInstance)Owner).Angle) };
                var line = ((LocationCurve)run.Location).Curve;
                return new Transform { BasisZ = Id == 0 ? line.A - line.B : line.B - line.A };
            }
        }
        public ConnectorSet AllRefs { get { return new ConnectorSet { All = Refs.ToList() }; } }
        public MEPConnectorInfo GetMEPConnectorInfo()
        {
            return new MEPConnectorInfo { LinkedConnector = Link < 0 ? null
                : ((FamilyInstance)Owner).MEPModel.ConnectorManager.Connectors.All.First(c => c.Id == Link) };
        }
        public void ConnectTo(Connector other)
        {
            if (other.Domain != Domain) throw new InvalidOperationException("The connectors are of different domains.");
            Refs.Add(other); other.Refs.Add(this);
        }
    }
    public class Element
    {
        public ElementId Id; public string Name = ""; public Location Location; public ElementId LevelId = ElementId.InvalidElementId, GroupId = ElementId.InvalidElementId;
        public Category Category { get { return new Category { Name = this is MEPCurve ? GetType().Name + "s" : "Walls" }; } }
        public Parameter get_Parameter(BuiltInParameter which) { return this is MEPCurve ? new Parameter { Of = LevelId } : null; }
    }
    public class Category { public string Name; }
    public class Level : Element { public double ProjectElevation; public double Elevation { get { return ProjectElevation + 999; } } }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        readonly Document _doc; Type _type;
        public FilteredElementCollector(Document doc) { _doc = doc; }
        public FilteredElementCollector OfClass(Type type) { _type = type; return this; }
        public IEnumerator<Element> GetEnumerator() { return _doc.Model.Where(e => _type.IsInstanceOfType(e)).ToList().GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
    public class MEPSystem : Element { }
    public class InsulationLiningBase : Element { }
    public class MEPCurve : Element
    {
        public ConnectorManager ConnectorManager = new ConnectorManager();
        public MEPCurve(long id, Domain domain, XYZ a, XYZ b, double diaMm)
        {
            Id = new ElementId(id);
            Location = new LocationCurve { Curve = Line.CreateBound(a, b) };
            for (var n = 0; n < 2; n++)
                ConnectorManager.Connectors.All.Add(new Connector { Id = n, Owner = this, Domain = domain, Half = diaMm / 2 / 304.8 });
        }
    }
    public class Duct : MEPCurve { public Duct(long id, XYZ a, XYZ b, double dia) : base(id, Domain.DomainHvac, a, b, dia) { } }
    public class Pipe : MEPCurve { public Pipe(long id, XYZ a, XYZ b, double dia) : base(id, Domain.DomainPiping, a, b, dia) { } }
    public class MEPModel { public ConnectorManager ConnectorManager = new ConnectorManager(); }
    public class FamilyInstance : Element
    {
        public MEPModel MEPModel = new MEPModel(); public XYZ Point; public double Angle; public string Way;
        bool Is(string what) { return (Way ?? "").Contains(what); }
        // "moved": the family's origin planes were moved, so its transform's origin is not its insertion point.
        public Transform GetTransform() { return new Transform { Origin = Is("moved") ? Point + new XYZ(469 / 304.8, 711 / 304.8, 0) : Point }; }
        public new Location Location { get { return Is("bare") ? null : new LocationPoint { Point = Point }; } }
    }
    public class Definition { public string Name; }
    public class Parameter
    {
        public ElementId Id = new ElementId(1); public Definition Definition = new Definition { Name = "Type Comments" };
        public StorageType StorageType { get { return StorageType.String; } }
        public double AsDouble() { return 0; } public int AsInteger() { return 0; }
        public ElementId Of; public ElementId AsElementId() { return Of; } public string AsString() { return ""; }
    }
    // One port: x, y, z in mm, the way it faces, its size, fixed or not, its kind, the port it is linked to.
    public class Port { public double[] At; public double[] Faces; public double Dia; public bool Fixed; public string Kind; public int Link; }
    public class FamilySymbol : Element
    {
        // On a level: "" lands right, "off" 50 mm away and moves, "stuck" 50 mm away and stays, "no" is refused.
        // "moved" has its origin planes elsewhere, "bare" has no location point.
        public string Way = ""; public bool IsActive; public List<Port> Ports; public List<Parameter> Parameters = new List<Parameter> { new Parameter() };
        public void Activate() { IsActive = true; }
    }
    public class Application { public double ShortCurveTolerance = 0.8 / 304.8; }
    public class Creator
    {
        public Document Doc;
        public FamilyInstance NewFamilyInstance(XYZ at, FamilySymbol symbol, Level level, StructuralType kind)
        {
            if (symbol.Way == "no") throw new InvalidOperationException("This family is not placed on a level.");
            var made = NewFamilyInstance(at + new XYZ(0, 0, level.ProjectElevation + (symbol.Way.Contains("off") || symbol.Way == "stuck" ? 50 / 304.8 : 0)), symbol, kind);
            made.LevelId = level.Id; made.Way = symbol.Way;
            return made;
        }
        public FamilyInstance NewFamilyInstance(XYZ at, FamilySymbol symbol, StructuralType kind)
        {
            var made = new FamilyInstance { Id = Doc.NextId(), Point = at };
            for (var n = 0; n < symbol.Ports.Count; n++)
            {
                var p = symbol.Ports[n];
                made.MEPModel.ConnectorManager.Connectors.All.Add(new Connector { Id = n + 1, Owner = made, Fixed = p.Fixed, Half = p.Dia / 2 / 304.8,
                    Domain = p.Kind == "duct" ? Domain.DomainHvac : p.Kind == "pipe" ? Domain.DomainPiping : Domain.DomainElectrical,
                    Off = new XYZ(p.At[0] / 304.8, p.At[1] / 304.8, p.At[2] / 304.8), Faces = new XYZ(p.Faces[0], p.Faces[1], p.Faces[2]), Link = p.Link });
            }
            Doc.Model.Add(made);
            return made;
        }
    }
    public class Document
    {
        public List<Element> Model = new List<Element>(); public Application Application = new Application(); public Creator Create;
        long _next = 900;
        public Document() { Create = new Creator { Doc = this }; }
        public ElementId NextId() { return new ElementId(_next++); }
        public Element GetElement(ElementId id) { return Model.FirstOrDefault(e => e.Id == id); }
        public void Regenerate() { }
        public static List<Connector> Of(Element e)
        {
            var run = e as MEPCurve; var part = e as FamilyInstance;
            return run != null ? run.ConnectorManager.Connectors.All : part != null ? part.MEPModel.ConnectorManager.Connectors.All : new List<Connector>();
        }
        public string Said()
        {
            Func<XYZ, string> mm = p => string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0},{1:0},{2:0}", p.X * 304.8, p.Y * 304.8, p.Z * 304.8);
            return string.Join(" | ", Model.Where(e => !(e is Level)).Select(e => e.Id + " " + e.GetType().Name + " " + string.Join(" ", Of(e).Select(c =>
                (c.Off == null || c.Domain != Domain.DomainElectrical ? mm(c.Origin) : "") + (c.Refs.Count > 0 ? ">" + c.Refs[0].Owner.Id : "")).ToArray())).ToArray());
        }
    }
    public class SubTransaction : IDisposable
    {
        readonly Document _doc; bool _open, _ended; List<Element> _all; Dictionary<Connector, Tuple<double, List<Connector>>> _was;
        Dictionary<Element, Tuple<Curve, XYZ, double>> _where;
        public SubTransaction(Document doc) { _doc = doc; }
        public bool HasStarted() { return _open; } public bool HasEnded() { return _ended; }
        public void Start()
        {
            _open = true; _all = _doc.Model.ToList();
            _was = _all.SelectMany(Document.Of).ToDictionary(c => c, c => Tuple.Create(c.Half, c.Refs.ToList()));
            _where = _all.ToDictionary(e => e, e => Tuple.Create(e is MEPCurve ? ((LocationCurve)e.Location).Curve : null,
                e is FamilyInstance ? ((FamilyInstance)e).Point : null, e is FamilyInstance ? ((FamilyInstance)e).Angle : 0));
        }
        public void Commit() { _ended = true; }
        public void RollBack()
        {
            _ended = true; _doc.Model = _all;
            foreach (var p in _was) { p.Key.Half = p.Value.Item1; p.Key.Refs = p.Value.Item2; }
            foreach (var p in _where)
            {
                if (p.Value.Item1 != null) ((LocationCurve)p.Key.Location).Curve = p.Value.Item1;
                var part = p.Key as FamilyInstance; if (part != null) { part.Point = p.Value.Item2; part.Angle = p.Value.Item3; }
            }
        }
        public void Dispose() { }
    }
    // As measured: the original id stays with the SECOND half - or, `Other`, with the first, which Revit does too.
    public static class Breaks
    {
        public static bool Other;
        public static ElementId Cut(Document doc, ElementId id, XYZ at)
        {
            var run = (MEPCurve)doc.GetElement(id); var line = ((LocationCurve)run.Location).Curve;
            var dia = run.ConnectorManager.Connectors.All[0].Half * 2 * 304.8;
            var made = doc.NextId(); var number = long.Parse(made.ToString());
            XYZ a = Other ? at : line.A, b = Other ? line.B : at;
            var piece = run is Duct ? (MEPCurve)new Duct(number, a, b, dia) : new Pipe(number, a, b, dia);
            piece.LevelId = run.LevelId;
            doc.Model.Add(piece);
            // What was joined at the end the new piece takes goes with it.
            var end = Other ? 1 : 0;
            var old = run.ConnectorManager.Connectors.All[end];
            foreach (var other in old.Refs.ToList()) { other.Refs.Remove(old); old.Refs.Remove(other); piece.ConnectorManager.Connectors.All[end].ConnectTo(other); }
            ((LocationCurve)run.Location).Curve = Other ? Line.CreateBound(line.A, at) : Line.CreateBound(at, line.B);
            return made;
        }
    }
    public static class MechanicalUtils { public static ElementId BreakCurve(Document doc, ElementId id, XYZ at) { return Breaks.Cut(doc, id, at); } }
    public static class PlumbingUtils { public static ElementId BreakCurve(Document doc, ElementId id, XYZ at) { return Breaks.Cut(doc, id, at); } }
    public static class ElementTransformUtils
    {
        public static void MoveElement(Document doc, ElementId id, XYZ by) { var one = (FamilyInstance)doc.GetElement(id); if (one.Way != "stuck") one.Point = one.Point + by; }
        public static void RotateElement(Document doc, ElementId id, Line about, double angle) { ((FamilyInstance)doc.GetElement(id)).Angle += angle; }
    }
}
"""

HARNESS = r"""
namespace HeronPair
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronPair.Stand;

    public static class Card
    {
        static string[] Ids(IEnumerable<ElementId> all) { return all.Select(id => id.ToString()).ToArray(); }

        public static object Place(Document doc, IList<Element> elements, FamilySymbol accessorySymbol, double positionAlong, IList<XYZ> points)
        {
            var saidBeforeTheCard = doc.Said();
#line 1 "place-accessory-on-run/fragment.cs"
//%card%
#line default
            return new { placed = Ids(placed), leftSevered = Ids(leftSevered), refused = Ids(refused), refusedWhy, notTurned, notSized,
                notTrimmed, notJoined, sidePorts = //%side%, onLevel = //%level%, atPoints = //%at%, notARun = Ids(notARun),
                stands = doc.Model.OfType<FamilyInstance>().Select(e => string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.#},{1:0.#},{2:0.#} on {3}",
                    e.Point.X * 304.8, e.Point.Y * 304.8, e.Point.Z * 304.8, e.LevelId)).ToArray(), same = saidBeforeTheCard == doc.Said(), after = doc.Said() };
        }
    }

    public static class Alone
    {
        public static string Pair(JsonElement ends)
        {
//%rule%
            var all = ends.EnumerateArray().ToList();
            Func<JsonElement, double[]> three = one => one.ValueKind == JsonValueKind.Null ? null : one.EnumerateArray().Select(v => v.GetDouble()).ToArray();
            var said = throughPair("pipe", all.Select(e => three(e[0]).Select(v => v / 304.8).ToArray()).ToList(), all.Select(e => three(e[1])).ToList(),
                all.Select(e => e[2].GetDouble() / 304.8).ToList(), all.Select(e => e[3].GetInt32()).ToList());
            return said.Item3 == null ? said.Item1 + "," + said.Item2 : "NONE " + said.Item3;
        }
    }

    public static class Program
    {
        public static int Main(string[] args)
        {
            using (var asked = JsonDocument.Parse(File.ReadAllText(args[0])))
            {
                foreach (var one in asked.RootElement.GetProperty("rule").EnumerateArray())
                    Console.WriteLine(JsonSerializer.Serialize(Alone.Pair(one)));
                foreach (var one in asked.RootElement.GetProperty("card").EnumerateArray())
                {
                    var doc = new Document();
                    var id = 1;
                    foreach (var run in one.GetProperty("runs").EnumerateArray())
                    {
                        var v = run.GetProperty("line").EnumerateArray().Select(n => n.GetDouble() / 304.8).ToArray();
                        XYZ a = new XYZ(v[0], v[1], v[2]), b = new XYZ(v[3], v[4], v[5]);
                        var dia = run.GetProperty("dia").GetDouble();
                        doc.Model.Add(run.GetProperty("kind").GetString() == "duct" ? (Element)new Duct(id++, a, b, dia) : new Pipe(id++, a, b, dia));
                        JsonElement group;
                        if (run.TryGetProperty("group", out group)) doc.Model.Last().GroupId = new ElementId(group.GetInt32());
                    }
                    foreach (var wall in Enumerable.Range(0, one.GetProperty("walls").GetInt32())) doc.Model.Add(new Element { Id = new ElementId(60 + wall) });
                    var runs = doc.Model.ToList();
                    if (runs.Any(each => each.GroupId != ElementId.InvalidElementId)) doc.Model.Add(new Element { Id = new ElementId(900), Name = "Toilet pod" });
                    Breaks.Other = one.GetProperty("other").GetBoolean();
                    var points = one.GetProperty("points").EnumerateArray().Select(p => p.EnumerateArray().Select(n => n.GetDouble() / 304.8).ToArray())
                        .Select(p => new XYZ(p[0], p[1], p[2])).ToList();
                    // Levels are 101, 102 ... at these heights; the runs are on `own`, or on none (0).
                    var number = 101;
                    foreach (var height in one.GetProperty("levels").EnumerateArray())
                    { doc.Model.Add(new Level { Id = new ElementId(number), Name = "L" + (number - 100), ProjectElevation = height.GetDouble() / 304.8 }); number++; }
                    foreach (var run in runs) if (one.GetProperty("own").GetInt32() > 0) run.LevelId = new ElementId(one.GetProperty("own").GetInt32());
                    var symbol = new FamilySymbol { Id = new ElementId(500), Name = "Part", Way = one.GetProperty("way").GetString(), Ports = one.GetProperty("ports").EnumerateArray().Select(p => new Port {
                        At = p[0].EnumerateArray().Select(n => n.GetDouble()).ToArray(), Faces = p[1].EnumerateArray().Select(n => n.GetDouble()).ToArray(),
                        Dia = p[2].GetDouble(), Fixed = p[3].GetBoolean(), Kind = p[4].GetString(), Link = p[5].GetInt32() }).ToList() };
                    // A card that throws fails its own case, and the others still answer.
                    object said;
                    var none = new string[0];
                    try { said = Card.Place(doc, runs, symbol, one.GetProperty("along").ValueKind == JsonValueKind.Null ? double.NaN : one.GetProperty("along").GetDouble(), points); }
                    catch (Exception ex)
                    {
                        said = new { placed = none, leftSevered = none, refused = none, refusedWhy = new[] { "THE CARD THREW: " + ex.Message },
                            notTurned = none, notSized = none, notTrimmed = none, notJoined = none, sidePorts = none, onLevel = none, atPoints = none, notARun = none, stands = none, same = false, after = doc.Said() };
                    }
                    Console.WriteLine(JsonSerializer.Serialize(said));
                }
            }
            return 0;
        }
    }
}
"""

NO_RULE = ("Func<string, IList<double[]>, IList<double[]>, IList<double>, IList<int>, Tuple<int, int, string>> throughPair = "
           "(a, b, c, d, e) => Tuple.Create(-1, -1, \"the card has no pair rule\");")

UP, DOWN, EAST, WEST, NORTH, SOUTH = [0, 0, 1], [0, 0, -1], [1, 0, 0], [-1, 0, 0], [0, 1, 0], [0, -1, 0]

# ---- the rule alone: each end is where it is in mm, the way it faces, its size, the end it is linked to.
# label: (ends, what is answered - a pair, or words in the reason)
VALVE = [[[0, 0, -120], DOWN, 100, -1], [[0, 0, 120], UP, 100, -1], [[90, 0, 40], EAST, 50, -1], [[90, 0, -40], EAST, 32, -1]]
CROSS = [[[100, 0, 0], EAST, 80, -1], [[0, 100, 0], NORTH, 80, -1], [[-100, 0, 0], WEST, 80, -1], [[0, -100, 0], SOUTH, 80, -1]]


def linked(ends, *pairs):
    out = [list(end) for end in ends]
    for a, b in pairs:
        out[a][3], out[b][3] = b, a
    return out


RULE = {
    "an alarm check valve": (VALVE, "0,1"),
    "the same, its trim ports first": ([VALVE[3], VALVE[2], VALVE[1], VALVE[0]], "2,3"),
    "two trim ports in line across it": (VALVE[:2] + [[[90, 0, 0], EAST, 50, -1], [[-90, 0, 0], WEST, 50, -1]], "0,1"),
    "the smaller pair first": ([[[90, 0, 0], EAST, 50, -1], [[-90, 0, 0], WEST, 50, -1]] + VALVE[:2], "2,3"),
    "a pair 3 mm off one line": ([[[0, 0, -120], DOWN, 100, -1], [[3, 0, 120], UP, 100, -1], VALVE[2]], "NONE no two of its 3"),
    "two ends that face each other across a gap": ([[[0, 0, -120], UP, 100, -1], [[0, 0, 120], DOWN, 100, -1], VALVE[2]], "NONE no two of its 3"),
    "three ways, none opposite": ([[[100, 0, 0], EAST, 80, -1], [[0, 100, 0], NORTH, 80, -1], [[0, 0, 100], UP, 80, -1]], "NONE no two of its 3"),
    "a way Revit would not give": ([[[0, 0, -120], None, 100, -1], VALVE[1], VALVE[2]], "NONE no two of its 3 pipe ends face opposite ways on one line, "
                                   "so a straight run cannot go through it (Revit would not say which way 1 of them face)"),
    "a cross": (CROSS, "NONE 2 pairs of its 4 pipe ends face opposite ways on one line at the same size (a cross-like part), and the family links none"),
    "a cross, one way linked": (linked(CROSS, (1, 3)), "1,3"),
    "a cross, both ways linked": (linked(CROSS, (1, 3), (0, 2)), "NONE 2 pairs"),
    "a larger pair, the smaller one linked": (linked([[[90, 0, 0], EAST, 50, -1], [[-90, 0, 0], WEST, 50, -1]] + VALVE[:2], (0, 1)), "2,3"),
    "two ends, as before": (VALVE[:2], "0,1"),
    "two ends 30 mm off one line, as before": ([[[0, 0, 0], WEST, 100, -1], [[200, 0, 30], EAST, 100, -1]], "0,1"),
    "two ends, one way not given, as before": ([[[0, 0, -120], None, 100, -1], VALVE[1]], "0,1"),
    "an angle valve": ([[[0, 0, -100], DOWN, 100, -1], [[100, 0, 0], EAST, 100, -1]], "NONE the ways its two pipe ends face are 90 degrees apart"),
    "two ends facing the same way, as before": ([[[0, 0, -120], UP, 100, -1], VALVE[1]], "0,1"),
    "one end": (VALVE[:1], "NONE it has only one pipe connector"),
    "no end": ([], "NONE it has no pipe connector"),
}


# ---- the whole card: where a port is, its way, its size, fixed or not, its kind, the port it is linked to.
def port(at, faces, dia, fixed=True, kind="pipe", link=-1):
    return [at, faces, dia, fixed, kind, link]


def alarm(dia):
    return [port([90, 0, 40], EAST, 50), port([0, 0, -120], DOWN, dia), port([0, 0, 120], UP, dia), port([90, 0, -40], EAST, 32)]


def run(kind, dia, *line):
    return {"kind": kind, "dia": dia, "line": line}


RISER_UP, RISER_DOWN = run("pipe", 100, 0, 0, 0, 0, 0, 1500), run("pipe", 100, 0, 0, 1500, 0, 0, 0)
LEVEL = run("pipe", 100, 0, 0, 0, 0, 3000, 0)
STRAINER = [port([-80, 0, 0], WEST, 50, False), port([80, 0, 0], EAST, 50, False)]
DAMPER = [port([0, 0, 200], UP, 0, True, "electrical"), port([-100, 0, 0], WEST, 250, False, "duct"), port([100, 0, 0], EAST, 250, False, "duct"),
          port([0, 0, 125], UP, 60, True, "duct")]

CARD = {
    "a riser drawn up": ([RISER_UP], alarm(100)),
    "a riser drawn down": ([RISER_DOWN], alarm(100)),
    "a level pipe": ([LEVEL], alarm(100)),
    "the 65 type on a 100 riser": ([RISER_UP], alarm(65)),
    "a strainer on the level pipe": ([LEVEL], STRAINER),
    "a level pipe and a riser in one call": ([LEVEL, run("pipe", 100, 5000, 0, 0, 5000, 0, 1500)], alarm(100)),
    "an angle valve": ([LEVEL], [port([-100, 0, 0], WEST, 100), port([0, 100, 0], NORTH, 100)]),
    "a cross": ([LEVEL], [port([-100, 0, 0], WEST, 100), port([0, 100, 0], NORTH, 100), port([100, 0, 0], EAST, 100), port([0, -100, 0], SOUTH, 100)]),
    "a motorised damper with a sensor port": ([run("duct", 300, 0, 0, 0, 0, 3000, 0)], DAMPER),
    "a pipe valve on a duct": ([run("duct", 100, 0, 0, 0, 0, 3000, 0)], STRAINER),
    "a riser too short for it": ([run("pipe", 100, 0, 0, 0, 0, 0, 200)], alarm(100)),
}

# ---- the level: the runs, the ports, the heights of levels 101, 102 ..., the runs' own level (0 none), what the family
# does on a level; and where it must stand, on which level, and words in onLevel.
HIGH, SLOPED = run("pipe", 50, 0, 0, 6600, 0, 3000, 6600), run("pipe", 50, 0, 0, 6500, 0, 3000, 6700)
UPSTAIRS = run("pipe", 100, 0, 0, 5000, 0, 0, 6500)
LEVELS = {
    "a level pipe on L2": (([HIGH], STRAINER, [0, 3600], 102, ""), "0,1500,6600 on 102", ["L2", "own level"]),
    "a pipe of L1 hung high": (([HIGH], STRAINER, [0, 3600], 101, ""), "0,1500,6600 on 101", ["L1", "own level"]),
    "a riser on L2": (([UPSTAIRS], alarm(100), [0, 3600], 102, ""), "0,0,5750 on 102", ["L2", "own level"]),
    "a sloped pipe on L2": (([SLOPED], STRAINER, [0, 3600], 102, ""), "0,1500,6600 on 102", ["L2", "own level"]),
    "a run with no level": (([HIGH], STRAINER, [0, 3600, 9000], 0, ""), "0,1500,6600 on 102", ["L2", "nearest level at or below"]),
    "no level at or below it": (([HIGH], STRAINER, [9000], 0, ""), "0,1500,6600 on -1", ["NO LEVEL", "none stands at or below"]),
    "one that lands 50 off and moves": (([HIGH], STRAINER, [0, 3600], 102, "off"), "0,1500,6600 on 102", ["L2", "own level"]),
    "one that will not leave its place": (([HIGH], STRAINER, [0, 3600], 102, "stuck"), "0,1500,6600 on -1", ["NO LEVEL", "50 mm off the run"]),
    "one Revit refuses on a level": (([HIGH], STRAINER, [0, 3600], 102, "no"), "0,1500,6600 on -1", ["NO LEVEL", "not placed on a level"]),
    "one with its origin planes moved": (([HIGH], STRAINER, [0, 3600], 102, "moved"), "0,1500,6600 on 102", ["L2", "own level"]),
    "the same, landing 50 off": (([HIGH], STRAINER, [0, 3600], 102, "off moved"), "0,1500,6600 on 102", ["L2", "own level"]),
    "one with no location point, landing 50 off": (([HIGH], STRAINER, [0, 3600], 102, "off bare"), "0,1500,6600 on 102", ["L2", "own level"]),
}


# ---- at points (row 5b-3013): the runs, the part, the points in mm, how far along (None: left out), walls handed in
# beside the runs, and whether Revit gives the new id to the far half instead.
DUCT, BESIDE = run("duct", 300, 0, 0, 3000, 9000, 0, 3000), run("duct", 300, 0, 2000, 3000, 9000, 2000, 3000)
FALL = run("pipe", 50, 0, 0, 3000, 4000, 0, 0)
BOX = [port([-100, 0, 0], WEST, 300, False, "duct"), port([100, 0, 0], EAST, 300, False, "duct")]
ALONG_X = [[2000, 0, 3000], [7000, 0, 3000], [4500, 0, 3000]]


def at(runs, points, part=BOX, along=None, walls=0, other=False):
    return {"runs": runs, "ports": part, "points": points, "along": along, "walls": walls, "other": other}


POINTS = {
    "three walls on one duct": at([DUCT], ALONG_X),
    "the same, the ids the other way round": at([DUCT], ALONG_X, other=True),
    "two ducts, three points": at([DUCT, BESIDE], [[2000, 0, 3000], [2000, 2000, 3000], [7000, 2000, 3000]]),
    "one point on no run": at([DUCT, BESIDE], [[2000, 0, 3000], [4000, 700, 3000], [7000, 0, 3000]]),
    "every point on no run": at([DUCT], [[4000, 700, 3000], [4000, 0, 2500]]),
    "points printed in whole mm": at([FALL], [[1001, 0, 2249], [2999, 0, 751]], STRAINER),
    "a riser": at([run("pipe", 100, 0, 0, 0, 0, 0, 9000)], [[0, 0, 2000], [0, 0, 6500]], alarm(100)),
    "the same point twice": at([DUCT], [[2000, 0, 3000], [2000, 0, 3002]]),
    "two points inside one damper": at([DUCT], [[2000, 0, 3000], [2060, 0, 3000], [7000, 0, 3000]]),
    "at the very end": at([DUCT], [[9000, 0, 3000], [4500, 0, 3000]]),
    "two too near for both": at([DUCT], [[2000, 0, 3000], [2150, 0, 3000]]),
    "both ways to say where": at([DUCT], [[2000, 0, 3000]], along=0.5),
    "neither": at([DUCT], []),
    "walls and no duct": at([], [], along=0.5, walls=3),
    "walls and no duct, by point": at([], [[0, 0, 0]], walls=3),
    "a wall beside the duct": at([DUCT], [[2000, 0, 3000]], walls=1),
    # Row 5b-3054: a run in a model group, and one whose group Revit gives no name of.
    "one duct in a group, one not": at([dict(DUCT, group=900), BESIDE], [], along=0.5),
    "a point on a duct in a group": at([dict(DUCT, group=900), BESIDE], [[2000, 0, 3000], [2000, 2000, 3000]]),
    "a pipe in a group with no name read": at([dict(FALL, group=901)], [], STRAINER, along=0.5),
    "a quarter along": at([DUCT, BESIDE], [], along=0.25, walls=1),
}


def build_and_run(tfm, work, card):
    text = STAND_INS + HARNESS
    parts = card.split("// ---- RUN ALONE: begin (tests/test_through_pair.py)")
    rule = parts[1].split("// ---- RUN ALONE: end", 1)[0] if len(parts) == 2 else NO_RULE
    for key, value in (("//%card%", card), ("//%rule%", rule),
                       ("//%side%", "sidePorts" if "var sidePorts" in card else "new List<string>()"),
                       ("//%level%", "onLevel" if "var onLevel" in card else "new List<string>()"),
                       ("//%at%", "atPoints" if "var atPoints" in card else "new List<string>()")):
        text = text.replace(key, value)
    with io.open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as fh:
        fh.write(text)
    with io.open(os.path.join(work, "HeronDelete.csproj"), "w", encoding="utf-8") as fh:
        fh.write(RUNNER.PROJECT % tfm)
    asked = {"rule": [ends for ends, _ in RULE.values()], "card": [
        {"runs": one[0], "ports": one[1], "levels": one[2], "own": one[3], "way": one[4], "points": [], "along": 0.5, "walls": 0, "other": False}
        for one in [case + ([], 0, "") for case in CARD.values()] + [case for case, _, _ in LEVELS.values()]]
        + [dict(case, levels=[0], own=101, way="") for case in POINTS.values()]}
    with io.open(os.path.join(work, "cases.json"), "w", encoding="utf-8") as fh:
        json.dump(asked, fh)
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
    if ran.returncode != 0 or len(lines) != len(RULE) + len(CARD) + len(LEVELS) + len(POINTS):
        print("\n".join("    " + line for line in lines[-25:]))
        return None
    said = [json.loads(line) for line in lines]
    return dict(zip(RULE, said)), dict(zip(list(CARD) + list(LEVELS) + list(POINTS), said[len(RULE):]))


def says(lines, *words):
    """One line and one only, with every word in it."""
    return len(lines) == 1 and all(word in lines[0] for word in words)


def through(said, count=1):
    return len(said["placed"]) == count and not said["leftSevered"] and not said["notJoined"] and not said["notTrimmed"]


def left_whole(said, *words):
    return said["same"] and not said["placed"] and not said["leftSevered"] and len(said["refused"]) == 1 and says(said["refusedWhy"], *words)


def chain(got):
    """Every end of every piece that is joined to nothing, and how many pieces: a run that is
    whole again but for its accessories has two, however many times it was cut."""
    pieces = [one.split(" ")[1:] for one in got["after"].split(" | ")]
    loose = [end for piece in pieces if piece[0] in ("Duct", "Pipe") for end in piece[1:] if ">" not in end]
    return sorted(loose), sum(piece[0] in ("Duct", "Pipe") for piece in pieces)


def at_points(said):
    print("\nAt points, many on one run (row 5b-3013)")
    for label in ("three walls on one duct", "the same, the ids the other way round"):
        got = said[label]
        check(through(got, 3) and got["stands"] == ["2000,0,3000 on 101", "7000,0,3000 on 101", "4500,0,3000 on 101"] and not got["refused"],
              "%s: %s" % (label, got["stands"] or got["refusedWhy"]))
        check(chain(got) == (["0,0,3000", "9000,0,3000"], 4), "    four pieces, joined all the way through: %s" % (chain(got),))
        check("1900,0,3000" in got["after"] and "2100,0,3000" in got["after"], "    and each piece stops at the damper's face")
        check(len(got["atPoints"]) == 3 and "point 2 (7000, 0, 3000 mm): accessory %s, on run 1, 0 mm" % (got["placed"] + ["?"] * 2)[1] in got["atPoints"][1]
              and "up to 5 mm" in got["atPoints"][0], "    which one stands at which point: %s" % got["atPoints"])
    got = said["two ducts, three points"]
    check(through(got, 3) and "on run 1," in got["atPoints"][0] and "on run 2," in got["atPoints"][2] and chain(got)[1] == 5,
          "two ducts, three points: each on its own duct")
    got = said["one point on no run"]
    check(through(got, 2) and says(got["refusedWhy"], "point 2 (4000, 700, 3000 mm)", "lies on none of the runs", "nearest is run 1", "700 mm away", "5 mm is the most")
          and got["refused"] == ["1"] and "no point lies on 1 of the 2 run(s) handed in, left as they are: 2" in got["atPoints"][-1],
          "one point on no run: the other two are placed, and it is said which - %s" % got["refusedWhy"])
    got = said["every point on no run"]
    check(got["same"] and not got["placed"] and len(got["refused"]) == len(got["refusedWhy"]) == 2, "every point on no run: refused, nothing changed")
    got = said["points printed in whole mm"]
    check(through(got, 2) and "on run 1, 0.2 mm from the point (a point up to 5 mm off" in got["atPoints"][0] and chain(got)[1] == 3,
          "points rounded to whole mm on a steep pipe: put on its line - %s" % got["stands"])
    check("mm from the point - the run lies there now" in got["atPoints"][1],
          "    and the second goes on the piece as it lies after the first, and that is said: %s" % got["atPoints"][1])
    got = said["a riser"]
    check(through(got, 2) and got["stands"] == ["0,0,2000 on 101", "0,0,6500 on 101"] and all(one.startswith("point ") for one in got["notTurned"]),
          "a riser: two, and each line says its point - %s" % got["notTurned"])
    got = said["the same point twice"]
    check(through(got) and says(got["refusedWhy"], "point 2", "same place on run 1 as point 1"), "the same point twice: one, and it is said")
    got = said["two points inside one damper"]
    check(through(got, 2) and says(got["refusedWhy"], "point 2", "accessory this call put in before"), "a point inside a damper just placed: %s" % got["refusedWhy"])
    got = said["at the very end"]
    check(through(got) and says(got["refusedWhy"], "point 1", "an end of the run"), "a point at the very end: refused, the other placed")
    got = said["two too near for both"]
    check(through(got) and says(got["refusedWhy"], "point 2", "turn the half round") and chain(got) == (["0,0,3000", "9000,0,3000"], 2),
          "two too near for both: the first stays whole, the second is put back - %s" % got["refusedWhy"])

    print("\nWhere is said in one way (row 5b-3013)")
    for label, words in (("both ways to say where", "both given"), ("neither", "nothing says where"), ("walls and no duct", "3 Walls and no straight duct or pipe"),
                         ("walls and no duct, by point", "3 Walls and no straight duct or pipe")):
        got = said[label]
        check(got["same"] and got["refused"] and says(got["refusedWhy"], words, "NOTHING WAS PLACED"), "%s: %s" % (label, got["refusedWhy"]))
    check(said["walls and no duct"]["notARun"] == ["60", "61", "62"], "    and the walls are still in notARun")
    got = said["a wall beside the duct"]
    check(through(got) and got["notARun"] == ["60"] and not got["refused"], "a wall beside the duct: the duct is done and the wall is in notARun")
    print("\nA run in a model group is left whole (row 5b-3054)")
    got = said["one duct in a group, one not"]
    check(through(got) and got["refused"] == ["1"] and got["stands"] == ["4500,2000,3000 on 101"] and chain(got)[1] == 3
          and says(got["refusedWhy"], "run 1: this duct was not cut, and nothing on it was changed", "it is in the group 'Toilet pod' (id 900)",
                   "changes this copy of the group alone", "in Edit Group in Revit, or Ungroup it first and ask again"),
          "one duct in a group and one not: the free one is done, the other whole and named - %s" % got["refusedWhy"])
    got = said["a point on a duct in a group"]
    check(through(got) and got["refused"] == ["1"] and says(got["refusedWhy"], "point 1 (2000, 0, 3000 mm)", "'Toilet pod'"),
          "by point: that point is refused and the next is placed - %s" % got["refusedWhy"])
    got = said["a pipe in a group with no name read"]
    check(left_whole(got, "this pipe was not cut", "'(name not read)' (id 901)"), "a group whose name is not read: refused by its id - %s" % got["refusedWhy"])

    got = said["a quarter along"]
    check(through(got, 2) and got["stands"] == ["2250,0,3000 on 101", "2250,2000,3000 on 101"] and got["notARun"] == ["60"] and not got["atPoints"],
          "positionAlong 0.25 on two ducts: as before - %s" % got["stands"])


def main():
    print("Which two ends a run goes through (rows 5b-2630 and 5b-2631)")
    with io.open(FRAGMENT, encoding="utf-8") as handle:
        card = handle.read()
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-pair-")
    try:
        answers = build_and_run(tfm, work, card)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(answers is not None, "the card's C# builds and answers every case (%s)" % tfm):
        return 1
    rule, said = answers

    print("\nThe rule alone")
    for label, (_, wanted) in RULE.items():
        check(rule[label].startswith(wanted), "%s: %s" % (label, rule[label]))

    print("\nThe whole card on the stand-in model")
    for label in ("a riser drawn up", "a riser drawn down"):
        got = said[label]
        check(through(got), "%s: joined to both halves - %s" % (label, got["after"]))
        check(got["notSized"] == [], "    nothing said against its size: %s" % got["notSized"])
        check(says(got["notTurned"], "vertical") and "free end" not in "".join(got["notTurned"]), "    not turned, a riser: %s" % got["notTurned"])
        check(says(got["sidePorts"], "2 side port(s): 50 dia, 32 dia", "left open", got["placed"][0] if got["placed"] else "?"),
              "    its two side ports are named once: %s" % got["sidePorts"])
    got = said["a level pipe"]
    check(left_whole(got, "VERTICAL", "not cut"), "a level pipe: refused, and the pipe whole - %s" % (got["refusedWhy"] or got["after"]))
    got = said["the 65 type on a 100 riser"]
    check(through(got), "the 65 type on a 100 riser: joined, as before")
    check(says(got["notSized"], "NOT EQUAL", "is 100 dia", "is 65 dia", "No reducer stood there") and "50 dia" not in "".join(got["notSized"]),
          "    and the two sizes at the joint are said: %s" % got["notSized"])
    got = said["a strainer on the level pipe"]
    check(through(got) and not got["notSized"] and not got["notTurned"] and not got["sidePorts"],
          "a strainer on the level pipe: turned, sized and joined, nothing to say")
    check("0,1420,0" in got["after"] and "0,1580,0" in got["after"], "    its ends lie along the pipe, and the halves stop at them - %s" % got["after"])
    got = said["a level pipe and a riser in one call"]
    check(through(got) and got["refused"] == ["1"] and says(got["refusedWhy"], "run 1", "VERTICAL"),
          "a level pipe and a riser in one call: the riser done, the level pipe refused")
    check(left_whole(said["an angle valve"], "90 degrees apart", "not cut"), "an angle valve: %s" % said["an angle valve"]["refusedWhy"])
    check(left_whole(said["a cross"], "cross-like", "not cut"), "a cross: %s" % said["a cross"]["refusedWhy"])
    got = said["a motorised damper with a sensor port"]
    check(through(got) and not got["notSized"] and not got["notTurned"], "a motorised damper with a sensor port: turned, sized to the duct and joined")
    check(says(got["sidePorts"], "1 side port(s): 60 dia"), "    only its duct port is named, not the electrical one: %s" % got["sidePorts"])
    check(left_whole(said["a pipe valve on a duct"], "no duct connector"), "a pipe valve on a duct: %s" % said["a pipe valve on a duct"]["refusedWhy"])
    got = said["a riser too short for it"]
    check(left_whole(got, "turn the half round"), "a riser too short for it: refused and put back - %s" % got["refusedWhy"])
    check(got["notTurned"] == [] and got["sidePorts"] == [], "    and nothing is said of a valve that is not there: %s" % got["notTurned"])

    print("\nOn its level, and on the run (row 5b-2905)")
    for label, (_, stands, words) in LEVELS.items():
        got = said[label]
        check(through(got) and got["stands"] == [stands], "%s: %s" % (label, ", ".join(got["stands"]) or got["after"]))
        check(says(got["onLevel"], *words), "    and it says so: %s" % got["onLevel"])
    check(said["a riser too short for it"]["onLevel"] == [], "    no level is named for a valve that was taken back")

    at_points(said)

    print()
    if RUNNER.FAILURES:
        print("FAILED - %d check(s):" % len(RUNNER.FAILURES))
        for what in RUNNER.FAILURES:
            print("  - " + what)
        return 1
    print("All passed.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
