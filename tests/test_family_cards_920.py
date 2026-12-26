#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The three family cards the owner's answers on issue #920 changed, read as text.

    python tests/test_family_cards_920.py

WHY THIS EXISTS
---------------
On 2026-12-03 the owner (Ajmal PS) accepted every recommendation on GitHub
issue #920 ("Your decision: family tools"). Three of them moved a card's C#:

  5b-1482  LABEL_FAMILY_DIMENSION v4 - relabelExisting changes (or, with no
           parameter, clears) the label of the ONE labelled dimension between
           two planes; and a parameter that labels one pair of planes may
           label a second pair that shares NO plane with the first.
  5b-295   REPORT_FAMILY_FORMS v8 - a solid in a join or cut no longer reads
           "0 L"; every join or cut carries its own volume.
  5b-1826  DRAW_FAMILY_DETAIL_LINES v3 - a view named "FloorPlan: Level 1",
           "Floor Plan: Level 1" or by its element id, after the plain name.

Each moved a PROVEN card back to DRAFT at a raised version (D-30). This pins
what each change says, so that undoing one turns this red.

WHAT IT CHECKS
  1. Each card is DRAFT at the new version, and declares what it added.
  2. LABEL_FAMILY_DIMENSION: the relabel sets or clears FamilyLabel on the
     one dimension found and reads it back; the refusal of a parameter's
     second label is reached only when the two pairs SHARE a plane.
  3. REPORT_FAMILY_FORMS: a combination's own volume is read and listed, and
     a solid in a join that reads no volume says so instead of "0 L".
  4. DRAW_FAMILY_DETAIL_LINES: the plain name is tried first, then
     "Kind: Name" through a kind reading that knows the Project Browser's
     words, then the element id; a shared name is refused with each view's
     kind and id.

Comments are removed before the C# is read, so a rule described in words does
not count.

WHAT IT CANNOT DO
Run any of them. Every one is NEEDS REAL REVIT - NEEDS-CHECKING Group RZ.
"""

import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

def proven_on_current_proof(slug):
    """PROVEN on a proof that still matches the card - read by Heron's own
    `proof_is_stale()`, which knows a proof signed from 2026-12-03 covers the
    contract as well as impl/ (row 5b-1153). A plain `fingerprint()` hashes
    impl/ alone and read every such proof stale."""
    try:
        sys.path.insert(0, os.path.join(ROOT, "brain"))
        import heron_fragment as _hf
        frag = _hf.load(os.path.join(ROOT, "brain", "fragments", slug))
        return frag.status == "PROVEN" and not frag.proof_is_stale()
    except Exception:                                   # noqa: BLE001 - reads as not proven
        return False

FRAGMENTS = os.path.join(ROOT, "brain", "fragments")

failures = []
passes = [0]


def check(ok, what):
    print("  %-5s %s" % ("ok" if ok else "FAIL", what))
    if ok:
        passes[0] += 1
    else:
        failures.append(what)


def read(*parts):
    with io.open(os.path.join(FRAGMENTS, *parts), encoding="utf-8") as handle:
        return handle.read()


def code_of(card):
    """The card's C# with // and /* */ comments removed - strings kept."""
    text = read(card, "impl", "any", "fragment.cs")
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
    return "".join(out)


def squash(text):
    return re.sub(r"\s+", " ", text)


def card_head(card):
    yaml_text = read(card, "fragment.yaml")
    status = re.search(r"^heron-status:\s*(\S+)", yaml_text, re.M)
    version = re.search(r"^version:\s*(\d+)", yaml_text, re.M)
    return (status.group(1) if status else None,
            int(version.group(1)) if version else None,
            yaml_text)


def need_names(yaml_text, section):
    block = re.search(r"^  " + section + r":\n(.*?)(?=^  \w+:|^\S)", yaml_text, re.M | re.S)
    return re.findall(r"^    - name: (\w+)", block.group(1), re.M) if block else []


print("1. The cards: DRAFT at the new version, declaring what they added")
status, version, lfd_yaml = card_head("label-family-dimension")
# Version 5 (row 5b-2274) changed only the words of the not-a-Length refusal;
# what version 4 added is pinned by the checks below, so any later version
# that still carries it passes here.
check(version is not None and version >= 4 and (status == "DRAFT" or proven_on_current_proof("label-family-dimension")),
      "label-family-dimension is DRAFT at version 4 or later, or PROVEN again on a proof of this code (read %s %s)" % (status, version))
check("relabelExisting" in need_names(lfd_yaml, "needs"), "label-family-dimension needs relabelExisting")
check("replacedLabel" in need_names(lfd_yaml, "provides"), "label-family-dimension provides replacedLabel")


def draft_or_proven_again(status, yaml_text):
    """DRAFT, or PROVEN again on a proof signed on 2026-12-03 or later - the
    night run that re-ran these cards on the code as it now is."""
    if status == "DRAFT":
        return True
    proved = re.search(r"^proof:\s*\n\s+date:\s*'?(\d{4}-\d{2}-\d{2})", yaml_text, re.M)
    return status == "PROVEN" and proved is not None and proved.group(1) >= "2026-12-03"


status, version, rff_yaml = card_head("report-family-forms")
check(draft_or_proven_again(status, rff_yaml) and version is not None and version >= 8,
      "report-family-forms is DRAFT at version 8 or later, or PROVEN again on it (read %s %s)" % (status, version))
status, version, dfdl_yaml = card_head("draw-family-detail-lines")
# Version 4 (row 5b-2313) changed only which small arcs are taken; what version 3
# added is pinned by section 4, so any later version that still carries it passes.
check(version is not None and version >= 3
      and (status == "DRAFT" or proven_on_current_proof("draw-family-detail-lines")),
      "draw-family-detail-lines is DRAFT at version 3 or later, or PROVEN again on a proof of this code "
      "(read %s %s)" % (status, version))

print("2. LABEL_FAMILY_DIMENSION - a relabel, and a second pair that shares no plane")
lfd = squash(code_of("label-family-dimension"))
check("relabelTarget.FamilyLabel = clearing ? null : parameter;" in lfd,
      "the relabel sets the found dimension's label, or clears it")
check("clearing = relabelExisting && wantedParameter.Length == 0;" in lfd,
      "a relabel with no parameter named clears")
check(bool(re.search(r"if \(clearing \? labelNow != null : \(labelNow == null \|\| labelNow\.Id != parameter\.Id\)\) "
                     r"throw new InvalidOperationException", lfd)),
      "the label is read back after the regeneration and a mismatch throws")
check("measured.Count == 2 && measured.Contains(a.Item1.Id) && measured.Contains(b.Item1.Id)" in lfd,
      "the dimension relabelled measures exactly the two planes")
check("relabelCandidates.Count > 1" in lfd, "two labelled dimensions on one pair are refused, never chosen from")
same = lfd.find("if (label.Id == parameter.Id)")
window = lfd[same:same + 700] if same >= 0 else ""
check(same >= 0 and "if (shared.Count > 0)" in window and "continue;" in window,
      "a parameter's second label is refused only when the pairs share a plane")
check("one parameter may label a second pair of planes only when" in lfd,
      "the refusal says when a second pair is allowed")
check("if (refused == null && !angular && !relabelExisting)" in lfd,
      "a relabel never draws a new dimension")

print("3. REPORT_FAMILY_FORMS - a cut solid does not read 0 L")
rff = squash(code_of("report-family-forms"))
check("var combinedGeometry = c.get_Geometry(new Options());" in rff,
      "each join or cut's own geometry is read")
check("\" L as joined or cut\"" in rff, "each join or cut carries its volume")
check(bool(re.search(r"volume <= 0 && inJoin\.Count > 0 \? \", no volume read on the form itself", rff)),
      "a solid in a join that reads no volume says so instead of 0 L")

# Version 9 (issue #2210): each solid's material, in the words a modeller reads.
field = rff.find("f.get_Parameter(BuiltInParameter.MATERIAL_ID_PARAM)")
check(0 <= rff.rfind("if (f.IsSolid)", 0, field), "only a solid's material is read - a void has none")
check('(none ? "By Category" : set == null ? "not read" : set.Name)' in rff,
      "a solid with no material says By Category, never nothing, and one not found is not called By Category")
check('" (linked to " + link.Definition.Name + ")"' in rff, "a material a family parameter drives names it")
check(0 <= rff.find('" L") + material + ", subcategory "'), "the material is in the form's own line")

print("4. DRAW_FAMILY_DETAIL_LINES - a view by kind and name, or by id")
dfl = squash(code_of("draw-family-detail-lines"))
plain = dfl.find("var found = views.Where(v => string.Equals(v.Name, said, StringComparison.OrdinalIgnoreCase)).ToList();")
colon = dfl.find("var mark = said.IndexOf(':');")
check(plain >= 0 and colon > plain, "the plain name is tried before \"Kind: Name\"")
check("kindNames(v.ViewType, kindWord)" in dfl, "the kind word is read through kindNames")
for word in ("structuralplan", "rcp", "reflectedceilingplan"):
    check('"%s"' % word in dfl, "kindNames knows %r" % word)
check("EndsWith(\"s\")" in dfl, "a plural kind word is read as one")
check("v.Id.ToString() == said" in dfl, "an element id names a view, without building an ElementId")
check("\" names \" + Math.Max(found.Count, 2) + \" views - say which: \"" in dfl,
      "a shared name is refused listing each view's kind")

print()
if failures:
    print("FAILED: %d of %d" % (len(failures), len(failures) + passes[0]))
    sys.exit(1)
print("All %d checks passed. Not one of them ran a card in Revit (Group RZ)." % passes[0])
