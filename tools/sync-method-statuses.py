# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  tool
# See docs/29-metadata-standard.md

"""
Does the status a job method types beside a capability still match its card?

    python tools/sync-method-statuses.py            # report, change nothing
    python tools/sync-method-statuses.py --write    # correct the status words

A method types `-> CAPABILITY (STATUS)` after each step (D-237): the card's
status when the method was written. Signing a card, or sending it back, leaves
the typed word behind. A (PROVEN) on a card that is not is refused by
tests/test_skills.py section 9; a (DRAFT) on a card since signed is stale, not
unsafe, and fails nothing on purpose - so nothing listed those, and row 5b-2286
found methods calling proven tools DRAFT. This lists both, and --write puts the
card's own word in.

ONE WORD CHANGES, NOTHING ELSE. Only the status word straight after a
capability's name is written - `CAP (DRAFT, Admin)` becomes `CAP (PROVEN,
Admin)`. The rest of the bracket, every other line and the line endings stay
as they were. A bracket that says more than a risk after its status - a date, a
version, a row - is named, because those words were written about the old
status and a person has to read them.

WHAT IT READS. `purpose` and `preconditions`, the two a chat is served. A
method's `note` and its comments are history: what a status WAS on a day is
true for ever, so neither is read and neither is written.

It reads the cards through heron_fragment and never opens the store. It never
changes a card: a status is signed on the card, by a person (D-30).

Exit code: 0 with an answer, whatever it found - a report, not a gate; 2 when a
method or the cards could not be read.
"""

import argparse
import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))

import heron_fragment as FRAG                                 # noqa: E402

SKILLS_DIR = os.path.join(ROOT, "brain", "skills")

#: The parts of a method a chat is served. Everything else is left alone.
SERVED = ("purpose", "preconditions")

#: The statuses a card leaves the library by: a step may not name one.
RETIRED = ("DEPRECATED", "ARCHIVED")

_STATUS = "|".join(FRAG.STATUSES)
_NAME = r"[A-Z][A-Z0-9]*(?:_[A-Z0-9]+)+"

#: `CAP (DRAFT`, and `CAP's `input` (DRAFT` - the bracket may start on the
#: next line.
_AFTER = re.compile(r"\b(%s)(?:'s?(?:\s+`[^`]+`)?)?\s*\(\s*(%s)\b"
                    % (_NAME, _STATUS))
#: `(CAP, DRAFT` and `(CAP, CAP, each DRAFT`.
_INSIDE = re.compile(r"\(\s*(%s(?:,\s+%s)*),\s+(?:each\s+)?(%s)\b"
                     % (_NAME, _NAME, _STATUS))
_KEY = re.compile(r"^([a-z][a-z-]*):", re.M)
#: What a bracket may say after its status and still be true when it changes.
_PLAIN = re.compile(r"^(?:,\s*(?:a\s+read|Admin|Publish|MODIFY\s+risk)"
                    r"|\s+-\s+(?:Stage\s+\d+)?(?:,?\s*(?:step|item)\s+\d+)?"
                    r")*\s*\)")


def card_statuses(cards=None):
    """{capability: status}, one entry per live card. Where two live cards
    provide one capability, the further along the lifecycle answers."""
    if cards is None:
        cards = FRAG.load_all()[0].values()
    found = {}
    for card in cards:
        name, status = card.data.get("capability"), card.status
        if not name or status not in FRAG.STATUSES or status in RETIRED:
            continue
        held = found.get(name)
        if held is None or (FRAG.STATUSES.index(status)
                            > FRAG.STATUSES.index(held)):
            found[name] = status
    return found


def served_spans(text):
    """[(start, end)] of the top-level keys a chat is served."""
    keys = [(m.start(), m.group(1)) for m in _KEY.finditer(text)]
    ends = [at for at, _ in keys[1:]] + [len(text)]
    return [(at, end) for (at, name), end in zip(keys, ends) if name in SERVED]


def typed(text):
    """Every typed status in the served parts of a method's file:
    [(offset of the word, capabilities, word, plain)]. `plain` is False when
    the bracket goes on to say something about that status."""
    found = []
    spans = served_spans(text)
    for pattern in (_AFTER, _INSIDE):
        for m in pattern.finditer(text):
            if not any(a <= m.start() < b for a, b in spans):
                continue
            # A comment between two keys is history, not served. (Inside the
            # purpose a line is indented, so it never starts with '#'.)
            if text[text.rfind("\n", 0, m.start()) + 1] == "#":
                continue
            names = re.split(r",\s+", m.group(1))
            found.append((m.start(2), names, m.group(2),
                          bool(_PLAIN.match(text[m.end(2):]))))
    return sorted(found)


def compare(text, statuses):
    """What is wrong in one method's text: a list of dicts - line, names, said,
    now (None when no live card, or cards that differ, answer), plain, at."""
    wrong = []
    for at, names, said, plain in typed(text):
        now = set(statuses.get(n) for n in names)
        if now == set([said]):
            continue
        wrong.append({
            "line": text.count("\n", 0, at) + 1, "at": at, "names": names,
            "said": said, "plain": plain,
            "now": now.pop() if len(now) == 1 else None,
            "each": [(n, statuses.get(n)) for n in names]})
    return wrong


def corrected(text, wrong):
    """`text` with the status word of each entry of `wrong` set to its card's.
    An entry with no single answer is left as it is."""
    for entry in sorted(wrong, key=lambda w: -w["at"]):
        if entry["now"] is None:
            continue
        at, said = entry["at"], entry["said"]
        assert text[at:at + len(said)] == said
        text = text[:at] + entry["now"] + text[at + len(said):]
    return text


def main(argv=None):
    parser = argparse.ArgumentParser(
        description="Typed statuses in brain/skills against their cards.")
    parser.add_argument("--write", action="store_true",
                        help="correct the status words; changes nothing else")
    parser.add_argument("--skills", default=SKILLS_DIR,
                        help="the folder of methods to read")
    args = parser.parse_args(argv)

    statuses = card_statuses()
    if not statuses or not os.path.isdir(args.skills):
        print("COULD NOT LOOK: %s" % ("no card could be read" if not statuses
                                      else "no folder %s" % args.skills))
        return 2

    seen = stale = false = left = 0
    by_hand, unread = [], []
    for name in sorted(os.listdir(args.skills)):
        if not name.endswith((".yaml", ".yml")):
            continue
        path = os.path.join(args.skills, name)
        try:
            # Bytes, decoded and written back as bytes, so a CRLF checkout
            # keeps its line endings.
            with io.open(path, "rb") as handle:
                text = handle.read().decode("utf-8")
        except (IOError, OSError, UnicodeDecodeError) as exc:
            unread.append("%s: %s" % (name, " ".join(str(exc).split())))
            continue
        seen += len(typed(text))
        wrong = compare(text, statuses)
        for entry in wrong:
            where = "%s:%d" % (name, entry["line"])
            if entry["now"] is None:
                left += 1
                by_hand.append("%s  %s - typed %s; %s" % (
                    where, ", ".join(entry["names"]), entry["said"],
                    ", ".join("%s is %s" % (n, s or "no live card")
                              for n, s in entry["each"])))
                continue
            if entry["said"] in FRAG.NEEDS_PROOF:
                false += 1
            else:
                stale += 1
            print("  %s  %s: typed %s, its card is %s" % (
                where, ", ".join(entry["names"]), entry["said"], entry["now"]))
            if not entry["plain"]:
                by_hand.append("%s  %s - its bracket says more than the status"
                               % (where, ", ".join(entry["names"])))
        fixed = corrected(text, wrong)
        if args.write and fixed != text:
            try:
                with io.open(path, "wb") as handle:
                    handle.write(fixed.encode("utf-8"))
            except (IOError, OSError) as exc:
                unread.append("%s: not written - %s"
                              % (name, " ".join(str(exc).split())))

    print("%d typed status(es) read; %d call a card proven that is not, %d are "
          "behind their card%s." % (
              seen, false, stale,
              "" if not (false or stale) else
              " - corrected" if args.write else
              ". --write corrects them; nothing was changed"))
    if by_hand:
        print("\nREAD THESE BY HAND (%d%s):" % (
            len(by_hand), ", %d not corrected" % left if left else ""))
        for line in by_hand:
            print("  " + line)
    if unread:
        print("\nCOULD NOT READ OR WRITE (%d):" % len(unread))
        for line in unread:
            print("  " + line)
        return 2
    return 0


if __name__ == "__main__":
    sys.exit(main())
