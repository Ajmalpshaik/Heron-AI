# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   14
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Switching the window in front through revit_show - row 5b-2281.

    python tests/test_show_switch.py

Seen on Revit 2024 on 2026-12-17, two faults in one tool:

  1. A chat pinned to a project the modeller had CLOSED asked ACTIVATE_DOCUMENT
     for a family file on disk, and was refused "No open model saved at
     <the closed project>" - the OLD pinned path, not the file asked for.
     revit_show aimed every call at the pin, even the one call that changes
     which model is in front. A switch is now aimed at no model, its reply
     neither sets the pin nor is refused by it, and it says the pin stayed.

  2. ACTIVATE_DOCUMENT given an OPEN document's title answered "There is no
     file at ..." with activated false - and the outcome line said ANSWERED,
     which reads as success. The card now takes a title exactly one open
     document has (its C#, version 5; its Revit run is owed, NEEDS-CHECKING
     Group TG), and gives its reason in `problem` on every road that ends not
     activated; the show door reads that as the capability's own no, REFUSED.

A READ THAT REFUSED WHAT WAS ASKED (row 5b-2373) is held here too, at both
doors, because one card must never say two words at two of them.

The real tool function is called, against a stand-in Revit that answers from
a script and remembers what it was asked, as tests/test_outcome_line.py does.
No pipe is opened and no Revit on this PC is reached (live_revit_guard).

Sections 1 and 2 need no SDK. The rest call the server, which cannot be
imported without the MCP SDK: without it this exits 3, which check-gaps reads
as WAITING - never a pass.
"""

import io
import os
import re
import shutil
import sys
import tempfile

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    sys.stderr.reconfigure(encoding="utf-8", errors="replace")

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))
sys.path.insert(0, os.path.join(ROOT, "tests", "support"))
import scratch_audit                                            # noqa: E402

# A suite that may import the server keeps its audit lines out of the real
# log; this names HERON_KNOWLEDGE below, so it plants at module level.
scratch_audit.plant()
import heron_tools                                              # noqa: E402

FAILURES = []
SKIPPED = 3
PREFIX = "outcome: "
TAIL = " - "

PINNED = os.path.join(ROOT, "mcp", "server", "heron_pinned_model.py")
CORE = os.path.join(ROOT, "mcp", "server", "heron_server_core.py")
CARD = os.path.join(ROOT, "brain", "fragments", "activate-document")

# THE CASE AS IT WAS SEEN, 2026-12-17 - the pinned project, then closed.
CLOSED = {"document": "Ceiling Diffusers NoWorkPlane load test",
          "documentPath": "D:/Jobs/ATR/Test/Ceiling Diffusers NoWorkPlane load test.rvt",
          "projectKey": "key-closed", "wasActiveDocument": True}
FAMILY = "D:/Jobs/ATR/TRG_AT_Square Ceiling Diffuser_Supply_Plenum Box.rfa"


def check(condition, description):
    print("  %-4s %s" % ("ok" if condition else "FAIL", description))
    if not condition:
        FAILURES.append(description)


def read(path):
    with io.open(path, encoding="utf-8") as fh:
        return fh.read()


def code_only(text):
    """Python lines that are not comments."""
    return "\n".join(line for line in text.splitlines()
                     if not line.lstrip().startswith("#"))


def body_of(text, name):
    """The source of top-level function `name`, or None."""
    found = re.search(r"^def %s\(.*?(?=^(?:def |@|class )|\Z)" % re.escape(name),
                      text, re.S | re.M)
    return found.group(0) if found else None


def stated(said):
    """The one word a reply states on its outcome line, or None."""
    found = [line for line in (said or "").split("\n") if line.startswith(PREFIX)]
    if len(found) != 1:
        return None
    return found[0][len(PREFIX):].split(TAIL, 1)[0]


def card_line(key):
    for line in read(os.path.join(CARD, "fragment.yaml")).splitlines():
        if line.startswith(key + ":"):
            return line.split(":", 1)[1].strip()
    return None


# ------------------------------------------------------------------ 1

def the_wiring():
    print()
    print("1. revit_show aims a switch of the window in front at no model (fault 1)")
    text = heron_tools.server_text()      # every file of the server, whole (row 5b-2039)
    body = code_only(body_of(text, "revit_show") or "")
    check("session_switch = _switches_the_session(capability)" in body,
          "revit_show asks whether the card switches the window in front")
    check(re.search(r"if not session_switch:\s*\n\s*_aim_at_pin\(args\)", body) is not None,
          "and aims at the pinned model only when it does not - so a closed pinned "
          "model cannot refuse the switch")
    check("wrong_model = None if session_switch else pinned.check(reply)" in body,
          "the switch's reply neither sets the pin nor is refused by it")
    check(re.search(r"^\s*wrong_model = pinned\.check\(reply\)", body, re.M) is None,
          "NEGATIVE: no unguarded pin check is left on the show door")

    pinned_text = read(PINNED)
    listed = re.search(r"SESSION_SWITCHES = frozenset\(\{([^}]*)\}\)", pinned_text)
    names = re.findall(r'"([A-Z_]+)"', listed.group(1)) if listed else []
    check(names == ["ACTIVATE_DOCUMENT"],
          "the list of switches holds ACTIVATE_DOCUMENT alone - found %r" % (names,))
    for capability in names:
        folder = None
        for name in sorted(os.listdir(os.path.join(ROOT, "brain", "fragments"))):
            card = os.path.join(ROOT, "brain", "fragments", name, "fragment.yaml")
            if os.path.isfile(card) and re.search(r"^capability:\s*%s\s*$" % capability,
                                                  read(card), re.M):
                folder = card
                break
        check(folder is not None, "%s names a card in the library" % capability)
        if folder is None:
            continue
        card = read(folder)
        check(re.search(r"^risk:\s*EXECUTE\s*$", card, re.M) is not None,
              "%s is EXECUTE - it changes no element, only the window in front"
              % capability)
        check(re.search(r"- name: documentPath\s*\n\s*type: string\s*\n\s*source: request",
                        card) is not None,
              "and it takes the document it acts on from its own values, not the pin")
        # THE OTHER DOOR AGREES (row 5b-2269, PR #2051): revit_change turns a
        # card Revit refuses inside a transaction away to revit_show. A switch
        # must be one of those, or the chat is sent to the show door for a job
        # the change door would also take - and pinned there, as before.
        refusal = getattr(heron_tools, "transaction_refusal", None)
        check(refusal is not None, "heron_tools has a transaction_refusal to ask")
        if refusal is not None:
            import heron_bridge_client as client
            source = read(os.path.join(os.path.dirname(folder), "impl", "any", "fragment.cs"))
            said = refusal(client.fragment_risk(folder), client.fragment_needs(folder),
                           source, capability) or ""
            check("revit_show" in said,
                  "%s is refused at revit_change and sent to revit_show - the door that "
                  "aims it at no model: %s" % (capability, said[:80]))
    reads = re.search(r"SESSION_READS = frozenset\(\{([^}]*)\}\)", pinned_text)
    check(reads is not None and "ACTIVATE_DOCUMENT" not in reads.group(1),
          "NEGATIVE: it is not a session READ - revit_read still refuses an EXECUTE card")


# ------------------------------------------------------------------ 2

def the_cards_own_no():
    print()
    print("2. Every road that ends not activated gives its reason (fault 2)")
    cs = read(os.path.join(CARD, "impl", "any", "fragment.cs"))
    check(card_line("version") == "6" and card_line("heron-status") == "DRAFT",
          "the card is version 6 and DRAFT - its C# moved, so version 4's proof is "
          "only its record (D-30)")
    for reason in ("no path", "no file", "never saved", "ambiguous title",
                   "Revit did not bring it forward"):
        check('problem = "%s";' % reason in cs,
              "`problem` is set to \"%s\" on its road" % reason)
    check("open.Title" in cs and "sameTitle.Count == 1" in cs,
          "a value that is not a file is matched against the open documents' titles")
    check("path = onDisk;" in cs,
          "and ONE match is brought forward by its own path, never by the title")
    check("sameTitle.Count > 1" in cs and "ambiguous title" in cs,
          "NEGATIVE: two documents of one title are refused, never guessed between")
    for reason in ("file not found", "open documents not readable"):
        check('problem = "%s";' % reason in cs,
              "`problem` is set to \"%s\" on its road" % reason)
    one_title = re.search(r"try \{ title = open\.Title \?\? \"\"; \}\s*catch \(Exception\) \{([^}]*)\}", cs)
    check(one_title is not None and "titlesRead = false" in one_title.group(1),
          "NEGATIVE: one title Revit will not give makes the whole scan unreadable - a "
          "second document of that title is never guessed past (Codex review)")
    front = re.search(r"frontNow\.Equals\(sameTitle\[0\]\)\s*&& options\.Count > 0\)\s*\{([^}]*)\}", cs)
    check(front is not None and 'problem = "already open";' in front.group(1),
          "NEGATIVE: detach or audit on a title already in front is refused, never read as "
          "done (Codex review)")
    check("that file is the one brought forward" not in cs,
          "a resolved title does not claim the switch before Revit has made it (Codex review)")
    at_title = cs.find("if (path.Length > 0 && !System.IO.File.Exists(path))")
    at_open = cs.find("uiapp.OpenAndActivateDocument(path)")
    check(0 < at_title < at_open,
          "the title is looked up before the file road, which is unchanged after it")


# ------------------------------------------------------------------ 3

class StandIn(object):
    """A Revit that answers from a script and remembers what it was asked."""

    revit_version = "2024"
    pid = 4242

    def __init__(self, reply):
        self.reply = reply
        self.asked = []

    def request(self, op, op_args=None, idempotent=True, **_ignored):
        self.asked.append((op, dict(op_args or {}), idempotent))
        return self.reply

    def close(self):
        pass


def activate_reply(document, activated, active_after, problem, finding):
    """What the add-in answers an ACTIVATE_DOCUMENT run, as RevitFragment sends it."""
    return {"ok": True, "ran": "activate-document", "bound": "all as given",
            "document": document, "documentPath": "", "wasActiveDocument": True,
            "elementsCounted": 812,
            "provides": {"activated": "True" if activated else "False",
                         "activeAfter": active_after, "wasAlready": "False",
                         "leftBehindWritten": "False", "detachedAfter": "False",
                         "problem": problem,
                         "findings": "2 item(s) [%s, %s]"
                                     % ("activated" if activated else "NOT activated", finding)}}


def the_door(module):
    print()
    print("3. Through revit_show, against a stand-in Revit")
    pinned = module.pinned

    def run(capability, values, reply, pin=CLOSED):
        revit = StandIn(reply)
        module.binding.resolve = lambda: revit
        pinned.forget()
        if pin is not None:
            pinned.check(dict(pin))
        said = module.revit_show(capability=capability, values=values)
        return said, revit.asked

    # FAULT 1, AS SEEN: pinned to the closed project, a family file on disk.
    said, asked = run("ACTIVATE_DOCUMENT", "documentPath=%s" % FAMILY,
                      activate_reply("MAR-0058 load test", True,
                                     "TRG_AT_Square Ceiling Diffuser_Supply_Plenum Box", "",
                                     "'TRG_AT_...' is now the document in front"))
    sent = asked[0][1] if asked else {}
    check(bool(asked) and asked[0][0] == "run_fragment_show",
          "the switch is sent to Revit - not refused before it")
    check("document" not in sent and "documentPath" not in sent
          and "expectProject" not in sent,
          "and it carries NO pinned model - no document, documentPath or expectProject "
          "(sent %r)" % sorted(k for k in sent if k in ("document", "documentPath",
                                                        "expectProject")))
    check(stated(said) == "ANSWERED", "a switch that happened says ANSWERED - said %r"
          % stated(said))
    check("pinned to is unchanged" in (said or "") and "use this model" in (said or ""),
          "it says the pin did not move, and how to move it")
    check(pinned.title == CLOSED["document"],
          "and the pin did not move - still %r" % pinned.title)

    # ROW 5b-2810: the add-in reads which model is in front before the switch runs, so a
    # switch that worked was told that what it showed is in a window nobody is looking at.
    behind = "is not the model in front in Revit"
    said, _asked = run("ACTIVATE_DOCUMENT", "documentPath=%s" % FAMILY,
                       dict(activate_reply("Project1", True, "Plenum Box", "", "'Plenum Box' is now in front"),
                            wasActiveDocument=False))
    check(stated(said) == "ANSWERED" and behind not in (said or ""),
          "a switch that happened is not said to be in a window nobody is looking at")
    said, _asked = run("OPEN_VIEW", "viewName=Level 1",
                       {"ok": True, "ran": "open-view", "bound": "all as given",
                        "document": CLOSED["document"], "documentPath": CLOSED["documentPath"],
                        "projectKey": "key-closed", "wasActiveDocument": False,
                        "elementsCounted": 10, "provides": {}})
    check(behind in (said or ""), "NEGATIVE: a view opened in a model that is not in front still says so")

    # NEGATIVE: another show card is still aimed at the pin.
    said, asked = run("OPEN_VIEW", "viewName=Level 1",
                      {"ok": True, "ran": "open-view", "bound": "all as given",
                       "document": CLOSED["document"], "documentPath": CLOSED["documentPath"],
                       "projectKey": "key-closed", "wasActiveDocument": True,
                       "elementsCounted": 10, "provides": {}})
    sent = asked[0][1] if asked else {}
    check(sent.get("documentPath") == CLOSED["documentPath"]
          and sent.get("document") == CLOSED["document"],
          "NEGATIVE: OPEN_VIEW is still aimed at the pinned model (sent %r)"
          % sent.get("documentPath"))

    # FAULT 2, AS SEEN: a title, nothing activated - the card's own no.
    said, asked = run("ACTIVATE_DOCUMENT",
                      "documentPath=TRG_PAC_Fireking_GateValve_OSandY_OSF",
                      activate_reply("MAR-0058 load test", False, "", "no file",
                                     'There is no file at "TRG_PAC_Fireking_GateValve_'
                                     'OSandY_OSF", and no document open in this Revit '
                                     'has that title. Nothing was changed.'))
    check(stated(said) == "REFUSED",
          "nothing activated, with the card's reason, says REFUSED - never ANSWERED "
          "(said %r)" % stated(said))
    check("NOTHING WAS DONE - ACTIVATE_DOCUMENT said no: no file" in (said or ""),
          "and says what stopped it, in the card's own word")

    # NEGATIVE: the switch already in front - activated true, no problem.
    said, _asked = run("ACTIVATE_DOCUMENT", "documentPath=%s" % FAMILY,
                       activate_reply("Plenum Box", True, "Plenum Box", "",
                                      "'Plenum Box' was already the document in front"))
    check(stated(said) == "ANSWERED" and "NOTHING WAS DONE" not in (said or ""),
          "NEGATIVE: a switch that happened is never read as a no (said %r)" % stated(said))

    a_reads_own_no(module)


def read_reply(ran, provides):
    return {"ok": True, "ran": ran, "bound": "all as given",
            "document": CLOSED["document"], "documentPath": CLOSED["documentPath"],
            "projectKey": "key-closed", "wasActiveDocument": True,
            "elementsCounted": 10, "provides": provides}


def a_reads_own_no(module):
    """
    Row 5b-2373: SELECT_BY_PARAMETER_VALUE given a match word it does not know
    scanned nothing and said so, under a line that said ANSWERED.

    A READ CARD READS THE SAME AT BOTH DOORS. Until that row revit_read said
    ANSWERED of it and this suite held revit_show to the same word; both say
    REFUSED now, so the pair is what is checked.
    """
    print()
    print("3b. A read that refused what was asked, at revit_read and revit_show")
    pinned = module.pinned

    def at(door, capability, values, provides, ran):
        revit = StandIn(read_reply(ran, provides))
        module.binding.resolve = lambda: revit
        pinned.forget()
        pinned.check(dict(CLOSED))
        out = {}
        said = module._through(getattr(module, door), reply_out=out)(capability, values)
        how = out.get("how")
        return module.word_said(door, out.get("ended"), how)[0], said, out

    word = ("matchMode 'exactly' is not a way of matching this knows, so NOTHING was "
            "scanned.")
    # `scannedWholeModel` is true as the card really sends it: no category was given.
    selected = {"elements": "0 item(s)", "matchedFamilies": "0 entry(ies)", "found": "0",
                "withoutParameter": "0", "ambiguous": "0", "linksSearched": "0",
                "linkedMatches": "0 item(s)", "notNumeric": "0",
                "scannedWholeModel": "True", "refused": word,
                "findings": "1 item(s) [%s]" % word[:60]}
    values = "parameterName=Comments" + chr(10) + "matchText=L1" + chr(10) + "matchMode=exactly"
    rebar = {"meets": "0", "doesNotMeet": "0", "notChecked": "0", "report": "",
             "notHosts": "0 item(s)", "refused": "'x' is not a cover. Nothing was checked",
             "findings": "1 item(s) [x]"}
    for door in ("revit_read", "revit_show"):
        ended, said, out = at(door, "SELECT_BY_PARAMETER_VALUE", values, selected,
                              "select-by-parameter-value")
        check(ended == "REFUSED" and out.get("ended") == "refused",
              "%s: nothing found and the card's own reason says REFUSED (said %r)"
              % (door, ended))
        check("NO ANSWER - SELECT_BY_PARAMETER_VALUE said no: matchMode 'exactly'" in said
              and "found" in said,
              "%s: the reason is said first, and the counts are still printed" % door)
        ended, said, _out = at(door, "CHECK_REBAR_AGAINST_SPEC", "", rebar,
                               "check-rebar-against-spec")
        check(ended == "REFUSED" and "NOTHING WAS DONE" not in said,
              "%s: another card that reads is read the same way (said %r)" % (door, ended))

        # NEGATIVES - in doubt it is an answer.
        ended, said, _out = at(door, "SELECT_BY_PARAMETER_VALUE", values,
                               dict(selected, refused=""), "select-by-parameter-value")
        check(ended == "ANSWERED" and "NO ANSWER" not in said,
              "NEGATIVE %s: 0 found and nothing refused is an answer (said %r)" % (door, ended))
        ended, said, _out = at(door, "SELECT_BY_PARAMETER_VALUE", values,
                               dict(selected, elements="2 item(s) [A, B]", found="2",
                                    refused="3 were passed over"),
                               "select-by-parameter-value")
        check(ended == "ANSWERED" and "NO ANSWER" not in said,
              "NEGATIVE %s: found some and passed over others is an answer (said %r)"
              % (door, ended))


def the_reads_rule(core):
    print()
    print("5. The rule a read's own no is read by")
    rule = getattr(core, "read_refusal", None)
    check(rule is not None, "heron_server_core has a read_refusal to ask")
    if rule is None:
        return

    def card(kind="string", flag=None):
        out = [{"name": "found", "role": "result", "type": "int"},
               {"name": "refused", "role": "accounting", "type": kind},
               {"name": "scannedAll", "role": "accounting", "type": "bool"}]
        return out + ([{"name": flag, "role": "result", "type": "bool"}] if flag else [])

    def reply(found="0", refused="no such name", **more):
        return {"provides": dict({"found": found, "refused": refused,
                                  "scannedAll": "True"}, **more)}

    check(rule(reply(), card()) == "no such name",
          "nothing found and a reason given: the reason")
    check(rule(reply(found="4"), card()) is None, "NEGATIVE: something found")
    for nothing in ("", "(null)", "none", "0", "0 item(s)"):
        check(rule(reply(refused=nothing), card()) is None,
              "NEGATIVE: %r is no reason" % nothing)
    check(rule(reply(refused="2 item(s) [A: not editable, B: not editable]"),
               card("IList<string>")) is None,
          "NEGATIVE: a LIST of what was passed over is not a no to the question")
    check(rule(reply(refused="3"), card("int")) is None, "NEGATIVE: nor is a count")
    check(rule(reply(atRisk="True"), card(flag="atRisk")) is None,
          "NEGATIVE: a flag that is a RESULT and is raised is a finding")
    check(rule(reply(atRisk="False"), card(flag="atRisk")) == "no such name",
          "and one that is down is not")
    check(rule({"provides": {"refused": "x"}}, card()) is None,
          "NEGATIVE: a declared result that did not come back - nothing is assumed")
    check(rule(None, card()) is None and rule(reply(), None) is None,
          "NEGATIVE: no reply or no card - nothing is assumed")


# ------------------------------------------------------------------ 4

def the_rule(core):
    print()
    print("4. The rule the door reads a capability's own no by")
    rule = getattr(core, "shown_refusal", None)
    check(rule is not None, "heron_server_core has a shown_refusal to ask")
    if rule is None:
        return
    provides = [{"name": "activated", "role": "result", "type": "bool"},
                {"name": "activeAfter", "role": "result", "type": "string"},
                {"name": "problem", "role": "accounting", "type": "string"},
                {"name": "findings", "type": "IList<string>"}]

    def reply(activated, after, problem):
        return {"provides": {"activated": activated, "activeAfter": after,
                             "problem": problem, "findings": "1 item(s) [x]"}}

    check(rule(reply("False", "", "no file"), provides) == "no file",
          "every result empty and a reason given: the reason")
    check(rule(reply("True", "Plenum Box", ""), provides) is None,
          "NEGATIVE: a result found - no no")
    check(rule(reply("True", "", "odd"), provides) is None,
          "NEGATIVE: a bool result that reads true is the thing done - no no")
    flagged = provides + [{"name": "leftBehindWritten", "role": "accounting", "type": "bool"}]
    left = reply("False", "", "Revit did not bring it forward")
    left["provides"]["leftBehindWritten"] = "True"
    check(rule(left, flagged) is None,
          "NEGATIVE: any declared flag that reads true (leftBehindWritten) - something "
          "was done, so no no")
    left["provides"]["leftBehindWritten"] = "False"
    check(rule(left, flagged) == "Revit did not bring it forward",
          "every declared flag present and false: the reason")
    del left["provides"]["leftBehindWritten"]
    check(rule(left, flagged) is None,
          "NEGATIVE: a declared flag that did not come back (Report skips a value it "
          "cannot read) is unknown, not false - no no (Codex, PR #2045)")
    left["provides"]["leftBehindWritten"] = "(null)"
    check(rule(left, flagged) is None,
          "NEGATIVE: a declared flag that reads neither true nor false is unknown - no no")
    check(rule(reply("False", "", ""), provides) is None,
          "NEGATIVE: nothing done with no reason given is an answer, not a no")
    check(rule({"provides": {"activated": "False", "problem": "no file"}}, provides) is None,
          "NEGATIVE: a declared result that did not come back - nothing is assumed")
    check(rule(reply("False", "", "no file"), None) is None
          and rule(None, provides) is None,
          "NEGATIVE: no card or no reply - nothing is assumed")
    refused = [{"name": "posted", "role": "result", "type": "bool"},
               {"name": "refused", "role": "accounting", "type": "string"}]
    check(rule({"provides": {"posted": "False", "refused": "no 3D view"}}, refused)
          == "no 3D view",
          "a card that names its reason `refused` is read the same way")


def sdk_version():
    try:
        import mcp                                  # noqa: F401
    except ImportError:
        return None, None
    except BaseException as exc:                    # noqa: BLE001
        return None, "%s: %s" % (type(exc).__name__, exc)
    return "present", None


def main():
    print("Switching the window in front through revit_show (row 5b-2281)")
    print("=" * 64)
    the_wiring()
    the_cards_own_no()
    version, broken = sdk_version()
    if version is None:
        print()
        if FAILURES:
            print("FAILED  %d check(s) that need no SDK" % len(FAILURES))
            return 1
        print("SKIPPED - %s. NOTHING IS PROVEN by sections 3 and 4; exiting %d, which "
              "check-gaps reads as WAITING." % (broken or "no MCP SDK is installed",
                                                SKIPPED))
        return SKIPPED

    import live_revit_guard as GUARD
    import heron_bridge_client as bridge
    guard = GUARD.Guard.around(bridge).install()
    home = tempfile.mkdtemp(prefix="heron-show-switch-")
    had = dict((key, os.environ.get(key)) for key in ("HERON_KNOWLEDGE", "HERON_AUDIT"))
    os.environ["HERON_KNOWLEDGE"] = home
    os.environ["HERON_AUDIT"] = os.path.join(home, "audit")
    real_discovery = bridge.DISCOVERY_DIR
    bridge.DISCOVERY_DIR = os.path.join(home, "bridges")
    os.makedirs(bridge.DISCOVERY_DIR)
    real_runs = getattr(bridge, "RUNS_DIR", None)
    bridge.RUNS_DIR = os.path.join(home, "runs")
    os.makedirs(bridge.RUNS_DIR)
    module = None
    try:
        try:
            import heron_mcp_server as module
        except Exception as exc:                                # noqa: BLE001
            check(False, "the server could be imported: %s: %s" % (type(exc).__name__, exc))
            module = None
        if module is not None:
            core = sys.modules[type(module.server).__module__]
            the_door(module)
            the_rule(core)
            the_reads_rule(core)
        guard.stop()
        print()
        check(not guard.touched(), "the Revit running on this PC was never reached")
    finally:
        if module is not None:
            try:
                del module.binding.resolve
            except AttributeError:
                pass
            module.pinned.forget()
        bridge.DISCOVERY_DIR = real_discovery
        if real_runs is not None:
            bridge.RUNS_DIR = real_runs
        for key, value in had.items():
            if value is None:
                os.environ.pop(key, None)
            else:
                os.environ[key] = value
        shutil.rmtree(home, ignore_errors=True)

    print()
    if FAILURES:
        print("FAILED  %d check(s):" % len(FAILURES))
        for failure in FAILURES:
            print("  - %s" % failure[:200])
        return 1
    print("PASS    a switch is aimed at no model; a switch that did nothing, and a read that "
          "refused, say REFUSED")
    return 0


if __name__ == "__main__":
    sys.exit(main())
