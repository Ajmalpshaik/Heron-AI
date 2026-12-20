#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
WRITE_ELEMENT_PARAMETERS version 10 writes a COLOUR parameter, and no longer
calls a whole number "not a whole number" - the card's own colour reader is
compiled and run as it stands in the fragment; the rest is read as text.

    python tests/test_write_colour_parameter.py

Exits 0 on a pass, 1 on a failure, 3 when it could not run (no .NET SDK) -
3 is NOT a pass (tests/README.md).

WHY THIS EXISTS
---------------
FRAGMENT-ISSUES row 5b-2314. Measured 2026-12-20 on Revit 2024: a filled region
type's "Foreground Pattern Color" written 10047765, and again 255, was refused
"'255' is not a whole number, and 'Foreground Pattern Color' holds a whole
number". Revit keeps a colour as a whole number, red + green x 256 + blue x
65536; SetValueString takes no number for it, and the list-choice reader's
sentence assumed the value was not a number.

HOW IT RUNS WITHOUT REVIT
-------------------------
`colourOf` and `rgbOf` touch no Revit type; the fragment marks them "RUN
WITHOUT REVIT: begin / end". This test copies that text AS IT IS into a small
console program and runs each value through it. What it cannot see: Revit -
whether Set(int) on the real "Foreground Pattern Color" is kept and reads back,
which is the owed check, NEEDS-CHECKING Group TP.

WHAT IT HOLDS
-------------
  1. "21,81,153", "RGB 21-81-153", "rgb(21, 81, 153)", "21 81 153", "#155199"
     and 10047765 are the same blue, 10047765; "255" is 255 (pure red) and
     "0,0,0" is 0; 10047765 is said back "21,81,153".
  2. "256,0,0", "-1", "16777216", "#15519", "blue", "", "21,81",
     "21.5,81,153", "-1,0,0" and "21,-81,153" are refused, each with its
     reason - a minus sign is never read as a separator.
  3. In the card: a colour is found before the numeric road and written with
     Set(int), read back after the one regeneration, said back as R,G,B; the
     "not a whole number" sentence is said only of a value that is not one.
  4. The card is DRAFT at version 10 or later - its C# moved.
"""

import os
import re
import shutil
import subprocess
import sys
import tempfile

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    sys.stderr.reconfigure(encoding="utf-8", errors="replace")

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FOLDER = os.path.join(ROOT, "brain", "fragments", "write-element-parameters")
CARD = os.path.join(FOLDER, "fragment.yaml")
CS = os.path.join(FOLDER, "impl", "any", "fragment.cs")

BEGIN = "// ---- RUN WITHOUT REVIT: begin"
END = "// ---- RUN WITHOUT REVIT: end"

BLUE = 21 + 81 * 256 + 153 * 65536   # 10047765

# (value, the number it must be, or None and the words its refusal must carry)
VALUES = [
    ("21,81,153", BLUE, ""),
    ("RGB 21-81-153", BLUE, ""),
    ("RGB 021-081-153", BLUE, ""),
    ("rgb(21, 81, 153)", BLUE, ""),
    ("21 81 153", BLUE, ""),
    ("#155199", BLUE, ""),
    ("10047765", BLUE, ""),
    ("255", 255, ""),
    ("0,0,0", 0, ""),
    ("255,255,255", 16777215, ""),
    ("256,0,0", None, "its red is 256"),
    ("0,300,0", None, "its green is 300"),
    ("-1", None, "0 to 16777215"),
    ("16777216", None, "0 to 16777215"),
    ("#15519", None, "six hex digits"),
    ("blue", None, "not three numbers"),
    ("", None, "it is empty"),
    ("21,81", None, "not three numbers"),
    ("21.5,81,153", None, "is not a whole number"),
    ("-1,0,0", None, "'-1' is below 0"),
    ("21,-81,153", None, "'-81' is below 0"),
    ("RGB -21-81-153", None, "not three numbers"),
    ("21--81-153", None, "not three numbers"),
]

passes = [0]
failures = []


def check(ok, what):
    if ok:
        passes[0] += 1
        print("  PASS  " + what)
    else:
        failures.append(what)
        print("  FAIL  " + what)


def read(path):
    with open(path, encoding="utf-8") as handle:
        return handle.read()


def marked(text):
    blocks = []
    at = 0
    while True:
        start = text.find(BEGIN, at)
        if start < 0:
            return blocks
        start = text.find("\n", start) + 1
        stop = text.find(END, start)
        if stop < 0:
            return blocks
        blocks.append(text[start:stop])
        at = stop + len(END)


def quoted(text):
    return '"' + text.replace("\\", "\\\\").replace('"', '\\"') + '"'


def program(blocks):
    lines = ["using System;", "using System.Collections.Generic;", "using System.Linq;"]
    lines.extend(blocks)
    for index, (value, _, _) in enumerate(VALUES):
        lines.append("{ var got = colourOf(%s); Console.WriteLine(\"VALUE|%d|\" + (got.Item1.HasValue ? "
                     "\"OK|\" + got.Item1.Value : \"REFUSED|\" + got.Item2)); }" % (quoted(value), index))
    lines.append("Console.WriteLine(\"RGB|0|\" + rgbOf(%d));" % BLUE)
    lines.append("Console.WriteLine(\"RGB|1|\" + rgbOf(255));")
    return "\n".join(lines) + "\n"


def run(source):
    if shutil.which("dotnet") is None:
        return None, "no dotnet on PATH"
    try:
        version = subprocess.check_output(["dotnet", "--version"], universal_newlines=True).strip()
    except (OSError, subprocess.CalledProcessError) as error:
        return None, "dotnet --version failed: %s" % error
    major = version.split(".")[0]
    work = tempfile.mkdtemp(prefix="heron-colour-")
    try:
        with open(os.path.join(work, "Check.csproj"), "w", encoding="utf-8") as handle:
            handle.write('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType>'
                         "<TargetFramework>net%s.0</TargetFramework><Nullable>disable</Nullable>"
                         "<ImplicitUsings>disable</ImplicitUsings><NoWarn>CS0219;CS0168</NoWarn>"
                         "</PropertyGroup></Project>" % major)
        with open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as handle:
            handle.write(source)
        done = subprocess.run(["dotnet", "run", "--project", work, "-nologo"], stdout=subprocess.PIPE,
                              stderr=subprocess.STDOUT, universal_newlines=True, encoding="utf-8",
                              errors="replace")
        if done.returncode != 0:
            return ["BUILD-FAILED"] + done.stdout.splitlines()[-25:], None
        return done.stdout.splitlines(), None
    finally:
        shutil.rmtree(work, ignore_errors=True)


def main():
    card, cs = read(CARD), read(CS)
    print("WRITE_ELEMENT_PARAMETERS version 10: colours (row 5b-2314)")

    version = re.search(r"^version:\s*(\d+)\s*$", card, re.M)
    check(re.search(r"^heron-status:\s*DRAFT\s*$", card, re.M) is not None
          and version is not None and int(version.group(1)) >= 10,
          "4. the card is DRAFT at version 10 or later - its C# moved")

    colour_branch = cs.find("if (isColour(parameter))")
    numeric_road = cs.find("ok = parameter.SetValueString(value);")
    check(0 < colour_branch < numeric_road,
          "3. a colour is found before the numeric road (SetValueString)")
    branch = cs[colour_branch:numeric_road]
    check("parameter.Set(colour.Item1.Value)" in branch and "pending.Add(element);" in branch
          and "asked.Add(colour.Item1.Value);" in branch,
          "3. a colour is written with Set(int) and joins `pending` - read back after the one regeneration")
    check("FOREGROUND_PATTERN_COLOR_PARAM" in cs and "LINE_COLOR" in cs
          and "definition.BuiltInParameter.ToString()" in cs,
          "3. a colour built-in is matched by its name, so a release without one still compiles")
    check("is a colour: {1} element(s) now hold {2}" in cs and "Revit reads its kind as" in cs,
          "3. the colour read back is said as R,G,B, with what Revit reads its kind as")
    check(re.search(r"Regex\.IsMatch\(askedWords, @\"\^\[\+-\]\?\\d\+\$\"\)", cs) is not None
          and "Revit would not take the whole number '" in cs,
          "3. a whole number Revit refused is no longer called 'not a whole number'")

    blocks = marked(cs)
    check(len(blocks) == 1 and "colourOf" in blocks[0] and "rgbOf" in blocks[0],
          "the colour reader is marked RUN WITHOUT REVIT")
    if len(blocks) != 1:
        print()
        print("%d passed, %d failed" % (passes[0], len(failures)))
        return 1

    out, why = run(program(blocks))
    if out is None:
        print()
        print("NOT RUN - %s. The text checks above ran; the values did not." % why)
        print("NOT RUN is not a pass (tests/README.md).")
        return 3
    if out and out[0] == "BUILD-FAILED":
        check(False, "the marked text compiles and runs on its own")
        for line in out[1:]:
            print("        " + line)
        print()
        print("%d passed, %d failed" % (passes[0], len(failures)))
        return 1

    answers = {}
    for line in out:
        parts = line.split("|", 3)
        if len(parts) >= 3:
            answers[(parts[0], int(parts[1]))] = parts[2:]

    for index, (value, number, words) in enumerate(VALUES):
        got = answers.get(("VALUE", index))
        if got is None:
            check(False, "'%s' - no answer" % value)
        elif number is not None:
            check(got[0] == "OK" and int(got[1]) == number, "1. '%s' is %d%s" % (
                value, number, "" if got[0] == "OK" and int(got[1]) == number else " - got " + "|".join(got)))
        else:
            check(got[0] == "REFUSED" and words in got[-1], "2. '%s' refused - %s" % (
                value, got[-1] if got[0] == "REFUSED" else "it was ACCEPTED as " + got[-1]))

    rgb_blue = answers.get(("RGB", 0))
    rgb_red = answers.get(("RGB", 1))
    check(rgb_blue is not None and rgb_blue[0] == "21,81,153", "1. %d is said back 21,81,153" % BLUE)
    check(rgb_red is not None and rgb_red[0] == "255,0,0", "1. 255 is said back 255,0,0 - pure red")

    print()
    print("%d passed, %d failed" % (passes[0], len(failures)))
    return 1 if failures else 0


if __name__ == "__main__":
    sys.exit(main())
