#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A run that worked does not read as refused - row 120, the owner's answer on
issue #912, 2026-12-03.

    python tests/test_success_notes.py

create-mep-system-type appended "'X' was copied from 'Y' and is classified Z"
to `refused` on every type it made, and create-room-elevations appended "N
elevation(s) made, pointing in the marker's DEFAULT directions" on every room
it elevated - so a success printed as "refused 1 item(s)" (Article 27). Each
sentence is now the card's `note` output, its words unchanged.

WHAT IT HOLDS, read from the files - nothing here runs in Revit:
  1. Each sentence is assigned to `note` and never added to `refused`.
  2. Each card declares `note` (a string, never a result) and is DRAFT at
     version 2, because its C# moved under a PROVEN proof (D-30).
  3. Each card's `refused` is a declared refusal (row 5b-1505).
"""

import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))

import heron_fragment as HF                                       # noqa: E402

FAILURES = []

CARDS = {
    "create-mep-system-type": "was copied from '{1}' and is classified",
    "create-room-elevations": "elevation(s) made, pointing in the marker's DEFAULT",
}


def check(condition, what):
    print("  %s  %s" % ("ok  " if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def main():
    for slug, words in sorted(CARDS.items()):
        print(slug)
        folder = os.path.join(ROOT, "brain", "fragments", slug)
        code = io.open(os.path.join(folder, "impl", "any", "fragment.cs"),
                       encoding="utf-8").read()
        at = code.find(words)
        before = code[max(0, at - 220):at]
        check(at >= 0, "the sentence is still there, word for word")
        check(re.search(r"note\s*=\s*string\.Format\(\s*\"[^\"]*$", before) is not None,
              "it is assigned to note")
        check("refused.Add(" not in before.split("\n")[-2:][0] + before.split("\n")[-1],
              "and never added to refused")
        check(re.search(r"\bstring note = null;", code) is not None,
              "note starts null - nothing to say when nothing was made")
        card = HF.load(folder)
        roles = dict((p.get("name"), p) for p in card.provides())
        note = roles.get("note") or {}
        check(note.get("type") == "string" and HF.provide_role(note) != "result",
              "the card declares note, a string that is never a finding")
        # At least 2: a later version (create-room-elevations v3, row 5b-2169)
        # keeps the note. Either DRAFT, or PROVEN again on a proof signed on
        # 2026-12-03 or later - the night re-proofs, or the version-3 proof of 2026-12-04.
        proved = str((card.data.get("proof") or {}).get("date") or "")
        check(int(card.data.get("version") or 0) >= 2
              and (card.status == "DRAFT"
                   or (card.status == "PROVEN" and proved >= "2026-12-03")),
              "and is DRAFT at version 2 or later, its C# having moved under a proof, or PROVEN "
              "again on the code as it now is (%s v%s)"
              % (card.status, card.data.get("version")))
        check(HF.provide_role(roles.get("refused") or {}) == "refusal",
              "its refused is a declared refusal")
        print()
    if FAILURES:
        print("%d failure(s):" % len(FAILURES))
        for failure in FAILURES:
            print("  - %s" % failure)
        return 1
    print("A run that worked says so in its note, never in refused.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
