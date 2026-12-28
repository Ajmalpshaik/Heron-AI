#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Run a card's own C# against stand-in classes, with .NET and no Revit.

    HELPER.main(title, stand_ins, harness, cards, cases, judge)

The whole of each `fragment.cs` named in `cards` is put into `harness` where its
`%(name)s` stands, built with the small stand-in classes a test writes beside
it, and given `cases` as JSON; the harness prints one line of JSON per case and
`judge(answers)` checks them. The framework, the project file and the difference
between C# that will not build and a PC that cannot build are
tests/test_delete_reply.py's, used here and not copied.

A folder of the repository's shape may be named on the test's command line, to
see it fail on older code. Exits 3 when .NET is absent or cannot build here,
which is NOT a pass (tests/README.md). Nothing here names a vendor type, and
what Revit itself does is NEEDS REAL REVIT.
"""

import importlib.util
import io
import json
import os
import shutil
import subprocess
import sys
import tempfile

_HERE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
_SPEC = importlib.util.spec_from_file_location("heron_delete_reply_runner", os.path.join(_HERE, "test_delete_reply.py"))
RUNNER = importlib.util.module_from_spec(_SPEC)
_SPEC.loader.exec_module(RUNNER)
check = RUNNER.check
BASE = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else RUNNER.ROOT

# What every one of these tests needs: ids, points, a turn-and-move, and a list
# of the model's elements that can be asked for by class or by category.
COMMON = r"""
namespace Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public partial class ElementId
    {
        public static readonly ElementId InvalidElementId = new ElementId(-1);
        private readonly long _value;
        public ElementId(long value) { _value = value; }
        public ElementId(Enum value) { _value = -1000 - Convert.ToInt64(value); }
        public override string ToString() { return _value.ToString(System.Globalization.CultureInfo.InvariantCulture); }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other)._value == _value; }
        public override int GetHashCode() { return _value.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public class XYZ
    {
        public static readonly XYZ BasisX = new XYZ(1, 0, 0), BasisY = new XYZ(0, 1, 0), BasisZ = new XYZ(0, 0, 1);
        public readonly double X, Y, Z;
        public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; }
        public double DotProduct(XYZ o) { return X * o.X + Y * o.Y + Z * o.Z; }
        public XYZ CrossProduct(XYZ o) { return new XYZ(Y * o.Z - Z * o.Y, Z * o.X - X * o.Z, X * o.Y - Y * o.X); }
        public XYZ Add(XYZ o) { return new XYZ(X + o.X, Y + o.Y, Z + o.Z); }
        public XYZ Subtract(XYZ o) { return Add(o.Negate()); }
        public XYZ Multiply(double n) { return new XYZ(X * n, Y * n, Z * n); }
        public XYZ Negate() { return Multiply(-1); }
        public double GetLength() { return Math.Sqrt(DotProduct(this)); }
        public XYZ Normalize() { return Multiply(1 / GetLength()); }
        public double DistanceTo(XYZ o) { return Subtract(o).GetLength(); }
        public bool IsAlmostEqualTo(XYZ o, double within) { return DistanceTo(o) <= within; }
        public static XYZ operator +(XYZ a, XYZ b) { return a.Add(b); }
        public static XYZ operator -(XYZ a, XYZ b) { return a.Subtract(b); }
    }
    public class UV
    {
        public readonly double U, V;
        public UV(double u, double v) { U = u; V = v; }
        public static UV operator +(UV a, UV b) { return new UV(a.U + b.U, a.V + b.V); }
        public static UV operator /(UV a, double n) { return new UV(a.U / n, a.V / n); }
        public UV Add(UV o) { return this + o; }
        public UV Divide(double n) { return this / n; }
    }
    // Turned about Z, then moved.
    public class Transform
    {
        public static readonly Transform Identity = new Transform(0, new XYZ(0, 0, 0));
        private readonly double _turn;
        public XYZ Origin;
        public Transform(double turn, XYZ origin) { _turn = turn; Origin = origin; }
        public XYZ OfVector(XYZ v)
        {
            return new XYZ(v.X * Math.Cos(_turn) - v.Y * Math.Sin(_turn), v.X * Math.Sin(_turn) + v.Y * Math.Cos(_turn), v.Z);
        }
        public XYZ OfPoint(XYZ p) { return OfVector(p) + Origin; }
        public Transform Inverse { get { var back = new Transform(-_turn, new XYZ(0, 0, 0)); return new Transform(-_turn, back.OfVector(Origin).Negate()); } }
        public XYZ BasisX { get { return OfVector(XYZ.BasisX); } }
        public XYZ BasisY { get { return OfVector(XYZ.BasisY); } }
        public XYZ BasisZ { get { return XYZ.BasisZ; } }
        public Transform Multiply(Transform inner) { return new Transform(_turn + inner._turn, OfPoint(inner.Origin)); }
        public static Transform CreateTranslation(XYZ by) { return new Transform(0, by); }
        public static Transform CreateRotationAtPoint(XYZ axis, double turn, XYZ at)
        {
            return new Transform(turn, at - new Transform(turn, new XYZ(0, 0, 0)).OfVector(at));
        }
    }
    public partial class Element
    {
        public Document Document;
        public ElementId Id;
        public string UniqueId { get { return "uid-" + Id; } }
        public string Name { get; set; }
        public Category Category { get; set; }
        public bool Hidden;
    }
    public partial class ElementType : Element { public string FamilyName { get; set; } }
    public partial class Category { public string Name; public ElementId Id; }
    public partial class Document
    {
        public List<Element> Model = new List<Element>();
        public Element GetElement(ElementId id) { return Model.FirstOrDefault(e => e.Id == id); }
        // As Revit's: text that is no unique id finds nothing.
        public Element GetElement(string uniqueId) { return Model.FirstOrDefault(e => e.UniqueId == uniqueId); }
        public T Add<T>(T one, long id) where T : Element { one.Document = this; one.Id = new ElementId(id); Model.Add(one); return one; }
        public void Regenerate() { }
    }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private IEnumerable<Element> _held;
        public FilteredElementCollector(Document doc) { _held = doc.Model; }
        public FilteredElementCollector(Document doc, ElementId view) { _held = doc.Model.Where(e => !e.Hidden); }
        public FilteredElementCollector OfClass(Type type) { _held = _held.Where(e => type.IsInstanceOfType(e)).ToList(); return this; }
        public FilteredElementCollector OfCategory(Enum category) { _held = _held.Where(e => e.Category != null && e.Category.Id == new ElementId(category)).ToList(); return this; }
        public FilteredElementCollector WhereElementIsNotElementType() { _held = _held.Where(e => !(e is ElementType)).ToList(); return this; }
        public IList<Element> ToElements() { return _held.ToList(); }
        public ICollection<ElementId> ToElementIds() { return _held.Select(e => e.Id).ToList(); }
        public int GetElementCount() { return _held.Count(); }
        public IEnumerator<Element> GetEnumerator() { return _held.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
}
"""


def _run(sources, harness, cards, cases, tfm, work):
    text = harness
    for name, card in cards.items():
        with io.open(os.path.join(BASE, "brain", "fragments", card, "impl", "any", "fragment.cs"), encoding="utf-8") as fh:
            text = text.replace("%(" + name + ")s", fh.read())
    with io.open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as fh:
        fh.write(COMMON + sources + text)
    with io.open(os.path.join(work, "HeronDelete.csproj"), "w", encoding="utf-8") as fh:
        fh.write(RUNNER.PROJECT % tfm)
    with io.open(os.path.join(work, "cases.json"), "w", encoding="utf-8") as fh:
        json.dump(cases, fh)
    out = os.path.join(work, "out")
    built = subprocess.run(["dotnet", "build", work, "-o", out, "--nologo", "-v", "q", "-m:1"],
                           stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    if built.returncode != 0:
        words = (built.stdout or b"").decode("utf-8", "replace")
        wrong = sorted(set(line for line in words.splitlines() if "error" in line)) or words.splitlines()
        print("\n".join("    " + line for line in wrong[:25]))
        if not RUNNER.against_the_code(words):
            raise RUNNER.CouldNotBuild()
        return None
    ran = subprocess.run(["dotnet", os.path.join(out, "HeronDelete.dll"), os.path.join(work, "cases.json")],
                         stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    lines = (ran.stdout or b"").decode("utf-8", "replace").splitlines()
    if ran.returncode != 0 or len(lines) != len(cases):
        print("\n".join("    " + line for line in lines[-25:]))
        return None
    return [json.loads(line) for line in lines]


def main(title, sources, harness, cards, cases, judge):
    """Build, run, judge. The exit code: 0, 1, or 3 when .NET cannot do it here."""
    print(title)
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-card-")
    try:
        said = _run(sources, harness, cards, list(cases.values()), tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if check(said is not None, "the card's C# builds and answers every case (%s)" % tfm):
        judge(dict(zip(cases, said)))
    print()
    print("%d FAILED" % len(RUNNER.FAILURES) if RUNNER.FAILURES else "All passed.")
    return 1 if RUNNER.FAILURES else 0
