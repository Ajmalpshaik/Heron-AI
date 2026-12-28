#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A hole is sized for the slant a run crosses on, and an opening or a sleeve is OK only
when the run fits it - PROPOSE_MEP_OPENINGS, AUDIT_MEP_OPENINGS and CHECK_SLEEVE_SIZE,
run whole on stand-ins.

    python tests/test_openings_on_a_slant.py             # this repository
    python tests/test_openings_on_a_slant.py <folder>    # another copy of it

WHY THIS EXISTS
---------------
Rows 5b-2970, 5b-2971 and 5b-2972. A 350 x 200 duct at 19.8 degrees to a 200 wall was
proposed a 450 x 300 hole and needs 1689 x 300, and the audit called the 450 x 300
hole OK because the two boxes met. A sleeve was checked against the run's own size,
whatever way the run went through it.

HOW, AND WHAT IT CANNOT SAY
---------------------------
The three fragment.cs files are compiled whole against a small stand-in for Revit, on the
runner of tests/test_delete_reply.py. Every size is checked twice: against a number
worked out by hand and written here, and against points of the run's own rim carried
along the run to the host's two faces, which uses none of the card's arithmetic. The
two copies of the sizing block must be the same text. What the stand-in assumes - how
Revit gives a boundary, a face, a connector's axes, a flex run - is NEEDS-CHECKING
Group VT. Exits 3 when .NET is absent or cannot build here, which is NOT a pass.
"""

import importlib.util
import io
import json
import math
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


def card(name):
    return os.path.join(ROOT, "brain", "fragments", name, "impl", "any", "fragment.cs")


STAND_INS = r"""
namespace HeronSlant.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public enum BuiltInParameter { RBS_PIPE_OUTER_DIAMETER, RBS_CONDUIT_OUTER_DIAM_PARAM }
    public enum StorageType { Double, String }
    public enum BuiltInCategory { OST_DuctCurves = 1, OST_FlexDuctCurves, OST_PipeCurves, OST_FlexPipeCurves, OST_CableTray,
        OST_Conduit, OST_Walls, OST_Floors, OST_Roofs, OST_Ceilings, OST_StructuralFraming, OST_StructuralColumns,
        OST_ShaftOpening, OST_GenericModel, OST_Doors, OST_Windows }
    public enum ViewDetailLevel { Fine }
    public enum ConnectorType { End, Curve }
    public enum ShellLayerType { Exterior, Interior }

    public class XYZ
    {
        public double X, Y, Z;
        public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; }
        public static XYZ BasisX { get { return new XYZ(1, 0, 0); } }
        public static XYZ BasisZ { get { return new XYZ(0, 0, 1); } }
        public static XYZ operator +(XYZ a, XYZ b) { return new XYZ(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static XYZ operator -(XYZ a, XYZ b) { return new XYZ(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static XYZ operator *(XYZ a, double by) { return new XYZ(a.X * by, a.Y * by, a.Z * by); }
        public static XYZ operator /(XYZ a, double by) { return a * (1.0 / by); }
        public double DotProduct(XYZ o) { return X * o.X + Y * o.Y + Z * o.Z; }
        public double DistanceTo(XYZ o) { return Math.Sqrt((this - o).DotProduct(this - o)); }
        public XYZ Normalize() { return this / Math.Sqrt(DotProduct(this)); }
        public double GetLength() { return Math.Sqrt(DotProduct(this)); }
        public XYZ CrossProduct(XYZ o) { return new XYZ(Y * o.Z - Z * o.Y, Z * o.X - X * o.Z, X * o.Y - Y * o.X); }
        public bool IsAlmostEqualTo(XYZ o) { return DistanceTo(o) < 1e-9; }
    }
    public class UV { public XYZ At; }
    public class IntersectionResult { public double Distance; public UV UVPoint; }

    public class Transform
    {
        public XYZ X = new XYZ(1, 0, 0), Y = new XYZ(0, 1, 0), Z = new XYZ(0, 0, 1), O = new XYZ(0, 0, 0);
        public XYZ BasisX { get { return X; } }
        public static Transform Identity { get { return new Transform(); } }
        public XYZ OfVector(XYZ v) { return X * v.X + Y * v.Y + Z * v.Z; }
        public XYZ OfPoint(XYZ p) { return O + OfVector(p); }
        public Transform Inverse
        {
            get
            {
                var back = new Transform { X = new XYZ(X.X, Y.X, Z.X), Y = new XYZ(X.Y, Y.Y, Z.Y), Z = new XYZ(X.Z, Y.Z, Z.Z) };
                back.O = back.OfVector(O) * -1.0;
                return back;
            }
        }
    }

    public abstract class GeometryObject { }
    public abstract class Curve : GeometryObject
    {
        public List<XYZ> Points = new List<XYZ>();
        public bool IsBound { get { return true; } }
        public XYZ GetEndPoint(int which) { return which == 0 ? Points[0] : Points[Points.Count - 1]; }
        public double Length { get { return Enumerable.Range(1, Points.Count - 1).Sum(i => Points[i].DistanceTo(Points[i - 1])); } }
        public IList<XYZ> Tessellate() { return Points.ToList(); }
        public XYZ Evaluate(double at, bool share)
        {
            var go = at * Length;
            for (var i = 1; i < Points.Count; i++)
            {
                var step = Points[i].DistanceTo(Points[i - 1]);
                if (go <= step + 1e-12) return Points[i - 1] + (Points[i] - Points[i - 1]) * (go / step);
                go -= step;
            }
            return Points[Points.Count - 1];
        }
        public Transform ComputeDerivatives(double at, bool share) { throw new InvalidOperationException("not here"); }
        public Curve CreateTransformed(Transform by)
        {
            var made = this is Line ? (Curve)new Line() : new Bent();
            made.Points = Points.Select(by.OfPoint).ToList();
            return made;
        }
    }
    public class Line : Curve
    {
        public static Line CreateBound(XYZ a, XYZ b)
        {
            if (a.DistanceTo(b) < 0.0026) throw new ArgumentException("too short");
            return new Line { Points = new List<XYZ> { a, b } };
        }
    }
    // A flex run's curve, or an arc of a boundary: Revit is taken to refuse to cut a solid with it.
    public class Bent : Curve { }

    public class Reference { public Face Face; }
    public class Edge { public List<XYZ> Points; public IList<XYZ> Tessellate() { return Points; } }
    public class EdgeArray : List<Edge> { }
    public class Face : GeometryObject
    {
        public XYZ Middle, Out, A, B;
        public double HalfA, HalfB;
        public double[] Hole;           // along A from, to, along B from, to
        public double Area { get { return 4 * HalfA * HalfB; } }
        public XYZ ComputeNormal(UV at) { return Out; }
        public IntersectionResult Project(XYZ p)
        {
            var from = p - Middle;
            if (Math.Abs(from.DotProduct(A)) > HalfA + 1e-6 || Math.Abs(from.DotProduct(B)) > HalfB + 1e-6) return null;
            return new IntersectionResult { Distance = Math.Abs(from.DotProduct(Out)), UVPoint = new UV { At = p } };
        }
        public List<EdgeArray> EdgeLoops
        {
            get
            {
                var c = new[] { new[] { -1, -1 }, new[] { 1, -1 }, new[] { 1, 1 }, new[] { -1, 1 }, new[] { -1, -1 } }
                    .Select(s => Middle + A * (s[0] * HalfA) + B * (s[1] * HalfB)).ToList();
                var loop = new EdgeArray();
                for (var i = 0; i < 4; i++) loop.Add(new Edge { Points = new List<XYZ> { c[i], c[i + 1] } });
                var loops = new List<EdgeArray> { loop };
                if (Hole == null) return loops;
                var h = new[] { new[] { 0, 2 }, new[] { 1, 2 }, new[] { 1, 3 }, new[] { 0, 3 }, new[] { 0, 2 } }
                    .Select(s => Middle + A * Hole[s[0]] + B * Hole[s[1]]).ToList();
                var inner = new EdgeArray();
                for (var i = 0; i < 4; i++) inner.Add(new Edge { Points = new List<XYZ> { h[i], h[i + 1] } });
                loops.Add(inner);
                return loops;
            }
        }
    }
    public class PlanarFace : Face { public XYZ Origin { get { return Middle; } } public XYZ FaceNormal { get { return Out; } } }
    public class CylindricalFace : Face { }

    public class SolidCurveIntersectionOptions { }
    public class SolidCurveIntersection
    {
        public List<Curve> Parts = new List<Curve>();
        public int SegmentCount { get { return Parts.Count; } }
        public Curve GetCurveSegment(int which) { return Parts[which]; }
    }
    // A box standing any way round: thick along N, long along A, high along B.
    public class Solid : GeometryObject
    {
        public List<Face> Faces = new List<Face>();
        public double Volume { get { return 1.0; } }
        public bool Refuses;            // Revit answers nothing for it
        public SolidCurveIntersection IntersectWithCurve(Curve curve, SolidCurveIntersectionOptions how)
        {
            if (Refuses || !(curve is Line)) throw new InvalidOperationException("not with that curve");
            XYZ from = curve.GetEndPoint(0), to = curve.GetEndPoint(1);
            double low = 0, high = 1;
            foreach (var face in Faces)
            {
                double a = (from - face.Middle).DotProduct(face.Out), b = (to - face.Middle).DotProduct(face.Out);
                if (a > 0 && b > 0) return new SolidCurveIntersection();
                if (a > 0) low = Math.Max(low, a / (a - b));
                if (b > 0) high = Math.Min(high, a / (a - b));
            }
            var got = new SolidCurveIntersection();
            var middle = from + (to - from) * ((low + high) / 2);
            var side = Faces[0];
            double u = (middle - side.Middle).DotProduct(side.A), v = (middle - side.Middle).DotProduct(side.B);
            if (side.Hole != null && u > side.Hole[0] && u < side.Hole[1] && v > side.Hole[2] && v < side.Hole[3]) return got;
            if ((high - low) * curve.Length > 0.0026)
                got.Parts.Add(Line.CreateBound(from + (to - from) * low, from + (to - from) * high));
            return got;
        }
    }
    public class Options { public bool ComputeReferences; public ViewDetailLevel DetailLevel; }
    public class GeometryElement : List<GeometryObject> { }

    public class ElementId
    {
        private readonly long _value;
        public ElementId(long value) { _value = value; }
        public ElementId(BuiltInCategory which) { _value = -(long)which; }
        public static ElementId InvalidElementId { get { return new ElementId(-1000); } }
        public override string ToString() { return _value.ToString(System.Globalization.CultureInfo.InvariantCulture); }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other)._value == _value; }
        public override int GetHashCode() { return _value.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public class Category { public string Name; public ElementId Id; }
    public class BoundingBoxXYZ { public XYZ Min, Max; }
    // What a number is: a length has millimetres among its units, a plain number has none.
    public enum ForgeTypeId { Length, Angle, Number }
    public enum UnitTypeId { Millimeters, Degrees }
    public static class UnitUtils
    {
        public static IList<UnitTypeId> GetValidUnits(ForgeTypeId spec)
        {
            if (spec == ForgeTypeId.Number) throw new ArgumentException("specTypeId is not a measurable spec identifier.");
            return new[] { spec == ForgeTypeId.Length ? UnitTypeId.Millimeters : UnitTypeId.Degrees };
        }
    }
    public class Definition
    {
        public string Name;
        public ForgeTypeId GetDataType() { return Name.Contains("Angle") ? ForgeTypeId.Angle : Name.Contains("Count") ? ForgeTypeId.Number : ForgeTypeId.Length; }
    }
    public class Parameter
    {
        public double Number;
        public Definition Definition;
        public bool HasValue { get { return true; } }
        public StorageType StorageType { get { return StorageType.Double; } }
        public double AsDouble() { return Number; }
        public string AsString() { return null; }
        public string AsValueString() { return null; }
    }
    public class Location { }
    public class LocationCurve : Location { public Curve Curve; }

    public class Element
    {
        public ElementId Id;
        public string Name = "";
        public Category Category;
        public Document Document;
        public GeometryElement Shape;
        public BoundingBoxXYZ Box;
        public Dictionary<string, List<double>> Named = new Dictionary<string, List<double>>();
        public Dictionary<BuiltInParameter, double> BuiltIn = new Dictionary<BuiltInParameter, double>();
        public bool IsValidObject { get { return true; } }
        public Element Kind;
        public ElementId GetTypeId() { return Kind == null ? ElementId.InvalidElementId : Kind.Id; }
        public IEnumerable<Parameter> Parameters { get { return Named.Keys.SelectMany(GetParameters); } }
        public GeometryElement get_Geometry(Options how) { return Shape; }
        public BoundingBoxXYZ get_BoundingBox(object view) { return Box; }
        public Parameter get_Parameter(BuiltInParameter which) { return BuiltIn.ContainsKey(which) ? new Parameter { Number = BuiltIn[which] } : null; }
        public IList<Parameter> GetParameters(string name) { return Named.ContainsKey(name) ? Named[name].Select(n => new Parameter { Number = n, Definition = new Definition { Name = name } }).ToList() : new List<Parameter>(); }
        public Parameter LookupParameter(string name) { return GetParameters(name).FirstOrDefault(); }
        public GeometryObject GetGeometryObjectFromReference(Reference reference) { return reference.Face; }
    }
    public class ElementType : Element { public string FamilyName; }
    public class HostObject : Element
    {
        public List<ElementId> Inserts = new List<ElementId>();
        public IList<ElementId> FindInserts(bool openings, bool shadows, bool walls, bool shared) { return Inserts; }
    }
    public static class InstanceVoidCutUtils { public static ICollection<ElementId> GetCuttingVoidInstances(Element host) { return new List<ElementId>(); } }
    public class Wall : HostObject { public XYZ Orientation; public Location Location; }
    public class Floor : HostObject { }
    public class RoofBase : HostObject { }
    public class Ceiling : HostObject { }
    public class Opening : Element
    {
        public Element Host;
        public bool IsRectBoundary { get { return BoundaryRect != null; } }
        public IList<XYZ> BoundaryRect;
        public List<Curve> BoundaryCurves;
    }
    public class FamilyInstance : Element { public Element Host; public XYZ HandOrientation = new XYZ(1, 0, 0), FacingOrientation = new XYZ(0, 1, 0); }
    public static class HostObjectUtils
    {
        private static IList<Reference> At(Element host, int which) { return new List<Reference> { new Reference { Face = ((Solid)host.Shape[0]).Faces[which] } }; }
        public static IList<Reference> GetSideFaces(HostObject host, ShellLayerType side) { return At(host, side == ShellLayerType.Exterior ? 0 : 1); }
        public static IList<Reference> GetTopFaces(HostObject host) { return At(host, 0); }
        public static IList<Reference> GetBottomFaces(HostObject host) { return At(host, 1); }
    }
    public class Connector { public ConnectorType ConnectorType = ConnectorType.End; public Transform CoordinateSystem; }
    public class ConnectorManager { public List<Connector> Connectors = new List<Connector>(); }
    public class MEPCurve : Element
    {
        public Location Location;
        public double Round, Wide, High;
        public ConnectorManager ConnectorManager = new ConnectorManager();
        public double Diameter { get { if (Round <= 0) throw new InvalidOperationException("not round"); return Round; } }
        public double Width { get { if (Round > 0) throw new InvalidOperationException("round"); return Wide; } }
        public double Height { get { if (Round > 0) throw new InvalidOperationException("round"); return High; } }
    }
    public class InsulationLiningBase : Element
    {
        public double Thickness;
        public ElementId On;
        public static ICollection<ElementId> GetInsulationIds(Document doc, ElementId id)
        { return doc.All.OfType<InsulationLiningBase>().Where(i => i.On == id).Select(i => i.Id).ToList(); }
    }
    public class Document
    {
        public List<Element> All = new List<Element>();
        public string Title = "Link";
        public Element GetElement(ElementId id) { return All.FirstOrDefault(e => e.Id == id); }
    }
    public class RevitLinkInstance : Element
    {
        public Document Holds;
        public Transform Placed;
        public Document GetLinkDocument() { return Holds; }
        public Transform GetTotalTransform() { return Placed; }
        public new ElementId GetTypeId() { return new ElementId(9000); }
    }
    public class Outline { public XYZ Low, High; public Outline(XYZ low, XYZ high) { Low = low; High = high; } }
    public class ElementFilter { public Func<Element, bool> Takes = e => true; }
    public class ElementMulticategoryFilter : ElementFilter
    { public ElementMulticategoryFilter(IList<BuiltInCategory> which) { Takes = e => e.Category != null && which.Any(w => new ElementId(w) == e.Category.Id); } }
    public class BoundingBoxIntersectsFilter : ElementFilter { public BoundingBoxIntersectsFilter(Outline outline, double by) { } }
    public class BoundingBoxContainsPointFilter : ElementFilter { public BoundingBoxContainsPointFilter(XYZ point) { } }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private List<Element> _from;
        public FilteredElementCollector(Document doc) { _from = doc.All.ToList(); }
        private FilteredElementCollector Keep(Func<Element, bool> which) { _from = _from.Where(which).ToList(); return this; }
        public FilteredElementCollector OfClass(Type type) { return Keep(type.IsInstanceOfType); }
        public FilteredElementCollector OfCategory(BuiltInCategory which) { return Keep(e => e.Category != null && e.Category.Id == new ElementId(which)); }
        public FilteredElementCollector WhereElementIsNotElementType() { return this; }
        public FilteredElementCollector WherePasses(ElementFilter filter) { return Keep(filter.Takes); }
        public int GetElementCount() { return _from.Count; }
        public IList<Element> ToElements() { return _from; }
        public IEnumerator<Element> GetEnumerator() { return _from.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return _from.GetEnumerator(); }
    }
}
"""

HARNESS = r"""
namespace HeronSlant
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronSlant.Stand;

    public static class Propose
    {
        public static object Run(Document doc, IList<Element> elements, IList<Element> hosts, double allowanceMm, bool includeLinks)
        {
#line 1 "propose-mep-openings/fragment.cs"
%(propose)s
#line default
            return new { proposals, unmeasured, opened = %(opened)s, linkedMatches, hosts = hostIds.Count, runs = runIds.Count };
        }
    }

    public static class Audit
    {
        public static object Run(Document doc, IList<Element> openings, bool includeLinks)
        {
#line 1 "audit-mep-openings/fragment.cs"
%(audit)s
#line default
            return new { findings, stale = Ids(stale), combined = Ids(combined), notFitting = Ids(%(notFitting)s), fitNotRead = Ids(%(fitNotRead)s) };
        }
        private static string[] Ids(IList<ElementId> which) { return which.Select(i => i.ToString()).ToArray(); }
    }

    public static class Sleeve
    {
        public static object Run(Document doc, IList<Element> sleeves, double annularClearance, double maxOversize, bool includeLinks)
        {
#line 1 "check-sleeve-size/fragment.cs"
%(sleeve)s
#line default
            return new { findings, undersized = undersized.Count };
        }
    }

    public static class Program
    {
        private static double Mm(JsonElement one, string name, double otherwise = 0)
        { JsonElement got; return one.TryGetProperty(name, out got) ? got.GetDouble() / 304.8 : otherwise; }
        private static XYZ Way(JsonElement one, string name)
        { var n = one.GetProperty(name).EnumerateArray().Select(v => v.GetDouble()).ToArray(); return new XYZ(n[0], n[1], n[2]); }
        private static XYZ At(JsonElement one, string name) { return Way(one, name) / 304.8; }
        private static bool Has(JsonElement one, string name) { JsonElement got; return one.TryGetProperty(name, out got); }
        private static Category Of(BuiltInCategory which, string name) { return new Category { Id = new ElementId(which), Name = name }; }
        private static BoundingBoxXYZ Round(IEnumerable<XYZ> p)
        {
            var all = p.ToList();
            return new BoundingBoxXYZ { Min = new XYZ(all.Min(q => q.X), all.Min(q => q.Y), all.Min(q => q.Z)),
                Max = new XYZ(all.Max(q => q.X), all.Max(q => q.Y), all.Max(q => q.Z)) };
        }

        private static Element Host(JsonElement one)
        {
            var kind = one.GetProperty("kind").GetString();
            Element made = kind == "wall" ? new Wall { Category = Of(BuiltInCategory.OST_Walls, "Walls") }
                : kind == "floor" ? new Floor { Category = Of(BuiltInCategory.OST_Floors, "Floors") }
                : kind == "roof" ? new RoofBase { Category = Of(BuiltInCategory.OST_Roofs, "Roofs") }
                : new Element { Category = Of(BuiltInCategory.OST_StructuralFraming, "Structural Framing") };
            made.Id = new ElementId(one.GetProperty("id").GetInt64());
            if (made is Wall)
            {
                ((Wall)made).Orientation = Way(one, "n");
                ((Wall)made).Location = new LocationCurve { Curve = Has(one, "curved") ? (Curve)new Bent() : new Line() };
            }
            XYZ n = Way(one, "n"), a = Way(one, "a"), b = Way(one, "b"), middle = At(one, "at");
            var half = Mm(one, "thick") / 2.0;
            var solid = new Solid();
            foreach (var side in new[] { Tuple.Create(n, half, a, b), Tuple.Create(a, 20.0, n, b), Tuple.Create(b, 20.0, n, a) })
                foreach (var sign in new[] { 1.0, -1.0 })
                {
                    var face = Has(one, "curved") && side.Item1 == n ? (Face)new CylindricalFace() : new PlanarFace();
                    face.Middle = middle + side.Item1 * (side.Item2 * sign);
                    face.Out = side.Item1 * sign;
                    face.A = side.Item3;
                    face.B = side.Item4;
                    face.HalfA = side.Item1 == n ? 20.0 : half;
                    face.HalfB = 20.0;
                    solid.Faces.Add(face);
                }
            solid.Refuses = Has(one, "refuses");
            if (Has(one, "hole"))
                foreach (var face in solid.Faces.Take(2)) face.Hole = one.GetProperty("hole").EnumerateArray().Select(v => v.GetDouble() / 304.8).ToArray();
            made.Box = Round(new[] { -1.0, 1.0 }.SelectMany(i => new[] { -1.0, 1.0 }.SelectMany(j => new[] { -1.0, 1.0 }.Select(k => middle + n * (half * i) + a * (20.0 * j) + b * (20.0 * k)))));
            made.Shape = new GeometryElement();
            if (!Has(one, "placed")) made.Shape.Add(solid);
            return made;
        }

        private static MEPCurve Run(JsonElement one, Document doc)
        {
            var kind = one.GetProperty("kind").GetString();
            var made = new MEPCurve { Id = new ElementId(one.GetProperty("id").GetInt64()), Round = Mm(one, "round"), Wide = Mm(one, "wide"), High = Mm(one, "high") };
            made.Category = kind == "pipe" ? Of(BuiltInCategory.OST_PipeCurves, "Pipes") : kind == "tray" ? Of(BuiltInCategory.OST_CableTray, "Cable Trays")
                : kind == "flex" ? Of(BuiltInCategory.OST_FlexDuctCurves, "Flex Ducts") : Of(BuiltInCategory.OST_DuctCurves, "Ducts");
            var points = one.GetProperty("line").EnumerateArray().Select(p => { var n = p.EnumerateArray().Select(v => v.GetDouble()).ToArray(); return new XYZ(n[0], n[1], n[2]) / 304.8; }).ToList();
            made.Location = new LocationCurve { Curve = points.Count == 2 ? (Curve)Line.CreateBound(points[0], points[1]) : new Bent { Points = points } };
            made.ConnectorManager.Connectors.Add(new Connector { ConnectorType = ConnectorType.Curve, CoordinateSystem = new Transform { X = new XYZ(0.6, 0.8, 0) } });
            if (Has(one, "across")) made.ConnectorManager.Connectors.Add(new Connector { CoordinateSystem = new Transform { X = Way(one, "across") } });
            if (Has(one, "outer")) made.BuiltIn[BuiltInParameter.RBS_PIPE_OUTER_DIAMETER] = Mm(one, "outer");
            var box = Round(points);
            var fat = Math.Max(made.Round, Math.Max(made.Wide, made.High)) / 2.0;
            made.Box = new BoundingBoxXYZ { Min = box.Min - new XYZ(fat, fat, fat), Max = box.Max + new XYZ(fat, fat, fat) };
            if (Has(one, "jacket")) doc.All.Add(new InsulationLiningBase { Id = new ElementId(one.GetProperty("id").GetInt64() + 5000), On = made.Id, Thickness = Mm(one, "jacket") });
            return made;
        }

        private static Element Hole(JsonElement one, IList<Element> hosts)
        {
            var host = Has(one, "nohost") ? null : hosts.FirstOrDefault();
            var id = new ElementId(one.GetProperty("id").GetInt64());
            var box = new BoundingBoxXYZ { Min = At(one, "low"), Max = At(one, "high") };
            if (Has(one, "named"))
            {
                var made = new FamilyInstance { Id = id, Box = box, Host = host, Category = Of(BuiltInCategory.OST_GenericModel, "Generic Models") };
                if (Has(one, "hand")) made.HandOrientation = Way(one, "hand");
                if (Has(one, "facing")) made.FacingOrientation = Way(one, "facing");
                foreach (var p in one.GetProperty("named").EnumerateObject()) made.Named[p.Name] = p.Value.EnumerateArray().Select(v => v.GetDouble() / 304.8).ToList();
                if (Has(one, "typed"))
                {
                    made.Kind = new ElementType { Id = new ElementId(700) };
                    foreach (var p in one.GetProperty("typed").EnumerateObject()) made.Kind.Named[p.Name] = p.Value.EnumerateArray().Select(v => v.GetDouble() / 304.8).ToList();
                }
                return made;
            }
            var cut = new Opening { Id = id, Box = box, Host = host };
            if (Has(one, "shaft")) { cut.Host = null; cut.Category = Of(BuiltInCategory.OST_ShaftOpening, "Shaft Openings"); }
            if (Has(one, "corners")) cut.BoundaryRect = new List<XYZ> { box.Min, box.Max };
            else
                cut.BoundaryCurves = one.GetProperty("curves").EnumerateArray().Select(c =>
                {
                    var points = c.EnumerateArray().Select(p => { var n = p.EnumerateArray().Select(v => v.GetDouble()).ToArray(); return new XYZ(n[0], n[1], n[2]) / 304.8; }).ToList();
                    return points.Count == 2 ? (Curve)Line.CreateBound(points[0], points[1]) : new Bent { Points = points };
                }).ToList();
            return cut;
        }

        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    var doc = new Document();
                    var hosts = one.GetProperty("hosts").EnumerateArray().Select(Host).ToList();
                    var runs = one.GetProperty("runs").EnumerateArray().Select(r => (Element)Run(r, doc)).ToList();
                    var holes = one.GetProperty("holes").EnumerateArray().Select(h => Hole(h, hosts)).ToList();
                    doc.All.AddRange(runs);
                    doc.All.AddRange(holes.Where(h => h.Kind != null).Select(h => h.Kind));
                    if (Has(one, "inserts"))
                        foreach (var i in one.GetProperty("inserts").EnumerateArray())
                        {
                            var made = Hole(i, hosts);
                            if (Has(i, "door")) made.Category = Of(BuiltInCategory.OST_Doors, "Doors");
                            if (made is FamilyInstance) ((HostObject)hosts[0]).Inserts.Add(made.Id);
                            doc.All.Add(made);
                        }
                    var links = Has(one, "turnedLink");
                    if (links)
                    {
                        var linked = new Document { Title = "Structure" };
                        linked.All.AddRange(hosts);
                        doc.All.Add(new RevitLinkInstance { Id = new ElementId(8000), Holds = linked,
                            Placed = new Transform { X = Way(one, "turnedLink"), Y = new XYZ(-Way(one, "turnedLink").Y, Way(one, "turnedLink").X, 0), O = At(one, "linkAt") } });
                        hosts = new List<Element>();
                    }
                    else doc.All.AddRange(hosts);
                    object said;
                    try
                    {
                        said = Has(one, "sleeve") ? Sleeve.Run(doc, holes, Mm(one, "gap") * 304.8, 10000, false) : holes.Count > 0 ? Audit.Run(doc, holes, false)
                            : Propose.Run(doc, runs, hosts, one.GetProperty("allowance").GetDouble(), links);
                    }
                    catch (Exception failure) { said = new { threw = failure.ToString() }; }
                    Console.WriteLine(JsonSerializer.Serialize(said));
                }
            return 0;
        }
    }
}
"""


# ---- small vectors ----------------------------------------------------------

def dot(p, q):
    return sum(a * b for a, b in zip(p, q))


def add(p, q, by=1.0):
    return [a + b * by for a, b in zip(p, q)]


def unit(p):
    length = math.sqrt(dot(p, p))
    return [a / length for a in p]


def cross(p, q):
    return [p[1] * q[2] - p[2] * q[1], p[2] * q[0] - p[0] * q[2], p[0] * q[1] - p[1] * q[0]]


def turn(v, about, degrees):
    """`v` turned about the line `about`."""
    c, s = math.cos(math.radians(degrees)), math.sin(math.radians(degrees))
    return add(add([a * c for a in v], cross(about, v), s), about, dot(about, v) * (1 - c))


# ---- the hosts and the runs -------------------------------------------------

WALL = {"kind": "wall", "id": 1, "n": [0, 1, 0], "a": [1, 0, 0], "b": [0, 0, 1], "at": [0, 0, 0], "thick": 200}
SLAB = {"kind": "floor", "id": 1, "n": [0, 0, 1], "a": [1, 0, 0], "b": [0, 1, 0], "at": [0, 0, 0], "thick": 200}


def pitched(kind, degrees, thick=200):
    n = turn([0, 0, 1], [1, 0, 0], degrees)
    return dict(SLAB, kind=kind, n=n, b=turn([0, 1, 0], [1, 0, 0], degrees), thick=thick)


def through(d, shape, roll=0.0, long=6000, at=(0, 0, 0), **more):
    """A straight run along `d` through `at`. `roll` turns a rectangular one about its own line."""
    d = unit(d)
    flat = cross([0, 0, 1], d)
    across = turn(unit(flat) if dot(flat, flat) > 1e-12 else [1.0, 0.0, 0.0], d, roll)
    made = {"kind": "duct", "id": 10, "line": [add(at, d, -long / 2), add(at, d, long / 2)], "across": across}
    made.update(shape)
    made.update(more)
    return made


def in_plan(degrees, shape, **more):
    """At so many degrees to the face of WALL, level."""
    return through([math.cos(math.radians(degrees)), math.sin(math.radians(degrees)), 0], shape, **more)


def rising(degrees, shape, **more):
    """Square to WALL in plan, climbing so many degrees off level."""
    return through([0, math.cos(math.radians(degrees)), math.sin(math.radians(degrees))], shape, **more)


def rect(w, h):
    return {"wide": w, "high": h}


def round_(d):
    return {"round": d}


def traced(host, run, first):
    """The hole by carrying points of the run's rim along it to both faces: (along `first`,
    square to it, the middle), in mm. None of the card's arithmetic is in it."""
    d = unit(add(run["line"][1], run["line"][0], -1))
    u, v = run["across"], cross(d, run["across"])
    more = 2 * run.get("jacket", 0)
    if "round" in run:
        r = (run.get("outer", run["round"]) + more) / 2.0
        rim = [add([a * r * math.cos(k * math.pi / 1800) for a in u], v, r * math.sin(k * math.pi / 1800))
               for k in range(3600)]
    else:
        w, h = (run["wide"] + more) / 2.0, (run["high"] + more) / 2.0
        rim = [add([a * w * s for a in u], v, h * t) for s in (-1, 1) for t in (-1, 1)]
    n = host["n"]
    first = unit(add(first, n, -dot(first, n)))
    second = cross(n, first)
    on = []
    for face in (-1, 1):
        plane = add(host["at"], n, face * host["thick"] / 2.0)
        for p in rim:
            start = add(run["line"][0], p)
            on.append(add(start, d, dot(add(plane, start, -1), n) / dot(d, n)))
    spans = []
    for m in (first, second):
        reach = [dot(p, m) for p in on]
        spans.append((min(reach), max(reach)))
    middle = add([a * sum(spans[0]) / 2 for a in first], second, sum(spans[1]) / 2)
    return spans[0][1] - spans[0][0], spans[1][1] - spans[1][0], add(middle, n, dot(host["at"], n))


CASES = {}
SIZES = {}


def size(label, host, run, by_hand, first=(1, 0, 0), allowance=0, words=(), without=(), **more):
    CASES[label] = dict({"hosts": [host], "runs": [run], "holes": [], "allowance": allowance}, **more)
    SIZES[label] = (host, run, by_hand, list(first), allowance, words, without)


DUCT = rect(350, 200)
SLANT = ("crosses at", "longer than the duct is wide")
size("square to the wall, as version 6", WALL, in_plan(90, rect(600, 300)), (700, 400), allowance=50,
     without=("crosses at", "turned", "SQUARE"))
size("square, with 25 insulation", WALL, in_plan(90, rect(600, 300), jacket=25), (750, 450), allowance=50,
     words=("+ 25 mm insulation",), without=("crosses at",))
size("a round pipe, square", WALL, in_plan(90, round_(100), kind="pipe", outer=102), (202, 202), allowance=50,
     words=("outside diameter",), without=("crosses at",))
size("a hundredth of a degree off square", WALL, in_plan(89.99, rect(600, 300)), (600, 300), without=("crosses at",))
size("1 degree off square in plan", WALL, in_plan(89, DUCT), (354, 200))
size("the case of the brief", WALL, in_plan(19.8, DUCT), (1689, 300), allowance=50,
     words=("crosses at 20 degrees to the wall, so the hole is longer than the duct is wide",))
size("45 degrees in plan", WALL, in_plan(45, DUCT), (695, 200), words=SLANT)
size("70 degrees in plan", WALL, in_plan(70, DUCT), (446, 200), words=SLANT)
size("45 degrees in height", WALL, rising(45, DUCT), (350, 483),
     words=("crosses at 45 degrees to the wall", "taller than the duct is high"))
size("19.8 degrees off level", WALL, rising(19.8, DUCT), (350, 285), words=("crosses at 70 degrees",))
size("a pipe with a 1 in 100 fall says nothing", WALL, rising(-0.573, round_(100), kind="pipe"), (100, 103),
     without=("crosses at",))
size("45 in plan and rising with it", WALL, through([1, 1, 1], DUCT), (695, 693),
     words=("crosses at 35 degrees", "longer and taller than the duct"))
size("a round duct at 45 in plan", WALL, in_plan(45, round_(300)), (625, 300), words=SLANT)
size("a round duct at 19.8 in plan", WALL, in_plan(19.8, round_(300)), (1442, 300), words=SLANT)
size("a square duct turned 45 about its line", WALL, in_plan(90, rect(200, 200), roll=45), (283, 283),
     words=("turned 45 degrees about its own line",), without=("crosses at",))
size("a duct turned a quarter about its line", WALL, in_plan(90, DUCT, roll=90), (200, 350), without=("crosses at",))
size("a tray at 45 in plan", WALL, in_plan(45, rect(300, 100), kind="tray"), (625, 100),
     words=("longer than the tray is wide",))
size("a riser square through a slab", SLAB, through([0, 0, 1], DUCT), (350, 200), without=("crosses at",),
     words=("its first side along the model's X",))
size("a riser turned 30 about its axis", SLAB, through([0, 0, 1], DUCT, roll=30), (350, 200),
     first=turn([1, 0, 0], [0, 0, 1], 30), without=("crosses at",), words=("30 degrees from the model's X",))
size("a riser leaning 45 along X", SLAB, through([1, 0, 1], round_(100), kind="pipe"), (342, 100),
     words=("crosses at 45 degrees to the slab, so the hole is bigger than the pipe",))
size("a level duct through a roof at 30", pitched("roof", 30), through([0, 1, 0], DUCT), None,
     words=("crosses at 30 degrees to the roof",))
size("a riser through a slab falling 20", pitched("floor", 20), through([0, 0, 1], round_(200)), None,
     first=turn([0, 1, 0], [1, 0, 0], 20), words=("crosses at 70 degrees to the slab",))
size("in a wall of a link turned 30", dict(WALL), in_plan(90, DUCT), None, words=("crosses at 60 degrees",),
     turnedLink=[math.cos(math.radians(30)), math.sin(math.radians(30)), 0], linkAt=[0, 0, 0])

SAID = {
    "5 degrees off the face: no size": (WALL, in_plan(5, DUCT, long=40000)),
    "a curved wall on a slant": (dict(WALL, curved=1), in_plan(45, DUCT)),
    "a curved wall, square": (dict(WALL, curved=1), in_plan(90, DUCT)),
    "both ends inside the wall": (WALL, in_plan(45, DUCT, long=100)),
    "a beam with no solid of its own": (dict(WALL, kind="beam", placed=1), in_plan(90, DUCT)),
    "a flex duct bending in the wall": (WALL, {"kind": "flex", "id": 10, "round": 200,
                                              "line": [[0, -1000, 0], [0, 0, 0], [577.35, 1000, 0]]}),
}
for label, (host, run) in SAID.items():
    CASES[label] = {"hosts": [host], "runs": [run], "holes": [], "allowance": 50}


# ---- hosts the run does not meet, and holes that are there already ----------

def propose(label, hosts, run, **more):
    CASES[label] = dict({"hosts": hosts, "runs": [run], "holes": [], "allowance": 50}, **more)


FAR = dict(WALL, id=2, at=[0, 90000, 0])
CUT = dict(WALL, hole=[-350, 350, -200, 200])
CUT_BOX = {"id": 100, "low": [-350, -100, -200], "high": [350, 100, 200], "corners": 1}
BESIDE = {"id": 101, "low": [360, -100, -200], "high": [900, 100, 200], "corners": 1}
propose("far walls Revit answers nothing for", [WALL, dict(FAR, refuses=1), dict(FAR, id=3, placed=1)], in_plan(90, rect(600, 300)))
propose("the wall it meets, and Revit answers nothing", [dict(WALL, refuses=1)], in_plan(90, rect(600, 300)))
propose("through an opening already cut", [CUT], in_plan(90, rect(600, 300), at=(80, 0, 0)), inserts=[BESIDE, CUT_BOX])
propose("on a slant through one", [CUT], in_plan(70, rect(100, 100)), inserts=[BESIDE, CUT_BOX])
propose("through a door", [dict(WALL, hole=[-450, 450, -6000, 1000])], in_plan(90, DUCT),
        inserts=[{"id": 102, "low": [-450, -100, -6000], "high": [450, 100, 1000], "named": {}, "door": 1}])
propose("through a hole in a slab's outline", [dict(SLAB, hole=[-350, 350, -200, 200])], through([0, 0, 1], DUCT))
propose("past the end of a wall", [WALL], in_plan(90, DUCT, at=(6200, 0, 0)))
propose("stops short of the opening", [CUT], in_plan(90, DUCT, at=(0, -3200, 0)), inserts=[CUT_BOX])
propose("a shaft beside the wall", [CUT], in_plan(90, DUCT), inserts=[dict(CUT_BOX, id=103, shaft=1, low=[-3000, 500, -3000], high=[3000, 3000, 3000]), CUT_BOX])
propose("through an opening in a curved wall", [dict(CUT, curved=1)], in_plan(90, DUCT), inserts=[CUT_BOX])
propose("through an opening in a link", [CUT], in_plan(90, DUCT), turnedLink=[1, 0, 0], linkAt=[0, 0, 0])


# ---- the audit --------------------------------------------------------------

def void(w, h, x=0, z=0, **more):
    """A rectangular opening in WALL, by its two corners."""
    return dict({"id": 100, "low": [x - w / 2, -100, z - h / 2], "high": [x + w / 2, 100, z + h / 2], "corners": 1}, **more)


def ring(points):
    return [[points[i], points[(i + 1) % len(points)]] for i in range(len(points))]


def arc(r, a, b, z=100):
    return [[r * math.cos(math.radians(a + (b - a) * k / 90)), r * math.sin(math.radians(a + (b - a) * k / 90)), z]
            for k in range(91)]


def audit(label, hole, *runs, **more):
    host = more.pop("host", WALL)
    CASES[label] = {"hosts": [host], "runs": [dict(r, id=10 + i) for i, r in enumerate(runs)], "holes": [hole], "allowance": 0}


UP = [0, 0, 1]
audit("the brief's hole", void(450, 300), in_plan(19.8, DUCT))
audit("a hole made for the slant", void(1689, 300), in_plan(19.8, DUCT))
audit("square and fitting", void(450, 300), in_plan(90, DUCT))
audit("square and 80 to one side", void(450, 300), in_plan(90, DUCT, at=(80, 0, 0)))
audit("square and 80 up", void(450, 300), in_plan(90, DUCT, at=(0, 0, 80)))
audit("insulated and too big for it", void(400, 250), in_plan(90, DUCT, jacket=50))
audit("beside the hole", void(450, 300), in_plan(45, DUCT, at=(600, 0, 0)))
audit("two sharing one hole", void(600, 300), in_plan(90, round_(100), at=(-150, 0, 0), kind="pipe"),
      in_plan(90, round_(100), at=(280, 0, 0), kind="pipe"))
audit("a flex duct is a service too", void(450, 300), dict(SAID["a flex duct bending in the wall"][1]))
audit("nothing through it", void(450, 300))
audit("in a curved wall", void(450, 300), in_plan(90, DUCT), host=dict(WALL, curved=1))
audit("no host here", void(450, 300, nohost=1), in_plan(90, DUCT))
FAMILY = {"id": 100, "low": [-225, -100, -150], "high": [225, 100, 150]}
audit("a void family, round and too small", dict(FAMILY, named={"Diameter": [300]}, low=[-150, -100, -150], high=[150, 100, 150]),
      in_plan(45, round_(200), kind="pipe"))
audit("a void family, fitting", dict(FAMILY, named={"Width": [450], "Height": [300]}), in_plan(90, DUCT))
audit("a void family with no size", dict(FAMILY, named={}), in_plan(90, DUCT))
audit("a void family with a size named twice", dict(FAMILY, named={"Width": [450, 500], "Height": [300]}), in_plan(90, DUCT))
audit("a void family with a flange", dict(FAMILY, named={"Width": [450], "Height": [300]}, low=[-300, -100, -250], high=[300, 100, 250]),
      in_plan(90, DUCT))
FLOOR = {"id": 100, "low": [-300, -200, -100], "high": [300, 200, 100]}
SQUARED = ring([[-300, -200, 100], [300, -200, 100], [300, 200, 100], [-300, 200, 100]])
audit("a floor opening, a riser fits", dict(FLOOR, curves=SQUARED), through(UP, DUCT), host=SLAB)
audit("a floor opening, a leaning riser does not", dict(FLOOR, curves=SQUARED), through([1, 0, 1], DUCT, roll=90), host=SLAB)
ELL = ring([[-300, -300, 100], [300, -300, 100], [300, 0, 100], [0, 0, 100], [0, 300, 100], [-300, 300, 100]])
audit("an L, the riser in its notch", dict(FLOOR, low=[-300, -300, -100], high=[300, 300, 100], curves=ELL),
      through(UP, rect(400, 400), at=(-60, -60, 0)), host=SLAB)
audit("a round floor opening", dict(FLOOR, low=[-150, -150, -100], high=[150, 150, 100], curves=[arc(150, 0, 180), arc(150, 180, 360)]),
      through(UP, round_(200)), host=SLAB)
audit("a square duct in a round hole of its own width", dict(FLOOR, low=[-150, -150, -100], high=[150, 150, 100],
      curves=[arc(150, 0, 180), arc(150, 180, 360)]), through(UP, rect(290, 290)), host=SLAB)
audit("a sketch that does not close", dict(FLOOR, curves=SQUARED[:3]), through(UP, DUCT), host=SLAB)
audit("a shaft with a riser", dict(FLOOR, shaft=1, low=[-300, -200, -3000], high=[300, 200, 3000], curves=SQUARED), through(UP, DUCT, long=9000))
audit("a shaft and a level duct in it", dict(FLOOR, shaft=1, low=[-300, -200, -3000], high=[300, 200, 3000], curves=SQUARED),
      through([1, 0, 0], DUCT))


# ---- the sleeves ------------------------------------------------------------

SLEEVES = {}


def sleeve(label, run, needs, off=None, wide=200, high=0, long=200, along=(0, 1, 0), free=False, gap=0, host=WALL):
    """A sleeve `long` along `along`, round or `wide` x `high`, with one run through it."""
    along = unit(along)
    side = unit(cross([0, 0, 1], along)) if abs(along[2]) < 0.99 else [1.0, 0.0, 0.0]
    up = cross(along, side)
    half = [abs(along[i]) * long / 2 + (wide / 2 * math.sqrt(1 - along[i] ** 2) if not high
            else abs(side[i]) * wide / 2 + abs(up[i]) * high / 2) for i in range(3)]
    hole = {"id": 100, "low": [-h for h in half], "high": half, "hand": side, "facing": along,
            "named": {"Width": [wide], "Height": [high]} if high else {"Diameter": [wide]}}
    if free:
        hole["nohost"] = 1
    CASES[label] = {"hosts": [host], "runs": [run], "holes": [hole], "allowance": 0, "sleeve": 1, "gap": gap}
    SLEEVES[label] = (needs, off)


def tan(degrees):
    return math.tan(math.radians(degrees))


PIPE = round_(150)
sleeve("a pipe square through its sleeve", in_plan(90, PIPE, kind="pipe"), 150)
sleeve("a pipe at 60 to the wall", in_plan(60, PIPE, kind="pipe"), 150 / math.cos(math.radians(30)) + 200 * tan(30), 30)
sleeve("the same with 25 insulation and a gap of 10", in_plan(60, PIPE, kind="pipe", jacket=25), 200 / math.cos(math.radians(30)) + 200 * tan(30) + 20, 30, gap=10)
sleeve("a pipe climbing 30 through it", rising(30, PIPE, kind="pipe"), 150 / math.cos(math.radians(30)) + 200 * tan(30), 30)
sleeve("a sleeve laid along the slanted pipe", in_plan(60, PIPE, kind="pipe"), 150, along=(0.5, math.sqrt(0.75), 0), free=True)
sleeve("a fall of 1 in 100", rising(-0.573, PIPE, kind="pipe"), 150)
sleeve("a riser leaning 20 through a slab's sleeve", through([math.sin(math.radians(20)), 0, math.cos(math.radians(20))], PIPE, kind="pipe"),
       150 / math.cos(math.radians(20)) + 200 * tan(20), 20, along=(0, 0, 1), host=SLAB)
sleeve("a duct at 60 to the wall, a sleeve read by its Width", in_plan(60, DUCT), 350 / math.cos(math.radians(30)) + 200 * tan(30), 30, wide=600, high=300)
sleeve("a duct that climbs, a sleeve read by its Width", rising(30, DUCT), 350, 30, wide=600, high=300)

# WHERE A SLEEVE KEEPS ITS SIZE (row 5b-2978): the words its row holds, and those it must not.
KEPT = {}


def kept(label, named, typed, words, without=(), degrees=90, wide=610):
    """An opening family with `named` on the placed one and `typed` on its type, a d152 pipe through it."""
    sleeve(label, in_plan(degrees, round_(152), kind="pipe"), 0, wide=wide, high=wide)
    del SLEEVES[label]
    CASES[label]["holes"][0].update({"named": named, "typed": typed})
    KEPT[label] = (words, without)


TYPED = {"Width": [610], "Height": [610]}
MANY = dict(("Side %d" % i, [10 * i]) for i in range(1, 10))
kept("a size on the type, square", {}, TYPED, ["(Width on its type = 610 mm)", "needs 152 mm", "ok, 458 mm spare"])
kept("a size on the type, 25 degrees off", {}, TYPED, ["(Width on its type = 610 mm)", "needs 261 mm", "25 degrees off the sleeve's own line over 200 mm of sleeve"], degrees=65)
kept("a Width on both, the placed one wins", {"Width": [160]}, TYPED, ["(Width = 160 mm)", "ok, 8 mm spare"], ["on its type"])
kept("a Width on the placed one, a Diameter on the type", {"Width": [610]}, {"Diameter": [100]}, ["(Width = 610 mm)", "ok, 458 mm spare"], ["on its type", "UNDERSIZED"])
kept("a Width of 0 on the placed one", {"Width": [0]}, TYPED, ["(Width on its type = 610 mm)"])
kept("two of one name on the type", {}, {"Width": [610, 300]}, ["TWO OR MORE parameters are named 'Width' on its type", "NOT read"], ["needs"])
kept("two of one name on the placed one", {"Width": [610, 300]}, TYPED, ["TWO OR MORE parameters are named 'Width' - asked"], ["needs"])
kept("no size by any name", {"Bore": [610], "Swing Angle": [1], "Hole Count": [3], "Offset": [0]}, dict(MANY, Depth=[200]),
     ["NOT CHECKED - not a pass", "Tried Diameter,", "The lengths it has: Bore 610 mm on it; Depth 200 mm, Side 1 10 mm,", "and 2 more on its type"],
     ["Angle", "Count", "Offset", "to the list"])
kept("no length at all", {}, {}, ["The lengths it has: none, on it or on its type"])


def build_and_run(tfm, work):
    propose = io.open(card("propose-mep-openings"), encoding="utf-8").read()
    audited = io.open(card("audit-mep-openings"), encoding="utf-8").read()
    text = STAND_INS + HARNESS
    for name in ("notFitting", "fitNotRead"):   # version 3 of the audit left neither
        text = text.replace("%%(%s)s" % name, name if "var %s =" % name in audited else "new List<ElementId>()")
    text = text.replace("%(opened)s", "openedAlready" if "var openedAlready =" in propose else "new List<string>()")
    text = text.replace("%(propose)s", propose).replace("%(audit)s", audited)
    text = text.replace("%(sleeve)s", io.open(card("check-sleeve-size"), encoding="utf-8").read())
    os.makedirs(work, exist_ok=True)
    for name, body in (("Program.cs", text), ("HeronDelete.csproj", RUNNER.PROJECT % tfm),
                       ("cases.json", json.dumps(list(CASES.values())))):
        with io.open(os.path.join(work, name), "w", encoding="utf-8") as fh:
            fh.write(body)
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
    if ran.returncode != 0 or len(lines) != len(CASES):
        print("\n".join("    " + line for line in lines[-25:]))
        return None
    return dict(zip(CASES, [json.loads(line) for line in lines]))


def block(name):
    text = io.open(card(name), encoding="utf-8").read()
    found = re.search(r"// ---- THE HOLE A RUN NEEDS: begin.*?// ---- THE HOLE A RUN NEEDS: end", text, re.S)
    return found.group(0) if found else None


def main():
    print("openings on a slant - %s" % ROOT)
    ours, theirs = block("propose-mep-openings"), block("audit-mep-openings")
    check(ours is not None and ours == theirs, "both cards carry the sizing block, word for word the same")

    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no .NET SDK that builds for a runtime this machine has. This is not a pass.")
        return 3
    work = tempfile.mkdtemp(prefix="heron-slant-")
    try:
        said = build_and_run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here at all. This is not a pass.")
        return 3
    finally:
        shutil.rmtree(work, ignore_errors=True)
    check(said is not None, "the three cards build whole on the stand-in and answer every case")
    if said is None:
        return 1

    for label, (host, run, by_hand, first, allowance, words, without) in SIZES.items():
        got = said[label]
        lines = got.get("proposals") or [l for l in got.get("linkedMatches", []) if " - opening " in l]
        line = lines[0] if len(lines) == 1 else ""
        size_ = re.search(r"opening (\d+) x (\d+) mm", line)
        if not size_:
            check(False, "%s: one size given - %s" % (label, got.get("threw") or got))
            continue
        a, b = int(size_.group(1)), int(size_.group(2))
        if "turnedLink" in CASES[label]:
            turned = CASES[label]["turnedLink"]
            host = dict(host, n=[-turned[1], turned[0], 0], a=turned)
            first = turned
        wide, high, middle = traced(host, run, first)
        want = tuple(int(math.ceil(round(v + 2 * allowance, 2))) for v in (wide, high))
        # The size is rounded up, so a traced rim may stand a hair under the true one.
        check(abs(a - want[0]) <= 1 and abs(b - want[1]) <= 1,
              "%s: %d x %d, traced %.1f x %.1f" % (label, a, b, wide + 2 * allowance, high + 2 * allowance))
        if by_hand:
            check((a, b) == by_hand, "%s: by hand %d x %d, given %d x %d" % ((label,) + by_hand + (a, b)))
        centre = [int(v) for v in re.search(r"centred at (-?\d+), (-?\d+), (-?\d+)", line).groups()]
        check(all(abs(c - m) <= 1.01 for c, m in zip(centre, middle)),
              "%s: centred %s, traced %s" % (label, centre, [round(m) for m in middle]))
        for word in words:
            check(word in line, "%s: says '%s' - %s" % (label, word, line))
        for word in without:
            check(word not in line, "%s: does not say '%s' - %s" % (label, word, line))

    got = said["5 degrees off the face: no size"]
    check(not got.get("proposals") and got.get("hosts") == 0 and "no size is given" in " ".join(got.get("unmeasured", []))
          and "5 degrees off the face of the wall" in " ".join(got["unmeasured"]),
          "a run almost along the wall gets no size, and why is said: %s" % got)
    got = said["a curved wall on a slant"]
    check("450 x 300" in " ".join(got.get("proposals", [])) and "SQUARE CROSSING ONLY" in " ".join(got["proposals"])
          and "curved" in " ".join(got["proposals"]), "a curved wall keeps the square size and says so: %s" % got)
    got = said["a curved wall, square"]
    check("450 x 300" in " ".join(got.get("proposals", [])) and "ONLY" not in " ".join(got["proposals"]),
          "a curved wall crossed square says nothing more: %s" % got)
    got = said["both ends inside the wall"]
    check("SQUARE CROSSING ONLY" in " ".join(got.get("proposals", [])) and "starts and ends inside" in " ".join(got["proposals"]),
          "a piece inside the wall says its slant is not worked out: %s" % got)
    got = said["a beam with no solid of its own"]
    check(not got.get("proposals") and "no solid of its own" in " ".join(got.get("unmeasured", [])),
          "a host with no solid is said, not passed over: %s" % got)
    got = said["a flex duct bending in the wall"]
    check(len(got.get("proposals", [])) == 1 and "opening 3" in got["proposals"][0] and "x 300 mm" in got["proposals"][0]
          and "crosses at 60 degrees" in got["proposals"][0], "a flex run is one hole, sized at both faces: %s" % got)

    def opened(label, *words):
        got = said[label]
        line = " ".join(got.get("opened", []))
        check(not got.get("proposals") and len(got.get("opened", [])) == 1 and got["opened"][0] and not got.get("unmeasured"),
              "%s: nothing proposed, and one line says why - %s" % (label, got))
        for word in words:
            check(word in line, "%s: says '%s' - %s" % (label, word, line))

    got = said["far walls Revit answers nothing for"]
    check(len(got.get("proposals", [])) == 1 and got.get("unmeasured") == [], "a wall nowhere near the run is never listed: %s" % got)
    got = said["the wall it meets, and Revit answers nothing"]
    check("host 1: Revit could not work out" in " ".join(got.get("unmeasured", [])), "one the run does meet still is: %s" % got)
    opened("through an opening already cut", "service 10 goes through opening 100 already in wall 1: nothing is proposed there - AUDIT_MEP_OPENINGS")
    opened("on a slant through one", "opening 100 already in wall 1")
    opened("through a door", "goes through door 102 already in wall 1", "look at it")
    opened("through a hole in a slab's outline", "a hole in the outline of slab 1")
    opened("a shaft beside the wall", "opening 100 already in wall 1")
    opened("through an opening in a curved wall", "opening 100 already in wall 1")
    for label in ("past the end of a wall", "stops short of the opening"):
        got = said[label]
        check(got.get("opened") == [] and got.get("proposals") == [] and got.get("unmeasured") == [], "%s: no hole is made up - %s" % (label, got))
    got = said["through an opening in a link"]
    check("goes through a hole in its outline already" in " ".join(got.get("linkedMatches", [])) and got.get("opened") == [],
          "a hole in a linked wall is said among the links: %s" % got)

    def row(label):
        got = said[label]
        return " ".join(got.get("findings", [])[1:]) or got.get("threw", ""), got

    def judged(label, bad, unread, *words):
        line, got = row(label)
        check((got.get("notFitting") == ["100"]) == bad and (got.get("fitNotRead") == ["100"]) == unread,
              "%s: %s, %s - %s" % (label, "does not fit" if bad else "not listed as not fitting",
                                   "not read" if unread else "read", line))
        for word in words:
            check(word in line, "%s: says '%s' - %s" % (label, word, line))
        check("OK - " not in line or not (bad or unread), "%s: never OK when it is not" % label)

    judged("the brief's hole", True, False, "TOO SMALL: needs 1589 x 200 mm where it crosses", "20 degrees to the wall", "the hole is 450 x 300 mm")
    judged("a hole made for the slant", False, False, "OK - ", "it fits: 50 mm left")
    judged("square and fitting", False, False, "OK - Ducts 10 through it", "50 mm left at the smallest side")
    judged("square and 80 to one side", True, False, "TOUCHES THE EDGE", "30 mm past one side of it")
    judged("square and 80 up", True, False, "TOUCHES THE EDGE", "30 mm past its top")
    judged("insulated and too big for it", True, False, "TOO SMALL: needs 450 x 300 mm", "with its 50 mm insulation")
    judged("beside the hole", False, False, "NOT THROUGH IT", "beside the hole")
    judged("two sharing one hole", True, False, "COMBINED - 2 services", "1 of them fit(s) through it, 100 mm left",
           "Pipes 11 TOUCHES THE EDGE")
    judged("a flex duct is a service too", False, False, "Flex Ducts 10 through it, and it fits")
    judged("nothing through it", False, False, "STALE")
    judged("in a curved wall", False, True, "SIZE NOT READ", "curved")
    judged("no host here", False, True, "SIZE NOT READ", "UNHOSTED")
    judged("a void family, round and too small", True, False, "TOO SMALL: needs 483 x 200 mm", "the hole is 300 mm round")
    judged("a void family, fitting", False, False, "it fits: 50 mm left")
    judged("a void family with no size", False, True, "SIZE NOT READ", "keeps no Diameter")
    judged("a void family with a size named twice", False, True, "SIZE NOT READ", "2 parameters share the name 'Width'")
    judged("a void family with a flange", False, True, "where it sits could not be read")
    judged("a floor opening, a riser fits", False, False, "it fits: 100 mm left")
    judged("a floor opening, a leaning riser does not", True, False, "TOO SMALL", "45 degrees to the slab")
    judged("an L, the riser in its notch", True, False, "TOUCHES THE EDGE")
    judged("a round floor opening", False, False, "it fits: 50 mm left")
    judged("a square duct in a round hole of its own width", True, False, "TOO SMALL: needs 290 x 290 mm", "300 mm round")
    judged("a sketch that does not close", False, True, "does not read as closed loops")
    judged("a shaft with a riser", False, False, "it fits: 100 mm left")
    judged("a shaft and a level duct in it", False, False, "runs level in the shaft")

    for label, (needs, off) in SLEEVES.items():
        line = " ".join(said[label].get("findings", [])[1:]) or said[label].get("threw", "")
        got = re.search(r"needs ([\d.]+) mm", line)
        check(got is not None and abs(float(got.group(1)) - needs) < 0.1, "%s: needs %.1f by hand - %s" % (label, needs, line))
        check(("%s degrees off the sleeve's own line" % off in line) if off else "degrees" not in line,
              "%s: the angle is said when it counts, and only then - %s" % (label, line))

    for label, (words, without) in KEPT.items():
        line = " ".join(said[label].get("findings", [])[1:]) or said[label].get("threw", "")
        check(all(word in line for word in words) and not any(word in line for word in without), "%s: %s" % (label, line))

    print("\n%d case(s), %d check(s) failed" % (len(CASES), len(RUNNER.FAILURES)))
    return 1 if RUNNER.FAILURES else 0


if __name__ == "__main__":
    sys.exit(main())
