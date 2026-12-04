# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
FLEX_FAMILY tries a Duct Size or Pipe Size parameter as a length.

    python tests/test_flex_duct_size.py

WHY. FRAGMENT-ISSUES row 5b-2160 (issue #1746): ADD_FAMILY_CONNECTOR sizes a
duct connector by Duct Size parameters and a pipe connector by Pipe Size ones,
and its answer sends the modeller to FLEX_FAMILY to check the connector
follows through a resize. FLEX_FAMILY version 3 knew five kinds - length,
angle, number, integer, yes/no - and refused `Supply_Air_Width=200` (a Duct
Size parameter) before any trial, with words about digits. Version 4 reads
both as lengths, and names the kind of any parameter it does not try.

WHAT IT CHECKS, AS TEXT (comments removed first, so a rule described in words
does not count)
  1. Revit 2020 and 2021's names - ParameterType HVACDuctSize and PipeSize -
     map to "length" in kindsOld.
  2. From 2022, SpecTypeId DuctSize and PipeSize are in kindsNew as "length",
     named by reflection as the other kinds are.
  3. A refusal for a kind not tried names that kind and says the card does not
     try it; the words about digits are kept for a kind it does try.
  4. The card is version 4 or later, DRAFT or PROVEN on a proof of version 4
     (dated 2026-12-04 or later), and cites row 5b-2160.

WHAT IT CANNOT DO
Run the fragment. Whether a duct connector follows its Duct Size parameter
through a flex needs Revit - NEEDS-CHECKING Group QP, QP9 and QP10, run
2026-12-04 on Revit 2020 and 2024. A green run here means the rule is written.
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

    old = re.search(r"var kindsOld\s*=.*?\n\};", code, re.S)
    old = old.group(0) if old else ""
    check('{ "HVACDuctSize", "length" }' in old,
          "1. kindsOld reads Revit 2020's HVACDuctSize as a length")
    check('{ "PipeSize", "length" }' in old,
          "1. ... and PipeSize as a length")

    new = re.search(r"var kindsNew\s*=.*?\n\};", code, re.S)
    new = new.group(0) if new else ""
    check(re.search(r'"length",\s*specNamed\("SpecTypeId",\s*"DuctSize"\)', new) is not None,
          "2. kindsNew reads SpecTypeId.DuctSize as a length")
    check(re.search(r'"length",\s*specNamed\("SpecTypeId",\s*"PipeSize"\)', new) is not None,
          "2. ... and SpecTypeId.PipeSize as a length")

    check("is not a kind of parameter this card tries" in code,
          "3. a kind not tried is refused naming it")
    check("length is millimetres, digits only" in code,
          "3. ... and the words about digits stay for a kind it does try")

    with open(os.path.join(FLEX, "fragment.yaml"), encoding="utf-8") as handle:
        card = handle.read()
    version = re.search(r"^version:\s*(\d+)", card, re.M)
    check(version is not None and int(version.group(1)) >= 4,
          "4. the card is version 4 or later")
    # DRAFT until QP9 and QP10 were run; PROVEN since, on a proof dated the
    # day of that run or later - never on version 3's.
    status = re.search(r"^heron-status:\s*(\w+)", card, re.M)
    proved = re.search(r"^proof:\s*\n\s+date:\s*'?(\d{4}-\d{2}-\d{2})", card, re.M)
    check(status is not None and (status.group(1) == "DRAFT"
          or (status.group(1) == "PROVEN" and proved is not None
              and proved.group(1) >= "2026-12-04")),
          "4. ... DRAFT, or PROVEN on a proof of version 4 (2026-12-04 or later)")
    check("5b-2160" in card, "4. ... and cites row 5b-2160")

    if failures:
        print("\n%d check(s) failed, %d passed" % (len(failures), passes[0]))
        return 1
    print("\nPASS: %d checks - a Duct Size or Pipe Size parameter is flexed as a "
          "length" % passes[0])
    return 0


if __name__ == "__main__":
    sys.exit(main())
