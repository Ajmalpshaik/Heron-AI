# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Pipe sizes and four settings: what these tools work out before Revit is asked.

    python tests/test_mep_setting_tools.py             # this repository
    python tests/test_mep_setting_tools.py <folder>    # another copy of it

Issues #2330, #2163, #2223, #2224 and #2226.

HOW IT RUNS WITHOUT REVIT
-------------------------
Each fragment marks the lines that touch no Revit type with "RUN ALONE: begin"
and "RUN ALONE: end". This copies them AS THEY ARE into a small console program,
gives them the values they read, and checks the answers. The rest is read as
text: that a refusal stands before the first change, and that what is written is
read back.

WHAT IT CANNOT SEE: Revit itself. Whether Revit keeps a size, takes a type as a
default or stores a viscosity in the units assumed is NEEDS-CHECKING's, and
nothing here says so.

Exit 3 when there is no dotnet to run the C# with - NOT RUN, never a pass.
"""

import os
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

passes = [0]
failures = []


def check(ok, what):
    if ok:
        passes[0] += 1
    else:
        failures.append(what)
    print("  %s  %s" % ("PASS" if ok else "FAIL", what))


def raw(name):
    path = os.path.join(ROOT, "brain", "fragments", name, "impl", "any", "fragment.cs")
    if not os.path.isfile(path):
        return ""
    with open(path, encoding="utf-8") as handle:
        return handle.read()


def code(name):
    """The C# with every // comment line out, so a rule in a comment cannot
    stand in for the code that keeps it."""
    return "\n".join(line for line in raw(name).splitlines()
                     if not line.lstrip().startswith("//"))


def blocks(name):
    """The lines between the markers, each pair as one text."""
    parts = raw(name).split(BEGIN)[1:]
    return [part.split("\n", 1)[1].split(END, 1)[0] for part in parts if END in part]


def in_order(text, *parts):
    at = 0
    for part in parts:
        at = text.find(part, at)
        if at < 0:
            return False
        at += len(part)
    return True


def quoted(text):
    return "@\"" + text.replace('"', '""') + '"'


# ---------------------------------------------------------------- the C# runs
# (card, which marked block, lines before it, what is printed, the answer, shows)
CASES = []

for celsius, viscosity, density, taken, shows in [
        (20, 1.0, 998, True, "water"),
        (100, 0.0123, 0.6, True, "steam - a gas, thin and light"),
        (20, 1.55, 13546, True, "mercury"),
        (-40, 100, 1060, True, "a cold glycol mix"),
        (20, 0.001, 998, False, "water's viscosity in Pa.s"),
        (20, 1.0, 0.998, False, "water's density in g/cm3"),
        (-300, 1.0, 998, False, "colder than absolute zero"),
        (20, 1.0, -998, False, "a density below nothing"),
        (20, 1.0, 998000, False, "a density in g/m3"),
        (10, 0.003, 1040, False, "3 cP typed as 0.003 Pa.s"),
        (0, 0.05, 1060, False, "50 cP of glycol typed as 0.05 Pa.s"),
        (68, 1.0, 62.4, False, "water in degrees F and lb/ft3, read as metric"),
        (95, 0.3, 962, True, "hot water"),
        (20, 0.066, 773, True, "liquid CO2, the thinnest liquid piped")]:
    CASES.append(("create-pipe-fluid", 0, "",
                  'senseless(%r, %r, %r) == null ? "taken" : "refused"' % (float(celsius), viscosity, float(density)),
                  "taken" if taken else "refused", "a fluid row, %s: %s" % (shows, "taken" if taken else "refused")))
for printed, answer, shows in [
        ("blank(0, 0)", "True", "no viscosity and no density: it says nothing of the units"),
        ("blank(0, 1040)", "False", "a density alone is a number to judge"),
        ("water(20, 1.0, 998)", "True", "Water at 20 C as water is"),
        ("water(20, 1000, 998)", "False", "Water with its viscosity 1000 times out"),
        ("water(20, 3.28, 998)", "False", "Water with its viscosity out by feet to metres"),
        ("water(90, 0.31, 965)", "True", "Water when hot is not held to those numbers")]:
    CASES.append(("create-pipe-fluid", 0, "", "(%s).ToString()" % printed, answer, "a row the project holds, " + shows))

for path, full, shows in [
        (r"C:\Standards\Shared.txt", True, "from the drive"),
        ("D:/Standards/Shared.txt", True, "from the drive, the other slash"),
        (r"\\server\standards\Shared.txt", True, "from the server"),
        ("Shared.txt", False, "a name alone"),
        ("C:Shared.txt", False, "a drive with no slash"),
        (r"\Standards\Shared.txt", False, "no drive")]:
    CASES.append(("set-shared-parameter-file", 0, "var asked = %s;" % quoted(path), "fromTheRoot.ToString()",
                  str(full), "a path, %s: %s" % (shows, "full" if full else "not full")))

HEADER = "# This is a Revit shared parameter file.\r\n# Do not edit manually.\r\n*META\tVERSION\tMINVERSION\r\nMETA\t2\t1\r\n"
FILES = {
    "utf16.txt": (HEADER.encode("utf-16"), "True ", "the way Revit writes it, UTF-16"),
    "utf8.txt": (HEADER.encode("utf-8"), "True ", "saved again as UTF-8"),
    "notes.txt": (b"Remember the META lines\r\n", "False ", "a text file with words in it"),
    "empty.txt": (b"", "False ", "a file with nothing in it"),
}

for asked, held, same, shows in [
        ("duct type", "Ducts", True, "'duct type' is Ducts"),
        ("Pipes", "Pipes", True, "'Pipes' is Pipes"),
        ("Pipe Types", "Pipes", True, "'Pipe Types' is Pipes"),
        ("DuctType", "duct", True, "Revit's own DuctType is 'duct'"),
        ("ducts", "Duct Fittings", False, "'ducts' is not Duct Fittings"),
        ("round duct", "Ducts", False, "'round duct' is a family and not the category")]:
    CASES.append(("set-default-type", 0, "", "(word(%s) == word(%s)).ToString()" % (quoted(asked), quoted(held)),
                  str(same), "a category, " + shows))

FEET = "const double MillimetresPerFoot = 304.8; "
for asked, listed, shows in [(47, False, "47 is not"), (50.8, True, "50.8 is"), (50.82, True, "50.82 is 50.8")]:
    CASES.append(("set-mep-size", 0, FEET,
                  "lists(new List<double> { 38.1 / 304.8, 50.8 / 304.8 }, %r / 304.8).ToString()" % asked,
                  str(listed), "a segment with 38.1 and 50.8 mm: %s in its list" % shows))
for asked, answer, shows in [(9.5, "9.525", "9.5 is the 9.525 it lists"), (15.9, "15.875", "15.9 is its 15.875"),
                             (9.525, "9.525", "9.525 is itself"), (12, "0", "12 is none of them")]:
    CASES.append(("set-mep-size", 0, FEET,
                  "Math.Round(listedSize(new List<double> { 9.525 / 304.8, 15.875 / 304.8 }, %r / 304.8) * 304.8, 3)"
                  ".ToString(System.Globalization.CultureInfo.InvariantCulture)" % asked, answer,
                  "the size that is written: " + shows))
RMC = "new List<double> { 16 / 304.8, 21 / 304.8, 27 / 304.8, 35 / 304.8, 41 / 304.8, 53 / 304.8 }"
for asked, answer, shows in [
        (40, "'RMC' has no 40 mm size - its nearest are 35 and 41 mm", "40, between two trade sizes"),
        (12, "'RMC' has no 12 mm size - its nearest is 16 mm", "12, under the smallest"),
        (80, "'RMC' has no 80 mm size - its nearest is 53 mm", "80, over the largest")]:
    CASES.append(("set-mep-size", 0, FEET, 'hasNoSize("RMC", %s, %r / 304.8)' % (RMC, float(asked)), answer,
                  "a conduit standard: " + shows))
TRAYS = "new List<double> { 50 / 304.8, 100 / 304.8, 300 / 304.8, 350 / 304.8 }"
for sizes, asked, ids, answer, shows in [
        (TRAYS, 310, ["7"], "1 cable tray(s) have a width of 310 mm, which Revit keeps, but 'Cable Tray Settings > Size' has "
                            "no 310 mm size - its nearest are 300 and 350 mm: 7", "310 is said, with the nearest two"),
        (TRAYS, 300, ["7"], "", "a size it lists: nothing is said"),
        (TRAYS, 310, [], "", "no tray holds it: nothing is said"),
        ("null", 310, ["7", "8"], "Whether 310 mm is one of the project's cable tray sizes could not be read, so the width of "
                                  "2 cable tray(s) was not checked against them: 7, 8", "the list not read: it says so")]:
    if "traySays = " not in raw("set-mep-size"):
        check(False, "a cable tray, " + shows + " - the card has no such sentence")
        continue
    CASES.append(("set-mep-size", 0, FEET, 'traySays(%s, %r / 304.8, "width", new List<string> { %s })'
                  % (sizes, float(asked), ", ".join('"%s"' % one for one in ids)), answer, "a cable tray, " + shows))
LOST = ("NO FLOW SINCE THE RESIZE: right after it, Revit gives no flow for %s of these runs that had one before: %s. Read their "
        "flow again before anything is sized from it - where there is still none, check the system")
for runs, answer, shows in [
        ([(7, 5, 0), (8, 5, 5), (9, 0, 0)], LOST % (1, "7"), "the one that lost it is named, not one that has it or never had"),
        ([(7, 5, 4)], "", "another flow is not a lost one: nothing is said"),
        ([(7, 5, -1), (8, -1, 0)], "", "a flow that could not be read: nothing is said"),
        ([(n, 5, 0) for n in range(1, 13)], LOST % (12, "1, 2, 3, 4, 5, 6, 7, 8, 9, 10 and 2 more"), "ten are named, the rest counted")]:
    if "flowSays = " not in raw("set-mep-size"):
        check(False, "a flow after the resize, " + shows + " - the card has no such sentence")
        continue
    CASES.append(("set-mep-size", 0, FEET, "flowSays(new List<Tuple<string, double, double>> { %s })"
                  % ", ".join('Tuple.Create("%d", %d.0, %d.0)' % one for one in runs), answer,
                  "a flow after the resize, " + shows))
for width, height, diameter, stop, shows in [
        (400, 250, 0, 0, "400 x 250 goes on"),
        (0, 0, 6, 0, "a 6 mm pipe goes on"),
        (0.4, 0.25, 0, 2, "0.4 x 0.25 - metres - stops the call"),
        (0, 0, 0, 0, "nothing asked is not a wrong unit")]:
    CASES.append(("set-mep-size", 1, FEET + "double width = %r / 304.8, height = %r / 304.8, diameter = %r / 304.8;"
                  % (float(width), float(height), float(diameter)),
                  "tooSmall.Count.ToString()", str(stop), "a size: " + shows))


def program(folder):
    cases = list(CASES)
    for name in sorted(FILES):
        content, answer, shows = FILES[name]
        path = os.path.join(folder, name)
        with open(path, "wb") as handle:
            handle.write(content)
        cases.append(("set-shared-parameter-file", 1, "var asked = %s;" % quoted(path),
                      'hasMeta + " " + notRead', answer,
                      "a file, %s: %s" % (shows, "taken" if answer == "True " else "refused")))
    lines = ["using System;", "using System.Collections.Generic;", "using System.Linq;",
             "static class Program {", "static void Main() {"]
    missing = []
    for number, (card, which, before, printed, _, shows) in enumerate(cases):
        found = blocks(card)
        if len(found) <= which:
            missing.append(shows)
            continue
        lines += ["Run%d();" % number]
    lines.append("}")
    for number, (card, which, before, printed, _, shows) in enumerate(cases):
        found = blocks(card)
        if len(found) > which:
            lines += ["static void Run%d() {" % number, before, found[which],
                      'Console.WriteLine("%d\\t" + (%s));' % (number, printed), "}"]
    lines.append("}")
    return "\n".join(lines), cases, missing


def run():
    dotnet = shutil.which("dotnet")
    if dotnet is None:
        return None
    folder = tempfile.mkdtemp(prefix="heron-settings-")
    try:
        text, cases, missing = program(folder)
        for shows in missing:
            check(False, shows + " - the card has no such lines")
        project = os.path.join(folder, "alone")
        os.makedirs(project)
        with open(os.path.join(project, "Program.cs"), "w", encoding="utf-8") as handle:
            handle.write(text)
        with open(os.path.join(project, "alone.csproj"), "w", encoding="utf-8") as handle:
            handle.write('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType>'
                         '<TargetFramework>net%s</TargetFramework><Nullable>disable</Nullable>'
                         '</PropertyGroup></Project>' % framework(dotnet))
        done = subprocess.run([dotnet, "run", "--project", project], stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                              text=True, encoding="utf-8", errors="replace", timeout=300)
        got = dict(line.split("\t", 1) for line in done.stdout.splitlines() if "\t" in line)
        if done.returncode != 0:
            print(done.stdout[-3000:])
        for number, (_, _, _, _, answer, shows) in enumerate(cases):
            if shows not in missing:
                check(got.get(str(number)) == answer, shows
                      + ("" if got.get(str(number)) == answer else " - answered %r" % got.get(str(number))))
        return True
    finally:
        shutil.rmtree(folder, ignore_errors=True)


def framework(dotnet):
    said = subprocess.run([dotnet, "--version"], stdout=subprocess.PIPE, text=True).stdout.strip()
    return ".".join(said.split(".")[:2])


print("WHAT THE CARDS WORK OUT, RUN")
ran = run()

print("WHAT STANDS BEFORE WHAT, READ")
size = code("set-mep-size")
check(in_order(size, "segmentsOf(element)", "toWrite = listedSize(sizesOf(holder), request.Item3)", "continue;",
               "plan.Add(Tuple.Create(element, held, toWrite,", "attempt.Start()", "parameter.Set(step.Item3)",
               "doc.Regenerate();", "segmentSays(pipe, ", "if (again) attempt.RollBack();", "else attempt.Commit();"),
      "SET_MEP_SIZE asks the segments before the write, and again after it, and rolls the write back (#2330)")
check("Set(step.Item5)" not in size and size.count(".Set(") == 1,
      "    and never writes an old size to put a pipe back - it writes in one place")
check(in_order(size, "element is FlexPipe && request.Item1 == \"diameter\" ? flexNotChecked : null",
               "if (notChecked != null) notChecked.Add(label(element));", "plan.Add(Tuple.Create(element, held, toWrite,",
               "no list to check it against"),
      "    and says a flexible pipe was not checked, when it is written")
check(in_order(size, "element is Conduit && request.Item1 == \"diameter\"", "if (sizes == null) notChecked = standardNotChecked;",
               "toWrite = listedSize(sizes, request.Item3)", "refused.Add(element.Id)",
               "hasNoSize(named, sizes, request.Item3)", "continue;", "plan.Add(Tuple.Create(element, held, toWrite,"),
      "SET_MEP_SIZE refuses a conduit size its standard does not list, before the write (row 5b-2456)")
check(in_order(size, "trayAsked.Add(Tuple.Create(element, held,", "Math.Abs(was - toWrite) <= 1e-9", "parameter.Set(step.Item3)",
               "CableTraySizes.GetCableTraySizes(doc)", "numericValue(holds) - one.Item3", "traySays(traySizes,"),
      "    and sets a cable tray as asked, then looks up the size it holds in the project's list (row 5b-2525)")
check(in_order(size, "var toWrite = request.Item3", "Math.Abs(was - toWrite) <= 1e-9", "continue;", "allAlready = false;",
               "plan.Add(Tuple.Create(element, held, toWrite,"),
      "    and does not write a size the run holds already (row 5b-2457)")
check(in_order(size, "CheckoutStatus.OwnedByOtherUser", "ownerNotRead.Add(", "refused.Add(element.Id)", "continue;",
               "parameter.Set(step.Item3)"),
      "SET_MEP_SIZE leaves out a run another user has borrowed before the write, and says when it could not ask")
check(in_order(size, "joinsBefore[element.Id] = joinsOf(element)", "parameter.Set(step.Item3)", "after < before",
               "joinsNotRead"),
      "SET_MEP_SIZE counts a run's joins before and after, and says when it could not")
check(in_order(size, "flowsBefore = plan.GroupBy(", "attempt.Start()", "parameter.Set(step.Item3)", "doc.Regenerate();",
               "else attempt.Commit();", "flowSays(flowsBefore.Select("),
      "SET_MEP_SIZE reads each run's flow before the first write and again after the last regeneration (row 5b-2529)")
shared = code("set-shared-parameter-file")
check(in_order(shared, "oldFile = doc.Application.SharedParametersFilename", "File.Exists(asked)", "!hasMeta",
               "SharedParametersFilename = asked", "SharedParametersFilename = oldFile",
               "newFile = doc.Application.SharedParametersFilename")
      and "File.Write" not in shared and "Transaction" not in shared,
      "SET_SHARED_PARAMETER_FILE checks the file first, puts the old one back on a failure, and writes no file (#2163)")
check("UNDO DOES NOT TAKE THIS BACK" in shared, "    and says Undo does not take it back")
default = code("set-default-type")
check(in_order(default, "IsDefaultFamilyTypeIdValid", "IsDefaultElementTypeIdValid", "places.Count > 1",
               "attempt.Start()", "place.Item3()", "!after.Equals(wanted.Id)", "attempt.RollBack()"),
      "SET_DEFAULT_TYPE asks Revit where the type belongs, refuses several places, and reads the default back (#2223)")
check("is now " not in default and in_order(default, "attempt.Commit()", "It would become ", "HERON CANNOT KEEP IT YET"),
      "    and never says a default IS set: today's add-in rolls it back (row 5b-2413)")
check(in_order(default, "byId.Count == 1 && !inCategory(byId[0])", "refused = ", "wanted = hits[0]"),
      "    and a type given by id has to be of the category given")
fluid = code("create-pipe-fluid")
check(in_order(fluid, "None is filled in for you", "There is already a fluid called", "There is no fluid called '\" + source",
               "No temperature was given.", "blank(centipoise, density)) continue;", "judged++", "judged == 0",
               "attempt.Start()"),
      "CREATE_PIPE_FLUID refuses what was asked first, each by its own reason, passes over rows of zeros, then judges the units")
check(in_order(fluid, "None is filled in for you", "rowsOf(fluid)", "attempt.Start()", "AddTemperature(",
               "does not read back as given", "attempt.RollBack()"),
      "CREATE_PIPE_FLUID reads every row and the project's own fluids before it makes anything, and reads it back (#2224)")
load = code("load-fabrication-services")
check(in_order(load, "if (reloadFirst)", "info.Disconnects > 0", "config.GetAllServices()", "used.Contains(", "config.UnloadServices(ids)",
               "config.LoadServices(ids)", "attempt.RollBack()", "now.Contains(")
      and "SetConfiguration" not in load,
      "LOAD_FABRICATION_SERVICES reloads only when asked, leaves a service in use, and reads back what is loaded (#2226)")
check(in_order(load, "todo.Count == 0", "attempt.RollBack()", "if (reloaded)", "is not known",
               "notFound > 0 && !reloadFirst", "was NOT reloaded from its source"),
      "    reads the services after the reload, and says when no reload was made or one was taken back")
setup = code("report-fabrication-setup")
check(in_order(setup, "config.HasValidConfiguration()", "try", "GetFabricationConfigurationInfo()", "GetAllUsedServices()",
               "if (valid) throw;", "noneChosen = true;", "one is chosen in Systems > Fabrication"),
      "REPORT_FABRICATION_SETUP answers in words where Revit throws because no configuration is chosen")

print()
print("%d passed, %d failed" % (passes[0], len(failures)))
if failures:
    sys.exit(1)
if ran is None:
    print("NOT RUN: no dotnet here, so the cards' own lines were not run. This is not a pass.")
    sys.exit(3)
sys.exit(0)
