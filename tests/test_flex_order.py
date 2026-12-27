#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
FLEX_FAMILY gets a trial's values in whatever order Revit will take them, and
starts every trial from the family's own values.

    python tests/test_flex_order.py

Exits 0 on a pass, 1 on a failure, 3 when it could not run (no .NET SDK) -
3 is NOT a pass (tests/README.md).

WHY THIS EXISTS
---------------
FRAGMENT-ISSUES row 5b-2249 (issue #1992): Revit solves the family at every
value written, so a shorter body written before its smaller groove was refused,
though the two together are a good size. Row 5b-2250: trial 2 was written over
trial 1, so a value of trial 1's could refuse one of trial 2's, though the card
says each trial starts from the family as it was.

HOW IT RUNS WITHOUT REVIT
-------------------------
The order - write, put off, try again - touches no Revit type and is marked "RUN
WITHOUT REVIT". The marked text is compiled as it is and given a make-believe
family: a length that must be at least twice a groove, and a pair that must stay
within 5 mm of each other. That the trial loop puts the values back first is read as text.

WHAT IT CANNOT SAY: what Revit does. NOT RUN in any Revit.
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

CS = os.path.join(REGION.ROOT, "brain", "fragments", "flex-family", "impl", "any", "fragment.cs")
check = REGION.check

# A family of three sizes. A write that leaves its rule broken is refused.
PROGRAM = """
Func<double[], bool> twice = held => held[0] >= 2 * held[1];
Func<double[], bool> close = held => Math.Abs(held[0] - held[1]) <= 5;
Action<string, Func<double[], bool>, double[], double[]> run = (name, rule, held, wanted) =>
{
    var tries = 0;
    var went = writeInTurn(wanted.Length, at =>
    {
        tries++;
        var before = held[at];
        held[at] = wanted[at];
        if (rule(held)) return null;
        held[at] = before;
        return "length " + wanted[0] + " groove " + wanted[1] + " at " + at;
    });
    Console.WriteLine("RUN|" + name + "|" + string.Join(",", went.Item1) + "|" + string.Join(",", went.Item2) + "|"
        + tries + "|" + string.Join(",", held) + "|" + went.Item3);
};
run("in order", twice, new[] { 200.0, 50, 1 }, new[] { 300.0, 60, 2 });
run("the row", twice, new[] { 200.0, 50, 1 }, new[] { 80.0, 20, 2 });
run("never", twice, new[] { 200.0, 50, 1 }, new[] { 80.0, 90, 2 });
run("pair", close, new[] { 100.0, 100, 1 }, new[] { 200.0, 200, 2 });
run("nothing", twice, new[] { 200.0, 50, 1 }, new double[0]);
"""

# name: (in, still refused, writes tried, what the family holds)
WANTED = [
    ("in order", ("0,1,2", "", "3", "300,60,2"), "a trial Revit takes in order is written once each, in that order"),
    ("the row", ("1,2,0", "", "4", "80,20,2"),
     "a length refused before its groove is in goes in after it (row 5b-2249)"),
    ("never", ("1,2", "0", "4", "200,90,2"),
     "a length no groove asked for allows is the one given back as refused"),
    ("pair", ("2", "0,1", "5", "100,100,2"),
     "two sizes that refuse each other first are both given back, and the third as in"),
    ("nothing", ("", "", "0", "200,50,1"), "no values, nothing written"),
]


def main():
    print("FLEX_FAMILY: the order a trial's values go in (rows 5b-2249 and 5b-2250)")
    text = REGION.read(CS)
    code = re.sub(r"//[^\n]*", "", text)

    loop = code[code.find("foreach (var trial in planned)"):]
    back, tried = loop.find("apply(null);"), loop.find("apply(trial);")
    check(0 < back < tried and "if (number > 1)" in loop[:back],
          "2. every trial after the first is begun by putting the family's own values back (row 5b-2250)")

    # Version 8 marks other text in this card too (issue #2216).
    blocks = [b for b in REGION.marked(text) if "writeInTurn = " in b]
    check(len(blocks) == 1, "1. the order is marked RUN WITHOUT REVIT")
    check("writeInTurn(entries.Count" in code, "1. ... and the trial's values are written through it")
    if not REGION.failures:
        out, why = REGION.run("\n".join(["using System;", "using System.Collections.Generic;", "using System.Linq;"]
                                        + blocks + [PROGRAM]))
        if out is None:
            print("NOT RUN - %s. NOT RUN is not a pass (tests/README.md)." % why)
            return 3
        answers = {}
        for line in out:
            parts = line.split("|")
            if parts[0] == "RUN":
                answers[parts[1]] = tuple(parts[2:6])
        if not answers:
            check(False, "1. the marked text compiles and runs on its own")
            print("\n".join(out))
        else:
            for name, want, what in WANTED:
                got = answers.get(name)
                check(got == want, "1. %s%s" % (what, "" if got == want else " - got %r" % (got,)))
    print()
    print("%d passed, %d failed" % (REGION.passes[0], len(REGION.failures)))
    return 1 if REGION.failures else 0


if __name__ == "__main__":
    sys.exit(main())
