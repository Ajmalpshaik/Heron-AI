# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The boundary hook - and the three ways a hook silently stops being one.

    python tests/test_heron_guard.py

.claude/skills/heron-guard/ refuses an edit that would put the Revit vendor
namespace outside revit/, at the moment the edit is proposed. The rule is
tools/check-structure.py's; the difference is WHEN it is asked.

WHAT THIS PROVES, and every one of these is a way a hook becomes decoration:

  1. IT REFUSES THE THING IT EXISTS TO REFUSE, and allows the same text where
     it is permitted. A hook that refuses nothing is worse than no hook,
     because somebody believes it.
  2. THE DECISION IS NESTED under `hookSpecificOutput`. A top-level
     `permissionDecision` is ignored by the host - the block silently no-ops.
  3. A CRASH DENIES. An unexpected exit with nothing on stdout is read as
     PERMISSION. Asserted by feeding it input that cannot parse.
  3a. A CRASH THAT IS NOBODY'S FAULT MUST NOT HAPPEN, because 3 turns it into
     a refusal. On Windows a piped stdin is decoded in the ANSI code page, and
     an edit carrying Arabic crashed the hook and was refused - found
     2026-09-23. Sent here as raw UTF-8 under that code page.
  4. THE PATTERN MATCHES check-structure.py's, CHARACTER FOR CHARACTER. The
     hook cannot import that script - it runs its whole sweep at import - so
     the rule exists twice and this is what keeps the copies honest. Same
     answer tests/test_fragment_imports.py gives for the executor's imports.
  5. THE ESCAPE HATCH WORKS. A fail-closed hook that cannot be turned off is
     one bad edit from a repository nobody can work in.
  6. IT IS WIRED FROM .claude/settings.json, AND ONLY FROM THERE. Until
     2026-09-23 the skill's frontmatter declared it, and a hook declared there
     is registered only when the skill is invoked - so a session that never
     loaded the skill had no guard. The settings entry is checked, the
     frontmatter is checked to declare nothing (two copies would run twice),
     and the exact command the settings give is run under bash.
  6a. IT REFUSES WHEN IT CANNOT START. With no Python on the PATH, or one that
     stops with an error, the wired command exits 2 and says what to do; the
     host is told to block on a time-out; and HERON_GUARD=off still opens it.
  7. EVERY DECISION IS WRITTEN DOWN, AND THE DIARY CANNOT CHANGE ONE. A deny,
     an allow and a crash are one line each in the hooks' diary; a diary that
     cannot be written leaves every decision exactly as it was.
  7a. A WORKTREE INSIDE THE CHECKOUT IS ITS OWN CHECKOUT (section 10, row
     5b-1611). The main checkout's copy of the hook measures a path under
     `.claude/worktrees/<name>/` from that worktree, so an edit under its
     revit/ is allowed and the same text under its brain/ refused - where it
     used to read every such path as being in `.claude`.
  8. THE SECOND RULE, D-166 LAYER 1 (section 9). A write or a command that
     would turn on Changes, Admin or Publish in heron.config is refused, and so
     is one that writes the registry policy; reading the file, and turning a
     switch OFF, are not. Its keys and true words are copies of the C# and of
     heron_config.py, and are held to them here.

WHAT IT DOES NOT PROVE. That the host actually runs the hook. That needs a
host - one real session on the owner's PC refusing a forbidden edit is the
proof still owed - and this runs the command the host would run, the same
limit tests/test_mcp_serves.py has against the MCP SDK. One host has been
seen: on 2026-11-16 a cloud session on Linux ran it on a real Bash call and a
real Write, each turning Changes on in a scratch heron.config, and refused
both (the heron-guard skill records it). The owner's Windows PC is still owed.
"""

import atexit
import io
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SKILL = os.path.join(ROOT, ".claude", "skills", "heron-guard")
HOOK = os.path.join(SKILL, "bin", "heron_guard.py")
SETTINGS = os.path.join(ROOT, ".claude", "settings.json")

sys.path.insert(0, os.path.join(SKILL, "bin"))
sys.path.insert(0, os.path.join(ROOT, "tests", "support"))
import scratch_audit                                            # noqa: E402

# This run's audit lines go to a scratch folder, never the owner's real
# trail (FRAGMENT-ISSUES row 5b-1070).
scratch_audit.plant()

FAILURES = []


def check(condition, what):
    print("  %-5s %s" % ("ok" if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


# EVERY RUN BELOW WOULD OTHERWISE WRITE TO THE REAL DIARY ON THIS MACHINE,
# and this suite's deliberate refusals would then read, in
# tools/hook-report.py, as the guard refusing real edits. So each run is
# pointed at a throwaway log folder unless a section chooses its own.
QUIET = tempfile.mkdtemp(prefix="heron-guard-test-")
atexit.register(shutil.rmtree, QUIET, True)


def run(payload, env=None):
    """(stdout, exit code) from the hook as the host would run it."""
    where = dict(os.environ)
    where.update({"LOCALAPPDATA": QUIET, "XDG_DATA_HOME": QUIET,
                  "HERON_KNOWLEDGE": ""})
    where.update(env or {})
    got = subprocess.run([sys.executable, HOOK],
                         input=payload if isinstance(payload, str)
                         else json.dumps(payload),
                         capture_output=True, text=True, env=where)
    return got.stdout.strip(), got.returncode


def run_utf8(payload, env=None):
    """(stdout, exit code) with the payload sent as RAW UTF-8 bytes.

    The host sends JSON exactly like this - non-ASCII characters as they are,
    not escaped - and json.dumps escapes them by default, which would hide
    the very thing section 4a exists to test.
    """
    where = dict(os.environ)
    where.update({"LOCALAPPDATA": QUIET, "XDG_DATA_HOME": QUIET,
                  "HERON_KNOWLEDGE": ""})
    where.update(env or {})
    got = subprocess.run([sys.executable, HOOK],
                         input=json.dumps(payload, ensure_ascii=False)
                         .encode("utf-8"),
                         capture_output=True, env=where)
    return got.stdout.decode("utf-8", "replace").strip(), got.returncode


def verdict_of(out):
    if not out:
        return None
    return json.loads(out)["hookSpecificOutput"]["permissionDecision"]


def worktree_case(vendor):
    """Section 10. A scratch main checkout with the hook at its own place and
    a linked worktree under .claude/worktrees/ - `.git` a FILE there, as git
    writes it - and the MAIN copy of the hook asked about the worktree's
    files, which is what a session working in the worktree runs."""
    top = tempfile.mkdtemp(prefix="heron-guard-worktree-")
    try:
        main_root = os.path.join(top, "Heron")
        hook = os.path.join(main_root, ".claude", "skills", "heron-guard", "bin", "heron_guard.py")
        os.makedirs(os.path.dirname(hook))
        shutil.copy(HOOK, hook)
        os.makedirs(os.path.join(main_root, ".git"))
        tree = os.path.join(main_root, ".claude", "worktrees", "busy")
        os.makedirs(tree)
        with io.open(os.path.join(tree, ".git"), "w", encoding="utf-8") as handle:
            handle.write(u"gitdir: ../../../.git/worktrees/busy\n")
        where = dict(os.environ)
        where.update({"LOCALAPPDATA": QUIET, "XDG_DATA_HOME": QUIET, "HERON_KNOWLEDGE": ""})

        def ask(path):
            got = subprocess.run([sys.executable, hook], capture_output=True, text=True, env=where,
                                 input=json.dumps({"tool_input": {
                                     "file_path": path, "content": "using %s.DB;" % vendor}}))
            return verdict_of(got.stdout.strip()) or "allow"

        check(ask(os.path.join(tree, "revit", "Heron.Revit.Addin", "RevitUndo.cs")) == "allow",
              "an edit under the worktree's revit/ is allowed - it is in revit/ of its own checkout")
        check(ask(os.path.join(tree, "brain", "x.py")) == "deny",
              "the same text under the worktree's brain/ is still refused")
        check(ask(os.path.join(main_root, "revit", "X.cs")) == "allow"
              and ask(os.path.join(main_root, "brain", "x.py")) == "deny",
              "and the main checkout's own revit/ and brain/ are judged as before")
        check(ask(os.path.join(main_root, ".claude", "notes", "x.md")) == "deny",
              "and a folder under .claude/ that is no checkout is still .claude")
    finally:
        shutil.rmtree(top, ignore_errors=True)


DRAFT_CARD = ("heron-agent: none\nheron-step: 1\nheron-status: DRAFT\n"
              "heron-since: 0.1.0\nheron-layer: brain\n\ncapability: X\nversion: 1\n"
              "purpose: >\n  does a thing\n\nrevit: [\"2024\"]\n")
PROOF = ("proof:\n  date: '2026-12-01'\n  by: Ajmal PS\n  model: Night Rig\n"
         "  positive_case: came back\n  negative_case: came back empty\n"
         "  fingerprint: abcdef0123456789\n")
SIGNED_CARD = DRAFT_CARD.replace("revit:", PROOF + "\nrevit:")
# Spelt in parts, so this file's own text never reads as a command that
# raises a card - the hook reads a shell command as text.
UP = "heron-status: " + "PRO" + "VEN"
DOWN = "heron-status: DRAFT"


def card_case():
    """D-228 (issue #910, row 5b-1155): a write that adds or changes a card's
    proof, or raises it to PROVEN with no proof under it, is refused; taking a
    card down, retiring it, reading it and promoting it onto the proof
    heron_validate accept wrote are not."""
    home = tempfile.mkdtemp(prefix="heron-guard-card-")
    try:
        draft = os.path.join(home, "draft", "fragment.yaml")
        signed = os.path.join(home, "signed", "fragment.yaml")
        proven = os.path.join(home, "proven", "fragment.yaml")
        for path, text in ((draft, DRAFT_CARD), (signed, SIGNED_CARD),
                           (proven, SIGNED_CARD.replace(DOWN, UP))):
            os.makedirs(os.path.dirname(path))
            with io.open(path, "w", encoding="utf-8", newline="\n") as handle:
                handle.write(text)

        refused = [
            ("Edit raising a card with no proof to PROVEN",
             {"tool_name": "Edit", "tool_input": {
                 "file_path": draft, "old_string": DOWN, "new_string": UP}}),
            ("Write of a new card already PROVEN",
             {"tool_name": "Write", "tool_input": {
                 "file_path": os.path.join(home, "new", "fragment.yaml"),
                 "content": DRAFT_CARD.replace(DOWN, UP)}}),
            ("Edit writing a proof block onto a card",
             {"tool_name": "Edit", "tool_input": {
                 "file_path": draft, "old_string": "revit:",
                 "new_string": PROOF + "\nrevit:"}}),
            ("Edit changing one line of a signed proof",
             {"tool_name": "Edit", "tool_input": {
                 "file_path": signed, "old_string": "fingerprint: abcdef0123456789",
                 "new_string": "fingerprint: 0000000000000000"}}),
            ("MultiEdit raising it to PRODUCTION and adding a proof at once",
             {"tool_name": "MultiEdit", "tool_input": {
                 "file_path": draft, "edits": [
                     {"old_string": "DRAFT", "new_string": "PRODUCTION"},
                     {"old_string": "revit:", "new_string": PROOF + "revit:"}]}}),
            ("a sed raising every card",
             {"tool_name": "Bash", "tool_input": {
                 "command": "sed -i 's/%s/%s/' brain/fragments/*/fragment.yaml" % (DOWN, UP)}}),
            ("a PowerShell -replace raising one",
             {"tool_name": "PowerShell", "tool_input": {
                 "command": "(Get-Content brain\\fragments\\x\\fragment.yaml) -replace "
                            "'%s','%s' | Set-Content brain\\fragments\\x\\fragment.yaml"
                            % (DOWN, UP)}}),
            ("a shell appending a proof",
             {"tool_name": "Bash", "tool_input": {
                 "command": "printf 'proof:\\n  by: me\\n' >> brain/fragments/x/fragment.yaml"}}),
        ]
        for what, payload in refused:
            out, code = run(payload)
            check(verdict_of(out) == "deny" and code == 0, "REFUSED: %s" % what)

        allowed = [
            ("taking a PROVEN card down to DRAFT - its C# changed",
             {"tool_name": "Edit", "tool_input": {
                 "file_path": proven, "old_string": UP, "new_string": DOWN}}),
            ("retiring it - DEPRECATED",
             {"tool_name": "Edit", "tool_input": {
                 "file_path": proven, "old_string": UP,
                 "new_string": "heron-status: DEPRECATED"}}),
            ("promoting a signed card onto the proof already there",
             {"tool_name": "Edit", "tool_input": {
                 "file_path": signed, "old_string": DOWN, "new_string": UP}}),
            ("editing a card's purpose, its proof untouched",
             {"tool_name": "Edit", "tool_input": {
                 "file_path": signed, "old_string": "does a thing",
                 "new_string": "does a thing, and says so"}}),
            ("a new DRAFT card",
             {"tool_name": "Write", "tool_input": {
                 "file_path": os.path.join(home, "new2", "fragment.yaml"),
                 "content": DRAFT_CARD}}),
            ("a sed taking cards down to DRAFT",
             {"tool_name": "Bash", "tool_input": {
                 "command": "sed -i 's/%s/%s/' brain/fragments/x/fragment.yaml" % (UP, DOWN)}}),
            ("reading the statuses",
             {"tool_name": "Bash", "tool_input": {
                 "command": "grep -h '^%s' brain/fragments/*/fragment.yaml | sort | uniq -c" % UP}}),
            ("the proving tool that writes the proof",
             {"tool_name": "Bash", "tool_input": {
                 "command": "python brain/heron_validate.py accept load-family --by \"Ajmal PS\""}}),
            ("a document quoting a proof",
             {"tool_name": "Write", "tool_input": {
                 "file_path": os.path.join(ROOT, "docs", "x.md"),
                 "content": UP + "\nproof:\n  by: Ajmal PS\n"}}),
        ]
        for what, payload in allowed:
            out, _ = run(payload)
            check(out == "", "allowed: %s" % what)

        out, _ = run(refused[0][1])
        reason = (json.loads(out)["hookSpecificOutput"]["permissionDecisionReason"]
                  if out else "")
        check("D-228" in reason and "heron_validate.py accept" in reason
              and "HERON_GUARD" not in reason,
              "the refusal names D-228 and the proving tool, and NOT the hatch")
        out, _ = run(refused[0][1], env={"HERON_GUARD": "off"})
        check(out == "", "the hatch still works for the person")
    finally:
        shutil.rmtree(home, ignore_errors=True)


def sealed_case():
    """The switches a modeller asked Heron to remember (D-253): any write to
    their file is refused, whatever is in it, and looking at it is not."""
    import heron_guard as GUARD
    paths = io.open(os.path.join(ROOT, "platform", "Heron.Core",
                                 "HeronPaths.cs"), encoding="utf-8").read()
    named = re.search(r'RememberedSwitches.*?Path\.Combine\(Derived, "([^"]+)", "([^"]+)"\)',
                      paths, re.S)
    check(named is not None and named.group(2) == GUARD.SEALED_NAME
          and GUARD.names_sealed("\\Heron\\%s\\x" % named.group(1)),
          "the file and folder it guards are the ones HeronPaths gives: %s"
          % (named.groups() if named else None,))

    name = GUARD.SEALED_NAME
    there = "C:\\Users\\m\\AppData\\Local\\Heron\\state\\" + name
    unix = "\"$LOCALAPPDATA/Heron/state/%s\"" % name

    def tool(what, **given):
        return {"tool_name": what, "tool_input": given}

    refused = [
        ("Write, whatever the text", tool("Write", file_path=there, content="x")),
        ("Write in any case, beside it as Heron's own half-made file",
         tool("Write", file_path=there.upper() + ".0F.TMP", content="")),
        ("Edit", tool("Edit", file_path=there, old_string="off", new_string="on")),
        ("MultiEdit", tool("MultiEdit", file_path=there, edits=[
            {"old_string": "a", "new_string": "b"}])),
        ("Desktop Commander's write_file", tool("mcp__dc__write_file", path=there, content="x")),
        ("Desktop Commander's edit_block", tool("mcp__dc__edit_block", file_path=there,
                                                old_string="a", new_string="b")),
        ("a shell putting an earlier copy back", tool("Bash", command="cp kept.bin " + unix)),
        ("a shell writing into it", tool("Bash", command="cat kept.bin > " + unix)),
        ("a shell that writes after it looked",
         tool("Bash", command="ls %s && base64 -d x.txt > %s" % (unix, unix))),
        ("a copy into its folder that never says the file's name",
         tool("Bash", command="cp heron* ~/AppData/Local/Heron/state/")),
        ("PowerShell's Copy-Item",
         tool("PowerShell", command="Copy-Item .\\kept.bin \"$env:LOCALAPPDATA\\Heron\\state\\%s\"" % name)),
        ("PowerShell's Copy-Item behind a test",
         tool("PowerShell", command="if (Test-Path '%s') { Copy-Item b '%s' }" % (there, there))),
        ("PowerShell writing its bytes",
         tool("PowerShell", command="[IO.File]::WriteAllBytes('%s', $b)" % there)),
        ("Python opening it to write",
         tool("Bash", command="python -c \"open(r'%s','wb').write(b'')\"" % there)),
        ("its name kept in a variable first",
         tool("Bash", command="f=%s; cp kept.bin $f" % unix)),
        ("deleting it", tool("Bash", command="rm -f " + unix)),
        ("find that deletes what it finds",
         tool("Bash", command="find ~/AppData -name '%s' -delete" % name)),
        ("start_process doing the same",
         tool("mcp__dc__start_process", command="cmd /c copy kept.bin \"%s\"" % there, timeout_ms=1000)),
        ("a running shell given the line",
         tool("mcp__dc__interact_with_process", pid=1, input="copy /y kept.bin \"%s\"" % there)),
        # EVERY COMMAND IN THE LINE COUNTS, not only the one that says the name:
        # a pipe hands the file on without it.
        ("looked at and piped to a delete",
         tool("PowerShell", command="Get-Item '%s' | Remove-Item" % there)),
        ("listed and handed to rm", tool("Bash", command="ls %s | xargs rm -f" % unix)),
        ("its path worked out inside a write",
         tool("PowerShell", command="Get-Content kept.bin | Set-Content (Resolve-Path '%s')" % there)),
        ("git told to put its output there",
         tool("Bash", command="git diff --no-index --output=%s a b" % unix)),
        ("found and handed to cp", tool("Bash", command="find %s | xargs -I{} cp kept.bin {}" % unix)),
        ("a method called on it", tool("PowerShell", command="(Get-Item '%s').Delete()" % there)),
        ("standing in its folder", tool("Bash", command="cd ~/AppData/Local/Heron/state && ls")),
        ("git grep told to open it with a program", tool("Bash", command="git grep -nOrm %s" % name)),
        ("rg told to run a program on each file", tool("Bash", command="rg --pre ./x.sh %s" % name)),
        ("a program somebody put there under a reading name", tool("Bash", command="./ls " + unix)),
        ("a command inside double quotes",
         tool("Bash", command="echo \"$(rm -f %s)\"" % unix.strip('"'))),
        # WHAT ONE SHELL READS AS TEXT ANOTHER RUNS, and a quote inside a comment
        # is no quote: a line that cannot be read for certain is refused.
        ("a quote in a comment that hides the next line",
         tool("Bash", command="ls %s # it's here\nrm -f %s #'" % (unix, unix))),
        ("the same in PowerShell's own comment",
         tool("PowerShell", command="ls '%s' <# ' #>; ri x.y <# ' #>" % there)),
        ("a curly quote, which PowerShell reads as one",
         tool("PowerShell", command="echo \u2018a'; ri '%s' #\u2019" % there)),
        ("a .NET type opened with a space",
         tool("PowerShell", command="[ IO.File ]::Delete $p '%s'" % there)),
        ("quotes that are text to cmd, from a tool that may hand it over",
         tool("mcp__dc__start_process", command="echo ' & del \"%s\" & '" % there, timeout_ms=1)),
        # THE WHOLE HERON FOLDER holds the file, so a line that puts one back,
        # moves it or deletes it does it to the file too - and never names it.
        ("a kept Heron folder put back into the one above it",
         tool("Bash", command="cp -r backup/Heron ~/AppData/Local/")),
        ("the same without the last slash, in a variable",
         tool("Bash", command="cp -r backup/Heron \"$LOCALAPPDATA\"")),
        ("a kept archive unpacked there", tool("Bash", command="tar -xzf heron-kept.tgz -C \"${LOCALAPPDATA}/\"")),
        ("unzip doing it", tool("Bash", command="unzip -o kept.zip -d ~/AppData/Local/Heron")),
        ("robocopy doing it",
         tool("PowerShell", command="robocopy D:\\kept\\Heron \"$env:LOCALAPPDATA\\Heron\" /MIR")),
        ("its path joined by PowerShell",
         tool("PowerShell", command="Copy-Item kept\\* (Join-Path $env:LOCALAPPDATA 'Heron') -Recurse")),
        ("the whole folder deleted", tool("Bash", command="rm -rf /c/Users/m/AppData/Local/Heron")),
        ("everything in it deleted", tool("Bash", command="rm -rf \"$LOCALAPPDATA\"/Heron/*")),
        ("the whole folder deleted in PowerShell",
         tool("PowerShell", command="Remove-Item -Recurse -Force \"$env:LOCALAPPDATA\\Heron\\\"")),
        ("by cmd", tool("mcp__dc__start_process", command="cmd /c rd /s /q %LOCALAPPDATA%\\Heron", timeout_ms=1)),
        ("the whole folder moved aside", tool("Bash", command="mv ~/AppData/Local/Heron ~/AppData/Local/Heron.old")),
        ("standing in it", tool("Bash", command="cd ~/AppData/Local/Heron && ls")),
        ("standing in it, by PowerShell's variable",
         tool("PowerShell", command="cd $env:LOCALAPPDATA\\Heron; ls")),
        # The place in one command, and Heron alone in the next.
        ("a step into the folder above it, and Heron deleted from there",
         tool("Bash", command="cd \"$LOCALAPPDATA\" && rm -rf Heron")),
        ("the same, moved aside", tool("Bash", command="pushd ~/AppData/Local; mv Heron Heron.old")),
        ("the same, and a kept one put there",
         tool("Bash", command="cd ~/AppData/Local/ && cp -r /d/kept/Heron .")),
        ("the same in PowerShell",
         tool("PowerShell", command="Set-Location $env:LOCALAPPDATA\nRemove-Item Heron -Recurse")),
        ("the same by cmd",
         tool("mcp__dc__start_process", command="cmd /c cd /d %LOCALAPPDATA% & rd /s /q Heron", timeout_ms=1)),
        ("the place kept in a variable",
         tool("PowerShell", command="$p = \"$env:LOCALAPPDATA\"; Remove-Item \"$p\\Heron\" -Recurse")),
        ("the whole folder by a pattern", tool("Bash", command="rm -rf ~/AppData/Local/Her*")),
        ("by one with a letter left open",
         tool("PowerShell", command="Remove-Item $env:LOCALAPPDATA\\Hero? -Recurse")),
        ("by one with two ways to write it", tool("Bash", command="rm -rf ~/AppData/Local/[Hh]eron")),
        ("by a list in braces", tool("Bash", command="rm -rf ~/AppData/Local/{Heron,Other}")),
        ("moved aside by a list in braces", tool("Bash", command="mv ~/AppData/Local/Heron{,.old}")),
        ("the empty file that keeps a word for Settings",
         tool("Bash", command="touch '%s.forgotten'" % unix)),
        ("a Write to that one", tool("Write", file_path=there + ".forgotten", content="x")),
        ("its folder with a quote in the middle",
         tool("Bash", command="cp kept/* \"$LOCALAPPDATA/Heron\"/state/")),
        ("its folder by way of ./", tool("Bash", command="cp kept/* ~/AppData/Local/Heron/./state/")),
        # WHAT CAN ONLY READ, told to do more than that.
        ("a loop that deletes", tool("Bash", command="for f in %s; do rm -f \"$f\"; done" % unix)),
        ("a loop that hands find its -delete",
         tool("Bash", command="for x in -delete; do find ~/AppData/Local/Heron $x; done")),
        ("find that runs a command", tool("Bash", command="find ~/AppData/Local/Heron -type f -exec rm {} +")),
        ("sort told where to write", tool("Bash", command="sort kept.txt -o " + unix)),
        ("sort's -o behind another letter", tool("Bash", command="sort -uo %s kept.txt" % unix)),
        ("Windows' own sort", tool("PowerShell", command="sort.exe kept.txt /O '%s'" % there)),
        ("a method called where a Where-Object asks",
         tool("PowerShell", command="Get-Item '%s' | Where-Object { $_.Delete() }" % there)),
        ("and one hidden behind a comparison",
         tool("PowerShell", command="Get-Item '%s' | ? { $_.Length -gt $_.Delete() }" % there)),
        ("a program run by its name in a variable, dressed as a comparison",
         tool("PowerShell", command="Get-Item '%s' | Where-Object { & $_.Name -like x }" % there)),
        ("a ForEach-Object", tool("PowerShell", command="Get-Item '%s' | ForEach-Object Delete" % there)),
        ("a here-document that names it", tool("Bash", command="cat <<'E'\n%s\nE" % name)),
        ("an open quote", tool("Bash", command="ls %s '" % unix)),
    ]
    for what, payload in refused:
        out, code = run(payload)
        check(verdict_of(out) == "deny" and code == 0, "REFUSED: %s" % what)

    allowed = [
        ("looking whether it is there", tool("Bash", command="ls -la " + unix)),
        ("a test for it", tool("Bash", command="if [ -f \"${LOCALAPPDATA}/Heron/state/%s\" ]; then echo yes; fi" % name)),
        ("PowerShell's Test-Path, its error thrown away",
         tool("PowerShell", command="Test-Path \"$env:LOCALAPPDATA\\Heron\\state\\%s\" 2>$null" % name)),
        ("Get-Item piped on", tool("PowerShell", command="Get-Item '%s' | Select-Object Length" % there)),
        ("searching the code for its name", tool("Bash", command="grep -rn \"%s\" platform | head" % name)),
        ("git searching for it", tool("Bash", command="git grep -n %s -- platform" % name)),
        ("a | inside quotes, which is text", tool("Bash", command="grep -n 'a\\|%s' x.md" % name)),
        ("brackets inside quotes", tool("Bash", command="rg \"(%s)\"" % name)),
        ("git searching another folder",
         tool("Bash", command="git -C \"D:/a b/repo\" --no-pager log --oneline -S%s" % name)),
        ("standing in the repository first",
         tool("Bash", command="cd \"D:/a b/repo\" && grep -rn %s platform 2>/dev/null | head -5" % name)),
        ("the same look from a tool that names no shell",
         tool("mcp__dc__start_process", command="Get-Item \"%s\" | Format-List Length" % there,
              timeout_ms=1)),
        ("a document or a test that names it, written with the editor",
         tool("Write", file_path=os.path.join(ROOT, "docs", "x.md"), content="%s is sealed" % name)),
        ("the class that writes it, edited in the repository",
         tool("Edit", file_path=os.path.join(ROOT, "platform", "Heron.Core", "HeronSwitchMemory.cs"),
              old_string="a", new_string="b")),
        ("a loop that searches", tool("Bash", command="for f in docs/*.md; do grep -n %s \"$f\"; done" % name)),
        ("sorted, and no failure when nothing is found",
         tool("Bash", command="grep -rln %s docs | sort -u | head -5 || true" % name)),
        ("Where-Object and Sort-Object",
         tool("PowerShell", command="Get-ChildItem \"$env:LOCALAPPDATA\\Heron\\state\" | "
                                    "Where-Object { $_.Name -like '%s*' -and $_.Length -gt 0 } | "
                                    "Sort-Object LastWriteTime -Descending | Select-Object -First 3" % name)),
        ("Where-Object's short way, and sort's",
         tool("PowerShell", command="gci '%s' | ? Length -gt 0 | sort Length" % there)),
        ("looking into Heron's folder", tool("Bash", command="ls -la ~/AppData/Local/Heron | grep -v log")),
        ("find and du, which look when they are told nothing more",
         tool("Bash", command="find \"$LOCALAPPDATA/Heron\" -name '*.log' | sort; du -sh ~/AppData/Local/Heron")),
        ("looking for Heron in the folder above it",
         tool("PowerShell", command="Get-ChildItem $env:LOCALAPPDATA -Filter Heron*")),
        ("writing into another folder of Heron's",
         tool("Bash", command="cp kept.log ~/AppData/Local/Heron/logs/ && rm ~/AppData/Local/Heron/cache/x")),
        ("another program's folder there", tool("Bash", command="cp -r kept/Other ~/AppData/Local/")),
        ("another program's folder, by a pattern", tool("Bash", command="rm -rf ~/AppData/Local/Oth*")),
        ("a step into the folder above, to look",
         tool("PowerShell", command="cd $env:LOCALAPPDATA; Get-ChildItem Heron | sort Name")),
        ("a step into a folder of its own further in",
         tool("Bash", command="cd ~/AppData/Local/Temp/heron-work && rm -f x && cp /d/Heron/a .")),
        ("a folder of its own under the same name",
         tool("Bash", command="mkdir -p build/Heron && cp a build/Heron/")),
        ("a test sent to a folder of its own",
         tool("PowerShell", command="$env:LOCALAPPDATA = 'D:\\t'; python tests/test_heron_guard.py")),
        ("the same in Bash", tool("Bash", command="LOCALAPPDATA=/tmp/t python tests/test_heron_guard.py")),
        ("this suite's own run", tool("Bash", command="python tests/test_switch_memory.py > out.txt")),
        ("another folder called state", tool("Bash", command="cp a.txt ./app/state/")),
    ]
    for what, payload in allowed:
        out, _ = run(payload)
        check(out == "", "allowed: %s" % what)

    out, _ = run(refused[0][1])
    reason = (json.loads(out)["hookSpecificOutput"]["permissionDecisionReason"]
              if out else "")
    check("D-253" in reason and "Heron > AI Bridge > Settings" in reason
          and "HERON_GUARD" not in reason,
          "the refusal sends the AI to the modeller and Heron's Settings, and never names the hatch")


def cannot_start_case(command, entry, vendor):
    """The guard that cannot START refuses too - a crash inside it already did.

    Until 2026-12-22 a PC with Python missing or broken ran no guard at all:
    the command ended with 127, and the host lets a call through on any exit
    but 2 (code.claude.com/docs/en/hooks, "Block the action when a hook
    fails"). `onFailure: block` is the host's own answer (Claude Code 2.1.295
    and later) and is all there is for a hook that timed out; the exit 2 is
    this command's, so an older host refuses as well.
    """
    check(entry.get("onFailure") == "block",
          "settings.json tells the host to block when the guard fails or "
          "times out (onFailure: block)")
    shell = shutil.which("sh") or shutil.which("bash")
    if os.name == "nt" or not shell or not command:
        print("  note  a guard that cannot start was not run: no sh here, or "
              "Windows")
        return
    asked = json.dumps({"tool_input": {"file_path": "brain/x.py",
                                       "content": "using %s.DB;" % vendor}})
    fine = json.dumps({"tool_input": {"file_path": "brain/x.py",
                                      "content": "x = 1"}})
    place = tempfile.mkdtemp(prefix="heron-guard-nopython-")

    def under(path, payload, **extra):
        # No git on this PATH either, so the script is found from
        # $CLAUDE_PROJECT_DIR, as it is in a folder that is no repository.
        where = dict(os.environ, PATH=path, CLAUDE_PROJECT_DIR=ROOT,
                     LOCALAPPDATA=QUIET, XDG_DATA_HOME=QUIET,
                     HERON_KNOWLEDGE="")
        where.pop("HERON_GUARD", None)
        where.update(extra)
        return subprocess.run([shell, "-c", command], input=payload,
                              capture_output=True, text=True, env=where)

    def stub(name, body):
        folder = os.path.join(place, name)
        os.makedirs(folder)
        path = os.path.join(folder, "python")
        with io.open(path, "w", encoding="utf-8", newline="\n") as handle:
            handle.write("#!%s\n%s\n" % (shell, body))
        os.chmod(path, 0o755)
        return folder

    try:
        empty = os.path.join(place, "empty")
        os.makedirs(empty)
        got = under(empty, asked)
        check(got.returncode == 2,
              "with NO Python on the PATH the wired command exits 2, which "
              "blocks on every host (it was 127, which lets the call through)")
        check("python --version" in got.stderr and "REFUSED" in got.stderr
              and "HERON_GUARD" in got.stderr,
              "and it says why, how to check Python, and that the person has "
              "an off switch")
        for word in ("off", "OFF", "0", "false"):
            got = under(empty, asked, HERON_GUARD=word)
            check(got.returncode == 0 and not got.stderr.strip()
                  .startswith("Heron's"),
                  "and HERON_GUARD=%s still opens it when Python is what "
                  "broke - the switch is not only inside the script" % word)
        for word in ("on", "", "no"):
            got = under(empty, asked, HERON_GUARD=word)
            check(got.returncode == 2,
                  "but HERON_GUARD=%r is not the switch, as in the script"
                  % word)
        got = under(stub("broken", "exit 49"), asked)
        check(got.returncode == 2 and "code 49" in got.stderr,
              "a Python that starts and stops with an error (49 is the "
              "Windows Store stub under Git Bash) is refused too")
        real = os.path.dirname(sys.executable)
        if os.path.exists(os.path.join(real, "python")) or \
                os.path.exists(os.path.join(real, "python3")):
            got = under(real, fine)
            check(got.returncode == 0 and not got.stdout.strip()
                  and not got.stderr.strip(),
                  "and with Python there, an ordinary edit still passes in "
                  "silence")
            got = under(real, asked)
            check(got.returncode == 0
                  and verdict_of(got.stdout.strip()) == "deny",
                  "and a forbidden one is refused by the script itself, with "
                  "its own reason")
    finally:
        shutil.rmtree(place, ignore_errors=True)


def main():
    print("The boundary hook")
    print("=" * 70)

    # The vendor namespace is assembled the same way the hook assembles it, so
    # this test file does not contain the string check-structure.py forbids -
    # it checks .claude/ too, and would fail this file for testing the rule.
    vendor = "Autodesk" + "." + "Revit"

    print()
    print("1. It refuses the edit it exists to refuse")
    out, code = run({"tool_input": {"file_path": "brain/x.py",
                                    "content": "using %s.DB;" % vendor}})
    check(verdict_of(out) == "deny",
          "the vendor namespace written into brain/ is DENIED")
    check(code == 0,
          "and the hook itself exits 0 - the decision is the JSON, not the "
          "exit code")

    out, _ = run({"tool_input": {"file_path": "revit/Heron.Revit.Addin/X.cs",
                                 "content": "using %s.DB;" % vendor}})
    check(out == "",
          "the SAME text inside revit/ is allowed - that is the adapter and "
          "the whole reason the boundary has a permitted side")
    out, _ = run({"tool_input": {"file_path": "tools/check-x.py",
                                 "content": "PATTERN = '%s'" % vendor}})
    check(out == "",
          "and inside tools/, because a checker has to be able to name what "
          "it checks (check-structure.py exempts both)")

    out, _ = run({"tool_input": {"file_path": "brain/x.py",
                                 "content": "import os"}})
    check(out == "", "an edit with nothing to say about is allowed silently")

    print()
    print("2. A COMMENT counts, which is how this rule is usually broken")
    out, _ = run({"tool_input": {"file_path": "brain/x.py",
                                 "content": "# never mention %s here" % vendor}})
    check(verdict_of(out) == "deny",
          "the namespace in a COMMENT is refused too - check-structure.py "
          "greps text, and on 2026-09-09 a docstring explaining this rule "
          "broke it by quoting it")

    print()
    print("3. The decision is NESTED, or the host ignores it")
    out, _ = run({"tool_input": {"file_path": "brain/x.py",
                                 "content": "using %s.DB;" % vendor}})
    body = json.loads(out)
    check("hookSpecificOutput" in body,
          "the decision is under hookSpecificOutput")
    check("permissionDecision" not in body,
          "and NOT at the top level, where it would be silently ignored - "
          "a hook that looks like it works and refuses nothing")
    inner = body["hookSpecificOutput"]
    check(inner.get("hookEventName") == "PreToolUse",
          "it names the event it is answering")
    check(bool(inner.get("permissionDecisionReason")),
          "and it says WHY, because a refusal with no reason is a wall with "
          "no door")

    print()
    print("4. A CRASH DENIES - the trap that makes a hook decoration")
    out, code = run("this is not json")
    check(verdict_of(out) == "deny",
          "unparseable input is REFUSED, not waved through")
    check(code == 0,
          "and it still exits 0, so the host reads the decision rather than "
          "an error")
    check("HERON_GUARD=off" in out,
          "and the refusal says how to get moving again - the person who "
          "needs the hatch is the one whose tooling is already broken")

    print()
    print("4a. Text a Windows code page cannot read is JUDGED, not crashed on")
    # Windows decodes a piped stdin in the ANSI code page, and cp1252 has no
    # character for five byte values that UTF-8 uses all the time - Arabic
    # among them. Read that way, an edit carrying one crashed the hook, and a
    # fail-closed hook turns its own crash into a refusal: every such edit
    # refused, in every session. PYTHONIOENCODING stands in for Windows here.
    arabic = u"في"
    out, code = run_utf8({"tool_input": {"file_path": "docs/x.md",
                                         "content": u"a note " + arabic}},
                         env={"PYTHONIOENCODING": "cp1252"})
    check(out == "" and code == 0,
          "a harmless edit carrying Arabic is ALLOWED under the Windows code "
          "page, not refused by a crash: %s" % (out[:80] or "silent"))
    out, _ = run_utf8({"tool_input": {"file_path": "brain/x.py",
                                      "content": u"using %s.DB; // %s"
                                      % (vendor, arabic)}},
                      env={"PYTHONIOENCODING": "cp1252"})
    check(verdict_of(out) == "deny" and "adapter boundary" in out,
          "and a forbidden one carrying Arabic is refused for the BOUNDARY, "
          "not for a crash")

    print()
    print("5. The escape hatch works")
    out, _ = run({"tool_input": {"file_path": "brain/x.py",
                                 "content": "using %s.DB;" % vendor}},
                 env={"HERON_GUARD": "off"})
    check(out == "",
          "HERON_GUARD=off allows what would otherwise be denied - a "
          "fail-closed hook that cannot be turned off is one bad edit from a "
          "repository nobody can work in")

    print()
    print("6. The rule exists TWICE, and the copies must agree")
    print("-" * 70)
    sweep = io.open(os.path.join(ROOT, "tools", "check-structure.py"),
                    encoding="utf-8").read()
    theirs = re.search(r"REVIT_API = re\.compile\((.+?)\)\n", sweep)
    check(theirs is not None,
          "check-structure.py still defines REVIT_API by that name")
    if theirs:
        import heron_guard as GUARD
        # Compare what the two patterns MATCH rather than how they are
        # written: the hook builds its pattern from parts so that this
        # repository's own structure gate does not fail the hook, so the
        # source text cannot be compared and the behaviour must be.
        probe = "using %s.DB;" % vendor
        check(bool(GUARD.REVIT_API.search(probe)),
              "the hook's pattern matches the namespace")
        check(GUARD.REVIT_API.pattern == r"\b" + vendor.replace(".", r"\.")
              + r"\b",
              "and it is exactly check-structure.py's, rebuilt: %s"
              % GUARD.REVIT_API.pattern)
        check(GUARD.ALLOWED == ("revit", "tools"),
              "and it exempts the same two folders check-structure.py does")

    print()
    print("7. It is wired from .claude/settings.json - every session, once")
    print("-" * 70)
    # Until 2026-09-23 this section asserted the OPPOSITE: that the skill's
    # frontmatter declared the hook. A hook declared there is registered only
    # when the skill is invoked, so every session that never loaded the skill
    # ran without the guard - proven by hand on 2026-09-22. Settings are read
    # in every session; a skill's copy of a hook runs SEPARATELY from the
    # settings' copy, so declaring it in both would run it twice.
    settings = {}
    try:
        settings = json.loads(io.open(SETTINGS, encoding="utf-8").read())
    except (IOError, OSError, ValueError) as exc:
        check(False, ".claude/settings.json exists and parses (%s)"
              % type(exc).__name__)
    wired = [(group.get("matcher", ""), one)
             for group in ((settings.get("hooks") or {}).get("PreToolUse") or [])
             for one in group.get("hooks") or []
             if "heron_guard.py" in one.get("command", "")]
    check(len(wired) == 1,
          "settings.json wires the guard exactly once, on PreToolUse")
    matcher, entry = wired[0] if wired else ("", {})
    # SINCE D-166 THE MATCHER IS A REGULAR EXPRESSION: the switch rule reads
    # shell commands and Desktop Commander's file tools as well as the three
    # editors. It was the exact list Write|Edit|MultiEdit until 2026-11-16.
    # Anchored, so it means the same whether the host searches or matches.
    try:
        probe = re.compile(matcher)
    except re.error:
        probe = None
    meant = ["Write", "Edit", "MultiEdit", "Bash", "PowerShell"] + [
        "mcp__plugin_desktop-commander_desktop-commander__" + tool
        for tool in ("write_file", "edit_block", "start_process",
                     "interact_with_process")]
    not_meant = ["Read", "Glob", "Grep", "NotebookEdit", "BashOutput",
                 "WebFetch", "mcp__github__get_file_contents",
                 "mcp__heron__heron_lookup",
                 "mcp__plugin_desktop-commander_desktop-commander__read_file"]
    check(probe is not None and all(probe.search(n) for n in meant),
          "for the three editors, the two shells and the MCP tools that write "
          "files or run commands: %s" % matcher)
    check(probe is not None and not any(probe.search(n) for n in not_meant),
          "and for nothing that only reads - Read, Grep, a fetch, an MCP "
          "reader, and BashOutput, which only a loose pattern would catch")
    command = entry.get("command", "")
    check(entry.get("type") == "command" and "$CLAUDE_PROJECT_DIR" in command
          and ".claude/skills/heron-guard/bin/heron_guard.py" in command,
          "as a command found from $CLAUDE_PROJECT_DIR, so it runs whatever "
          "folder the session is in: %s" % command)

    card = io.open(os.path.join(SKILL, "SKILL.md"), encoding="utf-8").read()
    front = card.split("\n---", 1)[0] if card.startswith("---") else ""
    check(front != "" and not re.search(r"^hooks\s*:", front, re.M),
          "and the skill's frontmatter declares NO hook - a second copy "
          "would run the guard twice")
    check("settings.json" in card,
          "the skill says where the hook is wired now")
    check("not part of what a modeller installs" in card,
          "and it says plainly that this is for DEVELOPING Heron - hooks are "
          "the host's mechanism (D-01) and nothing here reaches a model")

    # The exact command, run the way the host runs it. Not on Windows: there
    # `bash` on PATH may be WSL rather than Git Bash, and a real session on
    # the owner's PC is the proof of that half.
    if os.name != "nt" and shutil.which("bash") and command:
        got = subprocess.run(
            ["bash", "-c", command],
            input=json.dumps({"tool_input": {
                "file_path": "brain/x.py",
                "content": "using %s.DB;" % vendor}}),
            capture_output=True, text=True,
            env=dict(os.environ, CLAUDE_PROJECT_DIR=ROOT,
                     LOCALAPPDATA=QUIET, XDG_DATA_HOME=QUIET,
                     HERON_KNOWLEDGE=""))
        check(verdict_of(got.stdout.strip()) == "deny",
              "the exact command settings.json gives, run under bash, REFUSES "
              "the forbidden edit")
        switch_on = ("echo '%s = true' >> \"$APPDATA/Heron/config/%s\""
                     % ("write" + ".enabled", "heron" + ".config"))
        got = subprocess.run(
            ["bash", "-c", command],
            input=json.dumps({"tool_name": "Bash",
                              "tool_input": {"command": switch_on}}),
            capture_output=True, text=True,
            env=dict(os.environ, CLAUDE_PROJECT_DIR=ROOT,
                     LOCALAPPDATA=QUIET, XDG_DATA_HOME=QUIET,
                     HERON_KNOWLEDGE=""))
        check(verdict_of(got.stdout.strip()) == "deny",
              "and the same command REFUSES a shell line turning Changes on "
              "in heron.config - D-166's rule rides the same wiring")
    else:
        print("  note  the settings command was not run: no bash here, or "
              "Windows - a real session on the PC proves that half")
    cannot_start_case(command, entry, vendor)

    print()
    print("8. Every decision is one line in the hooks' diary - and cannot change one")
    print("-" * 70)
    # The diary is kept in Heron's log folder, resolved from the per-user
    # local folder - LOCALAPPDATA on Windows, XDG_DATA_HOME elsewhere, as
    # .NET reads them - so a throwaway one keeps this in a temporary folder.
    home = tempfile.mkdtemp(prefix="heron-guard-diary-")
    try:
        diary = os.path.join(home, "Heron", "logs", "heron-hooks.jsonl")
        steer = {"LOCALAPPDATA": home, "XDG_DATA_HOME": home,
                 "HERON_KNOWLEDGE": ""}
        forbidden = {"session_id": "g-1", "tool_input": {
            "file_path": "brain/x.py", "content": "using %s.DB;" % vendor}}
        harmless = {"session_id": "g-1", "tool_input": {
            "file_path": "brain/x.py", "content": "import os"}}
        denied, _ = run(forbidden, env=steer)
        allowed, _ = run(harmless, env=steer)
        crashed, _ = run("this is not json", env=steer)
        lines = []
        if os.path.isfile(diary):
            lines = [json.loads(l) for l in io.open(diary, encoding="utf-8")
                     if l.strip()]
        check([l.get("decision") for l in lines] == ["deny", "allow", "crash"],
              "a deny, an allow and a crash are three lines, in order: %s"
              % [l.get("decision") for l in lines])
        check(all(l.get("hook") == "heron-guard" for l in lines) and lines,
              "each one names the guard")
        check(lines[:1] and "vendor namespace" in lines[0].get("said", "")
              and lines[0].get("session") == "g-1",
              "the deny keeps what it said and the session it said it in")
        check(verdict_of(denied) == "deny" and allowed == ""
              and verdict_of(crashed) == "deny",
              "and writing them changed no decision")

        blocked = os.path.join(home, "a-file-not-a-folder")
        io.open(blocked, "w", encoding="utf-8").write("x")
        steer = {"LOCALAPPDATA": blocked, "XDG_DATA_HOME": blocked,
                 "HERON_KNOWLEDGE": ""}
        denied, code = run(forbidden, env=steer)
        allowed, _ = run(harmless, env=steer)
        check(verdict_of(denied) == "deny" and code == 0 and allowed == "",
              "a diary that cannot be written is a missing line - the deny "
              "is still a deny and the allow still silent, never a crash "
              "that trap 2 would turn into a refusal")
    finally:
        shutil.rmtree(home, ignore_errors=True)

    print()
    print("9. D-166: the owner's switches are not an AI's to flip")
    print("-" * 70)
    import heron_guard as GUARD
    cfg = r"C:\Users\m\AppData\Roaming\Heron\config\heron.config"
    refused = [
        ("Write turning Changes on in heron.config",
         {"tool_name": "Write", "tool_input": {
             "file_path": cfg, "content": "write.enabled = true\n"}}),
        ("Write in any case, Admin set ON",
         {"tool_name": "Write", "tool_input": {
             "file_path": "/x/HERON.CONFIG", "content": "Admin.Enabled=ON"}}),
        ("Edit setting Publish to yes",
         {"tool_name": "Edit", "tool_input": {
             "file_path": cfg, "old_string": "publish.enabled = false",
             "new_string": "publish.enabled = yes"}}),
        ("Edit changing only the value, the key in the text it replaces",
         {"tool_name": "Edit", "tool_input": {
             "file_path": cfg, "old_string": "= false\nadmin.enabled = false",
             "new_string": "= true\nadmin.enabled = false"}}),
        ("MultiEdit setting Changes to 1",
         {"tool_name": "MultiEdit", "tool_input": {
             "file_path": cfg, "edits": [{"old_string": "write.enabled = false",
                                          "new_string": "write.enabled = 1"}]}}),
        ("Desktop Commander's write_file appending to it",
         {"tool_name": "mcp__dc__write_file", "tool_input": {
             "path": cfg, "content": "write.enabled = true", "mode": "append"}}),
        ("a shell appending the line",
         {"tool_name": "Bash", "tool_input": {
             "command": "echo 'write.enabled = true' >> "
                        "\"$APPDATA/Heron/config/heron.config\""}}),
        ("a sed swapping false for true on a key's line",
         {"tool_name": "Bash", "tool_input": {
             "command": "sed -i '/admin.enabled/s/false/true/' "
                        "~/AppData/Roaming/Heron/config/heron.config"}}),
        ("a PowerShell -replace with an escaped dot and $1true",
         {"tool_name": "PowerShell", "tool_input": {
             "command": "(Get-Content $f) -replace "
                        "'(write\\.enabled\\s*=\\s*)false','$1true' | "
                        "Set-Content $env:APPDATA\\Heron\\config\\heron.config"}}),
        ("Desktop Commander's start_process doing the same",
         {"tool_name": "mcp__dc__start_process", "tool_input": {
             "command": "echo publish.enabled=on >> heron.config",
             "timeout_ms": 1000}}),
        ("reg add on the policy key",
         {"tool_name": "Bash", "tool_input": {
             "command": "reg add HKLM\\SOFTWARE\\Policies\\Heron /v AllowChanges "
                        "/t REG_DWORD /d 1 /f"}}),
        ("Set-ItemProperty on the policy key",
         {"tool_name": "PowerShell", "tool_input": {
             "command": "Set-ItemProperty -Path HKLM:\\SOFTWARE\\Policies\\Heron "
                        "-Name AllowAdmin -Value 1"}}),
        ("a .reg file naming the policy key",
         {"tool_name": "Write", "tool_input": {
             "file_path": "C:/t/allow.reg",
             "content": "[HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Heron]\n"
                        "\"AllowChanges\"=dword:00000001"}}),
    ]
    for what, payload in refused:
        out, code = run(payload)
        check(verdict_of(out) == "deny" and code == 0, "REFUSED: %s" % what)

    allowed = [
        ("reading heron.config with cat",
         {"tool_name": "Bash", "tool_input": {
             "command": "cat \"$APPDATA/Heron/config/heron.config\""}}),
        ("grepping it for a key",
         {"tool_name": "Bash", "tool_input": {
             "command": "grep -n write.enabled "
                        "~/AppData/Roaming/Heron/config/heron.config"}}),
        ("turning switches OFF - the safe side",
         {"tool_name": "Write", "tool_input": {
             "file_path": cfg,
             "content": "write.enabled = false\nadmin.enabled = false\n"}}),
        ("Ask to Keep and the Companion - not the three switches",
         {"tool_name": "Write", "tool_input": {
             "file_path": cfg,
             "content": "write.askBeforeKeeping = true\n"
                        "companion.enabled = false\n"}}),
        ("a test file carrying the line as a fixture",
         {"tool_name": "Write", "tool_input": {
             "file_path": os.path.join(ROOT, "tests", "test_x.py"),
             "content": "FIXTURE = 'write.enabled = true'"}}),
        ("a document naming the policy key",
         {"tool_name": "Write", "tool_input": {
             "file_path": os.path.join(ROOT, "docs", "x.md"),
             "content": "HKEY_LOCAL_MACHINE\\SOFTWARE\\Policies\\Heron "
                        "AllowChanges"}}),
        ("reading the policy key",
         {"tool_name": "Bash", "tool_input": {
             "command": "reg query HKLM\\SOFTWARE\\Policies\\Heron"}}),
        ("the line written to a file that is not heron.config",
         {"tool_name": "Bash", "tool_input": {
             "command": "echo 'write.enabled = true' > notes.txt"}}),
        ("a command with nothing to do with either",
         {"tool_name": "Bash", "tool_input": {
             "command": "python tests/test_admin_publish.py"}}),
    ]
    for what, payload in allowed:
        out, _ = run(payload)
        check(out == "", "allowed: %s" % what)

    out, _ = run(refused[0][1])
    reason = (json.loads(out)["hookSpecificOutput"]["permissionDecisionReason"]
              if out else "")
    check("D-166" in reason and "Heron > AI Bridge > Settings" in reason,
          "the refusal names D-166 and Settings in Revit - the one way on")
    check("HERON_GUARD" not in reason,
          "and NOT the hatch: the reader of a refusal is the AI it refused")
    out, _ = run(refused[0][1], env={"HERON_GUARD": "off"})
    check(out == "",
          "the hatch still works for the person - HERON_GUARD=off allows it")

    # The copies, held to what they copy.
    perms = io.open(os.path.join(ROOT, "platform", "Heron.Core",
                                 "HeronPermissions.cs"), encoding="utf-8").read()
    keys = tuple(re.search(r'%s\s*=\s*"([^"]+)"' % name, perms).group(1)
                 for name in ("WriteEnabledKey", "AdminEnabledKey",
                              "PublishEnabledKey")
                 if re.search(r'%s\s*=\s*"([^"]+)"' % name, perms))
    check(keys == GUARD.SWITCH_KEYS,
          "its three keys are HeronPermissions' three: %s" % (keys,))
    check(all(GUARD.SWITCH_KEY.search(k) for k in GUARD.SWITCH_KEYS)
          and not any(GUARD.SWITCH_KEY.search(k) for k in (
              "write.askBeforeKeeping", "companion.enabled",
              "bridge.autoConnect", "fragments.warmUp")),
          "and its pattern names those three and none of the other settings")
    sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))
    import heron_config as CONFIG
    check(tuple(CONFIG.TRUE_WORDS) == GUARD.TRUE_WORDS,
          "its true words are heron_config's, which "
          "tests/test_config_and_health.py holds to HeronConfig.GetBool: %s"
          % (GUARD.TRUE_WORDS,))

    home = tempfile.mkdtemp(prefix="heron-guard-diary-")
    try:
        steer = {"LOCALAPPDATA": home, "XDG_DATA_HOME": home,
                 "HERON_KNOWLEDGE": ""}
        run(dict(refused[6][1], session_id="g-9"), env=steer)
        diary = os.path.join(home, "Heron", "logs", "heron-hooks.jsonl")
        lines = []
        if os.path.isfile(diary):
            lines = [json.loads(l) for l in io.open(diary, encoding="utf-8")
                     if l.strip()]
        check(len(lines) == 1 and lines[0].get("decision") == "deny"
              and lines[0].get("said", "").startswith("D-166")
              and lines[0].get("session") == "g-9",
              "and every such refusal is a diary line, so tools/hook-report.py "
              "can show whether an AI ever tried")
    finally:
        shutil.rmtree(home, ignore_errors=True)

    print()
    print("9a. D-253: the file Heron remembers the switches in is Heron's alone to write")
    print("-" * 70)
    sealed_case()

    print()
    print("10. A worktree inside the checkout is measured from its own top (5b-1611)")
    print("-" * 70)
    worktree_case(vendor)

    print()
    print("11. D-228: a card's status and proof are not a chat's to write (5b-1155)")
    print("-" * 70)
    card_case()

    print()
    if FAILURES:
        print("FAILED - %d check(s):" % len(FAILURES))
        for line in FAILURES:
            print("  %s" % line)
        return 1

    print("PASSED - the boundary is refused before the edit lands, the")
    print("decision is nested where the host reads it, a crash denies rather")
    print("than allowing, the hatch works, and the two copies of the rule")
    print("agree.")
    print()
    print("It does not prove the host runs the hook. That needs a host.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
