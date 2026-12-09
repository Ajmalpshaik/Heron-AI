# Needs checking — Group KA

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-11-01 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads it, so a row here is seen
> exactly as it was seen there.

## Group KA - the saved export setups and View/Sheet Sets: `LIST_EXPORT_SETUPS`, `MANAGE_EXPORT_SETUPS`, `SET_EXPORT_SETUP_OPTIONS`, `CHECK_SHEET_SETS_BY_PARAMETER`, and `MANAGE_SHEET_SETS` with nothing selected, its copy mode and its by-parameter mode (2026-11-01)

**Tracked as GitHub issue [#987](https://github.com/Ajmalpshaik/Heron-AI/issues/987) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

Asked for by Ajmal PS on 2026-11-01, after Heron could not rename the DWG/DXF export setup *Setup 1* to
*Tags Export* on a job model ([FRAGMENT-ISSUES row 5b-1360](../fragment-issues/section-5b-rows-1351-1375.md)).
The research - which setups the Revit API reaches, on which release, and every option inside each - is
[`docs/work-notes/investigations/2026-11-01-export-setups.md`](../work-notes/investigations/2026-11-01-export-setups.md).

| What | Where | What it does |
|---|---|---|
| `LIST_EXPORT_SETUPS` (READ) | [`brain/fragments/list-export-setups`](../../brain/fragments/list-export-setups/fragment.yaml) | Every DWG/DXF, DGN, PDF (2022 on) export setup and print setting, which is active, and its key options; with one setup named, its layer table |
| `MANAGE_EXPORT_SETUPS` (MODIFY) | [`brain/fragments/manage-export-setups`](../../brain/fragments/manage-export-setups/fragment.yaml) | `mode` create, duplicate, rename or delete a setup by name; print settings duplicate, rename and delete through the print manager, the current one put back |
| `SET_EXPORT_SETUP_OPTIONS` (MODIFY) | [`brain/fragments/set-export-setup-options`](../../brain/fragments/set-export-setup-options/fragment.yaml) | Named options of one setup, all or nothing, read back after: file version, units, coordinates, solids, colours, line scaling, external references, layer standard, hide options, one layer row, and the PDF options |
| `SYNC_SHEET_SETS_BY_PARAMETER` (MODIFY) - **DEPRECATED 2026-11-01, merged into `MANAGE_SHEET_SETS` version 4 as mode `by-parameter`** ([row 5b-1379](../fragment-issues/section-5b-rows-1376-1400.md)); the rest of this row is the record of what it was | [`brain/fragments/sync-sheet-sets-by-parameter`](../../brain/fragments/sync-sheet-sets-by-parameter/fragment.yaml) | One View/Sheet Set per value of a sheet parameter, in one call; existing sets left alone unless `updateExisting`, then made to hold exactly their value's sheets and views; print range, current set and In-Session members put back. Added the same day, [row 5b-1361](../fragment-issues/section-5b-rows-1351-1375.md) |
| `CHECK_SHEET_SETS_BY_PARAMETER` (READ) | [`brain/fragments/check-sheet-sets-by-parameter`](../../brain/fragments/check-sheet-sets-by-parameter/fragment.yaml) | Per value, the set named for it - in step, missing members, extra members - and the values with no set |
| `MANAGE_SHEET_SETS` (PROVEN) - its card only | [`brain/fragments/manage-sheet-sets`](../../brain/fragments/manage-sheet-sets/fragment.yaml) | `elements` marked optional, so rename and delete run with nothing selected. `impl/` untouched; the proof's fingerprint holds - true when written; versions 3 and 4 below changed `impl/` |
| `MANAGE_SHEET_SETS` version 4 (MODIFY, DRAFT) | [`brain/fragments/manage-sheet-sets`](../../brain/fragments/manage-sheet-sets/fragment.yaml) | Mode `by-parameter` with `parameterName`, `setPrefix`, `values`, `updateExisting` - everything `SYNC_SHEET_SETS_BY_PARAMETER` did, its `unchanged` now `setsUnchanged`. And for **every** mode that writes: a new set written through the In-Session set, the current set and the In-Session selection put back with the range; create reads `SaveAs`' answer and refuses a name already in use. `setName` and `newName` optional (`absent: none`). [Row 5b-1379](../fragment-issues/section-5b-rows-1376-1400.md) |

**What is done and what is not.** All three compile for all eight releases, 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-11-01), and every Revit member they call was read off the shipped
assemblies of all eight (`tools/api-surface --members`). **Nothing here has run in Revit.** The five new cards
are DRAFT. Since 2026-11-01 `SYNC_SHEET_SETS_BY_PARAMETER` is DEPRECATED, merged into `MANAGE_SHEET_SETS`
version 4 (DRAFT), which compiles for all eight releases on that version ([row 5b-1379](../fragment-issues/section-5b-rows-1376-1400.md)).

**The models - scratch projects, never a 4355-* job model.** A new project from Revit 2020's default metric
template, saved as `Heron Export Setups KA`, with two DWG/DXF setups made by hand as the job file says; for
KA6 a Revit 2022 or later copy of the same. The job file is
[`tools/jobs/export-setups-scratch-2026-11-01.yaml`](../../tools/jobs/export-setups-scratch-2026-11-01.yaml)
(`--dry-run` reads it back and sends nothing). Proving waits for Ajmal PS's word.

| # | Run | Look for |
|---|---|---|
| **KA1** | *The list.* The job file's `list-export-setups` leg | Positive: HERON KA A reading *AutoCAD 2013 format, units Millimeter, Shared coordinates, views on sheets as external references*, HERON KA B as Revit made it, `setupCount` the DWG/DXF setups the dialog lists. **Negative:** `setupName` *ZZZ NO SUCH SETUP* refused, **naming it** and the setups that are there; `setups` empty **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** `list-export-setups` v1 is PROVEN (2026-11-02, Ajmal PS, Snowdon Towers Sample Architectural, Revit 2024, rolled back): after a setup *HERON P1102 DWG* was made, `counts 1 DWG/DXF` with its 80 layer rows listed; negative *ZZZ NO SUCH SETUP*, refused, *No DWG export setup called ...*, `counts 0 DWG/DXF`. The negative has this item's shape. Not run: Revit 2020, HERON KA A and B, their options read back. |
| **KA2** | *The rename Ajmal PS asked for, on a scratch project.* The job file's `manage-export-setups` leg | Positive: `done` true, `kindUsed` *DWG/DXF* found with the kind left out, the dialog listing *HERON KA Tags Export* and not *HERON KA A*, and LIST_EXPORT_SETUPS reading the same options before and after. **Negative:** *ZZZ NO SUCH SETUP* refused, naming it; no *HERON KA X* in the dialog afterwards. **Whether Revit takes `Element.Name` on an export setup is the question this row settles** **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** `manage-export-setups` v1 is PROVEN (2026-11-02, Ajmal PS, P1102 MEP, Revit 2020, rolled back): `mode=create` made *HERON P1102 DWG*; negative `mode=delete` of *ZZZ NO SUCH SETUP*, refused naming it, nothing changed. Rename - the question this row settles - never ran, nor the dialog. |
| **KA3** | *Four options at once.* The job file's `set-export-setup-options` leg | Positive: `changed` naming units, fileVersion, coordinates and externalReferences each *before -> after*, `notKept` empty, and the dialog's General tab showing them. **Negative:** *ZZZ NO SUCH SETUP* refused, naming it; HERON KA B not in millimetres afterwards. Then by hand: `options` *units=mm; colour=purple* - refused naming colour's bad value, and HERON KA B **not** in millimetres (all or nothing) **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** `set-export-setup-options` v1 is PROVEN (2026-11-02, Ajmal PS, P1102 MEP, Revit 2020, rolled back): one option changed, `fileVersion 2018 -> 2013`; negative `units=parsecs` refused. This item changes four at once and its negatives are an unknown setup name and `colour=purple`; neither ran, and the dialog was not looked at. |
| **KA4** | *Duplicate keeps the layers.* `mode=duplicate`, `setupName=HERON KA A`, `newName=HERON KA Copy`, kept | The copy listed; LIST_EXPORT_SETUPS with each setup's name giving the same `layerTable`; `note` empty. **A `note` naming different layer rows means `Create(doc, name, options)` does not carry the table** - record it and correct the card **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** No recorded run of `mode=duplicate`; the proof ran create. |
| **KA5** | *Delete, and the active setup.* Make HERON KA Copy the active setup in the DWG dialog, then `mode=delete` on it, after a yes | Record what Revit does: refused, or deleted with `note` saying it was active - and which setup the DWG dialog opens on afterwards **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** No recorded run deleted an existing setup, or made one active; the proof's delete named a setup that does not exist. |
| **KA6** | *PDF, Revit 2022 or later.* `MANAGE_EXPORT_SETUPS` `mode=create`, `kind=pdf`, `setupName=HERON KA PDF`; then `SET_EXPORT_SETUP_OPTIONS` *combine=yes; colors=grayscale; zoom=fit* | Created with Revit's default naming rule, or refused with Revit's reason - record which; then File - Export - PDF showing it combined, grey scale, fit to page. On 2020: both refused as needing Revit 2022 **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** Revit 2022 or later. No recorded run of `kind=pdf` on any card. |
| **KA7** | *The layer standard.* `SET_EXPORT_SETUP_OPTIONS` `layerStandard=` each standard the DWG dialog offers, one at a time, rolled back | What text Revit keeps for each, and whether the layer table changes with it (LIST_EXPORT_SETUPS `layerTable` before and after). The card claims neither **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** `layerStandard` never ran; the proof changed `fileVersion` only. |
| **KA8** | *One layer row.* `layer:Ducts=M-HVAC-DUCT` on HERON KA B | The Layers tab showing M-HVAC-DUCT against Ducts. Negative: `layer:No Such Category=X` refused naming the row, nothing changed **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** No `layer:` row in any recorded run. |
| **KA9** | *Print settings.* Two print settings saved by hand, the Print dialog on the first; `MANAGE_EXPORT_SETUPS` `kind=print`, `mode=duplicate` the second as *HERON KA Print Copy* | The copy listed in File - Print - Setup, and `note` saying the current setting is the first, as before - and the dialog opening on it. Then `mode=delete` on the copy **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** No print setting copied or deleted in a recorded run. |
| **KA10** | *The second route.* File - Export - CAD Formats - DWG and its Modify DWG/DXF Export Setups dialog, read by a person after KA2, KA3 and KA8 | Every name and option the cards reported, the same in the dialog. **A disagreement is a FRAGMENT-ISSUES row** **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** The signed proofs of `list-export-setups`, `manage-export-setups` and `set-export-setup-options` each read `second_route` NOT ESTABLISHED: no person has read the DWG dialog against them. |
| **KA11** | *Rename and delete with nothing selected.* `Heron Sheet Sets KA` after KA12 kept, the selection empty: `MANAGE_SHEET_SETS` `mode=rename`, `setName=01_IAB-ISSUED AS-BUILT`, `newName=HERON KA Renamed` - then `mode=delete` on it, after a yes | Both run with no selection and no refusal about `elements`, the set renamed then gone in File - Print - Settings. Then `mode=create` with nothing selected: refused *No views or sheets to put in the set.* - the proven negative, unchanged **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** Only the last leg has a recorded run. `manage-sheet-sets` proofs (version 4: 2026-11-02, P1102 MEP, Revit 2020; version 5: 2026-11-26, Night Rig 1126, Revit 2020) each ran `create` with nothing found: refused, *No views or sheets to put in the set.* Rename and delete with nothing selected never ran. |
| **KA12** | *One set per value.* The job file [`sheet-sets-by-parameter-scratch-2026-11-01.yaml`](../../tools/jobs/sheet-sets-by-parameter-scratch-2026-11-01.yaml), its `manage-sheet-sets` leg, mode `by-parameter` (the `sync-sheet-sets-by-parameter` leg until the merge of 2026-11-01) | Positive: `created` *'01_IAB-ISSUED AS-BUILT' (3); '02_IFI-ISSUED FOR INFORMATION' (2)*, A106 in neither, `printRange` put back to Current window. **Negative:** *ZZZ NO SUCH PARAMETER* refused, naming it; no set made. After the rollback File - Print lists no set and shows Current window **Proof read 2026-12-03 (D4, a cloud session, no Revit) - RE-RUN ON VERSION 5.** By-parameter changed at version 5 (2026-11-20, row 5b-1534: a set nobody asked to change is left alone). The version 5 proof ran mode create only: 7 sheets into *N1126 SET*, and nothing found refused. `check-sheet-sets-by-parameter`'s proof (2026-11-13) used by-parameter on Snowdon, Revit 2024, as its setup and records only the check's own answer. No recorded run of by-parameter itself. Run on version 5. |
| **KA13** | *The check.* The same job file's `check-sheet-sets-by-parameter` leg, then by hand after KA12 kept and A103 changed to 02_IFI | Job: both values in `missingSets`. By hand: `outOfStep` 2 - 01_IAB *extra A103*, 02_IFI *missing A103*. **Negative:** *ZZZ NO SUCH PARAMETER* refused, naming it **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** The negative has a recorded run: `check-sheet-sets-by-parameter` v2 is PROVEN (2026-11-13, Ajmal PS, Snowdon Towers Sample Architectural, Revit 2024, rolled back) - *ZZZ NO SUCH PARAMETER* refused, *No sheet or view ... has a parameter called ...*. Its positive was `inStep 2` (Drawn By: sets *APF* 48 and *Author* 7), not this item's `missingSets` with no sets, nor `outOfStep 2` after A103 changed, and it was Revit 2024. |
| **KA14** | *Bring existing sets back in step.* After KA13's change: `MANAGE_SHEET_SETS` mode `by-parameter` (SYNC until 2026-11-01) with `updateExisting` left out, then `true` | Left out: `refused` saying every set already exists, `setsUnchanged` (the retired card's `unchanged`) naming both out of step and left alone. True: `updated` 01_IAB *(0 in, 1 out)*, 02_IFI *(1 in, 0 out)*; KA13's check then `inStep` 2. And whether the Print dialog's In-Session selection is as it was before - the card puts it back **Proof read 2026-12-03 (D4, a cloud session, no Revit) - RE-RUN ON VERSION 5.** The group names the by-parameter mode of version 4 (and the retired SYNC card before it); the card is version 5. No recorded run of `updateExisting`. Run on version 5. |
| **KA15** | *Copy a set (`MANAGE_SHEET_SETS` version 3).* The job file [`manage-sheet-sets-v3-duplicate-scratch-2026-11-01.yaml`](../../tools/jobs/manage-sheet-sets-v3-duplicate-scratch-2026-11-01.yaml), on `Heron Sheet Sets KA` with the set *HERON KA DUP* (A101, A102) made by hand, nothing selected | Positive: `done` true, `memberCount` 2, *HERON KA DUP* and *HERON KA DUP COPY* both in File - Print - Settings with A101 and A102 ticked, `printRange` put back to Current window. **Negative:** *ZZZ NO SUCH SET* refused, naming it; no *HERON KA ZZZ COPY* afterwards. Whether `SaveAs` on a saved set that was made current leaves the original unchanged is the question this row answers **Proof read 2026-12-03 (R2, a cloud session, no Revit) - RE-RUN ON VERSION 5. This item names manage-sheet-sets version 3; the card has moved on to version 5 (PROVEN 2026-11-26). The proof read for version 5 was not matched to this item's own case, so it is not struck - run it on version 5.** |
| **KA16** | *Version 2's modes, again, on version 3's code.* Group FA's job files ([`manage-sheet-sets-v2-remove-revit2020-2026-10-17.yaml`](../../tools/jobs/manage-sheet-sets-v2-remove-revit2020-2026-10-17.yaml) then [`manage-sheet-sets-v2-revit2020-2026-10-17.yaml`](../../tools/jobs/manage-sheet-sets-v2-revit2020-2026-10-17.yaml)), and by hand `mode=duplicate` with `newName` an existing set's name | FA's verdicts as before - the duplicate branch sits beside them and changes no other mode. By hand: refused *A sheet set called '...' already exists - nothing was copied.*, both sets unchanged. The card's signed proof is the run that ends LAST - make it KA15's **Proof read 2026-12-03 (D4, a cloud session, no Revit) - RE-RUN ON VERSION 5.** The group names version 3's code; the card is version 5. Group FA's verdicts and the duplicate-to-an-existing-name refusal have no run in the version 4 or version 5 proofs, which ran `create` only. Run on version 5. |
| **KA17** | *The In-Session rule, every mode (`MANAGE_SHEET_SETS` version 4).* `Heron Sheet Sets KA` with a saved set *HERON KA KEEP* (A101); File - Print - Settings left on *HERON KA KEEP*, then reopened on the *In-Session* set with A104 alone ticked and closed. `mode=create`, `setName=HERON KA NEW`, A102 and A103 selected; then `mode=duplicate` of *HERON KA KEEP* as *HERON KA KEEP 2*; then `mode=create` with `setName=HERON KA KEEP` | Create: `done` true, *HERON KA NEW* holding A102 and A103, *HERON KA KEEP* still A101 alone, and the dialog opening as before with the In-Session selection still A104 alone - **version 3 wrote onto the current set and left the dialog on the new one**. Duplicate: the dialog back on the set it was on. The last: refused *A sheet set called 'HERON KA KEEP' already exists*. Whether Revit's `SaveAs` leaves the new set current, and whether the dialog reads the current set back, is what this row settles. **Also, from the review of version 4:** repeat `create` with the dialog closed on *HERON KA KEEP* itself (not In-Session) - *HERON KA KEEP* must still hold A101 alone; `add` then `remove` of A105 on another set with *HERON KA KEEP* current - the dialog back on *HERON KA KEEP* each time; `delete` of the current set - the dialog on In-Session and no *could NOT be put back* note; `rename` with no `newName` - refused before the current set changes. The In-Session selection must be untouched in every mode but create and by-parameter. **Version 4's signed proof is the run that ends LAST of KA12, KA14 and KA17** **Proof read 2026-12-03 (R2, a cloud session, no Revit) - RE-RUN ON VERSION 5. This item names manage-sheet-sets version 4; the card has moved on to version 5 (PROVEN 2026-11-26). The proof read for version 5 was not matched to this item's own case, so it is not struck - run it on version 5.** |

**Deep reconciliation 2026-12-03 (D4, a cloud session, no Revit; issue #987; nothing was run and nothing signed).** Each owed item was read against the card's current version and the proof block on it as `main` holds it (model, release, positive and negative), and against DEPRECATED merges. An item is struck only where a recorded run on a named model covers its own case, negative included. Struck: none. Re-run on version 5: KA12, KA14, KA15, KA16, KA17 (KA15 and KA17 were marked earlier, R2). Still owed: KA1 to KA11 and KA13. The cards' signed proofs ran one positive and one negative each - `create`, `delete` of a name that does not exist, one option, one check - so most items' own cases never ran. KA13's negative and KA11's last leg have a recorded run; the rest of each item has not.

**Written back 2026-11-12, read in a cloud container (no Revit) - nothing was run here.** Since this group was
written: `LIST_EXPORT_SETUPS` reads PROVEN on its card, at version 1 - its `proof` block is signed by Ajmal PS,
2026-11-02, on Snowdon Towers Sample Architectural (34,509 elements), Revit 2024, session 57392.
`MANAGE_EXPORT_SETUPS` reads PROVEN on its card, at version 1 - its `proof` block is signed by Ajmal PS, 2026-11-02,
on P1102 MEP, Revit 2020, session 59096. `SET_EXPORT_SETUP_OPTIONS` reads PROVEN on its card, at version 1 - its
`proof` block is signed by Ajmal PS, 2026-11-02, on P1102 MEP, Revit 2020, session 59096. `MANAGE_SHEET_SETS` reads
PROVEN on its card, at version 4 - its `proof` block is signed by Ajmal PS, 2026-11-02, on P1102 MEP (21,446
elements), Revit 2020, session 59096. Of the other cards this group names: `SYNC_SHEET_SETS_BY_PARAMETER` is
DEPRECATED, superseded by `MANAGE_SHEET_SETS`; `CHECK_SHEET_SETS_BY_PARAMETER` reads DRAFT at version 2. So where this
page calls a card named here DRAFT, or says nothing has run in Revit, that was true when it was written and is out of
date as a statement about the card. Whether KA1 to KA17 were what that proof ran is NOT sorted here: for the owner.

### Ready to run (2026-12-09)

Written in a cloud session with **no Revit - NOT RUN, nothing signed.** Every card here is PROVEN: `list-export-setups`
v1 and `check-sheet-sets-by-parameter` v2 on **Revit 2024**; `manage-export-setups` v1, `set-export-setup-options` v1
and `manage-sheet-sets` v5 on **Revit 2020**. A batch runs a card only on a release its proof does not record
(D-131), so the two old job files are reused with `--release` (dry runs, 2026-12-09):
[`export-setups-scratch-2026-11-01.yaml`](../../tools/jobs/export-setups-scratch-2026-11-01.yaml) `1 WOULD RUN, 2
ALREADY` with `--release 2020` and `2 WOULD RUN, 1 ALREADY` with `--release 2024`;
[`sheet-sets-by-parameter-scratch-2026-11-01.yaml`](../../tools/jobs/sheet-sets-by-parameter-scratch-2026-11-01.yaml)
`1 WOULD RUN, 1 ALREADY` with `--release 2020`. `manage-sheet-sets` on 2024 is left to Group FA's 2026-12-09 files (one
run record per card and release), so its rows here are chat checks. The models are the two scratch projects named
above, made by hand as each job file's header says, plus a Revit 2024 copy of *Heron Export Setups KA*: open the 2020
file in Revit 2024 and Save As under the same title in `%TEMP%\heron-work\group-ka\2024`. For the chat, *Ask to Keep*
ON; where a row keeps a change, **Keep**, look, then Undo unless a later row needs it. **Order:** KA1, KA13's job, KA2
and KA3, then the chat rows.

- **KA1 - the list (J, 2020).** *Heron Export Setups KA* in front: `python tools/batch-prove.py
  tools/jobs/export-setups-scratch-2026-11-01.yaml --release 2020 --session <2020 pid>`. **PASS:** `list-export-setups`
  `PASS`; HERON KA A *AutoCAD 2013, Millimeter, Shared, external references*; negative refused naming *ZZZ NO SUCH
  SETUP* and the setups there. **FAIL:** any other verdict, or options not as the dialog shows them.
- **KA2 and KA3 - rename, four options (J, 2024).** The 2024 copy in front: the same file with `--release 2024
  --session <2024 pid>`. **PASS:** `manage-export-setups` `PASS` - `done` true, `kindUsed` DWG/DXF, `nowCalled`
  *HERON KA Tags Export*; `set-export-setup-options` `PASS` - `changed` names units, fileVersion, coordinates and
  externalReferences *before -> after*, `notKept` empty; both negatives refused naming *ZZZ NO SUCH SETUP*. Then File -
  Export - Options - DWG/DXF: HERON KA A and B exactly as made (rolled back). On 2020, in the chat: *"rename the DWG
  export setup HERON KA A to HERON KA Tags Export"* - Keep, look in the dialog, Undo. **FAIL:** a refusal saying Revit
  will not rename a setup - record it; that is the question KA2 settles.
- **KA4 - duplicate keeps the layers (C).** *"copy the DWG export setup HERON KA A as HERON KA Copy"* - Keep. Then
  *"list the DWG export setup HERON KA A with its layers"* and the same for HERON KA Copy. **PASS:** the same
  `layerTable` both times, `note` empty. **FAIL:** a `note` naming different layer rows - record it.
- **KA5 - delete the active setup (C).** In the DWG dialog make HERON KA Copy the selected setup and close with OK.
  *"delete the DWG export setup HERON KA Copy"*, say yes, Keep. Open the DWG dialog. **PASS (record which):** refused,
  or deleted with `note` saying it was the active one - and which setup the dialog now opens on. **FAIL:** deleted with
  no word, or the dialog errors.
- **KA6 - PDF (C, 2024 copy).** *"create a PDF export setup called HERON KA PDF"* - Keep; *"set HERON KA PDF to
  combine into one file, grey scale, fit to page"* - Keep. File - Export - PDF. **PASS (record which):** created by
  Revit's default naming rule or refused with Revit's reason; then the dialog combined, grayscale, fit to page. On
  the 2020 file the first sentence must be **refused as needing Revit 2022**. **FAIL:** the answer says done and the
  dialog disagrees. Undo both.
- **KA7 - layer standard (C).** For each standard the DWG dialog's Layers tab offers: *"list the DWG export setup
  HERON KA B with its layers"*, *"set the layer standard of HERON KA B to <that standard>"* - Keep - list again, Undo.
  **PASS:** write down the text Revit keeps and whether the layer table changed; the card's read-back equals the
  dialog. **FAIL:** read-back and dialog disagree.
- **KA8 - one layer row (C).** *"in DWG export setup HERON KA B put Ducts on layer M-HVAC-DUCT"* - Keep; the Layers
  tab shows M-HVAC-DUCT against Ducts. Then *"in HERON KA B put No Such Category on layer X"*. **PASS:** the second
  refused naming the row, nothing changed. **FAIL:** the first not in the dialog, or the second changes anything.
- **KA9 - print settings (C).** By hand: File - Print - Setup, save two settings *HERON KA Print 1* and *HERON KA
  Print 2*, leave it on the first. *"copy the print setting HERON KA Print 2 as HERON KA Print Copy"* - Keep. **PASS:**
  the copy listed in Print Setup, `note` saying the current setting is HERON KA Print 1, the dialog opening on it.
  Then *"delete the print setting HERON KA Print Copy"*, yes. Undo does NOT take print settings back - the card puts
  the current one back itself. **FAIL:** the dialog opens on another setting.
- **KA10 - the second route (C, your eyes).** After KA2 (2020 chat), KA3 and KA8 are kept, open File - Export - CAD
  Formats - DWG - Modify DWG/DXF Export Setups and read every name and option the answers gave. **PASS:** all the
  same. **FAIL:** any difference - a FRAGMENT-ISSUES row.
- **KA11 - rename and delete with nothing selected (C).** On *Heron Sheet Sets KA* after KA12 is kept, press Esc
  twice: *"rename the sheet set 01_IAB-ISSUED AS-BUILT to HERON KA Renamed"* - Keep; *"delete the sheet set HERON KA
  Renamed"*, yes, Keep; *"make a sheet set called HERON KA EMPTY"*. **PASS:** the first two run with no refusal about
  a selection (File - Print - Select shows each); the last refused *No views or sheets to put in the set.* **FAIL:** a
  refusal asking for elements.
- **KA12 - one set per value (C).** *"make one sheet set per value of HERON Browser 1"* - Keep (KA11, KA13 and KA14
  need it). **PASS:** `created` *'01_IAB-ISSUED AS-BUILT' (3); '02_IFI-ISSUED FOR INFORMATION' (2)*, A106 in neither,
  `printRange` back on Current window. Then *"make one sheet set per value of ZZZ NO SUCH PARAMETER"* - **PASS:**
  refused naming it, no set made. **FAIL:** a set holding A106, or the print range left changed.
- **KA13 - the check (J before KA12 is kept; then C).** `python tools/batch-prove.py
  tools/jobs/sheet-sets-by-parameter-scratch-2026-11-01.yaml --release 2020 --session <2020 pid>` on the project as
  saved, no set. **PASS:** `check-sheet-sets-by-parameter` `PASS`, both values in `missingSets`; negative refused
  naming *ZZZ NO SUCH PARAMETER*. Then, KA12 kept, set A103's HERON Browser 1 to *02_IFI-ISSUED FOR INFORMATION* by
  hand and ask *"check the sheet sets against HERON Browser 1"*. **PASS:** `outOfStep` 2 - 01_IAB *extra A103*, 02_IFI
  *missing A103*. **FAIL:** either value read in step.
- **KA14 - bring them back in step (C).** After KA13: *"make one sheet set per value of HERON Browser 1"* - **PASS:**
  refused, every set already there, `setsUnchanged` naming both. Then *"... and update the sets that exist"* - Keep.
  **PASS:** `updated` 01_IAB *(0 in, 1 out)*, 02_IFI *(1 in, 0 out)*; KA13's check then `inStep` 2; the Print
  dialog's In-Session selection as it was. **FAIL:** a set changed on the first call.
- **KA15 - copy a set (C).** By hand: set *HERON KA DUP* holding A101 and A102. Nothing selected: *"copy the sheet set
  HERON KA DUP as HERON KA DUP COPY"* - Keep. **PASS:** `done` true, `memberCount` 2, both sets in File - Print -
  Select with A101 and A102 ticked, HERON KA DUP unchanged, print range Current window. Then *"copy the sheet set ZZZ
  NO SUCH SET as HERON KA ZZZ COPY"* - **PASS:** refused naming it. **FAIL:** the original set changed.
- **KA16 - the other modes on version 5 (C).** *"copy the sheet set HERON KA DUP as HERON KA DUP COPY"* again.
  **PASS:** refused *A sheet set called 'HERON KA DUP COPY' already exists - nothing was copied.*, both sets unchanged.
  FA's add and remove verdicts: Group FA's own 2026-12-09 block ([group-fa.md](group-fa.md)) - its 2026-10-17 files
  are refused now (`list-sheets` is retired).
- **KA17 - the In-Session rule (C).** As the row says: set *HERON KA KEEP* (A101) saved; Print - Select left on it,
  then reopened on In-Session with A104 alone ticked, closed. A102 and A103 selected: *"make a sheet set called HERON KA
  NEW from these"* - Keep; *"copy the sheet set HERON KA KEEP as HERON KA KEEP 2"* - Keep; *"make a sheet set called
  HERON KA KEEP from these"*. **PASS:** HERON KA NEW holds A102 and A103; HERON KA KEEP still A101 alone; the dialog
  opens as before with In-Session still A104 alone; the last refused *already exists*. Then the review's extra legs
  in the row (create with the dialog on HERON KA KEEP, add then remove A105, delete the current set, rename with no
  new name). **FAIL:** HERON KA KEEP written to, or the dialog left on the new set (version 3's fault).
