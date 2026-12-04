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
  6. Row 5b-2171 (issue #1790): the proposal's helper reads a CONDUIT's
     outside diameter too, by RBS_CONDUIT_OUTER_DIAM_PARAM, after a pipe's -
     a conduit's `Diameter` is its trade size, and the sleeve check starts a
     conduit from its outside diameter. The card is then version 5 or later.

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
    status = re.search(r"^heron-status:\s*(\w+)", card, re.M)
    proved = re.search(r"^proof:\s*\n\s+date:\s*'?(\d{4}-\d{2}-\d{2})", card, re.M)
    check(status is not None and (status.group(1) == "DRAFT"
          or (status.group(1) == "PROVEN" and proved is not None
              and proved.group(1) >= "2026-12-04")),
          "5. ... DRAFT, its C# having moved since its proof - or PROVEN on a proof "
          "of version 5 (2026-12-04 or later)")
    check("5b-2055" in card, "5. ... and cites row 5b-2055")

    body = helper.group(1) if helper is not None else ""
    pipe_at = body.find("RBS_PIPE_OUTER_DIAMETER")
    conduit_at = body.find("RBS_CONDUIT_OUTER_DIAM_PARAM")
    check(conduit_at > pipe_at >= 0,
          "6. roundSizeOf reads a conduit's outside diameter by its built-in, "
          "after a pipe's (row 5b-2171)")
    check(version is not None and int(version.group(1)) >= 5
          and "5b-2171" in card,
          "6. ... and the card is version 5 or later and cites row 5b-2171")

    if failures:
        print("\n%d check(s) failed, %d passed" % (len(failures), passes[0]))
        return 1
    print("\nPASS: %d checks - a pipe's hole is proposed at the size its sleeve is checked "
          "against" % passes[0])
    return 0


if __name__ == "__main__":
    sys.exit(main())
