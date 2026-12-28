# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   14
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The read-only door: `revit_read` runs what reads, and nothing else.

    python tests/test_read_door.py

WHAT WAS MISSING
----------------
The add-in has had `run_fragment_read` since D-28 - declared ANALYZE, opening
no transaction, so Revit refuses a change, and since FRAGMENT-ISSUES row
5b-350 counting the model around every read - and only the command line
ever sent it. A chat could reach a READ or ANALYZE fragment through
`revit_change` alone: with Changes switched ON, inside the executor that opens
a transaction. A question about the model needed write permission. And the
server's own text told every chat "Heron can now RUN a read-only fragment",
which was true of the command line and of no chat.

`revit_read` is the door. This suite holds it to these, with no Revit and no
MCP SDK, so CI runs it:

  1. ITS RISK IS ITS OPERATION'S. The registry row says ANALYZE and
     `run_fragment_read`, and the add-in declares that operation ANALYZE -
     read out of the C#, so the two cannot drift apart quietly.
  2. ITS CEILING, OVER THE WHOLE LIBRARY. Every fragment declared READ or
     ANALYZE may go through; every other one is refused, by a sentence that
     says nothing was sent; an unreadable risk is refused too. Counted over
     the real fragments, never a sample.
  3. ITS WIRING, READ AS TEXT. It refuses BEFORE it binds a session or reads
     any code; it sends run_fragment_read and never the write operation or
     `apply`; it aims at the pinned model through the same helper
     revit_change uses; it classifies a failure as a READ; it prints the
     proof status; and the server no longer says reads run without naming
     the door.
  4. THE AUDITOR HAS IT. heron-model-auditor's tool list names the door, and
     its instructions on both hosts say when to use it.
  5. ITS PROOF STATUS IS READ FROM THE FILES. A PROVEN fragment reads as
     PROVEN with its model; a DRAFT one as DRAFT; a folder that is not there
     as "could not be read" - never as either.
  6. WHAT IT DID NOT SEND, IT SAYS. A dictionary reaches a reply as its size
     alone, and REPORT_CONNECTORS answered three of them - `1 entry(ies)`
     each - with the connectors themselves nowhere (Project1, 2026-09-23,
     FRAGMENT-ISSUES 5b-195). `_provides_lines` is lifted out of the server
     and RUN, the way tests/test_parameter_clash.py runs its helper, and must
     name every dictionary that held something on one NOT SENT line.
  7. THE WORDS PATH, READ AS TEXT. `_by_words` lets a capability run only
     after `_runs_as_matched` has checked the door would run the matched
     provider and that its proof is not stale, and every candidate it hands
     back carries its contract.
  8. ARTICLE 11 IS THE CHANGE DOOR'S, NOT THIS ONE'S (D-117). revit_change
     refuses a fragment no current proof stands behind before it binds a
     session; revit_read never asks, because a read keeps nothing.
  9. THE SHOW DOOR, OVER THE WHOLE LIBRARY (2026-10-17). `revit_show` is
     EXECUTE through `run_fragment_show`, which the add-in declares EXECUTE
     and routes to the executor's no-transaction overload. Every fragment
     declared READ, ANALYZE, SUGGEST or EXECUTE may go through it and every
     one above is refused; an EXECUTE fragment refused at revit_read is sent
     to revit_show, never to revit_change. D-124: selecting or zooming
     inside a link is not touching it, so a fragment that works inside one
     (its contract takes `linkName`) goes through with no question first -
     counted over the library. And its wiring, read as text, in the order
     revit_read keeps.
 13. WHAT A DRY RUN MAY BE ASKED OF (D-155, 2026-11-12). A rollback takes
     back what Revit's transactions hold and nothing else, so
     `heron_tools.dry_run_refusal` turns away a card declared EXECUTE,
     PUBLISH or ADMIN and any card that declares `noTransactionOpen` -
     every outcome, and over the whole library - and revit_change asks it
     before a session is bound.

WHAT IT CANNOT DO
-----------------
Call the tool. The server imports the MCP SDK, which CI does not install, so
the tool's behaviour through a real SDK - with a stand-in Revit - is checked
in tests/test_mcp_serves.py, where the SDK is. Whether a read answers
correctly against a real model is a proof, and a proof needs Revit.
"""

import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
REGISTRY_CS = os.path.join(ROOT, "platform", "Heron.Core", "HeronOperationRegistry.cs")
FRAGMENTS = os.path.join(ROOT, "brain", "fragments")
AUDITOR_MD = os.path.join(ROOT, ".claude", "agents", "heron-model-auditor.md")
AUDITOR_TOML = os.path.join(ROOT, ".codex", "agents", "heron-model-auditor.toml")

sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))

import heron_tools as TOOLS                                     # noqa: E402
import heron_bridge_client as CLIENT                            # noqa: E402
import heron_brain as BRAIN                                     # noqa: E402

DOOR = "revit_read"
FAILURES = []


def check(condition, what):
    print("  %-5s %s" % ("ok" if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def read(path):
    with io.open(path, encoding="utf-8") as handle:
        return handle.read()


def card_line(card, key):
    """One top-level `key:` value of a fragment.yaml, or None."""
    with io.open(card, encoding="utf-8", errors="replace") as fh:
        for line in fh:
            if line.startswith(key + ":"):
                return line.split(":", 1)[1].strip().strip("\"'")
    return None


def body_of(text, name):
    """One function's source, from its def to the next top-level def."""
    start = text.find("\ndef %s(" % name)
    if start < 0:
        return None
    rest = text[start + 1:]
    end = re.search(r"\n(?:@server\.tool\(\)\n)?def ", rest)
    return rest[:end.start()] if end else rest


def lifted(text, name):
    """One helper out of the server, compiled and ready to call - or None.

    IMPORTING THE SERVER NEEDS THE MCP SDK, which CI leaves out on purpose,
    so this reads the function as text and runs it alone - the way
    tests/test_parameter_clash.py runs `_parameter_coverage`. Two blank lines
    end a top-level function in that file. A helper renamed, moved or grown a
    dependency on the module around it comes back None, which is ONE clean
    failure below rather than a traceback over the whole section.
    """
    nl = chr(10)
    start = text.find(nl + "def %s(" % name)
    if start < 0:
        return None
    end = text.find(nl + nl + nl, start)
    if end < 0:
        return None
    namespace = {}
    try:
        exec(text[start + 1:end], namespace)              # noqa: S102
    except BaseException:                                 # noqa: BLE001
        return None
    return namespace.get(name)


SHOW = "revit_show"
OPERATIONS_CS = os.path.join(ROOT, "revit", "Heron.Revit.Addin", "RevitOperations.cs")
FRAGMENT_CS = os.path.join(ROOT, "revit", "Heron.Revit.Addin", "RevitFragment.cs")
SHOWN = ("READ", "ANALYZE", "SUGGEST", "EXECUTE")


def show_door(text, cs, door_refusal):
    """Section 9 - the show door, held to the read door's rules one level up."""
    print()
    print("10. The show door: revit_show runs what changes only the screen")
    declared = TOOLS.TOOLS.get(SHOW)
    check(declared == (TOOLS.EXECUTE, "run_fragment_show"),
          "%s is declared EXECUTE, calling run_fragment_show - found %r"
          % (SHOW, declared))
    check(declared is not None and not TOOLS.writes(SHOW),
          "and so it does not count as a write")
    check(cs.get("run_fragment_show") == "Execute",
          "and the add-in declares run_fragment_show Execute - AT its read-only "
          "ceiling, so it runs with Changes OFF")
    # NOT GIVEN BEFORE THE CHAT ASKS: ALWAYS_LOADED's budget had no room for
    # a third door (D-118, heron_tools' comment on it). So a chat finds it by
    # a search, or by revit_read's refusal naming it - checked below.
    check(SHOW not in getattr(TOOLS, "ALWAYS_LOADED", (SHOW,)),
          "and it is one search away rather than in ALWAYS_LOADED - the "
          "budget's answer, so revit_read's refusal must name it")

    routed = re.search(r'case\s+"run_fragment_show"\s*:\s*return\s+([^;]+);',
                       read(OPERATIONS_CS))
    # Since the run guard the executor also takes the registry's risk, so the
    # read path is spelt with `false` as well - the same overload's meaning.
    check(routed is not None
          and routed.group(1).replace(" ", "") in (
              "RevitFragment.Run(app,request)",
              "RevitFragment.Run(app,request,false,HeronOperationRegistry.RiskOf(op))"),
          "the add-in runs it through RevitFragment.Run with writing false - the "
          "path that opens NO transaction, the read door's")
    executor = read(FRAGMENT_CS)
    check("if (ownsTransactions && !writing)" in executor,
          "and a fragment that opens transactions of its own is refused on "
          "every path but the write path - the show door's included")

    # D-125: A FRAGMENT THAT MUST RUN WITH NONE OPEN, AND OPENS NONE, IS NOT
    # THAT FRAGMENT. OPEN_VIEW declared editScopeFailures to get a group with
    # no transaction, and so the show door refused it (5b-498). Its own
    # switch is let through there, and still runs with none open when written.
    check('NoTransactionNeed = "noTransactionOpen"' in executor
          and "if (ownsTransactions || wantsNoTransaction)" in executor
          and "wantsNoTransaction && !writing" not in executor,
          "noTransactionOpen is a switch of its own: the write path runs it with "
          "no transaction open, and nothing refuses it on the read or show path")
    opener = os.path.join(FRAGMENTS, "open-view", "fragment.yaml")
    opener_needs = [n.get("name") for n in (CLIENT.fragment_needs(opener) or [])]
    check("noTransactionOpen" in opener_needs and "editScopeFailures" not in opener_needs,
          "OPEN_VIEW declares noTransactionOpen, not editScopeFailures, so the show "
          "door opens a view with Changes OFF - found %s" % opener_needs)

    # ASKED, NOT CALLED (heron-ship 2a): door_refusal raises for a door the
    # registry does not declare, and on the code as it stood revit_show is
    # not declared - so the loop is skipped and the checks below FAIL on
    # empty lists rather than one traceback ending the run.
    usable = door_refusal is not None and SHOW in TOOLS.TOOLS
    allowed, refused, sent_on, in_links = [], [], [], []
    for name in sorted(os.listdir(FRAGMENTS)):
        card = os.path.join(FRAGMENTS, name, "fragment.yaml")
        if not os.path.isfile(card) or not usable:
            continue
        risk = CLIENT.fragment_risk(card)
        capability = card_line(card, "capability") or name
        said = door_refusal(SHOW, risk, capability)
        if risk in SHOWN:
            allowed.append((name, risk, said))
        elif risk is not None:
            refused.append((name, risk, said))
        if risk == "EXECUTE":
            sent_on.append((name, door_refusal(DOOR, risk, capability)))

        needs = CLIENT.fragment_needs(card) or []
        if risk in SHOWN and "linkName" in [n.get("name") for n in needs]:
            in_links.append((name, risk, said))

    check(len(allowed) > 100 and any(r == "EXECUTE" for _, r, _ in allowed),
          "the library has fragments the show door may run, EXECUTE among them "
          "- %d" % len(allowed))
    check(all(said is None for _, _, said in allowed),
          "every READ, ANALYZE, SUGGEST and EXECUTE fragment may go through - "
          "refused: %r" % [n for n, _, s in allowed if s is not None][:5])
    check(len(refused) > 100 and all(said for _, _, said in refused),
          "every fragment above EXECUTE is refused - %d, let through: %r"
          % (len(refused), [n for n, _, s in refused if not s][:5]))
    check("MODIFY" in set(r for _, r, _ in refused),
          "and the refused include MODIFY - a change needs Changes, and the show "
          "door has no switch in front of it")
    check(all("Nothing has been sent to Revit" in said
              for _, _, said in refused if said),
          "and every refusal says nothing was sent")
    check(bool(sent_on) and all(said and "revit_show" in said
                                and "revit_change" not in said
                                for _, said in sent_on),
          "an EXECUTE fragment refused at revit_read is sent to revit_show, never "
          "to revit_change - which would need Changes for a job that changes "
          "only the screen (%d)" % len(sent_on))

    print()
    print("   D-124 - selecting or zooming inside a link is not touching it")
    # THE OWNER'S ANSWER TO Q-65, 2026-10-17: no confirmation. So a fragment
    # the show door may run goes through it whether or not it works inside a
    # link, and nothing in the door asks first.
    check(any(name == "zoom-to-linked-elements" and risk == "EXECUTE"
              for name, risk, _ in in_links),
          "ZOOM_TO_LINKED_ELEMENTS is an EXECUTE fragment that works inside a "
          "link - found: %r" % [n for n, _, _ in in_links])
    check(bool(in_links) and all(said is None for _, _, said in in_links),
          "and it, and every fragment the show door may run that takes linkName, "
          "goes through with no refusal (%d)" % len(in_links))
    check(not hasattr(TOOLS, "link_refusal") and not hasattr(TOOLS, "LINK_NEEDS"),
          "heron_tools holds nothing back for a link - the hold Q-65 asked for "
          "is gone, not left switched off")

    print()
    print("   Its wiring, read as text")
    body = body_of(text, SHOW)
    check(body is not None and ("@server.tool()\ndef %s(" % SHOW) in text,
          "%s is a tool in the server" % SHOW)
    body = body or ""
    ceiling = body.find("tools.door_refusal(")
    bind = body.find("binding.resolve(")
    source = body.find("fh.read()")
    check(min(ceiling, bind, source) > 0,
          "the ceiling, the session and the source read are where this suite "
          "looks for them")
    check(min(ceiling, bind, source) > 0 and ceiling < bind and ceiling < source,
          "it refuses on its ceiling BEFORE binding a session or reading any code")
    code = "\n".join(line for line in body.splitlines()
                     if not line.lstrip().startswith("#"))
    check('"run_fragment_show"' in code and "run_fragment_write" not in code
          and '"apply"' not in code,
          "it sends run_fragment_show, never the write operation and never `apply`")
    check("_aim_at_pin(args)" in body
          and 'writes=tools.writes("revit_show")' in body
          and "idempotent=not consumes" in body,
          "it aims at the pin, classifies a failure by its own registry row, and "
          "marks a run that consumes the chain not safe to ask twice")
    check("undeclared_values(" in body and "_ignored_lines(undeclared, takeable)" in body
          and ('_provides_lines(reply.get("provides"), reply.get("providesEntries"), '
               'reply.get("providesItems"),') in body
          and "_card_constants(source, card)," in body
          and "whole=_refusals_in(reply, folder))" in body,
          "it names an ignored value and what a fragment did not send, through the "
          "one copy each door uses - with the entries the add-in sent beside the counts")
    check("_proof_line(capability, folder)" in body
          and "Nothing in the model was changed" in body,
          "and says how far it is proven and that nothing in the model was changed")
    check('_by_words(request, "revit_show", values)' in body,
          "the user's words reach it through the same path as the other doors")
    check("unproven_refusal(" not in code,
          "and D-117's refusal of an unproven fragment is not asked - its items 3 "
          "and 4: a run that keeps nothing, like a read, runs a DRAFT and says DRAFT")
    signature = re.search(r"def revit_show\((.*?)\)", text, re.S)
    check(signature is not None and "link_confirmed" not in signature.group(1)
          and "link_refusal" not in body,
          "and it asks for no confirmation before a link - D-124")
    said = body_of(text, "_cannot_run") or ""
    check("revit_show" in said,
          "_cannot_run names the show door beside the other two")

    # ONE SEARCH AWAY, SO THE CHANGE DOOR SAYS WHERE IT IS. With revit_show
    # outside ALWAYS_LOADED, a chat that sends a screen-only job to
    # revit_change meets a refusal first - not proven, or Changes off - and
    # that refusal names the door that runs it.
    change = body_of(text, "revit_change") or ""
    asked = change.find("elsewhere = _shown_elsewhere(root, folder, capability)")
    gate = change.find("unproven_refusal(")
    check(asked > 0 and gate > 0 and asked < gate
          and "unproven += elsewhere" in change,
          "revit_change's refusal of an unproven capability names revit_show "
          "when the capability changes only what is shown")
    check('+ (elsewhere if failure.code == "write_disabled" else "")' in change,
          "and so does its refusal with Changes off, and no other failure")
    helper = body_of(text, "_shown_elsewhere") or ""
    namespace = {"os": os, "tools": TOOLS, "bridge": CLIENT}
    try:
        exec(helper, namespace)                           # noqa: S102
        shown = namespace.get("_shown_elsewhere")
    except BaseException:                                 # noqa: BLE001
        shown = None
    check(shown is not None, "_shown_elsewhere is a helper of its own, run here")
    if shown is not None:
        executes = shown(ROOT, "zoom-to-linked-elements", "ZOOM_TO_LINKED_ELEMENTS")
        modifies = shown(ROOT, "isolate-elements", "ISOLATE_ELEMENTS")
        unknown = shown(ROOT, "no-such-fragment", "NOTHING")
        check("revit_show" in executes and "Changes off" in executes,
              "an EXECUTE capability is sent to revit_show - %r" % executes)
        check(modifies == "" and unknown == "",
              "and a MODIFY one, or one whose risk cannot be read, is sent "
              "nowhere - %r, %r" % (modifies, unknown))
    # The list is written by one helper since 2026-11-28, for a whole method
    # and for each stage of a long one alike, so the sentence is held there
    # and both answers are held to use it.
    method = body_of(text, "heron_method") or ""
    by_stage = body_of(text, "_method_by_stage") or ""
    listed = body_of(text, "_method_uses") or ""
    check("EXECUTE through revit_show" in listed
          and "_method_uses(" in method and "_method_uses(" in by_stage,
          "heron_method's list of a job's capabilities - whole, or a stage's "
          "- says EXECUTE runs through revit_show")

    disk_doors(text, cs)


def disk_doors(text, cs):
    """
    Section 11 - what the two switch-off doors refuse beyond a risk word: code
    that writes to disk (row 5b-591) and code that opens a transaction of its
    own (row 5b-592). Asked, not called, on the code as it stood.
    """
    print()
    print("11. Nothing written to disk, and no transaction of a fragment's own")
    disk = getattr(TOOLS, "disk_refusal", None)
    writes = getattr(TOOLS, "writes_to_disk", None)
    check(disk is not None and writes is not None,
          "heron_tools has writes_to_disk and disk_refusal to ask")
    if disk is not None and writes is not None:
        check(writes("familyDocument.SaveAs(path, options);") == ".SaveAs"
              and writes("System.IO.File.WriteAllText(p, s);") == "File.WriteAllText"
              and writes("using (var w = new StreamWriter(p)) { }") == "new StreamWriter",
              "a SaveAs, a File write and a StreamWriter are each seen")
        for call in ("document.ExportImage(options);", "document.SaveAsCloudModel(a, b, c, d);",
                     "File.AppendText(path);", "File.CreateText(path);", "File.OpenWrite(path);"):
            check(writes(call) is not None, "and so is %s" % call)
        check(writes("// it calls SaveAs(path) after\nvar s = \"File.Delete(\";") is None
              and writes("var v = @\"x.Export(\"\"y\"\")\";") is None,
              "a comment or a string that names one is not one")
        refused = disk("revit_show", "SOMETHING", "doc.Export(folder, name, options);")
        check(bool(refused) and "Nothing has been sent to Revit" in refused
              and "revit_show" in refused and "Publish" in refused,
              "the refusal names the door, says nothing was sent, and names Publish")

        # OVER THE LIBRARY: every fragment either door may run that writes to
        # disk is refused at both - and OPEN_FAMILY_FOR_EDITING, which writes
        # a .rfa with overwrite on, is one of them.
        writing = []
        for folder in sorted(os.listdir(FRAGMENTS)):
            card = os.path.join(FRAGMENTS, folder, "fragment.yaml")
            code = os.path.join(FRAGMENTS, folder, "impl", "any", "fragment.cs")
            if not (os.path.isfile(card) and os.path.isfile(code)):
                continue
            level = TOOLS.level_named(CLIENT.fragment_risk(card))
            if level is None or level > TOOLS.EXECUTE:
                continue
            source = read(code)
            if writes(source):
                writing.append(folder)
                check(bool(disk("revit_read", folder, source))
                      and bool(disk("revit_show", folder, source)),
                      "%s writes to disk, and both switch-off doors refuse it" % folder)
        check("open-family-for-editing" in writing,
              "OPEN_FAMILY_FOR_EDITING is among them - found %s" % writing)

    for door in ("revit_read", "revit_show"):
        body = body_of(text, door) or ""
        asked = body.find('tools.disk_refusal("%s", capability, source)' % door)
        bind = body.find("binding.resolve(")
        check(asked > 0 and bind > 0 and asked < bind,
              "%s asks disk_refusal with its own name BEFORE it binds a session" % door)

    # THE ADD-IN'S HALF, for any caller: a source that opens a transaction is
    # refused on the read and show paths, and wherever noTransactionOpen is
    # declared - before the script runs.
    executor = read(FRAGMENT_CS)
    asked = executor.find("HeronSourceScan.OpensTransaction(source)")
    # D-192 added noGroupOpen to the same refusal - the one widening let here.
    found = re.search(r"opens != null && !ownsTransactions && \(!writing \|\| wantsNoTransaction"
                      r"(?: \|\| wantsNoGroup)?\)", executor)
    gate = found.start() if found else -1
    first_run = executor.find("RunScript(script, globals, name, out state)")
    check(asked > 0 and gate > asked and first_run > gate,
          "RevitFragment reads the source for a transaction of its own and refuses it on "
          "the read and show paths, or under noTransactionOpen, before anything runs")
    check('"opens_own_transaction"' in executor
          and "opens_own_transaction" in read(os.path.join(
              ROOT, "mcp", "server", "heron_failure.py")),
          "and the refusal has a code of its own, which heron_failure classifies")
    check(cs.get("run_fragment_show") == "Execute",
          "(the show path it guards is still run_fragment_show, at Execute)")

    # THE ISOLATE HINT ONLY UNDER AN ISOLATE: under any other change it would
    # read as a way round the refusal.
    hint = "revit_isolate_temporary"
    other = TOOLS.door_refusal("revit_show", "MODIFY", "DELETE_ELEMENTS") or ""
    isolate = TOOLS.door_refusal("revit_show", "MODIFY", "ISOLATE_ELEMENTS") or ""
    check(hint in isolate and hint not in other,
          "revit_show's refusal of a MODIFY capability names revit_isolate_temporary for "
          "ISOLATE_ELEMENTS and for no other change")


def change_floor(text, door_refusal):
    """
    12. THE CHANGE DOOR HAS A FLOOR (FRAGMENT-ISSUES 5b-1161, its first part).
    revit_change ran a capability that only reads as a change - behind the
    Changes switch, inside a transaction group, in front of the Keep box -
    because it asked `risk_refusal`, which lets every runnable risk through,
    and never the doors' own table. `below_refusal` is that floor: pure, so
    every outcome runs here and over the library; the wiring is read as text,
    and the call through a real SDK is tests/test_mcp_serves.py's.
    """
    print()
    print("12. The change door's floor: a read is not a change (5b-1161)")
    below = getattr(TOOLS, "below_refusal", None)
    check(below is not None, "heron_tools has a below_refusal to ask")
    if below is None:
        # So everything under it still RUNS and FAILS (heron-ship 2a).
        def below(_door, _declared, _capability):
            return None
    change = "revit_change"
    for word in ("READ", "ANALYZE"):
        said = below(change, word, "COUNT_THE_DUCTS") or ""
        check(bool(said), "a capability declared %s is refused at %s" % (word, change))
        check("revit_read runs it" in said and "Nothing has been sent to Revit" in said,
              "and the refusal names the door that runs it, and says nothing was sent: "
              "%s" % said[:110])
        check("Changes" in said and "Keep or Discard" in said,
              "and why: there it would need Changes and could meet the Keep box (%s)"
              % word)
        check(below(change, word.lower(), "X") is not None,
              "whatever the case its risk word is written in (%s)" % word.lower())
    for word in ("MODIFY", "PUBLISH", "ADMIN"):
        check(below(change, word, "X") is None,
              "%s is what %s is for - the floor says nothing" % (word, change))
    for word in ("EXECUTE", "SUGGEST"):
        check(below(change, word, "X") is None,
              "%s is NOT refused there - recorded, not decided: a saved command above "
              "ANALYZE runs through %s (docs/49 s2), row 5b-1161 stays open" % (word, change))
    check(below(change, None, "X") is None and below(change, "banana", "X") is None,
          "an unreadable risk is not this function's to refuse - risk_refusal has it, first")
    for door in ("revit_read", "revit_show"):
        check(below(door, "READ", "X") is None,
              "%s does not write, so it has no floor - a read there costs no switch" % door)
    check(TOOLS.risk_of("revit_read") == TOOLS.ANALYZE,
          "the floor is the read door's own ceiling, read from the table (ANALYZE today)")

    # OVER THE LIBRARY, AND NEVER INTO A DEAD END: every card the floor sends
    # away must be one the door it names really runs - its ceiling lets it
    # through, and its code writes nothing to disk.
    sent, stranded, kept = [], [], []
    disk = getattr(TOOLS, "disk_refusal", None)
    for name in sorted(os.listdir(FRAGMENTS)):
        card = os.path.join(FRAGMENTS, name, "fragment.yaml")
        if not os.path.isfile(card):
            continue
        risk = CLIENT.fragment_risk(card)
        capability = card_line(card, "capability") or name
        if not below(change, risk, capability):
            if risk in ("READ", "ANALYZE"):
                kept.append(name)
            continue
        sent.append(name)
        code = os.path.join(FRAGMENTS, name, "impl", "any", "fragment.cs")
        source = read(code) if os.path.isfile(code) else ""
        if (door_refusal is not None and door_refusal("revit_read", risk, capability)) \
                or (disk is not None and disk("revit_read", capability, source)):
            stranded.append(name)
    check(len(sent) > 100 and not kept,
          "every one of the library's READ and ANALYZE cards is sent to the read door "
          "(%d sent, still let through: %s)" % (len(sent), kept[:3] or "none"))
    check(not stranded,
          "and the read door runs every one of them - none is refused at both doors%s"
          % ("" if not stranded else ": " + ", ".join(stranded[:5])))

    body = body_of(text, change) or ""
    floor = body.find('tools.below_refusal(\n        "revit_change"')
    level = body.find("bridge.risk_refusal(")
    proof = body.find("bridge.unproven_refusal(")
    bound = body.find("binding.resolve(")
    check(floor > 0, "revit_change asks the floor")
    check(0 < level < floor,
          "after risk_refusal, which refuses a risk nobody can read")
    check(0 < floor < proof and floor < bound,
          "and before the proof is asked for or a session is bound - a read sent to "
          "its own door costs nothing and is not told to be PROVEN first")
    after = body[floor:floor + 400] if floor > 0 else ""
    check('return _ended("refused", below)' in after,
          "and the call ends 'refused' on the activity list, nothing having been sent")

    # THE WORDS PATH MUST NOT HAND BACK A DOOR THAT REFUSES (the review of
    # 5b-1161). Read as text here; tests/test_mcp_serves.py calls it.
    words = body_of(text, "_by_words") or ""
    runs = body_of(text, "_door_that_runs") or ""
    check('tools.below_refusal(door, risk, capability)' in runs and '"revit_read"' in runs,
          "the server asks the floor which door runs a capability it lists")
    check("_door_that_runs(door, risk, name)" in words
          and words.count("marked(") >= 3,
          "and the hand-back marks the best match and every other candidate with it")
    check("revit_read for " in words and "if elsewhere:" in words,
          "and its closing sentence names revit_read whenever one listed is a read")


def dry_run_floor(text):
    """
    13. WHAT A DRY RUN MAY BE ASKED OF (D-155, the review of 2026-11-12).
    `revit_change(dry_run=true)` runs a change and rolls it back, and a
    rollback takes back what Revit's transactions hold and nothing else. The
    door refused only a Publish or Admin job, so an EXECUTE card - a view
    opened, a tab closed, a family written to disk - went to Revit and came
    back "tried ... and rolled back". `dry_run_refusal` is the rule: pure,
    so every outcome runs here and over the library; the wiring is read as
    text, and the call through a real SDK is tests/test_mcp_serves.py's.
    """
    print()
    print("13. A dry run only of what a rollback takes back (D-155)")
    refusal = getattr(TOOLS, "dry_run_refusal", None)
    check(refusal is not None, "heron_tools has a dry_run_refusal to ask")
    if refusal is None:
        # So everything under it still RUNS and FAILS (heron-ship 2a).
        def refusal(_declared, _needs, _capability, _outside=None):
            return None
    need = getattr(TOOLS, "NO_TRANSACTION_NEED", None)
    executor = read(FRAGMENT_CS)
    check(need is not None
          and 'NoTransactionNeed = "%s"' % need in executor,
          "and names the need a card declares to run with no transaction open, in the "
          "add-in's own spelling - found %r" % (need,))
    plain = [{"name": "document", "type": "Document"}]
    none_open = plain + [{"name": need or "noTransactionOpen", "type": "bool"}]

    check(refusal("MODIFY", plain, "RENAME_VIEWS") is None,
          "a MODIFY card that opens nothing of its own may be tried")
    for word in ("EXECUTE", "PUBLISH", "ADMIN"):
        said = refusal(word, plain, "SOME_JOB") or ""
        check(bool(said) and "Nothing has been sent to Revit" in said and "SOME_JOB" in said,
              "a card declared %s is refused as a dry run, and the refusal says nothing "
              "was sent: %s" % (word, said[:90]))
        check(refusal(word.lower(), plain, "X") is not None,
              "whatever the case its risk word is written in (%s)" % word.lower())
    said = refusal("MODIFY", none_open, "SOME_JOB") or ""
    check(bool(said) and "Nothing has been sent to Revit" in said
          and (need or "noTransactionOpen") in said,
          "a card that declares %s is refused whatever its risk - nothing it does is "
          "inside a transaction to roll back: %s" % (need, said[:90]))
    check(refusal(None, plain, "X") is not None and refusal("banana", plain, "X") is not None,
          "a risk nobody can read is refused - never guessed to be something a rollback "
          "takes back")
    check(refusal("MODIFY", None, "X") is not None,
          "and so is a card whose needs cannot be read")
    check("dry run cannot take one back" in (refusal("PUBLISH", plain, "X") or ""),
          "a Publish job keeps the sentence D-155 gave it")
    said = refusal("ADMIN", plain, "ADD_PROJECT_PARAMETER") or ""
    check("export" not in said and "sync" not in said and "Admin job" in said
          and "dry run cannot take one back" in said and "rolling the model back" in said,
          "an Admin job is refused for being one, with why a rollback does not cover it, never "
          "for an export or a sync it does not do (issue #2164): %s" % said[:110])
    check("revit_read" in said,
          "and is told how to look before changing")
    # A MODIFY JOB REVIT KEEPS OUTSIDE ITS UNDO SAYS SO ON ITS CARD (row 5b-2463).
    try:
        said = refusal("MODIFY", plain, "SOME_JOB", "The colours would stay.") or ""
        bare = refusal("MODIFY", plain, "SOME_JOB", "") or ""
    except TypeError:
        said = bare = ""
    check("Nothing has been sent to Revit" in said and "SOME_JOB" in said
          and said.endswith("The colours would stay."),
          "a card that says no-dry-run is refused in the card's own words: %s" % said[:110])
    check("Nothing has been sent to Revit" in bare, "and so is one that gives no reason")
    outside = getattr(CLIENT, "fragment_no_dry_run", lambda _card: None)
    check("outside its undo" in (outside(os.path.join(
              FRAGMENTS, "show-analysis-heatmap", "fragment.yaml")) or ""),
          "the heat map's card says it, and why")
    check(outside(os.path.join(FRAGMENTS, "color-by-parameter", "fragment.yaml")) is None,
          "and a card without the line may be tried")
    check(all("revit_show" not in (refusal(word, plain, "X") or "")
              for word in ("EXECUTE", "PUBLISH", "ADMIN")),
          "the rule names no other door - which door runs an EXECUTE card is the "
          "server's to say, card by card (row 5b-591)")

    # OVER THE LIBRARY: every card a rollback cannot take back is refused,
    # and every MODIFY card that declares nothing of the kind may be tried.
    tried, turned, wrong = [], [], []
    for name in sorted(os.listdir(FRAGMENTS)):
        card = os.path.join(FRAGMENTS, name, "fragment.yaml")
        if not os.path.isfile(card):
            continue
        risk = CLIENT.fragment_risk(card)
        needs = CLIENT.fragment_needs(card)
        level = TOOLS.level_named(risk)
        if level is None or level < TOOLS.EXECUTE:
            continue                    # below_refusal's, or risk_refusal's
        declares = any(n.get("name") == (need or "noTransactionOpen") for n in needs or [])
        said = refusal(risk, needs, card_line(card, "capability") or name, outside(card))
        expected = (level != TOOLS.MODIFY or declares or needs is None
                    or card_line(card, "no-dry-run") is not None)
        if bool(said) != expected:
            wrong.append("%s (%s)" % (name, risk))
        (turned if said else tried).append(name)
    check(not wrong,
          "over the library: EXECUTE, PUBLISH, ADMIN and every card declaring %s are "
          "refused, every other MODIFY card may be tried (%d refused, %d may be tried) - "
          "wrong: %s" % (need, len(turned), len(tried), ", ".join(wrong[:5]) or "none"))
    for name in ("open-view", "open-family-for-editing", "close-view-tabs",
                 "activate-document", "open-render-dialog"):
        check(name in turned, "%s is among the refused" % name)

    body = body_of(text, "revit_change") or ""
    asked = body.find("tools.dry_run_refusal(")
    level = body.find("bridge.risk_refusal(")
    bound = body.find("binding.resolve(")
    left = body.find("_sent()")
    check(asked > 0, "revit_change asks the rule")
    check(text.count("tools.dry_run_refusal(") == text.count("bridge.fragment_no_dry_run(card)") == 2,
          "here and for a job's step, each with the card's own no-dry-run line")
    check(0 < level < asked < bound and asked < left,
          "after risk_refusal, and before a session is bound or anything is sent")
    check('operation != "run_fragment_write"' not in body,
          "and no longer decides it by the operation's name, which is "
          "run_fragment_write for an EXECUTE card too")


def transaction_floor(text):
    """
    13b. AN EXECUTE CARD THAT CANNOT RUN INSIDE A TRANSACTION (row 5b-2269).
    revit_change sent ACTIVATE_DOCUMENT into one and Revit refused
    OpenAndActivateDocument - "The active document is currently modifiable".
    `transaction_refusal` is the rule: pure, so every outcome runs here and over
    the library; the wiring is read as text.
    """
    print()
    print("13b. An EXECUTE card Revit refuses inside a transaction is sent to revit_show (5b-2269)")
    refusal = getattr(TOOLS, "transaction_refusal", None)
    check(refusal is not None, "heron_tools has a transaction_refusal to ask")
    if refusal is None:
        def refusal(_declared, _needs, _source, _capability):
            return None
    plain = [{"name": "doc", "type": "Document"}]
    call = "var opened = uidoc.Application.OpenAndActivateDocument(path);"
    said = refusal("EXECUTE", plain, call, "ACTIVATE_DOCUMENT") or ""
    check("Nothing has been sent to Revit" in said and "revit_show" in said
          and "OpenAndActivateDocument" in said and "ACTIVATE_DOCUMENT" in said,
          "an EXECUTE card calling OpenAndActivateDocument, declaring nothing, is refused "
          "and pointed at revit_show: %s" % said[:90])
    check(refusal("EXECUTE", plain, "var d = doc.EditFamily(family);", "X") is not None,
          "and so is one calling EditFamily")
    for need in ("noTransactionOpen", "noGroupOpen", "editScopeFailures"):
        check(refusal("EXECUTE", plain + [{"name": need}], call, "X") is None,
              "a card that declares %s says how it runs, and is not refused" % need)
    check(refusal("MODIFY", plain, call, "X") is None,
          "only EXECUTE is this rule's - a MODIFY card is the add-in's to run or refuse")
    check(refusal("EXECUTE", plain, "// OpenAndActivateDocument(path) is refused here\n"
                  "var s = \"OpenAndActivateDocument(\";", "X") is None,
          "a comment or a string naming the call is not a call")
    check(refusal("EXECUTE", None, call, "X") is None,
          "unreadable needs are the contract check's to refuse, not this rule's")
    check(refusal("EXECUTE", plain, "uidoc.Selection.SetElementIds(ids);", "X") is None,
          "an EXECUTE card that makes no such call still runs through revit_change "
          "(row 5b-1161 is the owner's)")

    caught, wrong = [], []
    for name in sorted(os.listdir(FRAGMENTS)):
        card = os.path.join(FRAGMENTS, name, "fragment.yaml")
        source_path = os.path.join(FRAGMENTS, name, "impl", "any", "fragment.cs")
        if not (os.path.isfile(card) and os.path.isfile(source_path)):
            continue
        if (card_line(card, "heron-status") or "").upper() in ("DEPRECATED", "ARCHIVED"):
            continue
        said = refusal(CLIENT.fragment_risk(card), CLIENT.fragment_needs(card),
                       read(source_path), card_line(card, "capability") or name)
        if said:
            caught.append(name)
    for name in ("open-family-for-editing", "open-view", "close-view-tabs"):
        if name in caught:
            wrong.append(name)
    check("activate-document" in caught,
          "over the library: activate-document is refused (caught: %s)" % ", ".join(caught))
    check(not wrong, "and none of the EXECUTE cards that run here today is - wrong: %s"
          % (", ".join(wrong) or "none"))

    body = body_of(text, "revit_change") or ""
    asked = body.find("tools.transaction_refusal(")
    bound = body.find("binding.resolve(")
    check(0 < asked < bound, "revit_change asks the rule before a session is bound")
    check(body.rfind("_from_chat()", 0, asked) > 0,
          "for a chat's call - the Commands panel has no show door to name")


# A CARD THAT UNLOADS A LINK, OR DELETES ONE, CANNOT BE TRIED BY RUN-THEN-
# ROLL-BACK (GitHub issue #1057, research note 51 section 4, 2026-11-20). A
# link's document is not one of the model's transactions: deleting a link type
# unloads its document, unloading does the same, and a rollback is not known to
# load it again - so a dry run, a proof's trial, D-142's measured delete and a
# Discard could each leave the link gone while saying the model is as it was.
# Not run in Revit (NEEDS-CHECKING group OS, OS13). Every LIVE card whose C#
# does either is named here, with the reason it may stand; a new one fails
# until somebody has looked. Each entry must still do it, or the list lies.
KNOWN_LINK_REMOVERS = {
    "reload-links": "DRAFT v3: its first finding says Revit's Undo and Discard "
                    "cannot take it back (row 73, Group OQ's OQ7 and OQ8), and "
                    "Revit refuses it inside Heron's group (row 5b-1408, issue "
                    "#941) - how it is ever run is the owner's",
}

# What "unloads or deletes a link" means in a card's C#, comments and strings
# taken out first.
_LINK_REMOVAL = (
    re.compile(r"\.\s*Unload\s*\("),
    re.compile(r"\.\s*UnloadLocally\s*\("),
    re.compile(r"RevitLinkType[^;]{0,200}\.\s*Delete\s*\("),
    re.compile(r"\.\s*Delete\s*\([^;]{0,120}(?:linkType|LinkType|linkInstance|LinkInstance)"),
)


def _code_only(text):
    """C# with comments removed and string contents blanked."""
    text = re.sub(r"/\*.*?\*/", " ", text, flags=re.S)
    text = re.sub(r"//[^\n]*", " ", text)
    return re.sub(r'"(?:\\.|[^"\\\n])*"', '""', text)


def link_removers():
    """14. No new card unloads or deletes a link unseen (#1057)."""
    print()
    print("14. A card that unloads or deletes a link is named, never slipped in (#1057)")
    found = {}
    for name in sorted(os.listdir(FRAGMENTS)):
        card = os.path.join(FRAGMENTS, name, "fragment.yaml")
        if not os.path.isfile(card):
            continue
        if (card_line(card, "heron-status") or "").upper() in ("DEPRECATED", "ARCHIVED"):
            continue
        impl = os.path.join(FRAGMENTS, name, "impl")
        for folder, _, files in os.walk(impl):
            for one in files:
                if not one.endswith(".cs"):
                    continue
                code = _code_only(read(os.path.join(folder, one)))
                if any(pattern.search(code) for pattern in _LINK_REMOVAL):
                    found[name] = True
    unnamed = sorted(n for n in found if n not in KNOWN_LINK_REMOVERS)
    check(not unnamed,
          "every live card whose C# unloads or deletes a link is named, with its reason "
          "- unnamed: %s" % (", ".join(unnamed) or "none"))
    stale = sorted(n for n in KNOWN_LINK_REMOVERS if n not in found)
    check(not stale,
          "and every card named still does it - stale: %s" % (", ".join(stale) or "none"))
    planted = _code_only("// linkType.Unload(null);\nvar s = \"x.Unload(\";\n")
    check(not any(p.search(planted) for p in _LINK_REMOVAL),
          "a comment or a string that names it is not the call")
    check(any(p.search(_code_only("try { linkType.Unload(null); } catch { }"))
              for p in _LINK_REMOVAL)
          and any(p.search(_code_only("doc.Delete(linkType.Id);")) for p in _LINK_REMOVAL),
          "and the call itself is found, an unload and a delete of a link type alike")


def session_reads(text):
    """Section 15 - a read of the whole Revit session is aimed at no model (5b-1887)."""
    print()
    print("15. A read of the Revit session answers whatever the pin (row 5b-1887)")
    body = body_of(text, "revit_read") or ""
    code = "\n".join(line for line in body.splitlines()
                     if not line.lstrip().startswith("#"))
    check("session_read = _reads_the_session(capability)" in code,
          "revit_read asks whether the card reads the whole session")
    guarded = re.search(r"if not session_read:\s*\n\s*_aim_at_pin\(args\)", code)
    check(guarded is not None,
          "and aims at the pinned model only when it does not - so a closed pinned "
          "model cannot refuse it")
    check("wrong_model = None if session_read else pinned.check(reply)" in code,
          "its reply neither sets the pin nor is refused by it")
    check("wrong_model = pinned.check(reply)" not in code,
          "and no unguarded pin check is left on the read door")

    listed = re.search(r"SESSION_READS = frozenset\(\{([^}]*)\}\)", text)
    names = re.findall(r'"([A-Z_]+)"', listed.group(1)) if listed else []
    check("REPORT_OPEN_DOCUMENTS" in names,
          "REPORT_OPEN_DOCUMENTS is on the list of session reads - found %r" % (names,))
    for capability in names:
        card = None
        for folder in sorted(os.listdir(FRAGMENTS)):
            path = os.path.join(FRAGMENTS, folder, "fragment.yaml")
            if os.path.isfile(path) and card_line(path, "capability") == capability:
                card = os.path.join(FRAGMENTS, folder)
                break
        check(card is not None, "%s names a card in the library" % capability)
        if card is None:
            continue
        check(card_line(os.path.join(card, "fragment.yaml"), "risk") == "READ",
              "%s is a READ - nothing that changes a model is let past the pin" % capability)
        source = os.path.join(card, "impl", "any", "fragment.cs")
        cs = _code_only(read(source)) if os.path.isfile(source) else ""
        check(re.search(r"foreach\s*\(\s*Document\s+\w+\s+in\s+app\.Documents\s*\)", cs) is not None,
              "%s's C# reads every document of the application - its answer is the "
              "session's, whichever model it runs in" % capability)

    asks = lifted(text, "_reads_the_session")
    check(asks is not None, "the question is one helper, lifted and run here")
    if asks is not None:
        namespace = asks.__globals__
        namespace["SESSION_READS"] = frozenset(names)
        check(asks(" report_open_documents ") is True,
              "a session read is known by its capability, in any case and spacing")
        check(asks("LIST_MATERIALS") is False and asks("") is False,
              "NEGATIVE: a read of one model, and no capability at all, are not")


def main():
    # ASK BEFORE CALLING - heron-ship 2a. On the code as it stood these names
    # do not exist, and a traceback would replace every failure below.
    door_refusal = getattr(TOOLS, "door_refusal", None)
    proof_status = getattr(BRAIN, "proof_status", None)

    print("1. Its risk is its operation's")
    declared = TOOLS.TOOLS.get(DOOR)
    check(declared is not None, "%s is declared in heron_tools.TOOLS" % DOOR)
    check(declared == (TOOLS.ANALYZE, "run_fragment_read"),
          "as ANALYZE, calling run_fragment_read - found %r" % (declared,))
    check(declared is not None and not TOOLS.writes(DOOR),
          "and so it does not count as a write")
    cs = dict(re.findall(r'\{\s*"([A-Za-z_]+)"\s*,\s*HeronRisk\.([A-Za-z]+)\s*\}',
                         read(REGISTRY_CS)))
    check(cs.get("run_fragment_read") == "Analyze",
          "and the add-in declares run_fragment_read Analyze - below its "
          "read-only ceiling, so it runs with Changes OFF")

    print()
    print("2. Its ceiling, over every fragment in the library")
    check(door_refusal is not None, "heron_tools has a door_refusal to ask")
    allowed, refused, unreadable = [], [], []
    for name in sorted(os.listdir(FRAGMENTS)):
        card = os.path.join(FRAGMENTS, name, "fragment.yaml")
        if not os.path.isfile(card):
            continue
        risk = CLIENT.fragment_risk(card)
        if door_refusal is None:
            continue
        said = door_refusal(DOOR, risk, card_line(card, "capability") or name)
        if risk is None:
            unreadable.append((name, said))
        elif risk in ("READ", "ANALYZE"):
            allowed.append((name, said))
        else:
            refused.append((name, risk, said))

    # Neither half may be empty, or the two checks after it pass on nothing.
    check(len(allowed) > 100,
          "the library has READ and ANALYZE fragments to let through - %d"
          % len(allowed))
    check(len(refused) > 100,
          "and fragments above ANALYZE to refuse - %d" % len(refused))
    check(all(said is None for _, said in allowed),
          "every READ and ANALYZE fragment may go through - refused: %r"
          % [n for n, s in allowed if s is not None][:5])
    check(all(said for _, _, said in refused),
          "every fragment above ANALYZE is refused - let through: %r"
          % [n for n, _, s in refused if not s][:5])
    kinds = sorted(set(risk for _, risk, _ in refused))
    check("EXECUTE" in kinds and "MODIFY" in kinds,
          "and the refused include EXECUTE as well as MODIFY - a selection "
          "change needs no transaction, so Revit would not stop it (%s)"
          % ", ".join(kinds))
    check(all("Nothing has been sent to Revit" in said
              for _, _, said in refused if said),
          "and every refusal says nothing was sent")
    check(unreadable == [],
          "every fragment declares a risk the client can read - unreadable: %r"
          % [n for n, _ in unreadable][:5])
    if door_refusal is not None:
        check(door_refusal(DOOR, None, "X") is not None
              and door_refusal(DOOR, "banana", "X") is not None,
              "an unreadable or unknown risk is REFUSED, never read as READ")
        check(door_refusal(DOOR, "analyze", "X") is None,
              "and a risk word is read without regard to case")

    proven = [n for n, _ in allowed
              if (card_line(os.path.join(FRAGMENTS, n, "fragment.yaml"),
                            "heron-status") or "").upper() == "PROVEN"]
    print("        (%d of the %d that may go through are PROVEN - derived, "
          "not typed)" % (len(proven), len(allowed)))

    print()
    print("3. Its wiring, read as text")
    text = TOOLS.server_text()
    body = body_of(text, DOOR)
    check(body is not None, "%s is a function in the server" % DOOR)
    body = body or ""
    check(("@server.tool()\ndef %s(" % DOOR) in text,
          "and it is registered as a tool")

    # EVERY POSITION IS CHECKED FOR PRESENCE BEFORE IT IS COMPARED - `find`
    # returns -1 for a string that is not there, and `a < b` then passes
    # loudest when the guard it orders has been deleted (heron-ship 2a).
    ceiling = body.find("tools.door_refusal(")
    bind = body.find("binding.resolve(")
    source = body.find("fh.read()")
    check(ceiling > 0, "it ASKS the registry for its ceiling rather than "
                       "carrying a list of risks")
    check(bind > 0 and source > 0,
          "the session binding and the source read are where this suite "
          "looks for them")
    check(ceiling > 0 and bind > 0 and ceiling < bind,
          "it refuses BEFORE binding a session - a refusal touches nothing")
    check(ceiling > 0 and source > 0 and ceiling < source,
          "and before reading the fragment's code")
    check("bridge.fragment_risk(" in body,
          "and the fragment's risk is read by the client's one reader of it")
    # CODE, NOT COMMENTS: the body explains in words why it never sends
    # `apply`, and a comment naming the flag is not the flag being sent.
    code = "\n".join(line for line in body.splitlines()
                     if not line.lstrip().startswith("#"))
    check('"run_fragment_read"' in code and "run_fragment_write" not in code,
          "it sends run_fragment_read, and never the write operation")
    check('"apply"' not in code,
          "and never `apply` - there is no transaction to keep")
    check("_aim_at_pin(args)" in body,
          "it aims at the pinned model")
    change = body_of(text, "revit_change") or ""
    check("_aim_at_pin(args)" in change,
          "through the SAME helper revit_change uses - one copy of the aim")
    aim = body_of(text, "_aim_at_pin") or ""
    check(all(line in aim for line in ('args["expectProject"] = pinned.project_information_id or ""',
                                        'args["document"] = pinned.title',
                                        'args["documentPath"] = pinned.document_path')),
          "and that helper carries all three identities")
    check('writes=tools.writes("revit_read")' in body,
          "a failure is classified by the registry's answer for THIS tool - "
          "a lost reply to a read is safe to ask again")
    check("_proof_line(capability, folder)" in body,
          "it prints how far the capability is proven")
    check("Nothing in the model was changed" in body,
          "and says, every time, that nothing was changed")

    print()
    print("4. The server no longer says reads run without naming the door")
    live = [line for line in text.splitlines()
            if "Heron can now RUN a read-only fragment" in line
            and not line.lstrip().startswith("#")]
    check(not live,
          "the sentence that told every chat reads could run is gone from "
          "live code")
    said = body_of(text, "_cannot_run") or ""
    check("revit_read" in said,
          "and _cannot_run names the door a chat reads through")
    check("WRITES" in said and "revit_change" in said,
          "while still saying a fragment that WRITES goes through "
          "revit_change")

    print()
    print("5. The auditor has the door, on both hosts")
    md = read(AUDITOR_MD)
    head = md.split("---", 2)[1] if md.startswith("---") else ""
    tools_line = re.search(r"^tools:\s*(.+)$", head, re.M)
    listed = [t.strip() for t in tools_line.group(1).split(",")] if tools_line else []
    check("mcp__heron__revit_read" in listed,
          "heron-model-auditor's tool list names mcp__heron__revit_read")
    for host, path in ((".claude", AUDITOR_MD), (".codex", AUDITOR_TOML)):
        check("`revit_read`" in read(path),
              "and its %s instructions say when to use it" % host)

    print()
    print("6. The proof status is read from the files")
    check(proof_status is not None, "heron_brain has a proof_status to ask")
    if proof_status is not None:
        pick = {}
        for name in sorted(os.listdir(FRAGMENTS)):
            card = os.path.join(FRAGMENTS, name, "fragment.yaml")
            if not os.path.isfile(card) or card_line(card, "risk") not in ("READ", "ANALYZE"):
                continue
            state = (card_line(card, "heron-status") or "").upper()
            # The DRAFT case is a read that has NEVER been proved. A DRAFT
            # that still carries a proof from before its code changed (D-59's
            # batches keep it) is stale by D-30, correctly - it is not the
            # case this check is about, so it is not picked.
            if state == "DRAFT" and card_line(card, "proof") is not None:
                continue
            pick.setdefault(state, name)
        good = proof_status(pick.get("PROVEN", ""))
        check(good is not None and good["status"] == "PROVEN" and good["model"],
              "a PROVEN read (%s) reads as PROVEN, with the model it was "
              "proved on" % pick.get("PROVEN"))
        draft = proof_status(pick.get("DRAFT", ""))
        check(draft is not None and draft["status"] == "DRAFT"
              and not draft["stale"],
              "a DRAFT read (%s) reads as DRAFT - and not as stale, which "
              "only a proof can be" % pick.get("DRAFT"))
        check(proof_status("no-such-fragment-here") is None,
              "and a folder that is not there is None - never PROVEN, "
              "never DRAFT")

    print()
    print("7. What it did not send, it says")
    # revit_change hands _provides_lines the values heron_run_records left it
    # after counting those the last reply of the batch already showed word for
    # word (5b-407) - still the reply's own `provides`, still the one copy of
    # how they are printed. tests/test_run_records.py holds what it leaves out.
    # Each door hands the formatter the reply's `providesEntries` beside its
    # `provides` (5b-1325), so a dictionary's entries print under its count.
    printed_through = {
        # AND THE CARD'S OWN CONSTANTS BESIDE THEM, read from the script the
        # door sent (row 5b-2113).
        "revit_read": ('_provides_lines(reply.get("provides"), '
                       'reply.get("providesEntries"), reply.get("providesItems"),',
                       # And what was refused, never stopped at 100 (row 5b-2443).
                       "_card_constants(source, card),",
                       "whole=_refusals_in(reply, folder))"),
        # The card's declared refusals joined this call on 2026-12-03 (row
        # 5b-1505), so it is matched up to the batch it is placed in.
        "revit_change": ("runs.shown_values(reply, capability, _BATCH",
                         '_provides_lines(shown, reply.get("providesEntries"), '
                         'reply.get("providesItems"),',
                         # D-248: the card is found through bridge.card_path,
                         # so a local tool in use is the card read here.
                         "_card_constants(source, bridge.card_path(root"),
    }
    for door in ("revit_read", "revit_change"):
        door_body = body_of(text, door) or ""
        check(all(part in door_body for part in printed_through[door]),
              "%s prints what a fragment left through _provides_lines - both "
              "doors, one copy" % door)
    provides_lines = lifted(text, "_provides_lines")
    check(provides_lines is not None,
          "_provides_lines can be lifted out of the server and run on its own")
    if provides_lines is not None:
        # THE REPLY REPORT_CONNECTORS GAVE in Project1 on 2026-09-23, with the
        # string that now carries the connectors beside it. 5b-195.
        said = provides_lines({"connectorFacts": "1 entry(ies)",
                               "connections": "1 entry(ies)",
                               "openConnectors": "1 entry(ies)",
                               "flagDisagrees": "0 item(s)",
                               "connectorSummary": "element 1: DomainHvac "
                                                   "SupplyAir, Rectangular, OPEN"})
        withheld = [line for line in said if "NOT SENT" in line]
        check(len(withheld) == 1,
              "three dictionaries that held something are said to be NOT SENT, "
              "on one line - found %d such line(s)" % len(withheld))
        check(len(withheld) == 1
              and all(name in withheld[0] for name in
                      ("connectorFacts", "connections", "openConnectors")),
              "and that line names every one of them")
        check(len(withheld) == 1
              and "flagDisagrees" not in withheld[0]
              and "connectorSummary" not in withheld[0],
              "and nothing that arrived whole - a list shows its first three, "
              "a string prints in full")
        check(any("DomainHvac SupplyAir" in line for line in said),
              "while the string beside them still prints whole")

        empty = provides_lines({"connectorFacts": "0 entry(ies)",
                                "connectorSummary": ""})
        check(not any("NOT SENT" in line for line in empty),
              "an EMPTY dictionary held nothing back, so nothing is said")
        prose = provides_lines({"findings": "12 entry(ies) were read"})
        check(not any("NOT SENT" in line for line in prose),
              "and a fragment's own sentence that says entry(ies) is not "
              "taken for a dictionary")

        # THE ENTRIES THEMSELVES, since 2026-10-22 (5b-1325): the reply
        # READ_ELEMENT_PARAMETERS gave on four connectors in Revit 2020,
        # session 78736 - `values 4 entry(ies)` and not one value - with the
        # `providesEntries` the add-in now sends beside it. A formatter from
        # before the field takes one argument: that is ONE clean failure, and
        # the checks below still run on what it prints (heron-ship §2a).
        takes_entries = provides_lines.__code__.co_argcount >= 2
        check(takes_entries,
              "_provides_lines takes the entries the add-in sent, beside the counts")

        def with_entries(provides, entries):
            if not takes_entries:
                return provides_lines(provides)
            return provides_lines(provides, entries)

        # The ids in an order neither a text sort nor a number sort gives, so
        # a formatter that sorted them would be caught (review, 2026-10-22).
        four = {"7534": "Yes", "14194": "Yes", "7492": "Yes", "7513": "Yes"}
        whole = with_entries({"values": "4 entry(ies)",
                              "resolvedFrom": "4 entry(ies)",
                              "blank": "0 item(s)", "absent": "0 item(s)"},
                             {"values": four,
                              "resolvedFrom": dict((k, "instance") for k in four)})
        stripped = [line.strip() for line in whole]
        count_at = [i for i, line in enumerate(stripped)
                    if line.split() == ["values", "4", "entry(ies)"]]
        check(len(count_at) == 1,
              "the count line is as it was - every proof record carries that shape")
        under = stripped[count_at[0] + 1:count_at[0] + 5] if count_at else []
        check(under == ["%s: Yes" % key for key in four],
              "and directly under it every entry that arrived prints on its own line, "
              "key: value, in the order the add-in sent them, never sorted - %s" % under)
        from_at = [i for i, line in enumerate(stripped)
                   if line.split() == ["resolvedFrom", "4", "entry(ies)"]]
        check(from_at and stripped[from_at[0] + 1:from_at[0] + 5]
              == ["%s: instance" % key for key in four],
              "and so do the second dictionary's, under its own count line")
        check(not any("NOT SENT" in line for line in whole),
              "so nothing is said to be NOT SENT when the entries came")

        bigger = with_entries({"values": "20 entry(ies)"},
                              {"values": dict(("%d" % i, "v%d" % i) for i in range(12))})
        check(sum(1 for line in bigger if line.strip().startswith(tuple("0123456789"))
                  and ": v" in line) == 12
              and any("and 8 more" in line and "first 12 of 20" in line for line in bigger),
              "a dictionary larger than what arrived shows what came and says how many more")

        older = with_entries({"values": "4 entry(ies)", "blank": "0 item(s)"}, None)
        check(any("NOT SENT" in line and "values" in line for line in older),
              "with no entries at all - an add-in from before the field - NOT SENT is said as before")
        stray = with_entries({"values": "4 entry(ies)"}, {"other": {"1": "x"}})
        check(any("NOT SENT" in line for line in stray)
              and not any("1: x" in line for line in stray),
              "entries for a name the reply does not carry print nowhere, and that "
              "name's own dictionary is still NOT SENT")

        # EACH ENTRY WHOLE, since 2026-11-20 (row 5b-194, the owner's
        # delegation): DESCRIBE_ELEMENTS writes "Category | Family : Type | id
        # N", and the add-in cut each side of an entry at 60 characters - the
        # id went. The server prints what arrived as it arrived, and the
        # add-in's Report now sends each side through Named(..., WholeTextLimit),
        # the limit a list's items already had, never the summary's ShortName.
        described = ("Mechanical Equipment | M_Fan Coil Unit - Horizontal : "
                     "1200 CFM | id 926998")
        long_entry = with_entries({"described": "1 entry(ies)"},
                                  {"described": {"926998": described}})
        check(any(line.strip() == "926998: " + described for line in long_entry),
              "a dictionary entry longer than 60 characters prints whole, the id at its end "
              "included (row 5b-194)")
        executor = read(FRAGMENT_CS)
        entries_at = executor.find("var entries = new List<string>();")
        items_at = executor.find("var itemLists = new List<string>();")
        block = executor[entries_at:items_at] if 0 <= entries_at < items_at else ""
        check("Named(pair.Key, WholeTextLimit)" in block
              and "Named(held, WholeTextLimit)" in block
              and "ShortName(" not in block,
              "the add-in sends each entry's key and value whole to WholeTextLimit, not cut "
              "at 60 by ShortName as a summary's sample is (row 5b-194)")
        check("text.Length > WholeTextLimit" in executor[items_at:items_at + 4000]
              if items_at >= 0 else False,
              "and a list's items keep the same limit, one rule for both")
        check(re.search(r"private static string ShortName\(object item\)\s*\{\s*"
                        r"return Named\(item, 60\);", executor) is not None,
              "the summary's own sample is still cut at 60 - the shape every proof "
              "record carries")
        none = with_entries({"values": "0 entry(ies)"}, {"values": {}})
        check(not any("NOT SENT" in line for line in none)
              and not any(":" in line.strip() and line.startswith("    ") for line in none),
              "an empty dictionary prints no entries and is not said to be withheld")

        # A LIST OF SENTENCES IN FULL, since 2026-11-07 (5b-1467): the reply
        # APPLY_VISUAL_PRESET gave on {3D} in Test for Issue, Revit 2024 -
        # `findings 4 item(s) [..., Replaced what '{3D}' had: Visual Style
        # Hidden Line -> Realis..., ...]` - with the `providesItems` the
        # add-in now sends beside it. A formatter from before the field takes
        # two arguments: ONE clean failure, and the checks below still run.
        takes_items = provides_lines.__code__.co_argcount >= 3
        check(takes_items,
              "_provides_lines takes the list items the add-in sent whole, beside the summary")

        def with_items(provides, items):
            if not takes_items:
                return provides_lines(provides)
            return provides_lines(provides, None, items)

        summary = ("4 item(s) [6 of 7 setting(s) changed and read back as Exterior Day says..., "
                   "Replaced what '{3D}' had: Visual Style Hidden Line -> Realis..., "
                   "Exterior Day also wants Cast Shadows and Ambient Shadows on...., ...]")
        replaced = ("Replaced what '{3D}' had: Visual Style Hidden Line -> Realistic, "
                    "Sun Intensity 60 -> 80, Smooth Lines off -> on")
        sent = {"1": "6 of 7 setting(s) changed and read back as Exterior Day says.",
                "2": replaced,
                "3": "Exterior Day also wants Cast Shadows and Ambient Shadows on.",
                "4": "Render Output did not take."}
        full = [line.strip() for line in with_items({"findings": summary}, {"findings": sent})]
        at = [i for i, line in enumerate(full) if line.startswith("findings") and summary in line]
        check(len(at) == 1,
              "the summary line is as it was - every proof record carries that shape")
        check(at and full[at[0] + 1:at[0] + 5] == ["%s. %s" % (k, sent[k]) for k in sent],
              "and under it every item that arrived prints whole, numbered, in the "
              "order the add-in sent them - %s" % (full[at[0] + 1:at[0] + 5] if at else None))
        check(any("Sun Intensity 60 -> 80" in line for line in full),
              "so the part the 60-character cut hid is read")
        more = with_items({"findings": "150 item(s) [a, b, c, ...]"},
                          {"findings": dict(("%d" % i, "line %d" % i) for i in range(1, 101))})
        check(any("and 50 more" in line and "first 100 of 150" in line for line in more),
              "a list longer than what arrived shows what came and says how many more")
        bare = with_items({"findings": summary}, None)
        check(not any("Sun Intensity" in line for line in bare)
              and not any(line.strip().startswith("1. ") for line in bare),
              "with no items - an add-in from before the field - only the summary prints")
        stray_items = with_items({"findings": summary}, {"other": {"1": "x"}})
        check(not any(line.strip() == "1. x" for line in stray_items),
              "items for a name the reply does not carry print nowhere")

        # A LIST ALREADY PRINTED ELSEWHERE IN THE SAME REPLY IS NAMED, NOT
        # PRINTED AGAIN (row 5b-1941, issue #1162). The add-in sends every list
        # of text a fragment leaves at its top level, so a card that joins one
        # into an output, or adds it into `findings`, printed each line two or
        # three times. The shape REPORT_FAMILY_FORMS v6 left (row 5b-1911): its
        # lines in `rows`, joined into `formList`, and the same lines added
        # into `findings` - here with names that sort the joined text both
        # above the lists and below them, so the rule cannot lean on the order.
        first = ("Extrusion 41 on Ref. Level: 600 x 400 mm, Z 0 to 40 mm, "
                 "material Steel")
        second = ("Revolution 42 about Center (Left/Right): 360 degrees, "
                  "radius 150 mm")
        pair = {"1": first, "2": second}
        pair_summary = "2 item(s) [Extrusion 41 on Ref. Level: 600 x 400 mm, Z 0 to..., ...]"
        joined = first + "\n" + second
        for text_name in ("aFormList", "zFormList"):
            doubled = with_items({"findings": pair_summary, "rows": pair_summary,
                                  text_name: joined},
                                 {"findings": dict(pair), "rows": dict(pair)})
            body = "\n".join(doubled)
            check(body.count(first) == 1 and body.count(second) == 1,
                  "with the joined text named %s, each line reaches the reply "
                  "ONCE - it was printed three times: %d and %d"
                  % (text_name, body.count(first), body.count(second)))
            check(all(any(line.split()[:1] == [name] for line in doubled)
                      for name in ("findings", "rows", text_name)),
                  "and every value is still named on its own line")
            named = [line for line in doubled
                     if "not printed again" in line and text_name in line]
            check(len(named) == 2,
                  "each list left unprinted says where its lines are - %s: %s"
                  % (text_name, named))
        twins = with_items({"findings": pair_summary, "rows": pair_summary},
                           {"findings": dict(pair), "rows": dict(pair)})
        twin_body = "\n".join(twins)
        check(twin_body.count(first) == 1 and twin_body.count(second) == 1,
              "two lists holding the same lines print them once between them, "
              "never zero times: %d and %d"
              % (twin_body.count(first), twin_body.count(second)))
        check(any("not printed again" in line and "findings" in line for line in twins)
              or any("not printed again" in line and "rows" in line for line in twins),
              "and the one left unprinted names the one that was")
        partly = with_items({"findings": pair_summary, "note": first},
                            {"findings": dict(pair)})
        check(any(line.strip() == "2. %s" % second for line in partly)
              and any(line.strip() == "1. %s" % first for line in partly),
              "a list with even one line found nowhere else prints whole, as before")
        cut_short = with_items({"findings": "3 item(s) [a, b, c, ...]", "report": joined},
                               {"findings": dict(pair)})
        check(any(line.strip() == "1. %s" % first for line in cut_short),
              "a list longer than what arrived prints as before - its last line "
              "was never seen, so it cannot be said to be printed elsewhere")
        sample_only = with_items({"findings": pair_summary, "rows": pair_summary},
                                 {"findings": dict(pair)})
        check(any(line.strip() == "1. %s" % first for line in sample_only),
              "another list's summary - three items, each cut at 60 characters - "
              "is not where a line is printed, so it never stands in for it")
        digits = {"1": "1", "2": "2", "3": "3", "4": "4"}
        inside = with_items({"levels": "4 item(s) [1, 2, 3, ...]",
                             "copied": "Copied 1020206, 1020317 and 1020438 to Level 4"},
                            {"levels": dict(digits)})
        check(all(any(line.strip() == "%s. %s" % (k, k) for line in inside) for k in digits)
              and not any("not printed again" in line for line in inside),
              "a line is printed elsewhere only WORD FOR WORD - \"1\" inside "
              "\"1020206\" is not \"1\", so a list of short values still prints")
        whole_word = with_items({"levels": "4 item(s) [1, 2, 3, ...]",
                                 "copied": "Copied to levels 1, 2, 3 and 4"},
                                {"levels": dict(digits)})
        check(any("not printed again" in line and "copied" in line for line in whole_word),
              "while the same short values standing whole in a sentence are found there")

        # AND ONLY WHERE NOTHING IS LOST BY IT (row 5b-2720). Seen on Revit 2024:
        # SELECT_UNENCLOSED_ROOMS found 15 of 42 rooms, printed all 42 as
        # `candidates`, and said the 15 "are printed under candidates" - so which
        # 15 was the one thing the reply did not say. Each case below fails on the
        # rule as it was, but for the three marked KEPT.
        def numbered(lines):
            return dict((str(at + 1), line) for at, line in enumerate(lines))

        def summed(lines):
            cut = [one if len(one) <= 60 else one[:60] + "..." for one in lines[:3]]
            return "%d item(s) [%s%s]" % (len(lines), ", ".join(cut), ", ..." if len(lines) > 3 else "")

        def under(name, given):
            """The lines printed below the value called `name`."""
            at = [i for i, line in enumerate(given) if line.split()[:1] == [name]]
            if not at:
                return []
            found = []
            for line in given[at[0] + 1:]:
                if not line.startswith("    "):
                    break
                found.append(line.strip())
            return found

        def reply(texts, lists):
            values = dict(texts)
            values.update((name, summed(lines)) for name, lines in lists.items())
            return with_items(values, dict((name, numbered(lines)) for name, lines in lists.items()))

        rooms = ["Room %d" % at for at in range(101, 143)]
        open_ones = [rooms[at] for at in (0, 3, 4, 5, 9, 12, 17, 20, 21, 22, 30, 33, 35, 38, 41)]
        got = under("elements", reply({}, {"candidates": rooms, "elements": open_ones}))
        check(got == ["%d. %s" % (at + 1, one) for at, one in enumerate(open_ones)],
              "15 rooms out of 42 are printed by name, not said to be among the 42: %s" % got[:2])
        got = under("elements", reply({}, {"candidates": rooms, "elements": list(rooms)}))
        check(len(got) == 1 and "42 line(s)" in got[0] and "candidates" in got[0]
              and "not printed again" in got[0],
              "KEPT: a list that is the same list is still left out: %s" % got)
        said = ["Duct %d - it is pinned, so it was not moved and it stays at 2700 mm" % at
                for at in range(400, 412)]
        got = under("why", reply({}, {"findings": ["12 were looked at"] + said, "why": said[4:9]}))
        check(len(got) == 1 and "numbers 6-10 under findings" in got[0],
              "five sentences out of thirteen are given by their numbers there: %s" % got)
        got = under("why", reply({}, {"findings": said, "why": [said[7], said[1], said[2], said[10]]}))
        check(len(got) == 1 and "numbers 8, 2, 3 and 11 under findings" in got[0],
              "in the list's own order, and only runs of three are folded: %s" % got)
        got = under("why", reply({}, {"findings": said + [said[2]], "why": said[1:6]}))
        check(len(got) == 5 and got[0] == "1. " + said[1],
              "a line that stands there twice has no one number, so all are printed: %s" % got[:1])
        got = under("why", reply({"report": "Left: " + "; ".join(said[:5]) + "."}, {"why": said[:5]}))
        check(len(got) == 1 and "printed under report - not printed again" in got[0],
              "KEPT: a sentence that holds exactly these stands for them: %s" % got)
        got = under("why", reply({"report": "; ".join(said) + "."}, {"why": said[:5]}))
        check(len(got) == 1 and "from its start to \"Duct 404" in got[0],
              "a text that holds more says where these start and end in it: %s" % got)
        got = under("levels", reply({"note": "Looked at 1, 2, 3, 4, 5 and 6"},
                                    {"levels": ["2", "3", "4", "5"]}))
        check(got == ["1. 2", "2. 3", "3. 4", "4. 5"],
              "four levels out of six named in a sentence are printed: %s" % got)
        got = under("levels", reply({"note": "1 of 4 done, 2 are left and 3 failed"},
                                    {"levels": ["1", "2", "3", "4"]}))
        check(got == ["1. 1", "2. 2", "3. 3", "4. 4"],
              "a sentence that only happens to hold the same numbers is not a list: %s" % got)
        # AS THE DOORS HAND A REPLY OVER, each line break written out as two characters.
        got = under("rows", reply({"formList": "\\n".join(said)}, {"rows": said}))
        check(len(got) == 1 and "printed under formList - not printed again" in got[0],
              "lines joined into one text are found there with their breaks written out: %s" % got[:1])
        got = under("refused", reply({}, {"findings": said, "refused": said[3:5]}))
        check(len(got) == 1 and "printed under findings" in got[0],
              "KEPT: two sentences whose starts stand on the list's own line are not printed twice: %s" % got)
        twins_of = ["The same first sixty characters stand at the start of both of these: %s" % one
                    for one in ("wall", "door", "roof", "floor")]
        got = under("refused", reply({}, {"findings": twins_of, "refused": twins_of[1:3]}))
        check(len(got) == 1 and "numbers 2 and 3 under findings" in got[0],
              "two whose shown starts are alike are given by number: %s" % got)

        # WHAT CREATE_FAMILY_EXTRUSION LEFT on 2026-10-09, cut to one of each
        # shape: 29% of a 107-form family's replies were helpers like these,
        # carried by every later turn. 5b-407. The values beside them are
        # real ones that hold data, a single word and an empty list among
        # them, and must still print.
        vendor = "Auto" + "desk"
        mixed = provides_lines({
            "along": "Func`3", "plane": "Tuple`4", "invariant": "CultureInfo",
            "flags": "BindingFlags", "dbNamespace": vendor + ".Revit.DB",
            "inPlane": "3 item(s) [System.Int32[], System.Int32[], System.Int32[]]",
            "datums": "3 item(s) [(%s.Revit.DB.ReferencePlane, 1, 0, ...)]" % vendor,
            "formId": "b753cb5a-f4f9-4171-9428-41eb2f7129c0-00000b89",
            "built": "Solid extrusion on \"Ref. Level\": Z 0 to 40 mm",
            "label": "SPACE", "chosen": "Material", "problems": "0 item(s)",
            "axisLetters": "3 item(s) [X, Y, Z]", "note": "uses Func`2 inside"})
        hidden = [line for line in mixed if "NOT PRINTED" in line]
        code = ("along", "plane", "invariant", "flags", "dbNamespace",
                "inPlane", "datums")
        check(len(hidden) == 1 and all(name in hidden[0] for name in code),
              "values that hold code - a lambda, CultureInfo, a namespace, a "
              "list of System types - are named on ONE line, not printed: %s"
              % hidden)
        printed = [line for line in mixed if "NOT PRINTED" not in line]
        check(not any(value in line for line in printed for value in
                      ("Func`3", "CultureInfo", "System.Int32[]", "Tuple`4")),
              "and none of their values reaches the reply")
        check(all(any(line.split()[:1] == [name] for line in printed)
                  for name in ("formId", "built", "label", "chosen", "problems",
                               "axisLetters", "note")),
              "while every value that holds data still prints - a single word, "
              "an empty list, a list of letters, a sentence that mentions code")
        only_code = provides_lines({"mm": "Func`2"})
        check(len(only_code) == 2 and "NOT PRINTED" in only_code[1],
              "a reply of helpers alone still says what it left out")

    print()
    print("8. The words path runs only what was matched, whatever its status (D-249)")
    # Read as TEXT so CI checks it; tests/test_mcp_serves.py section 10 calls
    # it through a real SDK. Three findings from review on PR #369.
    words = body_of(text, "_by_words") or ""
    gate = words.find("_runs_as_matched(")
    runs = words.find('return capability, ""')
    check(gate >= 0 and runs >= 0 and gate < runs,
          "_by_words asks _runs_as_matched BEFORE it lets a capability run")
    matched = body_of(text, "_runs_as_matched") or ""
    check("proof_status(" in matched and '["stale"]' not in matched
          and '["status"]' not in matched,
          "and that reads the fragment's own card, never its status - a status "
          "is a label (D-249)")
    check("provider" in matched and "runs != provider" in matched,
          "and whether the door would run the provider that was matched")
    check(words.count("_contract_lines(") >= 2,
          "and every candidate handed back carries its contract, not only the first")

    print()
    print("9. Article 11 is asked at the change door, and not at this one (D-117)")
    # A READ MAY RUN A DRAFT: it opens no transaction, so Revit refuses a
    # change, the add-in counts the model around it (row 5b-350), and its
    # answer says DRAFT (section 6). A CHANGE KEEPS what it does; since D-249
    # a DRAFT is kept there as a PROVEN card is, and only a card whose file
    # could not be read is refused, before anything is sent.
    unproven = getattr(CLIENT, "unproven_refusal", None)
    check(unproven is not None, "the client has unproven_refusal to ask")
    read_code = "\n".join(line for line in body.splitlines()
                          if not line.lstrip().startswith("#"))
    check("unproven_refusal(" not in read_code,
          "revit_read does not ask it - a DRAFT read still runs, and says DRAFT")
    asked = change.find("bridge.unproven_refusal(")
    bound = change.find("binding.resolve(")
    check(asked > 0 and bound > 0 and asked < bound,
          "revit_change asks it, before a session is bound")
    if unproven is not None and proof_status is not None:
        # `pick` is section 6's, made whenever proof_status exists.
        draft_read = pick.get("DRAFT")
        said = unproven(draft_read or "X", proof_status(draft_read or ""))
        check(said is None,
              "so the DRAFT read %s, asked for as a change, is not refused - "
              "its status is a label (D-249)" % draft_read)
        said = unproven("X", None)
        check(said is not None and "Nothing was sent to Revit" in said,
              "while a card whose file could not be read is refused")
        check(unproven(pick.get("PROVEN") or "X",
                       proof_status(pick.get("PROVEN") or "")) is None,
              "while the PROVEN read %s, whose code has not moved, would not"
              % pick.get("PROVEN"))

    show_door(text, cs, door_refusal)
    change_floor(text, door_refusal)
    dry_run_floor(text)
    transaction_floor(text)
    link_removers()
    session_reads(text)

    print()
    if FAILURES:
        print("FAILED - %d check(s):" % len(FAILURES))
        for one in FAILURES:
            print("  - %s" % one)
        return 1
    print("PASSED - revit_read runs what reads, refuses the rest before "
          "anything is sent, says how far what it ran is proven, and says "
          "what it did not send.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
