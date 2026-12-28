#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A look first is never answered KEPT, and a read that measured nothing is a refusal.

    python tests/test_a_look_is_not_a_change_run.py

WHY IT EXISTS - rows 5b-2772 and 5b-2773, seen on Revit 2024 on 2026-12-28.
DRAW_MEP_FROM_CAD with previewOnly drew nothing and answered KEPT, because the runs it
read off the drawing were declared as something it did. CREATE_SHEETS' preview and the
survey and listOnly of EXTRACT_CAD_CURVES were declared the same way. REPORT_ROOF_REACH
given one wall said "Nothing was measured" and answered ANSWERED.

HOW, AND WHAT IT CANNOT SAY
The outcome word is taken from the outcome code itself, off each card's own `provides`
(tests/support/cards_run.py). EXTRACT_CAD_CURVES and REPORT_ROOF_REACH run in full; the
two that need a whole project are asked with an answer shaped as their C# leaves it,
and each value's place in that C# is read out of the file. The drawings, the rays and
the sheets are NEEDS REAL REVIT - Group VD.

A second tree may be named, to see it fail on older code:
    python tests/test_a_look_is_not_a_change_run.py <folder>
"""

import io
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "support"))
import cards_run as RUN                                           # noqa: E402

check = RUN.check
MEP, SHEETS, CURVES, ROOFS = ("draw-mep-from-cad", "create-sheets", "extract-cad-curves", "report-roof-reach")

HARNESS = r"""
namespace HeronLook.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public class ElementId
    {
        private readonly long _value;
        public ElementId(long value) { _value = value; }
        public override string ToString() { return _value.ToString(); }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other)._value == _value; }
        public override int GetHashCode() { return _value.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public class UV { }
    public class XYZ
    {
        public double X, Y, Z;
        public static readonly XYZ BasisZ = new XYZ(0, 0, 1);
        public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; }
        public double DistanceTo(XYZ o) { return (this - o).GetLength(); }
        public double GetLength() { return Math.Sqrt(DotProduct(this)); }
        public double DotProduct(XYZ o) { return X * o.X + Y * o.Y + Z * o.Z; }
        public XYZ Add(XYZ o) { return new XYZ(X + o.X, Y + o.Y, Z + o.Z); }
        public XYZ Multiply(double by) { return new XYZ(X * by, Y * by, Z * by); }
        public XYZ Negate() { return Multiply(-1); }
        public XYZ Normalize() { return Multiply(1 / GetLength()); }
        public static XYZ operator -(XYZ a, XYZ b) { return new XYZ(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
    }
    public class Category { public string Name; }
    public class Options { public object DetailLevel; }
    public enum ViewDetailLevel { Fine }
    public class GeometryObject { public ElementId GraphicsStyleId = new ElementId(1); }
    public class GeometryElement : List<GeometryObject> { }
    public class GeometryInstance : GeometryObject { public GeometryElement Held = new GeometryElement(); public GeometryElement GetInstanceGeometry() { return Held; } }
    public class Curve : GeometryObject
    {
        public XYZ A, B; public bool IsBound = true;
        public XYZ GetEndPoint(int which) { return which == 0 ? A : B; }
        public XYZ Evaluate(double at, bool normalised) { return A.Add((B - A).Multiply(at)); }
    }
    public class Line : Curve { public XYZ Direction { get { return (B - A).Normalize(); } } public static Line CreateBound(XYZ a, XYZ b) { return new Line { A = a, B = b }; } }
    public class Arc : Curve { public XYZ Center, Normal; public double Radius; }
    public class PolyLine : GeometryObject { public IList<XYZ> GetCoordinates() { return new List<XYZ>(); } }
    public class Edge { public IList<XYZ> Tessellate() { return new List<XYZ>(); } }
    public class Solid : GeometryObject { public double Volume; public List<Edge> Edges = new List<Edge>(); }
    public class IntersectionResult { public UV UVPoint; }
    public class Face : GeometryObject { public IntersectionResult Project(XYZ p) { return null; } public XYZ ComputeNormal(UV at) { return XYZ.BasisZ; } }
    public class Reference { public ElementId ElementId; }
    public class ReferenceWithContext { public double Proximity; public Reference GetReference() { return null; } }
    public enum FindReferenceTarget { Face }
    public class ReferenceIntersector
    {
        public ReferenceIntersector(ElementId id, FindReferenceTarget what, View3D view) { }
        public IList<ReferenceWithContext> Find(XYZ from, XYZ toward) { return new List<ReferenceWithContext>(); }
    }
    public enum BooleanOperationsType { Intersect }
    public static class BooleanOperationsUtils { public static Solid ExecuteBooleanOperation(Solid a, Solid b, BooleanOperationsType how) { return null; } }

    public class Element
    {
        public ElementId Id; public string Name = ""; public Category Category;
        public GeometryElement Shape = new GeometryElement();
        public GeometryElement get_Geometry(Options options) { return Shape; }
        public GeometryObject GetGeometryObjectFromReference(Reference reference) { return null; }
    }
    public class Plane { public XYZ Normal; public static Plane CreateByNormalAndOrigin(XYZ normal, XYZ origin) { return new Plane { Normal = normal }; } }
    public class SketchPlane : Element
    {
        public Plane Held;
        public Plane GetPlane() { return Held; }
        public static SketchPlane Create(Document doc, Plane plane) { return new SketchPlane { Held = plane }; }
    }
    public class ModelCurve : Element { public Curve GeometryCurve; public SketchPlane SketchPlane; }
    public class ModelCurveArray : List<ModelCurve> { }
    public class RoofBase : Element { }
    public class ExtrusionRoof : RoofBase { public ModelCurveArray GetProfile() { return new ModelCurveArray { new ModelCurve { SketchPlane = new SketchPlane { Held = new Plane { Normal = new XYZ(0, 1, 0) } } } }; } }
    public class FootPrintRoof : RoofBase { public List<ModelCurveArray> GetProfiles() { return new List<ModelCurveArray>(); } public bool get_DefinesSlope(ModelCurve curve) { return false; } }
    public class View : Element { public bool IsTemplate; }
    public class View3D : View { }
    public class GraphicsStyle : Element { public Category GraphicsStyleCategory; }
    public class ImportInstance : Element { }
    public class Creation
    {
        private int _next = 900;
        public Element NewModelCurve(Curve curve, SketchPlane plane) { return new Element { Id = new ElementId(_next++) }; }
        public Element NewDetailCurve(View view, Curve curve) { return new Element { Id = new ElementId(_next++) }; }
    }
    public class Document
    {
        public Creation Create = new Creation();
        public Element GetElement(ElementId id) { return new GraphicsStyle { Id = id, GraphicsStyleCategory = new Category { Name = "M-DUCT" } }; }
    }
}

namespace HeronLook
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronLook.Stand;

    public static class Curves
    {
        public static Dictionary<string, object> Run(Document doc, IList<Element> imports, IList<string> layerNames, bool asDetailLines, View view, int maxCurves, bool listOnly)
        {
#line 1 "extract-cad-curves/fragment.cs"
%(curves)s
#line default
            return %(curves.said)s;
        }
    }

    public static class Roofs
    {
        public static Dictionary<string, object> Run(Document doc, View3D view3d, IList<Element> elements)
        {
#line 1 "report-roof-reach/fragment.cs"
%(roofs)s
#line default
            return %(roofs.said)s;
        }
    }

    public static class Program
    {
        public static void Main(string[] args)
        {
            foreach (var one in JsonDocument.Parse(File.ReadAllText(args[0])).RootElement.EnumerateArray())
            {
                var asked = one.EnumerateArray().Select(x => x.GetString()).ToList();
                var doc = new Document();
                Dictionary<string, object> answer;
                if (asked[0] == "curves")
                {
                    var drawing = new GeometryInstance();
                    for (var i = 0; i < 3; i++) drawing.Held.Add(Line.CreateBound(new XYZ(0, i, 0), new XYZ(9, i, 0)));
                    var import = new ImportInstance { Id = new ElementId(50) };
                    import.Shape.Add(drawing);
                    var layers = asked[1] == "" ? new List<string>() : new List<string> { asked[1] };
                    answer = Curves.Run(doc, new List<Element> { import }, layers, false, null, 0, asked[2] == "list");
                }
                else
                {
                    var given = new List<Element>();
                    foreach (var kind in asked.Skip(2))
                        given.Add(kind == "wall" ? new Element { Id = new ElementId(60 + given.Count), Category = new Category { Name = "Walls" } }
                            : (Element)new ExtrusionRoof { Id = new ElementId(60 + given.Count), Name = "Wing" });
                    var view = asked[1] == "none" ? null : new View3D { Id = new ElementId(9), Name = "3D", IsTemplate = asked[1] == "template" };
                    answer = Roofs.Run(doc, view, given);
                }
                Console.WriteLine(JsonSerializer.Serialize(answer));
            }
        }
    }
}
"""


def source(bench, card):
    with io.open(bench.path(card, "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
        return handle.read()


def shaped(bench, card, **filled):
    """An answer with every declared value empty, but for the ones named."""
    empty = {"int": 0, "bool": False, "string": ""}
    answer = dict((p["name"], empty.get(p["type"], [])) for p in bench.provides(card))
    answer.update(filled)
    return answer


def body(bench):
    answers = bench.run(HARNESS, {"curves": CURVES, "roofs": ROOFS}, [
        ["curves", "", "draw"], ["curves", "M-DUCT", "list"], ["curves", "M-DUCT", "draw"], ["curves", "m-duct", "draw"],
        ["roofs", "3d", "wall"], ["roofs", "3d", "roof"], ["roofs", "none", "roof", "roof"],
        ["roofs", "template", "roof", "roof"], ["roofs", "3d", "roof", "roof"]])
    if answers is None:
        check(False, "both cards' C# builds and runs")
        return
    survey, listed, drawn, no_layer, wall, one_roof, no_view, template, apart = answers

    check(survey["layerCounts"] and bench.word(CURVES, survey) == RUN.NOTHING_CHANGED,
          "a CAD survey lists the layers and reads NOTHING CHANGED", bench.word(CURVES, survey))
    check("M-DUCT: (0, 0, 0)" in listed["coordinates"] and bench.word(CURVES, listed) == RUN.NOTHING_CHANGED,
          "listOnly gives the coordinates and reads NOTHING CHANGED", bench.word(CURVES, listed))
    check(bench.word(CURVES, no_layer) == RUN.REFUSED,      # a no since version 6, row 5b-2880
          "a layer that is not there draws nothing and reads REFUSED", bench.word(CURVES, no_layer))
    check(len(drawn["created"]) == 3 and bench.word(CURVES, drawn) == RUN.KEPT,
          "three lines drawn read KEPT", bench.word(CURVES, drawn))

    preview = shaped(bench, MEP, runsFound="Linework from (0, 0) to (9000, 0) mm\n1. ...", skipped=2)
    check(bench.word(MEP, preview) == RUN.NOTHING_CHANGED,
          "a duct or pipe preview reads NOTHING CHANGED", bench.word(MEP, preview))
    real = shaped(bench, MEP, runsFound="Linework ...", created=["1", "2"])
    check(bench.word(MEP, real) == RUN.KEPT, "and runs that were drawn read KEPT", bench.word(MEP, real))
    check("if (refused.Length == 0 && !previewOnly)" in source(bench, MEP),
          "a duct or pipe preview draws nothing: the drawing stands behind !previewOnly")

    preview = shaped(bench, SHEETS, preview="A-101 \"Plan\" on Border: A1: would be made")
    check(bench.word(SHEETS, preview) == RUN.NOTHING_CHANGED,
          "a sheet preview reads NOTHING CHANGED", bench.word(SHEETS, preview))
    real = shaped(bench, SHEETS, created=["1"], numberedAs=["1"])
    check(bench.word(SHEETS, real) == RUN.KEPT, "and a sheet that was made reads KEPT", bench.word(SHEETS, real))
    check("if (previewOnly) step.RollBack();" in source(bench, SHEETS),
          "a sheet preview keeps nothing: each sheet is rolled back")

    for what, answer, words in (("one wall", wall, "0 roof(s) were selected"), ("one roof", one_roof, "1 roof(s) were selected"),
                                ("two roofs and no 3D view", no_view, "none was given"),
                                ("two roofs and a view template", template, "is a template")):
        check(bench.word(ROOFS, answer) == RUN.REFUSED and words in str(answer.get("refused")),
              "roof reach given %s is REFUSED, and says why" % what, bench.word(ROOFS, answer))
        check(answer["findings"] and answer["findings"][0].startswith("Nothing was measured"),
              "and its first line still says so")
    check(bench.word(ROOFS, apart) == RUN.ANSWERED and apart["findings"][0].startswith("NOT MEASURED"),
          "two roofs whose ends face nothing are an answer, as before", bench.word(ROOFS, apart))


def main():
    return RUN.suite("A look is not a change, and a read that measured nothing is a refusal", body)


if __name__ == "__main__":
    sys.exit(main())
