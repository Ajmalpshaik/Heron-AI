#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Three cards whose first line did not say what happened, run whole.

    python tests/test_tags_zones_and_templates_run.py
    python tests/test_tags_zones_and_templates_run.py <folder>    # another copy of it

WHAT WAS SEEN, on Revit 2024, 2026-12-28
  * CENTER_ROOM_TAGS version 3 said "centred 4" and KEPT over four tags that stood at
    the middle already (row 5b-3053), and 131 refused tags of an earlier version had no
    reason (row 5b-2410): version 3 gave the first ten.
  * CREATE_HVAC_ZONE version 4, given walls, refused each and kept an EMPTY zone, and
    sent the modeller to Edit Zone for a zone that was there (row 5b-3055).
  * SELECT_VIEW_TEMPLATES version 2, given a usage it does not know, read ANSWERED over
    nothing (row 5b-3051).

HOW, AND WHAT IT CANNOT SAY
The three cards run whole against a small stand-in model (tests/support/cards_run.py),
and the outcome word is the outcome code's own. What Revit itself does with a zone, a
space or a tag, and the Revit 2027 half of the zone card, is NEEDS REAL REVIT - Group VX.
"""

import os
import re
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "support"))
import cards_run as RUN                                           # noqa: E402

check = RUN.check
CARDS = {"tags": "center-room-tags", "zone": "create-hvac-zone", "templates": "select-view-templates"}

HARNESS = r"""
namespace HeronTags.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public enum BuiltInCategory { OST_HVAC_Zones = -1 }
    public class ElementId
    {
        public static readonly ElementId InvalidElementId = new ElementId(-99L);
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
        public double GetLength() { return Math.Sqrt(X * X + Y * Y + Z * Z); }
        public double DistanceTo(XYZ o) { return (this - o).GetLength(); }
        public double DotProduct(XYZ o) { return X * o.X + Y * o.Y + Z * o.Z; }
        public override string ToString() { return X + "," + Y; }
        public static XYZ operator -(XYZ a, XYZ b) { return new XYZ(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static XYZ operator +(XYZ a, XYZ b) { return new XYZ(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static XYZ operator /(XYZ a, double by) { return new XYZ(a.X / by, a.Y / by, a.Z / by); }
    }
    public class Transform { public static Transform Identity { get { return new Transform(); } } public XYZ OfPoint(XYZ at) { return at; } }
    public class Curve { public XYZ A, B; public IList<XYZ> Tessellate() { return new List<XYZ> { A, B }; } }
    public class BoundarySegment { public Curve Of; public Curve GetCurve() { return Of; } }
    public class SpatialElementBoundaryOptions { }
    public class Location { }
    public class LocationPoint : Location { public XYZ Point; }
    public class BoundingBoxXYZ { public XYZ Min, Max; }

    public class Element
    {
        public ElementId Id, LevelId = ElementId.InvalidElementId; public virtual string Name { get; set; } public Document Document; public Location Location;
        public BoundingBoxXYZ get_BoundingBox(View view) { return null; }
    }
    public class Wall : Element { }
    public class Level : Element { }
    public class Phase : Element { }
    public enum ViewType { FloorPlan }
    public class View : Element { public bool IsTemplate; public ViewType ViewType; public ElementId ViewTemplateId = ElementId.InvalidElementId; public XYZ RightDirection = new XYZ(1, 0, 0), UpDirection = new XYZ(0, 1, 0); }
    public class ViewFamilyType : Element { public ElementId DefaultTemplateId = ElementId.InvalidElementId; }
    public class LinkElementId { public ElementId LinkInstanceId, LinkedElementId; }
    public class RevitLinkInstance : Element { public Document GetLinkDocument() { return null; } public Transform GetTotalTransform() { return new Transform(); } }

    // A room 10 by 6, its middle at 5,3.
    public class Room : Element
    {
        public double Area = 60;
        public IList<IList<BoundarySegment>> GetBoundarySegments(SpatialElementBoundaryOptions options)
        {
            var at = new[] { new XYZ(0, 0, 0), new XYZ(10, 0, 0), new XYZ(10, 6, 0), new XYZ(0, 6, 0) };
            return new List<IList<BoundarySegment>> { Enumerable.Range(0, 4).Select(n => new BoundarySegment { Of = new Curve { A = at[n], B = at[(n + 1) % 4] } }).ToList() };
        }
        public bool IsPointInRoom(XYZ at) { return at.X > 0 && at.X < 10 && at.Y > 0 && at.Y < 6; }
    }
    public class RoomTag : Element
    {
        public Room Room; public LinkElementId TaggedRoomId; public ElementId OwnerViewId = ElementId.InvalidElementId; public bool Pinned, Stays; private XYZ _head;
        public XYZ TagHeadPosition { get { return _head; } set { if (Stays && _head != null) return; _head = value; if (Document != null) Document.Touched++; } }
    }

    public class SpaceSet : IEnumerable<Space> { private readonly List<Space> _all = new List<Space>(); public bool Insert(Space one) { _all.Add(one); return true; } public IEnumerator<Space> GetEnumerator() { return _all.GetEnumerator(); } IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); } }
    public class Space : Element { public Zone Zone; public string Turns = ""; }
    public class Zone : Element
    {
        public Phase Phase; public bool IsDefaultZone { get; set; }
        // Revit moves a space without a word; one it will not take it throws on, or says nothing and leaves.
        public bool AddSpaces(SpaceSet which)
        {
            foreach (var one in which)
            {
                if (one.Turns == "throws") throw new InvalidOperationException("The space is not of the phase of the zone.");
                if (one.Turns != "silent") one.Zone = this;
            }
            Document.Touched++;
            return true;
        }
    }
    public class Creation
    {
        public Document Of;
        public Zone NewZone(Level level, Phase phase) { return Of.Add(900, new Zone { Name = "1", LevelId = level.Id, Phase = phase }); }
    }
    public class SubTransaction : IDisposable
    {
        private readonly Document _doc; private Dictionary<string, Element> _model; private Dictionary<Space, Zone> _zones; private int _was;
        public SubTransaction(Document doc) { _doc = doc; }
        public void Start() { _model = new Dictionary<string, Element>(_doc.Model); _zones = _doc.Model.Values.OfType<Space>().ToDictionary(s => s, s => s.Zone); _was = _doc.Touched; }
        public void Commit() { }
        public void RollBack() { _doc.Model = _model; foreach (var one in _zones) one.Key.Zone = one.Value; _doc.Touched = _was; }
        public void Dispose() { }
    }
    public class Document
    {
        public int Touched; public Dictionary<string, Element> Model = new Dictionary<string, Element>();
        public Creation Create { get { return new Creation { Of = this }; } }
        public T Add<T>(long id, T one) where T : Element { one.Id = new ElementId(id); one.Document = this; Model[id.ToString()] = one; return one; }
        public Element GetElement(ElementId id) { Element found; return id != null && Model.TryGetValue(id.ToString(), out found) ? found : null; }
        public void Regenerate() { }
    }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private IEnumerable<Element> _from;
        public FilteredElementCollector(Document doc) { _from = doc.Model.Values.ToList(); }
        public FilteredElementCollector OfClass(Type type) { _from = _from.Where(e => type.IsInstanceOfType(e)); return this; }
        public FilteredElementCollector OfCategory(BuiltInCategory which) { _from = _from.Where(e => e is Zone); return this; }
        public FilteredElementCollector WhereElementIsNotElementType() { return this; }
        public IList<Element> ToElements() { return _from.ToList(); }
        public IEnumerator<Element> GetEnumerator() { return _from.GetEnumerator(); }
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
    using Said = System.Collections.Generic.Dictionary<string, object>;

    public static class Cards
    {
        public static Said Tags(Document doc, IList<Element> elements)
        {
#line 1 "center-room-tags/fragment.cs"
%(tags)s
#line default
            return %(tags.said)s;
        }
        public static Said Zones(Document doc, string zoneName, Level level, Element phase, IList<Element> elements, string zoneType, bool addToExisting)
        {
#line 1 "create-hvac-zone/fragment.cs"
%(zone)s
#line default
            return %(zone.said)s;
        }
        public static Said Templates(Document doc, string nameContains, string usage)
        {
#line 1 "select-view-templates/fragment.cs"
%(templates)s
#line default
            return %(templates.said)s;
        }
    }

    public static class Program
    {
        // 1 and 2 two levels, 3 and 4 two phases, 5 and 6 walls. 10 the Default zone, 11 AHU-1 on Level 1, 12 AHU-2 there,
        // 13 AHU-3 on Level 2, 14 AHU-4 of the other phase. 21 and 22 spaces in the Default zone, 23 in AHU-1, 24 in AHU-2,
        // 25 one Revit throws on, 26 one it leaves without a word.
        // 31 to 34 tags at the middle, 34 pinned and 33 0.5 mm off. 35 one 500 mm off, 36 the same and pinned, 37 one that
        // stays where it is, 38 of no room. 41 to 63 pinned tags, 500 mm off. 71 to 73 view templates, 74 a view on 71.
        static Document Made()
        {
            var doc = new Document();
            var first = doc.Add(1, new Level { Name = "Level 1" }); var second = doc.Add(2, new Level { Name = "Level 2" });
            var now = doc.Add(3, new Phase { Name = "New Construction" }); var was = doc.Add(4, new Phase { Name = "Existing" });
            doc.Add(5, new Wall { Name = "Wall A" }); doc.Add(6, new Wall { Name = "Wall B" });
            var none = doc.Add(10, new Zone { Name = "Default", LevelId = first.Id, Phase = now, IsDefaultZone = true });
            var one = doc.Add(11, new Zone { Name = "AHU-1", LevelId = first.Id, Phase = now });
            var two = doc.Add(12, new Zone { Name = "AHU-2", LevelId = first.Id, Phase = now });
            doc.Add(13, new Zone { Name = "AHU-3", LevelId = second.Id, Phase = now });
            doc.Add(14, new Zone { Name = "AHU-4", LevelId = first.Id, Phase = was });
            var zones = new[] { none, none, one, two, none, none };
            for (var n = 0; n < 6; n++) doc.Add(21 + n, new Space { Name = "Space " + (21 + n), LevelId = first.Id, Zone = zones[n], Turns = n == 4 ? "throws" : n == 5 ? "silent" : "" });
            var room = doc.Add(30, new Room { Name = "Office" }); doc.Add(29, new View { Name = "Plan", Id = null });
            Func<long, double, RoomTag> tag = (id, off) => { var made = new RoomTag { Room = room, OwnerViewId = new ElementId(29L) }; made.TagHeadPosition = new XYZ(5 + off / 304.8, 3, 0); return doc.Add(id, made); };
            tag(31, 0); tag(32, 0); tag(33, 0.5); tag(34, 0).Pinned = true; tag(35, 500); tag(36, 500).Pinned = true; tag(37, 500).Stays = true;
            tag(38, 0).Room = null;
            for (var n = 41; n < 64; n++) tag(n, 500).Pinned = true;
            doc.Add(71, new View { Name = "Mech Plan", IsTemplate = true }); doc.Add(72, new View { Name = "Mech RCP", IsTemplate = true }); doc.Add(73, new View { Name = "Arch", IsTemplate = true });
            doc.Add(74, new View { Name = "Level 1 HVAC", ViewTemplateId = new ElementId(71L) });
            doc.Touched = 0;
            return doc;
        }

        public static void Main(string[] args)
        {
            foreach (var one in JsonDocument.Parse(File.ReadAllText(args[0])).RootElement.EnumerateArray())
            {
                var asked = one.EnumerateArray().Select(x => x.GetString()).ToList();
                var doc = Made();
                Func<int, IList<Element>> given = from => asked.Skip(from).Select(n => doc.Model[n]).ToList();
                Said answer = null;
                if (asked[0] == "tags") answer = Cards.Tags(doc, given(1));
                if (asked[0] == "zone") answer = Cards.Zones(doc, asked[1], (Level)doc.Model["1"], doc.Model["3"], given(3), "", asked[2] == "add");
                if (asked[0] == "templates") answer = Cards.Templates(doc, asked[1], asked[2]);
                answer["_touched"] = doc.Touched;
                answer["_zones"] = doc.Model.Values.OfType<Zone>().Count();
                Console.WriteLine(JsonSerializer.Serialize(answer));
            }
        }
    }
}
"""

NONE, NO, KEPT, ANSWERED = RUN.NOTHING_CHANGED, RUN.REFUSED, RUN.KEPT, RUN.ANSWERED
# what is asked: (the case, the outcome word, words the answer holds, words it must not hold, zones after)
CASES = {
    "four tags at the middle, one of them pinned": (["tags", "31", "32", "33", "34"], NONE, ["4 tag(s) already stood in the middle"], ["NOT centred"], 5),
    "three at the middle and one 500 mm off": (["tags", "31", "32", "33", "35"], KEPT, ["'centred': 1,", "3 tag(s) already stood in the middle"], [], 5),
    "one tag 500 mm off": (["tags", "35"], KEPT, ["'centred': 1,"], ["already stood"], 5),
    "one 500 mm off and one off and pinned": (["tags", "35", "36"], KEPT, ["'centred': 1,", "it is pinned - unpin it first", "36"], [], 5),
    "a pinned tag 500 mm off": (["tags", "36"], NO, ["it is pinned - unpin it first"], [], 5),
    "a tag Revit does not move": (["tags", "37"], NO, ["500 mm from"], [], 5),
    "a tag of no room": (["tags", "38"], NONE, ["'orphanTags': ['38']"], [], 5),
    "25 refused for two reasons": (["tags", "35", "36", "37"] + [str(n) for n in range(41, 64)], KEPT,
        ["24 tag(s) NOT centred - it is pinned", "and 14 more for this reason", "1 tag(s) NOT centred - Revit took the move"], [], 5),

    "walls into a new zone": (["zone", "AHU-9", "", "5", "6"], NO, ["Wall A (id 5) is not a Space", "Wall B (id 6) is not a Space", "no zone was made"], [], 5),
    "nothing into a new zone": (["zone", "AHU-9", ""], NO, ["no zone was made"], [], 5),
    "two spaces of the Default zone into a new zone": (["zone", "AHU-9", "", "21", "22"], KEPT, ["'added': 2", "2 space(s) added"], ["TAKEN OUT", "LEFT zone"], 6),
    "a space and a wall into a new zone": (["zone", "AHU-9", "", "21", "5"], KEPT, ["'added': 1", "Wall A (id 5) is not a Space"], [], 6),
    "a space of another zone into a new zone": (["zone", "AHU-9", "", "21", "24"], KEPT, ["Space 24 (id 24) LEFT zone 'AHU-2'", "1 space(s) were TAKEN OUT"], [], 6),
    "one space Revit will not take, into a new zone": (["zone", "AHU-9", "", "25"], NO, ["Space 25 (id 25) was rejected - The space is not of the phase", "no zone was made"], [], 5),
    "one space Revit leaves without a word": (["zone", "AHU-9", "", "21", "26"], KEPT, ["'added': 1", "Space 26 (id 26) is NOT in the zone"], [], 6),
    "a name a zone has": (["zone", "ahu-1", "", "21"], NO, ["already an HVAC zone called 'AHU-1' (id 11, on Level 1)", "addToExisting=true"], ["Edit Zone"], 5),
    "into the zone that is there": (["zone", "ahu-1", "add", "21", "23", "24"], KEPT,
        ["'added': 2", "2 space(s) added to the zone 'AHU-1' that was there (id 11)", "were in the zone 'AHU-1' already and were left there: Space 23 (id 23)", "LEFT zone 'AHU-2'"], [], 5),
    "the same again": (["zone", "AHU-1", "add", "23"], NONE, ["already and were left there"], [], 5),
    "walls into the zone that is there": (["zone", "AHU-1", "add", "5"], NO, ["none was added to 'AHU-1'"], [], 5),
    "into a zone no one has": (["zone", "AHU-9", "add", "21"], NO, ["no HVAC zone called 'AHU-9'", "'AHU-1', 'AHU-2', 'AHU-4'"], ["Default"], 5),
    "into a zone of another level": (["zone", "AHU-3", "add", "21"], NO, ["is on Level 2, not on Level 1"], [], 5),
    "into a zone of another phase": (["zone", "AHU-4", "add", "21"], NO, ["is of the phase Existing, not New Construction"], [], 5),
    "into the Default zone": (["zone", "Default", "add", "24"], NO, ["is the project's own Default zone"], [], 5),
    "into a zone with no name given": (["zone", "", "add", "21"], NO, ["needs the name of the zone"], [], 5),
    "a new zone with no name given": (["zone", "", "", "21"], KEPT, ["'added': 1"], [], 6),

    "templates of a usage it does not know": (["templates", "", "any"], NO, ["usage 'any' is not one of all, used or unused"], [], 5),
    "every template": (["templates", "", "all"], ANSWERED, ["'found': 3"], ["is not one of"], 5),
    "the unused": (["templates", "mech", "Unused"], ANSWERED, ["'found': 1", "Mech RCP"], [], 5),
    "a name no template has": (["templates", "Zz", "all"], ANSWERED, ["'found': 0"], ["is not one of"], 5),
}


def at_the_top(bench, card):
    """The names a script leaves behind: what is declared outside every brace. The answer prints them all."""
    with open(bench.path(card, "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
        text = handle.read()
    text = re.sub(r"(?m)^\s*//.*$|\s+//\s.*$", "", text)
    text = re.sub(r'"(?:\\.|[^"\\])*"|\'(?:\\.|[^\'\\])\'', '""', text)
    kept, depth = [], 0
    for letter in text:
        depth -= letter == "}"
        if depth == 0:
            kept.append(letter)
        depth += letter == "{"
    return set(re.findall(r"(?m)^(?:const )?[\w<>\[\], .?]+? (\w+)\s*(?:=[^=>]|;)", "".join(kept)))


def body(bench):
    answers = bench.run(HARNESS, CARDS, [case[0] for case in CASES.values()])
    if answers is None:
        check(False, "the cards' C# builds and runs")
        return
    for (label, (case, word, held, not_held, zones)), answer in zip(CASES.items(), answers):
        said = str(answer)
        got = bench.word(CARDS[case[0]], answer)
        check(got == word, "%s: %s" % (label, word), "%s - %s" % (got, said[:500]))
        for words in held:
            check(words in said, "%s: it says %r" % (label, words), said[:500])
        for words in not_held:
            check(words not in said, "%s: it does not say %r" % (label, words), said[:500])
        check(answer["_zones"] == zones, "%s: %d zones after it" % (label, zones), answer["_zones"])
        if word in (NO, NONE):
            check(answer["_touched"] == 0, "%s: and nothing was touched" % label)
    by = dict(zip(CASES, answers))
    many = by["25 refused for two reasons"]
    counted = [int(re.match(r"(\d+) tag", line).group(1)) for line in many["findings"] if "NOT centred" in line]
    check(len(many["refused"]) == 25 and sum(counted) == 25, "every refused tag is under a reason", counted)
    for card in ("center-room-tags", "create-hvac-zone"):
        left = at_the_top(bench, card) - set(p["name"] for p in bench.provides(card))
        check(not left, "%s: nothing it works with is left behind to be printed" % card, sorted(left))


if __name__ == "__main__":
    sys.exit(RUN.suite("TAGS, ZONES AND TEMPLATES SAY WHAT HAPPENED", body))
