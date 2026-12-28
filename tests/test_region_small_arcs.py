#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
DRAW_FAMILY_FILLED_REGION version 3 takes a small arc Revit would draw, and
refuses only what Revit's Arc.Create refuses - RUN, not read: the card's own
shape reader is compiled and run as it stands in the fragment.

    python tests/test_region_small_arcs.py

Exits 0 on a pass, 1 on a failure, 3 when it could not run (no .NET SDK) -
3 is NOT a pass (tests/README.md).

WHY THIS EXISTS
---------------
FRAGMENT-ISSUES row 5b-2313. Measured 2026-12-20 on Revit 2024, a title block
family's "Sheet" view, dry runs: "1050,100; arc 1050.6,100.6 1051.2,100; arc
1050.6,99.4 1050,100" was accepted, but the same loop at radius 0.5 mm and
"circle 1070,100 0.4" were refused as "not an arc", because version 2 refused an
arc whenever any two of its three points were closer than Revit's shortest
curve (0.78 mm). A semicircle of radius 0.5 mm is 1.57 mm long, and Revit
draws it.

HOW IT RUNS WITHOUT REVIT
-------------------------
The shape reader - `number`, `pair`, the arc rule and `loopOf` - touches no
Revit type, and the fragment marks it with "RUN WITHOUT REVIT: begin / end".
This test copies the marked text AS IT IS into a small console program, gives
it the two tolerances Revit would (the shortest curve as Revit 2024 printed it,
0.7803686370625 mm; the vertex tolerance as Revit 2024 read it back in the Group TP
run, 0.1595272235916 mm - the card itself reads both from the running Revit), and runs each loop through it.
What it cannot see: Revit itself. Revit 2024 took the loops accepted here in
NEEDS-CHECKING Group TP (2026-12-20); other releases are still owed.

WHAT IT HOLDS
-------------
  1. The task's loops: the 0.5 mm two-semicircle loop and "circle ... 0.4" are
     ACCEPTED (both refused by version 2), the 0.6 mm loop still is - and so
     is a very shallow arc version 2 drew, which version 3 refused.
  2. An arc shorter than the shortest curve, an arc about 0.3 mm long, three
     points in a line, two points on top of each other, a 0.2 mm circle, a
     side shorter than the shortest curve and a flat loop are REFUSED, each
     with its reason.
  3. The arc's length is right for a half, a quarter and a three-quarter arc.
  4. The card is DRAFT at version 3 or later, and the curves are made inside
     a try that turns Revit's refusal into `refused` before anything is drawn.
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
FOLDER = os.path.join(ROOT, "brain", "fragments", "draw-family-filled-region")
CARD = os.path.join(FOLDER, "fragment.yaml")
CS = os.path.join(FOLDER, "impl", "any", "fragment.cs")

BEGIN = "// ---- RUN WITHOUT REVIT: begin"
END = "// ---- RUN WITHOUT REVIT: end"

SHORTEST = "0.7803686370625"   # mm, Revit 2024's ShortCurveTolerance as the reply printed it
VERTEX = "0.1595272235916"     # mm, Revit 2024 read it back (Group TP run, 2026-12-20)

# (name, loop text, accepted?, words the refusal must carry)
LOOPS = [
    ("task 0.6 mm loop (accepted before too)",
     "1050,100; arc 1050.6,100.6 1051.2,100; arc 1050.6,99.4 1050,100", True, ""),
    ("task 0.5 mm two-semicircle loop",
     "1060,100; arc 1060.5,100.5 1061,100; arc 1060.5,99.5 1060,100", True, ""),
    ("task circle of radius 0.4 mm", "circle 1070,100 0.4", True, ""),
    ("a 0.5 mm semicircle closed by a 1 mm line",
     "1060,100; arc 1060.5,100.5 1061,100", True, ""),
    ("a shallow arc, 1 m across and 0.1 mm high, version 2 drew (row 5b-2339)",
     "0,0; arc 500,0.1 1000,0; 1000,500; 0,500", True, ""),
    ("an ordinary rectangle", "rect -300,-50 300,50", True, ""),
    ("a long thin wedge version 2 drew (0.75 mm2)", "0,0; 5,0; 2.5,0.3", True, ""),
    ("an arc 0.63 mm long (radius 0.2 semicircles)",
     "0,0; arc 0.2,0.2 0.4,0; arc 0.2,-0.2 0,0", False, "shorter than Revit's shortest curve"),
    ("an arc about 0.3 mm long",
     "0,0; arc 0.15,0.02 0.3,0; 0.3,5; 0,5", False, "would not draw"),
    ("three points in a line", "0,0; arc 5,0 10,0; 10,10; 0,10", False, "in a line"),
    ("two points in the same place", "0,0; arc 0,0 10,0; 10,10; 0,10", False, "vertex tolerance"),
    ("a circle of radius 0.2 mm", "circle 0,0 0.2", False, "shorter than Revit's shortest curve"),
    ("a straight side 0.5 mm long", "0,0; 0.5,0; 0.5,10; 0,10", False, "shorter than Revit's shortest line"),
    ("a flat loop", "0,0; 10,0; 20,0", False, "encloses no area - its corners lie on one line."),
    ("a bow tie (row 5b-2650)", "0,0; 10,10; 10,0; 0,10", False, "encloses no area - its sides cross"),
    ("a side out and back (row 5b-2650)", "0,0; 10,0; 10,5; 10,0; 0,0; 0,5", False, "sides cross or run back"),
]

# (name, segment {1, x0, y0, xm, ym, x1, y1}, expected length)
ARCS = [
    ("half of a 0.5 mm circle", "1.0, 1060, 100, 1060.5, 100.5, 1061, 100", 3.141592653589793 * 0.5),
    ("a quarter of a 1 mm circle", "1.0, 1, 0, 0.7071067811865476, 0.7071067811865476, 0, 1",
     3.141592653589793 / 2),
    ("three quarters of a 1 mm circle", "1.0, 1, 0, -1, 0, 0, 1", 3 * 3.141592653589793 / 2),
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
    """Every block between the markers, in order."""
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
    lines = [
        "using System;",
        "using System.Collections.Generic;",
        "using System.Linq;",
        "var shortest = %s;" % SHORTEST,
        "var vertex = %s;" % VERTEX,
    ]
    lines.extend(blocks)
    for index, (_, text, _, _) in enumerate(LOOPS):
        lines.append("problems.Clear();")
        lines.append("{ var got = loopOf(%s, \"Loop\"); Console.WriteLine(\"LOOP|%d|\" + (got == null ? "
                     "\"REFUSED|\" + string.Join(\" \", problems) : \"ACCEPTED|\" + got.Count)); }"
                     % (quoted(text), index))
    for index, (_, segment, _) in enumerate(ARCS):
        lines.append("Console.WriteLine(\"ARC|%d|\" + arcLength(new double[] { %s }).ToString(\"R\", "
                     "System.Globalization.CultureInfo.InvariantCulture));" % (index, segment))
    return "\n".join(lines) + "\n"


def run(source):
    """The program's output lines, or None and why when it could not run."""
    if shutil.which("dotnet") is None:
        return None, "no dotnet on PATH"
    try:
        version = subprocess.check_output(["dotnet", "--version"], universal_newlines=True).strip()
    except (OSError, subprocess.CalledProcessError) as error:
        return None, "dotnet --version failed: %s" % error
    major = version.split(".")[0]
    work = tempfile.mkdtemp(prefix="heron-region-arcs-")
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
    print("DRAW_FAMILY_FILLED_REGION version 3: small arcs (row 5b-2313)")

    version = re.search(r"^version:\s*(\d+)\s*$", card, re.M)
    check(re.search(r"^heron-status:\s*DRAFT\s*$", card, re.M) is not None
          and version is not None and int(version.group(1)) >= 3,
          "4. the card is DRAFT at version 3 or later - its C# moved")
    curves = cs.find("Arc.Create(a, b, onPlane(s[3], s[4]))")
    tried = cs.rfind("try", 0, curves)
    create = cs.find("call.Invoke(null, arguments)")
    check(curves > 0 and tried > cs.rfind("foreach (var s in loops[", 0, curves)
          and "that Revit would not make: \" + ex.Message" in cs and 0 < curves < create,
          "4. the curves are made inside a try, before the region, and Revit's refusal names the loop")
    check("lu < shortest || lv < shortest || lw < shortest" not in cs,
          "1. no arc is refused for two points closer than the shortest curve")

    blocks = marked(cs)
    check(len(blocks) == 2 and "loopOf" in blocks[1] and "arcRefusal" in blocks[1],
          "the shape reader is marked RUN WITHOUT REVIT, in two blocks")
    if len(blocks) != 2:
        print()
        print("%d passed, %d failed" % (passes[0], len(failures)))
        return 1

    out, why = run(program(blocks))
    if out is None:
        print()
        print("NOT RUN - %s. The text checks above ran; the loops did not." % why)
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

    for index, (name, _, accepted, words) in enumerate(LOOPS):
        got = answers.get(("LOOP", index))
        if got is None:
            check(False, "%s - no answer" % name)
            continue
        if accepted:
            check(got[0] == "ACCEPTED", "1. ACCEPTED: %s%s" % (
                name, "" if got[0] == "ACCEPTED" else " - refused: " + got[-1]))
        else:
            reason = got[-1] if got[0] == "REFUSED" else ""
            check(got[0] == "REFUSED" and words in reason, "2. REFUSED: %s%s" % (
                name, " - " + reason if got[0] == "REFUSED" else " - it was accepted"))

    for index, (name, _, want) in enumerate(ARCS):
        got = answers.get(("ARC", index))
        value = float(got[0]) if got else float("nan")
        check(abs(value - want) < 1e-9, "3. the length of %s is %.6f mm (got %.6f)" % (name, want, value))

    print()
    print("%d passed, %d failed" % (passes[0], len(failures)))
    return 1 if failures else 0


if __name__ == "__main__":
    sys.exit(main())
