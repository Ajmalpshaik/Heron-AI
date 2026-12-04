# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A pipe's proposed hole and its sleeve check start from the same size.

    python tests/test_pipe_outside_diameter.py

WHY. FRAGMENT-ISSUES row 5b-2055 (issue #1452): PROPOSE_MEP_OPENINGS sized a
pipe's hole from `MEPCurve.Diameter` alone, while CHECK_SLEEVE_SIZE reads the
pipe's Outside Diameter first. Where `Diameter` is the nominal size, a hole
proposed for a steel pipe read UNDERSIZED in the sleeve check by the
difference. Version 4 of the proposal reads the pipe's Outside Diameter first,
by its built-in parameter, and falls back to `Diameter` only where there is
none - the sleeve check's order.

WHAT IT CHECKS, AS TEXT (comments removed first, so a rule described in words
does not count)
  1. The proposal reads RBS_PIPE_OUTER_DIAMETER, by the built-in, never by name.
  2. `.Diameter` is read in ONE place - the helper that tries the outside
     diameter - so neither the host loop nor the link loop can size a pipe
     from Diameter alone again.
  3. That helper is used in both loops.
  4. The sleeve check still tries the pipe's outside diameter before its
     Diameter - by built-in parameters since its version 4 (row 5b-2162),
     never by the English names, which a Revit in another language lacks.
  5. The proposal's card is version 4 or later and DRAFT, and cites the row.

WHAT IT CANNOT DO
Run either fragment. Which size `MEPCurve.Diameter` returns for a pipe, and
whether the two cards now agree on a real steel pipe, needs Revit -
NEEDS-CHECKING Group QY. A green run here means the rule is written.
"""

import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PROPOSE = os.path.join(ROOT, "brain", "fragments", "propose-mep-openings")
SLEEVE = os.path.join(ROOT, "brain", "fragments", "check-sleeve-size")

failures = []
passes = [0]


def check(ok, what):
    if ok:
        passes[0] += 1
        print("  ok   " + what)
    else:
        failures.append(what)
        print("  FAIL " + what)


def code_of(path):
    with open(path, encoding="utf-8") as handle:
        text = handle.read()
    text = re.sub(r"/\*.*?\*/", "", text, flags=re.S)
    return re.sub(r"//[^\n]*", "", text)


def main():
    propose = code_of(os.path.join(PROPOSE, "impl", "any", "fragment.cs"))
    sleeve = code_of(os.path.join(SLEEVE, "impl", "any", "fragment.cs"))

    check("BuiltInParameter.RBS_PIPE_OUTER_DIAMETER" in propose,
          "1. the proposal reads the pipe's Outside Diameter by its built-in parameter")
    check('LookupParameter("Outside Diameter")' not in propose,
          "1. ... and never by name")

    reads = re.findall(r"\.Diameter\b", propose)
    check(len(reads) == 1,
          "2. `.Diameter` is read in one place only (found %d)" % len(reads))
    helper = re.search(r"roundSizeOf\s*=\s*c\s*=>\s*\{(.*?)\n\};", propose, re.S)
    check(helper is not None and ".Diameter" in helper.group(1)
          and "RBS_PIPE_OUTER_DIAMETER" in helper.group(1),
          "2. ... inside roundSizeOf, beside the outside-diameter read")

    uses = re.findall(r"roundSizeOf\(curve\)", propose)
    check(len(uses) == 2,
          "3. roundSizeOf sizes the host loop and the link loop (found %d)" % len(uses))

    # Until 2026-12-04 the sleeve check asked by name - "Outside Diameter",
    # then "Diameter" - and this looked for that list. Version 4 (row 5b-2162)
    # reads the same order by built-in parameters.
    outside = sleeve.find("BuiltInParameter.RBS_PIPE_OUTER_DIAMETER")
    diameter = sleeve.find(".Diameter")
    check(outside >= 0 and diameter > outside,
          "4. the sleeve check tries the pipe's outside diameter, by its built-in, "
          "before Diameter")
    check('"Outside Diameter"' not in sleeve,
          "4. ... and never by the name")

    with open(os.path.join(PROPOSE, "fragment.yaml"), encoding="utf-8") as handle:
        card = handle.read()
    version = re.search(r"^version:\s*(\d+)", card, re.M)
    check(version is not None and int(version.group(1)) >= 4,
          "5. the proposal's card is version 4 or later")
    check(re.search(r"^heron-status:\s*DRAFT", card, re.M) is not None,
          "5. ... DRAFT, its C# having moved since its proof")
    check("5b-2055" in card, "5. ... and cites row 5b-2055")

    if failures:
        print("\n%d check(s) failed, %d passed" % (len(failures), passes[0]))
        return 1
    print("\nPASS: %d checks - a pipe's hole is proposed at the size its sleeve is checked "
          "against" % passes[0])
    return 0


if __name__ == "__main__":
    sys.exit(main())
