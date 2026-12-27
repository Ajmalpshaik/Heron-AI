# Needs checking — Group QT

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in this
> file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back into the
> register for every tool that reads the register.

## Group QT - REPORT_ELEMENT_DEPENDENCIES version 2: every dimension in every view that a delete takes or cuts - DRAFT until proved (2026-11-26)

**Written back 2026-12-27, read on the card files - nothing was run in Revit.** Today:
`report-element-dependencies` PROVEN, version 4. Where this page gives a card named here another status or
version, that was true when it was written. No check is struck by this: a card's proof is one recorded run,
and each row asks its own.

Tracked as GitHub issue [#898](https://github.com/Ajmalpshaik/Heron-AI/issues/898) since 2026-12-03: check QT6 - tick it there.

Tracked as GitHub issue [#898](https://github.com/Ajmalpshaik/Heron-AI/issues/898) since 2026-12-03: check QT7 - tick it there.

**Why:** swapping three in-place Mechanical Equipment units on Revit 2020 (project 4355-BHVD-3D-60P00-BL003A,
2026-11-23), `REPORT_ELEMENT_DEPENDENCIES` version 1 named 36 dependents; the delete took 62 elements and cut 26
more dimensions that measured to the units and to something else
([row 5b-1990](../fragment-issues/row-5b-1990.md), issue [#1278](https://github.com/Ajmalpshaik/Heron-AI/issues/1278)).
Version 1 read only `GetDependentElements(null)`. Version 2 also reads every dimension in the model - no view -
and names each one whose references touch the elements or their dependents: DELETED when too few references
would be left (`dimensionsDeleted`, only those Revit did not list itself), CUT when a linear string keeps two or
more (`dimensionsCut`), one line each with its view in `dimensionLines`, and `goesTotal` - the count Revit's
Delete box should show. The card's [`tests/cases.yaml`](../../brain/fragments/report-element-dependencies/tests/cases.yaml)
holds every case; these rows are the run.

**What is done and what is not.** Compiles for 2020 to 2027 (`tools/check-fragments-compile.py`, 2026-11-26), and
every member it reads is on every release (`tools/api-surface --members Dimension`, `Reference`, `DimensionShape`).
**Never run in Revit.** The DELETED / CUT rule - fewer than two references left on a linear string, or any
reference on an angular, radial, diameter, arc-length or spot dimension - is read from what Revit did on
2026-11-23, not from any API promise: QT3 and QT4 settle it. What a delete changes in a view itself (seven 3D
views were modified on 2026-11-23) is not reported, and is not checked here.

**The model: scratch, never a working one** - Revit 2020 first (the release the defect was seen on), then 2024.
`dims-scratch`: new from the metric template. Two grids A and B 6000 mm apart, a third grid C 3000 mm beyond B.
One wall `W-1` well away from the grids, which nothing dimensions. One loadable family instance `UNIT-1` (any Mechanical Equipment or Generic Model) between A and B, one tag on it in
Level 1's plan. In `Section 1` through `UNIT-1`: one linear dimension from grid A to `UNIT-1`'s face (2 references).
In `South` elevation: one linear string grid A - `UNIT-1` - grid B (3 references). In `Section 1`: one dimension
grid B - grid C (touches nothing that goes). Write each dimension's id here before the run. Keep Level 1's plan the
active view throughout - none of the three dimensions is in it.

| ID | Do this | Pass looks like |
|---|---|---|
| **QT1** | **Negative, first.** Select a wall nothing measures to; `REPORT_ELEMENT_DEPENDENCIES` | `dimensionsDeleted`, `dimensionsCut` and `dimensionLines` empty; `dimensionsRead` 3 - all three were looked at; `goesTotal` 1 plus its dependents. A version that names every dimension in a view, or near the element, fails here |
| **QT2** | **Negative.** Select grid C alone | ONE line: the `Section 1` grid B - grid C dimension, DELETED, *"1 of its 2"*. Nothing names the A - `UNIT-1` dimension or the `South` string - neither measures to grid C |
| **QT3** | Select `UNIT-1`; `REPORT_ELEMENT_DEPENDENCIES` with Level 1's plan active | The tag among `dependents`; the `Section 1` dimension DELETED (in `dimensionsDeleted` unless Revit listed it as a dependent - say which), *"1 of its 2"*; the `South` string CUT, *"1 of its 3 ... 2 stay"*; each line naming its own view; `dimensionsUnread` empty. Write down `goesTotal` |
| **QT4** | `DELETE_ELEMENTS` on `UNIT-1` with `expect_from` naming the select that found it; read the count in Heron's *Delete N elements?* box and press **Cancel** (nothing deleted). Then press Delete on `UNIT-1` by hand, look at both views, and Undo | The box's N equals QT3's `goesTotal`. After the hand delete: the `Section 1` dimension gone, the `South` string still there with two references (A - B). Either different is a defect in the rule - open a row; the card is not proved |
| **QT5** | The same run as QT3 on Revit 2024 (a 64-bit id release), then QT4 there | The same answers; ids printed in full |
| ~~**QT6**~~ | **Version 4 (2026-12-01, row [5b-2061](../fragment-issues/row-5b-2061.md), issue [#1463](https://github.com/Ajmalpshaik/Heron-AI/issues/1463)) - why 78 rooms count 78 when Revit's delete takes 81.** Not on `dims-scratch`: on a scratch copy of Revit 2020's `rme_advanced_sample_project.rvt`, the model the 81 was seen on. (a) Select the model's Rooms; `REPORT_ELEMENT_DEPENDENCIES`. (b) `DELETE_ELEMENTS` on the same rooms with `expectedCount=0` - it refuses and names Revit's own count and every extra id, nothing deleted. (c) The same on ONE room alone, `expectedCount=0`. (d) Select the extra ids (a) to (c) named with `filter-elements-by-id` and write down what Revit calls each. Write every number down | **Diagnosis, not a pass:** say which held. `dependentsUnread` naming rooms - Revit would not give their list, and version 3 called them standalone; or `dependentsUnread` empty, every room `standalone` and `goesTotal` the room count - Revit's list holds nothing for any room. From (b) and (c): whether ONE room's delete takes extras too, or only the delete of all of them does. The answer goes in row 5b-2061 and settles what open question [Q-105](../open-questions/tier-3.md) is deciding about **RUN 2026-12-03 - DIAGNOSED (not a pass, as the row says), Revit 2020.** Owner's laptop, Heron session 17256, add-in 0.4.0.0, main 0e055742; scratch copy `P1102 MEP` (= the rme_advanced sample), CLI, every write rolled back (`--write`, no `--apply`), nothing deleted. (a) `filter-elements-by-category category=Rooms`: 78; `report-element-dependencies` v4: `dependentsUnread` 0, `standalone` 78, `goesTotal` 78, `dependents` 0, `undeletable` 0 (also `dimensionsRead` 1180, `dimensionsUnread` 30). **So the second case held: Revit's own dependent list holds nothing for any room.** (b) `delete-elements expectedCount=0` on the 78: refused, `deleted` 0, *"STOPPED BEFORE THE DELETE - NOTHING HAS BEEN DELETED. The yes named 0 element(s); Revit's own delete of the 78 asked for takes 81 - by category: Rooms 78, (no category) Element 3. 3 more than the 78 asked for would go: 580983, 580984, 580982 ... ask again, with expectedCount=81"*. (c) ONE room (573789 *CH/PH Stock 1*), `expectedCount=0`: refused, *"Revit's own delete of the 1 asked for takes 1 - by category: Rooms 1. 0 more"*. **So only the delete of ALL the rooms takes the 3 extras; one room's delete takes none.** (d) 580982, 580983, 580984: `filter-elements-by-id` names each *"(no category)"*; `describe-elements` puts all three in `noType` - Heron's read tools give no class or name for them (most likely a room-wide element Revit keeps while any room exists - not confirmed). Output: `%TEMP%\heron-work\session-1203\out\qt6a.txt`, `qt6b.txt`, `qt6c.txt`, `qt6d.txt`. For row 5b-2061 and Q-105: `delete-elements`' own count check (Revit's delete, rolled back) catches the 3; the dependency read cannot. |
| **QT7** | **The job methods' dry run of the delete (2026-12-03, open question [Q-105](../open-questions/tier-3.md) answered (a) by the owner; row [5b-2061](../fragment-issues/row-5b-2061.md)).** Every method that deletes - [`delete-by-id`](../../brain/skills/delete-by-id.yaml), [`builders-work-layout`](../../brain/skills/builders-work-layout.yaml), [`health-audit-cleanup`](../../brain/skills/health-audit-cleanup.yaml), [`replace-in-place-family`](../../brain/skills/replace-in-place-family.yaml), and the deletes in passing in `family-creation` and `structural-family-creation` - now tries `DELETE_ELEMENTS` first through `revit_change` with `dry_run=true`, asks the yes on that count, and sends the delete with `expectedCount=` it. On QT6's model (a scratch copy of Revit 2020's `rme_advanced_sample_project.rvt`), with Ask to Keep ON and Ask to Delete ON. (a) Select the model's Rooms with `filter-elements-by-category`; `DELETE_ELEMENTS` through `revit_change` with `dry_run=true` and `expect_from` naming that find. Count the rooms afterwards. (b) The find again; `DELETE_ELEMENTS` with `expectedCount=` (a)'s `deleted` count and the same `expect_from`; read N in Heron's *Delete N elements?* box and press **Don't delete**. (c) **Negative:** the find again; `DELETE_ELEMENTS` with `expectedCount=` (a)'s count less one. (d) **Negative, the chain:** straight after (a), with no find between, `DELETE_ELEMENTS` with `expect_from` naming the find and `expectedCount=` (a)'s count; press **Don't delete** at any box. (e) In a scratch family: [`delete-by-id`](../../brain/skills/delete-by-id.yaml) steps 1 to 5 on one void, **Don't delete** at the box. (f) (a) to (c) on Revit 2024 | (a) answers *DRY RUN ... rolled back*, its `deleted` count written down (81 on 2026-11-26) and `deletedByCategory` naming Rooms and anything else that goes; **no Keep or Discard box and no Delete box appears**; the rooms are all still there. (b) The box's N equals (a)'s count - the number the first yes would have named; Don't delete leaves every room. (c) Refused, `refusedWhy` naming both counts and every extra id; nothing deleted; no box. (d) Refused - what the add-in carries is the dry run's, not the find's - nothing sent to the model. (e) The dry run counts *"1 form(s) + their sketches"* with no box; the box's N is that count. A box on a dry run, a count in (b) different from (a)'s, or anything deleted in (a), (c) or (d) is a defect: open a row; the methods stay DRAFT |
