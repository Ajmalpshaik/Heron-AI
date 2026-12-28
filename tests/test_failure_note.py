#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   7
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A fragment that writes never leaves a Revit failure to Revit's own handling.

    python tests/test_failure_note.py

WHY THIS EXISTS
---------------
Until 2026-09-23 the fragment write path - RevitFragment.cs, the one every
write capability runs through - had NO failure handling. The move path,
RevitWrite.cs, always had: a preprocessor that dismisses and counts warnings
and rolls the job back on an error. Without one, every failure Revit posts at
commit goes to Revit's own handling, and Revit's handling of an ERROR is a
resolution - one of which can be to DELETE the elements the error names.
The earlier-brain plan recorded it as H4 and gave it to package C3.

TWO HALVES, BECAUSE ONE OF THEM CANNOT BE RUN HERE
---------------------------------------------------
  THE RULE      what is dismissed, what rolls back, and what the modeller is
                told - HeronFailureNote.cs, which names no Autodesk type and is
                linked by source into tests/Heron.FailureNote.TestHost - and
                Json.ReadLong, the bridge's reader that carries the count to
                the audit line, linked beside it. Built and RUN here, so its
                checks are real behaviour.
  THE WIRING    that every transaction the write path opens is put under the
                rule before anything runs in it, that the answers carry
                what Revit said, and that the dispatcher's audit line keeps
                the count. That half calls the Revit API and cannot run
                off a Revit, so it is read as TEXT - a weak test of behaviour
                and a strong one of the defect, which was a missing line.

Neither half proves Revit then does what it is told. That is the PC's, on a
detached copy, and NEEDS-CHECKING says what it owes.

MEASURED AGAINST THE CODE AS IT STOOD, which is what makes this a test: with
RevitFragment.cs from before the change and no HeronFailureNote.cs, the
wiring checks fail and the host does not build - and this suite says so and
exits 1 rather than raising.

FRAGMENT-ISSUES 5b ROW 159 ADDED THE AUDIT LINE, measured the same way on
2026-10-09: with RevitDispatcher.cs and Json.cs as they stood, the five
dispatcher checks in section 3 fail and the host does not build for want of
Json.ReadLong - exit 1. With only the dispatcher as it stood, those five
fail and the host passes. Each of three narrower breaks - the count added to
a list the audit line is not written from, a 0 written for a reply that
carried none, the verdict writing the count as text - fails one check. A reader that took any numeric text, quoted or
not, and rounded it fails six of the host's checks.

IT EXITS 3 WHEN .NET IS ABSENT AND THE WIRING PASSED, and that is NOT a pass:
the rule was not run.
"""

import glob
import io
import os
import re
import shutil
import subprocess
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.append(os.path.join(ROOT, "brain"))

import heron_relpath as RELPATH                                 # noqa: E402

ADDIN = os.path.join(ROOT, "revit", "Heron.Revit.Addin")
EXECUTOR = os.path.join(ADDIN, "RevitFragment.cs")
MOVE = os.path.join(ADDIN, "RevitWrite.cs")
DISPATCHER = os.path.join(ADDIN, "RevitDispatcher.cs")
NOTE = os.path.join(ADDIN, "HeronFailureNote.cs")
WITNESS = os.path.join(ADDIN, "HeronRollbackWitness.cs")
HOST = os.path.join(ROOT, "tests", "Heron.FailureNote.TestHost")
COULD_NOT_RUN = 3

FAILURES = []

# A build's output folders. Skipped by WHOLE FOLDER NAME below the folder
# walked, never by a word anywhere in the path above it (5b row 462).
BUILD_OUTPUT = ("bin", "obj")


def check(condition, what):
    print("  %-5s %s" % ("ok" if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def read(path):
    try:
        return io.open(path, encoding="utf-8").read()
    except (IOError, OSError):
        return None


def build_output(folder, base):
    """Is `folder` a build's output - inside a bin or obj folder below `base`?

    Asked of the path RELATIVE to `base`, one whole folder name at a time, so
    nothing above `base` - the checkout's own folder - can answer it.
    """
    below = RELPATH.relpath(folder, base)
    return any(part in BUILD_OUTPUT for part in below.split(os.sep))


def sources(base):
    """Every .cs file under `base`, build output left out."""
    for folder, _, names in os.walk(base):
        if build_output(folder, base):
            continue
        for name in sorted(names):
            if name.endswith(".cs"):
                yield os.path.join(folder, name)


def plant(path, text):
    """Write one scratch file, making its folders."""
    folder = os.path.dirname(path)
    if not os.path.isdir(folder):
        os.makedirs(folder)
    with io.open(path, "w", encoding="utf-8") as handle:
        handle.write(text)


def code_only(text):
    """C# with its comments removed and its string contents blanked.

    A check that a call is present must not be satisfied by a comment that
    NAMES it - this file's own comments name every call it looks for - and a
    string that happens to contain `//` must not end the line early.
    Character by character, because a regex cannot tell a `//` inside a
    string from one that starts a comment.
    """
    out = []
    i, n = 0, len(text)
    while i < n:
        c = text[i]
        two = text[i:i + 2]
        if two == "//":
            while i < n and text[i] != "\n":
                i += 1
            continue
        if two == "/*":
            end = text.find("*/", i + 2)
            i = n if end < 0 else end + 2
            out.append(" ")
            continue
        if c == "@" and i + 1 < n and text[i + 1] == '"':
            out.append('@"')
            i += 2
            while i < n:
                if text[i] == '"' and i + 1 < n and text[i + 1] == '"':
                    i += 2
                    continue
                if text[i] == '"':
                    break
                i += 1
            out.append('"')
            i += 1
            continue
        if c == '"':
            out.append('"')
            i += 1
            while i < n and text[i] != '"':
                i += 2 if text[i] == "\\" else 1
            out.append('"')
            i += 1
            continue
        if c == "'":
            end = i + 1
            while end < n and text[end] != "'":
                end += 2 if text[end] == "\\" else 1
            out.append("' '")
            i = end + 1
            continue
        out.append(c)
        i += 1
    return "".join(out)


def body_of(code, header):
    """The braces-balanced body that follows `header`, or '' when absent."""
    at = code.find(header)
    if at < 0:
        return ""
    start = code.find("{", at)
    if start < 0:
        return ""
    depth = 0
    for i in range(start, len(code)):
        if code[i] == "{":
            depth += 1
        elif code[i] == "}":
            depth -= 1
            if depth == 0:
                return code[start:i + 1]
    return ""


def wiring():
    """The half that reads RevitFragment.cs, and every other writer in revit/."""
    raw = read(EXECUTOR)
    check(raw is not None, "RevitFragment.cs is there to read")
    code = code_only(raw or "")

    print("\n1. every transaction the write path opens is put under the rule")
    opened = [m.start() for m in re.finditer(r"new\s+Transaction\s*\(", code)]
    check(len(opened) >= 2,
          "the write path opens %d transaction(s) - the fragment's and one per "
          "setup step" % len(opened))
    # BEFORE ANYTHING RUNS IN IT OR IT COMMITS. This read "before its script
    # runs" until 2026-10-17, when D-126 added a transaction that runs no
    # script - the one that isolates a change on screen while Revit asks Keep
    # or Discard. Its work is a delegate called `work`, and the rule it must
    # keep is the same one: the options are set before the first thing that
    # can post a failure, whichever of the three comes first.
    starts = (r"RunScript\(", r"\bwork\s*\(", r"\.Commit\(")
    for at in opened:
        after = code[at:]
        found = [m.start() for m in (re.search(s, after) for s in starts) if m]
        first = min(found) if found else -1
        disciplined = after.find("Discipline(")
        where = code.count("\n", 0, at) + 1
        check(first > 0 and 0 < disciplined < first,
              "the transaction opened near code line %d is put under Discipline "
              "BEFORE anything runs in it or it commits" % where)
    own = body_of(code, "bool InItsOwnTransaction(")
    check(bool(own) and re.search(r"new\s+Transaction\s*\(", own) is not None,
          "the Keep or Discard question's on-screen transaction (D-126) is one of them")
    calls = len(re.findall(r"(?<![\w.])Discipline\s*\(\s*\w", code)) - \
        len(re.findall(r"void\s+Discipline\s*\(", code))
    check(calls == len(opened),
          "one Discipline call per transaction: %d call(s), %d transaction(s)"
          % (calls, len(opened)))

    rule = body_of(code, "void Discipline(")
    check("SetFailuresPreprocessor(new FailureDiscipline(" in rule.replace(" ", "")
          or "SetFailuresPreprocessor(newFailureDiscipline(" in rule.replace(" ", ""),
          "Discipline sets Heron's preprocessor")
    check("SetClearAfterRollback(true)" in rule.replace(" ", ""),
          "and clears posted failures on a rollback, so no dialog follows one")
    check("SetFailureHandlingOptions(" in rule,
          "and hands the options back to the transaction - GetFailureHandlingOptions "
          "returns a COPY, so setting them and not handing them back does nothing")

    print("\n2. the preprocessor judges first, and never leaves anything to Revit")
    pre = body_of(code, "class FailureDiscipline")
    check(bool(pre), "the preprocessor is there")
    judge = pre.find("RollsBack(")
    dismiss = pre.find("DeleteWarning(")
    check(0 < judge < dismiss,
          "HeronFailureNote judges the whole batch BEFORE any warning is deleted")
    check("(int)FailureSeverity.Warning" in pre.replace(" ", ""),
          "and is handed Revit's own value for a warning, not a typed number")
    check("ProceedWithCommit" not in code,
          "nothing asks Revit to resolve and commit - that is Revit's own "
          "resolution, which this exists to keep out")
    returns = re.findall(r"return\s+FailureProcessingResult\.(\w+)", pre)
    check(returns.count("Continue") == 1 and set(returns) <= {"Continue",
                                                              "ProceedWithRollBack"},
          "it returns Continue once and otherwise rolls back: %s" % returns)
    check(pre.rfind("DeleteWarning(") < pre.find("FailureProcessingResult.Continue"),
          "and Continue comes only after every warning was deleted")

    print("\n2b. an edit mode's rollback shows no box either (row 5b-3111)")
    silent = body_of(code, "FailureProcessingResult RolledBackSilently(") or ""
    squeezed = silent.replace(" ", "")
    given = [squeezed.find(one) for one in ("accessor.GetFailureHandlingOptions()", "if(!options.GetClearAfterRollback())",
                                            "options.SetClearAfterRollback(true)",
                                            "accessor.SetFailureHandlingOptions(options)",
                                            "returnFailureProcessingResult.ProceedWithRollBack")]
    check(-1 not in given and given == sorted(given),
          "the options of the transaction being finished are told to clear what was posted, handed back, and then "
          "it rolls back - EditScope.Commit takes no options, so nothing else can")
    judged = body_of(code, "FailureProcessingResult PreprocessFailures(FailuresAccessor accessor)") or ""
    check("ProceedWithRollBack" not in judged and judged.count("return RolledBackSilently(accessor);") == 3,
          "every rollback the discipline answers goes that way")
    noted = [judged.find(one) for one in ("_said.RollsBack(", "_said.CouldNotDismiss(", "_said.Unreadable(")]
    told = [m.start() for m in re.finditer(r"return RolledBackSilently\(", judged)]
    check(-1 not in noted and len(told) == 3 and all(n < t for n, t in zip(noted, told)),
          "and only after Revit's words are in the note, so the answer says what it said before")
    check(re.search(r"catch\s*\(Exception", silent) is not None and "throw" not in silent,
          "an option Revit will not take costs the silence and never the rollback")

    print("\n3. what Revit said reaches the answer")
    refused = body_of(code, "string RefusedBy(")
    check("RefusedSentence()" in refused,
          "a refusal quotes what stopped it, in Revit's words")
    # THE SENTENCE MOVED 2026-10-17, into HeronRollbackWitness.Outcome, so it
    # can say what the rollback check found as well as Revit's status. The
    # claim is unchanged - "exactly as it was" needs a confirmed rollback - and
    # is read where it lives now, in the raw text because it IS a string.
    # tests/test_rollback_witness.py RUNS it.
    witness = read(WITNESS) or ""
    sentence = body_of(witness, "string ModelSentence(")
    held = body_of(sentence, "if (Held)")
    check(".Account()" in refused
          and "exactly as it was" in held
          and "exactly as it was" not in sentence.replace(held, "", 1),
          "and says the model is as it was ONLY when Revit confirmed the rollback")
    # READ IN THE RAW TEXT, because code_only blanks string contents and the
    # error code IS a string. What follows it must be the RefusedBy call, on
    # the same statement.
    for error in ("operation_failed", "setup_failed"):
        hits = [m.end() for m in re.finditer(r'Json\.Error\(\s*"%s",' % error, raw or "")]
        quoted = [at for at in hits
                  if re.match(r"\s*RefusedBy\(", (raw or "")[at:at + 80])]
        check(bool(quoted),
              "`%s` after a commit Revit would not keep carries RefusedBy" % error)
    verdict = body_of(code, "string WithVerdict(")
    check("DismissedSentence()" in verdict,
          "the verdict - the sentence the chat prints whole - says what was dismissed")
    check('"warnings"' in raw and '"warningsDismissed"' in raw,
          "and the reply carries the count and every dismissed kind")
    # Json.ReadLong reads a NUMBER and answers null for "3" - so the count
    # reaches the audit line only while the verdict writes it with Json.Num.
    # Read in RAW: the code-only text has every string emptied.
    check(re.search(r'Json\.Num\(\s*"warnings"\s*,', raw or "") is not None
          and re.search(r'Json\.Str\(\s*"warnings"\s*,', raw or "") is None,
          "and writes the count as a number, the only kind the audit line's reader takes")

    # AND THE AUDIT LINE CARRIES THE COUNT TOO - FRAGMENT-ISSUES 5b row 159.
    # The dispatcher writes one line per request from the reply, and read its
    # fields with ReadString, which answers null for a number: the chat heard
    # what Revit raised and the trail did not. Read as TEXT, with whole-line
    # comments dropped - the dispatcher's own comments name the field - and
    # string contents kept, because the field name IS a string. What
    # Json.ReadLong does with the reply is the host's to prove, in section 5.
    told = "\n".join(line for line in (read(DISPATCHER) or "").splitlines()
                     if not line.lstrip().startswith("//"))
    reads = r'Json\.ReadLong\(\s*response\s*,\s*"warnings"\s*\)'
    check(re.search(reads, told) is not None,
          "the dispatcher reads the reply's `warnings` as a number")
    check(re.search(r'KeyValuePair<string,\s*long>\(\s*"warnings"\s*,', told) is not None,
          "and records it among the audit line's numbers")
    # THE LIST IT GOES INTO IS THE ONE THE LINE IS WRITTEN FROM - a list built
    # with the count and a Record call still handed a fresh one would drop it.
    listed = re.search(r'var\s+(\w+)\s*=\s*new\s+List<KeyValuePair<string,\s*long>>', told)
    check(listed is not None
          and re.search(r'\b%s\.Add\(\s*new\s+KeyValuePair<string,\s*long>\(\s*"warnings"'
                        % listed.group(1), told) is not None
          and re.search(r'HeronAudit\.Record\([^;]*,\s*%s\s*\)\s*;' % listed.group(1), told) is not None,
          "and that list is the one the audit line is written from")
    # ABSENT IS LEFT ABSENT: a read or a refusal carries no count, and a 0
    # written for it would be a claim nothing made.
    check(re.search(r'if\s*\(\s*(\w+)\.HasValue\s*\)\s*\w+\.Add\(\s*new\s+KeyValuePair<string,\s*long>\('
                    r'\s*"warnings"\s*,\s*\1\.Value\s*\)', told) is not None
          and re.search(r'"warnings"\s*,\s*\w+\s*\?\?', told) is None,
          "and only when the reply carried one - never a 0 for a reply that said nothing")
    named = re.search(r'"fragment"\s*,\s*(\w+)\s*\?', told)
    check(named is not None
          and re.search(r"\b%s\s*\?\s*%s" % (re.escape(named.group(1)), reads), told) is not None,
          "for the fragment operations only, decided by the same test that names "
          "the fragment - the move path keeps its own record")

    print("\n3b. the move quotes Revit when it refuses, under the job's own id")
    # FRAGMENT-ISSUES 5b ROWS 1062 AND 1061, 2026-11-20. Read as text, like
    # the rest of the wiring: the move's preprocessor and its refusal call the
    # Revit API. Seen to FAIL on RevitWrite.cs as it stood - its preprocessor
    # kept no words, its refusal was one fixed sentence, and it minted an id.
    move = code_only(read(MOVE) or "")
    check(bool(move), "RevitWrite.cs is there to read")
    collect = body_of(move, "class CollectWarnings")
    check(re.search(r"\bHeronFailureNote\s+Said\b", collect) is not None,
          "the move's preprocessor keeps a HeronFailureNote of what Revit said")
    check(re.search(r"Said\.RollsBack\(", collect) is not None,
          "and records every refusing failure in it before it rolls back")
    check(re.search(r"GetDescriptionText\(\)", collect) is not None
          and re.search(r"GetFailingElementIds\(\)", collect) is not None,
          "with Revit's own words and the number of elements each names")
    execute = body_of(move, "static string ExecuteMove(")
    check(re.search(r"handler\.Said\.RefusedSentence\(\)", execute) is not None,
          "a commit Revit refused answers with Revit's words")
    check("The move was rolled back completely, so nothing was moved" in (read(MOVE) or ""),
          "and says the move was rolled back, not only that nothing moved")
    check(re.search(r"workflow\s*=\s*RevitDispatcher\.RunningWorkflow\b", execute)
          is not None,
          "the move records under the job's own workflow id (5b row 1061)")
    check(execute.count("HeronIdentity.NewWorkflowId()") <= 1
          and re.search(r"RunningWorkflow\s*\?\?\s*HeronIdentity\.NewWorkflowId\(\)",
                        execute) is not None,
          "and mints one only where no job runs on the thread")
    # 5b ROW 1060: the move's pin told two template-born models apart by the
    # template's Project Information id alone. Seen to FAIL on the key as it stood.
    key = body_of(move, "static string DocumentKey(Document doc)")
    check(re.search(r"RevitOperations\.CreationGuid\(doc\)", key) is not None
          and re.search(r"info\.UniqueId\s*\+\s*\"[^\"]*\"\s*\+\s*creation", key) is not None,
          "the move's model key carries the model's own CreationGUID beside the "
          "template's id (5b row 1060)")
    # 5b ROW 1060, the owner's answer on #1103 (2026-12-03): two copies of one
    # file share that key and every element id, so the move compares the FILE
    # beside the key, with words of its own - never "closed". Seen to FAIL on
    # RevitWrite.cs as it stood: no path was kept on the preview or compared.
    check(re.search(r"DocumentPath\s*=\s*PathOf\(doc\)", move) is not None,
          "the move's preview keeps the file it was made in (5b row 1060)")
    check(re.search(r"!\s*SamePath\(\s*PathOf\(doc\)\s*,\s*preview\.DocumentPath\s*\)",
                    execute) is not None,
          "and the approval compares that file beside the model's key")
    check(re.search(r"IsStillOpen\(\s*app\s*,\s*preview\.DocumentKey\s*,\s*preview\.DocumentPath\s*\)",
                    execute) is not None,
          "'still open, click back' looks for that file, not another copy of it")
    raw_execute = body_of(read(MOVE) or "", "static string ExecuteMove(")
    other_at = raw_execute.find('"document_other_file"')
    closed_at = raw_execute.find('"document_closed"')
    check(other_at >= 0 and closed_at > other_at,
          "the same model in another file is refused as document_other_file, "
          "before the closed refusal is reached")
    raw_move = read(MOVE) or ""
    check("saved under a new" in raw_move and "Nothing was changed - ask again." in raw_move,
          "and says it is another copy or a Save As, that nothing changed, and to ask again")

    print("\n3c. a refusal says in fields what an answer would (5b rows 1559 and 1159)")
    # Read as text: the tally is kept on Revit's thread. The rule it writes,
    # Json.WithRollback, is run in section 5. Seen to FAIL on the files as
    # they stood - nothing tallied, nothing added, no id on either wait.
    dispatcher = code_only(read(DISPATCHER) or "")
    witness_call = body_of(code, "static HeronRollbackWitness.Outcome RollBackAndCheck(")
    check(re.search(r"RevitDispatcher\.NoteRollback\(\s*after\.Held\s*,\s*after\.Reported\s*\)",
                    witness_call) is not None,
          "every rollback is tallied on the running job, held and reported")
    ran_at = dispatcher.find("response = RevitOperations.Run(app, job.Request);")
    tail = dispatcher[ran_at:ran_at + 900] if ran_at >= 0 else ""
    check(re.search(r"response\s*=\s*Json\.WithRollback\(\s*response\s*,\s*job\.Rollbacks\s*,"
                    r"\s*job\.RollbacksHeld\s*,\s*job\.RollbacksReported\s*\)", tail) is not None,
          "and the job's refusal carries the tally, straight after the run")
    for code_word in ("awaiting_modeller", "still_running"):
        at = (read(DISPATCHER) or "").find('return Json.Error("%s",' % code_word)
        reply = (read(DISPATCHER) or "")[at:at + 700] if at >= 0 else ""
        check(re.search(r'Json\.Str\("workflow",\s*job\.WorkflowId\)', reply) is not None,
              "%s carries the run's workflow id" % code_word)
    check(re.search(r"if \(threw != null && !writing\) return WithCount\(threw, counted\);", code)
          is not None,
          "a read that threw says its model was counted unchanged")

    print("\n3d. editScopeFailures is described as what it is (5b row 1557)")
    # D-115 and D-125 gave the switch to any fragment Revit refuses inside a
    # transaction, and CREATE_ASSEMBLY declares it in no edit mode. Seen to
    # FAIL on the three sentences as they stood.
    gate = read(os.path.join(ROOT, "tools", "check-revit-gate.py")) or ""
    for where, text in (("RevitFragment.cs", raw or ""), ("check-revit-gate.py", gate)):
        check("works in one of Revit's edit modes" not in text
              and "because it works in one of Revit's" not in text,
              "%s no longer says such a card works in one of Revit's edit modes" % where)
    check("Heron's failure discipline, for the transactions " in (raw or ""),
          "the binding note names the transactions the fragment opens itself")

    print("\n3e. each failure carries the elements it named to the reply (5b row 1889)")
    # Read as text: Read(message) calls the Revit API. What HeronFailureNote
    # then does with the ids is the host's to prove, in section 5 (its 12).
    # Seen to FAIL on RevitFragment.cs as it stood - the count was read, the
    # ids were not, and the reply wrote each entry itself.
    reader = body_of(pre, "static HeronFailureNote.Posted Read(")
    check(re.search(r"GetFailingElementIds\(\)", reader) is not None
          and re.search(r"\bforeach\s*\(\s*var\s+(\w+)\s+in\s+ids\s*\)[^}]*\b\1\.ToString\(\)",
                        reader) is not None,
          "the preprocessor reads each failing id as Revit prints it, ElementId.ToString()")
    check(re.search(r"new\s+HeronFailureNote\.Posted\(\s*severity\s*,\s*text\s*,\s*elements\s*,\s*\w+\s*\)",
                    reader) is not None,
          "and hands them to the note with the count, not the count alone")
    check(re.search(r"CouldNotDismiss\([^;]*batch\[i\]\.Ids", pre) is not None,
          "a warning Revit will not let go of takes its ids to the refusal")

    # ISSUE #2174: AND WHAT THEY ARE, for a failure that stops the job.
    print("\n3f. a refusal says what it names, and that Revit refused it (issues #2174, #2188)")
    check(re.search(r"severity == \(int\)FailureSeverity\.Warning\)\s*return new HeronFailureNote\.Posted\("
                    r"severity, text, elements, named\);", reader) is not None
          and "GetAdditionalElementIds()" in reader,
          "one that stops the job is read for the elements Revit names beside the failing ones too - "
          "and a warning, of which there can be thousands, is not")
    shown = body_of(pre, "static void WhatTheyAre(")
    check("ListedAs(doc, id)" in shown and "NameOf(doc, id)" in shown
          and "Take(HeronFailureNote.IdsQuoted)" in shown,
          "by category and name, for no more than the sentence prints")
    whole = read(EXECUTOR) or ""
    trial = read(os.path.join(ADDIN, "RevitFragmentTrial.cs")) or ""
    refusals = re.findall(r"RefusedBy\((?:(?!;).)*?RollBackAndCheck\(group, target, watch\)(?:, table\(\), owned)?\),\s*WhoRefused\(said\)\);",
                          whole, re.S)
    check(len(refusals) == 2 and 'Json.Bool("refusedByRevit", true)' in whole
          and "return said.ListUnread ? RefuserUnknown : RefusedByRevit;" in whole
          and re.search(r"NotRegenerated\((?:(?!;).)*RefusedByRevit\);", trial, re.S) is not None
          and re.search(r"NotRegenerated\((?:(?!;).)*RefusedByRevit\);", whole, re.S) is not None,
          "every change Revit would not take says refusedByRevit beside its code - and one whose list "
          "of what went wrong could not be read says that nobody knows")
    check("HandedTo(globals.__heron.Values, null, MostGiven + 1)" in whole
          and "given.Take(MostGiven).ToList() : given, cut," in whole,
          "a run given more elements than are looked for is known to have been given more")
    # ISSUES #2174, #2175: a file of ids is text, so its walls counted as nothing given.
    check(len(re.findall(r"\.Concat\(IdsInModel\(table\(\)\.Ids, modelBefore\)\)", whole)) == 2
          and "OwnersOf(target, said.Unowned(given), given, modelBefore)" in whole
          and "table(), owned)" in whole and "given.Count > MostGiven || (table != null && table.More)" in whole,
          "the elements a table names are given too - named before the change, and looked for in a refusal")
    named = body_of(trial, "static HeronTableRows NamedInTable(") or ""
    check("if (both == 3 && supplied != null)" in named and 'source != "request"' in named
          and "new System.IO.StreamReader(file)" in named,
          "only for a card that declares both rows and csvPath, and opened as the tool opens it")
    owners = body_of(trial, "static Owners OwnersOf(") or ""
    check("if (clock.ElapsedMilliseconds > OwnersBudget) return new Owners();" in owners and "CarriesTheModel(one)" in owners
          and "GetUGridLineIds()" in owners and "GetDependentElements(null)" in owners,
          "and what Revit names is traced to the given wall it belongs to, on a clock - "
          "and to none when the clock runs out, because another may own it too")
    cards = []
    for card in glob.glob(os.path.join(ROOT, "brain", "fragments", "*", "fragment.yaml")):
        body = (read(card) or "").split("\n  provides:")[0].split("\nprovides:")[0]
        if re.search(r"name: rows\b", body) and re.search(r"name: csvPath\b", body):
            cards.append(os.path.basename(os.path.dirname(card)))
    check(cards == ["set-parameter-values-by-id"],
          "that is one card today, whose first column is the id - a second must be read before it is let in: "
          + ", ".join(cards))
    told = read(DISPATCHER) or ""
    check("refusedByRevit" not in told[told.find('_log("Operation failed: "'):][:400]
          and re.search(r'Json\.HasKey\(response, "refusedByRevit"\) \? "revit"\s*: '
                        r'Json\.ReadString\(response, "error"\) == "operation_failed"\s*'
                        r'&& !Json\.HasKey\(response, "refuserUnknown"\) \? "nobody" : null', told) is not None,
          "a fault in Heron never does, and the audit line carries the difference - 'nobody' for it, "
          "so it is told from a line written before there was a field")
    # ISSUE #2266: THE TOOL'S OWN REFUSAL, beside a crash's code.
    ran = body_of(whole, "private static string RunScript(") or ""
    check(re.search(r"var refused = HeronToolRefusal\.Words\(failure\);\s*if \(refused != null\)\s*"
                    r'return Json\.Error\("fragment_threw", [^;]* refused: " \+ refused, RefusedByTool\);', ran)
          is not None and ran.rfind('threw while running: ') > ran.find("RefusedByTool)")
          and whole.count("RefusedByTool)") == 1,
          "a tool's own refusal is told in its own words, and everything else still threw while running")
    check('Json.HasKey(response, "refusedByTool") ? "tool"' in told
          and 'if (Json.HasKey(response, "refusedByTool")) return "The tool refused - see the chat";' in told,
          "and the audit line and Revit's own banner tell it from a crash as well")
    check(re.search(r"listed\.Add\(\s*HeronFailureNote\.Listed\(\s*one\s*\)\s*\)", verdict) is not None
          and "Json.Num(\"elements\"" not in (body_of(raw or "", "string WithVerdict(") or ""),
          "the reply's warningsDismissed entries are written by HeronFailureNote.Listed, "
          "the one writer the host runs")

    print("\n4. no writer in revit/ opens a transaction without a preprocessor")
    openers = 0
    for path in sources(os.path.join(ROOT, "revit")):
        text = code_only(read(path) or "")
        if re.search(r"new\s+Transaction\s*\(", text):
            openers += 1
            check("SetFailuresPreprocessor(" in text,
                  "%s opens a transaction and sets a failures preprocessor"
                  % os.path.basename(path))
    # A WALK THAT READ NOTHING CHECKS NOTHING, AND PASSES. Until 2026-10-14
    # this section skipped any folder whose WHOLE path held "<sep>obj" or
    # "<sep>bin", so from a worktree the Claude app had named objective-...
    # it read no file in revit/, made no check, and the suite exited 0
    # (5b row 462). So the count is a check of its own.
    check(openers > 0,
          "the walk reached the writers at all - %d file(s) open a transaction"
          % openers)
    # And from a checkout whose own path says obj and bin, the walk still
    # reads the source file - and still leaves out a bin and an obj inside it.
    scratch = tempfile.mkdtemp(prefix="heron-5b462-")
    try:
        base = os.path.join(scratch, "obj", "objective-chebyshev", "bin", "revit")
        kept = os.path.join(base, "Heron.Revit.Addin", "Writer.cs")
        plant(kept, u"// read\n")
        plant(os.path.join(base, "Heron.Revit.Addin", "obj", "Debug", "Made.cs"),
              u"// skipped\n")
        plant(os.path.join(base, "Heron.Revit.Addin", "bin", "x64", "Copy.cs"),
              u"// skipped\n")
        walked = [RELPATH.relpath(path, base) for path in sources(base)]
    finally:
        shutil.rmtree(scratch, ignore_errors=True)
    check(walked == [RELPATH.relpath(kept, base)],
          "a checkout whose own path holds obj and bin is still walked, "
          "and only its source - walked %s" % (walked or "nothing"))

    note = read(NOTE)
    check(note is not None, "HeronFailureNote.cs is there")
    check(note is not None and "Autodesk" not in code_only(note),
          "and names no Autodesk type, so a host can link it without Revit")


def _asked(what):
    try:
        out = subprocess.check_output(["dotnet", what], stderr=subprocess.STDOUT)
    except Exception:                                      # noqa: BLE001
        return None
    return out.decode("utf-8", "replace")


def _majors(said, prefix=None):
    out = []
    for line in (said or "").splitlines():
        parts = line.split()
        if prefix:
            if not line.startswith(prefix):
                continue
            parts = parts[1:]
        if not parts:
            continue
        try:
            out.append(int(parts[0].split(".")[0]))
        except ValueError:
            continue
    return sorted(set(out))


def _tfm():
    """The newest framework an installed SDK can build AND a runtime can run -
    tests/test_binding_note.py's rule, for the reasons it gives."""
    runtimes = _majors(_asked("--list-runtimes"), "Microsoft.NETCore.App")
    sdks = _majors(_asked("--list-sdks"))
    if not runtimes or not sdks:
        return None
    usable = [m for m in runtimes if m <= max(sdks)]
    return "net%d.0" % max(usable) if usable else None


def rule():
    """The half that runs: build the host and let it check the rule."""
    print("\n5. the rule itself, built and run without Revit")
    tfm = _tfm()
    if tfm is None:
        print("  NOT RUN - no framework here that an installed SDK can build AND")
        print("  a runtime can run. Linux: apt-get install -y dotnet-sdk-10.0")
        return COULD_NOT_RUN

    out_dir = "bin/x64/Debug-%s/" % tfm
    built = subprocess.run(
        ["dotnet", "build", HOST, "-p:RevitVersion=2024", "-p:HeronTfm=%s" % tfm,
         "-p:OutputPath=%s" % out_dir, "--nologo", "-v", "q"],
        stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    if built.returncode != 0:
        check(False, "the host builds for %s" % tfm)
        for line in (built.stdout or b"").decode("utf-8", "replace").splitlines()[-20:]:
            print("    %s" % line)
        return 1

    dll = os.path.join(HOST, out_dir, "Heron.FailureNote.TestHost.dll")
    ran = subprocess.run(["dotnet", dll], stdout=subprocess.PIPE,
                         stderr=subprocess.STDOUT)
    said = (ran.stdout or b"").decode("utf-8", "replace")
    for line in said.splitlines():
        print("  " + line)
    check(ran.returncode == 0, "the host's own checks pass (exit %d)" % ran.returncode)
    return 0


def main():
    wiring()
    host = rule()

    print()
    if FAILURES:
        print("FAILED  %d check(s)" % len(FAILURES))
        for line in FAILURES:
            print("  - %s" % line)
        return 1
    if host == COULD_NOT_RUN:
        print("COULD NOT RUN - the wiring passed and the rule was not run. Exit 3,")
        print("which is NOT a pass.")
        return COULD_NOT_RUN
    print("PASS    every fragment-write transaction answers Revit's failures itself")
    return 0


if __name__ == "__main__":
    sys.exit(main())
