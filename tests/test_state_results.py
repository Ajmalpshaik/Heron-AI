#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A result that says what the model HOLDS never hides a card's own no, and never
says that something was changed - or that nothing was.

    python tests/test_state_results.py

Seen on Revit 2024, 2026-12-27: SET_FAMILY_FORMULA was refused by Revit on a
parameter that already had a formula, nothing changed, and the reply opened
KEPT - because the card hands back the formula the parameter still has, and
D-168 asks for every result to read zero.

WHAT IT HOLDS
  1. THE CARD CHECKER KNOWS `state: true`, and refuses it on a need, on
     bookkeeping, misspelt, or on every result a card has.
  2. THE RULE, on made-up cards: KEPT becomes REFUSED only past a MARKED
     result, only with a sentence saying no, and only when everything else the
     card says it did reads nothing. All in doubt stays KEPT.
  3. THE WHOLE LIBRARY: no card without the mark is told REFUSED past a filled
     result, and an answer already told NOTHING CHANGED still is.
  4. A CARD'S NO UNDER ANOTHER NAME (row 5b-2408): a text output declared
     `role: refusal` is read as `refused` is, by the role and never by the name.
     The cards that say it so are named here, each read in its C#.
  5. A NAME THAT IS NOT THERE: REPLACE_MATERIAL's `leaveOut`, through its card.
  6. SET_SHARED_PARAMETER_FILE, read by hand: its `newFile` is filled on every run.
  7. A SETTING ALREADY SO: the two settings cards that hand back every setting
     before and after read NOTHING CHANGED when no value moved (row 5b-2427).

tests/test_outcome_line.py holds the same through the door and in the run record.
"""

import ast
import io
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))

import heron_fragment as HF                                       # noqa: E402



def the_rule_itself():
    """
    `kept_nothing` and what it calls, READ out of heron_server_core and not
    imported: that file needs the MCP SDK, which CI's sweep does not install.
    Taken by name with every name they use, so one that moves is a NameError
    here and never a check that quietly judges nothing.
    """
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


KEPT_NOTHING = the_rule_itself()
FAILURES = []
UNSEEN = {"events": 0, "unreadable": 0, "witnessed": False, "total": 0}
NO = "Revit refused it. Nothing was kept."


def check(condition, what):
    print("  %s  %s" % ("ok  " if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def result(name, kind, state=None):
    entry = {"name": name, "role": "result", "type": kind}
    if state is not None:
        entry["state"] = state
    return entry


REFUSED = {"name": "refused", "role": "accounting", "type": "string"}


def problems_of(side, *entries):
    found = []
    HF._check_contract_side(side, list(entries), found, "sample")
    return [p for p in found if "state" in p]


def card_checker():
    print("1. The card checker knows `state`")
    done = result("changed", "int")
    check(not problems_of("provides", result("before", "string", True), done),
          "`state: true` on a result, beside one that says what was done, is no problem")
    check(problems_of("needs", dict(result("before", "string", True))),
          "on a need it is one")
    check(problems_of("provides", dict(REFUSED, state=True), done),
          "on bookkeeping it is one")
    check(problems_of("provides", result("before", "string", "yes"), done)
          and problems_of("provides", result("before", "string", False), done),
          "any value but `true` is one")
    check(problems_of("provides", result("before", "string", True)),
          "and so is a card whose every result is marked: nothing says what was done")


def word(provides, values, changes=None):
    return KEPT_NOTHING({"changes": changes or UNSEEN, "provides": values}, provides)


def the_rule():
    print("2. The rule, on made-up cards")
    marked = [result("holds", "string", True), result("done", "int"),
              result("cleared", "bool"), REFUSED]
    plain = [result("holds", "string"), result("done", "int"),
             result("cleared", "bool"), REFUSED]
    said_no = {"holds": "Height / 5", "done": "0", "cleared": "false", "refused": NO}

    check(word(marked, said_no) == "REFUSED", "refused, the old value handed back: REFUSED")
    check(word(plain, said_no) is None,
          "the same reply from a card that does not mark it stays KEPT - there the text may "
          "be the thing made")
    for what, over in (
            ("a count that is not zero - a partial result", {"done": "1"}),
            ("a raised flag", {"cleared": "true"}),
            ("a flag that is neither true nor false", {"cleared": "(null)"}),
            ("a count that is an object's type name", {"done": "FamilyParameter"}),
            ("no word of refusal", {"refused": "(null)"}),
            ("an empty refusal", {"refused": ""})):
        check(word(marked, dict(said_no, **over)) is None, "%s: KEPT" % what)
    check(word(marked, {"holds": "150", "done": "0", "cleared": "true", "refused": "(null)"})
          is None, "a value really cleared, Revit raising no event: KEPT, never NOTHING CHANGED")
    missing = dict(said_no)
    del missing["cleared"]
    check(word(marked, missing) is None, "a result that did not come back: KEPT")
    counted = {"events": 1, "unreadable": 0, "witnessed": True, "total": 4}
    check(word(marked, said_no, counted) is None, "Revit counted a change: KEPT")
    listed = [result("holds", "string", True), result("done", "int"),
              {"name": "refused", "role": "accounting", "type": "IList<string>"}]
    check(word(listed, {"holds": "a", "done": "0", "refused": "1 item(s) [one]"}) is None,
          "a LIST of what was passed over is not the card's no to the request: KEPT")
    check(word(marked, dict(said_no, holds="")) == "REFUSED"
          and word(marked, dict(said_no, holds="", refused="(null)")) == "NOTHING CHANGED",
          "with nothing held, both words are said as before")


def nothing_of(kind):
    kind = str(kind or "").strip().lower()
    if kind.startswith(("ilist", "icollection", "list")):
        return "0 item(s)"
    if kind.startswith("idictionary"):
        return "0 entry(ies)"
    if kind in ("int", "long", "double"):
        return "0"
    return "false" if kind == "bool" else "" if kind == "string" else "(null)"


def filled(kind):
    kind = str(kind or "").strip().lower()
    if kind.startswith(("ilist", "icollection", "list")):
        return "1 item(s) [one]"
    if kind.startswith("idictionary"):
        return "1 entry(ies)"
    if kind in ("int", "long", "double"):
        return "2"
    return "true" if kind == "bool" else "something" if kind == "string" else "101"


def the_library():
    print("3. The whole library")
    found, _problems = HF.load_all()
    wrong, marks, judged = [], [], 0
    reads = [f.slug for f in found.values() if f.data.get("risk") in ("READ", "ANALYZE")
             and any(isinstance(p, dict) and "state" in p for p in f.provides())]
    check(not reads, "no card that reads carries the mark: there a filled result is the answer, "
          "and revit_read asks the same rule - found %r" % reads)
    save = None
    for frag in found.values():
        provides = [p for p in frag.provides() if isinstance(p, dict) and p.get("name")]
        results = [p for p in provides if p.get("role") == "result"]
        if frag.data.get("capability") == "SAVE_DOCUMENT":
            save = provides
        if not any(p["name"] == "refused" for p in provides) or not results:
            continue
        judged += 1
        no = dict((p["name"], nothing_of(p.get("type"))) for p in provides)
        kind = next(str(p.get("type")) for p in provides if p["name"] == "refused")
        no["refused"] = NO if kind.lower() == "string" else filled(kind)
        for p in results:
            said = word(provides, dict(no, **{p["name"]: filled(p.get("type"))}))
            if p.get("state") is True:
                marks.append("%s.%s" % (frag.data.get("capability"), p["name"]))
                if said != "REFUSED":
                    wrong.append("%s.%s is marked and gave %r" % (frag.slug, p["name"], said))
            # A raised flag on an unmarked card is read as nothing, as it was
            # before the mark: D-168's reading, not judged here.
            elif said is not None and str(p.get("type")).strip().lower() != "bool":
                wrong.append("%s.%s is filled and gave %r" % (frag.slug, p["name"], said))
    check(judged > 300, "every card with a `refused` and a result was judged (%d)" % judged)
    check(not wrong, "one filled result keeps KEPT unless the card marks it - found %r" % wrong[:5])
    check("SET_FAMILY_FORMULA.formulaNow" in marks and "SET_FAMILY_FORMULA.valueNow" in marks,
          "SET_FAMILY_FORMULA marks the formula and the value it reads back (%s)"
          % ", ".join(sorted(marks)))
    asked = dict((p["name"], nothing_of(p.get("type"))) for p in save or [])
    asked.update(closeAsked="true", refused="(null)")
    check(save and word(save, asked) == "NOTHING CHANGED",
          "a save that only asked for the window to be closed is NOTHING CHANGED, as before "
          "(row 5b-2289)")


# EACH WAS READ IN ITS C# on 2026-12-27: `problem` is filled only where nothing
# was changed. One more card here is one more to read, not a number to raise.
# SET_VIEW_SECTION_BOX was read on 2026-12-28 (row 5b-2744): `refusalReasons` is
# filled for no view, a view that takes no box, or nothing to enclose, and each of
# those ends before the box is set.
SAY_NO_IN_PROBLEM = ["ADD_DATUM_LEADERS", "CREATE_3D_VIEW", "CREATE_FLOOR", "CREATE_MEP_RUNS", "CREATE_PIPE_SEGMENT",
                     "DIMENSION_ELEMENT_FACES", "DIMENSION_ROOMS", "EXPORT_MODEL_TO_NWC",
                     "FLIP_ELEMENTS", "GROUP_ELEMENTS", "HIDE_ELEMENTS", "OFFSET_PART_FACES",
                     "PLACE_HOSTED_FAMILY", "SET_ROUTING_PREFERENCE", "SET_VIEW_SECTION_BOX",
                     "SNAP_TO_GRID", "WRITE_FAMILY_SIZE_TABLE"]
# The same, under the name `refusal`, read on 2026-12-28 (row 5b-2690).
SAY_NO_IN_REFUSAL = ["ATTACH_COLUMNS", "ATTACH_WALLS", "COPY_ELEMENTS_BETWEEN_DOCUMENTS",
                     "CREATE_RAILING", "CREATE_WIRES", "DIVIDE_PARTS", "EDIT_RAILING",
                     "EDIT_SLAB_SHAPE", "EDIT_TOPOSOLID", "IMPORT_CAD", "PAINT_FACES",
                     "PLACE_WALL_SWEEPS", "SET_FAMILY_LABEL_LAYOUT", "SET_RAILING_TYPE",
                     "SET_SHEET_REVISIONS", "SYNC_SPACES_WITH_LINKED_ROOMS"]
# Where `problem` can stand beside work done, or it is not certain that it cannot.
LEFT_ALONE = ["OPEN_FAMILY_FOR_EDITING"]


def a_no_by_its_role():
    print("4. A card's no under another name")
    said = {"name": "problem", "role": "refusal", "type": "string"}
    kept = {"name": "problem", "role": "accounting", "type": "string"}
    done, flag = result("done", "int"), result("cleared", "bool")
    values = {"done": "0", "cleared": "false", "problem": NO}
    check(word([done, flag, said], values) == "REFUSED",
          "a `problem` declared `role: refusal`, nothing done: REFUSED")
    check(word([done, flag, kept], values) == "NOTHING CHANGED",
          "the same `problem` declared bookkeeping reads as before - the role says it, not the name")
    check(word([done, flag, said], dict(values, problem="")) == "NOTHING CHANGED",
          "an empty one says no to nothing: NOTHING CHANGED")
    check(word([done, flag, said], dict(values, done="1")) is None, "beside work done: KEPT")
    check(word([done, flag, said], dict(values, cleared="true")) is None,
          "beside a raised flag: KEPT, never REFUSED and never NOTHING CHANGED")
    check(word([done, dict(said, type="IList<string>")],
               {"done": "0", "problem": "1 item(s) [one]"}) == "NOTHING CHANGED",
          "a LIST with that role is what was passed over, and reads as before")
    check(word([done, dict(REFUSED), said], {"done": "0", "refused": "", "problem": NO})
          == "NOTHING CHANGED", "a card with a `refused` is still read by that alone")
    check(word([result("holds", "int", True), flag, said],
               {"holds": "9", "cleared": "false", "problem": NO}) == "REFUSED",
          "and it is believed past what the model holds, as `refused` is")

    found, _problems = HF.load_all()
    cards = dict((f.data.get("capability"), f) for f in found.values())
    by_role = sorted(name for name, f in cards.items()
                     if not any(p.get("name") == "refused" for p in f.provides())
                     and any(p.get("role") == "refusal" and p.get("type") == "string"
                             for p in f.provides()))
    read = sorted(SAY_NO_IN_PROBLEM + SAY_NO_IN_REFUSAL)
    check(by_role == read, "the cards that say no so are the ones read - unlisted %r, gone %r"
          % (sorted(set(by_role) - set(read)), sorted(set(read) - set(by_role))))
    for name in SAY_NO_IN_PROBLEM + LEFT_ALONE:
        provides = [p for p in cards[name].provides() if p.get("name")]
        no = dict((p["name"], nothing_of(p.get("type"))) for p in provides)
        # By its role, whatever the card calls it; the ones left alone have a `problem`.
        # A list with that role is what was passed over, HIDE_ELEMENTS' ids among them.
        said_in = next((p["name"] for p in provides if p.get("role") == "refusal"
                        and p.get("type") == "string"), "problem")
        no[said_in] = NO
        want = "REFUSED" if name in SAY_NO_IN_PROBLEM else "NOTHING CHANGED"
        check(word(provides, no) == want, "%s, its `%s` filled and nothing done: %s"
              % (name, said_in, want))
        if name in LEFT_ALONE:
            continue
        wrong = []
        for p in provides:
            if p.get("role") == "result" and p.get("state") is not True:
                if word(provides, dict(no, **{p["name"]: filled(p.get("type"))})) is not None:
                    wrong.append(p["name"])
        check(not wrong, "%s: with any one thing done beside it, KEPT - found %r" % (name, wrong))
    table = [p for p in cards["WRITE_FAMILY_SIZE_TABLE"].provides() if p.get("name")]
    held = dict((p["name"], nothing_of(p.get("type"))) for p in table)
    held.update(rowsBefore="9", rowsAfter="9", problem=NO)
    check(word(table, held) == "REFUSED",
          "a refused import into a family that has a table, 9 rows before and 9 after: REFUSED")

    # Row 5b-2870: the reply still carries the yes/no the card leaves behind, listed or not.
    group = [p for p in cards["GROUP_ELEMENTS"].provides() if p.get("name")]
    one = {"groupId": "(null)", "grouped": "0", "groupName": "", "refused": "true",
           "refusalReason": "Only one element was given.", "findings": "0 item(s)"}
    made = {"groupId": "1 item(s) [id 9001]", "grouped": "3", "groupName": "Group 1", "refused": "false",
            "refusalReason": "", "findings": "1 item(s) [Grouped 3 elements]"}
    check(word(group, one) == "REFUSED", "one element handed to GROUP_ELEMENTS: REFUSED, not NOTHING CHANGED")
    check(word(group, made) is None, "and a group it made: KEPT")
    counted = {"events": 1, "unreadable": 0, "witnessed": True, "total": 1}
    check(word(group, one, counted) is None, "and a refusal Revit could not take back whole: KEPT")


def a_wrong_name_is_refused():
    print("5. A name that is not there is a refusal")
    found, _problems = HF.load_all()
    card = next(f for f in found.values() if f.data.get("capability") == "REPLACE_MATERIAL")
    provides = [p for p in card.provides() if p.get("name")]
    no = dict((p["name"], nothing_of(p.get("type"))) for p in provides)
    no.update(refused="leaveOut could not be read as asked. NOTHING WAS CHANGED", findings=filled("IList<string>"))
    check(word(provides, no) == "REFUSED",
          "REPLACE_MATERIAL, a leaveOut nothing is called, nothing swapped: REFUSED (seen as "
          "NOTHING CHANGED on Revit 2024, 2026-12-27)")
    check(word(provides, dict(no, refused="")) == "NOTHING CHANGED",
          "REPLACE_MATERIAL, a material nothing uses: NOTHING CHANGED, as before")
    card = next(f for f in found.values() if f.data.get("capability") == "CREATE_EDGE_SWEEPS")
    provides = [p for p in card.provides() if p.get("name")]
    no = dict((p["name"], nothing_of(p.get("type"))) for p in provides)
    no.update(report="No fascia type is named so. NOTHING WAS MADE.", findings=filled("IList<string>"))
    check(word(provides, dict(no, refused=no["report"])) == "REFUSED",
          "CREATE_EDGE_SWEEPS, a type name the project has not got: REFUSED (seen as "
          "NOTHING CHANGED on Revit 2024, 2026-12-27)")
    check(word(provides, no) == "NOTHING CHANGED",
          "CREATE_EDGE_SWEEPS, a wall handed in for a fascia: NOTHING CHANGED, as before")


def the_shared_parameter_file():
    """Seen on Revit 2024, 2026-12-27: four refusals in words, and KEPT above each."""
    print("6. SET_SHARED_PARAMETER_FILE, whose `newFile` is filled on every run")
    found, _problems = HF.load_all()
    card = next(f for f in found.values() if f.data.get("capability") == "SET_SHARED_PARAMETER_FILE")
    provides = [p for p in card.provides() if p.get("name")]
    held = dict((p["name"], nothing_of(p.get("type"))) for p in provides)
    held.update(newFile="C:\\Standards\\A.txt", oldFile="C:\\Standards\\A.txt", refused=NO)
    check(word(provides, held) == "REFUSED", "refused, the old file still set: REFUSED")
    check(word(provides, dict(held, refused="(null)", changed="true", newFile="C:\\Standards\\B.txt")) is None,
          "another file set: KEPT")


def already_so():
    print("7. A setting asked for that is already so (row 5b-2427)")
    # Seen on Revit 2024, 2026-12-27: "Every setting asked for is already so, so
    # nothing was changed", under KEPT. The two cards hand back every setting
    # before and after, whatever they did, and called both a result.
    found, _problems = HF.load_all()
    cards = dict((f.data.get("capability"), f) for f in found.values())
    for name in ("SET_ENERGY_SETTINGS", "SET_MECHANICAL_SETTINGS"):
        provides = [p for p in cards[name].provides() if p.get("name")]
        same = dict((p["name"], nothing_of(p.get("type"))) for p in provides)
        same.update(before="building type office", after="building type office", refused="(null)")
        check(word(provides, same) == "NOTHING CHANGED",
              "%s, already so: NOTHING CHANGED - said %r" % (name, word(provides, same)))
        check(word(provides, dict(same, after="", refused=NO)) == "REFUSED",
              "%s, refused by Revit: REFUSED" % name)
        check(word(provides, dict(same, after="building type school", changed="1")) is None,
              "%s, one setting changed: KEPT" % name)


def main():
    card_checker()
    the_rule()
    the_library()
    a_no_by_its_role()
    a_wrong_name_is_refused()
    the_shared_parameter_file()
    already_so()
    print()
    if FAILURES:
        print("FAILED  %d check(s):" % len(FAILURES))
        for one in FAILURES:
            print("  - %s" % one)
        return 1
    print("PASSED")
    return 0


if __name__ == "__main__":
    sys.exit(main())
