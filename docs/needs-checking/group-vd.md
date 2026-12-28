# Needs checking — Group VD

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-28 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group VD - exports that replace a file, copied tags, previews, and answers that say what was read, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Tracked as GitHub issue [#2547](https://github.com/Ajmalpshaik/Heron-AI/issues/2547) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** each tool below did its work, or did nothing, and its answer said something else. They were seen on Revit 2024 on 2026-12-28
and repaired by a session with no Revit. **Nothing here is a proof.**

**What was checked without Revit:** the cards compile for every Revit release they claim, and each repaired answer ran in a stand-in
suite the row names, which fails on the version before.

**Where:** a new scratch model or a copy of one of Revit's own samples, **never a real job model**. Revit 2024 first. Exports go to a
new empty folder. **Changes** on, and **Publish** on for VD1 and VD2 alone.

**How the calls are written:** each line of `values` is one `name=value`. `[ ]` is what to fill in from the model.

| ID | Do this | Pass looks like |
|---|---|---|
| ~~**VD1**~~ | **A second CSV over the first** ([row 5b-2770](../fragment-issues/row-5b-2770.md)). Select a few doors. `EXPORT_PARAMETERS_TO_CSV`, `parameterNames=Mark, Comments` and `csvPath=[folder]\doors.csv`. Change a value in that file, save it, and run the same again. Then `parameterNames=No Such Parameter` and `csvPath=[folder]\none.csv` | The first writes the file and says nothing of another. The second opens with *IT REPLACED the file that was there, last changed ...*, with the time of your own save; it is written all the same. **Must refuse** the third: REFUSED, *NO FILE WAS WRITTEN*, and there is no `none.csv` |
| **VD2** | **The same for a picture, an FBX and a Navisworks file** (row 5b-2770). Twice each into one folder: `EXPORT_VIEW_IMAGE`, `views=[a plan]`, `filePrefix=look`; `EXPORT_VIEWS_TO_FBX`, `views=[a 3D view]`, `fileName=look`; `EXPORT_MODEL_TO_NWC`, `exportFolder=[folder]`, `fileName=look`, where the Navisworks exporter is installed. Then the picture with a `folder` that is not there, and `EXPORT_VIEW_IMAGE` with `fileType=webp` | The second answer of each names the file it replaced and when that file was last changed; the first does not. The folder that is not there is made, as before, and the answer says so; the CSV and the NWC make theirs too. **Must refuse** the type *webp* |
| **VD3** | **Tags copied to new desks** ([row 5b-2771](../fragment-issues/row-5b-2771.md)). A plan with two tagged desks, one tag with a leader and one without, and two new desks. A CSV with a header line and *old id, new id* on each line. Select the new desks: `COPY_TAGS_TO_REPLACEMENTS`, `csvPath=[the CSV]`. Then a tag turned to a free angle (*Model*, 30 degrees). Then a `csvPath` that is not there | Each new tag stands where the old one's place asks, with the leader and the angle of the old one, and **no line says that a setting was refused**. New desks standing clear of the old ones are named after *CHECK WHERE THEY STAND*, with how far. **Must refuse** the missing file: REFUSED, *There is no file at ...* |
| ~~**VD4**~~ | **A look, then the work** ([row 5b-2772](../fragment-issues/row-5b-2772.md)). A small DWG with two pairs of parallel lines on one layer, linked and selected. `DRAW_MEP_FROM_CAD`, `layerNames=[the layer]`, `drawAs=duct`, `systemType=Supply Air`, `runType=[a duct type]`, `level=Level 1`, `middleElevationMm=2700`, `defaultSize=400x300`, `previewOnly=true`; then with `previewOnly` left out. `CREATE_SHEETS`, `numbers=X-01, X-02`, `names=One, Two`, `previewOnly=true`; then without. `EXTRACT_CAD_CURVES`, `layerNames=[the layer]`, `asDetailLines=true`, `view=Level 1`, `maxCurves=500`, `listOnly=true`; then without `listOnly` | Each first call reads **NOTHING CHANGED**, never KEPT, and still tells what it would do or what it read. Each second call reads KEPT. **Must refuse** `DRAW_MEP_FROM_CAD` with a layer that is not in the drawing |
| ~~**VD5**~~ | **How far one roof reaches** ([row 5b-2773](../fragment-issues/row-5b-2773.md)). Two roofs, one above the other in part. Both selected: `REPORT_ROOF_REACH`, `view3d={3D}`. Then one wall selected alone | The two are measured as before. **Must refuse** the wall: REFUSED, not ANSWERED, *this asks whether one roof reaches ANOTHER*, and *0 roof(s) were selected* |
| ~~**VD6**~~ | **A pattern with signs in it** ([row 5b-2774](../fragment-issues/row-5b-2774.md)). `CHECK_MODEL_STANDARDS`, `namePatterns=level=^L\d+`, `requiredOn=Doors`, `requiredParameters=Mark`, `suspectNames=Copy of`, `skipViewTemplates=true`, `maxRows=5`; then `namePatterns=level=L*` and the rest the same | The first counts as before and its second line says *ONLY * IS A WILDCARD HERE*, with the pattern and the signs `^` and `\`. The second has no such line. It is a read: a name that fails is reported, nothing is refused |
| ~~**VD7**~~ | **A scope box taken off** ([row 5b-2775](../fragment-issues/row-5b-2775.md)). A plan that has one. `ASSIGN_SCOPE_BOX_TO_VIEW`, `views=[the plan]`, `scopeBoxName=none`; then `scopeBoxName=""` | **Must refuse** the name *none*, with *leave the name EMPTY* in the sentence, and the plan keeps its box. The empty name takes it off |
| **VD8** | **A preview view that is so already** ([row 5b-2776](../fragment-issues/row-5b-2776.md)). In a scratch family: `SET_FAMILY_PREVIEW_VIEW`, `viewName=[a view that is not the preview view]`, twice. Then a name that is not there | Until the owner answers [issue #2532](https://github.com/Ajmalpshaik/Heron-AI/issues/2532): ROLLED BACK both times, and the finding says that the outcome line says whether it was kept. After it: KEPT, then **NOTHING CHANGED** with *ALREADY* in the line. The view that is the preview view already reads that now. **Must refuse** the name that is not there |
| **VD9** | **Three tools whose wrong words were not seen, only read** ([row 5b-2777](../fragment-issues/row-5b-2777.md)). `LIST_REVISIONS` in a project with a revision. `SET_RENDER_SETTINGS`, `view={3D}`, `quality=Medium`; with a light group in the project also `lightGroups=all=off`. `LINK_FILES`, `paths=[a small .rvt]`; on Revit 2026 or later a small `.nwc` too | Each does what it did before, and *target of an invocation* is nowhere. **Must refuse** `SET_RENDER_SETTINGS` with `view=[a floor plan]` |
| **VD10** | **Revit 2020.** VD1, VD3, VD5, VD7 and VD8 again, one call that works and one that is refused each | As on Revit 2024. A tag has no free angle on Revit 2020, so VD3's turned tag is left out there |

### Run on Revit 2024, 2026-12-28

Scratch models, by the parent session, from this branch at `a3e64b352`. What was mended after it is in the *Left* column and was
not seen in this run.

| ID | Result | Left |
|---|---|---|
| VD1 | **PASS.** The second file opens with *IT REPLACED ... last changed*, with the time of the first. A parameter on none of the elements: REFUSED, and no file | 2020 |
| VD2 | **Part, PASS.** Picture and FBX: the second names the file it replaced and its time. A folder that is not there was **not** refused: it was made and the picture written, as on `main`. The page was wrong, and is put right above | NWC; the sentence that says a folder was made, new since the run; *webp* |
| VD3 | **Part, PASS.** Two tagged ducts, one with a leader: 2 made, `notCopied` 0, `notReproduced` 0, and no word of a setting refused. A missing file REFUSED. **Found:** with the new ducts 10 m away both new heads stand on the old tags, one with a leader 10 m long, and the reply said nothing of it | *CHECK WHERE THEY STAND*, new since the run; a tag at a free angle; 2020 |
| VD4 | **PASS.** All three read NOTHING CHANGED as a look and KEPT when run. A layer that is not there REFUSED, with the layers that are | - |
| VD5 | **PASS.** Two roofs measured; a wall REFUSED | *0 roof(s)*, new since the run: it said *0 were selected* though a wall was; 2020 |
| VD6 | **PASS**, both patterns | - |
| VD7 | **PASS**, both calls | 2020 |
| VD8 | **FAIL.** Another view is set and read back, and the call is then ROLLED BACK, the first time and the second: Revit counts no element in it ([D-160](../decisions/D-160.md)). So the tool cannot be kept at all. The view that is the preview view already reads NOTHING CHANGED with *ALREADY*, and a name that is not there is REFUSED | the owner's decision, [issue #2532](https://github.com/Ajmalpshaik/Heron-AI/issues/2532); the new words; 2020 |
| VD9 | **Part, PASS.** `LIST_REVISIONS`, and `SET_RENDER_SETTINGS` on {3D}; a floor plan REFUSED. No *target of an invocation* | `LINK_FILES` |

VD10 did not run.

### Run again on Revit 2024, 2026-12-28, at `64f543cd9`

A scratch model, by the parent session: the sentences written after the first run. Everything that ran passed. Where the *Left* column
above calls something *new since the run*, this table says what came of it.

| ID | Result | Left |
|---|---|---|
| VD1 | **PASS.** Into a folder that was not there: the answer says that it was made. A parameter on none of the elements: REFUSED, with no file and no folder | 2020 |
| VD2 | **Part, PASS.** The picture into a folder that was not there: written, and the answer says that the folder was made. The type *webp*: REFUSED. The NWC on a Revit with no Navisworks exporter says so; its outcome line reads NOTHING CHANGED, as known | an NWC written, and written over |
| VD3 | **Part, PASS.** *CHECK WHERE THEY STAND*, with 4717 mm. A missing pairs file: REFUSED | a tag at a free angle; 2020 |
| VD5 | **PASS.** One wall: REFUSED, *0 roof(s) were selected* | 2020 |
| VD9 | **Part, PASS.** `LINK_FILES` with a path that is not there says so | a file really linked |

VD8 was not run again, so the new words of `SET_FAMILY_PREVIEW_VIEW` have not been seen in Revit. VD10 did not run.

Nothing here signs or promotes anything.
