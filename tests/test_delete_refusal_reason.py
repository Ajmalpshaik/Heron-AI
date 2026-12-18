#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
DELETE_ELEMENTS says WHY Revit refused an element, read as text.

    python tests/test_delete_refusal_reason.py

WHY THIS EXISTS
---------------
Row 5b-2140 (GitHub issue #1685). Building "heron family" from Metric
Window.rft on Revit 2024, deleting the template's Height dimension (id 146)
came back `refused [146]` with `refusedWhy` empty. In version 5's delete loop
an id whose `doc.Delete` returned nothing, or threw, was added to `refused`
and Revit's message was dropped - `catch (Exception)` with no variable - so
nobody could say why.

Version 6 keeps, per refused id, what Revit said - the exception's message,
or that Revit removed nothing - and puts it in `refusedWhy` beside the id.
This pins that, so undoing it turns this red.

WHAT IT CHECKS
  1. The card is DRAFT at version 6 and its contract says refusedWhy names
     each refused id with Revit's reason.
  2. The delete loop's catch keeps the exception and writes its message with
     the id; an empty return writes "Revit removed nothing" with the id.
  3. Those reasons reach `refusedWhy`, and only when the count check did not
     stop - its STOPPED words are never overwritten.
  4. The test plan has a case for a refusal with its reason.

Comments are removed before the C# is read, so a rule described in words does
not count.

WHAT IT CANNOT DO
Run it. NEEDS REAL REVIT - NEEDS-CHECKING Group QV, item QV8.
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

CARD = os.path.join(ROOT, "brain", "fragments", "delete-elements")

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


print("1. The card: DRAFT at version 6 or later, its contract naming the reason")
card = read("fragment.yaml")
status = re.search(r"^heron-status:\s*(\S+)", card, re.M)
version = re.search(r"^version:\s*(\d+)", card, re.M)
status = status.group(1) if status else None
version = int(version.group(1)) if version else None
check(version is not None and version >= 6 and (status == "DRAFT" or proven_on_current_proof("delete-elements")),
      "delete-elements is DRAFT at version 6 or later - its C# moved - or PROVEN again on a proof of this code (read %s %s)" % (status, version))
block = re.search(r"- name: refusedWhy\n(.*?)(?=\n    - name: )", card, re.S)
words = re.sub(r"\s+", " ", block.group(1)) if block else ""
check("Version 6" in words and "each id" in words,
      "the contract's refusedWhy says version 6 names each refused id with Revit's reason")

print("2. The delete loop keeps what Revit said, per id")
code = code_of()
real = code.find("var went = doc.Delete(id);")
check(real >= 0, "the real delete of each id is found")
loop = code[real:] if real >= 0 else ""
empty = re.search(r"if \(went == null \|\| went\.Count == 0\) \{ refused\.Add\(id\); "
                  r"refusedReasons\.Add\(id \+ \": Revit removed nothing", loop)
check(empty is not None,
      "an empty return is refused WITH \"Revit removed nothing\" beside the id")
thrown = re.search(r"catch \(Exception (\w+)\) \{ refused\.Add\(id\); "
                   r"refusedReasons\.Add\(id \+ \": \" \+ \1\.Message\); \}", loop)
check(thrown is not None,
      "a thrown delete is refused WITH the exception's own message beside the id")
check(not re.search(r"catch \(Exception\) \{ refused\.Add\(id\); \}", code),
      "no refusal drops Revit's message any more (catch (Exception) with no variable)")

print("3. The reasons reach refusedWhy, and never over the count check's words")
check("var refusedReasons = new List<string>();" in code, "a list of per-id reasons is kept")
after = re.search(r"if \(refusedReasons\.Count > 0\) refusedWhy = (.*?\.ToArray\(\)\))", code)
check(after is not None and after.start() > real >= 0,
      "after the loop, the per-id reasons are written to refusedWhy")
check(after is not None and "string.Join(\"; \", refusedReasons" in after.group(1),
      "every refused id's reason is in it, not only the first")
stop = code.find("var deleteNow = refusedWhy.Length > 0 ? new List<ElementId>() : askedIds;")
check(stop >= 0 and (after is None or stop < after.start()),
      "the loop runs only when the count check did not stop, so its STOPPED words stand")

print("4. The test plan has the case")
cases = read("tests", "cases.yaml")
check("VERSION 6" in cases and "146" in cases,
      "cases.yaml has a version 6 case: a refused element with Revit's reason")

print()
print("%d passed, %d failed" % (passes[0], len(failures)))
sys.exit(1 if failures else 0)
