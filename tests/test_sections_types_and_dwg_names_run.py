#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A section along a run, the types Revit gives no category, and the names of the files sheets go to.

    python tests/test_sections_types_and_dwg_names_run.py

Seen on Revit 2024, and not a proof:

    CREATE_SECTION_VIEW    cut only ACROSS a run; a clash is looked at along it (5b-3148)
    SELECT_TYPES           Text Notes answered found 0 and said nothing (5b-3146)
    EDIT_TEXT_VALUES       nothing handed in, or words no note holds: no sentence (5b-3147)
    EXPORT_VIEWS_TO_DWG    a sheet's file was its name alone unless two clashed, and an
                           unknown setup did not name the ones there are (5b-3144)
    EXPORT_VIEWS_TO_CAD_FORMAT   the same choice of names (5b-3144)

THE CARDS ARE RUN, all of each - of EDIT_TEXT_VALUES its last block, which writes the two
sentences - against a stand-in model (tests/support/cards_run). The
DWG card writes empty files into a folder of its own under the system's temp folder.
What Revit itself answers is NEEDS REAL REVIT.

    python tests/test_sections_types_and_dwg_names_run.py <folder>

runs it on an older tree's cards, to see it fail there.

EXIT CODES: 0 as described, 1 it is not, 3 no .NET SDK here, so NOTHING was checked.
"""

import importlib.util
import os
import shutil
import sys
import tempfile

_SPEC = importlib.util.spec_from_file_location(
    "cards_run", os.path.join(os.path.dirname(os.path.abspath(__file__)), "support", "cards_run.py"))
RUN = importlib.util.module_from_spec(_SPEC)
_SPEC.loader.exec_module(RUN)
check = RUN.check
CARDS = {"cut": "create-section-view", "types": "select-types", "dwg": "export-views-to-dwg", "cad": "export-views-to-cad-format"}

HARNESS = r"""
namespace HeronViews.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;

    public enum BuiltInCategory { OST_TextNotes = -1, OST_Dimensions = -2, OST_DetailComponents = -3, OST_SpotElevations = -4, OST_SpotCoordinates = -5, OST_SpotSlopes = -6, OST_Walls = -7, OST_Rooms = -8 }
    public enum DimensionStyleType { Linear, SpotElevation, SpotCoordinate, SpotSlope }
    public enum ViewFamily { FloorPlan, Section }
    public enum ViewType { FloorPlan, CeilingPlan, DrawingSheet, Section }
    public class ElementId
    {
        public long N; public ElementId(long n) { N = n; } public ElementId(BuiltInCategory c) { N = (long)c; }
        public override string ToString() { return N.ToString(); }
        public override bool Equals(object o) { return o is ElementId && ((ElementId)o).N == N; }
        public override int GetHashCode() { return N.GetHashCode(); }
    }
    public class XYZ
    {
        public double X, Y, Z;
        public XYZ(double x, double y, double z) { X = x; Y = y; Z = z; }
        public static XYZ BasisX { get { return new XYZ(1, 0, 0); } } public static XYZ BasisY { get { return new XYZ(0, 1, 0); } } public static XYZ BasisZ { get { return new XYZ(0, 0, 1); } }
        public double DotProduct(XYZ o) { return X * o.X + Y * o.Y + Z * o.Z; }
        public XYZ CrossProduct(XYZ o) { return new XYZ(Y * o.Z - Z * o.Y, Z * o.X - X * o.Z, X * o.Y - Y * o.X); }
        public double GetLength() { return Math.Sqrt(DotProduct(this)); }
        public XYZ Normalize() { var l = GetLength(); return new XYZ(X / l, Y / l, Z / l); }
        public static XYZ operator -(XYZ a, XYZ b) { return new XYZ(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
    }
    public class Transform { public static Transform Identity { get { return new Transform(); } } public XYZ Origin, BasisX, BasisY, BasisZ; }
    public class BoundingBoxXYZ { public XYZ Min, Max; public Transform Transform; }
    public class Curve { public XYZ A, B; public bool IsBound = true; public XYZ GetEndPoint(int end) { return end == 0 ? A : B; } }
    public class Location { }
    public class LocationCurve : Location { public Curve Curve; }
    public class Category { public ElementId Id; public string Name; }
    public class Element { public ElementId Id; public string Name = ""; public Category Category; public Location Location; public BoundingBoxXYZ Box; public BoundingBoxXYZ get_BoundingBox(View view) { return Box; } }
    public class ElementType : Element { public string FamilyName = ""; }
    public class Family : Element { }
    public class FamilySymbol : ElementType { public Family Family; }
    public class TextNoteType : ElementType { }
    public class FilledRegionType : ElementType { }
    public class DimensionType : ElementType { public DimensionStyleType StyleType; }
    public class SpotDimensionType : DimensionType { }
    public class ViewFamilyType : ElementType { public ViewFamily ViewFamily; }
    public class View : Element { public int Scale = 50; public ViewType ViewType; public bool IsTemplate, CanBePrinted = true; }
    public class View3D : View { }
    public class ViewSet : List<View> { public void Insert(View one) { Add(one); } }
    public class ViewSheet : View { public string SheetNumber; }
    public class ViewSection : View
    {
        public static BoundingBoxXYZ Last;
        public static ViewSection CreateSection(Document doc, ElementId type, BoundingBoxXYZ box) { Last = box; return new ViewSection { Id = new ElementId(77), Name = "Section 1" }; }
    }
    public class DWGExportOptions { }
    public class ExportDWGSettings : Element
    {
        public DWGExportOptions GetDWGExportOptions() { return new DWGExportOptions(); }
        public static ExportDWGSettings FindByName(Document doc, string name) { return ListNames(doc).Contains(name) ? new ExportDWGSettings() : null; }
        public static IList<string> ListNames(Document doc) { return new List<string> { "Office", "Office - no hatch" }; }
    }
    public enum ExportUnit { Default, Millimeter, Centimeter, Meter, Inch, Foot }
    public class SATExportOptions { }
    public class DWFExportOptions { public bool MergedViews; }
    public class DWFXExportOptions { public bool MergedViews; }
    public class STLExportOptions { public ElementId ViewId; public ExportUnit TargetUnit; }
    public class OBJExportOptions { public ElementId ViewId; public ExportUnit TargetUnit; }
    public class DGNExportOptions
    {
        public bool MergedViews;
        public static IList<string> GetPredefinedSetupNames(Document doc) { return new List<string>(); }
        public static DGNExportOptions GetPredefinedOptions(Document doc, string name) { return null; }
    }
    public class Application { public string VersionNumber = "2024"; }
    public class Document
    {
        public List<Element> All = new List<Element>();
        public Application Application = new Application();
        private static bool Write(string folder, string file) { File.WriteAllText(Path.Combine(folder, file), ""); return true; }
        public bool Export(string folder, string name, ICollection<ElementId> views, DGNExportOptions options) { return Write(folder, name + ".dgn"); }
        public bool Export(string folder, string name, ICollection<ElementId> views, SATExportOptions options) { return Write(folder, name + ".sat"); }
        public bool Export(string folder, string name, ViewSet views, DWFExportOptions options) { return Write(folder, name + ".dwf"); }
        public bool Export(string folder, string name, ViewSet views, DWFXExportOptions options) { return Write(folder, name + ".dwfx"); }
        public bool Export(string folder, string name, STLExportOptions options) { return Write(folder, name + ".stl"); }
        public bool Export(string folder, string name, OBJExportOptions options) { return Write(folder, name + ".obj"); }
        public bool Export(string folder, string name, ICollection<ElementId> views, DWGExportOptions options) { File.WriteAllText(Path.Combine(folder, name + ".dwg"), ""); return true; }
    }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private IEnumerable<Element> _all;
        public FilteredElementCollector(Document doc) { _all = doc.All; }
        public FilteredElementCollector WhereElementIsElementType() { _all = _all.Where(e => e is ElementType); return this; }
        public FilteredElementCollector OfClass(Type one) { _all = _all.Where(e => one.IsInstanceOfType(e)); return this; }
        public IEnumerator<Element> GetEnumerator() { return _all.ToList().GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
}

namespace HeronViews
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronViews.Stand;

    public static class Cut
    {
        public static object Run(Document doc, IList<Element> elements, double marginMm, string look)
        {
#line 1 "create-section-view/fragment.cs"
%(cut)s
#line default
            var all = %(cut.said)s;
            var cut = ViewSection.Last;
            Func<XYZ, int[]> axis = v => new[] { (int)Math.Round(v.X), (int)Math.Round(v.Y), (int)Math.Round(v.Z) };
            all["right"] = cut == null ? null : axis(cut.Transform.BasisX);
            all["up"] = cut == null ? null : axis(cut.Transform.BasisY);
            all["wide"] = cut == null ? 0 : (int)Math.Round((cut.Max.X - cut.Min.X) * 304.8);
            return all;
        }
    }
    public static class Types
    {
        public static object Run(Document doc, IList<Category> categories, string familyNameContains, string typeNameContains)
        {
#line 1 "select-types/fragment.cs"
%(types)s
#line default
            return %(types.said)s;
        }
    }
    public static class Dwg
    {
        public static object Run(Document doc, IList<View> views, string folder, string setupName, string fileNaming)
        {
#line 1 "export-views-to-dwg/fragment.cs"
%(dwg)s
#line default
            var all = %(dwg.said)s;
            all["files"] = Directory.GetFiles(folder).Select(f => Path.GetFileName(f)).OrderBy(f => f, StringComparer.Ordinal).ToList();
            return all;
        }
    }

    public static class Cad
    {
        public static object Run(Document doc, IList<View> views, string format, string folder, string fileName, string setupName, string units, bool overwrite, string fileNaming)
        {
#line 1 "export-views-to-cad-format/fragment.cs"
%(cad)s
#line default
            var all = %(cad.said)s;
            all["files"] = Directory.GetFiles(folder).Select(f => Path.GetFileName(f)).OrderBy(f => f, StringComparer.Ordinal).ToList();
            return all;
        }
    }

    public static class Words
    {
        public static object Run(int handed, int held, string how, string text, string replacement)
        {
            var field = "Text"; string refused = null, familyRename = null; var editingFamily = false;
            var changed = new List<int>(); var unverified = new List<int>(); var untouched = new List<int>(); var findings = new List<string>();
            for (var i = 0; i < handed - held; i++) untouched.Add(i);
            for (var i = 0; i < held; i++) changed.Add(i);
#line 1 "edit-text-values/fragment.cs, its last block"
//%last:edit-text-values%
#line default
            return new { refused, findings };
        }
    }

    public static class Program
    {
        const double F = 304.8;
        private static object CutOne(string kind, string look)
        {
            var doc = new Document();
            doc.All.Add(new ViewFamilyType { Id = new ElementId(5), Name = "Building Section", ViewFamily = ViewFamily.Section });
            ViewSection.Last = null;
            // 6000 long, 400 wide, 300 deep: east, or up.
            var up = kind == "riser";
            var duct = new Element { Id = new ElementId(11), Category = new Category { Name = "Ducts" },
                Location = new LocationCurve { Curve = new Curve { A = new XYZ(0, 0, 0), B = up ? new XYZ(0, 0, 6000 / F) : new XYZ(6000 / F, 0, 0) } },
                Box = new BoundingBoxXYZ { Min = up ? new XYZ(-200 / F, -150 / F, 0) : new XYZ(0, -200 / F, -150 / F), Max = up ? new XYZ(200 / F, 150 / F, 6000 / F) : new XYZ(6000 / F, 200 / F, 150 / F) } };
            return Cut.Run(doc, new List<Element> { duct }, 0, look);
        }
        private static object TypesOne(string kind, string name)
        {
            var doc = new Document();
            doc.All.Add(new TextNoteType { Id = new ElementId(1), FamilyName = "Text", Name = "2.5 mm" });
            doc.All.Add(new DimensionType { Id = new ElementId(2), FamilyName = "Linear Dimension Style", Name = "Linear" });
            doc.All.Add(new SpotDimensionType { Id = new ElementId(3), FamilyName = "Spot Elevations", Name = "Target", StyleType = DimensionStyleType.SpotElevation });
            doc.All.Add(new FilledRegionType { Id = new ElementId(4), FamilyName = "Filled region", Name = "Solid" });
            doc.All.Add(new ElementType { Id = new ElementId(5), FamilyName = "Basic Wall", Name = "Generic", Category = new Category { Id = new ElementId(BuiltInCategory.OST_Walls) } });
            doc.All.Add(new ElementType { Id = new ElementId(6), FamilyName = "Something inside Revit", Name = "x" });
            var asked = (BuiltInCategory)Enum.Parse(typeof(BuiltInCategory), "OST_" + kind);
            return Types.Run(doc, new List<Category> { new Category { Id = new ElementId(asked) } }, "", name);
        }
        // "own", "clash", "plan", "no setup" - and how the files are named after a colon.
        private static object DwgOne(string what, string asked, string folder)
        {
            var kind = asked.Split(':')[0]; var naming = asked.Contains(":") ? asked.Split(':')[1] : "";
            var views = new List<View> { new ViewSheet { Id = new ElementId(1), Name = "Plans", SheetNumber = "A101", ViewType = ViewType.DrawingSheet },
                new View { Id = new ElementId(2), Name = "Level 1", ViewType = ViewType.FloorPlan } };
            if (kind == "clash")
            {
                views.Add(new ViewSheet { Id = new ElementId(3), Name = "Plans", SheetNumber = "A102", ViewType = ViewType.DrawingSheet });
                views.Add(new View { Id = new ElementId(4), Name = "Level 1", ViewType = ViewType.CeilingPlan });
            }
            if (kind == "plan") views.RemoveAt(0);
            folder = Path.Combine(folder, what + asked.Replace(" ", "").Replace(":", "_"));
            Directory.CreateDirectory(folder);
            if (what != "dwg") return Cad.Run(new Document(), views, what == "dwf" ? "dwf" : "dgn", folder, what == "dgn" ? "" : "Tender", "default", "", false, naming);
            return Dwg.Run(new Document(), views, folder, kind == "no setup" ? "Ofice" : "Office", naming);
        }

        public static int Main(string[] args)
        {
            foreach (var one in JsonDocument.Parse(File.ReadAllText(args[0])).RootElement.EnumerateArray())
            {
                var what = one[0].GetString(); var a = one[1].GetString(); var b = one[2].GetString();
                Console.WriteLine(JsonSerializer.Serialize(what == "cut" ? CutOne(a, b) : what == "types" ? TypesOne(a, b)
                    : what == "words" ? Words.Run(int.Parse(a), int.Parse(b), "replace", "10 bar", "12 bar") : DwgOne(what, a, b)));
            }
            return 0;
        }
    }
}
"""


NAMED = ["own:number - name", "own:name - number", "own:name", "own:number", "own:Number-Name", "own:date", "plan:number", "clash:name"]
LAST = "// VERSION 15 (row 5b-3147)"


def body(bench):
    with open(bench.path("edit-text-values", "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
        block = handle.read().partition(LAST)[2]
    harness = HARNESS.replace("//%last:edit-text-values%", (LAST + block).replace("%", "%%") if block else "")
    folder = tempfile.mkdtemp(prefix="heron-dwg-")
    try:
        said = bench.run(harness, CARDS, [
            ["cut", "run", "across"], ["cut", "run", "along"], ["cut", "riser", "along"], ["cut", "run", "sideways"],
            ["types", "TextNotes", ""], ["types", "Dimensions", ""], ["types", "SpotElevations", ""], ["types", "DetailComponents", ""],
            ["types", "Walls", ""], ["types", "Rooms", ""], ["types", "TextNotes", "9 mm"],
            ["words", "0", "0"], ["words", "1", "0"], ["words", "3", "1"],
            ["dwg", "own", folder], ["dwg", "clash", folder], ["dwg", "no setup", folder]]
            + [["dwg", asked, folder] for asked in NAMED] + [["dgn", asked, folder] for asked in NAMED]
            + [["dgn", "own", folder], ["dgn after", "own:number", folder], ["dwf", "own:name", folder]])
    finally:
        shutil.rmtree(folder, ignore_errors=True)
    if not check(said is not None, "the cards' C# builds and answers every case (%s)" % bench.tfm):
        return
    across, along, riser, sideways, text, dims, spots, regions, walls, rooms, no_name, \
        no_one, no_words, some, own, clash, no_setup = said[:17]
    dwg, dgn = dict(zip(NAMED, said[17:])), dict(zip(NAMED, said[17 + len(NAMED):]))
    dgn_own, dgn_after, dwf = said[17 + 2 * len(NAMED):]

    def told(answer):
        return " ".join(answer.get("findings") or [])

    print("\n1. CREATE_SECTION_VIEW (row 5b-3148)")
    check(across["wide"] == 400 and "cuts ACROSS the run of Ducts 11" in told(across), "across: the duct's width on the paper, as before", across)
    check(along["wide"] == 6000 and along["right"] == [1, 0, 0] and along["up"] == [0, 0, 1] and "cuts ALONG the run of Ducts 11" in told(along),
          "along: its length across the paper, its start on the left, up is up", along)
    check(riser["up"] == [0, 0, 1] and "up the paper" in told(riser), "along a riser: its length up the paper", riser)
    check(bench.word(CARDS["cut"], sideways) == RUN.REFUSED and "across" in (sideways["refused"] or "") and sideways["right"] is None,
          "another word: REFUSED, and no view made", sideways)

    print("\n2. SELECT_TYPES (row 5b-3146)")
    check(text["matchedNames"] == ["Text : 2.5 mm"] and "text types no category of their own" in told(text), "Text Notes: the text types, and how they were taken", text)
    check(dims["matchedNames"] == ["Linear Dimension Style : Linear"], "Dimensions: the dimension styles, no spot among them", dims)
    check(spots["matchedNames"] == ["Spot Elevations : Target"], "Spot Elevations: the spot's own", spots)
    check(regions["matchedNames"] == ["Filled region : Solid"], "Detail Items: the filled region types too", regions)
    check(walls["matchedNames"] == ["Basic Wall : Generic"] and told(walls) == "", "Walls: as before, and nothing to say", walls)
    check(rooms["found"] == 0 and "No type fits, out of 6 type(s) read" in told(rooms), "Rooms: none, and said", rooms)
    check(no_name["found"] == 0 and "type name holding \"9 mm\"" in told(no_name), "a name none has: none, and which name", no_name)

    print("\n3. EDIT_TEXT_VALUES (row 5b-3147)")
    check("No element was handed in" in (no_one["refused"] or ""), "nothing handed in: refused, and what to do", no_one)
    check("none of the 1 element(s) whose Text was read holds '10 bar'" in told(no_words) and no_words["refused"] is None,
          "words no note holds: said", no_words)
    check(told(some) == "", "one of three changed: nothing to add", some)

    print("\n4. EXPORT_VIEWS_TO_DWG (row 5b-3144)")
    check(own["files"] == ["A101 - Plans.dwg", "Level 1.dwg"] and "\"number - name\", as \"A101 - Plans.dwg\": nobody chose" in told(own),
          "left out: a sheet's file is number - name, said with one of them; a view's its name", own)
    check(clash["files"] == ["A101 - Plans.dwg", "A102 - Plans.dwg", "Level 1 - CeilingPlan.dwg", "Level 1 - FloorPlan.dwg"], "names that clash, as before", clash)
    check(no_setup["files"] == [] and "\"Office\", \"Office - no hatch\"" in (no_setup["refused"] or ""), "a setup that is not there: the ones that are", no_setup)

    print("\n5. How the files of sheets are named (row 5b-3144)")
    for card, got, end in (("dwg", dwg, ".dwg"), ("cad", dgn, ".dgn")):
        for naming, stem in (("number - name", "A101 - Plans"), ("name - number", "Plans - A101"), ("name", "Plans"), ("number", "A101")):
            one = got["own:" + naming]
            check(one["files"] == sorted([stem + end, "Level 1" + end])
                  and "is named \"%s\", as \"%s\"." % (naming, stem + end) in told(one), "%s, %s: %s, and said" % (end, naming, stem), one)
        check(got["own:Number-Name"]["files"] == sorted(["A101 - Plans" + end, "Level 1" + end]), "%s: typed without its spaces" % end, got["own:Number-Name"])
        unknown = got["own:date"]
        check(unknown["files"] == [] and bench.word(CARDS[card], unknown) == RUN.REFUSED
              and all("\"%s\"" % word in unknown["refused"] for word in ("number - name", "name - number", "name", "number")),
              "%s, a word it does not know: REFUSED with the four, no file" % end, unknown)
        check("no sheet was exported" in told(got["plan:number"]) and got["plan:number"]["files"] == ["Level 1" + end],
              "%s, no sheet: a view keeps its name, and said" % end, got["plan:number"])
    same = dwg["clash:name"]
    check(same["files"] == clash["files"] and "called \"Plans\"" in told(same) and "is named" not in told(same) and "no sheet" not in told(same), "two sheets of one name, DWG: the number in front, as before, and said", same)
    same = dgn["clash:name"]
    check("Plans.dgn" in same["files"] and "Plans (2).dgn" in same["files"] and "file of sheet A102 is \"Plans (2)\"" in told(same),
          "two sheets of one name, DGN: numbered, as before, and which is which", same)
    check(dgn_own["files"] == ["A101 - Plans.dgn", "Level 1.dgn"] and "nobody chose" in told(dgn_own), "DGN, left out: number - name, as before, and said", dgn_own)
    check(dgn_after["files"] == ["Tender - A101.dgn", "Tender - Level 1.dgn"] and "after \"Tender\"" in told(dgn_after), "DGN with a name in front", dgn_after)
    check(dwf["files"] == ["Tender.dwf"] and "does not apply" in told(dwf), "one DWF for them all: its own name, and fileNaming does not apply", dwf)


if __name__ == "__main__":
    sys.exit(RUN.suite("Sections, types and the names of files (rows 5b-3144, 5b-3146 to 5b-3148)", body))
