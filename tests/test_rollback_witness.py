#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   7
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
A rollback never takes earlier kept work with it, silently.

    python tests/test_rollback_witness.py

WHY THIS EXISTS
---------------
A fragment's preview is the run itself, rolled back (D-55), so Heron rolls
back far more than it keeps. Section 1c of FRAGMENT-ISSUES holds three
rollbacks that did not hold while the reply said they had, and nothing at all
checked whether a rollback had also taken the elements the LAST KEPT job made.
Since 2026-10-17 every write job is watched: the last kept job's elements are
counted before it starts and looked for after its rollback, and what the job
itself added is counted back as a second witness beside Revit's status.

TWO HALVES, BECAUSE ONE OF THEM CANNOT BE RUN HERE
---------------------------------------------------
  THE RULE      what is watched, when a loss is blamed on a rollback and when
                it is not, and the words - HeronRollbackWitness.cs, which names
                no Autodesk type and is linked by source into
                tests/Heron.RollbackWitness.TestHost. Built and RUN here.
  THE WIRING    that EVERY rollback of a transaction group - RevitFragment's
                write path, RevitWrite's move and RevitCapture's picture - goes
                through the one helper that checks; that no other file in
                revit/ opens a group unless it is watched; that every write job is watched from before its group
                starts; that the listener is subscribed for the add-in's whole
                life; and that the reply speaks from what was checked. That
                half calls the Revit API, so it is read as TEXT - a weak test
                of behaviour and a strong one of the defect this guards, which
                is a new early return that rolls back without looking.

Neither half proves Revit reports what the listener relies on. That is the
PC's, and NEEDS-CHECKING says what it owes.

MEASURED AGAINST THE CODE AS IT STOOD, which is what makes this a test: with
RevitFragment.cs, RevitWrite.cs and HeronApplication.cs from before the change
and no HeronRollbackWitness.cs, the wiring checks fail and the host does not
build - and this suite says so and exits 1 rather than raising.

IT EXITS 3 WHEN .NET IS ABSENT AND THE WIRING PASSED, and that is NOT a pass:
the rule was not run.
"""

import io
import os
import re
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.append(os.path.join(ROOT, "brain"))

ADDIN = os.path.join(ROOT, "revit", "Heron.Revit.Addin")
EXECUTOR = os.path.join(ADDIN, "RevitFragment.cs")
MOVER = os.path.join(ADDIN, "RevitWrite.cs")
CAPTURE = os.path.join(ADDIN, "RevitCapture.cs")
STARTUP = os.path.join(ADDIN, "HeronApplication.cs")
WITNESS = os.path.join(ADDIN, "HeronRollbackWitness.cs")
HOST = os.path.join(ROOT, "tests", "Heron.RollbackWitness.TestHost")
HOST_PROJECT = "tests/Heron.RollbackWitness.TestHost/Heron.RollbackWitness.TestHost.csproj"
COULD_NOT_RUN = 3

# Every file in revit/ that opens a transaction group is either WATCHED - its
# rollbacks go through RollBackAndCheck, checked in sections 1 and 2 - or named
# here, with why it is not yet. A new file that opens a group fails this suite
# until it is one or the other.
WATCHED = ("RevitFragment.cs", "RevitWrite.cs", "RevitCapture.cs")
NOT_YET_WATCHED = {}

# A build's output folders, skipped by whole folder name below revit/.
BUILD_OUTPUT = ("bin", "obj")

FAILURES = []


def check(condition, what):
    print("  %-5s %s" % ("ok" if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def read(path):
    try:
        return io.open(path, encoding="utf-8").read()
    except (IOError, OSError):
        return None


def code_only(text):
    """C# with comments removed and string and char contents emptied.

    A check that a call is present must not be satisfied by a comment that
    names it - the comments in these files name every call this looks for -
    and a `//` or a brace inside a string must not be read as code. Walked a
    character at a time, because a regex cannot tell the two apart. Lengths
    are NOT kept; nothing here maps a position back to the raw text.
    """
    out = []
    i, n = 0, len(text)
    while i < n:
        two = text[i:i + 2]
        c = text[i]
        if two == "//":
            while i < n and text[i] != "\n":
                i += 1
        elif two == "/*":
            end = text.find("*/", i + 2)
            i = n if end < 0 else end + 2
            out.append(" ")
        elif c == "@" and text[i + 1:i + 2] == '"':
            i += 2
            while i < n:
                if text[i:i + 2] == '""':
                    i += 2
                elif text[i] == '"':
                    i += 1
                    break
                else:
                    i += 1
            out.append('""')
        elif c == '"' or c == "'":
            i += 1
            while i < n and text[i] != c:
                i += 2 if text[i] == "\\" else 1
            i += 1
            out.append(c + c)
        else:
            out.append(c)
            i += 1
    return "".join(out)


def block_after(code, at):
    """The braces-balanced block starting at the first `{` after `at`."""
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


def until_block_ends(code, at):
    """From `at` to the `}` that closes the block `at` sits in."""
    depth = 0
    for i in range(at, len(code)):
        if code[i] == "{":
            depth += 1
        elif code[i] == "}":
            if depth == 0:
                return code[at:i]
            depth -= 1
    return code[at:]


def body_of(code, header):
    at = code.find(header)
    return "" if at < 0 else block_after(code, at)


def without(code, *bodies):
    """`code` with each named body cut out - the helpers' own insides."""
    for body in bodies:
        if body:
            code = code.replace(body, "{}", 1)
    return code


def statement_at(code, at):
    """From `at` to the `;` that ends the statement, parentheses counted."""
    depth = 0
    for i in range(at, len(code)):
        if code[i] in "([{":
            depth += 1
        elif code[i] in ")]}":
            depth -= 1
        elif code[i] == ";" and depth <= 0:
            return code[at:i + 1]
    return code[at:]


def previous_statements(code, at, count=2):
    """Up to `count` statements ending just before `at`, inside its block.

    Two, because a rollback's answer is often held in a variable and read
    into a second one - `var after = ...; var undone = after.Held;` - before
    the return that reports it.
    """
    taken = []
    end = at
    for _ in range(count):
        before = code[:end].rstrip()
        if not before.endswith(";"):
            break
        start = max(before.rfind(";", 0, len(before) - 1), before.rfind("{"), before.rfind("}"))
        taken.insert(0, before[start + 1:])
        if code[start] != ";":
            break
        end = start + 1
    return " ".join(taken)


def calls(code, name):
    """Positions of `name(` called - not declared - in `code`."""
    found = []
    for m in re.finditer(r"(?<![\w])%s\s*\(" % re.escape(name), code):
        head = code[max(0, m.start() - 80):m.start()]
        if re.search(r"(static|internal|private|public)[\w\s.<>,]*\s$", head):
            continue
        found.append(m.start())
    return found


# Returns inside a write job's group that do not roll it back, each with why.
# Matched against the statement as code_only leaves it. A NEW return that
# rolls nothing back must be added here with its reason, or this suite fails.
NOT_A_ROLLBACK = [
    (r"^return\s+null\s*;$",
     "RunSetupSteps: no step to run, or every step ran - nothing to roll back"),
    (r"^return\s+setupError\s*;$",
     "RunSetupSteps rolled the group back through the helper before answering"),
    (r"^return\s+Exported\(",
     "RevitCapture.Exported rolls the group back in its own finally, through the "
     "helper - section 2 checks that finally"),
    (r"^return\s+deleteRefused\s*;$",
     "D-142: DeleteGate, in RevitFragmentDelete.cs, rolled the group back through the "
     "helper before every refusal it answers - tests/test_delete_box.py section 6 "
     "checks each one"),
]
LEFT_OPEN = "IsModifiable"   # a transaction the fragment left open: Heron cannot roll it back at all


def returns_roll_back(code, body, where):
    """Every return in `body` rolls the group back through the helper."""
    for m in re.finditer(r"\breturn\b", body):
        statement = statement_at(body, m.start())
        flat = " ".join(statement.split())
        if any(re.match(pattern, flat) for pattern, _ in NOT_A_ROLLBACK):
            continue
        if LEFT_OPEN in body[max(0, m.start() - 120):m.start()]:
            continue
        line = code.count("\n", 0, code.find(body)) + body.count("\n", 0, m.start()) + 1
        check("RollBackAndCheck(" in statement
              or "RollBackAndCheck(" in previous_statements(body, m.start()),
              "%s: the return near code line %d rolls the group back through the "
              "helper - `%s`" % (where, line, flat[:70]))


def wiring():
    raw = read(EXECUTOR)
    raw_mover = read(MOVER)
    raw_startup = read(STARTUP)
    raw_capture = read(CAPTURE)
    check(raw is not None and raw_mover is not None and raw_startup is not None
          and raw_capture is not None,
          "RevitFragment.cs, RevitWrite.cs, RevitCapture.cs and HeronApplication.cs "
          "are there to read")
    code = code_only(raw or "")
    mover = code_only(raw_mover or "")
    capture = code_only(raw_capture or "")
    startup = code_only(raw_startup or "")

    helper = body_of(code, "RollBackAndCheck(TransactionGroup")
    keep = body_of(code, "string KeepAndWatch(TransactionGroup")
    group_rollback = body_of(code, "bool SafeRollBack(TransactionGroup")
    step_rollback = body_of(code, "void SafeRollBack(Transaction ")

    print("\n1. one helper rolls every transaction group back, and checks")
    check(bool(helper), "RevitFragment has the rollback-and-check helper")
    check("SafeRollBack(group)" in helper.replace(" ", "")
          and "Witness.RolledBack(" in helper,
          "and it rolls back, then asks the witness what that left")
    check(bool(group_rollback) and "TransactionStatus.RolledBack" in group_rollback,
          "SafeRollBack still answers Revit's own status after the attempt")
    for name, text, cut in (("RevitFragment.cs", code, (helper, group_rollback, step_rollback)),
                            ("RevitWrite.cs", mover, ()),
                            ("RevitCapture.cs", capture, ())):
        rest = without(text, *cut)
        check(re.search(r"SafeRollBack\s*\(\s*group\b", rest) is None,
              "%s rolls no group back except through the helper" % name)
        check(re.search(r"\.\s*RollBack\s*\(", rest) is None,
              "%s calls RollBack() nowhere outside the two SafeRollBacks" % name)
        used = calls(text, "RollBackAndCheck")
        check(len(used) > 0, "%s calls the helper - %d time(s)" % (name, len(used)))
        for at in used:
            lead = re.sub(r"RevitFragment\s*\.\s*$", "", text[max(0, at - 60):at]).rstrip()
            check(lead.endswith(("=", "(", ",")) or lead.endswith("return"),
                  "%s: the helper's answer at code line %d is used, never dropped"
                  % (name, text.count("\n", 0, at) + 1))

    print("\n2. every write job is watched, from before its group starts")
    for name, text in (("RevitFragment.cs", code), ("RevitWrite.cs", mover),
                       ("RevitCapture.cs", capture)):
        groups = [m.start() for m in re.finditer(r"new\s+TransactionGroup\s*\(", text)]
        check(len(groups) > 0, "%s opens %d transaction group(s)" % (name, len(groups)))
        for at in groups:
            line = text.count("\n", 0, at) + 1
            # A `using` watch opened in the statements just before the group -
            # directly, or around a group that a read-only model cannot have.
            check(re.search(r"using\s*\(\s*var\s+watch\s*=[^;{]*?Watch\s*\([^;]*\)\s*\)",
                            text[max(0, at - 200):at]) is not None,
                  "%s: the group opened near code line %d has a watch opened just "
                  "before it, disposed with it" % (name, line))
            returns_roll_back(text, block_after(text, at), "%s group" % name)
        assimilated = [m.start() for m in re.finditer(r"\.\s*Assimilate\s*\(", without(text, keep))]
        check(not assimilated,
              "%s assimilates a group only through KeepAndWatch, which records what to watch" % name)
        if name == "RevitCapture.cs":
            check(re.search(r"\bKeepAndWatch\s*\(", text) is None,
                  "%s never keeps a group - its picture is always undone (D-123)" % name)
        else:
            check(re.search(r"\bKeepAndWatch\s*\(\s*group\s*,", text) is not None,
                  "%s keeps a job through KeepAndWatch" % name)
    exported = body_of(capture, "string Exported(")
    finally_at = exported.rfind("finally")
    check(finally_at >= 0
          and re.search(r"RevitFragment\.RollBackAndCheck\(\s*group\b",
                        block_after(exported, finally_at)) is not None,
          "RevitCapture.Exported rolls the group back through the helper in its finally, "
          "before anything is said about it")
    # AND NOTHING IS READ OFF THE VIEW AFTER THAT (5b-1090). Given element ids
    # the view is the temporary 3D view the rollback takes away; the reply read
    # its name afterwards, Revit threw, and every picture of elements was lost
    # on 2024 and 2027. So `view.` is never read after Exported's finally, nor
    # after the helper's call in any block of RevitCapture.cs.
    read_view = r"\bview\s*\."
    finished = block_after(exported, finally_at) if finally_at >= 0 else ""
    tail = exported[finally_at:] if finished else ""
    tail = tail[tail.find(finished) + len(finished):] if finished else ""
    check(bool(finished) and re.search(read_view, tail) is None,
          "RevitCapture.Exported reads nothing off the view once its finally has rolled "
          "the group back - the temporary view is gone by then")
    check(finally_at >= 0
          and re.search(r"\bview\s*\.\s*Name\b", exported[:finally_at]) is not None
          and re.search(r"\bview\s*\.\s*ViewType\b", exported[:finally_at]) is not None,
          "and the reply's view name and type are read before that rollback")
    for at in calls(capture, "RollBackAndCheck"):
        rest = until_block_ends(capture, at)
        check(re.search(read_view, rest) is None,
              "RevitCapture.cs: nothing is read off the view after the rollback at code "
              "line %d" % (capture.count("\n", 0, at) + 1))
    setup = body_of(code, "string RunSetupSteps(")
    signature = code[code.find("string RunSetupSteps("):code.find(setup) if setup else 0]
    check(bool(setup) and re.search(r"HeronRollbackWitness\.Watch\s+watch", signature) is not None,
          "the setup steps are handed the job's watch")
    returns_roll_back(code, setup, "RunSetupSteps")
    check("Assimilate()" in keep.replace(" ", "")
          and "TransactionStatus.Committed" in keep and "Witness.Assimilated(" in keep,
          "KeepAndWatch records what to watch only when Revit says the group committed")

    print("\n3. the listener runs for the add-in's whole life, and holds no Document")
    on_startup = body_of(startup, "Result OnStartup(")
    on_shutdown = body_of(startup, "Result OnShutdown(")
    check("RevitFragment.Listen(" in on_startup.replace(" ", ""),
          "OnStartup subscribes the DocumentChanged listener")
    check("RevitFragment.StopListening(" in on_shutdown.replace(" ", ""),
          "and OnShutdown takes it off again")
    check("DocumentChanged+=OnDocumentChanged" in body_of(code, "void Listen(").replace(" ", "")
          and "DocumentChanged-=OnDocumentChanged" in body_of(code, "void StopListening(").replace(" ", ""),
          "the two are a matched pair on the same handler")
    handler = body_of(code, "void OnDocumentChanged(")
    flat = handler.replace(" ", "")
    for operation, reads in (("TransactionCommitted", "GetAddedElementIds()"),
                             ("TransactionGroupRolledBack", "GetDeletedElementIds()"),
                             ("TransactionUndone", "GetTransactionNames()"),
                             ("TransactionRedone", "GetTransactionNames()")):
        check(("UndoOperation." + operation) in flat and reads in flat,
              "the handler reads %s for %s" % (reads, operation))
    check(flat.lstrip("{").lstrip().startswith("try") and "catch(Exceptionex)" in flat,
          "and nothing escapes it - it runs inside Revit's own commit")
    check(0 <= flat.find("Witness.Any") < flat.find("e.Operation")
          and 0 <= flat.find("Witness.Armed") < flat.find("e.Operation"),
          "and it stops at once when nothing is kept and no job is armed")
    check(re.search(r"\bstatic\s+(readonly\s+)?Document\s+\w+\s*[;=]", code) is None
          and re.search(r"\bstatic\s+(readonly\s+)?Document\s+\w+\s*[;=]", mover) is None,
          "no static field holds a Document - the sample is keyed by identity strings")
    key = body_of(code, "string WitnessKey(")
    # SINCE D-157 THE KEY IS BUILT IN RevitUndo.KeyOf, which the undo guard
    # shares and HeronApplication can reach without loading RevitFragment's
    # compiler. WitnessKey only delegates; the claim is read where it lives.
    if "return RevitUndo.KeyOf(doc);" in key:
        undo = code_only(io.open(os.path.join(ADDIN, "RevitUndo.cs"), encoding="utf-8").read())
        key = body_of(undo, "string KeyOf(")
    # AND SINCE 2026-11-12 IN ITS ONE OWNER, RevitOperations.DocumentKey: KeyOf
    # was a third copy of it (row 5b-1604). The claim below is the same claim.
    if "return RevitOperations.DocumentKey(doc);" in key:
        owner = code_only(io.open(os.path.join(ADDIN, "RevitOperations.cs"),
                                  encoding="utf-8").read())
        key = body_of(owner, "string DocumentKey(")
    check(all(part in key for part in ("CreationGuid(", "PathName", "Title")),
          "the key is the model's own id, its path and its title")

    print("\n4. the reply speaks from what was checked")
    verdict = body_of(code, "string WithVerdict(")
    check(re.search(r"held\s*=\s*rolledBack\s*!=\s*null\s*&&\s*rolledBack\.Held", verdict) is not None,
          "`rolledBack` on the reply means the rollback HELD, as far as it was checked")
    check('Json.Bool("rolledBack", held)' in (raw or "")
          and 'Json.Bool("rollbackReported"' in (raw or "")
          and '"rollbackCheck' in (raw or ""),
          "beside Revit's own status and the counts behind both")
    check(".Also()" in verdict and "keptNote" in verdict,
          "the verdict carries the loss, and what the start of the job found")
    check(".Account()" in body_of(code, "string RefusedBy("),
          "a refusal after Revit would not keep a write says what the rollback left")
    check("and the model is as it was" not in (raw or ""),
          "no setup refusal says the model is as it was without having looked")
    for name, text in (("RevitFragment.cs", raw or ""), ("RevitWrite.cs", raw_mover or "")):
        check("rolled back completely" not in text
              or re.search(r"rolledBack\s*\?\s*\"The move failed and was rolled back completely",
                           text) is not None,
              "%s says \"rolled back completely\" only on the checked answer" % name)

    print("\n4a. the whole model is compared, and a run that may be taken back is not "
          "committed over a deleted view (row 5b-2354)")
    watching = body_of(code, "HeronRollbackWitness.Watch Watch(")
    check("ReadModel(" in watching,
          "Watch, which every group opens first, reads every element id in the model")
    check(watching.count("ReadModel(") == 2,
          "and says it was not read when the watch could not start")
    check("ModelIds(" in helper,
          "and RollBackAndCheck reads them again after the rollback")
    check("NotCompared = true" in helper,
          "a check that failed is never the answer that it held")
    at = code.find("using (var transaction = new Transaction(target, label))")
    own = block_after(code, at) if at >= 0 else ""
    commit = own.find("transaction.Commit()")
    ahead = own[:commit] if commit >= 0 else ""
    check("HeronRunGuard.Policy.Refuses" in ahead and "HeronDialogWatch.Refused" in ahead,
          "a run the guard or a Revit dialog already stopped is taken back BEFORE its commit")
    check("TrialGate(" in ahead,
          "and so is one that deleted a view, a type or a family and may still be taken back")
    check(re.search(r"if\s*\(\s*!\s*notCommitted\s*&&\s*transaction\.Commit\(\)", own) is not None,
          "a run taken back is not committed after it")
    step = body_of(code, "string RunSetupSteps(") or ""
    kept_step = step.find("stepTransaction.Commit()")
    asked_step = step.find("AnyGone(target, definitions)")
    check(0 <= asked_step < kept_step and "!settled &&" in step[:kept_step]
          and "HeronDialogWatch.Refused" in step[:kept_step],
          "and so is an arrangement step's, before the step is committed")
    trial = code_only(read(os.path.join(ROOT, "revit", "Heron.Revit.Addin", "RevitFragmentTrial.cs")) or "")
    gate = body_of(trial, "Func<HeronRollbackWitness.Outcome, string> TrialGate(") or ""
    # THE ORDER ITSELF - regenerate, then count, then refuse - is run by the host
    # (FirstLooks). Here: that the gate hands Revit's two answers to it.
    check(re.search(r"HeronTrial\.FirstLook\(\(\) => Regenerated\(target\),\s*"
                    r"\(\) => CountGone\(target, definitions\),", gate) is not None
          and gate.count("Regenerated(target)") == 1 and gate.count("CountGone(") == 1,
          "the gate counts nothing of its own: what went is counted by the rule the host runs, "
          "after the model is regenerated")
    check(0 <= step.find("Regenerated(target)") < asked_step,
          "and in an arrangement step too")
    check("doc.Regenerate()" in (body_of(trial, "string Regenerated(") or "")
          and "catch" in (body_of(trial, "string Regenerated(") or "")
          and re.search(r"if\s*\(stop == HeronTrial\.Stop\.NotRegenerated\)\s*return after =>", gate) is not None,
          "a model Revit will not regenerate is refused through the caller's own rollback, never "
          "thrown out of the gate and never committed on trial")
    gated = own[own.find("TrialGate("):commit]
    check(re.search(r"if\s*\(refused != null\)\s*\{\s*SafeRollBack\(transaction\);\s*"
                    r"return refused\(RollBackAndCheck\(group", gated) is not None,
          "whose refusal closes the transaction first and the group after it")
    settled_at = step.find("Regenerated(target)")
    check(re.search(r"if\s*\(unfinished != null\)\s*\{\s*SafeRollBack\(stepTransaction\);\s*"
                    r"var after = RollBackAndCheck\(group[^;]*;\s*return[^;]*NotRegenerated\(",
                    step[settled_at:kept_step]) is not None,
          "and an arrangement step's does the same")
    check("if (notCommitted) changedIds = null;" in code,
          "a run taken back unfinished never says what it did or did not change")
    check(re.search(r"if\s*\(goneInAll > 0\)\s*RevitUndo\.Doubt\(target,", code) is not None,
          "and Heron's own Undo is not offered for a kept one")
    keep_at = code.find("if (apply) keptNote = KeepAndWatch(")
    never = code.find("if (notCommitted) apply = false;")
    check(0 <= never < keep_at
          and re.search(r"\bapply\s*=(?!=)", code[never + len("if (notCommitted) apply = false;"):keep_at]) is None,
          "and can never be reported kept")
    check("rolledBack.Gone" in (raw or "") and "rolledBack.Compared" in (raw or ""),
          "the reply carries how many were compared and how many are gone")
    check(verdict.count(".AllBack(") == 2 and "rolledBack.Compared > 0" in verdict,
          "and a dry run that held says so in words: every element that was there still is")
    after_steps = code[code.find("if (setupError != null) return setupError;"):]
    check(re.search(r"if\s*\(bindAfterSetup\)\s*"
                    r"definitions\s*=\s*Both\(definitions,\s*Definitions\(target\)\);",
                    after_steps[:after_steps.find("TrialGate(")]) is not None,
          "ANY run with setup steps, kept or not, also watches the views, types and families those "
          "steps made")
    step_kept = step[kept_step:]
    check(re.search(r"if\s*\(!settled\)\s*definitions\s*=\s*Both\(definitions,\s*"
                    r"Definitions\(target\)\);", step_kept) is not None,
          "and so does the next step")
    again_at = code.find("runAgain:")
    check(0 <= again_at < code.find("var definitions = definitionsBefore;", again_at)
          < code.find("if (setupError != null) return setupError;"),
          "and D-142's second run starts from the first list, not from what the first run made")
    check(re.search(r"if\s*\(HeronTrial\.OnlyMadeHere\(keeping, going\.Count\)\)\s*return after =>[^;]*"
                    r"HeronTrial\.MadeHere\(", gate) is not None,
          "a keep that deletes only what its own steps made is refused: the Delete box has nothing "
          "to show, and it could never be kept after it")
    check(re.search(r"^\s*goneInAll\s*=\s*notCommitted\s*\?\s*definitionsGone\s*:\s*"
                    r"CountGone\(target, definitions\);", own[commit:], re.M) is not None,
          "EVERY run is counted once more AFTER its commit, so Ctrl+Z is not promised for a view "
          "that went only then - with Ask to Keep on and Ask to Delete off too")
    check("definitionsGone = CountGone(" not in own[commit:]
          and not re.search(r"asksFirst\s*=[^;]*goneInAll", code)
          and not re.search(r"DeleteBox\([^;]*goneInAll", code),
          "and that number never decides whether the Delete box asks: asking after the commit would "
          "roll back a delete Revit may not bring back")
    for promise in ("HeronTrial.MayNotUndo", "WithDeleteUnasked(verdict, deletedUnasked,", "new HeronTrial.After("):
        said_at = code.rfind(promise) if promise != "HeronTrial.MayNotUndo" else code.find(promise)
        check("goneInAll > 0" in code[max(0, said_at - 60):said_at + 260],
              "the sentence made at %s reads the number counted after the commit" % promise)
    check("WithUnasked(verdict, apply && groupKept, accountOfIt)" in code
          and "SaveAfterTheGroup(verdict, globals.__heron, app, target, name, risk, sendsOut, apply, accountOfIt,"
          in " ".join(code.split()),
          "and a try kept unasked, and a save, both read that same account of the change")
    check(re.search(r"definitions\s*==\s*null\s*\?\s*HeronTrial\.NotListed\(", step) is not None,
          "a step refused because the list could not be read never says that it deletes a view")

    print("\n4b. no other file opens a transaction group unwatched")
    base = os.path.join(ROOT, "revit")
    openers = []
    for folder, _, names in os.walk(base):
        below = os.path.relpath(folder, base).split(os.sep)
        if any(part in BUILD_OUTPUT for part in below):
            continue
        for found in sorted(names):
            if found.endswith(".cs") and re.search(
                    r"new\s+TransactionGroup\s*\(", code_only(read(os.path.join(folder, found)) or "")):
                openers.append(found)
    check(set(WATCHED) <= set(openers),
          "the walk reached the watched writers - %s" % ", ".join(openers or ["nothing"]))
    for found in openers:
        check(found in WATCHED or found in NOT_YET_WATCHED,
              "%s opens a transaction group and is %s" % (
                  found, "watched" if found in WATCHED
                  else ("named as not yet watched: " + NOT_YET_WATCHED[found])
                  if found in NOT_YET_WATCHED else "NEITHER watched nor named"))
    for found in NOT_YET_WATCHED:
        check(found in openers,
              "%s, named as not yet watched, still opens a group - a name that "
              "outlives its reason is taken off the list" % found)

    print("\n5. the rule lives in one Revit-free file, built for every release")
    witness = read(WITNESS)
    check(witness is not None, "HeronRollbackWitness.cs is there")
    check(witness is not None and "Autodesk" not in code_only(witness),
          "and names no Autodesk type, so a host can link it without Revit")
    try:
        import heron_dotnet as DOTNET                               # noqa: E402
        listed = HOST_PROJECT in DOTNET.PROJECTS
    except Exception as failure:                                    # noqa: BLE001
        print("  (heron_dotnet could not be read: %s)" % failure)
        listed = False
    check(listed, "the host is in heron_dotnet.PROJECTS, so check-compile builds it on all eight")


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
    print("\n6. the rule itself, built and run without Revit")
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

    dll = os.path.join(HOST, out_dir, "Heron.RollbackWitness.TestHost.dll")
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
    print("PASS    every rollback is checked, and a loss of kept work is said")
    return 0


if __name__ == "__main__":
    sys.exit(main())
