#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
FIND_NEAREST_ELEMENTS measures the way it was asked, says which way that was,
and refuses a word it does not know - the card's own C#, run against a stand-in.

    python tests/test_nearest_says_how_it_measured.py

WHY THIS EXISTS
---------------
Row 5b-2910, seen in Revit 2024. `metric` is centre, gap or manhattan, and any
other word was measured CENTRE TO CENTRE while the reply printed the word typed.
A pipe 4843 mm clear of a wall, asked with metric "surface", read 5133 mm.

HOW
---
As tests/test_lined_duct_speed.py: the whole fragment.cs against a small
stand-in of boxes. No vendor type is named. The output the old card has not got
is asked for only where it is there, so the old C# builds here and fails on what
it answers.

WHAT IT CANNOT SAY
------------------
What box Revit gives an element. A pass is NOT a proof: NEEDS REAL REVIT. Exits
3 when .NET is absent or cannot build here, which is NOT a pass.
"""

import importlib.util
import io
import json
import os
import shutil
import subprocess
import sys
import tempfile

import yaml

HERE = os.path.dirname(os.path.abspath(__file__))
SPEC = importlib.util.spec_from_file_location("delete_reply", os.path.join(HERE, "test_delete_reply.py"))
RUNNER = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(RUNNER)
check = RUNNER.check

CARD = os.path.join(RUNNER.ROOT, "brain", "fragments", "find-nearest-elements")

PROGRAM = r"""
namespace HeronNearest.Stand
{
    using System;
    using System.Collections.Generic;

    public class ElementId
    {
        public static readonly ElementId InvalidElementId = new ElementId(-1);
        public readonly long Value;
        public ElementId(long value) { Value = value; }
        public override string ToString() { return Value.ToString(System.Globalization.CultureInfo.InvariantCulture); }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other).Value == Value; }
        public override int GetHashCode() { return Value.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public class XYZ { public double X, Y, Z; }
    public class BoundingBoxXYZ { public XYZ Min, Max; }
    public class Element
    {
        public ElementId Id;
        public BoundingBoxXYZ Box;
        public BoundingBoxXYZ get_BoundingBox(object view) { return Box; }
    }
    public class Document
    {
        public Dictionary<long, Element> Model = new Dictionary<long, Element>();
        public Element GetElement(ElementId id) { Element one; return Model.TryGetValue(id.Value, out one) ? one : null; }
    }
}

namespace HeronNearest
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronNearest.Stand;

    public static class Program
    {
        static Dictionary<string, object> Nearest(Document doc, IList<Element> elements, IList<Element> targets,
            ICollection<ElementId> against, string metric, double withinMm)
        {
#line 1 "find-nearest-elements/fragment.cs"
%(card)s
#line default
            return new Dictionary<string, object> {
                { "nearest", nearest.ToDictionary(p => p.Key.ToString(), p => p.Value.Value) },
                { "distancesMm", distancesMm.ToDictionary(p => p.Key.ToString(), p => Math.Round(p.Value, 3)) },
                { "tied", tied.Count }, { "unmeasurable", unmeasurable.Count }, { "withinRadius", withinRadius },
                { "how", how }, { "refused", %(refused)s } };
        }

        static XYZ At(double x, double y, double z) { return new XYZ { X = x / 304.8, Y = y / 304.8, Z = z / 304.8 }; }

        public static int Main(string[] args)
        {
            // A pipe 100 across and 2000 long, and a wall 200 thick and 8000 long
            // whose face is 3000 clear of it.
            var doc = new Document();
            var pipe = new Element { Id = new ElementId(1), Box = new BoundingBoxXYZ { Min = At(0, 0, 0), Max = At(2000, 100, 100) } };
            var wall = new Element { Id = new ElementId(2), Box = new BoundingBoxXYZ { Min = At(0, 3100, 0), Max = At(8000, 3300, 100) } };
            foreach (var one in new[] { pipe, wall }) doc.Model[one.Id.Value] = one;
            foreach (var word in JsonSerializer.Deserialize<string[]>(File.ReadAllText(args[0])))
                Console.WriteLine(JsonSerializer.Serialize(Nearest(doc, new List<Element> { pipe }, new List<Element> { wall },
                    null, word, 9000)));
            return 0;
        }
    }
}
"""

CENTRE = round((3000.0 ** 2 + 3150.0 ** 2) ** 0.5, 3)
GAP = 3000.0
MANHATTAN = 6150.0
AS_GAP = ["surface", "Face", "edge", " clear ", "CLEARANCE"]
UNKNOWN = ["surfcae", "closest"]
WORDS = ["centre", "gap", "manhattan", "center", ""] + AS_GAP + UNKNOWN


def run(tfm, work):
    with io.open(os.path.join(CARD, "impl", "any", "fragment.cs"), encoding="utf-8") as fh:
        code = fh.read()
    text = PROGRAM.replace("%(refused)s", "refused" if "var refused " in code else '""').replace("%(card)s", code)
    with io.open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as fh:
        fh.write(text)
    with io.open(os.path.join(work, "HeronDelete.csproj"), "w", encoding="utf-8") as fh:
        fh.write(RUNNER.PROJECT % tfm)
    with io.open(os.path.join(work, "cases.json"), "w", encoding="utf-8") as fh:
        json.dump(WORDS, fh)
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
    if ran.returncode != 0 or len(lines) != len(WORDS):
        print("\n".join("    " + line for line in lines[-25:]))
        return None
    return dict(zip(WORDS, (json.loads(line) for line in lines)))


def main():
    print("The nearest is measured the way it was asked, and says which way (row 5b-2910)")
    with io.open(os.path.join(CARD, "fragment.yaml"), encoding="utf-8") as fh:
        provides = dict((one["name"], one) for one in yaml.safe_load(fh)["contract"]["provides"])
    check(provides.get("refused", {}).get("type") == "string",
          "the card declares `refused` as text, so a word it does not know reads REFUSED")
    check(provides.get("how", {}).get("role") == "accounting",
          "and `how`, as the way it measured and never as a thing it found")

    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-nearest-")
    try:
        said = run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(said is not None, "the card's C# builds and answers (%s)" % tfm):
        return 1

    for word, wanted, way in (("centre", CENTRE, "centre to centre"), ("center", CENTRE, "centre to centre"),
                              ("", CENTRE, "centre to centre"), ("gap", GAP, "gap"), ("manhattan", MANHATTAN, "manhattan")):
        got = said[word]
        check(got["distancesMm"] == {"1": wanted} and got["refused"] == "" and way in got["how"].lower() and " " in got["how"].strip(),
              "metric %r measures %s mm and says so in words - got %s, %r" % (word, wanted, got["distancesMm"], got["how"]))
    for word in AS_GAP:
        got = said[word]
        check(got["distancesMm"] == {"1": GAP} and got["refused"] == "" and "gap" in got["how"]
              and word.strip().lower() in got["how"].lower(),
              "metric %r is read as gap, 3000 mm, and says so - got %s, %r" % (word, got["distancesMm"], got["how"]))
    for word in UNKNOWN:
        got = said[word]
        check(got["nearest"] == {} and got["distancesMm"] == {} and got["withinRadius"] == ""
              and got["tied"] == 0 and got["unmeasurable"] == 0,
              "metric %r measures nothing - got %s" % (word, got["distancesMm"]))
        check(word in got["refused"] and all(name in got["refused"] for name in ("centre", "gap", "manhattan")),
              "and is refused, naming the three - got %r" % got["refused"])
        check(word not in got["how"], "and `how` does not pass the word off as a way of measuring - got %r" % got["how"])

    print()
    if RUNNER.FAILURES:
        print("FAILED  %d check(s)" % len(RUNNER.FAILURES))
        return 1
    print("PASS    the answer is measured the way it says it is")
    return 0


if __name__ == "__main__":
    sys.exit(main())
