#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A room that holds nothing because Revit gives it no area says so -
FILTER_ELEMENTS_IN_ROOM's own C#, run against a stand-in model.

    python tests/test_room_without_area_said.py

WHY THIS EXISTS
---------------
Row 5b-2526, seen in Revit 2024. A room placed where the walls do not close came
back with 0 inside, 9 outside and no finding: the same answer as an ordinary
empty room, so somebody goes looking for the 9 elements and never for the gap.

HOW
---
As tests/test_family_tables_time_limit.py: the whole fragment.cs, compiled
against a small stand-in. No vendor type is named.

WHAT IT CANNOT SAY
------------------
That Revit gives a boundary for a redundant room and none for one that is not
enclosed. A pass is NOT a proof: NEEDS REAL REVIT.
Exits 3 when .NET is absent or cannot build here, which is NOT a pass.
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

CARD = os.path.join(RUNNER.ROOT, "brain", "fragments", "filter-elements-in-room", "impl", "any", "fragment.cs")

PROGRAM = r"""
namespace HeronRoom.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public enum BuiltInParameter { ROOM_PHASE_ID, LEVEL_IS_BUILDING_STORY, ALL_MODEL_MARK }
    public enum BuiltInCategory { OST_Doors = -2000023, OST_Windows = -2000014 }
    public class ElementId
    {
        public readonly long Value;
        public static ElementId InvalidElementId = new ElementId(-1L);
        public ElementId(long value) { Value = value; }
        public ElementId(BuiltInCategory value) { Value = (long)value; }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other).Value == Value; }
        public override int GetHashCode() { return Value.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public class XYZ { public double X, Y, Z; public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; }
        public static XYZ operator +(XYZ a, XYZ b) { return new XYZ(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static XYZ operator *(XYZ a, double by) { return new XYZ(a.X * by, a.Y * by, a.Z * by); } }
    public class BoundingBoxXYZ { public XYZ Min, Max; }
    public class Curve { public bool IsBound; public XYZ Evaluate(double at, bool normal) { return null; } }
    public class Arc : Curve { public XYZ Center; }
    public class Ellipse : Curve { public XYZ Center; }
    public class Location { }
    public class LocationPoint : Location { public XYZ Point; }
    public class LocationCurve : Location { public Curve Curve; }
    public class Category { public ElementId Id; }
    public class Parameter
    {
        public bool HasValue { get { return true; } }
        public int AsInteger() { return 1; }
        public string AsString() { return ""; }
        public ElementId AsElementId() { return ElementId.InvalidElementId; }
    }
    public class Element
    {
        public ElementId Id;
        public Category Category;
        public Location Location;
        public Document Document;
        public Parameter get_Parameter(BuiltInParameter which) { return new Parameter(); }
        public virtual BoundingBoxXYZ get_BoundingBox(object view) { return null; }
    }
    public class Phase : Element { }
    public class Wall : Element { }
    public class Level : Element { public string Name; public double ProjectElevation; }
    public class FamilyInstance : Element
    {
        public Element Host;
        public Room get_FromRoom(Phase phase) { return null; }
        public Room get_ToRoom(Phase phase) { return null; }
    }
    public class SpatialElementBoundaryOptions { }
    public class SpatialElement : Element
    {
        public Level Level;
        public double Size, UnboundedHeight, BaseOffset;
        public bool AreaRefused, EdgesRefused;
        public int Loops;
        public double Area { get { if (AreaRefused) throw new InvalidOperationException("no"); return Size; } }
        public IList<IList<Curve>> GetBoundarySegments(SpatialElementBoundaryOptions options)
        {
            if (EdgesRefused) throw new InvalidOperationException("no");
            return Enumerable.Range(0, Loops).Select(n => (IList<Curve>)new List<Curve>()).ToList();
        }
        public override BoundingBoxXYZ get_BoundingBox(object view)
        {
            return Size <= 0 ? null : new BoundingBoxXYZ { Min = new XYZ(0, 0, 0), Max = new XYZ(10, 10, 9) };
        }
        protected bool Holds(XYZ p) { return Size > 0 && p.X > 0 && p.X < 10 && p.Y > 0 && p.Y < 10 && p.Z >= 0 && p.Z < 9; }
    }
    public class Room : SpatialElement { public bool IsPointInRoom(XYZ p) { return Holds(p); } }
    public class Space : SpatialElement { public bool IsPointInSpace(XYZ p) { return Holds(p); } }
    public class Document
    {
        public List<Element> Model = new List<Element>();
        public Element GetElement(ElementId id) { return Model.FirstOrDefault(e => e.Id == id); }
    }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private IEnumerable<Element> _found;
        public FilteredElementCollector(Document doc) { _found = doc.Model; }
        public FilteredElementCollector OfClass(Type type) { _found = _found.Where(e => type.IsInstanceOfType(e)); return this; }
        public IEnumerator<Element> GetEnumerator() { return _found.ToList().GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
}
namespace HeronRoom
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronRoom.Stand;

    public static class Program
    {
        static Dictionary<string, object> Card(SpatialElement room, IList<Element> elements)
        {
#line 1 "filter-elements-in-room/fragment.cs"
%(card)s
#line default
            return new Dictionary<string, object> { { "in", elements.Select(e => e.Id.Value) }, { "out", outside.Select(i => i.Value) },
                { "noPoint", noPoint.Select(i => i.Value) }, { "findings", findings } };
        }

        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    var doc = new Document();
                    var level = new Level { Id = new ElementId(5L), Document = doc };
                    doc.Model.Add(level);
                    doc.Model.Add(new Level { Id = new ElementId(6L), Document = doc, ProjectElevation = 12 });
                    var room = one.GetProperty("space").GetBoolean() ? (SpatialElement)new Space() : new Room();
                    room.Id = new ElementId(1L);
                    room.Document = doc;
                    room.Level = level;
                    room.Size = one.GetProperty("area").GetDouble();
                    room.Loops = one.GetProperty("loops").GetInt32();
                    room.AreaRefused = one.GetProperty("areaRefused").GetBoolean();
                    room.EdgesRefused = one.GetProperty("edgesRefused").GetBoolean();
                    if (one.GetProperty("placed").GetBoolean()) room.Location = new LocationPoint { Point = new XYZ(5, 5, 0) };
                    var things = new List<Element>();
                    foreach (var at in one.GetProperty("at").EnumerateArray())
                        things.Add(new Element { Id = new ElementId(100L + things.Count), Document = doc,
                            Location = new LocationPoint { Point = new XYZ(at.GetDouble(), 5, 3) } });
                    Console.WriteLine(JsonSerializer.Serialize(Card(room, things)));
                }
            return 0;
        }
    }
}
"""


def case(area, loops, placed=True, at=(5, 20), space=False, area_refused=False, edges_refused=False):
    return {"area": area, "loops": loops, "placed": placed, "at": list(at), "space": space,
            "areaRefused": area_refused, "edgesRefused": edges_refused}


CASES = {
    "enclosed": case(100, 1),
    "enclosed and empty": case(100, 1, at=(20, 30)),
    "not enclosed": case(0, 0),
    "a space not enclosed": case(0, 0, space=True),
    "redundant": case(0, 1),
    "no edges given": case(0, 1, edges_refused=True),
    "not placed": case(0, 0, placed=False),
    "area not given": case(100, 1, area_refused=True),
}


def run(tfm, work):
    with io.open(CARD, encoding="utf-8") as fh:
        text = PROGRAM.replace("%(card)s", fh.read())
    for name, body in (("Program.cs", text), ("HeronDelete.csproj", RUNNER.PROJECT % tfm),
                       ("cases.json", json.dumps(list(CASES.values())))):
        with io.open(os.path.join(work, name), "w", encoding="utf-8") as fh:
            fh.write(body)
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
    return dict(zip(CASES, (json.loads(line) for line in lines)))


def main():
    print("A placed room with no area says why nothing is in it (row 5b-2526)")
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-room-")
    try:
        said = run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(said is not None, "the card's C# builds and answers every case (%s)" % tfm):
        return 1

    got = said["enclosed"]
    check(got["in"] == [100] and got["out"] == [101] and got["findings"] == [], "an enclosed room: as before, nothing to say")
    check(said["enclosed and empty"]["findings"] == [] and said["enclosed and empty"]["in"] == [],
          "an enclosed room with nothing in it is not called anything else")
    for label in ("not enclosed", "a space not enclosed", "no edges given"):
        got = said[label]
        words = " ".join(got["findings"])
        check(got["in"] == [] and got["out"] == [100, 101] and len(got["findings"]) == 1 and "NOT ENCLOSED" in words
              and "gap" in words and "Room Bounding" in words and "separation line" in words,
              "%s: said, with what to look at - %r" % (label, words))
    check("or another room" in " ".join(said["no edges given"]["findings"])
          and "another room" not in " ".join(said["not enclosed"]["findings"]),
          "with no boundary given, both reasons are named")
    words = " ".join(said["redundant"]["findings"])
    check("REDUNDANT" in words and "another room" in words and "NOT ENCLOSED" not in words,
          "a second room in one enclosure is told apart - %r" % words)
    words = " ".join(said["not placed"]["findings"])
    check("NOT PLACED" in words and "NOT ENCLOSED" not in words and len(said["not placed"]["findings"]) == 1,
          "a room that is not placed keeps its own sentence")
    check(said["area not given"]["findings"] == [] and said["area not given"]["in"] == [100],
          "an area Revit would not give is not called nought")

    print()
    if RUNNER.FAILURES:
        print("FAILED  %d check(s)" % len(RUNNER.FAILURES))
        return 1
    print("PASS    a room that can hold nothing says so, and why")
    return 0


if __name__ == "__main__":
    sys.exit(main())
