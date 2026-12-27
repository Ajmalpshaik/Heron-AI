# Needs checking — Group RD

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in this
> file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back into the
> register for every tool that reads the register.

## Group RD - four reports given an answer that can read empty: DESCRIBE_BLANK_PARAMETERS v2, REPORT_ELEMENT_DEPENDENCIES v3, REPORT_CONSTRAINTS v3, REPORT_LEVEL_ELEVATIONS v8 - DRAFT until proved (2026-11-26)

**Tracked as GitHub issue [#1202](https://github.com/Ajmalpshaik/Heron-AI/issues/1202) since 2026-11-26** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Written back 2026-12-27, read on the card files - nothing was run in Revit.** Today:
`describe-blank-parameters` PROVEN, version 2; `report-element-dependencies` PROVEN, version 4;
`report-constraints` DRAFT, version 4; `report-level-elevations` PROVEN, version 8. Where this page gives a
card named here another status or version, that was true when it was written. No check is struck by this: a
card's proof is one recorded run, and each row asks its own.

**Why:** the overnight proving run of 2026-11-26 on Revit 2020, a scratch copy of the Revit 2020 MEP sample, failed
four cards only because their negative leg could never read empty - the shape of issues
[#1477](https://github.com/Ajmalpshaik/Heron-AI/issues/1477), [#1478](https://github.com/Ajmalpshaik/Heron-AI/issues/1478)
and [#1480](https://github.com/Ajmalpshaik/Heron-AI/issues/1480) (rows 5b-2067, 5b-2068, 5b-2070 and 5b-2071, written
on the proving branch). Each card's C# changed so that a case with nothing to say leaves nothing to count:

- [`DESCRIBE_BLANK_PARAMETERS`](../../brain/fragments/describe-blank-parameters/fragment.yaml) **version 2** - a new
  count, `flagged` (`role: result`): how many elements the findings name. The first version gave prose alone, and prose
  is never judged as a quantity (D-51).
- [`REPORT_ELEMENT_DEPENDENCIES`](../../brain/fragments/report-element-dependencies/fragment.yaml) **version 3** -
  `dependents` is keyed only by an element something goes with, as `joined` already was; `goesTotal` keeps its value
  and becomes `role: accounting`, because it always counts the elements given.
- [`REPORT_CONSTRAINTS`](../../brain/fragments/report-constraints/fragment.yaml) **version 3** - `constrainedBy` and
  `lockedTo` are keyed only by an element something holds.
- [`REPORT_LEVEL_ELEVATIONS`](../../brain/fragments/report-level-elevations/fragment.yaml) **version 8** - a document
  with no levels leaves `storeys` empty, where version 7 said *"Every level is marked Building Story - 0 level(s)
  read"*. [D-204](../decisions/D-204.md) is unchanged: a model with levels is still signed on its by-hand reading.

**What is done and what is not.** In code; compiles for 2020 to 2027 (`tools/check-fragments-compile.py`,
2026-11-26, a Linux container). `heron_validate.looks_empty` was run on each card's contract with the night's
negative answers in the new shape: all four read EMPTY, and the same answers in the old shape still read as
content. **Never run in Revit.** These checks replace nothing in [Group QT](group-qt.md) or [Group RA](group-ra.md):
those run on the new versions too, and an element version 2 or 7 gave an empty list or line now has none.

**The model: scratch, never a working one** - Revit 2020, the night's own arrangement: a scratch copy of the Revit
2020 MEP sample, and for RD4 the area tag family it was run on. Batch-provable: the job file names each card with a
positive and a negative selection.

**Matched to the recorded proofs, 2026-12-03 (R9, a cloud session with no Revit; issue #1202).** None of the four cards has a proof of its current code: all four are DRAFT. `describe-blank-parameters` v2 has no proof block at all. `report-constraints` v3, `report-element-dependencies` and `report-level-elevations` carry only their 2026-09 proofs (Revit 2024), which are older than the changes this group asks about. One card has moved on: `report-element-dependencies` is now **version 4** (row 5b-2061, 2026-12-01). Nothing is settled.

| ID | Do this | Pass looks like |
|---|---|---|
| ~~**RD1**~~ | `DESCRIBE_BLANK_PARAMETERS` after READ_ELEMENT_PARAMETERS: positive Comments on ducts some of which have none; **negative** Length on 10 ducts that all have a length | Positive: one finding naming the blanks, `flagged` equal to that number. Negative: `findings` 0 item(s), `flagged` 0 - **NEG EMPTY**, no longer *"returned content"* **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #1202) - STILL OWED.** `describe-blank-parameters` is DRAFT at v2 with no proof recorded - nothing has run the `flagged` count. **RUN 2026-12-04 night - PASSED, SIGNED.** Revit 2020 (session 17256, add-in 0.4.0.0 from main 0e055742), scratch *P1102 MEP*, the 10 ducts of *"Callout of Level 1 HVAC WSHP TYP"* through `filter-elements-by-category` and `read-element-parameters` with `--keep-chain`. Comments: bound *"blank from read-element-parameters (10); absent ... (0)"*, `flagged` 10, finding *"10 element(s) have Comments but it is empty - these can be f..."*. Negative, Length: blank 0, absent 0, `findings` 0 item(s), `flagged` 0 - NEG EMPTY. `describe-blank-parameters` v2 signed (run record `brain/proof-drafts/runs/describe-blank-parameters.json`) as Ajmal PS on his standing word *"If it is proven, you can sign it"* (2026-12-03); still DRAFT until he promotes it. |
| ~~**RD2**~~ | `REPORT_ELEMENT_DEPENDENCIES`: positive a tagged duct or a door hosted in a wall; **negative** the night's three free walls | Positive: the tag among `dependents`, `goesTotal` the number Revit's Delete box shows. Negative: `dependents` 0 entry(ies), every result 0, the three walls in `standalone`, `goesTotal` 3 - **NEG EMPTY** **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #1202) - RE-RUN ON VERSION 4.** The card moved on to version 4 (row 5b-2061, 2026-12-01) and is still DRAFT; its proof (2026-09-09, Snowdon, Revit 2024) is older than this group. Two things in this item no longer hold as written: an element Revit would not answer for is in the new `dependentsUnread`, never in `standalone`, and `goesTotal` no longer claims to be the number Revit's Delete box shows - it is what Revit lists element by element, and DELETE_ELEMENTS' own trial is the check. Run this item on version 4 and read the three free walls against that. **Run 2026-12-03 night (Revit 2020 build 20191106_1200, Heron session 17256, add-in 0.4.0.0 built from main 0e055742 (older than main da3c2b1d7), the owner's laptop; scratch copy *Night Rig 1126*; rolled back) - PASSED ON VERSION 4, SIGNED.** Positive: three elements by id (`filter-elements-by-id`, `set-selection`), bound *"elements from the selection (3)"*: `dependents` 3 entries, `joined` 2, `dependentsUnread` 0, `goesTotal` 20. Which of the three carries a tag is not in the record. Negative: the night's three free walls 573780, 573782, 576037: `dependents` 0 entries, `joined` 0, `dependentsUnread` 0, `standalone` [573780, 573782, 576037], `goesTotal` 3 - NEG EMPTY. Run record `brain/proof-drafts/runs/report-element-dependencies.json`. Signed as Ajmal PS on his standing word *"If it is proven, you can sign it"* (2026-12-03); the card stays DRAFT until the owner promotes it (commit 5952089f0, PR #1764). |
| **RD3** | Lock a dimension between two walls on the scratch copy, save. `REPORT_CONSTRAINTS`: positive those two walls; **negative** the night's three free walls | Positive: each wall naming the other in `lockedTo`, the dimension in `constrainedBy`. Negative: `constrainedBy` and `lockedTo` 0 entry(ies), the three in `unconstrained` - **NEG EMPTY** **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #1202) - STILL OWED.** `report-constraints` is DRAFT at v3 (the version this item asks); its one proof (2026-09-09, Snowdon, Revit 2024) is older and proved the old shape by tracking, so the empty negative was never read. **Run 2026-12-04 night (Revit 2020 build 20191106_1200, Heron session 17256, add-in 0.4.0.0 built from main 0e055742, the owner's laptop; rolled back) - VERSION 3'S EMPTY NEGATIVE HELD, SIGNED - but on a family, not on locked walls.** No locked dimension was made (that needs hands); the scratch MEP family *Heron Prove Unit* already holds one: its unnamed reference plane 47 is locked, *Center (Front/Back)* 46 and *Center (Left/Right)* 48 are free. Positive, plane 47: `constrainedBy` 1 entry, `lockedTo` 1, `unconstrained` 0. Negative, planes 46 and 48: `constrainedBy` 0 entries, `lockedTo` 0, `unconstrained` [46, 48] - NEG EMPTY. Run record `brain/proof-drafts/runs/report-constraints.json`. Signed as Ajmal PS on his standing word *"If it is proven, you can sign it"* (2026-12-03); the card stays DRAFT until he promotes it. Still owed: the two walls with a locked dimension, each naming the other, and the three free walls. |
| ~~**RD4**~~ | `REPORT_LEVEL_ELEVATIONS` on the MEP sample (positive), then on the area tag family (**negative**) | Positive: `storeys` as version 7 gave it on the sample. Negative: `storeys` 0 item(s) and no line saying every level is marked; `findings` opening *"0 level(s), bottom to top"* - **NEG EMPTY** **Proof read 2026-12-03 (R9, a cloud session, no Revit; issue #1202) - STILL OWED.** `report-level-elevations` is DRAFT at v8 (the version this item asks); its one proof (2026-09-13, Snowdon Towers and Project1, Revit 2024) no longer matches the code, and no run on a document with no levels is recorded. Group RA is waiting on the same card. **Run 2026-12-03 night (Revit 2020 build 20191106_1200, Heron session 17256, add-in 0.4.0.0 built from main 0e055742 (older than main da3c2b1d7), the owner's laptop; rolled back) - PASSED ON VERSION 8, SIGNED.** Positive on *Night Rig 1126* (a copy of the 2020 MEP sample): `levels` 4, findings *"4 level(s), bottom to top"*, Level 1 94.2 mm, Level 2 3800 mm ...; not compared line by line with version 7's `storeys`. Negative on *Night Tag 1203*, a scratch tag family made tonight - not the area tag family this item names: `storeys` 0, `levels` 0, findings *"0 level(s), bottom to top"* and the links-not-read line, no every-level-marked line - NEG EMPTY. Run record `brain/proof-drafts/runs/report-level-elevations.json`. Signed as Ajmal PS on his standing word *"If it is proven, you can sign it"* (2026-12-03); the card stays DRAFT until the owner promotes it (commit 5952089f0, PR #1764). |

Then the owner signs each card from its run (the [`fragment-proving`](../../.claude/skills/fragment-proving/SKILL.md)
skill) - never a session. `REPORT_LEVEL_ELEVATIONS` stays signed as D-204 says for its level heights.
