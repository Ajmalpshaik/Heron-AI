# Needs checking — Group QV

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in this
> file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back into the
> register for every tool that reads the register.

## Group QV - a delete whose count is not the one the yes named stops before anything goes: `DELETE_ELEMENTS` version 4 - DRAFT until proved (2026-11-26)

**Tracked as GitHub issue [#898](https://github.com/Ajmalpshaik/Heron-AI/issues/898) since 2026-11-26** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Written back 2026-12-27, read on the card files - nothing was run in Revit.** Today: `delete-elements`
DRAFT, version 9; `report-element-dependencies` PROVEN, version 4. Where this page gives a card named here
another status or version, that was true when it was written. No check is struck by this: a card's proof is
one recorded run, and each row asks its own.

**LOCAL work - it needs Revit on the owner's PC.** A cloud session cannot run any of it.

**Why:** [row 5b-1990](../fragment-issues/row-5b-1990.md), issue
[#1278](https://github.com/Ajmalpshaik/Heron-AI/issues/1278), owed part (2). On 2026-11-23, Revit 2020, a real job,
the method [`replace-in-place-family`](../../brain/skills/replace-in-place-family.yaml) asked the owner's yes for
36 elements and Revit's delete took 62; the method compared `deleted` only AFTER the delete.
**[`DELETE_ELEMENTS`](../../brain/fragments/delete-elements/fragment.yaml) version 4** takes the count the yes
named as `expectedCount` - [`REPORT_ELEMENT_DEPENDENCIES`](../../brain/fragments/report-element-dependencies/fragment.yaml)
version 2 gives it as `goesTotal` - deletes the whole request inside one SubTransaction, rolls it back, and
deletes NOTHING when Revit's own count differs, answering with Revit's list by category. Left out, the delete runs
as version 3. Its C# changed, so it is **DRAFT** until this group runs and Ajmal PS signs (D-30). The version 3
proof stays on the card as the record. **The dimensions themselves** - which a delete takes and which it cuts -
are [Group QT](group-qt.md)'s, for `REPORT_ELEMENT_DEPENDENCIES` version 2; run QT first, on the same model.

**Version 4 was not run before 2026-11-26** (that day's run on rooms is under Results). Compiled for Revit 2020 to 2027 (`tools/check-fragments-compile.py`, the owner's
laptop, 2026-11-26). **Not known, and what QV2 settles:** whether Heron's own Delete box and its Keep or Discard
box stay away when the call stops - nothing is deleted, so neither should appear.

**Version 5 (2026-11-26) - the stop is a refusal now, and every row below is owed on it.** On version 4 the stop
was THROWN, so a negative came back `fragment_threw` and could not sign the card
([row 5b-2060](../fragment-issues/row-5b-2060.md), issue [#1462](https://github.com/Ajmalpshaik/Heron-AI/issues/1462)).
[`DELETE_ELEMENTS`](../../brain/fragments/delete-elements/fragment.yaml) version 5 (DRAFT) gives the same words in a
new output **`refusedWhy`**, every id asked for in `refused`, and `deleted` empty - nothing deleted. Read QV2, QV3 and
QV3b's *"The call answers STOPPED BEFORE THE DELETE"* as **`refusedWhy` says it, never `fragment_threw`**, and write
down the reply's `outcome:` line - it should read refused. The same holds when the trial cannot start. Compiled for
Revit 2020 to 2027 (`tools/check-fragments-compile.py`, 2026-11-26); never run in Revit. **The re-run:** the proof job
`tools/jobs/qv-delete-elements-v4-on-mep-revit2020-2026-11-26.yaml` (on PR #1450's branch until it merges), on the
same scratch copy's 78 rooms, with `expectedCount` **81** for the positive (Revit's own count) and **80** for the
negative - **change the job's `set` from 78 to 81 and its `negative-set` from 77 to 80 first**: as written it
names 78, which version 5 now refuses, so its positive would have nothing to show. Then 82 and 0 by hand. **The
Keep or Discard box:** a DRAFT's one run in a chat is asked whatever it counted (D-119), so it may still appear
after a refusal - write down whether it did, and what its count said. Why Revit's count is 81 and the dependency report's 78 is row 5b-2061, a separate
fix.

**The model: a scratch copy, never the working model** - a sample project saved as
`%TEMP%\heron-work\qv\qv.rvt`, Revit 2020 first. On Level 1's floor plan, two loadable boxes A and B (any
Generic Model or Mechanical Equipment family), one tag on A, and one dimension A to B. **Ask to Delete** on in
Settings. Every run that keeps a change is Undone after.

**Matched to the recorded proofs, 2026-12-03 (session R8, a cloud session with no Revit; issue #898).** `delete-elements` is PROVEN at version 5, signed 2026-11-26 on the 78 rooms of `on-mep` (the group's own note says what that left owed). Nothing is struck: the signed run is a rooms case, not the A-tag-dimension rig these items name. QV1 and QV6 use `report-element-dependencies`, which moved on to version 4 (DRAFT) and are re-run on it.

| ID | Do this | Pass looks like |
|---|---|---|
| **QV1** | *Positive - the count met.* `REPORT_ELEMENT_DEPENDENCIES` on A, then `DELETE_ELEMENTS` on A with `expectedCount=` its `goesTotal`, Keep | `countChecked` says Revit's trial took that count before anything was deleted; `deleted` and `deletedWhat` hold A, its tag and the dimension, and nothing else; Revit's Delete box showed the same count. Undo puts all of it back in one step **Proof read 2026-12-03 (R8, a cloud session, no Revit) - RE-RUN ON VERSION 4 of `report-element-dependencies`.** `delete-elements` is PROVEN at version 5 (signed 2026-11-26, Revit 2020, on-mep, the 78 rooms): `expectedCount=81` deleted 81; `expectedCount=80` deleted 0 and came back through `refused`, not thrown. `report-element-dependencies`, which gives `goesTotal`, moved on from version 2 to version 4 (2026-12-01, row 5b-2061: Revit's silence is not "standalone") and is DRAFT. The version 5 positive ran on rooms with no tag or dimension, so this item's A-tag-dimension case, the Delete box showing the same count and the one-step Undo have not run. |
| **QV2** | *Negative - a count that differs stops it.* The same with `expectedCount=` one LESS | The call answers `STOPPED BEFORE THE DELETE - NOTHING HAS BEEN DELETED`, both numbers, Revit's list by category and every id beyond A. **No Delete box and no Keep or Discard box.** A, its tag and the dimension are all still there - the model's element count unchanged. Then the same call with `expectedCount=` the count it named deletes, as QV1. Undo **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** `delete-elements` is PROVEN at version 5 (signed 2026-11-26, Revit 2020, on-mep, the 78 rooms): `expectedCount=81` deleted 81; `expectedCount=80` deleted 0 and came back through `refused`, not thrown. The negative here is the same stop on rooms (80 against Revit's 81); on A with its tag and dimension, with no Delete box and no Keep or Discard box, and the second call with the named count, it has not run. |
| **QV3** | *Negative - more than Revit takes.* `expectedCount=` one MORE than QV1's | Stopped the same way, nothing deleted - a count that is too high is as wrong as one too low **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** `delete-elements` is PROVEN at version 5 (signed 2026-11-26, Revit 2020, on-mep, the 78 rooms): `expectedCount=81` deleted 81; `expectedCount=80` deleted 0 and came back through `refused`, not thrown. A count one MORE than Revit's was not run on version 5. |
| **QV3b** | *Negative - a 0 is a count.* `expectedCount=0` on A | Stopped the same way, nothing deleted: a yes that named nothing never lets a delete through. Only a count left out skips the check **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** `delete-elements` is PROVEN at version 5 (signed 2026-11-26, Revit 2020, on-mep, the 78 rooms): `expectedCount=81` deleted 81; `expectedCount=80` deleted 0 and came back through `refused`, not thrown. `expectedCount=0` ran on version 4 (stopped, but thrown); not on version 5. |
| **QV4** | *Regression - no count given.* `DELETE_ELEMENTS` on A with `expectedCount` left out, Keep | `countChecked` empty; `deleted`, `deletedWhat` and `deletedByCategory` the same as QV1's - version 3's delete, unchanged. Undo **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** `delete-elements` is PROVEN at version 5 (signed 2026-11-26, Revit 2020, on-mep, the 78 rooms): `expectedCount=81` deleted 81; `expectedCount=80` deleted 0 and came back through `refused`, not thrown. The regression with `expectedCount` left out has not run on version 5. |
| **QV5** | *Two asked, one taking the other.* A wall with a door hosted in it; both handed in, `expectedCount=` the wall + the door + the door's tag | The trial counts the door once (it went with the wall, so its own delete takes nothing more), the count is met and the delete runs. **Write down** what `refused` says about the door, and whether the call failed on it: the real delete reads each element asked for after the one before it went, as version 3 did, and this is the first check that hands it an element already gone. Undo **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** Never run on any version. |
| **QV6** | *The method.* [`replace-in-place-family`](../../brain/skills/replace-in-place-family.yaml) step 10 walked on an in-place unit with a tag and two dimensions to it (Group QT's model will do) | The yes question names the count a dry run of `DELETE_ELEMENTS` gave - Stage 10 item 2, since open question [Q-105](../open-questions/tier-3.md) was answered (a) on 2026-12-03; it named `goesTotal` before - every dimension deleted and every one cut with its view; `DELETE_ELEMENTS` is sent with that `expectedCount`. Given a wrong count on purpose, the chat names Revit's list and asks again - it never leaves `expectedCount` out to get past the stop **Proof read 2026-12-03 (R8, a cloud session, no Revit) - RE-RUN ON NEW VERSIONS.** `report-element-dependencies`, which gives `goesTotal`, moved on from version 2 to version 4 (2026-12-01, row 5b-2061: Revit's silence is not "standalone") and is DRAFT. `delete-elements` is at version 5. Never run on either. |
| **QV7** | QV1, QV2 and QV4 on **Revit 2024** and **2027** | The same answers. 2024 is the first release of 64-bit element ids; 2027 runs on .NET 10 **Proof read 2026-12-03 (R8, a cloud session, no Revit) - still owed.** Revit 2024 and 2027 have not been asked; the version 5 proof is Revit 2020. |
| **QV8** | *Version 6 - a refused id says why* ([row 5b-2140](../fragment-issues/row-5b-2140.md), issue [#1685](https://github.com/Ajmalpshaik/Heron-AI/issues/1685)). Positive: a scratch family from Metric Window.rft - the template's Height dimension (id 146 there) and one plain reference plane handed to `DELETE_ELEMENTS` together, `expectedCount` left out. Negative: two plain reference planes, nothing refused. Revit 2024 first - where it was seen - then 2020 | Positive: the reference plane goes; 146 is in `refused` and `refusedWhy` reads *"Revit would not delete 1 of the 2 asked for - each id with what Revit said: 146: ..."* with Revit's own message - **write that message down word for word**. The dimension is still in the family. Negative: both deleted, `refused` empty and `refusedWhy` EMPTY. **Added 2026-12-03 (session F6, a cloud session, no Revit) - never run.** `delete-elements` version 6 is DRAFT: its C# moved, so the version 5 proof no longer covers it and QV1 to QV7 are read on version 6. |
| **QV9** | *Version 7 - one that went with an earlier one is not refused* ([row 5b-2263](../fragment-issues/row-5b-2263.md)). Positive: a scratch project from the metric MEP template, Revit 2024 - `FIND_PURGEABLE_ELEMENTS` with every category, then `DELETE_ELEMENTS` with `expect_from=find-purgeable-elements` and `expectedCount=` its dry run's count (a family and its own types are both on that list). Negative: two plain reference planes in a scratch family, neither taking the other. Then 2020 | Positive: the count met; `refused` holds only what Revit really would not delete - none of them *"Element elementId not found"*; `alreadyWent` holds the types that went with their family, each also in `deleted`; `deletedByCategory` ends *"N of those asked for had already gone with one asked for before them in this same delete - deleted, not refused"*. On 2026-12-18 version 6 gave 47 such ids as refused. Negative: both deleted, `alreadyWent` 0 item(s) and no such sentence. Ctrl+Z after. **Added 2026-12-18 (no Revit run) - never run.** `delete-elements` version 7 is DRAFT: its C# moved, so the version 6 proof no longer covers it. Also answers QV5's question on a family and its types. |

**Signing, once QV1 to QV6 pass:** the card's proof is written by `tools/batch-prove.py` with the owner, and
`heron-status` set to PROVEN in the same change - never by a session, and never on a working model.

### Results, 2026-11-26 - Revit 2020, session 27788, add-in 0.3.0.0 (file `df0d401c52ca05f4`), card version 4 from main

**Model:** *on-mep* - a scratch copy of Revit 2020's `rme_advanced_sample_project.rvt` in `%TEMP%\heron-work\on`,
not this group's `qv.rvt` rig (no boxes, tag or dimension): its **78 Rooms** were the target, because Group ON needed
them gone. Every run rolled back. `REPORT_ELEMENT_DEPENDENCIES` on the 78: `goesTotal` **78**, all standalone.

| Row | Result |
|---|---|
| QV1, run 2026-11-26, on rooms | **PASS in shape** - `expectedCount=81` (Revit's real count): `countChecked` *"Revit's own trial of this delete takes 81 element(s) - the count the yes named - checked before anything was deleted."*, `deleted` 81, *"Asked for 78: Rooms 78. Also went 3: (no category) Element 3."* No tag or dimension here, so not the row's A-tag-dimension case. |
| QV2, run 2026-11-26, on rooms | **FAILED in shape** - `expectedCount=80`: the right words and outcome - *"STOPPED BEFORE THE DELETE - NOTHING HAS BEEN DELETED ... takes 81 - by category: Rooms 78, (no category) Element 3. 3 more than the 78 asked for would go: 580983, 580984, 580982"* - but as **`fragment_threw`**, not a refusal; a thrown negative cannot sign the card. Row [5b-2060](../fragment-issues/row-5b-2060.md), issue [#1462](https://github.com/Ajmalpshaik/Heron-AI/issues/1462). Ask to Delete was OFF in this Revit, so no box was expected either way. |
| QV3b, run 2026-11-26 | Same as QV2 - `expectedCount=0`: stopped, nothing deleted, **thrown**. |
| Count from the yes | **`REPORT_ELEMENT_DEPENDENCIES` said 78; Revit's delete takes 81** - three elements with no category (580982-580984) are not in `goesTotal`, so the method's yes would name 78 and the delete would stop every time. Row [5b-2061](../fragment-issues/row-5b-2061.md), issue [#1463](https://github.com/Ajmalpshaik/Heron-AI/issues/1463) - Group QT's question. |
| QV3, QV4, QV5, QV6, QV7 | **NOT RUN.** |

Proof job [`qv-delete-elements-v4-on-mep-...`](../../tools/jobs/qv-delete-elements-v4-on-mep-revit2020-2026-11-26.yaml) came
back **DID NOT RUN** (its positive used 78, the dependency count, and the stop threw). Re-run it with 81 once row
5b-2060 is fixed.

**Version 5 run and signed, 2026-11-26 - Revit 2020, session 27788, add-in file `df0d401c52ca05f4`:** this pull request's
head `021fd164d`, on *on-mep* (a scratch copy of Revit 2020's `rme_advanced_sample_project.rvt`, `%TEMP%\heron-work\on`),
its 78 Rooms (Revit's delete takes 81 - the rooms and 3 no-category elements), rolled back. Proof job
[`qv-delete-elements-v5-on-mep-...`](../../tools/jobs/qv-delete-elements-v5-on-mep-revit2020-2026-11-26.yaml): **PASS** -
`expectedCount=81`: `deleted` 81, nothing refused; `expectedCount=80`: `deleted` 0, the stop returned through `refused`,
**not thrown**. **Signed by Ajmal PS** (his typed word in chat, "Yes, sign it"; signature put on by the session),
card PROVEN. Still owed: the A-tag-dimension rig of QV1/QV2 itself, QV3 to QV7.

### Results, 2026-12-19 - Revit 2024 build 24.3.60.12, session 48708, add-in 0.5.0.0 (deployed 2026-12-04 - older than the add-in C# on main; see below), scratch disk copies under %TEMP%\heron-work only, every run rolled back unless said

| Row | Result |
|---|---|
| QV9 | **Positive PASS** - *Heron QV Purge* (scratch copy of a metric MEP template project): FIND_PURGEABLE_ELEMENTS lists 260; with `expectedCount` 260 the delete STOPPED - *"Revit's own delete of the 260 asked for takes 2240"*, nothing deleted. With 2240: `countChecked` met, `deleted` 2240, `refused` 0 (no *"Element elementId not found"*), and *"47 of those asked for had already gone with one asked for before them in this same delete - deleted, not refused; their ids are in alreadyWent"* - the 47 that version 6 refused. Negative (QV2 shape, `expectedCount` 2239): stopped, nothing deleted. Rolled back. **Not the row's own negative:** a family document's purgeables (*Heron QV Planes*, a copy of SY Line Host) gave `alreadyWent` 0 and no such sentence, but Revit refused 17 of 21 with *"ElementId cannot be deleted"* - not explained; the two-reference-plane negative was NOT RUN |

Not signed: this page says the owner signs with batch-prove, never a session. The draft is local (gitignored) - `python brain/heron_validate.py review delete-elements`.

### Results, 2026-12-19 (afternoon) - Revit 2024 build 24.3.60.12, session 52332, add-in 0.5.0.0, `heron_bridge_client.py validate --write`, rolled back, on Ajmal PS's typed yes

| Row | Result |
|---|---|
| QV9 | **Negative PASS** - two plain reference planes made for it (`CREATE_REFERENCE_PLANES`, *QV Neg A* / *QV Neg B*, ids 7233 and 7234) in `%TEMP%\heron-work\sy\SY Elbow Jam 0013.rfa`, a scratch copy: `DELETE_ELEMENTS` with `expectedCount` 2 - *"Revit's own trial of this delete takes 2 element(s) - the count the yes named"*, `deleted` [7233, 7234], `refused` 0, `alreadyWent` 0, and `deletedByCategory` *"2 deleted. Asked for 2: Reference Planes 2. Nothing else went."* - no *"had already gone"* sentence. Its negative (`expectedCount` 1): stopped, `deleted` 0. Rolled back - 1,829 elements before each run. Record `%TEMP%\heron-work\qv\qv9-neg-planes-2.json`. With the morning's positive (above), QV9 has run both halves on Revit 2024; its 2020 leg is NOT RUN |

Not signed: this page says the owner signs, never a session - `python brain/heron_validate.py review delete-elements`, then `accept --by "Ajmal PS"` if he agrees. The morning's 17-of-21 *"ElementId cannot be deleted"* in a family's purgeables stays unexplained.

### QV9, Revit 2020 leg, and signing, 2026-12-19 night - Revit 2020 build 20191106_1200(x64), session 4164, add-in 0.5.0.0

| Row | Result |
|---|---|
| QV9 (2020) | **PASS** - two scratch planes (*QV Neg A* / *QV Neg B*, ids 11587 and 11588, made by `CREATE_REFERENCE_PLANES`) in *SY4 pt-ahu 2020*: `expectedCount` 2 deleted exactly those two, refused 0; `expectedCount` 1 refused, deleted 0. Rolled back |

FIND_PURGEABLE_ELEMENTS found 0 in that family on Revit 2020, so the morning's 17-of-21 could not be re-run there. Read again from its record: Revit itself refused the 17 (*"ElementId cannot be deleted"*) and the card listed every id with that reason in `refusedWhy`, as version 6 says - a question about what the purge list offers in a family, not about this delete.

**DELETE_ELEMENTS signed PROVEN by Ajmal PS** (typed *"Yes, sign it"*): main proof QV9 on Revit 2024, a Revit 2020 entry - PR #2062.
