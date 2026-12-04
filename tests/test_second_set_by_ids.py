#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   14
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
CHECK_MINIMUM_CLEARANCE and FIND_NEAREST_ELEMENTS take an optional second set
by element ids, `against`, the way FIND_CLASHES does - and one set against
itself stays the default.

    python tests/test_second_set_by_ids.py

WHY IT EXISTS - ROW 135, ISSUE #917
-----------------------------------
Both cards said "two sets" and could only ever be handed one: `targets`
declares `binds: elements`, so the second set was filled from the first and
no caller could give a different one. "Duct to beam clearance" and "which FCU
is nearest each diffuser" asked for two sets and got one. The owner accepted on
2026-12-03 the recommendation on #917 (Q2): add an optional second set by ids,
the same way Find Clashes takes `against`, to both; one set stays the default.

WHAT IT CHECKS, AS TEXT
  1. THE CARDS. Each declares `against` as FIND_CLASHES does - an id list from
     the request, optional, left out reading "none" - and still declares
     `targets` bound to `elements`, so one set stays the default. Each is DRAFT
     at a version above the one its proof measured, and its proof is kept.
  2. THE C#. With comments removed: `against` drops every no-element id, so
     "none" is an empty set and never a set of one invalid id; what is left is
     looked up in this model; and that list - not `targets` - is the second
     set when it is not empty. An id not in this model is counted, never
     dropped in silence, and never sends the run back to the one set.
  3. THE CASES. Each card's tests/cases.yaml has a positive and a negative
     case that names `against`.
  4. THE OWED RUN. A NEEDS-CHECKING group names both cards and `against`.

Comments are removed before the C# is read, so a rule written in words does
not count.

WHAT IT CANNOT DO
Run either fragment. That a selection of beams given as `against` is measured
against a filter of ducts in Revit, and that the gaps read the same as the
Measure tool, is NEEDS REAL REVIT - the group this suite names.
"""

import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))
import heron_fragment as HF                                     # noqa: E402

# slug -> the version whose C# the kept proof measured.
CARDS = {
    "check-minimum-clearance": 5,
    "find-nearest-elements": 2,
}

failures = []
passes = [0]


def check(ok, what):
    print("  %-5s %s" % ("ok" if ok else "FAIL", what))
    if ok:
        passes[0] += 1
    else:
        failures.append(what)


def read(path):
    with io.open(path, encoding="utf-8") as handle:
        return handle.read().replace("\r\n", "\n")


def code_only(text):
    """The C# with its comments removed and its strings kept."""
    out = []
    i, n = 0, len(text)
    while i < n:
        c = text[i]
        if c == '"':
            j = i + 1
            while j < n and text[j] != '"':
                j += 2 if text[j] == "\\" else 1
            out.append(text[i:j + 1])
            i = j + 1
        elif text.startswith("//", i):
            while i < n and text[i] != "\n":
                i += 1
        elif text.startswith("/*", i):
            end = text.find("*/", i + 2)
            i = n if end < 0 else end + 2
        else:
            out.append(c)
            i += 1
    return "".join(out)


def need(card, name):
    for entry in card.needs():
        if entry.get("name") == name:
            return entry
    return None


def the_cards(library):
    print("1. The cards declare `against` as FIND_CLASHES does, and keep one set as the default")
    clashes = library.get("find-clashes")
    model = need(clashes, "against") if clashes else None
    check(model is not None, "FIND_CLASHES still declares `against` - the shape copied")
    for slug, proved in sorted(CARDS.items()):
        card = library.get(slug)
        check(card is not None, "%s is in the library" % slug)
        if card is None:
            continue
        given = need(card, "against")
        check(given is not None, "%s declares `against`" % slug)
        if given is not None and model is not None:
            check(given.get("type") == model.get("type"),
                  "%s: `against` is %s, as FIND_CLASHES's" % (slug, model.get("type")))
            check(HF.need_source(given) == "request",
                  "%s: `against` comes from the request" % slug)
            check(HF.need_may_be_absent(given),
                  "%s: `against` may be left out" % slug)
            check(HF.need_absent_text(given) == HF.need_absent_text(model) == "none",
                  "%s: left out, `against` reads \"none\"" % slug)
        targets = need(card, "targets")
        check(targets is not None and HF.need_binds(targets) == "elements",
              "%s: `targets` still binds `elements` - one set stays the default" % slug)
        doc = need(card, "doc")
        check(doc is not None and HF.need_source(doc) == "ambient",
              "%s: `doc` is ambient, to look the ids up in" % slug)
        version = int(card.data.get("version") or 0)
        check(version > proved,
              "%s: version %d, above the %d its proof measured" % (slug, version, proved))
        # Or PROVEN again: re-run and signed on 2026-12-03 or later, on the code as it now is.
        signed = str((card.data.get("proof") or {}).get("date") or "")
        check(card.status == "DRAFT" or (card.status == "PROVEN" and signed >= "2026-12-03"),
              "%s is DRAFT until one Revit run proves the new C# (D-30), or PROVEN by that run - "
              "not %s" % (slug, card.status))
        check(bool(card.data.get("proof")), "%s: the old proof is kept as the record" % slug)


def the_code(library):
    print("2. The C# takes `against` as the second set when it names anything")
    for slug in sorted(CARDS):
        path = os.path.join(ROOT, "brain", "fragments", slug, "impl", "any", "fragment.cs")
        code = code_only(read(path)) if os.path.isfile(path) else ""
        check(bool(code), "%s: impl/any/fragment.cs is there" % slug)
        flat = re.sub(r"\s+", " ", code)
        check(re.search(r"\(\s*against\s*\?\?\s*new List<ElementId>\(\)\s*\)", flat) is not None,
              "%s: a null `against` is an empty set" % slug)
        check("id != ElementId.InvalidElementId" in flat,
              "%s: every no-element id is dropped - \"none\" is empty, never one invalid id" % slug)
        check(re.search(r"doc\.GetElement\(\s*id\s*\)", flat) is not None,
              "%s: each id left is looked up in this model" % slug)
        check(re.search(r"againstGiven\s*\?\s*\w+\s*:\s*targets", flat) is not None,
              "%s: the second set is `against`'s elements when it names any, else `targets`"
              % slug)
        check(re.search(r"againstMissing\.Add\(\s*id\s*\)", flat) is not None,
              "%s: an id not in this model is counted, never dropped in silence" % slug)
        check("against" in flat and "Second set" in flat,
              "%s: the answer says which second set was measured" % slug)


def the_cases():
    print("3. Each card's cases name `against`, positive and negative")
    for slug in sorted(CARDS):
        text = read(os.path.join(ROOT, "brain", "fragments", slug, "tests", "cases.yaml"))
        halves = re.split(r"^negative:\s*$", text, flags=re.M)
        positive = halves[0]
        negative = halves[1] if len(halves) > 1 else ""
        negative = re.split(r"^second_route:\s*$", negative, flags=re.M)[0]
        check("`against`" in positive, "%s: a positive case names `against`" % slug)
        check("`against`" in negative, "%s: a negative case names `against`" % slug)


def the_owed_run():
    print("4. The Revit run each card now owes is written in NEEDS-CHECKING")
    folder = os.path.join(ROOT, "docs", "needs-checking")
    found = False
    for name in sorted(os.listdir(folder)):
        if not name.startswith("group-"):
            continue
        text = read(os.path.join(folder, name))
        if ("CHECK_MINIMUM_CLEARANCE" in text and "FIND_NEAREST_ELEMENTS" in text
                and "`against`" in text and "#917" in text):
            found = True
            break
    check(found, "a NEEDS-CHECKING group names both cards, `against` and issue #917")


def main():
    found, _ = HF.load_all()
    library = dict((f.slug, f) for f in found.values())
    the_cards(library)
    print()
    the_code(library)
    print()
    the_cases()
    print()
    the_owed_run()

    print()
    if failures:
        print("FAILED - %d check(s), %d passed:" % (len(failures), passes[0]))
        for one in failures:
            print("  - %s" % one)
        return 1
    print("PASSED - %d checks. Written as text; how it behaves in Revit is NEEDS REAL REVIT."
          % passes[0])
    return 0


if __name__ == "__main__":
    sys.exit(main())
