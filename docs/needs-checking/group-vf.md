# Needs checking — Group VF

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-28 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group VF - an error from Revit is not proof that nothing moved, and eight smaller answers, repaired on 2026-12-28 - NOT RUN

**Tracked as GitHub issue [#2565](https://github.com/Ajmalpshaik/Heron-AI/issues/2565) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** each of these was seen in Revit 2024 on 2026-12-28 and repaired the same day by a session
with no Revit. **Not tested in Revit, and nothing here is a proof.**

**Where:** a copy of one of Revit's own samples, or a new scratch model; **never a real job model.** Revit 2024 first.
Take each change back with one Undo before the next.

**How the calls are written:** each line of `values` is one `name=value`. `[ ]` is what to fill in from the model.

| ID | Do this | Pass looks like |
|---|---|---|
| | *ADJUST_ANALYTICAL_ELEMENTS version 3* ([row 5b-2185](../fragment-issues/row-5b-2185.md)) | |
| **VF1** | Revit 2024. A fresh member from `CREATE_ANALYTICAL_ELEMENTS` (0,0,3000 to 6000,0,3000), it and its two nodes selected: `revit_change` `ADJUST_ANALYTICAL_ELEMENTS`, `offset=0,0,-200`, `points=` empty; Undo; then `offset=` empty, `points=0,0,2800; 6000,0,2800`; Undo; then a beam with its member, and an analytical panel, each by `offset`. Then the two nodes alone; then a wall with no analytical element | KEPT, `adjusted` 1, both ends at 2800 when read by another tool, *Revit raised an error ... and moved it all the same*, the two nodes named as nodes that follow. The beam stays where it was. **Must refuse** the nodes alone and the wall: REFUSED, nothing modified. The words *nothing moved* or *as it was* beside a line that moved is a FAIL |
| | *MOVE_ELEMENTS version 14, ROTATE_ELEMENTS 6, OFFSET_LINE_CHAIN 3, OPTIMIZE_FABRICATION_LENGTHS 2* ([row 5b-2811](../fragment-issues/row-5b-2811.md)) | |
| **VF2** | One free wall, and one element Revit will not move (one that is held by a constraint or a group), selected: `revit_change` `MOVE_ELEMENTS`, `offset=500,0,0`, every other value left out; then `ROTATE_ELEMENTS` with `angleRadians=0.5236` (30 degrees) on the same two. Then `MOVE_ELEMENTS` with `offset=0,0,0` on the wall | The wall moves and turns. The other is named with *read back where it was*, or as *moved it all the same*, and Properties agree with whichever was said. **Must refuse** the move by nothing: 0 modified |
| **VF3** | Three joined model lines selected: `OFFSET_LINE_CHAIN`, `distance=300`, as a dry run and then kept. Fabrication parts that can be cut to length: `OPTIMIZE_FABRICATION_LENGTHS`. Undo each. Then `OFFSET_LINE_CHAIN` with `distance=0`, and `OPTIMIZE_FABRICATION_LENGTHS` with one wall selected | Both answer as the versions before did. A line or a part Revit refuses is where it was. **Must refuse** the last two: 0 added, 0 modified |
| | *CREATE_OPENING version 8* ([row 5b-2546](../fragment-issues/row-5b-2546.md)) | |
| **VF4** | `revit_change` `CREATE_OPENING`, `hostId=[a floor's id]`, `boundary=1000,1000,0; 2000,1000,0; 2000,2000,0; 1000,2000,0; 1000.5,1000,0`, `perpendicularFace=true`; Undo; then the last corner `1000,1000,0`; Undo | KEPT both times, one opening with four sides. The first says *0.5 mm from the first corner*, the second says nothing of the corner |
| **VF5** | The same floor: `boundary=1000,1000,0; 2000,1000,0; 2000,1000,0; 1000,2000,0`; then `boundary=1000,1000,0; 2000,1000,0; 1000.5,1000,0` | **Must refuse** both: REFUSED, 0 added. The first names *Boundary points 2 and 3*; the second says the outline has 2 corners |
| | *PLACE_HOSTED_FAMILY version 9* ([row 5b-2814](../fragment-issues/row-5b-2814.md)) | |
| **VF6** | A wall between two rooms: `revit_change` `PLACE_HOSTED_FAMILY`, `symbol=[a window type]`, `level=[the level]`, `points=[a point on the wall]`, `toRoomAt=[a point in one of the rooms]`, `hingeAt=[a point beside it]`, `sillHeight=900`, `rotation=` empty; Undo; the same with `toRoomAt` in the other room; Undo; then outside every room; Undo; then a door type with the first values; Undo; then the window with `points` on open floor, far from any wall | No *swing* or *hinge* in any answer for a window. The first two: To Room as asked, read in Properties, and nothing wrong counted, or the one line that names the window and its To Room. The third: *1 with no room at the point given for it*. The door's answer reads as before. **Must refuse** the last: REFUSED, no wall there, 0 added |
| | *CREATE_MEP_RUNS version 9* ([row 5b-2816](../fragment-issues/row-5b-2816.md)) | |
| **VF7** | `revit_change` `CREATE_MEP_RUNS`, `systemType=Supply Air`, `ductType=Flex Duct Round: Flex - Round`, `level=L1`, `runKind=flex duct`, `maxLengthMm=5000`, `runs="d200: 1650000,11000,2700; 1652000,11000,2700; 1654000,12000,2700"`, sent twice; look at both in 3D; Undo twice. Then `maxLengthMm=3000`. Then the ordinary use: a flex from a duct's open end to a diffuser's | Both drawn. Each answer gives Revit's Length beside the length along the points, and Properties agree. The second names the first flex as not aimed at. If Revit's Length is past a tenth from 4236 mm the answer says THE FLEX IS FOLDED, and if it is past 5000 mm OVER; *within the limit* beside a Length over 5000 mm is a FAIL. **Must refuse** the limit of 3000. The ordinary flex still leaves the duct and the diffuser straight |
| | *FIND_DUPLICATE_ELEMENTS version 5* ([row 5b-2817](../fragment-issues/row-5b-2817.md)) | |
| **VF8** | Two alike walls in one place, one with a door in it: `revit_read` `FIND_DUPLICATE_ELEMENTS` with both selected | The pair, and the door named as what one of them carries. No `hostedOn` anywhere in the answer. **The negative:** two walls in two places give no pair |
| | *MOVE_TO_RAY_HIT version 4* ([row 5b-2818](../fragment-issues/row-5b-2818.md)) | |
| **VF9** | A terminal under a ceiling, a 3D view with Ceilings hidden: `revit_change` `MOVE_TO_RAY_HIT`, `view3d=[that view]`, `direction=0,0,1`, `maxDistance=3000`, `offsetAlongRay=0`; then the same in a view that shows Ceilings; Undo | The first: NOTHING CHANGED, and *1 element(s) met no surface in the view* with the view, the distance, the direction, and what a ray does not meet. The second is moved as version 3 did it, and says nothing of that |
| | *FIND_VIEWS_SHOWING_ELEMENT version 4* ([row 5b-2819](../fragment-issues/row-5b-2819.md)) | |
| **VF10** | A copy of one of Revit's own samples: `revit_read` `FIND_VIEWS_SHOWING_ELEMENT` with one wall that is on a sheet; then with four elements; then with an element shown in no view; then with nothing selected | One line for each element: the sheets by number and name, then the views by name and kind, those on a sheet first, a long list cut and the rest counted. The third is said to be shown in no view. No working list of the tool's own. **Must refuse** the last |
| | *PLACE_FLOW_ARROWS version 9* ([row 5b-2812](../fragment-issues/row-5b-2812.md)) | |
| **VF11** | Two ducts of one connected run with air in it, a plan: `revit_change` `PLACE_FLOW_ARROWS`, `view=[the plan]`, `arrowFamilyName=[a loaded arrow family drawn pointing right]`, `arrowTypeName=[its type]`, `spacingMm=2000`; Undo; then a type name the family has not got | The arrows follow the flow, and the answer says once that the family has to be drawn pointing RIGHT. **Must refuse** the last: REFUSED, not loaded, nothing placed, and the line about pointing right is not there |
| | *ROTATE_VIEW_CROP version 3* ([row 5b-2813](../fragment-issues/row-5b-2813.md)) | |
| **VF12** | A callout of a plan, its crop on: `revit_change` `ROTATE_VIEW_CROP`, `views=[the callout]`, `angle=30`; look at its box in the parent plan; Undo; then a plan that is no callout; Undo; then a view template | The first says that its box in the parent plan, by name, turns with it, and that the box was not read; the box is turned. The second says nothing of a box. **Must refuse** the template: REFUSED, 0 modified |
| | *REPORT_VIEW_FILTERS version 11* ([row 5b-2815](../fragment-issues/row-5b-2815.md)) | |
| **VF13** | `revit_read` `REPORT_VIEW_FILTERS`, `viewName=*`; then with `detail=brief`; then one view by its name; then a view name nothing has | The first says once that `detail=brief` leaves the count out and answers in about a second. The next two do not say it. **Must refuse** the last: REFUSED, no view was read |
| | *ACTIVATE_DOCUMENT* ([row 5b-2810](../fragment-issues/row-5b-2810.md)), **not repaired yet** | |
| **VF14** | After the repair only. Two scratch projects open: `revit_show` `ACTIVATE_DOCUMENT` to the one that is behind; then `revit_read` of any count with the pinned model behind another | The first says which model is in front now, and no line tells you to bring another one there. The second still says that it read a model that is not in front |
