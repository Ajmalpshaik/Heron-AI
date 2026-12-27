#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A tool for another Revit release is refused by the door, never sent.

    python tests/test_release_wall.py

Row 5b-2436, seen on Revit 2024, 2026-12-27: ATTACH_WALLS and six more, each
declared from 2025 or 2027, were named directly, were sent, and came back as
raw compile errors.

WHAT IT HOLDS, against a stand-in Revit that remembers what it was asked:
  1. THE WORDS, with no server: from, only, from and to - and nothing said when
     the release is one the card has, one newer than every card, or not read;
  2. EVERY DOOR - revit_change, revit_read, revit_show - refuses a tool that
     does not have the release and sends nothing, the outcome NOT RUN; one that
     has it, and a release that could not be read, are sent as before;
  3. EVERY STEP a server job runs, though the tool it ends in has the release;
  4. THE CARD THE RUN WOULD READ is the one asked, a local tool's too (D-248).

EXITS 3 when the MCP server will not import here (no MCP SDK), after part 1 has
run - NOT RUN, which is not a pass.

WHAT IT CANNOT DO: run in Revit. That is check UK8 in NEEDS-CHECKING.
"""

import io
import os
import re
import shutil
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
for part in (("mcp", "client"), ("mcp", "server"), ("brain",)):
    sys.path.insert(0, os.path.join(ROOT, *part))

sys.path.insert(0, os.path.join(ROOT, "tests", "support"))
import scratch_audit                                              # noqa: E402

scratch_audit.plant()
HOME = tempfile.mkdtemp(prefix="heron-release-wall-")
os.environ.setdefault("HERON_KNOWLEDGE", os.path.join(HOME, "knowledge"))

import heron_bridge_client as bridge                              # noqa: E402

bridge.RUNS_DIR = os.path.join(HOME, "runs")
FAILURES = []


def check(ok, what):
    print("  %-5s %s" % ("ok" if ok else "FAIL", what))
    if not ok:
        FAILURES.append(what)


def cards():
    """[(capability, risk, releases)] of every card as filed."""
    found = []
    folder = os.path.join(ROOT, "brain", "fragments")
    for name in sorted(os.listdir(folder)):
        path = os.path.join(folder, name, "fragment.yaml")
        if not os.path.isfile(path):
            continue
        text = io.open(path, encoding="utf-8").read()
        found.append((re.search(r"^capability:\s*(\S+)", text, re.M).group(1),
                      re.search(r"^risk:\s*(\S+)", text, re.M).group(1),
                      bridge.fragment_releases(path) or []))
    return found


class StandIn(object):
    """A Revit that answers from a script and remembers what it was asked."""
    pid = 4242

    def __init__(self, release):
        self.revit_version = release
        self.asked = []
        self.closed = 0

    def request(self, op, op_args=None, idempotent=True, **_ignored):
        self.asked.append(op)
        return {"ok": False, "code": "compile_failed", "error": "error CS0117"}

    def close(self):
        self.closed += 1


def words():
    print("1. What it says")
    wall = getattr(bridge, "release_wall", None)
    check(wall is not None, "the client has the modeller's sentence")
    if wall is None:
        return
    check(wall("A_TOOL", ["2025", "2026", "2027"], "2024", "2027")
          == "A_TOOL needs Revit 2025 or later; this is Revit 2024. Nothing was sent. "
             "In Revit it is done by hand, where Revit 2024 has it.",
          "a list that reaches the newest release: from")
    check("needs Revit 2027 or later;" in wall("A_TOOL", ["2027"], "2024", "2027"), "the newest alone: from")
    check("works on Revit 2022 to 2024;" in wall("A_TOOL", ["2022", "2023", "2024"], "2025", "2027"),
          "a list that stops before it: from and to")
    check("works on Revit 2023 only;" in wall("A_TOOL", ["2023"], "2025", "2027"), "one release: only that")
    said = wall("A_TOOL", ["2025"], "2024", "2025", instead="B_TOOL")
    check("On Revit 2024, B_TOOL does this job." in said and "by hand" not in said,
          "a tool that does the job here is named, and nothing is said of doing it by hand")
    check(wall("A_TOOL", ["2024", "2025"], "2024", "2025") is None
          and wall("A_TOOL", ["2024"], 2024, "2025") is None, "the release it has: nothing")
    check(wall("A_TOOL", None, "2024", "2025") is None and wall("A_TOOL", ["2025"], "", "2025") is None
          and wall("A_TOOL", ["2025"], None, "2025") is None, "a list or a release not read: nothing")
    check(wall("A_TOOL", ["2020", "2027"], "2028", "2027") is None
          and wall("A_TOOL", ["2020", "2027"], "2028") is None,
          "a Revit newer than every card: nothing, so it is sent")
    check(wall("A_TOOL", ["2020", "2025"], "2028", "2027") is None,
          "and so for a card that ended early: no card speaks of that release")
    check("works on Revit 2020 to 2025;" in wall("A_TOOL", ["2020", "2025"], "2027", "2027"),
          "though a release the cards know, and that one leaves out, is refused")
    newest = bridge.newest_release(os.path.join(ROOT, "brain", "fragments"))
    check(newest == max(y for _c, _r, years in cards() for y in years),
          "the newest release is the cards' own (%s)" % newest)


def ended(said):
    """The word on the reply's outcome line."""
    line = next((l for l in str(said).splitlines() if "outcome:" in l.lower()), "")
    return line.split(":", 1)[1].strip().rstrip(".").upper() if line else ""


def doors(server):
    print("2. Every door that sends a tool")
    every = cards()
    limits = {"revit_change": ("MODIFY",), "revit_read": ("READ", "ANALYZE"), "revit_show": ("EXECUTE",)}
    real_front = server._front_refusal
    server._front_refusal = lambda session: None

    def bind(release):
        revit = StandIn(release)
        server.binding.resolve = lambda: revit
        return revit

    try:
        for door, risks in sorted(limits.items()):
            call = getattr(server, door)
            # A release no card has: every tool of every door is on the wrong side of it.
            capability = next(c[0] for c in every if c[1] in risks and "2020" in c[2])
            after = str(int(max(y for c in every for y in c[2])) + 1)
            for release in ("2024", "", after):
                revit = bind(release)
                call(capability=capability)
                check(len(revit.asked) == 1, "%s on Revit %s: %s is sent as before" % (
                    door, release or "(not read)", capability))
            revit = bind("2019")
            said = str(call(capability=capability))
            check(not revit.asked and "%s needs Revit " % capability in said
                  and "this is Revit 2019. Nothing was sent." in said and "CS0117" not in said
                  and revit.closed == 1,
                  "%s on a release %s does not have: refused, nothing sent" % (door, capability))
            check(ended(said).startswith("NOT RUN"), "and its outcome is NOT RUN - %r" % ended(said))
        newer = [c for c in every if c[1] == "MODIFY" and c[2] and min(c[2]) > "2024"]
        check(len(newer) > 0, "%d tool(s) that change the model start after 2024" % len(newer))
        wrong = []
        for capability, _risk, years in newer:
            revit = bind("2024")
            said = str(server.revit_change(capability=capability))
            if revit.asked or "needs Revit %s or later" % min(years) not in said:
                wrong.append(capability)
        check(not wrong, "each of them is refused on 2024 by name%s"
              % ("" if not wrong else " - not: " + ", ".join(wrong)))

        ended_early = [c[0] for c in every if c[1] == "MODIFY" and c[2] and max(c[2]) < "2024"]
        for capability in ended_early:
            revit = bind("2024")
            said = str(server.revit_change(capability=capability))
            check(not revit.asked and "works on Revit " in said, "%s, which ended early, is refused on 2024" % capability)
            revit = bind(after)
            server.revit_change(capability=capability)
            check(len(revit.asked) == 1, "and sent on Revit %s, which no card speaks of" % after)

        print("3. Every step of a server job")
        later = newer[0][0]
        here = next(c[0] for c in every if c[1] == "MODIFY" and "2020" in c[2])
        revit = bind("2024")
        said = str(server._through(server.revit_change, origin="companion",
                                   steps=[(later, "", None)])(here, ""))
        check(not revit.asked and "%s, a step of this change, needs Revit" % later in said,
              "a step this Revit does not have stops the job before anything is sent")

        print("4. The card the run would read")
        card = server._cards_providing(later)[0]
        local = os.path.join(HOME, "local", card["name"])
        shutil.copytree(card["folder"], local)
        path = os.path.join(local, "fragment.yaml")
        text = io.open(path, encoding="utf-8").read()
        io.open(path, "w", encoding="utf-8", newline="").write(
            re.sub(r"^revit:.*$", 'revit: ["2024"]', text, flags=re.M))
        folder_of, path_of = bridge.card_folder, bridge.card_path
        bridge.card_folder = lambda under, name: local if name == card["name"] else folder_of(under, name)
        bridge.card_path = lambda root, name, *parts: (
            os.path.join(local, *parts) if name == card["name"] else path_of(root, name, *parts))
        try:
            revit = bind("2024")
            server.revit_change(capability=later)
            check(len(revit.asked) == 1, "a local copy made for 2024 is sent there")
        finally:
            bridge.card_folder, bridge.card_path = folder_of, path_of
    finally:
        server._front_refusal = real_front
        del server.binding.resolve


def main():
    words()
    try:
        import heron_mcp_server as server
    except (ImportError, SystemExit) as why:
        print("COULD NOT RUN parts 2 to 4 - the MCP server does not import here: %s" % why)
        return 1 if FAILURES else 3
    doors(server)
    print("")
    if FAILURES:
        print("%d FAILED" % len(FAILURES))
        return 1
    print("All of it holds. NONE OF THIS IS A RUN IN REVIT.")
    return 0


if __name__ == "__main__":
    try:
        code = main()
    finally:
        shutil.rmtree(HOME, ignore_errors=True)
    sys.exit(code)
