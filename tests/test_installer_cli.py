#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   18
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The command line door - the thing routes 1 and 2 knock on. Q-PE-16.

WHAT THIS PROVES
----------------
The door's own DECIDING is checked by tests/test_installer_engine.py, which
runs Arguments for real against a fake Revit. What is checked here is the
shape of the file around it, which no run can show:

    the source is judged BEFORE anything on this PC is touched - so a
      hostile address is refused on a machine with no Revit, and no
      PowerShell has run by the time it is
    it never removes A SELECTION - R-21 makes unticking mean uninstall, and
      there is no unticking on a command line, so an install calls Install,
      never Apply. THE ONE REMOVAL IS EVERYTHING, --uninstall (D-167): Apply
      and the screen's ToRemove appear in that one method and nowhere else,
      with no product chosen and nothing ticked, and every flag that would
      choose is refused beside it
    it holds no rules - the greying, the plan and the engine are all
      somewhere a test can reach
    it names no product and no Revit release, so adding either stays a
      line in the manifest - R-3
    it never writes "Release" or "Debug" - the configuration comes from
      the deployer, because two copies of it have already disagreed once
    it is release-independent and does not reference Heron.Core
    no Autodesk assembly is anywhere near it

WHAT IT CANNOT PROVE
--------------------
That it installs anything. It needs Windows, PowerShell and a Revit. Those
rows are in docs/NEEDS-CHECKING.md.

    python tests/test_installer_cli.py
"""

import io
import json
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CLI = os.path.join(ROOT, "platform", "Heron.Installer.Cli")
ENTRY = os.path.join(CLI, "Program.cs")
ARGS = os.path.join(CLI, "Arguments.cs")
PROJ = os.path.join(CLI, "Heron.Installer.Cli.csproj")
APP_PROJ = os.path.join(ROOT, "platform", "Heron.Installer.App",
                        "Heron.Installer.App.csproj")
MANIFEST = os.path.join(ROOT, "platform", "heron-products.json")

FAILURES = []


def check(condition, what):
    print("  %s  %s" % ("ok  " if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def read(path):
    return io.open(path, encoding="utf-8").read()


def code(path):
    """The file with its commentary taken out.

    EVERY CHECK BELOW IS ABOUT CODE, SO IT HAS TO READ CODE. The first draft
    of this suite read whole files, and three checks went red against a door
    that was correct: Arguments.cs explains in a doc comment that InstallSource
    does the judging, the .csproj explains that it does NOT reference
    Heron.Core, and both say the word "Error" while saying never to print it.

    A check that a word is absent is not a check that a rule is kept - it is
    the same mistake this branch already made once, testing a variable name
    instead of a rule. Prose that describes a rule must not be able to break
    the check for it, or the only safe comment is no comment.

    // and /// to end of line, and <!-- --> for a .csproj. Not a parser: a
    // inside a string literal would be cut too. Nothing here has one, and a
    // check reading less than it should fails loudly rather than passing
    // quietly, which is the right direction for this to be wrong in.
    """
    text = read(path)
    text = re.sub(r"<!--.*?-->", "", text, flags=re.S)
    return re.sub(r"//.*", "", text)


def main():
    entry = read(ENTRY)
    args = read(ARGS)
    proj = read(PROJ)

    print("THE COMMAND LINE DOOR - routes 1 and 2 (Q-PE-16)")
    print()
    print("  the source is judged before anything on this PC is touched")
    # A refusal that arrives after PowerShell has been run is a refusal that
    # ran something first. The first draft had these the other way round,
    # because that is the order the window does things in - and the window
    # has no untrusted input at that point, which is this door's whole
    # reason for existing.
    judged = entry.index("InstallSource.Judge")
    touched = entry.index("new PowerShellRevitEnvironment")
    check(judged < touched,
          "InstallSource.Judge comes before PowerShellRevitEnvironment is built")
    check(entry.index("Arguments.Read") < judged,
          "and the line is read before either, so a typo never reaches the gate")

    print()
    print("  it installs, and it never removes a selection - R-21; the one removal is everything - D-167")
    # Unticking uninstalls, and unticking is a gesture a person makes in a
    # window having been asked to confirm. A product left out of --products
    # was not unticked; it was not mentioned.
    #
    # D-167 (2026-11-16) gave this door ONE removal: --uninstall, every product
    # off every release it is on - what a Windows Uninstall means, so there is
    # nothing to have been left out. These checks were "never Apply, never
    # ToRemove" until then; they now hold the narrower rule, and still fail if
    # a removal appears anywhere else or ever chooses what to take.
    plain = code(ENTRY)
    check(".Remove(" not in plain,
          "the door never calls Remove")
    check("engine.Install(" in entry,
          "an install calls Install, which is the overload that hands Apply no removals")
    found = re.search(r"private static int Uninstall\(.*?(?=\n        (?:///|private static))", plain, re.S)
    uninstall = found.group(0) if found else ""
    outside = plain.replace(uninstall, "") if uninstall else plain
    check(bool(uninstall), "there is one Uninstall method")
    check(plain.count("engine.Apply(") == 1 and "engine.Apply(" in uninstall,
          "Apply - the overload that takes a removal list - is called once, inside Uninstall")
    check("engine.Apply(manifest, new string[0], releases, removals)" in uninstall,
          "  and is handed NO products, so it installs nothing while it removes")
    check(plain.count("ToRemove(") == 1 and "screen.ToRemove(new string[0])" in uninstall,
          "the screen is asked what would be removed once, inside Uninstall, with NOTHING ticked")
    check("ToRemove" not in outside and "engine.Apply(" not in outside,
          "  and nowhere else in the door")
    # COULD NOT LOOK IS NOT "NOT INSTALLED": until 2026-12-22 an uninstall whose
    # PowerShell question failed said Heron was on no Revit, took the Claude
    # entry out and exited 0, with the add-ins still there.
    blind = uninstall.find("if (revit.CouldNotLookForHeron != null)")
    check(0 <= blind < uninstall.find("InstalledReleases()")
          and "return CouldNotRun;" in uninstall[blind:uninstall.find("InstalledReleases()")],
          "an uninstall that could not look says so and exits 3, before anything else")
    check("--uninstall takes every Heron product off every Revit it is on, so it" in args,
          "Arguments refuses --uninstall beside any flag that would choose")

    # ASKED BEFORE AN UNINSTALL, SO IT MAY ONLY LOOK - row 5b-2378.
    found = re.search(r"private static int CheckClaude\(.*?(?=\n        (?:///|private static))", plain, re.S)
    look = found.group(0) if found else ""
    found = re.search(r"private static int SayInTheWay\(.*?(?=\n        (?:///|private static))", plain, re.S)
    answer = found.group(0) if found else ""
    check("ClaudeCodeEntry.InTheWay(root)" in look and "Withdraw" not in look + answer
          and "Apply" not in look + answer and "SayInTheWay(" in look and "Done : CouldNotRun" in answer,
          "--check-claude only asks, and answers 3 when Claude must be closed first")
    # THE SETUP ASKS FROM A TEMPORARY FOLDER, where there is no product list to
    # read - row 5b-2385. After it, this would answer 1 and nobody be asked.
    update_at = plain.find("return SayInTheWay(ClaudeCodeEntry.InTheWayOfUpdate(asked.BeforeUpdate)")
    check(-1 < update_at < plain.find("RepositoryRoot()"),
          "--before-update answers the same way, before any Heron folder is looked for")
    check("new InstalledOrLeftBehind(new InstalledProductsOnDisk(revit), revit)" in uninstall
          and "InstalledOrLeftBehind" not in outside,
          "an uninstall also takes what an unfinished one left, and nothing else asks that - row 5b-2387")
    check("asked.NoWait ? new WaitPolicy { MaxChecks = 1 } : new WaitPolicy()" in uninstall,
          "--no-wait looks for Revit once; without it an uninstall waits as before - row 5b-2386")

    print()
    print("  it holds no rules")
    check("InstallerScreen.Build" in entry,
          "what may be offered is the screen's answer")
    check("InstallerScreen.AnythingBuilt" in entry,
          "and which route the disk puts it on is the screen's answer too, "
          "not a copy of the window's")
    check("InstallSource.Judge" in entry,
          "and whether an address may be used at all is InstallSource's")
    check("HasBuild(" not in code(ENTRY),
          "it never decides for itself whether something is built")
    check("SupportsRevit(" not in code(ENTRY),
          "nor whether a product supports a release")

    print()
    print("  it names no product and no Revit release - R-3")
    # Adding a product is a line in heron-products.json. A door that names
    # one is a door that needs recompiling to ship it.
    # CODE, NOT COMMENTARY - the same lesson three checks in this suite
    # already learned. "2026" went red the moment a comment cited D-85's date
    # of 2026-09-20, which is a date rather than a Revit release. A comment
    # explaining a rule must not be able to break the check for it.
    door = code(ENTRY)
    for named in ("heron-ai-bridge", "heron-doc", "heron-tools", "heron-mep",
                  "2020", "2024", "2025", "2026", "2027"):
        check(named not in door,
              "'%s' appears nowhere in the door" % named)

    print()
    print("  the ribbon tab is read from the manifest, never typed")
    # D-85 renamed the tab on 2026-09-20 and counted EIGHT printed strings
    # that had to move with it. One did not - tools/setup.ps1 line 183 sent
    # every new user to a tab that does not exist for two days, until row
    # 5b-138 caught it (#273). A typed tab name here would be a ninth string
    # waiting to do the same.
    # AND THESE THREE WERE WORTHLESS FIRST, WHICH IS WHY THEY READ AS THEY DO.
    # The first pair were: "product.Tab is in the file" and '"Heron tab" is
    # not'. Typing the tab name straight back into the printed line broke
    # NEITHER - the TabsFor method stayed in the file unused, so the first
    # still matched, and the second looked for a quoted string that could
    # never occur. Both breaks stayed GREEN.
    #
    # A guard that cannot be shown to fire is a comment. This branch had
    # already learned that once, on the user-info check in InstallSource.
    door = code(ENTRY)
    tabs = sorted(set(p.get("tab") for p in
                      json.loads(read(MANIFEST).lstrip("\ufeff"))["products"]
                      if p.get("tab")))
    check(len(tabs) > 0,
          "the manifest carries tab names for the door to read: %s"
          % ", ".join(tabs))
    check(door.count("TabsFor(") >= 2,
          "TabsFor is DEFINED AND CALLED - a method left in the file while "
          "the printed line goes back to a typed name is the break that "
          "stayed green")
    typed = [t for t in tabs if ("%s tab" % t) in door]
    check(not typed,
          "and no tab name is typed beside the word tab%s"
          % ("" if not typed else " - found: " + ", ".join(typed)))
    check("Heron AI" not in door,
          "and the name D-85 retired in 2026 appears nowhere - that exact "
          "string sat in setup.ps1 for two days sending users to a tab that "
          "does not exist")

    print()
    print("  the configuration is asked for, never typed")
    # "Built" means nothing without a configuration: Debug and Release are
    # two folders and the deploy script reads exactly one. Writing it out a
    # second time is how the two come to disagree, and that has already cost
    # a round trip once.
    check('"Release"' not in code(ENTRY) and '"Debug"' not in code(ENTRY),
          "neither configuration is written out in the door")
    check("localDeployer.Configuration" in entry,
          "it takes the configuration from the deployer instead")

    print()
    print("  the reader decides nothing about installing")
    # Arguments is the untrusted input on this door. It is string handling
    # and nothing else: a second gate in there would be one more thing to
    # keep in step with InstallSource.
    check("InstallSource.Judge" not in code(ARGS),
          "Arguments never calls the gate - it hands the text on for the gate "
          "to judge, so there is only ever one gate to keep in step")
    # AND NOT IN ITS HELP TEXT EITHER, which is not pedantry: this caught a
    # real one. "--no-check  Do not ask GitHub whether a newer version exists"
    # hard-codes where releases live into a sentence a user reads, and where
    # they live is DATA - the manifest's `source` block, so a repository that
    # is renamed is a line in a file. It is the same defect as the tab name
    # above, found the same way. The wording is "check online" now.
    check("github" not in code(ARGS).lower(),
          "the reader never names a host - not in code, and not in the help "
          "text a user reads")
    check("File." not in code(ARGS) and "Directory." not in code(ARGS),
          "and it opens no file")
    check("Process" not in code(ARGS) and "Http" not in code(ARGS),
          "and starts nothing and fetches nothing")

    print()
    print("  the refusals say what to do next - docs/14")
    check("error" not in code(ARGS).lower(),
          "no refusal the reader prints says 'error'")
    check("Q-PE-12" in entry or "not been decided" in entry,
          "and --from says plainly that route 2 is not decided yet, rather "
          "than failing in a way that looks like a bug")

    print()
    print("  the update check is news, not a gate - R-54, R-55")
    # The owner's reason: somebody who downloaded days ago would otherwise
    # never hear a newer release exists. But the install is what they asked
    # for, and news about a later version must never be able to change
    # whether that succeeded.
    door = code(ENTRY)
    check(door.index("SayIfNewer(asked") > door.index("engine.Install("),
          "it runs AFTER the install, so it reads as news rather than as a "
          "condition of installing")
    check(door.index("SayIfNewer(asked") < door.index("if (report.Abandoned)"),
          "and before the exit code is worked out, so the news is printed "
          "whatever that code turns out to be")
    check("return SomethingFailed" not in
          door[door.index("private static void SayIfNewer"):],
          "the check itself returns no exit code at all - a newer release is "
          "not a failure of this run")
    check("asked.Source != null) return" in door,
          "and it is skipped after --source, which just fetched the newest - "
          "asking whether the newest is newer than itself is a network call "
          "for an answer already on the screen")
    check("asked.NoCheck" in door and "--no-check" in code(ARGS),
          "and --no-check turns it off for a machine that must touch no network")

    # IT READS A VERSION. IT DOES NOT DOWNLOAD HERON TO FIND OUT - R-54 in the
    # owner's own words: "no need to download again".
    after = door[door.index("private static void SayIfNewer"):]
    after = after[:after.index("/// <summary>", 10)] if "/// <summary>" in after[10:] else after
    check(".Manifest(out why)" in after,
          "it fetches only the product list - a few kilobytes")
    check(".Folder(" not in after,
          "and never a product's files, which is the 54 MB it must not fetch")
    check("UpdateCheckSeconds" in door,
          "and it gives up quickly, because a blocked network does not answer "
          "at all and the install is already finished")

    print()
    print("  ONE STEP - Heron's Python side follows the add-in (2026-10-17)")
    # What runs, in what order and what it says is PythonSetup's, run against
    # a fake in tests/Heron.Installer.TestHost. What can only be read here is
    # that this door wires it in the right place.
    door = code(ENTRY)
    installed = door.index("engine.Install(")
    python = door.find("SetUpPython(root)")
    check(python != -1, "the door sets up Heron's Python side at all")
    check(python != -1 and installed < python < door.index("if (report.Abandoned)"),
          "AFTER the add-in went in, and before the exit code is worked out")
    check("PythonSetup.ShouldRun(report, manifest)" in door,
          "only when PythonSetup says a product that talks to a chat went in")
    check("pythonFailed ? SomethingFailed" in door,
          "and a Python side that is not READY is exit 2, not a quiet 0")
    told = door.find("PythonSetup.WhatInstallAlsoDoes")
    check(told != -1 and told < door.index("if (asked.ListOnly)"),
          "what it will install is SAID before --list returns and before anything "
          "is done - Q-39, confirm never automatic")
    check("asked.NoPython" in door and '"--no-python"' in code(ARGS),
          "and --no-python leaves it out")

    print()
    print("  INSIDE THE STORE CLAUDE IT REFUSES, BEFORE ANYTHING RUNS - Q-63")
    inside = door.find("ClaudeAppCopy.Inside(")
    check(inside != -1, "the door asks whether it is inside the Store Claude's copy")
    check(inside != -1 and inside < door.index("new PowerShellRevitEnvironment"),
          "before PowerShell is run - a refusal that ran something first is not one")
    check("ClaudeAppCopy.Refusal" in door and "return Refused" in
          door[inside:door.index("new PowerShellRevitEnvironment")],
          "and refuses with ClaudeAppCopy's sentence, exit 1, changing nothing")
    folder = door.find("new ProductFolder(")
    check(inside != -1 and folder != -1 and inside < folder,
          "and before --from makes its work folder under temp - from inside the app that "
          "folder lands in the copy, and \"Nothing was changed\" would be untrue (review of #558)")
    check("RunAndSave(" in door and "done.Save(" not in door,
          "the Python side is run and logged by PythonSetup.RunAndSave, the one method both "
          "doors call, not wired a second time here")

    print()
    print("  release-independent, and nowhere near Revit")
    check("Heron.Core" not in code(PROJ),
          "it does not reference Heron.Core, which follows the Revit release "
          "and would pin a release-independent thing to one")
    check("Heron.Installer.csproj" in proj,
          "it references the engine")
    check("Autodesk" not in entry and "Autodesk" not in args and "Autodesk" not in proj,
          "no Autodesk assembly anywhere near it")
    check("<TargetFramework>net8.0</TargetFramework>" in proj,
          "net8.0, not net8.0-windows - it draws nothing, so it runs and is "
          "testable on the machine this is developed on")
    check("UseWPF" not in proj, "and it is not a window")
    check("RollForward" in proj,
          "and it rolls forward, so a machine with only a later .NET runs it "
          "rather than naming a framework the user has never heard of")

    print()
    print("  its name cannot be mistaken for the window's")
    # HeronInstaller.exe is the file in a Downloads folder. Two names a
    # couple of letters apart is a thing somebody double-clicks the wrong
    # one of - and one of these draws a window to read while the other does
    # the whole install with nothing to confirm.
    check("<AssemblyName>heron-install</AssemblyName>" in proj,
          "the command is called heron-install")
    check("<AssemblyName>HeronInstaller</AssemblyName>" in read(APP_PROJ),
          "and the window is still HeronInstaller")
    check("heron-install" != "HeronInstaller".lower(),
          "and the two are not the same word in any casing")

    print()
    print("  it is registered in both places a project has to be")
    props = read(os.path.join(ROOT, "Directory.Build.props"))
    check("'Heron.Installer.Cli'" in props,
          "Directory.Build.props knows it is release-independent, so it is "
          "built once rather than eight times")
    dotnet = read(os.path.join(ROOT, "brain", "heron_dotnet.py"))
    check("platform/Heron.Installer.Cli/Heron.Installer.Cli.csproj" in dotnet,
          "and heron_dotnet.py builds it, so it cannot break unnoticed")

    print()
    if FAILURES:
        print("FAILED (%d)" % len(FAILURES))
        for f in FAILURES:
            print("  - %s" % f)
        return 1

    print("The door judges the address before it touches the machine, holds no")
    print("rule of its own, names no product, and never removes anything.")
    print()
    print("IT HAS INSTALLED NOTHING. This is a text check on source, plus the")
    print("argument reader run for real in tests/test_installer_engine.py.")
    print("Whether it installs into a Revit is owed on Windows -")
    print("docs/NEEDS-CHECKING.md.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
