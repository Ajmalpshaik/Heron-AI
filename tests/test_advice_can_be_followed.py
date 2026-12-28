#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   18
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
What a card tells a chat to run next has to be something Heron lets it run.

    python tests/test_advice_can_be_followed.py             # this repository
    python tests/test_advice_can_be_followed.py <folder>    # another copy of it

WHY THIS EXISTS
---------------
Row 5b-2991. OFFSET_MEP_SECTION's reply said to run FIT_MEP_JOINTS on `runs`. That
tool reads `elements`, nothing it left was called that, and Heron refused the call
the chat had been told to make.

HOW
---
Every live card's own words - its text and its code's sentences - are read for
"OTHER_CAPABILITY on `name`", where `name` is something this card leaves. The server's
own mcp/server/heron_chain_fit.py then says what would fill the other tool's need, and
it has to be that name. A proof is a record of what was said once and is not read.

WHAT IT CANNOT SEE: advice put another way, and the methods in brain/skills, which
are read by a person. And it is not a Revit.
"""

import io
import os
import re
import sys

ROOT = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else os.path.dirname(
    os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))

import yaml                                                     # noqa: E402
import heron_chain_fit as FIT                                   # noqa: E402

LIBRARY = os.path.join(ROOT, "brain", "fragments")

#: Read as wrong today, and not by its advice: CONNECT_AIR_TERMINALS hands on `elements`
#: since its version 7, and only the note of what version 6 said still trips the reader.
#: Another change has that card. IT MAY ONLY SHRINK: a line here whose
#: advice has come right, or is gone, fails until it is taken out.
KNOWN = {
    ("connect-air-terminals", "FIT_MEP_JOINTS", "runs"),
}

#: "FIT_MEP_JOINTS on `runs`", with a status in brackets or not.
ADVICE = re.compile(r"\b([A-Z][A-Z0-9]*(?:_[A-Z0-9]+)+)(?:\s*\([A-Z, a-z]+\))?,?\s+on\s+(?:its\s+|the\s+)?`(\w+)`")
#: Where a card's own words end and its record begins.
RECORD = re.compile(r"^(?:proof|proof-held|second-proof|superseded-by):", re.MULTILINE)

FAILURES = []


def check(condition, message):
    print("  %s  %s" % ("ok  " if condition else "FAIL", message))
    if not condition:
        FAILURES.append(message)
    return condition


def joined(text):
    """The text with a sentence broken over lines, comments or C# strings made one."""
    text = re.sub(r'"\s*\n\s*\+\s*\$?@?"', "", text)
    return re.sub(r"\s*\n\s*(?://|#)?\s*", " ", text)


def own_words(text):
    """A card without its proofs: each runs to the next line that starts a key."""
    kept, inside = [], False
    for line in text.splitlines():
        if re.match(r"^[A-Za-z]", line):
            inside = bool(RECORD.match(line))
        if not inside:
            kept.append(line)
    return "\n".join(kept)


def library():
    cards = {}
    for folder in sorted(os.listdir(LIBRARY)):
        card = os.path.join(LIBRARY, folder, "fragment.yaml")
        code = os.path.join(LIBRARY, folder, "impl", "any", "fragment.cs")
        if not os.path.isfile(card) or not os.path.isfile(code):
            continue
        with io.open(card, encoding="utf-8") as fh:
            text = fh.read()
        with io.open(code, encoding="utf-8") as fh:
            source = fh.read()
        read = yaml.safe_load(text)
        if read.get("heron-status") == "DEPRECATED":
            continue
        contract = read.get("contract") or {}
        cards[folder] = {"capability": read.get("capability"), "text": text, "source": source,
                         "provides": contract.get("provides") or [], "needs": contract.get("needs") or []}
    return cards


def advice(folder, cards):
    """(other card, name) for each thing this card says to run on what it leaves."""
    card = cards[folder]
    by_capability = dict((c["capability"], f) for f, c in cards.items())
    leaves = set(p.get("name") for p in card["provides"] if isinstance(p, dict))
    said = set()
    for words in (own_words(card["text"]), card["source"]):
        for capability, name in ADVICE.findall(joined(words)):
            if name in leaves and by_capability.get(capability, folder) != folder:
                said.add((capability, by_capability[capability], name))
    return sorted(said)


def filled_by(card, other):
    """The names of this card's results the other tool would be handed, by the
    server's own rule. Built as heron_mcp_server's _chain_step builds a step."""
    steps = [{"capability": card["capability"], "provides": card["provides"], "needs": card["needs"],
              "code": FIT.without_comments(card["source"])}]
    if FIT.refusal(other["capability"], other["needs"], "the step before", steps):
        return []
    carried = [FIT._carried(need, steps) for need in FIT.from_chain(other["needs"])]
    return [one[0] for one in carried if one]


def main():
    print("What a card says to run next can be run (row 5b-2991)")
    cards = library()
    check(len(cards) > 300, "the live library was read - %d cards" % len(cards))

    print("1. The rule, on made-up cards")
    leaves = {"capability": "MAKE_IT", "needs": [], "source": "", "text": "Run\n  # FIT_IT on `runs`.\nproof:\n  x: FIT_IT on `old`",
              "provides": [{"name": "runs", "type": "IList<Element>"}, {"name": "old", "type": "IList<Element>"}]}
    takes = {"capability": "FIT_IT", "needs": [{"name": "elements", "type": "IList<Element>"}], "source": "", "text": "", "provides": []}
    pair = {"make-it": leaves, "fit-it": takes}
    check(advice("make-it", pair) == [("FIT_IT", "fit-it", "runs")], "advice is found over a line break, and not in a proof")
    check("runs" not in filled_by(leaves, takes), "`runs` does not fill `elements`")
    takes["needs"][0]["binds"] = "runs"
    check(filled_by(leaves, takes) == ["runs"], "and does when the other card binds it")

    print("2. The live library")
    wrong = set()
    found = 0
    for folder in sorted(cards):
        for capability, other, name in advice(folder, cards):
            found += 1
            if name in filled_by(cards[folder], cards[other]):
                check(True, "%s: %s on `%s`" % (folder, capability, name))
                continue
            wrong.add((folder, capability, name))
            if (folder, capability, name) in KNOWN:
                print("  known %s: %s does not read `%s`" % (folder, capability, name))
            else:
                check(False, "%s says to run %s on `%s`, and that is not what %s would be handed"
                      % (folder, capability, name, capability))
    check(found > 0, "the reader finds advice at all - %d" % found)
    for gone in sorted(KNOWN - wrong):
        check(False, "%s: %s on `%s` is right now, or no longer said - take it out of KNOWN" % gone)

    if FAILURES:
        print("\n%d FAILED" % len(FAILURES))
        return 1
    print("\nAll of it holds. NONE OF THIS IS A RUN IN REVIT.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
