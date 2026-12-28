#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A branch gets its tee on a main that is there, a split run is described, a fall
is read and typed as a modeller writes it, a circuit is given its number.

    python tests/test_tees_falls_and_circuits.py [a tree to test instead of this one]

Exits 0 on a pass, 1 on a failure, 3 when it could not run (no .NET SDK) - 3 is
NOT a pass (tests/README.md).

WHY THIS EXISTS
---------------
Rows 5b-2950, 5b-2951, 5b-2953 to 5b-2956 and 5b-2958 to 5b-2961: an electrical and
drainage job on Revit 2024. A pipe type with a tee and no takeoff could get no
branch on a main that was drawn already; a split did not say which id is which
piece; a circuit was "numbered <unnamed>"; a fall of 1 in 100 was judged flatter
than 1 %; "1%" could not be typed, and 0.01 was read as 1 in 0.01 with no word
on it. Two branches from opposite sides of one main were given a union over that
main and called fitted; a branch on a cable tray was asked for a tap Revit does
not have; the two far ends of one run, metres apart, were named as a gap. A run in
a group was cut in one copy of the group and not in the others (row 5b-2964).

HOW IT RUNS WITHOUT REVIT
-------------------------
Each card's C# is compiled AS IT IS against small stand-ins for the runs, their
connectors, fittings and circuits, and run on made scenes. What it cannot see:
Revit itself - whether NewTeeFitting takes the two halves BreakCurve left, how
much of each a real tee family uses, and what insulation and tags do at a cut.
That is owed: NEEDS-CHECKING Group VS.

Row 5b-3099: a family just loaded and never placed is a part Revit has not switched on,
and it refuses every fitting of one with "failed to insert union". The stand-in refuses
as Revit does, and a step taken back puts the part back to sleep. FIT_MEP_JOINTS is run on
it; so is the end of SET_ROUTING_PREFERENCE, the part of it that looks at the new part. The
other cards that ask for a fitting hold the same block word for word, and WHERE they call
it is read as text (OFFSET_MEP_SECTION is run in test_offset_is_whole.py). Group VY.

The arms of CONNECT_AIR_TERMINALS on a drain are read as text here: the card
needs far more of Revit than a stand-in can honestly give.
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
ROOT = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else os.path.dirname(HERE)

_spec = importlib.util.spec_from_file_location("heron_delete_reply", os.path.join(HERE, "test_delete_reply.py"))
RUNNER = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(RUNNER)
check = RUNNER.check

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")

CARDS = ("fit-mep-joints", "split-mep-run", "measure-mep-slope", "set-mep-slope", "create-mep-system")


def raw(card):
    path = os.path.join(ROOT, "brain", "fragments", card, "impl", "any", "fragment.cs")
    with io.open(path, encoding="utf-8-sig") as fh:
        return fh.read()


STAND_INS = r"""
namespace HeronTees.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public enum BuiltInCategory { INVALID = -1, OST_DuctFitting = -10, OST_PipeFitting = -11, OST_CableTrayFitting = -12, OST_ConduitFitting = -13, OST_MechanicalEquipment = -14, OST_PipeCurves = -15 }
    public enum BuiltInParameter { INVALID = -1, ALL_MODEL_INSTANCE_COMMENTS = -20, FAMILY_CONTENT_PART_TYPE = -21, RBS_PIPE_SLOPE = -22, ALL_MODEL_MARK = -23 }
    public enum PartType { Tee, TapPerpendicular, TapAdjustable, SpudPerpendicular, SpudAdjustable, Elbow, Cross }
    public enum ConnectorType { End, Curve, Logical }
    public enum ConnectorProfileType { Round, Rectangular, Oval, Invalid }
    public enum Domain { DomainPiping, DomainHvac, DomainElectrical }
    public enum StructuralType { NonStructural }
    public enum RoutingPreferenceRuleGroupType { Undefined = -1, Segments, Caps, Elbows, Junctions, Crosses, Transitions, Unions, TransitionsRectangularToRound, TransitionsRectangularToOval, TransitionsOvalToRound }
    public enum ElectricalSystemType { UndefinedSystemType, PowerCircuit, Data, FireAlarm, Security, Telephone, NurseCall, Controls, Communication }
    public enum MEPSystemClassification { SupplyAir, Sanitary }
    public enum TransactionStatus { Started, Committed, RolledBack }

    public class ElementId
    {
        public static readonly ElementId InvalidElementId = new ElementId(-1L);
        private readonly long _n;
        public ElementId(long n) { _n = n; }
        public ElementId(BuiltInCategory c) { _n = (long)c; }
        public override bool Equals(object o) { var other = o as ElementId; return !ReferenceEquals(other, null) && other._n == _n; }
        public override int GetHashCode() { return _n.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, null) ? ReferenceEquals(b, null) : a.Equals(b); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
        public override string ToString() { return _n.ToString(System.Globalization.CultureInfo.InvariantCulture); }
    }
    public class XYZ
    {
        public double X, Y, Z;
        public static XYZ Zero { get { return new XYZ(0, 0, 0); } }
        public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; }
        public static XYZ operator +(XYZ a, XYZ b) { return new XYZ(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static XYZ operator -(XYZ a, XYZ b) { return new XYZ(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static XYZ operator *(XYZ a, double k) { return new XYZ(a.X * k, a.Y * k, a.Z * k); }
        public double DotProduct(XYZ b) { return X * b.X + Y * b.Y + Z * b.Z; }
        public double GetLength() { return Math.Sqrt(DotProduct(this)); }
        public double DistanceTo(XYZ b) { return (this - b).GetLength(); }
        public XYZ Normalize() { var l = GetLength(); return l < 1e-12 ? Zero : this * (1 / l); }
        public XYZ Negate() { return this * -1; }
    }
    public class IntersectionResult { public XYZ XYZPoint; }
    public abstract class Curve
    {
        public abstract XYZ GetEndPoint(int n);
        public abstract double Length { get; }
        public abstract XYZ Evaluate(double at, bool normalized);
        public abstract IntersectionResult Project(XYZ p);
    }
    public class Line : Curve
    {
        private XYZ _a, _b;
        public static Line CreateBound(XYZ a, XYZ b)
        {
            if (a.DistanceTo(b) < 1.0 / 384) throw new InvalidOperationException("Curve length is too small for Revit's tolerance.");
            return new Line { _a = a, _b = b };
        }
        public override XYZ GetEndPoint(int n) { return n == 0 ? _a : _b; }
        public override double Length { get { return _a.DistanceTo(_b); } }
        public XYZ Direction { get { return (_b - _a).Normalize(); } }
        public override XYZ Evaluate(double at, bool normalized) { return _a + Direction * (normalized ? at * Length : at); }
        public override IntersectionResult Project(XYZ p)
        {
            var t = Math.Max(0, Math.Min(Length, (p - _a).DotProduct(Direction)));
            return new IntersectionResult { XYZPoint = _a + Direction * t };
        }
    }
    public class Location { }
    public class LocationCurve : Location { public Curve Curve { get; set; } }

    public class Category { public ElementId Id; public string Name; }
    public class Parameter
    {
        public string Text = ""; public int Number; public bool IsReadOnly;
        public string AsString() { return Text; }
        public string AsValueString() { return Text; }
        public int AsInteger() { return Number; }
        public bool Set(string s) { Text = s; return true; }
    }
    public class Element
    {
        public ElementId Id; public Document Document; public string Name = ""; public Category Category; public Location Location;
        public ElementId TypeId = ElementId.InvalidElementId; public ElementId GroupId = ElementId.InvalidElementId;
        public Dictionary<BuiltInParameter, Parameter> Held = new Dictionary<BuiltInParameter, Parameter>();
        public int Tags; public bool IsValidObject = true; public string Cover = "";
        public ElementId GetTypeId() { return TypeId; }
        public Parameter get_Parameter(BuiltInParameter which) { Parameter p; return Held.TryGetValue(which, out p) ? p : null; }
        public IList<ElementId> GetDependentElements(Filter filter) { return Enumerable.Range(0, Tags).Select(n => new ElementId(7000L + n)).ToList(); }
    }
    public class ElementType : Element { public string FamilyName = ""; }
    public class Family : Element { }
    public class FamilySymbol : ElementType
    {
        public Family Family; public bool IsActive = true, Stuck;
        public void Activate() { if (Stuck) throw new InvalidOperationException("The symbol cannot be activated."); IsActive = true; }
    }
    public class Level : Element { }
    public class IndependentTag : Element { }

    public class Transform { public XYZ BasisX, BasisY, BasisZ; }
    public class Connector
    {
        public Element Owner; public ConnectorType ConnectorType = ConnectorType.End; public Domain Domain = Domain.DomainPiping;
        public ConnectorProfileType Shape = ConnectorProfileType.Round; public double Radius = 50 / 304.8, Width, Height;
        public MEPSystem MEPSystem; public string DuctSystemType = "Global", PipeSystemType = "Global";
        public int End = -1; public XYZ At, Way; public List<Connector> Refs = new List<Connector>();
        private Line Run { get { return (Line)((LocationCurve)Owner.Location).Curve; } }
        public XYZ Origin { get { return End < 0 ? At : Run.GetEndPoint(End); } }
        public Transform CoordinateSystem
        {
            get
            {
                var z = End < 0 ? Way : End == 0 ? Run.Direction.Negate() : Run.Direction;
                var x = Math.Abs(z.Z) > 0.9 ? new XYZ(1, 0, 0) : new XYZ(-z.Y, z.X, 0).Normalize();
                return new Transform { BasisZ = z, BasisX = x, BasisY = new XYZ(z.Y * x.Z - z.Z * x.Y, z.Z * x.X - z.X * x.Z, z.X * x.Y - z.Y * x.X) };
            }
        }
        public bool IsConnected { get { return Refs.Count > 0; } }
        public ConnectorSet AllRefs { get { return new ConnectorSet(Refs); } }
        public void ConnectTo(Connector other) { Refs.Add(other); other.Refs.Add(this); }
        public void DisconnectFrom(Connector other) { Refs.Remove(other); other.Refs.Remove(this); }
    }
    public class ConnectorSet : IEnumerable<Connector>
    {
        private readonly List<Connector> _all = new List<Connector>();
        public ConnectorSet() { }
        public ConnectorSet(IEnumerable<Connector> all) { _all.AddRange(all); }
        public int Size { get { return _all.Count; } }
        public void Insert(Connector c) { _all.Add(c); }
        public IEnumerator<Connector> GetEnumerator() { return _all.ToList().GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
    public class ConnectorManager { public List<Connector> All = new List<Connector>(); public ConnectorSet Connectors { get { return new ConnectorSet(All); } } }
    public class MEPModel { public ConnectorManager ConnectorManager = new ConnectorManager(); }
    public class FamilyInstance : Element { public MEPModel MEPModel = new MEPModel(); public FamilySymbol Symbol; }

    public class RoutingPreferenceRule { public ElementId MEPPartId; }
    public class RoutingPreferenceManager
    {
        public Dictionary<RoutingPreferenceRuleGroupType, List<ElementId>> Rules = new Dictionary<RoutingPreferenceRuleGroupType, List<ElementId>>();
        public int GetNumberOfRules(RoutingPreferenceRuleGroupType g)
        {
            if (g == RoutingPreferenceRuleGroupType.Undefined) throw new ArgumentException("Not a group.");
            return Rules.ContainsKey(g) ? Rules[g].Count : 0;
        }
        public RoutingPreferenceRule GetRule(RoutingPreferenceRuleGroupType g, int n) { return new RoutingPreferenceRule { MEPPartId = Rules[g][n] }; }
    }
    public class MEPCurveType : ElementType
    {
        public RoutingPreferenceManager RoutingPreferenceManager = new RoutingPreferenceManager();
        public FamilySymbol Tee, Cross, Elbow, Union, Transition, Tap, MultiShapeTransition;
    }
    // Neither has Routing Preferences in Revit, and neither has a tap.
    public class CableTrayType : MEPCurveType { public bool IsWithFitting = true; public CableTrayType() { RoutingPreferenceManager = null; } }
    public class ConduitType : MEPCurveType { public bool IsWithFitting = true; public ConduitType() { RoutingPreferenceManager = null; } }
    public class MEPCurve : Element { public ConnectorManager ConnectorManager = new ConnectorManager(); }
    public class Pipe : MEPCurve { }
    public class Duct : MEPCurve { }
    public class CableTray : MEPCurve { }
    public class Conduit : MEPCurve { }
    public static class ElementTransformUtils
    {
        // A copy lies on the run it was made of, is joined to nothing and is in no group. Revit 2024 copies and
        // cuts a run that is in a group and says nothing (row 5b-2964), so nothing here refuses it either.
        public static ICollection<ElementId> CopyElement(Document doc, ElementId id, XYZ by)
        {
            var old = (MEPCurve)doc.GetElement(id);
            var line = ((LocationCurve)old.Location).Curve;
            return new List<ElementId> { doc.RunOf((MEPCurve)Activator.CreateInstance(old.GetType()), doc.Next(), line.GetEndPoint(0), line.GetEndPoint(1), old.TypeId).Id };
        }
    }
    // What an element is insulated with: "kept" goes with a cut, "lost" does not, and a fitting is born bare.
    public class InsulationLiningBase : Element
    {
        public double Thickness = 25 / 304.8;
        public static ICollection<ElementId> GetInsulationIds(Document doc, ElementId id)
        {
            return doc.GetElement(id).Cover == "" ? new List<ElementId>() : new List<ElementId> { new ElementId(8000L) };
        }
        public static ICollection<ElementId> GetLiningIds(Document doc, ElementId id) { return new List<ElementId>(); }
        protected static void Wrap(Document doc, ElementId id, double thickness)
        {
            var on = doc.GetElement(id);
            if (Math.Abs(thickness * 304.8 - 25) > 0.01) throw new InvalidOperationException("Not the main's thickness.");
            if (doc.WrapRefused && on is FamilyInstance) throw new InvalidOperationException("This element cannot be insulated.");
            on.Cover = "kept";
        }
    }
    public class PipeInsulation : InsulationLiningBase { public static void Create(Document doc, ElementId id, ElementId type, double t) { Wrap(doc, id, t); } }
    public class DuctInsulation : InsulationLiningBase { public static void Create(Document doc, ElementId id, ElementId type, double t) { Wrap(doc, id, t); } }
    public class DuctLining : InsulationLiningBase { public static void Create(Document doc, ElementId id, ElementId type, double t) { Wrap(doc, id, t); } }
    public static class PlumbingUtils
    {
        // As Revit 2024 was seen to do it: the old id keeps the part AFTER the point, and the two are joined straight.
        public static ElementId BreakCurve(Document doc, ElementId id, XYZ at)
        {
            var old = (MEPCurve)doc.GetElement(id);
            if (!(old is Pipe) && !(old is Duct)) throw new InvalidOperationException("the curve should be a duct or pipe");
            var line = (Line)((LocationCurve)old.Location).Curve;
            var made = doc.Run(doc.Next(), line.GetEndPoint(0), at, old.TypeId);
            doc.Later.Add(() => ((LocationCurve)old.Location).Curve = Line.CreateBound(at, line.GetEndPoint(1)));
            made.Held[BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS].Text = old.Held[BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS].Text;
            made.Cover = old.Cover == "lost" ? "" : old.Cover;
            var start = old.ConnectorManager.All[0];
            foreach (var other in start.Refs.ToList()) { start.DisconnectFrom(other); made.ConnectorManager.All[0].ConnectTo(other); }
            start.ConnectTo(made.ConnectorManager.All[1]);
            return made.Id;
        }
    }
    public static class MechanicalUtils { public static ElementId BreakCurve(Document doc, ElementId id, XYZ at) { return PlumbingUtils.BreakCurve(doc, id, at); } }

    public class MEPSystemType : ElementType { public MEPSystemClassification SystemClassification; }
    public class MechanicalSystemType : MEPSystemType { }
    public class PipingSystemType : MEPSystemType { }
    public class MEPSystem : Element
    {
        public FamilyInstance BaseEquipment; public List<Element> Elements = new List<Element>();
        public Connector BaseEquipmentConnector;
        public void Add(ConnectorSet all) { foreach (var c in all) Elements.Add(c.Owner); }
    }
    public class MechanicalSystem : MEPSystem
    {
        public static MechanicalSystem Create(Document doc, ElementId type) { return doc.Add(doc.Next(), new MechanicalSystem()); }
        public static MechanicalSystem Create(Document doc, ElementId type, string name) { return Create(doc, type); }
        public List<Element> DuctNetwork { get { return Elements; } }
    }
    public class PipingSystem : MEPSystem
    {
        public static PipingSystem Create(Document doc, ElementId type) { return doc.Add(doc.Next(), new PipingSystem()); }
        public static PipingSystem Create(Document doc, ElementId type, string name) { return Create(doc, type); }
        public List<Element> PipingNetwork { get { return Elements; } }
    }
    public class ElectricalSystem : MEPSystem
    {
        public string PanelName = "", CircuitNumber = "<unnamed>";
        public static ElectricalSystem Create(Document doc, IList<ElementId> ids, ElectricalSystemType kind)
        {
            return doc.Add(doc.Next(), new ElectricalSystem { Name = "<unnamed>", Elements = ids.Select(doc.GetElement).ToList() });
        }
        public void SelectPanel(FamilyInstance panel) { BaseEquipment = panel; PanelName = panel.Name; }
    }

    public abstract class Filter { public abstract bool Takes(Element e); }
    public class ElementClassFilter : Filter { private readonly Type _t; public ElementClassFilter(Type t) { _t = t; } public override bool Takes(Element e) { return _t.IsInstanceOfType(e); } }
    public class Outline { public Outline(XYZ a, XYZ b) { } }
    public class BoundingBoxIntersectsFilter : Filter { public BoundingBoxIntersectsFilter(Outline o) { } public override bool Takes(Element e) { return false; } }
    public class FamilyInstanceFilter : Filter
    {
        private readonly ElementId _s; public FamilyInstanceFilter(Document doc, ElementId s) { _s = s; }
        public override bool Takes(Element e) { var i = e as FamilyInstance; return i != null && i.Symbol != null && i.Symbol.Id == _s; }
    }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private IEnumerable<Element> _from;
        public FilteredElementCollector(Document doc) { _from = doc.Model.Values.ToList(); }
        public FilteredElementCollector OfClass(Type t) { _from = _from.Where(t.IsInstanceOfType); return this; }
        public FilteredElementCollector WherePasses(Filter f) { _from = _from.Where(f.Takes); return this; }
        public Element FirstElement() { return _from.FirstOrDefault(); }
        public IEnumerator<Element> GetEnumerator() { return _from.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
    public class SubTransaction : IDisposable
    {
        private bool _started, _ended; private readonly Document _doc; private List<FamilySymbol> _asleep; private HashSet<string> _there;
        public SubTransaction(Document doc) { _doc = doc; }
        public TransactionStatus Start()
        {
            _started = true; _there = new HashSet<string>(_doc.Model.Keys);
            _asleep = _doc.Model.Values.OfType<FamilySymbol>().Where(s => !s.IsActive).ToList();
            return TransactionStatus.Started;
        }
        public TransactionStatus Commit() { _ended = true; return TransactionStatus.Committed; }
        public TransactionStatus RollBack()
        {
            _ended = true;
            foreach (var s in _asleep) s.IsActive = false;
            foreach (var made in _doc.Model.Keys.Where(k => !_there.Contains(k)).ToList()) _doc.Model.Remove(made);
            return TransactionStatus.RolledBack;
        }
        public bool HasStarted() { return _started; }
        public bool HasEnded() { return _ended; }
        public void Dispose() { }
    }

    public class Creator
    {
        public Document Of;
        // What a stand-in fitting takes of each run it joins.
        const double Takes = 40 / 304.8;
        private FamilyInstance Join(string kind, params Connector[] ends)
        {
            var tray = Of.GetElement(ends[0].Owner.TypeId) as CableTrayType;
            if (tray != null && !tray.IsWithFitting) throw new InvalidOperationException("The type has no fittings.");
            foreach (var end in ends)
            {
                if (end.IsConnected) throw new InvalidOperationException("The connector is already connected.");
                var run = (Line)((LocationCurve)end.Owner.Location).Curve;
                if (run.Length < 2 * Takes) throw new InvalidOperationException("There is not enough room for the " + kind + ".");
            }
            var met = ends[0].Origin;
            var symbol = Of.Model.Values.OfType<FamilySymbol>().First(s => s.Name == kind);
            if (!symbol.IsActive) throw new InvalidOperationException("failed to insert " + kind + ".");
            var made = Of.Add(Of.Next(), new FamilyInstance { Symbol = symbol, TypeId = symbol.Id, Category = new Category { Id = new ElementId(BuiltInCategory.OST_PipeFitting) } });
            foreach (var end in ends)
            {
                var where = (LocationCurve)end.Owner.Location;
                var run = (Line)where.Curve;
                var back = end.Origin - end.CoordinateSystem.BasisZ * Takes;
                where.Curve = end.End == 0 ? Line.CreateBound(back, run.GetEndPoint(1)) : Line.CreateBound(run.GetEndPoint(0), back);
                var face = new Connector { Owner = made, At = back, Way = end.CoordinateSystem.BasisZ.Negate() };
                made.MEPModel.ConnectorManager.All.Add(face);
                if (kind == "tee" && end.Radius < ends[0].Radius)
                {
                    var small = Of.Add(Of.Next(), new FamilyInstance { Symbol = symbol, Category = made.Category });
                    var outer = new Connector { Owner = small, At = back, Way = face.Way };
                    // On the main's own line, so a branch beside it gets a crooked piece.
                    var inner = new Connector { Owner = small, At = back + (met - end.Origin), Way = end.CoordinateSystem.BasisZ };
                    small.MEPModel.ConnectorManager.All.Add(outer);
                    small.MEPModel.ConnectorManager.All.Add(inner);
                    outer.ConnectTo(end);
                    inner.ConnectTo(face);
                    continue;
                }
                face.ConnectTo(end);
            }
            return made;
        }
        public FamilyInstance NewElbowFitting(Connector a, Connector b) { return Join("elbow", a, b); }
        public FamilyInstance NewUnionFitting(Connector a, Connector b) { return Join("union", a, b); }
        public FamilyInstance NewTransitionFitting(Connector a, Connector b) { return Join("transition", a, b); }
        public FamilyInstance NewTeeFitting(Connector a, Connector b, Connector c) { return Join("tee", a, b, c); }
        public FamilyInstance NewCrossFitting(Connector a, Connector b, Connector c, Connector d) { return Join("cross", a, b, c, d); }
        public FamilyInstance NewTakeoffFitting(Connector end, MEPCurve main)
        {
            var type = (MEPCurveType)Of.GetElement(main.TypeId);
            if (type.RoutingPreferenceManager == null) throw new InvalidOperationException("the curve should be a duct or pipe");
            var tap = type.RoutingPreferenceManager.Rules[RoutingPreferenceRuleGroupType.Junctions]
                .Select(Of.GetElement).FirstOrDefault(s => s.Name == "tap");
            if (tap == null) throw new InvalidOperationException("No routing preference for takeoff set for this PipeType.");
            var made = Join("tap", end);
            var side = new Connector { Owner = main, ConnectorType = ConnectorType.Curve, At = end.Origin, Way = new XYZ(0, 0, 1) };
            main.ConnectorManager.All.Add(side);
            var foot = new Connector { Owner = made, At = end.Origin, Way = new XYZ(0, 0, 1) };
            made.MEPModel.ConnectorManager.All.Add(foot);
            foot.ConnectTo(side);
            return made;
        }
        public FamilyInstance NewFamilyInstance(XYZ at, FamilySymbol symbol, StructuralType s)
        {
            if (!symbol.IsActive) throw new InvalidOperationException("The symbol is not active.");
            var made = Of.Add(Of.Next(), new FamilyInstance { Symbol = symbol });
            for (var n = 0; n < 3; n++) made.MEPModel.ConnectorManager.All.Add(new Connector { Owner = made, At = at, Way = new XYZ(1, 0, 0) });
            return made;
        }
        public FamilyInstance NewFamilyInstance(XYZ at, FamilySymbol symbol, Level level, StructuralType s) { return NewFamilyInstance(at, symbol, s); }
    }
    public class Application { public double ShortCurveTolerance = 1.0 / 384; }
    public class Document
    {
        public Dictionary<string, Element> Model = new Dictionary<string, Element>();
        public Application Application = new Application();
        public bool NumberComes = true, WrapRefused;
        // What Revit works out only when it regenerates.
        public List<Action> Later = new List<Action>();
        private long _next = 900;
        public ElementId Next() { return new ElementId(_next++); }
        public Creator Create { get { return new Creator { Of = this }; } }
        public T Add<T>(ElementId id, T one) where T : Element { one.Id = id; one.Document = this; Model[id.ToString()] = one; return one; }
        public Element GetElement(ElementId id) { Element found; return id != null && Model.TryGetValue(id.ToString(), out found) ? found : null; }
        public void Delete(ElementId id) { Model.Remove(id.ToString()); }
        public void Regenerate()
        {
            foreach (var one in Later) one();
            Later.Clear();
            if (!NumberComes) return;
            foreach (var one in Model.Values.OfType<ElectricalSystem>()) { one.CircuitNumber = "1"; one.Name = "1"; }
        }
        public Pipe Run(ElementId id, XYZ a, XYZ b, ElementId type) { return RunOf(new Pipe(), id, a, b, type); }
        public T RunOf<T>(T made, ElementId id, XYZ a, XYZ b, ElementId type) where T : MEPCurve
        {
            Add(id, made);
            made.TypeId = type;
            made.Location = new LocationCurve { Curve = Line.CreateBound(a, b) };
            made.Category = new Category { Id = new ElementId(BuiltInCategory.OST_PipeCurves), Name = "Pipes" };
            made.Held[BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS] = new Parameter();
            for (var n = 0; n < 2; n++) made.ConnectorManager.All.Add(new Connector { Owner = made, End = n });
            return made;
        }
    }
}
"""

HARNESS = r"""
namespace HeronTees
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronTees.Stand;

    public static class Cards
    {
        static string Ids(IEnumerable<ElementId> all) { return string.Join(",", all.Select(id => id.ToString()).ToArray()); }

        public static object Fit(Document doc, IList<Element> elements, double toleranceMm)
        {
#line 1 "fit-mep-joints/fragment.cs"
//%fit-mep-joints%
#line default
            return new { fitted, tees, taps, elbows, unions, crosses, gaps, made = created.Count, pieces = //%has:fit-mep-joints:newPieces%, findings = //%has:fit-mep-joints:findings%, refused, summary };
        }
        // The end of SET_ROUTING_PREFERENCE, once a rule points at `wantedPart`.
        public static object Rule(Document doc, Element wantedPart)
        {
            int rulesChanged = 1; bool removes = false, moves = false, setsJunction = false; var wantedMode = "part";
            var wantedGroup = RoutingPreferenceRuleGroupType.Unions; var wantedGroupName = "Unions";
            var changedDomains = new HashSet<Domain> { Domain.DomainPiping };
            var findings = new List<string> { "1 rule(s) changed" };
            Func<ElementType, string> partLabel = part => part.FamilyName + ": " + part.Name;
//%set-routing-preference%
            return new { findings, left = doc.Model.Values.OfType<FamilyInstance>().Count(), active = ((FamilySymbol)wantedPart).IsActive };
        }
        public static object Split(Document doc, IList<Element> elements, double distanceMm)
        {
#line 1 "split-mep-run/fragment.cs"
//%split-mep-run%
#line default
            return new { made = created.Count, passed = notMepCurve.Count, no = refused.Count, findings };
        }
        public static object Measure(Document doc, IList<Element> elements, double minimumSlopePercent)
        {
#line 1 "measure-mep-slope/fragment.cs"
//%measure-mep-slope%
#line default
            return new { below = Ids(belowMinimum), risers = Ids(vertical), findings = //%has:measure-mep-slope:findings% };
        }
        public static object Slope(Document doc, IList<Element> elements, double slopeRatio, string slope, string anchorEnd, bool fallAwayFromAnchor, double maxEndMoveMm)
        {
#line 1 "set-mep-slope/fragment.cs"
//%set-mep-slope%
#line default
            return new { sloped, refused, findings };
        }
        public static object Circuit(Document doc, IList<Element> elements, MEPSystemType systemType, string systemName, string baseEquipment, string circuitType, FamilyInstance panel)
        {
#line 1 "create-mep-system/fragment.cs"
//%create-mep-system%
#line default
            return new { refused, circuitNumber, createdName, findings };
        }
    }

    public static class Program
    {
        static XYZ Mm(double x, double y, double z) { return new XYZ(x / 304.8, y / 304.8, z / 304.8); }

        // Type 1 has a tee and no takeoff, type 2 has a tap, type 3 a tee and a cross.
        // Types 4 and 5 are a cable tray and a conduit with fittings, 6 a tray without.
        // Main 100 falls 1 in 100 over 9 m.
        static Document Made()
        {
            var doc = new Document();
            var n = 50L;
            foreach (var kind in new[] { "tee", "tap", "elbow", "union", "transition", "cross" })
            {
                var family = new Family { Name = "M_" + kind };
                family.Held[BuiltInParameter.FAMILY_CONTENT_PART_TYPE] = new Parameter { Number = (int)(kind == "tee" ? PartType.Tee : kind == "tap" ? PartType.TapAdjustable : kind == "cross" ? PartType.Cross : PartType.Elbow) };
                doc.Add(new ElementId(n++), new FamilySymbol { Name = kind, FamilyName = "M_" + kind, Family = family });
            }
            foreach (var t in new[] { 1L, 2L, 3L })
            {
                var type = doc.Add(new ElementId(t), new MEPCurveType { Name = t == 1 ? "Drain" : t == 2 ? "Water" : "Sprinkler" });
                type.RoutingPreferenceManager.Rules[RoutingPreferenceRuleGroupType.Junctions] = new List<ElementId> { new ElementId(t == 2 ? 51L : 50L) };
                if (t == 3) type.RoutingPreferenceManager.Rules[RoutingPreferenceRuleGroupType.Crosses] = new List<ElementId> { new ElementId(55L) };
            }
            var tee = (FamilySymbol)doc.GetElement(new ElementId(50L));
            var cross = (FamilySymbol)doc.GetElement(new ElementId(55L));
            doc.Add(new ElementId(4L), new CableTrayType { Name = "Ladder", FamilyName = "Tray with Fittings", Tee = tee, Cross = cross });
            doc.Add(new ElementId(5L), new ConduitType { Name = "Steel", FamilyName = "Conduit with Fittings", Tee = tee, Cross = cross });
            doc.Add(new ElementId(6L), new CableTrayType { Name = "Channel", FamilyName = "Tray without Fittings", IsWithFitting = false });
            doc.Add(new ElementId(77L), new Element { Name = "Riser A" });
            return doc;
        }
        static Pipe Branch(Document doc, long id, double x, double endY, double off, long type)
        {
            return doc.Run(new ElementId(id), Mm(x, 1500, -x / 100 + off), Mm(x, endY, -x / 100 + off), new ElementId(type));
        }
        static MEPCurve Of(long type) { return type == 5 ? (MEPCurve)new Conduit() : type == 4 || type == 6 ? (MEPCurve)new CableTray() : new Pipe(); }
        // A level main along x, and branches that end on its middle line: "both" sides, "one" side,
        // from the side and from "above", or lying "along" it inside its section.
        static object Meet(Document doc, string how, long type, bool grouped)
        {
            var id = new ElementId(type);
            var main = doc.RunOf(Of(type), new ElementId(100L), Mm(0, 0, 0), Mm(9000, 0, 0), id);
            if (grouped) main.GroupId = new ElementId(77L);
            var after = doc.RunOf(Of(type), new ElementId(110L), Mm(9000, 0, 0), Mm(9000, 3000, 0), id);
            main.ConnectorManager.All[1].ConnectTo(after.ConnectorManager.All[0]);
            var runs = new List<Element> { main };
            var n = 200L;
            foreach (var x in how == "both" ? new[] { 2000, 5000 } : new[] { 2000 })
            {
                if (how == "along")
                {
                    runs.Add(doc.RunOf(Of(type), new ElementId(n++), Mm(1000, 0, 30), Mm(x, 0, 30), id));
                    runs.Add(doc.RunOf(Of(type), new ElementId(n++), Mm(3000, 0, 30), Mm(x, 0, 30), id));
                    continue;
                }
                runs.Add(doc.RunOf(Of(type), new ElementId(n++), Mm(x, 1500, 0), Mm(x, 0, 0), id));
                if (how == "both") runs.Add(doc.RunOf(Of(type), new ElementId(n++), Mm(x, -1500, 0), Mm(x, 0, 0), id));
                if (how == "above") runs.Add(doc.RunOf(Of(type), new ElementId(n++), Mm(x, 0, 1500), Mm(x, 0, 0), id));
            }
            var said = Cards.Fit(doc, runs, 5);
            // What the main's far end was joined to is still joined, to whichever piece is there now.
            return new { said, stillJoined = after.ConnectorManager.All[0].Refs.Count == 1
                && after.ConnectorManager.All[0].Refs[0].Origin.DistanceTo(Mm(9000, 0, 0)) < 1e-6 };
        }
        static object One(string name, string text)
        {
            var doc = Made();
            var runs = new List<Element>();
            switch (name)
            {
                case "fit":
                {
                    var type = text == "taps" ? 2L : 1L;
                    var main = doc.Run(new ElementId(100L), Mm(0, 0, 0), Mm(text == "joined" ? 4000 : 9000, 0, text == "joined" ? -40 : -90), new ElementId(type));
                    runs.Add(main);
                    if (text == "taps" || text == "tees") foreach (var x in new[] { 2000, 5000, 7000 }) runs.Add(Branch(doc, 100 + x / 1000, x, 0, 0, type));
                    if (text.StartsWith("carried"))
                    {
                        doc.Add(new ElementId(8000L), new InsulationLiningBase { TypeId = new ElementId(8001L) });
                        doc.WrapRefused = text == "carried, refused";
                        main.Cover = "lost"; main.Tags = 1; main.Held[BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS].Text = "Soil";
                        var branch = Branch(doc, 102, 2000, 0, 0, 1);
                        if (text == "carried, reducer" || text == "carried, both")
                            foreach (var c in branch.ConnectorManager.All) c.Radius = 25 / 304.8;
                        if (text == "carried, both") branch.Cover = "kept";
                        runs.Add(branch);
                        return new { said = Cards.Fit(doc, runs, 5), bare = string.Join(",", doc.Model.Values
                            .Where(e => (e is FamilyInstance || e is Pipe) && e.Cover == "").Select(e => e.Id.ToString()).ToArray()) };
                    }
                    if (text.StartsWith("under")) runs.Add(Branch(doc, 102, 2000, text == "under" ? 0 : 100, text == "under, touching" ? 30 : 80, 1));
                    if (text == "side") runs.Add(Branch(doc, 102, 2000, 50, 0, 1));
                    if (text == "misses") runs.Add(Branch(doc, 102, 2000, 45, 20, 1));
                    if (text.StartsWith("near")) runs.Add(Branch(doc, 102, 60, 0, 0, 1));
                    if (text == "near, wider") return Cards.Fit(doc, runs, 62);
                    if (text.StartsWith("beside"))
                    {
                        var branch = Branch(doc, 102, 2000, 0, text == "beside" ? 15 : 0, 1);
                        foreach (var c in branch.ConnectorManager.All) c.Radius = 25 / 304.8;
                        runs.Add(branch);
                        return Cards.Fit(doc, runs, 20);
                    }
                    if (text == "joined")
                    {
                        var next = doc.Run(new ElementId(109L), Mm(4000, 0, -40), Mm(9000, 0, -90), new ElementId(1L));
                        main.ConnectorManager.All[1].ConnectTo(next.ConnectorManager.All[0]);
                        runs.Add(next);
                        runs.Add(Branch(doc, 104, 4000, 0, 0, 1));
                    }
                    if (text == "elbow") runs.Add(doc.Run(new ElementId(105L), Mm(9000, 0, -90), Mm(9000, 2000, -90), new ElementId(1L)));
                    return Cards.Fit(doc, runs, 5);
                }
                case "meet":
                    return Meet(doc, text.Split(' ')[0], long.Parse(text.Split(' ')[1]), text.EndsWith("group"));
                case "asleep":
                {
                    // One part of the run types was never placed: the union 53, or the tee 50.
                    var part = (FamilySymbol)doc.GetElement(new ElementId(text.StartsWith("te") || text == "tray" ? 50L : 53L));
                    part.IsActive = false; part.Stuck = text.EndsWith("stuck");
                    if (text.StartsWith("rule")) return new { said = Cards.Rule(doc, part), active = part.IsActive };
                    if (text == "tray") return new { said = Meet(doc, "one", 4, false), active = part.IsActive };
                    if (text == "tee") return new { said = Meet(doc, "one", 1, false), active = part.IsActive };
                    ((MEPCurveType)doc.GetElement(new ElementId(1L))).RoutingPreferenceManager.Rules[RoutingPreferenceRuleGroupType.Unions] = new List<ElementId> { part.Id };
                    var from = text == "apart" ? 4040 : 4000;
                    runs.Add(doc.Run(new ElementId(100L), Mm(0, 0, 0), Mm(4000, 0, 0), new ElementId(1L)));
                    runs.Add(doc.Run(new ElementId(101L), Mm(from, 0, 0), Mm(9000, 0, 0), new ElementId(1L)));
                    return new { said = Cards.Fit(doc, runs, 5), active = part.IsActive };
                }
                case "gap":
                {
                    if (text == "chain")
                    {
                        runs.Add(doc.Run(new ElementId(100L), Mm(300, 0, 0), Mm(0, 0, 0), new ElementId(1L)));
                        runs.Add(doc.Run(new ElementId(101L), Mm(0, 0, 0), Mm(0, 300, 0), new ElementId(1L)));
                        return Cards.Fit(doc, runs, 5);
                    }
                    var apart = double.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
                    runs.Add(doc.Run(new ElementId(100L), Mm(0, 0, 0), Mm(9000, 0, 0), new ElementId(1L)));
                    runs.Add(doc.Run(new ElementId(101L), Mm(9000 + apart, 0, 0), Mm(19000 + apart, 0, 0), new ElementId(1L)));
                    return Cards.Fit(doc, runs, 5);
                }
                case "split":
                {
                    var type = text == "" ? 1L : long.Parse(text.Split(' ')[0]);
                    var cut = doc.RunOf(Of(type), new ElementId(100L), Mm(0, 0, 0), Mm(5000, 0, 0), new ElementId(type));
                    var after = doc.RunOf(Of(type), new ElementId(110L), Mm(5000, 0, 0), Mm(5000, 3000, 0), new ElementId(type));
                    cut.ConnectorManager.All[1].ConnectTo(after.ConnectorManager.All[0]);
                    runs.Add(cut);
                    if (text.EndsWith("group"))
                    {
                        // Beside it, one that is in no group.
                        cut.GroupId = new ElementId(77L);
                        runs.Add(doc.RunOf(Of(type), new ElementId(120L), Mm(0, 500, 0), Mm(5000, 500, 0), new ElementId(type)));
                    }
                    var said = Cards.Split(doc, runs, 2000);
                    return new { said, whole = cut.Location is LocationCurve && Math.Abs(((LocationCurve)cut.Location).Curve.Length * 304.8 - 5000) < 1e-6, follows = after.ConnectorManager.All[0].Refs.Select(c => c.Owner.Id.ToString()).FirstOrDefault() };
                }
                case "measure":
                    // 0.999999999999998 %, as Revit 2024 gave a run set to 1 in 100.
                    runs.Add(doc.Add(new ElementId(100L), new Pipe { Category = new Category { Name = "Pipes" }, Location = new LocationCurve { Curve = Line.CreateBound(new XYZ(0, 0, 0), new XYZ(10, 0, -0.0999999999999998)) } }));
                    runs.Add(doc.Run(new ElementId(101L), Mm(0, 0, 0), Mm(5000, 0, 0), new ElementId(1L)));
                    runs.Add(doc.Run(new ElementId(102L), Mm(0, 0, 0), Mm(10000, 0, 98), new ElementId(1L)));
                    runs.Add(doc.Run(new ElementId(103L), Mm(0, 0, 0), Mm(0, 0, 3000), new ElementId(1L)));
                    return Cards.Measure(doc, runs, double.Parse(text, System.Globalization.CultureInfo.InvariantCulture));
                case "slope":
                {
                    runs.Add(doc.Run(new ElementId(100L), Mm(0, 0, 0), Mm(9000, 0, 0), new ElementId(1L)));
                    var ratio = text.StartsWith("=") ? double.Parse(text.Substring(1), System.Globalization.CultureInfo.InvariantCulture) : -1;
                    var said = Cards.Slope(doc, runs, ratio, ratio < 0 ? text : "", "start", true, 1000);
                    return new { said, end = Math.Round(((LocationCurve)runs[0].Location).Curve.GetEndPoint(1).Z * 304.8, 3) };
                }
                default:
                {
                    doc.NumberComes = text == "comes";
                    var light = doc.Add(new ElementId(200L), new FamilyInstance { Name = "Light" });
                    var panel = doc.Add(new ElementId(201L), new FamilyInstance { Name = "LP-1" });
                    return Cards.Circuit(doc, new List<Element> { light }, null, "", "", "power", panel);
                }
            }
        }

        public static int Main(string[] args)
        {
            var fields = new JsonSerializerOptions { IncludeFields = true };
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    object said;
                    try { said = One(one[0].GetString(), one[1].GetString()); }
                    catch (Exception failure) { said = new { threw = failure.Message }; }
                    Console.WriteLine(JsonSerializer.Serialize(said, fields));
                }
            return 0;
        }
    }
}
"""

CASES = {
    "tees": ("fit", "tees"), "taps": ("fit", "taps"), "joined": ("fit", "joined"), "carried": ("fit", "carried"),
    "carried, refused": ("fit", "carried, refused"), "carried, reducer": ("fit", "carried, reducer"),
    "carried, both": ("fit", "carried, both"), "under": ("fit", "under"),
    "under, short": ("fit", "under, short"), "under, touching": ("fit", "under, touching"),
    "side": ("fit", "side"), "misses": ("fit", "misses"), "near": ("fit", "near"), "near, wider": ("fit", "near, wider"),
    "beside": ("fit", "beside"), "beside, in line": ("fit", "beside, in line"), "elbow": ("fit", "elbow"),
    "opposite, takeoff": ("meet", "both 2"), "opposite, cross": ("meet", "both 3"), "opposite, no cross": ("meet", "both 1"),
    "one side": ("meet", "one 3"), "corner, takeoff": ("meet", "above 2"), "corner, cross": ("meet", "above 3"),
    "along": ("meet", "along 3"), "tray": ("meet", "one 4"), "trays": ("meet", "both 4"), "conduit": ("meet", "one 5"),
    "conduits": ("meet", "both 5"), "no fittings": ("meet", "one 6"),
    "gap 40": ("gap", "40"), "gap 6000": ("gap", "6000"), "gap chain": ("gap", "chain"),
    "split": ("split", ""), "split tray": ("split", "4"), "split conduit": ("split", "5"), "split tray in a group": ("split", "4 group"),
    "split conduit in a group": ("split", "5 group"), "split pipe in a group": ("split", "1 group"),
    "tee in a group": ("meet", "one 1 group"), "tray tee in a group": ("meet", "one 4 group"), "cross in a group": ("meet", "both 3 group"),
    "tap in a group": ("meet", "one 2 group"),
    "asleep, union": ("asleep", "union"), "asleep, tee": ("asleep", "tee"), "asleep, tray": ("asleep", "tray"),
    "asleep, stuck": ("asleep", "union stuck"), "asleep, apart": ("asleep", "apart"),
    "asleep, rule": ("asleep", "rule"), "asleep, rule stuck": ("asleep", "rule stuck"),
    "judged": ("measure", "1"), "not judged": ("measure", "-1"),
    "1%": ("slope", "1%"), "1:100": ("slope", "1:100"), "1 in 100": ("slope", "1 in 100"), "100": ("slope", "100"),
    "=100": ("slope", "=100"), "=0.01": ("slope", "=0.01"), "0.01": ("slope", "0.01"), "steep": ("slope", "steep"),
    "numbered": ("circuit", "comes"), "no number yet": ("circuit", "waits"),
}


def new_part():
    """SET_ROUTING_PREFERENCE once a rule is changed: from there to what it says of the type."""
    code = raw("set-routing-preference")
    start = code.index("if (rulesChanged > 0 && !removes && !moves && !setsJunction && wantedMode")
    return code[start:code.index('    findings.Add("Editing a type changes', start)].rsplit("if (rulesChanged > 0)", 1)[0]


# Every card that asks Revit for a fitting and is not retired. OFFSET_MEP_SECTION is run in its own suite.
ASKS = re.compile(r"doc\.Create\.New\w*Fitting\(")


def the_same_block():
    """Each card that asks for a fitting switches the parts on first, by one block."""
    shelf = os.path.join(ROOT, "brain", "fragments")
    blocks = {}
    for card in sorted(os.listdir(shelf)):
        path = os.path.join(shelf, card, "impl", "any", "fragment.cs")
        if not os.path.isfile(path) or not ASKS.search(raw(card)):
            continue
        with io.open(os.path.join(shelf, card, "fragment.yaml"), encoding="utf-8") as fh:
            if re.search(r"^heron-status: (DEPRECATED|ARCHIVED)", fh.read(), re.M):
                continue
        code = raw(card)
        start, end = code.find("// A PART NEVER PLACED YET IS SWITCHED ON FIRST"), code.find("Func<string> partsSaid")
        blocks[card] = code[start:end] if 0 <= start < end else ""
        rest = code[end:] if blocks[card] else ""
        called = [m.start() for m in re.finditer(r"switchPartsOn\(|readyParts\(\)", rest)]
        asked = ASKS.search(rest)
        check(bool(called) and asked is not None and called[0] < asked.start() and rest.count("partsSaid()") > 1,
              "%s switches the parts on before it asks for a fitting, and says which" % card)
    check(len(blocks) >= 5 and len(set(blocks.values())) == 1 and "" not in blocks.values(),
          "the block is one, word for word, in all of them - %s" % ", ".join(blocks))


def build_and_run(tfm, work):
    text = (STAND_INS + HARNESS).replace("//%set-routing-preference%", new_part())
    for card in CARDS:
        code = raw(card)
        # A version before an answer is run too, so that it can be seen to FAIL.
        for name in ("newPieces", "findings"):
            text = text.replace("//%has:" + card + ":" + name + "%",
                                name if "var %s " % name in code else "new List<string>()")
        text = text.replace("//%" + card + "%", code)
    with io.open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as fh:
        fh.write(text)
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


def has(answer, *words):
    """All of these words, in what the card said."""
    said = " // ".join([answer.get("threw") or ""] + (answer.get("findings") or [])
                       + [r for r in [answer.get("refused")] if isinstance(r, str)]
                       + (answer.get("refused") if isinstance(answer.get("refused"), list) else []))
    return all(word in said for word in words)


def look(a):
    # 5b-2950: the tee
    three = a["tees"]
    check(three.get("tees") == 3 and three.get("fitted") == 3 and len(three["pieces"]) == 3,
          "three branches on one main, a type with a tee and no takeoff: three tees - %r" % three)
    check(has(three, "0 tap(s), and 3 tee(s)", "'Drain' has no takeoff in its Junctions rules, only 'M_tee: tee'"),
          "why a tee and not a tap is said")
    check(has(three, "Main 100 is now 4 pieces, in order: "), "the pieces of the main are named in order")
    check(has(three, "both keep its fall, 1 %"), "the fall of the main is kept on both sides, and said")
    check(a["taps"].get("taps") == 3 and a["taps"].get("tees") == 0 and not a["taps"]["pieces"] and not a["taps"]["findings"],
          "a type with a takeoff is still tapped, and its main not cut - %r" % a["taps"])
    joined = a["joined"]
    check(joined.get("tees") == 1 and not joined.get("pieces")
          and has(joined, "100", "109", "joined straight to each other"),
          "a branch where two runs are joined straight gets the tee - %r" % joined)
    check(a["side"].get("tees") == 1, "a branch that stops at the main's side is taken to its middle line - %r" % a["side"])
    def carried(name):
        return a[name].get("said") or a[name]
    check(a["carried"].get("bare") == "102" and has(carried("carried"), "its insulation of 25 mm is on both and on the tee",
                                                    "its Comments on both", "1 tag(s)"),
          "the main's insulation is on both pieces and on the tee, and what went with them is said - %r" % a["carried"])
    check(has(carried("carried, refused"), "is NOT on ", "(This element cannot be insulated.) - add it there"),
          "a tee that takes none is named with Revit's words - %r" % a["carried, refused"])
    check(has(carried("carried, reducer"), "(branch 102 has none) - add it there") and a["carried, reducer"].get("bare", "").count(",") == 1,
          "a reducer on a bare branch is said to be bare - %r" % a["carried, reducer"])
    check(a["carried, both"].get("bare") == "" and "NOT on" not in json.dumps(a["carried, both"]),
          "a reducer on an insulated branch is insulated as the branch is - %r" % a["carried, both"])
    check(has(a["under"], "the open end of 102 passes 80 mm from the middle line of run 100, so it does not point at it")
          and "nearest open ends" not in (a["under"].get("refused") or ""),
          "a branch beside the main is refused with its distance to the main, not to another end - %r" % a["under"])
    check(has(a["under, short"], "passes 80 mm from the middle line of run 100"),
          "and so is one that stops short of it as well - %r" % a["under, short"])
    check(has(a["under, touching"], "passes 30 mm from the middle line of run 100"),
          "30 mm is told as 30 mm - %r" % a["under, touching"])
    check(has(a["misses"], "NOTHING was kept", "passes 20 mm from the middle line of main 100"),
          "a branch that passes the main is refused with the distance - %r" % a["misses"])
    check(has(a["near"], "NOTHING was kept", "There is not enough room for the tee"),
          "no room for a tee is Revit's own refusal, named - %r" % a["near"])
    # Row 5b-3098: what cures it, and a crooked piece.
    check(has(a["near"], "The 60 mm is a stub, shorter than the main is wide: toleranceMm=62 "),
          "the toleranceMm that makes a stub an elbow is named - %r" % a["near"])
    check(a["near, wider"].get("elbows") == 1 and a["near, wider"].get("tees") == 0, "and with that one an elbow is made - %r" % a["near, wider"])
    check(a["beside"].get("tees") == 1 and has(a["beside"], "Revit put a fitting between", "are 15 mm out of line",
                                               "a crooked piece, because branch 102 passes 15 mm from the middle line of the main"),
          "a piece whose ends are out of line is said with its millimetres - %r" % a["beside"])
    check(a["beside, in line"].get("tees") == 1 and "out of line" not in json.dumps(a["beside, in line"]),
          "and a straight one is not - %r" % a["beside, in line"])
    check(a["elbow"].get("elbows") == 1 and a["elbow"].get("fitted") == 1 and not a["elbow"]["findings"],
          "two open ends that meet still get an elbow, and nothing new is said - %r" % a["elbow"])

    # 5b-2959: two branches at one point of a main
    def met(name):
        return a[name].get("said") or a[name]
    both = met("opposite, takeoff")
    check(both.get("taps") == 4 and both.get("unions") == 0 and not both["pieces"],
          "two branches from opposite sides, a type with a takeoff: a tap each, no union over the main - %r" % both)
    both = met("opposite, cross")
    check(both.get("crosses") == 2 and both.get("unions") == 0 and both.get("fitted") == 2 and len(both["pieces"]) == 2
          and "2 joint(s)" in both["summary"] and a["opposite, cross"]["stillJoined"],
          "the same on a type with a cross and no takeoff: a cross at each point, the main cut there - %r" % both)
    check(has(met("opposite, no cross"), "NOTHING was kept", "no cross in the type's Junctions or Crosses rule",
              "never joined to each other over the main"),
          "a type with no cross is refused, and the two are not joined to each other - %r" % met("opposite, no cross"))
    check(met("one side").get("tees") == 1 and met("one side").get("crosses") == 0,
          "one side only is still a tee - %r" % met("one side"))
    check(met("corner, takeoff").get("taps") == 2 and met("corner, takeoff").get("elbows") == 0,
          "two branches at a right angle to each other: a tap each, no elbow in the main - %r" % met("corner, takeoff"))
    check(has(met("corner, cross"), "NOTHING was kept", "not in line with each other"),
          "and where there is no takeoff, no fitting takes them, and it is said - %r" % met("corner, cross"))
    along = met("along")
    check(along.get("fitted") == 0 and "meet inside run 100, which does not end there" in along["summary"]
          and "NOT FITTED" in along["summary"],
          "a union is never made inside a run that does not end there, and the summary says so - %r" % along)

    # 5b-2960: cable tray and conduit
    for name in ("tray", "conduit"):
        check(met(name).get("tees") == 1 and len(met(name)["pieces"]) == 1 and a[name]["stillJoined"]
              and has(met(name), "Revit has no tap for a cable tray or a conduit"),
              "a %s branch gets the tee, and the main's far end keeps its joint - %r" % (name, a[name]))
    for name in ("trays", "conduits"):
        check(met(name).get("crosses") == 2 and met(name).get("unions") == 0 and a[name]["stillJoined"],
              "two %s from opposite sides get a cross - %r" % (name, a[name]))
    check(has(met("no fittings"), "NOTHING was kept", "is a type without fittings, so Revit makes none"),
          "a type without fittings is said to be one - %r" % met("no fittings"))
    for name in ("split tray", "split conduit"):
        said = met(name)
        check(said.get("made") == 1 and a[name]["follows"] == "900"
              and has(said, "100 is the part at the start, 2000 mm long", "the new 900 is the part at the far end, 3000 mm long",
                      "joined straight to each other"),
              "%s: two halves, joined, the far one holding what followed - %r" % (name, a[name]))
    # 5b-2964: a run in a group
    for name, kind in (("split tray in a group", "Cable tray"), ("split conduit in a group", "Conduit"), ("split pipe in a group", "Pipe")):
        said = met(name)
        check(said.get("no") == 1 and said.get("made") == 1 and a[name]["whole"] and a[name]["follows"] == "100"
              and has(said, kind + " 100 was not split, and nothing on it was changed", "in the group 'Riser A' (id 77)", "Edit Group", "Ungroup"),
              "%s: refused by name before it is cut, and the free run beside it is split - %r" % (name, a[name]))
    for name, fitting in (("tee in a group", "tee"), ("tray tee in a group", "tee"), ("cross in a group", "cross")):
        check(has(met(name), "NOTHING was kept", "main 100 was to be cut for a " + fitting, "in the group 'Riser A' (id 77)", "Edit Group", "Ungroup"),
              "%s: the main is not cut, and it and its group are named - %r" % (name, a[name]))
    check(met("tap in a group").get("taps") == 1, "a tap into a main in a group is made as before - %r" % a["tap in a group"])

    # 5b-2961: a gap a person could have meant
    check(len(a["gap 40"]["gaps"]) == 1 and "40 mm apart" in a["gap 40"]["gaps"][0], "40 mm is named - %r" % a["gap 40"])
    check(a["gap 6000"]["gaps"] == [] and "the nearest open ends are 6000 mm apart" in a["gap 6000"]["refused"],
          "6 m is not named as a gap, and the refusal still says how near the nearest two are - %r" % a["gap 6000"])
    check(a["gap chain"]["gaps"] == [] and a["gap chain"].get("elbows") == 1,
          "the two far ends of one joined chain are no gap - %r" % a["gap chain"])

    # 5b-3099: a part never placed yet
    said = a["asleep, union"]["said"] if "said" in a["asleep, union"] else a["asleep, union"]
    check(said.get("unions") == 1 and has(said, "Never placed yet in this model: 'M_union: union' (switched on first)."),
          "a union of a family never placed is fitted, and it is said - %r" % said)
    for name in ("asleep, tee", "asleep, tray"):
        said = a[name].get("said", {}).get("said") or a[name]
        check(said.get("tees") == 1 and has(said, "'M_tee: tee' (switched on first)"),
              "%s: so is a tee, after the tap was refused and taken back - %r" % (name, said))
    check(has(a["asleep, stuck"], "NOTHING was kept", "failed to insert union",
              "Never placed yet in this model: 'M_union: union' (Revit would not switch it on - The symbol cannot be activated)."),
          "a part Revit will not switch on is named, with why - %r" % a["asleep, stuck"])
    check(a["asleep, apart"].get("active") is False and a["asleep, apart"]["said"].get("fitted") == 0,
          "a call that fits nothing switches nothing on - %r" % a["asleep, apart"])
    said = a["asleep, rule"]["said"]
    check(a["asleep, rule"]["active"] and said["left"] == 0 and has(said, "'M_union: union' was never placed yet in this model, so it was switched on"),
          "a part put in a rule stays switched on, and no trial copy is left - %r" % a["asleep, rule"])
    check(has(a["asleep, rule stuck"]["said"], "WARNING: 'M_union: union' was never placed yet", "The symbol cannot be activated"),
          "and one Revit will not switch on is warned about - %r" % a["asleep, rule stuck"])

    # 5b-2951: the split
    check(has(met("split"), "Pipe 100 (5000 mm long) was split at 2000 mm from its start",
              "100 is the part at the far end, 3000 mm long", "the new 900 is the part at the start, 2000 mm long",
              "joined straight to each other, with no coupling"),
          "a split says which id is which piece, how long, and that no coupling is there - %r" % met("split"))

    # 5b-2954: the fall read
    check(a["judged"]["below"] == "101,102", "1 in 100 is not flatter than 1 %%, level and 0.98 %% are - %r" % a["judged"])
    check(has(a["judged"], "3 run(s) measured, 2 of them flatter than 1 %", "level, no fall", "1 riser(s) left out"),
          "the falls, the level run and the riser are said")
    check(a["not judged"]["below"] == "" and has(a["not judged"], "1 % (1 in 100), falls to the end at (3048, 0, -30) mm",
                                                 "No minimum was given"),
          "without a minimum each fall and its low end are said - %r" % a["not judged"])

    # 5b-2955: the fall typed
    for typed in ("1%", "1:100", "1 in 100", "100", "=100"):
        check(a[typed].get("end") == -90, "a fall typed %s moves the end of 9 m by 90 mm - %r" % (typed.strip("="), a[typed]))
    for typed in ("=0.01", "0.01"):
        check(a[typed].get("end") == 0 and has(a[typed]["said"], "that reads as 1 in 0.01; for 1 % type 100"),
              "0.01 is refused with the word to type - %r" % a[typed])
    check(a["steep"].get("end") == 0 and has(a["steep"]["said"], "'steep' is not a fall - write 1%, 1:100, 1 in 100 or 100"),
          "a word that is no fall is refused - %r" % a["steep"])

    # 5b-2953: the circuit
    check(a["numbered"]["circuitNumber"] == "1" and has(a["numbered"], "Created a power circuit numbered 1 with 1 device(s)"),
          "a circuit is said with the number Revit gives it - %r" % a["numbered"])
    waits = a["no number yet"]
    check("unnamed" not in json.dumps(waits) and has(waits, "Revit gives the number when the job is kept"),
          "Revit's place-holder for no name is never said - %r" % waits)


def main():
    print("Tees on a main, falls and circuits (rows 5b-2950, 2951, 2953 to 2956, 2958 to 2961, 2964, 3099)")
    # 5b-2956, as text (see HOW IT RUNS)
    arms = raw("connect-air-terminals")
    check("levelOnDrain" in arms and "SET_MEP_SLOPE" in arms and "Sanitary" in arms and "Vent" in arms,
          "CONNECT_AIR_TERMINALS says that its arms on a drain are level, and which card slopes them")
    # 5b-2958, as text: FIT_MEP_JOINTS takes `elements`, so what it is told to run on is left under that name.
    with io.open(os.path.join(ROOT, "brain", "fragments", "connect-air-terminals", "fragment.yaml"), encoding="utf-8") as fh:
        given = fh.read().split("provides:", 1)[1].split("proof-held:", 1)[0]
    check("elements = runs;" in arms and "- name: elements" in given,
          "CONNECT_AIR_TERMINALS leaves its runs in `elements`, the name FIT_MEP_JOINTS takes them by")
    the_same_block()
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-tees-")
    try:
        answers = build_and_run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if check(answers is not None, "the cards' C# builds and answers every case (%s)" % tfm):
        look(answers)
    print()
    print("%d FAILED" % len(RUNNER.FAILURES) if RUNNER.FAILURES else "All passed.")
    return 1 if RUNNER.FAILURES else 0


if __name__ == "__main__":
    sys.exit(main())
