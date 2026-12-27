# Needs checking — Group UA

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-22 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group UA - on the Windows PC: the guard, Setup, the plugin, Excel and the Companion page - BUILT, NOT RUN ON WINDOWS (2026-12-22)

**Tracked as GitHub issue [#2134](https://github.com/Ajmalpshaik/Heron-AI/issues/2134) since 2026-12-22** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** changes that only a Windows PC or a browser can show. UA6 and UA8 to UA11 need Revit running with a sample model; none changes it - answer no to the delete in UA6.

**What has been checked, and where:** without Revit only, in cloud sessions: every changed tool compiles for each Revit release it claims, and the test suites that name it ran. **Never run in a Revit, and nothing here is a proof.**

**Where:** Ajmal PS's Windows PC.

| ID | Do this | Pass looks like |
|---|---|---|
| **UA1** | **The guard, first.** In a Claude Code session in the Heron folder, ask for a small edit of a scratch text file; then the same on a PC with no Git for Windows | The edit goes through with Git for Windows. Without it, write down exactly what comes: [Q-124](../open-questions/tier-3.md) expects every edit to be refused |
| **UA2** | **Uninstall when PowerShell is blocked.** `heron-install --uninstall --list` with powershell.exe blocked | It says it could not look for Revit, ends with 3 and leaves Claude's entry. **Positive:** not blocked - the releases are listed |
| **UA3** | **An account name with letters outside English.** `heron-install --list` on such an account | Every Revit release with Heron is listed |
| **UA4** | **Setup and Claude's settings file.** Make `.claude.json` in your user folder read-only, close Claude, run Setup with the Claude tick | A plain sentence, not a crash; the add-in is still installed. **Then** take read-only off and run again - it is set |
| **UA5** | **Remove.** Press Remove in Setup's window | It works, and the button is then off |
| **UA6** | **The plugin's reads do not ask.** In a chat with the Heron plugin: *what size is this duct*, then *delete these* | No permission question for the first; the second still asks |
| **UA7** | **Line endings.** On Windows, `python brain/heron_local_tools.py use <folder>` with a tool file saved by Windows ([row 5b-2325](../fragment-issues/row-5b-2325.md)) | The tool is used, and is not called changed for its line endings alone |
| **UA8** | **Excel.** Open a load CSV of a Space with an Arabic name | The name reads right |
| **UA9** | **A PDF that is open.** Print a load report twice, the second time with the PDF open in a reader | The second says the PDF was not printed. **Positive:** closed - a new PDF |
| **UA10** | **The loads page in a browser.** Press Recalculate; then load the 3D view of one model, move the chat to another and make a dashboard | One short sentence, not about 25 lines; the first model's shapes are gone |
| ~~**UA11**~~ | **A record's time.** Ask Heron for the record of a run made today (`heron_run_record`) | Both clocks are shown, UTC and this PC's |
| ~~**UA12**~~ | **Which tool failed.** `python brain/heron_validate.py audit --file <a.jsonl>` | Failures are listed by tool, and it says how many name none |

Nothing here signs or promotes anything.

### Later run on Revit 2024, 2026-12-28 (tenth batch)

Main `da5dcaaa2`, scratch models made for the tests. Nothing is signed or
promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UA12 | **PASS** on this PC: 12 failures listed by kind, and *12 failure(s) name no fragment*. The row's command lacked `--file`; it is corrected above | - |

### Run on Revit 2024, 2026-12-28, the night run

Main `a633f7717`, scratch models and Revit's own samples. Nothing is signed or
promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UA11 | **PASS**: both clocks are shown, UTC and this PC's | - |
