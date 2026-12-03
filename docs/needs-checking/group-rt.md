# Needs checking — Group RT

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group RT - REPORT_DATUM_EXTENTS and REPORT_MATERIAL_USERS: two more reads for questions that were handed a change - DRAFT until proved (2026-12-03)

**Tracked as GitHub issue [#1651](https://github.com/Ajmalpshaik/Heron-AI/issues/1651) since 2026-12-03** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** [row 158](../fragment-issues/section-5-rows-151-175.md), GitHub issue
[#954](https://github.com/Ajmalpshaik/Heron-AI/issues/954), part 2, worked in a cloud container with no Revit (session
S37). Two more plain questions were declared on tools that change the model, so each resolved to a write by its
exact words ([D-86](../decisions/D-86.md)), and no read answered them:

- *"is this grid 2d or 3d here"* on `SET_DATUM_EXTENT_TYPE`. The new read
  [`report-datum-extents`](../../brain/fragments/report-datum-extents/fragment.yaml) (`REPORT_DATUM_EXTENTS`, DRAFT v1)
  says, end by end, whether each grid or level handed in is 3D (the extent every view shares) or 2D (the view's own)
  in the view named, with the call the write already reads back with. It switches nothing.
- *"why will this material not purge"* on `REPLACE_MATERIAL`. The new read
  [`report-material-users`](../../brain/fragments/report-material-users/fragment.yaml) (`REPORT_MATERIAL_USERS`, DRAFT
  v1) names what still holds one material: placed elements and types made of it or painted with it, types whose
  material parameter names it, and Object Styles rows. It does **not** read forms inside a loaded family nothing
  places, and says so.

Both sentences moved to the new reads. Both compile on 2020 to 2027 (`tools/check-fragments-compile.py`,
2026-12-03); measured main against the branch with `tools/score-routing.py --sentences` on lexical, five answers
moved the wanted way and none the wrong way. **Nothing here has run in Revit.**

**Where:** any release, the add-in from `main` once this merges (`python tools/heron-ready.py`). A **scratch copy**
of any project - never a working model. Both cards are READ and open no transaction. Job file:
[`tools/jobs/datum-extents-material-users-2026-12-03.yaml`](../../tools/jobs/datum-extents-material-users-2026-12-03.yaml)
- fill in the grid ids and the section name once RT1's arrangement is made.

| ID | Do this | Pass looks like |
|---|---|---|
| **RT1** | In the Level 1 floor plan click grid A's top end from 3D to 2D and drag it shorter; leave grid B as drawn. Select both: `REPORT_DATUM_EXTENTS`, view "Level 1" | `twoD` 1, `threeD` 1; grid A *"2D"* with one end *"2D (this view only)"* and the other *"3D"*; grid B *"3D"* at both ends - the same as the toggles Revit shows at each end; `notShown` 0 **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** `report-datum-extents` and `report-material-users` are DRAFT at version 1 with no proof block; no run is on `main`. Unchanged. |
| **RT2** | *Negative.* The same two grids, view a section grid A crosses, where nothing was set 2D | `twoD` 0 - a 2D end belongs to the view it was set in. **FAIL:** grid A *"2D"* here - the read is not following the view named **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** `report-datum-extents` and `report-material-users` are DRAFT at version 1 with no proof block; no run is on `main`. Unchanged. |
| **RT3** | A wall and a duct selected, view "Level 1". Then Edit > Undo's list | `notADatum` 2, `extents` empty. Nothing from any run in the undo list **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** `report-datum-extents` and `report-material-users` are DRAFT at version 1 with no proof block; no run is on `main`. Unchanged. |
| **RT4** | Make a material *"HERON Purge Test"*; put it on one layer of a wall type with ONE wall placed, on a second wall type nothing places, and in Object Styles > Generic Models' Material column. Check Purge Unused does not offer it. `REPORT_MATERIAL_USERS`, `materialName` *HERON Purge Test* | `holderCount` 4 - the placed wall, its type, the unplaced type and the Object Styles row, each under its kind in `usedBy`; `unreadable` written down **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** `report-datum-extents` and `report-material-users` are DRAFT at version 1 with no proof block; no run is on `main`. Unchanged. |
| **RT5** | *Negative.* Make *"HERON Purge Free"* and use it nowhere (Purge Unused offers it). The same, with that name | `holderCount` 0, `usedBy` empty, *"Nothing read here holds"*. **FAIL:** any holder listed **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** `report-datum-extents` and `report-material-users` are DRAFT at version 1 with no proof block; no run is on `main`. Unchanged. |
| **RT6** | `materialName` *ZZZ NO SUCH MATERIAL*. Then Edit > Undo's list | *"No material called"*; nothing in the undo list **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** `report-datum-extents` and `report-material-users` are DRAFT at version 1 with no proof block; no run is on `main`. Unchanged. |
