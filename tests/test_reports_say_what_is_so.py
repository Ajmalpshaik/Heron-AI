#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Reports about rooms, ceilings, paths of travel and routing preferences say what
is so - the cards' own C#, run against a small stand-in project.

    python tests/test_reports_say_what_is_so.py

WHY THIS EXISTS
---------------
Rows 5b-2361, 5b-2328, 5b-2329 and 5b-2330. A room beside a ceiling was given
that ceiling as its own. A routing rule set to None was called a missing family.
A room asked for by its name was never found, because Revit's `Name` of a room
is its name and its number together. A curved wall was left out of a room's
length and width.

HOW
---
As tests/test_view_reads_stop_in_time.py: each fragment.cs whole, compiled
against a stand-in. FIT_MEP_JOINTS is too large to run here, so the one part of
it that names a rule is cut out of the file and run alone. No vendor type is
named. Sizes are typed in millimetres and handed over in feet.

WHAT IT CANNOT SAY
------------------
What Revit's own room box, boundary or routing table holds on a real model. A
pass is NOT a proof: NEEDS REAL REVIT.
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

CARDS = os.path.join(RUNNER.ROOT, "brain", "fragments")


def card_text(slug):
    with io.open(os.path.join(CARDS, slug, "impl", "any", "fragment.cs"), encoding="utf-8") as fh:
        return fh.read()


STAND_INS = r"""
namespace HeronReports.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public enum BuiltInParameter { CEILING_HEIGHTABOVELEVEL_PARAM, ROOM_VOLUME, ROOM_NAME, VIEW_PHASE, ROOM_PHASE_ID, ALL_MODEL_MARK }
    public enum BuiltInCategory { OST_Ceilings = 11, OST_Rooms, OST_Doors, OST_Other }
    public enum ViewType { FloorPlan, CeilingPlan, EngineeringPlan, AreaPlan, Elevation, Section, ThreeD, DraftingView, Legend,
        DrawingSheet, Schedule }
    public enum SpatialElementBoundaryLocation { Finish, Center }
    public enum PathOfTravelCalculationStatus { Success, NoPathOfTravel }
    public enum PreferredJunctionType { Tee, Tap }
    public enum Domain { DomainUndefined, DomainHvac, DomainPiping }
    public enum ConnectorProfileType { Round, Rectangular, Oval }
    public enum RoutingPreferenceRuleGroupType { Undefined, Segments, Elbows, Junctions, Crosses, Transitions, Unions, MechanicalJoints,
        TransitionsRectangularToRound, TransitionsRectangularToOval, TransitionsOvalToRound, Caps }

    public class ElementId
    {
        public readonly long Value;
        public ElementId(long value) { Value = value; }
        public ElementId(BuiltInCategory value) { Value = -(long)value; }
        public static ElementId InvalidElementId = new ElementId(-1L);
        public override string ToString() { return Value.ToString(System.Globalization.CultureInfo.InvariantCulture); }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other).Value == Value; }
        public override int GetHashCode() { return Value.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public class XYZ
    {
        public double X, Y, Z;
        public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; }
        public double GetLength() { return Math.Sqrt(X * X + Y * Y + Z * Z); }
        public double DistanceTo(XYZ o) { return new XYZ(X - o.X, Y - o.Y, Z - o.Z).GetLength(); }
        public static XYZ operator +(XYZ a, XYZ b) { return new XYZ(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static XYZ operator -(XYZ a, XYZ b) { return new XYZ(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static XYZ operator *(XYZ a, double by) { return new XYZ(a.X * by, a.Y * by, a.Z * by); }
        public static XYZ operator *(double by, XYZ a) { return a * by; }
    }
    public class Transform { public XYZ By = new XYZ(0, 0, 0); public XYZ OfPoint(XYZ p) { return p + By; } }
    public class Outline { public XYZ MinimumPoint, MaximumPoint; public Outline(XYZ a, XYZ b) { MinimumPoint = a; MaximumPoint = b; } }
    public class BoundingBoxXYZ { public XYZ Min, Max; }
    public class Location { }
    public class LocationPoint : Location { public XYZ Point; }
    public class Category { public ElementId Id; }
    public class Parameter
    {
        public string Text; public double Number; public ElementId Of = ElementId.InvalidElementId; public bool Empty;
        public bool HasValue { get { return !Empty; } }
        public string AsString() { return Text; }
        public double AsDouble() { return Number; }
        public ElementId AsElementId() { return Of; }
    }

    // ---- curves: a line, an arc and a whole circle, which has no ends
    public abstract class Curve
    {
        public abstract bool IsBound { get; }
        public abstract double ApproximateLength { get; }
        public double Length { get { return ApproximateLength; } }
        public abstract XYZ GetEndPoint(int which);
        public abstract IList<XYZ> Tessellate();
        public abstract double Distance(XYZ p);
    }
    public class Line : Curve
    {
        public XYZ A, B;
        public override bool IsBound { get { return true; } }
        public override double ApproximateLength { get { return A.DistanceTo(B); } }
        public override XYZ GetEndPoint(int which) { return which == 0 ? A : B; }
        public override IList<XYZ> Tessellate() { return new List<XYZ> { A, B }; }
        public override double Distance(XYZ p)
        {
            var along = B - A;
            var t = ((p.X - A.X) * along.X + (p.Y - A.Y) * along.Y) / (along.X * along.X + along.Y * along.Y);
            return p.DistanceTo(A + along * Math.Max(0, Math.Min(1, t)));
        }
    }
    public class Arc : Curve
    {
        public XYZ Center; public double Radius, From, To; public bool Whole;
        public XYZ XDirection { get { return new XYZ(1, 0, 0); } }
        public XYZ YDirection { get { return new XYZ(0, 1, 0); } }
        private XYZ At(double angle) { return new XYZ(Center.X + Radius * Math.Cos(angle), Center.Y + Radius * Math.Sin(angle), Center.Z); }
        public override bool IsBound { get { return !Whole; } }
        public override double ApproximateLength { get { return Radius * (Whole ? 2 * Math.PI : Math.Abs(To - From)); } }
        public override XYZ GetEndPoint(int which)
        {
            if (Whole) throw new InvalidOperationException("The input curve is not bound.");
            return At(which == 0 ? From : To);
        }
        // Coarse on purpose, and off the quarter points: Revit's own polyline of
        // an arc need not land on its furthest point.
        public override IList<XYZ> Tessellate()
        {
            if (Whole) throw new InvalidOperationException("The input curve is not bound.");
            return Enumerable.Range(0, 8).Select(i => At(From + (To - From) * i / 7.0)).ToList();
        }
        public override double Distance(XYZ p)
        {
            var angle = Math.Atan2(p.Y - Center.Y, p.X - Center.X);
            var off = Math.Abs(new XYZ(p.X - Center.X, p.Y - Center.Y, 0).GetLength() - Radius);
            if (Whole) return off;
            double low = Math.Min(From, To), high = Math.Max(From, To);
            for (var turn = -2; turn <= 2; turn++)
                if (angle + turn * 2 * Math.PI >= low - 1e-9 && angle + turn * 2 * Math.PI <= high + 1e-9) return off;
            return Math.Min(p.DistanceTo(At(From)), p.DistanceTo(At(To)));
        }
    }
    public class BoundarySegment { public Curve Of; public Curve GetCurve() { return Of; } }
    public class SpatialElementBoundaryOptions { public SpatialElementBoundaryLocation SpatialElementBoundaryLocation; }

    // ---- elements
    public class Element
    {
        public ElementId Id;
        public virtual string Name { get; set; }
        public ElementId LevelId = ElementId.InvalidElementId, TypeId = ElementId.InvalidElementId;
        public Category Category;
        public Location Location;
        public BoundingBoxXYZ Box;
        public Dictionary<BuiltInParameter, Parameter> Has = new Dictionary<BuiltInParameter, Parameter>();
        public Element() { Name = ""; }
        public ElementId GetTypeId() { return TypeId; }
        public BoundingBoxXYZ get_BoundingBox(View view) { return Box; }
        public Parameter get_Parameter(BuiltInParameter which) { Parameter p; return Has.TryGetValue(which, out p) ? p : null; }
    }
    public class ElementType : Element { public string FamilyName = ""; }
    public class FamilySymbol : ElementType { }
    public class FamilyInstance : Element { }
    public class Level : Element { public double ProjectElevation; }
    public class Phase : Element { }
    public class View : Element { public bool IsTemplate; public ViewType ViewType; public Level GenLevel; }
    public class RevitLinkInstance : Element
    {
        public Document Of;
        public Document GetLinkDocument() { return Of; }
        public Transform GetTotalTransform() { return new Transform(); }
    }
    public class SpatialElement : Element
    {
        public double Area; public string Number = "", Alone = "";
        public Level Level;
        public List<IList<BoundarySegment>> Loops = new List<IList<BoundarySegment>>();
        // Revit's own Name of a room or space: the name and the number together.
        public override string Name { get { return (Alone + " " + Number).Trim(); } set { } }
        public IList<IList<BoundarySegment>> GetBoundarySegments(SpatialElementBoundaryOptions how) { return Loops; }
    }
    public class Room : SpatialElement { }
    public class Space : SpatialElement { }

    public class PathOfTravel : Element
    {
        public XYZ PathStart, PathEnd;
        public IList<Curve> GetCurves() { return new List<Curve> { new Line { A = PathStart, B = PathEnd } }; }
        public IList<XYZ> GetWaypoints() { return new List<XYZ>(); }
        public static PathOfTravel Create(View view, XYZ start, XYZ end, out PathOfTravelCalculationStatus status)
        {
            status = PathOfTravelCalculationStatus.Success;
            var made = new PathOfTravel { Id = new ElementId(9000 + Document.Now.Model.Count), PathStart = start, PathEnd = end };
            Document.Now.Model.Add(made);
            return made;
        }
    }

    // ---- routing preferences
    public class RoutingCriterionBase { }
    public class PrimarySizeCriterion : RoutingCriterionBase
    {
        public double MinimumSize, MaximumSize;
        public PrimarySizeCriterion(double low, double high) { MinimumSize = low; MaximumSize = high; }
        public static PrimarySizeCriterion All() { return new PrimarySizeCriterion(-1e30, 1e30); }
    }
    public class RoutingPreferenceRule
    {
        private readonly List<RoutingCriterionBase> _sizes = new List<RoutingCriterionBase>();
        public ElementId MEPPartId; public string Description;
        public RoutingPreferenceRule(ElementId part, string said) { MEPPartId = part; Description = said; }
        public int NumberOfCriteria { get { return _sizes.Count; } }
        public RoutingCriterionBase GetCriterion(int i) { return _sizes[i]; }
        public void AddCriterion(RoutingCriterionBase one) { _sizes.Add(one); }
    }
    public class RoutingPreferenceManager
    {
        public Dictionary<RoutingPreferenceRuleGroupType, List<RoutingPreferenceRule>> Of = new Dictionary<RoutingPreferenceRuleGroupType, List<RoutingPreferenceRule>>();
        public PreferredJunctionType PreferredJunctionType { get; set; }
        private List<RoutingPreferenceRule> In(RoutingPreferenceRuleGroupType group)
        {
            if (!Of.ContainsKey(group)) Of[group] = new List<RoutingPreferenceRule>();
            return Of[group];
        }
        public int GetNumberOfRules(RoutingPreferenceRuleGroupType group) { return In(group).Count; }
        public RoutingPreferenceRule GetRule(RoutingPreferenceRuleGroupType group, int i)
        {
            if (In(group)[i] == null) throw new InvalidOperationException("no");
            return In(group)[i];
        }
        public void RemoveRule(RoutingPreferenceRuleGroupType group, int i) { In(group).RemoveAt(i); }
        public void AddRule(RoutingPreferenceRuleGroupType group, RoutingPreferenceRule rule) { In(group).Add(rule); }
    }
    public class MEPCurveType : ElementType { public RoutingPreferenceManager RoutingPreferenceManager; public FamilySymbol Tee, Cross, Elbow, Union, Transition; }
    public class PipeType : MEPCurveType { }
    public class DuctType : MEPCurveType { }
    public class MEPCurve : Element { }
    public class Connector { public Element Owner; public Domain Domain; public ConnectorProfileType Shape; }
    public class SubTransaction
    {
        private bool _started, _ended;
        public SubTransaction(Document doc) { }
        public void Start() { _started = true; }
        public void Commit() { _ended = true; }
        public void RollBack() { _ended = true; }
        public bool HasStarted() { return _started; }
        public bool HasEnded() { return _ended; }
    }

    public class Document
    {
        public static Document Now;
        public string Title = "Example";
        public List<Element> Model = new List<Element>();
        public View ActiveView;
        public Element GetElement(ElementId id) { return id == null ? null : Model.FirstOrDefault(e => e.Id == id); }
        public void Regenerate() { }
        public Room GetRoomAtPoint(XYZ p, Phase phase = null)
        {
            return Model.OfType<Room>().FirstOrDefault(r => r.Box != null && p.X >= r.Box.Min.X && p.X <= r.Box.Max.X
                && p.Y >= r.Box.Min.Y && p.Y <= r.Box.Max.Y);
        }
    }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private IEnumerable<Element> _found;
        public FilteredElementCollector(Document doc) { _found = doc.Model; }
        public FilteredElementCollector(Document doc, ElementId view) { _found = doc.Model; }
        public FilteredElementCollector OfClass(Type type) { _found = _found.Where(e => type.IsInstanceOfType(e)); return this; }
        public FilteredElementCollector OfCategory(BuiltInCategory category)
        {
            _found = _found.Where(e => e.Category != null && e.Category.Id == new ElementId(category)); return this;
        }
        public FilteredElementCollector WhereElementIsNotElementType() { return this; }
        public IList<Element> ToElements() { return _found.ToList(); }
        public int GetElementCount() { return _found.Count(); }
        public IEnumerator<Element> GetEnumerator() { return _found.ToList().GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
}
"""

HARNESS = r"""
namespace HeronReports
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronReports.Stand;

    public static class Card
    {
        static object Mm(Dictionary<ElementId, double> of) { return of.ToDictionary(p => p.Key.ToString(), p => Math.Round(p.Value * 304.8, 1)); }
        static object Plain(Dictionary<ElementId, double> of) { return of.ToDictionary(p => p.Key.ToString(), p => Math.Round(p.Value, 2)); }
        static object Ids(IEnumerable<ElementId> of) { return of.Select(i => i.Value).ToList(); }

        public static Dictionary<string, object> Ceiling(Document doc, IList<Element> elements, bool includeLinks)
        {
#line 1 "measure-ceiling-height/fragment.cs"
%(measure-ceiling-height)s
#line default
            return new Dictionary<string, object> { { "main", mainCeiling.ToDictionary(p => p.Key.ToString(), p => p.Value.Value) },
                { "mainHeight", Mm(mainHeight) }, { "over", ceilingsOver.ToDictionary(p => p.Key.ToString(), p => p.Value.Select(i => i.Value).ToList()) },
                { "heights", Mm(heights) }, { "coverage", Plain(coverage) }, { "none", Ids(noCeiling) }, { "limit", Ids(limitBelowCeiling) },
                { "findings", findings }, { "linked", linkedMatches } };
        }

        public static Dictionary<string, object> Routing(Document doc, IList<Element> elements)
        {
#line 1 "report-routing-preferences/fragment.cs"
%(report-routing-preferences)s
#line default
            return new Dictionary<string, object> { { "findings", findings }, { "summary", summary }, { "empty", emptyGroups },
                { "missing", missingFamilies }, { "none", %(noneRules)s } };
        }

        public static Dictionary<string, object> Copy(Document doc, IList<Element> elements, string sourceTypeName, string groups)
        {
#line 1 "copy-routing-preferences/fragment.cs"
%(copy-routing-preferences)s
#line default
            return new Dictionary<string, object> { { "skipped", skipped }, { "copied", rulesCopied }, { "summary", summary }, { "findings", findings } };
        }

        public static string Joint(Document doc, Connector from, Connector to, string kindAsked)
        {
            Func<FamilySymbol, Domain, int[]> connectorsOfPart = (symbol, domain) => new[] { 3, 3 };
            var causeRead = new Dictionary<string, string>();
            // Every run here is a pipe; trays and conduits are test_tees_falls_and_circuits.py's.
            Func<Element, bool> trayOrConduit = run => false, withoutFittings = run => false;
#line 1 "fit-mep-joints/fragment.cs (partCause)"
%(partCause)s
#line default
            return partCause(from, to, kindAsked);
        }

        public static Dictionary<string, object> Paths(Document doc, View view, string room)
        {
#line 1 "report-paths-of-travel/fragment.cs"
%(report-paths-of-travel)s
#line default
            return new Dictionary<string, object> { { "count", pathCount }, { "ids", Ids(pathIds) }, { "report", report }, { "refused", refused } };
        }

        public static Dictionary<string, object> Draw(Document doc, View view, string rooms, string fromPoints, string toDoor, string toPoint)
        {
#line 1 "create-paths-of-travel/fragment.cs"
%(create-paths-of-travel)s
#line default
            return new Dictionary<string, object> { { "created", created.Count }, { "report", report }, { "refused", refused } };
        }

        public static Dictionary<string, object> Rooms(Document doc, IList<Element> elements)
        {
#line 1 "report-room-space-data/fragment.cs"
%(report-room-space-data)s
#line default
            return new Dictionary<string, object> { { "identities", identities.ToDictionary(p => p.Key.ToString(), p => p.Value) },
                { "lengths", Mm(lengths) }, { "widths", Mm(widths) }, { "rotations", Plain(rotations) }, { "irregular", Plain(irregular) },
                { "unmeasurable", Ids(unmeasurable) } };
        }
    }

    public static class Program
    {
        static double Ft(JsonElement mm) { return mm.GetDouble() / 304.8; }
        static XYZ Point(JsonElement at) { return new XYZ(Ft(at[0]), Ft(at[1]), at.GetArrayLength() > 2 ? Ft(at[2]) : 0); }
        static ElementId Id(JsonElement of) { return new ElementId(of.GetProperty("id").GetInt64()); }
        static string Word(JsonElement of, string name) { JsonElement got; return of.TryGetProperty(name, out got) && got.ValueKind == JsonValueKind.String ? got.GetString() : null; }
        static IEnumerable<JsonElement> Each(JsonElement of, string name)
        {
            JsonElement got;
            return of.TryGetProperty(name, out got) ? got.EnumerateArray().ToList() : new List<JsonElement>();
        }

        static Curve CurveOf(JsonElement one)
        {
            switch (one[0].GetString())
            {
                case "line": return new Line { A = new XYZ(Ft(one[1]), Ft(one[2]), 0), B = new XYZ(Ft(one[3]), Ft(one[4]), 0) };
                case "arc": return new Arc { Center = new XYZ(Ft(one[1]), Ft(one[2]), 0), Radius = Ft(one[3]),
                    From = one[4].GetDouble() * Math.PI / 180, To = one[5].GetDouble() * Math.PI / 180 };
                case "circle": return new Arc { Center = new XYZ(Ft(one[1]), Ft(one[2]), 0), Radius = Ft(one[3]), Whole = true };
                default: return null;
            }
        }

        static Document Build(JsonElement one)
        {
            var doc = new Document { Title = Word(one, "title") ?? "Example" };
            foreach (var item in Each(one, "levels"))
                doc.Model.Add(new Level { Id = Id(item), Name = Word(item, "name"), ProjectElevation = Ft(item.GetProperty("z")) });
            foreach (var item in Each(one, "rooms"))
            {
                var level = doc.Model.OfType<Level>().First(l => l.Id.Value == item.GetProperty("level").GetInt64());
                var room = new Room { Id = Id(item), Number = Word(item, "number"), Alone = Word(item, "name"), Level = level, LevelId = level.Id,
                    Area = item.GetProperty("m2").GetDouble() / 0.09290304, Category = new Category { Id = new ElementId(BuiltInCategory.OST_Rooms) } };
                if (Word(item, "param") != "none") room.Has[BuiltInParameter.ROOM_NAME] = new Parameter { Text = Word(item, "name") };
                var box = Each(item, "box").ToList();
                if (box.Count == 6)
                {
                    room.Box = new BoundingBoxXYZ { Min = new XYZ(Ft(box[0]), Ft(box[1]), Ft(box[2])), Max = new XYZ(Ft(box[3]), Ft(box[4]), Ft(box[5])) };
                    room.Location = new LocationPoint { Point = (room.Box.Min + room.Box.Max) * 0.5 };
                }
                foreach (var loop in Each(item, "loops"))
                    room.Loops.Add(loop.EnumerateArray().Select(s => new BoundarySegment { Of = CurveOf(s) }).ToList());
                doc.Model.Add(room);
            }
            foreach (var item in Each(one, "ceilings"))
            {
                var level = doc.Model.OfType<Level>().First(l => l.Id.Value == item.GetProperty("level").GetInt64());
                var box = Each(item, "box").ToList();
                var z = level.ProjectElevation + Ft(item.GetProperty("above"));
                var ceiling = new Element { Id = Id(item), LevelId = level.Id, Category = new Category { Id = new ElementId(BuiltInCategory.OST_Ceilings) },
                    Box = new BoundingBoxXYZ { Min = new XYZ(Ft(box[0]), Ft(box[1]), z), Max = new XYZ(Ft(box[2]), Ft(box[3]), z + 0.1) } };
                ceiling.Has[BuiltInParameter.CEILING_HEIGHTABOVELEVEL_PARAM] = new Parameter { Number = Ft(item.GetProperty("above")) };
                doc.Model.Add(ceiling);
            }
            var link = 7000;
            foreach (var item in Each(one, "links"))
                doc.Model.Add(new RevitLinkInstance { Id = new ElementId(++link), TypeId = new ElementId(link + 500), Of = Build(item) });
            foreach (var item in Each(one, "parts"))
                doc.Model.Add(new FamilySymbol { Id = Id(item), FamilyName = Word(item, "family"), Name = "Standard" });
            foreach (var item in Each(one, "types"))
            {
                var manager = new RoutingPreferenceManager();
                foreach (var group in item.GetProperty("rules").EnumerateObject())
                    manager.Of[(RoutingPreferenceRuleGroupType)Enum.Parse(typeof(RoutingPreferenceRuleGroupType), group.Name)] =
                        group.Value.EnumerateArray().Select(r =>
                        {
                            if (r.ValueKind == JsonValueKind.Null) return null;
                            var rule = new RoutingPreferenceRule(new ElementId(r[0].GetInt64()), "");
                            foreach (var size in r[1].EnumerateArray())
                                rule.AddCriterion(size.ValueKind == JsonValueKind.String ? PrimarySizeCriterion.All()
                                    : new PrimarySizeCriterion(Ft(size[0]), Ft(size[1])));
                            return rule;
                        }).ToList();
                MEPCurveType type = Word(item, "kind") == "duct" ? (MEPCurveType)new DuctType() : new PipeType();
                type.Id = Id(item); type.Name = Word(item, "name"); type.FamilyName = "Pipe Types"; type.RoutingPreferenceManager = manager;
                doc.Model.Add(type);
            }
            foreach (var item in Each(one, "paths"))
                doc.Model.Add(new PathOfTravel { Id = Id(item), PathStart = Point(item.GetProperty("from")), PathEnd = Point(item.GetProperty("to")) });
            var ground = doc.Model.OfType<Level>().FirstOrDefault();
            if (ground != null) doc.Model.Add(doc.ActiveView = new View { Id = new ElementId(5000), Name = "Level 1", ViewType = ViewType.FloorPlan, GenLevel = ground });
            return doc;
        }

        static Dictionary<string, object> Run(JsonElement one)
        {
            var doc = Document.Now = Build(one);
            var asked = one.GetProperty("ask");
            switch (one.GetProperty("card").GetString())
            {
                case "ceiling": return Card.Ceiling(doc, doc.Model.OfType<Room>().Cast<Element>().ToList(), asked.GetBoolean());
                case "routing": return Card.Routing(doc, new List<Element>());
                case "copy":
                    var to = doc.Model.OfType<MEPCurveType>().First(t => t.Name == asked[1].GetString());
                    var said = Card.Copy(doc, new List<Element> { to }, asked[0].GetString(), asked[2].GetString());
                    said["now"] = Card.Routing(doc, new List<Element> { to })["summary"];
                    return said;
                case "joint":
                    var pipe = new MEPCurve { TypeId = doc.Model.OfType<MEPCurveType>().First().Id };
                    var end = new Connector { Owner = pipe, Domain = Domain.DomainPiping };
                    return new Dictionary<string, object> { { "said", Card.Joint(doc, end, end, asked.GetString()) } };
                case "paths": return Card.Paths(doc, null, asked.GetString());
                case "draw": return Card.Draw(doc, null, asked.GetString(), "", "", "19000,5000");
                default: return Card.Rooms(doc, doc.Model.OfType<Room>().Cast<Element>().ToList());
            }
        }

        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    Dictionary<string, object> said;
                    try { said = Run(one); }
                    catch (InvalidOperationException stopped) { said = new Dictionary<string, object> { { "threw", stopped.Message } }; }
                    Console.WriteLine(JsonSerializer.Serialize(said));
                }
            return 0;
        }
    }
}
"""

LEVELS = [{"id": 1, "name": "Level 1", "z": 0}, {"id": 2, "name": "Level 2", "z": 4000}]
PI = 3.141592653589793


def room(number, name, box=None, m2=20.0, loops=(), top=4000, who=None, param=None):
    """A room on Level 1. `box` is x0, y0, x1, y1 in millimetres."""
    of = {"id": who or 1000 + int(re.sub(r"\D", "", number)), "number": number, "name": name, "level": 1, "m2": m2,
          "loops": [list(loop) for loop in loops]}
    if box:
        of["box"] = [box[0], box[1], 0, box[2], box[3], top]
    if param:
        of["param"] = param
    return of


def ceiling(who, box, above, level=1):
    return {"id": who, "box": list(box), "above": above, "level": level}


def shape(*corners):
    """Straight walls round these corners."""
    return [["line"] + list(a) + list(b) for a, b in zip(corners, corners[1:] + corners[:1])]


def turned(corners, degrees):
    import math
    c, s = math.cos(math.radians(degrees)), math.sin(math.radians(degrees))
    return [(x * c - y * s, x * s + y * c) for x, y in corners]


BOX = [(0, 0), (8000, 0), (8000, 4000), (0, 4000)]
# 8000 x 4000 with a half circle of 2000 on its east end: 10000 x 4000 over all.
ROUND_END = [["line", 0, 0, 8000, 0], ["arc", 8000, 2000, 2000, -90, 90], ["line", 8000, 4000, 0, 4000], ["line", 0, 4000, 0, 0]]
# A corner room whose north-east corner is a quarter circle of 3000.
ROUND_CORNER = [["line", 0, 0, 6000, 0], ["line", 6000, 0, 6000, 2000], ["arc", 3000, 2000, 3000, 0, 90],
                ["line", 3000, 5000, 0, 5000], ["line", 0, 5000, 0, 0]]
CIRCLE = [["arc", 5000, 5000, 3000, 10, 190], ["arc", 5000, 5000, 3000, 190, 370]]
# An outer box with a round shaft in it that is one curve with no ends.
WITH_SHAFT = [shape(*BOX), [["circle", 4000, 2000, 500]]]

EXAMPLE_ROOMS = [
    room("1", "Plain", m2=32.0, loops=[shape(*BOX)]),
    room("2", "Turned", m2=32.0, loops=[shape(*turned(BOX, 30))]),
    room("3", "Round End", m2=32.0 + PI * 2, loops=[ROUND_END]),
    room("4", "Round Corner", m2=30.0 - (9.0 - PI * 9.0 / 4), loops=[ROUND_CORNER]),
    room("5", "Round", m2=PI * 9.0, loops=[CIRCLE]),
    room("6", "One Curve", m2=PI * 9.0, loops=[[["circle", 5000, 5000, 3000]]]),
    room("7", "Shaft In It", m2=32.0 - PI * 0.25, loops=WITH_SHAFT),
    room("8", "No Name Given", m2=32.0, loops=[shape(*BOX)], param="none"),
    room("3.12", "Meeting Room", m2=32.0, loops=[shape(*BOX)], who=1312),
]

# Two rooms side by side, 5000 wide each, and a ceiling drawn 10 mm past the wall.
A, B = (0, 0, 5000, 4000), (5000, 0, 10000, 4000)
BESIDE = [room("101", "Office", A), room("102", "Store", B)]

PARTS = [{"id": 61, "family": "Elbow Small"}, {"id": 62, "family": "Elbow Large"}, {"id": 63, "family": "Tee"}]
NONE, GONE = -1, 999
PIPES = [{"id": 81, "name": "Mixed", "kind": "pipe", "rules": {
    "Elbows": [[61, [[15, 50]]], [NONE, [[65, 300]]]], "Junctions": [[NONE, ["all"]]], "Crosses": [[GONE, [[15, 250]]]],
    "Unions": [[62, ["all"]]], "Caps": [None, [62, [[15, 100]]]]}},
    {"id": 82, "name": "Target", "kind": "pipe", "rules": {"Elbows": [[62, ["all"]]], "Junctions": [[63, ["all"]]]}}]

OFFICES = [room("201", "Office", (0, 0, 10000, 10000)), room("202", "Store", (10000, 0, 20000, 10000)),
           room("203", "Office", (0, 10000, 10000, 20000))]
WALKS = [{"id": 901, "from": [5000, 5000], "to": [19000, 5000]}, {"id": 902, "from": [15000, 5000], "to": [19000, 5000]},
         {"id": 903, "from": [5000, 15000], "to": [19000, 5000]}]


def case(card, ask, **has):
    of = {"card": card, "ask": ask, "levels": LEVELS}
    of.update(has)
    return of


def edge(*ceilings, **more):
    return case("ceiling", False, rooms=more.get("rooms", BESIDE), ceilings=list(ceilings))


CASES = {
    "beside, 10 mm over": edge(ceiling(301, (0, 0, 5010, 4000), 2700)),
    "beside, 100 mm over": edge(ceiling(301, (0, 0, 5100, 4000), 2700)),
    "beside, each has one": edge(ceiling(301, (0, 0, 5010, 4000), 2700), ceiling(302, (4990, 0, 10000, 4000), 2400)),
    "one over both": edge(ceiling(301, (0, 0, 10000, 4000), 2700)),
    "a canopy in a hall": edge(ceiling(301, (20000, 20000, 21000, 21000), 3000), rooms=[room("101", "Hall", (0, 0, 50000, 40000))]),
    "above the limit, at the edge": edge(ceiling(301, (0, 0, 5010, 4000), 2700), rooms=[room("101", "Office", A),
                                         room("102", "Store", B, top=2438)]),
    "no ceiling at all": edge(),
    "a ceiling, and a shaft": edge(ceiling(301, (0, 0, 4990, 4000), 2700)),
    "many with none": edge(rooms=[room(str(101 + n), "Office", (n * 5000, 0, n * 5000 + 5000, 4000)) for n in range(25)]),
    "linked": case("ceiling", True, rooms=BESIDE, ceilings=[], links=[
        {"title": "Arch", "levels": LEVELS, "ceilings": [ceiling(301, (0, 0, 5010, 4000), 2700)]}]),
    "linked, 100 mm over": case("ceiling", True, rooms=BESIDE, ceilings=[], links=[
        {"title": "Arch", "levels": LEVELS, "ceilings": [ceiling(301, (0, 0, 5100, 4000), 2700)]}]),
    "routing": case("routing", "", parts=PARTS, types=PIPES),
    "copy": case("copy", ["Mixed", "Target", "Elbows,Junctions,Crosses"], parts=PARTS, types=PIPES),
    "joint, elbow": case("joint", "elbow", parts=PARTS, types=PIPES),
    "joint, tee": case("joint", "tee", parts=PARTS, types=PIPES),
    "joint, cross": case("joint", "cross", parts=PARTS, types=PIPES),
    "paths, all": case("paths", "", rooms=OFFICES, paths=WALKS),
    "paths, by number": case("paths", "201", rooms=OFFICES, paths=WALKS),
    "paths, by name": case("paths", "office", rooms=OFFICES, paths=WALKS),
    "paths, by both": case("paths", "Office 201", rooms=OFFICES, paths=WALKS),
    "paths, nobody": case("paths", "Offic", rooms=OFFICES, paths=WALKS),
    "draw, by name": case("draw", "store", rooms=OFFICES),
    "draw, by both": case("draw", "Store 202", rooms=OFFICES),
    "draw, nobody": case("draw", "999", rooms=OFFICES),
    "rooms": case("rooms", "", rooms=[r for r in EXAMPLE_ROOMS if r["id"] not in (1006, 1007)]),
    "rooms, a curve with no ends": case("rooms", "", rooms=[r for r in EXAMPLE_ROOMS if r["id"] in (1001, 1006, 1007)]),
}

WHOLE = ("measure-ceiling-height", "report-routing-preferences", "copy-routing-preferences", "report-paths-of-travel",
         "create-paths-of-travel", "report-room-space-data")


def run(tfm, work):
    text = HARNESS
    for slug in WHOLE:
        text = text.replace("%(" + slug + ")s", card_text(slug))
    joints = card_text("fit-mep-joints")
    start = joints.index("Func<Connector, Connector, string, string> partCause")
    text = text.replace("%(partCause)s", joints[start:joints.index("\n};", start) + 3])
    # Asked for only where the card has it, so an older card still builds here
    # and fails on what it answers.
    text = text.replace("%(noneRules)s", "noneRules" if "var noneRules " in card_text("report-routing-preferences")
                        else "new List<string>()")
    with io.open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as fh:
        fh.write(STAND_INS + text)
    with io.open(os.path.join(work, "HeronDelete.csproj"), "w", encoding="utf-8") as fh:
        fh.write(RUNNER.PROJECT % tfm)
    with io.open(os.path.join(work, "cases.json"), "w", encoding="utf-8") as fh:
        json.dump(list(CASES.values()), fh)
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


def about(findings, *words):
    return [f for f in findings if all(w in f for w in words)]


def the_ceilings(said):
    print("1. A room beside a ceiling is not given it")
    got = said["beside, 10 mm over"]
    check(got["mainHeight"] == {"1101": 2700.0} and got["none"] == [1102] and "1102" not in got["over"],
          "10 mm past the wall: Office 2700, Store no ceiling - got %s, none %s" % (got["mainHeight"], got["none"]))
    words = about(got["findings"], "id 1102", "NO CEILING", "id 301", "touches its edge")
    check(len(words) == 1 and got["findings"] == words, "and the ceiling at its edge is named, once - %r" % got["findings"])
    check(got["heights"] == {"301": 2700.0} and got["coverage"] == {"301": 100.0},
          "the ceiling keeps the figures of the room under it - got %s" % got["coverage"])
    got = said["beside, 100 mm over"]
    check(got["mainHeight"] == {"1101": 2700.0, "1102": 2700.0}, "100 mm past the wall, 2%: measured as before")
    check(len(about(got["findings"], "id 1102", "covers only 2%", "may be the room beside's")) == 1
          and not about(got["findings"], "id 1101", "beside's"),
          "but it is said to be perhaps the room beside's - %r" % got["findings"])
    got = said["beside, each has one"]
    check(got["mainHeight"] == {"1101": 2700.0, "1102": 2400.0} and got["over"] == {"1101": [301], "1102": [302]}
          and got["none"] == [] and got["findings"] == [],
          "each room under its own ceiling: only that one, and nothing more to say - got %s, %r" % (got["over"], got["findings"]))
    got = said["one over both"]
    check(got["mainHeight"] == {"1101": 2700.0, "1102": 2700.0} and not about(got["findings"], "beside's"),
          "one ceiling over both rooms: both measured, as before - %r" % got["findings"])
    got = said["a canopy in a hall"]
    check(got["mainHeight"] == {"1101": 3000.0} and got["none"] == [],
          "a small canopy wholly inside a very large hall is still its ceiling - got %s" % got["mainHeight"])
    got = said["above the limit, at the edge"]
    check(got["limit"] == [] and got["none"] == [1102] and not about(got["findings"], "id 1102", "Raise its Upper Limit"),
          "a room is not told to raise its limit to the room beside's ceiling - %r" % got["findings"])
    words = about(got["findings"], "NO CEILING of its own", "id 1102")
    check(len(words) == 1 and got["findings"] == words and "id 1101" not in words[0],
          "but it is named as a room with no ceiling of its own - %r" % got["findings"])
    got = said["no ceiling at all"]
    words = about(got["findings"], "NO CEILING of its own", "2 room(s)", "id 1101", "id 1102")
    check(got["none"] == [1101, 1102] and len(words) == 1 and got["findings"] == words,
          "two rooms with no ceiling anywhere near: one line, naming both - %r" % got["findings"])
    got = said["a ceiling, and a shaft"]
    words = about(got["findings"], "NO CEILING of its own", "1 room(s)", "id 1102")
    check(got["none"] == [1102] and got["mainHeight"] == {"1101": 2700.0} and got["findings"] == words and len(words) == 1,
          "a room under its ceiling and one with none: only the second is named - %r" % got["findings"])
    got = said["many with none"]
    words = about(got["findings"], "NO CEILING of its own", "25 room(s)", "and 5 more")
    check(len(got["none"]) == 25 and len(words) == 1 and got["findings"] == words and words[0].count("(id ") == 20,
          "25 rooms with none: one line still, 20 named and the rest counted - %r" % got["findings"])
    got = said["linked"]
    check(len(about(got["linked"], "id 1102", "no linked ceiling over it", "touches its edge")) == 1
          and len(about(got["linked"], "id 1101", "2700 mm clear")) == 1 and got["linked"][0].startswith("1 link(s) read: 1 room"),
          "a linked ceiling the same - %r" % got["linked"])
    got = said["linked, 100 mm over"]
    check(len(about(got["linked"], "id 1102", "2700 mm clear", "covering 2%", "may be the room beside's")) == 1,
          "and the doubt is said there too - %r" % got["linked"])


def the_rules(said):
    print("2. A routing rule set to None is not a missing family")
    got = said["routing"]
    check(got["missing"] == ["'Mixed' / Crosses rule 0 points at a family that is not in this project"],
          "only the rule whose family is gone is a missing family - got %s" % got["missing"])
    check(got["none"] == ["'Mixed' / Elbows rule 1", "'Mixed' / Junctions rule 0"], "the two None rules have a list of their own - got %s" % got["none"])
    first = got["findings"][0]
    check("1 rule(s) with a missing family" in first and "2 rule(s) set to None" in first, "the first line counts both - %r" % first)
    check(len(about(got["findings"], "covered 15 to 50 mm")) == 1 and not about(got["findings"], "covered 15 to 300 mm"),
          "the sizes of a None rule are not told as covered")
    check(len(about(got["findings"], "no rule here sets a part", "Junctions")) == 1, "a group with nothing but None says it places nothing")
    check("Elbows=None - no part is set" in got["summary"] and "Crosses=<FAMILY NOT LOADED" in got["summary"],
          "and so does the one line - %r" % got["summary"])
    check(len(about(got["findings"], "rule 0: could NOT be read")) == 1, "a rule Revit will not give is said, not passed over")
    got = said["copy"]
    check(got["copied"] == 1 and len(about(got["skipped"], "Elbows rule 1", "None", "no family is missing")) == 1
          and len(about(got["skipped"], "Junctions rule 0", "None")) == 1 and len(about(got["skipped"], "Crosses rule 0", "NOT LOADED")) == 1
          and len(about(got["skipped"], "NOT LOADED")) == 1,
          "the copy tool leaves the same rules behind and gives the right reason - %r" % got["skipped"])
    check("Elbows=Elbow Small: Standard" in got["now"] and "Junctions=Tee: Standard" in got["now"],
          "and what it copies is what it copied before - %r" % got["now"])
    got = said["joint, elbow"]["said"]
    check("rule 1 None - no part is set" in got and "not loaded" not in got and "rule 0 'Elbow Small: Standard'" in got,
          "a joint that failed names a None rule as that - %r" % got)
    check("not loaded" not in said["joint, tee"]["said"] and "inserts nothing" in said["joint, tee"]["said"], "a tee the same - %r" % said["joint, tee"]["said"])
    check("rule 0's part is not loaded in the model" in said["joint, cross"]["said"], "and a family that IS gone is still said")


def the_names(said):
    print("3. A room asked for by its name is found")
    got = said["paths, all"]
    check(got["count"] == 3 and 'in room 201 "Office" to' in got["report"] and 'in room 202 "Store"' in got["report"],
          "a room is its number and its name, once each - %r" % got["report"][:160])
    check(said["paths, by number"]["ids"] == [901], "by number, as before")
    check(said["paths, by name"]["ids"] == [901, 903], "by name: every path of the rooms called Office - got %s" % said["paths, by name"]["ids"])
    check(said["paths, by both"]["ids"] == [901], "by the two together, as Revit's Name gives them, still")
    check(said["paths, nobody"]["count"] == 0 and "none starts or ends" in said["paths, nobody"]["report"], "part of a name is still nobody")
    got = said["draw, by name"]
    check(got["created"] == 1 and 'room 202 "Store": path' in got["report"], "the tool that draws them the same - %r" % (got["refused"] or got["report"])[:200])
    check(said["draw, by both"]["created"] == 1, "and by the two together, still")
    check('Rooms there: 201 "Office", 202 "Store"' in (said["draw, nobody"]["refused"] or ""), "its list of rooms is their names - %r" % said["draw, nobody"]["refused"])


def the_rooms(said):
    print("4. A curved wall counts in a room's size")
    got, endless = said["rooms"], said["rooms, a curve with no ends"]
    check("threw" not in endless, "a curve with no ends does not stop the whole report - %r" % endless.get("threw"))

    def size(who, of=got):
        return tuple(of.get(part, {}).get(who) for part in ("lengths", "widths", "rotations", "irregular"))
    check(size("1001") == (8000.0, 4000.0, 0.0, 0.0) and size("1002") == (8000.0, 4000.0, 30.0, 0.0),
          "straight walls, square and turned: as before - got %s, %s" % (size("1001"), size("1002")))
    check(size("1003") == (10000.0, 4000.0, 0.0, 4.29), "a half round end: 10000 x 4000, not 8000 - got %s" % (size("1003"),))
    check(size("1004") == (6000.0, 5000.0, 0.0, 6.44), "a round corner - got %s" % (size("1004"),))
    check(size("1005") == (6000.0, 6000.0, 0.0, 21.46), "a round room of two arcs is 6000 x 6000 - got %s" % (size("1005"),))
    check(size("1006", endless) == (6000.0, 6000.0, 0.0, 21.46), "and one drawn as a single circle - got %s" % (size("1006", endless),))
    check(size("1007", endless)[:2] == (8000.0, 4000.0), "a round shaft inside a room: the room's own size - got %s" % (size("1007", endless),))
    check(got["unmeasurable"] == [] and all(v >= 0 for v in got["irregular"].values()), "nothing left out, and no figure below zero")
    check(got["identities"].get("1312") == "3.12 Meeting Room, Level 1" and got["identities"].get("1001") == "1 Plain, Level 1",
          "the number once, then the name - got %r" % got["identities"].get("1312"))
    check(got["identities"].get("1008") == "No Name Given 8, Level 1",
          "a name parameter that will not answer: Revit's own name and number, once - got %r" % got["identities"].get("1008"))


# A space's or room's number printed in front of Revit's own Name, which already
# holds it: "101 Office 101".
TWICE = re.compile(r"Number(?:\s*\?\?\s*\"\")?\s*(?:,|\+\s*\" \"\s*\+)\s*\(?\s*(\w+)\.Name\b")


def the_labels():
    print("5. The other reports that name a space")
    for slug in ("read-space-loads", "report-hvac-zones", "run-heating-cooling-loads"):
        code = "\n".join(line for line in card_text(slug).splitlines() if not line.lstrip().startswith("//"))
        check(TWICE.search(code) is None and "ROOM_NAME" in code, "%s: the number once" % slug.upper().replace("-", "_"))


def main():
    print("Reports that were wrong say what is so (rows 5b-2361, 5b-2328, 5b-2329, 5b-2330)")
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-reports-")
    try:
        said = run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(said is not None, "the cards' C# builds and answers every case (%s)" % tfm):
        return 1
    the_ceilings(said)
    the_rules(said)
    the_names(said)
    the_rooms(said)
    the_labels()
    print()
    if RUNNER.FAILURES:
        print("FAILED  %d check(s)" % len(RUNNER.FAILURES))
        return 1
    print("PASS    each report says what is so")
    return 0


if __name__ == "__main__":
    sys.exit(main())
