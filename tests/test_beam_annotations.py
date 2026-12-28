#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A beam standing alone takes its spots, and a tagged one its missing spots
(rows 5b-2796 and 5b-2797).

Run with:  python tests/test_beam_annotations.py [folder with older cards]

Revit 2024 refused both spot elevations on a beam nothing cuts - "Spot Dimension
does not lie on its reference" - and took all four on two joined beams. The
stand-in does what that shows: a face read through GetInstanceGeometry gives a
reference it will not annotate, one read through GetSymbolGeometry a reference it
will, and then only at a point that really lies on that face IN THE MODEL. The
beam is turned and lifted, so a point left in the family's own coordinates fails.

And ADD_BEAM_ANNOTATIONS left a tagged beam alone altogether. The whole C# of
that card, ADD_SPOT_ELEVATIONS and ADD_SPOT_COORDINATES is run here; that Revit
itself takes these references is NEEDS REAL REVIT (NEEDS-CHECKING VJ7 to VJ9).
"""

import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "support"))
import card_stand_in as HELPER                              # noqa: E402

check = HELPER.check

STAND_INS = r"""
namespace Stand
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    public enum BuiltInCategory { OST_StructuralFraming, OST_StructuralFramingTags, OST_MultiCategoryTags, OST_SpotElevations, OST_SpotCoordinates }
    public enum ViewType { FloorPlan, EngineeringPlan, CeilingPlan, AreaPlan, Section, Elevation, Detail, ThreeD, Schedule }
    public enum ViewDetailLevel { Fine }
    public enum DimensionStyleType { SpotElevation, SpotCoordinate }
    public enum ElementTypeGroup { SpotElevationType }
    public enum StructuralType { Beam, Brace }
    public enum TagOrientation { Horizontal }

    public class Reference { public PlanarFace On; public ElementId Of; public bool Copied; public Reference() { } public Reference(Element of) { Of = of.Id; } }
    public abstract class Curve
    {
        public XYZ A, B;
        public double Length { get { return A.DistanceTo(B); } }
        public XYZ GetEndPoint(int end) { return end == 0 ? A : B; }
        public XYZ Evaluate(double at, bool normalised) { return A + (B - A).Multiply(at); }
    }
    public class Line : Curve { }
    public class Edge { public Curve Is; public Curve AsCurve() { return Is; } }
    public class EdgeArray : List<Edge> { }
    public class GeometryObject { }
    public class GeometryElement : List<GeometryObject> { }
    public class BoundingBoxUV { public UV Min, Max; }
    public class IntersectionResult { public UV UVPoint; public XYZ XYZPoint; }
    public class Face : GeometryObject
    {
        public Reference Reference;
        public virtual BoundingBoxUV GetBoundingBox() { return null; }
        public virtual XYZ Evaluate(UV at) { return null; }
        public virtual bool IsInside(UV at) { return false; }
    }
    // A level rectangle in a frame of its own: the family's, or the model's.
    public class PlanarFace : Face
    {
        private readonly double _x0, _x1, _y0, _y1, _z, _way;
        private readonly Transform _in;
        public PlanarFace(double x0, double x1, double y0, double y1, double z, double way, Transform frame, Transform inModel, bool copied)
        {
            _x0 = x0; _x1 = x1; _y0 = y0; _y1 = y1; _z = z; _way = way; _in = frame;
            Reference = new Reference { On = frame == inModel ? this : new PlanarFace(x0, x1, y0, y1, z, way, inModel, inModel, false), Copied = copied };
        }
        public XYZ FaceNormal { get { return _in.OfVector(new XYZ(0, 0, _way)); } }
        public override BoundingBoxUV GetBoundingBox() { return new BoundingBoxUV { Min = new UV(_x0, _y0), Max = new UV(_x1, _y1) }; }
        public override XYZ Evaluate(UV at) { return _in.OfPoint(new XYZ(at.U, at.V, _z)); }
        public override bool IsInside(UV at) { return at.U > _x0 - 1e-9 && at.U < _x1 + 1e-9 && at.V > _y0 - 1e-9 && at.V < _y1 + 1e-9; }
        public IntersectionResult Project(XYZ p)
        {
            var q = _in.Inverse.OfPoint(p);
            var at = new UV(q.X, q.Y);
            return new IntersectionResult { UVPoint = at, XYZPoint = Evaluate(at) };
        }
        public bool Holds(XYZ p) { var hit = Project(p); return IsInside(hit.UVPoint) && hit.XYZPoint.DistanceTo(p) < 1e-6; }
        public List<EdgeArray> EdgeLoops
        {
            get
            {
                var at = new[] { new UV(_x0, _y0), new UV(_x1, _y0), new UV(_x1, _y1), new UV(_x0, _y1) };
                var loop = new EdgeArray();
                for (var i = 0; i < 4; i++) loop.Add(new Edge { Is = new Line { A = Evaluate(at[i]), B = Evaluate(at[(i + 1) % 4]) } });
                return new List<EdgeArray> { loop };
            }
        }
    }
    public class FaceArray : List<Face> { public int Size { get { return Count; } } }
    public class Solid : GeometryObject { public FaceArray Faces = new FaceArray(); }
    public class GeometryInstance : GeometryObject
    {
        public Transform Transform;
        public GeometryElement Own, Copy;
        public GeometryElement GetSymbolGeometry() { return Own; }
        public GeometryElement GetInstanceGeometry() { return Copy; }
    }
    public class Options { public bool ComputeReferences; public ViewDetailLevel DetailLevel; }
    public partial class Element
    {
        public Location Location;
        public ElementId OwnerViewId;
        private ElementId _type = ElementId.InvalidElementId;
        public ElementId GetTypeId() { return _type; }
        public void ChangeTypeId(ElementId to) { _type = to; }
        public virtual GeometryElement get_Geometry(Options o) { return null; }
    }
    public class Location { }
    public class LocationCurve : Location { public Curve Curve; }
    public class FamilySymbol : ElementType { }
    public class SpotDimensionType : ElementType { public DimensionStyleType StyleType; }
    // 6000 long, 300 wide and 500 deep below its own line.
    public class FamilyInstance : Element
    {
        public StructuralType StructuralType = StructuralType.Beam;
        public bool Alone;
        public Transform Stands;
        private GeometryElement Box(Transform frame, bool copied)
        {
            var solid = new Solid();
            double l = 6000 / 304.8, w = 150 / 304.8, d = 500 / 304.8;
            solid.Faces.Add(new PlanarFace(0, l, -w, w, -d, -1, frame, Stands, copied));   // the soffit first, as Revit does
            solid.Faces.Add(new PlanarFace(0, l, -w, w, 0, 1, frame, Stands, copied));
            return new GeometryElement { solid };
        }
        public override GeometryElement get_Geometry(Options o)
        {
            if (!Alone) return Box(Stands, false);
            return new GeometryElement { new GeometryInstance { Transform = Stands, Own = Box(Transform.Identity, false), Copy = Box(Stands, true) } };
        }
    }
    public class AssemblyInstance : Element { public ICollection<ElementId> GetMemberIds() { return new List<ElementId>(); } }
    public class Group : Element { public IList<ElementId> GetMemberIds() { return new List<ElementId>(); } }
    public class BeamSystem : Element { public ICollection<ElementId> GetBeamIds() { return new List<ElementId>(); } }
    public class Grid : Element { public Curve Curve; }
    public class View : Element
    {
        public bool IsTemplate; public ViewType ViewType = ViewType.FloorPlan; public int Scale = 100;
        public XYZ RightDirection = XYZ.BasisX, UpDirection = XYZ.BasisY, ViewDirection = XYZ.BasisZ;
        public bool GetCategoryHidden(ElementId id) { return false; }
    }
    public class View3D : View { public bool IsPerspective, IsLocked; }
    public class IndependentTag : Element
    {
        public ElementId On;
        public ICollection<ElementId> GetTaggedLocalElementIds() { return new List<ElementId> { On }; }
        public static IndependentTag Create(Document doc, ElementId type, ElementId view, Reference on, bool leader, TagOrientation turn, XYZ at)
        {
            var tag = doc.Add(new IndependentTag { OwnerViewId = view, On = on.Of }, 500 + doc.Model.Count);
            tag.ChangeTypeId(type);
            return tag;
        }
    }
    public class SpotDimension : Element
    {
        public XYZ Origin;
        public string ValueString { get { return Math.Round(Origin.Z * 304.8).ToString(); } }
        public SpotDimensionType SpotDimensionType { set { ChangeTypeId(value.Id); } }
    }
    public class Creation
    {
        public Document Document;
        private SpotDimension Spot(View view, Reference on, XYZ at, BuiltInCategory category)
        {
            if (on.Copied || !on.On.Holds(at)) throw new InvalidOperationException("Spot Dimension does not lie on its reference.");
            return Document.Add(new SpotDimension { OwnerViewId = view.Id, Origin = at, Category = new Category { Id = new ElementId(category) } }, 500 + Document.Model.Count);
        }
        public SpotDimension NewSpotElevation(View view, Reference on, XYZ at, XYZ bend, XYZ end, XYZ to, bool leader) { return Spot(view, on, at, BuiltInCategory.OST_SpotElevations); }
        public SpotDimension NewSpotCoordinate(View view, Reference on, XYZ at, XYZ bend, XYZ end, XYZ to, bool leader) { return Spot(view, on, at, BuiltInCategory.OST_SpotCoordinates); }
    }
    public partial class Document
    {
        public Creation Create;
        public ElementId GetDefaultFamilyTypeId(ElementId category) { return new ElementId(90); }
        public ElementId GetDefaultElementTypeId(ElementTypeGroup group) { return new ElementId(91); }
        public void Delete(ElementId id) { Model.RemoveAll(e => e.Id == id); }
    }
}
"""

HARNESS = r"""
namespace Runs
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using Stand;

    public static class Program
    {
        private static object Beams(Document doc, View view, IList<Element> elements, string tagType, string spotType, string tagAt, string spotsAt, string face)
        {
#line 1 "add-beam-annotations/fragment.cs"
%(beams)s
#line default
            return new { tagged, spots = newSpots.Count, alreadyTagged = alreadyTagged.Count, notAnnotated = notAnnotated.Count, refused, said = report };
        }

        private static object Elevations(Document doc, View view, IList<Element> elements, bool preferTopFace, double leaderOffsetMm)
        {
#line 1 "add-spot-elevations/fragment.cs"
%(elevations)s
#line default
            return new { spots = placed, refused, said = string.Join(" | ", findings) };
        }

        private static object Coordinates(Document doc, View view, IList<Element> elements, string spotType, string at, double leaderOffsetMm)
        {
#line 1 "add-spot-coordinates/fragment.cs"
%(coordinates)s
#line default
            return new { spots = placed, refused, said = report };
        }

        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    Func<string, string, string> text = (key, none) => { JsonElement held; return one.TryGetProperty(key, out held) ? held.GetString() : none; };
                    var doc = new Document();
                    doc.Create = new Creation { Document = doc };
                    doc.Add(new FamilySymbol { Name = "Standard", FamilyName = "Framing Tag", Category = new Category { Name = "Structural Framing Tags", Id = new ElementId(BuiltInCategory.OST_StructuralFramingTags) } }, 90);
                    doc.Add(new SpotDimensionType { Name = "Triangle", FamilyName = "Spot Elevations", StyleType = DimensionStyleType.SpotElevation }, 91);
                    doc.Add(new SpotDimensionType { Name = "Cross", FamilyName = "Spot Coordinates", StyleType = DimensionStyleType.SpotCoordinate }, 92);
                    var view = doc.Add(new View { Name = "Level 2" }, 1);
                    // Turned a quarter and lifted to 4000, with its line on its top.
                    var stands = new Transform(Math.PI / 2, new XYZ(3000 / 304.8, 1000 / 304.8, 4000 / 304.8));
                    var beam = doc.Add(new FamilyInstance
                    {
                        Name = "UB305", Alone = text("beam", "alone") == "alone", Stands = stands,
                        Category = new Category { Name = "Structural Framing", Id = new ElementId(BuiltInCategory.OST_StructuralFraming) },
                        Location = new LocationCurve { Curve = new Line { A = stands.OfPoint(new XYZ(0, 0, 0)), B = stands.OfPoint(new XYZ(6000 / 304.8, 0, 0)) } }
                    }, 10);
                    if (text("tagged", "no") == "yes") doc.Add(new IndependentTag { On = beam.Id, OwnerViewId = view.Id }, 40);
                    var elements = new List<Element> { beam };
                    object said = null;
                    try
                    {
                        for (var n = 0; n < (text("twice", "no") == "yes" ? 2 : 1); n++)
                            said = text("card", "beams") == "elevations" ? Elevations(doc, view, elements, text("face", "top") == "top", 0)
                                : text("card", "beams") == "coordinates" ? Coordinates(doc, view, elements, "Cross", text("at", ""), 0)
                                : Beams(doc, view, elements, "", "", text("tag", ""), text("spotsAt", ""), text("face", ""));
                    }
                    catch (Exception failure) { said = new { spots = -1, refused = "THREW " + failure.Message, said = failure.StackTrace }; }
                    Console.WriteLine(JsonSerializer.Serialize(said));
                }
            return 0;
        }
    }
}
"""

CASES = {
    "joined": dict(beam="joined"),
    "alone": dict(),
    "alone, bottom": dict(face="bottom"),
    "tagged already": dict(tagged="yes"),
    "tagged already, no tag asked": dict(tagged="yes", tag="none"),
    "tagged already, no spots asked": dict(tagged="yes", spotsAt="none"),
    "run twice": dict(beam="joined", twice="yes"),
    "elevation, joined": dict(card="elevations", beam="joined"),
    "elevation, alone": dict(card="elevations"),
    "elevation, alone, bottom": dict(card="elevations", face="bottom"),
    "coordinate, joined": dict(card="coordinates", beam="joined"),
    "coordinate, alone": dict(card="coordinates"),
    "coordinate, alone, corners": dict(card="coordinates", at="corners"),
}


def judge(said):
    for label, level in (("joined", 4000), ("alone", 4000), ("alone, bottom", 3500)):
        one = said[label]
        check(one["tagged"] == 1 and one["spots"] == 2 and one["said"].count('showing "%d"' % level) == 2,
              "%s: the tag and both spots, at %d mm - %r" % (label, level, one["said"]))
    one = said["tagged already"]
    check(one["tagged"] == 0 and one["spots"] == 2 and one["alreadyTagged"] == 1 and one["notAnnotated"] == 0
          and "no second one placed" in one["said"], "tagged already: no second tag, both spots placed - %r" % one["said"])
    one = said["tagged already, no tag asked"]
    check(one["spots"] == 2 and one["alreadyTagged"] == 0, "tagged, with only spots asked for: both placed - %r" % one["said"])
    one = said["tagged already, no spots asked"]
    check(one["tagged"] == 0 and one["spots"] == 0 and one["alreadyTagged"] == 1 and one["notAnnotated"] == 0,
          "tagged, with only a tag asked for: left alone - %r" % one["said"])
    one = said["run twice"]
    check(one["tagged"] == 0 and one["spots"] == 0 and one["said"].count("a spot elevation is already at the") == 2, "run twice: nothing stacked - %r" % one["said"])
    for label, count, level in (("elevation, joined", 1, "4000 mm"), ("elevation, alone", 1, "4000 mm"), ("elevation, alone, bottom", 1, "3500 mm"),
                                ("coordinate, joined", 1, "(3000, 4000, 4000)"), ("coordinate, alone", 1, "(3000, 4000, 4000)"),
                                ("coordinate, alone, corners", 4, "(3150, 1000, 4000)")):
        one = said[label]
        check(one["spots"] == count and level in one["said"], "%s: %d placed, at %s - %r" % (label, count, level, one["said"]))


if __name__ == "__main__":
    sys.exit(HELPER.main("A beam alone takes its spots, and a tagged one its missing spots (rows 5b-2796, 5b-2797)",
                         STAND_INS, HARNESS,
                         {"beams": "add-beam-annotations", "elevations": "add-spot-elevations", "coordinates": "add-spot-coordinates"},
                         CASES, judge))
