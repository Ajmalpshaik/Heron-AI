# Needs checking — Group VN

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group VN - a no that reads as a no, links that have a place, and a room's own height, repaired on 2026-12-28 - PARTLY RUN ON REVIT 2024 (2026-12-28)

**Tracked as GitHub issue [#2608](https://github.com/Ajmalpshaik/Heron-AI/issues/2608) since 2026-12-28** - the checks still owed are listed there; tick the group in that issue when they are done. Every result stays in this file.

**Why:** a day of everyday jobs on Revit 2024 showed tools that said no in plain words while the answer opened with *NOTHING CHANGED*, *KEPT* or
*ANSWERED* ([row 5b-2880](../fragment-issues/row-5b-2880.md), [5b-2697](../fragment-issues/row-5b-2697.md), [5b-2820](../fragment-issues/row-5b-2820.md),
[5b-2870](../fragment-issues/row-5b-2870.md)), devices above a ceiling that were in no room ([5b-2886](../fragment-issues/row-5b-2886.md)), a link said to
have no position ([5b-2882](../fragment-issues/row-5b-2882.md)), a duct measured as a fitting ([5b-2887](../fragment-issues/row-5b-2887.md)), and words that
did not fit the job ([5b-2881](../fragment-issues/row-5b-2881.md), [5b-2883](../fragment-issues/row-5b-2883.md), [5b-2810](../fragment-issues/row-5b-2810.md)).
All repaired by a session with no Revit.

**What was checked without Revit:** the C# compiles for Revit 2020 to 2027. `tests/test_a_no_reads_as_a_no_run.py` runs these cards against a
stand-in, or reads their C# where a stand-in would only repeat it, and fails on the cards before. **Nothing here is a proof.**

**Where:** a scratch project, nothing saved. Every change through `revit_change` with one Undo after it. *REFUSED*, *NOTHING CHANGED* and *KEPT* are the
word the answer opens with. Revit 2024 first, then 2020, then 2027. **VN1 to VN5** need a room given a height of 3400 mm, a ceiling in it at 2700, a
second level a few millimetres above the room's own, and four devices and two valves at 3000.

| ID | Do this | Pass looks like |
|---|---|---|
| | *A room's own height* | |
| **VN1** | `FILTER_ELEMENTS_IN_ROOM`, that room, the six | All six inside, and in `inCeilingVoid` |
| **VN2** | `COUNT_BY_SPATIAL_CONTAINER`, `containerKind=room`, the six | 6 in the room, `unplaced` 0 |
| **VN3** | `CHECK_ROOM_MEP_COMPLETENESS`, a rule of 4 devices in that room | The room is not short |
| **VN4** | `ASSIGN_LOCATION_DATA`, the six, a spare text parameter for the room | KEPT, 6 written |
| **VN5** | *Must stay out:* one device at 3600, then one below the floor. VN1, VN2 and VN4 on it | Outside, unplaced, not written, each with its reason |
| | *A no that reads as a no* | |
| **VN6** | *Must be refused:* `COPY_ROUTING_PREFERENCES` from a type that is not there | REFUSED |
| **VN7** | The same, from the type to itself | NOTHING CHANGED, and it says that this is the type to copy from |
| **VN8** | The same, from another type; then again; then the source as *Family: Type*; then a name several families have, whose type in the target's own family has no rules | KEPT, and the type's Routing Preferences are the source's: elbows, junctions, sizes. NOTHING CHANGED, *the same already*. Taken as by its name. NOTHING CHANGED, and `findings` name the source with its family and say it has no rule |
| **VN9** | *Must be refused:* `SELECT_BY_WORKSET` in a model with no worksets | REFUSED |
| **VN10** | *Must be refused:* `SELECT_BY_PHASE` with a phase that is not there; then with a real one | REFUSED with the phases named. Then ANSWERED |
| **VN11** | *Must be refused:* `CREATE_REFERENCE_PLANES` in a project; then in a family | REFUSED, naming `CREATE_PROJECT_REFERENCE_PLANES`. Then KEPT |
| **VN12** | `EXTRACT_CAD_CURVES`: *must be refused* on a wall, and with a layer the import has not got; then an import with no layer named | REFUSED twice. Then NOTHING CHANGED with the layers listed |
| **VN13** | *Must be refused:* `PLACE_REINFORCEMENT_SYMBOLS` on a wall alone | REFUSED |
| **VN14** | `MOVE_ELEMENTS` up 100: *must be refused* for one member of a model group, and for one pinned element; then the member with a free element; then a wall alone; then the wall 300 across and 100 up | REFUSED twice. KEPT, 1 moved, and the group named. REFUSED with the Base Offset to set, or moved if Revit does lift it. KEPT, and the 100 up said not to be done |
| **VN15** | `CREATE_3D_VIEW`: *must be refused* with a floor plan's type; then a 3D type and a name already taken | REFUSED. Then KEPT if a view was made: never REFUSED beside a view that is there |
| | *Every element given was passed over* | |
| **VN16** | `MAXIMIZE_DATUM_EXTENTS`, run for real: a grid already at full length; a grid pulled short; one short in height only; *must be refused*, a wall | NOTHING CHANGED and nothing in Undo. KEPT, long again. KEPT. REFUSED |
| **VN17** | Revit 2025 and later. `ATTACH_WALLS`: *must be refused* on a duct; `detach=true` on a wall with nothing attached; a wall under a floor with the duct | REFUSED. NOTHING CHANGED. KEPT, and the duct is named |
| **VN18** | `PAINT_FACES`: *must be refused* on a duct; `remove=true` on a wall with no paint; a real paint | REFUSED. NOTHING CHANGED. KEPT |
| **VN19** | `PLACE_WALL_SWEEPS`: *must be refused* on a duct; a wall with the duct | REFUSED. KEPT, 1 made |
| **VN20** | `EDIT_RAILING`: *must be refused*, `flip=true` on a wall; `reset=true` on a railing already on its host's path | REFUSED. NOTHING CHANGED |
| **VN21** | `EDIT_TOPOSOLID` simplify, run for real: *must be refused* on a wall; a flat toposolid with no shape points. Revit 2024 and later | REFUSED. NOTHING CHANGED, and nothing in Undo |
| | *Words, and links* | |
| **VN22** | `TRIM_EXTEND_ELEMENTS` on two walls; on two ducts | No word of MEP. Then the warning, with `FIT_MEP_JOINTS` |
| **VN23** | `ROTATE_ELEMENTS`, a link, 90 degrees about a point; then *must be refused*, with no pivot | KEPT, 1 rotated, nothing said to be unchecked. Then REFUSED, and the link's own origin offered |
| **VN24** | `REPORT_LOCATION` on the link | Where the origin of its own model is, in mm, and the degrees it is turned, as Revit shows |
| **VN25** | `STACK_TAGS`, three tags with a gap; then a tag Revit will not move | No `gap` in the answer, `gapMm` only. Then it says why |
| **VN26** | `LIST_VIEWS_ON_SHEET`, `REPORT_FAMILY_TABLES_IN_PROJECT`, `TAG_ELEMENTS_IN_VIEW`, `FIND_DUPLICATE_ELEMENTS` | No `started` and no `endsKnown` in any answer |
| **VN27** | `CREATE_MEP_RUNS`, `maxLengthMm=1000`: *must be refused*, a run of 5000; then one within it | REFUSED in words, nothing drawn, not *rolled back*. Then KEPT |
| **VN28** | `MEASURE_FITTING_AREA` on an elbow and a straight duct | One area, the elbow's, as before. The duct in `notAFitting` |
| **VN29** | `ACTIVATE_DOCUMENT` through `revit_show`, an open model that is behind. Heron's server started from this change | No line that it is not the model in front |
| | *To be seen first: nothing was changed* | |
| **VN30** | `SHAPE_WALL_TOPS_TO_ROOF` on a wall whose profile was edited, with a dimension to its base edge and one to its end ([row 5b-2885](../fragment-issues/row-5b-2885.md)) | **Write down** what Revit does: both stay, one goes, or nothing is kept |

### Run on Revit 2024, 2026-12-28

By the parent session through Heron, in a scratch project, at 1c94c7858, the devices of VN1 to VN5 being air terminals. After it
`COUNT_BY_SPATIAL_CONTAINER`, `COPY_ROUTING_PREFERENCES` and `MOVE_ELEMENTS` were repaired for what it showed, and `CHECK_ROOM_MEP_COMPLETENESS`
and `ROTATE_ELEMENTS` say more than they did. The first four were run again the same day at ef4a6c9c3. Revit 2020 and Revit 2027: NOT RUN.

| ID | Result |
|---|---|
| VN1 | **PASS.** The devices at 3000 inside and in `inCeilingVoid`; one 9 m away outside |
| VN2 | **PASS.** The devices at 3000 in the room, and the ceiling void is said |
| VN3 | **PASS.** Short only when asked for 99 |
| VN4 | **PASS.** 3 written, the one outside left blank |
| VN5 | **PASS** for the device at 3600, and for both with VN1 and VN4. VN2 **FAILED** for the one below the floor: counted in the room. Repaired, and **PASS** at ef4a6c9c3: in no room, with the line about another storey. VN3 there: the room's own number is said, *has: Air Terminals (4 of 4)*, and the one below the floor is not in it |
| VN6 | **PASS** |
| VN7 | **PASS** |
| VN8 | **PASS** for the first two: KEPT, 3 rules in 2 groups, then NOTHING CHANGED. *Family: Type* was refused as not there, and a source with no rules did not say so in `findings`. Both repaired, and **PASS** at ef4a6c9c3: the first taken, *the same already*; the second NOTHING CHANGED, its family named and *has no rule in any of*. Two that fit equally: NOT RUN |
| VN9 | **PASS** |
| VN10 | **PASS,** both |
| VN11 | **PASS** in a project. In a family: NOT RUN |
| VN12 | **PASS** on a wall. With an import: NOT RUN |
| VN13 | **PASS** |
| VN14 | **PASS** for the group member, the pinned one, and the member with a free element. A wall alone, up 100: NOTHING CHANGED with no reason. Repaired, and **PASS** at ef4a6c9c3: REFUSED, *Base Offset 0 mm to 100 mm*. 300 across and 100 up: KEPT, 1 part of it, and the 100 up said not to be done. A wall with its top tied to a level: NOT RUN |
| VN15 | **PASS,** both |
| VN16 | **PASS:** NOTHING CHANGED, KEPT, and a wall REFUSED. A grid short in height only: NOT RUN |
| VN17 | NOT RUN: it needs Revit 2025, and the answer says so |
| VN18 | **PASS** |
| VN19 | **PASS,** both |
| VN20 | **PASS** for `flip`: a wall REFUSED, a railing KEPT. `reset` on a railing with no host: REFUSED and says so. `reset` on a hosted one: NOT RUN |
| VN21 | **PASS,** both |
| VN22 | **PASS,** both |
| VN23 | **PASS** about a point. With no pivot: REFUSED; the origin it offers came after, NOT RUN |
| VN24 | **PASS.** At the origin, 0 degrees; and after a turn of 90 degrees about a point 1000 mm along, where working it out by hand puts it |
| VN25 | NOT RUN with a tag Revit will not move. The three tags with a gap: not reported |
| VN26 | **PASS** |
| VN27 | **PASS,** both |
| VN28 | **PASS** for the straight duct, named and left out. With an elbow: NOT RUN |
| VN29 | NOT RUN |
| VN30 | NOT RUN |
