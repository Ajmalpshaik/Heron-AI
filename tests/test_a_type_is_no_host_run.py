#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A mass TYPE is no mass: nothing is built on it.

    python tests/test_a_type_is_no_host_run.py

Row 5b-3134, seen on Revit 2024 and not a proof. CREATE_CURTAIN_SYSTEM was handed a
mass type, which has the category and the faces of a mass and stands nowhere. It made a
curtain system with no grid, no panel and no body, and kept it. CREATE_MASS_FLOORS
tests the category alone too.

THE CARDS ARE RUN, all of each, against a stand-in model (tests/support/cards_run).
What Revit itself answers is NEEDS REAL REVIT.

    python tests/test_a_type_is_no_host_run.py <folder>

runs it on an older tree's cards, to see it fail there.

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
CARDS = {"skin": "create-curtain-system", "floors": "create-mass-floors"}

HARNESS = r"""
namespace HeronHosts.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public enum BuiltInCategory { OST_Mass = -1, OST_GenericModel = -2, OST_CurtaSystem = -3 }
    public enum BuiltInParameter { ALL_MODEL_MARK }
    public class ElementId
    {
        public long N; public ElementId(long n) { N = n; } public ElementId(BuiltInCategory c) { N = (long)c; }
        public override string ToString() { return N.ToString(); }
        public override bool Equals(object o) { return o is ElementId && ((ElementId)o).N == N; }
        public override int GetHashCode() { return N.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public class UV { public double U, V; public UV(double u, double v) { U = u; V = v; } }
    public class XYZ { public double X, Y, Z; public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; } public double GetLength() { return Math.Sqrt(X * X + Y * Y + Z * Z); } public XYZ Normalize() { return this; } }
    public class Transform
    {
        public static Transform Identity { get { return new Transform(); } }
        public Transform Inverse { get { return this; } }
        public XYZ OfVector(XYZ v) { return v; } public XYZ OfPoint(XYZ p) { return p; } public Transform Multiply(Transform o) { return this; }
    }
    public class BoundingBoxXYZ { public XYZ Min = new XYZ(0, 0, 0), Max = new XYZ(10, 10, 20); }
    public class BoundingBoxUV { public UV Min = new UV(0, 0), Max = new UV(1, 1); }
    public class Curve { public XYZ Evaluate(double at, bool normal) { return new XYZ(0, 0, 0); } }
    public class CurveArray : List<Curve> { }
    public class CurtainCell { public List<CurveArray> CurveLoops = new List<CurveArray>(); }
    public class Reference { }
    public class ReferenceArray : List<Reference> { public void Append(Reference one) { Add(one); } }
    public class IntersectionResult { public double Distance; }
    public class Face
    {
        public Reference Reference = new Reference(); public double Area = 100;
        public BoundingBoxUV GetBoundingBox() { return new BoundingBoxUV(); } public XYZ ComputeNormal(UV at) { return null; }
        public IntersectionResult Project(XYZ p) { return null; }
    }
    public class PlanarFace : Face { public XYZ FaceNormal; }
    public class FaceArray : List<Face> { public int Size { get { return Count; } } }
    public class GeometryObject { }
    public class GeometryElement : List<GeometryObject> { }
    public class Solid : GeometryObject { public FaceArray Faces = new FaceArray(); }
    public class GeometryInstance : GeometryObject { public GeometryElement Of; public Transform Transform = new Transform(); public GeometryElement GetSymbolGeometry() { return Of; } }
    public class Options { public bool ComputeReferences; }
    public class Category { public ElementId Id; public string Name; }
    public class Parameter { public string AsString() { return null; } }
    public class Element
    {
        public Document Document; public ElementId Id, Type; public string Name = ""; public Category Category;
        public ElementId GetTypeId() { return Type ?? new ElementId(-1000); }
        public Parameter get_Parameter(BuiltInParameter one) { return null; }
        public BoundingBoxXYZ get_BoundingBox(object view) { return new BoundingBoxXYZ(); }
        // A type has its faces too, and that is how it passed for a mass.
        public GeometryElement get_Geometry(Options options)
        {
            var solid = new Solid();
            foreach (var n in new[] { new XYZ(1, 0, 0), new XYZ(-1, 0, 0), new XYZ(0, 1, 0), new XYZ(0, -1, 0), new XYZ(0, 0, 1), new XYZ(0, 0, -1) })
                solid.Faces.Add(new PlanarFace { FaceNormal = n });
            return new GeometryElement { solid };
        }
    }
    public class ElementType : Element { public string FamilyName = ""; }
    public class CurtainSystemType : ElementType { }
    public class Level : Element { public double ProjectElevation; }
    public class CurtainGrid
    {
        public ICollection<ElementId> GetPanelIds() { return new List<ElementId> { new ElementId(2) }; }
        public ICollection<ElementId> GetUGridLineIds() { return new List<ElementId>(); } public ICollection<ElementId> GetVGridLineIds() { return new List<ElementId>(); }
        public ICollection<ElementId> GetMullionIds() { return new List<ElementId>(); } public ICollection<CurtainCell> GetCurtainCells() { return new List<CurtainCell>(); }
    }
    public class CurtainGridSet : List<CurtainGrid> { }
    public class CurtainSystem : Element { public CurtainSystemType CurtainSystemType; public CurtainGridSet CurtainGrids = new CurtainGridSet(); }
    public class Creation
    {
        public Document Of;
        public ICollection<ElementId> NewCurtainSystem2(ReferenceArray faces, CurtainSystemType type)
        {
            var made = Of.Add(new CurtainSystem { CurtainSystemType = type }, 900);
            if (Of.TakesFaces) foreach (var face in faces) made.CurtainGrids.Add(new CurtainGrid());
            return new List<ElementId> { made.Id };
        }
    }
    public static class MassInstanceUtils
    {
        public static ICollection<ElementId> GetMassLevelIds(Document doc, ElementId id)
        {
            if (doc.GetElement(id) is ElementType) throw new ArgumentException("not a mass instance");
            return doc.Floors.ToList();
        }
        public static void AddMassLevelDataToMassInstance(Document doc, ElementId id, ElementId level) { doc.Floors.Add(level); }
    }
    public class Document
    {
        public Dictionary<ElementId, Element> All = new Dictionary<ElementId, Element>(); public List<ElementId> Floors = new List<ElementId>(); public bool TakesFaces = true;
        public Creation Create { get { return new Creation { Of = this }; } }
        public T Add<T>(T one, long id) where T : Element { one.Document = this; one.Id = new ElementId(id); All[one.Id] = one; return one; }
        public Element GetElement(ElementId id) { Element found; return id != null && All.TryGetValue(id, out found) ? found : null; }
        public Element GetElement(string uniqueId) { return null; }
        public void Regenerate() { }
    }
    public class ElementFilter { }
    public class ElementCategoryFilter : ElementFilter { public ElementId Of; public ElementCategoryFilter(BuiltInCategory c) { Of = new ElementId(c); } }
    public class LogicalOrFilter : ElementFilter { public ElementId A, B; public LogicalOrFilter(ElementCategoryFilter a, ElementCategoryFilter b) { A = a.Of; B = b.Of; } }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private IEnumerable<Element> _all;
        public FilteredElementCollector(Document doc) { _all = doc.All.Values.ToList(); }
        private FilteredElementCollector Only(Func<Element, bool> fits) { _all = _all.Where(fits).ToList(); return this; }
        public FilteredElementCollector WhereElementIsElementType() { return Only(e => e is ElementType); }
        public FilteredElementCollector WhereElementIsNotElementType() { return Only(e => !(e is ElementType)); }
        public FilteredElementCollector OfClass(Type one) { return Only(e => one.IsInstanceOfType(e)); }
        public FilteredElementCollector OfCategory(BuiltInCategory c) { return Only(e => e.Category != null && e.Category.Id == new ElementId(c)); }
        public FilteredElementCollector WherePasses(LogicalOrFilter f) { return Only(e => e.Category != null && (e.Category.Id == f.A || e.Category.Id == f.B)); }
        public ICollection<ElementId> ToElementIds() { return _all.Select(e => e.Id).ToList(); }
        public IEnumerator<Element> GetEnumerator() { return _all.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
}

namespace HeronHosts
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronHosts.Stand;

    public static class Skin
    {
        public static object Run(Document doc, IList<Element> elements, string host, string curtainSystemType, string faces)
        {
#line 1 "create-curtain-system/fragment.cs"
%(skin)s
#line default
            return %(skin.said)s;
        }
    }
    public static class Floors
    {
        public static object Run(Document doc, IList<Element> elements, string levelNames)
        {
#line 1 "create-mass-floors/fragment.cs"
%(floors)s
#line default
            return %(floors.said)s;
        }
    }

    public static class Program
    {
        private static object One(string what, string kind, string host)
        {
            var doc = new Document { TakesFaces = kind != "no grid" };
            var mass = new Category { Id = new ElementId(BuiltInCategory.OST_Mass), Name = "Mass" };
            var type = doc.Add(new ElementType { FamilyName = "Tower", Name = "20 m", Category = mass }, 10);
            var placed = doc.Add(new Element { Name = "20 m", Category = mass, Type = type.Id }, 11);
            doc.Add(new CurtainSystemType { FamilyName = "Curtain System", Name = "1500 x 3000" }, 12);
            doc.Add(new Level { Name = "Level 2", ProjectElevation = 10 }, 13);
            var given = new List<Element>();
            if (kind != "named") given.Add(kind == "type" ? type : placed);
            if (kind == "both") given.Add(type);
            try { return what == "skin" ? Skin.Run(doc, given, host, "1500 x 3000", "vertical") : Floors.Run(doc, given, ""); }
            catch (Exception ex) { return new { threw = ex.Message }; }
        }
        public static int Main(string[] args)
        {
            foreach (var one in JsonDocument.Parse(File.ReadAllText(args[0])).RootElement.EnumerateArray())
                Console.WriteLine(JsonSerializer.Serialize(One(one[0].GetString(), one[1].GetString(), one[2].GetString())));
            return 0;
        }
    }
}
"""

CASES = [["skin", "placed", ""], ["skin", "type", ""], ["skin", "both", ""], ["skin", "named", "10"], ["skin", "named", "Tower"],
         ["skin", "no grid", ""], ["floors", "placed", ""], ["floors", "type", ""], ["floors", "both", ""]]


def body(bench):
    said = bench.run(HARNESS, CARDS, CASES)
    if not check(said is not None, "the cards' C# builds and answers every case (%s)" % bench.tfm):
        return
    placed, a_type, both, by_id, by_name, bare, floor, floor_type, floor_both = said
    skin = lambda answer: "threw" not in answer and bench.word("create-curtain-system", answer)
    floors = lambda answer: "threw" not in answer and bench.word("create-mass-floors", answer)

    print("\n1. CREATE_CURTAIN_SYSTEM")
    check(skin(placed) == RUN.KEPT and placed["facesTaken"] == 4, "a placed mass takes it on its four upright faces, as before", placed)
    check(skin(a_type) == RUN.REFUSED and a_type["created"] == [] and "\"Tower : 20 m\" (id 10) is a type and not a placed mass" in (a_type["refused"] or ""),
          "its type: REFUSED, by name", a_type)
    check(skin(both) == RUN.REFUSED and both["created"] == [], "a mass and a type: refused as a whole, nothing half made", both)
    check(skin(by_id) == RUN.REFUSED, "the type's id in host: no", by_id)
    check(skin(by_name) == RUN.KEPT, "the family's name in host: the one placed", by_name)
    check("no curtain grid" in bare.get("threw", ""), "a curtain system with no curtain grid is rolled back", bare)

    print("\n2. CREATE_MASS_FLOORS")
    check(floors(floor) == RUN.KEPT and floor["added"] == 1, "a placed mass gets its floor, as before", floor)
    check(floors(floor_type) == RUN.REFUSED and "is a type and not a placed mass" in floor_type["refused"], "its type: REFUSED, by name", floor_type)
    check(floors(floor_both) == RUN.KEPT and floor_both["added"] == 1 and "is a type" in floor_both["report"], "both: the mass is done and the type is named", floor_both)


if __name__ == "__main__":
    sys.exit(RUN.suite("A type is no host (row 5b-3134)", body))
