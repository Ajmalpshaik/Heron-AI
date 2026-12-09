# Needs checking — Group NY

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read alone. **The
> register's rules, and every group's place in it, are on that page.** A new row for this group goes in
> this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py) reads it back
> into the register for every tool that reads it, so a row here is seen exactly as it was seen there.

## Group NY - the delete box that names and closes, OPEN_FAMILY_FOR_EDITING's route, and the Glass a family load reports (2026-11-15)

**Tracked as GitHub issue [#974](https://github.com/Ajmalpshaik/Heron-AI/issues/974) since 2026-11-16** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

From Sruthina's field report Ajmalpshaik/Heron-AI#853 (Revit 2024, `villa 2`, 2026-11-11). Rows
[5b-1700](../fragment-issues/row-5b-1700.md) and [5b-1701](../fragment-issues/row-5b-1701.md) were
repaired in a cloud container on 2026-11-15 - the add-in built, the server's half tested - and **none of
it has run in Revit**. NY5 is a measurement for [row 5b-1702](../fragment-issues/row-5b-1702.md), which
is recorded and not repaired. **NY1 to NY4 need the add-in rebuilt and redeployed, and Revit restarted.**

**The model:** a saved scratch copy, never the owner's work - a copy of `villa 2`, or any Revit 2024
project with a door family and a window family loaded and a few of each placed. Changes ON, Ask to Keep
as each row says. Every change ends with **Discard** or Undo.

| ID | Do this | Pass looks like |
|---|---|---|
| ~~**NY1**~~ | *Row 5b-1700 (1).* Ask Heron to change a placed window's type (`CHANGE_ELEMENT_TYPE`), as on 2026-11-11 | If the delete box comes up, each line is a category or `(no category)` followed by a Revit kind - `(no category) SketchPlane` - **never `(no category)` alone**. Write down every kind it lists: that is what row 5b-1700's open question needs. Press Don't delete; nothing changes **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - the run of 2026-11-16 in this group (Revit 2024) passed it: every line of the delete box named a category and a kind; nothing was run again** |
| ~~**NY2**~~ | *Row 5b-1700 (2).* The same, and leave the box with nobody answering until the time the box names (*"Answer by HH:MM"*) | At that time the box **closes by itself**, the window is unchanged, the chat's answer is `delete_too_late` with *"did not answer in time, so the box closed by itself, which deletes nothing"*, and the **next** request runs - not `revit_busy`. **If the box stays open**, Revit's task dialog does not take `WM_CLOSE`: write it down, and the closer needs another way **STRUCK 2026-12-03 (R2, a cloud session, no Revit) - the first run of 2026-11-16 failed (row 5b-1748), the repair was deployed and the re-run the same day (Revit 2024, session 33560) passed - the box closed by itself at 10:05:14, nothing deleted, the next request ran at once; nothing was run again** |
| **NY3** | *Row 5b-1701 (1).* `revit_change OPEN_FAMILY_FOR_EDITING` with a loaded family (a door family) and `saveFolder` a scratch folder under `%TEMP%\heron-work`. Negative: `familyName=ZZZNOTAFAMILY` | Positive: the family opens in its own window, in front; `opened true`, `savedTo` the .rfa in the scratch folder; **no** *"The document is currently modifiable"*. Negative: `opened false`, *"No loaded family is called 'ZZZNOTAFAMILY'."*, no window. **If EditFamily or OpenAndActivateDocument refuses inside the job's group**, write down Revit's words: the card then needs a door with no group at all **Proof read 2026-12-03 (R2, a cloud session, no Revit) - still owed.** the run of 2026-11-16 passed the negative and the positive half held, but the family was reported wrongly (row 5b-1750). |
| **NY4** | *Row 5b-1701 (2).* NY3's positive with `saveFolder` a folder that does not exist, so the Save As is refused | The chat's verdict starts *"STOPPED, BY ITS OWN ACCOUNT - the card reports: ..."* with Revit's own words, before the KEPT sentence; `opened false`; no family window left open **Proof read 2026-12-03 (R2, a cloud session, no Revit) - still owed.** only shown through NY3's run on 2026-11-16 - its own arrangement did not run (the run guard refused the Save As while the family was open). |
| **NY5** | *Row 5b-1702, a measurement.* Note the project's *Glass* in Manage > Materials (Graphics: colour, Transparency). Load a new family with `LOAD_FAMILY` and **Keep**. Read *Glass* again by hand. Then load a second new family and Keep | Write down: (a) what `materialsChanged` listed each time; (b) the Glass by hand after each load. **If the hand reading after the first load is still 0,0,255 / 75% and the second load lists the same before-value, the report is early and the Glass did not change** (row 5b-1702 fix (b)); if the hand reading is 245,245,243 / 100%, the load really overwrote it (fix (a)). Undo both loads **Proof read 2026-12-03 (R2, a cloud session, no Revit) - still owed.** the run of 2026-11-16 did not reproduce it - neither family carries a Glass of its own. |
| **NY6** | *Row 5b-1702 again, added 2026-11-21 - NY5 with a family that carries its own Glass.* NY5's run of 2026-11-16 loaded two families with no Glass of their own, so nothing could change. **Arrange, by hand:** in the scratch project set *Glass*'s Graphics to colour 0,0,255 and Transparency 75 - the field's before-value. A scratch family from *Metric Generic Model.rft* with one extrusion; in it a material named exactly *Glass* (Manage > Materials, duplicate any material and rename it), Graphics colour 245,245,243 and Transparency 0, set on the extrusion; saved as `%TEMP%\heron-work\ny\NY Glass.rfa`. **Then:** `LOAD_FAMILY` that file, and Keep; then *Glass* by hand in Manage > Materials > Graphics. By hand because no Heron read gives a material's shading colour and transparency today: `LIST_MATERIALS` does only with `withAllTabs=true`, which threw on Revit 2024 ([row 5b-1749](../fragment-issues/row-5b-1749.md), issue #935) | Write down `materialsChanged`'s *Glass* line and the hand reading after Keep. **245,245,243 at 0% after the load: the load overwrote the project's Glass** - row 5b-1702's fix (a). **0,0,255 at 75% after it, while `materialsChanged` listed a change: the report reads too early** - fix (b). **No change listed and none read:** a family's own Glass does not overwrite the project's here - write that down; the field's family stays the case to find. Undo the load. The choice between (a) and (b) is then the owner's |
| **NY7** | *NY6's negative.* NY6 again with the family's material named *NY Glass*, not *Glass* | *NY Glass* in `materialsAdded`; nothing about *Glass* in `materialsChanged`; *Glass* reads 0,0,255 at 75% by hand after Keep. Undo the load |

### Results, 2026-11-16 - Revit 2024, session 13912

**Arranged:** the add-in from main `05602ba2` built and deployed to Revit 2020, 2024, 2026 and 2027, each DLL
hashed equal to its build. `ny-scratch.rvt` made from `English\DefaultMetric.rte` by `CREATE_FAMILY_DOCUMENT`.
The calls went through main's own `revit_change`, `revit_read` and `revit_show`, imported from a worktree of
main, because the chat's server ran an older checkout. NY1 and NY2 were triggered by `DELETE_ELEMENTS` on a
4 x 3 m floor made for it, not by `CHANGE_ELEMENT_TYPE`.

| Row | Result |
|---|---|
| NY1, run 2026-11-16 | **PASS.** *"Delete 8 elements from ny-scratch?"*, read by UI Automation: `(no category) SketchPlane 1`, `<Sketch> 5`, `(no category) Sketch 1`, `Floors 1` - never `(no category)` alone. **Side note:** every line reads *"goes with the (no category) SketchPlane"* or *"... Sketch"*, the floor included, though the floor is what was asked |
| NY2, run 2026-11-16 | **FAIL, cause found - [row 5b-1748](../fragment-issues/row-5b-1748.md), repaired on `claude/ny-sitting-2026-11-16`.** The box said *"Answer by 09:29 ... At 09:29 this box closes by itself"* and was still open at 09:30:30 local. Its window is titled **"Heron AI - Delete 8 elements?"**, so `IsTheBox` never matched. **`WM_CLOSE` works:** posted by hand to the box at 06:31Z, it closed and the add-in logged *"the modeller answered closed"*; nothing was deleted and the floor read back. Re-run NY2 once the repair is deployed |
| NY3, run 2026-11-16 | **Negative PASS**: `ZZZNOTAFAMILY` - `opened false`, *"No loaded family is called 'ZZZNOTAFAMILY'."*, ran with no transaction open. **Positive half held**: no *"document is currently modifiable"*; the .rfa was written and the family opened in front. **But reported wrongly** - `opened false`, *"An internal error has occurred."* - [row 5b-1750](../fragment-issues/row-5b-1750.md) |
| NY4, run 2026-11-16 | **Shown through NY3's run**: the verdict began *"STOPPED, BY ITS OWN ACCOUNT - the card reports: "An internal error has occurred.""* before the KEPT sentence. NY4's own arrangement did not run: with the family still open from NY3 the Save As was refused by the run guard as a Publish job, correctly |
| NY5, run 2026-11-16 | **Not reproduced.** Glass read through the API before and after each load: `0,128,192`, transparency 90%, both times; Glass, Clear Glazing `0,128,192` / 75%; Default Light Source `255,255,0` / 75%; Poche `0,0,255` / 0%. Load 1 `Family1.rfa` (an empty Generic Model): `materialsChanged` 0. Load 2, a copy of a TRG split AC indoor unit: 19 materials added, `materialsChanged` 0. Neither family carries a Glass of its own, so row 5b-1702 stays open: it needs a family with its own Glass, like the field's. **Also found:** `LIST_MATERIALS withAllTabs=true` threw inside Revit - [row 5b-1749](../fragment-issues/row-5b-1749.md) |

**NY2 re-run, 2026-11-16, Revit 2024 (session 33560), with row 5b-1748's repair deployed** (this branch's
build, hashed equal to the DLL installed). `DELETE_ELEMENTS` on a fresh 4 x 3 m floor in `ny-scratch`: the
box *"Heron AI - Delete 8 elements?"* listed the same four lines and said *"At 10:05 this box closes by
itself"*. Nobody touched it. **It closed by itself at 10:05:14** - the add-in logged *"the modeller answered
timed_out"*, the chat was told *"did not answer in time, so the box closed by itself, which deletes
nothing"*, `outcome: ROLLED BACK` - and **the next request ran at once**, not `revit_busy`. The floor read back
afterwards. **NY2: PASS.**

## Ready to run (2026-12-09)

Written 2026-12-09 in a cloud session with **no Revit - NOT RUN**. Model: the saved `ny-scratch` project (Revit 2024), **Ask to Keep ON**. `open-family-for-editing` (v3) and `load-family` (v4) are PROVEN, so this is chat and eyes. Nothing above is changed by it.

- **NY3 - the family reported right.** Type: *"open the family M_Single-Flush for editing and save it to %TEMP%\heron-work\ny"*. **PASS:** the family opens in its own window, in front; `opened true`, `savedTo` the .rfa there; no *"document is currently modifiable"*. **FAIL:** `opened false` with *"An internal error has occurred."* while the window opened (row 5b-1750 back). Then *"open the family ZZZNOTAFAMILY for editing"*: **PASS** `opened false`, *"No loaded family is called 'ZZZNOTAFAMILY'."*, no window. Close the family window without saving.
- **NY4 - its own arrangement** (close NY3's family window first, or the run guard refuses the Save As). Type: *"open the family M_Single-Flush for editing and save it to C:\heron-no-such-folder"*. **PASS:** the verdict starts *"STOPPED, BY ITS OWN ACCOUNT - the card reports: ..."* with Revit's own words, `opened false`, no family window left open.
- **NY5, NY6 - Glass after a load** (one sitting; NY6 is NY5 with a family that carries its own Glass). Arrange by hand as NY6 says: project *Glass* Graphics 0,0,255 / Transparency 75; a family from *Metric Generic Model.rft*, one extrusion, material *Glass* 245,245,243 / 0, saved as `%TEMP%\heron-work\ny\NY Glass.rfa`. Type: *"load the family %TEMP%\heron-work\ny\NY Glass.rfa"*, press **Keep**, then Manage > Materials > Glass > Graphics. **Write down** `materialsChanged`'s Glass line and the hand reading. **245,245,243 at 0%:** the load overwrote the project's Glass (fix (a)). **0,0,255 at 75% with a change listed:** the report reads too early (fix (b)). **No change listed and none read:** write that down. Undo the load.
- **NY7 - NY6's negative.** The same family with its material renamed *NY Glass*. Load, **Keep**. **PASS:** *NY Glass* in `materialsAdded`, nothing about *Glass* in `materialsChanged`, Glass still 0,0,255 / 75% by hand. Undo.
