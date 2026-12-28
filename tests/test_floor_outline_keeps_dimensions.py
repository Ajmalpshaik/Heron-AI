#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A floor somebody has dimensioned takes a new outline - EDIT_FLOOR_BOUNDARY, run
whole against a stand-in floor.

    python tests/test_floor_outline_keeps_dimensions.py             # this repository
    python tests/test_floor_outline_keeps_dimensions.py <folder>    # another copy of it

WHY THIS EXISTS
---------------
Row 5b-2576. The card deleted every line of the old outline and drew new ones. With
one dimension across two edges Revit asked about it in a box nobody can answer, and
the whole job was put back: a dimensioned floor could not be given a new outline.
Now a straight edge keeps its line and is moved, an edge that did not change is not
touched, and a dimension that would not survive is named before anything is done.

HOW, AND WHAT IT CANNOT SAY
---------------------------
fragment.cs is compiled whole against a small stand-in, on the runner of
tests/test_delete_reply.py. The stand-in does what was SEEN on Revit 2024: a commit
that loses an edge a dimension measures to is put back, and a line given a new curve
along the way it already runs does not move and says nothing. One case drags the
next line along when one is moved, one has a line that will not move. What Revit
itself does with fewer edges, holes, arcs and ceilings is NEEDS-CHECKING. Exits 3
when .NET is absent or cannot build here, which is NOT a pass.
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
CARD = os.path.join(ROOT, "brain", "fragments", "edit-floor-boundary", "impl", "any", "fragment.cs")

STAND_INS = r"""
namespace HeronOutline.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public enum BuiltInCategory { OST_WeakDims = -7, OST_Constraints = -8, OST_Dimensions = -9 }
    public class ElementId
    {
        public static readonly ElementId InvalidElementId = new ElementId(-1);
        private readonly long _value;
        public ElementId(long value) { _value = value; }
        public ElementId(BuiltInCategory category) { _value = (long)category; }
        public override string ToString() { return _value.ToString(); }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other)._value == _value; }
        public override int GetHashCode() { return _value.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public class XYZ
    {
        public readonly double X, Y, Z;
        public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; }
        public double DistanceTo(XYZ o) { var d = this - o; return Math.Sqrt(d.X * d.X + d.Y * d.Y + d.Z * d.Z); }
        public XYZ Normalize() { return this * (1 / DistanceTo(new XYZ(0, 0, 0))); }
        public static XYZ operator +(XYZ a, XYZ b) { return new XYZ(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static XYZ operator -(XYZ a, XYZ b) { return new XYZ(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static XYZ operator *(XYZ a, double by) { return new XYZ(a.X * by, a.Y * by, a.Z * by); }
    }
    public class UV
    {
        public readonly double U, V;
        public UV(double u, double v) { U = u; V = v; }
        public static UV operator +(UV a, UV b) { return new UV(a.U + b.U, a.V + b.V); }
        public static UV operator *(UV a, double by) { return new UV(a.U * by, a.V * by); }
    }
    public class BoundingBoxUV { public UV Min, Max; }
    public class Plane { public XYZ Normal = new XYZ(0, 0, 1), Origin = new XYZ(0, 0, 0); }

    public class GeometryObject { }
    public abstract class Curve : GeometryObject
    {
        public XYZ A, B;
        public bool IsBound { get { return true; } }
        public XYZ GetEndPoint(int which) { return which == 0 ? A : B; }
        public abstract XYZ Evaluate(double at, bool normalized);
        public IList<XYZ> Tessellate() { return Enumerable.Range(0, 25).Select(k => Evaluate(k / 24.0, true)).ToList(); }
    }
    public class Line : Curve
    {
        public static Line CreateBound(XYZ a, XYZ b)
        {
            if (a.DistanceTo(b) < 0.0026) throw new ArgumentException("Curve length is too small for Revit's tolerance");
            return new Line { A = a, B = b };
        }
        public override XYZ Evaluate(double at, bool normalized) { return A + (B - A) * at; }
    }
    public class Arc : Curve
    {
        public XYZ Center; public double Radius, From, Sweep;
        public static Arc Create(XYZ a, XYZ b, XYZ on)
        {
            double ux = on.X - a.X, uy = on.Y - a.Y, vx = b.X - a.X, vy = b.Y - a.Y, d = 2 * (ux * vy - uy * vx);
            double u = ux * ux + uy * uy, v = vx * vx + vy * vy;
            var c = new XYZ(a.X + (vy * u - uy * v) / d, a.Y + (ux * v - vx * u) / d, a.Z);
            double from = Math.Atan2(a.Y - c.Y, a.X - c.X), sweep = Math.Atan2(b.Y - c.Y, b.X - c.X) - from;
            if (d > 0 && sweep < 0) sweep += 2 * Math.PI;
            if (d < 0 && sweep > 0) sweep -= 2 * Math.PI;
            return new Arc { A = a, B = b, Center = c, Radius = c.DistanceTo(a), From = from, Sweep = sweep };
        }
        public override XYZ Evaluate(double at, bool normalized)
        {
            return new XYZ(Center.X + Radius * Math.Cos(From + Sweep * at), Center.Y + Radius * Math.Sin(From + Sweep * at), A.Z);
        }
    }
    public class CurveArray : List<Curve> { }
    public class Point : GeometryObject { public XYZ Coord; }
    public class Edge : GeometryObject { public Curve Over; public Curve AsCurve() { return Over; } }
    public class Face : GeometryObject
    {
        public Curve Over;
        public BoundingBoxUV GetBoundingBox() { return new BoundingBoxUV { Min = new UV(0, 0), Max = new UV(1, 1) }; }
        public XYZ Evaluate(UV at) { return Over.Evaluate(at.U, true); }
    }
    public class PlanarFace : Face { public XYZ FaceNormal; }
    public class CylindricalFace : Face { public XYZ Axis = new XYZ(0, 0, 1); }
    public class RuledFace : Face { public bool IsExtruded = true; }
    public class Solid : GeometryObject { public List<Face> Faces = new List<Face>(); }
    public class Options { }

    public enum CategoryType { Model, Annotation }
    public class Category { public ElementId Id; public string Name; public CategoryType CategoryType; }
    public enum BuiltInParameter { FLOOR_HEIGHTABOVELEVEL_PARAM, CEILING_HEIGHTABOVELEVEL_PARAM, HOST_AREA_COMPUTED }
    public class Parameter { public double Number; public double AsDouble() { return Number; } }
    public class Location { }
    public class LocationPoint : Location { public XYZ Point; }
    public class DesignOption : Element { public static ElementId GetActiveDesignOptionId(Document doc) { return ElementId.InvalidElementId; } }

    public class Element
    {
        public Document Doc;
        public ElementId Id, LevelId = new ElementId(2), OwnerViewId = ElementId.InvalidElementId, GroupId = ElementId.InvalidElementId;
        public string Name = "Generic 150mm"; public Category Category; public bool Pinned; public DesignOption DesignOption;
        public Location Location { get { return null; } }
        public ElementId GetTypeId() { return new ElementId(3); }
        public Parameter get_Parameter(BuiltInParameter which) { return new Parameter { Number = which == BuiltInParameter.HOST_AREA_COMPUTED ? Doc.Area() : 0 }; }
        public IEnumerable<GeometryObject> get_Geometry(Options options)
        {
            var solid = new Solid();
            solid.Faces.Add(new PlanarFace { FaceNormal = new XYZ(0, 0, 1) });
            foreach (var line in Doc.Lines()) solid.Faces.Add(Doc.Side(line));
            return new GeometryObject[] { solid };
        }
        // What goes when it goes: its own dimensions are NOT all in it, as RevitAPI.xml allows.
        public IList<ElementId> GetDependentElements(object filter) { return Doc.All.Values.Where(e => e is Dimension && ((Dimension)e).Told).Select(e => e.Id).ToList(); }
        public GeometryObject GetGeometryObjectFromReference(Reference reference)
        {
            var line = reference.Line == null ? null : (CurveElement)Doc.GetElement(reference.Line);
            if (reference.Kind == "top") return new PlanarFace { FaceNormal = new XYZ(0, 0, 1), Over = line.GeometryCurve };
            if (reference.Kind == "corner") return new Point { Coord = line.GeometryCurve.GetEndPoint(0) };
            if (reference.Kind == "upright") { var p = line.GeometryCurve.GetEndPoint(0); return new Edge { Over = Line.CreateBound(p, new XYZ(p.X, p.Y, 1)) }; }
            if (reference.Kind == "edge") return new Edge { Over = line.GeometryCurve };
            if (reference.Kind == "unreadable") return null;
            return Doc.Side(line);
        }
    }
    public class Floor : Element { public ElementId SketchId = new ElementId(4); public double SpanDirectionAngle { get { return 0; } } }
    public class Ceiling : Element { public ElementId SketchId = new ElementId(4); }
    public class FamilyInstance : Element { public Element Host; }
    public class Opening : Element { public Element Host; public bool IsRectBoundary; public IList<XYZ> BoundaryRect; public CurveArray BoundaryCurves; }
    public class SketchPlane : Element { public Plane GetPlane() { return new Plane(); } }
    public class Sketch : Element
    {
        public List<CurveArray> Profile = new List<CurveArray>();
        public SketchPlane SketchPlane { get { return new SketchPlane(); } }
        public IList<ElementId> GetAllElements() { return Doc.Lines().Select(l => l.Id).ToList(); }
    }
    public class CurveElement : Element
    {
        public Curve GeometryCurve; public bool Stubborn;
        public void SetGeometryCurve(Curve curve, bool overrideJoins)
        {
            if (curve.GetType() != GeometryCurve.GetType()) throw new ArgumentException("The input curve is of a type different from the current.");
            Doc.Told.Add("set " + Id);
            if (Stubborn) return;
            XYZ was = (GeometryCurve.B - GeometryCurve.A).Normalize(), now = (curve.B - curve.A).Normalize();
            // SEEN: a curve along the way it already runs changes nothing, and nothing is said.
            if (Math.Abs(was.X * now.Y - was.Y * now.X) < 1e-9) return;
            var from = GeometryCurve;
            GeometryCurve = curve;
            if (!Doc.Drags) return;
            // The lines it met are pulled out or in along themselves.
            foreach (var other in Doc.Lines().Where(l => l != this && l.GeometryCurve is Line))
                foreach (var end in new[] { 0, 1 })
                    foreach (var mine in new[] { 0, 1 })
                    {
                        var line = other.GeometryCurve;
                        if (line.GetEndPoint(end).DistanceTo(from.GetEndPoint(mine)) > 0.001) continue;
                        var along = (line.B - line.A).Normalize(); var to = curve.GetEndPoint(mine) - line.A;
                        var foot = line.A + along * (to.X * along.X + to.Y * along.Y);
                        other.GeometryCurve = end == 0 ? new Line { A = foot, B = line.B } : new Line { A = line.A, B = foot };
                    }
        }
    }
    public class ModelCurve : CurveElement { }
    public class Reference { public ElementId ElementId, Line; public string Kind; }
    public enum DimensionShape { Linear, Angular }
    public class Dimension : Element
    {
        public List<Reference> Holds = new List<Reference>(); public bool IsLocked, Closed, Told; public DimensionShape DimensionShape;
        public IList<Reference> References { get { if (Closed) throw new InvalidOperationException("its view is closed"); return Holds; } }
    }

    public interface IFailuresPreprocessor { }
    public class Failures : IFailuresPreprocessor { public string Said = ""; public override string ToString() { return Said == "" ? "nothing" : "Revit would not let it through: " + Said; } }
    public class FailureHandlingOptions { public void SetFailuresPreprocessor(IFailuresPreprocessor one) { } public void SetClearAfterRollback(bool on) { } }
    public enum CheckoutStatus { OwnedByOtherUser, NotOwned }
    public static class WorksharingUtils { public static CheckoutStatus GetCheckoutStatus(Document doc, ElementId id, out string owner) { owner = ""; return CheckoutStatus.NotOwned; } }

    public class Creation { public Document Doc; public ModelCurve NewModelCurve(Curve curve, SketchPlane plane) { var made = new ModelCurve { GeometryCurve = curve }; Doc.Add(Doc.Next++, made); Doc.Told.Add("draw"); return made; } }
    public class Document
    {
        public SortedDictionary<long, Element> All = new SortedDictionary<long, Element>();
        public List<string> Told = new List<string>(); public long Next = 900; public bool Drags; public int Boxes;
        public Failures Failures = new Failures();
        public bool IsWorkshared { get { return false; } }
        public Creation Create { get { return new Creation { Doc = this }; } }
        public void Add(long id, Element one) { one.Id = new ElementId(id); one.Doc = this; All[id] = one; }
        public Element GetElement(ElementId id) { Element found; return id != null && All.TryGetValue(long.Parse(id.ToString()), out found) ? found : null; }
        public List<CurveElement> Lines() { return All.Values.OfType<CurveElement>().ToList(); }
        public Face Side(CurveElement line)
        {
            var c = line.GeometryCurve; if (c is Arc) return new CylindricalFace { Over = c };
            var run = (c.B - c.A).Normalize(); return new PlanarFace { Over = c, FaceNormal = new XYZ(run.Y, -run.X, 0) };
        }
        public void Delete(ElementId id) { if (!All.Remove(long.Parse(id.ToString()))) throw new ArgumentException("not in the document"); Told.Add("delete " + id); }
        public void Delete(ICollection<ElementId> ids) { if (ids.Count == 0) throw new ArgumentException("no ids"); foreach (var id in ids) Delete(id); }

        public List<CurveArray> Loops()
        {
            var left = Lines().Select(l => l.GeometryCurve).ToList(); var loops = new List<CurveArray>();
            while (left.Count > 0)
            {
                var loop = new CurveArray { left[0] }; var start = left[0].A; var end = left[0].B; left.RemoveAt(0);
                while (end.DistanceTo(start) > 0.0005)
                {
                    var next = left.FirstOrDefault(c => c.A.DistanceTo(end) < 0.0005 || c.B.DistanceTo(end) < 0.0005);
                    if (next == null) return null;
                    end = next.A.DistanceTo(end) < 0.0005 ? next.B : next.A; loop.Add(next); left.Remove(next);
                }
                loops.Add(loop);
            }
            return loops;
        }
        public double Area()
        {
            var total = new List<double>();
            foreach (var loop in ((Sketch)GetElement(new ElementId(4))).Profile)
            {
                var twice = 0.0; var last = loop[0].A;
                foreach (var c in loop) { var to = c.A.DistanceTo(last) < 0.001 ? c.B : c.A; twice += last.X * to.Y - to.X * last.Y; last = to; }
                total.Add(Math.Abs(twice) / 2);
            }
            return total.Max() * 2 - total.Sum();
        }
        // SEEN on Revit 2024: a dimension whose edge is gone, or no longer lies along the other, is a box; nobody answers it.
        public bool Box()
        {
            foreach (var one in All.Values.OfType<Dimension>())
            {
                if (one.Category.Id == new ElementId(BuiltInCategory.OST_Constraints)) continue;
                var on = one.Holds.Where(r => r.Line != null && r.Kind != "top").ToList();
                if (on.Any(r => GetElement(r.Line) == null)) return true;
                var runs = on.Where(r => r.Kind != "corner" && r.Kind != "upright").Select(r => ((CurveElement)GetElement(r.Line)).GeometryCurve).OfType<Line>().Select(c => (c.B - c.A).Normalize()).ToList();
                if (one.DimensionShape == DimensionShape.Linear && runs.Any(r => Math.Abs(r.X * runs[0].Y - r.Y * runs[0].X) > 1e-6)) return true;
            }
            return false;
        }
    }
    public enum TransactionStatus { Committed, RolledBack }
    public class Transaction : IDisposable
    {
        private readonly Document _doc; private SortedDictionary<long, Element> _was; private Dictionary<CurveElement, Curve> _curves;
        public Transaction(Document doc, string name) { _doc = doc; }
        public void Start() { _was = new SortedDictionary<long, Element>(_doc.All); _curves = _doc.Lines().ToDictionary(l => l, l => l.GeometryCurve); }
        public FailureHandlingOptions GetFailureHandlingOptions() { return new FailureHandlingOptions(); }
        public void SetFailureHandlingOptions(FailureHandlingOptions options) { }
        public void RollBack() { _doc.All = _was; foreach (var pair in _curves) pair.Key.GeometryCurve = pair.Value; }
        public TransactionStatus Commit()
        {
            if (!_doc.Box()) return TransactionStatus.Committed;
            _doc.Boxes++; _doc.Failures.Said = "A dimension's reference is gone"; RollBack(); return TransactionStatus.RolledBack;
        }
        public void Dispose() { }
    }
    public class SketchEditScope : IDisposable
    {
        private readonly Document _doc; public bool IsActive { get; private set; }
        public SketchEditScope(Document doc, string name) { _doc = doc; }
        public bool IsPermitted { get { return true; } }
        public bool IsSketchEditingSupported(ElementId id) { return true; }
        public void Start(ElementId id) { IsActive = true; }
        public void Cancel() { IsActive = false; }
        public void Commit(IFailuresPreprocessor failures)
        {
            var loops = _doc.Loops(); if (loops == null) throw new InvalidOperationException("The loop is open");
            ((Sketch)_doc.GetElement(new ElementId(4))).Profile = loops; IsActive = false;
        }
        public void Dispose() { }
    }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private IEnumerable<Element> _from;
        public FilteredElementCollector(Document doc) { _from = doc.All.Values.ToList(); }
        public FilteredElementCollector OfClass(Type type) { _from = _from.Where(type.IsInstanceOfType).ToList(); return this; }
        public FilteredElementCollector WhereElementIsNotElementType() { return this; }
        public IEnumerator<Element> GetEnumerator() { return _from.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
}
namespace HeronOutline
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using HeronOutline.Stand;

    public static class Program
    {
        private static object Card(Document doc, IFailuresPreprocessor editScopeFailures, IList<Element> elements, string elementId, string outline, string holes)
        {
#line 1 "edit-floor-boundary/fragment.cs"
//%card%
#line default
            return new { changed, report, refused, findings };
        }
        private static double Mm(double feet) { return Math.Round(feet * 304.8, 1); }
        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(System.IO.File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    var doc = new Document { Drags = one.GetProperty("drags").GetBoolean() };
                    Func<double, double, XYZ> p = (x, y) => new XYZ(x / 304.8, y / 304.8, 0);
                    var host = one.GetProperty("ceiling").GetBoolean() ? (Element)new Ceiling() : new Floor();
                    host.Category = new Category { Id = new ElementId(5), Name = "Floors" };
                    doc.Add(1, host); doc.Add(4, new Sketch());
                    long id = 11;
                    foreach (var line in one.GetProperty("lines").EnumerateArray())
                    {
                        var e = line.EnumerateArray().Select(v => v.GetDouble()).ToArray();
                        doc.Add(id++, new ModelCurve { GeometryCurve = e.Length == 4 ? (Curve)Line.CreateBound(p(e[0], e[1]), p(e[2], e[3])) : Arc.Create(p(e[0], e[1]), p(e[4], e[5]), p(e[2], e[3])) });
                    }
                    ((Sketch)doc.GetElement(new ElementId(4))).Profile = doc.Loops();
                    foreach (var s in one.GetProperty("stubborn").EnumerateArray()) ((CurveElement)doc.GetElement(new ElementId(s.GetInt64()))).Stubborn = true;
                    id = 51;
                    foreach (var d in one.GetProperty("dimensions").EnumerateArray())
                    {
                        var made = new Dimension { IsLocked = d.GetProperty("locked").GetBoolean(), Closed = d.GetProperty("closed").GetBoolean(), Told = d.GetProperty("told").GetBoolean() };
                        made.DimensionShape = d.GetProperty("angular").GetBoolean() ? DimensionShape.Angular : DimensionShape.Linear;
                        var kind = d.GetProperty("constraint").GetBoolean() ? BuiltInCategory.OST_Constraints : BuiltInCategory.OST_Dimensions;
                        made.Category = new Category { Id = new ElementId(kind), Name = "Dimensions", CategoryType = CategoryType.Annotation };
                        foreach (var r in d.GetProperty("on").EnumerateArray())
                        {
                            var what = r[0].GetString(); var line = new ElementId(r[1].GetInt64());
                            made.Holds.Add(new Reference { Kind = what, ElementId = what == "line" ? line : new ElementId(what == "other" ? 7 : 1), Line = what == "other" || what == "unreadable" ? null : line });
                        }
                        doc.Add(id++, made);
                    }
                    object said;
                    try { said = Card(doc, doc.Failures, new List<Element> { host }, "", one.GetProperty("outline").GetString(), one.GetProperty("holes").GetString()); }
                    catch (Exception e) { said = new { changed = -1, report = "", refused = "THREW " + e, findings = new string[0] }; }
                    Console.WriteLine(JsonSerializer.Serialize(new
                    {
                        said, boxes = doc.Boxes, told = doc.Told, area = Math.Round(doc.Area() * 0.09290304, 2),
                        lines = doc.Lines().ToDictionary(l => l.Id.ToString(), l => new[] { Mm(l.GeometryCurve.A.X), Mm(l.GeometryCurve.A.Y), Mm(l.GeometryCurve.B.X), Mm(l.GeometryCurve.B.Y) }),
                        dimensions = doc.All.Values.OfType<Dimension>().Select(d => d.Id.ToString()),
                    }));
                }
            return 0;
        }
    }
}
"""

# 5000 x 4000: bottom 11, right 12, top 13, left 14. The right one is drawn DOWN,
# against the way the loop runs, as Revit may have it.
SQUARE = [[0, 0, 5000, 0], [5000, 4000, 5000, 0], [5000, 4000, 0, 4000], [0, 4000, 0, 0]]
WIDER = "0,0; 6000,0; 6000,4000; 0,4000"
# The same, begun at another corner and typed the other way round.
WIDER_TURNED = "6000,4000; 6000,0; 0,0; 0,4000"
NOTCHED = "0,0; 5000,0; 5000,4000; 3000,4000; 3000,3000; 0,3000"
HOLE = [[1000, 1000, 2000, 1000], [2000, 1000, 2000, 2000], [2000, 2000, 1000, 2000], [1000, 2000, 1000, 1000]]
CIRCLE = [[4000, 2000, 2500, 3500, 1000, 2000], [1000, 2000, 2500, 500, 4000, 2000]]


def dimension(*on, **more):
    return dict({"on": [list(one) for one in on], "locked": False, "closed": False, "told": True, "angular": False,
                 "constraint": False}, **more)


def floor(outline, *dimensions, **more):
    return dict({"lines": SQUARE, "outline": outline, "holes": "keep", "dimensions": list(dimensions), "drags": False,
                 "ceiling": False, "stubborn": []}, **more)


ACROSS = dimension(("face", 14), ("face", 12))
CASES = {
    "one side moved, dimensioned": floor(WIDER, ACROSS),
    "the same, listed the other way round": floor(WIDER_TURNED, ACROSS),
    "a dimension Revit does not list as the floor's": floor(WIDER, dimension(("line", 14), ("line", 12), told=False)),
    "a line pulls on the next one": floor(WIDER, ACROSS, drags=True),
    "a ceiling": floor(WIDER, ACROSS, ceiling=True),
    "more edges, the dimensioned ones stay": floor(NOTCHED, dimension(("edge", 11), ("other", 0)), ACROSS),
    "a height on the top face": floor("circle 2000,2000 1500", dimension(("top", 11))),
    "a corner that stays": floor(NOTCHED, dimension(("upright", 11), ("other", 0))),
    "a chain of three": floor(WIDER, dimension(("face", 14), ("other", 0), ("face", 12))),
    "an angle that opens": floor("0,0; 6000,0; 5000,4000; 0,4000", dimension(("face", 11), ("face", 12), angular=True)),
    "a constraint, its edge moved": floor(WIDER, dimension(("line", 12), ("other", 0), constraint=True)),
    "a line that will not move": floor(WIDER, stubborn=[12]),
    "a dimensioned line that will not move": floor(WIDER, ACROSS, stubborn=[12]),
    "a hole moved, dimensioned": floor("0,0; 5000,0; 5000,4000; 0,4000", dimension(("face", 14), ("face", 18)), lines=SQUARE + HOLE,
                                       holes="1200,1000; 2200,1000; 2200,2000; 1200,2000"),
    "two holes given, one was there": floor(WIDER, ACROSS, lines=SQUARE + HOLE,
                                            holes="3000,1000; 3500,1000; 3500,1500|1000,1000; 2000,1000; 2000,2000; 1000,2000"),
    "a hole filled": floor(WIDER, ACROSS, lines=SQUARE + HOLE, holes="none"),
    "a curved edge that stays": floor("0,0; 6000,0; 6000,4000; arc 3000,5000 0,4000", ACROSS,
                                      lines=[SQUARE[0], SQUARE[1], [5000, 4000, 2500, 5000, 0, 4000], SQUARE[3]]),
    # What must be refused before a line is touched.
    "a circle for a dimensioned square": floor("circle 2500,2000 1500", ACROSS),
    "a dimensioned edge turned": floor("0,0; 6000,0; 5000,4000; 0,4000", ACROSS),
    "a corner cut off": floor("0,0; 5000,0; 5000,3500; 4500,4000; 0,4000", dimension(("corner", 13), ("other", 0))),
    "a locked dimension": floor(WIDER, dimension(("face", 14), ("face", 12), locked=True)),
    "a dimension not read, and a line goes": floor("0,0; 5000,0; 0,4000", dimension(("unreadable", 0))),
    "a dimensioned hole filled": floor(WIDER, dimension(("face", 15), ("other", 0)), lines=SQUARE + HOLE, holes="none"),
    # And what must not be.
    "both edges of a locked one moved together": floor("1000,0; 6000,0; 6000,4000; 1000,4000",
                                                       dimension(("face", 14), ("face", 12), locked=True)),
    "a dimension not read, and none goes": floor(WIDER, dimension(("unreadable", 0))),
    "a dimension in a closed view": floor(WIDER, dimension(("face", 12), closed=True, told=False)),
    "a circle to a square, nothing on it": floor(WIDER, lines=CIRCLE),
    "the outline it has": floor("5000,4000; 0,4000; 0,0; 5000,0", ACROSS),
    "0.4 mm off": floor("0,0; 5000.4,0; 5000.4,4000; 0,4500", ACROSS),
}


def build_and_run(tfm, work):
    with io.open(CARD, encoding="utf-8") as handle:
        text = STAND_INS.replace("//%card%", handle.read())
    for name, what in (("Program.cs", text), ("HeronDelete.csproj", RUNNER.PROJECT % tfm), ("cases.json", json.dumps(list(CASES.values())))):
        with io.open(os.path.join(work, name), "w", encoding="utf-8") as handle:
            handle.write(what)
    out = os.path.join(work, "out")
    built = subprocess.run(["dotnet", "build", work, "-o", out, "--nologo", "-v", "q", "-m:1"], stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    if built.returncode != 0:
        words = (built.stdout or b"").decode("utf-8", "replace")
        print("\n".join("    " + line for line in words.splitlines()[-25:]))
        if not RUNNER.against_the_code(words):
            raise RUNNER.CouldNotBuild()
        return None
    ran = subprocess.run(["dotnet", os.path.join(out, "HeronDelete.dll"), os.path.join(work, "cases.json")],
                         stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    lines = (ran.stdout or b"").decode("utf-8", "replace").splitlines()
    if ran.returncode != 0 or len(lines) != len(CASES):
        print("\n".join("    " + line for line in lines[-25:]))
        return None
    return dict(zip(CASES, [json.loads(line) for line in lines]))


def main():
    print("A dimensioned floor takes a new outline (row 5b-2576)")
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-outline-")
    try:
        got = build_and_run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(got is not None, "the card's C# builds and answers every case (%s)" % tfm):
        return 1

    def kept(label, area, still, words=(), without=(), touched=None):
        """Changed, no box, the area right, these lines the same ones and these words said."""
        one = got[label]
        said = " ".join(one["said"]["findings"])
        check(one["said"]["changed"] == 1 and one["boxes"] == 0 and abs(one["area"] - area) < 0.02,
              "%s: changed, and %s m2 - %r" % (label, area, [one["said"]["refused"][:200], one["area"], one["boxes"]]))
        check(set(map(str, still)) <= set(one["lines"]), "%s: line(s) %s are still the same ones - %r" % (label, still, sorted(one["lines"])))
        for text in words:
            check(text in said, "%s: says %r%s" % (label, text, "" if text in said else " - %r" % said))
        for text in without:
            check(text not in said, "%s: does not say %r" % (label, text))
        if touched is not None:
            seen = {word.split()[1] for word in one["told"] if word.startswith("set ")}
            check(seen == set(map(str, touched)), "%s: only %s are given a new place - %r" % (label, touched, sorted(seen)))
        return one

    def refused(label, *words):
        one = got[label]
        check(one["said"]["changed"] == 0 and one["boxes"] == 0 and one["told"] == [] and all(w in one["said"]["refused"] for w in words),
              "%s: refused before a line is touched, saying %r - %r" % (label, words, one["said"]["refused"]))

    first = kept("one side moved, dimensioned", 24, (11, 12, 13, 14), ("1 not touched, 3 moved", "1 dimension(s) that measure to its edges are still there: id 51"),
                 ("drawn new are plain lines",), (11, 12, 13))
    check(first["lines"].get("12") == [6000, 4000, 6000, 0], "each line keeps its own direction - %r" % first["lines"])
    turned = kept("the same, listed the other way round", 24, (11, 12, 13, 14), ("1 not touched, 3 moved",), (), (11, 12, 13))
    check(turned["lines"] == first["lines"], "the start and the way round typed make no difference")
    kept("a dimension Revit does not list as the floor's", 24, (11, 12, 13, 14))
    kept("a line pulls on the next one", 24, (11, 12, 13, 14))
    kept("a ceiling", 24, (11, 12, 13, 14))
    kept("more edges, the dimensioned ones stay", 17, (11, 12, 13, 14), ("2 not touched, 2 moved", "The 2 edge(s) drawn new are plain lines", "id 51, 52"), (), (13, 14))
    top = got["a height on the top face"]
    check(top["said"]["changed"] == 1 and top["boxes"] == 0, "a height on the top face: nothing it measures to goes, so it is no reason to refuse - %r" % top["said"]["refused"])
    kept("a corner that stays", 17, (11, 12, 13, 14))
    kept("a chain of three", 24, (11, 12, 13, 14))
    kept("an angle that opens", 22, (11, 12, 13, 14))
    kept("a constraint, its edge moved", 24, (11, 13, 14), ("1 drawn new, and 1 old line(s) taken out", "drawn new are plain lines"))
    kept("a line that will not move", 24, (11, 13, 14), ("1 drawn new, and 1 old line(s) taken out",))
    stuck = got["a dimensioned line that will not move"]
    check(stuck["said"]["changed"] == 0 and stuck["boxes"] == 0 and stuck["area"] == 20 and "would not move" in stuck["said"]["refused"],
          "a dimensioned line that will not move: said in words and all of it put back - %r" % stuck["said"]["refused"])
    kept("a hole moved, dimensioned", 19, range(11, 19), (), (), (15, 16, 17, 18))
    kept("two holes given, one was there", 22.88, range(11, 19), ("5 not touched, 3 moved", "3 drawn new, and 0 old"), (), (11, 12, 13))
    kept("a hole filled", 24, (11, 12, 13, 14), ("4 old line(s) taken out",))
    got["a curved edge that stays"]["area"] = 24    # the stand-in measures chords only
    kept("a curved edge that stays", 24, (11, 12, 14), ("1 drawn new, and 1 old line(s) taken out",))

    refused("a circle for a dimensioned square", "id 51", "Delete them first", "same number of edges")
    refused("a dimensioned edge turned", "id 51", "turns")
    refused("a corner cut off", "id 51", "corner")
    refused("a locked dimension", "LOCKED", "id 51", "Unlock")
    refused("a dimension not read, and a line goes", "could not be read", "id 51")
    refused("a dimensioned hole filled", "id 51")

    kept("both edges of a locked one moved together", 20, (11, 12, 13, 14))
    kept("a dimension not read, and none goes", 24, (11, 12, 13, 14), ("could not be read - check them: id 51",))
    kept("a dimension in a closed view", 24, (11, 12, 13, 14))
    kept("a circle to a square, nothing on it", 24, (), ("4 drawn new, and 2 old",), ("MOVED",))
    same = got["the outline it has"]
    check(same["said"]["changed"] == 0 and "already has this outline" in same["said"]["report"] and same["told"] == [],
          "the outline it has: nothing to change, and nothing is touched")
    kept("0.4 mm off", 21.25, (11, 12, 13, 14))
    print()
    print("%d FAILED" % len(RUNNER.FAILURES) if RUNNER.FAILURES else "All passed.")
    return 1 if RUNNER.FAILURES else 0


if __name__ == "__main__":
    sys.exit(main())
