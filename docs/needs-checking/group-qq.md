# Needs checking — Group QQ

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-11-24 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group QQ - the rest of the night of 2026-11-24 on Revit 2024: nine MEP and view-filter cards on Night Ducts 1124, and two arrangements owed - NOT RUN (2026-11-24)

**Tracked as GitHub issue [#1388](https://github.com/Ajmalpshaik/Heron-AI/issues/1388) since 2026-11-24** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**LOCAL work - it needs Revit 2024 on the owner's PC.** A cloud session cannot run any of it.

**Why:** the night of 2026-11-24 stopped proving when Revit 2024 reached 13.2 GB of private memory, the night's
stop line for new compiles, before Night Ducts 1124 was opened. Its job file was written and never run:
[`tools/jobs/night-ducts-revit2024-2026-11-24.yaml`](../../tools/jobs/night-ducts-revit2024-2026-11-24.yaml). Two
cards of the batch-5 and batch-2 job files ran and were not proved, for want of an arrangement. Every run is rolled
back, and `batch-prove.py` never signs: a PASS leaves a draft for the owner to read and sign.

**The models**, both in `%TEMP%\heron-work\night-1124`: *Night Ducts 1124*, a file copy of the 2026-11-20 scratch
*Ducts 1040* (three 400 x 200 rectangular ducts; the filters Domestic, Sanitary and Vent on *FloorPlan: 1 - Mech*),
and *Night Rig 1124* (no filters, no MEP), the negative document for two of the nine. **The job file's values were
taken from earlier models of the same template and are NOT checked on Night Ducts 1124** - the view names, whether
the ducts are insulated, and the pipe segment names. Read them against the model before the run.

**Matched to the recorded proofs, 2026-12-03 (session R8, a cloud session with no Revit; issue #1388).** Read against `main` at `e6d56b1`. The nine cards of QQ2 are all PROVEN now, but on Revit 2020 and other models, by the night of 2026-11-26 and a run on 2026-12-02 - none on the Revit 2024 / Night Ducts 1124 this group asked - so QQ1 and QQ2 are not struck; QQ2's item says what is left of it. QQ3 is re-run on `report-category-overrides` version 6 and QQ4 on `report-level-elevations` version 8. Nothing is struck.

| ID | Do this | Pass looks like |
|---|---|---|
| **QQ1** | Restart Revit 2024. Open *Night Ducts 1124* and *Night Rig 1124* from `%TEMP%\heron-work\night-1124` with `validate` / `fragment activate-document` (the job file's read path), not by hand. Settings: Changes ON, Publish ON, Ask to Keep OFF. Read the job file's view names, insulation and segment values against *Night Ducts 1124*. Then `python tools/batch-prove.py tools/jobs/night-ducts-revit2024-2026-11-24.yaml --dry-run`. | Both models open; every value the job file names is found in the model (a value that is not is corrected in the job file before the run, and said); the dry run lists nine jobs and refuses none. **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** Preparation for QQ2 on Revit 2024; nothing records it done. |
| **QQ2** | `python tools/batch-prove.py tools/jobs/night-ducts-revit2024-2026-11-24.yaml --unattended --session <pid>` - the pid of the restarted Revit 2024, from `python mcp/client/heron_bridge_client.py list`. Nine cards: `report-view-filters`, `apply-view-filter`, `set-view-filter-categories`, `report-connectors`, `select-by-insulation`, `report-mep-pressure-drop`, `report-pipe-segments`, `set-mep-justification`, `auto-size-mep`. | Each card's verdict is **PASS** - both halves held, a draft written for the owner to read. Anything else is recorded by card: **NEG NOT EMPTY** is a finding about the card (its negative found something); **POSITIVE EMPTY** or **NO NEGATIVE** is a missing arrangement; **REFUSED**, **TIMEOUT** or **DID NOT RUN** says the leg never gave an answer. None of these is a pass. **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** What this item was for is done on another release: all nine cards are now PROVEN at their current versions, signed by Ajmal PS on the owner's word - `report-view-filters` v6, `apply-view-filter` v4, `set-view-filter-categories` v3, `select-by-insulation` v3, `report-mep-pressure-drop` v3, `report-pipe-segments` v2, `set-mep-justification` v2, `auto-size-mep` v2 (the night of 2026-11-26, commit fcc95933, Night Rig 1126 and others, Revit **2020**) and `report-connectors` v5 (2026-12-02, Heron Prove Project, Revit 2020). None ran on Revit 2024 or on Night Ducts 1124, so this item is not struck as written. What is left of it is a Revit 2024 proof of nine already-PROVEN cards, a second-release proof, not a gap in their first. |
| **QQ3** | `report-category-overrides` (batch 5, [`night-rig-5-revit2024-2026-11-24.yaml`](../../tools/jobs/night-rig-5-revit2024-2026-11-24.yaml)): arrange a negative view with **no category hidden** - `set-category-visibility` in the negative's setup, or a view made for it - and run the card again. | **PASS**: the positive reports Walls' halftone override in *FloorPlan: Level 1*; the negative's `hiddenCategories` - a declared result - comes back empty. Tonight both negatives came back **NEG NOT EMPTY** on `hiddenCategories`: the template hides 15 categories in *FloorPlan: Level 1* and 10 in *{3D}*. **Proof read 2026-12-03 (R8, a cloud session, no Revit) - RE-RUN ON VERSION 6.** `report-category-overrides` is DRAFT at version 6 (row 5b-1959); its proof block (2026-11-02, Project2, Revit 2024) is older than this item. The arrangement - a negative view with no category hidden - has not been made. Same card and same re-run as Group OR's OR16. |
| **QQ4** | `report-level-elevations` (batch 2, [`night-rig-2-revit2024-2026-11-24.yaml`](../../tools/jobs/night-rig-2-revit2024-2026-11-24.yaml)): run it across two models, one of them with a survey point vertical offset - the arrangement NEEDS-CHECKING OI30 owes, and the same sitting as OI30. | **PASS** with the offset model's levels read at their survey elevation, not 0. Tonight's negative in *M_Desk* still read one level (*Ground floor*, 0 mm), so it was not empty. **Proof read 2026-12-03 (R8, a cloud session, no Revit) - RE-RUN ON VERSION 8.** `report-level-elevations` moved on to version 8 (2026-11-26, row 5b-2070: a file with no levels leaves `storeys` empty) and is still DRAFT; its proof block is 2026-09-13 (Snowdon Towers Sample HVAC and Project1, Revit 2024). The raised-survey-point arrangement still has not run: Group OI's OI30 records that the Snowdon copy would not open through `activate-document`. |

**Named here, not for this run** - each waits on something else, and none is a check of this group:

- `report-browser-organization` passed by tracking tonight, but waits on the owner's call recorded as OI19 in
  [Group OI](group-oi.md).
- `measure-distance` and `measure-available-fall` are blocked by issues
  [#1244](https://github.com/Ajmalpshaik/Heron-AI/issues/1244) and
  [#1308](https://github.com/Ajmalpshaik/Heron-AI/issues/1308) - unblocked 2026-11-26: both take two
  elements selected or two ids typed, and [Group QX](group-qx.md) is their run.
- `set-family-formula` passed in batch-prove but `accept` refuses its set path - it waits on the fix of
  issue [#1322](https://github.com/Ajmalpshaik/Heron-AI/issues/1322) (row 5b-2009).

**Not checked when this was written:** whether a PASS here also answers the draft-version checks other groups hold
for the same cards - [Group OR](group-or.md) (`set-mep-justification`, `report-view-filters`,
`report-category-overrides`), [Group OU](group-ou.md) (`auto-size-mep`, `report-level-elevations`),
[Group PK](group-pk.md) and [Group PN](group-pn.md) (`report-category-overrides`,
`report-view-filters`). Read each before ticking it from this run.
