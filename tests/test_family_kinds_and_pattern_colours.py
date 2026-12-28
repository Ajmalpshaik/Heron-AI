#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Two words a modeller typed on a real fan-coil family build (Revit 2024,
2026-12-03) that Heron turned down. Runs without Revit: it reads the two
cards' C# maps, as Revit would be handed them.

    python tests/test_family_kinds_and_pattern_colours.py

ROW 5b-2287 - ADD_FAMILY_PARAMETERS version 5 takes the ELECTRICAL kinds:
Apparent Power, Electrical Power, Voltage, Current and Number of Poles, each
under Revit 2020's ParameterType name and 2022's SpecTypeId (Number of Poles
under SpecTypeId.Int) - read off RevitAPI.dll 2020 and 2024 on 2026-12-18.
Bare "power" and "wattage" stay refused: Revit has an HVAC Power and a
Wattage kind of their own, and reading either as Electrical Power would add
the wrong parameter without a word.

ROW 5b-2288 - SET_MATERIAL_PROPERTIES version 5 takes "<Surface|Cut>
<Foreground|Background> Pattern Colour" and "Color" - the whole name, Revit's
own API property's - as the four colour fields it already set.

WHAT THIS DOES NOT PROVE: that Revit adds the parameter or sets the colour.
That is NEEDS-CHECKING Group TC, on a real Revit 2020 and 2024.
"""

import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FRAGMENTS = os.path.join(ROOT, "brain", "fragments")

FAILURES = []


def check(condition, what):
    print("  %s  %s" % ("ok  " if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def read(path):
    try:
        return io.open(path, encoding="utf-8").read()
    except (IOError, OSError):
        return ""


def squash(text):
    """The cards' own squash: lower case, letters and digits only."""
    return "".join(c for c in text.lower() if c.isalnum())


def kinds_section():
    print("Row 5b-2287 - ADD_FAMILY_PARAMETERS adds the electrical kinds")
    source = read(os.path.join(FRAGMENTS, "add-family-parameters", "impl", "any", "fragment.cs"))
    start = source.find("var kinds = new Dictionary<string, string[]>")
    block = source[start:source.find("};", start)] if start >= 0 else ""
    check(block != "", "the card's kind map is found at all")
    rows = dict((key, (old, owner, name)) for key, old, owner, name in re.findall(
        r'\{\s*"(\w+)",\s*new\[\]\s*\{\s*"(\w+)",\s*"([\w+]+)",\s*"(\w+)"\s*\}\s*\}', block))

    # Each kind as a modeller types it -> (2020 enum, 2022 owner, 2022 property).
    wanted = {
        "Apparent Power": ("ElectricalApparentPower", "SpecTypeId", "ApparentPower"),
        "apparent load": ("ElectricalApparentPower", "SpecTypeId", "ApparentPower"),
        "ApparentPower": ("ElectricalApparentPower", "SpecTypeId", "ApparentPower"),
        "VA": ("ElectricalApparentPower", "SpecTypeId", "ApparentPower"),
        "Electrical Power": ("ElectricalPower", "SpecTypeId", "ElectricalPower"),
        "Voltage": ("ElectricalPotential", "SpecTypeId", "ElectricalPotential"),
        "Electrical Potential": ("ElectricalPotential", "SpecTypeId", "ElectricalPotential"),
        "Current": ("ElectricalCurrent", "SpecTypeId", "Current"),
        "amps": ("ElectricalCurrent", "SpecTypeId", "Current"),
        "Number of Poles": ("NumberOfPoles", "SpecTypeId+Int", "NumberOfPoles"),
        "poles": ("NumberOfPoles", "SpecTypeId+Int", "NumberOfPoles"),
        # Row 5b-3160: the kinds Revit's own fittings size themselves by.
        "Pipe Size": ("PipeSize", "SpecTypeId", "PipeSize"),
        "duct size": ("HVACDuctSize", "SpecTypeId", "DuctSize"),
    }
    for typed, names in sorted(wanted.items()):
        check(rows.get(squash(typed)) == names,
              "%r is a kind, named %s on 2020 and %s.%s from 2022" % ((typed,) + names))
    for typed in ("power", "wattage", "watts"):
        check(squash(typed) not in rows,
              "%r is NOT a kind - Revit's HVAC Power and Wattage are other kinds" % typed)
    check(rows.get("airflow") == ("HVACAirflow", "SpecTypeId", "AirFlow"),
          "and Air Flow, the row the new ones follow, is unchanged")

    refusal_at = source.find("is not a kind this adds")
    refusal = source[refusal_at:source.find(";", refusal_at)] if refusal_at >= 0 else ""
    for word in ("Pipe Size", "Duct Size", "Apparent Power", "Electrical Power", "Voltage", "Current", "Number of Poles"):
        check(word in refusal, "the refusal names %s among the kinds it takes" % word)

    card = read(os.path.join(FRAGMENTS, "add-family-parameters", "fragment.yaml"))
    check(re.search(r"^version: 6$", card, re.M) is not None,
          "the card is version 6 - its C# moved, so its old proof went (D-30)")
    check(re.search(r"^heron-status: (DRAFT|PROVEN)$", card, re.M) is not None,
          "and it is DRAFT, or PROVEN again on a new proof (Group TC, PR #2056) -"
          " a stale proof is check-signatures' to catch, not this test's")


def colours_section():
    print()
    print("Row 5b-2288 - SET_MATERIAL_PROPERTIES takes each pattern colour's whole name")
    source = read(os.path.join(FRAGMENTS, "set-material-properties", "impl", "any", "fragment.cs"))
    start = source.find("var fieldOf = new Dictionary<string, string>")
    block = source[start:source.find("};", start)] if start >= 0 else ""
    check(block != "", "the card's field map is found at all")
    fields = dict(re.findall(r'\{\s*"(\w+)",\s*"([^"]+)"\s*\}', block))
    for face in ("Surface", "Cut"):
        for layer in ("Foreground", "Background"):
            for spelling in ("Colour", "Color"):
                typed = "%s %s Pattern %s" % (face, layer, spelling)
                check(fields.get(squash(typed)) == "%s %s Colour" % (face, layer),
                      "%r sets %s %s Colour" % (typed, face, layer))
    check(fields.get("surfaceforegroundcolor") == "Surface Foreground Colour"
          and fields.get("surfacepatterncolor") == "Surface Foreground Colour",
          "and the names it already took still do")
    card = read(os.path.join(FRAGMENTS, "set-material-properties", "fragment.yaml"))
    check(re.search(r"^version: 5$", card, re.M) is not None,
          "the card is version 5 - its C# moved, so its old proof went (D-30)")
    check(re.search(r"^heron-status: (DRAFT|PROVEN)$", card, re.M) is not None,
          "and it is DRAFT, or PROVEN again on a new proof (Group TC, PR #2056) -"
          " a stale proof is check-signatures' to catch, not this test's")


def main():
    kinds_section()
    colours_section()
    print()
    if FAILURES:
        print("FAILED - %d check(s)" % len(FAILURES))
        for failure in FAILURES:
            print("  - %s" % failure)
        return 1
    print("PASSED - the electrical kinds and the pattern colours' whole names are taken; "
          "bare power and wattage are not.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
