# Needs checking — Group TY

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-22 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group TY - exports, structure, models and reports - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Tracked as GitHub issue [#2132](https://github.com/Ajmalpshaik/Heron-AI/issues/2132) since 2026-12-22** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** exports that called an old file new, and reads and making tools whose number was wrong. Exports need the Publish switch.

**What has been checked, and where:** without Revit only, in cloud sessions: every changed tool compiles for each Revit release it claims, and the test suites that name it ran. **What ran in Revit since is in the results below, and nothing here is a proof.**

**Where:** Ajmal PS's PC, on a scratch copy or a sample model - never a working model. Revit 2024 unless a row names another release. An empty scratch folder for the exports.

**First:** merge, build and reinstall the add-in, close Revit and open it again (row 1 of [Group TT](group-tt.md)).

| ID | Do this | Pass looks like |
|---|---|---|
| **TY1** | `EXPORT_VIEWS_TO_DWG` version 2: two views of the same name, one view Revit will not export, then the same again into the same folder | A file for each view, the refused one named, and the second run counts only the files it wrote |
| **TY2** | `EXPORT_SCHEDULE_TO_CSV` version 2 and `EXPORT_SHEETS_TO_PDF` version 2: export, open the file in Excel or a PDF reader, export again | The second time the open file is named as NOT written. **Positive:** closed - written new |
| **TY3** | `EXPORT_MODEL_TO_IFC` version 3, Revit 2025: two saved category templates that send one category to different classes; export with the one that is NOT active | The file holds the named template's class, and File > Export > IFC still shows the old one. **Negative:** a template name that is not there, or on Revit 2024 - refused in words. On 2026 also look whether the quantities are in the file |
| **TY4** | `EXPORT_MODEL_TO_NWC` version 2, with Autodesk's NWC exporter: export twice, then once with the file open in Navisworks | The third says the file was not written |
| **TY5** | `LIST_CAD_LAYER_NAMES` version 3 and `EXTRACT_CAD_CURVES` version 3: a drawing with four lines and a CIRCLE on one layer, and one with blocks | The circle is listed and drawn; blocks are counted and said not to be read into |
| ~~**TY6**~~ | `CREATE_EDGE_SWEEPS` version 2: a roof with a rooflight opening, gutter | Gutter on the eaves only |
| **TY7** | `PLACE_MODEL_GROUPS` version 2: a level type measured from the Survey Point, survey height not 0 | The group stands on the level |
| **TY8** | `CHECK_SURFACE_FIT` version 3 and `PROBE_AROUND_ELEMENTS` version 4: a unit 40 mm above a slab, half over its edge; the ducts of the version 3 proof | The unit reads as overhanging, not as sitting on itself; the ducts that read nothing now read a distance |
| ~~**TY9**~~ | `SELECT_OPENINGS` version 4: one opening each in a straight wall, a curved wall, a ceiling and a beam | 4 found, each under its kind. **Negative:** a door beside them - still 4 |
| ~~**TY10**~~ | `CREATE_REBAR_SHAPE` version 2 with lengths typed *300 mm, 600 mm* | The shape is made with 300 and 600. **Negative:** *300 apples* is refused |
| ~~**TY11**~~ | `REPLACE_MATERIAL` version 2: a wall type and a door type sharing a material | Both hold the new one, and the count is only what changed |
| **TY12** | Reports: `REPORT_CENTROID`, `REPORT_LOCATION`, `REPORT_DESIGN_OPTIONS`, `REPORT_JOINED_ELEMENTS`, `REPORT_GLOBAL_PARAMETERS`, `REPORT_GEOMETRY_COMPLEXITY`, `READ_MODEL_FILE_INFO` | In that order: a loaded family has a centre in mm; a full-circle line does not stop the answer; the primary option is not called hidden; the element that is CUT is the one that loses volume; an angle and an area read in their own unit; a text note is *not measured*, not 0; an older file is not called newer |

### Run on Revit 2024, 2026-12-27

Cards from main `dba1e2284`, on a new scratch model that was not saved as proof of anything; not workshared. Run by the session that had Revit open and
reported to the one that wrote this page, which had none. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| TY1 | Not run: it needs a named export setup | all of it |
| TY2 | **Part, PASS**, the CSV: held open, the file is named as still the old one; closed, it is written | the PDF |
| TY6 | **PASS.** A gable roof with a rooflight: gutter and fascia on the 2 eaves only. A type name the project has not got read NOTHING CHANGED: repaired, UF24 in [Group UF](group-uf.md) | - |
| TY10 | **PASS** | - |
| TY12 | **Part, PASS.** `REPORT_CENTROID`, `REPORT_LOCATION` and `REPORT_GEOMETRY_COMPLEXITY` answered in mm and as written | the other four |

Nothing here signs or promotes anything.

### Run on Revit 2024, 2026-12-27 (evening)

Cards from main `dba1e2284`, on a scratch project, changes kept in it. Run by the session that had Revit open and
written up by one that had none, from its replies. **No run here is a proof: nothing is signed or promoted.** A row
not named here did not run.

| ID | Result | Left |
|---|---|---|
| TY5 | **Part, PASS.** `list-cad-layer-names` v3 and `extract-cad-curves` v3 (both DRAFT) on a small DXF: 4 lines and a CIRCLE on one layer, one block holding a line on another. Layers listed *0, EVE-B, EVE-L*; the named layer made 5 detail lines (the circle with them); the same from an import in one view and from one in the whole model. **The block was not counted as a block**: `blocksNotRead 0` and its line came as an ordinary curve, so Revit had opened this simple block on import | a drawing whose block stays a block |
| TY7 | **Part, PASS.** `place-model-groups` v2 (DRAFT): a model group placed on a second level, read back on that level at offset 0, kept; a group name nothing has was REFUSED naming the groups there are | the case the row is about: a level type measured from the Survey Point, survey height not 0 |
| TY9 | **Part, PASS.** `select-openings` v4 (DRAFT) on openings in two straight walls and one curved wall, a floor and a roof: `found 5`, each under its kind (2 straight, 1 arc, 1 floor, 1 roof); a door was not counted | the ceiling and the beam |
| TY8 | **Part, PASS**, on main `7e257f02e` or `71e31e6d1`. A unit 40 mm above a slab read flat; over the slab's edge it read *OVERHANGING - 2 of 5*. The words for a unit inside the slab are being repaired in another session | the ducts of the version 3 proof |
| TY11 | **Part, PASS**, same builds. A door's own material changed Cherry to Copper and back, read back each time; a material not on it read NOTHING CHANGED; two materials of one name were refused. An unknown `leaveOut` says why but reads NOTHING CHANGED ([issue #2325](https://github.com/Ajmalpshaik/Heron-AI/issues/2325)) | a wall type and a door type sharing one material |
| TY12 | **Part, PASS**, same builds. `REPORT_CENTROID`, `REPORT_LOCATION`, `REPORT_DESIGN_OPTIONS` (none), `REPORT_JOINED_ELEMENTS` (none), `REPORT_GLOBAL_PARAMETERS` (none), `REPORT_GEOMETRY_COMPLEXITY` (a tag *could NOT be measured*) and `READ_MODEL_FILE_INFO` (2024 files, a missing one named) answered right | a cut element, a full-circle line, angle and area globals, an older and a newer file |

### Later run on Revit 2024, 2026-12-27 and 28 (eleventh batch)

Main `e45a55ae7`, scratch models and copies of Revit's own samples. Nothing is
signed or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| TY9 | **PASS**, complete: an opening by `hostId` in a ceiling and in a beam, both kept; `SELECT_OPENINGS` went 7 to 9 found, and 12 to 14 | - |
| TY11 | **PASS**, complete: a wall type of one layer and a door type sharing one material, both moved to Copper in one call: 1 layer and 1 parameter, 2 types edited; core, thickness and wrapping read back as they were | - |
