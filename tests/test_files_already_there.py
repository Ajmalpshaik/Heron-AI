#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A FILE THAT ALREADY STANDS IN THE FOLDER IS NOT REPLACED WITHOUT A WORD.

Row 5b-2420. On Revit 2024, 2026-12-27, UPGRADE_FAMILY_FILES version 2 replaced
a family that already stood in the destination folder and the reply never said a
file was there. EXPORT_FAMILIES did the same. Both name what they replace now.
Both replace it as they always did unless `overwrite` is false (Q-140 asks the
owner whether that should turn).

OPEN_FAMILY_FOR_EDITING writes the copy it then opens, and said nothing either (row
5b-2336). It names the file now and still replaces it, always: whether it should
stop instead is the owner's (Q-130), so nothing here asks for a refusal.

It reads the C# as text: the save itself needs Revit. What this holds is that the
folder is asked BEFORE the family is opened, that Revit is told to overwrite only
as `overwrite` says, and that no other card starts replacing files unlisted.

    python tests/test_files_already_there.py
"""

import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(sys.argv[1] if len(sys.argv) > 1 else __file__)))
CARDS = os.path.join(sys.argv[1] if len(sys.argv) > 1 else ROOT, "brain", "fragments")
FAILED = []


def check(ok, what):
    print("  %s  %s" % ("PASS" if ok else "FAIL", what))
    if not ok:
        FAILED.append(what)


def read(*parts):
    with io.open(os.path.join(CARDS, *parts), encoding="utf-8") as handle:
        return handle.read()


def order(text, *wanted):
    at = [text.find(w) for w in wanted]
    return -1 not in at and at == sorted(at)


def main():
    for card, opens, listed, left_out in (
            ("upgrade-family-files", "opened = app.OpenDocumentFile(", "skipped.Add(", "true"),
            ("export-families", "familyDocument = doc.EditFamily(", "refused.Add(", "true")):
        print(card)
        cs, said = read(card, "impl", "any", "fragment.cs"), read(card, "fragment.yaml")
        check(order(cs, "stoodThere = System.IO.File.Exists(", "if (stoodThere && !overwrite)", opens),
              "the folder is asked before the family is opened")
        start = cs.find("if (stoodThere && !overwrite)")
        block = cs[start:cs.find("continue;", start)] if start >= 0 else ""
        check(listed in block and "is already there" in block and "overwrite=true" in block,
              "the file left alone is named, with what to do")
        check("OverwriteExistingFile = overwrite;" in cs and "OverwriteExistingFile = true;" not in cs,
              "Revit is told to overwrite only as overwrite says")
        check("if (stoodThere) overwrote.Add(" in cs and cs.find(".SaveAs(") < cs.find("if (stoodThere) overwrote.Add("),
              "what was replaced is named, after the save that replaced it")
        need = re.search(r"- name: overwrite\s+type: bool\s+source: request\s+optional: true\s+absent: \"%s\"" % left_out, said)
        check(need is not None, "overwrite left out means %s" % left_out)
        check(re.search(r'findings\.Add\("REPLACED " \+ overwrote\.Count', cs) is not None,
              "and a line says REPLACED, how many and which")
        check(re.search(r"- name: overwrote\s+(#.*\s+)*role: accounting", said) is not None,
              "the list of replaced files is accounting, so it is never the answer by itself")

    print("open-family-for-editing")
    cs = read("open-family-for-editing", "impl", "any", "fragment.cs")
    said = read("open-family-for-editing", "fragment.yaml")
    asked = "stoodThere = System.IO.File.Exists("
    check(order(cs, asked, "doc.EditFamily(family)"),
          "the folder is asked before the family is opened")
    check(order(cs, asked, "familyDocument.SaveAs(", "if (stoodThere) replaced = path;"),
          "the file replaced is named after the save that replaced it, so a save that failed names none")
    check(re.search(r'if \(replaced\.Length > 0\)\s+findings\.Insert\(0, "REPLACED a file that already stood in the folder: "'
                    r'\s*\+ replaced', cs) is not None
          and cs.find("findings.Insert(0, \"REPLACED") < cs.find("findings.Insert(0, string.Format(\"{0}; in front now"),
          "a line says REPLACED and which, directly under the first one")
    check(re.search(r"- name: replaced\s+(#.*\s+)*role: accounting", said) is not None,
          "the replaced file is accounting, so it is never the answer by itself")
    check("- name: overwrite" not in said and "is already there" not in cs,
          "and it refuses nothing: that is the owner's to say (Q-130)")

    print("the rest of the library")
    # OPEN_FAMILY_FOR_EDITING tells Revit to overwrite whatever is there: it writes the
    # copy it then opens, so a refusal would stop an ordinary second opening. It names it.
    named = {"open-family-for-editing"}
    always = set()
    for name in sorted(os.listdir(CARDS)):
        impl = os.path.join(CARDS, name, "impl")
        for folder, _dirs, files in os.walk(impl):
            for one in files:
                with io.open(os.path.join(folder, one), encoding="utf-8") as handle:
                    if re.search(r"OverwriteExistingFile\s*=\s*true", handle.read()):
                        always.add(name)
    check(always <= named, "no other card tells Revit to overwrite whatever is there%s"
          % ("" if always <= named else " - it does: " + ", ".join(sorted(always - named))))

    print()
    if FAILED:
        print("FAILED - %d check(s):" % len(FAILED))
        for what in FAILED:
            print("  - " + what)
        return 1
    print("Every check passed.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
