#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
What a reply says happened is what happened - MOVE_ELEMENTS, ROTATE_ELEMENTS,
MOVE_TO_RAY_HIT and SNAP_TO_GRID run whole against a stand-in model, and the short rules of four more
cards run alone.

    python tests/test_moved_means_moved.py             # this repository
    python tests/test_moved_means_moved.py <folder>    # another copy of it

WHY THIS EXISTS
---------------
Rows 5b-2445 and 5b-2453, Revit 2024, 2026-12-27. A desk whose Elevation from
Level is read-only takes a move up without an error and stays where it was, while
Revit counts it as changed. MOVE_TO_RAY_HIT answered "snapped 1" for it, and
MOVE_ELEMENTS answered "0 moved" under an outcome of KEPT. Now each point is read
after a regeneration, and a step in which nothing moved is rolled back.

Row 5b-2811, 2026-12-28: Revit can raise an error AND make the change (row 5b-2185),
so one it raised an error on is read back as well. Row 5b-2818: a ray that met
nothing was a count and no word.

HOW, AND WHAT IT CANNOT SAY
---------------------------
As tests/test_railing_all_or_nothing.py: each fragment.cs is compiled whole
against a small stand-in, whose desk takes a move and does not move, whose stuck
one goes half way, and whose SubTransaction really puts the model back. The
stand-in's positions follow only after Regenerate, as Revit's do.

It cannot say what Revit's own change count is after the roll-back; that is
NEEDS-CHECKING Group UM. Exits 3 when .NET is absent or cannot build here,
which is NOT a pass.
"""

import ast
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
sys.path.insert(0, os.path.join(ROOT, "brain"))

import heron_fragment as FRAGMENT                                 # noqa: E402
FRAGMENTS = os.path.join(ROOT, "brain", "fragments")


def raw(card):
    with io.open(os.path.join(FRAGMENTS, card, "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
        return handle.read()


def code(card):
    """The C# with every // line out: a rule in a comment is not the rule kept."""
    return "\n".join(line for line in raw(card).splitlines() if not line.lstrip().startswith("//"))


def alone(card):
    """What the card marks as touching no Revit type, or nothing."""
    parts = raw(card).split("// ---- RUN ALONE: begin")[1:]
    return "\n".join(part.split("\n", 1)[1].split("// ---- RUN ALONE: end", 1)[0] for part in parts)


STAND_INS = r"""
namespace HeronMoves.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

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
        public static XYZ Zero { get { return new XYZ(0, 0, 0); } }
        public static XYZ BasisZ { get { return new XYZ(0, 0, 1); } }
        public double GetLength() { return Math.Sqrt(X * X + Y * Y + Z * Z); }
        public double DotProduct(XYZ o) { return X * o.X + Y * o.Y + Z * o.Z; }
        public double DistanceTo(XYZ o) { return Subtract(o).GetLength(); }
        public XYZ Multiply(double by) { return new XYZ(X * by, Y * by, Z * by); }
        public XYZ Add(XYZ o) { return new XYZ(X + o.X, Y + o.Y, Z + o.Z); }
        public XYZ Subtract(XYZ o) { return new XYZ(X - o.X, Y - o.Y, Z - o.Z); }
        public XYZ Negate() { return Multiply(-1); }
        public XYZ Normalize() { return Multiply(1 / GetLength()); }
        public static XYZ operator +(XYZ a, XYZ b) { return a.Add(b); }
        public static XYZ operator -(XYZ a, XYZ b) { return a.Subtract(b); }
        public static XYZ operator *(XYZ a, double by) { return a.Multiply(by); }
    }

    public class Category { public string Name; }
    public enum BuiltInParameter { INSTANCE_ELEVATION_PARAM, WALL_BASE_CONSTRAINT, WALL_BASE_OFFSET, WALL_HEIGHT_TYPE, WALL_TOP_OFFSET }
    public class Parameter { public bool IsReadOnly; public double Number; public ElementId Points = ElementId.InvalidElementId; public double AsDouble() { return Number; } public ElementId AsElementId() { return Points; } }
    public class Location { }
    public class LocationPoint : Location { public Element Of; public XYZ Point { get { return Of.Stands; } } public double Rotation { get { return Of.Faces; } } }
    public class Curve { public XYZ Middle = XYZ.Zero; public XYZ Evaluate(double at, bool normalized) { return Middle; } public XYZ GetEndPoint(int which) { return XYZ.Zero; } }
    public class Line : Curve { public static Line CreateBound(XYZ a, XYZ b) { return new Line(); } }
    public class LocationCurve : Location { public Curve Curve; }
    public class BoundingBoxXYZ { public XYZ Min, Max; }
    public class Transform { public XYZ Origin, BasisX, BasisY, BasisZ; }

    // Way is what a move does to it: "free" goes, "desk" takes it and stays - one
    // that cannot leave its level - "half" goes half way, "throws" is refused, and
    // "lies" raises an error and goes all the same (row 5b-2811).
    public class Element
    {
        public Document Doc; public ElementId Id; public string Name = ""; public Category Category;
        public ElementId GroupId = ElementId.InvalidElementId;
        public bool Pinned; public string Way = "free"; public bool Runs;
        public XYZ Stands, Next; public double Faces, NextFaces;
        public virtual Location Location { get { return Runs ? (Location)new LocationCurve { Curve = new Curve() } : new LocationPoint { Of = this }; } }
        public BoundingBoxXYZ get_BoundingBox(View view) { return null; }
        public virtual Parameter get_Parameter(BuiltInParameter which) { return new Parameter { IsReadOnly = Way == "desk" }; }
    }
    public class ElementType : Element { }
    public class Level : Element { public double ProjectElevation; }
    // A wall's line stays at its level: how high it stands is its Base Offset, here Stands.Z.
    public class Wall : Element
    {
        public bool Tied;
        public override Location Location { get { return new LocationCurve { Curve = new Curve { Middle = new XYZ(Stands.X, Stands.Y, 0) } }; } }
        public override Parameter get_Parameter(BuiltInParameter which)
        {
            return which == BuiltInParameter.WALL_BASE_CONSTRAINT ? new Parameter { Points = new ElementId(90) }
                : which == BuiltInParameter.WALL_BASE_OFFSET ? new Parameter { Number = Stands.Z }
                : which == BuiltInParameter.WALL_TOP_OFFSET ? new Parameter { Number = -200 / 304.8 }
                : new Parameter { Points = Tied ? new ElementId(91) : ElementId.InvalidElementId };
        }
    }
    public class FamilyInstance : Element { public Transform GetTransform() { return null; } }
    public class Family : Element { }
    public class View : Element { public bool IsTemplate; }
    public class ViewPlan : View { }
    public class View3D : View { }
    public class ElevationMarker : Element { }
    public class IndependentTag : Element { public XYZ TagHeadPosition; }
    public class SpatialElementTag : Element { public XYZ TagHeadPosition; }
    public class TextElement : Element { public XYZ Coord; }
    public class TextNote : TextElement { }
    public class Instance : Element { public Transform GetTotalTransform() { return new Transform { Origin = Stands }; } }
    public class ImportInstance : Instance { }
    public class RevitLinkInstance : Instance { public Document GetLinkDocument() { return null; } }
    public class CurveElement : Element { }
    public class DatumPlane : Element { }
    public class GroupType : Element { }
    public class Group : Element { public GroupType GroupType; }
    public class Plane { public XYZ Normal; }
    public class SketchPlane : Element { public Plane GetPlane() { return new Plane(); } }
    public class Sketch : Element { public SketchPlane SketchPlane; }
    public class GenericForm : Element { }
    public class Extrusion : GenericForm { public Sketch Sketch; }
    public class Revolution : GenericForm { public Sketch Sketch; }
    public class Blend : GenericForm { public Sketch BottomSketch; }

    public class FilteredElementCollector : IEnumerable<Element>
    {
        public FilteredElementCollector(Document doc) { }
        public FilteredElementCollector OfClass(Type type) { return this; }
        public IEnumerator<Element> GetEnumerator() { yield break; }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
    public enum ElementReferenceType { REFERENCE_TYPE_SURFACE }
    public class Reference
    {
        public ElementId ElementId, LinkedElementId = ElementId.InvalidElementId;
        public ElementReferenceType ElementReferenceType = ElementReferenceType.REFERENCE_TYPE_SURFACE;
    }
    public class ReferenceWithContext { public double Proximity; public Reference Met; public Reference GetReference() { return Met; } }
    // One flat surface, the document's Ceiling, met only by a ray going up.
    public class ReferenceIntersector
    {
        public static double Ceiling = 2600 / 304.8;
        public bool FindReferencesInRevitLinks;
        public ReferenceIntersector(View3D view) { }
        public IList<ReferenceWithContext> Find(XYZ from, XYZ along)
        {
            var met = new List<ReferenceWithContext>();
            if (along.Z > 0.5 && Ceiling >= from.Z)
                met.Add(new ReferenceWithContext { Proximity = Ceiling - from.Z, Met = new Reference { ElementId = new ElementId(500) } });
            return met;
        }
    }

    public class Document
    {
        public bool IsFamilyDocument;
        public Dictionary<string, Element> Model = new Dictionary<string, Element>();
        public int Kept, PutBack;
        public Element GetElement(ElementId id) { Element found; return Model.TryGetValue(id.ToString(), out found) ? found : null; }
        public void Regenerate() { foreach (var one in Model.Values) { if (one.Next != null) { one.Stands = one.Next; one.Next = null; } one.Faces += one.NextFaces; one.NextFaces = 0; } }
        public string Said()
        {
            return string.Join(" | ", Model.Values.Select(e => string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "{0}:{1:0.#},{2:0.#},{3:0.#}{4}", e.Id, e.Stands.X * 304.8, e.Stands.Y * 304.8, e.Stands.Z * 304.8, e.Faces == 0 ? "" : " turned")).ToArray());
        }
    }
    public static class ElementTransformUtils
    {
        public static void MoveElement(Document doc, ElementId id, XYZ by)
        {
            var one = doc.GetElement(id);
            if (one.Pinned) throw new InvalidOperationException("a pinned one was tried - Revit would refuse the whole job at commit");
            if (one.Way == "throws") throw new InvalidOperationException("This one will not move.\r\nParameter name: id");
            one.Next = one.Way == "desk" ? one.Stands : one.Way == "level" ? one.Stands + new XYZ(by.X, by.Y, 0) : one.Stands + by * (one.Way == "half" ? 0.5 : 1);
            if (one.Way == "lies") throw new InvalidOperationException("Internal error.\r\nNo more is known.");
        }
        public static void RotateElement(Document doc, ElementId id, Line axis, double by)
        {
            var one = doc.GetElement(id);
            if (one.Pinned) throw new InvalidOperationException("a pinned one was tried - Revit would refuse the whole job at commit");
            if (one.Way == "throws") throw new InvalidOperationException("This one will not turn.\r\nParameter name: id");
            if (one.Way != "desk") one.NextFaces = by;
            if (one.Way == "lies") throw new InvalidOperationException("Internal error.\r\nNo more is known.");
        }
    }
    public class SubTransaction : IDisposable
    {
        private readonly Document _doc; private Dictionary<string, XYZ> _was; private bool _open;
        public SubTransaction(Document doc) { _doc = doc; }
        public void Start() { _open = true; _was = _doc.Model.ToDictionary(p => p.Key, p => p.Value.Stands); }
        public void Commit() { Done(); _doc.Kept++; }
        public void RollBack() { Done(); _doc.PutBack++; foreach (var p in _was) { _doc.Model[p.Key].Stands = p.Value; _doc.Model[p.Key].Next = null; } }
        private void Done() { if (!_open) throw new InvalidOperationException("not open"); _open = false; }
        public void Dispose() { if (_open) RollBack(); }
    }
}
"""

HARNESS = r"""
namespace HeronMoves
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronMoves.Stand;

    public static class Cards
    {
        static string Ids(IEnumerable<ElementId> all) { return string.Join(",", all.Select(id => id.ToString()).ToArray()); }

        public static object[] Move(Document doc, IList<Element> elements, XYZ offset, string toPoint, bool stackOnOnePoint)
        {
#line 1 "move-elements/fragment.cs"
//%move%
#line default
            return new object[] { moved, Ids(blocked.Concat(notAtPoint).Distinct()), string.Join(" // ", findings) + " // no: " + //%moveno%
                };
        }

        public static object[] Turn(Document doc, IList<Element> elements, double angleRadians, string pivot, string axisLine)
        {
#line 1 "rotate-elements/fragment.cs"
//%turn%
#line default
            return new object[] { rotated, Ids(refused.Concat(blocked)), string.Join(" // ", findings) };
        }

        public static object[] Ray(Document doc, View3D view3d, IList<Element> elements, XYZ direction, double maxDistance, double offsetAlongRay)
        {
#line 1 "move-to-ray-hit/fragment.cs"
//%ray%
#line default
            return new object[] { snapped, //%rayleft%, string.Join(" // ", findings.Concat(new[] { "REFUSED: " + //%rayno% }.Where(said => said != "REFUSED: "))) };
        }

        public static object[] Snap(Document doc, IList<Element> elements, XYZ anchor, double spacingX, double spacingY)
        {
#line 1 "snap-to-grid/fragment.cs"
//%snap%
#line default
            return new object[] { snapped, Ids(blocked), problem ?? "" };
        }
    }

    public static class Alone
    {
        public static string[] Fit()
        {
//%fit%
            return new[]
            {
                wayOut(new[] { 0.0, 0, 5 }, new[] { 0.0, 0, -1 }, new[] { -1.0, -1, 2 }, new[] { 1.0, 1, 8 }).ToString("0.###"),
                wayOut(new[] { 0.5, 0, 5 }, new[] { 1.0, 0, 0 }, new[] { -1.0, -1, 2 }, new[] { 1.0, 1, 8 }).ToString("0.###"),
                howFar(-1, 3500, 1, "Floors 'Slab' (id 12)"), howFar(-1, 0.4, 1, "Floors 'Slab' (id 12)"),
                howFar(1, 40, 1, "Ceilings 'Tiles' (id 9)"), howFar(-1, -25, 1, "Floors 'Slab' (id 12)"),
                howFar(0, 12.5, 1, "Walls 'Brick' (id 7)"),
            };
        }
        public static string Camera(string message)
        {
//%camera%
            return saidBy(new Exception(message));
        }
    }

    public static class Program
    {
        // 1 a desk that cannot leave its level, 2 and 5 free ones, 3 goes half way, 4 pinned, 6 refused with a reason, 7 a run,
        // 8 raises an error and goes all the same, 9 is in group 77 and reads as pinned, as Revit 2024 says it,
        // 10 stands above the ceiling. 21 and 22 walls that only go along their level, the top of 22 tied to the next one, 23 a
        // wall Revit does lift.
        static Document Made()
        {
            var doc = new Document();
            var ways = new[] { "desk", "free", "half", "free", "free", "throws", "free", "lies", "free", "free" };
            for (var n = 1; n <= 10; n++)
                doc.Model[n.ToString()] = new Element { Doc = doc, Id = new ElementId(n), Way = ways[n - 1], Pinned = n == 4 || n == 9, Runs = n == 7,
                    GroupId = n == 9 ? new ElementId(77) : ElementId.InvalidElementId,
                    Category = new Category { Name = "Furniture" }, Stands = new XYZ(n * 1000 / 304.8, 0, n == 10 ? 3000 / 304.8 : 0) };
            for (var n = 21; n <= 23; n++)
                doc.Model[n.ToString()] = new Wall { Doc = doc, Id = new ElementId(n), Way = n == 23 ? "free" : "level", Tied = n == 22, Category = new Category { Name = "Walls" }, Stands = new XYZ(0, n, 50 / 304.8) };
            doc.Model["90"] = new Level { Id = new ElementId(90), Name = "Ground", Stands = XYZ.Zero };
            doc.Model["91"] = new Level { Id = new ElementId(91), Name = "First", Stands = XYZ.Zero };
            doc.Model["500"] = new Element { Doc = doc, Id = new ElementId(500), Stands = XYZ.Zero, Category = new Category { Name = "Ceilings" } };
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
                    var at = one[2].EnumerateArray().Select(v => v.GetDouble()).ToArray();
                    var point = one[3].GetString();
                    object[] said;
                    try
                    {
                        said = card == "move" ? Cards.Move(doc, given, new XYZ(at[0] / 304.8, at[1] / 304.8, at[2] / 304.8), point, false)
                            : card == "turn" ? Cards.Turn(doc, given, at[0] * Math.PI / 180, "", "")
                            : card == "ray" ? Cards.Ray(doc, new View3D { Name = "Working 3D" }, given, new XYZ(at[0], at[1], at[2]), 4000, 0)
                            : Cards.Snap(doc, given, XYZ.Zero, 600, 600);
                    }
                    catch (Exception failure) { said = new object[] { -1, "", "THREW " + failure }; }
                    Console.WriteLine(JsonSerializer.Serialize(new { count = said[0], left = said[1], words = said[2],
                        same = doc.Said() == before, after = doc.Said(), kept = doc.Kept, putBack = doc.PutBack }));
                }
            Console.WriteLine(JsonSerializer.Serialize(Alone.Fit()));
            Console.WriteLine(JsonSerializer.Serialize(new[] {
                Alone.Camera("name cannot include prohibited characters.\r\nParameter name: name"),
                Alone.Camera("name cannot include prohibited characters. (Parameter 'name')"),
                Alone.Camera("The parameter could not be set.") }));
            return 0;
        }
    }
}
"""

# label: (case, how many moved, who did not, words in the answer, put back whole)
CASES = {
    "up 40, a desk alone": (["move", "1", [0, 0, 40], "none"], 0, "1", "nothing was kept", True),
    "up 40, a desk and a free one": (["move", "1,2", [0, 0, 40], "none"], 1, "1", "1 did not move", False),
    "up 40, a free one": (["move", "2", [0, 0, 40], "none"], 1, "", "1 moved the whole offset", False),
    "up 40, one that goes half way": (["move", "3", [0, 0, 40], "none"], 0, "", "1 part of it", False),
    # Row 5b-2880: a wall stands on its level, and its Base Offset lifts it.
    "up 100, a wall": (["move", "21", [0, 0, 100], "none"], 0, "21", "no: Nothing was moved: 1 wall(s) whose height is the Base Offset", True),
    "up 100, a wall with its top tied": (["move", "22", [0, 0, 100], "none"], 0, "22", "Base Offset 50 mm to 150 mm, and Top Offset -200 mm to -100 mm (its top is tied to 'First')", True),
    "across 300 and up 100, a wall": (["move", "21", [300, 0, 100], "none"], 0, "", "1 wall(s) kept their HEIGHT: the 100 mm up or down was not done", False),
    "across 300, a wall": (["move", "21", [300, 0, 0], "none"], 1, "", "1 moved the whole offset", False),
    "up 100, a wall Revit lifts": (["move", "23", [0, 0, 100], "none"], 1, "", "1 moved the whole offset", False),
    "across 300 and up 100, a wall and a free one": (["move", "21,2", [300, 0, 100], "none"], 1, "", "1 wall(s) kept their HEIGHT", False),
    "to a point, a desk": (["move", "1", [0, 0, 0], "1000, 0, 40"], 0, "1", "nothing was kept", True),
    "to a point, a free one": (["move", "2", [0, 0, 0], "500, 0, 40"], 1, "", "1 are now at the point", False),
    "to a point it stands at already": (["move", "2", [0, 0, 0], "2000, 0, 0"], 1, "", "1 are now at the point", False),
    "ray up, a desk alone": (["ray", "1", [0, 0, 1], ""], 0, "1",
                             "did not move - it stands at 1000, 0, 0: its Elevation from Level is read-only", True),
    "ray up, a desk and a free one": (["ray", "1,2", [0, 0, 1], ""], 1, "1", "1 moved the whole way, 1 did NOT reach", False),
    "ray up, one that goes half way": (["ray", "3", [0, 0, 1], ""], 0, "3",
                                       "went only part of the way - it stands at 3000, 0, 1300", False),
    "ray up, a pinned one and a free one": (["ray", "4,5", [0, 0, 1], ""], 1, "4", "it is pinned", False),
    "ray up, one Revit refuses": (["ray", "6", [0, 0, 1], ""], 0, "6", "Revit refused it - This one will not move", True),
    # Row 5b-2818: a ray that meets nothing is said.
    "ray down, nothing there": (["ray", "5", [0, 0, -1], ""], 0, "",
                                "REFUSED: 1 element(s) met no surface in the view 'Working 3D' within 4000 mm along 0, 0, -1", None),
    "ray down, two and nothing there": (["ray", "2,5", [0, 0, -1], ""], 0, "", "where they stand: 2, 5. A ray meets only what that "
                                        "view shows: a category hidden in it, or anything outside its section box, is not met", None),
    "ray up, one above the ceiling and a free one": (["ray", "10,5", [0, 0, 1], ""], 1, "", "1 element(s) met no surface", False),
    # Row 5b-2811: an error from Revit is not proof that nothing moved.
    "up 40, an error and it moved": (["move", "8", [0, 0, 40], "none"], 1, "",
                                     "Revit raised an error on 1 and moved it all the same, read back - id 8: Internal error", False),
    "up 40, one Revit refuses": (["move", "6", [0, 0, 40], "none"], 0, "6",
                                 "Revit would not move 1, read back where it was - id 6: This one will not move", True),
    "to a point, an error and it moved": (["move", "8", [0, 0, 0], "500, 0, 40"], 1, "", "moved it all the same", False),
    "turn 90, a free one": (["turn", "2", [90, 0, 0], ""], 1, "", "1 turned, 0 accepted the call", False),
    "turn 90, an error and it turned": (["turn", "8", [90, 0, 0], ""], 1, "",
                                        "Revit raised an error on 1 and turned it all the same, read back: id 8: Internal error", False),
    "turn 90, one in a group and a free one": (["turn", "9,2", [90, 0, 0], ""], 1, "9", "1 element(s) are IN A GROUP and were not "
                                               "turned (id 9; the group: id 77)", False),
    "turn 90, a pinned one": (["turn", "4", [90, 0, 0], ""], 0, "4", "id 4 - it is pinned, so it was not tried", None),
    "turn 90, one Revit refuses": (["turn", "6", [90, 0, 0], ""], 0, "6", "Revit would not turn it: This one will not turn", None),
    "grid, a free one": (["snap", "2", [0, 0, 0], ""], 1, "", "", False),
    "grid, a desk alone": (["snap", "1", [0, 0, 0], ""], 0, "1", "", True),
    "grid, one that goes half way": (["snap", "3", [0, 0, 0], ""], 0, "3", "", False),
}


def build_and_run(tfm, work):
    text = STAND_INS + HARNESS
    held = "Ids(notMoved)" if "notMoved" in code("move-to-ray-hit") else '""'
    camera = re.search(r"Func<Exception, string> saidBy = .*?;\n", raw("frame-elements-in-camera"), re.S)
    for key, value in (("//%moveno%", "refused" if "var refused = " in code("move-elements") else '""'), ("//%move%", raw("move-elements")), ("//%rayleft%", held),
                       ("//%rayno%", "refused" if "var refused = " in code("move-to-ray-hit") else '""'), ("//%ray%", raw("move-to-ray-hit")),
                       ("//%turn%", raw("rotate-elements")),
                       ("//%snap%", raw("snap-to-grid")),
                       ("//%fit%", alone("check-surface-fit") or "Func<double[], double[], double[], double[], double> wayOut = "
                        "(a, b, c, d) => -1; Func<double, double, double, string, string> howFar = (a, b, c, d) => \"\";"),
                       ("//%camera%", camera.group(0) if camera else "Func<Exception, string> saidBy = one => one.Message;")):
        text = text.replace(key, value)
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
    if ran.returncode != 0 or len(lines) != len(CASES) + 2:
        print("\n".join("    " + line for line in lines[-25:]))
        return None
    return [json.loads(line) for line in lines]


def outcome_rule():
    """`kept_nothing`, read out of the server's file as tests/test_state_results.py does."""
    path = os.path.join(ROOT, "mcp", "server", "heron_server_core.py")
    with io.open(path, encoding="utf-8") as handle:
        tree = ast.parse(handle.read())
    wanted = ("NOTHING_CHANGED", "REFUSED", "kept_nothing", "_by_its_results", "_refused_beside_its_state", "_own_no")
    body = [node for node in tree.body if getattr(node, "name", None) in wanted
            or (isinstance(node, ast.Assign) and any(getattr(one, "id", None) in wanted for one in node.targets))]
    names = {"os": os, "sys": sys}
    exec(compile(ast.Module(body=body, type_ignores=[]), path, "exec"), names)
    return names


def outcomes():
    print("\nThe word the reply opens with, when Revit counts nothing changed")
    judge = outcome_rule()["kept_nothing"]
    cards = dict((found.slug, [p for p in found.provides() if isinstance(p, dict) and p.get("name")])
                 for found in FRAGMENT.load_all()[0].values())
    counted = {"events": 1, "unreadable": 0, "witnessed": True, "total": 1}
    none = {"events": 0, "unreadable": 0, "witnessed": True, "total": 0}
    for card, held, what in (("move-elements", "blocked", "a desk that did not move"),
                             ("move-to-ray-hit", "notMoved", "a desk that did not move"),
                             ("snap-to-grid", "blocked", "one that did not move"),
                             ("set-mep-size", None, "a conduit that size already (row 5b-2457)")):
        values = dict((p["name"], "0 item(s)" if str(p["type"]).startswith("IList") else "0" if p["type"] == "int" else "")
                      for p in cards[card])
        if held:
            values[held] = "1 item(s) [1]"
        said = judge({"changes": none, "provides": values}, cards[card])
        check(said is not None, "%s, %s: %s, never KEPT" % (card, what, said))
        check(judge({"changes": counted, "provides": values}, cards[card]) is None,
              "    and still KEPT should Revit count a change - which is why the step is rolled back")


def replies():
    print("\nA curve and a cut length Revit raises an error on are put back whole (row 5b-2811, read in the code)")
    for card, call, back in (("offset-line-chain", "SetGeometryCurve(target, true);", "step.RollBack(); throw;"),
                             ("optimize-fabrication-lengths", "FabricationPart.OptimizeLengths(doc,", "step.RollBack(); else step.Commit();")):
        text = code(card)
        check(0 < text.find("step.Start();") < text.find(call) < text.find(back), "%s: the call is in a step of its own" % card)
    print("\nWhat three more replies say (read in the code)")
    cad = code("extract-cad-curves")
    check("LIST_LINKED_MODELS" not in cad and "LIST_CAD_LAYER_NAMES names each CAD file" in cad,
          "EXTRACT_CAD_CURVES sends for a CAD file to the card that lists them (row 5b-2447)")
    grid = code("read-ceiling-grid")
    check(0 < grid.find("BuiltInCategory.OST_Ceilings") < grid.find("is not a ceiling") < grid.find("GetMaterialIds"),
          "READ_CEILING_GRID says a wall is not a ceiling, before it reads a pattern (row 5b-2454)")
    fit = code("check-surface-fit")
    inside = fit.find("var within = ")
    check(0 < inside < fit.find("unsafeToMove.Add(element.Id);", inside) < fit.find("NOTHING within reach"),
          "CHECK_SURFACE_FIT names a unit INSIDE another before it says there is nothing within reach (row 5b-2446)")
    check("insideNotRead.Add(" in fit and "could not be asked of every solid" in fit
          and "is not looked at - its rays pass that surface by" in fit,
          "    and says what it could not ask, and that a link is not looked in")
    camera = code("frame-elements-in-camera")
    check(len(re.findall(r"\b\w+\.Message\b", camera)) == 1, "FRAME_ELEMENTS_IN_CAMERA gives Revit's words through one place only")


def main():
    print("What a reply says moved is what moved (rows 5b-2445 and 5b-2453)")
    replies()
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return 1 if RUNNER.FAILURES else RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-moves-")
    try:
        said = build_and_run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return 1 if RUNNER.FAILURES else RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    print("\nRun against the stand-in model")
    if not check(said is not None, "the cards' C# builds and answers every case (%s)" % tfm):
        return 1
    for (label, (_, count, left, words, whole)), got in zip(CASES.items(), said):
        check(got["count"] == count and got["left"] == left and words in got["words"],
              "%s: %d moved%s - %r" % (label, count, ", not %s" % left if left else "", got["words"]))
        if "REFUSED: " in got["words"]:
            check(words.startswith("REFUSED: ") or label == "ray down, two and nothing there", "    a refusal, because nothing at all was done")
        # None: nothing was tried that moved, so there is no step to put back.
        check(got["same"] == (whole is not False or label == "to a point it stands at already") and got["putBack"] == int(whole is True),
              "    %s" % ("nothing moved, so the model is as it was" if whole is not False
                          else "what moved is kept - %s" % got["after"]))
    outcomes()
    fit, camera = said[-2], said[-1]
    print("\nHow far a unit is off its surface, worked out (row 5b-2446)")
    check(fit[:2] == ["3", "0.5"], "the way out of the box is measured from the middle, down and sideways - %s" % fit[:2])
    check(fit[2] == "its underside is 3500 mm above Floors 'Slab' (id 12)" and fit[3] == "its underside is against Floors 'Slab' (id 12)"
          and fit[4] == "its top is 40 mm below Ceilings 'Tiles' (id 9)" and fit[5] == "its underside reaches 25 mm into Floors 'Slab' (id 12)"
          and fit[6] == "the side of its box facing that way is 12.5 mm from Walls 'Brick' (id 7)",
          "and said in words - %s" % "; ".join(fit[2:]))
    print("\nRevit's reason, on one line (row 5b-2452)")
    check(camera == ["name cannot include prohibited characters"] * 2 + ["The parameter could not be set"],
          "without the name of the value under it, old .NET's way and new - %s" % camera)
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
