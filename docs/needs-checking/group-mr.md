# Needs checking — Group MR

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group MR - renaming views on as-built sheets: a placed floor plan `FIND_VIEWS` could not find, and a done rename `EDIT_TEXT_VALUES` called unverified - `FIND_VIEWS` v3, `EDIT_TEXT_VALUES` v9, `RENUMBER_SEQUENTIAL` v3, and quoted values keep their spaces (2026-11-07)

**Tracked as GitHub issue [#987](https://github.com/Ajmalpshaik/Heron-AI/issues/987) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

On 2026-11-07, on `4355-BHVD-3D-60A10-BL007A` in Revit 2020, the owner renamed views on as-built sheets. Every
rename landed and was read back, but two tools misreported. `FIND_VIEWS` found 0 for a floor plan that was on a
sheet ([row 5b-1474](../fragment-issues/section-5b-rows-1451-1475.md)), and `EDIT_TEXT_VALUES` answered `changed 0`,
`unverified 4` for four views it had renamed correctly ([row 5b-1475](../fragment-issues/section-5b-rows-1451-1475.md)).
Both were PROVEN and are DRAFT, version raised, until this group proves them. **Never run on the job model** -
a saved test copy only.

| What | Where | What changed |
|---|---|---|
| `FIND_VIEWS` v3 (READ) | [`brain/fragments/find-views`](../../brain/fragments/find-views/fragment.yaml) | `viewType` read the Project Browser's way - spaces, hyphens, capitals and plurals ignored, "3D View", "Reflected Ceiling Plan", "Structural Plan", "Drafting View" mapped; "", "any", "all" every type; anything else refused. `skippedOtherType`, and a finding on every call naming how many views were passed over and why; an empty answer names the views whose name matched and why each was passed over |
| `EDIT_TEXT_VALUES` v9 (MODIFY) | [`brain/fragments/edit-text-values`](../../brain/fragments/edit-text-values/fragment.yaml) | For field Name, the new name trimmed before it is planned, checked for a clash, written and read back - Revit keeps no space at either end of a name. `nameNote` counts the names that lost one. Parameters compared exactly, as before |
| `RENUMBER_SEQUENTIAL` v3 (MODIFY) | [`brain/fragments/renumber-sequential`](../../brain/fragments/renumber-sequential/fragment.yaml) | Optional `width`: the number zero-padded, never cut; left out, the bare number as v2. Fixed on the owner's word the same day, row 5b-215's first repair; was PROVEN at v2 |

**What is done and what is not.** All three cards compile for all eight releases, 2020 to 2027
(`tools/check-fragments-compile.py`, 2026-11-07, a Linux container). All three cards' purpose and utterances are their old ones word for word, the new rules written as comments, because a purpose paragraph moved routing on the model backend; `check-routing` (model) prints the same as on main and a 22-sentence lexical `score-routing` set changes 0 answers. **None of the three has met a Revit model at its new version.** **Not settled by reading:** that Revit 2020 to 2027 all keep a view name without its
edge spaces. The field run says Revit 2020 does - the four names read back without the space - and MR4 checks it.

| # | Run | Look for |
|---|---|---|
| **MR0** | *Open.* Revit 2020 (where it was found), then once on 2024. A **saved test copy** shaped like `4355-BHVD-3D-60A10-BL007A` - never the job model. Changes on at the ribbon | The title bar names the copy **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** Setup, nothing to match. No recorded run used a copy shaped like the job model; the proofs ran on RenameProof-rme (Revit 2020) and Night Rig 1124 (Revit 2024). |
| **MR1** | *Arrange, and KEEP it.* A floor plan "PLAN TEST (Battery Room)", Duplicate as Dependent on it so the copy is "PLAN TEST (Battery Room) Copy 1", the copy placed on a sheet; a section "SECTION TEST"; four section views "Warehouse - HVAC Air ducts Sections-1" to "-4"; a view "X - Plan A" and a view "Plan A"; one wall with Comments "Warehouse - A" | All in the Project Browser; the copy shows its sheet number **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** Setup, nothing to match. The 2026-11-08 runs below were on a Revit 2020 sample copy, not this arrangement. |
| **MR2** | *FIND_VIEWS - D-30 pair, NEGATIVE FIRST.* Negative: viewType "Floor Plan", nameContains "SECTION TEST"; then viewType "Flor Plan". Positive: viewType "Floor Plan", nameContains "(Battery Room) Copy 1"; then viewType "any", nameContains "Battery Room" | Negative: 0, `skippedOtherType` at least 1, the section named *"a Section, and FloorPlan was asked"*; the misspelling REFUSED, NOTHING WAS RETURNED. Positive: the dependent copy returned, its id in `onSheets`; with "any", both plans. Every answer carries *"Read viewType as ...; passed over ..."*. **Row 5b-1474's case** - version 2 found 0 both ways **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** Half answered. `find-views` v3 is PROVEN (2026-11-08, Ajmal PS, RenameProof-rme, Revit 2020): the section *Section 18* asked as `viewType=Floor Plan` gave 0, named *a Section, and FloorPlan was asked*; asked as Section it gave 1, `onSheets 1`. Not run: the misspelt *Flor Plan* refused, the dependent copy *Copy 1* (row 5b-1474's own case), `viewType any`. |
| **MR3** | *FIND_VIEWS spellings.* viewType "floor plans", "FLOOR-PLAN", "FloorPlan", "3D View", "Reflected Ceiling Plan" | The first three the same views; the last two the 3D views and ceiling plans, as the browser's branches **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** No spelling other than *Section* and *Floor Plan* was run in a recorded proof. |
| **MR4** | *EDIT_TEXT_VALUES - D-30 pair, through Keep or Discard.* Positive: the four "Warehouse - ..." sections, field Name, mode replace, text "Warehouse - ", replacement empty, through `revit_change` - once typed bare (`text=Warehouse - `, the space stripped, row 5b-215) and once quoted (`text="Warehouse - "`, the space kept since 2026-11-07). Negative: the wall, field Comments, mode replace, text "Warehouse -", replacement empty | Positive: `changed` 4, `unverified` 0, the names read back "HVAC Air ducts Sections-1" to "-4", `nameNote` naming 4 for the bare run; the quoted run the same with NO `nameNote` - nothing to trim. **Row 5b-1475's case** - version 8 said changed 0, unverified 4. Negative: changed 1, Comments read back " A" with its space, no `nameNote` **Proof read 2026-12-03 (D4, a cloud session, no Revit) - RE-RUN ON VERSION 10.** The group names version 9. `edit-text-values` is now version 10 and PROVEN (2026-11-24, Ajmal PS, Night Rig 1124, Revit 2024, rolled back): Levels renamed with mode prefix, `changed 2`; negative text *ZZZNOTHINGHERE*, `changed 0`. Version 9's own proof (2026-11-08, RenameProof-rme, Revit 2020): section *Section 18* renamed by replace, `changed 1`, `unverified 0`. Neither renamed four views from a text ending in a space, so the edge-space trim and `nameNote` have no recorded run, and no wall Comments run. Run this item on version 10. |
| **MR5** | *EDIT_TEXT_VALUES clash on the kept name, rolled back.* "X - Plan A", field Name, mode replace, text "X -", replacement empty | REFUSED, NOTHING WAS RENAMED, `collisions` naming "Plan A" as the other view's name **Proof read 2026-12-03 (D4, a cloud session, no Revit) - RE-RUN ON VERSION 10.** The group names version 9; the card is version 10. Neither proof (2026-11-08, 2026-11-24) hit a name already in use: `collisions 0` both times. Run this item on version 10. |
| **MR8** | *RENUMBER_SEQUENTIAL - D-30 pair, through Keep or Discard.* Fourteen rooms, parameterName Name, prefix `"Office "` (quoted), startAt 1, width 2. Negative: the same with width 12 | Positive: Office 01 ... Office 09, Office 10 ... Office 14 in ONE call, renumbered 14 - **row 5b-215's case**, two passes and a one-room fix on 2026-09-24. Negative: renumbered 0, nothing written, `widthRefused` naming 12 **Proof read 2026-12-03 (D4, a cloud session, no Revit) - still owed.** `renumber-sequential` v3 is PROVEN (2026-11-14, Ajmal PS, P1102 STR, Revit 2020, rolled back): 3 elements renumbered HB-1 to HB-3 with `width 0`; negative a parameter no element has, `renumbered 0`. Version 3 is the version `width` was added in, and `width` never ran (`widthRefused` null). Not the 14 rooms, not width 2 or 12. |
| ~~**MR7**~~ | *Sign.* Ajmal PS signs the three proof drafts and says whether each goes back to PROVEN | — **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - all three cards are PROVEN and signed by Ajmal PS: find-views version 3 (2026-11-08), renumber-sequential version 3 (2026-11-14) and edit-text-values, now version 10 (2026-11-24), later than the version 9 this group names; nothing was run again** |

**Deep reconciliation 2026-12-03 (D4, a cloud session, no Revit; issue #987; nothing was run and nothing signed).** Each owed item was read against the card's current version and the proof block on it as `main` holds it (model, release, positive and negative), and against DEPRECATED merges. An item is struck only where a recorded run on a named model covers its own case, negative included. Struck: none. Re-run on version 10: MR4, MR5 (the group names version 9). Still owed: MR0, MR1 (setup), MR2 (the negative half is answered), MR3, MR8 (`width` never ran). MR7 was struck earlier (R2).

**The wire strip (row 5b-215) is fixed in the same pull request**: a value in double quotes keeps its spaces through `revit_change` and `revit_read`. MR4's quoted run is its first check through a live chat.

**`OPEN_VIEW` and the add-in's view lookup are not this group's.** Both were fixed here first, then by PR #804 the same day ([row 5b-1468](../fragment-issues/section-5b-rows-1451-1475.md)'s `TypeWordNames`, and `OPEN_VIEW` version 4 for row 5b-1470 (a)) with the same reading plus plurals. At the merge this branch took #804's code for both, so their proof is #804's, and "Floor Plan: name" for any tool is checked there.

## 2026-11-08 - `EDIT_TEXT_VALUES` v9 PROVEN, by a different case than MR4

Run on `RenameProof-rme` - a copy of `rme_advanced_sample_project.rvt` in Revit 2020, never the job model - with `tools/batch-prove.py`, both legs rolled back. Positive: section view "Section 18" (found by `FIND_VIEWS`), field Name, mode replace, text "Section", replacement "HVAC Air Duct Section" - `changed` 1, `unverified` 0. Negative: the same view, text "ZZZNOTHINGHERE" - `changed` 0, `notMatched` 1. Signed by Ajmal PS and PROVEN the same day. It was run for the owner's rename of seven sections on `4355-BHVD-3D-22S10-BL001A`.

**Still open: MR4's own case** - the edge-space trim and `nameNote` were not exercised (no new name here had a space to lose), and MR5's clash. **Learned:** a viewport's "View Name" answered `ambiguous` 3 on sheet E301 - two parameters of that name on a viewport - so a rename goes to the views, never their viewports. `FIND_VIEWS` (MR2, MR3) and `RENUMBER_SEQUENTIAL` (MR8) are untouched by this.

## 2026-11-08 - `FIND_VIEWS` v3 PROVEN, by MR2's shape on a sample

Run on `RenameProof-rme` (a copy of `rme_advanced_sample_project.rvt`, Revit 2020) with `tools/batch-prove.py`. Positive: viewType "Section", nameContains "Section 18" - `elements` 1, on a sheet (`onSheets` 1). Negative: the same name asked as viewType "Floor Plan" - `elements` 0, the section named as passed over. Signed by Ajmal PS and PROVEN the same day, so the owner's seven section renames on `4355-BHVD-3D-22S10-BL001A` could run on proven tools only. **Still open:** MR2's dependent-copy case (row 5b-1474's own) and MR3's spellings.

### Ready to run (2026-12-09)

Written in a cloud session with **no Revit - NOT RUN, nothing signed.** All three cards are PROVEN: `find-views` v3
and `renumber-sequential` v3 on **Revit 2020**, `edit-text-values` v10 on **Revit 2024**. A batch runs each only on
the OTHER release (D-131), so one job file, [`j9-mr-views-rename-2026-12-09.yaml`](../../tools/jobs/j9-mr-views-rename-2026-12-09.yaml),
is run twice: `--release 2020` runs `edit-text-values` (MR4, MR5), `--release 2024` runs `find-views` (MR2) and
`renumber-sequential` (MR8); the cards already proved on that release say ALREADY and send nothing (dry runs,
2026-12-09: `1 WOULD RUN, 2 ALREADY` and `2 WOULD RUN, 1 ALREADY`). Everything else is the chat, on the 2020 copy,
with *Ask to Keep* ON so each change can be read, then **Discard**.

- **MR0 - open (C).** A saved test copy shaped like `4355-BHVD-3D-60A10-BL007A`, never the job model, saved as
  `MR Views Test` in `%TEMP%\heron-work\group-mr\2020`; the same copy opened in Revit 2024 and saved under the same
  title in `group-mr\2024`. **PASS:** the title bar reads MR Views Test in each Revit.
- **MR1 - arrange and KEEP (C, your hands).** In both copies, as the row says, and add **fourteen rooms placed on
  one level that holds no other room**; write that level's name into the job file where it says `# OWNER:`.
  **PASS:** all in the Project Browser; the dependent copy shows its sheet number.
- **MR2 - FIND_VIEWS (J on 2024, C on 2020).** `python tools/batch-prove.py tools/jobs/j9-mr-views-rename-2026-12-09.yaml
  --release 2024 --session <2024 pid>`. **PASS:** `find-views` verdict `PASS` - positive the dependent copy, its id in
  `onSheets`; negative 0 with the section named *"a Section, and FloorPlan was asked"*. On 2020, in the chat:
  *"find the floor plans named SECTION TEST"* - **PASS** 0, the section named as passed over; *"find the Flor Plan
  views"* - **PASS** refused, NOTHING WAS RETURNED; *"find every view named Battery Room, any type"* - **PASS** both
  plans. **FAIL:** the dependent copy not found (row 5b-1474), or the misspelling answered.
- **MR3 - spellings (C).** In the chat, one at a time: *"find the floor plans views"*, then the same with
  *FLOOR-PLAN*, *FloorPlan*, *3D View* and *Reflected Ceiling Plan* as the type. **PASS:** the first three return the
  same views; the last two the 3D views and the ceiling plans, as the Project Browser's branches. **FAIL:** any
  refused, or a different list for the first three.
- **MR4 - EDIT_TEXT_VALUES, the trim (J on 2020) and the chat (C).** `python tools/batch-prove.py
  tools/jobs/j9-mr-views-rename-2026-12-09.yaml --release 2020 --session <2020 pid>`. **PASS:** `edit-text-values`
  verdict `PASS`, `changed` 4, `unverified` 0, `nameNote` naming 4, names read back *HVAC Air ducts Sections-1* to
  *-4*. Then in the chat, the four sections selected: *"in the names of these views replace `Warehouse - ` with
  nothing"* - Discard - and again with the text in double quotes, `"Warehouse - "` - Discard. **PASS:** both
  `changed` 4, `unverified` 0; the bare one with `nameNote`, the quoted one with none. Then the wall selected:
  *"in this wall's Comments replace `Warehouse -` with nothing"* - **PASS:** `changed` 1, Comments read back *" A"*
  with its space, no `nameNote`. **FAIL:** `unverified` above 0 (row 5b-1475), or a space lost from Comments.
- **MR5 - the clash (J, MR4's negative leg).** Read off the same 2020 run's negative. **PASS:** REFUSED, NOTHING WAS
  RENAMED, `collisions` naming *Plan A*. **FAIL:** *X - Plan A* renamed.
- **MR8 - RENUMBER_SEQUENTIAL (J on 2024, C on 2020).** The `--release 2024` run above. **PASS:**
  `renumber-sequential` verdict `PASS`, *Office 01* to *Office 14* in one call, `renumbered` 14; negative
  `renumbered` 0, `widthRefused` naming 12; *"elements from the selection (14)"* on both. On 2020, in the chat, the
  fourteen rooms selected: *"number these rooms' names "Office " from 1, two digits"* - Discard - and the same with
  twelve digits. **PASS:** the same answers. **FAIL:** *Office 1* without its zero, two calls needed, or anything
  written with width 12.
- Then `python brain/heron_validate.py review edit-text-values@2020` (and `find-views@2024`,
  `renumber-sequential@2024`); `accept <card> --release <year> --by "Ajmal PS"` only on your word.

**Also prepared the same day by session J3** (merged from `main`; both kept - where the two differ, use one way per check, not both, since a run record is one per card and release):

Prepared in a cloud session with no Revit (session J3); nothing below has been run. Issue #907, row 5b-215.

- **MR8 - `RENUMBER_SEQUENTIAL` v3, `width`, through Keep or Discard.** Revit 2020, a saved scratch copy
  (never the job model) with at least fourteen placed rooms on one plan. OWNER: name the copy and the plan.
  *Ask to Keep* ON. Select exactly fourteen rooms, then type:
  *"Renumber the selected rooms: parameter Name, prefix "Office " with the space, start at 1, width 2."*
  Press **Keep**, open a room schedule or tag the rooms, and look. Then Undo once.
  Then the negative: the same selection, *"... width 12"*.
  Pass: positive `renumbered` 14, names Office 01 ... Office 09, Office 10 ... Office 14 in ONE call, the
  space after *Office* kept; one Undo takes all 14 back. Negative: `renumbered` 0, nothing written,
  `widthRefused` naming 12. Fail: `Office1`, `Office 1`, a lost space, or anything written by width 12.
