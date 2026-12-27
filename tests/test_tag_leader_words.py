#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A leader word TAG_ELEMENTS_IN_VIEW does not know is refused, never read as none.

    python tests/test_tag_leader_words.py

Row 5b-2426, seen on Revit 2024, 2026-12-27: leader "yes", "true" and "always"
each placed the tags with no leader, and the reply said nothing about the word.

WHAT IT HOLDS, read out of the card's own C#:
  1. what each word means - none, straight and L as before, yes / true / on
     straight, no / false / off none, a blank none, and any other word nothing;
  2. a word that means nothing fills `refused`, and then no element is looked at;
  3. the door reads that reply REFUSED: `refused` is declared, and is text.

WHAT IT CANNOT DO: run any of it in Revit. That is a check in NEEDS-CHECKING.
"""

import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))

import heron_fragment as HF                                       # noqa: E402

CARD = os.path.join(ROOT, "brain", "fragments", "tag-elements-in-view")
FAILURES = []


def check(ok, what):
    print("  %-5s %s" % ("ok" if ok else "FAIL", what))
    if not ok:
        FAILURES.append(what)


def code():
    with io.open(os.path.join(CARD, "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
        return re.sub(r"^\s*//.*$", "", handle.read(), flags=re.M)


def meaning(text):
    """word -> what the card reads it as, out of the C# itself; {} when it is
    not written so."""
    found = re.search(r"var leaderMode =\s*(.*?);", text, re.S)
    words = {}
    for clause, mode in re.findall(r"((?:leaderSaid == \"[^\"]*\"(?: \|\| )?)+) \? \"([^\"]*)\"",
                                   found.group(1) if found else ""):
        for word in re.findall(r"leaderSaid == \"([^\"]*)\"", clause):
            words.setdefault(word, mode)
    return words


def main():
    text = code()
    words = meaning(text)
    print("1. What each word means")
    for word, wanted in (("none", "none"), ("", "none"), ("no", "none"), ("false", "none"),
                         ("straight", "straight"), ("yes", "straight"), ("true", "straight"),
                         ("l", "l")):
        check(words.get(word) == wanted, '"%s" is %s - read as %r' % (word, wanted, words.get(word)))
    check(words and "always" not in words, '"always" is no word this knows')
    check(re.search(r'wantLeader = leaderMode == "l" \|\| leaderMode == "straight"', text) is not None,
          "straight and L draw a leader, as before")

    print("2. A word that means nothing is refused, and nothing is tagged")
    check(re.search(r'var refused = leaderMode != "" \? ""\s*: "\'" \+ leader\.Trim\(\) \+ "\' is not a leader',
                    text) is not None, "`refused` names the word that was given")
    said = re.search(r"var refused = .*?;", text, re.S)
    check(said is not None and all(w in said.group(0) for w in ("none", "straight", "L,", "NOTHING WAS TAGGED")),
          "and says the words there are")
    check(len(re.findall(r"foreach \(var element in elements\)", text)) == 0
          and re.search(r'foreach \(var element in refused == "" \? (?:elements|inOrder) : new List<Element>\(\)\)', text)
          is not None, "no element is looked at once it is refused")

    print("3. The door reads it as REFUSED")
    declared = [p for p in HF.load(CARD).provides()
                if isinstance(p, dict) and p.get("name") == "refused"]
    check(declared and declared[0].get("type") == "string" and declared[0].get("role") == "refusal",
          "`refused` is declared, as one sentence")

    print("")
    if FAILURES:
        print("%d FAILED" % len(FAILURES))
        return 1
    print("All of it holds. NONE OF THIS IS A RUN IN REVIT.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
