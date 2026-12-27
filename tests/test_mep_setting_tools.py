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
        (20, 1.0, 998000, False, "a density in g/m3")]:
    CASES.append(("create-pipe-fluid", 0, "",
                  'senseless(%r, %r, %r) == null ? "taken" : "refused"' % (float(celsius), viscosity, float(density)),
                  "taken" if taken else "refused", "a fluid row, %s: %s" % (shows, "taken" if taken else "refused")))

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
check(in_order(size, "segmentsOf(element)", "lists(sizesOf(segment), request.Item3)", "continue;",
               "parameter.Set(request.Item3)", "doc.Regenerate();", "segmentSays(pipe, kept)", "held.Set(pendingWas[i])"),
      "SET_MEP_SIZE asks the segments before the write, and again after it, and puts the old size back (#2330)")
check(in_order(size, "CheckoutStatus.OwnedByOtherUser", "ownerNotRead.Add(", "refused.Add(element.Id)", "continue;",
               "parameter.Set(request.Item3)"),
      "SET_MEP_SIZE leaves out a run another user has borrowed before the write, and says when it could not ask")
check(in_order(size, "joinsBefore[element.Id] = joinsOf(element)", "parameter.Set(request.Item3)", "after < before",
               "joinsNotRead"),
      "SET_MEP_SIZE counts a run's joins before and after, and says when it could not")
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
fluid = code("create-pipe-fluid")
check(in_order(fluid, "None is filled in for you", "rowsOf(fluid)", "attempt.Start()", "AddTemperature(",
               "does not read back as given", "attempt.RollBack()"),
      "CREATE_PIPE_FLUID reads every row and the project's own fluids before it makes anything, and reads it back (#2224)")
load = code("load-fabrication-services")
check(in_order(load, "used.Contains(", "if (reloadFirst)", "info.Disconnects > 0", "config.UnloadServices(ids)",
               "config.LoadServices(ids)", "attempt.RollBack()", "now.Contains(")
      and "SetConfiguration" not in load,
      "LOAD_FABRICATION_SERVICES reloads only when asked, leaves a service in use, and reads back what is loaded (#2226)")

print()
print("%d passed, %d failed" % (passes[0], len(failures)))
if failures:
    sys.exit(1)
if ran is None:
    print("NOT RUN: no dotnet here, so the cards' own lines were not run. This is not a pass.")
    sys.exit(3)
sys.exit(0)
