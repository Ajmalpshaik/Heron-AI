#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   6
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
Remember my switches - D-253: off for everybody until they turn it on in
Heron's Settings, and given back only by the modeller's own press of the Heron
button on the ribbon.

    python tests/test_switch_memory.py

HOW IT RUNS WITHOUT REVIT
-------------------------
tests/Heron.SwitchMemory.TestHost is built and RUN, and ONE PROCESS IS ONE
REVIT: "off when Revit starts" is a fresh process, not a reset. Every file is in
a temporary folder made here; nothing reads the signed-in user's own.

On Windows every case runs twice: with the seal Heron uses - Windows' own, for
this user - and with a stand-in that makes the same promises. Off Windows only
the stand-in can run, and the suite says so: the rules are then checked and the
real seal is NOT RUN. A file made by ANOTHER Windows user is never really made:
this suite has one user, so that refusal is checked by its name alone.

Sections 6 to 8 read the C# and the Python as text: who may bring switches back,
what no settings file and no chat can do, and what each sentence says.

Exits 3 - NOT RUN, never a pass - with no .NET here.
"""

from __future__ import annotations

import io
import os
import re
import shutil
import subprocess
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
HOST = os.path.join(ROOT, "tests", "Heron.SwitchMemory.TestHost")
ADDIN = os.path.join(ROOT, "revit", "Heron.Revit.Addin")
CORE = os.path.join(ROOT, "platform", "Heron.Core")
COULD_NOT_RUN = 3

sys.path.insert(0, os.path.join(ROOT, "tests"))
import test_kernel as KERNEL  # noqa: E402  - the one rule for which .NET to build for

START = "changes=off admin=off publish=off askToDelete=on"
ALL = "changes=on admin=on publish=on askToDelete=off"
FAILURES = []


def check(condition, what):
    print(("  ok    " if condition else "  FAIL  ") + what)
    if not condition:
        FAILURES.append(what)


def section(title):
    print("")
    print(title)


def read(path):
    with io.open(path, encoding="utf-8") as handle:
        return handle.read()


def build():
    """The host's dll, None when no .NET can build and run it, or a failure's text."""
    tfm = KERNEL._tfm()
    if tfm is None:
        return None, None
    out = "bin/x64/Debug-%s/" % tfm
    made = subprocess.run(["dotnet", "build", HOST, "-p:RevitVersion=2024",
                           "-p:HeronTfm=%s" % tfm, "-p:OutputPath=%s" % out],
                          stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    dll = os.path.join(HOST, out, "Heron.SwitchMemory.TestHost.dll")
    if made.returncode != 0 or not os.path.exists(dll):
        return None, (made.stdout or b"").decode("utf-8", "replace")
    return dll, None


class Pc(object):
    """One user's PC: a folder of its own, and Revits started on it."""

    def __init__(self, dll, seal):
        self.dll, self.seal = dll, seal
        self.home = tempfile.mkdtemp(prefix="heron-switches-")
        self.file = os.path.join(self.home, "state", "heron-switches.sealed")

    def start(self, *steps, **more):
        """A Revit still running: many of them can be."""
        return subprocess.Popen(["dotnet", self.dll, self.seal, more.get("file", self.file)]
                                + list(steps), stdout=subprocess.PIPE, stderr=subprocess.STDOUT)

    def revit(self, *steps, **more):
        """One Revit from start to end: what it answered to each step."""
        said = self.start(*steps, **more).communicate()[0].decode("utf-8", "replace")
        answers = [line.split(" | ", 1)[-1].strip() for line in said.splitlines() if " | " in line]
        if len(answers) != len(steps):
            answers += ["(no answer) " + said.strip()[-300:]] * (len(steps) - len(answers))
        return answers

    def done(self):
        shutil.rmtree(self.home, ignore_errors=True)


def on_a_pc(dll, seal, name, case):
    pc = Pc(dll, seal)
    try:
        case(pc, "[%s seal] " % ("Windows" if seal == "windows" else "stand-in"))
    except Exception as why:                                # noqa: BLE001 - one clean failure
        check(False, "%s ran to its end: %r" % (name, why))
    finally:
        pc.done()


def off_by_default(pc, seal):
    held, saved, back, after, folder = pc.revit("held", "saved", "connect", "held", "folder")
    check(held == START and saved == "Nothing",
          seal + "a Revit that starts holds all three off and Ask to Delete on, and nothing is saved")
    check(back == "- | -" and after == START and folder == "none",
          seal + "pressing Heron then brings nothing back, says nothing, and makes no folder")
    presses = pc.revit("press:changes+,admin+", "held", "exists")
    check(presses == ["-", "changes=on admin=on publish=off askToDelete=on", "no"],
          seal + "and with the row off, turning switches on saves nothing")
    check(pc.revit("connect", "held") == ["- | -", START],
          seal + "so the next Revit has them off again after the press - as it always was")


def saved_and_back(pc, seal):
    first = pc.revit("press:changes+,admin+", "remember:on", "saved", "press:publish+",
                     "press:delete-", "saved")
    check(first[1] == "-" and first[2] == "Kept changes=on admin=on publish=off askToDelete=on",
          seal + "turning the row on saves the four as they are at that moment")
    check(first[5] == "Kept " + ALL, seal + "and every press after it is saved")
    raw = io.open(pc.file, "rb").read()
    check(b"changes" not in raw and b"admin" not in raw and b"heron-switches" not in raw,
          seal + "the file holds no word anybody could edit")
    next_one = pc.revit("held", "connect", "held", "connect", "held")
    check(next_one[0] == START, seal + "the next Revit still STARTS with them off and Ask to Delete on")
    check(next_one[2] == ALL, seal + "and the press on the ribbon gives all four back")
    check("Turned on, as you left them: Changes, Admin and Publish." in next_one[1]
          and "Ask to Delete is off, as you left it" in next_one[1] and next_one[1].endswith("| -"),
          seal + "saying which: " + next_one[1])
    check(next_one[3] == "- | -" and next_one[4] == ALL,
          seal + "a second press in the same Revit moves nothing and says nothing")
    pc.revit("connect", "press:admin-")
    check(pc.revit("connect", "held")[1] == "changes=on admin=off publish=on askToDelete=off",
          seal + "a switch turned OFF is remembered off")


def his_press_stands(pc, seal):
    pc.revit("press:changes+,admin+,publish+", "remember:on")
    said = pc.revit("press:changes+", "press:changes-", "saved", "connect", "held")
    check(said[2] == "Kept changes=off admin=on publish=on askToDelete=on",
          seal + "a press BEFORE connecting saves that switch and leaves the other three saved")
    check(said[4] == "changes=off admin=on publish=on askToDelete=on",
          seal + "and what was pressed in this Revit is not overwritten by what was saved")


def refused(pc, seal):
    """Each file that must not be used: nothing comes on, and it is said once."""
    for how, step, state in (
            ("a changed byte", "break:byte", "Damaged"),
            ("half a file", "break:short", "Damaged"),
            ("an empty file", "break:empty", "Damaged"),
            ("plain words in its place", "break:words", "Damaged"),
            ("a file sealed for another purpose", "forge:purpose", "Damaged"),
            ("a file whose heading is another file's", "forge:heading=heron-something", "Damaged"),
            ("a switch that is neither on nor off", "forge:admin=yes", "Damaged"),
            ("a line too many", "forge:extra", "Damaged"),
            ("a file saved on another PC", "forge:pc=ANOTHER-PC", "Elsewhere"),
            ("a file saved for another user", "forge:user=OTHER\\someone", "Elsewhere"),
            ("a file of another version", "forge:version=2", "OtherVersion"),
            ("a file of an older version", "forge:version=0", "OtherVersion")):
        pc.revit("press:changes+,admin+,publish+,delete-", "remember:on")
        pc.revit(step)
        look, back, held = pc.revit("saved", "connect", "held")
        said, problem = (back.split(" | ") + [""])[:2]
        check(look == state and held == START and said == "-"
              and "it turned nothing on" in problem and problem.count(".") >= 3,
              seal + "%s brings nothing back and says so (%s)" % (how, look))
        if state == "OtherVersion":
            check(pc.revit("exists", "connect", "connect")[0::2] == ["yes", "- | -"],
                  seal + "  and it is left for the Heron that wrote it, told once in a Revit")
        else:
            check(pc.revit("exists", "connect") == ["no", "- | -"],
                  seal + "  and it is gone, so the next Revit does not say it again")

    pc.revit("press:changes+,admin+", "remember:on")
    other = os.path.join(pc.home, "elsewhere", "heron-switches.sealed")
    os.makedirs(os.path.dirname(other))
    shutil.copy(pc.file, other)
    look, held = pc.revit("saved", "connect", "held", file=other)[0::2]
    check(look == "Elsewhere" and held == START,
          seal + "a good file copied to another place is not used there")
    back = pc.revit("locked:connect", "held", "connect", "held")
    check(back[1] == START and "Windows would not let Heron read" in back[0]
          and back[3] == "changes=on admin=on publish=off askToDelete=on",
          seal + "a file another program holds open is not called bad: the next press uses it")


def the_ceiling_wins(pc, seal):
    pc.revit("press:changes+,admin+,publish+", "remember:on")
    said = pc.revit("ceiling:a", "connect", "held", "saved", "ceiling:", "held")
    check(said[2] == "changes=on admin=off publish=on askToDelete=on"
          and "Admin stays off: held off on this PC by a Windows policy" in said[1]
          and "Changes and Publish" in said[1],
          seal + "a switch the PC's administrator holds off does not come back, by name")
    check(said[3] == "Kept changes=on admin=off publish=on askToDelete=on" and said[5] == said[2],
          seal + "it is saved off from then on, so lifting the policy turns nothing on (D-166)")
    check(pc.revit("connect", "held")[1] == said[2], seal + "in the next Revit too")
    pc.revit("press:changes+,admin+,publish+")
    check(pc.revit("ceiling:cap", "connect", "held")[2] == START,
          seal + "all three held off: none comes back")


def switched_off(pc, seal):
    pc.revit("press:changes+,admin+", "remember:on")
    off = pc.revit("connect", "remember:off", "exists", "held", "folder", "press:publish+", "exists")
    check(off[1] == "-" and off[2] == "no" and off[4] == "",
          seal + "turning the row off removes the file at once, and leaves nothing beside it")
    check(off[3] == "changes=on admin=on publish=off askToDelete=on",
          seal + "it does not turn off what is on in this Revit")
    check(off[6] == "no", seal + "and the next press does not bring the file back")
    check(pc.revit("connect", "held") == ["- | -", START], seal + "the next Revit is as before")


def two_revits(pc, seal):
    pc.revit("press:changes+", "remember:on")
    one, two = pc.start("connect", "many:60"), pc.start("connect", "many:60")
    reader = pc.start("watch:2500")
    said = [p.communicate()[0].decode("utf-8", "replace").strip() for p in (one, two, reader)]
    check("problems 0" in said[0] and "problems 0" in said[1] and "never half" in said[2],
          seal + "two Revits saving at once: every press saved, and a reader never sees half a file: %s"
          % " / ".join(s.splitlines()[-1] for s in said))
    check(pc.revit("saved")[0].startswith("Kept changes=on")
          and pc.revit("folder") == ["heron-switches.sealed"],
          seal + "what is left is one whole file and nothing half-made")
    pc.revit("press:admin+")
    pc.revit("press:admin+", "press:admin-")
    first = pc.revit("saved")[0]
    pc.revit("press:admin+")
    check((first, pc.revit("saved")[0]) == ("Kept changes=on admin=off publish=off askToDelete=on",
                                            "Kept changes=on admin=on publish=off askToDelete=on"),
          seal + "the last press wins")
    check(pc.revit("read:press/publish+", "saved") == ["- | read whole",
                                                       "Kept changes=on admin=on publish=on askToDelete=on"],
          seal + "one Revit saves while another is half through reading, and that one still reads the old file whole")
    writer = pc.start("connect", "many:80")
    check(pc.revit("remember:off") == ["-"], seal + "one Revit turns the row off while the other is saving")
    writer.communicate()
    check(pc.revit("saved") == ["Nothing"],
          seal + "and the other does not write the file back")
    pc.revit("press:changes+", "remember:on")
    check(pc.revit("between", "saved") == ["- | -", "Kept changes=on admin=on publish=on askToDelete=on"],
          seal + "two Revits save two switches at the same moment, and both are kept: they take turns")


CASES = (("1. Off for everybody until they turn it on", off_by_default),
         ("2. Saved at each press, given back by the press on the ribbon", saved_and_back),
         ("3. A press in this Revit stands", his_press_stands),
         ("4. A file that must not be used turns nothing on", refused),
         ("5. The administrator's policy wins, the row's OFF forgets, and two Revits", the_ceiling_wins),
         (None, switched_off),
         (None, two_revits))


def body(text, start):
    """From `start` to the end of its own braces."""
    at = text.find(start)
    if at < 0:
        return ""
    depth, i = 0, text.find("{", at)
    for j in range(i, len(text)):
        depth += {"{": 1, "}": -1}.get(text[j], 0)
        if depth == 0:
            return text[at:j + 1]
    return ""


def code(text):
    """The C# with its comments taken out."""
    return re.sub(r"//[^\n]*", "", text)


def sources(root, suffix):
    for folder, _, names in os.walk(root):
        if os.sep + "obj" in folder or os.sep + "bin" in folder:
            continue
        for name in names:
            if name.endswith(suffix):
                yield os.path.join(folder, name)


def who_may():
    section("6. One caller, and it is the modeller's press on the ribbon")
    calls = []
    for root in ("revit", "platform"):
        for path in sources(os.path.join(ROOT, root), ".cs"):
            text = code(read(path))
            calls += [os.path.basename(path)] * len(re.findall(r"HeronRemember\.BringBack\(", text))
    check(calls == ["Commands.cs"], "HeronRemember.BringBack is called from one place: %s" % calls)
    commands = code(read(os.path.join(ADDIN, "Commands.cs")))
    connect = body(commands, "public sealed class ConnectCommand")
    check("HeronRemember.BringBack(" in connect, "and that place is ConnectCommand, the ribbon's Heron button")
    toggle = connect.find('HeronBridgeToggle.Toggle("the ribbon");')
    asked = connect.find("HeronRemember.BringBack(")
    guard = connect.rfind("if (", 0, asked)
    condition = connect[guard:connect.find(")\n", guard) + 1] if guard >= 0 else ""
    check(0 <= toggle < asked, "after the bridge has started, never before")
    check("!wasRunning" in condition and "bridge.IsRunning" in condition and "commandData != null" in condition,
          "only when that press CONNECTED, and only when Revit ran it from the ribbon: %s"
          % (condition or "no condition"))
    check("BringBack" not in body(commands, "internal static class HeronBridgeToggle")
          and "BringBack" not in body(commands, "public sealed class StatusCommand"),
          "connecting from Bridge Status brings nothing back")
    app = code(read(os.path.join(ADDIN, "HeronApplication.cs")))
    check("BringBack" not in app and "HeronSwitchMemory" not in app,
          "and Revit's start, bridge.autoConnect with it, cannot: HeronApplication never asks")
    named = sorted(set(os.path.basename(p) for p in sources(os.path.join(ROOT, "revit"), ".cs")
                       if re.search(r"HeronSwitchMemory|RememberedSwitches|heron-switches", code(read(p)))))
    check(named == ["Commands.cs"], "no other file under revit/ names the memory or its file: %s" % named)


def what_cannot():
    section("7. No settings file, no request and no Python can do it")
    config = read(os.path.join(CORE, "HeronConfig.cs"))
    check("remember" not in config.lower(), "HeronConfig declares no key for it")
    memory = code(read(os.path.join(CORE, "HeronSwitchMemory.cs")))
    check("HeronConfig" not in memory and "Json" not in memory,
          "the memory reads no settings file and no request")
    paths = body(read(os.path.join(CORE, "HeronPaths.cs")), "public static string RememberedSwitches")
    check("Path.Combine(Derived," in paths and "Ensure(" not in paths,
          "its file is on this PC only, never in the roaming folder, and asking for its name makes nothing")
    reach = []
    for root in ("mcp", "brain", "tools"):
        for path in sources(os.path.join(ROOT, root), ".py"):
            if re.search(r"heron-switches|HeronSwitchMemory|RememberedSwitches|CryptUnprotectData|CryptProtectData",
                         read(path)):
                reach.append(os.path.relpath(path, ROOT))
    check(not reach, "no Python of Heron's names the file, the class or Windows' seal: %s" % (reach or "none"))
    permissions = read(os.path.join(CORE, "HeronPermissions.cs"))
    check("Remember my switches" not in body(permissions, "public static string Explain(HeronRisk risk, HeronSwitches switches)")
          and "no file, setting or request turns it on" in permissions,
          "and a refusal still sends the chat to Heron's Settings, with no word of a file")


def what_is_said():
    section("8. The row, its question, and sentences that are true both ways")
    commands = read(os.path.join(ADDIN, "Commands.cs"))
    settings = body(commands, "public sealed class SettingsCommand")
    names = re.findall(r'Name = "([^"]+)"', settings)
    check(names == ["Changes", "Admin", "Publish", "Ask to Keep", "Ask to Delete", "Companion",
                    "Remember my switches"],
          "Settings keeps its six rows, in their order, and adds the seventh: %s" % names)
    ask = body(commands, "public sealed class RememberToggleCommand")
    check("HeronSwitchWindow.Ask(" in ask and "if (!answer.HasValue)" in ask,
          "turning it on asks first, and a window that could not be drawn is no answer")
    check("ask.DefaultButton = TaskDialogResult.CommandLink2;" in ask,
          "the plain question's Enter lands on the safe side")
    run = body(settings, "private static string Run(IExternalCommand command)")
    check("HeronPermissions.Remembered()" in run and "HeronRemember.Changed(" in run,
          "every press in Settings is saved from the one place that runs them")
    window = read(os.path.join(ADDIN, "HeronSettingsWindow.cs"))
    check("Autodesk" not in window and "HeronSwitchMemory" not in window,
          "the window itself touches no Revit API and no file")
    remember = body(commands, "internal static class HeronRemember")
    fixed = [s for s in re.findall(r'"([^"\n]*)"', code(commands.replace(remember, "")) + code(window))
             if re.search(r"(off|on) again (every time|whenever) Revit starts|All three are off", s)]
    check(not fixed, "no sentence says a switch goes back at each start without asking the row first: %s"
          % (fixed or "none"))
    said = [body(remember, "internal static string %s()" % name) for name in ("StaysOn", "StaysOff", "Note")]
    check(all("IsOn()" in one and "ribbon button" in one for one in said),
          "the sentences about the next start are asked of the row, and name the ribbon button")


def main():
    dll, broke = build()
    if broke:
        print("FAILED - the test host did not build.")
        print("\n".join("    " + line for line in broke.splitlines()[-25:]))
        return 1
    if dll is None:
        print("COULD NOT RUN - no .NET here can build and run the host. Exit 3 is NOT a pass.")
        return COULD_NOT_RUN

    seals = ["windows", "test"] if os.name == "nt" else ["test"]
    for title, case in CASES:
        if title:
            section(title)
        for seal in seals:
            on_a_pc(dll, seal, case.__name__, case)
    if os.name != "nt":
        print("")
        print("  NOT RUN  Windows' own seal - this is not Windows. The rules above ran on a stand-in.")

    who_may()
    what_cannot()
    what_is_said()

    print("")
    if FAILURES:
        print("%d FAILED" % len(FAILURES))
        for what in FAILURES:
            print("  - " + what)
        return 1
    print("all passed")
    return 0


if __name__ == "__main__":
    sys.exit(main())
