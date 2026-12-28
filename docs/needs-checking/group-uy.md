# Needs checking — Group UY

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-27 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group UY - everyday tools say what they really did, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Tracked as GitHub issue [#2513](https://github.com/Ajmalpshaik/Heron-AI/issues/2513) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** each was seen on Revit 2024 on 2026-12-28, on a scratch model, or found in the code beside one that was, and repaired the
same day by a session with no Revit. What ran since is at the end. **Nothing here is a proof.**

**What was checked without Revit:** the twelve cards compile for Revit 2020 to 2027, and the C# of `CREATE_LEVELS`,
`COPY_PARAMETER_VALUE` and `DISTRIBUTE_ALONG_RUN` ran against a stand-in model in
[`tests/test_levels_and_copied_values_run.py`](../../tests/test_levels_and_copied_values_run.py). For the other nine the code was read as
text only, in [`tests/test_everyday_tools_say_what_they_did.py`](../../tests/test_everyday_tools_say_what_they_did.py).

**Where:** a copy of one of Revit's own samples or a new scratch model, **never a real job model**. Revit 2024 first.

**How the calls are written:** `[ ]` is what to fill in from the model. A length is in millimetres.

| ID | Do this | Pass looks like |
|---|---|---|
| ~~**UY1**~~ | **A spacing that fits exactly.** `revit_change` `DISTRIBUTE_ALONG_RUN` ([row 5b-2640](../fragment-issues/row-5b-2640.md)): `run=[a straight duct 6000 long]`, `symbol=[a family that stands on a level]`, `spacingMm=1500`, `startOffsetMm=0`. Then `spacingMm=2000` on a run of 7300 | Five, *The spacing fits exactly - nothing is left over*, `leftoverMm` 0. Then four, 1300 mm left over. Version 1 placed four of the five and called 1500 mm left over |
| ~~**UY2**~~ | **At the run's height.** The same family along a level duct at 3000 mm ([row 5b-2641](../fragment-issues/row-5b-2641.md)). Read where each one stands in Revit | All at 3000 mm, and *Read back, they stand at 3000 mm*. If Revit gives no height that can be set: *do NOT stand at the run's height*, both heights and the ids. Never at 0 with no word. **A desk whose Location is on the line is never told as beside the run** |
| ~~**UY3**~~ | **Up a riser.** The same on a vertical pipe 3000 high, `spacingMm=750`; once with a chair, once with a family that has Elevation from Level | Five at five heights, or REFUSED: *would stand on a spot another one is on*, and not one new element. Never several on one spot told as placed |
| ~~**UY4**~~ | **What the shaft cut.** `revit_change` `CREATE_SHAFT_OPENING` ([row 5b-2642](../fragment-issues/row-5b-2642.md)): a slab on each of two levels, `baseLevel=[the lower]`, `topLevel=[the upper]`, `corners=0,0,0; 1500,0,0; 1500,1000,0; 0,1000,0` over both. Read Area of each slab in Properties before and after; then one Undo; then the same as a dry run | `slabsCut` holds the upper slab alone, 1.5 m2 less, as in Properties; `readUnchanged` none. The lower one is *under the shaft, not in it*, whole. One Undo takes the shaft away and both slabs are whole. The dry run leaves no shaft. **And a shaft with no slab in its reach:** KEPT, *it will cut the ones drawn there later*; if Revit posts anything at the commit and it is REFUSED, write the words down |
| ~~**UY5**~~ | **Metres, and a bow tie.** The same with `corners=0,0,0; 1.5,0,0; 1.5,1,0; 0,1,0`, then `corners=0,0,0; 1500,1000,0; 1500,0,0; 0,1000,0` | REFUSED: *It looks like METRES*. REFUSED: two sides cross - never *on one line*. No opening made by either |
| ~~**UY6**~~ | **Two ducts at two heights.** `revit_change` `TRIM_EXTEND_ELEMENTS` ([row 5b-2643](../fragment-issues/row-5b-2643.md)) on two ducts that cross in plan at 3000 and 3500 mm; on two at one height; on two walls with different base offsets | REFUSED with both heights and 500 mm, neither moved. Then KEPT, the corner in mm, and both really end there. The walls: KEPT, or REFUSED in words if Revit will not; when kept, *THEY DO NOT TOUCH* if their lines differ in height |
| ~~**UY7**~~ | **A name already used.** `revit_change` `CREATE_CALLOUT` ([row 5b-2644](../fragment-issues/row-5b-2644.md)): `parentView=[a floor plan]`, `corner=0,0,0`, `opposite=4000,3000,0`, `viewScale=50`, `viewName=[another floor plan's name]`; the same with a free name; then `opposite=4,3,0`. And `CREATE_PLAN_VIEW` with `levelId=[ ]`, `planKind=floor`, `viewName=[a floor plan's name]` | REFUSED: *the name ... is taken*, the view that has it and its id, no new view. The free name: KEPT. Metres: REFUSED, *12 metres is 12000*. The plan: REFUSED the same way |
| ~~**UY8**~~ | **A callout on a section.** The same on a section that looks along Y, the corners apart in X and in height and with one Y | KEPT, the callout over that part. Version 1 refused it as having no size |
| ~~**UY9**~~ | **Two materials named Glass.** In a project that holds two: `revit_change` `SET_ELEMENT_MATERIAL` ([row 5b-2645](../fragment-issues/row-5b-2645.md)) on one column or loadable element with `material=Glass`; then `material=[one of the ids it gives]`; then the other id | REFUSED: *2 materials are named exactly 'Glass'*, each with id, class, colour and how many types hold it. Then KEPT, twice, and Revit shows that very one each time |
| ~~**UY10**~~ | **The same in the other three.** `SET_COMPOUND_LAYER_WIDTH` on a duplicated wall type, `layerIndex=0`, `widthMm=0`, `material=Glass`, then the id. `SET_OBJECT_STYLE` with `category=Generic Models`, the name, then the id. `revit_read` `SELECT_BY_MATERIAL` with `materialName=Glass`, `includePaint=false`, `categories=[the categories the two elements are in]` | The first two as UY9. The read finds what is made of either one, and says *2 materials here have that name* with both ids |
| ~~**UY11**~~ | **A cap that is a cap.** `revit_change` `CAP_OPEN_PIPE_ENDS` ([row 5b-2646](../fragment-issues/row-5b-2646.md)) on one pipe open at both ends: `capTypeId=[an elbow type]`; then left out; Undo; then a cap type that is NOT the one in the routing preferences | REFUSED: *is not a pipe cap*, the caps the project holds, nothing placed. Left out: 2 ends capped, and the type is named. The other cap: both ends have THAT type in Revit, joined, in `capsPlaced` too. If Revit will not change it: *left as it was*, the pipe still open |
| ~~**UY12**~~ | **Why nothing was copied.** `revit_change` `COPY_PARAMETER_VALUE` ([row 5b-2647](../fragment-issues/row-5b-2647.md)) on two walls: `fromName=Length`, `toName=Comments`; `Type Name` to `Comments`; `Base Offset` to `Length`; `Mark` (empty) to `Comments` | REFUSED: a measured number, and text, and what works. KEPT: Comments reads the type's name, said to be the TYPE's. REFUSED: *READ-ONLY*. The last: *NOTHING WAS COPIED*, Comments as it was. If an outcome is KEPT with `copied` 0, that is [row 5b-2653](../fragment-issues/row-5b-2653.md) |
| ~~**UY13**~~ | **Each level its own reason.** `revit_change` `CREATE_LEVELS` ([row 5b-2648](../fragment-issues/row-5b-2648.md)): `elevations=21000,24000`, `names=Heron A`. Then `elevations=[a height that has a level],27000`, `names=Heron B,[a level's name]`. Then `elevations=18.5`, `names=Heron C` | KEPT: *NO NAME GIVEN* for the one at 24000 mm, and what Revit called it. REFUSED: the first for its height, the second for its name, each with the level in the way, `alreadyThere` in mm. The last: KEPT, *at 18.5 mm* |
| ~~**UY14**~~ | **A check that wrote nothing.** `revit_change` `SET_COMPOUND_LAYER_WIDTH` ([row 5b-2655](../fragment-issues/row-5b-2655.md)) on a duplicated wall type, `layerIndex=0`, `widthMm=[another width]`, `checkOnly=true`; the same without `checkOnly`; then `layerFunction=Membrane Layer`, `widthMm=0` | NOTHING CHANGED, *CHECKED, nothing changed* and what differs. Then KEPT, `layersChanged` 1. The last: REFUSED, *a Membrane Layer must have no thickness* |

### Run on Revit 2024, 2026-12-28

By the parent session through Heron, on a scratch model, at `01d6f90d3`, then UY2 and UY4 again at `09b105174`. A check not named here has not run.

| ID | Result | Left |
|---|---|---|
| UY1 | **PASS.** Five of five with nothing left over; four at 2000 with 1300 mm left over. By version 2 | |
| UY2 | **PASS** by version 3, for what was at hand. Five diffusers: *Read back, they stand at 3000 mm*, and the box agrees. Five desks: *do NOT stand at the run's height: they are at 0 mm*, with the ids, and nothing said of standing beside the run; their Elevation from Level is read-only in Revit, so that is true. A spacing of 0: REFUSED. **Version 2 failed:** it said *5 of 5 do not stand on the run in plan* of desks exactly on their points, off the transform's origin. Version 3 reads the Location | a family placed at 0 whose Elevation from Level can be set: none was at hand. Read its height in Revit too |
| UY3 | **PASS** by version 2. The desk up a riser: REFUSED, nothing made. A diffuser: five, at 0, 750, 1500, 2250 and 3000 | the diffuser once more with version 3 |
| UY4 | **PASS** by version 3, whole. Two slabs of 25 m2: `slabsCut` the upper one alone, 25 m2 and 2.5 m3 before, 23.5 m2 and 2.35 m3 after, and the next read agrees; the lower one told as under the shaft. One Undo: 25 and 25. The dry run: the same words, and 25 and 25 after it. No slab in reach: KEPT, *it will cut the ones drawn there later*. One level given twice: REFUSED. **Version 2 failed:** it still read 25 m2. **Revit cuts at the commit, and a Regenerate inside the transaction does not show it** | |
| UY5 | **PASS.** Both REFUSED, *It looks like METRES* and two sides that cross. By version 2, whose checks version 3 keeps | |
| UY6 | **Part, PASS.** Two heights: REFUSED with 3000, 3500 and 500 mm apart. One height: KEPT, both ducts end at the one corner | the two walls |
| UY7 | **PASS,** all four | |
| UY8 | **PASS.** KEPT on a section that looks along Y, and on one that looks along X with one X | |
| UY9 | A material by its name: KEPT. **Two of one name: NOT RUN,** the model holds one Glass | two materials of one name |
| UY10 | The same | two materials of one name |
| UY11 | **PASS.** The elbow: REFUSED, and the three caps the project holds are named. Left out: 2 capped, the type named. A cap that is not the routing one: both ends have it (a dry run). A pipe type with no cap in its routing preferences: *not capped, and left as it was*, with the reason | |
| UY12 | **PASS,** all four. The empty Mark reads NOTHING CHANGED with *NOTHING WAS COPIED*, and Comments is as before | |
| UY13 | **PASS.** The first two as wanted. A level stood at 18.5 mm already: said so, with 18.5 mm | |

Nothing here signs or promotes anything.

### Run on Revit 2024, 2026-12-28, fifteenth batch

Scratch models and copies of Revit's own samples. Each row names its commit. Nothing is signed
or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UY2 | **PASS**, complete (main `f1b95dd09`): a mass family along a level pipe at 3000: all at 3000 by their boxes | - |
| UY3 | **PASS**, complete (main `f1b95dd09`): a desk up a riser REFUSED, *4 of the 5 would stand on a spot another one is on*; a diffuser, five at 0 to 3000; a mass family with a height, five at 0 to 3000 | - |
| UY6 | **PASS**, complete (main `f1b95dd09`): ducts at 3000 and 3500 REFUSED with both heights and 500; at one height KEPT, both ending at the corner; two walls, one with a base offset of 600, KEPT, both ending there. Also seen: the two walls get the note about broken MEP connections, which is for MEP only. The note on walls is being repaired (FIX24) | - |
| UY9 | **PASS**, complete (main `854b7a18f` and `f1b95dd09`): two materials named *Poche*: the name REFUSED with both ids, class, colour and holders; each id KEPT and read back on a column | - |
| UY10 | **PASS**, complete (the same builds): `SET_COMPOUND_LAYER_WIDTH` and `SET_OBJECT_STYLE` refuse the name and keep the id, read back; `SELECT_BY_MATERIAL` by the name finds both columns and says both ids. **Found:** it does not take an id it gives, *No material is called '1099171'* - being repaired | - |
| UY14 | **PASS**, complete (at `a15c43a46`) | - |
