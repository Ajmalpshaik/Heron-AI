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
CASES.append(wall_ends("none", 2) + ("", "create-wall, noJoinAt none is the same as left out"))
for said, built, count, answer, shows in [
        ("start", "1, 2", 3, "start", "the run's first wall was not built, so its start is named"),
        ("both", "1", 3, "start and end", "neither outer wall was built, so both ends are named"),
        ("both", "0, 1, 2", 3, "", "every wall built: nothing to name"),
        ("end", "0, 2", 3, "", "a missing wall in the middle has no end that was asked for"),
        ("all", "0", 2, "", "every end of every wall that was built is closed")]:
    case("create-wall", 'string problem = null; string noJoinAt = %s;' % quoted(said),
         "endsNotThere(new HashSet<int> { %s }, %d)" % (built, count), answer, "create-wall, noJoinAt %s: %s" % (said, shows))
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

def says(*words):
    return lambda got: all(word in got for word in words)


# CREATE_OPENING, a floor's outline (row 5b-2546). In feet, with Revit 2024's own two
# tolerances: 0.78 mm for a line and 0.16 mm for one point.
for corners, answer, shows in [
        ("0,0 1000,0 1000,1000 0,1000", "//4", "four corners are four"),
        ("0,0 1000,0 1000,1000 0,1000 0,0", "//4", "a last corner on the first is dropped in silence"),
        ("0,0 1000,0 1000,1000 0,1000 0.1,0", "//4", "and so is one 0.1 mm off, one point to Revit"),
        ("0,0 1000,0 1000,1000 0,1000 0.5,0", says("/The outline's last corner was written at 0.5,0,0, 0.5 mm from the first corner",
                                                   "so it was taken to the first corner/4"), "one 0.5 mm off is dropped and said"),
        ("0,0 1000,0 1000,1000 0,1000 0.9,0", "//5", "one 0.9 mm off is a corner of its own"),
        ("0,0 1000,0 1000,0 0,1000", says("Boundary points 2 and 3 are in the same place (1000,0,0 and 1000,0,0)", "/4"),
         "two in one place in the middle are refused, and which two is said"),
        ("0,0 1000,0 0.5,0", says("has 2 corners", "/The outline's last corner"), "two corners left are refused, and why there are two"),
        ("0,0 ? 1000,1000", says("Boundary point 2 could not be read"), "a point not read is named")]:
    case("create-opening", "double startX = 10, startY = 0, centreX = 0, centreY = 0, radius = 10, turn = 1, length = 20;",
         'string.Join("/", outlineOf(%s.Split(\' \').Select(p => p == "?" ? null : (p + ",0").Split(\',\')'
         '.Select(v => double.Parse(v, inv) / 304.8).ToArray()).ToList(), 0.00256026455729167, 0.0005233832795))' % quoted(corners),
         answer, "create-opening, a floor: " + shows)

for own, along, limit, answer, shows in [
        ("4240", 4236, 5000, "Revit's Length 4240 mm, 4236 mm along its points", "a flex that follows its points: the two lengths, no more"),
        ("5028", 4236, 5000, says("Revit's Length 5028 mm, 4236 mm along its points", "THE FLEX IS FOLDED", "OVER the 5000 mm limit"),
         "a folded one, over the limit by its own length"),
        ("127", 3000, 5000, lambda got: "THE FLEX IS FOLDED" in got and "OVER" not in got, "a stub of a straight run is said too"),
        ("4500", 4236, 0, "Revit's Length 4500 mm, 4236 mm along its points", "less than a tenth apart, and no limit given"),
        ("double.NaN", 4236, 5000, "Revit's Length was NOT READ, 4236 mm along its points", "a Length not read is said")]:
    case("create-mep-runs", "", "flexLengthSaid(%s, %d, %d)" % (own, along, limit), answer, "create-mep-runs, a flex: " + shows)
for owns, answer, shows in [
        ("4240, 4240", "every run is within the 5000 mm limit by Revit's own Length", "both within"),
        ("4240, 5028", "1 run(s) are OVER the 5000 mm limit by Revit's own Length", "one over"),
        ("4240, double.NaN", "1 run(s) could not be checked against the 5000 mm limit by Revit's own Length", "one not read")]:
    case("create-mep-runs", "", "flexLimitSaid(new[] { %s }.Select(own => flexLengthSaid(own, 4236, 5000)).ToList(), 5000)" % owns,
         answer, "create-mep-runs, the limit: " + shows)

case("place-hosted-family", "", "stillWrong(true, 1, 0, 0)",
     "0 with the wrong To Room, 1 with no room at the point given for it", "place-hosted-family: a window is not said to swing")
case("place-hosted-family", "", "stillWrong(false, 1, 2, 3)", "1 swinging into the wrong room, 2 hinged at the wrong jamb, "
     "3 with the wrong To Room", "place-hosted-family: a door's words are as before")
case("place-hosted-family", "", 'windowRooms(new List<string> { "point 2 - To Room is \'Hall\', not \'Office\'" })',
     "A window's To Room is asked for with toRoomAt, and is not as asked on 1: point 2 - To Room is 'Hall', not 'Office'",
     "place-hosted-family: a window whose To Room is another is named in one line")
case("place-hosted-family", "", "windowRooms(new List<string>())", "", "place-hosted-family: and none is no line")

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
        ("A,A", "03,04", 2, "ok", "two rooms may share a name"),
        ("Office; Store; Pantry", "", 2, "refused", "three names with semicolons are three, more than two points")]:
    case("place-rooms", "", 'labelProblem(commaList(%s), commaList(%s), %d, new HashSet<string> { "07" }, "rooms") '
         '== null ? "ok" : "refused"' % (quoted(names), quoted(numbers), count), answer, "place-rooms: " + shows)

for typed, answer, shows in [
        ("Office; Store; Pantry", "Office|Store|Pantry", "names with a semicolon between them are parted there"),
        ("Store, cold; Office", "Store, cold|Office", "and then a name may hold a comma"),
        ("Store, cold;", "Store, cold", "one name with a comma is one name when a semicolon follows it"),
        ("Office;;Store", "Office||Store", "an empty one in the middle keeps its place"),
        ("Office,,Store", "Office||Store", "without a semicolon a comma parts them, as before"),
        ("STORE", "STORE", "one name for one point stays one name"),
        ("none", "", "none is no name")]:
    case("place-rooms", "", 'string.Join("|", commaList(%s))' % quoted(typed), answer, "place-rooms, a list: " + shows)

for names, numbers, count, answer, shows in [
        ("Office", "S1;S2;S3", "0, 1, 2", "No name was given for point(s) 2, 3, so Revit's own stands there",
         "fewer names than points: the points without one are said"),
        ("Office,,Store", "S1", "0, 1, 2", "No name was given for point(s) 2, so Revit's own stands there. "
         "No number was given for point(s) 2, 3, so Revit's own stands there", "names and numbers each, a gap in the middle too"),
        ("", "S1,S2", "0, 1", "", "no names at all were not asked for, so nothing is said"),
        ("A,B", "", "0, 1", "", "a name for every point: nothing to say"),
        ("Office", "", "0, 2", "No name was given for point(s) 3, so Revit's own stands there",
         "a point Revit refused is not among those without a name"),
        ("Office", "", "0", "", "and nothing is said when it was the only one without")]:
    case("place-rooms", "", 'notGiven(commaList(%s), commaList(%s), new List<int> { %s })' % (quoted(names), quoted(numbers), count),
         answer, "place-rooms: " + shows)

for numbers, unread, answer, shows in [
        ("01,02", '"02", "09"', "refused", "a number on a space whose phase could not be read is not passed in silence"),
        ("01,02", '"09"', "ok", "a number none of them has is free, whatever their phase")]:
    case("place-rooms", "", 'unsureProblem(commaList(%s), new HashSet<string> { %s }, "spaces") == null ? "ok" : "refused"'
         % (quoted(numbers), unread), answer, "place-rooms: " + shows)

# MOVE_WALL_ENDS: a straight wall of 4000 along X from 0,0, one the other way
# round, and a quarter circle of radius 1000 about 0,0 from 1000,0 to 0,1000.
WALLS = """
var straight = new double[] { 0, 0, 0, 1, 0, 4000 };
var slant = new double[] { 0, 0, 0, 0.6, 0.8, 1000 };
var quarter = new double[] { 1, 0, 0, 1000, 0, 1, Math.PI * 500 };
var clockwise = new double[] { 1, 0, 0, 1000, Math.PI / 2, -1, Math.PI * 500 };
Func<double, string> r = v => (Math.Round(v, 1) + 0.0).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
Func<double[], string> goes = g => g == null ? "none" : g[0] < 0 ? "either" : (g[0] == 0 ? "start " : "end ") + r(g[1]);
Func<double[], string> line = p => string.Join(" ", p.Skip(1).Select(r));
""".strip()


def to(path, edge, which):
    """Where a wall's end goes when it is trimmed or extended to `edge`."""
    return ("goes(endFor(%s, crossings(%s, new double[] { %s }).Select(m => m[0]), %s, 100))"
            % (path, path, edge, quoted(which)))


def cut(path, end, along, turned, x, atTheEnd=""):
    """Which wall ends on what goes: one wall, id "a", 100 thick half, that ended at x on the X axis."""
    return ('string.Join(" ", endsOnWhatGoes(%s, pathAfter(%s, %d, %s, %s), new Dictionary<string, double[]> '
            '{ { "a", new double[] { %s, 0, 100 } } }, new HashSet<string> { %s }))'
            % (path, path, end, along, turned, x, atTheEnd))


def kept(end, aim, p0, p1):
    """A straight wall swung to `aim`: the number Revit reads at each end of its new line."""
    stays, goes = ("k[4]", "k[5]") if end == 1 else ("k[5]", "k[4]")
    return ("((Func<double[], string>)(k => { Func<double, string> at = p => r(k[0] + k[2] * p) + \",\" + r(k[1] + k[3] * p) "
            "+ \" at \" + r(p); return \"stays \" + at(%s) + \", goes \" + at(%s); }))"
            "(keepsItsNumber(pathAfter(straight, %d, 0, new double[] { %s }), %d, %d, %d))"
            % (stays, goes, end, aim, end, p0, p1))


def ends(printed, wanted, shows):
    case("move-wall-ends", WALLS, printed, wanted, "move-wall-ends: " + shows)


for printed, wanted, shows in [
        ('lengthAsked("5000", 4000).ToString()', "5000", "a number is the new length"),
        ('lengthAsked("+500", 4000).ToString()', "4500", "+500 is longer by 500"),
        ('lengthAsked("-300", 4000).ToString()', "3700", "-300 is shorter by 300"),
        ('lengthAsked("4 m", 4000).HasValue.ToString()', "False", "4 m is not a length in digits"),
        ('(pointOf("6000") == null) + " " + string.Join("/", pointOf("6000, 2500,0"))', "True 6000/2500",
         "a point is two or three numbers, its height not used"),
        ('goes(endFor(straight, new[] { 6000.0 }, "nearest", 100))', "end 6000", "past the end: the end moves"),
        ('goes(endFor(straight, new[] { -500.0 }, "nearest", 100))', "start -500", "before the start: the start moves"),
        ('goes(endFor(straight, new[] { 3000.0 }, "start", 100))', "start 3000", "the end asked for moves, not the nearer one"),
        ('goes(endFor(straight, new[] { 2000.0 }, "nearest", 100))', "either", "the middle belongs to neither end"),
        ('goes(endFor(straight, new[] { 4100.0 }, "start", 100))', "none", "the start cannot go past the end"),
        (to("straight", "0, 5000, -100, 0, 1, 50", "nearest"), "end 5000",
         "extended to a line drawn short of it"),
        (to("straight", "0, 1000, -100, 0.6, 0.8, 50", "nearest"), "start 1075", "trimmed at a slanted line"),
        (to("straight", "0, 0, 900, 1, 0, 4000", "nearest"), "none", "a line beside it is never met"),
        (to("slant", "0, 0, 1600, 1, 0, 10", "nearest"), "end 2000", "a slanted wall is measured along itself"),
        (to("straight", "1, 5000, 0, 500, 0, 1, Math.PI * 1000", "nearest"), "end 4500",
         "an arc is met at the nearer of its two places"),
        (to("straight", "1, 5000, 0, 500, 0, 1, 100", "nearest"), "end 5500",
         "an arc is met only where it is drawn"),
        ('r(stationOf(quarter, 0, 1000)[0]) + " " + r(stationOf(quarter, 0, -1000)[0])', "1570.8 -1570.8",
         "round an arc, before its start is below nothing"),
        ('string.Join(" ", placeAt(clockwise, Math.PI * 500).Select(r))', "1000 0", "an arc drawn clockwise runs clockwise"),
        (to("quarter", "0, 0, 0, -1, 0, 10", "end"), "end 3141.6", "an arc is carried on round to the line"),
        (to("quarter", "1, -1000, 0, 1000, 0, 1, Math.PI * 2000", "end"), "end 2094.4",
         "an arc is carried on round to another circle"),
        # A wall of 6000 cut to 4000, and what ended on it: 200 thick, its end
        # on this wall's line at 5000, at 4050 and at 2000.
        ('string.Join(" ", new[] { 5000.0, 4050, 2000 }.Select(x => standsFree(new double[] { 0, 0, 0, 1, 0, 6000 }, '
         'straight, x, 0, 100)))', "True False False",
         "a partition in the part that is cut off stands free, one at the new end or before it does not"),
        ('standsFree(straight, new double[] { 0, 0, 0, 1, 0, 6000 }, 4000, 0, 100).ToString()', "False",
         "a wall at the old end still meets it when it is made longer"),
        ('standsFree(new double[] { 0, 0, 0, 1, 0, 4000 }, new double[] { 0, 0, 0, 0.6, 0.8, 4000 }, 3000, 0, 100).ToString()',
         "True", "a partition is left standing when the wall is swung away from it"),
        ('standsFree(quarter, new double[] { 1, 0, 0, 1000, 0, 1, 500 }, 0, 1000, 50).ToString()', "True",
         "and so is one on the part of an arc that is cut off"),
        ('r(bearingOf(slant)) + " " + r(bearingOf(new double[] { 0, 0, 0, 0, -1, 10 }))', "53.1 270",
         "the way a wall runs, in degrees round from X"),
        ('r(swungBy(new double[] { 0, 0, 0, 1, 0, 9 }, new double[] { 0, 0, 0, Math.Cos(-0.1), Math.Sin(-0.1), 9 }))', "5.7",
         "a swing through 0 degrees is the small angle, not the long way round"),
        # The line a wall will follow, worked out before it is changed.
        ('line(pathAfter(straight, 1, 6000, null)) + " | " + line(pathAfter(straight, 0, -500, null))',
         "0 0 1 0 6000 | -500 0 1 0 4500", "a longer wall runs from the end that stays"),
        ('line(pathAfter(straight, 1, 0, new double[] { 3000, 4000 })) + " | " + line(pathAfter(straight, 0, 0, new double[] { 4000, 3000 }))',
         "0 0 0.6 0.8 5000 | 4000 3000 0 -1 3000", "a wall swung round runs from its start to its end as before"),
        ('r(placeAt(pathAfter(quarter, 1, Math.PI * 250, null), 0)[0]) + " " + r(placeAt(pathAfter(quarter, 0, Math.PI * 250, null), 0)[0]) '
         '+ " " + r(lengthOf(pathAfter(clockwise, 0, Math.PI * 250, null)))', "1000 707.1 785.4", "and so does an arc"),
        # WHAT WAS MEASURED IN REVIT 2024 ON 2026-12-27 (Group UF). A wall of
        # 6000 cut to 4000: a partition at 5000 stopped the whole call, one at
        # 2000 stayed. A wall made longer, or swung with nothing on it, is kept.
        (cut("straight", 1, 3000, "null", "3500"), "a", "a partition on the piece that goes is found before the wall is touched"),
        (cut("straight", 1, 3000, "null", "2000"), "", "one on the piece that stays is not"),
        (cut("straight", 1, 6000, "null", "3500"), "", "nor is any when the wall is made longer"),
        (cut("straight", 0, 1000, "null", "500"), "a", "cut from the start, the piece at the start goes"),
        (cut("straight", 1, 0, "new double[] { 0, 4000 }", "3000"), "a", "a partition on a wall that swings away from it is found too"),
        (cut("straight", 1, 0, "new double[] { 0, 4000 }", "0"), "", "a wall at the end that stays is not"),
        (cut("straight", 1, 3000, "null", "4000", '"a"'), "",
         "the wall at the corner that moves is not one of them: Revit says that one after the change"),
        # The door stood 500 from a start whose own number had become 500, and
        # came out 1000 from it: the end that stays has to keep its number.
        (kept(1, "3000, 4000", 500, 4500), "stays 0,0 at 500, goes 3000,4000 at 5500", "a wall swung by its end keeps the number at its start"),
        (kept(1, "3000, 4000", 0, 4000), "stays 0,0 at 0, goes 3000,4000 at 5000", "a wall that starts at 0 still does"),
        (kept(0, "4000, 3000", 500, 4500), "stays 4000,0 at 4500, goes 4000,3000 at 1500", "swung by its start, the number at its end")]:
    ends(printed, wanted, shows)

# EDIT_FLOOR_BOUNDARY: an outline as typed, and what is wrong with it.
def area(text):
    """How many edges an outline has and its square metres, or why it is none."""
    return ("((Func<List<double[]>, string>)(loop => loop == null ? outlineWhy : loop.Count + \" edges, \" + (areaOf(cornersOf(loop)) "
            "/ 1000000.0).ToString(\"0.00\", System.Globalization.CultureInfo.InvariantCulture)))(loopOf(%s))" % quoted(text))


def faults(outer, inner):
    return ("setWhy(cornersOf(loopOf(%s)), %s.Split('|').Where(t => t.Length > 0).Select(t => cornersOf(loopOf(t))).ToList())"
            % (quoted(outer), quoted(inner)))


def small(outer, inner=""):
    """Whether an outline is too small to be meant: "", metres, small or hole."""
    return ("((Func<string, string>)(why => why == \"\" ? \"\" : why.StartsWith(\"Hole\") ? \"hole\" : why.Contains(\"looks like METRES\") "
            "? \"metres\" : \"small\"))(sizeWhy(cornersOf(loopOf(%s)), %s.Split('|').Where(t => t.Length > 0)"
            ".Select(t => cornersOf(loopOf(t))).ToList()))" % (quoted(outer), quoted(inner)))


SQUARE = "0,0; 6000,0; 6000,4000; 0,4000"
for printed, wanted, shows in [
        (area(SQUARE), "4 edges, 24.00", "four corners close themselves"),
        (area(SQUARE + "; 0,0"), "4 edges, 24.00", "the first corner typed again adds no edge"),
        (area("0,0,2700; 6000,0,2700; 6000,4000,2700"), "3 edges, 12.00", "a height is taken and not used"),
        (area("0,0; 6000,0; arc 7000,1000 6000,2000; 0,2000"), "4 edges, 13.57", "a curved edge bulges out"),
        (area("0,0; 6000,0; arc 5000,1000 6000,2000; 0,2000"), "4 edges, 10.43", "or in"),
        (area("circle 3000,2000 1500"), "2 edges, 7.06", "a circle"),
        (area("0,0; 6000,0") + ".Substring(0, 24)", "An outline needs three c", "two corners are not an outline"),
        (area("0,0; 6 m,0; 0,4000") + ".Substring(0, 24)", '"6 m,0" is not a point -', "a unit typed is refused"),
        (area("0,0; arc 3000,0 6000,0; 0,4000") + '.Contains("is not an arc").ToString()', "True", "a flat arc is refused"),
        (faults(SQUARE, ""), "", "a plain outline has no fault"),
        (faults("0,0; 6000,4000; 6000,0; 0,4000", ""), "The outline crosses or touches itself", "a bow tie"),
        (faults("0,0; 6000,0; 3000,0; 3000,4000", ""), "The outline crosses or touches itself", "an edge doubling back"),
        (faults(SQUARE, "circle 3000,2000 300|1000,1000; 1500,1000; 1500,1500"), "", "two holes inside"),
        (faults(SQUARE, "circle 6000,2000 300"), "Hole 1 is not wholly inside the outline", "a hole over the edge"),
        (faults(SQUARE, "circle 9000,2000 300"), "Hole 1 is not wholly inside the outline", "a hole outside"),
        (faults(SQUARE, "circle 3000,2000 900|circle 3000,2000 300"), "Holes 1 and 2 meet", "a hole in a hole"),
        (small("0,0; 6,0; 6,4; 0,4"), "metres", "an outline typed in metres is refused, and said to look like it"),
        (small("circle 3,2 1.5"), "metres", "so is a circle in metres"),
        (small("circle 3000,2000 149"), "metres", "a circle 298 across is too small"),
        (small("circle 3000,2000 150"), "", "one of 300 is not"),
        (small("0,0; 900,0; 900,150; 0,150"), "", "a threshold of 900 by 150 is a real floor"),
        (small("0,0; 150,0; 150,900; 0,900"), "", "and so is one of 150 by 900"),
        (small("0,0; 299,0; 299,299; 0,299"), "metres", "299 by 299 is refused"),
        (small("0,0; 300,0; 300,299; 0,299"), "", "300 one way is enough"),
        (small("0,0; 6000,0; 6000,3950; 5950,4000; 0,4000"), "", "a 50 chamfer is a real edge"),
        (small("0,0; 6000,0; 6000,4000; 3050,4000; 3050,3950; 3000,3950; 3000,4000; 0,4000"), "", "so is a 50 notch"),
        (small(SQUARE, "circle 3000,2000 20"), "", "a hole of 40 is a real hole"),
        (small(SQUARE, "1000,1000; 1003,1000; 1003,1002; 1000,1002"), "hole", "a hole of 3 by 2 is not")]:
    case("edit-floor-boundary", "", printed, wanted, "edit-floor-boundary: " + shows)


# A reference elevation's mark: a new one's arrow is up the plan.
for look, wanted, shows in [
        ("0, 1", "0", "a view that looks up the plan needs no turn"),
        ("-1, 0", "90", "one that looks left: a quarter turn anti-clockwise"),
        ("1, 0", "-90", "one that looks right: a quarter turn clockwise"),
        ("0, -1", "180", "one that looks down the plan: half a turn, never -180"),
        ("1, 1", "-45", "one that looks along a slope: that slope"),
        ("0, 0", "none", "one that looks straight down has no way along the plan")]:
    case("create-reference-view", "", '(arrowTurn(%s) is double t ? Math.Round(t, 6).ToString(inv) : "none")' % look,
         wanted, "create-reference-view: " + shows)
for said, wanted, shows in [
        ("This view cannot be referenced by elevations.\\r\\nParameter name: viewIdToReference",
         "This view cannot be referenced by elevations", "the name of an argument is left out"),
        ("This view cannot be referenced by elevations. (Parameter 'viewIdToReference')",
         "This view cannot be referenced by elevations", "and as Revit 2025 and later write it"),
        ("the new elevation mark has no free side", "the new elevation mark has no free side",
         "a sentence without one is passed on whole")]:
    case("create-reference-view", "", 'plainWords("%s")' % said, wanted, "create-reference-view: " + shows)


# A roof by extrusion: Revit 2024 took a profile that crosses itself. Points in
# millimetres; "arc" before a point makes the edge to it an arc.
def profile_of(typed):
    ends, mids = [], []
    for piece in typed.split(";"):
        piece = piece.strip()
        if ends:
            mids.append("new double[] { 0, 0 }" if piece.startswith("arc ") else "null")
        ends.append("new double[] { %s }" % piece.replace("arc ", ""))
    return ("meetsItself(new List<double[]> { %s }, new List<double[]> { %s }, 0.5, p => p[0] + \",\" + p[1])"
            % (", ".join(ends), ", ".join(mids)))


for typed, wanted, shows in [
        ("0,0; 6000,2000; 6000,0; 0,2000", says("crosses itself", "edge 1, from 0,0 to 6000,2000", "edge 3, from 6000,0 to 0,2000"),
         "edges 1 and 3 cross, and both are named"),
        ("0,0; 3000,1000; 6000,2000; 6000,0; 3000,1000; 0,2000", says("touches itself", "corner 5, at 3000,1000", "edge 1"),
         "crossing through a typed corner is refused, naming the corner"),
        ("0,0; 6000,0; 3000,0; 3000,2000", says("goes back over itself", "edge 2", "edge 1"),
         "an edge folding back on the one before is refused"),
        ("0,0; 3000,0; -1000,0", says("goes back over itself"), "and one that folds back past where the first began"),
        ("0,0; 6000,0; 6000,2000; 3000,0", says("touches itself", "corner 4", "edge 1"), "an end that lands on an edge is refused"),
        ("0,0; 6000,0; 6000,2000; 3000,0.4", says("touches itself"), "and one 0.4 mm short of it"),
        ("0,0; 6000,0; 6000,2000; 3000,0.6", "", "one 0.6 mm short of it is left alone"),
        ("0,0; 6000,2000; 12000,0", "", "a gable is not refused"),
        ("0,0; 6000,2000; 12000,0; 18000,2000", "", "nor a zigzag"),
        ("0,0; 3000,0; 6000,0", "", "nor two edges in line that go on the same way"),
        ("0,0; 6000,0; 7000,-1000; 7000,1000", "", "nor edges that would cross only if they were longer"),
        ("0,0; 0,3000; 6000,5000; 12000,3000; 12000,0", "", "nor a roof with upright sides"),
        ("0,0; arc 6000,2000; 6000,0; arc 0,2000", "", "whether an arc crosses is left to Revit")]:
    case("create-extrusion-roof", "", profile_of(typed), wanted, "create-extrusion-roof: " + shows)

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

    before(cs, "var outline = outlineOf(", "doc.Create.NewOpening(host, profile", "a floor's outline is read before it is cut")

    print("CREATE_MEP_RUNS and PLACE_HOSTED_FAMILY (rows 5b-2816, 5b-2814)")
    held_back("create-mep-runs", 9)
    cs = code("create-mep-runs")
    before(cs, "if (startMeets != null && liesOn(startMeets.Owner, points[points.Count - 1]))",
           "startAim = startMeets.CoordinateSystem.BasisZ", "a flex end is not aimed at what the run's last end lies on too")
    before(cs, "if (endMeets != null && liesOn(endMeets.Owner, points[0]))",
           "endAim = endMeets.CoordinateSystem.BasisZ", "nor its last end at what its first lies on")
    before(cs, "BuiltInParameter.CURVE_ELEM_LENGTH", "flexLengths.Add(", "Revit's own Length is read before it is said")
    held_back("place-hosted-family", 9)
    cs = code("place-hosted-family")
    check("stillWrong(isWindow, wrongRoom.Count" in cs and "findings.Add(windowRooms(" in cs, "the window's words are the ones given")

    print("CREATE_EXTRUSION_ROOF and CREATE_EDGE_SWEEPS")
    held_back("create-extrusion-roof", 3)
    cs = code("create-extrusion-roof")
    before(cs, "problem = \"The profile ends where it starts", "problem = meetsItself(points, through, halfMillimetre, said);",
           "a closed profile keeps its own answer, given first")
    before(cs, "problem = meetsItself(points, through, halfMillimetre, said);", "drawn = doc.Create.NewReferencePlane(",
           "a profile that crosses itself is refused before a plane is drawn")
    card = held_back("create-edge-sweeps", 3)
    check("- name: refused" in card and "var refused = refusal;" in code("create-edge-sweeps"),
          "a type name the project has not got is said as a refusal")

    print("REPLACE_MATERIAL (#2187)")
    held_back("disallow-join", 4)
    cs = code("disallow-join")
    before(cs, "if (pinned && element.GroupId != null", "wasPinned.Add(element.Id);",
           "disallow-join: a wall in a group is refused before its pin is touched or listed")
    before(cs, "ungroup it (UNGROUP_ELEMENTS) and run this again\");", "element.Pinned = false;",
           "disallow-join: and its reason ends there, with none of Revit's words about a pin")
    card = held_back("replace-material", 6)
    cs = code("replace-material")
    check("- name: refused" in card and "refused = \"leaveOut could not be read as asked: \"" in cs
          and "findings.Add(refused);" in cs, "a leaveOut that is not found is said as a refusal")
    before(cs, "if (sameMaterial || leaveOutWhy.Count > 0) break;", "host.SetCompoundStructure(structure)",
           "a leaveOut that is not found stops the swap before the first change")
    before(cs, "leftOut.Contains(typeElement.Id)) { leftOutElements++; continue; }", "SetCompoundStructure(structure)",
           "a type left out is passed over before its layers are read")
    check("- name: leftOut" in card, "the card provides `leftOut`")
    before(cs, "if (leftOut.Contains(element.Id)) { leftOutElements++; continue; }", "SetCompoundStructure(structure)",
           "a type handed in itself and named in leaveOut is passed over too")

    print("PLACE_ROOMS (#2189)")
    card = held_back("place-rooms", 8)
    cs = code("place-rooms")
    check("- name: notNamed" in card and "notNamed = notGiven(nameList, numberList," in cs
          and cs.count("placedFrom[i] = made.Id;") == 2,
          "points that got no name or number are said in an output of their own")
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
        check("catch (Exception failed) when (onEach && " in cs and "wallStep.RollBack();" in cs,
              name + ": one wall that fails is put back alone, and with one wall the failure still stops the call")
        check("var wallStep = onEach ? new SubTransaction(doc) : null;" in cs,
              name + ": one wall runs with no step of its own, as it was proved")
    cs = code("set-curtain-panel-type")
    last = cs[cs.find("catch (Exception failed) when (onEach && "):]
    before(last, "chosen = 0;", "finally", "set-curtain-panel-type: the panels chosen on a wall put back leave the total")
    check("wallsSkipped" in cs, "set-curtain-panel-type: a wall whose panels were all skipped is counted apart from one with nothing to change")

    print("A REBUILD THAT FAILS STOPS THE WHOLE CALL")
    for name in ("add-curtain-grid-lines", "set-curtain-panel-type", "move-wall-ends"):
        cs = code(name)
        rebuilds = [m.end() for m in re.finditer(r"(?m)^(?!\s*//).*doc\.Regenerate\(\);", cs)]
        check(rebuilds and all("rebuildFailed = true;" in cs[at:at + 260] for at in rebuilds),
              name + ": every rebuild that fails is marked as one")
        loop = re.findall(r"catch \(Exception failed\) when \(([^\n]*)\)\n", cs)
        check(len(loop) == 1 and "!rebuildFailed" in loop[0] and "RegenerationFailedException" in loop[0],
              name + ": and goes past the catch that leaves one wall out")
        check("every wall" in read(name, "fragment.yaml").split("contract:")[0],
              name + ": the card says an error at the end takes every wall back")
    before(code("add-curtain-grid-lines"), "requestWhy = refused;", "wallStep.Start();",
           "add-curtain-grid-lines: a request that cannot be read is refused before any wall is touched")

    print("MOVE_WALL_ENDS (#2178, #2229)")
    held_back("move-wall-ends", 2)
    cs = code("move-wall-ends")
    write = "location.Curve = fresh;"
    for text, shows in (("wall.Pinned", "a pinned wall"), ("wall.GroupId", "a wall in a group"),
                        ("CheckoutStatus.OwnedByOtherUser", "a wall held by another user"),
                        ("wall.IsStackedWallMember", "a part of a stacked wall"),
                        ("DesignOption.GetActiveDesignOptionId", "a wall in another design option"),
                        ("wall.IsStackedWall)", "a stacked wall"),
                        ("typeof(Sketch)", "a wall with an edited profile"),
                        ("it would lose", "a wall that would lose a door"),
                        ("wall.CurtainGrid != null", "a curtain wall"),
                        (".Concat(hangs)", "a wall that would lose what hangs on it"),
                        ("step.Start();", "nothing before its own step is open, so it")):
        before(cs, text, write, "move-wall-ends: " + shows + " is left out before the change")
    for text, shows in (("the end that had to stay came out at", "the end that stays"),
                        ("Revit left its end at", "the end that moves"), ("in it moved from", "every door and window"),
                        ("moved with it", "the walls round it"), ("standsFree(path, newPath", "a wall that ended on it"), ("step.RollBack();", "and what is wrong is put back:")):
        before(cs, write, text, "move-wall-ends: " + shows + " read again after the change")
    before(cs, "metAt[other.Id] =", write, "move-wall-ends: a wall that ends in its middle is written down before the change")
    before(cs, "watch(edgeElement)", write, "move-wall-ends: and so is the wall it is trimmed to")
    before(cs, "wall.GroupId != ElementId.InvalidElementId", "wall.Pinned",
           "move-wall-ends: a wall in a group is said to be in one - Revit reads it as pinned too")
    before(cs, "endsOnWhatGoes(path, after, metAt", write,
           "move-wall-ends: a wall that ends on the piece that goes stops the change before it is made")
    before(cs, "keepsItsNumber(after, end, location.Curve.GetEndParameter(0), location.Curve.GetEndParameter(1))", write,
           "move-wall-ends: a wall that is swung keeps the number at the end that stays")
    before(cs, "var heldThere = joinedAt(location, end, wall.Id)", write,
           "move-wall-ends: what is joined at the end that moves is written down before the change")
    before(cs, "Revit left its end at", "DISALLOW_JOIN (allowJoin false, whichEnd ",
           "move-wall-ends: an end Revit puts back is told with the walls that hold it and how to let go")
    check("could not be read" in cs, "move-wall-ends: a thing whose place was not read is said to be not read")
    check("new ElementId(" not in cs, "move-wall-ends: no element id is built from a number")

    print("EDIT_FLOOR_BOUNDARY (#2179)")
    card = held_back("edit-floor-boundary", 2)
    cs = code("edit-floor-boundary")
    before(cs, "host.GroupId != ElementId.InvalidElementId", "host.Pinned",
           "edit-floor-boundary: a floor in a group is said to be in one - Revit reads it as pinned too")
    write = "doc.Delete(going);"
    for text, shows in (("setWhy(cornersOf(outer)", "an outline that crosses itself"), ("host.Pinned", "a pinned floor"),
                        ("host.GroupId", "a floor in a group"), ("CheckoutStatus.OwnedByOtherUser", "a floor held by another user"),
                        ("slopes or has shape points", "a floor that slopes"),
                        ("outside.Count > 0", "a light that would hang outside")):
        before(cs, text, write, "edit-floor-boundary: " + shows + " is refused before a line goes")
    before(cs, "outlineWhy = sizeWhy(", "setWhy(cornersOf(outer)", "edit-floor-boundary: its size is looked at before its shape")
    before(cs, write, "still has the outline it had", "edit-floor-boundary: an outline Revit rolled back is not said to be changed")
    check("= spanOf(host);" in cs and "= spanOf(after);" in cs, "edit-floor-boundary: the span direction is read before and after")
    check("Pick Walls" in cs, "edit-floor-boundary: the answer says the new edges follow no wall")
    before(cs, write, "throw new InvalidOperationException(label", "edit-floor-boundary: what reads back wrong is thrown, so all of it is put back")
    check(not re.search(r"(?m)^(?!\s*//).*HostObjectUtils", cs),
          "edit-floor-boundary: whether it slopes is read off its faces, not off a call that throws for a basic ceiling")
    check("if (scope.IsActive) scope.Cancel();" in cs, "edit-floor-boundary: a sketch that failed is not left open")
    check(re.search(r'(?m)^revit: \["2022"', card) is not None and "name: editScopeFailures" in card,
          "edit-floor-boundary: offered from 2022, where Revit has sketch editing")
    # Version 3 names one of Revit's own categories; that is no number.
    check("new ElementId(" not in cs.replace("new ElementId(BuiltInCategory.", ""),
          "edit-floor-boundary: no element id is built from a number")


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
