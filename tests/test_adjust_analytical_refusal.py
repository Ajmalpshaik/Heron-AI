#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
ADJUST_ANALYTICAL_ELEMENTS says where the line stands after an error, not what
the error suggests.

    python tests/test_adjust_analytical_refusal.py             # this repository
    python tests/test_adjust_analytical_refusal.py <folder>    # another copy of it

WHY THIS EXISTS
---------------
Row 5b-2185 (GitHub issue #935). On Revit 2024 AnalyticalMember.SetCurve raises
an internal error AND moves the line. Version 2 took the error as a refusal and
answered "nothing moved ... the model is as it was" beside a member 200 mm lower.
Version 1 gave only Revit's wrapper words, "A managed exception was thrown by
Revit"; the kind of error and the inner words are still checked here.

HOW, AND WHAT IT CANNOT SAY
---------------------------
As tests/test_moved_means_moved.py: the card's fragment.cs is compiled whole
against a small stand-in, whose lines and outlines follow only after Regenerate
and whose SetCurve can raise and move, raise and stay, raise and go elsewhere, or
take a change and hold. What Revit itself does is NEEDS-CHECKING Group MG, MG7.
Exits 3 when .NET is absent or cannot build here, which is NOT a pass.
"""

import importlib.util
import io
import json
import os
import re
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
CARD = os.path.join(ROOT, "brain", "fragments", "adjust-analytical-elements")


def read(*parts):
    with io.open(os.path.join(CARD, *parts), encoding="utf-8") as handle:
        return handle.read()


PROGRAM = r"""
namespace HeronAnalytical.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public enum BuiltInCategory { OST_AnalyticalNodes = -1, OST_AnalyticalMember = -2, OST_Walls = -3 }
    public class ElementId
    {
        public static readonly ElementId InvalidElementId = new ElementId(-1000L);
        private readonly long _value;
        public ElementId(long value) { _value = value; }
        public ElementId(BuiltInCategory value) { _value = (long)value; }
        public override string ToString() { return _value.ToString(System.Globalization.CultureInfo.InvariantCulture); }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other)._value == _value; }
        public override int GetHashCode() { return _value.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public class XYZ
    {
        public readonly double X, Y, Z;
        public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; }
        public static XYZ Zero { get { return new XYZ(0, 0, 0); } }
        public bool IsZeroLength() { return DistanceTo(Zero) < 1e-9; }
        public bool IsAlmostEqualTo(XYZ o, double within) { return DistanceTo(o) <= within; }
        public double DistanceTo(XYZ o) { return Math.Sqrt((X - o.X) * (X - o.X) + (Y - o.Y) * (Y - o.Y) + (Z - o.Z) * (Z - o.Z)); }
        public static XYZ operator +(XYZ a, XYZ b) { return new XYZ(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
    }
    public class Transform
    {
        public XYZ By;
        public static Transform CreateTranslation(XYZ by) { return new Transform { By = by }; }
    }
    public class Curve
    {
        public XYZ A, B;
        public XYZ GetEndPoint(int end) { return end == 0 ? A : B; }
        public XYZ Evaluate(double at, bool normalized) { return new XYZ((A.X + B.X) / 2, (A.Y + B.Y) / 2, (A.Z + B.Z) / 2); }
        public Curve CreateTransformed(Transform t) { return new Curve { A = A + t.By, B = B + t.By }; }
    }
    public class Line : Curve { public static Line CreateBound(XYZ a, XYZ b) { return new Line { A = a, B = b }; } }
    public class CurveLoop : IEnumerable<Curve>
    {
        private readonly List<Curve> _held = new List<Curve>();
        public void Append(Curve one) { _held.Add(one); }
        public IEnumerator<Curve> GetEnumerator() { return _held.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return _held.GetEnumerator(); }
        public static CurveLoop CreateViaTransform(CurveLoop of, Transform t)
        {
            var made = new CurveLoop();
            foreach (var one in of) made.Append(one.CreateTransformed(t));
            return made;
        }
    }
    public class InternalException : Exception { public InternalException(string words) : base(words) { } }

    public class Category { public string Name; public ElementId Id; }
    public class Element { public ElementId Id; public string Name = ""; public Category Category; }
    // Way: "takes" does as asked; "raises, goes" is Revit 2024; "raises, stays";
    // "raises, elsewhere" half way; "raises, blind" cannot be read after; "holds" takes it and stays.
    public class AnalyticalElement : Element
    {
        public string Way = "takes"; public CurveLoop Now, Next; public bool Blind;
        protected CurveLoop Read() { if (Blind) throw new InvalidOperationException("cannot be read"); return Now; }
        protected void Ask(CurveLoop want)
        {
            var half = new CurveLoop();
            foreach (var pair in Now.Zip(want, (n, w) => new { n, w }))
                half.Append(new Curve { A = Middle(pair.n.A, pair.w.A), B = Middle(pair.n.B, pair.w.B) });
            Next = Way == "holds" || Way == "raises, stays" ? null : Way == "raises, elsewhere" ? half : want;
            if (Way.StartsWith("raises"))
                throw new Exception("A managed exception was thrown by Revit or by one of its external applications.",
                    new InternalException("An internal error has occurred."));
        }
        private static XYZ Middle(XYZ a, XYZ b) { return new XYZ((a.X + b.X) / 2, (a.Y + b.Y) / 2, (a.Z + b.Z) / 2); }
    }
    public class AnalyticalMember : AnalyticalElement
    {
        public static bool IsValidCurve(Curve one) { return one.A.DistanceTo(one.B) > 0.01; }
        public Curve GetCurve() { return Read().First(); }
        public void SetCurve(Curve want) { var one = new CurveLoop(); one.Append(want); Ask(one); }
    }
    public class AnalyticalSurfaceBase : AnalyticalElement
    {
        public CurveLoop GetOuterContour() { return Read(); }
        public void SetOuterContour(CurveLoop want) { Ask(want); }
    }
    public class AnalyticalLink : Element { }
    public class AnalyticalToPhysicalAssociationManager
    {
        public static AnalyticalToPhysicalAssociationManager GetAnalyticalToPhysicalAssociationManager(Document doc) { return new AnalyticalToPhysicalAssociationManager(); }
        public ElementId GetAssociatedElementId(ElementId id) { return ElementId.InvalidElementId; }
    }
    public class Document
    {
        public Dictionary<string, Element> Model = new Dictionary<string, Element>();
        public Element GetElement(ElementId id) { Element found; return Model.TryGetValue(id.ToString(), out found) ? found : null; }
        public void Regenerate()
        {
            foreach (var one in Model.Values.OfType<AnalyticalElement>())
            {
                if (one.Next != null) { one.Now = one.Next; one.Next = null; }
                if (one.Way == "raises, blind") one.Blind = true;
            }
        }
        public string Said()
        {
            return string.Join(" ", Model.Values.OfType<AnalyticalElement>().Select(e => e.Id + ":"
                + Math.Round(e.Now.First().A.Z * 304.8).ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }
    }
}
namespace HeronAnalytical.Run
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronAnalytical.Stand;

    public static class Program
    {
        static XYZ At(double x, double y, double z) { return new XYZ(x / 304.8, y / 304.8, z / 304.8); }

        static string Card(Document doc, IList<Element> elements, XYZ offset, IList<XYZ> points)
        {
//%card%
            return JsonSerializer.Serialize(new
            {
                adjusted, ids = string.Join(",", adjustedIds), report, none = string.Join(",", noAnalytical),
                skipped = string.Join(" | ", skipped), refused = string.Join(" | ", refused),
                findings = string.Join(" | ", findings), after = doc.Said()
            });
        }

        public static void Main(string[] args)
        {
            var ways = new[] { "takes", "raises, goes", "raises, stays", "raises, elsewhere", "raises, blind", "holds" };
            foreach (var one in JsonDocument.Parse(File.ReadAllText(args[0])).RootElement.EnumerateArray())
            {
                var doc = new Document();
                for (var i = 0; i < ways.Length; i++)
                {
                    var line = new CurveLoop();
                    line.Append(Line.CreateBound(At(0, i * 1000, 3000), At(6000, i * 1000, 3000)));
                    var member = new AnalyticalMember { Id = new ElementId(1L + i), Way = ways[i], Now = line,
                        Category = new Category { Name = "Analytical Members", Id = new ElementId(BuiltInCategory.OST_AnalyticalMember) } };
                    doc.Model[member.Id.ToString()] = member;
                    var loop = new CurveLoop();
                    var corners = new[] { At(0, 0, 3000), At(4000, 0, 3000), At(4000, 5000, 3000), At(0, 5000, 3000) };
                    for (var k = 0; k < 4; k++) loop.Append(Line.CreateBound(corners[k], corners[(k + 1) % 4]));
                    var panel = new AnalyticalSurfaceBase { Id = new ElementId(11L + i), Way = ways[i], Now = loop,
                        Category = new Category { Name = "Analytical Panels", Id = new ElementId(BuiltInCategory.OST_AnalyticalMember) } };
                    doc.Model[panel.Id.ToString()] = panel;
                }
                doc.Model["21"] = new Element { Id = new ElementId(21L), Category = new Category { Name = "Analytical Nodes", Id = new ElementId(BuiltInCategory.OST_AnalyticalNodes) } };
                doc.Model["22"] = new Element { Id = new ElementId(22L), Category = new Category { Name = "Walls", Id = new ElementId(BuiltInCategory.OST_Walls) } };
                var picked = one[0].GetString().Split(',').Select(id => doc.Model[id]).ToList();
                var by = one[1].EnumerateArray().Select(v => v.GetDouble()).ToArray();
                var points = one[2].EnumerateArray().Select(p => p.EnumerateArray().Select(v => v.GetDouble()).ToArray())
                    .Select(p => At(p[0], p[1], p[2])).ToList();
                Console.WriteLine(Card(doc, picked, At(by[0], by[1], by[2]), points));
            }
        }
    }
}
"""

DOWN = [0, 0, -200]
WORDS = "(InternalException) An internal error has occurred."
MOVED = "Revit raised an error and moved it all the same"
# label: (picked, offset, points, adjusted, words that must be there, height it stands at)
CASES = {
    "a member, no error": ("1", DOWN, [], 1, ["now (0, 0, 2800) mm to (6000, 0, 2800) mm"], {"1": 2800}),
    "a member, an error and it moved (Revit 2024)": ("2", DOWN, [], 1, [MOVED, WORDS], {"2": 2800}),
    "the same by points": ("2", [0, 0, 0], [[0, 1000, 2500], [6000, 1000, 2500]], 1, [MOVED, WORDS], {"2": 2500}),
    "the same by points, given from the other end": ("2", [0, 0, 0], [[6000, 1000, 2500], [0, 1000, 2500]], 1, [MOVED], {"2": 2500}),
    "a member, an error and it stayed": ("3", DOWN, [], 0, ["Revit refused to change its line, and it reads back where it was", WORDS,
                                                             "Revit refused every analytical line"], {"3": 3000}),
    "a member, an error and it went elsewhere": ("4", DOWN, [], 0, ["it MOVED, but not to where it was asked to go",
                                                                     "now (0, 3000, 2900) mm", WORDS], {"4": 2900}),
    "a member that cannot be read after": ("5", DOWN, [], 0, ["NOT READ", "it may have moved", WORDS], {}),
    "a member that takes it and stays": ("6", DOWN, [], 0, ["Revit took the change, and its line reads back where it was"], {"6": 3000}),
    "a panel, no error": ("11", DOWN, [], 1, ["now (0, 0, 2800) mm; (4000, 0, 2800) mm"], {"11": 2800}),
    "a panel, an error and it moved": ("12", DOWN, [], 1, [MOVED, WORDS], {"12": 2800}),
    "a panel, an error and it stayed": ("13", DOWN, [], 0, ["Revit refused to change its outline, and it reads back where it was"], {"13": 3000}),
    "one that moved, one refused": ("2,3", DOWN, [], 1, [MOVED, "Revit refused to change its line"], {"2": 2800, "3": 3000}),
    "a member and its node": ("1,21", DOWN, [], 1, ["1 analytical node(s) were handed in (21). A node follows the member"], {"1": 2800}),
    "a node alone": ("21", DOWN, [], 0, ["Only analytical nodes were handed in"], {}),
    "a wall": ("22", DOWN, [], 0, ["None of the 1 element(s) handed in has an analytical line or outline to move", "No analytical element: ", "the model is as it was"], {}),
    "a member asked to stand where it is": ("1", [0, 0, 0], [[0, 0, 3000], [6000, 0, 3000]], 0, ["is there already"], {"1": 3000}),
}


def build_and_run(tfm, work):
    with io.open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as fh:
        fh.write(PROGRAM.replace("//%card%", read("impl", "any", "fragment.cs")))
    with io.open(os.path.join(work, "HeronDelete.csproj"), "w", encoding="utf-8") as fh:
        fh.write(RUNNER.PROJECT % tfm)
    with io.open(os.path.join(work, "cases.json"), "w", encoding="utf-8") as fh:
        json.dump([case[:3] for case in CASES.values()], fh)
    out = os.path.join(work, "out")
    built = subprocess.run(["dotnet", "build", work, "-o", out, "--nologo", "-v", "q", "-m:1"],
                           stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    if built.returncode != 0:
        words = (built.stdout or b"").decode("utf-8", "replace")
        print("\n".join("    " + line for line in words.splitlines()[-25:]))
        if not RUNNER.against_the_code(words):
            raise RUNNER.CouldNotBuild()
        return None
    ran = subprocess.run(["dotnet", os.path.join(out, "HeronDelete.dll"), os.path.join(work, "cases.json")],
                         stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    lines = (ran.stdout or b"").decode("utf-8", "replace").splitlines()
    if ran.returncode != 0 or len(lines) != len(CASES):
        print("\n".join("    " + line for line in lines[-25:]))
        return None
    return [json.loads(line) for line in lines]


def main():
    print("An analytical line stands where it is read, whatever Revit raised (row 5b-2185)")
    card = read("fragment.yaml")
    check(re.search(r"^heron-status:\s*DRAFT", card, re.M) is not None, "the card is DRAFT until it has run on Revit")
    cases = read("tests", "cases.yaml")
    check("5b-2185" in cases and "moves the line all the same" in cases, "cases.yaml has the case of row 5b-2185")
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return 1 if RUNNER.FAILURES else RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-analytical-")
    try:
        said = build_and_run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return 1 if RUNNER.FAILURES else RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(said is not None, "the card's C# builds and answers every case (%s)" % tfm):
        return 1
    for (label, (picked, _, _, count, words, stands)), got in zip(CASES.items(), said):
        reply = " | ".join(got[key] for key in ("report", "skipped", "refused", "findings"))
        missing = [w for w in words if w not in reply]
        check(got["adjusted"] == count and not missing, "%s: %d adjusted%s" % (
            label, count, "" if not missing else " - MISSING %r in %r" % (missing, reply)))
        heights = dict(pair.split(":") for pair in got["after"].split())
        check(all(heights[one] == str(at) for one, at in stands.items()), "    it stands at %s" % (stands or "-"))
        stood = all(at == "3000" for at in heights.values())
        lies = [w for w in ("nothing moved", "the model is as it was", "No analytical line or outline was changed") if w in reply]
        check(stood or not lies, "    and nothing in the reply says nothing changed when something did%s" % (
            "" if stood or not lies else " - it says %r" % lies))
        check(bool(got["refused"]) == (label in ("a member, an error and it stayed", "a panel, an error and it stayed", "a node alone", "a wall")),
              "    `refused` is %s" % ("filled" if got["refused"] else "empty"))
        check(got["none"] == ("22" if picked == "22" else ""), "    a node is never listed as having no analytical element")
    print()
    if RUNNER.FAILURES:
        print("FAILED - %d check(s):" % len(RUNNER.FAILURES))
        for what in RUNNER.FAILURES:
            print("  - " + what)
        return 1
    print("All passed.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
