#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Six cards run whole on a stand-in model: a rebar coupler goes on the PLACE that
was asked and is named, walls by face are not made a second time, a keynote file
that gives nothing puts the old one back, a change that did nothing for a
reason says so in `refused`, and an underlay that is there already is no change.

    python tests/test_placed_once.py            this tree's cards
    python tests/test_placed_once.py FOLDER     another tree's

WHY THIS EXISTS
---------------
Rows 5b-2740 to 5b-2745, Revit 2024, 2026-12-28. PLACE_REBAR_COUPLERS asked for
a bar's end made the coupler, said it did not read back, and asked again put one
on the OTHER end: Revit had turned the bar's end numbers round.
CREATE_WALLS_BY_FACE run twice left two walls on every face. LOAD_KEYNOTE_FILE
took a file whose lines end in LF only, answered "loaded", and the model's
keynotes were gone.

HOW, AND WHAT IT CANNOT SAY
---------------------------
As tests/test_moved_means_moved.py: each card's own C# is compiled against a
small stand-in whose SubTransaction really puts the model back. It is no
Revit: what a real bar, wall by face and keynote table do is NEEDS-CHECKING Group
VH, which says what ran.
Exits 3 when .NET is absent or cannot build here, which is NOT a pass.
"""

import importlib.util
import io
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
SPEC = importlib.util.spec_from_file_location("delete_reply", os.path.join(HERE, "test_delete_reply.py"))
RUNNER = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(RUNNER)
check = RUNNER.check

ROOT = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else RUNNER.ROOT


def raw(card):
    with io.open(os.path.join(ROOT, "brain", "fragments", card, "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
        return handle.read()


def no_of(card):
    """The card's own no, or empty text where a version has none."""
    return "refused" if re.search(r"^(var|string) refused = ", raw(card), re.M) else '""'


STAND_INS = r"""
namespace HeronOnce.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;

    public enum BuiltInCategory { OST_Coupler = -10, OST_Mass = -11, OST_Walls = -12, OST_Rebar = -13 }
    public enum BuiltInParameter { COUPLER_MAIN_BAR_SIZE, COUPLER_COUPLED_BAR_SIZE, RELATED_TO_MASS, HOST_AREA_COMPUTED }

    public class ElementId
    {
        public static readonly ElementId InvalidElementId = new ElementId(-1);
        private readonly long _value;
        public ElementId(long value) { _value = value; }
        public ElementId(BuiltInCategory value) { _value = (long)value; }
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
        public double GetLength() { return Math.Sqrt(X * X + Y * Y + Z * Z); }
        public double DotProduct(XYZ o) { return X * o.X + Y * o.Y + Z * o.Z; }
        public double DistanceTo(XYZ o) { return (this - o).GetLength(); }
        public XYZ Normalize() { return this * (1 / GetLength()); }
        public XYZ CrossProduct(XYZ o) { return new XYZ(Y * o.Z - Z * o.Y, Z * o.X - X * o.Z, X * o.Y - Y * o.X); }
        public static XYZ operator +(XYZ a, XYZ b) { return new XYZ(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static XYZ operator -(XYZ a, XYZ b) { return new XYZ(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static XYZ operator *(XYZ a, double by) { return new XYZ(a.X * by, a.Y * by, a.Z * by); }
    }
    public class UV
    {
        public readonly double U, V;
        public UV(double u, double v) { U = u; V = v; }
        public static UV operator +(UV a, UV b) { return new UV(a.U + b.U, a.V + b.V); }
        public static UV operator /(UV a, double by) { return new UV(a.U / by, a.V / by); }
    }
    public class Transform { public XYZ OfVector(XYZ v) { return v; } public XYZ OfPoint(XYZ p) { return p; } }
    public class BoundingBoxXYZ { public XYZ Min, Max; }
    public class BoundingBoxUV { public UV Min, Max; }
    public class Category { public string Name; public ElementId Id; }
    public class Parameter
    {
        public string Text; public double Number;
        public string AsValueString() { return Text; } public string AsString() { return Text; }
        public int AsInteger() { return (int)Number; } public double AsDouble() { return Number; }
    }

    // ---- shapes: flat rectangles only ----
    public class Reference { public Face Of; }
    public class IntersectionResult { public double Distance; }
    public class GeometryObject { }
    public class GeometryElement : IEnumerable<GeometryObject>
    {
        public List<GeometryObject> All = new List<GeometryObject>();
        public IEnumerator<GeometryObject> GetEnumerator() { return All.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
    public class GeometryInstance : GeometryObject { public Transform Transform; public GeometryElement GetSymbolGeometry() { return null; } }
    public class Face
    {
        public XYZ At, Along, Up; public Reference Reference;
        public XYZ Out { get { return Along.CrossProduct(Up).Normalize(); } }
        public double Area { get { return Along.GetLength() * Up.GetLength(); } }
        public BoundingBoxUV GetBoundingBox() { return new BoundingBoxUV { Min = new UV(0, 0), Max = new UV(1, 1) }; }
        public bool IsInside(UV p) { return p.U >= 0 && p.U <= 1 && p.V >= 0 && p.V <= 1; }
        public XYZ Evaluate(UV p) { return At + Along * p.U + Up * p.V; }
        public XYZ ComputeNormal(UV p) { return Out; }
        public IntersectionResult Project(XYZ p)
        {
            var from = p - At;
            double u = from.DotProduct(Along) / Along.DotProduct(Along), v = from.DotProduct(Up) / Up.DotProduct(Up);
            if (u < -1e-9 || u > 1 + 1e-9 || v < -1e-9 || v > 1 + 1e-9) return null;
            return new IntersectionResult { Distance = Math.Abs(from.DotProduct(Out)) };
        }
    }
    public class PlanarFace : Face { public XYZ FaceNormal { get { return Out; } } }
    public class Solid : GeometryObject
    {
        public double Volume = 1; public List<Face> Faces = new List<Face>();
        // A box from a corner, faces looking outward.
        public static Solid Box(XYZ at, XYZ x, XYZ y, XYZ z)
        {
            var solid = new Solid();
            Action<XYZ, XYZ, XYZ> face = (a, u, v) => { var one = new PlanarFace { At = a, Along = u, Up = v }; one.Reference = new Reference { Of = one }; solid.Faces.Add(one); };
            face(at, x, z); face(at + x, y, z); face(at + x + y, x * -1, z); face(at + y, y * -1, z);
            face(at + z, x, y); face(at + y, x, y * -1);
            return solid;
        }
    }
    public enum ViewDetailLevel { Fine }
    public class Options { public bool ComputeReferences; public ViewDetailLevel DetailLevel; }

    // ---- elements ----
    public class Element
    {
        public Document Doc; public ElementId Id = ElementId.InvalidElementId; public string Name = ""; public Category Category; public Solid Shape;
        public ElementId TypeId = ElementId.InvalidElementId;
        public ElementId GetTypeId() { return TypeId; }
        public virtual object State { get { return null; } set { } }
        public virtual Parameter get_Parameter(BuiltInParameter which) { return null; }
        public GeometryElement get_Geometry(Options options) { return new GeometryElement { All = new List<GeometryObject> { Shape } }; }
        public BoundingBoxXYZ get_BoundingBox(object view)
        {
            if (Shape == null) return null;
            var all = Shape.Faces.SelectMany(f => new[] { f.At, f.At + f.Along, f.At + f.Up, f.At + f.Along + f.Up }).ToList();
            return new BoundingBoxXYZ { Min = new XYZ(all.Min(p => p.X), all.Min(p => p.Y), all.Min(p => p.Z)), Max = new XYZ(all.Max(p => p.X), all.Max(p => p.Y), all.Max(p => p.Z)) };
        }
    }
    public class ElementType : Element { public string FamilyName = ""; }
    public class FloorType : ElementType { }
    public class RoofType : ElementType { }
    public class CurtainSystemType : ElementType { }
    public class WallType : ElementType { public double Width = 200 / 304.8; public string Kind = "Basic"; }
    public class FamilyInstance : Element { }
    public class IndependentTag : Element { }
    public class SpatialElementTag : Element { }
    public class Family : Element { public Category FamilyCategory; public List<ElementId> Types = new List<ElementId>(); public ICollection<ElementId> GetFamilySymbolIds() { return Types; } }
    public class FamilySymbol : ElementType
    {
        public bool IsActive = true; public string Bar;
        public void Activate() { IsActive = true; }
        public override Parameter get_Parameter(BuiltInParameter which) { return new Parameter { Text = Bar }; }
    }

    public class FilteredElementCollector : IEnumerable<Element>
    {
        private IEnumerable<Element> _all;
        public FilteredElementCollector(Document doc) { _all = doc.Model.ToList(); }
        public FilteredElementCollector OfClass(Type type) { _all = _all.Where(e => type.IsInstanceOfType(e)).ToList(); return this; }
        public FilteredElementCollector OfCategory(BuiltInCategory which) { var id = new ElementId(which); _all = _all.Where(e => e.Category != null && e.Category.Id == id).ToList(); return this; }
        public FilteredElementCollector WhereElementIsElementType() { _all = _all.Where(e => e is ElementType).ToList(); return this; }
        public FilteredElementCollector WhereElementIsNotElementType() { _all = _all.Where(e => !(e is ElementType)).ToList(); return this; }
        public IEnumerator<Element> GetEnumerator() { return _all.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
    public class Document
    {
        public List<Element> Model = new List<Element>(); public string PathName = "C:\\Models\\Tower.rvt"; long _next = 100;
        public T Add<T>(T one) where T : Element { one.Doc = this; if (one.Id == ElementId.InvalidElementId) one.Id = new ElementId(_next++); Model.Add(one); return one; }
        public Element GetElement(ElementId id) { return Model.FirstOrDefault(e => e.Id == id); }
        public void Regenerate() { }
        public void Delete(ElementId id) { Model.Remove(GetElement(id)); }
    }
    public class SubTransaction : IDisposable
    {
        readonly Document _doc; bool _open, _ended; List<Element> _all; List<object> _was;
        public SubTransaction(Document doc) { _doc = doc; }
        public bool HasStarted() { return _open; } public bool HasEnded() { return _ended; }
        public void Start() { _open = true; _all = _doc.Model.ToList(); _was = _all.Select(e => e.State).ToList(); }
        public void Commit() { Done(); }
        public void RollBack() { Done(); _doc.Model = _all; for (var n = 0; n < _all.Count; n++) _all[n].State = _was[n]; }
        void Done() { if (!_open || _ended) throw new InvalidOperationException("not open"); _ended = true; }
        public void Dispose() { }
    }

    // ---- rebar ----
    public class Curve { public XYZ A, B; public XYZ GetEndPoint(int which) { return which == 0 ? A : B; } }
    public enum MultiplanarOption { IncludeOnlyPlanarCurves }
    public class ReinforcementSettings { public bool RebarShapeDefinesEndTreatments; public static ReinforcementSettings GetReinforcementSettings(Document doc) { return new ReinforcementSettings(); } }
    public enum RebarCouplerError
    {
        ValidationSuccessfuly, IncorrectInputData, DifferentLayout, BarsNotTouching, IncorrectEndTreatmentHook, IncorrectEndTreatmentCoupler, InvalidDiameter,
        InconsistentShape, CurvesOtherThanLine, BarSegmentSmallerThanEngagement, VaryingDistanceBetweenDistributionsBars, BarSegementsAreNotParallel, BarSegmentsAreNotOnSameLine
    }
    // Turns is what taking a coupler on its second end does to a bar, as seen on
    // Revit 2024: "numbers" - the two end numbers change over; "all" - the centre
    // line with them; "no" - neither.
    public class Rebar : Element
    {
        public XYZ A, B; public string Bar = "16M", Turns = "numbers"; public int NumberOfBarPositions = 3;
        public bool NumbersOver, LineOver; public ElementId[] On = { ElementId.InvalidElementId, ElementId.InvalidElementId };
        public bool DoesBarExistAtPosition(int which) { return true; }
        public IList<Curve> GetCenterlineCurves(bool a, bool b, bool c, MultiplanarOption d, int e) { return new List<Curve> { LineOver ? new Curve { A = B, B = A } : new Curve { A = A, B = B } }; }
        public int PlaceOf(int number) { return NumbersOver ? 1 - number : number; }
        public ElementId GetCouplerId(int number) { return On[PlaceOf(number)]; }
        public override object State
        {
            get { return Tuple.Create(NumbersOver, LineOver, On[0], On[1]); }
            set { var was = (Tuple<bool, bool, ElementId, ElementId>)value; NumbersOver = was.Item1; LineOver = was.Item2; On = new[] { was.Item3, was.Item4 }; }
        }
    }
    public class RebarReinforcementData { public ElementId Bar; public int End; public static RebarReinforcementData Create(ElementId id, int end) { return new RebarReinforcementData { Bar = id, End = end }; } }
    public class RebarCoupler : Element
    {
        public List<XYZ> Places = new List<XYZ>();
        public IList<XYZ> GetPointsForPlacement() { return Places; }
        public int GetCouplerQuantity() { return Places.Count; }
        public static RebarCoupler Create(Document doc, ElementId type, RebarReinforcementData first, RebarReinforcementData second, out RebarCouplerError error)
        {
            error = RebarCouplerError.ValidationSuccessfuly;
            var symbol = (FamilySymbol)doc.GetElement(type);
            var ends = new[] { first, second }.Where(d => d != null).Select(d => Tuple.Create((Rebar)doc.GetElement(d.Bar), d.End)).ToList();
            foreach (var end in ends)
            {
                if (end.Item1.Bar != symbol.Bar) error = RebarCouplerError.InvalidDiameter;
                else if (end.Item1.GetCouplerId(end.Item2) != ElementId.InvalidElementId) error = RebarCouplerError.IncorrectEndTreatmentCoupler;
            }
            if (error != RebarCouplerError.ValidationSuccessfuly) return null;
            var made = doc.Add(new RebarCoupler());
            foreach (var end in ends)
            {
                var bar = end.Item1; var place = bar.PlaceOf(end.Item2);
                var inward = (place == 0 ? bar.B - bar.A : bar.A - bar.B).Normalize() * (22 / 304.8);
                for (var n = 0; n < bar.NumberOfBarPositions; n++) made.Places.Add((place == 0 ? bar.A : bar.B) + inward + new XYZ(0, n * 200 / 304.8, 0));
                bar.On[place] = made.Id;
                if (end.Item2 == 1 && bar.Turns != "no") { bar.NumbersOver = !bar.NumbersOver; if (bar.Turns == "all") bar.LineOver = !bar.LineOver; }
            }
            return made;
        }
    }

    // ---- walls by face ----
    public enum WallLocationLine { WallCenterline, CoreCenterline, FinishFaceExterior, FinishFaceInterior, CoreExterior, CoreInterior }
    public class Wall : Element
    {
        public int ByFace;
        public override Parameter get_Parameter(BuiltInParameter which) { return new Parameter { Number = which == BuiltInParameter.RELATED_TO_MASS ? ByFace : 1 }; }
        // `outBy` is how far the wall's outside skin stands out of the face.
        public static T On<T>(Document doc, T wall, WallType type, Face face, double outBy) where T : Wall
        {
            wall.TypeId = type.Id; wall.Category = new Category { Name = "Walls", Id = new ElementId(BuiltInCategory.OST_Walls) };
            wall.Shape = Solid.Box(face.At + face.Out * outBy, face.Along, face.Out * -type.Width, face.Up);
            return doc.Add(wall);
        }
    }
    public class FaceWall : Wall
    {
        public static bool IsWallTypeValidForFaceWall(Document doc, ElementId id) { return true; }
        public static bool IsValidFaceReferenceForFaceWall(Document doc, Reference face) { return true; }
        public static FaceWall Create(Document doc, ElementId type, WallLocationLine line, Reference face)
        {
            var own = (WallType)doc.GetElement(type);
            return On(doc, new FaceWall { ByFace = 1 }, own, face.Of, line == WallLocationLine.WallCenterline ? own.Width / 2 : 0);
        }
    }

    // As on Revit 2024: none of the walls just made is in it.
    public static class MassInstanceUtils { public static ICollection<ElementId> GetJoinedElementIds(Document doc, ElementId mass) { return new List<ElementId>(); } }

    // ---- keynotes ----
    public class ModelPath { public string Path; }
    public static class ModelPathUtils
    {
        public static string ConvertModelPathToUserVisiblePath(ModelPath path) { return path.Path; }
        public static ModelPath ConvertUserVisiblePathToModelPath(string path) { return new ModelPath { Path = path }; }
    }
    public enum PathType { Absolute, Relative, Content }
    public enum ExternalResourceLoadStatus { Success, ResourceAlreadyCurrent, CannotFindServer, ServerThrewException, Unknown }
    public class ExternalFileReference { public PathType PathType; public string At; public ModelPath GetPath() { return new ModelPath { Path = At }; } public ModelPath GetAbsolutePath() { return GetPath(); } public string GetLinkedFileStatus() { return "Loaded"; } }
    public static class ExternalResourceTypes { public static class BuiltInExternalResourceTypes { public static readonly string KeynoteTable = "keynotes"; } }
    public class ExternalResourceReference
    {
        public string InSessionPath; public PathType Type;
        public static ExternalResourceReference CreateLocalResource(Document doc, string kind, ModelPath path, PathType type) { return new ExternalResourceReference { InSessionPath = path.Path, Type = type }; }
    }
    public class KeyBasedTreeEntry { public string Key; }
    public class KeyBasedTreeEntryError { public string ErrorType; public KeyBasedTreeEntry GetEntry() { return null; } }
    public class FailureMessage { public string GetDescriptionText() { return ""; } }
    public class KeyBasedTreeEntriesLoadResults
    {
        public List<string> Bad = new List<string>();
        public IList<string> GetFileReadErrors() { return new List<string>(); }
        public IList<string> GetFileSyntaxErrors() { return Bad; }
        public IList<KeyBasedTreeEntryError> GetKeyBasedTreeEntryErrors() { return new List<KeyBasedTreeEntryError>(); }
        public IList<FailureMessage> GetFailureMessages() { return new List<FailureMessage>(); }
    }
    // As seen on Revit 2024: only CR LF ends a line, a line that is not key, text
    // and parent is left out, and a file that gives nothing is still a Success.
    public class KeynoteTable : Element
    {
        public string From = ""; public PathType How; public List<string> Keys = new List<string>();
        public override object State { get { return Tuple.Create(From, How, Keys); } set { var was = (Tuple<string, PathType, List<string>>)value; From = was.Item1; How = was.Item2; Keys = was.Item3; } }
        public static KeynoteTable GetKeynoteTable(Document doc) { return doc.Model.OfType<KeynoteTable>().FirstOrDefault(); }
        public IEnumerable<KeyBasedTreeEntry> GetKeyBasedTreeEntries() { return Keys.Select(k => new KeyBasedTreeEntry { Key = k }); }
        public ExternalFileReference GetExternalFileReference() { return From == "" ? null : new ExternalFileReference { At = From, PathType = How }; }
        public ExternalResourceReference GetExternalResourceReference(string kind) { return null; }
        public bool ServerSupports(ExternalResourceReference reference) { return true; }
        public ExternalResourceLoadStatus Reload(KeyBasedTreeEntriesLoadResults results) { return LoadFrom(new ExternalResourceReference { InSessionPath = From, Type = How }, results); }
        public ExternalResourceLoadStatus LoadFrom(ExternalResourceReference reference, KeyBasedTreeEntriesLoadResults results)
        {
            From = reference.InSessionPath; How = reference.Type; Keys = new List<string>();
            foreach (var line in File.ReadAllText(From).Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = line.Split('\t');
                if (parts.Length < 2 || parts.Length > 3) results.Bad.Add(line); else Keys.Add(parts[0]);
            }
            return ExternalResourceLoadStatus.Success;
        }
    }

    // ---- sheets ----
    public class Outline { public XYZ MinimumPoint = new XYZ(0, 0, 0), MaximumPoint = new XYZ(1, 0, 0); }
    public enum UnderlayOrientation { LookingDown, LookingUp }
    public class UnderlayLevel : Element { }
    public class AnyView : Element { }
    // Counts what it is told to set, so a setting written again is seen.
    public class ViewPlan : AnyView
    {
        public bool IsTemplate, Held; public int Written;
        ElementId Low = ElementId.InvalidElementId, High = ElementId.InvalidElementId;
        UnderlayOrientation Way = UnderlayOrientation.LookingDown;
        public ElementId GetUnderlayBaseLevel() { return Low; }
        public ElementId GetUnderlayTopLevel() { return High; }
        public UnderlayOrientation GetUnderlayOrientation() { return Way; }
        public void SetUnderlayRange(ElementId low, ElementId high) { Written++; if (!Held) { Low = low; High = high; } }
        public void SetUnderlayOrientation(UnderlayOrientation way) { Written++; if (!Held) Way = way; }
    }
    public class Viewport : Element
    {
        public string Refuses; double _long = 0.1;
        public Outline GetLabelOutline() { return new Outline(); }
        public double LabelLineLength { get { return _long; } set { if (Refuses != null) throw new InvalidOperationException(Refuses); _long = value; } }
    }
    public class ViewSheet : Element { public string SheetNumber = ""; public bool IsPlaceholder; public List<ElementId> On = new List<ElementId>(); public ICollection<ElementId> GetAllViewports() { return On; } }
}
"""

HARNESS = r"""
namespace HeronOnce
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronOnce.Stand;

    public class Said { public int Count; public string No, Words; }

    public static class Cards
    {
        public static Said Couple(Document doc, IList<Element> elements, string couplerType, string barEnd, bool between)
        {
#line 1 "place-rebar-couplers/fragment.cs"
//%couplers%
#line default
            return new Said { Count = placed.Count, No = //%couplers-no%, Words = string.Join(" // ", findings) };
        }
        public static Said Walls(Document doc, IList<Element> elements, string wallType, string faces, string locationLine)
        {
#line 1 "create-walls-by-face/fragment.cs"
//%walls%
#line default
            return new Said { Count = created, No = //%walls-no%, Words = string.Join(" // ", findings) };
        }
        public static Said Keynotes(Document doc, string filePath, string pathType)
        {
#line 1 "load-keynote-file/fragment.cs"
//%keynotes%
#line default
            return new Said { Count = loadedFile == "" ? 0 : 1, No = string.Join(" ", refused), Words = string.Join(" // ", findings) };
        }
        public static Said Titles(Document doc, string sheetNumbers, double lengthMm)
        {
#line 1 "set-viewport-title-line/fragment.cs"
//%titles%
#line default
            return new Said { Count = changed, No = //%titles-no%, Words = string.Join(" // ", findings) };
        }
        public static Said Tags(Document doc, IList<Element> elements)
        {
#line 1 "remove-tags/fragment.cs"
//%tags%
#line default
            return new Said { Count = removed, No = //%tags-no%, Words = string.Join(" // ", findings) };
        }
        public static Said Underlay(Document doc, IList<AnyView> views, UnderlayLevel baseLevel, UnderlayLevel topLevel, bool lookingDown)
        {
#line 1 "set-view-underlay/fragment.cs"
//%underlay%
#line default
            return new Said { Count = changed, No = //%underlay-no%, Words = string.Join(" // ", findings) };
        }
    }

    public static class Program
    {
        static readonly List<object> Out = new List<object>();
        static void Tell(string label, Func<Said> run, Func<string> stands)
        {
            Said said;
            try { said = run(); } catch (Exception failure) { said = new Said { Count = -1, No = "", Words = "THREW " + failure }; }
            Out.Add(new { label, count = said.Count, no = said.No ?? "", words = said.Words, stands = stands() });
        }
        static XYZ Mm(double x, double y, double z) { return new XYZ(x / 304.8, y / 304.8, z / 304.8); }
        static Category Of(BuiltInCategory which) { return new Category { Name = which.ToString().Substring(4), Id = new ElementId(which) }; }

        static Rebar Bars(Document doc, string turns)
        {
            var bar = doc.Add(new Rebar { A = Mm(30, 0, 0), B = Mm(5970, 0, 0), Turns = turns, Category = Of(BuiltInCategory.OST_Rebar) });
            foreach (var size in new[] { "16M", "57M" })
                doc.Add(new FamilySymbol { FamilyName = "Coupler", Name = "CPL" + size, Bar = size, Category = Of(BuiltInCategory.OST_Coupler) });
            return bar;
        }
        static string Places(Document doc)
        {
            return string.Join(",", doc.Model.OfType<RebarCoupler>().Select(c => Math.Round(c.Places[0].X * 304.8).ToString()).ToArray());
        }
        static void Couplers()
        {
            foreach (var turns in new[] { "numbers", "all", "no" })
                foreach (var end in new[] { "end", "start", "both" })
                {
                    var doc = new Document(); var bar = Bars(doc, turns);
                    for (var n = 1; n <= 2; n++)
                        Tell("coupler " + turns + " " + end + " " + n, () => Cards.Couple(doc, new List<Element> { bar }, "CPL16M", end, false), () => Places(doc));
                }
            {
                var doc = new Document(); var bar = Bars(doc, "numbers");
                Tell("coupler wrong size", () => Cards.Couple(doc, new List<Element> { bar }, "CPL57M", "end", false), () => Places(doc));
            }
            {
                var doc = new Document(); var bar = Bars(doc, "numbers");
                doc.Model.RemoveAll(e => e is FamilySymbol);
                doc.Add(new Family { Name = "Coupler", FamilyCategory = Of(BuiltInCategory.OST_Coupler) });
                Tell("coupler no types", () => Cards.Couple(doc, new List<Element> { bar }, "CPL16M", "end", false), () => Places(doc));
            }
            {
                var doc = new Document(); var bar = Bars(doc, "numbers");
                var next = doc.Add(new Rebar { A = Mm(5970, 0, 0), B = Mm(9000, 0, 0), Category = Of(BuiltInCategory.OST_Rebar) });
                for (var n = 1; n <= 2; n++)
                    Tell("coupler between " + n, () => Cards.Couple(doc, new List<Element> { bar, next }, "CPL16M", "", true), () => Places(doc));
            }
        }

        static FamilyInstance Mass(Document doc)
        {
            doc.Add(new WallType { Name = "Thin", FamilyName = "Basic Wall" });
            doc.Add(new WallType { Name = "Thick", FamilyName = "Basic Wall", Width = 400 / 304.8 });
            return doc.Add(new FamilyInstance { Category = Of(BuiltInCategory.OST_Mass), Shape = Solid.Box(Mm(0, 0, 0), Mm(8000, 0, 0), Mm(0, 6000, 0), Mm(0, 0, 3000)) });
        }
        static void Walls()
        {
            Func<Document, string> count = doc => doc.Model.OfType<Wall>().Count().ToString();
            foreach (var line in new[] { "", "wall centerline" })
            {
                var doc = new Document(); var mass = Mass(doc);
                foreach (var step in new[] { "Thin", "Thin again", "Thick" })
                {
                    var type = step.Split(' ')[0];
                    Tell("walls " + (line == "" ? "face" : "centre") + " " + step, () => Cards.Walls(doc, new List<Element> { mass }, type, "sides", line), () => count(doc));
                }
            }
            {
                var doc = new Document(); var mass = Mass(doc); var thin = (WallType)doc.Model.First(e => e.Name == "Thin");
                Wall.On(doc, new FaceWall { ByFace = 1 }, thin, mass.Shape.Faces[0], 0);
                Tell("walls one there", () => Cards.Walls(doc, new List<Element> { mass }, "Thin", "sides", ""), () => count(doc));
            }
            {
                var doc = new Document(); var mass = Mass(doc); var thin = (WallType)doc.Model.First(e => e.Name == "Thin");
                for (var n = 0; n < 4; n++) Wall.On(doc, new Wall(), thin, mass.Shape.Faces[n], 0);
                Tell("walls drawn by hand", () => Cards.Walls(doc, new List<Element> { mass }, "Thin", "sides", ""), () => count(doc));
            }
        }

        static void Keynotes(string folder)
        {
            Func<string, string, string> file = (name, text) => { var path = Path.Combine(folder, name); File.WriteAllText(path, text); return path; };
            var good = file("good.txt", "A\tConcrete\t\r\nA1\tBeam\tA\r\nA2\tSlab\tA\r\n");
            var few = file("few.txt", "A\tConcrete\t\r\n");
            var lf = file("lf.txt", "B\tSteel\t\nB1\tColumn\tB\n");
            var words = file("words.txt", "no tabs here\r\nnor here\r\n");
            foreach (var one in new[] { Tuple.Create("good", good), Tuple.Create("few", few), Tuple.Create("lf", lf), Tuple.Create("words", words) })
            {
                var doc = new Document();
                var table = doc.Add(new KeynoteTable { From = good, Keys = new List<string> { "A", "A1", "A2" } });
                Tell("keynotes " + one.Item1, () => Cards.Keynotes(doc, one.Item2, ""), () => Path.GetFileName(table.From) + " " + table.Keys.Count);
            }
            {
                var doc = new Document();
                var table = doc.Add(new KeynoteTable { From = lf, Keys = new List<string> { "A", "A1", "A2" } });
                Tell("keynotes reload lf", () => Cards.Keynotes(doc, "", ""), () => Path.GetFileName(table.From) + " " + table.Keys.Count);
            }
        }

        static void Refusals()
        {
            var doc = new Document();
            var port = doc.Add(new Viewport { Refuses = "it is held" }); var free = doc.Add(new Viewport());
            doc.Add(new ViewSheet { SheetNumber = "A1", On = { port.Id } }); doc.Add(new ViewSheet { SheetNumber = "A2", On = { free.Id } });
            Func<string> none = () => "";
            Tell("titles refused", () => Cards.Titles(doc, "A1", 50), none);
            Tell("titles no sheet", () => Cards.Titles(doc, "Z9", 50), none);
            Tell("titles set", () => Cards.Titles(doc, "A2", 50), none);
            Tell("titles so already", () => Cards.Titles(doc, "A2", 50), none);
            var duct = doc.Add(new FamilyInstance { Category = new Category { Name = "Ducts" } });
            var tag = doc.Add(new IndependentTag { Category = new Category { Name = "Duct Tags" } });
            Func<string> left = () => doc.Model.Contains(duct) ? "duct" : "";
            Tell("tags a duct", () => Cards.Tags(doc, new List<Element> { duct }), left);
            Tell("tags a duct and a tag", () => Cards.Tags(doc, new List<Element> { duct, tag }), left);
        }

        static void Underlays()
        {
            var doc = new Document();
            var one = doc.Add(new UnderlayLevel { Name = "Level 1" }); var two = doc.Add(new UnderlayLevel { Name = "Level 2" });
            var plan = doc.Add(new ViewPlan { Name = "Plan A" }); var next = doc.Add(new ViewPlan { Name = "Plan B" });
            var held = doc.Add(new ViewPlan { Name = "Plan C", Held = true }); var cut = doc.Add(new AnyView { Name = "Section 1" });
            Func<AnyView[], List<AnyView>> these = some => some.ToList();
            Func<string> written = () => plan.Written + " " + next.Written;
            Tell("underlay clear a clear one", () => Cards.Underlay(doc, these(new AnyView[] { plan }), null, null, true), written);
            Tell("underlay set", () => Cards.Underlay(doc, these(new AnyView[] { plan }), one, two, true), written);
            Tell("underlay again", () => Cards.Underlay(doc, these(new AnyView[] { plan }), one, two, true), written);
            Tell("underlay again and a section", () => Cards.Underlay(doc, these(new AnyView[] { plan, cut }), one, two, true), written);
            Tell("underlay one so, one not", () => Cards.Underlay(doc, these(new AnyView[] { plan, next }), one, two, true), written);
            Tell("underlay other way", () => Cards.Underlay(doc, these(new AnyView[] { plan }), one, two, false), written);
            Tell("underlay other top", () => Cards.Underlay(doc, these(new AnyView[] { plan }), one, one, false), written);
            Tell("underlay off", () => Cards.Underlay(doc, these(new AnyView[] { plan }), null, null, true), written);
            Tell("underlay a section", () => Cards.Underlay(doc, these(new AnyView[] { cut }), one, two, true), written);
            Tell("underlay held", () => Cards.Underlay(doc, these(new AnyView[] { held }), one, two, true), written);
            Tell("underlay half", () => Cards.Underlay(doc, these(new AnyView[] { plan }), one, null, true), written);
        }

        public static int Main(string[] args)
        {
            Couplers(); Walls(); Keynotes(args[0]); Refusals(); Underlays();
            Console.WriteLine(JsonSerializer.Serialize(Out));
            return 0;
        }
    }
}
"""


def build_and_run(tfm, work):
    text = STAND_INS + HARNESS
    for key, card in (("couplers", "place-rebar-couplers"), ("walls", "create-walls-by-face"), ("titles", "set-viewport-title-line"),
                      ("keynotes", "load-keynote-file"), ("tags", "remove-tags"),
                      ("underlay", "set-view-underlay")):
        text = text.replace("//%" + key + "-no%", no_of(card)).replace("//%" + key + "%", raw(card))
    with io.open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as fh:
        fh.write(text)
    with io.open(os.path.join(work, "HeronDelete.csproj"), "w", encoding="utf-8") as fh:
        fh.write(RUNNER.PROJECT % tfm)
    out = os.path.join(work, "out")
    built = subprocess.run(["dotnet", "build", work, "-o", out, "--nologo", "-v", "q", "-m:1"],
                           stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    if built.returncode != 0:
        words = (built.stdout or b"").decode("utf-8", "replace")
        print("\n".join("    " + line for line in words.splitlines()[-25:]))
        if not RUNNER.against_the_code(words):
            raise RUNNER.CouldNotBuild()
        return None
    ran = subprocess.run(["dotnet", os.path.join(out, "HeronDelete.dll"), work], stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    said = (ran.stdout or b"").decode("utf-8", "replace")
    if ran.returncode != 0:
        print(said[-3000:])
        return None
    return dict((one["label"], one) for one in json.loads(said))


def couplers(said):
    print("\nA coupler goes on the place asked, and is named (rows 5b-2740 to 5b-2742)")
    for turns, words in (("numbers", "Revit changes the end numbers over"), ("no", "Revit turns nothing")):
        for end, at in (("end", "5948"), ("start", "52")):
            first, again = said["coupler %s %s 1" % (turns, end)], said["coupler %s %s 2" % (turns, end)]
            check(first["count"] == 1 and first["stands"] == at, "%s, \"%s\": one coupler, read back, at x %s - %s"
                  % (words, end, at, first["stands"]))
            check(again["count"] == 0 and again["stands"] == at and "already has coupler" in again["words"] and not again["no"],
                  "    asked again: none more, and the one there is named, no refusal - %s" % again["stands"])
    for turns in ("numbers", "all", "no"):
        both, again = said["coupler %s both 1" % turns], said["coupler %s both 2" % turns]
        check(both["count"] == 2 and sorted(both["stands"].split(",")) == ["52", "5948"], "both ends, \"%s\": one on each - %s" % (turns, both["stands"]))
        check(again["count"] == 0 and again["stands"] == both["stands"], "    asked again: none more")
    first, again = said["coupler all end 1"], said["coupler all end 2"]
    check(first["count"] == 1 and first["stands"] == "5948" and "Revit now calls that end of" in first["words"],
          "Revit turns the centre line too: placed, read back, and the new end word said")
    check(again["count"] == 1 and "its other end at (5970, 0, 0) mm already carries coupler" in again["words"],
          "    asked again, \"end\" IS the other place now - and the reply says so, with the coupler that is there")
    size = said["coupler wrong size"]
    check(size["count"] == 0 and size["stands"] == "" and "made for another bar size" in size["no"] and "Coupler: CPL16M (bar size 16M)" in size["no"],
          "a type for another bar size is a refusal, and names the type for this bar - %r" % size["no"])
    empty = said["coupler no types"]
    check("\"Coupler\" is in this model with NO TYPES" in empty["no"] and "reload=true" in empty["no"],
          "a coupler family with no type in it is named, with what brings the types - %r" % empty["no"])
    first, again = said["coupler between 1"], said["coupler between 2"]
    check(first["count"] == 1 and again["count"] == 0 and "already has coupler" in again["words"] and again["stands"] == first["stands"],
          "between two bars: one, and asked again none more")


def walls(said):
    print("\nA face that carries a wall by face gets no second one (row 5b-2743)")
    for line in ("face", "centre"):
        first, again, other = (said["walls %s Thin" % line], said["walls %s Thin again" % line], said["walls %s Thick" % line])
        check(first["count"] == 4 and first["stands"] == "4", "%s: 4 on a bare mass" % line)
        check(again["count"] == 0 and again["stands"] == "4" and "4 face(s) already carry a wall by face - wall " in again["words"] and not again["no"],
              "    again: none, the walls named, nothing to do is no refusal - %d made, %s stand" % (again["count"], again["stands"]))
        check(other["count"] == 0 and other["stands"] == "4" and "4 face(s) already carry a wall by face - wall " in other["no"],
              "    and none of another type either: refused, the walls named - %d made, %s stand" % (other["count"], other["stands"]))
    one = said["walls one there"]
    check(one["count"] == 3 and one["stands"] == "4" and "left as they are" in one["words"] and not one["no"],
          "one face has a wall: the other three get theirs, the wall's own ends do not hide them - %d" % one["count"])
    check(said["walls drawn by hand"]["count"] == 4, "walls that are not by face do not stand in the way")


def keynotes(said):
    print("\nA keynote file that gives nothing leaves the model's own (row 5b-2745)")
    good, few = said["keynotes good"], said["keynotes few"]
    check(good["count"] == 1 and good["stands"] == "good.txt 3" and not good["no"], "a good file is loaded - %s" % good["stands"])
    check(few["count"] == 1 and few["stands"] == "few.txt 1" and few["words"].startswith("FEWER KEYNOTES THAN BEFORE: 3 entries before, 1 now"),
          "a file with fewer is loaded, and the counts come first")
    lf = said["keynotes lf"]
    check(lf["count"] == 0 and lf["stands"] == "good.txt 3" and "gives Revit no keynote at all" in lf["no"] and "CR LF" in lf["no"]
          and "were put back: 3 entries" in lf["no"], "lines ending in LF only: refused, the old table back - %s" % lf["stands"])
    words = said["keynotes words"]
    check(words["count"] == 0 and words["stands"] == "good.txt 3" and "\"no tabs here\"" in words["no"] and "CR LF" not in words["no"],
          "lines with no tabs: refused with the first of them, and the line ends not blamed - %s" % words["stands"])
    again = said["keynotes reload lf"]
    check(again["count"] == 0 and again["stands"] == "lf.txt 3" and "gives Revit no keynote at all" in again["no"], "a reload that would lose them is taken back too")


def refusals(said):
    print("\nNothing done for a reason is a no; nothing to do is not (row 5b-2744)")
    check("Revit refused: it is held" in said["titles refused"]["no"], "a title line Revit refuses: %r" % said["titles refused"]["no"])
    check("No sheet is numbered Z9" in said["titles no sheet"]["no"], "a sheet that is not there: %r" % said["titles no sheet"]["no"])
    check(said["titles set"]["count"] == 1 and not said["titles set"]["no"], "one that was set carries no refusal")
    check(said["titles so already"]["count"] == 0 and not said["titles so already"]["no"], "one that long already is no refusal")
    check("is a Ducts" in said["tags a duct"]["no"] and said["tags a duct"]["stands"] == "duct", "a duct is no tag: %r" % said["tags a duct"]["no"][:90])
    check(said["tags a duct and a tag"]["count"] == 1 and not said["tags a duct and a tag"]["no"], "a duct and a tag: the tag went, no refusal")


def underlays(said):
    print("\nAn underlay that is there already is not a change (row 5b-2747)")
    got = lambda label: said["underlay " + label]
    for label, stands in (("again", "2 0"), ("again and a section", "2 0"), ("clear a clear one", "0 0")):
        check(got(label)["count"] == 0 and not got(label)["no"] and got(label)["stands"] == stands and "'Plan A'" in got(label)["words"],
              "%s: 0 changed, nothing written, the view named, no refusal - %d, written %s" % (label, got(label)["count"], got(label)["stands"]))
    check(got("set")["count"] == 1 and got("set")["stands"] == "2 0" and not got("set")["no"], "one that was not so is set")
    check(got("one so, one not")["count"] == 1 and got("one so, one not")["stands"] == "2 2" and "'Plan A'" in got("one so, one not")["words"],
          "one so and one not: 1 changed, the other named - %d" % got("one so, one not")["count"])
    for label in ("other way", "other top", "off"):
        check(got(label)["count"] == 1 and not got(label)["no"], "%s: still a change - %d" % (label, got(label)["count"]))
    for label, words in (("a section", "not a plan view"), ("held", "a view template usually controls it"), ("half", "BOTH a base level")):
        check(got(label)["count"] == 0 and words in got(label)["no"], "%s: refused, with the reason" % label)


def main():
    print("Placed once, on the place asked, and a no that says why (rows 5b-2740 to 5b-2745, and 5b-2747)")
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-once-")
    try:
        said = build_and_run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(said is not None, "the cards' C# builds and runs (%s)" % tfm):
        return 1
    threw = [one for one in said.values() if one["words"].startswith("THREW")]
    check(not threw, "no card threw%s" % "".join("\n        %s: %s" % (one["label"], one["words"][:300]) for one in threw))
    couplers(said)
    walls(said)
    keynotes(said)
    refusals(said)
    underlays(said)
    print()
    if RUNNER.FAILURES:
        print("FAILED - %d check(s):" % len(RUNNER.FAILURES))
        for what in RUNNER.FAILURES:
            print("  - " + what)
        return 1
    print("All passed.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
