#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A string outside a wall stands outside it, and no size is drawn twice.

    python tests/test_dimensions_stand_where_asked_run.py

Row 5b-3135, seen on Revit 2024 and not a proof. DIMENSION_ELEMENT_FACES asked for a
room beside the MIDDLE of a wall only, so a partition meeting it there hid the rooms
and the string went inside; an overall over two references was the same number twice;
and a wall strung to its own ends at a corner was not said to be.

THE CARD IS RUN, all of it, against a plan with walls and rooms in it
(tests/support/cards_run). The stand-in walls are 200 thick, drawn along x at y 0, and
a room is a rectangle. What Revit itself answers is NEEDS REAL REVIT.

    python tests/test_dimensions_stand_where_asked_run.py <folder>

runs it on an older tree's card, to see it fail there.

EXIT CODES: 0 as described, 1 it is not, 3 no .NET SDK here, so NOTHING was checked.
"""

import importlib.util
import os
import sys

_SPEC = importlib.util.spec_from_file_location(
    "cards_run", os.path.join(os.path.dirname(os.path.abspath(__file__)), "support", "cards_run.py"))
RUN = importlib.util.module_from_spec(_SPEC)
_SPEC.loader.exec_module(RUN)
check = RUN.check
CARD = "dimension-element-faces"

HARNESS = r"""
namespace HeronStrings.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public enum ViewType { FloorPlan, Schedule, DrawingSheet }
    public enum WallFunction { Interior, Exterior }
    public enum ViewDetailLevel { Fine }
    public enum BuiltInParameter { VIEW_PHASE }
    public class ElementId
    {
        public long N; public ElementId(long n) { N = n; }
        public override string ToString() { return N.ToString(); }
        public override bool Equals(object o) { return o is ElementId && ((ElementId)o).N == N; }
        public override int GetHashCode() { return N.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public class XYZ
    {
        public double X, Y, Z;
        public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; }
        public static XYZ BasisZ { get { return new XYZ(0, 0, 1); } }
        public double DotProduct(XYZ o) { return X * o.X + Y * o.Y + Z * o.Z; }
        public XYZ CrossProduct(XYZ o) { return new XYZ(Y * o.Z - Z * o.Y, Z * o.X - X * o.Z, X * o.Y - Y * o.X); }
        public double GetLength() { return Math.Sqrt(DotProduct(this)); }
        public XYZ Normalize() { var l = GetLength(); return new XYZ(X / l, Y / l, Z / l); }
        public XYZ Negate() { return this * -1; }
        public static XYZ operator *(XYZ a, double k) { return new XYZ(a.X * k, a.Y * k, a.Z * k); }
        public static XYZ operator /(XYZ a, double k) { return a * (1 / k); }
        public static XYZ operator +(XYZ a, XYZ b) { return new XYZ(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static XYZ operator -(XYZ a, XYZ b) { return a + b * -1; }
    }
    public class Curve { public XYZ A, B; public XYZ GetEndPoint(int end) { return end == 0 ? A : B; } public XYZ Evaluate(double at, bool normal) { return A + (B - A) * at; } }
    public class Line : Curve { public XYZ Direction { get { return (B - A).Normalize(); } } public static Line CreateBound(XYZ a, XYZ b) { return new Line { A = a, B = b }; } }
    public class Location { }
    public class ElementArray : List<Element> { }
    public class LocationCurve : Location { public Curve Curve; public ElementArray[] Joins = { new ElementArray(), new ElementArray() }; public ElementArray get_ElementsAtJoin(int end) { return Joins[end]; } }
    public class GeometryObject { }
    public class Reference { public double At; public Reference() { } public Reference(Element of) { } }
    public class ReferenceArray : List<Reference> { public void Append(Reference one) { Add(one); } }
    public class Face { public Reference Reference; }
    public class PlanarFace : Face { public XYZ FaceNormal, Origin; }
    public class CylindricalFace : Face { }
    public class FaceArray : List<Face> { public int Size { get { return Count; } } }
    public class Solid : GeometryObject { public FaceArray Faces = new FaceArray(); }
    public class Options { public bool ComputeReferences, IncludeNonVisibleObjects; public ViewDetailLevel DetailLevel; }
    public class BoundingBoxXYZ { public XYZ Min, Max; }
    public class Category { public string Name; }
    public class Parameter { public ElementId AsElementId() { return new ElementId(-1); } }
    public class Element
    {
        public ElementId Id; public string Name = ""; public Location Location; public Solid Shape = new Solid(); public Category Category; public Document Document;
        public ElementId LevelId = new ElementId(1); public BoundingBoxXYZ Box;
        public IEnumerable<GeometryObject> get_Geometry(Options options) { return new GeometryObject[] { Shape }; }
        public BoundingBoxXYZ get_BoundingBox(View view) { return Box; }
        public Parameter get_Parameter(BuiltInParameter one) { return null; }
    }
    public class Phase : Element { }
    public class CurtainGridLine : Element { public Curve FullCurve; }
    public class CurtainGrid { public IList<ElementId> GetUGridLineIds() { return null; } public IList<ElementId> GetVGridLineIds() { return null; } public IList<ElementId> GetPanelIds() { return null; } public IList<ElementId> GetMullionIds() { return null; } }
    public class WallType { public WallFunction Function; }
    public class Wall : Element
    {
        public XYZ Orientation; public CurtainGrid CurtainGrid; public double Width; public WallType WallType = new WallType();
        public bool IsStackedWall; public IList<ElementId> GetStackedWallMemberIds() { return null; }
    }
    public class MEPCurve : Element { }
    public class FamilyInstance : Element { }
    public class BoundarySegment { public ElementId ElementId; }
    public class SpatialElementBoundaryOptions { }
    public class SpatialElement : Element { public IList<IList<BoundarySegment>> GetBoundarySegments(SpatialElementBoundaryOptions o) { return null; } }
    public class Room : SpatialElement { public double X0, X1, Y0, Y1; }
    public class Space : SpatialElement { }
    public class View : Element { public ViewType ViewType; public XYZ ViewDirection = XYZ.BasisZ, RightDirection = new XYZ(1, 0, 0), UpDirection = new XYZ(0, 1, 0), Origin = new XYZ(0, 0, 0); }
    public class View3D : View { }
    public class DimensionSegment { public double? Value; }
    public class DimensionSegmentArray : List<DimensionSegment> { public int Size { get { return Count; } } }
    public class Dimension : Element { public double? Value; public DimensionSegmentArray Segments = new DimensionSegmentArray(); public Line At; }
    public static class PartUtils
    {
        public static bool HasAssociatedParts(Document d, ElementId id) { return false; }
        public static IList<ElementId> GetAssociatedParts(Document d, ElementId id, bool a, bool b) { return new List<ElementId>(); }
    }
    public class Creation
    {
        public Document Of;
        public Dimension NewDimension(View view, Line line, ReferenceArray to)
        {
            var made = new Dimension { Id = new ElementId(900 + Of.All.Count), At = line, Document = Of };
            var span = to[to.Count - 1].At - to[0].At;
            if (to.Count == 2) made.Value = span;
            else for (var i = 1; i < to.Count; i++) made.Segments.Add(new DimensionSegment { Value = to[i].At - to[i - 1].At });
            Of.All.Add(made);
            return made;
        }
    }
    public class Document
    {
        public List<Element> All = new List<Element>();
        public Creation Create { get { return new Creation { Of = this }; } }
        public Element GetElement(ElementId id) { return All.FirstOrDefault(e => e.Id == id); }
        public void Regenerate() { }
        public Room GetRoomAtPoint(XYZ p) { return All.OfType<Room>().FirstOrDefault(r => p.X > r.X0 && p.X < r.X1 && p.Y > r.Y0 && p.Y < r.Y1); }
        public Room GetRoomAtPoint(XYZ p, Phase phase) { return GetRoomAtPoint(p); }
        public Space GetSpaceAtPoint(XYZ p) { return null; }
        public Space GetSpaceAtPoint(XYZ p, Phase phase) { return null; }
    }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private IEnumerable<Element> _all;
        public FilteredElementCollector(Document doc) { _all = doc.All; }
        public FilteredElementCollector(Document doc, ElementId view) { _all = doc.All; }
        public FilteredElementCollector WhereElementIsNotElementType() { return this; }
        public FilteredElementCollector OfClass(Type one) { _all = _all.Where(e => one.IsInstanceOfType(e)); return this; }
        public ICollection<ElementId> ToElementIds() { return _all.Select(e => e.Id).ToList(); }
        public IEnumerator<Element> GetEnumerator() { return _all.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
}

namespace HeronStrings
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronStrings.Stand;

    public static class Program
    {
        const double F = 304.8;

        private static object Card(Document doc, View view, IList<Element> elements, string direction, double offsetMm, bool withOverall, string side)
        {
#line 1 "dimension-element-faces/fragment.cs"
%(faces)s
#line default
            var all = %(faces.said)s;
            all["y"] = created.Select(i => (Dimension)doc.GetElement(i)).Select(d => Math.Round(d.At.A.Y * F)).ToList();
            return all;
        }

        private static Wall Build(Document doc, long id, XYZ a, XYZ b, params double[] stations)
        {
            var run = (b - a).Normalize();
            var made = new Wall { Id = new ElementId(id), Name = "Generic - 200mm", Width = 200 / F, Document = doc, Category = new Category { Name = "Walls" },
                Location = new LocationCurve { Curve = Line.CreateBound(a / F, b / F) }, Orientation = run.CrossProduct(XYZ.BasisZ) };
            foreach (var at in stations)
            {
                var where = (a + run * at) / F;
                made.Shape.Faces.Add(new PlanarFace { FaceNormal = run, Origin = where, Reference = new Reference { At = where.DotProduct(run) } });
            }
            var half = new XYZ(100, 100, 0);
            made.Box = new BoundingBoxXYZ { Min = (new XYZ(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), 0) - half) / F, Max = (new XYZ(Math.Max(a.X, b.X), Math.Max(a.Y, b.Y), 3000) + half) / F };
            doc.All.Add(made);
            return made;
        }
        private static void Office(Document doc, long id, double x0, double x1, double y0, double y1)
        {
            doc.All.Add(new Room { Id = new ElementId(id), Document = doc, X0 = x0 / F, X1 = x1 / F, Y0 = y0 / F, Y1 = y1 / F });
        }

        // A wall 10000 long at y 0, and what stands beside it. Right of it as drawn is y below 0.
        private static object One(string kind, string side, bool overall)
        {
            var doc = new Document();
            var view = new View { Id = new ElementId(2), Name = "Level 1", Document = doc };
            var door = kind == "door";
            var wall = door ? Build(doc, 10, new XYZ(0, 0, 0), new XYZ(10000, 0, 0), 0, 2000, 2900, 10000)
                : Build(doc, 10, new XYZ(0, 0, 0), new XYZ(10000, 0, 0), 0, 10000);
            // Two rooms below, and a partition 200 thick between them at the middle of the wall.
            if (kind == "partition" || kind == "inside wall")
            {
                Office(doc, 20, 0, 4900, -5000, -100);
                Office(doc, 21, 5100, 10000, -5000, -100);
            }
            if (kind == "inside wall") Office(doc, 22, 0, 10000, 100, 5000);
            if (kind == "one room") Office(doc, 20, 0, 10000, -5000, -100);
            // A lobby outside that touches the last fifth of the wall.
            if (kind == "lobby") { Office(doc, 20, 0, 10000, -5000, -100); Office(doc, 21, 8500, 10000, 100, 3000); }
            if (kind == "corner")
            {
                var other = Build(doc, 11, new XYZ(10000, 0, 0), new XYZ(10000, 8000, 0), 0, 8000);
                ((LocationCurve)wall.Location).Joins[1].Add(wall);
                ((LocationCurve)wall.Location).Joins[1].Add(other);
            }
            return Card(doc, view, new List<Element> { wall }, "along", 500, overall, side);
        }

        public static int Main(string[] args)
        {
            foreach (var one in JsonDocument.Parse(File.ReadAllText(args[0])).RootElement.EnumerateArray())
                Console.WriteLine(JsonSerializer.Serialize(One(one[0].GetString(), one[1].GetString(), one[2].GetBoolean())));
            return 0;
        }
    }
}
"""

CASES = [["one room", "outside", False], ["partition", "outside", False], ["partition", "inside", False],
         ["inside wall", "outside", False], ["lobby", "outside", False], ["alone", "outside", False],
         ["alone", "keep", True], ["door", "keep", True], ["corner", "keep", False]]


def body(bench):
    said = bench.run(HARNESS, {"faces": CARD}, CASES)
    if not check(said is not None, "the card's C# builds and answers every case (%s)" % bench.tfm):
        return
    room, wall, wall_in, inner, lobby, alone, twice, door, corner = said

    def told(answer):
        return " ".join(answer["findings"])

    print("\n1. Which side is outside")
    check(room["y"] == [500] and "a room on one side only" in room["sideUsed"][0], "a room along one side: outside is the other, as before", room)
    check(wall["y"] == [500] and "a room on one side only" in wall["sideUsed"][0],
          "a partition at the middle of the wall: still outside", (wall["y"], wall["sideUsed"]))
    check(wall_in["y"] == [-500], "and inside is the side of the rooms", (wall_in["y"], wall_in["sideUsed"]))
    check("a room on one side only" not in inner["sideUsed"][0] and "NO ROOM TOLD THE SIDES APART for wall(s) 10" in told(inner),
          "rooms on both sides, a partition on one of them: not taken for an outside wall, and said to be a guess", inner)
    check(lobby["y"] == [500] and "a room at 9 of 9 points" in lobby["sideUsed"][0], "a small room outside does not turn it round", (lobby["y"], lobby["sideUsed"]))
    check("NO ROOM TOLD THE SIDES APART" in told(alone) and "\"outside\" is a guess there" in told(alone), "no room at all: the guess is in the findings", told(alone))
    check("NO ROOM TOLD" not in told(wall), "and a side a room told is no guess")

    print("\n2. The overall")
    check(len(twice["created"]) == 1 and "no overall - with two references the string is the overall" in twice["measured"],
          "two references: one dimension, and why", (twice["created"], twice["measured"]))
    check(len(door["created"]) == 2 and door["y"] == [500, 1000] and "overall 10000 mm" in door["measured"], "a door in it: both strings, as before", door)

    print("\n3. A wall that meets another at a corner")
    check("Wall(s) 10 meet another wall at an end" in told(corner) and "OWN end faces" in told(corner), "said to be measured to its own ends", told(corner))
    check("meet another wall" not in told(door), "and a wall alone is not")
    check(all(bench.word(CARD, one) == RUN.KEPT for one in said), "every one of them reads KEPT")


if __name__ == "__main__":
    sys.exit(RUN.suite("A string stands where it was asked (row 5b-3135)", body))
