#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Path reinforcement stands in its slab, or nothing is kept - PLACE_PATH_REINFORCEMENT's
whole C#, run against a stand-in slab (row 5b-3131).

    python tests/test_bars_stand_in_the_slab_run.py             # this repository
    python tests/test_bars_stand_in_the_slab_run.py <folder>    # another copy of it

WHY IT EXISTS. A line along a slab's edge, drawn left to right, laid every bar outside
the slab, and the reply said "placed and read it back". Revit only warns.

The stand-in lays bars as Revit was seen to: to the right of the way the line is drawn,
to its left with flip. The slab is 6000 x 4000, 200 deep. What Revit itself lays NEEDS
REAL REVIT.
"""

import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "support"))
import cards_run as RUN                                           # noqa: E402

check = RUN.check
CARD = "place-path-reinforcement"

HARNESS = r"""
namespace HeronBars.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public class ElementId
    {
        public int N; public ElementId(int n) { N = n; } public override string ToString() { return N.ToString(); }
        public static readonly ElementId InvalidElementId = new ElementId(-1);
        public override bool Equals(object o) { return o is ElementId && ((ElementId)o).N == N; }
        public override int GetHashCode() { return N; }
        public static bool operator ==(ElementId a, ElementId b) { return Equals(a, b); }
        public static bool operator !=(ElementId a, ElementId b) { return !Equals(a, b); }
    }
    public class XYZ
    {
        public double X, Y, Z;
        public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; }
        public static XYZ BasisZ { get { return new XYZ(0, 0, 1); } }
        public double DotProduct(XYZ o) { return X * o.X + Y * o.Y + Z * o.Z; }
        public XYZ CrossProduct(XYZ o) { return new XYZ(Y * o.Z - Z * o.Y, Z * o.X - X * o.Z, X * o.Y - Y * o.X); }
        public double GetLength() { return Math.Sqrt(DotProduct(this)); }
        public double DistanceTo(XYZ o) { return (this - o).GetLength(); }
        public static XYZ operator *(XYZ a, double k) { return new XYZ(a.X * k, a.Y * k, a.Z * k); }
        public static XYZ operator +(XYZ a, XYZ b) { return new XYZ(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static XYZ operator -(XYZ a, XYZ b) { return new XYZ(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
    }
    public class Transform { public XYZ Origin; }
    public class Curve
    {
        public XYZ A, B;
        public double Length { get { return A.DistanceTo(B); } }
        public XYZ GetEndPoint(int i) { return i == 0 ? A : B; }
        public XYZ Evaluate(double at, bool normal) { return A + (B - A) * at; }
        public IList<XYZ> Tessellate() { return new[] { A, B }; }
        public Curve CreateTransformed(Transform t) { return new Line { A = A + t.Origin, B = B + t.Origin }; }
    }
    public class Line : Curve { public static Line CreateBound(XYZ a, XYZ b) { return new Line { A = a, B = b }; } }
    public class LocationCurve { public Curve Curve; }
    public class BoundingBoxXYZ { public XYZ Min, Max; }
    public class Options { }
    public class GeometryObject { }
    public class SolidCurveIntersectionOptions { }
    public class SolidCurveIntersection { public List<Curve> Parts = new List<Curve>(); public int SegmentCount { get { return Parts.Count; } } public Curve GetCurveSegment(int i) { return Parts[i]; } }
    public class Solid : GeometryObject
    {
        public BoundingBoxXYZ Box; public double Volume = 1;
        public SolidCurveIntersection IntersectWithCurve(Curve c, SolidCurveIntersectionOptions o)
        {
            double from = 0, to = 1;
            Action<double, double, double, double> cut = (a, d, low, high) =>
            {
                if (Math.Abs(d) < 1e-9) { if (a < low - 1e-9 || a > high + 1e-9) to = -1; return; }
                var p = (low - a) / d; var q = (high - a) / d;
                from = Math.Max(from, Math.Min(p, q)); to = Math.Min(to, Math.Max(p, q));
            };
            var way = c.B - c.A;
            cut(c.A.X, way.X, Box.Min.X, Box.Max.X); cut(c.A.Y, way.Y, Box.Min.Y, Box.Max.Y); cut(c.A.Z, way.Z, Box.Min.Z, Box.Max.Z);
            var got = new SolidCurveIntersection();
            if (to - from > 1e-9) got.Parts.Add(new Line { A = c.Evaluate(from, true), B = c.Evaluate(to, true) });
            return got;
        }
    }
    public enum StorageType { Integer, Double, ElementId }
    public enum BuiltInParameter { PATH_REIN_FACE_WALL, PATH_REIN_FACE_SLAB, PATH_REIN_SPACING, PATH_REIN_LENGTH_1, PATH_REIN_ALTERNATING, PATH_REIN_TYPE_1, PATH_REIN_NUMBER_OF_BARS }
    public class Parameter
    {
        public double D; public int I; public ElementId Id; public StorageType StorageType; public bool IsReadOnly; public string[] Words;
        public bool Set(double v) { D = v; return true; } public bool Set(int v) { I = v; return true; }
        public double AsDouble() { return D; } public int AsInteger() { return I; } public ElementId AsElementId() { return Id; }
        public string AsValueString() { return Words == null ? I.ToString() : Words[I]; }
    }
    public class Element
    {
        public ElementId Id; public string Name = ""; public bool IsValidObject = true; public BoundingBoxXYZ Box; public object Location;
        public Dictionary<BuiltInParameter, Parameter> P = new Dictionary<BuiltInParameter, Parameter>();
        public Parameter get_Parameter(BuiltInParameter p) { return P.ContainsKey(p) ? P[p] : null; }
        public virtual BoundingBoxXYZ get_BoundingBox(object view) { return Box; }
        public IEnumerable<GeometryObject> get_Geometry(Options o) { return new GeometryObject[] { new Solid { Box = Box } }; }
    }
    public class Floor : Element { }
    public class Wall : Element { public XYZ Orientation; }
    public class CurveElement : Element { public Curve GeometryCurve; }
    public class RebarBarType : Element { public double BarNominalDiameter; }
    public enum RebarStyle { Standard, StirrupTie }
    public class RebarHookType : Element { public RebarStyle Style; }
    public class PathReinforcementType : Element { public static ElementId CreateDefaultPathReinforcementType(Document d) { return null; } }
    public class RebarInSystem : Element
    {
        public PathReinforcement Of;
        private int Whole { get { return 1 + (int)Math.Floor(Of.Path.Length / Of.P[BuiltInParameter.PATH_REIN_SPACING].D); } }
        public int NumberOfBarPositions { get { return Whole; } }
        public IList<Curve> GetCenterlineCurves(bool a, bool b, bool c) { return new Curve[] { Of.Bar() }; }
        public Transform GetBarPositionTransform(int at) { return new Transform { Origin = (Of.Path.B - Of.Path.A) * (at / (double)Math.Max(1, Whole - 1)) }; }
    }
    public class PathReinforcement : Element
    {
        public static int Made; public Curve Path; public bool Flip; public ElementId Host, Bars, Drawn;
        public Curve Bar()
        {
            var along = (Path.B - Path.A) * (1 / Path.Length);
            var side = along.CrossProduct(XYZ.BasisZ) * (Flip ? -1 : 1);
            var from = Path.A + XYZ.BasisZ * (-50 / 304.8);
            return new Line { A = from, B = from + side * P[BuiltInParameter.PATH_REIN_LENGTH_1].D };
        }
        public override BoundingBoxXYZ get_BoundingBox(object view)
        {
            var one = Bar(); var all = new[] { one.A, one.B, one.A + (Path.B - Path.A), one.B + (Path.B - Path.A) };
            return new BoundingBoxXYZ { Min = new XYZ(all.Min(p => p.X), all.Min(p => p.Y), all.Min(p => p.Z)), Max = new XYZ(all.Max(p => p.X), all.Max(p => p.Y), all.Max(p => p.Z)) };
        }
        public IList<ElementId> GetRebarInSystemIds() { return new[] { Bars }; }
        public IList<ElementId> GetCurveElementIds() { return new[] { Drawn }; }
        public static PathReinforcement Create(Document doc, Element host, IList<Curve> curves, bool flip, ElementId type, ElementId bar, ElementId h1, ElementId h2)
        {
            Made++;
            var one = doc.Add(new PathReinforcement { Path = curves[0], Flip = flip, Host = host.Id });
            one.Bars = doc.Add(new RebarInSystem { Of = one }).Id;
            one.Drawn = doc.Add(new CurveElement { GeometryCurve = curves[0] }).Id;
            one.P[BuiltInParameter.PATH_REIN_SPACING] = new Parameter { StorageType = StorageType.Double, D = 1 };
            one.P[BuiltInParameter.PATH_REIN_LENGTH_1] = new Parameter { StorageType = StorageType.Double, D = 1 };
            one.P[BuiltInParameter.PATH_REIN_FACE_SLAB] = new Parameter { StorageType = StorageType.Integer, Words = new[] { "Top", "Bottom" } };
            one.P[BuiltInParameter.PATH_REIN_TYPE_1] = new Parameter { StorageType = StorageType.ElementId, Id = bar };
            one.P[BuiltInParameter.PATH_REIN_NUMBER_OF_BARS] = new Parameter { I = 29 };
            return one;
        }
    }
    public class RebarHostData
    {
        private Document D; private Element E;
        public static bool IsValidHost(Element e) { return true; }
        public static RebarHostData GetRebarHostData(Element e) { return new RebarHostData { D = Document.Last, E = e }; }
        public IList<PathReinforcement> GetPathReinforcementsInHost() { return D.All.OfType<PathReinforcement>().Where(p => p.Host == E.Id).ToList(); }
    }
    public class Document
    {
        public static Document Last; public List<Element> All = new List<Element>(); private int Next = 100;
        public Document() { Last = this; }
        public T Add<T>(T e) where T : Element { e.Id = new ElementId(Next++); All.Add(e); return e; }
        public Element GetElement(ElementId id) { return All.FirstOrDefault(e => e.Id == id); }
        public void Regenerate() { }
        public void Delete(ElementId id)
        {
            var gone = GetElement(id); var path = gone as PathReinforcement;
            All.RemoveAll(e => e.Id == id || path != null && (e.Id == path.Bars || e.Id == path.Drawn)); gone.IsValidObject = false;
        }
    }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private Document D; private Type T;
        public FilteredElementCollector(Document d) { D = d; }
        public FilteredElementCollector OfClass(Type t) { T = t; return this; }
        public IEnumerator<Element> GetEnumerator() { return D.All.Where(e => T.IsInstanceOfType(e)).GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
}

namespace HeronBars
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronBars.Stand;

    public static class Program
    {
        private static Dictionary<string, object> Card(Document doc, IList<Element> elements, IList<Curve> path, string bars, string barLength,
            string face, bool flip, string hook, string pathReinforcementType)
        {
#line 1 "place-path-reinforcement/fragment.cs"
%(card)s
#line default
            return %(card.said)s;
        }

        public static int Main(string[] args)
        {
            foreach (var one in JsonDocument.Parse(File.ReadAllText(args[0])).RootElement.EnumerateArray())
            {
                var doc = new Document();
                var slab = doc.Add(new Floor { Name = "Slab 200", Box = new BoundingBoxXYZ { Min = new XYZ(0, 0, -200 / 304.8), Max = new XYZ(6000 / 304.8, 4000 / 304.8, 0) } });
                doc.Add(new RebarBarType { Name = "10M", BarNominalDiameter = 10 / 304.8 });
                doc.Add(new PathReinforcementType { Name = "Path 1" });
                Dictionary<string, object> said = null;
                foreach (var call in one.EnumerateArray())
                {
                    var n = call.EnumerateArray().Take(4).Select(v => v.GetDouble() / 304.8).ToArray();
                    PathReinforcement.Made = 0;
                    said = Card(doc, new List<Element> { slab }, new List<Curve> { new Line { A = new XYZ(n[0], n[1], 0), B = new XYZ(n[2], n[3], 0) } },
                        "10M @ 200", "1200", call[5].GetString(), call[4].GetBoolean(), "none", "only");
                }
                said["made"] = PathReinforcement.Made;
                said["strips"] = doc.All.OfType<PathReinforcement>().Select(p => p.get_BoundingBox(null)).Select(b => Math.Round(b.Min.Y * 304.8) + ".." + Math.Round(b.Max.Y * 304.8)).ToList();
                Console.WriteLine(JsonSerializer.Serialize(said));
            }
            return 0;
        }
    }
}
"""

EAST, WEST = [200, 0, 5800, 0], [5800, 0, 200, 0]


def line(way, flip=False, face="top"):
    return way + [flip, face]


# what, the calls one after another, the strips left (y in mm), the outcome, words of the answer
CASES = [
    ("a line along the edge, bars into the slab: as before", [line(WEST)], ["0..1200"], RUN.KEPT, "read it back"),
    ("drawn the other way: laid to the slab's side, and said", [line(EAST)], ["0..1200"], RUN.KEPT, "laid to its other side"),
    ("flip true, right as asked", [line(EAST, True)], ["0..1200"], RUN.KEPT, "read it back"),
    ("flip true, wholly outside: refused, never turned back", [line(WEST, True)], [], RUN.REFUSED, "With flip true every bar stands outside"),
    ("a line 5 m off the slab: refused, nothing kept", [line([200, -5000, 5800, -5000])], [], RUN.REFUSED, "does not lie on"),
    ("a line inside the slab: Revit's own side, as before", [line([200, 2000, 5800, 2000])], ["800..2000"], RUN.KEPT, "read it back"),
    ("the same call twice: the second is refused", [line(WEST), line(WEST)], ["0..1200"], RUN.REFUSED, "already holds path reinforcement"),
    ("the same line drawn the other way: refused too", [line(WEST), line(EAST)], ["0..1200"], RUN.REFUSED, "already holds path reinforcement"),
    ("the same line on the other face is another strip", [line(WEST), line(WEST, face="bottom")], ["0..1200", "0..1200"], RUN.KEPT, "read it back"),
    ("the same line to its other side is another strip",
     [line([200, 2000, 5800, 2000]), line([200, 2000, 5800, 2000], True)], ["800..2000", "2000..3200"], RUN.KEPT, "read it back"),
    ("a line that crosses it is another strip",
     [line([200, 2000, 5800, 2000]), line([3000, 200, 3000, 3800])], ["800..2000", "200..3800"], RUN.KEPT, "read it back"),
    ("bars 30 mm into the slab are not called outside", [line([200, 30, 5800, 30])], ["-1170..30"], RUN.KEPT, "Only 3 % of the bars' length"),
    ("bars mostly past the edge are said", [line([200, 300, 5800, 300])], ["-900..300"], RUN.KEPT, "Only 25 % of the bars' length"),
]


def body(bench):
    said = bench.run(HARNESS, {"card": CARD}, [one[1] for one in CASES])
    if not check(said is not None, "the card's C# builds and answers every case (%s)" % bench.tfm):
        return
    for (what, _, strips, word, words), got in zip(CASES, said):
        check(got["strips"] == strips and bench.word(CARD, got) == word and words in " ".join(got["findings"]), what,
              (got["strips"], bench.word(CARD, got), got["findings"]))
        # A strip made and deleted for a refusal leaves its slab counted as changed.
        check(got["made"] == (0 if word == RUN.REFUSED else 1), "  and %s made" % ("nothing was" if word == RUN.REFUSED else "one strip was"), got["made"])


if __name__ == "__main__":
    sys.exit(RUN.suite("Path reinforcement stands in its slab (row 5b-3131)", body))
