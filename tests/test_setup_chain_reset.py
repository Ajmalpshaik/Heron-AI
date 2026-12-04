#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   7
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A run binds what its own setup made, and names who left each value - rows 5b-2025 and 5b-2056.

    python tests/test_setup_chain_reset.py

WHAT HAPPENED
-------------
Row 5b-2056, 2026-11-26, Revit 2020: `validate --write --keep-chain --setup
create-text-note ... edit-text-values` in a conversation where
`report-level-elevations` had run earlier. The positive phase bound the four
Levels that read had left under `elements`, and its binding note said they
came "from create-text-note". `arrange()` resets the chain on the first step it
SENDS, a step that changes the model is never sent by it (it travels inside the
fragment's own request), and `--keep-chain` sends no reset with the fragment -
so with a setup made only of such steps nothing reset the chain at all.

Row 5b-2025, 2026-11-24, Revit 2024: the same shape with `move-annotation`, and
61 furniture pieces still selected in Revit from an earlier job. The positive
phase moved the 61; the negative, after the rollback had cleared the
selection, moved the one note. The binder asked the selection (rule 2) before
what a creator left under `created` (rule 3).

WHAT THIS HOLDS
---------------
  1. THE CLIENT, DRIVEN THROUGH A FAKE REVIT. With `--keep-chain` and a setup
     made only of steps that change the model, every phase's request resets
     the chain - and carries those steps, which the add-in runs after the
     reset. With a read step first, that step resets and the fragment's request
     does not, so what the read step left is still kept. Without
     `--keep-chain` the fragment resets, as it always did.
  2. THE ADD-IN, READ. `Chain.Keep` records who left each name and whether a
     setup step of the run in progress left it; `Clear` and the run's own
     `Remember` empty that; the binder labels a carried name with
     `HeronBindingNote.LeftBy` and asks `CreatedBeforeSelection` before it
     takes the selection. The two rules themselves are checked in
     tests/Heron.BindingNote.TestHost (tests/test_binding_note.py).

On the code before the fix, 1 of section 1's 9 checks fails - the one the row
is about, every phase resetting with --keep-chain - and all 10 of section 2's
(measured 2026-12-01 against a checkout of origin/main at fa03937).

WHAT IT CANNOT DO
-----------------
Run any of it in Revit. That is NEEDS-CHECKING Group OS, check OS13.
"""

import contextlib
import io
import os
import re
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FRAGMENTS = os.path.join(ROOT, "brain", "fragments")
ADDIN = os.path.join(ROOT, "revit", "Heron.Revit.Addin", "RevitFragment.cs")

_SCRATCH = tempfile.mkdtemp(prefix="heron-setup-chain-")
os.environ["HERON_CONFIG"] = os.path.join(_SCRATCH, "heron.config")

sys.path.insert(0, os.path.join(ROOT, "brain"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))

import heron_bridge_client as CLIENT                          # noqa: E402

UNDER_TEST = "edit-text-values"            # MODIFY - the fragment in row 5b-2056
MAKER = "create-text-note"                 # MODIFY - the setup step of both rows
SELECTOR = "select-by-category-name"       # READ   - a step arrange() sends itself

FAILURES = []


def check(condition, what):
    print("  %s  %s" % ("ok  " if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


class FakeBridge(object):
    """A Revit that answers every request and writes down what it was sent."""

    revit_version = "2020"
    pid = 4242

    def __init__(self):
        self.sent = []

    def request(self, op, **kwargs):
        args = kwargs.get("op_args") or {}
        if op != "count_elements":
            self.sent.append({"op": op, "name": args.get("name"),
                              "chain": args.get("chain"),
                              "setup": [s.get("name") for s in (args.get("setup") or [])]})
        if op == "count_elements":
            return {"ok": True, "document": "Fake model", "count": 3}
        return {"ok": True, "document": "Fake model", "provides": {},
                "rolledBack": True, "verdict": "rolled back (fake)"}

    def release(self):
        pass

    def close(self):
        pass


@contextlib.contextmanager
def fake_revit():
    bridge = FakeBridge()

    def discover(prune=True):
        return [bridge], [], [], []

    saved = (CLIENT.refuse_off_windows, CLIENT.discover, CLIENT._prompt)
    CLIENT.refuse_off_windows = lambda: False
    CLIENT.discover = discover
    CLIENT._prompt = lambda: ""
    out = io.StringIO()
    try:
        with contextlib.redirect_stdout(out):
            yield bridge, out
    finally:
        CLIENT.refuse_off_windows, CLIENT.discover, CLIENT._prompt = saved


def validate(setup, keep_chain):
    record = os.path.join(_SCRATCH, "run.json")
    with fake_revit() as (bridge, out):
        code = CLIENT.cmd_validate(UNDER_TEST, out=record, negative_in="Other",
                                   writing=True, setup=setup, keep_chain=keep_chain)
    return code, bridge.sent, out.getvalue()


def fragment_requests(sent):
    return [s for s in sent if s["name"] == UNDER_TEST]


def read_addin():
    with io.open(ADDIN, "r", encoding="utf-8") as fh:
        return fh.read()


def between(text, start, end):
    """The text from `start` to the first `end` after it, or "" when absent."""
    at = text.find(start)
    if at < 0:
        return ""
    stop = text.find(end, at + len(start))
    return text[at:stop if stop >= 0 else len(text)]


def main():
    print("1. The client: a setup of changes only resets with the fragment, kept chain or not")
    for card, risk in ((UNDER_TEST, "MODIFY"), (MAKER, "MODIFY"), (SELECTOR, "READ")):
        check(CLIENT.fragment_risk(os.path.join(FRAGMENTS, card, "fragment.yaml")) == risk,
              "%s is still %s" % (card, risk))

    code, sent, said = validate([MAKER], keep_chain=True)
    runs = fragment_requests(sent)
    check(code == 0 and len(runs) == 2,
          "--keep-chain --setup %s runs both phases (exit %s, %d run(s))"
          % (MAKER, code, len(runs)))
    check(not [s for s in sent if s["name"] == MAKER],
          "and the step is never sent on its own - it changes the model")
    check(all(r["chain"] == "reset" for r in runs) and len(runs) == 2,
          "every phase's request RESETS the chain (row 5b-2056): %r"
          % [r["chain"] for r in runs])
    check(all(r["setup"] == [MAKER] for r in runs) and len(runs) == 2,
          "and carries the step, which the add-in runs after the reset - so what it "
          "makes is kept: %r" % [r["setup"] for r in runs])

    code, sent, said = validate([SELECTOR, MAKER], keep_chain=True)
    runs = fragment_requests(sent)
    reads = [s for s in sent if s["name"] == SELECTOR]
    check(code == 0 and len(runs) == 2 and len(reads) == 2,
          "--keep-chain --setup %s --setup %s runs (exit %s)" % (SELECTOR, MAKER, code))
    check(all(r["chain"] == "reset" for r in reads) and len(reads) == 2,
          "the read step arrange() sends resets the chain, as before")
    check(all(r["chain"] is None for r in runs) and len(runs) == 2,
          "and the fragment's request does NOT - what the read step left is the "
          "point of --keep-chain: %r" % [r["chain"] for r in runs])

    code, sent, said = validate([MAKER], keep_chain=False)
    runs = fragment_requests(sent)
    check(code == 0 and all(r["chain"] == "reset" for r in runs) and len(runs) == 2,
          "without --keep-chain the fragment resets, as it always did")

    code, sent, said = validate([SELECTOR, MAKER], keep_chain=False)
    runs = fragment_requests(sent)
    check(code == 0 and all(r["chain"] == "reset" for r in runs) and len(runs) == 2,
          "and with a read step first too")

    print()
    print("2. The add-in: who left each name, and this run's setup before the selection")
    text = read_addin()
    keep = between(text, "public void Keep(string name, object value, List<string> elsewhere)",
                   "public void Clear()")
    clear = between(text, "public void Clear()", "}")
    check("MadeBy[name] = By;" in keep,
          "Chain.Keep records who left each name (row 5b-2056)")
    check(re.search(r"if \(OpenGroup\) FromSetup\.Add\(name\);\s*else FromSetup\.Remove\(name\);",
                    keep) is not None,
          "and whether a setup step of the run in progress left it (row 5b-2025)")
    check("MadeBy.Clear();" in clear and "FromSetup.Clear();" in clear,
          "Chain.Clear empties both, so a chain started afresh speaks for nothing old")

    remember = between(text, "private static void Remember(", "foreach (var variable in state)")
    check(re.search(r"if \(!insideOpenGroup\) chain\.FromSetup\.Clear\(\);", remember) is not None,
          "the run's own Remember, at its end, empties what was 'this run's setup'")
    check(remember.find("chain.OpenGroup = insideOpenGroup;")
          < remember.find("chain.FromSetup.Clear()") and "chain.By = name;" in remember,
          "after By and OpenGroup are set, which Keep then reads")

    rule1 = between(text, "// 1. THE CHAIN. What the previous fragment", "// 2. THE SELECTION")
    rule2 = between(text, "// 2. THE SELECTION", "{")
    rule3 = between(text, "else if (createdFits)", "if (value == null)")
    check("HeronBindingNote.LeftBy(chain.MadeBy, wanted, chain.By)" in rule1
          and "(chain.By ?? \"the previous fragment\")" not in rule1,
          "rule 1's note names the fragment that left THAT name, not the newest step")
    check("HeronBindingNote.CreatedBeforeSelection(" in rule2
          and "chain.FromSetup.Contains(\"created\")" in rule2 and "createdFits" in rule2,
          "rule 2 gives way to `created` a setup step of this run made (row 5b-2025)")
    check("MadeOnlyTypes(carried[\"created\"], target, out typesMade)" in rule2
          and rule2.find("CreatedBeforeSelection(") < rule2.find("MadeOnlyTypes("),
          "rule 2 keeps the selection when this run's setup made only families or types (row 5b-2165)")
    made = between(text, "private static bool MadeOnlyTypes(", "private static object Shape(")
    check("element is ElementType || element is Family" in made
          and "HeronBindingNote.SetupMadeOnlyTypes(made, typesOrFamilies)" in made,
          "and asks of each element `created` names whether it is a family or a type")
    selection = between(text, "// 2. THE SELECTION", "// 3. WHAT A CREATOR JUST MADE.")
    check("HeronBindingNote.SelectionOverTypes(name," in selection,
          "and the binding note says why the setup's `created` was passed over")
    check("HeronBindingNote.LeftBy(chain.MadeBy, \"created\", chain.By)" in rule3,
          "rule 3's note names the fragment that left `created`")
    fits = between(text, "var createdFits =", ";")
    check(all(part in fits for part in ('name == "elements"', "wanted == name",
                                        "IsElementList(type)", "carried != null",
                                        'carried.ContainsKey("created")')),
          "rule 3's conditions are the ones it had, asked once for both rules")
    check(0 <= text.find("var createdFits =")
          < text.find("// 1. THE CHAIN. What the previous fragment"),
          "and asked before rule 1, so rule 2 can read them")

    print()
    if FAILURES:
        print("FAILED - %d check(s)" % len(FAILURES))
        return 1
    print("PASSED - a run binds what its own setup made, and the note names who left each value.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
