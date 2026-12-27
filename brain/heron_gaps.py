# Heron-Agent:  HERON-AHR-GAP-001
# Heron-Step:   17
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  brain
# See docs/29-metadata-standard.md

"""
The Capability Gap Agent - what Heron was asked for and could not do.

    python brain/heron_gaps.py              the report
    python brain/heron_gaps.py --days 7     only the last week

docs/06 section 6 calls this "the most valuable agent in the entire
specification and probably the cheapest to build", and says what it is:

    essentially a report over the audit log - which requests failed, which
    required fallback, which the user corrected. It needs no autonomy at all
    to be useful. Build it early, as a READ-ONLY REPORT.

WHY THE HEADER SAYS 17 AND THE REGISTRY STILL SAYS DASH
------------------------------------------------------
Two different questions, and conflating them broke a check within a minute of
trying it. `Heron-Step` in a file header is *"build step that introduced it"*
(docs/29), and this was introduced now - which docs/27 records as batch marker
17, *"everything from 2026-09-02 onward"*, the number every fragment written
since has carried.

The **Step column in the registry** asks something else entirely: is this agent
part of Phase 0/1. This one is not. Setting it to 4 - on the reasoning that
docs/27 Step 4 promised this report when it built the audit log - moved the
Phase-0/1 total from 49 to 50 and made two documents wrong in the same edit.
`tools/check-metadata.py` said so immediately, which is the whole reason that
check exists.

So the promise stays a citation rather than a step number. docs/27, Step 4, on
building the audit log:

    It is three lines of code now and the foundation of the cost meter, the
    "what did Heron change?" report and the Capability Gap report later.

This is that later.

ROADMAP says the same in fewer words - *"here are the ten things people asked
for that I could not do"* - and adds the condition this file was written
against: **build it as soon as the audit log exists.** It exists, it has real
traffic in it, and nothing was reading it.

WHAT THIS DOES NOT DO, BECAUSE SOMETHING ELSE ALREADY DOES
-----------------------------------------------------------
`heron_capability.gaps()` already answers one half: a capability somebody
declared a need for and no fragment provides. docs/18's "a capability with no
provider IS the capability gap" is implemented there, and re-deriving it here
would make two answers to one question.

So this file owns the OTHER half, the half only the audit log knows: what was
actually attempted, what failed, how often, and how slowly. The registry knows
what is missing in theory; the log knows what hurt in practice. The report
prints both and says which is which.

WHY A REFUSAL IS NOT ALWAYS A GAP
---------------------------------
The loudest error in the log is `needs_unbound` - a fragment asked to work on a
selection when nothing was selected. That is the executor being RIGHT
(NEEDS-CHECKING, 2026-09-07: running anyway "would report 0 results, which
reads as 'there was nothing to find' rather than 'nobody was asked'"). Counting
it as a missing capability would send somebody off to build a fragment that
already exists and behaved correctly.

So failures are split into two lists that must never be one - the same
discipline `tools/check-gaps.py` applies to unfinished versus waiting. A
CORRECT REFUSAL is Heron declining safely. A DEFECT is Heron unable to do the
thing. Only the second column is a capability gap.

TWO SHAPES OF `ms`, FOR EVER
----------------------------
Until 2026-09-07 every audit field was written as a string, so durations are
`"27"` in older lines and `27` in newer ones. The log is append-only and never
pruned (HeronAudit), so both shapes are in it permanently and this reader
accepts either. A reader that assumed one shape would silently drop half the
timings and report a confident average over the half it liked.
"""

import io
import json
import os
import sys
import collections

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

# Errors the executor returns when it is working correctly. A refusal here is
# evidence the safety rails held, not evidence of a missing capability.
#
# Each one is a decision somebody wrote down. If a new error code appears in
# the log that is not in either list, the report says so rather than guessing -
# an unclassified failure quietly counted as "fine" is the failure mode this
# whole split exists to prevent.
CORRECT_REFUSALS = {
    "needs_unbound":
        "asked to work on a selection when nothing was selected - refusing is "
        "right, because 0 results reads as 'nothing to find'",
    "needs_request_values":
        "asked for something without saying what",
    # The HVAC engine's (docs/41): a value given that cannot be a design
    # figure - negative, not a number, outside the range its equation holds
    # over, or two readings of one thing at once. Refusing is right for the
    # reason heron_psychro.py gives: a number past its equation's range is
    # the most convincing wrong answer there is.
    "unusable_request_values":
        "a value was given that cannot be a design figure - refusing beats "
        "calculating from it",
    "revit_busy":
        "Revit was mid-command; interrupting it is not on offer",
    "write_disabled":
        "asked to change the model while writing was switched off",
    # D-106's two switches. Refusing is right for the same reason as the row
    # above: the owner had not turned that switch on.
    "admin_disabled":
        "asked to change the project's setup while the Admin switch was off",
    "publish_disabled":
        "asked to export, print, save or sync while the Publish switch was off",
    "no_such_document":
        "the model it was pointed at was not open",
    "ambiguous_document":
        "two open models share the name it was pointed at, so naming one could "
        "not say which was meant - refusing is right, because the alternative "
        "is picking whichever Revit happened to list last",
    "unknown_op":
        "asked for an operation Heron does not declare",
    # THE BRAIN'S OWN REFUSALS (D-62). Added 2026-09-09 after Codex pointed
    # out on PR #44 that brain_lookup and brain_resolve wrote ok=false with
    # NO error at all - so a request Heron correctly could not answer landed
    # in `unclassified` under the code "(none)" and inflated the failure
    # count. That is this file's own founding mistake repeated: its loudest
    # error was the executor behaving correctly, and counting it as a gap
    # would have commissioned work already done.
    "no_capability":
        "the words matched no capability Heron provides - the honest answer "
        "to a request outside what it can do",
    "no_provider":
        "the capability is known and no fragment provides it on this "
        "release - D-63 records it as a WANT rather than a failure",
    "context_refused":
        "the Context Manager declined to assemble - a part outside the "
        "path's budget, or a path whose source this installation has not "
        "got. docs/19 s1: refusing is the half worth having",
    "not_permitted":
        "the permission gate declined it",
    # REFUSALS THE ADD-IN GREW AFTER THIS LIST WAS WRITTEN, each one Heron
    # keeping a rule. mcp/server/heron_failure.py holds every code with what
    # it means; one still in neither list here is reported as unclassified.
    "no_document":
        "no model was open",
    "read_only":
        "the model was open read-only",
    "model_in_use":
        "another chat was using that model (D-141)",
    "session_in_use":
        "another chat was using that Revit",
    "stopped":
        "Heron had been told to stop",
    "stopped_mid_run":
        "Heron was told to stop while it ran, and rolled the job back",
    "permission_withdrawn":
        "its switch was turned off while it ran, so it was rolled back",
    "bad_request_value":
        "a value it was given could not be used",
    "needs_write_path":
        "a tool that opens its own transactions was asked for as a read",
    "wrong_document":
        "the model in front was not the one the chat was pointed at",
    "document_not_in_front":
        "the approved model was not the one in front",
    "document_closed":
        "the approved model had been closed",
    "preview_expired":
        "the preview was too old to still describe the model",
    "model_moved_on":
        "the model changed after the preview was shown",
    "delete_declined":
        "the modeller was asked whether to delete and said no",
    "link_delete_refused":
        "asked to delete a Revit link, which Heron does not do from a chat",
    "undo_refused":
        "asked to undo when Heron's change was no longer the last one",
    # EVERY OTHER REFUSAL THE ADD-IN SENDS, since 2026-12-26. Until then most of
    # its codes were in no list, and a rightly refused request read as one nobody
    # had looked at.
    # tests/test_gaps.py reads the codes out of the C# and fails on the next one.
    # A REQUEST THAT COULD NOT BE CARRIED OUT AS IT WAS ASKED - the name, the side,
    # the ids or the values did not say one thing that is there.
    "ambiguous_view":
        "more than one view has the name it was given, and picking one would be a guess",
    "no_such_view":
        "no view in that model has the name it was given",
    "no_such_elements":
        "none of the element ids it was given is in the model",
    "bad_side":
        "the side it was asked to look from is not one there is",
    "side_without_elements":
        "a side was given with no elements to turn a view round",
    "both_given":
        "two different things to picture were asked for at once",
    "ambiguous_request":
        "element ids and a category were both given, which are two requests",
    "bad_distance":
        "the distance it was given could not be read",
    "bad_ids":
        "the element ids it was given could not be read",
    "bad_region":
        "the region it was given could not be read",
    "no_category":
        "no category was given",
    "no_distance":
        "no distance was given",
    "zero_distance":
        "asked to move by nothing at all",
    "request_too_long":
        "the request was longer than Heron reads in one go",
    "picture_too_large":
        "the picture was larger than can be handed to the chat - a smaller one fits",
    "reply_too_large":
        "the answer was larger than can be handed to the chat - asking for less fits",
    # WHAT IS CARRIED FROM ONE TOOL TO THE NEXT was not what this one expects.
    # Binding it anyway is how a job acts on elements nobody chose.
    "chain_empty":
        "it works on what an earlier tool found, and nothing was carried to it",
    "chain_mismatch":
        "what was carried to it was left by a different tool",
    "chain_inputs_differ":
        "what was carried to it was found with other values than it was asked for",
    "chain_taken_back":
        "what was carried to it was left by a run that was taken back",
    "chain_contradiction":
        "it was asked to clear what is carried and to work from it, both at once",
    # NOTHING THERE TO DO IT TO, or Revit has no way to do it in that view.
    "no_view":
        "Revit had no view in front to work in",
    "no_view_to_move_in":
        "nothing was selected, and the view in front cannot list elements",
    "not_a_plan":
        "a region is pictured from a plan, an elevation or a section",
    "not_printable":
        "that view is a template, or a kind Revit cannot make a picture of",
    "not_this_view":
        "the view in front has no temporary hide or isolate",
    "cannot_copy_plan":
        "Revit will not copy that plan, and Heron pictures a region from a copy only",
    "no_isometric_type":
        "the model has no 3D view type to picture elements from",
    "nothing_selected_to_move":
        "nothing selected was of the kind it was asked to move",
    "nothing_to_move":
        "there was nothing there to move",
    "nothing_to_frame":
        "none of those elements has a size a view can be framed round",
    "nothing_to_hide":
        "nothing was named to hide",
    "nothing_to_isolate":
        "nothing was named to isolate",
    "nothing_to_show":
        "none of the change's elements is in the model any more, or none can be picked by hand",
    "not_in_open_view":
        "no open view seemed to show them, and Heron opens no view by itself",
    # THE MODELLER'S OWN WORD, or a limit Heron keeps for him.
    "no_preview":
        "there was nothing waiting to be approved",
    "wrong_preview":
        "the approval was not for the change Heron was holding",
    "ask_needs_change_path":
        "Keep or Discard is offered for a change to the model only",
    "ask_needs_model_in_front":
        "the model was not the one in front, so the change could not be seen before "
        "keeping it",
    "waits_on_change_path":
        "a tool that waits for a click was asked for as a change",
    "awaiting_click":
        "the modeller had not clicked in Revit yet when Heron stopped waiting",
    "awaiting_close_answer":
        "the modeller had not answered the box about closing a model yet when Heron "
        "stopped waiting",
    "awaiting_delete_answer":
        "the modeller had not answered the delete box yet when Heron stopped waiting",
    "awaiting_modeller":
        "the modeller had not chosen Keep or Discard yet when Heron stopped waiting",
    "still_running":
        "Revit was still working when Heron stopped waiting - how it ended is on a line "
        "of its own",
    "delete_cannot_discard":
        "it would have deleted something a Discard may not bring back",
    "delete_in_publish":
        "an export, save or sync that also deletes cannot be shown to the modeller "
        "first",
    "delete_set_changed":
        "it would have deleted other elements than the modeller was shown",
    "delete_too_late":
        "the delete box was answered after Heron had stopped waiting",
    "link_delete_rolled_back":
        "it would have deleted a Revit link, which Heron does not do from a chat",
    "document_other_file":
        "the file in front was another copy of the approved model",
    "dialog_refused":
        "Revit asked something part way, and Heron does not answer for the modeller",
    "run_guard":
        "it tried to save, export or start a file, which its kind of job may not",
    "posts_heron_command":
        "it would have pressed one of Heron's own buttons, which only a person presses",
    "setup_refused":
        "a step of the change found the model was not as expected, so none of it was "
        "kept",
    # NOTHING WAS SENT, or not to that Revit.
    "not_ready":
        "Heron had not finished starting in Revit",
    "unauthorized":
        "that Revit had been started again since the chat last spoke to it",
    "undo_pending":
        "Revit had not run the last Undo yet",
    "pane_only":
        "only the button on Heron's Activity pane sends that",
    "stop_unnamed":
        "a stop that did not say which Revit it was for",
    "stop_wrong_session":
        "a stop meant for another Revit",
    "revit_busy_keep_box_open":
        "Revit was showing a Keep or Discard box, and nothing is sent behind it",
}

#: What a row is judged as when its line says Revit itself refused the change
#: (`refusedBy`, issue #2188) - whichever code it carries.
BY_REVIT = "refused_by_revit"
CORRECT_REFUSALS[BY_REVIT] = (
    "Revit itself would not keep the change, so it was rolled back - the model's rules, "
    "not a fault in Heron")

#: And when the tool itself refused, in its own words (issue #2266). Its code is
#: `fragment_threw`, the one a crash carries.
BY_TOOL = "refused_by_tool"
CORRECT_REFUSALS[BY_TOOL] = (
    "the tool itself said no and gave its reason, and nothing was kept - not a crash")

#: And when it says nobody refused it: something went wrong part way.
WENT_WRONG = "went_wrong_part_way"

DEFECTS = {
    WENT_WRONG:
        "the job broke part way, and it was not Revit refusing the change - a fault in "
        "Heron or in the tool",
    "compile_failed":
        "the fragment would not build when it was asked to run",
    "fragment_threw":
        "the fragment ran and crashed",
    "not_implemented":
        "declared in the registry with no handler behind it - a fault in Heron",
    "bad_contract":
        "the tool's own card does not describe what it takes - a fault in the card",
    "opens_own_transaction":
        "the tool opens a Revit transaction its card does not say it opens",
    "ran_too_long":
        "the tool ran past Heron's time limit and was stopped",
    "handler_failed":
        "something in Heron itself broke while the request was being answered",
    "raise_failed":
        "the request could not be handed to Revit, so nothing ran",
    "script_options":
        "Heron could not set up its C# compiler, so no tool could run",
    "no_source":
        "the request reached Revit without the tool's C# - a fault in what sent it",
    "setup_no_source":
        "a setup step reached Revit without its C# - a fault in what sent it",
    "read_changed_model":
        "a tool that says it only reads changed the model",
    "changed_outside_group":
        "a tool changed the model it said it would leave alone",
    "changed_other_model":
        "a tool changed another open model, which Heron cannot take back",
    "unknown_category":
        "asked for a category Heron does not know yet",
}

# NEITHER A GAP NOR A REFUSAL HERON CHOSE, and the trail cannot say which
# (issue #2188). The add-in answers `operation_failed` both when Revit would
# not keep a change - walls that cannot stay joined - and when something in
# Heron went wrong part way, and the audit line keeps the code alone. Counted
# as a gap it sent somebody to fix a tool that had rolled back as it should;
# counted as a correct refusal it would hide a real fault. So it stands on a
# line of its own - FOR A LINE THAT DOES NOT SAY. The add-in writes `refusedBy`
# since 2026-12-26, "revit", "tool" or "nobody", and `judged_as` reads it.
UNSURE = {
    "operation_failed":
        "the job stopped in Revit - Revit may have refused to keep the change, or "
        "Heron may have gone wrong; the record does not say which",
    # The same doubt under other names: Heron asked Revit for something and it
    # did not happen, or could not be checked.
    "move_failed":
        "a move was undone part way - Revit may have refused it, or Heron may have gone "
        "wrong",
    "hide_failed":
        "the temporary hide did not take - Revit may have refused it, or Heron may have "
        "gone wrong",
    "isolate_failed":
        "the temporary isolate did not take - Revit may have refused it, or Heron may "
        "have gone wrong",
    "reset_failed":
        "the temporary hide or isolate did not end - Revit may have refused, or Heron "
        "may have gone wrong",
    "capture_failed":
        "the picture was not made - Revit may have refused it, or Heron may have gone "
        "wrong",
    # Its two causes are of two kinds: nothing was selected, which is a correct
    # no, or the step does not compile, which is a fault.
    "setup_failed":
        "a step that prepares the change did not run - it was not given what it needs, "
        "or it did not compile; the record does not say which",
    "worksets_unreadable":
        "the worksets could not be listed - Revit may have refused, or Heron may have "
        "gone wrong",
    "read_unverified":
        "the model was closed before Heron could check that a read had left it alone",
    "dialog_unconfirmed":
        "Revit asked something part way, and did not confirm that the change was undone",
    "delete_not_measured":
        "what it would delete could not be counted, so nothing was kept",
    "delete_not_shown":
        "what it would delete was counted, and Revit did not confirm that the count was "
        "undone",
}


#: The operations that run a fragment - a read, a show, and every kind of
#: change. BY FRAGMENT counted `run_fragment_read` alone until 2026-12-21, so
#: "what keeps going wrong" never named one tool that changes the model.
FRAGMENT_OPS = "run_fragment_"


def audit_dir():
    """
    Where the trail lives: %APPDATA%\\Heron\\audit.

    HERON_AUDIT overrides it, which is what the tests use and is also the only
    way to read a trail on a machine with no %APPDATA% at all - the same
    reasoning, and the same escape hatch, as heron_config.config_path().

    Python cannot call HeronPaths, which is C#. The folder is asked of
    `heron_paths.addin_data()`, the brain's path agent, since row 5b-182 -
    this read %APPDATA% itself, which tools/check-structure.py could not see.
    If HeronPaths ever moves the trail, that function and this line follow it.
    """
    override = os.environ.get("HERON_AUDIT")
    if override:
        return override
    # ASKED OF THE PATH AGENT, not read here (row 5b-182).
    import heron_paths as PATHS
    data = PATHS.addin_data()
    return os.path.join(data, "audit") if data else None


def brain_audit_dir():
    """
    Where the BRAIN writes its half of the trail: <home>\\audit (D-135).

    Not the add-in's folder any more. %APPDATA%\\Heron\\audit is where Revit
    writes, and Revit is never a child of a Microsoft Store Claude; the brain
    runs inside the MCP server, which is, and on such a PC everything it wrote
    there went into the app's private copy, which a Reset deletes (rows
    5b-418, 5b-419). So the brain writes under `heron_paths.data_home()` -
    and `read()` reads both folders, which is why moving it no longer blinds
    this report the way pointing HERON_AUDIT away alone would have. Only a
    name, as knowledge_dir() is: the server carries the old file in at start.

    HERON_AUDIT still overrides it, and names ONE folder for both halves - what
    every suite that plants a trail relies on.
    """
    override = os.environ.get("HERON_AUDIT")
    if override:
        return override
    here = os.path.dirname(os.path.abspath(__file__))
    if here not in sys.path:
        sys.path.insert(0, here)
    import heron_paths as PATHS
    home = PATHS.data_home()
    return os.path.join(home, "audit") if home else None


def read(directory=None):
    """
    Every audit entry, oldest first. A bad line is skipped, never fatal.

    One truncated write - a full disk, a killed process - must cost one entry
    rather than the report. HeronAudit writes one JSON object per line for
    exactly this reason, and reading it any other way would give that up.

    TWO FOLDERS SINCE D-135, and still one trail. The add-in writes where
    HeronPaths.Audit is, %APPDATA%\\Heron\\audit; the brain writes into
    `brain_audit_dir()`, under Heron's home - so both are read, the brain's
    first. A brain file an older Heron left in the add-in's folder is read too,
    less the lines the home already holds: `heron_paths.carry_forward` copies
    such a file line by line, so a line found in both is one entry, not two.
    `directory` names one folder and reads only that, as before.
    """
    if directory is not None:
        folders = [directory]
    else:
        folders = []
        for folder in (brain_audit_dir(), audit_dir()):
            if folder and not any(_same_folder(folder, f) for f in folders):
                folders.append(folder)

    entries, skipped, held = [], 0, set()
    for number, target in enumerate(folders):
        if not target or not os.path.isdir(target):
            continue
        for name in sorted(os.listdir(target)):
            if not name.startswith("audit-") or not name.endswith(".jsonl"):
                continue
            brains = name.startswith("audit-brain-")
            path = os.path.join(target, name)
            try:
                handle = io.open(path, encoding="utf-8", errors="replace")
            except (IOError, OSError):
                continue
            with handle:
                for line in handle:
                    line = line.strip()
                    if not line:
                        continue
                    if brains and number == 0 and len(folders) > 1:
                        held.add(line)
                    elif brains and number > 0 and line in held:
                        continue
                    try:
                        row = json.loads(line)
                    except ValueError:
                        skipped += 1
                        continue
                    if isinstance(row, dict):
                        entries.append(row)
                    else:
                        skipped += 1

    entries.sort(key=lambda r: str(r.get("at", "")))
    return entries, skipped


def _same_folder(one, two):
    return os.path.normcase(os.path.abspath(one)) == os.path.normcase(os.path.abspath(two))


def duration(row):
    """
    The `ms` field as a number, whichever shape it was written in.

    Returns None rather than 0 when it is missing or unreadable: a request with
    no recorded duration is not a request that took no time, and averaging the
    two together is how a timing report starts lying.
    """
    value = row.get("ms")
    if isinstance(value, bool):
        return None
    if isinstance(value, (int, float)):
        return int(value)
    try:
        return int(str(value).strip())
    except (TypeError, ValueError):
        return None


def since(entries, days):
    """
    The last `days` days of the trail, by the newest entry rather than by
    today's date - a report read on Monday about work done on Friday must not
    come back empty.

    `None` and `0` mean the whole trail. ANYTHING BELOW 1 IS REFUSED rather
    than quietly returning nothing, because what "nothing" turns into two
    functions later is the sentence *"Heron has no record of doing anything
    yet"* - told to somebody whose trail is full. A window that cannot hold
    a day is not a window, and the anchoring above means a real one can never
    come back empty: the newest entry is always inside it. Row 5b-93.
    """
    if days is not None and not isinstance(days, bool) and days < 0:
        raise ValueError(
            "a window of %r days is not a window. Pass a whole number of days "
            "from 1 upward, or None for the whole trail - this report is read "
            "to find out what went wrong, and an empty answer from it reads as "
            "'Heron has never been asked for anything', which would be a lie "
            "about somebody's own history." % (days,))
    if not days or not entries:
        return entries
    newest = str(entries[-1].get("at", ""))[:10]
    if not newest:
        return entries
    import datetime
    try:
        end = datetime.date(int(newest[0:4]), int(newest[5:7]), int(newest[8:10]))
    except ValueError:
        return entries
    first = (end - datetime.timedelta(days=days - 1)).isoformat()
    return [r for r in entries if str(r.get("at", ""))[:10] >= first]


def judged_as(row):
    """
    The code a failed row is counted under: its own, unless the add-in wrote who
    refused it (issue #2188). A row without that field, or with a word this file
    does not know, is counted as it always was.
    """
    code = str(row.get("error") or "(none)")
    by = row.get("refusedBy")
    if by == "revit":
        return BY_REVIT
    if by == "tool":
        return BY_TOOL
    if by == "nobody" and code in UNSURE:
        return WENT_WRONG
    return code


def analyse(entries):
    """
    The findings, as data. Printing is somebody else's job so that the MCP
    seam and the command line report the same numbers rather than two
    implementations of nearly the same sum.
    """
    failed = [r for r in entries if not r.get("ok")]

    defects = collections.Counter()
    refusals = collections.Counter()
    unsure = collections.Counter()
    unclassified = collections.Counter()
    for row in failed:
        code = judged_as(row)
        if code in DEFECTS:
            defects[code] += 1
        elif code in CORRECT_REFUSALS:
            refusals[code] += 1
        elif code in UNSURE:
            unsure[code] += 1
        else:
            unclassified[code] += 1

    # Per fragment: how often asked, how often it failed, how slow at worst.
    # Entries written before 2026-09-07, and a request Revit never ran, carry
    # no fragment name; they are counted separately rather than pooled under a blank, because a bucket
    # named "" ranking first would be the report's own biggest finding.
    per_fragment = collections.defaultdict(
        lambda: {"runs": 0, "failed": 0, "ms": []})
    unnamed = 0
    for row in entries:
        if not str(row.get("op") or "").startswith(FRAGMENT_OPS):
            continue
        name = row.get("fragment")
        if not name:
            unnamed += 1
            continue
        bucket = per_fragment[name]
        bucket["runs"] += 1
        if not row.get("ok"):
            bucket["failed"] += 1
        ms = duration(row)
        if ms is not None:
            bucket["ms"].append(ms)

    per_op = collections.defaultdict(lambda: {"runs": 0, "failed": 0, "ms": []})
    for row in entries:
        bucket = per_op[str(row.get("op") or "(none)")]
        bucket["runs"] += 1
        if not row.get("ok"):
            bucket["failed"] += 1
        ms = duration(row)
        if ms is not None:
            bucket["ms"].append(ms)

    # WHEN, not just how many. A count over the whole trail answers "has this
    # ever gone wrong", and the question somebody asking for a health check
    # means is "is it going wrong NOW". Those gave different answers within a
    # day of each other here: 131 defects on 2026-09-06 from a compile bug, and
    # 1 across 353 runs the day after it was fixed. Reporting 132 as one number
    # warns about a problem that no longer exists, and a warning that cries
    # wolf is one people stop reading - which costs more than never having
    # warned at all.
    by_day = collections.defaultdict(lambda: {"requests": 0, "defects": 0,
                                               "unsure": 0})
    for row in entries:
        day = str(row.get("at", ""))[:10]
        if not day:
            continue
        bucket = by_day[day]
        bucket["requests"] += 1
        judged = "" if row.get("ok") else judged_as(row)
        if judged in DEFECTS:
            bucket["defects"] += 1
        elif judged in UNSURE:
            bucket["unsure"] += 1

    newest = max(by_day) if by_day else None
    nothing = {"requests": 0, "defects": 0, "unsure": 0}
    recent = dict(by_day.get(newest, nothing)) if newest else nothing
    recent["day"] = newest

    return {
        "requests": len(entries),
        "failed": len(failed),
        "by_day": dict(by_day),
        "recent": recent,
        "defects": defects,
        "refusals": refusals,
        "unsure": unsure,
        "unclassified": unclassified,
        "per_fragment": dict(per_fragment),
        "per_op": dict(per_op),
        "unnamed_fragment_runs": unnamed,
        "documents": collections.Counter(
            r["document"] for r in entries if r.get("document")),
        "sessions": len(set(r.get("session") for r in entries if r.get("session"))),
        "first": str(entries[0].get("at", ""))[:10] if entries else None,
        "last": str(entries[-1].get("at", ""))[:10] if entries else None,
    }


def wanted_but_unprovided():
    """
    The other half of the gap, from the capability registry rather than the log.

    Imported rather than re-derived: heron_capability owns "a capability with
    no provider IS the capability gap", and a second implementation of that
    sentence would eventually disagree with the first. Returns an empty list if
    the store is not available - a missing knowledge store must not stop the
    log half of this report, which needs nothing but a file.
    """
    try:
        sys.path.insert(0, os.path.join(ROOT, "brain"))
        import heron_scope as SCOPE
        import heron_capability as CAP
        store = SCOPE.open_scope(SCOPE.GLOBAL)
        try:
            return CAP.gaps(store)
        finally:
            close = getattr(store, "close", None)
            if callable(close):
                close()
    except Exception:
        # Deliberately broad. This half is a bonus; the log half is the
        # deliverable, and a knowledge store that will not open must not take
        # the report down with it.
        return []


def _stat(values):
    """
    median and worst, or None when nothing was timed.

    THE MIDDLE OF AN EVEN COUNT IS BETWEEN TWO VALUES, and taking the upper
    one of the pair made the median of TWO runs the slower of them - so a
    fragment run twice at 10 ms and 100 ms was reported as *median 100,
    worst 100*. Two runs is the ordinary case for most of the library, which
    is exactly where a reader has the least context to notice. This file
    already refuses to average a missing duration with a real one because
    "that is how a timing report starts lying"; this is the same rule one
    function along. Row 5b-93.
    """
    if not values:
        return None, None
    ordered = sorted(values)
    middle = len(ordered) // 2
    if len(ordered) % 2:
        return ordered[middle], ordered[-1]
    return (ordered[middle - 1] + ordered[middle]) // 2, ordered[-1]


def report(found, gaps, skipped=0, out=None):
    """The report, in the words a modeller would use."""
    write = (out or sys.stdout).write

    write("CAPABILITY GAP REPORT\n")
    write("=" * 66 + "\n")
    if not found["requests"]:
        write("The audit trail is empty. Nothing has been asked of Heron yet,\n")
        write("so there is nothing to report - which is not the same as no gaps.\n")
        return
    write("%d requests, %s to %s, %d Revit session(s)\n"
          % (found["requests"], found["first"], found["last"], found["sessions"]))
    write("%d refused or failed (%d%%)\n"
          % (found["failed"], 100 * found["failed"] // found["requests"]))
    if skipped:
        write("%d unreadable line(s) skipped\n" % skipped)
    write("\n")

    write("THINGS HERON COULD NOT DO  (defects - these are the gaps)\n")
    write("-" * 66 + "\n")
    if not found["defects"]:
        write("  None known.%s\n" % (
            "" if found["unsure"] or found["unclassified"] else
            " Every failure was a refusal Heron was right to make."))
    for code, count in found["defects"].most_common():
        write("  %5d x  %-20s %s\n" % (count, code, DEFECTS[code]))
    write("\n")

    write("THINGS HERON DECLINED, CORRECTLY  (not gaps - do not build for these)\n")
    write("-" * 66 + "\n")
    if not found["refusals"]:
        write("  None.\n")
    for code, count in found["refusals"].most_common():
        write("  %5d x  %-20s %s\n" % (count, code, CORRECT_REFUSALS[code]))
    write("\n")

    if found["unsure"]:
        write("STOPPED IN REVIT  (a refused change or a fault in Heron - not known which)\n")
        write("-" * 66 + "\n")
        for code, count in found["unsure"].most_common():
            write("  %5d x  %-20s %s\n" % (count, code, UNSURE[code]))
        write("\n")

    if found["unclassified"]:
        write("FAILURES THIS REPORT CANNOT CLASSIFY\n")
        write("-" * 66 + "\n")
        for code, count in found["unclassified"].most_common():
            write("  %5d x  %s\n" % (count, code))
        write("  Add each to CORRECT_REFUSALS or DEFECTS in brain/heron_gaps.py.\n")
        write("  Until then they are counted as failures and judged as neither.\n")
        write("\n")

    write("BY FRAGMENT  (most failures first, then slowest)\n")
    write("-" * 66 + "\n")
    rows = []
    for name, bucket in found["per_fragment"].items():
        median, worst = _stat(bucket["ms"])
        rows.append((bucket["failed"], worst or 0, name, bucket, median, worst))
    rows.sort(key=lambda r: (-r[0], -r[1]))
    if not rows:
        write("  No run names a fragment yet.\n")
    for _, _, name, bucket, median, worst in rows[:15]:
        write("  %-34s %4d run(s)  %3d failed  median %5s ms  worst %6s ms\n"
              % (name[:34], bucket["runs"], bucket["failed"],
                 "-" if median is None else median,
                 "-" if worst is None else worst))
    if found["unnamed_fragment_runs"]:
        write("\n  %d fragment run(s) name no fragment. They were refused before\n"
              % found["unnamed_fragment_runs"])
        write("  Revit ran them, or predate 2026-09-07, when the name was first kept.\n")
        write("  They can be counted but never attributed.\n")
    write("\n")

    write("BY OPERATION\n")
    write("-" * 66 + "\n")
    for op, bucket in sorted(found["per_op"].items(),
                             key=lambda kv: -kv[1]["runs"]):
        median, worst = _stat(bucket["ms"])
        write("  %-22s %4d run(s)  %3d failed  median %5s ms  worst %6s ms\n"
              % (op, bucket["runs"], bucket["failed"],
                 "-" if median is None else median,
                 "-" if worst is None else worst))
    write("\n")

    write("MODELS\n")
    write("-" * 66 + "\n")
    for name, count in found["documents"].most_common():
        write("  %-40s %4d request(s)\n" % (name[:40], count))
    write("\n")

    write("WANTED, WITH NOBODY TO DO IT  (from the capability registry)\n")
    write("-" * 66 + "\n")
    if not gaps:
        write("  Nothing recorded. Note this is only what somebody WROTE DOWN\n")
        write("  as needed - a silence here is not proof that nothing is missing.\n")
    for name, why in gaps:
        write("  %-34s %s\n" % (name, why))


def main(argv):
    # Rows 5b-2041 to 5b-2044: print safely on a cp1252 console.
    import heron_console
    heron_console.safe_streams()

    days = None
    if "--days" in argv:
        try:
            days = int(argv[argv.index("--days") + 1])
        except (IndexError, ValueError):
            sys.stderr.write("--days needs a number, e.g. --days 7\n")
            return 2
        # AND A NUMBER IS NOT THE SAME AS A WINDOW. since() refuses below 1
        # as well, and this is the message worth reading at a command line.
        if days < 1:
            sys.stderr.write(
                "--days %d is not a window. Use 1 or more, or leave --days "
                "off for the whole trail.\n" % days)
            return 2

    entries, skipped = read()
    if not entries and not any(os.path.isdir(folder or "")
                               for folder in (audit_dir(), brain_audit_dir())):
        sys.stdout.write(
            "No audit trail found. Heron writes one the first time it is asked\n"
            "to do something; there is nothing here yet.\n")
        return 0

    entries = since(entries, days)
    report(analyse(entries), wanted_but_unprovided(), skipped)
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
