#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   7
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Save before unproven tools - D-247 made D-121's saved-model rule a switch,
D-248 started it OFF, and D-250 took it out: no Settings row, no switch, and
no run of any tool waits for a saved model.

    python tests/test_save_before_unproven.py

WHY THIS EXISTS
---------------
The owner, 2026-12-20, after about ten Ctrl+S presses in one session to let
CREATE_MEP_RUNS and FIT_MEP_JOINTS run: "why i have to save again and again".
He chose a switch (D-247), then the same day "no need that one, make it
simpler" (D-248, OFF at every start). On 2026-12-21, told the switch now
mattered only to a try-once run, he asked for it gone: "so you can remove
that button also" (D-250). This test keeps it gone.

TWO HALVES
----------
  THE WIRING  read as TEXT: no switch in HeronPermissions, no Settings row or
              toggle command, AskRefusal never refuses an unsaved model and
              still logs one, and the refusal's words are gone from the add-in.
  THE PYTHON  RUN here: the chat's verdict line carries no unsaved sentence,
              and an older add-in's refusal is still read, and says to update.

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

    section("1. No switch is held for it any more (D-250)")
    check("_needsSavedModel" not in perms and "NeedsSavedModel" not in perms,
          "HeronPermissions holds no NeedsSavedModel switch")
    check("needsSavedModel" not in config.lower() and "savebeforeunproven" not in config.lower(),
          "HeronConfig declares no key for it")
    check("NeedsSavedModel" not in commands + bridge + executor,
          "nothing in the add-in or the bridge reads or sets it")

    section("2. AskRefusal never refuses an unsaved model, and still logs one")
    refusal = body_of(executor, "private static string AskRefusal(")
    check("private static string AskRefusal(string request, UIApplication app, Document target)"
          in executor, "AskRefusal hands back nothing but its refusal")
    check("ask_needs_saved_model" not in refusal, "no saved-model refusal")
    check("ask_needs_change_path" in refusal and "ask_needs_model_in_front" in refusal,
          "the change-path and model-in-front refusals stand")
    check("IsModified" in refusal and "HeronApplication.Log(" in refusal,
          "an unsaved model is still read, and only written in Heron's log")

    section("3. Nothing is added to the reply, and the refusal's words are gone")
    check("unsavedNote" not in executor and "WithUnsavedModel" not in executor,
          "Run carries no unsaved-model sentence")
    check("UnsavedRunNote" not in question and "UnsavedRefusal(" not in question,
          "HeronKeepQuestion has neither the sentence nor the refusal")

    section("4. Settings has no row for it, and no toggle command")
    check("Save before unproven tools\"," not in commands and 'Name = "Save before unproven tools"' not in commands,
          "no Settings row named Save before unproven tools")
    check("SaveFirstToggleCommand" not in commands, "and no toggle command")

    section("5. The chat's verdict line carries no unsaved sentence")
    kept = {"verdict": "'X' was KEPT.", "verdictKind": "kept", "unsavedSays": "an old add-in's line"}
    line = RECORDS.verdict_line(kept, _Batch())
    check(line is not None and "an old add-in's line" not in line,
          "a reply from an older add-in that still sends one is not repeated")
    words = FAILURE._KNOWN.get("ask_needs_saved_model") or ()
    check(any("before D-250" in str(w) for w in words) and any("reinstall" in str(w) for w in words),
          "an older add-in's refusal is still read, and says to reinstall the add-in")

    print("")
    if FAILURES:
        print("%d FAILED" % len(FAILURES))
        return 1
    print("all passed")
    return 0


if __name__ == "__main__":
    sys.exit(main())
