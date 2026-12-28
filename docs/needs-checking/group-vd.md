# Needs checking — Group VD

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-28 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group VD - exports that replace a file, copied tags, previews, and answers that say what was read, repaired on 2026-12-28 - NOT RUN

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
| **VD1** | **A second CSV over the first** ([row 5b-2770](../fragment-issues/row-5b-2770.md)). Select a few doors. `EXPORT_PARAMETERS_TO_CSV`, `parameterNames=Mark, Comments` and `csvPath=[folder]\doors.csv`. Change a value in that file, save it, and run the same again. Then `parameterNames=No Such Parameter` and `csvPath=[folder]\none.csv` | The first writes the file and says nothing of another. The second opens with *IT REPLACED the file that was there, last changed ...*, with the time of your own save; it is written all the same. **Must refuse** the third: REFUSED, *NO FILE WAS WRITTEN*, and there is no `none.csv` |
| **VD2** | **The same for a picture, an FBX and a Navisworks file** (row 5b-2770). Twice each into one folder: `EXPORT_VIEW_IMAGE`, `views=[a plan]`, `filePrefix=look`; `EXPORT_VIEWS_TO_FBX`, `views=[a 3D view]`, `fileName=look`; `EXPORT_MODEL_TO_NWC`, `exportFolder=[folder]`, `fileName=look`, where the Navisworks exporter is installed. Then the picture with a `folder` that is not there | The second answer of each names the file it replaced and when that file was last changed; the first does not. **Must refuse** the folder that is not there |
| **VD3** | **Tags copied to new desks** ([row 5b-2771](../fragment-issues/row-5b-2771.md)). A plan with two tagged desks, one tag with a leader and one without, and two new desks. A CSV with a header line and *old id, new id* on each line. Select the new desks: `COPY_TAGS_TO_REPLACEMENTS`, `csvPath=[the CSV]`. Then a tag turned to a free angle (*Model*, 30 degrees). Then a `csvPath` that is not there | Each new tag stands where the old one's place asks, with the leader and the angle of the old one, and **no line says that a setting was refused**. **Must refuse** the missing file: REFUSED, *There is no file at ...* |
| **VD4** | **A look, then the work** ([row 5b-2772](../fragment-issues/row-5b-2772.md)). A small DWG with two pairs of parallel lines on one layer, linked and selected. `DRAW_MEP_FROM_CAD`, `layerNames=[the layer]`, `drawAs=duct`, `systemType=Supply Air`, `runType=[a duct type]`, `level=Level 1`, `middleElevationMm=2700`, `defaultSize=400x300`, `previewOnly=true`; then with `previewOnly` left out. `CREATE_SHEETS`, `numbers=X-01, X-02`, `names=One, Two`, `previewOnly=true`; then without. `EXTRACT_CAD_CURVES`, `layerNames=[the layer]`, `asDetailLines=true`, `view=Level 1`, `maxCurves=500`, `listOnly=true`; then without `listOnly` | Each first call reads **NOTHING CHANGED**, never KEPT, and still tells what it would do or what it read. Each second call reads KEPT. **Must refuse** `DRAW_MEP_FROM_CAD` with a layer that is not in the drawing |
| **VD5** | **How far one roof reaches** ([row 5b-2773](../fragment-issues/row-5b-2773.md)). Two roofs, one above the other in part. Both selected: `REPORT_ROOF_REACH`, `view3d={3D}`. Then one wall selected alone | The two are measured as before. **Must refuse** the wall: REFUSED, not ANSWERED, *this asks whether one roof reaches ANOTHER* |
| **VD6** | **A pattern with signs in it** ([row 5b-2774](../fragment-issues/row-5b-2774.md)). `CHECK_MODEL_STANDARDS`, `namePatterns=level=^L\d+`, `requiredOn=Doors`, `requiredParameters=Mark`, `suspectNames=Copy of`, `skipViewTemplates=true`, `maxRows=5`; then `namePatterns=level=L*` and the rest the same | The first counts as before and its second line says *ONLY * IS A WILDCARD HERE*, with the pattern and the signs `^` and `\`. The second has no such line. It is a read: a name that fails is reported, nothing is refused |
| **VD7** | **A scope box taken off** ([row 5b-2775](../fragment-issues/row-5b-2775.md)). A plan that has one. `ASSIGN_SCOPE_BOX_TO_VIEW`, `views=[the plan]`, `scopeBoxName=none`; then `scopeBoxName=""` | **Must refuse** the name *none*, with *leave the name EMPTY* in the sentence, and the plan keeps its box. The empty name takes it off |
| **VD8** | **A preview view that is so already** ([row 5b-2776](../fragment-issues/row-5b-2776.md)). In a scratch family: `SET_FAMILY_PREVIEW_VIEW`, `viewName=[a view that is not the preview view]`, twice. Then a name that is not there | KEPT, then **NOTHING CHANGED** with *ALREADY* in the line. **If the second reads KEPT,** write down what Revit counted as changed. **Must refuse** the name that is not there |
| **VD9** | **Three tools whose wrong words were not seen, only read** ([row 5b-2777](../fragment-issues/row-5b-2777.md)). `LIST_REVISIONS` in a project with a revision. `SET_RENDER_SETTINGS`, `view={3D}`, `quality=Medium`; with a light group in the project also `lightGroups=all=off`. `LINK_FILES`, `paths=[a small .rvt]`; on Revit 2026 or later a small `.nwc` too | Each does what it did before, and *target of an invocation* is nowhere. **Must refuse** `SET_RENDER_SETTINGS` with `view=[a floor plan]` |
| **VD10** | **Revit 2020.** VD1, VD3, VD5, VD7 and VD8 again, one call that works and one that is refused each | As on Revit 2024. A tag has no free angle on Revit 2020, so VD3's turned tag is left out there |

Nothing here signs or promotes anything.
