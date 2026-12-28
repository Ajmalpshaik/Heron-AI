#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Thirteen tools a modeller meets on a services job: a "no" gives its reason, a
question the tool cannot ask reads REFUSED, a count holds only what it says, a
setting already so is no change, tagging a full plan stops in time, and a check
of many valves does not open the whole model for each.

    python tests/test_no_gives_its_reason.py

WHY IT EXISTS - rows 5b-2500 to 5b-2512 but 2509, all seen on Revit 2024's HVAC sample on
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
  5. TAGGING: everything is read before the first tag, nothing between two tags,
     and the clock stops it with what was tagged kept (row 5b-2500).
  6. WHAT STANDS IN A ZONE: the boxes are compared before any solid is, in this
     model and in a link, and the ceiling ray is made once (row 5b-2512).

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
    # Rows 5b-2510 and 5b-2511: the state of every setting is no sign of a change.
    for name in ("set-structural-settings", "set-reinforcement-settings"):
        has = load(name).provides()
        so = {"before": "a setting: yes", "after": "a setting: yes", "refused": "(null)"}
        check(KEPT_NOTHING(reply(name, **so), has) == "NOTHING CHANGED", "%s, already so: NOTHING CHANGED" % name)
        check(KEPT_NOTHING(reply(name, **dict(so, refused="No setting is called that.")), has) == "REFUSED",
              "%s, a setting it does not have: REFUSED" % name)
        check(KEPT_NOTHING(reply(name, changed="1", **so), has) is None, "%s, one setting changed: KEPT" % name)
    stopped = reply("tag-elements-in-view", tagged="40", notReached="60 item(s) [101, ...]")
    check("notReached" in stopped["provides"]
          and KEPT_NOTHING(stopped, load("tag-elements-in-view").provides()) is None,
          "tag-elements-in-view: stopped in time with tags placed is KEPT")
    # Rows 5b-2542 and 5b-2544: nothing given is shown in the view.
    for name in ("tag-elements-in-view", "place-reinforcement-symbols"):
        none = reply(name, notShown="12 item(s) [101, ...]", refused="None of the 12 given is shown there.")
        check("notShown" in none["provides"] and KEPT_NOTHING(none, load(name).provides()) == "REFUSED",
              "%s: nothing given is shown in the view reads REFUSED" % name)
        some = reply(name, notShown="12 item(s) [101, ...]")
        check(KEPT_NOTHING(some, load(name).provides()) == "NOTHING CHANGED",
              "%s: the rest already marked reads NOTHING CHANGED" % name)


# name: (version, [must be in the code], [must NOT be in the code], [outputs])
RULES = {
    "find-untagged-elements": (4, ["else if (!shownHere.Contains(element.Id) && (isOff(element) || !onThisPlan(element))) notShown++; "
                                   "else if (tagged.Contains(element.Id))", "not shown in this view and not counted", "Turned off in '{0}': {1}."],
                               [], ["notShown", "hiddenTags", "findings"]),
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
    "check-valve-accessibility": (4, ["insideOf(doc, zone)", "insideOf(linkDocs[i], moved)",
                                      "if (upward == null && ceilingIds.Count > 0)",
                                      "if (upwardInLinks == null)"], ["var intersector = new"], []),
    "check-equipment-clearance": (4, ["insideOf(doc, zone)", "insideOf(linkDocs[i], moved)"], [], []),
    "tag-elements-in-view": (9, ["const long MostMs = 30000;", "ElementOwnerViewFilter(view.Id)", "STOPPED IN TIME: ",
                                 "Element.ChangeTypeId(doc, sameType"],
                             ["made.ChangeTypeId(chosenTypeId)"], ["notReached"]),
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
            ("read-space-loads", ["withoutLoad"], "noLoad"),
            ("set-mep-insulation", ["typeGiven", "typeFitsDucts", "ductSideLeft", "typeSaid"], "thickness"),
            ("tag-elements-in-view", ["planned", "madeHere", "wrongType", "corrected", "started"], "notTagged")):
        top = at_the_top(name)
        check(still in top, "%s: `%s` is read at the top, so the reader sees the card" % (name, still))
        for table in inside:
            check(table not in top, "%s: `%s` is not left behind" % (name, table))


def the_proofs():
    print("4. No card is still called proven on the proof of older code")
    for name in sorted(RULES):
        frag = load(name)
        check(frag.status != "PROVEN" or not frag.proof_is_stale(), "%s is %s" % (name, frag.status))


def the_tags():
    print("5. Tagging reads first, tags after, and stops in time")
    text = code("tag-elements-in-view")
    start, end = text.find("foreach (var plan in planned)"), text.find("var placedMs = elapsedMs();")
    check(0 < start < end, "the tags are made in a loop of their own")
    loop = text[start:end] if 0 < start < end else ""
    check("IndependentTag.Create(" in loop, "and an ordinary tag is made there")
    check(text.rfind("get_BoundingBox(") < start and text.rfind("ownPoint(") < start,
          "every extent and point is read before it")
    for slow in ("GetTypeId", "ChangeTypeId", "Activate()", "FilteredElementCollector", "GetElement(", "Location"):
        check(loop != "" and slow not in loop, "nothing between two tags asks for %s" % slow)
    clock = loop.find("elapsedMs() > MostMs")
    check(0 < clock < loop.find("IndependentTag.Create("), "the clock is looked at before each tag")
    check("Count > 0 && elapsedMs() > MostMs" in loop, "and never before the first, so a call always gets on")
    check(len(re.findall(r"Count > 0 && elapsedMs\(\) > MostMs\) \{ notReached\.Add\(element\.Id\); continue; \}", text)) == 2,
          "what is left is named, for rooms, spaces and zones too")
    check(0 <= loop.find("if (hasOne(element))") < loop.find("IndependentTag.Create("),
          "an element handed in twice is tagged once")
    shown = text.find("var shownHere = new HashSet<ElementId>(")
    left_out = text.find("if (!isShown(element) && !(hostsOfShownTags.Contains(element.Id) && hasOne(element))) { notShown.Add(element.Id);")
    check(0 < shown < left_out < text.find("planned.Add("), "what the view does not show is never planned a tag")
    check(0 < left_out < text.find("hiddenTags++"), "a tag on what the view does not show does not make it tagged there")
    check(text.count("var shownHere = new HashSet<ElementId>(") == 1 and shown < text.find("in refused =="),
          "and the view is asked once, before the elements")
    check("notShown.Count == inOrder.Count) refused =" in text, "none shown is refused")
    check(0 < text.find("view is View3D && !((View3D)view).IsLocked) refused =") < shown,
          "and a 3D view that is not locked, before any element is looked at")
    check(0 < text.find("spatialTagged++;") < left_out,
          "rooms, spaces and zones keep their own rule, before it")
    find = code("find-untagged-elements")
    for name, body in (("tag-elements-in-view", text), ("find-untagged-elements", find)):
        check("new ElementOwnerViewFilter(view.Id)" in body and "hiddenTags++" in body,
              "%s: a tag the view hides counts as a tag, and is said" % name)
    bars = code("place-reinforcement-symbols")
    check(0 < bars.find("if (!isShown(host, entry.Item3)) { notShown.Add(host.Id);") < bars.find("RebarSystemSpanSymbol.Create(")
          and "notShown.Count == hosts.Count) { refused =" in bars,
          "place-reinforcement-symbols: the same, and none shown is refused")


def the_zones():
    print("6. The boxes are compared before any solid is")
    for name in ("check-valve-accessibility", "check-equipment-clearance"):
        text = code(name)
        check(text.count("new ElementIntersectsSolidFilter(") == 1, "%s: a solid is asked about in one place" % name)
        quick = text.find("new BoundingBoxIntersectsFilter(new Outline(low - spare, high + spare))")
        check(0 < quick < text.find("new ElementIntersectsSolidFilter("), "%s: and the boxes go first" % name)
    valves = code("check-valve-accessibility")
    check(valves.count("new ReferenceIntersector(") == 2
          and 0 < valves.find("ReferenceIntersector upward = null;") < valves.find("foreach (var accessory in accessories)"),
          "check-valve-accessibility: the two rays outlive the valve they were made for")


the_word()
the_code()
the_answer()
the_proofs()
the_tags()
the_zones()

print()
if failures:
    print("%d check(s) FAILED:" % len(failures))
    for failure in failures:
        print("  - " + failure)
    sys.exit(1)
print("All checks passed.")
