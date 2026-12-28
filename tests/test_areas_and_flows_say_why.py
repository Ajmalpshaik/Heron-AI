#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
An area that got no tag, and an air terminal whose flow was not set, say why -
two cards run whole against a stand-in model.

    python tests/test_areas_and_flows_say_why.py             # this repository
    python tests/test_areas_and_flows_say_why.py <folder>    # another copy of it

WHY THIS EXISTS
---------------
Row 5b-2509: TAG_AREAS and SET_AIR_TERMINAL_FLOW named what they left out by its id
and gave no reason, so a modeller was told that something was not done and had to
find out why by hand.

HOW, AND WHAT IT CANNOT SAY
---------------------------
As tests/test_stands_where_asked.py: each fragment.cs is compiled whole against a
small stand-in and run on each case. The refusals are the stand-in's; what Revit
itself says is NEEDS-CHECKING Group VM. Exits 3 when .NET is absent or cannot build
here, which is NOT a pass.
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

ROOT = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else RUNNER.ROOT


def raw(card):
    with io.open(os.path.join(ROOT, "brain", "fragments", card, "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
        return handle.read()


STAND_INS = r"""
namespace HeronWhy.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public enum BuiltInCategory { OST_AreaTags = -1, OST_Areas = -2, OST_DuctTerminal = -3 }
    public enum BuiltInParameter { RBS_DUCT_FLOW_PARAM = -50 }
    public class ElementId
    {
        public static readonly ElementId InvalidElementId = new ElementId(-9L);
        private readonly long _value;
        public ElementId(long value) { _value = value; }
        public ElementId(BuiltInCategory which) { _value = (long)which; }
        public ElementId(BuiltInParameter which) { _value = (long)which; }
        public override string ToString() { return _value.ToString(System.Globalization.CultureInfo.InvariantCulture); }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other)._value == _value; }
        public override int GetHashCode() { return _value.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public class XYZ { public double X, Y, Z; }
    public class UV { public UV(double u, double v) { } }
    public class Location { }
    public class LocationPoint : Location { public XYZ Point = new XYZ(); }
    public class Category { public ElementId Id; public string Name = ""; }
    public enum StorageType { None, Double }
    public class Definition { public string Name; }

    // Way: "free" takes a value, "locked" is read-only, "says no" answers false,
    // "throws" is refused with a reason, "drops" takes it and reads back half.
    public class Parameter
    {
        public ElementId Id; public Definition Definition; public string Way = "free"; public double Number;
        public StorageType StorageType = StorageType.Double;
        public bool IsReadOnly { get { return Way == "locked"; } }
        public double AsDouble() { return Number; }
        public bool Set(double value)
        {
            if (Way == "throws") throw new InvalidOperationException("The value is out of range.\r\nParameter name: value");
            if (Way == "says no") return false;
            if (Way == "drops") { Way = "free"; Number = value / 2; return true; }
            Number = value; return true;
        }
    }
    public class Element
    {
        public Document Document; public ElementId Id, OwnerViewId = ElementId.InvalidElementId, LevelId = ElementId.InvalidElementId, TypeId = ElementId.InvalidElementId;
        public string Name { get; set; } = ""; public Category Category; public bool IsValidObject = true, Hidden; public Location Location;
        public List<Parameter> Parameters = new List<Parameter>();
        public bool IsHidden(View view) { return Hidden; }
        public ElementId GetTypeId() { return TypeId; }
        public Parameter get_Parameter(BuiltInParameter which) { return Parameters.FirstOrDefault(p => p.Id == new ElementId(which)); }
    }
    public class ElementType : Element { public string FamilyName = ""; }
    public class FamilySymbol : ElementType { public bool IsActive = true; public void Activate() { } }
    public class Level : Element { }
    public class AreaScheme : Element { }
    public enum ViewType { FloorPlan, AreaPlan }
    public class View : Element
    {
        public bool IsTemplate; public ViewType ViewType; public Level GenLevel;
        public ICollection<ElementId> GetDependentViewIds() { return new List<ElementId>(); }
        public ElementId GetPrimaryViewId() { return ElementId.InvalidElementId; }
        public bool GetCategoryHidden(ElementId id) { return false; }
    }
    public class ViewPlan : View { public AreaScheme AreaScheme; }

    // Way: "free" is tagged, "throws" is refused with a reason, "none" gets no tag and no
    // word, "type" gets a tag that keeps its own type.
    public class SpatialElement : Element { public double Area = 10; }
    public class Area : SpatialElement { public AreaScheme AreaScheme; public string Way = "free"; }
    public class AreaTag : Element
    {
        public Area Area; public bool Stuck;
        public void ChangeTypeId(ElementId id) { if (Stuck) throw new InvalidOperationException("This type is not valid here.\r\nParameter name: typeId"); TypeId = id; }
    }

    public enum ConnectorType { End, Curve }
    public enum Domain { DomainHvac, DomainPiping }
    public class MEPConnectorInfo { }
    public class MEPFamilyConnectorInfo : MEPConnectorInfo { public ElementId Tied; public ElementId GetAssociateFamilyParameterId(ElementId id) { return Tied; } }
    public class Connector { public ConnectorType ConnectorType; public Domain Domain; public ElementId Tied; public MEPConnectorInfo GetMEPConnectorInfo() { return new MEPFamilyConnectorInfo { Tied = Tied }; } }
    public class ConnectorManager { public List<Connector> Connectors = new List<Connector>(); }
    public class MEPModel { public ConnectorManager ConnectorManager = new ConnectorManager(); }
    public class FamilyInstance : Element { public MEPModel MEPModel; }

    public class Creator
    {
        public Document Of;
        public AreaTag NewAreaTag(ViewPlan plan, Area area, UV at)
        {
            if (area.Way == "throws") throw new InvalidOperationException("The area is not in this plan.\r\nParameter name: area");
            if (area.Way == "none") return null;
            return Of.Add(900 + Of.Model.Count, new AreaTag { Area = area, OwnerViewId = plan.Id, TypeId = new ElementId(71), Stuck = area.Way == "type", Category = new Category { Id = new ElementId(BuiltInCategory.OST_AreaTags) } });
        }
    }
    public class Document
    {
        public Dictionary<string, Element> Model = new Dictionary<string, Element>();
        public Creator Create { get { return new Creator { Of = this }; } }
        public T Add<T>(long id, T one) where T : Element { one.Id = new ElementId(id); one.Document = this; Model[id.ToString()] = one; return one; }
        public Element GetElement(ElementId id) { Element found; return Model.TryGetValue(id.ToString(), out found) ? found : null; }
        public void Delete(ElementId id) { Model.Remove(id.ToString()); }
        public void Regenerate() { }
    }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private IEnumerable<Element> _from;
        public FilteredElementCollector(Document doc) { _from = doc.Model.Values.ToList(); }
        public FilteredElementCollector(Document doc, ElementId view) : this(doc) { }
        public FilteredElementCollector OfCategoryId(ElementId id) { _from = _from.Where(e => e.Category != null && e.Category.Id == id); return this; }
        public FilteredElementCollector OfCategory(BuiltInCategory which) { return OfCategoryId(new ElementId(which)); }
        public FilteredElementCollector WhereElementIsElementType() { _from = _from.Where(e => e is ElementType); return this; }
        public FilteredElementCollector WhereElementIsNotElementType() { _from = _from.Where(e => !(e is ElementType)); return this; }
        public ICollection<ElementId> ToElementIds() { return _from.Select(e => e.Id).ToList(); }
        public IEnumerator<Element> GetEnumerator() { return _from.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
}
"""

HARNESS = r"""
namespace HeronWhy
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronWhy.Stand;

    public static class Cards
    {
        static string Ids(IEnumerable<ElementId> all) { return string.Join(",", all.Select(id => id.ToString()).ToArray()); }
        static string Say(IEnumerable<string> all) { return string.Join(" // ", all.ToArray()); }

        public static object[] Tag(Document doc, View view, IList<Element> elements, string tagType)
        {
#line 1 "tag-areas/fragment.cs"
//%tag-areas%
#line default
            return new object[] { tagged, Ids(notPlaced), //%why:tag-areas% };
        }
        public static object[] Flow(Document doc, IList<Element> elements, string csvPath)
        {
#line 1 "set-air-terminal-flow/fragment.cs"
//%set-air-terminal-flow%
#line default
            return new object[] { changed, Ids(refused), //%why:set-air-terminal-flow% };
        }
    }

    public static class Program
    {
        // Areas 1 and 2 free, 3 and 4 refused with a reason, 5 given no tag and no word, 6 keeps its tag's
        // type, 7 of another model. 31 to 45 refused, each as 3 is.
        // Terminals 11 and 12 free, 13 and 14 read-only, 15 refused with a reason, 16 refused with none, 17 drops it.
        static Document Made()
        {
            var doc = new Document();
            var scheme = doc.Add(60, new AreaScheme { Name = "Rentable" });
            var level = doc.Add(61, new Level { Name = "Level 1" });
            var tags = new Category { Id = new ElementId(BuiltInCategory.OST_AreaTags), Name = "Area Tags" };
            doc.Add(70, new FamilySymbol { Name = "Area Tag", FamilyName = "M_Area Tag", Category = tags });
            doc.Add(71, new FamilySymbol { Name = "Plain", FamilyName = "M_Area Tag", Category = tags });
            doc.Add(50, new ViewPlan { Name = "Areas", ViewType = ViewType.AreaPlan, GenLevel = level, AreaScheme = scheme });
            var areas = new Category { Id = new ElementId(BuiltInCategory.OST_Areas), Name = "Areas" };
            var ways = new[] { "free", "free", "throws", "throws", "none", "type", "free" };
            for (var n = 1; n <= 45; n++)
            {
                if (n > 7 && n < 31) continue;
                doc.Add(n, new Area { Way = n > 7 ? "throws" : ways[n - 1], AreaScheme = scheme, LevelId = level.Id, Category = areas, Location = new LocationPoint() });
            }
            doc.Model["7"].Document = new Document();
            var terminals = new Category { Id = new ElementId(BuiltInCategory.OST_DuctTerminal), Name = "Air Terminals" };
            var takes = new[] { "free", "free", "locked", "locked", "throws", "says no", "drops" };
            for (var n = 11; n <= 17; n++)
            {
                var one = doc.Add(n, new FamilyInstance { Category = terminals, MEPModel = new MEPModel() });
                one.MEPModel.ConnectorManager.Connectors.Add(new Connector { Domain = Domain.DomainHvac, Tied = new ElementId(500L) });
                one.Parameters.Add(new Parameter { Id = new ElementId(500L), Definition = new Definition { Name = "Design Flow" }, Way = takes[n - 11], Number = 50 / 28.316846592 });
            }
            return doc;
        }

        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    var doc = Made();
                    var given = one[1].GetString().Split(',').Select(n => doc.Model[n]).ToList();
                    object[] said;
                    try
                    {
                        if (one[0].GetString() == "tag") said = Cards.Tag(doc, (View)doc.Model["50"], given, "Area Tag");
                        else
                        {
                            var file = args[0] + ".csv";
                            File.WriteAllLines(file, new[] { "id,flow" }.Concat(given.Select(e => e.Id + ",110")).ToArray());
                            said = Cards.Flow(doc, given, file);
                        }
                    }
                    catch (Exception failure) { said = new object[] { -1, "", "THREW " + failure.Message }; }
                    var tags = doc.Model.Values.OfType<AreaTag>().Count();
                    var flows = string.Join(",", given.OfType<FamilyInstance>().Select(e => Math.Round(e.Parameters[0].Number * 28.316846592)
                        .ToString(System.Globalization.CultureInfo.InvariantCulture)).ToArray());
                    Console.WriteLine(JsonSerializer.Serialize(new { count = said[0], left = said[1], why = said[2], tags = tags, flows = flows }));
                }
            return 0;
        }
    }
}
"""

MORE = ",".join(str(n) for n in range(31, 46))
# label: (case, how many done, who was not, the whole of what is said of them, and the model after)
CASES = {
    "two free areas": (("tag", "1,2"), 2, "", "", 2),
    "a free area and one of another model": (("tag", "1,7"), 1, "7",
        "1 area(s) not tagged - it belongs to another model, and an area tag goes on an area of this one: id 7", 1),
    "two areas Revit refuses for one thing": (("tag", "1,3,4"), 1, "3,4",
        "2 area(s) not tagged - Revit would not tag it: The area is not in this plan: id 3, 4", 1),
    "an area given no tag and no word": (("tag", "5"), 0, "5",
        "1 area(s) not tagged - Revit made no tag and gave no reason: id 5", 0),
    "a tag that will not take the type": (("tag", "6"), 0, "6",
        "1 area(s) not tagged - its tag would not take the type \"M_Area Tag: Area Tag\": This type is not valid here, "
        "so that tag was removed again: id 6", 0),
    "three reasons, three lines": (("tag", "3,5,7"), 0, "3,5,7",
        "1 area(s) not tagged - Revit would not tag it: The area is not in this plan: id 3 // "
        "1 area(s) not tagged - Revit made no tag and gave no reason: id 5 // "
        "1 area(s) not tagged - it belongs to another model, and an area tag goes on an area of this one: id 7", 0),
    "fifteen for one thing are one line": (("tag", MORE), 0, MORE,
        "15 area(s) not tagged - Revit would not tag it: The area is not in this plan: id 31, 32, 33, 34, 35, 36, 37, 38, "
        "39, 40 and 5 more", 0),
    "two free terminals": (("flow", "11,12"), 2, "", "", "110,110"),
    "a free terminal and two read-only": (("flow", "11,13,14"), 1, "13,14",
        "2 air terminal(s) not set - the parameter its connector takes the flow from, 'Design Flow', is read-only: id 13, 14",
        "110,50,50"),
    "one Revit refuses, with a reason": (("flow", "15"), 0, "15",
        "1 air terminal(s) not set - Revit would not take 110 L/s: The value is out of range: id 15", "50"),
    "one Revit refuses, with none": (("flow", "16"), 0, "16",
        "1 air terminal(s) not set - Revit would not take 110 L/s and gave no reason: id 16", "50"),
    "one that does not hold it": (("flow", "17"), 0, "17",
        "1 air terminal(s) not set - Revit took 110 L/s and it read back 55 L/s, so it was put back to 50 L/s: id 17", "50"),
}
WHY = {"tag-areas": "notPlacedWhy", "set-air-terminal-flow": "refusedWhy"}


def build_and_run(tfm, work):
    text = STAND_INS + HARNESS
    for card, name in WHY.items():
        # A version before the reasons is run too, so that it can be seen to FAIL.
        text = text.replace("//%why:" + card + "%", "Say(%s)" % name if "var %s " % name in raw(card) else '""')
        text = text.replace("//%" + card + "%", raw(card))
    with io.open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as fh:
        fh.write(text)
    with io.open(os.path.join(work, "HeronDelete.csproj"), "w", encoding="utf-8") as fh:
        fh.write(RUNNER.PROJECT % tfm)
    with io.open(os.path.join(work, "cases.json"), "w", encoding="utf-8") as fh:
        json.dump([case[0] for case in CASES.values()], fh)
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
    print("An area not tagged and a terminal not set say why (row 5b-2509)")
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-why-")
    try:
        answers = build_and_run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(answers is not None, "the cards' C# builds and answers every case (%s)" % tfm):
        return 1
    for label, answer in zip(CASES, answers):
        (card, _), count, left, why, after = CASES[label]
        check(answer["count"] == count and answer["left"] == left, "%s: %d done, not done [%s] - %r" % (label, count, left, answer))
        check(answer["why"] == why, "%s: the reason is said, and nothing else - %r" % (label, answer["why"]))
        check(answer["tags" if card == "tag" else "flows"] == after, "%s: the model holds only what was done" % label)
    print()
    print("%d FAILED" % len(RUNNER.FAILURES) if RUNNER.FAILURES else "All passed.")
    return 1 if RUNNER.FAILURES else 0


if __name__ == "__main__":
    sys.exit(main())
