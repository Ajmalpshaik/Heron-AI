# Needs checking — Group UF

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-27 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group UF - the wall, floor, room, opening and curtain wall tools of 2026-12-27 - PARTLY RUN ON REVIT 2024 (2026-12-27)

**Tracked as GitHub issue [#2337](https://github.com/Ajmalpshaik/Heron-AI/issues/2337) since 2026-12-27** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** two new tools and six wider ones, written with no Revit. The code compiles on every release, and
`tests/test_wall_floor_room_tools.py` runs the sums that need no Revit. **What ran in Revit since is in the results below, and
nothing here is a proof.**

**Where:** **a new scratch model only, never a real job model.** Revit 2024 first; UF13 needs Revit 2020. The proof plans of the two new tools are
in [`tools/jobs/wall-ends-and-floor-boundary-scratch-2026-12-27.yaml`](../../tools/jobs/wall-ends-and-floor-boundary-scratch-2026-12-27.yaml).

| ID | Do this | Pass looks like |
|---|---|---|
| | *CREATE_WALL version 5* (#2173) | |
| ~~**UF1**~~ | **A new wall whose ends stay free.** A level with one wall standing. Draw a wall whose end touches it, `noJoinAt=all`; then the same beside it with `noJoinAt` left out | First: both ends are not joined and the standing wall is not cut. Second: joined, as before. **Must refuse:** `noJoinAt=left`, and no wall is made. |
| | *CREATE_OPENING version 7* (#2193, #2171) | |
| **UF2** | **An opening by the host's id, and in a curved wall.** Nothing selected, `hostId=` the id of a floor. Then two points on a wall drawn as an arc | The hole is in that floor. The arc wall has an opening at the two points, its size read back. **Must refuse:** `hostId=` two ids; an ellipse wall; two points past the end of the wall. (*A point 300 mm off the arc* stood here until 2026-12-27 and cannot be asked: a wall opening is given by its place along the wall, and takes no point beside it.) |
| | *REPLACE_MATERIAL version 5* (#2187) | |
| **UF3** | **A swap that leaves some types out.** Two wall types with Concrete, one of them in a group or a join that makes Revit refuse the swap. Run it, then again with `leaveOut=` the ids Revit names | First: Revit's message, nothing kept. Second: the other type has the new material, and `leftOut` names the one passed over. **Must refuse:** `leaveOut=` a name that no type has, before anything is swapped. |
| | *PLACE_ROOMS version 7* (#2189) | |
| ~~**UF4**~~ | **Rooms at points with their own names and numbers.** Three closed rooms, three points, `names=` and `numbers=` with three each. The same with spaces | Each room has its own pair, in the order of the points. **Must refuse:** a number typed twice, one another room of that phase has, and four numbers for three points; no room is placed. |
| | *ADD_CURTAIN_GRID_LINES version 2 and SET_CURTAIN_PANEL_TYPE version 2* (#2190) | |
| ~~**UF5**~~ | **The same on several curtain walls.** Three curtain walls of different lengths, one with fewer rows, `sameOnEach=true`: a grid line at 1200, then the third row to Solid | One line of result a wall. The one without a third row is *LEFT OUT* by name and the other two are done. **Must refuse:** three walls with `sameOnEach` left out, as before. |
| **UF6** | **One curtain wall, `sameOnEach` left out**, as version 1 was proved | **Must not change:** the same answer as version 1's proof on each of the two cards. |
| | *MOVE_WALL_ENDS, new* (#2178, #2229) | |
| ~~**UF7**~~ | **One end, and a length.** A wall 4000 long with a door 1000 from its start: `toPoint=6000,0`; then `newLength=+500`; then `newLength=3500 whichEnd=start` | The other end, the wall's id and the door are where they were. Properties shows the length it says. |
| ~~**UF8**~~ | **A door near the end that moves, and a joined neighbour.** An L of two walls. Move the free end of one; then the joined end | Nothing else moved. If Revit takes the neighbour or the door along, the wall is put back and that is said: write down which. |
| ~~**UF9**~~ | **To a boundary.** Three walls of different lengths and `boundary=grid B`; then `boundary=` a wall's id; then two points; then a curved wall | Every end is on the boundary's line. **Must refuse:** a wall beside the grid - its line never meets it; the rest are done. |
| ~~**UF10**~~ | **What it must leave alone.** `newLength=1200` on the wall with the door; a point 400 mm off its line; a wall shortened past a switch that hangs on it; a curtain wall; a pinned wall; one in a group; one with an edited profile; a duct | **Must refuse:** each with its own reason, and nothing changed. With `turn=true` the wall swings to the point. |
| | *EDIT_FLOOR_BOUNDARY, new, Revit 2022 and later* (#2179) | |
| ~~**UF11**~~ | **A ceiling that goes round a column.** A ceiling with two lights, and an outline with a notch between them; once with a basic ceiling type, once with a compound one. Then a floor with a hole in its sketch, `holes` left out, and once more with `holes=none` | Same id, type and height; the lights still hang on it; the area in Properties is the one it says. The hole stays, then it is filled. |
| **UF12** | **What it must leave alone.** An outline that crosses itself; one that leaves a light outside; a floor with a slope arrow, and one with a raised shape point; a roof; a pinned floor; one in a group | **Must refuse:** each with its own reason, and nothing changed. No sketch stays open in Revit. |
| | *Revit 2020* | |
| **UF13** | **The oldest release.** `MOVE_WALL_ENDS` with a point, with a grid and with the length that would lose the door; `CREATE_WALL` with `noJoinAt=all`; `CREATE_OPENING` with `hostId` and in an arc wall; `REPLACE_MATERIAL` with `leaveOut`; `PLACE_ROOMS` with names and numbers; the two curtain wall tools with `sameOnEach=true` on two walls. Then ask for *change the outline of this floor* | The first ones as on 2024. **Must refuse:** the last - Revit 2020 and 2021 have no sketch editing for an add-in, so the tool is not offered and nothing runs. |
| | *Added after the code was reviewed* (#2178, #2190, #2179) | |
| **UF14** | **The walls round the one that moves.** `MOVE_WALL_ENDS`: a wall 6000 long with a partition that ends on its middle at 5000, `newLength=4000`; then a wall trimmed to another that has a partition of its own at that very place; then a wall swung round with `turn=true` | The first is left out by name, with the partition's id, and nothing is changed (version 1 went on and expected *NO LONGER JOINED*; Revit 2024 answered *Can't keep elements joined* and took the whole call back). A partition on the piece that stays does not stop it. In the second nothing but the one end moved. The third gives the angle before and after. **Must refuse:** a stacked wall, and one part of it. |
| **UF15** | **A rebuild that fails stops everything.** Hard to make on purpose, so look for it whenever UF5, UF9 or UF14 meets *Revit could not rebuild*. Three walls in one call, the second one failing; the same on `ADD_CURTAIN_GRID_LINES` and `SET_CURTAIN_PANEL_TYPE` with `sameOnEach=true` | The call stops and names the second wall. The third was not tried and the first is back as it was: nothing is kept. **Must not:** say *LEFT OUT* for the second and go on. |
| **UF16** | **An outline in metres, and what hangs on the sketch.** `EDIT_FLOOR_BOUNDARY`, Revit 2022 or later: `outline=0,0; 6,0; 6,4; 0,4`; then an outline of 6000 x 4000 with a 50 mm chamfer, and a threshold of 900 x 150; then a new outline on a structural floor with its span direction set, drawn with Pick Walls | **Must refuse:** the first, 6 x 4 mm, saying it looks like metres. The second and the threshold are made. The third says it when the span direction changed, from which angle to which, and that the new edges follow no wall. |
| | *Repaired after the run on Revit 2024* (#2337) | |
| ~~**UF17**~~ | **Names parted by a semicolon.** `PLACE_ROOMS` version 8: three points, `names=Office; Store, cold; Plant` and three numbers; then two names for three points | Each name whole, with its own comma kept. The point that got none is in `notNamed`. |
| ~~**UF18**~~ | **A `leaveOut` that names nothing.** `REPLACE_MATERIAL` version 6, as UF3's last part | **Must refuse:** the outcome line says REFUSED, not NOTHING CHANGED, and names what it could not find. |
| **UF19** | **An element in a group is said to be in a group.** `MOVE_ELEMENTS` version 12, `MOVE_WALL_ENDS` version 2 and `DISALLOW_JOIN` version 4 on a wall in a group; `EDIT_FLOOR_BOUNDARY` version 2 on a floor in one | **Must refuse:** each names the group and its id and says what to do. None says *pinned*; `DISALLOW_JOIN` does not list the wall in `wasPinned`. A wall that IS pinned, in no group: said to be pinned by the first two, unpinned and pinned again by `DISALLOW_JOIN`. |
| ~~**UF20**~~ | **A partition on the piece that goes.** `MOVE_WALL_ENDS` version 2: a wall 6000 long, a partition ending on it at 5000, `newLength=4000`; then the partition at 2000 | First: left out by name with the partition's id, nothing changed. Second: kept, and the partition has not moved. |
| ~~**UF21**~~ | **An end joined at a corner.** `MOVE_WALL_ENDS` version 2: move the joined end of an L, longer and then shorter; then `DISALLOW_JOIN` on that end and move it again | **Must refuse:** the first two, naming the wall at the corner and saying to let the join go first. The third moves it. |
| ~~**UF22**~~ | **A wall swung round its other end.** `turn=true` on a wall with a door, once at each end, on a wall whose start was moved before; then on a wall with a partition on it | The door stands as far from the end that stays as before. The third: write down what Revit does with the partition; if it went along or came loose, the wall is put back and that is said. |
| **UF23** | **A roof profile that crosses itself.** `CREATE_EXTRUSION_ROOF` version 3 ([row 5b-2422](../fragment-issues/row-5b-2422.md)): `0,0; 6000,2000; 6000,0; 0,2000`; `0,0; 3000,1000; 6000,2000; 6000,0; 3000,1000; 0,2000`; `0,0; 6000,0; 3000,0; 3000,2000`; then the gable `0,0; 6000,2000; 12000,0` | **Must refuse:** the first naming edges 1 and 3, the second naming corner 5, the third naming edge 2 as going back over edge 1; no roof and no reference plane. The gable is made. |
| ~~**UF24**~~ | **A type the project has not got.** `CREATE_EDGE_SWEEPS` version 3 ([row 5b-2423](../fragment-issues/row-5b-2423.md)): gutter with `typeName=No Such Gutter`; then a real one | **Must refuse:** the outcome line says REFUSED, not NOTHING CHANGED, and names the types there are. The second runs along the eaves. |

### Run on Revit 2024, 2026-12-27

Cards from main `dba1e2284`, on a new scratch model that was not saved as proof of anything; not workshared. Run by the session that had Revit open and
reported to the one that wrote this page, which had none. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UF1 | **Part, PASS.** `noJoinAt=all`: made, and both ends read back as not to join. `left`: REFUSED, no wall made | whether the standing wall is cut was not looked at; the wall with `noJoinAt` left out |
| UF2 | **Part, PASS.** An opening in a floor by `hostId`; one in an arc wall, centred, its width measured round the curve. Two ids: REFUSED. Off the end of the wall: REFUSED. *300 mm off the arc* cannot be asked, and the row is corrected | an ellipse wall |
| UF3 | **Part, PASS.** One type changed, the other left out and named. A wrong `leaveOut` name changed nothing, but the outcome line said NOTHING CHANGED: repaired, UF18 | the first run, where Revit refuses the swap and its message names the ids |
| UF4 | **PASS**, rooms and spaces, names and numbers parted by commas, and each refusal. Parted by semicolons all names were taken as ONE: repaired, UF17 | - |
| UF5 | **PASS** on both cards. Without `sameOnEach` three walls were REFUSED; with it two were done and one was LEFT OUT by name | - |
| UF6 | **Part, PASS.** One wall on each card, kept | the answer laid beside version 1's proof |
| UF7 | **PASS.** 4000 to 6000, to 6500, then to 6000 from the start, with a door in it | - |
| UF8 | **PASS.** The free end moved. The joined end: Revit left it at the corner, so it was REFUSED and put back; the reply did not say what held it: repaired, UF21 | - |
| UF9 | **PASS.** To a grid 3 walls done and 1 left out; to a wall's id; to two points; a curved wall by length. A boundary the curve never meets: REFUSED | - |
| UF10 | **Part, PASS.** The length that would lose the door, a point 400 mm off the line, a pinned wall and a curtain wall: each REFUSED with its reason. A wall in a group: REFUSED, but said to be *pinned*: repaired, UF19. `turn=true` with a door: REFUSED, because the door read 500 along and then 1000; the wall's start had been moved 500 before: repaired, UF22 | the switch hung on the wall; an edited profile; a duct |
| UF11 | **Part, PASS.** A floor, a basic ceiling and a compound one, each with the same id. A hole added; `holes` left out kept it; `holes=none` filled it, each time the area read back | ceilings with lights on them |
| UF12 | **Part, PASS.** An outline that crosses itself, a pinned floor, one in a group (said to be *pinned*: repaired, UF19), a wall, and a floor with a raised point: each REFUSED, nothing changed | a slope arrow, a roof, a light left outside |
| UF14 | **Part.** With the partition on the piece cut off Revit answered *Can't keep elements joined* and took the WHOLE call back: repaired, UF20, and the row is corrected. With the partition on the piece that stays: kept. `turn=true` on a wall without a door: kept, 0 to 26.6 degrees | a stacked wall; a wall trimmed to one with a partition at that place |
| UF16 | **Part, PASS.** Metres: REFUSED. A 50 mm chamfer and 900 x 150: made | the span direction of a structural floor |

UF13 needs Revit 2020 and did not run. UF15 was not met.

### The repairs run again on Revit 2024, 2026-12-27

The same scratch model, cards from branch `session/FIXREV-20261227` at `bb6abf2e6`.

| ID | Result | Left |
|---|---|---|
| UF17 | **PASS.** Parted at the semicolons, *Store, cold* kept its comma, and point 3 is in `notNamed`. At `1bfe18654`, one name for three points: 3 made, *No name was given for point(s) 2, 3* | a point Revit refuses beside points without a name: Revit took every point tried, so only the test covers it |
| UF18 | **PASS.** REFUSED | - |
| UF19 | **Part.** `MOVE_ELEMENTS` and `MOVE_WALL_ENDS`: **PASS**, the group and its id named, no pin. `DISALLOW_JOIN` version 3 named the group but still ended with Revit's words about a pin and listed the wall in `wasPinned`: repaired as version 4. That, from the branch at `82e791a1c`: **PASS**, the wall in a group REFUSED with the group's id and no word of a pin; a pinned wall in no group: kept | the floor in a group; a pinned wall on `MOVE_ELEMENTS` and `MOVE_WALL_ENDS` version 2 |
| UF23 | **Part, PASS**, from the branch at `82e791a1c`: the crossing profile REFUSED naming edges 1 and 3; an open zigzag of 3 edges made and read back. At `1bfe18654`: a corner on an edge that is not its own REFUSED, naming corner 5 and edge 1; an edge folding back REFUSED; a closed profile REFUSED in the words it had before; an open profile of two edges kept | the crossing profile on the code as it now stands, which the test covers |
| UF24 | **Part, PASS**, from the branch at `82e791a1c`: an unknown fascia type reads REFUSED | a real type on version 3 |
| UF20 | **PASS** both ways | - |
| UF21 | **Part, PASS.** The corner is named, with what to do | shorter as well as longer; after `DISALLOW_JOIN` |
| UF22 | **Part, PASS.** With a door, from the end and from the start: the door stood 4331 mm from the end that stays both times | the wall with a partition |

Nothing here signs or promotes anything.

### Later run on Revit 2024, 2026-12-27 (seventh batch)

Main `bdbb635e2`, a scratch project. Nothing is
signed or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UF19 | **Part, FAIL** on one point. `EDIT_FLOOR_BOUNDARY` on a floor in a group: REFUSED, *is in a group. Change it in Edit Group*, but **the group's id is not given** ([row 5b-2541](../fragment-issues/row-5b-2541.md)) | the id; a pinned wall on `MOVE_ELEMENTS` and `MOVE_WALL_ENDS` version 2 |
| UF24 | **PASS.** *No Such Gutter* REFUSED with the types there are; a real gutter made along 2 edges | - |

Also seen once: an `EDIT_FLOOR_BOUNDARY` call met a warning box of Revit's (`Dialog_Revit_DocWarnDialog`, no words
given) and was rolled back with the model as it was; the same call again was KEPT.

### Later run on Revit 2024, 2026-12-28 (ninth batch)

Cards as on main `f8e4d65a5`, scratch models made for the test. Nothing is
signed or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UF1 | **PASS**, the other half: with `noJoinAt` left out the wall is joined to the standing wall (Butt); drawn with `noJoinAt=all` both ends read as not to join | whether the standing wall is cut in the first |
| UF10 | **Part, PASS.** A point 444.4 mm off the line refused with the nearest point; `newLength=4` refused, *lengths are MILLIMETRES* | the switch hung on the wall; an edited profile; a duct |
| UF12 | **Part, PASS.** An outline that crosses itself and a pinned floor: refused, nothing changed | a slope arrow, a roof, a light left outside |
| UF14 | **Part, PASS.** With a partition on the piece cut off: refused, naming it. A partition on the piece that stays does not stop it. A wall trimmed to another that has a partition at that place: moved to its line, the partition still joined, nothing else moved. `turn=true`: the wall stands at the point | a stacked wall (the template used has no stacked type) |
| UF16 | **Part, PASS.** Metres refused; a 50 mm chamfer and a 900 x 150 threshold made | the span direction of a structural floor |
| UF19 | **Part.** A grouped wall: `MOVE_ELEMENTS` names the group's id and what to do (its outcome reads NOTHING CHANGED, [issue #2325](https://github.com/Ajmalpshaik/Heron-AI/issues/2325)); `MOVE_WALL_ENDS` says *it is in a group. Change it in Edit Group*, **with no group id**; `DISALLOW_JOIN` refused it. A pinned wall in no group: said to be pinned by the first two, kept by `DISALLOW_JOIN` with 1 in `wasPinned`. A grouped floor: refused, **with no group id** | the id on `MOVE_WALL_ENDS` and `EDIT_FLOOR_BOUNDARY` ([row 5b-2541](../fragment-issues/row-5b-2541.md)) |
| UF21 | **PASS.** Longer and shorter on a joined end refused, naming the wall at the corner and `DISALLOW_JOIN`; after it the end moves | - |
| UF22 | **PASS.** With a partition on the wall: refused by name before anything moved, both walls where they were | - |

### Later run on Revit 2024, 2026-12-28 (tenth batch)

Main `da5dcaaa2`, scratch models made for the tests. Nothing is signed or
promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UF2 | **Part, PASS**, again: two host ids refused | an ellipse wall |

### Later run on Revit 2024, 2026-12-27 and 28 (eleventh batch)

Main `e45a55ae7`, scratch models and copies of Revit's own samples. Nothing is
signed or promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UF10 | **Part, PASS.** A duct is refused, *No wall in this model has the id* | the switch hung on the wall; an edited profile |
| UF11 | **PASS**, complete: a compound and a basic ceiling, two lights each, a notch between them: the same id, 32 to 31 m2, the lights still hosted | - |
| UF12 | **Part, PASS.** A light left outside is refused by name, on both ceilings; a roof is refused with its reason | a slope arrow |

### Run on Revit 2024, 2026-12-28, the night run

Main `a633f7717`, scratch models and Revit's own samples. Nothing is signed or
promoted. A row not named here did not run.

| ID | Result | Left |
|---|---|---|
| UF1 | **PASS**, complete: the standing wall reads 3.60 m3 before and after a wall drawn with `noJoinAt=all` touches it, so it is not cut | - |
| UF10 | **PASS**, complete: a length that would pass a switch hung on the wall is refused, naming it, and a longer one keeps it hosted; a wall with an edited profile is refused, naming *Edit Profile* | - |
