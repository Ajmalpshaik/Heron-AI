# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The wall, floor, opening and room tools: what they work out before Revit is asked.

    python tests/test_wall_floor_room_tools.py             # this repository
    python tests/test_wall_floor_room_tools.py <folder>    # another copy of it

Issues #2171, #2173, #2178, #2179, #2187, #2189, #2190, #2193 and #2229.

HOW IT RUNS WITHOUT REVIT
-------------------------
Each fragment marks the lines that touch no Revit type with "RUN ALONE: begin"
and "RUN ALONE: end". This copies them AS THEY ARE into a small console program,
one block a card, gives each the values it reads, and checks what it answers.
The rest is read as text: that a refusal stands before the first change, and
that what is written is read back.

WHAT IT CANNOT SEE: Revit itself. Whether Revit keeps a wall end, cuts a curved
wall or takes a new floor outline is NEEDS-CHECKING's, and nothing here says so.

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
FRAGMENTS = os.path.join(ROOT, "brain", "fragments")
BEGIN = "// ---- RUN ALONE: begin"
END = "// ---- RUN ALONE: end"

passes = [0]
failures = []


def check(ok, what):
    if ok:
        passes[0] += 1
        print("  PASS  " + what)
    else:
        failures.append(what)
        print("  FAIL  " + what)


def read(*parts):
    path = os.path.join(FRAGMENTS, *parts)
    if not os.path.isfile(path):
        return ""
    with open(path, encoding="utf-8") as handle:
        return handle.read()


def code(name):
    return read(name, "impl", "any", "fragment.cs")


def blocks(name):
    """The lines between the markers, in order, as one text."""
    text, out, at = code(name), [], 0
    while True:
        start = text.find(BEGIN, at)
        if start < 0:
            return "\n".join(out)
        start = text.find("\n", start) + 1
        stop = text.find(END, start)
        if stop < 0:
            return "\n".join(out)
        out.append(text[start:stop])
        at = stop + len(END)


def quoted(text):
    return '"' + text.replace("\\", "\\\\").replace('"', '\\"') + '"'


# ---------------------------------------------------------------- the C# runs
#
# A case is (card, what is set before its lines, what is printed after them,
# the answer expected or a test of it, what it shows).

CASES = []


def case(card, before, printed, wanted, shows):
    CASES.append((card, before, printed, wanted, shows))


def wall_ends(value, pieces):
    """Which ends of a run of `pieces` walls are closed, as "0s 0e 1s ..."."""
    return ("create-wall", 'string problem = null; string noJoinAt = %s;' % quoted(value),
            'problem ?? string.Join(" ", Enumerable.Range(0, %d).SelectMany(i => new[] { 0, 1 }'
            '.Where(e => closedAt(i, %d, e)).Select(e => i + (e == 0 ? "s" : "e"))))' % (pieces, pieces))


for said, count, answer, shows in [
        ("", 3, "", "left out: no end of any wall is closed"),
        ("all", 2, "0s 0e 1s 1e", '"all": every end of every wall'),
        ("both", 3, "0s 2e", '"both": the two outer ends of the run and no corner inside it'),
        ("Both ends", 1, "0s 0e", '"Both ends" on one wall: its two ends'),
        ("start", 3, "0s", '"start": the first end only'),
        (" END ", 3, "2e", '"end": the last end only')]:
    CASES.append(wall_ends(said, count) + (answer, "create-wall, noJoinAt " + shows))
CASES.append(wall_ends("sideways", 2) + (lambda got: "none of them" in got and "sideways" in got,
                                         "create-wall, noJoinAt: a word it does not know is a refusal"))

for typed, answer, shows in [
        ("352516", "id", "digits are an id"),
        ("41c16617-a24b-4ed3-b55b-58bf57411e75-000428e0", "unique", "a unique id is one"),
        ("12, 13", lambda got: "more than one" in got, "two ids are refused as two"),
        ("wall", lambda got: "not an element id" in got, "a name is refused"),
        ("-5", lambda got: "not an element id" in got, "a minus is refused")]:
    case("create-opening", "double startX = 10, startY = 0, centreX = 0, centreY = 0, "
         "radius = 10, turn = 1, length = 20;", "idKind(%s)" % quoted(typed), answer,
         "create-opening, hostId: " + shows)

for turn, x, y, answer, shows in [
        (1, 0.0, 10.0, "15.708 0.000", "a quarter round an anticlockwise wall is a quarter of its circle"),
        (-1, 0.0, -10.0, "15.708 0.000", "a quarter round a clockwise wall is the same"),
        (1, 9.99, -0.5, "-0.500 0.003", "a point just before the start is before it, not a turn round"),
        (1, 0.0, 11.0, "15.708 1.000", "a point off the curve says how far off")]:
    case("create-opening", "double startX = 10, startY = 0, centreX = 0, centreY = 0, radius = 10, turn = %d, "
         "length = 20;" % turn,
         'string.Join(" ", onArc(%r, %r).Select(v => v.ToString("0.000", inv)))' % (x, y), answer,
         "create-opening, a curved wall: " + shows)
case("create-opening", "double startX = 13, startY = 7, centreX = 3, centreY = 7, radius = 10, turn = -1, length = 25;",
     'string.Join(" ", new[] { 0.0, 3, 12, 25 }.Select(t => { var p = arcAt(t); var q = onArc(p[0], p[1]); '
     'return Math.Abs(Math.Round(q[0], 3)).ToString("0.000", inv) + "/" + Math.Abs(q[1]).ToString("0.000", inv); }))',
     "0.000/0.000 3.000/0.000 12.000/0.000 25.000/0.000",
     "create-opening, a curved wall: a distance put on the curve reads back as that distance")

for typed, answer, shows in [
        ("", "", "left out asks for nothing"),
        ("none", "", "none asks for nothing"),
        ("352516, 352517", "id:352516 id:352517", "the ids Revit names, commas between"),
        ("352516;352517", "id:352516 id:352517", "the ids with a semicolon"),
        ("Brick, 200 mm; Block 100", "name:Brick, 200 mm name:Block 100", "a type's name keeps its commas"),
        ("352516; Block 100", "id:352516 name:Block 100", "an id and a name together")]:
    case("replace-material", "", 'string.Join(" ", leftOutWords(%s).Select(w => w[0] + ":" + w[1]))' % quoted(typed),
         answer, "replace-material, leaveOut: " + shows)

for names, numbers, count, answer, shows in [
        ("STORE", "01", 1, "ok", "one name and one number for one point"),
        ("Office,,Store", "S1,S2,S3", 3, "ok", "an empty name in the middle is not a fault"),
        ("", "1,2,3", 2, "refused", "more numbers than points"),
        ("A,B", "", 1, "refused", "more names than points"),
        ("", "02,02", 2, "refused", "one number typed twice"),
        ("", "03,07", 2, "refused", "a number another room already has"),
        ("A,A", "03,04", 2, "ok", "two rooms may share a name")]:
    case("place-rooms", "", 'labelProblem(commaList(%s), commaList(%s), %d, new HashSet<string> { "07" }, "rooms") '
         '== null ? "ok" : "refused"' % (quoted(names), quoted(numbers), count), answer, "place-rooms: " + shows)


def program():
    lines = ["using System;", "using System.Collections.Generic;", "using System.Linq;", "using System.Text;",
             "static class Run {", "static System.Globalization.CultureInfo inv = "
             "System.Globalization.CultureInfo.InvariantCulture;"]
    calls = []
    for index, (card, before, printed, _, _) in enumerate(CASES):
        body = blocks(card)
        lines.append("static string C%d() {\n%s\n%s\nreturn (%s) ?? \"\";\n}" % (index, before, body, printed))
        calls.append("try { Console.WriteLine(\"CASE|%d|\" + C%d().Replace(\"\\n\", \" \")); } catch (Exception e) "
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
    work = tempfile.mkdtemp(prefix="heron-wall-floor-room-")
    try:
        with open(os.path.join(work, "Check.csproj"), "w", encoding="utf-8") as handle:
            handle.write('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType>'
                         "<TargetFramework>net%s.0</TargetFramework><Nullable>disable</Nullable>"
                         "<ImplicitUsings>disable</ImplicitUsings><NoWarn>CS0219;CS0168;CS8321</NoWarn>"
                         "</PropertyGroup></Project>" % version.split(".")[0])
        with open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as handle:
            handle.write(source)
        done = subprocess.run(["dotnet", "run", "--project", work, "-nologo"], stdout=subprocess.PIPE,
                              stderr=subprocess.STDOUT, universal_newlines=True, encoding="utf-8",
                              errors="replace")
        if done.returncode != 0:
            return ["BUILD-FAILED"] + [line for line in done.stdout.splitlines() if "error" in line][:25], None
        return done.stdout.splitlines(), None
    finally:
        shutil.rmtree(work, ignore_errors=True)


# ------------------------------------------------------------ read as text


def before(text, first, second, what):
    a, b = text.find(first), text.find(second)
    check(0 <= a < b, what)


def held_back(name, version):
    card = read(name, "fragment.yaml")
    found = re.search(r"(?m)^version: (\d+)\s*$", card)
    check(re.search(r"(?m)^heron-status: DRAFT\s*$", card) is not None and found is not None
          and int(found.group(1)) >= version, "%s: the card is DRAFT at version %d or later" % (name, version))
    return card


def as_text():
    print("CREATE_WALL (#2173)")
    held_back("create-wall", 5)
    cs = code("create-wall")
    before(cs, "WallUtils.DisallowWallJoinAtEnd(wall, e)", "WallUtils.IsWallJoinAllowedAtEnd(wall, e)",
           "each closed end is read back")
    check("doc.Delete(wall.Id)" in cs, "a wall whose end Revit would not close is taken away again")
    check("Regenerate" not in cs, "nothing makes Revit work the join out before the end is closed")

    print("CREATE_OPENING (#2193, #2171)")
    held_back("create-opening", 7)
    cs = code("create-opening")
    before(cs, "if (hostIdWhy != null)", "doc.Create.NewOpening(", "a wrong hostId is refused before anything is cut")
    check("candidate.Id.ToString() == hostIdSaid" in cs and "new ElementId((int" not in cs and "new ElementId((long" not in cs,
          "the id is matched as text; none is built from a number (D-05)")
    check("has not been checked" not in cs.replace("\"\n            + \"", ""),
          "a wall along an arc is no longer refused unchecked")

    print("REPLACE_MATERIAL (#2187)")
    card = held_back("replace-material", 5)
    cs = code("replace-material")
    before(cs, "if (sameMaterial || leaveOutWhy.Count > 0) break;", "host.SetCompoundStructure(structure)",
           "a leaveOut that is not found stops the swap before the first change")
    before(cs, "leftOut.Contains(typeElement.Id)) { leftOutElements++; continue; }", "SetCompoundStructure(structure)",
           "a type left out is passed over before its layers are read")
    check("- name: leftOut" in card, "the card provides `leftOut`")

    print("PLACE_ROOMS (#2189)")
    card = held_back("place-rooms", 7)
    cs = code("place-rooms")
    before(cs, "labelWhy = labelProblem(", "doc.Create.NewRoom(level, where)",
           "names and numbers are checked before the first room is placed")
    check("else if (!wantAreas && !atPoints && (nameList.Count > 0 || numberList.Count > 0))" in cs,
          "names without points are still refused for rooms and spaces")
    check(cs.count("did not take the number") == 2 and cs.count("did not take the name") == 2,
          "a name or number that does not read back undoes the call, for areas and for rooms")

    print("ADD_CURTAIN_GRID_LINES and SET_CURTAIN_PANEL_TYPE (#2190)")
    for name, write in (("add-curtain-grid-lines", "grid.AddGridLine(isU, through, false)"),
                        ("set-curtain-panel-type", "changing.ChangePanelType(cellNow, newType)")):
        card = held_back(name, 2)
        cs = code(name)
        check('- name: sameOnEach' in card and 'absent: "false"' in card,
              name + ": the same on each has to be asked for")
        check("- name: eachWall" in card, name + ": one line of result a wall is provided")
        before(cs, "wallStep.Start();", write, name + ": a wall's own step opens before its first change")
        check("catch (Exception failed) when (onEach)" in cs and "wallStep.RollBack();" in cs,
              name + ": one wall that fails is put back alone, and with one wall the failure still stops the call")
        check("var wallStep = onEach ? new SubTransaction(doc) : null;" in cs,
              name + ": one wall runs with no step of its own, as it was proved")
    before(code("add-curtain-grid-lines"), "requestWhy = refused;", "wallStep.Start();",
           "add-curtain-grid-lines: a request that cannot be read is refused before any wall is touched")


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
    for index, (_, _, _, wanted, shows) in enumerate(CASES):
        answer = got.get(index)
        ok = answer is not None and (wanted(answer) if callable(wanted) else answer == wanted)
        check(ok, shows if ok else "%s - answered %r" % (shows, answer))
    as_text()
    print()
    print("%d passed, %d failed" % (passes[0], len(failures)))
    for failure in failures:
        print("  FAILED: " + failure)
    return 1 if failures else 0


if __name__ == "__main__":
    sys.exit(main())
