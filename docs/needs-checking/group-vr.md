# Needs checking — Group VR

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group VR - a door in the middle of a wall, open ends that are named, insulation that is no joint, a door from its point alone, a level for each piece, and a tag that prints nothing, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Tracked as GitHub issue [#2646](https://github.com/Ajmalpshaik/Heron-AI/issues/2646) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** everyday jobs on Revit 2024 showed a room that lost a dimension to the door in the middle of its wall
([row 5b-2930](../fragment-issues/row-5b-2930.md)), open ends that were counted and never named ([5b-2931](../fragment-issues/row-5b-2931.md),
[5b-2634](../fragment-issues/row-5b-2634.md)), insulation told as joined to its own duct ([5b-2932](../fragment-issues/row-5b-2932.md)), a window
refused for want of a room point it does not need ([5b-2933](../fragment-issues/row-5b-2933.md)), pieces along a run that no schedule by level lists
([5b-2934](../fragment-issues/row-5b-2934.md)), and tags that print a question mark with no word of it ([5b-2935](../fragment-issues/row-5b-2935.md)).
All repaired by a session with no Revit.

**What was checked without Revit:** the C# compiles for Revit 2020 to 2027. `tests/test_open_ends_and_rooms_run.py` and
`tests/test_levels_and_copied_values_run.py` run the cards' own C# against a stand-in, and fail on the cards before. **Nothing here is a proof.**

**Where:** a scratch project, nothing saved. Every change through `revit_change` with one Undo after it. *REFUSED*, *KEPT* and *ANSWERED* are the
word the answer opens with. Revit 2024 first, then 2020, then 2027.

| ID | Do this | Pass looks like |
|---|---|---|
| | *`DIMENSION_ROOMS`, version 4* | |
| **VR1** | Two rooms side by side, a door in the middle of two of their walls, `measureTo=inside`; then `outside` | Both directions of each room, the values Revit's own measure gives, `noReference` and `findings` empty |
| **VR2** | A room with no opening in any wall | The same two values as version 3 |
| **VR3** | A room closed on one side by a room separation line | The other direction made. `findings` names the room, the direction, the side and the line that stands there |
| | *`FIND_DEAD_ENDS`, version 2, `stubLength` left out unless it is given* | |
| **VR4** | A loose pipe | DEAD END for each end, `openEndCount` 2 and `openEndsFound` 1, each with its place in mm and its level. 500 mm is said as the stub length |
| **VR5** | Supply ducts with diffusers and three open ends, `stubLength=100`; then a pipe joined to equipment and open at the other end | `deadEnds` 0, three in `openOnServedRuns`, each with what its run serves. Then one, naming the equipment |
| **VR6** | *Must not be counted:* a unit or a damper joined to its ducts, its electrical connector not wired | No open end for it. *NOT COUNTED* with its id |
| | *`REPORT_CONNECTORS`, version 7* | |
| **VR7** | An insulated duct joined at both ends, then the insulation itself | *joined to* the neighbours only, *wrapped in* the insulation apart. The insulation is joined to its duct |
| **VR8** | An insulated duct with an open end | *OPEN, wrapped in*, `openConnectors` 1. Sizes and places in mm |
| **VR9** | A round and a rectangular duct in a project in inches | Sizes and places in the project's units, *diameter* for the round one |
| | *`PLACE_HOSTED_FAMILY`, version 10* | |
| **VR10** | A skylight in a flat roof from its point and a level alone | KEPT, in the roof, nothing asked about rooms |
| **VR11** | A window between two rooms, from its point and its level alone | KEPT, facing out. Its To Room, its From Room and its sill, as Properties and a schedule give them |
| **VR12** | A door the same way | The same, the room it swings into and the side it is hinged on. Compare with the plan |
| **VR13** | A door with `toRoomAt` only; a door with all four values | To Room as asked and the hinge side said. Then as version 9, with no *NOT ASKED* line |
| **VR14** | *Must be refused:* two points and one room point | REFUSED with both counts, nothing placed |
| | *`DISTRIBUTE_ALONG_RUN`, version 4* | |
| **VR15** | *Must be refused:* `spacingMm=0` | REFUSED |
| **VR16** | A desk, whose height is read-only, along a duct at 3500 mm; then up a riser | On the floor of the run's level, and told as not at the run's height. As many pieces as places. Then REFUSED, none left |
| **VR17** | Diffusers along a duct at 3500 mm whose level is not at 0; then up a riser | *Read back, they stand at 3500 mm*, each on the run's own level in `onLevel` and in Properties. Then each at its own height |
| **VR18** | One Undo after VR17 | None left |
| | *`TAG_ELEMENTS_IN_VIEW`, version 13* | |
| **VR19** | Ducts in a plan, a duct tag that shows *?* there | KEPT, and *PRINTS NOTHING* with as many as the picture shows, the tag type and Ducts |
| **VR20** | *Must stay silent:* a tag type that prints a size; rooms with a tag that prints the name | KEPT, no *PRINTS NOTHING* line |
| **VR21** | About 40 ducts in one call | **Write down** the seconds beside version 12's: the text needs one regeneration |

### Run on Revit 2024, 2026-12-28

By the parent session through Heron, in a scratch project, at 25d0f95408; VR19 to VR21 at 52b18f110; VR1 `outside`, VR2,
VR3, VR5 with equipment and VR10 at 4aacb06c3. Each change was taken back. After VR19 the sentence it answers with got the words *or the type holds no text at all*; nothing else moved. Revit 2020 and Revit 2027: NOT RUN.

| ID | Result |
|---|---|
| VR1 | **PASS.** A room 4800 by 4800 and one 2800 by 4800, doors in their walls: both directions of each, right in the picture. `outside`: 5200 by 5200 and 3200 by 5200, the walls' 200 added at each side, `findings` empty |
| VR2 | **PASS.** A room 8000 wide with no opening: 8000 |
| VR3 | **PASS.** The other direction made, 8000. The room is named with *bottom to top: on the bottom stands* the separation line and its id, *which is no wall and has no wall face*. A room that is not enclosed was named as such |
| VR4 | **PASS.** DEAD END twice, 2 ends with 1 element, places and level told |
| VR5 | **PASS** for the ducts: 0 dead ends, three named, each with the terminal its run serves. With equipment: a VAV box joined to its ducts, three open ends in `openOnServedRuns` and one on the unit itself; a closed pipe loop with a boiler and a pump, none |
| VR6 | NOT RUN |
| VR7 | **PASS,** both |
| VR8 | **PASS** |
| VR9 | NOT RUN |
| VR10 | **PASS.** A flat skylight 900 by 900 in a flat roof, in the roof's face at the point, nothing asked about rooms |
| VR11 | **PASS.** Facing out, both rooms and the sill told |
| VR12 | **PASS.** The room it swings into and *hinged on the left*, right in the plan |
| VR13 | **PASS,** both |
| VR14 | **PASS** |
| VR15 | **PASS** |
| VR16 | **PASS.** Five on the level's floor at 3600, *5 of 5 do NOT stand at the run's height*, five pieces in five places. The riser: REFUSED, none left |
| VR17 | **PASS.** Five at 3500 on a level at 3600, Elevation from Level -100. The riser: 100, 850, 1600, 2350 and 3100, all on that level |
| VR18 | NOT RUN |
| VR19 | **PASS.** Two ducts, a tag type that prints the system abbreviation: *2 of the 2 tag(s) placed*, with the type and Ducts |
| VR20 | **PASS,** both: the same two ducts with a size tag, and two rooms with a room tag. No such line |
| VR21 | 15 ducts, all the plan holds: 7.7 to 9.1 seconds, against 8.3 and 8.6 with version 12. No real difference. 40 ducts: NOT RUN |

**Four tools that read the same lists were looked at in the same run and are right:** `REPORT_SPACE_ENVELOPE` told every outside door and window, the
ones in the middle of their wall too. `CHECK_FLOW_DIRECTION` on three insulated ducts counted their six joints and no insulation.
`OFFSET_MEP_SECTION` and `CONNECT_AIR_TERMINALS`, each a dry run on an insulated duct, did not take the insulation for a joint.
