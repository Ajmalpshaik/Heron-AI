[Heron AI](../../README.md) › [Documentation](../README.md) › **Installing Heron**

# Installing Heron

**One file installs Heron into every Revit on your PC, for your own Windows user, with no administrator
rights.** This page takes you from download to your first request, then covers updating, removing and
the problems people actually meet. It is the step-by-step version of
[What to install](../WHAT-TO-INSTALL.md), which is the whole picture and wins where the two differ.

**Modellers: use the Setup file.** Downloading or cloning the repository is for developers - it has no
Revit add-in, and Heron answers only in a Claude Code chat opened in the Heron folder.

Like loading a family into a project: the Setup puts the add-in where each Revit looks for it, and
Revit picks it up the next time it opens.

| | |
|---|---|
| **The file** | `HeronSetup-<version>-unsigned.exe` - on the [latest release page](https://github.com/Ajmalpshaik/Heron-AI/releases/latest) |
| **It is unsigned** | No code-signing certificate yet ([D-173](../decisions/D-173.md), [D-190](../decisions/D-190.md)), so Windows warns you once - step 3 |
| **It changes nothing in your models** | Heron starts read-only. It changes a model only after you turn **Changes** on |
| **What each tool does** | [The Revit tool catalogue](revit-tool-catalogue.md) |
| **What changed in each version** | [CHANGELOG](../../CHANGELOG.md) |

---

## 1. Before you start

What a PC needs - the full list with disk sizes is [System requirements](system-requirements.md):

| You need | Notes |
|---|---|
| **Windows and Revit** | Any Revit from 2020 to 2027 - the Setup finds each one on the PC |
| **Python 3.11 to 3.14** | For your own user. Heron never installs Python itself. The range is `LOCK_OLDEST_MINOR` and `LOCK_NEWEST_MINOR` in [`tools/heron-ready.py`](../../tools/heron-ready.py) |
| **Claude Code** | The Claude app's **Code** tab, where you type your requests |
| **No administrator rights** | Everything installs for your own Windows user |

**Which Revit releases have been run, not just built.** Every release is compiled for 2020 to 2027.
What has actually been watched working is narrower, and it is said plainly:

| Revit | What was run |
|---|---|
| **2020, 2024, 2026, 2027** | The v0.2.0 Setup installed into each on the owner's PC and uninstalled cleanly (2026-11-16). Heron's add-in built from its main code was seen loading in Revit 2020 and 2024 on 2026-11-21; loading from a Setup's own build is **not yet checked** - the v0.3.0 verification on 2026-11-22 did not run a Revit, so it stays owed as check OA13; v0.4.0's Setup, its release notes say, was not run on any PC; the v0.5.0 release notes say whether its Setup was run. Heron's tools are proved almost entirely on Revit 2020 and 2024 models; on 2026 and 2027 they are built, and loaded only by deployment, with next to none proved. Each tool's own releases are in [the catalogue](revit-tool-catalogue.md) |
| **2021, 2022, 2023, 2025** | **Never run** - there is no such Revit on the owner's PC. Built for, and expected to work; not watched working |

**For the version you are installing:** its release notes say what was run with that exact Setup and
what was not. A Setup is built and checked file by file before it is published; it is not always run
in every Revit first, and the notes say which.

---

## 2. Install, step by step

```mermaid
flowchart LR
    A["1 · Python<br/>once per PC"] --> B["2 · Close Revit<br/>and Claude"]
    B --> C["3 · Run the Setup<br/>More info › Run anyway"]
    C --> D["4 · Heron Installer window<br/>leave everything ticked<br/>Install"]
    D --> E["5 · Open Revit<br/>press Heron"]
    E --> F["6 · Open Claude › Code<br/>ask something"]
```

**Step 1 - Install Python, once per PC.** Open **Windows Terminal** (Start menu, type *Terminal*) and
run:

```bash
winget install Python.Python.3.12 --scope user
```

Close that terminal when it finishes. A new terminal must answer `python --version` with 3.11 to 3.14.

**Step 2 - Close Revit, and close the Claude app** (its icon in the system tray too) if you want Heron
added to Claude Code in the same go. The Setup waits while Revit is open and names the Revit it found.

**Step 3 - Double-click `HeronSetup-<version>-unsigned.exe`.** Windows says *"Windows protected your
PC"* because the file is not signed: click **More info**, then **Run anyway**. A short copying window
puts Heron's folder in `%LOCALAPPDATA%\Programs\Heron AI`.

**Step 4 - The Heron Installer window opens.** Leave everything as it is:

- every Revit year it found, ticked;
- **Set up Heron's AI side too** - installs Heron's Python packages at pinned, hash-checked versions,
  builds its knowledge store and runs its readiness check;
- **Add Heron to Claude Code** - so every Claude chat can reach Heron, in any folder.

Press **Install**, wait for the report at the bottom (the Python half takes about a minute on a PC that
has none of the packages), then **Close**.

**Step 5 - Open Revit.** A **Heron** tab is on the ribbon. Open a model and press **Heron** on its **AI
Bridge** panel: the heron turns **orange** when it is connected. The tab's buttons are listed in
[the catalogue](revit-tool-catalogue.md#the-heron-tab-in-revit).

**Step 6 - Your first request.** Open the Claude app, go to **Code**, choose **This computer** and any
folder, and ask in plain words, for example:

- *"which views have no view template?"*
- *"total duct length by size"*
- *"select all ducts on Level 2"*

Heron picks the tool, runs it inside Revit and answers in the chat. These change nothing.

**Heron's chat side as a Claude Code plugin** ([D-210](../decisions/D-210.md)) is published with each
release from v0.4.0. **For now, install with the Setup above:** the plugin brings no Revit add-in, it has
never been installed from GitHub or on Windows ([Group RG](../needs-checking/group-rg.md)), and on a
PC where the Setup's *Add Heron to Claude Code* tick already added Heron, both would start.

---

## 3. Turning on changes

Heron starts with Changes, Admin and Publish **off**, so it only reads. When you want it to change a model, press
**Settings** on the Heron tab:

| Switch | Turn it on for |
|---|---|
| **Changes** | Any change to the model |
| **Admin** | Project-wide settings, and a new family file |
| **Publish** | Writing files outside the model - an export, a saved family |
| **Ask to Keep** | Revit shows each change and asks **Keep** or **Discard** before it stays |
| **Ask to Delete** | On when Revit starts: Revit asks *Delete N elements?* before anything a change deletes goes. Off, the chat asks you in words instead |
| **Companion** | The Companion page, which shows what the chat is doing |

**Heron keeps your switches.** Revit always starts with Changes, Admin and Publish off and Ask to Delete on. Changes,
Admin, Publish and Ask to Delete then come back as you left them - one set for every Revit on this PC - when you press
**Heron** on the ribbon to connect. Press it before you ask a chat for anything: once a chat has worked in that Revit,
nothing comes back there and you set them again in Settings. To start with all of them on the safe side, leave them
there before you close Revit ([D-254](../decisions/D-254.md), Proposed; not yet run in Revit).

Every change is **one entry in Revit's Undo list** - Ctrl+Z takes the whole of it back.
Revit may not bring back a deleted view, type or family; Heron says so in that reply. Heron never
saves, syncs or exports on its own. More: [What keeps the model safe](safety.md).

---

## 4. When something goes wrong

| What you see | What it means, and what to do |
|---|---|
| *"Windows protected your PC"* | The file is unsigned. **More info › Run anyway.** Check the file against the SHA-256 in its release notes if you want to be sure it is the published one |
| The Setup stops: *Python not found* | Step 1 was skipped, or the terminal was opened before Python finished. Run the `winget` line, open a **new** terminal, run the Setup again |
| *"Close Revit first ... Open now: Revit 2024"* | Close every Revit named, then press Install again. Nothing was installed |
| No **Heron** tab in Revit | Revit was open during the install, or that year was unticked. Run **Start menu › Heron AI › Heron Installer**, tick the year, **Install**. The add-in's log is `%LOCALAPPDATA%\Heron\logs\addin-<date>.log` |
| The install refused *a second copy of Heron* | Another Heron manifest for that Revit year is in Revit's add-in folders - the message names the path. Remove the old one, then install again |
| The **Heron** button stays grey, never orange | Press it again; then **Heron ▾ › Bridge Status**, which says what the connection found |
| Claude does not know Heron | In the Claude chat type `/mcp` - `heron` must say **connected**. If Claude was open during the install, its tick was skipped: close Claude completely and run the Heron Installer again from the Start menu |
| *"Changes is off"* or a refusal naming a switch | Turn that switch on in **Settings** (section 3). A tool's status - DRAFT or PROVEN - is never the reason: a DRAFT runs behind the same switches as a proven one ([D-249](../decisions/D-249.md)) |
| The Claude app came from the Microsoft Store | Install from **File Explorer or your own terminal, never from inside Claude** - the installer refuses there. [What to install §1b](../WHAT-TO-INSTALL.md#1b-if-your-claude-app-came-from-the-microsoft-store--install-from-your-own-terminal) says why |
| Anything else | In the Heron folder, `python tools/heron-ready.py --check` names what is missing and the command that fixes it. Then [open an Issue](https://github.com/Ajmalpshaik/Heron-AI/issues) |

---

## 5. Updating

**Run the newer Setup over the old one.** There is no separate update step: an install replaces what
is there ([D-94](../DECISIONS.md)).

1. **Close Revit.**
2. **Close every Claude chat** - quit the Claude app itself, not only its window, and any terminal
   running Claude Code. A chat left open goes on running the old Heron, and an old one working beside
   the new one can leave what Heron searches listed twice.
3. Double-click the new `HeronSetup-<version>-unsigned.exe` and press **Install**.

**It says *"Close Claude first"*.** Claude is open and uses Heron from the folder the update replaces.
Nothing has been changed yet. Close every Claude window and its icon by the clock, then press *I have
closed it - look again*. *Update anyway* goes on; start your Claude chats again afterwards. *Cancel the
update* leaves Heron as it was. A first install does not ask, and neither does a PC where Heron is not in
Claude Code.

Your Heron settings and history stay.

---

## 6. Removing Heron

**Settings › Apps › Installed apps › Heron AI › Uninstall**, with Revit and Claude closed. It first names
every Revit year Heron is in and asks; then it takes the add-in out of each one, removes Heron's folder and
the Claude Code entry it added. Your own Heron settings and history (`%USERPROFILE%\.heron`) stay.

**So do your saved switches.** Install Heron again and your first press of **Heron** on the ribbon brings Changes,
Admin, Publish and Ask to Delete back as you left them. If you want none of that, turn Changes, Admin and Publish
off and Ask to Delete on before you uninstall.

- **It says *"Close Claude first"*.** Claude keeps its settings in use, so Heron's entry can only come out
  while Claude is closed. Close it and uninstall again; nothing was changed. If you cannot close it, run
  `claude mcp remove heron -s user` in a terminal, then uninstall.
- **It says *"Heron AI is still on this PC"*.** One Revit year could not be cleared, so Heron's folder and
  the uninstaller stay. Close Revit and uninstall again. If it stops at the same place, run Heron's Setup
  first, then uninstall.
- **It says *"Heron AI is waiting for Revit to be closed"*.** Revit was opened after you started. Nothing
  has been removed yet. Save your work, close Revit and press **Retry**; **Cancel** keeps Heron as it is.
- **It says a program has one of Heron's files open.** What could be removed is gone, and Heron's tab does
  not come back in that Revit. Close that program, or restart Windows, and uninstall again: it clears the
  rest. A file of yours in Heron's folder is left there, and the report names it.

**Heron Installer › Remove Heron** takes Heron out of Revit only, and leaves the folder and the Claude
Code entry until you uninstall from Installed apps.

---

## Pictures still owed

This page has no screenshots on purpose: the pictures under `docs/proof/` show the installer and the
ribbon before their 2026-11 redesign, and a picture of a window that has changed is worse than none.
These are owed, taken from the current release on a real PC:

1. The Setup's copying window, and the Heron Installer window with both ticks on.
2. The Heron Installer's report after Install.
3. The Heron tab in Revit, Heron disconnected and connected (orange).
4. The **Heron ▾** drop-down open, and the **Settings** window.
5. A first request answered in a Claude chat.

---

**Also:** [What to install](../WHAT-TO-INSTALL.md) - the whole picture · [System requirements](system-requirements.md) ·
[Using Heron](using-heron.md) · [The Revit tool catalogue](revit-tool-catalogue.md) ·
[07 - Installation and update](../07-installation-and-update.md), the design behind it.
