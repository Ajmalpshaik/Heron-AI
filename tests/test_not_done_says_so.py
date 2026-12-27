#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
What a tool did not do is told as not done, and with its real reason.

    python tests/test_not_done_says_so.py

WHY IT EXISTS - rows 5b-2570 to 5b-2575 and 5b-2544, all seen on Revit 2024 on
2026-12-28. Cropping was turned on in a drafting view, which has none; a floor
asked for with half a point read NOTHING CHANGED; a tag was refused a phase with
no reason.

WHAT IT CHECKS
  1. THE WORD, by the server's own rule read out of heron_server_core: a reply of
     the shape each card leaves is REFUSED, on the card's real contract.
  2. THE CODE, as text with the comments out: the line each repair turns on, and
     that it comes before the step that changes.
  3. NOBODY IS STILL PROVEN on the proof of older code.

WHAT IT CANNOT DO
Run a card. What Revit does with any of these is NEEDS REAL REVIT - Group UU.

A second folder of the same shape may be named, to see it fail on older code:
    python tests/test_not_done_says_so.py <folder>
"""

import ast
import io
import os
import re
import sys

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
BASE = os.path.abspath(sys.argv[1]) if len(sys.argv) > 1 else ROOT
FRAGMENTS = os.path.join(BASE, "brain", "fragments")
sys.path.insert(0, os.path.join(ROOT, "brain"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))

import heron_fragment as HF                                       # noqa: E402

failures = []


def check(ok, what):
    print("  %-5s %s" % ("ok" if ok else "FAIL", what))
    if not ok:
        failures.append(what)


def the_rule():
    """`kept_nothing`, READ out of heron_server_core and not imported: that file
    needs the MCP SDK, which CI's sweep does not install."""
    path = os.path.join(ROOT, "mcp", "server", "heron_server_core.py")
    with io.open(path, encoding="utf-8") as handle:
        tree = ast.parse(handle.read())
    wanted = ("NOTHING_CHANGED", "REFUSED", "kept_nothing", "_by_its_results",
              "_refused_beside_its_state", "_own_no")
    body = [node for node in tree.body
            if getattr(node, "name", None) in wanted
            or (isinstance(node, ast.Assign)
                and any(getattr(one, "id", None) in wanted for one in node.targets))]
    names = {"os": os, "sys": sys}
    exec(compile(ast.Module(body=body, type_ignores=[]), path, "exec"), names)
    return names["kept_nothing"]


KEPT_NOTHING = the_rule()
UNSEEN = {"events": 0, "unreadable": 0, "witnessed": False, "total": 0}


def load(name):
    return HF.load(os.path.join(FRAGMENTS, name), root=BASE)


def code(name):
    """The C# with neither comments nor white space."""
    with io.open(os.path.join(FRAGMENTS, name, "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
        text = handle.read()
    text = re.sub(r"(?m)^\s*//.*$", "", text)
    text = re.sub(r"(?m)\s//(?![^\n]*\").*$", "", text)
    return re.sub(r"\s+", "", text)


def tight(said):
    return re.sub(r"\s+", "", said)


def in_order(text, *needles):
    """Every needle is there, each after the one before it."""
    at = 0
    for needle in needles:
        found = text.find(tight(needle), at)
        if found < 0:
            return False
        at = found + len(tight(needle))
    return True


def nothing_of(kind):
    kind = str(kind or "").strip().lower()
    if kind.startswith(("ilist", "icollection", "list")):
        return "0 item(s)"
    if kind.startswith("idictionary"):
        return "0 entry(ies)"
    if kind in ("int", "long", "double"):
        return "0"
    return "false" if kind == "bool" else "" if kind == "string" else "(null)"


def reply(name, **over):
    """What a card leaves when nothing came of the call, `over` on top - and only
    an output the card declares is taken from `over`, as the server does."""
    values = {out["name"]: nothing_of(out.get("type"))
              for out in load(name).provides() if isinstance(out, dict) and out.get("name")}
    values.update((key, said) for key, said in over.items() if key in values)
    return {"changes": UNSEEN, "provides": values}


def word(name, **over):
    return KEPT_NOTHING(reply(name, **over), load(name).provides()) or "KEPT"


def version_is(name, least):
    card = load(name)
    check(int(card.data.get("version") or 0) >= least, "%s is version %d or later" % (name, least))
    check(card.status != "PROVEN" or not card.proof_is_stale(), "%s is not PROVEN on the proof of older code" % name)


def no_crop_of_its_own():
    print("1. A view with no crop of its own is refused (row 5b-2570)")
    kinds = "view.ViewType == ViewType.DraftingView || view.ViewType == ViewType.Legend"
    absent = ("view.get_Parameter(BuiltInParameter.VIEWER_CROP_REGION) == null",
              "&& view.get_Parameter(BuiltInParameter.VIEWER_CROP_REGION_VISIBLE) == null",
              "&& view.get_Parameter(BuiltInParameter.VIEWER_ANNOTATION_CROP_ACTIVE) == null")
    text = code("set-crop-box-settings")
    check(in_order(text, kinds, *(absent + ("if (noCropOfItsOwn) { refused.Add(", "continue; }",
                                            "view.CropBoxActive =", "view.CropBoxVisible ="))),
          "set-crop-box-settings: before the first flag is set, and the other views still done")
    check(word("set-crop-box-settings", refused="1 item(s) ['Detail 1' (DraftingView) ...]") == "REFUSED",
          "set-crop-box-settings: a drafting view alone reads REFUSED")
    text = code("set-view-crop")
    check(in_order(text, kinds, *(absent + ("|| !view.CanBePrinted || noCropOfItsOwn) { viewRefused = true;",
                                            "else if (shapeAsked)", "view.CropBoxActive = true;",
                                            "view.CropBox = region;"))),
          "set-view-crop: before either road, the shape and the rectangle")
    check(word("set-view-crop", viewRefused="true", refused="1 item(s) ['Detail 1' (DraftingView) ...]") == "REFUSED",
          "set-view-crop: a drafting view reads REFUSED")
    version_is("set-crop-box-settings", 3)
    version_is("set-view-crop", 5)


no_crop_of_its_own()

print()
if failures:
    print("%d check(s) FAILED:" % len(failures))
    for failure in failures:
        print("  - " + failure)
    sys.exit(1)
print("All checks passed.")
