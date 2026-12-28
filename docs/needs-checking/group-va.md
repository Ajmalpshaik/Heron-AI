# Needs checking — Group VA

> One group of [the register](../NEEDS-CHECKING.md), in its own file since 2026-12-28 so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there. Written by
> [`tools/split-needs-checking.py`](../../tools/split-needs-checking.py).

## Group VA - reports and sizes that were wrong, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Tracked as GitHub issue [#2529](https://github.com/Ajmalpshaik/Heron-AI/issues/2529) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** each tool below gave a wrong answer in quiet words: a neighbour's ceiling height, a family that was never missing, a room
that was *not there*, a room measured without its curved wall, an oval duct one size too small, a file replaced and not named. All
were found by reading the code and repaired by a session with no Revit. What ran since is at the end. **Nothing here is a proof.**

**What was checked without Revit:** the cards compile for Revit 2020 to 2027. The C# of the tools in VA1 to VA20 ran against a stand-in
model, in `tests/test_reports_say_what_is_so.py` and `tests/test_lined_duct_speed.py`. The ones in VA21, VA23 and VA24 were read as text only.

**Where:** a new scratch project in millimetres, **never a real job model**. Revit 2024 first, the last check on Revit 2020.
*Area and Volume Computations* stays at Revit's own *At wall finish*. Walls are `[a 200 mm wall type]`, such as *Generic - 200mm*.

**How the calls are written:** each line of `values` is one `name=value`, millimetres. `[ ]` is what to fill in from the model. The
rooms are handed in with a selection, by id or by hand.

| ID | Do this | Pass looks like |
|---|---|---|
| | *A room beside a ceiling* ([row 5b-2361](../fragment-issues/row-5b-2361.md), `MEASURE_CEILING_HEIGHT` version 6; the run below was version 5) | |
| **VA1** | **Make it.** `CREATE_WALL`, `level=[Level 1]`, `wallType=[a 200 mm wall type]`, `structural=false`, `height=3500`, `points=-100,-100,0; 10300,-100,0; 10300,4100,0; -100,4100,0; -100,-100,0`; again with `points=5100,-100,0; 5100,4100,0`. `PLACE_ROOMS`, `levelId=[Level 1]`, `phaseId=[the last phase, such as New Construction]`, `placeKind=rooms`, `points=2500,2000,0; 7700,2000,0`, `names=First,Second`. `SET_ROOM_LIMITS` on both, `upperLevel=[Level 1]`, `limitOffset=3000`. `CREATE_FLOOR`, `level=[Level 1]`, `floorType=[a CEILING type]`, `heightAboveLevel=2700`, `boundary=0,0,0; 5210,0,0; 5210,4000,0; 0,4000,0`. Then `revit_read` `MEASURE_CEILING_HEIGHT` on both rooms | First: 2700 mm. Second: in `noCeiling`, and a finding with its name and id says *NO CEILING of its own*, that the ceiling's id *only touches its edge in plan*, and that it is the room beside's. Version 4 gave Second 2700 too |
| **VA2** | **The limit below it.** `SET_ROOM_LIMITS` on Second, `upperLevel=[Level 1]`, `limitOffset=2500`; measure Second again. Then the same on First, and measure First. Then both rooms with the ceiling undone | Second in `noCeiling`, not in `limitBelowCeiling`, and one finding, *NO CEILING of its own in this model for 1 room(s) or space(s)*, with its name and id. With no ceiling at all: the same one line for 2, naming both. First: *NO CEILING MEASURED - it stops at its upper limit, 2500 mm above its floor*, as before |
| **VA3** | **Further in.** Both limits back to 3000, the ceiling's edge at 5300 in place of 5210 (undo it and make it again) | Both 2700, and a finding says Second's ceiling covers only 2% of it, that most of that ceiling lies outside it, and *it may be the room beside's* |
| **VA4** | *Must not change:* **a room with its own ceiling**, a ceiling over both rooms, and a room with none. The same call on version 4 and on this one | The same heights. For the ceiling over both, each room's own height in one sentence, as before. New in version 6: the room with none is named by the line of VA2 |
| **VA5** | **The ceiling in a link.** The model of VA1 with its ceiling, linked into a project that holds only the walls and rooms; `includeLinks=true` | First is measured under the linked ceiling. Second: *no linked ceiling over it*, and that the linked one only touches its edge |
| | *A routing rule set to None* ([row 5b-2328](../fragment-issues/row-5b-2328.md)) | |
| **VA6** | **Make it by hand:** two copies of a pipe type that has elbows. In *Routing Preferences* of the first set Elbow to None; in the second add an Elbow row, None, for 65 to 150, under the first row, which is given 15 to 50. Then `revit_read` `REPORT_ROUTING_PREFERENCES` on both | *Elbows rule 0* of the first and *rule 1* of the second read *None - no part is set* and are in `noneRules`, which has two. `missingFamilies` is as many as really are not loaded, 0 here. The first says *no rule here sets a part, so this type places no Elbows at all*. The second is covered *15 to 50 mm* and no further. **Write down** if Revit gives a None row another way: then it still reads as not loaded |
| **VA7** | **The types of an empty project.** The same report with nothing selected in the model that gave 18 missing families on 2026-12-19, or in any with the *Default* pipe types | Each rule on a *Default* type reads None or not loaded, as its own Routing Preferences window shows. **Write down** how many of the 18 are which |
| **VA8** | **Copied,** by version 5 of the tool. `revit_change` `COPY_ROUTING_PREFERENCES`, `dry_run=true`, on a third pipe type, `sourceTypeName=[the second type of VA6]`, `groups=Elbows` | 1 rule copied, and `skipped` says rule 1 *is set to None* and that *no family is missing* |
| **VA9** | **A joint that fails on it.** `CREATE_MEP_RUNS`, `systemType=[a piping system type]`, `ductType=[the first type of VA6]`, `level=[Level 1]`, `runs=d50: 0,8000,2000; 2000,8000,2000`, and again with `runs=d50: 2000,8000,2000; 2000,10000,2000`; then `FIT_MEP_JOINTS` on the two, `toleranceMm=1` | Refused, nothing kept: *rule 0 None - no part is set*, and that at those sizes Revit inserts nothing. Never *a part not loaded*. If Revit joins them another way, **write down** what it made |
| **VA10** | *Must not change:* the same calls with `ductType=[the pipe type that has its elbow]` | One elbow, 1 fitted |
| | *A room by its name* ([row 5b-2329](../fragment-issues/row-5b-2329.md)) | |
| ~~**VA11**~~ | **Draw it, in a cropped plan:** turn *Crop View* on, round all the rooms and doors. In a plan with no crop Revit 2024 drew no path. In the plan of VA1 give the rooms the numbers 201 and 202 and the names *Office* and *Store*, put a door in the wall between them and one with the Mark *D-EXIT* in the east wall. `revit_change` `CREATE_PATHS_OF_TRAVEL`, `rooms=office; Store`, `toDoor=D-EXIT` | Two paths, their starts *room 201 "Office"* and *room 202 "Store"*. Version 1 refused both |
| ~~**VA12**~~ | **Ask for it.** `revit_read` `REPORT_PATHS_OF_TRAVEL` with `room=Office`; then `Office 201`; then `201`; then `Lobby` | The first three give the same paths, and the room reads *room 201 "Office"*, never *"Office 201"*. The last: none starts or ends there |
| ~~**VA13**~~ | **Must refuse.** `CREATE_PATHS_OF_TRAVEL`, `rooms=Lobby`, `toDoor=D-EXIT` | *No placed room on level ... is numbered or named "Lobby"*, nothing drawn, and the rooms listed as *201 "Office", 202 "Store"* |
| | *A room with a curved wall* ([row 5b-2330](../fragment-issues/row-5b-2330.md), `REPORT_ROOM_SPACE_DATA` version 3) | |
| ~~**VA14**~~ | **A half-round end.** `CREATE_WALL`, `level=[Level 1]`, `wallType=[a 200 mm wall type]`, `structural=false`, `height=3000`, `points=8000,19900,0; -100,19900,0; -100,24100,0; 8000,24100,0; arc 10100,22000 8000,19900`, then `PLACE_ROOMS`, `levelId=[Level 1]`, `phaseId=[the last phase, such as New Construction]`, `placeKind=rooms`, `points=4000,22000,0`; `revit_read` `REPORT_ROOM_SPACE_DATA` on it | 10000 x 4000 mm, rotation 0, area 38.28 m2, `irregular` 4.29. Version 2 gave 8000 x 4000 and an irregular below zero |
| ~~**VA15**~~ | **A round room.** `CREATE_WALL` as in VA14, `points=33100,22000,0; arc 30000,25100 26900,22000; arc 30000,18900 33100,22000`, `PLACE_ROOMS` as in VA14, `points=30000,22000,0`; the same report | 6000 x 6000 mm, rotation 0, area 28.27 m2, `irregular` 21.46, and not in `unmeasurable` |
| **VA16** | *Must not change:* **straight walls.** First and Second of VA1, a room turned 30 degrees and an L-shaped one, on version 2 and on this one | The same length, width, rotation and `irregular` |
| **VA17** | **The number once.** `identities` of the rooms above; then on a model with Spaces `READ_SPACE_LOADS` on two, and `REPORT_HVAC_ZONES` on a zone that holds them | *201 Office, Level 1*, never *201 Office 201*; the Spaces the same in both |
| | *An oval duct* ([row 5b-2522](../fragment-issues/row-5b-2522.md), `AUTO_SIZE_MEP` version 5; the run below was version 4, the same oval sizes without the open ends of [row 5b-2911](../fragment-issues/row-5b-2911.md)) | |
| **VA18** | **Width held.** A straight oval duct 350 x 150 on a system, one supply terminal on it with 330.4 L/s. A terminal seats straight only on a duct that is wide enough: with a wider one the numbers are others, as in the run below. `revit_change` `AUTO_SIZE_MEP` with `dry_run=true`, `targetVelocity=5`, `holdWidth=true`, `roundSizesMm` and `rectSizesMm` 100 to 1200 every 50 | 350 x 250, 4.5 m/s. Version 3 said 350 x 200, where the air goes at 5.4. With another flow: the speed is the flow over the oval's own area, and one size smaller is over 5 |
| **VA19** | **Height held, and no size that fits.** The same at 300 x 200 with `holdWidth=false`; then a 250 x 150 one with `holdWidth=true`. Then for real on the first | 400 x 200, 4.6 m/s. The second is refused by its id: it *needs 318 mm high*, and nothing is written. Revit kept 500 x 400 on 2026-12-28; **write down** if it keeps another size than the one asked for |
| **VA20** | *Must not change:* a rectangular duct 350 x 150 with the same flow, and a round one | 350 x 200, 4.7 m/s; the round one as version 3 |
| | *A file that was there* ([row 5b-2336](../fragment-issues/row-5b-2336.md), `OPEN_FAMILY_FOR_EDITING` version 5) | |
| **VA21** | **Twice into one folder.** `revit_change` `OPEN_FAMILY_FOR_EDITING`, `familyName=[a loaded family]`, `saveFolder=[an empty scratch folder]`; go back to the project, close the family, and the same again | The first: `replaced` empty and no such sentence. The second: *REPLACED a file that already stood in the folder:* and its full path, near the top, and the family is open. It is still replaced: whether it should be is [Q-130](../open-questions/tier-3.md) |
| **VA22** | **Revit 2020.** VA1, VA6, VA12, VA14 and VA21 again | As on Revit 2024 |
| | *Two tools of the starter checklist* ([row 5b-2340](../fragment-issues/row-5b-2340.md), [row 5b-2342](../fragment-issues/row-5b-2342.md)) | |
| **VA23** | **Files the model needs.** `revit_read` `REPORT_EXTERNAL_REFERENCES` on a model with one link loaded, one unloaded by hand and one whose file was renamed | The three in `references`; the second in `unloaded`, the third in `unresolved`; `notRead` empty and `stateNotRead` 0. The same as version 1. **Write down** anything it names in `notRead` |
| **VA24** | **Rooms at fault.** `SELECT_UNENCLOSED_ROOMS`, `includeRooms=true`, `includeSpaces=false`, on one enclosed room, one placed outside the walls and one never placed. Again with `includeLinks=true` where that model is a link. Then the starter checklist, saved under a scratch name and run | The second in `unenclosed`, the third in `unplaced`, `notRead` empty. The linked ones by name with the number once. Five checks run, none held back, each row says *is DRAFT - not proven yet*; a room at fault is still FAIL and offers *Select in Revit*. Delete the scratch checklist |

### Run on Revit 2024, 2026-12-28

By the parent session through Heron, on a scratch model, from `6c5876465`; what is marked version 6 from `675694ee4`. A check not named here has not run.

| ID | Result | Left |
|---|---|---|
| VA1 | **PASS on version 5.** First 2700 mm. Second in `noCeiling`, and the ceiling *only touches its edge* | once more on version 6 |
| VA2 | **First: PASS,** *it stops at its upper limit, 2500 mm above its floor*. **Second: `findings` was EMPTY.** It was in `noCeiling` and nothing said so. The same with two rooms that have no ceiling anywhere near: `noCeiling` 2, `findings` 0. Repaired in version 6. **Version 6 over every room of the project: PASS.** 34 rooms in `noCeiling`; one line names 19 of them by name and id, another names the other 15 as NOT MEASURED, with no extent. 19 and 15 make 34, so none is unsaid, and no room with a ceiling is in either line | Second at limit 2500, on version 6 |
| VA3 | **PASS on version 5.** Both 2700, and the 2% said | once more on version 6 |
| VA4 | **PASS, in two runs.** Version 5: the ceiling over both, each room's own height in one sentence. Version 6: a room with its own ceiling reads 2700 mm, 100 %, and has no line; the rooms with none are named | the ceiling over both, once more on version 6 |
| VA7 | **Run in this model only:** 18 types, 56 empty groups, no rule that is None and no missing family. It is not the model of 2026-12-19 | that model, or one with the *Default* pipe types |
| VA11 | **PASS.** `rooms=vaoffice; VaStore` found both, each in the case it was typed. In a plan with **no crop** both were `notFound` with Revit's own words, *The view ...*, and the outcome was NOTHING CHANGED. With the plan cropped: 2 paths, status *ResultAffectedByCrop*. The step now asks for a cropped plan | |
| VA12 | **PASS** by name, by name and number, and by number. *Lobby*: none starts or ends there. The room reads *901 "VaOffice"*; the path 7.92 m | |
| VA13 | **PASS** | |
| VA14 | **PASS.** 10000 x 4000, 38.28 m2, `irregular` 4.29 | |
| VA15 | **PASS.** 6000 x 6000, 28.27 m2, `irregular` 21.46, `unmeasurable` 0 | |
| VA16 | **Part, PASS.** The two straight rooms | the turned room and the L-shaped one |
| VA17 | **Part, PASS.** Rooms | Spaces and zones |
| VA18 | **PASS with other numbers.** An oval of 500 x 250 with 773.9 L/s, width held, 5 m/s: 500 x 400 at 4.7 m/s. At 517.9 L/s it stays 500 x 250, at 4.6 | once more on version 5 |
| VA19 | **Part, PASS with other numbers.** For real on the oval of VA18: KEPT, and Revit's own Size reads *500 mm/400 mm* and its Velocity 4.7 m/s. **So Revit accepts 500 x 400 and gives the flow back.** At 1 m/s with the width held: REFUSED by its id, it needs 1655 mm high, nothing written | the height held, `holdWidth=false`; once more on version 5 |
| VA20 | **Part, PASS.** Rectangular: 500 x 250, 521.6 L/s, 4.2 m/s | the round one; once more on version 5 |
| VA23 | **Part, PASS.** 4 references, 1 unresolved, `notRead` 0, `stateNotRead` 0 | a link unloaded by hand |
| VA24 | **Part.** Rooms read, `notRead` 0, and nothing at fault in that model | rooms at fault, the linked ones, and the starter checklist itself |

**Not run:** VA5, VA6, VA8, VA9, VA10, VA21 and VA22. VA6 is made by a hand edit, and VA8 to VA10 need it.

Nothing here signs or promotes anything.
