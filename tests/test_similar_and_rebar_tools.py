# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
CREATE_SIMILAR, PLACE_REBAR_BENDING_DETAIL and PLACE_FREE_FORM_REBAR: what they
work out before Revit is asked.

    python tests/test_similar_and_rebar_tools.py             # this repository
    python tests/test_similar_and_rebar_tools.py <folder>    # another copy of it

Issues #2230, #2227 and #2228.

HOW IT RUNS WITHOUT REVIT
-------------------------
Each fragment marks the lines that touch no Revit type with "RUN ALONE: begin"
and "RUN ALONE: end". This copies them AS THEY ARE into a small console program,
one block a case, gives each the values it reads, and checks what it answers.
The rest is read as text: that a refusal stands before the first change, and
that what is made is read back.

WHAT IT CANNOT SEE: Revit itself. Whether a copy keeps its face, where a bending
detail lands and whether Revit bends a bar is NEEDS-CHECKING's, Group UJ.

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
SIMILAR = "create-similar"
DETAIL = "place-rebar-bending-detail"
FREE = "place-free-form-rebar"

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


def block(name):
    """The lines between the markers, as they stand on the card."""
    text = code(name)
    start = text.find(BEGIN)
    stop = text.find(END)
    return text[text.find("\n", start) + 1:stop] if 0 <= start < stop else ""


# ---------------------------------------------------------------- the C# runs
#
# (card, what is printed, the answer or a test of it, what it shows)

HERE = "new double[] { 1000, 2000, 300 }"
JOIN = 'string.Join(" ", '


def says(*words):
    return lambda got: all(word in got for word in words)


def places(text):
    return "placesProblem(placesOf(%s), %s)" % (quoted(text), HERE)


def runs(text):
    return "runsProblem(runsOf(%s), 300)" % quoted(text)


def quoted(text):
    return '"' + text.replace("\\", "\\\\").replace('"', '\\"') + '"'


def chains(*curves):
    """The chains of curves given as ((x, y, z), (x, y, z)), as "0+ 1- | 2+"."""
    ends = ", ".join("new[] { new double[] { %s }, new double[] { %s } }"
                     % (", ".join(map(str, a)), ", ".join(map(str, b))) for a, b in curves)
    return ('((Func<string>)(() => { var c = chainsOf(new List<double[][]> { %s }); return c == null ? problem : '
            'string.Join(" | ", c.Select(b => string.Join(" ", b.Select(l => l.Item1 + (l.Item2 ? "-" : "+"))))); }))()' % ends)


def beside(bar, wide, high, *taken):
    others = ", ".join("new double[] { %s }" % ", ".join(map(str, t)) for t in taken)
    return ('string.Join(" ", beside(new double[] { %s }, %s, %s, new List<double[]> { %s }, 10)'
            '.Select(v => v.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)))'
            % (", ".join(map(str, bar)), wide, high, others))


CASES = [
    # ---- CREATE_SIMILAR
    (SIMILAR, JOIN + 'placesOf("5000,0; 6000.5,-20").Select(p => spot(p)))', "(5000, 0) (6000.5, -20)", "two places are read"),
    (SIMILAR, 'placesOf("5000") == null ? "null" : "read"', "null", "one number is no place"),
    (SIMILAR, 'placesOf("5000,0; here") == null ? "null" : "read"', "null", "one bad place refuses the list"),
    (SIMILAR, 'placesOf(" ; ") == null ? "null" : "read"', "null", "an empty list is no list"),
    (SIMILAR, places("5000,0; 6000,0"), "", "two places of a wall or a family are taken"),
    (SIMILAR, places("5000,0,0"), "", "a height typed 0 is a height not said"),
    (SIMILAR, places("5000,0,300"), "", "the original's own height is taken"),
    (SIMILAR, places("5000,0,2500"), says("2500", "300", "leave the height out"), "another height is refused, not ignored"),
    (SIMILAR, places("1000,2004"), says("where the original already stands"), "the original's own place is refused"),
    (SIMILAR, places("0,0; 2.4,0"), says("2.4 mm apart", "MILLIMETRES"), "places typed in metres are refused"),
    (SIMILAR, places("0,0; 50,0"), "", "two places 50 mm apart are real and pass"),
    (SIMILAR, 'runsOf("0,0; 6000,0 | 0,3000; 6000,3000").Count.ToString()', "2", "two runs are read"),
    (SIMILAR, 'runsOf("0,0; 6000,0; 6000,3000") == null ? "null" : "read"', "null", "three points are no run"),
    (SIMILAR, runs("0,0; 6000,0"), "", "a run of 6 m passes"),
    (SIMILAR, runs("0,0; 60,0"), "", "a run of 60 mm is real and passes"),
    (SIMILAR, runs("0,0; 6,0"), says("6 mm long", "MILLIMETRES"), "a run typed in metres is refused"),
    (SIMILAR, runs("0,0; 6000,0 | 6000,0; 0,0"), says("given twice"), "one run given twice, the other way round, is refused"),
    (SIMILAR, runs("0,0; 6000,0,2500"), says("2500"), "a sloping run is refused"),
    (SIMILAR, 'number("1e12").HasValue ? "read" : "null"', "null", "a number past 100 km is no place"),
    # ---- PLACE_REBAR_BENDING_DETAIL: { across, up, half wide, half high }
    (DETAIL, beside((0, 0, 50, 20), 30, 15), "90 0 30 15", "right of the bar, level with its middle, one gap clear"),
    (DETAIL, beside((0, 0, 50, 20), 30, 15, (90, 0, 30, 15)), "90 -40 30 15", "below a detail that stands there"),
    (DETAIL, beside((0, 0, 50, 20), 30, 15, (90, -40, 30, 15), (90, 0, 30, 15)), "90 -80 30 15",
     "below two of them, whatever order they come in"),
    (DETAIL, beside((0, 0, 50, 20), 30, 15, (400, 0, 30, 15)), "90 0 30 15", "one far off moves nothing"),
    # ---- PLACE_FREE_FORM_REBAR
    (FREE, 'barsOf("0,0,100; 3000,0,100 | 0,0,200; 3000,0,200; 3000,500,900").Select(b => b.Count.ToString())'
     '.Aggregate((a, b) => a + " " + b)', "2 3", "two bars, of two points and of three"),
    (FREE, 'barsOf("0,0; 3000,0") == null ? "null" : "read"', "null", "a point with no height is refused"),
    (FREE, 'barsOf("0,0,100") == null ? "null" : "read"', "null", "one point is no bar"),
    (FREE, chains(((0, 0, 0), (1000, 0, 0)), ((1000, 0, 0), (1000, 500, 0))), "0+ 1+", "two lines that meet are one bar"),
    (FREE, chains(((1000, 0, 0), (1000, 500, 0)), ((1000, 0, 0), (0, 0, 0))), "0- 1+",
     "a line drawn the other way is turned"),
    (FREE, chains(((0, 0, 0), (1000, 0, 0)), ((0, 0, 500), (1000, 0, 500))), "0+ | 1+", "two lines that do not meet are two bars"),
    (FREE, chains(((500, 0, 0), (900, 0, 0)), ((0, 0, 0), (500, 0, 0)), ((900, 0, 0), (900, 0, 400))), "1+ 0+ 2+",
     "a bar starts at its free end, not at the first line picked"),
    (FREE, chains(((0, 0, 0), (100, 0, 0)), ((100, 0, 0), (100, 100, 0)), ((100, 100, 0), (0, 0, 0))), "0+ 1+ 2+",
     "a closed chain is one bar"),
    (FREE, chains(((0, 0, 0), (100, 0, 0)), ((100, 0, 0), (200, 0, 0)), ((100, 0, 0), (100, 100, 0))),
     says("More than two lines meet at (100, 0, 0) mm"), "three lines in one point are refused"),
]


def program():
    lines = ["using System;", "using System.Collections.Generic;", "using System.Linq;", "static class Run {"]
    calls = []
    for index, (card, printed, _, _) in enumerate(CASES):
        lines.append("static string C%d() {\n%s\nreturn (%s) ?? \"\";\n}" % (index, block(card), printed))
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
    work = tempfile.mkdtemp(prefix="heron-similar-rebar-")
    try:
        with open(os.path.join(work, "Check.csproj"), "w", encoding="utf-8") as handle:
            handle.write('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType>'
                         "<TargetFramework>net%s.0</TargetFramework><Nullable>disable</Nullable>"
                         "<ImplicitUsings>disable</ImplicitUsings><NoWarn>CS0219;CS0168;CS8321</NoWarn>"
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


def before(text, first, second, what):
    a, b = text.find(first), text.find(second)
    check(0 <= a < b, what)


def held_back(name):
    card = read(name, "fragment.yaml")
    check(re.search(r"(?m)^heron-status: DRAFT\s*$", card) is not None and "\nproof:" not in card,
          name + ": the card is DRAFT and claims no proof")
    check("Not proven" in card, name + ": and it says it is not proven")
    return card


def as_text():
    print("CREATE_SIMILAR (#2230)")
    held_back(SIMILAR)
    cs = code(SIMILAR)
    write = "step.Start();"
    for text, shows in (("Select the ONE element", "none or several elements"), ("original.ViewSpecific", "what is drawn in one view"),
                        ("in a linked model", "an element in a link"), ("which is not the one being", "one in another design option"),
                        ("original is Panel", "a curtain panel"), ("instance.SuperComponent != null", "a part inside a family"),
                        ("IsInPlace", "an in-place family"), ("IsAdaptiveComponentInstance", "an adaptive component"),
                        ("wallGiven.IsStackedWallMember", "a part of a stacked wall"),
                        ("original is InsulationLiningBase", "insulation"), ("is drawn by its outline", "a floor, a ceiling or a roof"),
                        ("CheckoutStatus.OwnedByOtherUser", "a host another user holds"),
                        ("typeof(Sketch)", "a new length for a wall with an edited profile")):
        before(cs, text, write, "create-similar: %s is refused before anything is made" % shows)
    for text, shows in (("Revit gave it another type", "its type"), ("Revit put it at", "its place"),
                        ("off \" + nameOf(instance.Host)", "its host"), ("compared(made)", "its settings"),
                        ("it would stand in", "another opening in its place"), ("step.RollBack();", "and one that is wrong is put back:")):
        before(cs, write, text, "create-similar: %s read after it is made" % shows)
    before(cs, "alreadyThere(first, last,", write, "create-similar: one that stands there already is found first")
    before(cs, "if (rebuildFailed)", "if (step.HasStarted() && !step.HasEnded()) step.RollBack();",
           "create-similar: a rebuild that failed stops the whole call and leaves nothing out quietly")
    # Group UJ, 2026-12-27: CopyElement gave back the wall alone, both its doors stayed
    # in the copy, and one hung past its end. The model is what is compared.
    before(cs, "before = new HashSet<ElementId>(riders()", "ElementTransformUtils.CopyElement(",
           "create-similar: what may ride along is read from the model before the copy")
    before(cs, "ElementTransformUtils.CopyElement(", "extra = cameWith(made, before)",
           "create-similar: and again after it, so what is new came with it")
    check("before.Contains(e.Id)) return false" in cs, "create-similar: what was there before is never taken out")
    before(cs, "doc.Delete(extra", "still = cameWith(made, before)", "create-similar: it is looked for again after the delete")
    before(cs, "still.Count > 0)", "would not take", "create-similar: and one still there takes the new one back")
    before(cs, "still = cameWith(made, before)", "Curve = Line.CreateBound(first, last)",
           "create-similar: a wall gets its new ends only when its doors are out")
    check(re.search(r"\bids\b[^;]*Contains\(id\)", cs) is None, "create-similar: the ids CopyElement gives back do not decide it")
    before(cs, "wasPinned = made.Pinned", "made.Pinned = true", "create-similar: a pinned copy that got a new line is pinned again")
    check("NOT PINNED, and the original is" in cs, "create-similar: and it says so when Revit will not")
    check("e.IsConnected" in cs and "are NOT CONNECTED to any run" not in cs,
          "create-similar: what it says of connections is read off the new one")
    check("info.IsFixed" in cs and "came along. Delete them" in cs, "create-similar: a sweep put on by hand is told, one of the wall type is not")
    check("came along with" in cs, "create-similar: insulation that came along is told")
    check(cs.count("FindInserts(") == 1 and "GetStackedWallMemberIds()" in cs and "wholeWall(holder) != wall.Id" in cs,
          "create-similar: a stacked wall is one wall, with what stands in every part of it")
    check("apart(inMm(first), inMm(onLineOf(otherAt.Point, wall)))" in cs,
          "create-similar: how near two doors are is measured along the wall, both of them")
    check("BuiltInParameter.ALL_MODEL_MARK, " in cs, "create-similar: a Mark is told and never written")
    check("new ElementId(" not in cs, "create-similar: no element id is built from a number")

    print("PLACE_REBAR_BENDING_DETAIL (#2227)")
    card = held_back(DETAIL)
    cs = code(DETAIL)
    write = "RebarBendingDetail.Create("
    check(re.search(r'(?m)^revit: \["2024", "2025", "2026", "2027"\]', card) is not None,
          "bending detail: offered from Revit 2024, the first release whose API has it")
    for text, shows in (("view.IsTemplate", "a template"), ("Revit puts a bending detail in a plan", "a 3D view, a sheet, a schedule"),
                        ("and Heron makes none", "a model with no type"), ("Say which, by its name", "two types and none named"),
                        ("does not show it", "a bar the view does not show"),
                        ("it has a bending detail in this view already", "a bar that has one"),
                        ("not a bar or a set of bars", "what is no bar")):
        before(cs, text, write, "bending detail: %s is refused before anything is made" % shows)
    for text, shows in (("and not at \" + spot(place)", "its place"), ("hostsOf(made).Contains(bar.Id)", "its bar"),
                        ("Revit gave it another type", "its type"), ("made.OwnerViewId != view.Id", "its view")):
        before(cs, write, text, "bending detail: %s read after it is made" % shows)
    check(re.search(r"(?m)^(?!\s*//).*RebarBendingDetailType\.Create", cs) is None, "bending detail: no type is made")
    check(re.search(r"try\s*\{\s*Func<int, double> length", cs) is not None and "could not be read (" in cs,
          "bending detail: lengths that cannot be read do not put a good detail back")
    points = re.search(r"(?s)- name: points\n(.*?)(?=\n    #|\n    - name:|\n  \w)", card)
    check(points is not None and "optional: true" in points.group(1) and "absent:" not in points.group(1)
          and "points ?? new List<XYZ>()" in cs,
          "bending detail: points left out is an empty list, and no word stands in for it")

    print("PLACE_FREE_FORM_REBAR (#2228)")
    card = held_back(FREE)
    cs = code(FREE)
    write = "Rebar.CreateFreeForm(doc"
    for text, shows in (("No host was given", "no host"), ("Bars go in ONE concrete element", "two hosts"),
                        ("IsValidHost(host)", "a host Revit does not take"), ("Heron works no bar out", "no line and no point"),
                        ("CheckoutStatus.OwnedByOtherUser", "a host another user holds"), ("is a detail line", "a detail line"),
                        ("is nowhere inside the extents", "a bar outside the host"), ("This model has: ", "an unknown bar type")):
        before(cs, text, write, "free-form rebar: %s is refused before anything is made" % shows)
    for text, shows in (("IsRebarFreeForm()", "that it is free form"), ("made.GetHostId() != host.Id", "its host"),
                        ("made.Quantity != barCurves.Count", "its count"), ("ITS ENDS READ", "where it runs")):
        before(cs, write, text, "free-form rebar: %s read after it is made" % shows)
    check("UNCONSTRAINED" in cs and "UNCONSTRAINED" in card, "free-form rebar: the card and the answer both say it is unconstrained")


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
        ok = answer is not None and (wanted(answer) if callable(wanted) else answer == wanted)
        check(ok, card + ": " + (shows if ok else "%s - answered %r" % (shows, answer)))
    as_text()
    print()
    print("%d passed, %d failed" % (passes[0], len(failures)))
    for failure in failures:
        print("  FAILED: " + failure)
    return 1 if failures else 0


if __name__ == "__main__":
    sys.exit(main())
