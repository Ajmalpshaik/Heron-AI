#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
An energy model is not started on a model that reaches past 500 m unasked.

    python tests/test_energy_reach_run.py
    python tests/test_energy_reach_run.py <folder>    # another copy of it

WHAT WAS SEEN, on Revit 2024, 2026-12-28 (row 5b-3150)
CREATE_ENERGY_MODEL version 1, on a model whose parts stood 2.8 km apart, ran for 5.5
minutes, took 24 GB and could not be stopped. Nothing on the card looked first.

HOW, AND WHAT IT CANNOT SAY
CREATE_ENERGY_MODEL runs whole against a small stand-in model (tests/support/cards_run.py)
that counts the energy models made. RUN_HEATING_COOLING_LOADS carries the same look as a
copy, and is held to it here word for word. How long Revit takes, and what of a model it
builds from, is NEEDS REAL REVIT.
"""

import os
import re
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "support"))
import cards_run as RUN                                           # noqa: E402

check = RUN.check
CARDS = {"energy": "create-energy-model"}

HARNESS = r"""
#define REVIT2024_OR_GREATER
namespace HeronReach.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public enum BuiltInCategory { None, OST_Rooms, OST_MEPSpaces, OST_Mass, OST_Walls, OST_Floors, OST_Roofs, OST_Ceilings, OST_Columns,
        OST_StructuralColumns, OST_StructuralFoundation, OST_CurtaSystem, OST_Furniture }
    public enum BuiltInParameter { WALL_ATTR_ROOM_BOUNDING }
    public enum AnalysisMode { BuildingElements, RoomsOrSpaces }
    public class ElementId
    {
        public static readonly ElementId InvalidElementId = new ElementId(-1L);
        private readonly long _value;
        public ElementId(long value) { _value = value; }
        public override string ToString() { return _value.ToString(); }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other)._value == _value; }
        public override int GetHashCode() { return _value.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public class XYZ
    {
        public double X, Y, Z;
        public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; }
        public double DotProduct(XYZ o) { return X * o.X + Y * o.Y + Z * o.Z; }
        public double DistanceTo(XYZ o) { return Math.Sqrt((X - o.X) * (X - o.X) + (Y - o.Y) * (Y - o.Y) + (Z - o.Z) * (Z - o.Z)); }
    }
    public class BoundingBoxXYZ { public XYZ Min, Max; }
    public class Category { public string Name; }
    public class Parameter { public int Holds; public int AsInteger() { return Holds; } }
    public class Element
    {
        public ElementId Id, OfType = ElementId.InvalidElementId; public string Name = ""; public Category Category; public BuiltInCategory Kind; public BoundingBoxXYZ Box; public bool Throws; public int Bounds = -1;
        public bool InView;
        public BoundingBoxXYZ get_BoundingBox(View view) { if (Throws) throw new InvalidOperationException("no box"); return Box; }
        public ElementId GetTypeId() { return OfType; }
        public Parameter get_Parameter(BuiltInParameter which) { return Bounds < 0 ? null : new Parameter { Holds = Bounds }; }
    }
    public class View : Element { }
    public class View3D : View { }
    public class RevitLinkInstance : Element { }
    public class EnergyDataSettings
    {
        public AnalysisMode AnalysisType; public bool UseCurrentViewOnly, IsExportShadingSurfacesEnabled, IsExportMullionsEnabled, IsExportSimplifiedCurtainSystemsEnabled;
        public static EnergyDataSettings GetFromDocument(Document doc) { return doc.Energy; }
    }
    public enum EnergyAnalysisDetailModelTier { Final }
    public enum EnergyModelType { AnalysisMode }
    public class EnergyAnalysisDetailModelOptions { public EnergyAnalysisDetailModelTier Tier; public EnergyModelType EnergyModelType; public bool IncludeShadingSurfaces, ExportMullions, SimplifyCurtainSystems; }
    public class EnergyAnalysisDetailModel : Element
    {
        public EnergyAnalysisDetailModelTier Tier;
        public static EnergyAnalysisDetailModel GetMainEnergyAnalysisDetailModel(Document doc) { return doc.Main; }
        public static EnergyAnalysisDetailModel Create(Document doc, EnergyAnalysisDetailModelOptions options) { doc.Made++; doc.Main = new EnergyAnalysisDetailModel { Id = new ElementId(900L) }; return doc.Main; }
        public IList<int> GetAnalyticalSpaces() { return new List<int> { 1 }; }
        public IList<int> GetAnalyticalSurfaces() { return new List<int> { 1 }; }
        public IList<int> GetAnalyticalOpenings() { return new List<int>(); }
    }
    public class Document
    {
        public int Made; public bool IsFamilyDocument; public EnergyDataSettings Energy = new EnergyDataSettings(); public EnergyAnalysisDetailModel Main; public View ActiveView;
        public List<Element> Model = new List<Element>();
        public Element GetElement(ElementId id) { return Model.FirstOrDefault(e => e.Id == id); }
    }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private IEnumerable<Element> _from;
        public FilteredElementCollector(Document doc) { _from = doc.Model.ToList(); }
        public FilteredElementCollector(Document doc, ElementId view) { _from = doc.Model.Where(e => e.InView).ToList(); }
        public FilteredElementCollector OfClass(Type type) { _from = _from.Where(e => type.IsInstanceOfType(e)); return this; }
        public FilteredElementCollector OfCategory(BuiltInCategory which) { _from = _from.Where(e => e.Kind == which); return this; }
        public FilteredElementCollector WhereElementIsNotElementType() { return this; }
        public IList<Element> ToElements() { return _from.ToList(); }
        public IEnumerator<Element> GetEnumerator() { return _from.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
}

namespace HeronReach
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronReach.Stand;
    using Said = System.Collections.Generic.Dictionary<string, object>;

    public static class Program
    {
        public static Said Energy(Document doc, bool evenIfFarApart)
        {
#line 1 "create-energy-model/fragment.cs"
%(energy)s
#line default
            return %(energy.said)s;
        }

        // Each word is one thing in the model: its kind, and where it stands along x, y and z in metres. A box is 1 m each way.
        public static void Main(string[] args)
        {
            foreach (var one in JsonDocument.Parse(File.ReadAllText(args[0])).RootElement.EnumerateArray())
            {
                var asked = one.EnumerateArray().Select(x => x.GetString()).ToList();
                var doc = new Document { ActiveView = new View3D { Id = new ElementId(1L) } };
                var id = 10;
                foreach (var word in asked.Where(w => w.Contains(":")))
                {
                    var bits = word.Split(':'); var at = bits[1].Split(',').Select(double.Parse).ToArray(); const double m = 1 / 0.3048;
                    var size = bits.Length > 2 ? double.Parse(bits[2]) : 1;
                    var put = bits[0].Contains("link") ? new RevitLinkInstance() : new Element();
                    put.Id = new ElementId(++id); put.Name = bits[0] + " " + id; put.Category = new Category { Name = bits[0] };
                    put.Kind = bits[0] == "wall" ? BuiltInCategory.OST_Walls : bits[0] == "space" ? BuiltInCategory.OST_MEPSpaces : bits[0] == "mass" ? BuiltInCategory.OST_Mass
                        : bits[0] == "chair" ? BuiltInCategory.OST_Furniture : bits[0] == "unread" ? BuiltInCategory.OST_Walls : bits[0] == "unplaced" ? BuiltInCategory.OST_Rooms : BuiltInCategory.None;
                    if (bits[0] == "unread") put.Throws = true;
                    else if (bits[0] != "unplaced") put.Box = new BoundingBoxXYZ { Min = new XYZ(at[0] * m, at[1] * m, at[2] * m), Max = new XYZ((at[0] + size) * m, (at[1] + 1) * m, (at[2] + 1) * m) };
                    put.InView = at[0] < 100;
                    if (put is RevitLinkInstance) { put.OfType = new ElementId(5L); doc.Model.Add(new Element { Id = new ElementId(5L), Bounds = bits[0] == "boundinglink" ? 1 : 0 }); }
                    doc.Model.Add(put);
                }
                doc.IsFamilyDocument = asked.Contains("family");
                doc.Energy.UseCurrentViewOnly = asked.Contains("view only");
                doc.Energy.AnalysisType = asked.Contains("by spaces") ? AnalysisMode.RoomsOrSpaces : AnalysisMode.BuildingElements;
                var answer = Energy(doc, asked.Contains("yes"));
                answer["_made"] = doc.Made;
                Console.WriteLine(JsonSerializer.Serialize(answer));
            }
        }
    }
}
"""

NO, KEPT = RUN.REFUSED, RUN.KEPT
YES_WORD = "evenIfFarApart=true"
# what is asked: (the case, the outcome word, words the answer holds, words it must not hold)
CASES = {
    "two walls 600 m apart": (["wall:0,0,0", "wall:600,0,0"], NO, ["reach 601 m from end to end", '"wall 11" (id 11) at 0, ', '"wall 12" (id 12) at 601, ', YES_WORD, "Past 500 m"], []),
    "the same, and yes": (["wall:0,0,0", "wall:600,0,0", "yes"], KEPT, ["Run although it reaches 601 m", "id 11", "id 12"], []),
    "two walls 400 m apart": (["wall:0,0,0", "wall:400,0,0"], KEPT, ["reaches 401 m from end to end"], [YES_WORD]),
    "across the corners, 400 m each way": (["wall:0,0,0", "space:400,400,0"], NO, ["reach 567 m", "space"], []),
    "three, the middle one named by nobody": (["wall:0,0,0", "wall:300,0,0", "mass:2800,0,0"], NO, ["reach 2801 m", "id 11", "id 13"], ["id 12"]),
    "one above the other": (["wall:0,0,0", "wall:0,0,700"], NO, ["reach 701 m"], []),
    "one element that long": (["wall:0,0,0:700"], NO, ["One element alone reaches that far", "id 11"], []),
    "a chair far away does not count": (["wall:0,0,0", "chair:900,0,0"], KEPT, ["reaches 2 m"], [YES_WORD]),
    "a link that bounds rooms": (["wall:0,0,0", "boundinglink:900,0,0"], NO, ["boundinglink"], []),
    "a link that does not": (["wall:0,0,0", "plainlink:900,0,0"], KEPT, [], [YES_WORD]),
    "a room that is not placed": (["wall:0,0,0", "unplaced:0,0,0"], KEPT, [], ["could not be measured"]),
    "one that will not be measured": (["wall:0,0,0", "unread:0,0,0"], KEPT, ["1 element(s) could not be measured"], []),
    "only the 3D view in front is built from": (["wall:0,0,0", "wall:600,0,0", "view only"], KEPT, ["reaches 2 m"], [YES_WORD]),
    "but never when it is by spaces": (["wall:0,0,0", "wall:600,0,0", "view only", "by spaces"], NO, ["reach 601 m"], []),
    "nothing in the model": ([], KEPT, [], ["from end to end"]),
    "a family": (["family"], NO, ["is a family"], []),
}


def look(bench, card):
    """The look, off a card's C#: from `var reaches` to the brace that closes it, comments and spaces left out."""
    with open(bench.path(card, "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
        found = re.search(r'(?ms)^var reaches = "";\n(.*?)^\}\n', handle.read())
    text = re.sub(r"(?m)^\s*//.*$|\s+//\s.*$|^#.*$", "", found.group(1)) if found else ""
    return re.sub(r"\s+", " ", text.replace("settings.", "es.").replace("NOTHING WAS RUN", "NOTHING WAS MADE"))


def body(bench):
    one, two = look(bench, "create-energy-model"), look(bench, "run-heating-cooling-loads")
    check(one and one == two, "RUN_HEATING_COOLING_LOADS looks exactly as CREATE_ENERGY_MODEL does", (one[:80], two[:80]))
    source = HARNESS
    if not one:                                                   # the older card has no yes to give
        check(False, "the card looks how far the model reaches before it runs")
    answers = bench.run(source, CARDS, [case[0] for case in CASES.values()])
    if answers is None:
        check(False, "the card's C# builds and runs")
        return
    for (label, (case, word, held, not_held)), answer in zip(CASES.items(), answers):
        said = str(answer)
        got = bench.word("create-energy-model", answer)
        check(got == word, "%s: %s" % (label, word), "%s - %s" % (got, said[:500]))
        for words in held:
            check(words in said, "%s: it says %r" % (label, words), said[:700])
        for words in not_held:
            check(words not in said, "%s: it does not say %r" % (label, words), said[:700])
        check(answer["_made"] == (0 if word == NO else 1), "%s: %s" % (label, "none made" if word == NO else "one made"), answer["_made"])


if __name__ == "__main__":
    sys.exit(RUN.suite("AN ENERGY MODEL LOOKS HOW FAR THE MODEL REACHES FIRST", body))
