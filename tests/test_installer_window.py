#!/usr/bin/env python3
# Heron-Agent:  none
# Heron-Step:   18
# Heron-Status: DRAFT
# Heron-Since:  0.1.0
# Heron-Layer:  test
# See docs/29-metadata-standard.md

"""
The installer window, checked the only way a Linux machine can check a window.

WHAT THIS PROVES
----------------
Not that it looks right. It is WPF and nothing here has drawn a pixel. What it
proves is the thing a screenshot would NOT show:

    the window holds no rules - every one of them is in InstallerScreen,
      which tests/test_installer_engine.py runs against a fake Revit
    no product is named in it, so adding one is a line in the manifest - R-3
    there is no Update button and no Repair button - R-23a
    the reason a row is greyed out is PRINTED, not only in a tooltip - R-10
    a row's own text WRAPS rather than clipping in silence - AB1, row 5b-97
    a RELEASE with no build is greyed and the reason is PRINTED, not hovered
    Close Revit first is built BEFORE the Install button, not after a failure
      and worked out again when a run starts and ends - row 5b-1068
    the waiting happens off the window's thread, so it cannot freeze

WHAT IT CANNOT PROVE
--------------------
That the window appears, that it is readable, or that Install works. Those are
rows AB1 to AB7 in docs/NEEDS-CHECKING.md and need the owner's PC.

    python tests/test_installer_window.py
"""

import io
import json
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
APP = os.path.join(ROOT, "platform", "Heron.Installer.App")
WINDOW = os.path.join(APP, "InstallerWindow.cs")
ENTRY = os.path.join(APP, "Program.cs")
PROJ = os.path.join(APP, "Heron.Installer.App.csproj")
SCREEN = os.path.join(ROOT, "platform", "Heron.Installer", "InstallerScreen.cs")
MANIFEST = os.path.join(ROOT, "platform", "heron-products.json")

FAILURES = []


def check(condition, what):
    print("  %s  %s" % ("ok  " if condition else "FAIL", what))
    if not condition:
        FAILURES.append(what)


def read(path):
    return io.open(path, encoding="utf-8").read()


def code_of(text):
    """The C# with its comments taken out, so a comment cannot pass a check."""
    text = re.sub(r"/\*.*?\*/", "", text, flags=re.S)
    return "\n".join(line for line in text.split("\n")
                     if not line.lstrip().startswith("//"))


def main():
    for path in (WINDOW, ENTRY, PROJ, SCREEN):
        if not os.path.exists(path):
            print("FAILED  %s is missing" % path)
            return 1

    window = read(WINDOW)
    entry = read(ENTRY)
    proj = read(PROJ)
    screen = read(SCREEN)
    manifest = json.loads(io.open(MANIFEST, encoding="utf-8-sig").read())

    window_code = code_of(window)
    entry_code = code_of(entry)
    screen_code = code_of(screen)

    print("NOT ONE PRODUCT IS NAMED - R-3, and the whole point of the design")
    # Adding Heron Structure next year must be a line in the manifest and
    # never a rebuild of the installer. A single id written into the window
    # is that promise broken, and it would not look wrong on screen.
    # THE HEADING'S OWN NAME IS EXEMPT, and only that. It is "Heron", which
    # is the platform's name, the window's title and the namespace these
    # files sit in - a check that refused it would be a check about the word
    # rather than about the product. Every other id and name is a product,
    # and a product named in here is R-3 broken.
    heading = None
    for product in manifest["products"]:
        if not product.get("partOf") and not product.get("folder"):
            heading = product["id"]

    for product in manifest["products"]:
        if product["id"] == heading:
            continue
        for where, text in (("the window", window_code),
                            ("the entry point", entry_code),
                            ("the screen model", screen_code)):
            check(product["id"] not in text,
                  "%s never says %r" % (where, product["id"]))
        check(product["name"] not in window_code,
              "the window never says %r either" % product["name"])

    print()
    print("THE WINDOW DECIDES NOTHING - every rule is where it can be tested")
    for rule, why in [
        ("CanBeTicked", "whether a row may be ticked"),
        ("WhyNot", "the sentence saying why it may not"),
        ("IsPiece", "whether it is drawn under a heading"),
        ("ToInstall", "what a tick actually installs"),
        ("ChosenReleases", "which Revit releases were chosen"),
    ]:
        check(rule in screen_code,
              "%s is decided by InstallerScreen" % why)
    check("MayBeOffered" not in window_code and "SupportsRevit" not in window_code,
          "and the window asks a product NOTHING directly")
    check("HeronProduct" not in window_code,
          "it never touches a product at all - only the rows it was handed")
    check("row.IsPiece" in window_code and "PartOf" not in window_code,
          "so what is drawn under what is TOLD to it, not worked out")

    print()
    print("No Update button and no Repair button - R-23a, Stage 4 item 3b")
    # Every Content= string in the file, which is every word the window
    # puts on a control. Update and Repair must be in none of them.
    contents = re.findall(r'Content\s*=\s*"([^"]+)"', window)
    check("Install" in contents and "Close" in contents,
          "Install and Close are both there")
    offered = [c for c in contents
               if "update" in c.lower() or "repair" in c.lower()]
    check(not offered,
          "and nothing says Update or Repair: %s"
          % (", ".join(offered) if offered else "nothing does"))
    # THREE SINCE 2026-11-08 - R-21 as the owner amended it: Install, Close,
    # and Remove Heron, which is drawn ONLY with no product tick boxes and
    # only when something is installed. R-23a still holds: none of the three
    # is Update or Repair (checked just above).
    check("new Button" in window and window.count("new Button") == 3,
          "there are exactly three buttons: Install, Close, Remove Heron")
    remove_at = window.find('Content = "Remove Heron"')
    gate = window.rfind("if (screen.OneChoice && screen.AnythingInstalled)", 0,
                        remove_at if remove_at != -1 else 0)
    check(remove_at != -1 and gate != -1 and remove_at - gate < 400,
          "and Remove Heron is drawn only when there are no product ticks "
          "and something is installed (R-21, amended 2026-11-08)")
    check("IfYouInstallAgain" in window,
          "and an installed product is told what Install will do instead")

    print()
    print("A greyed row says why in WORDS, not only in a tooltip")
    check("ToolTip" in window, "the reason is on the tooltip")
    check(window.index("ToolTip") < window.index("row.WhyNot != null"),
          "and printed as well, because nobody hovers over a row they "
          "cannot tick")

    print()
    print("A row's own text WRAPS, so it cannot be clipped in silence - AB1")
    # AB1 FAILED ON A REAL MACHINE on 2026-09-21 and was fixed the same day
    # (#235): the tick box carried a bare string, the window is a fixed 620
    # wide with ResizeMode.CanMinimize, and the AI Bridge row lost its last
    # word with NO ellipsis - "The three buttons that exist today." rendered
    # as "...that exist", which still reads as a finished sentence.
    #
    # WHETHER IT LOOKS RIGHT NEEDS WINDOWS and this suite says so at the top.
    # WHETHER IT CAN WRAP AT ALL DOES NOT. Nothing held the fix: reverting to
    # `Content = row.Name + "    " + row.Description` compiles, passes every
    # suite, and clips again on a machine nobody is watching. Row 5b-97.
    # SEARCHED FROM THE TICK BOX, not from the top of the file. Every other
    # block in this window already wraps, so a bare find() returns the FIRST
    # one - which sits above the tick box and made this check red against the
    # fixed file. The occurrence that matters is the one inside this block.
    #
    # AND FROM THE PRODUCT LIST, not from the first CheckBox in the file.
    # ReleaseList() is built above ProductList() and makes a `var tick = new
    # CheckBox` of its own, so every anchor below was landing on the RELEASE
    # box and the block being read spanned both. It passed either way, which
    # is the shape of a check that is not checking. Narrowed 2026-09-21 while
    # the release box was being given its own greying rule - a tightening, and
    # nothing in this section was relaxed to make anything pass.
    products_at = window.find("private UIElement ProductList()")
    check(products_at != -1, "the product list is built in its own method")
    tick = window.find("var tick = new CheckBox",
                       products_at if products_at != -1 else 0)
    enabled = window.find("IsEnabled = row.CanBeTicked", tick if tick != -1 else 0)
    wraps = window.find("TextWrapping = TextWrapping.Wrap",
                        tick if tick != -1 else 0)
    # BOTH ENDS FIRST - str.find gives -1 for a string that is not there, and
    # -1 is less than every real position, so a bare ordering check passes
    # LOUDEST when the thing it guards has been deleted. Row 5b-79 paid for
    # that lesson in the suite next door.
    check(tick != -1, "the tick box is built here at all")
    check(wraps != -1,
          "and something in this window wraps its text rather than clipping")
    check(tick != -1 and enabled != -1 and wraps != -1
          and tick < wraps < enabled,
          "and it is THE TICK BOX's own content that wraps, between the "
          "CheckBox and its IsEnabled - not some other block further down")
    # ASKED OF THE TICK BOX, NOT OF THE FILE. `AB1` is named elsewhere in
    # this window too, so a plain `in window` passed against the version
    # that had NOT been fixed - a check that is true either way is not a
    # check. The block itself is what these three are about.
    block = window[tick:enabled] if -1 not in (tick, enabled) else ""
    check("Content = new TextBlock" in block,
          "the content is a TextBlock, not a bare string - a string cannot "
          "wrap and clips without an ellipsis")
    check("AB1" in block,
          "and the block names the row that found it, so the next person to "
          "tidy this knows it was measured rather than guessed")
    # THE FIX THAT WAS REJECTED, kept so it is not tried again. Widening to
    # fit today's longest line clips the next one just as quietly, and R-3
    # promises adding a product is a line in a file.
    check("Widening" in block or "widened" in block,
          "and it records why widening the window was refused")

    print()
    print("A RELEASE WITH NO BUILD IS GREYED, and says why UNDERNEATH - R-10")
    # FOUND BY WATCHING THE OWNER USE THE WINDOW, 2026-09-21. Every Revit on
    # the PC could be ticked whether or not anything had been built for it,
    # and the only way to find out was to press Install and read the refusal.
    # He hit that five times in one evening. The product rows have carried
    # their reason since Stage 4; this is the same rule on the row above them.
    #
    # WHAT IS CHECKED HERE IS THE DRAWING, AND ONLY THAT. Whether a release
    # IS greyed is InstallerScreen's decision and is run against a fake disk
    # by tests/test_installer_engine.py; what this file can say is that the
    # window reads that decision rather than making one, and that the sentence
    # reaches the screen rather than only a tooltip.
    releases_at = window.find("private UIElement ReleaseList()")
    check(releases_at != -1, "the release list is built in its own method")
    release_block = window[releases_at:products_at] if -1 not in (releases_at, products_at) else ""
    check("IsEnabled = release.CanBeTicked" in release_block,
          "the release tick box is greyed by the SCREEN's decision")
    check("ToolTip = release.WhyNot" in release_block,
          "and the reason is on its tooltip")
    # A TOOLTIP ON A DISABLED CONTROL DOES NOT SHOW. WPF's
    # ToolTipService.ShowOnDisabled is false by default, so the line above
    # would be invisible on exactly the boxes it is for. Read from the
    # documentation, not from a window - nothing here draws one - which is why
    # the printed sentence below is what actually carries R-10.
    check("ToolTipService.SetShowOnDisabled" in release_block,
          "and the tooltip is told to show on a disabled box, or it would not")
    check("release.WhyNot != null" in release_block
          and "Small(release.WhyNot" in release_block,
          "AND PRINTED as well - nobody hovers over a box they cannot tick")
    # The window must not work it out for itself. A release is greyed when no
    # product that could go into it has a build, and that rule is only
    # provable where it can be run against a fake disk.
    check("HasBuild" not in window_code and "BuildsOnDisk" not in window_code,
          "and the window never asks a disk anything - it draws what it was "
          "handed")
    check("CanBeTicked" in screen_code and "IProductBuilds" in screen_code,
          "the rule itself is in InstallerScreen, where it can be tested")
    # A GREYED RELEASE MUST NOT BE SENDABLE either, the same defensive rule
    # the product rows already have: the window should not be able to send
    # one, and the screen model is what makes that true rather than trusting
    # it.
    chosen = screen_code.find("public IReadOnlyList<string> ChosenReleases()")
    check(chosen != -1, "the screen still decides which releases were chosen")
    guard = screen_code.find("if (!r.CanBeTicked) continue;", chosen if chosen != -1 else 0)
    check(guard != -1 and chosen != -1 and guard > chosen,
          "and it drops a greyed release even if its tick arrives set")

    print()
    print("Close Revit first is BUILT BEFORE the Install button - item 6")
    check("CloseRevitFirst" in window, "the line is in the window")
    check(window.index("screen.CloseRevitFirst") < window.index('Content = "Install"'),
          "and it is added to the page above the button, not after a failure")

    print()
    print("And it is WORKED OUT AGAIN when a run starts and ends - row 5b-1068")
    # Built once when the window opened, it still said "Revit 2026 is open
    # right now" after Revit had closed and the install ended READY. What it
    # says is InstallerScreen's, tested in the engine's suite; this holds the
    # wiring - the window can draw it again, and the run asks it to.
    check(re.search(r"\.Text\s*=\s*_screen\.CloseRevitFirst", window_code) is not None,
          "the window can draw the line again from the screen, after it was built")
    check("RefreshCloseRevitFirst(revit.RunningRevits())" in entry_code,
          "the run works it out again from the Revits open NOW, asked fresh")
    worker = entry_code.find("new Thread(")
    apply_at = entry_code.find("engine.Apply(")
    report_at = entry_code.find("window.Report(report, python)")
    rechecks = [m.start() for m in re.finditer(r"ShowWhatIsOpen\(", entry_code)]
    check(any(worker < at < apply_at for at in rechecks) and worker != -1,
          "when the run starts, on the worker thread - asking Windows is not "
          "done on the window's")
    check(any(apply_at < at < report_at for at in rechecks) and apply_at != -1,
          "and again once the add-in half is done, before the report is shown")

    print()
    print("UNINSTALL IS THE SAME WINDOW, AND IT CONFIRMS FIRST - R-21, R-22")
    # The house rule: anything that deletes must confirm first, stating what
    # will happen and to how much. It is one of the very few dialogs Heron is
    # allowed to show at all, and it is a safety gate rather than an
    # information message.
    check("WhatWillBeRemoved" in window_code,
          "the window asks the screen what would be removed")
    check("MessageBox.Show" in window_code,
          "and confirms before anything is deleted")
    confirm_at = window_code.find("InstallerScreen.WhatWillBeRemoved")
    raise_at = window_code.find("handler(products, releases, removals)")
    check(confirm_at != -1, "the confirmation is built at all")
    check(raise_at != -1, "and the install is still raised as an event")
    check(confirm_at != -1 and raise_at != -1 and confirm_at < raise_at,
          "and the question comes BEFORE the work is handed off, so saying no "
          "stops it rather than undoing it")
    check("MessageBoxResult.No" in window_code,
          "the dialog DEFAULTS TO NO - a delete must not be one stray Enter away")
    check("_screen.ToRemove" in window_code,
          "and what comes off is the screen's decision, not the window's")
    # THE SAFETY PROPERTY WITHOUT WHICH R-21 IS A DISASTER. Rows used to start
    # empty; if unticking removes, then opening the window and pressing
    # Install would have removed everything.
    check("IsChecked = row.Chosen" in window_code,
          "an installed product starts TICKED, so unticking it is deliberate")
    check("Chosen" in screen_code and "InstalledFor" in screen_code,
          "and whether it starts ticked is decided by the screen, where it can "
          "be tested")
    # The button still says Install - R-23a is not loosened by an uninstall
    # path. Since 2026-11-08 (R-21 amended by the owner) the one product's
    # uninstall is a Remove Heron button, and it goes through the SAME
    # safety: the screen's ToRemove, the Yes/No naming what goes, No first.
    remove_handler = window_code[window_code.find("private void OnRemove("):]
    check("_screen.ToRemove(new string[0])" in remove_handler
          and "InstallerScreen.WhatWillBeRemoved(removals)" in remove_handler
          and "MessageBoxResult.No" in remove_handler,
          "Remove Heron asks first, No by default, and the screen decides what goes")
    check("_screen.EverythingOffered()" in window_code
          and "OneChoice" in screen_code,
          "and with no ticks Install sends everything offered, so it never removes")

    print()
    print("A tab's tick moves its pieces, and it is wired AFTER the list exists")
    check("Follow(" in window_code, "the tab and its pieces are tied together")
    # A heading is drawn before its pieces, so wiring it inside the drawing
    # loop finds none of them and quietly does nothing. It was written that
    # way first, on 2026-09-21, and a compile and a screenshot would both
    # have looked right.
    check(window_code.index("foreach (var heading in headings)")
          > window_code.index("panel.Children.Add(line);"),
          "and wired after every row is drawn, not while they are being drawn")
    check("piece.IsEnabled" in window_code,
          "a greyed piece is never moved by it - it cannot be installed")

    print()
    print("Waiting cannot freeze the window - R-38a")
    check("new Thread(" in entry_code,
          "the engine runs off the window's thread")
    check("Dispatcher.Invoke" in entry_code,
          "and comes back onto it to say anything")
    check("Waiting" in window_code,
          "a wait is SAID, because a silent one looks like a hang")

    print()
    print("ONE STEP - the Python side is ASKED in the window and DONE off its thread")
    # 2026-10-17. Pressing Install after reading what it also does is the
    # asking - Q-39 - so the sentence has to be on the page above the button,
    # and it has to be PythonSetup's own rather than one written here.
    told = window_code.find("PythonSetup.WhatInstallAlsoDoes")
    check(told != -1 and told < window_code.index('Content = "Install"'),
          "what Install also does is printed ABOVE the Install button")
    check("new PythonSetup" not in window_code and "ShouldRun" not in window_code,
          "the window neither runs it nor decides whether it runs")
    worker = entry_code.find("new Thread(")
    runs = entry_code.find("setup.RunAndSave(")
    check(worker != -1 and runs > worker,
          "it runs on the worker thread, after the add-in - pip takes minutes")
    check("PythonSetup.ShouldRun(report, manifest)" in entry_code,
          "only when PythonSetup says a product that talks to a chat went in")
    check("window.Report(report, python)" in entry_code,
          "and the window is handed PythonSetup's own lines to print")
    inside = entry_code.find("ClaudeAppCopy.Inside(")
    check(inside != -1 and inside < entry_code.index("new PowerShellRevitEnvironment"),
          "opened from inside the Store Claude it refuses before anything runs - Q-63")

    print()
    print("THE SETUP OPENS THIS WINDOW - D-167, appended 2026-11-16")
    # The owner's word: one installer, and its face is this window. The Setup
    # copies Heron's folder and opens this exe with --from its payload; the
    # Setup's two ticks moved in here, both on. What is held below is the
    # wiring - each piece of WHAT is done is ClaudeCodeEntry's, ProductFolder's
    # or PythonSetup's, tested in the TestHost.
    inside = entry_code.find("ClaudeAppCopy.Inside(")
    refuse = entry_code.find("ProductFolder.WhyNotAHeronFolder(")
    folder = entry_code.find("new ProductFolder(")
    check(-1 not in (inside, refuse, folder) and inside < refuse < folder,
          "--from is refused BY NAME before it is used, and only after the "
          "Store-Claude refusal - its work folder is a write")
    check("files == null ? localBuilds : null" in entry_code,
          "and with the Setup's folder nothing is looked for on the disk")
    install_at = entry_code.find("private static void Install(")
    reads = entry_code.find("window.SetUpAiSide")
    check(reads != -1 and install_at != -1 and reads < install_at
          and "window.AddToClaude" in entry_code[:install_at],
          "both ticks are read in the press, on the window's thread - a tick "
          "box asked from the worker throws")
    check("pythonWanted && !pythonTicked" in entry_code,
          "unticked, the Python side is left out and the report says so")
    report_at = entry_code.find("window.Report(report, python)")
    apply_claude = entry_code.find("ClaudeCodeEntry.Apply(root)")
    check(report_at != -1 and apply_claude > report_at,
          "Heron goes into Claude Code LAST, after the report")
    guard = entry_code.rfind("if (", 0, apply_claude if apply_claude != -1 else 0)
    check(guard != -1 and "claudeTicked" in entry_code[guard:apply_claude]
          and "report.Failed == 0" in entry_code[guard:apply_claude]
          and "!report.Abandoned" in entry_code[guard:apply_claude],
          "and only when ticked and the add-in half failed nowhere - an entry "
          "beside a failed add-in points a chat at a Heron that is not there")
    check("ClaudeCodeEntry.Apply" not in window_code
          and "ClaudeCodeEntry.TickWords" in window_code
          and "ClaudeCodeEntry.WhatTheTickDoes" in window_code,
          "the window only shows ClaudeCodeEntry's words - it never writes")
    check("_claude != null && _claude.IsChecked == true" in window_code
          and "if (offerClaude)" in window_code,
          "the Claude tick is drawn only when offered, and unoffered is NO")
    check("handover != null)" in entry_code,
          "and it is offered only on the Setup's route")

    # A DEVELOPER'S PC - D-167, amended 2026-11-16: "for me only it will from
    # the project". The rule is DeveloperCopy's, run against folders in the
    # TestHost; what is held here is that the window and Claude's entry ask it.
    check("var developer = DeveloperCopy.StepsAsideFor(root);" in entry_code
          and "handover != null && developer == null" in entry_code,
          "on a developer's PC the Claude tick is not offered at all")
    check("DeveloperCopy.Warning(developer)" in entry_code
          and "if (developerWarning != null)" in window_code
          and window_code.index("if (developerWarning != null)")
          < window_code.index('Content = "Install"'),
          "and the window says, BEFORE Install, that the add-in takes the "
          "developer's place in Revit until they deploy again")
    claude_source = code_of(read(os.path.join(ROOT, "platform", "Heron.Installer",
                                              "ClaudeCodeEntry.cs")))
    apply_at = claude_source.find("public static ClaudeStep Apply(")
    aside_at = claude_source.find("DeveloperCopy.StepsAsideFor(heronFolder)", apply_at)
    running_at = claude_source.find("RunningClaudes() > 0", apply_at)
    check(-1 not in (apply_at, aside_at, running_at) and aside_at < running_at,
          "and adding Heron to Claude Code asks it FIRST, so the silent Setup "
          "and heron-install --add-to-claude refuse there too")

    setup_script = os.path.join(ROOT, "platform", "Heron.Setup", "HeronSetup.iss")
    iss = read(setup_script) if os.path.exists(setup_script) else ""
    # Comments out: an .iss line starting with ; is a comment, and so is a
    # "{ ... }" block in [Code] - neither may pass a check. Every such block in
    # this file opens with a brace and a space; a constant like {app} has none.
    iss_code = re.sub(r"\{ .*?\}", "", "\n".join(
        line for line in iss.split("\n") if not line.lstrip().startswith(";")), flags=re.S)
    check(iss != "", "the Setup's script is there")
    run_at = iss.find("\n[Run]")
    run_section = iss[run_at:iss.find("\n[", run_at + 1)] if run_at != -1 else ""
    check(re.search(r'^Filename: "\{app\}\\HeronInstaller\.exe"; '
                    r'Parameters: "--from ""\{app\}\\payload""";.*'
                    r'Flags: nowait; Check: not WizardSilent$', run_section, re.M) is not None,
          "the Setup opens THIS window with --from its payload, and not when silent")
    check(re.search(r'^Name: "\{autoprograms\}\\Heron AI\\Heron Installer"; '
                    r'Filename: "\{app\}\\HeronInstaller\.exe"; '
                    r'Parameters: "--from ""\{app\}\\payload"""', iss, re.M) is not None,
          "and the Start-menu shortcut opens it the same way, or it would "
          "take the download route")
    check("[Tasks]" not in iss_code and "WizardIsTaskSelected" not in iss_code,
          "the Setup has no ticks of its own left - they are in the window")
    for page in ("DisableWelcomePage=yes", "DisableReadyPage=yes", "DisableFinishedPage=yes"):
        check(page in iss, "and no page of its own: %s" % page)
    # DisableReadyPage IS IGNORED when Ready would be the first page (Inno
    # Setup's help), and here it would be - measured 2026-11-16 with a
    # throwaway Setup: it sat on Ready. Only a one-shot timer press moved it,
    # so a second Install button never appears beside the window's.
    changed = iss_code.find("procedure CurPageChanged(")
    check(changed != -1
          and "CreateCallback(@PressInstall)" in iss_code[changed:changed + 400]
          and "not ReadyPassed" in iss_code[changed:changed + 400]
          and "WizardForm.CurPageID = wpReady" in iss_code,
          "and its Ready page is pressed past ONCE, by a timer - DisableReadyPage "
          "alone is ignored when Ready is the first page")
    prepare = iss_code.find("function PrepareToInstall(")
    uninstall = iss_code.find("function InitializeUninstall(")
    check(prepare != -1 and "OpenFromFolder(ExpandConstant('{app}'))" in iss[iss.find("function PrepareToInstall("):]
          and uninstall != -1
          and "OpenFromFolder(ExpandConstant('{app}'))" in iss[iss.find("function InitializeUninstall("):],
          "a Heron window left open from the folder stops the Setup AND the "
          "uninstall before a file is touched - its exe is in that folder")
    curstep = iss.find("procedure CurStepChanged(")
    check(curstep != -1 and "if not WizardSilent then exit;" in iss[curstep:curstep + 600],
          "and heron-install installs by itself ONLY when the Setup runs silent")

    print()
    print("THE UNINSTALLER ASKS ABOUT CLAUDE, AND KEEPS ITSELF WHEN IT FAILS - row 5b-2378")
    # What a run shows is owed on a test PC. What is held here is the order:
    # Claude is asked for before anything goes, and a failure stops the
    # uninstall in the one step where Inno Setup's Abort still keeps the folder.
    ask_at = iss_code.find("function InitializeUninstall(")
    step_at = iss_code.find("procedure CurUninstallStepChanged(")
    asking = iss_code[ask_at:step_at] if -1 not in (ask_at, step_at) else ""
    step = iss_code[step_at:] if step_at != -1 else ""
    claude_at = asking.find("RunHeronInstall('--check-claude', Said, Warned) = 3")
    check(claude_at != -1 and claude_at < asking.find("'--uninstall --list'"),
          "heron-install is asked whether Claude is in the way, before the question")
    silent_at = asking.find("if UninstallSilent then", claude_at if claude_at != -1 else 0)
    stop_at = asking.find("Result := False;", claude_at if claude_at != -1 else 0)
    check(claude_at != -1 and claude_at < silent_at < stop_at < asking.find("'--uninstall --list'"),
          "  a person is told and nothing is removed; a silent uninstall goes on")
    failed_at = step.find("TakeHeronOut(Said, Warned) <> 0")
    abort_at = step.find("Abort;")
    done_at = step.find("if Warned <> '' then")
    check("if CurUninstallStep <> usUninstall then exit;" in step
          and -1 not in (failed_at, abort_at, done_at) and failed_at < abort_at < done_at,
          "an uninstall that failed says so and stops in usUninstall, folder and uninstaller kept")
    check(-1 < step.find("Tell(") < abort_at and "once more" in step[:abort_at],
          "  after saying what to do - Abort itself says nothing")
    check(done_at != -1 and "Tell(" in step[done_at:] and "Warned," in step[done_at:],
          "and what heron-install warned of is shown though the uninstall worked")

    def body(name, code=iss_code):
        """One Pascal function, from its name to the `end;` in the first column."""
        found = re.search(r"^(?:function|procedure) %s\(.*?^end;" % name, code, re.S | re.M)
        return found.group(0) if found else ""

    # SILENT STAYS SILENT. /VERYSILENT alone does not suppress a message box
    # (Inno Setup's help), so every box of the uninstaller is asked for with
    # nobody there in mind: through Tell, or after UninstallSilent was settled.
    tell = body("Tell")
    boxes = "\n".join(body(name) for name in ("InitializeUninstall", "CurUninstallStepChanged"))
    check("Log(Words);" in tell and "if not UninstallSilent then SuppressibleMsgBox(" in tell
          and "SuppressibleMsgBox(" not in boxes
          and re.findall(r"if not UninstallSilent then\n\s*if MsgBox\(", boxes) != [] and boxes.count("MsgBox(") == 1,
          "a silent uninstall waits for nobody: what it says goes to the log")

    print()
    print("AN UNINSTALL THAT MEETS A REVIT OPENED LATE SAYS SO - row 5b-2386")
    take = body("TakeHeronOut")
    quiet_at = take.find("if UninstallSilent then")
    asked_at = take.find("while Result = 3 do")
    check(-1 < quiet_at < take.find("RunHeronInstall('--uninstall', Said, Warned)") < asked_at,
          "silent, heron-install waits for Revit by itself, as it always did")
    check(take.count("RunHeronInstall('--uninstall") == take.count("--no-wait'") + 1 == 4 and asked_at != -1,
          "with somebody there it looks once, and again each time they press Retry - never a hidden wait")
    check("is waiting for Revit to be closed" in take[asked_at:] and "MB_RETRYCANCEL" in take[asked_at:]
          and take.find("<> IDRETRY") < take.find("Abort;") and "Nothing has been removed yet" in take,
          "  the box says it waits for Revit, and Cancel keeps Heron as it is")
    check(-1 < take.find("if Open = '' then", asked_at) < take.find("exit;", asked_at)
          < take.find("SuppressibleMsgBox("),
          "  and only when a Revit is open: 3 is also what it answers when it could not look")

    print()
    print("AN UPDATE ASKS FOR CLAUDE TO BE CLOSED, BEFORE A FILE IS COPIED - row 5b-2385")
    allows = body("ClaudeAllowsUpdate")
    known_by = re.search(r"if not FileExists\(ExpandConstant\('\{app\}\\([^']+)'\)\) then exit;", allows)
    first_at = known_by.start() if known_by else -1
    out_at = allows.find("ExtractTemporaryFile('heron-install.exe');")
    ask_at = allows.find("RunHeronInstallIn(ExpandConstant('{tmp}'), '--before-update \"' + ExpandConstant('{app}') + '\"'")
    check(known_by is not None and os.path.isfile(os.path.join(ROOT, *known_by.group(1).split("\\"))),
          "the file an installed Heron is known by is one Heron has")
    check(-1 < first_at < out_at, "a first install, with no Heron in the folder, asks nothing")
    check(-1 < out_at < ask_at and "= 3 do" in allows[ask_at:],
          "the heron-install in THIS Setup is asked, never the older one it replaces")
    hush_at, box_at = allows.find("if WizardSilent then"), allows.find("TaskDialogMsgBox(")
    check(-1 < ask_at < hush_at < allows.find("exit;", hush_at) < box_at,
          "  silent, it writes it down and goes on before any box")
    check("IDRETRY:" in allows and "IDIGNORE:" in allows and "Result := False;" in allows[box_at:],
          "  a person looks again, updates anyway, or cancels")
    labels = allows[allows.find("['", box_at):allows.find("]", box_at)] if box_at != -1 else ""
    check(-1 < labels.find("look again") < labels.find("anyway") < labels.find("Cancel"),
          "  the three labels in the order Inno Setup wants: Retry, Ignore, Abort")
    check(re.search(r"else if not ClaudeAllowsUpdate\(\) then\s+Result := 'The update was cancelled, and Heron is as it was",
                    body("PrepareToInstall")) is not None,
          "and cancelling stops the Setup before anything is copied or deleted")
    check("if ClaudeWasOpen <> '' then" in body("CurStepChanged"), "a silent update says it in setup-report.txt")
    files_at = iss_code.find("\n[Files]")
    sources = re.findall(r'^Source: "([^"]+)"', iss_code[files_at:iss_code.find("\n[", files_at + 1)], re.M)
    check(sources[:1] == ["{#Stage}\\heron-install.exe"],
          "heron-install stands first in the archive, so unpacking it early unpacks nothing else")
    cli = code_of(read(os.path.join(ROOT, "platform", "Heron.Installer.Cli", "Program.cs")))
    check("(claude.Left ? Console.Error : Console.Out).WriteLine(claude.Said)" in cli,
          "  which is where heron-install writes a Claude entry it had to leave")

    print()
    print("CLOSING ASKS ONCE WHILE FILES CHANGE, AND THE WINDOW STAYS ON ITS SCREEN - row 5b-2379")
    # The rules are InstallerScreen's and run in the TestHost; this is the wiring.
    closing = window_code[window_code.find("protected override void OnClosing("):]
    closing = closing[:closing.find("base.OnClosing(e);")]
    check("_screen.StopQuestion" in closing and "e.Cancel" in closing
          and "MessageBoxResult.No)" in closing,
          "closing asks the screen's question, No first")
    check("_windowsIsEnding ? null" in closing
          and "app.SessionEnding += delegate { window.WindowsIsEnding(); };" in entry_code,
          "  but never while Windows is shutting down")
    starts_at = entry_code.find("engine.OnStarting = delegate")
    ends_at = entry_code.find("window.Finished()")
    check(starts_at != -1 and "window.Started(products.Count == 0)" in entry_code[starts_at:]
          and "if (!open) Thread.Sleep(Timeout.Infinite);" in entry_code[starts_at:],
          "it starts when the engine touches the first file, and a closed window starts nothing")
    check(ends_at > entry_code.find("ClaudeCodeEntry.Apply(root)") > -1,
          "  and ends after the last step, Claude's entry included")
    check("InstallerScreen.TopInside(" in window_code and "MaxHeight = work.Height" in window_code
          and "SizeChanged += delegate { KeepInside(); };" in window_code,
          "every time it grows it is held to its own screen")
    check("DockPanel.SetDock(buttons, Dock.Bottom)" in window_code
          and "page.Children.Add(buttons)" not in window_code,
          "and the buttons stand below the part that scrolls, never in it")

    print()
    print("It is a window and nothing else")
    check("<UseWPF>true</UseWPF>" in proj, "WPF")
    check("net8.0-windows" in proj, "on net8.0-windows, which WPF needs")
    check("Heron.Installer.csproj" in proj,
          "and it references the engine rather than repeating it")
    check("InstallPlan" not in window_code and "InstallEngine" not in window_code,
          "the window itself never touches the plan or the engine")
    check("_remove.IsEnabled = report.Removed == 0 || report.Failed > 0;" in window_code,
          "Remove Heron stays off after a removal that worked - the screen was read before it")
    check("RollForward" in proj,
          "and it rolls forward, so a machine with only a later .NET still "
          "runs it rather than asking the user to install one")

    print()
    if FAILURES:
        print("FAILED (%d)" % len(FAILURES))
        for f in FAILURES:
            print("  - %s" % f)
        return 1

    print("The window holds no rules, names no product, has no Update button,")
    print("and says what it cannot offer rather than leaving a grey tick box.")
    print()
    print("NO PIXEL HAS BEEN DRAWN. This is a text check on WPF source from a")
    print("Linux machine. Whether the window appears, is readable, and installs")
    print("anything is owed on Windows - AB1 to AB7 in docs/NEEDS-CHECKING.md.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
