#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   18
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The change gate: scope against intent, and evidence before and after.

WHY THE NEGATIVE CASES ARE MOST OF THIS FILE
---------------------------------------------
A scope checker that never says no is worse than no scope checker, because it
is believed. So the checks below are mostly about what the gate REFUSES:

  - an unrelated file is SPLIT, not a warning
  - an intent naming a folder that is not a part of this repository is
    BLOCKED, not best-effort
  - a change with no evidence is not a PASS
  - a suite that COULD NOT RUN does not count as one that passed
  - a GATE that could not run does not count as one that ran, which is the
    same rule one level up and was NOT true until 2026-09-21
  - two unknowns are not a match

    python tests/test_change_gate.py
"""

import importlib.util
import io
import json
import os
import shutil
import subprocess
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

# A REDIRECTED RUN ON WINDOWS PRINTS IN cp1252 and dies on the first character
# it has no slot for - the heron-ship skill's trap, which this suite's own
# reading-side check walked into on 2026-10-09 by printing what a child said.
# UTF-8 is what stops the crash; errors="replace" is for a lone surrogate.
for _stream in (sys.stdout, sys.stderr):
    try:
        _stream.reconfigure(encoding="utf-8", errors="replace")
    except (AttributeError, ValueError):
        pass  # already unicode-safe, or redirected to something that cannot

FAILURES = []


def check(condition, what):
    print("  %s  %s" % ("ok  " if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def load(name, filename):
    """A tool with a hyphen in its name cannot be imported by name."""
    path = os.path.join(ROOT, "tools", filename)
    spec = importlib.util.spec_from_file_location(name, path)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


CHANGE = load("heron_check_change", "check-change.py")

# THE VERDICT MUST NOT DEPEND ON WHAT IS SITTING IN THE WORKING TREE.
#
# The comment under 'A gate recorded as NOT RUN' already learned half of this:
# the gates a change owes are read from the tool rather than typed, because a
# diff touching revit/ raises a signal and the suite went red beside a branch
# that had nothing to do with it. THE SCOPE HALF WAS STILL LIVE.
# check-change.py reads the working tree, so ONE untracked file in no declared
# part - a scratch folder, an editor artefact, `.agents/` on the owner's PC -
# turns every verdict below into SPLIT before the evidence is ever weighed,
# and the checks fail for a reason that has nothing to do with the gate.
#
# Measured 2026-09-22: with `.agents/` present, four failures. With that one
# folder moved aside and nothing else touched, the suite passed. CI clones
# into a clean tree, so it is green there forever and this only ever appears
# on a machine somebody actually works in.
#
# `HEAD..HEAD` is an EMPTY range: no file is in scope, so nothing can be out
# of it, and the evidence record - which is what these checks are ABOUT - is
# the only thing left to decide the verdict. The two calls that check argument
# handling exit 2 before any diff is read, so they neither need this nor have
# it.
ISOLATED = ["--range", "HEAD..HEAD"]
EVIDENCE = load("heron_change_evidence", "change-evidence.py")


def classify(path, areas):
    struct = CHANGE.layering()
    known = set(struct.PARTS) | set(struct.SUPPORT)
    allowed = set()
    for name in areas:
        allowed |= set(struct.ALLOWED.get(name, set()))
    allowed -= set(areas)
    return CHANGE.classify(path, set(areas), allowed, known)


CARD = u"""heron-agent: HERON-REVIT-XXX-001
heron-step: 14
heron-status: PROVEN
heron-since: 0.1.0
heron-layer: brain

id: FRG-X-001
# THE IDENTITY NAMES PLANS (a routing note).
semantic-identity: "count the x in this view"
kind: query
domain: revit.x
capability: REPORT_X
version: 1
source: OFFICIAL
risk: READ

purpose: >
  Counts the x in the view it is handed.

contract:
  needs:
    - name: elements
      type: IList<Element>
  provides:
    - name: count
      role: result
      type: int

proof:
  date: '2026-09-13'
  fingerprint: 0123456789abcdef

revit: ["2024", "2025"]
runtime: [net48, net8.0-windows]
tests: tests/

# ROUTING
#   "how many x"   -> here
utterances:
  - how many x
"""


def routing_cards():
    """Row 5b-862: a card whose routing text alone changed owed a Revit run.

    Every changed path under brain/fragments/ raised fragment-behaviour, which
    owes REAL-REVIT-PROOF, so an edit to a PROVEN card's identity (5b-510) or
    utterances (5b-485) - text the lookup reads and Revit never does - stayed
    NEEDS REAL REVIT PROOF for ever, a run nobody could make mean anything."""
    import difflib

    def diff_of(before, after, path="brain/fragments/x/fragment.yaml"):
        """A diff carrying the whole file as context, the shape the tool asks
        git for."""
        lines = ["diff --git a/%s b/%s" % (path, path)]
        lines += list(difflib.unified_diff(before.splitlines(), after.splitlines(),
                                           "a/" + path, "b/" + path,
                                           n=100000, lineterm=""))
        return "\n".join(lines) + "\n"

    print()
    print("A card whose routing text alone changed owes routing, not a Revit run")
    judge = getattr(CHANGE, "routing_only", None)
    check(judge is not None, "check-change can tell a routing edit from a behaviour edit")
    if judge is None:
        judge = lambda diff: False                     # so the checks below still RUN

    routing = (
        ("an utterance added", CARD + "  - count the x here\n"),
        ("the semantic-identity reworded",
         CARD.replace("count the x in this view", "count the x in this plan or section")),
        ("the purpose reworded", CARD.replace("Counts the x in", "Counts every x in")),
        # On the owner's word, 2026-10-17: the words route indexes the domain
        # and a lookup can filter by it; Revit never reads it.
        ("the domain changed", CARD.replace("domain: revit.x", "domain: revit.views")),
        ("a comment reworded", CARD.replace("NAMES PLANS", "NAMES PLANS AND SECTIONS")),
        ("a routing row added to the comments",
         CARD.replace("#   \"how many x\"   -> here",
                      "#   \"how many x\"   -> here\n#   \"rename x\"     -> RENAME_X")),
        ("a comment added inside the contract",
         CARD.replace("      role: result", "      # the number found\n      role: result")),
    )
    for what, after in routing:
        check(judge(diff_of(CARD, after)), "%s is routing text only" % what)

    behaviour = (
        ("risk", CARD.replace("risk: READ", "risk: MODIFY")),
        ("a provide's type", CARD.replace("      type: int", "      type: string")),
        ("a need added", CARD.replace("  provides:",
                                      "    - name: view\n      type: View\n  provides:")),
        ("heron-status", CARD.replace("heron-status: PROVEN", "heron-status: DRAFT")),
        ("the proof", CARD.replace("0123456789abcdef", "fedcba9876543210")),
        ("the revit list", CARD.replace('["2024", "2025"]', '["2024", "2025", "2026"]')),
        ("the runtime list", CARD.replace("[net48, net8.0-windows]", "[net48]")),
        ("the capability", CARD.replace("REPORT_X", "REPORT_XS")),
        ("an utterance AND risk", CARD.replace("risk: READ", "risk: MODIFY")
         + "  - count the x here\n"),
    )
    for what, after in behaviour:
        check(not judge(diff_of(CARD, after)),
              "%s changed is NOT routing text - it keeps fragment-behaviour" % what)
    check(not judge(diff_of(CARD, CARD + "utterances: [\n")),
          "a card that no longer parses is not routing text either - it fails closed")
    check(not judge(""), "and nor is an empty diff, which says nothing either way")

    print()
    print("...decided per card, against a real git diff")
    real_root, real_layering = CHANGE.ROOT, CHANGE.layering
    struct = CHANGE.layering()
    folder = tempfile.mkdtemp(prefix="heron-routing-")

    def git(*args):
        return subprocess.run(["git", "-C", folder, "-c", "user.name=t",
                               "-c", "user.email=t@t", "-c", "core.autocrlf=false"]
                              + list(args), capture_output=True, text=True)

    def put(rel, text):
        path = os.path.join(folder, rel)
        if not os.path.isdir(os.path.dirname(path)):
            os.makedirs(os.path.dirname(path))
        io.open(path, "w", encoding="utf-8", newline="\n").write(text)

    def raised(rev_range=None):
        files = CHANGE.changed_files(None, False, rev_range) or []
        found = CHANGE.signals(files, None, False, rev_range)
        return (sorted((found.get("fragment-routing") or {}).get("paths") or []),
                sorted((found.get("fragment-behaviour") or {}).get("paths") or []))

    def reset():
        git("checkout", "--", ".")
        git("clean", "-fdq")

    x_card = "brain/fragments/count-x/fragment.yaml"
    x_impl = "brain/fragments/count-x/impl/CountX.cs"
    x_case = "brain/fragments/count-x/tests/cases.yaml"
    y_impl = "brain/fragments/count-y/impl/CountY.cs"
    try:
        git("init", "-q")
        put(x_card, CARD)
        put(x_impl, u"// counts x\n")
        put(x_case, u"positive: {}\n")
        put("brain/fragments/count-y/fragment.yaml",
            CARD.replace("FRG-X-001", "FRG-Y-001").replace("REPORT_X", "REPORT_Y"))
        put(y_impl, u"// counts y\n")
        git("add", ".")
        git("commit", "-qm", "base")
        CHANGE.ROOT = folder

        put(x_card, CARD + "  - count the x here\n")
        routed, behaved = raised()
        check(routed == [x_card] and not behaved,
              "an utterance added raises fragment-routing and not fragment-behaviour "
              "(routing %s, behaviour %s)" % (routed, behaved))
        owed = CHANGE.obliged("low", CHANGE.signals(
            CHANGE.changed_files() or [], None, False, None))
        check("REAL-REVIT-PROOF" not in owed and "check-routing" in owed,
              "so the change owes check-routing and no Revit run (%s)" % ", ".join(owed))

        put(x_impl, u"// counts x, and now y\n")
        routed, behaved = raised()
        check(not routed and behaved == [x_card, x_impl],
              "the same card with its impl/ changed is fragment-behaviour, card and all "
              "(routing %s, behaviour %s)" % (routed, behaved))
        reset()

        put(x_card, CARD + "  - count the x here\n")
        put(x_case, u"positive: {view: Level 1}\n")
        routed, behaved = raised()
        check(not routed and x_case in behaved and x_card in behaved,
              "and so is the card with its tests/ changed")
        reset()

        put(x_card, CARD.replace("risk: READ", "risk: MODIFY"))
        routed, behaved = raised()
        check(not routed and behaved == [x_card],
              "a card whose risk changed is fragment-behaviour")
        reset()

        put("brain/fragments/count-z/fragment.yaml", CARD.replace("FRG-X-001", "FRG-Z-001"))
        routed, behaved = raised()
        check(not routed and behaved == ["brain/fragments/count-z/fragment.yaml"],
              "a NEW card is fragment-behaviour - there is no before to compare with")
        reset()

        put(x_card, CARD.replace("Counts the x in", "Counts every x in"))
        put(y_impl, u"// counts y twice\n")
        routed, behaved = raised()
        check(routed == [x_card] and behaved == [y_impl],
              "two cards are judged apart: one routing, one behaviour "
              "(routing %s, behaviour %s)" % (routed, behaved))
        reset()

        put(x_card, CARD.replace("count the x in this view", "count the x in this plan"))
        git("commit", "-qam", "identity")
        routed, behaved = raised("HEAD~1..HEAD")
        check(routed == [x_card] and not behaved,
              "and a committed range is read the same way as the working tree")

        # The whole verdict, through main(): a routing-only change with every
        # gate it owes run is a PASS, not NEEDS REAL REVIT PROOF.
        CHANGE.layering = lambda: struct
        record = os.path.join(folder, "record.json")     # untracked; --range never lists it
        possible = set(CHANGE.ALWAYS)
        for owed in list(CHANGE.BY_RISK.values()) + list(CHANGE.BY_SIGNAL.values()):
            possible |= set(owed)
        possible.discard("REAL-REVIT-PROOF")
        io.open(record, "w", encoding="utf-8").write(json.dumps({
            "commit": "0" * 12, "tests": {}, "counts": {},
            "gates": dict((name, {"result": "PASS", "exit": 0, "source": "derived",
                                  "detail": ""}) for name in possible)}))

        def verdict(rev_range):
            caught, held = io.StringIO(), sys.stdout
            try:
                sys.stdout = caught
                code = CHANGE.main(["--intent", "x", "--area", "brain", "--risk", "low",
                                    "--range", rev_range, "--evidence", record, "--json"])
            finally:
                sys.stdout = held
            try:
                return code, json.loads(caught.getvalue()).get("status")
            except ValueError:
                return code, caught.getvalue()[:200]

        said = verdict("HEAD~1..HEAD")
        check(said == (0, "PASS"),
              "a routing-only change with its gates run is PASS, exit 0 (%s)" % (said,))
        put(x_card, CARD.replace("count the x in this view", "count the x in this plan")
            .replace("risk: READ", "risk: MODIFY"))
        git("commit", "-qam", "risk")
        said = verdict("HEAD~1..HEAD")
        check(said == (3, "NEEDS REAL REVIT PROOF"),
              "and a risk change with the same gates run still needs a Revit, exit 3 (%s)"
              % (said,))
    finally:
        CHANGE.ROOT, CHANGE.layering = real_root, real_layering
        shutil.rmtree(folder, ignore_errors=True)


def main():
    print("Scope: a file is judged by the part that owns it, not by its words")
    check(classify("brain/heron_retrieve.py", ["brain"]) == CHANGE.REQUIRED,
          "a file in a declared part is required")
    check(classify("brain/heron_retrieve.py", ["mcp"]) == CHANGE.SUPPORTING,
          "brain is SUPPORTING work for an mcp change - mcp may depend on brain")
    check(classify("revit/Heron.Bridge/BridgeServer.cs", ["mcp"]) == CHANGE.UNRELATED,
          "revit is UNRELATED to an mcp change - mcp may NOT depend on revit")
    check(classify("platform/Heron.Core/HeronPaths.cs", ["brain"]) == CHANGE.SUPPORTING,
          "everything may depend on platform, so platform is supporting")
    check(classify("brain/heron_retrieve.py", ["platform"]) == CHANGE.UNRELATED,
          "and platform may depend on nothing, so the reverse is unrelated")

    print()
    print("Scope: the three classes that are counted rather than questioned")
    check(classify("tests/test_retrieve.py", ["brain"]) == CHANGE.TESTS,
          "a test is a test whatever part the change declared")
    check(classify("docs/05-heron-brain.md", ["brain"]) == CHANGE.DOCS,
          "so is documentation")
    check(classify("brain/README.md", ["brain"]) == CHANGE.DOCS,
          "including a README inside the declared part")
    check(classify("Directory.Build.props", ["revit"]) == CHANGE.BUILD,
          "build and config are separated even inside a declared part")
    check(classify(".github/workflows/gates.yml", ["tools"]) == CHANGE.BUILD,
          "CI counts as build/config")
    check(classify("revit/Heron.Revit.Addin/Heron.Revit.Addin.csproj", ["revit"])
          == CHANGE.BUILD,
          "a project file is build/config BEFORE it is a file in a declared part - "
          "a change to how Heron is built must never hide inside one")

    print()
    print("Scope: a folder no rule recognises always raises")
    check(classify("experiments/scratch.py", ["brain", "tools"]) == CHANGE.UNRELATED,
          "an unknown top-level folder is unrelated even when several parts "
          "were declared")

    print()
    print("Obligations: risk sets the floor, signals add to it")
    low = CHANGE.obliged("low", {})
    check("check-structure" in low and "tests" in low,
          "even a low-risk change owes the three gates and the suites")
    check("human-review" not in low, "and does not owe a human")
    high = CHANGE.obliged("high", {})
    check("human-review" in high, "a high-risk change owes a human review")
    trust = CHANGE.obliged("low", {"trust": {}})
    check("human-review" in trust,
          "touching a permission file owes a human whatever the declared risk - "
          "the diff outranks the label")
    frag = CHANGE.obliged("low", {"fragment-behaviour": {}})
    check("REAL-REVIT-PROOF" in frag,
          "changing a fragment owes a run against a model (D-30), not a compile")
    check("fragment-routing" in CHANGE.BY_SIGNAL,
          "a card whose routing text alone changed has a signal of its own")
    words = CHANGE.obliged("low", {"fragment-routing": {}})
    check("check-routing" in words and "check-intrusion" in words,
          "and it owes the routing gate and the intrusion measurement")
    check("REAL-REVIT-PROOF" not in words,
          "but not a run against a model - nothing that runs in Revit moved")
    pkg = CHANGE.obliged("medium", {"packaging": {}})
    check("check-package" in pkg, "touching delivery owes the packaging gate")

    print()
    print("Intent: three fields, and an unusable one stops the run")
    with tempfile.NamedTemporaryFile("w", suffix=".md", delete=False) as handle:
        handle.write("# a note\n\nintent: stop the duct filter losing its words\n"
                     "area: brain\nrisk: low\n\nmore prose\n")
        note = handle.name
    try:
        fields, err = CHANGE.read_intent_file(note)
        check(err is None and fields.get("area") == "brain",
              "the three fields are read out of an ordinary work note")
        check(fields.get("intent").startswith("stop the duct"),
              "and the intent survives being surrounded by prose")
    finally:
        os.unlink(note)

    out = subprocess.run([sys.executable, os.path.join(ROOT, "tools", "check-change.py"),
                          "--intent", "x", "--area", "nonsense", "--risk", "low"],
                         capture_output=True, text=True, cwd=ROOT)
    check(out.returncode == 2, "an area that is not a part of this repository is "
                               "BLOCKED (exit 2), not judged anyway")
    check("nonsense" in out.stdout, "and the message names it")

    out = subprocess.run([sys.executable, os.path.join(ROOT, "tools", "check-change.py"),
                          "--area", "brain", "--risk", "low"],
                         capture_output=True, text=True, cwd=ROOT)
    check(out.returncode == 2, "so is a change with no intent at all")

    print()
    print("A clean tree with committed work is judged against main, and says so (5b-2097)")
    # ROW 5b-2097. With no --base the tool looked at uncommitted files only, so
    # on a committed branch it said "No files changed. Nothing to judge." and an
    # --evidence run could end PASS having compared no file.
    struct = CHANGE.layering()
    scratch = tempfile.mkdtemp(prefix="heron-base-")
    real_root, real_layering = CHANGE.ROOT, CHANGE.layering

    def sgit(*args):
        return subprocess.run(["git", "-C", scratch, "-c", "user.name=t",
                               "-c", "user.email=t@t", "-c", "core.autocrlf=false"]
                              + list(args), capture_output=True, text=True)

    def judged(*extra):
        said, real_out = io.StringIO(), sys.stdout
        sys.stdout = said
        try:
            code = CHANGE.main(["--intent", "x", "--area", "tools", "--risk", "low",
                                "--json"] + list(extra))
        finally:
            sys.stdout = real_out
        return code, json.loads(said.getvalue())

    try:
        sgit("init", "-q", "-b", "main")
        os.makedirs(os.path.join(scratch, "tools"))
        io.open(os.path.join(scratch, "tools", "a.py"), "w", encoding="utf-8").write(u"x = 1\n")
        sgit("add", ".")
        sgit("commit", "-qm", "base")
        sgit("checkout", "-q", "-b", "work")
        io.open(os.path.join(scratch, "tools", "a.py"), "w", encoding="utf-8").write(u"x = 2\n")
        sgit("add", ".")
        sgit("commit", "-qm", "work")
        CHANGE.ROOT = scratch
        CHANGE.layering = lambda: struct

        code, result = judged()
        check([r["path"] for r in result["files"]] == ["tools/a.py"],
              "a clean tree on a committed branch, no --base: the committed file is judged "
              "(%s)" % [r["path"] for r in result["files"]])
        check("main" in result.get("scope_note", ""),
              "and the note says it was judged against main (%r)" % result.get("scope_note"))

        sgit("checkout", "-q", "main")
        code, result = judged()
        check(not result["files"] and "--base origin/main" in result.get("scope_note", ""),
              "on main itself nothing differs, and the note says only uncommitted files "
              "were looked at and names --base (%r)" % result.get("scope_note"))

        sgit("checkout", "-q", "work")
        io.open(os.path.join(scratch, "tools", "b.py"), "w", encoding="utf-8").write(u"y = 1\n")
        code, result = judged()
        check([r["path"] for r in result["files"]] == ["tools/b.py"]
              and not result.get("scope_note"),
              "an uncommitted file is still what an empty call judges, with no note")
    finally:
        CHANGE.ROOT, CHANGE.layering = real_root, real_layering
        shutil.rmtree(scratch, ignore_errors=True)

    print()
    print("Evidence: what moved, decided on sets rather than totals")
    before = {"gates": {"check-docs": {"result": "PASS"},
                        "tests": {"result": "PASS"}},
              "tests": {"test_a.py": 0, "test_b.py": 1, "test_c.py": 3},
              "counts": {"fragments": 360}}
    same = {"gates": {"check-docs": {"result": "PASS"},
                      "tests": {"result": "PASS"}},
            "tests": {"test_a.py": 0, "test_b.py": 1, "test_c.py": 3},
            "counts": {"fragments": 360}}
    check(EVIDENCE.compare(before, same)["ruling"] == "NO CHANGE MEASURED",
          "nothing moved reads as NO CHANGE MEASURED - never as 'fine'")

    worse = json.loads(json.dumps(same))
    worse["tests"]["test_a.py"] = 1
    result = EVIDENCE.compare(before, worse)
    check(result["ruling"] == "REVERT", "a suite that passed and now fails is REVERT")
    check(any("test_a.py" in line for line in result["regressions"]),
          "and the record names which one")

    better = json.loads(json.dumps(same))
    better["tests"]["test_b.py"] = 0
    check(EVIDENCE.compare(before, better)["ruling"] == "KEEP",
          "a suite that failed and now passes, with nothing broken, is KEEP")

    mixed = json.loads(json.dumps(same))
    mixed["tests"]["test_b.py"] = 0
    mixed["tests"]["test_a.py"] = 1
    check(EVIDENCE.compare(before, mixed)["ruling"] == "REVERT",
          "one fix and one break is REVERT - a fix does not pay for a regression")

    print()
    print("Evidence: could-not-run is neither a pass nor a failure")
    arrived = json.loads(json.dumps(same))
    arrived["tests"]["test_c.py"] = 0
    result = EVIDENCE.compare(before, arrived)
    check(result["ruling"] == "NO CHANGE MEASURED",
          "a suite going from could-not-run to pass is not an improvement in "
          "the code - somebody installed something")
    check(any("test_c.py" in line for line in result["incomparable"]),
          "and it is reported as not comparable rather than dropped")

    vanished = json.loads(json.dumps(same))
    del vanished["tests"]["test_a.py"]
    result = EVIDENCE.compare(before, vanished)
    check(any("test_a.py" in line for line in result["incomparable"]),
          "a suite that ran before and not after is not comparable either")
    check(not result["regressions"],
          "and is not counted as a regression, because nobody measured it")

    gate = EVIDENCE.tests_gate({"a.py": 0, "b.py": 3}, "")
    check(gate["result"] == "PASS" and "could not run" in gate["detail"],
          "a suite that could not run does not fail the gate, and is named anyway")
    gate = EVIDENCE.tests_gate({"a.py": 1}, "")
    check(gate["result"] == "FAIL", "a real failure does fail it")
    gate = EVIDENCE.tests_gate({}, "not run")
    check(gate["result"] == "NOT RUN", "and no suites at all is NOT RUN, not PASS")

    # AND THE PRINTED SUMMARY HAS TO SAY THE SAME THING AS THE GATE. It did
    # not: `bad` was every non-zero code, so one record printed
    #
    #     tests   PASS   2 ran, 1 could not run (test_mcp_serves.py)
    #     2 ran, 1 did not pass
    #
    # three lines apart - the gate right, the headline merging NOT RUN into
    # failed. A record exists to be believed, and a reader who reads the
    # second line has been told the opposite of the first. Row 5b-60.
    caught, held = io.StringIO(), sys.stdout
    try:
        sys.stdout = caught
        EVIDENCE.show({"tests": {"a.py": 0, "b.py": 1, "c.py": 3},
                       "gates": {}, "counts": {}})
    finally:
        sys.stdout = held
    said = caught.getvalue()
    check("3 ran, 1 did not pass, 1 could not run" in said,
          "the printed summary counts failed and could-not-run separately")
    check("b.py" in said and "c.py" in said,
          "and names both, so neither is a number the reader has to trust")
    check("could not run" in said.split("c.py", 1)[-1][:40],
          "with c.py marked as could not run rather than as a failure")

    print()
    print("Evidence: a claim and a measurement are different kinds of fact")
    stated = EVIDENCE.stated_gates(["check-compile=PASS:ran on the PC"])
    check(stated["check-compile"]["source"] == "stated",
          "a gate run elsewhere is marked stated, never derived")
    check(EVIDENCE.stated_gates(["check-compile=PROBABLY"]) == {},
          "and a result that is not PASS, FAIL or NOT_RUN is refused")
    # Row 5b-483 noticed it: the refusal asked for NOT_RUN and the check
    # compared against the constant, which is "NOT RUN" - so the spelling the
    # message asked for was the one spelling it refused.
    for spelled in ("NOT_RUN", "not_run", "NOT RUN"):
        stated = EVIDENCE.stated_gates(["check-compile=%s:no SDK here" % spelled])
        check((stated.get("check-compile") or {}).get("result") == EVIDENCE.NOT_RUN,
              "--stated check-compile=%s is recorded as NOT RUN" % spelled)
    check((stated.get("check-compile") or {}).get("detail") == "no SDK here",
          "and keeps its note")

    print()
    print("A gate that was already failing is not this change")
    result = EVIDENCE.compare(before, worse)
    check(result["regressed"]["suites"] == ["test_a.py"],
          "the regression is reported as a NAME as well as a sentence, so a "
          "reader downstream need not parse English")
    check("test_b.py" not in result["regressed"]["suites"],
          "and a suite failing on both sides is not in it")

    both_red = {"gates": {"tests": {"result": "FAIL"}},
                "tests": {"test_a.py": 1}, "counts": {},
                "compared_to": {"label": "before"},
                "regressed": {"gates": [], "suites": []},
                "regressions": []}
    import tempfile as _tf
    handle = _tf.NamedTemporaryFile("w", suffix=".json", delete=False)
    json.dump(both_red, handle)
    handle.close()
    try:
        out = subprocess.run([sys.executable, os.path.join(ROOT, "tools", "check-change.py"),
                              "--intent", "anything", "--area",
                              ",".join(sorted(CHANGE.layering().PARTS) +
                                       sorted(CHANGE.layering().SUPPORT)),
                              "--risk", "low", "--evidence", handle.name] + ISOLATED,
                             capture_output=True, text=True, cwd=ROOT)
        check("Failing before too:     tests" in out.stdout,
              "a gate failing on BOTH sides is named as pre-existing")
        check("a gate this change owes was run and failed" not in out.stdout,
              "and is not given as a reason to revise - otherwise every verdict "
              "on a machine without the MCP SDK would be REVISE for ever")

        no_baseline = dict(both_red)
        no_baseline.pop("compared_to")
        io.open(handle.name, "w", encoding="utf-8").write(json.dumps(no_baseline))
        out = subprocess.run([sys.executable, os.path.join(ROOT, "tools", "check-change.py"),
                              "--intent", "anything", "--area",
                              ",".join(sorted(CHANGE.layering().PARTS) +
                                       sorted(CHANGE.layering().SUPPORT)),
                              "--risk", "low", "--evidence", handle.name] + ISOLATED,
                             capture_output=True, text=True, cwd=ROOT)
        check("was run and failed" in out.stdout,
              "with NO before-measurement the same record blocks - nothing can "
              "tell a pre-existing failure from a new one, so it says the "
              "cautious thing")
    finally:
        os.unlink(handle.name)

    print()
    print("A gate recorded as NOT RUN has not been run")
    # change-evidence keeps three states apart - PASS, FAIL and NOT RUN - and
    # check-change asked only whether the gate's NAME was in the record. So a
    # capture whose --tests matched no suite recorded `tests: NOT RUN` and the
    # verdict was PASS, "every gate it owes was run". Found by watching it
    # happen on this branch's own evidence. FRAGMENT-ISSUES section 5b.
    folder = tempfile.mkdtemp(prefix="heron-gate-")
    record = os.path.join(folder, "record")

    # EVERY GATE THE TOOL COULD EVER OWE, read from the tool rather than
    # typed. The first version of this listed the five a medium-risk change
    # owes, and then passed or failed depending on WHAT WAS IN THE WORKING
    # TREE: a diff touching revit/ raises the revit-version signal, which
    # owes check-compile and check-api-surface, and those were not in the
    # record - so the suite went red on the next branch to edit an add-in
    # file, for a reason that has nothing to do with what it is testing.
    # Caught by that happening. A test whose verdict depends on the diff it
    # happens to be run beside is not testing the thing it names.
    possible = set(CHANGE.ALWAYS)
    for owed in CHANGE.BY_RISK.values():
        possible |= set(owed)
    for owed in CHANGE.BY_SIGNAL.values():
        possible |= set(owed)
    every = dict((name, "PASS") for name in sorted(possible))

    def verdict(gates):
        io.open(record, "w", encoding="utf-8").write(json.dumps({
            "commit": "0" * 12, "gates": dict(
                (name, {"result": state, "exit": 0 if state == "PASS" else None,
                        "source": "derived", "detail": ""})
                for name, state in gates.items()),
            "tests": {}, "counts": {},
        }))
        out = subprocess.run(
            [sys.executable, os.path.join(ROOT, "tools", "check-change.py"),
             "--intent", "anything", "--area",
             ",".join(sorted(CHANGE.layering().PARTS) +
                      sorted(CHANGE.layering().SUPPORT)),
             "--risk", "medium", "--evidence", record] + ISOLATED,
            capture_output=True, text=True, cwd=ROOT)
        return out.stdout

    said = verdict(every)
    check("Owed and not run" not in said,
          "with every owed gate PASS, nothing is reported as owed and not run")

    said = verdict(dict(every, tests="NOT RUN"))
    check("REVISE" in said and "tests" in said,
          "and with the tests gate NOT RUN the verdict is REVISE, naming it")
    check("Owed and not run:       tests" in said,
          "said in as many words, rather than left to be worked out")
    check("Gates actually run:" not in said.split("In the record, NOT RUN")[0]
          or "tests" not in said.split("Gates actually run:")[1].split("\n")[0],
          "and it is NOT listed under 'Gates actually run', which is the half "
          "a reader sees")

    said = verdict(dict(every, tests="FAIL"))
    check("REVISE" in said,
          "a gate that RAN and failed is still REVISE - this fix must not "
          "have quietly turned a failure into a missing gate")
    shutil.rmtree(folder, ignore_errors=True)

    print()
    print("The gate refuses to call an unevidenced change a pass")
    out = subprocess.run([sys.executable, os.path.join(ROOT, "tools", "check-change.py"),
                          "--intent", "anything", "--area",
                          ",".join(sorted(CHANGE.layering().PARTS) +
                                   sorted(CHANGE.layering().SUPPORT)),
                          "--risk", "low"] + ISOLATED,
                         capture_output=True, text=True, cwd=ROOT)
    check(out.returncode == 1 and "no evidence record" in out.stdout,
          "with every part declared, so nothing can be out of scope, the verdict "
          "is still REVISE - a change with no evidence is not a pass")

    print()
    print("An entry added under a fragment's contract is a contract change")
    # Row 5b-198: CONTRACT_LINE matched only a diff line that STARTS with one
    # of six keys, so a provide added under `contract:` of an existing
    # fragment - a result every caller can now see - raised no signal.
    def full_diff(changed):
        lines = ["diff --git a/brain/fragments/x/fragment.yaml b/brain/fragments/x/fragment.yaml",
                 "--- a/brain/fragments/x/fragment.yaml", "+++ b/brain/fragments/x/fragment.yaml",
                 "@@ -1,12 +1,13 @@", " id: FRG-X-001", " capability: REPORT_X", " purpose: >",
                 "   what it does"]
        lines += changed.get("purpose", ["   and more"])
        lines += [" contract:", "   needs:", "     - name: elements", "   provides:",
                  "     - name: count"]
        lines += changed.get("provides", [])
        lines += [" revit: [\"2024\"]", " utterances:", "   - how many x"]
        return "\n".join(lines) + "\n"
    added = full_diff({"provides": ["+    - name: connectorSummary", "+      role: result"]})
    check(CHANGE.CONTRACT_LINE.search(added) is None,
          "the old pattern does not see it - which is the defect")
    judge = getattr(CHANGE, "contract_changed", None)
    check(judge is not None, "check-change can read where a changed line sits")
    if judge is not None:
        check(judge(added), "a provide added under contract: is a contract change")
        check(not judge(full_diff({"purpose": ["-   and more", "+   and more words"]})),
              "a reworded purpose is not")
        check(judge(full_diff({"purpose": ["-capability: REPORT_X", "+capability: REPORT_Y"]})),
              "and a changed top-level capability: still is")

    routing_cards()

    print()
    print("What a child prints is read as UTF-8, whatever the machine's code page")
    # Row 5b-196: on the owner's PC a reader thread died decoding a child's
    # UTF-8 in cp1252, and run() kept an empty note. Linux CI decodes UTF-8
    # either way, so this stands in for subprocess.run and decodes the way
    # Windows does when the caller names no encoding.
    # chr(0x2550) is a box-drawing line; its UTF-8 holds 0x90, a byte cp1252
    # has no character for - the kind that killed the reader thread.
    printed = (chr(0x2550) * 3 + u" checked " + chr(0x2192) + u" " + chr(0x2705) + u" done" + chr(10)).encode("utf-8")
    calls = []

    def windows_run(cmd, **kwargs):
        calls.append(kwargs)
        out = printed
        if kwargs.get("text") or kwargs.get("encoding"):
            out = printed.decode(kwargs.get("encoding") or "cp1252", kwargs.get("errors") or "strict")
        return subprocess.CompletedProcess(cmd, 0, out, out)

    real_run = EVIDENCE.subprocess.run
    EVIDENCE.subprocess.run = windows_run
    try:
        try:
            note = EVIDENCE.run(["a-gate"])[1]
        except UnicodeDecodeError as error:
            note = "raised %s" % error
        check(note == printed.decode("utf-8").strip(),
              "run() keeps a gate's last line intact (%r)" % note)
        try:
            said = EVIDENCE.git(["status"])
        except UnicodeDecodeError as error:
            said = "raised %s" % error
        check(said == printed.decode("utf-8").strip(), "git() reads it intact (%r)" % said)
        del calls[:]
        try:
            EVIDENCE.suite_results("test_change_gate.py")
            raised = None
        except UnicodeDecodeError as error:
            raised = error
        check(raised is None and calls and all(c.get("encoding") == "utf-8" for c in calls),
              "and the suite loop decodes each suite as UTF-8 too")
    finally:
        EVIDENCE.subprocess.run = real_run

    print()
    print("change-evidence gives check-gaps longer than the other gates (5b-1822)")
    # ROW 5b-1822. Every gate ran under one 1800 s cap and check-gaps runs
    # every suite - about 40 minutes for the suites alone in a cloud container
    # on 2026-11-16 - so `--gaps` always recorded it NOT RUN, timed out.
    caps = {}
    real_runner = EVIDENCE.run

    def capped(cmd, timeout=None):
        caps[os.path.basename(cmd[-1])] = timeout
        return 0, "stand-in"

    EVIDENCE.run = capped
    try:
        EVIDENCE.gate_results(["check-gaps", "check-docs"])
    finally:
        EVIDENCE.run = real_runner
    gaps, docs = caps.get("check-gaps.py"), caps.get("check-docs.py")
    check(isinstance(gaps, (int, float)) and gaps >= 2 * 2400,
          "check-gaps may run well past the 40 minutes its suites took (cap %s s)" % (gaps,))
    check(isinstance(docs, (int, float)) and isinstance(gaps, (int, float)) and docs < gaps,
          "and every other gate keeps the shorter cap (check-docs %s s)" % (docs,))

    print()
    print("change-evidence runs a child with the Python running it, and reads it as UTF-8")
    # ROW 5b-377. Every gate and every suite was spawned as "python3", and on
    # the owner's PC that name is the Microsoft Store's stub: it exists, so no
    # OSError, and it exits 9009 - so a capture listed all 287 suites as
    # FAILED in 22 seconds, and two such records compared would have ruled NO
    # CHANGE MEASURED on nothing. Linux CI has a real python3, so only the
    # spelling can be checked here; the stub needs the PC.
    spelled = [name for name, cmd in sorted(EVIDENCE.RUNNABLE.items())
               if cmd[-1].endswith(".py") and cmd[0] != sys.executable]
    check(not spelled,
          "every gate that is a Python script starts with the interpreter "
          "running the tool, never a name the PATH resolves (%s)"
          % (", ".join(spelled) or "none spelled otherwise"))

    calls = []

    class Done(object):
        returncode, stdout, stderr = 0, "", ""

    def recording(*args, **kwargs):
        calls.append((args, kwargs))
        return Done()

    real = EVIDENCE.subprocess
    EVIDENCE.subprocess = type("Recording", (), {
        "run": staticmethod(recording),
        "TimeoutExpired": real.TimeoutExpired})
    try:
        EVIDENCE.suite_results("test_change_gate.py")
        suite_call = calls[-1] if calls else ((), {})
        EVIDENCE.run(EVIDENCE.RUNNABLE["check-docs"])
        gate_call = calls[-1] if len(calls) > 1 else ((), {})
        EVIDENCE.git(["rev-parse", "HEAD"])
        git_call = calls[-1] if len(calls) > 2 else ((), {})
    finally:
        EVIDENCE.subprocess = real
    first = (suite_call[0][0][0] if suite_call[0] and suite_call[0][0] else None)
    check(first == sys.executable,
          "a suite is spawned with the same interpreter, not \"python3\" "
          "(got %r)" % (first,))
    for what, (_, kwargs) in (("a suite", suite_call), ("a gate", gate_call),
                              ("git", git_call)):
        check(kwargs.get("encoding") == "utf-8",
              "%s's output is read as UTF-8, never the ANSI code page "
              "(encoding=%r)" % (what, kwargs.get("encoding")))

    # THE READING SIDE, RUN FOR REAL. On Windows `text=True` with no encoding
    # decodes in cp1252, which has no character for the byte 0x8F: the reader
    # thread dies, stdout comes back None, and the gate's last line is lost
    # with its exit code kept - measured on the owner's PC the same day. On a
    # UTF-8 machine this passes either way; on Windows it is the check.
    folder = tempfile.mkdtemp(prefix="heron-evidence-")
    try:
        child = os.path.join(folder, "child.py")
        io.open(child, "w", encoding="utf-8").write(
            u"import sys\n"
            u"sys.stdout.buffer.write(u'\\u010f done\\n'.encode('utf-8'))\n")
        code, last = EVIDENCE.run([sys.executable, child])
        check(code == 0 and last == u"ď done",
              "a gate printing a byte cp1252 cannot decode keeps its last line "
              "(got %r, %a)" % (code, last))
    finally:
        shutil.rmtree(folder, ignore_errors=True)

    print()
    if FAILURES:
        print("FAILED")
        for f in FAILURES:
            print("  - %s" % f)
        return 1
    print("PASSED - scope is structural, obligations follow the diff, and")
    print("         'could not run' never reads as 'passed'.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
