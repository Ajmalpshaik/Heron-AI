#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   5
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The session binding - one chat, one Revit. Runs without Revit.

This is the mechanism that stops Heron finishing a job in the wrong project,
so it is tested as four separate cases rather than one happy path. The table
comes from docs/25, and the distinction it turns on was found by running the
earlier system, not by reasoning about it:

    An assumption is not a choice.

    How it was bound   What changed            What must happen
    ----------------   --------------------    ------------------------------
    ASSUMED            a second Revit appears  ASK. They never chose this one
    ASSUMED            it closed               STOP. Article 12a (D-225)
    CHOSEN             more Revits appear      keep it. Do not nag
    CHOSEN             it closed               STOP. Never slide onto another

The last row is the dangerous one. A naive "sticky" binding re-runs discovery
when its session disappears and silently rebinds to whatever is left - and the
user's next command lands on someone else's model. Since 2026-12-03 the second
row stops the same way: the owner kept Article 12a over docs/25's old "quietly
take the remaining one" (row 5b-1157, issue #927, D-225).

    python tests/test_session_binding.py
"""

import io
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))

from heron_session import (SessionBinding, NotBound,
                           version_for_filter, NOTHING_CONNECTED)      # noqa: E402
import heron_bridge_client as bridge                   # noqa: E402


class FakeSession(object):
    """
    A connected Revit, without a Revit.

    It answers `info` because the picker now asks each session whether it is
    free or already held by another chat (Step 6's lease). `held_by_other`
    stages that answer. A fake that cannot answer what the real thing answers
    is not a fake, it is a different object.
    """

    def __init__(self, pid, revit_version, held_by_other=False):
        self.pid = pid
        self.revit_version = revit_version
        self.held_by_other = held_by_other

    def request(self, op, **kwargs):
        if op == "info":
            return {"ok": True, "inUse": self.held_by_other, "mine": False,
                    "leaseSecondsRemaining": 300 if self.held_by_other else 0}
        return {"ok": True}

    def close(self):
        pass


def stage(binding, sessions):
    """Replace what discovery sees, so the world can change between calls."""
    binding.sessions = lambda: (sessions, [], [])


def main():
    a = FakeSession(1111, "2024")
    b = FakeSession(2222, "2020")
    failures = []

    def check(condition, message):
        if condition:
            print("  PASS  %s" % message)
        else:
            failures.append(message)

    # --- refuses to guess ---------------------------------------------------
    binding = SessionBinding()
    stage(binding, [a, b])
    try:
        binding.resolve()
        failures.append("two connected and nothing chosen: it guessed instead of asking")
    except NotBound as unbound:
        text = str(unbound)
        check("not safe to guess" in text and "1)" in text and "2)" in text,
              "two connected, none chosen -> asks, with a numbered list")
        check("Nothing has been sent to Revit" in text,
              "the refusal says nothing was sent")

    # --- an explicit choice sticks -----------------------------------------
    chosen = binding.choose("1")
    check(chosen.pid == a.pid and binding.was_chosen,
          "choosing by number binds, and is recorded as a CHOICE")

    stage(binding, [a, b])
    check(binding.resolve().pid == a.pid,
          "CHOSEN + others still open -> keeps the choice, does not nag")

    # --- THE DANGEROUS ONE: chosen session closes ---------------------------
    stage(binding, [b])
    try:
        landed = binding.resolve()
        failures.append(
            "CHOSEN session closed and it slid onto Revit %s (session %s) - "
            "this is the wrong-model failure" % (landed.revit_version, landed.pid))
    except NotBound as unbound:
        text = str(unbound)
        check("has closed" in text and "stopped" in text,
              "CHOSEN session closes -> STOPS, never slides onto another model")
        check("Nothing has been sent to Revit" in text,
              "and says nothing was sent")

    # --- an assumption is not a choice --------------------------------------
    binding = SessionBinding()
    stage(binding, [a])
    check(binding.resolve().pid == a.pid and not binding.was_chosen,
          "one connected -> used without asking, recorded as ASSUMED")

    # ROW 5b-1157, D-225: Article 12a stands for an ASSUMED Revit too. This
    # used to bind the survivor without a word.
    stage(binding, [b])
    try:
        landed = binding.resolve()
        failures.append(
            "ASSUMED session closed and it slid onto Revit %s (session %s) without a word - "
            "Article 12a, row 5b-1157" % (landed.revit_version, landed.pid))
    except NotBound as unbound:
        text = str(unbound)
        check("has closed" in text and "stopped" in text and "Which one now?" in text,
              "ASSUMED session closes -> STOPS and asks which one now (Article 12a)")
        check("Nothing has been sent to Revit" in text and "1)" in text,
              "and lists the Revits still connected, saying nothing was sent")
        check(unbound.sessions == [b], "and hands the picker the live list")
    check(binding.pid is None,
          "and nothing stays bound until the modeller chooses")

    binding = SessionBinding()
    stage(binding, [a])
    binding.resolve()
    stage(binding, [a, b])
    try:
        binding.resolve()
        failures.append(
            "ASSUMED, then a second Revit appeared, and it kept using the first one silently - "
            "the exact bug this distinction exists to prevent")
    except NotBound as unbound:
        check("no longer safe to assume" in str(unbound),
              "ASSUMED + a second appears -> ASKS, because they never chose")

    # --- a number means the list it was read from ---------------------------
    # The list is built live, so a Revit opened or closed between the list and
    # the answer moved every number after it: "2" bound the wrong Revit.
    c = FakeSession(1500, "2025")
    for how in ("the picker", "revit_health's own list"):
        binding = SessionBinding()
        stage(binding, [a, b])
        if how == "the picker":
            binding.describe([a, b])
        else:
            binding.offered([a, b])
        stage(binding, [a, c, b])
        check(binding.choose("2").pid == b.pid,
              "%s: a third Revit opened in between - 2 is still the one shown as 2" % how)
        binding.offered([a, b])
        stage(binding, [b, c])
        binding.forget()
        try:
            landed = binding.choose("1")
            failures.append("%s: 1 had closed, and it bound session %s" % (how, landed.pid))
        except NotBound as unbound:
            check("has closed" in str(unbound) and "Nothing has been sent" in str(unbound)
                  and binding.pid is None,
                  "%s: the Revit shown as 1 has closed -> says so and binds nothing" % how)
        check(binding.choose("2").pid == c.pid,
              "%s: and the list given with that answer is the one the next number means" % how)
    binding = SessionBinding()
    stage(binding, [a, b])
    check(binding.choose("2").pid == b.pid, "a number before any list was shown reads the live one")

    # --- the picker tells the truth about other chats (Step 6's lease) ------
    binding = SessionBinding()
    stage(binding, [FakeSession(100, "2024"), FakeSession(200, "2020", held_by_other=True)])
    picker = binding.describe(binding.sessions()[0])
    check("(free)" in picker,
          "the picker marks a Revit nobody is using as (free)")
    check("in use by another chat" in picker,
          "and says plainly when another chat already holds one")

    # --- the picker names the project, not the process (row 5b-1132, D-225) -
    # mcp/README.md rule 4: the user never sees a process number. From the
    # same lease-exempt `info`; the number only tells two equal lines apart.
    class Named(FakeSession):
        def __init__(self, pid, revit_version, model):
            FakeSession.__init__(self, pid, revit_version)
            self.model = model

        def request(self, op, **kwargs):
            reply = FakeSession.request(self, op, **kwargs)
            if op == "info" and self.model is not None:
                reply["activeModel"] = self.model
            return reply

    binding = SessionBinding()
    picker = binding.describe([Named(63712, "2024", "Tower A"),
                               Named(24688, "2024", "Villa B")])
    check("1) Revit 2024 - Tower A" in picker and "2) Revit 2024 - Villa B" in picker,
          "each line names its Revit's project in front - %r" % picker)
    check("63712" not in picker and "24688" not in picker and "session" not in picker,
          "and no process number where the lines already differ - %r" % picker)
    picker = binding.describe([Named(63712, "2024", "Tower A"),
                               Named(24688, "2024", "Tower A"),
                               Named(11111, "2020", "Tower A")])
    check("Tower A, session 63712" in picker and "Tower A, session 24688" in picker,
          "two lines that would read the same are told apart by the session number - %r"
          % picker)
    check("11111" not in picker,
          "and only those two: the 2020 line reads differently already - %r" % picker)
    picker = binding.describe([Named(100, "2024", None)])
    check("Revit 2024 - no model named" in picker and "100" not in picker,
          "an add-in that names no model says so, never a guess - %r" % picker)

    # --- the availability phrase itself, all four states ---------------------
    class Reply(object):
        def __init__(self, payload):
            self.payload = payload
        def request(self, op, **kwargs):
            return self.payload

    check(bridge.availability(Reply({"ok": True, "inUse": False, "mine": False,
                                     "leaseSecondsRemaining": 0})) == "(free)",
          "nobody holding it reads as (free)")
    check("this chat" in bridge.availability(Reply({"ok": True, "inUse": True, "mine": True,
                                                    "leaseSecondsRemaining": 120})),
          "held by me is said differently from held by someone else")
    check("another chat" in bridge.availability(Reply({"ok": True, "inUse": True, "mine": False,
                                                       "leaseSecondsRemaining": 120})),
          "held by another chat says so, with roughly how long is left")
    check(bridge.availability(Reply({"ok": True})) == "(availability unknown)",
          "an older add-in that cannot report it says UNKNOWN, never (free)")
    # ROW 5b-1838: while another chat's job waits for the modeller - the Keep
    # or Discard box, the delete box, a pick - the lease cannot lapse, and
    # leaseSecondsRemaining says the least it can then last. The column said
    # "~5 min left" for as long as the box stayed open; it says what holds it.
    waiting = bridge.availability(Reply({"ok": True, "inUse": True, "mine": False,
                                         "leaseSecondsRemaining": 300,
                                         "leaseWaitingForModeller": True}))
    check("another chat" in waiting and "waiting for an answer in Revit" in waiting
          and "min left" not in waiting,
          "another chat's job waiting for the modeller says so, not a time - %r" % waiting)
    check("min left" in bridge.availability(Reply({"ok": True, "inUse": True, "mine": False,
                                                   "leaseSecondsRemaining": 120,
                                                   "leaseWaitingForModeller": False})),
          "a lease nobody waits on still says roughly how long is left")
    check("this chat" in bridge.availability(Reply({"ok": True, "inUse": True, "mine": True,
                                                    "leaseSecondsRemaining": 300,
                                                    "leaseWaitingForModeller": True})),
          "this chat's own wait is still this chat's")

    # --- and the MODEL in front, held by another chat (row 5b-1645, D-141) ---
    # The lease is per person and the hold per chat, so a free lease said
    # "(free)" of a Revit whose model in front another chat held, and the next
    # request was refused. From the same lease-exempt `info`.
    free_lease = {"ok": True, "inUse": False, "mine": False, "leaseSecondsRemaining": 0}
    held = bridge.availability(Reply(dict(free_lease, activeModelHeld=True,
                                          activeModelMine=False,
                                          activeModelHoldSecondsRemaining=130)))
    check("another chat" in held and "model in front" in held and "~3 min" in held,
          "a free lease with the model in front held by another chat says so, and for how "
          "long - %r" % held)
    mine_lease = {"ok": True, "inUse": True, "mine": True, "leaseSecondsRemaining": 200}
    check("another chat" in bridge.availability(Reply(dict(
              mine_lease, activeModelHeld=True, activeModelMine=False,
              activeModelHoldSecondsRemaining=60))),
          "so does a lease this person holds - two of the owner's own chats share it")
    check(bridge.availability(Reply(dict(free_lease, activeModelHeld=True, activeModelMine=True,
                                         activeModelHoldSecondsRemaining=60)))
          == "(in use by this chat)",
          "the model in front held by THIS chat says so")
    check(bridge.availability(Reply(dict(free_lease, activeModelHeld=False,
                                         activeModelMine=False,
                                         activeModelHoldSecondsRemaining=0))) == "(free)",
          "a free lease and a free model read (free)")
    check(bridge.availability(Reply(dict(free_lease))) == "(free)",
          "an add-in that does not say who holds the model leaves the lease's own word")
    check("another chat" in bridge.availability(Reply({
              "ok": True, "inUse": True, "mine": False, "leaseSecondsRemaining": 120,
              "activeModelHeld": False})),
          "and another person's lease is still said, whatever the hold")

    # --- which model a free session has in front (5b-1470 c, issue #799) -----
    # From the same lease-exempt `info`: a title only, so naming it claims
    # nothing. An add-in from before the field sends none.
    named = getattr(bridge, "open_model_named", None)
    check(named is not None, "the client can ask which model a session has in front")
    if named is not None:
        check(named(Reply({"ok": True, "inUse": False, "activeModel": "Test for Issue"}))
              == "Test for Issue",
              "a free session's info names the model in front")
        check(named(Reply({"ok": True, "inUse": False})) is None
              and named(Reply({"ok": True, "activeModel": None})) is None
              and named(Reply({"ok": True, "activeModel": "  "})) is None,
              "no title, an empty one or an older add-in names nothing - never a guess")
        check(named(Reply({"ok": False, "activeModel": "X"})) is None,
              "and a failed info names nothing")

    # --- nothing connected --------------------------------------------------
    binding = SessionBinding()
    stage(binding, [])
    try:
        binding.resolve()
        failures.append("nothing connected: it returned a session anyway")
    except NotBound as unbound:
        check("No Revit is connected" in str(unbound),
              "nothing connected -> says so, and which button to press")

    print()
    print("6. the version wall says WHICH case, and never slides")
    # FRAGMENT-ISSUES row 130: a modeller with two Revits open was told none
    # was connected, because `_revit_version` returned (None, None) for
    # "nothing connected" AND for "several connected, none chosen", and its
    # caller printed the first sentence for both. Measured with sessions
    # 20472 and 36908 live.
    #
    # THIS IS TESTED HERE AND NOT BESIDE ITS CALLER because heron_session
    # imports no MCP SDK - CI cannot import heron_mcp_server at all, so a
    # test living there would never run on the machine that matters.
    a, b = FakeSession(20472, "2020"), FakeSession(36908, "2024")

    release, how = version_for_filter([], None, False)
    check(release is None and how == NOTHING_CONNECTED,
          "nothing connected -> no release, and it says so")

    release, how = version_for_filter([a, b], None, False)
    check(release is None and "2 Revits are connected" in how
          and "none has been chosen" in how,
          "two connected and none chosen -> a DIFFERENT sentence, with the "
          "count in it: %r" % how)
    check(how != NOTHING_CONNECTED,
          "and it is never the nothing-connected one, which is row 130")

    release, how = version_for_filter([a, b], 36908, True)
    check(release == "2024" and how == "chosen",
          "a chosen session decides the release, and says it was chosen")
    release, how = version_for_filter([a, b], 36908, False)
    check(release == "2024" and how == "assumed, not chosen",
          "and an assumption is still named as one")

    release, how = version_for_filter([a], None, False)
    check(release == "2020" and how == "the only Revit connected",
          "one connected -> used, and named as the assumption it is")

    # THE DANGEROUS ROW OF THIS FILE'S OWN TABLE, at the version wall.
    # CHOSEN + it closed -> STOP. Never slide onto another. The old code
    # slid: with the chosen session gone and one other live, it returned
    # THAT one's release as "the only Revit connected".
    release, how = version_for_filter([a], 36908, True)
    check(release is None and "you chose" in how and "has closed" in how,
          "a CHOSEN Revit that has closed stops the wall rather than "
          "sliding onto the survivor: %r" % how)
    check(release != "2020",
          "and the survivor's release is NOT used - that is the slide")

    # ASSUMED + it closed -> STOP too since 2026-12-03 (row 5b-1157, D-225):
    # resolve() stops and asks, so the wall must not take the survivor's
    # release either. It still says which case, not the chosen one's words.
    release, how = version_for_filter([a], 36908, False)
    check(release is None and "has closed" in how and "you chose" not in how,
          "an ASSUMED session that closed stops the wall too, and says it was "
          "this chat's, not chosen: %r" % how)
    check(release != "2020",
          "and the survivor's release is NOT used")

    print()
    print("7. EVERY refusal says nothing was sent, including the three that did not")
    # The module docstring says "Every refusal says 'nothing has been sent to
    # Revit' in as many words", and gives the reason: the user's first thought
    # on any refusal is "did it half-do something?". Three of them - no Revit,
    # bridge still starting, protocol mismatch - did not, and the last two are
    # the ones where it reads least obvious: a Revit is plainly THERE.
    # FRAGMENT-ISSUES section 5b, row 36.
    import heron_session as SESSION
    for label, args in (("nothing connected", (False, False)),
                        ("a bridge still starting", (True, False)),
                        ("a protocol mismatch", (False, True))):
        said = SESSION._nothing_connected(*args)
        check("othing has been sent to Revit" in said,
              "%s -> says nothing was sent" % label)

    # AND THE THREE CALLS ABOVE ARE ALL OF THEM. Counting the sentence in the
    # source would be the obvious check and it is the wrong one: two of these
    # messages are built from a pair of adjacent string literals, so the
    # phrase is not contiguous in the file even though it is in the answer.
    # Counting the RETURNS instead is what makes "every branch" true - a
    # fourth added later fails this and has to be covered above.
    source = io.open(os.path.join(ROOT, "mcp", "server", "heron_session.py"),
                     encoding="utf-8").read()
    body = source[source.index("def _nothing_connected"):]
    body = body[:body.index("\n\n\n")] if "\n\n\n" in body else body
    returns = body.count("return (")
    check(returns == 3,
          "_nothing_connected has exactly the three branches checked above "
          "(%d)" % returns)

    print()
    if failures:
        print("FAILED")
        for f in failures:
            print("  - %s" % f)
        return 1

    print("Step 5 PASSED - one chat, one Revit, and it fails closed.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
