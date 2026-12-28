#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A change that did nothing for a reason opens with REFUSED, and what a card only
read or was handed does not make a call that changed nothing look like a change.

    python tests/test_said_no.py            this tree's cards
    python tests/test_said_no.py FOLDER     another tree's

WHY THIS EXISTS
---------------
Rows 5b-2744 and 5b-2746, Revit 2024, 2026-12-28. SET_VIEW_TEMPLATE_CONTROL,
SET_MASS_FLOOR_USAGE, SET_VIEWPORT_TITLE_LINE and others were asked for something
Revit would not do, said why in a finding, and opened with NOTHING CHANGED or
KEPT: the word the reply opens with is read from outputs, and these cards had
none that said no. MANAGE_EXPORT_SETUPS refused a rename and read KEPT, because
the setups it had listed were declared as its result.

HOW, AND WHAT IT CANNOT SAY
---------------------------
The server's own rule (`kept_nothing`) is run on each card's declared outputs,
filled as the card fills them on a no. That a card's C# puts the reason there
when Revit refuses is tests/test_placed_once.py for the cards it runs, and
NEEDS-CHECKING Group VH for the rest.
"""

import ast
import io
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else os.path.dirname(HERE)
sys.path[:0] = [os.path.join(ROOT, "brain"), os.path.join(ROOT, "mcp", "server")]
import heron_fragment as FRAGMENT                       # noqa: E402

FAILURES = []

# What each card says no in. The cards were read one by one: a card that is not
# here was left, and row 5b-2744 says why.
SAYS_NO = dict.fromkeys("""
    close-view-tabs connect-open-ends convert-mep-placeholders create-global-parameter
    create-mass-floors create-parts create-phase-filter create-walls-by-face create-workset
    disconnect-connectors export-sheets-to-pdf
    highlight-vs-rest isolate-elements open-view place-rebar-couplers
    place-structural-loads refit-room-elevations remove-mass-floors remove-tags
    reset-graphic-overrides set-design-option set-floor-span-direction set-mass-floor-usage
    set-mep-justification set-mep-system-type set-parts-excluded set-reference-plane-length
    set-view-template-control set-view-underlay set-viewport-title-line show-elements
    straighten-off-axis-lines zoom-to-linked-elements""".split(), "refused")
SAYS_NO["set-view-section-box"] = "refusalReasons"

# Card, the output, and what it holds although nothing was done (row 5b-2746).
ONLY_READ = [("manage-export-setups", "kindUsed", "DWG"), ("manage-export-setups", "setupsNow", "2 item(s) [Coordination, Tender]"),
             ("create-revisions-from-sheet-dates", "datesFound", "3"),
             ("create-family-document", "templateUsed", "C:\\Templates\\Generic Model.rft"),
             ("apply-color-fill-scheme", "legendsInView", "1"), ("remap-line-styles", "placedFound", "4"),
             ("remap-line-styles", "sketchFound", "2"), ("set-view-template-control", "viewsFollowing", "5")]

# Run through revit_show, whose rule is `shown_refusal`: it asks more than revit_change
# does - every flag the card declares must read false, whatever its role.
THROUGH_SHOW = ["close-view-tabs", "open-view", "zoom-to-linked-elements"]

NOTHING = {"events": 0, "unreadable": 0, "witnessed": True, "total": 0}
COUNTED = {"events": 1, "unreadable": 0, "witnessed": True, "total": 1}


def check(ok, what):
    print("  %s  %s" % ("ok  " if ok else "FAIL", what))
    if not ok:
        FAILURES.append(what)
    return ok


def outcome_rule():
    """`kept_nothing`, read out of the server's file as tests/test_state_results.py does."""
    path = os.path.join(ROOT, "mcp", "server", "heron_server_core.py")
    with io.open(path, encoding="utf-8") as handle:
        tree = ast.parse(handle.read())
    wanted = ("NOTHING_CHANGED", "REFUSED", "kept_nothing", "_by_its_results", "_refused_beside_its_state", "_own_no",
              "shown_refusal")
    body = [node for node in tree.body if getattr(node, "name", None) in wanted
            or (isinstance(node, ast.Assign) and any(getattr(one, "id", None) in wanted for one in node.targets))]
    names = {"os": os, "sys": sys}
    exec(compile(ast.Module(body=body, type_ignores=[]), path, "exec"), names)
    return names


def empty(declared):
    """What a card hands back when it did nothing: each output at its zero."""
    zero = {"int": "0", "double": "0", "bool": "false", "string": ""}
    return dict((p["name"], zero.get(str(p.get("type")).lower(), "0 item(s)" if "List" in str(p.get("type")) else ""))
                for p in declared)


def saying(declared, name, words):
    """A reason as the add-in hands it on: a text as it is, a list counted."""
    kind = next((str(p.get("type")) for p in declared if p["name"] == name), "string")
    return "1 item(s) [%s]" % words if "List" in kind else words


def code(card):
    with io.open(os.path.join(ROOT, "brain", "fragments", card, "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
        return "\n".join(line for line in handle.read().splitlines() if not line.lstrip().startswith("//"))


def main():
    print("A no reads as a no, and what was only read is not a change (rows 5b-2744 and 5b-2746)")
    rule = outcome_rule()
    judge, refused, unchanged = rule["kept_nothing"], rule["REFUSED"], rule["NOTHING_CHANGED"]
    cards = dict((found.slug, [p for p in found.provides() if isinstance(p, dict) and p.get("name")])
                 for found in FRAGMENT.load_all()[0].values())

    print("\nNothing done, and a reason")
    for card, no in sorted(SAYS_NO.items()):
        declared = cards[card]
        values = empty(declared)
        values[no] = saying(declared, no, "Revit would not do it: the one named is held.")
        said = judge({"changes": NOTHING, "provides": values}, declared)
        check(said == refused, "%s: %s" % (card, said))
        values[no] = empty(declared).get(no, "")
        quiet = judge({"changes": NOTHING, "provides": values}, declared)
        done = [p for p in declared if p.get("role") == "result" and p.get("state") is not True and p.get("type") in ("int", "bool")]
        if quiet != unchanged:
            check(False, "    with no reason it is NOTHING CHANGED - %s" % quiet)
        if done:
            values[no] = saying(declared, no, "One of them was held.")
            values[done[0]["name"]] = "1" if done[0]["type"] == "int" else "true"
            half = judge({"changes": COUNTED, "provides": values}, declared)
            if half is not None:
                check(False, "    with something done it stays KEPT - %s" % half)
        # The reason has to be able to reach it: the C# holds one that is not empty.
        if not re.search(r"\b%s(\.Add\(|\s*=(?!=)\s*(?!\s*(\"\"|null|new List<string>\(\))\s*;))" % no, code(card)):
            check(False, "    %s: nothing in the C# ever fills `%s`" % (card, no))

    print("\nNothing done, and an output that only says what was read")
    for card, name, holds in ONLY_READ:
        declared = cards[card]
        values = empty(declared)
        values[name] = holds
        values["refused"] = saying(declared, "refused", "No, and why.")
        said = judge({"changes": NOTHING, "provides": values}, declared)
        check(said == refused, "%s, `%s` holding %s: %s" % (card, name, holds, said))

    print("\nThe same through revit_show")
    for card in THROUGH_SHOW:
        declared = cards[card]
        values = empty(declared)
        check(rule["shown_refusal"]({"provides": values}, declared) is None,
              "%s: with no reason it stays ANSWERED" % card)
        values["refused"] = "There is nothing of that name here."
        said = rule["shown_refusal"]({"provides": values}, declared)
        check(said == values["refused"], "%s: REFUSED, saying %s" % (card, said))

    print()
    if FAILURES:
        print("FAILED - %d check(s):" % len(FAILURES))
        for what in FAILURES:
            print("  - " + what)
        return 1
    print("All passed.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
