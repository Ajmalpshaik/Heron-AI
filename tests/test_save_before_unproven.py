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
waits for a saved model, made a switch in Heron's Settings - and since D-248
OFF at every Revit start, with nothing said when a run goes ahead unsaved.

    python tests/test_save_before_unproven.py

WHY THIS EXISTS
---------------
The owner, 2026-12-20, after about ten Ctrl+S presses in one session to let
CREATE_MEP_RUNS and FIT_MEP_JOINTS run: "why i have to save again and again".
He chose a switch, held in Revit's memory and ON whenever Revit starts, like
Ask to Delete (D-197). The same day, still saving, he asked for it gone:
"no need that one, make it simpler" - so D-248 starts it OFF, says nothing
when a run goes ahead unsaved, and the toggle asks no question either way.

TWO HALVES
----------
  THE WIRING  read as TEXT: the switch is held in memory and starts OFF, no
              file key or request field can set it, AskRefusal refuses an
              unsaved model only while it is on, nothing is added to the reply,
              Settings has the row, and the toggle flips it unasked.
  THE PYTHON  RUN here: the chat's verdict line carries no unsaved sentence,
              and the refusal's words name the switch.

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

    section("1. The switch is held in memory, OFF when Revit starts (D-248), and set by nothing on the wire")
    check(re.search(r"private static bool _needsSavedModel = false;", perms) is not None,
          "HeronPermissions holds _needsSavedModel, and it starts false (off at every Revit start)")
    getter = re.search(r"public static bool NeedsSavedModel\(\)\s*\{(.*?)\}", perms, re.S)
    check(getter is not None and "HeronConfig" not in getter.group(1),
          "NeedsSavedModel reads the field, never heron.config")
    check("needsSavedModel" not in config.lower() and "savebeforeunproven" not in config.lower(),
          "HeronConfig declares no key for it, so no file can set it")
    sets = re.findall(r"SetNeedsSavedModel\(", commands + bridge + executor)
    check(len(sets) == 1, "SetNeedsSavedModel is called once, from the Settings toggle (found %d)" % len(sets))
    check("NeedsSavedModel" not in bridge, "the bridge neither reads nor sets it")
    check('"needsSavedModel"' not in executor and '"saveBeforeUnproven"' not in executor,
          "no request field is read for it")

    section("2. AskRefusal refuses an unsaved model ONLY while the switch is on")
    refusal = body_of(executor, "private static string AskRefusal(")
    check("private static string AskRefusal(string request, UIApplication app, Document target)"
          in executor, "AskRefusal hands back nothing but its refusal")
    off = refusal.find("&& !HeronPermissions.NeedsSavedModel())")
    refused = refusal.find('Json.Error("ask_needs_saved_model"')
    check(0 <= off < refused, "the switch is read before the saved-model refusal")
    check("else if (string.IsNullOrEmpty(path) || unsaved)" in refusal,
          "with the switch on, an unsaved or never-saved model is still refused")
    skip = refusal[off:refusal.find("else if (string.IsNullOrEmpty(path) || unsaved)")]
    check("HeronApplication.Log(" in skip and "return" not in skip,
          "off, it logs and refuses nothing")
    check(refusal.find("ask_needs_model_in_front") < off,
          "the model-in-front rule is still checked first, whatever the switch")
    check(refusal.count("HeronPermissions.NeedsSavedModel()") == 1
          and executor.count("HeronPermissions.NeedsSavedModel()") == 1,
          "the executor reads the switch in one place only")

    section("3. Nothing is added to the reply for an unsaved model (D-248)")
    check("unsavedNote" not in executor and "WithUnsavedModel" not in executor,
          "Run carries no unsaved-model sentence")
    check("UnsavedRunNote" not in question, "and the sentence is gone")
    unsaved = body_of(question, "internal static string UnsavedRefusal(")
    check("Save before unproven tools" in unsaved and "Save the model, then ask again" in unsaved,
          "the refusal, switch on, still says save first, and names the switch")
    check("until Revit restarts" not in unsaved,
          "and no longer says off lasts until a restart - off is where it starts")

    section("4. Settings has the row, and the toggle flips it with no question")
    check('Name = "Save before unproven tools",' in commands, "a Settings row named Save before unproven tools")
    check("Toggle = () => Run(new SaveFirstToggleCommand())," in commands, "running its own command")
    start = commands.find("public sealed class SaveFirstToggleCommand")
    cmd = commands[start:commands.find("/// <summary>", start)]
    check("SetNeedsSavedModel(!HeronPermissions.NeedsSavedModel())" in cmd, "it flips the switch")
    check("HeronSwitchWindow.Ask(" not in cmd and "TaskDialog" not in cmd,
          "and asks nothing either way")

    section("5. The chat's verdict line carries no unsaved sentence")
    kept = {"verdict": "'X' was KEPT.", "verdictKind": "kept", "unsavedSays": "an old add-in's line"}
    line = RECORDS.verdict_line(kept, _Batch())
    check(line is not None and "an old add-in's line" not in line,
          "a reply from an older add-in that still sends one is not repeated")
    words = FAILURE._KNOWN.get("ask_needs_saved_model") or ()
    check(any("Save before unproven tools" in str(w) for w in words),
          "the chat's refusal words name the switch")
    check(any("off at every Revit start" in str(w) for w in words),
          "and say it is off at every Revit start")

    print("")
    if FAILURES:
        print("%d FAILED" % len(FAILURES))
        return 1
    print("all passed")
    return 0


if __name__ == "__main__":
    sys.exit(main())
