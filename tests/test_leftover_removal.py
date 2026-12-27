#!/usr/bin/env python3
# -*- coding: utf-8 -*-
# Heron-Agent:  none
# Heron-Step:   18
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
What an unfinished removal left is cleared by the next one, and nothing else is
- row 5b-2387. And every refusal of that script says why on one line - 5b-2393.

    python tests/test_leftover_removal.py
    python tests/test_leftover_removal.py --must-run    could not run = failed

THE REAL deploy-addin.ps1 -Remove IS RUN, IN A SCRATCH FOLDER. It is copied with
HeronRevit.ps1 into a folder made here, and the copy of HeronRevit.ps1 has three
functions put over it: where Heron's folders are (inside that same scratch
folder), which Revits are open (none), and which are installed. Nothing else is
changed. BEFORE any removal runs, the copy is asked where it would work, and
this stops unless both answers are inside the scratch folder: the script itself
takes the add-ins folder from Windows, not from a variable a test could set, so
running it uncopied would remove the Heron of whoever runs this.

EVERY REFUSAL ON ONE LINE (row 5b-2393). Windows PowerShell folds an error at the
width of a window and the installer showed only its last piece. The refusals a
removal or a rollback can meet are met here for real, and nothing in the scratch
folder may move. THE SCRIPT IS NEVER ASKED TO INSTALL: the ones only an install
meets are taken from its text and put through its own opening lines, which end
before it looks for a product or a folder.

Off Windows, or with no Windows PowerShell, nothing here runs and it says NOT
RUN by name. With --must-run that is a failure - the Windows job passes it.
"""

from __future__ import print_function

import io
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
RELEASE = "2024"
FAILURES = []

STAND_IN = r"""

# ---- put over the real ones by tests/test_leftover_removal.py ----
function Get-HeronFolder {
    param([string] $Name, [hashtable] $Fill = @{})
    $path = Join-Path '%s' $Name
    foreach ($key in @('release', 'folder')) { if ($Fill[$key]) { $path = Join-Path $path $Fill[$key] } }
    return $path
}
function Get-RunningRevit { @() }
function Get-InstalledRevit { @('%s') }
"""

# What a deployed Heron looks like: its own files, ones it ships, its icons.
SHIPPED = {
    "Heron.Bridge.dll": b"bridge",
    "Heron.Core.dll": b"core",
    "Heron.Revit.Addin.dll": b"the add-in",
    "Heron.Revit.Addin.deps.json": b"{}",
    "Microsoft.CodeAnalysis.dll": b"compiler",
    "System.Memory.dll": b"memory",
    os.path.join("Resources", "heron-32.png"): b"icon",
}
MANIFEST = ("<RevitAddIns><AddIn Type=\"Application\"><Assembly>Heron\\Heron.Revit.Addin.dll"
            "</Assembly></AddIn></RevitAddIns>")


def check(condition, what):
    print("  %-5s %s" % ("ok" if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def put(path, data):
    if not os.path.isdir(os.path.dirname(path)):
        os.makedirs(os.path.dirname(path))
    with open(path, "wb") as handle:
        handle.write(data)


class Pc(object):
    """One pretend PC: the two scripts, and the folders they would work in."""

    def __init__(self, powershell):
        self.powershell = powershell
        self.root = os.path.realpath(tempfile.mkdtemp(prefix="heron-leftover-"))
        self.folders = os.path.join(self.root, "folders")
        self.addins = os.path.join(self.folders, "RevitAddins", RELEASE)
        self.heron = os.path.join(self.addins, "Heron")
        self.addin = os.path.join(self.addins, "Heron.addin")
        self.kept = os.path.join(self.folders, "InstallBackup", RELEASE, "Heron")
        for name in ("tools", "platform"):
            os.makedirs(os.path.join(self.root, name))
        for name in ("heron-products.json", "heron-folders.json"):
            shutil.copy(os.path.join(ROOT, "platform", name), os.path.join(self.root, "platform", name))
        shutil.copy(os.path.join(ROOT, "tools", "deploy-addin.ps1"), os.path.join(self.root, "tools"))
        with io.open(os.path.join(ROOT, "tools", "HeronRevit.ps1"), encoding="ascii") as handle:
            real = handle.read()
        self.shared = os.path.join(self.root, "tools", "HeronRevit.ps1")
        with io.open(self.shared, "w", encoding="ascii") as handle:
            handle.write(real + STAND_IN % (self.folders, RELEASE))
        os.makedirs(self.addins)

    def __enter__(self):
        return self

    def __exit__(self, *_):
        shutil.rmtree(self.root, ignore_errors=True)

    def install(self, manifest=True, only=None, folder=None):
        folder = folder or self.heron
        for name in only or SHIPPED:
            put(os.path.join(folder, name), SHIPPED[name])
        if manifest:
            put(self.addin, MANIFEST.encode("ascii"))

    def keep_copy(self):
        """What a removal keeps before it begins - Save-PreviousInstall's shape."""
        self.install(manifest=False, folder=os.path.join(self.kept, "Heron"))
        put(os.path.join(self.kept, "replaced.json"),
            json.dumps({"fileCount": len(SHIPPED)}).encode("ascii"))

    def run(self, *args):
        done = subprocess.run([self.powershell, "-NoProfile", "-ExecutionPolicy", "Bypass"] + list(args),
                              stdout=subprocess.PIPE, stderr=subprocess.STDOUT, timeout=180)
        self.lines = [line.strip() for line in done.stdout.decode("utf-8", "replace").splitlines()]
        return done.returncode, " ".join(" ".join(self.lines).split())

    def why(self):
        """What the installer shows of a removal that stopped: one line, whole."""
        return ([line for line in self.lines if line.startswith("Not finished: ")] or [""])[0]

    def refuses(self, *args):
        """The script as asked: (exit code, the lines that say why, everything it said)."""
        code, said = self.run("-File", os.path.join(self.root, "tools", "deploy-addin.ps1"), "-RevitVersion", RELEASE, *args)
        return code, [line for line in self.lines if line.startswith("Not finished: ")], said

    def stand_in(self, more):
        """Put MORE over the shared script's functions, after the ones already there."""
        with io.open(self.shared, "a", encoding="ascii") as handle:
            handle.write("\n" + more + "\n")

    def ask(self, command):
        return self.run("-Command", ". '%s'; %s" % (self.shared, command))[1]

    def is_scratch(self):
        said = self.ask("Get-RevitAddinsFolder -RevitVersion %s; "
                        "Get-HeronFolder -Name InstallBackup -Fill @{release='%s'; folder='Heron'}" % (RELEASE, RELEASE))
        return said == "%s %s" % (self.addins, self.kept)

    def remove(self):
        return self.run("-File", os.path.join(self.root, "tools", "deploy-addin.ps1"),
                        "-RevitVersion", RELEASE, "-Product", "heron-bridge", "-Remove")

    def left(self):
        """The products the installer is told an unfinished removal left here."""
        return self.ask("if (Get-Command Get-HeronLeftoverProduct -ErrorAction SilentlyContinue) "
                        "{ Get-HeronLeftoverProduct -RevitVersion %s } else { 'nothing asks' }" % RELEASE)


def files_in(folder):
    return sorted(os.path.relpath(os.path.join(at, name), folder)
                  for at, _, names in os.walk(folder) for name in names)


def cases(powershell):
    with Pc(powershell) as pc:
        safe = pc.is_scratch()
        check(safe, "the copied script works in the scratch folder, and nowhere else")
        if not safe:
            print("  nothing more was run: it would have worked somewhere real.")
            return

        print()
        print("1. a removal that cannot finish says so, and the next one finishes it")
        pc.install()
        check(pc.left() == "", "a whole install is not a leftover")
        with open(os.path.join(pc.heron, "System.Memory.dll"), "rb"):
            code, said = pc.remove()
        check(code != 0, "a file held open: the removal says it did not finish")
        check(not os.path.exists(pc.addin), "  the .addin went first, so Revit loads nothing")
        check("its tab does not come back" in pc.why() and "System.Memory.dll" in pc.why()
              and pc.why().endswith("uninstall Heron again and it clears the folder."),
              "  and it says so in plain words, naming the file still open, whole and on one line")
        check(files_in(pc.heron) == ["System.Memory.dll"], "  everything that could go is gone")
        check(pc.left() == "heron-bridge", "the next uninstall is told there is something left")
        code, said = pc.remove()
        check(code == 0 and not os.path.exists(pc.heron), "and it clears the folder")
        check(files_in(os.path.join(pc.kept, "Heron")) == sorted(SHIPPED),
              "  the copy kept for a rollback is still the WHOLE install, not the half")
        check(pc.left() == "", "  after which nothing is left to find")

        print()
        print("2. still held: said again, and nothing is called done")
        pc.install(manifest=False, only=["Heron.Core.dll", "System.Memory.dll"])
        with open(os.path.join(pc.heron, "Heron.Core.dll"), "rb"):
            code, said = pc.remove()
        check(code != 0 and "a program has them open: Heron.Core.dll" in pc.why()
              and pc.why().endswith("uninstall Heron again and it clears them."), "it names the file and stops")
        check(files_in(pc.heron) == ["Heron.Core.dll"], "  having cleared the rest")

    print()
    print("3. what is not Heron's stays")
    with Pc(powershell) as pc:
        pc.keep_copy()
        pc.install(manifest=False, only=["Heron.Core.dll", "Microsoft.CodeAnalysis.dll"])
        put(os.path.join(pc.heron, "my notes.txt"), b"mine")
        put(os.path.join(pc.heron, "System.Memory.dll"), b"not the one Heron shipped")
        put(os.path.join(pc.addins, "Other.addin"), b"<RevitAddIns/>")
        put(os.path.join(pc.addins, "Other", "Other.dll"), b"another add-in")
        code, said = pc.remove()
        check(code == 0 and files_in(pc.heron) == ["System.Memory.dll", "my notes.txt"],
              "Heron's files go, a note and another program's file stay")
        check("Left in place, not Heron's:" in said and "my notes.txt" in said, "  and are named")
        check(files_in(pc.addins) == [os.path.join("Heron", "System.Memory.dll"), os.path.join("Heron", "my notes.txt"),
                                      "Other.addin", os.path.join("Other", "Other.dll")],
              "  and the add-in beside it is not touched")
        check(pc.left() == "", "  what is left is no longer called Heron's")

    with Pc(powershell) as pc:
        put(os.path.join(pc.heron, "drawing.txt"), b"mine")
        check(pc.left() == "", "somebody's own folder called Heron is not a leftover")
        code, said = pc.remove()
        check(code == 0 and files_in(pc.heron) == ["drawing.txt"] and not os.path.exists(pc.kept),
              "  and a removal leaves it exactly as it is")
        shutil.rmtree(pc.heron, ignore_errors=True)
        os.makedirs(pc.heron)
        check(pc.left() == "", "  an empty one of theirs neither")
        pc.keep_copy()
        check(pc.left() == "heron-bridge", "  an empty one where Heron was removed from is")
        pc.remove()
        check(not os.path.exists(pc.heron), "    and it goes")

    print()
    print("4. an .addin that names an assembly that is gone goes too")
    with Pc(powershell) as pc:
        put(pc.addin, MANIFEST.encode("ascii"))
        check(pc.left() == "heron-bridge", "Revit complains of that one at every start, so it is found")
        code, said = pc.remove()
        check(code == 0 and not os.path.exists(pc.addin), "  and removed")
        put(pc.addin, MANIFEST.replace("Heron\\Heron.Revit", "Elsewhere\\Theirs").encode("ascii"))
        check(pc.left() == "", "one of the same name that points somewhere else is not Heron's")
        pc.remove()
        check(os.path.exists(pc.addin), "  and stays")

    print()
    print("5. a whole install comes out as it always did")
    with Pc(powershell) as pc:
        pc.install()
        code, said = pc.remove()
        check(code == 0 and not os.path.exists(pc.heron) and not os.path.exists(pc.addin), "both are gone")
        check("uninstalled for Revit %s" % RELEASE in said and files_in(os.path.join(pc.kept, "Heron")) == sorted(SHIPPED),
              "  with the copy kept for -Rollback")


def known_phrases():
    """The words of the script the installer answers with a sentence of its own - PlainReason."""
    with io.open(os.path.join(ROOT, "platform", "Heron.Installer", "WindowsAdapters.cs"), encoding="utf-8-sig") as handle:
        body = handle.read().split("public static string PlainReason", 1)[1].split("const string NotFinished", 1)[0]
    return re.findall(r'output\.Contains\("([^"]+)"\)', body)


def refusals(powershell):
    print()
    print("6. what a removal or a rollback refuses is said whole, on one line, and nothing moves")

    def refused(pc, what, args, start, end, has=(), watch=None):
        before = files_in(watch or pc.folders)
        code, why, said = pc.refuses(*args)
        line = why[0][len("Not finished: "):] if why else ""
        check(code != 0 and len(why) == 1 and line.startswith(start) and line.endswith(end)
              and all(word in line for word in has),
              "%s%s" % (what, "" if len(why) == 1 else " - %d line(s) say why, exit %d" % (len(why), code)))
        check("dotnet" not in line, "  with no command for a developer on it")
        check(files_in(watch or pc.folders) == before, "  and every file is where it was")
        return line

    bridge = ("-Product", "heron-bridge")
    with Pc(powershell) as pc:
        if not pc.is_scratch():
            return check(False, "the copied script works in the scratch folder, and nowhere else")
        pc.install()
        refused(pc, "a product there is not", ("-Product", "no-such", "-Remove"),
                "There is no Heron product called 'no-such'.", "heron-mep.")
        refused(pc, "a tab that is only its pieces", ("-Product", "heron", "-Remove"), "'", "Deploy the pieces instead.")
        refused(pc, "nothing kept to go back to", bridge + ("-Rollback",),
                "Nothing to roll back to for Revit 2024.", "Build and deploy from source instead.")
        pc.keep_copy()
        os.remove(os.path.join(pc.kept, "replaced.json"))
        refused(pc, "a kept copy that never finished", bridge + ("-Rollback",),
                "The backup at ", "Build and deploy from source instead.", ["it holds no replaced.json"])
        put(os.path.join(pc.kept, "replaced.json"), b'{"fileCount": 99}')
        refused(pc, "a kept copy that is not whole", bridge + ("-Rollback",),
                "The backup at ", "Build and deploy from source instead.", ["99 were kept"])
        with open(pc.addin, "rb"):
            refused(pc, "Windows' own words, for an .addin held open", bridge + ("-Remove",), "", "", ["Heron.addin"],
                    pc.addins)    # a copy was kept first, as before every removal
        pc.stand_in("function Get-RunningRevit { @([PSCustomObject]@{ Version = '%s'; ProcessId = 42; Path = '' }) }" % RELEASE)
        for asked, verb in (("-Remove", "uninstall"), ("-Rollback", "roll back")):
            refused(pc, "that Revit open (%s)" % verb, bridge + (asked,), "Cannot %s for Revit 2024: Revit 2024 is open" % verb,
                    "would half-finish and look like it worked.", ["Close it and run this again"])
        pc.stand_in("function Get-HeronFolder { throw 'The list is not there, so nothing was changed. Fetch it again.' }")
        refused(pc, "the list of folders missing, which the other script says", bridge + ("-Remove",),
                "The list is not there,", "Fetch it again.")
        os.remove(os.path.join(pc.root, "platform", "heron-products.json"))
        refused(pc, "the list of products missing", bridge + ("-Remove",), "The Heron product list is not at ", "fetch them again.")

    print()
    print("7. the refusals only an install meets, from the script's own text - never asked to install")
    with io.open(os.path.join(ROOT, "tools", "deploy-addin.ps1"), encoding="ascii") as handle:
        script = handle.read()
    opening = script.split("$repoRoot = ", 1)[0]
    thrown = [re.sub(r"\$\([^()]*(?:\([^()]*\)[^()]*)*\)|\$\{?\w+\}?", "(that)",
                     text.replace("$rebuildLine", "dotnet build x.csproj")).replace("`n", "\n")
              for text in re.findall(r'^\s*throw "((?:[^"]|`")*)"', script, re.M)]
    thrown = [text for text in thrown if text != "(that)\n(that)"]
    back = ".\\tools\\deploy-addin.ps1 -RevitVersion 2024 -Product heron-bridge -Rollback"
    thrown.append("Rebuild first:\n  dotnet build x.csproj -c Release\nIt is kept; put it back with:\n  " + back)
    check(len(thrown) > 20, "its refusals are read from its text (%d)" % len(thrown))
    missing = [words for words in known_phrases() if not any(words in text for text in thrown)]
    check(known_phrases() and not missing, "the words the installer knows are all in them%s"
          % ("" if not missing else " - NOT: %s" % missing))
    folder = tempfile.mkdtemp(prefix="heron-refusals-")
    try:
        probe = os.path.join(folder, "probe.ps1")
        with io.open(probe, "w", encoding="ascii") as handle:
            handle.write(opening + "\ntry { throw (Get-Content -Raw -LiteralPath $FromFolder) } catch { throw $_.Exception.Message }\n")
        bad = []
        for text in thrown:
            put(os.path.join(folder, "said.txt"), text.encode("ascii"))
            done = subprocess.run([powershell, "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", probe,
                                   "-FromFolder", os.path.join(folder, "said.txt")],
                                  stdout=subprocess.PIPE, stderr=subprocess.PIPE, timeout=60)
            why = [line for line in done.stdout.decode("utf-8", "replace").splitlines() if line.startswith("Not finished: ")]
            first = " ".join(text.split("\n")[0].split())
            whole = len(why) == 1 and why[0].startswith("Not finished: " + first[:-1]) and "dotnet" not in why[0] \
                and why[0].endswith((".", back)) and (back in text) == (back in why[0]) \
                and all((words in text) == (words in why[0]) for words in known_phrases())
            if done.returncode == 0 or not whole or not done.stderr.strip():
                bad.append(text[:60])
        check(not bad, "each stops with an error, and is one whole line with the installer's words on it%s"
              % ("" if not bad else " - %d NOT, the first: %s" % (len(bad), bad[0])))
    finally:
        shutil.rmtree(folder, ignore_errors=True)


def main():
    must = "--must-run" in sys.argv
    powershell = shutil.which("powershell") if os.name == "nt" else None
    print("The removal, run in a scratch folder with the real script")
    if not powershell:
        print("  NOT RUN - Windows PowerShell and a file Windows holds open are needed. Nothing was checked here.")
        return 1 if must else 0
    cases(powershell)
    refusals(powershell)
    print()
    if FAILURES:
        print("FAILED  %d check(s)" % len(FAILURES))
        for line in FAILURES:
            print("  - %s" % line)
        return 1
    print("PASS    what an unfinished removal left is cleared, nothing else is, and a refusal is told whole")
    return 0


if __name__ == "__main__":
    sys.exit(main())
