# Needs checking — Group TO

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group TO - input traps and a filled region type list from the title block session: LIST_FILLED_REGION_TYPES, EDIT_REVISION, EDIT_TEXT_VALUES, SET_FAMILY_FORMULA, DUPLICATE_TYPE, CREATE_TEXT_NOTE - BUILT, NOT RUN IN REVIT (2026-12-20)

**Tracked as GitHub issue [#2099](https://github.com/Ajmalpshaik/Heron-AI/issues/2099) since 2026-12-20** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** rows [5b-2316](../fragment-issues/row-5b-2316.md) to [5b-2321](../fragment-issues/row-5b-2321.md), found by
Ajmal PS building a title block family on Revit 2024 on 2026-12-20. Nothing here was run in Revit: the session that
wrote it had no Revit, and every C# change compiles on 2020-2027 only. Each card is DRAFT again where its C# moved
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
| **TO1** | (A) `LIST_FILLED_REGION_TYPES`, typeName left out; then in (C), then typeName `Solid Black` in (C) | (A) lists *Filled region 1* with foreground, colour, `filled` and `used by 0 region(s)`; (C) lists *Solid Black* with `(solid fill)` and RGB 0-0-0; nothing changed in either |
| **TO1n** | **Negative:** (A) typeName `Solid Black` | Refused, naming *Filled region 1* as what the family holds; typeCount 0 |
| **TO2** | (C) `EDIT_REVISION` on one not-issued revision with only `revisionDate=15-Dec-2026`, the other seven values **left out** | Not refused as values the caller supplies; the date changes, every other column as it was; `changed` names the date only |
| **TO2n** | **Negative:** the same with `description=<blank>` | That one column written empty, the rest left alone |
| **TO3** | (B) `EDIT_TEXT_VALUES` field `Text`, mode `set`, `text=NEW WORDING`, `replacement` **left out**, on one text note | Not refused; the note reads *NEW WORDING*; also mode `prefix` with `replacement` left out |
| **TO3n** | **Negative:** mode `replace`, `text=DETAIL`, `replacement` left out; then `replacement=` typed empty | The first REFUSED, saying to type the replacement or type it empty; NOTHING changed. The second deletes the matches as before |
| **TO4** | (A) `SET_FAMILY_FORMULA` on a family parameter in a family with **no type** | Refused with the new words: run SET_FAMILY_TYPE_VALUES with `typeName=<a name>` and one value row such as `Width=600`; nothing changed. Then do exactly that, and the formula goes in |
| **TO5** | (A) `DUPLICATE_TYPE typeName="Solid Black"` newTypeName `Solid Black` | Refused, listing *Filled region 1* (kinds with their types, as the document holds them); **then** `typeName="Filled region 1"` newTypeName `Solid Black` makes the type. Also `typeName="Filled region: Solid Black"` lists that family's types |
| **TO6** | (A) in the *Ref. Level* plan, and (B) in a **title block family** (the sheet view it opens in), `CREATE_TEXT_NOTE at="1000,500"` | Placed at 1000,500 mm, z 0; the same with `"1000,500,0"` reads back at the same place |
| **TO6n** | **Negative:** a section view (and a detail view cut from a section) with `at="1000,500"`; and `at="1000"`; and `at="1000mm,500"` | Each refused: the first saying the third number is the height there, the others naming the count or the bad number; no note made |
| **TO7** | **Revit 2020** (D-131) | TO1 to TO6 answer the same |
