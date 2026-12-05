#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
SET_FAMILY_CONNECTOR_ROLES looks a connector's Loss Coefficient up by its
domain - row 5b-2157, issue #1743. Runs without Revit.

    python tests/test_connector_loss_coefficient.py

WHAT WENT WRONG. On Revit 2020 (Group IR, IR11, 2026-12-03) "lossCoefficient=0.5"
on a Domestic Cold Water pipe connector was refused "has no Loss Coefficient in
this Revit" - and so was "lossMethod=Coefficient; lossCoefficient=0.5" in ONE
call, before the loss method was written. Version 8 asked every connector for
the one built-in parameter RBS_LOSS_COEFFICIENT, in four places, and refused up
front whatever lossMethod came with it. Version 6 had already fixed the same
shape for Pressure Drop (row 5b-2111, pressureOf).

WHAT THIS CHECKS, in the card's C# with comments and strings blanked:
  * one lookup, coefficientOf, that asks a PIPE connector for its own
    "K Coefficient" (RBS_PIPE_FITTING_LOSS_KFACTOR_PARAM) before
    RBS_LOSS_COEFFICIENT, and no other place asks a connector for
    RBS_LOSS_COEFFICIENT itself;
  * the check before anything changes refuses a missing coefficient only
    when no lossMethod comes in the same call;
  * the write looks it up AFTER the loss method is written and Revit
    regenerates, and the read-back uses the same lookup;
  * the card is not PROVEN on a proof its C# moved past (D-30, D-117).

WHAT THIS DOES NOT PROVE: which parameter a family pipe connector's Properties
show as its coefficient, or that Revit makes it writable at Loss Method
Coefficient. That is NEEDS-CHECKING Group IR, IR19, on a real Revit 2020.
"""

import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))

CARD = os.path.join(ROOT, "brain", "fragments", "set-family-connector-roles")

FAILURES = []


def check(condition, what):
    print("  %s  %s" % ("ok  " if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def read(path):
    """The file's text, or "" when it is not there."""
    try:
        return io.open(path, encoding="utf-8").read()
    except (IOError, OSError):
        return ""


def code(text):
    """C# with its comments and string literals blanked."""
    text = re.sub(r"/\*.*?\*/", " ", text, flags=re.S)
    text = re.sub(r'@"(?:[^"]|"")*"', '""', text)
    text = re.sub(r'"(?:\\.|[^"\\\n])*"', '""', text)
    return re.sub(r"//[^\n]*", "", text)


def block(text, start):
    """The text from `start` to the end of the braces that open after it, or ""."""
    begin = text.find(start)
    if begin < 0:
        return ""
    brace = text.find("{", begin)
    if brace < 0:
        return ""
    depth = 0
    for i in range(brace, len(text)):
        if text[i] == "{":
            depth += 1
        elif text[i] == "}":
            depth -= 1
            if depth == 0:
                return text[begin:i + 1]
    return ""


def main():
    print("SET_FAMILY_CONNECTOR_ROLES - a connector's Loss Coefficient, by domain (row 5b-2157)")
    source = code(read(os.path.join(CARD, "impl", "any", "fragment.cs")))
    check(bool(source), "the card's C# is there")

    lookup = block(source, "Func<ConnectorElement, Parameter> coefficientOf")
    check(bool(lookup), "one lookup, coefficientOf, finds a connector's Loss Coefficient")
    pipe = lookup.find("BuiltInParameter.RBS_PIPE_FITTING_LOSS_KFACTOR_PARAM")
    shared = lookup.find("BuiltInParameter.RBS_LOSS_COEFFICIENT")
    check(pipe >= 0 and shared >= 0 and pipe < shared,
          "a pipe connector is asked for its own K Coefficient before RBS_LOSS_COEFFICIENT")
    check("Domain.DomainPiping" in lookup and "Domain.DomainHvac" in lookup,
          "the lookup goes by the connector's domain")

    outside = source.replace(lookup, "") if lookup else source
    check("get_Parameter(BuiltInParameter.RBS_LOSS_COEFFICIENT)" not in outside,
          "no place outside the lookup asks a connector for RBS_LOSS_COEFFICIENT itself")
    uses = len(re.findall(r"\bcoefficientOf\(c\)", source))
    check(uses >= 4, "the report, the check, the write and the read-back all use the lookup "
          "(%d use(s))" % uses)

    refusal = re.search(r"wantCoefficient\.HasValue\s*&&\s*wantLossMethod\s*==\s*null\s*&&\s*"
                        r"coefficientOf\(c\)\s*==\s*null", source)
    check(refusal is not None,
          "the check before anything changes refuses a missing coefficient only with no "
          "lossMethod in the same call")

    method_written = source.find("setEnum(c, \"\", lossMethodOf(c), wantLossMethod)")
    regenerate = source.find("doc.Regenerate()", method_written if method_written >= 0 else 0)
    # The first lookup after the regeneration must be the write's - none in between.
    written = re.compile(r"var\s+coefficient\s*=\s*coefficientOf\(c\)").search(
        source, regenerate if regenerate >= 0 else len(source))
    check(method_written >= 0 and regenerate > method_written and written is not None
          and "coefficientOf(c)" not in source[method_written:written.start()],
          "the write looks the coefficient up after the loss method is written and Revit "
          "regenerates")

    readback = re.search(r"wantCoefficient\.HasValue\s*&&\s*\(\s*coefficientOf\(c\)\s*==\s*null", source)
    check(readback is not None, "the read-back uses the same lookup and fails on none")

    try:
        import yaml
        card = yaml.safe_load(read(os.path.join(CARD, "fragment.yaml"))) or {}
        import heron_fragment as hf
        current = not hf.load(CARD).proof_is_stale()   # with the contract when the proof covers it (row 5b-1153)
    except Exception:                                   # noqa: BLE001 - reported as a failure
        card, current = {}, False
    check(card.get("version", 0) >= 9, "the card is version 9 or later")
    check(card.get("heron-status") == "DRAFT" or (card.get("heron-status") == "PROVEN" and current),
          "DRAFT until run in Revit, or PROVEN on a proof of this code - never PROVEN on a "
          "proof the C# moved past (D-117)")

    print()
    if FAILURES:
        print("FAILED - %d check(s)" % len(FAILURES))
        for failure in FAILURES:
            print("  - %s" % failure)
        return 1
    print("PASSED - a connector's Loss Coefficient is looked up by its domain, in one place, "
          "and after the loss method asked with it.")
    return 0


if __name__ == "__main__":
    try:
        import yaml  # noqa: F401
    except ImportError:
        print("NOT RUN - this needs PyYAML (pip install --user pyyaml).")
        sys.exit(3)
    sys.exit(main())
