#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
COPY_TAGS_TO_REPLACEMENTS: each setting of a copied tag by itself, and Revit's own
words where one is refused - the card's own C#, run against a stand-in model.

    python tests/test_copied_tags_run.py

WHY IT EXISTS - row 5b-2771, seen on Revit 2024 on 2026-12-28. Every tag copied came
back as "a leader or head setting Revit refused (Exception has been thrown by the
target of an invocation.)": the turn angle was written to tags that take none, and what
was written after it, the head, never was. A pairs file that is not there read NOTHING
CHANGED.

HOW, AND WHAT IT CANNOT SAY
tests/support/cards_run.py. Run twice: on tags that have a turn angle (2022 on), and on
tags with no such member (2020). A stand-in tag moves its head when its leader is set,
which is why the head is set last. What Revit itself refuses is NEEDS REAL REVIT -
Group VD.

A second tree may be named, to see it fail on older code:
    python tests/test_copied_tags_run.py <folder>
"""

import os
import shutil
import sys
import tempfile

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "support"))
import cards_run as RUN                                           # noqa: E402

check = RUN.check
CARD = "copy-tags-to-replacements"

HARNESS = r"""
namespace HeronTags.Stand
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
        public static XYZ operator +(XYZ a, XYZ b) { return new XYZ(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static XYZ operator /(XYZ a, double by) { return new XYZ(a.X / by, a.Y / by, a.Z / by); }
        public double DistanceTo(XYZ o) { return Math.Sqrt((X - o.X) * (X - o.X) + (Y - o.Y) * (Y - o.Y) + (Z - o.Z) * (Z - o.Z)); }
    }
    public class BoundingBoxXYZ { public XYZ Min, Max; }
    public class Category { public ElementId Id = new ElementId(5); }
    public class Element
    {
        public ElementId Id;
        public string Name = "";
        public bool IsValidObject = true;
        public Category Category = new Category();
        // A box 1 ft wide where the element stands; null for one with no shape.
        public XYZ At;
        public BoundingBoxXYZ get_BoundingBox(View view) { return At == null ? null : new BoundingBoxXYZ { Min = At, Max = new XYZ(At.X + 1, At.Y + 1, At.Z + 1) }; }
    }
    public class View : Element { public string ViewType = "FloorPlan"; public int Scale = 100; }
    public class Reference { public Element Of; public Reference(Element of) { Of = of; } }
    public enum LeaderEndCondition { Attached, Free }
    public enum TagOrientation { Horizontal, Vertical/*2022*/, AnyModelDirection/*end*/ }
    public enum TagMode { TM_ADDBY_CATEGORY, TM_ADDBY_MULTICATEGORY }

    public class IndependentTag : Element
    {
        public Document Of; public ElementId Type; public ElementId OwnerViewId; public Reference Points;
        public bool IsMaterialTag = false, IsMulticategoryTag = false;
        public TagOrientation Way; public bool Leader; public LeaderEndCondition End; public XYZ EndPoint, Elbow, Head; public double Turn;
        // The head moves when the leader is worked on, as Revit's own does.
        private void Shift() { Head = new XYZ(Head.X + 1, Head.Y, Head.Z); }

        public ElementId GetTypeId() { return Type; }
        public void ChangeTypeId(ElementId id) { Type = id; }
        public bool HasLeader { get { return Leader; } set { Leader = value; Shift(); } }
        public TagOrientation TagOrientation { get { return Way; } set { Way = value; } }
        public LeaderEndCondition LeaderEndCondition { get { return End; } set { End = value; Shift(); } }
        public bool CanLeaderEndConditionBeAssigned(LeaderEndCondition c) { return true; }
        public XYZ TagHeadPosition
        {
            get { return Head; }
            set { if (Of.HeadFixed) throw new InvalidOperationException("The head cannot be moved in this view."); Head = value; }
        }
        public IList<ElementId> GetTaggedLocalElementIds() { return new List<ElementId> { Points.Of.Id }; }
        public IList<Reference> GetTaggedReferences() { return new List<Reference> { Points }; }
        public XYZ GetLeaderEnd(Reference r) { return EndPoint; }
        public void SetLeaderEnd(Reference r, XYZ p)
        {
            if (Of.EndFixed) throw new InvalidOperationException("The leader end is outside the view.");
            EndPoint = p; Shift();
        }
        public bool HasLeaderElbow(Reference r) { return Elbow != null; }
        public XYZ GetLeaderElbow(Reference r) { return Elbow; }
        public void SetLeaderElbow(Reference r, XYZ p) { Elbow = p; Shift(); }
/*2022*/
        public double RotationAngle
        {
            get { return Turn; }
            set
            {
                if (Way != TagOrientation.AnyModelDirection) throw new InvalidOperationException("Angle can only be changed for AnyModelDirection orientation.");
                Turn = value;
            }
        }
/*end*/
        public static IndependentTag Create(Document doc, ElementId type, ElementId view, Reference to, bool leader, TagOrientation way, XYZ head)
        {
            if (doc.NoTags) throw new InvalidOperationException("The tag type cannot tag this.");
            var tag = new IndependentTag { Id = new ElementId(900 + doc.Model.Count), Of = doc, Type = type, OwnerViewId = view, Points = to, Leader = leader, Way = way, Head = head };
            doc.Model.Add(tag);
            return tag;
        }
        public static IndependentTag Create(Document doc, ElementId view, Reference to, bool leader, TagMode mode, TagOrientation way, XYZ head)
        {
            return Create(doc, new ElementId(1), view, to, leader, way, head);
        }
    }

    public class Document
    {
        public List<Element> Model = new List<Element>();
        public bool HeadFixed, EndFixed, NoTags;
        public Element GetElement(ElementId id) { return Model.FirstOrDefault(e => e.Id == id); }
        public void Regenerate() { }
        public void Delete(ElementId id) { Model.RemoveAll(e => e.Id == id); }
    }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private IEnumerable<Element> _held;
        public FilteredElementCollector(Document doc) { _held = doc.Model.ToList(); }
        public FilteredElementCollector(Document doc, ElementId view) { _held = doc.Model.ToList(); }
        public FilteredElementCollector OfClass(Type type) { _held = _held.Where(type.IsInstanceOfType).ToList(); return this; }
        public FilteredElementCollector OfCategoryId(ElementId id) { return this; }
        public IList<ElementId> ToElementIds() { return _held.Select(e => e.Id).ToList(); }
        public IEnumerator<Element> GetEnumerator() { return _held.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
}

namespace HeronTags
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronTags.Stand;

    public static class Tags
    {
        public static Dictionary<string, object> Run(Document doc, IList<Element> elements, string csvPath)
        {
#line 1 "copy-tags-to-replacements/fragment.cs"
%(tags)s
#line default
            return %(tags.said)s;
        }
    }

    public static class Program
    {
        public static void Main(string[] args)
        {
            foreach (var one in JsonDocument.Parse(File.ReadAllText(args[0])).RootElement.EnumerateArray())
            {
                Func<string, bool> has = name => one.GetProperty("with").EnumerateArray().Any(x => x.GetString() == name);
                var doc = new Document { HeadFixed = has("head fixed"), EndFixed = has("end fixed"), NoTags = has("no tags") };
                var view = new View { Id = new ElementId(10), Name = "Plan" };
                var old = new Element { Id = new ElementId(100) };
                var fresh = new Element { Id = new ElementId(200) };
                old.At = new XYZ(0, 0, 0);
                fresh.At = has("no shape") ? null : new XYZ(has("far away") ? 10000 / 304.8 : has("a little moved") ? 0.5 : 0, 0, 0);
                doc.Model.AddRange(new[] { view, old, fresh });
                var n = 0;
                foreach (var kind in one.GetProperty("tags").EnumerateArray().Select(x => x.GetString()))
                {
                    var tag = new IndependentTag { Id = new ElementId(300 + n), Of = doc, Type = new ElementId(7), OwnerViewId = view.Id,
                        Points = new Reference(old), Head = new XYZ(10 * n, 0, 0) };
                    if (kind == "vertical") tag.Way = TagOrientation.Vertical;
                    if (kind == "free end") { tag.Leader = true; tag.End = LeaderEndCondition.Free; tag.EndPoint = new XYZ(10 * n, 5, 0); }
/*2022*/
                    if (kind == "turned") { tag.Way = TagOrientation.AnyModelDirection; tag.Turn = 0.5; }
/*end*/
                    doc.Model.Add(tag);
                    n++;
                }
                var handed = has("nothing handed in") ? new List<Element>() : new List<Element> { fresh };
                var answer = Tags.Run(doc, handed, one.GetProperty("csv").GetString());
                answer["asMade"] = doc.Model.OfType<IndependentTag>().Where(t => t.Points.Of == fresh)
                    .Select(t => t.Head.X + " " + t.Way + " " + t.Turn).ToList();
                Console.WriteLine(JsonSerializer.Serialize(answer));
            }
        }
    }
}
"""


def before_2022(text):
    """The same model on Revit 2020: no turn angle, and no free orientation."""
    while "/*2022*/" in text:
        head, rest = text.split("/*2022*/", 1)
        text = head + rest.split("/*end*/", 1)[1]
    return text


def body(bench):
    folder = tempfile.mkdtemp(prefix="heron-tags-")
    try:
        def pairs(name, text):
            path = os.path.join(folder, name)
            with open(path, "w", encoding="utf-8") as handle:
                handle.write(text)
            return path
        good = pairs("pairs.csv", "Old,New\n100,200\n")
        empty = pairs("header-only.csv", "Old,New\n")
        elsewhere = pairs("elsewhere.csv", "Old,New\n100,999\n")
        absent = os.path.join(folder, "absent.csv")

        def case(csv, tags=(), using=()):
            return {"csv": csv, "tags": list(tags), "with": list(using)}
        cases = [case(good, ["plain", "vertical", "turned", "free end"]),
                 case(good, ["plain"], ["head fixed"]), case(good, ["free end"], ["end fixed"]),
                 case(good, ["plain"], ["no tags"]), case(absent, ["plain"]), case(empty, ["plain"]),
                 case(elsewhere, ["plain"]), case(good), case(good, ["plain", "free end"]),
                 case(good, ["plain", "free end"], ["far away"]), case(good, ["plain"], ["a little moved"]),
                 case(good, ["plain"], ["no shape"]), case(good, ["plain"], ["far away", "no tags"])]
        now = bench.run(HARNESS, {"tags": CARD}, cases)
        if now is None:
            check(False, "the card's C# builds and runs on the 2022 model")
            return
        made, head, end, none, missing, header, unmatched, untagged, plain, far, near, no_shape, far_none = now
        words = " / ".join(made["notReproduced"])
        check(made["made"] == 4, "four tags are made", made["made"])
        check(made["notReproduced"] == [], "and not one is said to differ from the old tag", words)
        check(made["asMade"] == ["0 Horizontal 0", "10 Vertical 0", "20 AnyModelDirection 0.5", "30 Horizontal 0"],
              "each head stands where the old one's does, the one with a leader too",
              made["asMade"])
        check(not any("target of an invocation" in one["report"] for one in now),
              "the words of a failed call by name are in no answer")

        same = made["asMade"][:1]
        check(head["notReproduced"] == [] and head["asMade"] == same,
              "a head Revit refuses to move but that stands right is not named", head["notReproduced"])
        told = " ".join(end["notReproduced"])
        check("leader end point (Revit says: The leader end is outside the view)" in told,
              "a leader end Revit refuses is named, in Revit's own words", told)
        check("head position" not in told, "and the head is still set after it", told)

        check(bench.word(CARD, none) == RUN.REFUSED, "a tag Revit will not make is REFUSED", bench.word(CARD, none))
        check("The tag type cannot tag this" in str(none["refused"]), "with Revit's own words", none["refused"])
        check(bench.word(CARD, missing) == RUN.REFUSED, "a pairs file that is not there is REFUSED",
              bench.word(CARD, missing))
        check("absent.csv" in str(missing["refused"]), "and the file is named", missing["refused"])
        check(bench.word(CARD, header) == RUN.REFUSED, "a file with only its header is REFUSED",
              bench.word(CARD, header))
        check(bench.word(CARD, unmatched) == RUN.REFUSED and "999" in str(unmatched["refused"]),
              "a new id that was not handed in is REFUSED, and named",
              bench.word(CARD, unmatched))
        check(bench.word(CARD, untagged) == RUN.NOTHING_CHANGED,
              "an old element with no tag is NOTHING CHANGED, not a refusal", bench.word(CARD, untagged))
        check(bench.word(CARD, plain) == RUN.KEPT, "tags that were made read KEPT", bench.word(CARD, plain))

        line = [t for t in far["report"].split("\n") if t.startswith("CHECK WHERE THEY STAND")]
        check(len(line) == 1 and "1 new element(s)" in line[0] and "200 (10000 mm from old 100)" in line[0]
              and far["report"].split("\n")[1] == line[0] and far["made"] == 2,
              "a new element clear of its old one is named, with how far, right after what was made", far["report"])
        check(not any("CHECK WHERE" in one["report"] for one in (plain, near, no_shape, far_none)),
              "not one that stands there, one moved a little, one with no shape, or one that got no tag")

        older = bench.run(before_2022(HARNESS), {"tags": CARD}, [case(good, ["plain", "vertical", "free end"])])
        check(older is not None and older[0]["made"] == 3 and older[0]["notReproduced"] == [],
              "on a release with no turn angle the same tags are made, none said to differ", older)
    finally:
        shutil.rmtree(folder, ignore_errors=True)


def main():
    return RUN.suite("A copied tag: each setting by itself, and a missing file refused", body)


if __name__ == "__main__":
    sys.exit(main())
