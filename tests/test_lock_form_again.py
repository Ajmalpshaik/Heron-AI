#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
LOCK_FORM_TO_PLANES run a second time leaves the locks already there and makes
the new one.

    python tests/test_lock_form_again.py

Exits 0 on a pass, 1 on a failure, 3 when it could not run (no .NET SDK) -
3 is NOT a pass (tests/README.md).

WHY THIS EXISTS
---------------
FRAGMENT-ISSUES row 5b-2337, part (5): Revit refuses a second lock on the same
face and plane, and that refusal ended the whole call - so a new plane could not
be added to a form already locked. A refusal is passed over only where the form
holds a lock to that plane for it; any other still ends the call.

HOW IT RUNS WITHOUT REVIT
-------------------------
The deciding step touches no Revit type and is marked "RUN WITHOUT REVIT". It is
compiled as it is, and given faces that a make-believe Revit locks or refuses.

WHAT IT CANNOT SAY: what Revit does. NOT RUN in any Revit.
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

CS = os.path.join(REGION.ROOT, "brain", "fragments", "lock-form-to-planes", "impl", "any", "fragment.cs")
check = REGION.check

# (what it holds, faces on the plane as f0, f1... - "" locked now, a word refused -
#  what the locks there before name, wanted: locked, already there, not known, the
#  real refusal, its words)
WANTED = [
    ("a new face on a new plane is locked", ["", ""], [], "0,1", "", "", "-1", ""),
    ("a face a lock names is left, and Revit is not asked", ["asked"], ["f0"], "", "0", "", "-1", ""),
    ("of two faces side by side the new one is locked and the old one left", ["", "asked"], ["f1"],
     "0", "1", "", "-1", ""),
    ("a refusal with no lock behind it still ends the call", ["", "no"], [], "0", "", "", "1", "no"),
    ("a refusal beside a lock that names the other face still ends the call", ["asked", "no"], ["f0"],
     "", "0", "", "1", "no"),
    ("a refusal where a lock names no face is not known, never called locked", ["no"], ["line"],
     "", "", "0", "-1", "no"),
    ("two refused with one such lock still end the call", ["first", "second"], ["line"], "", "", "", "0", "first"),
]


def main():
    print("LOCK_FORM_TO_PLANES: a lock already there (row 5b-2337)")
    text = REGION.read(CS)
    code = re.sub(r"//[^\n]*", "", text)
    blocks = REGION.marked(text)
    check(len(blocks) == 1 and "lockEach" in blocks[0], "the deciding step is marked RUN WITHOUT REVIT")
    check("lockEach(texts, locksBetween(p.Item1.Id)" in code, "every face's lock is made through it")
    check(re.search(r"one\.Start\(\);\s*try\s*\{\s*var alignment = doc\.FamilyCreate\.NewAlignment", code) is not None
          and "one.RollBack()" in code, "each lock is tried in a SubTransaction of its own, rolled back when refused")
    check("d.References.Size != 2" in code and "Math.Abs(apart.Value) > exactly" in code
          and "held.Add(ofForm.ConvertToStableRepresentation(doc))" in code,
          "a locked dimension to another face is not read as a lock")
    second = code.find("foreach (var p in wantedPlanes)", code.find("lockEach ="))
    check(0 < second < code.find("if (on.Count == 0)", second) < code.find("lockEach(texts", second),
          "a face that has left its plane by the time it is locked ends the call")
    check("unsure.Count > 0 ? \"Nothing new was locked.\"" in code and "Revit said: " in code,
          "a lock that cannot be told is said to be so, in Revit's words")
    if not REGION.failures:
        lines = ["using System;", "using System.Collections.Generic;", "using System.Linq;"] + blocks
        for index, (_, faces, held, _, _, _, _, _) in enumerate(WANTED):
            lines.append("{ var faces = new[] { %s }; var got = lockEach(faces.Select((f, i) => \"f\" + i).ToList(), "
                         "new List<string> { %s }, at => faces[at] == \"\" ? null : faces[at]); "
                         "Console.WriteLine(\"RUN|%d|\" + string.Join(\",\", got.Item1) + \"|\" + string.Join(\",\", "
                         "got.Item2) + \"|\" + string.Join(\",\", got.Item3) + \"|\" + got.Item4 + \"|\" + (got.Item4 >= 0 ? "
                         "got.Item5[got.Item4] : string.Join(\",\", got.Item3.Select(i => got.Item5[i])))); }"
                         % (", ".join(REGION.quoted(face) for face in faces),
                            ", ".join(REGION.quoted(lock) for lock in held), index))
        out, why = REGION.run("\n".join(lines) + "\n")
        if out is None:
            print("NOT RUN - %s. NOT RUN is not a pass (tests/README.md)." % why)
            return 3
        answers = {}
        for line in out:
            parts = line.split("|")
            if parts[0] == "RUN":
                answers[int(parts[1])] = parts[2:]
        if not answers:
            check(False, "the marked text compiles and runs on its own")
            print("\n".join(out))
        else:
            for index, row in enumerate(WANTED):
                got = answers.get(index)
                check(got == list(row[3:]), row[0] + ("" if got == list(row[3:]) else " - got %r" % (got,)))
    print()
    print("%d passed, %d failed" % (REGION.passes[0], len(REGION.failures)))
    return 1 if REGION.failures else 0


if __name__ == "__main__":
    sys.exit(main())
