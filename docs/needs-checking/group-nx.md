# Needs checking — Group NX

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group NX - the defects found proving on 2026-11-13, repaired in code and not yet run (2026-11-13)

**Tracked as GitHub issue [#974](https://github.com/Ajmalpshaik/Heron-AI/issues/974) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

The proving sitting of 2026-11-13 on the owner's PC (Revit 2020 and 2024, branch
`claude/pc-proofs-2026-11-12`) recorded each defect it found as a row of its own and repaired none. The
same day, on the owner's word that whatever can be done without him and without Revit should be done,
each was repaired in code on the branch `claude/fix-2026-11-13-defects-a4da5f`, **one commit per row,
each card at a new version and DRAFT**. Row 5b-1631's repair waited a day for the owner's decision
[D-164](../decisions/D-164.md) (2026-11-14) and is in under it. Every card compiles on every release it claims (2020 to 2027,
`tools/check-fragments-compile.py` on the owner's PC). **None of it has run in Revit.** Rows 5b-1627,
5b-1632, 5b-1634 and 5b-1635 are the owner's decisions and are not here.

**The models - saved scratch copies, never the owner's own work. Every run ROLLED BACK.**

- **Revit 2020:** *P1102 MEP* (a copy of Revit 2020's `rme_advanced_sample_project.rvt`) and *P1102 STR*
  (the structural copy with the 5 floors, the 133 structural columns on "02 - Floor" and the load cases
  DL1, LL1 and SNOW1), both under `%TEMP%\heron-work\prove-1102` - the files the 2026-11-13 runs used.
- **Revit 2024:** the [Group NK](group-nk.md) scratch files under `%TEMP%\heron-work\nk` - *"Heron Reads
  Test"* (NK0's project: the five walls W1 to W5 on Level 1, the two Spaces, the two room tags) and the
  family *"Heron Flag Test"* - and the scratch copy of *Snowdon Towers Sample Architectural* in the same
  folder, as [Group DR](group-dr.md) DR6a used it.

**No job file is written yet.** Each row names the card and both legs; the batch for them is built from
these rows on the PC, and a row whose case needs arranging by hand says so. Read what the verdict quotes
before signing: the runner cannot read a sentence.

| ID | Do this | Pass looks like |
|---|---|---|
| ~~**NX1**~~ | *`set-floor-span-direction` v2, [row 5b-1638](../fragment-issues/row-5b-1638.md). Revit 2020, P1102 STR.* Positive: the model's 5 floors, `angleDegrees=90`. Negative: the 133 structural columns on "02 - Floor", `angleDegrees=90` | Positive `changed` 5, each floor read back *"span ... -> 90 deg"*. Negative `changed` 0, `changedIds` empty, the 133 in `notFloors` - and `spanDegrees` still 90, which is **accounting now and not judged**: `heron_validate draft` writes **no** *"the negative case returned content instead of nothing"* gap **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - the run record in this group (Revit 2020, P1102 STR, 2026-11-14) passed it, positive and negative; nothing was run again** |
| ~~**NX2**~~ | *`report-structural-loads` v2, [row 5b-1639](../fragment-issues/row-5b-1639.md). Revit 2020, P1102 STR, read only.* Positive: the 5 floors, `show=loads`. Negative: the 133 columns, `show=loads` | Positive `loadCount` 5, the area loads as on 2026-11-13. Negative `loadCount` 0 and `boundaryCount` 0, *"No load is hosted on the analytical element(s) of what was handed in"* - `caseCount` 3 and `combinationCount` the model's are **accounting now**, and no *"returned content"* gap is written **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - the run record in this group (Revit 2020, P1102 STR, 2026-11-14; the card has since moved to version 3 for row 5b-1640, a separate change that owes its own run) passed it, positive and negative; nothing was run again** |
| ~~**NX3**~~ | *`create-load-case` v2, [row 5b-1637](../fragment-issues/row-5b-1637.md). Revit 2020, P1102 STR.* Positive: `name=Heron LC1`, `category=dead`. Negative: `name=dl1`, `category=dead` - DL1 in other capitals | Positive `added` 1 and *"Made the load case 3 "Heron LC1" - nature Dead, category Dead Loads ... its nature and its category read back from the model as asked"* (the category as Analyze > Load Cases names it), and **every** line of `before` and `after` names a category - DL1 Dead, LL1 Live, SNOW1 Snow. **None reads `category ?`.** If one reads *"? (Revit named none)"* `SubcategoryId` does not read on 2020: write it down - that answers [row 5b-1640](../fragment-issues/row-5b-1640.md) too. Negative `added` 0, `skipped` names dl1 and DL1 **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - the run record in this group (Revit 2020, P1102 STR, 2026-11-14) passed it, positive and negative; nothing was run again** |
| **NX4** | *`report-electrical-settings` v2, [row 5b-1636](../fragment-issues/row-5b-1636.md). Revit 2020, P1102 MEP, read only;* then the same on "Heron Reads Test" (2024). Positive: `show=voltages; distribution`. Negative: `show=voltages`, `nameContains=ZZZ` | Positive *"\"120\" 120 V (min 110, max 130), in use; \"208\" 208 V ...; \"240\" 240 V ...; \"277\" 277 V ...; \"480\" 480 V ..."* and *"line to line \"208\" 208 V, line to ground \"120\" 120 V"* - each the figure Manage > MEP Settings > Electrical Settings shows; **never 11.15 for 120**. On 2024 the same: a figure 10.76 times smaller than the dialog's is the defect come back. Negative `voltageTypes` 0. **Then, if either model has a demand factor BY LOAD** (Manage > MEP Settings > Demand Factors), `show=demand`: each load step reads *"(x kVA if internal units, y kVA if volt-amperes)"* - **write down which of the two the dialog shows**: that settles the unit for this card and for `add-load-classification` **Proof read 2026-12-03 (R2, a cloud session, no Revit) - still owed.** Revit 2020 passed (2026-11-14) and the owner read the Demand Factors dialog; the Revit 2024 half was NOT RUN as written (Heron Reads Test holds one voltage) and is still owed on a scratch project from the 2024 metric Electrical template. |
| ~~**NX5**~~ | *`add-electrical-distribution` v2, row 5b-1636. Revit 2020, P1102 MEP.* Positive (a): `add=distribution, volts=208, lineToGroundVolts=120, phases=3, configuration=wye, wires=4, name=Heron 208/120`. Positive (b): `add=voltage, volts=230`. Negative: `add=voltage, volts=999`, `name` one the model already has | (a) `added` 1 on the model's own "208" and "120" - *"3-phase wye 4-wire, line to line 208 V, line to ground 120 V"*; **never** *"No voltage type of 208 V"*. (b) `added` 1, *"Added voltage type "230 V" 230 V (min 230, max 230), read back as asked"*. **If (b) is refused with *"Revit read the new voltage type back as ..."***, `AddVoltageType` does not take volts on this release: write down the figure it read, and the type must NOT be in Voltage Definitions afterwards. Negative `added` 0, skipped by name **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - the run record in this group (Revit 2020, P1102 MEP, 2026-11-14) passed it, positive and negative; nothing was run again** |
| ~~**NX6**~~ | *`read-space-loads` v4, [row 5b-1628](../fragment-issues/row-5b-1628.md). Revit 2024, "Heron Reads Test":* Space 1 as NK3 arranged it - Design Heating Load 3000 W, Design Cooling Load 5000 W, Specified Supply Airflow 250 L/s. Negative: the walls. **Then Revit 2020, P1102 MEP:** one Space whose Properties shows a Design Heating Load and a Design Cooling Load - type them through `write-element-parameters` on the scratch copy if none has one | 2024: *"Space 1 - heating 3000 W (entered), cooling 5000 W (entered), supply 250 L/s (entered)"* - the figures Properties shows; **never 34069580 W**. 2020: the same figures as that Space's Properties. On neither a finding that *"Revit makes one internal load unit ... where Heron expected ..."*. Negative: nothing in `heatingW`, `coolingW` or `airflowLs`, the walls in `notSpaces` **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - the run record in this group (both halves: Revit 2020 P1102 MEP on 2026-11-14 and Revit 2024 Heron Reads Test on 2026-11-14 night) passed it, positive and negative; nothing was run again** |
| ~~**NX7**~~ | *`report-family-parameters` v3, [row 5b-1629](../fragment-issues/row-5b-1629.md). Revit 2024, "Heron Flag Test" in front,* its Integer "Count" at 1, Flag ticked. Then set Count to 0 (Family Types) and ask again. Negative: the PROJECT in front | *"Count [Integer/type] = 1"* - **not `<blank>`, not Yes** - beside *"Flag ... = Yes"* and *"Derived ... = No (formula: not(Flag))"*; after the change *"Count ... = 0"*, never No. Negative `notAFamily` true **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - the run record in this group (Revit 2024, Heron Flag Test, 2026-11-14 night) passed it, positive and negative; nothing was run again** |
| ~~**NX8**~~ | *`reset-graphic-overrides` v2, [row 5b-1630](../fragment-issues/row-5b-1630.md) - was PROVEN, DRAFT again. Revit 2024, "Heron Reads Test", `FloorPlan: Level 1`.* As NK7 did, give each wall ONE override with `override-graphics-in-view`: W1 `detail-level=Fine`, W2 `projection-line-pattern=Dash`, W4 `cut-line-weight=5`, W5 `surface-foreground-visible=false`; read them with `read-graphic-overrides`; then this card on each wall in turn. Negative: a wall with no override | Each of W1, W2, W4 and W5: `cleared` 1, `hadNothing` 0 - **never `cleared 0`** for a wall whose override it removed - and `read-graphic-overrides` afterwards finds none of the four overridden. Negative `cleared` 0, `hadNothing` 1 **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - the run record in this group (Revit 2024, Heron Reads Test, 2026-11-14 night) passed it, positive and negative; nothing was run again** |
| ~~**NX9**~~ | *`compare-elements` v3, [row 5b-1631](../fragment-issues/row-5b-1631.md), under [D-164](../decisions/D-164.md). Revit 2024, "Heron Reads Test".* NK8's case: positive the five walls ("Comments" bound to Walls a second time); negative the two room tags | Positive **ONE** finding, for *'Comments'* - NOT READ, a project parameter beside the built-in; **no** line for *'Category'* or *'Category [type]'*, which are compared now and counted in `identicalCount`. Negative `differing` empty, `ambiguous` empty and no finding. **If 'Category' still reads NOT READ**, the two built-ins read differently on this release: D-164 fails closed - write down what each reads **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - the run record in this group (Revit 2024, Heron Reads Test, 2026-11-14 night) passed it, positive and negative; nothing was run again** |
| ~~**NX10**~~ | *`set-railing-type` v3, [row 5b-1633](../fragment-issues/row-5b-1633.md). Revit 2024, the Snowdon Towers scratch copy.* DR6a's job again - `railingTypeName=Handrail - Pipe`, `duplicateAs=Heron Guard`, `topRailHeightMm=1000` - with **no** `expect:` line. Negative `railingTypeName=ZZZ No Such Railing` | `batch-prove` judges `changedTypeId` - *"1 item(s) [id N]"*, N the new "Heron Guard" - and the verdict is **not** `POSITIVE UNREADABLE`; the report ends *"read back as asked. \| 0 railing(s) are of this type and changed with it."* as DR6a's did. Negative refused by name, `changedTypeId` `(null)` **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - the run record in this group (Revit 2024, Snowdon Towers scratch copy, 2026-11-14 night) passed it, positive and negative; nothing was run again** |

### Run record - 2026-11-14, the Revit 2020 rows, on the laptop

Branch `claude/pc-proofs-2026-11-12` with `main` at 0b4ea659 (PR #870) merged in. Revit 2020, session 26612,
the add-in built from 10334996 (no add-in code moved since). The models are the saved scratch copies
*P1102 STR* and *P1102 MEP* under `%TEMP%\heron-work\prove-1102`, open beside the owner's own *Project2*,
which nothing touched. Every run rolled back. The batch was
`tools/jobs/defect-repairs-nx-revit2020-2026-11-14.yaml` - `5 job(s): 5 PASS` - and each line was then read
against the row, because the runner reads no sentence.

| # | Result | What was seen |
|---|---|---|
| NX1 | **PASS** | Positive `changed 5`; negative the 133 columns, `changed 0`. The draft carries one gap, *no second route*, and **no** *"the negative case returned content"* - row 5b-1638's repair holds |
| NX2 | **PASS** | Positive `loadCount 5`; negative `loadCount 0`. No *"returned content"* gap - row 5b-1639's repair holds |
| NX3 | **PASS** | Positive `added 1`: *"Made the load case 3 "Heron LC1" - nature Dead, category Dead Loads - its nature and its category read back from the model as asked"*; every line of `before` and `after` names its category - *"1 "DL1" ... category Dead Loads, 2 "LL1" ... category Live Loads, 4 "SNOW1" ... category Snow Loads"*, none `?`. Negative `dl1`: `added 0`, skipped as DL1. **`LoadCase.SubcategoryId` reads on Revit 2020** - the fact [row 5b-1640](../fragment-issues/row-5b-1640.md) waited on |
| NX4 | **PASS**, one reading owed | *"Voltages (5): "120" 120 V (min 110, max 130), in use; "208" 208 V (min 200, max 220) ... "480" 480 V (min 460, max 490)"* and *"line to line "208" 208 V, line to ground "120" 120 V"* - never 11.15. Negative `ZZZ`: `voltageTypes 0`. `show=demand`: one factor by load, *"Receptacles" ... (0 kVA if internal units, 0 kVA if volt-amperes) to (10 kVA if internal units, 107.64 kVA if volt-amperes): 100%, ... and over: 50%"*. **Which of 10 and 107.64 the Demand Factors dialog shows is NEEDS THE OWNER'S EYE** (Manage > MEP Settings > Demand Factors > Receptacles); not guessed |
| NX5 | **PASS** | (a) `added 1`: *"Added distribution system "Heron 208/120" 3-phase wye 4-wire, line to line 208 V, line to ground 120 V"* on the model's own types, and *"Another distribution system has the same phases, wires and voltages: "120/208 Wye""*. (b), by hand: *"Added voltage type "230 V" 230 V (min 230, max 230), read back as asked"* - **`AddVoltageType` takes volts on Revit 2020**. Negative a voltage named "120": `added 0`, skipped by name |
| NX6, 2020 half | **PASS** | By hand, `validate` on Space 379575 (*"28 Technology"*, `Level 1 HVAC Zone Plan`), whose Properties read Design Heating Load 792 W, Design Cooling Load 1294 W, Specified Supply Airflow 90.6 L/s: *"heating 792 W (entered), cooling 1294 W (entered), supply 90.6 L/s (entered)"*, no unit finding. Negative wall 573595: nothing read, in `notSpaces` |

NX6's 2024 half and NX7 to NX10 wait for Revit 2024. Drafts written for all six cards, gap *no second route*; not signed.

**Signed 2026-11-14, as Ajmal PS, on the owner's word** (*"Yes, sign them"*): `set-floor-span-direction`,
`report-structural-loads`, `create-load-case`, `report-electrical-settings`, `add-electrical-distribution` and
`read-space-loads` - `accept` on each NX draft above, the status flipped to PROVEN. `read-space-loads`'s proof is
the Revit 2020 run; NX6's 2024 half is still owed, as are NX7 to NX10 and NX4's dialog figure.

**NX4's dialog, read 2026-11-14 by the owner on P1102 MEP:** Manage > MEP Settings > Demand Factors > Receptacles, *By load, Incrementally for each range*: *Greater Than 0 VA, Less Than or Equal To 10000 VA - 100.00%; 10000 VA - unlimited - 50.00%*. **The first reading, "10 kVA if internal units", is the dialog's** - a demand factor's load figures come through the API in Revit's internal units, unlike `VoltageType.ActualValue` (volts, NX4/NX5). That settles the unit for `report-electrical-settings`' demand line and for `add-load-classification`.

### Run record - 2026-11-14 night, Revit 2024 (session 3592), the owner asleep

Revit 2024 on the owner's laptop, add-in 0.2.0.0, *Ask to Keep* off. Group NK's scratch files under
`%TEMP%\heron-work\nk` - *Heron Reads Test*, *Heron Flag Test* and the *Snowdon Towers Sample Architectural* copy -
opened by Heron (`ACTIVATE_DOCUMENT`). The batch `tools/jobs/defect-repairs-nx-revit2024-2026-11-14.yaml` -
`4 job(s): 3 PASS, 1 ALREADY` - then the same file with `--release 2024` for `read-space-loads`, which is PROVEN on
2020: `1 PASS`. Every line read against the row. The batch's own five-minute wait between jobs is
[row 5b-1656](../fragment-issues/row-5b-1656.md).

| # | Result | What was seen |
|---|---|---|
| NX6, 2024 half | **PASS** | `--release 2024`, draft `read-space-loads@2024`: *"Space 1 - heating 3000 W (entered), cooling 5000 W (entered), supply 250 L/s (entered)"* - never 34069580 W - and no *"internal load unit"* finding anywhere in the record. Space 2: *"NO LOAD READABLE"* (unbounded). Negative the five walls: `heatingW`, `coolingW`, `airflowLs` empty, all five in `notSpaces` |
| NX7 | **PASS** | Positive *Heron Flag Test*: *"Count [Integer/type] = 1  \|\|  Derived [Integer/type] = No (formula: not(Flag))  \|\|  Flag [Integer/type] = Yes"*; negative the project, `notAFamily` true, `parameterCount 0`. Then `set-family-type-values` (PROVEN) kept in the scratch family, `typeName=Type 1`, `values=Count=0`: *"Read back: Count = 0 (was 1)"*; the card again: *"Count [Integer/type] = 0"* - never No |
| NX8 | **PASS** | W1 352517 `detail-level=Fine`, W2 352545 `projection-line-pattern=Dash`, W4 352563 `cut-line-weight=5`, W5 352571 `surface-foreground-visible=false`, each kept with `override-graphics-in-view`; `read-graphic-overrides` then read *"detail level Fine"*, *"line pattern Dash"*, *"cut line weight 5"*, *"surface pattern switched off"* beside W3's *"surface pattern Diagonal crosshatch"* - `withOverride 5`. This card through `validate --write`, one wall at a time, rolled back: W1, W2, W4 and W5 each `cleared 1`, `hadNothing 0` - **never `cleared 0`**. Negative W5 before its override (for W1, W2, W4) and the generic model 353482 (for W5): `cleared 0`, `hadNothing 1`. The draft is W1's run; the other three are kept as `%TEMP%\heron-work\nx8\reset-<id>.json`. **Not seen:** `read-graphic-overrides` finding none of the four after a KEPT reset - a DRAFT is kept only through `try-once`, whose Keep is the owner's |
| NX9 | **PASS** | Five walls: `differing 11`, `identicalCount 56`, and ONE finding - *"5 element(s) carry TWO OR MORE parameters called 'Comments' - NOT READ"*. No finding names `Category` or `Category [type]`, so D-164 holds on 2024. Negative two room tags: `differing 0`, no finding. The record keeps the count, not the 11 names |
| NX10 | **PASS** | *"Copied "Handrail - Pipe" as "Heron Guard"; top rail Circular - 1 1/2" at 1000 mm, handrail none, read back as asked. \| 0 railing(s) are of this type and changed with it."* - `changedTypeId 1 item(s) [id 2492786]`, verdict PASS, not POSITIVE UNREADABLE. Negative `ZZZ No Such Railing`: refused with the list, `changedTypeId (null)` |
| NX4, 2024 | **NOT RUN as written** | *Heron Reads Test* holds one voltage only - *"Voltages (1): "Default" 0 V (min 0, max 0)"* and *"Distribution systems (1): "Default" 1-phase 2-wire, line to line none, line to ground none"* - so no figure can be set beside a dialog's. To be run on a scratch project from the 2024 metric Electrical template, which has voltages |

Drafts waiting for the owner's "sign": `report-family-parameters`, `compare-elements`, `set-railing-type`,
`reset-graphic-overrides` (each gap *no second route*), and `read-space-loads@2024` (`accept --release 2024`).
*Heron Reads Test* now holds, unsaved: the four new overrides in `Level 1`; *Heron Flag Test*: Count 0.

**Signed 2026-11-15, as Ajmal PS, on the owner's word** (*"Yes, sign all ten"*), commit 6c3c49d3 - `report-family-parameters`, `compare-elements`, `set-railing-type` and `reset-graphic-overrides` PROVEN; `read-space-loads` accepted for Revit 2024 (`accept --release 2024`).

## Ready to run (2026-12-09)

Written 2026-12-09 in a cloud session with **no Revit - NOT RUN**. Nothing above is changed by it.

- **NX4, Revit 2024 leg - a batch job.** Arrange the scratch project the job file's header names (new from Revit 2024's metric electrical template, saved as `%TEMP%\heron-work\nx\Heron NX Electrical.rvt`), write down the voltages Electrical Settings shows, then
  `python tools/batch-prove.py tools/jobs/j5-nx-heron-nx-electrical-revit2024-2026-12-09.yaml --release 2024 --dry-run`, then the same with `--session <pid>` in place of `--dry-run`.
  **PASS:** every voltage the figure the dialog shows; negative `voltageTypes` 0. **FAIL:** any figure about 10.76 times smaller than the dialog's (row 5b-1636 back).
- **NX4, the owner's eye (the reading the 2020 run left).** On P1102 MEP in Revit 2020: Manage > MEP Settings > Demand Factors > *Receptacles*. **Look at** the first step's upper bound. The 2020 run printed *"(10 kVA if internal units, 107.64 kVA if volt-amperes)"*. **Write down which of 10 or 107.64 the dialog shows** - that settles the unit for this card and for `add-load-classification`. There is no fail: the figure is the answer.
