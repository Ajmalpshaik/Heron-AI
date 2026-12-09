# Needs checking — Group QO

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group QO - seven reading tools count what they pass over, WN-7 batch 2 (D-64) - DRAFT until proved (2026-11-24)

**Tracked as GitHub issue [#1346](https://github.com/Ajmalpshaik/Heron-AI/issues/1346) since 2026-11-24** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**LOCAL work - it needs Revit on the owner's PC.** A cloud session cannot run any of it.

**Why:** [D-64](../decisions/D-64.md) - a reading tool that goes looking and can drop a candidate declares how many it
dropped. Its worklist is [row 5b-1909](../fragment-issues/row-5b-1909.md), work-note item WN-7 of issue
[#1005](https://github.com/Ajmalpshaik/Heron-AI/issues/1005); batch 1 is [Group QH](group-qh.md). This is batch 2: each
card below passed over a candidate whose read Revit refused without a word. In some cards that made a failed read
look like a "no" - *"an orphan tag pointing at nothing"*, *"every view and sheet shows"*, *"unconstrained"*. Each card
now counts it as an accounting output. Where the card has a `findings` list, it says the count in one sentence
**only when the count is above 0**. Each card's C# changed, so each is **DRAFT** with its version raised until its check
below runs and Ajmal PS signs (D-30). Each card keeps its version 1 proof as the record. All seven were PROVEN:

- [`REPORT_CONSTRAINTS`](../../brain/fragments/report-constraints/fragment.yaml) **version 2** - `unresolvedConstraints`:
  constraints whose references would not read, so an element they hold could be listed unconstrained.
- [`FIND_DEGENERATE_LINES`](../../brain/fragments/find-degenerate-lines/fragment.yaml) **version 2** - `skippedCurves`:
  elements whose curve or length would not read, never measured.
- [`CHECK_STRUCTURAL_SUPPORTS`](../../brain/fragments/check-structural-supports/fragment.yaml) **version 2** -
  `skippedMembers`: beams with no location line and columns with no base point, never checked.
- [`SELECT_BY_HOST`](../../brain/fragments/select-by-host/fragment.yaml) **version 2** - `unresolvedElements`: elements
  whose host would not read, which version 1 read as not hosted.
- [`SELECT_BY_PIN_STATE`](../../brain/fragments/select-by-pin-state/fragment.yaml) **version 2** - `unresolvedElements`:
  elements whose pinned state would not read.
- [`REPORT_TAGS_AND_TARGETS`](../../brain/fragments/report-tags-and-targets/fragment.yaml) **version 2** -
  `unresolvedTags`: tags whose targets would not read, which version 1 listed as orphans.
- [`REPORT_BROWSER_ORGANIZATION`](../../brain/fragments/report-browser-organization/fragment.yaml) **version 2** -
  `unresolvedItems`: views and sheets whose filter test or folders would not read, which version 1 counted as shown;
  *"Every view and sheet shows"* is said only when every one was read.

Not in this group, nothing to run: `ORDER_ELEMENTS_BY_POSITION` and `LIST_SHEET_SETS` only declare the `noPlace` and
`unread` their C# already counted and named. No line of their C# changed, so they stay PROVEN.

**What every check here looks for, the same rule each time:**
- The new count is always in the answer.
- Its sentence is there **only** when the count is above 0.
- An answer with nothing passed over reads exactly as version 1.

**Write each count down even when it is 0.** Nobody knows yet how often Revit refuses these reads on an ordinary
model, and that number is what this group is for. Arranging a model where Revit refuses a read is not asked, because
no one knows how to make it do so.

Written in a cloud container with no Revit. Every fragment compiles on 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-11-24). No routing words changed. **Nothing here has run in Revit.**

**The models are scratch copies, never a working model.** Each is the one the card's last proof or arrangement used,
named in the job files. Two job files, because the cards were last run on two releases:

```text
python tools/batch-prove.py tools/jobs/qo-wn7-batch2-revit2024-2026-11-24.yaml --dry-run
python tools/batch-prove.py tools/jobs/qo-wn7-batch2-revit2024-2026-11-24.yaml --session <process id>
python tools/batch-prove.py tools/jobs/qo-wn7-batch2-revit2020-2026-11-24.yaml --session <process id>
```

Dry runs on 2026-11-24: 6 WOULD RUN (2024) and 1 WOULD RUN (2020). `REPORT_CONSTRAINTS` and
`REPORT_BROWSER_ORGANIZATION` cannot come back empty, and their version 1 proofs were by D-53 tracking. So a batch
reads their negative as NEG NOT EMPTY - that is how the card works, not a failure.

**Matched to the recorded proofs, 2026-12-03 (session R8, a cloud session with no Revit; issue #1346).** Each item was read against the proof block on its card as `main` (`e6d56b1`) holds it. Struck, three: **QO2**, **QO4** and **QO7** - their cards are PROVEN at version 2, signed by Ajmal PS on the nights of 2026-11-24 and 2026-11-26, with a positive and a negative that carry the new count (0) and show the new sentence absent, on the release each item asks. They ran on Night Rig scratch copies and on walls and fittings rather than the models and ducts the items name; the items' pass lines do not depend on either. **QO1** moved to version 3 and is re-run there. **QO3** (the card's proof is Revit 2020, the item asks 2024), **QO5** (DRAFT, no version 2 proof) and **QO6** (the columns half never ran) stay owed.

| ID | Do this | Pass looks like |
|---|---|---|
| **QO1** | *`REPORT_CONSTRAINTS` version 2 - Revit 2024, Snowdon-scratch_ajmal.al.* The walls of one plan, then its ducts | Both: `constrainedBy`, `lockedTo` and `unconstrained` as version 1 gives them on the same elements; `unresolvedConstraints` written down (0 expected) **Proof read 2026-12-03 (R8, a cloud session, no Revit) - RE-RUN ON VERSION 3.** The card moved on to version 3 (2026-11-26, row 5b-2071: a free element leaves nothing to count) and is still DRAFT. Its only proof block is version 1's (2026-09-09, Snowdon-scratch_ajmal.al, Revit 2024, negative by tracking). Nothing answers `unresolvedConstraints` on version 2 or 3. Run this item on version 3. |
| ~~**QO2**~~ | *`SELECT_BY_PIN_STATE` version 2 - Revit 2024, Snowdon-scratch_ajmal.al. THE NEGATIVE FIRST.* Ducts pinned, then not pinned | Version 1's *"0 of N scanned element(s) are pinned"* and *"N of N ... NOT pinned"*; `unresolvedElements` written down (0 expected) and **no** *"would not say whether they are pinned"* sentence while it is 0 **PASSED - matched 2026-12-03 (R8, a cloud session, no Revit) to the version 2 proof; nothing was run again.** `select-by-pin-state` is PROVEN at version 2 (signed 2026-11-24, commit 02d6ab27): Revit 2024, Night Rig 1124, 6 elements scanned. Positive (`wantPinned` false): *"6 of 6 scanned element(s) are NOT pinned"*, `unresolvedElements 0`, one finding only - no *"would not say whether they are pinned"* sentence. Negative (Walls, `wantPinned=True`): *"0 of 6 scanned element(s) are pinned"*, `unresolvedElements 0`. The item's release and pass lines are met; the model (Night Rig 1124, not Snowdon) and the elements (not ducts) differ, and the count was 0, which is what the item expects. |
| **QO3** | *`REPORT_TAGS_AND_TARGETS` version 2 - Revit 2024, Snowdon-scratch_ajmal.al.* The Parking plan, then a plan with tags | Parking: `tagCount` 0, `unresolvedTags` empty. The plan with tags: `tagTargets`, `orphanTags` and `multiTags` as version 1 reads them; `unresolvedTags` written down (empty expected) - a tag in it is in neither `orphanTags` nor `tagTargets` **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** `report-tags-and-targets` is PROVEN at version 2 (signed 2026-11-26, commit fcc95933), but on Revit **2020**, Night Rig 1126: 12 tags, `tagTargets 12`, `orphanTags 0`, `unresolvedTags 0`; negative *FloorPlan: Level 1 Lighting Plan*, `tagCount 0`, `unresolvedTags 0`. The item asks Revit 2024 on Snowdon and its Parking plan, so it is not struck: the card's C# is the same on every release, but the release asked has not run. |
| ~~**QO4**~~ | *`FIND_DEGENERATE_LINES` version 2 - Revit 2024, Project1 work_ajmal.al, version 1's own job.* Ducts at 100000 mm, then 0.001 mm | Both as version 1's; `skippedCurves` written down (0 expected) and **no** *"would not give their curve or its length"* sentence while it is 0 **PASSED - matched 2026-12-03 (R8, a cloud session, no Revit) to the version 2 proof; nothing was run again.** `find-degenerate-lines` is PROVEN at version 2 (signed 2026-11-24, commit 02d6ab27): Revit 2024, Night Rig 1124. Positive `shorterThanMm=100000`: *"6 of 6 curve-driven element(s) are shorter than 100000.0 mm"*, `skippedCurves 0`, no *"would not give their curve or its length"* sentence. Negative `shorterThanMm=0.001` (Walls): *"0 of 6 ... shorter than 0.0 mm"*, `skippedCurves 0`. Both values of the item ran; the model is Night Rig 1124, not Project1 work_ajmal.al, and the elements are walls, not ducts. |
| **QO5** | *`REPORT_BROWSER_ORGANIZATION` version 2 - Revit 2024, Snowdon-scratch_ajmal.al and a new Project1.* | Both: the organisation lines and first finding as version 1 reads them; `unresolvedItems` written down (0 expected) and no *"would not say whether the organisation's filter hides them"* sentence while it is 0 **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** `report-browser-organization` is DRAFT at version 2; its proof block (2026-11-16, night-scratch, Revit 2024) is version 1's, proved by tracking, and records no `unresolvedItems`. The Revit 2024 run of version 2 has not been done. |
| **QO6** | *`CHECK_STRUCTURAL_SUPPORTS` version 2 - Revit 2024, Heron Gap Fill Batch 7 Test, its gap-fill arrangement.* Level 2 framing, then the Level 1 columns with a floor under them | Both as version 1's; `skippedMembers` written down (0 expected) and no *"had no location line or base point"* sentence while it is 0 **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** `check-structural-supports` is PROVEN at version 2 (signed 2026-11-24, commit 02d6ab27), Revit 2024, Night Rig 1124: the framing half ran - 2 beams checked, 4 ends with nothing within 50 mm, `skippedMembers 0`, no *"had no location line or base point"* sentence; negative Walls, `checkedCount 0`, `skippedMembers 0`. The item also asks the Level 1 columns with a floor under them: the proof's `columns` is only the category id, and no column was checked. Not struck for that half. |
| ~~**QO7**~~ | *`SELECT_BY_HOST` version 2 - Revit 2020, Project2, round 5's arrangement (places two windows - a scratch write).* | Negative: version 1's *"Nothing is HOSTED on it"*. Positive: the windows, as version 1's proof. Both: `unresolvedElements` written down (0 expected) and **no** *"would not say what hosts them"* sentence while it is 0 **PASSED - matched 2026-12-03 (R8, a cloud session, no Revit) to the version 2 proof; nothing was run again.** `select-by-host` is PROVEN at version 2 (signed 2026-11-26, commit fcc95933): Revit 2020 (the release asked), Night Rig 1126. Positive: *"1 element(s) are hosted on 'MW 11.5'"*, `unresolvedElements 0`, no *"would not say what hosts them"* sentence. Negative (host id 392168, a fitting): *"0 element(s) are hosted on ..."* and *"Nothing is HOSTED on it. If the question was about fittings ..."*, `unresolvedElements 0`. The item's pass lines are met; the model is Night Rig 1126, not Project2, and the hosted element is not a window (the item's scratch write that places two windows was not part of it). |
