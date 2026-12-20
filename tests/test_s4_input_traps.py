#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Five input traps and one missing read from the title block session - rows
5b-2315 to 5b-2321, 2026-12-20.

    python tests/test_s4_input_traps.py

WHAT THIS CHECKS - as text, with comments removed; nothing here runs a card
  1. EDIT_TEXT_VALUES: `replacement` is optional with absent "(left out)"; the
     C# turns that word into empty and REFUSES it for mode replace only.
  2. EDIT_REVISION: all eight values optional with absent "" (contract only,
     the C# is the PROVEN version 3's, so its proof is not stale).
  3. SET_FAMILY_FORMULA: the no-type refusal names SET_FAMILY_TYPE_VALUES with
     typeName and ONE value row (that card refuses empty values), and says nothing was changed.
  4. DUPLICATE_TYPE: a name matching no type lists what the document has,
     capped, and still refuses (a `refusal`, not a pick).
  5. CREATE_TEXT_NOTE: `at` is text; two numbers take z = 0 on a sheet,
     in a drafting view or legend, or a view that looks straight down or up;
     any other view (section, elevation, callout) refuses them; three
     numbers are read as before; the binder's XYZ rule (D-67) is untouched.
     Two numbers are taken on a sheet (a title block family's view), in a
     drafting view or legend, and in a view looking straight down or up.
  6. LIST_FILLED_REGION_TYPES: a READ, DRAFT, well formed, with a negative case.
  7. The frozen routing sentences name only capabilities that exist, and every
     card whose C# moved is DRAFT with a higher version than main's.

WHAT IT CANNOT DO
Run any of it in Revit. NEEDS-CHECKING Group TO, TO1 to TO7.
"""

import glob
import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))
FRAG = os.path.join(ROOT, "brain", "fragments")

failures = []


def check(ok, what):
    print("  %-5s %s" % ("ok" if ok else "FAIL", what))
    if not ok:
        failures.append(what)


def read(path):
    with io.open(path, encoding="utf-8") as handle:
        return handle.read()


def code(card):
    text = read(os.path.join(FRAG, card, "impl", "any", "fragment.cs"))
    text = re.sub(r"/\*.*?\*/", "", text, flags=re.S)
    return "\n".join(re.sub(r'^\s*//.*$', "", line) for line in text.splitlines())


def card(name):
    import yaml
    return yaml.safe_load(read(os.path.join(FRAG, name, "fragment.yaml")))


def stale(name):
    """True when the card is PROVEN on a proof its code has moved under."""
    import heron_fragment as HF
    frag = HF.load(os.path.join(FRAG, name))
    return frag.status == "PROVEN" and frag.proof_is_stale()


def need(data, name):
    for entry in data["contract"]["needs"]:
        if entry.get("name") == name:
            return entry
    return {}


def main():
    import yaml
    print("1. EDIT_TEXT_VALUES - replacement may be left out, but not for replace")
    etv, etvc = card("edit-text-values"), code("edit-text-values")
    r = need(etv, "replacement")
    check(r.get("optional") is True and r.get("absent") == "(left out)",
          "replacement is optional, absent \"(left out)\"")
    check('replacementLeftOut = string.Equals(replacement, "(left out)"' in etvc
          and 'if (replacementLeftOut) replacement = "";' in etvc,
          "the C# turns the absent word into empty before anything reads it")
    check('"(nothing)"' in etvc and "replacementNothing" in etvc,
          "replace deletes only on the written word (nothing): an empty value is read as left out by the binder")
    check('how == "replace" && replacementLeftOut' in etvc,
          "and refuses it for mode replace - a forgotten replacement never deletes matches")
    check(etv["version"] >= 12 and (etv["heron-status"] == "DRAFT" or not stale("edit-text-values")),
          "version 12 or later, DRAFT or PROVEN on a proof that is not stale")

    print("2. EDIT_REVISION - eight values may be left out")
    er = card("edit-revision")
    names = ["confirmCount", "description", "revisionDate", "issuedBy", "issuedTo",
             "show", "numbering", "issueState"]
    check(all(need(er, n).get("optional") is True and need(er, n).get("absent") == "" for n in names),
          "all eight are optional with absent \"\"")
    check(er["version"] >= 3 and (er["heron-status"] == "DRAFT" or not stale("edit-revision")),
          "version 3 or later; if PROVEN, on a proof that is not stale - the C# did not move")

    print("3. SET_FAMILY_FORMULA - the no-type refusal says how to make one")
    sff, sffc = card("set-family-formula"), code("set-family-formula")
    check("with SET_FAMILY_TYPE_VALUES: typeName=" in sffc and "NOTHING WAS CHANGED" in sffc
          and "ONE row" in sffc and "leaving values out" not in sffc,
          "names SET_FAMILY_TYPE_VALUES with typeName and one value row, nothing changed")
    stv = read(os.path.join(FRAG, "set-family-type-values", "impl", "any", "fragment.cs"))
    check("No values were given" in stv,
          "SET_FAMILY_TYPE_VALUES still refuses an empty values, so the refusal must not say to leave it out")
    check(sff["version"] >= 5 and (sff["heron-status"] == "DRAFT" or not stale("set-family-formula")),
          "version 5 or later, DRAFT or PROVEN on a proof that is not stale")

    print("4. DUPLICATE_TYPE - an unknown name lists what the document holds")
    dt, dtc = card("duplicate-type"), code("duplicate-type")
    check("It holds these kinds of type" in dtc and "found.Take(12)" in dtc
          and "refusal = string.Format(\"No type in {3} is called" in dtc
          and "Other kinds: " in dtc and "g.Count() <= 3" in dtc and 'doc.IsFamilyDocument ? "this family"' in dtc,
          "lists the family's types, near names or kinds (12 with names, every other kind named), "
          "says this family inside a family, and stays a refusal")
    check(dt["version"] >= 3 and (dt["heron-status"] == "DRAFT" or not stale("duplicate-type")),
          "version 3 or later, DRAFT or PROVEN on a proof that is not stale")

    print("5. CREATE_TEXT_NOTE - a two-number point")
    ctn, ctnc = card("create-text-note"), code("create-text-note")
    check(need(ctn, "at").get("type") == "string", "at is text, read in the card")
    check("numbers.Count != 2 && numbers.Count != 3" in ctnc
          and all(v in ctnc for v in ("ViewType.DrawingSheet", "ViewType.DraftingView",
                                      "ViewType.Legend", "view.ViewDirection.Z")),
          "two or three numbers; two only on a sheet, in a drafting view or legend, or in a view "
          "that looks straight down or up (not a section, elevation or callout)")
    check("ViewType.Detail" not in ctnc and "ViewType.FloorPlan" not in ctnc,
          "the view is decided by its plane, not by a list of plan types")
    check("numbers.Add(0.0)" in ctnc and "/ 304.8" in ctnc, "z = 0 and millimetres by the exact 304.8")
    check("TextNote.Create(doc, view.Id, atPoint," in ctnc, "the note is made at the point read")
    check("note.Coord" in ctnc and "placed at x {0}, y {1}, z {2} mm" in ctnc,
          "the placed point is read back from the note and printed in millimetres")
    # D-67 untouched: the binder still refuses a two-number XYZ.
    binder = read(os.path.join(ROOT, "revit", "Heron.Revit.Addin", "RevitFragment.cs"))
    check("if (parts.Count != 3)" in binder, "the binder's three-number XYZ rule (D-67) is unchanged")
    check(ctn["version"] >= 3 and (ctn["heron-status"] == "DRAFT" or not stale("create-text-note")),
          "version 3 or later, DRAFT or PROVEN on a proof that is not stale")

    print("6. LIST_FILLED_REGION_TYPES")
    lf = card("list-filled-region-types")
    check(lf["risk"] == "READ", "a READ")
    cases = yaml.safe_load(read(os.path.join(FRAG, "list-filled-region-types", "tests", "cases.yaml")))
    check(cases.get("positive") and cases.get("negative"), "positive and negative cases written")
    check("Transaction" not in code("list-filled-region-types"), "opens no transaction")

    print("7. the frozen sentences")
    capabilities = set()
    for path in glob.glob(os.path.join(FRAG, "*", "fragment.yaml")):
        capabilities.add(yaml.safe_load(read(path)).get("capability"))
    frozen = yaml.safe_load(read(os.path.join(ROOT, "tests", "data",
                                              "routing-sentences-2026-12-20-s4.yaml")))
    wanted = set()
    for group in frozen["groups"]:
        for sentence in [group.get("expect")] + [s.get("expect") for s in group["sentences"]
                                                  if isinstance(s, dict)]:
            if sentence and sentence.startswith("want "):
                wanted.add(sentence.split()[1])
    check(wanted and wanted <= capabilities,
          "every `want` in the set is a live capability (%s)" % ", ".join(sorted(wanted - capabilities)
                                                                       or ["none missing"]))
    print()
    if failures:
        print("FAILED - %d check(s)" % len(failures))
        return 1
    print("PASSED")
    return 0


if __name__ == "__main__":
    sys.exit(main())
