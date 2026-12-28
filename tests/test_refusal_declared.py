#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md
#
"""
A tool that refuses says REFUSED - rows 5b-2690 to 5b-2695.

The word on a reply's first lines is read off the card
(heron_server_core._own_no): `refused`, or a TEXT output the card declares
`role: refusal`. A card whose C# fills a sentence of that kind and does not
declare it reads NOTHING CHANGED when it said no - seen on Revit 2024 on
2026-12-28 with CREATE_STAIRS and CREATE_SHAPED_STAIRS.

So: every live card whose C# declares a text named `refused`, `problem` or
`refusal` declares its own no, or is listed below with the reason it may not.

Run: python tests/test_refusal_declared.py
"""

import argparse
import ast
import glob
import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))

import yaml  # noqa: E402



# READ out of heron_server_core and not imported, as tests/test_state_results.py
# does: that file needs the MCP SDK, which CI's sweep does not install.
def the_rule():
    path = os.path.join(ROOT, "mcp", "server", "heron_server_core.py")
    with io.open(path, encoding="utf-8") as handle:
        tree = ast.parse(handle.read())
    wanted = ("NOTHING_CHANGED", "REFUSED", "_by_its_results",
              "_refused_beside_its_state", "_own_no")
    body = [node for node in tree.body
            if getattr(node, "name", None) in wanted
            or (isinstance(node, ast.Assign)
                and any(getattr(one, "id", None) in wanted for one in node.targets))]
    names = {"os": os, "sys": sys}
    exec(compile(ast.Module(body=body, type_ignores=[]), path, "exec"), names)
    return argparse.Namespace(**dict((n, names[n]) for n in wanted))


CORE = the_rule()

# A declaration of a TEXT, never a list or a flag of the same name. The group
# is the name.
TEXT = re.compile(r'\b(?:string\s+(refused|problem|refusal)\s*[=;]'
                  r'|var\s+(refused|problem|refusal)\s*=\s*")')

# Held by other changes, or not this card's own no. No check that an entry is
# still needed, so the change that declares one does not turn this suite red.
NOT_CHECKED = {
    "open-family-for-editing": "`problem` also holds why a written .rfa would not open - a "
                               "file was made, so the call did part of its work",
    "dimension-element-faces": "branch session/FIX15-20261228 changes its C# and declares it",
}

checks = []


def check(name, ok, detail=""):
    checks.append(ok)
    print("  %s %s%s" % ("ok  " if ok else "FAIL", name, "" if ok else " - %s" % detail))


def cards():
    for folder in sorted(glob.glob(os.path.join(ROOT, "brain", "fragments", "*"))):
        with open(os.path.join(folder, "fragment.yaml"), encoding="utf-8") as handle:
            card = yaml.safe_load(handle)
        if card.get("heron-status") == "DEPRECATED":
            continue
        code = ""
        for path in glob.glob(os.path.join(folder, "impl", "*", "*.cs")):
            with open(path, encoding="utf-8-sig") as handle:
                code += "\n".join(line for line in handle.read().split("\n")
                                  if not line.lstrip().startswith("//"))
        yield os.path.basename(folder), card["contract"].get("provides") or [], code


# What an output reads as when the run made nothing.
def nothing(entry):
    kind = str(entry.get("type") or "").strip().lower()
    if kind == "bool":
        return "false"
    if kind in ("int", "double"):
        return "0"
    if kind == "string":
        return ""
    if kind.startswith(("ilist", "list")):
        return "0 item(s)"
    if kind.startswith(("idictionary", "dictionary")):
        return "0 entry(ies)"
    return "(null)"


def word(declared, no, sentence):
    values = dict((d["name"], nothing(d)) for d in declared)
    for d in declared:
        if sentence not in ("", "(null)") and d.get("state") is True:
            values[d["name"]] = "18"
    values[no] = sentence
    reply = {"provides": values,
             "changes": {"events": 0, "witnessed": False, "total": 0, "unreadable": 0}}
    return CORE._by_its_results(reply, declared)


def main():
    speaking = []
    for name, declared, code in cards():
        texts = set(a or b for a, b in TEXT.findall(code))
        if not texts:
            continue
        speaking.append(name)
        if name in NOT_CHECKED:
            continue
        no = CORE._own_no(declared)
        kinds = dict((d["name"], str(d.get("type") or "").strip().lower()) for d in declared)
        # A list named `refused` is what was passed over: beside one, a sentence
        # under another name is never read. NOT CAUGHT: a card whose `refused`
        # is a list or a count and whose C# also fills a string named `refused`.
        ok = no is not None and (kinds[no] == "string" or "refused" not in texts)
        check("%s: declares its own no" % name, ok,
              "its C# holds a refusal text no `provides` entry declares")
        if not ok or kinds[no] != "string":
            continue
        said = word(declared, no, "Nothing was made: not one this knows.")
        check("%s: a sentence in `%s` beside nothing done reads REFUSED" % (name, no),
              said == CORE.REFUSED, "read %s" % said)
        for blank in ("", "(null)"):
            empty = word(declared, no, blank)
            check("%s: and with %r, NOTHING CHANGED" % (name, blank),
                  empty == CORE.NOTHING_CHANGED, "read %s" % empty)

    # What the card that reads the model whatever was done really sends.
    declared = [c for c in cards() if c[0] == "add-stairs-landing"][0][1]
    values = dict((d["name"], nothing(d)) for d in declared)
    values.update({"risersBefore": "18", "refused": "Nothing was changed."})
    said = CORE._by_its_results({"provides": values, "changes": {
        "events": 0, "witnessed": False, "total": 0, "unreadable": 0}}, declared)
    check("add-stairs-landing: refused beside what the stair holds reads REFUSED",
          said == CORE.REFUSED, "read %s" % said)

    check("the cards were found at all", len(speaking) > 40, "%d" % len(speaking))

    print("")
    failed = checks.count(False)
    print("%s    %d check(s), %d failed, %d card(s) with a refusal text"
          % ("FAIL" if failed else "PASS", len(checks), failed, len(speaking)))
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
