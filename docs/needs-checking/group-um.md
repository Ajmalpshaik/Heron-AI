# Needs checking — Group UM

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-27 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group UM - answers that did not say what happened, and a material swap that lost the core, repaired on 2026-12-27 - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Tracked as GitHub issue [#2399](https://github.com/Ajmalpshaik/Heron-AI/issues/2399) since 2026-12-27** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** each of these was seen in a real Revit 2024 and repaired the same day with no Revit. What ran since is at the end.
**Nothing here is a proof.**

**Where:** **a new scratch model only, never a real job model.** Revit 2024 first; UM1 and UM11 once more on Revit 2020 and on the
newest release you have.

**How the calls are written:** each line of `values` is one `name=value`. `[ ]` is what to fill in from the scratch model. The
elements are selected first.

| ID | Do this | Pass looks like |
|---|---|---|
| ~~**UM1**~~ | **A size that is not in the list, and one that is so already.** `revit_change` `SET_MEP_SIZE` ([row 5b-2456](../fragment-issues/row-5b-2456.md), [row 5b-2457](../fragment-issues/row-5b-2457.md)): a Rigid Metal Conduit, `width=0`, `height=0`, `diameter=40`, then `41`, then `41` again; a pipe, one size of its segment twice; a cable tray, `width=310`, `height=0`, `diameter=0` | **Must refuse** 40: *nearest are 35 and 41 mm*. 41 is KEPT, and again NOTHING CHANGED; the pipe the same. For the tray **write down** what the reply says and the sizes in Electrical Settings > Cable Tray Settings > Size |
| **UM2** | **A move that cannot be.** `MOVE_ELEMENTS` ([row 5b-2445](../fragment-issues/row-5b-2445.md)): a desk whose Elevation from Level is greyed out, `offset=0,0,40`; the same with a unit that can move; the desk with `toPoint=[its x],[its y],40` | The desk alone, both ways: *Nothing moved, so nothing was kept*, NOTHING CHANGED. Together: KEPT, 1 moved, 1 did not |
| ~~**UM3**~~ | **Up to the ceiling.** `MOVE_TO_RAY_HIT` ([row 5b-2453](../fragment-issues/row-5b-2453.md)): `view3d=[a 3D view that shows the ceiling]`, `direction=0,0,1`, `maxDistance=5000`, `offsetAlongRay=0`: the same desk, then an air terminal, then both | The desk is in `notMoved` with where it was sent, where it stands and *its Elevation from Level is read-only*. The air terminal stands on the ceiling |
| ~~**UM4**~~ | **On the grid.** `SNAP_TO_GRID` ([row 5b-2453](../fragment-issues/row-5b-2453.md)): `anchor=0,0,0`, `spacingX=600`, `spacingY=600`: a free desk; then a member of a model group, alone and with the free desk | The free one is on a grid point. The member is in `blocked`; alone it reads NOTHING CHANGED |
| **UM5** | **How far off.** `revit_read` `CHECK_SURFACE_FIT` ([row 5b-2446](../fragment-issues/row-5b-2446.md)), downwards: a unit sunk in a slab, one standing on it, one 40 mm above it | *INSIDE* the slab, named; *is against* it; *40 mm above* it. Never *sits flat* for the first |
| **UM6** | **Not a CAD file.** `EXTRACT_CAD_CURVES` ([row 5b-2447](../fragment-issues/row-5b-2447.md)) with a wall as the CAD file | **Must refuse,** and it names LIST_CAD_LAYER_NAMES |
| **UM7** | **A railing with no host.** `EDIT_RAILING` ([row 5b-2451](../fragment-issues/row-5b-2451.md)), a hosted and a free railing, with a reset and another type; then the hosted one, a reset alone, twice | The free one is refused whole and keeps its type. The reset alone reads NOTHING CHANGED |
| **UM8** | **A name Revit refuses.** `FRAME_ELEMENTS_IN_CAMERA` ([row 5b-2452](../fragment-issues/row-5b-2452.md)) with `viewName=Bad: name` | One line, and no *Parameter name* |
| **UM9** | **A wall is no ceiling.** `revit_read` `READ_CEILING_GRID` ([row 5b-2454](../fragment-issues/row-5b-2454.md)) with a wall | *is not a ceiling - it is in Walls* |
| **UM10** | **Many ids.** `DELETE_ELEMENTS` ([row 5b-2455](../fragment-issues/row-5b-2455.md)), `dry_run`, on more than a hundred elements with a count of 1 | **Must refuse:** the count, the categories, twenty ids and *and N more*. Nothing is deleted |
| **UM11** | **A swap that leaves the core.** `REPORT_COMPOUND_STRUCTURE`, `REPLACE_MATERIAL` ([row 5b-2458](../fragment-issues/row-5b-2458.md)), then the report again: a wall type with one core layer, a finish and then the core's own material; a floor with a finish; a roof whose insulation is ticked Variable and slopes; a wall type split into regions, with a reveal, and with a sweep that holds the old material | Only the material differs. The core starts and ends at the same layers, Variable is still ticked and the slope is as it was, the regions and the reveal are there. The sweep is named and left alone. **Write down** anything after *but Revit would not say* |
| **UM12** | **A size that loses a solid.** `FLEX_FAMILY` ([row 5b-2462](../fragment-issues/row-5b-2462.md)) on a scratch family: an extrusion with its start and end on two parameters, `trials=EStart=0; EEnd=100 \| EStart=200; EEnd=200 \| EStart=500; EEnd=900`, with no backslash; the same with a second extrusion whose Visible follows a Yes/No parameter, off in one trial; then two types, one with both at 200, and `trials=types` | The second line starts *1 solid DISAPPEARS (Extrusion id ...)* and ends NOT HELD, and so does that type's; the summary begins with it. The other sizes hold, the hidden extrusion is not named, and every value is back |

### Run on Revit 2024, 2026-12-27

A scratch project, at `708039752`, and UM11 at `aeb215d78`. MOVE_ELEMENTS was version 12 there; 13, with
#2360's words for a member of a group beside it, ran at `1979eaecf`.

| Check | Result |
|---|---|
| UM1 | **Part, PASS.** The conduit: 40 refused with *nearest are 35 and 41 mm*, 41 KEPT, 41 again NOTHING CHANGED. A pipe twice and the tray: NOT RUN |
| UM2 | **PASS.** Also: a duct up and down, KEPT; a pinned member of a group named, NOTHING CHANGED. Version 13: a duct in a model group with the desk, `offset=0,0,40`: *0 moved*, *2 did not move*, the duct in `heldInGroup` with the group's id, nothing kept, NOTHING CHANGED; the duct alone the same. An id that is no model element: refused whole |
| UM3 | **PASS.** The desk in `notMoved`, nothing kept; a diffuser to 2600, KEPT. Both in one call: NOT RUN |
| UM4 | **Part, PASS.** A free desk, KEPT. The member of a group: NOT RUN, because no tool makes a group |
| UM5 | **PASS.** Three INSIDE the floor; one *is against*; one *39.9 mm above*, placed at 40 |
| UM6 | **NOT RUN.** The tool asks for more inputs first |
| UM7 | **PASS** |
| UM8 | **PASS** |
| UM9 | **PASS** |
| UM10 | **PASS.** 124 walls, 4,211 characters for the whole reply |
| UM11 | **Part, PASS.** Four wall types, their finish and one core layer, and a floor, its finish and its core: only the materials differ, the core stays, and the same swap again reads NOTHING CHANGED. No *would not say*. Two roofs whose shape was edited: core and volume as they were. A roof with a layer ticked Variable, the split regions and the sweep: NOT RUN. The answer when every type had to be put back: NOT RUN, because no known type in Revit brings it about; it has run on a stand-in only, and nobody owes it by hand |
| UM12 | **PASS,** version 9 before it was merged here, on a family of 55 solids: the first finding *1 of 3 trial(s) DO NOT WORK - trial 2 (EStart=200, EEnd=200): 1 solid DISAPPEARS (Extrusion id 6273)*, that line NOT HELD with 54 solids, 55 in the others, values back. An extrusion hidden by its Yes/No parameter: 55 solids, not named, and only the flat one named when both are in one trial. Types: *2 of 3 type(s) DO NOT WORK*, on those types' own lines, the third clean. Beyond what is asked: an array whose count follows a length gave 58, 60 and 57 solids at 300, 500 and 200 and none was named; at 800 with the flat extrusion only that one was, and the family came back whole |

### Run on Revit 2024, 2026-12-27, branch of pull request #2401 at `aba5a4ff7`

Nothing is signed or promoted.

| ID | Result | Left |
|---|---|---|
| UM1 | **Part, PASS.** A pipe: 50 KEPT, 50 again NOTHING CHANGED. A cable tray: 310 and 320 KEPT and read back, with no word that they are not in the list - another session has that | the sizes in Cable Tray Settings, written down |
| UM3 | NOT RUN: both in one call | that |
| UM4 | **PASS.** `GROUP_ELEMENTS` does make a group, though the page says no tool does. The member alone: NOTHING CHANGED, in `blocked`; the member with a free desk: only the free desk moved | - |
| UM6 | **Part.** A wall as the CAD file: nothing made and `LIST_CAD_LAYER_NAMES` named, but the outcome reads NOTHING CHANGED, not REFUSED ([issue #2325](https://github.com/Ajmalpshaik/Heron-AI/issues/2325)) | the outcome word |
| UM11 | NOT RUN: a Variable layer, split regions and a sweep - no tool makes them, it needs a hand | all three |

### Run on Revit 2024, 2026-12-28, thirteenth batch

Scratch models and copies of Revit's own samples. Each row names its commit. Nothing is signed
or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UM3 | **PASS**, both in one call (main `71d1ffeda`): the desk in `notMoved` with where it was sent, where it stands and *its Elevation from Level is read-only*; the diffuser at 2700 | - |

### Run on Revit 2024, 2026-12-28, fourteenth batch

Scratch models and copies of Revit's own samples. Each row names its commit. Nothing is signed
or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UM1 | **PASS**, complete (main `60ce409fc`). A ladder tray 300 x 100: width 310 KEPT and named as a size *Cable Tray Settings* does not list, with 300 and 450 as the nearest; 310 again NOTHING CHANGED, still named; 450 x 100 KEPT with no word; 310 x 105 both named and read back. A pipe: 32 KEPT, again NOTHING CHANGED, 33 REFUSED, *nearest are 32 and 40 mm* | - |
| UM4 | **PASS** again (main, commit not named): the member of a group is named as *in a group* and not moved, and alone reads NOTHING CHANGED, as the row says | - |
| UM6 | **Part** (main, commit not named): the right words, but the outcome reads NOTHING CHANGED and not REFUSED ([row 5b-2447](../fragment-issues/row-5b-2447.md), [issue #2325](https://github.com/Ajmalpshaik/Heron-AI/issues/2325)) | the outcome word |
