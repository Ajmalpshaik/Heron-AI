# Needs checking — Group UD

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-26 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group UD - installing, updating and removing Heron with a real Setup - BUILT, NOT RUN (2026-12-26)

**Tracked as GitHub issue [#2290](https://github.com/Ajmalpshaik/Heron-AI/issues/2290) since 2026-12-26** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** pull request [#2283](https://github.com/Ajmalpshaik/Heron-AI/pull/2283) changed the uninstaller and the installer's window, and the
repair of rows [5b-2385](../fragment-issues/row-5b-2385.md), [5b-2386](../fragment-issues/row-5b-2386.md) and
[5b-2387](../fragment-issues/row-5b-2387.md) changed the update, the wait and what a second uninstall clears (UD5, UD7, UD12 to UD18).
Pull request [#2302](https://github.com/Ajmalpshaik/Heron-AI/pull/2302) changed how a refusal is shown (UD19 and UD20, [row 5b-2393](../fragment-issues/row-5b-2393.md)). Only
a real Setup on a real Windows shows whether they do it.

**What has been checked, and where:** the installer's rules ran in a test program on Windows, its window was drawn there with a made-up
Revit, and the Setup's script was read as text. **No real Setup, install or uninstall was run, and nothing here is a proof.**

**Where:** **a test PC, never the PC somebody works on**: these steps remove Heron. It needs Windows, Claude Code and one
Revit from 2020 on; UD10 needs a Revit on another drive. The Setup is built from the newest `main`. No model is needed.

| ID | Do this | Pass looks like |
|---|---|---|
| **UD1** | **Claude open at an uninstall.** Install with the Claude tick, leave Claude open, uninstall. Then close Claude and uninstall again | First: *Close Claude first*, and nothing has changed. Second: everything goes, Heron's entry in Claude Code too. **Must refuse:** the first one never goes on with Claude open. |
| **UD2** | **The command by hand.** As UD1, but with Claude open run `claude mcp remove heron -s user`, then uninstall | The uninstall goes on: Heron is no longer in Claude Code, so Claude need not be closed. |
| **UD3** | **Heron not in Claude Code.** Install without the Claude tick, leave Claude open, uninstall | It goes through. **Must stay silent:** Claude is not mentioned. |
| **UD4** | **Claude opened in between.** Start an uninstall with Claude closed, and open Claude while the question about what will go is on the screen. Answer Yes | The box at the end names what is left and the one command that removes it, and nothing else. |
| **UD5** | **A held file.** Hold one file of the add-in in one Revit year open in another program, and uninstall. Then let it go and uninstall again | First: *Heron AI is still on this PC*; Heron's folder, its uninstaller and its row in Installed apps stay, and the exit code is not 0. Second: it finishes, and **that year's Addins folder holds no Heron folder and no Heron `.addin` file** ([row 5b-2387](../fragment-issues/row-5b-2387.md)). |
| **UD6** | **Silent.** Uninstall with `/VERYSILENT` and Claude open. Install again, hold a file as in UD5, and uninstall silently | First: it finishes with no box. Second: it stops, with no box and an exit code that is not 0. |
| **UD7** | **Revit opened late.** Start an uninstall, open Revit while *Remove it now?* is on the screen, and answer Yes. Press **Retry** with Revit still open, then close Revit and press **Retry** again | At once: *Heron AI is waiting for Revit to be closed*, naming that Revit ([row 5b-2386](../fragment-issues/row-5b-2386.md)). The same box the second time; then it finishes. **Must stay silent:** no box says that something is left when nothing is. |
| **UD8** | **Closing the installer's window.** Close it while it waits for Revit; again while it installs, answering No and then Yes; then sign out of Windows while it installs | Waiting: it closes with no question. Installing: one question; No goes on, Yes stops. Signing out is not held up. |
| **UD9** | **A small screen.** At 150 and at 200 per cent, and on a second screen, install until the report is long | The window stays on its screen, and its buttons are in sight all the time. |
| **UD10** | **Revit on another drive.** Install Heron, open that Revit during an install, then uninstall | That Revit is listed, installed into, seen as open, and cleared. **Must refuse:** nothing is copied while it is open. |
| **UD11** | **From the last release.** Install 0.5.0, then the new Setup over it, then UD1 and UD5 again | The same answers as on a clean install. |
| **UD12** | **Cancel in that box.** As UD7, but press **Cancel** | Heron is as it was: its tab opens in Revit, its row stays in Installed apps, and a second uninstall works. |
| **UD13** | **Silent, with Revit opened late.** As soon as `/VERYSILENT` has started, open Revit; close it two minutes later | No box at any time. It goes on by itself once Revit is closed. |
| **UD14** | **Claude open at an update.** Install 0.5.0 with the Claude tick, leave Claude open with a Heron chat, and run the new Setup. Press *look again* with Claude still open, then *Cancel the update*. Run it again, close Claude, and press *look again* | *Close Claude first* both times, before the copying bar moves. After Cancel: the old Heron still answers and no file in its folder is newer. After closing Claude: it updates ([row 5b-2385](../fragment-issues/row-5b-2385.md)). |
| **UD15** | **Update anyway.** As UD14, but press *Update anyway* | It finishes. **Write down** what the open chat does when it asks Heron something, and whether a new chat answers. |
| **UD16** | **Who is not asked.** A first install with Claude open; an update with Claude closed; an update with Claude open and Heron not in Claude Code | None of the three mentions Claude before copying. **Must stay silent.** |
| **UD17** | **A silent update with Claude open.** Run the new Setup with `/VERYSILENT` over an installed Heron | No box, exit code 0, and `setup-report.txt` in Heron's folder says that Claude was open. |
| **UD18** | **Your own file in Heron's folder.** Put a text file of your own in the add-in's folder of one Revit year, hold one of Heron's files as in UD5, uninstall, let it go, uninstall again | Second: Heron's files are gone, your file is still there, and the report names it. **Must refuse:** nothing of yours is deleted. |
| **UD19** | **A second copy of the add-in.** Copy `Heron.addin` in the Addins folder of one Revit year to `Heron-copy.addin`, beside it. Run the new Setup for that year. Then delete the copy and install again | The window shows the whole reason, from its first words: that Revit already has another manifest that loads Heron, the path of the copy, what to remove, and *Nothing was changed*. Without the copy it installs. **Must refuse:** with the copy there, no file in that year's Heron folder is newer. |
| **UD20** | **Revit opened while it installs.** Two Revit years: start the install, and open the second Revit while the first is being copied | *That Revit is open. Close it, then press Install again.* If the window waits for Revit instead and never says it, write that down. **Must refuse:** nothing is copied for the Revit that is open. |

Nothing here signs or promotes anything.
