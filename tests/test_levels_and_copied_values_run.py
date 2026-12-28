#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Each level has its own reason, a value not copied is told as not copied, and a piece
along a run is read where it stands - the three cards' own C#, run against a stand-in
model.

    python tests/test_levels_and_copied_values_run.py

WHY IT EXISTS - rows 5b-2647 and 5b-2648, seen on Revit 2024 on 2026-12-28. A length
into a text parameter answered without a word of why; Type Name was called empty
though it stands on the type; a level skipped for its height was told as skipped for
its name, and one nobody named got a name with no word. And row 5b-2641: desks that
stood exactly on the run were told as beside it, off the origin of a family whose
origin planes were moved. Row 5b-2934: what was placed along a run had no level, so no
schedule by level showed it.

HOW, AND WHAT IT CANNOT SAY
As tests/test_railing_all_or_nothing.py: the whole of each fragment.cs is compiled
against a small stand-in. No vendor type is named. What Revit itself answers is NEEDS
REAL REVIT - Group UY. Exits 3 when .NET is absent or cannot build here, which is NOT
a pass.

A second folder of the same shape may be named, to see it fail on older code:
    python tests/test_levels_and_copied_values_run.py <folder>
"""

import importlib.util
import io
import json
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

BASE = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else RUNNER.ROOT
FRAGMENTS = os.path.join(BASE, "brain", "fragments")

STAND_INS = r"""
namespace HeronEveryday.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public class ElementId
    {
        public static readonly ElementId InvalidElementId = new ElementId(-1);
        private readonly long _value;
        public ElementId(long value) { _value = value; }
        public override string ToString() { return _value.ToString(System.Globalization.CultureInfo.InvariantCulture); }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other)._value == _value; }
        public override int GetHashCode() { return _value.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public enum StorageType { None, Integer, Double, String, ElementId }
    public enum BuiltInParameter { INVALID, ALL_MODEL_TYPE_NAME, SYMBOL_NAME_PARAM, ALL_MODEL_FAMILY_NAME, SYMBOL_FAMILY_NAME_PARAM,
        INSTANCE_ELEVATION_PARAM, INSTANCE_FREE_HOST_OFFSET_PARAM, RBS_START_LEVEL_PARAM }
    public class ForgeTypeId { public string TypeId = ""; }
    // The units a number may be shown in: a length and a duct size share mm, an area does not.
    public static class UnitUtils
    {
        public static IList<ForgeTypeId> GetValidUnits(ForgeTypeId spec)
        {
            if (spec == null) throw new ArgumentException("not a measurable spec");
            return new[] { spec.TypeId.Contains(":area-") ? "squareMeters" : "millimeters", "general" }
                .Take(spec.TypeId.Contains(":number-") ? 2 : 1).Select(u => new ForgeTypeId { TypeId = u }).ToList();
        }
    }
    public class Definition { public string Name = ""; public ForgeTypeId Measure; public ForgeTypeId GetDataType() { return Measure; } }
    public class InternalDefinition : Definition { public BuiltInParameter BuiltInParameter; }

    public class BindingMap { public bool Contains(Definition one) { return false; } }
    public class Parameter
    {
        // What a card asks to tell two parameters of one name apart (row 5b-3030).
        private static long _made; public ElementId Id = new ElementId(++_made); public bool IsShared; public Guid GUID;
        public Element Element;
        public Definition Definition;
        public StorageType StorageType;
        public bool IsReadOnly;
        // What it takes and stores otherwise, and what it throws at.
        public object Snaps;
        public bool Throws;
        public object Held;
        public bool HasValue { get { return Held != null; } }
        public string AsString() { return Held as string; }
        public double AsDouble() { return Held == null ? 0.0 : (double)Held; }
        public int AsInteger() { return Held == null ? 0 : (int)Held; }
        public ElementId AsElementId() { return (Held as ElementId) ?? ElementId.InvalidElementId; }
        private bool Take(object value)
        {
            if (Throws) throw new InvalidOperationException("The parameter is locked.");
            Held = Snaps ?? value;
            return true;
        }
        public bool Set(string value) { return Take(value); }
        public bool Set(double value) { return Take(value); }
        public bool Set(int value) { return Take(value); }
        public bool Set(ElementId value) { return Take(value); }
    }

    public class Element
    {
        public Document Document;
        public ElementId Id;
        protected string _name = "";
        public virtual string Name { get { return _name; } set { _name = value; } }
        public ElementId Type = ElementId.InvalidElementId;
        public List<Parameter> All = new List<Parameter>();
        public virtual Location Location { get; set; }
        public Parameter get_Parameter(BuiltInParameter id)
        {
            return All.FirstOrDefault(p => ((InternalDefinition)p.Definition).BuiltInParameter == id);
        }
        public ElementId GetTypeId() { return Type; }
        public ElementId LevelId = ElementId.InvalidElementId;
        public IList<Parameter> GetParameters(string name) { return All.Where(p => p.Definition.Name == name).ToList(); }
        public IList<Parameter> GetOrderedParameters() { return All; }
        public Parameter get_Parameter(Guid guid) { return null; }
        public IEnumerable Parameters { get { return All; } }
        public Parameter LookupParameter(string name) { return All.FirstOrDefault(p => p.Definition.Name == name); }
        public Parameter With(string name, StorageType kind, object held, BuiltInParameter built = BuiltInParameter.INVALID)
        {
            var made = new Parameter { Element = this, StorageType = kind, Held = held,
                Definition = new InternalDefinition { Name = name, BuiltInParameter = built } };
            All.Add(made);
            return made;
        }
    }
    public class ElementType : Element { public string FamilyName = ""; }

    public class XYZ
    {
        public readonly double X, Y, Z;
        public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; }
        public double GetLength() { return Math.Sqrt(X * X + Y * Y + Z * Z); }
        public static XYZ operator -(XYZ a, XYZ b) { return new XYZ(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public double DistanceTo(XYZ other) { return new XYZ(X - other.X, Y - other.Y, Z - other.Z).GetLength(); }
    }
    public class Curve
    {
        public XYZ From, To;
        public double Length { get { return From.DistanceTo(To); } }
        public XYZ Evaluate(double at, bool normalised)
        {
            return new XYZ(From.X + (To.X - From.X) * at, From.Y + (To.Y - From.Y) * at, From.Z + (To.Z - From.Z) * at);
        }
    }
    public class Location { }
    public class LocationCurve : Location { public Curve Curve; }
    public class LocationPoint : Location { public XYZ Point; }
    public class Transform { public XYZ Origin; }
    public enum StructuralType { NonStructural }
    public class FamilySymbol : Element
    {
        public bool IsActive = true;
        // How far its origin planes were moved, whether its height can be set and
        // follows the point it is placed at, and whether its location point rises.
        public double OriginMoved;
        public bool HeightSettable, TakesThePoint, LocationRises = true;
        // Given a level: how far beside its point it lands, whether it can be moved
        // from there, and whether the level is refused.
        public double BesideOnLevel;
        public bool Moves, RefusesALevel;
        public void Activate() { IsActive = true; }
    }
    public class FamilyInstance : Element
    {
        public FamilySymbol Symbol;
        public XYZ At;
        // The height is counted FROM the level it is on, and from 0 with none.
        private double Floor { get { var on = Document.GetElement(LevelId) as Level; return on == null ? 0.0 : on.ProjectElevation; } }
        private double Height { get { return Floor + All[0].AsDouble(); } }
        public override Location Location
        {
            get { return new LocationPoint { Point = new XYZ(At.X, At.Y, Symbol.LocationRises ? Height : Floor) }; }
        }
        public Transform GetTransform() { return new Transform { Origin = new XYZ(At.X + Symbol.OriginMoved, At.Y, Height) }; }
    }
    public class Creation
    {
        public Document Document;
        private static int _next = 700;
        public FamilyInstance NewFamilyInstance(XYZ at, FamilySymbol symbol, StructuralType structural)
        {
            var made = Document.Add(new FamilyInstance { Symbol = symbol, At = at }, _next++);
            made.With("Elevation from Level", StorageType.Double, symbol.TakesThePoint ? at.Z : 0.0,
                BuiltInParameter.INSTANCE_ELEVATION_PARAM).IsReadOnly = !symbol.HeightSettable;
            return made;
        }
        public FamilyInstance NewFamilyInstance(XYZ at, FamilySymbol symbol, Level level, StructuralType structural)
        {
            if (symbol.RefusesALevel) throw new InvalidOperationException("The family cannot be placed on a level.");
            var made = NewFamilyInstance(new XYZ(at.X + symbol.BesideOnLevel, at.Y, at.Z), symbol, structural);
            made.LevelId = level.Id;
            return made;
        }
    }
    public static class ElementTransformUtils
    {
        public static void MoveElement(Document doc, ElementId id, XYZ by)
        {
            var one = (FamilyInstance)doc.GetElement(id);
            if (!one.Symbol.Moves) return;
            one.At = new XYZ(one.At.X + by.X, one.At.Y + by.Y, one.At.Z);
            one.All[0].Held = one.All[0].AsDouble() + by.Z;
        }
    }

    public class Level : Element
    {
        public double ProjectElevation;
        public override string Name
        {
            get { return _name; }
            set
            {
                if (Document.Model.Values.OfType<Level>().Any(l => l != this && string.Equals(l._name, value, StringComparison.OrdinalIgnoreCase)))
                    throw new ArgumentException("Name must be unique.");
                if (value.Contains("{")) throw new ArgumentException("Name cannot include prohibited characters.");
                _name = value;
            }
        }
        public static Level Create(Document doc, double height)
        {
            var made = new Level { ProjectElevation = height };
            doc.Add(made, 900 + doc.Model.Count);
            made._name = "Heron L" + doc.Model.Count;
            return made;
        }
    }

    public class Document
    {
        public BindingMap ParameterBindings = new BindingMap();
        public Dictionary<string, Element> Model = new Dictionary<string, Element>();
        public Element GetElement(ElementId id) { Element found; return Model.TryGetValue(id.ToString(), out found) ? found : null; }
        public void Regenerate() { }
        public void Delete(ElementId id) { Model.Remove(id.ToString()); }
        public Creation Create { get { return new Creation { Document = this }; } }
        public T Add<T>(T one, long id) where T : Element
        {
            one.Document = this; one.Id = new ElementId(id); Model[one.Id.ToString()] = one; return one;
        }
    }

    public class SubTransaction : IDisposable
    {
        private readonly Document _doc;
        private Dictionary<Parameter, object> _was;
        private HashSet<string> _there;
        private bool _started, _ended;
        public SubTransaction(Document doc) { _doc = doc; }
        public void Start() { _started = true; _there = new HashSet<string>(_doc.Model.Keys); _was = _doc.Model.Values.SelectMany(e => e.All).ToDictionary(p => p, p => p.Held); }
        public bool HasStarted() { return _started; }
        public bool HasEnded() { return _ended; }
        public void Commit() { if (_ended) throw new InvalidOperationException("ended"); _ended = true; }
        public void RollBack()
        {
            if (_ended) throw new InvalidOperationException("ended");
            _ended = true;
            foreach (var one in _was) one.Key.Held = one.Value;
            foreach (var made in _doc.Model.Keys.Where(k => !_there.Contains(k)).ToList()) _doc.Model.Remove(made);
        }
        public void Dispose() { }
    }

    public class FilteredElementCollector : IEnumerable<Element>
    {
        private IEnumerable<Element> _from;
        public FilteredElementCollector(Document doc) { _from = doc.Model.Values.ToList(); }
        public FilteredElementCollector OfClass(Type type) { _from = _from.Where(type.IsInstanceOfType); return this; }
        public IEnumerator<Element> GetEnumerator() { return _from.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
}
"""

HARNESS = r"""
namespace HeronEveryday
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronEveryday.Stand;

    public static class Levels
    {
        public static object Run(Document doc, IList<double> elevations, IList<string> names)
        {
#line 1 "create-levels/fragment.cs"
%(levels)s
#line default
            return new { refused, skipped, alreadyThere, findings, created = created.Count, typed = elevations };
        }
    }

    public static class Copy
    {
        public static object Run(IList<Element> elements, string fromName, string toName)
        {
#line 1 "copy-parameter-value/fragment.cs"
%(copy)s
#line default
            return new { refused, copied, typeMismatch, findings, notCopied = notCopied.Count, sourceEmpty = sourceEmpty.Count,
                         held = elements.Select(e => e.LookupParameter(toName) == null ? "none" : Convert.ToString(e.LookupParameter(toName).Held)).ToList() };
        }
    }

    public static class Along
    {
        public static object Run(Document doc, Element run, FamilySymbol symbol, double spacingMm, double startOffsetMm)
        {
#line 1 "distribute-along-run/fragment.cs"
%(along)s
#line default
            return new { refused, findings, leftoverMm, placed = placed.Count, onLevel = %(onlevel)s,
                         levels = doc.Model.Values.OfType<FamilyInstance>().Select(i => doc.GetElement(i.LevelId))
                             .Select(l => l == null ? "none" : l.Name).ToList(),
                         along = doc.Model.Values.OfType<FamilyInstance>().Select(i => Math.Round(i.At.X * 304.8)).ToList(),
                         left = doc.Model.Values.OfType<FamilyInstance>().Count(),
                         heights = doc.Model.Values.OfType<FamilyInstance>()
                             .Select(i => Math.Round(i.GetTransform().Origin.Z * 304.8)).ToList() };
        }
    }

    public static class Program
    {
        // Two levels, two walls of one type.
        private static Document Made()
        {
            var doc = new Document();
            var one = doc.Add(new Level(), 1); one.Name = "L1"; one.ProjectElevation = 3600 / 304.8;
            var two = doc.Add(new Level(), 2); two.Name = "L2"; two.ProjectElevation = 7200 / 304.8;
            var type = doc.Add(new ElementType { FamilyName = "Basic Wall" }, 10);
            type.Name = "Generic - 200mm";
            type.With("Type Name", StorageType.String, null, BuiltInParameter.ALL_MODEL_TYPE_NAME);
            type.With("Type Mark", StorageType.String, "W1");
            type.With("Description", StorageType.String, "block");
            foreach (var n in new[] { 21, 22 })
            {
                var wall = doc.Add(new Element(), n);
                wall.Type = type.Id;
                wall.With("Length", StorageType.Double, 5.0).IsReadOnly = true;
                wall.With("Base Offset", StorageType.Double, 1.0).Definition.Measure = new ForgeTypeId { TypeId = "autodesk.spec.aec:length-2.0.0" };
                wall.With("Area", StorageType.Double, 129.0).Definition.Measure = new ForgeTypeId { TypeId = "autodesk.spec.aec:area-2.0.0" };
                wall.With("Width", StorageType.Double, 2.0).Definition.Measure = new ForgeTypeId { TypeId = "autodesk.spec.aec.hvac:ductSize-2.0.0" };
                wall.With("Top Offset", StorageType.Double, 0.0);
                wall.With("Snapping", StorageType.Double, 7.0).Snaps = 9.0;
                wall.With("Comments", StorageType.String, "old");
                wall.With("Mark", StorageType.String, null);
                wall.With("Type Name", StorageType.String, null, BuiltInParameter.SYMBOL_NAME_PARAM);
            }
            return doc;
        }

        private static object AlongOne(Document doc, JsonElement one)
        {
            var family = one.GetProperty("family").GetString();
            var symbol = doc.Add(new FamilySymbol
            {
                OriginMoved = family == "diffuser" ? 0.0 : 2.5,
                HeightSettable = family != "desk",
                TakesThePoint = family == "diffuser",
                LocationRises = family != "column",
                BesideOnLevel = family == "beside" || family == "stuck" ? 1.0 : 0.0,
                Moves = family == "beside",
                RefusesALevel = family == "refusing",
            }, 30);
            symbol.Name = family;
            var up = one.GetProperty("riser").GetBoolean();
            var run = doc.Add(new Element
            {
                Location = new LocationCurve { Curve = new Curve {
                    From = new XYZ(0, 0, up ? 0 : 3000 / 304.8), To = one.GetProperty("slope").GetBoolean() ? new XYZ(4800 / 304.8, 0, 6600 / 304.8)
                        : new XYZ(up ? 0 : 6000 / 304.8, 0, 3000 / 304.8) } },
            }, 31);
            // The run's own level, none, or one under it - and never one at 0.
            var level = one.GetProperty("level").GetString();
            if (level != "none")
            {
                var low = doc.Add(new Level(), 3); low.Name = "Low"; low.ProjectElevation = 2500 / 304.8;
                if (level == "own")
                    run.With("Reference Level", StorageType.ElementId, new ElementId(1), BuiltInParameter.RBS_START_LEVEL_PARAM);
            }
            return Along.Run(doc, run, symbol, up ? 750 : 1500, 0);
        }

        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    var doc = Made();
                    object said;
                    try
                    {
                        said = one.GetProperty("card").GetString() == "along" ? AlongOne(doc, one)
                            : one.GetProperty("card").GetString() == "levels"
                            ? Levels.Run(doc, one.GetProperty("heights").EnumerateArray().Select(v => v.GetDouble()).ToList(),
                                one.GetProperty("names").EnumerateArray().Select(v => v.GetString()).ToList())
                            : Copy.Run(new List<Element> { doc.Model["21"], doc.Model["22"] }, one.GetProperty("from").GetString(),
                                one.GetProperty("to").GetString());
                    }
                    catch (Exception failure) { said = new { threw = failure.ToString() }; }
                    Console.WriteLine(JsonSerializer.Serialize(said));
                }
            return 0;
        }
    }
}
"""


def levels(heights, names):
    return {"card": "levels", "heights": heights, "names": names}


def along(family, riser=False, level="none", slope=False):
    """Level at 3000 mm, 6000 long; or a riser; or 6000 long and 3600 up on its way."""
    return {"card": "along", "family": family, "riser": riser, "level": level, "slope": slope}


def copy(source, target):
    return {"card": "copy", "from": source, "to": target}


CASES = [levels([10800, 14400], ["Heron A"]), levels([3600, 14400], ["Heron A", "l2"]),
         levels([3600, 18.5], ["Heron A", "Low"]), levels([10800], ["No {such"]), levels([10800], ["Heron A", "Heron B"]),
         copy("Length", "Comments"), copy("Type Name", "Comments"), copy("Type Mark", "Mark"), copy("Base Offset", "Length"),
         copy("Mark", "Comments"), copy("Comments", "Description"), copy("Top Offset", "Snapping"), copy("Nothing", "Comments"),
         copy("Base Offset", "Top Offset"), copy("Area", "Base Offset"), copy("Width", "Base Offset"),
         along("desk"), along("diffuser"), along("lifted"), along("column"), along("desk", True), along("lifted", True),
         along("diffuser", level="own"), along("lifted", level="below"), along("column", level="own"),
         along("beside", level="own"), along("stuck", level="own"), along("refusing", level="own"),
         along("lifted", True, "own"), along("desk", level="own"),
         along("diffuser", level="own", slope=True), along("diffuser", level="below", slope=True), along("lifted", level="own", slope=True)]


def run(tfm, work):
    parts = {}
    for key, card in (("levels", "create-levels"), ("copy", "copy-parameter-value"), ("along", "distribute-along-run")):
        with io.open(os.path.join(FRAGMENTS, card, "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
            parts[key] = handle.read()
    with io.open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as handle:
        handle.write(STAND_INS + HARNESS.replace("%(levels)s", parts["levels"]).replace("%(copy)s", parts["copy"])
                     .replace("%(along)s", parts["along"])
                     .replace("%(onlevel)s", "onLevel" if "var onLevel" in parts["along"] else "new List<string>()"))
    with io.open(os.path.join(work, "HeronDelete.csproj"), "w", encoding="utf-8") as handle:
        handle.write(RUNNER.PROJECT % tfm)
    with io.open(os.path.join(work, "cases.json"), "w", encoding="utf-8") as handle:
        json.dump(CASES, handle)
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
    print("Each level has its own reason, and what was not copied says why (rows 5b-2647, 5b-2648)")
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-everyday-")
    try:
        said = run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(said is not None, "the three cards' C# builds and answers every case (%s)" % tfm):
        return 1

    def told(answer):
        return "%s %s" % (answer.get("refused") or "", " ".join(answer.get("findings") or []))

    one_name, own_reasons, metres, no_name, spare, \
        kinds, by_type, mark, locked, empty, on_type, snapped, missing, good, area, size, \
        desk, diffuser, lifted, column, desk_up, lifted_up, \
        own, below, rises, beside, stuck, refusing, up_own, floor, slope_own, slope_below, slope_lifted = said
    print("\n1. Levels")
    check(one_name.get("created") == 2 and '"Heron A" at 10800 mm' in told(one_name)
          and "14400 mm with NO NAME GIVEN" in told(one_name), "two heights and one name: the one nobody named is said")
    text = own_reasons.get("refused") or ""
    check(own_reasons.get("created") == 0 and '"Heron A" at 3600 mm - level "L1" already stands at that height' in text
          and '"l2" at 14400 mm - level "L2" already has that name' in text, "all skipped: each for its own reason")
    check(own_reasons.get("alreadyThere") == [3600] and own_reasons.get("typed") == [3600, 14400],
          "and the heights stay in millimetres")
    check(metres.get("created") == 1 and '"Low" at 18.5 mm' in told(metres) and not metres.get("refused")
          and "already stands" in " ".join(metres.get("skipped") or []), "a low level is made, and its height said in mm")
    check("would not take the name" in told(no_name) and "Heron L" in told(no_name), "a name Revit will not take is said")
    check('"Heron B"' in told(spare) and "no height" in told(spare), "a name with no height beside it is said")

    print("\n2. Copied values")
    check(kinds.get("typeMismatch") is True and "measured number" in (kinds.get("refused") or "")
          and "holds text" in kinds["refused"] and kinds["held"] == ["old", "old"], "a length into text: which holds what")
    check(by_type.get("copied") == 2 and by_type["held"] == ["Generic - 200mm"] * 2 and "TYPE's value" in told(by_type),
          "Type Name is read from the type, and said to be the type's")
    check(mark.get("copied") == 2 and mark["held"] == ["W1", "W1"] and "TYPE's value" in told(mark), "so is a type parameter")
    check(locked.get("copied") == 0 and "READ-ONLY" in (locked.get("refused") or "") and "NOTHING WAS COPIED" in locked["refused"],
          "a read-only parameter: the reason, and that nothing was copied")
    check(empty.get("sourceEmpty") == 2 and not empty.get("refused") and "NOTHING WAS COPIED" in told(empty)
          and empty["held"] == ["old", "old"], "an empty source: nothing copied, nothing blanked, and no refusal")
    check("on its TYPE" in (on_type.get("refused") or ""), "a target on the type is never written, and said")
    check(snapped.get("copied") == 0 and snapped["held"] == ["7", "7"] and "put back" in (snapped.get("refused") or ""),
          "a value stored otherwise is put back")
    check("neither has its type" in (missing.get("refused") or ""), "a source nobody has is said")
    check(good.get("copied") == 2 and good["held"] == ["1", "1"] and not good.get("refused"), "one number into another is copied")
    check(area.get("copied") == 0 and area.get("typeMismatch") is True and area["held"] == ["1", "1"]
          and "is measured as area" in (area.get("refused") or "") and "as length" in area["refused"],
          "an area is not copied into a length (row 5b-2654)")
    check(size.get("copied") == 2 and size["held"] == ["2", "2"] and not size.get("refused"), "a duct size into a length still is")

    print("\n3. Pieces along a run (row 5b-2641)")
    check(desk.get("placed") == 5 and "do not stand on the run in plan" not in told(desk)
          and "5 of 5 do NOT stand at the run's height: they are at 0 mm" in told(desk),
          "a desk whose origin was moved is on the run in plan, and not at its height")
    check(diffuser.get("heights") == [3000] * 5 and "they stand at 3000 mm" in told(diffuser), "one that takes the point's height")
    check(lifted.get("heights") == [3000] * 5 and "they stand at 3000 mm" in told(lifted)
          and "do not stand" not in told(lifted), "one whose height is written, and read back")
    check(column.get("heights") == [3000] * 5 and "they stand at 3000 mm" in told(column),
          "one whose location point does not rise with it is read by its body")
    check(desk_up.get("placed") == 0 and desk_up.get("left") == 0 and "a spot another one is on" in (desk_up.get("refused") or ""),
          "desks up a riser: refused, and none left")
    check(lifted_up.get("heights") == [0, 750, 1500, 2250, 3000] and lifted_up.get("placed") == 5, "the others stand up the riser")

    print("\n4. Each on a level, at the same height (row 5b-2934)")
    line = [0, 1500, 3000, 4500, 6000]

    def each(answer, words):
        said_of = answer.get("onLevel") or []
        return len(said_of) == 5 and all(words in one for one in said_of)

    check(own.get("levels") == ["L1"] * 5 and own.get("heights") == [3000] * 5 and each(own, "L1 - the run's own level"),
          "the run's own level, and the run's height though that level is at 3600 mm")
    check(below.get("levels") == ["Low"] * 5 and below.get("heights") == [3000] * 5
          and each(below, "Low - the nearest level at or below it"), "a run with none: the nearest under it, and the height written from it")
    check(rises.get("levels") == ["L1"] * 5 and rises.get("heights") == [3000] * 5, "one whose location point does not rise")
    check(beside.get("levels") == ["L1"] * 5 and beside.get("along") == line and beside.get("heights") == [3000] * 5,
          "one that lands beside its point is moved onto it, and keeps its level")
    check(stuck.get("levels") == ["none"] * 5 and stuck.get("along") == line and stuck.get("left") == 5 and stuck.get("placed") == 5
          and each(stuck, "NO LEVEL - placed on L1 it stands"), "one that will not move is placed as before, once, and told as on no level")
    check(refusing.get("levels") == ["none"] * 5 and refusing.get("left") == 5 and each(refusing, "NO LEVEL - Revit would not place it on L1"),
          "one Revit will not put on a level is placed as before, with why")
    check(each(lifted, "NO LEVEL - the run has no level of its own and none stands at or below it"), "no level under the run: said")
    check(up_own.get("heights") == [0, 750, 1500, 2250, 3000] and up_own.get("levels") == ["L1"] * 5, "up a riser, each at its own height")
    check(floor.get("levels") == ["L1"] * 5 and floor.get("heights") == [3600] * 5 and floor.get("left") == 5
          and "do NOT stand at the run's height: they are at 3600 mm" in told(floor),
          "one that stands on the floor whatever it is asked is on its own level's floor, not at 0, and told")
    check("By level: 5 on L1" in told(own) and "By level: 5 on NO LEVEL" in told(stuck), "and the summary counts them by level")
    check(not desk_up.get("onLevel"), "nothing placed, no level told")
    climbs, steps = [3000, 3900, 4800, 5700, 6600], [0, 1200, 2400, 3600, 4800]
    check(slope_own.get("heights") == climbs and slope_own.get("along") == steps and slope_own.get("levels") == ["L1"] * 5
          and each(slope_own, "L1 - the run's own level"), "a sloped run: each on the run's level, and at its own height on the slope")
    check(slope_below.get("heights") == climbs and slope_below.get("levels") == ["Low"] + ["L1"] * 4,
          "a sloped run with no level: each on the nearest under IT")
    check(slope_lifted.get("heights") == climbs and slope_lifted.get("levels") == ["L1"] * 5, "one whose height is written, up the slope")
    print()
    print("%d FAILED" % len(RUNNER.FAILURES) if RUNNER.FAILURES else "All passed.")
    return 1 if RUNNER.FAILURES else 0


if __name__ == "__main__":
    sys.exit(main())
