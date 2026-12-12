# Needs checking — Group MP

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group MP - Manage > Sheet Issues/Revisions and revision clouds - swap a sheet's last revision, read every cloud, move or delete clouds of one revision on chosen sheets, and check each sheet's revisions: `SET_SHEET_REVISIONS` fixed and widened, `LIST_REVISIONS` widened, `LIST_REVISION_CLOUDS`, `EDIT_REVISION_CLOUDS` (2026-11-07)

**Tracked as GitHub issue [#987](https://github.com/Ajmalpshaik/Heron-AI/issues/987) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Reconciled against main 2026-12-03 (R3, a cloud session, no Revit; nothing was run).** Proofs on main for the cards this group changed (2026-11-07, Test for Issue, Revit 2024): `set-sheet-revisions` v2, `list-revisions` v2, `list-revision-clouds` v1, `edit-revision-clouds` v1 - no version has moved since. MP2 to MP6 were already recorded as held in this file; they are struck. MP0, MP1 and MP7 are still owed.

On 2026-11-07, on `4355-BHVD-3D-60A10-BL007A` in Revit 2020, the owner asked for today's revision (Seq. 21,
07-Nov-2026) to be the last one on four sheets, keeping the Roof Plan sheet on Seq. 20. `SET_SHEET_REVISIONS`
answered that Seq. 20 was off three sheets while revision clouds kept it on two of them
([row 5b-1463](../fragment-issues/section-5b-rows-1451-1475.md)), and no tool could move those clouds, so they
were done by hand. This group is the proof owed for the four cards that cover the job.

**Widened, not made new, and why.** The duplicate check (`heron-duplicate-checker`, 2026-11-07) found no SAME JOB
or OVERLAP pair among the live revision cards. `SET_SHEET_REVISIONS` (was PROVEN) took the fix and an optional
`replaceWith`; left out, it is version 1's job. `LIST_REVISIONS` (was PROVEN) took the sheet-by-sheet check and an
optional `expectedLast`. Comments and Mark on clouds are `WRITE_ELEMENT_PARAMETERS`' (PROVEN, unchanged), and
selecting and zooming to clouds is `SET_SELECTION`'s (PROVEN, unchanged), each handed the clouds
`LIST_REVISION_CLOUDS` found. **Made new**, each with its reason in its card: `LIST_REVISION_CLOUDS` - no card
listed revision clouds or read a cloud's tag; `EDIT_REVISION_CLOUDS` - no card changes an existing cloud's
revision (`MERGE_REVISION` moves every cloud of a revision and deletes it; `WRITE_ELEMENT_PARAMETERS` refuses a
revision reference), and its delete carries a count `confirm`, which `DELETE_ELEMENTS` has not got and could not
take without sending every delete in Heron back to DRAFT.

| What | Where | What it does |
|---|---|---|
| `SET_SHEET_REVISIONS` v2 (MODIFY) | [`brain/fragments/set-sheet-revisions`](../../brain/fragments/set-sheet-revisions/fragment.yaml) | Every sheet judged on what it PRINTS after the write; a sheet a cloud keeps a revision on is `cloudDriven`, with the cloud ids in `cloudsHolding`; never-on sheets are `notOnSheet`. `replaceWith` swaps one revision for another, only where the first was, in one undo entry |
| `LIST_REVISIONS` v2 (READ) | [`brain/fragments/list-revisions`](../../brain/fragments/list-revisions/fragment.yaml) | `sheetTable` - each sheet's revisions in sequence, what each prints, ticked / clouded / both, and its current revision; `lastDiffers` against `expectedLast`; `cloudOnly` |
| `LIST_REVISION_CLOUDS` (READ) | [`brain/fragments/list-revision-clouds`](../../brain/fragments/list-revision-clouds/fragment.yaml) | Every cloud's revision, the view it is drawn in, the sheets it prints on, Comments, Mark and tag - by sheet, view and revision; hands the clouds on |
| `EDIT_REVISION_CLOUDS` (MODIFY) | [`brain/fragments/edit-revision-clouds`](../../brain/fragments/edit-revision-clouds/fragment.yaml) | Moves the handed clouds to another revision, or deletes them with `confirm` = the count; names what each sheet's revision block gained and lost |

**What is done and what is not.** All four compile for all eight releases, 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-11-07, a Linux container). Every Revit member was read off the shipped
reference assemblies with `tools/api-surface --members`. **None has met a Revit model**, and the job file
[`tools/jobs/revision-clouds-test-copy-2026-11-07.yaml`](../../tools/jobs/revision-clouds-test-copy-2026-11-07.yaml)
reads back `4 WOULD RUN` under `--dry-run`. Not read off any assembly: whether Revit lets a cloud of an ISSUED
revision be moved through the API - MP5 shows it.

| # | Run | Look for |
|---|---|---|
| **MP0** | *Open.* Revit 2020 (the owner's release for this job), then once on 2024. A **saved test copy** shaped like `4355-BHVD-3D-60A10-BL007A` - never the job model. Changes on at the ribbon | The title bar names the copy |
| **MP1** | *Arrange, and KEEP it.* As the job file's header says: Seq. A and Seq. B; S1 with Seq. A ticked AND held by one cloud in a plan placed on S1 (with Comments, Mark and a cloud tag); S2 with Seq. A held only by one cloud drawn on the sheet; S3 with Seq. A ticked only; S4 with one Seq. A cloud of its own that must stay; S5 carrying neither | Manage > Sheet Issues/Revisions shows both; each sheet's revision block shows Seq. A |
| ~~**MP2**~~ | *LIST_REVISION_CLOUDS - D-30 pair, NEGATIVE FIRST.* The job file's first job | Negative (S3, Seq. B): nothing listed. Positive (S1, S2, Seq. A): S1's cloud and S2's, each with the view it is drawn in and the sheets it prints on, S1's with Comments, Mark and tag id - **and not S4's**. Then FIND_SHEETS' S1 to S3 handed in with sheets "S2" typed: S2's cloud alone **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** This group's own text: *MP2 and MP3 held at once*; `list-revision-clouds` is PROVEN (2026-11-07, Test for Issue, Revit 2024) and has not moved. |
| ~~**MP3**~~ | *LIST_REVISIONS - D-30 pair.* The job file's second job | Negative (expectedLast Seq. A): only S5 in `lastDiffers` - it has no revision. Positive (Seq. B): S1 to S5 in `lastDiffers`; `sheetTable` S1 "ticked and clouded", S2 and S4 "clouded only", S3 "ticked"; `cloudOnly` names S2 and S4. The 2026-10-17 table rows unchanged **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** *MP2 and MP3 held at once* in this file; `list-revisions` is PROVEN at version 2 (2026-11-07). |
| ~~**MP4**~~ | *SET_SHEET_REVISIONS - D-30 pair, rolled back.* The job file's third job: Seq. A off S1, S2, S3, replaceWith Seq. B | **Row 5b-1463's case.** S3: Seq. A gone, Seq. B on, counted. S1 and S2 in `cloudDriven`, each line in `cloudsHolding` naming the cloud, a finding that Seq. B went on while Seq. A is still printed, **not counted** - `sheetsChanged 1`. Negative (S5): `notOnSheet`, nothing changed. Then once with `replaceWith` left out and attach false on the same three: the same `cloudDriven`, and version 1's answer for S3 **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** Run recorded in this file (row 5b-1463's case held after the fix); `set-sheet-revisions` is PROVEN at version 2 (2026-11-07, Test for Issue, Revit 2024) and has not moved. |
| ~~**MP5**~~ | *EDIT_REVISION_CLOUDS - D-30 pair, rolled back.* The job file's fourth job | Positive: S1 and S2's Seq. A clouds on Seq. B; `sheetEffect` S2 "no longer prints Seq. A"; **S4's Seq. A cloud untouched**. Negative (fromRevision Seq. B): both skipped, nothing changed. Then once with Seq. A **issued**: whatever Revit says, named, and the whole call rolled back **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** Run recorded in this file (the issued case refused both clouds, nothing kept); `edit-revision-clouds` is PROVEN (2026-11-07, Revit 2024) and has not moved. |
| ~~**MP6**~~ | *EDIT_REVISION_CLOUDS delete, rolled back.* action=delete on S2's cloud, first with `confirm=2`, then `confirm=1` | `confirm=2`: nothing deleted, `refused` naming 1. `confirm=1`: the cloud gone, its tag in `alsoDeleted`, `sheetEffect` S2 no longer prints Seq. A **PASSED - matched 2026-12-03 (R3, a cloud session, no Revit) to the result already recorded; nothing was run again.** Run recorded in this file (it found row 5b-1471, fixed); `edit-revision-clouds` is PROVEN (2026-11-07, Revit 2024). |
| **MP7** | *The owner's whole job, in the chat with *Ask to Keep* ON, on the copy.* LIST_REVISIONS expectedLast, SET_SHEET_REVISIONS replaceWith on `lastDiffers`, LIST_REVISION_CLOUDS + EDIT_REVISION_CLOUDS on its `cloudDriven`, LIST_REVISIONS again | Every chosen sheet ends on Seq. B, the sheet kept on Seq. A still does; each change one entry in the undo list. Keep or Discard is the owner's |

**Run on 2026-11-07, every proof rolled back**, on the scrap test copy `Test for Issue` (Revit 2024, session 30316; not the
job model), arranged as MP1 by proven capabilities and four steps by the owner's hand (the ticks on S1 and S3, the two sheet
clouds), and read back with `LIST_REVISIONS` and `LIST_REVISION_CLOUDS` before any proof. MP2 and MP3 held at once. MP4, MP5
and MP6 found [row 5b-1471](../fragment-issues/section-5b-rows-1451-1475.md) - both change tools read the sheet back before
Revit had rebuilt it - and held after the fix. MP5's issued case: Revit refused both clouds, nothing kept. `LIST_REVISIONS`'
signable negative ran in a blank family, as version 1's did. **All four signed by Ajmal PS and PROVEN the same day.** On Revit
2024 only; Revit 2020, the owner's release for this job, is not run (MP0) - a `--release 2020` run, D-131. **MP7 is not run** -
the owner's.

### Ready to run (2026-12-09)

Written in a cloud session with **no Revit - NOT RUN, nothing signed.** All four cards are PROVEN on **Revit 2024** only
(Test for Issue), so this group's runs are on **Revit 2020**: the job file reads `4 ALREADY` as it stands and `4 WOULD
RUN` with `--release 2020` (dry run, 2026-12-09). `try-once` no longer applies to MP7 - it refuses a PROVEN card
(`mcp/client/heron_bridge_client.py`, `cmd_try_once`) - so MP7 goes through the chat. Set `$env:HERON_CLIENT_ID =
"heron-pc"` in PowerShell, in the Heron folder.

- **MP0 - open, then a job (C, then J).** Revit 2020, *Changes* on. A saved test copy made in Revit 2020 (a 2024 file
  will not open in 2020) - never the job model. **Name it `Test for Issue`** and make the blank family
  `mp-negative-blank` (File > New > Family > Metric Generic Model, saved under `%TEMP%\heron-work`): the job file
  pins `list-revisions` to those two titles. Arrange MP1, then
  `python tools/batch-prove.py tools/jobs/revision-clouds-test-copy-2026-11-07.yaml --release 2020 --dry-run`, then
  the same with `--release 2020 --session <2020 pid>` in place of `--dry-run`. **PASS:** `4 PASS`, each reading as
  MP2 to MP5 did on 2024 (S4's cloud never listed or moved; S3 counted, S1 and S2 in `cloudDriven`). Then
  `python brain/heron_validate.py review <card>@2020` for each, and `accept <card> --release 2020` only on your word.
  **FAIL:** any other verdict - read its line before anything else.
- **MP1 - arrange and KEEP (your hands).** On the 2020 copy: two revisions with descriptions *Revision 1* and
  *Revision 2* (Seq. 1 and Seq. 2 - the job file names them so); sheets **S1 to S5**; S1 with Seq. 1 ticked AND one
  Seq. 1 cloud in a plan placed on S1, with Comments, Mark and a cloud tag; S2 with one Seq. 1 cloud drawn on the
  sheet only; S3 with Seq. 1 ticked only; S4 with one Seq. 1 cloud of its own; S5 with neither. Save. **PASS:**
  Sheet Issues/Revisions shows both; S1 to S4's revision blocks show Seq. 1; S5's none.
- **MP7 - your whole job, in a chat (C).** On the 2020 copy, *Ask to Keep* ON, one sentence at a time:
  *"which sheets do not end on Seq. 2"*; *"swap Seq. 1 for Seq. 2 on sheets S1, S2 and S3"*; *"move the Seq. 1
  revision clouds on S1 and S2 to Seq. 2"*; *"which sheets do not end on Seq. 2"* again. Press **Keep** on each
  change. **PASS:** S1, S2 and S3 end on Seq. 2 and no longer print Seq. 1; S4 still ends on Seq. 1 with its cloud
  untouched; each change asked Keep or Discard and is ONE entry in Revit's Undo list; the last answer lists only S4
  and S5. **FAIL:** S4's cloud moved, a sheet among S1 to S3 still printing Seq. 1, or a change that took more than
  one Undo.
