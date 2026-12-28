#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A category override Revit will not take says WHY (row 5b-2790).

Run with:  python tests/test_category_graphics_says_why.py [folder with older cards]

On a view whose template holds the category graphics SET_CATEGORY_GRAPHICS
answered "refused 1 item(s) [Walls]" and nothing more. It has to name the
template and the two ways on; where the template does not hold them, to give
Revit's own words. The whole of the card's C# is run here on stand-ins; what
Revit says and stores is NEEDS REAL REVIT (NEEDS-CHECKING VJ1).
"""

import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "support"))
import card_stand_in as HELPER                              # noqa: E402

check = HELPER.check

STAND_INS = r"""
namespace Stand
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    public enum CategoryType { Invalid, Model, Annotation, Internal, AnalyticalModel }
    public enum BuiltInParameter { INVALID, VIS_GRAPHICS_MODEL, VIS_GRAPHICS_ANNOTATION, VIS_GRAPHICS_ANALYTICAL_MODEL }
    public enum ViewDetailLevel { Undefined }
    public partial class Category
    {
        public CategoryType CategoryType = CategoryType.Model;
        public bool IsCuttable, Controllable = true;
        public bool get_AllowsVisibilityControl(View view) { return Controllable; }
    }
    public class Color
    {
        public byte Red, Green, Blue; public bool IsValid = true;
        public Color(byte r, byte g, byte b) { Red = r; Green = g; Blue = b; }
    }
    public class OverrideGraphicSettings
    {
        public OverrideGraphicSettings() { }
        public OverrideGraphicSettings(OverrideGraphicSettings o)
        {
            ProjectionLineColor = o.ProjectionLineColor; SurfaceForegroundPatternId = o.SurfaceForegroundPatternId;
            CutForegroundPatternId = o.CutForegroundPatternId;
        }
        public bool Halftone; public int Transparency; public ViewDetailLevel DetailLevel;
        public Color ProjectionLineColor, CutLineColor, SurfaceForegroundPatternColor, SurfaceBackgroundPatternColor,
            CutForegroundPatternColor, CutBackgroundPatternColor;
        public int ProjectionLineWeight = -1, CutLineWeight = -1;
        public ElementId ProjectionLinePatternId, CutLinePatternId, SurfaceForegroundPatternId, SurfaceBackgroundPatternId,
            CutForegroundPatternId, CutBackgroundPatternId;
        public bool IsSurfaceForegroundPatternVisible = true, IsSurfaceBackgroundPatternVisible = true,
            IsCutForegroundPatternVisible = true, IsCutBackgroundPatternVisible = true;
        public void SetSurfaceForegroundPatternId(ElementId id) { SurfaceForegroundPatternId = id; }
        public void SetSurfaceForegroundPatternVisible(bool shown) { }
        public void SetCutForegroundPatternId(ElementId id) { CutForegroundPatternId = id; }
        public void SetCutForegroundPatternVisible(bool shown) { }
    }
    public class FillPattern { public bool IsSolidFill = true; }
    public class FillPatternElement : Element { public FillPattern GetFillPattern() { return new FillPattern(); } }
    public class View : Element
    {
        public ElementId ViewTemplateId = ElementId.InvalidElementId;
        public string Throws = "", Unreadable = "";
        public List<ElementId> NotHeld = new List<ElementId>();
        private readonly Dictionary<string, OverrideGraphicSettings> _held = new Dictionary<string, OverrideGraphicSettings>();
        public ICollection<ElementId> GetNonControlledTemplateParameterIds()
        {
            if (Unreadable.Length > 0) throw new InvalidOperationException(Unreadable);
            return NotHeld;
        }
        public void SetCategoryOverrides(ElementId id, OverrideGraphicSettings to)
        {
            if (Throws.Length > 0) throw new InvalidOperationException(Throws);
            _held[id.ToString()] = to;
        }
        public OverrideGraphicSettings GetCategoryOverrides(ElementId id)
        {
            OverrideGraphicSettings held; return _held.TryGetValue(id.ToString(), out held) ? held : new OverrideGraphicSettings();
        }
    }
}
"""

HARNESS = r"""
namespace Runs
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using Stand;

    public static class Program
    {
        private static object Run(View view, IList<Category> categories, OverrideGraphicSettings overrides, bool solidFill)
        {
#line 1 "set-category-graphics/fragment.cs"
%(card)s
#line default
            return new { overridden, notKept, notControllable, refused, notCuttable };
        }

        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    Func<string, string> text = key => { JsonElement held; return one.TryGetProperty(key, out held) ? held.GetString() : ""; };
                    var doc = new Document();
                    doc.Add(new FillPatternElement { Name = "<Solid fill>" }, 5);
                    var view = doc.Add(new View { Name = "Level 1", Throws = text("throws") }, 1);
                    if (text("template").Length > 0)
                    {
                        var template = doc.Add(new View { Name = text("template"), Unreadable = text("unreadable") }, 2);
                        view.ViewTemplateId = template.Id;
                        if (text("free") == "model") template.NotHeld.Add(new ElementId(BuiltInParameter.VIS_GRAPHICS_MODEL));
                    }
                    var category = new Category { Name = "Walls", Id = new ElementId(7), Controllable = text("row") != "none", IsCuttable = false };
                    if (text("kind") == "annotation") { category.Name = "Dimensions"; category.CategoryType = CategoryType.Annotation; }
                    Console.WriteLine(JsonSerializer.Serialize(Run(view, new List<Category> { category },
                        new OverrideGraphicSettings { ProjectionLineColor = new Color(255, 0, 0) }, text("fill") == "yes")));
                }
            return 0;
        }
    }
}
"""

WORDS = "The view does not allow the category to be overridden.\r\nParameter name: categoryId"
CASES = {
    "taken": dict(),
    "held by the template": dict(template="Coordination Plan", throws=WORDS),
    "an annotation category, whose row is held": dict(template="Coordination Plan", kind="annotation", free="model", throws=WORDS),
    "a template that leaves the model row free": dict(template="Coordination Plan", free="model", throws=WORDS),
    "a template that could not be read": dict(template="Coordination Plan", unreadable="Not now.", throws=WORDS),
    "no template": dict(throws=WORDS),
    "no row for it in this view": dict(row="none"),
    "a solid fill on what is never cut": dict(fill="yes"),
}


def judge(said):
    check(said["taken"]["overridden"] == 1 and not said["taken"]["refused"], "an override Revit takes is counted, as before")
    for label in ("held by the template", "an annotation category, whose row is held"):
        words = said[label]["refused"]
        check(len(words) == 1 and all(w in words[0] for w in (
            "'Coordination Plan'", "holds this category's graphics", "REMOVE_VIEW_TEMPLATE", "on the template itself")),
            "%s: names the template and both ways on - %r" % (label, words))
    for label in ("a template that leaves the model row free", "no template"):
        words = said[label]["refused"]
        check(len(words) == 1 and "The view does not allow the category" in words[0] and "template" not in words[0],
              "%s: Revit's own words, and no template blamed - %r" % (label, words))
    words = said["a template that could not be read"]["refused"]
    check(len(words) == 1 and "could not be read (Not now)" in words[0], "a state not read is said as not read - %r" % words)
    check(not any("\r" in w or "\n" in w or ".." in w or "Parameter" in w for one in said.values() for w in one["refused"]),
          "every sentence is one line, with no code name in it")
    words = said["no row for it in this view"]["notControllable"]
    check(len(words) == 1 and "no Visibility/Graphics row" in words[0], "no row in the view: said why - %r" % words)
    words = said["a solid fill on what is never cut"]
    check(words["overridden"] == 1 and "never cuts this category" in words["notCuttable"][0],
          "never cut: said why, and still counted - %r" % words["notCuttable"])


if __name__ == "__main__":
    sys.exit(HELPER.main("A category override Revit will not take says why (row 5b-2790)", STAND_INS, HARNESS,
                         {"card": "set-category-graphics"}, CASES, judge))
