#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   7
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Anything a kept change deletes is asked in Revit first - D-142.

    python tests/test_delete_box.py

WHY THIS EXISTS
---------------
The owner, 2026-10-18: "anything deleting from the model should come through
the pop-up, in any situation, Ask to Keep on or off. It shows: this many
elements are going to be deleted - can we delete or not? If I agree, it
deletes. If I disagree, no." Until then "delete these" ran on the live
selection and, with Ask to Keep off or under D-138's grant, was kept with no
box at all, although Constitution Article 7 asks for an explicit yes.

THREE HALVES
------------
  THE PYTHON     the client waits for the box whatever Ask to Keep says, the
                 chat's sentence for the modeller's Delete, how each refusal is
                 classified, and the chat's words sent for the box to quote.
                 RUN here.
  THE WIRING     where the gate sits in RevitFragment.Run - after the change is
                 described, before D-138's grant and D-126's box are looked at,
                 keyed on a run that keeps and on Revit's count alone - and how
                 the box asks: inside HeronAsks, Don't delete the default, only
                 the Delete link deleting, the selection put back whatever the
                 answer, and the run made again. Read as TEXT - a weak test of
                 behaviour and a strong one of a missing line or a line in the
                 wrong place.
  THE WORDS      HeronDeleteQuestion.cs, linked by source into
                 tests/Heron.KeepQuestion.TestHost and run there by
                 tests/test_keep_question.py, sections 11 to 15.

None of it proves Revit then does what it is told. NEEDS-CHECKING Group HL
says what the PC owes.

MEASURED AGAINST THE CODE AS IT STOOD: with the files from before D-142 every
wiring section and the timeout section fail, and the suite exits 1.
"""

import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "tests"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))

import test_failure_note as NOTE_SUITE                            # noqa: E402
import heron_config as CFG                                         # noqa: E402
import heron_failure as FAIL                                       # noqa: E402
import heron_run_records as RUNS                                   # noqa: E402
import heron_tools as TOOLS                                        # noqa: E402

ADDIN = os.path.join(ROOT, "revit", "Heron.Revit.Addin")
EXECUTOR = os.path.join(ADDIN, "RevitFragment.cs")
GATE = os.path.join(ADDIN, "RevitFragmentDelete.cs")
WORDS = os.path.join(ADDIN, "HeronDeleteQuestion.cs")
GRANT = os.path.join(ADDIN, "HeronKeepGrant.cs")
COLLECTOR = os.path.join(ADDIN, "RevitChangedSet.cs")
DISPATCHER = os.path.join(ADDIN, "RevitDispatcher.cs")
CLOCK = os.path.join(ADDIN, "HeronRunClock.cs")

FAILURES = []


def check(condition, what):
    print("  %-5s %s" % ("ok" if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def read(path):
    try:
        return io.open(path, encoding="utf-8").read()
    except (IOError, OSError):
        return ""


def server_text():
    """The MCP server's source, every file heron_tools lists - or "", as read() gives."""
    try:
        return TOOLS.server_text()
    except (IOError, OSError):
        return ""


def code(path):
    return NOTE_SUITE.code_only(read(path))


def before(text, first, then):
    """`first` appears, `then` appears, and the first comes first."""
    a, b = text.find(first), text.find(then)
    return 0 <= a < b


def timeout():
    print("\n1. the client waits for the box on every run that keeps, Ask to Keep on or off")
    for asks in ("false", "true"):
        for operation in (10, 60, 300):
            for ask_for in (1, 300, 3600):
                values = dict(CFG.DEFAULTS)
                values["write.askBeforeKeeping"] = asks
                values["revit.operationTimeoutSeconds"] = str(operation)
                values["revit.askTimeoutSeconds"] = str(ask_for)
                longest = (CFG.busy_timeout(values) + CFG.operation_timeout(values)
                           + CFG.ask_timeout(values))
                waits = CFG.fragment_timeout(values, keeping=True)
                check(waits > longest,
                      "Ask to Keep %s, operation=%s ask=%s -> the add-in answers within %g, "
                      "a keeping run waits %g" % (asks, operation, ask_for, longest, waits))
    values = dict(CFG.DEFAULTS)
    check(CFG.fragment_timeout(values, keeping=True)
          == CFG.fragment_timeout(values) + CFG.ask_timeout(values),
          "with Ask to Keep off - the default - a keep still waits for the delete box")
    check(CFG.fragment_timeout(values) == 180.0,
          "and a read, or a run that rolls back, waits exactly the 180 it always did")


def reply():
    print("\n2. the chat is told the modeller was asked, how many were shown, and Delete")
    batch = RUNS.Batch()
    asked = ("The modeller was asked in Revit whether to delete 7 elements - listed by "
             "category, 6 of them selected on screen - and pressed DELETE.")
    kept = {"verdict": "'delete-elements' was KEPT: ...", "verdictKind": "kept",
            "verdictShort": "'delete-elements' was KEPT.", "deleteAsked": True,
            "deleteShown": 7, "deleteAnswer": "delete", "deleteAsking": asked}
    line = RUNS.verdict_line(kept, batch) or ""
    check(line.startswith(asked), "the delete sentence is printed first, before the KEPT verdict")
    both = dict(kept, asking="You were asked in Revit and pressed KEEP after seeing the result.")
    line = RUNS.verdict_line(both, batch) or ""
    check(line.startswith(asked) and "pressed KEEP" in line,
          "a DRAFT's one run asked both questions says both, the delete box first")
    plain = {"verdict": "'set-x' was KEPT: ...", "verdictKind": "kept"}
    check(RUNS.verdict_line(plain, batch) == "'set-x' was KEPT: ...",
          "a change that deleted nothing reads exactly as it did")

    print("\n3. every refusal is classified: the modeller's no is never a fault to retry")
    rows = {
        "delete_declined": (FAIL.ROLLED_BACK, FAIL.STOP),
        "delete_too_late": (FAIL.ROLLED_BACK, FAIL.STOP),
        "delete_set_changed": (FAIL.ROLLED_BACK, FAIL.START_OVER),
        "delete_not_measured": (FAIL.ROLLED_BACK, FAIL.STOP),
        "delete_in_publish": (FAIL.ROLLED_BACK, FAIL.STOP),
        "delete_not_shown": (FAIL.UNKNOWN, FAIL.LOOK_AT_THE_MODEL),
        "awaiting_delete_answer": (FAIL.RUNNING, FAIL.WAIT),
    }
    for name, (outcome, step) in sorted(rows.items()):
        got = FAIL.analyse({"ok": False, "error": name, "message": "m"}, writes=True)
        check(got is not None and got.outcome == outcome and got.next_step == step,
              "%s is %s, %s" % (name, outcome, step))
    declined = FAIL.explain(FAIL.analyse({"ok": False, "error": "delete_declined",
                                          "message": "NOTHING WAS DELETED."}, writes=True))
    check("NOTHING WAS DELETED." in declined and "try" not in declined.lower(),
          "and a no is said in the add-in's own words, with no offer to try again")

    print("\n4. the chat's own words travel, to be quoted in the box and obeyed by nothing")
    server = server_text()
    check(re.search(r'args\["chatWords"\]\s*=\s*request\.strip\(\)', server) is not None,
          "revit_change sends the words it was given as chatWords")
    gate = read(GATE)
    check(gate.count('"chatWords"') == 1
          and re.search(r'HeronDeleteQuestion\.Content\(\s*Json\.ReadString\(request, "chatWords"\)',
                        gate) is not None,
          "and the add-in reads them in one place: the box's text")


def wiring():
    executor = code(EXECUTOR)
    gate_code = code(GATE)
    run = NOTE_SUITE.body_of(executor, "public static string Run(")

    print("\n5. the gate sits in Run after the change is described, ahead of the grant and the box")
    check("internal static partial class RevitFragment" in executor
          and "internal static partial class RevitFragment" in gate_code,
          "RevitFragment.cs and RevitFragmentDelete.cs are one class")
    check(before(run, "described = changed.Describe();", "DeleteGate(")
          and before(run, "DeleteGate(", "UnderTheGrant(")
          and before(run, "DeleteGate(", "AskTheModeller("),
          "DeleteGate is called after Describe and before UnderTheGrant and Keep or Discard")
    check(re.search(r"DeleteGate\(app, target, name, request, apply \|\| asking,", run) is not None,
          "it asks of every run that keeps - apply, or a DRAFT's one run - and of no preview")
    check("HeronPermissions.AsksBeforeKeeping" not in gate_code and "askToKeep" not in gate_code,
          "Ask to Keep never reaches it")
    check("HeronKeepGrant" not in gate_code and "Delete" not in code(GRANT),
          "and nor does the grant: the rule is at the call site, HeronKeepGrant.cs untouched")
    check(re.search(r"if\s*\(\s*confirmed\s*!=\s*null\s*\)\s*\{\s*askToKeep\s*=\s*false;\s*"
                    r"keptUnderGrant\s*=\s*null;", run) is not None,
          "a confirmed delete is never called kept without asking, and is not asked twice")
    check(re.search(r"if\s*\(\s*deleteAgain\s*\)\s*\{\s*(?:globals\.__heron\.Clear\(\);\s*)?"
                    r"said\s*=\s*new HeronFailureNote\(\);\s*goto runAgain;", run) is not None
          and before(run, "runAgain:", "new TransactionGroup(target, label)"),
          "on Delete the whole run is made again, from a new group, with a fresh failure note")
    check("if (confirmed != null) answer = confirmed.OnReply(answer);" in run,
          "and the reply of the kept second run carries the delete box's fields")

    print("\n6. by Revit's own count, never by a card")
    collector = code(COLLECTOR)
    check("public ICollection<ElementId> DeletedIds" in collector
          and "_deleted.Add(id);" in collector,
          "RevitChangedSet keeps the ids Revit reported deleted, not only a count")
    gate = NOTE_SUITE.body_of(gate_code, "private static string DeleteGate(")
    check("changed.DeletedIds" in gate and "risk" not in gate.lower().replace("risky", ""),
          "the gate reads what Revit deleted and nothing a card says")
    check(re.search(r"HeronDeleteQuestion\.Differs\(confirmed\.Ids,\s*now\)", gate) is not None
          and before(gate, "HeronDeleteQuestion.Differs(", "RollBackAndCheck("),
          "the second run is held to the set shown, and rolled back when it differs")
    check(before(gate, "var measured = RollBackAndCheck(group, target, watch);", "AskToDelete(")
          and "measured.Held" in gate and "InModel(target, id)" in gate,
          "the first run is rolled back, and every element found again, before anything is asked")
    # EVERY REFUSAL IT ANSWERS FOLLOWS A ROLLBACK THROUGH THE HELPER, with no
    # way out between - which is what lets tests/test_rollback_witness.py take
    # Run's `return deleteRefused;` as rolled back.
    refusals = [m.start() for m in re.finditer(r"\breturn\s+(?!null\s*;)", gate)]
    rolled = True
    for at in refusals:
        last = gate.rfind("RollBackAndCheck(group, target, watch)", 0, at)
        if last < 0 or "return null;" in gate[last:at]:
            rolled = False
    check(len(refusals) >= 5 and rolled,
          "each of DeleteGate's %d refusals is answered after the group was rolled back "
          "through the helper" % len(refusals))
    check(before(gate, "if (sendsOut)", "AskToDelete("),
          "an export that deletes is refused rather than sent out twice")
    check("described.Witnessed" in gate and "ReadFootprint.Of(target)" in gate,
          "a delete whose report never arrived is caught by the model's own count")

    print("\n7. the box: asked of a person, Don't delete the default, only Delete deletes")
    ask = NOTE_SUITE.body_of(gate_code, "private static string AskToDelete(")
    check(re.search(r"using\s*\(\s*HeronDialogWatch\.HeronAsks\(\)\s*\)\s*\{\s*result\s*=\s*box\.Show\(\);",
                    ask) is not None,
          "it is shown inside HeronAsks, so the job's dialog watch never answers it")
    check(before(ask, "RevitDispatcher.AwaitingDeleteAnswer()", "box.Show()"),
          "the dispatcher is told a person is being asked before it is shown")
    check("CommandLink3" not in ask,
          "there is no third link - nothing like keep the rest of this job")
    check(before(ask, "AddCommandLink(TaskDialogCommandLinkId.CommandLink2",
                 "box.DefaultButton = TaskDialogResult.CommandLink2;"),
          "Don't delete is the default, set once its link exists")
    check(re.search(r"result\s*==\s*TaskDialogResult\.CommandLink1\s*\?\s*\(\s*HeronDeleteQuestion\.Late\(",
                    ask) is not None,
          "only the Delete link can delete, and only in time")
    check(before(ask, "box.Show()", "var restored = putBack();")
          and before(ask, "var restored = putBack();", "confirmed = new ConfirmedDelete("),
          "their selection and view are put back whatever they answered, before the second run")
    check("HeronRunClock.Again();" in ask and "internal static void Again()" in code(CLOCK),
          "the second run gets its own time on the run clock")
    check("new Transaction(" not in gate_code and "new TransactionGroup(" not in gate_code,
          "showing them opens no transaction - nothing reaches the undo list")

    print("\n8. no answer in time deletes nothing")
    dispatcher = code(DISPATCHER)
    dispatch = NOTE_SUITE.body_of(dispatcher, "public string Dispatch(string request)")
    check(before(dispatch, "job.AnswerBy(", "_queue.Enqueue(job)"),
          "the last moment a Delete is kept is set before Revit can take the job")
    check(before(dispatch, "if (!finished) job.CallerGone();", "waiting = job.Person.Now;"),
          "and a caller that stops waiting ends it at once")
    # ROW 5b-2376: nothing cleared "the delete box was shown", so a caller that
    # stopped waiting during the second run heard NOTHING IS DELETED while the
    # delete was being kept. The states and words are run by the host.
    check(before(ask, "result = box.Show();",
                 "RevitDispatcher.ModellerAnswered(answer == HeronDeleteQuestion.Deleted);")
          and before(ask, "RevitDispatcher.ModellerAnswered(", "var restored = putBack();"),
          "the moment the box is gone the dispatcher is told, and only a Delete in time is a yes")
    check(re.search(r"waiting == HeronPersonWait\.Reply\.DeleteBox\)", dispatch) is not None
          and "AskedToDelete" not in dispatcher,
          "nothing is deleted is answered only while the box is open now, never because it was once")
    check('"awaiting_delete_answer"' in read(DISPATCHER),
          "a caller that stops waiting on the delete box is told nothing is deleted")

    print("\n9. what has no category is named by its kind, and the box closes at its deadline (5b-1700)")
    # Issue #853 item C1, Revit 2024: the box listed 16 elements as
    # "(no category)" and nothing else, and stayed open after its deadline,
    # so every request after it was refused as "Revit is busy".
    check("ListedAs(target, id)" in ask and "ListedAs(target, root)" in ask
          and "CategoryName(target, id), withWhat" not in ask,
          "every element the box lists, and what it goes with, is listed through ListedAs")
    listed = NOTE_SUITE.body_of(gate_code, "private static string ListedAs(") or ""
    check("HeronDeleteQuestion.WithoutCategory(" in listed and "GetType().Name" in listed,
          "and one with no category is listed as (no category) and Revit's name for its kind")
    check(re.search(r"using\s*\(\s*var closer\s*=\s*BoxCloser\.Start\(\s*HeronDeleteQuestion\.CloseAfter\(window\),"
                    r"\s*going\.Count\)\)\s*using\s*\(\s*HeronDialogWatch\.HeronAsks\(\)\s*\)", ask) is not None,
          "the box is shown with a closer armed for its own deadline, around HeronAsks")
    check(re.search(r"result\s*=\s*box\.Show\(\);\s*closedByItself\s*=\s*closer\s*!=\s*null\s*&&\s*closer\.Closed;",
                    ask) is not None,
          "and whether the closer closed it is read before the closer is disposed")
    check("HeronDeleteQuestion.TimedOut" in ask
          and re.search(r"answer\s*==\s*HeronDeleteQuestion\.TooLate\s*\|\|\s*answer\s*==\s*HeronDeleteQuestion\.TimedOut",
                        ask) is not None,
          "a box that closed by itself is answered delete_too_late - nothing deleted, never a retry")
    closer = gate_code[gate_code.find("private sealed class BoxCloser"):] if "private sealed class BoxCloser" in gate_code else ""
    check("HeronDeleteQuestion.IsTheBox(" in closer and "EnumThreadWindows(_thread" in closer
          and "PostMessage(window, WmClose" in closer,
          "the closer posts WM_CLOSE only to the box it was armed for, among the showing thread's windows")
    check("SendMessage(" not in closer and "DestroyWindow(" not in closer,
          "and it never destroys a window, or sends one any message of its own but WM_CLOSE")

    print("\n10. the run made again after Delete is bound from the first run's own selection (5b-1830)")
    # The delete box puts back the selection it found AFTER the first run -
    # which lost what that run deleted - so the second run, bound afresh from
    # the live selection, came back needs_unbound with no Keep or Discard.
    kept_at = run.find("firstRunSelection = new List<ElementId>(uidoc.Selection.GetElementIds())")
    early_at = run.find("var early = bindAndCompile();")
    check(0 <= kept_at < early_at,
          "the selection the first run is bound from is kept, as ids, before it is bound")
    second = run[run.find("if (bindAfterSetup || confirmed != null)"):]
    second = second[:second.find("var late = bindAndCompile();") + 1]
    check(re.search(r"confirmed\s*!=\s*null\s*&&\s*!bindAfterSetup", second) is not None
          and "uidoc.Selection.SetElementIds(again)" in second
          and "target.GetElement(id) != null" in second,
          "and put back - the ids the rollback restored - before the second run is bound, "
          "unless its own setup steps chose the selection")


def comments_out(text):
    """C# with its comments removed and its strings KEPT - code_only blanks them,
    and the names `bound` is reset to are strings."""
    out = []
    i, n = 0, len(text)
    while i < n:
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
        if text[i] == '"':
            end = i + 1
            while end < n and text[end] != '"':
                end += 2 if text[end] == "\\" else 1
            # Its braces blanked, so a brace in a string never moves where a
            # body is found to end; its words, which are what is read, kept.
            out.append(re.sub(r"[{}]", " ", text[i:end + 1]))
            i = end + 1
            continue
        out.append(text[i])
        i += 1
    return "".join(out)


def names_in(listed):
    """The quoted names of a C# initializer list - `"doc", "uidoc", "app"` - as a set."""
    return set(re.findall(r'"(\w+)"', listed))


def bound_at_bind(body, start):
    """What `bound` holds when BindNeeds is called from `body`, given it held `start`
    as the lambda was entered: every statement on `bound` before the call, run on a
    Python set. (None, why) for a statement this cannot read, or one that sits in a
    block the call is not inside - a reset that may not run is not a reset."""
    call = body.find("BindNeeds(")
    if call < 0:
        return None, "BindNeeds is not called from bindAndCompile"
    held = set(start)
    at = 0
    for statement in body[:call].split(";"):
        where = body.find(statement, at)
        at = where + len(statement)
        said = statement.strip().lstrip("{}").strip()
        if not re.search(r"\bbound\b", said):
            continue
        between = body[where:call]
        depth = 0
        for c in between:
            depth += 1 if c == "{" else -1 if c == "}" else 0
            if depth < 0:
                return None, "'%s' is in a block the call to BindNeeds is not in" % said
        if re.fullmatch(r"bound\.Clear\(\)", said):
            held = set()
        elif re.fullmatch(r'bound\.Add\(\s*"(\w+)"\s*\)', said):
            held.add(re.fullmatch(r'bound\.Add\(\s*"(\w+)"\s*\)', said).group(1))
        elif re.fullmatch(r'bound\.Remove\(\s*"(\w+)"\s*\)', said):
            held.discard(re.fullmatch(r'bound\.Remove\(\s*"(\w+)"\s*\)', said).group(1))
        else:
            m = (re.fullmatch(r"bound\.UnionWith\(\s*new\s*(?:string\s*)?\[\s*\]\s*\{([^}]*)\}\s*\)", said)
                 or re.fullmatch(r"bound\s*=\s*new\s+HashSet<string>\([^)]*\)\s*\{([^}]*)\}", said))
            if m is None:
                return None, "'%s' is a statement on `bound` this check cannot read" % said
            held = (held | names_in(m.group(1))) if said.startswith("bound.") else names_in(m.group(1))
    return held, None


def rebind():
    print("\n11. the run made again binds from the three the host has, never the set the first run left (5b-2100)")
    # The first run's bind left its selection need in `bound`; BindNeeds skips a
    # name already there when it counts the needs the selection could answer,
    # so the second run counted none, never took the selection, and came back
    # needs_unbound - the confirmed run rolled back. Run on what the code does to
    # the set, not on a line being present.
    raw = comments_out(read(EXECUTOR))
    run = NOTE_SUITE.body_of(raw, "public static string Run(")
    made = re.search(r"var\s+bound\s*=\s*new\s+HashSet<string>\(StringComparer\.Ordinal\)\s*\{([^}]*)\}\s*;", run)
    first = names_in(made.group(1)) if made else set()
    check(first == {"doc", "uidoc", "app"},
          "Run makes `bound` with the three the host always has: %s" % sorted(first))
    lam = NOTE_SUITE.body_of(run, "Func<string> bindAndCompile = () =>")
    check(lam != "" and run.count("BindNeeds(") == 1 and "BindNeeds(" in lam,
          "the fragment's needs are bound in one place, bindAndCompile, and nowhere else in Run")
    check("var early = bindAndCompile();" in run and "var late = bindAndCompile();" in run
          and before(run, "runAgain:", "var late = bindAndCompile();"),
          "both binds - before the group, and inside it after setup steps or a confirmed "
          "Delete - go through it, so one reset covers both paths")
    left = first | {"elements", "targets"}
    held, why = bound_at_bind(lam, left)
    check(why is None and held == first,
          "handed the set a first run left (%s), BindNeeds is called with exactly %s - %s"
          % (", ".join(sorted(left)), sorted(first),
             why if why else "it was called with %s" % sorted(held)))
    held, why = bound_at_bind(lam, first)
    check(why is None and held == first,
          "and the first run's own bind is unchanged: it is called with %s" % sorted(first))

    code_run = NOTE_SUITE.body_of(code(EXECUTOR), "public static string Run(")
    check(re.search(r"if\s*\(\s*deleteAgain\s*\)\s*\{\s*globals\.__heron\.Clear\(\);", code_run) is not None
          and code_run.count("__heron.Clear()") == 1,
          "what the first run was handed is emptied before the second run, and only there - "
          "never under the first run's own early bind")


def ahead():
    print("\n8. row 5b-1992: a preview that deletes says the box is coming; a timed-out box says how long")
    batch = RUNS.Batch()
    says = ("Kept, this change would also delete 49 elements - 30 Curtain Wall Mullions, 12 "
            "Curtain Panels (7 of them are made and removed again by the change itself, so not "
            "in the model now). So when it is sent to keep, Revit shows Heron's Delete box ...")
    preview = {"verdict": "'create-curtain-system' was ROLLED BACK: ...",
               "verdictKind": "rolled_back", "deleteAhead": 49, "deleteAheadSays": says}
    line = RUNS.verdict_line(preview, batch) or ""
    check(line.startswith(says) and "ROLLED BACK" in line,
          "a preview's delete warning is printed first, before its ROLLED BACK verdict")
    plain = {"verdict": "'set-x' was ROLLED BACK: ...", "verdictKind": "rolled_back"}
    check(RUNS.verdict_line(plain, batch) == "'set-x' was ROLLED BACK: ...",
          "a preview that deletes nothing reads exactly as it did")

    executor = code(EXECUTOR)
    gate_code = code(GATE)
    words = code(WORDS)
    run = NOTE_SUITE.body_of(executor, "public static string Run(")
    gate = NOTE_SUITE.body_of(gate_code, "private static string DeleteGate(")
    check(before(gate, "if (!keeping && changed.DeletedIds.Count > 0) ahead = changed.DeletedIds.ToList();",
                 "if (!keeping) return null;"),
          "the gate hands a preview's deletions on and still lets the preview roll back")
    check("if (deleteAhead != null && !apply && rolledBack != null && rolledBack.Held)" in run
          and before(run, "WithDeleteUnasked(verdict", "WithDeleteAhead(verdict, target, deleteAhead,"),
          "Run says them on the preview's reply, after the rollback - never on a kept run, and never "
          "when the rollback did not hold: elements still gone are not 'made and removed again' "
          "(row 5b-2354)")
    check("HeronTrial.DeleteBox(asksInRevit, definitionsGone > 0 && HeronPermissions.AsksBeforeKeeping())" in run
          and "HeronTrial.DeleteBox(asksInRevit, askToKeep)" in run
          and "asksInRevit || confirmed != null || (askToKeep && definitionsGone > 0)" in run,
          "a view, type or family is asked about in this box with Ask to Keep on alone too, and the "
          "preview says so - and a run made again after Delete is always compared with what was shown "
          "(row 5b-2354)")
    check("mayNotUndo" in NOTE_SUITE.body_of(gate_code, "private static string WithDeleteUnasked(")
          and "DeleteNote(shown, mayNotUndo, comparedAfter)" in gate_code,
          "neither the box nor the reply promises Ctrl+Z for them (row 5b-2354)")
    settled_gate = NOTE_SUITE.body_of(gate_code, "private static string DeleteGate(")
    settled_at = settled_gate.find("if (confirmed.Settled)")
    settled_block = settled_gate[settled_at:settled_gate.find("RollBackAndCheck(", settled_at)]
    check(settled_at >= 0
          and "HeronTrial.DeletedUnshown(confirmed.Ids, now, watch.ModelBefore)" in settled_block
          and "return null;" in settled_block,
          "what Revit deleted beyond the box while it finished is named on the reply, and kept: a "
          "rollback after that commit may bring nothing back (row 5b-2354)")
    replied = NOTE_SUITE.body_of(gate_code, "internal string OnReply(")
    check(re.search(r"Unshown == null \? Asking : Asking \+ [^;]*\+ Unshown\)", replied) is not None
          and "answer = confirmed.OnReply(answer);" in run,
          "and that sentence is in the reply's delete fields, which the chat prints first")
    # The words are string literals, and code() strips those: read them raw.
    gate_text, words_text = read(GATE), read(WORDS)
    ahead_body = NOTE_SUITE.body_of(gate_code, "private static string WithDeleteAhead(")
    check("InModel(doc, id)" in ahead_body and "ListedAs(doc, id)" in ahead_body
          and "madeAndGone++" in ahead_body
          and '"deleteAheadMadeAndGone"' in gate_text and '"deleteAheadSays"' in gate_text,
          "by category for those back in the model, and the ones the change made and removed counted apart")
    check("HeronDeleteQuestion.OneNamed(listed, NameOf(doc, id), id.ToString())" in ahead_body
          and "HeronDeleteQuestion.Ahead(ahead.Count, categories, madeAndGone, asksInRevit, named)" in ahead_body
          and '"deleteAheadNamed"' in gate_text,
          "row 5b-1831: the preview names each element it would delete - category, name and id - "
          "on the reply and in the sentence the chat prints first")
    check("HeronDeleteQuestion.Asking(going.Count, onScreen, answer, window)" in gate_code
          and "ANSWERED - nothing was made and nothing was deleted" in words_text
          and "revit.askTimeoutSeconds" in words_text,
          "a box that closed by itself says TIMED OUT, NOT ANSWERED, and how long there was to answer")
    check("Ask to Delete is off" in NOTE_SUITE.body_of(words_text, "public static string Ahead("),
          "and with Ask to Delete off the warning says no box comes and the chat's word is the yes")


def revits_own():
    print("\n9. D-228 (rows 5b-1579, 5b-1700): Revit's own on a line of its own, still counted and asked")
    gate_code = code(GATE)
    gate = NOTE_SUITE.body_of(gate_code, "private static string DeleteGate(")
    check(before(gate, "KindsMadeAgain(target, changed.Added)", "var measured = RollBackAndCheck(group, target, watch);"),
          "what the run made is read BEFORE the rollback takes it away")
    asks = NOTE_SUITE.body_of(gate_code, "private static string AskToDelete(")
    check("HeronDeleteQuestion.RevitsOwn(listed, IsAutomaticDimension(target, id), madeAgain)" in asks,
          "each row the box lists is told whether it is Revit's own")
    # ROW 5b-2359: what is pinned is read when the elements are back in the
    # model, handed to the row that is shown, and decides nothing.
    check(before(asks, "PinnedOf(target, id)", "HeronDeleteQuestion.Content("),
          "each row carries whether its element is pinned, read after the rollback")
    pinned = NOTE_SUITE.body_of(gate_code, "private static bool? PinnedOf(") or ""
    check(".Pinned" in pinned and "return null;" in pinned and "return false;" not in pinned,
          "and a pin that cannot be read is said as that, never as not pinned")
    check(gate_code.count("PinnedOf(") == 2 and "Pinned" not in gate,
          "nothing is refused, counted or left out for a pin")
    check("OST_WeakDims" in NOTE_SUITE.body_of(gate_code, "private static bool IsAutomaticDimension("),
          "an automatic sketch dimension is known by Revit's own category")
    check("if (!keeping) return null;" in gate and "changed.DeletedIds.Count" in gate,
          "the box is still asked on Revit's whole count - nothing is left out of N (D-142 kept)")


def main():
    timeout()
    reply()
    wiring()
    rebind()
    ahead()
    revits_own()
    print()
    if FAILURES:
        print("FAILED  %d check(s)" % len(FAILURES))
        for line in FAILURES:
            print("  - %s" % line)
        return 1
    print("PASS    anything a kept change deletes is asked in Revit first (D-142)")
    print("        - the words are run by tests/test_keep_question.py, sections 11 to 15")
    return 0


if __name__ == "__main__":
    sys.exit(main())
