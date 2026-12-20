#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A change the server builds from several cards is one request, every step
gated as if sent alone - D-195, row 5b-314.

    python tests/test_change_steps.py

THE OWNER'S ANSWER (issue #934, 2026-12-03)
-------------------------------------------
Accept D-195: Finalize goes to Revit as one change - Space values, then the
diffusers' flows - one Keep or Discard, one Ctrl+Z. Every step is checked as
if sent alone; a chat cannot build such a chain itself.

WHAT THIS HOLDS
---------------
  1. THE SERVER'S GATE (`_gate_steps`), run on the library as it is: the
     Finalize steps pass and travel with their own values and `requires`; a
     DRAFT card as a step is refused as it would be alone (Article 11); a
     value a step does not declare is refused; a step above MODIFY raises
     the operation sent, so the strictest switch decides.
  2. A CHAT CANNOT BUILD ONE: `revit_change` takes no steps argument, reads
     them only when the call is not a chat's, and `_through` clears them
     after every call.
  3. THE ADD-IN'S HALF, read as text (it calls the Revit API): a setup step
     binds from values of its own when it carries them, else from the run's
     as before; a step that names what it `requires` and did not do it is
     rolled back with the whole group BEFORE its transaction commits, and no
     later step runs.

Seen to FAIL on the code as it stood: no `_gate_steps`, no `steps` on
`_through`, and RunSetupSteps bound every step from the run's values.

EXITS 3 when the MCP server will not import here (no MCP SDK) - NOT RUN,
which is not a pass.

WHAT IT CANNOT DO
-----------------
Run in Revit. One undo entry for Finalize, and a stale Space row refusing
the whole request with no diffuser written, is NEEDS-CHECKING Group CC, CC11.
"""

import inspect
import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
for part in (("mcp", "client"), ("mcp", "server"), ("brain",)):
    sys.path.insert(0, os.path.join(ROOT, *part))

try:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
except AttributeError:
    pass

FAILURES = []

FINALIZE_STEPS = [
    ("SET_PARAMETER_VALUES_BY_ID", "rows=1|a|Design%20Cooling%20Load|0|1", "applied"),
    ("CREATE_SCHEDULE", "categoryId=Spaces" + chr(10) + "scheduleName=Heron loads", None),
    ("FILTER_ELEMENTS_BY_CATEGORY", "category=Air Terminals" + chr(10) + "levelId=none", None),
]


def check(condition, what):
    print("  %s  %s" % ("ok  " if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def card_field(folder, field):
    path = os.path.join(ROOT, "brain", "fragments", folder, "fragment.yaml")
    try:
        text = io.open(path, encoding="utf-8").read()
    except (IOError, OSError):
        return None
    found = re.search(r"^%s:\s*(\S+)" % re.escape(field), text, re.M)
    return found.group(1) if found else None


def first_card(status, risk):
    """A capability of that status and risk, from the library as it is now."""
    for folder in sorted(os.listdir(os.path.join(ROOT, "brain", "fragments"))):
        if card_field(folder, "heron-status") == status and card_field(folder, "risk") == risk:
            return card_field(folder, "capability")
    return None


def section_1(server):
    print("1. every step gated as if sent alone")
    gate = getattr(server, "_gate_steps", None)
    check(gate is not None, "the server has a gate for steps")
    if gate is None:
        return
    root = server._repo_root()
    specs, operation, refusal = gate(root, FINALIZE_STEPS, False)
    check(refusal is None and specs and len(specs) == 3,
          "Finalize's steps pass (%s)" % refusal)
    if specs:
        check([s["name"] for s in specs] == ["set-parameter-values-by-id", "create-schedule",
                                             "filter-elements-by-category"],
              "in the order given")
        check(specs[0].get("requires") == "applied" and "requires" not in specs[1],
              "the Space step requires its `applied`; the others require nothing")
        check('"name": "rows"' in specs[0]["values"] and "source" in specs[0]
              and specs[0]["needs"].startswith("["),
              "each carries its own values, source and contract")
    check(operation == "run_fragment_write", "and they go as a change (%s)" % operation)

    draft = first_card("DRAFT", "MODIFY")
    if draft:
        _, _, refused = gate(root, [(draft, "", None)], False)
        kept_as = getattr(server, "_steps_kept_as", lambda steps: None)
        check(refused is None and kept_as([(draft, "", None)]) == "ask",
              "a DRAFT MODIFY card as a step is not refused, and puts the whole "
              "group behind Revit's Keep or Discard box, as it does alone - D-246 (%s)"
              % draft)
        check(kept_as(FINALIZE_STEPS) == ("ask" if any(
                  server.bridge.keep_mode(server.brain.proof_status(
                      server._fragment_for(c)[0])) == "ask"
                  for c, _v, _r in FINALIZE_STEPS) else "true"),
              "and Finalize's steps go behind the box exactly when one of them is "
              "unproven")
    else:
        print("  --    no DRAFT MODIFY card in the library to try")

    _, _, refused = gate(root, [("FILTER_ELEMENTS_BY_CATEGORY",
                                 "category=Air Terminals" + chr(10) + "notAValue=1", None)],
                         False)
    check(refused is not None and "notAValue" in refused,
          "a value the step does not declare is refused, not dropped")

    publish = first_card("PROVEN", "PUBLISH")
    if publish:
        _, raised, _ = gate(root, [("SET_PARAMETER_VALUES_BY_ID", "rows=x", None),
                                   (publish, "", None)], False)
        check(raised == "run_fragment_publish",
              "a PUBLISH step raises the operation sent (%s, %s)" % (publish, raised))
    _, _, unknown = gate(root, [("NO_SUCH_CAPABILITY_HERE", "", None)], False)
    check(unknown is not None, "a step Heron does not have is refused")


def section_2(server):
    print("2. a chat cannot build one")
    params = inspect.signature(getattr(server.revit_change, "__wrapped__",
                                       server.revit_change)).parameters
    check("steps" not in params and "setup" not in params,
          "revit_change takes no steps argument")
    import heron_tools
    source = heron_tools.server_text()
    check(re.search(r"steps\s*=\s*None\s+if\s+_from_chat\(\)\s+else\s+getattr\(_ctx,\s*\"steps\"",
                    source) is not None,
          "and reads them only when the call is not a chat's")
    through = inspect.signature(server._through).parameters
    check("steps" in through, "_through carries them for the server's own jobs")
    tail = source[source.find("def _through("):source.find("return call",
                                                           source.find("def _through("))]
    check(re.search(r"finally:[\s\S]*_ctx\.steps\s*=\s*None", tail) is not None,
          "and clears them after every call")


def section_3():
    print("3. the add-in's half")
    code = io.open(os.path.join(ROOT, "revit", "Heron.Revit.Addin", "RevitFragment.cs"),
                   encoding="utf-8").read()
    at = code.find("private static string RunSetupSteps(")
    body = code[at:code.find("private static List<Dictionary<string, string>> ReadStepNeeds(",
                             at)]
    check(re.search(r"var\s+stepValues\s*=\s*ReadStepValues\(step\)", body) is not None
          and re.search(r"var\s+supplied\s*=\s*stepValues\s*\?\?\s*runSupplied", body)
          is not None, "a step binds from its own values, else the run's as before")
    check(re.search(r"BindNeeds\(stepNeeds,[^;]*client,\s*supplied,", body) is not None,
          "and they are what its needs are bound from")
    not_done = body.find("StepNotDone(step, stepState)")
    commit = body.find("stepTransaction.Commit()")
    check(0 <= not_done < commit,
          "a step's `requires` is asked before its transaction commits")
    tail = body[not_done:commit]
    check("SafeRollBack(stepTransaction)" in tail
          and "RollBackAndCheck(group, target, watch)" in tail
          and '"setup_refused"' in tail,
          "and a step that did not do its work rolls the whole group back, refused")
    rule = code[code.find("private static string StepNotDone("):]
    rule = rule[:rule.find("private static object SafeValue(")]
    check(re.search(r"value\s+is\s+bool\s*&&\s*\(bool\)value", rule) is not None,
          "only a result that is true counts as done")


def section_4():
    print("4. the refusal is classified")
    import heron_failure as fa
    got = fa.analyse({"ok": False, "error": "setup_refused", "message": "x"}, writes=True)
    check(got.outcome == fa.ROLLED_BACK and got.next_step == fa.START_OVER
          and not got.may_retry,
          "a step that did not do its work: rolled back, asked again, never retried "
          "(%s, %s)" % (got.outcome, got.next_step))


def main():
    try:
        import heron_mcp_server as server
    except BaseException as absent:             # noqa: BLE001 - an install, not a defect
        print("NOT RUN - the MCP server will not import here: %s: %s"
              % (type(absent).__name__, absent))
        return 3
    section_1(server)
    print("")
    section_2(server)
    print("")
    section_3()
    print("")
    section_4()
    print("")
    if FAILURES:
        print("%d failure(s):" % len(FAILURES))
        for failure in FAILURES:
            print("  - %s" % failure)
        return 1
    print("A server-built change is one request, every step gated as if sent alone.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
