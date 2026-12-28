#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Nine small answers say what is so: a word a tool does not know is refused, a family
that will not load is put down to its release only when that is the reason, a set
that is so already is not written, and no line claims what nobody looked at.

    python tests/test_small_answers_say_what_is.py             # this repository
    python tests/test_small_answers_say_what_is.py <folder>    # another copy of it

WHY THIS EXISTS
---------------
Rows 5b-2592 and 5b-2594 to 5b-2599, seen on Revit 2024 in the runs of 2026-12-27.
Each answer was wrong in its words over work that was right or was not done, and a
chat goes by the words. (Row 5b-2593 is in tests/test_replace_material_core.py.)

HOW, AND WHAT IT CANNOT SAY
---------------------------
LOAD_FAMILY, UPDATE_SAVED_SET and SELECT_OPENINGS are compiled whole against a small
stand-in and run. The other cards are read as text, comments out. The word an answer
ends on - REFUSED, NOTHING CHANGED - is worked out by the server's own rule on each
card's real contract. What Revit does is NEEDS-CHECKING Group UV. Exits 3 when .NET
is absent or cannot build here and the rest passed, which is NOT a pass.
"""

import ast
import importlib.util
import io
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile

import yaml

HERE = os.path.dirname(os.path.abspath(__file__))
SPEC = importlib.util.spec_from_file_location("delete_reply", os.path.join(HERE, "test_delete_reply.py"))
RUNNER = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(RUNNER)
check = RUNNER.check

HERON = os.path.dirname(HERE)
ROOT = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else HERON
for folder in ("brain", os.path.join("mcp", "server"), os.path.join("mcp", "client")):
    sys.path.insert(0, os.path.join(HERON, folder))


def the_rules():
    """
    `kept_nothing` and `read_refusal`, READ out of heron_server_core and not imported:
    that file needs the MCP SDK, which CI's sweep does not install.
    """
    path = os.path.join(HERON, "mcp", "server", "heron_server_core.py")
    with io.open(path, encoding="utf-8") as handle:
        tree = ast.parse(handle.read())
    wanted = ("NOTHING_CHANGED", "REFUSED", "kept_nothing", "read_refusal", "_by_its_results",
              "_refused_beside_its_state", "_own_no")
    body = [node for node in tree.body
            if getattr(node, "name", None) in wanted
            or (isinstance(node, ast.Assign) and any(getattr(one, "id", None) in wanted for one in node.targets))]
    names = {"os": os, "sys": sys}
    exec(compile(ast.Module(body=body, type_ignores=[]), path, "exec"), names)
    return names["kept_nothing"], names["read_refusal"]


KEPT_NOTHING, READ_REFUSAL = the_rules()

STAND_INS = r"""
namespace Stand
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;

    public enum BuiltInCategory { OST_ShaftOpening = -1, OST_FloorOpening = -2, OST_SWallRectOpening = -3, OST_ArcWallRectOpening = -4,
        OST_RoofOpening = -5, OST_CeilingOpening = -6, OST_ColumnOpening = -7, OST_StructuralFramingOpening = -8 }
    public class ElementId
    {
        public static readonly ElementId InvalidElementId = new ElementId(-99);
        readonly long _value;
        public ElementId(long value) { _value = value; }
        public ElementId(BuiltInCategory value) { _value = (long)value; }
        public override string ToString() { return _value.ToString(); }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other)._value == _value; }
        public override int GetHashCode() { return _value.GetHashCode(); }
        public static bool operator ==(ElementId a, ElementId b) { return ReferenceEquals(a, b) || (!ReferenceEquals(a, null) && a.Equals(b)); }
        public static bool operator !=(ElementId a, ElementId b) { return !(a == b); }
    }
    public class Category
    {
        public ElementId Id; public string Name;
        // Revit has no category to hand back for some kinds until the model holds one.
        public static readonly Dictionary<BuiltInCategory, string> Known = new Dictionary<BuiltInCategory, string> {
            { BuiltInCategory.OST_ShaftOpening, "Shaft Openings" }, { BuiltInCategory.OST_RoofOpening, "Roof opening cut" } };
        public static Category GetCategory(Document doc, BuiltInCategory kind)
        { return Known.ContainsKey(kind) ? new Category { Id = new ElementId(kind), Name = Known[kind] } : null; }
    }
    public class Element
    {
        public ElementId Id; public string Name = ""; public Category Category; public bool IsValidObject = true;
        public ElementId GetTypeId() { return ElementId.InvalidElementId; }
    }
    public class View : Element { }
    public class RevitLinkInstance : Element { public Document GetLinkDocument() { return null; } }
    public class Color { public bool IsValid = true; public byte Red, Green, Blue; }
    public class Material : Element { public Color Color = new Color(); public string Transparency = "", Shininess = "", Smoothness = "", AppearanceAssetId = ""; }
    public class Family : Element { public List<ElementId> Types = new List<ElementId>(); public IEnumerable<ElementId> GetFamilySymbolIds() { return Types; } }
    public interface IFamilyLoadOptions { }
    public class FilterElement : Element { }
    public class SelectionFilterElement : FilterElement
    {
        public List<ElementId> Held = new List<ElementId>(); public static int Writes; public Document Doc;
        public static SelectionFilterElement Create(Document doc, string name)
        { var made = new SelectionFilterElement { Id = new ElementId(900), Name = name, Doc = doc }; doc.Model.Add(made); return made; }
        public void SetElementIds(ICollection<ElementId> ids) { Writes++; Held = ids.ToList(); }
        public ICollection<ElementId> GetElementIds() { return Held.ToList(); }
    }
    public class SubTransaction : IDisposable
    {
        bool _on, _ended; public SubTransaction(Document doc) { }
        public void Start() { _on = true; } public void Commit() { _ended = true; } public void RollBack() { _ended = true; }
        public bool HasStarted() { return _on; } public bool HasEnded() { return _ended; } public void Dispose() { }
    }
    public class ElementMulticategoryFilter { public HashSet<string> Ids; public ElementMulticategoryFilter(ICollection<BuiltInCategory> kinds)
        { Ids = new HashSet<string>(kinds.Select(k => new ElementId(k).ToString())); } }
    public class FilteredElementCollector : IEnumerable<Element>
    {
        IEnumerable<Element> _all;
        public FilteredElementCollector(Document doc) { _all = doc.Model; }
        public FilteredElementCollector(Document doc, ElementId view) { _all = doc.Model; }
        public FilteredElementCollector OfClass(Type kind) { _all = _all.Where(e => kind.IsInstanceOfType(e)).ToList(); return this; }
        public FilteredElementCollector WhereElementIsNotElementType() { return this; }
        public FilteredElementCollector WherePasses(ElementMulticategoryFilter filter)
        { _all = _all.Where(e => e.Category != null && filter.Ids.Contains(e.Category.Id.ToString())).ToList(); return this; }
        public int GetElementCount() { return _all.Count(); }
        public IEnumerator<Element> GetEnumerator() { return _all.ToList().GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
    public class Application { public string VersionNumber = "2024"; public List<Document> Documents = new List<Document>(); }
    public class Document
    {
        public List<Element> Model = new List<Element>(); public Application Application = new Application();
        public bool IsFamilyDocument, IsLinked, IsModified; public string PathName = "", Title = "Model"; public Family OwnerFamily;
        public Element GetElement(ElementId id) { return Model.FirstOrDefault(e => e.Id == id); }
        public void Delete(ElementId id) { Model.RemoveAll(e => e.Id == id); }
        public bool Loads; public int Asked;
        public bool LoadFamily(string path, out Family family)
        { Asked++; family = Loads ? new Family { Id = new ElementId(50), Name = "Valve" } : null; return Loads; }
        public bool LoadFamily(string path, IFamilyLoadOptions options, out Family family) { return LoadFamily(path, out family); }
    }
    public class BasicFileInfo
    {
        public static string SavedIn;   // null: Revit cannot read the file's own notes
        public string Format; public bool IsSavedInLaterVersion;
        public static BasicFileInfo Extract(string path)
        {
            if (SavedIn == null) throw new InvalidOperationException("The file is a newer format file.");
            return new BasicFileInfo { Format = SavedIn, IsSavedInLaterVersion = int.Parse(SavedIn) > 2024 };
        }
    }
}
"""

HARNESS = r"""
namespace Cards
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using Stand;

    public static class Program
    {
        static object Load(Document doc, string familyPath, bool reload, bool overwriteValues, Func<bool, IFamilyLoadOptions> familyLoadOptions)
        {
//%load-family%
            return new { refused = refused ?? "", created = created == null ? "" : created.ToString(), asked = doc.Asked };
        }

        static object Set(Document doc, IList<Element> elements, string setName, string mode)
        {
//%update-saved-set%
            return new { setSize, changed, missing, deleted, refused, filterId = filterId.ToString(), findings, writes = SelectionFilterElement.Writes };
        }

        static object Openings(Document doc, View inViewOnly, bool includeLinks)
        {
//%select-openings%
            return new { byKind, found, left = string.Join(" ", openingCategories is System.Collections.IEnumerable
                ? ((System.Collections.IEnumerable)(object)openingCategories).Cast<object>().Select(o => o.ToString()) : new string[0]) };
        }

        public static int Main(string[] args)
        {
            var said = new Dictionary<string, object>();
            foreach (var saved in new[] { "2026", "2022", null })
            {
                BasicFileInfo.SavedIn = saved;
                said["load " + (saved ?? "unread")] = Load(new Document(), args[0], false, false, null);
            }
            BasicFileInfo.SavedIn = "2022";
            said["load fine"] = Load(new Document { Loads = true }, args[0], false, false, null);

            Func<string, int[], object> set = (mode, ids) =>
            {
                var doc = new Document();
                var things = Enumerable.Range(1, 4).Select(n => new Element { Id = new ElementId(n) }).ToList();
                doc.Model.AddRange(things);
                if (mode != "create") doc.Model.Add(new SelectionFilterElement { Id = new ElementId(900), Name = "Risers",
                    Held = new List<ElementId> { new ElementId(1), new ElementId(2) } });
                SelectionFilterElement.Writes = 0;
                return Set(doc, ids.Select(n => things[n - 1]).ToList(), "Risers", mode);
            };
            said["add held"] = set("add", new[] { 1 });
            said["add new"] = set("add", new[] { 1, 3 });
            said["remove absent"] = set("remove", new[] { 4 });
            said["replace same"] = set("replace", new[] { 2, 1 });
            said["replace other"] = set("replace", new[] { 3 });
            said["create"] = set("create", new[] { 1, 2 });

            var building = new Document();
            foreach (var kind in new[] { BuiltInCategory.OST_ShaftOpening, BuiltInCategory.OST_FloorOpening, BuiltInCategory.OST_FloorOpening })
                building.Model.Add(new Element { Id = new ElementId(building.Model.Count + 1),
                    Category = new Category { Id = new ElementId(kind), Name = kind == BuiltInCategory.OST_ShaftOpening ? "Shaft Openings" : "Floor opening cut" } });
            said["openings"] = Openings(building, null, false);
            Console.WriteLine(JsonSerializer.Serialize(said));
            return 0;
        }
    }
}
"""


def card(name, *parts):
    with io.open(os.path.join(ROOT, "brain", "fragments", name, *parts), encoding="utf-8") as handle:
        return handle.read()


def code(name):
    """The card's C#, comments out, whole strings joined across their lines."""
    text = "\n".join(line for line in card(name, "impl", "any", "fragment.cs").splitlines()
                     if not line.strip().startswith("//"))
    return re.sub(r'"\s*\+\s*"', "", text)


def provides(name):
    return yaml.safe_load(card(name, "fragment.yaml"))["contract"]["provides"]


def word(name, values, changes=None):
    """The word the server puts on this answer, or None where it stays KEPT or ANSWERED."""
    reply = {"provides": dict((k, v) for k, v in values.items())}
    if changes is None:
        return "REFUSED" if READ_REFUSAL(reply, provides(name)) else None
    reply["changes"] = {"events": changes, "witnessed": True, "total": changes, "unreadable": 0}
    return KEPT_NOTHING(reply, provides(name))


def as_text():
    print("The words of the cards")
    counted = {"findings": ["x"], "groupNames": [], "groupCounts": [], "placed": 0, "unplaced": 0, "linksSearched": 0,
               "linkedMatches": ["Host model only - links not read"], "elementContainers": []}
    cs = code("count-by-spatial-container")
    check(word("count-by-spatial-container", dict(counted, refused="'floor' is not something this counts by")) == "REFUSED"
          and word("count-by-spatial-container", dict(counted, refused="")) is None,
          "COUNT_BY_SPATIAL_CONTAINER: a word it does not count by reads REFUSED, and an empty count does not (row 5b-2592)")
    check('refused = "\'" + (containerKind ?? "")' in cs and "Give room, space or zone" in cs
          and "if (refused.Length == 0) findings.Insert(0," in cs,
          "    and it names the three, with no count of nothing above it")

    cs = code("save-document")
    check("so Heron saves it" not in cs and cs.count("ASKED FOR") + cs.count("ASKED\" + \"FOR") >= 3
          and cs.count("whetherSaved,") == 3 and "SAVED or NOT SAVED" in cs,
          "SAVE_DOCUMENT: its three lines say a save was asked for, and where it says whether it was made (row 5b-2594)")

    cs = code("set-family-form-ends")
    check("the same in every type" not in cs and "CurrentType" in cs and "were not looked at" in cs,
          "SET_FAMILY_FORM_ENDS: speaks for the one type it read, and counts the others (row 5b-2596)")

    cs = code("create-area-plan")
    check("CREATE_AREA_BOUNDARY_LINES" not in cs and "PLACE_AREAS" not in cs
          and "CREATE_ROOM_SEPARATION_LINES with lineKind area" in cs and "PLACE_ROOMS with placeKind area" in cs,
          "CREATE_AREA_PLAN: names the two tools that do the next steps today (row 5b-2597)")
    named = {}
    for folder in sorted(os.listdir(os.path.join(ROOT, "brain", "fragments"))):
        if os.path.exists(os.path.join(ROOT, "brain", "fragments", folder, "fragment.yaml")):
            text = card(folder, "fragment.yaml")
            named[re.search(r"^capability: *(\S+)", text, re.M).group(1)] = re.search(r"^heron-status: *(\S+)", text, re.M).group(1)
    check(all(named.get(one) in ("DRAFT", "PROVEN") for one in ("CREATE_ROOM_SEPARATION_LINES", "PLACE_ROOMS")),
          "    and both are there, not retired")

    cs = code("draw-mep-schematic")
    check('texts.Add((s ?? "").Replace("\\r", " / "))' in cs and "texts.Add(s);" not in cs and "noteText((int)t[5])" in cs,
          "DRAW_MEP_SCHEMATIC: lists a label as one line, and draws it with its own line breaks (row 5b-2598)")


def build_and_run(tfm, work):
    text = STAND_INS + HARNESS
    for name in ("load-family", "update-saved-set", "select-openings"):
        text = text.replace("//%%%s%%" % name, card(name, "impl", "any", "fragment.cs"))
    # A name left as a function has nothing to list; as a list, it is what the answer shows.
    if "Func<List<BuiltInCategory>> openingCategories" in text:
        text = re.sub(r"left = string\.Join\(.*?new string\[0\]\)", 'left = ""', text, flags=re.S)
    with io.open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as fh:
        fh.write(text)
    with io.open(os.path.join(work, "HeronDelete.csproj"), "w", encoding="utf-8") as fh:
        fh.write(RUNNER.PROJECT % tfm)
    out, family = os.path.join(work, "out"), os.path.join(work, "Valve.rfa")
    with io.open(family, "w", encoding="utf-8") as fh:
        fh.write(u"not a family - only there to be found")
    built = subprocess.run(["dotnet", "build", work, "-o", out, "--nologo", "-v", "q", "-m:1"],
                           stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    said = (built.stdout or b"").decode("utf-8", "replace")
    if built.returncode != 0:
        print("\n".join("    " + line for line in said.splitlines() if "error" in line)[-3000:])
        if not RUNNER.against_the_code(said):
            raise RUNNER.CouldNotBuild()
        return None
    ran = subprocess.run(["dotnet", os.path.join(out, "HeronDelete.dll"), family], stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    said = (ran.stdout or b"").decode("utf-8", "replace")
    if ran.returncode != 0:
        print(said[-3000:])
        return None
    return json.loads(said)


def as_run(said):
    print("\nThree cards, run against the stand-in")
    newer, older, unread = said["load 2026"], said["load 2022"], said["load unread"]
    check("saved in Revit 2026" in newer["refused"] and "this Revit 2024" in newer["refused"] and newer["asked"] == 0,
          "LOAD_FAMILY: a family from a newer Revit is refused by both releases, before the load (row 5b-2595)")
    check("NOT the release" in older["refused"] and "saved in Revit 2022" in older["refused"] and "NEWER" not in older["refused"],
          "    one from an older Revit that will not load is not put down to its release")
    check("could not be read" in unread["refused"] and "NOT the release" not in unread["refused"],
          "    and one that will not say its release is told so")
    check(said["load fine"]["created"] == "50" and not said["load fine"]["refused"], "    a family that loads is loaded")

    def ends(one, events):
        values = dict((k, said[one][k]) for k in ("setSize", "changed", "missing", "deleted", "refused", "filterId", "findings"))
        return word("update-saved-set", dict(values, filterId=["id " + values["filterId"]]), events)

    for one in ("add held", "remove absent", "replace same"):
        check(said[one]["changed"] == 0 and said[one]["writes"] == 0 and said[one]["setSize"] == 2 and ends(one, 0) == "NOTHING CHANGED",
              "UPDATE_SAVED_SET, %s: not written, changed 0, holds 2, NOTHING CHANGED (row 5b-2599)" % one)
    for one, size, count in (("add new", 3, 1), ("replace other", 1, 1), ("create", 2, 2)):
        check(said[one]["changed"] == count and said[one]["setSize"] == size and said[one]["writes"] == 1 and ends(one, 1) is None,
              "    %s: written once, changed %d, holds %d, and is KEPT" % (one, count, size))

    kinds = said["openings"]["byKind"]
    check(not any(name.startswith("OST_") for name in kinds) and len(kinds) == 8 and "OST_" not in said["openings"]["left"],
          "SELECT_OPENINGS: eight kinds in plain words, none of Revit's code names (row 5b-2598) - %s" % ", ".join(sorted(kinds)))
    lists = re.findall(r"(?m)^var (\w+) = new Dictionary", card("select-openings", "impl", "any", "fragment.cs"))
    check(lists == ["byKind"], "    and no other list of names stands at the top, where the answer prints it - %s" % ", ".join(lists))
    check(sorted(v for v in kinds.values() if v) == [1, 2] and kinds.get("Shaft Openings") == 1 and kinds.get("Floor openings") == 2,
          "    and the two floor openings are on the floor openings' own line")


def main():
    as_text()
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return 1 if RUNNER.FAILURES else RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-answers-")
    try:
        said = build_and_run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return 1 if RUNNER.FAILURES else RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if check(said is not None, "the three cards' C# builds and answers (%s)" % tfm):
        as_run(said)
    print()
    print("%d FAILED" % len(RUNNER.FAILURES) if RUNNER.FAILURES else "All passed.")
    return 1 if RUNNER.FAILURES else 0


if __name__ == "__main__":
    sys.exit(main())
