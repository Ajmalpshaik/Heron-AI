#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  tool
# See docs/29-metadata-standard.md

"""
The adapter boundary, checked BEFORE the edit lands rather than after.

A PreToolUse hook, wired from .claude/settings.json so it runs in EVERY
session. It reads one proposed Write or Edit from stdin and refuses it if the
new text would put the Revit vendor namespace outside `revit/` - docs/16
section 4, the boundary that keeps the core testable without Revit.

WIRED FROM SETTINGS, NOT FROM THE SKILL - CORRECTED 2026-09-23
--------------------------------------------------------------
Until then the hook was declared in the heron-guard skill's own frontmatter,
which is where gstack keeps its guards. A hook declared there is registered
only when the skill is INVOKED, so in every session that never loaded
heron-guard this file never ran. Proven 2026-09-22 by hand: this script
refused a forbidden edit piped into it, and the same edit made through the
editor in a normal session went straight through. A guard that runs only
when somebody remembers to load it is the gate-somebody-has-to-remember this
file was written to replace, one level up.

So .claude/settings.json wires it now, and the frontmatter declares nothing:
the host runs a skill's copy of a hook SEPARATELY from the settings' copy, so
declaring it in both places would run it twice. tests/test_heron_guard.py
holds both halves.

EVERY DECISION IS WRITTEN DOWN, AND THE DIARY CANNOT CHANGE ONE
---------------------------------------------------------------
Each allow, deny, crash and switched-off edit appends one line to the hooks'
log outside this repository (.claude/skills/heron-session/bin/hook_log.py
says where, and why it is never a typed path), so tools/hook-report.py can
show from evidence that the guard runs in every session and how often it
refuses. The line is written AFTER the decision is printed, and a diary that
cannot be written is a missing line - never a refusal, and never a crash that
trap 2 below would have to turn into one.

WHY THIS EXISTS AND WHY IT IS NOT check-structure.py
-----------------------------------------------------
It IS check-structure.py's rule. The difference is WHEN.

`tools/check-structure.py` walks the whole repository and is run by a person.
That is the right shape for a full sweep and the wrong shape for a boundary,
because a gate somebody has to remember is a gate that is skipped on the day
it matters. On 2026-09-09 the author of this file broke that exact boundary
while writing a comment EXPLAINING it, and found out only because the gate
happened to be run afterwards. This makes the same rule answer at the moment
the edit is proposed.

The full sweep stays. This is not a replacement - it catches one file's
proposed content, and check-structure.py still catches everything else it
checks and every file that reached disk another way.

THE THREE TRAPS, FROM gstack's check-freeze.sh (docs/33 section 5.7)
--------------------------------------------------------------------
Read at c8f0c4e, MIT. The mechanism is re-authored here, not copied - D-25 -
and in Python rather than bash, because Heron is developed on Windows and a
bash hook would simply not run there.

  1. THE DECISION MUST BE NESTED. A `permissionDecision` at the top level is
     ignored, which "silently no-ops the block" - a hook that looks like it
     works and refuses nothing.

  2. A HOOK THAT DIES IS READ AS PERMISSION. Any unexpected exit with no
     decision on stdout is treated as non-blocking and the edit proceeds. So
     an unexpected failure here prints a DENY rather than dying quietly.

     AN ALLOW PRINTS NOTHING, AND THAT IS NOT THE SAME HOLE. Silence is what
     the host reads as "no objection", which is the outcome an allow wants -
     so the only thing the trap above costs is that a CRASH must not look
     like one. tests/test_heron_guard.py pins both halves: a crash prints a
     deny, and an edit this hook has nothing to say about is "allowed
     silently". This paragraph said "every path out of here prints a
     decision" until 2026-09-21, which the allow path has never done - a
     small thing to be wrong about in the one file whose subject is a hook
     that looks like it works and refuses nothing.

  3. POLARITY IS A DECISION, NOT A DEFAULT. This is deny-tier and fails
     CLOSED, because "a boundary that fails open is not a boundary". gstack's
     `careful` is ask-tier and fails the other way, deliberately.

AND A FOURTH, FOUND 2026-09-23: A CRASH THAT IS NOBODY'S FAULT
-------------------------------------------------------------
Trap 2 makes a crash refuse. So anything that crashes this hook for a reason
unrelated to the boundary refuses an edit that was fine - and on Windows a
piped stdin is decoded in the ANSI code page, which has no character for five
byte values UTF-8 uses constantly. An edit carrying Arabic was refused for
that, in every session. The payload is read as bytes and decoded as UTF-8
now (read_payload), and tests/test_heron_guard.py section 4a sends Arabic
under that code page.

AND ONE ESCAPE HATCH, WHICH IS NOT OPTIONAL FOR A FAIL-CLOSED HOOK
-------------------------------------------------------------------
`HERON_GUARD=off` disables it. A hook that fails closed and cannot be turned
off is one bad edit away from a repository nobody can work in, and the person
who needs the hatch is the person whose tooling is already broken. gstack ships
the same hatch for the same reason.

A SECOND RULE SINCE 2026-11-16: THE OWNER'S SWITCHES ARE NOT AN AI'S TO FLIP
--------------------------------------------------------------------------
D-166 layer 1, accepted by the owner from proposal F45. It was written when
Changes, Admin and Publish were `write.enabled`, `admin.enabled` and
`publish.enabled` in heron.config, in the modeller's own profile - a file every
program running as the modeller can write. Since D-166 layer 2 (2026-11-16) the
three switches are held in Revit's memory (HeronPermissions), set only by the
Settings window and off at every Revit start; a heron.config line naming one
is ignored. The rule is kept as a tripwire for an older add-in and for the
intent. So this also refuses, as it is proposed:

  - a write to a file named heron.config, ANYWHERE on disk, whose new text
    turns one of the three on - the key and one of the four words
    HeronConfig.GetBool reads as true;
  - a shell command that names heron.config and does the same, or names a
    key and the word true (a sed that swaps false for true);
  - a command that writes Heron's administrator policy in the registry,
    SOFTWARE\\Policies\\Heron, layer 3's key - and a .reg file naming it.

Reading the file is allowed, and so is turning a switch OFF: that is the safe
side. The refusal names Settings in Revit and never this file's hatch, because
the reader of a refusal is the AI it refused.

IT IS A TRIPWIRE, NOT A LOCK. A script that writes the file another way, a
host that does not load this repository's settings, and an AI that edits
.claude/settings.json all pass it. D-166 layer 2 is the lock: the switches
leave heron.config. This stays as the line in the diary that says an AI tried.

A THIRD RULE SINCE 2026-12-03: A CARD'S STATUS AND PROOF ARE NOT A CHAT'S TO WRITE
---------------------------------------------------------------------------------
D-228, the owner's answer on issue #910 (row 5b-1155), the same way as D-166's
layer 1. A write that adds or changes a card's `proof:` block, or raises its
`heron-status:` to PROVEN or PRODUCTION with no proof on the card before the
edit, is refused; so is a shell command that edits a card and writes either.
Taking a card down, retiring it and reading it are not. card_check says how.

A FOURTH RULE SINCE 2026-12-26: THE FILE HERON REMEMBERS THE SWITCHES IN
-----------------------------------------------------------------------
D-253. A modeller may ask Heron to remember his switches; they are then kept in
one file, sealed by Windows for him, that only Heron's Settings writes. The seal
does not stop a program that runs as him, and a chat's shell is one - an earlier
copy put back would do. So a write to that file is refused by its name, whatever
is in it, and a command that names it may only look. sealed_check says how.

THE BOUNDARY RULE IS FOR DEVELOPING HERON; THE SWITCH RULES, FOR ANY SESSION HERE
-------------------------------------------------------------------------------
Hooks are the HOST's mechanism and D-01 gives the host orchestration. Nothing
here reaches a Revit model, a fragment, or a user of the add-in. Somebody
typing "select all ducts" never meets this file - but a Claude Code opened in
the Heron folder on the modeller's own PC loads it, and the switch rules are for
that session as much as for a developer's.
"""

import fnmatch
import json
import os
import re
import sys

# THE PATTERN IS A SECOND COPY, AND A TEST PROVES THE TWO AGREE.
#
# tools/check-structure.py owns this rule and cannot be imported: it is a
# script that runs its whole sweep at import time. So the pattern is restated
# here and tests/test_heron_guard.py asserts it is character-for-character the
# one check-structure.py uses. Two copies with a test between them is this
# repository's existing answer to exactly this problem - the same shape
# tests/test_fragment_imports.py uses for the executor's import list.
#
# It is BUILT FROM PARTS rather than written out, because check-structure.py
# greps file TEXT and would fail this very file for containing the string it
# exists to forbid. That is not hypothetical: the first draft of a docstring
# in brain/heron_context.py did it on 2026-09-09 and failed the build.
_VENDOR = "Autodesk" + "." + "Revit"
REVIT_API = re.compile(r"\b" + _VENDOR.replace(".", r"\.") + r"\b")

# Where the vendor namespace is allowed. check-structure.py exempts `revit/`
# because that is the adapter, and `tools/` because a checker has to be able
# to name what it checks. Same two, for the same two reasons.
ALLOWED = ("revit", "tools")


def decision(verdict, reason):
    """The only thing this file ever prints. Trap 1: nested, or ignored."""
    return {
        "hookSpecificOutput": {
            "hookEventName": "PreToolUse",
            "permissionDecision": verdict,
            "permissionDecisionReason": reason,
        }
    }


def proposed_text(tool_input):
    """The text this edit would put in the file, whatever tool is doing it.

    Write carries `content`. Edit carries `new_string`. MultiEdit carries a
    list of edits. A tool this does not recognise contributes no text and is
    allowed - it is not this hook's business, and guessing would be.
    """
    parts = []
    for key in ("content", "new_string"):
        got = tool_input.get(key)
        if isinstance(got, str):
            parts.append(got)
    for edit in tool_input.get("edits") or []:
        if isinstance(edit, dict) and isinstance(edit.get("new_string"), str):
            parts.append(edit["new_string"])
    return "\n".join(parts)


def top_folder(file_path, root):
    """The repository part this path belongs to, or None if it is outside.

    A path outside the repository is not this hook's business. Compared with
    os.path.commonpath rather than startswith, so `/home/user/Heron-AI-other`
    is not mistaken for a file inside `/home/user/Heron-AI`.
    """
    try:
        full = os.path.abspath(file_path)
        if os.path.commonpath([full, root]) != root:
            return None
        rel = os.path.relpath(full, root)
    except (ValueError, TypeError):
        # Different drives on Windows, or a path that is not a string. Either
        # way it is not inside this repository.
        return None
    first = rel.replace("\\", "/").split("/")[0]
    return first or None


def checkout_of(file_path, root):
    """The checkout FILE_PATH belongs to: the nearest folder above it, inside
    ROOT, that holds its own `.git` - a FILE in a linked worktree, a FOLDER in
    a clone - or ROOT when none does.

    FRAGMENT-ISSUES row 5b-1611. A session in `.claude/worktrees/<name>/` runs
    THIS copy, the main checkout's, and every path in its worktree measured
    from here began `.claude` - so an edit to its revit/ was refused as the
    namespace "in .claude". The rule is git's own, the one
    brain/heron_checkout.py's `is_another` reads; restated here because a
    deny-tier hook imports nothing it can fail on.
    """
    try:
        here = os.path.dirname(os.path.abspath(file_path))
        if os.path.commonpath([here, root]) != root:
            return root
    except (ValueError, TypeError):
        return root
    while here != root:
        if os.path.lexists(os.path.join(here, ".git")):
            return here
        parent = os.path.dirname(here)
        if parent == here:
            break
        here = parent
    return root


def check(payload, root):
    """(verdict, reason). The whole rule, so a test can call it directly."""
    tool_input = payload.get("tool_input") or {}
    file_path = tool_input.get("file_path")
    if not isinstance(file_path, str) or not file_path:
        # Not a file-editing tool. Nothing to say about it.
        return "allow", ""

    part = top_folder(file_path, checkout_of(file_path, root))
    if part is None or part in ALLOWED:
        return "allow", ""

    text = proposed_text(tool_input)
    if not text or not REVIT_API.search(text):
        return "allow", ""

    return "deny", (
        "This edit would put the Revit vendor namespace in %s, and it may "
        "appear only inside revit/ or tools/ - docs/16 section 4, the adapter "
        "boundary that keeps the core testable without Revit.\n\n"
        "A COMMENT COUNTS. tools/check-structure.py greps the file's text, so "
        "explaining the rule by quoting it fails the same way writing the code "
        "would. Name the namespace indirectly, or move the code into revit/.\n\n"
        "If this is wrong, HERON_GUARD=off disables this hook." % part
    )


# THE SECOND RULE - D-166 LAYER 1. The three keys are HeronPermissions'
# WriteEnabledKey, AdminEnabledKey and PublishEnabledKey, and the four words are
# the ones HeronConfig.GetBool and heron_config.TRUE_WORDS read as true.
# tests/test_heron_guard.py section 9 reads both of those files and fails when
# these copies drift - the same answer section 6 gives for the namespace.
SWITCH_KEYS = ("write.enabled", "admin.enabled", "publish.enabled")
TRUE_WORDS = ("true", "1", "yes", "on")
CONFIG_NAME = "heron.config"

# The dot may be escaped, as a regular expression in a -replace or a sed has it.
_KEY = r"(?<![\w.])(?:write|admin|publish)\\?\.enabled(?![\w])"
_TRUE = r"(?:true|1|yes|on)(?![\w.])"
_SETS = r"[\"']?\s*[=:]\s*[\"']?\s*"

# A key set to a true word, as a line of the file has it or a script writes it.
SWITCH_ON = re.compile(_KEY + _SETS + _TRUE, re.I)
# A key named at all, and a value set to a true word with no key beside it -
# together they catch an edit or a sed that changes only the value.
SWITCH_KEY = re.compile(_KEY, re.I)
SET_TRUE = re.compile(r"[=:]\s*[\"']?\s*" + _TRUE, re.I)
# No word boundary, on purpose: a replacement written `$1true` or `\1true` has
# none. It is asked only of a command that names the file AND a key.
WORD_TRUE = re.compile(r"true", re.I)
NAMES_CONFIG = re.compile(r"heron\.config", re.I)

# Layer 3's key, and what writes a registry key from a shell. Naming the key
# alone is not enough - reading it is fine, and so is a document about it.
POLICY_KEY = re.compile(r"policies[\\/]+heron(?![\w-])", re.I)
REGISTRY_WRITE = re.compile(
    r"\breg(?:\.exe)?\s+(?:add|delete|import|copy|restore|load)\b"
    r"|\b(?:set|new|remove|rename|copy|clear)-itemproperty\b"
    r"|\b(?:new|remove)-item\b"
    r"|\.(?:setvalue|createsubkey|deletevalue|deletesubkey(?:tree)?)\s*\("
    r"|\bsetvalueex?\s*\(|\bcreatekey(?:ex)?\s*\("
    r"|\bregedit\b", re.I)

SWITCH_REASON = (
    "D-166: this would turn on Changes, Admin or Publish by %s. Those three "
    "switches are the modeller's alone. They are turned on in Revit, in Heron's "
    "Settings (Heron > AI Bridge > Settings), never by editing a file - so ask "
    "the modeller to turn it on there, and nothing else.\n\n"
    "Reading heron.config is allowed, and so is setting a switch to false.")

POLICY_REASON = (
    "D-166: this would change Heron's administrator policy in the Windows "
    "registry (SOFTWARE\\Policies\\Heron). Only the PC's administrator sets it, "
    "by hand - ask them. Reading it is allowed.")


def target_of(tool_input):
    """The file a tool would write: `file_path`, or `path` for Desktop Commander's write_file."""
    for key in ("file_path", "path"):
        got = tool_input.get(key)
        if isinstance(got, str) and got.strip():
            return got
    return None


def name_of(path):
    """The file's own name, lower-case, whichever way its slashes lean."""
    return re.split(r"[\\/]", path.strip().rstrip("\\/"))[-1].lower()


def replaced_text(tool_input):
    """The text an edit replaces - Edit's `old_string`, MultiEdit's edits."""
    parts = []
    got = tool_input.get("old_string")
    if isinstance(got, str):
        parts.append(got)
    for edit in tool_input.get("edits") or []:
        if isinstance(edit, dict) and isinstance(edit.get("old_string"), str):
            parts.append(edit["old_string"])
    return "\n".join(parts)


def command_of(tool_input):
    """A shell's text: `command` for Bash, PowerShell and start_process, `input` for a running one."""
    parts = [tool_input.get(key) for key in ("command", "input")]
    return "\n".join(one for one in parts if isinstance(one, str))


def switch_check(payload):
    """(verdict, reason) for D-166's rule. Allow is ("allow", "")."""
    tool_input = payload.get("tool_input") or {}
    if not isinstance(tool_input, dict):
        return "allow", ""

    target = target_of(tool_input)
    if target:
        name = name_of(target)
        text = proposed_text(tool_input)
        if name == CONFIG_NAME:
            changed = replaced_text(tool_input) + "\n" + text
            if SWITCH_ON.search(text) or (SWITCH_KEY.search(changed)
                                          and SET_TRUE.search(text)):
                return "deny", SWITCH_REASON % ("writing Heron's settings "
                                                "file, %s" % target)
        elif name.endswith(".reg") and POLICY_KEY.search(text):
            return "deny", POLICY_REASON

    command = command_of(tool_input)
    if command:
        if NAMES_CONFIG.search(command) and (
                SWITCH_ON.search(command)
                or (SWITCH_KEY.search(command) and WORD_TRUE.search(command))):
            return "deny", SWITCH_REASON % "a command that writes Heron's settings file"
        if POLICY_KEY.search(command) and REGISTRY_WRITE.search(command):
            return "deny", POLICY_REASON

    return "allow", ""


# THE FOURTH RULE - D-253, beside the second because it is the same promise: the
# switches are the modeller's to press. HeronPaths.RememberedSwitches gives the
# folder and the name; tests/test_heron_guard.py section 9a reads that file and
# fails when these copies drift.
#
#   REFUSED  a file tool whose target has that name, whatever the text - there
#            is no safe side to a file nobody can read;
#            a command line that names it, its folder, or the whole Heron folder
#            it is in, unless EVERY command in the line is on a short list that
#            can only read - whichever of them does the naming, because a pipe or
#            a later command reaches the file without saying its name;
#            and a line this cannot read for certain: an open quote, a comment,
#            a command inside double quotes, a here-document, anything sent to a
#            file.
#   ALLOWED  such a look, and any file that only MENTIONS it.
#
# A GUARD ON WORDS IS NEVER WHOLE. It reads what the line says: not a name put
# together out of pieces, not a script written first, not what another program
# does. The skill's page says what is left.
#
# DELETING IT IS REFUSED TOO, though it turns the memory off and that is the
# safe side: the modeller's own row in Settings does it, and says so.
SEALED_NAME = "heron-switches.sealed"
# The ways a line says %LOCALAPPDATA%, and that a path ends where it stands.
_LOCAL = (r"(?:appdata/local|(?:[$%!]\{?|env:)localappdata[%!}]*|localapplicationdata\)*)")
_ENDS = r"/?\.?(?=$|[\s;|&)}*?,>{])"
NAMES_SEALED = re.compile(
    r"heron-switches(?:\.sealed|\.?[*?])|/heron/state(?![\w-])|" + _LOCAL + "/heron" + _ENDS, re.I)
# Heron put INTO the folder above it - `cp -r kept/Heron ~/AppData/Local/` -
# names both in one command; `cd ~/AppData/Local && rm -rf Heron` in two, where
# only Heron as a word of its own counts. A variable being set is no place.
_ABOVE_IT = re.compile(_LOCAL + _ENDS + r"(?!\s*=[^=])", re.I)
_HERON = re.compile(r"(?<![\w-])heron(?![\w-])", re.I)
# A pattern for what is in that folder: ~/AppData/Local/Her*
_PATTERN = re.compile(_LOCAL + r"/([^\s/;|&)},>]*[*?\[][^\s/;|&)},>]*)", re.I)
_QUOTING = re.compile("[\"'`^]")
_SLASHES = re.compile(r"[\\/]+(?:\.[\\/]+)*")
# NOTHING HERE CAN WRITE, DELETE OR RUN ANOTHER PROGRAM, whatever its options -
# so not sed, less or xargs. git, rg, find and sort can, and _only_looks holds
# them to the ways that cannot.
_LOOKS = frozenset((
    "cat type head tail more ls dir du stat wc grep egrep fgrep rg findstr cmp diff "
    "sha256sum md5sum echo printf cd pwd git find sort "
    "get-content gc get-item gi get-childitem gci test-path get-filehash get-acl "
    "select-string sls resolve-path join-path split-path write-output write-host "
    "select-object select sort-object where-object where "
    "format-list fl format-table ft measure-object measure out-string").split())
# Bash's alone: in PowerShell a [ opens a .NET type, which can do anything.
_BASH_LOOKS = frozenset("test [ [[ true".split())
_GIT_LOOKS = frozenset("grep log show diff status ls-files blame check-ignore".split())
_FIND_DOES = ("-delete", "-exec", "-ok", "-fprint", "-fls")
# What a Where-Object asks: $_.Name -like 'x'.
_ASKED = re.compile(r"\$(?:_|psitem)(?:\.\w+)*$", re.I)
_ASKS = re.compile(r"-[ci]?(?:eq|ne|gt|ge|lt|le|(?:not)?(?:like|match|contains|in))$", re.I)
# Words that stand before a command, or close one, and are not one.
_AROUND = frozenset("if elif elseif then else fi do done not !".split())
# Taken out before a line is read: a variable's braces, and a stream sent
# nowhere, are not commands.
_VARIABLE = re.compile(r"\$\{[\w:]+\}|\$\w+:\w+")
_NOWHERE = re.compile(
    r"(?:[0-9&*]?>>?\s*(?:/dev/null|\$null|nul)|[0-9]>&[0-9])(?=[\s;|&)}]|$)", re.I)
# PowerShell reads these as quotes, and nothing else does.
_ODD_QUOTES = re.compile("[\u2018-\u201f]")

# What each shell calls a quote, and what takes the meaning out of the next
# character. A tool that is neither Bash nor PowerShell could hand its line to
# any of the three, so it has to pass as all of them.
_SHELLS = {
    "bash": ("'\"", "\\"),
    "powershell": ("'\"", "`"),
    "cmd": ("\"", "^"),
}

SEALED_REASON = (
    "D-253: this could write, copy, move or delete the file in which Heron "
    "remembers the modeller's own switches (%s). Only Heron writes it, inside "
    "Revit, when the modeller presses a switch in Heron's Settings (Heron > AI "
    "Bridge > Settings). So ask the modeller to do it there, and nothing else.\n\n"
    "Looking at it is allowed: a line whose every command only reads - ls, cat, "
    "grep, git grep, Test-Path, Get-Item - and that sends nothing to a file.")


def names_sealed(line):
    """
    Whether a line names the file, its folder, or the Heron folder they are in -
    read with its quotes out and its slashes made one, as a shell reads them.
    """
    line = _SLASHES.sub("/", _QUOTING.sub("", line))
    return (bool(NAMES_SEALED.search(line))
            or bool(_HERON.search(line) and _ABOVE_IT.search(line))
            or any("heron" in one.lower() and _ABOVE_IT.search(one) for one in re.split(r"[|;&\r\n]+", line))
            or any(fnmatch.fnmatchcase("heron", one.lower()) for one in _PATTERN.findall(line)))


def _commands(line, shell):
    """
    The commands in a line, each a list of its words, cut where THAT shell cuts
    them - so a | inside quotes is part of a word. None when it cannot be read
    for certain, and None is refused.
    """
    quotes, escape = _SHELLS[shell]
    commands, words, word = [], [], None
    quote, at = "", 0
    while at < len(line):
        one, after = line[at], line[at + 1:at + 2]
        if quote:
            if one == quote:
                quote = ""
            elif quote == '"' and one == escape and shell != "cmd":
                word += after
                at += 1
            elif shell == "cmd" and one in "\r\n":
                return None                       # cmd ends the quote here
            elif quote == '"' and shell != "cmd" and (
                    (one == "$" and after == "(") or (one == "`" and shell == "bash")):
                return None                       # a command inside the text
            else:
                word += one
        elif one in quotes:
            if at and line[at - 1] in "$@":
                return None                       # $'..', $"..", a here-string
            quote, word = one, word or ""
        elif one == escape:
            if after not in ("\r", "\n"):
                word = (word or "") + after
            at += 1
        elif one in ">#" or (one == "<" and (after == "<" or shell == "powershell")):
            return None                           # written to a file, a comment, a here-document
        elif one.isspace() and one not in " \t\r\n":
            return None                           # a space no shell here agrees on
        elif one in "|;&\r\n(){}" or (one == "`" and shell == "bash"):
            if word is not None:
                words.append(word)
            commands.append(words)
            words, word = [], None
        elif one.isspace():
            if word is not None:
                words.append(word)
            word = None
        else:
            word = (word or "") + one
        at += 1
    if quote:
        return None
    if word is not None:
        words.append(word)
    commands.append(words)
    return commands


def _only_asks(words):
    """
    Whether these are only comparisons, joined by -and or -or. Never a call:
    its bracket has cut the words, so what is left of one starts with a $ or a
    type, or is no comparison.
    """
    return len(words) % 4 == 3 and all(
        (_ASKED.match(word), _ASKS.match(word), not word.startswith(("$", "[")),
         word.lower() in ("-and", "-or"))[at % 4]
        for at, word in enumerate(words))


def _only_looks(words, shell):
    """Whether one command, given as its words, can only read."""
    while words and words[0].lower() in _AROUND:
        words = words[1:]
    if not words:
        return True
    # A BARE NAME: ./ls or C:\\x\\grep.exe is a file somebody put there.
    verb = words[0].lower()
    verb = verb[:-4] if verb.endswith(".exe") else verb
    rest = words[1:]
    if shell == "bash" and verb in _BASH_LOOKS:
        return True
    if shell == "bash" and verb == "for":
        # for NAME in WORDS: only a variable is set - to no word that could
        # become an option, further on.
        return rest[1:2] in ([], ["in"]) and not any(word.startswith("-") for word in rest[2:])
    if shell == "powershell" and (verb == "?" or _only_asks(words)):
        return True
    if verb not in _LOOKS or "--%" in rest:
        return False
    if verb == "cd":
        # Standing in its folder, the next command would not have to name it. A
        # variable was taken out of the line before this, and may be the place.
        return not names_sealed(" ".join(rest).replace("VAR", "appdata/local"))
    if verb == "find":
        return not any(word.startswith(_FIND_DOES) for word in rest)
    if verb == "sort" and (shell != "powershell" or words[0].lower() != "sort"):
        # -o writes, and so does Windows' own /o; --compress-program runs one.
        # In PowerShell the bare word is Sort-Object, which can do neither.
        return not any(word.lower().startswith(("--o", "--co", "/o"))
                       or (word.startswith("-") and not word.startswith("--") and "o" in word)
                       for word in rest)
    if verb == "rg":
        return not any(word.startswith(("--pre", "--host")) for word in rest)
    if verb == "git":
        while rest and rest[0] in ("-C", "--no-pager"):
            rest = rest[2 if rest[0] == "-C" else 1:]
        # --output writes; -O, --open-files-in-pager, --ext-diff and --textconv
        # run another program. git takes a long option cut short.
        return bool(rest) and rest[0] in _GIT_LOOKS and not any(
            word.startswith(("--ext", "--textc"))
            or (word.startswith("--o") and word not in ("--oneline", "--only-matching"))
            or (word.startswith("-") and not word.startswith("--") and "O" in word)
            for word in rest[1:])
    return True


def _looks_only(line, tool_name):
    """Whether every command in the line can only read, in each shell that may be handed it."""
    if _ODD_QUOTES.search(line):
        return False
    plain = _NOWHERE.sub(" ", _VARIABLE.sub("VAR", line))
    known = {"Bash": ("bash",), "PowerShell": ("powershell",)}
    for shell in known.get(tool_name, tuple(sorted(_SHELLS))):
        if shell == "powershell" and re.search(r"&\s*\$", plain):
            return False                          # runs whatever the variable says
        commands = _commands(plain, shell)
        if commands is None or not all(_only_looks(words, shell) for words in commands):
            return False
    return True


def sealed_check(payload):
    """(verdict, reason) for D-253's rule. Allow is ("allow", "")."""
    tool_input = payload.get("tool_input") or {}
    if not isinstance(tool_input, dict):
        return "allow", ""

    target = target_of(tool_input)
    if target and name_of(target).startswith(SEALED_NAME):
        return "deny", SEALED_REASON % target

    command = command_of(tool_input)
    if command and names_sealed(command) and not _looks_only(command, payload.get("tool_name")):
        return "deny", SEALED_REASON % "this command names it, or a folder it is in"

    return "allow", ""


# THE THIRD RULE - D-228, the owner's answer on issue #910, 2026-12-03 (row
# 5b-1155). A card's `heron-status:` line and its `proof:` block say whether a
# change from it may be kept (D-117), and the add-in never sees them - so a
# chat that edits them by hand edits the one gate the Python side holds. The
# proof is written by Heron's proving tools - `python brain/heron_validate.py
# accept`, which a PERSON signs - never by a chat's editor.
#
#   REFUSED  a write that adds or changes a card's `proof:` block;
#            a write that raises its status to PROVEN or PRODUCTION when the
#            card held no proof before the edit - a status with nothing under
#            it, the one hand edit D-117 cannot see through;
#            a shell command that edits a card and writes either.
#   ALLOWED  reading them; taking a card DOWN - to DRAFT when its C# changed,
#            DEPRECATED or ARCHIVED when it is retired - and removing a proof,
#            the safe side; and raising a card to PROVEN onto the proof
#            `heron_validate accept` already wrote, unchanged - promotion is
#            a hand edit after the signature (tools/check-signatures.py).
#
# A TRIPWIRE, like the second rule: a script written first and then run, or a
# host that does not load this repository's settings, passes it. The lock is
# the proof's fingerprint, which D-117 checks before anything is kept.
CARD_NAME = "fragment.yaml"
RAISED = ("PROVEN", "PRODUCTION")
STATUS_LINE = re.compile(r"^heron-status:[ \t]*([A-Za-z]+)", re.M)
PROOF_START = re.compile(r"^proof:", re.M)
TOP_KEY = re.compile(r"^[^\s#]", re.M)
# A status written in a command: the LAST one named is the one written - a sed
# `s/old/new/`, a -replace 'old','new', a .replace(old, new).
STATUS_SAID = re.compile(r"heron-status:\s*([A-Za-z]+)", re.I)
PROOF_SAID = re.compile(r"(?:^|[\s'\"\\n])(?:proof:|positive_case:|negative_case:|"
                        r"fingerprint:|second_route:)", re.I)
NAMES_CARD = re.compile(r"fragment\.yaml|brain[\\/]+fragments", re.I)
EDITS_FILE = re.compile(
    r"\bsed\b[^|;&\n]*\s-[a-z]*i|\bperl\b[^|;&\n]*\s-[a-z]*i|-replace\b"
    r"|\b(?:set|add)-content\b|\bout-file\b|\btee\b|>>?\s*[\"']?[^\s|;&]*fragment\.yaml"
    r"|\.write\s*\(|write_text\s*\(|\bopen\s*\([^)]*['\"][wa]", re.I)

CARD_REASON = (
    "D-228: this would %s a Heron card (%s) by hand. A card's proof is written "
    "only by Heron's proving tools - `python brain/heron_validate.py accept`, "
    "signed by a person - and a card is raised to PROVEN only onto a proof "
    "already there. Taking a card down to DRAFT, retiring it, or reading it "
    "is allowed.")


def _proof_block(text):
    """The card's `proof:` block, up to the next top-level key; "" for none."""
    start = PROOF_START.search(text or "")
    if start is None:
        return ""
    rest = text[start.end():]
    following = TOP_KEY.search(rest)
    return text[start.start():start.end() + (following.start() if following else len(rest))].rstrip()


def _status(text):
    found = STATUS_LINE.search(text or "")
    return found.group(1).upper() if found else ""


def _after_edit(tool_input, before):
    """The card's text once this edit has landed, or None when it would not
    land - an old_string not there fails in the editor, so nothing changes."""
    if isinstance(tool_input.get("content"), str):
        return tool_input["content"]
    edits = []
    if isinstance(tool_input.get("old_string"), str) and isinstance(tool_input.get("new_string"), str):
        edits.append((tool_input["old_string"], tool_input["new_string"],
                      bool(tool_input.get("replace_all"))))
    for edit in tool_input.get("edits") or []:
        if isinstance(edit, dict) and isinstance(edit.get("old_string"), str) \
                and isinstance(edit.get("new_string"), str):
            edits.append((edit["old_string"], edit["new_string"], bool(edit.get("replace_all"))))
    if not edits or before is None:
        return None
    text = before
    for old, new, every in edits:
        if old not in text:
            return None
        text = text.replace(old, new) if every else text.replace(old, new, 1)
    return text


def card_check(payload):
    """(verdict, reason) for D-228's rule. Allow is ("allow", "")."""
    tool_input = payload.get("tool_input") or {}
    if not isinstance(tool_input, dict):
        return "allow", ""

    target = target_of(tool_input)
    if target and name_of(target) == CARD_NAME:
        before = None
        try:
            if os.path.isfile(target):
                with open(target, "rb") as handle:
                    before = handle.read().decode("utf-8", "replace")
        except OSError:
            before = None
        after = _after_edit(tool_input, before)
        if after is not None:
            was, now = _proof_block(before or ""), _proof_block(after)
            if now and now != was:
                return "deny", CARD_REASON % ("write the proof of", target)
            status = _status(after)
            if status in RAISED and status != _status(before or "") and not was:
                return "deny", CARD_REASON % ("set heron-status: %s on" % status, target)

    command = command_of(tool_input)
    if command and NAMES_CARD.search(command) and EDITS_FILE.search(command):
        said = STATUS_SAID.findall(command)
        if said and said[-1].upper() in RAISED:
            return "deny", CARD_REASON % ("set heron-status: %s on" % said[-1].upper(),
                                          "a command")
        if PROOF_SAID.search(command):
            return "deny", CARD_REASON % ("write the proof of", "a command")

    return "allow", ""


def read_payload():
    """The host's JSON, read as UTF-8 whatever this console's code page is.

    The host writes UTF-8. On Windows a piped stdin is decoded in the ANSI
    code page instead, and cp1252 has no character for five byte values UTF-8
    uses all the time - Arabic among them - so reading text would crash on
    them. Reading the bytes and decoding them here cannot.
    """
    stream = getattr(sys.stdin, "buffer", sys.stdin)
    raw = stream.read()
    if isinstance(raw, bytes):
        raw = raw.decode("utf-8", "replace")
    return json.loads(raw) if raw.strip() else {}


def diary(verdict, said, session):
    """One line in the hooks' log. Never raises, and never changes a decision.

    Called only after the decision has been printed. Everything here is
    inside one guard, because a failure to write a diary line is not a reason
    for trap 2 to refuse an edit.
    """
    try:
        sys.path.insert(0, os.path.join(
            os.path.dirname(os.path.abspath(__file__)),
            "..", "..", "heron-session", "bin"))
        import hook_log
        hook_log.record("heron-guard", verdict, said, session)
    except Exception:                             # noqa: BLE001 - a diary, not a gate
        pass


def main():
    if os.environ.get("HERON_GUARD", "").lower() in ("off", "0", "false"):
        diary("off", "HERON_GUARD is set to switch the guard off", "")
        return 0

    root = os.path.abspath(
        os.path.join(os.path.dirname(os.path.abspath(__file__)),
                     "..", "..", "..", ".."))
    session = ""
    try:
        payload = read_payload()
        if isinstance(payload, dict):
            session = payload.get("session_id") or ""
        verdict, reason = check(payload, root)
        if verdict == "allow":
            verdict, reason = switch_check(payload)
        if verdict == "allow":
            verdict, reason = sealed_check(payload)
        if verdict == "allow":
            verdict, reason = card_check(payload)
    except Exception as exc:                      # noqa: BLE001 - trap 2
        # TRAP 2: an unexpected death with nothing on stdout is read as
        # PERMISSION, and this hook is deny-tier. So a failure here refuses
        # the edit and says how to get moving again, rather than quietly
        # becoming an allow.
        reason = ("The Heron boundary hook failed (%s: %s) and it is "
                  "deny-tier, so it refuses rather than letting an unchecked "
                  "edit through. Set HERON_GUARD=off to disable it, or fix "
                  ".claude/skills/heron-guard/bin/heron_guard.py."
                  % (type(exc).__name__, exc))
        print(json.dumps(decision("deny", reason)))
        sys.stdout.flush()
        diary("crash", reason, session)
        return 0

    if verdict == "deny":
        print(json.dumps(decision("deny", reason)))
        sys.stdout.flush()
    diary(verdict, reason, session)
    return 0


if __name__ == "__main__":
    sys.exit(main())
