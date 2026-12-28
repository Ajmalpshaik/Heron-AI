#!/usr/bin/env python3
# Heron-Agent:  HERON-MCP-SRV-001, HERON-MCP-VER-007
# Heron-Step:   5
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  bridge
# See docs/29-metadata-standard.md

"""
What every file of Heron's MCP server shares: the server object, this chat's
state, and what every tool call passes through.

NOT RUN, AND NOT WHERE A TOOL LIVES. The file a host starts is
heron_mcp_server.py, and the tools are `@server.tool()` functions in the
files heron_tools.SERVER_FILES lists. This one holds what more than one of
those files needs, so that there is exactly ONE of each in a process:

    server                  the SDK's server, labelled from heron_tools.TOOLS
    binding, pinned,        one chat, one Revit, one model, and the approval
    approval                the user has actually been shown
    _revit_lock             one conversation with Revit at a time
    _recorded, _ended,      the activity line, how a call ended, and the one
    _ended_by_reply         place a chat hears that its code is old
    OUTCOMES, _outcome,     how a call ended in ONE FIXED WORD, the line a
    _sent                   door's reply carries it on, and the answer for a
                            door that breaks after its request has left (row
                            5b-1159)
    RUNNING                 what this process loaded, against the disk now
    LIBRARY_ONLY            off Windows, started as the server (D-132) -
                            said by the entry file, through started()

WHY IT IS A FILE OF ITS OWN. Until 2026-11-11 all of this sat at the top of
heron_mcp_server.py, which held every tool as well - over eight thousand
lines in one file that day, so every change to any tool collided with every
other (FRAGMENT-ISSUES row 5b-1555). A tool cannot move to a second file and
import these from the entry file: the entry file runs as `__main__`, so
`import heron_mcp_server` from a module it loads would execute it a SECOND
time, under its other name - a second server object, a second lock, a second
pin, and every tool registered twice. So what is shared is defined here, the
entry file and every tool file import it, and this file imports neither.

    heron_mcp_server (entry)   imports   heron_server_core, heron_inventory,
                                         and the three helper files below
    heron_inventory            imports   heron_server_core
    heron_pinned_model,        import    heron_server_core (since 2026-11-24;
    heron_why_facts                      helpers moved out of the entry file)
    heron_fragment_values      imports   no file of the server
    heron_server_core          imports   no file of the server

A NAME REBOUND ON THE ENTRY MODULE DOES NOT REACH HERE. `_old_code` reads this
module's RUNNING and `_Labelled` this module's LIBRARY_ONLY, so a suite that
stands one in sets it on this module - sys.modules[fn.__module__] finds it
from any function defined here. And there is ONE LIBRARY_ONLY, this one: the
entry file binds no copy, and reads it as an attribute of this module.

THE SERVER OBJECT IS MADE THE FIRST TIME IT IS ASKED FOR, not as this module
loads (`__getattr__`, at the foot). Its instructions and which tools it
registers both turn on LIBRARY_ONLY, and only the entry file knows that - so
the entry file says it first, with started(), and asks for `server` after.
"""

import functools
import inspect
import os
import sys
import threading
import time
import traceback

# The bridge client is the layer below the server, and heron_session imports
# it. The entry file has already put it on the path when this is loaded
# through it; a suite that loads a tool file alone has not.
_CLIENT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "client")
if _CLIENT not in sys.path:
    sys.path.insert(0, _CLIENT)

import heron_bridge_client as bridge                       # noqa: E402
from heron_session import SessionBinding                   # noqa: E402
from heron_write import DocumentPin, PendingApproval       # noqa: E402
from heron_failure import analyse                          # noqa: E402
from heron_failure import REFUSED as FAILURE_REFUSED       # noqa: E402
import heron_failure as failures                           # noqa: E402
import heron_tools as tools                                # noqa: E402
import heron_brain as brain                                # noqa: E402
import heron_running_code as running_code                  # noqa: E402

# WHAT THIS CHAT IS RUNNING, fingerprinted now - before a pull can land under
# it. A git pull changes the files and not this process, and on 2026-09-07 that
# had revit_apply_move answering from code a fix had already replaced
# (NEEDS-CHECKING B8). heron_running_code says how, and what is decided when
# the two differ: every reply says so, and nothing changes the model.
RUNNING = running_code.RunningCode.of_checkout(
    os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))))

# WHAT A PERSON IS TOLD TO INSTALL, when the SDK is missing or has no image
# type: requirements-lock.txt's own line on Windows, the unpinned one elsewhere
# (rows 5b-944, 5b-979). brain/heron_install.py says it for every part of
# Heron; heron_brain, imported above, has put brain/ on the path.
from heron_install import install_line                     # noqa: E402


# THE SDK RENAMED THIS CLASS, AND AN UNPINNED INSTALL GETS THE NEW ONE.
# `pip install --user mcp` - which is what tools/HeronRevit.ps1 told a user to
# run until 2026-10-17 - resolved to 1.x when this server was written and
# resolves to 2.x now.
# In 2.x `mcp.server.fastmcp` does not exist: FastMCP was renamed MCPServer.
# The import is the ONLY thing that changed for this file. Measured 2026-08-31
# against both SDKs installed side by side: `MCPServer("heron")`, the
# `@server.tool()` decorator and `server.run()` behave identically, and all ten
# tools are served with the same names, descriptions and argument schemas.
#
# So the class is looked up rather than assumed, newest first. This is D-05's
# rule about Revit releases applied to a Python dependency: an unlisted version
# must be a loud failure, never a silent one - which is why the final except
# re-raises with the install line rather than leaving an ImportError that names
# a module the user never typed.
#
# Context comes from the same module as the server class, in both SDKs, so it
# is looked up beside it rather than on its own.
try:                                                       # noqa: E402
    from mcp.server.mcpserver import MCPServer as _Server   # SDK 2.x
    from mcp.server.mcpserver import Context as _Context
except ImportError:
    try:
        from mcp.server.fastmcp import FastMCP as _Server   # SDK 1.x
        from mcp.server.fastmcp import Context as _Context
    except ImportError as exc:
        raise ImportError(
            "Heron's MCP server needs the MCP SDK, and this one has neither "
            "mcp.server.mcpserver (2.x) nor mcp.server.fastmcp (1.x): %s\n"
            "Install it, in the Heron folder, with:  %s"
            % (exc, install_line("pip install --user mcp"))
        )

NEWLINE = chr(10)

# THE SAFETY LABELS NEED A TYPE THE SDK ONLY GAINED PART-WAY THROUGH 1.x, so it
# is looked up the same way the server class is. Without it every tool is
# served unlabelled - which is SAFE, because a host told nothing assumes the
# worst of a tool (not read-only, destructive, not idempotent) - and so an old
# SDK costs the labels and never the server.
try:                                                       # noqa: E402
    from mcp.types import ToolAnnotations as _Annotations
except ImportError:
    _Annotations = None

# A PICTURE GOES BACK AS THE SDK'S OWN IMAGE HELPER, and it moved with the
# server class - so it is looked up the same way, newest first (D-45). Both
# SDKs carry it beside the class above; None means an SDK without one, and
# then revit_view_image says so rather than the server failing to start.
try:                                                       # noqa: E402
    from mcp.server.mcpserver import Image as _Image       # SDK 2.x
except ImportError:
    try:
        from mcp.server.fastmcp import Image as _Image     # SDK 1.x
    except ImportError:
        _Image = None

_TAKES_LABELS = (_Annotations is not None
                 and "annotations" in inspect.signature(_Server.tool).parameters)

# AND A TITLE, which the SDK's tool() took only part-way through 1.x as well:
# an SDK without it serves the tool by its name, as before, and costs nothing
# else (D-202).
_TAKES_TITLE = "title" in inspect.signature(_Server.tool).parameters

# THE DESCRIPTION A HOST IS SERVED IS THE DOCSTRING CLEANED, ON EVERY PYTHON.
# The SDK takes `fn.__doc__` as it finds it, and Python 3.12 - the owner's -
# keeps every line of it indented four spaces where 3.13 strips them: measured
# 2026-10-17, 3,014 characters of indentation across the list, paid for in
# context and read by nobody. inspect.cleandoc is what ast.get_docstring
# returns, so heron_tools' --sizes reads off the source exactly what a host is
# handed (row 5b-491).
_TAKES_DESCRIPTION = "description" in inspect.signature(_Server.tool).parameters

# EACH REPLY GOES OUT ONCE, AS THE TEXT IT IS. Every tool returns `str`, and an
# SDK that reads that annotation sends the answer twice: as text, and as
# structured content {"result": "..."}. A host given both hands its model the
# structured copy - measured 2026-12-21 in Claude Code, where a heron_lookup
# reply arrived as one line full of \n and \" and not one real line break. So
# the second copy is not made, where the SDK can be told so; one that cannot is
# old enough to send none, or sends both as it always did.
_TAKES_STRUCTURED = "structured_output" in inspect.signature(_Server.tool).parameters

# WHICH HERON A HOST IS TALKING TO, told as it connects: the SDK's own `version`,
# said as "" until 2026-12-21. The number heron_version prints.
_TAKES_VERSION = "version" in inspect.signature(_Server.__init__).parameters

#: Where a host that reads fields rather than text finds a reply's outcome word
#: - a key of the result's `_meta`, which a host does not show its model.
OUTCOME_META = "heron/outcome"

# NO REVIT ON THIS MACHINE, AND THE LIBRARY ALONE (Q-67, D-132). The bridge is
# a Windows named pipe and Revit is Windows-only, so off Windows - a cloud
# session is the case - this server registers heron_tools.LIBRARY and nothing
# else. It exited 2 here until 2026-10-17, which took the library search out
# of every cloud session along with the Revit tools.
#
# Only when the entry file is RUN as the server: a test or a tool that IMPORTS
# it is served every tool on any system, exactly as before - test_mcp_serves
# calls them in-process on Linux, and heron_tools --sizes measures them all.
# On Windows this is False and nothing below changes.
#
# THE ENTRY FILE SAYS SO, AND NOTHING HERE WORKS IT OUT. Only that file knows
# it was run - its own `__name__ == "__main__"`, the fact this rule was
# written on - so it hands the fact over, once, with started(), before the
# server object is made. Until then this is False: every tool, which is what a
# suite or a tool that loads one file of the server alone is served.
#
# FOR A DAY THIS MODULE GUESSED, AND THE GUESS FAILED OPEN. When it was cut out
# of the entry file on 2026-11-11 it asked whether
# `sys.modules["__main__"].__file__` was the entry file - a question about how
# Python was started, not about this file having been run. Run as `__main__` by
# `exec(compile(...))` or by `runpy.run_module`, on Linux, the answer was no:
# fifty-five tools offered, thirty-four of them revit_, the chat never told
# there is no Revit here, and the runner note written. No shipped launcher
# starts it that way, and D-132 may still not depend on which one does. Found
# by the review of FRAGMENT-ISSUES row 5b-1555, before it was merged.
LIBRARY_ONLY = False


def library_only(run_as_main, system=None):
    """
    D-132's rule and nothing else: the library alone when the entry file was
    RUN (`run_as_main` - its own `__name__ == "__main__"`) on any system but
    Windows. `system` is os.name; a suite passes it to ask about another
    system than the one it runs on.
    """
    return bool(run_as_main) and (os.name if system is None else system) != "nt"


def started(run_as_main):
    """
    THE ENTRY FILE'S ONE CALL, made before it asks for the server object:
    whether it was run. Sets LIBRARY_ONLY, and hands it back.

    AFTER THE SERVER OBJECT IS MADE THE ANSWER MAY NOT CHANGE. Its instructions
    are written and its first tools registered by what LIBRARY_ONLY was then,
    so a different answer now would leave a server that is half one thing -
    and off Windows that half could be every revit_ tool. That is refused,
    loudly, and the process does not start: it is also what stops the entry
    file being loaded a second time under its own name while it runs.
    """
    global LIBRARY_ONLY
    said = library_only(run_as_main)
    if "server" in globals() and said != LIBRARY_ONLY:
        raise RuntimeError(
            "Heron's MCP server was already made %s when its entry file said it "
            "is to be made %s. Nothing is served. Start it with:  python "
            "mcp/server/heron_mcp_server.py"
            % tuple("with the library alone" if alone else "with every tool"
                    for alone in (LIBRARY_ONLY, said)))
    LIBRARY_ONLY = said
    return said

NO_REVIT_HERE = "No Revit on this machine (it is not Windows)"


class _Labelled(_Server):
    """
    The SDK's server with one difference: every `@server.tool()` is registered
    with the MCP safety labels its declared risk implies, and its title - both
    read off heron_tools (annotations, title_of; D-202).

    WHY A SUBCLASS AND NOT A LABEL ON EACH DECORATOR. A label typed beside a
    tool is a second declaration of what the tool can do, and the first one -
    heron_tools.TOOLS - is the one the add-in's gate is checked against. Typed
    twice, the two drift; and the drift that matters is a write labelled
    read-only, which a host may call without asking. So the decorator every
    tool already carries stays exactly as it is, and the label is read off the
    registry at the moment the tool registers. tests/test_tool_registry.py
    holds the rule; tests/test_mcp_serves.py reads the labels back from a real
    SDK and compares them with the registry.

    The labels are advice to the host. The gate stays in the add-in.
    """

    def tool(self, *args, **kwargs):
        register = super(_Labelled, self).tool

        def decorate(fn):
            # A COPY, so one decorator applied twice cannot hand the second
            # tool the first one's label.
            options = dict(kwargs)
            name = (args[0] if args else None) or options.get("name") or fn.__name__
            if LIBRARY_ONLY and name not in tools.LIBRARY:
                # NOT REGISTERED, so the host never lists it - never listed
                # and then refused. Still callable from the server's own
                # code, as every tool is.
                return _recorded(fn)
            # THE TITLE TOO (D-202), read off the registry as the labels are:
            # on the tool, where a host looks first, and in the labels, where
            # MCP also lets a host look - the same words in both places.
            title = tools.title_of(name)
            if _TAKES_TITLE and title and "title" not in options:
                options["title"] = title
            if _TAKES_LABELS and "annotations" not in options:
                label = dict(tools.annotations(name))
                if title:
                    label["title"] = title
                options["annotations"] = _Annotations.model_validate(label)
            if _TAKES_DESCRIPTION and "description" not in options and fn.__doc__:
                options["description"] = inspect.cleandoc(fn.__doc__)
            if _TAKES_STRUCTURED:
                options.setdefault("structured_output", False)
            return register(*args, **options)(_recorded(fn))

        return decorate

    async def list_tools(self, *args, **kwargs):
        """The SDK's list, with heron_tools.ALWAYS_LOADED marked to be loaded
        at session start rather than found by a search (see that list for
        why). The SDK's tool() takes no _meta in 1.x, so it is added here; a
        list that cannot be marked is served unmarked, which only costs the
        chat the search step it already had."""
        listed = await super(_Labelled, self).list_tools(*args, **kwargs)
        for tool in listed:
            if getattr(tool, "name", None) in tools.ALWAYS_LOADED:
                try:
                    tool.meta = dict(tool.meta or {}, **{"anthropic/alwaysLoad": True})
                except (AttributeError, TypeError, ValueError):
                    pass
        return listed

    async def call_tool(self, name, *args, **kwargs):
        """
        The SDK's call, and for a tool heron_tools.STATES_OUTCOME lists the
        word its reply states, in the result's `_meta` under OUTCOME_META (row
        5b-1159) - for a host that reads fields rather than text.

        READ OFF THE REPLY'S OWN LINE (`outcome_of`), never worked out again,
        so the two cannot disagree - and the line stays the one the chat is
        told to go by, because `_meta` is not shown to a model. Until
        2026-12-21 the word stood beside `result` in the structured content,
        and that copy of the reply is no longer sent (_TAKES_STRUCTURED).

        NEVER `isError`. The SDK sets that itself, for a tool that raised. A
        refusal is Heron working; and the MCP schema says of the flag only
        that it lets the model "see that an error occurred and self-correct"
        - and trying again is the one thing a chat must not be invited to do
        with an outcome nobody knows. What each host does with the flag is
        not something this file can show (row 5b-1561).

        A result this does not recognise is handed on untouched: the line in
        the text is the outcome, and this is a copy of it.
        """
        result = await super(_Labelled, self).call_tool(name, *args, **kwargs)
        if name not in tools.STATES_OUTCOME:
            return result
        try:
            return _outcome_in_meta(result)
        except Exception:                            # noqa: BLE001 - never cost a tool its answer
            return result


def _outcome_in_meta(result):
    """
    A door's result with its outcome word in `_meta`, for an SDK that hands
    back a result object (2.x). Any other shape - 1.x hands back the content
    blocks alone, which have nowhere to carry it - and a reply that states no
    word comes back as it was. Nothing is lost by that: the line in the text
    is the outcome, and this is a copy of it.
    """
    blocks = getattr(result, "content", None)
    if not isinstance(blocks, list) or not hasattr(result, "meta"):
        return result
    for block in blocks:
        word = outcome_of(getattr(block, "text", None))
        if word:
            result.meta = dict(result.meta or {}, **{OUTCOME_META: word})
            break
    return result


def _host_instructions():
    """
    What every chat is told before its first tool call - or, when it cannot be
    assembled, a sentence saying so in the same place.

    The Constitution's Enforcement table said its Articles were injected into
    agent instructions, and this server was built with none: the AI a modeller
    talks to was given no Article at all. The words come from the Instruction
    Registry (`host.chat`), with the Articles assembled from
    HERON_CONSTITUTION.md when the server starts - so an amendment reaches the
    next chat with nobody editing this file.

    A FAILURE IS SAID, NOT FATAL. A server that refused to start over its own
    instructions would take every Revit tool out of the host with it.

    OFF WINDOWS THE CHAT IS TOLD FIRST THAT THERE IS NO REVIT HERE (D-132), so
    a library that answers is never read as a Revit that is connected.
    """
    try:
        said = brain.host_instructions()
    except brain.BrainUnavailable as why:
        said = ("Heron could not give this chat its rules: %s\n"
                "They are in HERON_CONSTITUTION.md, and they bind this chat "
                "whether or not they arrived here." % why)
    if not LIBRARY_ONLY:
        return said
    return ("%s. Heron serves only its library here - %s - and no revit_ "
            "tool, because there is no Revit to reach. Anything that needs a "
            "model is done on the modeller's Windows PC.%s%s"
            % (NO_REVIT_HERE, ", ".join(tools.LIBRARY), NEWLINE + NEWLINE, said))


_depth = threading.local()

# ONE CONVERSATION WITH REVIT AT A TIME, from this process. Every tool call
# holds it (through _recorded) and so does the Companion's Apply, so a change
# from the page can never open a second pipe connection while the chat's
# request is in flight - which would displace it and lose its answer (docs/40
# section 4). Re-entrant, because a tool may call another.
_revit_lock = threading.RLock()

# THE COMPANION'S SIDE CHANNEL INTO THE TWO DOORS. The page's Apply runs
# revit_change itself, and a table read runs revit_read itself - their own
# bodies, unchanged, so every rule the suites read in them holds for the page
# too. What the page needs that the chat does not - the add-in's raw reply,
# and not to be offered its own change back as a new table - travels here,
# per thread, set only for the length of one call.
_ctx = threading.local()


# HOW A CALL ENDED, IN ONE FIXED WORD - FRAGMENT-ISSUES row 5b-1159.
#
# Every reply was prose. How a call ended WAS worked out - `_ended` below,
# heron_failure's five outcomes, the add-in's own `verdictKind` - and shown to
# the Companion's activity list alone, so a chat told "kept" from "refused"
# from "nobody knows" by reading sentences. It got that wrong: a refusal read
# as success, and "never ran" said of an answer that was lost.
#
# So the tools heron_tools.STATES_OUTCOME lists say it, on a line of their
# reply that is always written the same way:
#
#     outcome: REFUSED - Heron or Revit looked at what was asked and said no; ...
#
# ONE VOCABULARY, THIS TABLE, and nothing else decides a word. Each row is
# the word, what its line goes on to say, and what it means.
#
# EVERY LINE STANDS ALONE. What follows the word is its whole meaning and what
# to do next, in words that lean on no sentence of the reply: a chat is told
# to go by this line and not by the wording around it (host.chat), and some
# replies say nothing more - a change that came back `ok` with no verdict
# says only that it ran.
#
# A WORD NEVER SAYS MORE THAN THE CODE THAT RETURNED KNEW. That is the whole
# rule, and it is why:
#   - KEPT is said only of a reply whose own `verdictKind` is "kept" and whose
#     other fields do not contradict it. Never of an `ok` that names no
#     verdict, never while Revit is still asking the modeller Keep or Discard
#     (that is STILL RUNNING), never of a Discard. And it claims the
#     transaction and nothing else: a fragment that found nothing to change
#     is KEPT too, so the line says "what, if anything, it changed" and
#     promises no undo step - told to press Ctrl+Z after a run that wrote
#     nothing, a modeller undoes what they did before it.
#   - ROLLED BACK is said only by a door that opens a transaction group, and
#     says what is known: Heron asked Revit to roll the whole job back. Since
#     2026-11-20 a refusal after a rollback says whether it held - the add-in's
#     `rolledBack` (row 5b-1559) - so the line says the rollback held when that
#     is true, and OUTCOME UNKNOWN when it is false (row 5b-1901). A reply that
#     carries no such field, from an older add-in, still says only that the
#     rollback was asked for. A DRY RUN (D-155) is ROLLED BACK too, and only
#     when the add-in's own verdict says its rollback held: the door reads it
#     with `_change_outcome`, as it reads a Discard. Until 2026-11-12 a dry
#     run said no word at all, so a good one read OUTCOME UNKNOWN - "do not
#     send a change again" - and one whose rollback did not hold read `ok`.
#   - On revit_read and revit_show nothing is rolled back: no transaction is
#     open. The same failure there - the code threw, Heron's clock or a Revit
#     dialog stopped it - is NOT ANSWERED for a read, and OUTCOME UNKNOWN for
#     a show, whose selection or view may stand as the run left it.
#   - Every failure code heron_failure has no row for is OUTCOME UNKNOWN, at
#     every door, and so is nothing coming back at all (`_failure_outcome`).
#   - A door that returns without saying how it ended is OUTCOME UNKNOWN, and
#     so is one that breaks after its request has left (`_after_it_left`).
#     The line fails closed: an unsaid ending is never guessed to have worked.
#
# REFUSED OR NOT RUN: REFUSED when Heron or Revit looked at what was asked and
# said no to it; NOT RUN when nothing said no - there was no capability by
# that name or those words, no Revit session to send it to, or Revit could not
# take it just then. NOT RUN, and not "not sent": some of it was sent - Revit
# was busy, or another chat held the model - and the add-in answered before
# anything ran.
KEPT = "KEPT"
NOTHING_CHANGED = "NOTHING CHANGED"
ANSWERED = "ANSWERED"
NOT_ANSWERED = "NOT ANSWERED"
REFUSED = "REFUSED"
NOT_RUN = "NOT RUN"
ROLLED_BACK = "ROLLED BACK"
STILL_RUNNING = "STILL RUNNING"
UNKNOWN = "OUTCOME UNKNOWN"

OUTCOMES = (
    (KEPT,
     "Revit kept this call's transaction; the result lines say what, if "
     "anything, it changed",
     "A change ran and Revit kept its transaction - the add-in's own verdict, "
     "with nothing beside it saying otherwise. Not a claim that anything "
     "changed: the result lines are that."),
    (NOTHING_CHANGED,
     "Revit kept this call's transaction, reported no change in it, and every "
     "result the capability declares is zero - so nothing was changed and "
     "there is nothing to undo",
     "revit_change only: a change Revit KEPT in which nothing changed by every "
     "count Heron has - Revit counted no element added, changed or deleted, or "
     "raised no change event at all with none unreadable, AND every result the "
     "capability declares read zero. Anything found, made or changed - a "
     "partial result - stays KEPT (D-168, row 5b-1657)."),
    (ANSWERED,
     "it ran, and what follows is its answer; this door keeps nothing in the "
     "model",
     "revit_read or revit_show ran to its end and answered. Neither opens a "
     "transaction, so Heron kept nothing. Not when the capability itself said "
     "no and found or did nothing - that is REFUSED (rows 5b-2281, 5b-2373). "
     "And revit_undo_last's check_only: "
     "it answered whether Undo would be sent, and sent nothing."),
    (NOT_ANSWERED,
     "it stopped before it answered, and Heron had no transaction open to keep "
     "anything; fix what stopped it before asking again",
     "revit_read only: its code threw, or Heron's clock or a Revit dialog "
     "stopped it. Nothing is rolled back, because nothing was open - which is "
     "why this is not ROLLED BACK."),
    (REFUSED,
     "Heron or Revit looked at what was asked and said no; do what the reply "
     "says or tell the modeller, and never get round it another way",
     "A switch that is off, a card Heron cannot read (a status is a label "
     "and refuses nothing, D-249), the wrong door, "
     "the wrong model - or an answer from another "
     "model, which Heron would not show. Or the capability itself said no and "
     "made nothing, in a change Revit kept with no change counted (D-168, row "
     "5b-1635) - or, at revit_show, an EXECUTE capability whose every result "
     "is empty and whose own `refused` or `problem` gave the reason, with no "
     "flag of its raised (D-168's reading, carried to that door by row "
     "5b-2281) - or a capability that reads whose every result is empty and "
     "whose own `refused` says why it did not answer (row 5b-2373) - or a dry "
     "run the capability itself said no to, with no change counted (row 5b-2992)."),
    (NOT_RUN,
     "nothing ran in Revit and nothing needs undoing; choose or fix what the "
     "reply names, then ask again",
     "REFUSED is a no to what was asked; NOT RUN is when nothing said no - "
     "there was no capability by that name or those words, no Revit session to "
     "send it to, Heron's library could not be read, or Revit could not take "
     "it just then."),
    (ROLLED_BACK,
     "Heron did not keep it: it asked Revit to roll the whole job back; send "
     "it again only once what stopped it is fixed, or the modeller asks",
     "revit_change only: the job failed part way, Heron stopped it, the "
     "modeller pressed Discard, or it was asked as a dry run (D-155). What "
     "is known is that the rollback was asked for, and - where the add-in "
     "says so - that it held. A rollback the add-in says did not hold is "
     "OUTCOME UNKNOWN, and a Discard and a dry run are given this word only "
     "when the add-in said their rollback held."),
    (STILL_RUNNING,
     "do not send it again; no id follows a run yet, so ask the modeller what "
     "Revit shows",
     "Revit took it and has not finished, or is still asking the modeller. "
     "Sending it again is how one job is done twice. Also revit_undo_last "
     "once Revit's Undo is sent: Revit runs it after the reply, so it is "
     "sent, not yet done."),
    (UNKNOWN,
     "Heron cannot tell what this did in Revit; look at the model first, and "
     "do not send a change again",
     "The answer was lost, too large or unreadable; the failure is one Heron "
     "has no row for; a rollback was not confirmed, or a verdict contradicts "
     "itself; it ran - or Undo was sent - in a model this chat does not work "
     "on; a show stopped part way; or the door broke, or did not say how it "
     "ended."),
)

# THE SAME WORD, SAID OF A DRY RUN (D-155). ROLLED BACK's own line ends "send
# it again only once what stopped it is fixed" - and nothing stopped a dry
# run: it was asked to be rolled back, and it is given the word only when the
# add-in said that rollback held. So this one ending of ROLLED BACK carries
# these words after it, and says the one thing more that is known there. The
# word is still the table's, and nothing else decides it.
ROLLED_BACK_AS_ASKED = (
    "it was asked as a dry run and Heron kept nothing: Revit's Heron said the "
    "rollback held; send it without dry_run only when the modeller asks")

# AND OF A DRY RUN THE CAPABILITY ITSELF SAID NO TO, OR THAT HAD NOTHING TO DO
# (row 5b-2992). The line above told the modeller the trial was fine when the
# tool had turned it down. `_dry_run_ending` chooses between the three.
DRY_RUN_REFUSED = (
    "asked as a dry run, and the tool said no to it; nothing was kept, and the "
    "same call without dry_run would be refused too - tell the modeller the reason")
DRY_RUN_NOTHING_TO_DO = (
    "it was asked as a dry run, and Revit counted no change in it: there was "
    "nothing to change, and the same call without dry_run would change nothing")

# AND OF A JOB THAT STOPPED, WHEN THE ADD-IN SAID ITS ROLLBACK HELD (row
# 5b-1901). The table's own line says only that a rollback was asked for,
# which is all an error reply could say until row 5b-1559 gave it the field.
# The word is still the table's.
ROLLED_BACK_HELD = (
    "Heron did not keep it, and Revit's Heron said the rollback held - the "
    "model is as it was; send it again only once what stopped it is fixed, or "
    "the modeller asks")

# AND OF AN ADMIN OR PUBLISH JOB REFUSED AFTER ITS CODE RAN (row 5b-1933).
# Its group in the model was rolled back, or - D-192 - it had none; a file it
# wrote, or a document it made, saved or closed, is outside both and stands.
# The table's own line says "send it again once what stopped it is fixed",
# which would do that part a second time. The add-in says it with
# `outsideStands`, and `ranOutsideTheModel` for a job with no group at all.
# The word is still the table's.
_OUTSIDE_STANDS = (
    " - but what it did outside the model before it stopped (a file written, "
    "a document made, opened, saved or closed) still stands, and no undo takes "
    "it back; look at that before sending it again, which would do it a "
    "second time")
ROLLED_BACK_OUTSIDE_HELD = (
    "Heron rolled back what it did in the model, and Revit's Heron said the "
    "rollback held" + _OUTSIDE_STANDS)
ROLLED_BACK_OUTSIDE_ASKED = (
    "Heron asked Revit to roll back what it did in the model" + _OUTSIDE_STANDS)
ROLLED_BACK_NO_GROUP = (
    "it ran with no transaction group open in the model, and Heron counted "
    "that model unchanged before and after" + _OUTSIDE_STANDS)

#: How every outcome line starts. One spelling, here.
OUTCOME_LINE = "outcome: "
_OUTCOME_TAIL = " - "
_WORDS = tuple(row[0] for row in OUTCOMES)
_SAYS_NEXT = dict((row[0], row[1]) for row in OUTCOMES)

# heron_failure's five outcomes, each to its word - a classification that is
# already made, read here and never made a second time.
_BY_FAILURE = {
    failures.NEVER_RAN: NOT_RUN,
    failures.REFUSED: REFUSED,
    failures.RUNNING: STILL_RUNNING,
    failures.ROLLED_BACK: ROLLED_BACK,
    failures.UNKNOWN: UNKNOWN,
}

# THE WORD `_ended_by_reply` SAYS FOR A GOOD REPLY - ANSWERED, as one object,
# so `_ended` can tell it from an ANSWERED a door said itself and let a
# refusal or a failure said after it speak instead (row 5b-1563). The pair is
# the (word, says) form `_said_outcome` already reads; says None is the
# table's own words.
_ANSWERED_BY_REPLY = (ANSWERED, None)

# AND THE WORD A TOOL SAYS ONCE ITS ONE READ HAS ANSWERED AND IT GOES ON TO
# WORK ON WHAT CAME BACK - a Companion panel's (row 5b-1563). ANSWERED, a
# second object like the one above, so `_ended` can tell it apart: a refusal
# said after it speaks instead, as there; and a FAILURE said after it is NOT
# ANSWERED - Heron's own working stopped after the read, and the read opened
# nothing to keep anything.
_ANSWERED_THEN_WORKED = (ANSWERED, None)

# AND OF A KEEP IN WHICH REVIT COUNTED NO CHANGE (row 5b-2833; D-160 item 4: it
# never carries the plain rollback's words). Nothing stopped it, so "send it
# again only once what stopped it is fixed" sent a chat looking for a fault that
# is not there. The word stays ROLLED BACK, as the owner decided (D-160, D-168).
ROLLED_BACK_NOTHING_TO_KEEP = (
    "Revit counted no change, so there was nothing to keep; sending it again "
    "would change nothing again")

# The two labels `_ended` is given that are a word by themselves. "ok" is not
# one - it is KEPT at one door and ANSWERED at another, and the door says
# which - and "failed" is four different endings.
_BY_LABEL = {"refused": REFUSED, "handed_back": NOT_RUN}


def outcome_line(word, says=None):
    """The line a reply carries `word` on: `outcome: WORD - ` and what the
    word means and what to do next, whole. `says` is the door's own words
    for this ending, where the table's would be untrue of it
    (ROLLED_BACK_AS_ASKED and ROLLED_BACK_NOTHING_TO_KEEP)."""
    said = says or _SAYS_NEXT.get(word)
    return OUTCOME_LINE + word + (_OUTCOME_TAIL + said if said else "")


def kept_nothing(reply, provides):
    """
    NOTHING_CHANGED or REFUSED for a change the add-in answered `kept` in
    which nothing changed by every count Heron has - or None, which leaves it
    KEPT. D-168, on the owner's two answers of 2026-11-15: an empty keep says
    "nothing changed" (row 5b-1657), and a capability's own refusal that made
    nothing says REFUSED (row 5b-1635).

    `provides` is the capability's declared results, from its card
    (heron_brain.fragment_contract). EVERY ONE OF THESE MUST HOLD, or None:

      * Revit's change report is there, none of its events was unreadable,
        and it counted nothing - no event at all, or a total of 0 - with no
        element added, modified or deleted beside it. A reply from an add-in
        that sends no report is not read as empty;
      * the card declares at least one `role: result`, every one of them came
        back, and every one reads zero, as heron_validate.looks_empty reads a
        proof's negative leg. A card that declares no result says nothing a
        zero could be read off;
      * nothing could not be read: an import or a value Heron cannot judge
        leaves it KEPT.

    So a partial result - eleven pairs joined, the twelfth refused - is KEPT.
    Then REFUSED when the card's own no - its `refused`, or the text it
    declares as its refusal (`_own_no`) - holds something, and NOTHING_CHANGED
    when it does not.

    ONE FILLED RESULT DOES NOT STAND IN THE WAY OF A REFUSAL: one the card
    marks `state: true`, what the model holds whatever was done. Every other
    one still must read zero - see `_refused_beside_its_state`.
    """
    if not isinstance(reply, dict) or not isinstance(provides, list):
        return None
    changes = reply.get("changes")
    # A REPORT, NOT AN EMPTY OBJECT: `events` and `witnessed` are what say
    # Revit was listened to at all. A `changes` without them is not read as
    # nothing changed (the review of PR #888).
    if not isinstance(changes, dict) or "events" not in changes or "witnessed" not in changes:
        return None

    def number(value):
        try:
            return float(value or 0)
        except (TypeError, ValueError):
            return None

    if number(changes.get("unreadable")) != 0:
        return None
    if changes.get("witnessed") and number(changes.get("total")) != 0:
        return None
    if not changes.get("witnessed") and number(changes.get("events")) != 0:
        return None
    for key in ("elementsAdded", "elementsModified", "elementsDeleted"):
        if key in reply and number(reply.get(key)) != 0:
            return None

    return _by_its_results(reply, provides)


def _own_no(declared):
    """
    The name of the output holding a card's own no to what was asked, or None.

    `refused` where the card declares one. Else a TEXT output the card declares
    `role: refusal` - row 5b-2408: WRITE_FAMILY_SIZE_TABLE gives Revit's reason
    in `problem`, and a refused import never read REFUSED. BY THE ROLE, NEVER BY
    THE NAME: `problem` also stands beside work that was done
    (OPEN_FAMILY_FOR_EDITING writes a file first), so a card opts in once its
    code has been read. A LIST is what was passed over on the way, never this.
    """
    if any(d["name"] == "refused" for d in declared):
        return "refused"
    for d in declared:
        if d.get("role") == "refusal" and str(d.get("type") or "").strip().lower() == "string":
            return d["name"]
    return None


def _by_its_results(reply, provides):
    """
    REFUSED, NOTHING_CHANGED or None, read off the card's own results alone -
    the part of D-168's reading that needs no change report, so
    `kept_nothing` and `read_refusal` cannot read one card two ways (row
    5b-2373).

    None when the card declares no `role: result`, one did not come back, one
    holds something, or a value could not be judged. Else every result reads
    zero, and the card's own no (`_own_no`) decides: something in it is REFUSED -
    and beside a raised result flag, in a card that says it by role, None.
    A result holding something is passed over for REFUSED alone, and only as
    `_refused_beside_its_state` says.
    """
    declared = [d for d in provides if isinstance(d, dict) and d.get("name")]
    roles = dict((d["name"], d.get("role")) for d in declared)
    results = set(n for n, role in roles.items() if role == "result")
    values = reply.get("provides")
    if not results or not isinstance(values, dict) or not results <= set(values):
        return None
    strings = set(d["name"] for d in declared if d.get("role") == "result"
                  and str(d.get("type") or "").strip().lower() == "string")
    try:
        import heron_validate as HV
    except Exception:                                   # noqa: BLE001 - KEPT stands
        return None
    try:
        if not HV.looks_empty({"provides": dict((n, values[n]) for n in results)},
                              roles, results, strings):
            return REFUSED if _refused_beside_its_state(HV, declared, values) else None
        no = _own_no(declared)
        refused = values.get(no) if no else None
        if refused is None:
            return NOTHING_CHANGED
        kinds = dict((d["name"], str(d.get("type") or "").strip().lower()) for d in declared)
        said = (HV._as_found(refused) if kinds[no] == "string" else HV._as_count(refused))
        # looks_empty COUNTS A FLAG AS NOTHING, and a raised one is something
        # done: a no beside `imported true` is neither word.
        if said and no != "refused" and any(
                str(values[n]).strip().lower() != "false" for n in results if kinds[n] == "bool"):
            return None
    except Exception:                                   # noqa: BLE001 - KEPT stands
        return None
    if said is None:
        return None
    return REFUSED if said else NOTHING_CHANGED


def _refused_beside_its_state(HV, declared, values):
    """
    True when a card said no, and the only results holding anything are ones it
    marks `state: true` - what the model holds, read whether or not anything
    was written.

    Seen 2026-12-27 on Revit 2024: SET_FAMILY_FORMULA, refused by Revit on a
    parameter that had a formula, hands back that formula and its value, so a
    change that made nothing read KEPT - while the same refusal on a parameter
    without one read REFUSED.

    THE CARD SAYS WHICH VALUES THOSE ARE, never this code. Text beside a zero
    count is no sign of it: in another card the text is the thing made. So ALL
    of these, or the word stays KEPT:

      * the card's own no (`_own_no`) is declared TEXT and holds a sentence. A
        list or a count is what was passed over on the way;
      * at least one result is not marked, and every one of those reads zero.
        One that cannot be read is not zero, an object's type name included;
      * every result that is a flag reads false. looks_empty counts a flag as
        nothing, and a raised one is something done.

    NEVER NOTHING CHANGED: with no sentence saying no, a filled state stays in
    the way as before. A formula really cleared leaves `cleared true` and a
    value, and is KEPT.
    """
    kinds = dict((d["name"], str(d.get("type") or "").strip().lower()) for d in declared)
    no = _own_no(declared)
    if kinds.get(no) != "string" or not HV._as_found(values.get(no)):
        return False
    results = [d for d in declared if d.get("role") == "result"]
    done = [d["name"] for d in results if d.get("state") is not True]
    if not done or len(done) == len(results):
        return False
    for name in done:
        value = values[name]
        if kinds[name] == "bool":
            if str(value).strip().lower() != "false":
                return False
        elif (HV._as_found(value) if kinds[name] == "string" else HV._as_count(value)) != 0:
            return False
    return True


def shown_refusal(reply, provides):
    """
    The reason a capability run at revit_show gave for doing NOTHING, or None
    - row 5b-2281 (issue #2024). Said, the door's word is REFUSED: the
    table's own "or the capability itself said no and made nothing" (D-168),
    which `kept_nothing` reads for revit_change. Until this, revit_show said
    ANSWERED after every run, so ACTIVATE_DOCUMENT's "activated false - There
    is no file at ..." read as a switch that had worked.

    `provides` is the card's declared results (heron_brain.fragment_contract).
    EVERY ONE OF THESE MUST HOLD, or None and the word stays ANSWERED:

      * the card declares at least one `role: result`, every one came back,
        and they read empty as heron_validate.looks_empty reads them;
      * EVERY declared bool came back and reads false, whatever its role -
        looks_empty counts a flag as nothing, and a raised flag is something
        that happened: `activated true` is the switch done, and
        `leftBehindWritten true` is a file written while Revit was asked to
        switch. A flag that did not come back, or reads neither true nor
        false, is unknown, not false - RevitFragment.Report skips a value it
        cannot read (Codex on PR #2045). A no beside a thing done, or one
        that might have been, would say more than the run knew (D-168 item
        3), so the word stays ANSWERED and the findings say both;
      * the card's own `refused` or `problem` holds a reason. A card that did
        nothing and gave no reason - a selection of nothing found - is an
        answer, not a no, and stays ANSWERED.

    The reason is returned as the card wrote it, for the reply's first lines.
    """
    if not isinstance(reply, dict) or not isinstance(provides, list):
        return None
    values = reply.get("provides")
    if not isinstance(values, dict):
        return None
    declared = [d for d in provides if isinstance(d, dict) and d.get("name")]
    roles = dict((d["name"], d.get("role")) for d in declared)
    kinds = dict((d["name"], str(d.get("type") or "").strip().lower()) for d in declared)
    results = set(n for n, role in roles.items() if role == "result")
    if not results or not results <= set(values):
        return None
    if any(str(values.get(n)).strip().lower() != "false"
           for n in roles if kinds.get(n) == "bool"):
        return None
    reasons = [str(values.get(n) or "").strip() for n in ("refused", "problem")
               if n in roles and n in values]
    reasons = [r for r in reasons if r and r.lower() not in ("(null)", "0", "0 item(s)")]
    if not reasons:
        return None
    strings = set(n for n in results if kinds.get(n) == "string")
    try:
        import heron_validate as HV
        if not HV.looks_empty({"provides": dict((n, values[n]) for n in results)},
                              roles, results, strings):
            return None
    except Exception:                                   # noqa: BLE001 - ANSWERED stands
        return None
    return reasons[0]


def read_refusal(reply, provides):
    """
    The reason a capability that READS gave for not answering what was asked,
    or None - row 5b-2373 (issue #2265). SELECT_BY_PARAMETER_VALUE given a
    match word it does not know said "NOTHING was scanned" in its `refused`,
    `found 0` beside it, under a line that said ANSWERED - and a chat goes by
    that line, so "0 found" could be passed on as the answer.

    THE RULE IS revit_change's, `_by_its_results`: every declared result came
    back and reads zero, and the card's own `refused` holds something. Two
    things more, because in a read `refused` can stand beside a real answer,
    and in doubt the word stays ANSWERED:

      * `refused` is declared TEXT - the card's sentence about the request.
        A LIST or a count is what it passed over on the way (a family Revit
        would not open), and finding none among the rest is an answer. The
        same line heron_checklists._declined draws;
      * no result that is a flag reads anything but false: a raised one is a
        finding, and `looks_empty` counts a flag as nothing.

    A flag that is NOT a result does not stand in the way, as it does in
    `shown_refusal`: a read does nothing a flag could report, and the card
    this was found on sends `scannedWholeModel true` with its refusal.

    `problem` is not read: no card that reads declares one, and a rule for a
    name nothing uses would be a guess.
    """
    if not isinstance(reply, dict) or not isinstance(provides, list):
        return None
    if _by_its_results(reply, provides) != REFUSED:
        return None
    values = reply["provides"]
    declared = [d for d in provides if isinstance(d, dict) and d.get("name")]
    kinds = dict((d["name"], str(d.get("type") or "").strip().lower()) for d in declared)
    if kinds.get("refused") != "string":
        return None
    if any(str(values.get(d["name"])).strip().lower() != "false" for d in declared
           if d.get("role") == "result" and kinds[d["name"]] == "bool"):
        return None
    said = str(values.get("refused") or "").strip()
    return said if said.lower() not in ("", "none", "null", "(null)") else None


def outcome_of(text):
    """
    The word a door's reply states, or None - read off the one place the
    line is written, the reply's second line. For a host, and for the
    `_meta` `_Labelled.call_tool` sends: one line written, one line read, so
    the two can never disagree.
    """
    lines = text.split(NEWLINE, 2) if isinstance(text, str) else []
    if len(lines) < 2 or not lines[1].startswith(OUTCOME_LINE):
        return None
    word = lines[1][len(OUTCOME_LINE):].split(_OUTCOME_TAIL, 1)[0]
    return word if word in _WORDS else None


def _outcome(word, answer=None, says=None):
    """
    THE WORD FOR HOW THIS CALL ENDED, said by the door on the line before
    the `_ended` it goes with, wherever that label is not a word by itself -
    and the answer handed back unchanged, as `_ended` hands it.

    It changes nothing `_ended` says: the activity list's label is its own.
    `says` replaces what the table's line goes on to say, for the endings it
    would be untrue of (ROLLED_BACK_AS_ASKED, ROLLED_BACK_NOTHING_TO_KEEP).
    """
    _ctx.how = (word, says) if says else word
    return answer


def _sent():
    """
    Said by a door on the line before its request leaves for Revit. From
    there on a fault in Heron's own code is no longer "nothing happened":
    `_after_it_left` reads this, and answers OUTCOME UNKNOWN rather than let
    the exception reach the host.
    """
    _ctx.sent = True


def _failure_outcome(failure):
    """
    A classified failure's word: heron_failure's own outcome, through
    `_BY_FAILURE` - for a code heron_failure HAS A ROW FOR.

    ANYTHING IT DOES NOT POSITIVELY RECOGNISE IS OUTCOME UNKNOWN, at every
    door. `analyse` files an unrecognised code on a read as unknown too since
    2026-11-19 (row 5b-1560; it was "refused"): `handler_failed` is left out
    of its table on purpose, and the bridge raises it after the job may have
    run. A reply with no `ok` and no code at all goes the same way.

    AND SO IS NOTHING COMING BACK AT ALL. `no_reply` is what `analyse` makes
    of that, filed as unknown on a read as on a change since row 5b-1560 (it
    was never-ran, beside the reason "Heron cannot tell whether Revit was
    reached"). It has no row either, so the one rule covers it.

    AND A ROLLBACK THE ADD-IN SAYS DID NOT HOLD (row 5b-1901). A refusal
    after a rollback carries `rolledBack` since row 5b-1559, and false there
    means Revit did not say it rolled back, or Heron's rollback check found
    something the job added still standing - so the model may not be as it
    was, whatever the code. That is OUTCOME UNKNOWN at every door: on a read,
    the group is Heron's own scratch one (capture_view rolls one back), and
    one that did not roll back is a model a read changed.
    """
    if not failures.recognised(failure.code):
        return UNKNOWN
    if getattr(failure, "rollback_held", None) is False:
        return UNKNOWN
    return _BY_FAILURE.get(failure.outcome, UNKNOWN)


def _change_outcome(reply):
    """
    How a change the add-in answered `ok` ended - from the add-in's own
    `verdictKind`, the field heron_run_records already prints the verdict by.
    Never from `ok` alone, and never from the verdict's sentence.

    KEPT only when the add-in says "kept", and ROLLED BACK only when it says
    the rollback HELD (`rolledBack`, which RevitFragment.WithVerdict sets
    only when Revit reported the group rolled back and nothing the run added
    still stands) - the modeller's Discard is one, and a run sent without
    `apply`, which is a dry run (D-155), is the other.

    AND ONLY WHEN THE FIELDS BESIDE THE VERDICT AGREE WITH IT. The add-in
    writes `applied`, `rolledBack`, `asked` and `kept` in the same reply, and
    today they cannot disagree with `verdictKind`. A reply in which they do -
    kept beside a rollback, kept beside a modeller who was asked and did not
    keep, discarded beside `applied` - is from an add-in this server was not
    written against, and one field is wrong: which one is not knowable here,
    so it is not known. The same goes for a rollback that did not hold or
    was not confirmed, and an `ok` old enough to name no verdict at all.
    """
    kind = reply.get("verdictKind")
    declined = bool(reply.get("asked")) and not reply.get("kept")
    if kind == "kept":
        if (reply.get("rolledBack") is True or reply.get("applied") is False
                or declined):
            return UNKNOWN
        return KEPT
    # "unchanged" (D-160): asked to keep, Revit counted no change, rolled back.
    if kind in ("rolledBack", "discarded", "unchanged") and reply.get("rolledBack") is True:
        if reply.get("applied") is True or reply.get("kept") is True:
            return UNKNOWN
        return ROLLED_BACK
    return UNKNOWN


def _nothing_to_keep(reply):
    """
    ROLLED_BACK_NOTHING_TO_KEEP for a change the add-in answered "unchanged"
    whose rollback held, or None - then the table's own line stands (row
    5b-2833). None too where the run did work outside the model
    (`outsideStands`): the verdict above the line says what still stands, and
    "sending it again would change nothing" would be untrue of a file.
    """
    if (reply.get("verdictKind") == "unchanged" and reply.get("outsideStands") is not True
            and _change_outcome(reply) == ROLLED_BACK):
        return ROLLED_BACK_NOTHING_TO_KEEP
    return None


def _dry_run_ending(reply, provides):
    """
    (word, says) for a dry run whose rollback HELD (row 5b-2992) - the caller has
    read that already, and OUTCOME UNKNOWN is its to say.

    Revit's change report is taken before the rollback, so it holds what the tool
    did. Where the reply has one, the reading is a kept change's own
    (`kept_nothing`): a tool that said no after changing something is no refusal,
    and stays ROLLED BACK. An older add-in sends no report; then the card's own
    results can say REFUSED, and nothing is said of what Revit counted. Work done
    outside the model is not rolled back, so that run keeps its words too.
    """
    if reply.get("outsideStands") is True or reply.get("ranOutsideTheModel") is True:
        return ROLLED_BACK, ROLLED_BACK_AS_ASKED
    counted = isinstance(reply.get("changes"), dict)
    came_to = (kept_nothing(reply, provides) if counted
               else _by_its_results(reply, provides) if isinstance(provides, list) else None)
    if came_to == REFUSED:
        return REFUSED, DRY_RUN_REFUSED
    if came_to == NOTHING_CHANGED and counted:
        return ROLLED_BACK, DRY_RUN_NOTHING_TO_DO
    return ROLLED_BACK, ROLLED_BACK_AS_ASKED


def _said_outcome(tool, reply, label, how):
    """
    The reply with its outcome line, for a tool heron_tools.STATES_OUTCOME
    lists - and untouched for every other tool, and for an answer that is
    not text.

    THE WORD is the one the door said (`_outcome`, or `_failure_ended` for a
    classified failure); with none said, the label when the label is a word
    by itself (`_BY_LABEL`); and otherwise OUTCOME UNKNOWN.

    ROLLED BACK IS PRINTED ONLY FOR A TOOL THAT OPENS SOMETHING TO ROLL BACK
    (heron_tools.writes). heron_failure calls `fragment_threw`,
    `ran_too_long` and `dialog_refused` rolled back whichever operation
    they came from, and on the read and show paths nothing is: no
    transaction is open (RevitFragment, the `!writing` branch). There the
    word is NOT ANSWERED for a tool that only reads, and OUTCOME UNKNOWN for
    one that acts on the screen - a selection or a view the run changed
    before it stopped is still changed.

    THE SECOND LINE, directly under the reply's opening sentence. Not the
    first and not the last, because both ends of a door's reply are already
    held by tests/test_mcp_serves.py: a kept change to a model never saved
    OPENS with the NEVER SAVED warning, and a hand-back CLOSES on the
    sentence that names the door to call again. Nothing a door wrote is
    moved or dropped: take the line out and the reply is what it was
    (tests/test_outcome_line.py).
    """
    if tool not in tools.STATES_OUTCOME or not isinstance(reply, str):
        return reply
    word, says = word_said(tool, label, how)
    if not reply.strip():
        return outcome_line(word, says)
    # NO OTHER LINE OF THE REPLY MAY PASS FOR THIS ONE (second review,
    # 2026-11-12). A chat is told to go by the `outcome:` line, and a door's
    # reply quotes text Heron did not write: a refusal's message, a fragment's
    # exception, a name from the model. A line of it that starts the way the
    # outcome line starts is set in by two spaces - nothing is dropped and
    # every word is still there - so the reply has ONE such line, whatever was
    # quoted. The doors put model text on one line themselves
    # (heron_run_records.as_data); this is the backstop for what they print
    # that may span lines by design, such as a compile error.
    first, newline, rest = _not_the_line(reply).partition(NEWLINE)
    return first + NEWLINE + outcome_line(word, says) + newline + rest


def word_said(tool, label, how):
    """
    (word, says): the word `_said_outcome` puts on `tool`'s line for this
    label and this word said - read once, here, for the line and for a
    caller that needs the word of a body it ran without a reply to print
    (heron_checklist's checks, row 5b-1563), so the two cannot disagree.
    """
    says = None
    if isinstance(how, tuple) and len(how) == 2:
        how, says = how
    word = how if how in _WORDS else _BY_LABEL.get(label, UNKNOWN)
    if word != how:
        says = None
    if word == ROLLED_BACK and not _changes_model(tool):
        word = NOT_ANSWERED if tools.risk_of(tool) <= tools.ANALYZE else UNKNOWN
        says = None
    return word, says


def _not_the_line(text):
    """`text` with every line that starts as the outcome line does set in by
    two spaces. Any spelling of it: a chat reading by eye is not a parser."""
    start = OUTCOME_LINE.strip()
    return NEWLINE.join(("  " + line) if line[:len(start)].lower() == start else line
                        for line in text.split(NEWLINE))


def _after_it_left(tool, error):
    """
    The answer for a door whose own code raised AFTER its request had left
    for Revit - or None, and the exception goes on to the host as before.

    AN EXCEPTION OUT OF A DOOR IS REPORTED BY THE SDK AS "Error executing
    tool revit_change" AND NOTHING ELSE. Before the request leaves that is
    the truth - the tool failed and Revit was not asked. After it, the same
    sentence says nothing of a change Revit may have made and kept, and a
    tool that "failed" is what a chat sends again. So from `_sent()` on the
    door answers for itself: OUTCOME UNKNOWN, the sentence that sends a
    person to the model, and no exception - which also means no `isError`.

    WHAT RAISED IS RECORDED AND NOT REPEATED. The kind of fault is named in
    the reply; its text is not, for the reason the SDK keeps a crash's text
    on the server - it can quote what the model sent. The traceback goes to
    this process's stderr, which is the host's log for the server, and the
    activity list has the call as failed (`_recorded` notes it).
    """
    if tool not in tools.STATES_OUTCOME or not getattr(_ctx, "sent", False):
        return None
    try:
        sys.stderr.write("Heron: %s raised after its request had left for Revit, "
                         "and answered OUTCOME UNKNOWN:%s" % (tool, NEWLINE))
        traceback.print_exception(type(error), error, error.__traceback__,
                                  file=sys.stderr)
    except Exception:                                # noqa: BLE001 - the answer matters more
        pass
    _outcome(UNKNOWN)
    return ("%s broke in Heron's own code (%s) after its request had gone to "
            "Revit, so Heron cannot tell you what Revit did with it.%s"
            "Look at the model before anything is sent again - repeating a "
            "change could do the work twice."
            % (tool, type(error).__name__, NEWLINE))


def _ended(outcome, answer=None):
    """
    HOW THIS CALL ENDED, said by the code that knows - for the Companion's
    activity list - and the answer handed back unchanged, so a tool writes
    `return _ended("refused", text)` (row 5b-274).

    The list used to guess it from the answer's first line, and got two
    kinds of reply backwards: a words-path hand-back was labelled refused,
    and an add-in refusal whose first line said nothing of refusing was
    labelled OK. Say "ok", "refused", "failed" or "handed_back"
    (heron_companion.Activity.OUTCOMES); a call that says nothing is still
    guessed, as before. Display only: it never changes the answer.
    """
    _ctx.outcome = outcome
    # A GOOD REPLY'S ANSWERED GIVES WAY to a refusal or a failure said after it
    # (row 5b-1563): a single-purpose tool reads the reply, then may find it came
    # from another model (refused) or that it acted there (failed) - and the
    # label it gives then is the word, through `_BY_LABEL`, as it is the label.
    if outcome in ("refused", "failed") and getattr(_ctx, "how", None) is _ANSWERED_BY_REPLY:
        _ctx.how = None
    # AND ONE THAT GOES ON TO WORK ON ITS READ (`_answered_by_read`): a
    # refusal after it is the label's word, a failure after it NOT ANSWERED.
    if getattr(_ctx, "how", None) is _ANSWERED_THEN_WORKED:
        if outcome == "refused":
            _ctx.how = None
        elif outcome == "failed":
            _ctx.how = NOT_ANSWERED
    return answer


def _answered_by_read():
    """
    Said by a tool whose one revit_read has answered, before it works on what
    came back - a Companion panel's (row 5b-1563): ANSWERED, unless it then
    says "refused" (the label's word) or "failed" (NOT ANSWERED) - so each
    `return _ended(...)` after the read keeps the one form it is written in.
    """
    _ctx.how = _ANSWERED_THEN_WORKED


def _failure_ended(failure):
    """A classified bridge failure's label: a refusal only when Revit or the
    add-in said no (heron_failure's REFUSED). Never ran, still running,
    rolled back and an unknown outcome all mean the work was not done as
    asked, which the list calls failed.

    AND THE WORD FOR THE OUTCOME LINE, which keeps apart the four endings
    that label folds into one (`_failure_outcome`, row 5b-1159) - with
    ROLLED_BACK_HELD's words when the add-in said the rollback held (row
    5b-1901) - and, for an Admin or Publish job the add-in says did work
    outside the model, words saying that part stands (row 5b-1933): after a
    rollback that held, after one only asked for, or with no group at all
    (D-192). `_said_outcome` drops them wherever ROLLED BACK is not printed."""
    word = _failure_outcome(failure)
    says = None
    if word == ROLLED_BACK:
        held = getattr(failure, "rollback_held", None) is True
        if getattr(failure, "ran_outside", None) is True:
            says = ROLLED_BACK_NO_GROUP
        elif getattr(failure, "outside_stands", None) is True:
            says = ROLLED_BACK_OUTSIDE_HELD if held else ROLLED_BACK_OUTSIDE_ASKED
        elif held:
            says = ROLLED_BACK_HELD
    _outcome(word, says=says)
    return "refused" if failure.outcome == FAILURE_REFUSED else "failed"


def _ended_by_reply(tool, reply):
    """
    HOW A SINGLE-PURPOSE TOOL'S CALL ENDED, said from the add-in's reply the
    moment it arrives (row 5b-389). revit_levels, revit_views and the rest
    send one operation and answer from it, so the reply is what knows: a
    good one is "ok", and a missing or failed one is labelled by
    heron_failure's own classification through _failure_ended, exactly as
    the three doors label theirs. `writes` is the tool's declared risk
    (heron_tools.writes), never a flag typed here.

    The lines after it still speak last: the pin's refusal is
    `return _ended("refused", wrong_model)`. Display only, like _ended - the
    answer each branch returns is untouched.
    """
    failure = analyse(reply, writes=tools.writes(tool))
    _ended("ok" if failure is None else _failure_ended(failure))
    # AND ITS WORD, for the outcome line (row 5b-1563): a good reply to a tool
    # that keeps nothing in the model is ANSWERED - it ran, and what follows is
    # its answer. A failure's word is already said by `_failure_ended`. A
    # refusal or a failure the tool says after it - the pin's - speaks instead
    # (`_ended`), and no Revit to ask is NOT RUN, said before the session is
    # resolved.
    if failure is None and not _changes_model(tool):
        _ctx.how = _ANSWERED_BY_REPLY


def _recorded(fn):
    """
    The same tool, and a line on the Companion's activity list (D-108,
    docs/40 section 7) - the tool's name, the first line of its answer, how
    it ended and how long it took.

    functools.wraps keeps the signature the SDK reads, which
    tests/test_mcp_serves.py checks against the real SDK. The answer and any
    exception pass through untouched, and a fault in the recording is
    dropped: the list is display, and must never cost a tool its answer. A
    tool called from inside another is not listed twice.

    AND THE ONE PLACE A CHAT HEARS THAT ITS CODE IS OLD. While RUNNING finds
    a file changed since it was loaded, a tool that changes the model is
    refused before its body runs, and every answer ends with one line saying
    to reopen the chat - a read still answers in full (heron_running_code has
    the decision). Nothing changed, nothing is added: a stat per file.

    AND WHERE A DOOR'S REPLY GETS ITS OUTCOME LINE (`_said_outcome`, row
    5b-1159) - here, once, so the body of a door is the same text it always
    was, and the Companion's page and Revit's Heron panel, which run that
    body through `_through`, read exactly what they read before.
    """
    @functools.wraps(fn)
    def run(*a, **k):
        with _revit_lock:
            return _run(*a, **k)

    def _run(*a, **k):
        outer = not getattr(_depth, "busy", False)
        _depth.busy = True
        # HOW IT ENDED, AS THE TOOL SAID IT (_ended, row 5b-274). Emptied
        # before the call and put back after, so a tool called inside
        # another never speaks for the outer one's line.
        kept, _ctx.outcome = getattr(_ctx, "outcome", None), None
        kept_how, _ctx.how = getattr(_ctx, "how", None), None
        if outer:
            # NOTHING HAS LEFT FOR REVIT YET, in this call (`_sent`).
            _ctx.sent = False
        started, clock = time.strftime("%H:%M:%S"), time.time()
        broke = False
        try:
            reply = _refused_for_old_code(fn.__name__)
            if reply is None:
                reply = fn(*a, **k)
        except Exception as error:
            if outer:
                _note(fn.__name__, started, time.time() - clock, error=error)
            # A DOOR THAT BREAKS AFTER ITS REQUEST HAS LEFT STILL ANSWERS
            # (`_after_it_left`); every other exception goes on, as before.
            reply = _after_it_left(fn.__name__, error) if outer else None
            if reply is None:
                raise
            broke = True
        finally:
            said, _ctx.outcome = getattr(_ctx, "outcome", None), kept
            how, _ctx.how = getattr(_ctx, "how", None), kept_how
            if outer:
                _depth.busy = False
        if outer and not broke:
            _note(fn.__name__, started, time.time() - clock, reply=reply, outcome=said)
        if outer:
            # AFTER THE NOTE, so the activity list still shows the reply's own
            # first sentence; and only for the call the host made - a door
            # run inside another tool answers that tool, not the chat.
            reply = _said_outcome(fn.__name__, reply, said, how)
            reply = _said_old_code(reply)
        return reply
    return run


def _changes_model(tool):
    """heron_tools.writes, and a tool nobody declared is never harmless."""
    try:
        return tools.writes(tool)
    except tools.NotDeclared:
        return True


def _old_code():
    """What RUNNING finds changed - and nothing when the watch itself faults,
    which leaves a tool as it was before the watch existed rather than
    costing every tool its answer."""
    try:
        return RUNNING.changed()
    except Exception:                                # noqa: BLE001 - never cost a tool its answer
        return []


def _refused_for_old_code(tool):
    """The refusal, said as one, when `tool` would change the model and this
    process is not running the code on disk - else None."""
    if _changes_model(tool) and _old_code():
        return _ended("refused", running_code.REFUSED)
    return None


def _said_old_code(reply):
    """The reply with one line after it while this process is not running the
    code on disk, and untouched otherwise. A refusal for it already says so."""
    if not _old_code():
        return reply
    if isinstance(reply, str):
        if running_code.REFUSED in reply:
            return reply
        return reply + NEWLINE + NEWLINE + running_code.SAID
    if isinstance(reply, (list, tuple)):
        return list(reply) + [running_code.SAID]
    return reply


def _note(tool, started, seconds, reply=None, error=None, outcome=None):
    # A TOOL THAT ANSWERS WITH A PICTURE ANSWERS WITH A LIST - its words, then
    # the image (revit_view_image). The list shows the words, never the repr
    # of an image object.
    if isinstance(reply, (list, tuple)):
        reply = next((part for part in reply if isinstance(part, str)), "")
    try:
        _companion_module().ACTIVITY.record(tool, started, seconds, reply=reply, error=error,
                                            outcome=outcome)
    except Exception:                                # noqa: BLE001 - display only
        pass


def _companion_module():
    """mcp/companion, imported on first use - it is not on the server's path.
    Put on the path ONCE: this runs for every tool call a chat makes, and it
    added the folder again each time until row 5b-427."""
    folder = os.path.normpath(os.path.join(
        os.path.dirname(os.path.abspath(__file__)), "..", "companion"))
    if folder not in sys.path:
        sys.path.insert(0, folder)
    import heron_companion as companion_page
    return companion_page


def __getattr__(name):
    """
    `server`, made the first time anything asks this module for it - and only
    once: it is this module's own name from then on, and this is not asked
    again. Not made as the module loads, because what it is told and which
    tools it registers turn on LIBRARY_ONLY, which the entry file sets first
    (started, above). A file of the server loaded alone asks for it without
    that call, and is served every tool, as an import always was.
    """
    if name != "server":
        raise AttributeError("module %r has no attribute %r" % (__name__, name))
    global server
    options = {"version": bridge.HERON_VERSION} if _TAKES_VERSION else {}
    server = _Labelled("heron", instructions=_host_instructions(), **options)
    return server


# One chat, one Revit. Lives as long as this server does, which is as long as
# the chat does - the correct scope for a binding (docs/25).
binding = SessionBinding()

# One chat, one MODEL - the other half of the same question (Golden Rule 20),
# and the approval the user has actually been shown. Same scope, same reason.
pinned = DocumentPin()
approval = PendingApproval()
