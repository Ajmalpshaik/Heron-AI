#!/usr/bin/env python3
# Heron-Agent:  HERON-SES-DIS-001, HERON-SES-LST-002, HERON-MCP-CON-002, HERON-MCP-REC-009
# Heron-Step:   1
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  bridge
# See docs/29-metadata-standard.md

"""
Heron bridge client - Step 1.

Finds every connected Revit, talks to one, and proves the chain works.
No Revit API, no MCP yet. Just: can something outside Revit reach inside it?

    python mcp/client/heron_bridge_client.py           # list connected sessions
    python mcp/client/heron_bridge_client.py ping      # ping every session
    python mcp/client/heron_bridge_client.py ping 24312
    python mcp/client/heron_bridge_client.py count     # count elements in the open model
    python mcp/client/heron_bridge_client.py count 24312
    python mcp/client/heron_bridge_client.py doctor    # diagnose a failure
    python mcp/client/heron_bridge_client.py release   # hand this Revit back, and the
                                                       # models this conversation holds
    python mcp/client/heron_bridge_client.py stop      # stop Heron, and the job
                                                       # Revit is running now
    python mcp/client/heron_bridge_client.py stop --session 63712
                                                       # ...in that Revit; with two
                                                       # connected it must be named
    python mcp/client/heron_bridge_client.py validate report-level-elevations
                                                       # run one fragment through the
                                                       # phases a proof needs, and
                                                       # record what came back
    python mcp/client/heron_bridge_client.py try-once <draft-fragment>
                                                       # run a DRAFT once on the model
                                                       # in front; Revit asks the
                                                       # modeller Keep or Discard (D-119)

Two rules from the field notes (docs/00e, docs/25) are enforced here:

  * The discovery file is an ADDRESS BOOK. Static facts only. The open
    document is never read from it - that is what produced the stale-name
    trap, where the list still said BL006A after BL003A was opened.

  * A discovery file is NOT proof a bridge is alive. Revit crashes without
    cleaning up. Every session is verified by actually talking to it, and
    dead entries are removed.
"""

import hashlib
import io
import json
import ntpath
import os
import posixpath
import re
import subprocess
import sys
import threading
import time
import uuid


def local_app_data(environ=None, system=None):
    """
    The machine-local application-data folder, resolved the way .NET resolves
    Environment.SpecialFolder.LocalApplicationData - so that this file and
    platform/Heron.Core/HeronPaths.cs, two of the files allowed to resolve a
    special folder, name the SAME folder on every system.

    On Windows: %LOCALAPPDATA%, and if it is somehow missing, the profile's
    AppData\\Local, which is where Windows keeps that folder.

    Elsewhere: $XDG_DATA_HOME when it is an ABSOLUTE path, else
    ~/.local/share. .NET ignores a relative XDG_DATA_HOME, and ignores
    LOCALAPPDATA altogether off Windows - both measured with the .NET 10 SDK
    on 2026-09-23, and tests/test_bridge_paths.py asks .NET again wherever it
    can.

    Until then this was `os.environ.get("LOCALAPPDATA", "")`, and off Windows
    that made both folders RELATIVE - `Heron/logs`, inside whatever folder the
    process happened to start in - while the .NET side named ~/.local/share
    (FRAGMENT-ISSUES row 5b-168).
    """
    import ntpath
    import posixpath
    env = os.environ if environ is None else environ
    if (os.name if system is None else system) == "nt":
        found = env.get("LOCALAPPDATA", "")
        if found.strip():
            return found
        home = env.get("USERPROFILE") or os.path.expanduser("~")
        return ntpath.join(home, "AppData", "Local")
    # Each system's own separators, whichever system asks - so the rule can
    # be checked for both on either.
    xdg = env.get("XDG_DATA_HOME", "")
    if xdg.strip() and xdg.startswith("/"):
        return xdg
    home = env.get("HOME") or os.path.expanduser("~")
    return posixpath.join(home, ".local", "share")


def temp_folder(environ=None, system=None):
    """
    The temporary folder, as .NET's Path.GetTempPath names it - the other
    folder HeronPaths.cs resolves that this file mirrors.

    On Windows: TMP, then TEMP, then USERPROFILE, then the Windows folder -
    GetTempPath's own order, which is not Python's `tempfile` (TMPDIR first,
    then TEMP before TMP). Elsewhere: TMPDIR, else /tmp.

    WHY HERON NEEDS IT AT ALL (D-135). A Microsoft Store Claude keeps a
    private copy of %LOCALAPPDATA% for every process it starts, the MCP
    server included, so a note a chat leaves under %LOCALAPPDATA%\\Heron is
    one Revit - not such a process - never sees (row 5b-416). The temporary
    folder is not copied: on the owner's laptop on 2026-10-17 a folder and a
    file written there from inside the app were seen on the real disk from
    outside it. HeronPaths.Companion is built on Path.GetTempPath() for the
    same reason, and tests/test_data_home.py holds the two together. Both
    halves name the Companion's folder through `shared_temp_folder()` below,
    which steps out of Revit's own temporary folder (D-136).
    """
    env = os.environ if environ is None else environ
    if (os.name if system is None else system) == "nt":
        for name in ("TMP", "TEMP", "USERPROFILE"):
            found = env.get(name, "")
            if found.strip():
                return found
        return env.get("SystemRoot") or env.get("windir") or "C:\\Windows"
    found = env.get("TMPDIR", "")
    return found if found.strip() else "/tmp"


_GUID_NAME = re.compile(r"[0-9A-Fa-f]{8}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{12}\Z")


def shared_temp_folder(environ=None, system=None):
    """
    The temporary folder a chat and Revit share - HeronPaths.SharedTemp,
    mirrored (D-136): `temp_folder()`, stepped out of for as long as its last
    part is named like a GUID.

    Revit runs with a temporary folder of its own, a sub-folder of the user's
    named by a GUID and new at each start - seen on the owner's laptop on
    2026-10-18 as Temp\\63835622-bdd8-4d57-a4a9-19a6afb83cd6 - so the add-in's
    Path.GetTempPath() named a folder no chat writes (row 5b-1100). The
    add-in steps out of it; this does the same, so a chat whose own TMP is
    Revit-style still names the folder the add-in reads. Every such level and
    only the 8-4-4-4-12 form with its hyphens, as HeronPaths.cs has it; a
    folder not named so is returned exactly as `temp_folder()` gave it.
    """
    nt = (os.name if system is None else system) == "nt"
    paths = ntpath if nt else posixpath
    folder = temp_folder(environ, system)
    while True:
        bare = folder.rstrip("\\/" if nt else "/")
        parent = paths.dirname(bare)
        if not bare or not parent or not _GUID_NAME.match(paths.basename(bare)):
            return folder
        folder = parent


#: The list of folders HeronPaths writes for everything that runs before, or
#: outside, a Heron assembly (Q-58): platform/heron-folders.json.
FOLDER_LIST = os.path.join(
    os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))),
    "platform", "heron-folders.json")

#: The Windows number of each special folder that list may name. They are
#: .NET's own Environment.SpecialFolder values, which ARE the shell's CSIDLs,
#: so SHGetFolderPathW answers here what GetFolderPath answers in HeronPaths
#: and in Get-HeronFolder - never an environment variable, which can name
#: another folder than the one Windows keeps (row 5b-1746). A name the list
#: gains and this has not got stops by name; tests/test_heron_folders.py fails
#: on it first.
SPECIAL_FOLDERS = {"ApplicationData": 0x1A, "LocalApplicationData": 0x1C,
                   "CommonApplicationData": 0x23, "ProgramFiles": 0x26}


def special_folder(name):
    """Windows' own folder for a .NET special-folder name, or LookupError.

    .NET Framework's GetFolderPath, which Windows PowerShell 5.1 calls, makes
    this call and reads a negative answer as no folder; so does this.
    """
    if name not in SPECIAL_FOLDERS:
        raise LookupError("Heron's folder list names '%s', which is not a Windows "
                          "folder this knows. Fetch the Heron files again." % name)
    if os.name != "nt":
        raise LookupError("%s is a Windows folder, and this is not Windows" % name)
    import ctypes
    found = ctypes.create_unicode_buffer(260)
    said = ctypes.windll.shell32.SHGetFolderPathW(None, SPECIAL_FOLDERS[name],
                                                  None, 0, found)
    if said < 0 or not found.value:
        raise LookupError("Windows has no %s folder for this account" % name)
    return found.value


def heron_folder(name, fill=None, list_path=None, special=None):
    """One folder from the list HeronPaths wrote, platform/heron-folders.json.

    THE PYTHON TWIN OF Get-HeronFolder in tools/HeronRevit.ps1, and like it
    it builds no Heron path: the entry names a Windows special folder and the
    parts under it, and `fill` fills the blanks - {"release": "2024"}, or
    {"release": "*"} for a glob. A value that could step out of its folder is
    refused. `special` resolves the folder's name; Windows' own answer unless
    a test hands it another.

    LookupError, saying why in a sentence a person can act on, when the list
    is not there, has not got the folder, or a blank is left unfilled.
    """
    path = list_path or FOLDER_LIST
    try:
        with io.open(path, encoding="utf-8") as fh:
            folders = json.load(fh).get("folders")
    except (OSError, ValueError, AttributeError):
        raise LookupError("Heron's folder list at %s cannot be read, so where '%s' is "
                          "cannot be told. The Heron files are incomplete - fetch them "
                          "again." % (path, name))
    entry = folders.get(name) if isinstance(folders, dict) else None
    if not isinstance(entry, dict):
        raise LookupError("Heron's folder list at %s has no folder called '%s'. The "
                          "Heron files do not match each other - fetch them again."
                          % (path, name))
    where = (special or special_folder)(str(entry.get("under")))
    for part in entry.get("parts") or []:
        text = str(part)
        for key, value in (fill or {}).items():
            value = str(value)
            if re.search(r"[\\/]", value) or value in ("", ".", ".."):
                raise LookupError("'%s' is not a %s this can put in a folder name"
                                  % (value, key))
            text = text.replace("{%s}" % key, value)
        if "{" in text or "}" in text:
            raise LookupError("Heron's folder list wants '%s' filled in for '%s' and "
                              "nothing was given for it" % (text, name))
        where = ntpath.join(where, text)
    return where


# DERIVED state: machine-local, never roaming (D-17). A roaming discovery
# file would follow the user to a PC where that process does not exist.
DISCOVERY_DIR = os.path.join(local_app_data(), "Heron", "bridges")
LOG_DIR = os.path.join(local_app_data(), "Heron", "logs")
# HeronPaths.Runs: one record per fragment write, named by its workflow id,
# which heron_run_record pages back from disk (FRAGMENT-ISSUES 5b-407).
# Read here, never written - the add-in writes and prunes it.
RUNS_DIR = os.path.join(local_app_data(), "Heron", "runs")
PROTOCOL_VERSION = 2
CONNECT_TIMEOUT_S = 2.0

# The settings the ADD-IN reads, read from this side too. Stdlib only, so the
# client stays runnable on a machine where nothing else is installed - which is
# the whole reason `doctor` exists.
import heron_config                            # noqa: E402

# THIS CHAT, for the lifetime of this process - which is the lifetime of one
# chat. Sent with every request so the add-in's lease can tell "the same chat
# coming back after a reconnect" from "a second chat arriving". Those two look
# identical at the pipe, and confusing them is what made the old behaviour
# chop a job in half.
#
# NOT the session token: that is minted per Revit connect and read from the
# discovery file, so every chat talking to one Revit reads the SAME token. It
# authenticates the Revit, not the chat, and cannot tell them apart.
#
# Random and meaningless on purpose. It identifies a conversation, never a
# person or a machine.
#
# HERON_CLIENT_ID OVERRIDES IT, and that exists because the sentence above is
# only true of a long-running client. The MCP server is one process for one
# chat, so a fresh id per process is exactly right. A COMMAND LINE IS NOT: each
# invocation is its own process, so every command looked like a NEW chat and
# the previous one's lease sat orphaned for five minutes. Two commands in a row
# were refused - found 2026-09-06, one fragment into the first proving run.
#
# Setting it makes several commands one conversation, which is what they are.
#
# ONE ID PER PERSON, SET EVERYWHERE, and the reason is the case the paragraph
# above does not cover: a single conversation that uses BOTH doors. An assistant
# holding the MCP server open and also running this client from a command line
# is one chat by any honest reading - and Heron saw two, refused the second, and
# said "in use by another chat". That refusal is correct and it is not a bug in
# the lease; it is the truth about two processes that had no way to agree on a
# name. It cost five interruptions in one session on 2026-09-12.
#
# So `.mcp.json` sets HERON_CLIENT_ID for the server, the same value is exported
# for anything run from a command line, and tools/batch-prove.py inherits it by
# setdefault rather than pinning its own.
#
# BE HONEST ABOUT WHAT THAT GIVES UP. Two of the owner's own chats now share an
# id and will NOT refuse each other, which is the protection D-22 exists for.
# That is the trade he accepted: he works alone, and a lease that refuses him on
# his own machine costs more than it saves. It stops being right the day a
# second person shares this Revit.
CLIENT_ID = os.environ.get("HERON_CLIENT_ID") or uuid.uuid4().hex[:12]

# THIS CONVERSATION, AND ONLY IT - D-141. CLIENT_ID above names the PERSON
# (`.mcp.json` sets "heron-pc" for every chat, for the D-22 lease - "ajmal-pc"
# until D-224, 2026-12-03), so it
# cannot tell two of the owner's own chats apart, and the add-in keyed what
# belongs to ONE chat on it: the carried chain, the D-138 Keep grant - and
# nothing stopped two chats working on one model at once (audit, 2026-10-18).
#
# Made once per PROCESS. The MCP server is one process for one chat, so each
# chat gets its own. A command line gets its own too, one per run, and hands
# back the models it held when it ends (hand_back_models), so the next command
# is not refused by the last. HERON_CONVERSATION_ID makes several processes one
# conversation: tools/batch-prove.py sets it for its jobs, and a person sets it
# for a series of commands where one consumes what another left
# (`--expect-from`). NEVER SET IT in .mcp.json or .codex/config.toml - every
# chat would be one conversation again; tests/test_model_hold.py fails if
# either sets it.
#
# Random and meaningless, like CLIENT_ID: it names a conversation, never a
# person, a machine or a model.
CONVERSATION_ID = os.environ.get("HERON_CONVERSATION_ID") or uuid.uuid4().hex

# THE HOST'S OWN NAME FOR THIS CHAT, for the MCP server alone - issue #1033,
# D-188. A fresh uuid per process made the SAME chat a stranger to its own
# model after the Claude app restarted: the restarted server was a new
# process, so a new conversation, and every call was refused "in use by
# another chat" for three minutes - by itself, before the restart (seen
# 2026-11-19, Revit 2020). Claude Code puts the chat's session id in the
# server's environment, and a chat it RESUMES keeps that id (a forked one
# gets a new one), so the conversation made from it is the same before and
# after a restart, and the resumed chat takes back its own hold.
#
# HASHED, NEVER SENT AS IT IS: the conversation is still random and
# meaningless on the wire and in the add-in log, and the session id never
# leaves this machine. An explicit HERON_CONVERSATION_ID still wins - the
# rule above. A host that names no session (Codex, an older Claude Code)
# leaves the per-process uuid, exactly as before.
#
# ONLY THE SERVER ADOPTS IT (adopt_host_conversation, called by
# heron_mcp_server.py). A command line run from a chat's own shell inherits
# the same variable, and it is NOT adopted there: a command line is its own
# conversation and hands back what it held when it ends (hand_back_models),
# which must never free the chat's own holds.
HOST_SESSION_VARIABLE = "CLAUDE_CODE_SESSION_ID"


def host_conversation(environ=None):
    """
    The conversation the host's session id makes, or None: none named,
    or HERON_CONVERSATION_ID already says which conversation this is.
    The same session id always makes the same conversation; two make two.
    """
    env = os.environ if environ is None else environ
    if env.get("HERON_CONVERSATION_ID"):
        return None
    session = (env.get(HOST_SESSION_VARIABLE) or "").strip()
    if not session:
        return None
    return hashlib.sha256(("heron-conversation:" + session).encode("utf-8")).hexdigest()[:32]


def adopt_host_conversation(environ=None):
    """
    The MCP server's one call at start: use the host's chat as this
    process's conversation when the host names one. Returns True when it
    did. Called before any request is sent, so nothing was sent under the
    per-process uuid it replaces.
    """
    global CONVERSATION_ID
    found = host_conversation(environ)
    if found is None:
        return False
    CONVERSATION_ID = found
    return True

# THE REVITS THIS PROCESS SENT A MODEL REQUEST TO, by process id - so a
# command line can hand back what it held when it ends (hand_back_models).
# Filled by Bridge.request; read only when this file runs as a command.
_ASKED = {}

# THE REVITS THIS PROCESS HAS HANDED ITS LEASE BACK TO, by process id. The
# models are handed back last, at the very end (hand_back_models), and every
# request but ping, info, release and stop CLAIMS the lease (BridgeServer) -
# so without this the hand-back of the models took the lease again for a
# process that was about to end, and the next chat was refused "in use by
# another chat" for the full lease. Kept by Bridge.release and Bridge.request.
_LEASE_GIVEN_UP = set()

# Operations that touch no model, so they hold none and need no hand-back.
_HOLDS_NOTHING = frozenset(("ping", "info", "release", "release_models", "stop",
                            "stop_session"))

# The keys the request envelope owns. An operation argument that reuses one of
# them would overwrite it, and the failure that produces is remote and
# misleading rather than local and obvious. `conversation` is one of them for
# the reason `client` is: what the add-in holds for a chat - a model, the
# carried chain, the Keep grant - is held by it, so no argument may set it.
RESERVED_KEYS = frozenset(("op", "token", "client", "conversation"))

# How long to wait for an answer once the bridge has accepted the connection.
#
# This must stay comfortably ABOVE any limit the bridge applies to its own work.
# From Step 2 a request is queued onto Revit's thread and only runs when Revit is
# idle, so a genuinely-running job can be quiet for a long time. Set this too low
# and the client reports "no answer" for work Revit would have finished - the
# worst kind of wrong, because the user then retries something already running.
#
# DERIVED, not chosen. It used to be the constant 90.0, which was correct only
# while the add-in's own operationTimeoutSeconds stayed at its default of 60.
# That value is configurable; this one was not. Raise the add-in's to 120 for a
# slow model and the ordering inverted silently - the client gave up first, and
# "Revit started it and is still working" was replaced by "no answer", which is
# the message that tells the user nothing. Now the add-in's setting decides
# both, so they cannot disagree.
#
# With the defaults this is 60 + 30 = 90.0, exactly what it was before, so
# nothing proven in Steps 1-5 changes behaviour. Since row 458 it counts the
# add-in's busy wait too - 10 + 60 + 20, still 90.0 - because this clock
# starts when the request is SENT, and the add-in may hold a request queued
# for that long before Revit starts it.
RESPONSE_TIMEOUT_S = heron_config.response_timeout()

#: Heron's own version. Checked against Directory.Build.props by
#: tools/check-metadata.py, so the two can never quietly disagree - a version
#: that is typed in two places is a version that is wrong in one of them.
HERON_VERSION = "0.5.0"

#: Transport retries. Three attempts with a widening gap, so a bridge that is
#: mid-restart is given time to come back rather than hammered while it does.
RETRY_ATTEMPTS = 3
RETRY_BACKOFF_S = 0.15

#: THE LARGEST ANSWER HERON READS OFF THE PIPE, in bytes - named here and
#: nowhere else on this side (FRAGMENT-ISSUES 5b-1167). Until 2026-11-11
#: `_read_line` read 4096-byte chunks until a newline with no limit and held
#: all of it before parsing, so one answer could take whatever memory it
#: asked for. A backstop against a line that never ends, not a budget to tune -
#: the same reading as the bridge's own limit on a REQUEST. The largest answer
#: on record is a 6.2 MB read (row 5b-489); this is more than twice that.
#: NOT MEASURED: the largest reply a real read has sent. THE BRIDGE HAS THE
#: SAME LIMIT (BridgeServer.MaxReplyBytes) and answers `reply_too_large` in
#: place of a longer one, so this end stops only for an add-in older than that
#: limit - or for a line that is not an answer at all.
REPLY_LIMIT_BYTES = 16 * 1024 * 1024


class _OverLimit(object):
    """What `_read_line` hands back in place of a line that passed
    REPLY_LIMIT_BYTES: how many bytes had arrived when it stopped reading."""

    def __init__(self, arrived):
        self.arrived = arrived


class _NoAnswerInTime(object):
    """What `_read_line` hands back when the time limit passed with no answer
    (issue #2152) - not None, which is a connection that ended without one.
    The two part ways for a read: a dropped connection is asked again, and a
    Revit that is not answering is not made to be waited for three times."""


def _megabytes(count):
    """A byte count as a modeller reads one: "16.0 MB"."""
    return "%.1f MB" % (count / (1024.0 * 1024.0))


def too_large_reply(arrived, limit=None, wrote=False):
    """
    The answer `request` gives in place of one over REPLY_LIMIT_BYTES.

    SOMETHING ARRIVED, SO THE REQUEST REACHED REVIT - which is why this is an
    answer with a code of its own and never None: None means nothing came
    back, and heron_failure reads that on a read as safe to ask again. How
    big the whole answer was is not known here: reading stopped at the limit.

    TWO SENTENCES, BECAUSE WHAT COMES NEXT DIFFERS. `wrote` is `request`'s
    own `idempotent`, the other way up. After a READ the next step is a
    smaller question. After a CHANGE it is the model: the change may have
    been kept, so the reply leads with that and never invites asking again -
    "ask for less" said of a move is an invitation to move twice.

    NO "PIPE" IN THE WORDS A MODELLER READS. To somebody drawing chilled
    water a pipe is in the model.
    """
    limit = REPLY_LIMIT_BYTES if limit is None else limit
    size = ("Revit's answer was larger than Heron takes in one reply - more than %s "
            "had arrived and the limit is %s - so Heron stopped reading and is showing "
            "none of it." % (_megabytes(arrived), _megabytes(limit)))
    if wrote:
        then = ("LOOK AT THE MODEL FIRST: the change reached Revit and was being "
                "answered, so it may have been kept, and Heron cannot say. Do not send "
                "it again. Where the add-in wrote a run record it holds the whole "
                "answer, and heron_run_record lists the newest.")
    else:
        then = ("The request reached Revit and was being answered. Sent again as it "
                "is, the answer would be as large: ask for less - fewer elements, one "
                "level, one view.")
    return {"ok": False, "error": "reply_too_large", "message": "%s %s" % (size, then)}


def unreadable_reply(size):
    """
    The answer `request` gives in place of one that arrived and would not
    parse (FRAGMENT-ISSUES 5b-1167).

    Until 2026-11-11 this came back None, the same as no reply at all, and
    heron_failure called None on a read "never ran" and "asking again costs
    nothing". Something came back, so the request reached Revit and may have
    run: a read that used up the chain, or one the add-in counted changing the
    model, is not free to ask again. So it has a code of its own, and
    heron_failure reads it as an unknown outcome.

    IT SAYS ONLY WHAT IS KNOWN. That the request RAN is an inference from a
    line nobody could read, so the sentence does not make it.
    """
    return {"ok": False, "error": "reply_unreadable",
            "message": ("Something came back from Revit - %d byte%s - and Heron could "
                        "not read it as an answer, so it cannot tell you what Revit "
                        "did. The request was sent; whether it ran is not known from "
                        "here, and sending it again could run it a second time."
                        % (size, "" if size == 1 else "s"))}


def _seconds(limit):
    """A time limit as a modeller reads one: "90 seconds"."""
    whole = max(1, int(round(limit)))
    return "%d second%s" % (whole, "" if whole == 1 else "s")


#: What an operation that may be asked again does, for the few that do more
#: than read. Said when its answer did not come. ONLY WORDS: what is sent again
#: is still `request`'s `idempotent`, and nothing here is read for that.
_ASKING_AGAIN = dict.fromkeys(("isolate_temporary", "hide_temporary", "reset_temporary"),
    "It only changes what a view shows for now and nothing in the model's data, so look at that "
    "view, and it may be asked again")
_ASKING_AGAIN.update({
    "select_by_category": "It only changes what is selected in Revit, so it may be asked again",
    "release_models": "It only frees models this chat was holding, and frees nothing twice, so "
                      "it may be asked again",
    "release": "It only ends this chat's hold on that Revit, so it may be asked again",
    "stop_session": "It only stops Heron in that Revit and closes no model, so it may be asked "
                    "again",
    "run_fragment_show": "It may have changed what Revit has on screen or selected, or which "
                         "model is in front, and it opens no transaction in the model: look at "
                         "Revit first, and then it may be asked again",
})


def _asking_again(op):
    """Why `op` may be asked again, in the modeller's words, with no full stop."""
    return _ASKING_AGAIN.get(op, "It only reads, so it may be asked again")


def no_answer_in_time(limit, wrote, op=""):
    """
    The answer `request` gives when its own time limit ended the wait (issue
    #2152): the same codes a lost answer has - `unknown_outcome` for a change,
    `answer_lost` for a read - because the same thing is known, that the
    request was sent and nobody can say from here whether it ran.

    THE SENTENCE IS ITS OWN, because what the modeller does next differs: the
    answer was not lost on the way, Revit has not given one, and the reason is
    on the screen in front of them. Never sent again for either: a change could
    be done twice, and a read would only wait the whole limit again.
    """
    said = ("Revit has not answered in %s, so Heron stopped waiting. Look at Revit: it may "
            "still be working, or a box there may be waiting for an answer. " % _seconds(limit))
    if wrote:
        return {"ok": False, "error": "unknown_outcome",
                "message": said + ("Heron cannot tell whether the change ran. Check the model "
                                   "before trying again - repeating it could do the work "
                                   "twice.")}
    return {"ok": False, "error": "answer_lost",
            "message": said + ("Whether the request ran is not known from here. %s once Revit "
                               "is free." % _asking_again(op))}


def lost_reply(sent, op=""):
    """
    The answer `request` gives for a READ that was sent and whose answer never
    came - after it has been sent `sent` times (FRAGMENT-ISSUES 5b-1167 (b)).

    Until 2026-11-21 this came back None, the same as a Revit never reached,
    so nothing after the client could tell "nothing left this machine" from
    "it left, and may have run". It has a code of its own now; None means
    only that no attempt was ever sent. heron_failure reads it as an unknown
    outcome that a read may still ask again (row 5b-1560): asking again is
    about whether that is safe, not about whether it ran.

    IT SAYS ONLY WHAT IS KNOWN, and no "pipe" - to an MEP modeller that is in
    the model. What a change gets in the same place is `unknown_outcome`,
    unchanged.
    """
    return {"ok": False, "error": "answer_lost",
            "message": ("The request reached Revit - it was sent %d time%s - and no "
                        "answer came back, so whether it ran is not known from here. "
                        "%s; if Revit is busy, wait for it first."
                        % (sent, "" if sent == 1 else "s", _asking_again(op)))}


def on_undo_list(reply, sent_out=False):
    """
    True when a kept reply SHOWS that this job put something on Revit's undo
    list - and False when it shows none, or does not say.

    "PRESS CTRL+Z" IS AN INSTRUCTION, and said after a job that made no entry it
    takes back whatever the modeller did before it. So it is given on what the
    add-in reports and on nothing else: its undo guard saying the job is on top
    (`undoState`), or Revit's own change report counting something in it. A job
    that ran outside the model it was aimed at (D-192) made no entry there.

    `sent_out` is a Publish job. Only the guard is believed for one: a sync
    empties the undo list after the changes it counted.
    """
    if not isinstance(reply, dict) or reply.get("ranOutsideTheModel") is True:
        return False
    if reply.get("verdictKind") not in (None, "kept") or reply.get("undoState") == "nothing":
        return False
    if reply.get("undoState") == "onTop":
        return True
    changes = reply.get("changes")
    if sent_out or not isinstance(changes, dict):
        return False
    # AS heron_server_core.kept_nothing READS IT: a report Heron could not read
    # all of has no total to go by, and an event in it is a committed change.
    try:
        return float(changes.get("total" if changes.get("witnessed") is True else "events") or 0) > 0
    except (TypeError, ValueError):
        return False


#: The answers `request` writes ITSELF, in place of one it could not use or
#: never got. None of them is something Revit said.
CLIENT_CODES = ("reply_unreadable", "reply_too_large", "answer_lost")


def could_read(reply):
    """
    True when `reply` is an answer Heron could read - anything `request`
    parsed, a refusal included. False for None, and for the answers this
    client writes itself in place of one that arrived unusable or never
    arrived (CLIENT_CODES).

    FOR `discover`, WHICH ASKS "DID IT ANSWER?" OF A PING. An unreadable
    reply used to be None there, so a pipe answering something that is not
    Heron's was not listed as a live session. Now that such a reply has a
    code of its own (5b-1167), "is not None" would have started listing it;
    this keeps that question's answer exactly what it was.
    """
    if reply is None:
        return False
    return not (isinstance(reply, dict) and reply.get("error") in CLIENT_CODES)


#: HOW OFTEN A CALLER WAITING ON REVIT IS TOLD THE WAIT GOES ON. A reply can
#: be minutes away for a reason nobody can see from here - a slow fragment, a
#: family build, a modeller answering a prompt in Revit - and a host told
#: nothing in that time cannot tell a wait from a hang. Only a caller that
#: passes `on_wait` is told; nothing goes down the pipe, so the protocol is
#: unchanged and Revit is asked nothing more.
WAIT_NOTE_S = 10.0


def newest_log():
    """The add-in writes one log file per day so retention can mean something.
    Return the most recent, or None if it has never run."""
    try:
        files = [os.path.join(LOG_DIR, f) for f in os.listdir(LOG_DIR)
                 if f.startswith("addin") and f.endswith(".log")]
    except OSError:
        return None
    return max(files, key=os.path.getmtime) if files else None


def server_pid(handle):
    """
    The process id serving this pipe handle, or None when it cannot be asked -
    off Windows, or when Windows would not say (D-162). Never raises.
    """
    if os.name != "nt":
        return None
    try:
        import ctypes
        import msvcrt
        from ctypes import wintypes
        raw = msvcrt.get_osfhandle(handle.fileno())
        pid = wintypes.ULONG(0)
        ok = ctypes.windll.kernel32.GetNamedPipeServerProcessId(wintypes.HANDLE(raw),
                                                               ctypes.byref(pid))
        return int(pid.value) if ok and pid.value else None
    except Exception:                                    # noqa: BLE001 - "could not ask"
        return None


#: HOW LONG A CANCELLED READ OR WRITE IS GIVEN TO LET GO before Heron stops
#: caring. Windows ends one at once; this only bounds the wait if it does not.
CANCEL_WAIT_S = 2.0


def _let_go(handle, worker):
    """
    End the read or write `worker` is stuck in on this pipe (issue #2152).

    CLOSING THE HANDLE DOES NOT DO IT, and closing it was the whole plan: on
    Windows, closing a file another thread is reading WAITS for that read. So
    the time limit passed, `request` closed the handle, and the close sat until
    Revit itself went away - 22 minutes for a limit of eight. CancelIoEx ends
    the read, and then the close is free.

    Asked again until the thread is out, because a cancel that lands between
    two reads ends nothing. Never raises: off Windows, or where Windows says
    no, the thread is left behind - it is a daemon and holds nothing open.
    """
    if os.name != "nt":
        return
    try:
        import ctypes
        import msvcrt
        from ctypes import wintypes
        raw = wintypes.HANDLE(msvcrt.get_osfhandle(handle.fileno()))
        cancel = ctypes.windll.kernel32.CancelIoEx
        until = time.time() + CANCEL_WAIT_S
        while worker.is_alive() and time.time() < until:
            cancel(raw, None)
            worker.join(0.05)
    except Exception:                                    # noqa: BLE001 - see docstring
        return


def server_mismatch(expected_pid, served_by):
    """
    Why a pipe must not be used, or None - D-162.

    THE PIPE MUST BE SERVED BY THE REVIT THE DISCOVERY FILE NAMED. Its name is
    known to every process of this user, so another one could create it first
    and be handed the requests - and the token - meant for Revit. A pid that
    could not be read on either side is NOT a mismatch: this only refuses on
    evidence, never on a question Windows did not answer.
    """
    if expected_pid is None or served_by is None:
        return None
    try:
        if int(expected_pid) == int(served_by):
            return None
    except (TypeError, ValueError):
        return None
    return ("The pipe Heron opened for Revit (process %s) is served by process %s, which is not "
            "that Revit - so NOTHING was sent, and the session's token was not given to it. "
            "Close what else may be using Heron's pipe, or restart Revit, and ask again."
            % (expected_pid, served_by))


def built_on_of(bridge):
    """A session's `built_on` - or {} from one that cannot say which build it is.

    Asked, not assumed: a run record is written from whatever session object
    ran it, and one with no `built_on` (a stand-in, an older wrapper) has no
    build to give. {} reads as NOT RECORDED downstream, never as a build.
    """
    method = getattr(bridge, "built_on", None)
    return dict(method() or {}) if callable(method) else {}


class Bridge(object):
    """One connected Revit session."""

    def __init__(self, record, path):
        self.pid = record.get("pid")
        self.pipe_name = record.get("pipeName")
        self.revit_version = record.get("revitVersion")
        self.addin_version = record.get("addinVersion")
        # WHICH BUILD, beside which release - Revit's exact build string and
        # a hash of the add-in's own file. An older add-in writes neither, so
        # both are None there and a run record says NOT RECORDED, never a guess.
        self.revit_build = record.get("revitBuild")
        self.addin_hash = record.get("addinHash")
        self.protocol_version = record.get("protocolVersion")
        self.started_at = record.get("startedAt")
        # Minted when a session connects and gone when it disconnects, so a
        # token read before a reconnect is refused rather than quietly served.
        # Always re-read the discovery file; never remember one.
        self.token = record.get("token")
        self.path = path
        self._handle = None      # kept open across requests, see request()

    @property
    def pipe_path(self):
        return r"\\.\pipe" + "\\" + self.pipe_name

    def built_on(self):
        """Which Heron and which Revit this session is - a run record's `built_on`.

        Only the fields this add-in said, as written in its address-book
        entry; a field it did not say is left out, never filled in. The
        brain's `heron_fragment.built_on_of` reads the same four names - this
        client is stdlib only and cannot import it, so tests/test_proof_build.py
        holds the two together.
        """
        found = {}
        for field, value in (("revit_release", self.revit_version),
                             ("revit_build", self.revit_build),
                             ("addin_version", self.addin_version),
                             ("addin_hash", self.addin_hash)):
            if value is not None and str(value).strip():
                found[field] = str(value).strip()
        return found

    def release(self):
        """
        Hand the session back, so the next chat does not wait five minutes.

        THE LEASE RENEWS ON EVERY REQUEST, so finishing a batch still leaves
        this chat holding the Revit for the full lease. Saying so explicitly is
        the difference between "I have stopped" and "I have gone quiet", and
        only the first is something another chat can act on.

        Best effort by design. A hand-back that fails costs a wait, never
        correctness - the lease expires on its own either way - so this must
        never turn a finished, successful batch into an error.
        """
        try:
            reply = self.request("release", timeout=2.0, response_timeout=10.0)
        except Exception:                              # noqa: BLE001 - see above
            return False
        given = bool(reply and reply.get("released"))
        if given and self.pid is not None:
            _LEASE_GIVEN_UP.add(self.pid)
        return given

    def close(self):
        """Drop the connection. Safe to call more than once."""
        handle, self._handle = getattr(self, "_handle", None), None
        if handle is not None:
            try:
                handle.close()
            except OSError:
                pass

    def _abandon(self, handle):
        """
        Drop a connection whose time limit has passed, without waiting for it.

        The close runs on a thread of its own: with the read ended (`_let_go`)
        it is over at once, and if Windows could not end the read the close
        waits for Revit there, where nobody is waiting for the close.
        """
        self._handle = None

        def closing():
            try:
                handle.close()
            except (OSError, ValueError):
                pass

        closer = threading.Thread(target=closing)
        closer.daemon = True
        closer.start()
        closer.join(0.5)

    def _write(self, handle, payload, timeout):
        """
        Send one request line. True when it went, False when the time limit
        passed with Revit not taking it - it is then ended, and the caller
        abandons the handle. A write that FAILED raises, as it always did.

        ON A THREAD WITH A LIMIT, LIKE THE READ (issue #2152). A pipe holds a
        few thousand bytes and a request carries the tool's whole code, so a
        write to a Revit that has stopped entirely waits for it - with no limit
        at all until 2026-12-26.
        """
        failed = []

        def writer():
            try:
                handle.write(payload)
            except Exception as why:                   # noqa: BLE001 - raised below
                failed.append(why)

        worker = threading.Thread(target=writer)
        worker.daemon = True
        worker.start()
        worker.join(timeout)
        if worker.is_alive():
            _let_go(handle, worker)
            return False
        if failed:
            raise failed[0]
        return True

    def _connect(self, timeout):
        """Open the pipe, retrying while the bridge finishes standing up."""
        deadline = time.time() + timeout
        self._wrong_server = None     # this connect's own finding, never an older one
        while True:
            try:
                opened = open(self.pipe_path, "r+b", buffering=0)
                # D-162: BEFORE ANYTHING IS WRITTEN - the token included - the
                # pipe must be served by the Revit this session names.
                wrong = server_mismatch(self.pid, server_pid(opened))
                if wrong:
                    opened.close()
                    self._wrong_server = wrong
                    return None
                return opened
            except OSError:
                if time.time() >= deadline:
                    return None
                time.sleep(0.05)

    def _read_line(self, handle, timeout, on_wait=None):
        """
        One newline-terminated response, or None if the connection ended
        without one, or `_NoAnswerInTime` when `timeout` passed first - or an
        `_OverLimit` when more than REPLY_LIMIT_BYTES arrived with no newline
        (5b-1167). Reading stops there, so the rest of that line is still in
        the pipe: the caller must close the handle, never reuse it.

        The read runs on a helper thread because a pipe handle cannot be given a
        deadline of its own here. On timeout the read is ended here, by
        `_let_go`, and the caller abandons the handle. The thread is a daemon,
        so it can never hold the process open either way.

        `on_wait`, when given, is called every WAIT_NOTE_S with the seconds
        waited so far, from THIS thread - the one that sent the request - and
        never after the answer or the deadline. It is told, never asked: what
        it returns is ignored, and a fault in it silences it for the rest of
        this read without costing the read its answer.
        """
        result = {}

        def reader():
            buffer = b""
            try:
                while not buffer.endswith(b"\n"):
                    # In chunks, not byte at a time: a Step 4 answer listing
                    # several hundred elements is one read instead of thousands.
                    chunk = handle.read(4096)
                    if not chunk:
                        break
                    buffer += chunk
                    if len(buffer) > REPLY_LIMIT_BYTES:
                        result["over"] = len(buffer)
                        buffer = b""
                        break
            except (OSError, ValueError):
                buffer = b""
            result["line"] = buffer

        worker = threading.Thread(target=reader)
        worker.daemon = True
        worker.start()
        if on_wait is None:
            worker.join(timeout)
        else:
            started = time.time()
            deadline = started + timeout
            while worker.is_alive():
                left = deadline - time.time()
                if left <= 0:
                    break
                worker.join(min(WAIT_NOTE_S, left))
                if worker.is_alive() and time.time() < deadline and on_wait is not None:
                    try:
                        on_wait(time.time() - started)
                    except Exception:                  # noqa: BLE001 - see docstring
                        on_wait = None
        if worker.is_alive():
            _let_go(handle, worker)
            # AN ANSWER THAT ARRIVED WHILE THE WAIT WAS BEING ENDED IS AN
            # ANSWER, and only a whole one is: half a line is what the cancel cut.
            line = None if worker.is_alive() else result.get("line")
            if not (line and line.endswith(b"\n")):
                return _NoAnswerInTime()
        if result.get("over"):
            return _OverLimit(result["over"])
        return result.get("line") or None

    def request(self, op, timeout=CONNECT_TIMEOUT_S, response_timeout=RESPONSE_TIMEOUT_S,
                op_args=None, idempotent=True, on_wait=None):
        """
        Send one request, return the parsed response. None ONLY when no attempt
        was ever sent - Revit was never reached. An answer that arrived and
        could not be used is NOT None (5b-1167): it is `unreadable_reply` or
        `too_large_reply`, each with a code of its own. Nor is a read that was
        sent and whose answer never came (5b-1167 (b)): that is `lost_reply`,
        `answer_lost`, and a change in the same place is `unknown_outcome`.

        The connection is kept and reused. The bridge hands the session to
        whichever connection is newest, so a client that reconnects for every
        request spends its time preempting itself.

        Every request carries this session's token. The bridge checks it before
        it will even say whether an operation exists.

        RETRIES ONLY WHAT IS SAFE TO RETRY. A transport fault - the pipe was not
        open, or the write failed - means the request never left this machine,
        so it can always be sent again. An answer that is lost AFTER the request
        was sent is a different thing entirely: whether Revit ran it is unknown.

        Everything up to Step 5 only reads, so asking twice changes nothing in
        the model and `idempotent` defaults to True - though a read that ran
        may still have used up what the chain carried (row 5b-273), which is
        why a read whose every answer was lost says it was sent rather than
        coming back None. A read that hit its TIME LIMIT is not sent again at
        all (issue #2152): the limit is the caller's whole wait, and three of
        them in a row was three times what it asked for. Step 6 writes MUST pass False - repeating
        a move because the answer went missing would move the same ducts twice,
        and "it looked like it failed" is exactly how that happens.

        `on_wait` is _read_line's: called while the answer is awaited, so a
        caller can say the wait goes on. It changes nothing that is sent.
        """
        body = {"op": op, "token": self.token, "client": CLIENT_ID,
                "conversation": CONVERSATION_ID}
        if op_args:
            # Arguments sit alongside op and token, never nested one level down:
            # the bridge reads top-level keys only, deliberately.
            #
            # THAT FLATNESS IS WHY THESE KEYS ARE RESERVED. `op_args` used to be
            # merged straight over the envelope, so an argument called "token"
            # silently replaced the session token and the bridge refused the whole
            # request as unauthenticated - which is exactly what happened to
            # move_elements, and it cost a live-Revit session to find because
            # both sides compiled and both read a string called "token".
            # Refusing here turns that class of mistake into an immediate, local
            # error naming the key, instead of a puzzling refusal from Revit.
            clash = RESERVED_KEYS.intersection(op_args)
            if clash:
                raise ValueError(
                    "op_args may not contain %s - %s reserved for the request "
                    "envelope. Name the argument something else."
                    % (", ".join(sorted(clash)),
                       "that key is" if len(clash) == 1 else "those keys are"))
            body.update(op_args)
        payload = (json.dumps(body) + "\n").encode("utf-8")
        if op not in _HOLDS_NOTHING and self.pid is not None:
            _ASKED[self.pid] = self
            _LEASE_GIVEN_UP.discard(self.pid)     # this request takes it again

        # HOW MANY ATTEMPTS LEFT THIS MACHINE AND LOST THEIR ANSWER (5b-1167
        # (b)). One is enough to make "never reached" untrue, whatever the
        # later attempts did.
        sent_and_lost = 0
        # A READ SENT AGAIN GETS WHAT IS LEFT OF ITS LIMIT, never a new one:
        # three connections dropped late were three whole limits. Set when the
        # first answer is lost; until then nothing has been waited for.
        ends = None

        for attempt in range(1, RETRY_ATTEMPTS + 1):
            if attempt > 1:
                # Backoff, so a bridge that is mid-restart is given time to come
                # back rather than hammered while it does.
                pause = RETRY_BACKOFF_S * (2 ** (attempt - 2))
                if ends is not None and ends - time.time() <= pause:
                    break
                time.sleep(pause)

            handle = getattr(self, "_handle", None)
            if handle is None:
                handle = self._connect(timeout if ends is None else
                                       min(timeout, max(0.0, ends - time.time())))
                if handle is None and getattr(self, "_wrong_server", None):
                    # D-162: opened, refused, nothing sent - not worth a retry.
                    return {"ok": False, "error": "wrong_server", "message": self._wrong_server}
                if handle is None:
                    continue          # never opened; nothing was sent
                self._handle = handle

            # ONE LIMIT FOR THE WHOLE WAIT: what sending used is not there to
            # be waited again for the answer.
            started = time.time()
            limit = (response_timeout if ends is None
                     else max(0.0, ends - started))
            try:
                went = self._write(handle, payload, limit)
            except (OSError, ValueError):
                # The write failed, so the request never left this machine.
                # Always safe to try again, whatever the operation was.
                self.close()
                continue

            line = _NoAnswerInTime()
            if went:
                line = self._read_line(
                    handle, max(0.0, limit - (time.time() - started)), on_wait)

            if isinstance(line, _NoAnswerInTime):
                self._abandon(handle)
                return no_answer_in_time(response_timeout, wrote=not idempotent, op=op)

            if line is None:
                self.close()

                # THE REQUEST WAS SENT AND THE ANSWER WAS LOST. Whether Revit
                # ran it is unknown, and no amount of looking from here can
                # settle that.
                #
                # A read is sent again: a second run changes nothing in the
                # model. For a write it could do the work twice - move the
                # same ducts 200 mm up, twice - and "it looked like it failed"
                # is exactly how that happens. So retrying past this point is
                # the CALLER's decision, and the default for anything that
                # changes a model must be False.
                if not idempotent:
                    return {"ok": False, "error": "unknown_outcome",
                            "message": ("The request reached Revit but the answer was lost, so "
                                        "Heron cannot tell whether it ran. Check the model "
                                        "before trying again - repeating it could do the work "
                                        "twice.")}
                sent_and_lost += 1
                if ends is None:
                    ends = started + response_timeout
                continue

            if isinstance(line, _OverLimit):
                # MORE THAN THE LIMIT ARRIVED (5b-1167). The rest of that line
                # is still in the pipe, so this connection is finished: the
                # next request opens a new one. Not retried - it reached
                # Revit, and the same request brings the same answer. A
                # request that is not idempotent is a change, and is told so.
                self.close()
                return too_large_reply(line.arrived, wrote=not idempotent)

            try:
                return json.loads(line.decode("utf-8").strip())
            except ValueError:
                # A reply arrived and was unreadable. That is not a transport
                # fault, and repeating the request will not produce a different
                # answer. IT IS NOT None EITHER (5b-1167): None is "nothing
                # came back", and this did - so the request reached Revit.
                return unreadable_reply(len(line))

        # A READ THAT LEFT AND NEVER GOT ITS ANSWER IS NOT "NEVER REACHED"
        # (5b-1167 (b)) - that is what None says, and only what it says now.
        if sent_and_lost:
            return lost_reply(sent_and_lost, op)
        return None


#: HOW LONG TO WAIT FOR `tasklist` BEFORE ANSWERING "CANNOT TELL".
#: Every pipe operation in this file is bounded on purpose - _connect has a
#: deadline, _read_line runs the read on a daemon thread and joins with one,
#: and both response timeouts come from heron_config. The one subprocess call
#: was not, so the function whose docstring says it answers alive, dead or
#: cannot tell had a fourth outcome: never. bridge_process_is_running() asks
#: once per image in BRIDGE_IMAGES, so that was three unbounded calls per
#: process id, on the path a modeller is waiting on. Row 5b-72.
#:
#: Five seconds, not one: tasklist on a loaded machine is slow rather than
#: instant, and a deadline that fires on a healthy box would call a live
#: Revit unknown and prune nothing. Not a config key - eight settings are
#: declared in HeronConfig.Defaults and read back by a second reader, and
#: row 5b-29 is what a ninth costs when the two drift.
TASKLIST_TIMEOUT_S = 5.0


def process_is_running(pid, image="Revit.exe"):
    """
    Is that process alive, AND is it still the program we think it is?

    Both halves matter. Windows reuses process ids: when Revit crashes and
    the id is handed to something else, asking only "does this number exist"
    answers yes forever. The entry is then filed as "still starting", never
    pruned, and the session picker offers a Revit that is not there - one
    keystroke from the wrong model.

    Uses tasklist rather than a library so the client stays dependency-free.

    Returns None when it cannot tell - and "cannot tell" must never be
    treated as "dead".
    """
    if not pid:
        return None
    try:
        out = subprocess.check_output(
            ["tasklist", "/FI", "PID eq %s" % pid, "/FI", "IMAGENAME eq %s" % image, "/NH"],
            stderr=subprocess.STDOUT, universal_newlines=True,
            timeout=TASKLIST_TIMEOUT_S,
            creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0))
    except Exception:
        # TimeoutExpired lands here too, which is the point: a deadline turns
        # "never answered" into "cannot tell", the one answer this function
        # promises. Row 5b-72.
        return None

    # A filter that matches nothing prints an INFO line, not a row. Look for
    # the image name at the start of a row rather than for the id anywhere in
    # the text, which would also match a memory figure or a session number.
    for line in out.splitlines():
        line = line.strip()
        if line.lower().startswith(image.lower()):
            return True
    return False


#: Programs a Heron bridge can legitimately be running inside. The
#: Revit-free host in tests/ is not Revit.exe, so matching only Revit would
#: call every test bridge dead.
BRIDGE_IMAGES = ("Revit.exe", "Heron.Bridge.TestHost.exe", "dotnet.exe")


def bridge_process_is_running(pid):
    """
    Is a bridge still alive at that process id?

    True only if the id belongs to a program a bridge actually runs in.
    None if it could not be determined - which is never treated as dead.
    """
    unknown = False
    for image in BRIDGE_IMAGES:
        answer = process_is_running(pid, image)
        if answer is True:
            return True
        if answer is None:
            unknown = True
    return None if unknown else False


def lease_state(bridge):
    """
    Who holds this Revit: (in_use, mine, seconds_remaining).

    Asks `info`, which is lease-EXEMPT on purpose - looking must never be the
    act of claiming. Before the lease existed there was nothing truthful to
    return here at all, and the only way to know another chat was using a
    Revit was for a person to remember and say so.

    An older add-in (protocol 1) does not report it. That returns
    (None, None, 0) - unknown, which is not the same as free and must not be
    displayed as it.
    """
    reply = bridge.request("info")
    if reply is None or not reply.get("ok") or "inUse" not in reply:
        return None, None, 0
    return bool(reply.get("inUse")), bool(reply.get("mine")), int(reply.get("leaseSecondsRemaining", 0))


def model_hold_state(bridge):
    """
    Who holds the model in front of this Revit: (held, mine, seconds_remaining),
    from `info` - lease-exempt, and it looks at the hold without claiming or
    renewing it (row 5b-1645, D-141). (None, None, 0) when the add-in does not
    say - one from before 2026-11-20, or no model in front - which is unknown,
    never free.
    """
    reply = bridge.request("info")
    if not isinstance(reply, dict) or not reply.get("ok") or "activeModelHeld" not in reply:
        return None, None, 0
    held = reply.get("activeModelHeld") is True
    try:
        seconds = int(reply.get("activeModelHoldSecondsRemaining") or 0)
    except (TypeError, ValueError):
        seconds = 0
    return held, held and reply.get("activeModelMine") is True, seconds


def availability(bridge):
    """
    The (free) / (in use) column, as one short phrase.

    docs/25 called this "the missing data that makes the list honest".

    THE LEASE IS PER PERSON AND THE HOLD PER CHAT (D-141), so "(free)" was said
    of a Revit whose model in front another of the owner's chats held - the
    lease was free - and the next request was refused (row 5b-1645). So a
    Revit the lease calls free, or this chat's, is asked who holds the model
    in front, and another chat's hold is said. An add-in that does not say
    leaves the column as the lease alone gave it.
    """
    in_use, mine, seconds = lease_state(bridge)
    if in_use is None:
        return "(availability unknown)"
    if not in_use or mine:
        held, held_mine, left = model_hold_state(bridge)
        if held and not held_mine:
            return ("(the model in front is in use by another chat, ~%d min left)"
                    % max(1, int((left + 59) // 60)))
        if held and held_mine:
            return "(in use by this chat)"
    if not in_use:
        return "(free)"
    if mine:
        return "(in use by this chat)"
    if lease_waits_for_modeller(bridge):
        return "(in use by another chat, waiting for an answer in Revit)"
    minutes = max(1, int((seconds + 59) // 60))
    return "(in use by another chat, ~%d min left)" % minutes


def lease_waits_for_modeller(bridge):
    """
    Whether the lease is held for a job waiting on the modeller - the Keep or
    Discard box, the delete box, a pick - from `info`, lease-exempt. While one
    waits the lease cannot lapse, and `leaseSecondsRemaining` says only the
    least it can then last, so another chat was told "~5 min left" for as long
    as the box stayed open (row 5b-1838). False when the add-in does not say -
    one from before 2026-11-21 - which leaves the time as it was.
    """
    reply = bridge.request("info")
    return isinstance(reply, dict) and reply.get("ok") is True \
        and reply.get("leaseWaitingForModeller") is True


def open_model_named(bridge):
    """
    The title of the model in front in this Revit, from `info` - lease-exempt,
    so asking never claims the Revit - or None when the add-in does not say
    (an add-in from before 2026-11-07, or no model in front). FRAGMENT-ISSUES
    5b-1470 (c), issue #799: a free session was listed with no model named.
    """
    reply = bridge.request("info")
    if reply is None or not reply.get("ok"):
        return None
    title = reply.get("activeModel")
    return title if isinstance(title, str) and title.strip() else None


# What ask_to_keep_state answers for a Revit whose add-in answered `info` well
# and named no Ask to Keep switch at all - an add-in from before 2026-11-12.
# A word and not None, because None is "no usable answer", and the two are
# different facts a modeller is told differently. heron_health holds the same
# word; tests/test_ask_to_keep_health.py holds the two to one spelling.
ASK_TO_KEEP_NOT_SENT = "not sent"
# Never a value a reply can carry, so "the field is missing" cannot be
# confused with anything the field holds.
_FIELD_MISSING = object()


def ask_to_keep_state(bridge):
    """
    Whether this Revit asks Keep or Discard before it keeps a change made
    through revit_change - the owner's Ask to Keep switch (D-126, D-138), as
    that Revit's add-in read it from its own settings at the moment of this
    call. One of FOUR answers:

        True                    the switch is on
        False                   the switch is off
        ASK_TO_KEEP_NOT_SENT    `info` answered well and carries no such
                                field - an add-in from before 2026-11-12
        None                    no usable answer: nothing came back, it was
                                refused, it is not an object, or the field is
                                there and is not a JSON true or false

    From `info`, lease-exempt, so asking never claims the Revit.

    NEITHER OF THE LAST TWO IS OFF. Off is the switch's default, and a
    default is exactly what must not be handed back for an answer nobody
    gave.

    AND THEY ARE NOT EACH OTHER. Until the review of 2026-11-12 both were
    None, and revit_health told a modeller "an older Heron add-in does not
    report it" of a Revit that had simply not answered. Only a good reply
    with the field missing says anything about the add-in's age.

    READ OFF A REPLY, NEVER PUT IN A REQUEST. Nothing a chat sends may turn
    the question off (Golden Rule 19, D-126 item 5), and the add-in reads no
    such field. tests/test_ask_to_keep_health.py holds that the read below
    is the only place the client or the server names it.

    AND NEVER THIS SIDE'S OWN COPY OF heron.config. asks_before_keeping in
    heron_config reads that, and on a PC whose Claude app keeps a private
    copy of the settings folder it is not the file Revit decides by (Q-70).
    """
    reply = bridge.request("info")
    if not isinstance(reply, dict) or not reply.get("ok"):
        return None
    said = reply.get("askToKeep", _FIELD_MISSING)
    if said is _FIELD_MISSING:
        return ASK_TO_KEEP_NOT_SENT
    return said if isinstance(said, bool) else None


def ask_to_delete_state(bridge):
    """
    The owner's Ask to Delete switch (D-197) as this Revit holds it now: True
    (Revit shows its Delete box, and a DRAFT's Keep or Discard), False (it
    shows neither - the chat's yes in words is the only one), ASK_TO_KEEP_NOT_SENT
    for an add-in older than the switch (which always asks), or None for no
    usable answer. From `info`, lease-exempt. Read off a reply, NEVER put in a
    request: no request sets it, and the add-in reads no such field.
    """
    reply = bridge.request("info")
    if not isinstance(reply, dict) or not reply.get("ok"):
        return None
    said = reply.get("askToDelete", _FIELD_MISSING)
    if said is _FIELD_MISSING:
        return ASK_TO_KEEP_NOT_SENT
    return said if isinstance(said, bool) else None


# The three switches, as `info` names them since D-166, and what
# switches_state answers for an add-in from before that, which names none.
SWITCH_FIELDS = ("changes", "admin", "publish")
SWITCHES_NOT_SENT = "not sent"


def switches_state(bridge):
    """
    Changes, Admin and Publish as this Revit holds them now - D-166. One of
    three answers, the same shape as ask_to_keep_state:

        {"changes": bool, "admin": bool, "publish": bool}
        SWITCHES_NOT_SENT    `info` answered well and names none of them -
                             an add-in from before 2026-11-16, which still
                             reads them from heron.config
        None                 no usable answer, or a field that is not a JSON
                             true or false

    Since D-166 the three are held in the add-in's memory, set only in Heron's
    Settings window, so the add-in's word is the ONLY place to learn them -
    this side's copy of heron.config no longer holds them at all. From `info`,
    lease-exempt, so asking never claims the Revit. Read off a reply, never put
    in a request: no request sets a switch, and the add-in reads no such field.
    """
    reply = bridge.request("info")
    if not isinstance(reply, dict) or not reply.get("ok"):
        return None
    said = [reply.get(field, _FIELD_MISSING) for field in SWITCH_FIELDS]
    if all(one is _FIELD_MISSING for one in said):
        return SWITCHES_NOT_SENT
    if not all(isinstance(one, bool) for one in said):
        return None
    state = dict(zip(SWITCH_FIELDS, said))
    # WHICH THE ADMINISTRATOR'S CEILING HOLDS OFF (D-166 layer 3), when the
    # add-in says - a JSON true only; anything else is not a lock it claimed.
    state["locked"] = [field for field in SWITCH_FIELDS
                       if reply.get(field + "Locked") is True]
    return state


# What settings_state answers for a Revit whose add-in answered `info` well and
# named no settings file - an add-in from before 2026-11-16. heron_health holds
# the same word, for the reason ASK_TO_KEEP_NOT_SENT's comment gives.
SETTINGS_NOT_SENT = "not sent"


def settings_state(bridge):
    """
    The settings file this Revit reads Heron's settings from, as its add-in
    named it at the moment of this call (Q-70, decided 2026-11-15) - Ask to
    Keep, the Companion and the waiting times. One of THREE answers:

        {"file": path, "found": bool}
                                what the add-in said; `found` is whether the
                                file was there - not there, every setting in
                                it is at its default
        SETTINGS_NOT_SENT       `info` answered well and names no file - an
                                add-in from before 2026-11-16
        None                    no usable answer: nothing came back, it was
                                refused, or a field is there and is not what
                                the add-in sends - never a guess at the rest

    NOT CHANGES, ADMIN OR PUBLISH. Q-70 first had this read them too, from the
    file the add-in named; since D-166 Revit holds them in memory and no file
    decides them, so they are switches_state's alone, above. Ask to Keep is
    ask_to_keep_state's, from the same answer, and is not read again here.

    From `info`, lease-exempt, so asking never claims the Revit. READ OFF A
    REPLY, NEVER PUT IN A REQUEST, and NEVER THIS SIDE'S OWN COPY of
    heron.config: on a PC whose Claude app keeps a private copy of the
    settings folder, that copy is not the file this answer names.
    """
    reply = bridge.request("info")
    if not isinstance(reply, dict) or not reply.get("ok"):
        return None
    if "settingsFile" not in reply and "settingsFileFound" not in reply:
        return SETTINGS_NOT_SENT
    path = reply.get("settingsFile")
    found = reply.get("settingsFileFound")
    if not isinstance(path, str) or not path.strip() or not isinstance(found, bool):
        return None
    return {"file": path, "found": found}


def refuse_off_windows():
    """
    True when this machine cannot reach a bridge, having said so.

    THE REFUSAL USED TO BE THE FIRST LINE OF main(), WHICH MADE IT ANSWER
    QUESTIONS IT HAD NOT READ. `validate --vary category=...` with no
    `--vary-field` is a bad command line, not a request for Revit, and the
    refusal written for it - "name the ONE declared result that has to follow
    the input" - was unreachable anywhere but Windows. That cost six red CI
    runs and a deleted test suite before anybody ran the command on Linux and
    read what it actually printed: FRAGMENT-ISSUES row 160.

    So the guard lives with the commands that genuinely need a pipe, and
    every check that can be made without one is made first. Answering "this
    needs Windows" to a question that was wrong on every platform is not
    being helpful - it hides the real answer.
    """
    if os.name == "nt":
        return False
    print("Heron's bridge uses Windows named pipes. Revit is Windows-only.")
    return True


def discover(prune=True):
    """
    Read the address book, then verify each entry by talking to it.

    Returns (live, starting, stale, mismatched).

    A bridge that does not answer is NOT automatically stale. Revit takes
    the better part of a minute to start, and the add-in publishes its file
    before the listener is ready - so a single failed ping during startup
    used to delete a perfectly good entry, and the user saw "no Revit is
    connected" while Revit was visibly loading. Found by running it.

    So the liveness test is the PROCESS, not the reply:

        answers            -> live
        no reply, alive    -> starting. Leave the file alone
        no reply, gone     -> stale. Safe to remove
        no reply, unknown  -> leave it alone. Never delete on a guess

    A bridge announcing a protocol this client does not speak is separated
    out rather than talked to - but it is still put to the same liveness test,
    because a mismatched bridge whose process is GONE is just as stale as any
    other. Skipping that test is what left six dead sessions being reported as
    connected (2026-09-06).
    """
    live, starting, stale, mismatched = [], [], [], []
    if not os.path.isdir(DISCOVERY_DIR):
        return live, starting, stale, mismatched

    for name in sorted(os.listdir(DISCOVERY_DIR)):
        if not name.endswith(".json"):
            continue
        path = os.path.join(DISCOVERY_DIR, name)
        try:
            with open(path, "r", encoding="utf-8") as fh:
                record = json.load(fh)
        except (OSError, ValueError):
            record = None
        if not isinstance(record, dict):
            # An unreadable file is NOT proof of a dead bridge - it may be
            # locked, or half-written this instant. Deleting it here removed a
            # live Revit from the list, and nothing ever re-announces it. Same
            # rule as everywhere else: prove the process is gone first.
            #
            # VALID JSON THAT IS NOT AN OBJECT (`null`, `[]`, a bare number) IS
            # THE SAME CASE. It used to reach `Bridge(record, path)`, which
            # raised AttributeError on `record.get` and stopped the loop - every
            # other live Revit in the folder went unlisted (row 5b-2102).
            pid = pid_from_filename(name)
            if pid is not None and bridge_process_is_running(pid) is False:
                stale.append(path)
            continue

        bridge = Bridge(record, path)

        # A bridge speaking another protocol is refused rather than half-used.
        # Reading it with the wrong assumptions is how a wrong answer looks
        # exactly like a right one.
        #
        # BUT A MISMATCH IS NOT A REASON TO SKIP THE LIVENESS TEST, and this
        # branch used to `continue` straight past it. A protocol-1 bridge that
        # died yesterday was therefore never classified stale and never pruned:
        # `revit_health` reported six connected sessions when the machine held
        # not one Heron pipe, and told the owner to "restart that Revit" for
        # six Revits that did not exist. Found 2026-09-06 by counting the named
        # pipes and finding none.
        #
        # The protocol says how to TALK to a bridge. The process says whether
        # it is THERE. They are different questions and the second one still
        # has to be asked.
        if bridge.protocol_version != PROTOCOL_VERSION:
            if bridge_process_is_running(bridge.pid) is False:
                stale.append(path)
            else:
                # Alive, or we cannot tell - and "cannot tell" is never
                # treated as dead, the same rule as everywhere else here.
                mismatched.append(bridge)
            continue

        # A RECORD WITH NO PIPE NAME HAS NOTHING TO CALL, NOW OR LATER. `pipe_path`
        # joins the name to a string, so a missing or empty one raised TypeError
        # out of `request("ping")` and ended the loop for every session after it
        # (row 5b-2102). It is filed like an unreadable file, not as "still
        # starting": nothing will ever make it answer, and `starting` tells the
        # owner to wait. Gone -> stale; running or unknown -> left alone on disk,
        # never deleted on a guess. Its pid falls back to the file name's.
        if not has_pipe_name(bridge):
            pid = bridge.pid if bridge.pid else pid_from_filename(name)
            if pid is not None and bridge_process_is_running(pid) is False:
                stale.append(path)
            continue

        # `could_read`, not "is not None": an answer that arrived and could not
        # be read is not a live session, as it was not before 5b-1167.
        if could_read(bridge.request("ping")):
            live.append(bridge)
            continue

        bridge.close()          # not usable; do not leave the pipe held open
        alive = bridge_process_is_running(bridge.pid)
        if alive is False:
            stale.append(path)
        else:
            starting.append(bridge)     # running, or we cannot tell

    if prune:
        for path in stale:
            try:
                os.remove(path)
            except OSError:
                pass

    return live, starting, stale, mismatched


def has_pipe_name(bridge):
    """True when the record names a pipe at all - a non-empty string.

    `pipe_path` joins the name to a string, so a missing, empty or non-string
    one cannot be called. Asked by `discover()` and `cmd_doctor`, so the two
    agree on what a record with nothing to call is (rows 5b-2102, 5b-2120).
    """
    return isinstance(bridge.pipe_name, str) and bool(bridge.pipe_name)


def pid_from_filename(name):
    """The discovery file is named <pid>.json - the last fact left when its
    contents cannot be read."""
    try:
        return int(os.path.splitext(name)[0])
    except (TypeError, ValueError):
        return None


def describe(bridge, index):
    """
    One line for the picker.

    Deliberately shows Revit version and process - never asks the user to
    read a raw process number as an identity, and never shows a document
    name from the file. Once Step 2 exists, the live-queried project name
    goes here (docs/25 section 2a).
    """
    return "  %d) Revit %s   (session %s, add-in %s)" % (
        index, bridge.revit_version, bridge.pid, bridge.addin_version)


def report_mismatched(mismatched):
    """A version mismatch is a refusal with an instruction, not a warning."""
    if not mismatched:
        return
    print("")
    for b in mismatched:
        print("  Revit %s (session %s) speaks protocol %s; this client speaks %s."
              % (b.revit_version, b.pid, b.protocol_version, PROTOCOL_VERSION))
    print("  Restart that Revit to finish updating. Heron will not talk to it "
          "until the two agree.")


def only_session(live, session):
    """
    Narrow the connected Revits to the ONE that was asked for.

    WHY REFUSING BEATS PICKING. With two Revits connected, `prove` and
    `validate` took live[0] - the LOWEST PROCESS ID - and said nothing about
    it. On 2026-09-15 session 2924 beat 8084 for no reason anybody chose, and
    a proof written for a pipe model came back having read a family file. It
    reported "positive ok" on a phase that measured `scanned 0`, because a
    positive that finds nothing still runs without erroring.

    `fragment` was worse in a quieter way: it looped over EVERY session, so
    one apply reached two models.

    So a second session is a QUESTION, not a tie to break - the same rule the
    rest of Heron already keeps for a category, a view and a part name.

    Returns (chosen, refusal). `refusal` is None when it is safe to carry on.
    """
    if session is not None:
        picked = [b for b in live if str(b.pid) == str(session)]
        if not picked:
            return None, ("No connected Revit with session %s. Connected: %s"
                          % (session, ", ".join("%s (Revit %s)" % (b.pid, b.revit_version)
                                                for b in live)))
        return picked, None

    if len(live) <= 1:
        return live, None

    lines = ["More than one Revit is connected, and picking one for you is how a run",
             "reads the wrong model and still reports ok. Say which:", ""]
    for b in live:
        lines.append("  --session %-8s Revit %s" % (b.pid, b.revit_version))
    return None, chr(10).join(lines)


def pull_session(rest):
    """Take `--session <pid>` out of the argument list, wherever it sits."""
    if rest is None:
        return rest, None
    out, session, skip = [], None, False
    for i, token in enumerate(rest):
        if skip:
            skip = False
            continue
        if token == "--session" and i + 1 < len(rest):
            session = rest[i + 1]
            skip = True
            continue
        out.append(token)
    return out, session


def cmd_list():
    # This one needs a pipe. Said here rather than in main(), so that a
    # command line nobody could run anywhere is refused on its own terms
    # first (FRAGMENT-ISSUES row 160).
    if refuse_off_windows():
        return 2

    live, starting, stale, mismatched = discover()
    if not live and starting:
        print("Revit is still starting.")
        print("")
        for b in starting:
            print("  Revit %s (session %s) is running but its bridge is not answering yet." %
                  (b.revit_version, b.pid))
        print("")
        print("Give it a few seconds and try again.")
        report_mismatched(mismatched)
        return 1
    if not live:
        print("No Revit is connected.")
        print("")
        print("Open Revit, then press  Heron > AI Bridge > Heron  on the ribbon to connect.")
        print("A Revit that was never connected is invisible here, by design.")
        if stale:
            print("")
            print("Removed %d stale entry(ies) from a Revit that did not shut down cleanly."
                  % len(stale))
        report_mismatched(mismatched)
        return 1

    print("Connected Revit sessions:")
    print("")
    for i, bridge in enumerate(live, 1):
        print(describe(bridge, i))
    if starting:
        print("")
        print("(%d starting up, not ready yet)" % len(starting))
    if stale:
        print("")
        print("(removed %d stale entry(ies))" % len(stale))
    report_mismatched(mismatched)
    return 0


def cmd_ping(pid=None):
    # This one needs a pipe. Said here rather than in main(), so that a
    # command line nobody could run anywhere is refused on its own terms
    # first (FRAGMENT-ISSUES row 160).
    if refuse_off_windows():
        return 2

    live, starting, _, mismatched = discover()
    if not live and starting:
        print("Revit is still starting - its bridge is not answering yet. Try again shortly.")
        report_mismatched(mismatched)
        return 1
    if not live:
        print("No Revit is connected. Press Heron on the ribbon to connect first.")
        report_mismatched(mismatched)
        return 1

    if pid is not None:
        live = [b for b in live if str(b.pid) == str(pid)]
        if not live:
            print("No connected Revit with session %s." % pid)
            return 1

    failures = 0
    for bridge in live:
        started = time.time()
        pong = bridge.request("ping")
        info = bridge.request("info")
        elapsed_ms = (time.time() - started) * 1000.0

        if pong and pong.get("ok") and pong.get("pong"):
            print("pong  <-  Revit %s, session %s   (%.0f ms)" % (
                bridge.revit_version, bridge.pid, elapsed_ms))
            if info and info.get("ok"):
                print("        add-in %s, protocol %s" % (
                    info.get("addinVersion"), info.get("protocolVersion")))
        else:
            print("NO REPLY from session %s" % bridge.pid)
            failures += 1

    for bridge in live:
        bridge.close()
    return 1 if failures else 0



def cmd_count(pid=None):
    """
    Step 2 - the first question Heron asks a real model.

    The answer always names the document. A bare number is how somebody acts
    on a count that came from a model they were not looking at.
    """
    # This one needs a pipe. Said here rather than in main(), so that a
    # command line nobody could run anywhere is refused on its own terms
    # first (FRAGMENT-ISSUES row 160).
    if refuse_off_windows():
        return 2

    live, starting, _, mismatched = discover()
    if not live and starting:
        print("Revit is still starting - its bridge is not answering yet. Try again shortly.")
        report_mismatched(mismatched)
        return 1
    if not live:
        print("No Revit is connected. Press Heron on the ribbon to connect first.")
        report_mismatched(mismatched)
        return 1

    if pid is not None:
        live = [b for b in live if str(b.pid) == str(pid)]
        if not live:
            print("No connected Revit with session %s." % pid)
            return 1

    # LOOKING MUST NEVER BE THE ACT OF CLAIMING, and this loop was written
    # before there was a lease to claim. `count_elements` is NOT exempt from
    # it - only `ping` and `info` are, and `BridgeServer.cs` says why: "asking
    # who has this must not be the act of claiming it". So `count` with no
    # session named asked every connected Revit and took every one of them for
    # five minutes: a modeller running it to see what is open would refuse the
    # two chats that were about to use the other two Revits.
    #
    # heron_mcp_server's `revit_health` carries this comment and this fix,
    # made one commit after the lease was built. THIS HALF WAS MISSED, and it
    # is the half a person runs by hand.
    #
    # `lease_state` and `availability` both ask `info`, which is exempt, so
    # finding out who holds a Revit costs nothing. NAMING A SESSION IS STILL
    # THE DELIBERATE ACT - `count <pid>` narrows `live` above and asks that
    # one whatever its lease says, because somebody who typed the session id
    # has decided.
    #
    # THE DECISION IS THE FLAG, NOT THE SENTENCE. The first version of this
    # read `"another chat" in availability(bridge)` - a guard that a reworded
    # phrase turns off silently, which is the shape this sweep keeps finding.
    # `availability` is still used, for the words a person reads.
    #
    # AND `in_use is None` - the add-in did not say - cannot reach here:
    # `discover()` puts a bridge on another protocol in `mismatched`, never in
    # `live`, so everything in this loop reports the lease. If that ever
    # changes, an unknown lease falls through to being counted, which is the
    # WRONG direction - it is written down here rather than guarded, because
    # guarding a case that cannot happen is how a guard goes untested.
    failures = 0
    for bridge in live:
        if pid is None:
            in_use, mine, _seconds = lease_state(bridge)
            if in_use and not mine:
                print("Revit %s, session %s - %s   (not counted: counting would "
                      "take it)" % (bridge.revit_version, bridge.pid,
                                    availability(bridge)))
                continue

        reply = bridge.request("count_elements")

        if reply is None:
            print("No reply from Revit %s (session %s)." % (bridge.revit_version, bridge.pid))
            failures += 1
        elif reply.get("ok"):
            unsaved = "  (unsaved changes)" if reply.get("unsaved") else ""
            print("%s elements in %s%s" % (
                "{:,}".format(reply.get("count", 0)), reply.get("document"), unsaved))
            print("        Revit %s, session %s - %s" % (
                bridge.revit_version, bridge.pid, reply.get("counts")))
            if reply.get("documentPath"):
                print("        %s" % reply.get("documentPath"))
        else:
            # revit_busy and still_running are ordinary answers, not faults -
            # they say what to do next, so print the message rather than a code.
            print("Revit %s (session %s): %s" % (
                bridge.revit_version, bridge.pid, reply.get("message") or reply.get("error")))
            failures += 1

    for bridge in live:
        bridge.close()
    return 1 if failures else 0


# THE RISK LEVELS A FRAGMENT MAY CARRY AND STILL BE RUN FROM ANY PATH HERE.
#
# HeronPermissions said Publish and Admin "are not reachable in Phase 0 or
# Phase 1 at all". That was true by accident until 2026-09-08: the gate reads
# the OPERATION's risk from the tool registry - Golden Rule 19, and right - and
# `run_fragment_write` is declared Modify. So a fragment declaring ADMIN or
# PUBLISH ran under a Modify gate and nobody was consulted. `create-workset`
# (ADMIN) created a workset on the first try. Twelve fragments are above Modify.
#
# BE HONEST ABOUT WHAT THIS IS. It is a client-side guard against a MISTAKE,
# not a boundary against malice - a caller that skips this client is unaffected,
# and Golden Rule 19 forbids fixing that by sending the risk over the wire,
# because then the caller decides how dangerous its own request is. The real
# boundary stays where it is; this stops the accident that is actually likely,
# which is somebody proving fragments alphabetically and reaching `export-*`.
#
# THAT ACCIDENT IS STILL WHAT THIS LIST IS FOR, after D-106. `prove`, a plain
# `fragment`, `validate` without --allow-publish, every job a batch generates
# (tools/generate-jobs.py reads this list) and every setup step send nothing
# above it. What changed is the other half, SWITCHED_OPERATIONS below.
RUNNABLE_RISKS = ("READ", "ANALYZE", "EXECUTE", "MODIFY", "SUGGEST")

# THE TWO LEVELS ABOVE MODIFY, AND THE OPERATION EACH ONE TRAVELS AS (D-106).
#
# Until 2026-09-28 there was no such operation: an ADMIN or PUBLISH fragment
# could only go as `run_fragment_write`, under the Modify gate, so it was not
# sent at all. The owner decided both levels become reachable ONLY through a
# switch he turns on himself in Revit, and the add-in now declares one
# operation per level - so a fragment is sent as the operation matching its
# OWN declared risk, read from its card on this disk, and the add-in decides
# by the switch. No risk crosses the wire: the operation's name is looked up
# in the add-in's registry, exactly as `run_fragment_write`'s always was.
#
# ONLY THREE PATHS SEND THESE: `revit_change` from a chat, `fragment --write`,
# and `validate --write --allow-publish`. Each is somebody asking for that one
# fragment by name, and Revit still refuses it unless the switch is on.
SWITCHED_OPERATIONS = {
    "PUBLISH": "run_fragment_publish",
    "ADMIN": "run_fragment_admin",
}

# The word on each switch's ribbon button, which is what a refusal names.
SWITCH_NAMES = {"PUBLISH": "Publish", "ADMIN": "Admin"}


def card_path(root, name, *rest):
    """
    A path inside one tool's folder, for the checkout at `root` - and the LOCAL
    copy of that tool while one is in use (D-248, brain/heron_local_tools.py):
    a tool made or fixed in the middle of a job is used at once, by every chat
    on this PC, until the main Heron folder's own card changes. Every read of a
    card or its C# below asks here, so the card and the code sent with it
    always come from the same folder.

    With no brain beside this client the checkout's folder is the answer, as
    it always was.
    """
    local_tools = _local_tools()
    if local_tools is None:
        return os.path.join(root, "brain", "fragments", name, *rest)
    return local_tools.card_path(root, name, *rest)


def card_names(cards):
    """Every tool folder name under `cards` (a checkout's brain/fragments),
    then each NEW local tool in use - D-248, as card_path() above."""
    local_tools = _local_tools()
    if local_tools is not None:
        return local_tools.card_names(cards)
    try:
        return sorted(n for n in os.listdir(cards) if os.path.isdir(os.path.join(cards, n)))
    except OSError:
        return []


def card_folder(cards, name):
    """The folder one tool is read from under `cards` - D-248, as card_path()."""
    local_tools = _local_tools()
    if local_tools is None:
        return os.path.join(cards, name)
    return local_tools.card_folder(cards, name)


def _local_tools():
    """brain/heron_local_tools, from the brain beside this client, or None."""
    brain = os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(
        os.path.abspath(__file__)))), "brain")
    if brain not in sys.path:
        sys.path.insert(0, brain)
    try:
        import heron_local_tools as local_tools
    except ImportError:
        return None
    return local_tools


def fragment_risk(path):
    """The `risk:` a fragment declares, or None if it cannot be read.

    Read the same hand-rolled way as the needs block, and for the same reason:
    this client is stdlib only. `risk:` sits at the top level, unindented.
    """
    try:
        with io.open(path, "r", encoding="utf-8") as fh:
            for line in fh:
                if line.startswith("risk:"):
                    return line.split(":", 1)[1].strip().strip("\"'")
    except (OSError, UnicodeDecodeError):
        return None
    return None


def fragment_no_dry_run(path):
    """Why a card may not be tried as a dry run - its top-level `no-dry-run:`
    line, one line of plain words - or None when it does not say so. For a
    MODIFY card whose work Revit keeps outside its transactions, so a rollback
    leaves it behind (row 5b-2463). The line with no words after it still
    counts: "" is a card that says no without saying why."""
    try:
        with io.open(path, "r", encoding="utf-8") as fh:
            for line in fh:
                if line.startswith("no-dry-run:"):
                    return line.split(":", 1)[1].strip().strip("\"'")
    except (OSError, UnicodeDecodeError):
        return None                     # its needs cannot be read either, which refuses it
    return None


def fragment_needs(path):
    """
    The `contract.needs` of one fragment, as a list of dicts. None if it cannot
    be read with certainty.

    WHY THIS IS NOT yaml.safe_load. This client is stdlib only and says so at
    the top - it has to run on a machine where nothing is installed, which is
    the whole reason `doctor` exists. So the one block it needs is read here.

    IT REFUSES RATHER THAN RETURNING A SHORT LIST, and that is the only thing
    that makes a hand-rolled reader acceptable. A needs list quietly missing an
    entry is the worst failure available on this path: the executor binds what
    it was told about, the fragment names something nobody put in scope, and the
    error arrives at the PC as a compile failure inside generated code. Anything
    this does not recognise makes the whole read fail, by name.

    tests/test_fragment_needs_reader.py runs it against every fragment in the
    library and compares it with PyYAML, so "it agrees with a real parser" is
    measured rather than asserted here.
    """
    try:
        with io.open(path, "r", encoding="utf-8") as handle:
            lines = handle.read().splitlines()
    except (OSError, UnicodeDecodeError):
        return None

    # Find `contract:` at the left margin, then `needs:` two spaces in.
    inside_contract = False
    inside_needs = False
    needs = []

    for raw in lines:
        line = raw.rstrip()
        if not line.strip() or line.lstrip().startswith("#"):
            continue

        indent = len(line) - len(line.lstrip())
        stripped = line.strip()

        if indent == 0:
            # A new top-level key ends the contract, whatever it is.
            if inside_needs:
                return needs
            inside_contract = (stripped == "contract:")
            continue

        if not inside_contract:
            continue

        if indent == 2:
            if inside_needs:
                return needs            # `provides:` or anything else after it
            inside_needs = (stripped == "needs:")
            continue

        if not inside_needs:
            continue

        if indent == 4 and stripped.startswith("- "):
            key, _, value = stripped[2:].partition(":")
            if key.strip() != "name":
                return None             # an item that does not start with a name
            needs.append({"name": value.strip()})
            continue

        if indent == 6 and needs:
            key, sep, value = stripped.partition(":")
            if not sep:
                return None
            value = value.strip()
            # A QUOTED SCALAR IS ITS TEXT, NOT ITS QUOTES - `absent: '0'` is the
            # text 0, as PyYAML reads it. Kept quotes reached the binder as the
            # four characters '0' (found 2026-11-01, when merged cards first
            # quoted their `absent:` defaults). Single quotes double a quote
            # inside; a double-quoted value with an escape is a shape this does
            # not read, so it is refused rather than guessed.
            if len(value) >= 2 and value[0] == value[-1] and value[0] in "'\"":
                inner = value[1:-1]
                if value[0] == "'":
                    value = inner.replace("''", "'")
                elif "\\" in inner:
                    return None
                else:
                    value = inner
            needs[-1][key.strip()] = value
            continue

        # Anything else inside the needs block is a shape this does not
        # understand, and guessing at it is what this refuses to do.
        return None

    return needs if inside_needs else []


def needs_for(root, name):
    """
    The contract to send with a fragment's source, or None with a reason
    printed. The source and the contract come from the same folder and must be
    read together - sending one without the other is how the executor ends up
    binding a scope the snippet was not written against.
    """
    path = card_path(root, name, "fragment.yaml")
    if not os.path.isfile(path):
        print("%-30s has no fragment.yaml - cannot send its contract" % name)
        return None

    needs = fragment_needs(path)
    if needs is None:
        print("%-30s contract could not be read with certainty, so nothing was sent."
              % name)
        print("%s Fix the needs block in %s" % (" " * 30, path))
        return None
    return needs



def sets_from_one(needs):
    """
    The element-list needs that would be filled from ONE set the chain
    carries - two or more needs of elements that the chain would fill under
    the same name, as `targets` with `binds: elements` beside `elements`.
    Empty when the card takes one set, or none. Row 129.

    Read as the add-in reads it (`RevitFragment.cs`, `Binds` and
    `IsElementList`): a need's chain name is its `binds` when it has one,
    else its own name; a list of `Element`, never of `ElementId`; a value the
    caller supplies or an ambient one is not a set the chain fills.
    """
    by_name = {}
    for need in needs or []:
        kind = need.get("type") or ""
        if "<Element>" not in kind or "ElementId" in kind:
            continue
        if need.get("source") in ("request", "ambient"):
            continue
        name = need.get("name") or ""
        by_name.setdefault(need.get("binds") or name, []).append(name)
    shared = []
    for names in by_name.values():
        if len(names) > 1:
            shared.extend(names)
    return shared

def pull_values(rest):
    """
    Lift `--set name=value` and `--view NAME` out, leaving the rest in order.

    ORDER IS PRESERVED because the callers that follow still read their own
    flags positionally - `prove --in "Project1"` looks at the front of what is
    left. Pulling these two out anywhere in the line lets a value be typed
    where it reads naturally, after the fragment it belongs to.

    `--view X` is shorthand for `--set view=X` and nothing more. It exists
    because `view` is the value 53 fragments in this library ask for, which is
    more than any other by a factor of two.

    The `--negative-` forms are the same values for the NEGATIVE case, kept in
    their own list. A proof's negative case is an arrangement in which the
    answer must be empty, and for a fragment that reads a view the arrangement
    IS a different view - there is nothing to clear at the keyboard.
    """
    kept, pairs, negatives = [], [], []
    setups, negative_setups = [], []
    index = 0

    # WHICH LIST EACH FLAG FILLS, spelled out rather than worked out from the
    # spelling. `--setup-set` and `--negative-set` both end in "set" and both
    # contain "negative" checks that used to be done with startswith/endswith,
    # and adding a third pair made those two rules disagree with each other.
    BUCKET = {
        "--set": ("pairs", False),
        "--view": ("pairs", True),
        "--negative-set": ("negatives", False),
        "--negative-view": ("negatives", True),
        # THE SETUP CHAIN'S OWN VALUES. FRAGMENT-ISSUES row 149: a chain and
        # the fragment under test could not be given different values for a
        # name they SHARE, and `categories` is shared by 88 fragment/chain
        # pairs in this library. Optional, and when it is absent every setup
        # step still gets exactly what it got before.
        "--setup-set": ("setups", False),
        "--negative-setup-set": ("negative_setups", False),
    }
    lists = {"pairs": pairs, "negatives": negatives,
             "setups": setups, "negative_setups": negative_setups}

    while index < len(rest):
        token = rest[index]
        if token in BUCKET:
            if index + 1 >= len(rest):
                print("%s needs a value after it" % token)
                return None, None, None, None, None
            value = rest[index + 1]
            which, is_view = BUCKET[token]
            lists[which].append("view=" + value if is_view else value)
            index += 2
            continue
        kept.append(token)
        index += 1
    return kept, pairs, negatives, setups, negative_setups


def risk_refusal(root, name, switched=False):
    """The refusal for a fragment this path may not send, or None.

    An UNREADABLE risk is refused too. The alternative is running a fragment
    whose danger nobody could establish, and this file's own needs reader takes
    the same line for the same reason: on a path where being wrong is expensive,
    "I could not tell" and "it is fine" must not collapse into one answer.

    `switched` IS TRUE ONLY ON THE THREE PATHS THAT SEND A PUBLISH OR ADMIN
    FRAGMENT AS ITS OWN OPERATION - see SWITCHED_OPERATIONS. There this lets it
    through and the add-in decides by the owner's switch. Everywhere else it is
    refused here, before anything is read or sent, and the refusal NAMES THE
    SWITCH: the person reading it is told which button in Revit is the way,
    rather than only that there is no way from here.
    """
    path = card_path(root, name, "fragment.yaml")
    risk = fragment_risk(path)

    if risk is None:
        return ("%s does not say what risk it carries, so it will not be run. "
                "Add a `risk:` line to %s." % (name, path))

    if risk in RUNNABLE_RISKS:
        return None

    switch = SWITCH_NAMES.get(risk)
    if switch is None:
        return ("%s is declared risk: %s, which is not a level Heron knows, so it "
                "will not be run. Nothing was sent to Revit." % (name, risk))

    if switched:
        return None

    return ("%s is declared risk: %s, so it runs only through Heron's %s switch, "
            "and this path does not send it. Nothing was sent to Revit. To run "
            "it, turn on %s in Heron's Settings (Heron > AI Bridge > Settings), "
            "with Changes on as well, then ask for it in a chat - or send it "
            "yourself with `fragment %s --write`." % (name, risk, switch, switch,
                                                      name))


RELEASE_YEAR = re.compile(r"\b(20[0-9]{2})\b")


def fragment_releases(path):
    """The Revit releases a card's `revit:` line lists, or None if it cannot be read.

    Read the same hand-rolled way as `risk:`, and for the same reason: this
    client is stdlib only. Every card writes the list on one unindented line -
    `revit: ["2023", "2024"]` - and a card that writes it another way reads as
    None here, which refuses nothing.
    """
    try:
        with io.open(path, "r", encoding="utf-8") as fh:
            for line in fh:
                if line.startswith("revit:"):
                    return RELEASE_YEAR.findall(line.split(":", 1)[1]) or None
    except (OSError, UnicodeDecodeError):
        return None
    return None


TOOL_NAME = re.compile(r"\b[A-Z][A-Z0-9]*(?:_[A-Z0-9]+)+\b")


def fragment_elsewhere(path):
    """What does this card's job on the releases it leaves out, in the card's
    own words, or None - row 5b-2721.

    One unindented line, read by hand as `revit:` is above:
    `other-releases: CREATE_TOPOSOLID makes the ground from the points`. It is
    DECLARED and never worked out: a card's own phrases reach that card first,
    so the rule by words found nothing for any of the 27 cards that leave a
    release out, and one that found something would be a guess about another job.
    The tools are the names in it (TOOL_NAME); the caller checks each has the
    release that is open.
    """
    try:
        with io.open(path, "r", encoding="utf-8") as fh:
            for line in fh:
                if line.startswith("other-releases:"):
                    return line.split(":", 1)[1].strip().strip("\"'").rstrip(".") or None
    except (OSError, UnicodeDecodeError):
        return None
    return None


def excluded_release_refusal(root, name, revit_version):
    """The refusal for sending a fragment to a Revit its own card leaves out, or None.

    ROW 5b-1403. A card's `revit:` list is the card saying where its code
    compiles, and `validate` sent it anywhere: on 2026-11-02 two cards that
    start at 2023 and 2025 went to Revit 2020 and each spent a compile to come
    back `compile_failed`, which the card had already said. Asked before a
    fragment is sent, by `validate` and by `tools/batch-prove.py` - one rule,
    called, never copied.

    THE WORDS SAY "NO FRAGMENT WAS SENT", NOT "NOTHING WAS SENT". To know the
    release at all, both callers have been through `discover`, which pings
    every Revit in the address book - a ping the bridge answers itself, with
    no lease, reading nothing from a model. So a Revit WAS asked one thing,
    and the refusal says what was not done instead of denying that.

    None when the connected release or the card's list cannot be read: this
    saves a wasted run, it is not a safety gate, and Revit's own compile still
    answers for a card nobody could read.
    """
    connected = str(revit_version or "").strip()
    releases = fragment_releases(card_path(root, name,
                                              "fragment.yaml"))
    if not connected or not releases or connected in releases:
        return None
    return ("%s does not claim Revit %s, the release connected - its `revit:` is "
            "%s. No fragment was sent to Revit, and nothing in a model was read "
            "or changed - Revit was asked only whether it is there. Connect one "
            "of those releases, or pin one with --session."
            % (name, connected, ", ".join(releases)))


def newest_release(cards):
    """The newest Revit any tool under `cards` is declared for, or None.

    Derived from the cards, never a year typed here. A list that ends here ends
    because Heron's own releases do, not the job; and a Revit newer than this is
    one no card says anything about (`release_wall`).
    """
    years = [year for name in card_names(cards)
             for year in fragment_releases(os.path.join(card_folder(cards, name),
                                                        "fragment.yaml")) or []]
    return max(years) if years else None


def release_wall(capability, releases, revit_version, newest=None, instead=None,
                 step=False):
    """What a modeller is told when a tool is not for the Revit that is open, or
    None when it is - ROW 5b-2436.

    `excluded_release_refusal` is a developer's line, about a fragment and its
    `revit:`. This is the chat's. On 2026-12-27 a tool declared from Revit 2025
    was named directly on Revit 2024, was sent, and came back as raw compile
    errors. `heron_resolve` had the check; the doors that send did not.

    None when either release cannot be read, as there: it saves a wasted run,
    it is no safety gate. `newest` is `newest_release`; without it the list's
    own end stands for it. `instead` is what does the job here, in the card's own
    words (`fragment_elsewhere`), where it declares any.

    A REVIT NEWER THAN EVERY CARD IS SENT TO, ALWAYS. Heron supports 2020 to the
    latest and every release after it, and a card written before a release says
    nothing about it: its silence is not a no. A no is a release below the
    card's first, or one the cards know and this card leaves out. A card that
    ended early, CREATE_TOPOSURFACE at 2023, is sent there too: one rule, and
    what that release still has is Revit's to say, by the compile.
    """
    here = str(revit_version or "").strip()
    years = sorted(set(str(year) for year in releases or []))
    if not here or not years or here in years or here > (newest or years[-1]):
        return None
    if years[-1] == newest and here < years[0]:
        where = "needs Revit %s or later" % years[0]
    elif len(years) == 1:
        where = "works on Revit %s only" % years[0]
    else:
        where = "works on Revit %s to %s" % (years[0], years[-1])
    said = "%s%s %s; this is Revit %s. Nothing was sent." % (
        capability, ", a step of this change," if step else "", where, here)
    if instead:
        return said + " On Revit %s, %s." % (here, instead)
    return said + " In Revit it is done by hand, where Revit %s has it." % here


def write_operation(root, name):
    """The add-in operation that runs this fragment as a CHANGE, or None.

    Read from the fragment's own card, on this disk - never from anything the
    request says. A PUBLISH or ADMIN fragment goes as its own operation, so
    the add-in's gate reads that level and the owner's switch for it (D-106);
    everything this file may send at all goes as `run_fragment_write`, as it
    always has. None for a risk nobody can read or nobody knows - and a caller
    must treat None as a refusal, which `risk_refusal` will already have said.
    """
    risk = fragment_risk(card_path(root, name,
                                      "fragment.yaml"))
    if risk in SWITCHED_OPERATIONS:
        return SWITCHED_OPERATIONS[risk]
    if risk in RUNNABLE_RISKS:
        return "run_fragment_write"
    return None


# WHAT `run_fragment_read` MAY CARRY FROM THIS FILE - everything below MODIFY.
#
# Until 2026-10-17 a MODIFY fragment went down the read path whenever --write
# was left off, on purpose: no transaction is open there, Revit refuses the
# change, and the run shows how far the C# gets. Row 5b-350 is that run
# leaving a real element in the model - place-nested-family, twice, while
# reporting Revit's refusal (PLACE_FAMILY_INSTANCES places a nested family
# since 2026-11-01, when place-nested-family was merged there). Row 73 is the same shape from the other side:
# unload-links - RELOAD_LINKS with unload true since 2026-11-01, when it was
# merged there - run this way, unloaded six links for real with no undo. A
# run that may change the model goes with --write, inside a TransactionGroup
# that is rolled back unless --apply says otherwise - the same refusals, and
# a rollback behind them.
#
# EXECUTE STAYS, and it is not an oversight. `set-selection` arranges every
# selection-based proof on this path, and the eight EXECUTE fragments are
# proved on it (generate-jobs emits `write: true` from MODIFY up). Changing
# the selection changes what is highlighted, not what exists - and the add-in
# now counts the model around every read, so an EXECUTE fragment that did
# create something would be answered read_changed_model rather than as a read.
# revit_read's door is stricter, and is about a chat, not a proof.
READ_PATH_RISKS = ("READ", "ANALYZE", "SUGGEST", "EXECUTE")


def read_path_refusal(root, name):
    """The refusal for a fragment that may not go down `run_fragment_read`, or None.

    Read from the fragment's own card, like `risk_refusal`, and asked AFTER
    it on every path that sends a read: that one decides whether this file
    may send the fragment at all, this one whether it may send it as a read.
    An unreadable risk is refused here too, so the answer never depends on
    the order the two were asked in.
    """
    risk = fragment_risk(card_path(root, name,
                                      "fragment.yaml"))
    if risk in READ_PATH_RISKS:
        return None
    if risk is None:
        return ("%s does not say what risk it carries, so it will not be run as a "
                "read. Nothing was sent to Revit." % name)
    return ("%s is declared risk: %s, so it is not run as a read: a read run of a "
            "change once reported Revit's refusal and still left a real element "
            "in the model (FRAGMENT-ISSUES row 5b-350). Nothing was sent to Revit. "
            "Add --write: it runs inside a transaction group and is rolled back "
            "unless you also say --apply." % (name, risk))


def after_apply_refusal(root, name):
    """The line printed after a refused --apply: how this card is proved instead.

    READ FROM THE CARD'S OWN RISK (row 5b-2175). It said "Without --apply it
    still runs, and is rolled back" for every card, and for an EXECUTE card
    that is wrong twice: `--write` runs it inside a TransactionGroup, which
    ACTIVATE_DOCUMENT cannot run in ("The active document is currently
    modifiable.", Revit 2020, 2026-12-04), and the run that does prove it -
    `validate` without `--write`, on the read path (READ_PATH_RISKS) - opens
    no transaction, so nothing is rolled back. Every other risk keeps the
    sentence it had.
    """
    risk = fragment_risk(card_path(root, name,
                                      "fragment.yaml"))
    if risk == "EXECUTE":
        return ("%s is declared risk: EXECUTE, so it is not proved with --write. It "
                "is proved with `validate %s` and no --write: that runs it with no "
                "transaction, so what it does is done for real and NOT rolled back."
                % (name, name))
    return "Without --apply it still runs, and is rolled back - which is how it is proved."


def setup_order_refusal(steps):
    """The refusal for a write setup that would not run in its typed order, or None.

    STEPS is the setup as typed, a list of (step, risk). On a --write proof a
    step at MODIFY or above travels inside the fragment's own transaction
    group and runs AFTER every other step, which `cmd_validate` runs first, each
    as its own read. So a read step typed after a change runs before it:
    row 5b-520 typed two text notes and then `select-by-category-name`, and
    the selector handed on 0 because the notes did not exist yet. Refused
    rather than reordered, because the order typed is a claim about what
    each step will see. Pure: the caller reads each risk off its own card.
    """
    change = None
    for step, risk in steps or []:
        if risk in ("MODIFY", "PUBLISH", "ADMIN"):
            change = change or (step, risk)
        elif change is not None:
            return ("setup: %s (risk %s) is typed after %s (risk %s), but it would "
                    "run BEFORE it. A setup step that changes the model runs inside "
                    "the fragment's own transaction group, after every step that only "
                    "reads, so %s would look at the model before %s had changed "
                    "anything - a selection of what it makes finds nothing, and a "
                    "view it makes cannot be named (FRAGMENT-ISSUES row 5b-917). "
                    "Nothing was sent to Revit. Type the read steps first, which is "
                    "the order they run in; a step that has to find what a change "
                    "step makes cannot be arranged this way."
                    % (step, risk, change[0], change[1], step, change[0]))
    return None


OWN_TRANSACTIONS_NEED = "editScopeFailures"

# THE LABEL A CARD CARRIES WHEN IT WAITS FOR THE MODELLER - Q-86, decided
# 2026-11-15: Revit's own pick, which returns when they click or press Esc.
# The add-in's RevitFragment.WaitsForModellerNeed and brain/heron_fragment.py's
# AMBIENT spell it the same way; tests/test_person_wait.py holds the three.
WAITS_FOR_MODELLER_NEED = "waitsForModeller"


def waits_for_modeller(needs):
    """Does this card's `contract.needs` say it waits for the modeller?

    NEEDS as `fragment_needs` reads them. The add-in holds its timers for such
    a run - the run clock, and revit.askTimeoutSeconds more of the
    dispatcher's wait, as for a Keep or Discard box - so whoever sends it
    waits that much longer too (`heron_config.fragment_timeout(waiting=...)`).
    Unreadable needs answer False: the caller refuses those by name anyway,
    and a guess the other way would only lengthen a wait.
    """
    return any(isinstance(need, dict) and need.get("name") == WAITS_FOR_MODELLER_NEED
               for need in needs or [])


def opens_own_transactions(root, name):
    """Does this card declare D-112's switch - that it opens its own transactions?

    Read off the card's `contract.needs` by the reader `validate` already
    trusts. A card whose needs cannot be read answers False: every other
    check on this path refuses an unreadable card by name, and this one adds
    nothing to that.
    """
    needs = fragment_needs(card_path(root, name,
                                        "fragment.yaml"))
    return any(need.get("name") == OWN_TRANSACTIONS_NEED for need in needs or [])


def setup_own_transactions_refusal(owning):
    """The refusal for a setup step that opens its own transactions, or None.

    OWNING is the setup steps, in the order typed, whose cards declare
    `editScopeFailures`. Such a card runs with NO transaction of the add-in's
    open and starts its own (D-112). As a setup step it cannot: the add-in
    runs every setup step that changes the model inside a transaction it has
    already started for that step (`RevitFragment.RunSetupSteps`), where Revit
    lets no other be started, and it hands a setup step no failure discipline
    - the step's own first line would ask for one that is not there. So the
    job would be sent, and die in Revit on a missing key.

    Found 2026-11-12 when CREATE_ASSEMBLY began to declare the switch:
    tools/jobs/p1102-round9-2026-11-02.yaml arranges CREATE_ASSEMBLY_VIEWS with
    it as a setup step, and a dry run still said WOULD RUN (FRAGMENT-ISSUES
    row 5b-1556). Pure, like the two rules above: the caller reads each card.
    """
    owning = list(owning or [])
    if not owning:
        return None
    return ("setup: %s open%s %s own transactions - the card declares `%s` - and a setup "
            "step cannot: the add-in runs each setup step that changes the model inside a "
            "transaction it has already started, where Revit lets no other be started, and "
            "hands it no failure discipline. Nothing was sent to Revit (FRAGMENT-ISSUES row "
            "5b-1556). Run that card by itself first and KEEP what it makes, then arrange this "
            "proof on what is then in the model."
            % (", ".join(owning), "s" if len(owning) == 1 else "",
               "its" if len(owning) == 1 else "their", OWN_TRANSACTIONS_NEED))


def setup_values_refusal(steps):
    """The refusal for setup values on a write setup that changes the model, or None.

    Asked only when --setup-set or --negative-setup-set was given with --write.
    STEPS as `setup_order_refusal` takes them. A step at MODIFY or above
    travels WITH the fragment in the request's `setup` array, which carries a
    name, a source and the needs - no values - and `RevitFragment.RunSetupSteps`
    binds it from the run's top-level `supplied`. So a value meant only for it
    would be accepted, sent, and quietly not applied, and a name the step and
    the fragment share would collide silently (named by review on PR #198).
    Carrying per-step values needs the add-in to read them - C#, a rebuild and
    a Revit restart - so until then this is a wrong answer that cannot be
    produced. One line, so `batch-prove` can report it in a row (5b-917).
    """
    changing = sorted(step for step, risk in steps or []
                      if risk in ("MODIFY", "PUBLISH", "ADMIN"))
    if not changing:
        return None
    return ("setup values cannot reach a setup step that CHANGES the model: %s. "
            "Such a step runs inside the fragment's own transaction group, and the "
            "add-in binds it from the run's values - there is nowhere to put a "
            "value meant only for it. Nothing was sent to Revit (FRAGMENT-ISSUES "
            "row 5b-917). Give the chain and the fragment different NAMES, or use "
            "a read-only chain, or teach the add-in per-step values (C#, so a "
            "rebuild and a Revit restart)." % ", ".join(changing))


# THE STATUSES A REPLY CALLS PROVEN - read from the fragment's own files, and
# only while that proof still describes its code. A LABEL, AND SINCE D-249 ONLY
# A LABEL: D-117 made it a lock, D-246 turned the lock into a forced Keep or
# Discard box, and D-249 took the box away too - as in Heron for AutoCAD, a
# tool's status gates nothing, and the padlocks, Ask to Keep, Ask to Delete, a
# dry run and Revit's Undo are the safety.
KEEPABLE_STATUSES = ("PROVEN", "PRODUCTION")

# THE ONE RISK REVIT'S KEEP OR DISCARD BOX CAN STAND BEHIND - D-119, for
# `try-once`. The box ("apply": "ask") is a TransactionGroup held open, so it
# can take back a model change and nothing else: a file written (PUBLISH) or a
# command run (ADMIN, EXECUTE) is not undone by Discard, and the add-in accepts
# "ask" only on run_fragment_write. `try-once` asks it of every card it sends.
ONCE_RISK = "MODIFY"


def proven_now(found):
    """True when `found` (proof_of's answer) is a PROVEN or PRODUCTION card
    whose recorded proof still describes its code - the label a reply calls
    proven. False for anything else, None included."""
    return bool(found) and found.get("status") in KEEPABLE_STATUSES \
        and not found.get("stale")


def keep_mode(found):
    """The `apply` a KEPT run of this card is sent with - "true", whatever its
    status (D-249).

    Kept as any change is: one named undo entry, asked in Revit only when the
    owner's *Ask to Keep* switch is on (D-126, D-150), a delete asked while
    *Ask to Delete* is on, and only with the padlock for its risk on. From
    D-246 to D-249 a card no current proof stood behind was sent "ask" - the
    box forced whatever *Ask to Keep* said; the owner took that away on
    2026-12-20: "proven fragments, draft, whatever, it will not affect
    anything", as in Heron for AutoCAD. A card whose status could not be read
    is refused by `unproven_refusal` before this is asked.
    """
    return "true"


def held_reason(found):
    """Why a card is HELD at DRAFT on purpose, as one sentence - or "".

    ROW 5b-1960. A card whose proof still matches its code can be kept at DRAFT
    on purpose, and says why in `proof-held:` - `proof_of` hands it over as
    `proof_held`. Every refusal of a DRAFT said "no recorded proof stands
    behind its code", which is untrue of such a card; the sentence that replaces
    it quotes this reason. Only a DRAFT's hold is read, as
    tools/check-signatures.py reads it: a retired card's hold is history, and a
    PROVEN card is not held from anything a refusal speaks of. The reason is
    the card's own words, folded to one line, its closing full stop left to
    the sentence it is quoted in.
    """
    if not found or found.get("status") != "DRAFT":
        return ""
    return " ".join(str(found.get("proof_held") or "").split()).rstrip(" .")


def held_proof(found):
    """What a held card's recorded proof is, in one true sentence (row 5b-1960).

    Three answers, as D-30 keeps them apart: none recorded; recorded, and not
    shown to match its code (it moved, or the proof recorded no fingerprint);
    recorded, and it still matches its code - the case the old words got
    wrong. Only the fingerprint is spoken for: whether that proof would also
    be enough to promote the card (signed, a negative case) is not said.
    """
    if not found.get("proof"):
        return "No proof is recorded for it yet."
    of = " of %s" % found["date"] if found.get("date") else ""
    if found.get("stale"):
        return ("Its recorded proof%s cannot be shown to match its code as it is "
                "now, so it does not describe what would run (D-30)." % of)
    return "Its recorded proof%s still matches its code." % of


def proof_of(name):
    """How far one fragment is proven - `heron_brain.proof_status`, asked.

    ASKED, NOT REIMPLEMENTED. Whether a proof is stale is D-30's fingerprint,
    worked out by the brain's fragment reader, and a second copy here is how
    two answers to "is this proven" would drift apart. It is imported HERE and
    not at the top because this client is stdlib only and that reader needs
    PyYAML: only a run that would KEEP a change asks, and a machine that cannot
    answer gets None - which `unproven_refusal` refuses.
    """
    server = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
                          "server")
    if server not in sys.path:
        sys.path.insert(0, server)
    try:
        import heron_brain
    except ImportError:
        return None
    return heron_brain.proof_status(name)


def unproven_refusal(what, found):
    """The refusal for KEEPING what a fragment does, or None - since D-249 only
    for a card whose own file could not be read (`found` None). `found` is
    `proof_of`'s answer.

    D-249 SUPERSEDES D-246 ITEM 3 AND D-117. D-117 refused every kept change
    from a card no current proof stood behind; D-246 let a MODIFY card keep its
    change behind Revit's Keep or Discard box and still refused an unproven
    PUBLISH, ADMIN or EXECUTE card. Now a card's status is a label, as in Heron
    for AutoCAD, and nothing is refused for it: what a run may do is the
    padlock's for its risk - Changes, and Publish or Admin, off at every Revit
    start (D-106) - and the add-in decides that, never this.

    A CARD WHOSE FILE COULD NOT BE READ IS STILL REFUSED: that is not a status
    but no card at all - its risk, and so which padlock it needs, is unknown.
    """
    if found is None:
        return ("%s's card could not be read, so Heron cannot tell what it would "
                "do or which padlock it needs, and will not let it change the "
                "model. Nothing was sent to Revit." % what)
    return None


def caller_values(pairs):
    """
    Turn `--set view=Level 1` into what the executor reads.

    THE CALLER'S HALF, TYPED BY A PERSON. A contract may declare a need as
    `source: request` - a view, a category, a name to match, a distance - and
    Revit refuses to guess one, because guessing is how a job runs against the
    wrong thing and reports success. This is how it gets said instead.

    SPLIT ON THE FIRST '=' ONLY. View names contain equals signs about as
    often as they contain anything else, and a name silently truncated at one
    would resolve to nothing with no clue why.

    Sent as {name, value} pairs rather than one object so the add-in reads
    them with the parser `needs` already uses. Everything crosses as text:
    only Revit can turn "Level 1" into a view, and only Revit can tell that
    two views answer to that name.
    """
    values = []
    for pair in pairs:
        if "=" not in pair:
            print("'%s' is not name=value - e.g. --set view=\"Level 1\"" % pair)
            return None
        key, value = pair.split("=", 1)
        key = key.strip()
        if not key:
            print("'%s' has no name before the '='" % pair)
            return None
        values.append({"name": key, "value": value})
    return values


def undeclared_values(values, needs):
    """The typed names this fragment declares no need for, and what it does take.

    Returns (undeclared, takeable) - both lists of names, both possibly empty.

    FRAGMENT-ISSUES ROW 71. Proving `trace-connectivity`, `--set maxSteps=200`
    was passed against `--negative-set maxSteps=0` and both legs came back
    `reached 25`. The fragment declares no `maxSteps` at all, so the value was
    accepted, ignored, and never mentioned - and the fragment looked broken.
    `list-levels --set totallyMadeUpValue=42` runs clean for the same reason.

    IT IS THE MISTYPED-INPUT FAMILY, WHICH THIS REPOSITORY ALREADY KNOWS THE
    COST OF. `tools/generate-jobs.py` exists because six input names were
    mistyped on 2026-09-09, `widthMm` for `width` among them - and that tool
    only protects a GENERATED job file. A hand-run `fragment`, `prove` or
    `validate` takes anything. A mistyped name and an invented one are the same
    event, and both read as a fragment that ignores its input.

    THE CHECK IS HERE AND NOT IN THE ADD-IN BECAUSE THE CONTRACT IS HERE.
    `needs_for` has already read `contract.needs` off disk before anything is
    sent - the client knows every declared name while Revit is still untouched.
    The add-in could not do this as cheaply: it is handed the `needs` block, but
    refusing there would mean a round trip to learn about a typo.

    IT NAMES, IT DOES NOT REFUSE. Row 71's own words are "refusing an
    undeclared caller value, OR NAMING IT, would have turned a confusing run
    into a one-line answer". Naming is the half that cannot break a caller who
    is relying on today's behaviour, and it is enough: the confusing part was
    never the drop, it was the silence.
    """
    declared = set()
    takeable = []
    for need in needs or []:
        name = (need or {}).get("name")
        if not name:
            continue
        declared.add(name)
        # WHAT A PERSON CAN ACTUALLY TYPE. A need filled by an earlier fragment
        # or by the wrapper is not an answer to "what should I have written",
        # so offering it would send somebody to set a value that is not theirs
        # to set.
        if (need or {}).get("source") == "request":
            takeable.append("%s (%s)" % (name, need.get("type") or "?"))

    undeclared = [entry.get("name") for entry in (values or [])
                  if entry and entry.get("name") not in declared]
    return undeclared, takeable


def values_for_chain_needs(values, needs):
    """The typed names this fragment DECLARES as needs it fills from a chain or
    the Revit selection - never from a typed value (row 5b-2004).

    `undeclared_values` names only a value the card declares no need for, so
    PE2's `--set elements=<three ids>` on `report-connectors` - `elements` is
    declared, filled by an earlier step or by what is selected - was dropped
    with no word and the card reported whatever was selected. A need that is
    not `source: request` reads no typed value, whatever its name.

    A NAME ONLY, AND ONLY HERE: `report_undeclared` says it beside the setup
    step that may take it (values_taken_by_setup), because a writing step
    takes a value of its own that the card does not declare - this is for the
    value that IS declared and is still never read."""
    chain = {}
    for need in needs or []:
        name = (need or {}).get("name")
        if name and (need or {}).get("source") != "request":
            chain[name] = need
    return [entry.get("name") for entry in (values or [])
            if entry and entry.get("name") in chain]


def values_taken_by_setup(root, setup, writing):
    """{value name: setup step} for the values a WRITING setup step takes.

    A step at MODIFY or above travels inside the fragment's own request and
    `RevitFragment.RunSetupSteps` binds it from the run's values - so a value
    it declares is used, not dropped, even though the fragment does not
    declare it (row 5b-228). A READ step runs apart, on `--setup-set`, and
    takes none of them; and a read run defers nothing. The first step to
    declare a name is the one named."""
    taken = {}
    if not writing:
        return taken
    for step in (setup or []):
        path = card_path(root, step, "fragment.yaml")
        if fragment_risk(path) not in ("MODIFY", "PUBLISH", "ADMIN"):
            continue
        for need in fragment_needs(path) or []:
            name = (need or {}).get("name")
            if name and (need or {}).get("source") == "request":
                taken.setdefault(name, step)
    return taken


def report_undeclared(fragment, values, needs, taken_by=None):
    """Say so, once, before Revit is touched. Never refuses; returns nothing.

    TAKEN_BY is values_taken_by_setup(): a value a writing setup step takes is
    named with that step rather than called dropped."""
    undeclared, takeable = undeclared_values(values, needs)
    taken_by = taken_by or {}
    # A VALUE FOR A NEED THE CARD FILLS FROM A CHAIN OR THE SELECTION IS NEVER
    # READ, and is said so - unless a writing setup step takes it (row 5b-2004).
    for name in [n for n in values_for_chain_needs(values, needs)
                 if n not in taken_by]:
        print("%-30s IGNORED '%s' - this fragment fills it from an earlier "
              "step or from what is selected in Revit, never from a typed "
              "value (row 5b-2004)" % (fragment, name))
    if not undeclared:
        return
    for name in [n for n in undeclared if n in taken_by]:
        print("%-30s '%s' is not this fragment's - setup step %s takes it"
              % (fragment, name, taken_by[name]))
    undeclared = [n for n in undeclared if n not in taken_by]
    if not undeclared:
        return
    # THE NAME IN THE FIRST COLUMN, because `prove` prints a 30-wide column of
    # fragment names and a warning that did not line up under one would read as
    # being about whichever fragment was last.
    for name in undeclared:
        print("%-30s IGNORED '%s' - not a value this fragment declares, so it "
              "will be dropped" % (fragment, name))
    print("%-30s it takes: %s"
          % ("", ", ".join(takeable) if takeable
             else "no caller values at all"))
    print("%-30s a mistyped name and an invented one look the same here "
          "(FRAGMENT-ISSUES row 71)" % "")


def cmd_fragment(name, values=None, writing=False, apply_it=False, session=None,
                 expect=None, in_document=None):
    """
    Run one fragment's C# against the open model - D-28's executor, reached.

    THE SOURCE IS SENT, NOT A NAME. Revit has no idea where the fragment
    library lives and should not: the add-in would then need a path into
    somebody's repository, and a fragment could be changed under it between
    the check and the run. The client reads the file it just checked and sends
    exactly that text.

    READ BY DEFAULT, AND ONLY FOR WHAT READS. `run_fragment_read` opens no
    transaction, so Revit refuses a change - not always completely: row
    5b-350 is a read run that left an element behind. So a fragment declared
    MODIFY or above is refused without `writing` (`read_path_refusal`), and
    the add-in counts the model around every read it runs.

    `writing` switches to `run_fragment_write`, which is the same executor
    inside a TransactionGroup, and is what lets a fragment at risk: MODIFY run
    at all. It still keeps nothing unless `apply_it` is set: the default runs
    the change for real and rolls it back, which is a record of what happened
    rather than a prediction of what would. With `apply_it`, it is kept as any
    change is, whatever its status (`keep_mode`, D-249); only a card whose
    file could not be read is refused (`unproven_refusal`).

    A PUBLISH OR ADMIN FRAGMENT GOES AS ITS OWN OPERATION when `writing` is
    set - `run_fragment_publish` or `run_fragment_admin`, chosen from its own
    card by `write_operation` - and the add-in refuses it unless the owner's
    switch for that level is on in Revit, with Changes (D-106). Without
    `writing` it is refused here, and the refusal names the switch. Rolling
    back does not unwrite a file: an export sent without `apply_it` has still
    written what it wrote.

    `in_document` NAMES THE MODEL, kept writes included. The add-in honours a
    `document` key on every run (RevitFragment.cs, "THE ACTIVE DOCUMENT IS A
    CHOICE, NOT A LIMIT"); this is the command line saying it the way
    `validate --in` and `prove --in` already do. Without it the run lands on
    whatever window is in front, which is how a family editor two windows
    back could only be reached by patching Bridge.request (2026-10-04).
    """
    # This one needs a pipe. Said here rather than in main(), so that a
    # command line nobody could run anywhere is refused on its own terms
    # first (FRAGMENT-ISSUES row 160).
    if refuse_off_windows():
        return 2

    root = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
    source_path = card_path(root, name, "impl", "any", "fragment.cs")

    if not os.path.isfile(source_path):
        print("No fragment called '%s' - looked for %s" % (name, source_path))
        return 2

    # WHAT IT IS ALLOWED TO BE, before anything is read or sent. A PUBLISH
    # or ADMIN fragment passes only on the write path, where it goes as its
    # own operation and the add-in decides by the owner's switch (D-106).
    refusal = risk_refusal(root, name, switched=writing)
    if refusal is None and not writing:
        refusal = read_path_refusal(root, name)
    if refusal is not None:
        print(refusal)
        return 2

    # AND HOW WHAT IT DOES IS KEPT - D-249: as any change is, whatever its
    # status. Only with --apply: without it the run is rolled back. Only a card
    # whose file could not be read is refused here, nothing sent. This is the
    # road a tool fixed in its own working copy takes to the job in front: that
    # copy's command line reads that copy's card and code.
    kept_as = None
    if writing and apply_it:
        found = proof_of(name)
        kept_as = keep_mode(found)
        refusal = unproven_refusal(name, found)
        if refusal is not None:
            print(refusal)
            print(after_apply_refusal(root, name))
            return 2

    # WHICH OPERATION, from the fragment's own card - never from the request.
    operation = write_operation(root, name) if writing else "run_fragment_read"
    if operation is None:
        print("%s does not say what risk it carries in a form Heron can read, so it "
              "will not be run. Nothing was sent to Revit." % name)
        return 2

    with io.open(source_path, "r", encoding="utf-8") as fh:
        source = fh.read()

    # The contract travels with the source - see needs_for.
    needs = needs_for(root, name)
    if needs is None:
        return 2

    # BEFORE REVIT IS TOUCHED. The contract is already read, so a typed name
    # this fragment does not declare can be named here rather than dropped in
    # silence eleven seconds later (row 71).
    report_undeclared(name, values, needs)

    live, starting, _, mismatched = discover()
    if not live and starting:
        print("Revit is still starting - its bridge is not answering yet. Try again shortly.")
        report_mismatched(mismatched)
        return 1
    if not live:
        print("No Revit is connected. Press Heron on the ribbon to connect first.")
        report_mismatched(mismatched)
        return 1

    # ONE SESSION, CHOSEN. This used to loop over every connected Revit, so a
    # single --apply reached two models and only the last line was read.
    live, refusal = only_session(live, session)
    if refusal is not None:
        print(refusal)
        return 2

    # A RELEASE THE CARD LEAVES OUT IS REFUSED HERE TOO, before a compile is
    # spent - row 5b-2218. `validate` and batch-prove asked this since row
    # 5b-1403; this command did not, so `attach-walls` (2025 on) went to Revit
    # 2024 on 2026-12-09 and came back `compile_failed`, which its card had
    # already said. The same rule, called, never copied.
    for bridge in live:
        refusal = excluded_release_refusal(root, name, bridge.revit_version)
        if refusal:
            for each in live:
                each.close()
            print(refusal)
            return 2

    failures = 0
    for bridge in live:
        # RESET UNLESS THE CALLER SAID WHAT IT EXPECTS.
        #
        # Reset is right by default and the add-in's own comment says why:
        # otherwise a fragment run an hour later binds "elements collected by
        # something nobody remembers running". `--expect-from` is how a caller
        # says it DOES remember - it names the producer, the add-in checks the
        # carried values were left by that fragment before binding anything,
        # and refuses if they were not. Sending both would clear the values the
        # expectation is about, which the add-in refuses by name rather than
        # reporting as an empty chain. docs/36.
        args = {"name": name, "source": source, "needs": needs}
        if expect:
            args["expectChain"] = expect
        else:
            args["chain"] = "reset"
        if values:
            args["values"] = values
        if in_document:
            args["document"] = in_document
        # A STRING, because Heron's own JSON reader reads strings and nothing
        # else - the same reason a distance crosses as one. See ReadDistance.
        # "true" whatever the card's status (D-249, keep_mode).
        if writing and apply_it:
            args["apply"] = kept_as

        # NOT SAFE TO ASK TWICE when it consumes the chain - the first run
        # replaces it, so a resend is refused on the expectation that run
        # satisfied (the A20 run, 2026-10-01) - nor when it keeps a change,
        # which request()'s own docstring already says MUST pass False.
        # A RUN THAT KEEPS MAY BE ASKED ABOUT IN REVIT (D-126), so it waits for
        # the modeller's answer too - see fragment_timeout. So does a card
        # that waits for the modeller's click (Q-86): the longer of the two.
        waited = max(heron_config.fragment_timeout(keeping=writing and apply_it),
                     heron_config.fragment_timeout(waiting=waits_for_modeller(needs)))
        reply = bridge.request(operation, op_args=args,
                               response_timeout=waited,
                               idempotent=not (expect or (writing and apply_it)))

        if reply is None:
            print("No reply from Revit %s (session %s)." % (bridge.revit_version, bridge.pid))
            failures += 1
            continue

        if not reply.get("ok"):
            # A compile failure or a throw is a FINDING, not a crash. It is
            # the most useful thing this whole path produces on the day a
            # fragment is wrong, so it is printed in full.
            print("%s  [%s]" % (name, reply.get("error")))
            print("    %s" % reply.get("message"))
            failures += 1
            continue

        print("%s - ran on Revit %s (session %s)" % (name, bridge.revit_version, bridge.pid))

        # WHICH MODEL IT LANDED ON, said every time. A kept write is only
        # checkable if the line above it names the document it changed, and
        # with --in that is a model nobody is looking at.
        print("    document: %s" % (reply.get("document") or "(unnamed)"))
        if reply.get("wasActiveDocument") is False:
            print("    NOT the document on screen - reached by name.")

        # WHETHER THE MODEL WAS LEFT CHANGED. A rolled-back write and a kept
        # one report identical counts, because the fragment did the work in
        # both cases. Printing it first means it cannot be missed under a list
        # of results that look the same either way.
        verdict = reply.get("verdict")
        if verdict:
            # THE LABEL IS READ FROM `rolledBack`, NOT FROM `applied`.
            #
            # It used to be `"APPLIED" if applied else "ROLLED BACK"`, and a
            # FAILED rollback is not applied - so the header read ROLLED BACK
            # directly above the sentence "THE ROLLBACK DID NOT REPORT SUCCESS
            # ... THE MODEL MAY STILL HOLD THIS CHANGE". The headline said the
            # model was safe and the small print said it might not be.
            #
            # That is the same shape as the defect this line exists to prevent:
            # the comment above says a rolled-back write and a kept one report
            # identical counts, so the label was put first where it could not
            # be missed - and then the label itself could not tell them apart.
            # Three rollbacks failed before anybody noticed; a reader scanning
            # headers would have been told each time that nothing was kept.
            #
            # Found 2026-09-12 while reading this path before running A16.
            if reply.get("applied"):
                state = "APPLIED"
            elif reply.get("ranOutsideTheModel"):
                # D-192: no group was open, so nothing was rolled back - the
                # model was counted unchanged, and what it did outside stands.
                state = "RAN OUTSIDE THE MODEL"
            elif reply.get("rolledBack"):
                state = "ROLLED BACK"
            else:
                state = "NOT ROLLED BACK"
            # Row 5b-1992: a preview that deletes says the Delete box is coming.
            if reply.get("deleteAheadSays"):
                print("    AHEAD  %s" % reply.get("deleteAheadSays"))
            # D-142: the delete box was asked first, and what the modeller chose.
            if reply.get("deleteAsking"):
                print("    %s  %s" % ("ASKED" if reply.get("deleteAsked") is not False
                                      else "NOT ASKED", reply.get("deleteAsking")))
            print("    %s  %s" % (state, verdict))
            outward = outward_not_taken_back(name, operation, reply)
            if outward:
                print("    %s" % outward)

        # D-171: A SAVE ASKED FOR WITH THE RUN IS MADE ON A PREVIEW TOO, and is
        # not rolled back - so it is printed under the verdict, and ROLLED BACK
        # is never read as "nothing changed on disk". The add-in's own words.
        print_save(reply)

        provides = reply.get("provides") or {}
        if not provides:
            print("    left nothing behind")
        # Code, and the card's own constants, are named once and not printed -
        # the chat's rule, asked of the chat's own function (row 5b-2153).
        code, fixed = unprinted_names(root, name, source, reply)
        for key in sorted(provides):
            if str(key) in code or str(key) in fixed:
                continue
            print("    %-22s %s" % (key, provides[key]))
            print_items(key, reply)
        for line in unprinted_lines(code, fixed):
            print("    %s" % line)

    for bridge in live:
        bridge.release()
        bridge.close()
    return 1 if failures else 0


def save_sentence(reply):
    """What the save after the group did, as one line - or None when the run
    asked for none (Q-69, D-171). SAVED or NOT SAVED, then the add-in's own
    sentence, which says whether the change itself was kept or rolled back."""
    save = reply.get("save") if isinstance(reply, dict) else None
    if not isinstance(save, dict):
        return None
    return "%s  %s" % ("SAVED" if save.get("done") is True else "NOT SAVED",
                       save.get("said") or "Revit's Heron did not say more")


# A PUBLISH JOB'S OUTWARD WORK IS NOT TAKEN BACK BY A ROLLBACK (FRAGMENT-ISSUES
# 5b-1063). `fragment save-document --write --set closeWindow=true` on Revit
# 2024, 2026-10-17, closed the window and printed the add-in's rollback verdict
# "NOTHING WAS KEPT ... Send it again with apply to keep it" - true of the
# transaction group, and wrong of the job: the window was closed, and sending
# it again with --apply would ask to close a window already closed. The
# add-in's sentence is its own and stays; this line, under it, says what a
# rollback cannot take back. Only for a run sent as `run_fragment_publish`
# without --apply that the add-in did not keep.
#
# AND ONLY FOR AN ADD-IN THAT DOES NOT SAY IT ITSELF (row 5b-1594, the owner's
# "yes" on 2026-11-19). Since 2026-11-20 the add-in's verdict for a Publish, an
# Admin or a no-transaction run sent without apply says "A ROLLBACK CANNOT TAKE
# ALL OF THIS BACK" instead of "NOTHING WAS KEPT", and sends `outsideStands`
# beside it - so a reply carrying that field already says what stands, for all
# three, and this line would only say it twice. An add-in from before still
# gets it, for a Publish run as before.
OUTWARD_NOT_TAKEN_BACK = (
    "NOT TAKEN BACK  '%s' is a Publish job: what it did outside the model - a file "
    "written, a document saved, a window closed - still stands; the rollback took back "
    "only what it changed inside the model. Read the results above for what it did, and "
    "do not send it again with --apply to keep it: that would do the outward part a "
    "second time.")


def outward_not_taken_back(name, operation, reply):
    """The line saying a Publish run's outward work stands, or None - None as
    well when the add-in's own verdict said it (`outsideStands`, row 5b-1594)."""
    if operation != "run_fragment_publish" or not isinstance(reply, dict):
        return None
    if reply.get("applied") or "outsideStands" in reply:
        return None
    return OUTWARD_NOT_TAKEN_BACK % name


def close_sentence(reply):
    """What the close after the run did, as one line - or None when the run
    asked for none (D-230). CLOSED or NOT CLOSED, then the add-in's own
    sentence, which says what the modeller pressed in Revit's box."""
    close = reply.get("close") if isinstance(reply, dict) else None
    if not isinstance(close, dict):
        return None
    return "%s  %s" % ("CLOSED" if close.get("closed") is True else "NOT CLOSED",
                       close.get("said") or "Revit's Heron did not say more")


def print_save(reply):
    """`save_sentence`, printed under a verdict when there is one - and the
    close after the run's, D-230, when the run asked for one."""
    said = save_sentence(reply)
    if said:
        print("    %s" % said)
    closed = close_sentence(reply)
    if closed:
        print("    %s" % closed)


def unprinted_names(root, name, source, reply):
    """
    Which of what a fragment left the `fragment` command names and does not
    print, as `(code, fixed)` - asked of `heron_fragment_values._provides_lines`
    with `unprinted=True`, the chat's own formatter, so both hide the same names
    (FRAGMENT-ISSUES 5b-2153). Until 2026-12-03 this command printed every
    value - ``probe Func`2``, ``invariant CultureInfo``, ``askedForms HashSet`1``
    - between the results a prover copies, which rows 5b-407 and 5b-2113 had
    taken out of the chat only.

    ASKED, NOT WRITTEN TWICE. That file imports nothing outside the standard
    library, so this client stays stdlib only; it is imported HERE, the way
    `proof_of` imports, and a machine without it gets `([], [])` - every value
    printed, as before. Nothing is ever hidden that the chat would print.
    """
    server = os.path.join(root, "mcp", "server")
    if server not in sys.path:
        sys.path.insert(0, server)
    try:
        import heron_fragment_values
    except ImportError:
        return [], []
    card = card_path(root, name, "fragment.yaml")
    return heron_fragment_values._provides_lines(
        reply.get("provides") or {}, reply.get("providesEntries"),
        reply.get("providesItems"), heron_fragment_values._card_constants(source, card),
        unprinted=True)


def unprinted_lines(code, fixed):
    """The NOT PRINTED lines for `unprinted_names`' answer - the chat's words."""
    lines = []
    if code:
        lines.append("NOT PRINTED, holding code rather than data: %s." % ", ".join(code))
    if fixed:
        lines.append("NOT PRINTED, set once in the card's script and never changed: %s."
                     % ", ".join(fixed))
    return lines


def print_items(name, reply):
    """
    A list of sentences in full, under its "N item(s) [a, b, c, ...]" line -
    where the add-in sent it whole as `providesItems` (FRAGMENT-ISSUES 5b-1467,
    2026-11-07). The summary cuts each item at 60 characters; a proof read on
    this command line needs the sentence itself.
    """
    items = reply.get("providesItems")
    whole = items.get(str(name)) if isinstance(items, dict) else None
    if not isinstance(whole, dict):
        return
    for number in whole:
        print("        %s. %s" % (number, whole[number]))


# ---- D-119 / D-120: a DRAFT's ONE run on the live model ------------------
#
# The run goes as `run_fragment_write` with `"apply": "ask"`. The add-in runs
# it for real inside one TransactionGroup, redraws the view, and a box in Revit
# asks the modeller to keep it or discard it. Nothing on this side can answer
# that box, and nothing here tries to.
#
# WHERE THE RUN IS WRITTEN DOWN: brain/proof-drafts/runs/<fragment>.once.json,
# kept or not. A KEPT one is what `validate --kept` puts in a proof's positive
# place (D-120); a discarded one is evidence that the box works and of nothing
# else.

ONCE_SUFFIX = ".once.json"


def source_hash(text):
    """The hash of the C# a run SENT, so a record names the code that ran.

    sha256 over the text as read in text mode - universal newlines, so a CRLF
    checkout and an LF one hash alike - cut to sixteen characters like the
    fingerprint. `heron_validate.source_hash` gives the same answer for the same
    file, and tests/test_try_once.py holds the two together: this client is
    stdlib only and cannot import the brain, so the rule is written twice.
    """
    return hashlib.sha256(text.encode("utf-8")).hexdigest()[:16]


def once_record_path(root, name):
    """Where a fragment's one run on the live model is recorded."""
    return os.path.join(root, "brain", "proof-drafts", "runs", name + ONCE_SUFFIX)


def fragment_status(path):
    """The `heron-status:` a fragment declares, or None. Read the way `risk:` is."""
    try:
        with io.open(path, "r", encoding="utf-8") as fh:
            for line in fh:
                if line.startswith("heron-status:"):
                    return line.split(":", 1)[1].strip().strip("\"'")
    except (OSError, UnicodeDecodeError):
        return None
    return None


def read_once_record(path):
    """The once record at `path`, or None when there is none or it cannot be read."""
    if not os.path.isfile(path):
        return None
    try:
        with io.open(path, "r", encoding="utf-8") as fh:
            return json.load(fh)
    except (OSError, ValueError):
        return None


def _said_something(value):
    """True for a fragment value that says something - not None, "", "(null)"."""
    if value is None:
        return False
    text = str(value).strip()
    return text not in ("", "(null)", "null", "None")


def once_wrote_nothing(record):
    """
    True when a once record is a run the fragment REFUSED and that changed
    nothing - row 5b-2129. Such a run used no change: running the same
    version again cannot make a change twice, so it does not use up the one
    run. Both have to hold: the card's own `refused` says something, and the
    add-in's element counts, where the record carries them, are all zero. A
    record written before the counts were kept is judged on the refusal alone
    - every card that declares `refused` writes nothing when it fills it
    (ALL OR NOTHING), and the add-in's counts are read whenever they exist.
    """
    if not isinstance(record, dict):
        return False
    if "wrote_nothing" in record:
        return record.get("wrote_nothing") is True
    phase = record.get("phase") or {}
    provides = phase.get("provides") or {}
    if not _said_something(provides.get("refused")):
        return False
    counts = record.get("elements_changed")
    return counts is None or counts == 0


def share_chat_lease(root, environ=None):
    """
    Make this command one person with the chat that called it, for the Revit
    lease - row 5b-1483, the owner's answer on issue #927 (D-225). Returns
    True when the lease is the chat's own (so this command must not hand it
    back), False when this command holds a lease of its own.

    THE LEASE IS PER PERSON (D-22) and the chat's MCP server is that person
    by `.mcp.json`'s HERON_CLIENT_ID. A command run from the chat's own shell
    did not inherit it, so it was a stranger with a random id, and the chat's
    lease - renewed by every call the chat made, `revit_release` included -
    refused it `session_in_use` four times in a row on 2026-11-08. Neither
    `revit_release` nor **Free this model** ended that lease: both free the
    MODEL hold, which the owner keeps exactly as it is.

    HERON_CLIENT_ID already set wins, as everywhere. Otherwise the Heron
    folder's `.mcp.json` names the chat's person - the file the MCP server is
    started from (heron_command_run reads it the same way). None found: the
    process keeps its own id, and its own lease, as before.

    THE MODEL HOLD IS NOT SHARED (D-141): it stays this command's own
    conversation, so the chat's carried chain is never reset by the run and
    the chat's holds are never handed back by it. A model the chat holds is
    freed by `revit_release` or Free this model, unchanged.
    """
    global CLIENT_ID
    env = os.environ if environ is None else environ
    if (env.get("HERON_CLIENT_ID") or "").strip():
        return True
    try:
        with io.open(os.path.join(root, ".mcp.json"), "r", encoding="utf-8") as fh:
            config = json.load(fh)
        named = (config.get("mcpServers", {}).get("heron", {})
                 .get("env", {}).get("HERON_CLIENT_ID"))
    except (OSError, ValueError, AttributeError):
        return False
    if not (isinstance(named, str) and named.strip()):
        return False
    CLIENT_ID = named.strip()
    return True


def cmd_try_once(name, values=None, session=None, in_document=None):
    """
    Run a DRAFT fragment ONCE on the model in front, and let the modeller
    keep it or discard it in Revit (D-119).

    WHAT IT REFUSES, BEFORE REVIT IS TOUCHED
      * anything but risk MODIFY - a read needs no box, and an EXECUTE change
        to the session is not put back by Discard
      * anything but DRAFT - a proven fragment has nothing to try
      * a version that already ran once and was KEPT - again would make the
        change twice. A discarded run left nothing, so it may be asked again

    WHAT THE ADD-IN REFUSES, BEFORE ANYTHING RUNS
      a model that is not in front, and anything sent as an export or a
      project setup change. Never a model for being unsaved: no run of any
      tool waits for a save (D-250).

    `in_document` NAMES the model rather than choosing it: the add-in still
    refuses unless that model is the one in front, because the modeller has to
    see what the run did.

    WHO MAY START IT is D-122: the agent that wrote the fragment, once per
    version, only when the modeller asks. That is a rule on the agent; the box
    is the gate this code enforces.
    """
    if refuse_off_windows():
        return 2

    root = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
    folder = card_path(root, name)
    source_path = os.path.join(folder, "impl", "any", "fragment.cs")
    card = os.path.join(folder, "fragment.yaml")
    if not os.path.isfile(source_path):
        print("No fragment called '%s' - looked for %s" % (name, source_path))
        return 2

    risk = fragment_risk(card)
    if risk != ONCE_RISK:
        print("%s is declared risk: %s, and only a MODIFY fragment is tried this way. "
              "A read changes nothing and needs no Keep or Discard; a session change "
              "or an export is not put back by Discard. Nothing was sent to Revit."
              % (name, risk))
        return 2

    status = fragment_status(card)
    if status != "DRAFT":
        print("%s is %s, not DRAFT. A tool that has been proved has nothing to try - "
              "it runs through revit_change like any other. Nothing was sent to Revit."
              % (name, status))
        return 2

    with io.open(source_path, "r", encoding="utf-8") as fh:
        source = fh.read()
    version = source_hash(source)

    # ONCE PER VERSION, AND "ONCE" MEANS ONCE KEPT. A second kept run of the
    # same code would make the same change twice. A run the card REFUSED,
    # that changed nothing, made no change to make twice - it does not use up
    # the one run (row 5b-2129: one typed "600 mm" for "600" did, 2026-12-02).
    record_path = once_record_path(root, name)
    earlier = read_once_record(record_path)
    if (earlier and earlier.get("source_hash") == version and earlier.get("kept") is True
            and not once_wrote_nothing(earlier)):
        print("This version of %s already ran once and was KEPT, on %s in %s."
              % (name, earlier.get("date"), earlier.get("model")))
        print("Running it again would make the change twice. Its next step is the")
        print("negative case, rolled back - D-120:")
        print("  python mcp/client/heron_bridge_client.py validate %s --write --kept ..."
              % name)
        print("Nothing was sent to Revit.")
        return 2

    needs = needs_for(root, name)
    if needs is None:
        return 2
    report_undeclared(name, values, needs)

    # THE CALLING CHAT'S LEASE, NOT A LEASE OF ITS OWN - row 5b-1483, D-225.
    shared = share_chat_lease(root)

    live, starting, _, mismatched = discover()
    if not live and starting:
        print("Revit is still starting - its bridge is not answering yet. Try again shortly.")
        report_mismatched(mismatched)
        return 1
    if not live:
        print("No Revit is connected. Press Heron on the ribbon to connect first.")
        report_mismatched(mismatched)
        return 1

    live, refusal = only_session(live, session)
    if refusal is not None:
        print(refusal)
        return 2
    bridge = live[0]
    for other in live[1:]:
        other.close()

    args = {"name": name, "source": source, "needs": needs, "chain": "reset",
            "apply": "ask"}
    if values:
        args["values"] = values
    if in_document:
        args["document"] = in_document

    print("Running %s once on the model in front of Revit %s (session %s)."
          % (name, bridge.revit_version, bridge.pid))
    print("When it is done Revit shows the result and asks Keep or Discard, and")
    print("nothing stays unless the modeller presses Keep - unless the owner's Ask to")
    print("Delete switch is off in that Revit, when it is kept with no box (D-197).")

    # NEVER SENT TWICE: if the modeller pressed Keep, a resend would keep it
    # again. And the wait covers the person as well as the work.
    reply = bridge.request("run_fragment_write", op_args=args,
                           response_timeout=heron_config.try_once_timeout(),
                           idempotent=False)
    revit_version, pid = bridge.revit_version, bridge.pid
    built_on = built_on_of(bridge)
    # HANDS BACK ONLY WHAT IT TOOK, the rule cmd_stop keeps: the chat's own
    # lease is the chat's, mid-job, and the chat's next call would renew it.
    if not shared:
        bridge.release()
    bridge.close()

    if reply is None:
        print("No answer from Revit. If the Keep or Discard box is still open there,")
        print("what the modeller presses stands - Discard puts the model back. This")
        print("run is not recorded. Do not ask again while the box is open.")
        return 1

    if not reply.get("ok"):
        print("%s  [%s]" % (name, reply.get("error")))
        print("    %s" % reply.get("message"))
        return 1

    # D-197: ASK TO DELETE IS OFF IN THAT REVIT - the run was kept with no box,
    # and nobody looked at it. Said, and recorded as exactly that: the record's
    # positive phase says the modeller was NOT asked, so it is never read as a
    # person's Keep (D-119). Whether it counts towards a proof is the signer's.
    unasked = reply.get("asked") is not True and reply.get("askSkipped") == "askToDeleteOff"

    # AN ADD-IN OLDER THAN THE BOX reads "ask" as "not true" - so it ran the
    # change and ROLLED IT BACK, the D-55 preview, and asked nobody. That is
    # safe, and it is not a try-once run, so it is said and not recorded.
    if reply.get("asked") is not True and not unasked:
        print("This Revit's Heron add-in is older than the Keep or Discard box. It ran")
        print("the change as a preview and rolled it back - %s"
              % (reply.get("verdict") or "no verdict was sent"))
        print("Nothing was kept and nothing is recorded. Deploy the current add-in,")
        print("restart Revit, and ask again.")
        return 1

    answer = reply.get("modellerAnswer")
    kept = reply.get("kept") is True and reply.get("applied") is True
    today = time.strftime("%Y-%m-%d")

    if unasked:
        told = ("run ONCE on the live model on %s with NO Keep or Discard box - the owner's "
                "Ask to Delete switch was off in Revit (D-197) - so NOBODY LOOKED at the "
                "result in Revit; %s" % (today, "nothing was kept" if not kept
                                         else "Revit kept it as one undo step"
                                         if on_undo_list(reply) else "Revit kept it"))
    elif kept:
        told = ("run ONCE on the live model through the Keep or Discard box in Revit "
                "(D-119) on %s; the modeller saw the result in Revit and pressed Keep, "
                "and Revit kept it%s" % (today, " as one undo step" if on_undo_list(reply) else ""))
    elif answer == "discard":
        told = ("run ONCE on the live model through the Keep or Discard box in Revit "
                "(D-119) on %s; the modeller pressed Discard" % today)
    elif answer == "not_shown":
        # Row 5b-1991: the box never appeared, so nobody chose anything.
        told = ("run ONCE on the live model on %s, but the Keep or Discard box could NOT "
                "be shown in Revit, so the modeller was not asked and nothing was kept"
                % today)
    else:
        told = ("run ONCE on the live model through the Keep or Discard box in Revit "
                "(D-119) on %s; the modeller closed the box, which discards" % today)
    if not kept:
        told += (" and Revit reported the group ROLLED BACK" if reply.get("rolledBack")
                 else " and the rollback DID NOT REPORT SUCCESS - check the model")
    if reply.get("viewRefreshed") is False:
        told += " - the view could NOT be redrawn before the box opened"

    # WHAT THE ADD-IN COUNTED, kept on the record so a refusal that changed
    # nothing can be told from one that did (row 5b-2129). None when this
    # add-in sends no counts.
    counted = [reply.get(key) for key in
               ("elementsAdded", "elementsModified", "elementsDeleted")]
    elements_changed = (sum(int(c) for c in counted)
                        if all(isinstance(c, (int, float)) for c in counted) else None)
    wrote_nothing = once_wrote_nothing({
        "phase": {"provides": reply.get("provides") or {}},
        "elements_changed": elements_changed})

    record = {
        "run_record": "brain/proof-drafts/runs/%s%s" % (name, ONCE_SUFFIX),
        "kind": "try-once",
        "elements_changed": elements_changed,
        "wrote_nothing": wrote_nothing,
        "fragment": name,
        "date": today,
        "model": "%s, Revit %s, session %s" % (reply.get("document"), revit_version, pid),
        # Which add-in ran it, on which build of Revit - carried into the
        # proof by `heron_validate.py draft`, as the record's other fields are.
        "built_on": built_on,
        "source_hash": version,
        "kept": kept,
        "answer": answer,
        # D-197: false when Ask to Delete was off and no box came up - the run
        # was kept without anybody seeing it, and the record says so.
        "asked": not unasked,
        "rolled_back": reply.get("rolledBack"),
        "view_refreshed": reply.get("viewRefreshed"),
        "verdict": reply.get("verdict"),
        "phase": {
            "phase": "positive",
            "ok": True,
            "kept": kept,
            "source_hash": version,
            "provides": reply.get("provides") or {},
            "providesItems": reply.get("providesItems") or {},
            "bound": reply.get("bound"),
            "document": reply.get("document"),
            "arranged": told,
        },
    }
    folder = os.path.dirname(record_path)
    if not os.path.isdir(folder):
        os.makedirs(folder)
    with io.open(record_path, "w", encoding="utf-8") as fh:
        fh.write(json.dumps(record, indent=2, sort_keys=True))

    print("")
    print("    %s  %s" % ("KEPT" if kept else "DISCARDED", reply.get("asking") or ""))
    print("    document: %s" % (reply.get("document") or "(unnamed)"))
    provides = reply.get("provides") or {}
    # Code, and the card's own constants, are named once and not printed - the
    # `fragment` command's rule (row 5b-2159). The record above keeps them all.
    code, fixed = unprinted_names(root, name, source, reply)
    for key in sorted(provides):
        if str(key) in code or str(key) in fixed:
            continue
        print("    %-22s %s" % (key, provides[key]))
        print_items(key, reply)
    for line in unprinted_lines(code, fixed):
        print("    %s" % line)
    print("")
    print("Recorded %s" % record_path)
    if kept and wrote_nothing:
        print("THE TOOL REFUSED AND CHANGED NOTHING, so this run did not use up the one")
        print("run of this version (row 5b-2129). Put right what the refusal names and")
        print("ask for it again with try-once.")
    elif kept and unasked:
        print("NOBODY WAS ASKED: Ask to Delete is off in that Revit, so the run was kept")
        if on_undo_list(reply):
            print("without the Keep or Discard box. Look at it in Revit now - Ctrl+Z takes it")
            print("back as one step.")
        else:
            print("without the Keep or Discard box. Look at it in Revit now. The reply does not")
            print("show anything on Revit's undo list, so do not press Ctrl+Z for it unseen.")
        print("It is still DRAFT; whether this run counts as its proof's")
        print("positive case is the signer's call. The negative case is its own run:")
        print("  python mcp/client/heron_bridge_client.py validate %s --write --kept ..."
              % name)
    elif kept:
        print("It is still DRAFT. The kept run is the positive case of its proof")
        print("(D-120); the negative case is its own run, rolled back:")
        print("  python mcp/client/heron_bridge_client.py validate %s --write --kept ..."
              % name)
    else:
        print("Nothing was kept. It may be asked for again - with a view that shows")
        print("the change, or after the tool has been corrected.")
    return 0


def cmd_prove(names, in_document=None, values=None, session=None, keep_going=False,
              keep_chain=False):
    """
    Run several fragments against the open model in ONE process.

    A RUN IS A PLAN, AND A PLAN STOPS AT THE STEP THAT FAILED (row 148). The
    first fragment opens a chain and the rest continue it, so a step after a
    failure answers from whatever was left before it. Measured 2026-09-19 on
    the count-elements skill's plan: the filter refused, and count-elements
    ran anyway and answered `count 1` - a floor left selected by an earlier
    probe. So the steps after a failed one, or one with no reply, are not sent:
    each is named NOT RUN with the step that stopped it, and the run exits 1.
    `keep_going` (`--keep-going`) sends them anyway, for a batch of fragments
    that hand nothing on, and each says it ran after a step that failed.

    A SECOND SET IS NEVER FILLED FROM THE FIRST UNLESS `keep_chain` - row
    129, the owner's answer on issue #1103 (2026-12-03): make the hand run as
    strict as the batch. A step that takes two sets of elements the chain
    would fill from one (`targets` with `binds: elements`) is sent with the
    chain reset, exactly as `validate` sends the card under test, so it binds
    from the selection or is refused `needs_unbound` - "nobody was asked",
    never a false "nothing found" (D-30). `--keep-chain` keeps the chain for
    it, as `validate --keep-chain` does, and the binding note says the second
    set was filled from the first. A hand success then predicts a batch one.

    ONE PROCESS, ONE LEASE, MANY FRAGMENTS - and that is the whole point.
    The lease identifies a CHAT, and a command line that exits after each
    command leaves one orphaned for five minutes, so the second command is
    always refused. Proving twenty fragments one command at a time is a
    hundred minutes of waiting for nothing.

    IT ALSO KEEPS THE ANSWERS COMPARABLE. Every fragment here reads the same
    model in the same state, in one sitting - so a number that disagrees with
    another is a real disagreement rather than something that changed in
    between.
    """
    # This one needs a pipe. Said here rather than in main(), so that a
    # command line nobody could run anywhere is refused on its own terms
    # first (FRAGMENT-ISSUES row 160).
    if refuse_off_windows():
        return 2

    root = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))

    sources = []
    for name in names:
        path = card_path(root, name, "impl", "any", "fragment.cs")
        if not os.path.isfile(path):
            print("No fragment called '%s'" % name)
            return 2

        # WHAT IT IS ALLOWED TO BE. Refused before it is read, so a batch that
        # names one cannot send it and then discover the problem. Every run
        # here is a read, so a MODIFY fragment is refused too (row 5b-350).
        refusal = risk_refusal(root, name) or read_path_refusal(root, name)
        if refusal is not None:
            print(refusal)
            return 2
        with io.open(path, "r", encoding="utf-8") as fh:
            source = fh.read()

        # THE CONTRACT GOES WITH THE SOURCE. A fragment is a snippet that
        # assumes names are in scope (D-29), and only its contract says which.
        # Revit has never seen fragment.yaml, so what the executor can put in
        # scope is exactly what is sent here.
        needs = needs_for(root, name)
        if needs is None:
            return 2

        # ONE `--set` BLOCK SERVES EVERY FRAGMENT IN A `prove` RUN, so a value
        # meant for the third is undeclared by the first two and that is not a
        # mistake. It is still said, once per fragment, because the alternative
        # is silence on the run where it IS a typo.
        report_undeclared(name, values, needs)

        sources.append((name, source, needs))

    live, starting, _, mismatched = discover()
    if not live and starting:
        print("Revit is still starting - its bridge is not answering yet. Try again shortly.")
        report_mismatched(mismatched)
        return 1
    if not live:
        print("No Revit is connected. Press Heron on the ribbon to connect first.")
        report_mismatched(mismatched)
        return 1

    chosen, refusal = only_session(live, session)
    if refusal is not None:
        # Close the bridges we opened before walking away from them.
        for b in live:
            b.close()
        print(refusal)
        return 2
    live = chosen

    bridge = live[0]
    for other in live[1:]:
        other.close()

    print("Revit %s, session %s - %d fragment(s)" % (
        bridge.revit_version, bridge.pid, len(sources)))
    print("")

    # The model every answer below came from, printed ONCE at the top rather
    # than on every line. A proving run that does not say which model it read
    # proves nothing about that model.
    # WHICH MODEL IS IN FRONT, before anything runs. count_elements always
    # describes the ACTIVE document and takes no target, so when a fragment is
    # aimed elsewhere with --in the two lines differ - and that difference is
    # exactly what was missing when a run intended for one model came back
    # reading another.
    opening = bridge.request("count_elements")
    if opening is None:
        # NO ANSWER IS NOT A MODEL. This branch used to be missing, so a Revit
        # that did not reply fell through to the step loop with no named
        # model - where `plan` and `validate` already refused (row 5b-2101).
        print("Could not identify the active model: Revit did not answer at all.")
        print("Refusing to prove anything against a model that will not name itself.")
        bridge.close()
        return 1
    if opening.get("ok"):
        print("active: %s%s" % (opening.get("document"),
                                "  (unsaved changes)" if opening.get("unsaved") else ""))
        if opening.get("documentPath"):
            print("path:   %s" % opening.get("documentPath"))
        print("size:   %s elements" % "{:,}".format(opening.get("count", 0)))
        print("")
    else:
        print("could not identify the active model: %s"
              % (opening.get("message") or opening.get("error")))
        print("Refusing to prove anything against a model that will not name itself.")
        bridge.close()
        return 1

    named_document = None

    failures = 0
    not_run = 0
    stopped_by = None
    for index, (name, source, needs) in enumerate(sources):
        if stopped_by is not None and not keep_going:
            print("%-30s NOT RUN - %s failed before it, so this step would answer "
                  "from what was left before that step, not from it"
                  % (name, stopped_by))
            not_run += 1
            continue
        if stopped_by is not None:
            print("%-30s runs after a step that failed (%s) - --keep-going: it "
                  "answers from what was left before that step" % (name, stopped_by))
        args = {"name": name, "source": source, "needs": needs}
        if values:
            args["values"] = values

        # THE FIRST FRAGMENT OPENS A CHAIN; the rest continue it. Revit holds
        # what each one leaves behind so the next can consume it - a filter's
        # `provides` feeding an action's `needs`, which is D-29's whole design
        # and cannot live on this side because a client cannot hold a Revit
        # Element across a wire. Saying "reset" here is what stops a later
        # batch inheriting values from an earlier one.
        if index == 0:
            args["chain"] = "reset"
        elif not keep_chain and sets_from_one(needs):
            # ROW 129: AS STRICT AS `validate`. Kept, the chain would fill
            # every one of these sets from the one set the step before left,
            # and the batch refuses the same chain unless `keep-chain` is set.
            args["chain"] = "reset"
            print("%-30s chain reset first: it takes %s, and prove fills them from one set "
                  "only with --keep-chain, as validate does (row 129)"
                  % (name, " and ".join("'%s'" % n for n in sets_from_one(needs))))

        if in_document:
            args["document"] = in_document

        reply = bridge.request("run_fragment_read",
                               op_args=args,
                               response_timeout=heron_config.fragment_timeout(
                                   waiting=waits_for_modeller(needs)))

        if reply is None:
            print("%-30s NO REPLY" % name)
            failures += 1
            stopped_by = stopped_by or name
            continue

        if not reply.get("ok"):
            # A compile failure or a throw is the most useful thing this whole
            # path produces on the day a fragment is wrong. Printed in full.
            print("%-30s %s" % (name, reply.get("error")))
            print("%s %s" % (" " * 30, reply.get("message")))
            failures += 1
            stopped_by = stopped_by or name
            continue

        if named_document is None:
            named_document = reply.get("document") or "(unnamed)"
            print("read:   %s   active view: %s" % (
                named_document, reply.get("activeView") or "(none)"))
            if reply.get("wasActiveDocument") is False:
                # Everything below is TRUE of a model nobody is looking at, and
                # anything about a selection or an active view is about a
                # window that is not on screen.
                print("        NOT the document on screen - read by name.")
            print("")

        provides = reply.get("provides") or {}
        print("%-30s ok" % name)

        # WHERE THE INPUTS CAME FROM, when the host had to bind any. A run on
        # the selection and a run on the previous fragment's output look
        # identical in the results, and reading one as the other is how a
        # filter gets blamed for an answer it never produced.
        if reply.get("bound"):
            print("%s   <- %s" % (" " * 30, reply.get("bound")))
        # Code, and the card's own constants, are named once and not printed -
        # the `fragment` command's rule (row 5b-2159).
        code, fixed = unprinted_names(root, name, source, reply)
        for key in sorted(provides):
            if str(key) in code or str(key) in fixed:
                continue
            print("%s   %-20s %s" % (" " * 30, key, provides[key]))
        for line in unprinted_lines(code, fixed):
            print("%s   %s" % (" " * 30, line))

    # DONE - hand the Revit back rather than sitting on it for five more
    # minutes. This is what makes moving straight to another chat work.
    bridge.release()
    bridge.close()

    print("")
    print("%d ran, %d failed%s" % (len(sources) - failures - not_run, failures,
                                   ", %d not run" % not_run if not_run else ""))
    return 1 if failures else 0


def cmd_plan(plan_path, out=None, session=None):
    """
    Run a SKILL'S PLAN - its steps in order, on one lease and one chain - and
    record what each step did. FRAGMENT-ISSUES row 141.

    THE THIRD OF A SKILL PROOF'S THREE PARTS THAT NO RUNNER HAD. `prove` runs a
    chain but only reads, and judges nothing; `validate` judges and writes but
    runs ONE fragment. A skill is a composition, so this runs every step of it
    in the order the plan gives, reads through `run_fragment_read` and changes
    through `run_fragment_write`, and writes the whole run down for
    `brain/heron_plan_proof.py` to judge - the same seam `validate` keeps with
    `brain/heron_validate.py`. It draws no conclusion and signs nothing.

    `plan_path` is a JSON file `tools/run-skill.py` writes, one per leg:

        {"skill": "count-elements", "phase": "positive", "document": "...",
         "steps": [{"name": "filter-elements-by-category",
                    "values": {"category": "Ducts"}},
                   {"name": "count-elements", "expect": "previous"}]}

    A CHANGE IS NEVER KEPT. A MODIFY step goes as `run_fragment_write` with no
    `apply`, so Revit runs it inside a transaction group and rolls it back -
    D-55's preview, and the preview D-99 says a skill runner needs. A PUBLISH
    or ADMIN step is refused before anything is sent: rolling back does not
    unwrite a file.

    EACH STEP NAMES WHAT IT TAKES. The first step resets the chain. A later
    step with `expect` sends it as `expectChain` - "previous" is the step
    before it - so the add-in refuses values some other run left (docs/36), and
    one with no `expect` continues the chain as `prove` does.

    IT STOPS AT THE STEP THAT FAILED (row 148). A step after a failed one would
    answer from what was left before it, so it is recorded `notRun` with the
    step that stopped it, and nothing more is sent.

    Exit 0 when every step ran, 1 when one failed or did not answer, 2 when the
    plan was refused before anything was sent.
    """
    if refuse_off_windows():
        return 2

    root = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
    try:
        with io.open(plan_path, "r", encoding="utf-8") as fh:
            plan = json.load(fh)
    except (OSError, ValueError) as exc:
        print("The plan %s cannot be read: %s. Nothing was sent to Revit." % (plan_path, exc))
        return 2
    steps = plan.get("steps") if isinstance(plan, dict) else None
    if not steps or not isinstance(steps, list):
        print("The plan %s has no steps. Nothing was sent to Revit." % plan_path)
        return 2

    # EVERY STEP IS CHECKED BEFORE THE FIRST IS SENT - a plan refused at step
    # four after three ran would leave the chain half made.
    prepared = []
    for number, step in enumerate(steps, 1):
        name = (step or {}).get("name") if isinstance(step, dict) else None
        path = card_path(root, name or "?", "impl", "any",
                            "fragment.cs")
        if not name or not os.path.isfile(path):
            print("Step %d names no fragment Heron has (%r). Nothing was sent to Revit."
                  % (number, name))
            return 2
        risk = fragment_risk(card_path(root, name, "fragment.yaml"))
        if risk in READ_PATH_RISKS:
            operation = "run_fragment_read"
        elif risk == "MODIFY":
            operation = "run_fragment_write"
        else:
            print("Step %d, %s, is %s. A plan run keeps nothing, and rolling back does "
                  "not unwrite a file, so a %s step is not run here. Nothing was sent "
                  "to Revit." % (number, name, risk or "of a risk Heron cannot read",
                                 risk or "such"))
            return 2
        refusal = risk_refusal(root, name, switched=False)
        if refusal is not None:
            print(refusal)
            return 2
        needs = needs_for(root, name)
        if needs is None:
            return 2
        values = step.get("values") or {}
        if not isinstance(values, dict):
            print("Step %d, %s: its values are not name=value pairs. Nothing was sent "
                  "to Revit." % (number, name))
            return 2
        values = dict((str(k), str(v)) for k, v in values.items())
        # Sent as {name, value} pairs, as caller_values makes them - the
        # add-in reads them with the parser `needs` uses.
        pairs = [{"name": k, "value": v} for k, v in sorted(values.items())]
        report_undeclared(name, pairs, needs)
        expect = step.get("expect")
        if expect == "previous":
            expect = prepared[-1]["name"] if prepared else None
            if expect is None:
                print("Step 1 expects the step before it, and there is none. Nothing "
                      "was sent to Revit.")
                return 2
        with io.open(path, "r", encoding="utf-8") as fh:
            source = fh.read()
        prepared.append({"number": number, "name": name, "operation": operation,
                         "risk": risk, "source": source, "needs": needs,
                         "values": values, "pairs": pairs, "expect": expect})

    live, starting, _, mismatched = discover()
    if not live and starting:
        print("Revit is still starting - its bridge is not answering yet. Try again shortly.")
        report_mismatched(mismatched)
        return 1
    if not live:
        print("No Revit is connected. Press Heron on the ribbon to connect first.")
        report_mismatched(mismatched)
        return 1
    chosen, refusal = only_session(live, session)
    if refusal is not None:
        for b in live:
            b.close()
        print(refusal)
        return 2
    bridge = chosen[0]
    for other in chosen[1:]:
        other.close()

    opening = bridge.request("count_elements")
    if opening is None or not opening.get("ok"):
        print("Could not identify the active model - refusing to run a plan against a "
              "model that will not name itself.")
        bridge.close()
        return 1

    document = plan.get("document")
    print("Revit %s, session %s - %s, %s leg, %d step(s)"
          % (bridge.revit_version, bridge.pid, plan.get("skill") or "(no skill named)",
             plan.get("phase") or "(no phase named)", len(prepared)))
    print("active: %s" % opening.get("document"))
    print("")

    recorded = []
    stopped_by = None
    for step in prepared:
        row = {"step": step["number"], "name": step["name"], "operation": step["operation"],
               "risk": step["risk"], "values": step["values"], "expect": step["expect"]}
        if stopped_by is not None:
            row.update({"ok": False, "notRun": True,
                        "message": "%s failed before it, so this step would answer from "
                                   "what was left before that step" % stopped_by})
            print("%-30s NOT RUN - %s failed before it" % (step["name"], stopped_by))
            recorded.append(row)
            continue
        args = {"name": step["name"], "source": step["source"], "needs": step["needs"]}
        if step["number"] == 1:
            args["chain"] = "reset"
        elif step["expect"]:
            args["expectChain"] = step["expect"]
        if step["pairs"]:
            args["values"] = step["pairs"]
        if document:
            args["document"] = document
        # NEVER `apply` - every change in a plan run is rolled back.
        reply = bridge.request(step["operation"], op_args=args,
                               response_timeout=heron_config.fragment_timeout(
                                   waiting=waits_for_modeller(step["needs"])),
                               idempotent=False)
        if reply is None:
            row.update({"ok": False, "error": "no_reply",
                        "message": "Revit did not answer"})
            print("%-30s NO REPLY" % step["name"])
            stopped_by = step["name"]
            recorded.append(row)
            continue
        row.update({"ok": bool(reply.get("ok")), "error": reply.get("error"),
                    "message": reply.get("message"), "provides": reply.get("provides") or {},
                    "bound": reply.get("bound"), "document": reply.get("document"),
                    "rolledBack": reply.get("rolledBack"), "verdict": reply.get("verdict")})
        recorded.append(row)
        if not reply.get("ok"):
            print("%-30s %s" % (step["name"], reply.get("error")))
            print("%s %s" % (" " * 30, reply.get("message")))
            stopped_by = step["name"]
            continue
        print("%-30s ok%s" % (step["name"], "  (rolled back)" if step["operation"]
                              == "run_fragment_write" else ""))
        if reply.get("bound"):
            print("%s   <- %s" % (" " * 30, reply.get("bound")))
        provides = reply.get("provides") or {}
        # Code, and the card's own constants, are named once and not printed -
        # the `fragment` command's rule (row 5b-2159). The run record keeps all.
        code, fixed = unprinted_names(root, step["name"], step["source"], reply)
        for key in sorted(provides):
            if str(key) in code or str(key) in fixed:
                continue
            print("%s   %-20s %s" % (" " * 30, key, provides[key]))
        for line in unprinted_lines(code, fixed):
            print("%s   %s" % (" " * 30, line))

    bridge.release()
    bridge.close()

    ran = len([r for r in recorded if r.get("ok")])
    print("")
    print("%d of %d step(s) ran%s" % (ran, len(recorded),
                                      "; stopped at %s" % stopped_by if stopped_by else ""))
    record = {"skill": plan.get("skill"), "phase": plan.get("phase"),
              "date": time.strftime("%Y-%m-%d"),
              "revit": bridge.revit_version, "session": bridge.pid,
              "activeDocument": opening.get("document"),
              "activeCount": opening.get("count"),
              "document": document, "steps": recorded}
    if out:
        folder = os.path.dirname(os.path.abspath(out))
        if not os.path.isdir(folder):
            os.makedirs(folder)
        with io.open(out, "w", encoding="utf-8") as fh:
            fh.write(json.dumps(record, indent=1, ensure_ascii=False))
        print("run record: %s" % out)
    return 1 if stopped_by else 0


def model_line(opening, phases, revit_version, pid):
    """The `model:` header a proof carries, built from where the phases RAN.

    FRAGMENT-ISSUES ROW 15. This header used to come from the opening
    `count_elements` call, which answers for the document IN FRONT - and every
    phase runs against `--in` when a job pins one. The two disagreed inside the
    same proof: three fragments were signed with
    `model: Project1 work_ajmal.al (3,445 elements)` while each case's own text
    ended *"on Snowdon-scratch_ajmal.al"*, which is where they actually ran.

    **THE ELEMENT COUNT WAS THE WORST PART.** 3,445 belongs to a model those
    fragments never touched, so a reader checking the evidence against the
    model would have been checking the wrong one.

    THE OBVIOUS REPAIR IS A NO-OP AND THE ROW SAYS SO. Passing the pinned
    document to the opening call changes nothing: `RevitOperations.cs:60` is
    `case "count_elements": return CountElements(app);` - `app` only, no
    `request` - so a `document` sent with it is discarded in silence and the
    header would go on naming the active model. That route needs an add-in
    change and a deploy.

    THIS IS THE OTHER ROUTE, WHICH NEEDS NEITHER. Every phase already records
    `document` from its own reply, so the truth the header contradicted was
    sitting in the same file. Three cases, and the middle one is the point:

      every phase names the SAME document as the opening call
          nothing was pinned, or it was pinned to the active one. The count
          belongs to that model, so it is kept

      the phases name a DIFFERENT document
          the count came from `count_elements` on the ACTIVE document and does
          NOT belong to the model the fragment ran against. It is dropped
          rather than carried across, because a number attached to the wrong
          model is what made this a defect rather than a typo

      the phases DISAGREE with each other
          said out loud. A proof whose legs ran against different documents is
          a finding, and picking one of them would hide it
    """
    seen = []
    for phase in phases or []:
        where = (phase or {}).get("document")
        if where and where not in seen:
            seen.append(where)

    active = (opening or {}).get("document")
    count = (opening or {}).get("count", 0)
    tail = "Revit %s, session %s" % (revit_version, pid)

    if not seen:
        # No phase reported one - the opening call is all there is, and saying
        # so is better than a header that looks derived when it is not.
        return "%s (%s elements), %s" % (active, "{:,}".format(count), tail)

    if len(seen) > 1:
        return ("PHASES RAN AGAINST DIFFERENT DOCUMENTS: %s - active was %s, "
                "%s" % (", ".join(seen), active, tail))

    where = seen[0]
    if where == active:
        return "%s (%s elements), %s" % (where, "{:,}".format(count), tail)

    return ("%s, %s - the count is NOT recorded because %s elements was "
            "measured on %s, the document in front, and this ran against "
            "another one (row 15)"
            % (where, tail, "{:,}".format(count), active))


def cmd_validate(name, session=None, in_document=None, cross=None, negative_in=None, out=None,
                 values=None, negative_values=None, setup_values=None,
                 negative_setup_values=None, vary=None, vary_field=None,
                 writing=False, setup=None,
                 keep_chain=False, allow_publish=False, kept=False):
    """
    Run ONE fragment through the phases a proof needs, and record what came back.

    `kept` - D-120. The positive phase is NOT run: it is the fragment's one run
    on the live model that the modeller KEPT through the box in Revit
    (`try-once`), read from its once record and refused unless it was kept and
    the code has not moved since. Only the negative leg and the second route
    run here, rolled back as every --write phase is.

    THIS IS THE HALF THAT NEEDS REVIT, AND NOTHING MORE. It runs, it writes down
    what happened, and it stops. It draws no conclusion, writes into no
    fragment, and cannot promote anything - the judging is
    `brain/heron_validate.py`, which needs no Revit and can be tested on a
    machine that has never had it.

    The seam is a plain JSON run record. That is not tidiness: `brain` may
    depend only on `platform` (tools/check-structure.py), so the judging half
    cannot reach the bridge even if it wanted to, and this half stays
    dependency-free for the locked-down machine it has to run on.

    THREE PHASES, AND THE SECOND IS THE ONE THAT MATTERS
    ---------------------------------------------------
      positive      run it, on the model in front or the one named with --in
      negative      run it again where the answer MUST be nothing. Either a
                    second open model that lacks the thing (--negative-in), or
                    the selection cleared by hand at the keyboard. D-30 exists
                    for this phase: a fragment that succeeds while doing nothing
                    passes ten runs and a thousand, and only an answer that
                    should be empty can catch it
      second route  a native operation reaching the answer another way
                    (--cross count_elements, or --cross duct)

    A PHASE THAT DID NOT RUN IS SIMPLY ABSENT FROM THE RECORD, and the draft
    then says NOT ESTABLISHED. Nothing here invents a result it did not see.

    WHAT A SETUP CHAIN CAN HAND OVER, AND `keep_chain` - defect row 11
    ------------------------------------------------------------------
    By default the fragment under test RESETS the chain, so a setup chain hands
    over only what lives in Revit's own state - the SELECTION - and never a
    value. `filter-elements-by-category` then `set-selection` survives because
    `set-selection` writes the real selection; `read-element-parameters` then
    `group-and-count` does not, and both `group-and-count` and `sum-by-group`
    came back `needs_unbound: 'values' was never supplied` on 2026-09-10 while
    the setup reported success.

    `keep_chain=True` keeps it, and it is OPT-IN PER JOB rather than the
    default because the obvious fix is wrong. THE CHAIN OUTRANKS THE SELECTION
    (`RevitFragment.cs`, "1. THE CHAIN" then "2. THE SELECTION"), so keeping it
    everywhere would make `set-selection` decorative in the middle of every
    arrangement already written, and those proofs would quietly begin testing
    something other than what they say.
    """
    # This one needs a pipe. Said here rather than in main(), so that a
    # command line nobody could run anywhere is refused on its own terms
    # first (FRAGMENT-ISSUES row 160).
    if refuse_off_windows():
        return 2

    root = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))

    # KEEPING THE CHAIN WITH NOTHING TO KEEP IS NOT A NO-OP. With no setup this
    # run puts nothing there, so what would survive is whatever some earlier run
    # of some other fragment left - "elements collected by something nobody
    # remembers running", which is the exact hazard the reset exists to prevent.
    if keep_chain and not setup:
        print("--keep-chain needs a --setup to keep something FROM.")
        print("Without one, nothing in this run fills the chain, and what would")
        print("survive is whatever an earlier run left behind - which is what")
        print("the chain reset exists to prevent.")
        return 2

    # THE RISK GATE APPLIES HERE TOO, AND DID NOT UNTIL 2026-09-13. `cmd_fragment`
    # and `cmd_prove` have both asked `risk_refusal` since 2026-09-08; this
    # function never did. So the one path that actually RUNS fragments all day -
    # proving - was the one path a PUBLISH or ADMIN fragment could reach, and
    # RUNNABLE_RISKS' own comment names the accident exactly: "somebody proving
    # fragments alphabetically and reaching `export-*`".
    #
    # That is not hypothetical. `export-parameters-to-csv` (PUBLISH) was proved
    # through here the same day, writing four real CSV files to disk, and the
    # gate said nothing. The evidence it produced is good and the proof stands;
    # what was missing was anybody DECIDING to run a Publish fragment.
    #
    # SO REFUSE BY DEFAULT AND MAKE THE EXCEPTION VISIBLE, rather than block it
    # outright. Proving these is real work that has to happen - four PUBLISH
    # fragments and one ADMIN are already PROVEN - and a gate that makes the
    # necessary thing impossible gets worked around instead of obeyed.
    # `--allow-publish` is typed per run, appears in the shell history, and is
    # the difference between a decision and an accident.
    #
    # AND SINCE D-106 IT IS NOT ENOUGH ON ITS OWN. A PUBLISH or ADMIN fragment
    # now travels only as its own operation, `run_fragment_publish` or
    # `run_fragment_admin`, and those are the WRITE executor - so it needs
    # --write as well, and Revit refuses it unless the owner's switch for that
    # level is on, with Changes. The read path used to carry an export with no
    # switch at all: `run_fragment_read` opens no transaction, and writing a
    # file needs none. That is the one route an export could have taken past
    # the owner's Publish switch, and it is closed here.
    #
    # AN UNREADABLE RISK IS REFUSED EVEN WITH --allow-publish, which it was
    # not: the flag skipped the check entirely. "Prove it anyway" was meant for
    # a level somebody had read, not for one nobody could.
    refusal = risk_refusal(root, name, switched=allow_publish and writing)
    if refusal:
        print(refusal)
        switch = SWITCH_NAMES.get(fragment_risk(card_path(root, name, "fragment.yaml")))
        if switch:
            print("")
            print("If you mean to prove it, say so: add --allow-publish --write.")
            print("It then goes as its own operation, and Revit refuses it unless")
            print("%s is on in Heron's Settings, with Changes. Both phases are" % switch)
            print("rolled back, as every --write proof is - but a file an export")
            print("writes stays written.")
        return 2

    # NO SETUP STEP ABOVE MODIFY, whatever the flags. A step is an
    # ARRANGEMENT, and nothing about arranging a proof needs to export, save,
    # sync or set up the project. It matters because a step that changes the
    # model travels INSIDE the fragment's own request (deferred_setup below),
    # so an ADMIN step behind a MODIFY fragment would run under the Modify
    # gate - past the Admin switch - and one on the read path would export
    # with no switch at all. D-106 makes the switch the only way in.
    for step in (setup or []):
        refusal = risk_refusal(root, step)
        if refusal:
            print("setup: %s" % refusal)
            return 2

    # A READ PROOF CARRIES NOTHING THAT CHANGES THE MODEL - row 5b-350. Without
    # --write the fragment and every setup step go down run_fragment_read, and
    # a MODIFY step there is not deferred into a group (deferred_setup below
    # is a write phase's), so it would run with no transaction open: the run
    # that left an element behind. With --write the fragment goes as a write
    # and a MODIFY step travels inside its group, so nothing is refused here.
    if not writing:
        for one in [name] + list(setup or []):
            refusal = read_path_refusal(root, one)
            if refusal:
                print("%s%s" % ("" if one == name else "setup: ", refusal))
                return 2

    # A WRITE SETUP RUNS IN ITS TYPED ORDER OR NOT AT ALL - row 5b-917. The
    # read steps run first (arrange below) and the change steps inside the
    # fragment's group (deferred_setup below), so a read typed after a change
    # would look at the model before the change existed. And a change step
    # takes no setup values of its own - asked here, before Revit is reached,
    # where it was asked after `count_elements` until the same row.
    if writing:
        step_risks = [(step, fragment_risk(card_path(root, step, "fragment.yaml")))
            for step in (setup or [])]
        refusal = setup_order_refusal(step_risks)
        if refusal is None:
            # A step that opens its own transactions cannot be a setup step at
            # all - row 5b-1556.
            refusal = setup_own_transactions_refusal(
                [step for step in (setup or []) if opens_own_transactions(root, step)])
        if refusal is None and (setup_values or negative_setup_values):
            refusal = setup_values_refusal(step_risks)
        if refusal:
            print(refusal)
            return 2

    # THE OPERATION THE FRAGMENT RUNS AS on a --write proof, read from its own
    # card. Modify and below go as run_fragment_write, as they always did.
    write_op = write_operation(root, name) if writing else None
    if writing and write_op is None:
        print("%s does not say what risk it carries in a form Heron can read, so "
              "it will not be run. Nothing was sent to Revit." % name)
        return 2

    source_path = card_path(root, name, "impl", "any",
                               "fragment.cs")
    if not os.path.isfile(source_path):
        print("No fragment called '%s'" % name)
        return 2
    with io.open(source_path, "r", encoding="utf-8") as fh:
        source = fh.read()
    needs = needs_for(root, name)
    if needs is None:
        return 2

    # D-120: THE KEPT RUN STANDS IN FOR THE POSITIVE, and only that run, of
    # only this code. Checked before Revit is touched, so a refusal costs
    # nothing and the negative is never run against a positive that cannot be
    # used.
    kept_phase = None
    if kept:
        if not writing:
            print("--kept needs --write. A kept run is a change to the model, so its")
            print("negative case is a change too - run inside a transaction and rolled back.")
            return 2
        if vary:
            print("--kept cannot be tracked with --vary: D-53's first tracked input IS a")
            print("positive run, and the positive here is the run that was kept.")
            return 2
        once_path = once_record_path(root, name)
        once = read_once_record(once_path)
        if once is None:
            print("No kept run of %s at %s." % (name, once_path))
            print("It is made by:  python mcp/client/heron_bridge_client.py try-once %s"
                  % name)
            return 2
        if once.get("fragment") != name or once.get("kept") is not True:
            print("The run recorded at %s was not KEPT by the modeller (%s), so it"
                  % (once_path, once.get("answer") or "no answer recorded"))
            print("is no evidence the fragment works. Nothing was sent to Revit.")
            return 2
        if once_wrote_nothing(once):
            # Row 5b-2129: a kept run the card refused changed nothing, so it
            # is no positive case - ask for it again with try-once instead.
            print("The run recorded at %s was REFUSED by the tool and changed nothing,"
                  % once_path)
            print("so it is no evidence the fragment works. Run it again with try-once.")
            print("Nothing was sent to Revit.")
            return 2
        if once.get("source_hash") != source_hash(source):
            print("The kept run of %s was taken against different code - it ran %s and"
                  % (name, once.get("source_hash")))
            print("the fragment is now %s. A kept run is evidence for the code that ran"
                  % source_hash(source))
            print("and no other. Nothing was sent to Revit.")
            return 2
        kept_phase = dict(once.get("phase") or {})
        kept_phase["phase"] = "positive"
        # D-197: A RUN KEPT WITH NO BOX - Ask to Delete was off - is used, and
        # said: nobody looked at it in Revit, so the signer must know before
        # signing that this positive case is the run, not a person's Keep.
        if once.get("asked") is False:
            kept_phase["asked"] = False
            print("NOTE: the kept run of %s was kept with NO Keep or Discard box (Ask to"
                  % name)
            print("Delete was off, D-197) - nobody looked at it in Revit. The proof drafted")
            print("from this says so; the signer decides whether it stands as the positive.")

    # BOTH LEGS, because row 71's case was a value typed into the NEGATIVE that
    # the fragment never declared - `--set maxSteps=200` against
    # `--negative-set maxSteps=0`, and both legs came back identical.
    taken_by = values_taken_by_setup(root, setup, writing)
    report_undeclared(name, values, needs, taken_by)
    if negative_values is not None and negative_values is not values:
        report_undeclared(name, negative_values, needs, taken_by)

    live, starting, _, mismatched = discover()
    if not live and starting:
        print("Revit is still starting - its bridge is not answering yet.")
        report_mismatched(mismatched)
        return 1
    if not live:
        print("No Revit is connected. Press Heron on the ribbon to connect first.")
        report_mismatched(mismatched)
        return 1

    chosen, refusal = only_session(live, session)
    if refusal is not None:
        # Close the bridges we opened before walking away from them.
        for b in live:
            b.close()
        print(refusal)
        return 2
    live = chosen

    bridge = live[0]
    for other in live[1:]:
        other.close()

    # A RELEASE THE CARD LEAVES OUT IS REFUSED HERE, before `count_elements`
    # claims the Revit and before a compile is spent - row 5b-1403.
    refusal = excluded_release_refusal(root, name, bridge.revit_version)
    if refusal:
        bridge.close()
        print(refusal)
        return 2

    opening = bridge.request("count_elements")
    if opening is None or not opening.get("ok"):
        # SAY WHAT REVIT ACTUALLY SAID. This used to print only the sentence
        # below, which reads as "the model is the problem" - and on 2026-09-07
        # it sent a session hunting the model for a while when the real answer
        # was `session_in_use`: another chat held the lease. The generic line is
        # still right about what will not be recorded, but the reason has to
        # come first or it points at the wrong thing.
        if opening is None:
            reason = "Revit did not answer at all."
        else:
            reason = (opening.get("message")
                      or opening.get("error")
                      or "Revit refused, and said nothing about why.")
        print("Could not identify the active model:")
        print("  %s" % reason)
        print("Refusing to record evidence about a model that will not name itself.")
        bridge.close()
        return 1

    # HELD BEFORE THE BRIDGE IS CLOSED. The record's header is built after the
    # phases have reported, by which point `bridge` is released and closed -
    # reading these off it there would be reading a closed object.
    revit_version, pid = bridge.revit_version, bridge.pid
    built_on = built_on_of(bridge)

    # PROVISIONAL, AND REPLACED BELOW ONCE THE PHASES HAVE REPORTED. Printed
    # here because a person watching the run wants to know what is in front
    # before anything is sent; the RECORD's header is built from where the
    # phases actually ran - see model_line and row 15.
    model = "%s (%s elements), Revit %s, session %s" % (
        opening.get("document"), "{:,}".format(opening.get("count", 0)),
        bridge.revit_version, bridge.pid)
    print("active: %s" % model)
    print("")

    phases = []

    # WHICH SETUP STEPS HAVE TO TRAVEL WITH THE FRAGMENT.
    #
    # A step at MODIFY or above cannot run on the read path - it opens no
    # transaction - and cannot usefully run as its own write, because that is
    # its own transaction group, decided before the fragment under test runs.
    # It goes in the request's `setup` array instead and the add-in runs it
    # inside the same group, where `apply` still decides whether any of it
    # survives.
    #
    # ONLY MEANINGFUL ON A WRITE PHASE. A read run has no group to put them in,
    # and a read run needing a write to arrange it is a contradiction: the
    # fragment under test cannot change anything either.
    deferred_setup = set()
    if writing:
        for step in (setup or []):
            step_risk = fragment_risk(card_path(root, step, "fragment.yaml"))
            if step_risk in ("MODIFY", "PUBLISH", "ADMIN"):
                deferred_setup.add(step)

    # EVERY STEP DEFERRED: arrange() then sends nothing, so its reset on the
    # first step is never sent and the fragment's request carries it instead
    # (row 5b-2056, see run_fragment).
    setup_all_deferred = bool(setup) and all(step in deferred_setup
                                             for step in setup)

    # A DEFERRED STEP CANNOT BE GIVEN ITS OWN VALUES - refused above, before
    # Revit was reached, by setup_values_refusal (row 5b-917).

    def deferred_specs():
        """The deferred steps as the add-in wants them, in the declared order."""
        specs = []
        for step in (setup or []):
            if step not in deferred_setup:
                continue
            step_path = card_path(root, step,
                                     "impl", "any", "fragment.cs")
            if not os.path.isfile(step_path):
                return None
            with io.open(step_path, "r", encoding="utf-8") as fh:
                step_source = fh.read()
            step_needs = needs_for(root, step)
            if step_needs is None:
                return None
            # `needs` crosses as the TEXT of its array: a step arrives at the
            # add-in already flattened into a string dictionary, and re-reading
            # one named array is cheaper than a second parser on a wire that is
            # already parsed by hand.
            specs.append({"name": step, "source": step_source,
                          "needs": json.dumps(step_needs)})
        return specs

    def arrange(document, using=None, negative=False):
        """Re-make the arrangement before a phase, and say if it could not be.

        WHY THIS IS PER PHASE AND NOT ONCE. A rolled-back write CLEARS the
        Revit selection - established 2026-09-08 by doing it: select 307
        ducts, run a read twice and the selection survives, run one write
        with no `apply` and it is gone. So the second phase of every
        selection-based write arrived at an empty selection and refused,
        which is 100 fragments - the whole remaining population of provable
        work.

        THE SETUP RUNS WITH THE PHASE'S OWN VALUES. That was "always the
        positive values" for one commit, on the reasoning that the setup is
        the arrangement rather than the question - and it is wrong for the
        commonest shape there is. A fragment needing ONLY a selection has
        nothing else to vary, so its negative case IS a different selection:
        remove-tags against ducts removes tags, against sheets removes none.
        Fixing the arrangement to the positive makes those unprovable.
        Passing the phase's own values costs nothing when both phases name
        the same selection, because then they are the same values.
        """
        for position, step in enumerate(setup or []):
            # A STEP THAT CHANGES THE MODEL IS NOT RUN HERE. This path is
            # run_fragment_read, which opens no transaction, so a MODIFY step
            # throws - and sending it as its own write would make it its own
            # transaction group, kept or rolled back before the fragment under
            # test could see it. Either way there is no arrangement.
            #
            # Those steps travel WITH the fragment under test instead, in the
            # request's `setup` array, and the add-in runs them inside the same
            # group. See writing_setup below and RevitFragment.RunSetupSteps.
            if step in deferred_setup:
                continue

            step_path = card_path(root, step,
                                     "impl", "any", "fragment.cs")
            if not os.path.isfile(step_path):
                print("  setup: no fragment called '%s'" % step)
                return False
            with io.open(step_path, "r", encoding="utf-8") as fh:
                step_source = fh.read()
            step_needs = needs_for(root, step)
            if step_needs is None:
                return False
            # ONLY THE FIRST STEP RESETS THE CHAIN. The whole point of a
            # setup chain is that step two consumes what step one left -
            # filter-elements-by-category leaves `elements`, set-selection needs
            # them - and resetting between them throws that away. Sent as
            # "reset" for every step for one commit, and set-selection
            # refused with "elements was never supplied", which reads as a
            # missing selection rather than a discarded one.
            step_args = {"name": step, "source": step_source,
                         "needs": step_needs}
            # THE SETUP CHAIN'S VALUES, WHICH ARE THE FRAGMENT'S UNLESS SAID
            # OTHERWISE. Row 142: one flat dict went to every step and to the
            # fragment, so a chain selecting on `categories` and a fragment
            # asking about `categories` collapsed into one value - silently,
            # and the job still ran. Absent, this is exactly what it was.
            # THE PHASE IS PASSED IN, NEVER INFERRED FROM `using`. It was
            # inferred for one commit and `--negative-setup-set` could not
            # work at all: a negative that differs ONLY in its setup chain
            # leaves `negative_values` empty, so `using` arrived None, this
            # read it as the positive phase and re-used the POSITIVE setup -
            # recording a negative run against the wrong arrangement and
            # calling it evidence. Named by review on PR #198 as a P1, and it
            # is the sharpest kind of defect this file can have: a proof that
            # ran, passed, and was about something else.
            if negative:
                chosen_setup = negative_setup_values or using or values
            else:
                # `using` ON THE POSITIVE SIDE TOO, AND `--vary` IS WHY. The
                # positive branch read only `values`, so a tracked run handed
                # its varied value to the FRAGMENT and not to the chain - and
                # `describe-blank-parameters`, whose chain needs the same
                # `parameterName` it does, failed every row with
                # "'parameterName (string)' is a value the CALLER supplies".
                # Found by running it, first time out. `using` is what THIS
                # phase actually ran with, which is what the chain must be
                # arranged from, and the negative branch had said so all along.
                chosen_setup = setup_values or using or values
            if chosen_setup:
                step_args["values"] = chosen_setup
            if position == 0:
                step_args["chain"] = "reset"
            if document:
                step_args["document"] = document
            reply = bridge.request("run_fragment_read", op_args=step_args,
                                   response_timeout=heron_config.fragment_timeout())
            if reply is None or not reply.get("ok"):
                print("  setup: %s did not run - %s"
                      % (step, (reply or {}).get("message", "no reply")[:70]))
                return False
        return True

    def run_fragment(phase, document, arranged, reset, using=None,
                     negative=False):
        if setup and not arrange(document, using, negative):
            phases.append({"phase": phase, "ok": False, "error": "setup_failed",
                           "message": "the arrangement could not be re-made",
                           "arranged": arranged})
            print("%-14s %s" % (phase, "setup_failed"))
            return phases[-1]

        args = {"name": name, "source": source, "needs": needs}
        # `using` is the negative phase asking for DIFFERENT caller values -
        # the same fragment aimed at a view that does not have the thing. None
        # means "the ones this run was given"; an empty list would mean "none",
        # and the two must not collapse.
        chosen = values if using is None else using
        if chosen:
            args["values"] = chosen
        # A SETUP MADE ONLY OF STEPS THAT CHANGE THE MODEL RESETS HERE, even
        # with --keep-chain - row 5b-2056. arrange() resets on the first step
        # it sends, and it sends none of them: every one travels inside this
        # request. So nothing in the run reset the chain, and an `elements` an
        # unrelated fragment left earlier in the conversation outranked the
        # setup's own `created`. The add-in resets before it runs the steps it
        # is carrying, so what they make is kept and only the older values go.
        if reset or setup_all_deferred:
            args["chain"] = "reset"
        if document:
            args["document"] = document

        # THE ARRANGEMENT THAT HAD TO CHANGE THE MODEL, travelling with the
        # fragment so the add-in can run it inside the same transaction group.
        # Nothing here is kept either: the group is rolled back with everything
        # in it unless `apply` is sent, and it never is from this path.
        if deferred_setup:
            specs = deferred_specs()
            if specs is None:
                record = {"phase": phase, "ok": False, "error": "setup_failed",
                          "message": "the arrangement could not be read from disk",
                          "arranged": arranged}
                phases.append(record)
                print("%-14s %s" % (phase, "setup_failed"))
                return record
            args["setup"] = specs

        # A MODIFY FRAGMENT IS PROVED WITHOUT KEEPING ANYTHING. `apply` is never
        # sent from here, so both phases run for real inside a transaction and
        # are rolled back: the record is what the fragment DID, and the model
        # ends untouched. A proof that required damaging a model to obtain would
        # not get run.
        #
        # Sending a MODIFY fragment down the READ path instead does not fail
        # loudly - Revit refuses the change with "Modifying is forbidden", the
        # fragment reports `refused` like any other declined request, and the
        # run looks exactly like a fragment that decided not to act. That is
        # what this line looked like for one commit, and it read as intermittent
        # worksharing behaviour rather than as a wrong operation name.
        # NOT SAFE TO ASK TWICE when it writes (row 5b-1166): request() sends
        # an idempotent request again when its answer is lost, and a PUBLISH
        # fragment's export is a file the group's rollback does not take back.
        # A CARD THAT WAITS FOR THE MODELLER'S CLICK is waited for as long as
        # the add-in waits for it (Q-86) - see fragment_timeout.
        reply = bridge.request(write_op if writing else "run_fragment_read",
                               op_args=args,
                               response_timeout=heron_config.fragment_timeout(
                                   waiting=waits_for_modeller(needs)),
                               idempotent=not writing)
        if reply is None:
            record = {"phase": phase, "ok": False, "error": "no_reply",
                      "message": "Revit did not answer", "arranged": arranged}
        elif not reply.get("ok"):
            record = {"phase": phase, "ok": False,
                      "error": reply.get("error"),
                      "message": reply.get("message"), "arranged": arranged}
        else:
            # WHAT THE RECORD MAY SAY ABOUT THE MODEL, AND WHAT IT MAY NOT.
            #
            # This used to append "run inside a transaction and ROLLED BACK, so
            # the model was left exactly as it was" whenever `writing` was set.
            # That sentence came from the FLAG THIS PROCESS PASSED IN. Nothing
            # asked Revit, and nothing re-read the model.
            #
            # On 2026-09-09 it was false in a recorded proof: edit-text-values
            # renamed 17 sheets, the rollback did not hold, and the draft said
            # the model was untouched (section 1c, section 5 row 10). A proof whose
            # text implies a change was kept, on a model where it was not, is
            # worse than no proof - and so is the reverse, which is what this
            # was.
            #
            # `applied` cannot stand in for it either: that is the same INTENT,
            # keep or discard, not whether the discard worked.
            #
            # So the reply is asked, and only what it answers is written down.
            # `rolledBack` is reported by add-in builds that check the
            # transaction group's status afterwards; an older build does not
            # send it, and THAT IS SAID rather than passed over.
            told = arranged
            if setup:
                told += (" - the arrangement was re-made first by running "
                         + ", ".join(setup) + " with this phase's own values")
            if writing:
                rolled = reply.get("rolledBack")
                if reply.get("ranOutsideTheModel") is True:
                    # D-192: NO GROUP WAS OPEN, so "run inside a transaction"
                    # would be false. What is known is the count.
                    told += (" - run with NO transaction group open in the model it "
                             "was aimed at (noGroupOpen, D-192); Heron counted that "
                             "model before and after it and found it unchanged, and "
                             "what it did outside the model stands")
                elif rolled is True:
                    told += (" - run inside a transaction, and Revit reported the "
                             "transaction group ROLLED BACK afterwards")
                elif rolled is False:
                    told += (" - run inside a transaction whose ROLLBACK DID NOT REPORT "
                             "SUCCESS, so THE MODEL MAY STILL HOLD THIS CHANGE. Check it "
                             "before trusting anything here")
                else:
                    told += (" - run inside a transaction with a rollback requested. "
                             "Whether it held was NOT checked: this add-in build does not "
                             "report the outcome, and nothing here re-read the model")
                # D-171: A SAVE ASKED FOR WITH THE RUN IS MADE ON A PREVIEW TOO,
                # and a rollback does not take it back - so the record says
                # what the save did, in the add-in's words (Q-69).
                said = save_sentence(reply)
                if said:
                    told += " - and the save asked for with it: %s" % said
                closed = close_sentence(reply)
                if closed:
                    told += " - and the close asked for with it: %s" % closed
            record = {"phase": phase, "ok": True,
                      "provides": reply.get("provides") or {},
                      "providesItems": reply.get("providesItems") or {},
                      "bound": reply.get("bound"),
                      "document": reply.get("document"),
                      "arranged": told}
        phases.append(record)
        print("%-14s %s" % (phase, "ok" if record["ok"] else record.get("error")))
        return record

    # DEFECT ROW 11, and the default is deliberate - see the docstring.
    reset_chain = not keep_chain

    # NOT WHEN TRACKING. With `--vary` the positive phase IS the first tracked
    # input, and running it here first would run the fragment WITHOUT the value
    # being varied - which on the first live run came back
    # `needs_request_values`, wrote a failed phase into the record, and then ran
    # again. Two phases called "positive", one of them about nothing.
    if kept_phase is not None:
        # D-120. Not run again: the change is already in the model, kept by
        # the modeller, and running it a second time would make it twice.
        phases.append(kept_phase)
        print("%-14s kept on the live model - taken from its once record, not run again"
              % "positive")
    elif not vary:
        run_fragment("positive", in_document, "run as it would normally be run",
                     reset_chain)

    # ---- D-53 TRACKING, WHICH REPLACES THE NEGATIVE RATHER THAN JOINING IT --
    #
    # The FIRST value ran above as the positive phase, so the loop starts at
    # the second and every run is recorded. `draft_from_record` prefers
    # `tracking` over a negative phase when both are present, and there is no
    # negative here by construction: a fragment that cannot come back empty has
    # no arrangement that makes it.
    tracking = []
    if vary:
        vary_name, _, listed = vary.partition("=")
        vary_name = vary_name.strip()
        # A PIPE SEPARATES THE VALUES WHEN ANY IS THERE, because some values
        # carry commas of their own: a point is "304000,303000,0", and a list of
        # points split on commas became six numbers rather than two points.
        # Without a pipe nothing changes. 5b-298, where PLACE_ROOM_AT_POINT
        # (merged into PLACE_ROOMS's `points` on 2026-11-01) could not be
        # tracked across point lists for exactly this reason.
        separator = "|" if "|" in listed else ","
        vary_values = [v.strip() for v in listed.split(separator) if v.strip()]

        def with_value(one):
            """The caller's values with `vary_name` set to `one`."""
            kept = [v for v in (values or []) if v.get("name") != vary_name]
            return kept + [{"name": vary_name, "value": one}]

        def answered(record):
            """What the named field came back as, or None if it did not run."""
            if not record or not record.get("ok"):
                return None
            got = (record.get("provides") or {}).get(vary_field)
            return None if got is None else str(got)

        if vary_values:
            # THE FIRST TRACKED INPUT IS THE POSITIVE PHASE. A record needs one
            # and this is honestly it: the fragment run for real, with a value
            # the tracking set names.
            first = run_fragment("positive", in_document,
                                 "run with %s=%s - the first of %d tracked inputs"
                                 % (vary_name, vary_values[0], len(vary_values)),
                                 reset_chain, using=with_value(vary_values[0]))
            got = answered(first)
            if got is not None:
                tracking.append({"input": "%s=%s" % (vary_name, vary_values[0]),
                                 "field": vary_field, "value": got})

        for one in vary_values[1:]:
            record = run_fragment("tracked %s=%s" % (vary_name, one), in_document,
                                  "run with %s=%s" % (vary_name, one),
                                  reset_chain, using=with_value(one))
            got = answered(record)
            if got is None:
                print("  %s=%s did not answer with '%s' - not recorded"
                      % (vary_name, one, vary_field))
                continue
            tracking.append({"input": "%s=%s" % (vary_name, one),
                             "field": vary_field, "value": got})

        print("")
        print("TRACKED %d input(s) of '%s' against '%s':"
              % (len(tracking), vary_name, vary_field))
        for row in tracking:
            print("  %-34s %s" % (row["input"], row["value"][:60]))
        if len(tracking) < 3:
            print("")
            print("FEWER THAN THREE ANSWERED. heron_validate will refuse this")
            print("set, and it is right to: two cannot show an answer following")
            print("an input. The record is written anyway so the runs are not")
            print("lost - read it and arrange more values.")

    # `negative_setup_values` COUNTS AS A NEGATIVE CASE. Left out, a proof
    # whose two legs differ only in the ARRANGEMENT fell through to the
    # interactive prompt and waited at a keyboard nobody was at.
    # `vary` REPLACES THE NEGATIVE CASE and must not fall through to the
    # keyboard prompt below. A fragment that cannot come back empty has no
    # negative arrangement to ask a person for, which is the whole reason
    # D-53 exists.
    if vary:
        pass
    elif negative_in or negative_values or negative_setup_values:
        # THE NEGATIVE CASE FOR A VIEW FRAGMENT IS ANOTHER VIEW, and until this
        # existed there was no way to say so: `validate` could change the
        # document between phases but not the caller's values, so anything
        # taking a view could only be proved by a person clearing a selection
        # that was never bound in the first place. 53 fragments take a view.
        #
        # THE TWO COMBINE, and they have to. A view that carries an override
        # exists only in one of the two models open here, and a view that
        # carries none only in the other - so the arrangement is "that model,
        # and this view in it", and neither half alone can say it. They were
        # an if/elif for one commit and the second was unreachable whenever a
        # document was named.
        parts = []
        if negative_in:
            parts.append("against '%s'" % negative_in)
        if negative_values:
            parts.append("with " + ", ".join("%s=%s" % (v["name"], v["value"])
                                             for v in negative_values))
        # THE ARRANGEMENT GOES IN THE RECORD TOO. A proof whose legs differ
        # only in the setup chain would otherwise be written down as "run
        # instead" with nothing after it, and a reader could not tell the two
        # legs apart at all.
        if negative_setup_values:
            parts.append("arranged with " + ", ".join(
                "%s=%s" % (v["name"], v["value"]) for v in negative_setup_values))
        run_fragment("negative", negative_in or in_document,
                     "run %s instead - chosen because it should not contain what "
                     "this fragment reports" % " ".join(parts),
                     reset_chain, using=negative_values or None, negative=True)
    else:
        print("")
        print("NEGATIVE CASE. Arrange an answer that must come back empty -")
        print("clear the selection in Revit, or switch to a model without the")
        print("thing this fragment reports. Then press Enter.")
        print("Press Ctrl+C instead to stop, and the record will say the")
        print("negative case was never run rather than pretending otherwise.")
        try:
            _prompt()
        except (EOFError, KeyboardInterrupt):
            print("")
            print("skipped - the draft will say NOT ESTABLISHED")
        else:
            run_fragment("negative", in_document,
                         "run after the state was arranged by hand so the "
                         "answer had to be empty", reset_chain)

    if cross:
        # A CROSS-CHECK THAT DID NOT RUN MUST SAY SO. Silence here would reach
        # the draft as NOT ESTABLISHED, which is honest, and leave whoever asked
        # for it believing it had been done - which is not.
        if cross == "count_elements":
            reply = bridge.request("count_elements")
            arranged = ("count_elements counted the whole active document by a "
                        "different route")
            provides = {"count": (reply or {}).get("count")}
        elif cross == "duct":
            print("")
            print("The duct cross-check CHANGES what is selected in Revit.")
            reply = bridge.request("select_by_category", op_args={"category": "ducts"})
            arranged = ("select_by_category collected every duct with a "
                        "FilteredElementCollector - the model side, not the UI side")
            provides = {"selected": (reply or {}).get("selected")}
        else:
            reply, arranged, provides = None, None, None
            print("")
            print("Unknown cross-check '%s'. It is 'count_elements' or 'duct'." % cross)
            print("Nothing was run for it, and the draft will say NOT ESTABLISHED.")

        if arranged is not None:
            if reply is not None and reply.get("ok"):
                phases.append({"phase": "second_route", "ok": True,
                               "provides": provides,
                               "document": reply.get("document"),
                               "arranged": arranged})
                print("%-14s ok" % "second_route")
            else:
                print("%-14s %s - not recorded"
                      % ("second_route",
                         (reply or {}).get("error") or "no reply"))

    bridge.release()
    bridge.close()

    # ROW 15. Built from where the phases RAN, not from what was in front.
    model = model_line(opening, phases, revit_version, pid)

    record = {
        "run_record": out or "brain/proof-drafts/runs/%s.json" % name,
        "fragment": name,
        "date": time.strftime("%Y-%m-%d"),
        "model": model,
        # WHICH ADD-IN RAN IT, ON WHICH BUILD OF REVIT - the add-in's own
        # address-book entry, so a proof drafted from this record can go
        # stale when either moves, as it does when the C# does (D-30).
        "built_on": built_on,
        # THE PATH IT RAN ON - "write" inside a transaction group, as
        # revit_change runs it, or "read" with none open, as revit_read does.
        # Carried into the proof by `heron_validate.py draft`, and said under
        # an answer that ran on the other path - never a refusal (row
        # 5b-1153, the owner's answer on issue #914, 2026-12-03).
        "path": "write" if writing else "read",
        "phases": phases,
    }
    if tracking:
        record["tracking"] = tracking
    if kept_phase is not None:
        record["positive_from"] = "brain/proof-drafts/runs/%s%s" % (name, ONCE_SUFFIX)
    path = out or os.path.join(root, "brain", "proof-drafts", "runs",
                               "%s.json" % name)
    folder = os.path.dirname(os.path.abspath(path))
    if not os.path.isdir(folder):
        os.makedirs(folder)
    with io.open(path, "w", encoding="utf-8") as fh:
        fh.write(json.dumps(record, indent=2, sort_keys=True))

    print("")
    print("Recorded %s" % path)
    print("Nothing has been proved. Turn it into a draft, then read it:")
    print("  python brain/heron_validate.py draft %s --from \"%s\"" % (name, path))
    return 0


def _prompt():
    """input() on both Pythons. Its own function so the tests can stand in for it.

    NOBODY AT THE KEYBOARD MEANS NO WAIT. When standard input is not a terminal
    - a chat's shell, a background job, a pipe - no person can press Enter, and
    input() on an open pipe waits for ever. On 2026-12-21 a validate run with no
    negative leg sat 10+ minutes after Revit had answered, and read as the
    fragment hanging in Revit. EOFError is what every caller already treats as
    "skipped", so the record says NOT ESTABLISHED rather than waiting.
    """
    stdin = sys.stdin
    try:
        interactive = stdin is not None and stdin.isatty()
    except (AttributeError, ValueError):
        interactive = False
    if not interactive:
        print("(no keyboard here - standard input is not a terminal, so this does")
        print(" not wait. Give the negative leg as --negative-set or --negative-in.)")
        raise EOFError("standard input is not a terminal")
    try:
        return raw_input()                                   # noqa: F821
    except NameError:
        return input()


def cmd_release():
    """
    Give this Revit back by hand.

    THE ORDINARY CASE NEEDS NOTHING - `prove` hands back when it finishes. This
    is for the times it could not: a command killed part-way, a chat closed
    mid-job, or a session id that was set for one run and is now being reused.

    IT CANNOT TAKE A REVIT FROM ANOTHER CHAT. The bridge only lets the holder
    give up its own claim, so running this while somebody else is working says
    so and changes nothing. The one thing that frees another chat's session is
    still the Heron button, which is a person deciding at the machine.

    TWO THINGS ARE HANDED BACK, BECAUSE TWO THINGS ARE HELD - row 5b-1993.
    The LEASE on the Revit is the person's (`client`, D-22) and `release`
    frees it; the HOLD on a model is the conversation's (`conversation`,
    D-141) and only `release_models` frees it. This used to send `release`
    alone, so a series run with HERON_CONVERSATION_ID set - which is not
    handed back at each exit (hand_back_models) - kept its model held after
    `release` said "Nothing to hand back", and every other chat was refused
    for three quiet minutes (seen five times on 2026-11-23, Revit 2020).
    So the models go first, then the lease: `release_models` passes the
    lease like any request, and claiming after giving it up would take it
    back. The add-in frees only this conversation's holds, so run this with
    the series' own HERON_CONVERSATION_ID; without it this command is a
    conversation of its own and holds no model.
    """
    # This one needs a pipe. Said here rather than in main(), so that a
    # command line nobody could run anywhere is refused on its own terms
    # first (FRAGMENT-ISSUES row 160).
    if refuse_off_windows():
        return 2

    live, starting, _, mismatched = discover()
    if not live and starting:
        print("Revit is still starting - its bridge is not answering yet.")
        report_mismatched(mismatched)
        return 1
    if not live:
        print("No Revit is connected.")
        report_mismatched(mismatched)
        return 1

    for index, bridge in enumerate(live, 1):
        print(describe(bridge, index))
        # The model's own Revit thread answers this one, so it is given the
        # wait batch-prove gives it, not the bridge-only two seconds.
        models = bridge.request("release_models", timeout=2.0, response_timeout=20.0)
        print("   models   %s" % _said(models))
        reply = bridge.request("release")
        print("   session  %s" % _said(reply))
        bridge.close()
    if not os.environ.get("HERON_CONVERSATION_ID"):
        print("HERON_CONVERSATION_ID is not set, so this was a conversation of its own and "
              "held no model. To free a series' models, run this with the series' own "
              "HERON_CONVERSATION_ID.")
    return 0


def _said(reply):
    """One reply to `release` or `release_models`, as one line for a person."""
    if reply is None:
        return "no reply"
    if reply.get("error") == "unknown_op":
        # An add-in from before D-141 has no model hold to free.
        return "this add-in keeps no model hold, so there was none to free."
    return reply.get("message") or reply.get("error") or "no message"


def cmd_stop(session=None):
    """
    Stop Heron in ONE Revit, and the fragment that Revit is running now.

    D-129. The add-in answers `stop` on a bridge thread, before anything is
    queued, so it reaches a Revit whose own thread is held by a job that will
    not end: the job stops at its next check and is rolled back, and the chat
    waiting on it is told so. Heron then stays stopped - nothing that changes a
    model is sent - until Revit is restarted. Nothing here can resume it, on
    purpose.

    ONLY THE CHAT THAT HOLDS A REVIT CAN STOP IT. The add-in answers `stop`
    after the lease, so run this with that chat's HERON_CLIENT_ID; with any
    other it is refused `session_in_use` while another chat holds the Revit,
    which this prints as it is.

    IT HANDS BACK ONLY WHAT IT TOOK. A `stop` sent to a Revit nobody held
    claims the lease, as every request does, and this gives it back. With
    HERON_CLIENT_ID set the lease is the chat's own, mid-job, and handing it
    back would cut that chat off - so it is left alone.

    ONE REVIT, ALWAYS NAMED - Q-71, decided 2026-11-15. This sent `stop` to
    every connected Revit until row 5b-1094: on 2026-10-18 a stop meant for
    Revit 2024 was refused there and taken by another chat's idle Revit
    2020, which then refused every change until it was restarted. Then it
    asked for `--session` only when two were connected. A stop lasts until
    Revit restarts, and the one Revit connected can be another chat's, idle,
    so with no `--session` NOTHING is sent and every Revit is listed - one
    or more - to choose from. A stop is a choice, never a broadcast.

    THE REQUEST NAMES THE REVIT TOO. It is `stop_session`, carrying the
    session as the add-in names itself - release and process id, "2024/63712"
    - read from that Revit's own discovery record; the add-in stops only
    when it is its own, and refuses the old `stop`, which named none. An
    add-in from before that change stops on `stop` from anyone and does not
    know `stop_session`, so it answers unknown_op - or, while a job holds
    its thread, queues it behind that job and is busy - and is NOT stopped.
    That is said here as what it is: that Revit's Heron is older.
    """
    if refuse_off_windows():
        return 2

    live, starting, _, mismatched = discover()
    if not live and starting:
        print("Revit is still starting - its bridge is not answering yet.")
        report_mismatched(mismatched)
        return 1
    if not live:
        print("No Revit is connected.")
        report_mismatched(mismatched)
        return 1

    if session is None:
        print("A stop must name the Revit it is for. Connected:")
        print("")
        for b in live:
            print("  --session %-8s Revit %s" % (b.pid, b.revit_version))
        print("")
        print("Nothing was sent, so no Revit was stopped. A stop lasts until that")
        print("Revit is restarted, so it goes only to the one you name, e.g.:")
        print("  stop --session %s" % live[0].pid)
        return 2

    live, refusal = only_session(live, session)
    if refusal is not None:
        print(refusal)
        print("")
        print("Nothing was sent, so no Revit was stopped. A stop lasts until that")
        print("Revit is restarted, so it goes only to the one you name.")
        return 2

    borrowed = bool(os.environ.get("HERON_CLIENT_ID"))
    failed = 0
    for index, bridge in enumerate(live, 1):
        # The configured wait, not a literal of its own: the add-in answers
        # `stop_session` at once, so a shorter one would buy nothing, and
        # tests/test_config_and_health.py keeps literals to `release`.
        reply = bridge.request("stop_session", timeout=2.0, op_args={
            "session": "%s/%s" % (bridge.revit_version, bridge.pid)})
        if reply is None:
            failed += 1
            print("%s  no reply" % describe(bridge, index))
        elif reply.get("error") in ("unknown_op", "revit_busy"):
            # An add-in from before Q-71's change: it does not know the named
            # stop, or queued it behind the job its thread is running - an
            # unknown name is refused only on Revit's thread (row 5b-1742). The
            # new add-in answers it before the queue, so is never busy for it.
            failed += 1
            print("%s  The Heron add-in in Revit %s, session %s is older than this one and "
                  "does not take a stop that names its Revit. Nothing was stopped. "
                  "Updating Heron in that Revit adds it."
                  % (describe(bridge, index), bridge.revit_version, bridge.pid))
        else:
            if not reply.get("ok"):
                failed += 1
            print("%s  %s" % (describe(bridge, index),
                              reply.get("message") or reply.get("error")))
        if not borrowed:
            bridge.release()
        bridge.close()
    return 1 if failed else 0


def cmd_doctor():
    """
    Self-diagnostics - the prototype of HERON-OPS-DIA-005.

    Everything needed to explain a failure, in one paste. Reports what it
    found rather than what it expected, so the output is useful even when
    the conclusion is wrong.
    """
    # This one needs a pipe. Said here rather than in main(), so that a
    # command line nobody could run anywhere is refused on its own terms
    # first (FRAGMENT-ISSUES row 160).
    if refuse_off_windows():
        return 2

    import platform

    print("Heron doctor")
    print("=" * 60)
    print("")
    print("Environment")
    print("  python          %s" % sys.version.split()[0])
    print("  os              %s" % platform.platform())
    print("  LOCALAPPDATA    %s" % os.environ.get("LOCALAPPDATA", "(not set)"))
    print("")

    print("Discovery directory")
    print("  path            %s" % DISCOVERY_DIR)
    print("  exists          %s" % os.path.isdir(DISCOVERY_DIR))
    entries = []
    if os.path.isdir(DISCOVERY_DIR):
        entries = [f for f in sorted(os.listdir(DISCOVERY_DIR)) if f.endswith(".json")]
        print("  files           %s" % (", ".join(entries) if entries else "(none)"))
    print("")

    if not entries:
        print("  No Revit has announced itself.")
        print("")
        print("  Most likely, in order:")
        print("    1. Revit is not running.")
        print("    2. Revit is running but the Heron button was never pressed.")
        print("       A Revit that was never connected is invisible here, by design.")
        print("    3. The add-in did not load. Check the log below.")
        print("")

    print("Bridges")
    closing = []
    for name in entries:
        path = os.path.join(DISCOVERY_DIR, name)
        try:
            with open(path, "r", encoding="utf-8") as fh:
                record = json.load(fh)
        except (OSError, ValueError) as exc:
            print("  %s  UNREADABLE: %s" % (name, exc))
            continue

        # VALID JSON THAT IS NOT AN OBJECT (`null`, `[]`, a bare number) IS
        # UNREADABLE TOO. It used to reach `Bridge(record, path)`, which raised
        # AttributeError on `record.get` - a traceback from the one command that
        # exists to say what is wrong, with every file after it left unreported
        # (row 5b-2120; the same shape `discover()` handles, row 5b-2102).
        if not isinstance(record, dict):
            print("  %s  UNREADABLE: the file holds %s, not a record"
                  % (name, type(record).__name__))
            continue

        bridge = Bridge(record, path)
        print("  %s" % name)
        print("    pipe          %s" % bridge.pipe_name)
        print("    revit         %s" % bridge.revit_version)
        print("    addin         %s" % bridge.addin_version)
        closing.append(bridge)
        agreed = bridge.protocol_version == PROTOCOL_VERSION
        print("    protocol      %s (this client expects %s)%s"
              % (bridge.protocol_version, PROTOCOL_VERSION,
                 "" if agreed else "   MISMATCH - restart that Revit"))
        if not agreed:
            print("    ping          not attempted; Heron will not talk across protocols")
            continue

        # NO PIPE NAME, NOTHING TO CALL: `request` would raise TypeError out of
        # `pipe_path` (row 5b-2120), the same record `discover()` files as
        # damaged rather than starting.
        if not has_pipe_name(bridge):
            print("    ping          not attempted; the record has no usable pipe name")
            continue

        reply = bridge.request("ping")
        if reply is not None:
            print("    ping          %s" % reply)
        else:
            alive = bridge_process_is_running(bridge.pid)
            if alive is True:
                print("    ping          no reply, but process %s IS running" % bridge.pid)
                print("                  Revit is probably still starting up.")
            elif alive is False:
                print("    ping          no reply, and process %s is gone - stale entry" % bridge.pid)
            else:
                print("    ping          no reply, and could not determine whether %s is running"
                      % bridge.pid)
    print("")

    for bridge in closing:
        bridge.close()

    log = newest_log()
    print("Add-in log")
    print("  path            %s" % (log or os.path.join(LOG_DIR, "addin-<date>.log")))
    if log and os.path.exists(log):
        try:
            with open(log, "r", encoding="utf-8", errors="replace") as fh:
                tail = fh.readlines()[-15:]
            print("  last %d lines:" % len(tail))
            for line in tail:
                print("    %s" % line.rstrip())
        except OSError as exc:
            print("  unreadable: %s" % exc)
    else:
        print("  NOT FOUND - the add-in has never started.")
        # ASKED OF THE LIST HeronPaths WROTE, never spelled here (row 5b-1746).
        try:
            manifest = ntpath.join(heron_folder("RevitAddins", {"release": "<version>"}),
                                   "Heron.addin")
        except LookupError as exc:
            manifest = "(not known: %s)" % exc
        print("  That means Revit did not load it. Check that the manifest is at:")
        print("    %s" % manifest)
    print("")
    print("=" * 60)
    print("Paste all of the above when reporting a problem.")
    return 0


def utf8_output(streams=None):
    """This command line's output as UTF-8, a character it cannot hold replaced.

    ROW 5b-1487. A label out of the model - the Greek delta of a pressure
    drop - is printed as it came, and on the owner's laptop `print` encoded it
    in cp1252, which has no such character. `try-once` died in `print_items`
    with UnicodeEncodeError AFTER the modeller had pressed Keep and the record
    was written: a traceback where "Recorded ..." belonged. UTF-8 is what
    stops the crash, and what `tools/batch-prove.py` decodes this command's
    output as; `errors="replace"` is for the lone surrogate UTF-8 cannot hold.
    A stream that cannot be reconfigured - a test's StringIO - is left as it
    is.

    Called by `main`, never at import: the MCP server imports this module, and
    its stdout is the protocol's, not this file's to change.
    """
    for stream in (sys.stdout, sys.stderr) if streams is None else streams:
        try:
            stream.reconfigure(encoding="utf-8", errors="replace")
        except (AttributeError, ValueError):
            pass


def main(argv):
    utf8_output()

    # NO PLATFORM CHECK HERE. It used to be the first two lines, and it
    # answered "this needs Windows" to command lines that were wrong on every
    # platform - see refuse_off_windows, and FRAGMENT-ISSUES row 160. Each
    # command that needs a pipe refuses for itself, after the arguments have
    # been read.
    if len(argv) < 2:
        return cmd_list()
    if argv[1] == "ping":
        return cmd_ping(argv[2] if len(argv) > 2 else None)
    if argv[1] == "count":
        return cmd_count(argv[2] if len(argv) > 2 else None)
    if argv[1] == "doctor":
        return cmd_doctor()
    if argv[1] == "release":
        return cmd_release()
    if argv[1] == "stop":
        # Read here, so a word that is not a session is refused before
        # anything is discovered or sent - never taken as one (row 5b-1094).
        rest, session = pull_session(argv[2:])
        if rest:
            print("stop takes only --session <pid>, which Revit to stop:")
            print("  stop --session 63712")
            print("Nothing was sent to Revit.")
            return 2
        return cmd_stop(session=session)
    if argv[1] == "plan":
        # plan <plan.json> [--out record.json] [--session pid] - row 141.
        rest, session = pull_session(argv[2:])
        out = None
        if "--out" in rest:
            at = rest.index("--out")
            if at + 1 >= len(rest):
                print("--out needs a path for the run record.")
                return 2
            out = rest[at + 1]
            rest = rest[:at] + rest[at + 2:]
        if len(rest) != 1:
            print("plan takes one plan file: plan <plan.json> [--out record.json]")
            print("tools/run-skill.py writes the plan file from a skill's job.")
            return 2
        return cmd_plan(rest[0], out=out, session=session)
    if argv[1] == "prove":
        rest, pairs, _, _, _ = pull_values(argv[2:])
        if rest is None:
            return 2
        # --keep-going sends the steps after a failed one anyway (row 148).
        keep_going = "--keep-going" in rest
        rest = [r for r in rest if r != "--keep-going"]
        # --keep-chain lets a step that takes two sets fill both from what the
        # step before left - as validate --keep-chain does (row 129).
        keep_chain = "--keep-chain" in rest
        rest = [r for r in rest if r != "--keep-chain"]
        # prove --in "Project1" report-level-elevations ...  reads a model that is open
        # but not necessarily the one in front.
        rest, session = pull_session(rest)
        in_document = None
        if len(rest) >= 2 and rest[0] == "--in":
            in_document = rest[1]
            rest = rest[2:]
        if not rest:
            print("Which fragments? e.g. prove report-level-elevations list-grids")
            print("               or  prove --in \"Project1\" report-level-elevations")
            print("  --keep-going   send the steps after a failed one anyway")
            print("  --keep-chain   let a step that takes two sets of elements fill both")
            print("                 from the one set the step before left, as")
            print("                 validate --keep-chain does; without it the chain")
            print("                 is reset before such a step (row 129)")
            return 2
        values = caller_values(pairs)
        if values is None:
            return 2
        return cmd_prove(rest, in_document, values, session=session,
                         keep_going=keep_going, keep_chain=keep_chain)
    if argv[1] == "fragment":
        rest, pairs, _, _, _ = pull_values(argv[2:])
        # --write runs it inside a transaction so a MODIFY fragment can run.
        # --apply is the separate, deliberate act of KEEPING what it did; on
        # its own --apply means nothing, because a read has nothing to keep.
        writing = rest is not None and "--write" in rest
        apply_it = rest is not None and "--apply" in rest
        expect = None
        if rest is not None:
            for i, token in enumerate(rest):
                if token == "--expect-from" and i + 1 < len(rest):
                    expect = rest[i + 1]
                    break
            if expect is not None:
                at = rest.index("--expect-from")
                rest = rest[:at] + rest[at + 2:]
            # --allow-publish is validate's flag. Proving notes type it here
            # too, and it changes nothing: a PUBLISH or ADMIN fragment already
            # goes as its own operation, behind its switch in Revit.
            rest = [r for r in rest if r not in ("--write", "--apply", "--allow-publish")]
        if rest is None or not rest:
            print("Which fragment? e.g. report-level-elevations")
            print("  --in \"Doc\"              run against a model that is open but not")
            print("                          in front - before the fragment name, as")
            print("                          with validate. Writes too, --apply included")
            print("  --view \"Level 1\"        a view the fragment asks the caller for")
            print("  --set name=value        any other value it asks for")
            print("  --session <pid>         which Revit, when more than one is connected")
            print("  --write                 run a MODIFY fragment, in a transaction. A")
            print("                          PUBLISH or ADMIN one goes as its own operation,")
            print("                          refused unless its switch is on in Revit")
            print("  --write --apply         ...and KEEP what it did. A change to the model is")
            print("                          one undo entry; a file, a save or a sync is")
            print("                          past any Undo.")
            print("                          Whatever its status (D-249); refused only")
            print("                          when its card cannot be read")
            print("  --expect-from <fragment>  consume what THAT fragment left, instead")
            print("                          of resetting. Refused if something else")
            print("                          left it. Add \"where k=v\" to check its")
            print("                          inputs too:")
            print("                            --expect-from \"filter-elements-by-category")
            print("                             where category=Pipes\"")
            return 2
        if apply_it and not writing:
            print("--apply only means something with --write. A read leaves nothing to keep.")
            return 2
        rest, session = pull_session(rest)
        # fragment --in "Doc" <name> ...  the same place validate and prove
        # read it: in front of the fragment name.
        in_document = None
        if rest and rest[0] == "--in":
            if len(rest) < 2:
                print("--in needs the title of an open document after it")
                return 2
            in_document = rest[1]
            rest = rest[2:]
        # --in AFTER the name is refused, not ignored. Ignored, it would send
        # the run - a kept write among them - to whatever window is in front.
        if "--in" in rest[1:]:
            print("--in goes before the fragment name:")
            print("  fragment --in \"Project1\" %s ..." % rest[0])
            print("Nothing was sent to Revit.")
            return 2
        if not rest:
            print("Which fragment? e.g. report-level-elevations")
            print("               or  fragment --in \"Project1\" report-level-elevations")
            return 2
        # ONE NAME, AND NOTHING LEFT OVER. What was left used to be dropped
        # without a word, so a mistyped `--veiw "Level 3"` ran - and, with
        # --write --apply, KEPT - a change the caller had not asked for.
        if len(rest) > 1:
            print("Not understood: %s" % " ".join(rest[1:]))
            print("fragment runs one fragment. A value it asks for is --set name=value,")
            print("a view is --view \"Level 1\"; run `fragment` alone for the whole list.")
            print("Nothing was sent to Revit.")
            return 2
        values = caller_values(pairs)
        if values is None:
            return 2
        return cmd_fragment(rest[0], values, writing, apply_it, session=session,
                            expect=expect, in_document=in_document)
    if argv[1] == "try-once":
        # D-119. No --write and no --apply: the operation is always the change
        # path, and whether anything stays is the modeller's Keep, never a flag.
        rest, pairs, _, _, _ = pull_values(argv[2:])
        if rest is None:
            return 2
        rest, session = pull_session(rest)
        # `--in "Doc"` WHEREVER IT STANDS, as `--session` is read - row
        # 5b-1487. It was read only in front of the fragment's name, so
        # `try-once <fragment> --in "Doc"` printed the usage and sent nothing.
        in_document = None
        if "--in" in rest:
            at = rest.index("--in")
            if at + 1 >= len(rest):
                print("--in needs the title of an open document after it")
                return 2
            in_document = rest[at + 1]
            rest = rest[:at] + rest[at + 2:]
        if len(rest) != 1 or rest[0].startswith("--"):
            print("Which DRAFT fragment? e.g. try-once rename-views-by-level")
            print("  --in \"Doc\"         name the model - it must still be the one in front")
            print("  --view \"Level 1\"   a view the fragment asks the caller for")
            print("  --set name=value   any other value it asks for")
            print("  --session <pid>    which Revit, when more than one is connected")
            print("It runs once, for real, on the model in front. Revit then shows")
            print("the result and asks Keep or Discard; nothing stays unless Keep is")
            print("pressed. Only a DRAFT at risk MODIFY, and never a version already kept.")
            return 2
        values = caller_values(pairs)
        if values is None:
            return 2
        return cmd_try_once(rest[0], values, session=session, in_document=in_document)
    if argv[1] == "validate":
        rest, pairs, negatives, setup_pairs, negative_setup_pairs = pull_values(argv[2:])
        if rest is None:
            return 2
        # --write proves a MODIFY fragment. `apply` is never sent from here, so
        # both phases run for real and are rolled back: the record is what the
        # fragment DID, and the model ends untouched.
        writing = "--write" in rest
        rest = [r for r in rest if r != "--write"]
        # --keep-chain keeps what the setup chain left, instead of resetting it
        # before the fragment under test. Defect row 11, and OPT-IN because the
        # chain outranks the selection - see cmd_validate.
        keep_chain = "--keep-chain" in rest
        rest = [r for r in rest if r != "--keep-chain"]
        # --allow-publish runs a fragment declaring PUBLISH or ADMIN. Refused
        # without it; see the note beside the check in cmd_validate.
        allow_publish = "--allow-publish" in rest
        rest = [r for r in rest if r != "--allow-publish"]
        # --kept takes the positive case from the run the modeller KEPT through
        # try-once, instead of running it again (D-120). Needs --write.
        kept = "--kept" in rest
        rest = [r for r in rest if r != "--kept"]
        # --setup names a fragment to run BEFORE each phase, repeatable and in
        # order. It re-makes the arrangement - typically filter-elements-by-category
        # then set-selection - because a rolled-back write clears the selection.
        rest, session = pull_session(rest)
        setup = []
        # --vary NAME=a,b,c PROVES A FRAGMENT THAT CANNOT COME BACK EMPTY.
        # D-53: some fragments describe whatever they are handed, so no
        # arrangement makes the answer empty and D-30's negative leg cannot be
        # met by one - COUNT_ELEMENTS is the example the decision was written
        # against. The leg is met instead by the answer FOLLOWING the input
        # across several different inputs. NEEDS-CHECKING Group W names the
        # three fragments this unblocks and the three skills behind them.
        #
        # `heron_validate` HAS JUDGED THIS SINCE THE DECISION WAS WRITTEN and
        # nothing produced it. It reads `record["tracking"]`, refuses fewer
        # than three rows in those words, refuses rows that all came back the
        # same, and writes the negative text itself. Only the RUNNING half was
        # missing, which is why this is an addition rather than a mechanism.
        vary, vary_field = None, None
        setup, cleaned, skip = [], [], False
        for index, token in enumerate(rest):
            if skip:
                skip = False
                continue
            if token == "--setup":
                if index + 1 >= len(rest):
                    print("--setup needs a fragment name after it")
                    return 2
                setup.append(rest[index + 1])
                skip = True
                continue
            if token == "--vary":
                if index + 1 >= len(rest):
                    print("--vary needs NAME=value,value,value after it -")
                    print("or NAME=a|b|c when a value has commas in it")
                    return 2
                vary = rest[index + 1]
                skip = True
                continue
            if token == "--vary-field":
                if index + 1 >= len(rest):
                    print("--vary-field needs the name of a declared result")
                    return 2
                vary_field = rest[index + 1]
                skip = True
                continue
            cleaned.append(token)
        rest = cleaned

        if vary:
            # THE FIELD IS NAMED AND NEVER GUESSED. Which result has to follow
            # the input is knowledge OF THE FRAGMENT, and `generate-jobs.py`
            # leaves `expect:` blank for the same reason. Picking the first
            # declared result here would quietly track an accounting counter on
            # some fragment and call the answer proved.
            if not vary_field:
                print("--vary needs --vary-field too: name the ONE declared")
                print("result that has to follow the input. Guessing it is how")
                print("a tracking set follows a counter and reads as a proof.")
                return 2
            if "=" not in vary:
                print("--vary takes NAME=value,value,value - at least three")
                print("values, because two cannot show an answer FOLLOWING an")
                print("input (D-53, and heron_validate refuses two by name).")
                return 2
        options = {"in_document": None, "cross": None, "negative_in": None,
                   "out": None}
        flags = {"--in": "in_document", "--cross": "cross",
                 "--negative-in": "negative_in", "--out": "out"}
        while len(rest) >= 2 and rest[0] in flags:
            options[flags[rest[0]]] = rest[1]
            rest = rest[2:]
        if len(rest) != 1:
            print("Which fragment? e.g. validate report-level-elevations")
            print("  --in \"Doc\"           run against a model that is open but not in front")
            print("  --negative-in \"Doc\"  take the negative case from a second model")
            print("  --cross count_elements | duct")
            print("  --view \"Level 1\"     a view the fragment asks the caller for")
            print("  --set name=value     any other value it asks for")
            print("  --negative-view \"X\"  the view for the NEGATIVE case - one that")
            print("                       should NOT have what this reports")
            print("  --negative-set n=v    any other value for the negative case")
            print("  --allow-publish       run a PUBLISH or ADMIN fragment. Refused")
            print("                        without it - proving one is a decision.")
            print("                        Needs --write too, and Revit refuses it")
            print("                        unless Publish or Admin is on, with Changes")
            print("  --write               a MODIFY fragment - both phases run inside a")
            print("                        transaction and are ROLLED BACK, keeping nothing")
            print("  --setup <fragment>    run this BEFORE each phase to re-make the")
            print("                        arrangement. Repeatable, in order. A rolled-back")
            print("                        write clears the selection, so a selection-based")
            print("                        write needs it: --setup filter-elements-by-category")
            print("                        --setup set-selection")
            print("                        With --write a step that changes the model runs")
            print("                        last, so one that reads typed after it is refused")
            print("  --keep-chain          keep what the setup chain left, instead of")
            print("                        resetting it. Needed when the setup PRODUCES a")
            print("                        value the fragment consumes - the selection")
            print("                        survives a reset and a value does not. Needs")
            print("                        --setup, and changes what binds: the chain")
            print("                        outranks the selection")
            print("  --kept                the positive case is the run the modeller KEPT")
            print("                        through try-once - not run again. Only the")
            print("                        negative and the second route run. Needs --write")
            return 2
        values = caller_values(pairs)
        if values is None:
            return 2
        negative_values = caller_values(negatives)
        if negative_values is None:
            return 2
        # ROW 142. Absent, these are empty and every setup step gets exactly
        # what the fragment gets - which is what happened before this existed.
        setup_values = caller_values(setup_pairs)
        if setup_values is None:
            return 2
        negative_setup_values = caller_values(negative_setup_pairs)
        if negative_setup_values is None:
            return 2
        return cmd_validate(rest[0], session=session, values=values,
                            negative_values=negative_values,
                            setup_values=setup_values,
                            negative_setup_values=negative_setup_values,
                            vary=vary, vary_field=vary_field,
                            writing=writing,
                            setup=setup, keep_chain=keep_chain,
                            allow_publish=allow_publish, kept=kept, **options)

    print(__doc__.strip())
    return 2


def hand_back_models():
    """
    A command line is done: free the models it held, so the next command -
    which is a conversation of its own (D-141) - is not refused for three
    minutes by this one.

    ONLY WHAT IT TOOK, the rule cmd_stop keeps for the lease. With
    HERON_CONVERSATION_ID set the conversation is borrowed - batch-prove's,
    which hands back at the end of the batch, or a person's series of
    commands - and its holds are left for its owner. Best effort, like
    Bridge.release: a hand-back that fails costs a wait, never the command's
    answer. The add-in frees only this conversation's holds, so this cannot
    free another chat's model.

    AND A LEASE THE COMMAND GAVE UP IS GIVEN UP AGAIN, because asking for the
    models back claimed it (_LEASE_GIVEN_UP). Only that one: a command that
    kept its lease - the chat's own, under HERON_CLIENT_ID - keeps it here,
    and the add-in lets nobody hand back a lease another chat holds.
    """
    if os.environ.get("HERON_CONVERSATION_ID"):
        return
    asked = list(_ASKED.values())
    _ASKED.clear()
    for bridge in asked:
        try:
            answer = bridge.request("release_models", timeout=2.0, response_timeout=10.0)
            if answer is not None and bridge.pid in _LEASE_GIVEN_UP:
                bridge.release()
        except Exception:                              # noqa: BLE001 - see above
            pass
        finally:
            bridge.close()


if __name__ == "__main__":
    try:
        _code = main(sys.argv)
    finally:
        hand_back_models()
    sys.exit(_code)
