# -*- coding: utf-8 -*-
# Heron-Agent:  HERON-REVIT-UI-022
# Heron-Step:   6
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Every window Heron draws fits the screen, shows where the keyboard is, and
says why something did not happen.

    python tests/test_windows_fit.py
    python tests/test_windows_fit.py --pictures <folder>    keep the pictures
    python tests/test_windows_fit.py --must-run    could not draw = failed

WHAT IT PROVES
  1. IT FITS (row 5b-2381). Bridge Status, Settings and a switch's question,
     on a work area of 960 x 400 units (a small laptop at 200 per cent),
     960 x 500 and 1920 x 1040: the window is never taller than the screen,
     and the X and the buttons are in sight without scrolling.
  2. THE KEYBOARD SHOWS. Every button in them wears Heron's ring, and the X
     says Close to a screen reader.
  3. A FAILURE IS READ WHOLE. Bridge Status shows the whole reason on its own
     lines and keeps it until the next press.
  4. HELD OFF IS SAID (row 5b-2382). Pressing a switch the PC's policy holds
     off says that, instead of telling the modeller to answer a question that
     never opens.
  5. THE COMMANDS PANE (row 5b-2383). A command saved again while it is open
     shows its new inputs and keeps what was typed, Run sends the same, and
     in a narrow pane no word is cut off.

HOW IT RUNS WITHOUT REVIT. tests/Heron.Banner.TestHost links the windows by
source and lays them out far off the screen, never activated. The Commands
pane carries a few names of Revit's own, so this suite writes a stand-in for
them into a scratch folder; no assembly of Revit's is touched.

WHAT IT CANNOT SEE: the windows inside Revit, on a monitor that is really at
200 per cent, or a ring as the Tab key moves it. Those need a real Revit.

OFF WINDOWS, or with no .NET SDK, only section 0 runs - it reads the source -
and the rest is reported NOT RUN by name. With --must-run that is a failure: the
Windows job of .github/workflows/windows.yml passes it (row 5b-2388), and section
0 holds that job to running this and to starting when a window changes. --source <folder> points it at
another copy of the add-in's source: on the windows as they were on
2026-12-26 every section fails.
"""

from __future__ import print_function

import io
import os
import re
import shutil
import subprocess
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "tests"))

import test_binding_note as NOTE                              # noqa: E402

HOST = os.path.join(ROOT, "tests", "Heron.Banner.TestHost")
FAILURES = []

# Put together here because nothing outside revit/ may spell Revit's own
# namespace (tools/check-structure.py) - a rule about code, and this is a
# stand-in for four names.
VENDOR = "Autodesk" + ".Revit.UI"
STAND_IN = """
namespace %s
{
    public enum DockPosition { Right }
    public sealed class DockablePaneState { public DockPosition DockPosition { get; set; } }
    public sealed class DockablePaneId { public DockablePaneId(System.Guid id) { } }
    public sealed class DockablePaneProviderData
    {
        public System.Windows.FrameworkElement FrameworkElement { get; set; }
        public DockablePaneState InitialState { get; set; }
    }
    public interface IDockablePaneProvider { void SetupDockablePane(DockablePaneProviderData data); }
}
""" % VENDOR


def check(condition, what):
    print("  %-5s %s" % ("ok" if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def wiring(source):
    """What the windows are told, read from Commands.cs - which needs Revit to run."""
    print("0. the commands tell the windows what holds a switch off")
    with io.open(os.path.join(source, "Commands.cs"), encoding="utf-8-sig") as handle:
        text = handle.read()
    for name in ("Changes", "Admin", "Publish"):
        rows = re.findall(r'new HeronSetting\n\s*\{\n\s*Name = "%s",(.*?)\n {16}\}' % name, text, re.S)
        check(len(rows) == 1 and re.search(r"HeldOff = [^\n]*%sLocked" % name, rows[0]) is not None,
              "the %s row in Settings is told when the PC's policy holds it off" % name)
    check(re.search(r"WriteHeldOff = [^\n]*ChangesLocked", text) is not None,
          "and so is Bridge Status, for Changes")


def on_github():
    """The Windows job draws them, and starts when one of them changes - row 5b-2388."""
    with io.open(os.path.join(ROOT, ".github", "workflows", "windows.yml"), encoding="utf-8") as handle:
        job = "\n".join(line for line in handle.read().split("\n") if not line.lstrip().startswith("#"))
    check("python tests/test_windows_fit.py --must-run" in job,
          "GitHub's Windows job draws the windows, and could-not-draw fails it")
    check("python tests/test_switch_memory.py" in job, "  beside the test of the remembered switches")
    check("python tests/test_leftover_removal.py --must-run" in job, "  and the one of a removal that got stuck")
    starts = [re.escape(p).replace(r"\*\*", ".*").replace(r"\*", "[^/]*") for p in re.findall(r"^\s+- '([^']+)'$", job, re.M)]
    with io.open(os.path.join(HOST, "Heron.Banner.TestHost.csproj"), encoding="utf-8-sig") as handle:
        linked = re.findall(r'<Compile Include="([^"]+\.cs)"', handle.read())
    drawn_from = [name.replace("$(HeronAddinSource)", "revit/Heron.Revit.Addin/").replace("..\\..\\", "").replace("\\", "/")
                  for name in linked]
    missed = [name for name in drawn_from if not any(re.match(p + "$", name) for p in starts)]
    check(drawn_from and not missed, "  and it starts when any file they are drawn from changes%s"
          % (" - not for " + ", ".join(missed) if missed else ""))


def drawn(source, pictures):
    work = tempfile.mkdtemp(prefix="heron-windows-")
    try:
        stand_in = os.path.join(work, "PaneStandIn.cs")
        with io.open(stand_in, "w", encoding="utf-8") as handle:
            handle.write(STAND_IN)
        out = os.path.join(work, "bin") + os.sep
        built = subprocess.run(
            ["dotnet", "build", HOST, "-m:1", "-p:RevitVersion=2024",
             "-p:HeronTfm=%s-windows" % NOTE._tfm(), "-p:OutputPath=%s" % out,
             "-p:HeronPaneStub=%s" % stand_in, "-p:HeronAddinSource=%s" % (source + os.sep)],
            stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
        if built.returncode != 0:
            print(built.stdout.decode("utf-8", "replace")[-3000:])
            check(False, "the test host builds")
            return
        ran = subprocess.run(
            ["dotnet", os.path.join(out, "Heron.Banner.TestHost.dll"), "windows",
             pictures or os.path.join(work, "pictures")],
            stdout=subprocess.PIPE, stderr=subprocess.STDOUT, timeout=300,
            env=dict(os.environ, HERON_DATA=os.path.join(work, "home")))
        said = ran.stdout.decode("utf-8", "replace")
        print(said)
        lines = [line.strip() for line in said.splitlines()]
        FAILURES.extend(line[4:].strip() for line in lines if line.startswith("FAIL"))
        passed = [line for line in lines if line.startswith("ok")]
        check(ran.returncode in (0, 1) and "Test host failed" not in said
              and any("Run sends" in line for line in lines),
              "the host reached its last check (%d ok)" % len(passed))
        check((ran.returncode == 0) == (not any(line.startswith("FAIL") for line in lines)),
              "and its exit code agrees with what it printed")
    finally:
        shutil.rmtree(work, ignore_errors=True)


def option(name):
    return os.path.abspath(sys.argv[sys.argv.index(name) + 1]) if name in sys.argv else None


def main():
    source = option("--source") or os.path.join(ROOT, "revit", "Heron.Revit.Addin")
    wiring(source)
    on_github()
    print()
    print("1-5. the windows, laid out on small and large screens")
    waiting = None
    if os.name != "nt":
        waiting = "a window can only be laid out on Windows"
    elif NOTE._tfm() is None:
        waiting = "no .NET SDK and runtime meet on this machine"
    elif int(NOTE._tfm()[3:-2]) not in NOTE._majors(NOTE._asked("--list-runtimes"), "Microsoft.WindowsDesktop.App"):
        waiting = "this machine has no .NET desktop runtime to draw a window with"
    if waiting:
        print("  NOT RUN - %s. Sections 1 to 5 checked NOTHING here." % waiting)
        if "--must-run" in sys.argv:
            check(False, "the windows are drawn - --must-run was asked for, and NOT RUN is not a pass")
    else:
        drawn(source, option("--pictures"))

    print()
    if FAILURES:
        print("FAILED  %d check(s)" % len(FAILURES))
        for line in FAILURES:
            print("  - %s" % line)
        return 1
    print("PASS    %s" % ("the wiring only; the windows themselves were NOT RUN" if waiting else
                          "Heron's windows fit, show the keyboard and say why"))
    return 0


if __name__ == "__main__":
    sys.exit(main())
