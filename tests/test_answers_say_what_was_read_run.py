#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Three answers that left the modeller guessing: a pattern read as plain text, a scope box
called "none", and a preview view that was already the one asked for.

    python tests/test_answers_say_what_was_read_run.py

WHY IT EXISTS - rows 5b-2774, 5b-2775 and 5b-2776, seen on Revit 2024 on 2026-12-28.
CHECK_MODEL_STANDARDS given `level=^L\\d+` failed every level and did not say that only *
is a wildcard; ASSIGN_SCOPE_BOX_TO_VIEW refused the name "none" and did not say that an
empty name takes the box off; SET_FAMILY_PREVIEW_VIEW said it was set however often it ran.

HOW, AND WHAT IT CANNOT SAY
tests/support/cards_run.py: each card's own C#, whole, against a stand-in model. What a
real view, level or family answers is NEEDS REAL REVIT - Group VD.

A second tree may be named, to see it fail on older code:
    python tests/test_answers_say_what_was_read_run.py <folder>
"""

import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "support"))
import cards_run as RUN                                           # noqa: E402

check = RUN.check
STANDARDS, BOX, PREVIEW = "check-model-standards", "assign-scope-box-to-view", "set-family-preview-view"

HARNESS = r"""
namespace HeronSaid.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public enum BuiltInCategory { OST_DuctSystem, OST_PipingSystem, OST_Rooms, OST_VolumeOfInterest }
    public enum BuiltInParameter { INVALID, ROOM_NAME, VIEWER_VOLUME_OF_INTEREST_CROP, DATUM_VOLUME_OF_INTEREST }
    public enum ViewType { FloorPlan, ProjectBrowser, SystemBrowser, Internal, Undefined }
    public enum WorksetKind { UserWorkset }
    public class ElementId
    {
        public static readonly ElementId InvalidElementId = new ElementId(-1);
        private readonly long _value;
        public ElementId(long value) { _value = value; }
        public ElementId(BuiltInCategory which) { _value = -100 - (long)which; }
        public override string ToString() { return _value.ToString(); }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other)._value == _value; }
        public override int GetHashCode() { return _value.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public class Category { public ElementId Id; public string Name; }
    public class Definition { public string Name = ""; }
    public class InternalDefinition : Definition { public BuiltInParameter BuiltInParameter; }
    public class BindingMap { public bool Contains(Definition one) { return false; } }
    public enum StorageType { None, Integer, Double, String, ElementId }
    public class Parameter
    {
        // What a card asks to tell two parameters of one name apart (row 5b-3030).
        private static long _made; public ElementId Id = new ElementId(++_made); public bool IsShared; public Guid GUID; public Element Element; public Definition Definition = new InternalDefinition();
        public bool IsReadOnly = false, HasValue = true; public ElementId Held;
        public string AsString() { return ""; } public string AsValueString() { return ""; } public double AsDouble() { return 0; } public StorageType StorageType { get { return StorageType.String; } }
        public bool Set(ElementId id) { Held = id; return true; }
    }
    public class Element
    {
        public Document Document; public ElementId Id; public string Name = ""; public bool IsValidObject = true; public Category Category; public BuiltInCategory? Kind;
        public Parameter Box = new Parameter();
        public Parameter get_Parameter(BuiltInParameter which) { return Box; }
        public ElementId GetTypeId() { return ElementId.InvalidElementId; }
        public IList<Parameter> GetParameters(string name) { return new List<Parameter>(); }
        public Parameter LookupParameter(string name) { return null; }
        public IList<Parameter> GetOrderedParameters() { return new List<Parameter>(); }
        public Parameter get_Parameter(Guid guid) { return null; }
        public IEnumerable Parameters { get { return new List<Parameter>(); } }
    }
    public class ElementType : Element { public string FamilyName = ""; }
    public class View : Element { public bool IsTemplate; public ViewType ViewType = ViewType.FloorPlan; }
    public class View3D : View { }
    public class ViewSheet : View { public string SheetNumber = ""; }
    public class Level : Element { }
    public class Grid : Element { }
    public class ReferencePlane : Element { }
    public class Workset { public string Name; }
    public class PreviewSettings
    {
        public ElementId PreviewViewId = ElementId.InvalidElementId; public int Refreshed;
        public bool IsViewIdValidForPreview(ElementId id) { return true; }
        public void ForceViewUpdate(bool yes) { Refreshed++; }
    }
    public class Document
    {
        public List<Element> Model = new List<Element>();
        public string Title = "Test"; public bool IsWorkshared = false, IsFamilyDocument = true;
        public PreviewSettings Preview = new PreviewSettings(); public BindingMap ParameterBindings = new BindingMap();
        public PreviewSettings GetDocumentPreviewSettings() { return Preview; }
        public Element GetElement(ElementId id) { return Model.FirstOrDefault(e => e.Id == id); }
    }
    public class ElementMulticategoryFilter { public ElementMulticategoryFilter(ICollection<ElementId> ids) { } }
    public class FilteredWorksetCollector : List<Workset>
    {
        public FilteredWorksetCollector(Document doc) { }
        public FilteredWorksetCollector OfKind(WorksetKind kind) { return this; }
    }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private List<Element> _held;
        public FilteredElementCollector(Document doc) { _held = doc.Model.ToList(); }
        public FilteredElementCollector OfClass(Type type) { _held = _held.Where(type.IsInstanceOfType).ToList(); return this; }
        public FilteredElementCollector OfCategory(BuiltInCategory which) { _held = _held.Where(e => e.Kind == which).ToList(); return this; }
        public FilteredElementCollector WherePasses(ElementMulticategoryFilter filter) { _held = new List<Element>(); return this; }
        public FilteredElementCollector WhereElementIsNotElementType() { return this; }
        public FilteredElementCollector WhereElementIsElementType() { return this; }
        public IList<Element> ToElements() { return _held; }
        public IEnumerator<Element> GetEnumerator() { return _held.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
}

namespace HeronSaid
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronSaid.Stand;

    public static class Standards
    {
        public static Dictionary<string, object> Run(Document doc, IDictionary<string, string> namePatterns, IList<Category> requiredOn, IList<string> requiredParameters, IList<string> suspectNames, bool skipViewTemplates, int maxRows)
        {
#line 1 "check-model-standards/fragment.cs"
%(standards)s
#line default
            return %(standards.said)s;
        }
    }

    public static class Boxes
    {
        public static Dictionary<string, object> Run(Document doc, IList<View> views, string scopeBoxName, IList<Element> elements, bool onDatums)
        {
#line 1 "assign-scope-box-to-view/fragment.cs"
%(box)s
#line default
            return %(box.said)s;
        }
    }

    public static class Preview
    {
        public static Dictionary<string, object> Run(Document doc, string viewName)
        {
#line 1 "set-family-preview-view/fragment.cs"
%(preview)s
#line default
            return %(preview.said)s;
        }
    }

    public static class Program
    {
        public static void Main(string[] args)
        {
            foreach (var one in JsonDocument.Parse(File.ReadAllText(args[0])).RootElement.EnumerateArray())
            {
                var asked = one.EnumerateArray().Select(x => x.GetString()).ToList();
                var doc = new Document();
                var plan = new View { Id = new ElementId(10), Name = "Plan" };
                var iso = new View3D { Id = new ElementId(11), Name = "View 1" };
                doc.Model.AddRange(new Element[] { plan, iso });
                Dictionary<string, object> answer = null;
                if (asked[0] == "standards")
                {
                    for (var i = 1; i < 8; i++) doc.Model.Add(new Level { Id = new ElementId(20 + i), Name = "L" + i });
                    answer = Standards.Run(doc, new Dictionary<string, string> { { asked[1], asked[2] } }, null, null, null, true, 3);
                }
                else if (asked[0] == "box")
                {
                    var box = new Element { Id = new ElementId(77), Name = "Tower", Kind = BuiltInCategory.OST_VolumeOfInterest };
                    if (asked[1] == "with a box") doc.Model.Add(box);
                    plan.Box.Held = box.Id;
                    answer = Boxes.Run(doc, new List<View> { plan }, asked[2], null, false);
                    answer["held"] = plan.Box.Held.ToString();
                }
                else
                {
                    if (asked[1] == "already") doc.Preview.PreviewViewId = iso.Id;
                    answer = Preview.Run(doc, asked[2]);
                    answer["held"] = doc.Preview.PreviewViewId.ToString();
                    answer["refreshed"] = doc.Preview.Refreshed;
                }
                Console.WriteLine(JsonSerializer.Serialize(answer));
            }
        }
    }
}
"""

SIGNS = "ONLY * IS A WILDCARD HERE"


def body(bench):
    written = [r"^L\d+", "L[1-7]", "(L1|L2)", "L1$", "L+", "L.*"]
    plain = ["L*", "*: ABC*", "M-1.01", "Level (old)", "Supply Diffuser", "L1"]
    cases = [["standards", "level", one] for one in written + plain] + [
        ["standards", "value:Mark", r"^AHU-\d+$"],
        ["box", "with a box", "none"], ["box", "without", "none"], ["box", "with a box", ""], ["box", "with a box", "Tower"],
        ["preview", "already", "View 1"], ["preview", "no", "View 1"], ["preview", "already", "Plan"], ["preview", "no", "Nowhere"]]
    answers = bench.run(HARNESS, {"standards": STANDARDS, "box": BOX, "preview": PREVIEW}, cases)
    if answers is None:
        check(False, "the three cards' C# builds and runs")
        return

    first = answers[0]
    line = first["findings"][1] if len(first["findings"]) > 1 else ""
    check(first["failures"] == 7, "seven levels against ^L\\d+ are still counted as seven failures", first["failures"])
    check(SIGNS in line and r"level='^L\d+' (^ \ +)" in line,
          "and the second line names the signs that were read as plain text", line)
    for pattern, answer in zip(written, answers):
        check(sum(SIGNS in one for one in answer["findings"]) == 1, "one line for '%s'" % pattern)
    for pattern, answer in zip(plain, answers[len(written):]):
        check(not any(SIGNS in one for one in answer["findings"]), "and none for '%s'" % pattern)
    rest = answers[len(written) + len(plain):]
    check(any("value:Mark=" in one and SIGNS in one for one in rest[0]["findings"]), "a pattern for a value is read too")

    other, no_box, cleared, given, already, fresh, moved, nowhere = rest[1:]
    for what, answer in (("a model with a scope box", other), ("a model with none", no_box)):
        check(bench.word(BOX, answer) == RUN.REFUSED and answer["held"] == "77",
              "the name 'none' in %s is refused, and the view keeps its box" % what, answer["held"])
        check("leave the name EMPTY" in " ".join(answer["refused"]), "and the way to take it off is said", answer["refused"])
    check(cleared["held"] == "-1" and cleared["assigned"] == 1, "an empty name takes the scope box off", cleared["held"])
    check(given["held"] == "77" and given["assigned"] == 1 and not given["refused"], "a real name is still given")

    check(bench.word(PREVIEW, already) == RUN.NOTHING_CHANGED and "ALREADY" in already["findings"][0],
          "a preview view that is already so reads NOTHING CHANGED", bench.word(PREVIEW, already))
    check(already["refreshed"] == 1 and already["held"] == "11", "and Revit is still asked to draw it afresh")
    check("outcome line says whether that was kept" in fresh["findings"][0] and "will be" not in fresh["findings"][0],
          "one that was set: said as set, and never as kept - Revit counts no element in it", fresh["findings"])
    check(bench.word(PREVIEW, fresh) == RUN.KEPT and fresh["held"] == "11", "a first choice reads KEPT", bench.word(PREVIEW, fresh))
    check(bench.word(PREVIEW, moved) == RUN.KEPT and moved["held"] == "10", "and so does another one")
    check(bench.word(PREVIEW, nowhere) == RUN.REFUSED, "a view that is not there is REFUSED", bench.word(PREVIEW, nowhere))


def main():
    return RUN.suite("What was read is said: a pattern, a scope box called none, a preview already so", body)


if __name__ == "__main__":
    sys.exit(main())
