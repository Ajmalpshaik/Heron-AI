#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   6
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The Admin and Publish switches, on every path that can send a fragment - D-106.

    python tests/test_admin_publish.py

WHAT CHANGED, AND WHY IT NEEDS THIS MANY CHECKS
-----------------------------------------------
Until 2026-09-28 every fragment declared PUBLISH or ADMIN was refused by the
client and could not have been let through by the add-in: the only operation
that ran a changing fragment was `run_fragment_write`, declared Modify. On that
day it refused ADD_PROJECT_PARAMETER when the owner asked for two project
parameters, and he decided both levels become reachable ONLY through a switch
he turns on himself in Revit, beside Changes.

So one operation per level now exists in the add-in, the client picks it from
the fragment's OWN card, and the add-in decides by the switch. That is five
places that have to agree - the add-in's registry, its gate, the client, the
MCP tool and the ribbon - and one guard that must NOT move: a batch walking
the library alphabetically never reaches `export-*`.

WHAT THIS PROVES, AND WHAT IT CANNOT
------------------------------------
The CLIENT is driven for real, through a fake Revit that records which
operation each run was sent as - so "an ADMIN fragment goes as
run_fragment_admin" is observed, not read. The switch LOGIC is run in C# by
tests/Heron.Kernel.TestHost section 8, every combination of the three. The
add-in's gate, the MCP tool and the ribbon are read as TEXT, because running
them needs Revit and the MCP SDK - that half is NEEDS-CHECKING group BF, on
the owner's PC.

SECTION 7 IS ARTICLE 11 ON THE SAME PATH (D-117). The fake Revit also writes
down what each run carried, so "no DRAFT is sent to be KEPT" is observed over
every write fragment in the library, and so is the other half: a DRAFT run
WITHOUT --apply is still sent, rolled back, because that is how one is proved.
"""

import contextlib
import io
import json
import os
import re
import shutil
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FRAGMENTS = os.path.join(ROOT, "brain", "fragments")
ADDIN = os.path.join(ROOT, "revit", "Heron.Revit.Addin")
REGISTRY_CS = os.path.join(ROOT, "platform", "Heron.Core", "HeronOperationRegistry.cs")
CONFIG_CS = os.path.join(ROOT, "platform", "Heron.Core", "HeronConfig.cs")

# The client reads heron.config for its timeouts. Point it at a file that is
# not there, so the owner's own settings are neither read nor needed.
_SCRATCH = tempfile.mkdtemp(prefix="heron-switches-")
os.environ["HERON_CONFIG"] = os.path.join(_SCRATCH, "heron.config")

sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))

import heron_bridge_client as CLIENT                          # noqa: E402
import heron_config as CONFIG                                  # noqa: E402
import heron_failure as FAILURE                                # noqa: E402
import heron_tools as TOOLS                                    # noqa: E402

FAILURES = []


def check(condition, what):
    print("  %s  %s" % ("ok  " if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def read(path):
    try:
        return io.open(path, encoding="utf-8").read()
    except (IOError, OSError):
        return ""


def server_text():
    """The MCP server's source, every file heron_tools lists - or "", as read() gives."""
    try:
        return TOOLS.server_text()
    except (IOError, OSError):
        return ""


def card_risk(name):
    return CLIENT.fragment_risk(os.path.join(FRAGMENTS, name, "fragment.yaml"))


def library():
    """Every fragment folder with a card, in the order a batch walks them."""
    return [n for n in sorted(os.listdir(FRAGMENTS))
            if os.path.isfile(os.path.join(FRAGMENTS, n, "fragment.yaml"))]


def refusal_of(name, switched):
    """risk_refusal, asked the new way - or a failure, never a traceback.

    ASK BEFORE CALLING (heron-ship 2a): on the code as it stood there is no
    `switched` argument, and a TypeError here would replace every failure
    below with one traceback.
    """
    try:
        return CLIENT.risk_refusal(ROOT, name, switched=switched), True
    except TypeError:
        return CLIENT.risk_refusal(ROOT, name), False


class FakeBridge(object):
    """A Revit that answers every request and writes down what it was sent -
    the operation in `sent`, and what the run carried in `args`, so a check
    can say WHICH fragment went and whether it went to be kept."""

    revit_version = "2024"
    pid = 4242

    def __init__(self):
        self.sent = []
        self.args = []

    def request(self, op, **kwargs):
        self.sent.append(op)
        self.args.append(dict(kwargs.get("op_args") or {}))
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
    """The client with a pipe that is a list, and its output kept.

    `refuse_off_windows` is stood in for because this is about which
    operation is SENT, and the platform check is its own suite's business.
    `discover` hands back one fake Revit and counts how often it was asked -
    a run refused before anything was sent must never have asked at all.
    """
    bridge = FakeBridge()
    asked = {"discover": 0}

    def discover(prune=True):
        asked["discover"] += 1
        return [bridge], [], [], []

    saved = (CLIENT.refuse_off_windows, CLIENT.discover, CLIENT._prompt)
    CLIENT.refuse_off_windows = lambda: False
    CLIENT.discover = discover
    CLIENT._prompt = lambda: ""
    out = io.StringIO()
    try:
        with contextlib.redirect_stdout(out):
            yield bridge, asked, out
    finally:
        CLIENT.refuse_off_windows, CLIENT.discover, CLIENT._prompt = saved


def first_with(risk):
    for name in library():
        if card_risk(name) == risk:
            return name
    return None


def current(found):
    """Whether proof_status's answer is a proof that still stands."""
    return (found is not None and found.get("status") in ("PROVEN", "PRODUCTION")
            and not found.get("stale"))


def article_11(names):
    """Section 7 - a fragment no current proof stands behind is never sent to
    be KEPT (Constitution Article 11, D-117)."""
    print()
    print("7. Article 11: what no current proof stands behind is never sent to be kept")

    # ASK BEFORE CALLING (heron-ship 2a). On the code as it stood neither
    # exists, and the stand-ins make every check below FAIL rather than crash.
    proof_of = getattr(CLIENT, "proof_of", None)
    refusal = getattr(CLIENT, "unproven_refusal", None)
    check(proof_of is not None and refusal is not None,
          "the client has proof_of and unproven_refusal to ask")
    if proof_of is None:
        proof_of = lambda name: None                                   # noqa: E731
    if refusal is None:
        refusal = lambda what, found: None                             # noqa: E731

    for found, why in (({"status": "DRAFT", "stale": False}, "a DRAFT"),
                       ({"status": "PROVEN", "stale": True, "date": "2026-09-01"},
                        "a PROVEN one whose code moved after its proof"),
                       ({"status": None, "stale": False}, "one with no status at all"),
                       (None, "one whose status could not be read")):
        said = refusal("SOME_CAPABILITY", found) or ""
        check("SOME_CAPABILITY" in said and "Nothing was sent to Revit" in said,
              "%s is refused, by name, saying nothing was sent" % why)
    stale = refusal("SOME_CAPABILITY", {"status": "PROVEN", "stale": True,
                                        "date": "2026-09-01"}) or ""
    check("D-30" in stale and "2026-09-01" in stale,
          "and a stale one names D-30 and the date of the proof that no longer holds")
    check(refusal("X", {"status": "PROVEN", "stale": False}) is None
          and refusal("X", {"status": "PRODUCTION", "stale": False}) is None,
          "a current PROVEN or PRODUCTION proof is let through")

    # THE REFUSAL NAMES WHAT COMES NEXT, AND ONLY WHAT EXISTS. It ended "it is
    # proved first on a test model ... and then it can be asked for again",
    # which told a chat neither that proving is not a chat's to do nor that a
    # DRAFT has one run behind Revit's Keep or Discard box (D-119).
    #
    # AND THE ONE TRY IS OFFERED ONLY TO A CARD try-once WILL TAKE (review,
    # 2026-11-11). It was offered to every DRAFT, and `cmd_try_once` refuses
    # anything but a card declared MODIFY - so for a DRAFT declared ADMIN,
    # PUBLISH or EXECUTE the step the refusal named was itself a refusal. The
    # card's risk travels in what proof_of answers, and the refusal states it.
    once_risk = getattr(CLIENT, "ONCE_RISK", None)
    check(once_risk == "MODIFY",
          "the client names the one risk a DRAFT's single run is open to (ONCE_RISK)")

    def drafted(risk):
        found = {"status": "DRAFT", "stale": False}
        if risk is not None:
            found["risk"] = risk
        return refusal("SOME_CAPABILITY", found) or ""

    draft = drafted("MODIFY")
    check("try-once" in draft and "D-119" in draft and "Keep or Discard" in draft,
          "a DRAFT declared MODIFY: the refusal names its one try, behind "
          "Revit's Keep or Discard box (D-119)")
    check(callable(getattr(CLIENT, "cmd_try_once", None)),
          "and that run exists: the client has the try-once command it names")
    check("D-122" in draft and "declared MODIFY" in draft,
          "it states the card's risk, and that the try is started only when "
          "the modeller asks (D-122)")
    for risk in ("ADMIN", "PUBLISH", "EXECUTE"):
        said = drafted(risk)
        check("try-once" not in said and "one try" not in said
              and "declared %s" % risk in said
              and "proved first on a test model" in said,
              "a DRAFT declared %s: the refusal states its risk, offers no try "
              "that try-once would refuse, and says it is proved first" % risk)
    unsaid = drafted(None)
    check("try-once" not in unsaid and "proved first on a test model" in unsaid,
          "a DRAFT whose risk was not handed over is offered no try either")
    # OVER THE LIBRARY: what proof_of answers carries each card's own risk,
    # and the try is named for exactly the DRAFTs try-once takes.
    drafts = [n for n in names if (proof_of(n) or {}).get("status") == "DRAFT"]
    carried = [n for n in drafts
               if ((proof_of(n) or {}).get("risk") or "") != (card_risk(n) or "").upper()]
    check(bool(drafts) and not carried,
          "proof_of carries every DRAFT card's own declared risk (%d) - not: %s"
          % (len(drafts), carried[:5]))
    offered = set(n for n in drafts if "try-once" in (refusal(n, proof_of(n)) or ""))
    taken = set(n for n in drafts if card_risk(n) == "MODIFY")
    others = [n for n in drafts if n not in taken
              and card_risk(n) not in ("READ", "ANALYZE")]
    check(bool(taken) and bool(others) and offered == taken,
          "over the library the try is offered to exactly the DRAFTs declared "
          "MODIFY (%d) and to none of the other DRAFT writers (%d) - wrongly "
          "offered: %s, wrongly withheld: %s"
          % (len(taken), len(others), sorted(offered - taken)[:5],
             sorted(taken - offered)[:5]))
    for said, why in ((draft, "a DRAFT's"), (stale, "a stale proof's")):
        check("command line" in said and "not a tool a chat has" in said,
              "%s refusal says proving is done from Heron's command line, not "
              "by a tool a chat has" % why)
        named = set(re.findall(r"\b(?:revit|heron)_[a-z_]+\b", said))
        check(named <= set(TOOLS.TOOLS),
              "and %s refusal names no tool the registry does not hold - named %s"
              % (why, ", ".join(sorted(named)) or "none"))
    check("try-once" not in stale and "no one try" in stale,
          "a stale proof's refusal offers no one try - that run takes a DRAFT alone")
    other = refusal("SOME_CAPABILITY", {"status": None, "stale": False}) or ""
    check("try-once" not in other,
          "nor does one with no status at all")

    # OVER THE WHOLE LIBRARY, through the fake Revit: every write fragment,
    # asked for with --write --apply, and what reached Revit to be KEPT read
    # back off the fake's own record.
    writers = [n for n in names if card_risk(n) not in ("READ", "ANALYZE")]
    standing = set(n for n in writers if current(proof_of(n)))
    # A CARD THAT DOES NOT CLAIM THE FAKE'S RELEASE IS REFUSED BEFORE THIS
    # QUESTION IS ASKED (row 5b-2218), standing proof or not - so it is not
    # expected to reach Revit. Derived from each card's own `revit:` list.
    standing = set(n for n in standing
                   if not CLIENT.excluded_release_refusal(ROOT, n, FakeBridge.revit_version))
    with fake_revit() as (bridge, asked, out):
        for name in writers:
            CLIENT.cmd_fragment(name, writing=True, apply_it=True)
    kept = [a.get("name") for a in bridge.args if a.get("apply") == "true"]
    check(len(standing) > 0 and len(standing) < len(writers),
          "the library has write fragments on both sides - %d of %d with a proof "
          "that stands (derived, not typed)" % (len(standing), len(writers)))
    check(set(kept) == standing and len(kept) == len(standing),
          "with --apply, exactly those were sent to be kept, each once - sent "
          "without a standing proof: %r, standing and not sent: %r"
          % (sorted(set(kept) - standing)[:5], sorted(standing - set(kept))[:5]))
    drafts = [n for n in kept if (proof_of(n) or {}).get("status") == "DRAFT"]
    check(not drafts, "and not one DRAFT reached Revit to be kept - sent: %r" % drafts[:5])

    pure = [n for n in writers if card_risk(n) == "MODIFY"
            and (proof_of(n) or {}).get("status") == "DRAFT"
            and not (proof_of(n) or {}).get("stale")]
    draft_one = pure[0] if pure else None
    check(draft_one is not None, "the library has a never-proved MODIFY DRAFT to try")
    with fake_revit() as (bridge, asked, out):
        code = CLIENT.cmd_fragment(draft_one or "", writing=True, apply_it=True)
    check(code == 2 and asked["discover"] == 0 and not bridge.sent,
          "`fragment %s --write --apply` is refused before Revit is asked anything"
          % draft_one)
    check("DRAFT" in out.getvalue() and "Article 11" in out.getvalue()
          and "Without --apply it still runs" in out.getvalue(),
          "and says it is DRAFT, under Article 11, and that a rolled-back run is "
          "still open to it")
    with fake_revit() as (bridge, asked, out):
        code = CLIENT.cmd_fragment(draft_one or "", writing=True)
    check(code == 0 and bridge.sent == ["run_fragment_write"]
          and not any(a.get("apply") for a in bridge.args),
          "without --apply the same DRAFT is still sent, to be rolled back - which "
          "is how a DRAFT is proved at all (D-55)")

    # AN EXECUTE CARD IS NOT SENT TO --write BY THE LINE AFTER ITS REFUSAL
    # (row 5b-2175). That line said "Without --apply it still runs, and is
    # rolled back" for every card; ACTIVATE_DOCUMENT, done that way, failed
    # inside the TransactionGroup ("The active document is currently
    # modifiable."), and the run that proved it - `validate` with no --write -
    # is not rolled back. The card is read as DRAFT IN MEMORY, so the check
    # holds whatever the library's EXECUTE cards are proved to today.
    executes = [n for n in writers if card_risk(n) == "EXECUTE"]
    check(bool(executes), "the library has an EXECUTE card to refuse")
    for name in executes[:1]:
        saved = CLIENT.proof_of
        CLIENT.proof_of = lambda what, saved=saved: dict(
            saved(what) or {}, status="DRAFT", stale=False)
        try:
            with fake_revit() as (bridge, asked, out):
                code = CLIENT.cmd_fragment(name, writing=True, apply_it=True)
        finally:
            CLIENT.proof_of = saved
        said = out.getvalue()
        check(code == 2 and not bridge.sent and asked["discover"] == 0,
              "`fragment %s --write --apply` (EXECUTE, read as DRAFT) is refused "
              "before Revit is asked anything" % name)
        check("rolled back - which is how" not in said
              and "Without --apply it still runs" not in said,
              "and the line after it does not say a run without --apply is rolled "
              "back - an EXECUTE card cannot be proved that way")
        check(("validate %s" % name) in said and "no --write" in said
              and "NOT rolled back" in said,
              "it names `validate %s` with no --write, and says that run is not "
              "rolled back" % name)
    with fake_revit() as (bridge, asked, out):
        CLIENT.cmd_fragment(draft_one or "", writing=True, apply_it=True)
    check("validate %s" % draft_one not in out.getvalue()
          and "no --write" not in out.getvalue(),
          "while a MODIFY DRAFT's refusal keeps its own line, naming no run "
          "without --write")

    proven_one = sorted(standing)[0] if standing else None
    for made, why, word in ((lambda found: dict(found or {}, stale=True),
                             "with its proof made stale", "D-30"),
                            (lambda found: None,
                             "whose status cannot be read", "could not be read")):
        saved = CLIENT.proof_of if hasattr(CLIENT, "proof_of") else None
        CLIENT.proof_of = lambda name, made=made, saved=saved: made(
            saved(name) if saved else None)
        try:
            with fake_revit() as (bridge, asked, out):
                code = CLIENT.cmd_fragment(proven_one or "", writing=True, apply_it=True)
        finally:
            CLIENT.proof_of = saved
        check(code == 2 and not bridge.sent and word in out.getvalue(),
              "a PROVEN fragment (%s) %s is refused, saying so" % (proven_one, why))


def no_proof_at_all(names):
    """Section 7b - a card that SAYS proven and records no proof (row 5b-1154).

    `proof_is_stale` answered "not stale" for a card with no proof at all, and
    `proof_status` asked it only when there was one - so a card edited to
    `heron-status: PROVEN` with its `proof:` block gone read as PROVEN and
    fresh, and D-117's gate let its change be KEPT. `validate` catches such a
    card when it is committed; the gate at run time never asks `validate`.

    The card is a real one whose proof stands, read with the reader's own
    `load` and edited IN MEMORY as it is handed over - nothing on disk is
    touched, and the last check reads it back as it was. The Revit is the
    fake, so on the code as it stood the kept change reaches a list.
    """
    print()
    print("7b. A card that says PROVEN and records no proof is not sent to be kept "
          "(row 5b-1154)")
    proof_of = getattr(CLIENT, "proof_of", None) or (lambda name: None)
    refusal = getattr(CLIENT, "unproven_refusal", None) or (lambda what, found: None)

    said = refusal("SOME_CAPABILITY", {"status": "PROVEN", "stale": True, "proof": False}) or ""
    check("SOME_CAPABILITY" in said and "no proof" in said and "D-30" in said
          and "Nothing was sent to Revit" in said,
          "the refusal for a PROVEN card with no proof says so, names D-30, and "
          "says nothing was sent")
    check("changed since" not in said,
          "and does not say its code changed since a proof it never had")

    proven_one = next((n for n in names if card_risk(n) == "MODIFY"
                       and current(proof_of(n))), None)
    check(proven_one is not None, "the library has a MODIFY fragment whose proof stands")
    if proven_one is None:
        return

    sys.path.insert(0, os.path.join(ROOT, "brain"))
    import heron_fragment as FRAGMENT
    real_load = FRAGMENT.load

    def gone(data):
        data.pop("proof", None)

    def empty(data):
        data["proof"] = {}

    def a_sentence(data):
        data["proof"] = "it worked"

    for edit, how in ((gone, "its `proof:` block taken out"),
                      (empty, "an empty `proof:`"),
                      (a_sentence, "a `proof:` that is a sentence, not a mapping")):
        def edited(folder, *args, **kwargs):
            frag = real_load(folder, *args, **kwargs)
            edit(frag.data)
            return frag

        FRAGMENT.load = edited
        try:
            found = proof_of(proven_one) or {}
            with fake_revit() as (bridge, asked, out):
                code = CLIENT.cmd_fragment(proven_one, writing=True, apply_it=True)
        finally:
            FRAGMENT.load = real_load
        check(found.get("status") in ("PROVEN", "PRODUCTION") and found.get("stale") is True,
              "%s with %s still says %s, and reads as STALE (stale=%r)"
              % (proven_one, how, found.get("status"), found.get("stale")))
        check(found.get("proof") is False, "and as having no proof recorded")
        check(not current(found), "so no current proof stands behind it")
        kept = [a.get("name") for a in bridge.args if a.get("apply") == "true"]
        check(code == 2 and not bridge.sent and not kept and asked["discover"] == 0,
              "`fragment --write --apply` is refused before Revit is asked anything "
              "(exit %s, sent %r)" % (code, bridge.sent))
        check("no proof" in out.getvalue() and "Nothing was sent to Revit" in out.getvalue(),
              "and the refusal says no proof is recorded, and that nothing was sent")

    check(current(proof_of(proven_one)),
          "the card itself was never touched: read again, its proof still stands")


def held_on_purpose(names):
    """Section 7c - a card HELD at DRAFT on purpose is refused in words that
    say so, and never in words saying no proof stands behind it (row 5b-1960,
    issue #1209).

    A held card carries `proof-held:` - the reason it waits, which
    tools/check-signatures.py already reads as a deliberate hold. The refusal
    was chosen by `heron-status` alone and said "no recorded proof stands
    behind its code" and "it is proved first on a test model" - untrue of a
    card whose proof still matches its code and waits only for the run its
    hold names. Whether a held card should be refused at all is the owner's
    question, not this fix: it is still refused here, in true words.

    The card is a real one whose proof stands, edited IN MEMORY to DRAFT with
    a hold, as 7b does - nothing on disk is touched.
    """
    print()
    print("7c. A card held at DRAFT on purpose is refused as held, quoting its reason "
          "(row 5b-1960)")
    proof_of = getattr(CLIENT, "proof_of", None) or (lambda name: None)
    refusal = getattr(CLIENT, "unproven_refusal", None) or (lambda what, found: None)
    why = ("waiting on NEEDS-CHECKING Group PJ - its one run on Revit 2024, "
           "against the original's box")

    def held(**more):
        found = {"status": "DRAFT", "stale": False, "proof": True,
                 "date": "2026-11-02", "risk": "MODIFY", "proof_held": why}
        found.update(more)
        return refusal("SOME_CAPABILITY", found) or ""

    standing = held()
    check("SOME_CAPABILITY" in standing and "Nothing was sent to Revit" in standing,
          "a held DRAFT is still refused, by name, saying nothing was sent")
    check("held" in standing and why in standing,
          "the refusal says it is held, and quotes the card's own reason")
    check("no recorded proof stands behind" not in standing
          and "proved first on a test model" not in standing,
          "and never says no proof stands behind its code, nor that it is proved "
          "first - its proof stands")
    check("still matches its code" in standing and "2026-11-02" in standing,
          "it says its recorded proof, and that proof's date, still match its code")
    check("Article 11" in standing and "D-117" in standing,
          "and why it is refused all the same: a change is kept only from a PROVEN "
          "card (D-117, Article 11)")
    check("try-once" in standing and "D-119" in standing,
          "a held DRAFT declared MODIFY is still a DRAFT: its one try is named")

    moved = held(stale=True)
    check(why in moved and "D-30" in moved and "still matches" not in moved,
          "a held card whose code moved after its proof says that proof no longer "
          "describes it (D-30), and not that it still matches")
    never = held(proof=False, date=None)
    check(why in never and "No proof is recorded" in never
          and "still matches" not in never,
          "a held card with no proof recorded says so, plainly")
    spread = held(proof_held="  waiting on\n  the second route  ")
    check('"waiting on the second route"' in spread,
          "a reason folded over lines in the card is quoted as one sentence")

    plain = refusal("SOME_CAPABILITY", {"status": "DRAFT", "stale": False,
                                        "risk": "MODIFY"}) or ""
    check("held" not in plain and "no recorded proof stands behind its code" in plain,
          "a DRAFT with no hold reads as it did")
    retired = refusal("SOME_CAPABILITY", {"status": "DEPRECATED", "stale": False,
                                          "risk": "MODIFY", "proof_held": why}) or ""
    check(why not in retired and "DEPRECATED" in retired,
          "a hold on a retired card is history, not why it is refused - not quoted")

    # WHAT proof_of ANSWERS CARRIES THE HOLD - read from the card, not typed.
    proven_one = next((n for n in names if card_risk(n) == "MODIFY"
                       and current(proof_of(n))), None)
    check(proven_one is not None, "the library has a MODIFY fragment whose proof stands")
    if proven_one is None:
        return
    check((proof_of(proven_one) or {}).get("proof_held", "absent") is None,
          "a card with no hold is read with proof_held None - found %r"
          % (proof_of(proven_one) or {}).get("proof_held", "absent"))

    sys.path.insert(0, os.path.join(ROOT, "brain"))
    import heron_fragment as FRAGMENT
    real_load = FRAGMENT.load

    def edited(folder, *args, **kwargs):
        frag = real_load(folder, *args, **kwargs)
        frag.data["heron-status"] = "DRAFT"
        frag.data["proof-held"] = why + "\n"
        return frag

    FRAGMENT.load = edited
    try:
        found = proof_of(proven_one) or {}
        with fake_revit() as (bridge, asked, out):
            code = CLIENT.cmd_fragment(proven_one, writing=True, apply_it=True)
    finally:
        FRAGMENT.load = real_load
    check(found.get("status") == "DRAFT" and found.get("stale") is False
          and found.get("proof_held") == why,
          "proof_of reads the card's hold, and its proof as standing - found %r"
          % ({k: found.get(k) for k in ("status", "stale", "proof_held")},))
    kept = [a.get("name") for a in bridge.args if a.get("apply") == "true"]
    check(code == 2 and not bridge.sent and not kept,
          "`fragment --write --apply` is still refused before Revit is asked "
          "(exit %s, sent %r)" % (code, bridge.sent))
    check("held" in out.getvalue() and why in out.getvalue()
          and "no recorded proof stands behind" not in out.getvalue(),
          "and the refusal it prints says held, with the reason")
    check(current(proof_of(proven_one)),
          "the card itself was never touched: read again, its proof still stands")


def outside_verdict():
    """Row 5b-1594 (the owner's "yes", 2026-11-19): a Publish, an Admin or a
    no-transaction run sent without apply is not told "NOTHING WAS KEPT".

    The add-in's verdict is read as TEXT - it needs Revit to run - and the run
    record's words are run here on the real module. Its Revit run is owed in
    NEEDS-CHECKING Group OP."""
    print()
    print("A rollback that cannot take a Publish, Admin or no-transaction job back "
          "says so (row 5b-1594)")
    raw = read(os.path.join(ROOT, "revit", "Heron.Revit.Addin", "RevitFragment.cs"))
    joined = re.sub(r'"\s*\+\s*"', "", raw)          # a sentence's pieces, joined
    which = raw[raw.find("var outsideTheGroup = "):raw.find("var nothingToAsk = false;")]
    check('"run_fragment_publish"' in raw[raw.find("var sendsOut = "):raw.find("var outsideTheGroup = ")]
          and "sendsOut ? \"a Publish job\"" in which
          and '"run_fragment_admin"' in which and "wantsNoTransaction ?" in which,
          "the add-in names what a rollback cannot take back: a Publish run, an Admin run, "
          "and a card declaring noTransactionOpen")
    check(re.search(r"WithVerdict\([^;]*described,\s*outsideTheGroup\)", raw) is not None,
          "and hands it to the verdict")
    verdict = raw[raw.find("private static string WithVerdict("):]
    verdict = verdict[:verdict.find("private static ", 10)]
    outside = verdict.find("else if (held && outsideTheGroup != null)")
    plain = verdict.find("else if (held)\n")
    check(0 <= outside < plain,
          "its own branch, taken before the plain rollback's")
    branch = re.sub(r'"\s*\+\s*"', "", verdict[outside:plain]) if 0 <= outside < plain else ""
    check("A ROLLBACK CANNOT TAKE ALL OF THIS BACK" in branch and "STILL STANDS" in branch,
          "which says a rollback cannot take it all back, and that what it did outside "
          "the group still stands")
    check("NOTHING WAS KEPT" not in branch and "Send it again with apply to keep it" not in branch
          and "Do not send it again with apply" in branch,
          "and never NOTHING WAS KEPT, nor 'send it again with apply' - that would do the "
          "outside part twice")
    check('kind = "rolledBack";' in branch,
          "the group's own facts stand: verdictKind rolledBack, so a proof still reads a "
          "rolled-back run (D-55) and nothing it left is carried on")
    check('Json.Bool("outsideStands", !applied && held && outsideTheGroup != null' in joined,
          "and outsideStands beside them says the rest - for that branch, and since row "
          "5b-1869 for a Discard and an empty keep of the same jobs")
    try:
        import heron_run_records as RUNS
    except Exception as why:                         # noqa: BLE001 - one clean failure
        check(False, "heron_run_records imports: %s" % why)
        return
    rolled = {"ok": True, "verdictKind": "rolledBack", "applied": False, "rolledBack": True}
    check(RUNS._ended(dict(rolled, outsideStands=True))
          == "rolled back in the model - what it did outside the model still stands",
          "the run record's words say what still stands - found %r"
          % RUNS._ended(dict(rolled, outsideStands=True)))
    check(RUNS._ended(rolled) == "rolled back, nothing kept",
          "and a plain rollback reads as it did")


def discard_and_empty_keep():
    """Row 5b-1869 (the owner's answer A on issue #1079, 2026-11-26): a Discard
    of a Publish, Admin or no-transaction job, and D-160's empty keep of an
    Admin or no-transaction job, both sent WITH apply, are not told "NOTHING
    WAS KEPT" - what the job did outside the model still stands.

    Read as TEXT: the add-in needs Revit to run. The Discard's own sentence is
    built and RUN by tests/Heron.KeepQuestion.TestHost (test_keep_question.py).
    The run record's words are run here on the real module. Its Revit run is
    owed in NEEDS-CHECKING Group OP."""
    print()
    print("A Discard and an empty keep of a Publish, Admin or no-transaction job "
          "say what still stands (row 5b-1869)")
    raw = read(os.path.join(ROOT, "revit", "Heron.Revit.Addin", "RevitFragment.cs"))
    joined = re.sub(r'"\s*\+\s*"', "", raw)          # a sentence's pieces, joined
    verdict = raw[raw.find("private static string WithVerdict("):]
    verdict = verdict[:verdict.find("private static ", 10)]

    discard_out = verdict.find("else if (notKept != null && held && outsideTheGroup != null)")
    discard = verdict.find("else if (notKept != null)\n")
    check(0 <= discard_out < discard,
          "a Discard whose rollback held, of a job with work outside the group, has its own "
          "branch, before every other Discard")
    branch = verdict[discard_out:discard] if 0 <= discard_out < discard else ""
    branch = re.sub(r"//[^\n]*", "", branch)         # its code, not its comment
    check("HeronKeepQuestion.DiscardedOutside(name, outsideTheGroup," in branch
          and 'kind = "discarded";' in branch and "NOTHING WAS KEPT" not in branch,
          "which says it with DiscardedOutside, under the Discard's own kind")

    empty_out = verdict.find("else if (held && keptNothing && outsideTheGroup != null)")
    empty = verdict.find("else if (held && keptNothing)\n")
    check(0 <= empty_out < empty,
          "an empty keep of a job with work outside the group has its own branch, before "
          "D-160's plain one")
    branch = verdict[empty_out:empty] if 0 <= empty_out < empty else ""
    check("NothingChangedOutsideSentence(name, outsideTheGroup)" in branch
          and 'kind = "unchanged";' in branch,
          "which says it with NothingChangedOutsideSentence, under D-160's own kind")

    start = joined.find("string NothingChangedOutsideSentence(")
    sentence = joined[start:joined.find("private static string WithVerdict(", start)]
    check(start >= 0 and "NOTHING WAS KEPT" not in sentence
          and "A ROLLBACK CANNOT TAKE ALL OF THIS BACK" in sentence
          and "STILL STANDS" in sentence and "no undo takes it back" in sentence,
          "the empty keep's sentence never says NOTHING WAS KEPT, and says the outside "
          "work still stands - row 5b-1594's words")
    check("NO new entry in Revit's undo list" in sentence
          and "Ctrl+Z would undo whatever was done before this" in sentence
          and "send it again with apply" not in sentence.lower(),
          "and keeps D-160's undo warning, and never says to send it again with apply")

    # The field says the same: true for every rollback that held of such a job,
    # the Discard and the empty keep included - and never for a kept run.
    check('Json.Bool("outsideStands", !applied && held && outsideTheGroup != null)' in joined
          and "&& notKept == null && !keptNothing)" not in joined,
          "outsideStands is true for a Discard and an empty keep of the same jobs too")

    # THE NEGATIVE CASE: an ordinary change - nothing outside the group - still
    # says NOTHING WAS KEPT on a Discard and NOTHING CHANGED on an empty keep.
    check("verdict = NothingChangedSentence(name);" in verdict
          and "HeronKeepQuestion.Discarded(name, held, selectionRestored, notKept)" in verdict,
          "and a job with nothing outside the group still gets the old sentences")

    try:
        import heron_run_records as RUNS
    except Exception as why:                         # noqa: BLE001 - one clean failure
        check(False, "heron_run_records imports: %s" % why)
        return
    unchanged = {"ok": True, "verdictKind": "unchanged", "applied": False, "rolledBack": True}
    said = RUNS._ended(dict(unchanged, outsideStands=True))
    check("still stands" in said and "nothing kept" not in said,
          "the run record of an empty keep with outside work says what still stands - "
          "found %r" % said)
    check(RUNS._ended(dict(unchanged, outsideStands=False))
          == "nothing changed, nothing kept - no undo entry",
          "and a plain empty keep reads as it did")


def main():
    switched_ops = getattr(CLIENT, "SWITCHED_OPERATIONS", None)
    write_operation = getattr(CLIENT, "write_operation", None)
    also = getattr(TOOLS, "ALSO_REACHES", None)

    # ------------------------------------------------------------------
    print("1. Admin and Publish are NOT settings since D-166 - held in Revit, off at start")
    # Until 2026-11-16 this section asserted the opposite: that both were
    # declared on both sides, so that a line in heron.config was honoured.
    # D-166 took Changes, Admin and Publish out of the file - an AI with file
    # access could turn them on - and HeronPermissions holds them in memory.
    cs = read(CONFIG_CS)
    for key in ("write.enabled", "admin.enabled", "publish.enabled"):
        check('{ "%s",' % key not in cs,
              "HeronConfig does NOT declare %s, so Load() ignores it in a file" % key)
        check(key not in CONFIG.DEFAULTS,
              "and nor does the Python mirror")
    planted = os.path.join(tempfile.mkdtemp(prefix="heron-d166-"), "heron.config")
    io.open(planted, "w", encoding="utf-8").write(
        u"admin.enabled = true\npublish.enabled = true\n")
    check(not any(key in CONFIG.load(planted)
                  for key in ("admin.enabled", "publish.enabled")),
          "a settings file that says both are on is read as saying nothing about them")
    permissions = read(os.path.join(ROOT, "platform", "Heron.Core", "HeronPermissions.cs"))
    check("private static bool _admin;" in permissions
          and "private static bool _publish;" in permissions
          and "lock (SwitchLock) _admin = enabled;" in permissions
          and "lock (SwitchLock) _publish = enabled;" in permissions,
          "the two switches are fields of HeronPermissions, set only by their setters - "
          "false when Revit starts, as a static bool is")

    # ------------------------------------------------------------------
    print()
    print("2. The add-in declares ONE operation per level, and routes both")
    declared = dict(re.findall(r'\{\s*"([A-Za-z_]+)"\s*,\s*HeronRisk\.([A-Za-z]+)\s*\}',
                               read(REGISTRY_CS)))
    check(declared.get("run_fragment_publish") == "Publish",
          "run_fragment_publish is declared Publish - found %r"
          % declared.get("run_fragment_publish"))
    check(declared.get("run_fragment_admin") == "Admin",
          "run_fragment_admin is declared Admin - found %r"
          % declared.get("run_fragment_admin"))
    check(declared.get("run_fragment_write") == "Modify",
          "and run_fragment_write is still Modify - nothing about it moved")
    above = sorted(op for op, level in declared.items() if level in ("Publish", "Admin"))
    check(above == ["run_fragment_admin", "run_fragment_publish"],
          "the operations above Modify are exactly those two - found %s" % above)

    operations = read(os.path.join(ADDIN, "RevitOperations.cs"))
    # The fourth argument is the registry's risk for the operation, which the
    # executor uses only to ask the switches again before it keeps anything
    # (the run guard, Article 13) - the executor itself is unchanged.
    # Row 5b-1933 wraps the SAME call in RevitFragment.OutsideStood, which only
    # adds outsideStands to a refusal after the job's code ran.
    routed = re.search(r'case "run_fragment_publish":\s*case "run_fragment_admin":\s*'
                       r'return (?:RevitFragment\.OutsideStood\(\s*)?'
                       r'RevitFragment\.Run\(app, request, true, '
                       r'HeronOperationRegistry\.RiskOf\(op\)\)\)?;', operations)
    check(routed is not None,
          "both are routed to the SAME write executor run_fragment_write uses - "
          "one TransactionGroup, kept only on apply")
    gate = operations[operations.find("private static string Gate("):]
    gate = gate[:gate.find("\n        /// <summary>")]
    check(gate.count("HeronPermissions.Switches()") == 1
          and "HeronConfig.Load()" not in gate,
          "the gate looks at the switches ONCE for the verdict, the words and the "
          "switch - and reads no settings file for them (D-166)")
    for key, code in (("AdminEnabledKey", "admin_disabled"),
                      ("PublishEnabledKey", "publish_disabled")):
        check(re.search(r"case HeronPermissions\.%s:\s*return Json\.Error\(\"%s\""
                        % (key, code), gate) is not None,
              "a refusal by %s comes back as %s - the banner's one line says "
              "which switch" % (key, code))
    for code in ("admin_disabled", "publish_disabled"):
        failure = FAILURE.analyse({"ok": False, "error": code, "message": "x"},
                                  writes=True)
        check(failure is not None and failure.outcome == FAILURE.REFUSED
              and failure.touched_the_model is False,
              "%s is a REFUSAL that touched nothing - not the unknown outcome "
              "that would send the owner to check his model" % code)

    # ------------------------------------------------------------------
    print()
    print("3. The client, over every fragment, in the order a batch walks them")
    check(switched_ops is not None and write_operation is not None,
          "the client has SWITCHED_OPERATIONS and write_operation to ask")
    if switched_ops is None:
        switched_ops = {"PUBLISH": "run_fragment_publish", "ADMIN": "run_fragment_admin"}

    names = library()
    above_modify = [n for n in names if card_risk(n) in ("PUBLISH", "ADMIN")]
    check(len([n for n in above_modify if card_risk(n) == "ADMIN"]) > 0
          and len([n for n in above_modify if card_risk(n) == "PUBLISH"]) > 0,
          "the library has ADMIN and PUBLISH fragments to test against - %d in all"
          % len(above_modify))

    new_way = True
    not_refused, unnamed, let_through = [], [], []
    for name in above_modify:
        switch = "Admin" if card_risk(name) == "ADMIN" else "Publish"
        said, new_way = refusal_of(name, switched=False)
        if not said:
            not_refused.append(name)
            continue
        if ("turn on %s in Heron's Settings" % switch not in said
                or "Nothing was sent to Revit" not in said):
            unnamed.append(name)
        allowed, _ = refusal_of(name, switched=True)
        if allowed is not None:
            let_through.append(name)
    check(new_way, "risk_refusal takes `switched` - the paths that send these say so")
    check(not not_refused,
          "every PUBLISH and ADMIN fragment is refused on the default path - "
          "prove, plain fragment, validate, every batch job - not refused: %r"
          % not_refused[:5])
    check(not unnamed,
          "and every refusal NAMES THE SWITCH and says nothing was sent - "
          "unnamed: %r" % unnamed[:5])
    check(not let_through,
          "on the switched path every one goes through to the add-in, which "
          "decides by the switch - still refused: %r" % let_through[:5])

    # THE GUARD THAT MUST NOT MOVE. A batch walks the library in this order.
    #
    # NO EXCEPTION IS NAMED ANY MORE. `export-model-to-ifc` and
    # `export-views-to-dwg` declared MODIFY until the owner answered Q-59 on
    # 2026-09-28 (D-107): both are PUBLISH, so the Publish switch guards every
    # export and an export-* that a batch can reach fails this suite.
    exports = [n for n in names if n.startswith("export-")]
    reached = [n for n in exports if refusal_of(n, switched=False)[0] is None]
    check(len(exports) > 0 and not reached,
          "walking all %d fragments alphabetically, no export-* is reached - "
          "reached: %r" % (len(names), reached))
    check(not [n for n in exports if card_risk(n) != "PUBLISH"],
          "and every export-* declares PUBLISH, so the Publish switch guards "
          "each one (D-107) - not PUBLISH: %r"
          % [(n, card_risk(n)) for n in exports if card_risk(n) != "PUBLISH"])
    first_export = exports[0] if exports else None
    check(first_export is not None
          and refusal_of(first_export, switched=False)[0] is not None
          and "Publish" in (refusal_of(first_export, switched=False)[0] or ""),
          "the FIRST export a batch meets (%s) is refused, by Publish's name"
          % first_export)
    check("PUBLISH" not in CLIENT.RUNNABLE_RISKS and "ADMIN" not in CLIENT.RUNNABLE_RISKS,
          "and RUNNABLE_RISKS - the list tools/generate-jobs.py reads - still "
          "holds neither")

    if write_operation is not None:
        wrong = []
        for name in names:
            risk = card_risk(name)
            got = write_operation(ROOT, name)
            if risk in switched_ops:
                want = switched_ops[risk]
            elif risk in CLIENT.RUNNABLE_RISKS:
                want = "run_fragment_write"
            else:
                want = None
            if got != want:
                wrong.append((name, risk, got))
        check(not wrong,
              "write_operation sends every fragment as its OWN level's operation - "
              "PUBLISH as run_fragment_publish, ADMIN as run_fragment_admin, the "
              "rest as run_fragment_write - wrong: %r" % wrong[:5])
        check(write_operation(ROOT, "no-such-fragment-here") is None,
              "and a fragment whose risk cannot be read gets no operation at all")

    # AN UNKNOWN LEVEL IS REFUSED ON EVERY PATH, and so is an unreadable one.
    plant = os.path.join(_SCRATCH, "root")
    for folder, risk in (("made-up-level", "DESTROY"), ("no-risk-line", None)):
        where = os.path.join(plant, "brain", "fragments", folder)
        os.makedirs(where)
        with io.open(os.path.join(where, "fragment.yaml"), "w", encoding="utf-8") as fh:
            fh.write(u"id: FRG-TEST-001\n" + (u"risk: %s\n" % risk if risk else u""))
    for folder in ("made-up-level", "no-risk-line"):
        try:
            said = CLIENT.risk_refusal(plant, folder, switched=True)
        except TypeError:
            said = CLIENT.risk_refusal(plant, folder)
        check(said is not None,
              "%s is refused even on the switched path - a level nobody can "
              "read or nobody knows is never sent" % folder)

    if also is not None:
        pairs = dict((TOOLS.NAMES[level], op)
                     for level, op in also.get("revit_change", {}).items())
        check(pairs == switched_ops,
              "heron_tools.ALSO_REACHES and the client's SWITCHED_OPERATIONS name "
              "the same operation for each level - %r and %r" % (pairs, switched_ops))
        check(all(declared.get(op) == level.capitalize() for level, op in pairs.items()),
              "and the add-in declares each at that level")
    else:
        check(False, "heron_tools declares ALSO_REACHES for revit_change")

    # ------------------------------------------------------------------
    print()
    print("4. The three commands, driven through a fake Revit")
    admin_one = "add-project-parameter" if card_risk("add-project-parameter") == "ADMIN" \
        else first_with("ADMIN")
    publish_one = "export-view-image" if card_risk("export-view-image") == "PUBLISH" \
        else first_with("PUBLISH")
    modify_one = "set-view-scale" if card_risk("set-view-scale") == "MODIFY" \
        else first_with("MODIFY")
    read_one = "list-levels" if card_risk("list-levels") == "READ" else first_with("READ")

    with fake_revit() as (bridge, asked, out):
        code = CLIENT.cmd_prove([read_one, admin_one])
    check(code == 2 and asked["discover"] == 0 and not bridge.sent,
          "prove with an ADMIN fragment in the list refuses before Revit is asked "
          "anything (exit %s, %d request(s))" % (code, len(bridge.sent)))

    with fake_revit() as (bridge, asked, out):
        code = CLIENT.cmd_fragment(admin_one)
    check(code == 2 and not bridge.sent and "turn on Admin" in out.getvalue(),
          "`fragment %s` with no --write is refused, and says turn on Admin"
          % admin_one)

    for name, want in ((admin_one, "run_fragment_admin"),
                       (publish_one, "run_fragment_publish"),
                       (modify_one, "run_fragment_write")):
        with fake_revit() as (bridge, asked, out):
            code = CLIENT.cmd_fragment(name, writing=True)
        check(code == 0 and bridge.sent == [want],
              "`fragment %s --write` (%s) is sent as %s - sent %r"
              % (name, card_risk(name), want, bridge.sent))

    # ROW 5b-1063: A PUBLISH RUN SENT WITHOUT --apply IS ROLLED BACK IN THE
    # MODEL, AND ITS OUTWARD WORK STANDS. save-document closed a window and the
    # only words under it were the add-in's "Send it again with apply to keep
    # it". The fake answers every run rolled back, as that run was answered.
    with fake_revit() as (bridge, asked, out):
        CLIENT.cmd_fragment(publish_one, writing=True)
    said = out.getvalue()
    check("NOT TAKEN BACK" in said and "still stands" in said
          and "do not send it again with --apply" in said,
          "`fragment %s --write` rolled back says its outward work still stands and "
          "not to send it again with --apply - printed %r" % (publish_one, said[-300:]))
    with fake_revit() as (bridge, asked, out):
        CLIENT.cmd_fragment(modify_one, writing=True)
    check("NOT TAKEN BACK" not in out.getvalue(),
          "and a MODIFY run rolled back is not told so: the rollback took all of it")

    # ROW 5b-1594 (the owner's "yes", 2026-11-19): THE ADD-IN SAYS IT NOW. Its
    # verdict for a Publish, Admin or no-transaction run sent without apply is
    # "A ROLLBACK CANNOT TAKE ALL OF THIS BACK", with `outsideStands` beside it,
    # so the client prints that verdict and does not say it a second time.
    said_now = ("A ROLLBACK CANNOT TAKE ALL OF THIS BACK. 'X' ran for real as a Publish "
                "job, and Revit reported the transaction group rolled back afterwards")
    taker = getattr(CLIENT, "outward_not_taken_back", None)
    check(taker is not None, "the client has outward_not_taken_back to ask")
    if taker is not None:
        new = {"ok": True, "rolledBack": True, "applied": False, "outsideStands": True,
               "verdict": said_now}
        check(taker("X", "run_fragment_publish", new) is None,
              "a reply that carries outsideStands gets no second NOT TAKEN BACK line - "
              "the add-in's own verdict already says what stands")
        old = {"ok": True, "rolledBack": True, "applied": False,
               "verdict": "NOTHING WAS KEPT. 'X' ran for real"}
        check(taker("X", "run_fragment_publish", old) is not None,
              "and an add-in from before the field still gets it, for a Publish run")
    original = FakeBridge.request

    def outside_request(self, op, **kwargs):
        answer = original(self, op, **kwargs)
        if op != "count_elements":
            answer.update({"applied": False, "outsideStands": True, "verdict": said_now})
        return answer

    FakeBridge.request = outside_request
    try:
        with fake_revit() as (bridge, asked, out):
            CLIENT.cmd_fragment(publish_one, writing=True)
    finally:
        FakeBridge.request = original
    said = out.getvalue()
    check(said_now in said and "NOT TAKEN BACK" not in said
          and "NOTHING WAS KEPT" not in said,
          "`fragment %s --write` prints the add-in's 'A ROLLBACK CANNOT TAKE ALL OF THIS "
          "BACK' once, and nothing says NOTHING WAS KEPT - printed %r"
          % (publish_one, said[-300:]))

    with fake_revit() as (bridge, asked, out):
        code = CLIENT.cmd_fragment(read_one)
    check(code == 0 and bridge.sent == ["run_fragment_read"],
          "and a plain read still goes as run_fragment_read - sent %r" % bridge.sent)

    record = os.path.join(_SCRATCH, "run.json")

    with fake_revit() as (bridge, asked, out):
        code = CLIENT.cmd_validate(publish_one, out=record, negative_in="Other")
    check(code == 2 and asked["discover"] == 0,
          "`validate %s` with no flags is refused before Revit is asked" % publish_one)

    with fake_revit() as (bridge, asked, out):
        code = CLIENT.cmd_validate(publish_one, out=record, negative_in="Other",
                                   allow_publish=True)
    check(code == 2 and asked["discover"] == 0,
          "--allow-publish alone is refused too: the READ path would have exported "
          "with no switch at all, and that route is closed")
    check("--allow-publish --write" in out.getvalue(),
          "and the refusal says what to add")

    with fake_revit() as (bridge, asked, out):
        code = CLIENT.cmd_validate(publish_one, out=record, negative_in="Other",
                                   allow_publish=True, writing=True)
    runs = [op for op in bridge.sent if op != "count_elements"]
    check(code == 0 and runs == ["run_fragment_publish", "run_fragment_publish"],
          "--allow-publish --write sends BOTH phases as run_fragment_publish, so "
          "the add-in asks the Publish switch - sent %r" % runs)

    with fake_revit() as (bridge, asked, out):
        code = CLIENT.cmd_validate(modify_one, out=record, negative_in="Other",
                                   writing=True, setup=[admin_one])
    check(code == 2 and asked["discover"] == 0 and not bridge.sent,
          "a setup step declared ADMIN is refused before anything is sent - it "
          "would have travelled inside a Modify request, past the Admin switch")

    with fake_revit() as (bridge, asked, out):
        code = CLIENT.cmd_validate(read_one, out=record, negative_in="Other")
    runs = [op for op in bridge.sent if op != "count_elements"]
    check(code == 0 and runs == ["run_fragment_read", "run_fragment_read"],
          "and an ordinary read proof is exactly what it was - sent %r" % runs)

    # ------------------------------------------------------------------
    print()
    print("5. revit_change sends a fragment as the operation its own card names")
    text = server_text()
    start = text.find("\ndef revit_change(")
    body = text[start:] if start > 0 else ""
    end = body.find("\n@server.tool()")
    body = body[:end] if end > 0 else body
    check(start > 0, "revit_change is still in the server")
    refused = body.find("risk_refusal(root, folder, switched=True)")
    picked = body.find("write_operation(root, folder)")
    bound = body.find("binding.resolve(")
    check(refused > 0 and picked > 0 and bound > 0,
          "it asks the client's risk_refusal (switched) and write_operation")
    check(refused > 0 and picked > 0 and bound > 0 and refused < bound and picked < bound,
          "both BEFORE a session is bound - a refusal touches nothing")
    check("session.request(operation," in body
          and 'session.request("run_fragment_write"' not in body,
          "and the request goes as that operation, never a fixed run_fragment_write")
    check("SWITCHED_OPERATIONS" not in text and "def write_operation" not in text,
          "the server carries no copy of the client's routing")
    doc = body[:body.find('"""', body.find('"""') + 3)]
    check("Admin" in doc and "Publish" in doc and "Article 7" in doc
          and "Article 10" in doc,
          "its description tells the chat about both switches, and that Articles "
          "7 and 10 still stand")

    # ------------------------------------------------------------------
    print()
    print("6. Settings: two switches after Changes, drawn from the setting (D-150)")
    app = read(os.path.join(ADDIN, "HeronApplication.cs"))
    settings_src = read(os.path.join(ADDIN, "Commands.cs"))
    settings_src = settings_src[settings_src.find("class SettingsCommand"):]
    changes_at = settings_src.find('Name = "Changes"')
    admin_at = settings_src.find('Name = "Admin"')
    publish_at = settings_src.find('Name = "Publish"')
    check(changes_at > 0 and admin_at > changes_at and publish_at > admin_at,
          "the Settings window lists Admin and then Publish, after Changes")
    check("Run(new AdminToggleCommand())" in settings_src
          and "Run(new PublishToggleCommand())" in settings_src,
          "each row runs its switch's own command - the same question as before")
    check("IsOn = HeronPermissions.AdminEnabled," in settings_src
          and "IsOn = HeronPermissions.PublishEnabled," in settings_src,
          "and each row is drawn from what heron.config SAYS, read fresh")
    check('"HeronSettings"' in app and "typeof(SettingsCommand)" in app
          and '"HeronAdminToggle"' not in app and '"HeronPublishToggle"' not in app
          and '"HeronWriteToggle"' not in app,
          "the ribbon carries one Settings button, and the padlocks are not on it")
    for icon in ("AdminLocked.png", "AdminUnlocked.png",
                 "PublishLocked.png", "PublishUnlocked.png"):
        path = os.path.join(ADDIN, "Resources", icon)
        with io.open(path, "rb") if os.path.isfile(path) else io.BytesIO(b"") as fh:
            head = fh.read(8)
        check('"%s"' % icon in app and head == b"\x89PNG\r\n\x1a\n",
              "%s is named by the ribbon and is a PNG in Resources" % icon)
    pictures = set()
    for icon in ("AdminLocked.png", "AdminUnlocked.png", "PublishLocked.png",
                 "PublishUnlocked.png", "WriteLocked.png", "WriteUnlocked.png"):
        path = os.path.join(ADDIN, "Resources", icon)
        if os.path.isfile(path):
            with io.open(path, "rb") as fh:
                pictures.add(fh.read())
    check(len(pictures) == 6,
          "and all six padlocks are different pictures - a state that looks like "
          "another is no state at all")

    commands = read(os.path.join(ADDIN, "Commands.cs"))
    toggle = commands[commands.find("internal static class HeronSwitchToggle"):]
    toggle = toggle[:toggle.find("private static bool AskPlainly")]
    check("if (!enabled)" in toggle
          and toggle.find("HeronSwitchWindow.Ask(") > toggle.find("if (!enabled)")
          and toggle.find("var now = write(!enabled);") > toggle.find("if (!enabled)"),
          "a switch ASKS only on the way on, and never on the way off")
    check("if (!answer.HasValue) answer = AskPlainly(asked);" in toggle,
          "a window that could not be drawn is asked again plainly, never taken "
          "as an answer")
    check("ask.DefaultButton = TaskDialogResult.CommandLink2;" in commands,
          "and the plain question's Enter lands on Leave it off")
    window = read(os.path.join(ADDIN, "HeronSwitchWindow.cs"))
    check(window and "Autodesk" not in window,
          "the question window touches no Revit API")

    article_11(names)
    no_proof_at_all(names)
    held_on_purpose(names)

    # ------------------------------------------------------------------
    print()
    print("8. A picture for the chat is not an export, and does not move one (D-123)")
    # capture_view writes a PNG too, and could be mistaken for a way round
    # the Publish switch. What makes it not an export is WHERE the file goes
    # and what becomes of it - so those are read here, and the export that
    # already exists is held exactly where D-107 put it.
    check(card_risk("export-view-image") == "PUBLISH",
          "export-view-image - the export that writes views to a folder the "
          "caller names - is still PUBLISH")
    check(declared.get("capture_view") == "Analyze"
          and TOOLS.TOOLS.get("revit_view_image", (None, None))[1] == "capture_view"
          and TOOLS.risk_of("revit_view_image") == TOOLS.ANALYZE
          if "revit_view_image" in TOOLS.TOOLS else False,
          "capture_view is Analyze in the add-in and revit_view_image ANALYZE here")
    # export-* MEANS PUBLISH in this repository (D-107), so no tool or
    # operation may wear the word at the front unless it is one - renaming
    # capture_view to export_view would fail here.
    named = [n for n in list(TOOLS.TOOLS) + list(declared) if n.startswith("export")]
    check(not named and not os.path.isdir(os.path.join(FRAGMENTS, "capture-view")),
          "no MCP tool or add-in operation is named export* - found %s - and the "
          "capture is no fragment a batch could walk" % (named or "none"))
    capture = read(os.path.join(ADDIN, "RevitCapture.cs"))
    check(re.search(r'var folder = Path\.Combine\(HeronPaths\.Captures,', capture) is not None
          and "options.FilePath = Path.Combine(folder," in capture,
          "the picture is written only inside HeronPaths.Captures - Heron's own "
          "Derived folder")
    check(not re.search(r'ReadString\(request,\s*"(folder|path|filePath|destination)"\)',
                        capture),
          "and no folder or path is taken from the request - a caller cannot point "
          "it anywhere shared")
    check("Directory.Delete(folder, true)" in capture
          and capture.find("deleted = DeleteFolder(folder);")
          < capture.find('Json.Str("png", Convert.ToBase64String(picture))'),
          "the folder is deleted before the answer is built, and the picture "
          "travels in the reply")

    outside_verdict()
    discard_and_empty_keep()

    print()
    shutil.rmtree(_SCRATCH, ignore_errors=True)
    if FAILURES:
        print("FAILED - %d check(s):" % len(FAILURES))
        for one in FAILURES:
            print("  - %s" % one)
        return 1
    print("PASSED - Admin and Publish reach Revit only as their own operations, the "
          "add-in decides by the owner's switch, no batch reaches any export-*, and "
          "nothing without a standing proof is sent to be kept.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
