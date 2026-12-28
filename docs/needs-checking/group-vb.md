# Needs checking — Group VB

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-28 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group VB - dimensions, stacked tags, title blocks and view tools that do what they say, repaired on 2026-12-28 - NEEDS REAL REVIT

**Tracked as GitHub issue [#2528](https://github.com/Ajmalpshaik/Heron-AI/issues/2528) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** the faults were seen on Revit 2024 on 2026-12-28 and repaired the same day by a session with no Revit. Nothing here has run
in Revit since. **Nothing here is a proof.**

**Where:** a copy of one of Revit's own samples or a new scratch model, **never a real job model**. Revit 2024 first; Undo after each.

**How the calls are written:** each line of `values` is one `name=value`. `[ ]` is what to fill in from the model. In `between`, the ` / ` written
here stands for the bar, `|`, which this table cannot hold. *Plan A* is a floor plan
with its crop on, four walls making a room and two grids that cross inside the crop. *Plan B* is a second plan of the same level whose crop
leaves all of them out.

| ID | Do this | Pass looks like |
|---|---|---|
| | *What the view does not show takes no dimension* ([row 5b-2700](../fragment-issues/row-5b-2700.md)) | |
| **VB1** | `revit_change` `CREATE_LINEAR_DIMENSION` version 6, `view=[Plan B]`, `between=wall [id] exterior / wall [id of the parallel one] exterior`, `lineFrom=[a point beside them]`, `lineTo=[the same point]`; then the same with `view=[Plan A]` | **Must refuse** the first: REFUSED, *Not shown in*, both walls named and in `notShown`, 0 added. The second is KEPT with the distance |
| **VB2** | The same tool in Plan A with one wall hidden there by Hide in View > Elements; then, nothing hidden by hand, with the Walls category off; then with two grids whose lines are only partly in the crop | **Must refuse** the first and the second. The third is drawn: a grid that shows in part is shown |
| **VB3** | The same tool between two reference planes that Plan A shows; then a wall and an element of a linked model, `between=wall [id] exterior / link [link id] face [id] left` | Both KEPT. The second says that it could NOT BE TOLD whether the view shows the linked one. **Write down** whether the first says so too |
| **VB4** | `CREATE_ANGULAR_DIMENSION` version 3, `radiusMm=1000`, `between=wall [id] / wall [id of one square to it]` with `view=[Plan B]`, then the two grids there; then both in Plan A | **Must refuse** the first two: REFUSED, the ids in `notShown`. The others are KEPT, as version 2 did |
| **VB5** | One wall: `DIMENSION_ELEMENT_FACES` version 3, `view=[Plan B]`, `offsetMm=500`; then the same in Plan A; then in Plan A with this wall and one of another floor | **Must refuse** the first: REFUSED from `refusal`, *None of the 1 element(s) given is shown*. The second is KEPT. The third is KEPT, `created` 1, the other wall in `notShown` |
| **VB6** | Two parallel ducts: `CREATE_DIMENSION` version 6, `view=[Plan B]`, `offsetMm=500`; then in Plan A with a third duct that is hidden there by hand | **Must refuse** the first. The second is KEPT over two, the third in `notShown` and named in `problem` |
| **VB7** | The room: `DIMENSION_ROOMS` version 3, `view=[Plan A]`, `measureTo=inside`, `offsetMm=500`; then the same with one of its walls hidden there; then in Plan B | KEPT, two dimensions. Then KEPT, one, and the hidden wall in `notShown`. **Must refuse** the last |
| **VB8** | Revit 2025 or later. A curved wall: `CREATE_ARC_LENGTH_DIMENSION` version 2 and `CREATE_RADIAL_DIMENSION` version 3 on it, in Plan B and in Plan A | **Must refuse** both in Plan B. Both are KEPT in Plan A |
| **VB9** | **Still drawn where it is seen:** in Plan A, `CREATE_LINEAR_DIMENSION` and `DIMENSION_ELEMENT_FACES` on a stacked wall, on a curtain wall, and on a wall the view shows as Parts | None is refused as *not shown*. The one shown as parts says that it could not be told. Another refusal of Revit's own is written down |
| | *Two walls are told what measures them* ([row 5b-2701](../fragment-issues/row-5b-2701.md)) | |
| **VB10** | Two parallel walls: `CREATE_DIMENSION` version 6, `view=[Plan A]`, `offsetMm=500`; then send the `CREATE_LINEAR_DIMENSION` call its answer gives, with a point beside the walls. `heron_lookup` of *dimension between these two walls* and of *put a dimension across this room* | **Must refuse** the first: REFUSED, *a wall has no centreline this can measure to*, and both ids in the call it names. That call is KEPT. The lookups answer `CREATE_LINEAR_DIMENSION` and `DIMENSION_ROOMS` |
| | *Tags in a stack* ([row 5b-2702](../fragment-issues/row-5b-2702.md)) | |
| **VB11** | Four wall tags with leaders, one box about 6.5 mm high on paper: `STACK_TAGS` version 3, `view=[Plan A]`, `stackAt=[a clear point]`, `gapMm=5`; Undo; then with the gap its answer gives | KEPT, `stacked` 4, all four in `overlapping`, *TOUCH OR OVERLAP* and the smallest gap that clears them. With that gap `overlapping` is 0 and they stand clear in the view, leaders as before |
| **VB12** | The same four with no `gapMm`; Undo; then `layout=edges`, `marginMm=10`, no `gapMm` | KEPT both, `overlapping` 0, the gap that was used is said, and it is the one VB11 gave for these tags |
| **VB13** | The same tool on two walls and no tag; then `layout=edges` with no `marginMm` | **Must refuse** the second, REFUSED, nothing moved. The first moves nothing and holds both in `notTags` |
| | *A title block of another family* ([row 5b-2703](../fragment-issues/row-5b-2703.md)) | |
| **VB14** | A sheet with a title block of one family and a value typed into a parameter only that family has: `SET_SHEET_TITLE_BLOCK` version 3, `symbol=[a type of another title block family]` | KEPT, the sheet in `familyChanged` with *in place, the same title block* and the id it had before; `replaced` 0. The typed value is named as having no parameter in the new one. **Read the sheet:** views and notes where they were |
| **VB15** | Three sheets in one call: one with a title block of another family, one with another type of the same family, one with none; then the same call again | `familyChanged` 1, `swappedInPlace` 1, `replaced` 1 with *had NO title block*. The second call changes nothing, `alreadyCarried` 3 |
| **VB16** | The same tool with `symbol=[a door type]` | **Must refuse:** REFUSED, not a title block type, nothing changed |
| **VB17** | **Revit 2020.** VB14 there, on five sheets of a sample with views, schedules and notes on them ([row 5b-1343](../fragment-issues/section-5b-rows-1326-1350.md) is why) | The road each sheet went, and *gone from the sheet* with a count by category, if anything went. **Write down** what the *Ask to Delete* box counts |
| | *A section that is named* ([row 5b-2704](../fragment-issues/row-5b-2704.md)) | |
| **VB18** | One duct: `CREATE_SECTION_VIEW` version 2, `marginMm=500`; then a duct and one square to it; then two desks | KEPT each time, with the name, id and scale of the view, which is in the Project Browser under that name. The first cuts across the duct. The second says that only the first one's direction was used and names the other. The third looks along the shorter side |
| **VB19** | The same on something with no geometry, such as a room tag or a level | **Must refuse:** REFUSED, *has geometry to cut through*, or the section is made and says what of |
| **VB20** | The same in a project with no section view type, if one can be made | **Must refuse:** REFUSED, *no section view type*. It was silent |
| | *A preset on a new 3D view* ([row 5b-2705](../fragment-issues/row-5b-2705.md)) | |
| **VB21** | A 3D view just made: `APPLY_VISUAL_PRESET` version 6, `view=[it]`, `preset=Clay`; then the same again; then a second new view with each of the other presets | KEPT, 5 of 5, *had no silhouette line style* and Wide Lines, silhouettes as the preset wants them. The second call changes nothing and does not say it again. No preset ends in the silhouette refusal |
| | *Display settings that are copied* ([row 5b-2706](../fragment-issues/row-5b-2706.md)) | |
| **VB22** | **Two views that DIFFER.** 3D view A by hand: sun 80, shadow 40, smooth lines on, transparency 20, a gradient background, Cast Shadows on. A 3D view B as Revit makes it. `REPORT_VISUAL_PRESET`, or the dialog, on B first; then `COPY_GRAPHIC_DISPLAY_OPTIONS` version 2, `sourceView=[A]`, `targetViews=[B]` | KEPT, `viewsCopied` 1. B reads as A in every one of these, Cast Shadows too when looked at, and the list of what the template carried has more than one name. No view template is left behind. One Undo takes it back |
| **VB23** | B on a template that holds Shadows and Background and leaves the rest free, set back to what it was: the same call | KEPT, `viewsCopied` 0, B in `viewsPartly` with what it took and what its own template holds; shadow and background of B as they were |
| **VB24** | B on a template that holds all of them; then B as a schedule; then A named as its own target | **Must refuse** each: REFUSED in words, nothing modified |
| **VB25** | **Revit 2020.** VB22 there | As VB22. **Write down** the names in the list of what the template carried |
| **VB27** | The same tool with `sourceView=[a view template that leaves Shadows unticked]`, `targetViews=[two views with no template of their own]` | KEPT, both in `viewsCopied`, `sunCopied` 0, Shadows named as not ticked in that template and copied with the rest. The template's own ticks as they were |
| | *One name for one layer of bars* ([row 5b-2707](../fragment-issues/row-5b-2707.md)) | |
| **VB26** | `revit_read` `REPORT_HOST_REBAR` version 2 on a foundation slab with an area reinforcement of three layers; then a floor, and a wall, each with one | Three layers, by Top and Bottom, and the same total of bars as version 1. The floor the same. The wall by Exterior and Interior, each once |
