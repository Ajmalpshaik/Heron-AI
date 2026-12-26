# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   18
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The API-surface checker says NOT RUN when it cannot answer, never FAIL.

    python tests/test_check_api_surface.py

WHY THIS EXISTS
---------------
FRAGMENT-ISSUES row 5b-150. `tools/check-api-surface.py` answers whether every
Revit member Heron calls exists in every release - and every way it could NOT
answer exited 1, the code a missing member uses. Measured on a machine with no
`dotnet`: a FileNotFoundError traceback, exit 1. So a reader could not tell
"Heron calls an API Revit 2020 does not have" from "this machine has no .NET".

WHAT IT PROVES, on any machine, because it hides `dotnet` itself:
  1. With no `dotnet` on PATH the tool exits 3 and says NOT RUN, before it
     builds or fetches anything.
  2. An unknown release is still refused with its own exit code, 2 - the
     argument question is answered first.
  3. change-evidence records a gate that exits 3 as NOT RUN, not FAIL.
  4. `tools/check-compile.py` says the same for the same cause - row 5b-1183.
     It printed "FAIL  no .NET SDK on this machine" and exited 1, the one of
     the three compile tools that still read like a failure.
  5. In both tools --help prints the help and an unknown flag is refused, and
     nothing is built (issue #2205). Asked with no `dotnet`, so the code
     before the fix, which began every release, reads as exit 3 here.
"""

import importlib.util
import io
import os
import subprocess
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TOOL = os.path.join(ROOT, "tools", "check-api-surface.py")

for _stream in (sys.stdout, sys.stderr):
    try:
        _stream.reconfigure(encoding="utf-8", errors="replace")
    except AttributeError:
        pass

FAILURES = []


def check(condition, what):
    print("  %s  %s" % ("ok  " if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def without_dotnet(*args):
    """The tool run with a PATH that holds no `dotnet` - an empty folder."""
    empty = tempfile.mkdtemp(prefix="heron-nodotnet-")
    env = dict(os.environ, PATH=empty)
    out = subprocess.run([sys.executable, TOOL] + list(args), cwd=ROOT, env=env,
                         capture_output=True, text=True, encoding="utf-8",
                         errors="replace", timeout=120)
    os.rmdir(empty)
    return out.returncode, out.stdout + out.stderr


def main():
    print("1. No .NET is NOT RUN, exit 3 - not a failure, not a traceback")
    code, said = without_dotnet("2020")
    check(code == 3, "exit 3 with no dotnet on PATH (got %s)" % code)
    check("NOT RUN" in said and "dotnet" in said,
          "and it says NOT RUN, naming what is missing")
    check("Traceback" not in said, "no traceback")
    check("Building" not in said and "Fetching" not in said,
          "asked before it builds or fetches anything")

    print()
    print("2. An unknown release is still refused first, with its own code")
    code, said = without_dotnet("1999")
    check(code == 2 and "1999" in said, "exit 2 for a release Heron does not know (got %s)" % code)

    print()
    print("2b. The releases are the one shared list, not a copy (PROPOSALS F2)")
    spec = importlib.util.spec_from_file_location(
        "heron_api_surface_releases", os.path.join(ROOT, "tools", "check-api-surface.py"))
    surface = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(surface)
    sys.path.insert(0, os.path.join(ROOT, "brain"))
    import heron_dotnet as NET
    check(surface.ALL_VERSIONS is NET.RELEASES,
          "check-api-surface.py's ALL_VERSIONS IS heron_dotnet.RELEASES, the list "
          "check-compile.py reads - not an equal copy that can drift")

    print()
    print("3. change-evidence records a gate's exit 3 as NOT RUN")
    spec = importlib.util.spec_from_file_location(
        "heron_change_evidence_api", os.path.join(ROOT, "tools", "change-evidence.py"))
    evidence = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(evidence)
    real = evidence.run
    evidence.run = lambda cmd, timeout=1800: (3, "NOT RUN - no dotnet")
    try:
        got = evidence.gate_results(["check-api-surface"])["check-api-surface"]["result"]
    finally:
        evidence.run = real
    check(got == evidence.NOT_RUN, "a gate that exits 3 is NOT RUN (got %s)" % got)

    print()
    print("4. check-compile.py: no .NET SDK is NOT RUN, exit 3 (row 5b-1183)")
    compiler = os.path.join(ROOT, "tools", "check-compile.py")
    empty = tempfile.mkdtemp(prefix="heron-nodotnet-")
    try:
        def compile_without_dotnet(*args):
            out = subprocess.run([sys.executable, compiler] + list(args), cwd=ROOT,
                                 env=dict(os.environ, PATH=empty), capture_output=True,
                                 text=True, encoding="utf-8", errors="replace",
                                 timeout=120)
            return out.returncode, out.stdout + out.stderr

        code, said = compile_without_dotnet("2020")
        check(code == 3, "exit 3 with no dotnet on PATH (got %s)" % code)
        check("NOT RUN" in said and ".NET SDK" in said,
              "and it says NOT RUN, naming what is missing")
        check("FAIL" not in said, "the word FAIL is not printed for a machine with no compiler")
        check("Traceback" not in said, "no traceback")
        check("Compiling with" not in said and "Revit 2020" not in said,
              "asked before anything is built")
        code, said = compile_without_dotnet("1999")
        check(code == 2 and "1999" in said,
              "an unknown release is still refused first, exit 2 (got %s)" % code)

        print()
        print("5. --help is help, and an unknown flag is refused (issue #2205)")
        for name, ask in (("check-compile.py", compile_without_dotnet),
                          ("check-api-surface.py", without_dotnet)):
            for flag in ("--help", "-h"):
                code, said = ask(flag)
                check(code == 0 and "python tools/%s" % name in said,
                      "%s %s prints how to use it, exit 0 (got %s)" % (name, flag, code))
            code, said = ask("--anything", "2020")
            check(code == 2 and "--anything" in said,
                  "%s refuses a flag it does not have, naming it, exit 2 (got %s)"
                  % (name, code))
    finally:
        os.rmdir(empty)
    evidence.run = lambda cmd, timeout=1800: (3, "NOT RUN - no .NET SDK")
    try:
        got = evidence.gate_results(["check-compile"])["check-compile"]["result"]
    finally:
        evidence.run = real
    check(got == evidence.NOT_RUN,
          "and change-evidence records check-compile's exit 3 as NOT RUN (got %s)" % got)
    workflow = io.open(os.path.join(ROOT, ".github", "workflows", "gates.yml"),
                       encoding="utf-8").read()
    step = workflow[workflow.find("python tools/check-compile.py"):]
    check('if [ "$status" -ne 0 ]; then' in step[:900],
          "CI's compile job still fails on any non-zero code, so a 3 there is a red build")

    print()
    if FAILURES:
        print("FAILED  %d check(s)" % len(FAILURES))
        return 1
    print("PASSED  a machine that cannot answer says so, and never reads as a defect")
    return 0


if __name__ == "__main__":
    sys.exit(main())
