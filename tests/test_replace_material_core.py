#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A material swap changes the material and nothing else of a wall, floor or roof type.

    python tests/test_replace_material_core.py             # this repository
    python tests/test_replace_material_core.py <folder>    # another copy of it

WHY THIS EXISTS
---------------
Row 5b-2458, Revit 2024, 2026-12-27. REPLACE_MATERIAL version 5 swapped two
layers of a wall type whose core was one layer of four; the type came back with
all four in the core, kept, and the answer said "2 layer(s) changed". It had
handed the layers back with CompoundStructure.SetLayers, which Revit's own note
calls a complete reset: all layers core, no variable layer, no structural
material, no regions.

HOW, AND WHAT IT CANNOT SAY
---------------------------
fragment.cs is compiled whole against a small stand-in whose SetLayers does what
Revit's note says, and whose SubTransaction really puts a type back. And every
card is read for that call: none may make it without saying here why.

What Revit itself keeps is NEEDS-CHECKING Group UM. Exits 3 when .NET is absent
or cannot build here, which is NOT a pass.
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
FRAGMENTS = os.path.join(ROOT, "brain", "fragments")

# A card that calls it, and why it may: it makes a build-up from nothing and sets
# the core, the variable layer and the wrapping itself. None does today.
MAY_RESET = {}

STAND_INS = r"""
namespace HeronSwap.Stand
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
    public class UV { public double U, V; public UV(double u, double v) { U = u; V = v; } }
    public class BoundingBoxUV { public UV Min, Max; }
    public enum ShellLayerType { Exterior, Interior }
    public enum MaterialFunctionAssignment { Structure, Finish1, Insulation }
    public enum StructDeckEmbeddingType { Invalid }
    public enum EndCapCondition { None }
    public enum OpeningWrappingCondition { None, ExteriorAndInterior }
    public enum WallSweepType { Sweep, Reveal }
    public enum WallSide { Exterior }
    public enum DistanceMeasuredFrom { Base }
    public enum RectangularGridSegmentOrientation { Vertical, Horizontal }
    public class WallSweepInfo
    {
        public int Id = 1; public ElementId ProfileId = new ElementId(70), MaterialId = new ElementId(10); public WallSide WallSide;
        public DistanceMeasuredFrom DistanceMeasuredFrom; public double Distance = 3, WallOffset, DefaultSetback;
        public bool CutsWall, IsCutByInserts, IsProfileFlipped, IsFixed, IsVertical;
    }
    public class CompoundStructureLayer { public ElementId MaterialId; public double Width; public MaterialFunctionAssignment Function; public bool Wraps; }

    public class CompoundStructure
    {
        public List<CompoundStructureLayer> Layers = new List<CompoundStructureLayer>();
        public int Outside, Inside, Variable = -1, Structural = -1; public bool Split, Refuses, Loses;
        public OpeningWrappingCondition OpeningWrapping = OpeningWrappingCondition.ExteriorAndInterior;
        public EndCapCondition EndCap; public double CutoffHeight = 4, SampleHeight = 20;
        public List<WallSweepInfo> Sweeps = new List<WallSweepInfo>();
        public CompoundStructure Copy()
        {
            var c = (CompoundStructure)MemberwiseClone();
            c.Layers = Layers.Select(l => new CompoundStructureLayer { MaterialId = l.MaterialId, Width = l.Width, Function = l.Function, Wraps = l.Wraps }).ToList();
            return c;
        }
        public int LayerCount { get { return Layers.Count; } }
        public int VariableLayerIndex { get { return Variable; } }
        public int StructuralMaterialIndex { get { return Structural; } }
        public bool IsVerticallyCompound { get { return Split; } }
        public int GetNumberOfShellLayers(ShellLayerType side) { return side == ShellLayerType.Exterior ? Outside : Inside; }
        public int GetFirstCoreLayerIndex() { return Outside; }
        public int GetLastCoreLayerIndex() { return Layers.Count - 1 - Inside; }
        public MaterialFunctionAssignment GetLayerFunction(int i) { return Layers[i].Function; }
        public double GetLayerWidth(int i) { return Layers[i].Width; }
        public ElementId GetMaterialId(int i) { return Layers[i].MaterialId; }
        public void SetMaterialId(int i, ElementId id)
        {
            if (Refuses) throw new InvalidOperationException("The material cannot be set here.");
            Layers[i].MaterialId = id;
        }
        public bool ParticipatesInWrapping(int i) { return Layers[i].Wraps; }
        public ElementId GetDeckProfileId(int i) { return ElementId.InvalidElementId; }
        public StructDeckEmbeddingType GetDeckEmbeddingType(int i) { return StructDeckEmbeddingType.Invalid; }
        public IList<WallSweepInfo> GetWallSweepsInfo(WallSweepType kind) { return kind == WallSweepType.Sweep ? Sweeps : new List<WallSweepInfo>(); }
        public IList<int> GetRegionIds() { return Enumerable.Range(0, Layers.Count).ToList(); }
        public IList<int> GetExtendableRegionIds(bool top) { return new List<int> { 0 }; }
        public int GetLayerAssociatedToRegion(int region) { return region; }
        public BoundingBoxUV GetRegionEnvelope(int region) { return new BoundingBoxUV { Min = new UV(region, 0), Max = new UV(region + 1, 20) }; }
        public IList<int> GetSegmentIds() { return new List<int> { 5 }; }
        public RectangularGridSegmentOrientation GetSegmentOrientation(int segment) { return RectangularGridSegmentOrientation.Vertical; }
        public IList<int> GetAdjacentRegions(int segment) { return new List<int> { 0, 1 }; }
        public void GetSegmentEndPoints(int segment, int region, out UV from, out UV to) { from = new UV(1, 0); to = new UV(1, 20); }
        public IList<CompoundStructureLayer> GetLayers() { return Copy().Layers; }
        // Revit's note on it, line by line.
        public void SetLayers(IList<CompoundStructureLayer> layers)
        {
            Layers = layers.ToList(); Outside = 0; Inside = 0; Variable = -1; Structural = -1; Split = false;
        }
        public string Said()
        {
            return string.Format("core {0}-{1} variable {2} structural {3} split {4} of {5}", Outside + 1, Layers.Count - Inside,
                Variable + 1, Structural + 1, Split ? "yes" : "no", string.Join(",", Layers.Select(l => l.MaterialId.ToString())));
        }
    }

    public enum StorageType { ElementId, Double }
    public class Definition { public string Kind = "autodesk.spec.aec:material"; public object GetDataType() { return Kind; } }
    public class InternalDefinition : Definition { public bool VariesAcrossGroups; }
    public class Parameter
    {
        public StorageType StorageType = StorageType.ElementId; public bool IsReadOnly; public Definition Definition = new InternalDefinition();
        public ElementId Held; public ElementId AsElementId() { return Held; } public void Set(ElementId id) { Held = id; }
    }
    public class Category { public Material Material; }
    public class Element
    {
        public Category Category; public ElementId Id, TypeId = ElementId.InvalidElementId, GroupId = ElementId.InvalidElementId; public string Name = "";
        public List<Parameter> Own = new List<Parameter>(); public IEnumerable Parameters { get { return Own; } }
        public ElementId GetTypeId() { return TypeId; }
    }
    public class Material : Element { }
    public class ElementType : Element { public string FamilyName = "Basic Wall"; }
    public class HostObjAttributes : ElementType
    {
        public CompoundStructure Held;
        public CompoundStructure GetCompoundStructure() { return Held == null ? null : Held.Copy(); }
        public void SetCompoundStructure(CompoundStructure s) { Held = s.Copy(); if (s.Loses) Held.Variable = -1; }
    }
    public class WallType : HostObjAttributes { }
    public class RoofType : HostObjAttributes { }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private readonly IEnumerable<Element> _all;
        public FilteredElementCollector(Document doc) { _all = doc.Model.Values; }
        public FilteredElementCollector WhereElementIsNotElementType() { return this; }
        public FilteredElementCollector WhereElementIsElementType() { return this; }
        public IEnumerator<Element> GetEnumerator() { return _all.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
    public class Document
    {
        public Dictionary<string, Element> Model = new Dictionary<string, Element>();
        public Element GetElement(ElementId id) { Element found; return Model.TryGetValue(id.ToString(), out found) ? found : null; }
    }
    public class SubTransaction : IDisposable
    {
        private readonly Document _doc; private bool _open; private Dictionary<HostObjAttributes, CompoundStructure> _was;
        public SubTransaction(Document doc) { _doc = doc; }
        public void Start() { _open = true; _was = _doc.Model.Values.OfType<HostObjAttributes>().ToDictionary(t => t, t => t.GetCompoundStructure()); }
        public void Commit() { _open = false; }
        public void RollBack() { _open = false; foreach (var p in _was) p.Key.Held = p.Value; }
        public void Dispose() { if (_open) RollBack(); }
    }
}
"""

HARNESS = r"""
namespace HeronSwap
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using HeronSwap.Stand;

    public static class Program
    {
        static object[] Swap(Document doc, IList<Element> elements, Material findMaterial, Material replaceMaterial, string leaveOut)
        {
#line 1 "replace-material/fragment.cs"
//%card%
#line default
            return new object[] { layersChanged, parametersChanged, string.Join(" // ", findings), //%putback%, //%refused% };
        }

        static CompoundStructure Four(params long[] materials)
        {
            var widths = new[] { 20, 100, 16, 16 };
            var s = new CompoundStructure { Outside = 1, Inside = materials.Length - 2, Structural = 1 };
            for (var i = 0; i < materials.Length; i++)
                s.Layers.Add(new CompoundStructureLayer { MaterialId = new ElementId(materials[i]), Width = widths[i] / 304.8, Wraps = i != 1,
                    Function = i == 1 ? MaterialFunctionAssignment.Structure : MaterialFunctionAssignment.Finish1 });
            return s;
        }

        public static int Main(string[] args)
        {
            var doc = new Document();
            var old = new Material { Id = new ElementId(10), Name = "Gypsum" };
            var fresh = new Material { Id = new ElementId(11), Name = "Plywood" };
            var wall = new WallType { Id = new ElementId(1), Name = "One core layer", Held = Four(12, 13, 10, 10) };
            var roof = new RoofType { Id = new ElementId(2), Name = "Sloped insulation", FamilyName = "Basic Roof", Held = Four(10, 13, 12) };
            roof.Held.Variable = 0;
            var split = new WallType { Id = new ElementId(3), Name = "Two storeys of brick", Held = Four(10, 13, 12) };
            split.Held.Split = true; split.Held.Sweeps.Add(new WallSweepInfo());
            var loses = new RoofType { Id = new ElementId(4), Name = "Loses its slope", FamilyName = "Basic Roof", Held = Four(10, 13, 12) };
            loses.Held.Variable = 0; loses.Held.Loses = true; loses.Own.Add(new Parameter { Held = old.Id });
            var refuses = new WallType { Id = new ElementId(5), Name = "Refuses", Held = Four(10, 13, 12) };
            refuses.Held.Refuses = true;
            // Row 5b-2593: By Category on every layer, one of them shown in the material asked for.
            var plain = new WallType { Id = new ElementId(6), Name = "By Category", Held = Four(-1, -1, 13), Category = new Category { Material = old } };
            var other = new WallType { Id = new ElementId(7), Name = "One layer By Category", Held = Four(13, -1), Category = new Category() };
            foreach (Element each in new Element[] { old, fresh, wall, roof, split, loses, refuses, plain, other }) doc.Model[each.Id.ToString()] = each;

            foreach (var type in new HostObjAttributes[] { wall, roof, split, loses, refuses, plain, other })
            {
                var before = type.Held.Said();
                var said = Swap(doc, new List<Element> { new Element { Id = new ElementId(100), TypeId = type.Id } }, old, fresh, "none");
                Console.WriteLine(JsonSerializer.Serialize(new { name = type.Name, before, after = type.Held.Said(),
                    layers = said[0], parameters = said[1], words = said[2], putBack = said[3], refused = said[4] }));
            }
            return 0;
        }
    }
}
"""


def card(name, *parts):
    with io.open(os.path.join(FRAGMENTS, name, *parts), encoding="utf-8") as handle:
        return handle.read()


def build_and_run(tfm, work):
    code = card("replace-material", "impl", "any", "fragment.cs")
    text = (STAND_INS + HARNESS).replace("//%card%", code).replace(
        "//%putback%", 'string.Join(",", putBack.Select(id => id.ToString()))' if "var putBack" in code else '""').replace(
        "//%refused%", "refused" if "var refused" in code else '""')
    with io.open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as fh:
        fh.write(text)
    with io.open(os.path.join(work, "HeronDelete.csproj"), "w", encoding="utf-8") as fh:
        fh.write(RUNNER.PROJECT % tfm)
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
    lines = (ran.stdout or b"").decode("utf-8", "replace").splitlines()
    if ran.returncode != 0 or len(lines) != 7:
        print("\n".join("    " + line for line in lines[-25:]))
        return None
    return [json.loads(line) for line in lines]


def who_resets():
    print("Every card, for the call that resets a build-up")
    found = []
    for name in sorted(os.listdir(FRAGMENTS)):
        for folder, _, files in os.walk(os.path.join(FRAGMENTS, name, "impl")):
            for one in files:
                if one.endswith(".cs"):
                    with io.open(os.path.join(folder, one), encoding="utf-8") as handle:
                        lines = [line.split("//", 1)[0] for line in handle]
                    if any(re.search(r"\.\s*SetLayers\s*\(", line) for line in lines):
                        found.append(name)
    unsaid = sorted(set(found) - set(MAY_RESET))
    check(not unsaid, "no card calls SetLayers without saying why in MAY_RESET%s"
          % (" - it makes every layer core: " + ", ".join(unsaid) if unsaid else ""))
    stale = sorted(set(MAY_RESET) - set(found))
    check(not stale, "and MAY_RESET names no card that does not%s" % (": " + ", ".join(stale) if stale else ""))


def main():
    who_resets()
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return 1 if RUNNER.FAILURES else RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-swap-")
    try:
        said = build_and_run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return 1 if RUNNER.FAILURES else RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    print("\nREPLACE_MATERIAL, run against the stand-in")
    if not check(said is not None, "the card's C# builds and answers for seven types (%s)" % tfm):
        return 1
    wall, roof, split, loses, refuses, plain, other = said
    for one, new, count in ((wall, "12,13,11,11", 2), (roof, "11,13,12", 1), (split, "11,13,12", 1)):
        wanted = one["before"].rsplit(" of ", 1)[0] + " of " + new
        check(one["after"] == wanted and one["layers"] == count and one["putBack"] == "",
              "'%s': the material alone changed - was %s, is %s" % (one["name"], one["before"], one["after"]))
        check(one["refused"] == "", "    and nothing was refused")
        check("read back as they were" in one["words"], "    and the answer says the rest was read back")
    check("1 sweep(s) or reveal(s) built into the wall types hold 'Gypsum'" in split["words"],
          "a sweep built into the type that holds the old material is said, not left to be found")
    check(loses["after"] == loses["before"] and loses["putBack"] == "4" and loses["layers"] == 0 and loses["parameters"] == 0,
          "a type that would lose its variable layer is put back whole, its own parameter too")
    check("'Loses its slope' WAS PUT BACK AS IT WAS" in loses["words"] and "the variable layer was layer 1 and would be none" in loses["words"],
          "    and named, with what would have changed")
    check(refuses["after"] == refuses["before"] and refuses["putBack"] == "5" and "Revit refused it - The material cannot be set here."
          in refuses["words"], "a type whose material Revit refuses is put back and named, in Revit's words")
    check(all("1 type(s) were NOT changed and still hold 'Gypsum'" in one["refused"] for one in (loses, refuses)),
          "    and when nothing else changed the answer is a refusal, not that nothing needed changing")
    check("'By Category' (2 of 3 layer(s), which show 'Gypsum' because their category has it in Object Styles)" in plain["words"]
          and "no material of their own and there was nothing to replace" in plain["words"],
          "a type whose layers are By Category is told so, with where the material it shows comes from (row 5b-2593)")
    check("'One layer By Category' (1 of 2 layer(s))" in other["words"] and other["layers"] == plain["layers"] == 0
          and other["refused"] == plain["refused"] == "", "    and nothing changed, which is not a refusal")
    check(not any("By Category" in one["words"] for one in (wall, roof, split, loses, refuses)),
          "    and a type with a material on every layer hears nothing of it")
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
