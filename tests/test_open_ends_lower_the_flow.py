#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A system with open ends gives flows that are too low, and the three cards that
work from a flow say so - their own C#, run against a stand-in system.

    python tests/test_open_ends_lower_the_flow.py

WHY THIS EXISTS
---------------
Row 5b-2911, seen in Revit 2024. Revit lets part of the air in at every open end
of a system: a 200 L/s diffuser on a branch open at its far end, and the branch
reads Flow 126.2 L/s. MEASURE_MEP_VELOCITY, AUTO_SIZE_MEP and AUTO_SIZE_PIPE
worked a speed or a size out from that and said nothing.

HOW
---
As tests/test_flows_read_before_sizing.py: each fragment.cs whole, against a
small stand-in of runs, fittings, connectors and systems. A connector's own word
that it is connected is TRUE everywhere here, so a card that goes by it finds
nothing. No vendor type is named.

WHAT IT CANNOT SAY
------------------
What Revit puts in a system's network, and that an open system still lists it.
A pass is NOT a proof: NEEDS REAL REVIT. Exits 3 when .NET is absent or cannot
build here, which is NOT a pass.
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

CARDS = os.path.join(RUNNER.ROOT, "brain", "fragments")

PROGRAM = r"""
namespace HeronOpen.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;

    public enum BuiltInParameter { RBS_DUCT_FLOW_PARAM, RBS_PIPE_FLOW_PARAM, RBS_CURVE_DIAMETER_PARAM, RBS_PIPE_DIAMETER_PARAM,
        RBS_CURVE_WIDTH_PARAM, RBS_CURVE_HEIGHT_PARAM, RBS_REFERENCE_LINING_THICKNESS, RBS_VELOCITY }
    public enum BuiltInCategory { OST_PipeFitting }
    public enum StorageType { Double, Integer }
    public enum ConnectorType { End, Curve, Surface, Logical, Reference }
    public enum Domain { DomainHvac, DomainPiping, DomainElectrical }
    public enum ConnectorProfileType { Round, Rectangular, Oval }

    public class ElementId
    {
        public readonly long Value;
        public ElementId(long value) { Value = value; }
        public ElementId(BuiltInCategory value) { Value = -5; }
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
        public bool IsReadOnly { get { return false; } }
        public StorageType StorageType { get { return StorageType.Double; } }
        public double AsDouble() { return Is; }
        public string AsValueString() { return Is.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture); }
        public bool Set(double value) { Is = value; Document.Writes++; return true; }
    }
    public class Category { public ElementId Id; }
    public class Element
    {
        public ElementId Id;
        public Document Document;
        public Category Category;
        public bool IsValidObject { get { return true; } }
        public Dictionary<BuiltInParameter, Parameter> Has = new Dictionary<BuiltInParameter, Parameter>();
        public Parameter get_Parameter(BuiltInParameter which) { Parameter one; return Has.TryGetValue(which, out one) ? one : null; }
        public ElementId GetTypeId() { return new ElementId(-1); }
    }
    public class Connector
    {
        public ConnectorType ConnectorType = ConnectorType.End;
        public Domain Domain;
        public bool Unreadable;
        public bool IsConnected { get { return true; } }
        public ConnectorSet Refs = new ConnectorSet();
        public ConnectorSet AllRefs { get { if (Unreadable) throw new InvalidOperationException("no"); return Refs; } }
        public Element Owner;
    }
    public class ConnectorSet : List<Connector> { }
    public class ConnectorManager { public ConnectorSet Connectors = new ConnectorSet(); }
    public class ElementSet : List<Element> { }
    public class MEPSystem : Element { public Element BaseEquipment; }
    public class MechanicalSystem : MEPSystem
    {
        public ElementSet Net = new ElementSet();
        public int Asked;
        public ElementSet DuctNetwork { get { if (Document.Writes > 0) throw new InvalidOperationException("a size was written first"); Asked++; return Net; } }
    }
    public class PipingSystem : MEPSystem
    {
        public ElementSet Net = new ElementSet();
        public int Asked;
        public ElementSet PipingNetwork { get { if (Document.Writes > 0) throw new InvalidOperationException("a size was written first"); Asked++; return Net; } }
    }
    public class MEPCurve : Element { public MEPSystem MEPSystem; public ConnectorManager ConnectorManager = new ConnectorManager(); }
    public class MEPModel { public ConnectorManager ConnectorManager = new ConnectorManager(); }
    public class FamilyInstance : Element { public MEPModel MEPModel = new MEPModel(); }
    public class Duct : MEPCurve { }
    public class Insulation : Element { }
    public class DuctType : Element { public ConnectorProfileType Shape; }
    public class DuctLining : Element { public double Thickness; }
    public class InsulationLiningBase { public static ICollection<ElementId> GetLiningIds(Document doc, ElementId id) { return new List<ElementId>(); } }
    public class Document
    {
        public static int Writes;
        public Dictionary<long, Element> Model = new Dictionary<long, Element>();
        public Element GetElement(ElementId id) { Element one; return Model.TryGetValue(id.Value, out one) ? one : null; }
        public void Regenerate() { }
    }
    public static class UnitTypeId { public static object LitersPerSecond = "L/s"; }
    public static class UnitUtils { public static double ConvertFromInternalUnits(double value, object unit) { return value * 28.316846592; } }
}

namespace HeronOpen
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronOpen.Stand;

    public static class Card
    {
        public static Dictionary<string, object> Speed(IList<Element> elements, double maximumVelocity)
        {
#line 1 "measure-mep-velocity/fragment.cs"
%(measure-mep-velocity)s
#line default
            return new Dictionary<string, object> { { "findings", findings },
                { "numbers", velocity.ToDictionary(p => p.Key.ToString(), p => Math.Round(p.Value, 3)) } };
        }

        public static Dictionary<string, object> Ducts(Document doc, IList<Element> elements, double targetVelocity)
        {
            IList<double> roundSizesMm = new List<double> { 100, 150, 200, 250, 300, 350, 400 };
            IList<double> rectSizesMm = roundSizesMm;
            var holdWidth = true;
#line 1 "auto-size-mep/fragment.cs"
%(auto-size-mep)s
#line default
            return new Dictionary<string, object> { { "findings", findings }, { "numbers", elements.ToDictionary(e => e.Id.ToString(),
                e => Math.Round(e.get_Parameter(BuiltInParameter.RBS_CURVE_DIAMETER_PARAM).AsDouble() * 304.8, 1)) } };
        }

        public static Dictionary<string, object> Pipes(Document doc, IList<Element> elements, double targetVelocity)
        {
            IList<double> nominalSizesMm = new List<double> { 15, 20, 25, 32, 40, 50, 65, 80, 100 };
            IList<double> boresMm = new List<double>();
#line 1 "auto-size-pipe/fragment.cs"
%(auto-size-pipe)s
#line default
            return new Dictionary<string, object> { { "findings", findings }, { "numbers", elements.ToDictionary(e => e.Id.ToString(),
                e => Math.Round(e.get_Parameter(BuiltInParameter.RBS_PIPE_DIAMETER_PARAM).AsDouble() * 304.8, 1)) } };
        }
    }

    public static class Program
    {
        static Connector End(Element of, Domain domain)
        {
            var one = new Connector { Owner = of, Domain = domain };
            var curve = of as MEPCurve;
            (curve != null ? curve.ConnectorManager : ((FamilyInstance)of).MEPModel.ConnectorManager).Connectors.Add(one);
            return one;
        }
        static void Join(Connector a, Connector b) { a.Refs.Add(b); b.Refs.Add(a); }

        public static int Main(string[] args)
        {
            foreach (var card in new[] { "speed", "ducts", "pipes" })
                foreach (var kind in new[] { "closed", "fed from an open end", "a branch open", "insulated", "with equipment", "many", "two systems", "not read", "in no system" })
                {
                    Document.Writes = 0;
                    var doc = new Document();
                    var water = card == "pipes";
                    var domain = water ? Domain.DomainPiping : Domain.DomainHvac;
                    var systems = new List<MEPSystem>();
                    var all = new List<Element>();
                    Func<int, MEPSystem> build = first =>
                    {
                        // A main, a tee and a branch, a terminal on the branch and a unit on the main.
                        var system = water ? (MEPSystem)new PipingSystem() : new MechanicalSystem();
                        system.Id = new ElementId(first + 90); system.Document = doc;
                        Func<int, bool, Element> part = (number, run) =>
                        {
                            var one = run ? (Element)new Duct { MEPSystem = system } : new FamilyInstance();
                            one.Id = new ElementId(first + number); one.Document = doc; one.Category = new Category { Id = new ElementId(-9) };
                            one.Has[water ? BuiltInParameter.RBS_PIPE_FLOW_PARAM : BuiltInParameter.RBS_DUCT_FLOW_PARAM] = new Parameter { Is = 60 / 28.316846592 / (water ? 60 : 1) };
                            one.Has[water ? BuiltInParameter.RBS_PIPE_DIAMETER_PARAM : BuiltInParameter.RBS_CURVE_DIAMETER_PARAM] = new Parameter { Is = 200 / 304.8 };
                            doc.Model[one.Id.Value] = one;
                            all.Add(one);
                            return one;
                        };
                        Element main = part(1, true), branch = part(2, true), tee = part(3, false), terminal = part(4, false), unit = part(5, false);
                        foreach (var one in new[] { main, branch, tee })
                            if (water) ((PipingSystem)system).Net.Add(one); else ((MechanicalSystem)system).Net.Add(one);
                        Join(End(main, domain), End(tee, domain));
                        Join(End(branch, domain), End(tee, domain));
                        var mainFar = End(main, domain); var branchFar = End(branch, domain);
                        // What every connector in a system carries, and is no joint: itself, the system, and a logical link.
                        foreach (var end in new[] { mainFar, branchFar })
                        {
                            end.Refs.Add(end);
                            end.Refs.Add(new Connector { Owner = system, Domain = domain, ConnectorType = ConnectorType.Logical });
                            end.Refs.Add(new Connector { Owner = unit, Domain = domain, ConnectorType = ConnectorType.Logical });
                        }
                        // An insulated run: its insulation is on every end, open or joined, by a Reference connector
                        // (seen in Revit 2024 - the first repair took it for a joint and said nothing).
                        if (kind == "insulated")
                            foreach (var run in new[] { main, branch })
                                foreach (var end in ((MEPCurve)run).ConnectorManager.Connectors)
                                    end.Refs.Insert(0, new Connector { Owner = new Insulation { Id = new ElementId(first + 70) }, Domain = domain, ConnectorType = ConnectorType.Reference });
                        // A tap's place on the side of the main, and a power connector, are not open ends.
                        End(main, domain).ConnectorType = ConnectorType.Curve;
                        End(tee, Domain.DomainElectrical);
                        var bothOpen = kind == "a branch open" || kind == "many" || kind == "insulated";
                        if (!bothOpen && kind != "with equipment") Join(branchFar, End(terminal, domain));
                        if (!bothOpen && kind != "fed from an open end") Join(mainFar, End(unit, domain));
                        if (kind == "with equipment") system.BaseEquipment = unit;
                        if (kind == "not read") mainFar.Unreadable = true;
                        if (kind == "two systems") End(tee, domain);
                        if (kind == "many")
                            for (var more = 10; more < 16; more++)
                            {
                                var one = part(more, true);
                                End(one, domain);
                                if (water) ((PipingSystem)system).Net.Add(one); else ((MechanicalSystem)system).Net.Add(one);
                            }
                        systems.Add(system);
                        return system;
                    };
                    build(0);
                    if (kind == "two systems") build(100);
                    var runs = all.Where(e => e is Duct && e.Id.Value % 100 < 3).ToList();
                    if (kind == "in no system") foreach (Duct run in runs) run.MEPSystem = null;
                    var said = card == "speed" ? Card.Speed(runs, 99.0) : card == "ducts" ? Card.Ducts(doc, runs, 5.0) : Card.Pipes(doc, runs, 1.0);
                    said["asked"] = systems.Sum(s => water ? ((PipingSystem)s).Asked : ((MechanicalSystem)s).Asked);
                    said["card"] = card; said["kind"] = kind;
                    Console.WriteLine(JsonSerializer.Serialize(said));
                }
            return 0;
        }
    }
}
"""

NAMES = ("measure-mep-velocity", "auto-size-mep", "auto-size-pipe")


def run(tfm, work):
    text = PROGRAM
    for name in NAMES:
        with io.open(os.path.join(CARDS, name, "impl", "any", "fragment.cs"), encoding="utf-8") as fh:
            text = text.replace("%(" + name + ")s", fh.read())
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
    ran = subprocess.run(["dotnet", os.path.join(out, "HeronDelete.dll")], stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    lines = (ran.stdout or b"").decode("utf-8", "replace").splitlines()
    if ran.returncode != 0 or not lines:
        print("\n".join("    " + line for line in lines[-25:]))
        return None
    return dict(((one["card"], one["kind"]), one) for one in (json.loads(line) for line in lines))


def main():
    print("Open ends make the flow too low, and it is said (row 5b-2911)")
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-open-")
    try:
        said = run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(said is not None, "the three cards' C# builds and answers (%s)" % tfm):
        return 1

    def about(card, kind):
        return [line for line in said[(card, kind)]["findings"] if "open end" in line.lower()]

    for card in ("speed", "ducts", "pipes"):
        print(card)
        check(about(card, "closed") == [] and about(card, "in no system") == [],
              "a closed system, or none: not a word - got %s" % (about(card, "closed") + about(card, "in no system")))
        got = about(card, "fed from an open end")
        check(len(got) == 1 and got[0].startswith("OPEN ENDS: 1 in the 1 ") and "on 1." in got[0]
              and "It may be where the system is fed from" in got[0],
              "one open end: named, and said to be perhaps the feed - got %s" % got)
        got = about(card, "a branch open")
        check(len(got) == 1 and got[0].startswith("OPEN ENDS: 2 in the 1 ") and "on 1, 2." in got[0]
              and "too low" in got[0] and "only as good as the system is closed" in got[0]
              and got[0].endswith("One of them may be where it is fed from"),
              "a branch open too: both counted, whatever the connector says of itself - got %s" % got)
        got = about(card, "insulated")
        check(len(got) == 1 and got[0].startswith("OPEN ENDS: 2 in the 1 ") and "on 1, 2." in got[0],
              "the same two, insulated: the insulation on an open end is not a joint - got %s" % got)
        got = about(card, "with equipment")
        check(len(got) == 1 and got[0].startswith("OPEN ENDS: 1 ") and "on 2." in got[0] and "fed from" not in got[0],
              "fed by equipment: the open end is not called the feed - got %s" % got)
        got = about(card, "many")
        check(len(got) == 1 and got[0].startswith("OPEN ENDS: 8 ") and "on 1, 2, 10, 11, 12 and 3 more element(s)." in got[0],
              "many: the count, and five of them named - got %s" % got)
        got = about(card, "two systems")
        check(len(got) == 1 and got[0].startswith("OPEN ENDS: 2 in the 2 ") and "on 3, 103." in got[0]
              and said[(card, "two systems")]["asked"] == 2,
              "two systems: both, each read once, and nothing else - got %s, read %s time(s)" % (got, said[(card, "two systems")]["asked"]))
        got = about(card, "not read")
        check(len(got) == 1 and "could not be read in 1 place" in got[0] and "OPEN ENDS" not in got[0],
              "an end that cannot be read is said to be not read - got %s" % got)
        check(all(one["numbers"] == said[(card, "closed")]["numbers"]
                  for (which, kind), one in said.items() if which == card and kind != "two systems"),
              "and no number is changed for it - got %s" % said[(card, "a branch open")]["numbers"])
        if card != "speed":
            where = [n for n, line in enumerate(said[(card, "a branch open")]["findings"]) if line.startswith("OPEN ENDS")]
            sizes = [n for n, line in enumerate(said[(card, "a branch open")]["findings"]) if line.startswith("1: ")]
            check(where and sizes and where[0] < sizes[0], "said before the sizes, where a long answer is not cut")

    print()
    if RUNNER.FAILURES:
        print("FAILED  %d check(s)" % len(RUNNER.FAILURES))
        return 1
    print("PASS    a flow from a system with open ends is said to be one")
    return 0


if __name__ == "__main__":
    sys.exit(main())
