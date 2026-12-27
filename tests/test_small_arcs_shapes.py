#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The other live cards that read a typed shape take a small arc Revit would draw,
as DRAW_FAMILY_FILLED_REGION has since its version 3 - RUN, not read: each
card's own shape reader, or its arc rule, is compiled and run as it stands in
the fragment.

    python tests/test_small_arcs_shapes.py

Exits 0 on a pass, 1 on a failure, 3 when it could not run (no .NET SDK) -
3 is NOT a pass (tests/README.md).

WHY THIS EXISTS
---------------
FRAGMENT-ISSUES row 5b-2313 found one card refusing a circle under about 0.55 mm
radius as "not an arc", because it asked every two of an arc's three points to
be Revit's shortest curve (0.78 mm) apart. The same reader stands in four more
live cards - DRAW_FAMILY_SYMBOLIC_LINES, DRAW_FAMILY_DETAIL_LINES,
CREATE_FAMILY_FORMS and CREATE_OPENING - and was wrong in all of them until
2026-12-22. (Six retired cards hold it too; they run nowhere.)

Row 5b-2339 found the two left over: CREATE_FAMILY_FREEFORM_SOLID still held
the old test, in a loop and in a sweep's path, and the filled region card's
version 3 refused a very shallow arc its version 2 drew. Both have the one rule
since 2026-12-26.

HOW IT RUNS WITHOUT REVIT
-------------------------
As tests/test_region_small_arcs.py does, and with that suite's own runner and
loops: the text between the "RUN WITHOUT REVIT" marks is compiled as it is,
given the two tolerances Revit 2024 answered with.

WHAT IT HOLDS
-------------
  1. Every loop the filled region card accepts or refuses, each of these cards
     accepts or refuses too - and an open line or a path says the same.
  2. A very shallow arc the older versions drew (1 m across, 0.1 mm high) is
     still accepted: nothing they drew is refused now.
  3. THE ARC RULE reads alike in all six, so one is never mended alone.
  4. The old test is in none of them, and every arc is made inside a try.
  5. CREATE_FAMILY_FREEFORM_SOLID, whose loop reader makes Revit's own curves
     and so cannot be run here, has its rule run: on an arc in a loop, on a
     path's arc lying any way in space, and on what counts as no area.
  7. CREATE_FAMILY_FORMS (a loop and a path), the filled region card,
     CREATE_OPENING, DRAW_FAMILY_DETAIL_LINES and DRAW_FAMILY_SYMBOLIC_LINES say
     it when they take a last corner onto the first, with the distance, in the
     answer and in a refusal (row 5b-2360). An end already there, or far off,
     says nothing.

WHAT IT CANNOT SAY: whether Revit takes the shape. NOT RUN in any Revit.
"""

import importlib.util
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
SPEC = importlib.util.spec_from_file_location(
    "region_small_arcs", os.path.join(HERE, "test_region_small_arcs.py"))
REGION = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(REGION)

FRAGMENTS = os.path.join(REGION.ROOT, "brain", "fragments")

# (folder, the reader of an open line or None, how its text is written)
CARDS = [
    ("draw-family-symbolic-lines", "openOf"),
    ("draw-family-detail-lines", "openOf"),
    ("create-family-forms", "pathOf"),
    ("create-opening", None),
]

LOOPS = REGION.LOOPS + [
    ("a shallow arc, 1 m across and 0.1 mm high, the older versions drew",
     "0,0; arc 500,0.1 1000,0; 1000,500; 0,500", True, ""),
]

# (name, open text, accepted?, words the refusal must carry)
OPEN = [
    ("a semicircle of radius 0.4 mm", "0,0; arc 0.4,0.4 0.8,0", True, ""),
    ("an arc 0.63 mm long", "0,0; arc 0.2,0.2 0.4,0", False, "shorter than Revit's shortest curve"),
    ("three points in a line", "0,0; arc 5,0 10,0", False, "in a line"),
    ("two points in the same place", "0,0; arc 0,0 10,0", False, "vertex tolerance"),
]

FREEFORM = "create-family-freeform-solid"
FILLED = "draw-family-filled-region"

# (name, C# that gives "" when accepted or the refusal, accepted?, words)
FREEFORM_RUNS = [
    ("a loop's semicircle of radius 0.4 mm", "arcRefusal(new[] { 1.0, 0, 0, 0.4, 0.4, 0.8, 0 })", True, ""),
    ("a loop's shallow arc, 1 m across and 0.1 mm high",
     "arcRefusal(new[] { 1.0, 0, 0, 500, 0.1, 1000, 0 })", True, ""),
    ("a loop's three points in a line", "arcRefusal(new[] { 1.0, 0, 0, 5, 0, 10, 0 })", False, "in a line"),
    ("a path's semicircle of radius 0.4 mm, standing up",
     "pathArcRefusal(new[] { 5.0, 5, 5 }, new[] { 5.0, 5.4, 5.4 }, new[] { 5.0, 5.8, 5 })", True, ""),
    ("a path's ordinary bend", "pathArcRefusal(new[] { 500.0, 0, 0 }, new[] { 641.42, 0, 58.58 }, "
     "new[] { 700.0, 0, 200 })", True, ""),
    ("a path's arc 0.63 mm long, on a slope", "pathArcRefusal(new[] { 0.0, 0, 0 }, new[] { 0.12, 0.16, 0.2 }, "
     "new[] { 0.24, 0.32, 0 })", False, "shorter than Revit's shortest curve"),
    ("a path's three points in a line", "pathArcRefusal(new[] { 0.0, 0, 0 }, new[] { 1.0, 1, 1 }, "
     "new[] { 3.0, 3, 3 })", False, "in a line"),
    ("a path's arc that ends where it starts", "pathArcRefusal(new[] { 1.0, 2, 3 }, new[] { 9.0, 2, 3 }, "
     "new[] { 1.0, 2, 3 })", False, "vertex tolerance"),
    ("the area of a circle of radius 0.4 mm", "noArea(0.5027, 1.1314) ? \"no area\" : null", True, ""),
    ("the area of three points on a line", "noArea(0.0, 20) ? \"no area\" : null", False, "no area"),
    ("a long thin wedge version 2 drew (0.75 mm2)", "noArea(0.75, 5) ? \"no area\" : null", True, ""),
]

check = REGION.check
failures = REGION.failures


def rule(text):
    """THE ARC RULE as the card writes it, without its indent or its version."""
    found = re.search(r"Func<double\[\], double> arcLength = .*?^ *return null;\n *\};\n", text, re.S | re.M)
    if not found:
        return None
    return "\n".join(line.strip() for line in found.group(0).splitlines())


def inside_try(text, at):
    """Whether one of the braces open round this place is a try's."""
    deep = 0
    for back in range(at - 1, -1, -1):
        if text[back] == "}":
            deep += 1
        elif text[back] == "{":
            if deep:
                deep -= 1
            elif re.search(r"\btry\s*$", text[:back]):
                return True
    return False


# Where a loop's last piece ends, and what closing it back to 0,0 must do: how many
# pieces then, where the last one ends, and what is said of it.
CLOSINGS = [
    ("an end far off is closed by a side", "5, 0", "2/0,0", None),
    ("an end already there is left, with nothing said", "0, 0", "1/0,0", None),
    ("an end half a millimetre off is taken there, and that is said", "0.5, 0", "1/0,0",
     "0.5 mm from the first corner - too near for a side between them"),
]


TAKEN = "0.5 mm from the first corner - too near for a side between them"
# The cards whose own readers are run on a last corner: (folder, readers).
ENDS_IN = [("create-family-forms", ("loopOf", "pathOf")), (FILLED, ("loopOf",)),
           ("create-opening", ("loopOf",)), ("draw-family-detail-lines", ("loopOf",)),
           ("draw-family-symbolic-lines", ("loopOf",))]
# (reader, name, text, accepted?, how many pieces, words that must be said or None)
ENDS = [
    ("loopOf", "a last corner half a millimetre off", "0,0; 100,0; 100,50; 0,50; 0.5,0", True, 4, TAKEN),
    ("loopOf", "an arc that ends half a millimetre off", "0,0; 100,0; arc 50,50 0.5,0", True, 2, TAKEN),
    ("loopOf", "a last corner on the first", "0,0; 100,0; 100,50; 0,50; 0,0", True, 4, None),
    ("loopOf", "a last corner 0.1 mm off, one point to Revit", "0,0; 100,0; 100,50; 0,50; 0.1,0", True, 4, None),
    ("loopOf", "a last corner far off", "0,0; 100,0; 100,50; 0,50", True, 4, None),
    ("loopOf", "a loop left with two sides by it", "0,0; 100,0; 0.5,0", False, 0, TAKEN),
    ("pathOf", "a path that ends half a millimetre off its start", "0,0; 100,0; 100,50; 0.5,0", True, 3, TAKEN),
    ("pathOf", "a path that ends far off stays open", "0,0; 100,0; 100,50; 0,50", True, 3, None),
]


def ends_program(blocks, readers):
    """The card's readers run on ENDS. A card that keeps no list of the ends it
    moved answers with empty words, so older code FAILS here and does not break."""
    kept = "movedEnds" in blocks[-1]
    said = 'string.Join(" ", movedEnds)' if kept else '""'
    lines = ["using System;", "using System.Collections.Generic;", "using System.Linq;",
             "var shortest = %s; var vertex = %s;" % (REGION.SHORTEST, REGION.VERTEX)]
    lines.extend(blocks)
    for index, (reader, _, text, _, _, _) in enumerate(ENDS):
        if reader in readers:
            lines.append("{ problems.Clear(); %s var got = %s(%s, \"It\"); var last = got == null ? null : got[got.Count - 1]; "
                         "Console.WriteLine(\"END|%d|\" + (got == null ? \"0|\" : got.Count + \"|\" + last[5] + \",\" + last[6]) "
                         "+ \"|\" + string.Join(\" \", problems) + %s); }"
                         % ("movedEnds.Clear();" if kept else "", reader, REGION.quoted(text), index, said))
    return "\n".join(lines) + "\n"


def ends():
    """7. A last corner taken to the first is said. False when it could not run."""
    for folder, readers in ENDS_IN:
        text = REGION.read(os.path.join(FRAGMENTS, folder, "impl", "any", "fragment.cs"))
        out, why = REGION.run(ends_program(REGION.marked(text), readers))
        if out is None:
            print("NOT RUN - %s." % why)
            return False
        if out and out[0] == "BUILD-FAILED":
            check(False, "7. %s: the marked text compiles and runs on its own" % folder)
            for line in out[1:]:
                print("        " + line)
            continue
        answers = {}
        for line in out:
            parts = line.split("|", 4)
            if len(parts) == 5 and parts[0] == "END":
                answers[int(parts[1])] = parts[2:]
        for index, (reader, name, _, accepted, pieces, words) in enumerate(ENDS):
            if reader not in readers:
                continue
            count, last, said = answers.get(index, ["none", "", "NO ANSWER"])
            right = count == str(pieces) and ("from the first corner" not in said if words is None else words in said)
            if accepted and words is not None:
                right = right and last == "0,0"
            check(right, "7. %s: %s - %s%s" % (folder, name, "said" if words else "nothing said",
                  "" if right else " - but got %r" % ([count, last, said],)))
        check("if (movedEnds.Count > 0) findings.Add(" in text, "7. %s: and it reaches the answer" % folder)
    return True


def freeform_program(blocks):
    lines = ["using System;", "using System.Collections.Generic;", "using System.Linq;",
             "var shortest = %s; var vertex = %s;" % (REGION.SHORTEST, REGION.VERTEX)]
    lines.extend(blocks)
    for index, (_, call, _, _) in enumerate(FREEFORM_RUNS):
        lines.append("{ string why = %s; Console.WriteLine(\"FREE|%d|\" + (why == null ? \"ACCEPTED|\" : "
                     "\"REFUSED|\" + why)); }" % (call, index))
    for index, (_, end, _, _) in enumerate(CLOSINGS):
        lines.append("{ var at = new double[] { %s }; var sides = new List<double[]> { new[] { 1.0, 0, 0, 0.3, 0.4, at[0], "
                     "at[1] } }; var said = closeLoop(sides, at, new[] { 0.0, 0.0 }); var last = sides[sides.Count - 1]; "
                     "Console.WriteLine(\"CLOSE|%d|\" + sides.Count + \"/\" + last[5] + \",\" + last[6] + \"|\" + said); }"
                     % (end, index))
    return "\n".join(lines) + "\n"


def freeform(blocks):
    """The freeform card's own rule, run. False when it could not run."""
    out, why = REGION.run(freeform_program(blocks))
    if out is None:
        print("NOT RUN - %s." % why)
        return False
    if out and out[0] == "BUILD-FAILED":
        check(False, "5. %s: the marked text compiles and runs on its own" % FREEFORM)
        for line in out[1:]:
            print("        " + line)
        return True
    answers, closings = {}, {}
    for line in out:
        parts = line.split("|", 3)
        if len(parts) == 4 and parts[0] in ("FREE", "CLOSE"):
            (answers if parts[0] == "FREE" else closings)[int(parts[1])] = parts[2:]
    for index, (name, _, wanted, words) in enumerate(CLOSINGS):
        got = closings.get(index, ["NO ANSWER", ""])
        right = got[0] == wanted and (got[1] == "" if words is None else words in got[1])
        check(right, "6. %s: %s%s" % (FREEFORM, name, "" if right else " - got %r" % (got,)))
    for index, (name, _, accepted, words) in enumerate(FREEFORM_RUNS):
        got = answers.get(index, ["NO ANSWER", ""])
        right = got[0] == ("ACCEPTED" if accepted else "REFUSED") and words in got[1]
        check(right, "5. %s: %s - %s%s" % (FREEFORM, name, "accepted" if accepted else "refused",
              "" if right else " - but it said %s %s" % (got[0], got[1])))
    return True


def program(cards):
    lines = ["using System;", "using System.Collections.Generic;", "using System.Linq;"]
    for number, (folder, opened, blocks) in enumerate(cards):
        lines.append("static class Card%d { public static void Run() {" % number)
        lines.append("var shortest = %s; var vertex = %s;" % (REGION.SHORTEST, REGION.VERTEX))
        lines.extend(blocks)
        for kind, reader, texts in (("LOOP", "loopOf", LOOPS), ("OPEN", opened, OPEN)):
            if reader is None:
                continue
            for index, (_, text, _, _) in enumerate(texts):
                lines.append(
                    "problems.Clear(); { var got = %s(%s, \"It\"); Console.WriteLine(\"%s|%d|%d|\" + (got == null ? "
                    "\"REFUSED|\" + string.Join(\" \", problems) : \"ACCEPTED|\")); }"
                    % (reader, REGION.quoted(text), kind, number, index))
        lines.append("} }")
    calls = " ".join("Card%d.Run();" % number for number in range(len(cards)))
    return "\n".join(lines[:3] + [calls] + lines[3:]) + "\n"


def main():
    print("Small arcs in the other live cards that read a shape (rows 5b-2313 and 5b-2339)")
    cards, rules = [], {}
    for folder, opened in CARDS:
        text = REGION.read(os.path.join(FRAGMENTS, folder, "impl", "any", "fragment.cs"))
        blocks = REGION.marked(text)
        check(len(blocks) == 3 and "loopOf" in blocks[2] and "arcRefusal" in blocks[2],
              "%s: the reader is marked RUN WITHOUT REVIT, in three blocks" % folder)
        rules[folder] = rule(text)
        check("lw < shortest" not in text, "4. %s: no arc is refused for two points closer than the "
              "shortest curve" % folder)
        bare = [at.start() for at in re.finditer(r"Arc\.Create\(a, b", text)
                if not inside_try(text, at.start())]
        check("Arc.Create(a, b" in text and not bare, "4. %s: an arc is made inside a try" % folder)
        cards.append((folder, opened, blocks))
    for folder in (FILLED, FREEFORM):
        rules[folder] = rule(REGION.read(os.path.join(FRAGMENTS, folder, "impl", "any", "fragment.cs")))
    first = rules[CARDS[0][0]]
    for folder in rules:
        check(first is not None and rules[folder] == first,
              "3. THE ARC RULE in %s reads as in every other card" % folder)

    free = REGION.read(os.path.join(FRAGMENTS, FREEFORM, "impl", "any", "fragment.cs"))
    free_blocks = REGION.marked(free)
    check(len(free_blocks) == 2 and "pathArcRefusal" in free_blocks[1] and "noArea" in free_blocks[1],
          "5. %s: its rule is marked RUN WITHOUT REVIT, in two blocks" % FREEFORM)
    check("lw < shortest" not in free and "apart(at, through) < shortest" not in free,
          "4. %s: no arc is refused for two points closer than the shortest curve" % FREEFORM)
    check("var why = arcRefusal(s);" in free and "var why = pathArcRefusal(at, through, end);" in free
          and "noArea(areas[i], spans[i])" in free,
          "5. %s: its loops, its path and its area check use the rule" % FREEFORM)
    check("closeLoop = " in free_blocks[-1] and "closed = closeLoop(segments, at, first);" in free
          and free.count(" + closed);") == 4 and "movedEnds.Add(label + \":\" + closed);" in free,
          "6. %s: a loop's end taken to its first corner is said, in the answer and in a refusal" % FREEFORM)

    if not failures and not ends():
        print("NOT RUN is not a pass (tests/README.md).")
        return 3
    if not failures and not freeform(free_blocks):
        print("NOT RUN is not a pass (tests/README.md).")
        return 3
    out, why = REGION.run(program(cards)) if not failures else (["NOT TRIED"], None)
    if out is None:
        print()
        print("NOT RUN - %s. The text checks above ran; the shapes did not." % why)
        print("NOT RUN is not a pass (tests/README.md).")
        return 3
    if out and out[0] == "BUILD-FAILED":
        check(False, "the marked text compiles and runs on its own")
        for line in out[1:]:
            print("        " + line)
    elif not failures:
        answers = {}
        for line in out:
            parts = line.split("|", 4)
            if len(parts) == 5:
                answers[(parts[0], int(parts[1]), int(parts[2]))] = parts[3:]
        for number, (folder, opened, _) in enumerate(cards):
            for kind, texts in (("LOOP", LOOPS), ("OPEN", OPEN if opened else [])):
                for index, (name, _, accepted, words) in enumerate(texts):
                    got = answers.get((kind, number, index), ["NO ANSWER", ""])
                    right = got[0] == ("ACCEPTED" if accepted else "REFUSED") and words in got[1]
                    check(right, "%s %s: %s - %s%s" % (
                        "1.", folder, name, "accepted" if accepted else "refused",
                        "" if right else " - but it said %s %s" % (got[0], got[1])))
    print()
    print("%d passed, %d failed" % (REGION.passes[0], len(failures)))
    return 1 if failures else 0


if __name__ == "__main__":
    sys.exit(main())
