#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   7
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Heron closes a test model WITHOUT SAVING only if this chat made it, never the
window in front, and only after the modeller says so in Revit's own box -
D-230, the owner's answer on issue #1063 (2026-12-03).

    python tests/test_close_test_model.py

TWO HALVES, AS tests/test_delete_box.py HAS
-------------------------------------------
  THE RULE     which model may be asked about at all, which answer closes,
               the words of the box and of the chat, and the record of the
               files each chat made - HeronCloseQuestion.cs and
               HeronMadeModels.cs, which name no Autodesk type and are linked
               by source into tests/Heron.CloseQuestion.TestHost. Built and
               RUN here.
  THE WIRING   the run guard recording what a job made, the ambient need bound
               only beside noGroupOpen, the close made only after the run and
               only on the box's close link, asked again before it, the switches
               read again, the close read back, the dispatcher's wait, and the
               chat's lines. Read as TEXT - a strong test of a missing line or a
               line in the wrong place, and no test of what Revit then does.
               NEEDS-CHECKING Group SK is that.

MEASURED AGAINST THE CODE AS IT STOOD: before D-230 none of these files or
lines existed, every section fails, and the suite exits 1.

IT EXITS 3 WHEN .NET IS ABSENT AND THE WIRING PASSED, and that is NOT a pass.
"""

import io
import os
import re
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "tests"))
sys.path.insert(0, os.path.join(ROOT, "brain"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))

import test_failure_note as NOTE_SUITE                            # noqa: E402

ADDIN = os.path.join(ROOT, "revit", "Heron.Revit.Addin")
EXECUTOR = os.path.join(ADDIN, "RevitFragment.cs")
CLOSE = os.path.join(ADDIN, "RevitFragmentClose.cs")
GUARD = os.path.join(ADDIN, "HeronRunGuard.cs")
DISPATCHER = os.path.join(ADDIN, "RevitDispatcher.cs")
CARD = os.path.join(ROOT, "brain", "fragments", "close-test-model")
HOST = os.path.join(ROOT, "tests", "Heron.CloseQuestion.TestHost")
COULD_NOT_RUN = 3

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


def code(path):
    return NOTE_SUITE.code_only(read(path) or "")


def before(text, first, then):
    a, b = text.find(first), text.find(then)
    return 0 <= a < b


def body(text, start):
    return NOTE_SUITE.body_of(text, start) or ""


def guard():
    print("\n1. the run guard records a file a job STARTED and saved where nothing was")
    raw = read(GUARD) or ""
    text = code(GUARD)
    check("events.DocumentSavedAs += OnSavedAs;" in raw and "events.DocumentSavedAs -= OnSavedAs;" in raw,
          "it hears every finished Save As, and stops hearing it at shutdown")
    noted = body(text, "private static void NoteTheFile(")
    check("File.Exists(e.PathName)" in noted and "free = false" in noted,
          "before a job's Save As writes, it reads whether a file is there - unreadable counts as taken")
    saved = body(text, "private static void OnSavedAs(")
    check(re.search(r"OriginOf\(document\)\s*==\s*HeronRunPolicy\.Origin\.CreatedByJob", saved) is not None
          and "NewFileAt.TryGetValue(key, out free) && free" in saved
          and "_policy != null" in saved,
          "only a document THIS JOB STARTED, saved where nothing was, while a job is armed, is made")
    check("HeronMadeModels.Record(_chat, path)" in saved and "HeronMadeModels.Forget(path)" in saved
          and before(saved, "HeronMadeModels.Record(", "HeronMadeModels.Forget("),
          "it is recorded under the job's chat - and any other Save As onto a file takes it off")
    check("RevitAPIEventStatus.Succeeded" in saved, "a Save As that did not succeed records nothing")
    forget = body(text, "private static void Forget(")
    check("_chat = null;" in forget and "NewFileAt.Clear();" in forget,
          "the job's chat and what it saw live for one job")
    dispatch = code(DISPATCHER)
    check(re.search(r"HeronRunGuard\.Arm\(app,\s*op,\s*HeronConversation\.ChatOf\(", dispatch) is not None,
          "the dispatcher arms the guard with the request's conversation")


def binding():
    print("\n2. the card's ambient need is bound only beside noGroupOpen, never on a read")
    text = code(EXECUTOR)
    raw = read(EXECUTOR) or ""
    check('const string CloseWithoutSavingNeed = "closeWithoutSaving";' in raw,
          "the add-in names the need closeWithoutSaving")
    at = text.find("if (name == CloseWithoutSavingNeed)")
    bound = text[at:at + 1500] if at >= 0 else ""
    check(re.search(r"if\s*\(\s*reading\s*\|\|\s*!DeclaresNeed\(needs,\s*NoGroupNeed\)\s*\)", bound) is not None
          and "bad_contract" in (raw[raw.find("if (name == CloseWithoutSavingNeed)"):][:1500]),
          "a read, or a card without noGroupOpen, is refused before anything runs")
    check("CloseAsk.Bind(globals.__heron)" in bound, "otherwise it is handed the add-in's ask, and nothing more")
    check(re.search(r"if\s*\(\s*ranOutside\s*\)\s*answer\s*=\s*CloseAfterTheRun\(\s*answer,", text) is not None
          and before(text, "answer = CloseAfterTheRun(answer,", "if (ranOutside) return OutsideVerdict("),
          "the close is decided after a clean run with no group open, before its own verdict is written")
    import heron_fragment
    check(heron_fragment.AMBIENT.get("closeWithoutSaving") == "Action<string>",
          "the brain knows it as the add-in's, never a value to ask the caller for")


def close():
    print("\n3. the close: refused, or asked in Revit's box, and only then done")
    text = code(CLOSE)
    raw = read(CLOSE) or ""
    after = body(text, "private static string CloseAfterTheRun(")
    check(before(after, "HeronCloseQuestion.Refusal(facts)", "AskToClose(")
          and before(after, "AskToClose(", ".Close(false)"),
          "every refusal comes before the box, and the box before the close")
    check(after.count(".Close(") == 1 and re.search(r"if\s*\(\s*!HeronCloseQuestion\.Closes\(answer\)\s*\)\s*return", after),
          "one close, reached only past the box's close link")
    check(after.count("FactsOf(") == 2 and before(after, "AskToClose(", "HeronCloseQuestion.Refusal(again)")
          and "now.Equals(model)" in after,
          "the model is asked again after the box - the same model, still allowed")
    check(before(after, "HeronRunPolicy.Withdrawn(", ".Close(false)"),
          "and the switches are read again before the close (Article 13)")
    check(before(after, ".Close(false)", "OpenAtPath(app, facts.Path) == null"),
          "the close is read back from what is open, never assumed")
    check(re.search(r"window\.Value\s*<=\s*TimeSpan\.Zero", after) is not None,
          "with no time left to answer, no box is shown and nothing is closed")
    ask = body(text, "private static string AskToClose(")
    check("RevitDispatcher.AwaitingCloseAnswer();" in ask and before(ask, "AwaitingCloseAnswer", "box.Show()"),
          "the dispatcher is told a person is asked before the box goes up")
    check(re.search(r"using\s*\(\s*HeronDialogWatch\.HeronAsks\(\)\s*\)\s*\{\s*result\s*=\s*box\.Show\(\);", ask) is not None,
          "the box is shown inside HeronAsks, so the job's dialog watch never answers it")
    check("BoxCloser.Start(HeronDeleteQuestion.CloseAfter(window)" in ask
          and "HeronCloseQuestion.IsTheBox(" in ask,
          "and with a closer armed for its own deadline, finding only its own box")
    check("box.DefaultButton = TaskDialogResult.CommandLink2;" in ask,
          "Keep it open is the default")
    check(re.search(r"TaskDialogResult\.CommandLink1\s*\?\s*\(HeronCloseQuestion\.Late\(", ask) is not None,
          "only the first link, in time, is a close")
    facts = body(text, "private static HeronCloseQuestion.Facts FactsOf(")
    check("HeronMadeModels.MadeHere(chat, facts.Path)" in facts and "active.Document.Equals(model)" in facts
          and "target.Equals(model)" in facts,
          "whether this chat made it, whether it is in front and whether Heron works in it are read from Revit")
    check("catch (Exception) { facts.InFront = true; }" in raw and "catch (Exception) { facts.HeronWorksIn = true; }" in raw,
          "a fact that cannot be read counts as the refused side")


def dispatcher():
    print("\n4. the dispatcher's wait, and the chat's lines")
    text = code(DISPATCHER)
    raw = read(DISPATCHER) or ""
    check("job.Person.CloseBoxUp();" in text and "\"awaiting_close_answer\"" in raw
          and "waiting == HeronPersonWait.Reply.CloseBox" in text and "AskedToClose" not in text,
          "a caller that stops waiting on the box is told nothing is closed now, and only while it is open")
    # ROW 5b-2376: it was told so after Close without saving was pressed too.
    ask = body(code(CLOSE), "private static string AskToClose(")
    shown = ask.find("result = box.Show();")
    told = ask.find("RevitDispatcher.ModellerAnswered(HeronCloseQuestion.Closes(answer));")
    check(0 <= shown < told, "the moment the box is gone the dispatcher is told what was pressed")
    import heron_failure
    check("awaiting_close_answer" in heron_failure._KNOWN,
          "and the failure table knows the code")
    import heron_write
    lines = heron_write.after_close({"close": {"closed": True, "said": "SAID"}})
    check(lines == ["", "SAID"], "revit_change prints the add-in's own sentence")
    check(heron_write.after_close({}) == [] and heron_write.after_close({"close": {}})[-1].startswith("NOTHING CLOSED"),
          "no close asked prints nothing; a close block with no words is NOT CLOSED")
    import heron_bridge_client as client
    check(client.close_sentence({"close": {"closed": False, "said": "x"}}) == "NOT CLOSED  x"
          and client.close_sentence({}) is None,
          "the command line says CLOSED or NOT CLOSED with the add-in's words")


def card():
    print("\n5. the card")
    import yaml
    data = yaml.safe_load(read(os.path.join(CARD, "fragment.yaml")) or "{}") or {}
    current = False
    try:
        sys.path.insert(0, os.path.join(ROOT, "brain"))
        import heron_fragment as _hf
        current = not _hf.load(CARD).proof_is_stale()   # with the contract when the proof covers it (row 5b-1153)
    except Exception:                                   # noqa: BLE001 - reads as not proven
        current = False
    check(data.get("heron-status") == "DRAFT" or (data.get("heron-status") == "PROVEN" and current),
          "it is DRAFT - nothing here has met a Revit - or PROVEN on a proof of this code")
    check(data.get("risk") == "ADMIN", "it is an Admin job, as the tool that made the model is")
    needs = {n.get("name"): n for n in (data.get("contract") or {}).get("needs") or []}
    check("noGroupOpen" in needs and needs.get("closeWithoutSaving", {}).get("source") == "ambient",
          "it declares noGroupOpen and the ambient closeWithoutSaving")
    snippet = NOTE_SUITE.code_only(read(os.path.join(CARD, "impl", "any", "fragment.cs")) or "")
    check(".Close(" not in snippet and "Save(" not in snippet and "Transaction" not in snippet,
          "the card itself closes, saves and opens nothing")
    check("closeWithoutSaving(wanted)" in snippet, "it hands the add-in the name the modeller gave")


def rule():
    print("\n6. the rule itself, built and run without Revit")
    tfm = NOTE_SUITE._tfm()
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
    dll = os.path.join(HOST, out_dir, "Heron.CloseQuestion.TestHost.dll")
    ran = subprocess.run(["dotnet", dll], stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    for line in (ran.stdout or b"").decode("utf-8", "replace").splitlines():
        print("  " + line)
    check(ran.returncode == 0, "the host's own checks pass (exit %d)" % ran.returncode)
    return 0


def main():
    guard()
    binding()
    close()
    dispatcher()
    card()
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
    print("PASS    a test model closes without saving only when this chat made it, it is not in")
    print("        front, and the modeller pressed Close without saving in Revit's box (D-230)")
    return 0


if __name__ == "__main__":
    sys.exit(main())
