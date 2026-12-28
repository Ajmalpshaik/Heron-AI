#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A duct or a pipe is sized from the flow it had BEFORE the first one was resized
- the two cards' own C#, run against a stand-in that loses the flows as Revit does.

    python tests/test_flows_read_before_sizing.py

WHY THIS EXISTS
---------------
Rows 5b-2527 and 5b-2528, seen in Revit 2024. AUTO_SIZE_MEP read each duct's
flow inside the loop that resizes them. Revit works a system out again after a
size changes, and until it has, the ducts still to come read another flow or
none. Eight ducts that all carried air came back as 3 sized and "5 carried NO
FLOW and were left alone": a run that was kept left five unsized and said
something untrue of them. AUTO_SIZE_PIPE had the same loop.

Row 5b-2529: Revit 2024 also left whole duct systems with no flow after a resize
that was kept. Inside the job it still shows the old flow, so no card can see it:
AUTO_SIZE_MEP says that it can happen, and that Undo brings the flow back.

HOW
---
As tests/test_lined_duct_speed.py: each fragment.cs whole, against a small
stand-in. After every regeneration that follows a write, its flows are nought.
No vendor type is named.

WHAT IT CANNOT SAY
------------------
Whether Revit has worked the system out again when the job is kept. A pass is
NOT a proof: NEEDS REAL REVIT. Exits 3 when .NET is absent or cannot build
here, which is NOT a pass.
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
namespace HeronFlows.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;

    public enum BuiltInParameter { RBS_DUCT_FLOW_PARAM, RBS_PIPE_FLOW_PARAM, RBS_CURVE_DIAMETER_PARAM, RBS_PIPE_DIAMETER_PARAM,
        RBS_CURVE_WIDTH_PARAM, RBS_CURVE_HEIGHT_PARAM, RBS_REFERENCE_LINING_THICKNESS }
    public enum BuiltInCategory { OST_PipeFitting }
    public enum StorageType { Double, Integer }
    public enum ConnectorType { End, Curve, Surface }
    public enum ConnectorProfileType { Round, Rectangular, Oval }
    public enum Domain { DomainPiping, DomainHvac }

    public class ElementId
    {
        public readonly long Value;
        public ElementId(long value) { Value = value; }
        public ElementId(BuiltInCategory value) { Value = -1; }
        public override string ToString() { return Value.ToString(System.Globalization.CultureInfo.InvariantCulture); }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other).Value == Value; }
        public override int GetHashCode() { return Value.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public class Parameter
    {
        public double Is;
        public Document Of;
        public bool HasValue { get { return true; } }
        public bool IsReadOnly { get { return false; } }
        public StorageType StorageType { get { return StorageType.Double; } }
        public double AsDouble() { return Is; }
        public string AsValueString() { return Is.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture); }
        public bool Set(double value) { Is = value; Of.Written = true; return true; }
    }
    public class Category { public ElementId Id; }
    public class Element
    {
        public ElementId Id;
        public Document Document;
        public Category Category;
        public ElementId GetTypeId() { return new ElementId(-1); }
        public bool IsValidObject { get { return true; } }
        public Dictionary<BuiltInParameter, Parameter> Has = new Dictionary<BuiltInParameter, Parameter>();
        public Parameter get_Parameter(BuiltInParameter which) { Parameter one; return Has.TryGetValue(which, out one) ? one : null; }
    }
    public class Connector
    {
        public ConnectorType ConnectorType;
        public Domain Domain;
        public bool IsConnected;
        public ConnectorSet AllRefs;
        public Element Owner;
    }
    public class ConnectorSet : IEnumerable { public IEnumerator GetEnumerator() { return new Connector[0].GetEnumerator(); } }
    public class ConnectorManager { public ConnectorSet Connectors = new ConnectorSet(); }
    // No run here is in a system: the open ends of one are tests/test_open_ends_lower_the_flow.py's.
    public class MEPCurve : Element { public MEPSystem MEPSystem; public ConnectorManager ConnectorManager = new ConnectorManager(); }
    public class MEPModel { public ConnectorManager ConnectorManager = new ConnectorManager(); }
    public class FamilyInstance : Element { public MEPModel MEPModel = new MEPModel(); }
    public class ElementSet : List<Element> { }
    public class MEPSystem : Element { public Element BaseEquipment; }
    public class MechanicalSystem : MEPSystem { public ElementSet DuctNetwork = new ElementSet(); }
    public class PipingSystem : MEPSystem { public ElementSet PipingNetwork = new ElementSet(); }
    public class Duct : MEPCurve { }
    public class DuctType : Element { public ConnectorProfileType Shape; }
    public class DuctLining : Element { public double Thickness; }
    public class InsulationLiningBase { public static ICollection<ElementId> GetLiningIds(Document doc, ElementId id) { return new List<ElementId>(); } }
    public class Document
    {
        public bool Written;
        public Dictionary<long, Element> Model = new Dictionary<long, Element>();
        public Element GetElement(ElementId id) { Element one; return Model.TryGetValue(id.Value, out one) ? one : null; }
        // What Revit does to a system after a size in it changed: worked out again, and not yet.
        public void Regenerate()
        {
            if (!Written) return;
            foreach (var one in Model.Values)
                foreach (var flow in new[] { BuiltInParameter.RBS_DUCT_FLOW_PARAM, BuiltInParameter.RBS_PIPE_FLOW_PARAM })
                    if (one.Has.ContainsKey(flow)) one.Has[flow].Is = 0.0;
        }
    }
    public static class UnitTypeId { public static object LitersPerSecond = "L/s"; }
    public static class UnitUtils { public static double ConvertFromInternalUnits(double value, object unit) { return value * 28.316846592; } }
}

namespace HeronFlows
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronFlows.Stand;

    public static class Card
    {
        public static Dictionary<string, object> Ducts(Document doc, IList<Element> elements, double targetVelocity)
        {
            IList<double> roundSizesMm = new List<double> { 100, 150, 200, 250, 300, 350, 400 };
            IList<double> rectSizesMm = roundSizesMm;
            var holdWidth = true;
#line 1 "auto-size-mep/fragment.cs"
%(ducts)s
#line default
            return new Dictionary<string, object> { { "sized", sized }, { "findings", findings }, { "refused", refused },
                { "noFlow", noFlow.Select(i => i.Value) } };
        }

        public static Dictionary<string, object> Pipes(Document doc, IList<Element> elements, double targetVelocity)
        {
            IList<double> nominalSizesMm = new List<double> { 15, 20, 25, 32, 40, 50, 65, 80, 100 };
            IList<double> boresMm = new List<double>();
#line 1 "auto-size-pipe/fragment.cs"
%(pipes)s
#line default
            return new Dictionary<string, object> { { "sized", sized }, { "findings", findings }, { "refused", refused },
                { "noFlow", noFlow.Select(i => i.Value) } };
        }
    }

    public static class Program
    {
        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    var ducts = one.GetProperty("card").GetString() == "ducts";
                    var doc = new Document();
                    var runs = new List<Element>();
                    foreach (var item in one.GetProperty("runs").EnumerateArray())
                    {
                        var run = new Duct { Id = new ElementId(runs.Count + 1), Document = doc, Category = new Category { Id = new ElementId(-7) } };
                        foreach (var part in item.EnumerateObject())
                            run.Has[(BuiltInParameter)Enum.Parse(typeof(BuiltInParameter), part.Name)] =
                                new Parameter { Is = part.Value.GetDouble(), Of = doc };
                        doc.Model[run.Id.Value] = run;
                        runs.Add(run);
                    }
                    var said = ducts ? Card.Ducts(doc, runs, one.GetProperty("speed").GetDouble())
                        : Card.Pipes(doc, runs, one.GetProperty("speed").GetDouble());
                    Console.WriteLine(JsonSerializer.Serialize(said));
                }
            return 0;
        }
    }
}
"""

FT = 304.8
LITRE = 1 / 28.316846592               # a litre a second in Revit's cubic feet a second


def round_duct(litres, mm):
    return {"RBS_DUCT_FLOW_PARAM": litres * LITRE, "RBS_CURVE_DIAMETER_PARAM": mm / FT}


def square_duct(litres, wide, high):
    return {"RBS_DUCT_FLOW_PARAM": litres * LITRE, "RBS_CURVE_WIDTH_PARAM": wide / FT, "RBS_CURVE_HEIGHT_PARAM": high / FT}


def pipe(litres, mm):
    return {"RBS_PIPE_FLOW_PARAM": litres * LITRE, "RBS_PIPE_DIAMETER_PARAM": mm / FT}


CASES = [
    {"card": "ducts", "speed": 5.0, "runs": [round_duct(140, 100), square_duct(300, 300, 100), round_duct(0, 200),
                                             round_duct(60, 100), square_duct(100, 200, 200)]},
    {"card": "pipes", "speed": 1.0, "runs": [pipe(2.0, 25), pipe(0.0, 25), pipe(0.5, 15), pipe(1.0, 50)]},
    {"card": "ducts", "speed": 5.0, "runs": [round_duct(0, 200)]},
]


def run(tfm, work):
    text = PROGRAM
    for mark, card in (("%(ducts)s", "auto-size-mep"), ("%(pipes)s", "auto-size-pipe")):
        with io.open(os.path.join(CARDS, card, "impl", "any", "fragment.cs"), encoding="utf-8") as fh:
            text = text.replace(mark, fh.read())
    with io.open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as fh:
        fh.write(text)
    with io.open(os.path.join(work, "HeronDelete.csproj"), "w", encoding="utf-8") as fh:
        fh.write(RUNNER.PROJECT % tfm)
    with io.open(os.path.join(work, "cases.json"), "w", encoding="utf-8") as fh:
        json.dump(CASES, fh)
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
    print("Sized from the flow each one had at the start (rows 5b-2527, 5b-2528)")
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-flows-")
    try:
        said = run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(said is not None, "both cards' C# builds and answers (%s)" % tfm):
        return 1

    ducts, pipes, empty = said
    check(ducts["sized"] == 4 and ducts["noFlow"] == [3] and ducts["refused"] == [],
          "every duct that carried air at the start is sized, and only the one with none is called no flow - got %s sized, "
          "no flow %s" % (ducts["sized"], ducts["noFlow"]))
    check(ducts["findings"][1:5] == ["1: 100 -> 200 mm round, 140.0 L/s at 4.5 m/s",
                                     "2: 300x100 -> 300x200 mm, 300.0 L/s at 5.0 m/s, aspect 1.5:1",
                                     "4: 100 -> 150 mm round, 60.0 L/s at 3.4 m/s",
                                     "5: 200x200 -> 200x100 mm, 100.0 L/s at 5.0 m/s, aspect 2.0:1"],
          "each from its own flow and its own size - got %s" % ducts["findings"][1:5])
    check(pipes["sized"] == 3 and pipes["noFlow"] == [2] and pipes["refused"] == [],
          "and every pipe that carried water - got %s sized, no flow %s" % (pipes["sized"], pipes["noFlow"]))
    check([line.split(" m/s")[0] for line in pipes["findings"] if line[:1] in "134" and ": flow" in line]
          == ["1: flow 2.00 L/s, was 25 mm, needs 50.5 mm bore, now 65 mm, velocity 0.60",
              "3: flow 0.50 L/s, was 15 mm, needs 25.2 mm bore, now 32 mm, velocity 0.62",
              "4: flow 1.00 L/s, was 50 mm, needs 35.7 mm bore, now 40 mm, velocity 0.80"],
          "each from its own flow - got %s" % pipes["findings"])

    after = ("Revit works the flow out again after this is kept, and for some sizes gives none. Read the flow before you size "
             "again; if it is gone, Undo brings it back.")
    check([one["findings"].count(after) for one in (ducts, pipes, empty)] == [1, 0, 0] and empty["sized"] == 0,
          "where a duct was sized it says once what can happen to the flow, and nowhere else (row 5b-2529)")

    print()
    if RUNNER.FAILURES:
        print("FAILED  %d check(s)" % len(RUNNER.FAILURES))
        return 1
    print("PASS    every one is sized from the flow it had before the first was resized")
    return 0


if __name__ == "__main__":
    sys.exit(main())
