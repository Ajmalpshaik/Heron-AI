#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A view copied from another project arrives once, with what is drawn in it - the
C# of both cards that do it, run against two stand-in projects.

    python tests/test_transfer_views_once.py             # this repository
    python tests/test_transfer_views_once.py <folder>    # another copy of it

WHY THIS EXISTS
---------------
FRAGMENT-ISSUES rows 5b-2441 and 5b-2442. On Revit 2024 one drafting view with
two lines arrived as TWO views, the first empty and the lines in the second, and
the reply said "copied 1". TRANSFER_VIEWS_BETWEEN_DOCUMENTS version 3 and
INSERT_VIEWS_FROM_FILE version 2 handed Revit everything a look into the view
gives back, and that holds what Revit keeps for the view itself; copying one of
those brings the view with it. A LEGEND arrives with its contents, so handing
them over as well put each one there twice. The reply also gave the source's
name for a view that got another one here.

Row 5b-2532: what is HIDDEN in the source view stays behind, and nobody was told;
a reference section's mark was named "Views"; and a name the file has not got was
answered without the names it has.

HOW, AND WHAT IT CANNOT SAY
---------------------------
As tests/test_railing_all_or_nothing.py: the whole of each fragment.cs is
compiled against a small stand-in, whose SubTransaction really puts the model
back. The stand-in does what the Revit 2024 run SHOWED: a view arrives with its
helpers, a legend with its contents too and a drafting view empty; a helper
handed to the second copy brings a second view that takes the drawn content; and
the copy's view does not show the ownerless reference planes that came. No vendor type is named. Whether Revit has other helpers is
NEEDS REAL REVIT. Exits 3 when .NET is absent or cannot build here, which is NOT
a pass.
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

ROOT = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else RUNNER.ROOT
CARD = os.path.join(ROOT, "brain", "fragments", "%s", "impl", "any", "fragment.cs")

STAND_INS = r"""
namespace HeronViews.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public enum DetachFromCentralOption { DetachAndPreserveWorksets }
    public enum WorksetConfigurationOption { OpenAllWorksets }
    public class WorksetConfiguration { public WorksetConfiguration(WorksetConfigurationOption option) { } }
    public class OpenOptions
    {
        public DetachFromCentralOption DetachFromCentralOption;
        public bool AllowOpeningLocalByWrongUser, Audit;
        public void SetOpenWorksetsConfiguration(WorksetConfiguration worksets) { }
    }
    public class ModelPath { }
    public static class ModelPathUtils { public static ModelPath ConvertUserVisiblePathToModelPath(string path) { return new ModelPath(); } }

    public enum BuiltInCategory { OST_Views = -1, OST_Viewers = -2, OST_Viewports = -3, OST_IOSSketchGrid = -4 }
    public enum ViewType { DraftingView, Legend, Schedule, FloorPlan }

    public class ElementId
    {
        public static readonly ElementId InvalidElementId = new ElementId(-9999L);
        public readonly long Number;
        public ElementId(long value) { Number = value; }
        public ElementId(BuiltInCategory value) { Number = (long)value; }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other).Number == Number; }
        public override int GetHashCode() { return Number.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public class Category { public ElementId Id; public string Name; }

    public class Element
    {
        public ElementId Id;
        public string Name { get; set; }
        public Category Category;
        public ElementId OwnerViewId = ElementId.InvalidElementId;
        public ElementId ShownIn = ElementId.InvalidElementId;
        public bool Hidden;
        public string PointsAt;
        public bool IsHidden(View view) { return Hidden; }
        public Element Copy() { return (Element)MemberwiseClone(); }
    }
    public class View : Element
    {
        public bool IsTemplate;
        public ViewType ViewType;
        public View Template;
        public int Filters;
        public string OffCategory;
        public bool GetCategoryHidden(ElementId category) { return OffCategory != null && category == new ElementId(1000L + OffCategory.Length); }
        public ICollection<ElementId> GetFilters() { return Enumerable.Range(1, Filters).Select(n => new ElementId((long)n)).ToList(); }
    }
    public class ViewSchedule : View { public bool IsTitleblockRevisionSchedule, IsInternalKeynoteSchedule; }
    public class Viewport : Element { }
    public class CurveElement : Element { }
    public class TextElement : Element { }
    public class Dimension : Element { }
    public class FilledRegion : Element { }
    public class Group : Element { }
    public class BaseArray : Element { }
    public class ImportInstance : Element { }
    public class FamilyInstance : Element { }
    public class ReferencePlane : Element { }

    public class Application
    {
        public List<Document> Documents = new List<Document>();
        public Document OnDisk;
        public Document OpenDocumentFile(ModelPath path, OpenOptions options) { return OnDisk; }
    }
    public class Document
    {
        public string Title;
        public string PathName = "";
        public Application Application;
        public int Closed;
        public bool Close(bool save) { if (save) throw new InvalidOperationException("saved"); Closed++; return true; }
        public bool IsFamilyDocument, IsLinked;
        public long Next = 100;
        // What this project's Revit does: "view", "contents", "loses one", "no rebuild", and
        // with the view alone "part", "twice", "as a legend" (a drafting view that is not empty)
        // or "legend empty".
        public string Trouble = "";
        public Dictionary<long, Element> Model = new Dictionary<long, Element>();
        public T Add<T>(T one, string name) where T : Element
        {
            one.Id = new ElementId(Next++); one.Name = name; Model[one.Id.Number] = one; return one;
        }
        public Element GetElement(ElementId id) { Element found; return Model.TryGetValue(id.Number, out found) ? found : null; }
        public void Regenerate() { if (Trouble == "no rebuild") throw new InvalidOperationException("Revit could not rebuild"); }

        public T Draw<T>(View view, T one, string category, bool owned) where T : Element
        {
            Add(one, "");
            one.Category = category == null ? null : new Category { Name = category, Id = new ElementId(Kind(category)) };
            one.OwnerViewId = owned ? view.Id : ElementId.InvalidElementId;
            one.ShownIn = view.Id;
            return one;
        }
        private static long Kind(string category)
        {
            if (category == "Views") return (long)BuiltInCategory.OST_Viewers;
            if (category == "Viewports") return (long)BuiltInCategory.OST_Viewports;
            if (category == "Work Plane Grid") return (long)BuiltInCategory.OST_IOSSketchGrid;
            return 1000 + category.Length;
        }
        // As seen on Revit 2024: a view comes with its own helpers.
        public void Helpers(View view)
        {
            Draw(view, new Element(), null, true);
            Draw(view, new Element(), null, true);
            Draw(view, new Viewport(), "Viewports", true);
            Draw(view, new Element(), "Work Plane Grid", true);
        }
        public string FreeName(View like, string name)
        {
            Func<string, bool> used = n => Model.Values.OfType<View>().Any(v => v.Name == n && v.IsTemplate == like.IsTemplate && v.ViewType == like.ViewType);
            var free = name;
            for (var n = 2; used(free); n++) free = name + n;
            return free;
        }
        public View Bring(View view)
        {
            var copy = (View)view.Copy();
            Add(copy, FreeName(view, view.Name));
            if (view.ViewType == ViewType.DraftingView || view.ViewType == ViewType.Legend) if (!view.IsTemplate) Helpers(copy);
            return copy;
        }
        // One drawn element into a view here. AS SEEN ON REVIT 2024: a reference plane with no
        // owner comes, and the new view does not show it.
        public Element Put(Element one, View target)
        {
            var copy = one.Copy();
            Add(copy, one.Name);
            var ownerless = one.OwnerViewId == ElementId.InvalidElementId;
            copy.OwnerViewId = ownerless ? one.OwnerViewId : target.Id;
            copy.ShownIn = ownerless ? ElementId.InvalidElementId : target.Id;
            return copy;
        }
        public static bool IsHelper(Element one)
        {
            return one is Viewport || one is View || one.Category == null || one.Category.Name == "Work Plane Grid" || one.Category.Name == "Something new";
        }
        // What Revit brings WITH the view: a legend's contents, and nothing of a drafting view.
        public void BringContents(Document from, View view, View copy)
        {
            var whole = view.ViewType == ViewType.Legend ? Trouble != "legend empty" : Trouble == "as a legend" || Trouble == "part" || Trouble == "twice";
            if (!whole || view.IsTemplate) return;
            var drawn = from.Model.Values.Where(e => e.ShownIn == view.Id && !IsHelper(e)).ToList();
            foreach (var one in Trouble == "part" ? drawn.Take(1).ToList() : drawn) Put(one, copy);
            if (Trouble == "twice") foreach (var one in drawn) Put(one, copy);
        }
        public string Said()
        {
            return string.Join("\n", Model.Values.OrderBy(e => e.Id.Number).Select(e => e.Id.Number + " " + e.GetType().Name + " " + e.Name + " in " + e.ShownIn.Number));
        }
    }

    public class SubTransaction
    {
        private readonly Document _doc;
        private Dictionary<long, Element> _was;
        public static int Open;
        public SubTransaction(Document doc) { _doc = doc; }
        public void Start() { _was = new Dictionary<long, Element>(_doc.Model); Open++; }
        public void Commit() { Open--; }
        public void RollBack() { _doc.Model = _was; Open--; }
    }

    public class FilteredElementCollector : IEnumerable<Element>
    {
        private IEnumerable<Element> _from;
        public FilteredElementCollector(Document doc) { _from = doc.Model.Values.ToList(); }
        // A look into a view does not give what is hidden in it.
        public FilteredElementCollector(Document doc, ElementId view) { _from = doc.Model.Values.Where(e => (e.ShownIn == view && !e.Hidden && !Off(doc, view, e)) || e.Id == view).ToList(); }
        private static bool Off(Document doc, ElementId view, Element one)
        {
            var it = doc.GetElement(view) as View;
            return it != null && it.OffCategory != null && one.Category != null && one.Category.Name == it.OffCategory;
        }
        public FilteredElementCollector OwnedByView(ElementId view) { _from = _from.Where(e => e.OwnerViewId == view).ToList(); return this; }
        public FilteredElementCollector OfClass(Type type) { _from = _from.Where(type.IsInstanceOfType); return this; }
        public FilteredElementCollector WhereElementIsNotElementType() { return this; }
        public IEnumerator<Element> GetEnumerator() { return _from.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }

    public static class ReferenceableViewUtils
    {
        public static ElementId GetReferencedViewId(Document doc, ElementId id)
        {
            var mark = doc.GetElement(id);
            if (mark.PointsAt == null) throw new ArgumentException("not a reference view");
            return doc.Model.Values.OfType<View>().First(v => v.Name == mark.PointsAt).Id;
        }
    }
    public class Transform { public static readonly Transform Identity = new Transform(); }
    public interface IDuplicateTypeNamesHandler { }
    public class KeepsTheseTypes : IDuplicateTypeNamesHandler { public override string ToString() { return "not asked"; } }
    public class CopyPasteOptions
    {
        public IDuplicateTypeNamesHandler Handler;
        public void SetDuplicateTypeNamesHandler(IDuplicateTypeNamesHandler handler) { Handler = handler; }
    }
    public static class ElementTransformUtils
    {
        public static ICollection<ElementId> CopyElements(Document from, ICollection<ElementId> ids, Document to, Transform by, CopyPasteOptions options)
        {
            if (to.Trouble == "view") throw new InvalidOperationException("Revit will not have the view");
            var made = new List<ElementId>();
            foreach (var id in ids)
            {
                var view = (View)from.GetElement(id);
                // The template first: the first id is not always the view.
                if (view.Template != null) made.Add(to.Bring(view.Template).Id);
                var copy = to.Bring(view);
                to.BringContents(from, view, copy);
                made.Add(copy.Id);
            }
            return made;
        }

        public static ICollection<ElementId> CopyElements(View from, ICollection<ElementId> ids, View to, Transform by, CopyPasteOptions options)
        {
            var source = Projects.Of(from); var here = Projects.Of(to);
            if (here.Trouble == "contents") throw new InvalidOperationException("Revit will not have the contents");
            var asked = ids.Select(source.GetElement).ToList();
            // AS SEEN ON REVIT 2024: a helper brings its view, and what is drawn goes there.
            var target = to;
            if (asked.Any(Document.IsHelper))
                target = here.Bring(from);
            var made = new List<ElementId>();
            var lost = here.Trouble == "loses one";
            foreach (var one in asked)
            {
                if (Document.IsHelper(one)) continue;
                if (lost) { lost = false; continue; }
                made.Add(here.Put(one, target).Id);
            }
            return made;
        }
    }
    public static class Projects
    {
        public static List<Document> All = new List<Document>();
        public static Document Of(View view) { return All.First(d => d.Model.Values.Any(e => ReferenceEquals(e, view))); }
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

    public static class Card
    {
        public static object[] Run(Document doc, Application app, string sourceDocumentTitle, string viewKind, string nameContains)
        {
%(older)s
#line 1 "transfer-views-between-documents/fragment.cs"
%(card)s
#line default
            return new object[] { copied, clashed, weakened, findings, refused };
        }

        public static object[] Insert(Document doc, string filePath, string viewNames, string into, IDuplicateTypeNamesHandler duplicateTypes)
        {
#line 1 "insert-views-from-file/fragment.cs"
%(insert)s
#line default
            return new object[] { copied, clashed, new List<string>(), findings, refused, newViews.Select(v => v.Number).ToList(), elementsCopied, report };
        }
    }

    public static class Program
    {
        private static View Sheetless(Document doc, View view, string name, ViewType type) { view.ViewType = type; doc.Add(view, name); return view; }

        private static Document Source()
        {
            var doc = new Document { Title = "Office Standards" };
            var detail = Sheetless(doc, new View(), "Two Lines", ViewType.DraftingView);
            doc.Helpers(detail);
            doc.Draw(detail, new CurveElement(), "Lines", true);
            doc.Draw(detail, new CurveElement(), "Lines", true);
            doc.Helpers(Sheetless(doc, new View(), "Nothing Drawn", ViewType.DraftingView));

            var templated = Sheetless(doc, new View(), "With Template", ViewType.DraftingView);
            templated.Template = new View { Name = "Detail Template", IsTemplate = true };
            doc.Helpers(templated);
            doc.Draw(templated, new TextElement(), "Text Notes", true);

            var marked = Sheetless(doc, new View(), "Marked", ViewType.DraftingView);
            doc.Helpers(marked);
            doc.Draw(marked, new CurveElement(), "Lines", true);
            doc.Draw(marked, new Element { PointsAt = "Two Lines" }, "Views", true);
            doc.Draw(marked, new Element(), "Views", true);

            var veiled = Sheetless(doc, new View(), "One Hidden", ViewType.DraftingView);
            doc.Helpers(veiled);
            doc.Draw(veiled, new CurveElement(), "Lines", true);
            doc.Draw(veiled, new CurveElement { Hidden = true }, "Lines", true);
            var off = Sheetless(doc, new View { OffCategory = "Text Notes" }, "Text Off", ViewType.DraftingView);
            doc.Draw(off, new TextElement(), "Text Notes", true);
            doc.Draw(off, new TextElement(), "Text Notes", true);
            doc.Draw(off, new Element(), null, true);

            var strange = Sheetless(doc, new View(), "Strange", ViewType.DraftingView);
            doc.Draw(strange, new CurveElement(), "Lines", true);
            doc.Draw(strange, new Element(), "Something new", true);

            foreach (var name in new[] { "Symbols", "Text and Dimensions" })
            {
                var legend = Sheetless(doc, new View(), name, ViewType.Legend);
                doc.Helpers(legend);
                doc.Draw(legend, new ReferencePlane(), "Reference Planes", false);
                doc.Draw(legend, new ReferencePlane(), "Reference Planes", true);
                doc.Draw(legend, new CurveElement(), "Lines", true);
                doc.Draw(legend, new Dimension(), "Dimensions", true);
                doc.Draw(legend, new TextElement(), "Text Notes", true);
                doc.Draw(legend, new FilledRegion(), null, true);
                doc.Draw(legend, new FamilyInstance(), "Detail Items", true);
            }
            doc.Model.Values.OfType<FilledRegion>().ToList().ForEach(r => r.Category = new Category { Name = "Detail Items", Id = new ElementId(1012L) });
            doc.Draw(Sheetless(doc, new View(), "Planes Only", ViewType.DraftingView), new ReferencePlane(), "Reference Planes", false);
            Sheetless(doc, new ViewSchedule(), "Level Schedule", ViewType.Schedule);
            Sheetless(doc, new View { IsTemplate = true, Filters = 2 }, "Plan Template", ViewType.FloorPlan);
            return doc;
        }

        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    Func<string, string> text = key => { JsonElement held; return one.TryGetProperty(key, out held) ? held.GetString() : ""; };
                    var there = Source();
                    var here = new Document { Title = "This Job", Trouble = text("trouble"), Next = 5000 };
                    Sheetless(here, new View(), "Plan 1", ViewType.FloorPlan);
                    var target = Sheetless(here, new View(), "Target", ViewType.DraftingView);
                    here.Helpers(target);
                    here.Draw(target, new CurveElement(), "Lines", true);
                    Projects.All = new List<Document> { there, here };
                    var file = text("file") == "yes";
                    var app = new Application { Documents = file ? new List<Document> { here } : Projects.All, OnDisk = there };
                    here.Application = app;
                    SubTransaction.Open = 0;
                    Func<object[]> go = () => file ? Card.Insert(here, args[0] + ".rvt", text("name"), text("into"), new KeepsTheseTypes())
                                                   : Card.Run(here, app, "Office Standards", text("kind"), text("name"));
                    if (text("first") == "yes") go();
                    var before = here.Said(); var sourceBefore = there.Said();
                    var known = new HashSet<long>(here.Model.Keys);
                    object[] said = null; var threw = "";
                    try { said = go(); }
                    catch (Exception failure) { threw = failure.Message; }
                    var views = here.Model.Values.OfType<View>().Where(v => !known.Contains(v.Id.Number)).Select(v => new {
                        name = v.Name, template = v.IsTemplate,
                        drawn = here.Model.Values.Where(e => e.ShownIn == v.Id && e.Category != null && !(e is Viewport) && e.Category.Name != "Work Plane Grid")
                            .Select(e => e.Category.Name).OrderBy(n => n).ToArray() }).ToArray();
                    var planes = here.Model.Values.Count(e => e is ReferencePlane && !known.Contains(e.Id.Number));
                    var inTarget = here.Model.Values.Count(e => e.ShownIn == target.Id && e is CurveElement);
                    Console.WriteLine(JsonSerializer.Serialize(new { copied = said == null ? null : said[0], clashed = said == null ? null : said[1],
                        weakened = said == null ? null : said[2], findings = said == null ? null : said[3], refused = said == null ? null : said[4],
                        threw = threw, planes = planes, inTarget = inTarget, closed = there.Closed,
                        newViews = said != null && said.Length > 5 ? said[5] : null, elements = said != null && said.Length > 6 ? said[6] : null,
                        report = said != null && said.Length > 7 ? said[7] : null, views = views, same = here.Said() == before, sourceSame = there.Said() == sourceBefore, open = SubTransaction.Open }));
                }
            return 0;
        }
    }
}
"""

# As the view here SHOWS it: the plane with no owner is in the project, not in the view.
LEGEND = ["Detail Items", "Detail Items", "Dimensions", "Lines", "Reference Planes", "Text Notes"]
FILE = "Two Lines; Symbols; Text and Dimensions"


def case(kind, name="", **more):
    return dict({"kind": kind, "name": name}, **more)


CASES = {
    "lines": case("drafting", "Two Lines"),
    "empty": case("drafting", "Nothing Drawn"),
    "legends": case("legends"),
    "template": case("drafting", "With Template"),
    "marked": case("drafting", "Marked"),
    "hidden": case("drafting", "One Hidden"),
    "category off": case("drafting", "Text Off"),
    "strange": case("drafting", "Strange"),
    "again drafting": case("drafting", "Two Lines", first="yes"),
    "again schedules": case("schedules", "Level", first="yes"),
    "again templates": case("templates", "Plan", first="yes"),
    "first schedule": case(" Schedules ", "Level"),
    "plans": case("plans"),
    "blank": case(""),
    "no match": case("drafting", "Not There"),
    "view refused": case("drafting", "Two Lines", trouble="view"),
    "contents refused": case("drafting", "Two Lines", trouble="contents"),
    "one lost": case("drafting", "Two Lines", trouble="loses one"),
    "no rebuild": case("drafting", "Two Lines", trouble="no rebuild"),
    "legend empty": case("legends", "Symbols", trouble="legend empty"),
    "drafting full": case("drafting", "Two Lines", trouble="as a legend"),
    "part": case("legends", "Symbols", trouble="part"),
    "twice": case("legends", "Symbols", trouble="twice"),
    "planes only": case("drafting", "Planes Only"),
    "file": case("", FILE, file="yes"),
    "file again": case("", "Two Lines", file="yes", first="yes"),
    "file template": case("", "With Template", file="yes"),
    "file strange": case("", "Strange; Two Lines", file="yes"),
    "file part": case("", "Symbols", file="yes", trouble="part"),
    "file refused": case("", "Two Lines", file="yes", trouble="contents"),
    "file no rebuild": case("", "Two Lines", file="yes", trouble="no rebuild"),
    "file hidden": case("", "One Hidden", file="yes"),
    "file hidden into": case("", "One Hidden", file="yes", into="Target"),
    "file all hidden into": case("", "Text Off", file="yes", into="Target"),
    "file no such": case("", "No Such View", file="yes"),
    "file one of two": case("", "No Such View; Two Lines", file="yes"),
    "file comma": case("", "Two Lines, Symbols", file="yes"),
    "file into": case("", "Two Lines", file="yes", into="Target"),
    "file into refused": case("", "Two Lines", file="yes", into="Target", trouble="contents"),
}


def code(name):
    with io.open(CARD % name, encoding="utf-8") as fh:
        return fh.read()


def shared(name):
    """The lines both cards hold, or None when a card has not got them."""
    parts = re.split(r"(?m)^.*---- SAME IN BOTH CARDS.*$", code(name))
    return parts[1] if len(parts) == 3 else None


def run(cases, tfm, work):
    card, insert = code("transfer-views-between-documents"), code("insert-views-from-file")
    # A version before `findings` is run too, so that it can be seen to FAIL.
    older = "" if "var findings" in card else "var findings = new List<string>();"
    with io.open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as fh:
        fh.write(STAND_INS + HARNESS.replace("%(older)s", older).replace("%(card)s", card).replace("%(insert)s", insert))
    with io.open(os.path.join(work, "HeronDelete.csproj"), "w", encoding="utf-8") as fh:
        fh.write(RUNNER.PROJECT % tfm)
    with io.open(os.path.join(work, "cases.json"), "w", encoding="utf-8") as fh:
        json.dump(cases, fh)
    # Insert Views from File asks whether the file is there before it opens it.
    io.open(os.path.join(work, "cases.json.rvt"), "w").close()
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
    if ran.returncode != 0 or len(lines) != len(cases):
        print("\n".join("    " + line for line in lines[-25:]))
        return None
    return [json.loads(line) for line in lines]


def main():
    print("A view copied from another project arrives once (rows 5b-2441 and 5b-2442)")
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-views-")
    try:
        answers = run(list(CASES.values()), tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(answers is not None, "the card's C# builds and answers every case (%s)" % tfm):
        return 1
    said = dict(zip(CASES, answers))

    def found(label):
        return " ".join(said[label]["findings"] or [])

    def views(label):
        return [(v["name"], v["drawn"]) for v in said[label]["views"]]

    check(views("lines") == [("Two Lines", ["Lines", "Lines"])] and said["lines"]["copied"] == ["Two Lines"],
          "a drafting view arrives ONCE, with its two lines - %r" % views("lines"))
    check("2 of 2 drawn element(s) read back" in found("lines") and "1 x Viewports" in found("lines"),
          "and the reply says what was read back and what was not copied - %r" % found("lines"))
    check(views("empty") == [("Nothing Drawn", [])] and "is empty in 'Office Standards' too" in found("empty"),
          "a view with nothing drawn in it arrives once, empty, and that is said")
    check(views("legends") == [("Symbols", LEGEND), ("Text and Dimensions", LEGEND)] and said["legends"]["planes"] == 4
          and "7 of 7 drawn element(s) read back" in found("legends"),
          "two legends arrive as two, their contents ONCE, reference planes and dimensions with them - %r" % views("legends"))
    check(views("legend empty") == [("Symbols", LEGEND)] and said["legend empty"]["copied"] == ["Symbols"],
          "a legend that arrives empty is filled: what is READ decides, not the kind of view")
    check(views("drafting full") == [("Two Lines", ["Lines", "Lines"])],
          "and a drafting view that arrives with its lines is not filled twice - %r" % views("drafting full"))
    check(said["part"]["same"] and not said["part"]["copied"] and "1 drawn element(s) came for the 7" in " ".join(said["part"]["clashed"]),
          "part of the contents with the view: taken back, both counts said - %r" % said["part"]["clashed"])
    check(said["twice"]["same"] and "14 drawn element(s) came for the 7" in " ".join(said["twice"]["clashed"]),
          "the contents twice: taken back, both counts said - %r" % said["twice"]["clashed"])
    check(said["planes only"]["copied"] == ["Planes Only"] and said["planes only"]["planes"] == 1,
          "a view holding only a reference plane brings that one plane")
    check([v["name"] for v in said["template"]["views"] if not v["template"]] == ["With Template"]
          and ("With Template", ["Text Notes"]) in views("template") and "Detail Template" in found("template"),
          "a view that brings its template keeps its contents, is kept, and the template is named")
    check(views("marked") == [("Marked", ["Lines"])] and "elevation mark that points at 'Two Lines'" in found("marked")
          and "1 x section, callout or elevation mark of another view" in found("marked") and "x Views" not in found("marked"),
          "a mark that points at another view stays behind and is named by that view, never as Views - %r" % found("marked"))
    # Row 5b-2532.
    check(views("hidden") == [("One Hidden", ["Lines"])] and "1 element(s) hidden in 'One Hidden'" in found("hidden")
          and "1 of 1 drawn element(s) read back" in found("hidden"),
          "a line hidden in the source view stays behind, and that is said - %r" % found("hidden"))
    check("2 element(s) hidden in 'Text Off'" in found("category off") and "shows nothing in 'Office Standards' too" in found("category off"),
          "so are two of a category switched off there - %r" % found("category off"))
    check("Not copied, because" not in found("category off"), "only an element with no category left behind: no line about it")
    check("hidden" not in found("lines") + found("legends") + found("empty"), "with nothing hidden, nothing is said of it")
    check("1 element(s) hidden in 'One Hidden'" in found("file hidden") and "1 element(s) hidden in 'One Hidden'" in found("file hidden into"),
          "from a file, as a view and as 2D elements: the same")
    check("2 element(s) are hidden there" in (said["file all hidden into"]["refused"] or "") and said["file all hidden into"]["same"],
          "2D elements of a view that shows nothing: refused, and that they are hidden is said")
    check("The drafting views and legends of" in said["file no such"]["refused"] and "Two Lines" in said["file no such"]["refused"]
          and "Level Schedule" not in said["file no such"]["refused"] and said["file no such"]["same"],
          "a name the file has not got: the ones it has are named - %r" % said["file no such"]["refused"])
    check("The drafting views and legends of" in found("file one of two") and said["file one of two"]["copied"] == ["Two Lines (2 of 2 element(s))"],
          "one name found and one not: the found one is copied, and the names are given")
    check(said["strange"]["same"] and not said["strange"]["copied"] and "Lines" in " ".join(said["strange"]["clashed"] or [])
          and "1 more view(s)" in " ".join(said["strange"]["clashed"] or []),
          "a copy that still brings a second view is taken back, and says with what - %r" % said["strange"]["clashed"])

    for label, name, new in (("again drafting", "Two Lines", "Two Lines2"), ("again schedules", "Level Schedule", "Level Schedule2"),
                             ("again templates", "Plan Template", "Plan Template2")):
        check(said[label]["copied"] == [new] and [v["name"] for v in said[label]["views"]] == [new],
              "%s: the reply gives the name it has here - %r" % (label, said[label]["copied"]))
        check("'%s' is called '%s' here" % (name, new) in found(label) and "was here already" in found(label),
              "%s: and that one of that name was here already" % label)
    check(said["first schedule"]["copied"] == ["Level Schedule"] and not said["first schedule"]["findings"],
          "a schedule copied the first time answers as before, its kind typed with a capital")

    for label in ("plans", "blank"):
        check(all(word in said[label]["refused"] for word in ("schedules", "legends", "drafting", "templates"))
              and said[label]["same"], "%s: the four kinds are named, nothing copied - %r" % (label, said[label]["refused"]))
    check(said["no match"]["refused"] == "Nothing of kind 'drafting' matched in 'Office Standards'.",
          "a kind it knows with no view of the name is refused in the same words as before")

    check(said["view refused"]["same"] and "will not have the view" in " ".join(said["view refused"]["clashed"]),
          "a view Revit refuses is named with Revit's words")
    check(said["contents refused"]["same"] and "its contents were refused" in " ".join(said["contents refused"]["clashed"]),
          "contents Revit refuses leave no empty view (row 5b-2341)")
    check(said["one lost"]["copied"] == [] and "1 of 2 drawn elements" in " ".join(said["one lost"]["weakened"]),
          "fewer drawn elements than the source is said, and is not called copied - %r" % said["one lost"]["weakened"])
    check(said["no rebuild"]["threw"] == "Revit could not rebuild" and said["no rebuild"]["same"],
          "a model Revit cannot rebuild ends the call, with nothing left")
    def clashed(label):
        return " ".join(said[label]["clashed"] or [])

    check(shared("transfer-views-between-documents") is not None
          and shared("transfer-views-between-documents") == shared("insert-views-from-file"),
          "both cards hold the same lines for what is drawn and how it is counted")
    check(views("file") == [("Two Lines", ["Lines", "Lines"]), ("Symbols", LEGEND), ("Text and Dimensions", LEGEND)]
          and len(said["file"]["newViews"]) == 3 and said["file"]["elements"] == 16 and said["file"]["planes"] == 4,
          "from a file: three views named are three views here, contents once - %r" % said["file"]["copied"])
    check(said["file"]["closed"] == 1 and "closed without saving" in said["file"]["report"], "from a file: it is closed unsaved")
    check(said["file again"]["copied"] == ["Two Lines2 (2 of 2 element(s))"] and "was here already" in found("file again"),
          "from a file, again: the name it has here, and that one was here already - %r" % said["file again"]["copied"])
    check(("With Template", ["Text Notes"]) in views("file template") and said["file template"]["copied"] == ["With Template (1 of 1 element(s))"],
          "from a file: the view is found though its template came first")
    check([v[0] for v in views("file strange")] == ["Two Lines"] and "1 more view(s)" in clashed("file strange"),
          "from a file: a second view takes that one back, and the rest go on - %r" % said["file strange"]["clashed"])
    check(said["file part"]["same"] and "1 drawn element(s) came for the 7" in clashed("file part"),
          "from a file: part of the contents is taken back")
    check(said["file refused"]["same"] and "its contents were refused" in clashed("file refused") and said["file refused"]["newViews"] == []
          and "NOTHING WAS COPIED" in said["file refused"]["refused"],
          "from a file: contents Revit refuses leave no empty view, and none is counted")
    check(said["file no rebuild"]["threw"] == "Revit could not rebuild" and said["file no rebuild"]["same"]
          and said["file no rebuild"]["closed"] == 1, "from a file: no rebuild ends the call, the file still closed")
    check(said["file comma"]["same"] and "between two names goes" in found("file comma"),
          "from a file: a comma between the names is told that a semicolon goes there")
    check(said["file into"]["inTarget"] == 3 and not said["file into"]["views"] and said["file into"]["elements"] == 2,
          "2D elements into a view here: the two lines beside the one it had, and no new view - %r" % said["file into"]["copied"])
    check(said["file into refused"]["same"] and "its contents were refused" in clashed("file into refused"),
          "2D elements Revit refuses: nothing is left")
    check(all(one["sourceSame"] and one["open"] == 0 for one in answers),
          "the source project is never changed, and every attempt is closed")
    print()
    print("%d FAILED" % len(RUNNER.FAILURES) if RUNNER.FAILURES else "All passed.")
    return 1 if RUNNER.FAILURES else 0


if __name__ == "__main__":
    sys.exit(main())
