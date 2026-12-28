#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A no reads as a no, nothing done reads as nothing, and what is said is true.

    python tests/test_a_no_reads_as_a_no_run.py             # this repository
    python tests/test_a_no_reads_as_a_no_run.py <folder>    # another copy of it

WHY IT EXISTS - rows 5b-2880 to 5b-2887, 5b-2696 and 5b-2697, most of them seen on
Revit 2024. A tool said "No phase is called ..." and answered ANSWERED; a second copy
of routing preferences that were the same already answered KEPT; a wall sweep asked of
a duct answered NOTHING CHANGED; a plain duct came back with an area as if it were a
fitting; a device above a ceiling was in no room although the room's own height
reaches it.

HOW, AND WHAT IT CANNOT SAY
Eleven cards run whole against a small stand-in model (tests/support/cards_run.py), and
the outcome word is the outcome code's own. The others need more of Revit than a
stand-in can honestly give, so their C# and their contract are read as text. What
Revit itself answers is NEEDS REAL REVIT - Group VN.
"""

import io
import os
import re
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "support"))
import cards_run as RUN                                           # noqa: E402

check = RUN.check
CARDS = {"phase": "select-by-phase", "workset": "select-by-workset", "area": "measure-fitting-area",
         "sweep": "place-wall-sweeps", "attach": "attach-walls", "datum": "maximize-datum-extents",
         "room": "filter-elements-in-room", "trim": "trim-extend-elements", "routing": "copy-routing-preferences",
         "count": "count-by-spatial-container", "complete": "check-room-mep-completeness"}

HARNESS = r"""
namespace HeronNo.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public enum BuiltInCategory { OST_Reveals = -1, OST_Cornices = -2, OST_Roofs = -3, OST_Floors = -4, OST_Ceilings = -5, OST_Toposolid = -6, OST_Doors = -7, OST_Windows = -8, OST_Walls = -9, OST_Rooms = -10, OST_MEPSpaces = -11 }
    public enum BuiltInParameter { ROOM_PHASE_ID, LEVEL_IS_BUILDING_STORY, ALL_MODEL_MARK, ROOM_NAME }
    public class ElementId
    {
        public static readonly ElementId InvalidElementId = new ElementId(-99L);
        private readonly long _value;
        public ElementId(long value) { _value = value; }
        public ElementId(BuiltInCategory which) { _value = (long)which; }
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
        public double DistanceTo(XYZ o) { return (this - o).GetLength(); }
        public double GetLength() { return Math.Sqrt(X * X + Y * Y + Z * Z); }
        public static XYZ operator -(XYZ a, XYZ b) { return new XYZ(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static XYZ operator +(XYZ a, XYZ b) { return new XYZ(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static XYZ operator *(XYZ a, double by) { return new XYZ(a.X * by, a.Y * by, a.Z * by); }
    }
    public class Curve
    {
        public XYZ A, B; public bool IsBound = true;
        public double Length { get { return A.DistanceTo(B); } }
        public XYZ GetEndPoint(int which) { return which == 0 ? A : B; }
        public XYZ Evaluate(double at, bool normalised) { return A + (B - A) * at; }
    }
    public class Line : Curve { public XYZ Direction { get { return (B - A) * (1 / Length); } } public static Line CreateBound(XYZ a, XYZ b) { return new Line { A = a, B = b }; } }
    public class Arc : Curve { public XYZ Center; }
    public class Ellipse : Curve { public XYZ Center; }
    public class Location { }
    public class LocationPoint : Location { public XYZ Point; }
    public class LocationCurve : Location { public Curve Curve; }
    public class BoundingBoxXYZ { public XYZ Min, Max; }
    public class Category { public ElementId Id; public string Name; }
    public class Parameter { public int Number; public bool HasValue = true; public int AsInteger() { return Number; } public string AsString() { return ""; } public ElementId AsElementId() { return null; } }
    public enum ViewDetailLevel { Fine }
    public class Options { public bool ComputeReferences, IncludeNonVisibleObjects; public ViewDetailLevel DetailLevel; }
    public class GeometryObject { }
    public class GeometryElement : List<GeometryObject> { }
    public class GeometryInstance : GeometryObject { public GeometryElement GetInstanceGeometry() { return new GeometryElement(); } }
    public class Face { public double Area; }
    public class FaceArray : List<Face> { public bool IsEmpty { get { return Count == 0; } } }
    public class Solid : GeometryObject { public double Volume = 1; public FaceArray Faces = new FaceArray(); }
    public class WorksetId { public int Is; public static bool operator ==(WorksetId a, WorksetId b) { return a.Is == b.Is; } public static bool operator !=(WorksetId a, WorksetId b) { return a.Is != b.Is; } public override bool Equals(object o) { return false; } public override int GetHashCode() { return Is; } }

    public class Element
    {
        public ElementId Id, TypeId = ElementId.InvalidElementId, CreatedPhaseId = ElementId.InvalidElementId, DemolishedPhaseId = ElementId.InvalidElementId;
        public string Name = ""; public Category Category; public Document Document; public Location Location; public bool IsValidObject = true;
        public WorksetId WorksetId = new WorksetId { Is = 1 }; public BoundingBoxXYZ Box; public double SkinArea;
        public ElementId GetTypeId() { return TypeId; }
        public BoundingBoxXYZ get_BoundingBox(View view) { return Box; }
        public GeometryElement get_Geometry(Options options) { var shape = new GeometryElement(); if (SkinArea > 0) { var solid = new Solid(); solid.Faces.Add(new Face { Area = SkinArea }); shape.Add(solid); } return shape; }
        public Parameter get_Parameter(BuiltInParameter which) { return which == BuiltInParameter.LEVEL_IS_BUILDING_STORY ? new Parameter { Number = 1 } : null; }
    }
    public class ElementType : Element { public string FamilyName = ""; }
    public class Phase : Element { }
    public enum ViewType { FloorPlan, Elevation, Section }
    public class View : Element { public bool IsTemplate; public ViewType ViewType; }
    public class Transform { public Transform Inverse { get { return this; } } public XYZ OfPoint(XYZ at) { return at; } }
    public class RevitLinkInstance : Element { public Document Holds; public Document GetLinkDocument() { return Holds; } public Transform GetTotalTransform() { return new Transform(); } }
    public class ElementMulticategoryFilter { public ElementMulticategoryFilter(IList<BuiltInCategory> which) { } }

    public enum DatumExtentType { Model, ViewSpecific }
    public enum DatumEnds { End0, End1 }
    public class DatumPlane : Element
    {
        public double Reaches, High, FullLength = 100, FullHeight = 40; public string Says;
        public void Maximize3DExtents()
        {
            if (Says != null) throw new InvalidOperationException(Says);
            Reaches = FullLength; High = FullHeight; Document.Touched++;
        }
        public DatumExtentType GetDatumExtentTypeInView(DatumEnds end, View view) { return DatumExtentType.Model; }
        public IList<Curve> GetCurvesInView(DatumExtentType type, View view) { return new List<Curve> { Line.CreateBound(new XYZ(0, 0, 0), new XYZ(0, 0, High)) }; }
    }
    public class Grid : DatumPlane { public Curve Curve { get { return Line.CreateBound(new XYZ(0, 0, 0), new XYZ(Reaches, 0, 0)); } } }
    public class Level : DatumPlane { public double ProjectElevation; public double Elevation { get { return ProjectElevation; } } }

    public enum WorksetKind { UserWorkset }
    public class Workset { public string Name; public WorksetId Id; }
    public class FilteredWorksetCollector { private readonly Document _doc; public FilteredWorksetCollector(Document doc) { _doc = doc; } public List<Workset> OfKind(WorksetKind kind) { return _doc.Worksets; } }

    public enum AttachmentLocation { Top, Base }
    public class Wall : Element
    {
        public List<ElementId> Held = new List<ElementId>();
        public ICollection<ElementId> GetAttachmentIds(AttachmentLocation where) { return Held; }
        public void AddAttachment(ElementId id, AttachmentLocation where) { Held.Add(id); }
        public void RemoveAttachment(ElementId id, AttachmentLocation where) { Held.Remove(id); }
    }
    public enum WallSweepType { Sweep, Reveal }
    public enum WallSide { Interior, Exterior }
    public class WallSweepInfo { public WallSide WallSide; public double Distance; public WallSweepInfo(WallSweepType type, bool vertical) { } }
    public class WallSweep : Element
    {
        public ElementId On;
        public IList<ElementId> GetHostIds() { return new List<ElementId> { On }; }
        public static WallSweep Create(Wall wall, ElementId type, WallSweepInfo info) { return new WallSweep { Id = new ElementId(800L), On = wall.Id }; }
    }

    public enum PartType { Elbow }
    public enum ConnectorProfileType { Round, Rectangular }
    public class Connector { public ConnectorProfileType Shape = ConnectorProfileType.Rectangular; public double Radius, Width = 1, Height = 1; }
    public class ConnectorSet : List<Connector> { }
    public class ConnectorManager { public ConnectorSet Connectors = new ConnectorSet { new Connector(), new Connector() }; }
    public class MEPModel { public ConnectorManager ConnectorManager = new ConnectorManager(); }
    public class MechanicalFitting : MEPModel { public PartType PartType = PartType.Elbow; }
    public class MEPCurve : Element { public ConnectorManager ConnectorManager = new ConnectorManager(); }
    public class FamilyInstance : Element { public MEPModel MEPModel; public Element Host; public Room get_FromRoom(Phase phase) { return null; } public Room get_ToRoom(Phase phase) { return null; } }

    public class SpatialElementBoundaryOptions { }
    public class SpatialElement : Element
    {
        public double Area = 10, UnboundedHeight, BaseOffset; public Level Level; public string Number = "20";
        public IList<object> GetBoundarySegments(SpatialElementBoundaryOptions options) { return new List<object> { 1 }; }
        protected bool Holds(XYZ at) { return at.X >= Box.Min.X && at.X <= Box.Max.X && at.Y >= Box.Min.Y && at.Y <= Box.Max.Y && at.Z >= Box.Min.Z && at.Z <= Box.Max.Z; }
    }
    public class Room : SpatialElement { public bool IsPointInRoom(XYZ at) { return Holds(at); } }
    public class Zone : Element { }
    public class Space : SpatialElement { public Zone Zone; public bool IsPointInSpace(XYZ at) { return Holds(at); } }

    public enum RoutingPreferenceRuleGroupType { Segments, Elbows, Junctions, Crosses, Transitions, Unions, MechanicalJoints, Caps }
    public enum PreferredJunctionType { Tee, Tap }
    public class RoutingCriterionBase { }
    public class PrimarySizeCriterion : RoutingCriterionBase { public double MinimumSize, MaximumSize; public PrimarySizeCriterion(double from, double to) { MinimumSize = from; MaximumSize = to; } }
    public class RoutingPreferenceRule
    {
        public ElementId MEPPartId; public string Description; private readonly List<RoutingCriterionBase> _all = new List<RoutingCriterionBase>();
        public RoutingPreferenceRule(ElementId part, string words) { MEPPartId = part; Description = words; }
        public int NumberOfCriteria { get { return _all.Count; } }
        public void AddCriterion(RoutingCriterionBase one) { _all.Add(one); }
        public RoutingCriterionBase GetCriterion(int at) { return _all[at]; }
    }
    public class RoutingPreferenceManager
    {
        public List<RoutingPreferenceRule> Elbows = new List<RoutingPreferenceRule>(); public PreferredJunctionType PreferredJunctionType;
        private List<RoutingPreferenceRule> Of(RoutingPreferenceRuleGroupType group) { return group == RoutingPreferenceRuleGroupType.Elbows ? Elbows : new List<RoutingPreferenceRule>(); }
        public int GetNumberOfRules(RoutingPreferenceRuleGroupType group) { return Of(group).Count; }
        public RoutingPreferenceRule GetRule(RoutingPreferenceRuleGroupType group, int at) { return Of(group)[at]; }
        public void AddRule(RoutingPreferenceRuleGroupType group, RoutingPreferenceRule rule) { Of(group).Add(rule); }
        public void RemoveRule(RoutingPreferenceRuleGroupType group, int at) { Of(group).RemoveAt(at); }
    }
    public class MEPCurveType : ElementType { public RoutingPreferenceManager RoutingPreferenceManager = new RoutingPreferenceManager(); }

    public class SubTransaction : IDisposable
    {
        private readonly Document _doc; private bool _started, _ended; private int _was;
        public SubTransaction(Document doc) { _doc = doc; }
        public void Start() { _started = true; _was = _doc.Touched; }
        public void Commit() { _ended = true; }
        public void RollBack() { _ended = true; _doc.Touched = _was; }
        public bool HasStarted() { return _started; }
        public bool HasEnded() { return _ended; }
        public void Dispose() { }
    }
    // Touched is what Revit would count as changed: put back by a step rolled back.
    public class Document
    {
        public int Touched; public bool IsWorkshared; public string Title = "Linked"; public List<Workset> Worksets = new List<Workset>();
        public Dictionary<string, Element> Model = new Dictionary<string, Element>();
        public T Add<T>(long id, T one) where T : Element { one.Id = new ElementId(id); one.Document = this; Model[id.ToString()] = one; return one; }
        public Element GetElement(ElementId id) { Element found; return id != null && Model.TryGetValue(id.ToString(), out found) ? found : null; }
        public void Regenerate() { }
    }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private IEnumerable<Element> _from;
        public FilteredElementCollector(Document doc) { _from = doc.Model.Values.ToList(); }
        public FilteredElementCollector OfClass(Type type) { _from = _from.Where(e => type.IsInstanceOfType(e)); return this; }
        public FilteredElementCollector OfCategory(BuiltInCategory which) { _from = _from.Where(e => e.Category != null && e.Category.Id == new ElementId(which)); return this; }
        public FilteredElementCollector WhereElementIsElementType() { _from = _from.Where(e => e is ElementType); return this; }
        public FilteredElementCollector WhereElementIsNotElementType() { _from = _from.Where(e => !(e is ElementType)); return this; }
        public FilteredElementCollector WherePasses(ElementMulticategoryFilter filter) { return this; }
        public IList<Element> ToElements() { return _from.ToList(); }
        public int GetElementCount() { return _from.Count(); }
        public IEnumerator<Element> GetEnumerator() { return _from.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
}

namespace HeronNo
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronNo.Stand;
    using Said = System.Collections.Generic.Dictionary<string, object>;

    public static class Cards
    {
        public static Said Phase(Document doc, string createdPhaseName, string demolishedPhaseName, IList<BuiltInCategory> categories, bool includeLinks)
        {
#line 1 "select-by-phase/fragment.cs"
%(phase)s
#line default
            return %(phase.said)s;
        }
        public static Said Workset(Document doc, string worksetName, IList<BuiltInCategory> categories)
        {
#line 1 "select-by-workset/fragment.cs"
%(workset)s
#line default
            return %(workset.said)s;
        }
        public static Said Area(IList<Element> elements)
        {
#line 1 "measure-fitting-area/fragment.cs"
%(area)s
#line default
            return %(area.said)s;
        }
        public static Said Sweep(Document doc, IList<Element> elements, string sweepTypeName, string side, double heightMm, bool reveal)
        {
#line 1 "place-wall-sweeps/fragment.cs"
%(sweep)s
#line default
            return %(sweep.said)s;
        }
        public static Said Attach(Document doc, IList<Element> elements, string where, bool detach)
        {
#line 1 "attach-walls/fragment.cs"
%(attach)s
#line default
            return %(attach.said)s;
        }
        public static Said Datum(Document doc, IList<Element> elements)
        {
#line 1 "maximize-datum-extents/fragment.cs"
%(datum)s
#line default
            return %(datum.said)s;
        }
        public static Said InRoom(SpatialElement room, IList<Element> elements)
        {
#line 1 "filter-elements-in-room/fragment.cs"
%(room)s
#line default
            return %(room.said)s;
        }
        public static Said Trim(Document doc, IList<Element> elements)
        {
#line 1 "trim-extend-elements/fragment.cs"
%(trim)s
#line default
            return %(trim.said)s;
        }
        public static Said Routing(Document doc, IList<Element> elements, string sourceTypeName, string groups)
        {
#line 1 "copy-routing-preferences/fragment.cs"
%(routing)s
#line default
            return %(routing.said)s;
        }
        public static Said Count(Document doc, IList<Element> elements, string containerKind, bool includeLinks)
        {
#line 1 "count-by-spatial-container/fragment.cs"
%(count)s
#line default
            return %(count.said)s;
        }
        public static Said Complete(Document doc, IList<Element> elements, IList<Element> devices, IList<string> ruleRoomNames, IList<string> ruleCategories, IList<int> ruleMinimums, bool includeLinks)
        {
#line 1 "check-room-mep-completeness/fragment.cs"
%(complete)s
#line default
            return %(complete.said)s;
        }
    }

    public static class Program
    {
        const double Mm = 1 / 304.8;
        static Category Of(BuiltInCategory which, string name) { return new Category { Id = new ElementId(which), Name = name }; }
        static BoundingBoxXYZ Between(double low, double high) { return new BoundingBoxXYZ { Min = new XYZ(0, 0, low), Max = new XYZ(10, 10, high) }; }
        static LocationCurve Along(double x1, double y1, double x2, double y2) { return new LocationCurve { Curve = Line.CreateBound(new XYZ(x1, y1, 0), new XYZ(x2, y2, 0)) }; }

        // 1 a wall under floor 3, 2 a duct, 4 a wall with nothing above it, 5 a fitting.
        // 11 a short grid, 12 one at full length and height, 13 one short in height alone, 14 one Revit refuses.
        // 21 to 24 devices at 3000, 3600, -500 and 5500 mm over room 20, whose ceiling is at 2700, whose own height is
        // 3400 and which has a second level 19 mm above its own; a case ending in "-plain" has none. 31 and 32 ducts, 33 and 34 lines of no system.
        // 41 a type with one elbow rule, 42 one with none, 43 one that is the same as 41 already. 44 to 46 three called
        // Default in three families, the first with no rule. 48 a type of a fourth family.
        static Document Made()
        {
            var doc = new Document();
            var walls = Of(BuiltInCategory.OST_Walls, "Walls"); var ducts = new Category { Id = new ElementId(-20L), Name = "Ducts" };
            doc.Add(1, new Wall { Category = walls, Box = Between(0, 9), Location = Along(0, 5, 4, 5) });
            doc.Add(2, new MEPCurve { Category = ducts, SkinArea = 50 });
            doc.Add(3, new Element { Category = Of(BuiltInCategory.OST_Floors, "Floors"), Box = Between(9, 10) });
            doc.Add(4, new Wall { Category = walls, Box = new BoundingBoxXYZ { Min = new XYZ(50, 50, 0), Max = new XYZ(60, 60, 9) } });
            doc.Add(5, new FamilyInstance { Category = new Category { Id = new ElementId(-21L), Name = "Duct Fittings" }, SkinArea = 20, MEPModel = new MechanicalFitting() });
            doc.Add(6, new ElementType { Category = Of(BuiltInCategory.OST_Cornices, "Wall Sweeps"), Name = "Skirting" });
            doc.Add(9, new View { Name = "South", ViewType = ViewType.Elevation });
            doc.Add(11, new Grid { Reaches = 50, High = 20 });
            doc.Add(12, new Grid { Reaches = 100, High = 40 });
            doc.Add(13, new Grid { Reaches = 100, High = 20 });
            doc.Add(14, new Grid { Reaches = 50, High = 20, Says = "This datum cannot be maximized.\nParameter name: datum" });
            var ground = doc.Add(15, new Level { Name = "Ground", ProjectElevation = 0 });
            doc.Add(16, new Level { Name = "Ground slab", ProjectElevation = 19 * Mm });
            doc.Add(17, new Level { Name = "First", ProjectElevation = 5000 * Mm });
            doc.Add(20, new Room { Name = "Meeting 20", Category = Of(BuiltInCategory.OST_Rooms, "Rooms"), Level = ground, Box = Between(0, 2700 * Mm), UnboundedHeight = 3400 * Mm, Location = new LocationPoint { Point = new XYZ(5, 5, 0) } });
            var heights = new[] { 3000.0, 3600.0, -500.0, 5500.0 };
            for (var n = 0; n < 4; n++) doc.Add(21 + n, new FamilyInstance { Category = new Category { Id = new ElementId(-22L), Name = "Air Terminals" }, Location = new LocationPoint { Point = new XYZ(5, 5, heights[n] * Mm) } });
            // 71 and 72 run through the room, 73 is a full circle round its middle, 74 has an extent alone, 75 no place
            // at all, 76 an extent alone beside the room, 77 a bent run whose middle is in the room and its extent's is not.
            Func<double, double, double, double, double, Line> run = (x, y, u, v, high) => new Line { A = new XYZ(x, y, high * Mm), B = new XYZ(u, v, high * Mm) };
            doc.Add(71, new MEPCurve { Category = ducts, Location = new LocationCurve { Curve = run(2, 5, 8, 5, 1500) } });
            doc.Add(72, new MEPCurve { Category = ducts, Location = new LocationCurve { Curve = run(5, 2, 5, 8, 2900) } });
            doc.Add(73, new MEPCurve { Category = ducts, Location = new LocationCurve { Curve = new Arc { IsBound = false, Center = new XYZ(5, 5, 3) } } });
            doc.Add(74, new Element { Category = ducts, Box = Between(1, 2) });
            doc.Add(75, new Element { Category = ducts });
            doc.Add(76, new Element { Category = ducts, Box = new BoundingBoxXYZ { Min = new XYZ(50, 50, 0), Max = new XYZ(60, 60, 9) } });
            doc.Add(77, new MEPCurve { Category = ducts, Location = new LocationCurve { Curve = run(2, 5, 8, 5, 1500) }, Box = new BoundingBoxXYZ { Min = new XYZ(2, 5, 1), Max = new XYZ(90, 90, 9) } });
            // 78 is the room's own floor slab: it hangs under the level, so its middle is below the room's floor.
            doc.Add(78, new Element { Category = ducts, Box = new BoundingBoxXYZ { Min = new XYZ(0, 0, -100 * Mm), Max = new XYZ(10, 10, 0) } });
            doc.Add(31, new MEPCurve { Category = ducts, Location = Along(0, 0, 8, 0) });
            doc.Add(32, new MEPCurve { Category = ducts, Location = Along(10, 2, 10, 9) });
            doc.Add(33, new Element { Category = new Category { Name = "Lines" }, Location = Along(0, 0, 8, 0) });
            doc.Add(34, new Element { Category = new Category { Name = "Lines" }, Location = Along(10, 2, 10, 9) });
            for (var n = 41; n <= 43; n++)
            {
                var type = doc.Add(n, new MEPCurveType { Name = "Type " + n, FamilyName = "Rectangular Duct" });
                if (n == 42) continue;
                var rule = new RoutingPreferenceRule(new ElementId(5L), "elbow"); rule.AddCriterion(new PrimarySizeCriterion(0, 5));
                type.RoutingPreferenceManager.Elbows.Add(rule);
            }
            var families = new[] { "Rectangular Duct", "Round Duct", "Oval Duct", "", "Flat Duct" };
            for (var n = 0; n < 5; n++)
            {
                if (n == 3) continue;
                var type = doc.Add(44 + n, new MEPCurveType { Name = n == 4 ? "Plain" : "Default", FamilyName = families[n] });
                if (n == 1 || n == 2) type.RoutingPreferenceManager.Elbows.Add(new RoutingPreferenceRule(new ElementId(5L), "elbow"));
            }
            doc.Add(51, new Phase { Name = "Existing" });
            doc.Add(52, new Phase { Name = "New Construction" });
            doc.Model["1"].CreatedPhaseId = new ElementId(51L);
            var linked = new Document(); linked.Add(61, new Phase { Name = "Stage 2" }); linked.Add(62, new Element { CreatedPhaseId = new ElementId(61L) });
            doc.Add(60, new RevitLinkInstance { TypeId = new ElementId(59L), Holds = linked });
            return doc;
        }

        public static void Main(string[] args)
        {
            foreach (var one in JsonDocument.Parse(File.ReadAllText(args[0])).RootElement.EnumerateArray())
            {
                var asked = one.EnumerateArray().Select(x => x.GetString()).ToList();
                var doc = Made();
                if (asked[0].EndsWith("-plain")) { doc.Model.Remove("16"); asked[0] = asked[0].Replace("-plain", ""); }
                Func<int, IList<Element>> given = from => asked.Skip(from).Select(n => doc.Model[n]).ToList();
                var none = new List<BuiltInCategory>();
                Said answer = null;
                if (asked[0] == "phase") answer = Cards.Phase(doc, asked[1], "", none, asked[2] == "links");
                if (asked[0] == "workset")
                {
                    doc.IsWorkshared = asked[1] == "shared";
                    doc.Worksets.Add(new Workset { Name = "Ducts", Id = new WorksetId { Is = 7 } });
                    answer = Cards.Workset(doc, asked[2], none);
                }
                if (asked[0] == "area") answer = Cards.Area(given(1));
                if (asked[0] == "sweep") answer = Cards.Sweep(doc, given(1), "Skirting", "", 0, false);
                if (asked[0] == "attach") answer = Cards.Attach(doc, given(2), "top", asked[1] == "detach");
                if (asked[0] == "datum") { if (asked[1] == "plan only") doc.Model.Remove("9"); answer = Cards.Datum(doc, given(2)); }
                if (asked[0] == "room") answer = Cards.InRoom((SpatialElement)doc.Model["20"], given(1));
                if (asked[0] == "trim") answer = Cards.Trim(doc, given(1));
                if (asked[0] == "routing") answer = Cards.Routing(doc, given(2), asked[1], "");
                if (asked[0] == "count") answer = Cards.Count(doc, given(1), "room", false);
                if (asked[0] == "complete")
                {
                    // "2 Ducts" asks for two ducts, "2" for two air terminals; "linked" puts the room in the link alone.
                    var wants = asked[1].Split(' ');
                    var inLink = wants[wants.Length - 1] == "linked";
                    if (inLink)
                    {
                        var other = ((RevitLinkInstance)doc.Model["60"]).Holds;
                        var level = other.Add(15, new Level { Name = "Ground", ProjectElevation = 0 });
                        other.Add(20, new Room { Name = "Meeting 20", Category = Of(BuiltInCategory.OST_Rooms, "Rooms"), Level = level, Box = Between(0, 2700 * Mm), UnboundedHeight = 3400 * Mm, Location = new LocationPoint { Point = new XYZ(5, 5, 0) } });
                    }
                    answer = Cards.Complete(doc, inLink ? new List<Element>() : new List<Element> { doc.Model["20"] }, given(2), new List<string> { "" }, new List<string> { wants.Length > 1 ? wants[1] : "Air Terminals" }, new List<int> { int.Parse(wants[0]) }, inLink);
                }
                answer["_touched"] = doc.Touched;
                Console.WriteLine(JsonSerializer.Serialize(answer));
            }
        }
    }
}
"""

NONE, NO, KEPT, ANSWERED = RUN.NOTHING_CHANGED, RUN.REFUSED, RUN.KEPT, RUN.ANSWERED
# Row 5b-3056: the words each room card says it in.
TAKEN = "The storey above the level 'Ground' is taken as the level 'First', 5000 mm up"
PASSED = "Lower than half the room's own height, so not the storey above: 'Ground slab' (19 mm up)"
# what is asked: (the case, the outcome word, words the answer holds, words it must not hold)
CASES = {
    "a phase no model has": (["phase", "Phase 9", "no"], NO, ["No phase is called 'Phase 9'. This model has: Existing, New Construction"], []),
    "no phase named": (["phase", "", "no"], NO, ["No phase was named"], []),
    "a phase that is there": (["phase", "existing", "no"], ANSWERED, ["1 element(s) created in 'Existing'"], []),
    "a phase only the linked model has, links read": (["phase", "Stage 2", "links"], ANSWERED, ["Linked: 1; 1 carry no phasing"], []),
    "a phase nobody has, links read": (["phase", "Phase 9", "links"], NO, ["no phase of that name"], []),
    "a workset in a model with none": (["workset", "alone", "Ducts"], NO, ["not workshared"], []),
    "a workset that is not there": (["workset", "shared", "Pipes"], NO, ["No user workset is called 'Pipes'. This model has: Ducts"], []),
    "a workset with nothing on it": (["workset", "shared", "ducts"], ANSWERED, ["are on workset 'Ducts'"], []),
    "a fitting and a duct": (["area", "5", "2"], ANSWERED, ["1 element(s) are not a fitting", ": 2."], ["[2,"]),
    "a fitting alone": (["area", "5"], ANSWERED, ["[5, 18]"], ["not a fitting"]),
    "a sweep on a duct": (["sweep", "2"], NO, ["2: not a wall."], []),
    "a sweep on a wall and a duct": (["sweep", "1", "2"], KEPT, ["2: not a wall."], []),
    "attach a duct": (["attach", "on", "2"], NO, ["2: not a wall."], []),
    "attach a wall with nothing above it": (["attach", "on", "4"], NO, ["Nothing to attach to above: 4"], []),
    "attach a wall under a floor": (["attach", "on", "1", "4"], KEPT, ["wall 1: top attached to Floors 3."], []),
    "detach a wall that holds nothing": (["attach", "detach", "1"], NONE, ["so there was nothing to take off"], []),
    "a grid at full length and height": (["datum", "all views", "12"], NONE, ["1 already reached it"], []),
    "a short grid": (["datum", "all views", "11", "12"], KEPT, ["1 datum(s) stretched", "1 already reached it"], []),
    "a grid short in height alone": (["datum", "all views", "13"], KEPT, ["1 datum(s) stretched"], []),
    "a full grid no upright view shows": (["datum", "plan only", "12"], NONE, ["was NOT READ: id 12"], []),
    "a grid Revit refuses": (["datum", "all views", "14"], NO, ["id 14 - This datum cannot be maximized"], []),
    "a wall as a datum": (["datum", "all views", "1"], NO, ["not a grid or a level: Walls 1"], []),
    "two lines of no system": (["trim", "33", "34"], KEPT, ["The corner is at"], ["MEP", "FIT_MEP_JOINTS"]),
    "two ducts": (["trim", "31", "32"], KEPT, ["Any MEP connection", "FIT_MEP_JOINTS"], []),
    "routing from a type that is not there": (["routing", "Type 9", "42"], NO, ["No pipe or duct type is called 'Type 9'", "This model has: Rectangular Duct: Type 41, "], []),
    "routing onto a type with none": (["routing", "Type 41", "42"], KEPT, ["Elbows=1 rule(s)"], []),
    "routing onto one that is the same": (["routing", "Type 41", "43"], NONE, ["Elbows=the same already"], []),
    "routing onto itself": (["routing", "Type 41", "41"], NONE, ["is the type to copy FROM"], []),
    "routing from a type named with its family": (["routing", "Rectangular Duct : type 41", "42"], KEPT, ["'Rectangular Duct: Type 42' from 'Rectangular Duct: Type 41': Elbows=1 rule(s)"], []),
    "routing from the one of three that has no rules": (["routing", "Default", "42"], NONE,
        ["from 'Rectangular Duct: Default': that type has no rule in any of Elbows", "Round Duct: Default"], []),
    "routing from three that fit equally": (["routing", "Default", "48"], NO, ["Round Duct: Default, id 45", "Oval Duct: Default, id 46"], []),
    # Row 5b-3056: the level 19 mm up is lower than half of the room's 3400, so First, 5000 mm up, is the storey
    # above and the device at 3600 is the room's. Until then that level ended the storey at 3400.
    "counting devices by room": (["count", "21", "22", "23", "24"], ANSWERED,
        ["2 landed in one, 2 did not", "1 element(s) were in plan only of a room, below the room's floor, ", TAKEN + ". " + PASSED,
         "1 element(s) stand over a room and ABOVE its storey"], []),
    "a room asked for one device, four handed in": (["complete", "1", "21", "22", "23", "24"], ANSWERED,
        ["Meeting 20  - has: Air Terminals (2 of 1)", "4 handed in, whether in a room or not", TAKEN + ". " + PASSED,
         "1 device(s) stand over a room and ABOVE its storey"], ["- short of"]),
    "a room asked for three": (["complete", "3", "21", "22", "23"], ANSWERED, ["Meeting 20  - short of: Air Terminals (2 of 3)"], []),
    "one device over the ceiling, no level just above the room's own": (["room-plain", "21"], ANSWERED, [TAKEN], [PASSED]),
    # The same three cards where no level is passed by: the numbers version 6, 9 and 4 gave.
    "counting by room, no level just above the room's own": (["count-plain", "21", "22", "23", "24"], ANSWERED,
        ["2 landed in one, 2 did not", "1 element(s) were in plan only of a room, below the room's floor, "], [PASSED]),
    "a room asked for one, no level just above the room's own": (["complete-plain", "1", "21", "22", "23", "24"], ANSWERED,
        ["Meeting 20  - has: Air Terminals (2 of 1)"], [PASSED]),
    # Row 5b-3085: one place for one element in the three room cards. Until then the completeness card passed over
    # everything that runs along a line, without a word.
    "a room asked for two ducts, two run through it": (["complete", "2 Ducts", "71", "72"], ANSWERED, ["Meeting 20  - has: Ducts (2 of 2)", "'noPoint': []"], ["- short of"]),
    "a room of a link asked for two ducts": (["complete", "2 Ducts linked", "71", "72"], ANSWERED, ["0 of 1 room(s) checked are short"], ["short of: Ducts"]),
    "a room of a link asked for three": (["complete", "3 Ducts linked", "71", "72"], ANSWERED, ["short of: Ducts (2 of 3)"], []),
    "a room asked for every kind of duct": (["complete", "5 Ducts", "71", "72", "73", "74", "75", "76", "77"], ANSWERED,
        ["Meeting 20  - has: Ducts (5 of 5)", "1 device(s) have no point, no line and no extent", "counted in none: id 75", "'noPoint': ['75']"], []),
    "the same ducts counted by room": (["count", "71", "72", "73", "74", "75", "76", "77"], ANSWERED, ["5 landed in one, 2 did not"], []),
    "the same ducts in the room": (["room-plain", "71", "72", "73", "74", "75", "76", "77"], ANSWERED,
        ["'outside': ['76'], 'noPoint': ['75']", "2 element(s) have no point and no line of their own - a floor, a ceiling - and are judged by the middle of their extent: 1 in the room, 1 outside"],
        ["below the room's floor"]),
    # The room's own floor slab: told in the same words by the three cards, seen told three ways on Revit 2024.
    "the room's floor slab, in the room or not": (["room-plain", "78"], ANSWERED, ["'elements': [], 'outside': ['78'], 'noPoint': []",
        "1 element(s) are in plan only of this room, below the room's floor: they are in `outside`", "0 in the room, 1 outside"], []),
    "the room's floor slab, counted by room": (["count-plain", "78"], ANSWERED, ["1 element(s) were in plan only of a room, below the room's floor, and are counted in none"], ["STOREY"]),
    "the room's floor slab, a room asked for one": (["complete-plain", "1 Ducts", "78"], ANSWERED,
        ["short of: Ducts (0 of 1)", "1 device(s) are in plan only of a room, below the room's floor, and are counted in none of the rooms checked"], ["ABOVE its storey"]),
    "a room with nothing over it, no level just above": (["room-plain", "23"], ANSWERED, ["'findings': [\"1 element(s) are in plan only of this room, below the room's floor: they are in `outside`.\"]"], []),
    "three devices over the ceiling, no level just above": (["room-plain", "21", "22", "24"], ANSWERED, [], [PASSED]),
    "a device over the ceiling, within the room's own height": (["room", "21"], ANSWERED, [TAKEN, PASSED], []),
    "a device over the room's own height, under the storey above": (["room", "22"], ANSWERED, [], []),
    "a device under the room's floor": (["room", "23"], ANSWERED, [], ["ABOVE its storey"]),
    "a device over the storey above": (["room", "24"], ANSWERED, ["stand over this room and ABOVE its storey"], []),
}


def the_cards_run(bench):
    print("1. Eleven cards, run whole")
    answers = bench.run(HARNESS, CARDS, [case[0] for case in CASES.values()])
    if answers is None:
        check(False, "the cards' C# builds and runs")
        return
    for (label, (case, word, held, not_held)), answer in zip(CASES.items(), answers):
        said = str(answer)
        got = bench.word(CARDS[case[0].replace("-plain", "")], answer)
        check(got == word, "%s: %s" % (label, word), "%s - %s" % (got, said[:400]))
        for words in held:
            check(words in said, "%s: it says %r" % (label, words), said[:400])
        for words in not_held:
            check(words not in said, "%s: it does not say %r" % (label, words), said[:400])
    by = dict(zip(CASES, answers))
    check(by["a fitting and a duct"].get("notAFitting") == ["2"] and len(by["a fitting and a duct"]["grossAreas"]) == 1,
          "the duct is in `notAFitting` and in no number")
    check(by["a grid at full length and height"]["_touched"] == 0,
          "a grid that was at full length and height is put back, so Revit counts no change")
    check(by["a grid short in height alone"]["_touched"] == 1, "one that grew in height alone is kept")
    check(len(by["the same ducts in the room"]["elements"]) == 5, "the other five are in the room, as the other two cards count")
    rules = [re.search(r"standsAt = element =>.*?\n};", open(bench.path(CARDS[key], "impl", "any", "fragment.cs"), encoding="utf-8").read(), re.S) for key in ("room", "count", "complete")]
    check(all(rules) and len(set(rule.group(0) for rule in rules)) == 1, "where an element stands is one rule, word for word, in the three room cards")
    room = [by[name] for name in list(CASES)[-4:]]
    check([len(one["outside"]) for one in room] == [0, 0, 1, 1],
          "the storey above decides, never a level 19 mm up: 3000 and 3600 are in, -500 and 5500 are out",
          [one["outside"] for one in room])
    check(room[0].get("inCeilingVoid") == ["21"], "and the one over the ceiling is named as such")
    check([one.get("aboveStorey") for one in room] == [[], [], [], ["24"]], "the one over the storey is named as that, the one under the floor is not")
    plain = by["three devices over the ceiling, no level just above"]
    check(plain["outside"] == ["24"] and plain["inCeilingVoid"] == ["21", "22"], "with no level just above, in and out are as they were", plain)


def source(bench, card, name="impl/any/fragment.cs", flat=True):
    with io.open(bench.path(card, *name.split("/")), encoding="utf-8") as handle:
        text = handle.read()
    if name.endswith(".cs"):
        text = re.sub(r"(?m)^\s*//.*$|\s+//\s.*$", "", text)
    return re.sub(r"\s+", " ", text) if flat else text


def at_the_top(bench, card):
    """The names a script leaves behind: what is declared outside every brace. The answer prints them all."""
    text = re.sub(r'"(?:\\.|[^"\\])*"|\'(?:\\.|[^\'\\])\'', '""', source(bench, card, flat=False))
    kept, depth = [], 0
    for letter in text:
        depth -= letter == "}"
        if depth == 0:
            kept.append(letter)
        depth += letter == "{"
    # A name inside a call's brackets is an argument, not a value left behind.
    return set(re.findall(r"(?m)^\s*(?:const )?[\w<>\[\], .?]+? (\w+)\s*(?:=[^=>]|;)", "".join(kept)))


def the_room_rule(bench):
    print("2. The height a room was given, in the other three cards")
    for card, version in (("assign-location-data", 6), ("count-by-spatial-container", 9), ("check-room-mep-completeness", 4)):
        text = source(bench, card)
        check(re.search(r"\.UnboundedHeight\b", text) and re.search(r"ProjectElevation \+ .{0,80}BaseOffset|at \+ (forRoom\.BaseOffset|ownTop)", text),
              "%s: the room's Unbounded Height, from its own base" % card)
        check(re.search(r"Math\.Max\(.{0,120}(ownTop|ownHeight|UnboundedHeight)", text), "%s: is one of the tops the largest is taken of" % card)
        version_is(bench, card, version)


def version_is(bench, card, version):
    found = re.search(r"(?m)^version: (\d+)$", source(bench, card, "fragment.yaml", flat=False))
    check(found and int(found.group(1)) >= version, "%s: version %d or later" % (card, version))


def word_of(bench, card, **filled):
    """The outcome of an answer with every declared value empty, but for the ones named."""
    empty = {"int": 0, "bool": False, "string": ""}
    answer = dict((p["name"], empty.get(p.get("type"), [])) for p in bench.provides(card))
    unknown = sorted(set(filled) - set(answer))
    answer.update(filled)
    return "no output named %s" % ", ".join(unknown) if unknown else bench.word(card, answer)


def each_no(bench):
    print("3. The rest of the refusals")
    for card, name, setting, version in (
            ("extract-cad-curves", "refused", "Nothing was drawn", 6),
            ("place-reinforcement-symbols", "refused", "refused = notReinforcement.Count > 0", 4),
            ("move-elements", "refused", "Nothing was moved: ", 15),
            ("create-3d-view", "refusalReason", "", 3),
            ("create-mep-runs", "refusal", "so nothing was drawn", 10),
            ("create-reference-planes", "refused", "CREATE_PROJECT_REFERENCE_PLANES", 3)):
        check(word_of(bench, card, **{name: "It says why."}) == NO, "%s: `%s` filled and nothing done: %s" % (card, name, NO),
              word_of(bench, card, **{name: "It says why."}))
        text = source(bench, card)
        check(re.search(r"\b%s = " % name, text) and setting in text, "%s: its C# fills it" % card)
        version_is(bench, card, version)
    text = source(bench, "move-elements")
    check("notAtPoint.All(id => blocked.Contains(id))" in text and "else if (moved == 0 && partly == 0 && unverified.Count == 0" in text,
          "move-elements: only when nothing moved and each was turned down")
    check("refused.Length > 0) return;" not in text, "move-elements: and it ends nothing early")
    for card, count, already in (("paint-faces", "painted", "had paint to take off"),
                                 ("edit-railing", "edited", " mm now."),
                                 ("edit-toposolid", "edited", 'how == "simplify" && unchanged > 0')):
        text = source(bench, card)
        passed_over = re.search(r"findings\.AddRange\(lines\); if \(refusal == null && %s == 0 && lines\.Count > 0(.*?)refusal = \"NOTHING WAS CHANGED" % count, text)
        check(passed_over is not None, "%s: every element passed over is a refusal, set after the report" % card)
        check(passed_over is not None and already in passed_over.group(1), "%s: and one that is already so is not" % card)
        check(word_of(bench, card, refusal="NOTHING WAS CHANGED. 2: not that.") == NO, "%s: it reads %s" % (card, NO))
        check(word_of(bench, card, **{count: 1, "refusal": ""}) == KEPT, "%s: one done reads %s" % (card, KEPT))
    check("if (after == before) attempt.RollBack(); else attempt.Commit();" in source(bench, "edit-toposolid"),
          "edit-toposolid: a simplify that dropped no point is put back")
    runs = source(bench, "create-mep-runs")
    said, drawn = runs.find('refusal = string.Format('), runs.find("SubTransaction")
    check(0 <= said and (drawn < 0 or said < drawn), "create-mep-runs: before anything is drawn")


def what_is_printed(bench):
    print("4. No working value in the answer")
    for card, inside, still in (
            ("stack-tags", ["gap"], "stacked"),
            ("maximize-datum-extents", ["reachBefore", "asked", "upright", "whyNot", "notChecked"], "maximized"),
            ("list-views-on-sheet", ["started"], "findings"),
            ("report-family-tables-in-project", ["started"], "findings"),
            ("tag-elements-in-view", ["started"], "tagged"),
            ("find-duplicate-elements", ["endsKnown"], "findings")):
        top = at_the_top(bench, card)
        check(still in top, "%s: `%s` is read at the top, so the reader sees the card" % (card, still), sorted(top))
        for name in inside:
            check(name not in top, "%s: `%s` is not left behind" % (card, name))


def what_is_true(bench):
    print("5. A link has a place, and a host category override reaches one")
    for card, words in (("rotate-elements", "is Instance"), ("report-location", "RevitLinkInstance")):
        text = source(bench, card)
        check(words in text and "GetTotalTransform()" in text, "%s: a link's own transform is read" % card)
    check("its own origin is at" in source(bench, "rotate-elements"), "rotate-elements: a link with no pivot given is offered its own origin")
    check("ORIGIN OF ITS OWN MODEL" in source(bench, "report-location"), "report-location: and it says whose origin that is")
    for name in ("fragment.yaml", "impl/any/fragment.cs"):
        with io.open(bench.path("override-graphics-in-view", *name.split("/")), encoding="utf-8") as handle:
            text = re.sub(r"\s+", " ", re.sub(r"(?m)^\s*(?:#|//)", "", handle.read()))
        check("By Host View" in text and not re.search(r"never reaches inside a link|into a link not at all", text),
              "override-graphics-in-view: %s says which links a category override reaches" % name)
    with io.open(os.path.join(bench.base, "tools", "jobs", "skills", "mep-grayout-model-half.yaml"), encoding="utf-8") as handle:
        text = re.sub(r"\s+", " ", handle.read().replace("\n#", " "))
    check("By Host View" in text and "NEVER REACHES INSIDE A LINK" not in text, "and so does the skill's job file")


def body(bench):
    the_room_rule(bench)
    each_no(bench)
    what_is_printed(bench)
    what_is_true(bench)
    the_cards_run(bench)


if __name__ == "__main__":
    sys.exit(RUN.suite("A NO READS AS A NO", body))
