#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
What the family tools were widened with on 2026-12-27, run without Revit.

    python tests/test_family_tools_widened.py

Exits 0 on a pass, 1 on a failure, 3 when it could not run (no .NET SDK) -
3 is NOT a pass (tests/README.md).

WHY THIS EXISTS
---------------
  SET_FAMILY_FORMULA  issue #2157 - a family with 42 formulas took 42 calls and 42
                      entries in Revit's Undo list. A list of them is one call.

HOW IT RUNS WITHOUT REVIT
-------------------------
The rules touch no Revit type and are marked "RUN WITHOUT REVIT" in each card.
They are compiled as they stand there and run on made-up values. What Revit is
asked, and in what order, is read as text.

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

check = REGION.check

# A list of formulas, and the family it is for.
FORMULA_HELPERS = """
var own = new List<string> { "Width", "Height", "Neck Top", "Neck", "Size = Big", "Label", "Kit" };
Func<string, string> listed = text =>
{
    var problems = new List<string>();
    var pairs = formulaPairs(text, own, problems);
    return string.Join(" | ", pairs.Select(p => p[0] + " <- " + p[1])) + (problems.Count > 0 ? " !! " + string.Join("; ", problems) : "");
};
// Things that are taken only once others have been: `needs` says which.
Func<string, string> rounds = needs =>
{
    var asks = needs.Split(',');
    var taken = new List<string>();
    var tries = 0;
    var left = takeInRounds(asks.Length, i =>
    {
        tries++;
        if (asks[i] == "never" || (asks[i] != "" && !taken.Contains(asks[i]))) return "refused at try " + tries;
        taken.Add(i.ToString());
        return null;
    });
    return string.Join("", taken) + "/" + string.Join(";", left.OrderBy(l => l.Key).Select(l => l.Key + " " + l.Value));
};
"""

# (card, what must be in a marked region of it, helpers,
#  [(what it holds, the C# asked, what it must say)])
PARTS = [
    ("set-family-formula", ("formulaPairs", "takeInRounds"), "#2157", FORMULA_HELPERS, [
        ("two pairs, in the order given", r'listed("Neck Top = Height + 60 mm; Width = 600 mm")',
         "Neck Top <- Height + 60 mm | Width <- 600 mm"),
        ("a semicolon inside brackets parts nothing",
         r'listed("Width = size_lookup(Label; \"W\"; 1; Height); Height = 5")',
         'Width <- size_lookup(Label; "W"; 1; Height) | Height <- 5'),
        ("nor one inside a quoted text", r'listed("Label = \"a; b = c\"; Width = 5")',
         'Label <- "a; b = c" | Width <- 5'),
        ("nothing after the equals sign clears", 'listed("Width =; Height = 5")', "Width <-  | Height <- 5"),
        ("only the first equals sign parts name and formula", 'listed("Width = if(Kit = 1, 2, 3); Height = 5")',
         "Width <- if(Kit = 1, 2, 3) | Height <- 5"),
        ("the longest name of the family's own is the one read", 'listed("Neck Top = 1; Neck = 2")',
         "Neck Top <- 1 | Neck <- 2"),
        ("a name that holds an equals sign is read whole", 'listed("Size = Big = 1; Width = 2")',
         "Size = Big <- 1 | Width <- 2"),
        ("a name the family has not got is kept, to be said by name", 'listed("Wdth = 1; Height = 2")',
         "Wdth <- 1 | Height <- 2"),
        ("a name given twice is said", 'listed("Width = 1; Width = 2")',
         'Width <- 1 | Width <- 2 !! "Width" is given twice'),
        ("text that is no pair is said", 'listed("Width = 1; Height / 5")',
         'Width <- 1 !! "Height / 5" does not read as a parameter, an equals sign and its formula'),
        ("a bracket left open is said", 'listed("Width = (1 + 2; Height = 3")',
         "Width <- (1 + 2; Height = 3 !! a bracket is opened and never closed"),
        ("a quote left open is said", r'listed("Label = \"a; Height = 3")',
         'Label <- "a; Height = 3 !! a quote is opened and never closed'),
        ("a semicolon at the end adds nothing", 'listed("Width = 1; Height = 2;")', "Width <- 1 | Height <- 2"),
        ("things that need nothing are taken in order", 'rounds(",,")', "012/"),
        ("one that needs a later one is taken on the next round", 'rounds("2,0,")', "201/"),
        ("one never taken ends it, with its last refusal", 'rounds(",never,3,")',
         "032/1 refused at try 7"),
        ("two that need each other end it", 'rounds("1,0,")', "2/0 refused at try 4;1 refused at try 5"),
    ]),
]


def fragment(card):
    return REGION.read(os.path.join(REGION.ROOT, "brain", "fragments", card, "impl", "any", "fragment.cs"))


def main():
    print("The family tools as widened on 2026-12-27")
    program, asked = [], []
    for card, names, issue, helpers, rows in PARTS:
        blocks = [b for b in REGION.marked(fragment(card)) if any("> %s =" % n in b for n in names)]
        whole = "\n".join(blocks)
        missing = [n for n in names if "> %s =" % n not in whole]
        check(not missing, "%s: %s - %s marked RUN WITHOUT REVIT" % (
            issue, card, " and ".join(names) if not missing else "NO " + ", ".join(missing)))
        if missing:
            continue
        program += ["{", whole, helpers]
        for name, code, wanted in rows:
            program.append('Console.WriteLine("RUN|%d|" + (%s));' % (len(asked), code))
            asked.append((issue, name, wanted))
        program.append("}")

    code = re.sub(r"//[^\n]*", "", fragment("set-family-formula"))
    check(len(re.findall(r"\.SetFormula\(", code)) == 1 and "setFormula(target, wantedFormula);" in code,
          "#2157: a formula is set in one place, for one and for a list")
    kept = code.find("if (left.Count == 0) all.Commit();")
    check(0 < code.find("all.Start();") < kept < code.find("all.RollBack();", max(kept, 0)),
          "#2157: a list is one step, kept whole or put back whole")

    if asked:
        out, why = REGION.run("\n".join(["using System;", "using System.Collections.Generic;",
                                         "using System.Linq;"] + program) + "\n")
        if out is None:
            print("NOT RUN - %s. NOT RUN is not a pass (tests/README.md)." % why)
            return 3
        answers = dict((int(line.split("|", 2)[1]), line.split("|", 2)[2]) for line in out if line.startswith("RUN|"))
        if not answers:
            check(False, "the marked text compiles and runs on its own")
            print("\n".join(out))
        for index, (issue, name, wanted) in enumerate(asked):
            got = answers.get(index)
            check(got == wanted, "%s: %s%s" % (issue, name, "" if got == wanted else " - got %r" % (got,)))
    print()
    print("%d passed, %d failed" % (REGION.passes[0], len(REGION.failures)))
    return 1 if REGION.failures else 0


if __name__ == "__main__":
    sys.exit(main())
