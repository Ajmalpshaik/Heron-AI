#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   18
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  platform
# See docs/29-metadata-standard.md

"""
No question for a Heron tool that only reads. Everything else is asked as usual.

Claude Code runs this before a Heron tool is called, from the plugin's
hooks/hooks.json (D-210 item 4: allow rules cover tools that only read). A
plugin cannot ship a permission rule, so this answers for the tool instead.

WHAT IT MAY SAY is one thing: allow, for a tool whose exact name is in
read-only-tools.json beside it. That list is written by tools/build-plugin.py
from the safety label the server itself serves, never typed.

WHAT IT DOES WITH ANYTHING ELSE is print nothing and end with 0. Claude Code
reads that as no decision and asks the modeller, exactly as it does without
this file. So a tool that changes the model, a tool it does not know, a list
that is missing or damaged, and a fault in here all end in the same place: the
question. It never says deny either - a rule of the modeller's or of his
office's that denies or asks still wins over an allow from here.

It reads one small file and prints one line. It writes nothing, sends nothing,
and never looks at what the tool was asked to do.
"""

import json
import os
import sys

LIST = "read-only-tools.json"
REASON = "This Heron tool only reads: the call does not change the model."


def allowed(payload, listed):
    """True only for a call, before it runs, of a tool named exactly in `listed`."""
    if not isinstance(payload, dict) or not isinstance(listed, dict):
        return False
    if payload.get("hook_event_name") != "PreToolUse":
        return False
    names = listed.get("tools")
    if not isinstance(names, list):
        return False
    name = payload.get("tool_name")
    return isinstance(name, str) and name != "" and name in names


def main():
    try:
        # BYTES, READ AS UTF-8: on Windows a piped stdin is decoded in the ANSI
        # code page, and a request in Arabic would fail there and be asked.
        payload = json.loads(sys.stdin.buffer.read().decode("utf-8"))
        here = os.path.dirname(os.path.abspath(__file__))
        with open(os.path.join(here, LIST), "rb") as handle:
            listed = json.loads(handle.read().decode("utf-8"))
        if allowed(payload, listed):
            sys.stdout.write(json.dumps({"hookSpecificOutput": {
                "hookEventName": "PreToolUse",
                "permissionDecision": "allow",
                "permissionDecisionReason": REASON}}))
    except Exception:                                # noqa: BLE001 - silence is "ask"
        pass
    return 0


if __name__ == "__main__":
    sys.exit(main())
