#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
REPORT_FAMILY_CONNECTORS prints a family connector's Pressure Drop and Loss
Coefficient - row 5b-2178, issue #1826. Runs without Revit.

    python tests/test_family_connector_pressure_drop.py

WHAT WAS MISSING. In the Family Editor no read printed a connector's Pressure
Drop or Loss Coefficient: REPORT_FAMILY_CONNECTORS version 2 printed its Loss
Method only, and REPORT_CONNECTOR_LOADS reads the two values only through a
placed element's connectors. A modeller asking "what pressure drop is set on
the connectors in this family" was sent to SET_FAMILY_CONNECTOR_ROLES, a write.

WHAT THIS CHECKS, in the card's C# with // and /* */ comments removed:
  * the report has its own pressureOf and coefficientOf, and each is the same
    lookup SET_FAMILY_CONNECTOR_ROLES reads back with, word for word - so the
    read and the write never read one connector two ways;
  * each connector's row prints "loss coefficient" and "pressure drop" in
    pascals, by the write's factor, right after its loss method;
  * the card is DRAFT at version 3, since a PROVEN card's C# moved (D-30), and
    declares the family question.

WHAT THIS DOES NOT PROVE: which parameter a family connector carries on a
given release, or what Revit prints. That is NEEDS-CHECKING Group SP, on a
real Revit.
"""

import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

def proven_on_current_proof(slug):
    """PROVEN on a proof that still matches the card - read by Heron's own
    `proof_is_stale()`, which knows a proof signed from 2026-12-03 covers the
    contract as well as impl/ (row 5b-1153). A plain `fingerprint()` hashes
    impl/ alone and read every such proof stale."""
    try:
        sys.path.insert(0, os.path.join(ROOT, "brain"))
        import heron_fragment as _hf
        frag = _hf.load(os.path.join(ROOT, "brain", "fragments", slug))
        return frag.status == "PROVEN" and not frag.proof_is_stale()
    except Exception:                                   # noqa: BLE001 - reads as not proven
        return False

FRAGMENTS = os.path.join(ROOT, "brain", "fragments")

FAILURES = []


def check(condition, what):
    print("  %s  %s" % ("ok  " if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def read(*parts):
    """The file's text, or "" when it is not there."""
    try:
        with io.open(os.path.join(FRAGMENTS, *parts), encoding="utf-8") as handle:
            return handle.read()
    except (IOError, OSError):
        return ""


def code(text):
    """C# with // and /* */ comments removed - strings kept - and spaces squashed."""
    out, i, n = [], 0, len(text)
    while i < n:
        c = text[i]
        if c == '"':
            j = i + 1
            while j < n and text[j] != '"':
                j += 2 if text[j] == "\\" else 1
            out.append(text[i:j + 1])
            i = j + 1
        elif text.startswith("//", i):
            while i < n and text[i] != "\n":
                i += 1
        elif text.startswith("/*", i):
            end = text.find("*/", i + 2)
            i = n if end < 0 else end + 2
        else:
            out.append(c)
            i += 1
    return re.sub(r"\s+", " ", "".join(out))


def lookup(source, name):
    """The body of `Func<ConnectorElement, Parameter> name = c => { ... };`, or ""."""
    start = source.find("Func<ConnectorElement, Parameter> %s = c =>" % name)
    if start < 0:
        return ""
    depth, i = 0, source.find("{", start)
    if i < 0:
        return ""
    for j in range(i, len(source)):
        if source[j] == "{":
            depth += 1
        elif source[j] == "}":
            depth -= 1
            if depth == 0:
                return source[start:j + 1]
    return ""


def main():
    report = code(read("report-family-connectors", "impl", "any", "fragment.cs"))
    write = code(read("set-family-connector-roles", "impl", "any", "fragment.cs"))
    check(bool(report) and bool(write), "both cards' C# is there")

    print("1. The same lookups as the write")
    for name in ("pressureOf", "coefficientOf"):
        mine, theirs = lookup(report, name), lookup(write, name)
        check(bool(mine), "REPORT_FAMILY_CONNECTORS has %s" % name)
        check(bool(mine) and mine == theirs, "%s is SET_FAMILY_CONNECTOR_ROLES' own, word for word" % name)
    check("var pascal = 0.3048;" in report and "var pascal = 0.3048;" in write,
          "a pressure is read in pascals by the write's factor")

    print("2. Each connector's row prints both")
    check('", loss coefficient " + Math.Round(coefficient.AsDouble(), 6).ToString(invariant)' in report,
          "the row prints the loss coefficient")
    check('", pressure drop " + Math.Round(pressure.AsDouble() / pascal, 3).ToString(invariant) + " Pa"' in report,
          "the row prints the pressure drop in Pa")
    method = report.find('text += ", loss method " + spaced(loss);')
    words = report.find("text += lossWords(c);")
    check(method >= 0 and words > method and words - method < 80,
          "both follow the loss method in the row")
    check("fm.GetAssociatedFamilyParameter(own)" in lookup_free(report),
          "the family parameter driving each is named")

    print("3. The card")
    card = read("report-family-connectors", "fragment.yaml")
    status = re.search(r"^heron-status:\s*(\S+)", card, re.M)
    version = re.search(r"^version:\s*(\d+)", card, re.M)
    check(status is not None and (status.group(1) == "DRAFT" or proven_on_current_proof("report-family-connectors")),
          "the card is DRAFT, its C# having moved past its proof - or PROVEN again on a proof of this code")
    check(version is not None and int(version.group(1)) >= 3, "the card is version 3 or later")
    check(re.search(r"^  - what pressure drop is set on the connectors in this family$", card, re.M) is not None,
          "the card declares the family question")

    print()
    if FAILURES:
        print("FAILED - %d check(s)" % len(FAILURES))
        return 1
    print("All checks passed. None of them ran the card in Revit (NEEDS-CHECKING Group SP).")
    return 0


def lookup_free(source):
    """The report outside its two lookups - where the driving parameter is read for a value found."""
    for name in ("pressureOf", "coefficientOf"):
        source = source.replace(lookup(source, name), "")
    return source


if __name__ == "__main__":
    sys.exit(main())
