#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Two different things are never called duplicates, and a true copy still is.

    python tests/test_duplicate_rule.py

WHY THIS EXISTS
---------------
FIND_DUPLICATE_ELEMENTS hands on what somebody deletes next. Its first version
asked for one type and one middle point and nothing else, so two pipes crossing
at their middles, a long and a short one, or two rings about one centre were
"duplicates" (FRAGMENT-ISSUES row 5b-2342, issue #2122, found in review).

IT RUNS THE FRAGMENT'S OWN LINES. The rule is numbers only and sits between two
marks in the fragment; this takes those lines out of the file, builds them with
.NET and asks them about made-up elements. Beside each pair that must differ,
the old rule - type and point alone - is asked too and must say "duplicate", so
the pair is one that really went wrong.

WHAT IT DOES NOT HOLD: what the fragment reads from Revit to fill those numbers.
That is the card's proof, owed.

Exit 3 when there is no .NET here to build with: NOT a pass.
"""

import os
import re
import shutil
import subprocess
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FRAGMENT = os.path.join(ROOT, "brain", "fragments", "find-duplicate-elements", "impl", "any", "fragment.cs")
COULD_NOT_RUN = 3

WIRING = (
    ('if (says.Count > 0) toLose[index] = string.Join(", ", says.ToArray());',
     "what an element has to lose is kept against that element"),
    ("var named = element.get_Parameter(BuiltInParameter.AREA_SCHEME_ID);",
     "the line's own parameter is asked for its area scheme"),
    ("scheme = doc.GetElement(named.AsElementId()) as AreaScheme;",
     "and the scheme it names is the one compared"),
    ("if (asking == null) asking = toAsk(alikePairs, endsOf, MostAsked);",
     "the ones to ask are chosen from the pairs found alike, up to the limit"),
    ("if (asking.Contains(index)) ids.UnionWith(element.GetDependentElements(null));",
     "only the ones chosen are asked what goes with them"),
    ("else alikePairs.Add(new[] { i, j });", "every pair found alike is counted for the limit"),
    ("if (element.Category != null && element.Category.Id.Equals(new ElementId(BuiltInCategory.OST_AreaSchemeLines))) {",
     "an area boundary line, and no other, is asked for its area scheme"),
    ("words.Add(areaSchemeWord(scheme == null ? null : scheme.Id.ToString()));",
     "the area scheme is compared, and none known is refused"),
    ("var extraOnes = clustersFound.SelectMany(cluster => cluster.Skip(1)).ToList();",
     "every extra, and not the one kept, is spoken of"),
    ("findings.AddRange(lossSaid(extraOnes, i => candidates[i].Id.ToString(), toLose, wouldNotRead, endsOf, asking, MostAsked));",
     "what the extras have to lose is said, from what was read"),
    ("catch (Exception ex) { wouldNotRead[index] = ex.Message.Trim(); known = double.MaxValue; }",
     "ends Revit would not give are said to be unread"),
    ("wouldNotRead[index] = ex.Message.Trim(); return new[] { joined, double.MaxValue, 0.0 };",
     "what Revit would not say goes with it is said to be unread"),
    ("BuiltInCategory.OST_PipeCurvesCenterLine, BuiltInCategory.OST_PipeFittingCenterLine, "
     "BuiltInCategory.OST_FlexPipeCurvesCenterLine, BuiltInCategory.OST_DuctCurvesCenterLine, "
     "BuiltInCategory.OST_DuctFittingCenterLine, BuiltInCategory.OST_FlexDuctCurvesCenterLine, "
     "BuiltInCategory.OST_CableTrayCenterLine, BuiltInCategory.OST_CableTrayFittingCenterLine, "
     "BuiltInCategory.OST_ConduitCenterLine, BuiltInCategory.OST_ConduitFittingCenterLine, "
     "BuiltInCategory.OST_FabricationPipeworkCenterLine, BuiltInCategory.OST_FabricationDuctworkCenterLine, "
     "BuiltInCategory.OST_FabricationContainmentCenterLine, "
     "}.Select(own => new ElementId(own).ToString()));",
     "the centre lines Revit draws in pipe, duct, flex, tray, conduit and fabrication parts are known by category (row 5b-2372)"),
    ("if (each is IndependentTag || each is SpatialElementTag) tags++; "
     "else goesToo.Add(new[] { each.Category.Id.ToString(), each.Category.Name });",
     "a tag is counted as a tag, and the rest with its category's id"),
    ("var others = namesToLose(goesToo, revitsOwnLines);",
     "and only what is not Revit's own centre line is something to lose"),
)

HOST = r"""
using System;
using System.Collections.Generic;
using System.Linq;

public static class Program
{
    static int failed = 0;
    static void Check(bool ok, string what)
    {
        Console.WriteLine((ok ? "  PASS  " : "  FAIL  ") + what);
        if (!ok) failed++;
    }

    static double[] P(double x, double y, double z) { return new[] { x / 304.8, y / 304.8, z / 304.8 }; }

    public static int Main()
    {
//RULE//
        // A made-up element: its line in millimetres from its own point.
        Func<double[][], double, double[], Tuple<string[], Dictionary<string, double[][]>>> thing =
            (path, size, turn) => Tuple.Create(new[] { "view|-1", "level|311" }, new Dictionary<string, double[][]>
            {
                { "path", path }, { "across", new double[0][] }, { "facing", new double[0][] },
                { "turn", turn == null ? new double[0][] : new[] { turn } },
                { "section", new[] { new[] { size / 304.8, 0.0, 0.0 } } }, { "box", new double[0][] },
            });
        Func<Func<double, double[]>, int, double[][]> along = (at, spans) =>
            Enumerable.Range(0, spans + 1).Select(s => at((double)s / spans)).ToArray();
        // A line through its middle, `length` long, `angle` degrees round.
        Func<double, double, double[][]> line = (length, angle) => along(t => P(
            (t - 0.5) * length * Math.Cos(angle * Math.PI / 180), (t - 0.5) * length * Math.Sin(angle * Math.PI / 180), 0), 4);
        // An arc through its own middle, `half` degrees to either side of it.
        Func<double, double, double[][]> arc = (radius, half) => along(t => P(
            radius * Math.Sin((2 * t - 1) * half * Math.PI / 180),
            radius * (Math.Cos((2 * t - 1) * half * Math.PI / 180) - 1), 0), 4);
        // A spline-like line: the same ends and the same middle, bent by `bend` between.
        Func<double, double[][]> bent = bend => along(t => P(
            (t - 0.5) * 3000, bend * Math.Sin(4 * Math.PI * t) + 300 * Math.Sin(Math.PI * t) - 300, 0), 32);
        Func<double[], double, double[][]> ring = (axis, radius) => acrossCentre(axis, radius / 304.8);
        Func<double, double, double, Tuple<string[], Dictionary<string, double[][]>>> ellipse = (a, b, angle) =>
        {
            var c = Math.Cos(angle * Math.PI / 180); var s = Math.Sin(angle * Math.PI / 180);
            var made = thing(ring(new[] { c, s, 0.0 }, a), 0, null);
            made.Item2["across"] = ring(new[] { -s, c, 0.0 }, b);
            return made;
        };

        var up = new[] { 0.0, 0.0, 1.0 };
        var within = 1.0 / 304.8 + 1e-6;
        var here = P(0, 0, 0);
        Func<Tuple<string[], Dictionary<string, double[][]>>[], Func<int, int, string>, int> extras = (all, rule) =>
            grouped(all.Select(x => "one type").ToList(), all.Select(x => here).ToList(), 5 / 304.8, rule, i => new[] { 0.0 }).Sum(g => g.Count - 1);

        Action<string, Tuple<string[], Dictionary<string, double[][]>>, Tuple<string[], Dictionary<string, double[][]>>>
            differ = (what, a, b) =>
        {
            Check(extras(new[] { a, b }, (i, j) => "") == 1
                  && extras(new[] { a, b }, (i, j) => i == 0 ? tellsApart(a, b, within) : tellsApart(b, a, within)) == 0,
                  what + " are not duplicates - type and point alone said they were");
        };
        Action<string, Tuple<string[], Dictionary<string, double[][]>>, Tuple<string[], Dictionary<string, double[][]>>>
            same = (what, a, b) => Check(extras(new[] { a, b }, (i, j) => tellsApart(a, b, within)) == 1, what);

        differ("two rings about one centre, radius 500 and 1000", thing(ring(up, 500), 0, null), thing(ring(up, 1000), 0, null));
        differ("two rings about one centre, one on edge", thing(ring(up, 500), 0, null), thing(ring(new[] { 1.0, 0.0, 0.0 }, 500), 0, null));
        differ("two ellipses of other radii", ellipse(800, 400, 0), ellipse(800, 300, 0));
        differ("two ellipses, one turned", ellipse(800, 400, 0), ellipse(800, 400, 30));
        differ("two arcs through one middle, of other radius", thing(arc(1000, 40), 0, null), thing(arc(2000, 20), 0, null));
        differ("two arcs through one middle, with other ends", thing(arc(1000, 40), 0, null), thing(arc(1000, 25), 0, null));
        differ("two splines with the same ends and middle, bent otherwise", thing(bent(200), 0, null), thing(bent(-200), 0, null));
        differ("two pipes crossing at their middles", thing(line(3000, 0), 100, null), thing(line(3000, 90), 100, null));
        differ("a long and a short pipe with one middle", thing(line(6000, 0), 100, null), thing(line(2000, 0), 100, null));
        differ("a 20 mm and a 25 mm pipe on one line", thing(line(3000, 0), 20, null), thing(line(3000, 0), 25, null));
        differ("a line and an arc through one middle", thing(line(3000, 0), 0, null), thing(arc(1000, 40), 0, null));
        differ("a family and its copy turned 45 degrees", thing(new[] { here }, 0, new[] { 1.0, 0.0, 0.0 }),
               thing(new[] { here }, 0, new[] { Math.Sqrt(0.5), Math.Sqrt(0.5), 0.0 }));
        var elsewhere = thing(line(3000, 0), 100, null);
        elsewhere.Item1[0] = "view|77";
        differ("one line drawn in two views", thing(line(3000, 0), 100, null), elsewhere);
        Check(tellsApart(elsewhere, thing(line(3000, 0), 100, null), within) == "another view", "and it says which: another view");

        same("a true copy is found", thing(line(3000, 20), 100, null), thing(line(3000, 20), 100, null));
        same("and one drawn from the other end", thing(line(3000, 20), 100, null), thing(line(3000, 200), 100, null));
        same("and an arc drawn from the other end", thing(arc(1000, 40), 0, null), thing(arc(1000, 40).Reverse().ToArray(), 0, null));
        same("and a beam drawn from the other end, turned half round with it",
             thing(line(3000, 0), 0, new[] { 1.0, 0.0, 0.0 }), thing(line(3000, 180), 0, new[] { -1.0, 0.0, 0.0 }));
        same("and a ring whose axis points the other way", thing(ring(up, 500), 0, null), thing(ring(new[] { 0.0, 0.0, -1.0 }, 500), 0, null));
        same("and a family", thing(new[] { here }, 0, new[] { 1.0, 0.0, 0.0 }), thing(new[] { here }, 0, new[] { 1.0, 0.0, 0.0 }));
        differ("a family and its copy turned half round", thing(new[] { here }, 0, new[] { 1.0, 0.0, 0.0 }),
               thing(new[] { here }, 0, new[] { -1.0, 0.0, 0.0 }));

        // Every pair is asked: the pair is not the first of its cell.
        var three = new[] { thing(line(3000, 90), 100, null), thing(line(3000, 0), 100, null), thing(line(3000, 0), 100, null) };
        var found = grouped(new[] { "a", "a", "a" }, new[] { here, here, here }, 5 / 304.8, (i, j) => tellsApart(three[i], three[j], within), i => new[] { 0.0 });
        Check(found.Count == 1 && found[0].SequenceEqual(new[] { 1, 2 }), "a pair beside an unrelated third is found");
        Check(extras(new[] { three[1], three[1], three[1] }, (i, j) => "") == 2, "three of one thing are two extras");

        // PARTS OF SOMETHING. A nested part, or a member of a group, an assembly
        // or a stacked wall, is never an extra, whatever it stands on.
        Func<string, Tuple<string[], Dictionary<string, double[][]>>> partOf = owner =>
        {
            var made = thing(new[] { here }, 0, new[] { 1.0, 0.0, 0.0 });
            return Tuple.Create(made.Item1.Concat(new[] { "part of|" + owner }).ToArray(), made.Item2);
        };
        same("two loose copies are still found", partOf("nothing"), partOf("nothing"));
        differ("the nested parts of two families", partOf("family instance id 7"), partOf("family instance id 8"));
        differ("the members of two groups", partOf("group id 7"), partOf("group id 8"));
        differ("a loose element on a member of a group", partOf("nothing"), partOf("group id 8"));
        differ("two alike parts of one assembly", partOf("assembly id 7"), partOf("assembly id 7"));
        Check(tellsApart(partOf("nothing"), partOf("group id 8"), within) == "part of another element",
              "and it says so: part of another element");

        // WALLS: where the body stands, and what sits in it.
        Func<double, double, double[][], Tuple<string[], Dictionary<string, double[][]>>> wall = (one, two, holds) =>
        {
            var made = thing(line(4000, 0), 0, null);
            made.Item2["sides"] = new[] { P(0, one, 0), P(0, two, 0) };
            made.Item2["holds"] = holds;
            return made;
        };
        Func<double, double, double[]> door = (type, x) => new[] { type, x / 304.8, 0.0, 1000 / 304.8 };
        Func<double, double[]> gridLine = x => P(x, 0, 1500);
        var none = new double[0][];
        same("two walls whose faces are read in another order are one", wall(100, -100, none), wall(-100, 100, none));
        differ("two leaves side by side, drawn on one line", wall(0, 200, none), wall(0, -200, none));
        differ("a leaf on its line and one beside it", wall(100, -100, none), wall(0, 200, none));
        differ("a wall with a door and a plain one", wall(100, -100, new[] { door(50, 900) }), wall(100, -100, none));
        differ("two walls with a door in another place", wall(100, -100, new[] { door(50, 900) }), wall(100, -100, new[] { door(50, 1100) }));
        differ("two walls with another door type", wall(100, -100, new[] { door(50, 900) }), wall(100, -100, new[] { door(51, 900) }));
        differ("two curtain walls with other grid lines", wall(1, -1, new[] { gridLine(0) }), wall(1, -1, new[] { gridLine(0), gridLine(900) }));
        same("two walls with the same two doors, read in another order, are one",
             wall(100, -100, new[] { door(50, 900), door(51, -900) }), wall(100, -100, new[] { door(51, -900), door(50, 900) }));

        // NO EXTENT: an area, or a redundant room. The very same spot settles it.
        Func<double, bool, Tuple<string[], Dictionary<string, double[][]>>> area = (x, boxed) =>
        {
            var made = thing(new[] { here }, 0, null);
            made.Item2["spot"] = new[] { P(x, 0, 0) };
            if (boxed) made.Item2["box"] = new[] { P(-2000, -2000, 0), P(2000, 2000, 3000) };
            return made;
        };
        same("two areas at one point, with no extent, are one twice", area(0, false), area(0, false));
        same("and a room with an extent and its redundant copy", area(0, true), area(0, false));
        differ("two areas 4 mm apart with no extent", area(0, false), area(4, false));

        // WHICH ONE IS KEPT: the one with most to lose, else the first - and
        // every extra was compared with that one, also in a chain.
        Func<double[], double[][], Func<int, int, string>, string> kept = (xs, worths, rule) => string.Join("; ",
            grouped(xs.Select(x => "a").ToList(), xs.Select(x => P(x, 0, 0)).ToList(), 5 / 304.8, rule, i => worths[i])
                .Select(g => string.Join(",", g.Select(i => i.ToString()).ToArray())).ToArray());
        var bare = new[] { 0.0, 0.0, 0.0 };
        Check(kept(new[] { 0.0, 0.0, 0.0 }, new[] { bare, bare, bare }, (i, j) => "") == "0,1,2", "of three alike the first, the oldest, is kept");
        Check(kept(new[] { 0.0, 0.0, 0.0 }, new[] { bare, new[] { 0.0, 0.0, 3.0 }, new[] { 2.0, 0.0, 0.0 } }, (i, j) => "") == "2,0,1",
              "one with connected ends is kept before one with tags, and before an older one");
        Check(kept(new[] { 0.0, 4.0, 8.0 }, new[] { bare, bare, bare }, (i, j) => "") == "0,1",
              "in a chain, one too far from the one kept is not its extra");
        Check(kept(new[] { 0.0, 4.0, 8.0 }, new[] { bare, new[] { 1.0, 0.0, 0.0 }, bare }, (i, j) => "") == "1,0,2",
              "and with the middle one kept, both beside it are");
        Check(kept(new[] { 0.0, 0.0, 0.0 }, new[] { bare, bare, new[] { 1.0, 0.0, 0.0 } }, (i, j) => i == 0 && j == 1 ? "another size" : "") == "2,0,1"
              && kept(new[] { 0.0, 0.0, 0.0 }, new[] { bare, bare, new[] { 1.0, 0.0, 0.0 } }, (i, j) => i == 0 && j == 2 ? "another size" : "") == "2,1",
              "an extra is one that was found alike with the one KEPT");

        // AREA BOUNDARY LINES of two area schemes stand at the very same place.
        Func<string, Tuple<string[], Dictionary<string, double[][]>>> border = scheme =>
        {
            var made = thing(line(3000, 0), 0, null);
            return Tuple.Create(made.Item1.Concat(new[] { "area scheme|" + scheme }).ToArray(), made.Item2);
        };
        same("two area boundary lines of one scheme are one twice", border("7"), border("7"));
        differ("two area boundary lines of two schemes", border("7"), border("8"));

        Func<string, bool> refusesScheme = scheme =>
        {
            try { areaSchemeWord(scheme); return false; } catch (InvalidOperationException) { return true; }
        };
        Check(areaSchemeWord("7") == "area scheme|7" && refusesScheme(null) && refusesScheme(""),
              "an area boundary line of no known scheme is refused, not called alike");

        // WHAT GOES WITH AN ELEMENT is asked of no more than is needed.
        Func<int[][], double[], int, string> asks = (pairs, ends, most) =>
            string.Join(",", toAsk(pairs, i => ends[i], most).OrderBy(i => i).Select(i => i.ToString()).ToArray());
        var two = new[] { new[] { 0, 1 }, new[] { 2, 3 } };
        Check(asks(two, new[] { 0.0, 0.0, 0.0, 0.0 }, 10) == "0,1,2,3", "of alike ones with as many connected ends, each is asked");
        Check(asks(two, new[] { 0.0, 2.0, 0.0, 0.0 }, 10) == "0,2,3", "the only one with the most connected ends is kept anyway, so it is not asked");
        Check(asks(two, new[] { 0.0, 0.0, 0.0, 0.0 }, 3) == "0,1", "at the limit those that hang together are asked all or none");
        Check(asks(new[] { new[] { 0, 1 }, new[] { 1, 2 }, new[] { 3, 4 } }, new[] { 0.0, 0.0, 0.0, 0.0, 0.0 }, 2) == "3,4",
              "a chain counts as one, and one too long does not hold up the next");
        var heavy = new List<int[]>();
        for (var n = 0; n < 20000; n += 2) heavy.Add(new[] { n, n + 1 });
        Check(toAsk(heavy, i => 0.0, 1000).Count == 1000, "of 20,000 elements in pairs 1,000 are asked, not 20,000");

        // REVIT'S OWN CENTRE LINE is nothing to lose (row 5b-2372); a hosted
        // thing is, and one whose name only reads the same is too.
        var ownLines = new HashSet<string> { "-7001", "-7002" };
        Check(namesToLose(new[] { new[] { "-7001", "Center Line" } }, ownLines).Count == 0,
              "a pipe with nothing but Revit's own centre line has nothing to lose");
        Check(namesToLose(new[] { new[] { "-7001", "Center Line" }, new[] { "-8", "Pipe Insulations" }, new[] { "-9", "Center Line" } }, ownLines)
              .SequenceEqual(new[] { "Pipe Insulations", "Center Line" }), "what else goes with it is still named, by its category and not its name");

        // Something to lose, not told, and not looked at are three answers.
        // Extras 1 to 30: 1 and 2 have a tag, Revit refuses 3 to 5, 6 to 30 are past the limit.
        var tagged = new Dictionary<int, string> { { 1, "1 tag(s)" }, { 2, "1 tag(s)" } };
        var refusedOnes = new Dictionary<int, string> { { 3, "no" }, { 4, "no" }, { 5, "no" } };
        var nothingKnown = new Dictionary<int, string>();
        // 4 has two ends that were read; the ends of 5 would not read at all.
        Func<int, double> endsRead = i => i == 4 ? 2.0 : i == 5 ? double.MaxValue : 0.0;
        Func<int, string> idOf = i => "" + (100 + i);
        var firstFive = new HashSet<int> { 1, 2, 3, 4, 5 };
        Check(lossSaid(new[] { 1, 2 }, idOf, nothingKnown, nothingKnown, endsRead, firstFive, 1000).Count == 0,
              "with nothing to say of the extras, nothing is said");
        var said = lossSaid(Enumerable.Range(1, 30).ToList(), idOf, tagged, refusedOnes, endsRead, firstFive, 1000);
        Check(said.Count == 3, "something to lose, not told and not looked at are three sentences");
        Check(said.Count == 3 && said[0].Contains(" 3 of them HAVE THINGS OF THEIR OWN TO LOSE") && !said[0].Contains("id 103")
              && !said[0].Contains("id 105"), "an extra Revit would not tell of is not counted as one with things to lose");
        Check(said.Count == 3 && said[0].Contains("id 104 (2 connected end(s)"),
              "but one whose connected ends were read is, with those ends");
        Check(said.Count == 3 && !said[1].Contains("HAVE THINGS") && said[1].Contains(" 3 extra(s)") && said[1].Contains("not known")
              && said[1].Contains("id 103 (no); id 104 (no); id 105 (no)"), "and all Revit would not tell of are named as that");
        Check(said.Count == 3 && said[2].Contains("NOT LOOKED AT for 25 extra(s)") && said[2].Contains(" 1000 ") && said[2].EndsWith("and 5 more"),
              "and past the limit it says how many were not looked at, and the limit");

        // Place: the tolerance, a cell's edge, another kind, a tolerance of 0.
        Func<double, double, string, int> apart = (x, tolerance, kind) =>
            grouped(new[] { "a", kind }, new[] { P(4.9, 0, 0), P(4.9 + x, 0, 0) }, tolerance / 304.8, (i, j) => "", i => new[] { 0.0 }).Count;
        Check(apart(1, 5, "a") == 1, "1 mm apart, either side of a cell's edge, is one place");
        Check(apart(6, 5, "a") == 0, "6 mm apart is not, at 5 mm");
        Check(apart(0, 5, "b") == 0, "another type at the point is not a duplicate");
        Check(apart(0, 0, "a") == 1 && apart(1, 0, "a") == 0, "a tolerance of 0 finds only the very same point");

        // Not slow: 20,000 places, two on each, and not 200 million questions.
        var kinds = new List<string>(); var places = new List<double[]>(); var asked = 0;
        for (var n = 0; n < 20000; n++) { kinds.Add("a"); places.Add(P((n / 2) * 100, 0, 0)); }
        var many = grouped(kinds, places, 5 / 304.8, (i, j) => { asked++; return ""; }, i => new[] { 0.0 });
        Check(many.Count == 10000 && asked == 10000, "20,000 elements in 10,000 pairs are 10,000 questions");

        Console.WriteLine(failed == 0 ? "\nall passed" : "\n" + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
"""

PROJECT = """<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net%s.0</TargetFramework>
    <AssemblyName>Rule</AssemblyName>
    <ImplicitUsings>disable</ImplicitUsings>
    <Nullable>disable</Nullable>
    <InvariantGlobalization>true</InvariantGlobalization>
  </PropertyGroup>
</Project>
"""


def main():
    with open(FRAGMENT, encoding="utf-8") as handle:
        code = handle.read()
    rule = re.search(r"(?m)^// ---- RULE BEGIN.*\n([\s\S]*?)^// ---- RULE END", code)
    if rule is None:
        print("  FAIL  the fragment holds no rule that compares two elements - type and point alone")
        return 1
    if "tellsApart(one, other" not in code.split("RULE END")[1] or "Autodesk" in rule.group(1):
        print("  FAIL  the fragment does not use its rule, or the rule is no longer numbers only")
        return 1

    # WHAT CANNOT BE RUN HERE, because Revit fills it: the lines that join the
    # rule to Revit, whole statements and never a word of one, read with the
    # comments out. A line reworded on purpose is changed here too.
    joins = re.sub(r"\s+", " ", re.sub(r"//.*", "", code.split("RULE END")[1]))
    missing = [what for line, what in WIRING if joins.count(line) != 1]
    if joins.count("GetDependentElements(null)") != 1:
        missing.append("what goes with an element is asked in one place only")
    if len(re.findall(r"^const int MostAsked = 1000;", code, re.M)) != 1:
        missing.append("the limit is the 1,000 the card and its cases say")
    # Row 5b-2817: what the script declares outside every brace is printed in the
    # reply, and this list is every host in the model.
    declared = joins.find(" hostedOn = null;")
    if declared < 0 or joins[:declared].count("{") <= joins[:declared].count("}"):
        missing.append("the list of every host in the model is kept out of the reply")
    for what in missing:
        print("  FAIL  the fragment no longer holds: " + what)
    if missing:
        return 1

    try:
        version = subprocess.check_output(["dotnet", "--version"], stderr=subprocess.STDOUT).decode()
    except (OSError, subprocess.CalledProcessError):
        print("COULD NOT RUN - no .NET SDK here. This is exit 3, NOT a pass.")
        return COULD_NOT_RUN

    yard = tempfile.mkdtemp(prefix="heron-duplicate-rule-")
    try:
        with open(os.path.join(yard, "Rule.csproj"), "w", encoding="utf-8") as handle:
            handle.write(PROJECT % version.split(".")[0])
        with open(os.path.join(yard, "Program.cs"), "w", encoding="utf-8") as handle:
            handle.write(HOST.replace("//RULE//", rule.group(1)))
        built = subprocess.run(["dotnet", "build", yard, "-o", os.path.join(yard, "out"), "--nologo", "-v", "q"],
                               stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
        if built.returncode != 0:
            print("  FAIL  the rule does not build on its own")
            print(built.stdout.decode("utf-8", "replace")[-4000:])
            return 1
        ran = subprocess.run(["dotnet", os.path.join(yard, "out", "Rule.dll")],
                             stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
        print(ran.stdout.decode("utf-8", "replace"))
        return 0 if ran.returncode == 0 else 1
    finally:
        shutil.rmtree(yard, ignore_errors=True)


if __name__ == "__main__":
    sys.exit(main())
