#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
What is on the sheets, and which views show an element, both stop themselves in
time and never give a part for the whole - the two cards' own C#, run against a
stand-in project with a clock of its own.

    python tests/test_view_reads_stop_in_time.py

WHY THIS EXISTS
---------------
Rows 5b-2523 and 5b-2524. On Revit's own samples, asked for the first time,
LIST_VIEWS_ON_SHEET took 33.5 s over 26 sheets and FIND_VIEWS_SHOWING_ELEMENT
29.8 s; the same question again took 0.4 s. Revit draws a view the first time it
is asked for its box or its elements. Heron stops a read at 50 seconds and it
gives nothing, so on a real project both answered nothing.

HOW
---
As tests/test_family_tables_time_limit.py: each fragment.cs whole, compiled
against a small stand-in. Drawing a view moves the stand-in clock, once per view,
so no case waits. No vendor type is named.

WHAT IT CANNOT SAY
------------------
How long Revit takes to draw a real view, or which of these calls makes it draw
one. A view that takes longer than the time left still runs into Heron's own
stop. A pass is NOT a proof: NEEDS REAL REVIT.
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

CARDS = os.path.join(RUNNER.ROOT, "brain", "fragments")
SHEETS = os.path.join(CARDS, "list-views-on-sheet", "impl", "any", "fragment.cs")
SHOWING = os.path.join(CARDS, "find-views-showing-element", "impl", "any", "fragment.cs")

# Heron gives a job 50 seconds, counted from before the script is compiled -
# HeronRunClock, RevitFragment.Run. A first compile was measured at 7.3 s.
HERON_STOPS_AT = 50 - 8

STAND_INS = r"""
namespace HeronViews.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public enum BuiltInParameter { VIEW_SCALE, VIEWPORT_DETAIL_NUMBER }
    public enum BuiltInCategory { OST_TitleBlocks }
    public enum CategoryType { Model, Annotation }
    public enum ViewType { FloorPlan, CeilingPlan, EngineeringPlan, AreaPlan, Elevation, Section, Detail, ThreeD, DraftingView,
        Legend, Rendering, DrawingSheet, Schedule }

    public class ElementId
    {
        public readonly long Value;
        public ElementId(long value) { Value = value; }
        public static ElementId InvalidElementId = new ElementId(-1);
        public override string ToString() { return Value.ToString(System.Globalization.CultureInfo.InvariantCulture); }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other).Value == Value; }
        public override int GetHashCode() { return Value.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public class XYZ { public double X, Y, Z; public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; } }
    public class Outline { public XYZ MinimumPoint, MaximumPoint; }
    public class BoundingBoxXYZ { public XYZ Min, Max; }
    public class Category { public CategoryType CategoryType; public string Name = "Floors"; }
    public class Parameter
    {
        public string Text; public int Number;
        public bool HasValue { get { return true; } }
        public string AsString() { return Text; }
        public int AsInteger() { return Number; }
    }
    public class Element
    {
        public ElementId Id;
        public string Name = "";
        public Category Category;
        public ElementId OwnerViewId = ElementId.InvalidElementId;
        public ElementId GetTypeId() { return new ElementId(9900); }
        public Parameter get_Parameter(BuiltInParameter which)
        {
            if (which == BuiltInParameter.VIEW_SCALE) return new Parameter { Number = 100 };
            return new Parameter { Text = this is Viewport ? ((Viewport)this).Detail : "" };
        }
        public BoundingBoxXYZ get_BoundingBox(View view)
        {
            return new BoundingBoxXYZ { Min = new XYZ(0, 0, 0), Max = this is ScheduleSheetInstance ? new XYZ(0.2, 0.2, 0) : new XYZ(3, 2, 0) };
        }
    }
    public class View : Element
    {
        public Document Of;
        public bool IsTemplate, WillNotSay, Drawn;
        public bool CanBePrinted = true;
        public ViewType ViewType;
        public int DrawnInMs;
        public List<ElementId> Shows = new List<ElementId>();
        public void Draw()
        {
            if (Drawn) return;
            Drawn = true;
            Of.DrawnViews.Add(Id.Value);
            HeronViews.Environment.Now += DrawnInMs;
        }
    }
    public class View3D : View { public bool IsPerspective { get { return false; } } }
    public class ViewSheet : View
    {
        public string SheetNumber;
        public bool IsPlaceholder;
        public ICollection<ElementId> GetAllViewports()
        {
            return Of.Model.OfType<Viewport>().Where(p => p.SheetId == Id).Select(p => p.Id).ToList();
        }
    }
    public class Viewport : Element
    {
        public Document Of;
        public ElementId ViewId, SheetId;
        public string Detail;
        public double At;
        public Outline GetBoxOutline()
        {
            ((View)Of.GetElement(ViewId)).Draw();
            return new Outline { MinimumPoint = new XYZ(At, 0, 0), MaximumPoint = new XYZ(At + 1, 1, 0) };
        }
        public XYZ GetBoxCenter() { return new XYZ(At + 0.5, 0.5, 0); }
    }
    public class ScheduleSheetInstance : Element
    {
        public ElementId ScheduleId;
        public bool IsTitleblockRevisionSchedule;
        public XYZ Point = new XYZ(0, 0, 0);
    }
    public class TitleBlock : Element { }
    public class Document
    {
        public string Title = "Example.rvt";
        public List<Element> Model = new List<Element>();
        public List<long> DrawnViews = new List<long>();
        public Element GetElement(ElementId id) { return Model.FirstOrDefault(e => e.Id == id); }
    }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private readonly Document _doc;
        private IEnumerable<Element> _found;
        public FilteredElementCollector(Document doc) { _doc = doc; _found = doc.Model; }
        public FilteredElementCollector(Document doc, ElementId view)
        {
            _doc = doc;
            var of = (View)doc.GetElement(view);
            of.Draw();
            if (of.WillNotSay) throw new InvalidOperationException("no");
            _found = of is ViewSheet ? doc.Model.Where(e => (e is TitleBlock && e.OwnerViewId == view) || of.Shows.Contains(e.Id)) : doc.Model.Where(e => of.Shows.Contains(e.Id));
        }
        public static bool IsViewValidForElementIteration(Document doc, ElementId view) { return ((View)doc.GetElement(view)).ViewType != ViewType.Schedule; }
        public FilteredElementCollector OfClass(Type type) { _found = _found.Where(e => type.IsInstanceOfType(e)); return this; }
        public FilteredElementCollector OfCategory(BuiltInCategory category) { _found = _found.Where(e => e is TitleBlock); return this; }
        public FilteredElementCollector WhereElementIsNotElementType() { return this; }
        public ICollection<ElementId> ToElementIds() { return _found.Select(e => e.Id).ToList(); }
        public IEnumerator<Element> GetEnumerator() { return _found.ToList().GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
}
"""

HARNESS = r"""
namespace HeronViews
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronViews.Stand;

    // The fragment's clock, in the namespace it is compiled in, so it is found before the real one.
    public static class Environment { public static int Now; public static int TickCount { get { return Now; } } }

    public static class Card
    {
        public static Dictionary<string, object> Sheets(Document doc, string sheetNumber, string viewName, int timeLimitSeconds)
        {
#line 1 "list-views-on-sheet/fragment.cs"
%(sheets)s
#line default
            return new Dictionary<string, object> { { "views", viewsOnSheet }, { "viewCount", viewCount }, { "schedules", schedulesOnSheet },
                { "scheduleCount", scheduleCount }, { "off", offTitleBlockCount }, { "overlaps", overlapCount }, { "sheetRead", sheetRead },
                { "sheetsRead", sheetsRead }, { "notChecked", notChecked }, { "viewProblem", viewProblem }, { "findings", findings }, { "refused", %(refused)s },
                { "not", %(sheetsNotRead)s }, { "names", %(notRead)s } };
        }

        public static Dictionary<string, object> Showing(Document doc, IList<Element> elements, int timeLimitSeconds)
        {
#line 1 "find-views-showing-element/fragment.cs"
%(showing)s
#line default
            return new Dictionary<string, object> { { "inViews", inViews.ToDictionary(p => p.Key.ToString(), p => p.Value.Select(i => i.Value).ToList()) },
                { "onSheets", onSheets.ToDictionary(p => p.Key.ToString(), p => p.Value.Select(i => i.Value).ToList()) },
                { "nowhere", nowhere.Select(i => i.Value) }, { "notRead", viewsNotRead.Select(i => i.Value) },
                { "notAsked", %(viewsNotAsked)s.Select(i => i.Value) }, { "findings", findings } };
        }
    }

    public static class Program
    {
        static Document Build(JsonElement one)
        {
            var doc = new Document();
            foreach (var item in one.GetProperty("views").EnumerateArray())
            {
                var kind = (ViewType)Enum.Parse(typeof(ViewType), item.GetProperty("type").GetString());
                var view = kind == ViewType.DrawingSheet
                    ? new ViewSheet { SheetNumber = item.GetProperty("number").GetString() } : new View();
                view.Of = doc;
                view.Id = new ElementId(item.GetProperty("id").GetInt64());
                view.Name = item.GetProperty("name").GetString();
                view.ViewType = kind;
                view.DrawnInMs = item.GetProperty("ms").GetInt32();
                view.WillNotSay = item.GetProperty("mute").GetBoolean();
                view.Shows = item.GetProperty("shows").EnumerateArray().Select(s => new ElementId(s.GetInt64())).ToList();
                doc.Model.Add(view);
            }
            foreach (var item in one.GetProperty("ports").EnumerateArray())
            {
                var schedule = doc.GetElement(new ElementId(item[2].GetInt64())) as View;
                if (schedule.ViewType == ViewType.Schedule)
                    doc.Model.Add(new ScheduleSheetInstance { Id = new ElementId(item[0].GetInt64()), OwnerViewId = new ElementId(item[1].GetInt64()),
                        ScheduleId = schedule.Id, Name = schedule.Name });
                else
                    doc.Model.Add(new Viewport { Of = doc, Id = new ElementId(item[0].GetInt64()), SheetId = new ElementId(item[1].GetInt64()),
                        ViewId = schedule.Id, Detail = item[3].GetString(), At = item[4].GetDouble() });
            }
            foreach (var sheet in doc.Model.OfType<ViewSheet>().ToList())
                doc.Model.Add(new TitleBlock { Id = new ElementId(8000 + sheet.Id.Value), OwnerViewId = sheet.Id });
            doc.Model.Add(new Element { Id = new ElementId(9900), Name = "Title w Line" });
            foreach (var item in one.GetProperty("things").EnumerateArray())
                doc.Model.Add(new Element { Id = new ElementId(item[0].GetInt64()), OwnerViewId = new ElementId(item[2].GetInt64()), Name = "Slab 200",
                    Category = new Category { CategoryType = item[1].GetString() == "model" ? CategoryType.Model : CategoryType.Annotation } });
            return doc;
        }

        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    var doc = Build(one);
                    Environment.Now = one.GetProperty("clock").GetInt32();
                    var from = Environment.Now;
                    Dictionary<string, object> said = null;
                    try
                    {
                        for (var time = 0; time < one.GetProperty("times").GetInt32(); time++)
                        {
                            from = Environment.Now;
                            said = one.GetProperty("card").GetString() == "sheets"
                                ? Card.Sheets(doc, one.GetProperty("sheet").GetString(), one.GetProperty("view").GetString(), one.GetProperty("limit").GetInt32())
                                : Card.Showing(doc, one.GetProperty("wanted").EnumerateArray().Select(w => doc.GetElement(new ElementId(w.GetInt64()))).ToList(),
                                    one.GetProperty("limit").GetInt32());
                        }
                    }
                    catch (InvalidOperationException refused) { said = new Dictionary<string, object> { { "threw", refused.Message } }; }
                    said["drawn"] = doc.DrawnViews;
                    said["seconds"] = unchecked((uint)(Environment.Now - from)) / 1000.0;
                    Console.WriteLine(JsonSerializer.Serialize(said));
                }
            return 0;
        }
    }
}
"""


def view(number, name=None, kind="FloorPlan", ms=0, shows=(), mute=False, sheet=""):
    return {"id": number, "name": name or "View %d" % number, "type": kind, "ms": ms, "shows": list(shows),
            "mute": mute, "number": sheet}


def drawing_set(count, ms, each=1):
    """`count` sheets S-001 up, `each` views on every one, each drawn in `ms`."""
    views, ports = [], []
    for s in range(1, count + 1):
        views.append(view(s, "Sheet %d" % s, "DrawingSheet", sheet="S-%03d" % s))
        for n in range(1, each + 1):
            number = 1000 + 10 * s + n
            views.append(view(number, "Plan %d-%d" % (s, n), ms=ms))
            ports.append([number + 2000, s, number, str(n), 1.2 * (n - 1)])
    return views, ports


def case(card, views, ports=(), things=(), wanted=(), sheet="all", name="all", limit=35, clock=0, times=1):
    return {"card": card, "views": list(views), "ports": list(ports), "things": list(things), "wanted": list(wanted),
            "sheet": sheet, "view": name, "limit": limit, "clock": clock, "times": times}


SMALL = drawing_set(3, 100, 2)
BIG = drawing_set(40, 2000)
SLOW = drawing_set(1, 20000, 3)
# The second sheet runs out of time half way through its own views.
HALF = drawing_set(4, 9000, 3)
# One legend on sheets 2 and 39 of a big set, and a schedule on sheet 5.
LEGEND = (BIG[0] + [view(700, "Notes", "Legend"), view(701, "Fans", "Schedule")],
          BIG[1] + [[7001, 2, 700, "L", 1.5], [7002, 39, 700, "L", 1.5], [7003, 5, 701, "", 0]])
# A legend that takes 9 s on every sheet it is on - drawn once, so the views it
# shares each sheet with are what takes the time.
EVERY = (BIG[0] + [view(700, "Notes", "Legend")], BIG[1] + [[7100 + s, s, 700, "L", 1.5] for s in range(1, 41)])

PLANS = [view(n, "Plan %d" % n, ms=1000, shows=[900] if n % 10 == 0 else []) for n in range(1, 61)]
PLACED = [view(s, "Sheet %d" % s, "DrawingSheet", ms=3000, sheet="S-%d" % s) for s in (201, 202)]
# One slab in thirty plans, the last two of them on a sheet.
SLAB = ([view(n, "Plan %d" % n, "CeilingPlan" if n == 30 else "FloorPlan", shows=[900]) for n in range(1, 31)]
        + [view(31, "Unused"), view(201, "Ground", "DrawingSheet", sheet="S-1"), view(202, "First", "DrawingSheet", sheet="S-2")])
SLAB_ON = [[301, 201, 30, "1", 0], [302, 202, 29, "1", 0]]
ON = [[301, 201, 60, "1", 0], [302, 202, 50, "1", 0]]
DUCT, NOTE = [900, "model", -1], [901, "note", 400]
FEW = ([view(1, shows=[900]), view(2), view(3, shows=[900, 901]), view(400, "Notes", "Legend", shows=[901]),
        view(401, "Detail", "DraftingView", shows=[])] + PLACED)
FEW_ON = [[301, 201, 3, "1", 0], [302, 201, 400, "2", 0], [303, 202, 400, "1", 0]]

CASES = {
    "sheets, a few": case("sheets", *SMALL),
    "sheets, one": case("sheets", *BIG, sheet="S-002"),
    "sheets, many": case("sheets", *BIG),
    "sheets, many, the clock turning over": case("sheets", *BIG, clock=2147483647 - 5000),
    "sheets, many, asked twice": case("sheets", *BIG, times=3),
    "sheets, one slow sheet": case("sheets", *SLOW),
    "sheets, half a sheet": case("sheets", *HALF),
    "sheets, a longer time": case("sheets", *BIG, limit=300),
    "sheets, one legend": case("sheets", *LEGEND, name="notes"),
    "sheets, one schedule": case("sheets", *LEGEND, name="Fans"),
    "sheets, a legend on all": case("sheets", *EVERY, name="Notes"),
    "sheets, no such view": case("sheets", *LEGEND, name="Note"),
    # Row 5b-2995: what is not in the model is a no; a sheet that is there and empty is not.
    "sheets, no such number": case("sheets", *BIG, sheet="S014"),
    "sheets, no such number, near nothing": case("sheets", *SMALL, sheet="ZZZ999"),
    "sheets, no number": case("sheets", *BIG, sheet=" "),
    "sheets, nothing at all": case("sheets", [], sheet="S-001"),
    "sheets, an empty one": case("sheets", BIG[0], (), sheet="S-002"),
    "sheets, a view on none": case("sheets", BIG[0] + [view(700, "Notes", "Legend")], BIG[1], name="Notes"),
    "sheets, no time": case("sheets", *BIG, limit=4),
    "sheets, too long": case("sheets", *BIG, limit=3601),
    "showing, a few": case("showing", FEW, FEW_ON, [DUCT], [900]),
    "showing, a note": case("showing", FEW, FEW_ON, [DUCT, NOTE], [900, 901]),
    "showing, many": case("showing", PLANS + PLACED, ON, [DUCT], [900]),
    "showing, many, shown nowhere read": case("showing", PLANS + PLACED, ON, [DUCT, [902, "model", -1]], [900, 902]),
    "showing, a longer time": case("showing", PLANS + PLACED, ON, [DUCT, [902, "model", -1]], [900, 902], limit=300),
    "showing, one will not say": case("showing", [view(1, shows=[900]), view(2, mute=True)], (), [DUCT], [900]),
    "showing, one slow view": case("showing", [view(1, ms=40000, shows=[900])], (), [DUCT], [900]),
    "showing, thirty views": case("showing", SLAB, SLAB_ON, [DUCT], [900]),
    "showing, thirty things": case("showing", [view(1, shows=range(900, 930))], (), [[n, "model", -1] for n in range(900, 930)],
                                   range(900, 930)),
    "showing, no time": case("showing", PLANS, (), [DUCT], [900], limit=4),
}


def run(tfm, work):
    def card_text(path):
        with io.open(path, encoding="utf-8") as fh:
            return fh.read()
    sheets, showing = card_text(SHEETS), card_text(SHOWING)

    def there(card, name, otherwise):
        # Asked for only where the card has it, so an older card still builds
        # here and fails on what it answers.
        return name if "var %s " % name in card else otherwise
    text = (HARNESS.replace("%(sheets)s", sheets).replace("%(showing)s", showing)
            .replace("%(sheetsNotRead)s", there(sheets, "sheetsNotRead", "0"))
            .replace("%(notRead)s", there(sheets, "notRead", '""'))
            .replace("%(refused)s", there(sheets, "refused", '""'))
            .replace("%(viewsNotAsked)s", there(showing, "viewsNotAsked", "new List<ElementId>()")))
    with io.open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as fh:
        fh.write(STAND_INS + text)
    with io.open(os.path.join(work, "HeronDelete.csproj"), "w", encoding="utf-8") as fh:
        fh.write(RUNNER.PROJECT % tfm)
    with io.open(os.path.join(work, "cases.json"), "w", encoding="utf-8") as fh:
        json.dump(list(CASES.values()), fh)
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


def ends_on(got):
    """The outcome code's own word for this answer, off the card's own declared results.
    Its rule is read out of the file, as cards_run does it: importing it needs the MCP SDK."""
    import yaml
    sys.path.insert(0, os.path.join(HERE, "support"))
    from cards_run import OUTCOME
    with io.open(os.path.join(os.path.dirname(SHEETS), "..", "..", "fragment.yaml"), encoding="utf-8") as fh:
        provides = yaml.safe_load(fh)["contract"]["provides"]
    given = {"viewsOnSheet": got["views"], "viewCount": got["viewCount"], "schedulesOnSheet": got["schedules"],
             "scheduleCount": got["scheduleCount"], "offTitleBlock": "", "offTitleBlockCount": got["off"],
             "overlaps": "", "overlapCount": got["overlaps"], "refused": got["refused"]}
    reply = {"ok": True, "provides": dict((d["name"], given.get(d["name"], "")) for d in provides)}
    return "REFUSED" if OUTCOME["read_refusal"](reply, provides) else "ANSWERED"


def the_sheets(said):
    print("1. What is on the sheets")
    got = said["sheets, a few"]
    check(got["views"].split(" || ")[0] == "S-001: 1  Plan 1-1  (Floor Plan, 1 : 100)  viewport type 'Title w Line'  box "
          "(0, 0) to (305, 305) mm  centre (152, 152) mm" and got["viewCount"] == 6 and got["sheetsRead"] == 3
          and got["sheetRead"] == "every sheet - 3 read" and got["not"] == 0 and got["names"] == ""
          and got["findings"] == ["3 sheets: 6 views and 0 schedules.", "No box runs past its title block and no two boxes overlap."],
          "in time: every sheet read, and the answer is worded as before - %r" % got["findings"])
    got = said["sheets, one"]
    check(got["sheetRead"] == "S-002 - Sheet 2" and got["viewCount"] == 1 and got["not"] == 0, "one sheet by its number, as before")

    for label in ("sheets, many", "sheets, many, the clock turning over"):
        got = said[label]
        check(got["seconds"] < HERON_STOPS_AT, "%s: it ends before Heron stops it - after %.0f s" % (label, got["seconds"]))
        check(10 < got["sheetsRead"] < 40 and got["not"] == 40 - got["sheetsRead"] and got["viewCount"] == got["sheetsRead"],
              "%s: %d read, %d said to be not read" % (label, got["sheetsRead"], got["not"]))
        check(got["names"].split(" || ") == ["S-%03d - Sheet %d" % (n, n) for n in range(got["sheetsRead"] + 1, 41)],
              "%s: every sheet not read is named" % label)
        first = got["findings"][0]
        check(first.startswith("STOPPED at 35 s: %d of the 40 sheets were NOT READ" % got["not"]) and "again" in first,
              "%s: and that is the first thing said, with how to go on - %r" % (label, first))
        rest = " ".join(got["findings"][1:])
        check(got["sheetRead"] == "%d of 40 sheets - STOPPED before the rest" % got["sheetsRead"]
              and "every sheet" not in got["sheetRead"] and "%d of the 40 sheets" % got["sheetsRead"] in rest
              and "On the sheets read, no box" in rest,
              "%s: nothing in it reads as the whole set - %r, %r" % (label, got["sheetRead"], rest))
    got = said["sheets, many, asked twice"]
    check(got["not"] == 0 and got["viewCount"] == 40, "asked again it goes on from what Revit has drawn, to the end")
    got = said["sheets, one slow sheet"]
    check(got["viewCount"] == 3 and got["not"] == 0, "the first sheet is always read whole")
    got = said["sheets, half a sheet"]
    check(got["sheetsRead"] == 1 and got["viewCount"] == 3 and got["not"] == 3 and "S-002" not in got["views"],
          "a sheet the time ran out on is not read, never half given - got %s views of %s sheets" % (got["viewCount"], got["sheetsRead"]))
    got = said["sheets, a longer time"]
    check(got["not"] == 0 and got["viewCount"] == 40, "a longer time given: every sheet")

    got = said["sheets, one legend"]
    check(got["viewCount"] == 2 and got["not"] == 0 and got["sheetsRead"] == 40
          and got["sheetRead"] == "every sheet - 40 read, 'notes' on 2: S-002 - Sheet 2, S-039 - Sheet 39",
          "one legend by name, on the 2nd and the 39th sheet: both, as before - %r" % got["sheetRead"])
    check(sorted(got["drawn"]) == [700, 1021, 1391], "and only the views on those two sheets are drawn - got %s" % got["drawn"])
    got = said["sheets, one schedule"]
    check(got["scheduleCount"] == 1 and got["viewCount"] == 0 and got["not"] == 0 and got["drawn"] == [1051],
          "one schedule by name, the same - drew %s" % got["drawn"])
    got = said["sheets, a legend on all"]
    said_on = got["findings"]
    check(got["seconds"] < HERON_STOPS_AT and got["not"] > 0 and got["viewCount"] + got["not"] == 40
          and said_on[0].startswith("STOPPED at 35 s: %d of the 40 sheets" % got["not"]) and "'Notes' IS on" in said_on[0],
          "a legend on more sheets than there is time for: the sheets left hold it, and it says so - %r" % said_on[0][:200])
    got = said["sheets, no such view"]
    check(got["viewProblem"] == "no view or schedule named 'Note' - names on those sheets that hold it: Notes" and got["drawn"] == [],
          "a name nothing has: said as before, and nothing drawn for it - %r" % got["viewProblem"])
    check("Nothing named 'Note' is on any sheet read" in got["refused"], "and it is a no - %r" % got["refused"])

    got = said["sheets, no such number"]
    check(got["refused"].startswith("There is no sheet numbered 'S014' in ")
          and "The nearest numbers are: S-014 - Sheet 14, S-004 - Sheet 4, S-010 - Sheet 10, " in got["refused"]
          and got["refused"].count(" - Sheet ") == 5 and got["findings"] == [got["refused"]] and got["drawn"] == [],
          "a number no sheet has is a no, with the nearest - the same one with its dash first - %r" % got["refused"])
    got = said["sheets, no such number, near nothing"]
    check("The nearest numbers are: S-001 - Sheet 1, S-002 - Sheet 2, S-003 - Sheet 3. " in got["refused"],
          "one near nothing: the sheets there are, by number - %r" % got["refused"])
    check("No sheet number was given" in said["sheets, no number"]["refused"], "no number given is a no")
    check("It has no sheets at all" in said["sheets, nothing at all"]["refused"], "a model with no sheets says so")
    for label in ("sheets, an empty one", "sheets, a view on none", "sheets, a few"):
        check(said[label]["refused"] == "", "%s: an answer, not a no" % label)
    for label in ("sheets, no such number", "sheets, no number", "sheets, no such view", "sheets, an empty one"):
        want = "ANSWERED" if label == "sheets, an empty one" else "REFUSED"
        check(ends_on(said[label]) == want, "%s: the outcome line reads %s" % (label, want))
    for label in ("sheets, no time", "sheets, too long"):
        got = said[label]
        check("NOTHING was read" in got.get("threw", "") and got["drawn"] == [], "%s: refused before a view is drawn" % label)


def the_element(said):
    print("2. Which views show an element")
    got = said["showing, a few"]
    check(got["inViews"] == {"900": [1, 3]} and got["onSheets"] == {"900": [201]} and got["nowhere"] == []
          and got["notRead"] == [] and got["notAsked"] == [],
          "in time: the same views in the same order - got %s" % got["inViews"])
    # Row 5b-2819: 35 ids and not one view's name.
    check(got["findings"] == ["Floors 'Slab 200' (id 900): on 1 sheet(s): S-201 'Sheet 201'. In 2 view(s): "
                              "'View 3' (Floor Plan), 'View 1' (Floor Plan)."],
          "the views and the sheet by name, the view on the sheet first - %r" % got["findings"])
    check(sorted(got["drawn"]) == [1, 2, 3],
          "a thing in the model is not looked for on a sheet, a legend or a drafting view - drew %s" % got["drawn"])
    got = said["showing, thirty views"]
    line = got["findings"][0] if got["findings"] else ""
    check(len(got["findings"]) == 1 and "on 2 sheet(s): S-1 'Ground', S-2 'First'. In 30 view(s): 'Plan 29' (Floor Plan), "
          "'Plan 30' (Reflected Ceiling Plan), 'Plan 1' (Floor Plan)" in line and line.endswith("'Plan 23' (Floor Plan) and 5 more.")
          and "Unused" not in line, "thirty views: 25 named and the rest counted - %r" % line[-120:])
    got = said["showing, thirty things"]
    check(len(got["findings"]) == 21 and got["findings"][0].startswith("Floors 'Slab 200' (id 900): on no sheet. In 1 view(s)")
          and got["findings"][-1].startswith("10 more element(s) are shown in a view and are not named here"),
          "thirty things: 20 lines and the rest counted - %r" % got["findings"][-1:])
    card = "\n" + io.open(SHOWING, encoding="utf-8").read()
    at_top = [name for name in ("started", "sheetsOf", "shows", "toAsk", "wanted", "notReadNames") if "\nvar %s " % name in card]
    check(not at_top, "none of the card's own working lists is printed in the reply - found %s" % at_top)
    got = said["showing, a note"]
    check(got["inViews"] == {"900": [1, 3], "901": [3, 400]} and got["onSheets"] == {"900": [201], "901": [201, 202]}
          and len(got["drawn"]) == 7,
          "with a note among them every view is asked, and a legend on two sheets gives both - got %s" % got["onSheets"])

    got = said["showing, many"]
    first = got["findings"][0] if got["findings"] else ""
    check(got["seconds"] < HERON_STOPS_AT, "many: it ends before Heron stops it - after %.0f s" % got["seconds"])
    check(got["onSheets"] == {"900": [202, 201]} or got["onSheets"] == {"900": [201, 202]},
          "many: the views on sheets were asked first - got %s" % got["onSheets"])
    check(first.startswith("STOPPED at 35 s: %d of the 60 views" % len(got["notAsked"])) and len(got["notAsked"]) > 0
          and "NOT ASKED" in first and "none of those is on a sheet" in first and "'Plan 59'" in first,
          "many: how many were not asked, by name, and that none is on a sheet - %r" % first[:260])
    check(all(v in (50, 60) or v < 60 for v in got["inViews"]["900"]) and got["inViews"]["900"] == sorted(got["inViews"]["900"]),
          "many: what was found keeps the order it always had - got %s" % got["inViews"]["900"])
    got = said["showing, many, shown nowhere read"]
    words = " ".join(got["findings"])
    check(got["nowhere"] == [] and "902" in words and "not \"shown nowhere\"" in words,
          "an element not found before the time ran out is never in `nowhere` - got %s" % got["nowhere"])
    got = said["showing, a longer time"]
    check(got["nowhere"] == [902] and got["notAsked"] == [] and got["inViews"]["900"] == [10, 20, 30, 40, 50, 60],
          "a longer time given: every view, and the element shown nowhere is said")
    check(any(one == "1 element(s) are shown in no view that prints: 902." for one in got["findings"]), "    and in words - %r" % got["findings"][-1:])
    got = said["showing, one will not say"]
    check(got["notRead"] == [2] and got["notAsked"] == [] and "would NOT say" in " ".join(got["findings"]),
          "a view that will not answer is still said, and apart")
    got = said["showing, one slow view"]
    check(got["inViews"] == {"900": [1]} and got["notAsked"] == [], "the first view is always asked")
    got = said["showing, no time"]
    check("NOTHING was read" in got.get("threw", "") and got["drawn"] == [], "no time: refused before a view is drawn")


def main():
    print("The two view reads stop themselves in time (rows 5b-2523, 5b-2524)")
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-views-")
    try:
        said = run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(said is not None, "both cards' C# builds and answers every case (%s)" % tfm):
        return 1
    the_sheets(said)
    the_element(said)
    print()
    if RUNNER.FAILURES:
        print("FAILED  %d check(s)" % len(RUNNER.FAILURES))
        return 1
    print("PASS    both stop themselves in time, and a part is never given for the whole")
    return 0


if __name__ == "__main__":
    sys.exit(main())
