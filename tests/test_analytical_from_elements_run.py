#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
CREATE_ANALYTICAL_ELEMENTS draws one from each element handed in, and ties it.

    python tests/test_analytical_from_elements_run.py
    python tests/test_analytical_from_elements_run.py <folder>    # another copy of it

WHAT WAS SEEN, on Revit 2024, 2026-12-28 (row 5b-3151)
Version 1 drew from typed points alone. PLACE_STRUCTURAL_LOADS sent the modeller to it for
"one from each beam", which it could not do, and ASSOCIATE_ANALYTICAL_ELEMENTS made a tie
that Heron took back without a word why (row 5b-2548).

HOW, AND WHAT IT CANNOT SAY
Both cards run whole against a small stand-in model (tests/support/cards_run.py) that keeps
what is drawn, what is tied, and puts both back when a step is rolled back. Whether Revit
takes these outlines, hands a wall's faces out so, and counts the change, is NEEDS REAL REVIT.
"""

import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "support"))
import cards_run as RUN                                           # noqa: E402

check = RUN.check
CARDS = {"create": "create-analytical-elements", "tie": "associate-analytical-elements"}

HARNESS = r"""
namespace HeronTies.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public enum BuiltInCategory { OST_Columns = -7 }
    public enum BuiltInParameter { FAMILY_BASE_LEVEL_PARAM, FAMILY_BASE_LEVEL_OFFSET_PARAM, FAMILY_TOP_LEVEL_PARAM, FAMILY_TOP_LEVEL_OFFSET_PARAM,
        WALL_CROSS_SECTION, WALL_BASE_CONSTRAINT, WALL_BASE_OFFSET, WALL_USER_HEIGHT_PARAM, WALL_TOP_IS_ATTACHED, WALL_BOTTOM_IS_ATTACHED, FLOOR_ATTR_THICKNESS_PARAM }
    public enum StorageType { Double, Integer, ElementId }
    public enum StructuralType { NonStructural, Beam, Brace, Column }
    public enum WallKind { Basic, Curtain, Stacked }
    public enum WallCrossSection { SingleSlanted, Vertical, Tapered }
    public enum ShellLayerType { Exterior, Interior }
    public enum CheckoutStatus { NotOwned, OwnedByOtherUser }
    public enum AnalyticalStructuralRole { Unset, StructuralRoleBeam, StructuralRoleMember, StructuralRoleColumn, StructuralRoleWall, StructuralRoleFloor }

    public class ElementId
    {
        public static readonly ElementId InvalidElementId = new ElementId(-1L);
        private readonly long _value;
        public ElementId(long value) { _value = value; }
        public ElementId(BuiltInCategory value) { _value = (long)value; }
        public override string ToString() { return _value.ToString(); }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other)._value == _value; }
        public override int GetHashCode() { return _value.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public class XYZ
    {
        public double X, Y, Z;
        public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; }
        public static XYZ BasisX { get { return new XYZ(1, 0, 0); } } public static XYZ BasisY { get { return new XYZ(0, 1, 0); } } public static XYZ BasisZ { get { return new XYZ(0, 0, 1); } }
        public double DotProduct(XYZ o) { return X * o.X + Y * o.Y + Z * o.Z; }
        public XYZ CrossProduct(XYZ o) { return new XYZ(Y * o.Z - Z * o.Y, Z * o.X - X * o.Z, X * o.Y - Y * o.X); }
        public double GetLength() { return Math.Sqrt(DotProduct(this)); }
        public double DistanceTo(XYZ o) { return (this - o).GetLength(); }
        public bool IsAlmostEqualTo(XYZ o) { return DistanceTo(o) < 1e-9; }
        public static XYZ operator -(XYZ a, XYZ b) { return new XYZ(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static XYZ operator +(XYZ a, XYZ b) { return new XYZ(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static XYZ operator *(XYZ a, double by) { return new XYZ(a.X * by, a.Y * by, a.Z * by); }
    }
    public class Transform { public XYZ By; public static Transform CreateTranslation(XYZ by) { return new Transform { By = by }; } }
    public abstract class Curve
    {
        public XYZ A, B; public XYZ GetEndPoint(int end) { return end == 0 ? A : B; }
        public double Length { get { return A.DistanceTo(B); } }
        public abstract Curve CreateTransformed(Transform by);
        public abstract XYZ Evaluate(double at, bool normalised);
        public IList<XYZ> Tessellate() { return new List<XYZ> { A, Evaluate(0.5, true), B }; }
    }
    public class Line : Curve
    {
        public static Line CreateBound(XYZ a, XYZ b) { if (a.DistanceTo(b) < 0.0026) throw new ArgumentException("Curve length is too small."); return new Line { A = a, B = b }; }
        public override Curve CreateTransformed(Transform by) { return new Line { A = A + by.By, B = B + by.By }; }
        public override XYZ Evaluate(double at, bool normalised) { return A + (B - A) * at; }
    }
    public class Arc : Curve
    {
        public XYZ Middle, Center; public double Radius { get { return Center.DistanceTo(A); } }
        public static Arc Create(XYZ a, XYZ b, XYZ on) { return new Arc { A = a, B = b, Middle = on, Center = new XYZ(0, 0, a.Z) }; }
        public override Curve CreateTransformed(Transform by) { return new Arc { A = A + by.By, B = B + by.By, Middle = Middle + by.By, Center = Center + by.By }; }
        public override XYZ Evaluate(double at, bool normalised) { return Middle; }
    }
    public class HermiteSpline : Line { }
    public class CurveLoop : IEnumerable<Curve>
    {
        private readonly List<Curve> _all = new List<Curve>();
        public void Append(Curve one) { _all.Add(one); }
        public static CurveLoop Create(IList<Curve> all)
        {
            for (var i = 0; i < all.Count; i++) if (all[i].B.DistanceTo(all[(i + 1) % all.Count].A) > 1e-6) throw new ArgumentException("The input curves are not contiguous.");
            var made = new CurveLoop(); made._all.AddRange(all); return made;
        }
        public IEnumerator<Curve> GetEnumerator() { return _all.GetEnumerator(); } IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
    public class CurveArray : List<Curve> { }
    public class Category { public string Name; public ElementId Id = new ElementId(-1000L); }
    public class Parameter { public StorageType StorageType; public double D; public int I; public ElementId E; public double AsDouble() { return D; } public int AsInteger() { return I; } public ElementId AsElementId() { return E; } }
    public class Location { } public class LocationCurve : Location { public Curve Curve; } public class LocationPoint : Location { public XYZ Point; }
    public class Element
    {
        public ElementId Id, TypeId = ElementId.InvalidElementId; public string Name = "", Owner; public Category Category = new Category(); public Location Location; public Document Document;
        public Dictionary<BuiltInParameter, object> P = new Dictionary<BuiltInParameter, object>();
        public ElementId GetTypeId() { return TypeId; }
        public Parameter get_Parameter(BuiltInParameter which)
        {
            object held; if (!P.TryGetValue(which, out held)) return null;
            return held is double ? new Parameter { StorageType = StorageType.Double, D = (double)held } : held is int ? new Parameter { StorageType = StorageType.Integer, I = (int)held } : new Parameter { StorageType = StorageType.ElementId, E = (ElementId)held };
        }
    }
    public class Level : Element { public double ProjectElevation; }
    public class FamilyInstance : Element { public StructuralType StructuralType; public ElementId StructuralMaterialId = new ElementId(70L); public int Attached = -1; }
    public class ColumnAttachment { public static ColumnAttachment GetColumnAttachment(FamilyInstance of, int end) { return of.Attached == end ? new ColumnAttachment() : null; } }
    public class Face { public virtual object GetSurface() { return null; } }
    public class PlanarFace : Face { public XYZ Origin, FaceNormal; }
    public class RoundFace : Face { public double Radius; public override object GetSurface() { return new CylindricalSurface { Radius = Radius }; } }
    public class CylindricalSurface { public double Radius; }
    public class CompoundStructure { public int StructuralMaterialIndex; public ElementId GetMaterialId(int at) { return new ElementId(71L); } }
    public class WallType { public WallKind Kind; public CompoundStructure GetCompoundStructure() { return new CompoundStructure(); } }
    public class FloorType : WallType { }
    public class HostObject : Element
    {
        public List<Face> Faces = new List<Face>(); public ElementId SketchId = ElementId.InvalidElementId; public int Inserts;
        public object GetGeometryObjectFromReference(Face one) { return one; }
        public IList<ElementId> FindInserts(bool a, bool b, bool c, bool d) { return Enumerable.Repeat(Id, Inserts).ToList(); }
    }
    public class Wall : HostObject { public WallType WallType = new WallType(); public double Width = 1; public XYZ Orientation; }
    public class Floor : HostObject { public FloorType FloorType = new FloorType(); }
    public class BeamSystem : Element { } public class Truss : Element { }
    public class Sketch : Element { public List<CurveArray> Profile = new List<CurveArray>(); }
    public static class HostObjectUtils
    {
        public static IList<Face> GetSideFaces(HostObject of, ShellLayerType side) { return of.Faces.Count < 2 ? new List<Face>() : new List<Face> { of.Faces[side == ShellLayerType.Exterior ? 0 : 1] }; }
        public static IList<Face> GetTopFaces(HostObject of) { return of.Faces; }
    }
    public static class WorksharingUtils { public static CheckoutStatus GetCheckoutStatus(Document doc, ElementId id, out string owner) { owner = doc.GetElement(id).Owner; return owner == null ? CheckoutStatus.NotOwned : CheckoutStatus.OwnedByOtherUser; } }

    public class AnalyticalElement : Element { public ElementId MaterialId; public AnalyticalStructuralRole StructuralRole; }
    public class AnalyticalSurfaceBase : AnalyticalElement { public CurveLoop Outer; public CurveLoop GetOuterContour() { return Outer; } }
    public class AnalyticalMember : AnalyticalElement
    {
        public Curve Along; private ElementId _section; public ElementId SectionTypeId { get { return _section; } set { if (value == new ElementId(66L)) throw new ArgumentException("The type is not a structural one."); _section = value; } }
        public Curve GetCurve() { return Along; }
        public static bool IsValidCurve(Curve c) { return !(c is HermiteSpline); }
        public static AnalyticalMember Create(Document doc, Curve c) { return doc.Draw(new AnalyticalMember { Along = c }, "Analytical Members"); }
    }
    public class AnalyticalPanel : AnalyticalSurfaceBase
    {
        public double Thickness;
        public static AnalyticalPanel Create(Document doc, CurveLoop c) { return doc.Draw(new AnalyticalPanel { Outer = c }, "Analytical Panels"); }
        public static AnalyticalPanel Create(Document doc, Curve c, XYZ up)
        {
            var top = c.CreateTransformed(Transform.CreateTranslation(up));
            var loop = new CurveLoop(); loop.Append(c); loop.Append(Line.CreateBound(c.B, top.B)); loop.Append(new Line { A = top.B, B = top.A }); loop.Append(Line.CreateBound(top.A, c.A));
            return doc.Draw(new AnalyticalPanel { Outer = loop }, "Analytical Panels");
        }
    }
    public class AnalyticalOpening : AnalyticalSurfaceBase { public static AnalyticalOpening Create(Document doc, CurveLoop c, ElementId panel) { doc.Openings++; return new AnalyticalOpening(); } }
    public class AnalyticalLinkType : Element { }
    public class AnalyticalLink : Element
    {
        public XYZ Start, End; public ElementId StartHubId, EndHubId;
        public static bool IsValidHub(Document doc, ElementId id) { return false; }
        public static AnalyticalLink Create(Document doc, ElementId type, ElementId a, ElementId b) { return null; }
    }
    public class AnalyticalToPhysicalAssociationManager
    {
        private Document _doc;
        public static AnalyticalToPhysicalAssociationManager GetAnalyticalToPhysicalAssociationManager(Document doc) { return new AnalyticalToPhysicalAssociationManager { _doc = doc }; }
        public static bool IsAnalyticalElement(Document doc, ElementId id) { return doc.GetElement(id) is AnalyticalElement; }
        public static bool IsPhysicalElement(Document doc, ElementId id) { return !IsAnalyticalElement(doc, id); }
        public bool HasAssociation(ElementId id) { return _doc.Ties.Any(t => t[0] == id || t[1] == id); }
        public ElementId GetAssociatedElementId(ElementId id) { var t = _doc.Ties.FirstOrDefault(x => x[0] == id || x[1] == id); return t == null ? ElementId.InvalidElementId : t[0] == id ? t[1] : t[0]; }
        public void RemoveAssociation(ElementId id) { _doc.Ties.RemoveAll(t => t[0] == id || t[1] == id); }
        public void AddAssociation(ElementId a, ElementId p)
        {
            if (_doc.GetElement(p).Name == "untieable") throw new ArgumentException("Physical id is not valid.");
            if (HasAssociation(a) || HasAssociation(p)) throw new ArgumentException("has already defined another association");
            _doc.Ties.Add(new[] { a, p });
        }
    }
    public class SubTransaction : IDisposable
    {
        private readonly Document _doc; private Dictionary<string, Element> _model; private List<ElementId[]> _ties; private int _openings;
        public SubTransaction(Document doc) { _doc = doc; }
        public void Start() { _model = new Dictionary<string, Element>(_doc.Model); _ties = _doc.Ties.ToList(); _openings = _doc.Openings; }
        public void Commit() { } public void Dispose() { }
        public void RollBack() { _doc.Model = _model; _doc.Ties = _ties; _doc.Openings = _openings; }
    }
    public class Document
    {
        public bool IsWorkshared = true, BreaksOnRegenerate; public int Openings, Next = 900; public Dictionary<string, Element> Model = new Dictionary<string, Element>(); public List<ElementId[]> Ties = new List<ElementId[]>();
        public T Add<T>(long id, string kind, string name, T one) where T : Element { one.Id = new ElementId(id); one.Document = this; one.Category = new Category { Name = kind }; one.Name = name; Model[id.ToString()] = one; return one; }
        public T Draw<T>(T one, string kind) where T : Element { return Add(++Next, kind, "", one); }
        public Element GetElement(ElementId id) { Element found; return id != null && Model.TryGetValue(id.ToString(), out found) ? found : null; }
        public void Regenerate() { if (BreaksOnRegenerate) throw new InvalidOperationException("Regeneration failed."); }
    }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private IEnumerable<Element> _from;
        public FilteredElementCollector(Document doc) { _from = doc.Model.Values.ToList(); }
        public FilteredElementCollector OfClass(Type type) { _from = _from.Where(e => type.IsInstanceOfType(e)); return this; }
        public IList<Element> ToElements() { return _from.ToList(); }
        public IEnumerator<Element> GetEnumerator() { return _from.GetEnumerator(); } IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
}

namespace HeronTies
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronTies.Stand;
    using Said = System.Collections.Generic.Dictionary<string, object>;

    public static class Program
    {
        public static Said Create(Document doc, IList<Element> elements, string kind, IList<XYZ> points, string level, string type)
        {
#line 1 "create-analytical-elements/fragment.cs"
%(create)s
#line default
            return %(create.said)s;
        }
        public static Said Tie(Document doc, IList<Element> elements, bool replace)
        {
#line 1 "associate-analytical-elements/fragment.cs"
%(tie)s
#line default
            return %(tie.said)s;
        }

        const double M = 1 / 0.3048;
        static XYZ At(double x, double y, double z) { return new XYZ(x * M, y * M, z * M); }
        static CurveArray Box(double x, double y, double wide, double deep, double z)
        {
            var c = new[] { At(x, y, z), At(x + wide, y, z), At(x + wide, y + deep, z), At(x, y + deep, z) }; var made = new CurveArray();
            for (var i = 0; i < 4; i++) made.Add(Line.CreateBound(c[i], c[(i + 1) % 4])); return made;
        }

        // Metres. Level 1 at 0 and Level 2 at 4. 11 a beam, 12 a column, 13 a wall 5 m long drawn on its exterior face and 0.3 m
        // thick, 14 a floor with a hole. 21 a beam tied to 801, 22 a borrowed beam, 23 a beam an untied member 802 lies on,
        // 24 a spline beam, 25 one Revit ties to nothing, 26 a beam of a type Revit will not take, 27 a column attached at its top.
        // 31 curtain, 32 slanted, 33 attached wall, 34 a curved wall, 35 a wall with a door, 36 a wall with an edited profile.
        // 41 a floor that slopes, 42 one with two flat parts, 43 one of two separate areas. 51 a duct, 52 a beam system.
        static Document Made()
        {
            var doc = new Document(); var one = new ElementId(1L); var two = new ElementId(2L);
            doc.Add(1, "Levels", "Level 1", new Level()); doc.Add(2, "Levels", "Level 2", new Level { ProjectElevation = 4 * M });
            Func<long, double, FamilyInstance> beam = (id, y) => doc.Add(id, "Structural Framing", "Beam", new FamilyInstance { StructuralType = StructuralType.Beam, TypeId = new ElementId(60L), Location = new LocationCurve { Curve = Line.CreateBound(At(0, y, 4), At(6, y, 4)) } });
            Func<long, double, FamilyInstance> column = (id, x) => { var c = doc.Add(id, "Structural Columns", "Column", new FamilyInstance { StructuralType = StructuralType.Column, TypeId = new ElementId(61L), Location = new LocationPoint { Point = At(x, 0, 9) } });
                c.P[BuiltInParameter.FAMILY_BASE_LEVEL_PARAM] = one; c.P[BuiltInParameter.FAMILY_BASE_LEVEL_OFFSET_PARAM] = -0.5 * M; c.P[BuiltInParameter.FAMILY_TOP_LEVEL_PARAM] = two; c.P[BuiltInParameter.FAMILY_TOP_LEVEL_OFFSET_PARAM] = 0.0; return c; };
            Func<long, double, Wall> wall = (id, y) => { var w = doc.Add(id, "Walls", "Wall", new Wall { Width = 0.3 * M, Orientation = new XYZ(0, 1, 0), Location = new LocationCurve { Curve = Line.CreateBound(At(0, y, 0), At(5, y, 0)) } });
                w.Faces.Add(new PlanarFace { Origin = At(1, y, 1), FaceNormal = new XYZ(0, 1, 0) }); w.Faces.Add(new PlanarFace { Origin = At(1, y - 0.3, 1), FaceNormal = new XYZ(0, -1, 0) });
                w.P[BuiltInParameter.WALL_BASE_CONSTRAINT] = one; w.P[BuiltInParameter.WALL_BASE_OFFSET] = 0.0; w.P[BuiltInParameter.WALL_USER_HEIGHT_PARAM] = 3.0 * M; w.P[BuiltInParameter.WALL_CROSS_SECTION] = 1; return w; };
            Func<long, double, CurveArray[], Floor> floor = (id, z, loops) => { var s = doc.Add(id + 500, "<Sketch>", "", new Sketch()); s.Profile.AddRange(loops);
                var f = doc.Add(id, "Floors", "Slab", new Floor { SketchId = s.Id }); f.Faces.Add(new PlanarFace { Origin = At(0, 0, z), FaceNormal = new XYZ(0, 0, 1) }); f.P[BuiltInParameter.FLOOR_ATTR_THICKNESS_PARAM] = 0.2 * M; return f; };
            beam(11, 0); column(12, 0); wall(13, 0); floor(14, 4, new[] { Box(1, 1, 1, 1, 0), Box(0, 0, 6, 5, 0) });
            beam(21, 1); doc.Add(801, "Analytical Members", "", new AnalyticalMember { Along = Line.CreateBound(At(0, 1, 4), At(6, 1, 4)) }); doc.Ties.Add(new[] { new ElementId(801L), new ElementId(21L) });
            beam(22, 2).Owner = "another"; beam(23, 3); doc.Add(802, "Analytical Members", "", new AnalyticalMember { Along = Line.CreateBound(At(6, 3, 4), At(0, 3, 4)) });
            beam(24, 4).Location = new LocationCurve { Curve = new HermiteSpline { A = At(0, 4, 4), B = At(6, 4, 4) } }; beam(25, 5).Name = "untieable"; beam(26, 6).TypeId = new ElementId(66L); column(27, 7).Attached = 1;
            wall(31, 1).WallType.Kind = WallKind.Curtain; wall(32, 2).P[BuiltInParameter.WALL_CROSS_SECTION] = 0; wall(33, 3).P[BuiltInParameter.WALL_TOP_IS_ATTACHED] = 1;
            var round = wall(34, 4); round.Location = new LocationCurve { Curve = Arc.Create(At(5, 0, 0), At(0, 5, 0), At(5 * Math.Sqrt(0.5), 5 * Math.Sqrt(0.5), 0)) }; round.Faces.Clear(); round.Faces.Add(new RoundFace { Radius = 5 * M }); round.Faces.Add(new RoundFace { Radius = 4.7 * M });
            wall(35, 5).Inserts = 1; var cut = wall(36, 6); var profile = doc.Add(536, "<Sketch>", "", new Sketch()); cut.SketchId = profile.Id;
            var c4 = new[] { At(0, 6, 0), At(5, 6, 0), At(5, 6, 4), At(0, 6, 2) }; var drawn = new CurveArray(); for (var i = 0; i < 4; i++) drawn.Add(Line.CreateBound(c4[i], c4[(i + 1) % 4])); profile.Profile.Add(drawn);
            var slope = floor(41, 4, new[] { Box(0, 10, 6, 5, 0) }); ((PlanarFace)slope.Faces[0]).FaceNormal = new XYZ(-0.6, 0, 0.8);
            floor(42, 4, new[] { Box(0, 20, 6, 5, 0) }).Faces.Add(new PlanarFace { Origin = At(0, 0, 5), FaceNormal = new XYZ(0, 0, 1) }); floor(43, 4, new[] { Box(0, 30, 6, 5, 0), Box(20, 30, 2, 2, 0) });
            doc.Add(51, "Ducts", "Duct", new Element()); doc.Add(52, "Structural Beam Systems", "System", new BeamSystem());
            return doc;
        }

        public static void Main(string[] args)
        {
            foreach (var one in JsonDocument.Parse(File.ReadAllText(args[0])).RootElement.EnumerateArray())
            {
                var asked = one.EnumerateArray().Select(x => x.GetString()).ToList();
                var doc = Made();
                doc.BreaksOnRegenerate = asked.Remove("breaks");
                var had = doc.Model.Count; var tied = doc.Ties.Count;
                Said answer;
                try
                {
                    if (asked[0] == "tie") answer = Tie(doc, asked.Skip(1).Select(n => doc.Model[n]).ToList(), false);
                    else
                    {
                        var points = asked[1].Length == 0 ? new List<XYZ>() : asked[1].Split(';').Select(p => p.Split(',').Select(double.Parse).ToArray()).Select(p => At(p[0], p[1], p[2])).ToList();
                        answer = Create(doc, asked.Skip(3).Select(n => doc.Model[n]).ToList(), asked[0], points, asked[2], "none");
                    }
                }
                catch (InvalidOperationException ex) { answer = new Said { { "_threw", ex.Message } }; }
                answer["_drawn"] = doc.Model.Count - had; answer["_tied"] = doc.Ties.Count - tied; answer["_holes"] = doc.Openings;
                answer["_set"] = doc.Model.Values.OfType<AnalyticalMember>().Count(m => m.SectionTypeId != null && m.MaterialId != null) + doc.Model.Values.OfType<AnalyticalPanel>().Count(p => p.Thickness > 0 && p.MaterialId != null);
                Console.WriteLine(JsonSerializer.Serialize(answer));
            }
        }
    }
}
"""

NO, KEPT = RUN.REFUSED, RUN.KEPT


def of(*ids, kind="", points="", level="none"):
    return [kind, points, level] + [str(i) for i in ids]


# what is asked: (the case, the outcome word, words the answer holds, words it must not hold, drawn, tied, holes)
CASES = {
    "a beam": (of(11), KEPT, ["'created': 1,", "from (0, 0, 4000) mm to (6000, 0, 4000) mm", "(11), tied to it"], [], 1, 1, 0),
    "a column, from its base and offset to its top": (of(12), KEPT, ["from (0, 0, -500) mm to (0, 0, 4000) mm"], ["attached"], 1, 1, 0),
    "a wall, on the middle of its thickness": (of(13), KEPT, ["(0, -150, 0) mm; (5000, -150, 0) mm; (5000, -150, 3000) mm; (0, -150, 3000) mm"], ["Note"], 1, 1, 0),
    "a floor with a hole, on its top": (of(14), KEPT, ["(0, 0, 4000) mm; (6000, 0, 4000) mm", "1 hole(s)"], [], 1, 1, 1),
    "all four at once": (of(11, 12, 13, 14), KEPT, ["'created': 4,", "4 analytical element(s) drawn and tied"], ["left out"], 4, 4, 1),
    "the same beam handed in twice": (of(11, 11), KEPT, ["'created': 1,"], [], 1, 1, 0),
    "only the members asked": (of(11, 13, kind="member"), KEPT, ["'created': 1,", "it makes a panel, and member was asked"], [], 1, 1, 0),
    "only the panels asked": (of(11, kind="panel"), NO, ["it makes a member, and panel was asked"], [], 0, 0, 0),
    "one that has its own already": (of(21), NO, ["it has its analytical element already (801)"], [], 0, 0, 0),
    "a borrowed one beside a free one": (of(22, 11), KEPT, ["'created': 1,", "it is borrowed by another user", "1 left out"], [], 1, 1, 0),
    "one an untied member lies on, drawn the other way": (of(23), NO, ["analytical element 802, tied to nothing"], [], 0, 0, 0),
    "a beam on a spline": (of(24), NO, ["runs on another curve"], [], 0, 0, 0),
    "a beam Revit will not tie: its drawing is taken back": (of(25, 11), KEPT, ["'created': 1,", "Physical id is not valid", "It was taken back"], [], 1, 1, 0),
    "a type Revit will not take is named": (of(26), KEPT, ["its section type was not taken over: The type is not a structural one"], [], 1, 1, 0),
    "a column attached at its top": (of(27), KEPT, ["its top is attached, and the line stops at its level and offset"], [], 1, 1, 0),
    "a curtain wall": (of(31), NO, ["curtain or stacked wall"], [], 0, 0, 0),
    "a slanted wall": (of(32), NO, ["slanted or tapered"], [], 0, 0, 0),
    "an attached wall": (of(33), NO, ["top or base is attached"], [], 0, 0, 0),
    "a curved wall, on the middle of its thickness": (of(34), KEPT, ["(4850, 0, 0) mm; (4850, 0, 3000) mm; (0, 4850, 0) mm"], [], 1, 1, 0),
    "a wall with a door": (of(35), KEPT, ["1 door, window or opening in it is not cut out"], [], 1, 1, 0),
    "a wall with an edited profile": (of(36), KEPT, ["(5000, 5850, 4000) mm; (0, 5850, 2000) mm"], [], 1, 1, 0),
    "a floor that slopes": (of(41), KEPT, ["(0, 10000, 4000) mm; (6000, 10000, 8500) mm"], [], 1, 1, 0),
    "a floor with two flat parts": (of(42), NO, ["not one flat face"], [], 0, 0, 0),
    "a floor of two separate areas": (of(43), NO, ["more than one separate area"], [], 0, 0, 0),
    "a duct and a beam system": (of(51, 52), NO, ["this is none of them; type the points", "select its beams"], [], 0, 0, 0),
    "an analytical member handed in": (of(802), NO, ["it is an analytical element itself"], [], 0, 0, 0),
    "elements and a level": (of(11, level="Level 2"), NO, ["leave the level out"], [], 0, 0, 0),
    "nothing at all": (of(), NO, ["Nothing says what to draw"], [], 0, 0, 0),
    "points and no kind": (of(points="0,0,0;6,0,0"), NO, ["Nothing says what to draw"], [], 0, 0, 0),
    "points, as before, with a beam selected": (of(11, kind="member", points="0,0,0;6,0,0", level="Level 2"), KEPT, ["from (0, 0, 4000) mm to (6000, 0, 4000) mm", "tied to no physical element"], [], 1, 0, 0),
    "three corners, as before": (of(kind="panel", points="0,0,0;6,0,0;6,4,0"), KEPT, ["with 3 corners"], [], 1, 0, 0),
    "corners typed in metres": (of(kind="panel", points="0,0,0;0.006,0,0;0.006,0.004,0"), NO, ["looks like METRES", "6 m is 6000"], [], 0, 0, 0),
    "a wall panel standing up, one way over 300 mm": (of(kind="panel", points="0,0,0;0.2,0,0;0.2,0,3;0,0,3"), KEPT, ["with 4 corners"], [], 1, 0, 0),
    "a member and no points, as before": (of(kind="member"), NO, ["exactly two points; 0 were given"], [], 0, 0, 0),
    "a kind it does not know": (of(11, kind="beam"), NO, ["is not a kind of analytical element"], [], 0, 0, 0),
    "a tie alone says why it may be taken back": (["tie", "802", "11"], KEPT, ["Revit does not count a tie alone", "Analyze > Associate", "CREATE_ANALYTICAL_ELEMENTS"], [], 0, 1, 0),
    "two beams to tie": (["tie", "11", "22"], NO, ["exactly two: one analytical"], ["does not count"], 0, 0, 0),
}


def body(bench):
    cases = [case[0] for case in CASES.values()]
    answers = bench.run(HARNESS, CARDS, cases + [of(11, 12) + ["breaks"]])
    if answers is None:
        check(False, "the cards' C# builds and runs")
        return
    for (label, (case, word, held, not_held, drawn, tied, holes)), answer in zip(CASES.items(), answers):
        said = str(answer)
        got = answer.get("_threw") or bench.word(CARDS["tie" if case[0] == "tie" else "create"], answer)
        check(got == word, "%s: %s" % (label, word), "%s - %s" % (got, said[:600]))
        for words in held:
            check(words in said, "%s: it says %r" % (label, words), said[:900])
        for words in not_held:
            check(words not in said, "%s: it does not say %r" % (label, words), said[:900])
        left = (answer["_drawn"], answer["_tied"], answer["_holes"])
        check(left == (drawn, tied, holes), "%s: %d drawn, %d tied, %d holes in the model" % (label, drawn, tied, holes), left)
    by = dict(zip(CASES, answers))
    check(by["all four at once"]["_set"] == 4, "each has its section or thickness, and its material", by["all four at once"]["_set"])
    check("Everything this call drew is taken back" in answers[-1].get("_threw", ""), "a model Revit cannot rebuild stops the whole call", str(answers[-1])[:300])
    with open(bench.path("place-structural-loads", "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
        check("CREATE_ANALYTICAL_ELEMENTS with no points" in handle.read(), "PLACE_STRUCTURAL_LOADS says how to ask for them")


if __name__ == "__main__":
    sys.exit(RUN.suite("AN ANALYTICAL ELEMENT FROM EACH ELEMENT, TIED IN THE SAME CHANGE", body))
