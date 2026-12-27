#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
FLEX_FAMILY says it when a solid is gone at one of the sizes it tries.

    python tests/test_flex_lost_solid.py

Exits 0 on a pass, 1 on a failure, 3 when it could not run (no .NET SDK) -
3 is NOT a pass (tests/README.md).

WHY THIS EXISTS
---------------
FRAGMENT-ISSUES row 5b-2462. Revit 2024, 2026-12-27: an extrusion whose start and
end are two parameters was tried at 200 and 200, a size that can never work. The
trial read "across 54 solid(s)" where the others read 55, all sizes held, and the
summary said that the solids moved with their planes.

HOW IT RUNS WITHOUT REVIT
-------------------------
What is gone and what is new touches no Revit type and is marked "RUN WITHOUT
REVIT". The marked text is compiled as it is and given make-believe solids. That
every trial and every type goes through it, and what is made of its answer, is
read as text.

WHAT IT CANNOT SAY: what Revit gives for a flat solid, a hidden one or an array.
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

# Each case: the solids before, the solids after ("id state"), the arrays' copies.
PROGRAM = """
Func<string, Dictionary<string, string[]>> set = said => said.Split(',').Select(s => s.Trim()).Where(s => s.Length > 0)
    .ToDictionary(s => s.Split(' ')[0], s => new[] { "Extrusion id " + s.Split(' ')[0], s.Split(' ')[1] });
Action<string, string, string, string, string> run = (name, was, now, arrayedWas, arrayedNow) =>
    Console.WriteLine("RUN|" + name + "|" + solidsChanged(set(was), set(now),
        new HashSet<string>(arrayedWas.Split(',')), new HashSet<string>(arrayedNow.Split(','))));
run("same", "1 body, 2 body", "1 body, 2 body", "", "");
run("flat", "1 body, 2 body", "1 body, 2 none", "", "");
run("deleted", "1 body, 2 body", "1 body", "", "");
run("two", "1 body, 2 body, 3 body", "1 body, 2 none, 3 none", "", "");
run("hidden", "1 body, 2 body, 3 hidden", "1 body, 2 hidden, 3 body", "", "");
run("new", "1 body, 2 none", "1 body, 2 body", "", "");
run("made", "1 body", "1 body, 9 body", "", "");
run("flat before", "1 body, 2 none", "1 body, 2 none", "", "");
run("array", "1 body, 2 body, 3 body", "1 body, 7 body", "2,3", "7");
run("array flat", "1 body, 2 body", "1 body, 2 none", "2", "2");
run("both", "1 body, 2 none", "1 none, 2 body", "", "");
run("many", string.Join(",", Enumerable.Range(1, 12).Select(i => i + " body")),
    string.Join(",", Enumerable.Range(1, 12).Select(i => i + " none")), "", "");
"""

NEW = " that had no body in the family as it was"
WANTED = [
    ("same", "", "the same solids say nothing"),
    ("flat", "1 solid DISAPPEARS (Extrusion id 2)", "one left with no body is named"),
    ("deleted", "1 solid DISAPPEARS (Extrusion id 2)", "and so is one that is not there at all"),
    ("two", "2 solids DISAPPEAR (Extrusion id 2, Extrusion id 3)", "two are both named"),
    ("hidden", "", "one whose Visible goes off, or on, is neither gone nor new"),
    ("new", "1 solid APPEARS (Extrusion id 2)" + NEW, "one that had no body and has one now is named"),
    ("made", "1 solid APPEARS (Extrusion id 9)" + NEW, "and so is one that was not there"),
    ("flat before", "", "one that had no body to begin with is no news"),
    ("array", "", "the copies of an array that come and go with its count are no fault"),
    ("array flat", "1 solid DISAPPEARS (Extrusion id 2)", "a copy that stays with no body is"),
    ("both", "1 solid DISAPPEARS (Extrusion id 1), 1 solid APPEARS (Extrusion id 2)" + NEW, "gone and new are both said"),
    ("many", "12 solids DISAPPEAR (" + ", ".join("Extrusion id %d" % i for i in range(1, 11)) + " and 2 more)",
     "ten are named, and how many more"),
]


def main():
    print("FLEX_FAMILY: a solid that is gone at one of the sizes (row 5b-2462)")
    text = REGION.read(CS)
    code = re.sub(r"//[^\n]*", "", text)

    types = code[code.find("foreach (var type in throughTypes)"):code.find("foreach (var trial in planned)")]
    trials = code[code.find("foreach (var trial in planned)"):code.find("var end = measure();")]
    for name, loop, first in (("type", types, '"In " + typeSaid(type) + ": " + (changed.Length > 0 ? changed'),
                              ("trial", trials, '+ over + ": " + (changed.Length > 0 ? changed')):
        check("solidsChanged(startSolids, solidsNow(), start.Item7, now.Item7)" in loop,
              "1. every %s's solids are held against the family as it was" % name)
        check(first in loop, "1. ... what changed is the first thing its line says")
        check(0 < loop.find("misses.Insert(0, NotItsSolids); doNotWork.Add(") < loop.find("if (misses.Count > 0) every = false;"),
              "1. ... and it counts as one that does not hold")
    check(0 < code.find("var startSolids = solidsNow();") < code.find("foreach (var type in throughTypes)"),
          "1. the family as it was is read before the first size")
    check(0 < code.find("findings.Add(doNotWork.Count") < code.find('findings.Add((throughTypes.Count > 0 ? "Read the family'),
          "2. the summary begins with the sizes that do not work")

    read = code[code.find("solidsNow = () =>"):code.find("solidsChanged =")]
    check(0 < read.find('state = "hidden"') < read.find("form.get_BoundingBox(null) == null") < read.find("shownBodies("),
          "3. a solid whose Visible is off is not asked for its body")

    blocks = [b for b in REGION.marked(text) if "solidsChanged =" in b]
    check(len(blocks) == 1, "4. what is gone and what is new is marked RUN WITHOUT REVIT")
    if len(blocks) == 1:
        out, why = REGION.run("\n".join(["using System;", "using System.Collections.Generic;", "using System.Linq;"]
                                        + blocks + [PROGRAM]))
        if out is None:
            if REGION.failures:
                print("%d FAILED, and the rest NOT RUN - %s." % (len(REGION.failures), why))
                return 1
            print("NOT RUN - %s. NOT RUN is not a pass (tests/README.md)." % why)
            return 3
        answers = dict(line.split("|")[1:3] for line in out if line.startswith("RUN|"))
        if not answers:
            print("\n".join(out))
        for name, want, what in WANTED:
            got = answers.get(name)
            check(got == want, "4. %s%s" % (what, "" if got == want else " - got %r" % (got,)))

    if REGION.failures:
        print("\n%d FAILED" % len(REGION.failures))
        return 1
    print("\nAll passed.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
