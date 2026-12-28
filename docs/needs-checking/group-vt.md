# Needs checking — Group VT

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group VT - a hole and a sleeve sized for the slant, and copies that keep their system, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Tracked as GitHub issue [#2664](https://github.com/Ajmalpshaik/Heron-AI/issues/2664) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** a duct that crosses a wall on a slant was given a hole of its own size ([row 5b-2970](../fragment-issues/row-5b-2970.md)), such a hole read OK ([row 5b-2971](../fragment-issues/row-5b-2971.md)), and a sleeve was checked
the same way ([row 5b-2972](../fragment-issues/row-5b-2972.md)) and only by the placed sleeve's own parameters ([row 5b-2978](../fragment-issues/row-5b-2978.md)). A look set on hidden elements read as if it could be seen
([row 5b-2973](../fragment-issues/row-5b-2973.md)), *name the phase* named none ([row 5b-2974](../fragment-issues/row-5b-2974.md)), pipes copied without their fittings came out open ([row 5b-2975](../fragment-issues/row-5b-2975.md)) and without their system
([row 5b-2976](../fragment-issues/row-5b-2976.md)), insulation could be taken for a joint ([row 5b-2977](../fragment-issues/row-5b-2977.md)), and joined pipes with no system took none ([row 5b-2979](../fragment-issues/row-5b-2979.md)).

**What was checked without Revit:** the C# compiles for Revit 2020 to 2027, and the cards' own lines run against stand-ins in
`tests/test_openings_on_a_slant.py`, `tests/test_the_reason_is_told.py`, `tests/test_room_phase_said.py` and
`tests/test_copies_keep_their_system.py`. **Nothing here is a proof.**

**Where:** a scratch copy of a sample project, never a job. Walls 200 thick. Every change through `revit_change`, one Undo after each,
nothing saved. Revit 2024 first, then 2020.

| ID | Do this | Pass looks like |
|---|---|---|
| | *The hole for a run* - `PROPOSE_MEP_OPENINGS`, clearance 50 | |
| **VT1** | **A 350 x 200 duct at 20 degrees to the wall** | About 1690 x 300, the angle said |
| **VT2** | **Square through the wall,** 600 x 300 | 700 x 400, no word of an angle |
| **VT3** | **A duct that climbs at 45 degrees** | Taller than the duct is high, the angle said |
| **VT4** | **A riser turned 30 degrees in plan,** 250 x 100, through a floor | 350 x 200, its first side 30 degrees from the model's X |
| **VT5** | **A flex duct** that bends near the wall | One line, sized on both faces |
| **VT6** | *Must be refused:* **a run almost along the wall,** 5 degrees | No size, and the reason |
| **VT7** | **A linked wall,** then a curved wall | The size in the linked wall's own place. The curved one keeps the square size and says so |
| **VT8** | **Every wall of the model** handed in with one duct | No far wall is named |
| **VT9** | *Must propose nothing:* **a duct through an opening already in the wall,** and a riser through one in a floor | 0 proposed. One line each: which opening it goes through |
| | *Does the run fit* - `AUDIT_MEP_OPENINGS` | |
| **VT10** | **VT1's duct through a 450 x 300 opening** | TOO SMALL, with both sizes. In `notFitting` |
| **VT11** | **A duct that fits,** then the same moved 80 to one side | OK with what is left. Then TOUCHES THE EDGE with how far past |
| **VT12** | **A floor opening and a turned riser,** then moved | OK, then past the edge |
| **VT13** | **A hosted void family** as the hole | Judged by its own Width and Height, or SIZE NOT READ. Never OK by its box alone |
| **VT14** | **A hole in a curved wall,** and two runs in one hole | SIZE NOT READ. COMBINED, each run judged on its own |
| | *Sleeves* - `CHECK_SLEEVE_SIZE`, clearance 0 | |
| **VT15** | **A pipe of 150 square through a 610 opening family** that keeps its size on the type | *Width on its type = 610 mm*, needs 152 |
| **VT16** | **The same pipe at 25 degrees** in the 200 wall | *25 degrees off the sleeve's own line over N mm of sleeve*, and what it needs worked out from that N |
| **VT17** | *Must not pass:* **a family with none of the names** | NOT CHECKED, with the lengths it has, on it and on its type |
| | *A look on what is hidden* - `OVERRIDE_GRAPHICS_IN_VIEW` | |
| **VT18** | **Four walls, one a curtain wall.** Then the same with one hidden in the view | No word. Then that one is named, and the look shows when it is unhidden |
| | *The phase* - `PLACE_ROOMS` | |
| **VT19** | *Must be refused:* **no phase named** in a model with two | Both named, and the one the view in front shows. Nothing placed |
| **VT20** | **No phase named** in a model with one | Placed, and `phaseUsed` names it |
| | *Copies* - a joined run: pipe, elbow, pipe, on one system | |
| **VT21** | **One pipe, by an offset.** `COPY_ELEMENTS` | System Type as the original's, System Name not blank. Said, with the open end |
| **VT22** | **Both pipes, no elbow.** Then with the elbow | Two open ends. Then no word of open ends |
| **VT23** | **One pipe onto another level,** then three round a point | The system back on every copy |
| **VT24** | *Must not change:* **a wall alone** | `findings` empty |
| **VT25** | **The pipe as a mirrored copy.** `MIRROR_ELEMENTS`; then in place | Its system back and the open end, both said. In place as before |
| **VT26** | **The pipe, then an insulated duct.** `CREATE_SIMILAR` | Its system back in `eachNew`, and System Type not among what differs |
| **VT27** | **The pipe out of another open project** that has the type by name here. `COPY_ELEMENTS_BETWEEN_DOCUMENTS` | On this model's type of that name |
| **VT28** | **The same with no type of that name here** | Copied, and the type that is missing is named |
| **VT30** | **Two pipes and their two elbows** out of a closed loop. `COPY_ELEMENTS` | Both on the original's type, System Name filled, each joint between the copies still joined |
| **VT31** | **Pipe, elbow, pipe** of an open run, copied whole | Both on it, and no line that one is not |
| **VT37** | **VT31 with three pipes and two elbows.** Then `MIRROR_ELEMENTS` as a copy | All three on it once kept, and nothing said about a system |
| **VT32** | **VT30 as a mirrored copy.** `MIRROR_ELEMENTS` | As VT30 |
| **VT33** | **VT30 out of another open project.** `COPY_ELEMENTS_BETWEEN_DOCUMENTS` | As VT30, on this model's type of that name |
| | *A run with no system* - `SET_MEP_SYSTEM_TYPE` | |
| **VT34** | **Two pipes joined by elbows, all on Undefined,** both handed in | 2 changed, the joints opened and closed again, all still joined |
| **VT35** | *Must change nothing:* **one of them alone** | The other named as one to hand in too. No joint opened |
| **VT36** | **A run that has a system,** another type | As version 2 |
| **VT40** | *Must be refused:* **VT34 with one piece borrowed** by another user, in a workshared model | The piece and the user named. No joint opened |
| **VT38** | **A pipe whose copy lands on an open pipe end.** `COPY_ELEMENTS`, then `CREATE_SIMILAR` | Where Revit joins them: left on the older one's system, and the older one named |
| **VT39** | **A copied loop with a tap on the side of a pipe,** then one of fabrication parts | Each on its system, or the reason said. Every joint still there |
| | *What a flex is joined to* - `RESHAPE_FLEX` | |
| **VT29** | **An insulated flex joined at both ends,** points left out | Both ends still joined, to the duct and the terminal by id. Both gaps 0 |

### Run on Revit 2024, 2026-12-28

By the parent session through Heron, on a scratch project. VT1 to VT14 at 24ffb7a76, VT8, VT9 and VT18 at cb4c746d5, where VT1 was run
again. VT15 to VT23 and VT26 at 00aec5c1e, the rest at fcd191995, VT30, VT34 and VT36 again at 4d3145ab4. Revit 2020: NOT RUN.

| ID | Result |
|---|---|
| VT1 | **PASS.** 1690 x 300; by hand 1689 |
| VT2 | **PASS.** 700 x 400, no word of an angle |
| VT3 | **PASS.** 350 x 483, *taller than the duct is high* |
| VT4 | **PASS.** 350 x 200, turned 30 |
| VT5 | **PASS.** One line, 324 x 200 at 63 degrees; by hand 323.6 |
| VT6 | **PASS.** No size, said |
| VT7 | **PASS for the curved wall,** 450 x 300 for a straight crossing. A linked wall: NOT RUN |
| VT8 | **PASS.** None named |
| VT9 | **PASS,** wall and floor. 0 proposed, both pairs in `openedAlready` |
| VT10 | **PASS.** *TOO SMALL: needs 1590 x 200 mm, the hole is 450 x 300 mm* |
| VT11 | **PASS.** 50 mm left; moved 80, 30 mm past |
| VT12 | **PASS.** 76 mm left; moved 250, 152 mm past. By hand 76 and 151.6 |
| VT13 | NOT RUN |
| VT14 | **PASS,** both |
| VT15 | **PASS.** *Width on its type = 610 mm*; needs 152.4, 202.4 and 272.4 at a clearance of 0, 25 and 60 |
| VT16 | **PASS.** 280, *25 degrees off the sleeve's own line over 240 mm of sleeve*: the opening's depth with its trim |
| VT17 | **PASS.** NOT CHECKED, its three lengths named |
| VT18 | **PASS,** both |
| VT19 | **PASS** |
| VT20 | NOT RUN: no model with one phase |
| VT21 | **PASS.** Set back, read back, System Name filled, one open end said |
| VT22 | **PASS.** Two ends, then none |
| VT23 | **PASS** |
| VT24 | **PASS** |
| VT25 | **PASS** as a copy |
| VT26 | **PASS for the pipe.** The insulated duct: NOT RUN |
| VT27 | **PASS** |
| VT28 | NOT RUN |
| VT29 | **PASS,** still joined at both ends. A shape too long for the flex: nothing kept |
| VT30 | FAIL at 00aec5c1e, both pipes stayed Undefined. **PASS at fcd191995,** once and with a count of 3 |
| VT31 | FAIL at fcd191995: both pipes were right, and one was said to be wrong. **PASS at 4d3145ab4,** nothing said |
| VT32, VT33 | **PASS** |
| VT34 | **PASS.** 2 changed |
| VT35 | **PASS.** Refused, the other named |
| VT36 | **PASS** |
| VT37 | **PASS at 4d3145ab4,** both cards. Between two documents: NOT RUN |
| VT38 to VT40 | NOT RUN |
