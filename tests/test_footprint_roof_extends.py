#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A roof by footprint is extended with no sketch edit mode, its three lines set
together - the card's own C#, run against a stand-in model.

    python tests/test_footprint_roof_extends.py

WHY IT EXISTS - row 5b-1930. EXTEND_ROOF_TO_ROOF version 2 opened a sketch edit
mode, and Revit 2024 refuses one on a footprint roof (2026-12-28), so its
footprint half could never work. Moving the end line alone was refused at the
commit, "Base sketch for roof is invalid": its corners stood open.

HOW, AND WHAT IT CANNOT SAY
As tests/test_railing_all_or_nothing.py: the whole of fragment.cs is compiled
against a small stand-in, whose transactions and groups really put the lines
back, whose commit refuses an open loop, and whose edit mode is refused as
Revit 2024 refuses it. No vendor type is named. WHICH CALL REVIT ITSELF TAKES
is NEEDS REAL REVIT - Group OY. Exits 3 when .NET is absent or cannot build
here, which is NOT a pass.

A second folder of the same shape may be named, to see it fail on older code:
    python tests/test_footprint_roof_extends.py <folder>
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

BASE = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else RUNNER.ROOT
CARD = os.path.join(BASE, "brain", "fragments", "extend-roof-to-roof", "impl", "any", "fragment.cs")

STAND_INS = r"""
namespace HeronRoof.Stand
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
        public double DotProduct(XYZ o) { return X * o.X + Y * o.Y + Z * o.Z; }
        public XYZ Add(XYZ o) { return new XYZ(X + o.X, Y + o.Y, Z + o.Z); }
        public XYZ Multiply(double n) { return new XYZ(X * n, Y * n, Z * n); }
        public XYZ Negate() { return Multiply(-1); }
        public double GetLength() { return Math.Sqrt(DotProduct(this)); }
        public XYZ Normalize() { return Multiply(1 / GetLength()); }
        public double DistanceTo(XYZ o) { return (this - o).GetLength(); }
        public static XYZ operator +(XYZ a, XYZ b) { return a.Add(b); }
        public static XYZ operator -(XYZ a, XYZ b) { return a.Add(b.Negate()); }
    }

    public abstract class Curve { public abstract XYZ GetEndPoint(int i); }
    public class Line : Curve
    {
        private XYZ _a, _b;
        public static Line CreateBound(XYZ a, XYZ b) { return new Line { _a = a, _b = b }; }
        public override XYZ GetEndPoint(int i) { return i == 0 ? _a : _b; }
        public XYZ Direction { get { return (_b - _a).Normalize(); } }
        public XYZ Evaluate(double at, bool normalised) { return _a + (_b - _a).Multiply(at); }
    }

    public enum BuiltInParameter { EXTRUSION_START_PARAM, EXTRUSION_END_PARAM }
    public class Parameter
    {
        public double Held;
        public bool IsReadOnly { get { return false; } }
        public double AsDouble() { return Held; }
        public bool Set(double value) { Held = value; return true; }
    }
    public class Category { public string Name = ""; }
    public class Location { }
    public class LocationCurve : Location
    {
        public CurveElement Of;
        // A line joined to the one moved is dragged with it, as Revit's reference warns.
        public Curve Curve { get { return Of.GeometryCurve; } set { Of.Take(value, true, "location"); } }
    }
    public class Element
    {
        public Document Document;
        public ElementId Id;
        public string Name = "Generic";
        public Category Category = new Category();
        public ElementId GroupId = ElementId.InvalidElementId;
        public virtual Location Location { get { return new Location(); } }
        public virtual Parameter get_Parameter(BuiltInParameter which) { return null; }
        public virtual IEnumerable<XYZ> Points { get { return new XYZ[0]; } }
        public GeometryElement get_Geometry(Options options) { return new GeometryElement { new Solid { Of = Points.ToList() } }; }
        public Face GetGeometryObjectFromReference(Reference reference) { return new Face(); }
        public IList<ElementId> GetDependentElements(ElementClassFilter filter) { return new List<ElementId> { new ElementId(77) }; }
    }
    public class SketchPlane : Element { public Plane Plane; public Plane GetPlane() { return Plane; } }
    public class Plane { public XYZ Normal, Origin; }
    public class Sketch : Element { }
    public class CurveElement : Element
    {
        public Curve GeometryCurve;
        public SketchPlane SketchPlane;
        public override Location Location { get { return Document.Says("no location") ? null : new LocationCurve { Of = this }; } }
        public void SetGeometryCurve(Curve to, bool overrideJoins) { Take(to, !overrideJoins, "geometry"); }
        public void Take(Curve to, bool drags, string way)
        {
            if (Document.Open == null) throw new InvalidOperationException("Modification of the document is forbidden.");
            if (Document.Says(way + " throws")) throw new ArgumentException("The curve\r\nis not taken.");
            Document.Way = way;
            if (Document.Says("nothing moves by " + way)) return;
            var was = GeometryCurve;
            GeometryCurve = to;
            if (!drags) return;
            foreach (var other in Document.Model.Values.OfType<CurveElement>().Where(c => c != this))
                for (var i = 0; i < 2; i++)
                    for (var k = 0; k < 2; k++)
                        if (other.GeometryCurve.GetEndPoint(i).DistanceTo(was.GetEndPoint(k)) < 1e-6)
                            other.GeometryCurve = i == 0
                                ? Line.CreateBound(to.GetEndPoint(k), other.GeometryCurve.GetEndPoint(1))
                                : Line.CreateBound(other.GeometryCurve.GetEndPoint(0), to.GetEndPoint(k));
        }
    }
    public class ModelCurve : CurveElement { public bool Slopes; public double Angle = 0.577350; }
    public class ModelCurveArray : List<ModelCurve> { }
    public class ModelCurveArrArray : List<ModelCurveArray> { }

    public class RoofBase : Element { }
    public class FootPrintRoof : RoofBase
    {
        public ModelCurveArray Loop = new ModelCurveArray();
        public ModelCurveArrArray GetProfiles() { return new ModelCurveArrArray { Loop }; }
        public bool get_DefinesSlope(ModelCurve curve) { return curve.Slopes; }
        public double get_SlopeAngle(ModelCurve curve) { return curve.Angle; }
        public override IEnumerable<XYZ> Points
        {
            get { return Loop.SelectMany(c => new[] { c.GeometryCurve.GetEndPoint(0), c.GeometryCurve.GetEndPoint(1) })
                      .SelectMany(p => new[] { p, p + new XYZ(0, 0, 1) }); }
        }
    }
    public class ExtrusionRoof : RoofBase
    {
        public Parameter Start = new Parameter(), End = new Parameter();
        public ModelCurveArray Profile = new ModelCurveArray();
        public ModelCurveArray GetProfile() { return Profile; }
        public override Parameter get_Parameter(BuiltInParameter which) { return which == BuiltInParameter.EXTRUSION_START_PARAM ? Start : End; }
        public override IEnumerable<XYZ> Points
        {
            get
            {
                var from = Profile[0].SketchPlane.Plane.Origin;
                foreach (var x in new[] { 0.0, 12.0 })
                    foreach (var y in new[] { Start.Held, End.Held })
                        yield return new XYZ(from.X + x, from.Y + y, 0);
            }
        }
    }

    // ---- what the card reads the geometry with
    public enum ViewDetailLevel { Fine }
    public class Options { public ViewDetailLevel DetailLevel; }
    public class GeometryObject { }
    public class GeometryElement : List<GeometryObject> { }
    public class GeometryInstance : GeometryObject { public GeometryElement GetInstanceGeometry() { return null; } }
    public class Solid : GeometryObject
    {
        public List<XYZ> Of;
        public double Volume { get { return Of.Count; } }
        public IEnumerable<Edge> Edges { get { return Of.Select(p => new Edge { At = p }); } }
    }
    public class Edge { public XYZ At; public IList<XYZ> Tessellate() { return new List<XYZ> { At }; } }
    public class UV { }
    public class IntersectionResult { public UV UVPoint = new UV(); }
    public class Face : GeometryObject
    {
        public IntersectionResult Project(XYZ at) { return new IntersectionResult(); }
        public XYZ ComputeNormal(UV at) { return new XYZ(0, 0.5, 0.866); }
    }
    public class Reference { public ElementId ElementId; }
    public class ReferenceWithContext { public double Proximity; public ElementId Of; public Reference GetReference() { return new Reference { ElementId = Of }; } }
    public enum FindReferenceTarget { Face }
    public class View3D : Element { public bool IsTemplate; }
    // THE OTHER ROOF'S SLOPE stands at y = 0 and is met only by a ray going south to it.
    public class ReferenceIntersector
    {
        private readonly ElementId _of;
        public ReferenceIntersector(ElementId of, FindReferenceTarget target, View3D view) { _of = of; }
        public IList<ReferenceWithContext> Find(XYZ from, XYZ toward)
        {
            var hits = new List<ReferenceWithContext>();
            if (_of.ToString() == "1" && toward.Y < -0.99 && from.Y > 0) hits.Add(new ReferenceWithContext { Proximity = from.Y, Of = _of });
            return hits;
        }
    }

    // ---- transactions that really put it back
    public enum TransactionStatus { Uninitialized, Started, Committed, RolledBack }
    public interface IFailuresPreprocessor { }
    public class Failures : IFailuresPreprocessor
    {
        public List<string> Said = new List<string>();
        public override string ToString() { return Said.Count == 0 ? "" : "Revit would not let it through: \"" + string.Join("\", \"", Said.Distinct()) + "\"."; }
    }
    public class FailureHandlingOptions
    {
        public IFailuresPreprocessor By;
        public void SetFailuresPreprocessor(IFailuresPreprocessor by) { By = by; }
        public void SetClearAfterRollback(bool yes) { }
    }
    public class Transaction : IDisposable
    {
        private readonly Document _doc; private object _was; private TransactionStatus _is;
        private FailureHandlingOptions _options = new FailureHandlingOptions();
        public Transaction(Document doc, string name) { _doc = doc; }
        public void Start() { if (_doc.Open != null) throw new InvalidOperationException("nested"); _doc.Open = this; _was = _doc.Hold(); _is = TransactionStatus.Started; }
        public FailureHandlingOptions GetFailureHandlingOptions() { return _options; }
        public void SetFailureHandlingOptions(FailureHandlingOptions options) { _options = options; }
        public TransactionStatus GetStatus() { return _is; }
        public TransactionStatus RollBack() { _doc.Open = null; _doc.PutBack(_was); return _is = TransactionStatus.RolledBack; }
        public TransactionStatus Commit()
        {
            var why = _doc.Says(_doc.Way + " refused at commit") ? "Can't make the roof." : _doc.LoopStandsOpen() ? "Base sketch for roof is invalid" : null;
            if (why != null) { ((Failures)_options.By).Said.Add(why); return RollBack(); }
            if (_doc.Says("slope lost by " + _doc.Way)) foreach (var c in _doc.Model.Values.OfType<ModelCurve>()) c.Slopes = false;
            _doc.Open = null; _doc.Commits++;
            return _is = TransactionStatus.Committed;
        }
        public void Dispose() { if (_is == TransactionStatus.Started) RollBack(); }
    }
    public class TransactionGroup : IDisposable
    {
        private readonly Document _doc; private object _was; private TransactionStatus _is;
        public TransactionGroup(Document doc, string name) { _doc = doc; }
        public void Start() { if (_doc.Open != null) throw new InvalidOperationException("a transaction is open"); _was = _doc.Hold(); _is = TransactionStatus.Started; }
        public TransactionStatus GetStatus() { return _is; }
        public TransactionStatus RollBack() { _doc.PutBack(_was); return _is = TransactionStatus.RolledBack; }
        public TransactionStatus Assimilate() { return _is = TransactionStatus.Committed; }
        public void Dispose() { if (_is == TransactionStatus.Started) RollBack(); }
    }
    // AS REVIT 2024 ANSWERS for a footprint roof's sketch.
    public class SketchEditScope : IDisposable
    {
        public SketchEditScope(Document doc, string name) { }
        public bool IsPermitted { get { return true; } }
        public bool IsActive { get { return false; } }
        public bool IsSketchEditingSupported(ElementId id) { return false; }
        public void Start(ElementId id) { throw new ArgumentException("Sketch does not support editing."); }
        public void Commit(IFailuresPreprocessor by) { }
        public void Cancel() { }
        public void Dispose() { }
    }
    public class ElementClassFilter { public ElementClassFilter(Type type) { } }
    public static class ElementTransformUtils
    {
        public static void MoveElement(Document doc, ElementId id, XYZ by)
        {
            var line = (CurveElement)doc.GetElement(id);
            var c = line.GeometryCurve;
            line.Take(Line.CreateBound(c.GetEndPoint(0) + by, c.GetEndPoint(1) + by), false, "move");
        }
    }

    public class Application { public string VersionNumber = "2024"; }
    public class Document
    {
        public Dictionary<string, Element> Model = new Dictionary<string, Element>();
        public Application Application = new Application();
        public Transaction Open;
        public string Way = "", Does = "";
        public int Commits;
        public bool Says(string what) { return Does.Split(',').Contains(what); }
        public Element GetElement(ElementId id) { Element found; return Model.TryGetValue(id.ToString(), out found) ? found : null; }
        public void Regenerate() { }
        public T Add<T>(T one, long id) where T : Element { one.Document = this; one.Id = new ElementId(id); Model[id.ToString()] = one; return one; }
        public bool LoopStandsOpen()
        {
            var ends = Model.Values.OfType<FootPrintRoof>().SelectMany(r => r.Loop).SelectMany(c => new[] { c.GeometryCurve.GetEndPoint(0), c.GeometryCurve.GetEndPoint(1) }).ToList();
            return ends.Any(p => ends.Count(q => q.DistanceTo(p) < 1e-6) != 2);
        }
        public object Hold()
        {
            return Tuple.Create(Model.Values.OfType<ModelCurve>().Select(c => Tuple.Create(c, c.GeometryCurve, c.Slopes)).ToList(),
                Model.Values.OfType<ExtrusionRoof>().Select(r => Tuple.Create(r, r.Start.Held, r.End.Held)).ToList());
        }
        public void PutBack(object held)
        {
            var was = (Tuple<List<Tuple<ModelCurve, Curve, bool>>, List<Tuple<ExtrusionRoof, double, double>>>)held;
            foreach (var one in was.Item1) { one.Item1.GeometryCurve = one.Item2; one.Item1.Slopes = one.Item3; }
            foreach (var one in was.Item2) { one.Item1.Start.Held = one.Item2; one.Item1.End.Held = one.Item3; }
        }
        public string Said()
        {
            return string.Join("; ", Model.Values.OfType<ModelCurve>().Select(c => string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "{0}:{1:0},{2:0}>{3:0},{4:0}{5}", c.Id, c.GeometryCurve.GetEndPoint(0).X * 304.8, c.GeometryCurve.GetEndPoint(0).Y * 304.8,
                c.GeometryCurve.GetEndPoint(1).X * 304.8, c.GeometryCurve.GetEndPoint(1).Y * 304.8, c.Slopes ? " slopes" : ""))
                .Concat(Model.Values.OfType<ExtrusionRoof>().Select(r => string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "{0}:{1:0}..{2:0}", r.Id, r.Start.Held * 304.8, r.End.Held * 304.8))));
        }
    }
}
"""

HARNESS = r"""
namespace HeronRoof
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronRoof.Stand;

    public static class Program
    {
        private static object[] Run(Document doc, IFailuresPreprocessor editScopeFailures, View3D view3d, IList<Element> elements, double maxExtendMm, string extend)
        {
#line 1 "extend-roof-to-roof/fragment.cs"
%(card)s
#line default
            return new object[] { extended, extendedRoof == null ? "" : extendedRoof.ToString(), report ?? "", refused ?? "" };
        }

        private static Line Between(double ax, double ay, double bx, double by)
        {
            return Line.CreateBound(new XYZ(ax / 304.8, ay / 304.8, 0), new XYZ(bx / 304.8, by / 304.8, 0));
        }

        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    Func<string, string> text = key => { JsonElement held; return one.TryGetProperty(key, out held) ? held.GetString() : ""; };
                    var doc = new Document { Does = text("does") };
                    doc.Add(new Sketch(), 77);
                    var main = doc.Add(new RoofBase(), 1);
                    RoofBase wing;
                    if (text("wing") == "extrusion")
                    {
                        var made = doc.Add(new ExtrusionRoof(), 2);
                        made.Start.Held = 3000 / 304.8; made.End.Held = 9000 / 304.8;
                        var plane = new SketchPlane { Plane = new Plane { Normal = new XYZ(0, 1, 0), Origin = new XYZ(0, 0, 0) } };
                        made.Profile.Add(new ModelCurve { SketchPlane = plane, GeometryCurve = Between(0, 0, 4000, 0) });
                        wing = made;
                    }
                    else
                    {
                        // The south end, the east eave, the north end, the west eave - the west one drawn the other way round.
                        var made = doc.Add(new FootPrintRoof(), 2);
                        var hip = text("wing") == "hip";
                        made.Loop.Add(doc.Add(new ModelCurve { GeometryCurve = Between(0, 3000, 4000, 3000), Slopes = hip }, 11));
                        made.Loop.Add(doc.Add(new ModelCurve { GeometryCurve = Between(4000, 3000, 4000, 9000), Slopes = true }, 12));
                        made.Loop.Add(doc.Add(new ModelCurve { GeometryCurve = Between(4000, 9000, 0, 9000), Slopes = hip }, 13));
                        made.Loop.Add(doc.Add(new ModelCurve { GeometryCurve = Between(0, 3000, 0, 9000), Slopes = true }, 14));
                        wing = made;
                    }
                    doc.Application.VersionNumber = text("release").Length == 0 ? "2024" : text("release");
                    var before = doc.Said();
                    JsonElement most;
                    object[] said;
                    try
                    {
                        said = Run(doc, new Failures(), doc.Add(new View3D { Name = "{3D}" }, 9), new List<Element> { main, wing },
                            one.TryGetProperty("most", out most) ? most.GetDouble() : double.NaN, "");
                    }
                    catch (Exception failure) { said = new object[] { -1, "", "", "THREW " + failure.Message }; }
                    Console.WriteLine(JsonSerializer.Serialize(new { extended = said[0], roof = said[1], report = said[2], refused = said[3],
                        before = before, after = doc.Said(), open = doc.Open != null }));
                }
            return 0;
        }
    }
}
"""

MOVED = "11:0,0>4000,0; 12:4000,0>4000,9000 slopes; 13:4000,9000>0,9000; 14:0,0>0,9000 slopes"
BY_GEOMETRY = "each line's geometry curve"
BY_LOCATION = "each line's location curve"
BY_MOVE = "the end line moved, and the two beside it by their geometry curves"
OUT_OF_WAYS = "geometry throws,no location,move refused at commit"

# label: (case, the way that holds, words the report must hold)
EXTENDS = {
    "the three lines set together, the first way": (dict(most=10000), BY_GEOMETRY, []),
    "the same on Revit 2020, which has every call it uses": (dict(most=10000, release="2020"), BY_GEOMETRY, []),
    "the first way thrown at, the second holds": (dict(most=10000, does="geometry throws"), BY_LOCATION,
                                                  ["The curve is not taken"]),
    "the first way refused at the commit, the second holds": (dict(most=10000, does="geometry refused at commit"), BY_LOCATION,
                                                              ["would not keep the moved lines", "Can't make the roof."]),
    "the first way moves nothing, the second holds": (dict(most=10000, does="nothing moves by geometry"), BY_LOCATION,
                                                      ["the end moved 0 mm"]),
    "the first way costs a slope, the second holds": (dict(most=10000, does="slope lost by geometry"), BY_LOCATION,
                                                      ["footprint line 12 was slope 0.57735 and reads no slope"]),
}
# label: (case, words the refusal must hold)
REFUSES = {
    "no way is taken": (dict(most=10000, does=OUT_OF_WAYS), ["has to extend 3000 mm", BY_GEOMETRY, "The curve is not taken",
                                                             BY_LOCATION, "gives footprint line 11 no location curve", BY_MOVE,
                                                             "Nothing was changed", "Modify > Join/Unjoin Roof"]),
    "more than the limit": (dict(most=500), ["has to extend 3000 mm", "more than the 500 mm allowed. Nothing was changed"]),
    "no limit, measured only": (dict(), ["MEASURED, NOTHING CHANGED", "has to extend 3000 mm"]),
    "a hip has no gable end": (dict(wing="hip", most=10000), ["NOTHING MET", "lines that define no slope"]),
}
EXTRUSION = dict(wing="extrusion", most=10000)


def run(cases, tfm, work):
    with io.open(CARD, encoding="utf-8") as fh:
        card = fh.read()
    with io.open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as fh:
        fh.write(STAND_INS + HARNESS.replace("%(card)s", card))
    with io.open(os.path.join(work, "HeronDelete.csproj"), "w", encoding="utf-8") as fh:
        fh.write(RUNNER.PROJECT % tfm)
    with io.open(os.path.join(work, "cases.json"), "w", encoding="utf-8") as fh:
        json.dump(cases, fh)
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
    if ran.returncode != 0 or len(lines) != len(cases):
        print("\n".join("    " + line for line in lines[-25:]))
        return None
    return [json.loads(line) for line in lines]


def main():
    print("A roof by footprint is extended with its three lines set together (row 5b-1930)")
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    cases = [row[0] for row in EXTENDS.values()] + [row[0] for row in REFUSES.values()] + [EXTRUSION]
    work = tempfile.mkdtemp(prefix="heron-roof-")
    try:
        said = run(cases, tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(said is not None, "the card's C# builds and answers every case (%s)" % tfm):
        return 1
    for (label, (_, way, words)), answer in zip(EXTENDS.items(), said):
        check(answer["extended"] == 1 and answer["roof"] == "2" and answer["after"] == MOVED and not answer["open"],
              "%s: the end and the two lines beside it moved, every slope kept - %s %r" % (label, answer["after"], answer["refused"]))
        held = "every footprint line kept its slope (set by %s" % way
        check(held in answer["report"] and all(word in answer["report"] for word in words)
              and "its end moved 3000 mm" in answer["report"] and "\r" not in answer["report"],
              "%s: the answer says which way held, and why not the one before - %r" % (label, answer["report"]))
    for (label, (_, words)), answer in zip(REFUSES.items(), said[len(EXTENDS):]):
        check(answer["extended"] == 0 and answer["after"] == answer["before"] and not answer["open"],
              "%s: the model is as it was - %s" % (label, answer["after"]))
        check(all(word in answer["refused"] for word in words), "%s: said why - %r" % (label, answer["refused"]))
    extrusion = said[-1]
    check(extrusion["extended"] == 1 and extrusion["after"] == "2:0..9000"
          and "Extrusion Start is 0 mm (was 3000 mm), and its end moved 3000 mm" in extrusion["report"],
          "a roof by extrusion is extended as before - %r" % extrusion["report"])
    print()
    print("%d FAILED" % len(RUNNER.FAILURES) if RUNNER.FAILURES else "All passed.")
    return 1 if RUNNER.FAILURES else 0


if __name__ == "__main__":
    sys.exit(main())
