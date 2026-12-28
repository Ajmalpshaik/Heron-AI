# Needs checking — Group UY

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-27 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group UY - everyday tools say what they really did, repaired on 2026-12-28

**Tracked as GitHub issue [#2513](https://github.com/Ajmalpshaik/Heron-AI/issues/2513) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** each was seen on Revit 2024 on 2026-12-28, on a scratch model, or found in the code beside one that was, and repaired the
same day by a session with no Revit. **Nothing here is a proof.**

**What was checked without Revit:** the twelve cards compile for Revit 2020 to 2027, and the C# of `CREATE_LEVELS` and
`COPY_PARAMETER_VALUE` ran against a stand-in model in
[`tests/test_levels_and_copied_values_run.py`](../../tests/test_levels_and_copied_values_run.py). For the other ten the code was read as
text only, in [`tests/test_everyday_tools_say_what_they_did.py`](../../tests/test_everyday_tools_say_what_they_did.py).

**Where:** a copy of one of Revit's own samples or a new scratch model, **never a real job model**. Revit 2024 first.

**How the calls are written:** `[ ]` is what to fill in from the model. A length is in millimetres.

| ID | Do this | Pass looks like |
|---|---|---|
| **UY1** | **A spacing that fits exactly.** `revit_change` `DISTRIBUTE_ALONG_RUN` ([row 5b-2640](../fragment-issues/row-5b-2640.md)): `run=[a straight duct 6000 long]`, `symbol=[a family that stands on a level]`, `spacingMm=1500`, `startOffsetMm=0`. Then `spacingMm=2000` on a run of 7300 | Five, *The spacing fits exactly - nothing is left over*, `leftoverMm` 0. Then four, 1300 mm left over. Version 1 placed four of the five and called 1500 mm left over |
| **UY2** | **At the run's height.** The same family along a level duct at 3000 mm ([row 5b-2641](../fragment-issues/row-5b-2641.md)). Read where each one stands in Revit | All at 3000 mm, and *Read back, they stand at 3000 mm*. If Revit gives no height that can be set: *do NOT stand at the run's height*, both heights and the ids. Never at 0 with no word |
| **UY3** | **Up a riser.** The same on a vertical pipe 3000 high, `spacingMm=750`; once with a chair, once with a family that has Elevation from Level | Five at five heights, or REFUSED: *would stand on a spot another one is on*, and not one new element. Never several on one spot told as placed |
| **UY4** | **What the shaft cut.** `revit_change` `CREATE_SHAFT_OPENING` ([row 5b-2642](../fragment-issues/row-5b-2642.md)): two slabs in its reach, `baseLevel=[ ]`, `topLevel=[ ]`, `corners=0,0,0; 1500,0,0; 1500,1000,0; 0,1000,0` over both. Read Area of each slab in Properties before and after | `slabsCut` holds both, `readUnchanged` none, and 1.5 m2 off each as in Properties. **If one is in `readUnchanged`,** write down both readings it prints: they are why version 1 said that nothing was cut |
| **UY5** | **Metres, and a bow tie.** The same with `corners=0,0,0; 1.5,0,0; 1.5,1,0; 0,1,0`, then `corners=0,0,0; 1500,1000,0; 1500,0,0; 0,1000,0` | REFUSED: *It looks like METRES*. REFUSED: two sides cross - never *on one line*. No opening made by either |
| **UY6** | **Two ducts at two heights.** `revit_change` `TRIM_EXTEND_ELEMENTS` ([row 5b-2643](../fragment-issues/row-5b-2643.md)) on two ducts that cross in plan at 3000 and 3500 mm; on two at one height; on two walls with different base offsets | REFUSED with both heights and 500 mm, neither moved. Then KEPT, the corner in mm, and both really end there. The walls: KEPT, or REFUSED in words if Revit will not; when kept, *THEY DO NOT TOUCH* if their lines differ in height |
| **UY7** | **A name already used.** `revit_change` `CREATE_CALLOUT` ([row 5b-2644](../fragment-issues/row-5b-2644.md)): `parentView=[a floor plan]`, `corner=0,0,0`, `opposite=4000,3000,0`, `viewScale=50`, `viewName=[another floor plan's name]`; the same with a free name; then `opposite=4,3,0`. And `CREATE_PLAN_VIEW` with `levelId=[ ]`, `planKind=floor`, `viewName=[a floor plan's name]` | REFUSED: *the name ... is taken*, the view that has it and its id, no new view. The free name: KEPT. Metres: REFUSED, *12 metres is 12000*. The plan: REFUSED the same way |
| **UY8** | **A callout on a section.** The same on a section that looks along Y, the corners apart in X and in height and with one Y | KEPT, the callout over that part. Version 1 refused it as having no size |
| **UY9** | **Two materials named Glass.** In a project that holds two: `revit_change` `SET_ELEMENT_MATERIAL` ([row 5b-2645](../fragment-issues/row-5b-2645.md)) on one column or loadable element with `material=Glass`; then `material=[one of the ids it gives]`; then the other id | REFUSED: *2 materials are named exactly 'Glass'*, each with id, class, colour and how many types hold it. Then KEPT, twice, and Revit shows that very one each time |
| **UY10** | **The same in the other three.** `SET_COMPOUND_LAYER_WIDTH` on a duplicated wall type, `layerIndex=0`, `widthMm=0`, `material=Glass`, then the id. `SET_OBJECT_STYLE` with `category=Generic Models`, the name, then the id. `revit_read` `SELECT_BY_MATERIAL` with `materialName=Glass`, `includePaint=false`, `categories=[the categories the two elements are in]` | The first two as UY9. The read finds what is made of either one, and says *2 materials here have that name* with both ids |
| **UY11** | **A cap that is a cap.** `revit_change` `CAP_OPEN_PIPE_ENDS` ([row 5b-2646](../fragment-issues/row-5b-2646.md)) on one pipe open at both ends: `capTypeId=[an elbow type]`; then left out; Undo; then a cap type that is NOT the one in the routing preferences | REFUSED: *is not a pipe cap*, the caps the project holds, nothing placed. Left out: 2 ends capped, and the type is named. The other cap: both ends have THAT type in Revit, joined, in `capsPlaced` too. If Revit will not change it: *left as it was*, the pipe still open |
| **UY12** | **Why nothing was copied.** `revit_change` `COPY_PARAMETER_VALUE` ([row 5b-2647](../fragment-issues/row-5b-2647.md)) on two walls: `fromName=Length`, `toName=Comments`; `Type Name` to `Comments`; `Base Offset` to `Length`; `Mark` (empty) to `Comments` | REFUSED: a measured number, and text, and what works. KEPT: Comments reads the type's name, said to be the TYPE's. REFUSED: *READ-ONLY*. The last: *NOTHING WAS COPIED*, Comments as it was. If an outcome is KEPT with `copied` 0, that is [row 5b-2653](../fragment-issues/row-5b-2653.md) |
| **UY13** | **Each level its own reason.** `revit_change` `CREATE_LEVELS` ([row 5b-2648](../fragment-issues/row-5b-2648.md)): `elevations=21000,24000`, `names=Heron A`. Then `elevations=[a height that has a level],27000`, `names=Heron B,[a level's name]`. Then `elevations=18.5`, `names=Heron C` | KEPT: *NO NAME GIVEN* for the one at 24000 mm, and what Revit called it. REFUSED: the first for its height, the second for its name, each with the level in the way, `alreadyThere` in mm. The last: KEPT, *at 18.5 mm* |
