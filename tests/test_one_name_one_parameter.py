#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
One name in Properties is one parameter for the two writers, a table turned down
whole is a no, and a value that already stood is not counted as written.

    python tests/test_one_name_one_parameter.py [a tree to test instead of this one]

Exits 0 on a pass, 1 on a failure, 3 when it could not run (no .NET SDK) - 3 is
NOT a pass (tests/README.md).

WHY THIS EXISTS
---------------
Row 5b-2962: "set the Middle Elevation of these ducts to 3100" wrote nothing.
Revit hands that parameter back twice, and the card counted two. Row 5b-2963: a
file SET_PARAMETER_VALUES_BY_ID turned down whole read NOTHING CHANGED, and the
same file brought back again said it had written every cell.

HOW IT RUNS WITHOUT REVIT
-------------------------
Both cards are compiled AS THEY ARE against the stand-ins of
tests/test_names_and_numbers_held.py and run on made elements. ONE PART IS LEFT
OUT: SET_PARAMETER_VALUES_BY_ID's keepFace, which measures geometry; no case here
asks for it. What it cannot see: which parameters Revit itself hands back and
shows. That is owed: NEEDS-CHECKING Group VS.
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

_spec = importlib.util.spec_from_file_location("heron_names_held", os.path.join(HERE, "test_names_and_numbers_held.py"))
NAMES = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(NAMES)
RUNNER, check = NAMES.RUNNER, NAMES.check

WRITE, SET = "write-element-parameters", "set-parameter-values-by-id"

# What SET_PARAMETER_VALUES_BY_ID needs beside the shared stand-ins.
MORE = r"""
namespace HeronNames.Stand
{
    public enum CheckoutStatus { NotOwned, OwnedByOtherUser }
    public static class WorksharingUtils
    {
        public static CheckoutStatus GetCheckoutStatus(Document doc, ElementId id, out string owner) { owner = ""; return CheckoutStatus.NotOwned; }
    }
    public class Settings { public System.Collections.Generic.List<Category> Categories = new System.Collections.Generic.List<Category>(); }
}
"""

NO_FACE = """var faceKeeper = new[] { new
{
    Problem = (string)null, Check = (Func<Element, string>)null, Keep = (Func<IEnumerable<Element>, string>)null,
    Json = (Func<Element, string>)null, Summary = (Func<string>)null, Kept = (Func<int>)null,
    Said = (Func<string>)null, Stopped = (Func<string>)null, Rows = (Func<int>)null
} }.FirstOrDefault(none => false);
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
//%write%
#line default
            return new { written, refused = Ids(refused), ambiguous = Ids(ambiguous), absent = Ids(absent), readOnly = Ids(readOnly), findings };
        }
        public static object Set(Document doc, string rows, string csvPath, string blankCells)
        {
            string keepFace = "none", renameViews = "none";
#line 1 "set-parameter-values-by-id/fragment.cs"
//%set%
#line default
            return new { written, cellsCleared, refused, stale, rowFindings, findings, resultJson };
        }
    }

    public static class Program
    {
        static Parameter Of(Element on, string name, StorageType kind, BuiltInParameter which, string text, bool shown, bool twice, bool locked)
        {
            var p = new Parameter { Element = on, StorageType = kind, Text = text, Shown = shown, Twice = twice, IsReadOnly = locked,
                Definition = new InternalDefinition { Name = name, BuiltInParameter = which } };
            on.Parameters.Add(p);
            return p;
        }
        static object One(string card, string name, string value, string file)
        {
            var doc = new Document();
            var panels = new Category { Id = new ElementId(BuiltInCategory.OST_Panels), Name = "Panels" };
            doc.Settings.Categories.Add(panels);
            foreach (var id in new[] { 100L, 101L })
            {
                var one = doc.Add(id, new Element { Name = "One", Category = panels });
                Of(one, "Mark", StorageType.String, BuiltInParameter.ALL_MODEL_MARK, "M" + id, true, false, false);
                // The very same parameter handed back twice, as a duct's Middle Elevation is.
                Of(one, "Same Twice", StorageType.String, BuiltInParameter.INVALID, "old", true, true, false);
                // Two parameters, and Properties shows one.
                Of(one, "One Shown", StorageType.String, BuiltInParameter.PHASE_CREATED, "hidden", false, false, false);
                Of(one, "One Shown", StorageType.String, BuiltInParameter.PHASE_DEMOLISHED, "old", true, false, false);
                // Two, and Properties shows both.
                Of(one, "Both Shown", StorageType.String, BuiltInParameter.PHASE_CREATED, "first", true, false, false);
                Of(one, "Both Shown", StorageType.String, BuiltInParameter.PHASE_DEMOLISHED, "second", true, false, false);
                // Only Revit's own lookup knows it.
                Of(one, "Hidden Only", StorageType.String, BuiltInParameter.INVALID, "old", false, true, false);
                Of(one, "Locked", StorageType.String, BuiltInParameter.INVALID, "old", true, false, true);
                Of(one, "Note", StorageType.String, BuiltInParameter.INVALID, id == 100L ? "same" : "other", true, false, false);
                Of(one, "Empty", StorageType.String, BuiltInParameter.INVALID, id == 100L ? "" : "full", true, false, false);
            }
            object said;
            if (card == "write") said = Cards.Write(doc, doc.Model.Values.ToList(), name, value, false);
            else if (file == null) said = Cards.Set(doc, value, "none", "none");
            else
            {
                var path = Path.Combine(Path.GetTempPath(), "heron-one-name-" + Guid.NewGuid().ToString("N") + ".csv");
                File.WriteAllText(path, file);
                try { said = Cards.Set(doc, "none", path, "clear"); }
                finally { File.Delete(path); }
            }
            var held = doc.Model.Values.SelectMany(e => e.Parameters.Where(p => p.Definition.Name == name).Select(p => p.Text)).ToArray();
            return new { said, held = string.Join(",", held) };
        }

        public static int Main(string[] args)
        {
            using (var cases = JsonDocument.Parse(File.ReadAllText(args[0])))
                foreach (var one in cases.RootElement.EnumerateArray())
                {
                    object said;
                    try { said = One(one[0].GetString(), one[1].GetString(), one[2].GetString(), one[3].GetString()); }
                    catch (Exception failure) { said = new { threw = failure.ToString() }; }
                    Console.WriteLine(JsonSerializer.Serialize(said));
                }
            return 0;
        }
    }
}
"""


def written(name):
    return ("write", name, "new", None)


def by_id(name, value="new"):
    return ("set", name, "100|%s|%s;101|%s|%s" % (name, value, name, value), None)


def table(name, first, second):
    return ("set", name, "", "ElementId,%s\n100,%s\n101,%s\n" % (name, first, second))


CASES = {
    "write twice": written("Same Twice"), "write one shown": written("One Shown"), "write both": written("Both Shown"),
    "write one of both": written("Both Shown {PHASE_DEMOLISHED}"), "write hidden": written("Hidden Only"),
    "write the hidden one": written("One Shown {PHASE_CREATED}"),
    "write locked": written("Locked"), "write absent": written("Nothing"),
    "set twice": by_id("Same Twice"), "set one shown": by_id("One Shown"), "set both": by_id("Both Shown"),
    "set one of both": by_id("Both Shown {PHASE_DEMOLISHED}"), "set hidden": by_id("Hidden Only"),
    "set the hidden one": by_id("One Shown {PHASE_CREATED}"),
    "file": table("Note", "a", "b"), "file again": table("Note", "same", "other"), "file half": table("Note", "same", "b"),
    "file clears": table("Empty", "", ""),
    "file no id": ("set", "Note", "", "ElementId,Note\n100,a\n999,b\n"),
    "file twice": ("set", "Note", "", "ElementId,Note\n100,a\n100,b\n"),
    "file locked": table("Locked", "a", "b"), "file no column": table("Nothing", "a", "b"),
    "key": ("set", "Note", "key=Mark|in=Panels;M100|Note=a;M101|Note=b", None),
    "key again": ("set", "Note", "key=Mark|in=Panels;M100|Note=same;M101|Note=b", None),
    "key wrong": ("set", "Note", "key=Mark|in=Nowhere;M100|Note=a", None),
}


def raw(card):
    return NAMES.raw(card).replace("\r\n", "\n")


def without_face(text):
    """The card with keepFace's own block - geometry - standing as `none` leaves it."""
    cut = re.sub(r"(?ms)^var faceKeeper = new\[\] \{ keepFace \}.*?^\}\)\.First\(\);\n", lambda _: NO_FACE, text)
    check(cut != text, "keepFace's block was found and left out")
    return cut


def build_and_run(tfm, work):
    shared = NAMES.STAND_INS
    for old, new in (
            ("public BuiltInParameter BuiltInParameter = BuiltInParameter.INVALID; }",
             "public BuiltInParameter BuiltInParameter = BuiltInParameter.INVALID; public bool VariesAcrossGroups = true; }"),
            ("ALL_MODEL_MARK = -24 }", "ALL_MODEL_MARK = -24, ALL_MODEL_TYPE_NAME = -25, SYMBOL_NAME_PARAM = -26, "
             "ELEM_PARTITION_PARAM = -27, DATUM_TEXT = -28 }"),
            ("        public string UniqueId", "        public Parameter get_Parameter(BuiltInParameter which) { return Parameters.FirstOrDefault("
             "p => ((InternalDefinition)p.Definition).BuiltInParameter == which); }\n"
             "        public Parameter get_Parameter(Guid which) { return null; }\n        public string UniqueId"),
            ("public Dictionary<string, Element> Model =", "public Settings Settings = new Settings(); public bool IsWorkshared;\n"
             "        public Element GetElement(string unique) { return Model.Values.FirstOrDefault(e => e.UniqueId == unique); }\n"
             "        public Dictionary<string, Element> Model =")):
        assert shared.count(old) == 1, old
        shared = shared.replace(old, new)
    text = (shared + MORE + HARNESS).replace("//%write%", raw(WRITE)).replace("//%set%", without_face(raw(SET)))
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
    def got(name):
        return answers[name].get("said") or {}

    def words(name):
        it = got(name)
        return " // ".join((it.get("findings") or []) + (it.get("stale") or []) + [answers[name].get("threw") or ""])

    for card in ("write", "set"):
        check(got(card + " twice").get("written") == 2 and answers[card + " twice"]["held"] == "new,new",
              "%s: one parameter handed back twice is one - %r" % (card, answers[card + " twice"]))
        check(got(card + " one shown").get("written") == 2 and answers[card + " one shown"]["held"] == "hidden,new,hidden,new",
              "%s: of two, the one Properties shows is written - %r" % (card, answers[card + " one shown"]))
        check(got(card + " both").get("written") == 0 and answers[card + " both"]["held"] == "first,second,first,second"
              and "{PHASE_CREATED}" in words(card + " both") and "{PHASE_DEMOLISHED}" in words(card + " both"),
              "%s: two that are both shown are refused, each way named - %r" % (card, answers[card + " both"]))
        check(got(card + " one of both").get("written") == 2, "%s: one of the two by its own name - %r" % (card, got(card + " one of both")))
        check(got(card + " hidden").get("written") == 2 and answers[card + " hidden"]["held"] == "new,new",
              "%s: one that Properties does not show is still found - %r" % (card, answers[card + " hidden"]))
        check(got(card + " the hidden one").get("written") == 2,
              "%s: braces still reach the hidden one of two - %r" % (card, got(card + " the hidden one")))

    for name, own in (("write both", "ambiguous"), ("write locked", "readOnly"), ("write absent", "absent")):
        check(got(name).get("refused") == "100,101" and got(name).get(own) == "100,101",
              "%s: nothing at all written is a no, and `%s` still says which - %r" % (name, own, got(name)))

    for name, about in (("file no id", "999"), ("file twice", "100"), ("file locked", "read-only"), ("file no column", "Nothing"),
                        ("set both", "Both Shown")):
        it = got(name)
        no = it.get("refused") or []
        check(len(no) == 1 and str(len(it["stale"])) in no[0] and about in no[0] and it.get("written") == 0
              and it.get("rowFindings") == " | ".join(it["stale"]),
              "%s: turned down whole, one sentence says so and names it - %r" % (name, it))
    check((got("key wrong").get("refused") or [""])[0].startswith("Nothing was written. "),
          "key wrong: a key row that cannot be read is a no - %r" % got("key wrong"))

    def counted(name, changed, stood):
        it = got(name)
        asked = json.loads(it.get("resultJson") or "{}")
        check(it.get("written") == changed and asked.get("alreadySo") == stood and asked.get("applied") is True
              and not it.get("refused")
              and (("%d " % stood in words(name) and "already held what was asked" in words(name)) == bool(stood)),
              "%s: %d changed, %d already so - %r" % (name, changed, stood, it))
    counted("file", 2, 0)
    counted("file again", 0, 2)
    counted("file half", 1, 1)
    counted("key", 2, 0)
    counted("key again", 1, 1)
    check(got("file clears").get("cellsCleared") == 1 and got("file clears").get("written") == 1,
          "file clears: a cell that was empty is not counted as cleared - %r" % got("file clears"))


def main():
    print("One name is one parameter, a whole no is a no, and what stood is not written (rows 5b-2962 and 5b-2963)")
    begin, end = "Func<Element, string, IList<Parameter>> calledAs =", "\n};\n"
    blocks = [raw(card).split(begin)[-1].split(end)[0] if begin in raw(card) else card for card in (WRITE, SET)]
    check(blocks[0] == blocks[1], "both writers take the one parameter with the same text")
    tfm = RUNNER._tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND a runtime can run.")
        return RUNNER.COULD_NOT_RUN
    work = tempfile.mkdtemp(prefix="heron-one-name-")
    try:
        answers = build_and_run(tfm, work)
    except RUNNER.CouldNotBuild:
        print("  NOT RUN - .NET could not build here, and named no error in the C#.")
        return RUNNER.COULD_NOT_RUN
    finally:
        shutil.rmtree(work, ignore_errors=True)
    if check(answers is not None, "both cards' C# builds and answers every case (%s)" % tfm):
        look(answers)
    print()
    print("%d FAILED" % len(RUNNER.FAILURES) if RUNNER.FAILURES else "All passed.")
    return 1 if RUNNER.FAILURES else 0


if __name__ == "__main__":
    sys.exit(main())
