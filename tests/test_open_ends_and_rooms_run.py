#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
An open end is told whatever its run serves, insulation is no joint, a door in the
middle of a wall does not cost a room its size, and what Revit chose for a door is
said - the cards' own C#, run against a stand-in model.

    python tests/test_open_ends_and_rooms_run.py

WHY IT EXISTS - rows 5b-2930 to 5b-2933, 5b-2935 and 5b-2634, seen on Revit 2024 on 2026-12-28.
A room whose wall has a door exactly half way lost that dimension with no word; an
open pipe end on a run that serves something was counted and named nowhere, and an
unwired electrical connector was counted as an open end; the insulation round a duct
was told as joined to it; a window with no room point was refused; and a tag that printed "?" was told as placed.

HOW, AND WHAT IT CANNOT SAY
As tests/test_railing_all_or_nothing.py: the whole fragment.cs of FIND_DEAD_ENDS,
REPORT_CONNECTORS and DIMENSION_ROOMS, and from PLACE_HOSTED_FAMILY the part that says
how Revit left a door, from TAG_ELEMENTS_IN_VIEW the part that reads the new tags, are compiled against a small stand-in. No vendor type is named.
What Revit itself answers is NEEDS REAL REVIT - Group VR. Exits 3 when .NET is absent
or cannot build here, which is NOT a pass.

A second folder of the same shape may be named, to see it fail on older code:
    python tests/test_open_ends_and_rooms_run.py <folder>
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

sys.path.insert(0, os.path.join(HERE, "support"))
import cards_run                                                  # noqa: E402

BASE = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else RUNNER.ROOT
FRAGMENTS = os.path.join(BASE, "brain", "fragments")

STAND_INS = r"""
namespace HeronOpenEnds.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public enum BuiltInCategory { OST_DuctTerminal = -10, OST_PlumbingFixtures, OST_MechanicalEquipment, OST_Sprinklers, OST_PlumbingEquipment, OST_PipeCurves, OST_PipeFitting, OST_Lines }
    public enum BuiltInParameter { CURVE_ELEM_LENGTH, RBS_START_LEVEL_PARAM, FAMILY_LEVEL_PARAM, VIEW_PHASE }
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
        public double GetLength() { return Math.Sqrt(DotProduct(this)); }
        public double DotProduct(XYZ o) { return X * o.X + Y * o.Y + Z * o.Z; }
        public double DistanceTo(XYZ o) { return (this - o).GetLength(); }
        public XYZ Normalize() { return this * (1.0 / GetLength()); }
        public static XYZ operator -(XYZ a, XYZ b) { return new XYZ(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static XYZ operator +(XYZ a, XYZ b) { return new XYZ(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static XYZ operator *(XYZ a, double by) { return new XYZ(a.X * by, a.Y * by, a.Z * by); }
    }
    public class Category { public ElementId Id; public string Name; }
    public class Parameter
    {
        public object Held;
        public bool HasValue { get { return Held != null; } }
        public double AsDouble() { return (double)Held; }
        public ElementId AsElementId() { return (Held as ElementId) ?? ElementId.InvalidElementId; }
    }
    public class BoundingBoxXYZ { public XYZ Min, Max; }
    public class Location { }
    public class LocationPoint : Location { public XYZ Point; }
    public class Element
    {
        public Document Document;
        public ElementId Id;
        public string Name = "";
        public Category Category;
        public ElementId Type = ElementId.InvalidElementId;
        public ElementId GetTypeId() { return Type; }
        public Location Location;
        public ElementId LevelId = ElementId.InvalidElementId;
        public Dictionary<BuiltInParameter, Parameter> All = new Dictionary<BuiltInParameter, Parameter>();
        public Parameter get_Parameter(BuiltInParameter id) { Parameter p; return All.TryGetValue(id, out p) ? p : null; }
        public BoundingBoxXYZ get_BoundingBox(View view) { return new BoundingBoxXYZ { Min = new XYZ(0, 0, 0), Max = new XYZ(0, 0, 3000 / 304.8) }; }
    }
    public class Level : Element { }
    public class View : Element { }
    public class Phase : Element { }
    public class RevitLinkInstance : Element { }
    public class ElementType : Element { public string FamilyName; }
    public class IndependentTag : Element
    {
        public string Holds;
        // A new tag gives no text until the model is drawn up again.
        public string TagText { get { if (Holds == "throws") throw new InvalidOperationException("no text"); return Document.DrawnUp ? Holds : ""; } }
    }
    public class SpatialElementTag : Element { public string TagText = ""; }
    public class Units { public bool Inches; }
    public class Document
    {
        public Dictionary<string, Element> Model = new Dictionary<string, Element>();
        public Units Units = new Units();
        public bool DrawnUp;
        public void Regenerate() { DrawnUp = true; }
        public Units GetUnits() { return Units; }
        public Func<XYZ, Room> Where = point => null;
        public Room GetRoomAtPoint(XYZ point) { return Where(point); }
        public Room GetRoomAtPoint(XYZ point, Phase phase) { return Where(point); }
        public Element GetElement(ElementId id) { Element found; return Model.TryGetValue(id.ToString(), out found) ? found : null; }
        public Creation Create { get { return new Creation { Document = this }; } }
        public T Add<T>(T one, long id) where T : Element { one.Document = this; one.Id = new ElementId(id); Model[one.Id.ToString()] = one; return one; }
    }
    public class FilteredElementCollector
    {
        private readonly Document _doc;
        public FilteredElementCollector(Document doc, ElementId view) { _doc = doc; }
        public FilteredElementCollector WhereElementIsNotElementType() { return this; }
        public ICollection<ElementId> ToElementIds() { return _doc.Model.Values.Select(e => e.Id).ToList(); }
    }

    // ---- connectors
    public enum Domain { DomainUndefined, DomainHvac, DomainPiping, DomainCableTrayConduit, DomainElectrical }
    public enum ConnectorType { End, Curve, Reference }
    public enum ConnectorProfileType { Invalid, Round, Rectangular, Oval }
    public class Transform { public XYZ BasisZ = new XYZ(1, 0, 0); }
    public class ConnectorSet : IEnumerable
    {
        public List<Connector> All = new List<Connector>();
        public int Size { get { return All.Count; } }
        public IEnumerator GetEnumerator() { return All.GetEnumerator(); }
    }
    public class Connector
    {
        public Element Owner;
        public ConnectorSet Refs = new ConnectorSet();
        public ConnectorSet AllRefs { get { return Refs; } }
        public bool IsConnected { get { return Refs.All.Any(r => r.ConnectorType == ConnectorType.End); } }
        public Domain Domain = Domain.DomainPiping;
        public ConnectorType ConnectorType = ConnectorType.End;
        public ConnectorProfileType Shape = ConnectorProfileType.Round;
        public double Radius = 50 / 304.8, Width, Height;
        public XYZ Origin = new XYZ(0, 0, 0);
        public Transform CoordinateSystem = new Transform();
        public string DuctSystemType = "SupplyAir", PipeSystemType = "DomesticColdWater", ElectricalSystemType = "PowerBalanced";
    }
    public class ConnectorManager { public ConnectorSet Connectors = new ConnectorSet(); }
    public class MEPModel { public ConnectorManager ConnectorManager = new ConnectorManager(); }
    public class MEPCurve : Element { public ConnectorManager ConnectorManager = new ConnectorManager(); }
    public class InsulationLiningBase : MEPCurve { }
    public class MEPSystem : Element { }
    public class ElectricalSystem : MEPSystem { }
    public class FamilyInstance : Element
    {
        public MEPModel MEPModel = new MEPModel();
        public Room To, From;
        public XYZ FacingOrientation = new XYZ(0, 1, 0);
        public Room get_ToRoom(Phase phase) { return To; }
        public Room get_FromRoom(Phase phase) { return From; }
    }
    public class ForgeTypeId { }
    public static class SpecTypeId { public static ForgeTypeId DuctSize = new ForgeTypeId(), PipeSize = DuctSize, ConduitSize = DuctSize, CableTraySize = DuctSize, Length = DuctSize; }
    public class FormatValueOptions { public bool AppendUnitSymbol; }
    public static class UnitFormatUtils
    {
        public static string Format(Units units, ForgeTypeId spec, double value, bool edit, FormatValueOptions how)
        {
            return (units.Inches ? value * 12 : value * 304.8).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)
                + (how.AppendUnitSymbol ? (units.Inches ? "\"" : " mm") : "");
        }
    }

    // ---- rooms and walls
    public class Curve
    {
        public XYZ From, To;
        public XYZ GetEndPoint(int end) { return end == 0 ? From : To; }
        public XYZ Evaluate(double at, bool normalised) { return new XYZ(From.X + (To.X - From.X) * at, From.Y + (To.Y - From.Y) * at, From.Z + (To.Z - From.Z) * at); }
    }
    public class Line : Curve { public static Line CreateBound(XYZ a, XYZ b) { return new Line { From = a, To = b }; } }
    public class SpatialElementBoundaryOptions { }
    public class BoundarySegment { public Curve Curve; public ElementId ElementId; public Curve GetCurve() { return Curve; } }
    public class Room : Element
    {
        public double Area = 1;
        public IList<IList<BoundarySegment>> Loops = new List<IList<BoundarySegment>>();
        public IList<IList<BoundarySegment>> GetBoundarySegments(SpatialElementBoundaryOptions o) { return Loops; }
    }
    public enum ShellLayerType { Exterior, Interior }
    public class IntersectionResult { public double Distance; }
    public class Face { public virtual IntersectionResult Project(XYZ point) { return null; } }
    public class PlanarFace : Face
    {
        public XYZ Origin, FaceNormal, Along;
        public double Length;
        // The opening, from and to along the wall and its head, in feet.
        public double[] Hole;
        public override IntersectionResult Project(XYZ point)
        {
            var from = point - Origin;
            var along = from.DotProduct(Along);
            if (along < 0 || along > Length || point.Z < 0 || point.Z > 3000 / 304.8) return null;
            if (Hole != null && along > Hole[0] && along < Hole[1] && point.Z < Hole[2]) return null;
            return new IntersectionResult { Distance = Math.Abs(from.DotProduct(FaceNormal)) };
        }
    }
    public class Reference { public PlanarFace Face; public Reference() { } public Reference(Element one) { } }
    public class CurtainGrid { public ICollection<ElementId> GetPanelIds() { return new List<ElementId>(); } public ICollection<ElementId> GetMullionIds() { return GetPanelIds(); } }
    public class Wall : Element
    {
        public double Width = 200 / 304.8;
        public bool IsStackedWall;
        public CurtainGrid CurtainGrid;
        public Reference Outer, Inner;
        public IList<ElementId> GetStackedWallMemberIds() { return new List<ElementId>(); }
        public object GetGeometryObjectFromReference(Reference one) { return one.Face; }
    }
    public static class PartUtils
    {
        public static bool HasAssociatedParts(Document doc, ElementId id) { return false; }
        public static ICollection<ElementId> GetAssociatedParts(Document doc, ElementId id, bool a, bool b) { return new List<ElementId>(); }
    }
    public static class HostObjectUtils
    {
        public static IList<Reference> GetSideFaces(Wall wall, ShellLayerType side) { return new List<Reference> { side == ShellLayerType.Exterior ? wall.Outer : wall.Inner }; }
    }
    public class ReferenceArray { public List<Reference> All = new List<Reference>(); public void Append(Reference one) { All.Add(one); } }
    public class Dimension : Element { public double? Value; public Line At; }
    public class Creation
    {
        public Document Document;
        public Dimension NewDimension(View view, Line line, ReferenceArray two)
        {
            var a = two.All[0].Face; var b = two.All[1].Face;
            return Document.Add(new Dimension { At = line, Value = Math.Abs((a.Origin - b.Origin).DotProduct(a.FaceNormal)) }, 800 + Document.Model.Count);
        }
    }
}
"""

HARNESS = r"""
namespace HeronOpenEnds
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronOpenEnds.Stand;

    public static class Ends
    {
        public static object Run(IList<Element> elements, double stubLength)
        {
#line 1 "find-dead-ends/fragment.cs"
%(ends)s
#line default
            return new { dead = deadEnds.Select(i => i.ToString()), stubs = stubs.Select(i => i.ToString()), served = served.Select(i => i.ToString()),
                         capped = capped.Select(i => i.ToString()), openEndsFound, %(ends_new)s };
        }
    }

    public static class Joints
    {
        public static object Run(IList<Element> elements, double sizeTolerance)
        {
#line 1 "report-connectors/fragment.cs"
%(joints)s
#line default
            return new { connectorSummary, findings, unconnectedSpigots,
                         joined = connections.ToDictionary(p => p.Key.ToString(), p => p.Value.Select(i => i.ToString()).ToList()) };
        }
    }

    public static class Rooms
    {
        public static object Run(Document doc, View view, IList<Element> elements, string measureTo, double offsetMm, string stringSide)
        {
#line 1 "dimension-rooms/fragment.cs"
%(rooms)s
#line default
            return new { created = created.Select(i => i.ToString()), notARoom = notARoom.Select(i => i.ToString()), made = values.Values.Select(v => Math.Round(v * 304.8)).ToList(), missing = noReference.Count, problem,
                         // Where each string starts, in mm, and which rooms are no rectangle.
                         at = created.Select(i => ((Dimension)doc.GetElement(i)).At.From).Select(f => Math.Round(f.X * 304.8) + "," + Math.Round(f.Y * 304.8)).ToList(),
                         odd = notRectangular.Count,
                         disagreed = disagreed.Count, findings = %(rooms_new)s };
        }
    }

    public static class Left
    {
        public static object Run(FamilyInstance door, bool isDoor, bool hasRooms, bool hasHinges, XYZ hingeIs, Room faced)
        {
            var isWindow = !isDoor;
            var phase = new Phase();
            string hingeProblem = hingeIs == null ? "no swing arc was found for it" : null;
            Func<FamilyInstance, Wall, Room> roomFaced = (one, wall) => faced;
            Func<FamilyInstance, XYZ> hingeOf = one => hingeIs;
            Func<XYZ, string> mm = at => "(" + Math.Round(at.X * 304.8) + ", " + Math.Round(at.Y * 304.8) + ")";
%(left)s
        }
    }

    public static class Printed
    {
        public static object Run(Document doc, List<ElementId> newTags, List<Tuple<IndependentTag, ElementId, Element>> madeHere, long passed)
        {
            const long MostMs = 30000;
            Func<long> elapsedMs = () => passed;
            var findings = new List<string>();
            Func<ElementType, string> typeLabel = t => t == null ? "(no type)" : t.FamilyName + ": " + t.Name;
%(printed)s
            return new { findings };
        }
    }

    public static class Program
    {
        private static Connector At(Element owner, ConnectorManager on, double x)
        {
            var made = new Connector { Owner = owner, Origin = new XYZ(x / 304.8, 0, 3000 / 304.8) };
            on.Connectors.All.Add(made);
            return made;
        }
        private static void Join(Connector a, Connector b) { a.Refs.All.Add(b); b.Refs.All.Add(a); }
        private static MEPCurve Pipe(Document doc, long id, double length)
        {
            var made = doc.Add(new MEPCurve { Category = new Category { Id = new ElementId(BuiltInCategory.OST_PipeCurves), Name = "Pipes" } }, id);
            made.All[BuiltInParameter.CURVE_ELEM_LENGTH] = new Parameter { Held = length / 304.8 };
            made.All[BuiltInParameter.RBS_START_LEVEL_PARAM] = new Parameter { Held = new ElementId(1) };
            At(made, made.ConnectorManager, 0);
            At(made, made.ConnectorManager, length);
            return made;
        }
        private static FamilyInstance Piece(Document doc, long id, BuiltInCategory kind, string name, int ends)
        {
            var made = doc.Add(new FamilyInstance { Category = new Category { Id = new ElementId(kind), Name = name } }, id);
            for (var i = 0; i < ends; i++) At(made, made.MEPModel.ConnectorManager, 5000);
            return made;
        }

        private static object EndsOne(string kind)
        {
            var doc = new Document();
            doc.Add(new Level { Name = "L1" }, 1);
            var pipe = Pipe(doc, 11, kind == "stub" ? 300 : 5000);
            var mine = pipe.ConnectorManager.Connectors.All;
            var all = new List<Element> { pipe };
            if (kind == "serves" || kind == "wire")
            {
                var unit = Piece(doc, 12, BuiltInCategory.OST_MechanicalEquipment, "Mechanical Equipment", 1);
                all.Add(unit);
                Join(mine[1], unit.MEPModel.ConnectorManager.Connectors.All[0]);
                if (kind == "wire")
                {
                    At(unit, unit.MEPModel.ConnectorManager, 5000).Domain = Domain.DomainElectrical;
                    var far = Piece(doc, 13, BuiltInCategory.OST_PlumbingFixtures, "Plumbing Fixtures", 1);
                    Join(mine[0], far.MEPModel.ConnectorManager.Connectors.All[0]);
                }
            }
            if (kind == "cap" || kind == "chain")
            {
                var piece = Piece(doc, 12, BuiltInCategory.OST_PipeFitting, "Pipe Fittings", kind == "cap" ? 1 : 2);
                all.Add(piece);
                Join(mine[1], piece.MEPModel.ConnectorManager.Connectors.All[0]);
            }
            return Ends.Run(all, 500);
        }

        private static object JointsOne(bool inches)
        {
            var doc = new Document();
            doc.Units.Inches = inches;
            var pipe = Pipe(doc, 11, 5000);
            var next = Pipe(doc, 12, 5000);
            Join(pipe.ConnectorManager.Connectors.All[1], next.ConnectorManager.Connectors.All[0]);
            var wrap = doc.Add(new InsulationLiningBase(), 13);
            foreach (var end in pipe.ConnectorManager.Connectors.All)
                Join(end, new Connector { Owner = wrap, ConnectorType = ConnectorType.Reference });
            return Joints.Run(new List<Element> { pipe }, 0);
        }

        private static Reference Side(XYZ origin, XYZ normal, XYZ along, double length, double[] hole)
        {
            return new Reference { Face = new PlanarFace { Origin = origin, FaceNormal = normal, Along = along, Length = length, Hole = hole } };
        }

        // A room 6000 by 4000 inside four walls 200 thick; the door is in the left one.
        private static object RoomsOne(string kind, string measureTo, string stringSide)
        {
            const double F = 304.8;
            var doc = new Document();
            var view = doc.Add(new View { Name = "Plan" }, 2);
            var room = doc.Add(new Room { Name = "Office" }, 5);
            // Things that are no rooms, handed in by mistake or beside one (row 5b-3012).
            var asked = new List<Element> { room };
            if (kind == "pipes" || kind == "mixed")
            {
                if (kind == "pipes") asked.Clear();
                for (var n = 0; n < (kind == "pipes" ? 16 : 3); n++)
                    asked.Add(doc.Add(new Element { Category = new Category { Name = n == 2 ? "Walls" : "Pipes" } }, 60 + n));
                if (kind == "mixed") asked.Add(doc.Add(new Element(), 90));
            }
            var loop = new List<BoundarySegment>();
            var corners = new[] { new XYZ(0, 0, 0), new XYZ(6000 / F, 0, 0), new XYZ(6000 / F, 4000 / F, 0), new XYZ(0, 4000 / F, 0) };
            var outward = new[] { new XYZ(0, -1, 0), new XYZ(1, 0, 0), new XYZ(0, 1, 0), new XYZ(-1, 0, 0) };
            // The bottom side in two pieces: a wall meets it from outside (row 5b-3136).
            if (kind == "split")
            {
                corners = new[] { corners[0], new XYZ(2500 / F, 0, 0), corners[1], corners[2], corners[3] };
                outward = new[] { outward[0], outward[0], outward[1], outward[2], outward[3] };
            }
            // An L: the corner at the top right is cut out.
            if (kind == "ell")
            {
                corners = new[] { corners[0], corners[1], new XYZ(6000 / F, 2000 / F, 0), new XYZ(3000 / F, 2000 / F, 0), new XYZ(3000 / F, 4000 / F, 0), corners[3] };
                outward = new[] { outward[0], outward[1], outward[2], outward[1], outward[2], outward[3] };
            }
            // Another room behind the wall on the left.
            if (kind == "next")
            {
                var beside = doc.Add(new Room { Name = "Store" }, 6);
                doc.Where = p => p.X < -200 / F && p.X > -3000 / F && p.Y > 0 && p.Y < 4000 / F ? beside
                    : p.X > 0 && p.X < 6000 / F && p.Y > 0 && p.Y < 4000 / F ? room : null;
            }
            for (var i = 0; i < corners.Length; i++)
            {
                var a = corners[i]; var b = corners[(i + 1) % corners.Length];
                var long_ = a.DistanceTo(b); var along = (b - a).Normalize();
                Element there;
                if (kind == "line" && i == 3) there = doc.Add(new Element { Category = new Category { Id = new ElementId(BuiltInCategory.OST_Lines), Name = "Room Separation" } }, 43);
                else
                {
                    var hole = kind == "door" && i == 3 ? new[] { long_ / 2 - 450 / F, long_ / 2 + 450 / F, 2100 / F } : null;
                    var o = outward[i];
                    there = doc.Add(new Wall { Name = "Generic - 200mm", Inner = Side(a, o * -1.0, along, long_, hole),
                        Outer = Side(new XYZ(a.X + o.X * 200 / F, a.Y + o.Y * 200 / F, 0), o, along, long_, hole) }, 40 + i);
                }
                loop.Add(new BoundarySegment { Curve = Line.CreateBound(a, b), ElementId = there.Id });
            }
            room.Loops.Add(loop);
            return Rooms.Run(doc, view, asked, measureTo, 500, stringSide);
        }

        private static object LeftOne(string kind)
        {
            var door = new FamilyInstance { Location = new LocationPoint { Point = new XYZ(10, 0, 0) },
                To = new Room { Name = "Office" }, From = kind == "outside" ? null : new Room { Name = "Corridor" } };
            // It swings to north: somebody standing there looks south, and east is on the left.
            var hinge = kind == "none" ? null : new XYZ(kind == "west" ? 8.5 : 11.5, 0, 0);
            return Left.Run(door, kind != "outside", kind == "rooms" || kind == "both", kind == "both", hinge, door.To);
        }

        private static object PrintedOne(string kind)
        {
            var doc = new Document();
            var type = doc.Add(new ElementType { FamilyName = "Duct Tag", Name = "Abbreviation" }, 3);
            var ducts = new Category { Id = new ElementId(BuiltInCategory.OST_PipeCurves), Name = "Ducts" };
            var made = new List<Tuple<IndependentTag, ElementId, Element>>();
            var id = 20;
            foreach (var holds in kind == "blank" ? new[] { "SA", "?", "", " ? \n?" } : kind == "throws" ? new[] { "SA", "throws" } : new[] { "SA", "450x200\n?" })
            {
                var duct = doc.Add(new Element { Category = ducts }, id++);
                made.Add(Tuple.Create(doc.Add(new IndependentTag { Type = type.Id, Holds = holds }, id++), type.Id, duct));
            }
            return Printed.Run(doc, made.Select(m => m.Item1.Id).ToList(), made, kind == "late" ? 45000 : 5000);
        }

        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    var words = one.EnumerateArray().Select(v => v.GetString()).ToList();
                    object said;
                    try
                    {
                        said = words[0] == "ends" ? EndsOne(words[1]) : words[0] == "joints" ? JointsOne(words[1] == "inches")
                            : words[0] == "rooms" ? RoomsOne(words[1], words[2], words.Count > 3 ? words[3] : "")
                            : words[0] == "tags" ? PrintedOne(words[1]) : LeftOne(words[1]);
                    }
                    catch (Exception failure) { said = new { threw = failure.ToString() }; }
                    Console.WriteLine(JsonSerializer.Serialize(said));
                }
            return 0;
        }
    }
}
"""

CASES = [["ends", "serves"], ["ends", "loose"], ["ends", "chain"], ["ends", "cap"], ["ends", "wire"], ["ends", "stub"],
         ["joints", "mm"], ["joints", "inches"],
         ["rooms", "plain", "finish"], ["rooms", "plain", "outside"], ["rooms", "door", "finish"], ["rooms", "door", "outside"],
         ["rooms", "line", "finish"],
         ["left", "east"], ["left", "west"], ["left", "none"], ["left", "outside"], ["left", "rooms"], ["left", "both"],
         ["tags", "blank"], ["tags", "filled"], ["tags", "throws"], ["tags", "late"],
         ["rooms", "pipes", "finish"], ["rooms", "mixed", "finish"], ["rooms", "pipes", "centreline"],
         ["rooms", "next", "finish"], ["rooms", "next", "finish", "outside"], ["rooms", "plain", "finish", "inside"],
         ["rooms", "plain", "finish", "middle"], ["rooms", "split", "finish"], ["rooms", "ell", "finish"]]


def code(card):
    with io.open(os.path.join(FRAGMENTS, card, "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
        return handle.read()


def how_revit_left_it():
    """PLACE_HOSTED_FAMILY's own lines, from the list they fill to the end of the reader."""
    text = code("place-hosted-family")
    start, last = "    var leftByRevit = new List<string>();", '        return string.Join(", ", parts);\n    };\n'
    if start not in text or last not in text:
        return "            return new { said = (string)null };"
    body = text[text.index(start):text.index(last, text.index(start)) + len(last)]
    return '#line 1 "place-hosted-family/fragment.cs"\n%s\n#line default\n            return new { said = asRevitLeft(door, null) };' % body


def what_a_tag_prints():
    """TAG_ELEMENTS_IN_VIEW's own lines, from its mark to the end of the block they stand in."""
    text = code("tag-elements-in-view")
    mark, last = "// VERSION 13 (row 5b-2935)", '". Look at them in the view");\n}\n'
    if mark not in text or last not in text:
        return ""
    return '#line 1 "tag-elements-in-view/fragment.cs"\n%s\n#line default' % text[text.index(mark):text.index(last) + len(last)]


def word(card, answer):
    """The word the whole answer ends on, as the server gives it."""
    return cards_run.Bench(BASE).word(card, answer)


def run(tfm, work):
    ends, joints, rooms = code("find-dead-ends"), code("report-connectors"), code("dimension-rooms")
    filled = {"ends": ends, "joints": joints, "rooms": rooms, "left": how_revit_left_it(), "printed": what_a_tag_prints(),
              "ends_new": "openOnServed = openOnServedRuns.Select(i => i.ToString()), openEndCount, findings" if "openOnServedRuns" in ends
              else "openOnServed = new string[0], openEndCount = -1, findings = new string[0]",
              "rooms_new": "findings" if "var findings" in rooms else "new List<string>()"}
    text = STAND_INS + HARNESS
    for key, value in filled.items():
        text = text.replace("%%(%s)s" % key, value)
    with io.open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as handle:
        handle.write(text)
    with io.open(os.path.join(work, "HeronDelete.csproj"), "w", encoding="utf-8") as handle:
        handle.write(RUNNER.PROJECT % tfm)
    with io.open(os.path.join(work, "cases.json"), "w", encoding="utf-8") as handle:
        json.dump(CASES, handle)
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
    return [json.loads(line) for line in lines]


def main():
    print("Open ends, insulation, rooms and doors say what is there (rows 5b-2930 to 5b-2933, 5b-2935, 5b-2634)")
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-open-ends-")
    try:
        said = run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(said is not None, "the cards' C# builds and answers every case (%s)" % tfm):
        return 1
    for case, answer in zip(CASES, said):
        if "threw" in answer:
            check(False, "%s threw: %s" % (" ".join(case), answer["threw"].splitlines()[0]))
            return 1

    def told(answer):
        return " ".join(answer.get("findings") or [])

    serves, loose, chain, cap, wire, stub, in_mm, in_inches, plain, outside, door, door_out, line, \
        east, west, none, from_out, rooms, both, blank, filled, throws, late, pipes, mixed, bad_word, \
        beside, outside_said, inside_said, bad_side, split, ell = said

    print("\n1. Open ends (rows 5b-2931, 5b-2634)")
    check(serves["openOnServed"] == ["11"] and serves["dead"] == [] and serves["served"] == [] and serves["openEndCount"] == 1
          and "OPEN ON A RUN THAT SERVES - Pipes 11, open end at 0, 0, 3000 mm, level 'L1'" in told(serves)
          and "Mechanical Equipment 12" in told(serves), "an open end on a run that serves something is named, with its place")
    check(loose["dead"] == ["11"] and loose["openEndCount"] == 2 and loose["openEndsFound"] == 1
          and "2 open end(s) on 1 of 1" in told(loose), "a loose pipe: one element, two ends, a dead end")
    check(chain["dead"] == ["11", "12"], "a run that reaches nothing is a dead end at both ends, as before")
    check(cap["openOnServed"] == ["11"] and cap["dead"] == [] and "reaches the cap 12" in told(cap),
          "a pipe capped at one end and open at the other is told")
    check(wire["openEndsFound"] == 0 and wire["served"] == [] and "NOT COUNTED" in told(wire) and "12" in told(wire),
          "an unwired electrical connector is no open end, and is said")
    check(stub["stubs"] == ["11"] and stub["dead"] == [], "a short one is a stub, as before")

    print("\n2. Insulation is no joint (row 5b-2932)")
    check(in_mm["joined"] == {"11": ["12"]} and "wrapped in 13" in in_mm["connectorSummary"]
          and "OPEN, wrapped in 13" in in_mm["connectorSummary"], "the open end reads open, and the insulation is told apart")
    check("diameter 100 mm" in in_mm["connectorSummary"] and "at (5000 mm, 0 mm, 3000 mm)" in in_mm["connectorSummary"],
          "a size and a place in millimetres in a millimetre project")
    check('diameter 3.94"' in in_inches["connectorSummary"], "and in inches in a project in inches")

    print("\n3. A door in the middle of a wall (row 5b-2930)")
    check(plain["made"] == [6000, 4000] and plain["missing"] == 0 and plain["findings"] == [], "four plain walls: both sizes, as before")
    check(outside["made"] == [6400, 4400], "and to the outside, as before")
    check(door["made"] == [6000, 4000] and door["missing"] == 0 and door["disagreed"] == 0, "with the door: both sizes, to the same faces")
    check(door_out["made"] == [6400, 4400], "and to the outside")
    check(line["made"] == [4000] and "room 'Office' (5), left to right: on the left stands Room Separation 43" in told(line)
          and "1 dimension(s) made, and 1 room(s) or direction(s) NOT dimensioned" in told(line),
          "a side with no wall: the room, the direction, the side and what stands there")

    print("\n3b. What is handed in and is no room (row 5b-3012)")
    check((pipes["problem"] or "").startswith("15 Pipes and 1 Walls and no room was handed in, so NOTHING WAS DIMENSIONED") and len(pipes["notARoom"]) == 16,
          "sixteen things and no room: said, by category and count")
    empty = {"created": [], "values": [], "disagreed": [], "notRectangular": []}
    check(word("dimension-rooms", dict(pipes, **empty)) == "REFUSED", "    and the answer reads REFUSED, not NOTHING CHANGED")
    check(mixed["made"] == [6000, 4000] and mixed["problem"] is None and mixed["findings"] == ["Left out, not a room: 2 Pipes, 1 Walls and 1 element(s) of no category."],
          "a room among them: it is dimensioned, and the rest are named")
    check("is not inside, outside or centre" in (bad_word["problem"] or ""), "a word it does not know is still said first")

    print("\n3c. Not through the room next door (row 5b-3136)")
    check(plain["at"] == ["0,-500", "-500,0"], "no neighbour: both strings outside the room, as before")
    check(beside["at"] == ["0,-500", "500,0"] and beside["made"] == [6000, 4000]
          and "Drawn INSIDE room(s) 5" in told(beside) and "through room(s) 6" in told(beside),
          "a room on the left: that string is inside this room, and both rooms are named")
    check(outside_said["at"] == ["0,-500", "-500,0"] and "Drawn INSIDE" not in told(outside_said), "stringSide outside: outside, neighbour or not")
    check(inside_said["at"] == ["0,500", "500,0"], "stringSide inside: both inside")
    check(bad_side["made"] == [] and "stringSide \"middle\" is not inside or outside" in (bad_side["problem"] or ""),
          "a side it does not know: refused, nothing drawn")
    check(split["odd"] == 0 and split["findings"] == [], "a rectangle whose wall is cut in two is a rectangle")
    check(ell["odd"] == 1 and "are not plain rectangles" in told(ell) and "NOT dimensioned" not in told(ell), "an L has its sentence")

    print("\n4. What Revit chose for a door is said (row 5b-2933)")
    check((east["said"] or "").startswith("To Room 'Office', From Room 'Corridor', swings into 'Office', hinged on the left"),
          "both rooms, the way it opens and the hinge side")
    check("hinged on the right" in (west["said"] or ""), "the other jamb is the other side")
    check("hinge not read: no swing arc" in (none["said"] or ""), "a hinge that cannot be read is not guessed")
    check(from_out["said"] == "To Room 'Office', From Room no room", "a window: its two rooms, no swing and no hinge")
    check((rooms["said"] or "").startswith("hinged on the left"), "a room point given: only the hinge is left to say")
    check(both["said"] == "", "all given: nothing is said")
    text = code("place-hosted-family")
    check("inWall && hasRooms && toRoomAt.Count != points.Count" in text and "inWall && hasHinges && hingeAt.Count != points.Count" in text,
          "a list of the wrong length is refused, and one left out is not")

    print("\n5. A tag that prints nothing is said (row 5b-2935)")
    check("3 of the 4 tag(s) placed - 3 of type 'Duct Tag: Abbreviation' on Ducts" in told(blank) and len(blank["findings"]) == 1,
          "a question mark, nothing, and both: counted with the tag type and what it is on")
    check(filled["findings"] == [], "tags that print, one of them only in part: nothing said")
    check("NOT READ for 1 of the 2" in told(throws) and "PRINTS NOTHING" not in told(throws), "text Revit will not give is not read, never blank")
    check("NOT READ for 2 of the 2" in told(late) and "the time was up" in told(late), "with the time up: said, and not read")
    print()
    print("%d FAILED" % len(RUNNER.FAILURES) if RUNNER.FAILURES else "All passed.")
    return 1 if RUNNER.FAILURES else 0


if __name__ == "__main__":
    sys.exit(main())
