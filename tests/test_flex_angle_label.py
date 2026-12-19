# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
FLEX_FAMILY says a labelled angle's mismatch in degrees, not millimetres.

    python tests/test_flex_angle_label.py

WHY. FRAGMENT-ISSUES row 5b-2257 (issue #2004): flexing a threaded elbow's
Angle, version 4 said the dimension labelled with the angle read so many "mm"
and the parameter held so many "mm" - an angle's reading and value are
radians, and both went through mm(), which takes feet, so 45 degrees printed
as about 239 mm. It also held them to a length's tolerance. Version 5 reads
the label's kind with kindOf and says an angle in degrees, held to 0.01
degrees.

WHAT IT CHECKS, AS TEXT (comments removed first, so a rule described in words
does not count)
  1. A degrees() conversion from radians, and an angle tolerance of 0.01
     degrees in radians.
  2. The labelled-dimension loop asks kindOf(label) whether it is an angle,
     and for an angle compares against the angle tolerance and says
     "degrees" - never passing the angle through mm().
  3. A length label is still said in mm against the length tolerance.
  4. The card is version 5 or later, DRAFT or PROVEN on a proof of version 5
     (dated 2026-12-15 or later), and cites row 5b-2257.

WHAT IT CANNOT DO
Run the fragment. Whether the words come back in degrees from a real jammed
angle needs Revit - NEEDS-CHECKING Group SY. A green run here means the rule
is written.
"""

import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FLEX = os.path.join(ROOT, "brain", "fragments", "flex-family")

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
    code = code_of(os.path.join(FLEX, "impl", "any", "fragment.cs"))

    check(re.search(r"degrees\s*=\s*radians\s*=>.*180\.0\s*/\s*Math\.PI", code) is not None,
          "1. degrees() turns radians into degrees")
    check(re.search(r"angleTolerance\s*=\s*0\.01\s*\*\s*Math\.PI\s*/\s*180\.0", code) is not None,
          "1. ... and the angle tolerance is 0.01 degrees")

    loop = re.search(r"foreach \(var dimension in .*?\n        \}", code, re.S)
    loop = loop.group(0) if loop else ""
    angle = re.search(r'if \(kindOf\(label\) == "angle"\)\s*\{(.*?)\}', loop, re.S)
    angle = angle.group(1) if angle else ""
    check(angle != "", "2. the labelled-dimension loop asks kindOf whether the label is an angle")
    check("angleTolerance" in angle and "degrees(reads.Value)" in angle
          and "degrees(holds.Value)" in angle and "mm(" not in angle,
          "2. ... an angle is held to the angle tolerance and said in degrees, never through mm()")
    check(re.search(r"else if \(Math\.Abs\(reads\.Value - holds\.Value\) > tolerance\)", loop) is not None
          and 'mm(reads.Value)' in loop,
          "3. a length label is still held to the length tolerance and said in mm")

    with open(os.path.join(FLEX, "fragment.yaml"), encoding="utf-8") as handle:
        card = handle.read()
    version = re.search(r"^version:\s*(\d+)", card, re.M)
    check(version is not None and int(version.group(1)) >= 5,
          "4. the card is version 5 or later")
    status = re.search(r"^heron-status:\s*(\w+)", card, re.M)
    proved = re.search(r"^proof:\s*\n\s+date:\s*'?(\d{4}-\d{2}-\d{2})", card, re.M)
    check(status is not None and (status.group(1) == "DRAFT"
          or (status.group(1) == "PROVEN" and proved is not None
              and proved.group(1) >= "2026-12-15")),
          "4. ... DRAFT, or PROVEN on a proof of version 5 (2026-12-15 or later)")
    check("5b-2257" in card, "4. ... and cites row 5b-2257")

    if failures:
        print("\n%d check(s) failed, %d passed" % (len(failures), passes[0]))
        return 1
    print("\nPASS: %d checks - a labelled angle's mismatch is said in degrees" % passes[0])
    return 0


if __name__ == "__main__":
    sys.exit(main())
