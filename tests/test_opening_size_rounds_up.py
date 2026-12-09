# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A proposed opening is never printed smaller than the service plus its allowance.

    python tests/test_opening_size_rounds_up.py

WHY. FRAGMENT-ISSUES row 5b-2179 (issue #1828): PROPOSE_MEP_OPENINGS version 5
printed a hole's size with `Math.Round`, to the NEAREST millimetre. A 2-inch
conduit (outside diameter 60.3 mm) with 25 each side needs 110.3; it was
printed 110, and a sleeve cut at 110 read "UNDERSIZED by 0.3 mm" in
CHECK_SLEEVE_SIZE. A hole is cut at the size printed, so version 6 rounds
each size UP.

WHAT IT CHECKS, AS TEXT (comments removed first, so a rule described in words
does not count)
  1. The proposal has a helper `upMm` that rounds UP (`Math.Ceiling`), after
     trimming to a thousandth of a millimetre (`Math.Round(mm, 3)`), so the
     feet-to-millimetre float cannot push a whole size up by one.
  2. No hole width or height is printed by `Math.Round` - in the host loop
     (`holeWidthMm`, `holeHeightMm`) or in the link loop (the
     `(widthFt + 2.0 * insulationFt)` sum and its height twin).
  3. `upMm` prints width and height in both loops - four uses.
  4. The same arithmetic, done here in Python on the issue's numbers: 110.3
     gives 111; a 400 x 250 duct at 50 gives exactly 500 x 350, never 501.
  5. The card is version 6 or later, DRAFT (or PROVEN on a proof from
     2026-12-09 on), and cites row 5b-2179.

WHAT IT CANNOT DO
Run the fragment. Whether Revit prints 111 and the sleeve check reads "ok" is
NEEDS-CHECKING Group QY, QY20 and QY21. A green run here means the rule is
written.
"""

import math
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PROPOSE = os.path.join(ROOT, "brain", "fragments", "propose-mep-openings")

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


def up_mm(mm):
    """The C# helper's rule: trim to 0.001 mm, then round up."""
    return math.ceil(round(mm, 3))


def main():
    code = code_of(os.path.join(PROPOSE, "impl", "any", "fragment.cs"))

    helper = re.search(r"Func<double,\s*double>\s+upMm\s*=\s*mm\s*=>\s*([^;]+);", code)
    body = helper.group(1) if helper else ""
    check("Math.Ceiling" in body and re.search(r"Math\.Round\(\s*mm\s*,\s*3\s*\)", body),
          "1. upMm rounds up after trimming to 0.001 mm")

    check(not re.search(r"Math\.Round\(\s*hole(Width|Height)Mm\s*\)", code),
          "2. the host loop never prints a hole size by Math.Round")
    check(not re.search(r"Math\.Round\(\s*\(\s*(width|height)Ft\s*\+\s*2\.0\s*\*\s*insulationFt\s*\)",
                        code),
          "2. the link loop never prints a hole size by Math.Round")

    uses = re.findall(r"upMm\(\s*(holeWidthMm|holeHeightMm|\(\s*(?:width|height)Ft\b)", code)
    check(len(uses) == 4,
          "3. upMm prints width and height in the host and link loops (found %d)" % len(uses))

    per_foot = 304.8
    conduit = (60.3 / per_foot) * per_foot + 2 * 25.0
    check(up_mm(conduit) == 111,
          "4. a 60.3 mm conduit at 25 each side is printed 111 (got %s)" % up_mm(conduit))
    widths = [up_mm((w / per_foot) * per_foot + 2 * 50.0) for w in (400.0, 250.0, 300.0)]
    check(widths == [500, 350, 400],
          "4. a whole size is not pushed up: 400, 250, 300 at 50 give 500, 350, 400 (got %s)"
          % widths)

    with open(os.path.join(PROPOSE, "fragment.yaml"), encoding="utf-8") as handle:
        card = handle.read()
    version = re.search(r"^version:\s*(\d+)", card, re.M)
    check(version is not None and int(version.group(1)) >= 6,
          "5. the card is version 6 or later")
    status = re.search(r"^heron-status:\s*(\w+)", card, re.M)
    proved = re.search(r"^proof:\s*\n\s+date:\s*'?(\d{4}-\d{2}-\d{2})", card, re.M)
    check(status is not None and (status.group(1) == "DRAFT"
          or (status.group(1) == "PROVEN" and proved is not None
              and proved.group(1) >= "2026-12-09")),
          "5. ... DRAFT, its C# having moved since its proof - or PROVEN on a proof "
          "of version 6 (2026-12-09 or later)")
    check("5b-2179" in card, "5. ... and cites row 5b-2179")

    print()
    if failures:
        print("FAILED %d of %d" % (len(failures), len(failures) + passes[0]))
        return 1
    print("PASSED %d" % passes[0])
    return 0


if __name__ == "__main__":
    sys.exit(main())
