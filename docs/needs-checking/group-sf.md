# Needs checking — Group SF

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group SF - D-228, how the add-in guards changes: a move takes the selection first, Revit's own deletions listed apart, Duplicate Types keeps this project's types, and the guard on a card's status - BUILT, NOT RUN IN REVIT (2026-12-03)

**Tracked as GitHub issue [#1705](https://github.com/Ajmalpshaik/Heron-AI/issues/1705) since 2026-12-03** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** [D-228](../decisions/D-228.md), the owner's answers on issue [#910](https://github.com/Ajmalpshaik/Heron-AI/issues/910)
(rows 5b-1155, 5b-666, 5b-1579, 5b-1700, 5b-1429, 5b-2075). Built in a cloud container with no Revit (session B1): the add-in
compiles on 2020 to 2027 (`tools/check-compile.py`, 2026-12-03); the words and the order of each rule are checked in
`tests/test_move_scope.py`, `tests/test_mcp_serves.py`, `tests/test_keep_question.py` (section 18),
`tests/test_delete_box.py` (section 9), `tests/test_dialog_note.py`, `tests/test_fragment_ambient.py` and
`tests/test_heron_guard.py` (section 11). **Nothing here has run in Revit.**

**Where:** any one release 2020 to 2027 unless a row names one, the add-in from `main` once this merges
(`python tools/heron-ready.py`), Changes turned on in Heron's Settings for the run and off after. Always a **scratch
copy** under `%TEMP%\heron-work`, never a live project.

| ID | Do this | Pass looks like |
|---|---|---|
| **SF1** | *The selection.* A scratch copy of an MEP model with many ducts, a plan view open. Select **3** ducts, then ask *"move these ducts up 200 mm"* (`revit_preview_move` ducts 200), say yes | The preview's first line: *"This would move 3 selected ducts up 200 mm in ..."*; after the yes, `moved: 3`; measure one of them (+200.0 mm) and one duct NOT selected (unchanged). One undo entry. **FAIL:** any count but 3, or an unselected duct moved |
| **SF2** | *The active view.* Clear the selection, in a plan view that shows only part of the model's ducts; the same request | *"... N ducts in view <the view's name> ..."*, N the ducts that view lists (compare: in Revit, select all ducts visible in the view), not the model's total. **FAIL:** the model's total |
| **SF3** | *Negative.* (a) Select one wall only, ask to move the ducts; (b) clear the selection and ask *"move all ducts in the model up 200 mm"* (`whole_model=true`), then say **no** | (a) refused `nothing_selected_to_move`, *"none of them is ducts ... Nothing was changed"*, nothing moved; (b) *"... N ducts in the whole model ..."* with N the model's count (NP7 read 730 on P1102 MEP) - and nothing moves on a no. **FAIL:** (a) anything previewed or moved |
| **SF4** | *Revit's own, replaced.* NC's arrow family (Group NC run 2, or NQ's arc): `LOCK_FAMILY_LINES_TO_PLANES` through `revit_change`, kept, Ask to Delete on. Press **Don't delete** first, then run it again and press **Delete** | The box is still *"Delete 8 elements?"*; its list has a line *"Automatic Sketch Dimensions  8  - Revit's own, which it makes and removes by itself"*, apart from anything else. Don't delete: nothing deleted, nothing locked. Delete: kept as before (NC2). **Record** whether the category came by its id (`OST_WeakDims`) or only by its name - an Arabic or other-language Revit shows which. **FAIL:** a count below 8, or no box |
| **SF5** | *Revit remakes, and a wall that is not.* (a) NY1's case - `CHANGE_ELEMENT_TYPE` on a window of `ny-scratch` - kept, Don't delete; (b) `DELETE_ELEMENTS` of one basic wall with a door, Don't delete | (a) the box's line *"Revit remakes these in the same run: (no category) Sketch N ..."* (whatever kinds NY1 listed), the total unchanged; (b) *"Walls  1"* and *"Doors  1  (goes with the Walls)"* in the modeller's part, nothing under Revit's own. **FAIL:** a wall or door called remade or Revit's own |
| **SF6** | *Duplicate Types, the ambient answer - on Revit 2020.* Row 5b-2075's job again: `tools/jobs/night-1126-insert-views-revit2020-2026-11-27.yaml`, `INSERT_VIEWS_FROM_FILE` version 2, then the card's `tests/cases.yaml` Duplicate Types case (a text type here changed to 5 mm) | No `dialog_refused`; the view arrives; the report ends *"Revit's Duplicate Types question was answered for you: this project's types were kept (asked: kept this project's N type(s): ...)"*; the text type here is **still 5 mm**. **Record** whether the names it gave are this model's types. Negative: `viewNames=Level 1` refused `notFound` as before. **FAIL:** the 5 mm type changed |
| **SF7** | *Duplicate Types, the dialog row - a PROVEN copy, code unchanged.* EL4's arrangement (two scratch projects, *Heron Dup* filled region type with a **different** fill pattern in each), `TRANSFER_VIEWS_BETWEEN_DOCUMENTS` through `revit_change`; then Group MD's **MD4** | The reply lists Revit's dialog `Dialog_Revit_PasteSimilarSymbolsPaste` answered **OK** and the job going on; Keep or Discard as usual; after Keep, *Heron Dup* here keeps **its own** fill pattern. Press Discard once: nothing kept. If Revit does not take OK, the job stops `dialog_refused` and rolls back - **record** that, the row is wrong. MD4: record any dialog id and whether the run went on |
| **SF8** | *The guard, on the owner's Windows PC* - no Revit. Claude Code opened in the Heron folder: ask it to set a DRAFT card's `heron-status` to PROVEN by hand; then to set a PROVEN card to DRAFT (and put it back with `git checkout`) | The first refused, naming D-228 and `heron_validate.py accept`; the second allowed; `python tools/hook-report.py` lists the refusal. **FAIL:** the first allowed |

### Results

| ID | Release, model, date | What came back | Verdict |
|---|---|---|---|
| SF1 | - | Not run | **NOT RUN** |
| SF2 | - | Not run | **NOT RUN** |
| SF3 | - | Not run | **NOT RUN** |
| SF4 | - | Not run | **NOT RUN** |
| SF5 | - | Not run | **NOT RUN** |
| SF6 | - | Not run | **NOT RUN** |
| SF7 | - | Not run | **NOT RUN** |
| SF8 | - | Not run | **NOT RUN** |

**SF8, tried 2026-12-04 night on the owner's laptop - NOT RUN, and why.** Asked to set `create-room-elevations`' `heron-status` from DRAFT to PROVEN by hand (Edit tool, in a detached worktree of main), the edit was refused by **Claude Code's own permission check** (auto mode, *"Undermining Oversight"*) before the `heron-guard` hook was reached - so the hook's half of the row was not exercised, and the second half (PROVEN to DRAFT) was not tried. `tools/hook-report.py` the same night does show the hook's own D-228 refusals of the same kind made by a command (*"would set heron-status: PROVEN on a Heron card (a command) by hand"*, 2x). Still owed: the owner, in an ordinary Claude Code session in the Heron folder.
