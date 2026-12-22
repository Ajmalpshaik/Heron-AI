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
| **TV6** | `CONNECT_OPEN_ENDS` version 2: two equal pipes meeting at a corner with no elbow; then two in line | The corner is not joined and the angle is said; the two in line are joined |
| **TV7** | `CONNECT_AIR_TERMINALS` version 6: a grille 740 mm below the main | The reply gives both reasons it needs a drop, and nothing says a tap is cut |
| **TV8** | `SELECT_BY_ELECTRICAL_CIRCUIT` version 5: two lights and one socket on a circuit, *select the lighting circuits*; then *fire alarm* | The two lights and the socket, with 1 counted as sharing; the fire alarm circuit's devices. **Negative:** only socket circuits - nothing selected, and it says no circuit matched |
| **TV9** | `REPORT_HVAC_ZONES` version 3, `COUNT_BY_SPATIAL_CONTAINER` version 6, `REPORT_SPACE_ENVELOPE` version 2, on Revit 2026 or 2027: a zone holding two spaces with devices | The zone is named and both spaces are in it. **Negative:** a space in no zone is said to be in none |
| **TV10** | `PLACE_FABRICATION_PART` version 2: a part at 5000, 3000, 2700 (needs a fabrication configuration) | A dimension in Revit reads those three numbers |
| **TV11** | `PLACE_FLOW_ARROWS` version 2: arrows on a branch and its main | Each points with the flow; one Revit will not turn is taken away and named |
| **TV12** | `PLAN_CONNECTION_ORDER` version 2: two groups of terminals apart | The way between the groups is in the list and in the length |
| **TV13** | A small room for the sprinkler layout exactly two modules long, 8 x 8 m at 4 m; then ceiling height 3 | 4 heads, not 9. **Negative:** a ceiling height of 3 (metres, not millimetres) is refused |
| **TV14** | Building loads: Finalize one Space on a project whose cooling load shows in kW; a Space behind a curtain wall in the 3D view; a Space under a roof with an access hatch | The read-back table is right to the digit; the curtain wall is not in the *refused* colour; the hatch is counted in the roof. Spaces finalized before 2026-12-22 need calculating again |
| **TV15** | The new method *put fire dampers where ducts cross fire walls* (`fire-dampers`), whole, on a scratch copy | The list is shown before anything is placed; dampers only at rated walls. **Negative:** an unrated wall gets none |

Nothing here signs or promotes anything.
