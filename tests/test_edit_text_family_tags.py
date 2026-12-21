#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
EDIT_TEXT_VALUES field Family finds a TAG's family through its type.

    python tests/test_edit_text_family_tags.py

WHY THIS EXISTS
---------------
Row 5b-2268. On a real job (Revit 2024, 2026-12-03) 15 Mechanical Equipment
Tags were handed to EDIT_TEXT_VALUES with field Family to rename their tag
family, and version 10 refused them: "nothing handed in belongs to a loaded
family ... system families such as walls, ducts and pipes have no family to
rename". It found a family only from a Family, a FamilySymbol or a
FamilyInstance, and a tag is none of those.

Version 11 reads the TYPE of anything else handed in; a type that is a
FamilySymbol gives its family. The refusal says "system family" only for
elements whose type is a system type. This pins both, so undoing either
turns this red.

WHAT IT CHECKS
  1. The card is DRAFT at version 11 or later (or PROVEN again on a proof of this code).
  2. In the field Family loop, after the three old routes, an element's type is
     read with GetTypeId and taken as a FamilySymbol's family - before the
     element is put in `absent`.
  3. The refusal no longer says "system families such as walls" whatever was
     handed in: it counts elements of a system type apart from those with no
     type, and the lead "nothing handed in belongs to a loaded family ...
     NOTHING WAS RENAMED" is kept.
  4. The guards stay: more than one family, in-place, the name clash.
  5. The test plan has a VERSION 11 tag case and a wall negative.

Comments are removed before the C# is read, so a rule described in words does
not count.

WHAT IT CANNOT DO
Run it. NEEDS REAL REVIT - NEEDS-CHECKING Group TB.
"""

import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SLUG = "edit-text-values"
CARD = os.path.join(ROOT, "brain", "fragments", SLUG)


def proven_on_current_proof(slug):
    """PROVEN on a proof that still matches the card, read by Heron's own
    `proof_is_stale()`."""
    try:
        sys.path.insert(0, os.path.join(ROOT, "brain"))
        import heron_fragment as _hf
        frag = _hf.load(os.path.join(ROOT, "brain", "fragments", slug))
        return frag.status == "PROVEN" and not frag.proof_is_stale()
    except Exception:                                   # noqa: BLE001 - reads as not proven
        return False


failures = []
passes = [0]


def check(ok, what):
    print("  %-5s %s" % ("ok" if ok else "FAIL", what))
    if ok:
        passes[0] += 1
    else:
        failures.append(what)


def read(*parts):
    with io.open(os.path.join(CARD, *parts), encoding="utf-8") as handle:
        return handle.read()


def code_of():
    """The card's C# with // and /* */ comments removed - strings kept."""
    text = read("impl", "any", "fragment.cs")
    out, i, n = [], 0, len(text)
    while i < n:
        c = text[i]
        if c == '"':
            j = i + 1
            while j < n and text[j] != '"':
                j += 2 if text[j] == "\\" else 1
            out.append(text[i:j + 1])
            i = j + 1
        elif text.startswith("//", i):
            j = text.find("\n", i)
            i = n if j < 0 else j
        elif text.startswith("/*", i):
            j = text.find("*/", i)
            i = n if j < 0 else j + 2
        else:
            out.append(c)
            i += 1
    return re.sub(r"\s+", " ", "".join(out))


print("1. The card: DRAFT at version 11")
card = read("fragment.yaml")
status = re.search(r"^heron-status:\s*(\S+)", card, re.M)
version = re.search(r"^version:\s*(\d+)", card, re.M)
status = status.group(1) if status else None
version = int(version.group(1)) if version else None
check(version is not None and version >= 11 and (status == "DRAFT" or proven_on_current_proof(SLUG)),
      "edit-text-values is version 11 or later (12 since 2026-12-20, row 5b-2317, a deliberate C# change) and DRAFT - its C# moved - or PROVEN again on a proof "
      "of this code (read %s %s)" % (status, version))

print("2. Field Family reads the type of anything else handed in")
code = code_of()
start = code.find("if (refused == null && editingFamily)")
check(start >= 0, "the field Family block is found")
block = code[start:] if start >= 0 else ""
absent_at = block.find("if (family == null) { absent.Add(element.Id); continue; }")
check(absent_at >= 0, "an element with no family still lands in `absent`")
instance_at = block.find("var instance = element as FamilyInstance;")
type_route = re.search(r"element\.GetTypeId\(\).*?doc\.GetElement\(typeId\) as FamilySymbol.*?"
                       r"family = typeSymbol\.Family;", block)
check(type_route is not None, "the element's type is read and a FamilySymbol's family taken")
check(type_route is not None and 0 <= instance_at < type_route.start() < absent_at,
      "the type route comes after the FamilyInstance route and before `absent`")

print("3. The refusal names system families only for system types")
refusal_at = block.find("if (families.Count == 0)")
refusal = block[refusal_at:block.find("else if (families.Count > 1)")] if refusal_at >= 0 else ""
check("nothing handed in belongs to a loaded family, so NOTHING WAS RENAMED" in refusal,
      "the refusal's lead words are kept")
check("system families such as walls, ducts and pipes have no family to rename" not in refusal,
      "the refusal no longer blames system families whatever was handed in")
check(re.search(r"if \(systemTyped > 0\) why\.Add\(.*?system family's type", refusal) is not None,
      "\"system family\" is said only when systemTyped > 0")
check("!(type is FamilySymbol)" in refusal and "with no type at all" in refusal,
      "a system type is one that is no FamilySymbol; no type at all is counted apart")

print("4. The other guards stand")
check("covers {0} different families" in block, "more than one family is refused")
check("families[0].IsInPlace" in block, "an in-place family is refused")
check("the new family name clashes, so NOTHING WAS RENAMED" in block,
      "the name clash is checked before the rename")

print("5. The test plan has the cases")
cases = read("tests", "cases.yaml")
check("VERSION 11. Two door tags" in cases, "cases.yaml has a version 11 tag-family case")
check("VERSION 11 - NEGATIVE. Two walls" in cases, "cases.yaml has a version 11 wall negative")

print()
print("%d passed, %d failed" % (passes[0], len(failures)))
sys.exit(1 if failures else 0)
