#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   4
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
One PDF for each sheet, or one for them all - EXPORT_SHEETS_TO_PDF's own C#, run
against a stand-in Revit and a real folder (row 5b-2914).

    python tests/test_a_pdf_for_each_sheet.py

WHY IT EXISTS. The card made one combined file and nothing else, so a set of twenty
single sheets was twenty calls. Left without a name it now writes a file for each
sheet, "number - name", and what it wrote is read off the folder.

HOW, AND WHAT IT CANNOT SAY
tests/support/cards_run.py. The files are real ones, in a scratch folder. The stand-in
names them by the naming rule it is given, as Revit's help says Revit does; what Revit
really writes is NEEDS REAL REVIT - Group VP.

A second tree may be named, to see it fail on older code:
    python tests/test_a_pdf_for_each_sheet.py <folder>
"""

import os
import shutil
import sys
import tempfile

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "support"))
import cards_run as RUN                                           # noqa: E402

check = RUN.check
PDF = "export-sheets-to-pdf"

HARNESS = r"""
namespace HeronPdf.Stand
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;

    public enum BuiltInParameter { SHEET_NUMBER = -1007401, SHEET_NAME = -1007400 }
    public enum BuiltInCategory { OST_Sheets = -2003100 }
    public class ElementId
    {
        private readonly long _value;
        public ElementId(long value) { _value = value; }
        public ElementId(BuiltInParameter value) { _value = (long)value; }
        public ElementId(BuiltInCategory value) { _value = (long)value; }
        public override string ToString() { return _value.ToString(); }
        public override bool Equals(object other) { return other is ElementId && ((ElementId)other)._value == _value; }
        public override int GetHashCode() { return _value.GetHashCode(); }
    }
    public class Element { public ElementId Id; public string Name = ""; }
    public class ViewSheet : Element { public string SheetNumber = ""; public bool IsPlaceholder; }
    public class TableCellCombinedParameterData
    {
        public ElementId ParamId, CategoryId; public string Prefix = "", Suffix = "", Separator = "";
        public static TableCellCombinedParameterData Create() { return new TableCellCombinedParameterData(); }
    }
    public class PDFExportOptions
    {
        public bool Combine = true, StopOnError = true; public IList<TableCellCombinedParameterData> Rule;
        private string _name = "";
        public string FileName
        {
            get { return _name; }
            set { if (value.IndexOfAny("\\/:*?\"<>|".ToCharArray()) >= 0) throw new ArgumentException("The file name has illegal characters."); _name = value; }
        }
        public void SetNamingRule(IList<TableCellCombinedParameterData> rule)
        {
            if (rule.Count == 0 || rule.Any(r => r.CategoryId == null || r.ParamId == null)) throw new ArgumentException("The namingRule is empty.");
            Rule = rule;
        }
    }
    public class Document
    {
        public List<Element> Model = new List<Element>();
        public string Does = "";
        public int Calls;
        private static string Of(ViewSheet sheet, TableCellCombinedParameterData part)
        {
            return part.Prefix + (part.ParamId.Equals(new ElementId(BuiltInParameter.SHEET_NUMBER)) ? sheet.SheetNumber : sheet.Name) + part.Suffix;
        }
        public bool Export(string folder, IList<ElementId> ids, PDFExportOptions options)
        {
            Calls++;
            if (Does == "throws") throw new InvalidOperationException("The printer language is not there.");
            if (options.Combine) { File.WriteAllText(Path.Combine(folder, options.FileName + ".pdf"), "pages " + ids.Count + " " + Guid.NewGuid()); return true; }
            foreach (var id in ids)
            {
                var sheet = (ViewSheet)Model.First(e => e.Id.Equals(id));
                if (Does == "skips A103" && sheet.SheetNumber == "A103") { if (options.StopOnError) return false; continue; }
                var name = "";
                for (var i = 0; i < options.Rule.Count; i++)
                    name += Of(sheet, options.Rule[i]) + (i + 1 < options.Rule.Count ? options.Rule[i].Separator : "");
                // A rule read in another way than the card thinks: a file all the same.
                if (Does == "names otherwise") name = "Sheet " + sheet.SheetNumber;
                File.WriteAllText(Path.Combine(folder, name + ".pdf"), "pages 1 " + Guid.NewGuid());
            }
            return true;
        }
    }
}

namespace HeronPdf
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using HeronPdf.Stand;

    public static class Pdf
    {
        public static Dictionary<string, object> Run(Document doc, IList<Element> elements, string exportFolder, string combinedFileName, string fileNaming)
        {
#line 1 "export-sheets-to-pdf/fragment.cs"
%(pdf)s
#line default
            return %(pdf.said)s;
        }
    }

    public static class Program
    {
        public static int Main(string[] args)
        {
            foreach (var one in JsonDocument.Parse(File.ReadAllText(args[0])).RootElement.EnumerateArray())
            {
                var doc = new Document { Does = one.GetProperty("does").GetString() };
                var id = 100;
                foreach (var sheet in one.GetProperty("sheets").EnumerateArray())
                {
                    var number = sheet[0].GetString();
                    doc.Model.Add(number == "wall" ? new Element { Id = new ElementId(++id), Name = "Wall" }
                        : new ViewSheet { Id = new ElementId(++id), SheetNumber = number, Name = sheet[1].GetString(),
                                          IsPlaceholder = sheet[1].GetString() == "placeholder" });
                }
                var said = Pdf.Run(doc, doc.Model, one.GetProperty("folder").GetString(), one.GetProperty("name").GetString(), one.GetProperty("naming").GetString());
                said["calls"] = doc.Calls;
                Console.WriteLine(JsonSerializer.Serialize(said));
            }
            return 0;
        }
    }
}
"""

THREE = [["A101", "Ground Floor"], ["A102", "First Floor"], ["A103", "Roof"]]
NAMINGS = ["number - name", "name - number", "name", "number", "date"]
OF_THREE = ["A101 - Ground Floor.pdf", "A102 - First Floor.pdf", "A103 - Roof.pdf"]


def body(bench):
    base = tempfile.mkdtemp(prefix="heron-pdf-")
    try:
        _body(bench, base)
    finally:
        shutil.rmtree(base, ignore_errors=True)


def _body(bench, base):
    cases = []

    def case(folder, sheets, name="", does="", there=(), naming=""):
        where = os.path.join(base, folder)
        os.makedirs(where)
        for old in there:
            with open(os.path.join(where, old), "w") as handle:
                handle.write("old")
            os.utime(os.path.join(where, old), (1700000000, 1700000000))
        cases.append({"folder": where, "sheets": sheets, "name": name, "does": does, "naming": naming})
        return where

    case("each", THREE)
    case("none", THREE, "None")
    case("one", THREE, "Tender set")
    case("dotted", THREE, "Tender set.pdf")
    case("one-over", THREE, "Tender set", there=["Tender set.pdf", "Other.pdf"])
    case("each-over", THREE, there=["A102 - First Floor.pdf", "Other.pdf"])
    slash = case("slash", [["A101", "Ground Floor"], ["A/102", "Plan \"B\""]])
    case("same", [["A/1", "Plan"], ["A-1", "Plan"]])
    case("skipped", THREE, does="skips A103")
    case("otherwise", THREE, does="names otherwise")
    case("throws", THREE, does="throws")
    case("empty-name", THREE, ".pdf")
    case("mixed", [["A101", "Ground Floor"], ["wall", ""], ["A102", "placeholder"]])
    case("bad", THREE, "Set A|B")
    for word in NAMINGS:
        case("as " + word, THREE, naming=word)
    case("two plans", [["A101", "Plans"], ["A102", "Plans"]], naming="name")
    case("one and named", THREE, "Tender set", naming="name")
    case("slash named", [["A/102", "Plan \"B\""]], naming="name - number")

    said = bench.run(HARNESS, {"pdf": PDF}, cases)
    if not check(said is not None, "the card's C# builds and answers every case (%s)" % bench.tfm):
        return
    (each, none, one, dotted, one_over, each_over, slashed, same, skipped, otherwise, threw, no_name, mixed, bad) = said[:14]
    ways, (plans, named_one, slash_named) = dict(zip(NAMINGS, said[14:])), said[14 + len(NAMINGS):]

    def files(answer):
        return sorted(os.path.basename(path) for path in answer.get("exported") or [])

    def words(answer):
        return " | ".join((answer.get("findings") or []) + [answer.get("exportProblem") or "", answer.get("refused") or ""])

    print("\n1. No name given: a file for each sheet")
    for what, answer in (("left out", each), ('"None"', none)):
        check(files(answer) == OF_THREE and answer["notExported"] == [] and bench.word(PDF, answer) == RUN.KEPT,
              "%s: three files, number - name" % what, answer)
        check(sorted(os.listdir(os.path.dirname(answer["exported"][0]))) == OF_THREE if answer.get("exported") else False,
              "%s: and those are the files in the folder" % what)
        check(answer["calls"] == 1, "%s: in one export" % what, answer["calls"])
    check(files(slashed) == ["A-102 - Plan -B-.pdf", "A101 - Ground Floor.pdf"]
          and sorted(os.listdir(slash)) == files(slashed) and slashed["notExported"] == [],
          "a character Windows does not take is a dash", slashed)
    check(files(same) == ["A-1 - Plan.pdf"] and same["notExported"] == ["102"] and "A-1" in words(same)
          and "same file name" in words(same), "two sheets that come to one name: the second is told, not written over the first", same)

    print("\n2. A sheet with no file is named")
    check(files(skipped) == OF_THREE[:2] and skipped["notExported"] == ["103"] and "A103 - Roof" in words(skipped),
          "one Revit did not write: the others are, and it is named", skipped)
    check(len(files(otherwise)) == 3 and len(otherwise["notExported"]) == 3 and "Sheet A101.pdf" in " ".join(files(otherwise))
          and "other names" in words(otherwise), "files of other names than asked: listed, and said", otherwise)
    check(threw["exported"] == [] and "printer language" in threw["refused"] and bench.word(PDF, threw) == RUN.REFUSED,
          "Revit throws: REFUSED with its words", threw)
    check(files(mixed) == OF_THREE[:1] and mixed["notExported"] == ["102", "103"], "a wall and a placeholder: not exported, as before", mixed)

    print("\n3. A name given: one file, as before")
    check(files(one) == ["Tender set.pdf"] and one["notExported"] == [] and one["calls"] == 1, "one combined file", one)
    check(files(dotted) == ["Tender set.pdf"], "the .pdf typed on the end is not doubled", dotted)
    check(no_name["exported"] == [] and "no file name" in no_name["refused"], "a name that is only .pdf: REFUSED, as before", no_name)
    check(bad["exported"] == [] and "illegal" in bad["refused"], "a name Revit does not take: its words, as before", bad)

    print("\n4. What was there before is said")
    for what, answer, old in (("one file", one_over, "Tender set.pdf"), ("a file for each", each_over, "A102 - First Floor.pdf")):
        first = (answer.get("findings") or [""])[0]
        check(first.startswith("REPLACED 1 file(s) that were there: '%s', last changed 2023-11-1" % old)
              and len(answer.get("overwrote") or []) == 1 and "Other" not in words(answer), "%s: %s, and when it was last changed" % (what, old), answer)
    check(files(each_over) == OF_THREE, "and it is written over, as before")
    check(each.get("overwrote") == [] and "REPLACED" not in words(each) and "REPLACED" not in words(one), "into an empty folder: no word of it")

    print("\n5. How the files are named (row 5b-3144)")
    check("\"number - name\", as \"A101 - Ground Floor.pdf\": nobody chose" in words(each), "left out: the default, said with one file", each)
    for way, wanted in (("number - name", OF_THREE), ("name - number", ["First Floor - A102.pdf", "Ground Floor - A101.pdf", "Roof - A103.pdf"]),
                        ("name", ["First Floor.pdf", "Ground Floor.pdf", "Roof.pdf"]), ("number", ["A101.pdf", "A102.pdf", "A103.pdf"])):
        check(files(ways[way]) == wanted and ways[way]["notExported"] == [] and ways[way]["calls"] == 1
              and "is named \"%s\", as " % way in words(ways[way]) and "nobody chose" not in words(ways[way]), "%s: %s, by Revit's rule, and said" % (way, wanted[0]), ways[way])
    check(files(slash_named) == ["Plan -B- - A-102.pdf"], "a character Windows does not take, there too", slash_named)
    check(ways["date"]["exported"] == [] and ways["date"]["calls"] == 0 and bench.word(PDF, ways["date"]) == RUN.REFUSED
          and all("\"%s\"" % way in ways["date"]["refused"] for way in NAMINGS[:4]), "a word it does not know: REFUSED with the four", ways["date"])
    check(files(plans) == ["Plans.pdf"] and plans["notExported"] == ["102"] and "Sheet A102" in words(plans) and "keeps the two apart" in words(plans),
          "two sheets of one name: the second is told by its number", plans)
    check(files(named_one) == ["Tender set.pdf"] and "does not apply" in words(named_one), "one file for all: its own name, and fileNaming does not apply", named_one)
    check("does not apply" not in words(one), "one file, nobody chose: no word of it", one)


if __name__ == "__main__":
    sys.exit(RUN.suite("One PDF for each sheet, or one for them all (rows 5b-2914 and 5b-3144)", body))
