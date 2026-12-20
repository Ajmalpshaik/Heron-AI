#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
PLACE_ACCESSORY_ON_RUN leaves alone a run it cannot split cleanly, and still
does the others - row 5b-2164, issue #1765.

    python tests/test_place_accessory_on_run.py

WHY IT EXISTS
-------------
On Revit 2020 a fire damper was asked into ten joined ducts in a callout.
Revit refused the whole job: two ducts carried a tap ("The Tap must be attached
to duct") and four halves came out "in the opposite direction". Revit POSTS
those as the job is kept, too late for a catch (D-193), so Heron rolled all
ten back. Version 3 finds such a run BEFORE it is changed:

  1. THE CARD. Version 3 or later, and `refusedWhy` declared as accounting -
     one line for each run in `refused`, saying why.
  2. A TAP IS LOOKED FOR BEFORE THE CUT. A joined connector that is not one of
     the run's ends (End, BlankEnd) is a tap; that test sits before the first
     BreakCurve, and ends in refused, refusedWhy and `continue`.
  3. EACH RUN IS A STEP OF ITS OWN. A SubTransaction is started before the
     cut, and rolled back only on `takeBack`, committed otherwise.
  4. A HALF THAT WOULD TURN ROUND IS TAKEN BACK BEFORE ANYTHING IS JOINED.
     The turn-round test and `takeBack = true` both sit before the first
     ConnectTo.
  5. NO RUN IS REFUSED IN SILENCE. Every `refused.Add` has a `refusedWhy.Add`.

This reads text; it does not run Revit. Whether Revit then keeps the other
runs is NEEDS-CHECKING Group OR, OR30.

Comments are removed before the C# is read, so a rule written in words does
not pass for code. Exit 0 all held, 1 a check failed.
"""

import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
CARD_DIR = os.path.join(ROOT, "brain", "fragments", "place-accessory-on-run")
CARD = os.path.join(CARD_DIR, "fragment.yaml")
CODE = os.path.join(CARD_DIR, "impl", "any", "fragment.cs")


def proven_on_current_proof():
    """PROVEN on a proof that still matches the card, read by Heron's own
    `proof_is_stale()` - which counts the contract for a proof signed from
    2026-12-03 (row 5b-1153). Never PROVEN on a proof its C# moved past."""
    try:
        sys.path.insert(0, os.path.join(ROOT, "brain"))
        import heron_fragment as _hf
        frag = _hf.load(CARD_DIR)
        return frag.status == "PROVEN" and not frag.proof_is_stale()
    except Exception:                                   # noqa: BLE001 - reads as not proven
        return False

failures = []


def check(ok, what):
    print(("  ok    " if ok else "  FAIL  ") + what)
    if not ok:
        failures.append(what)


def _strip_line_comments(text):
    for line in text.split("\n"):
        out, in_string, i = [], False, 0
        while i < len(line):
            c = line[i]
            if c == '"' and (i == 0 or line[i - 1] != "\\"):
                in_string = not in_string
            if not in_string and line.startswith("//", i):
                break
            out.append(c)
            i += 1
        yield "".join(out)


def first(text, needle):
    """Where needle first appears; len(text)+1 when absent, so an ordering
    check against a missing needle FAILS rather than passing on -1."""
    at = text.find(needle)
    return at if at >= 0 else len(text) + 1


def main():
    card = open(CARD, encoding="utf-8").read()
    code = "\n".join(_strip_line_comments(re.sub(r"/\*.*?\*/", "", open(CODE, encoding="utf-8").read(), flags=re.S)))

    print("1. the card")
    m = re.search(r"^version:\s*(\d+)", card, re.M)
    check(m is not None and int(m.group(1)) >= 3, "the card is version 3 or later")
    m = re.search(r"- name: refusedWhy\s*\n(?:\s*#.*\n)*\s*role: accounting\s*\n\s*type: IList<string>", card)
    check(m is not None, "`refusedWhy` is declared, accounting, IList<string>")
    check(re.search(r"^heron-status:\s*DRAFT", card, re.M) is not None or proven_on_current_proof(),
          "the card is DRAFT - its C# changed and it has not run in Revit - or PROVEN again on a proof of this code")

    print("2. a tap is looked for before the cut")
    cut = first(code, "BreakCurve(")
    tap = first(code, "ConnectorType.End")
    check(cut <= len(code), "the run is cut with BreakCurve at all")
    check(tap < cut, "the connector-kind test comes before the first BreakCurve")
    check(first(code, "ConnectorType.BlankEnd") < cut, "a blank end is not taken for a tap")
    block = code[tap:cut]
    check("AllRefs" in block, "a tap is a connector JOINED to something (AllRefs read)")
    check(re.search(r"refused\.Add\([^)]*\);\s*refusedWhy\.Add\(", block) is not None
          and "continue;" in block, "a run with a tap goes to refused with a reason, and on to the next")

    print("3. each run is a step of its own")
    check(first(code, "new SubTransaction(doc)") < cut, "a SubTransaction is made before the cut")
    check(first(code, ".Start()") < cut, "and started before the cut")
    check(re.search(r"if\s*\(\s*takeBack\s*\)\s*step\.RollBack\(\)\s*;\s*else\s+step\.Commit\(\)", code) is not None,
          "rolled back only on takeBack, committed otherwise")
    check("finally" in code[cut:], "the step is ended in a finally, whatever path the run takes")

    print("4. a half that would turn round is taken back before anything is joined")
    join = first(code, ".ConnectTo(")
    check(join <= len(code), "the halves are joined with ConnectTo at all")
    check(cut < first(code, "turnsRound =") < join, "the turn-round test sits between the cut and the first join")
    check(first(code, "takeBack = true") < join, "takeBack is set before the first join")
    check("ShortCurveTolerance" in code, "what is left of a half is held to Revit's shortest curve")

    print("5. no run is refused in silence")
    adds = len(re.findall(r"\brefused\.Add\(", code))
    whys = len(re.findall(r"\brefusedWhy\.Add\(", code))
    check(adds > 0 and adds == whys, "every refused.Add has a refusedWhy.Add (%d and %d)" % (adds, whys))

    # Version 5, row 5b-2303: an insulated duct's end connectors list the
    # insulation's own connector in AllRefs. Counted as a join, no end of an
    # insulated half was free and nothing was trimmed or joined (measured
    # 2026-12-20, Revit 2024).
    print("6. insulation is never a join")
    free = code[first(code, "Func<Element, List<Connector>> freeConnectorsOf"):]
    free = free[:first(free, "return free;\n};")]
    check("reference.Owner is InsulationLiningBase" in free,
          "freeConnectorsOf passes over a reference owned by insulation or lining")
    check(re.search(r"catch\s*\(\s*Exception\s+ex\s*\)\s*\{\s*return\s+\"Revit refused the join", code) is not None,
          "a refused join keeps Revit's reason instead of an empty catch")
    check("notJoined.Add(" in code, "a half left open is named in notJoined")

    print()
    if failures:
        print("%d check(s) failed." % len(failures))
        return 1
    print("Every check held.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
