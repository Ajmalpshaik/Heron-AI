# Needs checking — Group TO

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group TO - input traps and a filled region type list from the title block session: LIST_FILLED_REGION_TYPES, EDIT_REVISION, EDIT_TEXT_VALUES, SET_FAMILY_FORMULA, DUPLICATE_TYPE, CREATE_TEXT_NOTE - PARTLY RUN ON REVIT 2024 (2026-12-20 to 2026-12-27)

**Tracked as GitHub issue [#2099](https://github.com/Ajmalpshaik/Heron-AI/issues/2099) since 2026-12-20** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Written back 2026-12-27, read on the card files - nothing was run in Revit.** Today:
`list-filled-region-types` DRAFT, version 1; `edit-revision` PROVEN, version 3; `edit-text-values` DRAFT,
version 13; `set-family-formula` DRAFT, version 6; `duplicate-type` DRAFT, version 3; `create-text-note`
DRAFT, version 3. Where this page gives a card named here another status or version, that was true when it
was written. No check is struck by this: a card's proof is one recorded run, and each row asks its own.

**Why:** rows [5b-2316](../fragment-issues/row-5b-2316.md) to [5b-2321](../fragment-issues/row-5b-2321.md), found by
Ajmal PS building a title block family on Revit 2024 on 2026-12-20. The session that wrote it had no Revit, and every C# change compiles on 2020-2027 only;
the parent ran it on Revit 2024 on the night of 2026-12-20 - see **Run 2026-12-20 night** at the end. Each card is DRAFT again where its C# moved
(D-30) - [`list-filled-region-types`](../../brain/fragments/list-filled-region-types/fragment.yaml) is new,
[`edit-text-values`](../../brain/fragments/edit-text-values/fragment.yaml) 12,
[`set-family-formula`](../../brain/fragments/set-family-formula/fragment.yaml) 5,
[`duplicate-type`](../../brain/fragments/duplicate-type/fragment.yaml) 3,
[`create-text-note`](../../brain/fragments/create-text-note/fragment.yaml) 3 - and
[`edit-revision`](../../brain/fragments/edit-revision/fragment.yaml) kept version 3 and PROVEN (contract only).

**Where:** Revit 2024 first, then 2020 (D-131). **Scratch files only, never a job family or model, each closed
without saving:** (A) a new family from *Generic Model.rft* - it carries a filled region type *Filled region 1*;
(B) a title block family from *A3 metric.rft*; (C) a new project from the metric template - it carries *Solid Black*
and its revisions can be added by hand, one issued and one not. Run from this branch's worktree, behind Revit's Keep
or Discard (D-246); roll back unless said.

| ID | Do this | Pass looks like |
|---|---|---|
| ~~**TO1**~~ | (A) `LIST_FILLED_REGION_TYPES`, typeName left out; then in (C), then typeName `Solid Black` in (C) | (A) lists *Filled region 1* with foreground, colour, `filled` and `used by 0 region(s)`; (C) lists *Solid Black* with `(solid fill)` and RGB 0-0-0; nothing changed in either |
| **TO1n** | **Negative:** (A) typeName `Solid Black` | Refused, naming *Filled region 1* as what the family holds; typeCount 0 |
| ~~**TO2**~~ | (C) `EDIT_REVISION` on one not-issued revision with only `revisionDate=15-Dec-2026`, the other seven values **left out** | Not refused as values the caller supplies; the date changes, every other column as it was; `changed` names the date only |
| **TO2n** | **Negative:** the same with `description=<blank>` | That one column written empty, the rest left alone |
| **TO3** | (B) `EDIT_TEXT_VALUES` field `Text`, mode `set`, `text=NEW WORDING`, `replacement` **left out**, on one text note | Not refused; the note reads *NEW WORDING*; also mode `prefix` with `replacement` left out |
| **TO3n** | **Negative:** mode `replace`, `text=DETAIL`, `replacement` left out; then `replacement=` typed empty, then `replacement=(nothing)` | The first two REFUSED, saying to type the replacement or write (nothing); NOTHING changed. The third deletes the matches |
| **TO4** | (A) `SET_FAMILY_FORMULA` on a family parameter in a family with **no type** | Refused with the new words: run SET_FAMILY_TYPE_VALUES with `typeName=<a name>` and one value row such as `Width=600`; nothing changed. Then do exactly that, and the formula goes in |
| **TO5** | (A) `DUPLICATE_TYPE typeName="Solid Black"` newTypeName `Solid Black` | Refused, listing *Filled region 1* (kinds with their types, as the document holds them); **then** `typeName="Filled region 1"` newTypeName `Solid Black` makes the type. Also `typeName="Filled region: Solid Black"` lists that family's types |
| **TO6** | (A) in the *Ref. Level* plan, and (B) in a **title block family** (the sheet view it opens in), `CREATE_TEXT_NOTE at="1000,500"` | Placed at 1000,500 mm, z 0; the same with `"1000,500,0"` reads back at the same place |
| **TO6n** | **Negative:** a section view (and a detail view cut from a section) with `at="1000,500"`; and `at="1000"`; and `at="1000mm,500"` | Each refused: the first saying the third number is the height there, the others naming the count or the bad number; no note made |
| **TO7** | **Revit 2020** (D-131) | TO1 to TO6 answer the same |

## Run 2026-12-20 night - Revit 2024 (build 24.3.60.12, session 4012, add-in 0.5.0.0), parent session

Cards from this branch at 596a15039. Files: *GM Scratch* (Metric Generic Model, holds NO filled region type) and *TB Scratch A3* (title block, holds "Filled region 1" and "TP Blue"), text note id 2637 "NTS". Every run was a dry run (rolled back). Raw answers: `%TEMP%\heron-work\tests-1220\to*.txt`. **No row above is struck out:** a row stays open until it reads PASS here for every leg, and PART, FAIL and NOT RUN rows stay open.

| Row | Result | What came back |
|---|---|---|
| TO1 | PASS | GM: 0 types, "holds NO filled region type ... COPY_FILLED_REGION_TYPE brings one in". TB: 2 listed, e.g. "Filled region 1" / foreground "Diagonal crosshatch" / RGB 0-0-0 / background none / masking / used by 0 region(s). The project leg (C) was not run |
| TO1n | PASS | TB: 'No filled region type is called "Solid Black" ... It holds: "Filled region 1", "TP Blue". NOTHING was changed', typeCount 0 |
| TO2, TO2n | NOT RUN | no scratch project with revisions tonight |
| TO3 | PASS | mode set, replacement left out: changed [2637]; mode prefix, replacement left out: changed [2637] |
| TO3n | FAIL (second half) | replace, replacement left out: refused, changed 0 - PASS. replace with `--set "replacement="` typed empty: ALSO refused (replacementLeftOut true): the binder reads an empty value of an optional need as left out (row 5b-1320), so "type it empty to delete" cannot be said. **Fix after the run:** the delete is now written `replacement=(nothing)`, the refusal says so (version 12, not re-run) |
| TO4 | PASS | no type: refused with the new words; SET_FAMILY_TYPE_VALUES typeName=Standard values Show_Note=1 kept, then formula "1 < 2" kept, reads Yes |
| TO5 | PART | "Filled region 1" -> "Solid Black" made (id 2638). Unknown "Solid Black": refused and listed kinds, but cut after 12 kinds before Filled Region; and said "No type in this project" inside a family. **Fix after the run:** kinds sharing a word with the name come first, the first 12 carry names, every other kind is still named (up to 80), and a family says "this family" (not re-run) |
| TO6 | PART | at="1000,500": GM FloorPlan created id 2917, TB Sheet created id 2642. The answer did not print the placed point. **Fix after the run:** noteFormatting now ends "placed at x .., y .., z .. mm" read back from the note (not re-run) |
| TO6n | PASS (2 of 3) | "1000": refused; "1000mm,500": refused. The section-view leg was not run (no section in the scratch files) |
| TO7 | NOT RUN | Revit 2020 not available |

### Re-run of the three fixes - fc3fe7b6d, Revit 2024, session 4012 (dry, rolled back, TB Scratch A3)

Raw: `to3n-r2.txt`, `to5-r2.txt`, `to6-r2.txt` in the same folder.

| Row | Result | What came back |
|---|---|---|
| TO3n (replace, `replacement=(nothing)`) | PASS | text=NTS -> changed [2637], refused null |
| TO5 | PART | typeName "Solid Black": "No type in this family is called 'Solid Black'..." - the family wording is right; the kind list now reaches 'Filled region' (2) but names only its count, not its types, because "Solid Black" shares no word with it. The row wants "Filled region 1" named: kind named, its types not. **Fix after this re-run:** every kind with 3 types or fewer is listed with its type names (not re-run) |
| TO6 (sheet leg) | PASS | at="1000,500" and "1000,500,0" on the Sheet both answer "placed at x 1000, y 500, z 0 mm". The plan leg was placed earlier, before the point was printed - not re-read |

### TO5 re-run - 3701d524d, Revit 2024, session 4012 (dry, rolled back)

| Row | Result | What came back |
|---|---|---|
| TO5 | PASS | unknown "Solid Black" now lists 'Filled region' (2: 'Filled region 1', 'TP Blue') and says "this family". The earlier PART (kind named, its types not) is closed by this run |

**Still owed:** TO2, TO2n (a project with revisions), TO6 in a plan, the TO6n section leg, TO1's project leg, TO7 on Revit 2020.

## Run 2026-12-21 - Revit 2024 build 24.3.60.12, session 49052, add-in 0.5.0.0 (file b2caea9084635fc8), cards from main `dbff9e337`, scratch project `%TEMP%\heron-work\tests-1220\Scratch Project.rvt` (Systems-Default_Metric), never saved. Every test leg rolled back; setup kept in the scratch only.

| Row | Result | What came back |
|---|---|---|
| TO1 (project leg C) | PASS | 9 types listed, "Solid Black" foreground "<Solid fill>" (solid fill) RGB 0-0-0, used by 0; typeName `Solid Black` lists that one; nothing changed |
| TO2 | PASS | revision Seq. 3 (not issued), only `revisionDate=15-Dec-2026`: changed "date '05-Dec-2026' -> '15-Dec-2026'", every other column read back as before |
| TO2n | PASS | `description=<blank>`: description -> (blank), the rest left alone. Note: `description=` typed empty arrives as left out (as TO3n), and `description=(nothing)` writes the literal text "(nothing)" - EDIT_TEXT_VALUES uses (nothing) to mean delete, so the two cards use different empty words |
| TO6 (plan) | PASS (project plan) | `at="1000,500"` in plan "1 - Mech": "placed at x 1000, y 500, z 0 mm". The family Ref. Level leg was not re-read |
| TO6n (section leg) | PASS | "Section 1", `at="1000,500"`: refused "in a Section view the third number is the height the note sits at"; `at="1000,500,3000"` placed, read back x 1000, y 500, z 3000. The detail-from-section leg was not run |

**Still owed:** TO6n detail-view leg, TO7 on Revit 2020.

### Run on Revit 2024, 2026-12-27

Cards from main `dba1e2284`, on a new scratch model that was not saved as proof of anything; not workshared. Run by the session that had Revit open and
reported to the one that wrote this page, which had none. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| TO1 | **PASS** in a project; the family half passed on 2026-12-20, above | - |
| TO2 | **PASS** in a project | - |
| TO5 | **Part, PASS** in a project | `Filled region: Solid Black`, the family and the type together |

Nothing here signs or promotes anything.
