#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
WRITE_FAMILY_SIZE_TABLE names the columns no number can be looked up in, and a
refused import leaves nothing behind.

    python tests/test_size_table_columns.py

Exits 0 on a pass, 1 on a failure, 3 when it could not run (no .NET SDK) -
3 is NOT a pass (tests/README.md).

WHY THIS EXISTS
---------------
Issue #2156, seen on Revit 2024: a column headed ##OTHER## was imported without
a word, and the formula that looked a plain number up in it was refused later,
with nothing to say the column was the reason. And reading the code for it: a
refused first import said nothing had changed while the empty table manager made
for it stayed in the family.

The reading of the header is marked "RUN WITHOUT REVIT" and run here as it is;
the rollback is read as text. NOT RUN in any Revit.
"""

import importlib.util
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
SPEC = importlib.util.spec_from_file_location(
    "region_small_arcs", os.path.join(HERE, "test_region_small_arcs.py"))
REGION = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(REGION)

CS = os.path.join(REGION.ROOT, "brain", "fragments", "write-family-size-table", "impl", "any", "fragment.cs")
check = REGION.check

# (what it holds, the CSV's first line, its columns, the ones named)
HEADERS = [
    ("a number column and a length column", ",ND##LENGTH##MILLIMETERS,KIT##NUMBER##GENERAL",
     "ND/LENGTH/MILLIMETERS KIT/NUMBER/GENERAL", ""),
    ("an OTHER column is named", ",ND##length##millimeters,KIT##OTHER##", "ND/length/millimeters KIT/OTHER/",
     "Headed ##OTHER##: KIT."),
    ("two of them, small letters, semicolons", ";Kit Name##other##;ND##LENGTH##MILLIMETERS;Kit##other##",
     "Kit Name/other/ ND/LENGTH/MILLIMETERS Kit/other/", "Headed ##OTHER##: Kit Name, Kit."),
    ("names in quotes", '"","ND##LENGTH##MILLIMETERS","KIT##OTHER##"', "ND/LENGTH/MILLIMETERS KIT/OTHER/",
     "Headed ##OTHER##: KIT."),
    ("a line with no header", "15,20,25", "", ""),
]


# (imported, rows before, rows after, the answer's first line)
HEADLINES = [
    (True, 9, 12, "imported; 9 row(s) before, 12 after"),
    (False, 9, 9, "NOTHING was imported; the table still has its 9 row(s)"),
    (False, 0, 0, "NOTHING was imported; no table was changed"),
]


def main():
    print("WRITE_FAMILY_SIZE_TABLE: its columns, and a refused import (issue #2156)")
    text = REGION.read(CS)
    code = re.sub(r"//[^\n]*", "", text)
    blocks = REGION.marked(text)
    check(len(blocks) == 1 and "headerColumns" in blocks[0] and "otherSaid" in blocks[0],
          "the header's reading is marked RUN WITHOUT REVIT")
    check("otherSaid(headerColumns(" in code, "... and the import uses it")
    start, make = code.find("whole.Start()"), code.find("CreateFamilySizeTableManager(")
    refused, back = code.find("if (!ok)"), code.find("whole.RollBack()", code.find("if (!ok)"))
    check(0 < start < make and 0 < refused < back < code.find("imported = true;")
          and "whole.Commit();" in code, "a refused import is rolled back, with the manager made for it")
    check("headline = " in blocks[0] and "findings.Insert(0, headline(imported, rowsBefore, rowsAfter));" in code
          and refused < code.find("rowsAfter = rowsBefore;") < code.find("imported = true;"),
          "a refused import leaves the rows there were, in the count and in the first line")
    if not REGION.failures:
        lines = ["using System;", "using System.Collections.Generic;", "using System.Linq;"] + blocks
        for index, (_, line, _, _) in enumerate(HEADERS):
            lines.append("{ var got = headerColumns(%s); Console.WriteLine(\"RUN|%d|\" + string.Join(\" \", got.Select(c => "
                         "string.Join(\"/\", c))) + \"|\" + otherSaid(got)); }" % (REGION.quoted(line), index))
        for index, (done, before, after, _) in enumerate(HEADLINES):
            lines.append("Console.WriteLine(\"HEAD|%d|\" + headline(%s, %d, %d));"
                         % (index, "true" if done else "false", before, after))
        out, why = REGION.run("\n".join(lines) + "\n")
        if out is None:
            print("NOT RUN - %s. NOT RUN is not a pass (tests/README.md)." % why)
            return 3
        answers = dict((int(line.split("|")[1]), line.split("|")[2:]) for line in out if line.startswith("RUN|"))
        if not answers:
            check(False, "the marked text compiles and runs on its own")
            print("\n".join(out))
        for index, (_, _, _, words) in enumerate(HEADLINES if answers else []):
            check("HEAD|%d|%s" % (index, words) in out, "the first line reads \"%s\"" % words)
        for index, (name, _, columns, said) in enumerate(HEADERS if answers else []):
            got = answers.get(index, ["", ""])
            right = got[0] == columns and (got[1].startswith(said) if said else got[1] == "")
            check(right, name + ("" if right else " - got %r" % (got,)))
    print()
    print("%d passed, %d failed" % (REGION.passes[0], len(REGION.failures)))
    return 1 if REGION.failures else 0


if __name__ == "__main__":
    sys.exit(main())
