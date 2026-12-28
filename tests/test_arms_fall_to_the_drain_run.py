#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A drain's arms fall to the drain - CONNECT_AIR_TERMINALS and SET_MEP_SLOPE, their own C#
run against a stand-in main (rows 5b-3132 and 5b-3133).

    python tests/test_arms_fall_to_the_drain_run.py             # this repository
    python tests/test_arms_fall_to_the_drain_run.py <folder>    # another copy of it

WHY IT EXISTS. An arm drawn level was sloped with anchorEnd "low". A level run has no
lower end, so the riser's end was held without a word and the arm fell back from its
drain. And five joined sprinklers were answered with "0 terminal(s) joined to a duct".

The stand-ins are tests/test_tees_falls_and_circuits.py's, with what these two cards ask
beside them. How Revit joins a riser to a falling arm NEEDS REAL REVIT.
"""

import importlib.util
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "support"))
import cards_run as RUN                                           # noqa: E402

_spec = importlib.util.spec_from_file_location("tees", os.path.join(HERE, "test_tees_falls_and_circuits.py"))
TEES = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(TEES)

check = RUN.check
ARMS, SLOPE = "connect-air-terminals", "set-mep-slope"

# What the shared stand-ins do not have, put in where each belongs.
MORE = [
    ("OST_PipeCurves = -15 }", "OST_PipeCurves = -15, OST_DuctTerminal = -16 }"),
    ("ALL_MODEL_MARK = -23 }", "ALL_MODEL_MARK = -23, RBS_PIPE_DIAMETER_PARAM = -24, RBS_PIPING_SYSTEM_TYPE_PARAM = -25 }"),
    ("{ SupplyAir, Sanitary }", "{ SupplyAir, Sanitary, Vent, DomesticColdWater, FireProtectWet, OtherPipe, Storm }"),
    ("public string Text = \"\"; public int Number;",
     "public double D; public ElementId Ref; public bool HasValue = true; public double AsDouble() { return D; } "
     "public bool Set(double d) { D = d; Text = Math.Round(d * 304.8) + \" mm\"; return true; } public ElementId AsElementId() { return Ref; } "
     "public string Text = \"\"; public int Number;"),
    ("public XYZ Negate()", "public bool IsAlmostEqualTo(XYZ b) { return DistanceTo(b) < 1e-9; } public double AngleTo(XYZ b) { return 0; } public XYZ Negate()"),
    ("public class LocationCurve : Location", "public class LocationPoint : Location { public XYZ Point; public double Rotation; }\n    "
     "public static class DuctSystemType { public const string SupplyAir = \"SupplyAir\", ReturnAir = \"ReturnAir\", ExhaustAir = \"ExhaustAir\"; }\n    "
     "public class LocationCurve : Location"),
    ("public abstract IntersectionResult Project(XYZ p);", "public abstract IntersectionResult Project(XYZ p); public double Distance(XYZ p) { return Project(p).XYZPoint.DistanceTo(p); }"),
    ("public class Pipe : MEPCurve { }", """public class Pipe : MEPCurve
    {
        public Level ReferenceLevel = new Level { Id = new ElementId(5000L) };
        public static Pipe Create(Document doc, ElementId system, ElementId type, ElementId level, XYZ a, XYZ b)
        {
            var made = doc.Run(doc.Next(), a, b, type);
            made.Held[BuiltInParameter.RBS_PIPE_DIAMETER_PARAM] = new Parameter { D = 100 / 304.8 };
            made.Held[BuiltInParameter.RBS_PIPING_SYSTEM_TYPE_PARAM] = new Parameter { Ref = system };
            return made;
        }
    }"""),
    ("public static class MechanicalUtils {", "public static class MechanicalUtils { public static bool ConnectAirTerminalOnDuct(Document doc, ElementId a, ElementId b) { return false; } "),
    ("public class Outline { public Outline(XYZ a, XYZ b) { } }", "public class Outline { public XYZ A, B; public Outline(XYZ a, XYZ b) { A = a; B = b; } }"),
    ("public BoundingBoxIntersectsFilter(Outline o) { } public override bool Takes(Element e) { return false; }",
     "private readonly Outline _o; public BoundingBoxIntersectsFilter(Outline o) { _o = o; } public override bool Takes(Element e) "
     "{ var run = e as MEPCurve; return run != null && ((LocationCurve)run.Location).Curve.Distance((_o.A + _o.B) * 0.5) < 0.5; }"),
]

HARNESS = r"""
namespace HeronArms
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronTees.Stand;

    public static class Program
    {
        static XYZ Mm(double x, double y, double z) { return new XYZ(x / 304.8, y / 304.8, z / 304.8); }

        static Dictionary<string, object> Branch(Document doc, IList<Element> elements, IList<Element> ducts, double maxDistanceMm, string slope)
        {
#line 1 "connect-air-terminals/fragment.cs"
%(arms)s
#line default
            return %(arms.said)s;
        }
        static Dictionary<string, object> Fall(Document doc, IList<Element> elements, double slopeRatio, string slope, string anchorEnd, bool fallAwayFromAnchor, double maxEndMoveMm)
        {
#line 1 "set-mep-slope/fragment.cs"
%(slope)s
#line default
            return %(slope.said)s;
        }
        static string Ends(Element run)
        {
            var c = ((LocationCurve)run.Location).Curve;
            return Math.Round(c.GetEndPoint(0).Z * 304.8, 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + ">" + Math.Round(c.GetEndPoint(1).Z * 304.8, 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
        static FamilyInstance Head(Document doc, double x, double y, double z, double way, Domain domain)
        {
            var made = doc.Add(doc.Next(), new FamilyInstance { Name = "Head", Location = new LocationPoint { Point = Mm(x, y, z) } });
            made.Category = new Category { Id = domain == Domain.DomainHvac ? new ElementId(BuiltInCategory.OST_DuctTerminal) : new ElementId(-1L), Name = "Heads" };
            made.MEPModel.ConnectorManager.All.Add(new Connector { Owner = made, At = Mm(x, y, z), Way = new XYZ(0, 0, way), Domain = domain, Radius = 25 / 304.8 });
            return made;
        }
        // Drains 1500 to one side of a level main 1000 below them; sprinklers 600 to one side of a main 500 above.
        static Dictionary<string, object> Heads(string kind, string slope, int count, bool twice, double side, double below)
        {
            var doc = new Document();
            var system = doc.Add(new ElementId(9L), new PipingSystemType { Name = kind, SystemClassification = (MEPSystemClassification)Enum.Parse(typeof(MEPSystemClassification), kind) });
            var up = kind == "FireProtectWet";
            var main = Pipe.Create(doc, system.Id, new ElementId(1L), null, Mm(0, 0, 0), Mm(9000, 0, 0));
            var heads = new List<Element>();
            for (var n = 0; n < count; n++) heads.Add(Head(doc, 2000 + 1000 * n, side, up ? -500 : below, up ? 1 : -1, Domain.DomainPiping));
            if (kind == "OtherPipe") heads.Add(Head(doc, 100, 5000, 0, 1, Domain.DomainHvac));
            var before = doc.Model.Count;
            var said = Branch(doc, heads, new List<Element> { main }, 3000, slope);
            if (twice) said = Branch(doc, heads, new List<Element> { main }, 3000, slope);
            said["pipes"] = doc.Model.Values.OfType<Pipe>().Where(p => p != main).Select(Ends).ToList();
            said["new"] = doc.Model.Count - before;
            return said;
        }
        // An arm drawn level from a riser to the middle of a main; "joined", to its riser too; "free", with nothing near it.
        static Dictionary<string, object> Arm(string how, string anchor, bool away)
        {
            var doc = new Document();
            var arm = doc.Run(new ElementId(200L), Mm(2000, 1500, 0), Mm(2000, 0, how == "falling" ? -30 : 0), new ElementId(1L));
            if (how != "free")
            {
                if (how != "joined, no main") doc.Run(new ElementId(100L), Mm(0, 0, 0), Mm(9000, 0, 0), new ElementId(1L));
                var riser = doc.Run(new ElementId(300L), Mm(2000, 1500, 1000), Mm(2000, 1500, 0), new ElementId(1L));
                if (how.StartsWith("joined")) arm.ConnectorManager.All[0].ConnectTo(riser.ConnectorManager.All[1]);
            }
            var said = Fall(doc, new List<Element> { arm }, 100, "", anchor, away, 500);
            said["ends"] = Ends(arm);
            return said;
        }

        public static int Main(string[] args)
        {
            foreach (var one in JsonDocument.Parse(File.ReadAllText(args[0])).RootElement.EnumerateArray())
                Console.WriteLine(JsonSerializer.Serialize(one[0].GetString() == "arm"
                    ? Arm(one[1].GetString(), one[2].GetString(), one[3].GetBoolean())
                    : Heads(one[0].GetString(), one[1].GetString(), one[2].GetInt32(), one[3].GetBoolean(), one[4].GetDouble(), one[5].GetDouble())));
            return 0;
        }
    }
}
"""


def drain(slope, kind="Sanitary", count=2, twice=False, side=1500, below=1000):
    return [kind, slope, count, twice, side, below]


# what, the case, the pipes left (z at start > z at end, mm) or the arm's ends, the word, words said, words NOT said
CASES = [
    ("no slope: level arms as before, and the whole call to slope them", drain(""), ["1000>0", "0>0"] * 2, RUN.KEPT,
     ["anchorEnd=end (the end on the main stays) and fallAwayFromAnchor=false", "toleranceMm a little over", "2 of 2 sprinkler or fixture"],
     ["joined to a duct"]),
    ("slope 1%: each arm falls 15 mm to the main and its riser meets it", drain("1%"), ["1000>15", "15>0"] * 2, RUN.KEPT,
     ["a fall of 1 in 100", "falls 15 mm to the main", "No SET_MEP_SLOPE is needed"], ["are level", "off it"]),
    ("1:100 is the same fall", drain("1:100"), ["1000>15", "15>0"] * 2, RUN.KEPT, ["falls 15 mm to the main"], ["are level"]),
    ("a word that is no fall: refused before a pipe is drawn", drain("steep"), [], RUN.REFUSED, ["'steep' is not a fall"], []),
    ("0.01 is refused with what to type", drain("0.01"), [], RUN.REFUSED, ["for 1 % type 100"], []),
    ("a pressure main takes no slope", drain("1%", "DomesticColdWater"), [], RUN.REFUSED, ["DomesticColdWater - a pipe of that system is not laid to a fall"], []),
    ("a sprinkler main takes none either", drain("1%", "FireProtectWet"), [], RUN.REFUSED, ["FireProtectWet - a pipe of that system"], []),
    ("a vent falls the other way: refused, with the call", drain("1%", "Vent"), [], RUN.REFUSED, ["a vent falls back to the fixture", "fallAwayFromAnchor=true"], []),
    ("a vent without slope: level, and the call falls to its fixture", drain("", "Vent", 1), ["1000>0", "0>0"], RUN.KEPT, ["fallAwayFromAnchor=true"], ["a drain"]),
    ("no height left for the fall is said", drain("1:20", below=100), [], RUN.REFUSED, ["less than 50 mm is left for the riser"], []),
    ("sprinklers alone: no word of a duct, all counted", drain("", "FireProtectWet", 5), ["-500>0", "0>0"] * 5, RUN.KEPT,
     ["5 of 5 sprinkler or fixture head(s) branched"], ["duct", "are level"]),
    ("heads already joined: NOTHING CHANGED", drain("", "FireProtectWet", 2, True), ["-500>0", "0>0"] * 2, RUN.NOTHING_CHANGED,
     ["0 of 2 sprinkler", "2 already connected"], ["duct"]),
    ("beside an air terminal the slope is said to do nothing for it", drain("1%", "OtherPipe", 1), ["1000>15", "15>0"], RUN.KEPT,
     ["did nothing for the 1 air terminal(s)", "0 terminal(s) joined to a duct"], []),
    ("a level arm, low: the end on the main stays, and is said", ["arm", "level", "low", False], "15>0", RUN.KEPT,
     ["Its end stayed, at (2000, 0, 0) mm, because the run was level and it stands on run 100", "falls from (2000, 1500, 15) mm to (2000, 0, 0) mm"], []),
    ("a level arm, high: the same end", ["arm", "level", "high", False], "15>0", RUN.KEPT, ["it stands on run 100"], []),
    ("a level arm, no end named: the same end, and said", ["arm", "level", "", False], "15>0", RUN.KEPT, ["No end to hold was named", "it stands on run 100"], []),
    ("a level arm joined to its riser and standing on the drain: it falls to the drain", ["arm", "joined", "low", False], "15>0", RUN.KEPT,
     ["Its end stayed, at (2000, 0, 0) mm", "it stands on run 100, which is the low side", "SOMETHING WAS CONNECTED"], []),
    ("the same asked to fall away from the held end: refused with both points", ["arm", "joined", "low", True], "0>0", RUN.REFUSED,
     ["its start is joined while its end stands on run 100", "anchorEnd=start to hold (2000, 1500, 0) mm"], []),
    ("joined to its riser and standing on nothing: the joined end stays", ["arm", "joined, no main", "low", True], "0>-15", RUN.KEPT,
     ["Its start stayed", "it is the end that is joined"], []),
    ("a level run beside nothing: refused with both points", ["arm", "free", "low", False], "0>0", RUN.REFUSED,
     ["neither end is the lower", "anchorEnd=start to hold (2000, 1500, 0) mm"], []),
    ("end named: held as asked, and said", ["arm", "free", "end", False], "15>0", RUN.KEPT, ["Its end stayed, at (2000, 0, 0) mm;"], ["because"]),
    ("a run that falls keeps its lower end, as before", ["arm", "falling", "low", False], "-15>-30", RUN.KEPT, ["Its end stayed"], ["because"]),
]


def body(bench):
    stand = TEES.STAND_INS
    for old, new in MORE:
        if not check(stand.count(old) == 1, "the shared stand-in still has  %s" % old[:60]):
            return
        stand = stand.replace(old, new)
    said = bench.run(stand + HARNESS, {"arms": ARMS, "slope": SLOPE}, [one[1] for one in CASES])
    if not check(said is not None, "both cards' C# builds and answers every case (%s)" % bench.tfm):
        return
    for (what, case, left, word, words, never), got in zip(CASES, said):
        card = SLOPE if case[0] == "arm" else ARMS
        text = " ".join(got["findings"] + got["refused"])
        seen = got["ends"] if card == SLOPE else got["pipes"]
        check(seen == left and bench.word(card, got) == word and all(w in text for w in words) and not any(w in text for w in never),
              what, (seen, bench.word(card, got), text))
        if card == ARMS and word == RUN.KEPT:
            check(got["connected"] == got["branched"] == case[2], "  and `connected` counts every head", got["connected"])


if __name__ == "__main__":
    sys.exit(RUN.suite("A drain's arms fall to the drain (rows 5b-3132 and 5b-3133)", body))
