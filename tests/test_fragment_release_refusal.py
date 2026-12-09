#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   6
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
`fragment <name>` refuses a card its own `revit:` list keeps off the Revit connected.

    python tests/test_fragment_release_refusal.py

WHY
---
Row 5b-2218. `validate` and `tools/batch-prove.py` asked
`excluded_release_refusal` before sending since row 5b-1403; the one-off
`fragment` command did not. On 2026-12-09 it sent `attach-walls`, whose card
says 2025 on, to Revit 2024, and the answer was `compile_failed` - a compile
spent to learn what the card already said. This suite holds `fragment` to:

  * a READ card whose list leaves the connected release out: exit 2, the
    refusal naming the card and the release, and NOTHING sent to the bridge
  * a READ card whose list holds the connected release: sent as before
  * the same rule the other two callers use - the words are its words

The cards are found on disk, never typed, so a card changing its list does
not leave this suite asserting about a name.

WHAT IT CANNOT SAY
------------------
That a real Revit would have failed the compile. That is the card's own
claim, and the reason the rule exists.
"""

import contextlib
import io
import os
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

# The client reads heron.config for its timeouts. Point it at a file that is
# not there, so the owner's own settings are neither read nor needed.
_SCRATCH = tempfile.mkdtemp(prefix="heron-fragment-release-")
os.environ["HERON_CONFIG"] = os.path.join(_SCRATCH, "heron.config")

sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))

import heron_bridge_client as CLIENT                          # noqa: E402

FAILURES = []
FOLDER = os.path.join(ROOT, "brain", "fragments")
ALL_RELEASES = [str(year) for year in range(2020, 2028)]


def check(condition, what):
    print("  %s  %s" % ("ok  " if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


class FakeBridge(object):
    """A Revit of one release that records every request it is sent."""

    pid = 4242

    def __init__(self, revit_version):
        self.revit_version = revit_version
        self.sent = []
        self.closed = False

    def request(self, op, op_args=None, **kwargs):
        self.sent.append((op, dict(op_args or {})))
        return {"ok": True, "document": "Fake", "wasActiveDocument": True,
                "provides": {}, "verdict": "read (fake)"}

    def release(self):
        pass

    def close(self):
        self.closed = True


def read_cards():
    """(name, releases) for every READ card with a readable `revit:` list."""
    found = []
    for name in sorted(os.listdir(FOLDER)):
        card = os.path.join(FOLDER, name, "fragment.yaml")
        source = os.path.join(FOLDER, name, "impl", "any", "fragment.cs")
        if not (os.path.isfile(card) and os.path.isfile(source)):
            continue
        if CLIENT.fragment_risk(card) != "READ":
            continue
        if CLIENT.read_path_refusal(ROOT, name) is not None:
            continue
        releases = CLIENT.fragment_releases(card)
        if releases:
            found.append((name, releases))
    return found


def run(name, revit_version):
    bridge = FakeBridge(revit_version)
    saved = (CLIENT.refuse_off_windows, CLIENT.discover)
    CLIENT.refuse_off_windows = lambda: False
    CLIENT.discover = lambda prune=True: ([bridge], [], [], [])
    out = io.StringIO()
    try:
        with contextlib.redirect_stdout(out):
            code = CLIENT.cmd_fragment(name)
    finally:
        CLIENT.refuse_off_windows, CLIENT.discover = saved
    return code, bridge, out.getvalue()


def main():
    cards = read_cards()
    narrow = [(name, rel) for name, rel in cards
              if [year for year in ALL_RELEASES if year not in rel]]
    wide = [(name, rel) for name, rel in cards if rel]
    check(bool(narrow), "the library has a READ card that leaves a release out")
    check(bool(wide), "the library has a READ card with a release list")
    if not narrow or not wide:
        return

    print("1. A release the card leaves out is refused before anything is sent")
    name, releases = narrow[0]
    left_out = [year for year in ALL_RELEASES if year not in releases][0]
    code, bridge, said = run(name, left_out)
    check(code == 2, "%s on Revit %s exits 2 (got %r)" % (name, left_out, code))
    check(bridge.sent == [], "nothing was sent to the bridge: %r" % (bridge.sent[:1],))
    check(bridge.closed, "the bridge was closed")
    expected = CLIENT.excluded_release_refusal(ROOT, name, left_out) or ""
    check(expected != "" and expected in said,
          "the refusal is the shared rule's own words: %r" % said.strip()[-120:])

    print("2. A release the card lists is sent as before")
    name, releases = wide[0]
    code, bridge, said = run(name, releases[0])
    check(bridge.sent != [], "%s on Revit %s reached the bridge" % (name, releases[0]))
    check("does not claim Revit" not in said, "and was not refused by release")


if __name__ == "__main__":
    main()
    print()
    if FAILURES:
        print("%d FAILED" % len(FAILURES))
        sys.exit(1)
    print("all passed")
