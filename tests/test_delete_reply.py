#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
What DELETE_ELEMENTS says when Revit refuses some of what it was asked for -
the card's own C#, run against a stand-in model.

    python tests/test_delete_reply.py

WHY THIS EXISTS
---------------
Two faults of one reply, issues #2144 (row 5b-2333) and #2149. Asked to delete
4 views on Revit 2024, Revit refused 1 and 13 elements went. The reply said
`alsoWent 9` beside "Also went 10", because the refused view was taken off the
count of what also went; and it gave Revit's raw error, line break, parameter
name and all, without saying the refused view was the active one. And row
5b-2298: 17 refusals in a family, "cannot be deleted", with nothing said about the
one reason Revit's own documentation gives for that. Whether it IS the reason for
those 17 is not known here.

HOW
---
The whole of `impl/any/fragment.cs` is compiled inside a method whose
parameters are its `needs`, the way `tools/check-fragments-compile.py` wraps a
fragment, against a small stand-in model written here: elements, what goes with
each, what Revit refuses and in which words, and a trial delete that is really
put back. No vendor type is named (`tools/check-structure.py`). Nothing here
is a second copy of the card's rules.

WHAT IT CANNOT SAY
------------------
What Revit itself refuses, and in which words on which release. The words used
here are the ones issue #2149 quotes, and the shape the newer .NET gives the
same message. A pass is NOT a proof: NEEDS REAL REVIT.

IT EXITS 3 WHEN .NET IS ABSENT, or cannot build here for a reason that is not
the C# (no package source, a full disk, a held file), and that is NOT a pass
(tests/README.md).
"""

import io
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FRAGMENT = os.path.join(ROOT, "brain", "fragments", "delete-elements", "impl", "any", "fragment.cs")
COULD_NOT_RUN = 3

FAILURES = []


def check(ok, what):
    print("  %s  %s" % ("ok  " if ok else "FAIL", what))
    if not ok:
        FAILURES.append(what)
    return ok


def _asked(what):
    """`dotnet <what>`, or None when dotnet cannot answer at all."""
    try:
        out = subprocess.check_output(["dotnet", what], stderr=subprocess.STDOUT)
    except Exception:                                      # noqa: BLE001
        return None
    return out.decode("utf-8", "replace")


def _majors(said, prefix=None):
    """The MAJOR version of every line dotnet listed."""
    out = set()
    for line in (said or "").splitlines():
        parts = line.split()
        if prefix:
            if not line.startswith(prefix):
                continue
            parts = parts[1:]
        try:
            out.add(int(parts[0].split(".")[0]))
        except (IndexError, ValueError):
            continue
    return sorted(out)


def _tfm():
    """The newest framework an installed SDK can build AND a runtime can run -
    tests/test_binding_note.py's rule, for the reasons it gives."""
    runtimes = _majors(_asked("--list-runtimes"), "Microsoft.NETCore.App")
    sdks = _majors(_asked("--list-sdks"))
    usable = [m for m in runtimes if sdks and m <= max(sdks)]
    return "net%d.0" % max(usable) if usable else None


STAND_INS = r"""
namespace HeronDelete.Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public enum BuiltInParameter { WALL_TOP_IS_ATTACHED, WALL_BOTTOM_IS_ATTACHED }
    public enum StorageType { Integer }

    public class ElementId
    {
        private readonly long _value;
        public ElementId(long value) { _value = value; }
        public override string ToString() { return _value.ToString(System.Globalization.CultureInfo.InvariantCulture); }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other)._value == _value; }
        public override int GetHashCode() { return _value.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }

    public class Category { public string Name { get; set; } }
    public class XYZ { public double X, Y, Z; }
    public class BoundingBoxXYZ { public XYZ Min = new XYZ(), Max = new XYZ(); }
    public class Parameter
    {
        public bool HasValue { get { return true; } }
        public StorageType StorageType { get { return StorageType.Integer; } }
        public int AsInteger() { return 0; }
    }

    public class Element
    {
        public ElementId Id { get; set; }
        public string Name { get; set; }
        public Category Category { get; set; }
        public bool IsValidObject { get { return true; } }
        public BoundingBoxXYZ get_BoundingBox(object view) { return null; }
        public Parameter get_Parameter(BuiltInParameter which) { return new Parameter(); }

        // What goes with it, and what Revit does when it is asked to go.
        public List<long> Takes = new List<long>();
        public string Refuses;
        public bool RemovesNothing;

        // A pin stops nothing here, as on Revit 2020 to 2025; 2026's refusal is `Refuses`.
        public string Pin;
        public bool Pinned { get { if (Pin == "unreadable") throw new InvalidOperationException("no"); return Pin == "yes"; } }
    }

    public class View : Element { }
    public class AppearanceAssetElement : Element { }
    public class GenericForm : Element { }
    public class RoofBase : Element { }
    public class Floor : Element { }
    public class Ceiling : Element { }
    public class Wall : Element { }
    public class SketchPlane : Element { }
    public class Sketch : Element { public SketchPlane SketchPlane { get; set; } }
    public class CurveElement : Element { public SketchPlane SketchPlane { get; set; } }

    public class Application { public string VersionNumber { get { return "2024"; } } }

    public class Document
    {
        public Dictionary<string, Element> Model = new Dictionary<string, Element>();
        public List<string> Asked = new List<string>();
        public string Front;
        public bool FrontUnreadable;
        public bool IsFamilyDocument { get; set; }
        public Application Application { get { return new Application(); } }

        public View ActiveView
        {
            get
            {
                if (FrontUnreadable) throw new InvalidOperationException("not now");
                return Front == null ? null : new View { Id = new ElementId(long.Parse(Front)) };
            }
        }

        public Element GetElement(ElementId id)
        {
            Element found;
            return Model.TryGetValue(id.ToString(), out found) ? found : null;
        }

        public void Regenerate() { }

        public ICollection<ElementId> Delete(ElementId id)
        {
            Asked.Add(id.ToString());
            Element going;
            if (!Model.TryGetValue(id.ToString(), out going))
                throw new ArgumentException("Element elementId not found in this Document.\r\nParameter name: elementId");
            if (going.Refuses != null) throw new Exception(going.Refuses);
            var went = new List<ElementId>();
            if (going.RemovesNothing) return went;
            foreach (var one in new[] { id }.Concat(going.Takes.Select(t => new ElementId(t))))
                if (Model.Remove(one.ToString())) went.Add(one);
            return went;
        }
    }

    public class SubTransaction : IDisposable
    {
        private readonly Document _doc;
        private Dictionary<string, Element> _was;
        public SubTransaction(Document doc) { _doc = doc; }
        public void Start() { _was = new Dictionary<string, Element>(_doc.Model); _doc.Asked.Add("trial"); }
        public void RollBack() { _doc.Model = _was; _doc.Asked.Add("put back"); }
        public void Dispose() { }
    }

    public class FilteredElementCollector : IEnumerable
    {
        private IEnumerable<Element> _from;
        public FilteredElementCollector(Document doc) { _from = doc.Model.Values.ToList(); }
        public FilteredElementCollector OfClass(Type type) { _from = _from.Where(type.IsInstanceOfType); return this; }
        public IEnumerator GetEnumerator() { return _from.GetEnumerator(); }
    }
}
"""

HARNESS = r"""
namespace HeronDelete
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronDelete.Stand;

    public static class Card
    {
        public static object Run(Document doc, IList<Element> elements, int expectedCount)
        {
#line 1 "delete-elements/fragment.cs"
%(card)s
#line default
            return new
            {
                deleted = deleted.Select(heronId => heronId.ToString()).ToArray(),
                askedFor = askedFor,
                alsoWent = alsoWent,
                refused = refused.Select(heronId => heronId.ToString()).ToArray(),
                refusedWhy = refusedWhy,
                deletedByCategory = deletedByCategory,
                countChecked = countChecked,
                alreadyWent = alreadyWent.Select(heronId => heronId.ToString()).ToArray(),
                // The model after it, and every delete Revit was asked for.
                left = doc.Model.Keys.ToArray(),
                sent = doc.Asked.ToArray(),
            };
        }
    }

    public static class Program
    {
        private static Element Make(JsonElement one)
        {
            Element made;
            switch (one.GetProperty("kind").GetString())
            {
                case "View": made = new View(); break;
                case "Form": made = new GenericForm(); break;
                case "Sketch": made = new Sketch(); break;
                case "SketchPlane": made = new SketchPlane(); break;
                case "Asset": made = new AppearanceAssetElement(); break;
                default: made = new Element(); break;
            }
            made.Id = new ElementId(one.GetProperty("id").GetInt64());
            made.Name = one.GetProperty("name").GetString();
            var category = one.GetProperty("category").GetString();
            if (category != null) made.Category = new Category { Name = category };
            made.Takes = one.GetProperty("takes").EnumerateArray().Select(t => t.GetInt64()).ToList();
            made.Refuses = one.GetProperty("refuses").GetString();
            made.RemovesNothing = one.GetProperty("removesNothing").GetBoolean();
            made.Pin = one.GetProperty("pin").GetString();
            return made;
        }

        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
            {
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    var doc = new Document
                    {
                        IsFamilyDocument = one.GetProperty("family").GetBoolean(),
                        Front = one.GetProperty("front").GetString(),
                        FrontUnreadable = one.GetProperty("frontUnreadable").GetBoolean(),
                    };
                    foreach (var element in one.GetProperty("model").EnumerateArray())
                    {
                        var made = Make(element);
                        doc.Model[made.Id.ToString()] = made;
                    }
                    // An id the model does not hold is handed in as an element that has gone since.
                    var asked = one.GetProperty("ask").EnumerateArray().Select(a => a.GetInt64())
                        .Select(a => doc.GetElement(new ElementId(a)) ?? new Element { Id = new ElementId(a) }).ToList();
                    object said;
                    try { said = Card.Run(doc, asked, one.GetProperty("expectedCount").GetInt32()); }
                    catch (Exception failure) { said = new { threw = failure.ToString() }; }
                    Console.WriteLine(JsonSerializer.Serialize(said));
                }
            }
            return 0;
        }
    }
}
"""

PROJECT = """<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>%s</TargetFramework>
    <LangVersion>latest</LangVersion>
    <AssemblyName>HeronDelete</AssemblyName>
    <NoWarn>CS0168;CS0219</NoWarn>
  </PropertyGroup>
</Project>
"""

# Issue #2149's words, as Revit 2020 to 2024 gives them, and the shape the
# newer .NET gives the same message on 2025 and later.
OLD_WORDS = "ElementId cannot be deleted.\r\nParameter name: elementId"
NEW_WORDS = "ElementId cannot be deleted. (Parameter 'elementId')"
# MADE UP, not seen: the same message as a Revit in another language may give
# it. Only the code's own name for the value is the same.
FRENCH_WORDS = "Impossible de supprimer cet identifiant.\r\nNom du param\u00e8tre : elementId"
FAILURE_WORDS = "The document is in failure mode."


class CouldNotBuild(Exception):
    """.NET could not build here, and said nothing against the C#."""


def against_the_code(built):
    """Did the build fail on the C# - a CSnnnn error - rather than on this PC?"""
    return re.search(r"\bCS\d{4}\b", "\n".join(l for l in built.splitlines() if "warning CS" not in l)) is not None


def element(number, kind="Element", name=None, category="Views", takes=(), refuses=None, nothing=False, pin=None):
    return {"id": number, "kind": kind, "name": name or "%s %d" % (kind, number), "category": category,
            "takes": list(takes), "refuses": refuses, "removesNothing": nothing, "pin": pin}


def four_views(words=OLD_WORDS):
    """The issue's case: 4 asked for, 1 refused, 10 more go with the other 3."""
    extras = [element(n, name="extra %d" % n, category="Sun Path") for n in range(10, 20)]
    return [element(1, "View", "Level 1", refuses=words),
            element(2, "View", "Level 2", takes=range(10, 14)),
            element(3, "View", "Level 3", takes=range(14, 18)),
            element(4, "View", "Level 4", takes=range(18, 20))] + extras


def two_walls(pin):
    """Two walls asked for, a door that goes with the first; the second wall and the door may be pinned."""
    return [element(1, name="Wall A", category="Walls", takes=[3]), element(2, name="Wall B", category="Walls", pin=pin),
            element(3, name="Door A", category="Doors", pin=pin)]


def case(model, ask, count=-1, front=None, family=False, unreadable=False):
    return {"model": model, "ask": list(ask), "expectedCount": count,
            "front": None if front is None else str(front), "family": family,
            "frontUnreadable": unreadable}


# Every name the card declares at its top level is a line of every reply, so a new
# one is a new line for the modeller: these are version 7's, and no more.
TOP_LEVEL = """
askedFor deleted refused refusedWhy refusedReasons alreadyWent attachedBefore detachedWalls
wallsNote deletedWhat deletedByCategory readBeforeDelete askedIds askedForms hostBoxes isAttached
candidates countChecked deleteNow alsoWent
""".split()


CASES = {
    "issue": case(four_views(), (1, 2, 3, 4), front=1),
    "count met": case(four_views(), (1, 2, 3, 4), count=13, front=1),
    "count differs": case(four_views(), (1, 2, 3, 4), count=5, front=1),
    "not in front": case(four_views(NEW_WORDS), (1, 2, 3, 4), front=2 + 100),
    "front unreadable": case(four_views(), (1, 2, 3, 4), front=1, unreadable=True),
    "none refused": case([element(1, takes=[5]), element(2), element(5)], (1, 2), front=9),
    "all refused": case([element(1, refuses=OLD_WORDS), element(2, refuses=OLD_WORDS)], (1, 2)),
    "one took another": case([element(1, takes=[2, 3]), element(2), element(3), element(4, refuses=OLD_WORDS)],
                             (1, 2, 4)),
    "a form": case([element(1, "Form", category="Generic Models", takes=[2, 3]),
                    element(2, "Sketch", category="<Sketch>"), element(3, "SketchPlane", category=None),
                    element(4, refuses=OLD_WORDS)], (1, 4), family=True),
    "family": case([element(1, "Asset", "Default", None, refuses=OLD_WORDS),
                    element(2, "Asset", "Glass", None, refuses=OLD_WORDS), element(3)], (1, 2, 3), family=True),
    "family count differs": case([element(1, "Asset", "Default", None, refuses=OLD_WORDS), element(3)], (1, 3),
                                 count=2, family=True),
    "family front": case([element(1, "View", "Front", refuses=OLD_WORDS), element(3)], (1, 3), front=1,
                         family=True),
    "family other words": case([element(1, refuses=FAILURE_WORDS), element(2, nothing=True),
                                element(3)], (1, 2, 3, 99), family=True),
    "front, removes nothing": case([element(1, "View", "Front", nothing=True), element(2)], (1, 2), front=1),
    "front, other words": case([element(1, "View", "Front", refuses=FAILURE_WORDS), element(2)], (1, 2), front=1),
    "front, in French": case(four_views(FRENCH_WORDS), (1, 2, 3, 4), front=1),
    "family, in French": case([element(1, "Asset", "Default", None, refuses=FRENCH_WORDS), element(2)], (1, 2),
                              family=True),
    "family, went later": case([element(1, refuses=OLD_WORDS), element(2, takes=[1]), element(3)], (1, 2, 3),
                               family=True),
    "front, went later": case([element(1, "View", "Front", refuses=OLD_WORDS), element(2, takes=[1])], (1, 2),
                              front=1),
    "front goes, count differs": case(four_views(), (2, 3, 4), count=5, front=2),
    "asked twice": case([element(1, takes=[3]), element(2), element(3)], (1, 1, 2)),
    "many more go": case([element(1, takes=range(100, 145), category="Air Terminals")]
                         + [element(n, category="Air Terminals") for n in range(100, 145)]
                         + [element(n, refuses=OLD_WORDS) for n in range(200, 225)],
                         [1] + list(range(200, 225)), count=5),
    "many refused": case([element(n, refuses=OLD_WORDS) for n in range(200, 225)] + [element(1)],
                         [1] + list(range(200, 225))),
    "nothing handed in": case([element(1)], ()),
    "nothing, a count": case([element(1)], (), count=1),
    "removes nothing": case([element(1, nothing=True), element(2)], (1, 2)),
    "own words": case([element(1, refuses="The document is in failure mode:\r\n  an operation has failed."),
                       element(2)], (1, 2)),
    "gone since": case([element(2)], (1, 2)),
    "no words": case([element(1, refuses=""), element(2)], (1, 2)),
    "pinned": case(two_walls("yes"), (1, 2)),
    "not pinned": case(two_walls(None), (1, 2)),
    "pinned, count differs": case(two_walls("yes"), (1, 2), count=1),
    "not pinned, count differs": case(two_walls(None), (1, 2), count=1),
    "pinned and refused": case([element(1, category="Walls", pin="yes", refuses="Unpin it first."), element(2)], (1, 2)),
    "pinned and refused, count differs": case([element(1, pin="yes", refuses="Unpin it first."), element(2)],
                                              (1, 2), count=2),
    "many pinned": case([element(n, pin="yes") for n in range(1, 15)], range(1, 15)),
    "many pinned, count differs": case([element(n, pin="yes") for n in range(1, 15)], range(1, 15), count=1),
    "pin unreadable": case([element(1, pin="unreadable"), element(2)], (1, 2)),
}


def run_card(card, cases, tfm, work):
    """{label: what the card left behind} for the C# at `card`, or None when it does not build."""
    text = io.open(card, encoding="utf-8").read()
    os.makedirs(work, exist_ok=True)
    with io.open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as fh:
        fh.write(STAND_INS + HARNESS.replace("%(card)s", text))
    with io.open(os.path.join(work, "HeronDelete.csproj"), "w", encoding="utf-8") as fh:
        fh.write(PROJECT % tfm)
    with io.open(os.path.join(work, "cases.json"), "w", encoding="utf-8") as fh:
        json.dump(list(cases.values()), fh)
    out = os.path.join(work, "out")
    built = subprocess.run(["dotnet", "build", work, "-o", out, "--nologo", "-v", "q"],
                           stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    if built.returncode != 0:
        words = (built.stdout or b"").decode("utf-8", "replace")
        for line in words.splitlines()[-25:]:
            print("    %s" % line)
        if not against_the_code(words):
            raise CouldNotBuild()
        return None
    ran = subprocess.run(["dotnet", os.path.join(out, "HeronDelete.dll"), os.path.join(work, "cases.json")],
                         stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    lines = (ran.stdout or b"").decode("utf-8", "replace").splitlines()
    if ran.returncode != 0 or len(lines) != len(cases):
        print("\n".join("    " + line for line in lines[-25:]))
        return None
    return dict(zip(cases, [json.loads(line) for line in lines]))


def also_said(answer):
    """The number the sentence gives for what also went."""
    found = re.search(r"Also went (\d+)", answer["deletedByCategory"])
    if found:
        return int(found.group(1))
    return 0


def raw(text):
    """What must never be read by a modeller: a line break, or the code's own name for a value."""
    return "\r" in text or "\n" in text or "Parameter" in text or re.search(r"\belementId\b", text)


def main():
    print("What DELETE_ELEMENTS says when Revit refuses some - its own C#, on a stand-in model")
    tfm = _tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND")
        print("  a runtime can run. Linux: apt-get install -y dotnet-sdk-10.0")
        return COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-delete-reply-")
    try:
        said = run_card(FRAGMENT, CASES, tfm, work)
    except CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if not check(said is not None, "the card's C# builds and answers every case (%s)" % tfm):
        return 1
    for label, answer in said.items():
        check("threw" not in answer, "%s: it does not throw%s" % (label, answer.get("threw", "")[:300]))
    check(against_the_code("fragment.cs(9,1): error CS0103: no such name")
          and not against_the_code("error NU1301: no package source\nfragment.cs(9,1): warning CS0168: not used"),
          "a build that failed on the C# is told from one this PC could not do")
    if FAILURES:
        return 1

    declared = re.findall(r"^(?!return\b|using\b|throw\b)[A-Za-z][\w<>,\[\] ]*? (\w+) = ",
                          io.open(FRAGMENT, encoding="utf-8").read(), re.M)
    check(sorted(declared) == sorted(TOP_LEVEL), "no reply gains a line: no new name at the card's top level%s"
          % "".join(" " + name for name in sorted(set(declared) - set(TOP_LEVEL))))

    print("\nWhat goes, and what is refused")
    issue = said["issue"]
    everything = set(str(n) for n in list(range(2, 5)) + list(range(10, 20)))
    check(set(issue["deleted"]) == everything and issue["left"] == ["1"] and issue["refused"] == ["1"],
          "the three other views go with their ten, and only the refused one is left")
    differs = said["count differs"]
    check(differs["deleted"] == [] and len(differs["left"]) == 14
          and differs["refused"] == ["1", "2", "3", "4"] and differs["alsoWent"] == 0,
          "a count that differs deletes nothing and refuses every id asked for")
    elsewhere = said["front goes, count differs"]
    check(all(one["refusedWhy"].startswith("STOPPED BEFORE THE DELETE - NOTHING HAS BEEN DELETED.")
              for one in (differs, elsewhere)), "and its words still open with STOPPED")
    check(elsewhere["refusedWhy"].endswith("ask again, with expectedCount=13"),
          "and give the count to ask again with, when no active view was left out of it")
    many = said["many more go"]["refusedWhy"]
    print("  " + many)
    check(many.count("Air Terminals 46") == 1 and "45 more than the 26 asked for would go: 100, 101" in many
          and "119 and 25 more." in many and "120" not in many.split("would go: ")[1].split(".")[0],
          "a stop names the first twenty of what else would go, and how many more (row 5b-2455)")
    check("25 asked for would NOT go" in many and "219 and 5 more." in many and "220" not in many,
          "    and the first twenty Revit refused")
    refusals = said["many refused"]
    check(refusals["refusedWhy"].count("What Revit said") <= 20 and "219" in refusals["refusedWhy"]
          and "; and 5 more - every id is in refused." in refusals["refusedWhy"]
          and "220" not in refusals["refusedWhy"] and len(refusals["refused"]) == 25,
          "    and a delete that ran names twenty refusals, with every id in `refused`")
    met = said["count met"]
    check(set(met["deleted"]) == everything and "13" in met["countChecked"],
          "a count that is met deletes exactly the same")
    # The trial's own four, then a trial and a delete of each: nothing is asked of Revit twice over.
    each = [step for n in "1234" for step in ("trial", n, "put back", n)]
    check(issue["sent"] == each and met["sent"] == ["trial", "1", "2", "3", "4", "put back"] + each
          and differs["sent"] == ["trial", "1", "2", "3", "4", "put back"],
          "Revit is asked for the same deletes, in the same order, as version 7")

    check([label for label in CASES if said[label]["alreadyWent"]] == ["one took another", "asked twice"]
          and said["one took another"]["alreadyWent"] == ["2"] and said["asked twice"]["alreadyWent"] == ["1"],
          "one that went with another, or was asked for twice, is in alreadyWent - and nothing else is")
    twice = said["asked twice"]
    check(twice["deleted"] == ["1", "3", "2"] and twice["refused"] == [] and twice["refusedWhy"] == "",
          "one asked for twice goes once and is not refused")
    for label in ("nothing handed in", "nothing, a count"):
        none = said[label]
        check(none["deleted"] == [] and none["left"] == ["1"] and none["alsoWent"] == 0 and none["askedFor"] == 0
              and none["refusedWhy"].startswith("STOPPED") == (label == "nothing, a count"),
              "%s: nothing goes" % label)
    later = said["family, went later"]
    check(later["refused"] == ["1"] and sorted(later["deleted"]) == ["1", "2", "3"],
          "one refused at its turn that goes with a later one is in both, as in version 7")

    print("\nalsoWent (issue #2144)")
    check(issue["alsoWent"] == 10, "4 asked for, 1 refused, 13 gone: alsoWent is 10 (read %s)" % issue["alsoWent"])
    for label, answer in said.items():
        # Counted here from the ids themselves, not from the rows both numbers come from.
        more = len(set(answer["deleted"]) - set(str(n) for n in CASES[label]["ask"]))
        check(answer["alsoWent"] == more and also_said(answer) == more,
              "%s: %d went that nobody asked for - alsoWent %s, the sentence %s"
              % (label, more, answer["alsoWent"], also_said(answer)))

    print("\nThe active view (issue #2149)")
    for label in ("issue", "count met"):
        why = said[label]["refusedWhy"]
        check("active view" in why and "pen another view first" in why,
              "%s: it says it is the active view, and to open another view first" % label)
        check("ElementId cannot be deleted" in why, "%s: and what Revit said is kept beside it" % label)
    check("1 is the active view" in differs["refusedWhy"] and "may be why" in differs["refusedWhy"]
          and "open another view" in differs["refusedWhy"], "a count that differs says it too, as what may be why")
    check("expectedCount=" not in differs["refusedWhy"] and "do not ask again with 13" in differs["refusedWhy"]
          and "count again" in differs["refusedWhy"],
          "and does not offer 13, counted without that view, to ask again with")
    check("active view" not in elsewhere["refusedWhy"], "an active view Revit would take is not spoken of")
    sure = "Revit does not delete that one"
    check(all(sure in said[label]["refusedWhy"] for label in ("issue", "count met", "front, in French")),
          "it is given as the reason where Revit said this one cannot be deleted, in another language too")
    for label, words in (("front, removes nothing", "Revit removed nothing"),
                         ("front, other words", "The document is in failure mode")):
        why = said[label]["refusedWhy"]
        check(sure not in why and "also the active view" in why and "may be why" in why
              and 0 <= why.find(words) < why.find("active view"),
              "%s: Revit's words come first, and the view is only what may be why" % label)
    check("active view" not in said["front, went later"]["refusedWhy"],
          "nothing is said of the view when it went after all, with a later one")
    for label in ("not in front", "front unreadable", "all refused"):
        why = said[label]["refusedWhy"]
        check("active view" not in why and "ElementId cannot be deleted" in why,
              "%s: no reason is claimed that is not known - Revit's words stand" % label)

    print("\nRevit's words, made readable")
    for label, answer in said.items():
        check(not raw(answer["refusedWhy"]), "%s: no line break and no parameter name" % label)
    check("identifiant" in said["front, in French"]["refusedWhy"]
          and "param\u00e8tre" not in said["front, in French"]["refusedWhy"],
          "another language's words are kept, without its line for the parameter")
    check("The document is in failure mode: an operation has failed" in said["own words"]["refusedWhy"],
          "a message of two lines is said whole, on one")
    check("Element not found in this Document" in said["gone since"]["refusedWhy"],
          "an element gone since keeps the rest of Revit's words")
    check("Revit removed nothing" in said["removes nothing"]["refusedWhy"], "a delete that removed nothing says so")
    check("Revit gave no reason" in said["no words"]["refusedWhy"], "a refusal with no words says there were none")
    check('Views "Level 1"' in said["not in front"]["refusedWhy"], "each refused id is named, with its category")
    check(said["none refused"]["refusedWhy"] == "", "and nothing is said when nothing was refused")

    print("\nA family (row 5b-2298)")
    rule = "family's template"
    for label in ("family", "a form", "family, in French"):
        why = said[label]["refusedWhy"]
        check(why.count(rule) == 1 and "may be why" in why,
              "%s: Revit's rule for what came with the template is said once, as what may be why" % label)
    check(all(rule not in said[label]["refusedWhy"] for label in ("family other words", "family count differs",
                                                                "family, went later")),
          "and not for one that went after all, nor where Revit said something else, or its words were not read")
    check('AppearanceAssetElement "Glass"' in said["family"]["refusedWhy"],
          "an element with no category is named by its kind")
    check(all(rule not in said[label]["refusedWhy"] for label in ("issue", "all refused", "family front")),
          "never in a project, nor where the active view already explains it")

    print("\nWhat is pinned (row 5b-2359, issue #2249)")
    pinned = said["pinned"]
    check("PINNED: 2 of the 3 deleted - Walls \"Wall B\" (id 2), Doors \"Door A\" (id 3, went with 1)."
          in pinned["deletedByCategory"], "counted and named, asked for or not, those asked for first - %r"
          % pinned["deletedByCategory"])
    check("PINNED: 2 of the 3 that would go - Doors \"Door A\" (id 3), Walls \"Wall B\" (id 2)."
          in said["pinned, count differs"]["refusedWhy"], "and in the stop, before anything goes")
    check(said["pinned, count differs"]["refusedWhy"].endswith("ask again, with expectedCount=3"),
          "which still ends with the count to ask again with")
    # NOTHING ABOUT WHAT IS DELETED MAY MOVE: the same model with no pin in it.
    for label in ("pinned", "pinned, count differs"):
        with_pins, without = said[label], said["not " + label]
        check(all(with_pins[key] == without[key] for key in
                  ("deleted", "left", "sent", "refused", "alsoWent", "askedFor", "alreadyWent", "countChecked")),
              "%s: Revit is asked for the same deletes, and the same goes, as with nothing pinned" % label)
    check(pinned["refused"] == [] and pinned["left"] == [], "a pinned element is not refused by Heron")
    check('1 (Walls "Element 1", pinned): Unpin it first' in said["pinned and refused"]["refusedWhy"]
          and "PINNED" not in said["pinned and refused"]["deletedByCategory"],
          "one Revit refuses is said to be pinned beside its id, and is not among the deleted")
    check("refused them: 1 (pinned)." in said["pinned and refused, count differs"]["refusedWhy"],
          "and in the stop as well")
    for label, field in (("many pinned", "deletedByCategory"), ("many pinned, count differs", "refusedWhy")):
        check("PINNED: 14 of the 14" in said[label][field] and '"Element 10" (id 10) and 4 more.' in said[label][field]
              and '"Element 11"' not in said[label][field], "%s: ten are named, the rest counted" % label)
    check("Whether 1 of them were pinned could not be read." in said["pin unreadable"]["deletedByCategory"],
          "a pin that cannot be read is said, never taken as none")
    named = {label for label, one in CASES.items() if any(e["pin"] for e in one["model"])}
    check(all("inned" not in answer["deletedByCategory"] + answer["refusedWhy"].replace("Unpin", "")
              for label, answer in said.items() if label not in named and label != "gone since"),
          "and not a word about pins where nothing is pinned")

    print()
    if FAILURES:
        print("%d FAILED" % len(FAILURES))
        return 1
    print("All passed.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
