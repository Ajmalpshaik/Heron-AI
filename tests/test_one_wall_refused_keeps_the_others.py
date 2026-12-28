#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
SHAPE_WALL_TOPS_TO_ROOF: one wall Revit will not take does not cost the others.

The card's own C#, run against a stand-in model (row 5b-3090).

    python tests/test_one_wall_refused_keeps_the_others.py

WHY IT EXISTS. On Revit 2024 eight walls went in, Revit put up a warning box at one of
them, and all eight were lost. A rolled back transaction shows its errors to the user
unless it is told to clear them; a sketch edit scope is given a preprocessor and no such
option, so the only place left to say it is the application's failure event.

HOW, AND WHAT IT CANNOT SAY. As tests/support/cards_run.py. The stand-in's edit scope
rolls a refused sketch back and puts up a box when nobody cleared the error, as the
reference says Revit does. Whether Revit raises the event there is NEEDS REAL REVIT -
Group VY. Exits 3 when .NET is absent, which is NOT a pass.

    python tests/test_one_wall_refused_keeps_the_others.py <folder>    # an older tree
"""

import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "support"))
import cards_run as RUN                                            # noqa: E402

CARD = "shape-wall-tops-to-roof"

HARNESS = r"""
namespace HeronTops.Stand.Events
{
    using System;
    public class FailuresProcessingEventArgs : EventArgs
    {
        public FailuresAccessor Accessor; public FailureProcessingResult Result;
        public FailuresAccessor GetFailuresAccessor() { return Accessor; }
        public void SetProcessingResult(FailureProcessingResult result) { Result = result; }
    }
}
namespace HeronTops.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public class ElementId
    {
        public readonly long Value; public ElementId(long v) { Value = v; }
        public static readonly ElementId InvalidElementId = new ElementId(-1);
        public override bool Equals(object o) { return o is ElementId && ((ElementId)o).Value == Value; }
        public override int GetHashCode() { return Value.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return Equals(a, b); }
        public static bool operator !=(ElementId a, ElementId b) { return !Equals(a, b); }
        public override string ToString() { return Value.ToString(); }
    }
    public class XYZ
    {
        public readonly double X, Y, Z; public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; }
        public double DotProduct(XYZ o) { return X * o.X + Y * o.Y + Z * o.Z; }
        public XYZ Multiply(double n) { return new XYZ(X * n, Y * n, Z * n); }
        public double GetLength() { return Math.Sqrt(DotProduct(this)); }
        public double DistanceTo(XYZ o) { return (this - o).GetLength(); }
        public XYZ Normalize() { return Multiply(1 / GetLength()); }
        public static XYZ operator -(XYZ a, XYZ b) { return new XYZ(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
    }
    public abstract class Curve { public XYZ A, B; public XYZ GetEndPoint(int i) { return i == 0 ? A : B; } }
    public class Line : Curve
    {
        public static Line CreateBound(XYZ a, XYZ b)
        {
            if (a.DistanceTo(b) < 0.00256) throw new ArgumentException("Curve length is too small for Revit's tolerance.");
            return new Line { A = a, B = b };
        }
    }
    public class CurveArray : List<Curve> { }
    public class CurveArrArray : List<CurveArray> { }
    public class BoundingBoxXYZ { public XYZ Min, Max; }
    public class Plane { public XYZ Origin, Normal; }
    public class SketchPlane { public Plane P; public Plane GetPlane() { return P; } }
    public class Category { public string Name; }
    public class Element
    {
        public Document Doc; public ElementId Id; public string Name = "Generic"; public Category Category;
        public ElementId GroupId = ElementId.InvalidElementId; public bool IsValidObject { get { return true; } }
        public virtual BoundingBoxXYZ get_BoundingBox(object view) { return null; }
        public virtual GeometryElement get_Geometry(Options o) { return null; }
    }
    public class CurveElement : Element { public Curve GeometryCurve; }
    public class Sketch : Element
    {
        public SketchPlane SketchPlane; public CurveArrArray Profile = new CurveArrArray(); public List<ElementId> Lines = new List<ElementId>();
        public IList<ElementId> GetAllElements() { return Lines.ToList(); }
    }
    public class Location { }
    public class ElementArray : List<Element> { }
    public class LocationCurve : Location
    {
        public Curve Curve; public Wall Of;
        // A corner at each end when Revit will not let go of it.
        public ElementArray get_ElementsAtJoin(int end)
        {
            var met = new ElementArray { Of }; if (Of.Trouble != "joined") return met;
            met.Add(new Wall { Id = new ElementId(901 + end), Name = end == 0 ? "West" : "East" }); return met;
        }
    }
    public enum ShellLayerType { Exterior, Interior }
    public class Reference { }
    public class PlanarFace { public XYZ Origin; }
    public static class HostObjectUtils { public static IList<Reference> GetSideFaces(Wall w, ShellLayerType s) { return new List<Reference>(); } }
    public class Wall : Element
    {
        public double From, To, Top = 9; public string Trouble = "";
        public double Width { get { return 0.65; } }
        public ElementId SketchId = ElementId.InvalidElementId;
        public Location Location { get { return new LocationCurve { Of = this, Curve = Line.CreateBound(new XYZ(From, 0, 0), new XYZ(To, 0, 0)) }; } }
        public bool CanHaveProfileSketch() { return true; }
        public object GetGeometryObjectFromReference(Reference r) { return null; }
        public override BoundingBoxXYZ get_BoundingBox(object view) { return new BoundingBoxXYZ { Min = new XYZ(From, -0.3, 0), Max = new XYZ(To, 0.3, Top) }; }
        public void CreateProfileSketch()
        {
            Doc.Stale = Trouble == "model";
            var s = new Sketch { SketchPlane = new SketchPlane { P = new Plane { Origin = new XYZ(0, 0, 0), Normal = new XYZ(0, 1, 0) } } };
            Doc.Add(s); SketchId = s.Id;
            var p = new[] { new XYZ(From, 0, 0), new XYZ(To, 0, 0), new XYZ(To, 0, Top), new XYZ(From, 0, Top) };
            for (var i = 0; i < 4; i++) s.Lines.Add(Doc.Add(new CurveElement { GeometryCurve = Line.CreateBound(p[i], p[(i + 1) % 4]) }).Id);
            s.Profile = Doc.Loop(s);
        }
        public void RemoveProfileSketch() { SketchId = ElementId.InvalidElementId; }
    }
    public abstract class GeometryObject { }
    public class GeometryElement : List<GeometryObject> { }
    public class GeometryInstance : GeometryObject { public GeometryElement GetInstanceGeometry() { return new GeometryElement(); } }
    public class Options { public ViewDetailLevel DetailLevel; }
    public enum ViewDetailLevel { Fine }
    public class SolidCurveIntersectionOptions { }
    public class SolidCurveIntersection
    {
        public List<Curve> Pieces = new List<Curve>();
        public int SegmentCount { get { return Pieces.Count; } } public Curve GetCurveSegment(int i) { return Pieces[i]; }
    }
    public class RoofBase : Element
    {
        public double From, To, Low, Slope;
        public double Under(double x) { return Low + Slope * (x - From); }
        public override BoundingBoxXYZ get_BoundingBox(object view)
        {
            return new BoundingBoxXYZ { Min = new XYZ(From, -10, Math.Min(Low, Under(To))), Max = new XYZ(To, 10, Math.Max(Low, Under(To)) + 1) };
        }
        public override GeometryElement get_Geometry(Options o) { return new GeometryElement { new Solid { Roof = this } }; }
    }
    public class Solid : GeometryObject
    {
        public RoofBase Roof; public double Volume { get { return 1; } }
        public SolidCurveIntersection IntersectWithCurve(Curve c, SolidCurveIntersectionOptions o)
        {
            var cut = new SolidCurveIntersection(); var x = c.A.X; var z = Roof.Under(x);
            if (x >= Roof.From && x <= Roof.To && z > c.A.Z) cut.Pieces.Add(Line.CreateBound(new XYZ(x, c.A.Y, z), new XYZ(x, c.A.Y, z + 0.5)));
            return cut;
        }
    }
    public enum BuiltInCategory { OST_Roofs }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private readonly List<Element> _all; public FilteredElementCollector(Document d) { _all = d.All.Values.OfType<RoofBase>().Cast<Element>().ToList(); }
        public FilteredElementCollector OfCategory(BuiltInCategory c) { return this; }
        public FilteredElementCollector WhereElementIsNotElementType() { return this; }
        public IEnumerator<Element> GetEnumerator() { return _all.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
    public enum FailureSeverity { None, Warning, Error }
    public enum FailureProcessingResult { Continue, ProceedWithCommit, ProceedWithRollBack }
    public class FailureMessageAccessor
    {
        public string Text; public FailureSeverity Severity;
        public string GetDescriptionText() { return Text; } public FailureSeverity GetSeverity() { return Severity; }
    }
    public class FailureHandlingOptions
    {
        public bool Clear; public void SetFailuresPreprocessor(IFailuresPreprocessor p) { } public void SetClearAfterRollback(bool on) { Clear = on; }
    }
    public class FailuresAccessor
    {
        public List<FailureMessageAccessor> Messages = new List<FailureMessageAccessor>(); public FailureHandlingOptions Options = new FailureHandlingOptions();
        public IList<FailureMessageAccessor> GetFailureMessages() { return Messages.ToList(); }
        public void DeleteWarning(FailureMessageAccessor m) { Messages.Remove(m); }
        public FailureHandlingOptions GetFailureHandlingOptions() { return Options; } public void SetFailureHandlingOptions(FailureHandlingOptions o) { Options = o; }
    }
    public interface IFailuresPreprocessor { }
    public class Discipline : IFailuresPreprocessor { }      // the add-in's: an error is answered with a rollback, nothing more
    public class Application
    {
        public string VersionNumber { get { return "2024"; } }
        public event EventHandler<Events.FailuresProcessingEventArgs> FailuresProcessing;
        public int Listeners { get { return FailuresProcessing == null ? 0 : FailuresProcessing.GetInvocationList().Length; } }
        public void Raise(FailuresAccessor a) { if (FailuresProcessing != null) FailuresProcessing(this, new Events.FailuresProcessingEventArgs { Accessor = a }); }
    }
    public class Creator { public Document Doc; public void NewModelCurve(Curve c, SketchPlane p) { Doc.Open.Lines.Add(Doc.Add(new CurveElement { GeometryCurve = c }).Id); } }
    public class Document
    {
        public SortedDictionary<long, Element> All = new SortedDictionary<long, Element>(); public Application Application = new Application();
        public Sketch Open; public int Boxes; public bool Stale; private long _next = 1; public Creator Create { get { return new Creator { Doc = this }; } }
        public Element Add(Element e) { e.Doc = this; e.Id = new ElementId(_next); All[_next++] = e; return e; }
        public Element GetElement(ElementId id) { Element e; return All.TryGetValue(id.Value, out e) ? e : null; }
        public void Delete(ICollection<ElementId> ids) { foreach (var id in ids) { All.Remove(id.Value); Open.Lines.Remove(id); } }
        public void Regenerate() { if (Stale) throw new InvalidOperationException("the model could not be regenerated"); }
        public CurveArrArray Loop(Sketch s) { var one = new CurveArray(); foreach (var id in s.Lines) one.Add(((CurveElement)GetElement(id)).GeometryCurve); return new CurveArrArray { one }; }
    }
    public enum TransactionStatus { Committed, RolledBack }
    public class Transaction : IDisposable
    {
        public Transaction(Document d, string name) { }
        public void Start() { } public void RollBack() { } public void Dispose() { } public TransactionStatus Commit() { return TransactionStatus.Committed; }
        public FailureHandlingOptions GetFailureHandlingOptions() { return new FailureHandlingOptions(); } public void SetFailureHandlingOptions(FailureHandlingOptions o) { }
    }
    public class SketchEditScope : IDisposable
    {
        private readonly Document _d; private List<ElementId> _was; public bool IsActive { get; private set; }
        public SketchEditScope(Document d, string name) { _d = d; } public bool IsPermitted { get { return true; } }
        public void Start(ElementId id) { _d.Open = (Sketch)_d.GetElement(id); _was = _d.Open.Lines.ToList(); IsActive = true; }
        public void Cancel() { IsActive = false; } public void Dispose() { }
        public void Commit(IFailuresPreprocessor p)
        {
            IsActive = false; var wall = _d.All.Values.OfType<Wall>().First(w => w.SketchId == _d.Open.Id); var said = new FailuresAccessor();
            if (wall.Trouble == "refused") said.Messages.Add(new FailureMessageAccessor { Text = "The wall could not be cut.", Severity = FailureSeverity.Error });
            if (wall.Trouble == "joined") said.Messages.Add(new FailureMessageAccessor { Text = "Can't keep elements joined.", Severity = FailureSeverity.Error });
            if (wall.Trouble == "warned") said.Messages.Add(new FailureMessageAccessor { Text = "Walls overlap.", Severity = FailureSeverity.Warning });
            if (said.Messages.Count > 0) _d.Application.Raise(said);
            if (wall.Trouble == "refused" || wall.Trouble == "joined") { if (!said.Options.Clear) _d.Boxes++; return; }     // rolled back: the profile stays the rectangle
            _d.Open.Profile = _d.Loop(_d.Open);
        }
    }
}
namespace HeronTops
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using HeronTops.Stand;

    public static class Program
    {
        private static object Card(Document doc, IFailuresPreprocessor editScopeFailures, IList<Element> elements)
        {
#line 1 "shape-wall-tops-to-roof/fragment.cs"
%(tops)s
#line default
            return %(tops.said)s;
        }
        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(System.IO.File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    var doc = new Document();
                    if (one.EnumerateArray().Any(t => t.GetString() == "gable"))
                    {
                        // Two slopes that meet at 12.5, midway between two of the card's stations.
                        doc.Add(new RoofBase { From = -1, To = 12.5, Low = 10, Slope = 0.6 });
                        doc.Add(new RoofBase { From = 12.5, To = 31, Low = 18.1, Slope = -0.6 });
                    }
                    else
                    {
                        // The main roof slopes up along the walls; the wing's starts lower over their far end.
                        doc.Add(new RoofBase { From = -1, To = 31, Low = 10, Slope = 0.2 });
                        doc.Add(new RoofBase { From = 20, To = 31, Low = 9, Slope = 0 });
                    }
                    var walls = one.EnumerateArray().Select(t => doc.Add(new Wall { From = 0, To = 25, Trouble = t.GetString() })).ToList();
                    object said; var threw = "";
                    try { said = Card(doc, new Discipline(), walls); } catch (Exception e) { said = null; threw = e.Message; }
                    Console.WriteLine(JsonSerializer.Serialize(new
                    {
                        said, threw, boxes = doc.Boxes, listeners = doc.Application.Listeners, walls = walls.Select(w => w.Id.ToString()),
                        profiles = walls.Cast<Wall>().Count(w => w.SketchId != ElementId.InvalidElementId),
                    }));
                }
            return 0;
        }
    }
}
"""

CASES = [["", "refused", "", "warned"], ["", "model", ""], ["", "joined"], ["joined"], ["gable"]]


def body(bench):
    answers = bench.run(HARNESS, {"tops": CARD}, CASES)
    if answers is None:
        return RUN.check(False, "the card's C# builds and runs against the stand-in")
    four, stale, corner, alone, gable = answers
    said = four["said"]
    print("\nfour walls, one of which Revit will not take")
    RUN.check(four["boxes"] == 0, "no warning box is left for Revit to put up", four["boxes"])
    RUN.check(said["shaped"] == 3 and len(said["shapedIds"]) == 3, "the other three are shaped and kept", said["shaped"])
    RUN.check("Wall %s" % four["walls"][1] in said["refused"] and "The wall could not be cut" in said["refused"],
              "the one is named, with Revit's own words", said["refused"])
    RUN.check(four["profiles"] == 3, "and has no profile sketch left on it", four["profiles"])
    RUN.check("Walls overlap" in said["report"], "what Revit only warned of is in the answer", said["report"])
    RUN.check(four["listeners"] == 0, "nothing listens to Revit afterwards", four["listeners"])
    RUN.check(bench.word(CARD, said) == RUN.KEPT, "and the call reads KEPT", bench.word(CARD, said))
    print("\na model Revit cannot work out again")
    RUN.check("could not work the model out again" in stale["threw"], "stops the whole call", stale["threw"] or stale["said"])
    print("\na wall whose corners hold it")
    text = corner["said"]["refused"]
    RUN.check(corner["said"]["shaped"] == 1 and "Can't keep elements joined" in text, "the other wall is shaped, this one is told", text)
    RUN.check("at its start to Wall 901 'West', and at its end to Wall 902 'East'" in text, "the wall at each end is named", text)
    RUN.check("DISALLOW_JOIN on wall %s alone, whichEnd=both, allowJoin=false" % corner["walls"][1] in text
              and "stays open afterwards" in text, "and the call that lets it be shaped, with what it leaves", text)
    RUN.check("DISALLOW_JOIN" not in said["refused"], "a refusal that is not about a join has no such advice", said["refused"])
    RUN.check(alone["threw"].startswith("Not one wall was shaped") and "DISALLOW_JOIN" in alone["threw"],
              "with no wall shaped the whole call is thrown, so nothing of it is kept", alone["threw"] or alone["said"])
    print("\na ridge midway between two stations")
    RUN.check("through 3 point(s)" in gable["said"]["report"] and "3810 mm along at 5517 mm" in gable["said"]["report"],
              "one point, at the ridge's own height", gable["said"]["report"])


if __name__ == "__main__":
    sys.exit(RUN.suite(__doc__.strip().splitlines()[0], body))
