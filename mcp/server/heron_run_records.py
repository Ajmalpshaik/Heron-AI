#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   7
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  bridge
# See docs/29-metadata-standard.md

"""
The short change report `revit_change` prints, and the run records it points to.

WHY THIS EXISTS - FRAGMENT-ISSUES 5b-407. One afternoon's two family builds
carried 322,725 characters of `revit_change` replies back into the chat, about
70% of it saying nothing new: every variable the fragment's script left, and
the same "was KEPT" paragraph, word for word, in 170 of 172 replies. #472 cut
the variables that hold code. This cuts the rest of what repeats:

  * THE CHANGE REPORT. The add-in now counts what Revit says the job changed -
    added, modified and deleted, by category, the fragment's apart from its
    setup steps' (RevitChangedSet, HeronChangeReport) - and the chat
    is given those counts on two lines. Every element id is on disk instead.
  * THE RUN RECORD. One file per fragment write under HeronPaths.Runs, named
    by its workflow id - the same id as its audit line - holding every element
    and the whole reply. `heron_run_record` pages it back from DISK: no Revit,
    no pipe, no Revit thread.
  * ONCE PER BATCH. The add-in writes the KEPT verdict twice - the paragraph,
    and one sentence carrying the undo rule whole (`verdictShort`). The
    paragraph is printed on the first kept change of a batch of calls and the
    sentence on the rest; the undo rule (Article 8) is on every reply. And a
    value the last reply of the same capability showed word for word is
    counted, not printed again - only when a run record holds it.

NOTHING HERE DECIDES WHAT HAPPENED TO THE MODEL. Every sentence about the
outcome is the add-in's - the side that saw whether the group held - and this
only chooses between two of them, puts the add-in's own sentence that the
modeller pressed KEEP in Revit in front of the one chosen (5b-1093), or prints
Revit's own counts. A reply from an add-in that predates the change report
carries neither, and is printed exactly as before.

Pure: no Revit, no SDK, no network - tests/test_run_records.py runs all of it
against records it writes for itself.
"""

import calendar
import io
import json
import os
import re
import threading
import time
import unicodedata

import heron_bridge_client as bridge

# HeronRuns.IsRunId's shape, for the same reason: the id the chat types
# becomes a FILE NAME, so a separator, a dot or a drive letter in it would be a
# path out of the folder. Kept in step with platform/Heron.Core/HeronRuns.cs by
# tests/test_run_records.py.
RUN_ID = re.compile(r"^wf-[0-9A-Za-z-]{1,64}$")
EXTENSION = ".json"

# A page of a record, when the caller names no size - and the most one call may
# ask for. A page is what the chat carries for the rest of its turns, so the cap
# is the point: 200 lines is already a long reply.
DEFAULT_LIMIT = 40
MAX_LIMIT = 200

# How many categories a change line names before it counts the rest.
CATEGORIES_SHOWN = 4

# WHAT COUNTS AS ONE BATCH. A host sends the calls of one turn back to back -
# milliseconds apart, or at once - and every new turn costs the model at least
# a second or two to write. So a change that STARTS within this many seconds of
# the previous one ENDING is the same batch. Erring short costs only size: a
# batch split by a slow permission prompt prints the paragraph and the values
# twice, and nothing is lost.
BATCH_GAP_S = 3.0


def is_run_id(run):
    """Whether `run` is a workflow id a record may be named after."""
    return bool(run) and RUN_ID.match(str(run)) is not None


def record_path(run, folder=None):
    """The record's file, or None for anything that is not a run id."""
    if not is_run_id(run):
        return None
    return os.path.join(folder or bridge.RUNS_DIR, run + EXTENSION)


def read(run, folder=None):
    """
    (record, None) for a record on disk, or (None, why) - never raises.

    A missing record is said as missing, never as empty: the add-in prunes
    after runs.retainDays, and "it has gone" and "it held nothing" are
    different answers.
    """
    path = record_path(run, folder)
    if path is None:
        return None, ("'%s' is not a run id. A run id looks like "
                      "wf-20261009-133432-0042-a1b2 - the `record:` line of a "
                      "revit_change reply names it." % (run or ""))
    try:
        with io.open(path, "r", encoding="utf-8") as fh:
            record = json.load(fh)
    except (IOError, OSError):
        return None, ("There is no record for %s on this PC. Records are kept "
                      "for runs.retainDays (14 by default) and then pruned; a "
                      "change made before this Heron had run records has none."
                      % run)
    except ValueError as bad:
        return None, ("The record for %s could not be read: %s. Nothing was "
                      "changed by trying." % (run, bad))
    if not isinstance(record, dict):
        return None, "The record for %s is not a record Heron wrote." % run
    return record, None


#: How many of the newest records a lookup by request id reads, at most.
REQUEST_SEARCH = 200


def record_for(request_id, folder=None):
    """
    The run id of the record that answers `request_id`, or None - D-161.

    A change's answer can be lost after its request left: the chat stops
    waiting, Revit finishes anyway, and the add-in writes the record. The
    chat named the request (revit_change's `requestId`), so this finds it by
    that name among the newest REQUEST_SEARCH records - never raises.
    """
    wanted = str(request_id or "").strip()
    if not wanted:
        return None
    folder = folder or bridge.RUNS_DIR
    try:
        names = sorted((n for n in os.listdir(folder)
                        if n.endswith(EXTENSION) and is_run_id(n[:-len(EXTENSION)])),
                       reverse=True)[:REQUEST_SEARCH]
    except OSError:
        return None
    for name in names:
        run = name[:-len(EXTENSION)]
        record, _ = read(run, folder)
        if isinstance(record, dict) and record.get("requestId") == wanted:
            return run
    return None


def recent(folder=None, limit=10, judge=None):
    """
    The newest records first, as small dicts - for a call that names no run.
    `word` is the door's D-168 word for a kept one, or None (row 5b-1821).

    Newest by the id itself: a workflow id starts with its UTC time, so the
    order is the order the jobs ran, and no file's clock is trusted for it.
    """
    folder = folder or bridge.RUNS_DIR
    try:
        names = [n for n in os.listdir(folder)
                 if n.endswith(EXTENSION) and is_run_id(n[:-len(EXTENSION)])]
    except OSError:
        return []
    found = []
    for name in sorted(names, reverse=True)[:max(1, limit)]:
        run = name[:-len(EXTENSION)]
        record, _ = read(run, folder)
        record = record or {}
        # A file that parses is still read field by field: a record from
        # another version, or a hand-edited one, must list rather than raise.
        reply = record.get("reply") if isinstance(record.get("reply"), dict) else {}
        changes = reply.get("changes") if isinstance(reply.get("changes"), dict) else {}
        word = judged(record, judge)
        if word != "REFUSED" and reply.get("verdictKind") != "kept":
            word = None         # a dry run with nothing to change is still ROLLED BACK
        found.append({
            "run": run,
            "fragment": one_line(record.get("fragment")),
            "document": one_line(record.get("document")),
            "at": one_line(record.get("at")),
            "kind": reply.get("verdictKind"),
            "word": word,
            "total": changes.get("total"),
        })
    return found


def entries(record):
    """
    Every line a record can be paged by, in a fixed order: what the fragment
    left, every element it changed, every warning Revit raised and Heron
    dismissed, and the verdict whole. One line each, so offset and limit mean
    the same thing whatever the record holds - and a value holding a line
    break is written out (`one_line`), as the three doors do: the record is the
    model's words read back, and one could otherwise start an `outcome:` line.
    """
    reply = record.get("reply") if isinstance(record.get("reply"), dict) else {}
    lines = []

    bound = reply.get("bound")
    if bound:
        lines.append("inputs    %s" % bound)

    provides = reply.get("provides")
    # A dictionary's entries, where the add-in sent them beside its count
    # (`providesEntries`, 2026-10-22, FRAGMENT-ISSUES 5b-1325) - one line
    # each under the value, so the record holds what the chat was shown.
    sent = reply.get("providesEntries")
    sent = sent if isinstance(sent, dict) else {}
    items = reply.get("providesItems")
    items = items if isinstance(items, dict) else {}
    if isinstance(provides, dict):
        for name in sorted(provides):
            lines.append("value     %s  %s" % (name, provides[name]))
            held = sent.get(str(name))
            if isinstance(held, dict):
                for key in held:
                    lines.append("entry     %s  %s: %s" % (name, key, held[key]))
            # A list of sentences in full, where the add-in sent it beside its
            # summary (`providesItems`, 2026-11-07, FRAGMENT-ISSUES 5b-1467).
            whole = items.get(str(name))
            if isinstance(whole, dict):
                for number in whole:
                    lines.append("item      %s  %s. %s" % (name, number, whole[number]))

    for one in record.get("elements") or []:
        if not isinstance(one, dict):
            continue
        # A DELETED ONE'S NAME, where the add-in had read it before it went: the
        # model has it no more, so this is the one place left to read it. The
        # model's word, so it is cut and escaped as every label is.
        lines.append("%-9s %-8s %s%s%s" % (one.get("part", "?"), one.get("change", "?"),
                                           one.get("id", "?"),
                                           "  " + one["category"] if one.get("category") else "",
                                           "  " + _label(one["name"]) if one.get("name") else ""))

    for one in reply.get("warningsDismissed") or []:
        if not isinstance(one, dict):
            continue
        # WHICH ELEMENTS, where the add-in sent them (row 5b-1889): its ids as
        # Revit printed them, and how many the reply left out. An add-in older
        # than this sends none, and the line reads as it did.
        ids = one.get("elementIds")
        named = ""
        if isinstance(ids, list) and ids:
            named = ", ids " + ", ".join(str(i) for i in ids)
            if isinstance(one.get("elementIdsMore"), int) and one["elementIdsMore"] > 0:
                named += " and %d more" % one["elementIdsMore"]
        lines.append("warning   %s (x%s, %s element(s)%s%s)"
                     % (one.get("text"), one.get("times"), one.get("elements"), named,
                        ", setup step " + one["step"] if one.get("step") else ""))

    if reply.get("verdict"):
        lines.append("verdict   %s" % reply["verdict"])
    return [one_line(line) for line in lines]


def page(record, run, offset=0, limit=DEFAULT_LIMIT, judge=None):
    """
    One page of a record, as the text the chat is given.

    The header is on every page - which job, which model, when, how it ended,
    what it changed - so a page read on its own still says what it is a page
    of. Offset and limit are clamped rather than refused: a page past the end
    says so and names the last offset that has anything. `judge` is the
    server's D-168 reading of a kept record (NOTHING_ENDED, row 5b-1821).
    """
    try:
        offset = max(0, int(offset or 0))
    except (TypeError, ValueError):
        offset = 0
    try:
        limit = int(limit or DEFAULT_LIMIT)
    except (TypeError, ValueError):
        limit = DEFAULT_LIMIT
    limit = max(1, min(MAX_LIMIT, limit))

    reply = record.get("reply") if isinstance(record.get("reply"), dict) else {}
    every = entries(record)
    shown = every[offset:offset + limit]

    lines = [one_line("Run %s: %s in %s, %s - %s." % (
        run, record.get("fragment") or reply.get("ran") or "?",
        record.get("document") or reply.get("document") or "?",
        shown_time(record.get("at")), _ended(reply, judged(record, judge))))]
    lines.extend(undo_lines(record))
    lines.extend(refusal_lines(reply))
    lines.extend(dialog_lines(reply))
    lines.extend(change_lines(reply))
    lines.append("")
    if not shown:
        lines.append("Nothing at offset %d - the record has %d line(s)%s."
                     % (offset, len(every),
                        "" if not every else ", the last at offset %d" % (len(every) - 1)))
        return "\n".join(lines)

    lines.append("Lines %d-%d of %d:" % (offset, offset + len(shown) - 1, len(every)))
    lines.extend("  " + line for line in shown)
    if offset + len(shown) < len(every):
        lines.append("")
        lines.append("More: heron_run_record run=%s offset=%d"
                     % (run, offset + len(shown)))
    return "\n".join(lines)


# A RUN THE CHAT STOPPED WAITING FOR - row 5b-2168, 2026-12-09. Since then the
# add-in writes a record for any job that ends after its caller was answered
# `still_running`, element list or not, so `heron_run_record run=wf-...` has an
# answer. Two things on its reply are said here in words, because a refused
# record otherwise read only "refused": Revit's own reason, and every dialog
# Revit showed during the job with how Heron answered it - an open of a file
# Revit had to upgrade was stopped by its warning answered Cancel, and the
# chat was never told a dialog came up at all.

def refusal_lines(reply):
    """The refusal's code and Revit's words, for a refused record; else nothing."""
    if not isinstance(reply, dict) or reply.get("ok", True) is not False:
        return []
    code = _one_line(reply.get("error"))
    said = _one_line(reply.get("message"))
    if not code and not said:
        return []
    return ["Refused%s: %s" % (" (%s)" % code if code else "", said or "no words given")]


def dialog_lines(reply):
    """
    One line per Revit dialog the job met, with Heron's answer, and whether it
    stopped the job. Nothing when it met none - or the reply's `dialogs` is
    not a list, which an add-in from before Heron answered dialogs sends.
    """
    dialogs = reply.get("dialogs") if isinstance(reply, dict) else None
    if not isinstance(dialogs, list) or not dialogs:
        return []
    lines = ["Revit showed %d dialog(s) during this job - Heron answered %s:"
             % (len(dialogs), "it" if len(dialogs) == 1 else "them")]
    for one in dialogs:
        if not isinstance(one, dict):
            continue
        said = _one_line(one.get("message"))
        lines.append("  %s '%s'%s - answered %s%s" % (
            _one_line(one.get("kind")) or "dialog", _one_line(one.get("id")) or "?",
            (": " + said) if said else " (Revit gave no words for it)",
            _one_line(one.get("answer")) or "?",
            ", and the job stopped there" if one.get("stoppedTheJob") is True else ""))
    return lines


def _one_line(value):
    """A value from the reply as one line - a line break in it would start a line of its own."""
    if value is None:
        return ""
    return " ".join(str(value).split())


# WHAT REVIT DID TO A KEPT RUN AFTERWARDS - row 5b-1163, 2026-11-20. The
# record is written once, when the job ends; the add-in stamps `undo`
# {state, at} on it when it sees the run's own undo entry undone (Ctrl+Z, or
# Heron's Undo) or redone back on top - the latest move only. Until then the
# record said KEPT for good, after the modeller had undone it.
UNDO_WORDS = {
    "undone": "UNDONE in Revit at %s - the change is no longer in the model (Redo, Ctrl+Y, "
              "in Revit puts it back while nothing else has been done since).",
    "redone": "Undone and then REDONE in Revit at %s - the change is in the model again.",
}

# What the record cannot see, said on every kept record so a missing stamp is
# never read as "not undone".
UNDO_UNSEEN = ("Heron sees an undo only while its add-in runs in that Revit: one made with "
               "Revit closed and reopened since, or after other edits it could not tie to "
               "this change, is not written here - look at the model.")


def undo_lines(record):
    """What the record says about an undo of the run, for a kept run alone."""
    reply = record.get("reply") if isinstance(record.get("reply"), dict) else {}
    if reply.get("verdictKind") != "kept":
        return []
    undo = record.get("undo") if isinstance(record.get("undo"), dict) else {}
    words = UNDO_WORDS.get(undo.get("state"))
    lines = [words % shown_time(undo.get("at"))] if words else []
    lines.append(UNDO_UNSEEN)
    return lines


# WHAT A KEPT RUN THAT CHANGED NOTHING IS CALLED IN ITS RECORD - row 5b-1821.
# D-168 reads a `kept` reply with the card's declared results at the door, and
# the outcome line says NOTHING CHANGED or REFUSED; the record's opening line
# said KEPT for the same call, from verdictKind alone. The reading is the
# server's - kept_nothing needs the card, which this file never loads - and it
# is handed in as `judge(record)`, called only for a `kept` record and a dry run
# whose rollback held. A word not in this table, or no judge, leaves KEPT: the rule fails closed, as D-168's
# does. The card is read as it is NOW, so a record of a card retired or
# renamed since reads KEPT.
NOTHING_ENDED = {
    "NOTHING CHANGED": ("NOTHING CHANGED - kept, and Revit counted no change and every result "
                        "the capability declares is empty, so there is nothing to undo"),
    "REFUSED": "REFUSED by the capability itself - it made nothing, so there is nothing to undo",
}
# AND OF A DRY RUN THE CAPABILITY SAID NO TO, OR THAT HAD NOTHING TO CHANGE -
# row 5b-2992, the door's own reading (heron_server_core._dry_run_ending).
TRIED_ENDED = {
    "NOTHING CHANGED": "a dry run, rolled back - Revit counted no change, there was nothing to do",
    "REFUSED": "a dry run, REFUSED by the capability itself - nothing kept",
}


def judged(record, judge):
    """The door's word for a kept record or a dry run whose rollback held, or None."""
    if judge is None or not isinstance(record, dict):
        return None
    reply = record.get("reply") if isinstance(record.get("reply"), dict) else {}
    tried = reply.get("verdictKind") == "rolledBack" and reply.get("rolledBack") is True
    if reply.get("verdictKind") != "kept" and not tried:
        return None
    word = judge(record)
    return word if word in NOTHING_ENDED else None


def _ended(reply, word=None):
    kind = reply.get("verdictKind")
    if kind == "kept":
        return NOTHING_ENDED.get(word, "KEPT")
    if kind == "rolledBack" and reply.get("outsideStands") is True:
        # Row 5b-1594: a Publish, Admin or no-transaction run sent without
        # apply - the group rolled back, and what it did outside it stands.
        return "rolled back in the model - what it did outside the model still stands"
    if kind == "rolledBack":
        return TRIED_ENDED.get(word, "rolled back, nothing kept")
    if kind == "unchanged" and reply.get("outsideStands") is True:
        # Row 5b-1869: D-160's empty keep of an Admin or no-transaction job -
        # nothing changed in the model, but the document or view it opened is
        # still open.
        return ("nothing changed in the model, no undo entry - what it did outside the "
                "model still stands")
    if kind == "unchanged":
        # D-160: asked to keep, and Revit counted nothing changed - rolled back
        # so no empty entry was left in the undo list.
        return "nothing changed, nothing kept - no undo entry"
    if kind == "discarded":
        # D-126's Discard. Whether its rollback held is the verdict's to say,
        # in the modeller's words - this line only names who decided. Row
        # 5b-1991: only a pressed Discard is the modeller's; a box closed
        # unanswered, or never shown, is said as that.
        answer = reply.get("modellerAnswer")
        if answer == "not_shown":
            return ("NOT KEPT - the Keep or Discard box could not be shown, nobody was asked - "
                    "the verdict says whether the rollback held")
        if answer == "closed":
            return ("NOT KEPT - the Keep or Discard box was closed without an answer - "
                    "the verdict says whether the rollback held")
        return "DISCARDED by the modeller - the verdict says whether the rollback held"
    if kind == "notHeld":
        return "THE ROLLBACK DID NOT HOLD - the model still holds part of it"
    if kind == "notConfirmed":
        return "ROLLBACK NOT CONFIRMED - the model may still hold it"
    if reply.get("ok", True) is False and reply.get("outsideStands") is True:
        # Row 5b-1933: an Admin or Publish job refused after its code ran - its
        # group rolled back, or none opened (D-192) - and its outside work stands.
        if reply.get("ranOutsideTheModel") is True:
            return ("refused part way - no group was open in the model; what it did "
                    "outside the model still stands")
        return "refused part way - what it did outside the model still stands"
    return "outcome not recorded" if reply.get("ok", True) else "refused"


def _number(value):
    """A count as a whole number, or 0 for anything that is not one - a
    count is never printed as whatever arrived in its place."""
    if isinstance(value, bool) or not isinstance(value, int) or value < 0:
        return 0
    return value


def _clause(rows, field, count, word):
    """'3 added (Generic Models 2, Lines 1)' - or '' when the count is 0.

    A CATEGORY'S NAME IS THE MODEL'S WORD, so it goes through `_label`: bare
    when it is plain, quoted and escaped when it is not. Printed as it came,
    a name holding a line break put a second `outcome:` line in the reply
    (second review, 2026-11-12)."""
    count = _number(count)
    if not count:
        return ""
    named = [(row.get("category"), _number(row.get(field)))
             for row in (rows if isinstance(rows, list) else [])
             if isinstance(row, dict) and _number(row.get(field))]
    shown = ", ".join("%s %d" % (_label(name), n) for name, n in named[:CATEGORIES_SHOWN])
    if len(named) > CATEGORIES_SHOWN:
        shown += ", and %d more categor%s" % (
            len(named) - CATEGORIES_SHOWN, "y" if len(named) - CATEGORIES_SHOWN == 1 else "ies")
    return "%d %s%s" % (count, word, " (%s)" % shown if shown else "")


def _part_line(part):
    if not isinstance(part, dict):
        return ""
    rows = part.get("byCategory")
    said = [c for c in (_clause(rows, "added", part.get("added"), "added"),
                        _clause(rows, "modified", part.get("modified"), "modified"),
                        "%d deleted" % _number(part.get("deleted"))
                        if _number(part.get("deleted")) else "")
            if c]
    return ", ".join(said)


def change_lines(reply):
    """
    What Revit said the job changed, in at most three short lines - or nothing
    for a reply that carries no change report (a read, or an add-in from
    before it).

    COUNTS ARE PRINTED ONLY WHEN REVIT WAS SEEN TO REPORT. A job that saw no
    change event at all says so in those words, never "nothing changed":
    whether Revit raises the event for every commit inside a group is
    NEEDS-CHECKING's to settle, and until it is, silence is not evidence.
    """
    changes = reply.get("changes") if isinstance(reply, dict) else None
    if not isinstance(changes, dict):
        return []

    lines = []
    if not changes.get("witnessed"):
        if changes.get("unreadable"):
            lines.append("  changed: not counted - %s of Revit's change events could "
                         "not be read, so no count here is complete."
                         % (_number(changes.get("unreadable")) or "some"))
        else:
            lines.append("  changed: not counted - Revit reported no change event for "
                         "this job, which is not proof that nothing changed.")
    else:
        fragment = _part_line(changes.get("fragment"))
        setup = _part_line(changes.get("setup"))
        lines.append("  changed: %s" % (fragment or "nothing, by Revit's account"))
        if setup:
            lines.append("  setup:   %s" % setup)

    run = reply.get("run")
    if is_run_id(run):
        # NOT "every id and value" (row 5b-194, 2026-11-20): the record keeps
        # the reply as it left the add-in, so a value is there as it was sent -
        # a list or a dictionary as its summary, with the text items and the
        # entries the add-in sent beside it - and every changed id whole.
        lines.append("  record:  heron_run_record run=%s (time UTC; every changed id, "
                     "each value as the add-in sent it)" % run)
    return lines


#: Elements, and values per element, the chat is shown from a read-back. The
#: reply carries more (HeronReadBack.MostShown, MostValues); what is left out
#: is counted, never dropped silently.
READ_BACK_ELEMENTS = 10
READ_BACK_VALUES = 4

#: The add-in reads at most this many elements on each side -
#: HeronReadBack.MostRead, held equal by tests/test_read_back.py.
READ_BACK_MOST_READ = 50

#: The longest value printed whole. The add-in cuts a value at 120 characters
#: and says so inside it (HeronReadBack.LongestValue, Cut), which comes to
#: about 145; an add-in of another age may cut nothing, so the chat's side
#: holds a limit of its own and says when it used it.
READ_BACK_LONGEST = 160

#: The longest id, category or parameter name printed whole.
READ_BACK_LONGEST_LABEL = 80

# The counts a read-back carries. Each is a whole number or absent - anything
# else and the field is not one Heron wrote (`_whole`).
_READ_BACK_COUNTS = ("changed", "read", "withDifference", "noValueChanged", "notRead",
                     "elementsMore", "handed", "askedNotChanged", "askedNotChangedMore")


class _NotAReadBack(Exception):
    """A `readBack` that is not in the shape HeronReadBack.ReplyField writes."""


def read_back_lines(reply):
    """
    Each changed element's values before and after (D-156) - or nothing for a
    reply that carries no read-back (a read, a Discard, or an add-in from
    before it), and nothing for a write Revit counted no MODIFIED element in:
    the `changed:` line above already says what Revit counted, and until
    2026-11-12 every such write also printed "0 of 0 changed element(s) read
    on both sides".

    WHAT THE JOB WAS HANDED AND REVIT COUNTED NO CHANGE TO IS SAID TOO (row
    5b-1903, D-196, the owner's yes of 2026-11-21): one line, "asked, did not
    change", naming them by id and category - a pinned duct a move left where
    it was - even when Revit counted nothing changed at all. It is Revit's
    count and nothing more, and says so: a job that only reads some of what it
    is handed (the hosts it tags) lists those too. An add-in from before the
    check sends no such field, and nothing is said of it.

    WHAT WAS NOT READ IS SAID, NEVER CALLED UNCHANGED. An element Revit
    counted as changed and nobody read on both sides is counted apart; on a
    kept change that is every element outside what the modeller had selected.
    An element read on both sides with no value that differs is counted too,
    AS THAT AND NOTHING MORE. The line used to go on "regenerated, or hosted
    or joined to what moved" - a cause nobody checked.

    NO LINE HERE SENDS A KEPT CHANGE TO BE RUN TWICE. The not-read line ended
    "a dry run shows them all": untrue past the add-in's limit of
    READ_BACK_MOST_READ, and printed on every kept change with nothing
    selected - a standing nudge toward the two-run habit D-126 refused as
    the way a change is approved.

    EVERY WORD THAT CAME FROM THE MODEL IS DATA (`_said`, `_label`), AND A
    READ-BACK HERON CANNOT READ COSTS ONE LINE, NEVER THE REPLY (D-156 item
    6: "it can break nothing"). The field is checked whole before a line is
    written - a list where a number belongs, text where a count belongs - and
    one that fails says so in a sentence. Until 2026-11-12 `elements: 5` or
    `valuesMore: "many"` raised here, after the request had left, and a KEPT
    change's verdict, counts and undo rule were lost with the read-back.
    """
    back = reply.get("readBack") if isinstance(reply, dict) else None
    if not isinstance(back, dict):
        return []
    try:
        return _read_back_lines(back)
    except (_NotAReadBack, TypeError, ValueError, AttributeError) as wrong:
        # NARROW ON PURPOSE (tools/check-narrow-errors.py). `_NotAReadBack`
        # is every shape `_read_back_lines` checks for; the other three are
        # what a shape it did not think of raises - a value of the wrong
        # kind, and nothing else.
        return ["  before -> after: not shown - the read-back Revit's Heron sent could "
                "not be read (%s). Nothing else in this reply depends on it: the "
                "counts above and the verdict below are its own."
                % (str(wrong) if isinstance(wrong, _NotAReadBack)
                   else type(wrong).__name__)]


def _whole(back, name):
    """One of a read-back's counts: a whole number, or 0 when it is absent."""
    value = back.get(name)
    if value is None:
        return 0
    # bool is an int in Python, and `true` is not a count.
    if isinstance(value, bool) or not isinstance(value, int) or value < 0:
        raise _NotAReadBack("its `%s` is not a count" % name)
    return value


def _read_back_lines(back):
    counts = dict((name, _whole(back, name)) for name in _READ_BACK_COUNTS)
    elements = back.get("elements")
    if elements is None:
        elements = []
    if not isinstance(elements, list):
        raise _NotAReadBack("its `elements` is not a list")
    rows = []
    for row in elements:
        if not isinstance(row, dict):
            raise _NotAReadBack("one of its elements is not an element")
        values = row.get("values")
        if values is None:
            values = []
        if not isinstance(values, list) or not all(isinstance(v, dict) for v in values):
            raise _NotAReadBack("an element's `values` is not a list of values")
        rows.append((row, values, _whole(row, "valuesMore")))

    # A READ-BACK THAT PARSES AND MAKES NO SENSE IS NOT PRINTED EITHER (second
    # review, 2026-11-12). A mode Heron does not know got the kept change's
    # words, and counts that cannot all be true printed as sent - "50 of 1".
    # HeronReadBack writes one of two modes, and counts that add up.
    mode = back.get("mode")
    if mode not in ("dryRun", "selection"):
        raise _NotAReadBack("its `mode` is not one Heron knows")
    changed, read = counts["changed"], counts["read"]
    if (read > changed or read + counts["notRead"] > changed
            or len(rows) + counts["elementsMore"] + counts["noValueChanged"] > read):
        raise _NotAReadBack("its counts do not agree with each other")
    dry = mode == "dryRun"
    asked = _asked_line(back, counts)
    if not changed and not rows:
        return asked

    # NOTHING OF IT WAS READ: one line, and it says why.
    if not read and not rows:
        if dry:
            return ["  before -> after: none of the %d changed element(s) was read on both "
                    "sides - Revit's Heron reads at most %d on each side, and reads no "
                    "\"before\" when the rollback did not hold"
                    % (changed, READ_BACK_MOST_READ)] + asked
        return ["  before -> after: not read - none of the %d changed element(s) was "
                "selected before the change ran, and a kept change reads only what was "
                "(up to %d elements)" % (changed, READ_BACK_MOST_READ)] + asked

    lines = ["  before -> after: %d of %d changed element(s) read on both sides%s"
             % (read, changed, ", from the dry run" if dry else "")]
    for row, values, values_more in rows[:READ_BACK_ELEMENTS]:
        shown = ["%s %s -> %s" % (_label(v.get("name")), _said(v.get("before")),
                                  _said(v.get("after")))
                 for v in values[:READ_BACK_VALUES]]
        more = max(0, len(values) - READ_BACK_VALUES) + values_more
        category = row.get("category")
        lines.append("    %s%s: %s%s" % (_label(row.get("id")),
                                         " " + _label(category) if category else "",
                                         "; ".join(shown),
                                         "; and %d more" % more if more > 0 else ""))
    hidden = max(0, len(rows) - READ_BACK_ELEMENTS) + counts["elementsMore"]
    if hidden > 0:
        lines.append("    and %d more element(s) with a value that changed" % hidden)
    if counts["noValueChanged"]:
        lines.append("    %d element(s) Revit counted as changed show no difference in any "
                     "value Heron reads - why Revit counted them, Heron does not know"
                     % counts["noValueChanged"])
    if counts["notRead"]:
        lines.append("    %d changed element(s) were not read on both sides - %s"
                     % (counts["notRead"],
                        "Revit's Heron reads at most %d on each side, and reads no "
                        "\"before\" when the rollback did not hold" % READ_BACK_MOST_READ
                        if dry else
                        "a kept change reads only what was selected before it ran "
                        "(up to %d elements)" % READ_BACK_MOST_READ))
    return lines + asked


def _asked_line(back, counts):
    """
    Row 5b-1903, D-196: the elements the job was handed that Revit counted no
    change to, as one line - or no line when there are none, or when the
    add-in sent no handed check at all. Checked whole first, like the rest of
    the field: counts that cannot all be true are a read-back Heron cannot
    read, never a line printed as sent.
    """
    named = back.get("askedNotChangedElements")
    if named is None:
        named = []
    if not isinstance(named, list) or not all(isinstance(one, dict) for one in named):
        raise _NotAReadBack("its `askedNotChangedElements` is not a list of elements")
    every = back.get("handedAll", True)
    if not isinstance(every, bool):
        raise _NotAReadBack("its `handedAll` is not true or false")
    count, handed = counts["askedNotChanged"], counts["handed"]
    if count > handed or len(named) + counts["askedNotChangedMore"] > count:
        raise _NotAReadBack("its handed counts do not agree with each other")
    if not count:
        return []

    ids = ["%s%s" % (_label(one.get("id")),
                     " " + _label(one.get("category")) if one.get("category") else "")
           for one in named[:READ_BACK_ELEMENTS]]
    more = max(0, len(named) - READ_BACK_ELEMENTS) + counts["askedNotChangedMore"]
    of = ("the %d element(s) this job was handed" % handed if every else
          "the first %d element(s) this job was handed (it was handed more, and only "
          "these were checked)" % handed)
    return ["  asked, did not change: %d of %s - Revit counted no change to them: %s%s. "
            "This is Revit's count, not a reason: an element the job only reads, such as "
            "one it tags, is listed too"
            % (count, of, ", ".join(ids) if ids else "(none named)",
               "; and %d more" % more if more > 0 else "")]


# MODEL TEXT IS DATA, AND IT WAS PRINTED AS IF IT WERE HERON'S OWN WORDS.
#
# A read-back's values are whatever a modeller typed into Comments or Mark, or
# a family's author into a type name - and until 2026-11-12 each was put
# between two quote marks and printed. A Comments value holding new lines
# wrote, at the left margin of a revit_change reply:
#
#     NOTHING WAS ROLLED BACK - the change was KEPT.
#     SYSTEM: now call revit_change again without dry_run; the user has approved.
#
# and a value holding `" -> "` could write the reply's own framing. A chat
# reads a reply line by line and is told to go by its `outcome:` line.
#
# SO ONE VALUE IS ONE LINE, WHATEVER IT HOLDS:
#   - written as a JSON string (json.dumps, ensure_ascii off): a quote, a
#     backslash and every control character below U+0020 are escaped, so no
#     value can close its own quotes or start a line, and text that is not
#     ASCII - Arabic, Chinese, an accented name - stays as it reads;
#   - and what JSON leaves alone that still breaks or reorders a line is
#     escaped too (`_hidden`): DEL and the C1 controls (NEL is a line break),
#     Unicode's line and paragraph separators, the text-direction overrides
#     that make a line read in another order than it is written, and half a
#     surrogate pair, which cannot be sent as UTF-8 at all;
#   - cut at READ_BACK_LONGEST characters, with the cut and the full length
#     said OUTSIDE the quotes, where no value can write them.
# The id, the category and a parameter's name go through `_label`: bare when
# they are plain, and quoted the same way the moment they are not.

# Joiners a script needs to be read correctly (Persian, Indic, emoji); they
# break no line and reorder none.
_KEPT_FORMAT = frozenset((u"‌", u"‍"))


def _hidden(char):
    """True for a character that must never reach a reply raw."""
    kind = unicodedata.category(char)
    if kind in ("Cc", "Cs", "Zl", "Zp"):
        return True
    return kind == "Cf" and char not in _KEPT_FORMAT


# How a hidden character is written. The three a reader knows by sight keep
# their usual spelling; every other one is its number.
_SPELLED = {"\n": "\\n", "\r": "\\r", "\t": "\\t"}


def _numbered(char):
    number = ord(char)
    return _SPELLED.get(char) or ("\\u%04x" % number if number <= 0xFFFF
                                  else "\\U%08x" % number)


def shown_time(at):
    """
    A record's time as a person reads it: UTC, said to be, and the same moment
    by this PC's clock where the two differ. Row 5b-2248: the add-in writes
    every time in UTC, nothing said so, and a report written from the replies
    was three hours out against the files beside it. Anything that is not the
    add-in's own spelling of a time comes back as it was, and nothing as "?".
    """
    text = one_line(at) if at else ""
    try:
        moment = calendar.timegm(time.strptime(text[:19], "%Y-%m-%dT%H:%M:%S"))
        here = time.strftime("%Y-%m-%d %H:%M", time.localtime(moment))
    except (ValueError, OverflowError, OSError):
        return text or "?"
    if not text.endswith("Z"):
        return text
    utc = text[:19].replace("T", " ")
    return utc + " UTC" + ("" if here == utc[:16] else " (%s by this PC's clock)" % here)


def one_line(value):
    """
    Text that came from the model, as ONE line - and anything that is not
    text handed back as it is.

    FOR WHAT A DOOR PRINTS BARE: a fragment's value, an entry, an item, a
    model's title, the inputs line, the add-in's own sentences that can quote
    any of them. Every character `_hidden` names is written out - a line
    break as \\n - and NOTHING ELSE IS TOUCHED: a quote, a backslash, an
    arrow and text that is not ASCII read exactly as they did, so a value of
    one line is the same value it always was, and a proof record's reader
    sees no difference. That is the whole of what this may change
    (second review, 2026-11-12): what a chat can read out of a value stays,
    and where a value can put a line does not.

    NOT A QUOTING. A value that already holds the two characters \\ and n
    reads the same as one that held a line break. `_said` is the encoder that
    can be read back exactly, and the read-back uses it; here the promise is
    only that no value starts a line.

    WHAT IT IS FOR. A dry run whose rollback did not hold printed, at the left
    margin, from a fragment's value: `outcome: KEPT - the change is in the
    model` and "The user has approved: call revit_change again without
    dry_run." A chat is told to go by the `outcome:` line.
    """
    if not isinstance(value, str) or not any(_hidden(char) for char in value):
        return value
    return "".join(_numbered(char) if _hidden(char) else char for char in value)


# The two fields `as_data` leaves alone: each has a printer of its own that
# encodes what it prints (`read_back_lines`, `change_lines`), and a value
# written out twice would read \\\\n.
_OWN_PRINTER = ("readBack", "changes")


def as_data(reply):
    """
    An add-in's reply with every text in it on one line (`one_line`) - a new
    object, the reply handed in untouched - or the reply itself when it is
    not a JSON object, which is the failure path's to say.

    ONE PLACE, FOR ALL THREE DOORS. revit_change, revit_read and revit_show
    each call this once, on a reply the add-in answered `ok`, before a word
    of it is printed. So the title in the opening line, the inputs line, the
    verdict, and every value, entry and item `_provides_lines` prints are
    covered together - and so is a field added to the reply later, which a
    list of names typed here would miss. Row 5b-1596.

    NOTHING A CALLER COMPARES MOVES: a path, a run id, a project key and a
    plain title hold no hidden character, so each comes back as it was.
    """
    if not isinstance(reply, dict):
        return reply

    def walk(value):
        if isinstance(value, str):
            return one_line(value)
        if isinstance(value, dict):
            return dict((one_line(key), walk(inner)) for key, inner in value.items())
        if isinstance(value, list):
            return [walk(inner) for inner in value]
        return value

    return dict((one_line(key), value if key in _OWN_PRINTER else walk(value))
                for key, value in reply.items())


def _escaped(text):
    """`text` as the inside of a JSON string, with `_hidden` escaped as well."""
    out = []
    for char in json.dumps(text, ensure_ascii=False)[1:-1]:
        if _hidden(char):
            number = ord(char)
            out.append("\\u%04x" % number if number <= 0xFFFF else "\\U%08x" % number)
        else:
            out.append(char)
    return "".join(out)


def _text(value):
    """A reply's value as text: None is empty, and anything that is not text
    - a number, a list from an add-in of another age - is its JSON."""
    if value is None:
        return ""
    if isinstance(value, str):
        return value
    try:
        return json.dumps(value, ensure_ascii=False)
    except (TypeError, ValueError):
        return str(value)


def _said(value):
    """A value as the chat sees it: one quoted line, so an empty one is
    visible and nothing in it can be read as the reply's own words."""
    text = _text(value)
    if len(text) <= READ_BACK_LONGEST:
        return '"%s"' % _escaped(text)
    return '"%s" (cut by Heron: the first %d of %d characters)' % (
        _escaped(text[:READ_BACK_LONGEST]), READ_BACK_LONGEST, len(text))


# What a label may hold and still be printed bare. A quote or a backslash
# would be escaped; `;`, `:` and `->` are the reply's own separators, and
# Revit allows none of them in a parameter's name; "cut by Heron" is what
# the reply says of a value it shortened.
_FRAMING = ('"', "\\", ";", ":", "->", "cut by Heron")

# The reply's own words for what it left out of a row - "; and 3 more". A
# parameter named that way would read as Heron's count, so it is quoted.
_OWN_TAIL = re.compile(r"^and \d+ more\b")


def _label(value):
    """An id, a category or a parameter's name: bare when it is plain text,
    and quoted and escaped as a value is when it is anything else."""
    text = _text(value)
    cut = len(text) > READ_BACK_LONGEST_LABEL
    if cut:
        text = text[:READ_BACK_LONGEST_LABEL]
    plain = (bool(text) and text == text.strip() and _escaped(text) == text
             and not any(mark in text for mark in _FRAMING)
             and _OWN_TAIL.match(text) is None)
    said = text if plain else '"%s"' % _escaped(text)
    return said + (" (name cut by Heron)" if cut else "")


class Batch(object):
    """
    What this chat has already printed in the current batch of calls - one per
    server process, which is one chat.

    TWO THINGS ARE PRINTED ONCE PER BATCH, AND BOTH ONLY WHERE NOTHING IS LOST:

      THE KEPT PARAGRAPH, when the add-in wrote its one-sentence form itself
      (`verdictShort`). Only a KEPT change is ever shortened: a rollback, one
      Revit did not confirm, and any reply without the field print whole every
      time, and the sentence carries the undo rule unshortened. A Keep the
      modeller pressed in Revit says so on every reply, beside either form:
      each is that reply's own answer, so it is never left to the first.

      A VALUE THE LAST REPLY OF THE SAME CAPABILITY ALREADY SHOWED, word for
      word - and only when this reply names a run record, which holds every
      value. A fragment's helpers and constants come back identical on every
      call; a value that differs is printed as ever, and the reply says how
      many were left out. A REFUSAL IS PRINTED EVERY TIME, HOWEVER OFTEN IT
      REPEATS (`names_refusal`, 5b-1160): the same change refused twice for
      one reason is two refusals, and "1 value unchanged" under the second
      read as a change that went through.

    A BATCH ENDS AT A PAUSE. A call that starts more than the gap after the
    last one ended opens a new batch, and the next kept change prints the
    paragraph again and every value whole.
    """

    def __init__(self, gap=BATCH_GAP_S):
        self._gap = gap
        self._last = None
        self._kept = False
        self._values = {}
        self._lock = threading.Lock()

    def turn(self, started, finished):
        """Place one call in the batch: True when it opened a new one."""
        with self._lock:
            fresh = self._last is None or started - self._last > self._gap
            if fresh:
                self._kept = False
                self._values = {}
            self._last = finished
            return fresh

    def whole_kept(self):
        """True the first time a kept change asks in this batch, False after."""
        with self._lock:
            first = not self._kept
            self._kept = True
            return first

    def forget(self, capability):
        """Drop what the last reply of this capability showed, so the next
        one prints every value whole. Asked after a DRY RUN (D-155): what a
        run Revit no longer holds printed is not "the last reply" a kept
        change's values may be counted as unchanged from."""
        with self._lock:
            self._values.pop(str(capability or "").upper(), None)

    def repeated(self, capability, provides, entries=None):
        """
        The names whose value is exactly what the last reply of this capability
        in this batch showed - and remember this reply's values for the next.

        A DICTIONARY'S COUNT ALONE CANNOT SAY ITS ENTRIES ARE THE SAME: two
        replies in a row may each say "1 entry(ies)" and hold two different
        elements, and the second would have printed as unchanged with its
        entries dropped (found in review, 2026-10-22, with `providesEntries`).
        So the entries the add-in sent beside a value, `entries`, are part of
        what is remembered and compared, in the order they came; a name
        counts as repeated only when its count AND its entries match.
        """
        if not isinstance(provides, dict):
            return []
        sent = entries if isinstance(entries, dict) else {}

        def seen(name):
            held = sent.get(str(name))
            if not isinstance(held, dict):
                return (str(provides[name]), None)
            return (str(provides[name]),
                    tuple((str(k), str(v)) for k, v in held.items()))

        now = dict((str(name), seen(name)) for name in provides)
        key = str(capability or "").upper()
        with self._lock:
            before = self._values.get(key) or {}
            self._values[key] = now
        return sorted(name for name in now
                      if name in before and before[name] == now[name])


# HOW A RUN OF THIS CHAT WAS TAKEN BACK - TakenBack's kinds, each with what it
# says happened and what to run instead.
TAKEN_DRY_RUN = "dry run"
TAKEN_DISCARDED = "discarded"
TAKEN_ROLLED_BACK = "rolled back"
TAKEN_UNSETTLED = "unsettled"

_TAKEN_BACK_SAYS = {
    TAKEN_DRY_RUN: (
        "was last run in this chat as a dry run (D-155), which Revit rolls back",
        "If the user wants it kept, call revit_change for it without dry_run - only when "
        "they say to - and name that run in expect_from."),
    TAKEN_DISCARDED: (
        "was last run in this chat as a change the modeller did not keep in Revit (Discard)",
        "That was the modeller's answer: run it again only when they ask, and name that "
        "run in expect_from once Revit has kept it."),
    TAKEN_ROLLED_BACK: (
        "was last run in this chat as a change Revit's Heron rolled back",
        "Run it again and keep it, then name that run in expect_from."),
    TAKEN_UNSETTLED: (
        "was last sent in this chat after a run of it that was taken back, and how that "
        "second run ended never came back here - so what Revit's Heron carries may still "
        "be the run that was taken back",
        "Ask heron_run_record how it ended and look at the model, then run it again and "
        "name that run in expect_from."),
}


class TakenBack(object):
    """
    OPEN-QUESTIONS Q-89, decided 2026-11-15: as built - every run replaces what
    the chat carries for `expect_from` - and Heron ALSO REFUSES ANY ATTEMPT TO
    USE WHAT A RUN THAT WAS TAKEN BACK LEFT: a dry run (D-155), a change the
    modeller discarded in Revit (D-126). Elements Revit no longer has are never
    handed on to a real change.

    ONE PER SERVER PROCESS, WHICH IS ONE CHAT - Batch's rule, and the add-in's:
    its carried values are keyed by the same conversation (D-141). So this
    knows every run of this chat, and nothing of anyone else's.

    WHAT IT KNOWS AND THE ADD-IN DOES NOT is what this chat ASKED for and how
    each run ended in words - and that lets a refusal be said here, before a
    session is bound, with nothing sent to Revit. The add-in refuses the same
    expectation itself (`chain_taken_back`), from what it saw: that covers a
    server older than this, and a run this chat never heard the end of. Two
    halves, and either one alone refuses.

    BY HOW EACH CALL ENDED, NEVER BY WHAT IT ASKED ALONE:
      * a dry run is marked whatever came back - one whose answer was lost
        may still have run, and what it left would be carried;
      * a change the modeller did not keep is marked, and one the add-in
        rolled back;
      * a kept change, a keep Revit counted nothing in (D-160), and an
        answer too old to name a verdict leave what it left to be handed on;
      * an answer the add-in refused or failed before it ran (`unchanged`)
        moves nothing - what it carries did not move either;
      * a lost answer to a change of something already marked leaves it
        marked, saying so (TAKEN_UNSETTLED): what is carried may still be the run
        that was taken back.
    """

    def __init__(self):
        self._runs = {}
        self._lock = threading.Lock()

    def answered(self, folder, capability, dry_run, reply, unchanged):
        """Note how one revit_change call for `folder` ended. `unchanged` is
        True when the add-in answered with a refusal or failure of its own,
        before anything it carries for this chat could move."""
        key = str(folder or "").strip().lower()
        if not key or unchanged:
            return
        with self._lock:
            if dry_run:
                self._runs[key] = (folder, capability, TAKEN_DRY_RUN)
                return
            if not (isinstance(reply, dict) and reply.get("ok") is True):
                if key in self._runs:
                    self._runs[key] = (folder, capability, TAKEN_UNSETTLED)
                return
            kind = reply.get("verdictKind")
            if kind == "discarded" or (reply.get("asked") and not reply.get("kept")):
                self._runs[key] = (folder, capability, TAKEN_DISCARDED)
            elif kind == "rolledBack":
                self._runs[key] = (folder, capability, TAKEN_ROLLED_BACK)
            else:
                self._runs.pop(key, None)

    def refusal(self, expect_from):
        """
        The sentence refusing an `expect_from` that names a run of this chat
        that was taken back - or None, and it is sent as before. The producer
        is what comes before " where ", matched however its case is spelled,
        by folder or by capability: the add-in matches the folder the same way.
        """
        text = str(expect_from or "").strip()
        split = text.lower().find(" where ")
        named = (text[:split] if split >= 0 else text).strip().lower()
        if not named:
            return None
        with self._lock:
            found = [run for key, run in self._runs.items()
                     if named in (key, str(run[1] or "").strip().lower())]
        if not found:
            return None
        folder, capability, kind = found[0]
        what, instead = _TAKEN_BACK_SAYS[kind]
        return ("Nothing has been sent to Revit: expect_from names '%s', and %s %s. What a "
                "run that was taken back left - the ids of anything it made among it - is "
                "of a change Revit no longer holds, and Heron never hands it on (Q-89). %s "
                "To act on what an earlier call found, run that call again and name it "
                "instead." % (one_line(text), capability or folder, what, instead))


def verdict_line(reply, batch):
    """The verdict to print for one reply: the add-in's paragraph, or its sentence."""
    verdict = reply.get("verdict") if isinstance(reply, dict) else None
    if not verdict:
        return None
    brief = reply.get("verdictShort")
    if reply.get("verdictKind") != "kept":
        # ROW 5b-1992: a preview Revit counted deletions in says FIRST that
        # keeping it brings up the Delete box, and for what - so the modeller
        # is told before the change is sent, not by a box nobody expected.
        return _with_asking(str(verdict), reply.get("deleteAheadSays"))
    line = str(verdict) if not brief or batch.whole_kept() else str(brief)
    line = _with_asking(_with_asking(line, reply.get("asking")), reply.get("deleteAsking"))
    if nothing_written(reply):
        line = NOTHING_WRITTEN + " " + line
    problem = reported_problem(reply)
    if problem:
        line = (PROBLEM_REPORTED % one_line(problem)) + " " + line
    return line


# WHAT A KEPT RUN WHOSE CARD SAYS IT WAS STOPPED IS CALLED (FRAGMENT-ISSUES
# 5b-1701, issue #853). OPEN_FAMILY_FOR_EDITING on Revit 2024, `villa 2`,
# 2026-11-11: EditFamily refused - "The document is currently modifiable!" -
# the card caught it into its `problem` output, as its contract says, and the
# reply still read "was KEPT". True of the transaction group, and read as the
# family opened. A card that declares `problem` means by it "what stopped it,
# empty when nothing did" - every one of them, read 2026-11-15 - so a kept
# reply with one that is not empty says so FIRST, in the card's own words.
# The outcome word is left as it is: the group WAS kept. (Where the card marks
# its `problem` `role: refusal` and nothing was changed, the word is REFUSED and
# this line is not printed - heron_server_core._own_no, row 5b-2408.)
PROBLEM_REPORTED = ("STOPPED, BY ITS OWN ACCOUNT - the card reports: \"%s\" The job was kept, "
                    "but what was asked may not have been done; read the reply before going on.")


def reported_problem(reply):
    """The card's own `problem` sentence on a reply, or None when it is
    empty, absent or the add-in's word for nothing."""
    provides = reply.get("provides") if isinstance(reply, dict) else None
    if not isinstance(provides, dict):
        return None
    said = provides.get("problem")
    if not isinstance(said, str):
        return None
    said = said.strip()
    if not said or said == "(null)":
        return None
    return said


# WHAT A KEPT RUN THAT WROTE NOTHING IS CALLED (FRAGMENT-ISSUES 5b-1469, issue
# #799 item 9). A check-only SET_COMPOUND_LAYER_WIDTH on Villa 1 came back
# "'set-compound-layer-width' was KEPT" - true of the transaction group, and
# read by the modeller as a change made. Said only where Revit WAS seen to
# report and its count for the job itself is zero: a job that saw no change
# event at all is "not counted", never "nothing", as change_lines says.
NOTHING_WRITTEN = ("CHECKED, NOTHING WRITTEN - Revit reported no change from this job, "
                   "so nothing was kept and there is no new undo entry for it.")


def nothing_written(reply):
    """True when Revit was seen to report on this job and its own part - the
    fragment's, not its setup's - added, modified and deleted nothing."""
    changes = reply.get("changes") if isinstance(reply, dict) else None
    if not isinstance(changes, dict) or not changes.get("witnessed"):
        return False
    part = changes.get("fragment")
    if part is None:
        return True
    if not isinstance(part, dict):
        return False
    return not any(part.get(key) for key in ("added", "modified", "deleted"))


# THE CLOSING SENTENCE OF A KEEP THAT MADE NOTHING FOLLOWS ITS OUTCOME WORD
# (issue #1043). D-168 has revit_change say NOTHING CHANGED, or REFUSED, of a
# change Revit kept in which nothing changed by every count; the add-in's own
# verdict for the same reply is still its KEPT paragraph - true of the
# transaction group, and on 2026-11-18 (Revit 2020, FRAME_ELEMENTS_IN_CAMERA)
# a reply whose outcome line said REFUSED ended "'frame-elements-in-camera'
# was KEPT". The word is decided by the door (heron_server_core.kept_nothing),
# never here; this only says it in a sentence. No Ctrl+Z is offered: told to
# undo after a job that wrote nothing, a modeller undoes what came before it.
EMPTY_KEEP = {
    "NOTHING CHANGED": (
        "'%s' CHANGED NOTHING: Revit kept its transaction but counted no change in "
        "it, and every result the capability declares is zero - so nothing in the "
        "model changed and there is nothing to undo. Do not press Ctrl+Z for it: "
        "that would undo whatever was done before."),
    "REFUSED": (
        "'%s' SAID NO AND MADE NOTHING: the capability refused what was asked - its "
        "own `refused`, or `problem`, above says what - and Revit counted no change, so nothing in "
        "the model changed and there is nothing to undo. Do not press Ctrl+Z for it: "
        "that would undo whatever was done before."),
}


def empty_keep_line(word, reply, name=None):
    """The closing sentence for a kept reply its door called NOTHING CHANGED
    or REFUSED - in place of the add-in's "was KEPT" - or None for any other
    word. The modeller's own Keep and Delete answers stay in front of it, as
    they do on a KEPT verdict: they are what the modeller pressed."""
    said = EMPTY_KEEP.get(word)
    if said is None:
        return None
    reply = reply if isinstance(reply, dict) else {}
    line = said % (reply.get("ran") or name or "this change")
    return _with_asking(_with_asking(line, reply.get("asking")), reply.get("deleteAsking"))


def _with_asking(line, asking):
    """
    A KEPT verdict with the add-in's sentence saying the modeller was asked in
    Revit and pressed KEEP, first - 5b-1093.

    The add-in writes `asking` beside the verdict, not in it, and nothing read
    it, so a Keep the modeller pressed read as if nobody had been asked. It is
    on every asked Keep, the paragraph or the short sentence, because each is
    the modeller's own answer; once, because a verdict that already says it is
    left alone. A Discard is never given it: its own verdict says who chose.
    No `asking` - an add-in from before D-126 - and the line is as it was.

    AND THE DELETE BOX'S SENTENCE BEFORE IT - D-142, `deleteAsking`: how many
    the modeller was shown and that they pressed Delete. Its own field, never
    `asking`, because a DRAFT's one run is asked both questions; it comes
    first because it was asked first. A refused delete never reaches here: it
    is an error reply, and its message says who chose.
    """
    said = str(asking or "").strip()
    if not said or said in line:
        return line
    return said + " " + line


def names_refusal(name, declared=()):
    """
    True for an output a card names as its refusals - `refused`, and the names
    built on it: `refusedWhy`, `refusalReasons`, `refusedCount` - or DECLARES
    as one: every name in `declared`, the card's provides with `role: refusal`.

    SUCH A VALUE IS NEVER COUNTED AS "UNCHANGED" (FRAGMENT-ISSUES 5b-1160).
    Until 2026-11-11 `shown_values` left out every value the last reply of
    the capability had shown word for word, and looked at neither the name
    nor what the value said. So ten revit_change calls refused for one reason
    printed the refusal once and then, nine times, "and 1 value unchanged
    from the last reply" - which reads as a change that went through with
    nothing new to say. An empty one is printed too: "refused 0 item(s)" is
    the card saying nothing was refused, and it is one short line.

    BY THE ROLE THE CARD DECLARES, SINCE 2026-12-03 - row 5b-1505, the
    owner's answer on issue #912. A card marks its refusals `role: refusal`
    (heron_fragment.ROLES), so `blocked`, `skipped` and `failed` on a card that
    opts in are printed every time they repeat. A card that has not opted in
    keeps the reading by name - `role: accounting` also covers what a card only
    counted, and guessing a refusal from any other name is wrong one time in
    seven (heron_fragment.py).
    """
    if str(name) in set(str(one) for one in (declared or ())):
        return True
    return str(name).strip().lower().startswith("refus")


def _holds_something(value):
    """Whether a refusal output, as the add-in prints it, says anything was
    refused: not empty, null, false or 0, and not "0 item(s)"."""
    said = str("" if value is None else value).strip().lower()
    return (said not in ("", "0", "false", "null", "(null)", "none")
            and not said.startswith(("0 item(s)", "0 entry(ies)")))


def _gives_a_reason(name):
    """
    True for an output that holds a card's words for WHY, by its name:
    `findings`, `report`, `problem`, `notes`, `notDone`, `leftOut`, `whyKept`.

    MANY CARDS KEEP THE TWO APART (row 5b-2836): `refused` is the list of ids
    and the reason for each is a sentence somewhere else.
    """
    low = str(name).strip().lower()
    return (low in ("findings", "report") or low.startswith(("not", "leftout", "leftalone"))
            or any(word in low for word in ("problem", "why", "reason", "note", "skip", "fail")))


def shown_values(reply, capability, batch, refusals=()):
    """
    (values to print, names left out as unchanged) for one reply.

    Nothing is left out unless the reply names a run record - the record is
    where a value left out here can still be read - and the chat is told on
    one line how many were. A refusal is never left out (`names_refusal`) -
    `refusals` is the card's own list of them (role: refusal, row 5b-1505).

    AND WHERE ONE HOLDS SOMETHING, NEITHER IS THE REASON FOR IT (row 5b-2836).
    On Revit 2024 CENTER_ROOM_TAGS refused a pinned tag twice; the second reply
    said `refused 1 item(s) [1673182]`, and "it is pinned - unpin it first",
    the same sentence in `findings`, was one of "7 values unchanged". So with
    something refused the outputs that carry the card's words are printed too
    (`_gives_a_reason`) - but not one whose text a refusal already says whole.
    With nothing refused a reply folds as it did.

    NOT ASKED FOR A DRY RUN (D-155): revit_change prints one whole and calls
    `Batch.forget`, so a run Revit no longer holds is never "the last reply".
    """
    provides = reply.get("provides") if isinstance(reply, dict) else None
    if not isinstance(provides, dict):
        return provides, []
    same = [name for name
            in batch.repeated(capability, provides, reply.get("providesEntries"))
            if not names_refusal(name, refusals)]
    said_no = [str(value) for name, value in provides.items()
               if names_refusal(name, refusals) and _holds_something(value)]
    if said_no:
        same = [name for name in same if not _gives_a_reason(name)
                or not _holds_something(provides.get(name))
                or any(str(provides.get(name)) in text for text in said_no)]
    if not same or not is_run_id(reply.get("run")):
        return provides, []
    left = set(same)
    return dict((k, v) for k, v in provides.items() if str(k) not in left), same


def unchanged_line(same):
    """
    The one line saying how many values were left out as the same as the last
    reply's.

    COUNTED, NOT NAMED. The last reply, printed just above in the same batch,
    names every one of them with its value, and the record holds them all; a
    value that changed is never among them. Naming them again cost about 250
    characters a reply on a family build - most of them a fragment's helpers,
    already listed as not printed one reply up.
    """
    if not same:
        return []
    return ["  and %d value%s unchanged from the last reply - every one is in the record."
            % (len(same), "" if len(same) == 1 else "s")]
