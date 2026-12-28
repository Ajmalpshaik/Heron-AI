#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
SET_VIEW_CROP writes a square outline as the view's plain crop rectangle, and
says a repair apart from a refusal - its own C#, run against a stand-in view.

    python tests/test_square_crop_stays_a_rectangle.py

WHY THIS EXISTS
---------------
Row 5b-2913, seen in Revit 2024. Four corners making a plain rectangle, square to
the plan, were kept as a SHAPED crop, and the picture tool then gave no model
position: "the plan's crop is shaped, not a plain rectangle". And row 5b-2545: a
room's outline listed a repair of 0 mm under `refused`.

HOW
---
The whole fragment.cs against a small stand-in of a view, its crop box and its
crop shape. As in Revit, the crop box written under a shape does nothing. No
vendor type is named.

WHAT IT CANNOT SAY
------------------
What Revit does with the box. A pass is NOT a proof: NEEDS REAL REVIT. Exits 3
when .NET is absent or cannot build here, which is NOT a pass.
"""

import importlib.util
import io
import json
import os
import shutil
import subprocess
import sys
import tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
SPEC = importlib.util.spec_from_file_location("delete_reply", os.path.join(HERE, "test_delete_reply.py"))
RUNNER = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(RUNNER)
check = RUNNER.check

CARD = os.path.join(RUNNER.ROOT, "brain", "fragments", "set-view-crop", "impl", "any", "fragment.cs")

PROGRAM = r"""
namespace HeronCrop
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;

    public enum BuiltInParameter { VIEWER_CROP_REGION, VIEWER_CROP_REGION_VISIBLE, VIEWER_ANNOTATION_CROP_ACTIVE }
    public enum ViewType { FloorPlan, DraftingView, Legend }
    public class ElementId { }
    public class XYZ
    {
        public double X, Y, Z;
        public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; }
        public double DistanceTo(XYZ b) { return Math.Sqrt((X-b.X)*(X-b.X) + (Y-b.Y)*(Y-b.Y) + (Z-b.Z)*(Z-b.Z)); }
        public double DotProduct(XYZ b) { return X*b.X + Y*b.Y + Z*b.Z; }
    }
    public class Transform
    {
        public XYZ BasisX = new XYZ(1,0,0), BasisY = new XYZ(0,1,0), BasisZ = new XYZ(0,0,1), Origin = new XYZ(0,0,0);
        public Transform Inverse { get { return new Turned { Of = this }; } }
        public virtual XYZ OfPoint(XYZ p)
        {
            return new XYZ(Origin.X + BasisX.X*p.X + BasisY.X*p.Y + BasisZ.X*p.Z, Origin.Y + BasisX.Y*p.X + BasisY.Y*p.Y + BasisZ.Y*p.Z,
                Origin.Z + BasisX.Z*p.X + BasisY.Z*p.Y + BasisZ.Z*p.Z);
        }
    }
    public class Turned : Transform
    {
        public Transform Of;
        public override XYZ OfPoint(XYZ p)
        {
            var d = new XYZ(p.X - Of.Origin.X, p.Y - Of.Origin.Y, p.Z - Of.Origin.Z);
            return new XYZ(d.DotProduct(Of.BasisX), d.DotProduct(Of.BasisY), d.DotProduct(Of.BasisZ));
        }
    }
    public class BoundingBoxXYZ { public XYZ Min, Max; public Transform Transform = new Transform(); }
    public abstract class Curve
    {
        public XYZ A, B;
        public XYZ GetEndPoint(int which) { return which == 0 ? A : B; }
        public abstract Curve CreateReversed();
    }
    public class Line : Curve
    {
        public static Line CreateBound(XYZ a, XYZ b) { return new Line { A = a, B = b }; }
        public override Curve CreateReversed() { return CreateBound(B, A); }
    }
    public class CurveLoop { public List<Curve> Has; public static CurveLoop Create(IList<Curve> all) { return new CurveLoop { Has = all.ToList() }; } }
    public class Parameter { public bool IsReadOnly { get { return false; } } public bool Set(int value) { return true; } }
    public class Application { public double ShortCurveTolerance { get { return 0.8 / 304.8; } } }
    public class Document { public Application Application = new Application(); public View Changed; public void Regenerate() { } }
    public class Element { public ElementId Id = new ElementId(); public BoundingBoxXYZ Box; public BoundingBoxXYZ get_BoundingBox(View v) { return Box; } }
    public class Shape
    {
        public bool CanHaveShape = true, ShapeSet, Split;
        public int Sides;
        public bool IsCropRegionShapeValid(CurveLoop loop) { return true; }
        public void SetCropShape(CurveLoop loop) { ShapeSet = true; Split = false; Sides = loop.Has.Count; }
        public void RemoveCropRegionShape() { ShapeSet = false; Sides = 0; }
    }
    public class View : Element
    {
        public string Name = "Level 1"; public ViewType ViewType = ViewType.FloorPlan; public int Scale = 100;
        public bool IsTemplate, CanBePrinted = true, CropBoxActive, CropBoxVisible, Held;
        public Document Document;
        public Shape Crop = new Shape();
        public BoundingBoxXYZ Now;
        public Shape GetCropRegionShapeManager() { return Crop; }
        public Parameter get_Parameter(BuiltInParameter which) { return new Parameter(); }
        public BoundingBoxXYZ CropBox
        {
            get { return new BoundingBoxXYZ { Min = Now.Min, Max = Now.Max, Transform = Now.Transform }; }
            set { if (!Crop.ShapeSet && !Held) Now = new BoundingBoxXYZ { Min = value.Min, Max = value.Max, Transform = Now.Transform }; }
        }
    }
    public class ViewSheet : View { }
    public class SubTransaction : IDisposable
    {
        readonly View view; bool on, shown, shaped, split; int sides; BoundingBoxXYZ box;
        public SubTransaction(Document doc) { view = doc.Changed; }
        public void Start() { on = view.CropBoxActive; shown = view.CropBoxVisible; shaped = view.Crop.ShapeSet; split = view.Crop.Split; sides = view.Crop.Sides; box = view.Now; }
        public void Commit() { }
        public void RollBack() { view.CropBoxActive = on; view.CropBoxVisible = shown; view.Crop.ShapeSet = shaped; view.Crop.Split = split; view.Crop.Sides = sides; view.Now = box; }
        public void Dispose() { }
    }

    public static class Program
    {
        static Dictionary<string, object> Card(View view, IList<Element> elements, double marginMm, IList<Curve> boundary, IList<XYZ> corners, string joinToleranceMm)
        {
%(cs)s
            return new Dictionary<string, object> { { "applied", applied }, { "refused", refused }, { "viewRefused", viewRefused },
                { "worst", worstGap * 304.8 }, { "findings", %(findings)s } };
        }

        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    var doc = new Document();
                    var turn = one.GetProperty("turn").GetDouble() * Math.PI / 180;
                    var axes = new Transform { BasisX = new XYZ(Math.Cos(turn), Math.Sin(turn), 0), BasisY = new XYZ(-Math.Sin(turn), Math.Cos(turn), 0), Origin = new XYZ(100, 50, 0) };
                    if (one.GetProperty("section").GetBoolean())
                        axes = new Transform { BasisX = new XYZ(1, 0, 0), BasisY = new XYZ(0, 0, 1), BasisZ = new XYZ(0, -1, 0), Origin = new XYZ(100, 50, 0) };
                    var view = new View { Document = doc, Now = new BoundingBoxXYZ { Min = new XYZ(-1, -1, -7), Max = new XYZ(1, 1, 9), Transform = axes } };
                    doc.Changed = view;
                    view.Crop.ShapeSet = one.GetProperty("shaped").GetBoolean();
                    view.Crop.Split = one.GetProperty("split").GetBoolean();
                    view.Held = one.GetProperty("held").GetBoolean();
                    Func<JsonElement, XYZ> at = p => new XYZ(p[0].GetDouble() / 304.8, p[1].GetDouble() / 304.8, p[2].GetDouble() / 304.8);
                    var corners = one.GetProperty("corners").EnumerateArray().Select(at).ToList();
                    var lines = one.GetProperty("lines").EnumerateArray().Select(l => (Curve)Line.CreateBound(at(l[0]), at(l[1]))).ToList();
                    var said = Card(view, new List<Element>(), 0, lines, corners, "1");
                    Func<XYZ, double[]> mm = p => new[] { Math.Round(p.X * 304.8, 1), Math.Round(p.Y * 304.8, 1) };
                    said["shaped"] = view.Crop.ShapeSet; said["sides"] = view.Crop.Sides; said["on"] = view.CropBoxActive;
                    said["min"] = mm(view.Now.Min); said["max"] = mm(view.Now.Max); said["depth"] = new[] { view.Now.Min.Z, view.Now.Max.Z };
                    Console.WriteLine(JsonSerializer.Serialize(said));
                }
            return 0;
        }
    }
}
"""

ORIGIN = (100 * 304.8, 50 * 304.8)
SQUARE = [[59000, -2000, 0], [72000, -2000, 0], [72000, 7000, 0], [59000, 7000, 0]]


def placed(ring, degrees):
    """The ring turned about the view's own origin, as a turned view has it."""
    import math
    c, s = math.cos(math.radians(degrees)), math.sin(math.radians(degrees))
    return [[ORIGIN[0] + x * c - y * s, ORIGIN[1] + x * s + y * c, z] for x, y, z in ring]


def sides(ring):
    return [[ring[i], ring[(i + 1) % len(ring)]] for i in range(len(ring))]


GAP = sides(SQUARE)
GAP[1] = [[72000, -1999.5, 0], [72000, 7000, 0]]
CASES = {
    "four corners": {"corners": SQUARE},
    "the other way round": {"corners": SQUARE[::-1]},
    "points on a side": {"corners": SQUARE[:1] + [[65000, -2000, 0]] + SQUARE[1:] + [[59000, 1000, 0]]},
    "over an old shape": {"corners": SQUARE, "shaped": True},
    "a loop handed on": {"lines": [sides(SQUARE)[i] for i in (2, 0, 3, 1)]},
    "a turned view": {"corners": placed(SQUARE, 30), "turn": 30},
    "a section": {"corners": [[59000, 0, -2000], [72000, 0, -2000], [72000, 0, 7000], [59000, 0, 7000]], "section": True},
    "turned in the view": {"corners": placed(SQUARE, 5)},
    "an L": {"corners": [[0, 0, 0], [9000, 0, 0], [9000, 4000, 0], [4000, 4000, 0], [4000, 8000, 0], [0, 8000, 0]]},
    "a slanted side": {"corners": [[0, 0, 0], [9000, 0, 0], [9000, 4000, 0], [0, 4100, 0]]},
    "a split crop": {"corners": SQUARE, "split": True},
    "held": {"corners": SQUARE, "held": True},
    "a gap bridged": {"lines": GAP},
}


def run(tfm, work):
    with io.open(CARD, encoding="utf-8") as fh:
        code = fh.read()
    text = PROGRAM.replace("%(cs)s", code).replace(
        "%(findings)s", "findings" if "var findings " in code else "new List<string>()")
    with io.open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as fh:
        fh.write(text)
    with io.open(os.path.join(work, "HeronDelete.csproj"), "w", encoding="utf-8") as fh:
        fh.write(RUNNER.PROJECT % tfm)
    plain = {"corners": [], "lines": [], "turn": 0, "section": False, "shaped": False, "split": False, "held": False}
    with io.open(os.path.join(work, "cases.json"), "w", encoding="utf-8") as fh:
        json.dump([dict(plain, **case) for case in CASES.values()], fh)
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
    if ran.returncode != 0 or len(lines) != len(CASES):
        print("\n".join("    " + line for line in lines[-25:]))
        return None
    return dict(zip(CASES, (json.loads(line) for line in lines)))


def main():
    print("A square crop is a plain rectangle (rows 5b-2913, 5b-2545)")
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-crop-")
    try:
        said = run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(said is not None, "the card's C# builds and answers (%s)" % tfm):
        return 1

    away = (59000 - ORIGIN[0], -2000 - ORIGIN[1])
    for name in ("four corners", "the other way round", "points on a side", "over an old shape", "a loop handed on", "a turned view", "a section"):
        got = said[name]
        low = {"a turned view": (59000, -2000), "a section": (59000 - ORIGIN[0], -2000)}.get(name, away)
        near = all(abs(a - b) < 0.2 for a, b in zip(got["min"] + got["max"], (low[0], low[1], low[0] + 13000, low[1] + 9000)))
        check(got["applied"] and got["on"] and not got["shaped"] and near and got["depth"] == [-7, 9],
              "%s: the plain rectangle, no shape, the view's depth as it was - got shaped %s, %s to %s"
              % (name, got["shaped"], got["min"], got["max"]))
        check(any("plain rectangle, 13000 x 9000 mm" in line for line in got["findings"]) and got["refused"] == [],
              "%s: and the reply says so, with nothing refused - got %s, %s" % (name, got["findings"], got["refused"]))
    check(any("earlier shaped crop" in line for line in said["over an old shape"]["findings"]),
          "an earlier shape taken off is said")
    for name, count in (("turned in the view", 4), ("an L", 6), ("a slanted side", 4), ("a split crop", 4)):
        got = said[name]
        check(got["applied"] and got["shaped"] and got["sides"] == count and not any("plain rectangle" in line for line in got["findings"]),
              "%s: a shape, as before - got shaped %s with %s sides" % (name, got["shaped"], got["sides"]))
        check(any("SHAPED" in line for line in got["findings"]), "%s: and the reply says it is shaped" % name)
    got = said["held"]
    check(not got["applied"] and got["viewRefused"] and got["refused"] and not got["on"],
          "a view that keeps its own crop: refused, and left as it was - got applied %s, %s" % (got["applied"], got["refused"]))
    got = said["a gap bridged"]
    check(got["refused"] == [] and any("0.5 mm" in line and "bridged" in line for line in got["findings"]),
          "a gap bridged is told, and not as a refusal - got refused %s, findings %s" % (got["refused"], got["findings"]))
    check(all("bridged" not in " ".join(said[name]["findings"] + said[name]["refused"]) for name in CASES if name != "a gap bridged"),
          "and no gap, not a word of a repair")

    print()
    if RUNNER.FAILURES:
        print("FAILED  %d check(s)" % len(RUNNER.FAILURES))
        return 1
    print("PASS    a square outline is the view's plain crop rectangle")
    return 0


if __name__ == "__main__":
    sys.exit(main())
