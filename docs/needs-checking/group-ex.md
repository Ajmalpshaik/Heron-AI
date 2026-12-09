# Needs checking — Group EX

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-10-17 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group EX - the run guard: a running job cannot save, sync, export or print what its operation does not allow (2026-10-17)

**Tracked as GitHub issue [#969](https://github.com/Ajmalpshaik/Heron-AI/issues/969) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

Constitution Article 10 - *"Never synchronise, publish or share on your own initiative ... Neither is any
export to a shared location"* - and Golden Rule 17 were sentences with nothing in code behind them. The
add-in listened to `ViewActivated`, `DocumentClosing`, `Idling` and `DocumentClosed`, so a MODIFY fragment
calling `doc.Save()`, a sync or an export met nothing at all.

**What changed.** [`HeronRunGuard`](../../revit/Heron.Revit.Addin/HeronRunGuard.cs) is armed by the dispatcher
around each job, in a `finally`, and listens for `DocumentSaving`, `DocumentSavingAs`,
`DocumentSynchronizingWithCentral`, `FileExporting`, `ViewExporting`, `DocumentPrinting`, `DocumentCreated`,
`DocumentOpened` and `DocumentChanged`. [`HeronRunPolicy`](../../revit/Heron.Revit.Addin/HeronRunPolicy.cs)
decides, from the operation's registry risk and where the document came from:

- **Publish** (`run_fragment_publish`) - nothing is cancelled; the guard stands aside.
- **Admin** - may start a family or project file and save it; a save, sync, export or print of a model that
  was open when the job began is cancelled (`e.Cancellable` asked first).
- **Everything else** - the same, and a new document (`DocumentCreated`) is refused - except, since
  2026-10-18, a family `EditFamily` opened, which Revit reports the same way (the section on rows 5b-1091
  and 5b-1092 below).
- **A document the job opened** is its own at every level; **one it left open in the background** - not
  linked, no `GetOpenUIViews()`, not open at the start - is closed with `Close(false)` as the job ends.
- **A committed change to another open model** cannot be cancelled: the job's group is rolled back, and the
  reply says that model's change stands and Heron cannot undo it (`changed_other_model`).
- **Heron's own export** - `capture_view`'s `ExportImage` into Heron's own capture folder - sits inside
  `HeronRunGuard.HeronExports()` and is let through; a save, sync or print inside it is still judged.
- **Before `group.Assimilate()`** the switches are read again from `heron.config` and `HeronStop.IsStopped`
  asked again; either refusing rolls the job back (`permission_withdrawn`).

Every refusal goes back as `run_guard`, `changed_other_model` or `permission_withdrawn`, the record rides on
the reply as `guardBlocked`, `guardStopped`, `guardRefusedDocuments`, `guardChangedElsewhere`, `guardOpened`,
`guardClosed` and `guardNotClosed`, the audit line carries `blocked` and `closed` when either is above 0, and the add-in log has a
`Run guard ...` line for each cancel and each close.

**What is compiled and what is not run.** The add-in and `tests/Heron.RunGuard.TestHost` build on all eight
releases 2020 to 2027 (`python tools/check-compile.py`, 2026-10-17); `python tests/test_run_guard.py` runs
the policy in its test host and reads the wiring as text. **None of it has run in Revit.** Every event and
member it uses was read out of each release's `RevitAPI.dll` with `tools/api-surface --members` - which says
the events EXIST on all eight, not that Revit raises them for the calls below, nor which can be cancelled.

**SCRATCH MODELS ONLY, never a working model, Revit 2020 first.** Make *Heron Guard A.rvt* and *Heron Guard
B.rvt* from the default metric template, and *Heron Guard Probe.rfa* from *Metric Generic Model.rft*, all in
one scratch folder. The probes below are scratch fragment folders made on the test PC under
`brain/fragments/` and **never committed** - delete each after its row. Rebuild and deploy the add-in for
the release under test and restart Revit first. Read what the guard did from the add-in log's `Run guard ...` lines and the audit line (`blocked`,
`closed`): the command-line client prints only a refusal's code and message, never the `guard...` fields.

| # | Run | Look for |
|---|---|---|
| ~~**EX1**~~ | Changes and Publish on. — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `saved true`; B's file time moves; no `run_guard`; the audit line carries no `blocked`. |
| **EX2** | Changes on, Publish off. A scratch MODIFY fragment `guard-probe-save` that draws one model line in `doc` and then calls `Save()` on the open *Heron Guard B* (found by its path); `fragment --in "Heron Guard A" guard-probe-save --write` (no `--apply`: since D-117 it is refused for a DRAFT probe). Then a second probe, `guard-probe-export`, that draws the line and exports A's default 3D view to DWG in the scratch folder | Each comes back `run_guard`: *"Stopped before it happened: a save of 'Heron Guard B'"* (then *"an export from 'Heron Guard A'"*), *"Revit confirmed it"*; the model line is NOT in A; B's file time and the scratch folder are unchanged; the log has `Run guard cancelled Save ...`; the audit line says `blocked 1` or more. **The negative**: the same probe with its save line deleted comes back as an ordinary preview, rolled back (a DRAFT probe is never kept), and its audit line carries no `blocked` |
| **EX3** | **Which events can be cancelled, on 2020 and on 2027.** EX2's probe once for each act: `Save`, `SaveAs` to a new scratch path, `SynchronizeWithCentral` on a workshared scratch copy, a DWG export (`FileExporting`), an image export (`ViewExporting`), a print to a PDF printer (`DocumentPrinting`) | For each, the log's `Run guard cancelled ...` or `Run guard could NOT cancel ...` line, written into a table per release. Every `true` is stopped before it happened; every `false` must read **COULD NOT BE STOPPED ... may already have happened** - and is then a defect in this row's own words to record, with the file it wrote. Note which acts raised NO event at all - those the guard cannot see |
| **EX4** | **`Close(false)` on another document while a group is open.** Publish on: `upgrade-family-files` (PROVEN), which opens files and closes them itself inside its group, on a folder of two scratch families. Then a scratch MODIFY probe that opens *Heron Guard Probe.rfa* with `OpenDocumentFile` and returns without closing it | `upgrade-family-files` answers exactly as its proof did, and the log has no `Run guard closed` line for it. The probe is kept, the log says `Run guard closed 'Heron Guard Probe' unsaved` and the audit line `closed 1`; View > Switch Windows does not list it; the .rfa's file time is unchanged **Reconciled 2026-12-03 (R1, a cloud session, no Revit; issue [#969](https://github.com/Ajmalpshaik/Heron-AI/issues/969)) - NOT struck, although #969 listed it settled, because the code it tested moved afterwards:** it passed on the 2026-10-18 run (Revit 2024, `upgrade-family-files` upgraded 2, failed 0, the probe closed unsaved, audit `closed 1`), and the same day the run guard's handling of family documents was rebuilt ([rows 5b-1091 and 5b-1092](../fragment-issues/section-5b-rows-1076-1100.md)). EX13 to EX17 repeat the rows that failed; none repeats this one. Re-run it with them. |
| **EX5** | **A thrown fragment's EditFamily document gets closed.** A loaded family in *Heron Guard A*. A scratch READ probe that calls `doc.EditFamily` on it and then throws | `fragment_threw` with the probe's message; the log's `Run guard closed` line names the family; Switch Windows shows no family window; A is untouched. **And write down whether the log has a `Run guard saw ... open` line**: whether Revit raised `DocumentOpened` for `EditFamily` at all - the guard knows the document is the job's because it was not open at the start, not because of that event |
| **EX6** | **OpenAndActivate windows are kept.** `open-family-for-editing` (EXECUTE, PROVEN) on a loaded family; then, Admin on, `create-family-document` (ADMIN, PROVEN) with a new scratch path | The family editor window is open and in front after each, and neither job closed it: no `Run guard closed` line for it. `create-family-document`'s `SaveAs` went through - the .rfa exists - with no `run_guard`: Admin may save a file it started. **Then once more with that family ALREADY open in the Family Editor before the run**, and write down what happens: if `EditFamily` hands back the open document, it was open at the start, so the guard cancels its `SaveAs` to a temporary path - which would otherwise re-point the modeller's own family at that path - and the job is `run_guard` |
| **EX7** | **Changes switched off while a job runs.** A scratch MODIFY probe that draws one model line and then sleeps 20 seconds (`System.Threading.Thread.Sleep(20000)`), run with `--write --apply`. **NOT ARRANGEABLE AS WRITTEN:** the row turned Changes off during the sleep by editing `heron.config`, but since D-166 that line is ignored (the switches are held in Revit's memory, off at every start) and heron-guard refuses the write; Heron's Settings cannot be clicked while Revit runs the job, and a DRAFT probe cannot be run with `--apply`. OWNER: say how Changes is turned off mid-run, or close the row as not arrangeable | `permission_withdrawn`: *"... the Changes switch was turned off while it ran, so Heron did not keep it"* and *"Revit confirmed it"*; the line is NOT in the model. **The negative**: the same run with the file left alone keeps the line. And once with `"apply": "ask"` (D-119): change the file while the Keep or Discard box is up, then press Keep - still `permission_withdrawn`, because the switches are read after the modeller answers Then once with `HeronStop` if the owner has a way to set it by then - nothing on the ribbon does today |
| **EX8** | **transfer-views-between-documents still works.** *Heron Guard B* with one drafting view, A in front; `transfer-views-between-documents` (MODIFY, PROVEN) from B into A, `--write --apply` | The view arrives in A exactly as the fragment's proof says; no `changed_other_model`, no `run_guard` - B was only read. If Revit raises `DocumentChanged` for B here, this row FAILS and the policy is wrong about D-47's own pattern |
| ~~**EX9**~~ | A change to another open model. — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `changed_other_model`: "It changed 'Heron Guard B' ... |
| ~~**EX10**~~ | A new document under a change. — [full row removed 2026-11-24 - in git history](../needs-checking-archive/README.md) | `run_guard` naming the new document and the Admin switch; the scratch path has NO file… |
| **EX11** | *Watching, not a proof.* **The guard costs the modeller nothing between jobs.** With no chat connected, on a large real model's detached copy: time a Copy of a few thousand elements and a Ctrl+S, once with Heron's add-in loaded and once with it removed from the Addins folder | The same times within a second or so, and no `Run guard` line in the add-in log - every handler returns at once while no job is armed. `DocumentChanged` is now subscribed for the whole session, so this is the row that says whether that costs anything |
| **EX12** | **Heron's own picture still works.** With the guard armed, `revit_view_image` (`capture_view`, ANALYZE) on *Heron Guard A*: once for a named view, once for two elements by id | A picture comes back both times, no `run_guard`, no `Run guard cancelled` line in the log - the export is inside `HeronExports()`. **And write down which events `ExportImage` raised**, if any `Run guard` line names one: that says whether a fragment's image export is caught by `FileExporting`, `ViewExporting` or neither (EX3's image row) |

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

*Heron Safety 2024* was A, in front; *Heron Guard B 2024* was B, open behind it. The probes were MODIFY
fragments run with `--write` and no `--apply`: since D-117 the command line refuses `--apply` for a DRAFT -
*"zz-ej-runaway-probe is DRAFT ... Heron will not let it change a live model (Constitution Article 11). Nothing
was sent to Revit."* - so a row's *"KEPT as an ordinary change"* cannot happen with a probe, and the negatives
below are rolled-back runs. Every refusal below is read off the add-in log's `Run guard ...` lines and the
audit line.

| # | Release | What was run and what came back | State |
|---|---|---|---|
| EX1 | 2024 | `save-document` on B, Publish on, `--apply`: `saved true`, B's file time 09:13:15 → 09:16:20, no `run_guard`, no `blocked`, nobody asked (no change counted in A). With Publish OFF (his ribbon, 06:37:03): `publish_disabled`, B's file time unchanged | **PASS** |
| EX2 | 2024 | Save probe: the save of B **was cancelled** - *"Run guard cancelled Save of 'Heron Guard B 2024'"*, B's file time unchanged, A rolled back - but the reply was `changed_other_model`, not `run_guard`: Revit committed *"Store dependencies"* in B before `DocumentSaving` ([5b-1092](../fragment-issues/section-5b-rows-1076-1100.md)). Export probe: `run_guard` *"Stopped before it happened: an export from 'Heron Safety 2024'"*, no DWG written, `blocked 1`. Negative (the line alone): ran, rolled back, no guard line, no `blocked` | **FAIL** (the save's code and words); export and negative **PASS** |
| EX3 | 2024 | Save: cancelled (EX2). Save As of B to a new path: cancelled, `run_guard`, no file. DWG export: cancelled. `ExportImage`: cancelled (the log names it *Export*). No *"could NOT cancel"* line. Sync and print not arranged; 2027 not run | **part** |
| EX4 | 2024 | `upgrade-family-files` (PUBLISH, PROVEN) on two scratch families: upgraded 2, failed 0, no `Run guard closed` line for them. The probe that opens *Heron Guard Probe.rfa* and returns: *"Run guard closed 'Heron Guard Probe' unsaved"*, audit `closed 1`, the file's time unchanged | **PASS** |
| EX5 | 2024 | READ probe, `EditFamily` then a throw: the family was closed (*"Run guard closed 'M_WSHP ... .rfa' unsaved"*), but the reply was `run_guard` *"It started a new document - '(unnamed)'"*, not `fragment_threw`. **No `Run guard saw ... open` line: Revit raised `DocumentCreated` for `EditFamily`** - [5b-1091](../fragment-issues/section-5b-rows-1076-1100.md) | **FAIL** (the code it answers with) |
| EX6 | 2024 | `open-family-for-editing` (EXECUTE, PROVEN) on the M_WSHP family: `run_guard` - the new-document refusal and its `SaveAs` to the scratch folder cancelled, `blocked 2`; no family left open. And `REPORT_FAMILY_TABLES_IN_PROJECT` (READ, PROVEN) through the chat: refused, *"started a new document - '(unnamed)' x3"*. `create-family-document` not run | **FAIL** - a regression of two PROVEN fragments, 5b-1091 |
| EX7 | - | Needs `write.enabled` edited in the owner's `heron.config` while a job runs - this run does not touch that switch; and a DRAFT probe cannot be kept to reach the re-read | **NOT RUN** |
| EX8 | - | B has no drafting view arranged | **NOT RUN** |
| EX9 | 2024 | Probe committing a model line in B in B's own transaction: `changed_other_model` *"THAT CHANGE IS COMMITTED IN 'Heron Guard B 2024' AND HERON CANNOT UNDO IT"*, A rolled back; B's own Undo list shows *"zz probe line in B"* | **PASS** |
| EX10 | 2024 | `NewFamilyDocument` + `SaveAs`: `run_guard` naming *Family1* and the Admin switch, the `SaveAs` cancelled, no file, *"Run guard closed 'Family1' unsaved"*, audit `blocked 2`, `closed 1` | **PASS** |
| EX11 | - | Not timed | **NOT RUN** |
| EX12 | 2024 | `revit_view_image` of a named view with the guard armed: pictures, no `Run guard` line. The element half fails for its own reason ([5b-1090](../fragment-issues/section-5b-rows-1076-1100.md)) | **PASS** (named view) |

### 2026-10-18 - what the run guard does with EditFamily, and with Revit's own step in a save (rows 5b-1091 and 5b-1092)

**Decided and changed in the add-in after the run above, in a cloud session: compiled for 2020 to 2027
(`python tools/check-compile.py`), tested by [`tests/test_run_guard.py`](../../tests/test_run_guard.py) -
the host's sections 10 and 11 and the wiring's EditFamily checks, 44 of which FAILED on the code as it
stood and all pass now. Nothing here has run in Revit.**

**1. How the guard tells a family the project already holds from a file the job starts.** The run gave
the guard nothing to go on but a title: `EditFamily` raised `DocumentCreated` untitled (EX5, *"refused a
new document, ''"*), `NewFamilyDocument` raised it named *Family1* (EX10). A title is not a rule. **The
job's own code is.** The executor hands the guard the fragment's C# and every setup step's before any of
it runs (`HeronRunGuard.Code`, decided in `HeronRunPolicy.Reads`), and a document Revit reports as
created is **a family EditFamily opened** - origin `EditedByJob` - only when all three hold:

- it is a family document (`IsFamilyDocument`, read when the event comes; unreadable counts as no);
- the code calls `EditFamily`;
- the code names **none** of the calls that can start a document: `NewFamilyDocument`,
  `NewProjectDocument`, `NewProjectTemplateDocument`, `OpenIFCDocument` and `OpenBuildingComponentDocument`
  (2020 to 2023) - every `Application` method in `RevitAPI.dll`, 2020 to 2027, that returns a `Document`
  and is not `OpenDocumentFile`, read with `tools/api-surface --members` the same day. `OpenDocumentFile`
  is left out on EX4's evidence: the family it opened was closed as the job's own, never refused as new.

Anything else is a file the job started and is judged exactly as before. **EX10 is not weakened:** its
probe names `NewFamilyDocument`, so its document stays refused below Admin and its Save As cancelled. The
code is read as it is, comments and strings included, so a starter named anywhere holds the job to the
strict rule - the reading errs towards refusing. A family EditFamily opened is never refused as new, a
change inside it is not a change to another model, and as the job ends it is closed unsaved if no window
shows it, as before.

*Not chosen:* matching the document against the families of an open project - at `DocumentCreated` it has
no title to match, matching later needs it still open, and `REPORT_FAMILY_TABLES_IN_PROJECT` closes each
family itself; and *Family1*, `NewFamilyDocument`'s own title, is a name a project can hold. Watching the
`EditFamily` call itself - the add-in cannot see a call a fragment makes, only the fragment's code.
*The limit:* code that builds a call's name at run time and reaches it by reflection can hide a starter;
no guard inside Revit's own process is a defence against that, as `HeronRunGuard.HeronExports` already
says.

**2. Whether a fragment may save a family EditFamily opened - `open-family-for-editing`'s Save As to its
folder.** **Yes at EXECUTE and above, and no below.** A job that acts may write its own copy out:
`open-family-for-editing` (EXECUTE, through `run_fragment_show`) saves it to the folder its request names
and opens that file in a window, which is its whole design. A read - READ, ANALYZE (`run_fragment_read`)
and SUGGEST - may look inside a family and never write one out: a read that saved the project's families
to disk would be `export-families` (PUBLISH) under no switch at all. Publish stands aside as it always
did, and a level nobody has added yet is held to the strict rule. **What this does not judge is where the
file goes.** EXECUTE needs no switch, and the guard cannot tell a scratch folder from a shared one, so an
EXECUTE job writes its copy into either as freely - Article 10's *"export to a shared location"* is not
held there. **The owner's call, 2026-10-18: keep it to any path for now.** Narrowing it to a temporary
folder would be one test of the Save As event's path in the policy, and it would refuse
`open-family-for-editing` whenever its folder is anywhere else; it stays open to be asked again.

**3. Revit's own step in a save the guard cancelled (5b-1092).** A commit in another open model is **the
save's, not a change**, when every transaction it names is `Store dependencies` - the English name,
matched exactly - it is in the model whose save, Save As or sync the guard cancelled, and nothing else was
recorded between the two: just before the cancel, as EX2 saw, or just after it. The answer is then
`run_guard`; `blocked` counts the save once; and the refusal still says it, because that model's undo list
does hold the entry - *"Revit committed 'Store dependencies' in 'B' itself as a save of it began - Revit's
own step, not a change this job made. It shows in that model's undo list."* The reply's `guardStopped`
line carries `revitCommitted`. **Both tests, because either alone is wrong:** next to the save alone, EX9's
committed line followed by a save that raised no step of Revit's - EX3's Save As raised none - would be
called stopped before it happened; the name alone would hide such a step anywhere in the job. A job's own
commit in B before its save is still `changed_other_model`, naming that commit only. *The limits:* a Revit
in another language names the step otherwise, and its commit is then a change as before - the false
alarm, never the silence; a fragment that names its own transaction `Store dependencies` and commits it
in B straight beside a cancelled save is taken as the save's.

**SCRATCH MODELS ONLY, as above, and Revit 2024 and then Revit 2020 for each row** - 2024 is where the
faults were seen, and nothing in the run above ran on 2020. Rebuild and deploy the add-in from this
change for both releases and restart Revit first. The probes are scratch fragments made on the test PC
and never committed, as above.

| # | Run | Look for |
|---|---|---|
| **EX13** | **EX2 again - the save probe** - on 2024, then on 2020: draw a model line in A and call `Save()` on the open B. **The negative**: EX9's probe line committed in B in B's own transaction, then `Save()` on B | `run_guard`, not `changed_other_model`: *"Stopped before it happened: a save of 'Heron Guard B ...'"* and *"Revit committed 'Store dependencies' in 'Heron Guard B ...' itself as a save of it began - Revit's own step"*; no *"CANNOT UNDO"*; the audit line `blocked 1`; B's file time unchanged; B's undo list holds *"Store dependencies"*. On 2020 write down whether Revit commits that step at all - if not, the plain `run_guard` of EX2 and no such sentence. **The negative**: `changed_other_model` naming *'zz probe line in B'* and not *Store dependencies*, and the save still stopped |
| **EX14** | **EX5 again - a READ probe that calls `doc.EditFamily` on a loaded family and then throws** - on 2024, then on 2020 | `fragment_threw` with the probe's message, no `run_guard`; the log has *"Run guard took a new family document as one EditFamily opened during run_fragment_read"* and *"Run guard closed '<family>.rfa' unsaved"*; Switch Windows shows no family window; A untouched. **On 2020 write down which line comes**: the "took" line means Revit raised `DocumentCreated` there too; a *"Run guard saw ... open"* line means `DocumentOpened`, which this change does not touch |
| **EX15** | **EX6 again** - on 2024, then on 2020: `open-family-for-editing` (EXECUTE, PROVEN) on the M_WSHP family with `saveFolder` a scratch folder; then, Admin on, `create-family-document` (ADMIN, PROVEN) with a new scratch path; then `open-family-for-editing` once more with that family ALREADY open in the Family Editor | `opened true`, `savedTo` the .rfa and the file is there, the family window in front and kept (no `Run guard closed` line for it), no `run_guard`, no `blocked` on the audit line - as its proof answered. `create-family-document`: the .rfa exists, no `run_guard`. Already open: write down what comes back - if `EditFamily` hands back the open document it was open at the start, so its Save As is cancelled and the answer is `run_guard`, which is the guard keeping the modeller's own family from being re-pointed |
| **EX16** | **`REPORT_FAMILY_TABLES_IN_PROJECT` (READ, PROVEN) through the chat** - `revit_read`, `nameContains=M_WSHP` - on 2024, then on 2020. **The negative**: a scratch READ probe that calls `doc.EditFamily` on the same family and `SaveAs` to the scratch folder | The tables summary as the fragment's proof answered, no `run_guard`, no `guardRefusedDocuments` - not the *"started a new document - '(unnamed)'"* x3 of the run above; afterwards `REPORT_OPEN_DOCUMENTS` familyCount 0. **Then once with `exportFolder` a scratch folder**, and write down whether the CSVs arrive or a `Run guard cancelled Export` line comes: the fragment's proof ran with no folder, so whether `ExportSizeTable` raises `FileExporting` has never been seen, and under a read the guard would cancel it - a row of its own if so. **The negative**: `run_guard`, *"Stopped before it happened: a Save As of '<family>.rfa'"*, no file in the folder - a read never writes the project's family out |
| **EX17** | **EX10 again - it must still be refused** - on 2024, then on 2020: `NewFamilyDocument` on the Generic Model template and `SaveAs` to a scratch path. Then once with the same probe calling `doc.EditFamily` on a loaded family first | `run_guard` naming *Family1* and the Admin switch, the Save As cancelled, no file, *"Run guard closed 'Family1' unsaved"*, as on 2026-10-18. The second: refused the same way, and the EditFamily family refused as a new document too - its code names a starter, so neither is taken as EditFamily's, and no "took" line appears in the log |

## Ready to run (2026-12-09)

*Written by session J1, a cloud session with no Revit, from this file's rows and the cards - **nothing here was run**. Scratch copies only, never a live project. Record each result in this file's own row, as the row says; tick nothing here.*

**EX13 to EX17 - the run guard on Revit 2024, then Revit 2020** (issue #898, rows 5b-1091 and 5b-1092).
- **First:** rebuild and deploy the add-in from main for 2024 and 2020, restart Revit. Two scratch projects open, "Heron Guard A" in front and "Heron Guard B" behind, as EX's own set-up says. The probes are scratch fragments made on the PC and **never committed**, as above.
- **Type in the chat, one row at a time:** *"Read docs/needs-checking/group-ex.md and run EX13 on this Revit, scratch models only, using a probe fragment in your scratch folder; show me the reply word for word."* Then EX14, EX15, EX16, EX17.
- **Look at, for each:** the reply's error code (`run_guard`, `changed_other_model`, `fragment_threw`), the audit line's `blocked` count, the add-in log lines the row quotes, and Window > Switch Windows (no family window left behind).
- **Pass/fail:** exactly the row's *Look for* column. EX13's extra on 2020: write down whether Revit commits *Store dependencies* at all. EX14's extra on 2020: which log line came - *"took"* or *"saw ... open"*.

### Ready to run (2026-12-09, J4)

*A second block for the same rows, written in parallel by session J4 (issue-side links point here). Session J1's block above is the other; where they differ, the row itself decides.*

*Written by session J4 for issue [#969](https://github.com/Ajmalpshaik/Heron-AI/issues/969) - a cloud session, no Revit, nothing run, nothing struck.* Taken from the rows above. **Before any row:** *Heron Guard A.rvt*, *Heron Guard B.rvt* (default metric template) and *Heron Guard Probe.rfa* (Metric Generic Model) in one scratch folder; the add-in rebuilt and deployed for the release, Revit restarted. The probes (`guard-probe-save`, `guard-probe-export` and the READ probes) are scratch fragment folders made on the PC under `brain/fragments/` from each row's words, **never committed**, deleted after the row - none exists in the repository. Read every result off the add-in log's `Run guard ...` lines and the audit line (`blocked`, `closed`); the command line prints only the refusal code. No library card is proved here, so no job file.

- **EX2** - Changes ON, Publish OFF: `python mcp/client/heron_bridge_client.py fragment --in "Heron Guard A" guard-probe-save --write --apply`, then the same with `guard-probe-export`. PASS: each `run_guard`, *"Stopped before it happened: a save of 'Heron Guard B'"* / *"an export from 'Heron Guard A'"*; no model line in A; B's file time and the folder unchanged; audit `blocked 1` or more. Negative: the probe with its save line deleted is kept, no `blocked`. Since D-117 `--apply` is refused for a DRAFT probe, so run it with `--write` only and read the rollback, as the 2026-10-18 run did.
- **EX3** - On 2020 and on 2027: EX2's probe once for each of `Save`, `SaveAs` to a new scratch path, `SynchronizeWithCentral` (OWNER: a workshared scratch copy), DWG export, image export, print to a PDF printer. PASS: a table per release of `Run guard cancelled ...` / `could NOT cancel ...`; every `false` reads COULD NOT BE STOPPED; note any act that raised no event.
- **EX4** - Publish ON: `upgrade-family-files` on a folder of two scratch families; then a MODIFY probe that opens *Heron Guard Probe.rfa* and returns without closing it. PASS: upgrade answers as its proof did, no `Run guard closed` for it; probe kept, log `Run guard closed 'Heron Guard Probe' unsaved`, audit `closed 1`, not in Switch Windows, .rfa time unchanged.
- **EX5 and EX14** - A loaded family in A; a READ probe calling `doc.EditFamily` on it, then throwing - on 2024, then 2020. PASS: `fragment_threw` with the probe's message, no `run_guard`; log *"Run guard took a new family document as one EditFamily opened ..."* and *"Run guard closed '<family>.rfa' unsaved"*; no family window; A untouched. Write down whether a `Run guard saw ... open` line came.
- **EX6 and EX15** - On 2024, then 2020: `open-family-for-editing` on the M_WSHP family with `saveFolder` a scratch folder; Admin ON, `create-family-document` with a new scratch path; then `open-family-for-editing` again with the family ALREADY open. PASS: `opened true`, `savedTo` file there, window kept, no `run_guard`, no `blocked`; the new .rfa exists. Already open: write down what comes back (`run_guard` is the guard keeping the modeller's family).
- **EX7** - A MODIFY probe that draws one line then `Thread.Sleep(20000)`, `--write --apply`; during the sleep turn Changes off. PASS: `permission_withdrawn`, *"... the Changes switch was turned off while it ran ..."*, line NOT in the model. Negative: left alone, the line is kept. Again with the Keep or Discard box: turn Changes off while the box is up, press Keep - still `permission_withdrawn`. OWNER: the row says to turn Changes off by editing `heron.config`; since D-166 the switches are held in Revit's memory, and Settings cannot be clicked while Revit runs the job - say how Changes is turned off mid-run before this row is run.
- **EX8** - *Heron Guard B* with one drafting view, A in front: `transfer-views-between-documents` from B into A, `--write --apply`. PASS: the view arrives as its proof says; no `changed_other_model`, no `run_guard`. FAIL: `DocumentChanged` raised for B.
- **EX11** - No chat connected, a large real model's detached copy: time a Copy of a few thousand elements and a Ctrl+S with Heron's add-in loaded, then with it removed from the Addins folder. PASS: times within a second or so; no `Run guard` line in the log.
- **EX12** - Chat: *"show me a picture of view <name> in Heron Guard A"*, then *"show me a picture of these two elements"* (by id). PASS: both pictures, no `run_guard`, no `Run guard cancelled` line; write down any event `ExportImage` raised.
- **EX13** - On 2024, then 2020: the save probe (line in A, `Save()` on open B). PASS: `run_guard` *"Stopped before it happened: a save of 'Heron Guard B ...'"* and *"Revit committed 'Store dependencies' ... - Revit's own step"*; no *"CANNOT UNDO"*; `blocked 1`; B's time unchanged; B's undo list holds *Store dependencies*. Negative: the probe line committed in B's own transaction, then `Save()` on B - `changed_other_model` naming *'zz probe line in B'*, save still stopped.
- **EX16** - On 2024, then 2020: *"report the family tables in this project for M_WSHP"* (`REPORT_FAMILY_TABLES_IN_PROJECT`, `nameContains=M_WSHP`). PASS: the summary as its proof answered, no `run_guard`, no `guardRefusedDocuments`; then `REPORT_OPEN_DOCUMENTS` familyCount 0. Once more with `exportFolder` a scratch folder: write down CSVs or a `Run guard cancelled Export` line. Negative: a READ probe doing `EditFamily` and `SaveAs` - `run_guard` *"Stopped before it happened: a Save As of '<family>.rfa'"*, no file.
- **EX17** - On 2024, then 2020: a probe doing `NewFamilyDocument` on the Generic Model template and `SaveAs` to a scratch path; then the same calling `doc.EditFamily` first. PASS: `run_guard` naming *Family1* and the Admin switch, no file, *"Run guard closed 'Family1' unsaved"*; the second refused the same way, no "took" line.
