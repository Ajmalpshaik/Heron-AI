#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The speed in a LINED duct, and the size one is given, are worked out on the free
size inside the lining - the two cards' own C#, run against a stand-in model.

    python tests/test_lined_duct_speed.py

WHY THIS EXISTS
---------------
Rows 5b-2520 and 5b-2521, seen in Revit 2024. A duct's Width, Height and
Diameter are the OUTSIDE of its lining. MEASURE_MEP_VELOCITY divided the flow by
that area: a lined 14"x4" at 700 CFM read 9.144 m/s where Revit's own Velocity
is 20.950. So a lined duct far too fast was never in `overLimit`, and all 77 of
them came back in `disagrees` with no word of why. AUTO_SIZE_MEP picked a size
the same way, so on a lined duct it picked one too small.

AND AN OVAL IS SIZED ON ITS OWN AREA (row 5b-2522). AUTO_SIZE_MEP divided the area
the air needs by the held side, as for a rectangle, so an oval came out a size too
small and its speed too low. Section 5 holds the size, the speed on the oval's own
area (the same line of C# as MEASURE_MEP_VELOCITY's), and what is refused: one that
would have to stand on end, one past the list, one whose shape cannot be read. What
Revit lets an oval be is NOT known here: NEEDS REAL REVIT.

THE TWO DUCTS MEASURED ARE CASES HERE. Both agree with Revit to a thousandth
with a lining of 25 mm on every side. With a whole inch neither does, which is
why the thickness is read as a number and never off the text of "Free Size".

HOW
---
As tests/test_family_tables_time_limit.py: each fragment.cs whole, compiled
against a small stand-in. What the stand-in answers is written here; the
arithmetic is the card's own. No vendor type is named.

WHAT IT CANNOT SAY
------------------
Which of Revit's parameters called "Lining Thickness" a real duct carries, and
how Revit works an oval's own speed. A pass is NOT a proof: NEEDS REAL REVIT.
Exits 3 when .NET is absent or cannot build here, which is NOT a pass.
"""

import importlib.util
import io
import json
import math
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

CARDS = os.path.join(RUNNER.ROOT, "brain", "fragments")
VELOCITY = os.path.join(CARDS, "measure-mep-velocity", "impl", "any", "fragment.cs")
SIZING = os.path.join(CARDS, "auto-size-mep", "impl", "any", "fragment.cs")

STAND_INS = r"""
namespace HeronLined.Stand
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    public enum BuiltInParameter { RBS_DUCT_FLOW_PARAM, RBS_CURVE_DIAMETER_PARAM, RBS_CURVE_WIDTH_PARAM,
        RBS_CURVE_HEIGHT_PARAM, RBS_VELOCITY, RBS_REFERENCE_LINING_THICKNESS }
    public enum StorageType { Double, Integer }
    public enum ConnectorProfileType { Round, Rectangular, Oval }

    public class ElementId
    {
        public readonly long Value;
        public ElementId(long value) { Value = value; }
        public override string ToString() { return Value.ToString(System.Globalization.CultureInfo.InvariantCulture); }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other).Value == Value; }
        public override int GetHashCode() { return Value.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public class Parameter
    {
        public double Is;
        public bool HasValue { get { return true; } }
        public StorageType StorageType { get { return StorageType.Double; } }
        public double AsDouble() { return Is; }
        public string AsValueString() { return Is.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture); }
        public bool Set(double value) { Is = value; return true; }
    }
    public class Element
    {
        public ElementId Id;
        public ElementId Type = new ElementId(-1);
        public Document Document;
        public Dictionary<BuiltInParameter, Parameter> Has = new Dictionary<BuiltInParameter, Parameter>();
        public Parameter get_Parameter(BuiltInParameter which) { Parameter one; return Has.TryGetValue(which, out one) ? one : null; }
        public ElementId GetTypeId() { return Type; }
    }
    // No duct here is in a system: the open ends of one are tests/test_open_ends_lower_the_flow.py's.
    public enum ConnectorType { End, Curve, Surface }
    public enum Domain { DomainHvac }
    public class Connector { public ConnectorType ConnectorType; public Domain Domain; public ConnectorSet AllRefs; public Element Owner; }
    public class ConnectorSet : List<Connector> { }
    public class ConnectorManager { public ConnectorSet Connectors = new ConnectorSet(); }
    public class ElementSet : List<Element> { }
    public class MEPSystem : Element { public Element BaseEquipment; }
    public class MechanicalSystem : MEPSystem { public ElementSet DuctNetwork = new ElementSet(); }
    public class MEPModel { public ConnectorManager ConnectorManager; }
    public class FamilyInstance : Element { public MEPModel MEPModel; }
    public class MEPCurve : Element { public MEPSystem MEPSystem; public ConnectorManager ConnectorManager = new ConnectorManager(); }
    public class Duct : MEPCurve { }
    public class FlexDuct : MEPCurve { }
    public class DuctType : Element
    {
        public ConnectorProfileType Is;
        public bool Unreadable;
        public ConnectorProfileType Shape { get { if (Unreadable) throw new InvalidOperationException("no shape"); return Is; } }
    }
    public class InsulationLiningBase : Element
    {
        public ElementId Host;
        public double Is;
        public bool Unreadable;
        public double Thickness { get { if (Unreadable) throw new InvalidOperationException("no"); return Is; } }
        public static ICollection<ElementId> GetLiningIds(Document doc, ElementId id)
        {
            if (!(doc.GetElement(id) is Duct)) throw new ArgumentException("This id does not represent a duct, fitting, or accessory element.");
            if (doc.ListingFails) throw new InvalidOperationException("not now");
            return doc.Model.Values.OfType<DuctLining>().Where(l => l.Host == id).Select(l => l.Id).ToList();
        }
    }
    public class DuctLining : InsulationLiningBase { }
    public class Document
    {
        public bool ListingFails;
        public Dictionary<long, Element> Model = new Dictionary<long, Element>();
        public Element GetElement(ElementId id) { Element one; return Model.TryGetValue(id.Value, out one) ? one : null; }
        public void Regenerate() { }
    }
    public static class UnitTypeId { public static object LitersPerSecond = "L/s"; }
    public static class UnitUtils { public static double ConvertFromInternalUnits(double value, object unit) { return value * 28.316846592; } }
}
"""

HARNESS = r"""
namespace HeronLined
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronLined.Stand;

    public static class Card
    {
        public static Dictionary<string, object> Speed(IList<Element> elements, double maximumVelocity)
        {
#line 1 "measure-mep-velocity/fragment.cs"
%(velocity)s
#line default
            return new Dictionary<string, object> {
                { "velocity", velocity.ToDictionary(p => p.Key.ToString(), p => p.Value) },
                { "over", overLimit.Select(i => i.Value) }, { "disagrees", disagrees.Select(i => i.Value) },
                { "noFlow", noFlow.Select(i => i.Value) }, { "lined", %(lined)s.Select(i => i.Value) },
                { "notMeasured", %(notMeasured)s.Select(i => i.Value) }, { "findings", %(findings)s } };
        }

        public static Dictionary<string, object> Size(Document doc, IList<Element> elements, double targetVelocity,
            IList<double> roundSizesMm, IList<double> rectSizesMm, bool holdWidth)
        {
#line 1 "auto-size-mep/fragment.cs"
%(sizing)s
#line default
            return new Dictionary<string, object> { { "sized", sized }, { "findings", findings },
                { "refused", refused }, { "noFlow", noFlow.Select(i => i.Value) } };
        }
    }

    public static class Program
    {
        static void Give(Element to, BuiltInParameter which, JsonElement from, string name)
        {
            JsonElement value;
            if (from.TryGetProperty(name, out value) && value.ValueKind == JsonValueKind.Number)
                to.Has[which] = new Parameter { Is = value.GetDouble() };
        }

        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    var doc = new Document { ListingFails = one.GetProperty("listingFails").GetBoolean() };
                    var ducts = new List<Element>();
                    foreach (var item in one.GetProperty("ducts").EnumerateArray())
                    {
                        var duct = item.GetProperty("flex").GetBoolean() ? (Element)new FlexDuct() : new Duct();
                        duct.Id = new ElementId(item.GetProperty("id").GetInt64());
                        duct.Document = doc;
                        var type = new DuctType { Id = new ElementId(duct.Id.Value + 10000),
                            Is = item.GetProperty("oval").GetBoolean() ? ConnectorProfileType.Oval : ConnectorProfileType.Rectangular,
                            Unreadable = item.GetProperty("noShape").GetBoolean() };
                        duct.Type = type.Id;
                        doc.Model[type.Id.Value] = type;
                        doc.Model[duct.Id.Value] = duct;
                        Give(duct, BuiltInParameter.RBS_DUCT_FLOW_PARAM, item, "flow");
                        Give(duct, BuiltInParameter.RBS_CURVE_DIAMETER_PARAM, item, "d");
                        Give(duct, BuiltInParameter.RBS_CURVE_WIDTH_PARAM, item, "w");
                        Give(duct, BuiltInParameter.RBS_CURVE_HEIGHT_PARAM, item, "h");
                        Give(duct, BuiltInParameter.RBS_VELOCITY, item, "revit");
                        Give(duct, BuiltInParameter.RBS_REFERENCE_LINING_THICKNESS, item, "liningSaid");
                        JsonElement layer;
                        if (item.TryGetProperty("liningThere", out layer) && layer.ValueKind == JsonValueKind.Number)
                            doc.Model[duct.Id.Value + 20000] = new DuctLining { Id = new ElementId(duct.Id.Value + 20000),
                                Host = duct.Id, Is = layer.GetDouble(), Unreadable = item.GetProperty("unreadable").GetBoolean() };
                        ducts.Add(duct);
                    }
                    var said = one.GetProperty("card").GetString() == "speed"
                        ? Card.Speed(ducts, one.GetProperty("limit").GetDouble())
                        : Card.Size(doc, ducts, one.GetProperty("limit").GetDouble(), new List<double> { 100, 150, 200, 250, 300, 350, 400 },
                            new List<double> { 100, 150, 200, 250, 300, 350, 400 }, one.GetProperty("holdWidth").GetBoolean());
                    foreach (var name in new[] { "D", "W", "H" })
                        said[name] = ducts.Select(d => d.get_Parameter(name == "D" ? BuiltInParameter.RBS_CURVE_DIAMETER_PARAM
                            : name == "W" ? BuiltInParameter.RBS_CURVE_WIDTH_PARAM : BuiltInParameter.RBS_CURVE_HEIGHT_PARAM))
                            .Select(p => p == null ? 0.0 : Math.Round(p.AsDouble() * 304.8, 3));
                    Console.WriteLine(JsonSerializer.Serialize(said));
                }
            return 0;
        }
    }
}
"""

FT = 304.8
CFM700 = 700 / 60.0                    # cubic feet a second
LINING = 25.0 / FT                     # the lining the measured numbers are of


def duct(number, flow=CFM700, d=None, w=None, h=None, oval=False, revit=None, said=None, there=None,
         unreadable=False, flex=False, no_shape=False):
    """`said` is the duct's own Lining Thickness; `there` is a lining element on it."""
    def feet(mm):
        return None if mm is None else mm / FT
    return {"id": number, "flow": flow, "d": feet(d), "w": feet(w), "h": feet(h), "oval": oval,
            "revit": None if revit is None else revit / 0.3048, "liningSaid": said, "liningThere": there,
            "unreadable": unreadable, "flex": flex, "noShape": no_shape}


def case(card, ducts, limit, hold=True, listing_fails=False):
    return {"card": card, "ducts": ducts, "limit": limit, "holdWidth": hold, "listingFails": listing_fails}


BARE = [duct(1, w=355.6, h=101.6, said=0.0), duct(2, d=203.2, said=0.0), duct(3, w=600, h=300, oval=True, said=0.0),
        duct(4, w=355.6, h=101.6), duct(5, flow=0.0, w=300, h=300), duct(6), duct(7, d=203.2, flex=True)]
WAS = [CFM700 / ((355.6 / FT) * (101.6 / FT)) * 0.3048,
       CFM700 / (math.pi * (203.2 / FT / 2.0) * (203.2 / FT / 2.0)) * 0.3048,
       CFM700 / ((600 / FT - 300 / FT) * (300 / FT) + math.pi * (300 / FT) * (300 / FT) / 4.0) * 0.3048]

CASES = {
    "not lined": case("speed", BARE, 5.0),
    "not lined, resized since": case("speed", [duct(1, w=500, h=500, revit=9.0)], 5.0),
    "lined, as measured": case("speed", [duct(1, w=355.6, h=101.6, revit=20.950, said=LINING, there=LINING),
                                         duct(2, d=203.2, revit=17.922, said=LINING, there=LINING),
                                         duct(3, w=600, h=300, said=0.0)], 15.0),
    "lined, the duct does not say": case("speed", [duct(1, w=355.6, h=101.6, revit=20.950, there=LINING)], 15.0),
    "lined, the duct says none": case("speed", [duct(1, w=355.6, h=101.6, revit=20.950, said=0.0, there=LINING)], 15.0),
    "lined oval": case("speed", [duct(1, w=650, h=350, oval=True, said=LINING)], 5.0),
    "all lining": case("speed", [duct(1, w=355.6, h=50, said=LINING), duct(2, d=40, said=LINING),
                                 duct(3, w=300, h=300, said=0.0)], 5.0),
    "lining not readable": case("speed", [duct(1, w=355.6, h=101.6, there=LINING, unreadable=True)], 5.0),
    "lining not listed": case("speed", [duct(1, w=355.6, h=101.6)], 5.0, listing_fails=True),
    "size, not lined": case("size", [duct(1, w=355.6, h=101.6, said=0.0), duct(2, d=203.2, said=0.0), duct(5, flow=0.0, d=200)], 5.0),
    "size, not lined, height held": case("size", [duct(1, w=355.6, h=250, said=0.0)], 5.0, hold=False),
    "size, lined": case("size", [duct(1, w=300, h=100, said=LINING), duct(2, d=200, said=LINING)], 5.0),
    "size, lined, height held": case("size", [duct(1, w=300, h=300, there=LINING)], 5.0, hold=False),
    "size, all lining": case("size", [duct(1, w=50, h=300, said=LINING), duct(2, w=300, h=300, said=0.0)], 5.0),
    "size, past the list": case("size", [duct(1, w=200, h=300, said=LINING), duct(2, flow=CFM700 * 2, d=300, said=LINING)], 5.0),
    "size, oval": case("size", [duct(1, w=350, h=150, oval=True, said=0.0), duct(2, w=400, h=150, oval=True, said=LINING),
                                duct(3, w=350, h=150, said=0.0)], 5.0),
    "size, oval, height held": case("size", [duct(1, w=300, h=200, oval=True), duct(2, flow=CFM700 / 3, w=400, h=300, oval=True)],
                                    5.0, hold=False),
    "size, oval on end": case("size", [duct(1, w=250, h=400, oval=True)], 5.0),
    "size, oval, nothing fits": case("size", [duct(1, w=250, h=150, oval=True), duct(2, w=325, h=150, flow=CFM700 * 1.2, oval=True),
                                              duct(3, w=40, h=20, oval=True, said=LINING), duct(4, w=350, h=150, oval=True)], 5.0),
    "size, oval past the list": case("size", [duct(1, w=300, h=150, oval=True)], 5.0, hold=False),
    "size, shape not readable": case("size", [duct(1, w=350, h=150, no_shape=True), duct(2, w=350, h=150, said=0.0)], 5.0),
    "size, lining not readable": case("size", [duct(1, w=355.6, h=100, there=LINING, unreadable=True)], 5.0),
}


def run(tfm, work):
    def card_text(path):
        with io.open(path, encoding="utf-8") as fh:
            return fh.read()
    speed = card_text(VELOCITY)

    def there(name, otherwise):
        # Asked for only where the card has it, so an older card still builds
        # here and fails on what it answers.
        return name if "var %s " % name in speed else otherwise
    text = (HARNESS.replace("%(velocity)s", speed).replace("%(sizing)s", card_text(SIZING))
            .replace("%(lined)s", there("lined", "new List<ElementId>()"))
            .replace("%(notMeasured)s", there("notMeasured", "new List<ElementId>()"))
            .replace("%(findings)s", there("findings", "new List<string>()")))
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


def near(value, wanted, by=0.002):
    return value is not None and abs(value - wanted) <= by


def main():
    print("A lined duct is measured and sized on its free size (rows 5b-2520, 5b-2521)")
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-lined-")
    try:
        said = run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(said is not None, "both cards' C# builds and answers every case (%s)" % tfm):
        return 1

    print("1. The speed, and nothing moved where there is no lining")
    got = said["not lined"]
    check([got["velocity"].get(str(n)) for n in (1, 2, 3)] == WAS and got["velocity"].get("4") == WAS[0]
          and got["velocity"].get("7") == WAS[1],
          "without a lining the numbers are version 2's to the last digit")
    check(got["noFlow"] == [5, 6] and got["findings"] == [] and got["lined"] == [] and got["notMeasured"] == [],
          "and there is nothing more to say about them - got %s" % got["findings"])
    got = said["not lined, resized since"]
    check(got["disagrees"] == [1] and len(got["findings"]) == 1 and "Revit" in got["findings"][0]
          and got["findings"][0].count(". ") == 0,
          "a disagreement is explained in one sentence - %r" % got["findings"])

    print("2. The two lined ducts measured in Revit 2024")
    got = said["lined, as measured"]
    check(near(got["velocity"].get("1"), 20.950) and near(got["velocity"].get("2"), 17.922),
          "a lined 14x4 in reads 20.950 m/s and a lined 8 in round 17.922, as Revit's own do - got %s" % got["velocity"])
    check(got["over"] == [1, 2] and got["disagrees"] == [],
          "both are over a limit of 15 and neither disagrees with Revit - got %s, %s" % (got["over"], got["disagrees"]))
    words = " ".join(got["findings"])
    check(got["lined"] == [1, 2] and "2 of the 3" in words and "LINED" in words and "free size" in words,
          "it says how many are lined, and that the free size was used - %r" % words)
    for label in ("lined, the duct does not say", "lined, the duct says none"):
        got = said[label]
        check(near(got["velocity"].get("1"), 20.950) and got["lined"] == [1], "%s: the lining on it is asked - got %s"
              % (label, got["velocity"]))
    free = (600 - 300) * 300 + math.pi * 300 * 300 / 4.0
    got = said["lined oval"]
    check(near(got["velocity"].get("1"), CFM700 / (free / FT / FT) * 0.3048, 1e-9),
          "a lined oval is the flat oval inside its lining - got %s" % got["velocity"])

    print("3. What cannot be worked out is named, never given a speed")
    got = said["all lining"]
    words = " ".join(got["findings"])
    check(got["notMeasured"] == [1, 2] and sorted(got["velocity"]) == ["3"] and got["noFlow"] == []
          and "1 " in words and "2 " in words and "NO FREE AREA" in words,
          "a lining that leaves no free area: each duct named - %r" % words)
    for label in ("lining not readable", "lining not listed"):
        got = said[label]
        check(got["notMeasured"] == [1] and got["velocity"] == {} and "could not be read" in " ".join(got["findings"]),
              "%s: said to be not read, never counted as not lined - %r" % (label, got["findings"]))

    print("4. The size")
    # Row 5b-2529: after a duct is sized, this one sentence is the last thing said, lined or not.
    after = ("Revit works the flow out again after this is kept, and for some sizes gives none. Read the flow before you size "
             "again; if it is gone, Undo brings it back.")
    got = said["size, not lined"]
    check(got["findings"][1:] == ["1: 356x102 -> 356x200 mm, 330.4 L/s at 4.6 m/s, aspect 1.8:1",
                                  "2: 203 -> 300 mm round, 330.4 L/s at 4.7 m/s",
                                  "2 duct(s) sized at 5.0 m/s. 1 carried NO FLOW and were left alone - if that is most of "
                                  "them, the system is not connected and sizing is not the problem", after]
          and got["H"][0] == 200 and got["D"][1] == 300 and got["refused"] == [],
          "without a lining every size and every word is version 2's, and then what can happen to the flow - got %s" % got["findings"][1:])
    got = said["size, not lined, height held"]
    check(got["findings"][1] == "1: 356x250 -> 300x250 mm, 330.4 L/s at 4.4 m/s, aspect 1.2:1",
          "nor with the height held - got %r" % got["findings"][1])

    got = said["size, lined"]
    # 66,073 mm2 of air: 264.3 high in the 250 left of the width, 290.0 round - and 50 of lining on each.
    check(got["H"][0] == 350 and got["W"][0] == 300 and got["D"][1] == 350 and got["sized"] == 2,
          "the size written is the free size needed and the lining on both sides - got %s high, %s round"
          % (got["H"][0], got["D"][1]))
    words = got["findings"]
    check("lined 25 mm" in words[1] and "free size 250x300" in words[1] and "at 4.4 m/s" in words[1]
          and "lined 25 mm" in words[2] and "free size 300" in words[2] and "at 4.7 m/s" in words[2],
          "each lined duct says its lining, its free size and the speed on it - got %s" % words[1:3])
    check("2 of them are LINED" in words[-2] and "OUTSIDE" in words[-2] and words[-1] == after,
          "and the answer says it at the end, before the flow - %r" % words[-2:])
    got = said["size, lined, height held"]
    check(got["W"][0] == 350 and got["H"][0] == 300, "with the height held too, off the lining on it - got %s wide" % got["W"][0])

    got = said["size, all lining"]
    check(got["W"][0] == 50 and got["H"][0] == 300 and got["sized"] == 1 and len(got["refused"]) == 1
          and got["refused"][0].startswith("1: ") and "lining" in got["refused"][0],
          "a held side that is all lining: refused by name, nothing written on it, the other sized - %r" % got["refused"])
    got = said["size, past the list"]
    check(got["sized"] == 0 and got["H"][0] == 300 and got["D"][1] == 300 and len(got["refused"]) == 2
          and all("lining" in line for line in got["refused"]),
          "a size past the list is refused as before, and says the lining is in it - %r" % got["refused"])
    got = said["size, lining not readable"]
    check(got["sized"] == 0 and got["H"][0] == 100 and "could not be read" in " ".join(got["refused"]),
          "a lining that cannot be read: not sized, and said - %r" % got["refused"])

    print("5. An oval, on its own area (row 5b-2522)")
    got = said["size, oval"]
    # 66,073 mm2 of air. In a rectangle 350 wide that is 188.8 high and 200 does; in an oval it is
    # 217.9, so 200 is 5.4 m/s, over the 5 asked for.
    check(got["H"] == [250, 300, 200] and got["W"] == [350, 400, 350] and got["sized"] == 3,
          "350 wide takes 250 high, lined 25 mm and 400 wide takes 300, and the rectangle keeps 200 - got %s" % got["H"])
    words = got["findings"]
    check(words[1] == "1: 350x150 -> 350x250 mm oval, 330.4 L/s at 4.5 m/s, aspect 1.4:1"
          and "400x150 -> 400x300 mm oval" in words[2] and "free size 350x250" in words[2] and "at 4.5 m/s" in words[2]
          and words[3] == "3: 350x150 -> 350x200 mm, 330.4 L/s at 4.7 m/s, aspect 1.8:1",
          "each says oval and the speed on an oval's area, and a rectangle's words are as they were - got %s" % words[1:4])
    got = said["size, oval, height held"]
    check(got["W"] == [400, 300] and got["H"] == [200, 300] and got["refused"] == [],
          "with the height held: 400 wide, and never narrower than it is high - got %s" % got["W"])
    got = said["size, oval on end"]
    check(got["W"] == [250] and got["H"] == [350] and got["refused"] == [],
          "one that already stands on end stays so - got %s x %s" % (got["W"], got["H"]))
    got = said["size, oval, nothing fits"]
    refused = got["refused"]
    check(got["H"][:3] == [150, 150, 20] and got["H"][3] == 250 and got["sized"] == 1 and len(refused) == 3,
          "where none fits nothing is written, and the next duct is sized - got %s, %r" % (got["H"], refused))
    check(len(refused) == 3 and refused[0].startswith("1: ") and "318 mm high" in refused[0] and "250" in refused[0]
          and refused[1].startswith("2: ") and "no size in the list" in refused[1]
          and refused[2].startswith("3: ") and "lining" in refused[2],
          "each is refused by its id with why - %r" % refused)
    got = said["size, oval past the list"]
    check(got["sized"] == 0 and got["W"] == [300] and len(got["refused"]) == 1 and "past the largest size given" in got["refused"][0]
          and "473 mm wide" in got["refused"][0], "past the list is refused with the size it needs - %r" % got["refused"])
    got = said["size, shape not readable"]
    check(got["sized"] == 1 and got["H"] == [150, 200] and len(got["refused"]) == 1 and "shape could not be read" in got["refused"][0],
          "a type that will not say its shape: refused, never taken for a rectangle - %r" % got["refused"])
    area = "(longSide - shortSide) * shortSide + Math.PI * shortSide * shortSide / 4.0"
    check(all(area in io.open(path, encoding="utf-8").read() for path in (VELOCITY, SIZING)),
          "the oval's area is the same line in both cards")

    print()
    if RUNNER.FAILURES:
        print("FAILED  %d check(s)" % len(RUNNER.FAILURES))
        return 1
    print("PASS    a lined duct is measured and sized on the air it really has")
    return 0


if __name__ == "__main__":
    sys.exit(main())
