#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Two curtain wall answers say what is there: joined cells, and the cut in the host.

    python tests/test_curtain_walls_say_what_is_there.py

WHY IT EXISTS. On Revit 2024 a wall of 15 panels, two of its cells joined, was told as
16 panels with "Revit gave no size" for one (REPORT_CURTAIN_ELEMENTS, row 5b-3091). And
SET_CURTAIN_WALL_EMBED said "cut no wall before, no wall now" of a wall that was cut the
moment the change was kept (row 5b-3092).

HOW, AND WHAT IT CANNOT SAY. As tests/support/cards_run.py: the cards' own C# against a
small stand-in. That a joined cell's panel has neither size in Revit is INFERRED from one
run - NEEDS REAL REVIT, Group VY. Exits 3 when .NET is absent, which is NOT a pass.

    python tests/test_curtain_walls_say_what_is_there.py <folder>     # an older tree
"""

import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "support"))
import cards_run as RUN                                            # noqa: E402

REPORT, EMBED = "report-curtain-elements", "set-curtain-wall-embed"

HARNESS = r"""
namespace HeronFacade.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public class ElementId
    {
        public static readonly ElementId InvalidElementId = new ElementId(-1L);
        private readonly long _v; public ElementId(long v) { _v = v; } public ElementId(BuiltInCategory c) { _v = (long)c; }
        public override string ToString() { return _v.ToString(); } public long V { get { return _v; } }
        public override bool Equals(object o) { return o is ElementId && ((ElementId)o)._v == _v; } public override int GetHashCode() { return _v.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return Equals(a, b); } public static bool operator !=(ElementId a, ElementId b) { return !Equals(a, b); }
    }
    public class XYZ
    {
        public readonly double X, Y, Z; public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; }
        public double GetLength() { return Math.Sqrt(X * X + Y * Y + Z * Z); } public double DotProduct(XYZ o) { return X * o.X + Y * o.Y + Z * o.Z; }
        public XYZ Normalize() { return this / GetLength(); }
        public static XYZ operator +(XYZ a, XYZ b) { return new XYZ(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static XYZ operator -(XYZ a, XYZ b) { return new XYZ(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static XYZ operator /(XYZ a, double n) { return new XYZ(a.X / n, a.Y / n, a.Z / n); }
    }
    public class Curve { public XYZ A, B; public XYZ GetEndPoint(int i) { return i == 0 ? A : B; } }
    public class Line : Curve { public XYZ Direction { get { return (B - A).Normalize(); } } }
    public class CurveArray : List<Curve> { public int Size { get { return Count; } } }
    public class CurveArrArray : List<CurveArray> { }
    public class Location { } public class LocationCurve : Location { public Curve Curve; }
    public enum BuiltInCategory { OST_CurtainWallPanels = -2000170, OST_Doors = -2000023 }
    public enum BuiltInParameter { CURTAIN_WALL_PANELS_WIDTH, CURTAIN_WALL_PANELS_HEIGHT, ALLOW_AUTO_EMBED }
    public enum StorageType { Double, Integer }
    public enum WallKind { Unknown, Basic, Curtain }
    public enum CheckoutStatus { OwnedByOtherUser }
    public static class WorksharingUtils { public static CheckoutStatus GetCheckoutStatus(Document d, ElementId id, out string o) { o = ""; return (CheckoutStatus)9; } }
    public class Category { public ElementId Id; public string Name; }
    public class Parameter
    {
        public bool HasValue = true, IsReadOnly; public StorageType StorageType; public double Number;
        public double AsDouble() { return Number; } public int AsInteger() { return (int)Number; } public bool Set(int v) { Number = v; return true; }
    }
    public class BoundingBoxXYZ { public XYZ Min = new XYZ(0, 0, 0), Max = new XYZ(1, 1, 1); }
    public class Outline { public Outline(XYZ a, XYZ b) { } }
    public class BoundingBoxIntersectsFilter { public BoundingBoxIntersectsFilter(Outline o) { } }
    public class Element
    {
        public Document Doc; public ElementId Id; public string Name { get; set; } public Category Category; public bool Pinned; public Element Type;
        public ElementId GetTypeId() { return Type == null ? ElementId.InvalidElementId : Type.Id; }
        public Dictionary<BuiltInParameter, Parameter> P = new Dictionary<BuiltInParameter, Parameter>();
        public Parameter get_Parameter(BuiltInParameter b) { Parameter p; return P.TryGetValue(b, out p) ? p : null; }
        public BoundingBoxXYZ get_BoundingBox(object v) { return new BoundingBoxXYZ(); }
    }
    public class ElementType : Element { public string FamilyName { get { return "Curtain Wall"; } } }
    public class WallType : ElementType { public WallKind Kind; }
    public class Panel : Element { } public class Mullion : Element { }
    public class CurtainGridLine : Element { public Curve FullCurve; public CurveArray SkippedSegmentCurves = new CurveArray(); }
    public class CurtainCell { public CurveArrArray CurveLoops; }
    public class CurtainGrid
    {
        public List<ElementId> V = new List<ElementId>(), U = new List<ElementId>(), Panels = new List<ElementId>();
        public ICollection<ElementId> GetVGridLineIds() { return V; } public ICollection<ElementId> GetUGridLineIds() { return U; }
        public ICollection<ElementId> GetPanelIds() { return Panels; } public ICollection<ElementId> GetMullionIds() { return new List<ElementId>(); }
        public ICollection<CurtainCell> GetCurtainCells() { return new List<CurtainCell>(); }
    }
    public class CurtainSystem : Element { public IEnumerable CurtainGrids; }
    public class Wall : Element
    {
        public CurtainGrid CurtainGrid; public Location Location; public WallType WallType { get { return (WallType)Type; } }
        // Revit makes the cut when the change is kept, so what is read before that is what stood before it.
        public IList<ElementId> FindInserts(bool a, bool b, bool c, bool d) { return Doc.Cut; }
    }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private readonly List<Element> _all; public FilteredElementCollector(Document d) { _all = d.All.Values.OfType<Wall>().Cast<Element>().ToList(); }
        public FilteredElementCollector OfClass(Type t) { return this; } public FilteredElementCollector WherePasses(BoundingBoxIntersectsFilter f) { return this; }
        public IEnumerator<Element> GetEnumerator() { return _all.GetEnumerator(); } IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
    public class Application { public double AngleTolerance = 0.0017; }
    public class Document
    {
        public Dictionary<long, Element> All = new Dictionary<long, Element>(); public Application Application = new Application(); public bool IsWorkshared; public List<ElementId> Cut = new List<ElementId>();
        public T Add<T>(long id, T e) where T : Element { e.Id = new ElementId(id); e.Doc = this; All[id] = e; return e; }
        public Element GetElement(ElementId id) { Element e; return All.TryGetValue(id.V, out e) ? e : null; } public void Regenerate() { }
    }
}
namespace HeronFacade
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using HeronFacade.Stand;

    public static class Program
    {
        private static object Report(Document doc, IList<Element> elements, double toleranceMm)
        {
#line 1 "report-curtain-elements/fragment.cs"
%(report)s
#line default
            return %(report.said)s;
        }
        private static object Embed(Document doc, IList<Element> elements, string embed)
        {
#line 1 "set-curtain-wall-embed/fragment.cs"
%(embed)s
#line default
            return %(embed.said)s;
        }
        private static Parameter Mm(double mm) { return new Parameter { StorageType = StorageType.Double, Number = mm / 304.8 }; }
        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(System.IO.File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    var doc = new Document();
                    var type = doc.Add(1, new WallType { Name = "Storefront", Kind = WallKind.Curtain });
                    type.P[BuiltInParameter.ALLOW_AUTO_EMBED] = new Parameter { StorageType = StorageType.Integer };
                    var grid = new CurtainGrid(); var line = doc.Add(2, new CurtainGridLine { FullCurve = new Line { A = new XYZ(5, 0, 0), B = new XYZ(5, 0, 9) } }); grid.V.Add(line.Id);
                    var wall = doc.Add(10, new Wall { Name = "Storefront", CurtainGrid = grid, Type = type, Location = new LocationCurve { Curve = new Line { A = new XYZ(0, 0, 0), B = new XYZ(20, 0, 0) } } });
                    doc.Add(11, new Wall { Name = "Generic - 200mm", Type = doc.Add(3, new WallType { Kind = WallKind.Basic, Name = "Generic - 200mm" }) });
                    var walls = new List<Element> { wall }; object[] said;
                    if (one[0].GetString() == "report")
                    {
                        for (var i = 0; i < 16; i++)
                        {
                            var p = doc.Add(100 + i, new Panel { Name = "Glazed", Category = new Category { Id = new ElementId(BuiltInCategory.OST_CurtainWallPanels), Name = "Curtain Panels" } }); grid.Panels.Add(p.Id);
                            if (i >= one[1].GetInt32()) { p.P[BuiltInParameter.CURTAIN_WALL_PANELS_WIDTH] = Mm(1435); p.P[BuiltInParameter.CURTAIN_WALL_PANELS_HEIGHT] = Mm(1135); }
                        }
                        for (var i = 0; i < one[2].GetInt32(); i++) line.SkippedSegmentCurves.Add(new Line());
                        said = new[] { Report(doc, walls, one[3].GetDouble()) };
                    }
                    else
                    {
                        var first = Embed(doc, walls, "yes"); doc.Cut.Add(wall.Id);       // kept: Revit cuts the host now
                        said = new[] { first, Embed(doc, walls, "yes"), Embed(doc, walls, "no"), Embed(doc, walls, "no") };
                    }
                    Console.WriteLine(JsonSerializer.Serialize(said));
                }
            return 0;
        }
    }
}
"""

# What to run, panels with no size, pieces of the line taken out, tolerance.
CASES = [["report", 1, 1, 5], ["report", 1, 0, 5], ["report", 0, 1, 5], ["report", 2, 1, 5], ["report", 1, 1, -1], ["embed"]]


def body(bench):
    answers = bench.run(HARNESS, {"report": REPORT, "embed": EMBED}, CASES)
    if answers is None:
        return RUN.check(False, "both cards' C# builds and runs against the stand-in")
    joined, unsized, whole, unclear, no_size, embed = answers
    joined, unsized, whole, unclear, no_size = joined[0], unsized[0], whole[0], unclear[0], no_size[0]

    print("\nREPORT_CURTAIN_ELEMENTS - sixteen cells, two of them joined")
    RUN.check(joined["panelCount"] == 15 and joined.get("joinedCells") == 1, "15 panels and 1 joined cell",
              [joined["panelCount"], joined.get("joinedCells")])
    said = " ".join(joined["findings"])
    RUN.check("joined to a neighbour" in said and "id 100" in said, "said in words, with its id", said)
    RUN.check(joined["sizesNotRead"] == [] and "Revit gave no size" not in said, "and it is not a panel with no size", joined["sizesNotRead"])
    RUN.check(no_size["panelCount"] == 15, "the count is the same when no size is asked", no_size["panelCount"])
    print("\nwhat is not that stays as it was")
    RUN.check(unsized["panelCount"] == 16 and len(unsized["sizesNotRead"]) == 1, "no piece taken out: a panel with no size", unsized["panelCount"])
    RUN.check(whole["panelCount"] == 16 and "joined" not in " ".join(whole["findings"]), "every panel sized: none is joined", whole["panelCount"])
    RUN.check(unclear["panelCount"] == 16 and len(unclear["sizesNotRead"]) == 2, "more with no size than pieces taken out: counted, not guessed", unclear["panelCount"])

    print("\nSET_CURTAIN_WALL_EMBED")
    first, second, off, off_again = embed
    text = first["readBack"] + " " + " ".join(first["findings"])
    RUN.check("no wall now" not in text, "it does not say 'no wall now' of a cut Revit has still to make", text)
    RUN.check("not seen yet" in text and "embed=yes" in text, "it says it is seen after the change is kept, and how to look", text)
    again = " ".join(second["findings"])
    RUN.check("cuts 'Generic - 200mm' (id 11)" in again and "not seen yet" not in again, "asked again, it names the wall it cuts", again)
    RUN.check(second["typesChanged"] == 0 and bench.word(EMBED, second) == RUN.NOTHING_CHANGED, "and nothing is written then", bench.word(EMBED, second))
    for name, answer in (("turned off", off), ("turned off again", off_again)):
        text = answer["readBack"]
        RUN.check("still cuts 'Generic - 200mm' (id 11)" in text and "Uncut Geometry" in text and "goes up" not in text,
                  "%s: the opening is said to be still there, and what takes it out" % name, text)


if __name__ == "__main__":
    sys.exit(RUN.suite(__doc__.strip().splitlines()[0], body))
