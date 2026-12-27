#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The report of every family's size tables stops itself in time and gives what it
read - the card's own C#, run against a stand-in project with a clock of its own.

    python tests/test_family_tables_time_limit.py

WHY THIS EXISTS
---------------
Row 5b-2400, issue #2313, seen in Revit 2024. REPORT_FAMILY_TABLES_IN_PROJECT
asked with no name opened every loaded family. Heron stopped it at 50 seconds
and it gave nothing.

HOW
---
As tests/test_railing_all_or_nothing.py: the whole of fragment.cs is compiled
against a small stand-in. Opening a family moves the stand-in clock, so no case
waits. No vendor type is named.

WHAT IT CANNOT SAY
------------------
How long Revit takes to open a real family. One that takes longer than the time
left still runs into Heron's own stop. A pass is NOT a proof: NEEDS REAL REVIT.
Exits 3 when .NET is absent or cannot build here, which is NOT a pass.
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

FRAGMENT = os.path.join(RUNNER.ROOT, "brain", "fragments", "report-family-tables-in-project",
                        "impl", "any", "fragment.cs")

# Heron gives a job 50 seconds, counted from before the script is compiled -
# HeronRunClock, RevitFragment.Run. A first compile was measured at 7.3 s.
HERON_STOPS_AT = 50 - 8

STAND_INS = r"""
namespace HeronTables.Stand
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    public class ElementId { public string Of; }
    public class Element { public string Name; public ElementId Id = new ElementId(); }
    public class Family : Element
    {
        public bool IsEditable = true;
        public int OpensInMs;
        public List<FamilySizeTable> Tables = new List<FamilySizeTable>();
    }
    public class Document
    {
        public string Title;
        public bool IsFamilyDocument;
        public Family OwnerFamily;
        public Application App;
        public List<Family> Loaded = new List<Family>();
        public Document EditFamily(Family family)
        {
            HeronTables.Environment.Now += family.OpensInMs;
            App.Opened++;
            var open = App.Documents.FirstOrDefault(d => d.Title == family.Name + ".rfa");
            if (open != null) return open;
            var made = new Document { Title = family.Name + ".rfa", IsFamilyDocument = true, OwnerFamily = family, App = App };
            App.Documents.Add(made);
            App.MostOpen = Math.Max(App.MostOpen, App.Documents.Count(d => d.IsFamilyDocument));
            return made;
        }
        public void Close(bool save) { App.Documents.Remove(this); }
    }
    public class Application { public List<Document> Documents = new List<Document>(); public int Opened, MostOpen; }
    public class FamilySizeTableColumn { public string Name; }
    public class FamilySizeTable
    {
        public string Called;
        public int NumberOfRows = 3;
        public int NumberOfColumns = 2;
        public FamilySizeTableColumn GetColumnHeader(int c) { return new FamilySizeTableColumn { Name = c == 0 ? "ND" : "Length" }; }
        public string AsValueString(int r, int c) { return c == 0 ? "DN" + (r + 1) : "" + (r + 1) * 10; }
    }
    public class FamilySizeTableManager
    {
        private Family _of;
        public static FamilySizeTableManager GetFamilySizeTableManager(Document doc, ElementId id) { return new FamilySizeTableManager { _of = doc.OwnerFamily }; }
        public IEnumerable<string> GetAllSizeTableNames() { return _of.Tables.Select(t => t.Called); }
        public FamilySizeTable GetSizeTable(string name) { return _of.Tables.First(t => t.Called == name); }
        public void ExportSizeTable(string name, string path) { }
    }
    public class FilteredElementCollector
    {
        private readonly Document _doc;
        public FilteredElementCollector(Document doc) { _doc = doc; }
        public FilteredElementCollector OfClass(Type type) { return this; }
        public IList<Element> ToElements() { return _doc.Loaded.Cast<Element>().ToList(); }
    }
}
"""

HARNESS = r"""
namespace HeronTables
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronTables.Stand;

    // The fragment's clock, in the namespace it is compiled in, so it is found before the real one.
    public static class Environment { public static int Now; public static int TickCount { get { return Now; } } }

    public static class Card
    {
        public static Dictionary<string, object> Run(Document doc, Application app, string nameContains, string exportFolder,
            string tableName, string exportTo, int timeLimitSeconds)
        {
#line 1 "report-family-tables-in-project/fragment.cs"
%(card)s
#line default
            return new Dictionary<string, object> {
                { "read", familiesRead }, { "scanned", scanned }, { "summary", summary }, { "rows", rows }, { "first", findings[0] },
                { "leftOpen", leftOpen.Count }, { "notClosed", notClosed.Count }, { "refused", refused.Count },
                { "not", %(not)s }, { "words", %(words)s } };
        }
    }

    public static class Program
    {
        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    var app = new Application();
                    var doc = new Document { Title = "Example.rvt", App = app };
                    app.Documents.Add(doc);
                    foreach (var item in one.GetProperty("families").EnumerateArray())
                    {
                        var family = new Family { Name = item[0].GetString(), OpensInMs = item[1].GetInt32(), IsEditable = item[2].GetBoolean() };
                        family.Tables.Add(new FamilySizeTable { Called = "Sizes" });
                        doc.Loaded.Add(family);
                    }
                    foreach (var item in one.GetProperty("open").EnumerateArray())
                        app.Documents.Add(new Document { Title = item.GetString() + ".rfa", IsFamilyDocument = true, App = app,
                            OwnerFamily = doc.Loaded.First(f => f.Name == item.GetString()) });
                    var before = app.Documents.Count;
                    Environment.Now = one.GetProperty("clock").GetInt32();
                    var from = Environment.Now;
                    Dictionary<string, object> said;
                    try { said = Card.Run(doc, app, one.GetProperty("name").GetString(), "none", "none", "none", one.GetProperty("limit").GetInt32()); }
                    catch (InvalidOperationException refused) { said = new Dictionary<string, object> { { "threw", refused.Message } }; }
                    said["opened"] = app.Opened;
                    said["stillOpen"] = app.Documents.Count - before;
                    said["mostOpen"] = app.MostOpen;
                    said["seconds"] = unchecked((uint)(Environment.Now - from)) / 1000.0;
                    Console.WriteLine(JsonSerializer.Serialize(said));
                }
            return 0;
        }
    }
}
"""


def families(count, ms, editable=True):
    return [["Family %03d" % n, ms, editable] for n in range(1, count + 1)]


def case(held, name="none", limit=30, opened=(), clock=0):
    return {"families": held, "name": name, "limit": limit, "open": list(opened), "clock": clock}


MANY = families(100, 1200)
CASES = {
    "many, no name": case(MANY),
    "one not looked at, asked for by name": case(MANY, name="Family 090"),
    "a few, no name": case(families(5, 1200)),
    "one slow family by name": case(families(3, 35000), name="Family 002"),
    "a slow first family": case(families(3, 32000)),
    "one the modeller had open": case(MANY, opened=("Family 004",)),
    "families that cannot be edited": case(families(10, 1200, False)),
    "the PC's clock turning over": case(MANY, clock=2147483647 - 5000),
    "a longer time, where Heron waits longer": case(MANY, limit=300),
    "no time at all": case(MANY, limit=2),
    "more than an hour": case(MANY, limit=3601),
}


def run(tfm, work):
    with io.open(FRAGMENT, encoding="utf-8") as fh:
        card = fh.read()
    # Asked for only where the card has them, so an older card still builds here
    # and fails on what it answers.
    new = "var familiesNotLookedAt" in card
    text = (HARNESS.replace("%(card)s", card).replace("%(not)s", "familiesNotLookedAt" if new else "0")
            .replace("%(words)s", "notLookedAt" if new else '""'))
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


def closes_without_a_check():
    """Heron puts a check of its clock at the head of every loop and every block
    lambda, and it throws. One inside the `finally` that closes a family would
    leave the family open."""
    with io.open(FRAGMENT, encoding="utf-8") as fh:
        text = re.sub(r"(?m)//.*$", "", fh.read())
    at = text.find("finally")
    if at < 0 or text.count("finally") != 1:
        return False
    depth, end = 0, at
    for end in range(text.find("{", at), len(text)):
        depth += {"{": 1, "}": -1}.get(text[end], 0)
        if depth == 0:
            break
    body = text[at:end]
    return "familyDocument.Close(false)" in body and not re.search(
        r"\b(for|foreach|while|do)\b|=>\s*\{", body)


def main():
    print("The family size-table report stops itself in time (row 5b-2400)")
    check(closes_without_a_check(), "nothing Heron's own stop could throw in stands between a family and its close")
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-tables-")
    try:
        said = run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(said is not None, "the card's C# builds and answers every case (%s)" % tfm):
        return 1

    for label in ("many, no name", "one the modeller had open", "the PC's clock turning over"):
        got = said[label]
        check(got["seconds"] < HERON_STOPS_AT, "%s: it ends before Heron stops it - after %.0f s" % (label, got["seconds"]))
        check(got["read"] > 10 and got["not"] == 100 - got["read"] and got["summary"].count("Sizes(3 rows)") == got["read"],
              "%s: %d read and given, %d said to be left" % (label, got["read"], got["not"]))
        check(got["stillOpen"] == 0, "%s: no window is left open that was not before" % label)
        words = got["words"]
        names = words.split("Not looked at: ")[-1].split(" | ")
        check(names == ["Family %03d" % n for n in range(got["read"] + 1, 101)] and "nameContains" in words
              and "NOT looked at" in words, "%s: every one left is named, and how to go on" % label)
        check(got["first"].startswith("STOPPED EARLY, %d family(ies) NOT LOOKED AT - " % got["not"]),
              "%s: and it is the first thing said - %r" % (label, got["first"][:60]))
    check(said["many, no name"]["mostOpen"] == 1, "never more than one family is open at a time")
    check(said["one the modeller had open"]["leftOpen"] == 1, "a family the modeller had open is left open, as before")

    whole = "DN1 | 10  //  DN2 | 20  //  DN3 | 30"
    for label, seconds in (("one not looked at, asked for by name", 1.2), ("one slow family by name", 35)):
        got = said[label]
        check(got["read"] == 1 and got["not"] == 0 and got["words"] == "" and got["rows"] == whole
              and got["seconds"] == seconds and got["stillOpen"] == 0, "%s: read whole" % label)
    got = said["a few, no name"]
    check(got["first"] == "5 family(ies) read of 5 scanned; 5 table(s) found, 0 family(ies) carry none, "
          "0 refused to open, 0 left open as found" and got["not"] == 0 and got["words"] == "" and got["stillOpen"] == 0,
          "a few, no name: all read, and the answer is worded as before - %r" % got["first"])
    got = said["a slow first family"]
    check(got["read"] == 1 and got["not"] == 2 and got["stillOpen"] == 0, "a slow first family: read, and no second one begun")
    got = said["families that cannot be edited"]
    check(got["refused"] == 10 and got["not"] == 0, "families that cannot be edited are still named as before")
    got = said["a longer time, where Heron waits longer"]
    check(got["read"] == 100 and got["not"] == 0, "a longer time given: every one is read")
    for label in ("no time at all", "more than an hour"):
        got = said[label]
        check("NOTHING was read" in got.get("threw", "") and got["opened"] == 0, "%s: refused before any family is opened" % label)

    print()
    if RUNNER.FAILURES:
        print("FAILED  %d check(s)" % len(RUNNER.FAILURES))
        return 1
    print("PASS    it stops itself in time, gives what it read, and leaves no family open")
    return 0


if __name__ == "__main__":
    sys.exit(main())
