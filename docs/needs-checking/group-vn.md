# Needs checking — Group VN

> One group of [the register](../NEEDS-CHECKING.md), in its own file so that it can be read
> alone. **The register's rules, and every group's place in it, are on that page.** A new row
> for this group goes in this file. [`tools/needs-checking-register.py`](../../tools/needs-checking-register.py)
> reads it back into the register for every tool that reads the register, so a row here is seen
> exactly as it was seen there.

## Group VN - a no that reads as a no, links that have a place, and a room's own height, repaired on 2026-12-28 - BUILT, NOT RUN IN REVIT (2026-12-28)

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
| **VN8** | The same, from another type; then again | KEPT, and the type's Routing Preferences are the source's: elbows, junctions, sizes. Then NOTHING CHANGED, *the same already* |
| **VN9** | *Must be refused:* `SELECT_BY_WORKSET` in a model with no worksets | REFUSED |
| **VN10** | *Must be refused:* `SELECT_BY_PHASE` with a phase that is not there; then with a real one | REFUSED with the phases named. Then ANSWERED |
| **VN11** | *Must be refused:* `CREATE_REFERENCE_PLANES` in a project; then in a family | REFUSED, naming `CREATE_PROJECT_REFERENCE_PLANES`. Then KEPT |
| **VN12** | `EXTRACT_CAD_CURVES`: *must be refused* on a wall, and with a layer the import has not got; then an import with no layer named | REFUSED twice. Then NOTHING CHANGED with the layers listed |
| **VN13** | *Must be refused:* `PLACE_REINFORCEMENT_SYMBOLS` on a wall alone | REFUSED |
| **VN14** | `MOVE_ELEMENTS` up 100: *must be refused* for one member of a model group, and for one pinned element; then the member with a free element | REFUSED twice. Then KEPT, 1 moved, and the group named |
| **VN15** | `CREATE_3D_VIEW`: *must be refused* with a floor plan's type; then a 3D type and a name already taken | REFUSED. Then KEPT if a view was made: never REFUSED beside a view that is there |
| | *Every element given was passed over* | |
| **VN16** | `MAXIMIZE_DATUM_EXTENTS`, run for real: a grid already at full length; a grid pulled short; one short in height only; *must be refused*, a wall | NOTHING CHANGED and nothing in Undo. KEPT, long again. KEPT. REFUSED |
| **VN17** | `ATTACH_WALLS`: *must be refused* on a duct; `detach=true` on a wall with nothing attached; a wall under a floor with the duct | REFUSED. NOTHING CHANGED. KEPT, and the duct is named |
| **VN18** | `PAINT_FACES`: *must be refused* on a duct; `remove=true` on a wall with no paint; a real paint | REFUSED. NOTHING CHANGED. KEPT |
| **VN19** | `PLACE_WALL_SWEEPS`: *must be refused* on a duct; a wall with the duct | REFUSED. KEPT, 1 made |
| **VN20** | `EDIT_RAILING`: *must be refused*, `flip=true` on a wall; `reset=true` on a railing already on its host's path | REFUSED. NOTHING CHANGED |
| **VN21** | `EDIT_TOPOSOLID` simplify, run for real: *must be refused* on a wall; a flat toposolid with no shape points. Revit 2024 and later | REFUSED. NOTHING CHANGED, and nothing in Undo |
| | *Words, and links* | |
| **VN22** | `TRIM_EXTEND_ELEMENTS` on two walls; on two ducts | No word of MEP. Then the warning, with `FIT_MEP_JOINTS` |
| **VN23** | `ROTATE_ELEMENTS`, a link, 90 degrees | KEPT, 1 rotated, nothing said to be unchecked |
| **VN24** | `REPORT_LOCATION` on the link | Where the origin of its own model is, in mm, and the degrees it is turned, as Revit shows |
| **VN25** | `STACK_TAGS`, three tags with a gap; then a tag Revit will not move | No `gap` in the answer, `gapMm` only. Then it says why |
| **VN26** | `LIST_VIEWS_ON_SHEET`, `REPORT_FAMILY_TABLES_IN_PROJECT`, `TAG_ELEMENTS_IN_VIEW`, `FIND_DUPLICATE_ELEMENTS` | No `started` and no `endsKnown` in any answer |
| **VN27** | `CREATE_MEP_RUNS`, `maxLengthMm=1000`: *must be refused*, a run of 5000; then one within it | REFUSED in words, nothing drawn, not *rolled back*. Then KEPT |
| **VN28** | `MEASURE_FITTING_AREA` on an elbow and a straight duct | One area, the elbow's, as before. The duct in `notAFitting` |
| **VN29** | `ACTIVATE_DOCUMENT` through `revit_show`, an open model that is behind. Heron's server started from this change | No line that it is not the model in front |
| | *To be seen first: nothing was changed* | |
| **VN30** | `SHAPE_WALL_TOPS_TO_ROOF` on a wall whose profile was edited, with a dimension to its base edge and one to its end ([row 5b-2885](../fragment-issues/row-5b-2885.md)) | **Write down** what Revit does: both stay, one goes, or nothing is kept |
