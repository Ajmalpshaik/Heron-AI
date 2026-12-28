#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A roof edge's number is said with where the edge is (row 5b-2792).

Run with:  python tests/test_roof_edges_say_where.py [folder with older cards]

SLOPE_ROOF_EDGES numbers the edges along the footprint as Revit returns it, not
in the order the corners were typed, and its answer after sloping gave each edge
its number and length alone - on a rectangle two edges read the same. The list,
the read-back and the finding must each give the two ends in mm. The whole of
the card's C# is run on stand-ins; the order Revit itself returns is NEEDS REAL
REVIT (NEEDS-CHECKING VJ3).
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

    public abstract class Curve
    {
        public abstract double Length { get; }
        public abstract XYZ GetEndPoint(int end);
    }
    public class Line : Curve
    {
        private readonly XYZ _a, _b;
        public Line(XYZ a, XYZ b) { _a = a; _b = b; }
        public override double Length { get { return _a.DistanceTo(_b); } }
        public override XYZ GetEndPoint(int end) { return end == 0 ? _a : _b; }
    }
    public class ModelCurve : Element { public Curve GeometryCurve; public bool Defines; public double Slope; }
    public class ModelCurveArray : List<ModelCurve> { }
    public class ModelCurveArrArray : List<ModelCurveArray>
    {
        public int Size { get { return Count; } }
        public ModelCurveArray get_Item(int at) { return this[at]; }
    }
    public class BoundingBoxXYZ { public XYZ Min, Max; }
    public partial class Element { public ElementId GroupId = ElementId.InvalidElementId; public ElementId LevelId = new ElementId(3); }
    public class Level : Element { public double ProjectElevation; }
    public class RoofBase : Element { }
    public class ExtrusionRoof : RoofBase { }
    public class FootPrintRoof : RoofBase
    {
        public ModelCurveArray Loop = new ModelCurveArray();
        public ModelCurveArrArray GetProfiles() { return new ModelCurveArrArray { Loop }; }
        public bool get_DefinesSlope(ModelCurve c) { return c.Defines; }
        public void set_DefinesSlope(ModelCurve c, bool to) { c.Defines = to; }
        public double get_SlopeAngle(ModelCurve c) { return c.Slope; }
        public void set_SlopeAngle(ModelCurve c, double to) { c.Slope = to; }
        public BoundingBoxXYZ get_BoundingBox(object view) { return new BoundingBoxXYZ { Min = new XYZ(0, 0, 0), Max = new XYZ(1, 1, 5) }; }
    }
    public class Application { public double ShortCurveTolerance = 0.0026, AngleTolerance = 0.0017; }
    public partial class Document { public Application Application = new Application(); }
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
        private static object Run(Document doc, IList<Element> elements, string roofShape, double pitchDegrees, string edgeNumbers)
        {
#line 1 "slope-roof-edges/fragment.cs"
%(card)s
#line default
            return new { sloped, upright, differs, readBack, refused, findings };
        }

        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    var doc = new Document();
                    doc.Add(new Level { Name = "Level 1" }, 3);
                    var roof = doc.Add(new FootPrintRoof { Name = "Generic" }, 1);
                    // 8000 x 6000, starting at the east side - not where anyone typed the first corner.
                    var wide = one.GetProperty("wide").GetDouble(); var narrow = one.GetProperty("narrow").GetDouble();
                    var corners = new[] { new XYZ(wide, 0, 0), new XYZ(wide, 6000, 0), new XYZ(wide - narrow, 6000, 0), new XYZ(0, 0, 0) };
                    for (var i = 0; i < 4; i++)
                        roof.Loop.Add(doc.Add(new ModelCurve { GeometryCurve = new Line(corners[i].Multiply(1 / 304.8), corners[(i + 1) % 4].Multiply(1 / 304.8)) }, 10 + i));
                    Console.WriteLine(JsonSerializer.Serialize(Run(doc, new List<Element> { roof },
                        one.GetProperty("shape").GetString(), 30, one.GetProperty("edges").GetString())));
                }
            return 0;
        }
    }
}
"""

CASES = {
    "listed first": dict(shape="edges", edges=""),
    "one edge sloped": dict(shape="edges", edges="1"),
    "a number past the last": dict(shape="edges", edges="9"),
    "gable": dict(shape="gable", edges=""),
    "gable on a square": dict(shape="gable", edges="", wide=6000),
    "the square, as it was told": dict(shape="edges", edges="2, 4", wide=6000),
    "gable on a tapered one": dict(shape="gable", edges="", narrow=5000),
}
for one in CASES.values():
    one.setdefault("wide", 8000)
    one.setdefault("narrow", one["wide"])
EAST = "from (8000, 0) to (8000, 6000) mm"
WEST = "from (0, 6000) to (0, 0) mm"


def judge(said):
    for label in ("listed first", "a number past the last"):
        one = said[label]
        check(one["sloped"] == 0 and EAST in one["refused"] and WEST in one["refused"],
              "%s: nothing changed, every edge with its two ends - %r" % (label, one["refused"]))
    one = said["one edge sloped"]
    check(one["sloped"] == 1 and one["upright"] == 3 and not one["refused"], "one edge sloped, three upright")
    check(EAST in one["readBack"] and WEST in one["readBack"],
          "the read-back tells the two 6000 mm edges apart - %r" % one["readBack"])
    check(any("edge(s) 1 (%s)" % EAST in line for line in one["findings"]), "and so does the finding - %r" % one["findings"])
    one = said["gable"]
    check(one["sloped"] == 2 and one["upright"] == 2 and "from (8000, 6000) to (0, 6000) mm, eave" in one["readBack"],
          "a gable says which sides it took as eaves - %r" % one["readBack"])
    # Row 5b-3093: the refusal is answered with this same card, not with Edit Footprint by hand.
    one = said["gable on a square"]
    check(one["sloped"] == 0 and 'edgeNumbers="1, 3"' in one["refused"] and 'edgeNumbers="2, 4"' in one["refused"]
          and "roofShape=edges" in one["refused"] and "edge 1, 6000 mm, from (6000, 0) to (6000, 6000) mm" in one["refused"],
          "a gable on a square gives both ways as edge numbers, and where they lie - %r" % one["refused"])
    one = said["the square, as it was told"]
    check(one["sloped"] == 2 and one["upright"] == 2 and not one["refused"], "and those numbers are taken - %r" % one)
    one = said["gable on a tapered one"]
    check(one["sloped"] == 0 and "roofShape=edges" in one["refused"] and "edge 4" in one["refused"],
          "four sides in no two pairs: the same - %r" % one["refused"])
    check(not any("Edit Footprint" in answer["refused"] for answer in said.values()), "nobody is sent to Edit Footprint by hand")


if __name__ == "__main__":
    sys.exit(HELPER.main("A roof edge's number is said with where the edge is (rows 5b-2792 and 5b-3093)", STAND_INS, HARNESS,
                         {"card": "slope-roof-edges"}, CASES, judge))
