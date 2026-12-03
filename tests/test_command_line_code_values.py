#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   6
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The command line's `prove`, `plan` and `try-once` hide the names the chat hides
- row 5b-2159.

    python tests/test_command_line_code_values.py

WHY
---
Row 5b-2153 (2026-12-03) stopped the `fragment` command printing values that
hold code - ``probe Func`2``, ``invariant CultureInfo``, ``askedForms HashSet`1``
- by asking the chat's own formatter (`unprinted_names`, `unprinted_lines`).
Three other commands printed `provides` with loops of their own and still
showed every one of them. This suite holds, for each of the three:

  * a value that holds code is not printed, and is named once on the chat's
    NOT PRINTED line
  * a real result beside it is still printed, whole
  * what is RECORDED is untouched: `plan`'s run record and `try-once`'s once
    record still hold every value, because a proof is drafted from them

`validate` is not here: it prints no value of `provides` at all (only each
phase's ok or error), and batch-prove reads its run record and, when there is
none, its refusal line - never a value line. Nothing it reads is hidden.

WHAT IT CANNOT SAY
------------------
What a real add-in sends. The replies are fake ones in the shape row 5b-2153's
report gave; nothing connects to Revit.
"""

import contextlib
import io
import json
import os
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

# The client reads heron.config for its timeouts. Point it at a file that is
# not there, so the owner's own settings are neither read nor needed.
_SCRATCH = tempfile.mkdtemp(prefix="heron-command-code-")
os.environ["HERON_CONFIG"] = os.path.join(_SCRATCH, "heron.config")

sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))

try:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
except AttributeError:
    pass

import heron_bridge_client as CLIENT                          # noqa: E402

FAILURES = []

CODE = {"probe": "Func`2", "invariant": "CultureInfo", "askedForms": "HashSet`1"}
REAL = {"elementCount": "3", "findings": "Level 1 is at 0 mm"}
NAMED = "NOT PRINTED, holding code rather than data: askedForms, invariant, probe."

READ_CARD = "list-levels"


def check(condition, what):
    print("  %s  %s" % ("ok  " if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def provides():
    both = dict(CODE)
    both.update(REAL)
    return both


class FakeBridge(object):
    """A Revit that answers every fragment with the same values."""

    revit_version = "2024"
    pid = 4242

    def __init__(self, extra=None):
        self.extra = extra or {}

    def request(self, op, op_args=None, **kwargs):
        if op == "count_elements":
            return {"ok": True, "document": "Fake model", "count": 3}
        reply = {"ok": True, "document": "Fake model", "wasActiveDocument": True,
                 "provides": provides()}
        reply.update(self.extra)
        return reply

    def release(self):
        pass

    def close(self):
        pass


@contextlib.contextmanager
def fake_revit(bridge, once_path=None):
    saved = (CLIENT.refuse_off_windows, CLIENT.discover, CLIENT.once_record_path,
             CLIENT.share_chat_lease)
    CLIENT.refuse_off_windows = lambda: False
    CLIENT.discover = lambda prune=True: ([bridge], [], [], [])
    if once_path:
        CLIENT.once_record_path = lambda root, name: once_path
    CLIENT.share_chat_lease = lambda root, environ=None: False
    out = io.StringIO()
    try:
        with contextlib.redirect_stdout(out):
            yield out
    finally:
        (CLIENT.refuse_off_windows, CLIENT.discover, CLIENT.once_record_path,
         CLIENT.share_chat_lease) = saved


def printed(out, key):
    """True when `key` begins a printed result line (not the NOT PRINTED one)."""
    return any(line.split()[:1] == [key] for line in out.splitlines())


def holds_the_rule(out, label):
    for key, value in sorted(CODE.items()):
        check(not printed(out, key) and value not in out,
              "%s: %s (%s) is not printed as a result" % (label, key, value))
    check(NAMED in out, "%s: the three are named once, on the chat's NOT PRINTED line"
          % label)
    for key, value in sorted(REAL.items()):
        check(printed(out, key) and value in out,
              "%s: the real result %s is still printed, whole" % (label, key))


def draft_modify_card():
    """The first DRAFT fragment at risk MODIFY in the library, or None."""
    folder = os.path.join(ROOT, "brain", "fragments")
    for name in sorted(os.listdir(folder)):
        card = os.path.join(folder, name, "fragment.yaml")
        if not (os.path.isfile(card)
                and os.path.isfile(os.path.join(folder, name, "impl", "any", "fragment.cs"))):
            continue
        if CLIENT.fragment_risk(card) == "MODIFY" and CLIENT.fragment_status(card) == "DRAFT":
            return name
    return None


def main():
    print("1. prove")
    with fake_revit(FakeBridge()) as out:
        code = CLIENT.cmd_prove([READ_CARD])
    said = out.getvalue()
    check(code == 0, "prove answers 0 (exit %s)" % code)
    holds_the_rule(said, "prove")

    print()
    print("2. plan")
    plan = os.path.join(_SCRATCH, "plan.json")
    record = os.path.join(_SCRATCH, "plan-record.json")
    with io.open(plan, "w", encoding="utf-8") as fh:
        fh.write(json.dumps({"skill": "x", "phase": "positive",
                             "steps": [{"name": READ_CARD}]}))
    with fake_revit(FakeBridge()) as out:
        code = CLIENT.cmd_plan(plan, out=record)
    said = out.getvalue()
    check(code == 0, "plan answers 0 (exit %s)" % code)
    holds_the_rule(said, "plan")
    kept = {}
    if os.path.isfile(record):
        kept = json.load(io.open(record, encoding="utf-8"))
    steps = kept.get("steps") or [{}]
    check(steps[0].get("provides") == provides(),
          "plan: the run record still holds every value, code included")

    print()
    print("3. try-once")
    name = draft_modify_card()
    check(name is not None, "the library has a DRAFT fragment at risk MODIFY to try")
    if name:
        once = os.path.join(_SCRATCH, "once.json")
        bridge = FakeBridge({"applied": True, "rolledBack": False, "verdict": "kept",
                             "asked": True, "modellerAnswer": "keep", "kept": True,
                             "viewRefreshed": True, "asking": "You pressed KEEP.",
                             "elementsAdded": 0, "elementsModified": 1,
                             "elementsDeleted": 0})
        with fake_revit(bridge, once) as out:
            code = CLIENT.cmd_try_once(name)
        said = out.getvalue()
        check(code == 0, "try-once answers 0 (exit %s)" % code)
        holds_the_rule(said, "try-once")
        written = {}
        if os.path.isfile(once):
            written = json.load(io.open(once, encoding="utf-8"))
        check((written.get("phase") or {}).get("provides") == provides(),
              "try-once: the once record still holds every value, code included")

    print()
    if FAILURES:
        print("%d check(s) FAILED" % len(FAILURES))
        return 1
    print("All checks passed.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
