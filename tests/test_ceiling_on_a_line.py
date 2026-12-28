#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Is a valve above a ceiling, is a diffuser in it, and does the 3D view a ray is
cast in show what the ray is meant to meet.

    python tests/test_ceiling_on_a_line.py             # this repository
    python tests/test_ceiling_on_a_line.py <folder>    # another copy of it

WHY IT EXISTS - rows 5b-2900 to 5b-2904, Revit 2024, 2026-12-28. A ball valve at
3000 over a ceiling at 2700 read "CEILING: none over it", because the ray went up;
a diffuser exactly in a 2700 ceiling read "NO CEILING above it", because the first
3D view of the model did not show the ceiling. Three views met none, eleven did.

HOW IT RUNS WITHOUT REVIT
Each card marks the lines that touch no Revit type "RUN ALONE". They are copied AS
THEY ARE into a small console program, given ceilings, floors and views as plain
numbers, and asked. The rest is read as text: that no view is asked for a ceiling,
that a shape not read is said, that both ceiling cards hold the same lines.

WHAT IT CANNOT SEE: Revit itself. Whether a ceiling with no thickness is cut, and
what a view shows, is NEEDS-CHECKING's, Group VO.

Exit 3 when there is no dotnet to run the C# with - NOT RUN, never a pass.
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

ROOT = (os.path.abspath(sys.argv[1]) if len(sys.argv) > 1
        else os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
BEGIN = "// ---- RUN ALONE: begin"
END = "// ---- RUN ALONE: end"
SHARED = ("// ---- THE CEILING ON A VERTICAL LINE: begin", "// ---- THE CEILING ON A VERTICAL LINE: end")
VALVE = "check-valve-accessibility"
DEVICE = "check-ceiling-coordination"
FIT = "check-surface-fit"
FACE = "place-family-on-face"
PROBE = "probe-around-elements"

passes = [0]
failures = []


def check(ok, what):
    if ok:
        passes[0] += 1
        print("  PASS  " + what)
    else:
        failures.append(what)
        print("  FAIL  " + what)


def raw(name):
    path = os.path.join(ROOT, "brain", "fragments", name, "impl", "any", "fragment.cs")
    with open(path, encoding="utf-8") as handle:
        return handle.read()


def code(name):
    """The C# with every // line out: a rule in a comment is not the rule kept."""
    return "\n".join(line for line in raw(name).splitlines() if not line.lstrip().startswith("//"))


def alone(name):
    parts = raw(name).split(BEGIN)[1:]
    return "\n".join(part.split("\n", 1)[1].split(END, 1)[0] for part in parts)


# ---------------------------------------------------------------- the C# runs

def number(mm):
    return repr(mm / 304.8)


def ceiling(under, top=None, link=False, read=True, cut=True):
    return (1, link, under, under if top is None else top, read, cut)


def floor(under, top, link=False, read=True, cut=True):
    return (0, link, under, top, read, cut)


def first(z, down, *things):
    """Which ceiling is met first: "here <n> at <mm> | link <n> at <mm> | unread <n>"; and what was opened."""
    rows = ", ".join("new double[] { %d, %d, %s, %s }" % (kind, link, number(low), number(high))
                     for kind, link, low, high, _, _ in things)
    cuts = " ".join("if (i == %d) return %s;" % (at, "null" if not read else "new List<double[]>()" if not cut else
                    "new List<double[]> { new double[] { things[i][2], things[i][3] } }")
                    for at, (_, _, _, _, read, cut) in enumerate(things))
    return ('((Func<string>)(() => { var things = new List<double[]> { %s }; var unread = new List<int>(); var opened = 0;'
            ' var got = firstCeiling(%s, %s, things, i => { opened++; %s throw new Exception("no such"); }, unread);'
            ' return "here " + got[0] + (got[0] < 0 ? "" : " at " + (got[1] * 304.8).ToString("0", inv))'
            ' + ", link " + got[2] + (got[2] < 0 ? "" : " at " + (got[3] * 304.8).ToString("0", inv))'
            ' + (unread.Count > 0 ? ", unread " + string.Join(" ", unread) : "") + (opened == 0 ? ", none opened" : ""); }))()'
            % (rows, number(z), "true" if down else "false", cuts))


def nearer(z, up, down):
    side = lambda under: "new double[] { %d, %s }" % (0 if under is None else 1, number(under or 0))
    return ('((Func<string>)(() => { var got = nearerCeiling(%s, %s, %s); return got[0] < 0.5 ? "none" : '
            '(got[1] * 304.8).ToString("0", inv); }))()' % (number(z), side(up), side(down)))


def level(z, *heights):
    return "levelUnder(%s, new List<double> { %s }).ToString()" % (number(z), ", ".join(map(number, heights)))


def view(shows, near, late=99):
    """`shows` is one (perspective, section box, how many it shows) a view."""
    rows = ", ".join("new double[] { %d, %d }" % (p, b) for p, b, _ in shows)
    counts = ", ".join(str(n) for _, _, n in shows)
    return ('((Func<string>)(() => { var asked = new List<int>(); var got = pickView(new List<double[]> { %s }, i => { asked.Add(i); '
            'return new[] { %s }[i]; }, %d, () => asked.Count >= %d); return got[0] + " shows " + got[1] + ", asked " '
            '+ string.Join(" ", asked); }))()' % (rows, counts or "0", near, late))


def crop(points, low, high):
    corner = lambda at: "new double[] { %s, %s }" % (number(at[0]), number(at[1]))
    return ("cropHolds(new List<double[]> { %s }, %s, %s).ToString()"
            % (", ".join(map(corner, points)), corner(low), corner(high)))


def crosses(start, end, low, high):
    three = lambda at: "new double[] { %s }" % ", ".join(map(number, at))
    return "crosses(%s, %s, %s, %s).ToString()" % (three(start), three(end), three(low), three(high))


DOWN, UP = True, False
CASES = [
    # ---- the valve: straight down, the first ceiling before any floor or roof
    (VALVE, first(3000, DOWN, ceiling(2700)), "here 0 at 2700, link -1", "a valve at 3000 over a 2700 ceiling is above it"),
    (VALVE, first(2000, DOWN, ceiling(2700)), "here -1, link -1, none opened", "one at 2000 under it is not"),
    (VALVE, first(3000, DOWN, ceiling(2700), floor(3600, 3800), floor(-200, 0)), "here 0 at 2700, link -1",
     "the slab above and the one below the ceiling change nothing"),
    (VALVE, first(4500, DOWN, ceiling(2700), floor(3600, 3800)), "here -1, link -1", "a ceiling under the slab is another storey's"),
    (VALVE, first(3000, DOWN, ceiling(2700, link=True)), "here -1, link 0 at 2700", "a linked ceiling answers for the link"),
    (VALVE, first(4500, DOWN, ceiling(2700, link=True), floor(3600, 3800)), "here -1, link -1", "a slab of this model ends it for a linked ceiling"),
    (VALVE, first(4500, DOWN, ceiling(2700), floor(3600, 3800, link=True)), "here -1, link -1", "and a linked slab for a ceiling of this model"),
    (VALVE, first(3000, DOWN, ceiling(2700), ceiling(2400, link=True)), "here 0 at 2700, link 1 at 2400", "one of each is told apart"),
    (VALVE, first(3000, DOWN, ceiling(2400), ceiling(2700)), "here 1 at 2700, link -1", "of two the nearer, whatever order they come in"),
    (VALVE, first(3000, DOWN, ceiling(2700, 2725)), "here 0 at 2700, link -1", "a thick ceiling is known by its underside"),
    (VALVE, first(2710, DOWN, ceiling(2700, 2725)), "here 0 at 2700, link -1", "a valve inside its thickness is above it"),
    (VALVE, first(3000, DOWN, ceiling(2700, cut=False), floor(-200, 0)), "here -1, link -1", "a line through a hole in it meets none"),
    (VALVE, first(3000, DOWN, ceiling(2700, read=False), floor(-200, 0)), "here -1, link -1, unread 0", "one that cannot be read is said"),
    (VALVE, first(4500, DOWN, ceiling(2700), floor(3600, 3800, read=False)), "here 0 at 2700, link -1, unread 1",
     "so is a slab that might have ended it"),
    (VALVE, first(4500, DOWN, ceiling(2700, read=False), floor(3600, 3800)), "here -1, link -1", "but not a shape past the slab, which decides nothing"),
    (VALVE, first(3700, DOWN, ceiling(2700), floor(3600, 3800)), "here -1, link -1", "a valve cast in the slab has no ceiling under it"),
    (VALVE, first(3000, DOWN, floor(-200, 0)), "here -1, link -1, none opened", "with no ceiling on the line no shape is opened"),
    # ---- its height, with no level of its own
    (VALVE, level(3000, 0, 3600, -3000), "0", "the nearest level at or below the valve"),
    (VALVE, level(3600, 0, 3600), "1", "one exactly at it counts"),
    (VALVE, level(-500, 0, 3600), "-1", "none when every level is above it"),
    # ---- the device: up and down, whichever underside is nearer
    (DEVICE, first(2400, UP, ceiling(2700), floor(3600, 3800)), "here 0 at 2700, link -1", "a device at 2400 has the 2700 ceiling over it"),
    (DEVICE, first(2700, UP, ceiling(2700)), "here 0 at 2700, link -1", "one exactly in it meets it"),
    (DEVICE, first(2400, UP, ceiling(6300), floor(3600, 3800)), "here -1, link -1", "the next storey's ceiling is not its ceiling"),
    (DEVICE, nearer(2700, 2700, 2700), "0", "exactly in the ceiling is 0"),
    (DEVICE, nearer(2400, 2700, None), "-300", "300 under it is minus 300"),
    (DEVICE, nearer(3000, None, 2700), "300", "300 above it is 300, not none"),
    (DEVICE, nearer(3000, 6300, 2700), "300", "of two the nearer underside"),
    (DEVICE, nearer(3000, None, None), "none", "and none is none"),
    # ---- the view a ray is cast in: (perspective, section box, how many it shows)
    (FIT, view([(1, 0, 5), (0, 0, 0), (0, 0, 5), (0, 0, 5)], 5), "2 shows 5, asked 1 2", "the first plain view that shows them all, and no more are asked"),
    (FIT, view([(0, 1, 5), (0, 0, 5)], 5), "1 shows 5, asked 1", "a view with no section box before one with it"),
    (FIT, view([(0, 0, 2), (0, 1, 5)], 5), "1 shows 5, asked 0 1", "but one with it that shows them all before one that does not"),
    (FIT, view([(0, 0, 2), (0, 0, 3)], 5), "1 shows 3, asked 0 1", "none shows them all: the one that shows most"),
    (FIT, view([(1, 0, 5)], 5), "0 shows 0, asked ", "a perspective view shows a ray nothing"),
    (FIT, view([(1, 0, 5), (0, 0, 0)], 5), "1 shows 0, asked 1", "and is taken last"),
    (FIT, view([(0, 0, 0), (0, 0, 5)], 5, late=1), "0 shows 0, asked 0", "out of time, the search stops with what it has"),
    (FIT, view([(0, 1, 0), (0, 0, 5)], 5), "1 shows 5, asked 1", "a cropped view is asked after one with no crop"),
    (FIT, crop([(0, 0), (900, 900)], (-100, -100), (1000, 1000)), "True", "a crop round every element checked holds them"),
    (FIT, crop([(0, 0), (1100, 900)], (-100, -100), (1000, 1000)), "False", "one corner outside it and it does not"),
    (FIT, crop([(0, -200)], (-100, -100), (1000, 1000)), "False", "nor below it"),
    # ---- a face found past something the view hides: the box on the way
    (FACE, crosses((0, 0, 2000), (0, 0, 4522), (-900, -900, 2700), (900, 900, 2725)), "True", "a hidden ceiling between the point and the roof"),
    (FACE, crosses((0, 0, 2000), (0, 0, 2700), (-900, -900, 3600), (900, 900, 3800)), "False", "a slab past the ceiling found is not"),
    (FACE, crosses((0, 0, 3000), (0, 0, 4522), (-900, -900, 2700), (900, 900, 2725)), "False", "nor a ceiling behind the point"),
    (FACE, crosses((5000, 0, 2000), (5000, 0, 4522), (-900, -900, 2700), (900, 900, 2725)), "False", "nor one to the side"),
    (FACE, crosses((0, 0, 1000), (3000, 0, 1000), (1000, -900, 0), (1200, 900, 3000)), "True", "a wall on a level line"),
    (FACE, crosses((0, 0, 0), (1000, 0, 1000), (0, -10, 900), (100, 10, 1000)), "False", "a slanting line that passes the box by"),
    (FACE, crosses((0, 0, 2000), (0, 0, 4522), (-900, -900, 2700), (900, 900, 2700)), "True", "a ceiling with no thickness"),
]


def program():
    lines = ["using System;", "using System.Collections.Generic;", "using System.Linq;", "static class Run {",
             "static readonly System.Globalization.CultureInfo inv = System.Globalization.CultureInfo.InvariantCulture;"]
    calls = []
    for index, (card, printed, _, _) in enumerate(CASES):
        lines.append("static string C%d() {\n%s\nreturn (%s) ?? \"\";\n}" % (index, alone(card), printed))
        calls.append("try { Console.WriteLine(\"CASE|%d|\" + C%d()); } catch (Exception e) "
                     "{ Console.WriteLine(\"CASE|%d|THREW \" + e.Message); }" % (index, index, index))
    lines.append("static void Main() {\n" + "\n".join(calls) + "\n}\n}")
    return "\n".join(lines) + "\n"


def run(source):
    """The program's output lines, or None and why when it could not run."""
    if shutil.which("dotnet") is None:
        return None, "no dotnet on PATH"
    try:
        version = subprocess.check_output(["dotnet", "--version"], universal_newlines=True).strip()
    except (OSError, subprocess.CalledProcessError) as error:
        return None, "dotnet --version failed: %s" % error
    work = tempfile.mkdtemp(prefix="heron-ceiling-line-")
    try:
        with open(os.path.join(work, "Check.csproj"), "w", encoding="utf-8") as handle:
            handle.write('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType>'
                         "<TargetFramework>net%s.0</TargetFramework><Nullable>disable</Nullable>"
                         "<ImplicitUsings>disable</ImplicitUsings><NoWarn>CS0219;CS0162;CS0168;CS8321</NoWarn>"
                         "</PropertyGroup></Project>" % version.split(".")[0])
        with open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as handle:
            handle.write(source)
        done = subprocess.run(["dotnet", "run", "--project", work, "-nologo"], stdout=subprocess.PIPE,
                              stderr=subprocess.STDOUT, universal_newlines=True, encoding="utf-8", errors="replace")
        if done.returncode != 0:
            return ["BUILD-FAILED"] + [line for line in done.stdout.splitlines() if "error" in line][:25], None
        return done.stdout.splitlines(), None
    finally:
        shutil.rmtree(work, ignore_errors=True)


# ------------------------------------------------------------ read as text

def shared(name):
    text = raw(name)
    start, stop = text.find(SHARED[0]), text.find(SHARED[1])
    return text[start:stop] if 0 <= start < stop else None


def in_order(text, *words):
    at = -1
    for word in words:
        at = text.find(word, at + 1)
        if at < 0:
            return False
    return True


def as_text():
    print("THE TWO CEILING CARDS (rows 5b-2900 to 5b-2902)")
    check(shared(VALVE) is not None and shared(VALVE) == shared(DEVICE), "both cards hold the same lines, word for word")
    for name in (VALVE, DEVICE):
        text = code(name)
        check("ReferenceIntersector" not in text and "View3D" not in text, name + ": no ray and no 3D view")
        check(in_order(text, "p.X < box.Min.X", "firstCeiling(point.Z", "piecesOf(over[t]"), name + ": the boxes first, then a shape")
        check(in_order(text, "solid.Volume > 1e-9", "IntersectWithCurve(", "face.Intersect(line"),
              name + ": a ceiling with no thickness is met face by face")
        check("catch (Exception) { return null; }" in text and "could NOT be read" in text and "NOT SURE: " in text,
              name + ": a shape that could not be read is said")
        check(text.count("WherePasses(three)") == 1, name + ": they are collected once")
    text = code(VALVE)
    check("ceilingFrom(centre, true, accessory)" in text, "the valve's line goes DOWN")
    check('"CEILING: {0:0} mm below it, {1} id {2} - NEEDS AN ACCESS PANEL{3}"' in text and '"CEILING: none below it"' in text
          and "over it" not in text and "mm above it" not in text, "and its words say below")
    check(in_order(text, "level = nearestLevel(centre.Z);", "no level of its own - this is the nearest level at or below it"),
          "a height with no level of its own names the level it is from")
    check("needAccessPanel.Add" in text and "Item3" not in text.split("needAccessPanel.Add")[0].split("CEILING")[-1],
          "needAccessPanel comes of a ceiling of this model only")
    text = code(DEVICE)
    check("ceilingFrom(point, false, device)" in text and "ceilingFrom(point, true, device)" in text, "the device's line goes up and down")
    check('side = here[1] > 0 ? "above" : "below"' in text, "and a device over the ceiling is said to be ABOVE it")

    print("THE CARDS THAT NEED A VIEW (rows 5b-2903 and 5b-2904)")
    text = code(FIT)
    check("if (candidate != null && !candidate.IsTemplate) { rayView = candidate; break; }" not in text and "pickView(" in text,
          "surface fit: the first 3D view is not simply taken")
    check("new FilteredElementCollector(doc, views[i].Id)" in text and "IsPerspective" in text and "IsSectionBoxActive" in text,
          "surface fit: each view is asked what it shows, its section box and whether it is a perspective")
    check(in_order(text, "viewSays.Length == 0", "NOTHING within reach", "NOT SURE - the rays met nothing"),
          "surface fit: nothing met in a view that hides something is NOT SURE")
    check("ElapsedMilliseconds" in text, "surface fit: and the looking has an end")
    check("each.IsSectionBoxActive || each.CropBoxActive" in text and "return cropMisses(views[i]) ? 0" in text
          and "Its crop is ON, so a ray outside it meets nothing" in text,
          "surface fit: a view whose crop leaves an element out shows nothing there, and a crop that is on is said")
    text = code(FACE)
    check(in_order(text, "if (before != null)", "refused.Add(", "stands nearer", "continue;", "doc.Create.NewFamilyInstance(face"),
          "place on face: with something hidden nearer than the face found, nothing is placed there")
    check("with its crop ON" in text and "stop != null) { refused.Add(stop);" in text,
          "place on face: the crop is said, and a family that is not face-based is REFUSED")
    check(in_order(text, "missed++;", "if (missed > 0)", "new FilteredElementCollector(doc, view3D.Id)", "NOT SURE there is no face"),
          "place on face: a point that met none says what the view does not show")
    check("nothingHit.Count > 0" in code(PROBE) and "NOT proof that nothing is there" in code(PROBE),
          "probe: an element that met nothing is not called clear")
    check("or its crop" in code(PROBE) and "CropBoxActive" in code(PROBE), "probe: and the crop is named with the section box")


def main():
    lines, why = run(program())
    if lines is None:
        print("NOT RUN: " + why)
        return 3
    if lines and lines[0] == "BUILD-FAILED":
        check(False, "the marked lines compile without Revit: " + " | ".join(lines[1:6]))
        lines = []
    got = {}
    for line in lines:
        if line.startswith("CASE|"):
            _, index, answer = line.split("|", 2)
            got[int(index)] = answer
    print("THE LINES THAT NEED NO REVIT")
    for index, (card, _, wanted, shows) in enumerate(CASES):
        answer = got.get(index)
        check(answer == wanted, card + ": " + (shows if answer == wanted else "%s - answered %r" % (shows, answer)))
    as_text()
    print()
    print("%d passed, %d failed" % (passes[0], len(failures)))
    for failure in failures:
        print("  FAILED: " + failure)
    return 1 if failures else 0


if __name__ == "__main__":
    sys.exit(main())
