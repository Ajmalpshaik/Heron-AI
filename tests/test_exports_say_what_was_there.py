#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
An export that writes over a file says so first - four cards' own C#, run against a
stand-in model and a real folder.

    python tests/test_exports_say_what_was_there.py

WHY IT EXISTS - row 5b-2770, seen on Revit 2024 on 2026-12-28. EXPORT_PARAMETERS_TO_CSV
wrote over the file that was there with no word of it, and with a parameter on none of
the elements it left a file of ids alone and read NOTHING CHANGED. The image, FBX and
Navisworks exports did not say, or said it only with a flag.

HOW, AND WHAT IT CANNOT SAY
tests/support/cards_run.py. The files are real ones, in a scratch folder; the stand-in
writes them where Revit would. What Revit names them is NEEDS REAL REVIT - Group VD.

A second tree may be named, to see it fail on older code:
    python tests/test_exports_say_what_was_there.py <folder>
"""

import os
import shutil
import sys
import tempfile

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "support"))
import cards_run as RUN                                           # noqa: E402

check = RUN.check
CSV, IMAGE, FBX, NWC = ("export-parameters-to-csv", "export-view-image", "export-views-to-fbx",
                        "export-model-to-nwc")

HARNESS = r"""
namespace HeronExports.Stand
{
    using System;
    using System.Collections.Generic;
    using System.IO;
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
    public enum StorageType { None, Integer, Double, String, ElementId }
    public enum BuiltInParameter { INVALID, FAMILY_LEVEL_PARAM, SCHEDULE_LEVEL_PARAM, LEVEL_PARAM, INSTANCE_REFERENCE_LEVEL_PARAM, RBS_START_LEVEL_PARAM }
    public class Definition { public string Name; }
    public class InternalDefinition : Definition { public BuiltInParameter BuiltInParameter; }
    public class BindingMap { public bool Contains(Definition one) { return false; } }
    public class Parameter
    {
        // What a card asks to tell two parameters of one name apart (row 5b-3030).
        private static long _made; public ElementId Id = new ElementId(++_made); public bool IsShared; public Guid GUID; public Element Element;
        public Definition Definition;
        public StorageType StorageType { get { return StorageType.String; } }
        public string Held;
        public bool HasValue { get { return Held != null; } }
        public string AsValueString() { return Held; }
        public string AsString() { return Held; }
        public int AsInteger() { return 0; }
        public double AsDouble() { return 0; }
        public ElementId AsElementId() { return ElementId.InvalidElementId; }
    }
    public class Element
    {
        public Document Document;
        public ElementId Id;
        public string Name = "";
        public List<Parameter> All = new List<Parameter>();
        public ElementId LevelId { get { return ElementId.InvalidElementId; } }
        public ElementId GetTypeId() { return ElementId.InvalidElementId; }
        public IList<Parameter> GetParameters(string name) { return All.Where(p => p.Definition.Name == name).ToList(); }
        public Parameter LookupParameter(string name) { return All.FirstOrDefault(p => p.Definition.Name == name); }
        public Parameter get_Parameter(BuiltInParameter which) { return null; }
        public IList<Parameter> GetOrderedParameters() { return All; }
        public Parameter get_Parameter(Guid guid) { return null; }
        public System.Collections.IEnumerable Parameters { get { return All; } }
        public Element With(string name, string held) { All.Add(new Parameter { Element = this, Definition = new InternalDefinition { Name = name }, Held = held }); return this; }
    }
    public class Level : Element { }
    public class View : Element { public bool IsTemplate; public bool CanBePrinted = true; }
    public class View3D : View { }
    public class ViewSet : List<View> { public void Insert(View one) { Add(one); } }

    public enum ImageFileType { PNG, JPEGLossless, JPEGMedium, JPEGSmallest, TIFF, BMP, TARGA }
    public enum ImageResolution { DPI_72, DPI_150, DPI_300, DPI_600 }
    public enum ExportRange { SetOfViews }
    public enum ZoomFitType { Zoom, FitToPage }
    public enum FitDirectionType { Horizontal }
    public class ImageExportOptions
    {
        public string FilePath; public ExportRange ExportRange; public ImageFileType HLRandWFViewsFileType, ShadowViewsFileType;
        public ImageResolution ImageResolution; public ZoomFitType ZoomType; public int Zoom, PixelSize; public FitDirectionType FitDirection;
        public IList<ElementId> Views;
        public void SetViewsAndSheets(IList<ElementId> ids) { Views = ids; }
    }
    public class FBXExportOptions { }
    public enum NavisworksExportScope { Model, View }
    public class NavisworksExportOptions { public NavisworksExportScope ExportScope; public ElementId ViewId; }
    public static class OptionalFunctionalityUtils
    {
        public static bool There = true;
        public static bool IsNavisworksExporterAvailable() { return There; }
    }

    public class Document
    {
        public List<Element> Model = new List<Element>();
        // What the export does: "" writes, "nothing" says yes and writes nothing, "half" writes one and throws, "throws".
        public string Does = "";
        public BindingMap ParameterBindings = new BindingMap();
        public Element GetElement(ElementId id) { return Model.FirstOrDefault(e => e.Id == id); }

        private void Write(string path) { File.WriteAllText(path, "new " + Guid.NewGuid()); }
        private bool Exports(IEnumerable<string> paths)
        {
            if (Does == "throws") throw new InvalidOperationException("The folder is locked.");
            if (Does == "no") return false;
            if (Does == "nothing") return true;
            foreach (var path in paths)
            {
                Write(path);
                if (Does == "half") throw new InvalidOperationException("The disk is full.");
            }
            return true;
        }
        public void ExportImage(ImageExportOptions options)
        {
            Exports(options.Views.Select(id => options.FilePath + " - 3D View - " + GetElement(id).Name + ".png"));
        }
        public bool Export(string folder, string name, ViewSet views, FBXExportOptions options)
        {
            return Exports(views.Select(v => Path.Combine(folder, views.Count == 1 ? name + ".fbx" : name + "-3D View-" + v.Name + ".fbx")));
        }
        public void Export(string folder, string name, NavisworksExportOptions options)
        {
            Exports(new[] { Path.Combine(folder, name + ".nwc") });
        }
    }
}

namespace HeronExports
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronExports.Stand;

    public static class Csv
    {
        public static Dictionary<string, object> Run(Document doc, IList<Element> elements, IList<string> parameterNames, string csvPath)
        {
#line 1 "export-parameters-to-csv/fragment.cs"
%(csv)s
#line default
            return %(csv.said)s;
        }
    }

    public static class Image
    {
        public static Dictionary<string, object> Run(Document doc, IList<View> views, string folder, string filePrefix, int pixelWidth, string fileType, string dpi)
        {
#line 1 "export-view-image/fragment.cs"
%(image)s
#line default
            return %(image.said)s;
        }
    }

    public static class Fbx
    {
        public static Dictionary<string, object> Run(Document doc, IList<View> views, string folder, string fileName)
        {
#line 1 "export-views-to-fbx/fragment.cs"
%(fbx)s
#line default
            return %(fbx.said)s;
        }
    }

    public static class Nwc
    {
        public static Dictionary<string, object> Run(Document doc, string exportFolder, string fileName, ElementId scopeViewId)
        {
#line 1 "export-model-to-nwc/fragment.cs"
%(nwc)s
#line default
            return %(nwc.said)s;
        }
    }

    public static class Program
    {
        // Two walls: Mark filled, Comments blank, Width carried twice. Two 3D views and a plan.
        private static Document Made(string does)
        {
            var doc = new Document { Does = does };
            foreach (var n in new[] { 11, 12 })
                doc.Model.Add(new Element { Id = new ElementId(n) }.With("Mark", "W" + n).With("Comments", null)
                    .With("Width", "200").With("Width", "300"));
            doc.Model.Add(new View3D { Id = new ElementId(21), Name = "One" });
            doc.Model.Add(new View3D { Id = new ElementId(22), Name = "Two" });
            doc.Model.Add(new View { Id = new ElementId(23), Name = "Plan", CanBePrinted = false });
            return doc;
        }

        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    Func<string, string> text = key => { JsonElement v; return one.TryGetProperty(key, out v) ? v.GetString() : ""; };
                    var doc = Made(text("does"));
                    var folder = text("folder");
                    OptionalFunctionalityUtils.There = text("does") != "absent";
                    Func<IList<View>> views = () => one.GetProperty("views").EnumerateArray().Select(v => (View)doc.GetElement(new ElementId(v.GetInt64()))).ToList();
                    Dictionary<string, object> said;
                    try
                    {
                        switch (text("card"))
                        {
                            case "csv":
                                said = Csv.Run(doc, doc.Model.Take(2).ToList(), one.GetProperty("names").EnumerateArray().Select(v => v.GetString()).ToList(), text("path"));
                                break;
                            case "image": said = Image.Run(doc, views(), folder, "pic", 0, text("type"), "keep"); break;
                            case "fbx": said = Fbx.Run(doc, views(), folder, "site"); break;
                            default: said = Nwc.Run(doc, folder, "site.nwc", null); break;
                        }
                    }
                    catch (Exception failure) { said = new Dictionary<string, object> { { "threw", failure.ToString() } }; }
                    Console.WriteLine(JsonSerializer.Serialize(said));
                }
            return 0;
        }
    }
}
"""

def body(bench):
    folder = tempfile.mkdtemp(prefix="heron-exports-")
    try:
        judge(bench, folder)
    finally:
        shutil.rmtree(folder, ignore_errors=True)


def judge(bench, folder):
    def standing(*path):
        full = os.path.join(folder, *path)
        os.makedirs(os.path.dirname(full), exist_ok=True)
        with open(full, "w") as handle:
            handle.write("old")
        os.utime(full, (1700000000, 1700000000))
        return full

    old_csv, old_ids = standing("a", "marks.csv"), standing("a", "kept.csv")
    new_csv, new_ids = os.path.join(folder, "a", "new.csv"), os.path.join(folder, "a", "none.csv")
    blank = os.path.join(folder, "a", "blank.csv")
    standing("img", "pic - 3D View - One.png")
    standing("img", "pic - 3D View - Another.png")
    standing("fbx", "site.fbx")
    standing("fbx", "site plan.fbx")
    standing("nwc", "site.nwc")
    for name in ("img2", "fbx2", "nwc2", "img3", "fbx3", "nwc3", "img4"):
        os.makedirs(os.path.join(folder, name))

    def csv(path, *names):
        return {"card": "csv", "path": path, "names": list(names)}

    def views(card, where, ids, does="", kind="png"):
        return {"card": card, "folder": os.path.join(folder, where), "views": ids, "does": does, "type": kind}

    cases = [csv(new_csv, "Mark"), csv(old_csv, "Mark", "ZZZ"), csv(new_ids, "ZZZ"), csv(old_ids, "ZZZ", "YYY"),
             csv(blank, "Comments"), csv(os.path.join(folder, "a", "two.csv"), "Width", "ZZZ"), csv("", "Mark"),
             csv(os.path.join(folder, "a"), "Mark"),
             views("image", "img", [21, 22]), views("image", "img2", [21]), views("image", "img3", [23]),
             views("image", "img3", [21], "throws"), views("image", "img4", [21, 22], "half"),
             views("image", "img3", [21], kind="webp"),
             views("fbx", "fbx", [21]), views("fbx", "fbx2", [21, 22]), views("fbx", "fbx3", [21], "nothing"),
             views("fbx", "gone", [21], "throws"),
             views("nwc", "nwc", []), views("nwc", "nwc2", []), views("nwc", "nwc3", [], "absent"),
             views("nwc", "nwc", [], "nothing"),
             csv(os.path.join(folder, "made1", "x.csv"), "Mark"), views("image", "made2", [21]), views("nwc", "made3", [])]
    said = bench.run(HARNESS, {"csv": CSV, "image": IMAGE, "fbx": FBX, "nwc": NWC}, cases)
    if not check(said is not None, "the four cards' C# builds and answers every case (%s)" % bench.tfm):
        return
    (fresh, over, none, none_over, blanks, twice, no_path, no_write, img, img_new, img_plan, img_threw, img_half, img_type,
     fbx, fbx_two, fbx_nothing, fbx_threw, nwc, nwc_new, nwc_absent, nwc_nothing, *into_new) = said

    def first(answer):
        return (answer.get("findings") or [""])[0]

    print("\n0. A folder that is not there")
    check(all("The folder was not there, so it was made" in " ".join(a.get("findings") or []) for a in into_new)
          and all(os.listdir(os.path.join(folder, name)) for name in ("made1", "made2", "made3")),
          "a CSV, a picture and an NWC make it, as before, and say so")
    check(not any("so it was made" in " ".join(a.get("findings") or []) for a in said[:-3]), "and one that is there is not spoken of")

    print("\n1. Parameters to a CSV")
    check(fresh.get("written") == 2 and fresh.get("overwrote") is False and "REPLACED" not in " ".join(fresh["findings"])
          and bench.word(CSV, fresh) == RUN.KEPT, "a new file: written, KEPT, and no word of another")
    check(first(over).startswith("IT REPLACED the file that was there, last changed 2023-11-1") and over.get("overwrote") is True,
          "one that was there: said FIRST, with when it was last changed")
    check(os.path.getsize(old_csv) > 10 and over.get("written") == 2 and over["notCarried"] == ["ZZZ"],
          "and it is written over, as before, a column on nothing beside one that is there")
    check(bench.word(CSV, none) == RUN.REFUSED and not os.path.exists(new_ids) and "ZZZ" in (none.get("refused") or ""),
          "no column on any element: REFUSED, and no file")
    check(open(old_ids).read() == "old" and os.path.getmtime(old_ids) == 1700000000
          and "left as it is" in (none_over.get("refused") or ""), "and a file that was there is left as it is")
    check(blanks.get("written") == 0 and os.path.exists(blank) and bench.word(CSV, blanks) == RUN.KEPT,
          "a column blank on all is a file to fill in: written, and never NOTHING CHANGED")
    check(os.path.exists(os.path.join(folder, "a", "two.csv")) and len(twice.get("ambiguous") or []) == 2, "a name carried twice: a file, as before")
    check(bench.word(CSV, no_path) == RUN.REFUSED, "no path: REFUSED")
    check(bench.word(CSV, no_write) == RUN.REFUSED and "failed" in (no_write.get("refused") or ""),
          "a path that is a folder: REFUSED, with the reason")

    print("\n2. Pictures of views")
    check(first(img).startswith("REPLACED 1 file(s) that were there: 'pic - 3D View - One.png', last changed 2023-11-1")
          and "Another" not in first(img) and img["filesWritten"] == 2, "the one written over is named first; the others are not")
    check(img_new.get("overwrote") == [] and "REPLACED" not in " ".join(img_new["findings"]), "into an empty folder: no word of it")
    check(all(bench.word(IMAGE, a) == RUN.REFUSED for a in (img_plan, img_threw, img_type)),
          "a view that cannot go out, a locked folder, a type nobody has: REFUSED")
    check(img_half.get("filesWritten") == 1 and bench.word(IMAGE, img_half) == RUN.KEPT
          and "The disk is full" in " ".join(img_half["findings"]), "one written before it failed: counted, and not REFUSED")

    print("\n3. FBX and Navisworks")
    check(first(fbx).startswith("REPLACED 1 file(s) that were there: 'site.fbx', last changed 2023-11-1") and "plan" not in first(fbx),
          "an FBX written over is named first")
    check(fbx_two.get("overwrote") == [] and "site-3D View-Two.fbx" in " ".join(fbx_two.get("findings") or []), "new ones: named, none replaced")
    check("Look in the folder" in " ".join(fbx_nothing.get("findings") or []), "Revit says yes and no file is new: said")
    check(bench.word(FBX, fbx_threw) == RUN.REFUSED, "a folder that is not there: REFUSED, as before")
    check(first(nwc).startswith("IT REPLACED the file that was there, last changed 2023-11-1") and nwc["overwrote"] is True,
          "an NWC written over is said first")
    check(nwc_new["overwrote"] is False and "REPLACED" not in " ".join(nwc_new.get("findings") or []), "a new one: no word of it")
    check(nwc_absent["exporterMissing"] is True and "was there before" in nwc_nothing["problem"]
          and not nwc_nothing.get("findings"), "no exporter, or the old file still there: said as before, and nothing replaced")


if __name__ == "__main__":
    sys.exit(RUN.suite("An export that writes over a file says so first (row 5b-2770)", body))
