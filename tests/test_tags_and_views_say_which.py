#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Tags on each other are told from tags too near, and a copy of nothing is refused.

    python tests/test_tags_and_views_say_which.py

WHY IT EXISTS. On Revit 2024 ARRANGE_TAGS moved two tags apart and answered
`stillOverlapping 2` with no sentence: they stood clear and were only nearer than the
gap asked for (row 5b-3095). DUPLICATE_VIEWS with no view handed in read NOTHING
CHANGED, as if the copy was there already (row 5b-3094).

HOW. As tests/support/cards_run.py: the cards' own C# against a small stand-in. What
Revit does is NEEDS REAL REVIT - Group VY. Exits 3 when .NET is absent, which is NOT a pass.

    python tests/test_tags_and_views_say_which.py <folder>     # an older tree
"""

import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "support"))
import cards_run as RUN                                            # noqa: E402

ARRANGE, COPY = "arrange-tags", "duplicate-views"

HARNESS = r"""
namespace HeronTags.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public class ElementId
    {
        public static readonly ElementId InvalidElementId = new ElementId(-1); public readonly long V; public ElementId(long v) { V = v; }
        public override string ToString() { return V.ToString(); } public override bool Equals(object o) { return o is ElementId && ((ElementId)o).V == V; } public override int GetHashCode() { return V.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return Equals(a, b); } public static bool operator !=(ElementId a, ElementId b) { return !Equals(a, b); }
    }
    public class XYZ
    {
        public static readonly XYZ Zero = new XYZ(0, 0, 0);
        public readonly double X, Y, Z; public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; }
        public double GetLength() { return Math.Sqrt(DotProduct(this)); } public double DotProduct(XYZ o) { return X * o.X + Y * o.Y + Z * o.Z; }
        public XYZ CrossProduct(XYZ o) { return new XYZ(Y * o.Z - Z * o.Y, Z * o.X - X * o.Z, X * o.Y - Y * o.X); } public double DistanceTo(XYZ o) { return (this - o).GetLength(); }
        public static XYZ operator +(XYZ a, XYZ b) { return new XYZ(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static XYZ operator -(XYZ a, XYZ b) { return new XYZ(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static XYZ operator *(XYZ a, double n) { return new XYZ(a.X * n, a.Y * n, a.Z * n); }
    }
    public class BoundingBoxXYZ { public XYZ Min, Max; }
    public class Category { public string Name; }
    public class Element
    {
        public ElementId Id; public string Name { get; set; } public Category Category; public bool Pinned; public virtual BoundingBoxXYZ get_BoundingBox(View v) { return null; }
        public ElementId GetTypeId() { return new ElementId(9); }
    }
    public class Reference { } public enum LeaderEndCondition { Attached, Free }
    public class IndependentTag : Element
    {
        public XYZ TagHeadPosition { get; set; } public bool HasLeader; public LeaderEndCondition LeaderEndCondition;
        public double W, H; public override BoundingBoxXYZ get_BoundingBox(View v) { var half = new XYZ(W / 2, H / 2, 0); return new BoundingBoxXYZ { Min = TagHeadPosition - half, Max = TagHeadPosition + half }; }
        public IList<Reference> GetTaggedReferences() { return new List<Reference>(); } public XYZ GetLeaderElbow(Reference r) { return null; } public XYZ GetLeaderEnd(Reference r) { return null; } public void SetLeaderEnd(Reference r, XYZ p) { }
    }
    public class SpatialElementTag : Element { public XYZ TagHeadPosition { get; set; } public bool HasLeader; }
    public enum ViewType { FloorPlan, Legend } public enum ViewDuplicateOption { Duplicate, WithDetailing, AsDependent }
    public class View : Element
    {
        public Document Doc; public int Scale = 100; public XYZ RightDirection = new XYZ(1, 0, 0), UpDirection = new XYZ(0, 1, 0); public bool IsTemplate; public ViewType ViewType;
        public bool CanViewBeDuplicated(ViewDuplicateOption o) { return true; } public ElementId Duplicate(ViewDuplicateOption o) { return Doc.Add(500, new View { Doc = Doc, Name = Name + " Copy 1" }).Id; }
    }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private readonly List<Element> _all; public FilteredElementCollector(Document d) { _all = d.All.Values.ToList(); }
        public FilteredElementCollector OfClass(Type t) { _all.RemoveAll(e => !t.IsInstanceOfType(e)); return this; }
        public IEnumerator<Element> GetEnumerator() { return _all.GetEnumerator(); } IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
    public static class NamingUtils { public static bool IsValidName(string n) { return true; } }
    public static class ElementTransformUtils { public static ICollection<ElementId> CopyElements(Document d, ICollection<ElementId> i, XYZ m) { return new List<ElementId>(); } }
    public enum TransactionStatus { Started, Committed }
    public class SubTransaction : IDisposable { public SubTransaction(Document d) { } public void Start() { } public void Commit() { } public void RollBack() { } public TransactionStatus GetStatus() { return TransactionStatus.Committed; } public void Dispose() { } }
    public class Document
    {
        public Dictionary<long, Element> All = new Dictionary<long, Element>(); public void Regenerate() { }
        public T Add<T>(long id, T e) where T : Element { e.Id = new ElementId(id); All[id] = e; return e; } public Element GetElement(ElementId id) { Element e; return All.TryGetValue(id.V, out e) ? e : null; }
    }
}
namespace HeronTags
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using HeronTags.Stand;

    public static class Program
    {
        private static object Arrange(Document doc, View view, IList<Element> elements, double minGapMm, int maxPasses, double fallbackTagWidthMm, double fallbackTagHeightMm, bool roomTagsStayPut)
        {
#line 1 "arrange-tags/fragment.cs"
%(arrange)s
#line default
            return %(arrange.said)s;
        }
        private static object Copy(Document doc, IList<Element> elements, string duplicateOption, string newName, bool copyTemplates, string templateName)
        {
#line 1 "duplicate-views/fragment.cs"
%(copy)s
#line default
            return %(copy.said)s;
        }
        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(System.IO.File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    var doc = new Document(); var view = doc.Add(1, new View { Doc = doc, Name = "Level 1" });
                    if (one[0].GetString() == "copy")
                    {
                        if (one[2].GetBoolean()) doc.Add(2, new View { Name = "Key", ViewType = ViewType.Legend });
                        Console.WriteLine(JsonSerializer.Serialize(Copy(doc, one[1].GetBoolean() ? new List<Element> { view } : new List<Element>(), "Duplicate", "", false, "")));
                        continue;
                    }
                    // Tags 1000 x 300 in the model, each at its x and pinned or not.
                    var tags = new List<Element>(); var id = 100;
                    foreach (var t in one[1].EnumerateArray())
                        tags.Add(doc.Add(id++, new IndependentTag { W = 1000 / 304.8, H = 300 / 304.8, TagHeadPosition = new XYZ(t[0].GetDouble() / 304.8, 0, 0), Pinned = t[1].GetBoolean() }));
                    Console.WriteLine(JsonSerializer.Serialize(Arrange(doc, view, tags, 3, 20, 10, 3, false)));
                }
            return 0;
        }
    }
}
"""

CASES = [["arrange", [[0, False], [200, False]]],            # on each other, both free
         ["arrange", [[0, True], [1100, True]]],             # clear by 100, 300 asked for, both pinned
         ["arrange", [[0, True], [200, True]]],              # on each other, both pinned
         ["arrange", [[0, False], [3000, False]]],           # nothing to do
         ["arrange", []],
         ["copy", False, True], ["copy", False, False], ["copy", True, True]]


def body(bench):
    answers = bench.run(HARNESS, {"arrange": ARRANGE, "copy": COPY}, CASES)
    if answers is None:
        return RUN.check(False, "both cards' C# builds and runs against the stand-in")
    free, near, over, clear, none, empty, no_legend, copied = answers

    print("\nARRANGE_TAGS")
    said = " | ".join(free["findings"])
    RUN.check(free["moved"] == 2 and free["stillOverlapping"] == [] and free.get("nearerThanGap") == [],
              "two tags pushed apart: none overlaps and none is too near", [free["stillOverlapping"], free.get("nearerThanGap")])
    RUN.check("2 of 2 tag(s) moved" in said and "No tag is on another" in said, "and it says so", said)
    said = " | ".join(near["findings"])
    RUN.check(near["stillOverlapping"] == [] and near.get("nearerThanGap") == ["100", "101"],
              "two that stand clear and too near do not overlap", [near["stillOverlapping"], near.get("nearerThanGap")])
    RUN.check("nearer than the 3 mm on paper you asked for: ids 100 and 101" in said, "they are named as too near", said)
    said = " | ".join(over["findings"])
    RUN.check(over["stillOverlapping"] == ["100", "101"] and "still ON each other: ids 100 and 101" in said, "two that do overlap are named as that", said)
    RUN.check("None of the 2 tag(s) had to move" in " ".join(clear["findings"]) and bench.word(ARRANGE, clear) == RUN.NOTHING_CHANGED,
              "nothing to do is said", clear["findings"])
    RUN.check("No tag was handed in" in " ".join(none["findings"]), "and so is no tag at all", none["findings"])

    print("\nDUPLICATE_VIEWS")
    RUN.check(bench.word(COPY, empty) == RUN.REFUSED and "No view was handed in" in empty["refused"], "no view handed in reads REFUSED",
              [bench.word(COPY, empty), empty["refused"]])
    RUN.check("NO LEGEND" in no_legend["refused"], "the first legend's sentence is kept", no_legend["refused"])
    RUN.check(copied["duplicated"] == 1 and copied["refused"] == "" and bench.word(COPY, copied) == RUN.KEPT, "a view handed in is copied as before", copied)


if __name__ == "__main__":
    sys.exit(RUN.suite(__doc__.strip().splitlines()[0], body))
