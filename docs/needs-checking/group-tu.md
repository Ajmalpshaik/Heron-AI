# Needs checking — Group TU

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-22 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group TU - tools that could have lost work: files, whole-model settings and half-made changes - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Tracked as GitHub issue [#2128](https://github.com/Ajmalpshaik/Heron-AI/issues/2128) since 2026-12-22** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** these tools could close a model without saving it, write over a file, turn a setting back on every category, or leave half a change behind a refusal. Found by reading; each now refuses or puts things back. They come first among the tools.

**What has been checked, and where:** without Revit only, in cloud sessions: every changed tool compiles for each Revit release it claims, and the test suites that name it ran. **What ran in Revit since is in the results below, and nothing here is a proof.**

**Where:** Ajmal PS's PC, on a scratch copy or a sample model - never a working model. Revit 2024 unless a row names another release.

**First:** merge, build and reinstall the add-in, close Revit and open it again (row 1 of [Group TT](group-tt.md)).

| ID | Do this | Pass looks like |
|---|---|---|
| ~~**TU1**~~ | `COMPARE_MODELS` version 3: scratch model A in front, B also open with one new wall NOT saved; compare A with B's file | B stays open and the wall is still there; the first line says B was compared as it stands |
| **TU2** | `UPGRADE_FAMILY_FILES` version 2 (Publish): two family files of the same name in two folders, and one of them also in the destination | One is upgraded; the other, and the original in the destination, are left and named. **Positive:** two different names - both upgraded |
| **TU3** | `ADD_PROJECT_PARAMETER` version 4 (Admin): a parameter bound as INSTANCE to Walls; ask for it as TYPE on Doors | Refused, and Walls still has it as instance. **Positive:** as instance on Doors - added, Walls unchanged |
| **TU4** | The five transfer tools (line styles, materials, project parameters - Admin, view filters, views), and `TRANSFER_OBJECT_STYLES_BETWEEN_DOCUMENTS` version 3: two open projects with like names, one of them also linked | Part of the name alone is refused and names both; the full name copies from the right one; the linked model is never the source. Object styles: a category that is Solid in the source and dashed here ends Solid |
| ~~**TU5**~~ | `REMOVE_VIEW_FILTER` version 2: a filter used only by a view template | It is not deleted; the template is named. **Positive:** a filter on one plain view is removed |
| **TU6** | `SET_VIEW_WORKSET_VISIBILITY` version 3, workshared copy: a mistyped workset name with *hide the others* | Refused, nothing hidden. **Positive:** the right name - only that workset shows |
| ~~**TU7**~~ | `SET_MEP_INSULATION` version 3: an insulated duct and an insulation type Revit refuses for it | The old insulation is still there and the refusal is said. **Positive:** a type it takes - replaced |
| **TU8** | `FILLET_LINES` version 2: a radius too big for two lines | Refused and both lines as they were. **Positive:** two detail lines in a named style - filleted, still detail lines, same style |
| **TU9** | `SET_VIEW_CROP` version 3: an uncropped plan and a crop shape Revit refuses | The plan is still uncropped. **Positive:** a rectangle crops it |
| ~~**TU10**~~ | `SET_SCHEDULE_SORT_GROUP` version 3: a sorted schedule, ask for five sort fields | Refused, and its own sort is as it was. **Positive:** two fields - sorted by both |
| **TU11** | `SET_PRINT_SETTINGS` version 2: only list the paper sizes, looking at the Print dialog before and after; then save under a name already taken | The dialog is the same; the taken name is refused before anything changes. **Positive:** A3 landscape under a new name - saved |
| **TU12** | `COPY_ROUTING_PREFERENCES` version 2: copy between two pipe types; then from a type holding a fitting the target refuses | Both dialogs match; in the second, the target's own rules are as they were and the refusal is named |
| **TU13** | `CREATE_BEAM_SYSTEM`, `CREATE_PROPERTY_LINE` (Revit 2027), `CREATE_PIPE_SEGMENT`, `PLACE_ACCESSORY_ON_RUN`, all version 2 or later: ask each for something Revit refuses (a spacing of 0; a start at *99000000000,0*; sizes *hello* with a new schedule name; an upright alarm check valve on a LEVEL pipe) | Nothing stays: no beam system, no line, no new schedule in Pipe Settings, and the pipe is not cut. **Positive:** a good value for each, and the valve on a riser drawn up and one drawn down. **The valve goes on in [Group UX](group-ux.md)**, version 8 |
| ~~**TU14**~~ | `LINK_FILES` version 4: a Revit file that shares no coordinates, linked *by shared coordinates*, then origin to origin | The first is refused and leaves nothing in Manage Links; the second links |
| **TU15** | `EDIT_TOPOSOLID` version 4, Revit 2025: an excavation that does not touch the ground | 0 edited, and it says it cannot cut it. **Positive:** one that does - cut |
| **TU16** | `OFFSET_LINE_CHAIN` version 2 and `SHOW_ANALYSIS_HEATMAP` version 2: an offset Revit refuses; a 3D view whose template holds the display style | No stray line is left; the heat map says why nothing shows and where to set it. **Positive:** one good run of each |
| ~~**TU17**~~ | A file already in the folder ([row 5b-2420](../fragment-issues/row-5b-2420.md)). `UPGRADE_FAMILY_FILES` version 3 (Publish): two family files, and a destination that already holds another file named as the first; then the same with `overwrite=false`. `EXPORT_FAMILIES` version 4 (Publish): one family into a folder, the same again, then with `overwrite=false` | Both replace the file and say *REPLACED 1 file(s) that already stood in the folder*, with its path; the other family is upgraded and not named there. **Must refuse**, with `overwrite=false`: the file is left as it was, no new numbered backup beside it, and named with what to do; the other family is still upgraded |

### Run on Revit 2024, 2026-12-27

Cards from main `dba1e2284`, on a new scratch model that was not saved as proof of anything; not workshared. Run by the session that had Revit open and
reported to the one that wrote this page, which had none. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| TU2 | **Part, and one half FAILED.** Two sources of one name: one upgraded, the other left and named. Two different names: both upgraded, 21 seconds for a 2011 family. **FAILED:** another file of that name already in the destination was replaced and the reply did not say so: repaired as version 3, TU17 | a source file that itself stands in the destination |
| TU5 | **PASS.** On a view template too: not deleted, the template named. On one plain view: removed. On no other view: deleted from the project | - |
| TU7 | **PASS** | - |
| TU8 | **Part, PASS.** Radius 9000 REFUSED with the reason; 300 filleted | the line style named and read back |
| TU9 | **Part, PASS.** Cropped round elements. A typed shape is version 4: UG20 in [Group UG](group-ug.md) | an uncropped plan and a shape Revit refuses |
| TU10 | **Part, PASS.** Two fields: sorted by both. Five fields: refused because one is no column of it, its own sort kept | five that are all columns |
| TU11 | **Part, PASS.** Listed; A3 landscape saved; the same name again REFUSED | the Print dialog, before and after |
| TU12 | **Part, PASS**, the first half | a fitting the target refuses |
| TU13 | **Part, PASS.** Beam spacing 0 REFUSED, 1000 made 3 beams. Pipe sizes *hello*: nothing created; a good one, 18 sizes | the property line (Revit 2027). The valve on a pipe: PASS on 2026-12-28, UX1 to UX3 in [Group UX](group-ux.md) |
| TU14 | **PASS**, on a scratch copy of one of Autodesk's samples. By shared coordinates: REFUSED with Revit's reason, nothing left. Origin to origin: linked and read back | - |
| TU16 | **Part, PASS.** An offset of 300 read back; 0 REFUSED | the heat map |
| TU17 | **Part, PASS**, from branch `session/FIXREV-20261227` at `82e791a1c`: `UPGRADE_FAMILY_FILES` version 3 as it was then, leaving files unless told: 2 files standing there left and named, sizes and times unchanged; with `overwrite=true`: *REPLACED 2 file(s)*, Revit keeping numbered backups of the old ones. It has since gone back to replacing them unless told not to. At `b2ad1009d`, `EXPORT_FAMILIES` version 4: saved; the same again, *REPLACED 1 file(s)* with its name; with `overwrite=false`, REFUSED. At `545cb0aad`, `UPGRADE_FAMILY_FILES` as it now stands: `overwrite` left out, replaced and named; false, the file untouched and named, NOTHING CHANGED | one file already there beside another that is not, in one upgrade |

Nothing here signs or promotes anything.

### Later run on Revit 2024, 2026-12-27 (third batch)

Main `7e257f02e` or `71e31e6d1`, a scratch project, by hand through Heron. No proof: nothing is signed or
promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| TU5 | **PASS.** A filter used only by a view template was NOT deleted and the template was named; on one plain view it was removed | - |
| TU8 | **Part, PASS.** A 5000 mm radius was refused with both lines as they were; 100 mm filleted | the line style named and read back |
| TU9 | **FAIL** on main: a typed boundary is ignored. Repaired in pull request #2360, not run there yet | the row, on the repair |
| TU10 | **PASS.** Five sort fields refused and the schedule's own sort put back; two fields sorted by both | - |
| TU11 | **Part, PASS.** Listing paper sizes changed nothing by Revit's count; a name already taken was REFUSED before anything was set | the Print dialog, looked at before and after |
| TU12 | **Part, PASS.** 6 rules copied between two pipe types; an unknown source REFUSED | the second half, a fitting the target refuses |
| TU16 | **Part, PASS**, the `OFFSET_LINE_CHAIN` half: an offset past the shape was refused by Revit with no stray line; 50 and 400 mm kept | the heat map, with another session |

### Later run on Revit 2024, 2026-12-27 (fourth batch)

A scratch project, by hand through Heron, each row on the commit it names. No proof: nothing is signed or
promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| TU1 | **PASS**, `831bc8597`. B open with unsaved work was compared as it stands, left open, and that was said (22 s, 124 walls added) | - |
| TU2 | **FAIL** on one part, `831bc8597`: a `Z.rfa` already in the destination was REPLACED (Revit kept `Z.0001.rfa`). The second file of one name was left and named, and a missing destination folder was refused. That is [row 5b-2420](../FRAGMENT-ISSUES.md), repaired in pull request #2360 | the re-test on the repair |
| TU7 | **PASS** (commit not named): a pipe insulation type on an insulated duct was refused and the old one kept; a good one replaced it. The words hold a literal `\r\n` | - |
| TU13 | **Part, PASS** (commit not named): a beam system at 0 refused, at 1000 made 3; a segment with *hello* refused with no new schedule left | the property line. The alarm check valve: PASS on 2026-12-28, UX1 to UX3 in [Group UX](group-ux.md) |
| TU14 | **PASS**, `831bc8597`: by shared coordinates refused with Revit's reason and nothing left; origin to origin linked | - |

### Later run on Revit 2024, 2026-12-27 (fifth batch)

Main `831bc8597` unless a row names another head, a scratch project, by hand through Heron. No proof:
nothing is signed or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| TU4 | **Part, PASS.** A linked, not open project is never the source: 5 tools refused, naming the open ones; from a second project, like names were left as they were | like names of two open projects (a third such project is needed), project parameters (a shared parameter file) |
| TU12 | **Part, PASS**, the second half: PVC rules copied; *Segments, Elbows* only; an unknown source refused; a pipe type as the source for a duct refused by its kind | a fitting the target refuses |
| TU16 | **FAIL**, the heat map: `SHOW_ANALYSIS_HEATMAP` after `READ_ELEMENT_PARAMETERS` was rolled back with a cast error; no card hands it a table of numbers, so a modeller can never run it. Another session takes it up | the heat map, on the repair |

### Later run on Revit 2024, 2026-12-27 and 28 (eleventh batch)

Main `e45a55ae7`, scratch models and copies of Revit's own samples. Nothing is
signed or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| TU17 | **PASS**, complete: one file already there and one not. With `overwrite=false`, 1 upgraded and 1 left out by name; with true, *REPLACED 2*, named | - |

### Run on Revit 2024, 2026-12-28, thirteenth batch

Scratch models and copies of Revit's own samples. Each row names its commit. Nothing is signed
or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| TU13 | **Part** (main `869639d19`). `PLACE_ACCESSORY_ON_RUN` with Revit's library alarm check valve: on 100 mm risers drawn up and down **PASS**, joined to both halves. On a **level** pipe **FAIL**: kept, the pipe cut and one side open, not refused, with untrue size words from the valve's 2 trim ports. Repaired since: `PLACE_ACCESSORY_ON_RUN` version 8 ([row 5b-2630](../fragment-issues/row-5b-2630.md)), seen right on Revit 2024, Group UX | the property line (Revit 2027) |

### Run on Revit 2024, 2026-12-28, fifteenth batch

Scratch models and copies of Revit's own samples. Each row names its commit. Nothing is signed
or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| TU12 | **Part, PASS**, the first half again (main, commit not named): `COPY_ROUTING_PREFERENCES` from one pipe type to another, 6 rules, read back | a fitting the target refuses |
