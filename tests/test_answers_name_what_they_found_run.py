#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
An answer names what it found, and not only how many.

    python tests/test_answers_name_what_they_found_run.py

Seen on Revit 2024, and not a proof (rows 5b-3139 to 5b-3143):

    TRACE_CONNECTIVITY         counted the ends that touch and are not joined, no ids
    READ_ROOM_GEOMETRY         printed no corner: the outline is curves
    DESCRIBE_ELEMENTS          a type handed in read "(no type)"
    PLACE_FABRIC_REINFORCEMENT every host left out read NOTHING CHANGED, `refused` blank
    CHANGE_ELEMENT_TYPE        "only the TYPE changed", with two transitions added

THE CARDS ARE RUN, all of each, against a stand-in model (tests/support/cards_run).
What Revit itself answers is NEEDS REAL REVIT.

    python tests/test_answers_name_what_they_found_run.py <folder>

runs it on an older tree's cards, to see it fail there.

EXIT CODES: 0 as described, 1 it is not, 3 no .NET SDK here, so NOTHING was checked.
"""

import importlib.util
import os
import sys

_SPEC = importlib.util.spec_from_file_location(
    "cards_run", os.path.join(os.path.dirname(os.path.abspath(__file__)), "support", "cards_run.py"))
RUN = importlib.util.module_from_spec(_SPEC)
_SPEC.loader.exec_module(RUN)
check = RUN.check
CARDS = {"trace": "trace-connectivity", "shape": "read-room-geometry", "say": "describe-elements",
         "mesh": "place-fabric-reinforcement", "swap": "change-element-type"}

HARNESS = r"""
namespace HeronNames.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public enum BuiltInCategory { OST_MechanicalEquipment = -1, OST_ElectricalEquipment = -2, OST_PlumbingFixtures = -3, OST_PlumbingEquipment = -4, OST_DuctCurves = -5, OST_DuctFitting = -6 }
    public enum BuiltInParameter { ROOM_HEIGHT }
    public enum StorageType { Double }
    public enum ConnectorType { End, Curve, Logical }
    public enum ConnectorProfileType { Invalid, Round, Rectangular, Oval }
    public enum SpatialElementBoundaryLocation { Finish }
    public enum FabricLocation { TopOrExternal, BottomOrInternal }
    public enum FamilyPlacementType { OneLevelBased, OneLevelBasedHosted, TwoLevelsBased, WorkPlaneBased, CurveBased, CurveBasedDetail, CurveDrivenStructural, ViewBased, Adaptive, Invalid }
    public class ElementId
    {
        public static readonly ElementId InvalidElementId = new ElementId(-1000);
        public long N; public ElementId(long n) { N = n; } public ElementId(BuiltInCategory c) { N = (long)c; }
        public override string ToString() { return N.ToString(); }
        public override bool Equals(object o) { return o is ElementId && ((ElementId)o).N == N; }
        public override int GetHashCode() { return N.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public class XYZ
    {
        public double X, Y, Z;
        public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; }
        public static XYZ BasisX { get { return new XYZ(1, 0, 0); } }
        public static XYZ BasisY { get { return new XYZ(0, 1, 0); } }
        public static XYZ BasisZ { get { return new XYZ(0, 0, 1); } }
        public XYZ Normalize() { return this; }
        public double DistanceTo(XYZ o) { return Math.Sqrt((X - o.X) * (X - o.X) + (Y - o.Y) * (Y - o.Y) + (Z - o.Z) * (Z - o.Z)); }
    }
    public class Curve { public XYZ A, B, Mid; public XYZ GetEndPoint(int end) { return end == 0 ? A : B; } public XYZ Evaluate(double at, bool normal) { return Mid; } }
    public class Line : Curve { public XYZ Direction { get { return XYZ.BasisX; } } }
    public class Arc : Curve { }
    public class Category { public ElementId Id; public string Name; }
    public class Parameter { public bool HasValue; public StorageType StorageType; public double AsDouble() { return 0; } }
    public class Location { }
    public class LocationCurve : Location { public Curve Curve; }
    public class Element
    {
        public Document Document; public ElementId Id; public string Name = ""; public Category Category; public Location Location;
        public ElementId Type = ElementId.InvalidElementId; public bool IsValidObject = true;
        public string UniqueId { get { return "u" + Id; } }
        public ElementId GetTypeId() { return Type; }
        public bool IsValidType(ElementId one) { return true; }
        public ICollection<ElementId> GetValidTypes() { return new List<ElementId>(); }
        public Parameter get_Parameter(BuiltInParameter one) { return null; }
        // A duct given another type: Revit puts a transition at each joined end when it draws up again -
        // or, for a round one, only when the change is kept, which this run never sees.
        public virtual ElementId ChangeTypeId(ElementId to)
        {
            Type = to;
            var duct = this as MEPCurve;
            if (duct != null && Document.GetElement(to).Name == "New") Document.Waiting += 2;
            if (duct != null && Document.GetElement(to).Name == "Round")
                foreach (var end in duct.ConnectorManager.Connectors) { end.Shape = ConnectorProfileType.Round; end.Radius = 125 / 304.8; }
            return ElementId.InvalidElementId;
        }
    }
    public class ElementType : Element { public string FamilyName = ""; }
    public class Family : Element { public FamilyPlacementType FamilyPlacementType; }
    public class FamilySymbol : ElementType { public Family Family; }
    public class View : Element { public bool IsTemplate; }
    public class ViewSheet : View { public string SheetNumber; }
    public class ConnectorSet : List<Connector> { }
    public class Connector { public Element Owner; public XYZ Origin; public ConnectorType ConnectorType; public ConnectorSet AllRefs = new ConnectorSet();
        public ConnectorProfileType Shape = ConnectorProfileType.Rectangular; public double Width = 300 / 304.8, Height = 200 / 304.8, Radius; }
    public class ConnectorManager { public ConnectorSet Connectors = new ConnectorSet(); }
    public class MEPModel { public ConnectorManager ConnectorManager = new ConnectorManager(); }
    public class MEPCurve : Element { public ConnectorManager ConnectorManager = new ConnectorManager(); }
    public class FamilyInstance : Element { public MEPModel MEPModel = new MEPModel(); public FamilySymbol Symbol; }
    public class SpatialElementBoundaryOptions { public SpatialElementBoundaryLocation SpatialElementBoundaryLocation; }
    public class BoundarySegment { public Curve Curve; public Curve GetCurve() { return Curve; } }
    public class SpatialElement : Element
    {
        public double Area; public IList<IList<BoundarySegment>> Loops = new List<IList<BoundarySegment>>();
        public IList<IList<BoundarySegment>> GetBoundarySegments(SpatialElementBoundaryOptions o) { return Loops; }
    }
    public class Floor : Element { }
    public class Wall : Element { }
    public class FabricSheetType : ElementType { }
    public class FabricAreaType : ElementType
    {
        public static ElementId CreateDefaultFabricAreaType(Document doc) { return doc.Add(new FabricAreaType { Name = "Default" }, 70).Id; }
    }
    public class FabricArea : Element
    {
        public FabricLocation FabricLocation; public ElementId FabricSheetTypeId;
        public static FabricArea Create(Document doc, Element host, XYZ major, ElementId area, ElementId sheet)
        {
            if (host.Name == "Too thin") throw new InvalidOperationException("the cover does not fit");
            return doc.Add(new FabricArea { FabricSheetTypeId = sheet }, 80);
        }
        public IList<ElementId> GetFabricSheetElementIds() { return new List<ElementId> { new ElementId(81), new ElementId(82) }; }
    }
    public class RebarHostData
    {
        public Element Host;
        public static bool IsValidHost(Element host) { return true; }
        public static RebarHostData GetRebarHostData(Element host) { return new RebarHostData { Host = host }; }
        public IList<FabricArea> GetFabricAreasInHost() { return Host.Name == "Has it" ? new List<FabricArea> { new FabricArea() } : new List<FabricArea>(); }
    }
    public class Selection { public ICollection<ElementId> GetElementIds() { return new List<ElementId>(); } }
    public class UIDocument { public Document Document; public Selection Selection = new Selection(); }
    public class Document
    {
        public Dictionary<ElementId, Element> All = new Dictionary<ElementId, Element>();
        public int Waiting;
        public T Add<T>(T one, long id) where T : Element { one.Document = this; one.Id = new ElementId(id); All[one.Id] = one; return one; }
        public Element GetElement(ElementId id) { Element found; return id != null && All.TryGetValue(id, out found) ? found : null; }
        public void Delete(ElementId id) { All.Remove(id); }
        public void Regenerate()
        {
            for (; Waiting > 0; Waiting--)
                Add(new FamilyInstance { Name = "Transition", Category = new Category { Id = new ElementId(BuiltInCategory.OST_DuctFitting), Name = "Duct Fittings" } }, 500 + Waiting);
        }
    }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private IEnumerable<Element> _all;
        public FilteredElementCollector(Document doc) { _all = doc.All.Values.ToList(); }
        public FilteredElementCollector OfClass(Type one) { _all = _all.Where(e => one.IsInstanceOfType(e)).ToList(); return this; }
        public IEnumerator<Element> GetEnumerator() { return _all.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
}

namespace HeronNames
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronNames.Stand;

    public static class Trace
    {
        public static object Run(Element start, IList<Element> elements, double tolerance)
        {
#line 1 "trace-connectivity/fragment.cs"
%(trace)s
#line default
            return %(trace.said)s;
        }
    }
    public static class Shape
    {
        public static object Run(SpatialElement room)
        {
#line 1 "read-room-geometry/fragment.cs"
%(shape)s
#line default
            return %(shape.said)s;
        }
    }
    public static class Say
    {
        public static object Run(IList<Element> elements)
        {
#line 1 "describe-elements/fragment.cs"
%(say)s
#line default
            return new { lines = described.Values.ToList(), noType = noType.Count };
        }
    }
    public static class Mesh
    {
        public static object Run(Document doc, IList<Element> elements, string fabricSheetType, string majorDirection, string location, string fabricAreaType)
        {
#line 1 "place-fabric-reinforcement/fragment.cs"
%(mesh)s
#line default
            var all = %(mesh.said)s;
            all["typeStays"] = doc.All.Values.OfType<FabricAreaType>().Any();
            return all;
        }
    }
    public static class Swap
    {
        public static object Run(Document doc, UIDocument uidoc, IList<Element> elements, ElementId newTypeId, string typeFrom)
        {
#line 1 "change-element-type/fragment.cs"
%(swap)s
#line default
            return %(swap.said)s;
        }
    }

    public static class Program
    {
        const double F = 304.8;
        private static Category Ducts { get { return new Category { Id = new ElementId(BuiltInCategory.OST_DuctCurves), Name = "Ducts" }; } }

        private static MEPCurve Duct(Document doc, long id, double from, double to)
        {
            var made = doc.Add(new MEPCurve { Category = Ducts }, id);
            foreach (var x in new[] { from, to })
                made.ConnectorManager.Connectors.Add(new Connector { Owner = made, Origin = new XYZ(x / F, 1000 / F, 2700 / F) });
            return made;
        }
        private static void Join(Connector a, Connector b) { a.AllRefs.Add(b); b.AllRefs.Add(a); }

        private static object TraceOne(string kind)
        {
            var doc = new Document();
            if (kind == "nothing") return Trace.Run(null, new List<Element>(), 1);
            var one = Duct(doc, 11, 0, 2000); var two = Duct(doc, 12, 2000, 4000); var three = Duct(doc, 13, 4000, 6000);
            var unit = doc.Add(new FamilyInstance { Category = new Category { Id = new ElementId(BuiltInCategory.OST_MechanicalEquipment), Name = "Mechanical Equipment" } }, 14);
            unit.MEPModel.ConnectorManager.Connectors.Add(new Connector { Owner = unit, Origin = new XYZ(0, 1000 / F, 2700 / F) });
            Join(unit.MEPModel.ConnectorManager.Connectors[0], one.ConnectorManager.Connectors[0]);
            Join(two.ConnectorManager.Connectors[1], three.ConnectorManager.Connectors[0]);
            // Between 11 and 12 the ends touch; joined only in "joined".
            if (kind == "joined") Join(one.ConnectorManager.Connectors[1], two.ConnectorManager.Connectors[0]);
            return Trace.Run(kind == "from" ? unit : null, new List<Element> { unit, one, two, three }, 1);
        }

        private static IList<BoundarySegment> Loop(params double[] xy)
        {
            var made = new List<BoundarySegment>();
            for (var i = 0; i < xy.Length; i += 2)
                made.Add(new BoundarySegment { Curve = new Line { A = new XYZ(xy[i] / F, xy[i + 1] / F, 0), B = new XYZ(xy[(i + 2) % xy.Length] / F, xy[(i + 3) % xy.Length] / F, 0) } });
            return made;
        }
        private static object ShapeOne(string kind)
        {
            var room = new SpatialElement { Area = 100 };
            if (kind == "open") return Shape.Run(room);
            var outline = Loop(0, 0, 6000, 0, 6000, 4000, 0, 4000);
            if (kind == "curved") outline[1] = new BoundarySegment { Curve = new Arc { A = new XYZ(6000 / F, 0, 0), B = new XYZ(6000 / F, 4000 / F, 0), Mid = new XYZ(8000 / F, 2000 / F, 0) } };
            room.Loops.Add(outline);
            if (kind == "column") room.Loops.Add(Loop(1000, 1000, 1400, 1000, 1400, 1400, 1000, 1400));
            return Shape.Run(room);
        }

        private static object SayOne()
        {
            var doc = new Document();
            var type = doc.Add(new ElementType { FamilyName = "Rectangular Duct", Name = "Taps", Category = Ducts }, 30);
            var duct = doc.Add(new MEPCurve { Category = Ducts, Type = type.Id }, 31);
            var line = doc.Add(new Element { Category = new Category { Name = "Lines" } }, 32);
            return Say.Run(new List<Element> { type, duct, line });
        }

        private static object MeshOne(string kind)
        {
            var doc = new Document();
            doc.Add(new FabricSheetType { Name = "A393" }, 60);
            if (kind != "thin" && kind != "good, no type") doc.Add(new FabricAreaType { Name = "Mesh" }, 61);
            var hosts = new List<Element>();
            if (kind != "none") hosts.Add(doc.Add(new Floor { Name = kind == "has" || kind == "mixed" ? "Has it" : kind == "thin" ? "Too thin" : "Slab 200", Category = new Category { Name = "Floors" } }, 62));
            if (kind == "mixed") hosts.Add(doc.Add(new Floor { Name = "Slab 200", Category = new Category { Name = "Floors" } }, 63));
            return Mesh.Run(doc, hosts, "A393", "x", "bottom", "only");
        }

        private static object SwapOne(string kind)
        {
            var doc = new Document();
            var old = doc.Add(new ElementType { Name = "Old" }, 40); var wanted = doc.Add(new ElementType { Name = kind == "duct" || kind == "wall" ? "New" : kind == "same" ? "Taps" : "Round" }, 41);
            var one = kind != "wall" ? (Element)Duct(doc, 42, 0, 2000) : doc.Add(new Wall(), 42);
            one.Type = old.Id;
            doc.Add(new FamilyInstance { Name = "Elbow", Category = new Category { Name = "Duct Fittings" } }, 43);
            if (kind == "round" || kind == "same" || kind == "round, one already other")
                foreach (var at in new[] { 0, 1 })
                {
                    var fitting = doc.Add(new FamilyInstance { Name = "Elbow", Category = new Category { Name = "Duct Fittings" } }, 44 + at);
                    var end = ((MEPCurve)one).ConnectorManager.Connectors[at];
                    fitting.MEPModel.ConnectorManager.Connectors.Add(new Connector { Owner = fitting, Origin = end.Origin });
                    if (at == 1 && kind != "round" && kind != "same") fitting.MEPModel.ConnectorManager.Connectors[0].Width = 400 / F;
                    Join(end, fitting.MEPModel.ConnectorManager.Connectors[0]);
                }
            return Swap.Run(doc, new UIDocument(), new List<Element> { one }, wanted.Id, "none");
        }

        public static int Main(string[] args)
        {
            foreach (var one in JsonDocument.Parse(File.ReadAllText(args[0])).RootElement.EnumerateArray())
            {
                var what = one[0].GetString(); var kind = one[1].GetString();
                Console.WriteLine(JsonSerializer.Serialize(what == "trace" ? TraceOne(kind) : what == "shape" ? ShapeOne(kind)
                    : what == "say" ? SayOne() : what == "mesh" ? MeshOne(kind) : SwapOne(kind)));
            }
            return 0;
        }
    }
}
"""

CASES = [["trace", "touching"], ["trace", "joined"], ["trace", "from"], ["trace", "nothing"],
         ["shape", "column"], ["shape", "curved"], ["shape", "open"], ["say", ""],
         ["mesh", "good"], ["mesh", "has"], ["mesh", "mixed"], ["mesh", "none"], ["mesh", "thin"], ["mesh", "good, no type"],
         ["swap", "duct"], ["swap", "wall"], ["swap", "round"], ["swap", "round, one already other"], ["swap", "same"], ["swap", "free"]]


def body(bench):
    # An older card has not every value; what it lacks is read as nothing.
    said = bench.run(HARNESS, CARDS, CASES)
    if not check(said is not None, "the cards' C# builds and answers every case (%s)" % bench.tfm):
        return
    touching, joined, walk, nothing, column, curved, open_room, say, \
        good, has, mixed, none, thin, made, duct, wall, round_duct, one_other, same, free = said

    def told(answer):
        return " ".join(answer.get("findings") or [])

    print("\n1. TRACE_CONNECTIVITY (row 5b-3139)")
    check(touching["islandCount"] == 2 and touching["joinedByGeometry"] == 2, "two networks and two ends that touch, as before", touching)
    check(touching.get("touching") == ["Ducts 11 and Ducts 12 at (2000, 1000, 2700) mm"], "the place where they touch, once, with both ids", touching.get("touching"))
    check("4 element(s) in 2 network(s)" in told(touching) and "1 network(s) hold no equipment" in told(touching)
          and "2 element(s), with Ducts 12" in told(touching) and "TOUCH AND ARE NOT JOINED" in told(touching),
          "in words: the networks, the one nothing feeds, and the place", told(touching))
    check(joined["islandCount"] == 1 and joined.get("touching") == [] and "NOT JOINED" not in told(joined) and "hold no equipment" not in told(joined),
          "joined: one network and nothing to say of it", joined)
    check(len(walk["reached"]) == 4 and walk.get("touching") == ["Ducts 11 and Ducts 12 at (2000, 1000, 2700) mm"]
          and "From Mechanical Equipment 14: 4 element(s) reached" in told(walk), "walked from the unit: the same place, once", walk)
    check("Nothing was handed in" in told(nothing), "nothing handed in is said", nothing)

    print("\n2. READ_ROOM_GEOMETRY (row 5b-3140)")
    check(column.get("corners") == ["outline, x,y in mm: 0,0; 6000,0; 6000,4000; 0,4000", "hole 1, x,y in mm: 1000,1000; 1400,1000; 1400,1400; 1000,1400"],
          "the outline and the hole, corner by corner in mm", column.get("corners"))
    check(len(column["boundary"]) == 4 and len(column["holes"]) == 4, "the curves are as they were")
    check("6000,0; curved through 8000,2000; 6000,4000" in " ".join(curved.get("corners") or []), "a curved side says where it bends", curved.get("corners"))
    check(open_room.get("corners") == [] and open_room["unbounded"] is True, "a room that does not close has none")

    print("\n3. DESCRIBE_ELEMENTS (row 5b-3141)")
    check(say["lines"] == ["Ducts | type Rectangular Duct : Taps | id 30", "Ducts | Rectangular Duct : Taps | id 31", "Lines | (no type) | id 32"]
          and say["noType"] == 1, "a type by its family and name, a duct and a line as before", say)

    print("\n4. PLACE_FABRIC_REINFORCEMENT (row 5b-3142)")
    word = lambda answer: bench.word("place-fabric-reinforcement", answer)
    check(word(good) == RUN.KEPT and good["refused"] == "" and good["sheets"] == 2, "a slab that takes it reads KEPT", good)
    check(word(has) == RUN.REFUSED and "already holds 1 fabric area(s)" in has["refused"], "the only slab has it already: REFUSED, and why", (word(has), has["refused"]))
    check(word(mixed) == RUN.KEPT and mixed["refused"] == "" and len(mixed["skipped"]) == 1, "one of two: KEPT, the other in skipped", mixed)
    check(word(none) == RUN.REFUSED and "No slab or wall was handed in" in none["refused"], "nothing handed in: REFUSED", (word(none), none["refused"]))
    check(word(thin) == RUN.REFUSED and "the cover does not fit" in thin["refused"] and not thin["typeStays"],
          "Revit refused it: its words, and no fabric area type left behind", thin)
    check(word(made) == RUN.KEPT and made["typeStays"] and "default one was made" in told(made), "and one made for a slab that took it stays, and is said", made)

    print("\n5. CHANGE_ELEMENT_TYPE (row 5b-3143)")
    check(duct["changed"] == 1 and "Revit itself ADDED 2 Duct Fittings (" in told(duct) and "On the elements you gave, only the TYPE changed" in told(duct),
          "the two transitions are named", told(duct))
    check(" 43" not in told(duct) and "(43" not in told(duct), "and a fitting that was there is not")
    check("Revit itself" not in told(wall) and "Only the TYPE changed" in told(wall), "where nothing came with it, the sentence is as before", told(wall))
    check("At 2 joined end(s)" in told(round_duct) and "42 (round 250) to 44 (Rectangular 200x300); 42 (round 250) to 45" in told(round_duct)
          and "when the change is kept" in told(round_duct) and "On the elements you gave, only the TYPE changed, and their size with it" in told(round_duct),
          "a transition that comes only when the change is kept is said beforehand, with the ids", told(round_duct))
    check("At 1 joined end(s)" in told(one_other) and "to 45" not in told(one_other), "an end that fitted badly before is not this change's doing", told(one_other))
    for what, got in (("the same shape and size", same), ("a duct joined to nothing", free)):
        check("joined end(s)" not in told(got) and "Revit itself" not in told(got), what + ": no word of a transition", told(got))


if __name__ == "__main__":
    sys.exit(RUN.suite("An answer names what it found (rows 5b-3139 to 5b-3143)", body))
