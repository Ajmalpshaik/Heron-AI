#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   4
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Which way is ACROSS a duct - DIMENSION_ELEMENT_FACES' own C#, run against stand-ins
(row 5b-2915).

    python tests/test_a_duct_is_dimensioned_across_its_run.py

WHY IT EXISTS. With no direction given, everything that is not a wall was measured up
and down, a floor's way. In a plan that runs into the view, so a duct, a pipe and a cable
tray were refused there: the width on a plan is what is asked for most.

HOW, AND WHAT IT CANNOT SAY
The part that picks the direction and gathers the faces is lifted out of the card whole
and run with small classes under Revit's names; tests/support/cards_run.py builds it. The
string itself is Revit's, and NEEDS REAL REVIT - Group VP.

A second tree may be named, to see it fail on older code:
    python tests/test_a_duct_is_dimensioned_across_its_run.py <folder>
"""

import io
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "support"))
import cards_run as RUN                                           # noqa: E402

check = RUN.check
CARD = "dimension-element-faces"
FROM, TO = "        // The direction, in the model.", "        // DOES THIS VIEW SHOW IT"

HARNESS = r"""
namespace HeronAcross.Stand
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    public class ElementId { public long N; public ElementId(long n) { N = n; } public override string ToString() { return N.ToString(); } }
    public class XYZ
    {
        public double X, Y, Z;
        public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; }
        public static XYZ BasisX { get { return new XYZ(1, 0, 0); } }
        public static XYZ BasisY { get { return new XYZ(0, 1, 0); } }
        public static XYZ BasisZ { get { return new XYZ(0, 0, 1); } }
        public double DotProduct(XYZ o) { return X * o.X + Y * o.Y + Z * o.Z; }
        public XYZ CrossProduct(XYZ o) { return new XYZ(Y * o.Z - Z * o.Y, Z * o.X - X * o.Z, X * o.Y - Y * o.X); }
        public double GetLength() { return Math.Sqrt(DotProduct(this)); }
        public XYZ Normalize() { var l = GetLength(); return new XYZ(X / l, Y / l, Z / l); }
        public static XYZ operator *(XYZ a, double k) { return new XYZ(a.X * k, a.Y * k, a.Z * k); }
    }
    public class Curve { }
    public class Arc : Curve { }
    public class Line : Curve { public XYZ Direction; public XYZ Evaluate(double at, bool normal) { return new XYZ(0, 0, 0); } }
    public class Location { }
    public class LocationCurve : Location { public Curve Curve; }
    public class GeometryObject { }
    public class Reference { public Reference() { } public Reference(Element of) { } }
    public class Face { public Reference Reference = new Reference(); }
    public class PlanarFace : Face { public XYZ FaceNormal, Origin; }
    public class CylindricalFace : Face { }
    public class FaceArray : List<Face> { public int Size { get { return Count; } } }
    public class Solid : GeometryObject { public FaceArray Faces = new FaceArray(); }
    public class Options { }
    public class Element
    {
        public ElementId Id = new ElementId(1); public Location Location; public Solid Shape = new Solid();
        public IEnumerable<GeometryObject> get_Geometry(Options options) { return new GeometryObject[] { Shape }; }
    }
    public class CurtainGridLine : Element { public Curve FullCurve; }
    public class CurtainGrid { public IList<ElementId> GetUGridLineIds() { return null; } public IList<ElementId> GetVGridLineIds() { return null; } }
    public class Wall : Element { public XYZ Orientation; public CurtainGrid CurtainGrid; }
    public class Floor : Element { }
    public class MEPCurve : Element { }
    public class View { public XYZ ViewDirection, RightDirection, UpDirection; }
    public class Document { public Element GetElement(ElementId id) { return null; } }
}

namespace HeronAcross
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronAcross.Stand;

    public static class Program
    {
        // A box: its run, its width square to that in plan, its depth.
        private static Element Box(Element made, XYZ run, XYZ wide, double width, double depth, bool round)
        {
            var deep = run.CrossProduct(wide).Normalize();
            made.Location = new LocationCurve { Curve = new Line { Direction = run } };
            Action<XYZ, double> pair = (way, size) =>
            {
                foreach (var side in new[] { 0.5, -0.5 })
                    made.Shape.Faces.Add(new PlanarFace { FaceNormal = way * (side * 2), Origin = way * (side * size) });
            };
            pair(run, 10.0);
            if (round) made.Shape.Faces.Add(new CylindricalFace());
            else { pair(wide, width); pair(deep, depth); }
            return made;
        }

        private static Element Made(string what)
        {
            XYZ east = XYZ.BasisX, north = XYZ.BasisY, up = XYZ.BasisZ;
            var slant = new XYZ(1, 1, 0).Normalize();
            if (what == "duct") return Box(new MEPCurve(), east, north, 0.5, 0.2, false);
            if (what == "slanted") return Box(new MEPCurve(), slant, new XYZ(-slant.Y, slant.X, 0), 0.5, 0.2, false);
            if (what == "falling") { var run = new XYZ(1, 0, -0.02).Normalize(); return Box(new MEPCurve(), run, north, 0.5, 0.2, false); }
            if (what == "riser") return Box(new MEPCurve(), up, north, 0.5, 0.2, false);
            if (what == "pipe") return Box(new MEPCurve(), east, north, 0.1, 0.1, true);
            if (what == "flex") { var flex = Box(new MEPCurve(), east, north, 0.2, 0.2, true); flex.Location = new LocationCurve { Curve = new Arc() }; return flex; }
            if (what == "floor") { var slab = Box(new Floor(), east, north, 8.0, 0.15, false); slab.Location = null; return slab; }
            var wall = (Wall)Box(new Wall(), east, north, 0.23, 3.0, false);
            wall.Orientation = north;
            return wall;
        }

        public static Dictionary<string, object> Run(string what, string viewed, string way)
        {
            var doc = new Document();
            var element = Made(what);
            var wall = element as Wall;
            var view = viewed == "plan" ? new View { ViewDirection = XYZ.BasisZ, RightDirection = XYZ.BasisX, UpDirection = XYZ.BasisY }
                : viewed == "along" ? new View { ViewDirection = XYZ.BasisY * -1, RightDirection = XYZ.BasisX, UpDirection = XYZ.BasisZ }
                : new View { ViewDirection = XYZ.BasisX, RightDirection = XYZ.BasisY, UpDirection = XYZ.BasisZ };
            var normal = view.ViewDirection;
            var options = new Options();
            var tolerance = 0.0005;
            var noFaces = new List<ElementId>();
            var noOpeningFaces = new List<ElementId>();
            var lines = new List<string>();
            double? size = null;
            foreach (var once in new[] { 0 })
            {
#line 1 "dimension-element-faces/fragment.cs"
%(part)s
#line default
                size = Math.Round(kept[kept.Count - 1].Key - kept[0].Key, 4);
            }
            return new Dictionary<string, object> { { "size", size }, { "lines", lines }, { "none", noFaces.Count } };
        }

        public static int Main(string[] args)
        {
            foreach (var one in JsonDocument.Parse(File.ReadAllText(args[0])).RootElement.EnumerateArray())
                Console.WriteLine(JsonSerializer.Serialize(Run(one[0].GetString(), one[1].GetString(), one[2].GetString())));
            return 0;
        }
    }
}
"""

# what, in which view, asked which way: the size of the string, or the words of the refusal.
CASES = [
    ("a duct's width in a plan", "duct", "plan", "across", 0.5),
    ("a duct on a slant in the plan", "slanted", "plan", "across", 0.5),
    ("a duct with a fall, in a plan", "falling", "plan", "across", 0.5),
    ("a duct's depth in a section along it", "duct", "along", "across", 0.2),
    ("a riser's width in a section", "riser", "along-end", "across", 0.5),
    ("a duct seen end on: its depth, as before", "duct", "along-end", "across", 0.2),
    ("a riser in a plan runs into the view: refused, as before", "riser", "plan", "across", "runs into the view"),
    ("a pipe is round", "pipe", "plan", "across", "round"),
    ("a flex has no one run: refused, as before", "flex", "plan", "across", "runs into the view"),
    ("a floor in a plan: refused, as before", "floor", "plan", "across", "runs into the view"),
    ("a floor in a section: its depth, as before", "floor", "along", "across", 0.15),
    ("a wall in a plan: its thickness, as before", "wall", "plan", "across", 0.23),
    ("a duct along its run, as before", "duct", "plan", "along", 10.0),
    ("a duct asked vertical in a plan, as before", "duct", "plan", "vertical", 0.5),
]


def body(bench):
    with io.open(bench.path(CARD, "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
        text = handle.read()
    if not check(text.count(FROM) == 1 and text.count(TO) == 1, "the part that picks the direction is where it was"):
        return
    part = text[text.index(FROM):text.index(TO)]
    said = bench.run(HARNESS.replace("%(part)s", part), {}, [list(one[1:4]) for one in CASES])
    if not check(said is not None, "the card's C# builds and answers every case (%s)" % bench.tfm):
        return
    for (what, _, _, _, wanted), got in zip(CASES, said):
        if isinstance(wanted, float):
            check(got["size"] == wanted and got["none"] == 0, "%s: %s" % (what, wanted), got)
        else:
            check(got["size"] is None and got["none"] == 1 and wanted in " ".join(got["lines"]), what, got)


if __name__ == "__main__":
    sys.exit(RUN.suite("Across a duct is square to its run, in the view (row 5b-2915)", body))
