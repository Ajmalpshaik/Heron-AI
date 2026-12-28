#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
COPE_FRAMING version 3 cuts the beam that ends on another, and leaves the one
that runs on - RUN, not read: the card's own rule is compiled as it stands.

    python tests/test_cope_framing_rule.py [folder]

Exits 0 on a pass, 1 on a failure, 3 when it could not run (no .NET SDK) -
3 is NOT a pass (tests/README.md). A second folder of the same shape may be
named, to see it fail on older code.

WHY IT EXISTS - row 5b-2574. A main beam and its secondaries handed in together:
version 2 cut the secondaries by the main, and the main by every secondary.

WHAT IT CANNOT SAY: what Revit cuts, and how wide Revit's own solid is. Group UU.
"""

import importlib.util
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
SPEC = importlib.util.spec_from_file_location(
    "region_small_arcs", os.path.join(HERE, "test_region_small_arcs.py"))
REGION = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(REGION)
check = REGION.check

BASE = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else REGION.ROOT
CS = os.path.join(BASE, "brain", "fragments", "cope-framing", "impl", "any", "fragment.cs")

# Lines in millimetres. Half widths of 75 unless said. The main runs 0 to 8000 in x.
HELPERS = """
Func<double[], List<double[]>> at = mm => Enumerable.Range(0, mm.Length / 2)
    .Select(i => new[] { mm[2 * i] / 304.8, mm[2 * i + 1] / 304.8 }).ToList();
// Which of the two is cut by the other: "A", "B", or "both", as version 2 did.
Func<double[], double[], double, double, string> cut = (a, b, halfA, halfB) =>
{
    var aEnds = endsOn(at(a), halfA / 304.8, at(b), halfB / 304.8);
    var bEnds = endsOn(at(b), halfB / 304.8, at(a), halfA / 304.8);
    return aEnds == bEnds ? "both" : aEnds ? "A" : "B";
};
Func<double[], double[], string> beside = (a, b) => cut(a, b, 75, 75);
var main = new double[] { 0, 0, 8000, 0 };
var bent = Enumerable.Range(0, 25).SelectMany(i => new[] { 8000 * Math.Cos(i * Math.PI / 48), 8000 * Math.Sin(i * Math.PI / 48) }).ToArray();
"""

# (what it holds, the C# asked, the answer)
RUNS = [
    ("a secondary ending on the main's line is the one cut", "beside(new double[] { 3000, 0, 3000, 5000 }, main)", "A"),
    ("the same, handed over the other way round", "beside(main, new double[] { 3000, 0, 3000, 5000 })", "B"),
    ("and drawn from its far end", "beside(new double[] { 3000, 5000, 3000, 0 }, main)", "A"),
    ("one stopping at the main's face, with a gap of 20", "beside(new double[] { 3000, 95, 3000, 5000 }, main)", "A"),
    ("one ending on the far side of the main's line", "beside(new double[] { 3000, -60, 3000, 5000 }, main)", "A"),
    ("a skew secondary", "beside(new double[] { 3000, 0, 6000, 3000 }, main)", "A"),
    ("a wide main, its secondary stopping at the face", "cut(new double[] { 3000, 150, 3000, 5000 }, main, 75, 150)", "A"),
    ("a main past a secondary near its own end", "beside(new double[] { 200, 0, 200, 5000 }, main)", "A"),
    ("a secondary ending on a curved main", "beside(new double[] { 0, 0, 5656.9, 5656.9 }, bent)", "A"),
    ("a corner, each ending on the other", "beside(new double[] { 0, 0, 0, 5000 }, main)", "both"),
    ("a corner where the main stops at the other's far face", "beside(new double[] { 75, 0, 75, 5000 }, main)", "both"),
    ("two crossing, neither ending there", "beside(new double[] { 3000, -5000, 3000, 5000 }, main)", "both"),
    ("two in one line, end to end", "beside(new double[] { 8000, 0, 16000, 0 }, main)", "both"),
    ("one lying along the other", "beside(new double[] { 3000, 20, 6000, 20 }, main)", "both"),
    ("one ending short of the main by 300", "beside(new double[] { 3000, 375, 3000, 5000 }, main)", "both"),
    ("a post, with no length in plan", "beside(new double[] { 3000, 0, 3000, 0 }, main)", "both"),
    ("a main whose width could not be read, met at its face", "cut(new double[] { 3000, 95, 3000, 5000 }, main, 75, 0)", "both"),
    ("a point past a line's end is measured square to it",
     "(nearestOn(at(main), new[] { 9000 / 304.8, 75 / 304.8 })[4] * 304.8).ToString(\"0\")", "75"),
]


def main():
    print("The beam that ends on another is the one coped (row 5b-2574)")
    text = REGION.read(CS)
    code = re.sub(r"\s+", " ", re.sub(r"//[^\n]*", "", text))
    blocks = REGION.marked(text)
    check(len(blocks) == 1 and "endsOn" in "".join(blocks), "the rule is marked RUN WITHOUT REVIT")
    asked = code.find("onlyEndsOn(candidate, beam)) { endHere.Add(candidate.Id); continue; }")
    check(0 < asked < code.find("beam.AddCoping("), "it is asked before the cut")
    check("candidate.Category.Id == framingCategory && onlyEndsOn(" in code, "and of beams alone, never of a column")
    check("if (before.Contains(candidate.Id)) { alreadyCoped++; continue; }" in code, "a cut already there is counted as before")
    check("meets no structural column and no other beam" in code, "a beam that meets nothing is named")
    check('refused = "No beam was coped. "' in code and "if (coped == 0 && alreadyCoped == 0)" in code,
          "a call that cut nothing, with nothing there, says why in `refused`")
    if not REGION.failures:
        lines = (["using System;", "using System.Collections.Generic;", "using System.Linq;"] + blocks + [HELPERS]
                 + ['Console.WriteLine("RUN|%d|" + (%s));' % (i, row[1]) for i, row in enumerate(RUNS)])
        out, why = REGION.run("\n".join(lines) + "\n")
        if out is None:
            print("NOT RUN - %s. NOT RUN is not a pass (tests/README.md)." % why)
            return 3
        answers = dict(line.split("|", 2)[1:] for line in out if line.startswith("RUN|"))
        if not answers:
            print("\n".join(out))
        for index, (name, _, wanted) in enumerate(RUNS):
            got = answers.get(str(index))
            check(got == wanted, "%s: %s%s" % (name, wanted, "" if got == wanted else " - got %r" % (got,)))
    print()
    print("%d passed, %d failed" % (REGION.passes[0], len(REGION.failures)))
    return 1 if REGION.failures else 0


if __name__ == "__main__":
    sys.exit(main())
