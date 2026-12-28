# Needs checking — Group TV

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-22 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group TV - MEP tools: sizes, checks, connections, spaces and zones - BUILT, NOT RUN IN REVIT (2026-12-22)

**Tracked as GitHub issue [#2129](https://github.com/Ajmalpshaik/Heron-AI/issues/2129) since 2026-12-22** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** wrong or missing answers put right in the duct, pipe, electrical and space tools, and a pipe that could not be resized. [row 5b-2351](../fragment-issues/row-5b-2351.md) says why the electrical tool's plan stands here and not beside the tool.

**What has been checked, and where:** without Revit only, in cloud sessions: every changed tool compiles for each Revit release it claims, and the test suites that name it ran. **Never run in a Revit, and nothing here is a proof.**

**Where:** Ajmal PS's PC, on a scratch copy or a sample model - never a working model. Revit 2024 unless a row names another release.

**First:** merge, build and reinstall the add-in, close Revit and open it again (row 1 of [Group TT](group-tt.md)).

| ID | Do this | Pass looks like |
|---|---|---|
| **TV1** | `SET_MEP_SIZE` version 2: a DN25 steel pipe to DN50, a size not in the pipe's segment, a conduit, a cable tray, a round duct | The pipe, conduit, tray and duct take the size; the size not in the segment is refused and the segment named |
| **TV2** | `CHECK_EQUIPMENT_CLEARANCE` version 3 and `CHECK_VALVE_ACCESSIBILITY` version 3: a unit and a valve on insulated pipes with nothing near; the unit also turned 30 degrees | Both clear - their own insulation is not in the way. **Negative:** a wall 300 mm away - named as in the way |
| **TV3** | `CHECK_AIR_TERMINAL_SYSTEMS` version 2: a supply grille straight on a fan coil unit, return duct on its other side | No mismatch. **Negative:** a supply grille on a return duct - named |
| **TV4** | `AUTO_SIZE_PIPE` version 2: 47 mm needed, sizes 50 and 63 with bores 40.8 and 51.4, in either order | 63 both times. **Negative:** no size big enough - says so |
| **TV5** | `MEASURE_MEP_VELOCITY` version 2: an oval duct | Matches Revit's own Velocity. **Positive:** a rectangular duct too |
| ~~**TV6**~~ | `CONNECT_OPEN_ENDS` version 2: two equal pipes meeting at a corner with no elbow; then two in line | The corner is not joined and the angle is said; the two in line are joined |
| **TV7** | `CONNECT_AIR_TERMINALS` version 6: a grille 740 mm below the main | The reply gives both reasons it needs a drop, and nothing says a tap is cut |
| **TV8** | `SELECT_BY_ELECTRICAL_CIRCUIT` version 5: two lights and one socket on a circuit, *select the lighting circuits*; then *fire alarm* | The two lights and the socket, with 1 counted as sharing; the fire alarm circuit's devices. **Negative:** only socket circuits - nothing selected, and it says no circuit matched |
| **TV9** | `REPORT_HVAC_ZONES` version 3, `COUNT_BY_SPATIAL_CONTAINER` version 6, `REPORT_SPACE_ENVELOPE` version 2, on Revit 2026 or 2027: a zone holding two spaces with devices | The zone is named and both spaces are in it. **Negative:** a space in no zone is said to be in none |
| **TV10** | `PLACE_FABRICATION_PART` version 2: a part at 5000, 3000, 2700 (needs a fabrication configuration) | A dimension in Revit reads those three numbers |
| **TV11** | `PLACE_FLOW_ARROWS` version 2: arrows on a branch and its main | Each points with the flow; one Revit will not turn is taken away and named |
| ~~**TV12**~~ | `PLAN_CONNECTION_ORDER` version 2: two groups of terminals apart | The way between the groups is in the list and in the length |
| **TV13** | A small room for the sprinkler layout exactly two modules long, 8 x 8 m at 4 m; then ceiling height 3 | 4 heads, not 9. **Negative:** a ceiling height of 3 (metres, not millimetres) is refused |
| **TV14** | Building loads: Finalize one Space on a project whose cooling load shows in kW; a Space behind a curtain wall in the 3D view; a Space under a roof with an access hatch | The read-back table is right to the digit; the curtain wall is not in the *refused* colour; the hatch is counted in the roof. Spaces finalized before 2026-12-22 need calculating again |
| **TV15** | The new method *put fire dampers where ducts cross fire walls* (`fire-dampers`), whole, on a scratch copy | The list is shown before anything is placed; dampers only at rated walls. **Negative:** an unrated wall gets none |

**Run 2026-12-27, Revit 2024 (build 24.3.50.51, add-in 0.5.0.0), session 17984, on scratch copies of Autodesk's Snowdon Towers samples - HVAC (9,628 elements), Electrical (12,704) and Plumbing (18,246) - on a contributor's PC.** Every change ran inside a transaction group that Revit confirmed rolled back. Nothing here is signed.

- **TV1 - IN PART, ONE PART FAILS.** A round duct 254 to 304.8, a cable tray 304.8 to 457.2 wide, a conduit 25.4 to 50.8 and a pipe 25.4 to 50.8 each came back `sized` 1, `snapped` and `refused` empty. The pipe was Copper: the model has no steel pipe type. **FAILS: a size the segment does not list.** Diameter 47 on that pipe came back `sized` 1 with no finding, not refused and no segment named. Read back in the same run, Revit held it: Diameter, Outside Diameter and Inside Diameter all 1 7/8" - [row 5b-2409](../fragment-issues/row-5b-2409.md).
- **TV2 - IN PART.** `CHECK_EQUIPMENT_CLEARANCE` 3 at 900/600/300/300 mm: 33 of 37 units blocked, each obstruction named; at 1 mm all round, none. `CHECK_VALVE_ACCESSIBILITY` 3: gate valve 1389546 clear at 300 mm, and still clear once it was given 50 mm insulation; valve 1394273 beside it blocked, its neighbours named. Over all 126 accessories it stopped at its 50 second limit. **Still owed:** insulated pipes either side, the unit turned 30 degrees (Revit refused to turn a unit already connected to ducts), the wall 300 mm away.
- **TV3 - IN PART.** 509 air terminals read, none mismatched; 37 units given instead were named as not terminals. **Still owed:** the grille straight on a fan coil unit, and the negative.
- **TV5 - IN PART.** 1,053 ducts: 266 with flow, all within 0.1 m/s of Revit's own Velocity; 787 with no flow, not given a velocity. **Still owed:** an oval duct - none was confirmed among them.
- **TV6 - PASS.** Two 50.8 pipes in line: `connected` 1, gap 0.0 mm. The same two meeting at a corner: `connected` 0, *not facing each other - 90 degrees ... A corner needs an elbow, not a join*.
- **TV8 - IN PART.** *lighting*: 706 elements on 113 circuits, 144 of them said not to be lighting fixtures; a circuit name nothing has: none selected, *No circuit matched*. **Still owed:** fire alarm (the model has no such circuit) and the socket-only negative.
- **TV12 - PASS.** 37 units in two groups, split by their place in the list rather than by where they stand: 36 links, so one joins the two groups, and the listed lengths add up to `totalLengthMm`, 311,201. Mode continuous the same, 354,913.
- **Not run:** TV4 (no pipe in the Plumbing copy has a flow: 3,056 read), TV7, TV9 (needs Revit 2026 or 2027), TV10, TV11 (no flow arrow family found on that PC), TV13, TV14, TV15.

Nothing here signs or promotes anything.
