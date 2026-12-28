# Needs checking — Group VC

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-28 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group VC - lists that say which ones, and reasons that are told, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Tracked as GitHub issue [#2538](https://github.com/Ajmalpshaik/Heron-AI/issues/2538) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** each was seen on Revit 2024 on 2026-12-28, on a scratch model, or found by reading the code after it, and repaired the same day
by a session with no Revit. What ran since is at the end. **Nothing here is a proof.**

**What was checked without Revit:** the eleven cards compile for Revit 2020 to 2027, and ten of them ran whole against a stand-in model in
[`tests/test_the_reason_is_told.py`](../../tests/test_the_reason_is_told.py). `EDIT_CURTAIN_GRID_SEGMENTS` was read as text only. What the
server says is in [`tests/test_read_door.py`](../../tests/test_read_door.py) and
[`tests/test_release_wall.py`](../../tests/test_release_wall.py).

**Where:** a copy of one of Revit's own samples or a new scratch model, **never a real job model**. Revit 2024 first.

**How the calls are written:** `[ ]` is what to fill in from the model. A length is in millimetres. *Ids by hand* means `revit_read`
`FILTER_ELEMENTS_BY_ID` with `elementIds=[ ]` first, and then the change with `expect_from=filter-elements-by-id`.

| ID | Do this | Pass looks like |
|---|---|---|
| **VC1** | **Which rooms are not enclosed** ([row 5b-2720](../fragment-issues/row-5b-2720.md)). `revit_read` `SELECT_UNENCLOSED_ROOMS` in a model where some rooms are enclosed and more than three are not. Then `REPORT_FAMILY_FORMS` in a family with a few forms, and any read whose reply said *printed under* before | The rooms that are not enclosed are listed by name under their own heading. *Printed under* is said only where the other place holds exactly those lines. Where it holds more, the numbers it gives there are the right lines: **count three of them by hand** |
| **VC2** | **The tool that does it here** ([row 5b-2721](../fragment-issues/row-5b-2721.md)). Revit 2024: `revit_change` `CREATE_TOPOSURFACE`, `mode=toposurface`, `pointsMm=0,0,0; 10000,0,0; 10000,10000,500; 0,10000,0`. Revit 2020: `CREATE_TOPOSOLID`, the same `pointsMm`, `level=[ ]` | **Must refuse** both, before anything is sent to Revit. The first says *On Revit 2024, CREATE_TOPOSOLID makes the ground from the same points*, the second *On Revit 2020, CREATE_TOPOSURFACE makes the ground*. Neither says *by hand* |
| **VC3** | **A global parameter's value in the project's units** ([row 5b-2722](../fragment-issues/row-5b-2722.md)). A length global at 1500 with nothing labelled by it: `revit_change` `SET_GLOBAL_PARAMETER`, `parameterName=[ ]`, `newValue=length 1800`. Then one with a dimension labelled by it. Then a number (`newValue=number 2.25`) and a yes or no (`newValue=yesno true`). Then one that a formula works out | *changed from 1500 mm to 1800 mm*, or as the project shows a length; *0 dimension(s) labelled by it*, *nothing in the model moved*. The second: *1 dimension(s)*, and the dimension reads 1800 in Revit. A number with no unit; *No* to *Yes*. **Must refuse** the last, with the formula named, under `refused` |
| ~~**VC4**~~ | **A pinned curtain grid line** ([row 5b-2723](../fragment-issues/row-5b-2723.md)). A curtain wall whose type makes its own grid lines, 9000 long. `revit_read` `REPORT_CURTAIN_ELEMENTS`. `revit_change` `MOVE_CURTAIN_GRID_LINE`, `direction=vertical`, `lineAt=[a pinned line's distance from the report]`, `move=300`. `EDIT_CURTAIN_GRID_SEGMENTS`, `direction=vertical`, the same `lineAt`. Then ids by hand with the line's id, `SET_PIN_STATE`, `pinned=false`; then the move again | The report gives each line's id, its distance, and *pinned*; two distances agree with an aligned dimension from the wall's start. **Must refuse** both changes, *the vertical line at ... mm (id ...)*, *SET_PIN_STATE, by that id*. Then the pin is off, read back, and the line moves 300. **If Revit does not let it go, write down its words** |
| ~~**VC5**~~ | **A curved curtain wall.** `REPORT_CURTAIN_ELEMENTS` on one drawn as an arc | The ids of its lines, which are pinned, and *no distance along the wall - that is measured on a straight curtain wall only* |
| **VC6** | **Pinned and not pinned** ([row 5b-2509](../fragment-issues/row-5b-2509.md)). `SET_PIN_STATE`, `pinned=true`, on two walls and one element that Revit does not let be pinned, if one is found | Two are pinned. What is left out is told with Revit's words and its id. With every one pinned already: *NOTHING CHANGED*, and no refusal |
| **VC7** | **Worksets** (row 5b-2509). `SET_ELEMENT_WORKSET`, `worksetId=[ ]`, on two walls in a model that is not workshared; then in a detached scratch copy that is, with one element of a group among them | **Must refuse** the first: *this model is not workshared, so it has no worksets*, both ids. In the second the walls move, and the group's element is told with its reason |
| **VC8** | **Hidden in the view** (row 5b-2509). `HIDE_ELEMENTS`, `permanent=false`: a sheet as `view` with its title block and a duct; the sheet with the duct alone; a schedule as `view`; a plan with two ducts; the same two again; then twice with `permanent=true` | The title block hidden, the duct *is not drawn on this sheet*. **Must refuse** the second and the third: *Nothing was hidden in ...*, and the schedule told by its name and *takes no temporary hide*. The plan: both hidden, no reason given; again, NOTHING CHANGED, *hidden in this view already*, both ids. The first call with `permanent=true` hides them for good, and the second is NOTHING CHANGED |
| **VC9** | **A look of its own** (row 5b-2509). `OVERRIDE_GRAPHICS_IN_VIEW`, `overrides=halftone=true`, `linksOnly=true`, on two ducts and a linked model; then on the ducts alone. `COLOR_BY_PARAMETER`, `parameterName=System Name`, `colourBand=vivid`, in a plan and in a schedule | The link halftone, the two ducts *not a linked model, and only links were asked for*, with their ids. The ducts alone: none changed, the same reason. The plan coloured. **Must refuse** the schedule: *NOTHING WAS COLOURED*, and no legend |
| **VC10** | **Views** (row 5b-2509). `APPLY_VIEW_TEMPLATE`, `templateId=[a plan's template]`, `views=[a plan, a schedule, a view template]`. `CREATE_3D_VIEW`, `viewFamilyTypeId=[3D View]`, `name=[the name of a 3D view of the same type]`, then a free one | The plan takes it. The schedule and the template are told apart, each with its reason and id. The 3D view is made and the reply says the name it really has, and why; the free name is used. **A name is in use only among the views of the same 3D view type:** Revit takes one that a view of another type has |
| **VC11** | **Revit 2020.** VC3, VC4, VC8 and VC9 again, one call that works and one that is refused each | As on Revit 2024 |

### Run on Revit 2024, 2026-12-28

By the parent session through Heron at `aba66022b`, on a scratch model. One check failed, the same hide twice in VC8; it was repaired and passed at `89db4eae2`. A check not named here has not run.

| ID | Result | Left |
|---|---|---|
| VC1 | **Part, PASS.** 42 candidates, 15 not enclosed, listed by name under their own heading | three lines that a reply gives by number, counted by hand; `REPORT_FAMILY_FORMS` |
| VC2 | **Part, PASS** on Revit 2024: the refusal names CREATE_TOPOSOLID, and nothing was sent to Revit | the Revit 2020 half |
| VC3 | **Part, PASS.** 1500 to 1800 mm, *0 dimension(s) labelled by it ... nothing in the model moved*. A number from 0 to 2.25, with no unit. *No* to *Yes* | one with a dimension labelled by it; one that a formula works out |
| VC4 | **PASS.** Both changes REFUSED on the pinned line at 3000 mm, with its id. SET_PIN_STATE by that id took the pin off. The line then moved to 3300 with its 2 mullions, and the report reads 3300 and no longer *pinned* | |
| VC5 | **PASS** | |
| VC6 | **Part, PASS.** Two walls pinned; again, NOTHING CHANGED | an element that Revit does not let be pinned |
| VC7 | **Part, PASS.** The model that is not workshared: REFUSED, with both ids | the workshared copy |
| VC8 | **Part, PASS.** The sheet with the duct alone, the schedule, and the plan. **The same hide twice: FAIL** at `c82105f8e`, two floors in a plan. With `permanent=false` the second call read KEPT, `hidden` 2, *1 modified (Views 1)*; with `permanent=true` KEPT, `hidden` 2, though Revit reported no change. Revit answers that an element hidden already can be hidden. Repaired: the card asks first whether it is hidden. **Run again at `89db4eae2`: PASS on both roads.** Two elements hidden for now and two hidden for good, each asked again: NOTHING CHANGED, *2 element(s) not hidden - it is hidden in this view already*, with the ids | hidden for now and then for good; the sheet with its title block and a duct |
| VC9 | **Part, PASS.** The ducts alone with `linksOnly`: REFUSED, with both ids. The plan coloured, the schedule REFUSED | a linked model |
| VC10 | **Part, PASS.** The plan took the template; the schedule was left out with its reason and id. A 3D view with a free name, and one with a name in use: made as *3D View 1*, *Name must be unique*. A name that a view of another 3D view type has was taken by Revit, and read back | a view template in the list |

### Run on Revit 2024, 2026-12-28, fifteenth batch

Scratch models and copies of Revit's own samples. Each row names its commit. Nothing is signed
or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| VC8 | **Part, PASS** (at `89db4eae2`): two walls hidden for now and then for good: KEPT, 1 modified; for good again NOTHING CHANGED, both named *hidden in this view already* | the sheet with its title block and a duct |
