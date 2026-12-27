#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Eight tools a modeller meets on a services job: a "no" gives its reason, a
question the tool cannot ask reads REFUSED, and a count holds only what it says.

    python tests/test_no_gives_its_reason.py

WHY IT EXISTS - rows 5b-2501 to 5b-2508, all seen on Revit 2024's HVAC sample on
2026-12-27. A duct split past its end gave an id and no reason; sheets asked for
with no title block read NOTHING CHANGED; a whole model's ducts were counted as
missing a tag on one plan.

WHAT IT CHECKS
  1. THE WORD, by the server's own rule read out of heron_server_core: a reply
     of the shape each card leaves is REFUSED, on the card's real contract.
  2. THE CODE, as text with the comments out: the line each repair turns on,
     that the old line is gone, and that every `refused.Add` has a sentence.
  3. NO WORKING TABLE IN THE ANSWER: what a card leaves at the top of its script
     is printed, so the tables named here are declared inside a block.
  4. NOBODY IS STILL PROVEN on the proof of older code.

WHAT IT CANNOT DO
Run a card. What Revit does with any of these is NEEDS REAL REVIT - Group UR.

A second folder of the same shape may be named, to see it fail on older code:
    python tests/test_no_gives_its_reason.py <folder>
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


def the_rules():
    """
    `kept_nothing` and `read_refusal`, READ out of heron_server_core and not
    imported: that file needs the MCP SDK, which CI's sweep does not install.
    """
    path = os.path.join(ROOT, "mcp", "server", "heron_server_core.py")
    with io.open(path, encoding="utf-8") as handle:
        tree = ast.parse(handle.read())
    wanted = ("NOTHING_CHANGED", "REFUSED", "kept_nothing", "read_refusal", "_by_its_results",
              "_refused_beside_its_state", "_own_no")
    body = [node for node in tree.body
            if getattr(node, "name", None) in wanted
            or (isinstance(node, ast.Assign)
                and any(getattr(one, "id", None) in wanted for one in node.targets))]
    names = {"os": os, "sys": sys}
    exec(compile(ast.Module(body=body, type_ignores=[]), path, "exec"), names)
    return names["kept_nothing"], names["read_refusal"]


KEPT_NOTHING, READ_REFUSAL = the_rules()
UNSEEN = {"events": 0, "unreadable": 0, "witnessed": False, "total": 0}


def load(name):
    # The folder's own root: a fingerprint takes in the file's path below it.
    return HF.load(os.path.join(FRAGMENTS, name), root=BASE)


def raw(name):
    with io.open(os.path.join(FRAGMENTS, name, "impl", "any", "fragment.cs"), encoding="utf-8") as handle:
        return handle.read()


def code(name):
    """The C# with its comments out and its spacing flattened."""
    text = re.sub(r"(?m)^\s*//.*$", "", raw(name))
    return re.sub(r"\s+", " ", re.sub(r"(?m)\s+//\s.*$", "", text))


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
    """What a card leaves when nothing came of the call, `over` on top - and
    only an output the card's own type can hold is taken from `over`."""
    values = {}
    for out in load(name).provides():
        if isinstance(out, dict) and out.get("name"):
            values[out["name"]] = nothing_of(out.get("type"))
            said = over.get(out["name"])
            if said is not None and (("item(s)" in said) == str(out.get("type")).startswith("I")):
                values[out["name"]] = said
    return {"changes": UNSEEN, "provides": values}


def the_word():
    print("1. The word the chat is given")
    for name, over, what in (
            ("create-sheets", {"titleBlockNotFound": "true", "titleBlockProblem": "No title block was named.",
                               "refused": "No title block was named."},
             "sheets asked for with no title block"),
            ("duplicate-views", {"notDuplicated": "1 item(s) [101]", "refused": "Nothing handed in is a view."},
             "a duct handed in to be duplicated"),
            ("split-mep-run", {"refused": "1 item(s) [101]", "findings": "1 item(s) [Duct 101 ...]"},
             "a duct split past its end"),
            ("set-mep-insulation", {"refused": "31 item(s) [101, ...]", "findings": "1 item(s) ['Fiberglass' ...]"},
             "a pipe insulation type on ducts")):
        card = load(name)
        check(KEPT_NOTHING(reply(name, **over), card.provides()) == "REFUSED", "%s: %s reads REFUSED" % (name, what))
    card = load("select-by-mep-system")
    said = READ_REFUSAL(reply("select-by-mep-system", refused="matchOn 'classification' is not known."),
                        card.provides())
    check(said is not None and "classification" in said, "select-by-mep-system: a word it does not know is no answer")
    made = reply("create-sheets", created="1 item(s) [101]", refused="")
    check(KEPT_NOTHING(made, load("create-sheets").provides()) is None, "create-sheets: a sheet made stays KEPT")


# name: (version, [must be in the code], [must NOT be in the code], [outputs])
RULES = {
    "find-untagged-elements": (3, ["else if (shownHere.Contains(element.Id) || onThisPlan(element)) remaining.Add(element); "
                                   "else notShown++;", "not shown in this view and not counted"],
                               ["else remaining.Add(element);"], ["notShown", "findings"]),
    "split-mep-run": (3, ["it is only {3} mm long", "catch (Exception notBroken)", "\"Revit refused it: \" + revitSaid"],
                      [], ["findings"]),
    "read-space-loads": (5, ["GetAreaVolumeSettings(doc).ComputeVolumes", "space.Volume",
                             "Heating and Cooling Loads have never been calculated here",
                             "withoutLoad.GroupBy(row => row.Item1)"],
                         ["NO LOAD READABLE", "Either the heating and cooling analysis"], []),
    "duplicate-views": (6, ["not a view", "if (!handed.Any(e => e is View)) refused =", "notMade.Message"], [], []),
    "count-by-spatial-container": (7, ["if (isDefault) return \"(in no zone of their own - the Default zone)\";"], [], []),
    "select-by-mep-system": (3, ["is not one of the two words this knows", "is a third field and is not read here"],
                             ["if (how == \"classification\")"], ["refused"]),
    "create-sheets": (8, ["if (titleBlockNotFound) refused = titleBlockProblem;", "\"This project has \""],
                      ["refused = new List<ElementId>()"], []),
    "set-mep-insulation": (4, ["typeGiven is DuctInsulationType", "typeGiven is PipeInsulationType",
                               "if (isDuct ? !typeFitsDucts : !typeFitsPipes)", "take one of: "], [], []),
}


def the_code():
    print("2. The code and the cards")
    for name in sorted(RULES):
        version, wanted, unwanted, outputs = RULES[name]
        text, card = code(name), load(name)
        for line in wanted:
            check(line in text, "%s: the code has  %s" % (name, line))
        for line in unwanted:
            check(line not in text, "%s: the code no longer has  %s" % (name, line))
        given = [out.get("name") for out in card.provides() if isinstance(out, dict)]
        for output in outputs:
            check(output in given, "%s: the card provides %s" % (name, output))
        check(int(card.data.get("version") or 0) >= version, "%s: version %d or later" % (name, version))

    split = code("split-mep-run")
    for add in re.finditer(r"refused\.Add\(element\.Id\);", split):
        check(split[add.end():].lstrip().startswith("findings.Add("),
              "split-mep-run: the refusal at character %d has a sentence" % add.start())
    insulate = code("set-mep-insulation")
    check(0 < insulate.find("if (isDuct ? !typeFitsDucts : !typeFitsPipes)") < insulate.find("swap.Start()"),
          "set-mep-insulation: the kind of the type is looked at before anything is written")
    zones = code("report-hvac-zones")
    check("in no zone of their own" in zones and "the Default zone" in zones,
          "report-hvac-zones still says it in the words count-by-spatial-container now uses")


def at_the_top(name):
    """The variables a card leaves at the top of its script: brace depth 0,
    comments and string contents out of the way."""
    text = re.sub(r"(?m)^\s*#.*$", "", raw(name))
    text = re.sub(r'//[^\n]*|"(?:\\.|[^"\\\n])*"', lambda m: " " if m.group(0)[:2] == "//" else '""', text)
    depth, kept = 0, []
    for letter in text:
        depth -= letter == "}"
        if depth == 0:
            kept.append(letter)
        depth += letter == "{"
    return set(re.findall(r"\bvar (\w+) = ", "".join(kept)))


def the_answer():
    print("3. No working table in the answer")
    for name, inside, still in (
            ("find-untagged-elements", ["tags", "tagged", "shownHere"], "remaining"),
            ("count-by-spatial-container", ["boxCache", "storeyCache", "systemZonesIn"], "groupNames"),
            ("read-space-loads", ["withoutLoad"], "noLoad")):
        top = at_the_top(name)
        check(still in top, "%s: `%s` is read at the top, so the reader sees the card" % (name, still))
        for table in inside:
            check(table not in top, "%s: `%s` is not left behind" % (name, table))


def the_proofs():
    print("4. No card is still called proven on the proof of older code")
    for name in sorted(RULES):
        frag = load(name)
        check(frag.status != "PROVEN" or not frag.proof_is_stale(), "%s is %s" % (name, frag.status))


the_word()
the_code()
the_answer()
the_proofs()

print()
if failures:
    print("%d check(s) FAILED:" % len(failures))
    for failure in failures:
        print("  - " + failure)
    sys.exit(1)
print("All checks passed.")
