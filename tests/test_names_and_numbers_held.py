#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A reference is taken by the name Properties shows, and a number is called wrong
only when the VALUE is.

    python tests/test_names_and_numbers_held.py [a tree to test instead of this one]

Exits 0 on a pass, 1 on a failure, 3 when it could not run (no .NET SDK) - 3 is
NOT a pass (tests/README.md).

WHY THIS EXISTS
---------------
Row 5b-2952: Properties shows a panel's distribution system as "120/208 Wye",
and only "Distribution System: 120/208 Wye" was taken; a phase was not taken at
all. Row 5b-2957: "150 L/s" on a diffuser's flow was written right and listed in
`snapped`, "written, but Revit holds something else".

HOW IT RUNS WITHOUT REVIT
-------------------------
WRITE_ELEMENT_PARAMETERS and IMPORT_PARAMETER_VALUES are compiled AS THEY ARE
against small stand-ins and run on made elements. The lookup of a name in
SET_PARAMETER_VALUES_BY_ID is held to be the same text. What it cannot see:
Revit itself - which parameters it shows, and what it does to a number at the
regeneration. That is owed: NEEDS-CHECKING Group VS.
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
ROOT = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else os.path.dirname(HERE)

_spec = importlib.util.spec_from_file_location("heron_delete_reply", os.path.join(HERE, "test_delete_reply.py"))
RUNNER = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(RUNNER)
check = RUNNER.check

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")

CARDS = ("write-element-parameters", "import-parameter-values")


def raw(card):
    path = os.path.join(ROOT, "brain", "fragments", card, "impl", "any", "fragment.cs")
    with io.open(path, encoding="utf-8-sig") as fh:
        return fh.read()


STAND_INS = r"""
namespace HeronNames.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public enum BuiltInCategory { INVALID = -1, OST_Panels = -10, OST_Walls = -11, OST_Doors = -12, OST_VolumeOfInterest = -13 }
    public enum BuiltInParameter { INVALID = -1, PHASE_CREATED = -20, PHASE_DEMOLISHED = -21, RBS_FAMILY_CONTENT_DISTRIBUTION_SYSTEM = -22, VIEWER_VOLUME_OF_INTEREST_CROP = -23, ALL_MODEL_MARK = -24 }
    public enum StorageType { None, Integer, Double, String, ElementId }
    public enum TransactionStatus { Started, Committed, RolledBack }
    public class ElementId
    {
        public static readonly ElementId InvalidElementId = new ElementId(-1L);
        private readonly long _n;
        public ElementId(long n) { _n = n; }
        public ElementId(BuiltInCategory c) { _n = (long)c; }
        public override bool Equals(object o) { var other = o as ElementId; return !ReferenceEquals(other, null) && other._n == _n; }
        public override int GetHashCode() { return _n.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, null) ? ReferenceEquals(b, null) : a.Equals(b); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
        public override string ToString() { return _n.ToString(System.Globalization.CultureInfo.InvariantCulture); }
    }
    public class Definition { public string Name; public string ParameterType = "Other"; public object Kind = new object(); public object GetDataType() { return Kind; } }
    public class InternalDefinition : Definition { public BuiltInParameter BuiltInParameter = BuiltInParameter.INVALID; }
    public class Units { }
    // Revit's own reading of a typed number, in the unit of the parameter it is for (`Kind` is that parameter here).
    public static class UnitFormatUtils
    {
        public static bool TryParse(Units units, object kind, string text, out double number)
        {
            var p = kind as Parameter; number = 0; if (p == null) return false;
            var was = p.Number; var read = p.SetValueString(text); number = read ? p.Number : 0; p.Number = was; return read;
        }
        public static string Format(Units units, object kind, double number, bool forEditing)
        {
            var p = (Parameter)kind; var was = p.Number; p.Number = number; var shown = p.AsValueString(); p.Number = was; return shown;
        }
    }
    public class Parameter
    {
        // `Late` is a number that shows only once Revit has regenerated, as a flow does.
        public bool Late; double _coming = double.NaN;
        public void Arrive() { if (!double.IsNaN(_coming)) Number = _coming; _coming = double.NaN; }
        // `Shown` is whether Properties shows it; `Twice` is Revit handing the very same one back twice.
        static long _made = 5000;
        public ElementId Id = new ElementId(++_made); public bool Shown = true, Twice;
        public Element Element; public Definition Definition; public StorageType StorageType;
        public bool IsReadOnly, IsShared; public Guid GUID;
        public string Text; public double Number; public ElementId Held = ElementId.InvalidElementId;
        // A number is held in feet-like units: one unit shown is `Unit` held. `Later` is what Revit does to it when it regenerates.
        public double Unit = 1; public int Decimals; public string Suffix = ""; public Func<double, double> Later;
        static readonly System.Globalization.CultureInfo Plain = System.Globalization.CultureInfo.InvariantCulture;
        public bool HasValue { get { return StorageType != StorageType.ElementId || Held != ElementId.InvalidElementId; } }
        public string AsString() { return Text; }
        public int AsInteger() { return (int)Number; }
        public double AsDouble() { return Number; }
        public ElementId AsElementId() { return Held; }
        public string AsValueString()
        {
            if (StorageType == StorageType.String) return null;
            if (StorageType == StorageType.ElementId) { var e = Element.Document.GetElement(Held); return e == null ? "" : e.Name; }
            return Math.Round(Number / Unit, Decimals).ToString("F" + Decimals, Plain) + Suffix;
        }
        public bool Set(string s) { Text = s; return true; }
        public bool Set(int n) { Number = n; return true; }
        public bool Set(double n) { Number = n; return true; }
        public bool Set(ElementId id) { Held = id; return true; }
        public bool SetValueString(string s)
        {
            double n;
            if (!double.TryParse((s ?? "").Trim().Split(' ')[0], System.Globalization.NumberStyles.Float, Plain, out n)) return false;
            if (Late) _coming = n * Unit; else Number = n * Unit;
            return true;
        }
        public void ClearValue() { throw new InvalidOperationException("This parameter cannot be cleared."); }
    }
    public class Category
    {
        public ElementId Id; public string Name;
        public static Category GetCategory(Document doc, BuiltInCategory which) { return new Category { Id = new ElementId(which), Name = which.ToString() }; }
    }
    public class Element
    {
        public ElementId Id; public Document Document; public string Name = ""; public Category Category; public bool IsValidObject = true;
        public string UniqueId { get { return "u-" + Id; } }
        public ElementId GroupId = ElementId.InvalidElementId;
        public ElementId TypeId = ElementId.InvalidElementId; public List<Parameter> Parameters = new List<Parameter>();
        public ElementId GetTypeId() { return TypeId; }
        public Parameter LookupParameter(string name) { return Parameters.FirstOrDefault(p => p.Definition.Name == name); }
        public IList<Parameter> GetParameters(string name) { return Parameters.Where(p => p.Definition.Name == name).SelectMany(p => p.Twice ? new[] { p, p } : new[] { p }).ToList(); }
        public IList<Parameter> GetOrderedParameters() { return Parameters.Where(p => p.Shown).ToList(); }
    }
    public class ElementType : Element { public string FamilyName = ""; }
    public class FamilySymbol : ElementType { }
    public class Material : Element { }
    public class Level : Element { }
    public class Phase : Element { }
    public class View : Element
    {
        public bool IsTemplate; public ElementId ViewTemplateId = ElementId.InvalidElementId; public List<ElementId> Rules = new List<ElementId>(), Free = new List<ElementId>();
        public ICollection<ElementId> GetTemplateParameterIds() { return Rules; } public ICollection<ElementId> GetNonControlledTemplateParameterIds() { return Free; }
    }
    public class ScheduleDefinition { public bool IsKeySchedule; public ElementId CategoryId; }
    public class ViewSchedule : View { public ScheduleDefinition Definition = new ScheduleDefinition(); public string KeyScheduleParameterName = ""; }

    public abstract class Filter { public abstract bool Takes(Element e); }
    public class ElementIsElementTypeFilter : Filter { private readonly bool _not; public ElementIsElementTypeFilter(bool inverted) { _not = inverted; } public override bool Takes(Element e) { return (e is ElementType) != _not; } }
    public class LogicalOrFilter : Filter { private readonly Filter _a, _b; public LogicalOrFilter(Filter a, Filter b) { _a = a; _b = b; } public override bool Takes(Element e) { return _a.Takes(e) || _b.Takes(e); } }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        private IEnumerable<Element> _from;
        public FilteredElementCollector(Document doc) { _from = doc.Model.Values.ToList(); }
        public FilteredElementCollector(Document doc, ElementId view) { _from = new List<Element>(); }
        public FilteredElementCollector OfClass(Type t) { _from = _from.Where(t.IsInstanceOfType); return this; }
        public FilteredElementCollector OfCategoryId(ElementId id) { _from = _from.Where(e => e.Category != null && e.Category.Id == id); return this; }
        public FilteredElementCollector WherePasses(Filter f) { _from = _from.Where(f.Takes); return this; }
        public FilteredElementCollector WhereElementIsElementType() { _from = _from.Where(e => e is ElementType); return this; }
        public FilteredElementCollector WhereElementIsNotElementType() { _from = _from.Where(e => !(e is ElementType)); return this; }
        public IEnumerator<Element> GetEnumerator() { return _from.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
    public class SubTransaction : IDisposable
    {
        public SubTransaction(Document doc) { }
        public TransactionStatus Start() { return TransactionStatus.Started; }
        public TransactionStatus Commit() { return TransactionStatus.Committed; }
        public TransactionStatus RollBack() { return TransactionStatus.RolledBack; }
        public void Dispose() { }
    }
    public class Document
    {
        public Dictionary<string, Element> Model = new Dictionary<string, Element>();
        public T Add<T>(long id, T one) where T : Element { one.Id = new ElementId(id); one.Document = this; Model[one.Id.ToString()] = one; return one; }
        public Element GetElement(ElementId id) { Element found; return id != null && Model.TryGetValue(id.ToString(), out found) ? found : null; }
        public Units GetUnits() { return new Units(); }
        public void Regenerate()
        {
            foreach (var p in Model.Values.SelectMany(e => e.Parameters)) p.Arrive();
            foreach (var p in Model.Values.SelectMany(e => e.Parameters).Where(p => p.Later != null)) p.Number = p.Later(p.Number);
        }
    }
}
namespace HeronNames.Stand.Electrical
{
    public class DistributionSysType : HeronNames.Stand.ElementType { }
}
"""

HARNESS = r"""
namespace HeronNames
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronNames.Stand;

    public static class Cards
    {
        static string Ids(IEnumerable<ElementId> all) { return string.Join(",", all.Select(id => id.ToString()).ToArray()); }

        public static object Write(Document doc, IList<Element> elements, string parameterName, string value, bool clear)
        {
#line 1 "write-element-parameters/fragment.cs"
//%write-element-parameters%
#line default
            return new { written, snapped = Ids(snapped), refused = Ids(refused), findings };
        }
        public static object Import(Document doc, IList<Element> elements, string csvPath, bool includeTypeParameters, string blankCells)
        {
#line 1 "import-parameter-values/fragment.cs"
//%import-parameter-values%
#line default
            return new { written = valuesWritten, rejected = valuesRejected, findings };
        }
    }

    public static class Program
    {
        static Parameter Of(Element on, string name, StorageType kind, BuiltInParameter which)
        {
            var p = new Parameter { Element = on, StorageType = kind, Definition = new InternalDefinition { Name = name, BuiltInParameter = which } };
            on.Parameters.Add(p);
            return p;
        }
        static object One(string card, string name, string value)
        {
            var doc = new Document();
            var panels = new Category { Id = new ElementId(BuiltInCategory.OST_Panels), Name = "Electrical Equipment" };
            var doors = new Category { Id = new ElementId(BuiltInCategory.OST_Doors), Name = "Doors" };
            doc.Add(10, new HeronNames.Stand.Electrical.DistributionSysType { Name = "120/208 Wye", FamilyName = "Distribution System" });
            doc.Add(11, new HeronNames.Stand.Electrical.DistributionSysType { Name = "480/277 Wye", FamilyName = "Distribution System" });
            doc.Add(12, new Phase { Name = "Existing" });
            doc.Add(13, new Phase { Name = "New Construction" });
            doc.Add(14, new FamilySymbol { Name = "Standard", FamilyName = "Single", Category = doors });
            doc.Add(15, new FamilySymbol { Name = "Standard", FamilyName = "Double", Category = doors });
            doc.Add(16, new FamilySymbol { Name = "Wide", FamilyName = "Double", Category = doors });
            // Called as a distribution system is, and never to be taken for one.
            doc.Add(17, new Material { Name = "480/277 Wye" });
            doc.Add(18, new Element { Name = "Zone A", Category = new Category { Id = new ElementId(BuiltInCategory.OST_VolumeOfInterest) } });

            var one = doc.Add(100, new Element { Name = "One", Category = panels });
            Of(one, "Distribution System", StorageType.ElementId, BuiltInParameter.RBS_FAMILY_CONTENT_DISTRIBUTION_SYSTEM);
            Of(one, "Phase Demolished", StorageType.ElementId, BuiltInParameter.PHASE_DEMOLISHED).Held = new ElementId(13L);
            Of(one, "Door Type", StorageType.ElementId, BuiltInParameter.INVALID).Held = new ElementId(16L);
            Of(one, "Scope Box", StorageType.ElementId, BuiltInParameter.VIEWER_VOLUME_OF_INTEREST_CROP);
            // The flow comes back off by less than it shows, as it did on Revit 2024.
            var flow = Of(one, "Flow", StorageType.Double, BuiltInParameter.INVALID);
            flow.Unit = 0.0353147; flow.Decimals = 1; flow.Suffix = " L/s"; flow.Later = n => n * (1 + 3e-6);
            var length = Of(one, "Length", StorageType.Double, BuiltInParameter.INVALID);
            length.Unit = 1 / 304.8; length.Suffix = " mm";
            // A size list of 25 mm steps.
            var size = Of(one, "Size", StorageType.Double, BuiltInParameter.INVALID);
            size.Unit = 1 / 304.8; size.Suffix = " mm"; size.Later = n => Math.Floor(n * 304.8 / 25) * 25 / 304.8;

            // Three whose typed number Revit reads in their own unit; the first shows it only once Revit has regenerated.
            foreach (var typed in new[] { "Late Flow", "Typed Size", "Typed Length" })
            {
                var p1 = Of(one, typed, StorageType.Double, BuiltInParameter.INVALID); p1.Definition.Kind = p1; p1.Unit = 1 / 304.8; p1.Suffix = " mm"; p1.Number = 90 / 304.8;
                p1.Late = typed == "Late Flow"; if (typed == "Typed Size") p1.Later = n => Math.Floor(n * 304.8 / 25) * 25 / 304.8;
            }
            // Two on views: held by the template of the view, and locked by Revit itself.
            var template = doc.Add(200, new View { Name = "Plans", IsTemplate = true });
            var plan = doc.Add(201, new View { Name = "Level 1", ViewTemplateId = template.Id });
            foreach (var kept in new[] { "Phase Filter", "Free One" })
            {
                var p2 = Of(plan, kept, StorageType.ElementId, BuiltInParameter.INVALID); p2.IsReadOnly = true; template.Rules.Add(p2.Id); if (kept == "Free One") template.Free.Add(p2.Id);
            }
            if (plan.LookupParameter(name) != null) one = plan;

            object said;
            if (card == "write") said = Cards.Write(doc, new List<Element> { one }, name, value, false);
            else
            {
                var path = Path.Combine(Path.GetTempPath(), "heron-names-" + Guid.NewGuid().ToString("N") + ".csv");
                File.WriteAllText(path, "ElementId," + name + "\n100," + value + "\n");
                try { said = Cards.Import(doc, new List<Element> { one }, path, false, "clear"); }
                finally { File.Delete(path); }
            }
            var p = one.LookupParameter(name);
            return new { said, held = p.StorageType == StorageType.ElementId ? p.Held.ToString() : Math.Round(p.Number / p.Unit, 3).ToString(System.Globalization.CultureInfo.InvariantCulture) };
        }

        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    object said;
                    try { said = One(one[0].GetString(), one[1].GetString(), one[2].GetString()); }
                    catch (Exception failure) { said = new { threw = failure.ToString() }; }
                    Console.WriteLine(JsonSerializer.Serialize(said));
                }
            return 0;
        }
    }
}
"""

ASKED = {
    "bare": ("Distribution System", "120/208 Wye"), "full": ("Distribution System", "Distribution System: 120/208 Wye"),
    "near": ("Distribution System", "120/280 Wye"), "not another kind": ("Distribution System", "480/277 Wye"),
    "phase": ("Phase Demolished", "Existing"), "none": ("Phase Demolished", "None"), "blank": ("Phase Demolished", ""),
    "scope box": ("Scope Box", "Zone A"),
    "several": ("Door Type", "Standard"), "one of several": ("Door Type", "Double: Standard"),
    "flow": ("Flow", "150 L/s"), "flow bare": ("Flow", "150"), "rounded": ("Length", "12.4"), "moved": ("Size", "130"),
}
CASES = dict(((card, name), (card,) + asked) for card in ("write", "import") for name, asked in ASKED.items())
# WRITE_ELEMENT_PARAMETERS alone, version 14 (row 5b-3155).
WRITTEN = {"late": ("Late Flow", "150 mm"), "typed": ("Typed Length", "412.4"), "typed and moved": ("Typed Size", "130"),
           "template": ("Phase Filter", "Show All"), "locked": ("Free One", "Show All")}
CASES.update(((("write", name), ("write",) + asked) for name, asked in WRITTEN.items()))


def build_and_run(tfm, work):
    text = STAND_INS + HARNESS
    for card in CARDS:
        text = text.replace("//%" + card + "%", raw(card))
    with io.open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as fh:
        fh.write(text)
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


def look(answers):
    for card in ("write", "import"):
        def got(name):
            return answers[(card, name)]

        def said(name):
            return " // ".join((got(name).get("said") or {}).get("findings") or [got(name).get("threw") or ""])

        def wrote(name):
            """Written, and not called wrong afterwards."""
            it = got(name).get("said") or {}
            return it.get("written") == 1 and not it.get("snapped") and not it.get("rejected")

        check(wrote("bare") and got("bare")["held"] == "10"
              and "taken as distribution system 'Distribution System: 120/208 Wye' (id 10)" in said("bare"),
              "%s: the name Properties shows is taken, and said - %r" % (card, got("bare")))
        check(wrote("full") and got("full")["held"] == "10" and "was taken as" not in said("full"),
              "%s: the full name is taken as before - %r" % (card, got("full")))
        check(got("near")["held"] == "-1" and "Near it: 'Distribution System: 120/208 Wye'" in said("near"),
              "%s: a name nothing has is refused, with the near ones - %r" % (card, got("near")))
        check(got("not another kind")["held"] == "11",
              "%s: an element of another kind with that name is never taken - %r" % (card, got("not another kind")))
        check(wrote("phase") and got("phase")["held"] == "12", "%s: a phase is taken by name - %r" % (card, got("phase")))
        check(wrote("scope box") and got("scope box")["held"] == "18",
              "%s: a scope box is taken by name - %r" % (card, got("scope box")))
        check(wrote("none") and got("none")["held"] == "-1", "%s: None empties it - %r" % (card, got("none")))
        check(got("blank")["held"] == "13" and not wrote("blank"),
              "%s: a blank does not empty a reference - %r" % (card, got("blank")))
        check(got("several")["held"] == "16" and "'Single: Standard' (id 14)" in said("several")
              and "'Double: Standard' (id 15)" in said("several"),
              "%s: a name two types share is refused, both named - %r" % (card, got("several")))
        check(got("one of several")["held"] == "15", "%s: one of them by its full name - %r" % (card, got("one of several")))
        check(wrote("flow") and wrote("flow bare"),
              "%s: 150 L/s that came back off by less than it shows is the value asked for - %r" % (card, got("flow")))
        check(wrote("rounded") and got("rounded")["held"] == "12.4",
              "%s: 12.4 shown as 12 is held as 12.4, and is not called wrong - %r" % (card, got("rounded")))
        moved = got("moved").get("said") or {}
        check((moved.get("snapped") == "100" or moved.get("rejected") == 1) and "125 mm" in said("moved"),
              "%s: 130 that Revit moved to 125 is still named - %r" % (card, got("moved")))

    late, typed, moved, template, locked = [answers[("write", name)] for name in WRITTEN]
    check(late["said"]["written"] == 1 and not late["said"]["snapped"] and late["held"] == "150",
          "a flow that shows the new number only after the regeneration is written, not snapped - %r" % late)
    check(typed["said"]["written"] == 1 and typed["held"] == "412.4", "412.4 shown as 412 is written - %r" % typed)
    check(moved["said"]["snapped"] == "100" and "125 mm" in str(moved["said"]), "130 moved to 125 is still named - %r" % moved)
    said = " // ".join(template["said"]["findings"])
    check(template["said"]["refused"] == "201" and 'held by their view template "Plans" (id 200)' in said and "READ-ONLY" not in said,
          "a value the view's template holds is said to be the template's, by name - %r" % template)
    said = " // ".join(locked["said"]["findings"])
    check("READ-ONLY" in said and "view template" not in said, "one the template leaves free is not said to be the template's - %r" % locked)


def main():
    print("A reference by the name shown, a number by its value (rows 5b-2952, 5b-2957 and 5b-3155)")
    begin, end = "// THE NAME AS PROPERTIES SHOWS IT", "var emptyWords ="
    blocks = [raw(card).split(begin)[-1].split(end)[0].replace("\r", "") if begin in raw(card) else card
              for card in CARDS + ("set-parameter-values-by-id",)]
    check(all("a blank does not empty it. Type None to empty it" in raw(card) for card in CARDS + ("set-parameter-values-by-id",)),
          "all three refuse a blank for a reference, and say what to type")
    check(len(set(blocks)) == 1, "the three cards that take a name look it up with the same text")
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-names-")
    try:
        answers = build_and_run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if check(answers is not None, "the cards' C# builds and answers every case (%s)" % tfm):
        look(answers)
    print()
    print("%d FAILED" % len(RUNNER.FAILURES) if RUNNER.FAILURES else "All passed.")
    return 1 if RUNNER.FAILURES else 0


if __name__ == "__main__":
    sys.exit(main())
