#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   14
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A hand run is as strict as a batch run about a second set - row 129.

    python tests/test_prove_second_set.py

WHAT HAPPENED
-------------
On 2026-09-19 `prove select-by-category-name set-selection find-nearest-elements`
ran and answered, its binding note reading `targets from set-selection as
'elements'` - the second set filled from the first. The same chain through
`validate` was refused `needs_unbound`: one selection cannot say which set is
which. A hand success did not predict a batch one.

THE OWNER'S ANSWER (issue #1103, 2026-12-03)
--------------------------------------------
Make the hand run as strict as the batch: a second set is never filled from
the first unless `keep-chain` is set.

WHAT THIS HOLDS, THROUGH A FAKE REVIT
-------------------------------------
  1. The client names the cards whose sets the chain would fill from one -
     the four the library has - and no card that takes one set.
  2. `prove` sends such a step, after the first, with the chain RESET, as
     `validate` sends the card under test - and says why.
  3. `--keep-chain` keeps the chain for it, as `validate --keep-chain` does.
  4. A step that takes one set is sent as before: the chain kept.
  5. The command line takes `--keep-chain`.

Seen to FAIL on the client as it stood: `prove` kept the chain for every step
after the first and had no `--keep-chain`.

WHAT IT CANNOT DO
-----------------
Run a chain in Revit. One hand re-run of `find-nearest-elements` after
`set-selection` is owed there (NEEDS-CHECKING Group PF, PF7).
"""

import contextlib
import io
import os
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

# The client reads heron.config for its timeouts. Point it at a file that is
# not there, so the owner's own settings are neither read nor needed.
_SCRATCH = tempfile.mkdtemp(prefix="heron-prove-second-set-")
os.environ["HERON_CONFIG"] = os.path.join(_SCRATCH, "heron.config")

sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))

import heron_bridge_client as CLIENT                          # noqa: E402

try:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
except AttributeError:
    pass

SETUP = "set-selection"
TWO_SETS = "find-nearest-elements"
ONE_SET = "count-elements"

FAILURES = []


def check(condition, what):
    print("  %s  %s" % ("ok  " if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


class FakeBridge(object):
    """A Revit that answers every fragment and remembers what it was sent."""

    revit_version = "2024"
    pid = 4242

    def __init__(self):
        self.sent = []

    def request(self, op, op_args=None, **kwargs):
        if op == "count_elements":
            return {"ok": True, "document": "Fake model", "count": 3}
        self.sent.append(dict(op_args or {}))
        return {"ok": True, "document": "Fake model", "provides": {}}

    def release(self):
        pass

    def close(self):
        pass


@contextlib.contextmanager
def fake_revit():
    bridge = FakeBridge()
    saved = (CLIENT.refuse_off_windows, CLIENT.discover)
    CLIENT.refuse_off_windows = lambda: False
    CLIENT.discover = lambda prune=True: ([bridge], [], [], [])
    out = io.StringIO()
    try:
        with contextlib.redirect_stdout(out):
            yield bridge, out
    finally:
        CLIENT.refuse_off_windows, CLIENT.discover = saved


def chain_of(bridge, name):
    for args in bridge.sent:
        if args.get("name") == name:
            return args.get("chain")
    return "NOT SENT"


def prove(names, **kw):
    try:
        return CLIENT.cmd_prove(names, **kw)
    except TypeError as exc:          # a cmd_prove with no keep_chain
        print("cmd_prove refused %r: %s" % (kw, exc))
        return None


def section_1():
    print("1. which cards take two sets the chain would fill from one")
    finder = getattr(CLIENT, "sets_from_one", None)
    check(finder is not None, "the client can name them")
    if finder is None:
        return
    found = []
    for name in sorted(os.listdir(os.path.join(ROOT, "brain", "fragments"))):
        if not os.path.isfile(os.path.join(ROOT, "brain", "fragments", name,
                                           "fragment.yaml")):
            continue
        with contextlib.redirect_stdout(io.StringIO()):
            needs = CLIENT.needs_for(ROOT, name)
        if needs and finder(needs):
            found.append(name)
    for name in ("find-nearest-elements", "check-minimum-clearance"):
        check(name in found, "%s is one (row 129's pair)" % name)
    check(ONE_SET not in found and SETUP not in found,
          "a card that takes one set is not")
    check(finder([{"name": "elements", "type": "IList<ElementId>"},
                  {"name": "targets", "type": "IList<ElementId>", "binds": "elements"}]) == [],
          "nor one that takes ids, which the chain does not fill as sets")
    check(finder([{"name": "elements", "type": "IList<Element>"},
                  {"name": "targets", "type": "IList<Element>", "source": "request"}]) == [],
          "nor one whose second set the caller supplies")


def section_2():
    print("2. prove resets the chain before such a step")
    with fake_revit() as (bridge, out):
        code = prove([SETUP, TWO_SETS])
    check(code == 0, "the run itself is sent (exit %r)" % code)
    check(chain_of(bridge, SETUP) == "reset", "the first step resets the chain, as always")
    check(chain_of(bridge, TWO_SETS) == "reset",
          "and the two-set step is sent with the chain reset, as validate sends it "
          "(%r)" % chain_of(bridge, TWO_SETS))
    said = out.getvalue()
    check("--keep-chain" in said and "row 129" in said,
          "and the run says why, and how to keep it")


def section_3():
    print("3. --keep-chain keeps it")
    with fake_revit() as (bridge, out):
        code = prove([SETUP, TWO_SETS], keep_chain=True)
    check(code == 0 and chain_of(bridge, TWO_SETS) is None,
          "with keep_chain the two-set step continues the chain (%r, exit %r)"
          % (chain_of(bridge, TWO_SETS), code))


def section_4():
    print("4. a step that takes one set is unchanged")
    with fake_revit() as (bridge, out):
        code = prove([SETUP, ONE_SET])
    check(code == 0 and chain_of(bridge, ONE_SET) is None,
          "count-elements after set-selection still continues the chain (%r)"
          % chain_of(bridge, ONE_SET))


def section_5():
    print("5. the command line")
    with fake_revit() as (bridge, out):
        CLIENT.main(["heron_bridge_client.py", "prove", SETUP, TWO_SETS, "--keep-chain"])
    check(chain_of(bridge, TWO_SETS) is None,
          "`prove ... --keep-chain` keeps the chain (%r)" % chain_of(bridge, TWO_SETS))
    with fake_revit() as (bridge, out):
        CLIENT.main(["heron_bridge_client.py", "prove", SETUP, TWO_SETS])
    check(chain_of(bridge, TWO_SETS) == "reset",
          "and without it the chain is reset (%r)" % chain_of(bridge, TWO_SETS))


def main():
    for section in (section_1, section_2, section_3, section_4, section_5):
        section()
        print("")
    if FAILURES:
        print("%d failure(s):" % len(FAILURES))
        for failure in FAILURES:
            print("  - %s" % failure)
        return 1
    print("A hand run fills a second set from the first only with --keep-chain.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
