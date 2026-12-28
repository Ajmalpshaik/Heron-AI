#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The rooms with no area are said first - SELECT_UNENCLOSED_ROOMS (row 5b-3145).

    python tests/test_rooms_with_no_area_first_run.py             # this repository
    python tests/test_rooms_with_no_area_first_run.py <folder>    # another copy of it

Seen on Revit 2024: the reply listed the 56 rooms looked through before the 16 found.
The card's whole C# is run against stand-in rooms; what Revit answers NEEDS REAL REVIT.

EXIT CODES: 0 as described, 1 it is not, 3 no .NET SDK here, so NOTHING was checked.
"""

import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "support"))
import cards_run as RUN                                           # noqa: E402

check = RUN.check
CARD = "select-unenclosed-rooms"

HARNESS = r"""
namespace HeronRooms.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public enum BuiltInCategory { None, OST_Rooms, OST_MEPSpaces, OST_Areas }
    public class ElementId { public static readonly ElementId InvalidElementId = new ElementId(-1); public int N; public ElementId(int n) { N = n; } public override string ToString() { return N.ToString(); } }
    public class Element { public ElementId Id; public string Name = ""; public BuiltInCategory Kind; public ElementId GetTypeId() { return null; } }
    public class SpatialElement : Element { public double Area; public object Location; public string Number = ""; }
    public class RevitLinkInstance : Element { public Document GetLinkDocument() { return null; } }
    public class Document { public string Title = "Test"; public List<Element> All = new List<Element>(); }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private IEnumerable<Element> _all;
        public FilteredElementCollector(Document doc) { _all = doc.All; }
        public FilteredElementCollector OfCategory(BuiltInCategory kind) { _all = _all.Where(e => e.Kind == kind); return this; }
        public FilteredElementCollector WhereElementIsNotElementType() { return this; }
        public FilteredElementCollector OfClass(Type one) { _all = _all.Where(e => one.IsInstanceOfType(e)); return this; }
        public int GetElementCount() { return _all.Count(); }
        public IEnumerator<Element> GetEnumerator() { return _all.ToList().GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
}

namespace HeronRooms
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronRooms.Stand;

    public static class Program
    {
        private static Dictionary<string, object> Card(Document doc, bool includeRooms, bool includeSpaces, bool includeAreas, bool includeLinks)
        {
#line 1 "select-unenclosed-rooms/fragment.cs"
%(card)s
#line default
            return %(card.said)s;
        }

        public static int Main(string[] args)
        {
            foreach (var one in JsonDocument.Parse(File.ReadAllText(args[0])).RootElement.EnumerateArray())
            {
                var n = one.EnumerateArray().ToList();
                var doc = new Document();
                // sound, placed and not enclosed, never placed
                for (var kind = 0; kind < 3; kind++)
                    for (var i = 0; i < n[kind].GetInt32(); i++)
                        doc.All.Add(new SpatialElement { Id = new ElementId(doc.All.Count + 1), Kind = BuiltInCategory.OST_Rooms, Area = kind == 0 ? 100 : 0, Location = kind == 2 ? null : new object() });
                Console.WriteLine(JsonSerializer.Serialize(Card(doc, n[3].GetBoolean(), n[4].GetBoolean(), false, false)));
            }
            return 0;
        }
    }
}
"""

# sound, not enclosed, never placed, includeRooms, includeSpaces; found; the sentence
CASES = [
    ([40, 12, 4, True, False], 16, "16 of 56 room(s) in this model have no area: 12 placed where the boundaries do not close, 4 never placed."),
    ([5, 0, 0, True, False], 0, "Every one of the 5 room(s) in this model has an area."),
    ([0, 0, 0, True, True], 0, "This model holds no room(s) and space(s), so there was none to look at."),
    ([5, 1, 0, False, False], 0, "Nothing was looked at: includeRooms, includeSpaces and includeAreas are all false."),
]


def body(bench):
    said = bench.run(HARNESS, {"card": CARD}, [one[0] for one in CASES])
    if not check(said is not None, "the card's C# builds and answers every case (%s)" % bench.tfm):
        return
    with open(bench.path(CARD, "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
        code = handle.read()
    # Whatever stands outside every block is handed back and printed.
    before = code.partition("var candidates")[0]
    check(before.count("\n{\n") == before.count("\n}\n") + 1, "what was looked through stays inside its block, and is not handed back")
    for (what, found, words), got in zip(CASES, said):
        check(len(got["elements"]) == found and got.get("findings") == [words], words, got.get("findings"))
        check(got["roomsChecked"] == (sum(what[:3]) if what[3] else 0), "  roomsChecked as before", got["roomsChecked"])


if __name__ == "__main__":
    sys.exit(RUN.suite("The rooms with no area are said first (row 5b-3145)", body))
