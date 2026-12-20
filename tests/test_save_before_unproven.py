#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   7
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Save before unproven tools - D-247: D-121's rule that an unproven tool's run
waits for a saved model, made a switch in Heron's Settings, on at every Revit
start.

    python tests/test_save_before_unproven.py

WHY THIS EXISTS
---------------
The owner, 2026-12-20, after about ten Ctrl+S presses in one session to let
CREATE_MEP_RUNS and FIT_MEP_JOINTS run: "why i have to save again and again".
He chose a switch, held in Revit's memory and ON whenever Revit starts, like
Ask to Delete (D-197).

TWO HALVES
----------
  THE WIRING  read as TEXT: the switch is held in memory and starts ON, no file
              key or request field can set it, AskRefusal skips the saved-model
              refusal only when it is off and hands back a sentence, Run puts
              that sentence on the reply, Settings has the row, and the toggle
              asks only on the way off.
  THE PYTHON  RUN here: the chat's verdict line carries the sentence once, in
              front of the verdict, and the refusal's words name the switch.

None of it proves Revit then does what it is told. The PR says what the PC owes.
"""

import io
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(ROOT, "mcp", "client"))
sys.path.insert(0, os.path.join(ROOT, "mcp", "server"))

import heron_run_records as RECORDS                               # noqa: E402
import heron_failure as FAILURE                                   # noqa: E402

ADDIN = os.path.join(ROOT, "revit", "Heron.Revit.Addin")
PERMS = os.path.join(ROOT, "platform", "Heron.Core", "HeronPermissions.cs")
CONFIG = os.path.join(ROOT, "platform", "Heron.Core", "HeronConfig.cs")
EXECUTOR = os.path.join(ADDIN, "RevitFragment.cs")
QUESTION = os.path.join(ADDIN, "HeronKeepQuestion.cs")
COMMANDS = os.path.join(ADDIN, "Commands.cs")
BRIDGE = os.path.join(ROOT, "revit", "Heron.Bridge", "BridgeServer.cs")

FAILURES = []


def check(condition, what):
    print("  %-5s %s" % ("ok" if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def read(path):
    with io.open(path, "r", encoding="utf-8") as fh:
        return fh.read()


def section(title):
    print("")
    print(title)


def body_of(text, signature):
    start = text.find(signature)
    if start < 0:
        return ""
    depth, i, opened = 0, text.find("{", start), False
    while i < len(text):
        if text[i] == "{":
            depth += 1
            opened = True
        elif text[i] == "}":
            depth -= 1
            if opened and depth == 0:
                return text[start:i + 1]
        i += 1
    return text[start:]


class _Batch(object):
    def whole_kept(self):
        return True


def main():
    perms = read(PERMS)
    config = read(CONFIG)
    executor = read(EXECUTOR)
    question = read(QUESTION)
    commands = read(COMMANDS)
    bridge = read(BRIDGE)

    section("1. The switch is held in memory, ON when Revit starts, and set by nothing on the wire")
    check(re.search(r"private static bool _needsSavedModel = true;", perms) is not None,
          "HeronPermissions holds _needsSavedModel, and it starts true (on at every Revit start)")
    getter = re.search(r"public static bool NeedsSavedModel\(\)\s*\{(.*?)\}", perms, re.S)
    check(getter is not None and "HeronConfig" not in getter.group(1),
          "NeedsSavedModel reads the field, never heron.config")
    check("needsSavedModel" not in config.lower() and "savebeforeunproven" not in config.lower(),
          "HeronConfig declares no key for it, so no file can turn the check off")
    sets = re.findall(r"SetNeedsSavedModel\(", commands + bridge + executor)
    check(len(sets) == 1, "SetNeedsSavedModel is called once, from the Settings toggle (found %d)" % len(sets))
    check("NeedsSavedModel" not in bridge, "the bridge neither reads nor sets it")
    check('"needsSavedModel"' not in executor and '"saveBeforeUnproven"' not in executor,
          "no request field is read for it")

    section("2. AskRefusal skips D-121's refusal ONLY when the switch is off")
    refusal = body_of(executor, "private static string AskRefusal(")
    check("out string unsavedNote" in refusal and "unsavedNote = null;" in refusal,
          "AskRefusal hands back a sentence, null unless it is needed")
    off = refusal.find("&& !HeronPermissions.NeedsSavedModel())")
    refused = refusal.find('Json.Error("ask_needs_saved_model"')
    check(0 <= off < refused, "the switch is read before the saved-model refusal")
    check("else if (string.IsNullOrEmpty(path) || unsaved)" in refusal,
          "with the switch on, an unsaved or never-saved model is still refused")
    skip = refusal[off:refusal.find("else if (string.IsNullOrEmpty(path) || unsaved)")]
    check("unsavedNote = HeronKeepQuestion.UnsavedRunNote(" in skip and "return" not in skip,
          "off, it sets the sentence and refuses nothing")
    check(refusal.find("ask_needs_model_in_front") < off,
          "the model-in-front rule is still checked first, whatever the switch")
    check(refusal.count("HeronPermissions.NeedsSavedModel()") == 1
          and executor.count("HeronPermissions.NeedsSavedModel()") == 1,
          "the executor reads the switch in one place only")

    section("3. Run carries the sentence onto the reply")
    check("AskRefusal(request, app, target, out unsavedNote)" in executor,
          "Run passes the sentence out of AskRefusal")
    check("if (unsavedNote != null) verdict = WithUnsavedModel(verdict, unsavedNote);" in executor,
          "and puts it on the verdict")
    at = executor.find("private static string WithUnsavedModel(")
    with_unsaved = executor[at:executor.find("/// <summary>", at)] if at >= 0 else ""
    check('Json.Bool("unsavedModel", true)' in with_unsaved and 'Json.Str("unsavedSays", said)' in with_unsaved,
          "as unsavedModel true and unsavedSays")
    note = body_of(question, "internal static string UnsavedRunNote(")
    check("Save before unproven tools" in note and "work since the last save is lost" in note,
          "the sentence names the switch and the cost")
    unsaved = body_of(question, "internal static string UnsavedRefusal(")
    check("Save before unproven tools" in unsaved and "Save the model, then ask again" in unsaved,
          "the refusal, switch on, still says save first, and names the switch")

    section("4. Settings has the row, and the toggle asks on the way OFF only")
    check('Name = "Save before unproven tools",' in commands, "a Settings row named Save before unproven tools")
    check("Toggle = () => Run(new SaveFirstToggleCommand())," in commands, "running its own command")
    start = commands.find("public sealed class SaveFirstToggleCommand")
    cmd = commands[start:commands.find("private static HeronSwitchQuestion Question()", start)]
    check("if (needs)" in cmd and "HeronSwitchWindow.Ask(" in cmd,
          "the question is asked only while it is on")
    check("SetNeedsSavedModel(!needs)" in cmd, "and flips the switch after")
    whole = commands[start:commands.find("public sealed class SettingsCommand")]
    check("ask.DefaultButton = TaskDialogResult.CommandLink2;" in whole,
          "the plain fallback's Enter lands on Keep the save check")
    check("work since your last save is lost" in whole, "the question names the cost")

    section("5. The chat's verdict line says it once, in front")
    said = "\"Test\" had unsaved changes when this unproven tool ran."
    kept = {"verdict": "'X' was KEPT.", "verdictKind": "kept", "unsavedSays": said}
    line = RECORDS.verdict_line(kept, _Batch())
    check(line is not None and line.startswith(said), "the kept verdict starts with the sentence")
    check(line is not None and line.count(said) == 1, "and says it once")
    plain = RECORDS.verdict_line({"verdict": "'X' was KEPT.", "verdictKind": "kept"}, _Batch())
    check(plain is not None and "unsaved" not in plain, "a reply without it is as it was")
    words = FAILURE._KNOWN.get("ask_needs_saved_model") or ()
    check(any("Save before unproven tools" in str(w) for w in words),
          "the chat's refusal words name the switch")

    print("")
    if FAILURES:
        print("%d FAILED" % len(FAILURES))
        return 1
    print("all passed")
    return 0


if __name__ == "__main__":
    sys.exit(main())
