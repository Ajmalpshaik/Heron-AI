#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Views made are named, a toposolid with a subdivision is not split, a side is locked once,
and a connector sized by its radius says so.

    python tests/test_named_and_refused_first.py
    python tests/test_named_and_refused_first.py <folder>    # another copy of it

WHAT WAS SEEN, on Revit 2024, 2026-12-28 (rows 5b-3156 to 5b-3159)
CREATE_ASSEMBLY_VIEWS answered a number and named none of the six views it made.
EDIT_TOPOSOLID split a toposolid that held a subdivision; Revit refused at the end, and the
other toposolids of the call went back with it. LOCK_NESTED_FAMILY_TO_PLANES run twice put
a second lock on the same two planes. REPORT_FAMILY_CONNECTORS said "size driven by no
parameter" of a connector whose radius follows one.

HOW, AND WHAT IT CANNOT SAY
CREATE_ASSEMBLY_VIEWS runs whole against a small stand-in model (tests/support/cards_run.py).
The look for a lock, and the size words of the two connector cards, are cut out of the C#
that ships and run the same way. The toposolid's order is read. What Revit calls the views,
and how it spells a reference, is NEEDS REAL REVIT.
"""

import io
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "support"))
import cards_run as RUN                                           # noqa: E402

check = RUN.check
CARDS = {"views": "create-assembly-views"}
# key: (card, the first line of the piece, the line after its last)
PIECES = {
    "lock": ("lock-nested-family-to-planes", "    // VERSION 6: is this side", "    foreach (var p in plans)"),
    "report": ("report-family-connectors", "Func<ConnectorElement, string> sizeWords", "\n// "),
    "roles": ("set-family-connector-roles", "Func<ConnectorElement, string> sizeWords", "\n// "),
}

HARNESS = r"""
namespace HeronNamed.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public enum FamilyInstanceReferenceType { Left, Right }
    public enum BuiltInParameter { CONNECTOR_DIAMETER, CONNECTOR_RADIUS, CONNECTOR_WIDTH, CONNECTOR_HEIGHT }
    public enum Domain { DomainHvac, DomainPiping, DomainElectrical }
    public enum ConnectorProfileType { Round, Rectangular }
    public enum AssemblyDetailViewOrientation { ElevationFront, ElevationLeft, ElevationTop }
    public class ElementId
    {
        public static readonly ElementId InvalidElementId = new ElementId(-1L);
        private readonly long _value;
        public ElementId(long value) { _value = value; }
        public override string ToString() { return _value.ToString(); }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other)._value == _value; }
        public override int GetHashCode() { return _value.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public class Element { public ElementId Id; public string Name = ""; }
    public class View : Element { public ElementId AssociatedAssemblyInstanceId = ElementId.InvalidElementId; }
    public class AssemblyInstance : Element { public string AssemblyTypeName; }
    public static class AssemblyViewUtils
    {
        private static View Made(Document doc, ElementId of, string name) { var v = new View { Id = new ElementId(doc.Next++), Name = name, AssociatedAssemblyInstanceId = of }; doc.Model.Add(v); return v; }
        public static View Create3DOrthographic(Document doc, ElementId of) { return Made(doc, of, "3D Ortho"); }
        public static View CreateDetailSection(Document doc, ElementId of, AssemblyDetailViewOrientation way)
        {
            if (doc.NoLeft && way == AssemblyDetailViewOrientation.ElevationLeft) throw new InvalidOperationException("no left view");
            return Made(doc, of, way.ToString());
        }
        public static View CreatePartList(Document doc, ElementId of) { return Made(doc, of, "Part List"); }
        public static View CreateMaterialTakeoff(Document doc, ElementId of) { return Made(doc, of, "Material Takeoff"); }
    }
    public class Reference
    {
        public ElementId ElementId; public string Text;
        public string ConvertToStableRepresentation(Document doc) { return Text; }
    }
    public class ReferenceArray : IEnumerable { public List<Reference> All = new List<Reference>(); public IEnumerator GetEnumerator() { return All.GetEnumerator(); } }
    public class Dimension : Element { public int NumberOfSegments; public bool IsLocked; public ReferenceArray References = new ReferenceArray(); }
    public class Nested : Element
    {
        public IList<Reference> GetReferences(FamilyInstanceReferenceType which) { return new List<Reference> { new Reference { ElementId = Id, Text = which.ToString() } }; }
    }
    public class ConnectorElement { public Domain Domain = Domain.DomainPiping; public ConnectorProfileType Shape; public double Radius = 1, Width = 1, Height = 1; }
    public class Document { public long Next = 700; public bool NoLeft; public List<Element> Model = new List<Element>(); }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private IEnumerable<Element> _from;
        public FilteredElementCollector(Document doc) { _from = doc.Model.ToList(); }
        public FilteredElementCollector OfClass(Type type) { _from = _from.Where(e => type.IsInstanceOfType(e)); return this; }
        public IEnumerator<Element> GetEnumerator() { return _from.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
}

namespace HeronNamed
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronNamed.Stand;
    using Said = System.Collections.Generic.Dictionary<string, object>;

    public static class Program
    {
        public static Said Views(Document doc, IList<Element> elements, bool withPartList, bool withMaterialTakeoff)
        {
#line 1 "create-assembly-views/fragment.cs"
%(views)s
#line default
            return %(views.said)s;
        }

        // One dimension between a side of the nested family and a plane, and the side asked about.
        public static Said Lock(string dimensioned, int toPlane, bool locked, string asked)
        {
            var doc = new Document();
            var nested = new Nested { Id = new ElementId(5) };
            var sides = new List<Tuple<string, string, FamilyInstanceReferenceType, int>>
            {
                Tuple.Create("left", "Left", FamilyInstanceReferenceType.Left, 0), Tuple.Create("right", "Right", FamilyInstanceReferenceType.Right, 0),
            };
            var lockThere = new Dimension { Id = new ElementId(6), IsLocked = locked };
            lockThere.References.All.Add(new Reference { ElementId = nested.Id, Text = dimensioned });
            lockThere.References.All.Add(new Reference { ElementId = new ElementId(toPlane), Text = "plane" });
            doc.Model.Add(lockThere);
%(lock)s
            var one = sides.First(s => s.Item2 == asked);
            return HeronTold.All("there", isLocked(one, nested.GetReferences(one.Item3)[0], new ElementId(9)));
        }

        public static string Size(bool roles, string diameter, string radius)
        {
            Func<ConnectorElement, BuiltInParameter, string> drivenBy = (c, bip) => bip == BuiltInParameter.CONNECTOR_DIAMETER ? diameter
                : bip == BuiltInParameter.CONNECTOR_RADIUS ? radius : null;
            Func<double, string> mm = feet => feet.ToString();
            if (roles) return Roles(drivenBy, mm);
%(report)s
            return sizeWords(new ConnectorElement());
        }

        private static string Roles(Func<ConnectorElement, BuiltInParameter, string> drivenBy, Func<double, string> mm)
        {
%(roles)s
            return sizeWords(new ConnectorElement());
        }

        public static void Main(string[] args)
        {
            foreach (var one in JsonDocument.Parse(File.ReadAllText(args[0])).RootElement.EnumerateArray())
            {
                Func<string, string> at = name => one.GetProperty(name).GetString();
                Said said;
                if (at("card") == "views")
                    said = Views(new Document { NoLeft = at("left") == "no" }, new List<Element> { new AssemblyInstance { Id = new ElementId(3), AssemblyTypeName = "Wall frame 1" } }, true, true);
                else if (at("card") == "lock")
                    said = Lock(at("side"), int.Parse(at("plane")), at("locked") == "yes", at("asked"));
                else
                    said = HeronTold.All("size", Size(at("card") == "roles", at("diameter"), at("radius")));
                Console.WriteLine(JsonSerializer.Serialize(said));
            }
        }
    }
}
"""


def size(card, diameter, radius):
    return {"card": card, "diameter": diameter, "radius": radius}


def lock(side, plane, locked, asked):
    return {"card": "lock", "side": side, "plane": plane, "locked": locked, "asked": asked}


CASES = ([{"card": "views", "left": "yes"}, {"card": "views", "left": "no"},
          lock("Left", "9", "yes", "Left"), lock("Left", "9", "yes", "Right"), lock("Left", "8", "yes", "Left"),
          lock("Left", "9", "no", "Left"), lock("Something Revit spells its own way", "9", "yes", "Left")]
         + [size(card, d, r) for card in ("report", "roles") for d, r in ((None, "Nominal Radius"), ("Nominal Diameter", None), (None, None))])


def the_card(bench, card):
    with io.open(bench.path(card, "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
        return handle.read()


def body(bench):
    print("1. EDIT_TOPOSOLID, read")
    text = the_card(bench, "edit-toposolid")
    branch = text[text.find('else if (how == "split")'):]
    look = branch.find("topo.GetSubDivisionIds()")
    check(0 < look < branch.find("continue;") < branch.find("new List<CurveLoop>()"),
          "a split looks for subdivisions, and leaves the toposolid, before anything is made")

    source = HARNESS
    for key, (card, first, last) in PIECES.items():
        whole = the_card(bench, card)
        start = whole.find(first)
        end = whole.find(last, start)
        if start < 0 or end < 0:
            check(False, "%s: it looks for a lock that is there" % card if key == "lock" else "%s: its size words are found" % card)
            piece = "Func<Tuple<string, string, FamilyInstanceReferenceType, int>, Reference, ElementId, bool> isLocked = (a, b, c) => false;"
        else:
            piece = whole[start:end]
        source = source.replace("%(" + key + ")s", piece)
    answers = bench.run(source, CARDS, CASES)
    check(answers is not None, "the cards' C# builds and runs against the stand-in model")
    if answers is None:
        return
    made, short, there, otherside, otherplane, loose, unread = answers[:7]

    print("2. CREATE_ASSEMBLY_VIEWS")
    said = " ".join(made["findings"])
    check("made 6" in said and all('"%s" (id %d)' % (name, 700 + n) in said for n, name in enumerate(
        ("3D Ortho", "ElevationFront", "ElevationLeft", "ElevationTop", "Part List", "Material Takeoff"))),
        "each of the six is named with its id", said)
    check('"Wall frame 1" (id 3)' in said, "and the assembly they are of", said)
    check(bench.word(CARDS["views"], made) == RUN.KEPT, "the answer is KEPT")
    said = " ".join(short["findings"])
    check("made 5" in said and "ElevationLeft view was not made - no left view" in said, "one Revit did not make is told apart", said)

    print("3. LOCK_NESTED_FAMILY_TO_PLANES")
    check(there["there"], "the same side and the same plane: locked already")
    check(not otherside["there"], "the plane locked to the other side: this side is free")
    check(not otherplane["there"], "the side locked to another plane: free to this one")
    check(not loose["there"], "a dimension that is not locked is no lock")
    check(unread["there"], "a reference that reads as no side at all counts as this one")

    print("4. A round connector's size")
    for n, card in enumerate(("report-family-connectors", "set-family-connector-roles")):
        radius, diameter, neither = [answer["size"] for answer in answers[7 + 3 * n:10 + 3 * n]]
        check(radius.endswith("(radius <- Nominal Radius)"), "%s: followed by its radius" % card, radius)
        check(diameter.endswith("(diameter <- Nominal Diameter)"), "%s: by its diameter, as before" % card, diameter)
        check(neither.endswith("(size driven by no parameter)"), "%s: by nothing, as before" % card, neither)


if __name__ == "__main__":
    sys.exit(RUN.suite("Named, looked at first, and not twice", body))
