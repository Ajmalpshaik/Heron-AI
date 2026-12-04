# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  tool
# See docs/29-metadata-standard.md

"""
Every NUMBER a card hands back, and whether the card says what unit it is in.

    python tools/sweep-result-units.py           the undeclared ones, by card
    python tools/sweep-result-units.py --all     every number result

WHY IT EXISTS - row 5b-1158, the owner's answer on issue #912, 2026-12-03:
"each card says what unit each result is in; the reply converts to mm and m2
and labels them, in one place. Do the sweep of number results first."
Revit's API holds a length in feet, an area in square feet and a volume in
cubic feet, and a fragment that hands one back as it came reached the chat as
a bare number, 304.8 or 10.76 times off a modeller's mm and m2.

A card declares `unit:` on a provide (heron_fragment.UNITS) and the reply
converts and labels it (heron_fragment_values._in_units). This lists every
provide whose type holds a `double` or a `float` - a single number, a list of
them or a dictionary of them - with the unit its card declares, or NOT
DECLARED. A NOT DECLARED number is printed as it came, as before.

WHAT IT DOES NOT DO: decide a unit. Whether `area = room.Area` is square feet
is read in the fragment's C#, by a person, and only then written on the card -
a unit guessed from a name would convert a value the code already converted,
which is worse than not converting it. A name ending in a unit (`lengthMm`,
`areaM2`) is shown as NAMED, a hint and not a declaration. Exit 0 always: it is
a report, and its list is work, not a failure.
"""

import argparse
import glob
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))

import heron_fragment as HF                                     # noqa: E402

NUMBER = re.compile(r"\b(double|float|single|decimal)\b", re.I)
NAMED = re.compile(r"(Mm|Mm2|M2|M3|Deg|Degrees|Percent|Pct|Ratio|Kg|Pa|Ls|Kw)$")


def rows(root=ROOT):
    """(card, status, name, type, role, declared unit or None, named) each."""
    found = []
    for folder in sorted(glob.glob(os.path.join(root, "brain", "fragments", "*", ""))):
        try:
            frag = HF.load(folder)
        except (ValueError, OSError):
            continue
        for entry in frag.provides():
            if not isinstance(entry, dict) or not entry.get("name"):
                continue
            kind = str(entry.get("type") or "")
            if not NUMBER.search(kind):
                continue
            name = str(entry["name"])
            found.append((os.path.basename(folder.rstrip("/\\")), frag.status,
                          name, kind,
                          HF.provide_role(entry), HF.provide_unit(entry),
                          bool(NAMED.search(name))))
    return found


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.split("\n\n")[0])
    parser.add_argument("--all", action="store_true",
                        help="every number result, not only the undeclared")
    args = parser.parse_args(argv)

    every = rows()
    declared = [r for r in every if r[5]]
    named = [r for r in every if not r[5] and r[6]]
    undeclared = [r for r in every if not r[5] and not r[6]]
    print("NUMBER RESULTS   %d on the cards; %d declare a unit, %d are named "
          "for one, %d say nothing" % (len(every), len(declared), len(named),
                                      len(undeclared)))
    print("=" * 72)
    shown = every if args.all else undeclared
    current = None
    for card, status, name, kind, role, unit, hint in shown:
        if card != current:
            print("%s  (%s)" % (card, status))
            current = card
        say = unit or ("NAMED - %s" % name if hint else "NOT DECLARED")
        print("    %-24s %-34s %-10s %s" % (name, kind[:34], role, say))
    print()
    print("A NOT DECLARED number is printed as it came. Read the card's C# for")
    print("its unit before writing `unit:` on it - never from its name.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
