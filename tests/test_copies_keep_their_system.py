#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A copied pipe keeps its system, and a copy left open says so - COPY_ELEMENTS and
MIRROR_ELEMENTS run whole against a stand-in model, and the same lines in
COPY_ELEMENTS_BETWEEN_DOCUMENTS and CREATE_SIMILAR run alone.

    python tests/test_copies_keep_their_system.py             # this repository
    python tests/test_copies_keep_their_system.py <folder>    # another copy of it

WHY THIS EXISTS
---------------
Rows 5b-2975, 5b-2976 and 5b-2977. In Revit 2024 a pipe joined in a system and copied
alone came out on System Type "Undefined" with no System Name, and nothing said so; pipes
copied without the fittings between them came out with open ends, and nothing said that
either; and RESHAPE_FLEX could take the insulation on a flex for what it is joined to.

HOW, AND WHAT IT CANNOT SAY
---------------------------
The stand-in Revit copies as it was seen to: a run marked `loses` comes out Undefined,
what was joined inside the set is joined again, what was outside is not, and insulation
answers on an end as a Reference connector. A system type that is set reads as set only
after Regenerate. A plain run copied whole (`kept later`) reads its system on its open ends
alone, because Revit merges it when the change is kept. What Revit itself does is NEEDS-CHECKING Group VT. Exits 3 when .NET is
absent or cannot build here, which is NOT a pass.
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

ROOT = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else RUNNER.ROOT


def card(name):
    with io.open(os.path.join(ROOT, "brain", "fragments", name, "impl", "any", "fragment.cs"), encoding="utf-8") as fh:
        return fh.read()


def between(text, first, last, otherwise):
    """The lines from the one holding `first` up to the one holding `last`, or `otherwise`."""
    if first not in text:
        return otherwise
    rest = text[text.index(first):]
    return rest[:rest.index(last)]


STAND_INS = r"""
namespace HeronCopies.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public enum StorageType { None, Integer, Double, String, ElementId }
    public enum BuiltInCategory { INVALID, OST_PipeCurves = 1, OST_PipeFitting, OST_PipeAccessory, OST_DuctFitting, OST_DuctAccessory, OST_MechanicalEquipment }
    public enum CheckoutStatus { NotOwned, OwnedByOtherUser }
    public static class WorksharingUtils
    {
        public static CheckoutStatus GetCheckoutStatus(Document doc, ElementId id, out string owner) { owner = ""; return CheckoutStatus.NotOwned; }
    }
    public enum BuiltInParameter { INVALID, ELEM_PARTITION_PARAM, RBS_PIPING_SYSTEM_TYPE_PARAM, RBS_DUCT_SYSTEM_TYPE_PARAM,
        WALL_BASE_CONSTRAINT, WALL_HEIGHT_TYPE, WALL_TOP_OFFSET, WALL_BASE_OFFSET, WALL_USER_HEIGHT_PARAM, RBS_START_LEVEL_PARAM,
        RBS_OFFSET_PARAM, LEVEL_PARAM, FLOOR_HEIGHTABOVELEVEL_PARAM, CEILING_HEIGHTABOVELEVEL_PARAM, ROOF_BASE_LEVEL_PARAM,
        ROOF_LEVEL_OFFSET_PARAM, ROOF_CONSTRAINT_LEVEL_PARAM, ROOF_CONSTRAINT_OFFSET_PARAM, FAMILY_BASE_LEVEL_PARAM,
        FAMILY_TOP_LEVEL_PARAM, FAMILY_TOP_LEVEL_OFFSET_PARAM, FAMILY_BASE_LEVEL_OFFSET_PARAM, INSTANCE_REFERENCE_LEVEL_PARAM,
        STRUCTURAL_BEAM_END0_ELEVATION, STRUCTURAL_BEAM_END1_ELEVATION, FAMILY_LEVEL_PARAM, INSTANCE_FREE_HOST_OFFSET_PARAM,
        INSTANCE_ELEVATION_PARAM }
    [Flags] public enum ConnectorType { Invalid = 0, End = 1, Curve = 2, Logical = 4, Reference = 8, Surface = 16, Physical = 19 }
    public enum WorksetKind { UserWorkset }
    public enum ViewFamily { Invalid, FloorPlan }
    public enum ViewType { Undefined, FloorPlan }

    public class ElementId
    {
        public static readonly ElementId InvalidElementId = new ElementId(-1);
        public readonly long Value;
        public ElementId(long value) { Value = value; }
        public ElementId(BuiltInCategory category) { Value = -2000000 - (long)category; }
        public override string ToString() { return Value.ToString(System.Globalization.CultureInfo.InvariantCulture); }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other).Value == Value; }
        public override int GetHashCode() { return Value.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public class XYZ
    {
        public readonly double X, Y, Z;
        public static readonly XYZ Zero = new XYZ(0, 0, 0), BasisX = new XYZ(1, 0, 0), BasisY = new XYZ(0, 1, 0), BasisZ = new XYZ(0, 0, 1);
        public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; }
        public double GetLength() { return Math.Sqrt(X * X + Y * Y + Z * Z); }
        public double DotProduct(XYZ o) { return X * o.X + Y * o.Y + Z * o.Z; }
        public double DistanceTo(XYZ o) { return (this - o).GetLength(); }
        public XYZ Normalize() { return this * (1 / GetLength()); }
        public XYZ Multiply(double by) { return this * by; }
        public static XYZ operator +(XYZ a, XYZ b) { return new XYZ(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static XYZ operator -(XYZ a, XYZ b) { return new XYZ(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static XYZ operator *(XYZ a, double by) { return new XYZ(a.X * by, a.Y * by, a.Z * by); }
        public static XYZ operator *(double by, XYZ a) { return a * by; }
    }
    public class Transform
    {
        public Func<XYZ, XYZ> Goes = p => p;
        public static Transform Identity { get { return new Transform(); } }
        public XYZ BasisX { get { return OfVector(XYZ.BasisX); } }
        public static Transform CreateTranslation(XYZ by) { return new Transform { Goes = p => p + by }; }
        public static Transform CreateRotationAtPoint(XYZ axis, double angle, XYZ at)
        {
            return new Transform { Goes = p => new XYZ(at.X + (p.X - at.X) * Math.Cos(angle) - (p.Y - at.Y) * Math.Sin(angle),
                at.Y + (p.X - at.X) * Math.Sin(angle) + (p.Y - at.Y) * Math.Cos(angle), p.Z) };
        }
        public Transform Multiply(Transform first) { var after = Goes; return new Transform { Goes = p => after(first.Goes(p)) }; }
        public XYZ OfPoint(XYZ p) { return Goes(p); }
        public XYZ OfVector(XYZ v) { return Goes(v) - Goes(XYZ.Zero); }
    }
    public class Plane
    {
        public XYZ Normal, Origin;
        public static Plane CreateByNormalAndOrigin(XYZ normal, XYZ origin) { return new Plane { Normal = normal, Origin = origin }; }
    }
    public class BoundingBoxXYZ { public XYZ Min, Max; }
    public class Curve
    {
        public XYZ[] Ends;
        public bool IsBound { get { return true; } }
        public XYZ GetEndPoint(int end) { return Ends[end]; }
        public Transform ComputeDerivatives(double at, bool normalized)
        {
            var way = Ends[1] - Ends[0];
            return new Transform { Goes = p => new XYZ(p.X * way.X, p.X * way.Y, p.X * way.Z) };
        }
    }
    public class Line : Curve
    {
        public static Line CreateBound(XYZ a, XYZ b) { return new Line { Ends = new[] { a, b } }; }
    }
    public class ElementArray : List<Element> { }
    public class Location { }
    public class LocationPoint : Location { public XYZ Point; }
    public class LocationCurve : Location
    {
        public Curve Curve;
        public ElementArray get_ElementsAtJoin(int end) { return new ElementArray(); }
    }
    public class Category { public string Name = "Pipes"; public ElementId Id = new ElementId(BuiltInCategory.OST_PipeCurves); }
    public class Parameter
    {
        public Element On;
        public BuiltInParameter Which;
        public bool IsReadOnly { get { return On.ReadOnly; } }
        public bool HasValue { get { return true; } }
        public StorageType StorageType { get { var v = On.Values[Which]; return v is ElementId ? StorageType.ElementId : v is double ? StorageType.Double : StorageType.Integer; } }
        public ElementId AsElementId() { return (ElementId)On.Values[Which]; }
        public double AsDouble() { return (double)On.Values[Which]; }
        public int AsInteger() { return (int)On.Values[Which]; }
        public bool Set(ElementId value)
        {
            if (Which == BuiltInParameter.RBS_PIPING_SYSTEM_TYPE_PARAM || Which == BuiltInParameter.RBS_DUCT_SYSTEM_TYPE_PARAM) ((MEPCurve)On).Put(value);
            else On.Values[Which] = value;
            return true;
        }
        public bool Set(double value) { On.Values[Which] = value; return true; }
        public bool Set(int value) { On.Values[Which] = value; return true; }
    }
    public class ElementFilter { }
    public class ElementIsElementTypeFilter : ElementFilter { public ElementIsElementTypeFilter(bool inverted) { } }
    public class Element
    {
        // DEAD: held from before a step that was taken back. Revit answers "The referenced object is not valid".
        public bool Dead;
        private ElementId _id;
        public ElementId Id { get { Alive(); return _id; } set { _id = value; } }
        public void Alive() { if (Dead) throw new InvalidOperationException("The referenced object is not valid"); }
        public bool IsValidObject { get { return !Dead; } }
        public Element Again() { return (Element)MemberwiseClone(); }
        // A fitting on no system: a run joined to it takes no system type, without a word.
        public bool NoSystem, WillNotJoin;
        // WAITS: a copy Revit gives its system only when the change is kept. Until then each open
        // end has one of this type, and nothing else of the run reads any or takes any.
        public ElementId Waits;
        public ElementId LevelId = ElementId.InvalidElementId;
        public string Name = "";
        public Document Document;
        public Location Location;
        public Category Category = new Category();
        public bool ReadOnly, Pinned, Loses, Stubborn, Refuses;
        public Dictionary<BuiltInParameter, object> Values = new Dictionary<BuiltInParameter, object>();
        public List<Connector> Ends = new List<Connector>();
        public Element Insulation;
        public virtual ElementId GetTypeId() { return new ElementId(7); }
        public Parameter get_Parameter(BuiltInParameter which) { Alive(); return Values.ContainsKey(which) ? new Parameter { On = this, Which = which } : null; }
        public IList<ElementId> GetDependentElements(ElementFilter filter) { return new List<ElementId>(); }
        public BoundingBoxXYZ get_BoundingBox(View view)
        {
            var at = Points();
            return new BoundingBoxXYZ { Min = new XYZ(at.Min(p => p.X), at.Min(p => p.Y), at.Min(p => p.Z)),
                                        Max = new XYZ(at.Max(p => p.X), at.Max(p => p.Y), at.Max(p => p.Z)) };
        }
        public XYZ[] Points()
        {
            var curve = Location as LocationCurve;
            return curve != null ? curve.Curve.Ends : new[] { ((LocationPoint)Location).Point };
        }
        public void Move(Func<XYZ, XYZ> goes)
        {
            var curve = Location as LocationCurve;
            if (curve != null) curve.Curve = Line.CreateBound(goes(curve.Curve.Ends[0]), goes(curve.Curve.Ends[1]));
            else ((LocationPoint)Location).Point = goes(((LocationPoint)Location).Point);
            foreach (var end in Ends) end.At = goes(end.At);
        }
    }
    public class ConnectorSet : List<Connector> { }
    public class ConnectorManager { public ConnectorSet Connectors = new ConnectorSet(); }
    public class Connector
    {
        public Element Owner;
        public ConnectorType ConnectorType = ConnectorType.End;
        public List<Connector> Refs = new List<Connector>();
        public XYZ At;
        public int Id { get { Owner.Alive(); return Owner.Ends.IndexOf(this); } }
        public Element MEPSystem
        {
            get
            {
                Owner.Alive();
                if (Owner.Waits != null) return IsConnected || Owner is FamilyInstance ? null : new MEPSystem { Kind = Owner.Waits };
                var run = Owner as MEPCurve;
                if (run != null) return run.MEPSystem;
                if (Owner.NoSystem) return null;
                return Owner.Ends.SelectMany(e => e.Refs).Select(e => e.Owner).OfType<MEPCurve>().Where(e => !(e is InsulationLiningBase))
                    .Select(e => e.MEPSystem).FirstOrDefault(s => s != null) ?? new MEPSystem();
            }
        }
        public bool IsConnectedTo(Connector other) { Owner.Alive(); return Refs.Contains(other); }
        public void DisconnectFrom(Connector other)
        {
            Owner.Alive(); other.Owner.Alive();
            if (!Refs.Remove(other) || !other.Refs.Remove(this)) throw new InvalidOperationException("not connected");
            Owner.Document.Opened++;
        }
        // The fitting takes the run's system once no run without one is joined to it.
        public void ConnectTo(Connector other)
        {
            Owner.Alive(); other.Owner.Alive();
            if (Owner.WillNotJoin || other.Owner.WillNotJoin) return;
            World.Join(this, other);
            foreach (var one in new[] { Owner, other.Owner })
                if (!one.Ends.SelectMany(e => e.Refs).Select(r => r.Owner).OfType<MEPCurve>().Any(run => !(run is InsulationLiningBase) && run.MEPSystem == null))
                    one.NoSystem = false;
        }
        public XYZ Origin { get { if ((ConnectorType & ConnectorType.Physical) == 0) throw new InvalidOperationException("no position"); return At; } }
        public ConnectorSet AllRefs { get { Owner.Alive(); var all = new ConnectorSet(); all.AddRange(Refs); return all; } }
        public bool IsConnected { get { return Refs.Any(r => (r.ConnectorType & ConnectorType.Physical) != 0); } }
    }
    public class HostObject : Element { }
    public class MEPCurve : HostObject
    {
        public ConnectorManager ConnectorManager { get { Alive(); var m = new ConnectorManager(); m.Connectors.AddRange(Ends); return m; } }
        public BuiltInParameter Slot { get { return this is Pipe || this is FlexPipe ? BuiltInParameter.RBS_PIPING_SYSTEM_TYPE_PARAM : BuiltInParameter.RBS_DUCT_SYSTEM_TYPE_PARAM; } }
        public Element MEPSystem
        {
            get
            {
                Alive();
                if (Waits != null) return null;
                return !Values.ContainsKey(Slot) || (ElementId)Values[Slot] == ElementId.InvalidElementId ? null : new MEPSystem { Kind = (ElementId)Values[Slot] };
            }
        }
        // Taken by the whole run it is joined to, and read only after Regenerate. One given it
        // twice before that reads Undefined until it is given it once more, settled.
        public void Put(ElementId type)
        {
            Alive();
            if (Stubborn) throw new InvalidOperationException("Revit says no");
            if (Refuses || Waits != null || Ends.SelectMany(e => e.Refs).Any(r => r.Owner.NoSystem)) return;
            if (Document.Pending.ContainsKey(this)) { Document.Pending[this] = ElementId.InvalidElementId; return; }
            var seen = new HashSet<Element> { this };
            var next = new Queue<Element>(seen);
            while (next.Count > 0)
                foreach (var other in next.Dequeue().Ends.SelectMany(e => e.Refs).Where(r => (r.ConnectorType & ConnectorType.Physical) != 0))
                    if (seen.Add(other.Owner)) next.Enqueue(other.Owner);
            foreach (var run in seen.OfType<MEPCurve>()) Document.Pending[run] = type;
        }
    }
    public class Pipe : MEPCurve { public void SetSystemType(ElementId type) { Put(type); } }
    public class Duct : MEPCurve { public void SetSystemType(ElementId type) { Put(type); } }
    public class FlexPipe : MEPCurve { }
    public class FlexDuct : MEPCurve { }
    public class InsulationLiningBase : MEPCurve { }
    public class FabricationPart : Element { public ConnectorManager ConnectorManager { get { return new ConnectorManager(); } } }
    public class MEPSystem : Element
    {
        public ElementId Kind = ElementId.InvalidElementId;
        public override ElementId GetTypeId() { return Kind; }
        public void ChangeTypeId(ElementId type) { Kind = type; }
    }
    public class PipingSystem : MEPSystem { }
    public class MechanicalSystem : MEPSystem { }
    public class MEPSystemType : Element { }
    public class PipingSystemType : MEPSystemType { }
    public class MechanicalSystemType : MEPSystemType { }
    // Taken back, every element is another object with its old state, and those held are dead.
    public class SubTransaction : IDisposable
    {
        readonly Document _doc;
        List<Element> _was;
        public SubTransaction(Document doc) { _doc = doc; }
        public void Start() { _was = Copied(_doc.Model); }
        public void Commit() { _was = null; }
        public void RollBack() { foreach (var each in _doc.Model) each.Dead = true; _doc.Model = _was; _doc.Pending.Clear(); _was = null; _doc.TakenBack++; }
        public void Dispose() { if (_was != null) RollBack(); }
        static List<Element> Copied(List<Element> model)
        {
            var twin = model.ToDictionary(e => e, e => e.Again());
            foreach (var pair in twin)
            {
                pair.Value.Values = new Dictionary<BuiltInParameter, object>(pair.Key.Values);
                pair.Value.Ends = pair.Key.Ends.Select(e => new Connector { Owner = pair.Value, At = e.At, ConnectorType = e.ConnectorType }).ToList();
            }
            foreach (var pair in twin)
                for (var i = 0; i < pair.Key.Ends.Count; i++)
                    foreach (var other in pair.Key.Ends[i].Refs)
                        pair.Value.Ends[i].Refs.Add(twin.ContainsKey(other.Owner) ? twin[other.Owner].Ends[other.Owner.Ends.IndexOf(other)] : other);
            return model.Select(e => twin[e]).ToList();
        }
    }
    public class MEPModel { public ConnectorManager ConnectorManager; }
    public class FamilyInstance : Element
    {
        public Element Host, SuperComponent;
        public MEPModel MEPModel { get { Alive(); var m = new ConnectorManager(); m.Connectors.AddRange(Ends); return Ends.Count == 0 ? null : new MEPModel { ConnectorManager = m }; } }
    }
    public class CurtainGrid { public ICollection<ElementId> GetPanelIds() { return new List<ElementId>(); } public ICollection<ElementId> GetMullionIds() { return new List<ElementId>(); } }
    public class Wall : HostObject { public double Width = 1; public CurtainGrid CurtainGrid; }
    public class Floor : HostObject { }
    public class Ceiling : HostObject { }
    public class FootPrintRoof : HostObject { }
    public class ExtrusionRoof : HostObject { }
    public class Mullion : FamilyInstance { }
    public class Panel : FamilyInstance { }
    public class Level : Element { public double Elevation; }
    public class View : Element { public bool IsTemplate; public ViewType ViewType = ViewType.FloorPlan; public Level GenLevel; }
    public class ViewPlan : View { public static ViewPlan Create(Document doc, ElementId type, ElementId level) { throw new NotImplementedException(); } }
    public class ViewFamilyType : Element { public ViewFamily ViewFamily; }
    public class WorksetId
    {
        public static readonly WorksetId InvalidWorksetId = new WorksetId();
    }
    public class Workset { public WorksetId Id; public string Name; public bool IsOpen; }
    public class WorksetTable
    {
        public WorksetId GetActiveWorksetId() { return WorksetId.InvalidWorksetId; }
        public void SetActiveWorksetId(WorksetId id) { }
        public Workset GetWorkset(WorksetId id) { return null; }
    }
    public class FilteredWorksetCollector
    {
        public FilteredWorksetCollector(Document doc) { }
        public FilteredWorksetCollector OfKind(WorksetKind kind) { return this; }
        public IList<Workset> ToWorksets() { return new List<Workset>(); }
    }
    public class CopyPasteOptions { }
    public class Document
    {
        public List<Element> Model = new List<Element>();
        public Dictionary<MEPCurve, ElementId> Pending = new Dictionary<MEPCurve, ElementId>();
        public int Rebuilt, Opened, TakenBack;
        public bool IsWorkshared { get { return false; } }
        public WorksetTable GetWorksetTable() { return new WorksetTable(); }
        public WorksetId GetWorksetId(ElementId id) { return WorksetId.InvalidWorksetId; }
        public Element GetElement(ElementId id) { return Model.FirstOrDefault(e => e.Id == id); }
        public void Regenerate()
        {
            Rebuilt++;
            foreach (var one in Pending) one.Key.Values[one.Key.Slot] = one.Value;
            Pending.Clear();
        }
        public void Delete(ElementId id) { Model.RemoveAll(e => e.Id == id); }
        public T Add<T>(T element, long id) where T : Element { element.Id = new ElementId(id); element.Document = this; Model.Add(element); return element; }
    }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private IEnumerable<Element> _found;
        public FilteredElementCollector(Document doc) { _found = doc.Model; }
        public FilteredElementCollector OfClass(Type type) { _found = _found.Where(e => type.IsInstanceOfType(e)); return this; }
        public IEnumerator<Element> GetEnumerator() { return _found.ToList().GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
    public static class ElementTransformUtils
    {
        // What the copy of a run marked JoinsTo is joined to, that was in the model before.
        public static Element JoinsTo;
        static ICollection<ElementId> Copy(Document from, ICollection<ElementId> ids, Document to, Func<XYZ, XYZ> goes, ElementId level)
        {
            var made = new Dictionary<Element, Element>();
            foreach (var one in ids.Select(id => from.GetElement(id)))
            {
                var copy = (Element)Activator.CreateInstance(one.GetType());
                to.Add(copy, 1000 + to.Model.Count);
                copy.Name = one.Name;
                copy.Stubborn = one.Stubborn;
                copy.WillNotJoin = one.WillNotJoin;
                copy.NoSystem = one.Loses && one is FamilyInstance;
                copy.Category = one.Category;
                if (World.Keeps != null) copy.Waits = to.Model.Where(e => e is PipingSystemType).First(e => e.Name == World.Keeps).Id;
                copy.ReadOnly = one.ReadOnly;
                foreach (var held in one.Values) copy.Values[held.Key] = held.Value;
                var at = one.Points();
                copy.Location = one.Location is LocationCurve ? new LocationCurve { Curve = Line.CreateBound(at[0], at[1]) }
                    : (Location)new LocationPoint { Point = at[0] };
                foreach (var end in one.Ends) copy.Ends.Add(new Connector { Owner = copy, At = end.At, ConnectorType = end.ConnectorType });
                if (one.Insulation != null) World.Insulate(copy);
                copy.Move(goes);
                var run = copy as MEPCurve;
                if (run != null && (one.Loses || from != to) && !(World.Keeps != null && one.Id.Value == 101 && from == to)) copy.Values[run.Slot] = ElementId.InvalidElementId;
                if (level != null) copy.Values[BuiltInParameter.RBS_START_LEVEL_PARAM] = level;
                made[one] = copy;
            }
            foreach (var pair in made)
                for (var i = 0; i < pair.Key.Ends.Count; i++)
                    foreach (var other in pair.Key.Ends[i].Refs.Where(r => made.ContainsKey(r.Owner)))
                        pair.Value.Ends[i].Refs.Add(made[other.Owner].Ends[other.Owner.Ends.IndexOf(other)]);
            if (JoinsTo != null) World.Join(made.Values.First().Ends[0], JoinsTo.Ends[0]);
            // Never in the order they were given.
            return made.Values.Select(e => e.Id).Reverse().ToList();
        }
        public static ICollection<ElementId> CopyElements(Document doc, ICollection<ElementId> ids, XYZ by) { return Copy(doc, ids, doc, p => p + by, null); }
        public static ICollection<ElementId> CopyElements(View from, ICollection<ElementId> ids, View to, Transform more, CopyPasteOptions options)
        {
            var rise = to.GenLevel.Elevation - from.GenLevel.Elevation;
            return Copy(from.Document, ids, to.Document, p => more.OfPoint(p) + new XYZ(0, 0, rise), to.GenLevel.Id);
        }
        public static ICollection<ElementId> CopyElements(Document from, ICollection<ElementId> ids, Document to, Transform goes, CopyPasteOptions options)
        { return Copy(from, ids, to, goes.OfPoint, null); }
        public static IList<ElementId> MirrorElements(Document doc, ICollection<ElementId> ids, Plane plane, bool copies)
        {
            Func<XYZ, XYZ> goes = p => p - 2 * plane.Normal.DotProduct(p - plane.Origin) * plane.Normal;
            if (copies) return Copy(doc, ids, doc, goes, null).ToList();
            foreach (var id in ids) doc.GetElement(id).Move(goes);
            return new List<ElementId>();
        }
        public static void MoveElements(Document doc, ICollection<ElementId> ids, XYZ by) { foreach (var id in ids) doc.GetElement(id).Move(p => p + by); }
        public static void RotateElements(Document doc, ICollection<ElementId> ids, Line axis, double angle)
        {
            var turn = Transform.CreateRotationAtPoint(XYZ.BasisZ, angle, axis.GetEndPoint(0));
            foreach (var id in ids) doc.GetElement(id).Move(turn.OfPoint);
        }
    }
    // What a case is made of.
    public static class World
    {
        // The system type the open ends of a copy read while the change is not kept.
        public static string Keeps;
        public static void Join(Connector a, Connector b) { a.Refs.Add(b); b.Refs.Add(a); }
        public static void Insulate(Element run)
        {
            run.Insulation = new InsulationLiningBase { Id = new ElementId(5000 + run.Id.Value), Document = run.Document };
            foreach (var end in run.Ends)
                end.Refs.Insert(0, new Connector { Owner = run.Insulation, ConnectorType = ConnectorType.Reference });
        }
    }
}
"""

PROGRAM = r"""
namespace HeronCopies
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronCopies.Stand;

    public static class Program
    {
        static Tuple<List<ElementId>, List<string>, string> CopyElements(Document doc, IList<Element> elements, XYZ offset, string toLevels,
            string turnDegrees, string turnCentreMm, string toWorkset, int count, string spacingMm, string sweepDegrees)
        {
            %(copyDeclares)s
#line 1 "copy-elements/fragment.cs"
%(copy)s
#line default
            return Tuple.Create(copies, findings, refused);
        }
        static Tuple<List<ElementId>, List<string>, string> Mirror(Document doc, IList<Element> elements, XYZ planeFrom, XYZ planeTo, bool asCopy)
        {
#line 1 "mirror-elements/fragment.cs"
%(mirror)s
#line default
            return Tuple.Create(copies, findings, refused);
        }
        static Tuple<List<ElementId>, List<string>, string> Between(Document doc, Document source, List<ElementId> picked, XYZ offset, Transform placed)
        {
            string refusal = null;
            var labels = false;
            var lines = new List<string>();
            var copiedIds = ElementTransformUtils.CopyElements(source, picked, doc, Transform.CreateTranslation(offset).Multiply(placed),
                new CopyPasteOptions()).ToList();
#line 1 "copy-elements-between-documents/fragment.cs (its part)"
%(between)s
#line default
            return Tuple.Create(copiedIds, lines, refusal);
        }
        static Tuple<List<ElementId>, List<string>, string> Similar(Document doc, Element original)
        {
            Action rebuild = doc.Regenerate;
            var ids = ElementTransformUtils.CopyElements(doc, new List<ElementId> { original.Id }, new XYZ(0, 9, 0)).ToList();
#line 1 "create-similar/fragment.cs (its part)"
%(similar)s
#line default
            var said = keepSystem(doc.GetElement(ids[0]));
            return Tuple.Create(ids, new List<string> { said.Key + " " + said.Value }, (string)null);
        }
        static Tuple<List<ElementId>, List<string>, string> SetType(Document doc, IList<Element> elements, MEPSystemType systemType)
        {
#line 1 "set-mep-system-type/fragment.cs"
%(set)s
#line default
            return Tuple.Create(changedIds, findings, refused == "" ? null : refused);
        }
        static string Partner(Connector end)
        {
#line 1 "reshape-flex/fragment.cs (its part)"
%(partner)s
#line default
            var found = partnerOf(end, end.Owner.Id);
            return found == null ? "" : found.Owner.Id.ToString();
        }

        static readonly ElementId Supply = new ElementId(901), Return = new ElementId(902), Undefined = ElementId.InvalidElementId;

        static T Run<T>(Document doc, long id, double x1, double y1, double x2, double y2, ElementId system) where T : MEPCurve, new()
        {
            var run = doc.Add(new T { Name = "Standard" }, id);
            run.Location = new LocationCurve { Curve = Line.CreateBound(new XYZ(x1, y1, 1), new XYZ(x2, y2, 1)) };
            run.Values[run.Slot] = system;
            run.Values[BuiltInParameter.RBS_START_LEVEL_PARAM] = new ElementId(11);
            run.Values[BuiltInParameter.RBS_OFFSET_PARAM] = 1.0;
            foreach (var at in run.Points()) run.Ends.Add(new Connector { Owner = run, At = at });
            return run;
        }

        public static int Main(string[] args)
        {
            foreach (var name in args[0].Split('|'))
            {
                ElementTransformUtils.JoinsTo = null;
                World.Keeps = !name.Contains("kept later") ? null : name.Contains("another") ? "Hydronic Return" : "Hydronic Supply";
                Func<string, bool> has = word => name.Contains(word);
                var doc = new Document();
                doc.Add(new PipingSystemType { Name = "Hydronic Supply" }, 901);
                doc.Add(new PipingSystemType { Name = "Hydronic Return" }, 902);
                foreach (var n in new[] { 1, 2 })
                {
                    var level = doc.Add(new Level { Name = "Level " + n, Elevation = (n - 1) * 12 }, 10 + n);
                    doc.Add(new ViewPlan { GenLevel = level }, 20 + n);
                }
                // Pipe 101, then elbow 103, then pipe 102 up from it. The far ends are free.
                Element first = has("flex") ? Run<FlexPipe>(doc, 101, 0, 0, 10, 0, Supply)
                    : has("duct") ? (Element)Run<Duct>(doc, 101, 0, 0, 10, 0, Supply) : Run<Pipe>(doc, 101, 0, 0, 10, 0, Supply);
                var second = Run<Pipe>(doc, 102, 11, 1, 11, 11, has("two systems") ? Return : Supply);
                first.Loses = second.Loses = !has("duct");
                first.Stubborn = has("stubborn");
                if (has("undefined")) first.Values[((MEPCurve)first).Slot] = Undefined;
                var elbow = doc.Add(new FamilyInstance { Location = new LocationPoint { Point = new XYZ(11, 0, 1) } }, 103);
                elbow.Ends.Add(new Connector { Owner = elbow, At = first.Points()[1] });
                elbow.Ends.Add(new Connector { Owner = elbow, At = second.Points()[0] });
                elbow.Category = new Category { Name = "Pipe Fittings", Id = new ElementId(BuiltInCategory.OST_PipeFitting) };
                if (has("insulated")) World.Insulate(first);
                // A LOOP: a second elbow joins the far ends, and Revit's copy of it all has no system.
                var corner = doc.Add(new FamilyInstance { Location = new LocationPoint { Point = new XYZ(0, 11, 1) }, Category = elbow.Category }, 106);
                corner.Ends.Add(new Connector { Owner = corner, At = first.Points()[0] });
                corner.Ends.Add(new Connector { Owner = corner, At = second.Points()[1] });
                if (has("loop"))
                {
                    World.Join(first.Ends[0], corner.Ends[0]);
                    if (!has("pump")) World.Join(second.Ends[1], corner.Ends[1]);
                    elbow.Loses = corner.Loses = true;
                    corner.WillNotJoin = has("will not join");
                }
                World.Join(first.Ends[1], elbow.Ends[0]);
                World.Join(second.Ends[0], elbow.Ends[1]);
                if (has("joins")) { ElementTransformUtils.JoinsTo = Run<Pipe>(doc, 104, 0, 50, 0, 60, Return); }
                // A run of three: 101, elbow, 102, elbow, 108. The one in the middle has no open end.
                var last = Run<Pipe>(doc, 108, 10, 12, 0, 12, Supply);
                last.Loses = true;
                if (has("run of 3")) { World.Join(second.Ends[1], corner.Ends[1]); corner.Ends[0].At = last.Ends[0].At; World.Join(last.Ends[0], corner.Ends[0]); }
                var wall = doc.Add(new Wall { Name = "Wall", Location = new LocationCurve { Curve = Line.CreateBound(new XYZ(0, 30, 0), new XYZ(9, 30, 0)) } }, 105);

                var set = has("wall") ? new List<Element> { wall } : has("loop") ? new List<Element> { first, elbow, second, corner }
                    : has("run of 3") ? new List<Element> { first, elbow, second, corner, last }
                    : has("whole") ? new List<Element> { first, elbow, second }
                    : has("two") ? new List<Element> { first, second } : new List<Element> { first };
                var target = doc;
                var before = doc.Rebuilt;
                Tuple<List<ElementId>, List<string>, string> got;
                try
                {
                    if (name.StartsWith("set"))
                    {
                        // The state Revit leaves a copied loop in; a pump at its corner has pipe 107 on its other side.
                        if (has("loop"))
                        {
                            foreach (var run in new[] { first, second }) run.Values[((MEPCurve)run).Slot] = Undefined;
                            elbow.NoSystem = corner.NoSystem = true;
                        }
                        var third = Run<Pipe>(doc, 107, 0, 1, 0, 9, Undefined);
                        if (has("pump"))
                        {
                            corner.Category = new Category { Name = "Mechanical Equipment", Id = new ElementId(BuiltInCategory.OST_MechanicalEquipment) };
                            World.Join(third.Ends[0], corner.Ends[1]);
                        }
                        if (has("in a system")) first.Refuses = true;
                        if (has("one of")) set = new List<Element> { first };
                        if (has("fitting")) set = new List<Element> { elbow };
                        var type = (MEPSystemType)doc.GetElement(has("the same") ? Supply : Return);
                        if (has("air type")) type = doc.Add(new MechanicalSystemType { Name = "Exhaust Air" }, 903);
                        var done = SetType(doc, set, type);
                        got = Tuple.Create(new List<ElementId> { new ElementId(101), new ElementId(102), new ElementId(107) }, done.Item2, done.Item3);
                    }
                    else if (name.StartsWith("mirror")) got = Mirror(doc, set, new XYZ(0, -5, 0), new XYZ(10, -5, 0), !has("in place"));
                    else if (name.StartsWith("between"))
                    {
                        target = new Document();
                        if (!has("no type")) target.Add(new PipingSystemType { Name = "Hydronic Supply" }, 77);
                        target.Add(new PipingSystemType { Name = "Hydronic Return" }, 78);
                        got = Between(target, doc, set.Select(e => e.Id).ToList(), new XYZ(3, 0, 0),
                            Transform.CreateRotationAtPoint(XYZ.BasisZ, 0.4, new XYZ(5, 5, 0)));
                    }
                    else if (name.StartsWith("similar")) got = Similar(doc, first);
                    else if (name.StartsWith("partner")) got = Tuple.Create(new List<ElementId>(), new List<string> { Partner(first.Ends[has("free") ? 0 : 1]) }, (string)null);
                    else got = CopyElements(doc, set, has("round") || has("level") ? XYZ.Zero : new XYZ(0, 40, 0), has("level") ? "Level 2" : "",
                        has("turned") ? "30" : "", has("round") || has("turned") ? "15000, 0" : "", "active", has("round") || has("three") ? 3 : 2,
                        "none", has("round") ? "360" : "none");
                    Console.WriteLine(JsonSerializer.Serialize(new Dictionary<string, object> {
                        { "systems", got.Item1.Select(id => target.GetElement(id)).OfType<MEPCurve>().OrderBy(e => e.Id.Value)
                            .Select(e => ((ElementId)e.Values[e.Slot]).Value) },
                        { "copies", got.Item1.Count }, { "findings", got.Item2 }, { "refused", got.Item3 }, { "rebuilt", doc.Rebuilt - before },
                        { "opened", target.Opened }, { "takenBack", target.TakenBack },
                        { "joints", target.Model.Where(e => e.Id.Value >= (name.StartsWith("set") ? 0 : 1000)).SelectMany(e => e.Ends).Sum(e => e.Refs.Count(r => (r.ConnectorType & ConnectorType.Physical) != 0)) / 2 },
                        { "old", ((ElementId)first.Values[((MEPCurve)first).Slot]).Value } }));
                }
                catch (Exception ex) { Console.WriteLine(JsonSerializer.Serialize(new Dictionary<string, object> { { "threw", ex.ToString() } })); }
            }
            return 0;
        }
    }
}
"""

SUPPLY, RETURN, UNDEFINED = 901, 902, -1
BACK = "1 copied pipe(s) had lost their system in Revit's copy and were set back to 'Hydronic Supply'."

# the case: the systems of the copies, the words that must be said, the words that must not be
CASES = {
    "copy one": ([SUPPLY], [BACK, "1 of the copies have open ends (1), because the fittings between them"], []),
    "copy one insulated": ([SUPPLY], [BACK, "1 of the copies have open ends (1)"], []),
    "copy one flex": ([SUPPLY], ["1 copied flex pipe(s) had lost their system"], []),
    "copy one duct": ([SUPPLY], ["1 of the copies have open ends (1)"], ["lost their system"]),
    "copy one undefined": ([UNDEFINED], [], ["system", "guess"]),
    "copy one stubborn": ([UNDEFINED], ["1 copied pipe(s) are NOT on 'Hydronic Supply'", "Revit says no", "By hand: disconnect them"], ["set back", "SET_MEP"]),
    "copy one that joins": ([UNDEFINED], ["is joined to id 104"], ["set back"]),
    "copy two": ([SUPPLY, SUPPLY], ["2 copied pipe(s) had lost", "2 of the copies have open ends (2)"], []),
    "copy two systems": ([SUPPLY, RETURN], ["set back to 'Hydronic Supply'", "set back to 'Hydronic Return'"], ["guess"]),
    "copy two systems, three": ([SUPPLY, RETURN, SUPPLY, RETURN], ["2 copied pipe(s) had lost their system", "4 of the copies have open ends (4)"], []),
    "copy whole": ([SUPPLY, SUPPLY], ["2 copied pipe(s) had lost"], ["open ends"]),
    "copy two systems round": ([SUPPLY, RETURN, SUPPLY, RETURN], ["2 copied pipe(s) had lost", "open ends (4)"], ["guess"]),
    "copy two systems, level": ([SUPPLY, RETURN], ["set back to 'Hydronic Return'", "open ends (2)"], ["guess"]),
    "copy two systems, level, turned": ([SUPPLY, RETURN], ["set back to 'Hydronic Return'", "open ends (2)"], ["guess"]),
    # Joined pipes copied together (Revit 2024, 2026-12-28): a loop comes out with no system in it at all.
    "copy loop": ([SUPPLY, SUPPLY], ["2 copied pipe(s) had lost"], ["NOT on", "open ends"]),
    "copy loop, three": ([SUPPLY] * 4, ["4 copied pipe(s) had lost"], ["NOT on", "open ends"]),
    "copy loop that joins": ([UNDEFINED, UNDEFINED], ["2 copied one(s) read another system type", "is joined to id 104"], ["set back"]),
    "copy loop, will not join": ([UNDEFINED, UNDEFINED], ["2 copied pipe(s) are NOT on 'Hydronic Supply'", "would not join again",
                                 "They are as Revit copied them"], ["set back", "open ends", "could not be read"]),
    "copy loop, stubborn": ([UNDEFINED, UNDEFINED], ["2 copied pipe(s) are NOT on", "Revit says no"], ["set back", "open ends"]),
    # Revit merges the systems of a plain run only when the change is kept: until then a pipe of it reads
    # Undefined and refuses, and only the open ends of the run say what it is on.
    "copy whole, kept later": ([SUPPLY, UNDEFINED], [], ["system", "open ends"]),
    "copy run of 3, kept later": ([SUPPLY, UNDEFINED, UNDEFINED], [], ["system", "open ends"]),
    "copy run of 3, kept later on another": ([SUPPLY, UNDEFINED, UNDEFINED], ["2 copied pipe(s) are NOT on 'Hydronic Supply'"], ["set back"]),
    "mirror run of 3, kept later": ([SUPPLY, UNDEFINED, UNDEFINED], [], ["system", "open ends"]),
    "between run of 3, kept later": ([UNDEFINED] * 3, [], ["system", "open ends"]),
    "mirror loop": ([SUPPLY, SUPPLY], ["2 copied pipe(s) had lost"], ["NOT on", "open ends"]),
    "between loop": ([77, 77], ["2 copied pipe(s) had lost"], ["NOT on", "open ends"]),
    "set loop": ([RETURN, RETURN, UNDEFINED], ["2 changed and read back", "2 of them had no system at all, so their joints were opened"], ["NOT changed", "will not split"]),
    "set one of a loop": ([UNDEFINED, UNDEFINED, UNDEFINED], ["0 changed and read back", "Hand in these too: id 102"], ["will not split", "opened"]),
    "set loop, will not join": ([UNDEFINED, UNDEFINED, UNDEFINED], ["0 changed", "would not join again"], ["will not split", "were opened"]),
    "set loop at a pump": ([RETURN, RETURN, UNDEFINED], ["2 changed and read back"], ["Hand in"]),
    "set whole": ([RETURN, RETURN, UNDEFINED], ["2 changed and read back"], ["opened", "NOT changed"]),
    "set whole, the same": ([SUPPLY, SUPPLY, UNDEFINED], ["0 changed and read back, 2 already that type"], ["opened"]),
    "set one of, in a system": ([SUPPLY, SUPPLY, UNDEFINED], ["0 changed", "will not split"], ["opened", "Hand in"]),
    "set whole, air type": ([SUPPLY, SUPPLY, UNDEFINED], ["is a duct system type and this is a pipe"], ["opened"]),
    "copy wall": ([], [], ["copied", "open"]),
    "mirror one": ([SUPPLY], [BACK, "1 of the copies have open ends (1), because the fittings between them"], []),
    "mirror two systems": ([SUPPLY, RETURN], ["set back to 'Hydronic Supply'", "set back to 'Hydronic Return'"], []),
    "mirror one duct": ([SUPPLY], ["1 of the copies have open ends (1)"], ["system"]),
    "mirror wall": ([], [], ["system"]),
    "mirror whole in place": ([], [], ["system"]),
    "between one": ([77], [BACK, "1 of the copies have open ends (1)"], []),
    "between two systems": ([77, 78], ["set back to 'Hydronic Supply'", "set back to 'Hydronic Return'"], []),
    "between one, no type": ([UNDEFINED], ["This model has no pipe system type 'Hydronic Supply'"], ["set back"]),
    "similar one": ([SUPPLY], ["1 its system, lost in Revit's copy, set back to 'Hydronic Supply'"], []),
    "similar one flex": ([SUPPLY], ["1 its system"], []),
    "similar one duct": ([SUPPLY], ["0 "], ["system"]),
    "similar one that joins": ([UNDEFINED], ["-1 ITS SYSTEM TYPE IS NOT 'Hydronic Supply'", "it is joined to id 104"], ["set back"]),
    "similar one undefined": ([UNDEFINED], ["0 "], ["system"]),
    "similar one stubborn": ([UNDEFINED], ["-1 ITS SYSTEM TYPE IS NOT 'Hydronic Supply'", "Revit says no"], []),
    "partner flex insulated": ([], ["103"], []),
    "partner flex": ([], ["103"], []),
    "partner flex insulated, free": ([], [], ["5101"]),
}


def run(tfm, work):
    copy = card("copy-elements")
    partner = card("reshape-flex")
    parts = {
        "copy": copy,
        "copyDeclares": "" if "var findings" in copy else "var findings = new List<string>();",
        "mirror": card("mirror-elements"),
        "set": card("set-mep-system-type"),
        "between": between(card("copy-elements-between-documents"), "// ---- A COPY KEEPS ITS SYSTEM: begin",
                           "if (refusal != null) lines.Add(refusal);", ""),
        "similar": between(card("create-similar"), "// ---- KEEPS ITS SYSTEM: begin", "// ---- KEEPS ITS SYSTEM: end",
                           "Func<Element, KeyValuePair<int, string>> keepSystem = made => new KeyValuePair<int, string>(0, \"\");"),
        "partner": between(partner, "Func<Connector, ElementId, Connector> partnerOf", "Func<IList<XYZ>, double> polyLength", ""),
    }
    program = PROGRAM
    for name, text in parts.items():
        program = program.replace("%(" + name + ")s", text)
    for name, body in (("Program.cs", program), ("StandIns.cs", STAND_INS), ("HeronDelete.csproj", RUNNER.PROJECT % tfm)):
        with io.open(os.path.join(work, name), "w", encoding="utf-8") as fh:
            fh.write(body)
    out = os.path.join(work, "out")
    built = subprocess.run(["dotnet", "build", work, "-o", out, "--nologo", "-v", "q", "-m:1"],
                           stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    if built.returncode != 0:
        words = (built.stdout or b"").decode("utf-8", "replace")
        print("\n".join("    " + line for line in words.splitlines()[-25:]))
        if not RUNNER.against_the_code(words):
            raise RUNNER.CouldNotBuild()
        return None
    ran = subprocess.run(["dotnet", os.path.join(out, "HeronDelete.dll"), "|".join(CASES)],
                         stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    lines = (ran.stdout or b"").decode("utf-8", "replace").splitlines()
    if ran.returncode != 0 or len(lines) != len(CASES):
        print("\n".join("    " + line for line in lines[-25:]))
        return None
    return dict(zip(CASES, (json.loads(line) for line in lines)))


def main():
    print("a copied pipe keeps its system, and a copy left open says so - %s" % ROOT)
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-copies-")
    try:
        said = run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(said is not None, "the cards' C# builds and answers every case (%s)" % tfm):
        return 1

    for name, (systems, needed, never) in CASES.items():
        got = said[name]
        if "threw" in got:
            check(False, "%s: threw %s" % (name, got["threw"][:700]))
            continue
        words = "\n".join(got["findings"])
        # A refusal is for SET_MEP_SYSTEM_TYPE alone, when it changed none for a reason.
        refuses = name.startswith("set") and "0 changed" in words and "the same" not in name
        check((got["refused"] is not None) == bool(refuses) and got["systems"] == systems, "%s: the copies are on %s - %s %s" % (
            name, systems, got["systems"], got["refused"] or ""))
        check(all(each in words for each in needed) and not any(each in words for each in never), "%s: it says %r" % (name, words))
        if not name.startswith("set"):
            check(got["old"] == (UNDEFINED if "undefined" in name else SUPPLY), "%s: the original keeps its own" % name)
        if "loop" in name:
            sets = 2 if "three" in name else 1
            joints = 4 * sets
            check(got["joints"] == joints, "%s: every joint is there after it - %s of %s" % (name, got["joints"], joints))
            check((got["takenBack"] > 0) == ("will not" in name or "stubborn" in name), "%s: taken back %s time(s)" % (name, got["takenBack"]))
        elif "another" not in name:
            check(got["opened"] == 0, "%s: no joint is opened" % name)
    check(said["copy wall"].get("rebuilt") == 0, "a copy with no duct or pipe in it is version 7's, with nothing more asked of Revit")

    begin, end = "// ---- SET WITH THE JOINTS OPEN: begin", "// ---- SET WITH THE JOINTS OPEN: end"
    same = [between(card(each), begin, end, "") for each in ("copy-elements", "set-mep-system-type")]
    check(same[0] and same[0] == same[1], "the joints are opened by the same lines in the copying cards and SET_MEP_SYSTEM_TYPE")
    begin, end = "// ---- A COPY KEEPS ITS SYSTEM: begin", "// ---- A COPY KEEPS ITS SYSTEM: end"
    same = [between(card(each), begin, end, "") for each in ("copy-elements", "mirror-elements", "copy-elements-between-documents")]
    check(same[0] and same.count(same[0]) == 3, "the three cards hold the same lines, so one repaired is all repaired")

    print()
    if RUNNER.FAILURES:
        print("FAILED  %d check(s)" % len(RUNNER.FAILURES))
        return 1
    print("PASS    %d cases" % len(CASES))
    return 0


if __name__ == "__main__":
    sys.exit(main())
