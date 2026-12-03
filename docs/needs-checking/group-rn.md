# Needs checking — Group RN

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-01 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group RN - CONVERT_CAD_TO_DIRECTSHAPE version 2: each skip counted for its own reason, and no empty direct shape left - DRAFT until proved (2026-12-01)

**Tracked as GitHub issue [#1608](https://github.com/Ajmalpshaik/Heron-AI/issues/1608) since 2026-12-01** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** [row 5b-2073](../fragment-issues/row-5b-2073.md), issue [#1483](https://github.com/Ajmalpshaik/Heron-AI/issues/1483).
On 2026-11-27, on Revit 2020, [`convert-cad-to-directshape`](../../brain/fragments/convert-cad-to-directshape/fragment.yaml)
version 1 converted none of a DWG import's 91 solids and said only `skippedSolids 91` - one number for every cause,
no line saying which. Version 2 counts each cause on its own - `noVolume` (no faces or a volume of 0), `insideOut`
(a volume below 0), `unreadable` (reading faces or volume threw), `refusedByRevit` (a real solid Revit would not
hold) - keeps `skippedSolids` as their total, says each one that is not 0 in `findings` with what to ask for, and
reads the first five skipped pieces back with their faces and volume. A shape Revit refuses is checked with
Revit's own `IsValidShape` and the direct shape made for it is deleted again; version 1 left it in the model, empty.

**What is done and what is not.** Worked in a cloud container with no Revit. Every fragment's C# compiles against
every release it claims, 2020 to 2027 (`python tools/check-fragments-compile.py`). **Nothing here has run in
Revit**, and why the 91 pieces were skipped is still not known - RN1 is what finds out. The card is DRAFT, version 2.

**Setup.** Update the checkout to the branch of this change (or `main` once it is merged), run
`python tools/heron-ready.py`, and start Revit 2020. Work on a **scratch copy** - `Night Rig 1126`, the copy of
Revit 2020's `Samples\rme_advanced_sample_project.rvt` in `%TEMP%\heron-work\night-1126` that holds the kept DWG
import id 1021762 - never a live project. Changes ON.

| # | Run | Look for |
|---|---|---|
| **RN1** | *Why the 91 were skipped.* Re-run the job of 2026-11-27: `python tools/batch-prove.py tools/jobs/night-1126-m9-cad-select-revit2020-2026-11-27.yaml` - the import 1021762, category Generic Models; the negative is the duct 392168 | `skippedSolids` equal to `noVolume` + `insideOut` + `unreadable` + `refusedByRevit`, and `findings` with one line for each of those that is not 0, saying what to ask for, and a line reading back the first five skipped pieces (faces and volume, or Revit's message). **Write which of the four the 91 were into row 5b-2073** - that is the finding this run owes. **The negative:** the duct gives `notAnImport 1 item(s) [392168]`, `skippedSolids 0`, a `findings` line saying nothing handed in is a CAD import, and nothing created **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** `convert-cad-to-directshape` is DRAFT at version 2 with no proof block, and no night run or later result for it is on `main` (git log: only the change itself, ed028c6). Unchanged. |
| **RN2** | *No empty direct shape is left.* Count the Generic Models in the model, run RN1's positive once by hand through `revit_change` and press **Keep**, count again | The difference is exactly `created`. If RN1 reported `refusedByRevit` above 0, this is the run that shows those left nothing behind; if it reported 0, say so here - the refusal path was then not reached, and a DWG Revit refuses part of is still owed **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** `convert-cad-to-directshape` is DRAFT at version 2 with no proof block, and no night run or later result for it is on `main` (git log: only the change itself, ed028c6). Unchanged. |
| **RN3** | *A DWG of real solids still converts.* Export a 3D view holding a few walls and a duct to DWG (`export-views-to-dwg`), import it into the scratch copy (`import-cad`, `thisViewOnly=false`), and convert it to Generic Models | `created` above 0, each new element selectable on its own and in Generic Models, the import still there, and the `findings` count line agreeing with `created`. **The negative:** the same import with a category that will not hold a direct shape (a view or annotation category) gives `refused`, a `findings` line naming Generic Models as one that will, and nothing created **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** `convert-cad-to-directshape` is DRAFT at version 2 with no proof block, and no night run or later result for it is on `main` (git log: only the change itself, ed028c6). Unchanged. |
| **RN4** | *A later release.* RN1 (or RN3 if the 2020 model will not open) on Revit 2024 or later, where an element id is 64-bit | The same counts and lines as on 2020; the ids in `findings` read as whole numbers **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** `convert-cad-to-directshape` is DRAFT at version 2 with no proof block, and no night run or later result for it is on `main` (git log: only the change itself, ed028c6). Unchanged. |

**After the runs:** write each result into this file - Revit release, model, date, what came back - and
strike an id at both ends (`~~**RN1**~~`) when it held. A failure stays, says what failed, and a wrong piece
of code becomes a row in the register.
