#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   7
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
What the Activity pane's Select and Zoom really select, and what the pane then
says - the add-in's own C#, run against a stand-in model.

    python tests/test_pane_show_elements.py

WHY THIS EXISTS
---------------
Row 5b-2401, issue #2314, seen in Revit 2024. Select on a change that made one
wall took the wall AND something of no category that Revit had counted beside
it, so Properties said "Multiple Categories Selected". And Zoom with no open
view showing the wall answered with the long paragraph about jobs and dialogs.

HOW
---
RevitShowElements.cs whole, with the vendor's namespaces swapped for a small
stand-in at run time (tools/check-structure.py: no test names them), and the
real HeronActivity.cs, HeronDialogNote.cs and Json.cs. A case ends as in the
add-in: the reply, then HeronDialogNote.Attach, then HeronActivity.Said - the
words on the pane.

WHAT IT CANNOT SAY
------------------
What Revit counts beside a change, whether it lets such a thing be selected,
and when it asks its question. Not a proof: NEEDS REAL REVIT. Exits 3 when .NET
is absent or cannot build here, which is NOT a pass.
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

VENDOR = "Autodesk" + ".Revit"
SOURCES = (("Heron.Revit.Addin", "RevitShowElements.cs"), ("Heron.Revit.Addin", "HeronActivity.cs"),
           ("Heron.Revit.Addin", "HeronDialogNote.cs"), ("Heron.Bridge", "Json.cs"))

STAND_INS = r"""
namespace HeronShow.Stand.DB
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    public class ElementId
    {
        private readonly long _value;
        public ElementId(long value) { _value = value; }
        public override string ToString() { return _value.ToString(System.Globalization.CultureInfo.InvariantCulture); }
    }
    public class Category { public string Name; }
    public class Element { public ElementId Id; public Category Category; }
    public class ElementType : Element { }
    public class View : Element { public bool IsTemplate; }
    public class GenericForm : Element { }
    public class CurveElement : Element { }
    public class TextElement : Element { }
    public class ModelText : Element { }
    public class Control : Element { }
    public class Document
    {
        public string Title = "Example Model";
        public bool IsFamilyDocument;
        public List<Element> All = new List<Element>();
        public Element GetElement(ElementId id) { return All.FirstOrDefault(e => e.Id.ToString() == id.ToString()); }
    }
    public class FilteredElementCollector
    {
        private IEnumerable<Element> _from;
        public FilteredElementCollector(Document doc) { _from = doc.All; }
        public FilteredElementCollector WhereElementIsNotElementType() { _from = _from.Where(e => !(e is ElementType)); return this; }
        public FilteredElementCollector WhereElementIsElementType() { _from = _from.Where(e => e is ElementType); return this; }
        public ICollection<ElementId> ToElementIds() { return _from.Select(e => e.Id).ToList(); }
    }
}
namespace HeronShow.Stand.UI
{
    using System.Collections.Generic;
    using System.Linq;
    using HeronShow.Stand.DB;

    public class Selection
    {
        public List<string> Now = new List<string> { "what was selected before" };
        public void SetElementIds(ICollection<ElementId> ids) { Now = ids.Select(i => i.ToString()).ToList(); }
    }
    public class UIDocument
    {
        public Document Document;
        public Selection Selection = new Selection();
        public int Zoomed;
        public int[] Asks = new int[0];
        // Revit asks inside the call; HeronDialogWatch answers there and then.
        public void ShowElements(ICollection<ElementId> ids)
        {
            Zoomed++;
            foreach (var answer in Asks)
                Heron.Revit.Addin.HeronDialogWatch.Armed.Add("", "task dialog",
                    "There is no open view that shows any of the highlighted elements. Continue?", answer, true);
        }
    }
    public class UIApplication { public UIDocument ActiveUIDocument; }
}
namespace Heron.Revit.Addin
{
    using System;
    internal static class HeronDialogWatch
    {
        internal static HeronDialogNote Armed;
        internal static bool Refused { get { return Armed != null && Armed.Refused; } }
    }
    internal static class HeronPicture
    {
        internal static string ForAChange(string code, string title, string path, string front) { return "Another model."; }
    }
    internal static class RevitPinnedModel
    {
        internal static string NotInFront(HeronShow.Stand.UI.UIApplication app, string request, string nothing,
                                          Func<string, string, string> behind) { return null; }
    }
}
namespace HeronShow
{
    using System;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using Heron.Revit.Addin;
    using HeronShow.Stand.DB;
    using HeronShow.Stand.UI;

    public static class Program
    {
        private static Element Made(string kind)
        {
            switch (kind)
            {
                case "type": return new ElementType();
                case "view": return new View();
                case "template": return new View { IsTemplate = true };
                case "form": return new GenericForm();
                case "line": return new CurveElement();
                case "label": return new TextElement();
                case "text": return new ModelText();
                case "control": return new Control();
                default: return new Element();
            }
        }

        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    var doc = new Document { IsFamilyDocument = one.GetProperty("family").GetBoolean() };
                    foreach (var item in one.GetProperty("model").EnumerateArray())
                    {
                        var made = Made(item[1].GetString());
                        made.Id = new ElementId(item[0].GetInt64());
                        made.Category = item[2].GetString() == "" ? null : new Category { Name = item[2].GetString() };
                        doc.All.Add(made);
                    }
                    var front = new UIDocument { Document = doc,
                        Asks = one.GetProperty("asks").EnumerateArray().Select(a => a.GetInt32()).ToArray() };
                    HeronDialogWatch.Armed = new HeronDialogNote();
                    string reply;
                    try
                    {
                        reply = RevitShowElements.Show(new UIApplication { ActiveUIDocument = front },
                            one.GetProperty("ids").GetString(), one.GetProperty("zoom").GetBoolean(),
                            "{\"document\": \"Example Model\"}");
                        reply = HeronDialogNote.Attach(reply, HeronDialogWatch.Armed, false);
                    }
                    catch (Exception failure) { reply = "{\"error\": \"THREW\", \"message\": \"" + failure.GetType().Name + "\"}"; }
                    Console.WriteLine(JsonSerializer.Serialize(new { reply = reply, pane = HeronActivity.Said(reply),
                        selected = string.Join(",", front.Selection.Now), zoomed = front.Zoomed }));
                }
            return 0;
        }
    }
}
"""

BEFORE = "what was selected before"
WALL = [101, "element", "Walls"]
BESIDE = [102, "element", ""]
CANCEL = 2


def case(ids, *model, **more):
    return {"ids": ids, "model": list(model), "zoom": more.get("zoom", False),
            "family": more.get("family", False), "asks": more.get("asks", [])}


CASES = {
    "one wall and what Revit counted beside it": case("101,102", WALL, BESIDE),
    "the same, zoomed": case("101,102", WALL, BESIDE, zoom=True),
    "a wall alone": case("101", WALL),
    "a wall, one gone, and a type": case("101,103,999", WALL, [103, "type", "Walls"]),
    "nothing but what cannot be picked": case("102", WALL, BESIDE),
    "nothing but a type": case("103", WALL, [103, "type", "Walls"]),
    "all of it gone": case("998,999", WALL),
    "a view and a view template": case("104,105", [104, "view", "Views"], [105, "template", "Views"]),
    "a family: form, line, label, text, control, and a sketch":
        case("1,2,3,4,5,6", [1, "form", ""], [2, "line", ""], [3, "label", ""], [4, "text", ""],
             [5, "control", ""], [6, "element", ""], family=True),
    "a zoom no open view can show": case("101,102", WALL, BESIDE, zoom=True, asks=[CANCEL, CANCEL]),
    "a zoom to a view alone": case("104", [104, "view", "Views"], zoom=True, asks=[CANCEL]),
    "a zoom to a view among others": case("101,104", WALL, [104, "view", "Views"], zoom=True, asks=[CANCEL]),
    "a dialog Revit would not let Heron close": case("101", WALL, zoom=True, asks=[0]),
}


def run(tfm, work):
    for part, name in SOURCES:
        with io.open(os.path.join(RUNNER.ROOT, "revit", part, name), encoding="utf-8") as fh:
            text = fh.read()
        with io.open(os.path.join(work, name), "w", encoding="utf-8") as fh:
            fh.write(text.replace("using " + VENDOR, "using HeronShow.Stand"))
    with io.open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as fh:
        fh.write(STAND_INS)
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


def main():
    print("What Select and Zoom in the Activity pane select, and what the pane says (row 5b-2401)")
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-pane-")
    try:
        said = run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(said is not None, "RevitShowElements builds and answers every case (%s)" % tfm):
        return 1

    def holds(label, selected, *words, **more):
        got = said[label]
        reply = json.loads(got["reply"])
        without = more.get("without", ())
        check(got["selected"] == selected, "%s: selected %r - found %r" % (label, selected, got["selected"]))
        check(all(w in got["pane"] for w in words) and not any(w in got["pane"] for w in without),
              "%s: the pane says so - %r" % (label, got["pane"]))
        check(reply.get("error") == more.get("error"), "%s: the reply's code is %r - found %r"
              % (label, more.get("error"), reply.get("error")))
        return reply

    print("\n1. what cannot be picked by hand is left out, and counted")
    reply = holds("one wall and what Revit counted beside it", "101", "Selected 1 element(s)", "1 cannot be picked by hand and was left out.",
                  "Nothing in the model changed.")
    check(reply.get("leftOut") == 1 and reply.get("selected") == 1, "and the reply carries both counts")
    holds("the same, zoomed", "101", "Selected and zoomed to 1", "1 cannot be picked by hand")
    check(said["the same, zoomed"]["zoomed"] == 1, "and it was zoomed to")
    holds("a wall alone", "101", 'Selected 1 element(s) in "Example Model". Nothing in the model changed.',
          without=("left out",))
    holds("a wall, one gone, and a type", "101", "1 are no longer in the model.", "1 were types",
          without=("left out",))
    holds("a view and a view template", "104", "Selected 1", "1 cannot be picked by hand")
    holds("a family: form, line, label, text, control, and a sketch", "1,2,3,4,5", "Selected 5", "1 cannot be picked by hand")

    print("\n2. nothing left: said plainly, and the selection is not touched")
    holds("nothing but what cannot be picked", BEFORE, "Nothing in this change can be selected.", "1 cannot be picked by hand",
          "Nothing was selected.", without=("deleted or undone",), error="nothing_to_show")
    holds("nothing but a type", BEFORE, "Nothing in this change can be selected.", "1 were types",
          without=("deleted or undone",), error="nothing_to_show")
    holds("all of it gone", BEFORE, "deleted or undone since. Nothing was selected.", error="nothing_to_show")

    print("\n3. a zoom that no open view can show, in one or two plain lines")
    long_words = ("This job", "dialog", "count the model", "Cancel")
    reply = holds("a zoom no open view can show", "101", "Selected 1 element(s), not zoomed",
                  "no open view seems to show it", "Open a view of its level, then press Zoom again.", "1 cannot be picked by hand",
                  "Nothing in the model changed.", without=long_words, error="not_in_open_view")
    check(len(said["a zoom no open view can show"]["pane"]) < 200, "and it is short - %d letters"
          % len(said["a zoom no open view can show"]["pane"]))
    check([d["answer"] for d in reply.get("dialogs", [])] == ["Cancel", "Cancel"]
          and "highlighted elements" in reply["dialogs"][0]["message"],
          "Revit's question is still answered Cancel, and still on the reply in Revit's words")
    holds("a zoom to a view alone", "104", "Project Browser", without=long_words + ("level",),
          error="not_in_open_view")
    holds("a zoom to a view among others", "101,104", "Open a view of their level", "Project Browser",
          without=long_words, error="not_in_open_view")

    print("\n4. what is not put in small words")
    holds("a dialog Revit would not let Heron close", "101", "still open in Revit", error="dialog_refused")

    print()
    if RUNNER.FAILURES:
        print("FAILED  %d check(s)" % len(RUNNER.FAILURES))
        return 1
    print("PASS    only what a modeller could pick is selected, and a zoom nothing shows is said plainly")
    return 0


if __name__ == "__main__":
    sys.exit(main())
