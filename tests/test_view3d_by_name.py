#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   14
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
An input that wants a 3D view takes the words Heron itself writes for one.

    python tests/test_view3d_by_name.py

WHY THIS EXISTS
---------------
FRAGMENT-ISSUES row 5b-2616. MOVE_TO_RAY_HIT with `view3d` as "ThreeD: 3D
Ortho" was refused on Revit 2024, 2026-12-28, while "3D Ortho" was taken. An
input of type `View` takes both; one of type `View3D` went another road.

HOW
---
The binder's own methods are cut out of RevitFragment.cs as they stand, with
the line that answers a `View3D` need, and compiled against a small stand-in
project. So what is asked here is the code that ships, and on the code before
the row these checks fail one by one - it still builds. No vendor type is named.

WHAT IT CANNOT SAY
------------------
What Revit itself calls a view, or which views its collector gives. A pass is
NOT a proof: NEEDS REAL REVIT (NEEDS-CHECKING Group UW, UW17).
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


def beside(name):
    spec = importlib.util.spec_from_file_location(name, os.path.join(HERE, "test_%s.py" % name))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


RUNNER = beside("delete_reply")
WORDS = beside("view_type_words")
check = RUNNER.check

ADDIN = os.path.join(RUNNER.ROOT, "revit", "Heron.Revit.Addin")
SOURCE = os.path.join(ADDIN, "RevitFragment.cs")
# The two files with no Revit type that those methods call, built whole.
PLAIN = ("HeronNearNames.cs", "HeronBindingNote.cs")

# Cut out when they are there; the build says so if one that is needed is not.
METHODS = ("List<View> ViewsNamed(", "bool IsWorking3D(", "ViewSheet SheetNumbered(", "View ViewWithId(",
           "string ViewLabel(", "object OneView(", "string Several3D(", "string Not3D(",
           "bool TypeWordNames(", "List<Element> ElementsNamed(", "List<string> NamesOf(", "object OneOfClass(")

PROGRAM = r"""
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace Heron.Revit.Addin
{
    enum ViewType { FloorPlan, CeilingPlan, EngineeringPlan, ThreeD, DraftingView, Detail, DrawingSheet, Section }

    sealed class ElementId
    {
        readonly long value;
        public ElementId(long id) { value = id; }
        public override string ToString() { return value.ToString(); }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other).value == value; }
        public override int GetHashCode() { return value.GetHashCode(); }
    }

    class Element
    {
        public ElementId Id;
        public string Named;
        public string Name { get { if (Named == null) throw new InvalidOperationException("no name"); return Named; } }
    }

    class ElementType : Element { public string FamilyName; }
    class View : Element { public ViewType ViewType; public bool IsTemplate; }
    class View3D : View { public View3D() { ViewType = ViewType.ThreeD; } }
    class ViewSheet : View { public string SheetNumber; public ViewSheet() { ViewType = ViewType.DrawingSheet; } }
    class Document { public string Title = "Project1"; public List<Element> All = new List<Element>(); }

    class FilteredElementCollector : IEnumerable<Element>
    {
        IEnumerable<Element> held;
        public FilteredElementCollector(Document doc) { held = doc.All; }
        public FilteredElementCollector OfClass(Type type) { held = held.Where(type.IsInstanceOfType); return this; }
        public FilteredElementCollector WhereElementIsElementType() { held = held.Where(e => e is ElementType); return this; }
        public FilteredElementCollector WhereElementIsNotElementType() { held = held.Where(e => !(e is ElementType)); return this; }
        public IEnumerator<Element> GetEnumerator() { return held.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }

    static class Program
    {
//METHODS
        static object Asked(Document doc, string wanted, string text, out string problem)
        {
            problem = null;
            if (wanted == "View") return OneView(doc, text, out problem);
//ROAD
            return null;
        }

        static T Put<T>(Document doc, long id, string name, bool template = false) where T : View, new()
        {
            var view = new T { Id = new ElementId(id), Named = name, IsTemplate = template };
            doc.All.Add(view);
            return view;
        }

        static void Main()
        {
            var doc = new Document();
            Put<View3D>(doc, 1, "{3D}");
            Put<View3D>(doc, 2, "3D Ortho");
            Put<View3D>(doc, 3, "ThreeD: Plant");
            Put<View3D>(doc, 4, "Plant");
            Put<View3D>(doc, 5, "Level 1");
            Put<View>(doc, 6, "Level 1");
            Put<View>(doc, 7, "Level 2");
            Put<View3D>(doc, 8, "Office 3D", true);
            Put<View3D>(doc, 9, "Twin");
            Put<View3D>(doc, 10, "Twin");
            Put<View3D>(doc, 11, "Roof", true);
            Put<View3D>(doc, 12, "Roof");
            Put<ViewSheet>(doc, 13, "Plans").SheetNumber = "A101";
            Put<View3D>(doc, 14, "2");
            Put<View3D>(doc, 15, null);
            Put<View3D>(doc, 16, "Area: North");

            string line;
            while ((line = Console.ReadLine()) != null)
            {
                var cut = line.IndexOf('|');
                string problem;
                var got = Asked(doc, line.Substring(0, cut), line.Substring(cut + 1), out problem) as Element;
                Console.WriteLine((got == null ? "-" : got.Id.ToString()) + "|" + (problem ?? ""));
            }
        }
    }
}
"""

PROJECT = """<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>%s</TargetFramework>
    <LangVersion>latest</LangVersion>
    <NoWarn>CS0649</NoWarn>
  </PropertyGroup>
</Project>
"""

ASKED = [
    ("View3D", "3D Ortho"), ("View3D", "ThreeD: 3D Ortho"), ("View3D", "3D View: 3D Ortho"), ("View3D", "2"),
    ("View3D", "12"), ("View3D", "{3D}"), ("View3D", "ThreeD: {3D}"), ("View3D", "ThreeD: Plant"),
    ("View3D", "Area: North"), ("View3D", "Level 1"), ("View3D", "ThreeD: Level 1"), ("View3D", "Roof"),
    ("View3D", "Level 2"), ("View3D", "FloorPlan: Level 2"), ("View3D", "7"), ("View3D", "A101"),
    ("View3D", "Office 3D"), ("View3D", "ThreeD: Office 3D"), ("View3D", "8"),
    ("View3D", "Twin"), ("View3D", "ThreeD: Twin"), ("View3D", "3d ortho"),
    ("View", "ThreeD: 3D Ortho"), ("View", "Level 1"), ("View", "A101"), ("View", "Twin"), ("View", "ThreeD: Twin"),
    ("View", "Office 3D"),
]


def run(tfm, work):
    """-> {(type, text): (id or None, refusal)}, or None when it does not build."""
    text = io.open(SOURCE, encoding="utf-8").read().replace("\r\n", "\n")
    road = re.search(r'if \(wanted == "View3D"\)\s*return [^;]*;', text)
    if not check(road is not None, "the binder has one line that answers a need for a 3D view"):
        return None
    cut = []
    for signature in METHODS:
        for access in ("private", "internal"):
            body = WORDS.body_of(text, "%s static %s" % (access, signature))
            if body:
                cut.append(body)
    program = PROGRAM.replace("//METHODS", "\n\n".join(cut)).replace("//ROAD", road.group(0))
    for name, held in (("Program.cs", program), ("Views.csproj", PROJECT % tfm)):
        with io.open(os.path.join(work, name), "w", encoding="utf-8", newline="\n") as handle:
            handle.write(held)
    for name in PLAIN:
        shutil.copy(os.path.join(ADDIN, name), os.path.join(work, name))
    out = os.path.join(work, "out")
    built = subprocess.run(["dotnet", "build", os.path.join(work, "Views.csproj"), "-c", "Release", "-o", out,
                            "--nologo", "-v", "q", "-m:1"], stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    if built.returncode != 0:
        said = built.stdout.decode("utf-8", "replace")
        if "error CS" not in said:
            raise RUNNER.CouldNotBuild(said)
        print(said[-3000:])
        return None
    asked = "".join("%s|%s\n" % each for each in ASKED)
    ran = subprocess.run(["dotnet", os.path.join(out, "Views.dll")], input=asked.encode("utf-8"),
                         stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    lines = ran.stdout.decode("utf-8", "replace").splitlines()
    if ran.returncode != 0 or len(lines) != len(ASKED):
        print("\n".join(lines[-20:]))
        return None
    answers = {}
    for each, line in zip(ASKED, lines):
        found, _, why = line.partition("|")
        answers[each] = (None if found == "-" else int(found), why)
    return answers


def taken(said, kind, text, wanted, what):
    got = said[(kind, text)]
    check(got == (wanted, ""), "%s: %r is view %s - got %s" % (what, text, wanted, json.dumps(got)))


def refused(said, kind, text, holds, what, never=()):
    found, why = said[(kind, text)]
    check(found is None and all(each in why for each in holds) and not any(each in why for each in never),
          "%s: %r - got %s %r" % (what, text, found, why))


def main():
    print("A 3D view by the name Heron writes (row 5b-2616)")
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-view3d-")
    try:
        said = run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(said is not None, "the binder's own C# builds and answers every case (%s)" % tfm):
        return 1

    print("1. A need for a 3D view takes the words a need for a view takes")
    taken(said, "View3D", "3D Ortho", 2, "the plain name, as before")
    taken(said, "View3D", "ThreeD: 3D Ortho", 2, "as Heron writes it")
    taken(said, "View3D", "3D View: 3D Ortho", 2, "as the Project Browser heads it")
    taken(said, "View3D", "12", 12, "its element id")
    taken(said, "View3D", "2", 14, "a view NAMED 2 is found by its name before the view whose id is 2")
    taken(said, "View3D", "{3D}", 1, "the default 3D view")
    taken(said, "View3D", "ThreeD: {3D}", 1, "and that one as Heron writes it")
    taken(said, "View3D", "ThreeD: Plant", 3, "a view's own name with a colon in it wins")
    taken(said, "View3D", "Area: North", 16, "and with a colon after a word that is no view type")
    taken(said, "View3D", "Level 1", 5, "a floor plan of the same name does not make it unclear, as before")
    taken(said, "View3D", "ThreeD: Level 1", 5, "nor with the type said")
    taken(said, "View3D", "Roof", 12, "nor does a view template of the same name")

    print("2. What is not a 3D view is refused as that, and nothing is chosen")
    for text in ("Level 2", "FloorPlan: Level 2", "7"):
        refused(said, "View3D", text, ("FloorPlan: Level 2", "not a 3D view", "3D Ortho"), "a floor plan")
    refused(said, "View3D", "A101", ("Sheet A101 - Plans", "not a 3D view"), "a sheet")
    for text in ("Office 3D", "ThreeD: Office 3D", "8"):
        refused(said, "View3D", text, ("is a view template", "not a 3D view"), "a 3D view template")
    for text in ("Twin", "ThreeD: Twin"):
        refused(said, "View3D", text, ("2 3D views", "9, or 10", "element id"), "two of one name")
    refused(said, "View3D", "3d ortho", ("No 3D view called", "3D Ortho"), "a name none has", never=("Office 3D", "Level 2"))

    print("3. A need for any view is answered as it was")
    taken(said, "View", "ThreeD: 3D Ortho", 2, "the type and the name")
    taken(said, "View", "A101", 13, "a sheet by its number")
    taken(said, "View", "Office 3D", 8, "a template by its name")
    refused(said, "View", "Level 1", ("2 views", "ThreeD: Level 1, or FloorPlan: Level 1"), "a shared name")
    refused(said, "View", "Twin", ("2 views",), "a shared name of one type", never=("3D views",))
    refused(said, "View", "ThreeD: Twin", ("are all ThreeD", "Give the element id"), "and with the type said")

    print()
    if RUNNER.FAILURES:
        print("FAILED  %d check(s)" % len(RUNNER.FAILURES))
        return 1
    print("PASS    a 3D view is reached by the words Heron writes, and nothing else is taken for one")
    return 0


if __name__ == "__main__":
    sys.exit(main())
