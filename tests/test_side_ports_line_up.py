#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A valve with a drain port is told whether its two run ends line up.

    python tests/test_side_ports_line_up.py             # this repository
    python tests/test_side_ports_line_up.py <folder>    # another copy of it

WHY THIS EXISTS
---------------
Row 5b-2632. CHECK_FAMILY_STANDARDS asked it only of a family with exactly two run
connectors. One with a trim or a drain port got no line at all: not a pass, not a
fault, and not "not checked".

HOW, AND WHAT IT CANNOT SAY
---------------------------
The lines that ask it are lifted out of the card's own file and run on small
connectors of this test's own. What Revit gives for a real family is NEEDS-CHECKING
Group VY. Exits 3 when .NET is absent or cannot build here, which is NOT a pass.
"""

import importlib.util
import io
import os
import shutil
import subprocess
import sys
import tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
SPEC = importlib.util.spec_from_file_location("delete_reply", os.path.join(HERE, "test_delete_reply.py"))
RUNNER = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(RUNNER)
check = RUNNER.check

ROOT = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else RUNNER.ROOT
CARD = os.path.join(ROOT, "brain", "fragments", "check-family-standards", "impl", "any", "fragment.cs")
START, END = "        var pairExpected = (inlineAccessory", "        // ---- size: associated"

PROGRAM = r"""
using System; using System.Collections.Generic; using System.Linq;
public enum ConnectorProfileType { Round, Rectangular }
public class XYZ
{
    public double X, Y, Z; public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; }
    public double DotProduct(XYZ o) { return X * o.X + Y * o.Y + Z * o.Z; }
    public XYZ CrossProduct(XYZ o) { return new XYZ(Y * o.Z - Z * o.Y, Z * o.X - X * o.Z, X * o.Y - Y * o.X); }
    public double GetLength() { return Math.Sqrt(DotProduct(this)); }
    public static XYZ operator -(XYZ a, XYZ b) { return new XYZ(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
}
public class ConnectorElement
{
    public int Id; public XYZ Origin, Direction; public double Radius; public ConnectorProfileType Shape;
    public double Width { get { throw new InvalidOperationException("round"); } }
    public double Height { get { throw new InvalidOperationException("round"); } }
}
public static class Program
{
    // id, where in mm, which way, diameter in mm
    static ConnectorElement C(int id, double x, double y, double z, double dx, double dy, double dz, double d)
    {
        return new ConnectorElement { Id = id, Origin = new XYZ(x / 304.8, y / 304.8, z / 304.8), Direction = new XYZ(dx, dy, dz), Radius = d / 609.6 };
    }
    static void Ask(string name, bool inlineAccessory, params ConnectorElement[] given)
    {
        var rows = new List<string>(); var runConnectors = given.ToList();
        var fitting = !inlineAccessory; var partType = "ValveBreaksInto"; var partWords = "Valve Breaks Into";
        var passThroughFittings = new[] { "Union" }; var halfMillimetre = 0.5 / 304.8;
        Func<double, string> mm = feet => Math.Round(feet * 304.8, 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
        Func<ConnectorElement, string> domainWords = c => "pipe";
        Action<string, string> fail = (what, fix) => rows.Add("FAIL " + what), warn = (what, fix) => rows.Add("WARN " + what);
        Action<string> pass = what => rows.Add("PASS " + what), notRead = what => rows.Add("NOT CHECKED " + what);
//%card%
        Console.WriteLine(name + "|" + string.Join(" // ", rows));
    }
    public static void Main()
    {
        var inlet = C(1, -100, 0, 0, -1, 0, 0, 100); var outlet = C(2, 100, 0, 0, 1, 0, 0, 100);
        var drain = C(3, 0, 0, -60, 0, 0, -1, 20);
        Ask("two", true, inlet, outlet);
        Ask("drain", true, inlet, outlet, drain);
        Ask("aside", true, inlet, C(2, 100, 5, 0, 1, 0, 0, 100), drain);
        Ask("small ports in line", true, inlet, C(2, 100, 5, 0, 1, 0, 0, 100), drain, C(4, 0, 0, 60, 0, 0, 1, 20));
        Ask("angle", true, inlet, C(2, 0, 100, 0, 0, 1, 0, 100), drain);
        Ask("fitting", false, inlet, outlet, drain);
    }
}
"""


def run_all(tfm, work):
    with io.open(CARD, encoding="utf-8") as handle:
        text = handle.read()
    code = text[text.index(START):text.index(END)]
    with io.open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as handle:
        handle.write(PROGRAM.replace("//%card%", code))
    with io.open(os.path.join(work, "HeronDelete.csproj"), "w", encoding="utf-8") as handle:
        handle.write(RUNNER.PROJECT % tfm)
    out = os.path.join(work, "out")
    built = subprocess.run(["dotnet", "build", work, "-o", out, "--nologo", "-v", "q", "-m:1"],
                           stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    if built.returncode != 0:
        words = (built.stdout or b"").decode("utf-8", "replace")
        print("\n".join("    " + line for line in words.splitlines()[-25:]))
        if not RUNNER.against_the_code(words):
            raise RUNNER.CouldNotBuild()
        return None
    ran = subprocess.run(["dotnet", os.path.join(out, "HeronDelete.dll")], stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    if ran.returncode != 0:
        print((ran.stdout or b"").decode("utf-8", "replace"))
        return None
    lines = (ran.stdout or b"").decode("utf-8", "replace").splitlines()
    return dict(line.split("|", 1) for line in lines if "|" in line)


def main():
    print("A valve with side ports: do its two run ends line up (row 5b-2632)")
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-side-ports-")
    try:
        got = run_all(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(got is not None, "the card's C# builds and answers every case (%s)" % tfm):
        return 1

    check(got["two"] == "PASS The two pipe connectors are opposite each other on one line.", "two ends: as before - %s" % got["two"])
    check(got["drain"].startswith("PASS Of the 3 pipe connectors, 1 and 2 are the largest two facing opposite ways")
          and "side ports" in got["drain"], "with a drain port: a pass, naming the two - %s" % got["drain"])
    check(got["aside"].startswith("WARN") and "5 mm off one line" in got["aside"], "one end 5 mm aside: told - %s" % got["aside"])
    check(got["small ports in line"].startswith("WARN") and "1 and 2" in got["small ports in line"],
          "two small ports that line up do not hide it - %s" % got["small ports in line"])
    check(got["angle"].startswith("NOT CHECKED") and "no two of the 3 pipe connectors" in got["angle"],
          "an angle part: said, not passed over - %s" % got["angle"])
    check(got["fitting"] == "", "a tee gets no such line; its own rules hold it - %s" % got["fitting"])

    if RUNNER.FAILURES:
        print("\n%d FAILED" % len(RUNNER.FAILURES))
        return 1
    print("\nAll of it holds. NONE OF THIS IS A RUN IN REVIT.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
