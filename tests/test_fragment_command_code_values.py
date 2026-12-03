#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   6
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The command line's `fragment` hides the names the chat hides - row 5b-2153.

    python tests/test_fragment_command_code_values.py

WHY
---
Seen 2026-12-03 on Revit 2020: `heron_bridge_client.py fragment ...` printed
every value a card's script left - ``probe Func`2``, ``invariant CultureInfo``,
``askedForms HashSet`1`` - each on a line of its own between the real results a
prover copies. Rows 5b-407 and 5b-2113 had taken those out of the chat's reply
only; the command never asked the same rule. This suite holds:

  * a value that holds code - a delegate, a CultureInfo, a HashSet - is not
    printed, and is named once on the chat's NOT PRINTED line
  * a real result beside it is still printed, whole
  * a card's own constant (row 5b-2113), found in the library rather than
    typed, is named once and not printed - and the client's answer is the
    chat's formatter's answer for the same reply

WHAT IT CANNOT SAY
------------------
What a real add-in sends. The reply here is a fake one in the shape the
session's report gave; nothing connects to Revit.
"""

import contextlib
import io
import os
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

# The client reads heron.config for its timeouts. Point it at a file that is
# not there, so the owner's own settings are neither read nor needed.
_SCRATCH = tempfile.mkdtemp(prefix="heron-fragment-code-")
os.environ["HERON_CONFIG"] = os.path.join(_SCRATCH, "heron.config")

sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))

import heron_bridge_client as CLIENT                          # noqa: E402
import heron_fragment_values as VALUES                        # noqa: E402

FAILURES = []

CODE = {"probe": "Func`2", "invariant": "CultureInfo", "askedForms": "HashSet`1"}
REAL = {"elementCount": "3", "findings": "Level 1 is at 0 mm"}


def check(condition, what):
    print("  %s  %s" % ("ok  " if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


class FakeBridge(object):
    """A Revit that answers one read with the values it was given."""

    revit_version = "2020"
    pid = 4242

    def __init__(self, provides):
        self.provides = provides

    def request(self, op, op_args=None, **kwargs):
        return {"ok": True, "document": "Project1", "wasActiveDocument": True,
                "provides": dict(self.provides)}

    def release(self):
        pass

    def close(self):
        pass


def run(name, provides):
    bridge = FakeBridge(provides)
    saved = (CLIENT.refuse_off_windows, CLIENT.discover)
    CLIENT.refuse_off_windows = lambda: False
    CLIENT.discover = lambda prune=True: ([bridge], [], [], [])
    out = io.StringIO()
    try:
        with contextlib.redirect_stdout(out):
            code = CLIENT.cmd_fragment(name)
    finally:
        CLIENT.refuse_off_windows, CLIENT.discover = saved
    return code, out.getvalue()


def read_one_with_a_constant():
    """A READ fragment whose own script sets a name once from literals - and
    that name - or (None, None). Found by the chat's own reader, never typed."""
    folder = os.path.join(ROOT, "brain", "fragments")
    for name in sorted(os.listdir(folder)):
        card = os.path.join(folder, name, "fragment.yaml")
        source = os.path.join(folder, name, "impl", "any", "fragment.cs")
        if not (os.path.isfile(card) and os.path.isfile(source)):
            continue
        if CLIENT.fragment_risk(card) != "READ":
            continue
        with io.open(source, "r", encoding="utf-8") as handle:
            fixed = VALUES._card_constants(handle.read(), card)
        if fixed:
            return name, sorted(fixed)[0]
    return None, None


def printed(out, key):
    """True when `key` is printed on a result line of its own."""
    return any(line.strip().split(" ", 1)[0] == key for line in out.splitlines()
               if not line.strip().startswith("NOT PRINTED"))


def main():
    print("1. A value that holds code is named once, not printed")
    provides = dict(CODE)
    provides.update(REAL)
    code, out = run("list-levels", provides)
    check(code == 0, "the run itself answers 0 (exit %s)" % code)
    for key, value in sorted(CODE.items()):
        check(not printed(out, key) and value not in out,
              "%s (%s) is not printed as a result" % (key, value))
    check("NOT PRINTED, holding code rather than data: askedForms, invariant, probe."
          in out, "the three are named once, on the chat's NOT PRINTED line")
    for key, value in sorted(REAL.items()):
        check(printed(out, key) and value in out,
              "the real result %s is still printed, whole" % key)

    print()
    print("2. A card's own constant is named once, as the chat names it")
    name, constant = read_one_with_a_constant()
    check(name is not None, "the library has a READ fragment with a constant of its own")
    if name:
        provides = dict(REAL)
        provides[constant] = "12"
        code, out = run(name, provides)
        check(not printed(out, constant),
              "%s's constant %s is not printed as a result" % (name, constant))
        check("NOT PRINTED, set once in the card's script and never changed: "
              in out and constant in out, "and is named on the chat's line")
        check(printed(out, "elementCount"), "a real result beside it still prints")
        with io.open(os.path.join(ROOT, "brain", "fragments", name, "impl", "any",
                                  "fragment.cs"), "r", encoding="utf-8") as handle:
            source = handle.read()
        card = os.path.join(ROOT, "brain", "fragments", name, "fragment.yaml")
        chat = "\n".join(VALUES._provides_lines(provides, None, None,
                                                VALUES._card_constants(source, card)))
        # A client without the helpers is a FAIL here, not a traceback in
        # place of every check (heron-ship 2a).
        names = getattr(CLIENT, "unprinted_names", None)
        lines = getattr(CLIENT, "unprinted_lines", None)
        check(names is not None and lines is not None,
              "the client asks the chat's rule (unprinted_names, unprinted_lines)")
        if names and lines:
            said = lines(*names(ROOT, name, source, {"provides": provides}))
            check(bool(said), "the client names something for this reply")
            for line in said:
                check(line in chat, "the chat says the same line: %s" % line)

    print()
    if FAILURES:
        print("%d check(s) FAILED" % len(FAILURES))
        return 1
    print("All checks passed.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
