#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A line style is found by the name the modeller sees.

    python tests/test_line_style_names.py             # this repository
    python tests/test_line_style_names.py <folder>    # another copy of it

WHY THIS EXISTS
---------------
Row 5b-2993. Revit's API calls the line styles it ships "<Thin Lines>" and
"<Medium Lines>", and Revit shows them without the < > in many of its own lists.
REMAP_LINE_STYLES refused "Thin Lines", and printed "<Lines>" four times doing it.

HOW, AND WHAT IT CANNOT SAY
---------------------------
REMAP_LINE_STYLES and CREATE_LINE_STYLE are compiled whole against a small stand-in
and run, and TRANSFER_LINE_STYLES_BETWEEN_DOCUMENTS with them. The three family cards,
SET_OBJECT_STYLE, SET_GRAPHIC_DISPLAY_OPTIONS and APPLY_VISUAL_PRESET are long, so the
lines of each that look the name up are lifted out of its own file and run. What Revit itself does is NEEDS-CHECKING Groups
VU and VY. Exits 3 when .NET is absent or cannot build here, which is NOT a pass.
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

ROOT = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else RUNNER.ROOT

PROGRAM = r"""
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public enum BuiltInCategory { OST_Lines, OST_SketchLines, OST_CLines }
public enum GraphicsStyleType { Projection, Cut }
public enum CategoryType { Model, Annotation, Internal }
public class CopyPasteOptions { } public class Transform { public static Transform Identity = new Transform(); }
public static class ElementTransformUtils { public static ICollection<ElementId> CopyElements(Document from, ICollection<ElementId> ids, Document to, Transform t, CopyPasteOptions o) { return new List<ElementId>(); } }
public class Application { public List<Document> Documents = new List<Document>(); }
public class ElementId
{
    public static readonly ElementId InvalidElementId = new ElementId(-1);
    public readonly long V;
    public ElementId(long v) { V = v; }
    public override bool Equals(object o) { return o is ElementId && ((ElementId)o).V == V; }
    public override int GetHashCode() { return V.GetHashCode(); }
    public override string ToString() { return V.ToString(); }
    public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
    public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
}
public class Element { public ElementId Id; public string Name { get; set; } public Category Category; public ElementId OwnerViewId = new ElementId(7); }
public class GraphicsStyle : Element { public Category GraphicsStyleCategory; }
public class CurveElement : Element { public Element LineStyle; }
public class ModelCurve : CurveElement { }
public class FilledRegion : Element
{
    public static ICollection<ElementId> GetValidLineStyleIdsForFilledRegion(Document doc) { return new List<ElementId>(); }
    public void SetLineStyleId(ElementId id) { }
}
public class Color
{
    public byte Red, Green, Blue; public bool IsValid { get { return true; } }
    public Color(byte r, byte g, byte b) { Red = r; Green = g; Blue = b; }
}
public class LinePatternElement : Element
{
    public static ElementId GetSolidPatternId() { return new ElementId(-3000010); }
    public static LinePatternElement GetLinePatternElementByName(Document doc, string name) { return null; }
}
// Not generic, as Revit's own map is not.
public class CategoryNameMap : IEnumerable { public List<Category> All = new List<Category>(); public IEnumerator GetEnumerator() { return All.GetEnumerator(); } }
public class Category
{
    public string Name; public ElementId Id; public Category Parent; public bool CanAddSubcategory = true; public CategoryType CategoryType;
    public CategoryNameMap SubCategories = new CategoryNameMap();
    public GraphicsStyle Style; public Color LineColor = new Color(0, 0, 0); int? weight = 1; ElementId pattern = LinePatternElement.GetSolidPatternId();
    public GraphicsStyle GetGraphicsStyle(GraphicsStyleType t) { return Style; }
    public void SetLineWeight(int w, GraphicsStyleType t) { weight = w; }
    public int? GetLineWeight(GraphicsStyleType t) { return weight; }
    public void SetLinePatternId(ElementId id, GraphicsStyleType t) { pattern = id; }
    public ElementId GetLinePatternId(GraphicsStyleType t) { return pattern; }
    public static Category GetCategory(Document doc, BuiltInCategory b) { return b == BuiltInCategory.OST_Lines ? doc.Lines : null; }
}
public class Categories : IEnumerable
{
    public Document Doc;
    public IEnumerator GetEnumerator() { return new List<Category> { Doc.Lines, Doc.Ducts }.GetEnumerator(); }
    public Category get_Item(BuiltInCategory b) { return b == BuiltInCategory.OST_Lines ? Doc.Lines : null; }
    public Category NewSubcategory(Category parent, string name) { return Doc.Style(name, true); }
}
public class Settings { public Categories Categories; }
public class Family { public Category FamilyCategory; }
public class Document
{
    long next = 100;
    public List<Element> All = new List<Element>();
    public Category Lines = new Category { Name = "Lines", Id = new ElementId(1) };
    public Category Ducts = new Category { Name = "Ducts", Id = new ElementId(2) };
    public bool IsLinked = false; public Settings Settings; public string Title = "Sample"; public bool IsFamilyDocument = false; public Family OwnerFamily = null;
    public Document() { Settings = new Settings { Categories = new Categories { Doc = this } }; }
    public void Regenerate() { }
    public Element GetElement(ElementId id) { return All.FirstOrDefault(e => e.Id == id); }
    // `listed`: Revit's own list of the Lines category holds it. A second style object of the name is not in it.
    public Category Style(string name, bool listed)
    {
        var c = new Category { Name = name, Id = new ElementId(next++), Parent = Lines };
        // Seen on Revit 2024: the style object of "<Stair/Ramp Sketch: Riser>" calls itself "Riser>".
        c.Style = new GraphicsStyle { Name = name.Contains(": ") ? name.Substring(name.IndexOf(": ") + 2) : name, Id = new ElementId(next++), GraphicsStyleCategory = c };
        All.Add(c.Style);
        if (listed) Lines.SubCategories.All.Add(c);
        return c;
    }
    public CurveElement Line(GraphicsStyle on) { var l = new CurveElement { Id = new ElementId(next++), LineStyle = on, Name = "line" }; All.Add(l); return l; }
}
public class FilteredElementCollector : IEnumerable<Element>
{
    readonly List<Element> _all;
    public FilteredElementCollector(Document doc) { _all = doc.All.ToList(); }
    public IEnumerable<Element> OfClass(Type t) { return _all.Where(e => t.IsInstanceOfType(e)).ToList(); }
    public IEnumerator<Element> GetEnumerator() { return _all.GetEnumerator(); }
    IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
}

public static class Program
{
    static string Q(string s) { return s == null ? "null" : "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n") + "\""; }
    static string L(IEnumerable<string> all) { return "[" + string.Join(",", all.Select(Q)) + "]"; }

    static string Remap(Document doc, string fromStyleName, string toStyleName)
    {
        var includeSketchLines = true; var filledRegionMode = "skip";
//%remap%
        return "{\"moved\":" + moved + ",\"refused\":" + L(refused) + ",\"on\":"
            + L(doc.All.OfType<CurveElement>().Select(l => l.LineStyle.Name + (doc.Lines.SubCategories.All.Any(c => c.Style == l.LineStyle) ? "" : " (unlisted)"))) + "}";
    }

    static string Create(Document doc, string styleName, bool updateExisting)
    {
        var colour = "255,0,0"; var weight = 3; var patternName = ""; var familyCategory = false; var parentCategory = "none";
//%create%
        return "{\"madeNew\":" + (madeNew ? "true" : "false") + ",\"refused\":" + Q(refused) + ",\"style\":" + Q(style == null ? null : style.Name)
            + ",\"names\":" + L(doc.Lines.SubCategories.All.Select(c => c.Name)) + "}";
    }

    static string Transfer(Document doc, string nameContains)
    {
        // The other project has a Thin Lines of its own, and one more style.
        var app = new Application(); var sourceDocumentTitle = "Other";
        var other = new Document { Title = "Other" }; other.Style("Thin Lines", true); other.Style("Office Heavy", true);
        app.Documents.Add(doc); app.Documents.Add(other);
//%transfer%
        return "{\"refused\":" + Q(refused) + ",\"created\":" + L(created) + ",\"clashed\":" + L(clashed) + ",\"names\":" + L(doc.Lines.SubCategories.All.Select(c => c.Name)) + "}";
    }
    static string Row(Document doc, string category)
    {
        foreach (var sub in new[] { "<Hidden>", "Insulation", "<Centre>", "Centre" }) doc.Ducts.SubCategories.All.Add(new Category { Name = sub, Id = new ElementId(50) });
        string refused = null;
//%row%
        return "{\"refused\":" + Q(refused) + ",\"row\":" + Q(refused == null ? label : null) + "}";
    }
    static string Silhouettes(Document doc, string silhouettes)
    {
        string refused = null; bool? wantSilhouettes = null; ElementId wantSilhouetteStyle = null; string silhouetteStyleName = null;
//%squash%
        {
//%silhouettes%
        }
        return "{\"refused\":" + Q(refused) + ",\"style\":" + Q(wantSilhouettes == true && wantSilhouetteStyle != null ? silhouetteStyleName : null) + "}";
    }
    static string Wide(Document doc, bool preset)
    {
        var lineStyles = doc.Lines; GraphicsStyle wideLines = null;
//%squash%
        if (preset)
//%wide preset%
        if (!preset)
//%wide options%
        return "{\"style\":" + Q(wideLines == null ? null : wideLines.GraphicsStyleCategory.Name) + "}";
    }

    static string Found(Category wanted, List<string> problems) { return "{\"wanted\":" + Q(wanted == null ? null : wanted.Name) + ",\"problems\":" + L(problems) + "}"; }
    static string Symbolic(Category parent, string wantedName) { Category wanted = null; var problems = new List<string>();
//%symbolic%
        return Found(wanted, problems); }
    static string Form(Category parent, string wantedName) { Category wanted = null; var problems = new List<string>();
//%form%
        return Found(wanted, problems); }
    static string DetailInFamily(Category category, string wantedName) { Category wanted = null; var problems = new List<string>();
//%called%
//%detail family%
        return Found(wanted, problems); }
    static string DetailInProject(Category lines, string wantedName) { Category wanted = null; var problems = new List<string>();
//%called%
//%detail project%
        return Found(wanted, problems); }

    // The shipped styles as Revit's API names them, "<Lines>" under four style objects.
    static Document Model(params string[] more)
    {
        var doc = new Document();
        foreach (var name in new[] { "<Lines>", "<Thin Lines>", "<Medium Lines>", "<Area Boundary>", "Office Fine" }.Concat(more)) doc.Style(name, !name.Contains(": "));
        for (var i = 0; i < 3; i++) doc.Style("<Lines>", false);
        foreach (var style in doc.All.OfType<GraphicsStyle>().ToList()) if (style.Name == "<Lines>" || style.Name == "<Thin Lines>" || style.Name == "Riser>") doc.Line(style);
        return doc;
    }

    public static void Main(string[] args)
    {
        foreach (var asked in System.IO.File.ReadAllLines(args[0]))
        {
            var p = asked.Split('|');
            var doc = Model(p[3].Length == 0 ? new string[0] : p[3].Split(','));
            Console.WriteLine(p[0] == "remap" ? Remap(doc, p[1], p[2]) : p[0] == "create" ? Create(doc, p[1], p[2] == "update")
                : p[0] == "transfer" ? Transfer(doc, p[1]) : p[0] == "row" ? Row(doc, p[1]) : p[0] == "silhouettes" ? Silhouettes(doc, p[1])
                : p[0] == "wide" ? Wide(doc, p[1] == "preset")
                : p[0] == "symbolic" ? Symbolic(doc.Lines, p[1]) : p[0] == "form" ? Form(doc.Lines, p[1])
                : p[0] == "detail family" ? DetailInFamily(doc.Lines, p[1]) : DetailInProject(doc.Lines, p[1]));
        }
    }
}
"""


def code_of(card):
    with io.open(os.path.join(ROOT, "brain", "fragments", card, "impl", "any", "fragment.cs"), encoding="utf-8") as fh:
        return fh.read()


def lifted(text, starts, end):
    """The statements that look the name up: from the first of `starts` the file has to `end`."""
    at = [text.index(s) for s in starts if s in text]
    if not at:
        raise AssertionError("the card no longer has %r" % (starts,))
    return text[min(at):text.index(end, min(at)) + len(end)]


def program():
    made = 'cannot be made in it.");'
    detail = code_of("draw-family-detail-lines")
    helper = ""
    if "Func<string, string> bare" in detail:
        helper = lifted(detail, ["Func<string, string> bare"], ".ToList();\n};")
    parts = {
        "remap": code_of("remap-line-styles"),
        "create": code_of("create-line-style"),
        "symbolic": lifted(code_of("draw-family-symbolic-lines"),
                           ["Func<string, string> bare", "foreach (Category sub in parent.SubCategories)"], made),
        "form": lifted(code_of("set-family-form-subcategory"),
                       ["Func<string, string> bare", "foreach (Category sub in parent.SubCategories)"], made),
        "called": helper,
        "detail family": lifted(detail, ["var fits = called(category);", "foreach (Category sub in category.SubCategories)"],
                                'cannot be made in it - name \\"none\\".");'),
        "detail project": lifted(detail, ["var fits = lines == null", "if (lines != null)\n                foreach (Category sub"],
                                 '.Take(15))) + ".");'),
    }
    options, preset, styles = code_of("set-graphic-display-options"), code_of("apply-visual-preset"), code_of("set-object-style")
    wide = ["foreach (Category sub in lineStyles.SubCategories)"]
    parts.update({
        "transfer": code_of("transfer-line-styles-between-documents"),
        "squash": lifted(options, ["Func<string, string> squash = text =>"], "Func<string, bool> isKeep").rsplit("Func<string, bool> isKeep", 1)[0],
        "silhouettes": lifted(options, ["var key = squash(silhouettes);"], '.OrderBy(n => n)) + ". NOTHING WAS CHANGED.";'),
        "wide options": lifted(options, wide, "sub.GetGraphicsStyle(GraphicsStyleType.Projection);"),
        "wide preset": lifted(preset, wide, "sub.GetGraphicsStyle(GraphicsStyleType.Projection);"),
        "row": lifted(styles, ["Func<string, string> plain = text =>"], '(row == parent ? parent.Name : parent.Name + " > " + row.Name);'),
    })
    text = PROGRAM
    for name, code in parts.items():
        text = text.replace("//%" + name + "%", code)
    return text


FAMILY_CARDS = ("symbolic", "form", "detail family", "detail project")
SKETCH = "<Stair/Ramp Sketch: Riser>,<Stair/Ramp Sketch: Boundary>"
WIDE = "Wide Lines,<Wide Lines>,wide lines"
DISPLAY = [
    ("transfer", "", "", ""),
    ("transfer", "<THIN lines>", "", ""),
    ("row", "Ducts > Hidden", "", ""),
    ("row", "ducts > <hidden>", "", ""),
    ("row", "Ducts > centre", "", ""),
    ("row", "Ducts > <Centre>", "", ""),
    ("row", "<Thin Lines>", "", ""),
    ("row", "thin lines", "", ""),
    ("row", "Ducts > Nothing", "", ""),
    ("silhouettes", "Thin Lines", "", ""),
    ("silhouettes", "Thin Lines", "", "Thin Lines"),
    ("silhouettes", "thin lines", "", "Thin Lines"),
    ("silhouettes", "medium-lines", "", ""),
    ("silhouettes", "Thick Lines", "", ""),
    ("wide", "preset", "", WIDE),
    ("wide", "options", "", WIDE),
    ("wide", "options", "", "wide lines"),
]
ASKED = [
    ("remap", "Thin Lines", "Office Fine", ""),
    ("remap", "<thin lines>", "OFFICE FINE", ""),
    ("remap", "Lines", "Office Fine", ""),
    ("remap", "Thin Lines", "lines", ""),
    ("remap", "Thin Lines", "Office Fine", "Thin Lines"),
    ("remap", "thin lines", "Office Fine", "Thin Lines"),
    ("remap", "Thick Lines", "Office Fine", ""),
    ("remap", "Thin Lines", "<Thin Lines>", ""),
    ("remap", "Thick Lines", "Office Fine", ",".join("Office Style Number %03d" % n for n in range(120))),
    ("remap", "stair/ramp sketch: riser", "Office Fine", SKETCH),
    ("remap", "Riser>", "Office Fine", SKETCH),
    ("remap", "Thick Lines", "Office Fine", SKETCH),
    ("remap", "Thin Lines", "<Stair/Ramp Sketch: Boundary>", SKETCH),
    ("create", "Thin Lines", "", ""),
    ("create", "Thin Lines", "update", ""),
    ("create", "thin lines", "update", "Thin Lines"),
    ("create", "Office Heavy", "", ""),
] + [(card, asked, "", more) for card in FAMILY_CARDS for asked, more in (
    ("Thin Lines", ""), ("<THIN LINES>", ""), ("Thin Lines", "Thin Lines"), ("thin lines", "Thin Lines"), ("Office Heavy", ""))] + DISPLAY


def run_all(tfm, work):
    with io.open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as fh:
        fh.write(program())
    with io.open(os.path.join(work, "HeronDelete.csproj"), "w", encoding="utf-8") as fh:
        fh.write(RUNNER.PROJECT % tfm)
    with io.open(os.path.join(work, "asked.txt"), "w", encoding="utf-8") as fh:
        fh.write("\n".join("|".join(one) for one in ASKED))
    out = os.path.join(work, "out")
    built = subprocess.run(["dotnet", "build", work, "-o", out, "--nologo", "-v", "q", "-m:1"],
                           stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    if built.returncode != 0:
        words = (built.stdout or b"").decode("utf-8", "replace")
        print("\n".join("    " + line for line in words.splitlines()[-25:]))
        if not RUNNER.against_the_code(words):
            raise RUNNER.CouldNotBuild()
        return None
    ran = subprocess.run(["dotnet", os.path.join(out, "HeronDelete.dll"), os.path.join(work, "asked.txt")],
                         stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    lines = (ran.stdout or b"").decode("utf-8", "replace").splitlines()
    if ran.returncode != 0 or len(lines) != len(ASKED):
        print("\n".join("    " + line for line in lines[-25:]))
        return None
    return dict(zip(ASKED, (json.loads(line) for line in lines)))


def main():
    print("A line style is found by the name the modeller sees (row 5b-2993)")
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-line-names-")
    try:
        got = run_all(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(got is not None, "the cards' C# builds and answers every case (%s)" % tfm):
        return 1

    print("1. REMAP_LINE_STYLES")
    for asked in ASKED[:2]:
        one = got[asked]
        check(one["moved"] == 1 and "Office Fine" in one["on"] and not one["refused"],
              "%r to %r: the line moves - %r" % (asked[1], asked[2], one["refused"]))
    one = got[ASKED[2]]
    check(one["moved"] == 4 and one["on"].count("Office Fine") == 4,
          "a name four style objects carry: the lines on all four move - %d" % one["moved"])
    one = got[ASKED[3]]
    check(one["moved"] == 1 and one["on"].count("<Lines>") == 2 and one["on"].count("<Lines> (unlisted)") == 3,
          "and a line moved TO such a name goes on the one Revit lists - %r" % one["on"])
    one = got[ASKED[4]]
    check(one["moved"] == 0 and "no line in THIS document uses 'Thin Lines'" in " ".join(one["refused"]),
          "the exact name wins over the one with < > - %r" % one["refused"])
    one = got[ASKED[5]]
    check(one["moved"] == 0 and len(one["refused"]) == 1 and '"<Thin Lines>"' in one["refused"][0]
          and '"Thin Lines"' in one["refused"][0] and "NOTHING WAS MOVED" in one["refused"][0],
          "a name that fits two is refused with both - %r" % one["refused"])
    one = got[ASKED[6]]
    said = " ".join(one["refused"])
    check(one["moved"] == 0 and '"Thick Lines"' in said and all(said.count('"%s"' % n) == 1 for n in (
        "<Lines>", "<Thin Lines>", "<Medium Lines>", "<Area Boundary>", "Office Fine")),
          "a name nobody has: every style of the project once, whole - %r" % one["refused"])
    one = got[ASKED[7]]
    check(one["moved"] == 0 and "both the from and the to style" in " ".join(one["refused"]),
          "one style under its two names is one style - %r" % one["refused"])
    one = got[ASKED[8]]
    check(all(len(line) < 2000 for line in one["refused"])
          and all(any('"Office Style Number %03d"' % n in line for line in one["refused"]) for n in range(120)),
          "a hundred and more names: no line long enough to be cut, every name whole in one of them")

    for asked in ASKED[9:11]:
        one = got[asked]
        check(one["moved"] == 1 and "Riser>" not in one["on"] and not one["refused"],
              "%r: a style whose own object cuts its name is found whole, and by the short name - %r" % (asked[1], one["refused"]))
    said = " ".join(got[ASKED[11]]["refused"])
    check('"<Stair/Ramp Sketch: Riser>"' in said and '"<Stair/Ramp Sketch: Boundary>"' in said and '"Riser>"' not in said,
          "and it is named whole in the list - %r" % said)
    one = got[ASKED[12]]
    check(one["moved"] == 1 and "Boundary> (unlisted)" in one["on"], "and a line can be moved to it - %r" % one["on"])

    print("2. CREATE_LINE_STYLE")
    one = got[ASKED[13]]
    check(not one["madeNew"] and "Thin Lines" not in one["names"] and '"<Thin Lines>" already exists' in (one["refused"] or ""),
          "no second Thin Lines is made beside the shipped one - %r" % one["refused"])
    one = got[ASKED[14]]
    check(not one["madeNew"] and one["style"] == "<Thin Lines>" and one["refused"] is None,
          "with updateExisting it is the shipped one that changes - %r" % one["style"])
    one = got[ASKED[15]]
    check(not one["madeNew"] and one["style"] is None and '"<Thin Lines>"' in (one["refused"] or "")
          and '"Thin Lines"' in (one["refused"] or ""), "a name that fits two is refused with both - %r" % one["refused"])
    one = got[ASKED[16]]
    check(one["madeNew"] and one["style"] == "Office Heavy" and one["refused"] is None, "a new name is made as before")

    print("3. The family line cards")
    for card in FAMILY_CARDS:
        plain, brackets, exact, two, new = [got[(card, a, "", m)] for a, m in (
            ("Thin Lines", ""), ("<THIN LINES>", ""), ("Thin Lines", "Thin Lines"), ("thin lines", "Thin Lines"), ("Office Heavy", ""))]
        check(plain["wanted"] == brackets["wanted"] == "<Thin Lines>" and not plain["problems"] and not brackets["problems"],
              "%s: with or without < >, capitals no matter - %r" % (card, plain["wanted"]))
        check(exact["wanted"] == "Thin Lines", "%s: the exact name first - %r" % (card, exact["wanted"]))
        said = " ".join(two["problems"])
        check(two["wanted"] is None and '"<Thin Lines>"' in said and '"Thin Lines"' in said,
              "%s: a name that fits two is refused with both - %r" % (card, two["problems"]))
        check(new["wanted"] is None and bool(new["problems"]) == (card == "detail project"),
              "%s: a name nobody has is as before" % card)

    print("4. The transfer, Object Styles, silhouettes and presets")
    every, thin, hidden, bracketed, two, exact, style, bare, unknown, sil, own, both, loose, none, wide, wider, plain = [got[one] for one in DISPLAY]
    check(every["created"] == ["Office Heavy"] and every["names"].count("Thin Lines") == 0
          and every["clashed"] == ["Thin Lines (already here as '<Thin Lines>', left as it was)"],
          "a style that is here with < > round it is not made again - %r" % every)
    check(thin["created"] == [] and len(thin["clashed"]) == 1 and not thin["refused"], "and is found by either name - %r" % thin)
    check(hidden["row"] == bracketed["row"] == "Ducts > <Hidden>", "a subcategory with or without its < > - %r" % [hidden, bracketed])
    check(two["row"] == "Ducts > Centre" and exact["row"] == "Ducts > <Centre>", "the name as typed goes first - %r" % [two, exact])
    check(all("is a line style" in (one["refused"] or "") and "CREATE_LINE_STYLE" in one["refused"] and '"<Thin Lines>"' in one["refused"]
              for one in (style, bare)), "a line style typed on its own is told as one - %r" % [style, bare])
    check('no subcategory named "Nothing"' in (unknown["refused"] or ""), "a name nobody has is as before - %r" % unknown)
    check(sil["style"] == "<Thin Lines>" and own["style"] == "Thin Lines" and loose["style"] == "<Medium Lines>",
          "silhouettes in the style of that name, the exact one first - %r" % [sil, own, loose])
    check(both["style"] is None and '"<Thin Lines>", "Thin Lines"' in (both["refused"] or ""), "two that fit are both named - %r" % both)
    check("is not on, off or a line style" in (none["refused"] or ""), "a name nobody has is as before - %r" % none)
    check(wide["style"] == wider["style"] == "<Wide Lines>" and plain["style"] == "wide lines",
          "a view with no silhouette style gets Revit's own Wide Lines first - %r" % [wide, wider, plain])

    if RUNNER.FAILURES:
        print("\n%d FAILED" % len(RUNNER.FAILURES))
        return 1
    print("\nAll of it holds. NONE OF THIS IS A RUN IN REVIT.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
