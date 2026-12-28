#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
CHECK_MINIMUM_CLEARANCE warns of a missing insulation only for what can carry
one - the card's own count and sentences, run against a stand-in.

    python tests/test_bare_is_what_can_be_insulated.py

WHY THIS EXISTS
---------------
Row 5b-2912, seen in Revit 2024. An insulated duct was measured against a wall
with the insulation counted, and the answer opened "WARNING: 1 element(s) carry
NO insulation in the model" - the wall. And a thickness ASSUMED was put on the
wall too, so the gap between the two came out one thickness too small.

HOW
---
Two parts of fragment.cs - what thickness each element gets, and the count of the
insulated and the bare with its findings - compiled against a small stand-in: the rest of the card reads links and boxes, and is not what is
asked here. No vendor type is named.

WHAT IT CANNOT SAY
------------------
What category Revit gives an element. A pass is NOT a proof: NEEDS REAL REVIT.
Exits 3 when .NET is absent or cannot build here, which is NOT a pass.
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

CARD = os.path.join(RUNNER.ROOT, "brain", "fragments", "check-minimum-clearance", "impl", "any", "fragment.cs")
FROM = "// ---- version 3: CHECK_INSULATION_CLEARANCE's findings"
TO = "if (withoutBox.Count > 0)"
JACKETS_FROM = "// Each element once: its jacket"
JACKETS_TO = "// IGNORE CONNECTED (version 3)"

PROGRAM = r"""
namespace HeronBare
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;

    public enum BuiltInCategory { OST_Walls = 1, OST_MechanicalEquipment, OST_DuctCurves, OST_DuctFitting, OST_DuctAccessory,
        OST_FlexDuctCurves, OST_PipeCurves, OST_PipeFitting, OST_PipeAccessory, OST_FlexPipeCurves, OST_DuctTerminal }
    public class ElementId
    {
        public readonly long Value;
        public ElementId(long value) { Value = value; }
        public ElementId(BuiltInCategory value) { Value = -(long)value; }
        public override string ToString() { return Value.ToString(System.Globalization.CultureInfo.InvariantCulture); }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other).Value == Value; }
        public override int GetHashCode() { return Value.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public class Category { public ElementId Id; }
    public class Element { public ElementId Id; public Category Category; }
    public class Document
    {
        public Dictionary<long, Element> Model = new Dictionary<long, Element>();
        public Element GetElement(ElementId id) { Element one; return Model.TryGetValue(id.Value, out one) ? one : null; }
    }

    public static class Program
    {
        static Dictionary<string, object> Said(Document doc, HashSet<ElementId> measurable, HashSet<ElementId> lagged,
            bool includeInsulation, double assumeThicknessMm)
        {
            const double MillimetresPerFoot = 304.8;
            var assumedFeet = assumeThicknessMm > 0.0 ? assumeThicknessMm / MillimetresPerFoot : 0.0;
            var insulationOn = includeInsulation || assumedFeet > 0.0;
            Func<Element, double> modelledJacketOf = element => lagged.Contains(element.Id) ? 30 / MillimetresPerFoot : 0.0;
#line 1 "check-minimum-clearance/fragment.cs, the jackets"
%(jackets)s
#line default
            // As the card takes them off a pair's bare gap: each element's own, once.
            var jackets = measurable.Select(id => Math.Round(jacketOf(doc.GetElement(id)) * MillimetresPerFoot, 1)).ToList();
            var sloped = new HashSet<ElementId>();
            int violations = 0, pairsChecked = 1, clashing = 0, notStacked = 0;
            bool stackedOnly = false, refused = false, againstGiven = false, overlapAsClash = true;
            var againstElements = new List<Element>();
            var againstMissing = new List<ElementId>();
#line 1 "check-minimum-clearance/fragment.cs"
%(part)s
#line default
            return new Dictionary<string, object> { { "insulated", insulatedCount }, { "bare", bareCount }, { "findings", findings },
                { "jackets", jackets }, { "assumed", assumedJacket.Count } };
        }

        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    var doc = new Document();
                    var measurable = new HashSet<ElementId>();
                    var insulated = new HashSet<ElementId>();
                    foreach (var item in one.GetProperty("has").EnumerateArray())
                    {
                        var words = item.GetString().Split(' ');
                        var element = new Element { Id = new ElementId(doc.Model.Count + 1) };
                        if (words[0] != "none")
                            element.Category = new Category { Id = new ElementId((BuiltInCategory)Enum.Parse(typeof(BuiltInCategory), words[0])) };
                        doc.Model[element.Id.Value] = element;
                        measurable.Add(element.Id);
                        if (words.Length > 1) insulated.Add(element.Id);
                    }
                    Console.WriteLine(JsonSerializer.Serialize(Said(doc, measurable, insulated,
                        one.GetProperty("on").GetBoolean(), one.GetProperty("assume").GetDouble())));
                }
            return 0;
        }
    }
}
"""

CAN = ["OST_DuctCurves", "OST_DuctFitting", "OST_DuctAccessory", "OST_FlexDuctCurves",
       "OST_PipeCurves", "OST_PipeFitting", "OST_PipeAccessory", "OST_FlexPipeCurves"]
CASES = {
    "a lagged duct and a wall": {"has": ["OST_DuctCurves lagged", "OST_Walls"], "on": True, "assume": 0},
    "only walls and equipment": {"has": ["OST_Walls", "OST_MechanicalEquipment", "OST_DuctTerminal", "none"], "on": True, "assume": 0},
    "one of each that can, bare": {"has": CAN + ["OST_Walls"], "on": True, "assume": 0},
    "bare pipes": {"has": ["OST_PipeCurves", "OST_PipeCurves"], "on": True, "assume": 0},
    "assumed": {"has": ["OST_PipeCurves", "OST_Walls"], "on": False, "assume": 50},
    "assumed on each that can": {"has": CAN + ["OST_DuctCurves lagged", "OST_Walls", "OST_MechanicalEquipment"], "on": True, "assume": 50},
    "not counted": {"has": ["OST_PipeCurves", "OST_Walls"], "on": False, "assume": 0},
}


def run(tfm, work):
    with io.open(CARD, encoding="utf-8") as fh:
        code = fh.read()
    text = PROGRAM
    for name, first, last in (("%(jackets)s", JACKETS_FROM, JACKETS_TO), ("%(part)s", FROM, TO)):
        start = code.find(first)
        end = code.find(last, start)
        if start < 0 or end < 0:
            print("    the part of the card this runs is not where it was")
            return None
        text = text.replace(name, code[start:end])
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


def main():
    print("Bare is what can carry an insulation and has none (row 5b-2912)")
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-bare-")
    try:
        said = run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(said is not None, "that part of the card's C# builds and answers (%s)" % tfm):
        return 1

    def line_of(label, word):
        return [line for line in said[label]["findings"] if word in line]

    got = said["a lagged duct and a wall"]
    check(got["insulated"] == 1 and got["bare"] == 0 and not line_of("a lagged duct and a wall", "WARNING"),
          "a lagged duct beside a wall: no warning, nothing bare - got %s bare, %s" % (got["bare"], got["findings"][:1]))
    check(line_of("a lagged duct and a wall", "2 element(s) measurable: 1 insulated in the model, 0 with none, 1 that take no insulation"),
          "and the line of numbers still adds up - got %s" % line_of("a lagged duct and a wall", "measurable"))
    got = said["only walls and equipment"]
    check(got["bare"] == 0 and not line_of("only walls and equipment", "WARNING"),
          "nothing that can carry one: no warning - got %s bare" % got["bare"])
    got = said["one of each that can, bare"]
    check(got["bare"] == 8 and got["findings"][0].startswith("WARNING: 8 element(s) carry NO insulation"),
          "ducts, pipes, flex, fittings and accessories are all counted, and said first - got %s, %r" % (got["bare"], got["findings"][0]))
    got = said["bare pipes"]
    check(got["bare"] == 2 and got["findings"][0].startswith("WARNING: 2 element(s)")
          and line_of("bare pipes", "2 element(s) measurable: 0 insulated in the model, 2 with none. Read"),
          "with pipes alone every word is version 7's - got %s" % line_of("bare pipes", "measurable"))
    got = said["assumed"]
    check(got["bare"] == 1 and not line_of("assumed", "WARNING"), "an assumed thickness: no warning, as before")
    check(got["jackets"] == [50.0, 0.0] and got["assumed"] == 1,
          "50 mm assumed on a pipe beside a wall: the gap loses 50 mm, not 100 - got %s off it" % got["jackets"])
    check(line_of("assumed", "1 with none (uninsulated treated as 50 mm), 1 that take no insulation")
          and line_of("assumed", "measured with none assumed"),
          "and the line says the wall was given none - got %s" % line_of("assumed", "measurable"))
    got = said["assumed on each that can"]
    check(got["jackets"] == [50.0] * 8 + [30.0, 0.0, 0.0] and got["assumed"] == 8,
          "all eight that take it get it, a lagged duct keeps its own, a wall and equipment none - got %s" % got["jackets"])
    check(said["a lagged duct and a wall"]["jackets"] == [30.0, 0.0], "nothing assumed: the modelled thickness alone, as before")
    check(not line_of("not counted", "measurable") and not line_of("not counted", "WARNING"),
          "insulation not counted: not a word about it, as before")

    print()
    if RUNNER.FAILURES:
        print("FAILED  %d check(s)" % len(RUNNER.FAILURES))
        return 1
    print("PASS    a wall is not called bare")
    return 0


if __name__ == "__main__":
    sys.exit(main())
