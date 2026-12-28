#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   18
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
What an earlier tool leaves has to be what this one takes, or nothing is sent.

    python tests/test_chain_fit.py

FRAGMENT-ISSUES row 5b-2464. A call that named FILTER_ELEMENTS_BY_ID in
`expect_from` was run on what was selected in Revit, because the tool it was
sent to reads its elements under another name; and a map of text was bound where
a map of numbers was wanted. Both can be read off the cards.

WHAT IT PROVES
  1. THE RULE, on made-up cards and on the library's own: a source that fits
     nothing is refused, and one that fits - by its name, by `binds`, by what a
     step made, by an earlier step of the chain, by what a step selected in
     Revit, or by a name its code only mentions - is not.
  2. THE CHAIN IT ASKS ABOUT is the one this chat ran, and a step too many is
     kept rather than one too few.
  3. THE WHOLE LIBRARY, PAIR BY PAIR: a tool that leaves elements goes on to
     every tool that takes them, but for the ones named here.
  4. THE THREE DOORS refuse with nothing sent, send the same call when it fits,
     and never hold back a call that names no earlier tool (needs the MCP SDK).
  5. WHAT WAS TYPED FOR AN INPUT NOBODY TYPES is refused too (row 5b-2465);
     tests/test_mcp_serves.py asks the doors themselves.

WHAT IT DOES NOT
  It is not a Revit. That the add-in binds what is let through is the C#'s, and
  the Revit check's in docs/needs-checking/group-un.md.
"""

import io
import os
import shutil
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "brain"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))
sys.path.insert(0, os.path.join(ROOT, "tests", "support"))
import scratch_audit                                            # noqa: E402

# This run's audit lines go to a scratch folder, never the owner's real trail.
scratch_audit.plant()

import heron_fragment as HF                                     # noqa: E402

try:
    import heron_chain_fit as FIT                               # noqa: E402
except ImportError:
    FIT = None

SKIPPED = 3
FAILURES = []

ELEMENTS = {"name": "elements", "type": "IList<Element>"}


def check(condition, description):
    print("  %-4s %s" % ("ok" if condition else "FAIL", description))
    if not condition:
        FAILURES.append(description)


def step(capability, *provides, **more):
    return {"capability": capability, "needs": more.get("needs") or [],
            "code": more.get("code") or "",
            "provides": [{"name": n, "type": t} for n, t in provides]}


def library():
    """Every live card as one step, by its folder name."""
    found, _ = HF.load_all()
    cards = {}
    for frag in found.values():
        if frag.status == "DEPRECATED":
            continue
        path = os.path.join(ROOT, "brain", "fragments", frag.slug, "impl", "any", "fragment.cs")
        if not os.path.isfile(path):
            continue
        with io.open(path, encoding="utf-8") as fh:
            code = FIT.without_comments(fh.read())
        cards[frag.slug] = {"capability": frag.slug.replace("-", "_").upper(), "code": code,
                            "needs": frag.needs(), "provides": frag.provides()}
    return cards


def the_rule():
    print("The rule, on made-up cards")
    openings = [{"name": "openings", "type": "IList<Element>"}]
    finder = step("FIND_THINGS", ("elements", "IList<Element>"))
    said = FIT.refusal("AUDIT_THINGS", openings, "find-things", [finder])
    check(said is not None and "Nothing has been sent" in said and "`openings`" in said
          and "`elements`" in said and "selected in Revit" in said
          and "SET_SELECTION" in said and 'expect_from="find-things"' in said,
          "a source that fits nothing is refused: what each has, and the way that works")
    check(FIT.refusal("AUDIT_THINGS", [dict(openings[0], binds="elements")], "find-things",
                      [finder]) is None,
          "the same tool with `binds: elements` takes them")
    check(FIT.refusal("USE_THINGS", [ELEMENTS], "find-things", [finder]) is None,
          "a tool that takes `elements` is not touched")
    check(FIT.refusal("USE_THINGS", [ELEMENTS], "make-things",
                      [step("MAKE_THINGS", ("created", "IList<ElementId>"))]) is None,
          "nor one after a tool that made something")
    check(FIT.refusal("USE_THINGS", [ELEMENTS], "find-thing",
                      [step("FIND_THING", ("elements", "Element"))]) is None,
          "one element for a list of them is the add-in's to turn, and is let through")

    said = FIT.refusal("USE_THINGS", [ELEMENTS], "list-things",
                       [step("LIST_THINGS", ("names", "IList<string>"))])
    check(said is not None and "FILTER_ELEMENTS_BY_ID" in said and "SET_SELECTION" not in said,
          "a tool that leaves no elements is refused, and is not sent to SET_SELECTION with them")
    check(FIT.refusal("USE_THINGS", [ELEMENTS], "list-things",
                      [finder, step("LIST_THINGS", ("names", "IList<string>"))]) is None,
          "but the elements a step before it left are still carried")
    check(FIT.refusal("USE_THINGS", [ELEMENTS], "say-things",
                      [step("SAY_THINGS", code="var elements = chosen;")]) is None,
          "a name the code leaves without saying so on its card counts as left")
    check(FIT.refusal("USE_THINGS", [ELEMENTS], "select-things",
                      [step("SELECT_THINGS", code="uidoc.Selection.SetElementIds(ids);")]) is None,
          "after a tool that selected them in Revit, the selection is what was meant")
    check(FIT.refusal("ONLY_ASKS", [{"name": "level", "type": "Level", "source": "request"}],
                      "find-things", [finder]) is None,
          "a tool that takes nothing from an earlier one is not touched")
    check(FIT.refusal("TWO_SETS", [ELEMENTS, dict(openings[0], name="others")], "list-things",
                      [step("LIST_THINGS", ("names", "IList<string>"))]) is None,
          "with two sets to fill the add-in refuses by itself, and is left to")

    numbers = [{"name": "values", "type": "IDictionary<ElementId, double>"}]
    said = FIT.refusal("PAINT", numbers, "read-things",
                       [step("READ_THINGS", ("values", "IDictionary<ElementId, string>"))])
    check(said is not None and "Nothing has been sent" in said and "text for each element" in said
          and "numbers for each element" in said,
          "text for each element where numbers are wanted is refused in those words")
    check(FIT.refusal("PAINT", numbers, "measure",
                      [step("MEASURE", ("values", "IDictionary<ElementId,double>"))]) is None,
          "numbers are taken, however the card spaces the type")


def what_was_typed():
    print("A value typed that this tool will not read (row 5b-2465)")
    needs = [ELEMENTS, {"name": "doc", "type": "Document"},
             {"name": "option", "type": "string", "source": "request"}]
    typed = [{"name": "elements", "value": "101"}]
    for changes in (True, False):
        said = FIT.typed_refusal("COPY_THINGS", needs, ["elements"], changes=changes)
        check(said is not None and "Nothing has been sent" in said and "elements=selected" in said
              and "expect_from" in said,
              "typed elements are refused on a %s" % ("change" if changes else "read"))
    check(FIT.typed_refusal("COPY_THINGS", needs, [], ["optoin"], ["option (string)"],
                            changes=True) is not None
          and FIT.typed_refusal("COPY_THINGS", needs, [], ["optoin"], ["option (string)"]) is None,
          "a name the card does not have is refused on a change, and left as a note on a read")
    check(FIT.typed_refusal("COPY_THINGS", needs, ["doc"], changes=True) is not None
          and FIT.typed_refusal("COPY_THINGS", needs, ["doc"]) is None,
          "and so is one Heron fills itself")
    check(FIT.not_read(["elements"], typed, "") == ["elements"]
          and FIT.not_read(["elements"], [{"name": "elements", "value": " Selected "}], "") == []
          and FIT.not_read(["elements"], [{"name": "elements", "value": "selected"}], "x")
          == ["elements"],
          "`selected` typed for them means the selection, unless an earlier step is named")
    check(FIT.typed_refusal("COPY_THINGS", needs, [], [], ["option (string)"], changes=True) is None,
          "a call that types only what is taken is not touched")


def the_chain():
    print("The chain this chat ran")
    chain = FIT.Chain()
    check(chain.steps("a") == ["a"] and not chain.begun(),
          "before anything ran, only the step that was named is asked")
    chain.ran("a", False, True)
    chain.ran("b", True, True)
    check(chain.steps("B") == ["a", "b"], "a call that went on from another keeps both")
    check(chain.steps("a") is None, "an older step than the last is the add-in's to refuse")
    chain.ran("c", False, True)
    check(chain.steps("c") == ["c"], "a call that named none starts afresh")
    chain.ran("d", False, False)
    check(chain.steps("d") == ["c", "d"], "one whose answer was lost keeps what may be there")

    # A PROCESS STARTED AGAIN KNOWS NOTHING OF THE STEPS BEFORE. What the step
    # it is told of took from a chain may be carried still.
    middle = step("MEASURE", ("found", "double"), needs=[dict(ELEMENTS)])
    check(FIT.refusal("USE_THINGS", [ELEMENTS], "measure", [middle]) is not None
          and FIT.refusal("USE_THINGS", [ELEMENTS], "measure", [FIT.begun_elsewhere(middle)]) is None,
          "a chain begun in another process is not refused for what cannot be known here")


#: Live tools that read their elements under a name of their own and do not say
#: `binds: elements`. Each is refused after a find, with the way round it. None is
#: left: CHECK_SLEEVE_SIZE, the last, says it since its version 6.
OWN_NAME = {}

#: Pairs whose name fits and whose type does not.
WRONG_TYPE = {("dimension-rooms", "group-and-count"),
              ("read-element-parameters", "show-analysis-heatmap")}


def the_library():
    print("Every tool of the library after every other")
    cards = library()
    finders = [s for s, c in cards.items()
               if any(p.get("name") == "elements" and "Element>" in str(p.get("type"))
                      for p in c["provides"])]
    check(len(cards) > 500 and len(finders) > 10,
          "%d live tools read, %d of them leave `elements`" % (len(cards), len(finders)))

    wrong, refused_after_a_find = set(), set()
    for taker, card in sorted(cards.items()):
        for giver, before in cards.items():
            found = FIT.misfit(card["needs"], [before])
            if found is None:
                continue
            if found[0] == FIT.WRONG_TYPE:
                wrong.add((giver, taker))
            elif giver in finders:
                refused_after_a_find.add(taker)
    check(wrong == WRONG_TYPE, "the pairs refused for their type are the ones named here (%s)"
          % sorted(wrong ^ WRONG_TYPE))
    check(refused_after_a_find == set(OWN_NAME),
          "after a tool that finds elements, only the ones named here are refused (%s)"
          % sorted(refused_after_a_find ^ set(OWN_NAME)))

    for slug, need in (("audit-mep-openings", "openings"), ("check-sleeve-size", "sleeves"),
                       ("check-ceiling-coordination", "devices"),
                       ("check-equipment-clearance", "equipment"),
                       ("check-fixture-connectivity", "fixtures"),
                       ("check-valve-accessibility", "accessories"),
                       ("draw-mep-from-cad", "imports"), ("select-group-members", "containers")):
        entry = [n for n in cards[slug]["needs"] if n.get("name") == need]
        check(entry and entry[0].get("binds") == "elements" and FIT.from_selection(entry[0])
              and FIT.misfit(cards[slug]["needs"], [cards["filter-elements-by-id"]]) is None,
              "%s takes what a find left as its `%s`, and the selection still when none is named"
              % (slug, need))
    for measured in ("measure-mep-velocity", "report-duct-weight"):
        check(FIT.misfit(cards["show-analysis-heatmap"]["needs"], [cards[measured]]) is None,
              "the heat map takes what %s leaves" % measured)


def the_doors():
    """Through the real tool functions, against a stand-in Revit."""
    print("The three doors")
    import test_outcome_line as DOORS
    version, broken = DOORS.sdk_version()
    if version is None:
        print("  SKIPPED - no MCP SDK (%s); the doors were not asked" % (broken or "none installed"))
        return False
    import live_revit_guard as GUARD
    import heron_bridge_client as bridge
    guard = GUARD.Guard.around(bridge).install()
    home = tempfile.mkdtemp(prefix="heron-chain-fit-")
    had = dict((key, os.environ.get(key)) for key in ("HERON_KNOWLEDGE", "HERON_AUDIT"))
    os.environ["HERON_KNOWLEDGE"] = home
    os.environ["HERON_AUDIT"] = os.path.join(home, "audit")
    real = bridge.DISCOVERY_DIR, getattr(bridge, "RUNS_DIR", None)
    bridge.DISCOVERY_DIR, bridge.RUNS_DIR = os.path.join(home, "bridges"), os.path.join(home, "runs")
    os.makedirs(bridge.DISCOVERY_DIR)
    os.makedirs(bridge.RUNS_DIR)
    stage = None
    try:
        import heron_mcp_server as module
        import heron_server_core as core
        stage = DOORS.Stage(module, core)

        def call(door, capability, expect_from="", values="", after=(), keep=False):
            """The door's reply, and how many times Revit was asked for a run."""
            if not keep:
                stage.fresh(dict(DOORS.READ_OK))
                if FIT is not None:
                    module._CHAIN = FIT.Chain()
            for folder, continued in after if hasattr(module, "_CHAIN") else ():
                module._CHAIN.ran(folder, continued, True)
            stage.revit.asked[:] = []
            said = getattr(module, door)(capability=capability, values=values,
                                         expect_from=expect_from)
            return said, len(stage.revit.asked)

        for door, capability in (("revit_read", "CHECK_SLEEVE_SIZE"),):
            said, asked = call(door, capability, "filter-elements-by-id")
            check(asked > 0, "%s: %s after filter-elements-by-id is sent (row 5b-2464)" % (door, capability))
            said, asked = call(door, capability, "list-worksets")
            check(DOORS.stated(said) == "REFUSED" and not asked,
                  "%s: %s after a tool that left no elements is REFUSED and nothing is sent"
                  % (door, capability))
            said, asked = call(door, capability, "LIST_WORKSETS")
            check(DOORS.stated(said) == "REFUSED" and not asked,
                  "%s: and when the step is named by its capability" % door)
            said, asked = call(door, capability)
            check(asked > 0, "%s: with no earlier tool named it is sent, for the selection" % door)

        said, asked = call("revit_read", "AUDIT_MEP_OPENINGS", "filter-elements-by-id")
        check(asked > 0, "revit_read: AUDIT_MEP_OPENINGS after filter-elements-by-id is sent")
        said, asked = call("revit_read", "AUDIT_MEP_OPENINGS", "list-worksets")
        check(DOORS.stated(said) == "REFUSED" and not asked,
              "revit_read: after a tool that leaves no elements it is REFUSED, not sent")
        said, asked = call("revit_read", "AUDIT_MEP_OPENINGS", "list-worksets",
                           after=(("filter-elements-by-id", False), ("list-worksets", True)))
        check(asked > 0, "revit_read: unless a step before that one left them")

        said, asked = call("revit_change", "SHOW_ANALYSIS_HEATMAP", "read-element-parameters",
                           "view=Level 1\nparameterName=Length")
        check(DOORS.stated(said) == "REFUSED" and not asked and "text for each element" in said,
              "revit_change: the heat map after READ_ELEMENT_PARAMETERS is REFUSED, not sent")
        said, asked = call("revit_show", "SET_SELECTION", "list-worksets")
        check(DOORS.stated(said) == "REFUSED" and not asked,
              "revit_show: SET_SELECTION after a tool that left no elements is REFUSED, not sent")
        said, asked = call("revit_show", "SET_SELECTION", "filter-elements-by-id")
        check(asked > 0, "revit_show: after a find it is sent")

        # WHAT THE DOOR ITSELF REMEMBERS.
        said, _ = call("revit_read", "LIST_WORKSETS")
        said, asked = call("revit_read", "CHECK_SLEEVE_SIZE", "list-worksets", keep=True)
        check(DOORS.stated(said) == "REFUSED" and not asked and hasattr(module, "_CHAIN") and
              module._CHAIN.steps("list-worksets") == ["list-worksets"],
              "a run through the door is remembered, and one that was refused is not")
        guard.stop()
        check(not guard.touched(), "no Revit on this PC was reached")
    finally:
        if stage is not None:
            stage.close()
        guard.stop()
        bridge.DISCOVERY_DIR, bridge.RUNS_DIR = real
        for key, value in had.items():
            if value is None:
                os.environ.pop(key, None)
            else:
                os.environ[key] = value
        shutil.rmtree(home, ignore_errors=True)
    return True


def main():
    print("What an earlier tool leaves, and what this one takes (row 5b-2464)")
    print("=" * 66)
    if FIT is None:
        check(False, "mcp/server/heron_chain_fit.py is there")
    else:
        the_rule()
        what_was_typed()
        the_chain()
        the_library()
    asked = the_doors()
    print()
    if FAILURES:
        print("FAILED  %d check(s):" % len(FAILURES))
        for failure in FAILURES:
            print("  - %s" % failure[:200])
        return 1
    if not asked:
        print("PASSED what needs no SDK. The doors were NOT RUN: exiting %d." % SKIPPED)
        return SKIPPED
    print("PASSED")
    return 0


if __name__ == "__main__":
    sys.exit(main())
