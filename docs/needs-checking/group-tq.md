# Needs checking — Group TQ

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-20 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group TQ - a tool made or fixed in a working copy is used at once from the local tools folder, "Save before unproven tools" starts OFF (D-248), and a status gates nothing (D-249) - BUILT, NOT RUN IN REVIT (2026-12-20)

**Tracked as GitHub issue [#2100](https://github.com/Ajmalpshaik/Heron-AI/issues/2100) since 2026-12-20** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** [D-248](../decisions/D-248.md) (Proposed, 2026-12-20). A tool made or fixed in a working copy reached the
modeller's chat only after its pull request merged and the main Heron folder was brought up to date. New
[`heron_local_tools.py`](../../brain/heron_local_tools.py): `python brain/heron_local_tools.py use <folder>`, run in the
working copy, copies that card into `local-tools` under Heron's data home (`%USERPROFILE%\.heron` on Windows) as
DRAFT, stamped with a fingerprint of the main folder's card - or *none* for a new tool. Every reader of a card - the
store, `heron_lookup`, `heron_resolve`, `revit_change`, `revit_read`, the command line - then reads the local copy in
place of the main card, or beside the main cards for a new tool, until the main folder's card changes; then the copy
steps aside by itself (*merged*, or *stepped aside*). And "Save before unproven tools"
(`HeronPermissions._needsSavedModel`, [D-247](../decisions/D-247.md), [D-121](../decisions/D-121.md)) now starts OFF at
every Revit start, adds no unsaved-model sentence to a reply, and its Settings row flips with no question. New method
[`make-or-fix-a-tool`](../../brain/skills/make-or-fix-a-tool.yaml); [`host.chat.yaml`](../../brain/instructions/host.chat.yaml)
and [`AGENTS.md`](../../AGENTS.md) point at it.

**And [D-249](../decisions/D-249.md)** (Proposed, 2026-12-20): a card's status is a label and gates nothing, as in Heron for
AutoCAD. `keep_mode` keeps a DRAFT's change as a PROVEN one's (asked only while Ask to Keep is on), an unproven PUBLISH
or ADMIN card runs when its switch is on, a DRAFT's exact phrasing runs in one call, and only a card Heron cannot read
is refused. `try-once` keeps its own box. Tested in the same container only - TQ10 to TQ12.

**What has been checked, and where:** only in a Linux cloud container, on scratch folders -
`tests/test_local_tools.py`, `tests/test_save_before_unproven.py` and `tests/test_keep_question.py` PASS, and the
add-in compiled for Revit 2020 and 2026 with `dotnet build`. **Never run in a real Revit and never on Windows:** not
the `%USERPROFILE%\.heron` folder, not a modeller chat that is already running reading a copy made after it
started, not the Settings row, not the switch's state after a Revit start.

**Where:** Ajmal PS's Windows PC, Revit 2024 first. The working copy is a worktree of its own
([D-189](../decisions/D-189.md)); the main Heron folder is never written by hand. TQ2 and TQ3 on a fresh scratch file
Heron opens, never a working model; TQ4 to TQ6 on a scratch copy changed and left unsaved. Every run Discarded unless
said. Check `revit_health` for a running job first.

| ID | Do this | Pass looks like |
|---|---|---|
| ~~**TQ1**~~ | **Put in use.** In a worktree, make or fix a small MODIFY tool, then from that worktree `python brain/heron_local_tools.py use <folder>`, then `python brain/heron_local_tools.py` | `use` says the copy is made, DRAFT; the list names `<folder>` "in use" - *new* for a tool the main folder has not got, *in front of the main Heron folder's card* for a fix; the copy is in `local-tools\<folder>` under `%USERPROFILE%\.heron`; `git status` in the main Heron folder shows nothing changed |
| **TQ2** | **Seen by another chat, with no restart.** A SEPARATE modeller chat opened from the main Heron folder - neither it nor Revit restarted after TQ1: `heron_lookup` for the tool, then `revit_change` with it on the fresh file | `heron_lookup` finds it, status DRAFT, the worktree's text (for a fix: the fixed card, not main's); `revit_change` runs it as a PROVEN tool runs ([D-249](../decisions/D-249.md)): with Ask to Keep ON, Revit shows the Keep or Discard box and Discard leaves the file as it was; its reply says it is not proven yet. A FAIL: the lookup finds nothing, or main's old card is the one run |
| ~~**TQ3**~~ | **Negative:** in the same chat, a tool with no local copy, by `heron_lookup` and `revit_change` | Its status and version are the main folder's card's, unchanged, and it runs as it did before TQ1; `python brain/heron_local_tools.py` does not name it |
| ~~**TQ4**~~ | **No save asked.** TQ2's run again on a scratch copy with unsaved changes, "Save before unproven tools" in Heron's Settings left as Revit started it | Settings shows the row OFF; the run goes ahead with no save asked, and the chat's reply has no sentence about an unsaved model |
| ~~**TQ5**~~ | **Negative: the switch ON.** Turn "Save before unproven tools" ON in Heron's Settings, then the same run on the same unsaved copy | No question shown when the row is flipped; the run is refused with `ask_needs_saved_model`, nothing run, the copy unchanged. Turned OFF again: no question either. **Read with the owner's answer of 2026-12-21:** the refusal is `try-once`'s only, as [D-249](../decisions/D-249.md) item 9 says - the same run through `revit_change` goes ahead unsaved, and that is right |
| ~~**TQ6**~~ | **Starts OFF.** Leave it ON, restart Revit, open Heron's Settings | The row is OFF again, and TQ4 answers the same |
| **TQ7** | **After the merge.** Once the tool's pull request has merged and the main Heron folder is brought up to date (D-213's checks first): `python brain/heron_local_tools.py`, then TQ2's lookup and run | The tool is listed *merged* - or *stepped aside* if its card was changed in review, which the list says; either way the lookup and the run are the main folder's card, with its status there, not the local DRAFT |
| ~~**TQ8**~~ | **Negative: the pull is never stopped.** Between TQ1 and TQ7, with a copy in use: `git status`, then `git pull --ff-only origin main`, in the main Heron folder ([D-213](../decisions/D-213.md)) | `git status` clean - nothing of `local-tools` in the main folder; the pull fast-forwards or says it is up to date, and is never refused because of a local tool |
| **TQ9** | **Revit 2020** ([D-131](../decisions/D-131.md)) | TQ2 and TQ4 to TQ6 answer the same |
| **TQ10** | **A status gates nothing ([D-249](../decisions/D-249.md)).** Ask to Keep OFF in Heron's Settings, Changes ON: TQ2's DRAFT tool through `revit_change`, first with `dry_run=true`, then for real | The dry run changes nothing and says what it would do; the real run is kept at once as ONE undo entry with no Keep or Discard box, exactly as a PROVEN tool's is, and the reply says the tool is DRAFT - not proven yet. Revit's Undo takes it back in one step |
| **TQ11** | **Negative: the padlock still holds.** A DRAFT PUBLISH tool (an export to a scratch folder) - first with Publish OFF, then ON | OFF: refused, naming the Publish switch, nothing written; ON: it runs as a PROVEN PUBLISH tool does, the publish still asked, the reply says DRAFT |
| ~~**TQ12**~~ | **Exact words run in one call.** In a modeller chat, ask a DRAFT read tool's exact declared phrasing | `revit_read` (or `revit_change`) runs it in that one call - no second call, no "offered, not run" - and the reply says DRAFT. A DEPRECATED card's phrasing is offered, not run |

Nothing here signs or promotes anything. D-248 and D-249 are Proposed; the owner's read-back of it is separate from this group.

### Results - Revit 2024, 2026-12-20 night run (TQ1, TQ2, TQ3, TQ8, TQ10, TQ12)

**How it was run.** Revit 2024, session 13028 (the owner's choice: a second Revit 2024, session 4012, was also
connected and was never sent anything), add-in 0.5.0 built from main `a96d28c13` and deployed fresh to Revit 2020,
2024, 2026 and 2027 the same evening. Model: **Project1**, a new UNSAVED project from Revit's default Mechanical
template, made by the owner for this run - scratch, never a job model. Heron's Settings as the owner set them before
the run: Changes ON, Ask to Keep OFF - never changed by this run. **Which door:** the chat that ran this was opened
BEFORE main was pulled, so its own Heron tools ran the old code (`revit_health` said so). Every check was therefore
run by calling the MAIN Heron folder's server functions (`heron_mcp_server.heron_lookup`, `heron_resolve`,
`revit_read`, `revit_change`) from a fresh Python process each time - the code a new chat would run - with
`HERON_CLIENT_ID=heron-pc` and one `HERON_CONVERSATION_ID`, pinned by `revit_use_session 13028`. A fresh process is
NOT a chat that was already running, so nothing here shows the "no restart" half of TQ2.

| ID | Result |
|---|---|
| TQ12 | **HELD 2026-12-20, Revit 2024, Project1.** `revit_read(request="what units is this project in")` - a phrasing only `REPORT_PROJECT_UNITS` (DRAFT) declares - ran in that ONE call (137 unit types read, 3,410 elements before and after) and the reply ended *"'REPORT_PROJECT_UNITS' is DRAFT - no recorded proof with a negative case stands behind it."* Negative: `revit_change(request="draw some reference lines", dry_run=true)` - a phrasing only the DEPRECATED `create-line` declares (one of two such phrasings left in the library) - sent nothing: *"Nothing has been sent to Revit ... not a phrasing any capability declares"*, five live candidates offered, the DEPRECATED card not among them. That is the code's design, not a gap: a DEPRECATED card claims no phrase in the identity table and is offered by no route (`brain/heron_search.py`, `RETIRED_FRAGMENTS` and `live_keywords`), so "offered, not run" here means its words were handed back as an unsettled request - nothing sent, no card run. **One defect found on the way** (recorded, not fixed): the same DRAFT run's line `chosen by: ... REPORT_PROJECT_UNITS declares, and it is PROVEN` - "PROVEN" is hard-coded in `_matched_line()`, so the reply says PROVEN and DRAFT about one tool - [row 5b-2323](../fragment-issues/row-5b-2323.md), issue [#2103](https://github.com/Ajmalpshaik/Heron-AI/issues/2103). A first negative tried, "check our grids and levels line up with the linked architect's model", is NOT a test of this: a DEPRECATED card's phrasing moved to the live `REPORT_LEVEL_ELEVATIONS` when it was merged, and that ran, correctly |
| TQ1 | **HELD 2026-12-20 23:01, Windows, worktree `Heron-tq-1220` (branch `claude/tq-revit-run-1220`).** The tool: a NEW small MODIFY card made for this check, `set-default-view-template` (`SET_DEFAULT_VIEW_TEMPLATE`, FRG-VIEW-181, DRAFT) - it sets a view type's "View Template applied to new views"; nothing in the library set it (three cards only read it). `python brain/heron_local_tools.py use set-default-view-template` from the worktree: *"... is in use now in every Heron chat on this PC, as DRAFT ... It is NEW - main has no such tool yet."* The list, run from the worktree AND from the main Heron folder, both: `set-default-view-template  in use  new - the main Heron folder has no such tool yet`. The copy is in `C:\Users\ajmal\.heron\local-tools\set-default-view-template` with `heron-status: DRAFT` and a stamp `based-on: none`. `git status` in the main Heron folder: nothing. **One wording defect found** (recorded, not fixed): `use`'s sentence says *"every change it makes is shown in Revit behind Keep or Discard"*, which D-249 made untrue while Ask to Keep is off - TQ10 below was kept at once - [row 5b-2324](../fragment-issues/row-5b-2324.md), issue [#2105](https://github.com/Ajmalpshaik/Heron-AI/issues/2105) |
| TQ2 | **PART RUN, NOT STRUCK.** Run: `heron_lookup("change the default view template for new plans")` from the main Heron folder's code found it on the identity route - `SET_DEFAULT_VIEW_TEMPLATE`, FRG-VIEW-181, `status DRAFT`, the worktree's card (a new tool, so there is no main card to be confused with) - and `heron_resolve` named it DRAFT, best state DRAFT; `revit_change` ran it (TQ10). **NOT RUN, with the reason:** (a) *"a SEPARATE modeller chat ... neither it nor Revit restarted after TQ1"* - every call here was a fresh Python process, which reads the cards anew by construction, so it cannot show that a chat already running sees the copy; this chat's own Heron tools predate the update and cannot stand in. Owed: one modeller chat opened BEFORE a `use`, asked after it. (b) *"with Ask to Keep ON, Revit shows the Keep or Discard box and Discard leaves the file as it was"* - the owner set Ask to Keep OFF for this run and the run changes no switch |
| TQ3 | **HELD 2026-12-20, Revit 2024, Project1.** The tool with no local copy: `CREATE_TEXT_NOTE` (`create-text-note`). Before `use`: `heron_resolve` FRG-VIEW-022 PROVEN, version 2; dry run on `1 - Mech` added 1 Text Note and rolled back (run `wf-20261220-193222-0008-3ca0`). After `use`: the same - FRG-VIEW-022 PROVEN, the dry run added 1 Text Note and rolled back (run `wf-20261220-200222-0014-b703`); `python brain/heron_local_tools.py` names only `set-default-view-template`. A later `heron_lookup("put a text note on this view at this point")` after `use`: identity route, FRG-VIEW-022, `status PROVEN`; main's card reads `version: 2`, and `local-tools` holds only `set-default-view-template`. (`heron_lookup`'s library total went from 629 to 630 capabilities - the new local one counted beside main's) |
| TQ8 | **HELD 2026-12-20 23:02, with the copy in use.** In the main Heron folder: on `main`, no `.git/index.lock`, `git status --porcelain` empty, nothing of `local-tools` or `.heron-local` among ignored files either; `git pull --ff-only origin main` - *"Already up to date."*, exit 0, still `a96d28c13`. Only the up-to-date case was exercised: main had not moved since the evening's pull, so a fast-forward with a copy in use is still unseen |
| TQ10 | **HELD 2026-12-20 23:02, Revit 2024, Project1, Ask to Keep OFF, Changes ON - except the last sentence, left to the owner.** `SET_DEFAULT_VIEW_TEMPLATE` (the TQ1 DRAFT) on `views=1 - Mech`: a wrong template name was refused by the tool and listed the 16 that fit; `templateName=Mechanical Plan` found *"Floor Plan: already Mechanical Plan"*. Then `templateName=Plumbing Plan`: **dry run** - *ROLLED BACK*, `49552: View Template applied to new views "Mechanical Plan" -> "Plumbing Plan"`, nothing kept. **Real run** - `outcome: KEPT` within about a second of the dry run, no Keep or Discard box (nobody was at the PC to press one), `typesSet 1`, `Floor Plan: was Mechanical Plan, now Plumbing Plan`, run `wf-20261220-200249-0021-5255`, reply: *"IF anything was written, all of it is ONE undo step"* and *"'SET_DEFAULT_VIEW_TEMPLATE' is DRAFT - not proven yet: check the result in the model (D-249)."* **Read back** by a third dry run: *"Floor Plan: already Plumbing Plan"*. `revit_undo_last check_only`: *"Yes - Undo would be sent now, for 'set-default-view-template' (Heron: set-default-view-template, kept at 23:02)"* - nothing sent. **Owed to the owner:** press Ctrl+Z ONCE in Project1, then Floor Plan's Type Properties should read "Mechanical Plan" again - the one-step Undo is his to press, not this run's. The same reply also opened with *"NEVER SAVED: 'Project1' has no file on disk. Save it now (Ctrl+S)..."* - a never-saved file's warning, not the D-247 save question; noted here for TQ4, which this run did not do |

**Waiting for the owner (not run tonight):** TQ4, TQ5, TQ6 (they need a saved scratch copy with unsaved changes, and turning "Save before unproven tools" ON, then restarting Revit - a Settings switch, which this run never touches), TQ7 (needs the tool's pull request merged - none was opened), TQ9 (Revit 2020), TQ11 (a DRAFT PUBLISH tool with the Publish switch OFF then ON - a Settings switch). Also owed from tonight: TQ2's running-chat half and its Ask-to-Keep-ON half, and TQ10's one Ctrl+Z.

**Left in use on this PC:** the local copy `set-default-view-template`, in every Heron chat until its card reaches main. To stop it now: `python brain/heron_local_tools.py remove set-default-view-template`.

**The group's three test files on Windows, 2026-12-20** (they had run only in a Linux container): `tests/test_save_before_unproven.py` - *all passed*, exit 0; `tests/test_keep_question.py` - PASS, exit 0; `tests/test_local_tools.py` - **FAIL**, exit 1, in the main Heron folder (`a96d28c13`) and in the worktree alike: *"FAIL  the fix merged (main's card is the same tool, any status): MERGED"*. The cause is the PC's line endings (`core.autocrlf=true`: the main folder's cards are CRLF, a local copy is LF, and the status-blind fingerprint hashes raw bytes), so **TQ7 on this PC will see a merged fix listed "stepped aside", not "merged"** - the main card is still the one used. Recorded, not fixed: [row 5b-2325](../fragment-issues/row-5b-2325.md), in issue [#2105](https://github.com/Ajmalpshaik/Heron-AI/issues/2105). **Fixed 2026-12-21** in branch `claude/local-tools-fixes-1221` (with rows 5b-2323 and 5b-2324): the status-blind fingerprint reads CRLF as LF, so once that merges TQ7 should see *merged*; `tests/test_local_tools.py` passes on this PC.

### Results - Revit 2024, 2026-12-21 office run (TQ4, TQ5, TQ6, TQ11)

**How it ran.** Owner at the PC, flipping every Heron Settings switch himself and sending screenshots of the
Settings window; Heron's add-in log (`%LOCALAPPDATA%\Heron\logs\addin-20261221.log`) records each flip
and each question shown, and is quoted below. Revit 2024 build 24.3.60.12, add-in 0.5.0 (main `a96d28c13`
build), Ask to Keep OFF, Ask to Delete OFF. Every check called the main Heron folder's server functions
from a fresh Python process (`HERON_CLIENT_ID=heron-pc`), as on 2026-12-20; `try-once` through
`mcp/client/heron_bridge_client.py`. The tool run was the DRAFT `SET_DEFAULT_VIEW_TEMPLATE`, still in use
from the local tools folder. Scratch files only: each was a new project from the Mechanical template, saved
by Heron (`SAVE_DOCUMENT`, Publish ON) as `TQ Scratch 1221.rvt` and `TQ6 Scratch 1221.rvt` in
`%TEMP%\heron-work\tq`; no job model was opened.

| Check | Result |
|---|---|
| TQ4 | **HELD 2026-12-21 07:15, session 65976, *TQ Scratch 1221*.** The owner's screenshot shows *Save before unproven tools* OFF (Revit as started). The file was saved, then changed by a kept run (Floor Plan's default template to Plumbing Plan, unsaved); then `SET_DEFAULT_VIEW_TEMPLATE` back to Mechanical Plan: `outcome: KEPT`, run `wf-20261221-071559-0009-7b4f`, no save asked, and the reply has no sentence about an unsaved model - only *"'SET_DEFAULT_VIEW_TEMPLATE' is DRAFT - not proven yet"*. |
| TQ5 | **PART HELD, NOT STRUCK - one expectation is contradicted by D-249.** Turned ON by the owner: log *"07:17:46Z Save before unproven tools set to True"* with no *"window asked"* line - **no question shown** (held). Same model, unsaved: (a) **`try-once`** (`try-once set-default-view-template --set "templateName=Plumbing Plan"`): refused **`[ask_needs_saved_model]`** - *"'TQ Scratch 1221' has changes that are not saved ... Nothing was run"*, exit 1; a dry run after it read *"Floor Plan: already Mechanical Plan"* - **the copy unchanged** (held). (b) **The same run through `revit_change`** - what TQ5 names - **was NOT refused**: `outcome: KEPT`, run `wf-20261221-071804-0015-b78d`, *"was Plumbing Plan, now Mechanical Plan"*. That is what [D-249](../decisions/D-249.md) item 9 says - *"Save before unproven tools still applies to it [`try-once`] while the owner has it on"*, and `keep_mode()` sends every kept run `"apply": "true"`, so the add-in's save check (`AskRefusal`, reached only for `"apply": "ask"`) is never asked for it. **TQ5's text was written before D-249 and the two disagree; which one is right is the owner's decision** - this result does not settle it. Turned OFF again after the restart: log *"07:26:18Z ... set to False"*, no question (held). |
| TQ6 | **HELD 2026-12-21 07:25, session 49052.** Left ON, Revit closed (log *"07:23:54Z Bridge stopped"*) and started again (*"07:24:18Z Heron loaded ... pid 49052"*). The owner pressed the row in the first Settings window after the start: log *"07:25:29Z Save before unproven tools set to True"* - a press that turns it ON, so it **was OFF after the restart** (a press on an ON row logs *False*, as at 07:26:18). TQ4 again, with it OFF, on *TQ6 Scratch 1221* saved then changed (unsaved): `revit_change` ran, `outcome: KEPT`, run `wf-20261221-072654-0003-2501`, no save asked, no unsaved-model sentence - **the same answer as TQ4**. |
| TQ11 | **PART HELD, NOT STRUCK.** DRAFT PUBLISH tool `EXPORT_MODEL_TO_NWC` to `%TEMP%\heron-work\tq\nwc`, session 49052, *TQ6 Scratch 1221*. **Publish OFF** (log *"07:27:06Z Publish switch set to False"*): refused, *"Heron's Publish switch is off, so nothing was sent to Revit"*, naming the switch and where it is; the folder stayed empty (held). **Publish ON** (log *"07:27:30Z ... set to True"*): sent and ran - `outcome: NOTHING CHANGED`, run `wf-20261221-072800-0011-1c27`, the reply ending *"'EXPORT_MODEL_TO_NWC' is DRAFT - not proven yet"* (held) - but **no file was written**: *"this Revit has no Navisworks exporter installed"* (`exporterMissing true`; the PC has *Navisworks 2020 Exporters* only). **Not shown:** a DRAFT publish actually writing its file, and *"the publish still asked"* - nothing was asked, with Ask to Keep OFF (under D-249 a publish is asked only where the switch says; whether TQ11's words still hold is the owner's call). A DRAFT export whose exporter Revit 2024 has would close it. |

**Found on the way:** after `SAVE_DOCUMENT`'s Save As of a never-saved project, the next change was refused
once with *"Project1 is in front in Revit now (D-74)"*, though only the renamed model was open -
[row 5b-2327](../fragment-issues/row-5b-2327.md), issue [#2109](https://github.com/Ajmalpshaik/Heron-AI/issues/2109).
Sent again, each ran.

**Still waiting for the owner:** TQ7 (after the tool's pull request merges), TQ9 (Revit 2020), TQ2's
running-chat and Ask-to-Keep-ON halves, TQ10's one Ctrl+Z (Project1 of 2026-12-20 was closed unsaved),
and TQ11's written file.

**TQ5 decided by the owner, 2026-12-21.** Asked which is right - TQ5's old text (the switch refuses every
unsaved run of an unproven tool) or [D-249](../decisions/D-249.md) (the switch is `try-once`'s only) - Ajmal PS
answered: *"Heron does not ask you to save, because yesterday you said new tools should not be blocked. this is
currect"*. D-249 stands and Heron's code is unchanged: a `revit_change` with an unproven tool runs unsaved, and
Revit's Undo, the Keep or Discard box and the padlocks are its safety. TQ5's run of 2026-12-21 therefore held as
written above - the `try-once` refused, the `revit_change` kept - and TQ5 is struck.

**The switch itself is taken out by [D-250](../decisions/D-250.md)** (the owner, 2026-12-21: *"so you can remove
that button also"*). TQ4 to TQ6 stand as run, against the add-in of that day; the Revit check that the row is gone
and that `try-once` no longer waits for a save is [Group TS](group-ts.md).
