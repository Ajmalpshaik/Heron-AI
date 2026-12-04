# Needs checking — Group RS

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group RS - LIST_CAD_LAYER_NAMES and LIST_PAPER_SIZES: two new reads for questions that were handed a change - DRAFT until proved (2026-12-03)

**Tracked as GitHub issue [#1642](https://github.com/Ajmalpshaik/Heron-AI/issues/1642) since 2026-12-03** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** [row 158](../fragment-issues/section-5-rows-151-175.md), GitHub issue
[#954](https://github.com/Ajmalpshaik/Heron-AI/issues/954), worked in a cloud container with no Revit (session S37).
Three plain questions were declared on tools that change the model, so each resolved to a write by its exact
words ([D-86](../decisions/D-86.md)), and no read answered them:

- *"what layers are in this dwg"* and *"what layers are in this cad file"* on `EXTRACT_CAD_CURVES`. The new
  read [`list-cad-layer-names`](../../brain/fragments/list-cad-layer-names/fragment.yaml)
  (`LIST_CAD_LAYER_NAMES`, DRAFT v1) lists, file by file, the layers of every CAD file linked or imported -
  the subcategories Revit keeps under the file's own category, the rows of Visibility/Graphics > Imported
  Categories - and changes nothing.
- *"what paper sizes can i print"* on `SET_PRINT_SETTINGS`. The new read
  [`list-paper-sizes`](../../brain/fragments/list-paper-sizes/fragment.yaml) (`LIST_PAPER_SIZES`, DRAFT v1)
  names the printer chosen in File > Print, lists the paper sizes its driver offers in the driver's order, and
  the paper the current print setting uses; it sets and prints nothing.

The three sentences moved to the new reads. Both compile on 2020 to 2027 (`tools/check-fragments-compile.py`,
2026-12-03); measured main against the branch with `tools/score-routing.py --sentences` on lexical, nine
answers moved, all the wanted way, none the wrong way. **Nothing here has run in Revit.**

**Version 2, 2026-12-04 (session I5, row [5b-2132](../fragment-issues/row-5b-2132.md)):** given `layerNames`,
`LIST_CAD_LAYER_NAMES` also lists the line segments on those layers, both ends in millimetres - the request
*"list the coordinates of the lines on this cad layer"* moved to it from `EXTRACT_CAD_CURVES` (a MODIFY). Still
DRAFT; RS6 and RS7 are its owed pair. Compiled for 2020 to 2027 in a cloud container; nothing run in Revit.

**Where:** any release, the add-in from `main` once this merges (`python tools/heron-ready.py`). A **scratch copy**
of any project - never a working model. Both cards are READ: they open no transaction. RS1 to RS3 have a job file,
[`tools/jobs/cad-layers-paper-sizes-2026-12-03.yaml`](../../tools/jobs/cad-layers-paper-sizes-2026-12-03.yaml);
RS4 and RS5 are by hand, because the negative is a different printer chosen between the two runs.

| ID | Do this | Pass looks like |
|---|---|---|
| **RS1** | In the scratch copy, Insert > Import CAD one DWG into Level 1 with *Current view only* ticked, and Insert > Link CAD a second DWG into every view. Count each file's layers in Visibility/Graphics > Imported Categories. Then `LIST_CAD_LAYER_NAMES` with `cadName` empty | `cadFiles` 2; `layers` one line per file - the imported one *"imported, placed 1 time(s), current view only"*, the linked one *"linked"* - each listing exactly the layer names Imported Categories shows under it; `layerCount` their sum; `skippedImports` 0 **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** `list-cad-layer-names` and `list-paper-sizes` are DRAFT at version 1 with no proof block; no run is on `main`. Unchanged. **RUN 2026-12-03 - PARTLY, NOT STRUCK: imported files only, no LINKED one** (no Heron card links a CAD file; Insert > Link CAD is the owner's). Owner's laptop, Revit 2020, Heron session 17256, add-in 0.4.0.0, main 0e055742, scratch copy `Night Rig 1126` (`%TEMP%\heron-work\session-1203\nr`), CLI. Output `%TEMP%\heron-work\session-1203\out\`. The model's import *Typical Room WSHP* (1021762, placed in the model) plus *Linked Room WSHP.dwg* imported by `import-cad --apply` into *Level 1 HVAC Plan* with `thisViewOnly=true` (1021838 - an IMPORT despite its file name). `list-cad-layer-names cadName=`: `cadFiles` 2, `layerCount` 26, `skippedImports` 0, lines *"Typical Room WSHP (imported, placed 1 time(s)) - 13 layer(s): 0, A-DOOR, A-DOOR-FRAM, A-FLOR, A-GLAZ-CURT, A-GLAZ-CWMG, A-WALL, M-EQPM, M-HVAC-CDFF, M-HVAC-DUCT, M-HVAC-DUCT-CNTR, P-PIPE, P-PIPE-CNTR"* and *"Linked Room WSHP (imported, placed 1 time(s), current view only) - 13 layer(s): ..."* (same 13), `viewOnlyCount` [0, 1], `linkedCount` [0, 0]. Owed: a linked file (*"linked"*), and the Imported Categories count by eye. **2026-12-03 night (Revit 2024 build 24.3.60.12, Heron session 14440, add-in 0.4.0.0 built from main 0e055742, the owner's laptop):** `list-cad-layer-names` was signed on *Project1* - one import, *3D Duct & Equipment*, `cadFiles` 1, 11 layers; negative `cadName` *ZZZ NO SUCH DRAWING*: `cadFiles` 0, `layerCount` 0 - Signed as Ajmal PS on his standing word *"If it is proven, you can sign it"* (2026-12-03); the card stays DRAFT until the owner promotes it (commit 88b97679e). This item still needs a LINKED CAD file beside an import, and none is on this PC: still owed. |
| ~~**RS2**~~ | *Negative.* The same model, `cadName` "ZZZ NO SUCH DRAWING" | `cadFiles` 0, `layerCount` 0, `layers` empty, and a finding naming both files that ARE placed. **FAIL:** any layer listed **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** `list-cad-layer-names` and `list-paper-sizes` are DRAFT at version 1 with no proof block; no run is on `main`. Unchanged. **RUN 2026-12-03 - PASSED.** Owner's laptop, Revit 2020, Heron session 17256, add-in 0.4.0.0, main 0e055742, scratch copy `Night Rig 1126` (`%TEMP%\heron-work\session-1203\nr`), CLI. Output `%TEMP%\heron-work\session-1203\out\`. `cadName=ZZZ NO SUCH DRAWING`: `cadFiles` 0, `layerCount` 0, `layers` empty, *"No CAD file called or starting with 'ZZZ NO SUCH DRAWING' is placed in this model. The CAD files placed are: Typical Room WSHP, Linked Room WSHP"*. |
| **RS3** | The same model, `cadName` the first few letters of the linked file's name. Then Edit > Undo's list | Only the linked file's line, `cadFiles` 1. Nothing from any run in the undo list **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** `list-cad-layer-names` and `list-paper-sizes` are DRAFT at version 1 with no proof block; no run is on `main`. Unchanged. **RUN 2026-12-03 - PARTLY, NOT STRUCK.** Owner's laptop, Revit 2020, Heron session 17256, add-in 0.4.0.0, main 0e055742, scratch copy `Night Rig 1126` (`%TEMP%\heron-work\session-1203\nr`), CLI. Output `%TEMP%\heron-work\session-1203\out\`. `cadName=Linked` gave only *Linked Room WSHP* (`cadFiles` 1, 13 layers) - but that file is an IMPORT named "Linked", so this shows the name filter, not a linked file (owed with RS1's link). Undo list not looked at (the add-in counts a read before and after). |
| **RS4** | File > Print, choose a PDF printer, OK. Write down which, and the Size list in its Setup. Then `LIST_PAPER_SIZES` | `printerName` that printer; `sizeCount` the number of sizes Setup lists; `paperSizes` the same names in the same order; `currentPaper` the size Setup shows chosen; `unnamedSizes` 0 **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** `list-cad-layer-names` and `list-paper-sizes` are DRAFT at version 1 with no proof block; no run is on `main`. Unchanged. |
| **RS5** | *Negative - tracking.* File > Print, choose a DIFFERENT printer whose Size list differs, OK. Then `LIST_PAPER_SIZES` again, and Edit > Undo's list | `printerName` the second printer and `paperSizes` ITS list, not RS4's. Nothing in the undo list. **FAIL:** RS4's list again - the read does not follow the printer chosen **STILL OWED 2026-12-03 (R10, a cloud session, no Revit; docs only, nothing run, nothing signed).** `list-cad-layer-names` and `list-paper-sizes` are DRAFT at version 1 with no proof block; no run is on `main`. Unchanged. |
| **RS6** | *Version 2 (row [5b-2132](../fragment-issues/row-5b-2132.md), issue [#954](https://github.com/Ajmalpshaik/Heron-AI/issues/954), added 2026-12-04 by session I5 in a cloud container - nothing run).* RS1's scratch copy. Pick a layer of the imported file that holds straight lines (A-WALL in the owner's *Typical Room WSHP*), and in a plan view Measure, or read the X and Y of, two of its line ends. Then `LIST_CAD_LAYER_NAMES` with `cadName` that file's name and `layerNames` that layer, spelled as RS1's list gives it; then Edit > Undo's list | `segmentCount` the layer's straight segments (a polyline counted as its pieces); `segments` one line per segment, *"<file> \| A-WALL: (x, y, z) to (x, y, z)"* in millimetres, at most 200, two of them matching the ends measured to the millimetre; the file's layer line as in RS1; nothing drawn, nothing in the undo list. **FAIL:** any line drawn, or ends that do not match where the linework sits in the view |
| **RS7** | *Negative.* The same model, `layerNames` the same layer in the wrong case (*"a-wall"*) and *"NO SUCH LAYER"* | `segmentCount` 0, `segments` empty, and a finding for EACH name: *"No line on a layer called '...'"*. **FAIL:** A-WALL's lines listed for *"a-wall"* - layer names must match exactly, as `EXTRACT_CAD_CURVES` matches them |
