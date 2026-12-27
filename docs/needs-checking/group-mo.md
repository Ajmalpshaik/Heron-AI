# Needs checking — Group MO

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group MO - Modify > Offset, Insert > Insert from File, Analyze > Systems Analysis and Manage > Coordinates > Publish Coordinates - offset a chain of lines as a copy or a move with its corners joined, insert drafting views, legends or 2D elements from a file that is not open, start Revit's Systems Analysis, and publish this model's coordinates into a link: `OFFSET_LINE_CHAIN`, `INSERT_VIEWS_FROM_FILE`, `RUN_SYSTEMS_ANALYSIS`, `PUBLISH_COORDINATES` (2026-11-03)

**Tracked as GitHub issue [#992](https://github.com/Ajmalpshaik/Heron-AI/issues/992) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled against main 2026-12-03 (R3, a cloud session, no Revit; nothing was run).** Since this group was written: `offset-line-chain` is PROVEN at version 1 (last proof 2026-11-13, P1102 MEP, Revit 2020); `insert-views-from-file` is DRAFT at version 1; `run-systems-analysis` is PROVEN at version 1 (last proof 2026-11-26, Night Rig 1126, Revit 2020); `publish-coordinates` is DRAFT at version 1; `move-elements` is DRAFT at version 6 (last proof 2026-11-16, Heron OC Tags, Revit 2024); it was version 2 when this was written. Nothing is struck: the two PROVEN cards were signed on general cases (not this group's job-file pair), and the DRAFT ones have no proof.

Asked for as the last four gaps on Revit's ribbon: *"Offset (Modify > Offset) for a chain of lines. Offset selected
model/detail lines or a chain by a distance, copy or move"*, *"Insert views from file (Insert > Insert from File >
Insert Views from File / Insert 2D Elements from File)"*, *"Systems Analysis (Analyze > Systems Analysis)"* and
*"Publish Coordinates (Manage > Coordinates > Publish Coordinates)"*. The ribbon coverage note
([2026-11-01](../52-revit-ribbon-coverage.md)) had Offset and Insert from File
PARTIAL and the other two MISSING. No card in the library or on any branch called `CurveLoop.CreateViaOffset`,
`ViewSystemsAnalysisReport` or `Document.PublishCoordinates`, and none opened a project file to copy views from it.
The duplicate check (`heron_duplicates.look`) and the Matcher found nothing equal for any of the four.

**Searched and not widened, each with its reason.** `OFFSET_ELEMENTS` (PROVEN) moves each linear run on its own,
with no copy, and two pieces of a chain offset alone overlap or part at their corner; its impl/ is not touched.
`COPY_ELEMENTS` and `MOVE_ELEMENTS` (PROVEN) take one vector for everything. `TRANSFER_VIEWS_BETWEEN_DOCUMENTS`
(PROVEN) copies views from a project **already open** in the same Revit and declines to guess at a file on disk;
the new card takes the file path the modeller names - a need that card does not have - and follows its two-copy
method without calling or editing it. `COPY_ELEMENTS_BETWEEN_DOCUMENTS` (DRAFT) copies model elements from an open
document or a link. `RUN_HEATING_COOLING_LOADS` (DRAFT, this branch, Revit 2027) is Revit's **other** analysis,
Analyze > Heating and Cooling Loads, with its own report class. `ACQUIRE_COORDINATES` (PROVEN, ADMIN) is the same
dialog the other way round and never touches the linked file; `CHECK_LINK_COORDINATES` (PROVEN) is the read to run
first. **Nothing on the list was left unbuilt for want of an API**: each of the four calls exists on every release
2020 to 2027, and nothing read says any of them refuses an open transaction - whether each runs inside one is
for MO2-MO7 to show.

| What | Where | What it does |
|---|---|---|
| `OFFSET_LINE_CHAIN` (MODIFY) | [`brain/fragments/offset-line-chain`](../../brain/fragments/offset-line-chain/fragment.yaml) | Revit's **Modify > Offset** for model lines, detail lines and walls. The pieces handed in are sorted into **chains** by their meeting ends; each chain is offset as one `CurveLoop` with `CurveLoop.CreateViaOffset`, so every piece is trimmed or extended to meet its neighbour. **Copy** by default, as Revit's Copy box is; `mode` move moves the originals. A copy keeps its line style or wall type. `towards`, a point in mm on the side wanted, turns the sign round; left out, a positive distance goes to the right of each chain as drawn and the answer says which way. Anything not a line or wall is left and named; every piece read back after one regeneration |
| `INSERT_VIEWS_FROM_FILE` (MODIFY) | [`brain/fragments/insert-views-from-file`](../../brain/fragments/insert-views-from-file/fragment.yaml) | Revit's **Insert > Insert from File** for a .rvt that is **not open**: opened detached with its worksets open, read, and **closed without saving**. Each drafting view or legend named is copied with everything drawn in it (the view, then what it owns); with `into`, the 2D elements of the one view named are copied into a view here at the same coordinates. A name the file lacks, or a view of another kind, is named and skipped; a view Revit refuses is named in its words. Every view counted back |
| `RUN_SYSTEMS_ANALYSIS` (MODIFY) | [`brain/fragments/run-systems-analysis`](../../brain/fragments/run-systems-analysis/fragment.yaml) | Revit's **Analyze > Systems Analysis**: a report view - named as asked, or the first free *Systems Analysis Report* - and the request, with the modeller's own `.epw` or `.osw` if one is named and found on the PC. The analysis runs **in the background**: the answer says whether Revit had finished, what the view held, and which weather file, workflow and output folder it used. The output folder is never set (Revit's TEMP default). Revit's refusals are passed on in its words and nothing is kept |
| `PUBLISH_COORDINATES` (ADMIN) | [`brain/fragments/publish-coordinates`](../../brain/fragments/publish-coordinates/fragment.yaml) | Revit's **Manage > Coordinates > Publish Coordinates** for one Revit link, into a named position in it - left out, its current one. Runs **only with `confirm` repeating the link's name exactly** (Article 7); anything else publishes nothing and says what would change. The linked position read before and after, beside this model's shared coordinates at the link's origin. **The linked file is not saved here** (Article 10): Revit asks at the next save of this model, and that answer is the modeller's |

**What is done and what is not.** All four compile for all eight releases, 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-11-03, a Linux container). Every Revit member was read off the shipped
assemblies of all eight with `tools/api-surface --members`; the members are named in each card's
`compatibility-note`. **Nothing here has run in Revit.** All four were DRAFT when this was written; the Reconciled note above has each card's state now (`offset-line-chain` and `run-systems-analysis` PROVEN, `insert-views-from-file` and `publish-coordinates` DRAFT). **Only Revit can settle**, and MO2-MO7
record: what Revit does at the joins of a chain set piece by piece, and which side a chain goes by the sign
([row 5b-1458](../fragment-issues/section-5b-rows-1451-1475.md)); whether a **project** file opens inside the host's
transaction as a family did for `UPGRADE_FAMILY_FILES`, what Revit does with a type name already here with no
handler, and whether a legend's components arrive ([row 5b-1459](../fragment-issues/section-5b-rows-1451-1475.md));
whether the systems analysis request runs inside a transaction and what becomes of the background run when the
view is rolled back ([row 5b-1460](../fragment-issues/section-5b-rows-1451-1475.md)); and whether the published
position reads back before the link is saved, and what Revit's save question does when the save is Heron's
([row 5b-1461](../fragment-issues/section-5b-rows-1451-1475.md)). **Not done:** schedules and sheets from a file;
reading a finished systems analysis report; saving the published position into the linked file - the modeller's,
in Revit's own dialog.

**Routing.** Measured in [row 5b-1462](../fragment-issues/section-5b-rows-1451-1475.md).

**The models - scratch, any one release 2021 to 2027** (2020 with its 2020.1 update). Never a working model. Every
run below is rolled back except MO1's arrangement and the one KEPT run in a copy that MO5 and MO7 name. The job file
is [`tools/jobs/offset-insert-views-systems-analysis-mo-2026-11-03.yaml`](../../tools/jobs/offset-insert-views-systems-analysis-mo-2026-11-03.yaml)
(`--dry-run` reads it back and sends nothing); `PUBLISH_COORDINATES` is ADMIN and is not in it. Every line below with
`HERON_CLIENT_ID=heron-pc`, `--session <process id>` when two Revits are connected, and `< /dev/null`.

| # | Run | Look for |
|---|---|---|
| **MO0** | *Open.* Any release 2021 to 2027. New projects saved under `%TEMP%\heron-work`: "Heron MO Offset", "Heron MO Source", "Heron MO Insert" and "Heron MO Link" from the metric architectural template; "Heron MO Systems" and "Heron MO Host" from the metric mechanical template; Changes on at the ribbon, Admin on for MO6 only | The title bar names the scratch project |
| **MO1** | *Arrange, and KEEP it.* Each project as its card's `tests/cases.yaml` says: in "Heron MO Offset" the detail-line chain C1, the detail line D1, the model-line rectangle M1, the walls W1 and the text note T1 in "Level 1"; in "Heron MO Source" the drafting view "MO Detail" and the legend "MO Legend", then **close it**; in "Heron MO Insert" the empty drafting view "MO Target"; in "Heron MO Systems" one room with a space and an HVAC zone, Manage > Location set to a city, an energy model, and a plan duplicated as "MO Report"; "Heron MO Link" saved and closed, then linked into "Heron MO Host" origin to origin and moved 10000 mm east. Save each | Each arrangement as listed |
| **MO2** | *OFFSET_LINE_CHAIN - D-30 pair, NEGATIVE FIRST.* The job file's first job; then by hand, rolled back: C1 alone with `distance=500; towards=1500,1000`, M1 with `distance=300; mode=move`, W1 with `distance=200` | Negative (T1): offsetCount 0, T1 in notOffset. Positive: offsetCount 8 in 3 chains. C1 inside: copies at (0,500) -> (2500,500) -> (2500,1500) -> (0,1500), **meeting at both corners**. M1 still closed. **RECORD** any piece the read-back names, which way the sign took M1, and whether W1's copies are joined (row 5b-1458) |
| **MO3** | *INSERT_VIEWS_FROM_FILE - D-30 pair, NEGATIVE FIRST.* The job of `mo-ready-revit2024-2026-12-09.yaml`, its path written out; then by hand, rolled back, `viewNames=MO Detail; into=MO Target`, and once more with "Heron MO Source" opened first | Negative ("Level 1"): newViews empty, notFound names it a FloorPlan. Positive: two views, *4 of 4* and *2 of 2*, "closed without saving"; View > Switch Windows does not list Heron MO Source and its file time is unchanged. Into: four elements in MO Target. Opened first: "already open ... left open", still open after. **RECORD** whether the legend component arrived and any Revit refusal (row 5b-1459) |
| **MO4** | *RUN_SYSTEMS_ANALYSIS - D-30 pair, NEGATIVE FIRST.* The job file's third job | Negative ("MO Report"): reportView null, nothing made. Positive: a view "MO Systems Report", requested true, the workflow and output folder named. **RECORD** analysisCompleted and reportContent, and whether files appear in the output folder **after** the rollback (row 5b-1460) **Reconciled 2026-12-03 (R1, a cloud session, no Revit; issue [#906](https://github.com/Ajmalpshaik/Heron-AI/issues/906)) - PART, not struck:** `RUN_SYSTEMS_ANALYSIS` is PROVEN version 1 (2026-11-26, *Night Rig 1126*, Revit 2020, commit fcc95933). Its positive made a report view, started the analysis and read *Calculating* - the analysis had not finished, which is part of this row's *record analysisCompleted and reportContent*. Whether files appear in the output folder after the rollback (row 5b-1460) is not recorded in it. Still owed. |
| **MO5** | *The analysis, KEPT once in a copy.* Save "Heron MO Systems" as "Heron MO Systems Kept"; run with `reportName=MO Systems 1`, `--apply`, Keep | The view "MO Systems 1". **RECORD** how long Revit took to finish, what the finished report shows, and that Analyze > Systems Analysis by hand in the same copy gives a report of the same kind (the second route) |
| **MO6** | *PUBLISH_COORDINATES - by name, NEGATIVE FIRST.* Admin and Changes on. `validate --in "Heron MO Host" --allow-publish --write --set "linkInstance=<the instance's name>" --set "confirm=Heron MO Link.rvt" --negative-set "linkInstance=<the same>" --negative-set "confirm=Heron MO Other.rvt" publish-coordinates` (the fragment name goes last, after `--in`) | Negative: published false, *"... It is done only with confirm repeating the link's name exactly ... NOTHING WAS PUBLISHED"*, before and expected filled. Positive: published true, positionName as Revit names it, waitingToSave true, *"THE LINKED FILE IS NOT SAVED YET"*. **RECORD** whether `after` matches `expected`, and any run guard line naming the link (row 5b-1461). Heron MO Link.rvt's file time unchanged |
| **MO7** | *The save question.* In a saved copy of "Heron MO Host" and of its link: the positive with `--apply`, Keep; then Ctrl+S by hand | **RECORD** Revit's Location Position Changed question and its choices; choose Save, then Manage > Coordinates > Report Shared Coordinates on the link and CHECK_LINK_COORDINATES - the same values as `expected` (the second route). Then once more with SAVE_DOCUMENT instead of Ctrl+S, in a fresh copy: **RECORD** what Revit does with the waiting position (row 5b-1461) |
| **MO8** | *The second routes.* Modify > Offset by hand on C1 (Numerical 500, Copy, Tab for the chain, cursor inside); Insert > Insert from File > Insert Views from File by hand on MO Detail | Revit's own copies at the same places as MO2's; the same view and four elements as MO3's. One Ctrl+Z takes each Heron run back as one entry |

### Run on Revit 2024, 2026-12-27 (evening)

Cards from main `dba1e2284`, on a scratch project, changes kept in it. Run by the session that had Revit open and
written up by one that had none, from its replies. **No run here is a proof: nothing is signed or promoted.** A row
not named here did not run.

| ID | Result | Left |
|---|---|---|

| MO2 | **Part, PASS.** `offset-line-chain` v2 (DRAFT): a chain of 3 detail lines copied 500 mm towards a point, then moved 300 mm the other way, corners kept joined and read back within 0.3 mm; a wall copied 200 mm; a tag handed in REFUSED (`offsetCount 0`, in `notOffset`); distance 0 REFUSED. All kept but the two refusals | the text-note negative T1, the rectangle M1, C1's four-piece chain (8 in 3 chains), the doors on W1 |

### Ready to run (2026-12-09)

*Written by session J2, a cloud session with no Revit - **nothing below has run**. For issue [#904](https://github.com/Ajmalpshaik/Heron-AI/issues/904) (MO2) and [#905](https://github.com/Ajmalpshaik/Heron-AI/issues/905) (MO3, MO6, MO7). Before any change: Changes on at the ribbon, and **Ask to Keep ON** in Heron's Settings, so Revit asks Keep or Discard (D-126) - **Discard** is the roll-back. Scratch copies only. Write each result into its row above - date, Revit release, model, what came back. Nothing here is signed.*

Revit 2024, the MO0/MO1 scratch projects.

1. **MO2** (`OFFSET_LINE_CHAIN`, PROVEN - in the chat, *Heron MO Offset*): T1 alone, *"offset this 500 mm"* - **Pass:** offsetCount 0, T1 in notOffset. C1 alone, *"offset this chain 500 mm towards 1500,1000"* - **Look at:** the copies' corners. **Pass:** copies at (0,500) (2500,500) (2500,1500) (0,1500) **meeting at both corners**. M1 *"move this rectangle 300 mm"* - **Record** which way the sign took it, M1 still closed. W1 *"offset these walls 200 mm"* - **Record** whether the copies are joined and what happened to the doors. **Discard** each.
2. **MO3** - the job file first: `python tools/batch-prove.py tools/jobs/j2-ready-gbxml-insert-views-revit2024-2026-12-09.yaml --only insert-views-from-file --session <pid>` (it **replaces** the insert-views run record of Group SF's SF6 job - read and record that one first, or add `--replace`). Then in the chat, *Heron MO Insert*: *"insert the drafting view MO Detail from Heron MO Source into MO Target"* - **Discard**; then open Heron MO Source first and ask again. **Record** whether a legend's components arrived (positive of the job), and that Heron MO Source is not left open and its file time is unchanged.
3. **MO6** (`PUBLISH_COORDINATES`, DRAFT, **ADMIN** - never through batch-prove). Admin and Changes on. Read the link instance's name in Manage Links first. The command in the row above, **negative first** (`confirm=Heron MO Other.rvt`). **Pass:** negative published false, *"NOTHING WAS PUBLISHED"*; positive published true, waitingToSave true, *"THE LINKED FILE IS NOT SAVED YET"*; Heron MO Link.rvt's file time unchanged.
4. **MO7** - saved copies of Heron MO Host and its link: the positive with `--apply`, **Keep**, then **Ctrl+S**. **Record** Revit's question and its choices; choose Save; Manage > Coordinates > Report Shared Coordinates on the link - the same values as `expected`. Then a fresh copy with *"save this model"* instead of Ctrl+S - **Record** what Revit does with the waiting position. Admin off after.
**Written 2026-12-09 in a cloud session with no Revit - nothing below has been run, and no result is claimed.**
Two job files: [`tools/jobs/mo-ready-revit2024-2026-12-09.yaml`](../../tools/jobs/mo-ready-revit2024-2026-12-09.yaml)
(MO3, `insert-views-from-file` version 2, DRAFT - `--dry-run` 2026-12-09: *1 job(s): 1 WOULD RUN*) and the existing
[`tools/jobs/mo-heron-mo-host-revit2024-2026-11-21.yaml`](../../tools/jobs/mo-heron-mo-host-revit2024-2026-11-21.yaml)
(MO6, `publish-coordinates` version 1, ADMIN - `--dry-run` 2026-12-09: *1 job(s): 1 WILL NOT RUN IN A BATCH*, and it
prints the `validate --allow-publish` command that is the proof). `offset-line-chain` and `run-systems-analysis` are
PROVEN, so their jobs in the 2026-11-03 file read ALREADY - MO2, MO4 and MO5 are run by hand below. `C` is
`python mcp/client/heron_bridge_client.py`, from the Heron folder, `HERON_CLIENT_ID=heron-pc`, `--session <pid>` when
two Revits are connected. Revit 2024; Ask to Keep off; Changes on; Admin on for MO6 and MO7 only.

| # | Do | Look at | PASS | FAIL |
|---|---|---|---|---|
| MO0, MO1 | Make the six scratch projects and their contents by hand as MO0 and MO1 say; save each; close "Heron MO Source" and "Heron MO Link" | each title bar and view | each arrangement as listed | - fix it before the runs |
| MO2 | "Heron MO Offset", "Level 1": select T1 by hand, `C fragment --in "Heron MO Offset" offset-line-chain --set distance=500 --write` (negative first); then select every line, the same command. Then C1 alone with `--set distance=500 --set "towards=1500,1000"`; M1 with `--set distance=300 --set mode=move`; W1 with `--set distance=200` | `offsetCount`, chains, the read-back line | Negative `offsetCount` 0, T1 in `notOffset`. Positive `offsetCount` 8 in 3 chains; C1 inside meeting at both corners; M1 still closed. RECORD which way the sign took M1 and whether W1's copies join (row 5b-1458) | corners that part or overlap; a piece the read-back names |
| MO3 | `python tools/batch-prove.py tools/jobs/mo-ready-revit2024-2026-12-09.yaml --dry-run`, then without `--dry-run` and with `--session <pid>`. Then by hand, rolled back: `C fragment --in "Heron MO Insert" insert-views-from-file --set "filePath=<the same path>" --set "viewNames=MO Detail" --set "into=MO Target" --write`; then open Heron MO Source first and run the job again | the job's note; View > Switch Windows; the file time of Heron MO Source.rvt | as the job note says; into: four elements in MO Target; opened first: "already open ... left open" | `dialog_refused` on Duplicate Types; the source left open or its file time changed |
| MO4 | `C fragment --in "Heron MO Systems" run-systems-analysis --set "reportName=MO Report" --write` (negative first), then `--set "reportName=MO Systems Report"` | `reportView`, `requested`, `analysisCompleted`, `reportContent`, `outputFolder` | Negative `reportView` null, nothing made. Positive a new view, `requested` true. RECORD `analysisCompleted`, `reportContent`, and whether files appear in `outputFolder` AFTER the rollback (row 5b-1460) | a view left after the rolled-back run |
| MO5 | Save "Heron MO Systems" as "Heron MO Systems Kept"; `C fragment --in "Heron MO Systems Kept" run-systems-analysis --set "reportName=MO Systems 1" --write --apply`. Then Analyze > Systems Analysis by hand in the same copy | the view "MO Systems 1" when Revit finishes | RECORD how long Revit took and what the report shows; the hand report is of the same kind | no view, or a report of another kind |
| MO6 | Admin and Changes on. OWNER: open Project Browser > Revit Links in "Heron MO Host", copy the link instance's name exactly, and write it into the job file in place of `THE LINK INSTANCE'S NAME` (both places). Then `python tools/batch-prove.py tools/jobs/mo-heron-mo-host-revit2024-2026-11-21.yaml --dry-run` and run the `validate --allow-publish ...` line it prints (negative first is built in) | `published`, `refused`, `after` against `expected`, Heron MO Link.rvt's file time | as the job note says: negative *NOTHING WAS PUBLISHED*; positive `published` true, `waitingToSave` true, *THE LINKED FILE IS NOT SAVED YET*, link file time unchanged | published on the wrong confirm; the link file saved. After the run close the host WITHOUT saving |
| MO7 | Only after MO6 is signed: in saved copies of the host and its link, chat *"publish coordinates into Heron MO Link.rvt, confirm Heron MO Link.rvt"*, press **Keep**; then Ctrl+S | Revit's Location Position Changed question | RECORD its words and choices; choose Save; Manage > Coordinates > Report Shared Coordinates on the link and *"check the link coordinates"* in the chat give the same values as `expected`. Then once more in a fresh copy with *"save this model"* instead of Ctrl+S: RECORD what Revit does (row 5b-1461) | values differ from `expected` |
| MO8 | By hand: Modify > Offset on C1 (Numerical 500, Copy, Tab for the chain, cursor inside); Insert > Insert from File > Insert Views from File on MO Detail. Ctrl+Z once after each Heron kept run | copies, elements, the Undo list | Revit's copies where MO2's were; the same view and four elements as MO3; one Ctrl+Z per Heron run | positions differ; more than one undo step |

**Also for MO4 and MO5 (session J3, issue #906)** - a second route on Night Rig 1126, Revit 2020; either route may be run:

Prepared in a cloud session with no Revit (session J3); nothing below has been run. Issue #906.

Only MO4's missing part and MO5, which issue #906 owes for row 5b-1460. `run-systems-analysis` is PROVEN v1 on
**Revit 2020** (Night Rig 1126), whose run read *Calculating* - the analysis had not finished. Model: the saved
scratch copy **Night Rig 1126, Revit 2020** (2020.1 update or later; Energy Settings' analysis mode already
building elements). Changes on. Every command: in the Heron folder, after `set HERON_CLIENT_ID=heron-pc`, with
`--session <pid>` when two Revits are open.

- **MO4 - the rolled-back run, and the folder after it.**
  `python mcp/client/heron_bridge_client.py validate --in "Night Rig 1126" --write --setup create-energy-model --set "reportName=J3 Systems Report" --set weatherFile= --set workflowFile= --negative-set "reportName=Level 1 HVAC Plan" --negative-set weatherFile= --negative-set workflowFile= run-systems-analysis`
  Write down `analysisCompleted`, `reportContent` and `outputFolder`. Wait two minutes, then open that folder in
  File Explorer. **Record** whether new files appear there **after** the rollback, and their times. Pass: both
  recorded. Fail: Revit errors, or the negative makes a view.
- **MO4 on Revit 2024 (optional, a further release, D-131).** In Revit 2024 with a saved 2024 copy of Night Rig
  1126 open under the same title: `python tools/batch-prove.py tools/jobs/night-1126-m7-energy-revit2020-2026-11-26.yaml --release 2024 --dry-run`,
  then without `--dry-run`. Then the same look in `outputFolder`.
- **MO5 - kept, in the chat.** Save the copy as "Night Rig 1126 MO5" and keep it in front. Type: *"Run a systems
  analysis into a report view called MO Systems 1."* The reply must name `RUN_SYSTEMS_ANALYSIS`. Press **Keep**
  and note the time. **Record** how long Revit takes to finish (the report view filling in), and what the
  finished report shows. Then Analyze > Systems Analysis by hand in the same copy. Pass: a finished report, the
  time recorded, and the hand run giving a report of the same kind. Fail: no report after 30 minutes, or an
  error - write Revit's words.
