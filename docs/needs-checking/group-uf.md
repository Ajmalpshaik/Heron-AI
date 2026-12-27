# Needs checking — Group UF

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-27 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group UF - the wall, floor, room, opening and curtain wall tools of 2026-12-27 - NOT RUN

**Tracked as GitHub issue [#2337](https://github.com/Ajmalpshaik/Heron-AI/issues/2337) since 2026-12-27** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** two new tools and six wider ones, written with no Revit. The code compiles on every release, and
`tests/test_wall_floor_room_tools.py` runs the sums that need no Revit. **Nothing here has run in a model, and nothing here is a
proof.**

**Where:** **a new scratch model only, never a real job model.** Revit 2024 first; UF13 needs Revit 2020. The proof plans of the two new tools are
in [`tools/jobs/wall-ends-and-floor-boundary-scratch-2026-12-27.yaml`](../../tools/jobs/wall-ends-and-floor-boundary-scratch-2026-12-27.yaml).

| ID | Do this | Pass looks like |
|---|---|---|
| | *CREATE_WALL version 5* (#2173) | |
| **UF1** | **A new wall whose ends stay free.** A level with one wall standing. Draw a wall whose end touches it, `noJoinAt=all`; then the same beside it with `noJoinAt` left out | First: both ends are not joined and the standing wall is not cut. Second: joined, as before. **Must refuse:** `noJoinAt=left`, and no wall is made. |
| | *CREATE_OPENING version 7* (#2193, #2171) | |
| **UF2** | **An opening by the host's id, and in a curved wall.** Nothing selected, `hostId=` the id of a floor. Then two points on a wall drawn as an arc | The hole is in that floor. The arc wall has an opening at the two points, its size read back. **Must refuse:** `hostId=` two ids; an ellipse wall; a point 300 mm off the arc. |
| | *REPLACE_MATERIAL version 5* (#2187) | |
| **UF3** | **A swap that leaves some types out.** Two wall types with Concrete, one of them in a group or a join that makes Revit refuse the swap. Run it, then again with `leaveOut=` the ids Revit names | First: Revit's message, nothing kept. Second: the other type has the new material, and `leftOut` names the one passed over. **Must refuse:** `leaveOut=` a name that no type has, before anything is swapped. |
| | *PLACE_ROOMS version 7* (#2189) | |
| **UF4** | **Rooms at points with their own names and numbers.** Three closed rooms, three points, `names=` and `numbers=` with three each. The same with spaces | Each room has its own pair, in the order of the points. **Must refuse:** a number typed twice, one another room of that phase has, and four numbers for three points; no room is placed. |
| | *ADD_CURTAIN_GRID_LINES version 2 and SET_CURTAIN_PANEL_TYPE version 2* (#2190) | |
| **UF5** | **The same on several curtain walls.** Three curtain walls of different lengths, one with fewer rows, `sameOnEach=true`: a grid line at 1200, then the third row to Solid | One line of result a wall. The one without a third row is *LEFT OUT* by name and the other two are done. **Must refuse:** three walls with `sameOnEach` left out, as before. |
| **UF6** | **One curtain wall, `sameOnEach` left out**, as version 1 was proved | **Must not change:** the same answer as version 1's proof on each of the two cards. |
| | *MOVE_WALL_ENDS, new* (#2178, #2229) | |
| **UF7** | **One end, and a length.** A wall 4000 long with a door 1000 from its start: `toPoint=6000,0`; then `newLength=+500`; then `newLength=3500 whichEnd=start` | The other end, the wall's id and the door are where they were. Properties shows the length it says. |
| **UF8** | **A door near the end that moves, and a joined neighbour.** An L of two walls. Move the free end of one; then the joined end | Nothing else moved. If Revit takes the neighbour or the door along, the wall is put back and that is said: write down which. |
| **UF9** | **To a boundary.** Three walls of different lengths and `boundary=grid B`; then `boundary=` a wall's id; then two points; then a curved wall | Every end is on the boundary's line. **Must refuse:** a wall beside the grid - its line never meets it; the rest are done. |
| **UF10** | **What it must leave alone.** `newLength=1200` on the wall with the door; a point 400 mm off its line; a wall shortened past a switch that hangs on it; a curtain wall; a pinned wall; one in a group; one with an edited profile; a duct | **Must refuse:** each with its own reason, and nothing changed. With `turn=true` the wall swings to the point. |
| | *EDIT_FLOOR_BOUNDARY, new, Revit 2022 and later* (#2179) | |
| **UF11** | **A ceiling that goes round a column.** A ceiling with two lights, and an outline with a notch between them; once with a basic ceiling type, once with a compound one. Then a floor with a hole in its sketch, `holes` left out, and once more with `holes=none` | Same id, type and height; the lights still hang on it; the area in Properties is the one it says. The hole stays, then it is filled. |
| **UF12** | **What it must leave alone.** An outline that crosses itself; one that leaves a light outside; a floor with a slope arrow, and one with a raised shape point; a roof; a pinned floor; one in a group | **Must refuse:** each with its own reason, and nothing changed. No sketch stays open in Revit. |
| | *Revit 2020* | |
| **UF13** | **The oldest release.** `MOVE_WALL_ENDS` with a point, with a grid and with the length that would lose the door; `CREATE_WALL` with `noJoinAt=all`; `CREATE_OPENING` with `hostId` and in an arc wall; `REPLACE_MATERIAL` with `leaveOut`; `PLACE_ROOMS` with names and numbers; the two curtain wall tools with `sameOnEach=true` on two walls. Then ask for *change the outline of this floor* | The first ones as on 2024. **Must refuse:** the last - Revit 2020 and 2021 have no sketch editing for an add-in, so the tool is not offered and nothing runs. |
| | *Added after the code was reviewed* (#2178, #2190, #2179) | |
| **UF14** | **The walls round the one that moves.** `MOVE_WALL_ENDS`: a wall 6000 long with a partition that ends on its middle at 5000, `newLength=4000`; then a wall trimmed to another that has a partition of its own at that very place; then a wall swung round with `turn=true` | The first says *NO LONGER JOINED to the wall(s)* with the partition's id, and the partition has not moved; if Revit took it along, the wall is put back and that is said: write down which. In the second nothing but the one end moved. The third gives the angle before and after. **Must refuse:** a stacked wall, and one part of it. |
| **UF15** | **A rebuild that fails stops everything.** Hard to make on purpose, so look for it whenever UF5, UF9 or UF14 meets *Revit could not rebuild*. Three walls in one call, the second one failing; the same on `ADD_CURTAIN_GRID_LINES` and `SET_CURTAIN_PANEL_TYPE` with `sameOnEach=true` | The call stops and names the second wall. The third was not tried and the first is back as it was: nothing is kept. **Must not:** say *LEFT OUT* for the second and go on. |
| **UF16** | **An outline in metres, and what hangs on the sketch.** `EDIT_FLOOR_BOUNDARY`, Revit 2022 or later: `outline=0,0; 6,0; 6,4; 0,4`; then an outline of 6000 x 4000 with a 50 mm chamfer, and a threshold of 900 x 150; then a new outline on a structural floor with its span direction set, drawn with Pick Walls | **Must refuse:** the first, 6 x 4 mm, saying it looks like metres. The second and the threshold are made. The third says it when the span direction changed, from which angle to which, and that the new edges follow no wall. |
