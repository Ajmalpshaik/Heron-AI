#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A no reads as a no in five more cards, Lines lists every line style, and a level too near
is not the storey above in ASSIGN_LOCATION_DATA either.

    python tests/test_noes_lines_and_storeys_run.py
    python tests/test_noes_lines_and_storeys_run.py <folder>    # another copy of it

WHAT WAS SEEN, on Revit 2024, 2026-12-28 (rows 5b-3161, 5b-3073 and 5b-3164)
A saved set that is not in the model read ANSWERED. Every bar, or every duct, left out read
NOTHING CHANGED with the reason in another list. A default that was the default already read
KEPT beside "Nothing was changed". A model with no multi-rebar type was told to look at the
loaded ones. Five "<Stair/Ramp Sketch: ...>" line styles were missing from Lines. A level
19 mm above a room's own was taken as the storey above it.

HOW, AND WHAT IT CANNOT SAY
SELECT_FROM_SAVED_SET and LIST_CATEGORIES run whole against a small stand-in model
(tests/support/cards_run.py). Of the larger cards the lines that decide are cut out of the
C# that ships, by their first and last line, and run the same way; the wording of one is
read. Which line styles Revit leaves out, and what it says of a bar, is NEEDS REAL REVIT.
"""

import io
import os
import re
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "support"))
import cards_run as RUN                                           # noqa: E402

check = RUN.check
CARDS = {"set": "select-from-saved-set", "categories": "list-categories"}
# key: (card, the first line of the piece, the line after its last - None: to the end)
PIECES = {
    "flex": ("convert-to-flex-duct", "// ---- the answer ---", None),
    "bend": ("place-rebar-bending-detail", '    eachBar = string.Join("\\n", told);', "\n}"),
    "default": ("set-default-type", "if (refused == null)\n{\n    var place = places[0];", "// Let go of what holds"),
    "storey": ("assign-location-data", "// matters.", "// The placed and enclosed containers"),
}

HARNESS = r"""
#define REVIT2024_OR_GREATER
namespace HeronNoes.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public enum BuiltInCategory { OST_Lines, OST_Walls }
    public enum CategoryType { Invalid, Model, Annotation, AnalyticalModel, Internal }
    public enum GraphicsStyleType { Projection, Cut }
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
    public class XYZ { public double X, Y, Z; }
    public class BoundingBoxXYZ { public XYZ Min = new XYZ(), Max = new XYZ(); }
    public class Element
    {
        public ElementId Id; public string Name = ""; public Category Category;
        public BoundingBoxXYZ get_BoundingBox(View view) { return new BoundingBoxXYZ(); }
    }
    public class View : Element { }
    public class Material : Element { }
    public class Family : Element { public Category FamilyCategory; }
    public class Level : Element { public double ProjectElevation; }
    public class SpatialElement : Element { public Level Level; }
    public class Room : SpatialElement { public double UnboundedHeight, BaseOffset; }
    public class Space : SpatialElement { public double UnboundedHeight, BaseOffset; }
    public class LinePatternElement : Element
    {
        public static ElementId GetSolidPatternId() { return new ElementId(-3000010L); }
    }
    public class Color { public bool IsValid = true; public byte Red, Green, Blue; }
    public class CategoryNameMap : IEnumerable
    {
        public List<Category> All = new List<Category>();
        public int Size { get { return All.Count; } }
        public IEnumerator GetEnumerator() { return All.GetEnumerator(); }
    }
    public class Category
    {
        public ElementId Id; public string Name; public Category Parent; public CategoryNameMap SubCategories = new CategoryNameMap();
        public CategoryType CategoryType = CategoryType.Model; public bool AllowsBoundParameters; public Color LineColor = new Color(); public Material Material;
        public bool IsCuttable = true;
        public int? GetLineWeight(GraphicsStyleType which) { return 1; }
        public ElementId GetLinePatternId(GraphicsStyleType which) { return LinePatternElement.GetSolidPatternId(); }
        public static Category GetCategory(Document doc, BuiltInCategory which) { return doc.Settings.Categories.All.FirstOrDefault(c => c.Name == which.ToString().Substring(4)); }
    }
    public class GraphicsStyle : Element { public Category GraphicsStyleCategory; }
    public class Settings { public CategoryNameMap Categories = new CategoryNameMap(); }
    public class FilterElement : Element { }
    public class SelectionFilterElement : FilterElement { public List<ElementId> Held = new List<ElementId>(); public ICollection<ElementId> GetElementIds() { return Held; } }
    public class ElementFilter { }
    public class ElementMulticategoryFilter : ElementFilter { public ElementMulticategoryFilter(ICollection<ElementId> which) { } }
    public class ParameterFilterElement : FilterElement { public ICollection<ElementId> GetCategories() { return new List<ElementId>(); } public ElementFilter GetElementFilter() { return null; } }
    public class SubTransaction : IDisposable { public SubTransaction(Document doc) { } public void Start() { } public void Commit() { } public void RollBack() { } public void Dispose() { } }
    public class Document
    {
        public Settings Settings = new Settings(); public bool IsFamilyDocument; public Family OwnerFamily; public List<Element> Model = new List<Element>();
        public Element GetElement(ElementId id) { return Model.FirstOrDefault(e => e.Id == id); }
    }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private IEnumerable<Element> _from;
        public FilteredElementCollector(Document doc) { _from = doc.Model.ToList(); }
        public FilteredElementCollector(Document doc, ElementId view) { _from = new List<Element>(); }
        public FilteredElementCollector OfClass(Type type) { _from = _from.Where(e => type.IsInstanceOfType(e)); return this; }
        public FilteredElementCollector WherePasses(ElementFilter filter) { return this; }
        public FilteredElementCollector WhereElementIsNotElementType() { return this; }
        public IEnumerator<Element> GetEnumerator() { return _from.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
}

namespace HeronNoes
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronNoes.Stand;
    using Said = System.Collections.Generic.Dictionary<string, object>;

    public static class Program
    {
        public static Said Set(Document doc, string filterName, View view)
        {
#line 1 "select-from-saved-set/fragment.cs"
%(set)s
#line default
            return %(set.said)s;
        }

        public static Said Categories(Document doc, bool everySubcategory, string categories)
        {
#line 1 "list-categories/fragment.cs"
%(categories)s
#line default
            return %(categories.said)s;
        }

        public class FlexType { public string FamilyName = "Flex Duct Round"; public string Name = "Flex - Round"; }
        public static Said Flex(string refused, int handed, int done, List<string> notConverted)
        {
            var given = Enumerable.Range(0, handed).ToList();
            var flexDucts = Enumerable.Range(0, done).ToList();
            var removed = Enumerable.Range(0, done).ToList();
            var lines = flexDucts.Select(n => "duct " + n).ToList();
            var chosen = new FlexType();
            Func<string, string> quoted = text => "\"" + text + "\"";
            var findings = new List<string>();
            string report = "";
#line 1 "convert-to-flex-duct/fragment.cs"
%(flex)s
#line default
            return HeronTold.All("refused", refused, "flexDucts", flexDucts, "removed", removed, "report", report);
        }

        public static Said Bend(int handed, List<string> left)
        {
            var given = Enumerable.Range(0, handed).ToList();
            var placed = Enumerable.Range(0, handed - left.Count).ToList();
            var told = placed.Select(n => "bar " + n).ToList();
            var type = new Element { Name = "Bending Detail 1" };
            var view = new View { Name = "Section 1" };
            var findings = new List<string>();
            string refused = "", eachBar = "", leftOut = "";
#line 1 "place-rebar-bending-detail/fragment.cs"
%(bend)s
#line default
            return HeronTold.All("placed", placed, "refused", refused, "leftOut", leftOut, "findings", findings);
        }

        // What the default was, and what is asked for: the same id is the default already.
        public static Said Default(int was, int asked, bool takes)
        {
            Document doc = null;
            var now = new ElementId(was);
            var wanted = new Element { Id = new ElementId(asked), Name = "Type " + asked };
            Func<Element, string> full = one => one.Name;
            Func<ElementId, string> named = id => "Type " + id + " (id " + id + ")";
            var places = new List<Tuple<string, Func<ElementId>, Action>>
            { Tuple.Create("Doors", (Func<ElementId>)(() => now), (Action)(() => { if (takes) now = wanted.Id; })) };
            var findings = new List<string>();
            bool changed = false; string oldDefault = "", newDefault = "", defaultKind = "", refused = null;
#line 1 "set-default-type/fragment.cs"
%(default)s
#line default
            return HeronTold.All("changed", changed, "newDefault", newDefault, "oldDefault", oldDefault, "refused", refused, "findings", findings);
        }

        // A room of `high` mm on a level at 0, under levels at these heights: the top, its name, and what was passed by.
        public static Said Storey(double high, List<double> heights)
        {
            const double tolerance = 1.0 / 304.8;
            var levels = heights.Select((h, n) => new Level { Id = new ElementId(n + 10), Name = "at " + h, ProjectElevation = h / 304.8 }).ToList();
            var room = new Room { UnboundedHeight = high / 304.8, Level = new Level { Id = new ElementId(1), Name = "Level 1" } };
#line 1 "assign-location-data/fragment.cs"
%(storey)s
#line default
            var top = storeyOf(room, levels);
            return HeronTold.All("top", Math.Round(top.Item1 < 0 ? -1 : top.Item1 * 304.8, 1), "name", top.Item2, "passed", %(passed)s);
        }

        private static Category Sub(Category under, long id, string name, bool listed, Document doc)
        {
            var sub = new Category { Id = new ElementId(id), Name = name, Parent = under };
            if (listed) under.SubCategories.All.Add(sub);
            // Each line style twice in the model's own list, as Revit holds a style for the cut and for the projection.
            for (var i = 0; i < 2; i++) doc.Model.Add(new GraphicsStyle { Id = new ElementId(id + 1000 + i), GraphicsStyleCategory = sub });
            return sub;
        }

        private static Document House()
        {
            var doc = new Document();
            var lines = new Category { Id = new ElementId(1L), Name = "Lines" };
            var walls = new Category { Id = new ElementId(2L), Name = "Walls" };
            doc.Settings.Categories.All.Add(lines); doc.Settings.Categories.All.Add(walls);
            Sub(lines, 11, "<Hidden>", true, doc); Sub(lines, 12, "Thin Lines", true, doc);
            Sub(lines, 13, "<Stair/Ramp Sketch: Riser>", false, doc); Sub(lines, 14, "<Stair/Ramp Sketch: Run>", false, doc);
            Sub(walls, 21, "Common Edges", true, doc);
            var wall = new Element { Id = new ElementId(100L) };
            doc.Model.Add(wall);
            doc.Model.Add(new SelectionFilterElement { Id = new ElementId(50L), Name = "My walls", Held = new List<ElementId> { wall.Id, new ElementId(999L) } });
            doc.Model.Add(new SelectionFilterElement { Id = new ElementId(51L), Name = "Empty set" });
            doc.Model.Add(new ParameterFilterElement { Id = new ElementId(52L), Name = "By rule" });
            return doc;
        }

        public static void Main(string[] args)
        {
            foreach (var one in JsonDocument.Parse(File.ReadAllText(args[0])).RootElement.EnumerateArray())
            {
                Func<string, JsonElement> at = name => one.GetProperty(name);
                Said said;
                switch (at("card").GetString())
                {
                    case "set": said = Set(House(), at("name").GetString(), null); break;
                    case "categories": said = Categories(House(), false, at("name").GetString()); break;
                    case "flex": said = Flex("", at("handed").GetInt32(), at("done").GetInt32(), at("left").EnumerateArray().Select(e => e.GetString()).ToList()); break;
                    case "bend": said = Bend(at("handed").GetInt32(), at("left").EnumerateArray().Select(e => e.GetString()).ToList()); break;
                    case "default": said = Default(at("before").GetInt32(), at("asked").GetInt32(), at("takes").GetBoolean()); break;
                    default: said = Storey(at("high").GetDouble(), at("levels").EnumerateArray().Select(e => e.GetDouble()).ToList()); break;
                }
                Console.WriteLine(JsonSerializer.Serialize(said));
            }
        }
    }
}
"""

CASES = [
    {"card": "set", "name": "No such set"}, {"card": "set", "name": ""}, {"card": "set", "name": "By rule"},
    {"card": "set", "name": "My walls"}, {"card": "set", "name": "Empty set"},
    {"card": "categories", "name": "Lines"}, {"card": "categories", "name": "<Stair/Ramp Sketch: Riser>"},
    {"card": "categories", "name": "Lines > <Stair/Ramp Sketch: Run>"}, {"card": "categories", "name": "Walls"},
    {"card": "categories", "name": "all"},
    {"card": "flex", "handed": 1, "done": 0, "left": ["Ducts (id 5): 800 mm long, over the maximum length of 600 mm. Left as it is"]},
    {"card": "flex", "handed": 2, "done": 1, "left": ["Ducts (id 5): not a duct. Left as it is"]},
    {"card": "flex", "handed": 0, "done": 0, "left": []},
    {"card": "bend", "handed": 1, "left": ["R1: it has 10 bar position(s) and no bar 40"]},
    {"card": "bend", "handed": 2, "left": ["R1: it has 10 bar position(s) and no bar 40"]},
    {"card": "default", "before": 7, "asked": 7, "takes": True}, {"card": "default", "before": 7, "asked": 8, "takes": True},
    {"card": "default", "before": 7, "asked": 8, "takes": False},
    {"card": "storey", "high": 2438, "levels": [19, 4000, 8000]}, {"card": "storey", "high": 2438, "levels": [4000, 8000]},
    {"card": "storey", "high": 2438, "levels": [19]}, {"card": "storey", "high": 2438, "levels": []},
]


def the_card(bench, card):
    with io.open(bench.path(card, "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
        return handle.read()


def harness(bench):
    text = HARNESS
    for key, (card, first, last) in PIECES.items():
        whole = the_card(bench, card)
        start = whole.find(first)
        end = len(whole) if last is None else whole.find(last, start)
        if start < 0 or end < 0:
            check(False, "%s: the lines this test runs are where it looks for them" % card)
            return None
        text = text.replace("%(" + key + ")s", whole[start:end])
    return text.replace("%(passed)s", "passedBy" if "passedBy" in the_card(bench, "assign-location-data") else "null")


def rows(answer):
    return [line.split(" | ")[0] for line in (answer["objectStyles"] or "").splitlines()[2:]]


def body(bench):
    source = harness(bench)
    answers = source and bench.run(source, CARDS, CASES)
    check(answers is not None, "the cards' C# builds and runs against the stand-in model")
    if answers is None:
        return
    (none, noname, norule, walls, empty, lines, bracket, pair, other, every,
     flex0, flex1, flexnone, bend0, bend1, same, moved, untaken, near, plain, lonely, topless) = answers
    word = bench.word

    print("1. SELECT_FROM_SAVED_SET")
    card = CARDS["set"]
    for what, answer, words in (("a name no set has", none, "No filter is called 'No such set'"), ("no name", noname, "No filter name"),
                                ("a rule with no view", norule, "is a RULE")):
        check(word(card, answer) == RUN.REFUSED and words in str(answer.get("refused")), "%s is REFUSED, and says why" % what,
              (word(card, answer), answer))
    check("My walls" in str(none.get("refused")), "and the sets the model has are named in it")
    check(word(card, walls) == RUN.ANSWERED and walls["missing"] == 1 and walls["elements"], "a set that is there is read", walls)
    check(word(card, empty) == RUN.ANSWERED, "an empty set is an answer, not a no", empty)

    print("2. LIST_CATEGORIES")
    check(rows(lines) == ["Lines", "Lines > <Hidden>", "Lines > <Stair/Ramp Sketch: Riser>", "Lines > <Stair/Ramp Sketch: Run>",
                          "Lines > Thin Lines"], "Lines lists every line style, each once", rows(lines))
    check("2 line style(s) of this model are not among" in lines["objectStyles"].splitlines()[0], "and says which were found another way")
    check(rows(bracket) == ["Lines > <Stair/Ramp Sketch: Riser>"], "a line style is found by its own bracketed name", rows(bracket))
    check(rows(pair) == ["Lines > <Stair/Ramp Sketch: Run>"], "and by category > subcategory", rows(pair))
    check(rows(other) == ["Walls", "Walls > Common Edges"] and "line style" not in other["objectStyles"], "another category answers as before",
          other["objectStyles"])
    check(rows(every) == ["Lines", "Walls"], "and the whole list is one row a category, as before", rows(every))

    print("3. Every one left out is a no")
    card = "convert-to-flex-duct"
    check(word(card, flex0) == RUN.REFUSED and "800 mm long" in flex0["refused"], "CONVERT_TO_FLEX_DUCT: with the duct's own reason", flex0)
    check(word(card, flexnone) == RUN.REFUSED, "CONVERT_TO_FLEX_DUCT: nothing handed in", flexnone)
    check(word(card, flex1) == RUN.KEPT and not flex1["refused"] and "1 of 2 converted" in flex1["report"], "one converted of two is kept", flex1)
    card = "place-rebar-bending-detail"
    check(word(card, bend0) == RUN.REFUSED and "no bar 40" in bend0["refused"], "PLACE_REBAR_BENDING_DETAIL: with the bar's own reason", bend0)
    check(word(card, bend1) == RUN.KEPT and not bend1["refused"], "one placed of two is kept", bend1)

    print("4. SET_DEFAULT_TYPE")
    card = "set-default-type"
    check(word(card, same) == RUN.NOTHING_CHANGED and "already the default" in " ".join(same["findings"]),
          "the default already is NOTHING CHANGED", (word(card, same), same))
    check(word(card, moved) == RUN.KEPT and moved["newDefault"].startswith("Type 8"), "another one is a change", moved)
    check(word(card, untaken) == RUN.REFUSED, "one Revit does not take is REFUSED", (word(card, untaken), untaken))

    print("5. PLACE_MULTI_REBAR_ANNOTATION, its words")
    text = re.sub(r"\s+", " ", the_card(bench, "place-multi-rebar-annotation"))
    check('else if (annotationTypes.Count == 0) {' in text and "This model has no multi-rebar annotation type" in text,
          "a model with none of them is told that")
    check("are in typesLoaded" not in text, "and no refusal sends the modeller to another list")

    print("6. ASSIGN_LOCATION_DATA, the storey above")
    check(near["name"] == "at 4000" and near["top"] == 4000, "a level 19 mm up is passed by", near)
    check(near["passed"] and "'at 19' (19 mm up)" in near["passed"][0], "and named", near)
    check(plain["name"] == "at 4000" and not plain["passed"], "without one the next level is the top, as before", plain)
    check(lonely["name"] == "at 19", "with no other above it stands, as before: the room's own height still counts", lonely)
    check(topless["top"] == -1, "and with none above, the top is not known", topless)


if __name__ == "__main__":
    sys.exit(RUN.suite("Plain noes, whole Lines, and the storey above a room", body))
