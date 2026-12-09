# Needs checking — Group EO

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-17 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group EO - a rollback that takes the last kept job's work is said, and a rollback whose additions still stand is not called complete (2026-10-17)

**Tracked as GitHub issue [#969](https://github.com/Ajmalpshaik/Heron-AI/issues/969) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

A fragment's preview is the run itself, rolled back ([D-55](../DECISIONS.md)), so Heron rolls back far more
than it keeps. [Section 1c](../fragment-issues/section-1c.md) holds three rollbacks that did not hold while
the reply said they had, and nothing checked whether a rollback had also taken the elements the **last kept**
job made - the job on screen truly kept nothing, said so, and the stage before it could be gone without a word.

**What changed.** Every write job's transaction group - the fragment write path in
[`RevitFragment.cs`](../../revit/Heron.Revit.Addin/RevitFragment.cs) and the move in
[`RevitWrite.cs`](../../revit/Heron.Revit.Addin/RevitWrite.cs) - is now rolled back through one helper,
`RollBackAndCheck`, and assimilated through one, `KeepAndWatch` - the rollbacks a declined Revit dialog causes
([Group EL](group-el.md)) included, whose refusal now says what the check found beside Revit's status. A
modeller's Keep in the Keep-or-Discard box ([Group EM](group-em.md)) is kept the same way, so its elements
are watched like any `apply`, and a Discard is a rollback like any preview's. **And the picture
of a view** ([Group ER](group-er.md)), whose group is ALWAYS rolled back: since a follow-up on 2026-10-17 its
rollbacks go through the same helper, its temporary 3D view is the addition counted back, and a loss of the
last kept job's work comes back as `keptLost` and `rollbackNote` - the chat says it instead of *"Nothing was
changed."* `tests/test_rollback_witness.py` fails any file in `revit/` that opens a group outside the check. A permanent `DocumentChanged` listener, subscribed in
`OnStartup`, counts the elements each write job adds while it runs and samples up to 200 by UniqueId. When a job
is **kept**, that sample is kept under the model's identity strings (CreationGUID from 2024, path, title - never
the Document). When the next write job **starts**, the sample is narrowed to what still resolves, so what the
modeller deleted or undid in between is never blamed on Heron. After that job's **rollback**, anything gone from
the narrowed sample is said once - *"Rolling back this run removed X of N elements the last kept job made
('NAME') - rebuild that stage"* - and the sample is forgotten. And the job's own additions are counted back as a
second witness beside Revit's status: any still standing and the reply says **THE ROLLBACK DID NOT HOLD**, and
`rolledBack` on the reply is false. A Ctrl+Z of the kept job's own undo entry, seen by the listener as
`TransactionUndone` with the name `Heron: NAME`, is reported at the next job's start as an undo, not a loss.

The bookkeeping and every sentence are in
[`HeronRollbackWitness.cs`](../../revit/Heron.Revit.Addin/HeronRollbackWitness.cs), which names no Autodesk type;
[`tests/test_rollback_witness.py`](../../tests/test_rollback_witness.py) runs it in
`tests/Heron.RollbackWitness.TestHost` and reads every rollback site as text. **What nobody has seen is Revit
reporting what the listener relies on**, and every row below is about that.

**What is compiled and what is not run.** The add-in and the test host build for all eight releases 2020 to
2027 (`tools/check-compile.py`, 2026-10-17); the members used - `UndoOperation`'s five values,
`DocumentChangedEventArgs.Operation`, `GetAddedElementIds`, `GetDeletedElementIds`, `GetTransactionNames`,
`TransactionGroup.Assimilate` returning a status, `Document.GetElement(string)` - were read out of all eight
releases' RevitAPI.dll with `tools/api-surface --members`. **None of it has run in Revit.** It works only once the
add-in is rebuilt, deployed for each Revit and Revit restarted.

**A NEW SCRATCH PROJECT, never a working model.** Make it before EO1, in Revit 2024 first: a project from the
default metric template saved as *Heron Rollback Check.rvt*, a floor plan of Level 1 open. Each write below goes
through the chat's `revit_change`, or the same add-in path from the bridge client:
`python mcp/client/heron_bridge_client.py fragment --in "Heron Rollback Check" create-wall --write [--apply]
--set level=Level 1 --set "wallType=Generic - 200mm" --set height=3000 --set structural=false --set points=...`,
three plan points in the units the card states. Read `verdict`, `rolledBack`, `rollbackReported` and
`rollbackCheck` off each reply.

| # | Run | Look for |
|---|---|---|
| ~~**EO1**~~ | Keep A, then preview B and roll it back. — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | B's reply: `rolledBack` true, `rollbackReported` true, `rollbackCheck` `added` 2… |
| ~~**EO2**~~ | Ctrl+Z on A, then B. — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | B's verdict ends with "The last kept job ('create-wall') was undone in Revit before this… |
| **EO3** | **Whether `DocumentChanged` reports the group's commits and its rollback with the right ids.** EO1's B, read off the reply | `rollbackCheck.added` equal to the walls B built (2) - **0 means the listener never saw the inner commits inside the open group**, and every other row here is then silent for the wrong reason. `eventNamed` 2: Revit's `TransactionGroupRolledBack` event named both walls as removed. **-1 means that event never reached the job** (raised after the request ended, or not at all); 0 means it came with other ids. Neither decides anything today - write down which it is **Reconciled 2026-12-03 (R1, a cloud session, no Revit; issue [#969](https://github.com/Ajmalpshaik/Heron-AI/issues/969)) - NOT struck, although #968 listed it settled:** the run table records `added` 6 (the listener saw the inner commits) and `eventNamed` 0 on every rollback that day - the row expects `eventNamed` 2 and reads -1 as *the event never reached the job*; 0 is neither. It is a finding for the owner, not a pass. |
| ~~**EO4**~~ | The negative: B deletes A's walls, and is rolled back. — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `keptLost` 0, no "Rolling back this run removed", both walls back in the model - the… |
| **EO5** | **The modeller's own delete is not Heron's.** Keep A, delete ONE of its walls by hand, then preview B | Silent, `keptChecked` 1, `keptLost` 0. Then delete the other by hand and preview B again: the verdict ends with *"What the last kept job ('create-wall') made was already gone when this run started - removed in Revit, not by this run."* once, and the next preview says nothing |
| **EO6** | **The move.** Keep A, then `preview_move` / `move_elements` on Walls with Revit refusing (a pinned wall in a workshared copy, or whatever makes `transaction.Commit()` fail) | The `move_failed` message is the one it always was, with no loss sentence; A's walls still there. A move that SUCCEEDS leaves A watched - a following EO1 B still reports `keptJob` "create-wall" |
| **EO7** | EO1 and EO2 once on Revit 2020 and once on 2027 | The same answers. 2020 has no CreationGUID, so the model is keyed by path and title alone - a Save As between A and B must leave B silent (a new key, so nothing is watched), never a false loss |
| **EO8** | *Not a proof - an observation.* Ctrl+Y after EO2's Ctrl+Z, then preview B | Silent, `keptChecked` 2 - the redo was seen and A is watched again. If B says A was undone, the listener did not see `TransactionRedone` with the same name **Reconciled 2026-12-03 (R1, a cloud session, no Revit; issue [#969](https://github.com/Ajmalpshaik/Heron-AI/issues/969)) - NOT struck, although #968 listed it settled:** the run table says *not runnable as written* (a rolled-back Heron run empties Revit's Redo list, so there is no Ctrl+Y to test). The question is answered, but not as the row's pass reads; whether to retire the row is the owner's call. |
| **EO9** | **A picture after a kept job.** Keep A as in EO1, then `revit_view_image` with `elements` set to the ids of A's two walls | The picture, and the chat's words end *"The temporary view is gone - Revit rolled it back. Nothing was changed."*; A's walls still there; no temporary 3D view left under 3D Views in the Project Browser. The reply's `keptLost` 0 and `rolledBack` true. Then keep A again, press Ctrl+Z on it, and picture the floor plan in front by name (`view` Level 1): the words carry *"The last kept job ('create-wall') was undone in Revit before this run started"* beside the picture |

**What no row here can arrange: a real loss.** The sentence *"Rolling back this run removed X of N elements the
last kept job made"* exists for section 1c's kind of failure, and nobody knows how to cause one on purpose - the
three on record came from a dialog-raising transfer, a cascading delete and a plain rename. The host proves what
Heron says when one happens; only the next one, met in a real model, proves Revit can produce one for it to see.

### The 2026-10-18 run

**On the owner's laptop, 2026-10-18.** Revit 2024.3 session 63712, and for the rows marked 2027 Revit 2027.3
session 22024, both on add-in `0.1.0+48230c8c` - `main`, Debug, deployed 08:45 local by this run with
`tools/deploy-addin.ps1` for 2024, 2026 and 2027. Revit 2020 session 55496 belonged to another chat and ran
`ab77d5fb`; **nothing here ran on Revit 2020.** Models, all scratch copies in `%TEMP%\heron-work\safety-1018\models`:
*Heron Safety 2024* (Autodesk's `rme_basic_sample_project.rvt`, via the move-rails chat's *Rails-X2*; 21,562
elements at open), *Heron Guard B 2024* (a copy of *Rails-S*, the Dynamo sample) and *Heron Safety 2027* (Revit
2027's `Snowdon Towers Sample HVAC.rvt`, links unresolved; 9,813 elements). Changes, Admin and Publish on except
where a row says. **The owner pressed every Keep, Discard, Esc, X and Undo himself;** nothing answered a box for
him. Undo lists were read with UI Automation, read-only. Throwaway probe fragments were made in `brain/fragments/`
for the session and deleted by name at the end - none is committed.

With `CREATE_DUCT` in place of `CREATE_WALL` on 2024, and `CREATE_LEVEL` on 2027. A is a duct kept through the
Keep box; B is a rolled-back run from the command line (`--write`, no `--apply`).

| # | Release | What was run and what came back | State |
|---|---|---|---|
| EO1 | 2024 | B after A (a kept duct, 3 elements): `rolledBack` and `rollbackReported` true, `rollbackCheck` `added 6`, `checked 6`, `standing 0`, `keptJob create-duct`, `keptChecked 3`, `keptLost 0`; *"none of the 6 elements this run added is still in the model"*; no *"Rolling back this run removed"* | **PASS** |
| EO2 | 2024 | He clicked Revit's Undo once on `Heron: create-duct`, then B: *"The last kept job ('create-duct') was undone in Revit before this run started, so this run did not remove what it made."*, `keptLost 0` | **PASS** |
| EO3 | 2024 | `added` 6 - the listener saw the inner commits. `eventNamed` 0 on every rollback this day | recorded: **0** |
| EO4 | 2024 | `delete-elements` (no apply) on A's duct, selected: 9 deleted (`alsoWent` 8), rolled back, `keptLost` 0, no loss sentence, 21,568 back and both ids present | **PASS** |
| EO5 | 2024 | A kept (duct 892313), he deleted it by hand - its system and helper went with it. B: *"What the last kept job ('create-duct') made was already gone when this run started - removed in Revit, not by this run."*; the next B said nothing. The one-of-several half could not be separated - the delete took all three | **PASS** (second half) |
| EO6 | - | No refused move arranged | **NOT RUN** |
| EO7 | 2027 | EO1: B after the kept level - silent, `keptJob create-level`, `keptChecked 1`, `keptLost 0`. EO2: his Undo, then B - *"was undone in Revit before this run started"*. 2020 not run | **PASS** on 2027 |
| EO8 | 2024 | **Not runnable as written:** after EO2's B, Revit's Redo was empty - a rolled-back Heron run empties the modeller's Redo list | answered: **a preview takes Redo away** |
| EO9 | 2024 | `revit_view_image` with A's duct: `capture_failed` - [5b-1090](../fragment-issues/section-5b-rows-1076-1100.md) | **FAIL** |

### A change that did not come back - 2026-11-16, for A16b

[A16b](group-a.md) is a rename reported rolled back while 8 views still read `HERONL2`, and nothing above could
see it: every row here counts what a job **added**. Since 2026-11-16 the fragment write path also reads back
what a job **changed**. Before the job starts, the elements it was handed (a chain, ids in the request) and the
modeller's selection are read with D-156's reader - up to 50. They are read again just before the rollback,
which says what the job changed, value by value, and a third time after it. A value the job changed that does
not read as it did before withdraws *"nothing was kept"*: the verdict says **THE ROLLBACK DID NOT HOLD** -
*"... all 8 elements this run changed that Heron read back still hold the change (Views: Name reads 'HERONL2',
was 'L2')"* - `rolledBack` is false, and `rollbackCheck` carries `changed`, `changedChecked` and
`changedStanding`. An element that cannot be read after the rollback is counted in neither. *Edited by* is
not counted as the change: whether a rollback gives a borrowed element back has not been seen in Revit.

The rule is in [`HeronRollbackWitness.cs`](../../revit/Heron.Revit.Addin/HeronRollbackWitness.cs) and the host
runs it - a rename that stood, a parameter that stood, a clean rollback, an element that could not be read.
**None of it has run in Revit.** What it does not see: a changed element neither handed nor selected, more than
50, a job with write setup steps (only the selection is read then), a delete that stood, and the move and the
picture (`RevitWrite.cs`, `RevitCapture.cs`), which read nothing before.

**LOCAL, on the owner's Windows PC, after the add-in is rebuilt and deployed and Revit restarted.** A scratch
copy, never a working model - EO10 may leave it renamed, which is what A16b did.

| # | Run | Look for |
|---|---|---|
| **EO10** | **A16b again, the way it happened.** In a scratch copy with floor plans named `L...`: `python mcp/client/heron_bridge_client.py validate edit-text-values --write --setup find-views --keep-chain --set viewType=FloorPlan --set nameContains= --set field=Name --set mode=replace --set text=L --set replacement=HERONL` - **no `--apply`**, so nothing is kept. Then `find-views` again from a separate call, and read each name | **The reply agrees with the names, whichever way it went.** Names back as before: `rolledBack` true, `changedStanding` 0, and the verdict says the N elements this run changed *"read as they did before it"*. Any still `HERON...`: **THE ROLLBACK DID NOT HOLD**, `rolledBack` false, and `changedStanding` equals how many `find-views` reads as `HERON...`. **FAIL:** a verdict that says it held while a name reads `HERON...` (A16b again, unseen), or one that says it did not hold while every name is back (a false alarm). A16b was intermittent, so run it ten times as A16b asks and record each |
| **EO11** | **The same rename, Discarded.** *Ask to Keep* on, the same `edit-text-values` through the chat's `revit_change` on views selected in the Project Browser, and press **Discard** | The Discard verdict, and if any name stood, the sentence *"... still hold the change (Views: Name reads ..."* after it. Then the names, read as in EO10. Whether a Project Browser selection reaches `Selection.GetElementIds` at all is part of the answer - if `changed` is 0 on the reply while views were renamed, it did not |
| **EO12** | **The negative: a clean rollback on a workshared model must not cry wolf.** A local copy of a workshared scratch model, `write-element-parameters` (`Comments` = `X`) on 3 selected ducts, `--write`, no `--apply` | `rolledBack` true, `changedStanding` 0, no *"did not hold"*. Then read *Edited by* on the 3 ducts: record whether they are still borrowed after the rollback - that is what decides whether *Edited by* has to stay out of the check |
| **EO13** | EO10 once on Revit 2020 and once on 2027 | The same answers. Every member it calls compiles for 2020 to 2027 (`tools/check-compile.py`, 2026-11-16); that is the API surface agreeing, nothing more |

### 2026-11-16, night - EO10 to EO13 not run

| Row | Result |
|---|---|
| EO10 | **NOT RUN - Revit 2024's memory.** By the time this row came up, Revit 2024 (session 8292, the night's proving run and these rows) held 13.5 GB private, past the owner's 13 GB night limit; opening the Snowdon copy (22.8 MB) on top was not risked, and Revit is never closed at night. Owed on a fresh Revit 2024 start |
| EO11 | **NOT RUN** - the owner presses Discard, with Ask to Keep on |
| EO12 | **NOT RUN - no workshared scratch model on this PC**; every .rvt under `%TEMP%\heron-work` reads *"Worksharing: Not enabled"*. Making one is his yes and his hands |
| EO13 | **NOT RUN** - Revit 2020 and Revit 2027 each started, one at a time; his hands |

## Ready to run (2026-12-09)

*Written by session J1, a cloud session with no Revit, from this file's rows and the cards - **nothing here was run**. Scratch copies only, never a live project. Record each result in this file's own row, as the row says; tick nothing here.*

**EO10 - A16b again** (issue #898, rows 10 and 19). Scratch copy with floor plans named `L...`; note each plan's name first. From a terminal, ten times:
`HERON_CLIENT_ID=j1-eo10 python mcp/client/heron_bridge_client.py validate edit-text-values --write --setup find-views --keep-chain --set viewType=FloorPlan --set nameContains= --set field=Name --set mode=replace --set text=L --set replacement=HERONL` - no `--apply`.
After each, in the chat: *"list the floor plan views"* - and compare with the Project Browser.
- **Pass:** names back as before, `rolledBack` true, `changedStanding` 0 - or, if any reads `HERON...`, the verdict says *THE ROLLBACK DID NOT HOLD* and `changedStanding` equals that count. **Fail:** the verdict says it held while a name reads `HERON...`, or says it did not hold while every name is back.

**EO11 - the same rename, Discarded.** *Ask to Keep* ON. Select the `L...` floor plans in the Project Browser. In the chat: *"in the selected views, replace L with HERONL in the name"*. Press **Discard**.
- Look at: the Discard words and the Project Browser names. **Pass:** names back, and if any stood, the sentence *"... still hold the change (Views: Name reads ..."*. Write down whether `changed` was 0 (the Browser selection did not reach Heron).

**EO12 - a clean rollback on a workshared model must not cry wolf.** Needs a local copy of a workshared **scratch** model - making one is the owner's yes and hands. Select 3 ducts; from a terminal:
`HERON_CLIENT_ID=j1-eo12 python mcp/client/heron_bridge_client.py fragment write-element-parameters --write --set parameterName=Comments --set value=X` - no `--apply`. (`write-element-parameters` is DRAFT; this run is about the rollback, not the card.)
- **Pass:** `rolledBack` true, `changedStanding` 0, no *"did not hold"*. Then read *Edited by* on the 3 ducts and write it down.

**EO13 - EO10 once on Revit 2020 and once on Revit 2027.** The same command and the same pass/fail as EO10, one run on each release.

**EO9 - a picture after a kept job.** *Ask to Keep* OFF. In the chat: *"make wall A"* as EO1 says, then *"show me a picture of those two walls"* (`revit_view_image` with the two walls' ids).
- Look at: the picture; Project Browser > 3D Views (no new temporary view); the chat's last words.
- **Pass:** the words end *"The temporary view is gone - Revit rolled it back. Nothing was changed."*, `keptLost` 0, `rolledBack` true. Then keep A again, press **Ctrl+Z**, and *"picture the Level 1 floor plan"* - the words carry *"The last kept job ('create-wall') was undone in Revit before this run started"*. **Fail:** `capture_failed` (row 5b-1090), or a 3D view left behind. Do this on Revit 2020, 2024 and 2027 ([Group ER](group-er.md) ER10).

### Ready to run (2026-12-09, J4)

*A second block for the same rows, written in parallel by session J4 (issue-side links point here). Session J1's block above is the other; where they differ, the row itself decides.*

*Written by session J4 for issue [#969](https://github.com/Ajmalpshaik/Heron-AI/issues/969) - a cloud session, no Revit, nothing run, nothing struck.* Taken from the rows above. Scratch copies only. "Keep A" and "preview B" are EO1's: A a kept `create-wall` of two walls, B a preview (rolled back) of another wall build - the full row is in git history ([archive](../needs-checking-archive/README.md)). Read each reply's `rollbackCheck`, `keptChecked`, `keptLost`, `rolledBack`. No card is proved here: EO10, EO12 and EO13 run PROVEN cards through the command line, so no job file.

- **EO3** - EO1's B again; read `rollbackCheck.added` and `eventNamed`. PASS as written: `added` 2, `eventNamed` 2. The 2026-12-03 note: `eventNamed` 0 was seen, which the row does not define - write down the number; settling it is the owner's call.
- **EO5** - Keep A, delete ONE of its walls by hand, preview B. PASS: silent, `keptChecked` 1, `keptLost` 0. Delete the other, preview B: ends once with *"What the last kept job ('create-wall') made was already gone when this run started - removed in Revit, not by this run."*; the next preview says nothing.
- **EO6** - Keep A, then a move of Walls that Revit refuses (a pinned wall in a workshared copy; OWNER: what makes the move's commit fail on this PC). PASS: the usual `move_failed` message, no loss sentence, A's walls there. A move that succeeds leaves A watched: a following B still reports `keptJob` "create-wall".
- **EO7** - EO1 and EO2 on Revit 2020 and on 2027. PASS: the same answers; on 2020 a Save As between A and B leaves B silent, never a false loss.
- **EO8** - Not runnable as written (a rolled-back run empties Redo). Retire or re-word: the owner's call. Nothing to run.
- **EO9** - Keep A; *"show me a picture of these two walls"* (A's ids). PASS: the picture; the words end *"The temporary view is gone - Revit rolled it back. Nothing was changed."*; A's walls there; no temporary 3D view in the Project Browser; `keptLost` 0, `rolledBack` true. Then keep A again, Ctrl+Z, *"show me a picture of Level 1"*: the words carry *"The last kept job ('create-wall') was undone in Revit before this run started"*.
- **EO10** - Scratch copy with floor plans named `L...`, ten times: `python mcp/client/heron_bridge_client.py validate edit-text-values --write --setup find-views --keep-chain --set viewType=FloorPlan --set nameContains= --set field=Name --set mode=replace --set text=L --set replacement=HERONL` (no `--apply`), then `python mcp/client/heron_bridge_client.py fragment find-views --set viewType=FloorPlan --set nameContains=` and read each name. PASS: the reply agrees with the names - all back: `rolledBack` true, `changedStanding` 0; any `HERON...`: THE ROLLBACK DID NOT HOLD, `changedStanding` equal to that count. FAIL: a verdict that disagrees with the names. Record all ten.
- **EO11** - Ask to Keep ON; select floor plans in the Project Browser; *"replace L with HERONL in these view names"* (`edit-text-values`); press **Discard**. PASS: the Discard verdict, and if any name stood, *"... still hold the change (Views: Name reads ..."*; names read as in EO10. `changed` 0 while views were renamed means a Browser selection did not reach Heron - write it down.
- **EO12** - Local copy of a workshared scratch model (OWNER: none exists - make one): select 3 ducts, `python mcp/client/heron_bridge_client.py fragment write-element-parameters --set parameterName=Comments --set value=X --write` (no `--apply`). PASS: `rolledBack` true, `changedStanding` 0, no *"did not hold"*. Then read *Edited by* on the 3 ducts and write down whether they are still borrowed.
- **EO13** - EO10 once on Revit 2020 and once on 2027. PASS: the same answers.
