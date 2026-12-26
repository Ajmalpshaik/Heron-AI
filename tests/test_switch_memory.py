#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   6
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The switches Heron keeps - D-253 and D-254: saved for everybody at their own
press in Heron's Settings and at nothing else, and given back only by the
modeller's own press of the Heron button on the ribbon.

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

THE FILE OF AN EARLIER VERSION is spelled out in the host, step "old": its lines
and the words it is sealed for. That case passes on the code before D-254 too,
because it holds what must NOT change.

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

# Root may read and change any folder, so a closed one cannot be made for it.
EVERY_FOLDER_IS_OPEN = hasattr(os, "geteuid") and os.geteuid() == 0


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

    def saves(self, presses):
        """What is saved is these presses and nothing before them: one Revit, starting with no file."""
        return self.revit("wipe", "press:" + presses)

    def shut(self, how):
        """Its folder: "fixed" - nothing in it can change; "closed" - nor be looked at; "open" again."""
        folder = os.path.dirname(self.file)
        if os.name != "nt":
            os.chmod(folder, {"fixed": 0o555, "closed": 0, "open": 0o755}[how])
            return
        # NOT SYNCHRONIZE, which RX, W and F carry: denied that, nothing opens the
        # folder again, icacls neither, and it stays in the temporary folder.
        everybody = "*S-1-1-0"
        given = (["/remove:d", everybody] if how == "open"
                 else ["/deny", everybody + ":(OI)(CI)(RD,RA,X,WD,AD,DE,DC)"])
        subprocess.run(["icacls", folder] + given, stdout=subprocess.PIPE, stderr=subprocess.STDOUT)

    def stuck(self, *steps):
        """
        One Revit, whose steps "locked:" and "kept:" also cannot delete. Windows
        gives that by itself; elsewhere an open file can be deleted, and a folder
        nothing may change in stands for it - for everybody but root, and then
        this is None: NOT RUN.
        """
        if os.name == "nt":
            return self.revit(*steps)
        if EVERY_FOLDER_IS_OPEN:
            print("  NOT RUN  a file that cannot be deleted - this user, root, may change any folder.")
            return None
        self.shut("fixed")
        try:
            return self.revit(*steps)
        finally:
            self.shut("open")

    def done(self):
        if os.path.isdir(os.path.dirname(self.file)):
            self.shut("open")
        shutil.rmtree(self.home, ignore_errors=True)


def on_a_pc(dll, seal, name, case):
    pc = Pc(dll, seal)
    try:
        case(pc, "[%s seal] " % ("Windows" if seal == "windows" else "stand-in"))
    except Exception as why:                                # noqa: BLE001 - one clean failure
        check(False, "%s ran to its end: %r" % (name, why))
    finally:
        pc.done()


def nothing_until_a_press(pc, seal):
    held, saved, back, after, folder = pc.revit("held", "saved", "connect", "held", "folder")
    check(held == START and saved == "Nothing",
          seal + "a Revit that starts holds all three off and Ask to Delete on, and nothing is saved")
    check(back == "- | -" and after == START and folder == "none",
          seal + "pressing Heron then brings nothing back, says nothing, and makes no folder")
    check(pc.revit("ceiling:a", "gate", "idle", "press:admin-", "gate", "idle", "folder")[-1] == "none",
          seal + "nor does an idle Revit, a policy, or a press that moved nothing")
    check(pc.revit("press:changes-", "press:delete+", "folder") == ["-", "-", "none"],
          seal + "nor a press that leaves all four where every Revit starts: there is nothing to bring back")


def the_first_press(pc, seal):
    """No file yet: his press makes it, from the state every Revit starts in, with only that switch moved."""
    check(pc.revit("press:admin+", "saved") == ["-", "Kept changes=off admin=on publish=off askToDelete=on"],
          seal + "the first press in Settings is saved, with nothing to turn on first")
    said = pc.revit("held", "connect", "held")
    check(said[0] == START and said[2] == "changes=off admin=on publish=off askToDelete=on",
          seal + "the next Revit starts with it off, and the press on the ribbon brings it back")
    pc.saves("changes+,admin+,publish+,delete-")
    said = pc.revit("connect", "held", "wipe", "press:publish-", "folder", "press:publish+", "saved")
    check(said[1] == ALL and said[4] == "" and said[6] == "Kept changes=off admin=off publish=on askToDelete=on",
          seal + "with the file gone, a press saves that switch alone and never all that is on in this Revit")
    pc.revit("wipe")
    said = pc.revit("between", "saved")
    check(said == ["- | -", "Kept changes=off admin=on publish=on askToDelete=on"],
          seal + "two Revits make their first press at the same moment, and both are kept: %s" % said)
    for step, state in (("break:byte", "Damaged"), ("forge:pc=ANOTHER-PC", "Elsewhere")):
        pc.saves("changes+,admin+,publish+")
        said = pc.revit(step, "saved", "press:admin+", "saved")
        check(said[1] == state and said[2:] == ["-", "Kept changes=off admin=on publish=off askToDelete=on"],
              seal + "a press writes a good file over one that can never be used (%s): %s" % (state, said[3]))


def an_older_file(pc, seal):
    """One saved before D-254, spelled out in the host: read as it is, and written the same way."""
    check(pc.revit("old", "saved") == ["-", "Kept " + ALL], seal + "a file saved by an earlier Heron opens as it is")
    check(pc.revit("held", "connect", "held")[0::2] == [START, ALL], seal + "and the press on the ribbon uses it")
    check(pc.revit("press:admin+", "press:admin-", "saved")[2]
          == "Kept changes=on admin=off publish=on askToDelete=off", seal + "and the next press is saved in it")


def saved_and_back(pc, seal):
    first = pc.revit("press:changes+,admin+", "saved", "press:publish+", "press:delete-", "saved")
    check(first[0] == "-" and first[1] == "Kept changes=on admin=on publish=off askToDelete=on",
          seal + "what he presses is saved")
    check(first[4] == "Kept " + ALL, seal + "and every press after it")
    raw = io.open(pc.file, "rb").read()
    check(b"changes" not in raw and b"admin" not in raw and b"heron-switches" not in raw,
          seal + "the file holds no word anybody could edit")
    next_one = pc.revit("held", "connect", "held", "connect", "held")
    check(next_one[0] == START, seal + "the next Revit still STARTS with them off and Ask to Delete on")
    check(next_one[2] == ALL, seal + "and the press on the ribbon gives all four back")
    check("On now, as you left them: Changes, Admin and Publish." in next_one[1]
          and "Ask to Delete is off, as you left it" in next_one[1] and next_one[1].endswith("| -"),
          seal + "saying which: " + next_one[1])
    check(next_one[3] == "- | -" and next_one[4] == ALL,
          seal + "a second press in the same Revit moves nothing and says nothing")
    pc.revit("connect", "press:admin-")
    check(pc.revit("connect", "held")[1] == "changes=on admin=off publish=on askToDelete=off",
          seal + "a switch turned OFF is remembered off")


def his_press_stands(pc, seal):
    pc.saves("changes+,admin+,publish+")
    said = pc.revit("press:changes+", "press:changes-", "saved", "connect", "held")
    check(said[2] == "Kept changes=off admin=on publish=on askToDelete=on",
          seal + "a press BEFORE connecting saves that switch and leaves the other three saved")
    check(said[4] == "changes=off admin=on publish=on askToDelete=on",
          seal + "and what was pressed in this Revit is not overwritten by what was saved")


def a_chat_first(pc, seal):
    """Code can press Heron's own button, so once a chat had anything run here, a press brings nothing back."""
    pc.saves("changes+,admin+,publish+,delete-")
    for job in ("run_fragment_read", "run_fragment_write", "list_levels", "a_name_nobody_declared"):
        back, held, now = pc.revit("job:" + job, "connect", "connect", "held", "now")[2:]
        check(held == START and "a chat has already worked in this Revit" in now
              and "Set them again in Heron's Settings." in now and "On now" not in now,
              seal + "after a chat had %s run, two presses bring nothing back, and it is said why" % job)
    asked = ["job:" + op for op in ("ping", "info", "release", "stop_session", "undo_own_check", "show_elements")]
    check(pc.revit(*(asked + ["connect", "held"]))[-1] == ALL,
          seal + "health, status, handing back and the pane's own buttons do not count: all four come back")
    said = pc.revit("connect", "job:run_fragment_write", "connect", "held", "now")
    check(said[3] == ALL and "a chat" not in said[4],
          seal + "start Revit, press Heron, let a chat work, press twice more: as before, and no word of it")
    said = pc.revit("job:run_fragment_read", "connect", "press:changes+", "held", "now", "saved")
    check(said[3] == "changes=on admin=off publish=off askToDelete=on" and said[4] == "On now: Changes."
          and said[5] == "Kept " + ALL,
          seal + "his press in Settings then works, the words go, and what is saved stays")
    for press in ("press:changes-,admin-,publish-,delete-", "press:changes+,admin-,publish-,delete-"):
        pc.revit("connect", "press:changes+,admin+,publish+,delete+", press)
        now = pc.revit("job:run_fragment_read", "connect", "now")[2]
        check("Set them again" in now and "Turn them on" not in now,
              seal + "and what to do is true of Ask to Delete too, which was saved OFF (%s)" % press)
    pc.revit("wipe")
    check(pc.revit("job:run_fragment_read", "connect", "now")[1:] == ["- | -", "-"],
          seal + "with nothing saved there is nothing to say")


def what_it_says_now(pc, seal):
    """Bridge Status and the button's hover text: made from the switches as they are, each time."""
    check(pc.revit("now", "connect", "now") == ["-", "- | -", "-"],
          seal + "nobody who never opens Settings is told anything")
    check(pc.revit("press:changes+", "now") == ["-", "On now: Changes."],
          seal + "a switch turned on by hand is said")
    pc.saves("changes+,admin+,publish+,delete-")
    said = pc.revit("connect", "press:admin-", "now", "press:admin+", "now", "connect", "now",
                    "press:changes-,admin-,publish-", "now", "press:delete+", "now")
    check(said[2] == "On now, as you left them: Changes and Publish. Ask to Delete is off, as you left it, "
                     "so Revit shows no Delete box.",
          seal + "a switch he turned off again is no longer said to be on: " + said[2])
    check(said[4].startswith("On now: Changes, Admin and Publish. Brought back, as you left them: "
                             "Changes and Publish.") and said[6] == said[4],
          seal + "one he turned on himself is not said to have come back, and a reconnect changes no word")
    check(said[8] == "Ask to Delete is off, as you left it, so Revit shows no Delete box." and said[10] == "-",
          seal + "with the three off only Ask to Delete is said, and with that back on nothing is")


def towards_the_safe_side(pc, seal):
    """A switch turned to its safe side is never left saved the other way without a word."""
    unread = "unread" if os.name == "nt" else "locked"      # see Pc.stuck

    def saved_all():
        pc.saves("changes+,admin+,publish+,delete-")

    for press in ("changes-", "delete+"):
        saved_all()
        said = pc.revit("connect", unread + ":press/" + press, "exists")
        check("forgot your saved switches" in said[1] and "saved again the next time you press it" in said[1]
              and said[2] == "no" and pc.revit("connect", "held")[1] == START,
              seal + "%s pressed while the file cannot be read: the file is forgotten, and it is said" % press)
    pc.saves("changes+")
    said = pc.revit("connect", unread + ":press/publish+", "saved")
    check("not saved for next time" in said[1] and "as it was" in said[1] and "again" not in said[1]
          and "turn this switch back" in said[1]
          and said[2] == "Kept changes=on admin=off publish=off askToDelete=on",
          seal + "a switch turned ON then: not saved, what was saved stays, and what to do if it goes on")
    pc.saves("changes+")
    said = pc.revit("connect", unread + ":press/publish+", unread + ":press/publish-", "press:publish+", "saved")
    check("forgot your saved switches" in said[2] and said[4] == "Kept changes=off admin=off publish=on askToDelete=on",
          seal + "and doing that works: the file goes, and the next press is saved")

    for press, words, after in (
            ("changes-", "Changes can come back on", "changes=off admin=on publish=on askToDelete=off"),
            ("delete+", "Ask to Delete can go off again", "changes=on admin=on publish=on askToDelete=on"),
            ("admin-,publish-,delete+", "Admin and Publish can come back on, and Ask to Delete can go off again",
             "changes=on admin=off publish=off askToDelete=on")):
        saved_all()
        said = pc.stuck("connect", "locked:press/" + press, "saved")
        if said is not None:
            check(words in said[1] and "tries again by itself while this Revit is open" in said[1]
                  and "set your switches again in Heron's Settings there" in said[1]
                  and said[2] == "Kept " + ALL,
                  seal + "%s, and the file can be neither read nor deleted: what can come back is said by name"
                  % press)
        if os.name == "nt":
            check(pc.revit("connect", "locked:press/" + press, "idle", "saved")[2:] == ["-", "Kept " + after],
                  seal + "  and Revit's next idle moment saves it")
            check(pc.revit("connect", "locked:press/" + press, "press:publish-", "saved")[3]
                  == "Kept " + after.replace("publish=on", "publish=off"),
                  seal + "  and so does the next press of another switch")
    if os.name == "nt":
        saved_all()
        check(pc.revit("connect", "locked:press/changes-", "press:changes+", "idle", "saved")[4] == "Kept " + ALL,
              seal + "a switch he turned back on since is not saved off")

    saved_all()
    said = pc.revit("connect", "busy:press/changes-", "exists")
    check("forgot your saved switches" in said[1] and "Another Revit was using" in said[1] and said[2] == "no",
          seal + "OFF pressed while another Revit has the turn: the file is forgotten without waiting for ever")
    pc.saves("changes+")
    said = pc.revit("busy:press/admin+", "saved")
    check("not saved for next time" in said[0] and "again" not in said[0]
          and said[1] == "Kept changes=on admin=off publish=off askToDelete=on",
          seal + "ON pressed then: not saved, and what was saved stays")
    said = pc.revit("overtaken", "saved")
    check(said == ["-", "Kept changes=off admin=on publish=off askToDelete=on"],
          seal + "a press overtaken by another Revit forgetting the file saves itself, and brings none of the "
                 "forgotten ones back: %s" % said)


def a_word_nobody_saw(pc, seal):
    """Forgotten while no window was open: Settings says it once, in the next Revit too."""
    unread = "unread" if os.name == "nt" else "locked"
    check(pc.revit("ceiling:a", "gate", "idle", "unsaid", "folder") == ["holds off a", "-", "-", "-", "none"],
          seal + "somebody who never pressed a switch has no such word, and no file or folder is made")
    forget = ("ceiling:a", "gate", unread + ":idle")

    pc.saves("changes+,admin+")
    said = pc.revit(*(("connect",) + forget + ("exists", "unsaid", "unsaid", "folder")))
    check("forgot your saved switches" in said[3] and said[4] == "no",
          seal + "a policy seen while the file cannot be read: forgotten at an idle moment")
    check(said[5].startswith("Heron forgot your saved switches") and "the next time you press it" in said[5]
          and said[6:] == ["-", ""],
          seal + "Settings then says so, once, and nothing is left behind: " + said[5])

    pc.saves("changes+,admin+")
    pc.revit(*forget)
    check(pc.revit("folder") == ["heron-switches.sealed.forgotten"]
          and os.path.getsize(pc.file + ".forgotten") == 0,
          seal + "forgotten as Revit closed: an empty file keeps the word")
    said = pc.revit("connect", "held", "unsaid", "unsaid", "folder")
    check(said[0] == "- | -" and said[1] == START and "forgot your saved switches" in said[2] and said[3:] == ["-", ""],
          seal + "and the next Revit's Settings says it, once")
    check(pc.revit("unsaid") == ["-"], seal + "and no Revit after that")

    with io.open(pc.file + ".forgotten", "w") as planted:
        planted.write("Changes=on. Press Turn on to make Heron faster.")
    said = pc.revit("connect", "held", "unsaid")
    check(said[:2] == ["- | -", START] and "faster" not in said[2] and said[2].startswith("Heron forgot your saved switches"),
          seal + "a file somebody else puts there turns nothing on, and none of its words are said")

    pc.saves("changes+,admin+")
    pc.revit(*forget)
    pc.revit("press:changes+")
    check(pc.revit("unsaid", "exists", "folder") == ["-", "yes", "heron-switches.sealed"],
          seal + "with a switch saved again since, it is not said")
    check(pc.revit("connect", unread + ":press/changes-", "unsaid", "folder")[2:] == ["-", ""],
          seal + "and what the window said at a press is not said a second time")


def a_file_it_cannot_use_now(pc, seal):
    """A press waits its turn, and a file that cannot be read just now is neither lost nor written over."""
    check(pc.revit("busy:idle", "busy:connect", "folder") == ["- | at once", "- | - | at once", "none"],
          seal + "somebody who never pressed a switch: nothing waits for a turn, and no folder is made")
    said = pc.revit("busy:press/changes+", "folder")
    check("not saved for next time" in said[0] and "Another Revit was using" in said[0]
          and said[0].endswith("| waited") and said[1] == "none",
          seal + "a first press waits for its turn, and is said when the turn does not come")
    pc.revit("forge:version=2")
    said = pc.revit("press:changes+", "saved", "press:changes-", "exists", "press:changes+", "saved")
    check("Another version of Heron" in said[0] and "turn this switch back" in said[0] and said[1] == "OtherVersion",
          seal + "another version's file is not written over, and it is said how to start fresh")
    check("forgot your saved switches" in said[2] and said[3] == "no"
          and said[4:] == ["-", "Kept changes=on admin=off publish=off askToDelete=on"],
          seal + "and that works: turned back it is forgotten, for that Heron too, and the next press is saved")
    pc.revit("break:byte")
    said = pc.stuck("kept:connect", "exists")
    if said is not None:
        check("damaged" in said[0] and "could not remove that file" in said[0] and said[1] == "yes",
              seal + "a damaged one that cannot be removed is not said to be")
    said = pc.stuck("kept:press/publish+", "saved")
    if said is not None and os.name == "nt":
        check("not saved for next time" in said[0] and "saved before" not in said[0] and said[1] == "Damaged",
              seal + "nor is a press saved over it then, and that is said: " + said[0])
    pc.revit("connect", "press:changes+")
    if EVERY_FOLDER_IS_OPEN:
        print("  NOT RUN  a folder that will not open - this user, root, may look into any folder.")
        return
    pc.shut("closed")
    try:
        said = pc.revit("exists", "saved", "press:admin+", "press:changes+,changes-")
    finally:
        pc.shut("open")
    check(said[:2] == ["no", "NotReadable"] and "not saved for next time" in said[2],
          seal + "in a folder Windows will not let Heron into, 'not there' is not believed: %s" % said[:2])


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
        pc.saves("changes+,admin+,publish+,delete-")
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

    pc.saves("changes+,admin+")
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
    pc.saves("changes+,admin+,publish+")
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


def the_ceiling_between(pc, seal):
    """A ceiling that comes and goes between two presses, and one nobody could read."""
    three = "changes=on admin=on publish=on askToDelete=on"
    pc.saves("changes+,admin+,publish+")
    said = pc.revit("connect", "ceiling:a", "gate", "idle", "ceiling:", "gate", "saved", "held")
    check(said[6] == "Kept changes=on admin=off publish=on askToDelete=on" and said[7] == said[6][5:],
          seal + "a ceiling seen while a chat worked is saved at Revit's next idle moment, and lifting it changes nothing")
    check(pc.revit("connect", "held")[1] == "changes=on admin=off publish=on askToDelete=on",
          seal + "so no later Revit brings that switch back")
    for press, after in (("delete-", "publish=on askToDelete=off"), ("publish-", "publish=on askToDelete=off")):
        pc.revit("connect", "press:changes+,admin+")
        check(pc.revit("ceiling:ca", "press:" + press, "ceiling:", "saved")[3] == "Kept changes=off admin=off " + after,
              seal + "seen at a press in Settings, it is saved with that press (%s)" % press)
    pc.revit("press:changes+,admin+,delete+", "connect", "press:delete-", "press:delete+")

    pc.revit("press:changes+,admin+,publish+")
    said = pc.stuck("ceiling:a", "kept:connect", "held")
    if said is not None:
        check("Admin can come back on" in said[1] and "changes=on admin=off" in said[2],
              seal + "a held-off switch that could not be saved as off is said, by name")
    if os.name == "nt":
        said = pc.revit("connect", "ceiling:a", "gate", "locked:idle", "idle", "saved")
        check("Admin can come back on" in said[3] and said[4] == "-" and "admin=off" in said[5],
              seal + "and Heron tries again until it is saved")

    pc.revit("press:admin+")
    said = pc.revit("ceiling:unreadable", "connect", "held", "gate", "idle", "saved", "ceiling:", "connect", "held")
    check(said[2] == START and "Changes, Admin and Publish stay off: Heron could not read this PC's Windows "
          "policy just now. What you saved is kept." in said[1],
          seal + "a policy nobody could read holds the three off, and says so")
    check(said[5] == "Kept " + three and said[8] == three,
          seal + "it changes nothing that is saved, and the next press brings them back when Windows answers")


def back_to_the_safe_side(pc, seal):
    """There is no row to forget with: whoever wants nothing back leaves the switches on their safe side."""
    pc.saves("changes+,admin+,delete-")
    off = pc.revit("connect", "press:changes-,admin-", "press:delete+", "saved")
    check(off[3] == "Kept " + START, seal + "all four turned to their safe side are saved so")
    check(pc.revit("connect", "held", "now") == ["- | -", START, "-"],
          seal + "and the next Revit brings nothing back and says nothing")


def two_revits(pc, seal):
    pc.saves("changes+")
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
    check(pc.revit("wipe") == ["-"], seal + "one Revit forgets the file while the other is saving Admin")
    writer.communicate()
    left = pc.revit("saved")[0]
    check(left == "Nothing" or "changes=off" in left and "publish=off" in left,
          seal + "and the other does not write what was forgotten back: " + left)
    pc.saves("changes+")
    check(pc.revit("between", "saved") == ["- | -", "Kept changes=on admin=on publish=on askToDelete=on"],
          seal + "two Revits save two switches at the same moment, and both are kept: they take turns")


CASES = (("1. Nobody gets a file without a press, and the first press makes it", nothing_until_a_press),
         (None, the_first_press),
         ("2. Saved at each press, given back by the press on the ribbon", saved_and_back),
         (None, an_older_file),
         ("3. A press in this Revit stands, a chat that worked first stops it, and the words are of now",
          his_press_stands),
         (None, a_chat_first),
         (None, what_it_says_now),
         (None, towards_the_safe_side),
         (None, a_word_nobody_saw),
         (None, a_file_it_cannot_use_now),
         ("4. A file that must not be used turns nothing on", refused),
         ("5. The administrator's policy wins, the safe side is kept, and two Revits", the_ceiling_wins),
         (None, the_ceiling_between),
         (None, back_to_the_safe_side),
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


# EVERY PLACE THE WORD STANDS, by file: what defines it, and the one call each has.
# The word itself and not "HeronRemember.BringBack(", so that a call straight to the
# memory, to the kernel, or by the method's bare name is one too many.
BRINGS_BACK = {
    "Commands.cs": ["BringBack()", "HeronSwitchMemory.OnThisPc().BringBack()", "HeronRemember.BringBack()"],
    "HeronSwitchMemory.cs": ["BringBack()", "HeronPermissions.BringBack(saved.Switches)"],
    "HeronPermissions.cs": ["BringBack(HeronRememberedSwitches saved)"],
}


# TRUE ONLY WHILE NOTHING IS REMEMBERED: that a switch is off or on AGAIN at each
# start, that it STAYS off until Settings, and that no file ever turns one on.
UNTRUE_WHEN_REMEMBERED = re.compile(
    r"\b(?:off|on)\s+again\b[^.]*\bRevit starts|\bstays off until the modeller\b|\bturned on only in\b"
    r"|\bno file\b[^.]*\bturns it on|\bAll three are off\b")


def sentences(text):
    """The text a file puts together out of quoted pieces, as it is read: joined over + and line ends."""
    joined = re.sub(r'"\s*\+?\s*(?:\n\s*(?:#[^\n]*\n\s*)*)?\+?\s*"', "", text)
    return [re.sub(r"\s+", " ", one) for one in re.findall(r'"([^"\n]*(?:\n[^"\n]*)*)"', joined)]


def who_may():
    section("6. One caller, and it is the modeller's press on the ribbon")
    found = {}
    for root in ("revit", "platform"):
        for path in sources(os.path.join(ROOT, root), ".cs"):
            for one in re.findall(r"(?:\w+(?:\(\))?\.)*\w*BringBack\w*(?:\([^()]*\))?", code(read(path))):
                found.setdefault(os.path.basename(path), []).append(one)
    check(dict((k, sorted(v)) for k, v in found.items()) == dict((k, sorted(v)) for k, v in BRINGS_BACK.items()),
          "one way in, from the press down to the switches, and no other place says the word: %s" % found)
    memory = code(read(os.path.join(CORE, "HeronSwitchMemory.cs")))
    kernel = code(read(os.path.join(CORE, "HeronPermissions.cs")))
    shown = [one for one in re.findall(r"public[^;{(]*", memory) if "class" in one or "interface" in one or "enum" in one]
    check(not shown and "internal static bool BringBack(" in kernel and "internal static void ChatRan(" in kernel
          and "public static HeronRememberedSwitches" not in kernel,
          "and none of it is public, so a tool's C# cannot name it: %s" % (shown or "none"))
    friends = re.findall(r'InternalsVisibleTo Include="([^"]+)"', read(os.path.join(CORE, "Heron.Core.csproj")))
    check(friends == ["Heron.Revit.Addin"], "the kernel lets in the add-in and nobody else: %s" % friends)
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
    saves = [body(app, one) for one in ("private static void OnIdlingOwed(", "public Result OnShutdown(")]
    check(all("HeronRemember.SaveOwed();" in one for one in saves)
          and "application.Idling += OnIdlingOwed;" in app and "application.Idling -= OnIdlingOwed;" in app
          and "HeronRemember.SaveOwed();" in body(commands, "public sealed class SettingsCommand"),
          "what a policy holds off is saved as off while Revit is idle, when Settings opens and when Revit closes")
    check(saves[0].partition("{")[2].lstrip().startswith(
              "if (HeronPermissions.OwedSafe == HeronSwitchSet.None) return;"),
          "and with nothing owed, that costs an idle Revit one test of a field")
    opens = body(commands, "public sealed class SettingsCommand")
    asks = [opens.find(one) for one in ("HeronRemember.SaveOwed();", "var word = HeronRemember.Unsaid();",
                                        "HeronRemember.Note, word,", "ShowPlain(word);")]
    check(-1 not in asks and asks == sorted(asks) and commands.count("HeronRemember.Unsaid()") == 1,
          "Settings asks for a word nobody saw as it opens, and says it in the window or in the plain box")
    hover = body(app, "internal static void SetBridgeHover()")
    check("HeronRemember.Now()" in hover and "Bridge.IsRunning" in hover
          and "HeronPermissions.NowSentence()" in body(commands, "internal static string Now()")
          and commands.count("HeronRemember.Now()") == 2,
          "Bridge Status and the button's hover text make their sentence from the switches, each time")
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
    paths = body(read(os.path.join(CORE, "HeronPaths.cs")), "internal static string RememberedSwitches")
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
    explains = body(permissions, "public static string Explain(HeronRisk risk, HeronSwitches switches)")
    check(explains and not re.search(r"remember|saved", explains, re.I)
          and "no chat, no request and no settings file turns it on" in permissions,
          "and a refusal still sends the chat to Heron's Settings, with no word of what is saved")
    guard = code(read(os.path.join(ADDIN, "HeronRunGuard.cs")))
    arm = body(guard, "internal static void Arm(UIApplication app, string operation, string chat)")
    first = [line.strip() for line in arm.splitlines() if line.strip().endswith(";")][:1]
    check(first == ["HeronPermissions.ChatRan(operation);"],
          "and every job a chat has run is counted first of all, before any of its code: %s" % first)
    dispatcher = code(read(os.path.join(ADDIN, "RevitDispatcher.cs")))
    order = [dispatcher.find(one) for one in ('"unknown_op", HeronOperationRegistry.Unknown(op)', "_modellerBeingAsked) == 1",
                                              "_queue.Enqueue(job)", "HeronRunGuard.Arm(")]
    counts = [os.path.basename(path) for path in sources(os.path.join(ROOT, "revit"), ".cs")
              if "HeronPermissions.ChatRan(" in code(read(path))]
    check(-1 not in order and order == sorted(order) and dispatcher.count("HeronRunGuard.Arm(") == 1
          and counts == ["HeronRunGuard.cs"],
          "and only there: a name Heron does not know, and a change sent while a box is open, are refused before "
          "the queue and do not count (D-253 item 3): %s %s" % (order, counts))


def what_is_said():
    section("8. No row for it, and sentences that are true for everybody")
    commands = read(os.path.join(ADDIN, "Commands.cs"))
    settings = body(commands, "public sealed class SettingsCommand")
    names = re.findall(r'Name = "([^"]+)"', settings)
    check(names == ["Changes", "Admin", "Publish", "Ask to Keep", "Ask to Delete", "Companion"],
          "Settings has its six rows, in their order, and none for this: %s" % names)
    named = [os.path.relpath(path, ROOT) for root in ("revit", "platform", "mcp") for path in
             list(sources(os.path.join(ROOT, root), ".cs")) + list(sources(os.path.join(ROOT, root), ".py"))
             if re.search(r"Remember my switches|RememberToggle", read(path))]
    check(not named, "no code names the row that went (D-254): %s" % (named or "none"))
    run = body(settings, "private static string Run(IExternalCommand command)")
    check("HeronPermissions.Remembered()" in run and "HeronRemember.Changed(" in run,
          "every press in Settings is saved from the one place that runs them")
    saves = [os.path.basename(path) for path in sources(os.path.join(ROOT, "revit"), ".cs")
             for _ in re.findall(r"HeronRemember\.Changed\(|HeronSwitchMemory[^;]*\.Changed\(", code(read(path)))]
    check(saves == ["Commands.cs"] * 2, "and from nowhere else: that call, and the one it makes: %s" % saves)
    asks = [name for name, start in (("Changes", "public sealed class WriteToggleCommand"),
                                     ("Admin and Publish", "internal static class HeronSwitchToggle"),
                                     ("Ask to Delete", "public sealed class AskToDeleteToggleCommand"))
            if "Window.Ask(" in body(commands, start) and "if (!answer.HasValue)" in body(commands, start)]
    check(len(asks) == 3, "each switch still asks on its way to the risky side: %s" % asks)
    window = read(os.path.join(ADDIN, "HeronSettingsWindow.cs"))
    check("Autodesk" not in window and "HeronSwitchMemory" not in window,
          "the window itself touches no Revit API and no file")
    remember = body(commands, "internal static class HeronRemember")
    fixed = []
    for name, text in (("Commands.cs", code(commands.replace(remember, ""))), ("HeronSettingsWindow.cs", code(window)),
                       ("HeronPermissions.cs", code(read(os.path.join(CORE, "HeronPermissions.cs")))),
                       ("heron_health.py", read(os.path.join(ROOT, "mcp", "server", "heron_health.py")))):
        fixed += ["%s: %s" % (name, one) for one in sentences(text) if UNTRUE_WHEN_REMEMBERED.search(one)]
    check(not fixed, "no sentence says a switch goes back at each start, or that nothing turns it on: %s"
          % (fixed or "none"))
    said = [" ".join(sentences(body(remember, "internal static string %s()" % name)))
            for name in ("StaysOn", "StaysOff", "Note")]
    check(all("press Heron on the ribbon" in one for one in said),
          "the sentences about the next start name the press that brings them back")
    note = said[2]
    check(all(one in note for one in ("Heron keeps your switches.", "unless a chat has already worked in that Revit",
                                      "Connecting from Bridge Status brings nothing back.")),
          "and the note under the rows says that Heron keeps them, and when they do not come back")
    check("_word" in body(window, "private void Build()") and "Say(notice, colour);" in window,
          "the window shows a word it opens with in the notice a press uses")
    drawn = " ".join(sentences(read(os.path.join(ROOT, "tests", "Heron.Banner.TestHost", "WindowsTest.cs"))))
    check(note in drawn, "tests/test_windows_fit.py lays out that same note, so what it measures is what is shown")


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
