#!/usr/bin/env python3
# Heron-Agent:  HERON-FRG-VAL-001
# Heron-Step:   7
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  brain
# See docs/29-metadata-standard.md

"""
A card's note on a value, with what was written for Heron's developers left
out - the words a modeller is shown under that value.

    plain_note(text)   the note to print

WHY. heron_fragment.need_notes lifts the comment above each need, because the
SYNTAX of a value sits there and nowhere else (FRAGMENT-ISSUES 5b-397). The
same comment also records why the need is written as it is, so a refusal for a
value left out told a modeller "`optional: true` is what lets it be left out:
the binder refuses an absent request need ..." with a decision number and a
register row after it (issue #2215).

WHAT IT TOUCHES. Only a note that names a decision, a register row, or a piece
of the add-in; every other note comes back exactly as written. In one that
does, it takes out the brackets holding such a name and the sentence about how
the card is marked, and it says the linked-models answer in plain words.
Nothing about WHAT TO TYPE is rewritten, and a note it cannot make plain is
printed as it stands: a syntax hidden costs more than a row number shown.

A door marked D-12 is a value somebody types, so an id inside quotes is never
taken for a decision.
"""

import re

#: What makes a note one of these at all.
_FOR_DEVELOPERS = re.compile(
    r"(?<![\"\w])(?:D-\d+|Q-\d+)\b|\b5b-\d+|FRAGMENT-ISSUES|NEEDS-CHECKING|"
    r"\bHeronBindingNote|\bRevitFragment|`optional: true`")

#: A bracket that holds such a name: "(D-20)", "(row 5b-475)".
_BRACKET = re.compile(
    r"\s*\((?:[^()]*(?:\b5b-\d+|FRAGMENT-ISSUES|HeronBindingNote|RevitFragment)"
    r"[^()]*|(?:D-\d+|Q-\d+)(?:[ ,][^()]*)?)\)")

#: The one sentence 34 cards share about the linked models.
_LINKED_MODELS = re.compile(
    r"(?:D-59\. )?THE MODELLER DECIDES, JOB BY JOB, and absent means host only"
    r"(?: - which is what this fragment did before"
    r"(?: and what its proof measured)?)?\.")
_LINKED_MODELS_PLAIN = ("True looks in the linked models too. Left out means "
                        "the open model only.")

#: "D-59." or "VERSION 3, D-59." at the front.
_OPENS_WITH_ID = re.compile(r"^((?:VERSION|Version) \d+)?(?:, )?[DQ]-\d+\.\s+")

#: The sentence about how the card is marked, and one after it on what the
#: add-in did "until then".
_HOW_IT_IS_MARKED = re.compile(
    r"(?:(?<=[.!?:] )|^)(?:NOT marked )?`optional: true`.*?\."
    r"(?=\s+[A-Z\"`<]|\s*$)(?:\s+Until then .*?\.(?=\s+[A-Z\"`<]|\s*$))?")

_READS_AS = re.compile(r"reads as (\"[^\"]+\")")
_SAYS_LEFT_OUT = re.compile(r"left out|leave it out|absent|optional", re.I)


def _marking(match):
    """What stays of that sentence: the meaning of leaving the value out, when
    it is the only place that gives one."""
    meaning = _READS_AS.search(match.group(0))
    return "left out, it reads as %s." % meaning.group(1) if meaning else ""


def plain_note(text):
    """`text` as a modeller should read it, or `text` itself."""
    if not text or not _FOR_DEVELOPERS.search(text):
        return text
    said = _LINKED_MODELS.sub(_LINKED_MODELS_PLAIN, text)
    said = _BRACKET.sub("", said)
    said = _OPENS_WITH_ID.sub(
        lambda m: m.group(1) + ". " if m.group(1) else "", said)
    kept = _HOW_IT_IS_MARKED.sub(_marking, said)
    if (kept != said and "NOT marked" not in said
            and not _SAYS_LEFT_OUT.search(kept)):
        kept = kept.rstrip() + " It may be left out."
    kept = re.sub(r"  +", " ", kept).strip()
    return kept or text
